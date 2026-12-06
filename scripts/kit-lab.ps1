#requires -Version 5.1
<#
.SYNOPSIS
    Prepara e acompanha a validação P-03 em uma máquina de laboratório.
.DESCRIPTION
    Registra planos de cenário, coleta o monitor somente leitura antes/depois de cada grupo e deixa o A/B interativo
    para o aplicativo. Resultado inicial fica pendente até as rodadas de hardware e arquivos externos serem conferidos.
#>
[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string] $ExePath = (Join-Path $PSScriptRoot '..\artifacts\diagnostic-publish\NOVAIS boost.exe'),
    [string] $MachineId = $env:COMPUTERNAME,
    [string] $ResultsRoot,
    [string[]] $ScenarioIds,
    [string[]] $Groups,
    [ValidateRange(10, 600)] [int] $MonitorSeconds = 60,
    [ValidateRange(3, 5)] [int] $Rounds = 3,
    [switch] $IUnderstandThisIsALab
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $ResultsRoot) { $ResultsRoot = Join-Path $root 'lab' }
if (-not $ScenarioIds) { $ScenarioIds = @('cs2-demo') }
if ($ScenarioIds.Count -eq 1 -and $ScenarioIds[0].Contains(',')) { $ScenarioIds = @($ScenarioIds[0] -split '\s*,\s*') }
if (-not $Groups) {
    $Groups = @(Get-ChildItem (Join-Path $root 'data/tweaks') -Filter '*.json' |
        Where-Object Name -ne 'tweak.schema.json' |
        ForEach-Object { (Get-Content -LiteralPath $_.FullName -Raw -Encoding UTF8 | ConvertFrom-Json).category } |
        Where-Object { $_ } | Sort-Object -Unique)
}
if ($Groups.Count -eq 1 -and $Groups[0].Contains(',')) { $Groups = @($Groups[0] -split '\s*,\s*') }

if ($MachineId -notmatch '^[a-zA-Z0-9][a-zA-Z0-9._-]{0,63}$') { throw 'MachineId deve ser um slug simples (1–64 caracteres).' }
$date = Get-Date -Format 'yyyy-MM-dd'
$directory = Join-Path (Join-Path ([IO.Path]::GetFullPath($ResultsRoot)) $MachineId) $date
$resultPath = Join-Path $directory 'resultado.json'
$scenarios = @(Get-Content -LiteralPath (Join-Path $root 'data/bench-scenarios.json') -Raw -Encoding UTF8 | ConvertFrom-Json)
$unknown = @($ScenarioIds | Where-Object { $_ -notin $scenarios.id })
if ($unknown.Count) { throw "Cenário(s) desconhecido(s): $($unknown -join ', ')" }

$optionalTools = [ordered]@{}
foreach ($tool in @('LatencyMon.exe', 'CapFrameX.exe')) {
    $command = Get-Command $tool -ErrorAction SilentlyContinue | Select-Object -First 1
    $optionalTools[$tool] = if ($command) { $command.Source } else { $null }
}
$missing = @()
if (-not (Test-Path -LiteralPath $ExePath -PathType Leaf)) { $missing += 'Executável NOVAIS boost publicado' }
if (-not $optionalTools['LatencyMon.exe']) { $missing += 'LatencyMon (opcional; monitor de latência DPC)' }
if (-not $optionalTools['CapFrameX.exe']) { $missing += 'CapFrameX (opcional; captura externa de frametime)' }

$plan = @(
    'conferir pré-requisitos e identidade da máquina',
    "capturar --monitor --segundos $MonitorSeconds --csv antes/depois de cada grupo",
    "salvar plano --laboratorio --json para $($ScenarioIds.Count) cenário(s) × $($Groups.Count) grupo(s)",
    'pedir ao operador para executar o A/B interativo do aplicativo para cada grupo e restaurar o estado inicial',
    'gravar resultado.json como pendente, sem promoção automática a evidência medida'
)
if ($WhatIfPreference) {
    Write-Output "P-03: máquina '$MachineId'; destino '$resultPath'. Pré-requisitos ausentes: $(if ($missing.Count) { $missing -join '; ' } else { 'nenhum' })"
    foreach ($step in $plan) { Write-Output "Plano P-03: $step"; [void] $PSCmdlet.ShouldProcess($step, 'executar coleta de laboratório') }
    Write-Output 'WhatIf: nenhum processo foi iniciado e nenhum arquivo foi criado.'
    return
}
if ($missing.Count) { Write-Warning ("Pré-requisitos pendentes: " + ($missing -join '; ')) }
else { Write-Output 'Pré-requisitos detectados.' }
if (-not $IUnderstandThisIsALab) { throw 'Confirme -IUnderstandThisIsALab somente na máquina autorizada de laboratório.' }
if (-not (Test-Path -LiteralPath $ExePath -PathType Leaf)) { throw "Executável não encontrado: $ExePath" }
if (Test-Path -LiteralPath $resultPath) { throw "Resultado já existe; use outro diretório: $resultPath" }
if (-not $PSCmdlet.ShouldProcess($MachineId, 'iniciar coleta P-03 e abrir os fluxos de monitor')) { return }

$runs = [Collections.Generic.List[object]]::new()
$toolSessions = [Collections.Generic.List[object]]::new()
$toolsStarted = $false
$machine = [ordered]@{ id = $MachineId; name = $null; manufacturer = $null; model = $null; osBuild = $null; architecture = $env:PROCESSOR_ARCHITECTURE }
try {
    $computer = Get-CimInstance Win32_ComputerSystem
    $operatingSystem = Get-CimInstance Win32_OperatingSystem
    $machine.name = $computer.Name
    $machine.manufacturer = $computer.Manufacturer
    $machine.model = $computer.Model
    $machine.osBuild = $operatingSystem.BuildNumber
}
catch { $missing += 'Inventário CIM do Windows'; $machine.inventoryError = $_.Exception.Message }

$null = New-Item -ItemType Directory -Path $directory -Force
try {
    foreach ($scenarioId in $ScenarioIds) {
        foreach ($group in $Groups) {
            if (-not $toolsStarted) {
                foreach ($toolName in @('LatencyMon.exe', 'CapFrameX.exe')) {
                    $toolPath = $optionalTools[$toolName]
                    if (-not $toolPath) { continue }
                    $answer = Read-Host "$toolName já está instalado. Abra para coleta manual, sem instalar driver ou serviço? Digite S para abrir"
                    if ($answer -match '^(s|sim)$') {
                        try {
                            $process = Start-Process -FilePath $toolPath -PassThru
                            $toolSessions.Add([ordered]@{ name = $toolName; path = $toolPath; processId = $process.Id; started = $true; export = 'Salvar o relatório pelo próprio aplicativo e anexar ao resultado.' })
                        }
                        catch { $toolSessions.Add([ordered]@{ name = $toolName; path = $toolPath; started = $false; error = $_.Exception.Message }) }
                    }
                    else { $toolSessions.Add([ordered]@{ name = $toolName; path = $toolPath; started = $false; skippedByOperator = $true }) }
                }
                $toolsStarted = $true
            }
            $scenario = $scenarios | Where-Object id -eq $scenarioId | Select-Object -First 1
            $planFile = Join-Path $directory ("plan-$scenarioId-" + [uri]::EscapeDataString($group) + '.json')
            $planOutput = (& $ExePath --laboratorio $scenarioId --grupo $group --rodadas $Rounds --json 2>&1 | Out-String)
            $planExit = $LASTEXITCODE
            if ($planExit -ne 0) { throw "O plano $scenarioId/$group falhou (código $planExit): $planOutput" }
            $planJson = $planOutput | ConvertFrom-Json
            $planJson | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $planFile -Encoding UTF8

            $operatorSteps = [Collections.Generic.List[object]]::new()
            $operatorSteps.Add([ordered]@{ id = 'baseline'; instructions = 'Abra a cena fixa, sem aplicar o grupo, e confirme para iniciar o monitor.' })
            Read-Host "P-03 $scenarioId / $group — rode as rodadas ANTES no A/B do NOVAIS e deixe a cena pronta. Pressione Enter para capturar o monitor"
            $beforeCsv = Join-Path $directory ("$scenarioId-" + [uri]::EscapeDataString($group) + '-before.csv')
            $beforeLog = (& $ExePath --monitor --segundos $MonitorSeconds --csv $beforeCsv 2>&1 | Out-String)
            $beforeExit = $LASTEXITCODE
            $runs.Add([ordered]@{ scenario = $scenarioId; group = $group; side = 'before'; exitCode = $beforeExit; csv = $beforeCsv; output = $beforeLog })
            if ($beforeExit -ne 0) { throw "Monitor baseline falhou para $scenarioId/$group (código $beforeExit)." }

            Write-Warning 'Execute o A/B pelo menu Provar ajustes do NOVAIS. Confira backup, reversão do grupo e a mesma cena; não use conta principal em jogo online.'
            Read-Host 'Quando as rodadas DEPOIS terminarem e o A/B estiver revertido, pressione Enter para capturar o monitor final'
            $afterCsv = Join-Path $directory ("$scenarioId-" + [uri]::EscapeDataString($group) + '-after.csv')
            $afterLog = (& $ExePath --monitor --segundos $MonitorSeconds --csv $afterCsv 2>&1 | Out-String)
            $afterExit = $LASTEXITCODE
            $runs.Add([ordered]@{ scenario = $scenarioId; group = $group; side = 'after'; exitCode = $afterExit; csv = $afterCsv; output = $afterLog })
            if ($afterExit -ne 0) { throw "Monitor após o A/B falhou para $scenarioId/$group (código $afterExit)." }
            $operatorSteps.Add([ordered]@{ id = 'ab-review'; status = 'operator-confirmed'; notes = 'Resultado estatístico permanece no relatório do A/B; importar esse relatório após revisar as rodadas.' })
            [ordered]@{ scenario = $scenario; group = $group; plan = $planJson; monitor = @($runs | Where-Object { $_.scenario -eq $scenarioId -and $_.group -eq $group }); operatorSteps = @($operatorSteps) } |
                ConvertTo-Json -Depth 14 | Set-Content -LiteralPath (Join-Path $directory ("$scenarioId-" + [uri]::EscapeDataString($group) + '-registro.json')) -Encoding UTF8
        }
    }
}
catch {
    $runs | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $directory 'monitor.partial.json') -Encoding UTF8
    throw
}

$result = [ordered]@{
    schemaVersion = 1; kitId = 'lab'; evidenceId = 'P-03'; createdAt = [datetimeoffset]::UtcNow.ToString('o')
    status = 'pending-user-validation'; machine = $machine; scenarios = $ScenarioIds; groups = $Groups
    rounds = $Rounds; monitorSeconds = $MonitorSeconds; optionalTools = $optionalTools; missingPrerequisites = @($missing)
    optionalToolSessions = @($toolSessions)
    plans = @($ScenarioIds | ForEach-Object { $scenarioId = $_; $Groups | ForEach-Object { Join-Path $directory ("plan-$scenarioId-" + [uri]::EscapeDataString($_) + '.json') } })
    monitorRuns = @($runs); samples = $null; pending = @('revisar relatório A/B de cada grupo', 'anexar N, IC 95% e rodadas piores', 'confirmar máquina e pré-requisitos externos')
}
if (-not $PSCmdlet.ShouldProcess($resultPath, 'gravar resultado preliminar P-03')) { return }
$temporary = Join-Path $directory ('.resultado-' + [guid]::NewGuid().ToString('N') + '.tmp')
try { $result | ConvertTo-Json -Depth 14 | Set-Content -LiteralPath $temporary -Encoding UTF8; Move-Item -LiteralPath $temporary -Destination $resultPath }
finally { if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force } }
Write-Output "Resultado pendente salvo em $resultPath"
