[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$deployDirectory = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\deploy'))
$envFile = Join-Path $deployDirectory '.env'
$composeFile = Join-Path $deployDirectory 'compose.yaml'

if (-not $PSCmdlet.ShouldProcess('NOVAIS beta server', 'Create an encrypted backup and stop its Compose project')) {
    return
}
if (-not (Test-Path -LiteralPath $envFile -PathType Leaf)) {
    throw "Private deployment settings are missing: $envFile"
}

& (Join-Path $PSScriptRoot 'backup-now.ps1')
$output = @(& docker compose --env-file $envFile --file $composeFile down 2>&1)
$exitCode = $LASTEXITCODE
if ($output.Count -gt 0) {
    $output | ForEach-Object { Write-Output $_ }
}
if ($exitCode -ne 0) {
    throw "Docker Compose stop exited with ${exitCode}. Database volumes were kept."
}
