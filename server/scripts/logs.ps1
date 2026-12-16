[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Low')]
param(
    [ValidateSet('api', 'web', 'postgres', 'cloudflared', 'tailscale')][string] $Service = 'api',
    [ValidateRange(1, 10000)][int] $Tail = 100,
    [switch] $Follow,
    [ValidateSet('cloudflare', 'tailscale')][string] $Profile = 'cloudflare'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'operations.common.ps1')

$action = if ($Follow) { "Follow the last $Tail lines" } else { "Show the last $Tail lines" }
if (-not $PSCmdlet.ShouldProcess("NOVAIS beta service '$Service'", $action)) {
    return
}

$deployDirectory = [IO.Path]::GetFullPath((Join-Path (Join-Path $PSScriptRoot '..') 'deploy'))
$envFile = Join-Path $deployDirectory '.env'
$composeFile = Join-Path $deployDirectory 'compose.yaml'
if (-not (Test-Path -LiteralPath $envFile -PathType Leaf)) {
    throw "Private deployment settings are missing: $envFile"
}
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker CLI is required to read server logs.'
}

$values = Get-NovaisDeploymentValues -Path $envFile
Assert-NovaisDeploymentEnvironment -Values $values -Profile $Profile
$composeBase = Get-NovaisComposeBase -EnvFile $envFile -ComposeFile $composeFile -Profile $Profile
$arguments = @($composeBase) + @('logs', '--tail', $Tail.ToString([Globalization.CultureInfo]::InvariantCulture))
if ($Follow) { $arguments += '-f' }
$arguments += $Service
$lines = Invoke-NovaisCompose -Arguments $arguments
$lines | ForEach-Object { Write-Output $_ }
