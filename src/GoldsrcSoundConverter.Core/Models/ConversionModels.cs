namespace GoldsrcSoundConverter.Core.Models;

public enum ConversionStage
{
  Pending,
  Probing,
  Normalizing,
  Converting,
  Completed,
  Skipped,
  Failed,
}

public sealed record ConversionJob(
  Guid Id,
  string SourcePath,
  string? SourceRoot,
  TimeSpan? TrimStart,
  TimeSpan? TrimEnd,
  AudioEffects? Effects = null)
{
  public string? OutputPath { get; init; }

  public AudioEffects EffectiveEffects => Effects ?? AudioEffects.None;
}

public sealed record ConversionProgress(
  Guid JobId,
  ConversionStage Stage,
  double Percent,
  TimeSpan? Eta);

public sealed record ConversionOutcome(
  Guid JobId,
  bool Success,
  bool Skipped,
  string? OutputPath,
  string? Error,
  AudioInfo? OutputInfo);

public sealed record ConversionWorkItem(
  Guid Id,
  string SourcePath,
  string? SourceRoot,
  TimeSpan? TrimStart,
  TimeSpan? TrimEnd,
  AudioInfo? KnownInfo,
  AudioEffects? Effects = null);

public sealed record ProbeResult(Guid Id, AudioInfo Info);

public sealed record ConversionBatchResult(
  IReadOnlyList<ConversionOutcome> Outcomes,
  string FfmpegPath,
  string FfprobePath);
