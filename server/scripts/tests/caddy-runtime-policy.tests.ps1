$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$caddyfilePath = Join-Path $repoRoot 'server/deploy/Caddyfile'
$composePath = Join-Path $repoRoot 'server/deploy/compose.yaml'
$dockerfilePath = Join-Path $repoRoot 'server/web/Dockerfile'
$goModPath = Join-Path $repoRoot 'server/web/caddy/go.mod'
$vexPath = Join-Path $repoRoot 'server/deploy/caddy.vex.json'
$trivyConfigPath = Join-Path $repoRoot 'server/deploy/trivy.yaml'

$caddyfile = Get-Content -LiteralPath $caddyfilePath -Raw
$siteAddresses = @(
    foreach ($line in ($caddyfile -split "`r?`n")) {
        if ($line -match '^\s*(http://\S+|:\d+)\s*\{\s*$') {
            $Matches[1]
        }
    }
)
if ($siteAddresses.Count -ne 3 -or @($siteAddresses | Where-Object { $_ -notmatch '^http://|^:\d+$' }).Count -ne 0) {
    throw 'O Caddyfile deve conter somente os três listeners HTTP aprovados.'
}
if ($caddyfile -match '(?im)^\s*(?:tls|pki)\b') {
    throw 'A configuração Caddy não pode ativar TLS, PKI ou ACME sem revisar a declaração VEX.'
}

$compose = Get-Content -LiteralPath $composePath -Raw
$webMatch = [regex]::Match($compose, '(?ms)^  web:[ \t]*\r?\n(?<block>.*?)(?=^  [^\s]|\z)')
if (-not $webMatch.Success -or $webMatch.Groups['block'].Value -match '(?m)^\s+ports\s*:') {
    throw 'O serviço web não pode publicar portas de Caddy no host.'
}

$vex = Get-Content -LiteralPath $vexPath -Raw | ConvertFrom-Json
if ($vex.statements.Count -ne 1 -or
    $vex.statements[0].vulnerability.name -ne 'CVE-2026-116587' -or
    $vex.statements[0].status -ne 'not_affected' -or
    $vex.statements[0].justification -ne 'vulnerable_code_not_in_execute_path' -or
    $vex.statements[0].products[0].'@id' -ne 'pkg:oci/novais-server-web?repository_url=novais-server-web' -or
    $vex.statements[0].products[0].subcomponents[0].'@id' -ne 'pkg:golang/github.com/go-jose/go-jose/v3@v3.0.5' -or
    $vex.statements[0].impact_statement -notmatch 'HTTP-only Caddyfile') {
    throw 'A declaração VEX precisa estar limitada ao componente, imagem e configuração executados.'
}

$trivyConfig = Get-Content -LiteralPath $trivyConfigPath -Raw
if ($trivyConfig -notmatch '(?m)^\s+vex:\s*$' -or
    $trivyConfig -notmatch '(?m)^\s+- server/deploy/caddy\.vex\.json\s*$') {
    throw 'O gate Trivy deve carregar a declaração OpenVEX versionada.'
}

$dockerfile = Get-Content -LiteralPath $dockerfilePath -Raw
$goMod = Get-Content -LiteralPath $goModPath -Raw
if ($dockerfile -notmatch 'golang:1\.27\.5-alpine3\.25@sha256:[0-9a-f]{64}' -or
    $dockerfile -notmatch '(?m)^FROM scratch\s*$' -or
    $goMod -notmatch '(?m)^require github\.com/caddyserver/caddy/v2 v2\.11\.9\s*$' -or
    $goMod -notmatch '(?m)^\s*github\.com/klauspost/compress v1\.20\.2(?:\s+// indirect)?\s*$' -or
    $goMod -notmatch '(?m)^\s*golang\.org/x/net v0\.62\.0(?:\s+// indirect)?\s*$') {
    throw 'A imagem Caddy precisa usar o runtime mínimo e as versões corrigidas/pinadas.'
}

Write-Output 'Política Caddy: listeners HTTP, painel isolado, VEX restrita e imagem runtime mínima validados.'
