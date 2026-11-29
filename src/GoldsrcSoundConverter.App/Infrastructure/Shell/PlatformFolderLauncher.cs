namespace GoldsrcSoundConverter.App.Infrastructure.Shell;

using System.Diagnostics;

public sealed class PlatformFolderLauncher : IFolderLauncher
{
  public void Open(string path)
  {
    if (OperatingSystem.IsWindows())
    {
      Process.Start(new ProcessStartInfo
      {
        FileName = path,
        UseShellExecute = true,
      });
      return;
    }

    var command = OperatingSystem.IsMacOS() ? "open" : "xdg-open";
    Process.Start(new ProcessStartInfo
    {
      FileName = command,
      ArgumentList = { path },
      UseShellExecute = false,
    });
  }
}
