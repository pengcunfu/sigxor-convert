# SigxorConvert

Windows 上的图像格式批量转换工具。纯 .NET（`net10.0-windows`）+ WebView2 实现：界面全部是 WebView2 内的离线 HTML / CSS / JS 单页应用，C# 负责图片转换后端、更新与最小 WinForms 窗口宿主。面向用户的显示名为「燧岚转换」。

## 特性

- **批量转换**：一次选择多张图片，统一转换为 PNG / JPG / WebP / BMP / GIF / TIFF / ICO，逐个文件显示成功 / 失败与原因。
- **转换选项**：质量滑块（1–100，JPG / WebP / TIFF / PNG 生效）、最大宽度 / 高度限制（等比缩放，0 不限制）、输出目录（留空则与源文件同目录）、覆盖已存在输出开关；JPG / BMP 等非透明格式自动铺白底。
- **进度与取消**：转换过程实时显示进度条与当前文件，可随时取消；结果表支持一键定位输出文件。
- **设置持久化**：默认目标格式、默认质量、覆盖策略、深色主题、启动时检查更新保存在 `文档\FNSoftware\SigxorConvert\settings.json`。
- **便捷入口**：支持命令行传入图片路径或在程序已运行时再次打开图片（单实例转发到主窗口）。
- **自动更新**：启动后可选静默检查 GitHub Release 的 `latest.json`，有新版本时确认并下载（SHA256 校验）；内嵌更新器原地替换 exe 并重启，30 秒看门狗自动回滚，也支持手动回滚。

## 目录

| 目录 | 说明 |
|------|------|
| `SigxorConvert/` | .NET 宿主：`Core/` 纯逻辑（格式目录与转换计划）、`Services/`（Magick.NET 转换、设置、更新器）、`Shell/` WinForms 宿主窗口与 WebView2 桥接、`Infrastructure/`、`Diagnostics/`、`webassets/` 离线 SPA |
| `SigxorConvert.Tests/` | xunit 单元测试（格式归一化、转换计划校验、更新清单解析） |
| `scripts/` | 版本校验、递增、发布、NSIS 安装包、停止进程与图标生成脚本 |
| `installer/` | NSIS 安装脚本（按用户安装，兼容内置自更新器） |
| `design/` | 应用图标源文件 |

数据目录：`文档\FNSoftware\SigxorConvert\`（`settings.json`、`WebView2\`、`WebAssets\`、`Logs\`、`crash.log`）。首次启动没有设置时，会只读导入改名前的 `文档\FNSoftware\SigConvert\settings.json`，旧目录不修改、不删除。

## 安装

从 [Releases](https://github.com/pengcunfu/sigxor-convert/releases) 下载：

- **NSIS 安装包** `SigxorConvert-Setup-<版本>-win-x64.exe`：双击安装，每用户安装无需管理员权限，开始菜单目录为 `SigxorConvert`，内含「燧岚转换」一个启动快捷方式（不创建英文搜索别名与卸载快捷方式，卸载走 Windows「设置 > 应用」）；桌面快捷方式为可选组件且默认不勾选。卸载不会删除 `文档\FNSoftware\SigxorConvert\` 中的用户数据。
- **单文件版** `SigxorConvert-<版本>-win-x64.exe`：框架依赖单文件，下载后直接运行即可。

## 常用命令

```bash
make run          # Debug 编译并启动
make build        # Release 编译整个解决方案
make test         # 单元测试
make verify       # 校验 VERSION / csproj / CHANGELOG 一致
make publish      # 单文件发布 -> publish/win-x64/
make installer    # NSIS 安装包 -> publish/installer/（需 NSIS 3.x）
make bump-version # 递增补丁版本并同步 VERSION / csproj / CHANGELOG
make release      # 校验版本后打 v<版本> 标签并推送，触发 GitHub Actions 发布
make clean        # 清理构建产物
```

## 自检

```powershell
SigxorConvert.exe --convert-check %TEMP%\convert-check.txt
```

一次跑完窗口与 SPA 加载、图片转换与尺寸限制、深浅主题切换三组探针。

## 系统要求

- Windows 10 / 11 x64
- .NET 10 Desktop Runtime（框架依赖发布）
- Microsoft Edge WebView2 Runtime（界面依赖它）

## 许可

Apache-2.0，见 [LICENSE](LICENSE) 与 [NOTICE](NOTICE)。
