# Changelog

本文件记录各版本变更。发布新版本时请在此补充条目，并打 Git 标签（如 `v0.1.0`）触发 Release 工作流。

格式基于 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)。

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
