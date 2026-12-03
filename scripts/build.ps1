<#
.SYNOPSIS
    Compila, testa e publica o NOVAIS boost como um único .exe.
.EXAMPLE
    pwsh .\scripts\build.ps1 -Version 1.0.1
    pwsh .\scripts\build.ps1 -Version 1.0.1 -CertificateThumbprint ABC123...   # assina o exe (certificado OV/EV)
    pwsh .\scripts\build.ps1 -Version 1.0.1 -TrustedSigningMetadata .\signing.json -TrustedSigningDlib C:\tools\Azure.CodeSigning.Dlib.dll
#>
param(
    [string] $Version,
    [string] $CertificateThumbprint,
    [string] $TimestampUrl = "http://timestamp.digicert.com",
    # Azure Trusted Signing (20.1): metadata.json { Endpoint, CodeSigningAccountName, CertificateProfileName } + Azure.CodeSigning.Dlib.dll
    [string] $TrustedSigningMetadata,
    [string] $TrustedSigningDlib,
    [string] $Repository = "Victor-Novais/novais-boost",
    [switch] $SkipTests,
    [ValidateSet("win-x64", "win-arm64")]
    [string] $Runtime = "win-x64",
    [string] $Dotnet = "dotnet",
    [switch] $DiagnosticBuild
)
$ErrorActionPreference = "Stop"
$Dotnet = (Get-Command -Name $Dotnet -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$root = Split-Path $PSScriptRoot -Parent
if (-not $Version) { $Version = ([xml] [IO.File]::ReadAllText((Join-Path $root "Directory.Build.props"))).Project.PropertyGroup.Version }
$output = Join-Path $root "artifacts\publish"
if ($DiagnosticBuild) { $output = Join-Path $root "artifacts\diagnostic-publish" }

# PresentMon (Intel, licença MIT) embutido em tools\. Versão e SHA256 fixos: iguais a PresentMonTool no Core
# (o teste BuildScriptDownloadsThePinnedPresentMon confere). Para atualizar, troque os dois lugares.
$presentMonVersion = "2.6.0"
$presentMonSha256 = "b2a706bc6ad475749e3b7e3409263aa1e6906d45bdcf993f6dbc0f660188f1af"
$presentMonFile = "PresentMon-$presentMonVersion-x64.exe"
$presentMonUrl = "https://github.com/GameTechDev/PresentMon/releases/download/v$presentMonVersion/$presentMonFile"

function Get-Sha256([string] $Path) {
    $algorithm = [Security.Cryptography.SHA256]::Create()
    try {
        $stream = [IO.File]::OpenRead($Path)
        try { return [BitConverter]::ToString($algorithm.ComputeHash($stream)).Replace("-", "") }
        finally { $stream.Dispose() }
    }
    finally { $algorithm.Dispose() }
}

function Get-PresentMon {
    $cache = Join-Path $root "artifacts\cache"
    New-Item -ItemType Directory -Force $cache | Out-Null
    $file = Join-Path $cache $presentMonFile
    if (-not (Test-Path -LiteralPath $file) -or (Get-Sha256 $file) -ne $presentMonSha256) {
        Write-Host "Baixando $presentMonUrl"
        Invoke-WebRequest -Uri $presentMonUrl -OutFile "$file.download" -UseBasicParsing
        $hash = Get-Sha256 "$file.download"
        if ($hash -ne $presentMonSha256) {
            Remove-Item -LiteralPath "$file.download" -Force
            throw "SHA256 do PresentMon não confere (esperado $presentMonSha256, recebido $hash)."
        }
        Move-Item -LiteralPath "$file.download" -Destination $file -Force
    }
    return $file
}

Push-Location $root
try {
    # Windows locks active executables. Check them before removing any part of the existing package.
    $directories = @($output)
    if (-not $DiagnosticBuild) { $directories += (Join-Path $root "dist") }
    foreach ($directory in $directories) {
        foreach ($name in "NOVAIS boost.exe", "NOVAIS boost GUI.exe") {
            $existing = Join-Path $directory $name
            if (Test-Path -LiteralPath $existing -PathType Leaf) {
                try { [IO.File]::Open($existing, 'Open', 'ReadWrite', 'None').Dispose() }
                catch { throw "Feche o executável ou verifique as permissões de $existing e tente novamente." }
            }
        }
    }

    if (-not $SkipTests) {
        & $Dotnet build NovaisBoost.slnx -c Release -warnaserror -p:Version=$Version
        if ($LASTEXITCODE) { throw "Falha na compilação." }
        & $Dotnet test NovaisBoost.slnx -c Release --no-build
        if ($LASTEXITCODE) { throw "Testes falharam." }
    }

    if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Recurse -Force }
    & $Dotnet publish src/NovaisBoost.App -c Release -r $Runtime -o $output -warnaserror -p:Version=$Version -p:EnableCompressionInSingleFile=true
    if ($LASTEXITCODE) { throw "Falha na publicação." }

    $exe = Join-Path $output "NOVAIS boost.exe"
    Move-Item -LiteralPath (Join-Path $output "NovaisBoost.App.exe") -Destination $exe -Force

    # F22: graphical interface, same Core and adapters, published next to the terminal exe.
    $guiOutput = Join-Path $root "artifacts\gui"
    if (Test-Path -LiteralPath $guiOutput) { Remove-Item -LiteralPath $guiOutput -Recurse -Force }
    & $Dotnet publish src/NovaisBoost.Gui -c Release -r $Runtime -o $guiOutput -warnaserror -p:Version=$Version -p:EnableCompressionInSingleFile=true
    if ($LASTEXITCODE) { throw "Falha na publicação da interface gráfica." }
    $gui = Join-Path $output "NOVAIS boost GUI.exe"
    Move-Item -LiteralPath (Join-Path $guiOutput "NovaisBoost.Gui.exe") -Destination $gui -Force

    if ($Runtime -eq "win-x64") {
        $tools = Join-Path $output "tools"
        New-Item -ItemType Directory -Force $tools | Out-Null
        Copy-Item -LiteralPath (Get-PresentMon) -Destination (Join-Path $tools $presentMonFile) -Force
    }
    Copy-Item -LiteralPath (Join-Path $root "THIRD_PARTY_NOTICES.md") -Destination $output -Force

    if ($CertificateThumbprint -or $TrustedSigningMetadata) {
        $signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" | Sort-Object FullName -Descending | Select-Object -First 1
        if (-not $signtool) { throw "signtool.exe não encontrado (instale o Windows SDK)." }
        if ($TrustedSigningMetadata) {
            if (-not $TrustedSigningDlib) { throw "Informe -TrustedSigningDlib (Azure.CodeSigning.Dlib.dll)." }
            & $signtool.FullName sign /v /fd SHA256 /tr "http://timestamp.acs.microsoft.com" /td SHA256 /dlib $TrustedSigningDlib /dmdf $TrustedSigningMetadata $exe $gui
        }
        else {
            & $signtool.FullName sign /sha1 $CertificateThumbprint /fd SHA256 /tr $TimestampUrl /td SHA256 $exe $gui
        }
        if ($LASTEXITCODE) { throw "Falha na assinatura." }
    }
    else {
        Write-Warning "Exe NÃO assinado: o SmartScreen vai alertar e a atualização automática recusa versões sem assinatura."
    }

    $hash = Get-Sha256 $exe
    $checksums = @("$hash  NOVAIS boost.exe")
    if ($Runtime -eq "win-x64") { $checksums += "$($presentMonSha256.ToUpperInvariant())  tools\$presentMonFile" }
    Set-Content -LiteralPath (Join-Path $output "SHA256.txt") -Value $checksums -Encoding ascii

    # 20.3: manifest for the automatic update. Upload "NOVAIS boost.exe" (GitHub renames it NOVAIS.boost.exe) and latest.json
    # to the release v$Version; the app reads https://github.com/$Repository/releases/latest/download/latest.json.
    $manifest = [ordered]@{
        version = $Version
        url = "https://github.com/$Repository/releases/download/v$Version/NOVAIS.boost.exe"
        sha256 = $hash
        notes = "Veja o CHANGELOG.md da versão $Version."
    }
    $manifest | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output "latest.json") -Encoding utf8
    if (-not $DiagnosticBuild) {
        $dist = Join-Path $root "dist"
        if (Test-Path -LiteralPath $dist) { Remove-Item -LiteralPath $dist -Recurse -Force }
        Copy-Item -LiteralPath $output -Destination $dist -Recurse -Force
    }
    Write-Host "Pronto: $exe ($([math]::Round((Get-Item $exe).Length / 1MB)) MB)  SHA256 $hash"
}
finally {
    Pop-Location
}
