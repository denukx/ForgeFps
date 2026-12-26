param([string]$OutFile = (Join-Path $PSScriptRoot '..\assets\app.ico'))
Add-Type -AssemblyName System.Drawing

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $s = $size / 256.0
    function P([float]$x, [float]$y) { return New-Object System.Drawing.PointF(($x * $s), ($y * $s)) }

    # Rounded tile
    $pad = 10 * $s
    $rect = New-Object System.Drawing.RectangleF($pad, $pad, ($size - 2 * $pad), ($size - 2 * $pad))
    $rad = 58 * $s
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $rad * 2
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $c1 = [System.Drawing.Color]::FromArgb(255, 216, 255, 74)
    $c2 = [System.Drawing.Color]::FromArgb(255, 71, 235, 176)
    $c3 = [System.Drawing.Color]::FromArgb(255, 64, 214, 255)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, $c1, $c2, 55.0)
    $blend = New-Object System.Drawing.Drawing2D.ColorBlend(3)
    $blend.Colors = @($c1, $c2, $c3)
    $blend.Positions = @(0.0, 0.55, 1.0)
    $brush.InterpolationColors = $blend
    $g.FillPath($brush, $path)

    # Soft top highlight
    $hl = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(46, 255, 255, 255))
    $hlRect = New-Object System.Drawing.RectangleF(($pad + 22 * $s), ($pad + 14 * $s), ($size - 2 * $pad - 44 * $s), 16 * $s)
    $g.FillEllipse($hl, $hlRect)

    # Lightning bolt
    $pts = @(
        (P 150 26), (P 60 142), (P 116 142), (P 96 232),
        (P 198 106), (P 140 106), (P 168 26)
    )
    $bolt = New-Object System.Drawing.Drawing2D.GraphicsPath
    $bolt.AddPolygon([System.Drawing.PointF[]]$pts)
    $shadow = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(45, 4, 24, 26))
    $g.TranslateTransform(3 * $s, 5 * $s)
    $g.FillPath($shadow, $bolt)
    $g.ResetTransform()
    $dark = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 9, 17, 24))
    $g.FillPath($dark, $bolt)

    # Small spark cut
    $spark = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 9, 17, 24))
    $g.FillEllipse($spark, (186 * $s), (36 * $s), (18 * $s), (18 * $s))
    $g.FillEllipse($spark, (44 * $s), (178 * $s), (11 * $s), (11 * $s))

    $g.Dispose()
    return $bmp
}

function Get-PngBytes([System.Drawing.Bitmap]$bmp) {
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    return $ms.ToArray()
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$entries = @()
foreach ($sz in $sizes) {
    $bmp = New-IconBitmap $sz
    $bytes = Get-PngBytes $bmp
    $entries += ,@($sz, $bytes)
    $bmp.Dispose()
}

$out = [System.IO.File]::Create($OutFile)
$bw = New-Object System.IO.BinaryWriter($out)
$bw.Write([uint16]0)            # reserved
$bw.Write([uint16]1)            # type: icon
$bw.Write([uint16]$entries.Count)
$offset = 6 + 16 * $entries.Count
foreach ($e in $entries) {
    $sz = [int]$e[0]; $data = [byte[]]$e[1]
    $dim = 0
    if ($sz -lt 256) { $dim = $sz }
    $bw.Write([byte]$dim)
    $bw.Write([byte]$dim)
    $bw.Write([byte]0)          # palette
    $bw.Write([byte]0)          # reserved
    $bw.Write([uint16]1)        # planes
    $bw.Write([uint16]32)       # bpp
    $bw.Write([uint32]$data.Length)
    $bw.Write([uint32]$offset)
    $offset += $data.Length
}
foreach ($e in $entries) { $bw.Write([byte[]]$e[1]) }
$bw.Flush(); $out.Dispose()
Write-Host "Icon written: $OutFile ($((Get-Item $OutFile).Length) bytes)"
