using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Edremy.PicSorter.Domain;

namespace Edremy.PicSorter.Infrastructure;

public sealed class EverythingIndex : IIndexProvider
{
    private static readonly SemaphoreSlim QueryGate = new(1, 1);

    public static string BuildQuery(QueryRequest request)
    {
        var source = PathRules.NormalizeLocal(request.Source);
        var quoted = "\"" + Path.TrimEndingDirectorySeparator(source) + Path.DirectorySeparatorChar + "\"";
        var query = quoted + " ext:jpg;jpeg;png;webp;gif;bmp;tif;tiff;heic;heif";
        foreach (var folder in request.ExcludedFolders)
            query += " !\"" + Path.TrimEndingDirectorySeparator(PathRules.NormalizeLocal(folder)) + Path.DirectorySeparatorChar + "\"";
        if (!string.IsNullOrWhiteSpace(request.Search)) query += " <" + request.Search + ">";
        return query;
    }

    public async Task<IReadOnlyList<Picture>> QueryAsync(QueryRequest request, CancellationToken cancellationToken)
    {
        PathRules.EnsureAvailableFolder(request.Source);
        await QueryGate.WaitAsync(cancellationToken);
        try
        {
            return await Task.Run<IReadOnlyList<Picture>>(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                Native.Everything_Reset();
                Native.Everything_SetSearchW(BuildQuery(request));
                Native.Everything_SetRequestFlags(0x4 | 0x10 | 0x40);
                Native.Everything_SetSort(14);
                if (!Native.Everything_QueryW(true))
                    throw new InvalidOperationException($"无法连接 Everything 默认实例（SDK 错误 {Native.Everything_GetLastError()}）。请先运行普通版/便携版 Everything，再按 F5。Lite 版不支持。");
                var count = Native.Everything_GetNumResults();
                var results = new List<Picture>((int)Math.Min(count, 1000000));
                var buffer = new StringBuilder(32768);
                for (uint i = 0; i < count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!Native.Everything_IsFileResult(i)) continue;
                    buffer.Clear();
                    var length = Native.Everything_GetResultFullPathNameW(i, buffer, (uint)buffer.Capacity);
                    if (length == 0 || length >= buffer.Capacity) continue;
                    var path = buffer.ToString();
                    if (!PathRules.Allowed(path, request)) continue;
                    Native.Everything_GetResultSize(i, out var size);
                    var modified = Native.Everything_GetResultDateModified(i, out var time) && time >= 0
                        ? DateTime.FromFileTimeUtc(time) : DateTime.MinValue;
                    results.Add(new(path, size, modified));
                }
                return results;
            }, cancellationToken);
        }
        finally { Native.Everything_Reset(); QueryGate.Release(); }
    }

    private static class Native
    {
        private const string Dll = "Everything64.dll";
        [DllImport(Dll)] internal static extern void Everything_Reset();
        [DllImport(Dll, CharSet = CharSet.Unicode)] internal static extern void Everything_SetSearchW(string search);
        [DllImport(Dll)] internal static extern void Everything_SetRequestFlags(uint flags);
        [DllImport(Dll)] internal static extern void Everything_SetSort(uint sort);
        [DllImport(Dll)] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool Everything_QueryW([MarshalAs(UnmanagedType.Bool)] bool wait);
        [DllImport(Dll)] internal static extern uint Everything_GetLastError();
        [DllImport(Dll)] internal static extern uint Everything_GetNumResults();
        [DllImport(Dll)] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool Everything_IsFileResult(uint index);
        [DllImport(Dll, CharSet = CharSet.Unicode)] internal static extern uint Everything_GetResultFullPathNameW(uint index, StringBuilder path, uint length);
        [DllImport(Dll)] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool Everything_GetResultSize(uint index, out long size);
        [DllImport(Dll)] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool Everything_GetResultDateModified(uint index, out long time);
    }
}
