using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.App.Services;
using GoldsrcSoundConverter.App.ViewModels;
using GoldsrcSoundConverter.Core.Audio;
using GoldsrcSoundConverter.Tests.Fakes;

namespace GoldsrcSoundConverter.Tests;

public sealed class WaveformLoaderTests
{
  private static readonly float[] Mins = { -0.5f };
  private static readonly float[] Maxs = { 0.5f };

  private readonly FakeConversionService _conversion = new();
  private readonly LogBuffer _log = new();
  private readonly ILocalizationService _localization = TestLocalization.Create();

  private WaveformLoader CreateLoader()
  {
    return new WaveformLoader(_conversion, _log, _localization);
  }

  private QueueItemViewModel Item()
  {
    return new QueueItemViewModel(@"C:\in\clip.ogg", null, _localization);
  }

  [Fact]
  public async Task LoadsWaveformOnce()
  {
    _conversion.Waveform = new WaveformData(Mins, Maxs, 64, 8000);
    var loader = CreateLoader();
    var item = Item();

    await loader.EnsureLoadedAsync(item);
    await loader.EnsureLoadedAsync(item);

    Assert.NotNull(item.Waveform);
    Assert.Equal(1, _conversion.WaveformRequests);
    Assert.False(item.IsWaveformLoading);
  }

  [Fact]
  public async Task MissingWaveformDoesNotFail()
  {
    _conversion.Waveform = null;
    var loader = CreateLoader();
    var item = Item();

    await loader.EnsureLoadedAsync(item);

    Assert.Null(item.Waveform);
    Assert.False(item.IsWaveformLoading);
    Assert.Empty(_log.Entries);
  }

  [Fact]
  public async Task ExtractionFailureIsLogged()
  {
    _conversion.WaveformException = new InvalidOperationException("decode failed");
    var loader = CreateLoader();
    var item = Item();

    await loader.EnsureLoadedAsync(item);

    Assert.False(item.IsWaveformLoading);
    Assert.Contains(_log.Entries, entry => entry.Contains("decode failed", StringComparison.Ordinal));
  }
}
