# AGENTS.md

给在本仓库工作的 AI 编码助手（Claude Code / Cursor / Codex 等）的说明，人类贡献者同样适用。
与 `Makefile`、`scripts/verify-version.ps1` 冲突时以脚本实际校验为准。

## 项目

**SigxorConvert**（显示名「燧岚转换」）：从燧岚工具箱（DevEnv）独立出来的 Windows 图像格式批量转换工具，纯 .NET（`net10.0-windows`）+ WebView2 实现：界面全部是嵌入 exe 的 HTML / CSS / JS SPA（`webassets/`），C# 只做 Magick.NET 转换后端与最小 WinForms 宿主窗口，不使用 WPF / XAML。解决方案是 `SigxorConvert.slnx`。

- `SigxorConvert/`：.NET 宿主
  - `Core/`：纯逻辑（格式目录 `ImageFormatCatalog`、转换计划与路径校验 `ConversionPlanner`、结果模型）
  - `Services/`：`ImageConversionService`（Magick.NET 转换）、`SettingsService`、`UpdateService`、`Updater`
  - `Shell/`：WinForms 最小宿主（`WebShellWindow`、`MainWindowForm`、`WebEnvironment`、JSON 消息桥接）
  - `Infrastructure/`：数据目录、崩溃日志、单实例与文件转发
  - `Diagnostics/`：`--convert-check` 自检探针
  - `webassets/`：嵌入 exe 的离线网页资产（`index.html`、`app.css`、`app.js`、`icon.ico`）
- `SigxorConvert.Tests/`：xunit 单元测试，引用宿主工程，只测纯函数 / 序列化 / 路径校验
- `scripts/`：发布、版本、安装包与图标生成脚本
- `installer/`：NSIS 安装脚本（须 UTF-8 with BOM）
- `design/`：应用图标设计源文件

## 常用命令

```bash
make run           # Debug 编译并启动
make build         # Release 全量构建
make test          # 单元测试
make verify        # 校验 VERSION / csproj / CHANGELOG 一致
make publish       # 单文件发布 -> publish/win-x64/
make installer     # NSIS 安装包 -> publish/installer/（先 publish，需 makensis）
make bump-version  # 递增补丁版本并同步 VERSION / csproj / CHANGELOG
make release       # verify 后打 v<版本> 标签并推送
make clean         # 清理构建产物
```

## 硬性约定

1. **提交信息用中文**：`类型: 标题` 加详细正文，类型用 `功能:` `修复:` `重构:` `性能:` `文档:` `样式:` `测试:` `杂项:`；**绝不添加 AI 署名**（`Co-Authored-By:`、`Generated with ...`、`Signed-off-by:`）。
2. **`Makefile` 保持纯 ASCII**：`LC_ALL=C grep -c '[^ -~\t]' Makefile` 必须为 `0`，中文写进脚本或文档。
3. **版本号三处同改**：`VERSION`、`SigxorConvert/SigxorConvert.csproj`（`Version` / `AssemblyVersion` / `FileVersion` / `InformationalVersion`）、`CHANGELOG.md`；改完跑 `make verify`。
4. **数据目录**：用户数据在 `文档\FNSoftware\SigxorConvert\`（`settings.json`、`WebView2\`、`WebAssets\`、`Logs\`、`crash.log`）；不要写到 `%LOCALAPPDATA%`。首次启动新目录没有设置时只读导入改名前的 `文档\FNSoftware\SigConvert\settings.json`，旧数据不修改、不删除，导入幂等且失败不阻塞启动。
5. **品牌**：产品 / 程序集 / 进程 / 产物名为 `SigxorConvert`；命名空间根 `SigxorConvert`。面向用户的显示名（窗口标题、安装程序、卸载项与开始菜单）为「燧岚转换」；开始菜单目录统一为无空格的 `SigxorConvert`，目录内只放「燧岚转换.lnk」一个启动快捷方式（不创建英文搜索别名与卸载快捷方式），桌面快捷方式默认不创建（可选组件默认不勾选）；安装与卸载清理旧显示名、旧英文别名「Sigxor Convert」与旧标识 `SigConvert` 的开始菜单目录、快捷方式、卸载快捷方式、桌面快捷方式、旧安装目录、自启值与卸载注册表键（BRAND-05、BRAND-08）。
6. **界面结构**：全部界面由 WebView2 承载的 SPA 绘制（`webassets/index.html`）；主窗口 `MainWindowForm`（标准 WinForms 边框）只做宿主。工程只开启 `UseWindowsForms`（`UseWPF=false`），WinForms 的隐式 using 已移除，需要时显式写 `using System.Windows.Forms;`。
7. **WebView2 与 SPA 细则**：颜色只使用 `webassets/app.css` 的 CSS 变量（`:root` 浅色、`[data-theme="dark"]` 深色）；主题由 C# 在初始化状态与 `theme.changed` 事件里下发 `dark`，JS 设置 `data-theme`。宿主与网页用 `chrome.webview` 消息协议通信：JS→C# 为 `{id, method, params}` / `{id, ok, result|error}`，C#→JS 为 `{cid, method, params}` / `{cid, ok, result}` 或事件 `{event, data}`。C# 处理器异常写入 `crash.log`；JS 侧异常只在 DevTools 控制台，排查看自检探针。
8. **WebAssets 与 WebView2 资源**：`webassets` 是嵌入 exe 的 `EmbeddedResource`（`LogicalName="webassets/..."`），运行时由 `WebAssets` 按内容指纹解压到数据目录 `WebAssets\{指纹}`；WebView2 用户数据目录为数据目录 `WebView2\`；`app.local` 映射到 WebAssets 目录。不要改成复制到输出目录——WebView2 虚拟主机映射只接受真实目录。
9. **自检探针**：`SigxorConvert.exe --convert-check [报告路径]` 跑三组检查（窗口与 SPA 加载、图片转换含最大尺寸限制、主题切换）；改动视图、资源或桥接协议后必须跑一遍。
10. **服务层逻辑改动配测试**：格式化断言锁 `InvariantCulture`；一个被测类型一个文件。
11. **自动更新**：`Services/UpdateService.cs` 读取 `https://github.com/pengcunfu/sigxor-convert/releases/latest/download/latest.json`（静态地址，`SIGXORCONVERT_UPDATE_MANIFEST` 可覆盖用于联调）；`Services/Updater.cs` 以 `--updater apply|rollback` 第二进程运行，备份为 `exe.bak`，新版本启动后写 `.update_ok`，30 秒看门狗未就绪自动回滚。`.github/workflows/release.yml` 在 `v*` 标签时校验版本、跑测试并发布单文件 exe、安装包与 `latest.json`。
12. **安装包**：`installer/SigxorConvert.nsi` 含中文，必须保存为 UTF-8 with BOM；每用户安装到 `%LOCALAPPDATA%\Programs\SigxorConvert`，开始菜单目录为 `SigxorConvert`（只含「燧岚转换.lnk」一个启动快捷方式，不创建英文搜索别名与卸载快捷方式），桌面快捷方式为可选组件且默认不勾选；安装与卸载清理旧显示名、旧英文别名「Sigxor Convert」与旧标识 `SigConvert` 的开始菜单目录、快捷方式、卸载快捷方式、桌面快捷方式、旧安装目录、自启值与卸载注册表键，卸载保留数据目录。
