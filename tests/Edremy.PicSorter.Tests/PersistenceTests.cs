using System.IO;
using Edremy.PicSorter.Domain;
using Edremy.PicSorter.Infrastructure;

namespace Edremy.PicSorter.Tests;

public sealed class PersistenceTests
{
    [Fact]
    public void Settings_roundtrip_backup_and_corruption_keep_evidence()
    {
        using var fixture = new SyntheticWorkspace();
        var store = new PortableStore(fixture.Folder("app"));
        var settings = new AppSettings { ThumbnailSize = 256, TargetPlacement = TargetPlacement.Right, Targets = Enumerable.Range(0, 12).Select(i => new TargetFolder(Guid.NewGuid(), "Target " + i, fixture.Folder("target" + i), i < 9 ? i + 1 : null)).ToList() };
        store.Save(settings); settings.ThumbnailSize = 192; store.Save(settings);
        Assert.Equal(12, store.Load().Targets.Count);
        Assert.Equal(192, store.Load().ThumbnailSize);
        Assert.Contains("256", File.ReadAllText(Path.Combine(store.DataDirectory, "settings.json.bak")));
        File.WriteAllText(Path.Combine(store.DataDirectory, "settings.json"), "{torn");
        Assert.ThrowsAny<Exception>(() => store.Load());
        Assert.Equal("{torn", File.ReadAllText(Path.Combine(store.DataDirectory, "settings.json")));
    }
    [Fact]
    public void Log_rotation_bounds_file_count_and_total_bytes()
    {
        using var fixture = new SyntheticWorkspace();
        var store = new PortableStore(fixture.Folder("app"));
        for (var i = 0; i < 850; i++) store.Log(new string('x', 8192));
        var files = Directory.GetFiles(Path.Combine(store.DataDirectory, "logs")).Select(p => new FileInfo(p)).ToArray();
        Assert.InRange(files.Length, 1, 5);
        Assert.True(files.Sum(f => f.Length) < 6L * 1024 * 1024);
    }
    [Fact]
    public void Shortcut_bindings_are_unique_and_independent_of_list_order()
    {
        using var fixture = new SyntheticWorkspace();
        var settings = new AppSettings { Targets = [new(Guid.NewGuid(), "A", fixture.Folder("a"), 3), new(Guid.NewGuid(), "B", fixture.Folder("b"), 7)] };
        settings.Targets.Reverse(); settings.Validate();
        Assert.Equal(7, settings.Targets[0].Digit);
        settings.Targets.Add(new(Guid.NewGuid(), "C", fixture.Folder("c"), 3));
        Assert.Throws<InvalidDataException>(settings.Validate);
    }
    [Theory]
    [InlineData(@"\\server\share\image.png")]
    [InlineData(@"\\?\C:\test\image.png")]
    [InlineData(@"C:\test\image.png:stream")]
    [InlineData(@"relative\file.png")]
    public void Unsafe_path_shapes_are_rejected(string path) => Assert.Throws<ArgumentException>(() => PathRules.NormalizeLocal(path));
}
