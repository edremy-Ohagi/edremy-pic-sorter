using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WpfAnimatedGif;

namespace Edremy.PicSorter.Controls;

public sealed class PreviewWindow : Window
{
    private readonly Image image = new() { Stretch = Stretch.None, RenderTransformOrigin = new(0, 0) };
    private readonly Grid canvas = new() { Background = Brushes.Black, ClipToBounds = true };
    private readonly TextBlock status = new() { Foreground = Brushes.White, Margin = new(12), TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel targets = new() { Orientation = Orientation.Horizontal };
    private readonly ScaleTransform scale = new(1, 1);
    private readonly TranslateTransform translation = new();
    private MemoryStream? gifStream;
    private int generation;
    private bool fitted;
    private readonly SemaphoreSlim decoderGate = new(1, 1);
    private Point? pan;
    public event Action<int>? Navigate;
    public event Action? DeleteCurrent;
    public event Action? OpenCurrent;
    public event Action<int>? TargetDigit;
    public event Action? TemporaryTarget;
    public event Action<Guid>? TargetChosen;
    public string? CurrentPath { get; private set; }
    public PreviewWindow()
    {
        Title = "单张预览 · edremy's Pic Sorter"; Width = 1000; Height = 760; MinWidth = 600; MinHeight = 400;
        Background = Brushes.Black;
        var root = new DockPanel();
        var toolbar = new WrapPanel { Margin = new(8) };
        AddButton(toolbar, "← 上一张", () => Navigate?.Invoke(-1));
        AddButton(toolbar, "下一张 →", () => Navigate?.Invoke(1));
        AddButton(toolbar, "默认软件打开 Enter", () => OpenCurrent?.Invoke());
        AddButton(toolbar, "移到其他文件夹…", () => TemporaryTarget?.Invoke());
        AddButton(toolbar, "当前图片 → 回收站 Delete", () => DeleteCurrent?.Invoke());
        AddButton(toolbar, "关闭 Space/Esc", Close);
        DockPanel.SetDock(toolbar, Dock.Top); root.Children.Add(toolbar);
        var bottom = new StackPanel();
        bottom.Children.Add(new ScrollViewer { Content = targets, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled });
        bottom.Children.Add(status); DockPanel.SetDock(bottom, Dock.Bottom); root.Children.Add(bottom);
        var transform = new TransformGroup(); transform.Children.Add(scale); transform.Children.Add(translation);
        image.RenderTransform = transform;
        image.HorizontalAlignment = HorizontalAlignment.Left; image.VerticalAlignment = VerticalAlignment.Top;
        canvas.Children.Add(image); root.Children.Add(canvas); Content = root;
        canvas.SizeChanged += (_, _) => { if (!fitted) Fit(); };
        canvas.MouseWheel += Zoom;
        canvas.MouseLeftButtonDown += (_, e) => { pan = e.GetPosition(canvas); canvas.CaptureMouse(); };
        canvas.MouseMove += (_, e) =>
        {
            if (pan is not { } previous || e.LeftButton != MouseButtonState.Pressed) return;
            var now = e.GetPosition(canvas); var delta = now - previous;
            translation.X += delta.X; translation.Y += delta.Y; pan = now;
        };
        canvas.MouseLeftButtonUp += (_, _) => { pan = null; canvas.ReleaseMouseCapture(); };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key is Key.Escape or Key.Space) Close();
            else if (e.Key == Key.Left) Navigate?.Invoke(-1);
            else if (e.Key == Key.Right) Navigate?.Invoke(1);
            else if (e.Key == Key.Delete) DeleteCurrent?.Invoke();
            else if (e.Key == Key.Enter) OpenCurrent?.Invoke();
            else if (e.Key >= Key.D1 && e.Key <= Key.D9) TargetDigit?.Invoke(e.Key - Key.D0);
            else if (e.Key >= Key.NumPad1 && e.Key <= Key.NumPad9) TargetDigit?.Invoke(e.Key - Key.NumPad0);
            else return;
            e.Handled = true;
        };
        Closed += (_, _) => ReleasePicture();
    }
    private static void AddButton(Panel panel, string label, Action action)
    {
        var button = new Button { Content = label, Margin = new(3), Padding = new(6) };
        button.Click += (_, _) => action(); panel.Children.Add(button);
    }
    public void UpdateTargets(IEnumerable<Domain.TargetFolder> folders, Func<Domain.TargetFolder, bool> enabled)
    {
        targets.Children.Clear();
        foreach (var folder in folders)
        {
            var button = new Button { Content = (folder.Digit is { } digit ? $"{digit} · " : "") + folder.Name, ToolTip = folder.Path, Margin = new(4), Padding = new(10, 6, 10, 6), IsEnabled = enabled(folder) };
            button.Click += (_, _) => TargetChosen?.Invoke(folder.Id); targets.Children.Add(button);
        }
    }
    public void ShowMessage(string message) => status.Text = message;
    public async Task LoadAsync(string? path)
    {
        ReleasePicture(); CurrentPath = path;
        var currentGeneration = generation;
        fitted = false;
        if (path is null) { status.Text = "当前列表没有更多图片。"; return; }
        Title = Path.GetFileName(path) + " · 单张预览";
        status.Text = "加载当前图片… · 所有分类和删除仅作用于这一张";
        await decoderGate.WaitAsync();
        try
        {
            if (currentGeneration != generation) return;
            var bytes = await Task.Run(() =>
            {
                using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                if (file.Length > 256L * 1024 * 1024) throw new InvalidDataException("图片文件超过 256 MiB，请用默认软件打开。");
                using var memory = new MemoryStream(); file.CopyTo(memory); return memory.ToArray();
            });
            if (currentGeneration != generation) return;
            var isGif = path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase);
            var (bitmap, stream) = await Task.Run(() => Decode(bytes, isGif));
            if (currentGeneration != generation) { stream.Dispose(); return; }
            gifStream = stream;
            if (path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
                ImageBehavior.SetAnimatedSource(image, bitmap);
            else image.Source = bitmap;
            image.Width = bitmap.PixelWidth; image.Height = bitmap.PixelHeight;
            fitted = false; Fit();
            status.Text = $"{path}\n{bitmap.PixelWidth:N0} × {bitmap.PixelHeight:N0} · 滚轮缩放 / 拖动平移 · 分类/回收只处理当前这一张";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException or ArgumentException)
        { if (currentGeneration != generation) return; ReleasePicture(); CurrentPath = path; status.Text = "无法解码：" + ex.Message + "\n可用 Enter 交给默认软件，仍可分类或移入回收站。"; }
        finally { decoderGate.Release(); }
    }
    private static (BitmapImage Image, MemoryStream Stream) Decode(byte[] bytes, bool gif)
    {
        var stream = new MemoryStream(bytes, false);
        try
        {
            var header = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            var frame = header.Frames[0];
            if ((long)frame.PixelWidth * frame.PixelHeight > 160_000_000) throw new InvalidDataException("图片尺寸过大，请用默认软件打开。");
            if (gif && (long)frame.PixelWidth * frame.PixelHeight * header.Frames.Count > 40_000_000) throw new InvalidDataException("GIF 动画超过预览内存预算，请用默认软件打开。");
            var max = Math.Max(frame.PixelWidth, frame.PixelHeight);
            stream.Position = 0;
            var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            if (!gif && max > 8192)
            {
                if (frame.PixelWidth >= frame.PixelHeight) bitmap.DecodePixelWidth = 8192;
                else bitmap.DecodePixelHeight = 8192;
            }
            bitmap.EndInit(); bitmap.Freeze();
            return (bitmap, stream);
        }
        catch { stream.Dispose(); throw; }
    }
    public void ReleasePicture()
    {
        generation++;
        ImageBehavior.SetAnimatedSource(image, null); image.Source = null;
        gifStream?.Dispose(); gifStream = null;
        image.Width = double.NaN; image.Height = double.NaN;
    }
    private void Fit()
    {
        if (!double.IsFinite(image.Width) || canvas.ActualWidth <= 0 || canvas.ActualHeight <= 0) return;
        var factor = Math.Min(1, Math.Min(canvas.ActualWidth / image.Width, canvas.ActualHeight / image.Height));
        scale.ScaleX = scale.ScaleY = factor;
        translation.X = (canvas.ActualWidth - image.Width * factor) / 2;
        translation.Y = (canvas.ActualHeight - image.Height * factor) / 2;
        fitted = true;
    }
    private void Zoom(object sender, MouseWheelEventArgs e)
    {
        var point = e.GetPosition(canvas); var before = scale.ScaleX;
        var after = Math.Clamp(before * (e.Delta > 0 ? 1.2 : 1 / 1.2), 0.01, 32);
        translation.X = point.X - (point.X - translation.X) * after / before;
        translation.Y = point.Y - (point.Y - translation.Y) * after / before;
        scale.ScaleX = scale.ScaleY = after; e.Handled = true;
    }
}
