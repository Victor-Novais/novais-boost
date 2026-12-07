$script:EvidenceKitMap = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
$script:EvidenceKitMap.Add('P-01', 'vm')
$script:EvidenceKitMap.Add('P-03', 'lab')
$script:EvidenceKitMap.Add('P-09', 'games')

function Test-LabResult {
    [CmdletBinding()]
    param([Parameter(Mandatory)] $Result)

    $reason = $null
    $id = if ($Result.evidenceId -is [string]) { $Result.evidenceId } else { '' }
    $parsedDate = [datetimeoffset]::MinValue
    $createdAtText = if ($Result.createdAt -is [datetime] -or $Result.createdAt -is [datetimeoffset]) {
        $Result.createdAt.ToString('o')
    }
    elseif ($Result.createdAt -is [string]) { $Result.createdAt }
    else { '' }
    $createdAtValid = $createdAtText -cmatch '^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})$' -and
        [datetimeoffset]::TryParse($createdAtText, [Globalization.CultureInfo]::InvariantCulture,
            [Globalization.DateTimeStyles]::RoundtripKind, [ref]$parsedDate)
    if ($Result.schemaVersion -isnot [long] -or $Result.schemaVersion -ne 1) { $reason = 'schemaVersion deve ser o inteiro 1.' }
    elseif ($Result.evidenceId -isnot [string] -or -not $script:EvidenceKitMap.ContainsKey($id)) { $reason = "evidenceId não suportado: $id" }
    elseif ($Result.kitId -isnot [string] -or $Result.kitId -cne $script:EvidenceKitMap[$id]) { $reason = "kitId incompatível com $id." }
    elseif (-not $createdAtValid) { $reason = 'createdAt não contém data ISO válida.' }
    elseif ($Result.status -isnot [string] -or $Result.status -cne 'validated') { $reason = "status '$($Result.status)' ainda não é validated." }
    elseif ($Result.validation -isnot [pscustomobject] -or $Result.validation.operatorConfirmed -isnot [bool] -or
        -not $Result.validation.operatorConfirmed -or $Result.validation.ciPassed -isnot [bool] -or -not $Result.validation.ciPassed) {
        $reason = 'validation precisa de operatorConfirmed=true e ciPassed=true como valores booleanos.'
    }
    elseif ($Result.validation.ciRunUrl -isnot [string] -or $Result.validation.ciRunUrl -cnotmatch '^https://github\.com/[^/]+/[^/]+/actions/runs/\d+$') { $reason = 'validation.ciRunUrl precisa apontar para uma execução de CI.' }
    elseif ($Result.machine -isnot [pscustomobject]) { $reason = 'machine é obrigatório e precisa ser um objeto.' }
    else {
        switch ($id) {
            'P-01' {
                $requiredSteps = @('reproducible-build-1', 'reproducible-build-2', 'application-test', 'vm-smoke', 'vm-test', 'vm-matrix', 'vm-damage')
                $steps = @($Result.steps)
                $missing = @($requiredSteps | Where-Object { $stepId = $_; -not @($steps | Where-Object { $_.id -eq $stepId -and $_.status -eq 'passed' }).Count })
                $checkpoints = @($Result.validation.powerLossCheckpoints)
                if ($missing.Count) { $reason = 'Etapas P-01 ausentes ou sem status passed: ' + ($missing -join ', ') }
                elseif ($Result.reproducibleBuild.matches -ne $true) { $reason = 'Builds reproduzíveis não têm hash idêntico.' }
                elseif ($Result.applicationTest.status -cne 'passed' -or $Result.applicationTest.complete -ne $true -or
                    $Result.applicationTest.totalAdjustments -le 0 -or
                    $Result.applicationTest.individualResultsKnown -ne $Result.applicationTest.totalAdjustments -or
                    $Result.applicationTest.individuallyRevertedClean -ne $Result.applicationTest.totalAdjustments) {
                    $reason = 'Aplicação completa em VM não comprova resultados e reversões limpas para todos os ajustes.'
                }
                elseif ($Result.validation.repairAfterDamagePassed -ne $true) { $reason = 'A restauração após vm-damage não foi confirmada.' }
                elseif ($checkpoints.Count -ne 3 -or @($checkpoints | Where-Object { $_.status -ne 'passed' }).Count) { $reason = 'P-01 exige três checkpoints de queda de energia passados.' }
            }
            'P-03' {
                if ($Result.machine.id -isnot [string] -or [string]::IsNullOrWhiteSpace($Result.machine.id) -or
                    $Result.plans -isnot [array] -or @($Result.plans).Count -eq 0 -or
                    $Result.monitorRuns -isnot [array] -or @($Result.monitorRuns).Count -lt 2) { $reason = 'P-03 exige máquina, planos de cenário e captura antes/depois.' }
                elseif ($Result.validation.hardwareClasses -isnot [array] -or @($Result.validation.hardwareClasses).Count -eq 0) { $reason = 'P-03 exige ao menos uma classe de hardware confirmada.' }
                elseif ($Result.tweakResults -isnot [array] -or @($Result.tweakResults).Count -eq 0) { $reason = 'P-03 exige resultados A/B por ajuste com N, IC 95% e rodadas piores.' }
                elseif (-not (Test-TweakResults $Result.tweakResults).Valid) { $reason = (Test-TweakResults $Result.tweakResults).Reason }
            }
            'P-09' {
                $games = @($Result.games)
                if ($Result.validation.authorizedTestAccounts -ne $true -or $Result.validation.primaryAccountUsed -ne $false) { $reason = 'P-09 exige conta de teste autorizada e confirmação de que a conta principal não foi usada.' }
                elseif ($games.Count -eq 0) { $reason = 'P-09 não contém jogos da matriz.' }
                elseif (@($games | Where-Object { $_.status -ne 'reverted-byte-identical' }).Count) { $reason = 'P-09 tem jogo sem reversão byte a byte confirmada.' }
            }
        }
    }

    [pscustomobject]@{ Valid = [string]::IsNullOrEmpty($reason); EvidenceId = $id; Status = [string]$Result.status; Reason = $reason; Result = $Result }
}

function Test-ApplicationTestEvidence {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)] $Result,
        [Parameter(Mandatory)][string] $ResultPath,
        [Parameter(Mandatory)][string] $LabRoot
    )

    $reason = $null
    $test = $Result.applicationTest
    if ($Result.schemaVersion -isnot [long] -or $Result.schemaVersion -ne 1 -or
        $Result.evidenceId -cne 'P-01' -or $Result.kitId -cne 'vm') { $reason = 'A execução precisa pertencer ao kit P-01.' }
    elseif ($Result.machine -isnot [pscustomobject] -or $test -isnot [pscustomobject] -or
        $test.schemaVersion -isnot [long] -or $test.schemaVersion -ne 1 -or $test.status -cne 'passed' -or
        $test.vmDetected -ne $true -or $test.complete -ne $true) { $reason = 'Cabeçalho de aplicação completa inválido ou sem VM detectada.' }
    elseif ($test.totalAdjustments -isnot [long] -or $test.totalAdjustments -le 0 -or
        $test.individualResultsKnown -isnot [long] -or $test.individuallyRevertedClean -isnot [long] -or
        $test.individualResultsKnown -ne $test.totalAdjustments -or
        $test.individuallyRevertedClean -ne $test.totalAdjustments) { $reason = 'Resultados conhecidos ou reversões limpas não cobrem o catálogo inteiro.' }
    else {
        $baseDirectory = [IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($ResultPath))
        $labRootFull = [IO.Path]::GetFullPath($LabRoot).TrimEnd([char[]]@('\', '/'))
        $labPrefix = $labRootFull + [IO.Path]::DirectorySeparatorChar
        $reportFiles = [ordered]@{}
        foreach ($format in @('json', 'markdown', 'html')) {
            $entry = $test.files.$format
            if ($entry -isnot [pscustomobject] -or $entry.path -isnot [string] -or
                $entry.sha256 -isnot [string] -or $entry.sha256 -cnotmatch '^[A-Fa-f0-9]{64}$') {
                $reason = "Arquivo de relatório $format inválido."
                break
            }
            try { $path = [IO.Path]::GetFullPath((Join-Path $baseDirectory $entry.path)) }
            catch { $reason = "Caminho do relatório $format inválido."; break }
            if (-not $path.StartsWith($labPrefix, [StringComparison]::OrdinalIgnoreCase) -or
                -not (Test-Path -LiteralPath $path -PathType Leaf)) {
                $reason = "Relatório $format ausente ou fora de lab/."
                break
            }
            $actualHash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
            if ($actualHash -ine $entry.sha256) { $reason = "Hash do relatório $format mudou."; break }
            $reportFiles[$format] = $path
        }

        if ([string]::IsNullOrEmpty($reason)) {
            try { $archive = Get-Content -LiteralPath $reportFiles.json -Raw -Encoding UTF8 | ConvertFrom-Json -ErrorAction Stop }
            catch { $reason = 'JSON do relatório de aplicação inválido.' }
        }
        if ([string]::IsNullOrEmpty($reason)) {
            $appReport = $archive.applicationTest
            $requiredSections = @('identification', 'hardwareAndSystem', 'diagnosisBefore', 'plan', 'protection', 'tweakResults',
                'repairs', 'diagnosisAfter', 'measurement', 'errorsAndWarnings', 'testerOpinion', 'consent')
            $sectionNames = @($archive.runReport.PSObject.Properties.Name)
            $individual = @($appReport.results | Where-Object scope -eq 'individual')
            if ($archive.schemaVersion -ne 1 -or $appReport.complete -ne $true -or
                $appReport.catalogAdjustments -ne $test.totalAdjustments -or
                $appReport.individualResultsKnown -ne $test.individualResultsKnown -or
                $appReport.individuallyRevertedClean -ne $test.individuallyRevertedClean -or
                @($requiredSections | Where-Object { $_ -notin $sectionNames }).Count -or
                $individual.Count -ne $test.totalAdjustments -or
                @($individual | Where-Object { $_.readVerified -ne $true -or $_.revertedClean -ne $true -or $_.applyStatus -notin @('appliedVerified', 'alreadySet') }).Count) {
                $reason = 'JSON não comprova os totais, as 12 seções ou a reversão limpa de cada ajuste.'
            }
        }
    }

    [pscustomobject]@{
        Valid = [string]::IsNullOrEmpty($reason)
        Reason = $reason
        TotalAdjustments = if ($null -ne $test) { $test.totalAdjustments } else { 0 }
        IndividualResultsKnown = if ($null -ne $test) { $test.individualResultsKnown } else { 0 }
        IndividuallyRevertedClean = if ($null -ne $test) { $test.individuallyRevertedClean } else { 0 }
    }
}

function Test-TweakResults {
    [CmdletBinding()]
    param([Parameter()][object[]] $Results, [switch] $RequirePromotionQuality)

    if (-not $Results -or $Results.Count -eq 0) { return [pscustomobject]@{ Valid = $false; Reason = 'tweakResults ausente.' } }
    $promotionBlocked = [Collections.Generic.List[string]]::new()
    foreach ($result in $Results) {
        if ([string]$result.tweakId -notmatch '^[a-z0-9]+(?:[-.][a-z0-9_]+)*$') { return [pscustomobject]@{ Valid = $false; Reason = 'tweakId inválido.' } }
        $classes = @($result.classes)
        if ($classes.Count -eq 0) { return [pscustomobject]@{ Valid = $false; Reason = "Sem classes de resultado para $($result.tweakId)." } }
        foreach ($class in $classes) {
            $n = 0
            $low = 0.0
            $high = 0.0
            $worse = -1
            if ([string]::IsNullOrWhiteSpace([string]$class.classId) -or
                -not [int]::TryParse([string]$class.n, [ref]$n) -or $n -lt 3 -or
                -not [double]::TryParse([string]$class.ci95.low, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref]$low) -or
                -not [double]::TryParse([string]$class.ci95.high, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref]$high) -or
                [double]::IsNaN($low) -or [double]::IsNaN($high) -or [double]::IsInfinity($low) -or [double]::IsInfinity($high) -or $low -gt $high -or
                -not [int]::TryParse([string]$class.worseRounds, [ref]$worse) -or $worse -lt 0) {
                return [pscustomobject]@{ Valid = $false; Reason = "N/IC/rodadas inválidos para $($result.tweakId)." }
            }
            if ($worse -gt 0) { $promotionBlocked.Add("$($result.tweakId): $worse rodada(s) piores em $($class.classId)") }
            if ($low -le 0) { $promotionBlocked.Add("$($result.tweakId): IC 95% sem ganho positivo em $($class.classId)") }
        }
    }
    if ($RequirePromotionQuality -and $promotionBlocked.Count) { return [pscustomobject]@{ Valid = $false; Reason = ($promotionBlocked -join '; ') } }
    [pscustomobject]@{ Valid = $true; Reason = $null; PromotionBlocked = @($promotionBlocked) }
}

function Get-LabResultFiles {
    [CmdletBinding()]
    param([Parameter(Mandatory)][string] $LabRoot)
    if (-not (Test-Path -LiteralPath $LabRoot -PathType Container)) { return @() }
    @(Get-ChildItem -LiteralPath $LabRoot -Filter 'resultado.json' -File -Recurse -ErrorAction SilentlyContinue)
}

Export-ModuleMember -Function Test-LabResult, Test-ApplicationTestEvidence, Test-TweakResults, Get-LabResultFiles
