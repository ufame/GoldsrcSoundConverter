using GoldsrcSoundConverter.App.Infrastructure.Audio;
using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Metadata.Models;

namespace GoldsrcSoundConverter.Tests;

public sealed class RangeLimitedDataProviderTests
{
  private sealed class ConstantDataProvider : ISoundDataProvider
  {
    private readonly int _total;
    private long _remaining;
    private int _position;

    public ConstantDataProvider(int sampleRate, int channels, long totalSamples)
    {
      SampleRate = sampleRate;
      _total = (int)totalSamples;
      _remaining = totalSamples;
      FormatInfo = new SoundFormatInfo
      {
        ChannelCount = channels,
        SampleRate = sampleRate,
      };
    }

    public int Position => _position;

    public int Length => _total;

    public bool CanSeek => true;

    public SampleFormat SampleFormat => SampleFormat.F32;

    public int SampleRate { get; }

    public bool IsDisposed { get; private set; }

    public SoundFormatInfo? FormatInfo { get; }

    public event EventHandler<EventArgs>? EndOfStreamReached;

    public event EventHandler<PositionChangedEventArgs>? PositionChanged;

    public int ReadBytes(Span<float> buffer)
    {
      var count = (int)Math.Min(buffer.Length, _remaining);
      if (count == 0)
      {
        EndOfStreamReached?.Invoke(this, EventArgs.Empty);
        return 0;
      }

      buffer[..count].Fill(0.5f);
      _remaining -= count;
      _position += count;
      PositionChanged?.Invoke(this, new PositionChangedEventArgs(_position));
      return count;
    }

    public void Seek(int offset)
    {
      _position = Math.Clamp(offset, 0, _total);
      _remaining = _total - _position;
    }

    public void Dispose()
    {
      IsDisposed = true;
    }
  }

  [Fact]
  public void LimitStopsPlaybackAtRangeEnd()
  {
    var provider = new RangeLimitedDataProvider(new ConstantDataProvider(100, 1, 1000), 1);
    provider.SetLimit(TimeSpan.FromSeconds(2));

    var buffer = new float[256];

    Assert.Equal(200, provider.ReadBytes(buffer));
    Assert.Equal(0, provider.ReadBytes(buffer));
  }

  [Fact]
  public void LimitCountsAllChannels()
  {
    var provider = new RangeLimitedDataProvider(new ConstantDataProvider(100, 2, 1000), 2);
    provider.SetLimit(TimeSpan.FromSeconds(1));

    Assert.Equal(200, provider.ReadBytes(new float[256]));
  }

  [Fact]
  public void LimitUsesTargetChannelsForMonoSource()
  {
    var source = new ConstantDataProvider(100, 1, 1000);
    var provider = new RangeLimitedDataProvider(source, 2);
    provider.SetLimit(TimeSpan.FromSeconds(1));

    Assert.Equal(1, source.FormatInfo?.ChannelCount);
    Assert.Equal(200, provider.ReadBytes(new float[256]));
  }

  [Fact]
  public void LimitLongerThanSourceReadsToEnd()
  {
    var provider = new RangeLimitedDataProvider(new ConstantDataProvider(100, 1, 300), 1);
    provider.SetLimit(TimeSpan.FromSeconds(10));

    var buffer = new float[256];

    Assert.Equal(256, provider.ReadBytes(buffer));
    Assert.Equal(44, provider.ReadBytes(buffer));
    Assert.Equal(0, provider.ReadBytes(buffer));
  }

  [Fact]
  public void ClearLimitResumesFullPlayback()
  {
    var provider = new RangeLimitedDataProvider(new ConstantDataProvider(100, 1, 1000), 1);
    provider.SetLimit(TimeSpan.FromSeconds(2));

    var buffer = new float[256];
    Assert.Equal(200, provider.ReadBytes(buffer));

    provider.ClearLimit();

    Assert.Equal(256, provider.ReadBytes(buffer));
    Assert.Equal(256, provider.ReadBytes(buffer));
    Assert.Equal(256, provider.ReadBytes(buffer));
    Assert.Equal(32, provider.ReadBytes(buffer));
    Assert.Equal(0, provider.ReadBytes(buffer));
  }

  [Fact]
  public void ZeroLimitStopsImmediately()
  {
    var provider = new RangeLimitedDataProvider(new ConstantDataProvider(100, 1, 1000), 1);
    provider.SetLimit(TimeSpan.Zero);

    Assert.Equal(0, provider.ReadBytes(new float[256]));
  }
}
