# favicon.ico (entradas PNG 16/32/48), site.webmanifest e snippet <head> do kit "Quadrado".
# Correr depois de export.sh.
$ErrorActionPreference = 'Stop'
$web = Join-Path $PSScriptRoot '..\..\PrimeTech-Logo-Kit-Quadrado\05-icones-web'
$sizes = 16, 32, 48
$imgs = $sizes | ForEach-Object { , [IO.File]::ReadAllBytes((Join-Path $web "favicon-$_.png")) }

$ms = New-Object IO.MemoryStream
$bw = New-Object IO.BinaryWriter($ms)
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$off = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
  $bw.Write([byte]$sizes[$i]); $bw.Write([byte]$sizes[$i]); $bw.Write([byte]0); $bw.Write([byte]0)
  $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$imgs[$i].Length); $bw.Write([uint32]$off)
  $off += $imgs[$i].Length
}
foreach ($b in $imgs) { $bw.Write($b) }
$bw.Flush()
[IO.File]::WriteAllBytes((Join-Path $web 'favicon.ico'), $ms.ToArray())

$utf8 = New-Object System.Text.UTF8Encoding($false)
[IO.File]::WriteAllText((Join-Path $web 'site.webmanifest'), @'
{
  "name": "PrimeTech",
  "short_name": "PrimeTech",
  "theme_color": "#0B1B2A",
  "background_color": "#0B1B2A",
  "display": "standalone",
  "icons": [
    { "src": "icon-192.png", "sizes": "192x192", "type": "image/png" },
    { "src": "icon-512.png", "sizes": "512x512", "type": "image/png" },
    { "src": "icon-maskable-512.png", "sizes": "512x512", "type": "image/png", "purpose": "maskable" }
  ]
}
'@, $utf8)
[IO.File]::WriteAllText((Join-Path $web 'head-snippet.html'), @'
<!-- PrimeTech: colar no <head> de cada página (ficheiros na raiz do site ou ajustar o caminho) -->
<link rel="icon" href="/favicon.ico" sizes="48x48">
<link rel="icon" href="/favicon.svg" type="image/svg+xml">
<link rel="apple-touch-icon" href="/apple-touch-icon.png">
<link rel="manifest" href="/site.webmanifest">
<meta name="theme-color" content="#0B1B2A">
'@, $utf8)
Write-Output 'icones ok'
