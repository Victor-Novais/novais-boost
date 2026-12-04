<#
.SYNOPSIS
    F31.7: consulta o VirusTotal pelo SHA256 do exe e falha se mais de uma engine o marcar. Sem a chave (VT_API_KEY) ou sem resultado
    ainda, só avisa: o envio ao WDSI da Microsoft e o primeiro envio ao VirusTotal são manuais (docs/DISTRIBUICAO.md).
#>
param(
    [Parameter(Mandatory)] [string] $File,
    [string] $ApiKeyVariable = "VT_API_KEY",
    [int] $MaxDetections = 1
)
$ErrorActionPreference = "Stop"

function Get-DetectionCount([string] $Json) {
    $stats = ($Json | ConvertFrom-Json).data.attributes.last_analysis_stats
    return [int] $stats.malicious + [int] $stats.suspicious
}

if ($MyInvocation.InvocationName -eq ".") { return }   # dot-sourced by the tests
$key = [Environment]::GetEnvironmentVariable($ApiKeyVariable)
if (-not $key) { Write-Warning "Sem ${ApiKeyVariable}: reputação não conferida."; exit 0 }
$hash = (Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash.ToLowerInvariant()
try {
    $response = Invoke-RestMethod -Uri "https://www.virustotal.com/api/v3/files/$hash" -Headers @{ "x-apikey" = $key } -TimeoutSec 30
}
catch {
    Write-Warning "O VirusTotal ainda não conhece $hash. Envie o arquivo uma vez pelo site e rode de novo."
    exit 0
}
$count = Get-DetectionCount ($response | ConvertTo-Json -Depth 8)
Write-Host "VirusTotal: $count detecção(ões) para $hash."
if ($count -gt $MaxDetections) { throw "Mais de $MaxDetections detecção(ões) no VirusTotal: investigue antes de publicar." }
