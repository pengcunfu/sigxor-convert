using System.IO;
using System.Text.Json;
using SigConvert.Infrastructure;
using SigConvert.Models;

namespace SigConvert.Services;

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
        try
        {
            if (File.Exists(AppPaths.SettingsPath))
            {
                string json = File.ReadAllText(AppPaths.SettingsPath);
                Current = JsonSerializer.Deserialize<AppSettings>(json, Options) ?? new AppSettings();
            }
        }
        catch
        {
            Current = new AppSettings();
        }

        AppSettings.Normalize(Current);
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
