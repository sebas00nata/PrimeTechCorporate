<#
    Mede a fluidez do mapa do BussTrack num telemóvel (ou emulador) ligado por adb.
    Abrir antes a app no separador Mapa, na vertical.

    Ações:
      arrastar  arrasta o mapa para um lado e para o outro (-Vezes vezes)
      mais      abre o botão de zoom e toca no "+" da escala (zoom animado de 0,26 s)
      botao     toca no botão de zoom: abre a escala e espera que ela feche sozinha

    Mostra duas linhas:
      Mapa       intervalos entre as imagens do mapa (SurfaceView), tirados do SurfaceFlinger.
                 Intervalos acima de 250 ms são pausas entre gestos e não contam.
      Interface  duração das imagens do resto do ecrã (gfxinfo framestats, só Flags = 0).

    Uso:
      .\medir-mapa.ps1 -Acao arrastar
      .\medir-mapa.ps1 -Device R83W80LQNEM -Acao mais -Vezes 2

    Medir sempre a versão Release (a Debug é muito mais lenta e engana).
#>
param(
    [string]$Device = "",
    [ValidateSet("arrastar", "mais", "botao")]
    [string]$Acao = "arrastar",
    [int]$Vezes = 3
)

$ErrorActionPreference = "Stop"
$Package = "com.primetech.busstrack"
$adbExe = "C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe"
if (-not (Test-Path $adbExe)) { $adbExe = "adb" }

function Invoke-Adb {
    $all = @()
    if ($Device) { $all += @("-s", $Device) }
    $all += $args
    & $adbExe @all
}

function Assert-BussTrackAtFront {
    $focus = (Invoke-Adb shell dumpsys window) | Select-String "mCurrentFocus" | Select-Object -First 1
    if ("$focus" -notmatch [regex]::Escape($Package)) {
        throw "O BussTrack não está à frente ($focus). Abre a app e volta a correr."
    }
    # (O "SurfaceOrientation" do dumpsys input não existe em todos os Android; o mRotation sim.)
    $rotation = (Invoke-Adb shell dumpsys window displays) | Select-String "^\s*mRotation=(\d)" | Select-Object -First 1
    if ($rotation -and $rotation.Matches[0].Groups[1].Value -ne "0") {
        throw "O telemóvel não está na vertical ($($rotation.Line.Trim()))."
    }
}

# Limites do botão de zoom (pela descrição "Zoom: abre a escala...").
function Get-ZoomButtonBounds {
    Invoke-Adb shell uiautomator dump /sdcard/bt-ui.xml | Out-Null
    $xml = (Invoke-Adb shell cat /sdcard/bt-ui.xml) -join ""
    $m = [regex]::Match($xml, 'content-desc="Zoom:[^"]*"[^>]*?bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"')
    if (-not $m.Success) { throw "Não encontrei o botão de zoom. O separador Mapa está à vista?" }
    return @([int]$m.Groups[1].Value, [int]$m.Groups[2].Value, [int]$m.Groups[3].Value, [int]$m.Groups[4].Value)
}

# Nome da camada do mapa (a SurfaceView) no SurfaceFlinger.
function Get-MapLayer {
    $layer = (Invoke-Adb shell dumpsys SurfaceFlinger --list) |
        Select-String 'SurfaceView\[com\.primetech[^\]]*\](@\d+)?\(BLAST\)#\d+' | Select-Object -First 1
    if (-not $layer) { throw "Não encontrei a camada do mapa. O separador Mapa está à vista?" }
    return $layer.Matches[0].Value
}

# Intervalos (ms) entre as imagens do mapa mostradas no ecrã.
function Get-MapIntervals([string]$layer) {
    $lines = Invoke-Adb shell dumpsys SurfaceFlinger --latency "'$layer'"
    $present = @($lines | Select-Object -Skip 1 | Where-Object { $_ -match '^\d+\s+\d+\s+\d+' } |
        ForEach-Object { [int64](($_ -split '\s+')[1]) } |
        Where-Object { $_ -gt 0 -and $_ -lt 9e18 } | Sort-Object)
    $intervals = @()
    for ($k = 1; $k -lt $present.Count; $k++) {
        $gap = ($present[$k] - $present[$k - 1]) / 1e6
        if ($gap -lt 250) { $intervals += $gap }
    }
    return , $intervals
}

# Durações (ms) das imagens normais (Flags = 0) do framestats.
function Get-FrameDurations {
    $lines = Invoke-Adb shell dumpsys gfxinfo $Package framestats
    $durations = @()
    $header = $null
    $inData = $false
    foreach ($line in $lines) {
        if ($line -match "^---PROFILEDATA---") { $inData = -not $inData; $header = $null; continue }
        if (-not $inData) { continue }
        $cols = $line.Trim().TrimEnd(",").Split(",")
        if ($null -eq $header) { $header = $cols; continue }
        $flags = $cols[[array]::IndexOf($header, "Flags")]
        if ($flags -ne "0") { continue }
        $start = [double]$cols[[array]::IndexOf($header, "IntendedVsync")]
        $end = [double]$cols[[array]::IndexOf($header, "FrameCompleted")]
        if ($start -gt 0 -and $end -gt $start) { $durations += ($end - $start) / 1e6 }
    }
    return , $durations
}

function Format-Summary([string]$name, [double[]]$values) {
    if (-not $values -or $values.Count -eq 0) { return "${name}: sem imagens" }
    $sorted = $values | Sort-Object
    $median = $sorted[[int][math]::Floor($sorted.Count / 2)]
    $worst = ($values | Measure-Object -Maximum).Maximum
    $over = @($values | Where-Object { $_ -gt 33.4 }).Count
    return "{0}: imagens={1}  pior={2:0.0} ms  >33ms={3}  mediana={4:0.0} ms" -f $name, $values.Count, $worst, $over, $median
}

Assert-BussTrackAtFront
$size = ((Invoke-Adb shell wm size) | Select-Object -Last 1) -replace '.*:\s*', ''
$w, $h = $size.Trim() -split 'x' | ForEach-Object { [int]$_ }
$layer = Get-MapLayer
$zoom = if ($Acao -ne "arrastar") { Get-ZoomButtonBounds } else { $null }

Invoke-Adb shell dumpsys SurfaceFlinger --latency-clear "'$layer'" | Out-Null
Invoke-Adb shell dumpsys gfxinfo $Package reset | Out-Null

for ($i = 0; $i -lt $Vezes; $i++) {
    switch ($Acao) {
        "arrastar" {
            # Longe dos cartões de cima e do botão de zoom à direita.
            $left = [int]($w * 0.25); $right = [int]($w * 0.75)
            $top = [int]($h * 0.40); $bottom = [int]($h * 0.48)
            Invoke-Adb shell input swipe $left $top $right $bottom 700
            Start-Sleep -Milliseconds 900
            Invoke-Adb shell input swipe $right $bottom $left $top 700
            Start-Sleep -Milliseconds 900
        }
        "mais" {
            # O cartão da escala tem 132x310 (dp), encostado à direita do botão e centrado nele;
            # o "+" fica a ~21 % da largura a contar da direita e a ~27 % da altura.
            $d = ($zoom[2] - $zoom[0]) / 60.0
            $cy = ($zoom[1] + $zoom[3]) / 2
            $px = [int]($zoom[2] - 0.21 * 132 * $d)
            $py = [int]($cy - 155 * $d + 0.27 * 310 * $d)
            Invoke-Adb shell input tap ([int](($zoom[0] + $zoom[2]) / 2)) ([int]$cy)
            Start-Sleep -Milliseconds 1000
            Invoke-Adb shell input tap $px $py
            Start-Sleep -Milliseconds 4500   # a escala fecha sozinha ~3 s depois
        }
        "botao" {
            Invoke-Adb shell input tap ([int](($zoom[0] + $zoom[2]) / 2)) ([int](($zoom[1] + $zoom[3]) / 2))
            Start-Sleep -Milliseconds 4000
        }
    }
}
Start-Sleep -Milliseconds 500
Assert-BussTrackAtFront

Format-Summary "Mapa" (Get-MapIntervals $layer)
Format-Summary "Interface" (Get-FrameDurations)
