using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using GoldsrcSoundConverter.Core.Audio;

namespace GoldsrcSoundConverter.App.Controls;

public sealed class WaveformControl : Control
{
  private const double HandleHitRadius = 8;
  private const double DragThresholdPixels = 3;
  private const double MinSelectionSeconds = 0.005;

  private static readonly IBrush BackgroundBrush = CreateBrush(Color.FromRgb(0x10, 0x12, 0x15));
  private static readonly IBrush WaveBrush = CreateBrush(Color.FromRgb(0x4F, 0xC3, 0xF7));
  private static readonly IBrush CenterLineBrush = CreateBrush(Color.FromRgb(0x2A, 0x2E, 0x35));
  private static readonly IBrush SelectionBrush = CreateBrush(Color.FromArgb(0x33, 0x4F, 0xC3, 0xF7));
  private static readonly IBrush SelectionBorderBrush = CreateBrush(Color.FromRgb(0xFF, 0xB7, 0x4D));
  private static readonly IBrush PlayheadBrush = CreateBrush(Color.FromRgb(0xFF, 0x52, 0x52));
  private static readonly IBrush BorderBrush = CreateBrush(Color.FromRgb(0x36, 0x3D, 0x4A));
  private static readonly IBrush MutedTextBrush = CreateBrush(Color.FromRgb(0x99, 0xA1, 0xAD));

  private static readonly Cursor ArrowCursor = new(StandardCursorType.Arrow);
  private static readonly Cursor ResizeCursor = new(StandardCursorType.SizeWestEast);
  private static readonly Cursor MoveCursor = new(StandardCursorType.SizeAll);
  private static readonly Cursor SelectCursor = new(StandardCursorType.Cross);

  public string? PlaceholderText
  {
    get => GetValue(PlaceholderTextProperty);
    set => SetValue(PlaceholderTextProperty, value);
  }

  private enum DragMode
  {
    None,
    PendingSelect,
    Start,
    End,
    Move,
    Select,
  }

  private DragMode _dragMode;
  private bool _dragMoved;
  private double _dragOffset;
  private double _anchorTime;
  private Point _pressPoint;
  private double _pressSelectionStart;
  private double _pressSelectionEnd;

  public static readonly StyledProperty<WaveformData?> WaveformProperty =
    AvaloniaProperty.Register<WaveformControl, WaveformData?>(nameof(Waveform));

  public static readonly StyledProperty<double> DurationSecondsProperty =
    AvaloniaProperty.Register<WaveformControl, double>(nameof(DurationSeconds));

  public static readonly StyledProperty<double> SelectionStartSecondsProperty =
    AvaloniaProperty.Register<WaveformControl, double>(
      nameof(SelectionStartSeconds),
      defaultBindingMode: BindingMode.TwoWay);

  public static readonly StyledProperty<double> SelectionEndSecondsProperty =
    AvaloniaProperty.Register<WaveformControl, double>(
      nameof(SelectionEndSeconds),
      defaultBindingMode: BindingMode.TwoWay);

  public static readonly StyledProperty<double> PositionSecondsProperty =
    AvaloniaProperty.Register<WaveformControl, double>(nameof(PositionSeconds));

  public static readonly StyledProperty<System.Windows.Input.ICommand?> SeekCommandProperty =
    AvaloniaProperty.Register<WaveformControl, System.Windows.Input.ICommand?>(nameof(SeekCommand));

  public static readonly StyledProperty<string?> PlaceholderTextProperty =
    AvaloniaProperty.Register<WaveformControl, string?>(nameof(PlaceholderText));

  static WaveformControl()
  {
    AffectsRender<WaveformControl>(
      WaveformProperty,
      DurationSecondsProperty,
      SelectionStartSecondsProperty,
      SelectionEndSecondsProperty,
      PositionSecondsProperty,
      PlaceholderTextProperty);
  }

  public WaveformData? Waveform
  {
    get => GetValue(WaveformProperty);
    set => SetValue(WaveformProperty, value);
  }

  public double DurationSeconds
  {
    get => GetValue(DurationSecondsProperty);
    set => SetValue(DurationSecondsProperty, value);
  }

  public double SelectionStartSeconds
  {
    get => GetValue(SelectionStartSecondsProperty);
    set => SetValue(SelectionStartSecondsProperty, value);
  }

  public double SelectionEndSeconds
  {
    get => GetValue(SelectionEndSecondsProperty);
    set => SetValue(SelectionEndSecondsProperty, value);
  }

  public double PositionSeconds
  {
    get => GetValue(PositionSecondsProperty);
    set => SetValue(PositionSecondsProperty, value);
  }

  public System.Windows.Input.ICommand? SeekCommand
  {
    get => GetValue(SeekCommandProperty);
    set => SetValue(SeekCommandProperty, value);
  }

  private double EffectiveDuration => DurationSeconds > 0
    ? DurationSeconds
    : Waveform?.Duration.TotalSeconds ?? 0;

  public override void Render(DrawingContext context)
  {
    base.Render(context);

    var width = Bounds.Width;
    var height = Bounds.Height;
    if (width <= 1 || height <= 1)
    {
      return;
    }

    context.DrawRectangle(BackgroundBrush, new Pen(BorderBrush, 1), new Rect(0, 0, width, height));

    var duration = EffectiveDuration;
    if (Waveform is null || duration <= 0)
    {
      DrawPlaceholder(context, width, height);
      return;
    }

    var middle = height / 2;
    context.DrawLine(new Pen(CenterLineBrush, 1), new Point(0, middle), new Point(width, middle));

    DrawWaveform(context, width, height);
    DrawSelection(context, width, height, duration);
    DrawPlayhead(context, width, height, duration);
  }

  protected override void OnPointerPressed(PointerPressedEventArgs e)
  {
    base.OnPointerPressed(e);

    var point = e.GetCurrentPoint(this);
    if (!point.Properties.IsLeftButtonPressed)
    {
      return;
    }

    var duration = EffectiveDuration;
    if (Waveform is null || duration <= 0)
    {
      return;
    }

    var position = e.GetPosition(this);
    var x = position.X;
    var time = TimeAt(x, duration);

    if (e.ClickCount == 2)
    {
      _dragMode = DragMode.None;
      _dragMoved = false;
      SelectionStartSeconds = 0;
      SelectionEndSeconds = duration;
      InvalidateVisual();
      e.Handled = true;
      return;
    }

    _pressPoint = position;
    _pressSelectionStart = SelectionStartSeconds;
    _pressSelectionEnd = SelectionEndSeconds;
    _dragMoved = false;

    var startX = TimeToX(SelectionStartSeconds, duration);
    var endX = TimeToX(SelectionEndSeconds, duration);
    var hasSelection = SelectionEndSeconds - SelectionStartSeconds > 0.0005;

    if (Math.Abs(x - startX) <= HandleHitRadius)
    {
      _dragMode = DragMode.Start;
    }
    else if (Math.Abs(x - endX) <= HandleHitRadius)
    {
      _dragMode = DragMode.End;
    }
    else if (hasSelection && time > SelectionStartSeconds && time < SelectionEndSeconds)
    {
      _dragMode = DragMode.Move;
      _dragOffset = time - SelectionStartSeconds;
    }
    else
    {
      _dragMode = DragMode.PendingSelect;
      _anchorTime = time;
    }

    e.Pointer.Capture(this);
    e.Handled = true;
  }

  protected override void OnPointerMoved(PointerEventArgs e)
  {
    base.OnPointerMoved(e);

    var duration = EffectiveDuration;
    if (duration <= 0)
    {
      return;
    }

    var position = e.GetPosition(this);
    if (!ReferenceEquals(e.Pointer.Captured, this))
    {
      UpdateCursor(position, duration);
      return;
    }

    if (_dragMode == DragMode.None)
    {
      return;
    }

    if (!_dragMoved)
    {
      if (Math.Abs(position.X - _pressPoint.X) < DragThresholdPixels)
      {
        return;
      }

      _dragMoved = true;
      if (_dragMode == DragMode.PendingSelect)
      {
        _dragMode = DragMode.Select;
        _anchorTime = TimeAt(_pressPoint.X, duration);
      }
    }

    var time = TimeAt(position.X, duration);

    switch (_dragMode)
    {
      case DragMode.Start:
        SelectionStartSeconds = Math.Clamp(time, 0, Math.Max(0, SelectionEndSeconds - MinSelectionSeconds));
        break;
      case DragMode.End:
        SelectionEndSeconds = Math.Clamp(
          time,
          Math.Min(duration, SelectionStartSeconds + MinSelectionSeconds),
          duration);
        break;
      case DragMode.Move:
      {
        var length = SelectionEndSeconds - SelectionStartSeconds;
        var newStart = Math.Clamp(time - _dragOffset, 0, Math.Max(0, duration - length));
        SelectionStartSeconds = newStart;
        SelectionEndSeconds = newStart + length;
        break;
      }
      case DragMode.Select:
        if (time < _anchorTime)
        {
          SelectionStartSeconds = time;
          SelectionEndSeconds = _anchorTime;
        }
        else
        {
          SelectionStartSeconds = _anchorTime;
          SelectionEndSeconds = time;
        }

        break;
    }

    InvalidateVisual();
  }

  protected override void OnPointerReleased(PointerReleasedEventArgs e)
  {
    base.OnPointerReleased(e);

    if (e.InitialPressMouseButton != MouseButton.Left)
    {
      return;
    }

    var mode = _dragMode;
    _dragMode = DragMode.None;
    e.Pointer.Capture(null);

    if (mode == DragMode.None)
    {
      return;
    }

    if (!_dragMoved)
    {
      // A plain click only moves the cursor; the trim range stays untouched.
      SeekTo(TimeAt(e.GetPosition(this).X, EffectiveDuration));
    }
    else if (mode == DragMode.Select
      && SelectionEndSeconds - SelectionStartSeconds < MinSelectionSeconds)
    {
      // A micro-drag must not leave an invalid (zero-length) trim range.
      SelectionStartSeconds = _pressSelectionStart;
      SelectionEndSeconds = _pressSelectionEnd;
    }

    InvalidateVisual();
  }

  protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
  {
    _dragMode = DragMode.None;
    _dragMoved = false;
    base.OnPointerCaptureLost(e);
  }

  protected override void OnPointerExited(PointerEventArgs e)
  {
    base.OnPointerExited(e);

    if (!ReferenceEquals(e.Pointer.Captured, this))
    {
      Cursor = ArrowCursor;
    }
  }

  private void SeekTo(double seconds)
  {
    if (SeekCommand is { } command && command.CanExecute(seconds))
    {
      command.Execute(seconds);
    }
  }

  private void UpdateCursor(Point position, double duration)
  {
    var x = position.X;
    var startX = TimeToX(SelectionStartSeconds, duration);
    var endX = TimeToX(SelectionEndSeconds, duration);
    var hasSelection = SelectionEndSeconds - SelectionStartSeconds > 0.0005;

    if (Math.Abs(x - startX) <= HandleHitRadius || Math.Abs(x - endX) <= HandleHitRadius)
    {
      Cursor = ResizeCursor;
    }
    else if (hasSelection && x > Math.Min(startX, endX) && x < Math.Max(startX, endX))
    {
      Cursor = MoveCursor;
    }
    else
    {
      Cursor = SelectCursor;
    }
  }

  private void DrawWaveform(DrawingContext drawingContext, double width, double height)
  {
    var waveform = Waveform!;
    var duration = EffectiveDuration;
    var middle = height / 2;
    var half = Math.Max(1, (height - 10) / 2);
    var pen = new Pen(WaveBrush, 1);

    var columns = (int)Math.Max(1, width);
    var secondsPerColumn = duration / columns;

    for (var column = 0; column < columns; column++)
    {
      var startBucket = (int)(column * secondsPerColumn / duration * waveform.BucketCount);
      var endBucket = (int)((column + 1) * secondsPerColumn / duration * waveform.BucketCount) + 1;
      var (min, max) = waveform.Aggregate(startBucket, endBucket);

      var top = middle - max * half;
      var bottom = middle - min * half;
      if (bottom - top < 1)
      {
        bottom = top + 1;
      }

      drawingContext.DrawLine(pen, new Point(column + 0.5, top), new Point(column + 0.5, bottom));
    }
  }

  private void DrawSelection(DrawingContext drawingContext, double width, double height, double duration)
  {
    if (SelectionEndSeconds - SelectionStartSeconds <= 0.0005)
    {
      return;
    }

    var startX = Math.Clamp(TimeToX(SelectionStartSeconds, duration), 0, width);
    var endX = Math.Clamp(TimeToX(SelectionEndSeconds, duration), 0, width);
    if (endX - startX < 0.5)
    {
      return;
    }

    drawingContext.DrawRectangle(SelectionBrush, null, new Rect(startX, 1, endX - startX, height - 2));
    var borderPen = new Pen(SelectionBorderBrush, 2);

    if (startX > 0.5)
    {
      drawingContext.DrawLine(borderPen, new Point(startX, 1), new Point(startX, height - 1));
      DrawGrip(drawingContext, startX, height);
    }

    if (endX < width - 0.5)
    {
      drawingContext.DrawLine(borderPen, new Point(endX, 1), new Point(endX, height - 1));
      DrawGrip(drawingContext, endX, height);
    }
  }

  private static void DrawGrip(DrawingContext drawingContext, double x, double height)
  {
    const double size = 6;
    drawingContext.DrawRectangle(SelectionBorderBrush, null, new Rect(x - size / 2, 1, size, size));
    drawingContext.DrawRectangle(SelectionBorderBrush, null, new Rect(x - size / 2, height - 1 - size, size, size));
  }

  private void DrawPlayhead(DrawingContext drawingContext, double width, double height, double duration)
  {
    if (PositionSeconds <= 0 && duration <= 0)
    {
      return;
    }

    var x = Math.Clamp(TimeToX(PositionSeconds, duration), 0, width);
    var pen = new Pen(PlayheadBrush, 2);
    drawingContext.DrawLine(pen, new Point(x, 1), new Point(x, height - 1));
  }

  private void DrawPlaceholder(DrawingContext drawingContext, double width, double height)
  {
    var text = new FormattedText(
      PlaceholderText ?? string.Empty,
      CultureInfo.CurrentUICulture,
      FlowDirection.LeftToRight,
      new Typeface("Segoe UI"),
      12,
      MutedTextBrush);

    drawingContext.DrawText(
      text,
      new Point((width - text.Width) / 2, (height - text.Height) / 2));
  }

  private double TimeAt(double x, double duration)
  {
    return Bounds.Width <= 0 ? 0 : Math.Clamp(x / Bounds.Width * duration, 0, duration);
  }

  private double TimeToX(double seconds, double duration)
  {
    return duration <= 0 ? 0 : seconds / duration * Bounds.Width;
  }

  private static SolidColorBrush CreateBrush(Color color)
  {
    return new SolidColorBrush(color);
  }
}
