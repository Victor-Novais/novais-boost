[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $LogPath,
    [string] $EvidencePath,
    [Parameter(Mandatory)]
    [ValidatePattern('^\d+$')]
    [string] $RunId,
    [datetimeoffset] $Date = [datetimeoffset]::UtcNow,
    [switch] $WhatIf
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
if (-not [IO.Path]::IsPathRooted($LogPath)) { $LogPath = Join-Path $root $LogPath }
if (-not $EvidencePath) { $EvidencePath = Join-Path $root "docs/audit-evidence.json" }
if (-not [IO.Path]::IsPathRooted($EvidencePath)) { $EvidencePath = Join-Path $root $EvidencePath }
if (-not (Test-Path -LiteralPath $LogPath -PathType Leaf)) { throw "Log do Stryker ausente: $LogPath" }
if (-not (Test-Path -LiteralPath $EvidencePath -PathType Leaf)) { throw "Arquivo de evidência ausente: $EvidencePath" }

$log = Get-Content -LiteralPath $LogPath -Raw -Encoding utf8
$matches = [regex]::Matches($log, '(?m)The final mutation score is (?<score>[0-9]+(?:\.[0-9]+)?)\s*%')
if ($matches.Count -eq 0) { throw "O log não contém a pontuação final do Stryker." }
$score = [double]::Parse($matches[$matches.Count - 1].Groups["score"].Value, [Globalization.CultureInfo]::InvariantCulture)
if ($score -lt 0 -or $score -gt 100) { throw "Pontuação inválida do Stryker: $score" }
if ($score -lt 83) { throw "Mutação $score% abaixo do mínimo de 83%; a evidência não foi atualizada." }

$evidence = Get-Content -LiteralPath $EvidencePath -Raw -Encoding utf8 | ConvertFrom-Json
$evidence | Add-Member -Force -NotePropertyName mutation -NotePropertyValue ([ordered]@{
    score = [math]::Round($score, 2)
    source = "GitHub Actions mutation.yml run $RunId"
    date = $Date.ToUniversalTime().ToString("yyyy-MM-dd", [Globalization.CultureInfo]::InvariantCulture)
})

if ($WhatIf) {
    Write-Output "WhatIf: mutation evidence would be set to $score% from workflow run $RunId."
    return
}

$directory = Split-Path -Parent $EvidencePath
$temporaryPath = Join-Path $directory (".audit-evidence-" + [guid]::NewGuid().ToString("N") + ".tmp")
try {
    $json = ConvertTo-Json -InputObject $evidence -Depth 32
    [IO.File]::WriteAllText($temporaryPath, $json + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
    Move-Item -LiteralPath $temporaryPath -Destination $EvidencePath -Force
}
finally {
    if (Test-Path -LiteralPath $temporaryPath) { Remove-Item -LiteralPath $temporaryPath -Force }
}

Write-Output "Updated mutation evidence to $score% from workflow run $RunId."
