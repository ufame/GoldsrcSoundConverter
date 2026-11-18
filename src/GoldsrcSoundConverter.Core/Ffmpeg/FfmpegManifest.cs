using System.Text.Json;
using System.Text.Json.Serialization;

namespace GoldsrcSoundConverter.Core.Ffmpeg;

public sealed record FfmpegManifest(
  [property: JsonPropertyName("version")] string Version,
  [property: JsonPropertyName("platforms")] IReadOnlyDictionary<string, FfmpegPlatform> Platforms);

public sealed record FfmpegPlatform(
  [property: JsonPropertyName("url")] string Url,
  [property: JsonPropertyName("sha256")] string Sha256,
  [property: JsonPropertyName("archive")] string Archive,
  [property: JsonPropertyName("ffmpeg")] string Ffmpeg,
  [property: JsonPropertyName("ffprobe")] string Ffprobe);

public static class FfmpegManifestLoader
{
  public const string ResourceName = "GoldsrcSoundConverter.FfmpegManifest.json";

  private static readonly JsonSerializerOptions Options = new()
  {
    PropertyNameCaseInsensitive = true,
  };

  public static FfmpegManifest Load()
  {
    using var stream = typeof(FfmpegManifestLoader).Assembly.GetManifestResourceStream(ResourceName)
      ?? throw new InvalidOperationException($"Ресурс {ResourceName} не найден в сборке.");

    var manifest = JsonSerializer.Deserialize<FfmpegManifest>(stream, Options)
      ?? throw new InvalidOperationException("Манифест FFmpeg пуст.");

    if (string.IsNullOrWhiteSpace(manifest.Version) || manifest.Platforms.Count == 0)
    {
      throw new InvalidOperationException("Манифест FFmpeg содержит некорректные данные.");
    }

    foreach (var (key, platform) in manifest.Platforms)
    {
      if (string.IsNullOrWhiteSpace(key)
        || string.IsNullOrWhiteSpace(platform.Url)
        || platform.Sha256.Length != 64
        || string.IsNullOrWhiteSpace(platform.Archive)
        || string.IsNullOrWhiteSpace(platform.Ffmpeg)
        || string.IsNullOrWhiteSpace(platform.Ffprobe))
      {
        throw new InvalidOperationException($"Платформа {key} в манифесте FFmpeg заполнена некорректно.");
      }
    }

    return manifest;
  }
}

public static class FfmpegManifestExtensions
{
  public static FfmpegPlatform GetPlatform(this FfmpegManifest manifest, string key)
  {
    return manifest.Platforms.TryGetValue(key, out var platform)
      ? platform
      : throw new InvalidOperationException(
        $"В манифесте FFmpeg нет платформы {key}. Доступны: {string.Join(", ", manifest.Platforms.Keys)}.");
  }
}
