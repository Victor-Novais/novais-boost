[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $ProjectName,
    [Parameter(Mandatory)][string] $EnvFile,
    [Parameter(Mandatory)][string] $ComposeOverride
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ($env:GITHUB_ACTIONS -ne 'true' -or $env:NOVAIS_E2E -ne 'true') {
    throw 'A varredura do banco só pode rodar no Compose E2E isolado da CI.'
}
if ($ProjectName -notmatch '^novais-test-e2e-[A-Za-z0-9-]+$') {
    throw 'Recusando projeto Compose fora do prefixo exclusivo E2E.'
}

$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
foreach ($path in @($EnvFile, $ComposeOverride)) {
    $resolved = [IO.Path]::GetFullPath($path)
    if (-not $resolved.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase) -or -not (Test-Path -LiteralPath $resolved -PathType Leaf)) {
        throw 'Os arquivos de ambiente e override do Compose devem existir somente em %TEMP%.'
    }
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$composeFile = Join-Path $repoRoot 'server/deploy/compose.yaml'
$composeBase = @('--project-name', $ProjectName, '--env-file', [IO.Path]::GetFullPath($EnvFile), '--file', $composeFile, '--file', [IO.Path]::GetFullPath($ComposeOverride))
$query = @'
DO $privacy_scan$
DECLARE
    candidate record;
    matched boolean;
    needles text[] := ARRAY[
        '%192.0.2.42%',
        '%novais_e2e_user_sentinel%',
        '%novais_e2e_machine_sentinel%',
        '%machinename=%',
        '%username=%'
    ];
BEGIN
    IF (SELECT count(*) FROM public.reports_raw) < 2 THEN
        RAISE EXCEPTION 'E2E did not persist its two sample reports before the privacy scan.';
    END IF;

    FOR candidate IN
        SELECT table_schema, table_name, column_name
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND (data_type IN ('text', 'character varying', 'character', 'json', 'jsonb', 'inet')
               OR udt_name IN ('inet', '_text', '_varchar', '_bpchar'))
    LOOP
        EXECUTE format(
            'SELECT EXISTS (SELECT 1 FROM %I.%I WHERE lower(%I::text) LIKE ANY ($1))',
            candidate.table_schema, candidate.table_name, candidate.column_name)
        INTO matched
        USING needles;

        IF matched THEN
            RAISE EXCEPTION 'Unredacted E2E personal data found in %.%.%',
                candidate.table_schema, candidate.table_name, candidate.column_name;
        END IF;
    END LOOP;
END;
$privacy_scan$;
'@
$output = @(& docker compose @composeBase exec -T postgres psql --no-psqlrc --set=ON_ERROR_STOP=1 --username novais_e2e --dbname novais_e2e --command $query 2>&1)
if ($LASTEXITCODE -ne 0) {
    throw "Persisted-data privacy scan failed: $($output -join [Environment]::NewLine)"
}

Write-Output 'Privacy DB scan: both sample reports persisted and no IP, username, or MachineName sentinels remain in text, JSON, or network-address columns.'
