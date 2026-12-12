using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.App.Services;
using GoldsrcSoundConverter.Core.Models;

namespace GoldsrcSoundConverter.App.ViewModels;

public sealed partial class PresetViewModel : ObservableObject
{
  private readonly ConversionViewModel _conversion;
  private readonly IPresetCatalog _presetCatalog;
  private readonly ILocalizationService _localization;

  private int _suspendCount;

  public PresetViewModel(
    ConversionViewModel conversion,
    IPresetCatalog presetCatalog,
    ILocalizationService localization)
  {
    _conversion = conversion;
    _presetCatalog = presetCatalog;
    _localization = localization;

    _conversion.FormatChanged += OnFormatChanged;
    _conversion.OptionsChanged += OnOptionsChanged;

    Refresh();
  }

  public ObservableCollection<PresetItem> Items { get; } = new();

  [ObservableProperty]
  private PresetItem? _selectedItem;

  public void BeginBatch()
  {
    _suspendCount++;
  }

  public void EndBatch()
  {
    if (--_suspendCount <= 0)
    {
      _suspendCount = 0;
      SelectMatching();
    }
  }

  public void Refresh()
  {
    _suspendCount++;
    try
    {
      Items.Clear();
      foreach (var preset in _presetCatalog.ForFormat(_conversion.Format))
      {
        Items.Add(new PresetItem(preset, _localization));
      }

      SelectMatchingCore();
    }
    finally
    {
      _suspendCount--;
    }
  }

  public void RefreshLocalization()
  {
    foreach (var item in Items)
    {
      item.RefreshLocalization();
    }
  }

  private void SelectMatching()
  {
    _suspendCount++;
    try
    {
      SelectMatchingCore();
    }
    finally
    {
      _suspendCount--;
    }
  }

  private void SelectMatchingCore()
  {
    var preset = _presetCatalog.Resolve(_conversion.BuildOptions());
    SelectedItem = Items.FirstOrDefault(item => item.Id == preset.Id);
  }

  private void OnFormatChanged(object? sender, EventArgs e)
  {
    Refresh();
  }

  private void OnOptionsChanged(object? sender, EventArgs e)
  {
    if (_suspendCount == 0)
    {
      SelectMatching();
    }
  }

  partial void OnSelectedItemChanged(PresetItem? value)
  {
    if (_suspendCount > 0 || value is null)
    {
      return;
    }

    _suspendCount++;
    try
    {
      _conversion.SampleRate = value.SampleRate;
      _conversion.Channels = value.Channels;
      _conversion.BitDepth = value.BitDepth;
      _conversion.Mp3BitrateKbps = value.Mp3BitrateKbps;
    }
    finally
    {
      _suspendCount--;
    }
  }
}
