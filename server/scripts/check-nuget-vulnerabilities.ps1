param(
    [string]$ReportPath
)

$ErrorActionPreference = 'Stop'

if ($ReportPath) {
    $reportText = Get-Content -LiteralPath $ReportPath -Raw
}
else {
    $solutionPath = Join-Path $PSScriptRoot '../NovaisBoost.Server.sln'
    $dotnetOutput = & dotnet list $solutionPath package --vulnerable --include-transitive --format json
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet list package terminou com código $LASTEXITCODE."
    }

    $reportText = $dotnetOutput -join [Environment]::NewLine
}

try {
    $report = ConvertFrom-Json -InputObject $reportText -AsHashtable
}
catch {
    throw "A saída JSON de dotnet list package não pôde ser lida: $($_.Exception.Message)"
}

if ($null -eq $report -or $null -eq $report.projects) {
    throw 'O relatório NuGet não contém a lista esperada de projetos.'
}

$highFindings = [System.Collections.Generic.List[string]]::new()
function Find-HighNuGetVulnerabilities {
    param(
        [Parameter(Mandatory)]$Node,
        [string]$PackageId = ''
    )

    if ($null -eq $Node) {
        return
    }

    if ($Node -is [System.Collections.IDictionary]) {
        if ($Node.Contains('id') -and $Node['id'] -is [string]) {
            $PackageId = $Node['id']
        }

        foreach ($key in $Node.Keys) {
            if ($key -eq 'vulnerabilities') {
                foreach ($vulnerability in @($Node[$key])) {
                    $severity = [string]$vulnerability.severity
                    if ($severity -in @('High', 'Critical', 'HIGH', 'CRITICAL')) {
                        $advisory = [string]$vulnerability.advisoryurl
                        if (-not $advisory) {
                            $advisory = [string]$vulnerability.advisoryUrl
                        }

                        $highFindings.Add("$severity $PackageId $advisory")
                    }
                }

                continue
            }

            Find-HighNuGetVulnerabilities -Node $Node[$key] -PackageId $PackageId
        }

        return
    }

    if ($Node -is [System.Collections.IEnumerable] -and $Node -isnot [string]) {
        foreach ($item in $Node) {
            Find-HighNuGetVulnerabilities -Node $item -PackageId $PackageId
        }
    }
}

Find-HighNuGetVulnerabilities -Node $report
if ($highFindings.Count -gt 0) {
    throw "Encontradas $($highFindings.Count) vulnerabilidades NuGet HIGH/CRITICAL:`n$($highFindings -join "`n")"
}

Write-Output 'NuGet: nenhuma vulnerabilidade HIGH ou CRITICAL encontrada em dependências diretas ou transitivas.'
