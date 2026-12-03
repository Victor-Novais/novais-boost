#requires -Version 5.1
<#
.SYNOPSIS
    F35.10: compares the NOVAIS boost analysis of a PresentMon CSV with the values CapFrameX shows for the same file.

.DESCRIPTION
    Read-only. Runs "NOVAIS boost.exe --analisar-csv <csv> --json" and checks the average FPS and the 1% low (percentile)
    against the numbers you copy from CapFrameX for the same capture. Fails (exit 1) when a difference is above the tolerance.
    Load the same CSV in CapFrameX (Analysis tab) and copy "Average" and "P1" (1% percentile FPS).

.EXAMPLE
    powershell -NoProfile -File .\scripts\compare-capframex.ps1 -Csv .\captura.csv -CapFrameXAverageFps 143.2 -CapFrameXOnePercentLowFps 97.4
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)] [string] $Csv,
    [Parameter(Mandatory = $true)] [double] $CapFrameXAverageFps,
    [Parameter(Mandatory = $true)] [double] $CapFrameXOnePercentLowFps,
    [string] $ExePath,
    [double] $TolerancePercent = 0.5
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $ExePath) { $ExePath = Join-Path $root 'artifacts\publish\NOVAIS boost.exe' }
if (-not (Test-Path -LiteralPath $ExePath -PathType Leaf)) { throw "Executavel ausente em $ExePath. Gere o pacote com scripts\build.ps1." }
if (-not (Test-Path -LiteralPath $Csv -PathType Leaf)) { throw "CSV ausente: $Csv" }
if ($CapFrameXAverageFps -le 0 -or $CapFrameXOnePercentLowFps -le 0) { throw 'Os valores do CapFrameX precisam ser positivos.' }

$output = & $ExePath --analisar-csv $Csv --json
if ($LASTEXITCODE -ne 0) { throw "O NOVAIS boost terminou com o codigo $LASTEXITCODE." }
$analysis = ($output -join "`n") | ConvertFrom-Json

function Compare-Value([string] $Name, [double] $Novais, [double] $CapFrameX) {
    $difference = 100 * ($Novais - $CapFrameX) / $CapFrameX
    [pscustomobject] @{
        Metrica   = $Name
        NOVAIS    = [Math]::Round($Novais, 2)
        CapFrameX = [Math]::Round($CapFrameX, 2)
        'Dif. %'  = [Math]::Round($difference, 3)
        Ok        = [Math]::Abs($difference) -le $TolerancePercent
    }
}

$rows = @(
    (Compare-Value 'FPS medio' $analysis.stats.averageFps $CapFrameXAverageFps),
    (Compare-Value '1% low (percentil)' $analysis.stats.onePercentLowPercentileFps $CapFrameXOnePercentLowFps)
)
$rows | Format-Table -AutoSize | Out-String | Write-Host
Write-Host ("Quadros analisados: {0} - tolerancia: {1}%" -f $analysis.stats.frames, $TolerancePercent)
if ($rows | Where-Object { -not $_.Ok }) { exit 1 }
exit 0
