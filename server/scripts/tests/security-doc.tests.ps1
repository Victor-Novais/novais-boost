$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$securityPath = Join-Path $repoRoot 'server/docs/SEGURANCA.md'
$security = Get-Content -LiteralPath $securityPath -Raw

$expectedIds = @(
    'V1.2.1', 'V1.2.2', 'V1.2.3', 'V1.2.4', 'V1.2.5', 'V1.3.1', 'V1.3.2', 'V1.5.1',
    'V2.1.1', 'V2.2.1', 'V2.2.2', 'V2.3.1',
    'V3.2.1', 'V3.2.2', 'V3.3.1', 'V3.4.1', 'V3.4.2', 'V3.5.1', 'V3.5.2', 'V3.5.3',
    'V4.1.1', 'V4.4.1',
    'V5.2.1', 'V5.2.2', 'V5.3.1', 'V5.3.2',
    'V6.1.1', 'V6.2.1', 'V6.2.2', 'V6.2.3', 'V6.2.4', 'V6.2.5', 'V6.2.6', 'V6.2.7', 'V6.2.8',
    'V6.3.1', 'V6.3.2', 'V6.4.1', 'V6.4.2',
    'V7.2.1', 'V7.2.2', 'V7.2.3', 'V7.2.4', 'V7.4.1', 'V7.4.2',
    'V8.1.1', 'V8.2.1', 'V8.2.2', 'V8.3.1',
    'V9.1.1', 'V9.1.2', 'V9.1.3', 'V9.2.1',
    'V10.4.1', 'V10.4.2', 'V10.4.3', 'V10.4.4', 'V10.4.5',
    'V11.3.1', 'V11.3.2', 'V11.4.1',
    'V12.1.1', 'V12.2.1', 'V12.2.2',
    'V13.4.1', 'V14.2.1', 'V14.3.1',
    'V15.1.1', 'V15.2.1', 'V15.3.1'
)

$rows = @{}
foreach ($line in ($security -split "`r?`n")) {
    if ($line -match '^\| (V\d+\.\d+\.\d+) \|[^|]*\| (Teste|Justificado) — (.+) \|$') {
        $id = $Matches[1]
        if ($rows.ContainsKey($id)) {
            throw "O requisito ASVS $id aparece mais de uma vez."
        }

        $rows[$id] = [pscustomobject]@{ State = $Matches[2]; Evidence = $Matches[3].Trim() }
    }
}

$actualIds = @($rows.Keys | Sort-Object)
$missingIds = @($expectedIds | Where-Object { $_ -notin $actualIds })
$unexpectedIds = @($actualIds | Where-Object { $_ -notin $expectedIds })
if ($missingIds.Count -gt 0 -or $unexpectedIds.Count -gt 0 -or $rows.Count -ne 70) {
    throw "Checklist ASVS inválido. Esperados 70 IDs oficiais; encontrados $($rows.Count). Faltando: $($missingIds -join ', '). Fora da lista: $($unexpectedIds -join ', ')."
}

if ($security -notmatch 'OWASP Application Security Verification Standard \*\*5\.0\.0 estável\*\*' -or
    $security -notmatch 'https://github\.com/OWASP/ASVS/releases/tag/v5\.0\.0_release') {
    throw 'O checklist precisa identificar e vincular a release oficial OWASP ASVS 5.0.0.'
}

foreach ($id in $expectedIds) {
    $row = $rows[$id]
    if ([string]::IsNullOrWhiteSpace($row.Evidence)) {
        throw "O requisito ASVS $id não tem teste nem justificativa."
    }
}

$lines = @($security -split "`r?`n")
$threatHeading = [Array]::IndexOf($lines, '## Ameaças e controles')
$asvsHeading = [Array]::IndexOf($lines, '## OWASP ASVS 5.0.0 — nível 1')
if ($threatHeading -lt 0 -or $asvsHeading -le $threatHeading) {
    throw 'Não foi possível localizar a tabela de ameaças da seção 10.'
}

$threatRows = @($lines[($threatHeading + 1)..($asvsHeading - 1)] | Where-Object { $_ -match '^\| [^|]+ \| [^|]+ \| [^|]+ \|$' -and $_ -notmatch '^\|[-| ]+\|$' })
if ($threatRows.Count -ne 10) {
    throw 'A tabela de ameaças deve conter as dez ameaças da seção 10 e seus testes.'
}

foreach ($row in $threatRows) {
    $columns = @($row.Trim('|').Split('|') | ForEach-Object { $_.Trim() })
    if ($columns.Count -ne 3 -or [string]::IsNullOrWhiteSpace($columns[2])) {
        throw "Ameaça sem evidência: $row"
    }
}

Write-Output 'Checklist de segurança: 70 requisitos ASVS L1 e ameaças documentados com teste ou justificativa.'
