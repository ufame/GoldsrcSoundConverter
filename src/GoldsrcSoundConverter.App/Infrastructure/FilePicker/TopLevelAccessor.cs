using Avalonia.Controls;

namespace GoldsrcSoundConverter.App.Infrastructure.FilePicker;

/// <summary>
/// Holds the current window so infrastructure services can access Avalonia
/// platform services without depending on the view model or creating a DI cycle.
/// </summary>
public sealed class TopLevelAccessor
{
  public TopLevel? TopLevel { get; set; }
}
