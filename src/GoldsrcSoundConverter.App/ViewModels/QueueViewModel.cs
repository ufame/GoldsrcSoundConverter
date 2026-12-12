using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoldsrcSoundConverter.App.Infrastructure.FilePicker;
using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.App.Services;
using GoldsrcSoundConverter.Core.Models;

namespace GoldsrcSoundConverter.App.ViewModels;

public sealed partial class QueueViewModel : ObservableObject, IDisposable
{
  private readonly IQueueManager _queue;
  private readonly IFilePicker _filePicker;
  private readonly IWaveformLoader _waveforms;
  private readonly ILocalizationService _localization;

  public QueueViewModel(
    IQueueManager queue,
    IFilePicker filePicker,
    IWaveformLoader waveforms,
    ILocalizationService localization)
  {
    _queue = queue;
    _filePicker = filePicker;
    _waveforms = waveforms;
    _localization = localization;
    _queue.ItemProbed += OnItemProbed;
  }

  public ObservableCollection<QueueItemViewModel> Items => _queue.Items;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(HasSelection))]
  private QueueItemViewModel? _selectedItem;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(CanEditQueue))]
  private bool _isLocked;

  public bool HasSelection => SelectedItem is not null;

  public bool CanEditQueue => !IsLocked;

  public event EventHandler? ItemsChanged;

  public event EventHandler<int>? ItemsAdded;

  public event EventHandler<QueueItemViewModel>? ItemUpdated;

  public event EventHandler<string>? StatusChanged;

  public int AddPaths(IEnumerable<string> paths)
  {
    if (IsLocked)
    {
      StatusChanged?.Invoke(this, _localization["Status_WaitForConversion"]);
      return 0;
    }

    var added = _queue.Add(paths);
    ItemsChanged?.Invoke(this, EventArgs.Empty);

    if (added > 0)
    {
      ItemsAdded?.Invoke(this, added);
    }

    StatusChanged?.Invoke(this, added > 0
      ? _localization.Format("Status_FilesAdded", added)
      : _localization["Status_NoNewFiles"]);
    return added;
  }

  public void RecalculateTargetSizes(ConversionOptions options)
  {
    _queue.RecalculateTargetSizes(options);
  }

  public void RefreshLocalization()
  {
    foreach (var item in Items)
    {
      item.RefreshLocalization();
    }
  }

  [RelayCommand(CanExecute = nameof(CanEditQueue))]
  private async Task AddFilesAsync()
  {
    var files = await _filePicker.PickFilesAsync();
    if (files.Count > 0)
    {
      AddPaths(files);
    }
  }

  [RelayCommand(CanExecute = nameof(CanEditQueue))]
  private async Task AddFolderAsync()
  {
    var folder = await _filePicker.PickFolderAsync(_localization["Dialog_ChooseSoundsFolder"]);
    if (folder is not null)
    {
      AddPaths(new[] { folder });
    }
  }

  [RelayCommand(CanExecute = nameof(CanEditQueue))]
  private void RemoveSelected()
  {
    if (SelectedItem is null)
    {
      return;
    }

    _queue.Remove(SelectedItem);
    SelectedItem = null;
    ItemsChanged?.Invoke(this, EventArgs.Empty);
  }

  [RelayCommand(CanExecute = nameof(CanEditQueue))]
  private void Clear()
  {
    _queue.Clear();
    SelectedItem = null;
    ItemsChanged?.Invoke(this, EventArgs.Empty);
    StatusChanged?.Invoke(this, _localization["Status_QueueCleared"]);
  }

  public void Dispose()
  {
    _queue.ItemProbed -= OnItemProbed;
    GC.SuppressFinalize(this);
  }

  private void OnItemProbed(object? sender, QueueItemViewModel item)
  {
    ItemUpdated?.Invoke(this, item);
  }

  partial void OnSelectedItemChanged(QueueItemViewModel? value)
  {
    if (value is not null)
    {
      _ = LoadWaveformAsync(value);
    }
  }

  private async Task LoadWaveformAsync(QueueItemViewModel item)
  {
    await _waveforms.EnsureLoadedAsync(item).ConfigureAwait(true);
    if (item.Waveform is not null)
    {
      ItemUpdated?.Invoke(this, item);
    }
  }
}
