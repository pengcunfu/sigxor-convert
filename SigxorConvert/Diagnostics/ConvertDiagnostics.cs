using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text.Json;
using System.Windows.Forms;
using SigxorConvert.Core;
using SigxorConvert.Shell;

namespace SigxorConvert.Diagnostics;

/// <summary>
/// 自检入口：一次跑完三组探针（窗口与 SPA 加载、图片转换、主题切换）。
/// 用法：SigxorConvert.exe --convert-check [报告路径]
/// </summary>
public static class ConvertDiagnostics
{
    public const string Argument = "--convert-check";

    public static async Task<int> RunAllAsync(string reportPath)
    {
        var app = new ConvertApp([], [], diagnostics: true);
        int failures = 0;
        try
        {
            ProbeOutput.Section("=== 1/3 窗口与视图加载 ===");
            failures += await WindowProbeAsync(app);

            ProbeOutput.Section("=== 2/3 图片转换 ===");
            failures += await ConvertProbeAsync(app);

            ProbeOutput.Section("=== 3/3 主题切换 ===");
            failures += await ThemeProbeAsync(app);
        }
        catch (Exception ex)
        {
            failures++;
            ProbeOutput.Line("FATAL " + ex);
        }
        finally
        {
            app.ShutdownForDiagnostics();
        }

        ProbeOutput.Blank();
        ProbeOutput.Line(failures == 0 ? "全部通过" : $"共 {failures} 项失败");

        string text = ProbeOutput.Flush();
        try
        {
            File.WriteAllText(
                string.IsNullOrWhiteSpace(reportPath) ? "convert-check.txt" : reportPath,
                text);
        }
        catch
        {
            // 报告写不出去不影响退出码
        }

        return failures == 0 ? 0 : 1;
    }

    private static void Check(ref int failures, string name, bool ok, string? detail = null)
    {
        if (!ok) failures++;
        ProbeOutput.Line($"{(ok ? "OK    " : "FAIL  ")}{name}{(detail is null ? "" : ": " + detail)}");
    }

    private static async Task<bool> WaitForAsync(Func<bool> condition, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        while (!condition() && sw.ElapsedMilliseconds < timeoutMs)
            await Task.Delay(25);
        return condition();
    }

    private static async Task<JsonElement?> WaitForSelectorAsync(WebShellWindow window, string selector, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            try
            {
                JsonElement? res = await window.InvokeJsAsync("probe.query", new { selector });
                if (res is { ValueKind: JsonValueKind.Object } value
                    && value.TryGetProperty("exists", out JsonElement exists)
                    && exists.ValueKind == JsonValueKind.True)
                {
                    return value.Clone();
                }
            }
            catch
            {
                // 页面尚未就绪时重试
            }
            await Task.Delay(150);
        }
        return null;
    }

    private static async Task<int> WindowProbeAsync(ConvertApp app)
    {
        int failures = 0;
        app.ShowMainWindow();
        MainWindowForm? window = app.MainWindow;
        bool opened = await WaitForAsync(() => window is not null && window.IsHandleCreated, 10000);
        Check(ref failures, "主窗口创建", opened);
        if (!opened || window is null) return failures;

        bool uiReady = await WaitForAsync(() => window.IsUiReady, 15000);
        Check(ref failures, "SPA 发出 ui.ready", uiReady);

        JsonElement? page = await WaitForSelectorAsync(window, "[data-testid=\"convert-page\"]", 10000);
        Check(ref failures, "转换页渲染", page is not null);

        JsonElement? options = await window.InvokeJsAsync(
            "probe.query", new { selector = "#format-select option" });
        int optionCount = options is { ValueKind: JsonValueKind.Object } o
            && o.TryGetProperty("count", out JsonElement count) && count.TryGetInt32(out int n) ? n : 0;
        Check(ref failures, "输出格式选项", optionCount == ImageFormatCatalog.Formats.Count, $"count={optionCount}");

        JsonElement? button = await window.InvokeJsAsync(
            "probe.query", new { selector = "[data-testid=\"btn-convert\"]" });
        bool hasButton = button is { ValueKind: JsonValueKind.Object } b
            && b.TryGetProperty("exists", out JsonElement exists) && exists.ValueKind == JsonValueKind.True;
        Check(ref failures, "开始转换按钮", hasButton);
        return failures;
    }

    private static async Task<int> ConvertProbeAsync(ConvertApp app)
    {
        int failures = 0;
        MainWindowForm? window = app.MainWindow;
        if (window is null)
        {
            Check(ref failures, "主窗口可用", false);
            return failures;
        }

        string tempDir = Path.Combine(Path.GetTempPath(), "SigxorConvert-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            string source = Path.Combine(tempDir, "sample.png");
            using (var bitmap = new Bitmap(64, 48))
            {
                using Graphics g = Graphics.FromImage(bitmap);
                g.Clear(Color.Orange);
                bitmap.Save(source, ImageFormat.Png);
            }

            JsonElement? res = await window.InvokeJsAsync("probe.invoke", new
            {
                method = "convert.start",
                @params = new
                {
                    files = new[] { source },
                    format = "jpg",
                    quality = 80,
                    outputDirectory = tempDir,
                    overwriteExisting = true,
                    maxWidth = 32,
                    maxHeight = 0,
                },
            });

            bool ok = false;
            int successCount = 0;
            if (res is { ValueKind: JsonValueKind.Object } obj)
            {
                ok = obj.TryGetProperty("ok", out JsonElement okElement) && okElement.ValueKind == JsonValueKind.True;
                if (obj.TryGetProperty("successCount", out JsonElement sc) && sc.TryGetInt32(out int n))
                    successCount = n;
            }
            Check(ref failures, "bridge convert.start 返回成功", ok && successCount == 1, $"successCount={successCount}");

            string output = Path.Combine(tempDir, "sample.jpg");
            bool exists = File.Exists(output);
            Check(ref failures, "输出 JPG 文件生成", exists);
            if (exists)
            {
                byte[] head = File.ReadAllBytes(output).Take(3).ToArray();
                bool isJpeg = head.Length == 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF;
                Check(ref failures, "输出为 JPEG 数据", isJpeg);

                using var image = System.Drawing.Image.FromStream(new MemoryStream(File.ReadAllBytes(output)));
                Check(ref failures, "最大宽度限制生效", image.Width == 32 && image.Height == 24,
                    $"{image.Width}x{image.Height}");
            }
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { /* 忽略清理失败 */ }
        }

        return failures;
    }

    private static async Task<int> ThemeProbeAsync(ConvertApp app)
    {
        int failures = 0;
        MainWindowForm? window = app.MainWindow;
        if (window is null)
        {
            Check(ref failures, "主窗口可用", false);
            return failures;
        }

        await window.InvokeJsAsync("theme.set", new { dark = true });
        await Task.Delay(100);
        JsonElement? dark = await window.InvokeJsAsync("probe.getTheme");
        bool isDark = dark is { ValueKind: JsonValueKind.Object } d
            && d.TryGetProperty("dark", out JsonElement darkProp) && darkProp.ValueKind == JsonValueKind.True;
        Check(ref failures, "切换深色主题", isDark);

        await window.InvokeJsAsync("theme.set", new { dark = false });
        await Task.Delay(100);
        JsonElement? light = await window.InvokeJsAsync("probe.getTheme");
        bool isLight = light is { ValueKind: JsonValueKind.Object } l
            && l.TryGetProperty("dark", out JsonElement lightProp) && lightProp.ValueKind == JsonValueKind.False;
        Check(ref failures, "切换浅色主题", isLight);
        return failures;
    }
}
