using GoldsrcSoundConverter.App.Infrastructure.FilePicker;

namespace GoldsrcSoundConverter.Tests.Fakes;

public sealed class FakeFilePicker : IFilePicker
{
  public IReadOnlyList<string> FilesToPick { get; set; } = Array.Empty<string>();

  public string? FileToPick { get; set; }

  public string? FolderToPick { get; set; }

  public int PickFilesCount { get; private set; }

  public int PickFolderCount { get; private set; }

  public List<string> FolderTitles { get; } = new();

  public Task<IReadOnlyList<string>> PickFilesAsync()
  {
    PickFilesCount++;
    return Task.FromResult(FilesToPick);
  }

  public Task<string?> PickFileAsync(string title, string patterns)
  {
    return Task.FromResult(FileToPick);
  }

  public Task<string?> PickFolderAsync(string? title = null, string? initialDirectory = null)
  {
    PickFolderCount++;
    FolderTitles.Add(title ?? string.Empty);
    return Task.FromResult(FolderToPick);
  }
}
