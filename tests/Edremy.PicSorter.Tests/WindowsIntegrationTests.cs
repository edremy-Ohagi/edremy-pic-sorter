using System.IO;
using Edremy.PicSorter.Domain;
using Edremy.PicSorter.Infrastructure;

namespace Edremy.PicSorter.Tests;

public sealed class CrossVolumeFactAttribute : FactAttribute
{
    public CrossVolumeFactAttribute()
    { if (Environment.GetEnvironmentVariable("PICSORTER_SECOND_TEST_ROOT") is null) Skip = "Use scripts/test.ps1 -CrossVolume for a second generated test root."; }
}
public sealed class RecycleFactAttribute : FactAttribute
{
    public RecycleFactAttribute()
    { if (Environment.GetEnvironmentVariable("PICSORTER_ENABLE_RECYCLE_TESTS") != "1") Skip = "Use scripts/test.ps1 -Recycle to test one generated file in the Windows Recycle Bin."; }
}
public sealed class WindowsIntegrationTests
{
    [CrossVolumeFact]
    public async Task Cross_volume_round_trip_preserves_bytes_and_handles_same_name_without_overwrite()
    {
        using var source = new SyntheticWorkspace();
        using var destination = new SyntheticWorkspace(Environment.GetEnvironmentVariable("PICSORTER_SECOND_TEST_ROOT"));
        Assert.NotEqual(Path.GetPathRoot(source.Root), Path.GetPathRoot(destination.Root));
        var picture = source.Image(); var bytes = File.ReadAllBytes(picture);
        var existing = destination.Image("target/image.png");
        var existingBytes = File.ReadAllBytes(existing);
        var operations = new FileOperations(new PortableStore(source.Folder("app")), new WindowsFileActions());
        var moved = await operations.MoveAsync([picture], destination.Folder("target"), null, default);
        Assert.Equal(1, moved.Completed); Assert.Equal(1, moved.Renamed);
        Assert.False(File.Exists(picture)); Assert.Equal(bytes, File.ReadAllBytes(moved.Items[0].Destination!));
        Assert.Equal(existingBytes, File.ReadAllBytes(existing));
        var restored = await operations.UndoAsync(null, default);
        Assert.Equal(1, restored.Completed); Assert.Equal(bytes, File.ReadAllBytes(picture));
        Assert.False(File.Exists(moved.Items[0].Destination)); Assert.Equal(existingBytes, File.ReadAllBytes(existing));
    }

    [RecycleFact]
    public void Recycle_returns_an_existing_bin_file_with_the_generated_bytes()
    {
        using var fixture = new SyntheticWorkspace();
        var picture = fixture.Image(); var bytes = File.ReadAllBytes(picture);
        var destination = new WindowsFileActions().Recycle(picture);
        Assert.False(File.Exists(picture)); Assert.True(File.Exists(destination));
        Assert.Contains("$Recycle.Bin", destination, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(bytes, File.ReadAllBytes(destination));
        // Intentionally leave this one synthetic entry in the bin. Never empty it.
    }
}
