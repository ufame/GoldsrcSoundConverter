using GoldsrcSoundConverter.App.Localization;

namespace GoldsrcSoundConverter.Tests.Fakes;

internal static class TestLocalization
{
  public static ILocalizationService Create(string code = "ru")
  {
    return new LocalizationService(code, updateThreadCulture: false);
  }
}
