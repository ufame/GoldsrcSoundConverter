using GoldsrcSoundConverter.App.Infrastructure.Audio;
using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.App.Services;
using GoldsrcSoundConverter.App.ViewModels;
using GoldsrcSoundConverter.Core.Ffmpeg;
using GoldsrcSoundConverter.Tests.Fakes;

namespace GoldsrcSoundConverter.Tests;

public sealed class DisposeTests : IDisposable
{
  private readonly TempDirectory _temp = new();
  private readonly FakeSettingsStore _settings = new();
  private readonly FakeFilePicker _filePicker = new();
  private readonly FakeFolderLauncher _folderLauncher = new();
  private readonly FakeConversionService _conversion = new();
  private readonly FakePlaybackController _playback = new();
  private readonly LogBuffer _log = new();
  private readonly ILocalizationService _localization = TestLocalization.Create();

  public void Dispose()
  {
    _temp.Dispose();
  }

  [Fact]
  public void ConversionServiceDisposesIdempotently()
  {
    var service = new ConversionService(
      new FakeProcessRunner(),
      new FfmpegBootstrapper(_temp.Path),
      _localization);

    service.Dispose();
    service.Dispose();
  }

  [Fact]
  public void ConversionRunControllerDisposesIdempotently()
  {
    var controller = new ConversionRunController(_conversion, _log);

    controller.Dispose();
    controller.Dispose();
  }

  [Fact]
  public void PlaybackControllerDisposesPreviewIdempotently()
  {
    var preview = new FakeAudioPreview();
    var controller = new PlaybackController(preview, _conversion, _localization);

    controller.Dispose();
    controller.Dispose();

    Assert.False(preview.HasTrack);
  }

  [Fact]
  public void AudioPreviewServiceDisposesWithoutTrack()
  {
    var service = new AudioPreviewService();

    service.Dispose();
    service.Dispose();

    Assert.False(service.HasTrack);
  }

  [Fact]
  public void MainViewModelDisposesIdempotently()
  {
    var vm = CreateViewModel();

    vm.Dispose();
    vm.Dispose();
  }

  private MainViewModel CreateViewModel()
  {
    _settings.Settings.OutputDirectory = _temp.Path;
    var queue = new QueueManager(_conversion, _log, _localization);
    var queueVm = new QueueViewModel(
      queue,
      _filePicker,
      new WaveformLoader(_conversion, _log, _localization),
      _localization);
    var outputDirectory = new OutputDirectoryProvider { Value = _temp.Path };
    var conversion = new ConversionViewModel(
      queueVm,
      _filePicker,
      _conversion,
      new ConversionRequestFactory(),
      new ConversionRunController(_conversion, _log),
      _log,
      outputDirectory,
      _localization);
    var playback = new PlaybackViewModel(
      queueVm,
      conversion,
      new PlaybackCoordinator(_playback, _log, _localization),
      _localization);
    var presets = new PresetViewModel(conversion, new PresetCatalog(), _localization);
    var settings = new SettingsViewModel(
      _settings,
      _filePicker,
      _folderLauncher,
      conversion,
      presets,
      _log,
      outputDirectory,
      _localization);
    return new MainViewModel(
      queueVm,
      conversion,
      playback,
      presets,
      settings,
      new LogViewModel(_log),
      _localization);
  }
}
