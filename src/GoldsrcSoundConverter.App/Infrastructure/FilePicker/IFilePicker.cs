namespace GoldsrcSoundConverter.App.Infrastructure.FilePicker;

public interface IFilePicker
{
  Task<IReadOnlyList<string>> PickFilesAsync();

  Task<string?> PickFileAsync(string title, string patterns);

  Task<string?> PickFolderAsync(string title = "Выберите папку", string? initialDirectory = null);
}
