using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.Core.Audio;
using GoldsrcSoundConverter.Core.Models;

namespace GoldsrcSoundConverter.App.ViewModels;

public partial class QueueItemViewModel : ObservableObject
{
  private readonly ILocalizationService _localization;

  public QueueItemViewModel(
    string sourcePath,
    string? sourceRoot,
    ILocalizationService localization)
  {
    SourcePath = sourcePath;
    SourceRoot = sourceRoot;
    _localization = localization;
  }

  public Guid Id { get; init; } = Guid.NewGuid();

  public string SourcePath { get; }

  public string? SourceRoot { get; }

  public string FileName => Path.GetFileName(SourcePath);

  [ObservableProperty]
  private AudioInfo? _info;

  [ObservableProperty]
  private ConversionStage _stage = ConversionStage.Pending;

  [ObservableProperty]
  private double _progress;

  [ObservableProperty]
  private string? _error;

  [ObservableProperty]
  private string? _outputPath;

  [ObservableProperty]
  private double _trimStartSeconds;

  [ObservableProperty]
  private double _trimEndSeconds;

  [ObservableProperty]
  private double _fadeInSeconds;

  [ObservableProperty]
  private double _fadeOutSeconds;

  [ObservableProperty]
  private double _pitchSemitones;

  [ObservableProperty]
  private WaveformData? _waveform;

  [ObservableProperty]
  private bool _isWaveformLoading;

  [ObservableProperty]
  private string _targetSizeText = "—";

  public double DurationSeconds => Info?.Duration.TotalSeconds
    ?? Waveform?.Duration.TotalSeconds
    ?? 0;

  public bool HasTrim => DurationSeconds > 0
    && (TrimStartSeconds > 0.001 || TrimEndSeconds < DurationSeconds - 0.001);

  public bool HasEffects => FadeInSeconds > 0.001
    || FadeOutSeconds > 0.001
    || Math.Abs(PitchSemitones) > 0.0001;

  public AudioEffects Effects => new(
    TimeSpan.FromSeconds(Math.Max(0, FadeInSeconds)),
    TimeSpan.FromSeconds(Math.Max(0, FadeOutSeconds)),
    Math.Clamp(PitchSemitones, AudioEffects.MinPitchSemitones, AudioEffects.MaxPitchSemitones));

  public double MaxFadeInSeconds => DurationSeconds > 0
    ? Math.Min(AudioEffects.MaxFadeSeconds, DurationSeconds)
    : AudioEffects.MaxFadeSeconds;

  public double MaxFadeOutSeconds => DurationSeconds > 0
    ? Math.Max(0, Math.Min(AudioEffects.MaxFadeSeconds, DurationSeconds - FadeInSeconds))
    : AudioEffects.MaxFadeSeconds;

  public string DurationText => DurationSeconds > 0 ? TimeText.Format(DurationSeconds) : "-";

  public string InfoText => Info is null
    ? "—"
    : _localization.Format(
      "Queue_InfoFormat",
      Info.CodecName,
      Info.SampleRate,
      Info.ChannelsText,
      Info.BitRateText);

  public string TrimText => HasTrim
    ? $"{TimeText.Format(TrimStartSeconds)}–{TimeText.Format(TrimEndSeconds)}"
    : "—";

  public string ProgressText => Stage == ConversionStage.Converting
    ? Progress.ToString("P0", CultureInfo.InvariantCulture)
    : string.Empty;

  public string StatusText => Stage switch
  {
    ConversionStage.Pending => _localization["Status_Queued"],
    ConversionStage.Probing => _localization["Status_Analyzing"],
    ConversionStage.Normalizing => _localization["Status_Normalizing"],
    ConversionStage.Converting => _localization["Status_ConvertingItem"],
    ConversionStage.Completed => _localization["Status_Done"],
    ConversionStage.Skipped => _localization["Status_Skipped"],
    ConversionStage.Failed => string.IsNullOrWhiteSpace(Error)
      ? _localization["Status_Error"]
      : _localization.Format("Status_ErrorWithMessage", Error),
    _ => "—",
  };

  public void UpdateTargetSize(ConversionOptions options)
  {
    var duration = DurationSeconds;
    if (duration <= 0)
    {
      TargetSizeText = "—";
      return;
    }

    var bytes = options.Format == OutputAudioFormat.Mp3
      ? duration * options.Mp3BitrateKbps * 1000.0 / 8.0
      : duration * options.SampleRate * (int)options.Channels * ((int)options.BitDepth / 8.0);

    TargetSizeText = FormatSize(bytes);
  }

  public void RefreshLocalization()
  {
    OnPropertyChanged(nameof(InfoText));
    OnPropertyChanged(nameof(StatusText));
  }

  partial void OnInfoChanged(AudioInfo? value)
  {
    if (value is not null && TrimEndSeconds <= 0)
    {
      TrimEndSeconds = value.Duration.TotalSeconds;
    }

    OnPropertyChanged(nameof(InfoText));
    RaiseDurationDependents();
  }

  partial void OnWaveformChanged(WaveformData? value)
  {
    if (value is not null && TrimEndSeconds <= 0)
    {
      TrimEndSeconds = value.Duration.TotalSeconds;
    }

    RaiseDurationDependents();
  }

  partial void OnTrimStartSecondsChanged(double value)
  {
    OnPropertyChanged(nameof(TrimText));
    OnPropertyChanged(nameof(HasTrim));
  }

  partial void OnTrimEndSecondsChanged(double value)
  {
    OnPropertyChanged(nameof(TrimText));
    OnPropertyChanged(nameof(HasTrim));
  }

  partial void OnFadeInSecondsChanged(double value)
  {
    var clamped = Math.Clamp(value, 0, MaxFadeInSeconds);
    if (Math.Abs(clamped - value) > 0.0001)
    {
      FadeInSeconds = clamped;
      return;
    }

    var maxOut = MaxFadeOutSeconds;
    if (FadeOutSeconds > maxOut)
    {
      FadeOutSeconds = maxOut;
    }

    RaiseEffectsDependents();
  }

  partial void OnFadeOutSecondsChanged(double value)
  {
    var clamped = Math.Clamp(value, 0, MaxFadeOutSeconds);
    if (Math.Abs(clamped - value) > 0.0001)
    {
      FadeOutSeconds = clamped;
      return;
    }

    RaiseEffectsDependents();
  }

  partial void OnPitchSemitonesChanged(double value)
  {
    var clamped = Math.Clamp(
      value,
      AudioEffects.MinPitchSemitones,
      AudioEffects.MaxPitchSemitones);
    if (Math.Abs(clamped - value) > 0.0001)
    {
      PitchSemitones = clamped;
      return;
    }

    RaiseEffectsDependents();
  }

  partial void OnStageChanged(ConversionStage value)
  {
    OnPropertyChanged(nameof(StatusText));
    OnPropertyChanged(nameof(ProgressText));
  }

  partial void OnProgressChanged(double value)
  {
    OnPropertyChanged(nameof(ProgressText));
  }

  partial void OnErrorChanged(string? value)
  {
    OnPropertyChanged(nameof(StatusText));
  }

  private string FormatSize(double bytes)
  {
    const double megabyte = 1024 * 1024;
    return bytes >= megabyte
      ? _localization.Format("Queue_SizeMbFormat", bytes / megabyte)
      : _localization.Format("Queue_SizeKbFormat", bytes / 1024);
  }

  private void RaiseDurationDependents()
  {
    OnPropertyChanged(nameof(DurationSeconds));
    OnPropertyChanged(nameof(DurationText));
    OnPropertyChanged(nameof(HasTrim));
    OnPropertyChanged(nameof(TrimText));
    OnPropertyChanged(nameof(MaxFadeInSeconds));
    OnPropertyChanged(nameof(MaxFadeOutSeconds));

    if (FadeInSeconds > MaxFadeInSeconds)
    {
      FadeInSeconds = MaxFadeInSeconds;
    }

    if (FadeOutSeconds > MaxFadeOutSeconds)
    {
      FadeOutSeconds = MaxFadeOutSeconds;
    }
  }

  private void RaiseEffectsDependents()
  {
    OnPropertyChanged(nameof(HasEffects));
    OnPropertyChanged(nameof(Effects));
    OnPropertyChanged(nameof(MaxFadeInSeconds));
    OnPropertyChanged(nameof(MaxFadeOutSeconds));
  }
}
