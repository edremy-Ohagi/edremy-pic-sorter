using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Edremy.PicSorter.Controls;
using Edremy.PicSorter.Domain;

namespace Edremy.PicSorter.Tests;

public sealed class GridRenderingTests
{
    [Fact]
    public async Task A_large_grid_stops_scheduling_layout_after_it_becomes_idle()
    {
        using var fixture = new SyntheticWorkspace();
        var path = fixture.Image();
        var finished = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                using var grid = new ThumbnailGrid();
                grid.Update(Enumerable.Range(0, 100000).Select(_ => new Picture(path, 68, DateTime.UtcNow)).ToArray(), new HashSet<string>(), null);
                var scroll = new ScrollViewer { CanContentScroll = true, Content = grid, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
                var window = new Window { Content = scroll, Width = 650, Height = 500, Left = -30000, Top = -30000, ShowInTaskbar = false };
                var layouts = 0;
                grid.LayoutUpdated += (_, _) => layouts++;
                var phase = 0;
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
                timer.Tick += (_, _) =>
                {
                    if (phase++ == 0) { layouts = 0; return; }
                    timer.Stop(); window.Close();
                    if (grid.ScrollOwner != scroll || grid.ViewportHeight < 100 || scroll.ScrollableHeight < 10000)
                        finished.TrySetException(new InvalidOperationException($"Owner={grid.ScrollOwner == scroll}; viewport={grid.ViewportHeight}; extent={grid.ExtentHeight}; scrollable={scroll.ScrollableHeight}; render={grid.RenderSize}"));
                    else finished.TrySetResult(layouts);
                    Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);
                };
                window.Show(); timer.Start(); Dispatcher.Run();
            }
            catch (Exception error) { finished.TrySetException(error); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA); thread.Start();
        var idleLayouts = await finished.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(idleLayouts <= 3, $"Idle grid ran {idleLayouts} layout passes in 700 ms (expected <= 3).");
    }
}
