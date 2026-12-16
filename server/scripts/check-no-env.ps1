$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$trackedEnvironmentFiles = @(
    git -C $repoRoot ls-files | Where-Object { [IO.Path]::GetFileName($_) -eq '.env' }
)
if ($LASTEXITCODE -ne 0) {
    throw 'git ls-files failed while checking tracked environment files.'
}
if ($trackedEnvironmentFiles.Count -gt 0) {
    throw "Real .env files must not be tracked: $($trackedEnvironmentFiles -join ', ')"
}

Write-Output 'No tracked .env file found.'
