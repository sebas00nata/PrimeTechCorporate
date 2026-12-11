<#
    Mede as trocas de separador do BussTrack num telemóvel (ou emulador) ligado por adb.

    Para cada troca: confirma que o BussTrack está à frente e na vertical, limpa as estatísticas
    de desenho (gfxinfo reset), toca no separador, espera e lê o framestats. A duração de cada
    imagem é FrameCompleted - IntendedVsync. Mostra a pior imagem de cada troca e quantas
    passaram de 33 ms.

    Uso:
      .\medir-trocas.ps1                                  # primeiro dispositivo ligado
      .\medir-trocas.ps1 -Device R83W80LQNEM              # o Galaxy A14
      .\medir-trocas.ps1 -Rotas inicio,mapa,inicio,mapa   # outra sequência

    Medir sempre a versão Release (a Debug é muito mais lenta e engana).
#>
param(
    [string]$Device = "",
    [string[]]$Rotas = @("inicio", "linhas", "mapa", "horarios", "perfil", "inicio", "mapa", "inicio"),
    [int]$EsperaMs = 1500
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

# Ordem e nome de cada separador (igual à GlassTabBar).
$indices = @{ inicio = 1; linhas = 2; mapa = 3; horarios = 4; perfil = 5 }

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

# Posição de cada separador: pelos nós com "separador N de 5" na descrição.
function Get-TabCenters {
    Invoke-Adb shell uiautomator dump /sdcard/bt-ui.xml | Out-Null
    $xml = (Invoke-Adb shell cat /sdcard/bt-ui.xml) -join ""
    $centers = @{}
    foreach ($m in [regex]::Matches($xml, 'content-desc="[^"]*separador (\d) de 5[^"]*"[^>]*?bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"')) {
        $n = [int]$m.Groups[1].Value
        $x = ([int]$m.Groups[2].Value + [int]$m.Groups[4].Value) / 2
        $y = ([int]$m.Groups[3].Value + [int]$m.Groups[5].Value) / 2
        $centers[$n] = @([int]$x, [int]$y)
    }
    if ($centers.Count -lt 5) {
        throw "Só encontrei $($centers.Count) separadores no ecrã. A barra de baixo está à vista?"
    }
    return $centers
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
    return $durations
}

Assert-BussTrackAtFront
$centers = Get-TabCenters
$results = @()

# Começa no primeiro separador da sequência.
$first = $indices[$Rotas[0]]
Invoke-Adb shell input tap $centers[$first][0] $centers[$first][1]
Start-Sleep -Milliseconds $EsperaMs

for ($i = 1; $i -lt $Rotas.Count; $i++) {
    $from = $Rotas[$i - 1]
    $to = $Rotas[$i]
    Assert-BussTrackAtFront
    Invoke-Adb shell dumpsys gfxinfo $Package reset | Out-Null
    $c = $centers[$indices[$to]]
    Invoke-Adb shell input tap $c[0] $c[1]
    Start-Sleep -Milliseconds $EsperaMs
    $d = Get-FrameDurations
    $worst = if ($d.Count) { ($d | Measure-Object -Maximum).Maximum } else { 0 }
    $results += [pscustomobject]@{
        Troca       = "$from -> $to"
        "Pior (ms)" = [math]::Round($worst, 1)
        "> 33 ms"   = @($d | Where-Object { $_ -gt 33 }).Count
        Imagens     = $d.Count
    }
}

$results | Format-Table -AutoSize
