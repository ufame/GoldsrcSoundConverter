namespace GoldsrcSoundConverter.App.Infrastructure.FilePicker;

public interface IFilePicker
{
  Task<IReadOnlyList<string>> PickFilesAsync();

  Task<string?> PickFileAsync(string title, string patterns);

  Task<string?> PickFolderAsync(string? title = null, string? initialDirectory = null);
}
