# 生成 SigxorConvert 应用图标：渲染多尺寸 PNG、ICO 与 256px 预览图。
# 用法: powershell -ExecutionPolicy Bypass -File scripts/generate-icon.ps1
Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName WindowsBase

$root = Split-Path -Parent $PSScriptRoot
$designDir = Join-Path $root 'design\sigxor-convert-icon'
$pngDir = Join-Path $designDir 'png'
$resDir = Join-Path $root 'SigxorConvert\Resources'
$webDir = Join-Path $root 'SigxorConvert\webassets'
New-Item -ItemType Directory -Force -Path $pngDir, $resDir, $webDir | Out-Null

function New-Brush([string]$hex) {
    $b = New-Object System.Windows.Media.SolidColorBrush(
        [System.Windows.Media.ColorConverter]::ConvertFromString($hex))
    $b.Freeze()
    return $b
}

$bgBrush = New-Brush '#16A34A'
$white = New-Brush '#FFFFFF'
$soft = New-Brush '#BBF7D0'

function New-IconPng([int]$size) {
    $visual = New-Object System.Windows.Media.DrawingVisual
    $dc = $visual.RenderOpen()
    $scale = $size / 1024.0
    $dc.PushTransform((New-Object System.Windows.Media.ScaleTransform($scale, $scale)))

    # 圆角方底
    $bg = New-Object System.Windows.Rect(0, 0, 1024, 1024)
    $dc.DrawRoundedRectangle($bgBrush, $null, $bg, 220, 220)

    # 顶部转换箭头（左 -> 右）
    $pen = New-Object System.Windows.Media.Pen($white, 96)
    $pen.StartLineCap = [System.Windows.Media.PenLineCap]::Round
    $pen.EndLineCap = [System.Windows.Media.PenLineCap]::Round
    $pen.LineJoin = [System.Windows.Media.PenLineJoin]::Round
    $dc.DrawLine($pen, (New-Object System.Windows.Point(256, 388)), (New-Object System.Windows.Point(768, 388)))
    $dc.DrawLine($pen, (New-Object System.Windows.Point(688, 308)), (New-Object System.Windows.Point(768, 388)))
    $dc.DrawLine($pen, (New-Object System.Windows.Point(768, 388)), (New-Object System.Windows.Point(688, 468)))

    # 底部转换箭头（右 -> 左）
    $dc.DrawLine($pen, (New-Object System.Windows.Point(768, 636)), (New-Object System.Windows.Point(256, 636)))
    $dc.DrawLine($pen, (New-Object System.Windows.Point(336, 556)), (New-Object System.Windows.Point(256, 636)))
    $dc.DrawLine($pen, (New-Object System.Windows.Point(256, 636)), (New-Object System.Windows.Point(336, 716)))

    # 中间浅色分隔短线
    $softPen = New-Object System.Windows.Media.Pen($soft, 28)
    $softPen.StartLineCap = [System.Windows.Media.PenLineCap]::Round
    $softPen.EndLineCap = [System.Windows.Media.PenLineCap]::Round
    $dc.DrawLine($softPen, (New-Object System.Windows.Point(420, 512)), (New-Object System.Windows.Point(604, 512)))

    $dc.Pop()
    $dc.Close()

    $bmp = New-Object System.Windows.Media.Imaging.RenderTargetBitmap(
        $size, $size, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($visual)

    $encoder = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $ms = New-Object System.IO.MemoryStream
    $encoder.Save($ms)
    $bytes = $ms.ToArray()
    $ms.Dispose()
    return $bytes
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$frames = @()
foreach ($size in $sizes) {
    $bytes = New-IconPng $size
    [System.IO.File]::WriteAllBytes((Join-Path $pngDir "sigxor-convert-$size.png"), $bytes)
    $frames += ,@($size, $bytes)
}

# ICO container with PNG frames
$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($ms)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$frames.Count)
$offset = 6 + 16 * $frames.Count
foreach ($frame in $frames) {
    $size = [int]$frame[0]
    $bytes = [byte[]]$frame[1]
    $bw.Write([Byte]$(if ($size -ge 256) { 0 } else { $size }))
    $bw.Write([Byte]$(if ($size -ge 256) { 0 } else { $size }))
    $bw.Write([Byte]0)
    $bw.Write([Byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$bytes.Length)
    $bw.Write([UInt32]$offset)
    $offset += $bytes.Length
}
foreach ($frame in $frames) {
    $bw.Write([byte[]]$frame[1])
}
$bw.Flush()
$icoBytes = $ms.ToArray()
[System.IO.File]::WriteAllBytes((Join-Path $resDir 'icon.ico'), $icoBytes)
[System.IO.File]::WriteAllBytes((Join-Path $webDir 'icon.ico'), $icoBytes)
[System.IO.File]::WriteAllBytes((Join-Path $designDir 'sigxor-convert-icon.ico'), $icoBytes)
$icon256 = ($frames | Where-Object { [int]$_[0] -eq 256 } | Select-Object -First 1)[1]
[System.IO.File]::WriteAllBytes((Join-Path $designDir 'preview.png'), [byte[]]$icon256)
$bw.Dispose(); $ms.Dispose()
Write-Host "[ok] icon generated"
