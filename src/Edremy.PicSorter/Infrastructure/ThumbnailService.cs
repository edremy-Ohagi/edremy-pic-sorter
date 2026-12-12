using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace Edremy.PicSorter.Infrastructure;

/// <summary>Bounded in-memory LRU. Disk thumbnails belong to Windows, not to this application.</summary>
public sealed class ThumbnailService : IDisposable
{
    private readonly Dictionary<string, BitmapSource?> cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly LinkedList<string> order = new();
    private readonly Dictionary<string, LinkedListNode<string>> positions = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim workers = new(2, 2);
    private readonly Dictionary<string, TaskCompletionSource<bool>> pending = new(StringComparer.OrdinalIgnoreCase);
    private bool disposed;
    public int CachedCount { get { lock (cache) return cache.Count; } }
    public const int Capacity = 192; // At most ~108 MiB of decoded 384x384 BGRA pixels.
    public bool TryGet(string path, int size, out BitmapSource? image)
    {
        var key = Key(path, size);
        lock (cache)
        {
            if (!cache.TryGetValue(key, out image)) return false;
            order.Remove(positions[key]);
            order.AddLast(positions[key]);
            return true;
        }
    }
    private static string Key(string path, int size) => path + "|" + size;
    public async Task<bool> RequestAsync(string path, int size, CancellationToken token)
    {
        var key = Key(path, size);
        if (token.IsCancellationRequested) return false;
        TaskCompletionSource<bool> completion;
        Task? existing = null;
        lock (cache)
        {
            if (disposed || cache.ContainsKey(key)) return false;
            if (pending.TryGetValue(key, out completion!)) existing = completion.Task;
            else pending[key] = completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }
        if (existing is not null)
        {
            await existing;
            if (token.IsCancellationRequested) return false;
            lock (cache) { if (cache.ContainsKey(key)) return true; }
            return await RequestAsync(path, size, token);
        }
        try
        {
            await workers.WaitAsync(token);
            BitmapSource? result;
            try
            {
                token.ThrowIfCancellationRequested();
                var task = new TaskCompletionSource<BitmapSource?>(TaskCreationOptions.RunContinuationsAsynchronously);
                var thread = new Thread(() =>
                {
                    try { task.SetResult(GetWindowsThumbnail(path, size)); }
                    catch (Exception ex) when (ex is COMException or IOException or ArgumentException) { task.SetResult(null); }
                }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "PicSorter.Thumbnail" };
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                result = await task.Task;
            }
            finally { workers.Release(); }
            token.ThrowIfCancellationRequested();
            lock (cache)
            {
                if (disposed) return false;
                cache[key] = result;
                positions[key] = order.AddLast(key);
                while (cache.Count > Capacity)
                {
                    var first = order.First!.Value;
                    cache.Remove(first); positions.Remove(first); order.RemoveFirst();
                }
                return true;
            }
        }
        catch (OperationCanceledException) { return false; }
        finally { lock (cache) pending.Remove(key); completion.TrySetResult(true); }
    }
    public void Clear() { lock (cache) { cache.Clear(); order.Clear(); positions.Clear(); } }
    public void Dispose() { lock (cache) { disposed = true; Clear(); } }

    private static BitmapSource? GetWindowsThumbnail(string path, int size)
    {
        var iid = typeof(IShellItemImageFactory).GUID;
        if (SHCreateItemFromParsingName(path, 0, ref iid, out var factory) < 0) return null;
        try
        {
            var dimensions = new PixelSize { Width = size, Height = size };
            var hr = factory.GetImage(dimensions, 0x8 | 0x10, out var bitmap); // Thumbnail only + cache only.
            if (hr < 0) hr = factory.GetImage(dimensions, 0x8, out bitmap);
            if (hr < 0 || bitmap == 0) return null;
            try
            {
                var source = Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                return source;
            }
            finally { DeleteObject(bitmap); }
        }
        finally { Marshal.ReleaseComObject(factory); }
    }
    [StructLayout(LayoutKind.Sequential)] private struct PixelSize { public int Width; public int Height; }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory { [PreserveSig] int GetImage(PixelSize size, uint flags, out nint bitmap); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SHCreateItemFromParsingName(string path, nint bind, ref Guid iid, out IShellItemImageFactory factory);
    [DllImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool DeleteObject(nint handle);
}
