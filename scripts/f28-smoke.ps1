#requires -Version 5.1
[CmdletBinding(SupportsShouldProcess = $true)]
param([string] $Exe = (Join-Path $PSScriptRoot '..\artifacts\publish\NOVAIS boost.exe'))

$ErrorActionPreference = 'Stop'
if (-not $PSCmdlet.ShouldProcess($Exe, 'Run the read-only F28 hardware and metric checks')) { return }
if (-not (Test-Path -LiteralPath $Exe -PathType Leaf)) { throw "Executável ausente: $Exe" }
$exePath = (Resolve-Path -LiteralPath $Exe).Path

function Read-Report([string[]] $Arguments) {
    $raw = & $exePath @Arguments
    if ($LASTEXITCODE -ne 0) { throw "'$($Arguments -join ' ')' retornou $LASTEXITCODE." }
    $report = ($raw -join [Environment]::NewLine) | ConvertFrom-Json -ErrorAction Stop
    if ($null -eq $report -or $report.error) { throw "Relatório inválido: $($Arguments -join ' ')." }
    return $report
}

$doctor = Read-Report @('--doctor', '--json')
$diagnostic = Read-Report @('--diagnostico', '--json')
$preview = Read-Report @('--simular', '--extremo', '--json')
$metrics = Read-Report @('--metricas', '--json')
foreach ($field in 'cpuModels', 'gpuModels') {
    if ($null -eq $doctor.system.PSObject.Properties[$field]) { throw "Doctor não informou $field." }
}
if ($null -eq $diagnostic.pc.coverage) { throw 'Diagnóstico não informou cobertura de hardware.' }
if ($preview.level -ne 'extreme') { throw 'A simulação não registrou o nível solicitado.' }
$expected = if ($diagnostic.pc.coverage.safeOnly) { 'safe' } else { 'extreme' }
if ($preview.effectiveLevel -ne $expected) { throw "Nível efetivo inesperado: $($preview.effectiveLevel)." }
if (@($diagnostic.pc.gpus | Where-Object { $_.isIntegrated -and $_.pcie }).Count -ne 0) {
    throw 'Diagnóstico registrou PCIe em uma GPU integrada.'
}
if ($metrics.coverage.total -ne 142 -or $metrics.coverage.native -lt 116) {
    throw 'O inventário precisa de 142 métricas e pelo menos 116 native.'
}
Write-Host "F28: níveis e classificação verificados. Métricas native: $($metrics.coverage.native)/142."
