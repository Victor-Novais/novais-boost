function Read-ServerFieldExport {
    [CmdletBinding()]
    param([Parameter(Mandatory)][string] $Path)

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "A exportação de campo não foi encontrada: $Path"
    }
    $file = Get-Item -LiteralPath $Path
    if ($file.Length -gt 1MB) { throw 'A exportação de campo excede 1 MiB.' }
    try { $export = Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json -ErrorAction Stop }
    catch { throw 'A exportação de campo não contém JSON válido.' }

    $exportedAt = [datetimeoffset]::MinValue
    $openCount = 0
    if ($export.schemaVersion -ne 1 -or $export.source -cne 'novais-server-field-audit' -or
        -not [datetimeoffset]::TryParse([string]$export.exportedAtUtc, [Globalization.CultureInfo]::InvariantCulture,
            [Globalization.DateTimeStyles]::RoundtripKind, [ref]$exportedAt) -or
        -not [int]::TryParse([string]$export.openFindingCount, [ref]$openCount) -or $openCount -lt 0 -or
        $null -eq $export.findings) {
        throw 'A exportação não corresponde ao esquema de evidência de campo v1.'
    }

    $counts = [Collections.Generic.List[object]]::new()
    $total = 0
    foreach ($finding in @($export.findings)) {
        $count = 0
        if ([string]$finding.kind -notmatch '^[a-z0-9_]{1,80}$' -or
            [string]$finding.severity -notin @('high', 'medium', 'low') -or
            -not [int]::TryParse([string]$finding.count, [ref]$count) -or $count -lt 1) {
            throw 'A exportação contém uma contagem de achado inválida.'
        }
        $total += $count
        $counts.Add([ordered]@{ kind = [string]$finding.kind; severity = [string]$finding.severity; count = $count })
    }
    if ($total -ne $openCount) { throw 'A soma dos achados não corresponde ao total informado.' }

    return [ordered]@{
        schemaVersion = 1
        source = 'server-field'
        exportedAtUtc = $exportedAt.ToUniversalTime().ToString('o')
        sourceSha256 = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
        openFindingCount = $openCount
        findings = @($counts | Sort-Object kind, severity)
    }
}

function Test-ServerFieldEvidenceRecord {
    [CmdletBinding()]
    param([AllowNull()] $Record)
    if (-not $Record -or $Record.source -cne 'server-field' -or $Record.schemaVersion -ne 1 -or
        [string]$Record.sourceSha256 -notmatch '^[a-f0-9]{64}$') { return $false }
    $timestamp = [datetimeoffset]::MinValue
    $count = 0
    if (-not [datetimeoffset]::TryParse([string]$Record.exportedAtUtc, [Globalization.CultureInfo]::InvariantCulture,
            [Globalization.DateTimeStyles]::RoundtripKind, [ref]$timestamp) -or
        -not [int]::TryParse([string]$Record.openFindingCount, [ref]$count) -or $count -lt 0) { return $false }
    $sum = 0
    foreach ($finding in @($Record.findings)) {
        $amount = 0
        if ([string]$finding.kind -notmatch '^[a-z0-9_]{1,80}$' -or
            [string]$finding.severity -notin @('high', 'medium', 'low') -or
            -not [int]::TryParse([string]$finding.count, [ref]$amount) -or $amount -lt 1) { return $false }
        $sum += $amount
    }
    return $sum -eq $count
}

Export-ModuleMember -Function Read-ServerFieldExport, Test-ServerFieldEvidenceRecord
