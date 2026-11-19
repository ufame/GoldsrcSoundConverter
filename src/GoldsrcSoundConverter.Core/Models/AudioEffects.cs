namespace GoldsrcSoundConverter.Core.Models;

/// <summary>
/// Per-file processing applied after trimming and before encoding.
/// Pitch is shifted while the duration is preserved.
/// </summary>
public sealed record AudioEffects(
  TimeSpan FadeIn = default,
  TimeSpan FadeOut = default,
  double PitchSemitones = 0)
{
  public const double MaxFadeSeconds = 10;
  public const double MinPitchSemitones = -12;
  public const double MaxPitchSemitones = 12;

  public static AudioEffects None { get; } = new();

  public bool IsEmpty => FadeIn <= TimeSpan.Zero
    && FadeOut <= TimeSpan.Zero
    && Math.Abs(PitchSemitones) < 0.0001;

  public AudioEffects Validate()
  {
    ValidateFade(FadeIn, nameof(FadeIn));
    ValidateFade(FadeOut, nameof(FadeOut));

    if (!double.IsFinite(PitchSemitones)
      || PitchSemitones < MinPitchSemitones
      || PitchSemitones > MaxPitchSemitones)
    {
      throw new ArgumentOutOfRangeException(
        nameof(PitchSemitones),
        PitchSemitones,
        $"Сдвиг тона должен быть от {MinPitchSemitones} до {MaxPitchSemitones} полутонов.");
    }

    return this;
  }

  private static void ValidateFade(TimeSpan value, string name)
  {
    if (value < TimeSpan.Zero || value > TimeSpan.FromSeconds(MaxFadeSeconds))
    {
      throw new ArgumentOutOfRangeException(
        name,
        value,
        $"Длительность fade должна быть от 0 до {MaxFadeSeconds} секунд.");
    }
  }
}
