using System.IO;

namespace Edremy.PicSorter.Domain;

public static class PathRules
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp", ".tif", ".tiff", ".heic", ".heif" };

    public static string NormalizeLocal(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            throw new ArgumentException("请选择本机磁盘上的绝对路径。");
        var full = Path.GetFullPath(path);
        if (full.StartsWith(@"\") || full.IndexOf(':', 2) >= 0)
            throw new ArgumentException("不支持网络路径、设备路径或文件数据流。");
        return Path.TrimEndingDirectorySeparator(full);
    }

    public static void EnsureAvailableFolder(string path)
    {
        path = NormalizeLocal(path);
        if (new DriveInfo(Path.GetPathRoot(path)!).DriveType == DriveType.Network)
            throw new ArgumentException("不支持映射网络磁盘。");
        if (!Directory.Exists(path)) throw new DirectoryNotFoundException("文件夹不存在或无法访问。");
        RejectReparsePoints(path);
    }

    public static void RejectReparsePoints(string path)
    {
        for (string? current = NormalizeLocal(path); current is not null; current = Path.GetDirectoryName(current))
            if ((File.Exists(current) || Directory.Exists(current)) && File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("为防止路径跳转，首版不操作符号链接或目录联接中的文件。");
    }

    public static void EnsureRegularFile(string path)
    {
        path = NormalizeLocal(path);
        EnsureAvailableFolder(Path.GetDirectoryName(path)!);
        RejectReparsePoints(path);
        if (!File.Exists(path) || !IsPicture(path)) throw new IOException("图片不存在或文件类型不支持。");
    }

    public static bool IsUnder(string path, string folder)
    {
        var child = NormalizeLocal(path);
        var parent = NormalizeLocal(folder);
        return !string.Equals(child, parent, StringComparison.OrdinalIgnoreCase)
            && child.StartsWith(Path.EndsInDirectorySeparator(parent) ? parent : parent + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase);
    }

    public static bool Same(string a, string b) => string.Equals(NormalizeLocal(a), NormalizeLocal(b), StringComparison.OrdinalIgnoreCase);

    public static bool IsPicture(string path) => Extensions.Contains(Path.GetExtension(path));

    public static bool Allowed(string file, QueryRequest request)
    {
        try
        {
            return IsPicture(file) && IsUnder(file, request.Source)
                && !request.ExcludedFolders.Any(folder => Same(file, folder) || IsUnder(file, folder));
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException) { return false; }
    }
}
