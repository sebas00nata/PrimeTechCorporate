# Faz as imagens do ecrã de carregamento (100, 125, 150 e 200 %) a partir do logo.png. Só é preciso se o logo ou as cores mudarem.
Add-Type -AssemblyName System.Drawing
$logo = [Drawing.Image]::FromFile((Join-Path $PSScriptRoot '..\logo.png'))
function Cor($h) { [Drawing.ColorTranslator]::FromHtml($h) }
function Redondo([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath; $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure(); $p
}
foreach ($pc in 100, 125, 150, 200) {
    $e = $pc / 100
    $bmp = New-Object Drawing.Bitmap ([int](360 * $e)), ([int](216 * $e)), ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.TextRenderingHint = 'AntiAliasGridFit'
    $g.ScaleTransform($e, $e)
    $caixa = Redondo 0.5 0.5 359 215 16
    $g.FillPath((New-Object Drawing.SolidBrush (Cor '#0E1628')), $caixa)
    $g.DrawPath((New-Object Drawing.Pen (Cor '#2A3A5C'), 1), $caixa)
    $g.FillPath([Drawing.Brushes]::White, (Redondo 148 34 64 64 16))
    $g.DrawImage($logo, (New-Object Drawing.RectangleF 156, 42, 48, 48))
    $meio = New-Object Drawing.StringFormat; $meio.Alignment = 'Center'
    $g.DrawString('PrimeTech Hub', (New-Object Drawing.Font 'Segoe UI Semibold', 22, ([Drawing.GraphicsUnit]::Pixel)), [Drawing.Brushes]::White, (New-Object Drawing.RectangleF 0, 114, 360, 34), $meio)
    $g.DrawString(('A abrir' + [char]0x2026), (New-Object Drawing.Font 'Segoe UI', 14, ([Drawing.GraphicsUnit]::Pixel)), (New-Object Drawing.SolidBrush (Cor '#9FB0CC')), (New-Object Drawing.RectangleF 0, 152, 360, 24), $meio)
    $g.Dispose(); $bmp.Save((Join-Path $PSScriptRoot "arranque-$pc.png"), [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}
$logo.Dispose()
