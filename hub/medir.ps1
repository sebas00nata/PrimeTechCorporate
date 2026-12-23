<#
  Compara o Hub desta pasta com o de outra versão: tempo até à primeira imagem e fluidez das animações.
  As duas versões correm à vez, para o que estiver aberto no PC pesar igual nas duas. Demora cerca de 1 minuto e meio por volta.

    .\medir.ps1                      contra o que está no GitHub (origin/main)
    .\medir.ps1 -Contra HEAD~3       contra outra versão
    .\medir.ps1 -Nucleos 0           com o PC todo (por omissão só 2 núcleos, como um portátil fraco)
#>
param([string]$Contra = 'origin/main', [int]$Nucleos = 2, [int]$Pares = 3)
$ErrorActionPreference = 'Stop'
$pasta = Join-Path $env:TEMP ('hub-medir-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $pasta | Out-Null
$processo = $null
try {
    # A versão antiga vai para uma pasta à parte, com os ficheiros de que precisa.
    git -C (Split-Path $PSScriptRoot) archive --format=zip -o "$pasta\antes.zip" $Contra hub documentacao README.md
    if ($LASTEXITCODE) { throw "Não encontrei a versão '$Contra'." }
    Expand-Archive "$pasta\antes.zip" "$pasta\antes"
    $exes = [ordered]@{ antes = "$pasta\antes\hub\PrimeTech Hub.exe"; agora = Join-Path $PSScriptRoot 'PrimeTech Hub.exe' }

    if ($Nucleos) { [Diagnostics.Process]::GetCurrentProcess().ProcessorAffinity = [IntPtr]([int64]([math]::Pow(2, $Nucleos) - 1)) }
    $env:PRIMETECH_HUB_SEGUNDO_PLANO = '1'
    $env:PRIMETECH_HUB_EQUIPA_EXEMPLO = '1'
    function Mediana($x) { $o = @($x | Sort-Object); $o[[math]::Floor($o.Count / 2)] }

    $arranque = @{ antes = @(); agora = @() }
    for ($i = 0; $i -lt $Pares; $i++) {
        foreach ($v in $exes.Keys) {
            $f = "$pasta\$v-$i.txt"; $env:PRIMETECH_HUB_MEDIR = $f
            $processo = Start-Process $exes[$v] -PassThru; $t = [Diagnostics.Stopwatch]::StartNew(); $m = $null
            while (-not $m -and $t.ElapsedMilliseconds -lt 9000) { Start-Sleep -Milliseconds 100; if (Test-Path $f) { $m = Get-Content $f | Where-Object { $_ -like 'primeira_imagem=*' } } }
            if ($m) { $arranque[$v] += [int]($m -split '=')[1] }
            Start-Sleep -Milliseconds 500; Stop-Process -Id $processo.Id -Force; $processo = $null; Start-Sleep -Milliseconds 700
        }
    }
    $env:PRIMETECH_HUB_MEDIR = ''

    $fluidez = @{}
    foreach ($v in $exes.Keys) {
        $f = "$pasta\$v.csv"; $env:PRIMETECH_HUB_MEDIR_ANIMACOES = $f
        $processo = Start-Process $exes[$v] -PassThru
        if (-not $processo.WaitForExit(90000)) { Stop-Process -Id $processo.Id -Force; throw "A medição de fluidez ($v) não acabou." }
        $processo = $null
        $fluidez[$v] = @(Import-Csv $f -Delimiter ';')
        $erro = @(Get-Content $f -Encoding UTF8 | Select-String '^ERRO;' -Context 0, 12)
        if ($erro) { throw "A medição de fluidez ($v) deu erro:`n$($erro -join "`n")" }
    }

    $n = [Globalization.CultureInfo]::InvariantCulture
    foreach ($v in $exes.Keys) {
        $a = $fluidez[$v] | Where-Object { $_.fotogramas }
        $r = ($fluidez[$v] | Where-Object { $_.cenario -eq 'repouso fim' }).cpu_total_ms
        '{0}: primeira imagem {1} ms ({2}..{3}) | animações: imagem típica {4:0} ms, pior típica {5:0} ms, processador {6:0} ms | parado {7}' -f $v,
            (Mediana $arranque[$v]), ($arranque[$v] | Measure-Object -Minimum).Minimum, ($arranque[$v] | Measure-Object -Maximum).Maximum,
            (Mediana ($a | ForEach-Object { [double]::Parse($_.media_ms, $n) })), (Mediana ($a | ForEach-Object { [double]::Parse($_.pior_ms, $n) })),
            (($a | ForEach-Object { [double]::Parse($_.cpu_total_ms, $n) }) | Measure-Object -Sum).Sum, $r
    }
    'Uma só volta engana: a diferença só conta se aparecer em duas ou três voltas seguidas.'
}
finally {
    if ($processo -and -not $processo.HasExited) { Stop-Process -Id $processo.Id -Force }
    Start-Sleep -Milliseconds 300
    Remove-Item $pasta -Recurse -Force -ErrorAction SilentlyContinue
}
