using GoldsrcSoundConverter.App.Infrastructure.Audio;
using NAudio.Wave;

namespace GoldsrcSoundConverter.Tests;

public sealed class RangeSampleProviderTests
{
  private sealed class ConstantSampleProvider : ISampleProvider
  {
    private long _remaining;

    public ConstantSampleProvider(int sampleRate, int channels, long totalSamples)
    {
      WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, channels);
      _remaining = totalSamples;
    }

    public WaveFormat WaveFormat { get; }

    public int Read(Span<float> buffer)
    {
      var count = (int)Math.Min(buffer.Length, _remaining);
      buffer[..count].Fill(0.5f);
      _remaining -= count;
      return count;
    }
  }

  [Fact]
  public void LimitStopsPlaybackAtRangeEnd()
  {
    var provider = new RangeSampleProvider(new ConstantSampleProvider(100, 1, 1000));
    provider.SetLimit(TimeSpan.FromSeconds(2));

    var buffer = new float[256];

    Assert.Equal(200, provider.Read(buffer));
    Assert.Equal(0, provider.Read(buffer));
  }

  [Fact]
  public void LimitCountsAllChannels()
  {
    var provider = new RangeSampleProvider(new ConstantSampleProvider(100, 2, 1000));
    provider.SetLimit(TimeSpan.FromSeconds(1));

    Assert.Equal(200, provider.Read(new float[256]));
  }

  [Fact]
  public void LimitLongerThanSourceReadsToEnd()
  {
    var provider = new RangeSampleProvider(new ConstantSampleProvider(100, 1, 300));
    provider.SetLimit(TimeSpan.FromSeconds(10));

    var buffer = new float[256];

    Assert.Equal(256, provider.Read(buffer));
    Assert.Equal(44, provider.Read(buffer));
    Assert.Equal(0, provider.Read(buffer));
  }

  [Fact]
  public void ClearLimitResumesFullPlayback()
  {
    var provider = new RangeSampleProvider(new ConstantSampleProvider(100, 1, 1000));
    provider.SetLimit(TimeSpan.FromSeconds(2));

    var buffer = new float[256];
    Assert.Equal(200, provider.Read(buffer));

    provider.ClearLimit();

    Assert.Equal(256, provider.Read(buffer));
    Assert.Equal(256, provider.Read(buffer));
    Assert.Equal(256, provider.Read(buffer));
    Assert.Equal(32, provider.Read(buffer));
    Assert.Equal(0, provider.Read(buffer));
  }

  [Fact]
  public void ZeroLimitStopsImmediately()
  {
    var provider = new RangeSampleProvider(new ConstantSampleProvider(100, 1, 1000));
    provider.SetLimit(TimeSpan.Zero);

    Assert.Equal(0, provider.Read(new float[256]));
  }
}
