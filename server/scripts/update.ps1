[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string] $AgeIdentityPath,
    [ValidateSet('cloudflare', 'tailscale')][string] $Profile = 'cloudflare',
    [ValidateRange(10, 900)][int] $HealthTimeoutSeconds = 120
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'operations.common.ps1')

if (-not $PSCmdlet.ShouldProcess("Docker Compose project 'novais'", 'Back up, update images, and restore the prior state if readiness fails')) {
    return
}

$deployDirectory = [IO.Path]::GetFullPath((Join-Path (Join-Path $PSScriptRoot '..') 'deploy'))
$envFile = Join-Path $deployDirectory '.env'
$composeFile = Join-Path $deployDirectory 'compose.yaml'
if (-not (Test-Path -LiteralPath $envFile -PathType Leaf)) {
    throw "Private deployment settings are missing: $envFile"
}
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker CLI is required to update the beta server.'
}
if ([string]::IsNullOrWhiteSpace($AgeIdentityPath)) {
    throw 'Pass -AgeIdentityPath with the offline age identity file so a failed update can restore its encrypted database backup.'
}
$identityFile = [IO.Path]::GetFullPath($AgeIdentityPath)
if (-not (Test-Path -LiteralPath $identityFile -PathType Leaf)) {
    throw 'The offline age identity file is unavailable.'
}

$values = Get-NovaisDeploymentValues -Path $envFile
Assert-NovaisDeploymentEnvironment -Values $values -Profile $Profile
$composeBase = Get-NovaisComposeBase -EnvFile $envFile -ComposeFile $composeFile -Profile $Profile
Start-NovaisDockerDesktop -TimeoutSeconds $HealthTimeoutSeconds
$previousApiImage = Get-NovaisRunningImage -ComposeBase $composeBase -Service 'api'
$previousWebImage = Get-NovaisRunningImage -ComposeBase $composeBase -Service 'web'

$backupOutput = @(& (Join-Path $PSScriptRoot 'backup-now.ps1'))
$backupText = $backupOutput -join "`n"
$archiveMatch = [regex]::Match($backupText, 'Backup created:\s+/backups/(?<name>novais-[A-Za-z0-9._-]+\.dump\.age)')
if (-not $archiveMatch.Success) {
    throw 'The encrypted pre-update backup did not report a completed archive; images were not updated.'
}
$archiveName = $archiveMatch.Groups['name'].Value

$null = Invoke-NovaisCompose -Arguments (@($composeBase) + @('pull'))
try {
    $null = Invoke-NovaisCompose -Arguments (@($composeBase) + @('up', '-d'))
    Wait-NovaisApiReady -ComposeBase $composeBase -TimeoutSeconds $HealthTimeoutSeconds
    if ($Profile -eq 'tailscale') {
        Wait-NovaisTailscaleReady -ComposeBase $composeBase -Domain $values.API_DOMAIN -TimeoutSeconds $HealthTimeoutSeconds
    }
    Write-Output "Servidor atualizado. Backup anterior preservado: $archiveName."
    return
}
catch {
    Write-Warning 'A nova versão não ficou pronta; restaurando o banco e as imagens anteriores.'
}

$priorApiSetting = $env:SERVER_API_IMAGE
$priorWebSetting = $env:SERVER_WEB_IMAGE
try {
    $null = Invoke-NovaisCompose -Arguments (@($composeBase) + @('stop', 'api', 'web'))
    $env:SERVER_API_IMAGE = $previousApiImage
    $env:SERVER_WEB_IMAGE = $previousWebImage
    $identityMount = '{0}:/run/age/identity:ro' -f $identityFile
    $rollbackArguments = @($composeBase) + @(
        '--profile', 'backup', 'run', '--rm', '--no-deps', '--volume', $identityMount,
        'backup', 'restore', '--file', "/backups/$archiveName", '--identity', '/run/age/identity',
        '--confirm-database-replacement'
    )
    $null = Invoke-NovaisCompose -Arguments $rollbackArguments
    $null = Invoke-NovaisCompose -Arguments (@($composeBase) + @('up', '-d'))
    Wait-NovaisApiReady -ComposeBase $composeBase -TimeoutSeconds $HealthTimeoutSeconds
    if ($Profile -eq 'tailscale') {
        Wait-NovaisTailscaleReady -ComposeBase $composeBase -Domain $values.API_DOMAIN -TimeoutSeconds $HealthTimeoutSeconds
    }
}
catch {
    $failureType = $_.Exception.GetType().Name
    throw "The update failed and automatic rollback did not complete ($failureType). The database volume was preserved for recovery."
}
finally {
    if ($null -eq $priorApiSetting) { Remove-Item Env:SERVER_API_IMAGE -ErrorAction SilentlyContinue }
    else { $env:SERVER_API_IMAGE = $priorApiSetting }
    if ($null -eq $priorWebSetting) { Remove-Item Env:SERVER_WEB_IMAGE -ErrorAction SilentlyContinue }
    else { $env:SERVER_WEB_IMAGE = $priorWebSetting }
}

throw 'The update failed; the previous API and panel images and the pre-update database backup were restored.'
