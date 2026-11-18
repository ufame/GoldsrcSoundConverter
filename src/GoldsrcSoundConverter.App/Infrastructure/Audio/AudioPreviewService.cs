using Avalonia.Threading;
using GoldsrcSoundConverter.Core.Audio;
using GoldsrcSoundConverter.Core.Files;
using SoundFlow.Abstracts;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Components;
using SoundFlow.Enums;
using SoundFlow.Providers;
using SoundFlow.Structs;

namespace GoldsrcSoundConverter.App.Infrastructure.Audio;

public sealed class AudioPreviewService : IAudioPreview
{
  private readonly object _gate = new();

  private MiniAudioEngine? _engine;
  private AudioPlaybackDevice? _device;
  private Stream? _stream;
  private StreamDataProvider? _source;
  private RangeLimitedDataProvider? _range;
  private SoundPlayer? _player;
  private string? _path;

  private TimeSpan _position;
  private TimeSpan? _rangeStart;
  private TimeSpan? _rangeEnd;
  private double _volume = 1;
  private bool _disposed;

  public event EventHandler? PlaybackStopped;

  public bool HasTrack => _player is not null;

  public bool IsPlaying => _player?.State == PlaybackState.Playing;

  public TimeSpan TotalTime
  {
    get
    {
      var duration = _player?.Duration ?? 0;
      return duration > 0 ? TimeSpan.FromSeconds(duration) : TimeSpan.Zero;
    }
  }

  public TimeSpan Position
  {
    get
    {
      if (_player is not null && _player.State == PlaybackState.Playing)
      {
        _position = Clamp(TimeSpan.FromSeconds(_player.Time));
      }

      return _position;
    }
    set
    {
      var target = Clamp(value);
      _position = target;

      if (_player is null || _range is null)
      {
        return;
      }

      if (_rangeStart is { } start
        && _rangeEnd is { } end
        && target >= start
        && target < end)
      {
        _rangeStart = target;
        _range.SetLimit(end - target);
      }
      else
      {
        _rangeStart = null;
        _rangeEnd = null;
        _range.ClearLimit();
      }

      _player.Seek(target);
    }
  }

  public double Volume
  {
    get => _volume;
    set
    {
      _volume = Math.Clamp(value, 0, 1);
      if (_player is not null)
      {
        _player.Volume = (float)_volume;
      }
    }
  }

  public void Load(string path)
  {
    lock (_gate)
    {
      ThrowIfDisposed();

      if (PathSemantics.AreEqual(_path, path) && _player is not null)
      {
        return;
      }

      UnloadCore();
      EnsureEngine();

      _stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
      _source = new StreamDataProvider(_engine!, _stream);

      var channels = Math.Max(1, _source.FormatInfo?.ChannelCount ?? 2);
      var format = new AudioFormat
      {
        Format = _source.SampleFormat,
        Channels = channels,
        Layout = AudioFormat.GetLayoutFromChannels(channels),
        SampleRate = _source.SampleRate,
      };

      _range = new RangeLimitedDataProvider(_source);
      _player = new SoundPlayer(_engine!, format, _range)
      {
        Volume = (float)_volume,
      };
      _player.PlaybackEnded += OnPlaybackEnded;

      var device = _device!;
      device.MasterMixer.AddComponent(_player);
      device.Start();

      _path = path;
      _position = TimeSpan.Zero;
      _rangeStart = null;
      _rangeEnd = null;
    }
  }

  public void Play()
  {
    lock (_gate)
    {
      if (_player is null)
      {
        return;
      }

      if (TotalTime > TimeSpan.Zero && _position >= TotalTime - TimeSpan.FromMilliseconds(20))
      {
        _position = TimeSpan.Zero;
        _rangeStart = null;
        _rangeEnd = null;
        _range?.ClearLimit();
        _player.Seek(TimeSpan.Zero);
      }

      _player.Play();
    }
  }

  public void PlayRange(TimeSpan start, TimeSpan end)
  {
    lock (_gate)
    {
      if (_player is null || _range is null)
      {
        return;
      }

      var from = Clamp(start);
      var to = Clamp(end);
      if (to <= from)
      {
        return;
      }

      _rangeStart = from;
      _rangeEnd = to;
      _range.SetLimit(to - from);
      _position = from;
      _player.Seek(from);
      _player.Play();
    }
  }

  public void Pause()
  {
    lock (_gate)
    {
      if (_player is null)
      {
        return;
      }

      _position = Clamp(TimeSpan.FromSeconds(_player.Time));
      _player.Pause();
    }
  }

  public void Stop()
  {
    lock (_gate)
    {
      if (_player is null)
      {
        return;
      }

      _player.Stop();
      _range?.ClearLimit();
      _rangeStart = null;
      _rangeEnd = null;
      _position = TimeSpan.Zero;
    }
  }

  public void Unload()
  {
    lock (_gate)
    {
      UnloadCore();
    }
  }

  public void Dispose()
  {
    lock (_gate)
    {
      if (_disposed)
      {
        return;
      }

      UnloadCore();
      _device?.Dispose();
      _engine?.Dispose();
      _device = null;
      _engine = null;
      _disposed = true;
    }
  }

  private void EnsureEngine()
  {
    if (_engine is not null)
    {
      return;
    }

    _engine = new MiniAudioEngine();
    _engine.UpdateAudioDevicesInfo();
    _device = _engine.InitializePlaybackDevice(null, AudioFormat.Dvd);
  }

  private void UnloadCore()
  {
    if (_player is not null)
    {
      _player.PlaybackEnded -= OnPlaybackEnded;
      _device?.MasterMixer.RemoveComponent(_player);
      _player.Dispose();
      _player = null;
    }

    _range?.Dispose();
    _range = null;
    _source = null;

    _stream?.Dispose();
    _stream = null;

    _path = null;
    _position = TimeSpan.Zero;
    _rangeStart = null;
    _rangeEnd = null;
  }

  private void OnPlaybackEnded(object? sender, EventArgs e)
  {
    TimeSpan end;
    lock (_gate)
    {
      end = _rangeEnd ?? TotalTime;
      _range?.ClearLimit();
      _rangeStart = null;
      _rangeEnd = null;
      _position = end;
    }

    RaisePlaybackStopped();
  }

  private void RaisePlaybackStopped()
  {
    try
    {
      if (Dispatcher.UIThread.CheckAccess())
      {
        PlaybackStopped?.Invoke(this, EventArgs.Empty);
      }
      else
      {
        Dispatcher.UIThread.Post(() => PlaybackStopped?.Invoke(this, EventArgs.Empty));
      }
    }
    catch (InvalidOperationException)
    {
      PlaybackStopped?.Invoke(this, EventArgs.Empty);
    }
  }

  private TimeSpan Clamp(TimeSpan value)
  {
    if (value < TimeSpan.Zero)
    {
      return TimeSpan.Zero;
    }

    var total = TotalTime;
    return total > TimeSpan.Zero && value > total ? total : value;
  }

  private void ThrowIfDisposed()
  {
    ObjectDisposedException.ThrowIf(_disposed, this);
  }
}
