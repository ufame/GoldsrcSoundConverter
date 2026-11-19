using GoldsrcSoundConverter.Core.Models;

namespace GoldsrcSoundConverter.Tests;

public sealed class AudioEffectsTests
{
  [Fact]
  public void EmptyEffectsAreEmpty()
  {
    Assert.True(AudioEffects.None.IsEmpty);
    Assert.False(new AudioEffects(FadeIn: TimeSpan.FromMilliseconds(1)).IsEmpty);
    Assert.False(new AudioEffects(PitchSemitones: 0.5).IsEmpty);
  }

  [Fact]
  public void ValidEffectsPassValidation()
  {
    var effects = new AudioEffects(
      FadeIn: TimeSpan.FromSeconds(1),
      FadeOut: TimeSpan.FromSeconds(2),
      PitchSemitones: -12);

    Assert.Same(effects, effects.Validate());
  }

  [Theory]
  [InlineData(-0.01)]
  [InlineData(10.01)]
  public void FadeOutOfRangeIsRejected(double seconds)
  {
    var effects = new AudioEffects(FadeIn: TimeSpan.FromSeconds(seconds));

    Assert.Throws<ArgumentOutOfRangeException>(() => effects.Validate());
  }

  [Theory]
  [InlineData(-12.01)]
  [InlineData(12.01)]
  public void PitchOutOfRangeIsRejected(double semitones)
  {
    var effects = new AudioEffects(PitchSemitones: semitones);

    Assert.Throws<ArgumentOutOfRangeException>(() => effects.Validate());
  }
}
