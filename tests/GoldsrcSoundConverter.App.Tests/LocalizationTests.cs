using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.App.Services;
using GoldsrcSoundConverter.App.ViewModels;
using GoldsrcSoundConverter.Core.Models;
using GoldsrcSoundConverter.Tests.Fakes;
using Xunit;

namespace GoldsrcSoundConverter.Tests;

public sealed class LocalizationTests
{
  private static readonly Regex PlaceholderPattern =
    new(@"\{(\d+)(?::[^}]*)?\}", RegexOptions.Compiled);

  [Fact]
  public void RussianAndEnglishResourcesHaveSameKeysAndPlaceholders()
  {
    var russian = ReadResourceSet(new CultureInfo("ru"));
    var english = ReadResourceSet(new CultureInfo("en"));

    Assert.NotEmpty(russian);
    Assert.Equal(russian.Keys.Order(), english.Keys.Order());

    foreach (var key in russian.Keys)
    {
      Assert.True(
        english.TryGetValue(key, out var englishValue),
        $"В английском resx нет ключа {key}.");
      Assert.True(
        russian.TryGetValue(key, out var russianValue),
        $"В русском resx нет ключа {key}.");
      Assert.Equal(
        ReadPlaceholders(russianValue),
        ReadPlaceholders(englishValue));
    }
  }

  [Fact]
  public void EveryXamlLocalizationKeyExists()
  {
    var xamlPath = Path.Combine(AppContext.BaseDirectory, "MainWindow.axaml");
    Assert.True(File.Exists(xamlPath), $"Не найден {xamlPath}");
    var keys = Regex
      .Matches(File.ReadAllText(xamlPath), @"\{loc:Tr ([A-Za-z0-9_]+)\}")
      .Select(match => match.Groups[1].Value)
      .Distinct()
      .ToArray();
    var localization = TestLocalization.Create("ru");

    Assert.NotEmpty(keys);
    foreach (var key in keys)
    {
      Assert.NotEqual(key, localization[key]);
    }
  }

  [Fact]
  public void EveryPresetHasLocalizedName()
  {
    var localization = TestLocalization.Create("ru");

    foreach (var preset in Cs16Presets.All)
    {
      var key = $"Preset_{preset.Id}";
      Assert.NotEqual(key, localization[key]);
    }
  }

  [Fact]
  public void SwitchingLanguageUpdatesStringsAndRaisesEvents()
  {
    var localization = TestLocalization.Create("ru");
    var changes = 0;
    localization.LanguageChanged += (_, _) => changes++;

    Assert.Equal("Готово", localization["Status_Ready"]);

    localization.SetLanguage("en");

    Assert.Equal("Ready", localization["Status_Ready"]);
    Assert.Equal("en", localization.LanguageCode);
    Assert.Equal(1, changes);
    Assert.Equal(1, localization.Revision);
  }

  [Fact]
  public void LanguageDetectionUsesSupportedCultureAndFallsBackToRussian()
  {
    Assert.Equal("en", LocalizationService.ResolveLanguageCode(null, new CultureInfo("en-US")));
    Assert.Equal("ru", LocalizationService.ResolveLanguageCode(null, new CultureInfo("ru-RU")));
    Assert.Equal("ru", LocalizationService.ResolveLanguageCode(null, new CultureInfo("de-DE")));
    Assert.Equal("en", LocalizationService.ResolveLanguageCode("EN", new CultureInfo("ru-RU")));
    Assert.Equal("en", LocalizationService.ResolveLanguageCode("de", new CultureInfo("en-US")));
  }

  [Fact]
  public void PresetDisplayNameUpdatesAfterLanguageChange()
  {
    var localization = TestLocalization.Create("ru");
    var preset = new PresetItem(Cs16Presets.ById("wav-sound")!, localization);

    Assert.Contains("звуки", preset.DisplayName);

    localization.SetLanguage("en");
    preset.RefreshLocalization();

    Assert.Contains("sounds", preset.DisplayName);
  }

  [Fact]
  public void QueueItemStatusAndInfoUseCurrentLanguage()
  {
    var localization = TestLocalization.Create("ru");
    var item = new QueueItemViewModel("clip.wav", null, localization)
    {
      Info = new AudioInfo(
        "clip.wav",
        "wav",
        "pcm_s16le",
        TimeSpan.FromSeconds(1),
        22050,
        1,
        352800,
        1000),
    };

    Assert.Equal("В очереди", item.StatusText);
    Assert.Contains("Гц", item.InfoText);

    localization.SetLanguage("en");
    item.RefreshLocalization();

    Assert.Equal("Queued", item.StatusText);
    Assert.Contains("Hz", item.InfoText);
  }

  [Fact]
  public void LanguageChangePersistsInSettings()
  {
    var settings = new FakeSettingsStore();
    var localization = TestLocalization.Create("ru");
    var filePicker = new FakeFilePicker();
    var folderLauncher = new FakeFolderLauncher();
    var conversionService = new FakeConversionService();
    var log = new LogBuffer();
    var queue = new QueueManager(conversionService, log, localization);
    var queueVm = new QueueViewModel(
      queue,
      filePicker,
      new WaveformLoader(conversionService, log, localization),
      localization);
    var outputDirectory = new OutputDirectoryProvider();
    var conversion = new ConversionViewModel(
      queueVm,
      filePicker,
      conversionService,
      new ConversionRequestFactory(),
      new ConversionRunController(conversionService, log),
      log,
      outputDirectory,
      localization);
    var presets = new PresetViewModel(conversion, new PresetCatalog(), localization);
    var viewModel = new SettingsViewModel(
      settings,
      filePicker,
      folderLauncher,
      conversion,
      presets,
      log,
      outputDirectory,
      localization);

    viewModel.SelectedLanguage = viewModel.Languages.Single(language => language.Code == "en");

    Assert.Equal("en", localization.LanguageCode);
    Assert.Equal("en", settings.LastSaved?.Language);
  }

  private static Dictionary<string, string> ReadResourceSet(CultureInfo culture)
  {
    var resourceSet = LocalizationService.ResourceManager.GetResourceSet(
      culture,
      createIfNotExists: true,
      tryParents: false);

    Assert.NotNull(resourceSet);

    return resourceSet
      .Cast<DictionaryEntry>()
      .ToDictionary(
        entry => (string)entry.Key,
        entry => (string?)entry.Value ?? string.Empty);
  }

  private static string[] ReadPlaceholders(string value)
  {
    return PlaceholderPattern
      .Matches(value)
      .Select(match => match.Groups[1].Value)
      .Order()
      .ToArray();
  }
}
