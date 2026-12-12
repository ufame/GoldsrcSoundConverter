using CommunityToolkit.Mvvm.ComponentModel;
using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.Core.Models;

namespace GoldsrcSoundConverter.App.ViewModels;

public sealed class PresetItem : ObservableObject
{
  private readonly ILocalizationService _localization;

  public PresetItem(Cs16Preset preset, ILocalizationService localization)
  {
    Preset = preset;
    _localization = localization;
  }

  public Cs16Preset Preset { get; }

  public string Id => Preset.Id;

  public bool IsCustom => Preset.IsCustom;

  public OutputAudioFormat Format => Preset.Format;

  public int SampleRate => Preset.SampleRate;

  public TargetChannels Channels => Preset.Channels;

  public TargetBitDepth BitDepth => Preset.BitDepth;

  public int Mp3BitrateKbps => Preset.Mp3BitrateKbps;

  public string DisplayName
  {
    get
    {
      var key = $"Preset_{Preset.Id}";
      var localized = _localization[key];
      return localized == key ? Preset.Name : localized;
    }
  }

  public void RefreshLocalization()
  {
    OnPropertyChanged(nameof(DisplayName));
  }
}
