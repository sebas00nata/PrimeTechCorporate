# Faz as imagens do ecrã de carregamento (100, 125, 150 e 200 %), iguais à Entrada do MainWindow.xaml. Só é preciso se o logo ou as cores mudarem.
# O «P» é o de Ui/MarcaP.cs ainda por pintar: é assim que começa a animação do arranque, e a passagem não se nota.
Add-Type -AssemblyName System.Drawing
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
    # O «P», na grelha de 1024 do logótipo, com 46 de lado
    $antes = $g.Save(); $g.TranslateTransform(157, 43); $g.ScaleTransform(46 / 1024, 46 / 1024)
    $letra = New-Object Drawing.Drawing2D.GraphicsPath
    $letra.AddLine(288, 863, 288, 367); $letra.AddArc(288, 225, 284, 284, 180, 90); $letra.AddArc(452, 225, 284, 284, 270, 90)
    $letra.AddArc(452, 323, 284, 284, 0, 90); $letra.AddLine(594, 607, 480, 607)
    $g.DrawPath((New-Object Drawing.Pen (Cor '#DCE4EE'), 160), $letra); $g.Restore($antes)
    $meio = New-Object Drawing.StringFormat; $meio.Alignment = 'Center'
    $g.DrawString('PrimeTech Hub', (New-Object Drawing.Font 'Segoe UI Semibold', 22, ([Drawing.GraphicsUnit]::Pixel)), [Drawing.Brushes]::White, (New-Object Drawing.RectangleF 0, 114, 360, 34), $meio)
    $g.DrawString(('A abrir' + [char]0x2026), (New-Object Drawing.Font 'Segoe UI', 14, ([Drawing.GraphicsUnit]::Pixel)), (New-Object Drawing.SolidBrush (Cor '#9FB0CC')), (New-Object Drawing.RectangleF 0, 152, 360, 24), $meio)
    $g.Dispose(); $bmp.Save((Join-Path $PSScriptRoot "arranque-$pc.png"), [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}
