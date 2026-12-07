[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Low')]
param(
    [string[]] $InputPath,
    [string] $OutputPath
)

$ErrorActionPreference = 'Stop'
$script:AnalysisRoot = Split-Path $PSScriptRoot -Parent
$script:Runs = [Collections.Generic.List[object]]::new()
$script:TweakRows = [Collections.Generic.List[object]]::new()
$script:FalsePositiveNotes = [Collections.Generic.List[object]]::new()

if (-not $InputPath) {
    $defaultData = Join-Path $script:AnalysisRoot 'dados'
    $InputPath = if (Test-Path -LiteralPath $defaultData -PathType Container) { @($defaultData) }
                 else { @((Join-Path $script:AnalysisRoot 'beta/samples')) }
}
if (-not $OutputPath) { $OutputPath = Join-Path $script:AnalysisRoot 'docs/BETA.md' }

function Resolve-InputFiles {
    param([string[]] $Paths)

    $files = [Collections.Generic.List[IO.FileInfo]]::new()
    foreach ($candidate in $Paths) {
        $path = if ([IO.Path]::IsPathRooted($candidate)) { $candidate }
                else { Join-Path $script:AnalysisRoot $candidate }
        if (Test-Path -LiteralPath $path -PathType Leaf) {
            $files.Add((Get-Item -LiteralPath $path))
        }
        elseif (Test-Path -LiteralPath $path -PathType Container) {
            foreach ($file in Get-ChildItem -LiteralPath $path -Recurse -File | Where-Object { $_.Extension -in '.json', '.csv' }) {
                $files.Add($file)
            }
        }
        else { throw "Entrada não encontrada: $candidate" }
    }
    @($files | Sort-Object FullName -Unique)
}

function Get-Field {
    param($Object, [string] $Name)
    if ($null -eq $Object) { return $null }
    $property = $Object.PSObject.Properties[$Name]
    if ($property) { return $property.Value }
    return $null
}

function ConvertTo-NumberOrNull {
    param($Value)
    if ($null -eq $Value) { return $null }
    $text = ([string]$Value).Trim()
    if (-not $text) { return $null }
    $text = $text -replace '[^0-9eE+.,-]', ''
    $number = 0.0
    if ([double]::TryParse($text, [Globalization.NumberStyles]::Float,
            [Globalization.CultureInfo]::InvariantCulture, [ref]$number) -and [double]::IsFinite($number)) {
        return $number
    }
    if ($text.Contains(',') -and -not $text.Contains('.')) {
        $text = $text.Replace(',', '.')
        if ([double]::TryParse($text, [Globalization.NumberStyles]::Float,
                [Globalization.CultureInfo]::InvariantCulture, [ref]$number) -and [double]::IsFinite($number)) {
            return $number
        }
    }
    return $null
}

function Get-Vendor {
    param([string] $Text, [ValidateSet('CPU', 'GPU')][string] $Kind)
    if ($Kind -eq 'CPU') {
        if ($Text -match '(?i)AMD|Ryzen|Threadripper|EPYC') { return 'AMD' }
        if ($Text -match '(?i)Intel|Core\s|Xeon') { return 'Intel' }
        if ($Text -match '(?i)Qualcomm|Snapdragon') { return 'Qualcomm' }
    }
    else {
        if ($Text -match '(?i)NVIDIA|GeForce|RTX\s|GTX\s') { return 'NVIDIA' }
        if ($Text -match '(?i)AMD|Radeon') { return 'AMD' }
        if ($Text -match '(?i)Intel|Arc\s|Iris|UHD') { return 'Intel' }
        if ($Text -match '(?i)Qualcomm|Adreno') { return 'Qualcomm' }
    }
    'Outro'
}

function Get-HardwareClass {
    param([string] $Cpu, [string] $Gpu, [string] $FormFactor)
    $kind = if ($FormFactor -match '(?i)notebook|laptop|battery|sim') { 'Notebook' } else { 'Desktop' }
    $cpuVendor = Get-Vendor -Text $Cpu -Kind CPU
    $gpuVendor = Get-Vendor -Text $Gpu -Kind GPU
    "$kind · $cpuVendor CPU · $gpuVendor GPU"
}

function Get-OutcomeStatus {
    param([string] $Status)
    $normalized = $Status.ToLowerInvariant() -replace '[^a-z]', ''
    switch ($normalized) {
        { $_ -in 'failed', 'failure', 'falha', 'falhou' } { return 'failed' }
        { $_ -in 'alreadyset', 'jaestava' } { return 'alreadySet' }
        { $_ -in 'appliedverified', 'appliedunverified', 'reverted' } { return $normalized }
        { $_ -in 'skipped', 'pulado', 'pulada' } { return 'skipped' }
        default { return 'unknown' }
    }
}

function Add-TweakRow {
    param([string] $TweakId, [string] $Status, [string] $InstallationId, [string] $RunId, [string] $Reason)
    if ([string]::IsNullOrWhiteSpace($TweakId)) { return }
    $script:TweakRows.Add([pscustomobject]@{
        TweakId = $TweakId.Trim()
        Status = Get-OutcomeStatus $Status
        InstallationId = $InstallationId
        RunId = $RunId
        Reason = $Reason
    })
}

function Add-FalsePositiveNote {
    param([string] $Comment, [string[]] $KnownRuleIds, [string] $InstallationId)
    if ([string]::IsNullOrWhiteSpace($Comment) -or $Comment -notmatch '(?i)falso\s+positivo|false\s+positive') { return }
    $mentioned = @([regex]::Matches($Comment, '\b([A-Za-z]{2}-\d{2})\b') | ForEach-Object { $_.Groups[1].Value.ToUpperInvariant() } | Sort-Object -Unique)
    foreach ($ruleId in $mentioned) {
        if ($KnownRuleIds.Count -eq 0 -or $ruleId -in $KnownRuleIds) {
            $script:FalsePositiveNotes.Add([pscustomobject]@{ RuleId = $ruleId; InstallationId = $InstallationId })
        }
    }
}

function Add-Report {
    param($Report)
    if ($null -eq $Report -or (Get-Field $Report 'identification') -eq $null) { return }
    $identity = $Report.identification
    $hardware = $Report.hardwareAndSystem
    $runId = [string]$identity.startedAt
    $installationId = [string]$identity.installationId
    $outcomes = @{}
    foreach ($entry in @($Report.tweakResults)) {
        $outcome = Get-Field $entry 'outcome'
        $id = [string](Get-Field $outcome 'tweakId')
        if ($id) {
            $status = Get-OutcomeStatus ([string](Get-Field $outcome 'status'))
            $outcomes[$id] = $status
            Add-TweakRow -TweakId $id -Status $status -InstallationId $installationId -RunId $runId -Reason ([string](Get-Field $outcome 'reason'))
        }
    }
    foreach ($planned in @($Report.plan.included)) {
        $id = [string](Get-Field $planned 'id')
        if ($id -and -not $outcomes.ContainsKey($id)) {
            Add-TweakRow -TweakId $id -Status 'unknown' -InstallationId $installationId -RunId $runId -Reason 'missingOutcome'
        }
    }
    foreach ($excluded in @($Report.plan.excluded)) {
        $id = [string](Get-Field $excluded 'id')
        if ($id -and -not $outcomes.ContainsKey($id)) {
            Add-TweakRow -TweakId $id -Status 'skipped' -InstallationId $installationId -RunId $runId -Reason ([string](Get-Field $excluded 'exclusionReason'))
        }
    }

    $knownRuleIds = @(@($Report.diagnosisBefore.problems) + @($Report.diagnosisAfter.problems) |
        ForEach-Object { [string](Get-Field $_ 'id') } | Where-Object { $_ } | Sort-Object -Unique)
    Add-FalsePositiveNote -Comment ([string](Get-Field $Report.testerOpinion 'comment')) -KnownRuleIds $knownRuleIds -InstallationId $installationId

    $ab = Get-Field $Report.measurement 'abTest'
    if ($null -eq $ab) { return }
    $rounds = 0
    $gain = ConvertTo-NumberOrNull (Get-Field $ab 'gainIndex')
    $lowBefore = ConvertTo-NumberOrNull (Get-Field $ab 'onePercentLowFpsBefore')
    $lowAfter = ConvertTo-NumberOrNull (Get-Field $ab 'onePercentLowFpsAfter')
    $interval = Get-Field $ab 'gainIndexConfidenceInterval'
    $ciLow = ConvertTo-NumberOrNull (Get-Field $interval 'lowerBound')
    $ciHigh = ConvertTo-NumberOrNull (Get-Field $interval 'upperBound')
    $confidence = ConvertTo-NumberOrNull (Get-Field $interval 'confidencePercent')
    if (-not [int]::TryParse([string](Get-Field $ab 'rounds'), [ref]$rounds) -or $rounds -lt 3 -or
        $null -eq $gain -or $null -eq $ciLow -or $null -eq $ciHigh -or $ciLow -gt $ciHigh -or $confidence -ne 95 -or
        $null -eq $lowBefore -or $lowBefore -le 0 -or $null -eq $lowAfter -or $lowAfter -le 0) { return }
    $gpu = (@($hardware.gpus | ForEach-Object { [string](Get-Field $_ 'model') } | Where-Object { $_ }) -join '; ')
    $script:Runs.Add([pscustomobject]@{
        HardwareClass = Get-HardwareClass -Cpu ([string]$hardware.cpu) -Gpu $gpu -FormFactor ([string]$hardware.formFactor)
        GainIndex = $gain
        CiLow = $ciLow
        CiHigh = $ciHigh
        Rounds = $rounds
    })
}

function Add-ExecutionCsvRow {
    param($Row)
    $cpu = [string](Get-Field $Row 'CPU')
    $gpu = [string](Get-Field $Row 'GPU')
    $notebook = [string](Get-Field $Row 'notebook')
    $gain = ConvertTo-NumberOrNull (Get-Field $Row 'GN-01')
    if ($null -ne $gain) {
        $script:Runs.Add([pscustomobject]@{
            HardwareClass = Get-HardwareClass -Cpu $cpu -Gpu $gpu -FormFactor $notebook
            GainIndex = $gain
            CiLow = $null
            CiHigh = $null
            Rounds = $null
        })
    }
    $installationId = [string](Get-Field $Row 'ID')
    Add-FalsePositiveNote -Comment ([string](Get-Field $Row 'opinião')) -KnownRuleIds @() -InstallationId $installationId
}

function Add-AdjustmentCsvRow {
    param($Row)
    Add-TweakRow -TweakId ([string](Get-Field $Row 'ajuste')) -Status ([string](Get-Field $Row 'resultado')) `
        -InstallationId ([string](Get-Field $Row 'ID')) -RunId ([string](Get-Field $Row 'ID execução')) `
        -Reason ([string](Get-Field $Row 'motivo'))
}

function Format-Number {
    param($Value)
    if ($null -eq $Value) { return '—' }
    ([double]$Value).ToString('0.##', [Globalization.CultureInfo]::InvariantCulture)
}

function Get-NextBugNumber {
    $planPath = Join-Path $script:AnalysisRoot 'PLANO_9_5.md'
    if (-not (Test-Path -LiteralPath $planPath -PathType Leaf)) { return 1 }
    $highest = 0
    $text = Get-Content -LiteralPath $planPath -Raw -Encoding UTF8
    foreach ($match in [regex]::Matches($text, 'BUG-(\d+)')) {
        $value = 0
        if ([int]::TryParse($match.Groups[1].Value, [ref]$value) -and $value -gt $highest) { $highest = $value }
    }
    $highest + 1
}

function Escape-Markdown {
    param([string] $Text)
    $Text -replace '\|', '\|' -replace '[\r\n]+', ' '
}

$files = Resolve-InputFiles -Paths $InputPath
$ignoredCount = 0
$validFileCount = 0
foreach ($file in $files) {
    if ($file.Extension -ieq '.json') {
        try { $parsed = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json -ErrorAction Stop }
        catch { throw "JSON beta inválido: $($file.Name)" }
        $validJson = $false
        foreach ($candidate in @($parsed)) {
            $report = if ((Get-Field $candidate 'report')) { $candidate.report } else { $candidate }
            if ((Get-Field $report 'schemaVersion') -eq 1 -and (Get-Field $report 'identification')) {
                Add-Report -Report $report
                $validJson = $true
            }
            else { $ignoredCount++ }
        }
        if ($validJson) { $validFileCount++ }
    }
    elseif ($file.Extension -ieq '.csv') {
        $rows = @(Import-Csv -LiteralPath $file.FullName -Encoding UTF8)
        $headers = if ($rows.Count) { @($rows[0].PSObject.Properties.Name) } else { @() }
        if ('ajuste' -in $headers -and 'resultado' -in $headers -and 'ID execução' -in $headers) {
            foreach ($row in $rows) { Add-AdjustmentCsvRow -Row $row }
            $validFileCount++
        }
        elseif ('CPU' -in $headers -and 'GPU' -in $headers -and 'GN-01' -in $headers) {
            foreach ($row in $rows) { Add-ExecutionCsvRow -Row $row }
            $validFileCount++
        }
        else { $ignoredCount++ }
    }
}

$failures = @($script:TweakRows | Where-Object Status -eq 'failed' | Group-Object TweakId |
    Sort-Object @{ Expression = 'Count'; Descending = $true }, @{ Expression = 'Name'; Ascending = $true })
$alreadySet = @($script:TweakRows | Where-Object Status -eq 'alreadySet' | Group-Object TweakId |
    Sort-Object @{ Expression = 'Count'; Descending = $true }, @{ Expression = 'Name'; Ascending = $true })
$bugs = [Collections.Generic.List[object]]::new()
$nextBug = Get-NextBugNumber
foreach ($group in $failures) {
    $pcIds = @($group.Group | Where-Object { $_.InstallationId } | Select-Object -ExpandProperty InstallationId -Unique)
    if ($pcIds.Count -ge 2) {
        $bugs.Add([pscustomobject]@{ Id = ('BUG-{0:D2}' -f $nextBug); TweakId = $group.Name; PcCount = $pcIds.Count; FailureCount = $group.Count })
        $nextBug++
    }
}
$falsePositives = @($script:FalsePositiveNotes | Group-Object RuleId |
    Sort-Object @{ Expression = 'Count'; Descending = $true }, @{ Expression = 'Name'; Ascending = $true } | ForEach-Object {
    $pcIds = @($_.Group | Where-Object { $_.InstallationId } | Select-Object -ExpandProperty InstallationId -Unique)
    [pscustomobject]@{ RuleId = $_.Name; PcCount = $pcIds.Count }
})
$hardwareGroups = @($script:Runs | Group-Object HardwareClass | Sort-Object Name | ForEach-Object {
    $items = @($_.Group)
    [pscustomobject]@{ Class = $_.Name; Runs = $items.Count; MeanGain = ($items | Measure-Object GainIndex -Average).Average }
})

$lines = [Collections.Generic.List[string]]::new()
$lines.Add('# Análise do beta NOVAIS boost')
$lines.Add('')
$lines.Add('Gerado por `scripts/beta-analise.ps1`. Os resultados são agregados; nomes de PC, IDs de instalação, comentários e arquivos de origem não aparecem neste documento.')
$lines.Add('')
$sampleRootFull = [IO.Path]::GetFullPath((Join-Path $script:AnalysisRoot 'beta/samples')).TrimEnd([char[]]@('\', '/')) + [IO.Path]::DirectorySeparatorChar
$usesExampleData = @($files | Where-Object { $_.FullName.StartsWith($sampleRootFull, [StringComparison]::OrdinalIgnoreCase) }).Count -gt 0
if ($usesExampleData) {
    $lines.Add('> Os arquivos em `beta/samples` são exemplos fictícios para validar o gerador; não são medições de testadores.')
    $lines.Add('')
}
$lines.Add(('Execuções A/B válidas: **{0}** · linhas de ajustes analisadas: **{1}** · arquivos ignorados: **{2}**.' -f $script:Runs.Count, $script:TweakRows.Count, $ignoredCount))
$lines.Add('')
$lines.Add('## Ajustes com mais falhas')
$lines.Add('')
$lines.Add('| Ajuste | Falhas | PCs distintos |')
$lines.Add('|---|---:|---:|')
if ($failures.Count) {
    foreach ($group in $failures | Select-Object -First 10) {
        $pcCount = @($group.Group | Where-Object { $_.InstallationId } | Select-Object -ExpandProperty InstallationId -Unique).Count
        $lines.Add(('| {0} | {1} | {2} |' -f (Escape-Markdown $group.Name), $group.Count, $pcCount))
    }
}
else { $lines.Add('| — | 0 | 0 |') }
$lines.Add('')
$lines.Add('## Ajustes que mais estavam aplicados')
$lines.Add('')
$lines.Add('| Ajuste | Execuções | PCs distintos |')
$lines.Add('|---|---:|---:|')
if ($alreadySet.Count) {
    foreach ($group in $alreadySet | Select-Object -First 10) {
        $pcCount = @($group.Group | Where-Object { $_.InstallationId } | Select-Object -ExpandProperty InstallationId -Unique).Count
        $lines.Add(('| {0} | {1} | {2} |' -f (Escape-Markdown $group.Name), $group.Count, $pcCount))
    }
}
else { $lines.Add('| — | 0 | 0 |') }
$lines.Add('')
$lines.Add('## Ganho observado por classe de hardware')
$lines.Add('')
$lines.Add('GN-01 é a média descritiva das execuções A/B válidas da classe. O ganho do plano completo não é atribuído a um ajuste isolado.')
$lines.Add('')
$lines.Add('| Classe (fator de forma · fabricante CPU · fabricante GPU) | Execuções | GN-01 médio |')
$lines.Add('|---|---:|---:|')
if ($hardwareGroups.Count) {
    foreach ($group in $hardwareGroups) {
        $lines.Add(('| {0} | {1} | {2}% |' -f (Escape-Markdown $group.Class), $group.Runs, (Format-Number $group.MeanGain)))
    }
}
else { $lines.Add('| — | 0 | — |') }
$lines.Add('')
$lines.Add('## Regras sinalizadas como possível falso positivo')
$lines.Add('')
$lines.Add('Só entram aqui comentários que identificam a regra pelo ID e usam “falso positivo” ou “false positive”; o texto livre não é reproduzido.')
$lines.Add('')
$lines.Add('| Regra | PCs distintos |')
$lines.Add('|---|---:|')
if ($falsePositives.Count) {
    foreach ($item in $falsePositives) { $lines.Add(('| {0} | {1} |' -f $item.RuleId, $item.PcCount)) }
}
else { $lines.Add('| — | 0 |') }
$lines.Add('')
$lines.Add('## Falhas repetidas a acompanhar como BUG')
$lines.Add('')
$lines.Add('Um ajuste recebe um `BUG-xx` neste relatório quando falha em duas ou mais instalações distintas. Isso não abre issue nem altera o plano ou o catálogo.')
$lines.Add('')
$lines.Add('| Registro | Ajuste | PCs distintos | Falhas |')
$lines.Add('|---|---|---:|---:|')
if ($bugs.Count) {
    foreach ($bug in $bugs) { $lines.Add(('| {0} | {1} | {2} | {3} |' -f $bug.Id, (Escape-Markdown $bug.TweakId), $bug.PcCount, $bug.FailureCount)) }
}
else { $lines.Add('| — | — | 0 | 0 |') }
$lines.Add('')
$lines.Add(('Arquivos válidos agregados: {0}. Dados insuficientes e classes pequenas não são tratados como prova de ganho, e nenhum ajuste é promovido automaticamente.' -f $validFileCount))
$lines.Add('')

$outputFullPath = if ([IO.Path]::IsPathRooted($OutputPath)) { $OutputPath } else { Join-Path $script:AnalysisRoot $OutputPath }
if (-not $PSCmdlet.ShouldProcess($outputFullPath, 'gerar a análise agregada do beta')) { return }
$outputDirectory = Split-Path -Parent $outputFullPath
if (-not (Test-Path -LiteralPath $outputDirectory -PathType Container)) { $null = New-Item -ItemType Directory -Path $outputDirectory -Force }
[IO.File]::WriteAllText($outputFullPath, ($lines -join [Environment]::NewLine) + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
Write-Output "Relatório beta gerado: $outputFullPath ($($script:Runs.Count) execuções A/B, $($script:TweakRows.Count) resultados por ajuste)."
