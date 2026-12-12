using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Edremy.PicSorter.Domain;
using Edremy.PicSorter.Infrastructure;

namespace Edremy.PicSorter.Controls;

/// <summary>Draws only the viewport. Ten or a hundred thousand records never become that many controls.</summary>
public sealed class ThumbnailGrid : FrameworkElement, IScrollInfo, IDisposable
{
    private IReadOnlyList<Picture> items = [];
    private IReadOnlySet<string> selected = new HashSet<string>();
    private readonly ThumbnailService thumbnails = new();
    private CancellationTokenSource viewport = new();
    private Point? dragStart;
    private Point dragEnd;
    private bool dragging;
    private int columns = 1;
    private int thumbnailSize = 160;
    private string? hoverPath;
    private double CellWidth => thumbnailSize + 20;
    private double CellHeight => thumbnailSize + 46;
    public string? CurrentPicture { get; set; }
    public event Action<Picture, bool, bool>? PictureClicked;
    public event Action<IReadOnlyList<string>>? DragSelected;
    public ThumbnailGrid() { Focusable = true; ClipToBounds = true; }
    public int ThumbnailSize
    {
        get => thumbnailSize;
        set { if (thumbnailSize == value) return; thumbnailSize = value; thumbnails.Clear(); InvalidateMeasure(); InvalidateVisual(); }
    }
    public void Update(IReadOnlyList<Picture> pictures, IReadOnlySet<string> selection, string? current, bool clearCache = false)
    {
        items = pictures; selected = selection; CurrentPicture = current;
        if (clearCache) thumbnails.Clear();
        InvalidateMeasure(); InvalidateVisual();
    }
    protected override Size MeasureOverride(Size available)
    {
        ViewportWidth = double.IsFinite(available.Width) ? available.Width : ScrollOwner?.ActualWidth ?? 800;
        ViewportHeight = double.IsFinite(available.Height) ? available.Height : ScrollOwner?.ActualHeight ?? 500;
        columns = Math.Max(1, (int)(ViewportWidth / CellWidth));
        ExtentWidth = ViewportWidth;
        ExtentHeight = Math.Ceiling(items.Count / (double)columns) * CellHeight;
        VerticalOffset = Math.Clamp(VerticalOffset, 0, Math.Max(0, ExtentHeight - ViewportHeight));
        ScrollOwner?.InvalidateScrollInfo();
        return new(ViewportWidth, ViewportHeight);
    }
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.WhiteSmoke, null, new Rect(RenderSize));
        var token = viewport.Token;
        var firstRow = Math.Max(0, (int)(VerticalOffset / CellHeight));
        var lastRow = (int)Math.Ceiling((VerticalOffset + RenderSize.Height) / CellHeight);
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        for (var i = firstRow * columns; i < Math.Min(items.Count, (lastRow + 1) * columns); i++)
        {
            var picture = items[i];
            var x = i % columns * CellWidth + 6;
            var y = i / columns * CellHeight - VerticalOffset + 6;
            var bounds = new Rect(x, y, CellWidth - 12, CellHeight - 12);
            var isSelected = selected.Contains(picture.FullPath);
            dc.DrawRoundedRectangle(isSelected ? Brushes.LightSteelBlue : Brushes.White,
                new Pen(isSelected || string.Equals(CurrentPicture, picture.FullPath, StringComparison.OrdinalIgnoreCase) ? Brushes.SteelBlue : Brushes.LightGray, isSelected ? 2 : 1), bounds, 5, 5);
            if (thumbnails.TryGet(picture.FullPath, thumbnailSize, out var image))
            {
                if (image is not null)
                {
                    var scale = Math.Min(thumbnailSize / (double)image.PixelWidth, thumbnailSize / (double)image.PixelHeight);
                    var width = image.PixelWidth * scale; var height = image.PixelHeight * scale;
                    dc.DrawImage(image, new(x + (bounds.Width - width) / 2, y + 4 + (thumbnailSize - height) / 2, width, height));
                }
                else DrawText(dc, "无法解码", x + 12, y + thumbnailSize / 2, bounds.Width - 24, Brushes.Gray, dpi);
            }
            else
            {
                DrawText(dc, "…", x + 12, y + thumbnailSize / 2, bounds.Width - 24, Brushes.Gray, dpi);
                _ = LoadThumbnail(picture.FullPath, thumbnailSize, token);
            }
            if (isSelected)
            {
                dc.DrawRectangle(Brushes.White, new Pen(Brushes.SteelBlue, 1), new(x + 4, y + 4, 18, 18));
                var tick = new Pen(Brushes.DarkBlue, 2);
                dc.DrawLine(tick, new(x + 7, y + 12), new(x + 11, y + 16));
                dc.DrawLine(tick, new(x + 11, y + 16), new(x + 19, y + 7));
            }
            DrawText(dc, picture.Name, x + 5, y + thumbnailSize + 8, bounds.Width - 10, Brushes.Black, dpi);
        }
        if (dragging && dragStart is { } start)
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(45, 30, 110, 200)), new Pen(Brushes.SteelBlue, 1), new Rect(start, dragEnd));
    }
    private static void DrawText(DrawingContext dc, string text, double x, double y, double width, Brush brush, double dpi)
    {
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 12, brush, dpi)
        { MaxTextWidth = Math.Max(1, width), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis };
        dc.DrawText(formatted, new(x, y));
    }
    private async Task LoadThumbnail(string path, int size, CancellationToken token)
    {
        var changed = await thumbnails.RequestAsync(path, size, token);
        if (changed && !token.IsCancellationRequested) InvalidateVisual();
    }
    private Picture? At(Point point)
    {
        if (point.X < 0 || point.X >= columns * CellWidth || point.Y < 0) return null;
        var index = (int)((point.Y + VerticalOffset) / CellHeight) * columns + (int)(point.X / CellWidth);
        return index >= 0 && index < items.Count ? items[index] : null;
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus();
        dragStart = e.GetPosition(this); dragEnd = dragStart.Value; dragging = false;
        if (At(dragEnd) is { } picture) PictureClicked?.Invoke(picture, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift), e.ClickCount == 2);
        CaptureMouse(); e.Handled = true; InvalidateVisual();
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        var point = e.GetPosition(this);
        if (dragStart is { } start && e.LeftButton == MouseButtonState.Pressed)
        {
            dragEnd = point;
            if ((point - start).Length > 5) dragging = true;
            if (dragging) InvalidateVisual();
        }
        else if (At(point) is { } picture)
        {
            if (hoverPath == picture.FullPath) return;
            hoverPath = picture.FullPath;
            var common = $"{picture.FullPath}\n{picture.Size:N0} bytes · {picture.ModifiedUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}";
            ToolTip = common; _ = ReadDimensions(picture.FullPath, common);
        }
        else { hoverPath = null; ToolTip = null; }
    }
    private async Task ReadDimensions(string path, string common)
    {
        var dimensions = await Task.Run(() =>
        {
            try
            {
                using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                var decoder = BitmapDecoder.Create(file, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                return $"{decoder.Frames[0].PixelWidth:N0} × {decoder.Frames[0].PixelHeight:N0}";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException) { return "尺寸不可用"; }
        });
        if (hoverPath == path) ToolTip = common + "\n" + dimensions;
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (dragging && dragStart is { } start)
        {
            var rectangle = new Rect(start, dragEnd);
            var paths = new List<string>();
            var first = Math.Max(0, (int)((rectangle.Top + VerticalOffset) / CellHeight));
            var last = Math.Min((int)Math.Ceiling(items.Count / (double)columns), (int)((rectangle.Bottom + VerticalOffset) / CellHeight) + 1);
            for (var row = first; row < last; row++)
                for (var col = 0; col < columns; col++)
                {
                    var index = row * columns + col;
                    if (index < items.Count && rectangle.IntersectsWith(new(col * CellWidth, row * CellHeight - VerticalOffset, CellWidth, CellHeight))) paths.Add(items[index].FullPath);
                }
            DragSelected?.Invoke(paths);
        }
        dragStart = null; dragging = false; ReleaseMouseCapture(); InvalidateVisual(); e.Handled = true;
    }
    public void ScrollTo(string? path)
    {
        if (path is null) return;
        var at = -1; for (var i = 0; i < items.Count; i++) if (PathRules.Same(items[i].FullPath, path)) { at = i; break; }
        if (at < 0) return;
        var y = at / columns * CellHeight;
        if (y < VerticalOffset) SetVerticalOffset(y);
        else if (y + CellHeight > VerticalOffset + ViewportHeight) SetVerticalOffset(y + CellHeight - ViewportHeight);
    }
    public void Dispose() { viewport.Cancel(); viewport.Dispose(); thumbnails.Dispose(); }
    public bool CanHorizontallyScroll { get; set; }
    public bool CanVerticallyScroll { get; set; } = true;
    public double ExtentHeight { get; private set; }
    public double ExtentWidth { get; private set; }
    public double HorizontalOffset => 0;
    public double VerticalOffset { get; private set; }
    public double ViewportHeight { get; private set; }
    public double ViewportWidth { get; private set; }
    public ScrollViewer? ScrollOwner { get; set; }
    public void LineDown() => SetVerticalOffset(VerticalOffset + 40);
    public void LineUp() => SetVerticalOffset(VerticalOffset - 40);
    public void MouseWheelDown() => SetVerticalOffset(VerticalOffset + 120);
    public void MouseWheelUp() => SetVerticalOffset(VerticalOffset - 120);
    public void PageDown() => SetVerticalOffset(VerticalOffset + ViewportHeight);
    public void PageUp() => SetVerticalOffset(VerticalOffset - ViewportHeight);
    public void SetVerticalOffset(double offset)
    {
        var next = Math.Clamp(offset, 0, Math.Max(0, ExtentHeight - ViewportHeight));
        if (next == VerticalOffset) return;
        viewport.Cancel(); viewport.Dispose(); viewport = new();
        VerticalOffset = next;
        ScrollOwner?.InvalidateScrollInfo(); InvalidateVisual();
    }
    public Rect MakeVisible(Visual visual, Rect rectangle) => rectangle;
    public void SetHorizontalOffset(double offset) { }
    public void LineLeft() { }
    public void LineRight() { }
    public void MouseWheelLeft() { }
    public void MouseWheelRight() { }
    public void PageLeft() { }
    public void PageRight() { }
}
