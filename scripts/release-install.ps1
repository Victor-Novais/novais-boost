<#
.SYNOPSIS
    F31.9: baixa a release assinada da versão do repositório e só a entrega se tudo conferir. Usado pelo bootstrap.ps1 (dot-sourced).
    Devolve a pasta com os arquivos verificados, ou $null (e o motivo em Write-Verbose) para o bootstrap compilar do código.
#>

function Get-FileSha256([string] $Path) {
    $algorithm = [Security.Cryptography.SHA256]::Create()
    try {
        $stream = [IO.File]::OpenRead($Path)
        try { return [BitConverter]::ToString($algorithm.ComputeHash($stream)).Replace("-", "") }
        finally { $stream.Dispose() }
    }
    finally { $algorithm.Dispose() }
}

function Get-SignedRelease {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)] [string] $Version,
        [Parameter(Mandatory)] [string] $ManifestUrl,
        [Parameter(Mandatory)] [string] $Destination,
        # Trocáveis nos testes: baixar (url, arquivo) e verificar a assinatura (arquivo) -> objeto com Status.
        [scriptblock] $Download = { param($Url, $File) Invoke-WebRequest -Uri $Url -OutFile $File -UseBasicParsing -TimeoutSec 60 },
        [scriptblock] $Signature = { param($File) Get-AuthenticodeSignature -LiteralPath $File }
    )
    $work = Join-Path $Destination ([guid]::NewGuid().ToString("N"))
    try {
        if ($ManifestUrl -notmatch '^https://') { Write-Verbose "O manifesto precisa ser https."; return $null }
        [IO.Directory]::CreateDirectory($work) | Out-Null
        $manifestFile = Join-Path $work "latest.json"
        & $Download $ManifestUrl $manifestFile
        $manifest = Get-Content -LiteralPath $manifestFile -Raw | ConvertFrom-Json
        if ($manifest.version -ne $Version) { Write-Verbose "A release publicada é $($manifest.version), não $Version."; return $null }

        $files = @(@{ Name = "NOVAIS boost.exe"; Url = $manifest.url; Sha256 = $manifest.sha256 })
        # The graphical exe has its own manifest next to latest.json. If it is missing the terminal exe is still installed.
        try {
            $guiFile = Join-Path $work "latest-gui.json"
            & $Download ($ManifestUrl -replace 'latest\.json$', 'latest-gui.json') $guiFile
            $guiManifest = Get-Content -LiteralPath $guiFile -Raw | ConvertFrom-Json
            if ($guiManifest.version -eq $Version) { $files += @{ Name = "NOVAIS boost GUI.exe"; Url = $guiManifest.url; Sha256 = $guiManifest.sha256 } }
        }
        catch { Write-Verbose "Sem manifesto da interface gráfica: instalando só o terminal." }
        $verified = Join-Path $work "ok"
        [IO.Directory]::CreateDirectory($verified) | Out-Null
        foreach ($item in $files) {
            if ($item.Url -notmatch '^https://') { Write-Verbose "URL de download sem https para $($item.Name)."; return $null }
            if ($item.Sha256 -notmatch '^[0-9A-Fa-f]{64}$') { Write-Verbose "SHA256 inválido para $($item.Name)."; return $null }
            $file = Join-Path $verified $item.Name
            & $Download $item.Url $file
            if ((Get-FileSha256 $file) -ne $item.Sha256.ToUpperInvariant()) { Write-Verbose "O SHA256 de $($item.Name) não confere."; return $null }
            if ((& $Signature $file).Status -ne "Valid") { Write-Verbose "A assinatura digital de $($item.Name) não é válida."; return $null }
        }
        $final = Join-Path $Destination "verified"
        if (Test-Path -LiteralPath $final) { Remove-Item -LiteralPath $final -Recurse -Force }
        Move-Item -LiteralPath $verified -Destination $final
        return $final
    }
    catch {
        Write-Verbose "Release indisponível: $($_.Exception.Message)"
        return $null
    }
    finally {
        if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
    }
}
