param([string]$OutputFolder='dist')
$ErrorActionPreference = 'Stop'
$projectRoot = $PSScriptRoot
$buildDirectory = Join-Path $projectRoot 'build'
$outputDirectory = Join-Path $projectRoot $OutputFolder
New-Item -ItemType Directory -Path $buildDirectory,$outputDirectory -Force | Out-Null
$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sourceFiles = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'src') -Filter '*.cs' | ForEach-Object FullName)
$testFiles = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'tests') -Filter '*.cs' | ForEach-Object FullName)
$references = @('/reference:System.dll','/reference:System.Core.dll','/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll','/reference:System.ServiceProcess.dll','/reference:System.Management.dll','/reference:System.Web.Extensions.dll','/reference:System.IO.Compression.dll','/reference:Microsoft.CSharp.dll')
Add-Type -AssemblyName System.Drawing
$iconFile = Join-Path $buildDirectory 'app.ico'
function New-IconFrame([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)
    try {
        $s = [float]$size / 64.0
        $pad = [Math]::Max(1.0, [Math]::Round(3.0 * $s))
        $box = [float]($size - ($pad * 2.0) - 1.0)
        $r = [Math]::Max(3.0, 14.0 * $s)
        $d = $r * 2.0
        $path = New-Object System.Drawing.Drawing2D.GraphicsPath
        $path.AddArc($pad, $pad, $d, $d, 180, 90)
        $path.AddArc($pad + $box - $d, $pad, $d, $d, 270, 90)
        $path.AddArc($pad + $box - $d, $pad + $box - $d, $d, $d, 0, 90)
        $path.AddArc($pad, $pad + $box - $d, $d, $d, 90, 90)
        $path.CloseFigure()

        $bgRect = New-Object System.Drawing.RectangleF $pad, $pad, $box, $box
        $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $bgRect, ([System.Drawing.Color]::FromArgb(44,44,48)), ([System.Drawing.Color]::FromArgb(22,22,25)), ([System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
        $borderPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(72,72,78)), ([Math]::Max(1.0, 1.2 * $s))
        $g.FillPath($bgBrush, $path)
        $g.DrawPath($borderPen, $path)
        $bgBrush.Dispose(); $borderPen.Dispose(); $path.Dispose()

        $trackW = [Math]::Round(38.0 * $s)
        $trackH = [Math]::Max(4.0, [Math]::Round(13.0 * $s))
        $trackX = [Math]::Round(($size - $trackW) / 2.0)
        $topY = [Math]::Round(15.5 * $s)
        $botY = [Math]::Round($size - $topY - $trackH)

        $topTrack = New-Object System.Drawing.Drawing2D.GraphicsPath
        $topTrack.AddArc($trackX, $topY, $trackH, $trackH, 90, 180)
        $topTrack.AddArc($trackX + $trackW - $trackH, $topY, $trackH, $trackH, 270, 180)
        $topTrack.CloseFigure()
        $topFill = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(110,110,118))
        $topPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(160,160,168)), ([Math]::Max(1.0, 1.1 * $s))
        $g.FillPath($topFill, $topTrack)
        $g.DrawPath($topPen, $topTrack)
        $topFill.Dispose(); $topPen.Dispose(); $topTrack.Dispose()

        $knobPad = [Math]::Max(1.0, [Math]::Round(1.8 * $s))
        $knobD = [Math]::Max(2.0, $trackH - ($knobPad * 2.0))
        $topKnobBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255,255,255))
        $g.FillEllipse($topKnobBrush, ($trackX + $trackW - $trackH + $knobPad), ($topY + $knobPad), $knobD, $knobD)
        $topKnobBrush.Dispose()

        $botTrack = New-Object System.Drawing.Drawing2D.GraphicsPath
        $botTrack.AddArc($trackX, $botY, $trackH, $trackH, 90, 180)
        $botTrack.AddArc($trackX + $trackW - $trackH, $botY, $trackH, $trackH, 270, 180)
        $botTrack.CloseFigure()
        $botFill = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(20,20,23))
        $botPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(136,136,144)), ([Math]::Max(1.0, 1.3 * $s))
        $g.FillPath($botFill, $botTrack)
        $g.DrawPath($botPen, $botTrack)
        $botFill.Dispose(); $botPen.Dispose(); $botTrack.Dispose()

        $botKnobBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(238,238,242))
        $g.FillEllipse($botKnobBrush, ($trackX + $knobPad), ($botY + $knobPad), $knobD, $knobD)
        $botKnobBrush.Dispose()

        $ms = New-Object System.IO.MemoryStream
        $bw = New-Object System.IO.BinaryWriter $ms
        $bw.Write([uint32]40)
        $bw.Write([int32]$size)
        $bw.Write([int32]($size * 2))
        $bw.Write([uint16]1)
        $bw.Write([uint16]32)
        $bw.Write([uint32]0)
        $andStride = [int]([Math]::Ceiling($size / 32.0) * 4)
        $bw.Write([uint32](($size * $size * 4) + ($andStride * $size)))
        $bw.Write([int32]0); $bw.Write([int32]0); $bw.Write([uint32]0); $bw.Write([uint32]0)

        for ($y = $size - 1; $y -ge 0; $y--) {
            for ($x = 0; $x -lt $size; $x++) {
                $c = $bmp.GetPixel($x, $y)
                $bw.Write([byte]$c.B)
                $bw.Write([byte]$c.G)
                $bw.Write([byte]$c.R)
                $bw.Write([byte]$c.A)
            }
        }
        for ($y = $size - 1; $y -ge 0; $y--) {
            for ($b = 0; $b -lt $andStride; $b++) {
                [byte]$mask = 0
                for ($bit = 0; $bit -lt 8; $bit++) {
                    $px = ($b * 8) + $bit
                    if ($px -lt $size) {
                        if ($bmp.GetPixel($px, $y).A -lt 16) { $mask = $mask -bor (1 -shl (7 - $bit)) }
                    }
                }
                $bw.Write([byte]$mask)
            }
        }
        $bw.Flush()
        return ,$ms.ToArray()
    } finally {
        $g.Dispose()
        $bmp.Dispose()
    }
}
$sizes = @(16, 24, 32, 48, 64)
$frames = @($sizes | ForEach-Object { ,(New-IconFrame $_) })
$stream = [System.IO.File]::Create($iconFile)
$writer = New-Object System.IO.BinaryWriter $stream
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Count)
    $offset = 6 + (16 * $sizes.Count)
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $sz = $sizes[$i]
        $bytes = $frames[$i]
        $writer.Write([byte]$sz)
        $writer.Write([byte]$sz)
        $writer.Write([byte]0)
        $writer.Write([byte]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$bytes.Length)
        $writer.Write([uint32]$offset)
        $offset += $bytes.Length
    }
    foreach ($bytes in $frames) { $writer.Write($bytes) }
} finally {
    $writer.Dispose()
    $stream.Dispose()
}
$common = @('/nologo','/utf8output','/langversion:5','/platform:x64','/optimize+',('/win32icon:'+$iconFile)) + $references
& $compiler @common '/target:winexe' ('/win32manifest:'+(Join-Path $projectRoot 'app.manifest')) ('/out:'+(Join-Path $outputDirectory '远控驱动开关.exe')) @sourceFiles
if($LASTEXITCODE -ne 0){throw '主程序编译失败'}
& $compiler @common '/target:exe' '/define:TESTS' ('/out:'+(Join-Path $buildDirectory 'RemoteDriverSwitch.Tests.exe')) @sourceFiles @testFiles
if($LASTEXITCODE -ne 0){throw '测试程序编译失败'}
& $compiler @common '/target:winexe' '/define:PREVIEW' ('/win32manifest:'+(Join-Path $projectRoot 'preview.manifest')) ('/out:'+(Join-Path $buildDirectory 'RemoteDriverSwitch.Preview.exe')) @sourceFiles
if($LASTEXITCODE -ne 0){throw '预览程序编译失败'}
Get-Item -LiteralPath (Join-Path $outputDirectory '远控驱动开关.exe') | Select-Object FullName,Length
