using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Edremy.PicSorter.Infrastructure;

namespace Edremy.PicSorter.Domain;

public enum FileAction { Move, Recycle, Undo }
public enum ItemState { Pending, Running, Copied, Completed, Failed, Uncertain }
public sealed record FileFingerprint(long Length, long ModifiedTicks, string Sha256)
{
    public static FileFingerprint Read(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return new(file.Length, File.GetLastWriteTimeUtc(path).Ticks, Convert.ToHexString(SHA256.HashData(file)));
    }
}
public sealed class OperationItem
{
    public required string Source { get; init; }
    public string? Destination { get; set; }
    public FileFingerprint? Fingerprint { get; set; }
    public ItemState State { get; set; }
    public string? Error { get; set; }
}
public sealed class OperationBatch
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public FileAction Action { get; init; }
    public DateTime StartedUtc { get; init; } = DateTime.UtcNow;
    public List<OperationItem> Items { get; init; } = [];
    public bool Finished { get; set; }
    public int Completed => Items.Count(i => i.State == ItemState.Completed);
    public int Renamed => Action == FileAction.Move ? Items.Count(i => i.State == ItemState.Completed && i.Destination is not null && !string.Equals(Path.GetFileName(i.Source), Path.GetFileName(i.Destination), StringComparison.OrdinalIgnoreCase)) : 0;
    public string Summary => $"完成 {Completed:N0} · 改名 {Renamed:N0} · 失败 {Items.Count(i => i.State == ItemState.Failed):N0} · 待处理 {Items.Count(i => i.State == ItemState.Pending):N0} · 不确定 {Items.Count(i => i.State is ItemState.Running or ItemState.Copied or ItemState.Uncertain):N0}";
}
public interface IFileActions
{
    string Move(string source, string destination, FileFingerprint expected, Action copied);
    string Recycle(string source);
}

/// <summary>One durable queue, shared by batch and preview. A journal survives an interrupted item.</summary>
public sealed class FileOperations(PortableStore store, IFileActions files)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private string JournalPath => Path.Combine(store.DataDirectory, "operation.jsonl");
    private string UndoPath => Path.Combine(store.DataDirectory, "undo.json");
    public OperationBatch? Recovery { get; private set; }
    public bool Busy { get; private set; }

    public OperationBatch? ReadRecovery()
    {
        if (!File.Exists(JournalPath)) return Recovery = null;
        var lines = File.ReadAllLines(JournalPath);
        if (lines.Length == 0) throw new InvalidDataException("操作日志为空。请保留 data 并检查日志，不会继续文件操作。");
        var batch = JsonSerializer.Deserialize<OperationBatch>(lines[0]) ?? throw new InvalidDataException("操作日志损坏。");
        for (var i = 1; i < lines.Length; i++)
        {
            try
            {
                var update = JsonSerializer.Deserialize<JournalUpdate>(lines[i])!;
                if (update.Index < 0 || update.Index >= batch.Items.Count) throw new InvalidDataException("操作记录索引损坏。");
                batch.Items[update.Index] = update.Item;
            }
            catch (JsonException) when (i == lines.Length - 1) { /* A torn final append leaves the previous durable state. */ }
        }
        foreach (var item in batch.Items)
        {
            if (item.State == ItemState.Pending) continue;
            if (item.State == ItemState.Failed) continue;
            var sourceExists = File.Exists(item.Source);
            var destinationMatches = item.Destination is { } target && File.Exists(target) && Matches(target, item.Fingerprint);
            if (item.State == ItemState.Completed && batch.Action == FileAction.Recycle)
                continue; // Recorded Shell success is evidence; a missing source alone is never proof of recycle.
            if (!sourceExists && destinationMatches) item.State = ItemState.Completed;
            else if (sourceExists && Matches(item.Source, item.Fingerprint) && item.Destination is not null
                && !File.Exists(item.Destination) && item.State != ItemState.Completed) item.State = ItemState.Pending;
            else { item.State = ItemState.Uncertain; item.Error = "磁盘状态与记录不能确定匹配；请核对源与目标，禁止自动重试。"; }
        }
        return Recovery = batch;
    }

    private static bool Matches(string path, FileFingerprint? fingerprint)
    {
        if (fingerprint is null) return false;
        try { return FileFingerprint.Read(path) == fingerprint; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    public OperationBatch? ReadUndo() => File.Exists(UndoPath) ? JsonSerializer.Deserialize<OperationBatch>(File.ReadAllBytes(UndoPath)) : null;

    public Task<OperationBatch> MoveAsync(IEnumerable<string> paths, string destination, IProgress<OperationItem>? progress, CancellationToken token)
    {
        PathRules.EnsureAvailableFolder(destination);
        var batch = new OperationBatch { Action = FileAction.Move, Items = paths.Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(p => new OperationItem { Source = PathRules.NormalizeLocal(p), Destination = Path.Combine(destination, Path.GetFileName(p)) }).ToList() };
        return RunAsync(batch, progress, token);
    }
    public Task<OperationBatch> RecycleAsync(IEnumerable<string> paths, IProgress<OperationItem>? progress, CancellationToken token) =>
        RunAsync(new() { Action = FileAction.Recycle, Items = paths.Distinct(StringComparer.OrdinalIgnoreCase).Select(p => new OperationItem { Source = PathRules.NormalizeLocal(p) }).ToList() }, progress, token);

    public Task<OperationBatch> UndoAsync(IProgress<OperationItem>? progress, CancellationToken token)
    {
        var last = ReadUndo() ?? throw new InvalidOperationException("没有可撤销的移动。");
        var batch = new OperationBatch { Action = FileAction.Undo, Items = last.Items.Where(i => i.State == ItemState.Completed && i.Destination is not null)
            .Select(i => new OperationItem { Source = i.Destination!, Destination = i.Source, Fingerprint = i.Fingerprint }).ToList() };
        return RunAsync(batch, progress, token);
    }

    public Task<OperationBatch> RetryRecoveryAsync(IProgress<OperationItem>? progress, CancellationToken token)
    {
        var batch = Recovery ?? throw new InvalidOperationException("没有待恢复操作。");
        if (batch.Items.Any(i => i.State == ItemState.Uncertain)) throw new InvalidOperationException("先人工核对不确定项目并确认保留记录，再处理其他文件。");
        // Preserve the whole batch, including earlier completions. The checkpoint is
        // replaced atomically so a torn final append cannot corrupt a later retry.
        return RunAsync(batch, progress, token, resume: true);
    }

    public void ArchiveRecovery()
    {
        if (Busy) throw new InvalidOperationException("文件操作尚未结束。");
        if (Recovery is { } batch)
        {
            store.WriteAtomic("recovery-reviewed.json", batch);
            if (batch.Action == FileAction.Move && batch.Completed > 0) store.WriteAtomic("undo.json", batch);
        }
        if (File.Exists(JournalPath)) File.Delete(JournalPath);
        Recovery = null;
    }

    private async Task<OperationBatch> RunAsync(OperationBatch batch, IProgress<OperationItem>? progress, CancellationToken token, bool resume = false)
    {
        await gate.WaitAsync(token);
        try
        {
            if (resume)
            {
                if (!ReferenceEquals(Recovery, batch) || !File.Exists(JournalPath)) throw new InvalidOperationException("待恢复操作记录已改变，请重新核对。");
            }
            else if (Recovery is not null || File.Exists(JournalPath)) throw new InvalidOperationException("先核对未完成操作记录。");
            if (batch.Items.Count == 0) return batch;
            Busy = true;
            return await Task.Run(() => Execute(batch, progress, token, resume));
        }
        finally { Busy = false; gate.Release(); }
    }

    private OperationBatch Execute(OperationBatch batch, IProgress<OperationItem>? progress, CancellationToken token, bool resume)
    {
        if (resume) Checkpoint(batch);
        using (var journal = new FileStream(JournalPath, resume ? FileMode.Append : FileMode.CreateNew, FileAccess.Write, FileShare.Read))
        {
            if (!resume) Append(journal, batch);
            for (var index = 0; index < batch.Items.Count; index++)
            {
                if (token.IsCancellationRequested) break; // Finish the current item safely before honoring cancel.
                var item = batch.Items[index];
                if (item.State != ItemState.Pending) continue;
                try
                {
                    PathRules.EnsureRegularFile(item.Source);
                    var fingerprint = FileFingerprint.Read(item.Source);
                    if (item.Fingerprint is not null && item.Fingerprint != fingerprint)
                        throw new IOException("文件在操作后被其他程序修改；拒绝移动或撤销。");
                    item.Fingerprint = fingerprint;
                    if (batch.Action != FileAction.Recycle)
                    {
                        PathRules.EnsureAvailableFolder(Path.GetDirectoryName(item.Destination!)!);
                        PathRules.RejectReparsePoints(item.Destination!);
                        if (PathRules.Same(Path.GetDirectoryName(item.Source)!, Path.GetDirectoryName(item.Destination!)!))
                            throw new IOException("图片已在目标文件夹中。");
                        if (batch.Action == FileAction.Move) item.Destination = UniqueDestination(item.Destination!);
                        else if (File.Exists(item.Destination) || Directory.Exists(item.Destination)) throw new IOException("原位置已有文件，撤销不会覆盖或自动改名。");
                    }
                    item.State = ItemState.Running;
                    Append(journal, new JournalUpdate(index, item));
                    if (batch.Action == FileAction.Recycle) item.Destination = files.Recycle(item.Source);
                    else item.Destination = files.Move(item.Source, item.Destination!, fingerprint, () =>
                    {
                        item.State = ItemState.Copied;
                        Append(journal, new JournalUpdate(index, item));
                    });
                    item.State = ItemState.Completed;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException or InvalidOperationException or ArgumentException)
                {
                    item.State = item.State is ItemState.Running or ItemState.Copied && !File.Exists(item.Source)
                        || item.State == ItemState.Copied ? ItemState.Uncertain : ItemState.Failed;
                    item.Error = ex.Message;
                }
                Append(journal, new JournalUpdate(index, item));
                progress?.Report(item);
            }
        }
        batch.Finished = true;
        store.WriteAtomic("last-operation.json", batch);
        if (batch.Action == FileAction.Move && batch.Completed > 0) store.WriteAtomic("undo.json", batch);
        if (batch.Action == FileAction.Undo) store.WriteAtomic("undo.json", new OperationBatch { Action = FileAction.Move });
        if (batch.Items.Any(i => i.State is ItemState.Uncertain or ItemState.Pending)) Recovery = batch;
        else { File.Delete(JournalPath); Recovery = null; }
        return batch;
    }

    private void Checkpoint(OperationBatch batch)
    {
        var temporary = Path.Combine(store.DataDirectory, $".operation-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) Append(stream, batch);
            File.Replace(temporary, JournalPath, JournalPath + ".bak", true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private static void Append<T>(FileStream journal, T value)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value);
        journal.Write(bytes);
        journal.WriteByte(10);
        journal.Flush(true);
    }
    private sealed record JournalUpdate(int Index, OperationItem Item);

    public static string UniqueDestination(string path)
    {
        var folder = Path.GetDirectoryName(path)!;
        var stem = Path.GetFileNameWithoutExtension(path);
        var extension = Path.GetExtension(path);
        for (var i = 1; File.Exists(path) || Directory.Exists(path); i++)
            path = Path.Combine(folder, $"{stem} ({i}){extension}");
        return path;
    }
}
