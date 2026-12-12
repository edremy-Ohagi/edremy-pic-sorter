using System.IO;
using System.Text.Json;
using Edremy.PicSorter.Domain;
using Edremy.PicSorter.Infrastructure;

namespace Edremy.PicSorter.Tests;

public sealed class FileOperationTests
{
    [Fact]
    public async Task Repeated_cancellation_and_restart_keep_every_completed_move_in_the_same_durable_batch()
    {
        using var fixture = new SyntheticWorkspace();
        var paths = Enumerable.Range(0, 3).Select(i => fixture.Image($"source/{i}.png")).ToArray();
        var store = new PortableStore(fixture.Folder("app"));
        using var firstCancel = new CancellationTokenSource();
        var operations = new FileOperations(store, new CancellingMove(firstCancel));
        await operations.MoveAsync(paths, fixture.Folder("target"), null, firstCancel.Token);
        using var secondCancel = new CancellationTokenSource();
        operations = new FileOperations(store, new CancellingMove(secondCancel));
        operations.ReadRecovery();
        await operations.RetryRecoveryAsync(null, secondCancel.Token);
        operations = new FileOperations(store, new WindowsFileActions());
        var recovery = operations.ReadRecovery()!;
        Assert.Equal(2, recovery.Completed);
        Assert.Single(recovery.Items, i => i.State == ItemState.Pending);
        await operations.RetryRecoveryAsync(null, default);
        Assert.Equal(3, operations.ReadUndo()!.Completed);
        Assert.Equal(3, (await operations.UndoAsync(null, default)).Completed);
        Assert.All(paths, path => Assert.True(File.Exists(path)));
    }
    [Fact]
    public async Task Resuming_a_cancelled_batch_keeps_previously_completed_items_in_undo()
    {
        using var fixture = new SyntheticWorkspace();
        var first = fixture.Image("source/first.png"); var second = fixture.Image("source/second.png");
        using var cancellation = new CancellationTokenSource();
        var actions = new CancellingMove(cancellation);
        var store = new PortableStore(fixture.Folder("app"));
        var operations = new FileOperations(store, actions);
        var cancelled = await operations.MoveAsync([first, second], fixture.Folder("target"), null, cancellation.Token);
        Assert.Equal(1, cancelled.Completed);
        operations = new FileOperations(store, new WindowsFileActions());
        Assert.NotNull(operations.ReadRecovery());
        var resumed = await operations.RetryRecoveryAsync(null, default);
        Assert.Equal(2, resumed.Completed);
        Assert.Equal(2, operations.ReadUndo()!.Completed);
        var undo = await operations.UndoAsync(null, default);
        Assert.Equal(2, undo.Completed); Assert.True(File.Exists(first)); Assert.True(File.Exists(second));
    }
    private sealed class CancellingMove(CancellationTokenSource cancellation) : IFileActions
    {
        public string Move(string source, string destination, FileFingerprint expected, Action copied)
        { var result = new WindowsFileActions().Move(source, destination, expected, copied); cancellation.Cancel(); return result; }
        public string Recycle(string source) => throw new NotSupportedException();
    }
    [Fact]
    public async Task Real_move_renames_conflicts_flattens_and_undo_never_overwrites()
    {
        using var fixture = new SyntheticWorkspace();
        var first = fixture.Image("source/first/a.png");
        var second = fixture.Image("source/second/a.png");
        var existing = fixture.Image("target/a.png");
        var originalBytes = File.ReadAllBytes(existing);
        var store = new PortableStore(fixture.Folder("app"));
        var operations = new FileOperations(store, new WindowsFileActions());
        var moved = await operations.MoveAsync([first, second], fixture.Folder("target"), null, default);
        Assert.Equal(2, moved.Completed);
        Assert.EndsWith("a (1).png", moved.Items[0].Destination);
        Assert.EndsWith("a (2).png", moved.Items[1].Destination);
        Assert.Equal(originalBytes, File.ReadAllBytes(existing));
        Assert.False(File.Exists(first));
        fixture.Image("source/first/a.png"); // An external file now occupies one original name.
        var undo = await operations.UndoAsync(null, default);
        Assert.Equal(1, undo.Completed);
        Assert.Equal(ItemState.Failed, undo.Items[0].State);
        Assert.True(File.Exists(moved.Items[0].Destination));
        Assert.True(File.Exists(second));
        Assert.Null(operations.Recovery);
    }

    [Fact]
    public async Task Partial_failure_and_cancel_keep_unstarted_sources_and_durable_record()
    {
        using var fixture = new SyntheticWorkspace();
        var first = fixture.Image("source/1.png");
        var second = fixture.Image("source/2.png");
        var missing = fixture.SafePath("source/missing.png");
        var store = new PortableStore(fixture.Folder("app"));
        using var cancellation = new CancellationTokenSource();
        var files = new AfterMoveActions(() => cancellation.Cancel());
        var operations = new FileOperations(store, files);
        var batch = await operations.MoveAsync([missing, first, second], fixture.Folder("target"), null, cancellation.Token);
        Assert.Equal(ItemState.Failed, batch.Items[0].State);
        Assert.Equal(ItemState.Completed, batch.Items[1].State);
        Assert.Equal(ItemState.Pending, batch.Items[2].State);
        Assert.True(File.Exists(second));
        var restarted = new FileOperations(store, new WindowsFileActions());
        Assert.NotNull(restarted.ReadRecovery());
        var retried = await restarted.RetryRecoveryAsync(null, default);
        Assert.Equal(2, retried.Completed);
        Assert.False(File.Exists(second));
    }

    [Fact]
    public async Task A_racing_destination_is_not_overwritten_and_batch_continues()
    {
        using var fixture = new SyntheticWorkspace();
        var first = fixture.Image("source/1.png");
        var second = fixture.Image("source/2.png");
        var target = fixture.Folder("target");
        var actions = new RacingActions();
        var operations = new FileOperations(new PortableStore(fixture.Folder("app")), actions);
        var batch = await operations.MoveAsync([first, second], target, null, default);
        Assert.Equal(ItemState.Failed, batch.Items[0].State);
        Assert.True(File.Exists(first));
        Assert.Equal("other-writer", File.ReadAllText(Path.Combine(target, "1.png")));
        Assert.Equal(ItemState.Completed, batch.Items[1].State);
    }

    [Fact]
    public async Task Undo_rejects_an_externally_modified_picture()
    {
        using var fixture = new SyntheticWorkspace();
        var source = fixture.Image();
        var operations = new FileOperations(new PortableStore(fixture.Folder("app")), new WindowsFileActions());
        var moved = await operations.MoveAsync([source], fixture.Folder("target"), null, default);
        File.AppendAllText(moved.Items[0].Destination!, "changed-by-another-writer");
        var undo = await operations.UndoAsync(null, default);
        Assert.Equal(ItemState.Failed, undo.Items[0].State);
        Assert.False(File.Exists(source));
        Assert.True(File.Exists(moved.Items[0].Destination));
    }

    [Theory]
    [InlineData(false, true, ItemState.Completed)]
    [InlineData(true, false, ItemState.Pending)]
    [InlineData(true, true, ItemState.Uncertain)]
    [InlineData(false, false, ItemState.Uncertain)]
    public void Recovery_uses_fingerprints_and_does_not_guess(bool sourceExists, bool destinationExists, ItemState expected)
    {
        using var fixture = new SyntheticWorkspace();
        var source = fixture.Image();
        var fingerprint = FileFingerprint.Read(source);
        var destination = fixture.SafePath("target/image.png");
        fixture.Folder("target");
        if (destinationExists) { File.Copy(source, destination); File.SetLastWriteTimeUtc(destination, File.GetLastWriteTimeUtc(source)); }
        if (!sourceExists) File.Delete(source);
        var store = new PortableStore(fixture.Folder("app"));
        WriteJournal(store, new OperationBatch { Action = FileAction.Move, Items = [new() { Source = source, Destination = destination, Fingerprint = fingerprint, State = ItemState.Running }] });
        var recovered = new FileOperations(store, new WindowsFileActions()).ReadRecovery();
        Assert.Equal(expected, recovered!.Items[0].State);
        Assert.Equal(sourceExists, File.Exists(source));
        Assert.Equal(destinationExists, File.Exists(destination));
    }

    [Fact]
    public async Task Interrupted_recycle_with_a_missing_source_is_uncertain_and_cannot_be_retried()
    {
        using var fixture = new SyntheticWorkspace();
        var source = fixture.Image();
        var fingerprint = FileFingerprint.Read(source); File.Delete(source);
        var store = new PortableStore(fixture.Folder("app"));
        WriteJournal(store, new OperationBatch { Action = FileAction.Recycle, Items = [new() { Source = source, Fingerprint = fingerprint, State = ItemState.Running }] });
        var operations = new FileOperations(store, new WindowsFileActions());
        Assert.Equal(ItemState.Uncertain, operations.ReadRecovery()!.Items[0].State);
        await Assert.ThrowsAsync<InvalidOperationException>(() => operations.RetryRecoveryAsync(null, default));
    }

    [Fact]
    public async Task Recycle_unavailable_does_not_fall_back_to_delete()
    {
        using var fixture = new SyntheticWorkspace();
        var source = fixture.Image();
        var operations = new FileOperations(new PortableStore(fixture.Folder("app")), new UnavailableRecycleActions());
        var batch = await operations.RecycleAsync([source], null, default);
        Assert.Equal(ItemState.Failed, batch.Items[0].State);
        Assert.True(File.Exists(source));
    }

    [Fact]
    public void Permanent_delete_transfer_is_rejected_by_the_shell_sink()
    {
        var sink = new WindowsFileActions.RecycleSink();
        Assert.True(sink.PreDeleteItem(0, null!) < 0);
        Assert.False(sink.RecycleApproved);
        Assert.Equal(0, sink.PreDeleteItem(0x80, null!));
    }

    [Fact]
    public void Torn_final_update_retains_the_last_durable_record()
    {
        using var fixture = new SyntheticWorkspace();
        var source = fixture.Image();
        var store = new PortableStore(fixture.Folder("app"));
        WriteJournal(store, new OperationBatch { Items = [new() { Source = source, State = ItemState.Pending }] });
        File.AppendAllText(Path.Combine(store.DataDirectory, "operation.jsonl"), "{\"Index\":0,\"Item\":");
        Assert.Equal(ItemState.Pending, new FileOperations(store, new WindowsFileActions()).ReadRecovery()!.Items[0].State);
    }

    private static void WriteJournal(PortableStore store, OperationBatch batch) => File.WriteAllText(Path.Combine(store.DataDirectory, "operation.jsonl"), JsonSerializer.Serialize(batch) + "\n");
    [Fact]
    public async Task Retrying_a_torn_journal_remains_readable_after_another_cancellation()
    {
        using var fixture = new SyntheticWorkspace();
        var paths = Enumerable.Range(0, 2).Select(i => fixture.Image($"source/{i}.png")).ToArray();
        var target = fixture.Folder("target");
        var store = new PortableStore(fixture.Folder("app"));
        WriteJournal(store, new OperationBatch { Items = paths.Select(p => new OperationItem { Source = p, Destination = Path.Combine(target, Path.GetFileName(p)) }).ToList() });
        File.AppendAllText(Path.Combine(store.DataDirectory, "operation.jsonl"), "{\"Index\":0,\"Item\":");
        using var cancellation = new CancellationTokenSource();
        var operations = new FileOperations(store, new CancellingMove(cancellation));
        operations.ReadRecovery();
        await operations.RetryRecoveryAsync(null, cancellation.Token);
        var restarted = new FileOperations(store, new WindowsFileActions());
        Assert.Equal(1, restarted.ReadRecovery()!.Completed);
        Assert.Equal(2, (await restarted.RetryRecoveryAsync(null, default)).Completed);
        Assert.False(File.Exists(Path.Combine(store.DataDirectory, "operation.jsonl")));
    }
    private sealed class AfterMoveActions(Action after) : IFileActions
    {
        public string Move(string source, string destination, FileFingerprint expected, Action copied)
        { var result = new WindowsFileActions().Move(source, destination, expected, copied); after(); return result; }
        public string Recycle(string source) => throw new NotSupportedException();
    }
    private sealed class RacingActions : IFileActions
    {
        private bool once;
        public string Move(string source, string destination, FileFingerprint expected, Action copied)
        { if (!once) { File.WriteAllText(destination, "other-writer"); once = true; } return new WindowsFileActions().Move(source, destination, expected, copied); }
        public string Recycle(string source) => throw new NotSupportedException();
    }
    private sealed class UnavailableRecycleActions : IFileActions
    {
        public string Move(string source, string destination, FileFingerprint expected, Action copied) => throw new NotSupportedException();
        public string Recycle(string source) => throw new IOException("Recycle bin unavailable");
    }
}
