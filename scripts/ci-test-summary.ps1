[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string[]] $Directories
)

$ErrorActionPreference = 'Stop'
foreach ($directory in $Directories) {
    if (-not (Test-Path -LiteralPath $directory -PathType Container)) { continue }
    $project = Split-Path (Split-Path $directory -Parent) -Leaf
    foreach ($file in Get-ChildItem -LiteralPath $directory -Filter '*.trx' -File) {
        $report = [xml] (Get-Content -LiteralPath $file.FullName -Raw)
        foreach ($failure in $report.SelectNodes("//*[local-name()='UnitTestResult' and @outcome='Failed']")) {
            $message = $failure.SelectSingleNode(".//*[local-name()='ErrorInfo']/*[local-name()='Message']").InnerText
            $detail = "$($failure.testName) | $($message.Trim())" -replace '%', '%25' -replace '\r', '%0D' -replace '\n', '%0A'
            Write-Host "::error::$detail"
        }
    }
    $coveragePath = Join-Path $directory 'coverage.cobertura.xml'
    if (Test-Path -LiteralPath $coveragePath -PathType Leaf) {
        $coverage = [xml] (Get-Content -LiteralPath $coveragePath -Raw)
        $percent = [double]::Parse($coverage.DocumentElement.GetAttribute('line-rate'), [Globalization.CultureInfo]::InvariantCulture) * 100
        $message = "$project | Linhas: $($percent.ToString('0.00', [Globalization.CultureInfo]::InvariantCulture))%"
        Write-Host "::notice::$message"
        if ($env:GITHUB_STEP_SUMMARY) { Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Value "- $message" }
    }
}
