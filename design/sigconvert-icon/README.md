# SigConvert 应用图标

SigConvert 的品牌应用图标：绿色圆角方底 + 白色双向转换箭头，中间一条浅绿分隔线，表示「批量格式转换」。

`SigConvert/Resources/icon.ico` 与 `SigConvert/webassets/icon.ico` 由本目录的 `sigconvert-icon.svg` 渲染生成。

## 文件

| 文件 | 说明 |
|------|------|
| `sigconvert-icon.svg` | 矢量源文件（1024×1024 画布） |
| `sigconvert-icon.ico` | 多尺寸图标（16 / 24 / 32 / 48 / 64 / 128 / 256），与宿主资源一致 |
| `png/sigconvert-{16,24,32,48,64,128,256}.png` | 各尺寸透明背景 PNG |
| `preview.png` | 256px 预览图 |

## 使用位置

- 任务栏 / exe 图标：`SigConvert.csproj` 的 `ApplicationIcon`
- 窗口图标：`Shell/AppIcon.cs` 读取嵌入的 `icon.ico`
- 顶栏与「关于」页品牌图：`webassets/index.html`
- 重新生成：运行 `scripts/generate-icon.ps1`
