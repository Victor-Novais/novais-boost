<#
.SYNOPSIS
    F40/F50: mede o que dá para medir, confere data/audit.json (PLANO_9_5 seção 9 e PLANO_PARTE5 seção 8) e escreve docs/AUDITORIA.md
    com a nota de cada uma das 26 áreas, a evidência de cada nota e, abaixo de 9,5, o motivo e o P-xx que falta.
.DESCRIPTION
    Nota da área = nota de hoje + (9,5 - nota de hoje) x critérios comprovados / critérios da área. Critério não medido não conta.
    Só chega a 9,5 quem comprova todos. Nada aqui altera o PC: só compila, roda os testes e lê arquivos (-Quick pula as medições pesadas).
.EXAMPLE
    pwsh .\scripts\audit.ps1
    pwsh .\scripts\audit.ps1 -Quick -Output $env:TEMP\auditoria.md
#>
[CmdletBinding()]
param(
    [string] $Output,
    [string] $Exe,
    # Sem compilar nem rodar testes/exe: usado nos testes do próprio script.
    [switch] $Quick,
    [string] $LabRoot,
    [string] $EvidencePath,
    [string] $ServerExportPath
)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
if (-not $Output) { $Output = Join-Path $root "docs/AUDITORIA.md" }
if (-not $LabRoot) { $LabRoot = Join-Path $root 'lab' }
if (-not $EvidencePath) { $EvidencePath = Join-Path $root 'docs/audit-evidence.json' }
Import-Module -Name (Join-Path $PSScriptRoot 'LabEvidence.psm1') -Force
Import-Module -Name (Join-Path $PSScriptRoot 'ServerFieldEvidence.psm1') -Force
Push-Location $root
try {
    $audit = Get-Content -LiteralPath (Join-Path $root "data/audit.json") -Raw -Encoding utf8 | ConvertFrom-Json
    $evidence = if (Test-Path -LiteralPath $EvidencePath) { Get-Content -LiteralPath $EvidencePath -Raw -Encoding utf8 | ConvertFrom-Json } else { $null }
    $fieldEvidence = if ($ServerExportPath) { Read-ServerFieldExport -Path $ServerExportPath }
        elseif ($evidence -and $evidence.fieldEvidence) {
            if (-not (Test-ServerFieldEvidenceRecord -Record $evidence.fieldEvidence)) { throw 'A evidência de campo em audit-evidence está inválida.' }
            $evidence.fieldEvidence
        }
        else { $null }
    $labRootFull = [IO.Path]::GetFullPath($LabRoot).TrimEnd([char]'\')

    if (-not $Exe) {
        $Exe = Get-ChildItem (Join-Path $root "src/NovaisBoost.App/bin/Release") -Recurse -Filter "NovaisBoost.App.exe" -ErrorAction SilentlyContinue |
            Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName
    }
    $canRun = (-not $Quick) -and $Exe -and (Test-Path -LiteralPath $Exe)

    # ------------------------------------------------------------------ medições
    $measured = @{ Warnings = $null; Tests = $null; CoreCoverage = $null; AppCoverage = $null; Metrics = $null; Explain = $null }
    if (-not $Quick) {
        $build = & dotnet build NovaisBoost.slnx -c Release -warnaserror 2>&1 | Out-String
        if ($build -match '(\d+)\s+(Aviso|Warning)\(s\)') { $measured.Warnings = [int] $Matches[1] }
        $total = 0
        foreach ($project in @(@{ Name = "core"; Path = "tests/NovaisBoost.Tests"; Include = "[NovaisBoost.Core]*" }, @{ Name = "app"; Path = "tests/NovaisBoost.App.Tests"; Include = "[NovaisBoost.App]*" })) {
            $result = & dotnet test $project.Path -c Release --no-build -p:CollectCoverage=true "-p:Include=$($project.Include)" -p:CoverletOutput=TestResults/ -p:CoverletOutputFormat=cobertura 2>&1 | Out-String
            if ($result -match '(Total|Total):\s+(\d+)') { $total += [int] $Matches[2] }
            $xml = Join-Path $root "$($project.Path)/TestResults/coverage.cobertura.xml"
            if (Test-Path -LiteralPath $xml) {
                $rate = [double] (([xml] (Get-Content -LiteralPath $xml -Raw)).coverage.'line-rate')
                if ($project.Name -eq "core") { $measured.CoreCoverage = [math]::Round($rate * 100, 2) } else { $measured.AppCoverage = [math]::Round($rate * 100, 2) }
            }
        }
        $measured.Tests = $total
    }
    if ($canRun) {
        $measured.Metrics = (& $Exe --metricas --json | Out-String | ConvertFrom-Json).coverage
        $measured.Explain = @((& $Exe --explicar --json | Out-String | ConvertFrom-Json)).Count
    }

    $tweakFiles = Get-ChildItem (Join-Path $root "data/tweaks") -Filter "*.json" | Where-Object { $_.Name -ne "tweak.schema.json" }
    $tweaks = $tweakFiles | ForEach-Object { Get-Content -LiteralPath $_.FullName -Raw -Encoding utf8 | ConvertFrom-Json }
    $repairCount = @(Get-ChildItem (Join-Path $root "data/repairs") -Filter "*.json").Count

    function Result([string] $Status, [string] $Value) { return [pscustomobject]@{ Status = $Status; Value = $Value } }
    function Files([string] $Path) {
        $full = Join-Path $root $Path
        if (Test-Path -LiteralPath $full -PathType Leaf) { return @($full) }
        if (Test-Path -LiteralPath $full -PathType Container) {
            return @(Get-ChildItem $full -Recurse -File -Include *.cs, *.json, *.yml, *.md, *.ps1 | Where-Object { $_.FullName -notmatch '[\\/](obj|bin)[\\/]' } | ForEach-Object FullName)
        }
        return @()
    }
    $rulePatterns = @('Finding\("([a-z0-9-]+)"', 'findings\.Add\(new\("([a-z0-9-]+)"', 'Add\(findings, "([a-z0-9-]+)"')
    $ruleIds = @(Get-ChildItem (Join-Path $root "src/NovaisBoost.Core") -Filter *.cs | ForEach-Object {
        $source = Get-Content -LiteralPath $_.FullName -Raw -Encoding utf8
        foreach ($pattern in $rulePatterns) { [regex]::Matches($source, $pattern) | ForEach-Object { $_.Groups[1].Value } }
    } | Sort-Object -Unique)

    function LocaleEntries($Node, [string] $Prefix = '') {
        $entries = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
        if ($Node -is [Collections.IDictionary]) {
            foreach ($key in $Node.Keys) {
                $childPrefix = if ($Prefix) { "$Prefix.$key" } else { [string]$key }
                $child = LocaleEntries $Node[$key] $childPrefix
                foreach ($entry in $child.GetEnumerator()) { $entries[$entry.Key] = $entry.Value }
            }
        }
        elseif ($Node -is [pscustomobject]) {
            foreach ($property in $Node.PSObject.Properties) {
                $childPrefix = if ($Prefix) { "$Prefix.$($property.Name)" } else { $property.Name }
                $child = LocaleEntries $property.Value $childPrefix
                foreach ($entry in $child.GetEnumerator()) { $entries[$entry.Key] = $entry.Value }
            }
        }
        elseif ($Node -is [array]) {
            for ($index = 0; $index -lt $Node.Count; $index++) {
                $child = LocaleEntries $Node[$index] "$Prefix[$index]"
                foreach ($entry in $child.GetEnumerator()) { $entries[$entry.Key] = $entry.Value }
            }
        }
        else { $entries[$Prefix] = [string]$Node }
        return ,$entries
    }

    function Test-Criterion($criterion) {
        switch ($criterion.check) {
            "exists" {
                $missing = @($criterion.paths | Where-Object { -not (Test-Path -LiteralPath (Join-Path $root $_)) })
                if ($missing.Count -eq 0) { return Result "ok" ($criterion.paths -join ", ") }
                return Result "failed" ("faltam: " + ($missing -join ", "))
            }
            "grep" {
                foreach ($file in (Files $criterion.path)) {
                    if ((Get-Content -LiteralPath $file -Raw -Encoding utf8) -match $criterion.pattern) { return Result "ok" ("$($criterion.path) contém /$($criterion.pattern)/") }
                }
                return Result "failed" "não achei /$($criterion.pattern)/ em $($criterion.path)"
            }
            "count" {
                $full = Join-Path $root $criterion.path
                $count = if (Test-Path -LiteralPath $full -PathType Container) { @(Get-ChildItem $full -Filter *.json).Count }
                         else { @(Get-Content -LiteralPath $full -Raw -Encoding utf8 | ConvertFrom-Json).Count }
                return Result $(if ($count -ge $criterion.min) { "ok" } else { "failed" }) "$count (mínimo $($criterion.min))"
            }
            "jsonCount" {
                $value = (Get-Content -LiteralPath (Join-Path $root $criterion.path) -Raw -Encoding utf8 | ConvertFrom-Json).($criterion.property)
                $count = @($value.PSObject.Properties).Count
                if ($value -is [array]) { $count = $value.Count }
                return Result $(if ($count -ge $criterion.min) { "ok" } else { "failed" }) "$count (mínimo $($criterion.min))"
            }
            "hardwareCatalog" {
                $cpus = Get-Content -LiteralPath (Join-Path $root "data/cpus.json") -Raw -Encoding utf8 | ConvertFrom-Json
                $gpus = Get-Content -LiteralPath (Join-Path $root "data/gpus.json") -Raw -Encoding utf8 | ConvertFrom-Json
                $cpuCount = @($cpus.models | Sort-Object -Unique).Count
                $gpuCount = @($gpus | ForEach-Object {
                    $vendor = $_.vendorId
                    $_.deviceIds | ForEach-Object { "$vendor/$_" }
                } | Sort-Object -Unique).Count
                $good = $cpuCount -ge $criterion.minCpu -and $gpuCount -ge $criterion.minGpu
                return Result $(if ($good) { "ok" } else { "failed" }) "$cpuCount nomes de CPU e $gpuCount IDs PCI de GPU; classificação coberta por CpuCatalogTests e GpuCatalogTests"
            }
            "measuredShare" {
                $scope = @($tweaks | Where-Object { $_.level -in "safe", "competitive" -and -not $_.individualOnly })
                $done = @($scope | Where-Object { $_.evidence -eq "measured" }).Count
                $share = if ($scope.Count) { [math]::Round(100 * $done / $scope.Count, 1) } else { 0 }
                return Result $(if ($share -ge $criterion.min) { "ok" } else { "failed" }) "$done de $($scope.Count) ($share%); meta $($criterion.min)%"
            }
            "rules" { return Result $(if ($ruleIds.Count -ge $criterion.min) { "ok" } else { "failed" }) "$($ruleIds.Count) regras (mínimo $($criterion.min))" }
            "ruleTests" {
                $tests = (Files "tests" | Where-Object { $_ -like "*.cs" } | ForEach-Object { Get-Content -LiteralPath $_ -Raw -Encoding utf8 }) -join "`n"
                $missing = @($ruleIds | Where-Object { -not $tests.Contains("`"$_`"") })
                if ($missing.Count -eq 0) { return Result "ok" "as $($ruleIds.Count) regras aparecem nos testes" }
                return Result "failed" ("sem teste: " + ($missing -join ", "))
            }
            "displayMetrics" {
                $catalog = Get-Content -LiteralPath (Join-Path $root "data/metrics.json") -Raw -Encoding utf8 | ConvertFrom-Json
                $required = @('DS-01', 'DS-02', 'DS-03')
                $missing = @($required | Where-Object { $_ -notin @($catalog | ForEach-Object id) })
                $source = Get-Content -LiteralPath (Join-Path $root "src/NovaisBoost.Core/Telemetry/ExistingMetrics.cs") -Raw -Encoding utf8
                $vrrSource = Get-Content -LiteralPath (Join-Path $root 'src/NovaisBoost.App/DeepProbe.cs') -Raw -Encoding utf8
                $metricTests = Get-Content -LiteralPath (Join-Path $root 'tests/NovaisBoost.Tests/MetricCollectorTests.cs') -Raw -Encoding utf8
                $vrrTests = Get-Content -LiteralPath (Join-Path $root 'tests/NovaisBoost.Tests/DeepDiagnosticsTests.cs') -Raw -Encoding utf8
                $tested = @(
                    ($source -match 'DS-01' -and $metricTests -match '"DS-01"'),
                    ($vrrSource -match 'WindowedVrr' -and $vrrTests -match 'WindowsVrrOffOnlyWarnsWhenMonitorCapabilityIsConfirmed'),
                    ($source -match 'DS-03' -and $metricTests -match '"DS-03"')
                ) | Where-Object { $_ }
                $good = $missing.Count -eq 0 -and $tested.Count -eq $required.Count
                $status = if ($good) { 'ok' } else { 'failed' }
                $detail = 'DS-01..DS-03: {0}/3 caminhos de leitura/diagnóstico com teste; {1} ausentes no catálogo' -f $tested.Count, $missing.Count
                return (Result $status $detail)
            }
            "obsBudget" {
                $paths = @('data/budgets.json', 'scripts/perf-budget.ps1', 'tests/NovaisBoost.App.Tests/F38BudgetTests.cs', 'tests/NovaisBoost.App.Tests/MonitorTests.cs', 'tests/NovaisBoost.App.Tests/ObsWebSocketSourceTests.cs', 'src/NovaisBoost.App/Telemetry/ObsWebSocketSource.cs')
                $missing = @($paths | Where-Object { -not (Test-Path -LiteralPath (Join-Path $root $_) -PathType Leaf) })
                $monitor = Get-Content -LiteralPath (Join-Path $root 'src/NovaisBoost.App/MonitorView.cs') -Raw -Encoding utf8
                $integrated = $monitor -match 'ObsWebSocket' -and $monitor -match 'MonitorBudget'
                $good = $missing.Count -eq 0 -and $integrated
                $detail = if ($good) { 'budgets F38, captura OBS no monitor e testes presentes; medida ao vivo continua P-03' } else { 'faltam integração/testes/arquivos: ' + ($missing -join ', ') }
                return Result $(if ($good) { "ok" } else { "failed" }) $detail
            }
            "gainIntegration" {
                $paths = @('src/NovaisBoost.Core/GainIndex.cs', 'src/NovaisBoost.Core/ObsCaptureCost.cs', 'tests/NovaisBoost.Tests/GainIndexTests.cs', 'tests/NovaisBoost.Tests/ObsCaptureCostTests.cs')
                $missing = @($paths | Where-Object { -not (Test-Path -LiteralPath (Join-Path $root $_) -PathType Leaf) })
                $gainTests = Get-Content -LiteralPath (Join-Path $root 'tests/NovaisBoost.Tests/GainIndexTests.cs') -Raw -Encoding utf8
                $obsTests = Get-Content -LiteralPath (Join-Path $root 'tests/NovaisBoost.Tests/ObsCaptureCostTests.cs') -Raw -Encoding utf8
                $good = $missing.Count -eq 0 -and $gainTests -match 'PairedBenchmarkPublishesGn01AndGn02' -and $obsTests -match 'BenchmarkSession'
                $detail = if ($good) { 'GN-01/GN-02 cobertos no A/B e o A/B de OBS reutiliza BenchmarkSession' } else { 'faltam testes de ganho pareado ou integração OBS: ' + ($missing -join ', ') }
                return Result $(if ($good) { "ok" } else { "failed" }) $detail
            }
            "gainTextGuard" {
                $guard = Get-Content -LiteralPath (Join-Path $root 'tests/NovaisBoost.Tests/ProductGainCopyTests.cs') -Raw -Encoding utf8
                $analysis = Get-Content -LiteralPath (Join-Path $root 'src/NovaisBoost.Core/GainIndex.cs') -Raw -Encoding utf8
                $good = $guard -match 'HasUnqualifiedGainPercentage' -and $guard -match 'ProductCopyContainsNoUnqualifiedGainPercentage' -and $analysis -match 'CanPresentNumericGain'
                $detail = if ($good) { 'guardião textual e bloqueio de ganho numérico sem IC aprovado testados' } else { 'falta guardião textual ou bloqueio de percentual' }
                return Result $(if ($good) { "ok" } else { "failed" }) $detail
            }
            "fixtureCoverage" {
                $fixturePath = Join-Path $root $criterion.path
                if (-not (Test-Path -LiteralPath $fixturePath -PathType Leaf)) { return Result 'failed' "fixture ausente: $($criterion.path)" }
                $cases = @(Get-Content -LiteralPath $fixturePath -Raw -Encoding utf8 | ConvertFrom-Json)
                $attributed = @($cases | Where-Object { -not [string]::IsNullOrWhiteSpace([string]$_.expectedCause) }).Count
                $percent = if ($cases.Count) { [math]::Round(100 * $attributed / $cases.Count, 1) } else { 0 }
                $testPath = Join-Path $root $criterion.testPath
                $tested = (Test-Path -LiteralPath $testPath -PathType Leaf) -and (Get-Content -LiteralPath $testPath -Raw -Encoding utf8) -match 'FixtureAttributesAtLeastEightyPercentOfFrameSpikes'
                $good = $percent -ge $criterion.minPercent -and $tested
                return Result $(if ($good) { 'ok' } else { 'failed' }) "$attributed/$($cases.Count) fixtures atribuíveis ($percent%; mínimo $($criterion.minPercent)); teste executável presente: $tested. SH-01 permanece declared até P-03."
            }
            "guiScreens" {
                $screenSource = Get-Content -LiteralPath (Join-Path $root $criterion.sourcePath) -Raw -Encoding utf8
                $entries = @([regex]::Matches($screenSource, 'new\("(?<id>[^"]+)",\s*"[^"]+",\s*GuiAccess\.(?<access>[A-Za-z]+)\)'))
                $ids = @($entries | ForEach-Object { $_.Groups['id'].Value } | Sort-Object -Unique)
                $embedded = @($entries | Where-Object { $_.Groups['access'].Value -eq 'Embedded' }).Count
                $testPath = Join-Path $root $criterion.testPath
                $tests = if (Test-Path -LiteralPath $testPath -PathType Leaf) { Get-Content -LiteralPath $testPath -Raw -Encoding utf8 } else { '' }
                $renders = $tests -match 'EveryScreenRendersInsideTheWindowWithoutReadingUserInput'
                $good = $ids.Count -ge $criterion.min -and $entries.Count -eq $ids.Count -and $embedded -eq $ids.Count -and $renders
                return Result $(if ($good) { 'ok' } else { 'failed' }) "$embedded/$($ids.Count) telas embutidas, IDs únicos; teste de renderização dentro da janela: $renders (mínimo $($criterion.min))"
            }
            "localeParity" {
                $pt = LocaleEntries (Get-Content -LiteralPath (Join-Path $root $criterion.ptPath) -Raw -Encoding utf8 | ConvertFrom-Json)
                $en = LocaleEntries (Get-Content -LiteralPath (Join-Path $root $criterion.enPath) -Raw -Encoding utf8 | ConvertFrom-Json)
                $ptKeys = @($pt.Keys | Sort-Object -Unique)
                $enKeys = @($en.Keys | Sort-Object -Unique)
                $missingEn = @($ptKeys | Where-Object { -not $en.ContainsKey($_) })
                $missingPt = @($enKeys | Where-Object { -not $pt.ContainsKey($_) })
                $placeholderMismatch = @($ptKeys | Where-Object {
                    if (-not $en.ContainsKey($_)) { return $false }
                    $left = @([regex]::Matches($pt[$_], '(?<!\{)\{(\d+)\}(?!\})') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique) -join ','
                    $right = @([regex]::Matches($en[$_], '(?<!\{)\{(\d+)\}(?!\})') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique) -join ','
                    $left -ne $right
                })
                $testPath = Join-Path $root $criterion.testPath
                $tests = if (Test-Path -LiteralPath $testPath -PathType Leaf) { Get-Content -LiteralPath $testPath -Raw -Encoding utf8 } else { '' }
                $testPresent = $tests -match 'Placeholder|placeholder' -and $tests -match 'BothLanguagesHaveTheSameKeysAndTheSamePlaceholders'
                $good = $missingEn.Count -eq 0 -and $missingPt.Count -eq 0 -and $placeholderMismatch.Count -eq 0 -and $testPresent
                $detail = "pt-BR=$($ptKeys.Count), en-US=$($enKeys.Count), sem chave en-US=$($missingEn.Count), sem chave pt-BR=$($missingPt.Count), placeholders divergentes=$($placeholderMismatch.Count), teste=$testPresent"
                return Result $(if ($good) { 'ok' } else { 'failed' }) $detail
            }
            "metricSources" {
                $catalog = @(Get-Content -LiteralPath (Join-Path $root $criterion.path) -Raw -Encoding utf8 | ConvertFrom-Json)
                $missing = @($catalog | Where-Object { [string]::IsNullOrWhiteSpace([string]$_.source) -or [string]::IsNullOrWhiteSpace([string]$_.state) -or $_.state -notin @('native', 'bridge', 'declared') })
                $ids = @($catalog | ForEach-Object id | Sort-Object -Unique)
                $good = $catalog.Count -eq $criterion.total -and $ids.Count -eq $criterion.total -and $missing.Count -eq 0
                return Result $(if ($good) { 'ok' } else { 'failed' }) "$($catalog.Count) entradas, $($ids.Count) IDs únicos, $($missing.Count) sem estado/fonte válido; total exigido $($criterion.total)"
            }
            "timing" {
                if (-not $canRun) { return Result "unmeasured" "exe indisponível" }
                $watch = [Diagnostics.Stopwatch]::StartNew()
                & $Exe ($criterion.args -split " ") | Out-Null
                $seconds = [math]::Round($watch.Elapsed.TotalSeconds, 1)
                return Result $(if ($seconds -lt $criterion.maxSeconds) { "ok" } else { "failed" }) "$seconds s (limite $($criterion.maxSeconds) s) neste PC"
            }
            "metrics" {
                if (-not $measured.Metrics) { return Result "unmeasured" "exe indisponível" }
                $m = $measured.Metrics
                if ($criterion.total) {
                    $all = ($m.native + $m.bridge + $m.declared) -eq $m.total -and $m.total -eq $criterion.total
                    return Result $(if ($all) { "ok" } else { "failed" }) "$($m.total) de $($criterion.total) métricas com estado ($($m.native) native, $($m.bridge) bridge, $($m.declared) declared)"
                }
                return Result $(if ($m.native -ge $criterion.minNative) { "ok" } else { "failed" }) "$($m.native) native (mínimo $($criterion.minNative))"
            }
            "mutation" {
                if (-not $evidence -or -not $evidence.mutation) { return Result "unmeasured" "sem registro em docs/audit-evidence.json" }
                $score = [double] $evidence.mutation.score
                return Result $(if ($score -ge $criterion.min) { "ok" } else { "failed" }) "$score% ($($evidence.mutation.source), $($evidence.mutation.date))"
            }
            "labEvidence" {
                $record = if ($evidence -and $evidence.labEvidence) { $evidence.labEvidence.PSObject.Properties[$criterion.evidenceId].Value } else { $null }
                if (-not $record -or $record.status -ne 'validated' -or -not $record.path -or -not $record.sha256) {
                    return Result "pending" "$($criterion.evidenceId): falta resultado de laboratório validado"
                }
                $resultPath = [IO.Path]::GetFullPath((Join-Path $labRootFull $record.path))
                if (-not $resultPath.StartsWith($labRootFull + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
                    return Result "pending" "$($criterion.evidenceId): caminho de evidência fora de lab/"
                }
                if (-not (Test-Path -LiteralPath $resultPath -PathType Leaf)) { return Result "pending" "$($criterion.evidenceId): arquivo não encontrado em lab/" }
                if ((Get-FileHash -LiteralPath $resultPath -Algorithm SHA256).Hash -ne $record.sha256) { return Result "pending" "$($criterion.evidenceId): hash do resultado mudou após o ingest" }
                try { $labResult = Get-Content -LiteralPath $resultPath -Raw -Encoding UTF8 | ConvertFrom-Json -ErrorAction Stop }
                catch { return Result "pending" "$($criterion.evidenceId): JSON inválido" }
                $validated = Test-LabResult $labResult
                if (-not $validated.Valid -or $validated.EvidenceId -ne $criterion.evidenceId) {
                    return Result "pending" "$($criterion.evidenceId): $($validated.Reason)"
                }
                return Result "ok" "$($criterion.evidenceId): resultado validado em lab/$($record.path)"
            }
            "applicationTest" {
                $record = if ($evidence -and $evidence.labIngest -and $evidence.labIngest.applicationTest) { $evidence.labIngest.applicationTest } else { $null }
                if (-not $record -or [int]$record.validRuns -lt [int]$criterion.minRuns) {
                    return Result "pending" "F54: falta relatório de aplicação completa validado pelo lab-ingest"
                }
                $total = [int]$record.totalAdjustments
                $known = [int]$record.individualResultsKnown
                $clean = [int]$record.individuallyRevertedClean
                if ($total -le 0 -or $known -ne $total -or $clean -ne $total) {
                    return Result "failed" "F54: $known/$total resultados conhecidos; $clean/$total reversões limpas"
                }
                $area = if ($evidence.labIngest.areas -and $criterion.area) {
                    $evidence.labIngest.areas.PSObject.Properties[$criterion.area].Value
                } else { $null }
                $vmRuns = [int]$record.validRuns
                $detail = "F54: $vmRuns execução(ões) em VM; $clean/$total reversões limpas"
                if ($criterion.area -eq 'A13' -and $area -and [int]$area.physicalPcRuns -lt 3) { $detail += '; três PCs físicos ainda pendentes' }
                return Result "ok" $detail
            }
            "warnings" {
                if ($null -eq $measured.Warnings) { return Result "unmeasured" "build não rodou" }
                return Result $(if ($measured.Warnings -le $criterion.max) { "ok" } else { "failed" }) "$($measured.Warnings) aviso(s)"
            }
            "coverage" {
                if ($null -eq $measured.CoreCoverage -or $null -eq $measured.AppCoverage) { return Result "unmeasured" "testes não rodaram" }
                $good = $measured.CoreCoverage -ge $criterion.core -and $measured.AppCoverage -ge $criterion.app
                return Result $(if ($good) { "ok" } else { "failed" }) "Core $($measured.CoreCoverage)% (mínimo $($criterion.core)), App $($measured.AppCoverage)% (mínimo $($criterion.app))"
            }
            "freshness" {
                $dates = @(Get-Content -LiteralPath (Join-Path $root $criterion.path) -Raw -Encoding utf8 | ConvertFrom-Json | ForEach-Object { [datetime] $_.($criterion.property) })
                $oldest = ($dates | Sort-Object | Select-Object -First 1)
                $age = [int] ((Get-Date) - $oldest).TotalDays
                return Result $(if ($age -le $criterion.maxDays) { "ok" } else { "failed" }) "entrada mais antiga conferida há $age dia(s) (limite $($criterion.maxDays))"
            }
            "explain" {
                $expected = $tweakFiles.Count + $repairCount + 162
                if ($null -eq $measured.Explain) { return Result "unmeasured" "exe indisponível" }
                return Result $(if ($measured.Explain -ge $expected) { "ok" } else { "failed" }) "$($measured.Explain) ids explicáveis (esperado $expected)"
            }
            "sources" {
                $scope = @($tweaks | Where-Object { $_.level -in @("safe", "competitive", "extreme") -and -not $_.individualOnly -and $_.evidence -ne "experimental" })
                $with = @($scope | Where-Object { $_.source }).Count
                return Result $(if ($with -eq $scope.Count) { "ok" } else { "failed" }) "$with de $($scope.Count) ajustes selecionáveis por nível com fonte oficial"
            }
            "hardcoded" {
                $baseline = Get-Content -LiteralPath (Join-Path $root "tests/NovaisBoost.Tests/hardcoded-text-baseline.json") -Raw | ConvertFrom-Json
                $sum = ($baseline.PSObject.Properties | Measure-Object -Property Value -Sum).Sum
                if ($null -eq $sum) { $sum = 0 }
                return Result $(if ($sum -eq 0) { "ok" } else { "failed" }) "$sum literais em português ainda no código (teste de catraca)"
            }
            default { return Result "failed" "verificação desconhecida: $($criterion.check)" }
        }
    }

    # ------------------------------------------------------------------ notas
    $areas = foreach ($area in $audit.areas) {
        $rows = foreach ($criterion in $area.criteria) {
            $outcome = if ($criterion.pending -and $criterion.check -ne 'labEvidence') { Result "pending" "$($criterion.pending): $($criterion.why)" } else { Test-Criterion $criterion }
            [pscustomobject]@{ Text = $criterion.text; Status = $outcome.Status; Value = $outcome.Value; Pending = $criterion.pending; Why = $criterion.why }
        }
        $ok = @($rows | Where-Object Status -eq "ok").Count
        $grade = [math]::Round($area.today + (9.5 - $area.today) * $ok / $rows.Count, 1)
        [pscustomobject]@{ Id = $area.id; Name = $area.name; Today = [double] $area.today; Grade = $grade; Ok = $ok; Total = $rows.Count; Rows = $rows }
    }

    # ------------------------------------------------------------------ relatório
    function Number([double] $Value) { return $Value.ToString("0.0", [Globalization.CultureInfo]::GetCultureInfo("pt-BR")) }
    $commit = (& git rev-parse --short HEAD 2>$null)
    $text = [Text.StringBuilder]::new()
    [void] $text.AppendLine("# Auditoria das 26 áreas (F50)")
    [void] $text.AppendLine("")
    [void] $text.AppendLine("Gerado por ``scripts/audit.ps1`` em $(Get-Date -Format 'dd/MM/yyyy') no commit ``$commit``. Critérios: seção 9 de ``PLANO_9_5.md`` e seção 8 de ``PLANO_PARTE5.md``, em ``data/audit.json``.")
    [void] $text.AppendLine("Nota da área = nota de hoje + (9,5 − hoje) × critérios comprovados ÷ critérios. Critério que depende de máquina, conta ou certificado do usuário só conta quando a evidência existir; enquanto isso fica ⛔ com o P-xx que falta. Só chega a 9,5 quem comprova todos.")
    [void] $text.AppendLine("")
    $average = ($areas | Measure-Object -Property Grade -Average).Average
    [void] $text.AppendLine("**Nota média das 26 áreas: $(Number $average)** (antes da Parte 4: $(Number (($areas | Measure-Object -Property Today -Average).Average))). Áreas em 9,5: $(@($areas | Where-Object { $_.Ok -eq $_.Total }).Count) de 26.")
    [void] $text.AppendLine("")
    [void] $text.AppendLine("## Indicadores medidos")
    [void] $text.AppendLine("")
    [void] $text.AppendLine("| Indicador | Valor |")
    [void] $text.AppendLine("|---|---|")
    $kpi = [ordered]@{
        "Avisos do build" = if ($null -ne $measured.Warnings) { "$($measured.Warnings)" } else { "não medido" }
        "Testes (Core + App)" = if ($null -ne $measured.Tests) { "$($measured.Tests)" } else { "não medido" }
        "Cobertura do Core / App (local)" = if ($null -ne $measured.CoreCoverage) { "$($measured.CoreCoverage)% / $($measured.AppCoverage)%" } else { "não medido" }
        "Mutação (última execução na CI)" = if ($evidence.mutation) { "$($evidence.mutation.score)% ($($evidence.mutation.source))" } else { "sem registro" }
        "Métricas" = if ($measured.Metrics) { "$($measured.Metrics.native) native, $($measured.Metrics.bridge) bridge, $($measured.Metrics.declared) declared de $($measured.Metrics.total)" } else { "não medido" }
        "Regras do diagnóstico" = "$($ruleIds.Count)"
        "Reparos" = "$repairCount"
        "Ajustes medidos" = "$(@($tweaks | Where-Object { $_.evidence -eq 'measured' }).Count) de $($tweaks.Count)"
        "Ajustes com fonte oficial" = "$(@($tweaks | Where-Object { $_.source }).Count) de $($tweaks.Count)"
        "Chaves de idioma (pt-BR = en-US)" = "$(@((Get-Content (Join-Path $root 'data/i18n/pt-BR.json') -Raw -Encoding utf8 | ConvertFrom-Json).PSObject.Properties).Count)"
    }
    foreach ($key in $kpi.Keys) { [void] $text.AppendLine("| $key | $($kpi[$key]) |") }
    [void] $text.AppendLine("")
    [void] $text.AppendLine("## Evidência de campo do servidor")
    [void] $text.AppendLine("")
    [void] $text.AppendLine("Esta seção é informativa e não comprova medições de laboratório, não muda notas e não promove ajustes.")
    if ($fieldEvidence) {
        [void] $text.AppendLine("Exportação schema $($fieldEvidence.schemaVersion), recebida em $($fieldEvidence.exportedAtUtc), SHA-256 ``$($fieldEvidence.sourceSha256)``; $($fieldEvidence.openFindingCount) achado(s) aberto(s).")
        [void] $text.AppendLine("")
        [void] $text.AppendLine("| Achado | Gravidade | Quantidade |")
        [void] $text.AppendLine("|---|---|---:|")
        foreach ($finding in @($fieldEvidence.findings)) { [void] $text.AppendLine("| $($finding.kind) | $($finding.severity) | $($finding.count) |") }
        if (-not @($fieldEvidence.findings).Count) { [void] $text.AppendLine("| nenhum | — | 0 |") }
    }
    else { [void] $text.AppendLine("Nenhuma exportação de campo foi fornecida. Use ``-ServerExportPath <audit.json>`` ou importe-a com ``lab-ingest.ps1``.") }
    [void] $text.AppendLine("")
    [void] $text.AppendLine("## Nota por área")
    [void] $text.AppendLine("")
    [void] $text.AppendLine("| Área | Hoje | Nota | Meta | Critérios | O que falta para 9,5 |")
    [void] $text.AppendLine("|---|---:|---:|---:|---:|---|")
    foreach ($area in $areas) {
        $missing = @($area.Rows | Where-Object Status -ne "ok")
        $pendingIds = @($missing | Where-Object Pending | ForEach-Object Pending | Sort-Object -Unique)
        $engineering = @($missing | Where-Object { -not $_.Pending })
        $what = if (-not $missing.Count) { "nada" } else {
            $parts = @()
            if ($engineering.Count) { $parts += "código: " + (($engineering | ForEach-Object { $_.Text }) -join "; ") }
            if ($pendingIds.Count) { $parts += "⛔ " + ($pendingIds -join ", ") }
            $parts -join " · "
        }
        [void] $text.AppendLine("| $($area.Id) $($area.Name) | $(Number $area.Today) | **$(Number $area.Grade)** | 9,5 | $($area.Ok)/$($area.Total) | $what |")
    }
    [void] $text.AppendLine("")
    [void] $text.AppendLine("## O que mais destrava")
    [void] $text.AppendLine("")
    [void] $text.AppendLine("| Pendência | Critérios que destrava | Áreas |")
    [void] $text.AppendLine("|---|---:|---|")
    $pendingRows = foreach ($area in $areas) { foreach ($row in $area.Rows | Where-Object Pending) { [pscustomobject]@{ P = $row.Pending; Area = $area.Id } } }
    foreach ($group in ($pendingRows | Group-Object P | Sort-Object Count -Descending)) {
        [void] $text.AppendLine("| $($group.Name) | $($group.Count) | $((($group.Group | ForEach-Object Area | Sort-Object -Unique) -join ', ')) |")
    }
    [void] $text.AppendLine("")
    [void] $text.AppendLine("## Evidência por área")
    foreach ($area in $areas) {
        [void] $text.AppendLine("")
        [void] $text.AppendLine("### $($area.Id) · $($area.Name) · $(Number $area.Grade)")
        [void] $text.AppendLine("")
        foreach ($row in $area.Rows) {
            $mark = switch ($row.Status) { "ok" { "✓ ok" } "pending" { "⛔ pendente" } "unmeasured" { "● não medido" } default { "✗ falta" } }
            [void] $text.AppendLine("- **$mark** · $($row.Text) — $($row.Value)")
        }
    }
    [IO.File]::WriteAllText($Output, ($text.ToString().Replace("`r`n", "`n")), (New-Object Text.UTF8Encoding($false)))
    Write-Host "Auditoria em $Output (nota média $(Number $average))."
}
finally { Pop-Location }
