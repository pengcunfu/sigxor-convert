using System.Diagnostics;
using System.Text.Json;
using System.Windows.Forms;
using SigxorConvert.Core;
using SigxorConvert.Infrastructure;
using SigxorConvert.Models;
using SigxorConvert.Services;
using SigxorConvert.Shell;

namespace SigxorConvert;

/// <summary>
/// 应用装配（WinForms ApplicationContext）：单实例、主窗口、转换与设置 / 更新逻辑。
/// 界面本身全部由 WebView2 内的 SPA 绘制。
/// </summary>
public sealed class ConvertApp : ApplicationContext
{
    private readonly Control _invoker = new();
    private readonly SettingsService _settings;
    private readonly ImageConversionService _converter = new();
    private readonly List<string> _initialFiles = [];

    private MainWindowForm? _mainWindow;
    private CancellationTokenSource? _convertCts;
    private System.Windows.Forms.Timer? _updateTimer;
    private UpdateInfo? _pendingUpdate;
    private string _startupMessage = "";
    private bool _converting;
    private bool _exiting;

    public static ConvertApp? Current { get; private set; }

    public bool Exiting => _exiting;

    public MainWindowForm? MainWindow => _mainWindow;

    internal SettingsService Settings => _settings;

    public ConvertApp(string[] args, string[] fileArgs, bool diagnostics = false)
    {
        Current = this;
        _ = _invoker.Handle;

        Application.ThreadException += (_, e) => CrashLog.Write(e.Exception, "UI");
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            CrashLog.Write(e.ExceptionObject as Exception, "AppDomain");
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            CrashLog.Write(e.Exception, "Task");
            e.SetObserved();
        };

        AppPaths.EnsureCreated();
        _settings = new SettingsService();
        AppSettings.Normalize(_settings.Current);
        _initialFiles.AddRange(fileArgs);

        if (diagnostics)
            return;

        _ = WebEnvironment.WarmAsync();

        SingleInstance.StartActivateListener(Post, ShowMainWindow);
        SingleInstance.StartFileListener(Post, AddFilesFromExternal);

        HandleStartupHooks();

        if (_settings.Current.CheckUpdatesOnStartup)
            ScheduleUpdateCheck();

        ShowMainWindow();
    }

    /// <summary>把动作投递到 UI 线程（可在任意线程调用）。</summary>
    public void Post(Action action)
    {
        if (_exiting) return;
        try
        {
            if (_invoker.InvokeRequired)
                _invoker.BeginInvoke(action);
            else
                action();
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex, "Post");
        }
    }

    private void HandleStartupHooks()
    {
        if (!string.IsNullOrEmpty(StartupHooks.UpdatedTo))
        {
            try
            {
                File.WriteAllText(
                    Path.Combine(AppContext.BaseDirectory, UpdateService.UpdateReadyMarkerName), "");
            }
            catch (Exception ex)
            {
                CrashLog.Write(ex, "UpdateReadyMarker");
            }
            _startupMessage = $"已更新到 v{StartupHooks.UpdatedTo}";
            return;
        }

        if (!string.IsNullOrEmpty(StartupHooks.RolledBackTo))
        {
            _startupMessage =
                $"新版本 v{StartupHooks.RolledBackFrom} 启动失败，已自动回滚到 v{StartupHooks.RolledBackTo}";
            return;
        }

        if (StartupHooks.ManualRollback)
            _startupMessage = $"已回滚到上一版本（当前 v{VersionInfo.Version}）";
    }

    private void ScheduleUpdateCheck()
    {
        _updateTimer = new System.Windows.Forms.Timer { Interval = 5000 };
        _updateTimer.Tick += async (_, _) =>
        {
            _updateTimer?.Stop();
            _updateTimer?.Dispose();
            _updateTimer = null;
            if (_exiting) return;

            try
            {
                UpdateInfo? info = await new UpdateService().CheckForUpdatesAsync();
                if (info is null || _exiting) return;

                _pendingUpdate = info;
                _mainWindow?.ShowPendingUpdate(info);
            }
            catch (Exception ex)
            {
                CrashLog.Write(ex, "StartupUpdateCheck");
            }
        };
        _updateTimer.Start();
    }

    public void ShowMainWindow()
    {
        if (_exiting) return;

        if (_mainWindow is null)
        {
            _mainWindow = new MainWindowForm(this);
            if (_pendingUpdate is not null)
            {
                UpdateInfo info = _pendingUpdate;
                _mainWindow.UiReady += () => _mainWindow?.ShowPendingUpdate(info);
            }
        }

        try
        {
            if (!_mainWindow.Visible)
                _mainWindow.Show();
            if (_mainWindow.WindowState == FormWindowState.Minimized)
                _mainWindow.WindowState = FormWindowState.Normal;
            _mainWindow.Activate();
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex, "ShowMainWindow");
        }
    }

    /// <summary>二次启动转发过来的文件：追加到主界面文件列表。</summary>
    private void AddFilesFromExternal(string[] paths)
    {
        foreach (string path in paths)
        {
            if (ImageFormatCatalog.IsSupportedInput(path) && !_initialFiles.Contains(path, StringComparer.OrdinalIgnoreCase))
                _initialFiles.Add(path);
        }
        _mainWindow?.SendEvent("files.forwarded", new { paths = _initialFiles.ToArray() });
    }

    // ---------- 主窗口数据与方法 ----------

    public object BuildMainInit()
    {
        AppSettings s = _settings.Current;
        string[] initialFiles = _initialFiles.ToArray();
        _initialFiles.Clear();
        return new
        {
            version = VersionInfo.Version,
            dataDirectory = AppPaths.DataDirectory,
            logDirectory = AppPaths.LogDirectory,
            formats = ImageFormatCatalog.Formats.Select(f => new
            {
                id = f.Id,
                label = f.Label,
                extension = f.Extension,
                supportsQuality = f.SupportsQuality,
            }).ToArray(),
            settings = BuildSettingsDto(),
            initialFiles,
            dark = s.DarkMode,
            rollbackAvailable = UpdateService.HasRollbackBackup,
            pendingUpdate = _pendingUpdate is { } info
                ? new
                {
                    version = info.Version,
                    message = $"发现新版本 v{info.Version}（当前 v{VersionInfo.Version}），在「关于」页点击「检查更新」即可升级。",
                }
                : null,
            updateStatus = new
            {
                state = "idle",
                message = string.IsNullOrEmpty(_startupMessage)
                    ? "从 GitHub Releases 检查更新，下载并校验 SHA256 后自动重启完成升级。"
                    : _startupMessage,
            },
        };
    }

    private object BuildSettingsDto()
    {
        AppSettings s = _settings.Current;
        return new
        {
            defaultFormat = s.DefaultFormat,
            defaultQuality = s.DefaultQuality,
            overwriteExisting = s.OverwriteExisting,
            darkMode = s.DarkMode,
            checkUpdatesOnStartup = s.CheckUpdatesOnStartup,
        };
    }

    public string[] PickFiles()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "选择要转换的图片",
            Multiselect = true,
            CheckFileExists = true,
            Filter = "图片|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tiff;*.tif;*.webp;*.ico|所有文件|*.*",
        };
        return dialog.ShowDialog() == DialogResult.OK ? dialog.FileNames : [];
    }

    public string? PickFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "选择输出目录",
            UseDescriptionForTitle = true,
        };
        return dialog.ShowDialog() == DialogResult.OK ? dialog.SelectedPath : null;
    }

    public async Task<object> ConvertFromUiAsync(JsonElement p)
    {
        if (_converting)
            return new { ok = false, error = "正在转换中，请稍候" };

        string[] files = Json.GetStringArray(p, "files");
        if (files.Length == 0)
            return new { ok = false, error = "请先选择图片" };

        string format = Json.GetString(p, "format") ?? ImageFormatCatalog.DefaultFormat;
        ImageFormatSpec? spec = ImageFormatCatalog.Find(format);
        if (spec is null)
            return new { ok = false, error = $"不支持的输出格式: {format}" };

        int quality = Json.GetInt(p, "quality", ImageFormatCatalog.DefaultQuality);
        if (quality < 1 || quality > 100)
            return new { ok = false, error = "质量需在 1–100 之间" };

        int maxWidth = Json.GetInt(p, "maxWidth", 0);
        int maxHeight = Json.GetInt(p, "maxHeight", 0);
        if (maxWidth < 0 || maxHeight < 0)
            return new { ok = false, error = "最大宽度 / 高度不能为负数" };

        string? outputDirectory = Json.GetString(p, "outputDirectory");
        outputDirectory = string.IsNullOrWhiteSpace(outputDirectory) ? null : outputDirectory.Trim();
        bool overwrite = Json.GetBool(p, "overwriteExisting", _settings.Current.OverwriteExisting);

        var options = new ConversionOptions
        {
            Format = spec.Id,
            OutputDirectory = outputDirectory,
            Quality = quality,
            OverwriteExisting = overwrite,
            MaxWidth = maxWidth,
            MaxHeight = maxHeight,
        };

        _converting = true;
        var cts = new CancellationTokenSource();
        _convertCts = cts;
        try
        {
            var progress = new Progress<ConversionProgress>(item =>
            {
                double percent = item.TotalFiles > 0
                    ? (double)item.ProcessedFiles / item.TotalFiles * 100
                    : 0;
                _mainWindow?.SendEvent("convert.progress", new
                {
                    processedFiles = item.ProcessedFiles,
                    totalFiles = item.TotalFiles,
                    currentFile = item.CurrentFile,
                    percent,
                });
            });

            ConversionBatchResult batch = await _converter.ConvertAsync(files, options, progress, cts.Token);
            return new
            {
                ok = true,
                cancelled = cts.IsCancellationRequested,
                successCount = batch.SuccessCount,
                totalCount = batch.TotalCount,
                results = batch.Results.Select(item => new
                {
                    input = item.Input,
                    output = item.Output,
                    success = item.Success,
                    error = item.Error,
                }).ToArray(),
            };
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex, "Convert");
            return new { ok = false, error = ex.Message };
        }
        finally
        {
            _converting = false;
            if (ReferenceEquals(_convertCts, cts))
                _convertCts = null;
            cts.Dispose();
        }
    }

    public void CancelConversion()
    {
        try { _convertCts?.Cancel(); } catch { /* 忽略 */ }
    }

    public object SaveSettingsFromUi(JsonElement p)
    {
        string format = Json.GetString(p, "defaultFormat") ?? _settings.Current.DefaultFormat;
        ImageFormatSpec? spec = ImageFormatCatalog.Find(format);
        if (spec is null)
            return new { ok = false, error = $"不支持的默认格式: {format}" };

        int quality = Json.GetInt(p, "defaultQuality", _settings.Current.DefaultQuality);
        if (quality < 1 || quality > 100)
            return new { ok = false, error = "默认质量需在 1–100 之间" };

        AppSettings s = _settings.Current;
        s.DefaultFormat = spec.Id;
        s.DefaultQuality = quality;
        s.OverwriteExisting = Json.GetBool(p, "overwriteExisting", s.OverwriteExisting);
        s.DarkMode = Json.GetBool(p, "darkMode", s.DarkMode);
        s.CheckUpdatesOnStartup = Json.GetBool(p, "checkUpdatesOnStartup", s.CheckUpdatesOnStartup);

        try
        {
            _settings.Save();
        }
        catch (Exception ex)
        {
            return new { ok = false, error = $"保存失败：{ex.Message}" };
        }

        _mainWindow?.SendEvent("theme.changed", new { dark = s.DarkMode });
        return new
        {
            ok = true,
            settings = BuildSettingsDto(),
            rollbackAvailable = UpdateService.HasRollbackBackup,
        };
    }

    public void RevealPath(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path))
                return;

            if (File.Exists(path))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"")
                {
                    UseShellExecute = true,
                });
            }
            else if (Directory.Exists(path))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"")
                {
                    UseShellExecute = true,
                });
            }
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex, "RevealPath");
        }
    }

    public void OpenFolder(string which)
    {
        string directory = string.Equals(which, "log", StringComparison.OrdinalIgnoreCase)
            ? AppPaths.LogDirectory
            : AppPaths.DataDirectory;
        try
        {
            Directory.CreateDirectory(directory);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{directory}\"")
            {
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"无法打开目录：{ex.Message}", "燧岚转换", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // ---------- 检查更新 / 回滚 ----------

    public async Task<object> CheckForUpdatesFromUiAsync()
    {
        try
        {
            var service = new UpdateService();
            UpdateInfo? info = await service.CheckForUpdatesAsync();
            if (info is null)
            {
                _pendingUpdate = null;
                return new { status = "up-to-date", message = $"已是最新版本（v{VersionInfo.Version}）" };
            }

            _pendingUpdate = info;
            return new
            {
                status = "available",
                version = info.Version,
                message = $"发现新版本 v{info.Version}（当前 v{VersionInfo.Version}）。",
            };
        }
        catch (Exception ex)
        {
            return new { status = "error", error = ex.Message };
        }
    }

    public async Task<object> ApplyUpdateFromUiAsync()
    {
        if (_pendingUpdate is not { } info)
            return new { ok = false, error = "没有待安装的更新，请先检查更新。" };

        var service = new UpdateService();
        try
        {
            var progress = new Progress<int>(percent =>
            {
                _mainWindow?.SendUpdateStatus(new
                {
                    state = "downloading",
                    version = info.Version,
                    progress = percent,
                    message = $"正在下载 v{info.Version}（{percent}%）...",
                });
            });

            string staged = await service.DownloadAsync(info, progress);
            _mainWindow?.SendUpdateStatus(new
            {
                state = "applying",
                version = info.Version,
                progress = 100,
                message = "下载完成，正在重启并应用更新...",
            });
            await Task.Delay(500);
            service.ApplyAndRestart(staged, info.Version, VersionInfo.Version);
            return new { ok = true };
        }
        catch (Exception ex)
        {
            return new { ok = false, error = ex.Message };
        }
    }

    public object RollbackFromUi()
    {
        if (!UpdateService.HasRollbackBackup)
            return new { ok = false, error = "没有可回滚的备份版本" };

        try
        {
            if (!new UpdateService().RollbackAndRestart())
                return new { ok = false, error = "没有可回滚的备份版本" };
            return new { ok = true };
        }
        catch (Exception ex)
        {
            return new { ok = false, error = ex.Message };
        }
    }

    public static void RequestExit() => Current?.ExitApp();

    public void ExitApp()
    {
        if (_exiting) return;
        _exiting = true;

        try { _updateTimer?.Stop(); _updateTimer?.Dispose(); } catch { }
        try { _convertCts?.Cancel(); } catch { }
        SingleInstance.Dispose();

        if (_mainWindow is not null)
        {
            _mainWindow.AllowClose = true;
            try { _mainWindow.Close(); } catch { }
            _mainWindow = null;
        }

        try { _invoker.Dispose(); } catch { }
        try { ExitThread(); } catch { }
        Environment.Exit(0);
    }

    /// <summary>自检模式收尾：释放主窗口与资源，不触发 Environment.Exit。</summary>
    public void ShutdownForDiagnostics()
    {
        _exiting = true;
        try { _convertCts?.Cancel(); } catch { }
        if (_mainWindow is not null)
        {
            _mainWindow.AllowClose = true;
            try { _mainWindow.Close(); } catch { }
            _mainWindow = null;
        }
        try { _invoker.Dispose(); } catch { }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_exiting)
        {
            try { _convertCts?.Cancel(); } catch { }
            SingleInstance.Dispose();
        }
        base.Dispose(disposing);
    }
}
