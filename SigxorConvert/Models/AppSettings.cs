namespace SigxorConvert.Models;

/// <summary>持久化到 文档\FNSoftware\SigxorConvert\settings.json 的用户设置。</summary>
public sealed class AppSettings
{
    public string DefaultFormat { get; set; } = Core.ImageFormatCatalog.DefaultFormat;
    public int DefaultQuality { get; set; } = Core.ImageFormatCatalog.DefaultQuality;
    public bool OverwriteExisting { get; set; }
    public bool DarkMode { get; set; }
    public bool CheckUpdatesOnStartup { get; set; } = true;

    /// <summary>把越界或未知字段规整回合法范围。</summary>
    public static void Normalize(AppSettings settings)
    {
        settings.DefaultFormat =
            Core.ImageFormatCatalog.Find(settings.DefaultFormat)?.Id ?? Core.ImageFormatCatalog.DefaultFormat;
        settings.DefaultQuality = Math.Clamp(settings.DefaultQuality, 1, 100);
    }
}
