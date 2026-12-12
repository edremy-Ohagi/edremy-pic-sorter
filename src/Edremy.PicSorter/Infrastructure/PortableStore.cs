using System.IO;
using System.Text;
using System.Text.Json;
using Edremy.PicSorter.Domain;

namespace Edremy.PicSorter.Infrastructure;

public sealed class PortableStore : ISettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    public string DataDirectory { get; }
    private string SettingsPath => Path.Combine(DataDirectory, "settings.json");

    public PortableStore(string applicationDirectory)
    {
        DataDirectory = Path.Combine(PathRules.NormalizeLocal(applicationDirectory), "data");
        Directory.CreateDirectory(DataDirectory);
        var probe = Path.Combine(DataDirectory, $".write-probe-{Guid.NewGuid():N}");
        using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
    }

    public AppSettings Load()
    {
        if (!File.Exists(SettingsPath)) return new();
        var bytes = File.ReadAllBytes(SettingsPath);
        using var document = JsonDocument.Parse(bytes);
        if (!document.RootElement.TryGetProperty("Version", out var version) || version.GetInt32() != 1)
            throw new InvalidDataException("不支持的设置版本；原文件已保留，停止启动，避免覆盖。");
        var settings = JsonSerializer.Deserialize<AppSettings>(bytes) ?? throw new InvalidDataException("设置文件为空。");
        settings.Validate();
        return settings;
    }

    public void Save(AppSettings settings)
    {
        settings.Validate();
        WriteAtomic("settings.json", settings);
    }

    public void WriteAtomic<T>(string name, T value)
    {
        if (Path.GetFileName(name) != name || string.IsNullOrEmpty(name)) throw new ArgumentException("Invalid data filename.");
        var file = Path.Combine(DataDirectory, name);
        var temporary = Path.Combine(DataDirectory, $".{name}-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, value, JsonOptions);
                stream.Flush(true);
            }
            if (File.Exists(file)) File.Replace(temporary, file, file + ".bak", true);
            else File.Move(temporary, file);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public void Log(string message)
    {
        var directory = Path.Combine(DataDirectory, "logs");
        Directory.CreateDirectory(directory);
        var active = Path.Combine(directory, "app.log");
        if (File.Exists(active) && new FileInfo(active).Length >= 1024 * 1024)
        {
            for (var i = 3; i >= 1; i--)
            {
                var from = Path.Combine(directory, $"app.{i}.log");
                if (File.Exists(from)) File.Move(from, Path.Combine(directory, $"app.{i + 1}.log"), true);
            }
            File.Move(active, Path.Combine(directory, "app.1.log"), true);
        }
        var bounded = message.Length > 8192 ? message[..8192] : message;
        File.AppendAllText(active, $"{DateTime.UtcNow:O} {bounded}{Environment.NewLine}", Encoding.UTF8);
    }
}
