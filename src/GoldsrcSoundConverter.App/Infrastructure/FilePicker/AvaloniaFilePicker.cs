using Avalonia.Platform.Storage;
using GoldsrcSoundConverter.App.Localization;
using GoldsrcSoundConverter.Core.Files;

namespace GoldsrcSoundConverter.App.Infrastructure.FilePicker;

public sealed class AvaloniaFilePicker : IFilePicker
{
  private readonly TopLevelAccessor _topLevel;
  private readonly ILocalizationService _localization;

  public AvaloniaFilePicker(TopLevelAccessor topLevel, ILocalizationService localization)
  {
    _topLevel = topLevel;
    _localization = localization;
  }

  public async Task<IReadOnlyList<string>> PickFilesAsync()
  {
    var storage = GetStorage();
    if (storage is null)
    {
      return Array.Empty<string>();
    }

    var audioFilter = new FilePickerFileType(_localization["Dialog_AudioAndVideo"])
    {
      Patterns = AudioFileTypes.Patterns.ToArray(),
    };

    var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
    {
      Title = _localization["Dialog_ChooseAudioFiles"],
      AllowMultiple = true,
      FileTypeFilter = new[] { audioFilter, FilePickerFileTypes.All },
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

  public async Task<string?> PickFolderAsync(string? title = null, string? initialDirectory = null)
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
      Title = title ?? _localization["Dialog_ChooseFolder"],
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
