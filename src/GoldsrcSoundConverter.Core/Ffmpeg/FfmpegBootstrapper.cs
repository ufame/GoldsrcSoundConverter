using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using SharpCompress.Readers;

namespace GoldsrcSoundConverter.Core.Ffmpeg;

public sealed record BootstrapProgress(string Stage, double? Percent);

public sealed class FfmpegBootstrapper
{
  private static readonly FfmpegManifest Manifest = FfmpegManifestLoader.Load();
  private static readonly HttpClient Http = CreateHttpClient();

  public static string CurrentPlatformKey { get; } = ResolvePlatformKey();

  public static FfmpegPlatform Platform { get; } = Manifest.GetPlatform(CurrentPlatformKey);

  public static string Version => Manifest.Version;

  public static string DownloadUrl => Platform.Url;

  public static string ArchiveSha256 => Platform.Sha256;

  public static string FfmpegFileName => Platform.Ffmpeg;

  public static string FfprobeFileName => Platform.Ffprobe;

  public FfmpegBootstrapper(string? installDirectory = null)
  {
    InstallDirectory = installDirectory ?? DefaultInstallDirectory;
  }

  public static string DefaultInstallDirectory => Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "GoldsrcSoundConverter",
    "ffmpeg");

  public string InstallDirectory { get; }

  public string FfmpegPath => Path.Combine(InstallDirectory, FfmpegFileName);

  public string FfprobePath => Path.Combine(InstallDirectory, FfprobeFileName);

  public bool TryResolve(out string ffmpegPath, out string ffprobePath)
  {
    ffmpegPath = FfmpegPath;
    ffprobePath = FfprobePath;
    return File.Exists(ffmpegPath) && File.Exists(ffprobePath);
  }

  public static bool TryResolveCustom(string? customPath, out string ffmpegPath, out string ffprobePath)
  {
    return TryResolveCustom(customPath, out ffmpegPath, out ffprobePath, out _);
  }

  public static bool TryResolveCustom(
    string? customPath,
    out string ffmpegPath,
    out string ffprobePath,
    out string? error)
  {
    ffmpegPath = string.Empty;
    ffprobePath = string.Empty;
    error = null;

    if (string.IsNullOrWhiteSpace(customPath))
    {
      return false;
    }

    string? directory = null;
    if (File.Exists(customPath))
    {
      directory = Path.GetDirectoryName(customPath);
    }
    else if (Directory.Exists(customPath))
    {
      directory = customPath;
    }

    if (directory is null)
    {
      error = $"Указанный путь к FFmpeg не найден: {customPath}";
      return false;
    }

    string? missingFfprobe = null;
    foreach (var candidate in new[] { directory, Path.Combine(directory, "bin") })
    {
      var ffmpeg = FindBinary(candidate, FfmpegFileName);
      if (ffmpeg is null)
      {
        continue;
      }

      var ffprobe = FindBinary(candidate, FfprobeFileName);
      if (ffprobe is null)
      {
        missingFfprobe ??= $"Рядом с ffmpeg не найден ffprobe: {candidate}";
        continue;
      }

      ffmpegPath = ffmpeg;
      ffprobePath = ffprobe;
      return true;
    }

    error = missingFfprobe ?? $"В указанной папке не найден ffmpeg: {directory}";
    return false;
  }

  public async Task<(string Ffmpeg, string Ffprobe)> EnsureAsync(
    string? customPath,
    IProgress<BootstrapProgress>? progress,
    Action<string>? log,
    CancellationToken cancellationToken = default)
  {
    if (TryResolveCustom(customPath, out var customFfmpeg, out var customFfprobe, out var customError))
    {
      return (customFfmpeg, customFfprobe);
    }

    if (customError is not null)
    {
      throw new InvalidOperationException(customError);
    }

    if (TryResolve(out var installedFfmpeg, out var installedFfprobe))
    {
      return (installedFfmpeg, installedFfprobe);
    }

    Directory.CreateDirectory(InstallDirectory);
    var archivePath = Path.Combine(Path.GetTempPath(), $"gsc-ffmpeg-{Guid.NewGuid():N}.download");

    try
    {
      log?.Invoke($"Загрузка FFmpeg {Version}...");
      await DownloadAsync(DownloadUrl, archivePath, progress, cancellationToken).ConfigureAwait(false);

      progress?.Report(new BootstrapProgress("Проверка контрольной суммы", null));
      await VerifySha256Async(archivePath, cancellationToken).ConfigureAwait(false);

      progress?.Report(new BootstrapProgress("Распаковка FFmpeg", null));
      ExtractBinaries(archivePath, InstallDirectory);

      if (TryResolve(out var ffmpeg, out var ffprobe))
      {
        progress?.Report(new BootstrapProgress("FFmpeg готов", 1));
        log?.Invoke($"FFmpeg {Version} установлен: {ffmpeg}");
        return (ffmpeg, ffprobe);
      }

      throw new InvalidOperationException(
        $"В архиве не найдены {FfmpegFileName}/{FfprobeFileName}.");
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
      throw new InvalidOperationException(
        $"Не удалось установить FFmpeg {Version}: {ex.Message} "
        + "Укажите папку с ffmpeg вручную в настройках.",
        ex);
    }
    finally
    {
      TryDelete(archivePath);
    }
  }

  private static async Task DownloadAsync(
    string url,
    string destinationPath,
    IProgress<BootstrapProgress>? progress,
    CancellationToken cancellationToken)
  {
    using var response = await Http
      .GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
      .ConfigureAwait(false);
    response.EnsureSuccessStatusCode();

    var total = response.Content.Headers.ContentLength;
    await using var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
    await using var destination = new FileStream(
      destinationPath,
      FileMode.Create,
      FileAccess.Write,
      FileShare.None,
      bufferSize: 1 << 20,
      useAsync: true);

    var buffer = new byte[1 << 20];
    long received = 0;
    int read;
    while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
    {
      await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
      received += read;
      if (total is > 0)
      {
        progress?.Report(new BootstrapProgress(
          "Загрузка FFmpeg",
          Math.Clamp(received / (double)total.Value, 0, 1)));
      }
    }
  }

  private static async Task VerifySha256Async(string filePath, CancellationToken cancellationToken)
  {
    var actual = await Task.Run(() =>
    {
      using var stream = File.OpenRead(filePath);
      return Convert.ToHexString(SHA256.HashData(stream));
    }, cancellationToken).ConfigureAwait(false);

    if (!string.Equals(actual, ArchiveSha256, StringComparison.OrdinalIgnoreCase))
    {
      throw new InvalidOperationException(
        $"Контрольная сумма архива FFmpeg не совпала: ожидалась {ArchiveSha256}, получена {actual}.");
    }
  }

  private static void ExtractBinaries(string archivePath, string destinationDirectory)
  {
    Directory.CreateDirectory(destinationDirectory);

    var binaries = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
      FfmpegFileName,
      FfprobeFileName,
    };
    var extracted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    using var stream = File.OpenRead(archivePath);
    using var reader = ReaderFactory.Open(stream);
    while (reader.MoveToNextEntry())
    {
      if (reader.Entry.IsDirectory)
      {
        continue;
      }

      var key = reader.Entry.Key;
      if (string.IsNullOrEmpty(key))
      {
        continue;
      }

      var fileName = Path.GetFileName(key);
      var isBinary = binaries.Contains(fileName)
        || (OperatingSystem.IsWindows() && fileName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase));

      if (!isBinary)
      {
        continue;
      }

      var target = Path.Combine(destinationDirectory, fileName);
      using (var entryStream = reader.OpenEntryStream())
      using (var targetStream = File.Create(target))
      {
        entryStream.CopyTo(targetStream);
      }

      extracted.Add(fileName);
    }

    if (!extracted.Contains(FfmpegFileName) || !extracted.Contains(FfprobeFileName))
    {
      throw new InvalidOperationException(
        $"В архиве не найдены {FfmpegFileName}/{FfprobeFileName}.");
    }

    if (!OperatingSystem.IsWindows())
    {
      var mode = UnixFileMode.UserRead
        | UnixFileMode.UserWrite
        | UnixFileMode.UserExecute
        | UnixFileMode.GroupRead
        | UnixFileMode.GroupExecute
        | UnixFileMode.OtherRead
        | UnixFileMode.OtherExecute;

      foreach (var fileName in binaries)
      {
        File.SetUnixFileMode(Path.Combine(destinationDirectory, fileName), mode);
      }
    }
  }

  private static string? FindBinary(string directory, string fileName)
  {
    var exact = Path.Combine(directory, fileName);
    if (File.Exists(exact))
    {
      return exact;
    }

    if (!fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
    {
      var withExe = exact + ".exe";
      if (File.Exists(withExe))
      {
        return withExe;
      }
    }

    return null;
  }

  private static string ResolvePlatformKey()
  {
    if (RuntimeInformation.ProcessArchitecture != Architecture.X64)
    {
      throw new InvalidOperationException(
        $"Поддерживается только x64. Текущая архитектура: {RuntimeInformation.ProcessArchitecture}.");
    }

    if (OperatingSystem.IsWindows())
    {
      return "win-x64";
    }

    if (OperatingSystem.IsLinux())
    {
      return "linux-x64";
    }

    throw new InvalidOperationException(
      $"Платформа не поддерживается: {RuntimeInformation.OSDescription}.");
  }

  private static HttpClient CreateHttpClient()
  {
    var client = new HttpClient
    {
      Timeout = Timeout.InfiniteTimeSpan,
    };
    client.DefaultRequestHeaders.UserAgent.ParseAdd("GoldsrcSoundConverter/1.0");
    return client;
  }

  private static void TryDelete(string path)
  {
    try
    {
      if (File.Exists(path))
      {
        File.Delete(path);
      }
    }
    catch
    {
    }
  }
}
