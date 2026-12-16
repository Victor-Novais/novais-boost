[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [ValidateLength(1, 100)][string] $Label = 'Sessão de teste',
    [ValidateSet('cloudflare', 'tailscale')][string] $Profile = 'cloudflare',
    [ValidateRange(10, 900)][int] $HealthTimeoutSeconds = 120
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'operations.common.ps1')

if (-not $PSCmdlet.ShouldProcess("Docker Compose project 'novais'", "Start the $Profile beta server and register '$Label'")) {
    return
}

$Label = $Label.Trim()
if ([string]::IsNullOrWhiteSpace($Label)) {
    throw 'The session label must contain at least one non-whitespace character.'
}

$deployDirectory = [IO.Path]::GetFullPath((Join-Path (Join-Path $PSScriptRoot '..') 'deploy'))
$envFile = Join-Path $deployDirectory '.env'
$composeFile = Join-Path $deployDirectory 'compose.yaml'
if (-not (Test-Path -LiteralPath $envFile -PathType Leaf)) {
    throw "Private deployment settings are missing: $envFile"
}
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker CLI is required to start the beta server.'
}

$values = Get-NovaisDeploymentValues -Path $envFile
Assert-NovaisDeploymentEnvironment -Values $values -Profile $Profile
$composeBase = Get-NovaisComposeBase -EnvFile $envFile -ComposeFile $composeFile -Profile $Profile
Start-NovaisDockerDesktop -TimeoutSeconds $HealthTimeoutSeconds
$null = Invoke-NovaisCompose -Arguments (@($composeBase) + @('config', '--quiet'))
$null = Invoke-NovaisCompose -Arguments (@($composeBase) + @('up', '-d'))
Write-Output 'Contêineres iniciados; aguardando /health/ready.'
Wait-NovaisApiReady -ComposeBase $composeBase -TimeoutSeconds $HealthTimeoutSeconds
if ($Profile -eq 'tailscale') {
    Wait-NovaisTailscaleReady -ComposeBase $composeBase -Domain $values.API_DOMAIN -TimeoutSeconds $HealthTimeoutSeconds
}

$sessionOutput = Invoke-NovaisCompose -Arguments (@($composeBase) + @(
    'exec', '-T', 'api', 'novais-server', 'session', 'start', '--label', $Label
))
$sessionOutput | ForEach-Object { Write-Output $_ }

$apiDomain = $values.API_DOMAIN
$panelDomain = $values.PANEL_DOMAIN
Write-Output "API: https://$apiDomain"
if ($Profile -eq 'tailscale') {
    Write-Output "Painel (somente tailnet): https://${panelDomain}:8443"
    Write-Output 'A API fica pública pelo Tailscale Funnel; o painel exige acesso à tailnet e login com TOTP.'
}
else {
    Write-Output "Painel: https://$panelDomain"
}
