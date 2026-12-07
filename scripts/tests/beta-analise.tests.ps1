$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$scriptPath = Join-Path $root 'scripts/beta-analise.ps1'
$sampleRoot = Join-Path $root 'beta/samples'
$tempRoot = Join-Path ([IO.Path]::GetTempPath()) ('novais-beta-analysis-' + [guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $tempRoot -Force

function Assert-True([bool] $Condition, [string] $Message) {
    if (-not $Condition) { throw $Message }
}

function Assert-Contains([string] $Text, [string] $Value, [string] $Message) {
    if (-not $Text.Contains($Value, [StringComparison]::OrdinalIgnoreCase)) { throw $Message }
}

try {
    $jsonOutput = Join-Path $tempRoot 'json-analysis.md'
    & $scriptPath -InputPath $sampleRoot -OutputPath $jsonOutput | Out-Null
    $jsonReport = Get-Content -LiteralPath $jsonOutput -Raw -Encoding UTF8
    Assert-Contains $jsonReport 'Execuções A/B válidas: **3**' 'The sample JSON reports were not counted.'
    Assert-Contains $jsonReport '| game-mode | 2 | 2 |' 'Failures from two distinct installations were not grouped.'
    Assert-Contains $jsonReport '| game-mode | 1 | 1 |' 'Already-set outcomes were not counted.'
    Assert-Contains $jsonReport 'SY-08' 'Explicit false-positive feedback was not attributed to the rule ID.'
    Assert-Contains $jsonReport 'exemplos fictícios' 'The example-data notice is missing.'
    Assert-Contains $jsonReport 'Desktop · AMD CPU · NVIDIA GPU' 'Hardware classes were not derived from JSON reports.'
    $planText = Get-Content -LiteralPath (Join-Path $root 'PLANO_9_5.md') -Raw -Encoding UTF8
    $highestBug = 0
    foreach ($match in [regex]::Matches($planText, 'BUG-(\d+)')) {
        $number = 0
        if ([int]::TryParse($match.Groups[1].Value, [ref]$number) -and $number -gt $highestBug) { $highestBug = $number }
    }
    $expectedBug = 'BUG-{0:D2}' -f ($highestBug + 1)
    Assert-Contains $jsonReport "| $expectedBug | game-mode | 2 | 2 |" 'Failures on two installations did not create the next BUG row.'
    Assert-True (-not $jsonReport.Contains('PC Exemplo')) 'The generated report exposed a PC name.'
    Assert-True (-not $jsonReport.Contains('11111111-2222-4333-8444-555555555555')) 'The generated report exposed an installation ID.'
    Assert-True (-not $jsonReport.Contains('falso positivo confirmado')) 'The generated report copied free-form feedback.'

    $csvDirectory = Join-Path $tempRoot 'csv'
    $null = New-Item -ItemType Directory -Path $csvDirectory -Force
    $executionRows = @(
        [pscustomobject]@{ data='2026-12-06T14:00:00Z'; ID='aaaaaaaa-1111-4222-8333-444444444444'; nome='CSV PC A'; versão='1.2.3'; CPU='AMD Ryzen 7 7800X3D'; GPU='NVIDIA GeForce RTX 4070'; RAM='32 GB'; Windows='Windows 11'; notebook='não'; nível='competitive'; 'ajustes no plano'=1; aplicados=1; verificados=1; 'já estavam'=0; pulados=0; falhas=1; 'saúde antes'=80; 'saúde depois'=82; 'problemas resolvidos'=1; 'GN-01'=2.4; IC='0.7–4.1 (95%)'; opinião='SY-08 falso positivo confirmado'; duração='00:01:00' },
        [pscustomobject]@{ data='2026-12-06T16:00:00Z'; ID='bbbbbbbb-2222-4333-8444-555555555555'; nome='CSV PC B'; versão='1.2.3'; CPU='AMD Ryzen 5 7600'; GPU='NVIDIA GeForce RTX 4060'; RAM='32 GB'; Windows='Windows 11'; notebook='não'; nível='competitive'; 'ajustes no plano'=1; aplicados=1; verificados=1; 'já estavam'=0; pulados=0; falhas=1; 'saúde antes'=80; 'saúde depois'=79; 'problemas resolvidos'=0; 'GN-01'=-1.2; IC='-2.2–-0.2 (95%)'; opinião='Falha de exemplo'; duração='00:01:00' }
    )
    $adjustmentRows = @(
        [pscustomobject]@{ data='2026-12-06T14:00:00Z'; ID='aaaaaaaa-1111-4222-8333-444444444444'; PC='CSV PC A'; 'ID execução'='2026-12-06T14:00:00Z'; ajuste='game-mode'; resultado='failed'; motivo='error' },
        [pscustomobject]@{ data='2026-12-06T16:00:00Z'; ID='bbbbbbbb-2222-4333-8444-555555555555'; PC='CSV PC B'; 'ID execução'='2026-12-06T16:00:00Z'; ajuste='game-mode'; resultado='failed'; motivo='error' },
        [pscustomobject]@{ data='2026-12-06T16:00:00Z'; ID='bbbbbbbb-2222-4333-8444-555555555555'; PC='CSV PC B'; 'ID execução'='2026-12-06T16:00:00Z'; ajuste='hags-on'; resultado='alreadySet'; motivo='' }
    )
    $executionCsv = Join-Path $csvDirectory 'Execuções.csv'
    $adjustmentsCsv = Join-Path $csvDirectory 'Ajustes.csv'
    $executionRows | Export-Csv -LiteralPath $executionCsv -Encoding utf8
    $adjustmentRows | Export-Csv -LiteralPath $adjustmentsCsv -Encoding utf8

    $csvOutput = Join-Path $tempRoot 'csv-analysis.md'
    & $scriptPath -InputPath @($executionCsv, $adjustmentsCsv) -OutputPath $csvOutput | Out-Null
    $csvReport = Get-Content -LiteralPath $csvOutput -Raw -Encoding UTF8
    Assert-Contains $csvReport '| game-mode | 2 | 2 |' 'The exported Adjustments CSV was not aggregated.'
    Assert-Contains $csvReport '| hags-on | 1 | 1 |' 'The already-set CSV outcome was not aggregated.'
    Assert-Contains $csvReport "| $expectedBug | game-mode | 2 | 2 |" 'CSV failures on two installations did not create a BUG row.'
    Assert-Contains $csvReport 'Desktop · AMD CPU · NVIDIA GPU' 'The execution index CSV did not produce a hardware class.'
    Assert-Contains $csvReport 'SY-08' 'The index CSV false-positive note was not detected.'
    Assert-True (-not $csvReport.Contains('CSV PC A')) 'The CSV analysis exposed a PC name.'
    Assert-True (-not $csvReport.Contains('aaaaaaaa-1111-4222-8333-444444444444')) 'The CSV analysis exposed an installation ID.'

    $singleOutput = Join-Path $tempRoot 'single-analysis.md'
    & $scriptPath -InputPath (Join-Path $sampleRoot 'alpha.json') -OutputPath $singleOutput | Out-Null
    $singleReport = Get-Content -LiteralPath $singleOutput -Raw -Encoding UTF8
    Assert-True (-not [regex]::IsMatch($singleReport, '\| BUG-\d+ \|')) 'One installation failure incorrectly created a BUG row.'

    $samePcDirectory = Join-Path $tempRoot 'same-pc'
    $null = New-Item -ItemType Directory -Path $samePcDirectory -Force
    $firstReport = Get-Content -LiteralPath (Join-Path $sampleRoot 'alpha.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $secondReport = Get-Content -LiteralPath (Join-Path $sampleRoot 'charlie.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $secondReport.identification.installationId = $firstReport.identification.installationId
    [IO.File]::WriteAllText((Join-Path $samePcDirectory 'first.json'), (ConvertTo-Json -InputObject $firstReport -Depth 32), [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText((Join-Path $samePcDirectory 'second.json'), (ConvertTo-Json -InputObject $secondReport -Depth 32), [Text.UTF8Encoding]::new($false))
    $samePcOutput = Join-Path $tempRoot 'same-pc-analysis.md'
    & $scriptPath -InputPath $samePcDirectory -OutputPath $samePcOutput | Out-Null
    $samePcAnalysis = Get-Content -LiteralPath $samePcOutput -Raw -Encoding UTF8
    Assert-True (-not [regex]::IsMatch($samePcAnalysis, '\| BUG-\d+ \|')) 'Repeated failures from one installation incorrectly created a BUG row.'

    $whatIfOutput = Join-Path $tempRoot 'whatif.md'
    & $scriptPath -InputPath $sampleRoot -OutputPath $whatIfOutput -WhatIf | Out-Null
    Assert-True (-not (Test-Path -LiteralPath $whatIfOutput)) 'WhatIf created the analysis report.'
    Write-Output 'Beta analysis tests passed (JSON, CSV, privacy aggregation, repeat-failure threshold, hardware classes, false-positive notes, and WhatIf).'
}
finally {
    $resolvedTemp = [IO.Path]::GetFullPath($tempRoot)
    $resolvedTempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if ($resolvedTemp.StartsWith($resolvedTempRoot, [StringComparison]::OrdinalIgnoreCase) -and
        (Test-Path -LiteralPath $resolvedTemp -PathType Container)) {
        Remove-Item -LiteralPath $resolvedTemp -Recurse -Force
    }
}
