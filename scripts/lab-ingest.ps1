#requires -Version 5.1
<#
.SYNOPSIS
    Valida os resultados em lab/, consolida evidências e promove somente medições aprovadas.
.DESCRIPTION
    Resultados pendentes, malformados ou com N insuficiente, IC que cruza zero ou qualquer rodada pior não promovem
    ajustes. Antes de editar catálogo ou audit-evidence, grava uma cópia íntegra dos arquivos alterados.
#>
[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [string] $LabRoot,
    [string] $EvidencePath,
    [string] $TweaksRoot,
    [switch] $ValidateOnly
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $LabRoot) { $LabRoot = Join-Path $root 'lab' }
if (-not $EvidencePath) { $EvidencePath = Join-Path $root 'docs/audit-evidence.json' }
if (-not $TweaksRoot) { $TweaksRoot = Join-Path $root 'data/tweaks' }
$modulePath = Join-Path $PSScriptRoot 'LabEvidence.psm1'
Import-Module -Name $modulePath -Force

$accepted = [Collections.Generic.List[object]]::new()
$rejected = [Collections.Generic.List[object]]::new()
foreach ($file in Get-LabResultFiles -LabRoot $LabRoot) {
    try {
        $result = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json -ErrorAction Stop
        $validation = Test-LabResult $result
        if ($validation.Valid) {
            $accepted.Add([pscustomobject]@{ path = [IO.Path]::GetFullPath($file.FullName); sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash; evidenceId = $validation.EvidenceId; createdAt = $result.createdAt; result = $result })
        }
        else { $rejected.Add([ordered]@{ path = [IO.Path]::GetFullPath($file.FullName); evidenceId = $validation.EvidenceId; reason = $validation.Reason }) }
    }
    catch { $rejected.Add([ordered]@{ path = [IO.Path]::GetFullPath($file.FullName); evidenceId = $null; reason = "JSON/schema inválido: $($_.Exception.Message)" }) }
}

$promotions = [Collections.Generic.List[object]]::new()
$outcomes = [Collections.Generic.List[object]]::new()
$catalogFiles = @(Get-ChildItem -LiteralPath $TweaksRoot -Filter '*.json' -File -Recurse | Where-Object Name -ne 'tweak.schema.json')
foreach ($acceptedResult in $accepted) {
    foreach ($tweakResult in @($acceptedResult.result.tweakResults)) {
        $quality = Test-TweakResults @($tweakResult) -RequirePromotionQuality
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
        if ($reason) {
            $outcomes.Add([pscustomobject]@{ tweakId = $tweakResult.tweakId; source = $acceptedResult.path; promoted = $false; reason = $reason; classes = @($tweakResult.classes) })
            continue
        }
        if ($catalog.Tweak.evidence -ne 'measured') {
            $promotions.Add([pscustomobject]@{ tweakId = $tweakResult.tweakId; path = $catalog.Path; classes = @($tweakResult.classes); sourceResult = $acceptedResult.path; sourceSha256 = $acceptedResult.sha256 })
        }
        $outcomes.Add([pscustomobject]@{ tweakId = $tweakResult.tweakId; source = $acceptedResult.path; promoted = $true; reason = $null; classes = @($tweakResult.classes) })
    }
}
$promotions = @($promotions | Group-Object tweakId | ForEach-Object { $_.Group | Select-Object -Last 1 })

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
$evidenceMap['labIngest'] = [ordered]@{ scannedAt = [datetimeoffset]::UtcNow.ToString('o'); labRoot = [IO.Path]::GetFullPath($LabRoot); accepted = $accepted.Count; rejected = $rejected.Count; promoted = $promotions.Count; rejectedFiles = @($rejected); tweakOutcomes = @($outcomes) }
$evidenceJson = $evidenceMap | ConvertTo-Json -Depth 24

Write-Output "Resultados aceitos: $($accepted.Count); rejeitados: $($rejected.Count); ajustes elegíveis a promoção: $($promotions.Count)."
foreach ($item in $rejected) { Write-Warning "$($item.path): $($item.reason)" }
foreach ($item in $outcomes | Where-Object { -not $_.promoted }) { Write-Warning "$($item.tweakId): $($item.reason)" }
if ($ValidateOnly) { Write-Output 'ValidateOnly: nenhum catálogo ou audit-evidence foi alterado.'; return }
if (-not $PSCmdlet.ShouldProcess($EvidencePath, 'atualizar audit-evidence e promover apenas resultados aprovados')) { return }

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
    $null = New-Item -ItemType Directory -Path (Split-Path $EvidencePath -Parent) -Force
    $temporary = $EvidencePath + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
    try { $evidenceJson | Set-Content -LiteralPath $temporary -Encoding UTF8; Move-Item -LiteralPath $temporary -Destination $EvidencePath -Force }
    finally { if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force } }
}
catch {
    throw "Ingest interrompido. Cópias anteriores às mudanças ficam em '$backupDirectory'. $($_.Exception.Message)"
}
Write-Output "Ingest concluído. Backup prévio: $backupDirectory"
