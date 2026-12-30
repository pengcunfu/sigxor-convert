using System.IO;

namespace SigxorConvert.Infrastructure;

/// <summary>应用数据目录：文档\FNSoftware\SigxorConvert（统一位于文档\FNSoftware 提供商根目录下）。</summary>
public static class AppPaths
{
    public const string VendorName = "FNSoftware";
    public const string ProductName = "SigxorConvert";

    private static readonly string DocumentsDirectory =
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    public static string DataDirectory { get; } = Path.Combine(DocumentsDirectory, VendorName, ProductName);

    /// <summary>改名前的数据目录（原 SigConvert）：首次启动只读导入设置，不改动其中文件。</summary>
    public static string LegacyProductDataDirectory { get; } =
        Path.Combine(DocumentsDirectory, VendorName, "SigConvert");

    public static string SettingsPath => Path.Combine(DataDirectory, "settings.json");
    public static string LogDirectory => Path.Combine(DataDirectory, "Logs");
    public static string WebView2Directory => Path.Combine(DataDirectory, "WebView2");
    public static string WebAssetsDirectory => Path.Combine(DataDirectory, "WebAssets");
    public static string CrashLogPath => Path.Combine(DataDirectory, "crash.log");

    private static readonly object Sync = new();
    private static bool _ensured;

    public static void EnsureCreated()
    {
        lock (Sync)
        {
            if (_ensured) return;
            Directory.CreateDirectory(DataDirectory);
            Directory.CreateDirectory(LogDirectory);
            Directory.CreateDirectory(WebView2Directory);
            Directory.CreateDirectory(WebAssetsDirectory);
            _ensured = true;
        }
    }
}
