using Avalonia.Platform.Storage;
using GoldsrcSoundConverter.Core.Files;

namespace GoldsrcSoundConverter.App.Infrastructure.FilePicker;

public sealed class AvaloniaFilePicker : IFilePicker
{
  private static readonly FilePickerFileType AudioFilter = new("Аудио и видео")
  {
    Patterns = AudioFileTypes.Patterns.ToArray(),
  };

  private readonly TopLevelAccessor _topLevel;

  public AvaloniaFilePicker(TopLevelAccessor topLevel)
  {
    _topLevel = topLevel;
  }

  public async Task<IReadOnlyList<string>> PickFilesAsync()
  {
    var storage = GetStorage();
    if (storage is null)
    {
      return Array.Empty<string>();
    }

    var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
    {
      Title = "Выберите звуковые файлы",
      AllowMultiple = true,
      FileTypeFilter = new[] { AudioFilter, FilePickerFileTypes.All },
    }).ConfigureAwait(true);

    return files
      .Select(GetLocalPath)
      .Where(path => path is not null)
      .Select(path => path!)
      .ToArray();
  }

  public async Task<string?> PickFileAsync(string title, string patterns)
  {
    var storage = GetStorage();
    if (storage is null)
    {
      return null;
    }

    var filter = new FilePickerFileType(title)
    {
      Patterns = patterns.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
    };

    var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
    {
      Title = title,
      AllowMultiple = false,
      FileTypeFilter = new[] { filter, FilePickerFileTypes.All },
    }).ConfigureAwait(true);

    return files.Select(GetLocalPath).FirstOrDefault(path => path is not null);
  }

  public async Task<string?> PickFolderAsync(string title = "Выберите папку", string? initialDirectory = null)
  {
    var storage = GetStorage();
    if (storage is null)
    {
      return null;
    }

    IStorageFolder? suggestedStart = null;
    if (!string.IsNullOrWhiteSpace(initialDirectory) && Directory.Exists(initialDirectory))
    {
      suggestedStart = await storage.TryGetFolderFromPathAsync(initialDirectory).ConfigureAwait(true);
    }

    var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions
    {
      Title = title,
      AllowMultiple = false,
      SuggestedStartLocation = suggestedStart,
    }).ConfigureAwait(true);

    return folders.Select(GetLocalPath).FirstOrDefault(path => path is not null);
  }

  private IStorageProvider? GetStorage()
  {
    return _topLevel.TopLevel?.StorageProvider;
  }

  private static string? GetLocalPath(IStorageItem item)
  {
    return item.Path is { IsAbsoluteUri: true, IsFile: true } path
      ? path.LocalPath
      : null;
  }
}
