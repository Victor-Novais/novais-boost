#requires -Version 5.1
<#
.SYNOPSIS
    Valida presets em contas de teste isoladas e registra P-09 sem usar credenciais principais.
.DESCRIPTION
    O modo WhatIf reconhece jogos em raízes de fixture e não inicia o executável. O modo real exige conta Windows
    dedicada, sem snapshot NOVAIS ativo, faz cópia byte a byte, aplica pelo fluxo normal do app, pede teste manual,
    reverte com o snapshot do próprio usuário e confirma que cada arquivo voltou aos bytes originais.
#>
[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string] $ExePath = (Join-Path $PSScriptRoot '..\artifacts\diagnostic-publish\NOVAIS boost.exe'),
    [string[]] $GameRoots,
    [string] $ResultsRoot,
    [string] $TestAccountName,
    [switch] $IUnderstandThisIsATestAccount,
    [ValidateRange(10, 600)] [int] $MonitorSeconds = 60,
    [string[]] $GameIds
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $ResultsRoot) { $ResultsRoot = Join-Path $root 'lab' }
if (-not $GameRoots) {
    $GameRoots = @(
        (Join-Path ${env:ProgramFiles(x86)} 'Steam\steamapps\common'),
        (Join-Path $env:ProgramFiles 'Steam\steamapps\common'),
        (Join-Path $env:ProgramFiles 'Epic Games'),
        (Join-Path $env:ProgramFiles(x86) 'Ubisoft\Ubisoft Game Launcher\games'),
        (Join-Path $env:ProgramFiles 'XboxGames')
    ) | Where-Object { $_ }
}
if (-not $GameIds) { $GameIds = @((Get-Content -LiteralPath (Join-Path $root 'data/games.json') -Raw -Encoding UTF8 | ConvertFrom-Json).id) }
if ($GameIds.Count -eq 1 -and $GameIds[0].Contains(',')) { $GameIds = @($GameIds[0] -split '\s*,\s*') }
$gameCatalog = @(Get-Content -LiteralPath (Join-Path $root 'data/games.json') -Raw -Encoding UTF8 | ConvertFrom-Json)
$unknown = @($GameIds | Where-Object { $_ -notin $gameCatalog.id })
if ($unknown.Count) { throw "ID(s) de jogo desconhecido(s): $($unknown -join ', ')" }

$installed = [Collections.Generic.List[object]]::new()
foreach ($game in $gameCatalog | Where-Object { $_.id -in $GameIds }) {
    foreach ($gameRoot in $GameRoots | Where-Object { Test-Path -LiteralPath $_ -PathType Container }) {
        foreach ($folderName in $game.folders) {
            $folder = Join-Path $gameRoot $folderName
            if (-not (Test-Path -LiteralPath $folder -PathType Container)) { continue }
            foreach ($file in Get-ChildItem -LiteralPath $folder -Filter '*.exe' -File -Recurse -ErrorAction SilentlyContinue) {
                if (@($game.executables | Where-Object { $file.Name -like $_ }).Count) {
                    $installed.Add([ordered]@{ id = $game.id; name = $game.name; executable = $file.FullName; antiCheat = $game.antiCheat })
                }
            }
        }
    }
}
$installed = @($installed | Sort-Object id, executable -Unique)
$date = Get-Date -Format 'yyyy-MM-dd'
$directory = Join-Path ([IO.Path]::GetFullPath($ResultsRoot)) (Join-Path 'jogos' $date)
$resultPath = Join-Path $directory 'resultado.json'

$warning = 'NUNCA use a conta principal. Use apenas uma conta Windows e contas do jogo autorizadas para teste; não entre em partidas ranqueadas nem envie dados de conta.'
Write-Warning $warning
if ($WhatIfPreference) {
    Write-Output "Jogos da matriz encontrados nas raízes informadas: $($installed.Count)"
    foreach ($game in $installed) { Write-Output "Plano P-09: preview --jogo $($game.id) --json; snapshot; aplicar preset de teste; abrir manualmente; medir; reverter; comparar bytes ($($game.executable))" }
    if ($installed.Count -eq 0) { Write-Output 'Nenhum executável de jogo encontrado nas raízes; o teste fake pode fornecer uma raiz temporária.' }
    Write-Output "Destino planejado: $resultPath. WhatIf: não inicia app, jogo, monitor nem grava arquivos."
    [void] $PSCmdlet.ShouldProcess($resultPath, 'executar teste de preset em conta isolada')
    return
}

if (-not $IUnderstandThisIsATestAccount) { throw 'Confirme -IUnderstandThisIsATestAccount somente em uma conta dedicada para teste.' }
if (-not $TestAccountName -or $TestAccountName -cne $env:USERNAME) { throw 'TestAccountName precisa coincidir com a conta Windows de teste conectada.' }
if (-not (Test-Path -LiteralPath $ExePath -PathType Leaf)) { throw "Executável NOVAIS boost não encontrado: $ExePath" }
if (-not $installed.Count) { throw 'Nenhum jogo da matriz foi encontrado; informe GameRoots com as pastas de instalação.' }
if (Test-Path -LiteralPath $resultPath) { throw "Resultado já existe; use outro ResultsRoot: $resultPath" }
$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'Execute como administrador da conta dedicada de teste.' }

$dataDirectory = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::CommonApplicationData)) 'NOVAIS boost'
$ownerSid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$backupDirectory = Join-Path $dataDirectory 'backups'
if (Test-Path -LiteralPath $backupDirectory) {
    $active = Get-ChildItem -LiteralPath $backupDirectory -Directory -ErrorAction SilentlyContinue | ForEach-Object {
        $statePath = Join-Path $_.FullName 'state.json'
        if (Test-Path -LiteralPath $statePath) {
            $state = Get-Content -LiteralPath $statePath -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($state.Owner -eq $ownerSid -and -not $state.Closed -and @($state.Tweaks).Count -gt 0) { $statePath }
        }
    }
    if ($active) { throw 'A conta de teste tem um snapshot NOVAIS ativo. Reverta-o pelo aplicativo antes do kit; o kit não vai misturar histórico.' }
}
if (-not $PSCmdlet.ShouldProcess(($installed.id -join ', '), 'aplicar e reverter presets em conta de jogo de teste')) { return }

$presetsRoot = Join-Path $root 'data/games'
$records = [Collections.Generic.List[object]]::new()
$userRoot = [Environment]::GetFolderPath([Environment+SpecialFolder]::UserProfile)
$localAppData = [Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)
$documents = [Environment]::GetFolderPath([Environment+SpecialFolder]::MyDocuments)
$steamUserIds = @()
try {
    $steamPath = (Get-ItemProperty -LiteralPath 'HKCU:\Software\Valve\Steam' -ErrorAction Stop).SteamPath
    $userdata = Join-Path $steamPath 'userdata'
    if (Test-Path -LiteralPath $userdata) { $steamUserIds = @(Get-ChildItem -LiteralPath $userdata -Directory | Where-Object { $_.Name -match '^\d+$' -and $_.Name -ne '0' } | Select-Object -ExpandProperty Name) }
}
catch { }

function Resolve-PresetFiles([string] $GameId) {
    $presetPath = Join-Path $presetsRoot ($GameId + '.json')
    if (-not (Test-Path -LiteralPath $presetPath)) { return @() }
    $preset = Get-Content -LiteralPath $presetPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $found = [Collections.Generic.List[string]]::new()
    foreach ($entry in $preset.files) {
        $template = [string] $entry.path
        if ($template.Contains('{steamUserdata}')) {
            if ($steamUserIds.Count -ne 1) { throw "O preset $GameId usa Steam e exige exatamente uma conta de teste em userdata; encontradas: $($steamUserIds.Count)." }
            $template = $template.Replace('{steamUserdata}', (Join-Path (Join-Path $userdata $steamUserIds[0])))
        }
        $template = $template.Replace('{documents}', $documents)
        $resolved = [Environment]::ExpandEnvironmentVariables($template)
        if ($resolved -match '[*?]') {
            foreach ($match in Get-ChildItem -Path $resolved -File -ErrorAction SilentlyContinue) { $found.Add($match.FullName) }
        }
        elseif (Test-Path -LiteralPath $resolved -PathType Leaf) { $found.Add([IO.Path]::GetFullPath($resolved)) }
    }
    return @($found | Sort-Object -Unique)
}

function Test-BytesIdentical([byte[]] $Expected, [byte[]] $Actual) {
    if ($null -eq $Expected -or $null -eq $Actual -or $Expected.Length -ne $Actual.Length) { return $false }
    for ($offset = 0; $offset -lt $Expected.Length; $offset++) {
        if ($Expected[$offset] -ne $Actual[$offset]) { return $false }
    }
    return $true
}

$null = New-Item -ItemType Directory -Path $directory -Force
$backupRoot = Join-Path $directory 'backups'
$null = New-Item -ItemType Directory -Path $backupRoot -Force
try {
    foreach ($game in $installed) {
        $previewOutput = (& $ExePath --jogo $game.id --json 2>&1 | Out-String)
        $previewExit = $LASTEXITCODE
        if ($previewExit -ne 0) { throw "Preview --jogo $($game.id) falhou ($previewExit): $previewOutput" }
        $preview = $previewOutput | ConvertFrom-Json
        if (@($preview.plan.pending).Count -eq 0) {
            $records.Add([ordered]@{ game = $game; status = 'no-compatible-preset'; preview = $preview; files = @(); reason = 'O NOVAIS não encontrou arquivo de preset aplicável nesta instalação e versão.' })
            continue
        }
        $files = @(Resolve-PresetFiles $game.id)
        if (-not $files.Count) {
            $records.Add([ordered]@{ game = $game; status = 'preset-unavailable'; preview = $preview; files = @(); reason = 'Nenhum arquivo de preset existente foi resolvido nesta conta de teste.' })
            continue
        }

        $manifest = [Collections.Generic.List[object]]::new()
        $index = 0
        foreach ($path in $files) {
            $index++
            $backupFile = Join-Path $backupRoot ("$($game.id)-$index.bin")
            $bytes = [IO.File]::ReadAllBytes($path)
            [IO.File]::WriteAllBytes($backupFile, $bytes)
            $manifest.Add([ordered]@{ path = $path; backup = [IO.Path]::GetFileName($backupFile); sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash })
        }
        $applyOutput = $null
        $applyExit = $null
        $applied = $null
        $monitorOutput = $null
        $monitorExit = $null
        $monitorProcess = $null
        $monitorStdout = Join-Path $directory ($game.id + '-monitor.stdout.log')
        $monitorStderr = Join-Path $directory ($game.id + '-monitor.stderr.log')
        $csv = Join-Path $directory ($game.id + '-monitor.csv')
        $revertOutput = $null
        $revertExit = $null
        $comparisons = @()
        $pendingRecord = $null
        try {
            $applyOutput = (& $ExePath --jogo $game.id --confirmar --json 2>&1 | Out-String)
            $applyExit = $LASTEXITCODE
            if ($applyExit -ne 0) { throw "Aplicação do preset $($game.id) falhou ($applyExit): $applyOutput" }
            $applied = $applyOutput | ConvertFrom-Json
            if (-not $applied.report.applied) { throw "O app não aplicou nenhum preset para $($game.id); não abra o jogo." }

            Write-Warning "Jogo $($game.name), anti-cheat declarado: $($game.antiCheat). Abra manualmente somente com a conta autorizada de teste. Não use conta principal."
            $monitorArguments = @('--monitor', '--segundos', [string]$MonitorSeconds, '--csv', ('"' + $csv + '"'))
            $monitorProcess = Start-Process -FilePath $ExePath -ArgumentList $monitorArguments -PassThru -NoNewWindow -RedirectStandardOutput $monitorStdout -RedirectStandardError $monitorStderr
            Read-Host "Abra $($game.name) AGORA na conta de teste e rode a cena fixa enquanto o monitor coleta por $MonitorSeconds s; pressione Enter quando estiver pronto"
            if (-not $monitorProcess.WaitForExit(($MonitorSeconds + 45) * 1000)) {
                $monitorProcess.Kill()
                throw "Monitor excedeu o limite de espera para $($game.id)."
            }
            $monitorExit = $monitorProcess.ExitCode
            $monitorOutput = [ordered]@{ stdout = $monitorStdout; stderr = $monitorStderr }
        }
        finally {
            try { Read-Host 'Feche o jogo e confirme que está fechado; o kit vai reverter o snapshot deste usuário' | Out-Null } catch { }
            $revertOutput = (& $ExePath --reverter-tudo --confirmar 2>&1 | Out-String)
            $revertExit = $LASTEXITCODE
            $comparisons = @(foreach ($entry in $manifest) {
                $actualBytes = if (Test-Path -LiteralPath $entry.path -PathType Leaf) { [IO.File]::ReadAllBytes($entry.path) } else { $null }
                $actualHash = if ($null -ne $actualBytes) { (Get-FileHash -LiteralPath $entry.path -Algorithm SHA256).Hash } else { $null }
                $originalBytes = [IO.File]::ReadAllBytes((Join-Path $backupRoot $entry.backup))
                [ordered]@{ path = $entry.path; beforeSha256 = $entry.sha256; afterSha256 = $actualHash; matchesByteForByte = (Test-BytesIdentical $originalBytes $actualBytes) }
            })
            $pendingRecord = [ordered]@{ game = $game; status = $(if ($revertExit -eq 0 -and @($comparisons | Where-Object { -not $_.matchesByteForByte }).Count -eq 0) { 'reverted-byte-identical' } else { 'revert-verification-failed' }); preview = $preview; applyOutput = $applyOutput; applyExit = $applyExit; files = @($manifest); comparisons = @($comparisons); monitor = [ordered]@{ csv = $csv; exitCode = $monitorExit; output = $monitorOutput }; revert = [ordered]@{ exitCode = $revertExit; output = $revertOutput } }
        $records.Add($pendingRecord)
            $records | ConvertTo-Json -Depth 16 | Set-Content -LiteralPath (Join-Path $directory 'games.partial.json') -Encoding UTF8
        }
        if ($revertExit -ne 0 -or @($comparisons | Where-Object { -not $_.matchesByteForByte }).Count -gt 0) { throw "Reversão/checagem byte a byte falhou para $($game.id). Restaure o backup em $backupRoot." }
        if ($monitorExit -ne 0) { throw "Monitor falhou para $($game.id), mas a reversão byte a byte foi concluída." }
    }
}
catch {
    $records | ConvertTo-Json -Depth 16 | Set-Content -LiteralPath (Join-Path $directory 'games.partial.json') -Encoding UTF8
    throw
}

$result = [ordered]@{
    schemaVersion = 1; kitId = 'games'; evidenceId = 'P-09'; createdAt = [datetimeoffset]::UtcNow.ToString('o')
    status = 'pending-user-validation'; machine = [ordered]@{ name = $env:COMPUTERNAME; account = $env:USERNAME; accountSid = $ownerSid }
    warning = $warning; games = @($records); sample = $null
    pending = @('confirmar aceite/conta de teste do fornecedor para cada anti-cheat', 'anexar relatório de benchmark autorizado e N/IC/rodadas piores', 'revisar todas as comparações byte a byte')
}
$tempFile = Join-Path $directory ('.resultado-' + [guid]::NewGuid().ToString('N') + '.tmp')
try { $result | ConvertTo-Json -Depth 16 | Set-Content -LiteralPath $tempFile -Encoding UTF8; Move-Item -LiteralPath $tempFile -Destination $resultPath }
finally { if (Test-Path -LiteralPath $tempFile) { Remove-Item -LiteralPath $tempFile -Force } }
Write-Output "P-09 pendente salvo em $resultPath"
