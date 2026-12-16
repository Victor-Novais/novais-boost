$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$ingestScript = Join-Path $root 'scripts/lab-ingest.ps1'
$auditScript = Join-Path $root 'scripts/audit.ps1'
$tempRoot = Join-Path ([IO.Path]::GetTempPath()) ('novais-server-field-' + [guid]::NewGuid().ToString('N'))
$labRoot = Join-Path $tempRoot 'lab'
$betaRoot = Join-Path $tempRoot 'beta'
$tweaksRoot = Join-Path $tempRoot 'tweaks'
$evidencePath = Join-Path $tempRoot 'audit-evidence.json'
$exportPath = Join-Path $tempRoot 'audit.json'

function Assert-True([bool] $Condition, [string] $Message) {
    if (-not $Condition) { throw $Message }
}

try {
    $null = New-Item -ItemType Directory -Path $labRoot, $betaRoot, $tweaksRoot -Force
    $source = [ordered]@{
        schemaVersion = 1
        source = 'novais-server-field-audit'
        exportedAtUtc = '2026-12-16T12:00:00+00:00'
        openFindingCount = 2
        findings = @(
            [ordered]@{ kind = 'server_disk'; severity = 'high'; count = 1 },
            [ordered]@{ kind = 'tweak_failure_multi_pc'; severity = 'high'; count = 1 }
        )
        pcName = 'PRIVATE-PC-MUST-NOT-PERSIST'
        installationId = '11111111-2222-4333-8444-555555555555'
    }
    [IO.File]::WriteAllText($exportPath, (ConvertTo-Json -InputObject $source -Depth 8), [Text.UTF8Encoding]::new($false))
    $initial = [ordered]@{ labEvidence = [ordered]@{ 'P-03' = [ordered]@{ status = 'pending'; note = 'lab remains independent' } }; other = [ordered]@{ keep = $true } }
    [IO.File]::WriteAllText($evidencePath, (ConvertTo-Json -InputObject $initial -Depth 8), [Text.UTF8Encoding]::new($false))
    $before = [IO.File]::ReadAllText($evidencePath)

    $auditWithField = Join-Path $tempRoot 'audit-with-field.md'
    $auditWithoutField = Join-Path $tempRoot 'audit-without-field.md'
    & $auditScript -Quick -Output $auditWithField -EvidencePath $evidencePath -LabRoot $labRoot -ServerExportPath $exportPath | Out-Null
    & $auditScript -Quick -Output $auditWithoutField -EvidencePath $evidencePath -LabRoot $labRoot | Out-Null
    $withField = Get-Content -LiteralPath $auditWithField -Raw -Encoding UTF8
    $withoutField = Get-Content -LiteralPath $auditWithoutField -Raw -Encoding UTF8
    Assert-True ($withField.Contains('Evidência de campo do servidor') -and $withField.Contains('server_disk') -and $withField.Contains('SHA-256')) 'The field export was not included in the audit report.'
    Assert-True (-not $withField.Contains('PRIVATE-PC-MUST-NOT-PERSIST') -and -not $withField.Contains('11111111-2222-4333-8444-555555555555')) 'The audit report exposed identifiers from the export.'
    $withScore = [regex]::Match($withField, '\*\*Nota média das 26 áreas: ([^*]+)\*\*').Groups[1].Value
    $withoutScore = [regex]::Match($withoutField, '\*\*Nota média das 26 áreas: ([^*]+)\*\*').Groups[1].Value
    Assert-True ($withScore -and $withScore -ceq $withoutScore) 'Field evidence changed the lab-based audit score.'

    $validateOutput = (& $ingestScript -LabRoot $labRoot -BetaReportsRoot $betaRoot -EvidencePath $evidencePath `
        -TweaksRoot $tweaksRoot -DecisionPath (Join-Path $tempRoot 'DECISOES.md') -ServerExportPath $exportPath -ValidateOnly 2>&1 | Out-String)
    Assert-True ($validateOutput.Contains('Evidência de campo validada: 2 achado(s)')) 'ValidateOnly did not validate the export.'
    Assert-True ([IO.File]::ReadAllText($evidencePath) -ceq $before) 'ValidateOnly changed audit-evidence.json.'

    & $ingestScript -LabRoot $labRoot -BetaReportsRoot $betaRoot -EvidencePath $evidencePath `
        -TweaksRoot $tweaksRoot -DecisionPath (Join-Path $tempRoot 'DECISOES.md') -ServerExportPath $exportPath -Confirm:$false | Out-Null
    $storedText = Get-Content -LiteralPath $evidencePath -Raw -Encoding UTF8
    $stored = $storedText | ConvertFrom-Json
    Assert-True ($stored.fieldEvidence.source -eq 'server-field' -and $stored.fieldEvidence.openFindingCount -eq 2) 'Field evidence was not stored separately.'
    Assert-True ($stored.labEvidence.'P-03'.status -eq 'pending' -and $stored.other.keep) 'Existing lab or unrelated evidence was changed.'
    Assert-True (-not $storedText.Contains('PRIVATE-PC-MUST-NOT-PERSIST') -and -not $storedText.Contains('11111111-2222-4333-8444-555555555555')) 'Identifiers from the export were persisted.'
    Assert-True (-not $stored.labEvidence.'P-03'.status.Equals('validated') -and @($stored.measuredTweaks).Count -eq 0) 'Server evidence promoted lab evidence or an adjustment.'
    $auditFromEvidence = Join-Path $tempRoot 'audit-from-evidence.md'
    & $auditScript -Quick -Output $auditFromEvidence -EvidencePath $evidencePath -LabRoot $labRoot | Out-Null
    $storedAudit = Get-Content -LiteralPath $auditFromEvidence -Raw -Encoding UTF8
    Assert-True ($storedAudit.Contains('server_disk') -and -not $storedAudit.Contains('PRIVATE-PC-MUST-NOT-PERSIST')) 'audit.ps1 did not read the stored, redacted field evidence.'

    $invalidPath = Join-Path $tempRoot 'invalid.json'
    [IO.File]::WriteAllText($invalidPath, '{"schemaVersion":1,"source":"unexpected","exportedAtUtc":"bad","openFindingCount":1,"findings":[]}', [Text.UTF8Encoding]::new($false))
    $rejected = $false
    try { & $ingestScript -LabRoot $labRoot -BetaReportsRoot $betaRoot -EvidencePath $evidencePath -TweaksRoot $tweaksRoot -DecisionPath (Join-Path $tempRoot 'DECISOES.md') -ServerExportPath $invalidPath -ValidateOnly | Out-Null }
    catch { $rejected = $true }
    Assert-True $rejected 'An invalid field export was accepted.'

    Write-Output 'Server field evidence tests passed (schema, hash, privacy, audit reporting, ValidateOnly, lab separation, and no promotion).'
}
finally {
    $resolvedTemp = [IO.Path]::GetFullPath($tempRoot)
    $resolvedTempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([char]::DirectorySeparatorChar) + [char]::DirectorySeparatorChar
    if ($resolvedTemp.StartsWith($resolvedTempRoot, [StringComparison]::OrdinalIgnoreCase) -and
        (Test-Path -LiteralPath $resolvedTemp -PathType Container)) {
        Remove-Item -LiteralPath $resolvedTemp -Recurse -Force
    }
}
