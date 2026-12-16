[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param([ValidateSet('cloudflare', 'tailscale')][string] $Profile = 'cloudflare')

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'operations.common.ps1')

$deployDirectory = [IO.Path]::GetFullPath((Join-Path (Join-Path $PSScriptRoot '..') 'deploy'))
$envFile = Join-Path $deployDirectory '.env'
$composeFile = Join-Path $deployDirectory 'compose.yaml'

if (-not $PSCmdlet.ShouldProcess('NOVAIS beta server', 'Create an encrypted backup and stop its Compose project')) {
    return
}
if (-not (Test-Path -LiteralPath $envFile -PathType Leaf)) {
    throw "Private deployment settings are missing: $envFile"
}
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker CLI is required to stop the beta server.'
}

$values = Get-NovaisDeploymentValues -Path $envFile
Assert-NovaisDeploymentEnvironment -Values $values
$composeBase = Get-NovaisComposeBase -EnvFile $envFile -ComposeFile $composeFile -Profile $Profile
$backupOutput = @(& (Join-Path $PSScriptRoot 'backup-now.ps1'))
$backupText = $backupOutput -join "`n"
$archiveMatch = [regex]::Match($backupText, 'Backup created:\s+/backups/(?<name>novais-[A-Za-z0-9._-]+\.dump\.age)')
if (-not $archiveMatch.Success) {
    throw 'The encrypted backup did not report a completed archive; the session remains active.'
}

$sessionOutput = Invoke-NovaisCompose -Arguments (@($composeBase) + @(
    'exec', '-T', 'api', 'novais-server', 'session', 'stop', '--backup-ok'
))
$sessionOutput | ForEach-Object { Write-Output $_ }
$null = Invoke-NovaisCompose -Arguments (@($composeBase) + @('down'))
Write-Output "Servidor desligado após backup $($archiveMatch.Groups['name'].Value). Os volumes foram preservados."
