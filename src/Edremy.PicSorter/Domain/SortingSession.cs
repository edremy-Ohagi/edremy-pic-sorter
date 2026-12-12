namespace Edremy.PicSorter.Domain;

/// <summary>The behavioral boundary shared by the grid and the single-picture preview.</summary>
public sealed class SortingSession(IIndexProvider index, ISettingsStore store)
{
    private readonly HashSet<string> selected = new(StringComparer.OrdinalIgnoreCase);
    private int generation;
    private string? anchor;
    private readonly HashSet<string> removedHere = new(StringComparer.OrdinalIgnoreCase);
    public TimeSpan LastQueryDuration { get; private set; }
    public AppSettings Settings { get; } = store.Load();
    public IReadOnlyList<Picture> Pictures { get; private set; } = [];
    public IReadOnlySet<string> Selected => selected;
    public string? CurrentPicture { get; private set; }
    public string Search { get; private set; } = "";

    public async Task OpenSourceAsync(string source, CancellationToken token = default)
    {
        source = PathRules.NormalizeLocal(source);
        PathRules.EnsureAvailableFolder(source);
        Settings.SourceFolder = source;
        Settings.RecentFolders.RemoveAll(p => PathRules.Same(p, source));
        Settings.RecentFolders.Insert(0, source);
        Settings.RecentFolders = Settings.RecentFolders.Take(20).ToList();
        Search = "";
        ClearSelection();
        CurrentPicture = null;
        Pictures = [];
        store.Save(Settings);
        await RefreshAsync(false, token);
    }

    public async Task SearchAsync(string search, CancellationToken token = default)
    {
        if (Search != search) { Search = search; ClearSelection(); CurrentPicture = null; Pictures = []; }
        await RefreshAsync(true, token);
    }

    public async Task RefreshAsync(bool preserve = true, CancellationToken token = default)
    {
        var requestGeneration = Interlocked.Increment(ref generation);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        if (Settings.SourceFolder is not { } source) return;
        var excluded = Settings.Targets.Select(t => t.Path).Where(p => PathRules.IsUnder(p, source)).ToArray();
        var request = new QueryRequest(source, Search, excluded);
        var found = await index.QueryAsync(request, token);
        token.ThrowIfCancellationRequested();
        if (requestGeneration != generation) return;
        // Never trust query syntax to enforce scope. Do the large-list work away from the dispatcher.
        var sort = Settings.Sort; var descending = Settings.Descending;
        var removed = removedHere.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var result = await Task.Run(() =>
        {
            var pictures = Order(found.Where(p => PathRules.Allowed(p.FullPath, request)
                && (!removed.Contains(p.FullPath) || System.IO.File.Exists(p.FullPath)))
                .DistinctBy(p => p.FullPath, StringComparer.OrdinalIgnoreCase), sort, descending);
            return (pictures, paths: pictures.Select(p => p.FullPath).ToHashSet(StringComparer.OrdinalIgnoreCase));
        }, token);
        token.ThrowIfCancellationRequested();
        if (requestGeneration != generation) return;
        Pictures = result.pictures;
        var paths = result.paths;
        LastQueryDuration = clock.Elapsed;
        if (preserve) selected.IntersectWith(paths); else ClearSelection();
        if (CurrentPicture is not null && !paths.Contains(CurrentPicture)) CurrentPicture = null;
        if (anchor is not null && !paths.Contains(anchor)) anchor = null;
    }

    public void Sort(PictureSort sort, bool descending, bool persist = true)
    {
        Settings.Sort = sort;
        Settings.Descending = descending;
        Pictures = Order(Pictures, sort, descending);
        if (persist) store.Save(Settings);
    }

    private static Picture[] Order(IEnumerable<Picture> pictures, PictureSort sort, bool descending)
    {
        IOrderedEnumerable<Picture> ordered = sort switch
        {
            PictureSort.Name => descending ? pictures.OrderByDescending(p => p.Name, StringComparer.OrdinalIgnoreCase) : pictures.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase),
            PictureSort.Path => descending ? pictures.OrderByDescending(p => p.FullPath, StringComparer.OrdinalIgnoreCase) : pictures.OrderBy(p => p.FullPath, StringComparer.OrdinalIgnoreCase),
            PictureSort.Size => descending ? pictures.OrderByDescending(p => p.Size) : pictures.OrderBy(p => p.Size),
            _ => descending ? pictures.OrderByDescending(p => p.ModifiedUtc) : pictures.OrderBy(p => p.ModifiedUtc)
        };
        return ordered.ThenBy(p => p.FullPath, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public void Click(string path, bool range = false)
    {
        var paths = Pictures.Select(p => p.FullPath).ToList();
        var at = paths.FindIndex(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
        if (at < 0) return;
        CurrentPicture = paths[at];
        var start = anchor is null ? -1 : paths.FindIndex(p => string.Equals(p, anchor, StringComparison.OrdinalIgnoreCase));
        if (range && start >= 0)
            foreach (var item in paths.GetRange(Math.Min(start, at), Math.Abs(start - at) + 1)) selected.Add(item);
        else { if (!selected.Add(path)) selected.Remove(path); anchor = paths[at]; }
    }

    public void SetCurrent(string path)
    {
        if (Pictures.Any(p => string.Equals(p.FullPath, path, StringComparison.OrdinalIgnoreCase))) CurrentPicture = path;
    }

    public void Navigate(int offset)
    {
        if (Pictures.Count == 0) { CurrentPicture = null; return; }
        var at = Pictures.ToList().FindIndex(p => string.Equals(p.FullPath, CurrentPicture, StringComparison.OrdinalIgnoreCase));
        CurrentPicture = Pictures[Math.Clamp(at + offset, 0, Pictures.Count - 1)].FullPath;
    }

    public void SelectAll() { foreach (var item in Pictures) selected.Add(item.FullPath); }
    public void SelectRange(IEnumerable<string> paths) { var allowed = Pictures.Select(p => p.FullPath).ToHashSet(StringComparer.OrdinalIgnoreCase); foreach (var path in paths) if (allowed.Contains(path)) selected.Add(path); }
    public void ClearSelection() { selected.Clear(); anchor = null; }
    public string[] ActionPaths(bool preview) => preview ? CurrentPicture is { } current ? [current] : []
        : Pictures.Where(p => selected.Contains(p.FullPath)).Select(p => p.FullPath).ToArray();
    public void Save() { Settings.Validate(); store.Save(Settings); }

    public void ApplyCompleted(OperationItem item, bool preview)
    {
        if (item.State != ItemState.Completed) return;
        var index = Pictures.ToList().FindIndex(p => string.Equals(p.FullPath, item.Source, StringComparison.OrdinalIgnoreCase));
        var wasCurrent = string.Equals(CurrentPicture, item.Source, StringComparison.OrdinalIgnoreCase);
        Pictures = Pictures.Where(p => !string.Equals(p.FullPath, item.Source, StringComparison.OrdinalIgnoreCase)).ToArray();
        selected.Remove(item.Source);
        removedHere.Add(item.Source);
        if (wasCurrent) CurrentPicture = preview && Pictures.Count > 0 ? Pictures[Math.Clamp(index, 0, Pictures.Count - 1)].FullPath : null;
    }

    public void ApplyCompletedMany(IReadOnlyList<OperationItem> completed, bool preview)
    {
        var paths = completed.Where(i => i.State == ItemState.Completed).Select(i => i.Source).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (paths.Count == 0) return;
        var at = Pictures.ToList().FindIndex(p => string.Equals(p.FullPath, CurrentPicture, StringComparison.OrdinalIgnoreCase));
        var wasCurrent = CurrentPicture is not null && paths.Contains(CurrentPicture);
        Pictures = Pictures.Where(p => !paths.Contains(p.FullPath)).ToArray();
        selected.ExceptWith(paths);
        removedHere.UnionWith(paths);
        if (wasCurrent) CurrentPicture = preview && Pictures.Count > 0 ? Pictures[Math.Clamp(at, 0, Pictures.Count - 1)].FullPath : null;
    }

    public void AddRestored(string path) => AddRestoredMany([path]);

    public void AddRestoredMany(IEnumerable<string> paths)
    {
        var restored = paths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        removedHere.ExceptWith(restored);
        if (Settings.SourceFolder is not { } source) return;
        var request = new QueryRequest(source, Search, Settings.Targets.Select(t => t.Path).Where(p => PathRules.IsUnder(p, source)).ToArray());
        if (!string.IsNullOrWhiteSpace(Search)) return;
        var additions = new List<Picture>();
        foreach (var path in restored.Where(p => PathRules.Allowed(p, request)))
        {
            try { var info = new System.IO.FileInfo(path); if (info.Exists) additions.Add(new(path, info.Length, info.LastWriteTimeUtc)); }
            catch (System.IO.IOException) { }
        }
        Pictures = Pictures.Where(p => !restored.Contains(p.FullPath)).Concat(additions).ToArray();
        Sort(Settings.Sort, Settings.Descending, false);
    }
}
