$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$scriptPath = Join-Path $root 'scripts/lab-ingest.ps1'
$fixturePath = Join-Path $root 'tests/NovaisBoost.Tests/Fixtures/run-report.json'
$tempRoot = Join-Path ([IO.Path]::GetTempPath()) ('novais-beta-ingest-' + [guid]::NewGuid().ToString('N'))
$reportsRoot = Join-Path $tempRoot 'beta-private-source'
$validRoot = Join-Path $tempRoot 'single-valid-source'
$labRoot = Join-Path $tempRoot 'lab'
$catalogRoot = Join-Path $tempRoot 'catalog'
$decisionPath = Join-Path $tempRoot 'DECISOES.md'
$evidencePath = Join-Path $tempRoot 'audit-evidence.json'
$null = New-Item -ItemType Directory -Path $reportsRoot, $validRoot, $labRoot, $catalogRoot -Force

function Assert-True([bool] $Condition, [string] $Message) {
    if (-not $Condition) { throw $Message }
}

function Assert-Contains([string] $Text, [string] $Value, [string] $Message) {
    if (-not $Text.Contains($Value, [StringComparison]::OrdinalIgnoreCase)) { throw $Message }
}

function Write-Report($Report, [string] $Path) {
    $json = ConvertTo-Json -InputObject $Report -Depth 32
    [IO.File]::WriteAllText($Path, $json, [Text.UTF8Encoding]::new($false))
}

try {
    $valid = Get-Content -LiteralPath $fixturePath -Raw -Encoding UTF8 | ConvertFrom-Json
    Write-Report $valid (Join-Path $reportsRoot 'valid.json')

    $noConsent = Get-Content -LiteralPath $fixturePath -Raw -Encoding UTF8 | ConvertFrom-Json
    $noConsent.consent.userConsentGiven = $false
    Write-Report $noConsent (Join-Path $reportsRoot 'no-consent.json')

    $simulation = Get-Content -LiteralPath $fixturePath -Raw -Encoding UTF8 | ConvertFrom-Json
    $simulation.identification.mode = 'simulation'
    Write-Report $simulation (Join-Path $reportsRoot 'simulation.json')

    $tooFewRounds = Get-Content -LiteralPath $fixturePath -Raw -Encoding UTF8 | ConvertFrom-Json
    $tooFewRounds.measurement.abTest.rounds = 2
    Write-Report $tooFewRounds (Join-Path $reportsRoot 'too-few-rounds.json')

    $missingCi = Get-Content -LiteralPath $fixturePath -Raw -Encoding UTF8 | ConvertFrom-Json
    $missingCi.measurement.abTest.gainIndexConfidenceInterval = $null
    Write-Report $missingCi (Join-Path $reportsRoot 'missing-ci.json')

    $unverified = Get-Content -LiteralPath $fixturePath -Raw -Encoding UTF8 | ConvertFrom-Json
    $unverified.tweakResults[0].outcome.values[0].verified = $false
    Write-Report $unverified (Join-Path $reportsRoot 'unverified.json')

    $forbidden = Get-Content -LiteralPath $fixturePath -Raw -Encoding UTF8 | ConvertFrom-Json
    $forbidden | Add-Member -NotePropertyName serialNumber -NotePropertyValue 'FAKE-SERIAL'
    Write-Report $forbidden (Join-Path $reportsRoot 'forbidden-personal-key.json')

    $validateOutput = (& $scriptPath -BetaReportsRoot $reportsRoot -LabRoot $labRoot -EvidencePath $evidencePath `
        -TweaksRoot $catalogRoot -DecisionPath $decisionPath -ValidateOnly 2>&1 | Out-String)
    Assert-Contains $validateOutput '1 aceito(s); 6 rejeitado(s)' 'ValidateOnly did not report beta accepted and rejected counts.'
    Assert-Contains $validateOutput 'ValidateOnly: nenhum catálogo ou audit-evidence foi alterado.' 'ValidateOnly completion was not reported.'
    Assert-True (-not (Test-Path -LiteralPath $evidencePath)) 'ValidateOnly wrote audit-evidence.json.'
    Assert-True (@(Get-ChildItem -LiteralPath $catalogRoot -Force).Count -eq 0) 'ValidateOnly changed the tweak catalog.'

    Write-Report $valid (Join-Path $validRoot 'report.json')
    $priorEvidence = [ordered]@{
        betaP03Evidence = [ordered]@{
            acceptedReports = @([ordered]@{
                sha256 = 'AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA'
                createdAt = '2026-12-05T12:00:00Z'
                rounds = 3
                tweakIds = @('game-mode')
                gainIndex = 0.02
                ci95Lower = 0.01
                ci95Upper = 0.03
                installationId = 'leak-installation-id'
                pcName = 'leak-pc-name'
                sourcePath = 'leak-beta-source-path'
                comment = 'leak-private-comment'
            })
        }
    }
    [IO.File]::WriteAllText($evidencePath, (ConvertTo-Json -InputObject $priorEvidence -Depth 16), [Text.UTF8Encoding]::new($false))
    $ingestOutput = (& $scriptPath -BetaReportsRoot $validRoot -LabRoot $labRoot -EvidencePath $evidencePath `
        -TweaksRoot $catalogRoot -DecisionPath $decisionPath 2>&1 | Out-String)
    Assert-Contains $ingestOutput '1 aceito(s); 0 rejeitado(s)' 'A valid beta A/B report was not accepted.'
    Assert-True (Test-Path -LiteralPath $evidencePath -PathType Leaf) 'Accepted beta metadata was not written to audit-evidence.json.'

    $evidenceText = Get-Content -LiteralPath $evidencePath -Raw -Encoding UTF8
    $evidence = $evidenceText | ConvertFrom-Json
    $beta = $evidence.betaP03Evidence
    Assert-True ($beta.acceptedCount -eq 2 -and @($beta.acceptedReports).Count -eq 2) 'Accepted beta report history was not recorded.'
    Assert-True ($beta.rejectedCount -eq 0) 'Unexpected beta rejection count was recorded.'
    $expectedHash = (Get-FileHash -LiteralPath (Join-Path $validRoot 'report.json') -Algorithm SHA256).Hash
    $entry = @($beta.acceptedReports | Where-Object sha256 -eq $expectedHash)[0]
    Assert-True ($entry.sha256 -match '^[A-Fa-f0-9]{64}$') 'The source hash is missing or invalid.'
    Assert-True ($entry.createdAt -and $entry.rounds -eq 5 -and $entry.gainIndex -eq 0.05) 'A/B summary metadata is incomplete.'
    Assert-True ($entry.ci95Lower -eq 0.01 -and $entry.ci95Upper -eq 0.09) 'The 95% confidence interval was not recorded.'
    Assert-True (@($entry.tweakIds) -contains 'game-mode') 'The tweak ID list was not recorded.'
    Assert-True (-not $evidence.labEvidence.PSObject.Properties['P-03']) 'Beta evidence incorrectly marked the full lab P-03 kit as validated.'
    Assert-True (-not $evidenceText.Contains('11111111-2222-3333-4444-555555555555')) 'The installation ID was persisted.'
    Assert-True (-not $evidenceText.Contains('Teste') -and -not $evidenceText.Contains('Melhorou.')) 'The PC name or tester comment was persisted.'
    Assert-True (-not $evidenceText.Contains($validRoot) -and -not $evidenceText.Contains('leak-beta-source-path')) 'A beta source folder path was persisted.'
    Assert-True (-not $evidenceText.Contains('leak-installation-id') -and -not $evidenceText.Contains('leak-pc-name') -and
        -not $evidenceText.Contains('leak-private-comment')) 'Personal fields from previous beta metadata were copied.'
    $expectedFieldNames = @('ci95Lower', 'ci95Upper', 'createdAt', 'gainIndex', 'rounds', 'sha256', 'tweakIds') | Sort-Object
    foreach ($reportEntry in @($beta.acceptedReports)) {
        $fieldNames = @($reportEntry.PSObject.Properties.Name | Sort-Object)
        Assert-True (($fieldNames -join ',') -ceq ($expectedFieldNames -join ',')) 'Unexpected beta fields were persisted.'
    }

    Write-Output 'Beta lab-ingest tests passed (A/B acceptance, consent, simulation, rounds, CI, readback, personal keys, metadata privacy, P-03 separation, and ValidateOnly).'
}
finally {
    $resolvedTemp = [IO.Path]::GetFullPath($tempRoot)
    $resolvedTempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([char]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if ($resolvedTemp.StartsWith($resolvedTempRoot, [StringComparison]::OrdinalIgnoreCase) -and
        (Test-Path -LiteralPath $resolvedTemp -PathType Container)) {
        Remove-Item -LiteralPath $resolvedTemp -Recurse -Force
    }
}
