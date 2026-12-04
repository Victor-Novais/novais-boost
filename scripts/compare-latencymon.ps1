[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)] [string] $NovaisCsv,
    [Parameter(Mandatory)] [string] $LatencyMonCsv,
    [string] $OutputCsv
)

$ErrorActionPreference = 'Stop'
$invariant = [Globalization.CultureInfo]::InvariantCulture

function Read-Maximums([string] $Path) {
    $results = @{}
    foreach ($row in Import-Csv -LiteralPath $Path) {
        $maximum = 0.0
        $driver = ([string] $row.driver).Trim()
        if (!$driver -or ![double]::TryParse($row.max_us, [Globalization.NumberStyles]::Float, $invariant, [ref] $maximum) -or
            ![double]::IsFinite($maximum) -or $maximum -lt 0 -or $results.ContainsKey($driver)) {
            throw "Linha inválida ou driver repetido em $Path. Use driver,max_us e ponto decimal."
        }
        $results.Add($driver, $maximum)
    }
    if ($results.Count -eq 0) { throw "Nenhuma amostra em $Path." }
    return $results
}

$novais = Read-Maximums $NovaisCsv
$reference = Read-Maximums $LatencyMonCsv
$drivers = @($novais.Keys) + @($reference.Keys) | Sort-Object -Unique
$comparison = foreach ($driver in $drivers) {
    $observed = $novais[$driver]
    $expected = $reference[$driver]
    $difference = $null
    if ($null -ne $observed -and $expected -gt 0) {
        $difference = 100 * [Math]::Abs($observed - $expected) / $expected
    }
    [pscustomobject]@{
        driver = $driver
        novais_us = $observed
        latencymon_us = $expected
        difference_percent = $difference
        within_10_percent = if ($null -ne $difference) { $difference -le 10 } else { $null }
    }
}
if ($OutputCsv -and $PSCmdlet.ShouldProcess($OutputCsv, 'Salvar comparação DPC/ISR')) {
    $comparison | Export-Csv -LiteralPath $OutputCsv -NoTypeInformation
}
$comparison
