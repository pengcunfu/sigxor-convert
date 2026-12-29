using System.IO;

namespace SigConvert.Infrastructure;

/// <summary>应用数据目录：文档\FNSoftware\SigConvert（与 DevEnv / SigXor 等同一提供商根目录）。</summary>
public static class AppPaths
{
    public const string VendorName = "FNSoftware";
    public const string ProductName = "SigConvert";

    private static readonly string DocumentsDirectory =
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    public static string DataDirectory { get; } = Path.Combine(DocumentsDirectory, VendorName, ProductName);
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
