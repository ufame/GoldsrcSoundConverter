using Avalonia.Threading;
using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.Core.Audio;
using GoldsrcSoundConverter.Core.Ffmpeg;
using GoldsrcSoundConverter.Core.Files;
using GoldsrcSoundConverter.Core.Models;

namespace GoldsrcSoundConverter.App.Services;

public sealed class PlaybackController : IPlaybackController
{
  private readonly IAudioPreview _preview;
  private readonly IConversionService _conversionService;
  private readonly ILocalizationService _localization;
  private readonly DispatcherTimer _timer;

  private string? _preparedSource;
  private double? _requestedPositionSeconds;
  private double _resultPositionOffsetSeconds;
  private double? _resultPositionEndSeconds;
  private double? _resultTimelineDurationSeconds;

  public PlaybackController(
    IAudioPreview preview,
    IConversionService conversionService,
    ILocalizationService localization)
  {
    _preview = preview;
    _conversionService = conversionService;
    _localization = localization;

    _timer = new DispatcherTimer(DispatcherPriority.Background)
    {
      Interval = TimeSpan.FromMilliseconds(60),
    };
    _timer.Tick += (_, _) => OnTick();
    _timer.Start();

    _preview.PlaybackStopped += (_, _) => RaisePositionChanged();
  }

  public bool IsPlaying => _preview.IsPlaying;

  public double PositionSeconds
  {
    get
    {
      if (_requestedPositionSeconds is double requested)
      {
        return requested;
      }

      var position = _resultPositionOffsetSeconds + _preview.Position.TotalSeconds;
      return _resultPositionEndSeconds is double end ? Math.Min(position, end) : position;
    }
  }

  public double TotalSeconds => _resultTimelineDurationSeconds ?? _preview.TotalTime.TotalSeconds;

  public double Volume
  {
    get => _preview.Volume;
    set
    {
      if (_preview.HasTrack)
      {
        _preview.Volume = value;
      }
    }
  }

  public event EventHandler? PositionChanged;

  public async Task PrepareAsync(
    string sourcePath,
    IProgress<BootstrapProgress>? bootstrapProgress,
    Action<string>? log,
    CancellationToken cancellationToken = default)
  {
    _resultPositionOffsetSeconds = 0;
    _resultPositionEndSeconds = null;
    _resultTimelineDurationSeconds = null;

    var playable = await _conversionService
      .PreparePlayableAsync(sourcePath, bootstrapProgress, log, cancellationToken)
      .ConfigureAwait(true);

    _preview.Load(playable);
    _preparedSource = sourcePath;
    ApplyRequestedPosition();
  }

  public async Task PrepareResultAsync(
    ConversionWorkItem item,
    ConversionOptions options,
    IProgress<BootstrapProgress>? bootstrapProgress,
    Action<string>? log,
    CancellationToken cancellationToken = default)
  {
    // The previous preview may still hold this deterministic temp output open.
    // Release its stream before FFmpeg overwrites the file (required on Windows).
    _preview.Unload();

    var outcome = await _conversionService
      .ConvertSingleAsync(item, options, bootstrapProgress, log, cancellationToken)
      .ConfigureAwait(true);

    if (!outcome.Success || outcome.OutputPath is null)
    {
      throw new InvalidOperationException(
        outcome.Error ?? _localization["Error_CreateResultFailed"]);
    }

    _requestedPositionSeconds = null;
    _preparedSource = null;
    _resultPositionOffsetSeconds = item.TrimStart?.TotalSeconds ?? 0;
    _resultPositionEndSeconds = item.TrimEnd?.TotalSeconds
      ?? item.KnownInfo?.Duration.TotalSeconds;
    _resultTimelineDurationSeconds = item.KnownInfo?.Duration.TotalSeconds
      ?? _resultPositionEndSeconds;
    _preview.Load(outcome.OutputPath);
  }

  public void Play()
  {
    _requestedPositionSeconds = null;
    _preview.Play();
  }

  public void PlaySelection(double startSeconds, double endSeconds)
  {
    _requestedPositionSeconds = null;
    _preview.PlayRange(TimeSpan.FromSeconds(startSeconds), TimeSpan.FromSeconds(endSeconds));
  }

  public void Seek(string sourcePath, double seconds)
  {
    if (_preview.HasTrack && PathSemantics.AreEqual(_preparedSource, sourcePath))
    {
      _requestedPositionSeconds = null;
      _preview.Position = TimeSpan.FromSeconds(seconds);
    }
    else
    {
      // The requested track is not loaded yet; remember the position until it is prepared.
      _requestedPositionSeconds = seconds;
    }

    RaisePositionChanged();
  }

  public void Pause()
  {
    _preview.Pause();
  }

  public void Stop()
  {
    _requestedPositionSeconds = null;
    _preview.Stop();
    RaisePositionChanged();
  }

  public void Dispose()
  {
    _timer.Stop();
    _preview.Dispose();
  }

  private void ApplyRequestedPosition()
  {
    if (_requestedPositionSeconds is not double seconds || !_preview.HasTrack)
    {
      return;
    }

    _requestedPositionSeconds = null;
    _preview.Position = TimeSpan.FromSeconds(seconds);
  }

  private void OnTick()
  {
    if (_preview.HasTrack)
    {
      RaisePositionChanged();
    }
  }

  private void RaisePositionChanged()
  {
    PositionChanged?.Invoke(this, EventArgs.Empty);
  }
}
