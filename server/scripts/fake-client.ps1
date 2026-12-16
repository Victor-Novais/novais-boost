[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $ApiBaseUrl,
    [Parameter(Mandatory)][string] $ApiHost
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ($env:GITHUB_ACTIONS -ne 'true' -or $env:NOVAIS_E2E -ne 'true') {
    throw 'O cliente falso só pode enviar dados no Compose E2E isolado da CI.'
}
if ($ApiBaseUrl -notmatch '^http://127\.0\.0\.1:\d+$' -or $ApiHost -ne 'api.example.invalid') {
    throw 'O cliente falso aceita somente a URL local e o host reservado do fixture E2E.'
}

$betaCode = $env:NOVAIS_E2E_BETA_CODE
if ([string]::IsNullOrWhiteSpace($betaCode) -or $betaCode.Length -gt 128) {
    throw 'O código efêmero do fixture E2E não está disponível.'
}

function Send-Json {
    param(
        [Parameter(Mandatory)][string] $Uri,
        [Parameter(Mandatory)][hashtable] $Headers,
        [Parameter(Mandatory)][object] $Body
    )

    $json = ConvertTo-Json -InputObject $Body -Depth 30 -Compress
    return Invoke-RestMethod -Uri $Uri -Method Post -Headers $Headers -ContentType 'application/json' -Body $json -TimeoutSec 15
}

function New-FailedReport {
    param(
        [Parameter(Mandatory)][Guid] $InstallationId,
        [Parameter(Mandatory)][string] $PcName
    )

    $now = [DateTimeOffset]::UtcNow
    $identification = @{
        pcName = $PcName
        installationId = $InstallationId
        appVersion = '0.1.0-e2e'
        startedAt = $now.AddMinutes(-2).ToString('O')
        duration = '00:02:00'
        mode = 'apply'
        selectedLevel = 'safe'
        game = 'E2E fixture'
        profile = 'privacy-check'
    }
    $diagnosis = @{
        healthScore = 80
        problems = @()
        keyMetrics = @()
        resolvedProblems = @()
        continuingProblems = @()
        newProblems = @()
    }
    $errorMessage = 'MachineName=NOVAIS_E2E_MACHINE_SENTINEL; Username=NOVAIS_E2E_USER_SENTINEL; remote=192.0.2.42'

    return @{
        schemaVersion = 1
        identification = $identification
        hardwareAndSystem = @{
            cpu = 'E2E CPU'
            gpus = @(@{ model = 'E2E GPU'; driverVersion = 'fixture' })
            ramGigabytes = 32
            ramMegatransfersPerSecond = 6000
            memoryChannels = 2
            memoryProfile = 'E2E'
            storageDevices = @()
            displays = @()
            formFactor = 'desktop'
            onBattery = $false
            windowsVersion = 'Windows 11'
            windowsBuild = '26100'
            windowsEdition = 'E2E fixture'
            architecture = 'x64'
            antiCheatsDetected = @()
        }
        diagnosisBefore = $diagnosis
        plan = @{
            included = @(@{ id = 'e2e-privacy-failure'; name = 'Ajuste E2E com falha' })
            excluded = @()
        }
        protection = @{ restorePointCreated = $true; restorePointSkipReason = $null; backupId = 'e2e-fixture'; savedValueCount = 1 }
        tweakResults = @(@{
            name = 'Ajuste E2E com falha'
            outcome = @{ tweakId = 'e2e-privacy-failure'; status = 'failed'; reason = $null; values = @(); error = $errorMessage }
            requiresRestart = $false
        })
        repairs = @{ results = @() }
        diagnosisAfter = $diagnosis
        measurement = @{ notMeasuredReason = 'Medição não solicitada.'; abTest = $null }
        errorsAndWarnings = @{
            errors = @(@{ stage = 'E2E'; message = $errorMessage; type = 'FixtureException' })
            warnings = @()
            stageDurations = @()
        }
        testerOpinion = @{ rating = $null; comment = $null }
        consent = @{ userConsentGiven = $true; dataSent = @('hardware', 'results'); sentAt = $now.ToString('O'); payloadSha256 = $null }
    }
}

try {
    foreach ($index in 1..2) {
        $installationId = [Guid]::NewGuid()
        $pcName = "PC E2E $index"
        $registration = Send-Json -Uri "$ApiBaseUrl/v1/installations" -Headers @{ Host = $ApiHost } -Body @{
            betaCode = $betaCode
            installationId = $installationId
            pcName = $pcName
            appVersion = '0.1.0-e2e'
        }
        if ([string]::IsNullOrWhiteSpace($registration.token)) {
            throw 'A API não retornou o token da instalação E2E.'
        }

        $report = New-FailedReport -InstallationId $installationId -PcName $pcName
        $accepted = Send-Json -Uri "$ApiBaseUrl/v1/reports" -Headers @{
            Host = $ApiHost
            Authorization = "Bearer $($registration.token)"
        } -Body $report
        if ([string]::IsNullOrWhiteSpace($accepted.runId)) {
            throw 'A API não confirmou o relatório E2E.'
        }

        $registration = $null
        $accepted = $null
        $report = $null
    }

    Write-Output 'fake-client: dois relatórios sintéticos enviados; sentinelas de privacidade incluídas para verificação de redação.'
}
finally {
    $betaCode = $null
    Remove-Item Env:NOVAIS_E2E_BETA_CODE -ErrorAction SilentlyContinue
}
