using System.Text.Json;
using NasControl.Models;

namespace NasControl.Services;

/// <summary>Loads and saves %APPDATA%\NasControl\config.json.</summary>
public static class ConfigStore
{
    /// <summary>NASCONTROL_CONFIG_DIR replaces the folder, so the app can be tried without the real stations.</summary>
    public static string FolderPath { get; } =
        Environment.GetEnvironmentVariable("NASCONTROL_CONFIG_DIR") is { Length: > 0 } folder
            ? folder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NasControl");

    public static string FilePath { get; } = Path.Combine(FolderPath, "config.json");

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    /// <summary>
    /// Loads the config. A corrupt file is moved aside (config.json.broken-*) so it is
    /// never silently overwritten; the path of the backup is returned in <paramref name="brokenBackup"/>.
    /// </summary>
    public static AppConfig Load(out string? brokenBackup)
    {
        brokenBackup = null;
        if (!File.Exists(FilePath))
            return new AppConfig();

        try
        {
            var json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<AppConfig>(json, Options) ?? new AppConfig();
        }
        catch (JsonException)
        {
            brokenBackup = FilePath + ".broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            File.Move(FilePath, brokenBackup);
            return new AppConfig();
        }
    }

    /// <summary>Writes to a temp file first, then replaces, so a crash never leaves half a file.</summary>
    public static void Save(AppConfig config)
    {
        Directory.CreateDirectory(FolderPath);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(config, Options));
        File.Move(tmp, FilePath, overwrite: true);
    }
}
