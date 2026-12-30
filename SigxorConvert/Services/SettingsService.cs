using System.IO;
using System.Text.Json;
using SigxorConvert.Infrastructure;
using SigxorConvert.Models;

namespace SigxorConvert.Services;

/// <summary>settings.json 读写：读取失败回退默认值，保存时容错处理 IO 异常（由调用方提示）。</summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    public AppSettings Current { get; private set; } = new();

    public SettingsService()
    {
        Load();
    }

    public void Load()
    {
        bool loaded = false;
        Current = new AppSettings();
        try
        {
            if (File.Exists(AppPaths.SettingsPath))
            {
                string json = File.ReadAllText(AppPaths.SettingsPath);
                Current = JsonSerializer.Deserialize<AppSettings>(json, Options) ?? new AppSettings();
                loaded = true;
            }
        }
        catch
        {
            Current = new AppSettings();
        }

        if (!loaded)
            TryImportLegacy(Current);

        AppSettings.Normalize(Current);
    }

    /// <summary>首次启动（新数据目录没有设置）时只读导入改名前的 SigConvert 设置，不改动旧文件；失败不阻塞启动。</summary>
    private static void TryImportLegacy(AppSettings target)
    {
        try
        {
            string legacyPath = Path.Combine(AppPaths.LegacyProductDataDirectory, "settings.json");
            if (!File.Exists(legacyPath)) return;

            string json = File.ReadAllText(legacyPath);
            AppSettings? legacy = JsonSerializer.Deserialize<AppSettings>(json, Options);
            if (legacy is null) return;

            target.DefaultFormat = legacy.DefaultFormat;
            target.DefaultQuality = legacy.DefaultQuality;
            target.OverwriteExisting = legacy.OverwriteExisting;
            target.DarkMode = legacy.DarkMode;
            target.CheckUpdatesOnStartup = legacy.CheckUpdatesOnStartup;
        }
        catch
        {
            // 旧设置损坏或不可读时保持默认值
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(AppPaths.DataDirectory);
        string json = JsonSerializer.Serialize(Current, Options);
        string temp = AppPaths.SettingsPath + ".tmp";
        File.WriteAllText(temp, json);
        File.Move(temp, AppPaths.SettingsPath, overwrite: true);
    }
}
