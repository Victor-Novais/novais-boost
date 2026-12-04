[CmdletBinding()]
param(
    [switch] $Atualizar,
    [switch] $ComTestes,
    [switch] $SoDiagnostico,
    [switch] $SemAtalhos,
    [switch] $Desinstalar,
    [switch] $ForcarSdkLocal,
    # F31.9: sem isto, o instalador prefere a release assinada desta versão, se existir e conferir.
    [switch] $SemRelease,
    [string] $UrlManifesto = "https://github.com/Victor-Novais/novais-boost/releases/latest/download/latest.json"
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$artifacts = Join-Path $root "artifacts"
$log = Join-Path $artifacts "install.log"
$utf8 = New-Object Text.UTF8Encoding($false)
$originalEncoding = [Console]::OutputEncoding
$originalProtocol = [Net.ServicePointManager]::SecurityProtocol
$originalCertificateSetting = $env:DOTNET_GENERATE_ASPNET_CERTIFICATE
$originalLogoSetting = $env:DOTNET_NOLOGO
$PSNativeCommandUseErrorActionPreference = $false

function Write-Step([string] $Message) {
    Write-Host $Message
    [IO.File]::AppendAllText($log, "[$(Get-Date -Format s)] $Message`r`n", $utf8)
}

function Write-CommandOutput {
    process {
        $line = [string] $_
        [IO.File]::AppendAllText($log, "$line`r`n", $utf8)
        Write-Host $line
    }
}

function Test-Sdk([string] $Path) {
    if (-not $Path -or -not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $false }
    # Ask the .NET host in the repository so it applies global.json and its roll-forward policy.
    $ErrorActionPreference = "Continue"
    $PSNativeCommandUseErrorActionPreference = $false
    $result = & $Path --version 2>&1
    $code = $LASTEXITCODE
    $result | Write-CommandOutput
    return ($code -eq 0 -and ($result -join "").Trim() -match '^\d+\.\d+\.\d+$')
}

function Get-Sdk {
    if (-not $ForcarSdkLocal) {
        $system = Get-Command dotnet.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($system -and (Test-Sdk $system.Source)) { return $system.Source }
    }

    $sdkDir = Join-Path $root ".dotnet"
    $local = Join-Path $sdkDir "dotnet.exe"
    if (Test-Sdk $local) { return $local }

    Write-Step "Instalando o SDK do .NET em .dotnet\ para este repositório."
    $installer = Join-Path $artifacts "dotnet-install.ps1"
    try {
        Invoke-WebRequest -Uri "https://dot.net/v1/dotnet-install.ps1" -OutFile $installer -UseBasicParsing -TimeoutSec 60
        Unblock-File -LiteralPath $installer
        $hostExe = (Get-Process -Id $PID).Path
        & $hostExe -NoProfile -ExecutionPolicy Bypass -File $installer -JSonFile (Join-Path $root "global.json") -InstallDir $sdkDir -Architecture x64 -NoPath *>&1 | Write-CommandOutput
        if ($LASTEXITCODE -ne 0 -or -not (Test-Sdk $local)) { throw "O SDK local não está utilizável." }
    }
    catch {
        throw "Falha ao instalar o SDK exigido pelo global.json. Tente novamente ou instale-o em https://dotnet.microsoft.com/download/dotnet/10.0. $($_.Exception.Message)"
    }
    return $local
}

function Test-Prerequisites([switch] $IncludingBuild) {
    $windows = Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion' -Name CurrentBuildNumber
    if ([int] $windows.CurrentBuildNumber -lt 22000) { throw "Use o Windows 11 (build 22000 ou mais recente)." }
    $architecture = [Runtime.InteropServices.RuntimeInformation]::OSArchitecture
    if ($architecture -eq "Arm64") { throw "Windows ARM64 ainda não suportado, previsto na F29." }
    if ($architecture -ne "X64") { throw "Use o Windows 11 x64." }
    if (-not $IncludingBuild) { return }
    $paths = @($root, [IO.Path]::GetTempPath(), $env:LOCALAPPDATA)
    if ($env:NUGET_PACKAGES) { $paths += $env:NUGET_PACKAGES }
    $drives = $paths | ForEach-Object { [IO.Path]::GetPathRoot([IO.Path]::GetFullPath($_)) } | Select-Object -Unique
    foreach ($path in $drives) {
        $drive = New-Object IO.DriveInfo($path)
        if ($drive.AvailableFreeSpace -lt 3GB) { throw "Libere pelo menos 3 GB em $path e tente novamente." }
    }
    try {
        Invoke-WebRequest -Uri "https://api.nuget.org/v3/index.json" -UseBasicParsing -TimeoutSec 15 | Out-Null
    }
    catch {
        throw "Não foi possível acessar o NuGet. Verifique a conexão ou o proxy e tente novamente. $($_.Exception.Message)"
    }
}

function Set-Shortcut([string] $Path, [string] $Exe, [string] $Directory) {
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($Path)
    $terminal = Get-Command wt.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($terminal) {
        $shortcut.TargetPath = $terminal.Source
        $shortcut.Arguments = "new-tab `"$Exe`""
    }
    else {
        $shortcut.TargetPath = $Exe
    }
    $shortcut.WorkingDirectory = $Directory
    $shortcut.IconLocation = "$Exe,0"
    $shortcut.Save()
}

Push-Location -LiteralPath $root
try {
    [IO.Directory]::CreateDirectory($artifacts) | Out-Null
    [Console]::OutputEncoding = $utf8
    [Net.ServicePointManager]::SecurityProtocol = $originalProtocol -bor [Net.SecurityProtocolType]::Tls12
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = "false"
    $env:DOTNET_NOLOGO = "true"
    Write-Step "NOVAIS boost · instalador (PowerShell $($PSVersionTable.PSVersion))"
    Get-ChildItem -LiteralPath $PSScriptRoot -Filter "*.ps1" -File | ForEach-Object { Unblock-File -LiteralPath $_.FullName }
    if ($Desinstalar -and ($Atualizar -or $ComTestes -or $SoDiagnostico -or $ForcarSdkLocal)) {
        throw "Execute -Desinstalar em um comando separado da atualização, dos testes e do diagnóstico."
    }
    Test-Prerequisites -IncludingBuild:(-not $Desinstalar)

    $install = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) "Programs\NOVAIS boost"
    $installedExe = Join-Path $install "NOVAIS boost.exe"
    $shortcuts = @('Programs', 'DesktopDirectory') | ForEach-Object {
        Join-Path ([Environment]::GetFolderPath($_)) "NOVAIS boost.lnk"
    }
    if ($Desinstalar) {
        if (Test-Path -LiteralPath $install) {
            if ((Get-Item -LiteralPath $install -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
                throw "A pasta instalada é um link. Verifique o destino em $install antes de desinstalar."
            }
            if (-not (Test-Path -LiteralPath $installedExe -PathType Leaf)) {
                throw "Executável instalado ausente. Rode INSTALAR.cmd para restaurá-lo antes de desinstalar."
            }
            Write-Step "Abrindo a desinstalação. Responda às perguntas na janela do NOVAIS boost."
            $process = Start-Process -FilePath $installedExe -ArgumentList '--desinstalar' -WorkingDirectory $root -Verb RunAs -Wait -PassThru -WindowStyle Normal
            if ($process.ExitCode -ne 0) { throw "A desinstalação retornou código $($process.ExitCode). Verifique a mensagem do aplicativo e tente novamente." }
            Remove-Item -LiteralPath $install -Recurse -Force
        }
        foreach ($shortcut in $shortcuts) {
            if (Test-Path -LiteralPath $shortcut) { Remove-Item -LiteralPath $shortcut -Force }
        }
        Write-Step "Desinstalação concluída."
        exit 0
    }

    if ($Atualizar) {
        if (Test-Path -LiteralPath (Join-Path $root ".git")) {
            if (-not (Get-Command git.exe -CommandType Application -ErrorAction SilentlyContinue)) {
                throw "Instale o Git ou baixe e extraia um ZIP atualizado."
            }
            Write-Step "Atualizando o clone com git pull --ff-only."
            # Git sends progress and some success messages to stderr on both Windows shells.
            & { $ErrorActionPreference = "Continue"; git.exe pull --ff-only 2>&1 } | Write-CommandOutput
            if ($LASTEXITCODE -ne 0) { throw "git pull falhou. Confira a conexão e o estado do clone com git status." }
        }
        else { Write-Step "Código extraído de um ZIP. Para atualizar os fontes, baixe um ZIP novo." }
    }

    # F31.9: when the release for this exact version exists, is signed and matches its SHA256, install it instead of building from source.
    if (-not $SoDiagnostico -and -not $ComTestes -and -not $SemRelease) {
        . (Join-Path $PSScriptRoot "release-install.ps1")
        $version = ([xml] [IO.File]::ReadAllText((Join-Path $root "Directory.Build.props"))).Project.PropertyGroup.Version
        $release = Get-SignedRelease -Version $version -ManifestUrl $UrlManifesto -Destination (Join-Path $artifacts "release")
        if ($release) {
            Write-Step "Release assinada $version verificada (SHA256 e assinatura digital). Instalando sem compilar."
            [IO.Directory]::CreateDirectory($install) | Out-Null
            Get-ChildItem -LiteralPath $release -File | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $install -Force }
            if (-not $SemAtalhos) { foreach ($shortcut in $shortcuts) { Set-Shortcut $shortcut $installedExe $install } }
            Write-Step "Instalado em $install. Abrindo o aplicativo."
            Start-Process -FilePath $installedExe -WorkingDirectory $install -WindowStyle Normal
            exit 0
        }
        Write-Step "Nenhuma release assinada confere com esta versão: compilando a partir do código."
    }
    Write-Step "Verificando o SDK do .NET."
    $sdk = Get-Sdk
    Write-Step "Compilando o NOVAIS boost."
    & (Join-Path $PSScriptRoot "build.ps1") -Runtime win-x64 -Dotnet $sdk -SkipTests:(-not $ComTestes) -DiagnosticBuild:$SoDiagnostico *>&1 | Write-CommandOutput
    $publish = Join-Path $artifacts "publish"
    if ($SoDiagnostico) { $publish = Join-Path $artifacts "diagnostic-publish" }
    $publishedExe = Join-Path $publish "NOVAIS boost.exe"
    if (-not (Test-Path -LiteralPath $publishedExe -PathType Leaf)) { throw "Executável ausente após a compilação. Confira o log e tente novamente." }

    if ($SoDiagnostico) {
        Write-Step "Executando o diagnóstico somente leitura."
        & $publishedExe --diagnostico *>&1 | Write-CommandOutput
        if ($LASTEXITCODE -ne 0) { throw "O diagnóstico retornou código $LASTEXITCODE. Confira a mensagem do aplicativo." }
    }
    else {
        [IO.Directory]::CreateDirectory($install) | Out-Null
        Get-ChildItem -LiteralPath $publish -Force | ForEach-Object {
            Copy-Item -LiteralPath $_.FullName -Destination $install -Recurse -Force
        }
        if (-not $SemAtalhos) {
            foreach ($shortcut in $shortcuts) { Set-Shortcut $shortcut $installedExe $install }
        }
        Write-Step "Instalado em $install. Abrindo o aplicativo."
        Start-Process -FilePath $installedExe -WorkingDirectory $install -WindowStyle Normal
    }
    Write-Step "Concluído. Log em $log"
}
catch {
    $message = "Falha: $($_.Exception.Message)"
    if (Test-Path -LiteralPath $log) {
        [IO.File]::AppendAllText($log, "$message`r`n", $utf8)
        Write-Host "Últimas linhas de $log" -ForegroundColor Yellow
        Get-Content -LiteralPath $log -Encoding UTF8 -Tail 20 | Write-Host
    }
    Write-Host $message -ForegroundColor Red
    Write-Host "Confira o log, corrija o problema indicado e execute INSTALAR.cmd novamente." -ForegroundColor Yellow
    exit 1
}
finally {
    [Console]::OutputEncoding = $originalEncoding
    [Net.ServicePointManager]::SecurityProtocol = $originalProtocol
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = $originalCertificateSetting
    $env:DOTNET_NOLOGO = $originalLogoSetting
    Pop-Location
}
