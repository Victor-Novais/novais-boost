[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [ValidateRange(1, 10000)][int] $SeedCount = 10000,
    [switch] $NoSeed,
    [ValidateRange(1024, 65535)][int] $ApiPort = 8080
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'operations.common.ps1')

if (-not $PSCmdlet.ShouldProcess("Docker Compose project 'novais-dev'", 'Start local PostgreSQL, seed demo data, and open API and panel development processes')) {
    return
}

$repoRoot = [IO.Path]::GetFullPath((Join-Path (Join-Path $PSScriptRoot '..') '..'))
$deployDirectory = Join-Path (Join-Path $PSScriptRoot '..') 'deploy'
$envFile = Join-Path $deployDirectory '.env'
$composeFile = Join-Path $deployDirectory 'compose.dev.yaml'
if (-not (Test-Path -LiteralPath $envFile -PathType Leaf)) {
    throw "Private development database settings are missing: $envFile"
}
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker CLI is required for local development.'
}

$values = Get-NovaisDeploymentValues -Path $envFile
foreach ($key in @('POSTGRES_DB', 'POSTGRES_USER', 'POSTGRES_PASSWORD')) {
    if (-not $values.ContainsKey($key) -or [string]::IsNullOrWhiteSpace($values[$key]) -or $values[$key] -match 'troque-isto') {
        throw "Configure '$key' in server/deploy/.env before starting local development."
    }
}

Start-NovaisDockerDesktop
$composeBase = @('--project-name', 'novais-dev', '--env-file', $envFile, '--file', $composeFile)
$null = Invoke-NovaisCompose -Arguments (@($composeBase) + @('config', '--quiet'))
$null = Invoke-NovaisCompose -Arguments (@($composeBase) + @('up', '-d', 'postgres'))

$databaseReady = $false
for ($attempt = 0; $attempt -lt 60; $attempt++) {
    $null = & docker compose @composeBase exec -T postgres pg_isready -U $values.POSTGRES_USER -d $values.POSTGRES_DB 2>$null
    if ($LASTEXITCODE -eq 0) {
        $databaseReady = $true
        break
    }
    Start-Sleep -Seconds 1
}
if (-not $databaseReady) {
    throw 'The local PostgreSQL service did not become ready.'
}

$databaseConnection = "Host=127.0.0.1;Port=5433;Database=$($values.POSTGRES_DB);Username=$($values.POSTGRES_USER);Password=$($values.POSTGRES_PASSWORD);Timeout=5;Command Timeout=5"
$installationPepper = if ($values.ContainsKey('BETA_TOKEN_PEPPER')) { $values.BETA_TOKEN_PEPPER } else { '' }
$totpEncryptionKey = if ($values.ContainsKey('ADMIN_TOTP_ENCRYPTION_KEY')) { $values.ADMIN_TOTP_ENCRYPTION_KEY } else { '' }
$webhookEncryptionKey = if ($values.ContainsKey('WEBHOOK_ENCRYPTION_KEY')) { $values.WEBHOOK_ENCRYPTION_KEY } else { '' }
$childEnvironment = @{
    ASPNETCORE_ENVIRONMENT = 'Development'
    ASPNETCORE_URLS = "http://127.0.0.1:$ApiPort"
    VITE_API_PROXY_TARGET = "http://127.0.0.1:$ApiPort"
    ConnectionStrings__Database = $databaseConnection
    InstallationTokens__Pepper = $installationPepper
    Admin__TotpEncryptionKey = $totpEncryptionKey
    Webhook__EncryptionKey = $webhookEncryptionKey
}

if (-not $NoSeed) {
    Push-Location $repoRoot
    $previousEnvironment = @{}
    foreach ($name in $childEnvironment.Keys) {
        $previousEnvironment[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
        [Environment]::SetEnvironmentVariable($name, $childEnvironment[$name], 'Process')
    }
    try {
        & dotnet run --project 'server/src/NovaisBoost.Server.Cli/NovaisBoost.Server.Cli.csproj' --no-launch-profile -- seed-demo --count $SeedCount
        if ($LASTEXITCODE -ne 0) {
            throw "Demo seed command exited with $LASTEXITCODE."
        }
    }
    finally {
        foreach ($name in $previousEnvironment.Keys) {
            [Environment]::SetEnvironmentVariable($name, $previousEnvironment[$name], 'Process')
        }
        Pop-Location
    }
}

$serverDirectory = Join-Path $repoRoot 'server'
$apiProject = Join-Path (Join-Path (Join-Path $serverDirectory 'src') 'NovaisBoost.Server.Api') 'NovaisBoost.Server.Api.csproj'
$webDirectory = Join-Path $serverDirectory 'web'
$apiCommand = 'dotnet watch --project "{0}" run' -f $apiProject
$webCommand = 'pnpm --dir "{0}" dev --host 127.0.0.1' -f $webDirectory
$apiProcess = Start-Process -FilePath $env:ComSpec -ArgumentList @('/k', $apiCommand) -WorkingDirectory $repoRoot -PassThru -Environment $childEnvironment
$webProcess = Start-Process -FilePath $env:ComSpec -ArgumentList @('/k', $webCommand) -WorkingDirectory $repoRoot -PassThru -Environment $childEnvironment

Write-Output "PostgreSQL: 127.0.0.1:5433; API: http://127.0.0.1:$ApiPort; painel: http://127.0.0.1:5173"
Write-Output "Janelas de desenvolvimento abertas (API PID $($apiProcess.Id), painel PID $($webProcess.Id)). Feche-as quando terminar."
