$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$privacy = [Regex]::Replace((Get-Content -LiteralPath (Join-Path $repoRoot 'docs/PRIVACIDADE.md') -Raw -Encoding utf8), '\s+', ' ')
$beta = [Regex]::Replace((Get-Content -LiteralPath (Join-Path $repoRoot 'docs/BETA_TESTADOR.md') -Raw -Encoding utf8), '\s+', ' ')

$requiredPrivacy = @(
    'API do servidor próprio NOVAIS por HTTPS',
    '## Destino e tratamento no servidor',
    'não há servidor de produção ativo nem coleta remota',
    'senha, TOTP e a camada externa de acesso',
    'retenção padrão de 12 meses',
    'backups são cifrados e mantidos em até 30 arquivos',
    'MachineName',
    'não o grava no banco',
    'DELETE /v1/installations/me'
)

$requiredBeta = @(
    'entrada em produção assistida',
    'servidor próprio NOVAIS por HTTPS',
    'URL de destino e o que é enviado',
    '30 dias',
    'até 12 meses',
    'não grava endereços IP',
    'Erros e base coletiva têm consentimentos separados',
    'de o servidor estar disponível e processar o pedido'
)

foreach ($phrase in $requiredPrivacy) {
    if (-not $privacy.Contains($phrase, [StringComparison]::OrdinalIgnoreCase)) {
        throw "A política de privacidade não informa: $phrase"
    }
}

foreach ($phrase in $requiredBeta) {
    if (-not $beta.Contains($phrase, [StringComparison]::OrdinalIgnoreCase)) {
        throw "O guia beta não informa: $phrase"
    }
}

if ($beta -match 'P-12/P-13') {
    throw 'O guia beta ainda depende do antigo receptor Drive P-12.'
}

Write-Output 'Política de privacidade e guia beta identificam o servidor próprio, consentimento, retenção, fila e exclusão.'
