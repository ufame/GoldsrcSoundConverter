using System.Collections.Specialized;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using GoldsrcSoundConverter.App.ViewModels;

namespace GoldsrcSoundConverter.App;

public partial class MainWindow : Window
{
  private readonly MainViewModel _viewModel;

  public MainWindow(MainViewModel viewModel)
  {
    InitializeComponent();
    _viewModel = viewModel;
    DataContext = _viewModel;
    Width = _viewModel.Settings.InitialWindowWidth;
    Height = _viewModel.Settings.InitialWindowHeight;
    _viewModel.Log.Entries.CollectionChanged += OnLogEntriesChanged;
  }

  protected override void OnClosed(EventArgs e)
  {
    _viewModel.Log.Entries.CollectionChanged -= OnLogEntriesChanged;
    base.OnClosed(e);
  }

  private void OnWindowClosing(object? sender, WindowClosingEventArgs e)
  {
    _viewModel.Settings.SaveWithWindow(Width, Height);
  }

  private void OnLogEntriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
  {
    if (e.Action != NotifyCollectionChangedAction.Add || LogList.ItemCount == 0)
    {
      return;
    }

    Dispatcher.UIThread.Post(() =>
    {
      if (LogList.ItemCount > 0)
      {
        LogList.ScrollIntoView(LogList.ItemCount - 1);
      }
    });
  }

  private void OnWindowDragOver(object? sender, DragEventArgs e)
  {
    e.DragEffects = e.DataTransfer.Contains(DataFormat.File)
      ? DragDropEffects.Copy
      : DragDropEffects.None;
    e.Handled = true;
  }

  private void OnWindowDrop(object? sender, DragEventArgs e)
  {
    var files = e.DataTransfer.TryGetFiles();
    if (files is null)
    {
      return;
    }

    var paths = files
      .Select(item => item.Path?.LocalPath)
      .Where(path => !string.IsNullOrEmpty(path))
      .Select(path => path!)
      .ToArray();

    if (paths.Length > 0)
    {
      _viewModel.Queue.AddPaths(paths);
    }
  }
}
