using Edremy.PicSorter.Infrastructure;

namespace Edremy.PicSorter.Tests;

public sealed class ThumbnailTests
{
    [Fact]
    public async Task Cancelled_and_live_viewports_can_share_thumbnail_requests_without_losing_the_result()
    {
        using var fixture = new SyntheticWorkspace();
        var path = fixture.Image();
        using var thumbnails = new ThumbnailService();
        using var previousViewport = new CancellationTokenSource();
        var old = thumbnails.RequestAsync(path, 96, previousViewport.Token);
        previousViewport.Cancel();
        var visible = Enumerable.Range(0, 20).Select(_ => thumbnails.RequestAsync(path, 96, default)).ToArray();
        await Task.WhenAll(visible.Prepend(old)).WaitAsync(TimeSpan.FromSeconds(15));
        Assert.True(thumbnails.TryGet(path, 96, out var image));
        Assert.NotNull(image);
        Assert.Equal(1, thumbnails.CachedCount);
    }
}
