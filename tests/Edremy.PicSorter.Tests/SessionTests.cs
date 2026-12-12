using System.IO;
using Edremy.PicSorter.Domain;
using Edremy.PicSorter.Infrastructure;

namespace Edremy.PicSorter.Tests;

public sealed class SessionTests
{
    [Fact]
    public async Task Batch_restore_updates_the_list_once_preserving_scope_and_order_without_duplicates()
    {
        using var fixture = new SyntheticWorkspace();
        var source = fixture.Folder("source");
        var first = fixture.Image("source/a.png");
        var second = fixture.Image("source/b.png");
        var outside = fixture.Image("outside/c.png");
        var store = new PortableStore(fixture.Folder("app"));
        var session = new SortingSession(new FakeIndex([Make(first), Make(second)]), store);
        await session.OpenSourceAsync(source);
        session.Sort(PictureSort.Name, false);
        session.Click(second);
        session.ApplyCompletedMany([new() { Source = first, State = ItemState.Completed }], false);
        session.AddRestoredMany([second, first, first, outside]);
        Assert.Equal(new[] { first, second }, session.Pictures.Select(p => p.FullPath));
        Assert.Equal(new[] { second }, session.Selected);
    }
    [Fact]
    public async Task Full_session_keeps_current_separate_filters_scope_and_persists_preferences()
    {
        using var files = new SyntheticWorkspace();
        var source = files.Folder("source");
        var first = files.Image("source/a.png");
        var second = files.Image("source/sub/b.png");
        var target = files.Folder("source/sorted");
        var hidden = files.Image("source/sorted/c.png");
        var outside = files.Image("other/d.png");
        var store = new PortableStore(files.Folder("application"));
        store.Save(new() { Targets = [new(Guid.NewGuid(), "归类", target, 1)] });
        var index = new FakeIndex([Make(first), Make(second), Make(hidden), Make(outside), Make(Path.Combine(source, "text.txt"))]);
        var session = new SortingSession(index, store);
        await session.OpenSourceAsync(source);
        Assert.Equal(2, session.Pictures.Count);
        session.Click(first);
        session.Click(second);
        Assert.Equal(2, session.ActionPaths(false).Length);
        Assert.Equal(new[] { second }, session.ActionPaths(true));
        session.SetCurrent(first);
        Assert.Equal(2, session.Selected.Count);
        Assert.Equal(new[] { first }, session.ActionPaths(true));
        session.Sort(PictureSort.Name, false);
        await session.RefreshAsync();
        Assert.Equal(2, session.Selected.Count);
        await session.SearchAsync("*.png | ext:txt");
        Assert.Empty(session.Selected);
        Assert.Null(session.CurrentPicture);
        Assert.Equal(2, session.Pictures.Count); // Even a malicious/expanding query cannot bypass the result filter.
        var restarted = new SortingSession(index, store);
        Assert.Equal(source, restarted.Settings.SourceFolder);
        Assert.Equal(PictureSort.Name, restarted.Settings.Sort);
        Assert.Equal("", restarted.Search);
        Assert.Empty(restarted.Selected);
    }

    [Fact]
    public async Task Range_and_all_selection_only_use_current_results()
    {
        using var files = new SyntheticWorkspace();
        var source = files.Folder("source");
        var pictures = Enumerable.Range(0, 10).Select(i => Make(files.Image($"source/{i:00}.png"))).ToArray();
        var session = new SortingSession(new FakeIndex(pictures), new PortableStore(files.Folder("app")));
        await session.OpenSourceAsync(source);
        session.Sort(PictureSort.Name, false);
        session.Click(pictures[2].FullPath);
        session.Click(pictures[5].FullPath, true);
        Assert.Equal(4, session.Selected.Count);
        session.Navigate(1);
        Assert.Equal(4, session.Selected.Count);
        session.SelectAll();
        Assert.Equal(10, session.Selected.Count);
        session.ClearSelection();
        Assert.Empty(session.Selected);
    }

    [Fact]
    public void Unknown_settings_version_is_preserved_and_startup_is_rejected()
    {
        using var files = new SyntheticWorkspace();
        var store = new PortableStore(files.Folder("app"));
        var settings = Path.Combine(store.DataDirectory, "settings.json");
        const string original = "{\"Version\":999,\"future\":true}";
        File.WriteAllText(settings, original);
        Assert.Throws<InvalidDataException>(() => store.Load());
        Assert.Equal(original, File.ReadAllText(settings));
    }

    private static Picture Make(string path) => new(path, 10, DateTime.UtcNow);
    private sealed class FakeIndex(IReadOnlyList<Picture> pictures) : IIndexProvider
    {
        public Task<IReadOnlyList<Picture>> QueryAsync(QueryRequest request, CancellationToken cancellationToken) => Task.FromResult(pictures);
    }
}
