using System.ComponentModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.App.Services;
using GoldsrcSoundConverter.Core.Ffmpeg;
using GoldsrcSoundConverter.Core.Models;

namespace GoldsrcSoundConverter.App.ViewModels;

public sealed partial class PlaybackViewModel : ObservableObject, IDisposable
{
  private readonly QueueViewModel _queue;
  private readonly ConversionViewModel _conversion;
  private readonly IPlaybackCoordinator _playback;
  private readonly ILocalizationService _localization;

  public PlaybackViewModel(
    QueueViewModel queue,
    ConversionViewModel conversion,
    IPlaybackCoordinator playback,
    ILocalizationService localization)
  {
    _queue = queue;
    _conversion = conversion;
    _playback = playback;
    _localization = localization;
    _editorTitle = _localization["Editor_NoSelection"];

    _queue.PropertyChanged += OnQueuePropertyChanged;
    _playback.PositionChanged += OnPlaybackPositionChanged;
    _playback.Volume = PlaybackVolume;
  }

  [ObservableProperty]
  private double _playbackPositionSeconds;

  [ObservableProperty]
  private double _playbackVolume = 1.0;

  [ObservableProperty]
  private string _playbackPositionText = "00:00.000 / 00:00.000";

  [ObservableProperty]
  private string _editorTitle = string.Empty;

  public bool HasSelection => _queue.SelectedItem is not null;

  public event EventHandler<string>? StatusChanged;

  public void Dispose()
  {
    _queue.PropertyChanged -= OnQueuePropertyChanged;
    _playback.PositionChanged -= OnPlaybackPositionChanged;
    GC.SuppressFinalize(this);
  }

  [RelayCommand(CanExecute = nameof(HasSelection))]
  private async Task PlayAsync()
  {
    if (_queue.SelectedItem is not { } item)
    {
      return;
    }

    ApplyPlaybackResult(await _playback
      .PlayAsync(item, new Progress<BootstrapProgress>(ApplyBootstrapProgress))
      .ConfigureAwait(true));
  }

  [RelayCommand(CanExecute = nameof(HasSelection))]
  private void Pause()
  {
    _playback.Pause();
  }

  [RelayCommand(CanExecute = nameof(HasSelection))]
  private void Stop()
  {
    _playback.Stop();
    PlaybackPositionSeconds = 0;
  }

  [RelayCommand(CanExecute = nameof(HasSelection))]
  private async Task PlaySelectionAsync()
  {
    if (_queue.SelectedItem is not { } item)
    {
      return;
    }

    ApplyPlaybackResult(await _playback
      .PlaySelectionAsync(item, new Progress<BootstrapProgress>(ApplyBootstrapProgress))
      .ConfigureAwait(true));
  }

  [RelayCommand(CanExecute = nameof(HasSelection))]
  private async Task PreviewResultAsync()
  {
    if (_queue.SelectedItem is not { } item)
    {
      return;
    }

    StatusChanged?.Invoke(this, _localization["Status_RenderingResult"]);

    var previewDirectory = Path.Combine(
      Path.GetTempPath(), "GoldsrcSoundConverter", "preview", "result");
    var options = _conversion.CreatePreviewOptions(previewDirectory);
    Directory.CreateDirectory(options.OutputDirectory);

    ApplyPlaybackResult(await _playback
      .PreviewResultAsync(item, options, new Progress<BootstrapProgress>(ApplyBootstrapProgress))
      .ConfigureAwait(true));
  }

  [RelayCommand(CanExecute = nameof(HasSelection))]
  private void Seek(double seconds)
  {
    if (_queue.SelectedItem is not { } item)
    {
      return;
    }

    var duration = item.DurationSeconds;
    if (duration > 0)
    {
      seconds = Math.Clamp(seconds, 0, duration);
    }

    _playback.Seek(item, seconds);
    RefreshPosition();
  }

  [RelayCommand(CanExecute = nameof(HasSelection))]
  private void SetTrimStart()
  {
    if (_queue.SelectedItem is { } item)
    {
      StatusChanged?.Invoke(this, _playback.SetTrimStart(item));
    }
  }

  [RelayCommand(CanExecute = nameof(HasSelection))]
  private void SetTrimEnd()
  {
    if (_queue.SelectedItem is { } item)
    {
      StatusChanged?.Invoke(this, _playback.SetTrimEnd(item));
    }
  }

  [RelayCommand(CanExecute = nameof(HasSelection))]
  private void ResetTrim()
  {
    if (_queue.SelectedItem is { } item)
    {
      StatusChanged?.Invoke(this, _playback.ResetTrim(item));
    }
  }

  [RelayCommand(CanExecute = nameof(HasSelection))]
  private void ResetEffects()
  {
    if (_queue.SelectedItem is not { } item)
    {
      return;
    }

    item.FadeInSeconds = 0;
    item.FadeOutSeconds = 0;
    item.PitchSemitones = 0;
    StatusChanged?.Invoke(this, _localization["Status_EffectsReset"]);
  }

  [RelayCommand(CanExecute = nameof(HasSelection))]
  private void ApplyEffectsToAll()
  {
    if (_queue.SelectedItem is not { } source)
    {
      return;
    }

    foreach (var item in _queue.Items)
    {
      item.FadeInSeconds = source.FadeInSeconds;
      item.FadeOutSeconds = source.FadeOutSeconds;
      item.PitchSemitones = source.PitchSemitones;
    }

    StatusChanged?.Invoke(this, _localization["Status_EffectsAppliedToAll"]);
  }

  private void ApplyPlaybackResult(PlaybackResult result)
  {
    if (result.Status is not null)
    {
      StatusChanged?.Invoke(this, result.Status);
    }
  }

  private void ApplyBootstrapProgress(BootstrapProgress progress)
  {
    if (progress.Percent is double percent)
    {
      _conversion.OverallProgress = percent;
    }
  }

  private void OnPlaybackPositionChanged(object? sender, EventArgs e)
  {
    RefreshPosition();
  }

  private void RefreshPosition()
  {
    PlaybackPositionSeconds = _playback.PositionSeconds;
    var total = _playback.TotalSeconds > 0
      ? _playback.TotalSeconds
      : _queue.SelectedItem?.DurationSeconds ?? 0;
    PlaybackPositionText = total > 0
      ? $"{TimeText.Format(PlaybackPositionSeconds)} / {TimeText.Format(total)}"
      : "00:00.000 / 00:00.000";
  }

  private void OnQueuePropertyChanged(object? sender, PropertyChangedEventArgs e)
  {
    if (e.PropertyName == nameof(QueueViewModel.SelectedItem))
    {
      OnSelectionChanged();
    }
  }

  private void OnSelectionChanged()
  {
    OnPropertyChanged(nameof(HasSelection));
    PlayCommand.NotifyCanExecuteChanged();
    PauseCommand.NotifyCanExecuteChanged();
    StopCommand.NotifyCanExecuteChanged();
    PlaySelectionCommand.NotifyCanExecuteChanged();
    PreviewResultCommand.NotifyCanExecuteChanged();
    SeekCommand.NotifyCanExecuteChanged();
    SetTrimStartCommand.NotifyCanExecuteChanged();
    SetTrimEndCommand.NotifyCanExecuteChanged();
    ResetTrimCommand.NotifyCanExecuteChanged();
    ResetEffectsCommand.NotifyCanExecuteChanged();
    ApplyEffectsToAllCommand.NotifyCanExecuteChanged();

    _playback.Stop();
    PlaybackPositionSeconds = 0;
    PlaybackPositionText = "00:00.000 / 00:00.000";
    EditorTitle = _queue.SelectedItem is null
      ? _localization["Editor_NoSelection"]
      : _queue.SelectedItem.FileName;
  }

  public void RefreshLocalization()
  {
    if (_queue.SelectedItem is null)
    {
      EditorTitle = _localization["Editor_NoSelection"];
    }
  }

  partial void OnPlaybackVolumeChanged(double value)
  {
    _playback.Volume = value;
  }
}
