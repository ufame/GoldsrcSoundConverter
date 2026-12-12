using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GoldsrcSoundConverter.App.ViewModels;

public static class TimeText
{
  public static string Format(double seconds)
  {
    var value = TimeSpan.FromSeconds(Math.Max(0, seconds));
    return value.TotalHours >= 1
      ? value.ToString(@"h\:mm\:ss\.fff", CultureInfo.InvariantCulture)
      : value.ToString(@"mm\:ss\.fff", CultureInfo.InvariantCulture);
  }
}

public sealed partial class DisplayOption<T> : ObservableObject
{
  public DisplayOption(string resourceKey, string display, T value)
  {
    ResourceKey = resourceKey;
    _display = display;
    Value = value;
  }

  public string ResourceKey { get; }

  [ObservableProperty]
  private string _display;

  public T Value { get; }

  public void RefreshDisplay(Func<string, string> resolve)
  {
    Display = resolve(ResourceKey);
  }
}
