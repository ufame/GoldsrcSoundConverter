using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GoldsrcSoundConverter.App.Composition;
using GoldsrcSoundConverter.App.Infrastructure.FilePicker;
using GoldsrcSoundConverter.App.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GoldsrcSoundConverter.App;

public partial class App : Application
{
  private IHost? _host;
  private IServiceScope? _windowScope;

  public override void Initialize()
  {
    AvaloniaXamlLoader.Load(this);
  }

  public override void OnFrameworkInitializationCompleted()
  {
    if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
    {
      var builder = Host.CreateApplicationBuilder();
      builder.Services.AddGoldsrcSoundConverter();

      _host = builder.Build();
      _host.Start();

      // Create the localization service before main window XAML is loaded.
      _host.Services.GetRequiredService<ILocalizationService>();

      _windowScope = _host.Services.CreateScope();
      var window = _windowScope.ServiceProvider.GetRequiredService<MainWindow>();
      _windowScope.ServiceProvider.GetRequiredService<TopLevelAccessor>().TopLevel = window;

      desktop.MainWindow = window;
      desktop.Exit += (_, _) => DisposeHost();
    }

    base.OnFrameworkInitializationCompleted();
  }

  private void DisposeHost()
  {
    _windowScope?.Dispose();
    _windowScope = null;

    if (_host is not null)
    {
      _host.StopAsync().GetAwaiter().GetResult();
      _host.Dispose();
      _host = null;
    }
  }
}
