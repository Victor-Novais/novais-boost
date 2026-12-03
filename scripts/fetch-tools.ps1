param()

$ErrorActionPreference = "Stop"
$toolsRoot = Split-Path $PSScriptRoot -Parent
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
    $cache = Join-Path $toolsRoot "artifacts\cache"
    [IO.Directory]::CreateDirectory($cache) | Out-Null
    $file = Join-Path $cache $presentMonFile
    if (-not (Test-Path -LiteralPath $file) -or (Get-Sha256 $file) -ne $presentMonSha256) {
        $download = "$file.$([guid]::NewGuid().ToString('N')).download"
        $protocol = [Net.ServicePointManager]::SecurityProtocol
        try {
            [Net.ServicePointManager]::SecurityProtocol = $protocol -bor [Net.SecurityProtocolType]::Tls12
            Write-Host "Baixando $presentMonUrl"
            Invoke-WebRequest -Uri $presentMonUrl -OutFile $download -UseBasicParsing -TimeoutSec 60
            $hash = Get-Sha256 $download
            if ($hash -ne $presentMonSha256) { throw "SHA256 do PresentMon não confere (esperado $presentMonSha256, recebido $hash)." }
            Move-Item -LiteralPath $download -Destination $file -Force
        }
        finally {
            [Net.ServicePointManager]::SecurityProtocol = $protocol
            if (Test-Path -LiteralPath $download) { Remove-Item -LiteralPath $download -Force }
        }
    }
    return $file
}

if ($MyInvocation.InvocationName -ne '.') { Get-PresentMon }
