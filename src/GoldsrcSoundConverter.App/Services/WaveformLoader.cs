using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.App.ViewModels;
using GoldsrcSoundConverter.Core.Audio;

namespace GoldsrcSoundConverter.App.Services;

public sealed class WaveformLoader : IWaveformLoader
{
  private readonly IConversionService _conversion;
  private readonly ILogBuffer _log;
  private readonly ILocalizationService _localization;

  public WaveformLoader(
    IConversionService conversion,
    ILogBuffer log,
    ILocalizationService localization)
  {
    _conversion = conversion;
    _log = log;
    _localization = localization;
  }

  public async Task EnsureLoadedAsync(QueueItemViewModel item)
  {
    if (item.Waveform is not null || item.IsWaveformLoading)
    {
      return;
    }

    item.IsWaveformLoading = true;
    try
    {
      var data = await _conversion
        .TryExtractWaveformAsync(item.SourcePath)
        .ConfigureAwait(true);
      if (data is null)
      {
        return;
      }

      item.Waveform = data;
    }
    catch (Exception ex)
    {
      _log.Add(_localization.Format("Log_WaveformUnavailable", item.FileName, ex.Message));
    }
    finally
    {
      item.IsWaveformLoading = false;
    }
  }
}
