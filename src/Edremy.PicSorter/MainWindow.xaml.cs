using System.ComponentModel;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Edremy.PicSorter.Controls;
using Edremy.PicSorter.Domain;
using Edremy.PicSorter.Infrastructure;
using Microsoft.Win32;

namespace Edremy.PicSorter;

public partial class MainWindow : Window
{
    private readonly SortingSession session;
    private readonly PortableStore store;
    private readonly FileOperations operations;
    private readonly DispatcherTimer updateTimer = new() { Interval = TimeSpan.FromMilliseconds(75) };
    private readonly DispatcherTimer toastTimer = new() { Interval = TimeSpan.FromSeconds(10) };
    private readonly ConcurrentQueue<OperationItem> completed = new();
    private bool initialized;
    private bool busy;
    private bool exitAfterCancel;
    private bool operationPreview;
    private CancellationTokenSource? query;
    private CancellationTokenSource? operationCancel;
    private PreviewWindow? preview;

    public MainWindow(SortingSession session, PortableStore store)
    {
        this.session = session; this.store = store;
        operations = new(store, new WindowsFileActions());
        operations.ReadRecovery();
        InitializeComponent();
        SortBox.SelectedIndex = (int)session.Settings.Sort; DescendingBox.IsChecked = session.Settings.Descending;
        SizeSlider.Value = session.Settings.ThumbnailSize; ConfirmDeleteBox.IsChecked = session.Settings.ConfirmGridDelete;
        PictureGrid.ThumbnailSize = session.Settings.ThumbnailSize;
        PictureGrid.PictureClicked += (picture, range, doubleClick) =>
        {
            if (busy) return;
            if (doubleClick) { session.SetCurrent(picture.FullPath); OpenCurrent(); }
            else session.Click(picture.FullPath, range);
            ShowPictures();
        };
        PictureGrid.DragSelected += paths => { if (!busy) { session.SelectRange(paths); ShowPictures(); } };
        initialized = true; UpdateTargets(); UpdateRecovery();
        updateTimer.Tick += (_, _) => FlushCompleted();
        toastTimer.Tick += (_, _) => { Toast.Text = ""; toastTimer.Stop(); };
        Loaded += async (_, _) =>
        {
            if (session.Settings.SourceFolder is { } source && Directory.Exists(source)) await OpenSource(source);
            if (operations.Recovery is not null) Status.Text = "发现未完成操作，文件操作已暂停。请点击“核对未完成操作”。";
        };
        Closed += (_, _) =>
        {
            query?.Cancel(); preview?.Close(); PictureGrid.Dispose(); updateTimer.Stop(); toastTimer.Stop();
            try { session.Save(); } catch (Exception ex) { store.Log(ex.ToString()); }
        };
    }

    public async Task OpenSource(string source)
    {
        if (busy) { Status.Text = "当前文件操作结束后再切换来源。"; return; }
        preview?.Close(); SearchBox.Clear();
        await RunQuery(token => session.OpenSourceAsync(source, token));
        GridScroll.ScrollToTop(); UpdateTargets();
        Toast.Text = "来源改变时已清除搜索、选中和当前图片。"; toastTimer.Stop(); toastTimer.Start();
    }
    private async Task RunQuery(Func<CancellationToken, Task> work)
    {
        if (busy) return;
        query?.Cancel(); query = new(); var current = query;
        Status.Text = "正在查询 Everything…";
        try
        {
            await work(current.Token);
            if (current != query) return;
            SourcePath.Text = session.Settings.SourceFolder; ShowPictures(true);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (current != query) return;
            ShowPictures(); Status.Text = ex.Message; store.Log(ex.ToString());
        }
    }
    private void ShowPictures(bool clearCache = false)
    {
        PictureGrid.Update(session.Pictures, session.Selected, session.CurrentPicture, clearCache);
        Status.Text = $"{session.Pictures.Count:N0} 张图片 · {session.Selected.Count:N0} 张选中 · 查询 {session.LastQueryDuration.TotalSeconds:F2} 秒 · 外部变化按 F5";
    }
    private async void ChooseSource(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        var picker = new OpenFolderDialog { Title = "选择源文件夹" };
        if (picker.ShowDialog(this) == true) await OpenSource(picker.FolderName);
    }
    private async void RefreshClick(object sender, RoutedEventArgs e)
    {
        await RunQuery(token => session.RefreshAsync(true, token)); UpdateTargets();
        if (preview is not null) await preview.LoadAsync(session.CurrentPicture);
    }
    private async void SearchClick(object sender, RoutedEventArgs e)
    {
        preview?.Close(); await RunQuery(token => session.SearchAsync(SearchBox.Text, token));
        Toast.Text = "搜索改变时已清除选中和当前图片。"; toastTimer.Start();
    }
    private void SearchKey(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) { SearchClick(sender, e); e.Handled = true; } }
    private void SortChanged(object sender, SelectionChangedEventArgs e) => ApplySort();
    private void SortOrderChanged(object sender, RoutedEventArgs e) => ApplySort();
    private void ApplySort() { if (!initialized || busy) return; Try(() => { session.Sort((PictureSort)SortBox.SelectedIndex, DescendingBox.IsChecked == true); ShowPictures(); }); }
    private void ThumbnailSizeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!initialized || busy) return;
        session.Settings.ThumbnailSize = (int)e.NewValue; PictureGrid.ThumbnailSize = (int)e.NewValue; Save();
    }
    private void ConfirmDeleteChanged(object sender, RoutedEventArgs e) { if (!initialized) return; session.Settings.ConfirmGridDelete = ConfirmDeleteBox.IsChecked == true; Save(); }
    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } paths && Directory.Exists(paths[0])) await OpenSource(paths[0]);
    }
    private void EditTargets(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        var editor = new TargetEditor(session.Settings.Targets) { Owner = this };
        if (editor.ShowDialog() != true) return;
        session.Settings.Targets = editor.Result; Save(); UpdateTargets();
        RefreshClick(sender, e);
    }
    private bool TargetAvailable(TargetFolder target)
    {
        if (busy || operations.Recovery is not null || session.Settings.SourceFolder is not { } source || PathRules.Same(source, target.Path)) return false;
        try { PathRules.EnsureAvailableFolder(target.Path); return true; } catch (Exception) { return false; }
    }
    private void UpdateTargets()
    {
        var right = session.Settings.TargetPlacement == TargetPlacement.Right;
        DockPanel.SetDock(TargetsBorder, right ? Dock.Right : Dock.Bottom);
        TargetsBorder.Width = right ? 240 : double.NaN;
        TargetScroll.MaxHeight = right ? double.PositiveInfinity : 160;
        TargetButtons.Orientation = right ? Orientation.Vertical : Orientation.Horizontal;
        TargetButtons.Children.Clear();
        if (session.Settings.Targets.Count == 0) TargetButtons.Children.Add(new TextBlock { Text = "点击“管理目标…”添加常用目标。", Margin = new(5) });
        foreach (var target in session.Settings.Targets)
        {
            var button = new Button { Content = (target.Digit is { } digit ? $"{digit} · " : "") + target.Name,
                ToolTip = target.Path + "\n不可用或与来源相同的目标被禁用", IsEnabled = TargetAvailable(target), Margin = new(4), Padding = new(14, 8, 14, 8), MinWidth = 110 };
            button.Click += async (_, _) => await MoveTo(target.Path, false); TargetButtons.Children.Add(button);
        }
        preview?.UpdateTargets(session.Settings.Targets, TargetAvailable);
    }
    private void TogglePlacement(object sender, RoutedEventArgs e)
    { if (busy) return; session.Settings.TargetPlacement = session.Settings.TargetPlacement == TargetPlacement.Bottom ? TargetPlacement.Right : TargetPlacement.Bottom; Save(); UpdateTargets(); }
    private void RecentClick(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu();
        void Add(string header, IEnumerable<string> paths)
        {
            menu.Items.Add(new MenuItem { Header = header, IsEnabled = false });
            foreach (var path in paths)
            {
                var item = new MenuItem { Header = path, IsEnabled = Directory.Exists(path) };
                item.Click += async (_, _) => await OpenSource(path); menu.Items.Add(item);
            }
        }
        Add("收藏", session.Settings.FavoriteFolders); Add("最近", session.Settings.RecentFolders);
        menu.PlacementTarget = (UIElement)sender; menu.IsOpen = true;
    }
    private void FavoriteClick(object sender, RoutedEventArgs e)
    {
        if (session.Settings.SourceFolder is not { } source) return;
        if (session.Settings.FavoriteFolders.RemoveAll(p => PathRules.Same(p, source)) > 0) Toast.Text = "已取消收藏。";
        else { session.Settings.FavoriteFolders.Add(source); Toast.Text = "已收藏来源。"; }
        Save(); toastTimer.Start();
    }
    private void OpenLogs(object sender, RoutedEventArgs e) => Try(() => { var path = Path.Combine(store.DataDirectory, "logs"); Directory.CreateDirectory(path); Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); });
    private void OpenRecycleBin(object sender, RoutedEventArgs e) => Try(() => Process.Start(new ProcessStartInfo("explorer.exe", "shell:RecycleBinFolder") { UseShellExecute = true }));
    private void CopyDiagnostics(object sender, RoutedEventArgs e) => Try(() =>
    {
        Clipboard.SetText($"edremy's Pic Sorter {typeof(App).Assembly.GetName().Version}\n{Environment.OSVersion}\n.NET {Environment.Version} · {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}\n图片: {session.Pictures.Count} · 目标: {session.Settings.Targets.Count}\n恢复待办: {operations.Recovery is not null}\n日志仅存本地，无后台更新/上传。");
        Toast.Text = "诊断信息已复制（不包含图片路径或日志内容）。"; toastTimer.Start();
    });
    private void PreviewClick(object sender, RoutedEventArgs e) => ShowPreview();
    private void OpenClick(object sender, RoutedEventArgs e) => OpenCurrent();
    private void OpenCurrent()
    {
        if (session.CurrentPicture is not { } path) return;
        Try(() => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }));
    }
    private async void ShowPreview()
    {
        if (busy || session.CurrentPicture is null) return;
        if (preview is not null) { preview.Close(); return; }
        preview = new() { Owner = this };
        var window = preview;
        window.Navigate += async offset => { if (busy) return; session.Navigate(offset); ShowPictures(); await window.LoadAsync(session.CurrentPicture); };
        window.OpenCurrent += OpenCurrent;
        window.DeleteCurrent += async () => await Delete(true);
        window.TargetDigit += async digit => await MoveDigit(digit, true);
        window.TemporaryTarget += async () => await TemporaryMove(true);
        window.TargetChosen += async id => { if (session.Settings.Targets.FirstOrDefault(t => t.Id == id) is { } target) await MoveTo(target.Path, true); };
        window.Closed += (_, _) => { preview = null; PictureGrid.Focus(); PictureGrid.ScrollTo(session.CurrentPicture); };
        window.UpdateTargets(session.Settings.Targets, TargetAvailable); window.Show();
        await window.LoadAsync(session.CurrentPicture);
    }
    private async void TemporaryClick(object sender, RoutedEventArgs e) => await TemporaryMove(false);
    private async Task TemporaryMove(bool single)
    {
        if (busy) return;
        var picker = new OpenFolderDialog { Title = "一次性目标（不会保存到目标列表）" };
        if (picker.ShowDialog(preview is not null && single ? preview : this) == true) await MoveTo(picker.FolderName, single);
    }
    private Task MoveDigit(int digit, bool single) => session.Settings.Targets.FirstOrDefault(t => t.Digit == digit) is { } target && TargetAvailable(target)
        ? MoveTo(target.Path, single) : Task.CompletedTask;
    private async Task MoveTo(string destination, bool single)
    {
        if (busy) return;
        var paths = session.ActionPaths(single);
        if (paths.Length == 0) return;
        await Perform((progress, token) => operations.MoveAsync(paths, destination, progress, token), single);
    }
    private async void DeleteClick(object sender, RoutedEventArgs e) => await Delete(false);
    private async Task Delete(bool single)
    {
        if (busy) return;
        var paths = session.ActionPaths(single); if (paths.Length == 0) return;
        if (!single && session.Settings.ConfirmGridDelete && MessageBox.Show(this, $"将 {paths.Length:N0} 张选中图片移入 Windows 回收站？", Title, MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;
        await Perform((progress, token) => operations.RecycleAsync(paths, progress, token), single);
    }
    private async void UndoClick(object sender, RoutedEventArgs e) => await Perform((progress, token) => operations.UndoAsync(progress, token), false);
    private async Task Perform(Func<IProgress<OperationItem>, CancellationToken, Task<OperationBatch>> action, bool single)
    {
        if (busy) return;
        busy = true; operationPreview = single; operationCancel = new(); completed.Clear();
        query?.Cancel(); preview?.ReleasePicture(); TopControls.IsEnabled = false;
        CancelButton.Visibility = Visibility.Visible; updateTimer.Start(); UpdateTargets();
        var progress = new QueuedProgress(completed);
        string? outcome = null;
        try
        {
            var result = await action(progress, operationCancel.Token);
            FlushCompleted();
            var errors = result.Items.Where(i => i.Error is not null).Take(8).Select(i => $"{i.Source}: {i.Error}");
            Status.Text = result.Summary + (errors.Any() ? "\n" + string.Join("\n", errors) : "");
            outcome = Status.Text;
            var renamed = result.Items.Count(i => i.State == ItemState.Completed && i.Destination is { } p && !string.Equals(Path.GetFileName(i.Source), Path.GetFileName(p), StringComparison.OrdinalIgnoreCase));
            if (result.Action == FileAction.Move && result.Completed > 0) { Toast.Text = $"已移动 {result.Completed:N0} 张 · 冲突改名 {renamed:N0} 张 · 可撤销最近移动"; toastTimer.Stop(); toastTimer.Start(); }
            if (result.Action == FileAction.Undo)
            {
                session.AddRestoredMany(result.Items.Where(i => i.State == ItemState.Completed && i.Destination is not null).Select(i => i.Destination!));
                ShowPictures();
            }
        }
        catch (Exception ex) { outcome = Status.Text = ex.Message; store.Log(ex.ToString()); }
        finally
        {
            updateTimer.Stop(); busy = false; TopControls.IsEnabled = true; CancelButton.Visibility = Visibility.Collapsed;
            UpdateRecovery(); UpdateTargets(); operationCancel.Dispose(); operationCancel = null;
            if (preview is not null) { await preview.LoadAsync(session.CurrentPicture); if (outcome is not null) preview.ShowMessage(outcome + "\n当前图片：" + session.CurrentPicture); }
            if (exitAfterCancel) Close();
        }
    }
    private void FlushCompleted()
    {
        if (completed.Count == 0) return;
        var batch = new List<OperationItem>();
        while (completed.TryDequeue(out var item)) if (item.State == ItemState.Completed) batch.Add(item);
        session.ApplyCompletedMany(batch, operationPreview); ShowPictures();
    }
    private sealed class QueuedProgress(ConcurrentQueue<OperationItem> queue) : IProgress<OperationItem>
    { public void Report(OperationItem value) => queue.Enqueue(value); }
    private void CancelClick(object sender, RoutedEventArgs e) { operationCancel?.Cancel(); Status.Text = "当前项目安全结束后停止，已完成部分不会回滚。"; }
    private void UpdateRecovery()
    {
        RecoveryButton.Visibility = operations.Recovery is null ? Visibility.Collapsed : Visibility.Visible;
        UndoButton.IsEnabled = !busy && operations.Recovery is null && operations.ReadUndo()?.Completed > 0;
    }
    private void RecoveryClick(object sender, RoutedEventArgs e)
    {
        if (busy || operations.Recovery is not { } recovery) return;
        var dialog = new Window { Title = "核对未完成操作", Owner = this, Width = 850, Height = 550, MinWidth = 650, MinHeight = 400 };
        var root = new DockPanel { Margin = new(12) }; dialog.Content = root;
        var controls = new WrapPanel(); DockPanel.SetDock(controls, Dock.Bottom); root.Children.Add(controls);
        var text = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        text.Text = recovery.Summary + "\n不确定项必须核对源/目标；不会自动回滚、重试或覆盖。\n\n" + string.Join("\n\n", recovery.Items.Select(i => $"{i.State} · {i.Source}\n→ {i.Destination}\n{i.Error}"));
        root.Children.Add(text);
        var retry = new Button { Content = "主动重试未开始项目", Padding = new(10), Margin = new(4), IsEnabled = !recovery.Items.Any(i => i.State == ItemState.Uncertain) && recovery.Items.Any(i => i.State == ItemState.Pending) };
        retry.Click += async (_, _) => { dialog.Close(); await Perform((progress, token) => operations.RetryRecoveryAsync(progress, token), false); };
        controls.Children.Add(retry);
        var acknowledge = new Button { Content = "我已核对，保存记录并继续", Padding = new(10), Margin = new(4) };
        acknowledge.Click += (_, _) => { operations.ArchiveRecovery(); dialog.Close(); UpdateRecovery(); UpdateTargets(); Status.Text = "核对记录已保存在 data/recovery-reviewed.json。"; };
        controls.Children.Add(acknowledge); dialog.ShowDialog();
    }
    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!busy) return;
        e.Cancel = true;
        if (MessageBox.Show(this, "文件操作尚未结束。是否取消尚未开始的项目，等待当前项目安全结束后退出？选择“否”继续等待。", Title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        { exitAfterCancel = true; operationCancel?.Cancel(); }
    }
    private void Save() => Try(session.Save);
    private void Try(Action action) { try { action(); } catch (Exception ex) { Status.Text = ex.Message; store.Log(ex.ToString()); } }
    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.FocusedElement is TextBoxBase || Keyboard.FocusedElement is ComboBox) return;
        if (e.Key == Key.F5) RefreshClick(sender, e);
        else if (e.Key == Key.Enter) OpenCurrent();
        else if (e.Key == Key.Space) ShowPreview();
        else if (e.Key == Key.Delete) DeleteClick(sender, e);
        else if (e.Key == Key.Z && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) UndoClick(sender, e);
        else if (e.Key == Key.A && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) { session.SelectAll(); ShowPictures(); }
        else if (e.Key == Key.Escape) { session.ClearSelection(); ShowPictures(); }
        else if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down) { session.Navigate(e.Key is Key.Left or Key.Up ? -1 : 1); ShowPictures(); PictureGrid.ScrollTo(session.CurrentPicture); }
        else if (e.Key >= Key.D1 && e.Key <= Key.D9) _ = MoveDigit(e.Key - Key.D0, false);
        else if (e.Key >= Key.NumPad1 && e.Key <= Key.NumPad9) _ = MoveDigit(e.Key - Key.NumPad0, false);
        else return;
        e.Handled = true;
    }
}
