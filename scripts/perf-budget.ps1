<#
.SYNOPSIS
Measures the F38 budgets without changing the machine.
.EXAMPLE
pwsh .\scripts\perf-budget.ps1 -Exe .\artifacts\publish\NOVAIS\ boost.exe -Iterations 5
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)] [string] $Exe,
    [int] $Iterations = 5,
    [int] $MonitorSeconds = 10,
    [string] $Budgets = (Join-Path $PSScriptRoot '..\data\budgets.json'),
    [string] $BaselineExe
)
$ErrorActionPreference = 'Stop'
$exePath = (Resolve-Path -LiteralPath $Exe).Path
$limits = Get-Content -LiteralPath $Budgets -Raw | ConvertFrom-Json
$root = Split-Path $PSScriptRoot -Parent
$temp = Join-Path ([IO.Path]::GetTempPath()) ('novais-budget-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null

function Invoke-ReadOnly([string[]] $Arguments) {
    $stdout = Join-Path $temp ([guid]::NewGuid().ToString('N') + '.out')
    $stderr = Join-Path $temp ([guid]::NewGuid().ToString('N') + '.err')
    $watch = [Diagnostics.Stopwatch]::StartNew()
    & $exePath @Arguments 1> $stdout 2> $stderr
    $watch.Stop()
    if ($LASTEXITCODE -ne 0) { throw "'$($Arguments -join ' ')' retornou ${LASTEXITCODE}: $(Get-Content -LiteralPath $stderr -Raw)" }
    [pscustomobject] @{ Seconds = $watch.Elapsed.TotalSeconds; Json = (Get-Content -LiteralPath $stdout -Raw | ConvertFrom-Json) }
}

try {
    $doctor = 1..$Iterations | ForEach-Object { Invoke-ReadOnly @('--doctor', '--json') }
    $diagnostics = 1..$Iterations | ForEach-Object { Invoke-ReadOnly @('--diagnostico', '--json') }
    $doctorMax = ($doctor.Seconds | Measure-Object -Maximum).Maximum
    $diagnosticSorted = @($diagnostics.Seconds | Sort-Object)
    $p95Index = [math]::Min($diagnosticSorted.Count - 1, [math]::Ceiling(0.95 * $diagnosticSorted.Count) - 1)
    $diagnosticP95 = $diagnosticSorted[$p95Index]
    $package = (Get-Item -LiteralPath $exePath).Length / 1MB
    $packageLimit = $null
    if ($BaselineExe) {
        $baselinePath = (Resolve-Path -LiteralPath $BaselineExe).Path
        $packageLimit = ((Get-Item -LiteralPath $baselinePath).Length / 1MB) * (1 + ($limits.packageGrowthPercent / 100))
    }
    $checks = @(
        [pscustomobject] @{ Name = 'doctor'; Value = $doctorMax; Limit = $limits.doctorSeconds; Unit = 's' },
        [pscustomobject] @{ Name = 'diagnostic-p95'; Value = $diagnosticP95; Limit = $limits.diagnosticP95Seconds; Unit = 's' },
        [pscustomobject] @{ Name = 'package-mb'; Value = $package; Limit = $packageLimit; Unit = 'MB' },
        [pscustomobject] @{ Name = 'monitor-cpu'; Value = $null; Limit = $limits.monitorCpuPercent; Unit = '%' },
        [pscustomobject] @{ Name = 'guardian-private-memory'; Value = $null; Limit = $limits.guardianPrivateMemoryMb; Unit = 'MB' }
    )
    Write-Warning 'Os budgets de monitor e Guardian exigem uma sessão Windows com contadores de processo; permanecem não medidos neste modo CLI.'
    $checks | Format-Table -AutoSize
    $failed = @($checks | Where-Object { $null -ne $_.Limit -and $_.Value -gt $_.Limit })
    if ($failed.Count -gt 0) { throw ('Budget estourado: ' + (($failed | ForEach-Object { "$($_.Name)=$($_.Value) > $($_.Limit)" }) -join ', ')) }
    Write-Host 'F38 budgets de leitura aprovados.' -ForegroundColor Green
}
finally {
    if (Test-Path -LiteralPath $temp) {
        Get-ChildItem -LiteralPath $temp -File | ForEach-Object { Remove-Item -LiteralPath $_.FullName }
        Remove-Item -LiteralPath $temp
    }
}
