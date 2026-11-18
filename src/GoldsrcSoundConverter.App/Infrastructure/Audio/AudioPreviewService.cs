using GoldsrcSoundConverter.Core.Audio;
using GoldsrcSoundConverter.Core.Files;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace GoldsrcSoundConverter.App.Infrastructure.Audio;

public sealed class AudioPreviewService : IAudioPreview
{
  private WaveOut? _output;
  private AudioFileReader? _reader;
  private RangeSampleProvider? _range;
  private string? _path;
  private TimeSpan _position;
  private TimeSpan _playStart;
  private TimeSpan? _rangeStart;
  private TimeSpan? _rangeEnd;
  private PendingStart? _pending;

  public event EventHandler? PlaybackStopped;

  public string? CurrentPath => _path;

  public bool IsPlaying => _output?.PlaybackState == PlaybackState.Playing;

  public bool HasTrack => _reader is not null;

  public TimeSpan TotalTime => _reader?.TotalTime ?? TimeSpan.Zero;

  public TimeSpan Position
  {
    get
    {
      if (_reader is null)
      {
        return TimeSpan.Zero;
      }

      if (_output?.PlaybackState == PlaybackState.Playing)
      {
        // AudioFileReader.Position is the read-ahead position: subtract the age of the audio
        // still queued on the device to report what is actually audible.
        var live = _reader.CurrentTime - _output.CurrentLatency;
        if (live < _playStart)
        {
          live = _playStart;
        }

        _position = Clamp(live);
      }

      return _position;
    }
    set
    {
      if (_reader is null)
      {
        return;
      }

      var target = Clamp(value);
      var wasPlaying = IsPlaying;
      var keepsRange = _rangeStart is TimeSpan activeStart
        && _rangeEnd is TimeSpan activeEnd
        && target >= activeStart
        && target < activeEnd;

      _position = target;
      RequestStart(target, keepsRange ? _rangeEnd : null, autoPlay: wasPlaying);
    }
  }

  public double Volume
  {
    get => _reader?.Volume ?? 1.0;
    set
    {
      if (_reader is not null)
      {
        _reader.Volume = (float)Math.Clamp(value, 0, 1);
      }
    }
  }

  public void Load(string path)
  {
    if (PathSemantics.AreEqual(_path, path) && _reader is not null)
    {
      return;
    }

    Unload();

    _reader = new AudioFileReader(path);
    _range = new RangeSampleProvider(_reader);
    _output = new WaveOut
    {
      BufferMilliseconds = 100,
      NumberOfBuffers = 3,
    };
    _output.Init(new SampleToWaveProvider(_range));
    _output.PlaybackStopped += (_, _) => OnPlaybackStopped();
    _path = path;
  }

  public void Play()
  {
    if (_output is null || _reader is null)
    {
      return;
    }

    if (_output.PlaybackState == PlaybackState.Paused)
    {
      // Resuming keeps the queued audio; drop the range limit so playback continues to the end.
      _rangeStart = null;
      _rangeEnd = null;
      _range!.ClearLimit();
      // The latency timestamps are stale after a pause; keep the playhead at the paused position
      // until the device buffers are refilled.
      _playStart = _position;
      _output.Play();
      return;
    }

    var start = _position;
    if (TotalTime > TimeSpan.Zero && start >= TotalTime - TimeSpan.FromMilliseconds(50))
    {
      start = TimeSpan.Zero;
    }

    RequestStart(start, null, autoPlay: true);
  }

  public void PlayRange(TimeSpan start, TimeSpan end)
  {
    if (_output is null || _reader is null)
    {
      return;
    }

    var from = Clamp(start);
    var to = Clamp(end);
    if (to <= from)
    {
      return;
    }

    _position = from;
    RequestStart(from, to, autoPlay: true);
  }

  public void Pause()
  {
    // Freeze the audible position before the device is paused.
    _ = Position;
    _output?.Pause();
  }

  public void Stop()
  {
    if (_output is null)
    {
      return;
    }

    _pending = null;
    _output.Stop();
    _rangeStart = null;
    _rangeEnd = null;
    _range?.ClearLimit();
    if (_reader is not null)
    {
      _reader.CurrentTime = TimeSpan.Zero;
    }

    _playStart = TimeSpan.Zero;
    _position = TimeSpan.Zero;
  }

  public void Unload()
  {
    _pending = null;
    if (_output is not null)
    {
      _output.Stop();
      _output.Dispose();
      _output = null;
    }

    _reader?.Dispose();
    _reader = null;
    _range = null;
    _rangeStart = null;
    _rangeEnd = null;
    _playStart = TimeSpan.Zero;
    _position = TimeSpan.Zero;
    _path = null;
  }

  public void Dispose()
  {
    Unload();
  }

  private void RequestStart(TimeSpan start, TimeSpan? end, bool autoPlay)
  {
    if (_output is null || _reader is null)
    {
      return;
    }

    if (_output.PlaybackState == PlaybackState.Stopped)
    {
      ApplyStart(start, end, autoPlay);
      return;
    }

    // WaveOut buffers must be flushed before the reader is reconfigured, otherwise stale
    // audio from the previous position leaks into the new playback. Stopping is asynchronous:
    // wait for PlaybackStopped (raised by the exiting playback thread) and start there.
    _pending = new PendingStart(start, end, autoPlay);
    _output.Stop();
  }

  private void ApplyStart(TimeSpan start, TimeSpan? end, bool autoPlay)
  {
    if (_output is null || _reader is null)
    {
      return;
    }

    var from = Clamp(start);
    _reader.CurrentTime = from;
    _playStart = from;
    _position = from;

    if (end is TimeSpan rangeEnd && rangeEnd > from)
    {
      _rangeStart = from;
      _rangeEnd = Clamp(rangeEnd);
      _range!.SetLimit(_rangeEnd.Value - from);
    }
    else
    {
      _rangeStart = null;
      _rangeEnd = null;
      _range!.ClearLimit();
    }

    if (autoPlay)
    {
      _output.Play();
    }
  }

  private void OnPlaybackStopped()
  {
    if (_pending is PendingStart pending)
    {
      _pending = null;
      ApplyStart(pending.Start, pending.End, pending.AutoPlay);
    }
    else if (_reader is not null)
    {
      _position = Clamp(_reader.CurrentTime);
    }

    PlaybackStopped?.Invoke(this, EventArgs.Empty);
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

  private readonly record struct PendingStart(TimeSpan Start, TimeSpan? End, bool AutoPlay);
}
