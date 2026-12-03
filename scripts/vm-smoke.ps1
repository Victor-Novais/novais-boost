#requires -Version 5.1
[CmdletBinding(SupportsShouldProcess = $true, DefaultParameterSetName = 'Smoke')]
param(
    [Parameter(Mandatory = $true, ParameterSetName = 'Sandbox')]
    [switch] $LaunchSandbox,
    [string] $ExePath,
    [string] $ResultsDirectory
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $ExePath) { $ExePath = Join-Path $root 'artifacts\publish\NOVAIS boost.exe' }
if (-not $ResultsDirectory) { $ResultsDirectory = Join-Path $root 'artifacts\f33-vm' }
$exe = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ExePath)
$results = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ResultsDirectory)

if ($LaunchSandbox) {
    $template = Join-Path $PSScriptRoot 'f33-sandbox.wsb'
    $configuration = [xml] (Get-Content -LiteralPath $template -Raw)
    $folders = $configuration.Configuration.MappedFolders.MappedFolder
    $folders[0].SelectSingleNode('HostFolder').InnerText = [string] (Split-Path $exe -Parent)
    $folders[1].SelectSingleNode('HostFolder').InnerText = [string] $PSScriptRoot
    $folders[2].SelectSingleNode('HostFolder').InnerText = [string] $results
    if ([IO.Path]::GetFileName($exe) -ne 'NOVAIS boost.exe') {
        throw 'Para o Sandbox, use o executavel publicado com o nome NOVAIS boost.exe.'
    }
    if (-not $PSCmdlet.ShouldProcess($results, 'Prepare and start Windows Sandbox')) { return }
    if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Executavel ausente em $exe." }
    $null = New-Item -ItemType Directory -Path $results -Force
    $configPath = Join-Path $results 'f33-sandbox.local.wsb'
    $configuration.Save($configPath)
    Start-Process -FilePath $configPath
    return
}

if (-not $PSCmdlet.ShouldProcess($exe, 'Read doctor, diagnostics twice, and help')) { return }
$null = New-Item -ItemType Directory -Path $results -Force
$checks = [Collections.Generic.List[object]]::new()

function Add-Check([string] $Name, [bool] $Passed, [string] $Detail = '') {
    $checks.Add([pscustomobject] @{ Name = $Name; Passed = $Passed; Detail = $Detail })
}

function Invoke-Report([string] $Name, [string] $Arguments, [bool] $Json) {
    $output = ''
    $stderr = ''
    $data = $null
    $watch = [Diagnostics.Stopwatch]::StartNew()
    try {
        $start = [Diagnostics.ProcessStartInfo]::new($exe, $Arguments)
        $start.UseShellExecute = $false
        $start.CreateNoWindow = $true
        $start.RedirectStandardOutput = $true
        $start.RedirectStandardError = $true
        $start.StandardOutputEncoding = [Text.Encoding]::UTF8
        $start.StandardErrorEncoding = [Text.Encoding]::UTF8
        $process = [Diagnostics.Process]::Start($start)
        try {
            $stdoutTask = $process.StandardOutput.ReadToEndAsync()
            $stderrTask = $process.StandardError.ReadToEndAsync()
            if (-not $process.WaitForExit(30000)) {
                if (-not $process.HasExited) { $process.Kill() }
                throw 'Tempo limite de 30 s.'
            }
            $watch.Stop()
            $output = $stdoutTask.GetAwaiter().GetResult()
            $stderr = $stderrTask.GetAwaiter().GetResult()
            if ($process.ExitCode -ne 0) { throw "Codigo de saida $($process.ExitCode)." }
        }
        finally { $process.Dispose() }
        if ($Json) {
            $data = ConvertFrom-Json -InputObject $output
            if ($null -eq $data -or $data -isnot [pscustomobject] -or $data.error) { throw 'Resposta JSON inesperada.' }
        }
        Add-Check $Name $true "$($watch.ElapsedMilliseconds) ms"
    }
    catch {
        $watch.Stop()
        $data = $null
        Add-Check $Name $false $_.Exception.Message
    }
    finally {
        $extension = if ($Json) { 'json' } else { 'txt' }
        Set-Content -LiteralPath (Join-Path $results "$Name.$extension") -Value $output -Encoding UTF8
        Set-Content -LiteralPath (Join-Path $results "$Name.stderr.txt") -Value $stderr -Encoding UTF8
    }
    [pscustomobject] @{ Json = $data; Text = $output; ElapsedMs = $watch.ElapsedMilliseconds }
}

$help = Invoke-Report 'help' '--help' $false
if (-not ($help.Text.Contains('--doctor') -and $help.Text.Contains('--diagnostico'))) {
    $stale = 'Executavel sem os modos de leitura da F33 (pacote antigo ou incompleto). Gere o pacote com scripts\build.ps1 e rode de novo.'
    Set-Content -LiteralPath (Join-Path $results 'resumo.md') -Value @('# Portao V da F33', '', "FALHOU: $stale", '', "Executavel: $exe") -Encoding UTF8
    Write-Error $stale -ErrorAction Continue
    exit 2
}
$doctor = Invoke-Report 'doctor' '--doctor --json' $true
$first = Invoke-Report 'diagnostico-1' '--diagnostico --json' $true
$second = Invoke-Report 'diagnostico-2' '--diagnostico --json' $true

Add-Check 'Doctor em menos de 3 s' ($null -ne $doctor.Json -and $doctor.ElapsedMs -lt 3000) "$($doctor.ElapsedMs) ms"
$presentMon = @($doctor.Json.checks | Where-Object { $_.id -eq 'presentmon' -and $_.status -eq 'green' })
Add-Check 'SHA256 do PresentMon' ($presentMon.Count -eq 1)
$gpuShape = $null -ne $first.Json.pc -and $null -ne $second.Json.pc -and
    $null -ne $first.Json.pc.PSObject.Properties['gpus'] -and $null -ne $second.Json.pc.PSObject.Properties['gpus']
$integrated = @(@($first.Json.pc.gpus) + @($second.Json.pc.gpus) | Where-Object { $_.isIntegrated })
$withPcie = @($integrated | Where-Object { $null -ne $_.PSObject.Properties['pcie'] })
Add-Check 'GPUs integradas sem PCIe' ($gpuShape -and $withPcie.Count -eq 0) "$($integrated.Count) registro(s) de iGPU em duas capturas"
$history = $second.Json.report.changes
$stable = $null -ne $first.Json.report.score -and $null -ne $history -and
    $null -ne $history.added -and $null -ne $history.removed -and $null -ne $history.changed -and
    $history.previousScore -eq $first.Json.report.score -and $history.currentScore -eq $second.Json.report.score -and
    $history.scoreDelta -eq 0 -and $history.added.Count -eq 0 -and $history.removed.Count -eq 0 -and $history.changed.Count -eq 0
Add-Check 'Historico sem mudancas entre capturas' $stable
Add-Check 'Ajuda lista os modos de leitura' ($help.Text.Contains('--doctor') -and $help.Text.Contains('--diagnostico'))

$lines = @('# Portao V da F33', '', "| Verificacao | Resultado | Detalhe |", '|---|---|---|')
foreach ($check in $checks) {
    $status = if ($check.Passed) { 'OK' } else { 'FALHOU' }
    $detail = $check.Detail -replace '[\r\n|]+', ' '
    $lines += "| $($check.Name) | $status | $detail |"
}
$summary = Join-Path $results 'resumo.md'
Set-Content -LiteralPath $summary -Value $lines -Encoding UTF8
Write-Host $summary
if ($checks.Passed -contains $false) { exit 1 }
