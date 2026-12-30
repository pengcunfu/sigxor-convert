using System.Drawing;
using System.Text.Json;
using System.Windows.Forms;
using SigxorConvert.Services;

namespace SigxorConvert.Shell;

/// <summary>主窗口：标准 WinForms 边框窗口，内部全部界面由 WebView2 SPA 绘制。</summary>
public sealed class MainWindowForm : WebShellWindow
{
    private readonly ConvertApp _app;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool AllowClose { get; set; }

    public MainWindowForm(ConvertApp app)
        : base("燧岚转换")
    {
        _app = app;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        ClientSize = new Size(920, 680);
        MinimumSize = new Size(780, 560);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = true;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!AllowClose && !_app.Exiting)
        {
            e.Cancel = true;
            ConvertApp.RequestExit();
        }
        base.OnFormClosing(e);
    }

    protected override async Task<object?> HandleMethodAsync(string method, JsonElement p)
    {
        switch (method)
        {
            case "ui.ready":
                return _app.BuildMainInit();

            case "dialog.pickFiles":
                return new { paths = _app.PickFiles() };

            case "dialog.pickFolder":
                return new { path = _app.PickFolder() };

            case "convert.start":
                return await _app.ConvertFromUiAsync(p);

            case "convert.cancel":
                _app.CancelConversion();
                return new { ok = true };

            case "settings.save":
                return _app.SaveSettingsFromUi(p);

            case "app.revealPath":
                _app.RevealPath(Json.GetString(p, "path") ?? "");
                return null;

            case "app.openFolder":
                _app.OpenFolder(Json.GetString(p, "which") ?? "");
                return null;

            case "app.exit":
                _app.ExitApp();
                return null;

            case "update.check":
                return await _app.CheckForUpdatesFromUiAsync();

            case "update.apply":
                return await _app.ApplyUpdateFromUiAsync();

            case "update.rollback":
                return _app.RollbackFromUi();

            default:
                return await base.HandleMethodAsync(method, p);
        }
    }

    public void SendUpdateStatus(object status) => SendEvent("update.status", status);

    private object? _pendingUpdateStatus;

    public void ShowPendingUpdate(UpdateInfo info)
    {
        object payload = new
        {
            state = "available",
            version = info.Version,
            message = $"发现新版本 v{info.Version}（当前 v{VersionInfo.Version}），在「关于」页点击「检查更新」即可升级。",
        };
        if (IsUiReady)
        {
            SendEvent("update.status", payload);
            return;
        }

        _pendingUpdateStatus = payload;
        void OnReady()
        {
            UiReady -= OnReady;
            if (_pendingUpdateStatus is not null)
            {
                SendEvent("update.status", _pendingUpdateStatus);
                _pendingUpdateStatus = null;
            }
        }
        UiReady += OnReady;
    }
}
