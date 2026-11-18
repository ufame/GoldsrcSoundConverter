namespace GoldsrcSoundConverter.Core.Files;

public static class AudioFileTypes
{
  private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
  {
    ".wav", ".wave", ".mp3", ".ogg", ".oga", ".opus", ".flac", ".m4a", ".aac",
    ".wma", ".aif", ".aiff", ".mka", ".mp2", ".mpa", ".ac3", ".wv", ".ape",
    ".mp4", ".mkv", ".mov", ".avi", ".webm",
  };

  /// <summary>
  /// Glob patterns for native file pickers. Sorted for a stable dialog filter.
  /// </summary>
  public static IReadOnlyList<string> Patterns { get; } = SupportedExtensions
    .OrderBy(extension => extension, StringComparer.Ordinal)
    .Select(extension => "*" + extension)
    .ToArray();

  public static bool IsSupported(string path)
  {
    return SupportedExtensions.Contains(Path.GetExtension(path));
  }
}
