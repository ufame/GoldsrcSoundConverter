using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.App.Services;
using GoldsrcSoundConverter.App.ViewModels;
using GoldsrcSoundConverter.Core.Models;
using GoldsrcSoundConverter.Tests.Fakes;

namespace GoldsrcSoundConverter.Tests;

public sealed class QueueItemEffectsTests
{
  private readonly ILocalizationService _localization = TestLocalization.Create();

  [Fact]
  public void EffectsClampToDurationAndPitchRange()
  {
    var item = new QueueItemViewModel("input.wav", null, _localization)
    {
      Info = new AudioInfo(
        "input.wav",
        "wav",
        "pcm_s16le",
        TimeSpan.FromSeconds(1.5),
        22050,
        1,
        352800,
        1000),
    };

    item.FadeInSeconds = 2;
    item.FadeOutSeconds = 2;
    item.PitchSemitones = 42;

    Assert.Equal(1.5, item.FadeInSeconds, 3);
    Assert.Equal(0, item.FadeOutSeconds, 3);
    Assert.Equal(AudioEffects.MaxPitchSemitones, item.PitchSemitones, 3);
    Assert.Equal(TimeSpan.FromSeconds(1.5), item.Effects.FadeIn);
  }

  [Fact]
  public void MapperCarriesEffectsToWorkItem()
  {
    var item = new QueueItemViewModel("input.wav", null, _localization)
    {
      Info = new AudioInfo(
        "input.wav",
        "wav",
        "pcm_s16le",
        TimeSpan.FromSeconds(2),
        22050,
        1,
        352800,
        1000),
    };

    item.FadeInSeconds = 0.4;
    item.FadeOutSeconds = 0.2;
    item.PitchSemitones = -3;

    var work = item.ToWorkItem();

    Assert.NotNull(work.Effects);
    Assert.Equal(TimeSpan.FromSeconds(0.4), work.Effects!.FadeIn);
    Assert.Equal(TimeSpan.FromSeconds(0.2), work.Effects.FadeOut);
    Assert.Equal(-3, work.Effects.PitchSemitones, 3);
  }
}
