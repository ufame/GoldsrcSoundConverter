namespace GoldsrcSoundConverter.Core.Files;

/// <summary>
/// File system rules that differ between Windows and Linux. Windows paths are
/// case-insensitive, Linux paths are not; comparisons and cache keys must follow
/// the file system the app is running on.
/// </summary>
public static class PathSemantics
{
  public static bool IsCaseSensitive => !OperatingSystem.IsWindows();

  public static StringComparison Comparison => IsCaseSensitive
    ? StringComparison.Ordinal
    : StringComparison.OrdinalIgnoreCase;

  public static StringComparer Comparer => IsCaseSensitive
    ? StringComparer.Ordinal
    : StringComparer.OrdinalIgnoreCase;

  public static bool AreEqual(string? first, string? second)
  {
    return string.Equals(first, second, Comparison);
  }

  public static string Normalize(string path)
  {
    var fullPath = Path.GetFullPath(path);
    return IsCaseSensitive ? fullPath : fullPath.ToLowerInvariant();
  }
}
