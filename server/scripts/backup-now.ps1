[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$deployDirectory = [IO.Path]::GetFullPath((Join-Path (Join-Path $PSScriptRoot '..') 'deploy'))
$envFile = Join-Path $deployDirectory '.env'
$composeFile = Join-Path $deployDirectory 'compose.yaml'

if (-not $PSCmdlet.ShouldProcess('NOVAIS beta database', 'Create an encrypted backup with the backup service')) {
    return
}
if (-not (Test-Path -LiteralPath $envFile -PathType Leaf)) {
    throw "Private deployment settings are missing: $envFile"
}
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker CLI is required to run a server backup.'
}

$output = @(& docker compose --project-name novais --env-file $envFile --file $composeFile --profile backup run --rm --no-deps backup backup 2>&1)
$exitCode = $LASTEXITCODE
if ($output.Count -gt 0) {
    $output | ForEach-Object { Write-Output $_ }
}
if ($exitCode -ne 0) {
    throw "Backup service exited with ${exitCode}. The server was left running."
}
