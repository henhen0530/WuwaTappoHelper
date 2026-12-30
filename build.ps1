param(
    [switch]$Clean
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$srcDir = Join-Path $root 'src'
$outExe = Join-Path $root 'WuwaTappoHelper.exe'
$iconPath = Join-Path $root 'app.ico'
$manifest = Join-Path $root 'app.manifest'

Write-Host "== Build WuwaTappoHelper =="
Write-Host "root: $root"

if ($Clean -and (Test-Path $outExe)) { Remove-Item $outExe -Force }

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw "csc.exe not found" }

function New-RoundedPath([System.Drawing.RectangleF]$rect, [float]$radius) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    if ($radius -le 0) { $path.AddRectangle($rect); return $path }
    $d = [float]($radius * 2)
    if ($d -gt $rect.Width) { $d = $rect.Width }
    if ($d -gt $rect.Height) { $d = $rect.Height }
    if ($d -le 0) { $path.AddRectangle($rect); return $path }
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Draw-ChestBadge([System.Drawing.Graphics]$g, [int]$s) {
    $u = $s / 44.0
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    $margin = [float]([Math]::Max(0.4, 1.0 * $u))
    $rect = New-Object System.Drawing.RectangleF $margin, $margin, ([float]($s - 2 * $margin)), ([float]($s - 2 * $margin))
    $radius = [float](12 * $u)
    $bgPath = New-RoundedPath $rect $radius
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::FromArgb(255, 255, 212, 230)), ([System.Drawing.Color]::FromArgb(255, 255, 246, 214)), ([System.Drawing.Drawing2D.LinearGradientMode]::ForwardDiagonal)
    $g.FillPath($bgBrush, $bgPath)

    $edgePen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(150, 255, 255, 255)), ([float]([Math]::Max(0.6, $u)))
    $g.DrawPath($edgePen, $bgPath)

    # chest body
    $body = New-Object System.Drawing.RectangleF ([float](9 * $u)), ([float](17 * $u)), ([float](26 * $u)), ([float](16 * $u))
    $bodyPath = New-RoundedPath $body ([float](3 * $u))
    $goldTop = [System.Drawing.Color]::FromArgb(255, 255, 217, 144)
    $goldBottom = [System.Drawing.Color]::FromArgb(255, 232, 166, 66)
    $bodyBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $body, $goldTop, $goldBottom, ([System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
    $g.FillPath($bodyBrush, $bodyPath)
    $chestPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 168, 112, 38)), ([float]([Math]::Max(0.5, 0.9 * $u)))
    $g.DrawPath($chestPen, $bodyPath)

    # chest lid
    $lid = New-Object System.Drawing.RectangleF ([float](9 * $u)), ([float](12 * $u)), ([float](26 * $u)), ([float](7 * $u))
    $lidPath = New-RoundedPath $lid ([float](3 * $u))
    $lidBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $lid, ([System.Drawing.Color]::FromArgb(255, 255, 228, 172)), ([System.Drawing.Color]::FromArgb(255, 226, 160, 66)), ([System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
    $g.FillPath($lidBrush, $lidPath)
    $g.DrawPath($chestPen, $lidPath)

    # lock
    $lockRect = New-Object System.Drawing.RectangleF ([float](19 * $u)), ([float](19 * $u)), ([float](6 * $u)), ([float](8 * $u))
    $lockBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 122, 78, 30))
    $g.FillRectangle($lockBrush, $lockRect)
    $holeSize = [float]([Math]::Max(1.0, 2.6 * $u))
    $holeBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 255, 226, 160))
    $g.FillEllipse($holeBrush, [float]($lockRect.X + 1.2 * $u), [float]($lockRect.Y + 1.6 * $u), $holeSize, $holeSize)

    # sparkles
    if ($s -ge 20) {
        $sparkPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(235, 255, 255, 255)), ([float]([Math]::Max(0.7, 1.1 * $u)))
        $sparkPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $sparkPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $cx = [float](34 * $u); $cy = [float](9 * $u); $sr = [float](3.6 * $u)
        $g.DrawLine($sparkPen, $cx - $sr, $cy, $cx + $sr, $cy)
        $g.DrawLine($sparkPen, $cx, $cy - $sr, $cx, $cy + $sr)
        $cx2 = [float](8 * $u); $cy2 = [float](7 * $u); $sr2 = [float](2.2 * $u)
        $g.DrawLine($sparkPen, $cx2 - $sr2, $cy2, $cx2 + $sr2, $cy2)
        $g.DrawLine($sparkPen, $cx2, $cy2 - $sr2, $cx2, $cy2 + $sr2)
    }
}

function Get-IconDib([System.Drawing.Bitmap]$bmp) {
    $w = $bmp.Width
    $h = $bmp.Height
    $rect = New-Object System.Drawing.Rectangle 0, 0, $w, $h
    $data = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $stride = $data.Stride
    $pixels = New-Object byte[] ($stride * $h)
    [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $pixels, 0, $pixels.Length)
    $bmp.UnlockBits($data)

    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter $ms
    $bw.Write([UInt32]40)          # biSize
    $bw.Write([Int32]$w)           # biWidth
    $bw.Write([Int32]($h * 2))     # biHeight (xor + and mask)
    $bw.Write([UInt16]1)           # planes
    $bw.Write([UInt16]32)          # bit count
    $bw.Write([UInt32]0)           # compression BI_RGB
    $bw.Write([UInt32]($w * $h * 4))
    $bw.Write([Int32]0); $bw.Write([Int32]0); $bw.Write([UInt32]0); $bw.Write([UInt32]0)

    for ($y = $h - 1; $y -ge 0; $y--) {
        $rowStart = $y * $stride
        for ($x = 0; $x -lt $w; $x++) {
            $i = $rowStart + $x * 4
            $bw.Write($pixels[$i])      # B
            $bw.Write($pixels[$i + 1])  # G
            $bw.Write($pixels[$i + 2])  # R
            $bw.Write($pixels[$i + 3])  # A
        }
    }

    $maskWidth = [int]([Math]::Ceiling($w / 8.0))
    $maskWidth = [int]([Math]::Ceiling($maskWidth / 4.0) * 4)
    $mask = New-Object byte[] ($maskWidth * $h)
    $bw.Write($mask)
    $bw.Flush()
    $result = $ms.ToArray()
    $bw.Close()
    $ms.Close()
    return $result
}

function New-AppIcon([string]$path) {
    Add-Type -AssemblyName System.Drawing
    $sizes = @(16, 24, 32, 48, 64, 128, 256)
    $images = New-Object System.Collections.ArrayList
    foreach ($s in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        Draw-ChestBadge $g $s
        $g.Dispose()
        [void]$images.Add((Get-IconDib $bmp))
        $bmp.Dispose()
    }

    $fs = [System.IO.File]::Create($path)
    $bw = New-Object System.IO.BinaryWriter $fs
    $bw.Write([UInt16]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $s = $sizes[$i]
        $data = [byte[]]$images[$i]
        $dim = if ($s -ge 256) { 0 } else { $s }
        $bw.Write([byte]$dim)
        $bw.Write([byte]$dim)
        $bw.Write([byte]0)
        $bw.Write([byte]0)
        $bw.Write([UInt16]1)
        $bw.Write([UInt16]32)
        $bw.Write([UInt32]$data.Length)
        $bw.Write([UInt32]$offset)
        $offset += $data.Length
    }
    foreach ($item in $images) { $bw.Write([byte[]]$item) }
    $bw.Flush()
    $bw.Close()
    $fs.Close()
    Write-Host "icon created: $path"
}
if (-not (Test-Path $iconPath)) { New-AppIcon $iconPath }

$sources = @(Get-ChildItem -Path $srcDir -Filter '*.cs' -File | ForEach-Object { $_.FullName })
if ($sources.Count -eq 0) { throw "no .cs files in src" }

$refs = @(
    'System.dll',
    'System.Core.dll',
    'System.Drawing.dll',
    'System.Windows.Forms.dll',
    'System.Web.Extensions.dll',
    'Microsoft.CSharp.dll'
)
$refArgs = @($refs | ForEach-Object { "/r:$_" })

$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    '/codepage:65001',
    "/win32icon:$iconPath",
    "/win32manifest:$manifest",
    "/out:$outExe"
) + $refArgs + $sources

$prevEncoding = [Console]::OutputEncoding
try {
    [Console]::OutputEncoding = [System.Text.Encoding]::GetEncoding(936)
    $output = & $csc $cscArgs 2>&1
    $code = $LASTEXITCODE
} finally {
    [Console]::OutputEncoding = $prevEncoding
}
if ($output) { $output | ForEach-Object { Write-Host $_ } }
if ($code -ne 0) { throw "compile failed, exit code $code" }

Write-Host ""
Write-Host "build OK: $outExe"
Write-Host ("size: {0:N0} bytes" -f (Get-Item $outExe).Length)
# 确保构建产物处于普通 Medium 完整性级别，避免在受限（低完整性）目录里运行时无法写 Tappo 目录
try { & icacls $PSScriptRoot /setintegritylevel "(OI)(CI)M" /T /C 2>$null | Out-Null } catch { }