[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ($env:GITHUB_ACTIONS -ne 'true') {
    throw 'O Compose de ponta a ponta só pode rodar no runner efêmero da CI.'
}

$runId = [regex]::Replace(($env:GITHUB_RUN_ID ?? 'local'), '[^A-Za-z0-9-]', '-')
$projectName = "novais-test-e2e-$runId-$([Guid]::NewGuid().ToString('N').Substring(0, 8))"
if ($projectName -notmatch '^novais-test-e2e-[A-Za-z0-9-]+$') {
    throw 'Recusando um nome de projeto Compose fora do prefixo E2E isolado.'
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$tempBase = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$tempRoot = [IO.Path]::GetFullPath((Join-Path $tempBase $projectName))
if (-not $tempRoot.StartsWith($tempBase, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'O diretório temporário do E2E saiu de %TEMP%.'
}
New-Item -ItemType Directory -Path $tempRoot | Out-Null

$envFile = Join-Path $tempRoot 'e2e.env'
$composeOverride = Join-Path $tempRoot 'compose.e2e.yaml'
$composeFile = Join-Path $repoRoot 'server/deploy/compose.yaml'
$composeBase = @('--project-name', $projectName, '--env-file', $envFile, '--file', $composeFile, '--file', $composeOverride)
$composeStarted = $false
$environmentNames = @(
    'NOVAIS_E2E', 'NOVAIS_E2E_BASE_URL', 'NOVAIS_E2E_PANEL_HOST', 'NOVAIS_E2E_ADMIN_EMAIL',
    'NOVAIS_E2E_ADMIN_PASSWORD', 'NOVAIS_E2E_TOTP_SECRET', 'NOVAIS_E2E_BETA_CODE'
)

function New-HexSecret {
    param([Parameter(Mandatory)][int] $Bytes)
    return [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes($Bytes)).ToLowerInvariant()
}

function Get-FreeLoopbackPort {
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    $listener.Start()
    try {
        return [int] $listener.LocalEndpoint.Port
    }
    finally {
        $listener.Stop()
    }
}

function Invoke-Compose {
    param([Parameter(Mandatory)][string[]] $ComposeArguments)

    $output = @(& docker compose @script:composeBase @ComposeArguments 2>&1)
    $exitCode = $LASTEXITCODE
    $lines = @($output | ForEach-Object { $_.ToString() })
    if ($exitCode -ne 0) {
        throw "docker compose failed with exit code ${exitCode}: $($lines -join [Environment]::NewLine)"
    }

    return $lines
}

function Wait-ForApi {
    param([Parameter(Mandatory)][string] $BaseUrl)

    for ($attempt = 0; $attempt -lt 90; $attempt++) {
        try {
            $response = Invoke-WebRequest -Uri "$BaseUrl/health" -Headers @{ Host = 'api.example.invalid' } -TimeoutSec 3
            if ($response.StatusCode -eq 200) {
                return
            }
        }
        catch {
            Start-Sleep -Seconds 1
        }
    }

    throw 'A API do fixture E2E não ficou pronta através do Caddy.'
}

function New-AdminAndBetaCode {
    param([Parameter(Mandatory)][string] $Email)

    $adminOutput = Invoke-Compose -ComposeArguments @('exec', '-T', 'api', 'novais-server', 'admin', 'create', '--email', $Email)
    $adminText = $adminOutput -join "`n"
    $passwordMatch = [regex]::Match($adminText, 'Senha inicial \(copie agora\): (?<value>[A-Za-z0-9_-]+)')
    $uriMatch = [regex]::Match($adminText, 'TOTP \(cadastre agora\): (?<value>otpauth://[^\s]+)')
    if (-not $passwordMatch.Success -or -not $uriMatch.Success) {
        throw 'O CLI não retornou as credenciais temporárias esperadas para o administrador E2E.'
    }
    $secretMatch = [regex]::Match([Uri]::UnescapeDataString($uriMatch.Groups['value'].Value), '[?&]secret=(?<value>[A-Z2-7]+)')
    if (-not $secretMatch.Success) {
        throw 'O URI de provisionamento não contém a chave TOTP temporária esperada.'
    }

    $betaOutput = Invoke-Compose -ComposeArguments @('exec', '-T', 'api', 'novais-server', 'beta-code', 'create', '--label', 'e2e')
    $betaMatch = [regex]::Match(($betaOutput -join "`n"), 'Código beta criado \(e2e\); copie agora: (?<value>[A-Za-z0-9_-]+)')
    if (-not $betaMatch.Success) {
        throw 'O CLI não retornou o código beta efêmero esperado.'
    }

    return @{
        Password = $passwordMatch.Groups['value'].Value
        TotpSecret = $secretMatch.Groups['value'].Value
        BetaCode = $betaMatch.Groups['value'].Value
    }
}

try {
    $port = Get-FreeLoopbackPort
    $databasePassword = New-HexSecret -Bytes 32
    $tokenPepper = New-HexSecret -Bytes 32
    $totpEncryptionKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    $webhookEncryptionKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    $envLines = @(
        "COMPOSE_PROJECT_NAME=$projectName"
        'SERVER_VERSION=0.1.0-e2e'
        'SERVER_API_IMAGE=novais-server-api:ci'
        'SERVER_WEB_IMAGE=novais-server-web:ci'
        'SERVER_BACKUP_IMAGE=novais-server-backup:ci'
        'API_DOMAIN=api.example.invalid'
        'PANEL_DOMAIN=painel.example.invalid'
        'POSTGRES_DB=novais_e2e'
        'POSTGRES_USER=novais_e2e'
        'POSTGRES_IMAGE=public.ecr.aws/docker/library/postgres:17.12-alpine3.24@sha256:b1a82bbd00d3a590fa07ae000cf6043af30b41589fe4d1bfc758239d5ea610d7'
        "POSTGRES_PASSWORD=$databasePassword"
        'AGE_RECIPIENT=age1test-only-not-used'
        'RCLONE_REMOTE='
        "BETA_TOKEN_PEPPER=$tokenPepper"
        "ADMIN_TOTP_ENCRYPTION_KEY=$totpEncryptionKey"
        "WEBHOOK_ENCRYPTION_KEY=$webhookEncryptionKey"
        'CLOUDFLARE_TUNNEL_TOKEN=e2e-not-used'
        'TAILSCALE_AUTH_KEY=tskey-auth-e2e-not-used'
        'TAILSCALE_HOSTNAME=novais-server'
        "NOVAIS_E2E_PORT=$port"
    )
    Set-Content -LiteralPath $envFile -Value $envLines -Encoding ascii
    @'
services:
  web:
    ports:
      - "127.0.0.1:${NOVAIS_E2E_PORT}:8080"
'@ | Set-Content -LiteralPath $composeOverride -Encoding ascii

    $null = Invoke-Compose -ComposeArguments @('config', '--quiet')
    $script:composeStarted = $true
    $null = Invoke-Compose -ComposeArguments @('up', '--detach', '--wait', 'postgres', 'api', 'web')

    $apiUrl = "http://127.0.0.1:$port"
    Wait-ForApi -BaseUrl $apiUrl

    $adminEmail = "e2e-$runId@example.invalid"
    $credentials = New-AdminAndBetaCode -Email $adminEmail
    Write-Output "::add-mask::$($credentials.Password)"
    Write-Output "::add-mask::$($credentials.TotpSecret)"
    Write-Output "::add-mask::$($credentials.BetaCode)"

    $env:NOVAIS_E2E = 'true'
    $env:NOVAIS_E2E_BETA_CODE = $credentials.BetaCode
    & (Join-Path $PSScriptRoot 'fake-client.ps1') -ApiBaseUrl $apiUrl -ApiHost 'api.example.invalid'
    if ($LASTEXITCODE -ne 0) {
        throw 'O fake-client não enviou os relatórios sintéticos.'
    }

    $env:NOVAIS_E2E_BASE_URL = "http://localhost:$port"
    $env:NOVAIS_E2E_PANEL_HOST = 'painel.example.invalid'
    $env:NOVAIS_E2E_ADMIN_EMAIL = $adminEmail
    $env:NOVAIS_E2E_ADMIN_PASSWORD = $credentials.Password
    $env:NOVAIS_E2E_TOTP_SECRET = $credentials.TotpSecret
    Push-Location (Join-Path $repoRoot 'server/web')
    try {
        & pnpm exec playwright test e2e/server-e2e.spec.ts
        if ($LASTEXITCODE -ne 0) {
            throw 'Os cenários Playwright do servidor real falharam.'
        }
    }
    finally {
        Pop-Location
    }

    & (Join-Path $PSScriptRoot 'tests/privacy-db-scan.tests.ps1') -ProjectName $projectName -EnvFile $envFile -ComposeOverride $composeOverride
    Write-Output 'F65.5/F65.6: Compose E2E, cliente falso, painel real e varredura do banco passaram.'
}
finally {
    foreach ($name in $environmentNames) {
        Remove-Item -LiteralPath "Env:$name" -ErrorAction SilentlyContinue
    }

    $cleanupFailure = $null
    if ($script:composeStarted -and $projectName -match '^novais-test-e2e-[A-Za-z0-9-]+$') {
        $cleanupOutput = @(& docker compose @script:composeBase down --volumes --remove-orphans 2>&1)
        if ($LASTEXITCODE -ne 0) {
            $cleanupFailure = "Falha ao limpar o projeto Compose E2E '$projectName': $($cleanupOutput -join [Environment]::NewLine)"
        }
    }

    if ((Test-Path -LiteralPath $tempRoot) -and $tempRoot.StartsWith($tempBase, [StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $tempRoot -Recurse -Force
    }
    if ($cleanupFailure) {
        throw $cleanupFailure
    }
}
