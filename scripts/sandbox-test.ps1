[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$sandbox = Join-Path $env:windir 'System32\WindowsSandbox.exe'
if (-not (Test-Path -LiteralPath $sandbox -PathType Leaf)) {
    Write-Host 'Windows Sandbox indisponível. Se sua edição do Windows for compatível, ative Área Restrita do Windows em Recursos do Windows e reinicie.'
    exit 3
}
$feature = Get-CimInstance Win32_OptionalFeature -Filter "Name='Containers-DisposableClientVM'"
if ($feature.InstallState -ne 1) {
    Write-Host 'Windows Sandbox não está ativo. Abra Recursos do Windows, habilite Área Restrita do Windows e reinicie.'
    exit 3
}

$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root ('artifacts\sandbox-' + [guid]::NewGuid().ToString('N'))
$inputs = Join-Path $work 'input'
$results = Join-Path $work 'results'
[IO.Directory]::CreateDirectory($inputs) | Out-Null
[IO.Directory]::CreateDirectory($results) | Out-Null
$archive = Join-Path $inputs 'source.zip'
git -C $root archive --format=zip --output=$archive HEAD
if ($LASTEXITCODE -ne 0) { throw 'Não foi possível arquivar o HEAD com git archive.' }

$guest = @'
$ErrorActionPreference = 'Stop'
$destination = Join-Path $env:USERPROFILE 'Área de Trabalho\NOVAIS boost'
$timer = [Diagnostics.Stopwatch]::StartNew()
$exitCode = 1
$crlf = $false
$failure = $null
try {
    Expand-Archive -LiteralPath 'C:\NovaisInput\source.zip' -DestinationPath $destination
    $cmd = [IO.File]::ReadAllText((Join-Path $destination 'INSTALAR.cmd'))
    $crlf = $cmd.Contains("`r`n") -and $cmd -notmatch '(?<!\r)\n|\r(?!\n)'
    if (-not $crlf) { throw 'O INSTALAR.cmd do ZIP não usa CRLF.' }
    Push-Location -LiteralPath $destination
    try {
        cmd.exe /d /c 'call .\INSTALAR.cmd -SoDiagnostico -SemAtalhos < nul'
        $exitCode = $LASTEXITCODE
    }
    finally { Pop-Location }
}
catch { $failure = $_.Exception.Message }
finally {
    $installerLog = Join-Path $destination 'artifacts\install.log'
    $logTail = if (Test-Path -LiteralPath $installerLog) { @(Get-Content -LiteralPath $installerLog -Encoding UTF8 -Tail 30) }
    $installed = if (Test-Path -LiteralPath $installerLog) {
        [bool](Select-String -LiteralPath $installerLog -SimpleMatch 'Instalando o SDK do .NET em .dotnet')
    } else { $false }
    $result = [ordered]@{
        exitCode = $exitCode
        elapsedSeconds = [math]::Round($timer.Elapsed.TotalSeconds, 2)
        localSdk = Test-Path -LiteralPath (Join-Path $destination '.dotnet\dotnet.exe') -PathType Leaf
        sdkInstalled = $installed
        cmdCrlf = $crlf
        error = $failure
        logTail = @($logTail | Where-Object { $null -ne $_ })
    }
    $result | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath 'C:\NovaisResults\resultado.tmp' -Encoding UTF8
    Move-Item -LiteralPath 'C:\NovaisResults\resultado.tmp' -Destination 'C:\NovaisResults\resultado.json'
}
'@
[IO.File]::WriteAllText((Join-Path $inputs 'run-test.ps1'), $guest, (New-Object Text.UTF8Encoding($true)))
$inputXml = [Security.SecurityElement]::Escape($inputs)
$resultXml = [Security.SecurityElement]::Escape($results)
$configuration = @"
<Configuration>
  <Networking>Enable</Networking>
  <MappedFolders>
    <MappedFolder><HostFolder>$inputXml</HostFolder><SandboxFolder>C:\NovaisInput</SandboxFolder><ReadOnly>true</ReadOnly></MappedFolder>
    <MappedFolder><HostFolder>$resultXml</HostFolder><SandboxFolder>C:\NovaisResults</SandboxFolder><ReadOnly>false</ReadOnly></MappedFolder>
  </MappedFolders>
  <LogonCommand><Command>powershell.exe -NoProfile -ExecutionPolicy Bypass -File C:\NovaisInput\run-test.ps1</Command></LogonCommand>
</Configuration>
"@
$wsb = Join-Path $work 'teste.wsb'
[IO.File]::WriteAllText($wsb, $configuration, (New-Object Text.UTF8Encoding($true)))
Start-Process -FilePath $sandbox -ArgumentList ('"' + $wsb + '"') -WindowStyle Hidden
$resultFile = Join-Path $results 'resultado.json'
$wait = [Diagnostics.Stopwatch]::StartNew()
while (-not (Test-Path -LiteralPath $resultFile) -and $wait.Elapsed.TotalMinutes -lt 15) {
    Start-Sleep -Seconds 1
}
if (-not (Test-Path -LiteralPath $resultFile)) { throw "O Sandbox não retornou o resultado em 15 minutos. Confira $work." }
$result = Get-Content -LiteralPath $resultFile -Encoding UTF8 -Raw | ConvertFrom-Json
Write-Host "Sandbox em $($result.elapsedSeconds) s. Código $($result.exitCode). SDK local $($result.localSdk). CRLF $($result.cmdCrlf)."
Write-Host "Resultado em $resultFile"
if ($result.exitCode -ne 0 -or -not $result.localSdk -or -not $result.sdkInstalled -or -not $result.cmdCrlf -or $result.error) {
    if ($result.error) { Write-Host $result.error }
    $result.logTail | Write-Host
    exit 1
}
exit 0
