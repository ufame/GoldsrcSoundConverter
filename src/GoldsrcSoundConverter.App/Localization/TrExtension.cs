using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;

namespace GoldsrcSoundConverter.App.Localization;

public sealed class TrExtension : MarkupExtension
{
  public TrExtension()
  {
  }

  public TrExtension(string key)
  {
    Key = key;
  }

  public string Key { get; set; } = string.Empty;

  public override object ProvideValue(IServiceProvider serviceProvider)
  {
    return new Binding(nameof(LocalizationService.Revision))
    {
      Source = LocalizationService.Current,
      Mode = BindingMode.OneWay,
      Converter = LocalizeConverter.Instance,
      ConverterParameter = Key,
    };
  }
}

public sealed class LocalizeConverter : IValueConverter
{
  public static LocalizeConverter Instance { get; } = new();

  public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
  {
    return LocalizationService.Current.Get(parameter as string ?? string.Empty);
  }

  public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
  {
    throw new NotSupportedException();
  }
}
