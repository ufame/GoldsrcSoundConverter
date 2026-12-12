using System.ComponentModel;
using System.Globalization;
using System.Resources;
using GoldsrcSoundConverter.Core.Settings;

namespace GoldsrcSoundConverter.App.Localization;

public sealed class LocalizationService : ILocalizationService
{
  private const string ResourceBaseName = "GoldsrcSoundConverter.App.Localization.Strings";
  private const string DefaultLanguageCode = "ru";

  private static readonly ResourceManager Resources =
    new(ResourceBaseName, typeof(LocalizationService).Assembly);

  private static readonly LanguageOption[] SupportedLanguages =
  [
    new("ru", "Русский", "ru-RU"),
    new("en", "English", "en-US"),
  ];

  private static LocalizationService? _current;

  private readonly bool _updateThreadCulture;
  private CultureInfo _culture = CultureInfo.GetCultureInfo("ru-RU");
  private LanguageOption _currentLanguage = SupportedLanguages[0];
  private int _revision;

  public LocalizationService(ISettingsStore settingsStore)
  {
    ArgumentNullException.ThrowIfNull(settingsStore);
    _updateThreadCulture = true;
    Initialize(ResolveLanguageCode(settingsStore.Load().Language, CultureInfo.CurrentUICulture));
    _current = this;
  }

  internal LocalizationService(string? languageCode, bool updateThreadCulture = false)
  {
    _updateThreadCulture = updateThreadCulture;
    Initialize(ResolveLanguageCode(languageCode, CultureInfo.CurrentUICulture));
  }

  public static LocalizationService Current => _current ??= new LocalizationService(DefaultLanguageCode);

  internal static ResourceManager ResourceManager => Resources;

  public IReadOnlyList<LanguageOption> Languages => SupportedLanguages;

  public LanguageOption CurrentLanguage => _currentLanguage;

  public string LanguageCode => _currentLanguage.Code;

  public int Revision => _revision;

  public string this[string key] => Get(key);

  public event PropertyChangedEventHandler? PropertyChanged;

  public event EventHandler? LanguageChanged;

  internal static string ResolveLanguageCode(string? code, CultureInfo uiCulture)
  {
    if (!string.IsNullOrWhiteSpace(code))
    {
      var requested = SupportedLanguages.FirstOrDefault(
        language => string.Equals(language.Code, code, StringComparison.OrdinalIgnoreCase));
      if (requested is not null)
      {
        return requested.Code;
      }
    }

    var detected = SupportedLanguages.FirstOrDefault(
      language => string.Equals(language.Code, uiCulture.TwoLetterISOLanguageName, StringComparison.OrdinalIgnoreCase));
    return detected?.Code ?? DefaultLanguageCode;
  }

  public string Get(string key)
  {
    if (string.IsNullOrEmpty(key))
    {
      return string.Empty;
    }

    var value = Resources.GetString(key, _culture);
    return string.IsNullOrEmpty(value) ? key : value;
  }

  public string Format(string key, params object?[] args)
  {
    return string.Format(_culture, Get(key), args);
  }

  public void SetLanguage(string code)
  {
    var resolved = ResolveLanguageCode(code, CultureInfo.CurrentUICulture);
    if (string.Equals(resolved, _currentLanguage.Code, StringComparison.Ordinal))
    {
      return;
    }

    ApplyLanguage(resolved);
    _revision++;
    OnPropertyChanged(nameof(Revision));
    LanguageChanged?.Invoke(this, EventArgs.Empty);
  }

  private void Initialize(string code)
  {
    ApplyLanguage(code);
    _revision = 0;
  }

  private void ApplyLanguage(string code)
  {
    _currentLanguage = SupportedLanguages.First(
      language => string.Equals(language.Code, code, StringComparison.Ordinal));
    _culture = CultureInfo.GetCultureInfo(_currentLanguage.CultureName);

    if (!_updateThreadCulture)
    {
      return;
    }

    CultureInfo.DefaultThreadCurrentCulture = _culture;
    CultureInfo.DefaultThreadCurrentUICulture = _culture;
    CultureInfo.CurrentCulture = _culture;
    CultureInfo.CurrentUICulture = _culture;
  }

  private void OnPropertyChanged(string propertyName)
  {
    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
  }
}
