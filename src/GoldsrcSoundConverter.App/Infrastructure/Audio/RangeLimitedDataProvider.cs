using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Metadata.Models;

namespace GoldsrcSoundConverter.App.Infrastructure.Audio;

/// <summary>
/// Limits playback to a range of samples. Once the limit is exhausted the provider
/// reports end of stream, so the output device stops exactly at the requested sample.
/// </summary>
public sealed class RangeLimitedDataProvider : ISoundDataProvider
{
  private readonly ISoundDataProvider _inner;
  private readonly int _channels;
  private long _remainingSamples = -1;
  private bool _disposed;

  /// <param name="inner">Decoded source.</param>
  /// <param name="channels">
  /// Channel count of the playback device, not the source metadata. The decoder
  /// can upmix mono input to stereo, so <see cref="SoundFormatInfo.ChannelCount"/>
  /// is not reliable for sample limits.
  /// </param>
  public RangeLimitedDataProvider(ISoundDataProvider inner, int channels)
  {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channels);
    _inner = inner;
    _channels = channels;
    _inner.EndOfStreamReached += OnInnerEndOfStreamReached;
    _inner.PositionChanged += OnInnerPositionChanged;
  }

  public int Position => _inner.Position;

  public int Length => _inner.Length;

  public bool CanSeek => _inner.CanSeek;

  public SampleFormat SampleFormat => _inner.SampleFormat;

  public int SampleRate => _inner.SampleRate;

  public bool IsDisposed => _disposed || _inner.IsDisposed;

  public SoundFormatInfo? FormatInfo => _inner.FormatInfo;

  public event EventHandler<EventArgs>? EndOfStreamReached;

  public event EventHandler<PositionChangedEventArgs>? PositionChanged;

  public void SetLimit(TimeSpan duration)
  {
    var samples = duration <= TimeSpan.Zero
      ? 0
      : (long)Math.Round(duration.TotalSeconds * _inner.SampleRate) * _channels;

    Interlocked.Exchange(ref _remainingSamples, samples);
  }

  public void ClearLimit()
  {
    Interlocked.Exchange(ref _remainingSamples, -1);
  }

  public int ReadBytes(Span<float> buffer)
  {
    var remaining = Interlocked.Read(ref _remainingSamples);
    if (remaining == 0)
    {
      return 0;
    }

    var count = buffer.Length;
    if (remaining > 0)
    {
      count = (int)Math.Min(count, remaining);
    }

    var read = _inner.ReadBytes(buffer[..count]);
    if (remaining > 0 && read > 0)
    {
      Interlocked.Add(ref _remainingSamples, -read);
    }

    return read;
  }

  public void Seek(int offset)
  {
    _inner.Seek(offset);
  }

  public void Dispose()
  {
    if (_disposed)
    {
      return;
    }

    _disposed = true;
    _inner.EndOfStreamReached -= OnInnerEndOfStreamReached;
    _inner.PositionChanged -= OnInnerPositionChanged;
    _inner.Dispose();
  }

  private void OnInnerEndOfStreamReached(object? sender, EventArgs e)
  {
    EndOfStreamReached?.Invoke(this, e);
  }

  private void OnInnerPositionChanged(object? sender, PositionChangedEventArgs e)
  {
    PositionChanged?.Invoke(this, e);
  }
}
