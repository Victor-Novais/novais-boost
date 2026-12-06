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
                $requiredSteps = @('reproducible-build-1', 'reproducible-build-2', 'vm-smoke', 'vm-test', 'vm-matrix', 'vm-damage')
                $steps = @($Result.steps)
                $missing = @($requiredSteps | Where-Object { $stepId = $_; -not @($steps | Where-Object { $_.id -eq $stepId -and $_.status -eq 'passed' }).Count })
                $checkpoints = @($Result.validation.powerLossCheckpoints)
                if ($missing.Count) { $reason = 'Etapas P-01 ausentes ou sem status passed: ' + ($missing -join ', ') }
                elseif ($Result.reproducibleBuild.matches -ne $true) { $reason = 'Builds reproduzíveis não têm hash idêntico.' }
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

Export-ModuleMember -Function Test-LabResult, Test-TweakResults, Get-LabResultFiles
