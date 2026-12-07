#requires -Version 5.1
<#
.SYNOPSIS
    Valida os resultados em lab/, consolida evidências, promove medições aprovadas e retira do nível ajustes com rodada pior.
.DESCRIPTION
    Resultados pendentes, malformados ou com N insuficiente, IC que cruza zero ou qualquer rodada pior não promovem
    ajustes. Antes de editar catálogo ou audit-evidence, grava uma cópia íntegra dos arquivos alterados.
#>
[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [string] $LabRoot,
    [string] $EvidencePath,
    [string] $TweaksRoot,
    [string] $DecisionPath,
    [switch] $ValidateOnly
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $LabRoot) { $LabRoot = Join-Path $root 'lab' }
if (-not $EvidencePath) { $EvidencePath = Join-Path $root 'docs/audit-evidence.json' }
if (-not $TweaksRoot) { $TweaksRoot = Join-Path $root 'data/tweaks' }
if (-not $DecisionPath) { $DecisionPath = Join-Path $root 'docs/DECISOES.md' }
$modulePath = Join-Path $PSScriptRoot 'LabEvidence.psm1'
Import-Module -Name $modulePath -Force

$accepted = [Collections.Generic.List[object]]::new()
$rejected = [Collections.Generic.List[object]]::new()
foreach ($file in Get-LabResultFiles -LabRoot $LabRoot) {
    try {
        $result = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json -ErrorAction Stop
        $validation = Test-LabResult $result
        if ($validation.Valid -and $validation.EvidenceId -eq 'P-01') {
            $applicationTestValidation = Test-ApplicationTestEvidence -Result $result -ResultPath $file.FullName -LabRoot $LabRoot
            if (-not $applicationTestValidation.Valid) {
                $validation.Valid = $false
                $validation.Reason = $applicationTestValidation.Reason
            }
        }
        if ($validation.Valid) {
            $accepted.Add([pscustomobject]@{ path = [IO.Path]::GetFullPath($file.FullName); sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash; evidenceId = $validation.EvidenceId; createdAt = $result.createdAt; result = $result })
        }
        else { $rejected.Add([ordered]@{ path = [IO.Path]::GetFullPath($file.FullName); evidenceId = $validation.EvidenceId; reason = $validation.Reason }) }
    }
    catch { $rejected.Add([ordered]@{ path = [IO.Path]::GetFullPath($file.FullName); evidenceId = $null; reason = "JSON/schema inválido: $($_.Exception.Message)" }) }
}

$applicationTestRuns = [Collections.Generic.List[object]]::new()
$applicationTestRejected = [Collections.Generic.List[object]]::new()
foreach ($file in Get-LabResultFiles -LabRoot $LabRoot) {
    try {
        $result = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json -ErrorAction Stop
        $validation = Test-ApplicationTestEvidence -Result $result -ResultPath $file.FullName -LabRoot $LabRoot
        if ($validation.Valid) {
            $labRootFull = [IO.Path]::GetFullPath($LabRoot).TrimEnd([char]'\')
            $relativeResult = [IO.Path]::GetFullPath($file.FullName).Substring($labRootFull.Length).TrimStart([char]'\', [char]'/')
            $applicationTestRuns.Add([ordered]@{
                path = $relativeResult
                sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
                createdAt = $result.createdAt
                totalAdjustments = [int]$validation.TotalAdjustments
                individualResultsKnown = [int]$validation.IndividualResultsKnown
                individuallyRevertedClean = [int]$validation.IndividuallyRevertedClean
            })
        }
        elseif ($result.evidenceId -eq 'P-01' -or $null -ne $result.applicationTest) {
            $labRootFull = [IO.Path]::GetFullPath($LabRoot).TrimEnd([char[]]@('\', '/'))
            $relativeResult = [IO.Path]::GetFullPath($file.FullName).Substring($labRootFull.Length).TrimStart([char[]]@('\', '/'))
            $applicationTestRejected.Add([ordered]@{ path = $relativeResult; reason = $validation.Reason })
        }
    }
    catch {
        $labRootFull = [IO.Path]::GetFullPath($LabRoot).TrimEnd([char[]]@('\', '/'))
        $relativeResult = [IO.Path]::GetFullPath($file.FullName).Substring($labRootFull.Length).TrimStart([char[]]@('\', '/'))
        $applicationTestRejected.Add([ordered]@{ path = $relativeResult; reason = "JSON/schema inválido: $($_.Exception.Message)" })
    }
}
$applicationTestTotal = [int](($applicationTestRuns | ForEach-Object { $_.totalAdjustments } | Measure-Object -Sum).Sum)
$applicationTestKnown = [int](($applicationTestRuns | ForEach-Object { $_.individualResultsKnown } | Measure-Object -Sum).Sum)
$applicationTestClean = [int](($applicationTestRuns | ForEach-Object { $_.individuallyRevertedClean } | Measure-Object -Sum).Sum)
$applicationTestEvidence = [ordered]@{
    validRuns = $applicationTestRuns.Count
    totalAdjustments = $applicationTestTotal
    individualResultsKnown = $applicationTestKnown
    individuallyRevertedClean = $applicationTestClean
    results = @($applicationTestRuns)
    rejectedRuns = @($applicationTestRejected)
}
$areaEvidence = [ordered]@{
    A11 = [ordered]@{ vmApplicationTestRuns = $applicationTestRuns.Count; totalAdjustments = $applicationTestTotal; resultsKnown = $applicationTestKnown; revertedClean = $applicationTestClean }
    A13 = [ordered]@{ vmApplicationTestRuns = $applicationTestRuns.Count; physicalPcRuns = 0; scope = 'VM application test only; three physical PCs remain pending' }
}

$promotions = [Collections.Generic.List[object]]::new()
$demotions = [Collections.Generic.List[object]]::new()
$outcomes = [Collections.Generic.List[object]]::new()
$catalogFiles = @(Get-ChildItem -LiteralPath $TweaksRoot -Filter '*.json' -File -Recurse | Where-Object Name -ne 'tweak.schema.json')
foreach ($acceptedResult in $accepted) {
    foreach ($tweakResult in @($acceptedResult.result.tweakResults)) {
        $quality = Test-TweakResults @($tweakResult) -RequirePromotionQuality
        $worseClasses = @($tweakResult.classes | Where-Object { [int]$_.worseRounds -gt 0 })
        $catalog = $null
        foreach ($file in $catalogFiles) {
            try {
                $candidate = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json -ErrorAction Stop
                if ($candidate.id -eq $tweakResult.tweakId) { $catalog = [pscustomobject]@{ Path = $file.FullName; Tweak = $candidate }; break }
            }
            catch { }
        }
        $reason = if (-not $quality.Valid) { $quality.Reason }
                  elseif ($null -eq $catalog) { 'ID não encontrado no catálogo de ajustes.' }
                  elseif ([string]$catalog.Tweak.source -notmatch '^https://[^\s]+$') { 'Ajuste sem fonte oficial preservada no catálogo.' }
                  else { $null }
        if ($worseClasses.Count -and $catalog) {
            $demotions.Add([pscustomobject]@{
                tweakId = $tweakResult.tweakId
                path = $catalog.Path
                classes = @($worseClasses | ForEach-Object { $_.classId })
                sourceResult = $acceptedResult.path
                sourceSha256 = $acceptedResult.sha256.ToLowerInvariant()
            })
        }
        if ($reason) {
            $outcomes.Add([pscustomobject]@{ tweakId = $tweakResult.tweakId; source = $acceptedResult.path; promoted = $false; individualOnly = [bool]($worseClasses.Count -and $catalog); reason = $reason; classes = @($tweakResult.classes) })
            continue
        }
        if ($catalog.Tweak.evidence -ne 'measured') {
            $promotions.Add([pscustomobject]@{ tweakId = $tweakResult.tweakId; path = $catalog.Path; classes = @($tweakResult.classes); sourceResult = $acceptedResult.path; sourceSha256 = $acceptedResult.sha256 })
        }
        $outcomes.Add([pscustomobject]@{ tweakId = $tweakResult.tweakId; source = $acceptedResult.path; promoted = $true; reason = $null; classes = @($tweakResult.classes) })
    }
}
$promotions = @($promotions | Group-Object tweakId | ForEach-Object { $_.Group | Select-Object -Last 1 })
$demotions = @($demotions | Group-Object { "$($_.sourceSha256):$($_.tweakId)" } | ForEach-Object {
    $latest = $_.Group | Select-Object -Last 1
    [pscustomobject]@{
        tweakId = $latest.tweakId
        path = $latest.path
        classes = @($_.Group | ForEach-Object { $_.classes } | Sort-Object -Unique)
        sourceResult = $latest.sourceResult
        sourceSha256 = $latest.sourceSha256
    }
})
$demotedTweakIds = @($demotions | Select-Object -ExpandProperty tweakId -Unique)
$promotions = @($promotions | Where-Object { $_.tweakId -notin $demotedTweakIds })
foreach ($outcome in $outcomes | Where-Object { $_.promoted -and $_.tweakId -in $demotedTweakIds }) {
    $outcome.promoted = $false
    if ($outcome.PSObject.Properties['individualOnly']) { $outcome.individualOnly = $true }
    else { $outcome | Add-Member -NotePropertyName individualOnly -NotePropertyValue $true }
    $outcome.reason = 'Outro resultado válido do mesmo ajuste teve rodada pior em uma classe.'
}

$existingEvidence = if (Test-Path -LiteralPath $EvidencePath -PathType Leaf) {
    Get-Content -LiteralPath $EvidencePath -Raw -Encoding UTF8 | ConvertFrom-Json -ErrorAction Stop
}
else { [pscustomobject]@{} }
$evidenceMap = [ordered]@{}
foreach ($property in $existingEvidence.PSObject.Properties) { $evidenceMap[$property.Name] = $property.Value }
$labEvidence = [ordered]@{}
if ($existingEvidence.labEvidence) { foreach ($property in $existingEvidence.labEvidence.PSObject.Properties) { $labEvidence[$property.Name] = $property.Value } }
foreach ($group in $accepted | Group-Object evidenceId) {
    $labRootFull = [IO.Path]::GetFullPath($LabRoot).TrimEnd([char]'\')
    $history = [Collections.Generic.List[object]]::new()
    $previous = $labEvidence[$group.Name]
    if ($previous -and @($previous.results).Count) { foreach ($entry in $previous.results) { $history.Add($entry) } }
    elseif ($previous -and $previous.path) { $history.Add([ordered]@{ path = $previous.path; sha256 = $previous.sha256; createdAt = $previous.createdAt }) }
    foreach ($item in $group.Group) {
        $relativeResult = $item.path.Substring($labRootFull.Length).TrimStart([char]'\', [char]'/')
        if (-not @($history | Where-Object sha256 -eq $item.sha256).Count) {
            $history.Add([pscustomobject]@{ path = $relativeResult; sha256 = $item.sha256; createdAt = $item.createdAt })
        }
    }
    $orderedHistory = @($history | Sort-Object { [datetimeoffset]::Parse($_.createdAt) })
    $latest = $orderedHistory[-1]
    $labEvidence[$group.Name] = [ordered]@{ status = 'validated'; path = $latest.path; sha256 = $latest.sha256; createdAt = $latest.createdAt; results = $orderedHistory; schemaVersion = 1 }
}
$evidenceMap['labEvidence'] = $labEvidence
$measuredMap = [ordered]@{}
foreach ($measured in @($existingEvidence.measuredTweaks)) { if ($measured.tweakId) { $measuredMap[$measured.tweakId] = $measured } }
foreach ($group in $outcomes | Where-Object promoted | Group-Object tweakId) {
    $latest = $group.Group | Select-Object -Last 1
    $measuredMap[$group.Name] = [ordered]@{ tweakId = $group.Name; status = 'measured'; classes = @($latest.classes); source = $latest.source }
}
$evidenceMap['measuredTweaks'] = @($measuredMap.Values)
$evidenceMap['labIngest'] = [ordered]@{ scannedAt = [datetimeoffset]::UtcNow.ToString('o'); labRoot = [IO.Path]::GetFullPath($LabRoot); accepted = $accepted.Count; rejected = $rejected.Count; promoted = $promotions.Count; demoted = $demotedTweakIds.Count; rejectedFiles = @($rejected); tweakOutcomes = @($outcomes); applicationTest = $applicationTestEvidence; areas = $areaEvidence }
$evidenceJson = $evidenceMap | ConvertTo-Json -Depth 24

$decisionText = if (Test-Path -LiteralPath $DecisionPath -PathType Leaf) { Get-Content -LiteralPath $DecisionPath -Raw -Encoding UTF8 } else { "# Decisões`r`n" }
$decisionChanged = $false
foreach ($demotion in $demotions) {
    $marker = "<!-- lab-demotion:$($demotion.sourceSha256):$($demotion.tweakId) -->"
    if ($decisionText.Contains($marker)) { continue }
    $labRootFull = [IO.Path]::GetFullPath($LabRoot).TrimEnd([char]'\')
    $relativeResult = $demotion.sourceResult.Substring($labRootFull.Length).TrimStart([char]'\', [char]'/') -replace '[^A-Za-z0-9._/-]', '_'
    $classes = @($demotion.classes | ForEach-Object { [regex]::Replace([string]$_, '[^A-Za-z0-9_.:-]', '_') }) -join ', '
    $decisionText = $decisionText.TrimEnd() + [Environment]::NewLine + [Environment]::NewLine +
        "### F50.2 — Ajuste retirado dos níveis após resultado pior`r`n`r`n" +
        "$($demotion.tweakId) ficou com individualOnly = true porque houve rodada pior na(s) classe(s) $classes. " +
        "Evidência: lab/$relativeResult (SHA-256 $($demotion.sourceSha256)).`r`n`r`n$marker`r`n"
    $decisionChanged = $true
}

Write-Output "Resultados aceitos: $($accepted.Count); rejeitados: $($rejected.Count); ajustes elegíveis a promoção: $($promotions.Count)."
Write-Output "Aplicação completa em VM: $($applicationTestRuns.Count) execução(ões); $applicationTestClean/$applicationTestTotal reversões limpas (A11); $($applicationTestRuns.Count) execução(ões) da parte VM contadas (A13; três PCs físicos ainda não validados)."
foreach ($item in $applicationTestRejected) { Write-Warning "Relatório de aplicação não contado ($($item.path)): $($item.reason)" }
if ($demotedTweakIds.Count) { Write-Output "Ajustes com rodada pior em alguma classe: $($demotedTweakIds.Count)." }
foreach ($item in $rejected) { Write-Warning "$($item.path): $($item.reason)" }
foreach ($item in $outcomes | Where-Object { -not $_.promoted }) { Write-Warning "$($item.tweakId): $($item.reason)" }
if ($ValidateOnly) { Write-Output 'ValidateOnly: nenhum catálogo ou audit-evidence foi alterado.'; return }
if (-not $PSCmdlet.ShouldProcess($EvidencePath, 'atualizar audit-evidence, promover resultados aprovados e retirar ajustes com rodada pior dos níveis')) { return }

$backupDirectory = Join-Path $LabRoot ('ingest-backups/' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
$null = New-Item -ItemType Directory -Path $backupDirectory -Force
try {
    if (Test-Path -LiteralPath $EvidencePath -PathType Leaf) {
        Copy-Item -LiteralPath $EvidencePath -Destination (Join-Path $backupDirectory 'audit-evidence.json')
    }
    foreach ($promotion in $promotions) {
        $catalogRoot = [IO.Path]::GetFullPath($TweaksRoot).TrimEnd([char]'\')
        $catalogPath = [IO.Path]::GetFullPath($promotion.path)
        if (-not $catalogPath.StartsWith($catalogRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
            throw "O catálogo está fora de TweaksRoot: $catalogPath"
        }
        $relative = $catalogPath.Substring($catalogRoot.Length).TrimStart([char]'\', [char]'/')
        $catalogBackup = Join-Path $backupDirectory (Join-Path 'tweaks' $relative)
        $null = New-Item -ItemType Directory -Path (Split-Path $catalogBackup -Parent) -Force
        Copy-Item -LiteralPath $promotion.path -Destination $catalogBackup
        $tweak = Get-Content -LiteralPath $promotion.path -Raw -Encoding UTF8 | ConvertFrom-Json
        $tweak.evidence = 'measured'
        $catalogTemp = $promotion.path + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
        try {
            $tweak | ConvertTo-Json -Depth 24 | Set-Content -LiteralPath $catalogTemp -Encoding UTF8
            Move-Item -LiteralPath $catalogTemp -Destination $promotion.path -Force
        }
        finally { if (Test-Path -LiteralPath $catalogTemp) { Remove-Item -LiteralPath $catalogTemp -Force } }
    }
    foreach ($group in $demotions | Group-Object tweakId) {
        $demotion = $group.Group | Select-Object -Last 1
        $catalogRoot = [IO.Path]::GetFullPath($TweaksRoot).TrimEnd([char]'\')
        $catalogPath = [IO.Path]::GetFullPath($demotion.path)
        if (-not $catalogPath.StartsWith($catalogRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
            throw "O catálogo está fora de TweaksRoot: $catalogPath"
        }
        $tweak = Get-Content -LiteralPath $catalogPath -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($tweak.individualOnly -ne $true) {
            $relative = $catalogPath.Substring($catalogRoot.Length).TrimStart([char]'\', [char]'/')
            $catalogBackup = Join-Path $backupDirectory (Join-Path 'tweaks' $relative)
            $null = New-Item -ItemType Directory -Path (Split-Path $catalogBackup -Parent) -Force
            Copy-Item -LiteralPath $catalogPath -Destination $catalogBackup
            if ($tweak.PSObject.Properties['individualOnly']) { $tweak.individualOnly = $true }
            else { $tweak | Add-Member -NotePropertyName individualOnly -NotePropertyValue $true }
            $catalogTemp = $catalogPath + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
            try {
                $tweak | ConvertTo-Json -Depth 24 | Set-Content -LiteralPath $catalogTemp -Encoding UTF8
                Move-Item -LiteralPath $catalogTemp -Destination $catalogPath -Force
            }
            finally { if (Test-Path -LiteralPath $catalogTemp) { Remove-Item -LiteralPath $catalogTemp -Force } }
        }
    }
    if ($decisionChanged) {
        $decisionParent = Split-Path -Parent $DecisionPath
        if (Test-Path -LiteralPath $DecisionPath -PathType Leaf) {
            $decisionBackup = Join-Path $backupDirectory 'DECISOES.md'
            Copy-Item -LiteralPath $DecisionPath -Destination $decisionBackup
        }
        $null = New-Item -ItemType Directory -Path $decisionParent -Force
        $decisionTemp = $DecisionPath + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
        try { $decisionText | Set-Content -LiteralPath $decisionTemp -Encoding UTF8; Move-Item -LiteralPath $decisionTemp -Destination $DecisionPath -Force }
        finally { if (Test-Path -LiteralPath $decisionTemp) { Remove-Item -LiteralPath $decisionTemp -Force } }
    }
    $null = New-Item -ItemType Directory -Path (Split-Path $EvidencePath -Parent) -Force
    $temporary = $EvidencePath + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
    try { $evidenceJson | Set-Content -LiteralPath $temporary -Encoding UTF8; Move-Item -LiteralPath $temporary -Destination $EvidencePath -Force }
    finally { if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force } }
}
catch {
    throw "Ingest interrompido. Cópias anteriores às mudanças ficam em '$backupDirectory'. $($_.Exception.Message)"
}
Write-Output "Ingest concluído. Backup prévio: $backupDirectory"
