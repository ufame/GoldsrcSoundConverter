using System.ComponentModel;

namespace GoldsrcSoundConverter.App.Localization;

public interface ILocalizationService : INotifyPropertyChanged
{
  IReadOnlyList<LanguageOption> Languages { get; }

  LanguageOption CurrentLanguage { get; }

  string LanguageCode { get; }

  int Revision { get; }

  string this[string key] { get; }

  string Get(string key);

  string Format(string key, params object?[] args);

  void SetLanguage(string code);

  event EventHandler? LanguageChanged;
}
