# Abre o emulador Android do BussTrack centrado no ecrã e com um tamanho que cabe.
#
# Porquê: o emulador, ao fechar, grava sempre a posição por defeito (100,100) e o tamanho
# "automático" em emulator-user.ini. Com esse tamanho a janela fica mais alta do que o ecrã
# e abre meio fora dele. Este script volta a escrever a posição certa antes de cada arranque
# e, depois de a janela aparecer, acerta-a ao centro.
#
# Uso:   powershell -ExecutionPolicy Bypass -File C:\BussTrack\abrir-emulador.ps1
# Se o emulador já estiver aberto, só o centra.

param([string]$Avd = 'BussTrack_Pixel')

$ErrorActionPreference = 'Stop'
$emulator = 'C:\Program Files (x86)\Android\android-sdk\emulator\emulator.exe'
$ini = Join-Path $env:USERPROFILE ".android\avd\$Avd.avd\emulator-user.ini"

Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class BtWindow {
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    public struct RECT { public int L, T, R, B; }
}
"@

function Get-EmulatorWindow {
    Get-Process -ErrorAction SilentlyContinue |
        Where-Object { $_.ProcessName -like 'qemu-system*' -and $_.MainWindowHandle -ne 0 } |
        Select-Object -First 1
}

# Tamanho do telemóvel em píxeis: com moldura (skin) é o da moldura, senão o do ecrã (1080x2400).
$phoneWidth = 1080
$phoneHeight = 2400
$config = Join-Path $env:USERPROFILE ".android\avd\$Avd.avd\config.ini"
$skinLine = Get-Content $config -ErrorAction SilentlyContinue | Where-Object { $_ -match '^skin\.path\s*=' } | Select-Object -First 1
if ($skinLine) {
    $layout = Join-Path ($skinLine -replace '^skin\.path\s*=\s*', '').Trim() 'layout'
    if (Test-Path $layout) {
        # O bloco "layouts > portrait" tem "width" e "height" da moldura inteira.
        $text = Get-Content $layout -Raw
        if ($text -match 'layouts\s*\{\s*portrait\s*\{\s*width\s+(\d+)\s+height\s+(\d+)') {
            $phoneWidth = [int]$Matches[1]
            $phoneHeight = [int]$Matches[2]
        }
    }
}

# Escala para a janela caber na altura útil do monitor.
$area = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
$scale = [Math]::Min(0.5, ($area.Height - 60) / $phoneHeight)
$windowWidth = [int]($phoneWidth * $scale) + 14
$windowHeight = [int]($phoneHeight * $scale) + 38
$x = $area.X + [int](($area.Width - $windowWidth) / 2)
$y = $area.Y + [int](($area.Height - $windowHeight) / 2)

if (-not (Get-EmulatorWindow)) {
    # 1. Posição e tamanho certos antes de arrancar (o emulador lê-os ao abrir).
    if (Test-Path $ini) {
        $lines = Get-Content $ini | Where-Object { $_ -notmatch '^window\.(x|y|scale)\s*=' }
    } else {
        $lines = @()
    }
    $lines = @(
        "window.x = $($x + 7)"
        "window.y = $y"
        ('window.scale = {0}' -f $scale.ToString('0.000000', [Globalization.CultureInfo]::InvariantCulture))
    ) + $lines
    [IO.File]::WriteAllLines($ini, $lines, (New-Object Text.UTF8Encoding($false)))

    # 2. Arrancar o emulador.
    Start-Process $emulator -ArgumentList '-avd', $Avd
    Write-Host "A abrir o emulador $Avd..."
    for ($i = 0; $i -lt 60 -and -not (Get-EmulatorWindow); $i++) { Start-Sleep -Seconds 1 }
    Start-Sleep -Seconds 3 # a janela ainda se ajusta logo a seguir a aparecer
}

# 3. Acertar a janela ao centro (e ao tamanho, se estiver maior do que o ecrã).
$process = Get-EmulatorWindow
if (-not $process) { throw 'A janela do emulador não apareceu.' }
$handle = $process.MainWindowHandle
[BtWindow]::ShowWindow($handle, 9) | Out-Null # 9 = restaurar, caso esteja minimizada

$rect = New-Object BtWindow+RECT
[BtWindow]::GetWindowRect($handle, [ref]$rect) | Out-Null
$width = $rect.R - $rect.L
$height = $rect.B - $rect.T
if ($height -gt $area.Height) {
    $width = [int]($width * ($area.Height - 20) / $height)
    $height = $area.Height - 20
}
$left = $area.X + [int](($area.Width - $width) / 2)
$top = $area.Y + [int](($area.Height - $height) / 2)
[BtWindow]::SetWindowPos($handle, [IntPtr]::Zero, $left, $top, $width, $height, 0x0004) | Out-Null # 0x4 = não mudar a ordem
[BtWindow]::SetForegroundWindow($handle) | Out-Null
Write-Host "Emulador centrado ($width x $height)."
