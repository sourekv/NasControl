# Generates src/NasControl/Assets/app.ico (multi-size, PNG-compressed entries).
# Run with PowerShell 7 on Windows:  pwsh tools/make-icon.ps1
Add-Type -AssemblyName System.Drawing

$out = Join-Path $PSScriptRoot '..\src\NasControl\Assets\app.ico'
$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256

function New-RoundedRect([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function New-IconPng([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)

    # NAS body: dark rounded box
    $m = [Math]::Max(1, $s * 0.06)
    $body = New-RoundedRect $m $m ($s - 2 * $m) ($s - 2 * $m) ($s * 0.16)
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.PointF 0, 0), (New-Object System.Drawing.PointF 0, $s), ([System.Drawing.Color]::FromArgb(58, 64, 74)), ([System.Drawing.Color]::FromArgb(28, 31, 36))
    $g.FillPath($grad, $body)

    # Two drive bays
    $bayX = $s * 0.20; $bayW = $s * 0.60; $bayH = $s * 0.17
    $bayBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(215, 220, 228))
    foreach ($y in ($s * 0.20), ($s * 0.43)) {
        $bay = New-RoundedRect $bayX $y $bayW $bayH ([Math]::Max(1, $s * 0.04))
        $g.FillPath($bayBrush, $bay)
    }

    # Power LED (green) bottom right, power symbol hint bottom left
    $led = $s * 0.13
    $ledBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(60, 200, 90))
    $g.FillEllipse($ledBrush, $s * 0.67, $s * 0.70, $led, $led)
    $blue = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(70, 150, 240))
    $g.FillEllipse($blue, $s * 0.20, $s * 0.70, $led, $led)

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return , $ms.ToArray()
}

$images = foreach ($s in $sizes) { , (New-IconPng $s) }

$fs = [System.IO.File]::Create((Resolve-Path -LiteralPath (Split-Path $out)).Path + '\app.ico')
$w = New-Object System.IO.BinaryWriter $fs
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $len = $images[$i].Length
    $dim = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$len); $w.Write([uint32]$offset)
    $offset += $len
}
foreach ($img in $images) { $w.Write($img) }
$w.Close()
Write-Host "Wrote $out"
