# Gera src\app.ico (por do sol neon + "PnT") com imagens PNG em 16, 24, 32, 48, 64 e 256 px
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot 'src\app.ico'
$sizes = 16, 24, 32, 48, 64, 256
$pngs = @()
foreach ($s in $sizes) {
    $bmp = New-Object Drawing.Bitmap $s, $s
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'
    $g.Clear([Drawing.Color]::Transparent)
    # quadrado arredondado com gradiente laranja -> rosa -> roxo
    $rad = [Math]::Max(3, [int]($s * 0.22))
    $path = New-Object Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, $rad * 2, $rad * 2, 180, 90)
    $path.AddArc($s - 1 - $rad * 2, 0, $rad * 2, $rad * 2, 270, 90)
    $path.AddArc($s - 1 - $rad * 2, $s - 1 - $rad * 2, $rad * 2, $rad * 2, 0, 90)
    $path.AddArc(0, $s - 1 - $rad * 2, $rad * 2, $rad * 2, 90, 90)
    $path.CloseFigure()
    $rect = New-Object Drawing.Rectangle 0, 0, $s, $s
    $br = New-Object Drawing.Drawing2D.LinearGradientBrush $rect, ([Drawing.Color]::FromArgb(255,145,64)), ([Drawing.Color]::FromArgb(110,44,235)), 60
    $cb = New-Object Drawing.Drawing2D.ColorBlend
    $cb.Colors = [Drawing.Color[]]@([Drawing.Color]::FromArgb(255,145,64), [Drawing.Color]::FromArgb(255,46,136), [Drawing.Color]::FromArgb(110,44,235))
    $cb.Positions = [single[]]@(0, 0.5, 1)
    $br.InterpolationColors = $cb
    $g.FillPath($br, $path)
    # sol com faixas (so nos tamanhos maiores)
    if ($s -ge 48) {
        $g.SetClip($path)
        $sun = New-Object Drawing.RectangleF ($s * 0.18), ($s * 0.30), ($s * 0.64), ($s * 0.64)
        $sb = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(110, 255, 205, 86))
        $g.FillEllipse($sb, $sun)
        $st = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(255, 255, 46, 136))
        for ($y = $s * 0.62; $y -lt $s; $y += $s * 0.09) { $g.FillRectangle($st, 0, [single]$y, $s, [single]($s * 0.025)) }
        $g.ResetClip()
    }
    # texto
    $txt = if ($s -ge 32) { 'PnT' } else { 'P' }
    $fsize = if ($s -ge 32) { $s * 0.34 } else { $s * 0.62 }
    $font = New-Object Drawing.Font 'Segoe UI Black', ([single]$fsize), ([Drawing.FontStyle]::Italic), ([Drawing.GraphicsUnit]::Pixel)
    $sf = New-Object Drawing.StringFormat; $sf.Alignment = 'Center'; $sf.LineAlignment = 'Center'
    $tr = New-Object Drawing.RectangleF 0, 0, $s, $s
    $sh = New-Object Drawing.RectangleF ([single]($s * 0.03)), ([single]($s * 0.03)), $s, $s
    $g.DrawString($txt, $font, (New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(130, 40, 0, 60))), $sh, $sf)
    $g.DrawString($txt, $font, [Drawing.Brushes]::White, $tr, $sf)
    $g.Dispose()
    $ms = New-Object IO.MemoryStream
    $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
    $pngs += ,($ms.ToArray())
}
# monta o .ico (cabecalho + diretorio + PNGs)
$fs = [IO.File]::Create($out); $w = New-Object IO.BinaryWriter $fs
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $d = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $w.Write([byte]$d); $w.Write([byte]$d); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Close()
Write-Host "OK: $out"
