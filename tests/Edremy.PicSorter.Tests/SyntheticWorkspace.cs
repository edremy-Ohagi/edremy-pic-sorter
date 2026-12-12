using System.IO;

namespace Edremy.PicSorter.Tests;

/// <summary>Every mutation test owns a fresh marked directory. No existing pictures are input.</summary>
public sealed class SyntheticWorkspace : IDisposable
{
    private readonly string marker = Guid.NewGuid().ToString("N");
    public string Root { get; }
    private readonly string allowedRoot;

    public SyntheticWorkspace(string? explicitRoot = null)
    {
        allowedRoot = Path.GetFullPath(explicitRoot ?? Environment.GetEnvironmentVariable("PICSORTER_TEST_ROOT")
            ?? throw new InvalidOperationException("Use scripts/test.ps1: isolated test root must be explicit."));
        if (Path.GetPathRoot(allowedRoot) == allowedRoot) throw new InvalidOperationException("Drive root is not a test root.");
        RejectReparsePoints(allowedRoot);
        Root = Path.Combine(allowedRoot, "synthetic-" + marker);
        Directory.CreateDirectory(Root);
        File.WriteAllText(Path.Combine(Root, ".pic-sorter-test"), marker);
    }

    public string Folder(string relative)
    {
        var path = SafePath(relative);
        Directory.CreateDirectory(path);
        return path;
    }

    public string Image(string relative = "source/image.png")
    {
        var file = SafePath(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write);
        // Newly generated 1x1 PNG, never sourced from the user's files.
        stream.Write(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/lX8AAAAASUVORK5CYII="));
        return file;
    }

    public string SafePath(string relative)
    {
        var path = Path.GetFullPath(Path.Combine(Root, relative));
        if (!path.StartsWith(Root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Fixture path escaped its owned directory.");
        RejectReparsePoints(path);
        return path;
    }

    private static void RejectReparsePoints(string path)
    {
        for (var current = path; current is not null; current = Path.GetDirectoryName(current))
            if ((File.Exists(current) || Directory.Exists(current)) && File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint))
                throw new InvalidOperationException("Reparse point is forbidden in test paths.");
    }

    public void Dispose()
    {
        if (!Root.StartsWith(allowedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || File.ReadAllText(Path.Combine(Root, ".pic-sorter-test")) != marker)
            throw new InvalidOperationException("Refusing cleanup of unowned test directory.");
        RejectReparsePoints(Root);
        foreach (var entry in Directory.EnumerateFileSystemEntries(Root, "*", SearchOption.AllDirectories)) RejectReparsePoints(entry);
        Directory.Delete(Root, true);
    }
}
