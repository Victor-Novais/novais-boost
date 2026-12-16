$ErrorActionPreference = 'Stop'

$checker = Join-Path $PSScriptRoot '../check-nuget-vulnerabilities.ps1'
$tempRoot = [IO.Path]::GetFullPath((Join-Path ([IO.Path]::GetTempPath()) "novais-nuget-audit-$([Guid]::NewGuid().ToString('N'))"))
$tempBase = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
if (-not $tempRoot.StartsWith($tempBase, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'O diretório temporário do teste saiu de %TEMP%.'
}

New-Item -ItemType Directory -Path $tempRoot | Out-Null
try {
    $safeReportPath = Join-Path $tempRoot 'safe.json'
    @{
        version = 1
        projects = @(
            @{
                path = 'safe.csproj'
                frameworks = @(
                    @{
                        topLevelPackages = @(
                            @{ id = 'Safe.Package'; vulnerabilities = @(@{ severity = 'Moderate'; advisoryurl = 'https://example.invalid/advisory' }) }
                        )
                    }
                )
            }
        )
    } | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $safeReportPath
    $safeOutput = & $checker -ReportPath $safeReportPath
    if ($safeOutput -notmatch 'nenhuma vulnerabilidade HIGH ou CRITICAL') {
        throw 'O gate NuGet não aceitou o relatório sem achados HIGH/CRITICAL.'
    }

    $highReportPath = Join-Path $tempRoot 'high.json'
    @{
        version = 1
        projects = @(
            @{
                path = 'vulnerable.csproj'
                frameworks = @(
                    @{
                        transitivePackages = @(
                            @{ id = 'High.Package'; vulnerabilities = @(@{ severity = 'High'; advisoryurl = 'https://example.invalid/high' }) },
                            @{ id = 'Critical.Package'; vulnerabilities = @(@{ severity = 'Critical'; advisoryurl = 'https://example.invalid/critical' }) }
                        )
                    }
                )
            }
        )
    } | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $highReportPath

    $rejected = $false
    try {
        $null = & $checker -ReportPath $highReportPath
    }
    catch {
        $rejected = $_.Exception.Message -match 'HIGH/CRITICAL'
    }

    if (-not $rejected) {
        throw 'O gate NuGet não rejeitou os achados HIGH/CRITICAL.'
    }

    Write-Output 'NuGet security gate: aceitou apenas severidade abaixo de HIGH e rejeitou HIGH/CRITICAL transitivos.'
}
finally {
    Remove-Item -LiteralPath $tempRoot -Recurse -Force
}
