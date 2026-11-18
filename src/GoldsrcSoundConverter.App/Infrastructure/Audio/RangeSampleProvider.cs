using NAudio.Wave;

namespace GoldsrcSoundConverter.App.Infrastructure.Audio;

/// <summary>
/// Limits playback to a range of samples. Once the limit is exhausted the provider
/// reports end of stream, so the output device stops naturally at the exact sample.
/// </summary>
public sealed class RangeSampleProvider : ISampleProvider
{
  private readonly ISampleProvider _source;
  private long _remainingSamples = -1;

  public RangeSampleProvider(ISampleProvider source)
  {
    _source = source;
  }

  public WaveFormat WaveFormat => _source.WaveFormat;

  public void SetLimit(TimeSpan duration)
  {
    _remainingSamples = duration <= TimeSpan.Zero
      ? 0
      : (long)(duration.TotalSeconds * WaveFormat.SampleRate) * WaveFormat.Channels;
  }

  public void ClearLimit()
  {
    _remainingSamples = -1;
  }

  public int Read(Span<float> buffer)
  {
    if (_remainingSamples == 0)
    {
      return 0;
    }

    var count = buffer.Length;
    if (_remainingSamples > 0)
    {
      count = (int)Math.Min(count, _remainingSamples);
    }

    var read = _source.Read(buffer[..count]);
    if (_remainingSamples > 0)
    {
      _remainingSamples -= read;
    }

    return read;
  }
}
