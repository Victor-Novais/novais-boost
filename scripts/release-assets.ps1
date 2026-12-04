<#
.SYNOPSIS
    F31.6/F31.8: gera, a partir dos executáveis já publicados, os arquivos de uma release: SHA256SUMS.txt, latest.json, SBOM CycloneDX
    e os manifestos do winget e do Scoop. Não baixa nem publica nada: só escreve na pasta de saída.
.EXAMPLE
    pwsh .\scripts\release-assets.ps1 -Version 1.2.3 -Directory .\artifacts\publish -Output .\artifacts\release
#>
param(
    [Parameter(Mandatory)] [string] $Version,
    [Parameter(Mandatory)] [string] $Directory,
    [Parameter(Mandatory)] [string] $Output,
    [string] $Repository = "Victor-Novais/novais-boost",
    # Base das URLs de download. Vazio = GitHub Releases. Preencher quando P-06 definir a hospedagem.
    [string] $DownloadBaseUrl,
    [string] $ManifestUrl,
    # project.assets.json do projeto principal, de onde sai a lista de componentes do SBOM.
    [string] $Assets,
    # Para o SBOM ser reproduzível: data do commit da release (ISO 8601, UTC).
    [string] $Timestamp = "1970-01-01T00:00:00Z",
    [string] $Publisher = "Victor-Novais",
    # P-04 (licença) ainda não foi decidida: o manifesto diz isso em vez de inventar uma licença.
    [string] $License = "Proprietary"
)
$ErrorActionPreference = "Stop"
$Version = $Version.TrimStart("v")
if ($Version -notmatch '^\d+\.\d+\.\d+(\.\d+)?$') { throw "Versão inválida: $Version" }
if (-not $DownloadBaseUrl) { $DownloadBaseUrl = "https://github.com/$Repository/releases/download/v$Version" }
$DownloadBaseUrl = $DownloadBaseUrl.TrimEnd("/")
if ($DownloadBaseUrl -notmatch '^https://') { throw "A URL de download precisa ser https." }

function Get-Sha256([string] $Path) {
    $algorithm = [Security.Cryptography.SHA256]::Create()
    try {
        $stream = [IO.File]::OpenRead($Path)
        try { return [BitConverter]::ToString($algorithm.ComputeHash($stream)).Replace("-", "") }
        finally { $stream.Dispose() }
    }
    finally { $algorithm.Dispose() }
}

function Write-Utf8([string] $Path, [string] $Text) {
    [IO.Directory]::CreateDirectory((Split-Path $Path -Parent)) | Out-Null
    [IO.File]::WriteAllText($Path, $Text.Replace("`r`n", "`n"), (New-Object Text.UTF8Encoding($false)))
}

$exe = Join-Path $Directory "NOVAIS boost.exe"
$gui = Join-Path $Directory "NOVAIS boost GUI.exe"
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Não achei $exe." }
[IO.Directory]::CreateDirectory($Output) | Out-Null

# GitHub troca espaços por pontos no nome do arquivo enviado.
$exeAsset = "NOVAIS.boost.exe"
$guiAsset = "NOVAIS.boost.GUI.exe"
$exeHash = Get-Sha256 $exe
$sums = @("$exeHash  $exeAsset")
$guiHash = $null
if (Test-Path -LiteralPath $gui -PathType Leaf) {
    $guiHash = Get-Sha256 $gui
    $sums += "$guiHash  $guiAsset"
}
Write-Utf8 (Join-Path $Output "SHA256SUMS.txt") (($sums -join "`n") + "`n")

# latest.json: a URL do manifesto é configurável (settings.json > updates.manifestUrl); o conteúdo segue o mesmo formato de sempre.
$latest = [ordered]@{
    version = $Version
    url = "$DownloadBaseUrl/$exeAsset"
    sha256 = $exeHash
    notes = "Veja o CHANGELOG.md da versão $Version."
}
Write-Utf8 (Join-Path $Output "latest.json") ((ConvertTo-Json $latest) + "`n")
# Same shape for the graphical exe. It is a separate file because installed versions reject unknown fields in latest.json.
if ($guiHash) {
    $latestGui = [ordered]@{ version = $Version; url = "$DownloadBaseUrl/$guiAsset"; sha256 = $guiHash; notes = $latest.notes }
    Write-Utf8 (Join-Path $Output "latest-gui.json") ((ConvertTo-Json $latestGui) + "`n")
}

# SBOM CycloneDX 1.5 a partir do project.assets.json (pacotes NuGet, com versão e hash) + PresentMon.
$components = [System.Collections.Generic.List[object]]::new()
if ($Assets -and (Test-Path -LiteralPath $Assets -PathType Leaf)) {
    $json = Get-Content -LiteralPath $Assets -Raw | ConvertFrom-Json
    foreach ($property in ($json.libraries.PSObject.Properties | Sort-Object Name)) {
        if ($property.Value.type -ne "package") { continue }
        $name, $packageVersion = $property.Name -split "/", 2
        $entry = [ordered]@{ type = "library"; name = $name; version = $packageVersion; purl = "pkg:nuget/$name@$packageVersion" }
        if ($property.Value.sha512) {
            $entry.hashes = @([ordered]@{ alg = "SHA-512"; content = ([BitConverter]::ToString([Convert]::FromBase64String($property.Value.sha512)).Replace("-", "").ToLowerInvariant()) })
        }
        $components.Add($entry)
    }
}
$components.Add([ordered]@{ type = "application"; name = "PresentMon"; version = "2.6.0"
    purl = "pkg:github/GameTechDev/PresentMon@v2.6.0"
    hashes = @([ordered]@{ alg = "SHA-256"; content = "b2a706bc6ad475749e3b7e3409263aa1e6906d45bdcf993f6dbc0f660188f1af" }) })
$serial = [guid]::new([Security.Cryptography.MD5]::HashData([Text.Encoding]::UTF8.GetBytes("novais-boost-$Version-$exeHash"))).ToString()
$sbom = [ordered]@{
    bomFormat = "CycloneDX"
    specVersion = "1.5"
    serialNumber = "urn:uuid:$serial"
    version = 1
    metadata = [ordered]@{
        timestamp = $Timestamp
        component = [ordered]@{ type = "application"; name = "NOVAIS boost"; version = $Version; hashes = @([ordered]@{ alg = "SHA-256"; content = $exeHash.ToLowerInvariant() }) }
    }
    components = $components
}
Write-Utf8 (Join-Path $Output "sbom.cdx.json") ((ConvertTo-Json $sbom -Depth 8) + "`n")

# winget: três arquivos (versão, instalador portátil e localização), formato 1.6.
$id = "NOVAIS.boost"
$wingetDirectory = Join-Path $Output "winget"
$homepage = "https://github.com/$Repository"
Write-Utf8 (Join-Path $wingetDirectory "$id.yaml") @"
PackageIdentifier: $id
PackageVersion: $Version
DefaultLocale: pt-BR
ManifestType: version
ManifestVersion: 1.6.0
"@
Write-Utf8 (Join-Path $wingetDirectory "$id.installer.yaml") @"
PackageIdentifier: $id
PackageVersion: $Version
InstallerType: portable
Commands:
- novais-boost
Installers:
- Architecture: x64
  InstallerUrl: $DownloadBaseUrl/$exeAsset
  InstallerSha256: $exeHash
ManifestType: installer
ManifestVersion: 1.6.0
"@
Write-Utf8 (Join-Path $wingetDirectory "$id.locale.pt-BR.yaml") @"
PackageIdentifier: $id
PackageVersion: $Version
PackageLocale: pt-BR
Publisher: $Publisher
PublisherUrl: $homepage
PackageName: NOVAIS boost
PackageUrl: $homepage
License: $License
ShortDescription: Otimizador de PC para Windows 11, para jogadores competitivos e streamers, com backup e reversão.
Moniker: novais-boost
ManifestType: defaultLocale
ManifestVersion: 1.6.0
"@

# Scoop.
$scoop = [ordered]@{
    version = $Version
    description = "Otimizador de PC para Windows 11, para jogadores competitivos e streamers, com backup e reversão."
    homepage = $homepage
    license = $License
    url = "$DownloadBaseUrl/$exeAsset#/novais-boost.exe"
    hash = $exeHash.ToLowerInvariant()
    bin = "novais-boost.exe"
    checkver = "github"
    autoupdate = [ordered]@{ url = "https://github.com/$Repository/releases/download/v`$version/$exeAsset#/novais-boost.exe" }
}
Write-Utf8 (Join-Path $Output "scoop\novais-boost.json") ((ConvertTo-Json $scoop -Depth 4) + "`n")

Write-Host "Arquivos da release $Version em $Output"
