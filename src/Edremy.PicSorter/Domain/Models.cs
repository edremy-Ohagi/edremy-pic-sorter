using System.IO;

namespace Edremy.PicSorter.Domain;

public sealed record Picture(string FullPath, long Size, DateTime ModifiedUtc)
{
    public string Name { get; } = Path.GetFileName(FullPath);
}

public enum PictureSort { Modified, Name, Path, Size }
public enum TargetPlacement { Bottom, Right }

public sealed record TargetFolder(Guid Id, string Name, string Path, int? Digit = null);

public sealed class AppSettings
{
    public int Version { get; set; } = 1;
    public string? SourceFolder { get; set; }
    public PictureSort Sort { get; set; } = PictureSort.Modified;
    public bool Descending { get; set; } = true;
    public int ThumbnailSize { get; set; } = 160;
    public TargetPlacement TargetPlacement { get; set; }
    public bool ConfirmGridDelete { get; set; } = true;
    public List<TargetFolder> Targets { get; set; } = [];
    public List<string> RecentFolders { get; set; } = [];
    public List<string> FavoriteFolders { get; set; } = [];

    public void Validate()
    {
        if (Version != 1) throw new InvalidDataException("设置版本不受支持，原文件已保留。");
        if (ThumbnailSize is < 64 or > 384) throw new InvalidDataException("缩略图尺寸超出范围。");
        if (!Enum.IsDefined(Sort) || !Enum.IsDefined(TargetPlacement)) throw new InvalidDataException("无效的显示设置。");
        if (Targets is null || RecentFolders is null || FavoriteFolders is null) throw new InvalidDataException("设置列表损坏。");
        if (Targets.Select(x => x.Id).Distinct().Count() != Targets.Count) throw new InvalidDataException("目标编号重复。");
        var digits = Targets.Where(t => t.Digit.HasValue).Select(t => t.Digit!.Value).ToArray();
        if (digits.Any(d => d is < 1 or > 9) || digits.Distinct().Count() != digits.Length)
            throw new InvalidDataException("目标快捷键必须为不重复的 1–9。");
        foreach (var target in Targets)
        {
            if (string.IsNullOrWhiteSpace(target.Name)) throw new InvalidDataException("目标名称不能为空。");
            PathRules.NormalizeLocal(target.Path);
        }
        if (SourceFolder is not null) PathRules.NormalizeLocal(SourceFolder);
        foreach (var path in RecentFolders.Concat(FavoriteFolders)) PathRules.NormalizeLocal(path);
    }
}

public sealed record QueryRequest(string Source, string Search, IReadOnlyList<string> ExcludedFolders);

public interface IIndexProvider
{
    Task<IReadOnlyList<Picture>> QueryAsync(QueryRequest request, CancellationToken cancellationToken);
}

public interface ISettingsStore
{
    AppSettings Load();
    void Save(AppSettings settings);
}
