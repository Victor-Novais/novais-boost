$ErrorActionPreference = 'Stop'
$repoRoot = [IO.Path]::GetFullPath((Join-Path (Join-Path (Join-Path $PSScriptRoot '..') '..') '..'))
$serverDirectory = Join-Path $repoRoot 'server'
$scriptsDirectory = Join-Path $serverDirectory 'scripts'
$global:novaisDockerCalls = 0
$global:novaisProcessCalls = 0
$global:novaisDotnetCalls = 0
$global:novaisPnpmCalls = 0

function global:docker {
    $global:novaisDockerCalls++
    throw 'A -WhatIf operation must not invoke Docker.'
}

function global:Start-Process {
    $global:novaisProcessCalls++
    throw 'A -WhatIf operation must not start a process.'
}

function global:dotnet {
    $global:novaisDotnetCalls++
    throw 'A -WhatIf operation must not invoke dotnet.'
}

function global:pnpm {
    $global:novaisPnpmCalls++
    throw 'A -WhatIf operation must not invoke pnpm.'
}

$syntaxErrors = [Collections.Generic.List[string]]::new()
foreach ($scriptFile in Get-ChildItem -LiteralPath $scriptsDirectory -Filter '*.ps1' -File -Recurse) {
    $tokens = $null
    $parseErrors = $null
    [void][Management.Automation.Language.Parser]::ParseFile($scriptFile.FullName, [ref]$tokens, [ref]$parseErrors)
    foreach ($parseError in $parseErrors) {
        $syntaxErrors.Add("$($scriptFile.FullName): $($parseError.Message)")
    }
}
if ($syntaxErrors.Count -gt 0) {
    throw ($syntaxErrors -join [Environment]::NewLine)
}

$whatIfTargets = @(
    'start.ps1', 'stop.ps1', 'update.ps1', 'logs.ps1', 'backup-now.ps1', 'dev.ps1', 'restore-test.ps1'
)
foreach ($name in $whatIfTargets) {
    $scriptPath = Join-Path $scriptsDirectory $name
    & $scriptPath -WhatIf | Out-Null
}
if ($novaisDockerCalls -ne 0 -or $novaisProcessCalls -ne 0 -or $novaisDotnetCalls -ne 0 -or $novaisPnpmCalls -ne 0) {
    throw "-WhatIf invoked a side effect (docker=$novaisDockerCalls, process=$novaisProcessCalls, dotnet=$novaisDotnetCalls, pnpm=$novaisPnpmCalls)."
}

. (Join-Path $scriptsDirectory 'operations.common.ps1')
$validDeploymentValues = @{
    SERVER_API_IMAGE = 'ghcr.io/test/api:1@sha256:' + ('1' * 64)
    SERVER_WEB_IMAGE = 'ghcr.io/test/web:1@sha256:' + ('2' * 64)
    SERVER_BACKUP_IMAGE = 'ghcr.io/test/backup:1@sha256:' + ('3' * 64)
    API_DOMAIN = 'api.test.invalid'
    PANEL_DOMAIN = 'painel.test.invalid'
    POSTGRES_DB = 'testdb'
    POSTGRES_USER = 'testuser'
    POSTGRES_PASSWORD = 'test-only-value'
    AGE_RECIPIENT = 'age1qqqqqqqq'
    BETA_TOKEN_PEPPER = 'test-only-value'
    ADMIN_TOTP_ENCRYPTION_KEY = 'test-only-value'
    TAILSCALE_HOSTNAME = 'novais-server'
    CLOUDFLARE_TUNNEL_TOKEN = 'cloudflare-test-token'
    TAILSCALE_AUTH_KEY = 'tskey-auth-test-token'
}
Assert-NovaisDeploymentEnvironment -Values $validDeploymentValues -Profile cloudflare
$validDeploymentValues.API_DOMAIN = 'novais-server.example-tailnet.ts.net'
$validDeploymentValues.PANEL_DOMAIN = 'novais-server.example-tailnet.ts.net'
Assert-NovaisDeploymentEnvironment -Values $validDeploymentValues -Profile tailscale
foreach ($profileSetting in @(
    @{ Profile = 'cloudflare'; Setting = 'CLOUDFLARE_TUNNEL_TOKEN' },
    @{ Profile = 'tailscale'; Setting = 'TAILSCALE_AUTH_KEY' }
)) {
    $invalidValues = $validDeploymentValues.Clone()
    [void]$invalidValues.Remove($profileSetting.Setting)
    if ($profileSetting.Profile -eq 'cloudflare') {
        $invalidValues.API_DOMAIN = 'api.test.invalid'
        $invalidValues.PANEL_DOMAIN = 'painel.test.invalid'
    }
    $expectedFailure = "The $($profileSetting.Profile) profile accepted a missing $($profileSetting.Setting)."
    try {
        Assert-NovaisDeploymentEnvironment -Values $invalidValues -Profile $profileSetting.Profile
        throw $expectedFailure
    }
    catch {
        if ($_.Exception.Message -eq $expectedFailure) { throw }
    }
}
$invalidTailscaleDomains = $validDeploymentValues.Clone()
$invalidTailscaleDomains.PANEL_DOMAIN = 'painel.example-tailnet.ts.net'
try {
    Assert-NovaisDeploymentEnvironment -Values $invalidTailscaleDomains -Profile tailscale
    throw 'The Tailscale profile accepted separate hostnames even though Serve uses one MagicDNS name.'
}
catch {
    if ($_.Exception.Message -eq 'The Tailscale profile accepted separate hostnames even though Serve uses one MagicDNS name.') { throw }
}
$previousWebApiHost = $env:WEB_API_HOST
try {
    $null = Get-NovaisComposeBase -EnvFile 'test.env' -ComposeFile 'test.yaml' -Profile tailscale
    if ([string]::IsNullOrWhiteSpace($env:WEB_API_HOST) -or $env:WEB_API_HOST -eq $validDeploymentValues.PANEL_DOMAIN) {
        throw 'The Tailscale profile must give the Caddy API site a host different from the panel.'
    }
    $null = Get-NovaisComposeBase -EnvFile 'test.env' -ComposeFile 'test.yaml' -Profile cloudflare
    if (-not [string]::IsNullOrEmpty($env:WEB_API_HOST)) {
        throw 'The Cloudflare profile must keep API_DOMAIN as the Caddy API host.'
    }
}
finally {
    $env:WEB_API_HOST = $previousWebApiHost
}
$serveConfiguration = Get-Content -LiteralPath (Join-Path (Join-Path $serverDirectory 'deploy') 'tailscale/serve.json') -Raw | ConvertFrom-Json -AsHashtable
$apiServeEndpoint = '${TS_CERT_DOMAIN}:443'
$panelServeEndpoint = '${TS_CERT_DOMAIN}:8443'
if (-not $serveConfiguration.Web.ContainsKey($apiServeEndpoint) -or
    -not $serveConfiguration.Web.ContainsKey($panelServeEndpoint) -or
    $serveConfiguration.AllowFunnel[$apiServeEndpoint] -ne $true -or
    $serveConfiguration.AllowFunnel[$panelServeEndpoint] -ne $false -or
    $serveConfiguration.Web[$apiServeEndpoint].Handlers['/'].Proxy -ne 'http://127.0.0.1:8081' -or
    $serveConfiguration.Web[$panelServeEndpoint].Handlers['/'].Proxy -ne 'http://127.0.0.1:8080') {
    throw 'Tailscale Serve must expose only the API listener through Funnel and keep the dashboard tailnet-only.'
}

$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$testRoot = [IO.Path]::GetFullPath((Join-Path $tempRoot ('novais-operations-test-' + [Guid]::NewGuid().ToString('N'))))
if (-not $testRoot.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase) -or
    [IO.Path]::GetFileName($testRoot) -notlike 'novais-operations-test-*') {
    throw 'The isolated PowerShell test directory is outside the expected temp location.'
}

try {
    $testServerDirectory = Join-Path $testRoot 'server'
    $testScripts = Join-Path $testServerDirectory 'scripts'
    $testDeploy = Join-Path $testServerDirectory 'deploy'
    New-Item -ItemType Directory -Path $testScripts -Force | Out-Null
    New-Item -ItemType Directory -Path $testDeploy -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $scriptsDirectory 'stop.ps1') -Destination $testScripts
    Copy-Item -LiteralPath (Join-Path $scriptsDirectory 'backup-now.ps1') -Destination $testScripts
    Copy-Item -LiteralPath (Join-Path $scriptsDirectory 'operations.common.ps1') -Destination $testScripts
    @'
SERVER_API_IMAGE=ghcr.io/test/api:1@sha256:1111111111111111111111111111111111111111111111111111111111111111
SERVER_WEB_IMAGE=ghcr.io/test/web:1@sha256:2222222222222222222222222222222222222222222222222222222222222222
SERVER_BACKUP_IMAGE=ghcr.io/test/backup:1@sha256:3333333333333333333333333333333333333333333333333333333333333333
API_DOMAIN=api.test.invalid
PANEL_DOMAIN=painel.test.invalid
POSTGRES_DB=testdb
POSTGRES_USER=testuser
POSTGRES_PASSWORD=test-only-value
AGE_RECIPIENT=age1qqqqqqqq
BETA_TOKEN_PEPPER=test-only-value
ADMIN_TOTP_ENCRYPTION_KEY=test-only-value
CLOUDFLARE_TUNNEL_TOKEN=test-only-value
'@ | Set-Content -LiteralPath (Join-Path $testDeploy '.env') -Encoding utf8

    $global:novaisDockerCalls = 0
    $global:novaisDockerArguments = [Collections.Generic.List[string]]::new()
    function global:docker {
        $global:novaisDockerCalls++
        $joined = $args -join ' '
        $global:novaisDockerArguments.Add($joined)
        if ($joined.Contains(' run ', [StringComparison]::Ordinal)) {
            $global:LASTEXITCODE = 42
            Write-Output 'mocked backup failure'
            return
        }

        $global:LASTEXITCODE = 0
    }

    try {
        & (Join-Path $testScripts 'stop.ps1')
        throw 'stop.ps1 unexpectedly continued after the backup command failed.'
    }
    catch {
        if ($_.Exception.Message -eq 'stop.ps1 unexpectedly continued after the backup command failed.') {
            throw
        }
        $script:stopFailure = $_.Exception.Message
    }
    if ($novaisDockerCalls -ne 1 -or -not $novaisDockerArguments[0].Contains('run', [StringComparison]::Ordinal)) {
        throw "stop.ps1 did not stop after its encrypted backup failed (calls=$novaisDockerCalls, args=$($novaisDockerArguments -join '; '), error=$stopFailure)."
    }
    if ($novaisDockerArguments | Where-Object { $_.Contains(' down', [StringComparison]::Ordinal) }) {
        throw 'stop.ps1 ran docker compose down after its encrypted backup failed.'
    }

    Write-Output 'PowerShell syntax, -WhatIf isolation, tunnel profile validation, and stop-on-backup-failure checks passed.'
}
finally {
    $resolvedTemp = [IO.Path]::GetFullPath($testRoot)
    if ($resolvedTemp.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase) -and
        [IO.Path]::GetFileName($resolvedTemp) -like 'novais-operations-test-*') {
        Remove-Item -LiteralPath $resolvedTemp -Recurse -Force
    }
}

Remove-Item Function:\global:docker -ErrorAction SilentlyContinue
Remove-Item Function:\global:Start-Process -ErrorAction SilentlyContinue
Remove-Item Function:\global:dotnet -ErrorAction SilentlyContinue
Remove-Item Function:\global:pnpm -ErrorAction SilentlyContinue
