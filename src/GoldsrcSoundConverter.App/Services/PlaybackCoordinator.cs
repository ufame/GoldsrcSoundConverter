using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.App.ViewModels;
using GoldsrcSoundConverter.Core.Ffmpeg;
using GoldsrcSoundConverter.Core.Models;

namespace GoldsrcSoundConverter.App.Services;

public sealed class PlaybackCoordinator : IPlaybackCoordinator
{
  private const double MinTrimSeconds = 0.01;

  private readonly IPlaybackController _playback;
  private readonly ILogBuffer _log;
  private readonly ILocalizationService _localization;

  private double _volume = 1.0;

  public PlaybackCoordinator(
    IPlaybackController playback,
    ILogBuffer log,
    ILocalizationService localization)
  {
    _playback = playback;
    _log = log;
    _localization = localization;
  }

  public double PositionSeconds => _playback.PositionSeconds;

  public double TotalSeconds => _playback.TotalSeconds;

  public double Volume
  {
    get => _volume;
    set
    {
      _volume = value;
      _playback.Volume = value;
    }
  }

  public event EventHandler? PositionChanged
  {
    add => _playback.PositionChanged += value;
    remove => _playback.PositionChanged -= value;
  }

  public async Task<PlaybackResult> PlayAsync(
    QueueItemViewModel item,
    IProgress<BootstrapProgress>? bootstrapProgress)
  {
    var prepared = await PrepareAsync(item.SourcePath, bootstrapProgress).ConfigureAwait(true);
    if (!prepared.Success)
    {
      return prepared;
    }

    _playback.Play();
    return PlaybackResult.Ok;
  }

  public async Task<PlaybackResult> PlaySelectionAsync(
    QueueItemViewModel item,
    IProgress<BootstrapProgress>? bootstrapProgress)
  {
    var (start, end) = ResolveSelection(item);
    if (end - start <= 0.01)
    {
      // Duration is not known yet (no probe or waveform); fall back to regular playback.
      return await PlayAsync(item, bootstrapProgress).ConfigureAwait(true);
    }

    var prepared = await PrepareAsync(item.SourcePath, bootstrapProgress).ConfigureAwait(true);
    if (!prepared.Success)
    {
      return prepared;
    }

    _playback.PlaySelection(start, end);
    return PlaybackResult.Ok;
  }

  public async Task<PlaybackResult> PreviewResultAsync(
    QueueItemViewModel item,
    ConversionOptions options,
    IProgress<BootstrapProgress>? bootstrapProgress)
  {
    try
    {
      var workItem = item.ToWorkItem();
      await _playback
        .PrepareResultAsync(workItem, options, bootstrapProgress, _log.Add)
        .ConfigureAwait(true);

      _playback.Volume = _volume;
      _playback.Play();
      return new PlaybackResult(true, _localization["Status_PlayingResult"]);
    }
    catch (Exception ex)
    {
      return Failure(ex);
    }
  }

  public void Pause()
  {
    _playback.Pause();
  }

  public void Stop()
  {
    _playback.Stop();
  }

  public void Seek(QueueItemViewModel item, double seconds)
  {
    _playback.Seek(item.SourcePath, seconds);
  }

  public string SetTrimStart(QueueItemViewModel item)
  {
    var upper = item.TrimEndSeconds > 0
      ? Math.Max(0, item.TrimEndSeconds - MinTrimSeconds)
      : item.DurationSeconds;
    var value = upper > 0
      ? Math.Clamp(PositionSeconds, 0, upper)
      : Math.Max(0, PositionSeconds);
    item.TrimStartSeconds = value;
    return _localization.Format("Status_TrimStart", TimeText.Format(value));
  }

  public string SetTrimEnd(QueueItemViewModel item)
  {
    var lower = Math.Max(0, item.TrimStartSeconds) + MinTrimSeconds;
    var upper = item.DurationSeconds > 0 ? item.DurationSeconds : double.MaxValue;
    var value = Math.Clamp(PositionSeconds, Math.Min(lower, upper), upper);
    item.TrimEndSeconds = value;
    return _localization.Format("Status_TrimEnd", TimeText.Format(value));
  }

  public string ResetTrim(QueueItemViewModel item)
  {
    item.TrimStartSeconds = 0;
    item.TrimEndSeconds = item.DurationSeconds;
    return _localization["Status_TrimReset"];
  }

  private static (double Start, double End) ResolveSelection(QueueItemViewModel item)
  {
    var duration = item.DurationSeconds;
    var start = Math.Max(0, item.TrimStartSeconds);
    var end = item.TrimEndSeconds > start ? item.TrimEndSeconds : duration;

    if (duration > 0)
    {
      end = Math.Min(end, duration);
      start = Math.Min(start, Math.Max(0, end - MinTrimSeconds));
    }

    return (start, end);
  }

  private async Task<PlaybackResult> PrepareAsync(
    string sourcePath,
    IProgress<BootstrapProgress>? bootstrapProgress)
  {
    try
    {
      await _playback
        .PrepareAsync(sourcePath, bootstrapProgress, _log.Add)
        .ConfigureAwait(true);

      _playback.Volume = _volume;
      return PlaybackResult.Ok;
    }
    catch (Exception ex)
    {
      return Failure(ex);
    }
  }

  private PlaybackResult Failure(Exception ex)
  {
    var message = _localization.Format("Status_PreviewError", ex.Message);
    _log.Add(message);
    return new PlaybackResult(false, message);
  }
}
