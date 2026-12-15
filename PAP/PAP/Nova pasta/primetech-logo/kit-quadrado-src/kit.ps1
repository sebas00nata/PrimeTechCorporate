# PrimeTech - kit do logotipo "Quadrado"
# Tudo construido com formas preenchidas (sem tracos, sem texto vivo).
# Uso: powershell -File kit.ps1 [pasta-de-saida]
param([string]$Out = (Join-Path $PSScriptRoot '..\..\PrimeTech-Logo-Kit-Quadrado'))
$ErrorActionPreference = 'Stop'
$IC = [Globalization.CultureInfo]::InvariantCulture
function F([double]$n) { [math]::Round($n, 4).ToString($IC) }

$NAVY = '#0B1B2A'; $DEEP = '#0096C7'; $CYAN = '#00B4D8'; $SKY = '#38BDF8'; $WHITE = '#FFFFFF'; $BLACK = '#000000'

# ---------- simbolo ----------
# Eixo: M72 216 V92 A36 36 0 0 1 108 56 H148 A36 36 0 0 1 184 92 V116 A36 36 0 0 1 148 152 H120
# Espessura 40 -> raio exterior 56, raio interior 16. Contornado aqui como formas preenchidas.
# Parte A (azul-noite): haste + topo + lado direito ate y=93 (1 px de sobreposicao para nao haver fio).
$SYM_A = 'M52 216V92A56 56 0 0 1 108 36H148A56 56 0 0 1 204 92V93H164V92A16 16 0 0 0 148 76H108A16 16 0 0 0 92 92V216Z'
# Parte B (gradiente): resto do bojo ate ao terminal reto.
$SYM_B = 'M164 92H204V116A56 56 0 0 1 148 172H120V132H148A16 16 0 0 0 164 116Z'
# Caixa visual do simbolo dentro do 256x256
$SB = @{ x = 52; y = 36; w = 152; h = 180 }

$PAL = [ordered]@{
  color   = @($NAVY, $NAVY, $DEEP, $SKY)     # parte A, gradiente 0 / .5 / 1  (fundos claros)
  reverse = @($WHITE, $WHITE, $CYAN, $SKY)   # fundos escuros
  black   = @($BLACK, $BLACK, $BLACK, $BLACK)
  white   = @($WHITE, $WHITE, $WHITE, $WHITE)
  navy    = @($NAVY, $NAVY, $NAVY, $NAVY)
}
$WORD_COL = @{
  color = @($NAVY, $DEEP); reverse = @($WHITE, $SKY); black = @($BLACK, $BLACK); white = @($WHITE, $WHITE); navy = @($NAVY, $NAVY)
}

function SymbolG($pal, [string]$id) {
  if ($pal[1] -eq $pal[2] -and $pal[2] -eq $pal[3]) {
    return "<path d=""$SYM_A$SYM_B"" fill=""$($pal[0])""/>"
  }
  "<defs><linearGradient id=""$id"" gradientUnits=""userSpaceOnUse"" x1=""0"" y1=""90"" x2=""0"" y2=""172"">" +
  "<stop offset=""0"" stop-color=""$($pal[1])""/><stop offset="".5"" stop-color=""$($pal[2])""/><stop offset=""1"" stop-color=""$($pal[3])""/></linearGradient></defs>" +
  "<path d=""$SYM_A"" fill=""$($pal[0])""/><path d=""$SYM_B"" fill=""url(#$id)""/>"
}

# ---------- wordmark (desenhado de raiz, na mesma construcao ortogonal) ----------
# Linha de base y=100, maiuscula 100, altura-x 72 (topo y=28), haste 16.
# Cantos: raio exterior 24, raio interior 8 (como o simbolo: exterior - espessura).
$GLY = @{
  P = { param($o) "M$o 100V0H$($o+36)A24 24 0 0 1 $($o+60) 24V34A24 24 0 0 1 $($o+36) 58H$($o+16)V100Z" +
                  "M$($o+16) 16V42H$($o+36)A8 8 0 0 0 $($o+44) 34V24A8 8 0 0 0 $($o+36) 16Z" }
  r = { param($o) "M$o 100V52A24 24 0 0 1 $($o+24) 28H$($o+44)V44H$($o+24)A8 8 0 0 0 $($o+16) 52V100Z" }
  i = { param($o) "M$o 28H$($o+16)V100H$o" + "ZM$o 6H$($o+16)V22H$o" + "Z" }
  m = { param($o) "M$o 100V52A24 24 0 0 1 $($o+24) 28H$($o+60)A24 24 0 0 1 $($o+84) 52V100H$($o+68)V52A8 8 0 0 0 $($o+60) 44H$($o+50)V100H$($o+34)V44H$($o+24)A8 8 0 0 0 $($o+16) 52V100Z" }
  e = { param($o) "M$($o+64) 72H$($o+16)V76A8 8 0 0 0 $($o+24) 84H$($o+62)V100H$($o+24)A24 24 0 0 1 $o 76V52A24 24 0 0 1 $($o+24) 28H$($o+40)A24 24 0 0 1 $($o+64) 52Z" +
                  "M$($o+16) 56H$($o+48)V52A8 8 0 0 0 $($o+40) 44H$($o+24)A8 8 0 0 0 $($o+16) 52Z" }
  T = { param($o) "M$o 0H$($o+64)V16H$($o+40)V100H$($o+24)V16H$o" + "Z" }
  c = { param($o) "M$($o+62) 100H$($o+24)A24 24 0 0 1 $o 76V52A24 24 0 0 1 $($o+24) 28H$($o+62)V44H$($o+24)A8 8 0 0 0 $($o+16) 52V76A8 8 0 0 0 $($o+24) 84H$($o+62)Z" }
  h = { param($o) "M$o 100V0H$($o+16)V28H$($o+38)A24 24 0 0 1 $($o+62) 52V100H$($o+46)V52A8 8 0 0 0 $($o+38) 44H$($o+16)V100Z" }
}
$ADV = @{ P = 60; r = 44; i = 16; m = 84; e = 64; T = 64; c = 62; h = 62 }
# letra, espaco otico depois dela
$WORD = @(@('P', 10), @('r', 8), @('i', 14), @('m', 12), @('e', -6), @('T', -8), @('e', 10), @('c', 12), @('h', 0))
$x = 0; $prime = ''; $tech = ''
for ($k = 0; $k -lt $WORD.Count; $k++) {
  $ch = $WORD[$k][0]; $d = & $GLY[$ch] $x
  if ($k -lt 5) { $prime += $d } else { $tech += $d }
  $x += $ADV[$ch] + $WORD[$k][1]
}
$WM_W = $x
function WordG($pal) { "<path d=""$prime"" fill=""$($pal[0])""/><path d=""$tech"" fill=""$($pal[1])""/>" }

# ---------- ficheiros ----------
function Svg([string]$vb, [string]$body) {
  "<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""$vb"" role=""img"" aria-label=""PrimeTech""><title>PrimeTech</title>$body</svg>`n"
}
$utf8 = New-Object System.Text.UTF8Encoding($false)
function Write-Kit([string]$rel, [string]$s) {
  $p = Join-Path $Out $rel
  New-Item -ItemType Directory -Force (Split-Path $p) | Out-Null
  [IO.File]::WriteAllText($p, $s, $utf8)
}
function Sym-At([double]$tx, [double]$ty, [double]$s, $pal, [string]$id) {
  "<g transform=""translate($(F $tx) $(F $ty)) scale($(F $s))"">$(SymbolG $pal $id)</g>"
}

# Unidade de protecao X = espessura do traco do simbolo (40 no 256)
$X = 40

# 1) simbolo
foreach ($v in $PAL.Keys) { Write-Kit "01-simbolo/primetech-simbolo-$v.svg" (Svg '0 0 256 256' (SymbolG $PAL[$v] 'pq')) }
# versao recortada (sem margem), util para encaixar em layouts
$cropVB = "$($SB.x - 8) $($SB.y - 8) $($SB.w + 16) $($SB.h + 16)"
Write-Kit '01-simbolo/primetech-simbolo-color-recortado.svg' (Svg $cropVB (SymbolG $PAL.color 'pq'))

# 2) horizontal: simbolo com altura 1,4 x maiuscula, centrado no meio da maiuscula
function Horizontal($pal, $wpal) {
  $s = 140 / $SB.h; $sw = $SB.w * $s; $gap = 30; $pad = [math]::Round($X * $s)
  $symTop = -20; $symBottom = 120
  $tx = $pad - $SB.x * $s; $ty = $symTop - $SB.y * $s
  $body = (Sym-At $tx $ty $s $pal 'pqh') + "<g transform=""translate($(F ($pad + $sw + $gap)) 0)"">$(WordG $wpal)</g>"
  $w = $pad + $sw + $gap + $WM_W + $pad
  Svg "0 $($symTop - $pad) $(F $w) $($symBottom - $symTop + $pad * 2)" $body
}
foreach ($v in $PAL.Keys) { Write-Kit "02-logotipo-horizontal/primetech-horizontal-$v.svg" (Horizontal $PAL[$v] $WORD_COL[$v]) }

# 3) vertical: simbolo com altura 2 x maiuscula, centrado sobre o nome
function Stacked($pal, $wpal) {
  $s = 200 / $SB.h; $sw = $SB.w * $s; $gap = 44; $pad = [math]::Round($X * $s)
  $w = [math]::Max($sw, $WM_W) + $pad * 2
  $symX = ($w - $sw) / 2; $wmX = ($w - $WM_W) / 2
  $tx = $symX - $SB.x * $s; $ty = $pad - $SB.y * $s
  $wy = $pad + 200 + $gap
  $body = (Sym-At $tx $ty $s $pal 'pqv') + "<g transform=""translate($(F $wmX) $(F $wy))"">$(WordG $wpal)</g>"
  Svg "0 0 $(F $w) $(F ($wy + 100 + $pad))" $body
}
foreach ($v in $PAL.Keys) { Write-Kit "03-logotipo-vertical/primetech-vertical-$v.svg" (Stacked $PAL[$v] $WORD_COL[$v]) }

# 4) so o nome
foreach ($v in $PAL.Keys) { Write-Kit "04-wordmark/primetech-wordmark-$v.svg" (Svg "-16 -16 $($WM_W + 32) 132" (WordG $WORD_COL[$v])) }

# 5) icones: fundo azul-noite, simbolo invertido centrado oticamente (centro visual 128,126)
function AppIcon([double]$symH, [bool]$rounded) {
  $s = $symH / $SB.h
  $tx = 256 - ($SB.x + $SB.w / 2) * $s; $ty = 256 - ($SB.y + $SB.h / 2) * $s
  $rx = if ($rounded) { ' rx="112"' } else { '' }
  Svg '0 0 512 512' ("<rect width=""512"" height=""512""$rx fill=""$NAVY""/>" + (Sym-At $tx $ty $s $PAL.reverse 'pqi'))
}
Write-Kit '05-icones-web/app-icon.svg' (AppIcon 300 $false)               # iOS / Android: o sistema arredonda
Write-Kit '05-icones-web/app-icon-arredondado.svg' (AppIcon 300 $true)
Write-Kit '05-icones-web/app-icon-maskable.svg' (AppIcon 240 $false)      # dentro da zona segura (circulo de 80 %)
Write-Kit '05-icones-web/favicon.svg' (AppIcon 380 $true)                 # azulejo: funciona em separadores claros e escuros
Write-Kit '05-icones-web/favicon-transparente.svg' (Svg $cropVB (SymbolG $PAL.color 'pq'))

Write-Output "ok $Out  wordmark=$WM_W"
