using CommunityToolkit.Mvvm.ComponentModel;
using GoldsrcSoundConverter.App.Localization;

namespace GoldsrcSoundConverter.App.ViewModels;

public partial class MainViewModel : ObservableObject, IDisposable
{
  private readonly ILocalizationService _localization;

  public MainViewModel(
    QueueViewModel queue,
    ConversionViewModel conversion,
    PlaybackViewModel playback,
    PresetViewModel presets,
    SettingsViewModel settings,
    LogViewModel log,
    ILocalizationService localization)
  {
    Queue = queue;
    Conversion = conversion;
    Playback = playback;
    Presets = presets;
    Settings = settings;
    Log = log;
    _localization = localization;

    Queue.StatusChanged += OnQueueStatusChanged;
    Conversion.StatusChanged += OnConversionStatusChanged;
    Conversion.RunFinished += OnConversionRunFinished;
    Playback.StatusChanged += OnPlaybackStatusChanged;
    Settings.StatusChanged += OnSettingsStatusChanged;
    _localization.LanguageChanged += OnLanguageChanged;

    StatusText = _localization["Status_Ready"];
    Log.Append(_localization["Log_Ready"]);
  }

  public QueueViewModel Queue { get; }

  public ConversionViewModel Conversion { get; }

  public PlaybackViewModel Playback { get; }

  public PresetViewModel Presets { get; }

  public SettingsViewModel Settings { get; }

  public LogViewModel Log { get; }

  [ObservableProperty]
  private string _statusText = string.Empty;

  public void Dispose()
  {
    Queue.StatusChanged -= OnQueueStatusChanged;
    Conversion.StatusChanged -= OnConversionStatusChanged;
    Conversion.RunFinished -= OnConversionRunFinished;
    Playback.StatusChanged -= OnPlaybackStatusChanged;
    Settings.StatusChanged -= OnSettingsStatusChanged;
    _localization.LanguageChanged -= OnLanguageChanged;
    GC.SuppressFinalize(this);
  }

  private void OnQueueStatusChanged(object? sender, string message)
  {
    StatusText = message;
  }

  private void OnConversionStatusChanged(object? sender, string message)
  {
    StatusText = message;
  }

  private void OnPlaybackStatusChanged(object? sender, string message)
  {
    StatusText = message;
  }

  private void OnSettingsStatusChanged(object? sender, string message)
  {
    StatusText = message;
  }

  private void OnConversionRunFinished(object? sender, EventArgs e)
  {
    Settings.Save();
  }

  private void OnLanguageChanged(object? sender, EventArgs e)
  {
    Queue.RefreshLocalization();
    Conversion.RefreshLocalization();
    Playback.RefreshLocalization();
    Presets.RefreshLocalization();

    StatusText = _localization["Status_LanguageChanged"];
    Log.Append(StatusText);
  }
}
