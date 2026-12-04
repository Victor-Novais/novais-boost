<#
.SYNOPSIS
    F32.6: gera docs/REVISAO_EN.md, a tabela português × inglês de todas as chaves de data/i18n, para a pessoa que revisa o inglês (P-10).
    Depois da revisão, corrija direto em data/i18n/en-US.json e rode o script de novo para atualizar a tabela.
#>
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$pt = Get-Content -LiteralPath (Join-Path $root "data/i18n/pt-BR.json") -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
$en = Get-Content -LiteralPath (Join-Path $root "data/i18n/en-US.json") -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
function Cell([string] $Text) { return $Text.Replace("|", "\|").Replace("`r", " ").Replace("`n", " ") }
$lines = @(
    "# Revisão do inglês (P-10)",
    "",
    "Gerado por ``scripts/i18n-review.ps1``. Corrija o texto em ``data/i18n/en-US.json`` (a coluna *Inglês* mostra o valor atual) e mantenha os marcadores como ``{0}`` e ``{1}``.",
    "O manual em inglês está em [MANUAL.en.md](MANUAL.en.md).",
    "",
    "| Chave | Português | Inglês |",
    "|---|---|---|"
)
foreach ($key in ($pt.Keys | Sort-Object -CaseSensitive)) {
    $lines += "| ``$key`` | $(Cell $pt[$key]) | $(Cell $en[$key]) |"
}
[IO.File]::WriteAllText((Join-Path $root "docs/REVISAO_EN.md"), (($lines -join "`n") + "`n"), (New-Object Text.UTF8Encoding($false)))
Write-Host "docs/REVISAO_EN.md com $($pt.Count) chaves."
