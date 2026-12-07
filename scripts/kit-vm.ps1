#requires -Version 5.1
<#
.SYNOPSIS
    Kit P-01 para validar o produto dentro de uma VM Windows descartável.
.DESCRIPTION
    Exige detecção real de VM, snapshot confirmado e elevação antes de executar scripts que alteram o convidado.
    -WhatIf só mostra o plano e nunca grava evidência. A fixture -VmFingerprintForTest só é aceita junto com -WhatIf.
    vm-damage termina o fluxo e deixa a VM aguardando restauração manual e teste de queda de energia.
#>
[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string] $ExePath = (Join-Path $PSScriptRoot '..\artifacts\diagnostic-publish\NOVAIS boost.exe'),
    [string] $ResultsDirectory,
    [switch] $IUnderstandThisIsAVm,
    [switch] $SnapshotConfirmed,
    [string] $VmFingerprintForTest
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$date = Get-Date -Format 'yyyy-MM-dd'
if (-not $ResultsDirectory) { $ResultsDirectory = Join-Path $root "lab\vm\$date" }
$ResultsDirectory = [IO.Path]::GetFullPath($ResultsDirectory)
$resultPath = Join-Path $ResultsDirectory 'resultado.json'

if ($VmFingerprintForTest) {
    if (-not $WhatIfPreference) { throw '-VmFingerprintForTest só pode ser usado com -WhatIf.' }
    $fingerprint = $VmFingerprintForTest
    if ($fingerprint -match 'VMware') { $manufacturer = 'VMware, Inc.'; $model = 'VMware Virtual Platform' }
    elseif ($fingerprint -match 'VirtualBox|innotek|Oracle') { $manufacturer = 'Oracle Corporation'; $model = 'VirtualBox' }
    elseif ($fingerprint -match 'Microsoft.*Virtual|Virtual Machine|Windows Sandbox') { $manufacturer = 'Microsoft Corporation'; $model = 'Virtual Machine' }
    else { $manufacturer = 'FAKE'; $model = 'FAKE' }
    $osBuild = 'fake'
}
else {
    $computer = Get-CimInstance Win32_ComputerSystem
    $manufacturer = [string] $computer.Manufacturer
    $model = [string] $computer.Model
    $fingerprint = "$manufacturer $model"
    $osBuild = [string] (Get-CimInstance Win32_OperatingSystem).BuildNumber
}

$supportedVm = (([string]$manufacturer -match 'VMware' -and [string]$model -match 'VMware') -or
    [string]$model -match 'VMware Virtual Platform' -or
    (([string]$manufacturer -match 'Oracle|innotek' -and [string]$model -match 'VirtualBox')) -or
    (([string]$manufacturer -match 'Microsoft' -and [string]$model -match 'Virtual Machine|Windows Sandbox|Virtual Sandbox')))
if (-not $supportedVm) { throw "Este kit só roda em Hyper-V, Windows Sandbox, VMware ou VirtualBox compatível com --teste-aplicacao. Detectado: $fingerprint" }
if (-not $IUnderstandThisIsAVm) { throw 'Confirme -IUnderstandThisIsAVm e faça um snapshot descartável antes de continuar.' }

$plan = @(
    'scripts/build.ps1 -DiagnosticBuild -SkipTests duas vezes e comparar SHA256',
    'NOVAIS boost.exe --teste-aplicacao --confirmar --json; validar reversão e copiar JSON, Markdown e HTML para lab/vm/',
    'scripts/vm-smoke.ps1 com o executável publicado',
    'scripts/vm-test.ps1 para aplicar e reverter no convidado',
    'scripts/vm-matrix.ps1 para a célula Windows detectada',
    'scripts/vm-damage.ps1 com export dos valores antes da alteração',
    'restaurar a VM pelo Modo Reparar e validar queda de energia em três pontos'
)
if ($WhatIfPreference) {
    foreach ($step in $plan) {
        Write-Output "Plano P-01: $step"
        [void] $PSCmdlet.ShouldProcess($step, 'executar no convidado descartável')
    }
    Write-Output "WhatIf: nenhuma alteração, build ou evidência gravada. Resultado planejado: $resultPath"
    return
}

if (-not $SnapshotConfirmed) { throw 'Confirme -SnapshotConfirmed depois de criar um snapshot recuperável da VM.' }
$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'Rode o kit elevado dentro da VM.' }

$steps = [Collections.Generic.List[object]]::new()
$version = ([xml] [IO.File]::ReadAllText((Join-Path $root 'Directory.Build.props'))).Project.PropertyGroup.Version
$buildScript = Join-Path $PSScriptRoot 'build.ps1'
$vmSmoke = Join-Path $PSScriptRoot 'vm-smoke.ps1'
$vmTest = Join-Path $PSScriptRoot 'vm-test.ps1'
$vmMatrix = Join-Path $PSScriptRoot 'vm-matrix.ps1'
$vmDamage = Join-Path $PSScriptRoot 'vm-damage.ps1'

function Invoke-KitStep([System.Management.Automation.PSCmdlet] $Cmdlet, [string] $Id, [string] $Target, [scriptblock] $Action) {
    $entry = [ordered]@{ id = $Id; status = 'pending'; startedAt = [datetimeoffset]::UtcNow.ToString('o'); endedAt = $null; detail = $null }
    try {
        if (-not $Cmdlet.ShouldProcess($Target, "executar a etapa $Id no convidado")) {
            $entry.status = 'skipped'
            $entry.detail = 'Cancelada pelo operador.'
            return
        }
        & $Action
        $exitCode = $LASTEXITCODE
        if ($null -ne $exitCode -and $exitCode -ne 0) { throw "Código de saída $exitCode." }
        $entry.status = 'passed'
    }
    catch {
        $entry.status = 'failed'
        $entry.detail = $_.Exception.Message
        throw
    }
    finally {
        $entry.endedAt = [datetimeoffset]::UtcNow.ToString('o')
        $steps.Add($entry)
    }
}

try {
    Invoke-KitStep $PSCmdlet 'reproducible-build-1' $buildScript {
        & $buildScript -Version $version -DiagnosticBuild -SkipTests
        if ($LASTEXITCODE) { throw "Build 1 falhou ($LASTEXITCODE)." }
    }
    $exe = [IO.Path]::GetFullPath($ExePath)
    if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Executável ausente: $exe" }
    $hash1 = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash

    Invoke-KitStep $PSCmdlet 'reproducible-build-2' $buildScript {
        & $buildScript -Version $version -DiagnosticBuild -SkipTests
        if ($LASTEXITCODE) { throw "Build 2 falhou ($LASTEXITCODE)." }
    }
    $hash2 = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
    if ($hash1 -ne $hash2) { throw "Builds não reprodutíveis: $hash1 != $hash2" }

    $applicationTestDirectory = Join-Path $ResultsDirectory 'application-test'
    $script:applicationTest = $null
    Invoke-KitStep $PSCmdlet 'application-test' $exe {
        $appOutput = (& $exe --teste-aplicacao --confirmar --json | Out-String)
        if ($LASTEXITCODE -ne 0) { throw "--teste-aplicacao falhou ($LASTEXITCODE): $appOutput" }
        try { $appEnvelope = $appOutput | ConvertFrom-Json -ErrorAction Stop }
        catch { throw "Saída JSON de --teste-aplicacao inválida: $($_.Exception.Message)" }

        $appReport = $appEnvelope.report.applicationTest
        if ($null -eq $appReport -or $appReport.complete -ne $true -or $appReport.catalogAdjustments -le 0 -or
            $appReport.individualResultsKnown -ne $appReport.catalogAdjustments -or
            $appReport.individuallyRevertedClean -ne $appReport.catalogAdjustments) {
            throw 'O relatório não comprova resultado conhecido e reversão limpa de todos os ajustes individuais.'
        }
        $individualRows = @($appReport.results | Where-Object scope -eq 'individual')
        if ($individualRows.Count -ne $appReport.catalogAdjustments -or
            @($individualRows | Where-Object revertedClean -ne $true).Count) {
            throw 'O relatório por ajuste está incompleto ou contém reversão suja.'
        }
        $requiredSections = @('identification', 'hardwareAndSystem', 'diagnosisBefore', 'plan', 'protection', 'tweakResults',
            'repairs', 'diagnosisAfter', 'measurement', 'errorsAndWarnings', 'testerOpinion', 'consent')
        $presentSections = @($appEnvelope.report.runReport.PSObject.Properties.Name)
        if (@($requiredSections | Where-Object { $_ -notin $presentSections }).Count) {
            throw 'O relatório não contém as 12 seções obrigatórias.'
        }

        $null = New-Item -ItemType Directory -Path $applicationTestDirectory -Force
        $reportPaths = [ordered]@{ json = 'report.json'; markdown = 'report.md'; html = 'report.html' }
        foreach ($format in $reportPaths.Keys) {
            $source = [IO.Path]::GetFullPath([string]$appEnvelope.files.$format)
            if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw "Relatório $format ausente: $source" }
            Copy-Item -LiteralPath $source -Destination (Join-Path $applicationTestDirectory $reportPaths[$format]) -Force
        }
        $relativeDirectory = 'application-test'
        $script:applicationTest = [ordered]@{
            schemaVersion = 1
            status = 'passed'
            vmDetected = $supportedVm
            complete = $true
            totalAdjustments = [int]$appReport.catalogAdjustments
            individualResultsKnown = [int]$appReport.individualResultsKnown
            individuallyRevertedClean = [int]$appReport.individuallyRevertedClean
            files = [ordered]@{
                json = [ordered]@{ path = "$relativeDirectory/$($reportPaths.json)"; sha256 = (Get-FileHash -LiteralPath (Join-Path $applicationTestDirectory $reportPaths.json) -Algorithm SHA256).Hash.ToLowerInvariant() }
                markdown = [ordered]@{ path = "$relativeDirectory/$($reportPaths.markdown)"; sha256 = (Get-FileHash -LiteralPath (Join-Path $applicationTestDirectory $reportPaths.markdown) -Algorithm SHA256).Hash.ToLowerInvariant() }
                html = [ordered]@{ path = "$relativeDirectory/$($reportPaths.html)"; sha256 = (Get-FileHash -LiteralPath (Join-Path $applicationTestDirectory $reportPaths.html) -Algorithm SHA256).Hash.ToLowerInvariant() }
            }
        }
    }

    Invoke-KitStep $PSCmdlet 'vm-smoke' $vmSmoke {
        & $vmSmoke -ExePath $exe -ResultsDirectory (Join-Path $ResultsDirectory 'smoke') -Confirm:$false
        if ($LASTEXITCODE) { throw "vm-smoke falhou ($LASTEXITCODE)." }
    }
    Invoke-KitStep $PSCmdlet 'vm-test' $vmTest {
        & $vmTest -IUnderstandThisIsAVm -Exe $exe -WorkDir (Join-Path $ResultsDirectory 'vm-test') -Confirm:$false
        if ($LASTEXITCODE) { throw "vm-test falhou ($LASTEXITCODE)." }
    }
    Invoke-KitStep $PSCmdlet 'vm-matrix' $vmMatrix {
        & $vmMatrix -IUnderstandThisIsAVm -Exe $exe -ResultsDirectory (Join-Path $ResultsDirectory 'matrix') -Confirm:$false
        if ($LASTEXITCODE) { throw "vm-matrix falhou ($LASTEXITCODE)." }
    }
    Invoke-KitStep $PSCmdlet 'vm-damage' $vmDamage {
        & $vmDamage -IUnderstandThisIsAVm -BackupDirectory (Join-Path $ResultsDirectory 'damage-backup') -Confirm:$false
        if ($LASTEXITCODE) { throw "vm-damage falhou ($LASTEXITCODE)." }
    }
}
catch {
    if (-not (Test-Path -LiteralPath $ResultsDirectory)) { $null = New-Item -ItemType Directory -Path $ResultsDirectory -Force }
    $steps | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $ResultsDirectory 'steps.partial.json') -Encoding UTF8
    throw
}

$result = [ordered]@{
    schemaVersion = 1
    kitId = 'vm'
    evidenceId = 'P-01'
    createdAt = [datetimeoffset]::UtcNow.ToString('o')
    status = 'pending-user-validation'
    machine = [ordered]@{ manufacturer = $manufacturer; model = $model; osBuild = $osBuild; architecture = $env:PROCESSOR_ARCHITECTURE }
    reproducibleBuild = [ordered]@{ firstSha256 = $hash1; secondSha256 = $hash2; matches = ($hash1 -eq $hash2) }
    applicationTest = $script:applicationTest
    steps = @($steps)
    pending = @('reparar a fixture vm-damage no Modo Reparar', 'reiniciar a VM após a reversão', 'testar queda de energia nos três checkpoints descritos no manual do kit')
}
if (-not $PSCmdlet.ShouldProcess($resultPath, 'gravar resultado preliminar do kit P-01')) { return }
$null = New-Item -ItemType Directory -Path $ResultsDirectory -Force
$tempPath = Join-Path $ResultsDirectory ('.resultado-' + [guid]::NewGuid().ToString('N') + '.tmp')
try {
    $result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $tempPath -Encoding UTF8
    Move-Item -LiteralPath $tempPath -Destination $resultPath -Force
}
finally {
    if (Test-Path -LiteralPath $tempPath) { Remove-Item -LiteralPath $tempPath -Force }
}
Write-Output "Resultado preliminar: $resultPath"
Write-Output 'P-01 permanece pendente até reparar o sistema degradado e registrar os três testes de queda de energia.'
