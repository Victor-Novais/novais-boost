function Get-NovaisDeploymentValues {
    param([Parameter(Mandatory)][string] $Path)

    $values = @{}
    foreach ($line in Get-Content -LiteralPath $Path) {
        if ($line -match '^\s*(?<key>[A-Za-z_][A-Za-z0-9_]*)\s*=\s*(?<value>.*)\s*$') {
            $value = $Matches.value.Trim()
            if ($value.Length -ge 2 -and
                (($value.StartsWith('"') -and $value.EndsWith('"')) -or ($value.StartsWith("'") -and $value.EndsWith("'")))) {
                $value = $value.Substring(1, $value.Length - 2)
            }
            $values[$Matches.key] = $value
        }
    }

    return $values
}

function Assert-NovaisDeploymentEnvironment {
    param(
        [Parameter(Mandatory)][hashtable] $Values,
        [ValidateSet('cloudflare', 'tailscale')][string] $Profile
    )

    $required = @(
        'SERVER_API_IMAGE', 'SERVER_WEB_IMAGE', 'SERVER_BACKUP_IMAGE', 'API_DOMAIN', 'PANEL_DOMAIN',
        'POSTGRES_DB', 'POSTGRES_USER', 'POSTGRES_PASSWORD', 'AGE_RECIPIENT', 'BETA_TOKEN_PEPPER',
        'ADMIN_TOTP_ENCRYPTION_KEY'
    )
    foreach ($key in $required) {
        if (-not $Values.ContainsKey($key) -or [string]::IsNullOrWhiteSpace($Values[$key]) -or $Values[$key] -match 'troque-isto|example\.invalid') {
            throw "Configure the required setting '$key' in server/deploy/.env before starting this operation."
        }
    }

    foreach ($key in @('SERVER_API_IMAGE', 'SERVER_WEB_IMAGE', 'SERVER_BACKUP_IMAGE')) {
        if ($Values[$key] -notmatch '@sha256:[a-fA-F0-9]{64}$') {
            throw "The image setting '$key' must include an immutable SHA-256 digest."
        }
    }
    if ($Values.AGE_RECIPIENT -notmatch '^age1[a-z0-9]+$') {
        throw 'AGE_RECIPIENT must contain the public age recipient.'
    }
    if ($Profile -eq 'cloudflare' -and
        (-not $Values.ContainsKey('CLOUDFLARE_TUNNEL_TOKEN') -or [string]::IsNullOrWhiteSpace($Values.CLOUDFLARE_TUNNEL_TOKEN) -or $Values.CLOUDFLARE_TUNNEL_TOKEN -match 'troque-isto')) {
        throw 'Configure CLOUDFLARE_TUNNEL_TOKEN in server/deploy/.env for the Cloudflare profile.'
    }
    if ($Profile -eq 'cloudflare' -and $Values.API_DOMAIN -eq $Values.PANEL_DOMAIN) {
        throw 'Configure distinct API_DOMAIN and PANEL_DOMAIN values for the Cloudflare profile.'
    }
    if ($Profile -eq 'tailscale' -and
        (-not $Values.ContainsKey('TAILSCALE_AUTH_KEY') -or [string]::IsNullOrWhiteSpace($Values.TAILSCALE_AUTH_KEY) -or $Values.TAILSCALE_AUTH_KEY -match 'troque-isto')) {
        throw 'Configure TAILSCALE_AUTH_KEY in server/deploy/.env for the Tailscale profile.'
    }
    if ($Profile -eq 'tailscale') {
        if (-not $Values.ContainsKey('TAILSCALE_HOSTNAME') -or [string]::IsNullOrWhiteSpace($Values.TAILSCALE_HOSTNAME)) {
            throw 'Configure TAILSCALE_HOSTNAME in server/deploy/.env for the Tailscale profile.'
        }
        $expectedDomainPrefix = [regex]::Escape($Values.TAILSCALE_HOSTNAME) + '\..+\.ts\.net$'
        if ($Values.API_DOMAIN -ne $Values.PANEL_DOMAIN -or $Values.API_DOMAIN -notmatch "^$expectedDomainPrefix") {
            throw 'For Tailscale, set API_DOMAIN and PANEL_DOMAIN to the same full MagicDNS hostname for TAILSCALE_HOSTNAME.'
        }
    }
}

function Get-NovaisComposeBase {
    param(
        [Parameter(Mandatory)][string] $EnvFile,
        [Parameter(Mandatory)][string] $ComposeFile,
        [ValidateSet('cloudflare', 'tailscale')][string] $Profile = 'cloudflare'
    )

    # Compose reads this variable for the Caddy API site. Both public names match on Tailscale, so that site gets an
    # unused host and the panel keeps the MagicDNS name; Funnel uses the separate :8081 API listener.
    $env:WEB_API_HOST = if ($Profile -eq 'tailscale') { 'api.tailscale.invalid' } else { $null }

    return @('--project-name', 'novais', '--env-file', $EnvFile, '--file', $ComposeFile, '--profile', $Profile)
}

function Invoke-NovaisCompose {
    param([Parameter(Mandatory)][string[]] $Arguments)

    $output = @(& docker compose @Arguments 2>&1)
    $exitCode = $LASTEXITCODE
    $text = @($output | ForEach-Object { $_.ToString() })
    if ($exitCode -ne 0) {
        throw "Docker Compose operation failed with exit code $exitCode."
    }

    return $text
}

function Test-NovaisDockerDaemon {
    $null = & docker info --format '{{.ServerVersion}}' 2>$null
    return $LASTEXITCODE -eq 0
}

function Start-NovaisDockerDesktop {
    param([ValidateRange(10, 900)][int] $TimeoutSeconds = 180)

    if (Test-NovaisDockerDaemon) { return }
    if (-not $IsWindows) {
        throw 'Docker Desktop is not ready. Start Docker manually, then retry.'
    }

    $candidates = @(
        (Join-Path $env:ProgramFiles 'Docker\Docker\Docker Desktop.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\Docker\Docker\Docker Desktop.exe')
    )
    $desktop = $candidates | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
    if (-not $desktop) {
        throw 'Docker Desktop is not installed in a standard location.'
    }

    Start-Process -FilePath $desktop -WindowStyle Hidden | Out-Null
    for ($elapsed = 0; $elapsed -lt $TimeoutSeconds; $elapsed += 3) {
        Start-Sleep -Seconds 3
        if (Test-NovaisDockerDaemon) { return }
    }

    throw "Docker Desktop did not become ready within $TimeoutSeconds seconds."
}

function Wait-NovaisApiReady {
    param(
        [Parameter(Mandatory)][string[]] $ComposeBase,
        [ValidateRange(10, 900)][int] $TimeoutSeconds = 120
    )

    for ($elapsed = 0; $elapsed -lt $TimeoutSeconds; $elapsed += 2) {
        $null = & docker compose @ComposeBase exec -T api novais-server health ready 2>$null
        if ($LASTEXITCODE -eq 0) { return }
        Start-Sleep -Seconds 2
    }

    throw "The API did not report /health/ready within $TimeoutSeconds seconds."
}

function Wait-NovaisTailscaleReady {
    param(
        [Parameter(Mandatory)][string[]] $ComposeBase,
        [Parameter(Mandatory)][string] $Domain,
        [ValidateRange(10, 900)][int] $TimeoutSeconds = 120
    )

    $apiEndpoint = "$($Domain):443"
    $panelEndpoint = "$($Domain):8443"
    for ($elapsed = 0; $elapsed -lt $TimeoutSeconds; $elapsed += 2) {
        $output = @(& docker compose @ComposeBase exec -T tailscale tailscale serve status --json 2>$null)
        if ($LASTEXITCODE -eq 0) {
            try {
                $configuration = ($output -join [Environment]::NewLine) | ConvertFrom-Json -AsHashtable
                $apiReady = $configuration.Web.ContainsKey($apiEndpoint) -and
                    $configuration.AllowFunnel.ContainsKey($apiEndpoint) -and
                    $configuration.AllowFunnel[$apiEndpoint] -eq $true
                $panelReady = $configuration.Web.ContainsKey($panelEndpoint) -and
                    $configuration.AllowFunnel.ContainsKey($panelEndpoint) -and
                    $configuration.AllowFunnel[$panelEndpoint] -eq $false
                if ($apiReady -and $panelReady) { return }
            }
            catch {
                # Tailscale has joined but has not applied its Serve configuration yet.
            }
        }
        Start-Sleep -Seconds 2
    }

    throw "Tailscale did not apply the public API and private panel routes within $TimeoutSeconds seconds."
}

function Get-NovaisRunningImage {
    param(
        [Parameter(Mandatory)][string[]] $ComposeBase,
        [Parameter(Mandatory)][string] $Service
    )

    $composeArguments = @($ComposeBase) + @('ps', '--quiet', $Service)
    $containers = @(Invoke-NovaisCompose -Arguments $composeArguments)
    $containerId = $containers | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -First 1
    if (-not $containerId) {
        throw "The running '$Service' container could not be found for rollback."
    }

    $image = @(& docker inspect --format '{{.Config.Image}}' $containerId 2>$null)
    if ($LASTEXITCODE -ne 0 -or $image.Count -eq 0 -or [string]::IsNullOrWhiteSpace($image[0])) {
        throw "The running '$Service' image could not be read for rollback."
    }

    return $image[0].ToString().Trim()
}
