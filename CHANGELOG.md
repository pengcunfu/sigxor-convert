# Changelog

本文件记录各版本变更。发布新版本时请在此补充条目，并打 Git 标签（如 `v0.1.0`）触发 Release 工作流。

格式基于 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)。

## [未发布]

### Changed
- 产品英文标识按 `BRAND-01`、`BRAND-07` 由 `SigConvert` 改为 `SigxorConvert`（工程、解决方案、命名空间、程序集、exe、安装目录、开始菜单目录、注册表卸载项与自启值、单实例名、仓库地址同步）；环境变量前缀改为 `SIGXORCONVERT_*`（`SIGXORCONVERT_UPDATE_MANIFEST`）；中文显示名保持「燧岚格式转换」
- 数据目录改为 `文档\FNSoftware\SigxorConvert\`；首次启动新目录没有设置时只读导入改名前的 `文档\FNSoftware\SigConvert\settings.json`（旧目录不修改、不删除，导入幂等，失败不阻塞启动）
- 开始菜单目录统一为无空格的 `SigxorConvert`，目录内只创建「燧岚格式转换」与「Sigxor Convert」两个启动快捷方式，中英文搜索都能命中；不创建卸载快捷方式，卸载改走 Windows「设置 > 应用」
- 桌面快捷方式改为可选组件且默认不勾选；安装与卸载按 `BRAND-08` 清理旧显示名「燧岚格式转换」开始菜单目录与快捷方式、旧标识 `SigConvert` 的开始菜单目录、快捷方式、桌面快捷方式、旧安装目录、自启值与卸载注册表键
- 中文显示名按 `BRAND-03` 由「燧岚格式转换」改为「燧岚转换」（窗口标题、对话框、WebView2 页面、安装程序、卸载项、快捷方式、NOTICE 与文档同步）；开始菜单目录 `SigxorConvert` 内按 `BRAND-05` 只创建「燧岚转换.lnk」一个启动快捷方式，移除英文别名 `Sigxor Convert.lnk`；安装与卸载按 `BRAND-08` 清理旧显示名「燧岚格式转换」与旧英文别名 `Sigxor Convert` 的开始菜单目录、快捷方式、卸载快捷方式与桌面快捷方式

## [0.1.0] - 2026-12-29

### Added
- 从燧岚工具箱（DevEnv）独立出图像格式转换功能，新建纯 .NET（`net10.0-windows`）+ WebView2 项目 SigConvert（显示名「燧岚格式转换」）
- 批量图片转换：支持 PNG / JPG / WebP / BMP / GIF / TIFF / ICO 互转，可调质量（1–100）、限制最大宽度 / 高度（等比缩放）与指定输出目录；非透明格式自动铺白底，逐个文件报告成功 / 失败原因，支持中途取消
- 全部界面由 WebView2 承载的离线 SPA（`webassets/`）绘制：转换 / 设置 / 关于三页，深浅主题切换；C# 只做 Magick.NET 转换后端与最小 WinForms 宿主窗口
- 默认选项设置（默认格式、质量、覆盖已存在输出、深色主题、启动时检查更新）持久化到 `文档\FNSoftware\SigConvert\settings.json`
- 支持文件选择 / 文件夹选择、结果定位、命令行或二次启动转发图片路径到主窗口
- 内置检查更新与自动更新：读取 GitHub Releases 的 `latest.json`，下载校验 SHA256 后由内嵌 `--updater` 更新器替换 exe 并重启，30 秒看门狗自动回滚，也支持手动回滚
- 自检探针 `--convert-check`：窗口与 SPA 加载、图片转换（含最大宽度限制）、主题切换三组检查
- 版本管理三处同步（VERSION / csproj / CHANGELOG）、bump-version / verify-version 脚本、GitHub Actions 发布流水线与 NSIS 安装脚本
