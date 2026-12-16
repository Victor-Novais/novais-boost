[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectName = 'novais-test-backup-' + [Guid]::NewGuid().ToString('N')
$repoRoot = [IO.Path]::GetFullPath((Join-Path (Join-Path $PSScriptRoot '..') '..'))
$composeFile = Join-Path (Join-Path (Join-Path $repoRoot 'server') 'deploy') 'compose.backup-test.yaml'
$composeBase = @('--project-name', $projectName, '--file', $composeFile)
$started = $false

if (-not $PSCmdlet.ShouldProcess($projectName, 'Run isolated backup, retention, and restore test')) {
    return
}

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker CLI is required to run the isolated Compose restore test.'
}

function Invoke-Compose {
    param([Parameter(Mandatory)][string[]] $ComposeArguments)

    $output = @(& docker compose @script:composeBase @ComposeArguments 2>&1)
    $exitCode = $LASTEXITCODE
    $text = @($output | ForEach-Object { $_.ToString() })
    if ($exitCode -ne 0) {
        $command = ($ComposeArguments | ForEach-Object { "'$_'" }) -join ' '
        $serviceLogs = @(& docker compose @script:composeBase logs --no-color 2>&1 | ForEach-Object { $_.ToString() })
        throw "docker compose exited with ${exitCode} while running '$command': $($text -join [Environment]::NewLine)`nCompose service logs:`n$($serviceLogs -join [Environment]::NewLine)"
    }

    return $text
}

function Invoke-ComposeFailure {
    param([Parameter(Mandatory)][string[]] $ComposeArguments)

    $output = @(& docker compose @script:composeBase @ComposeArguments 2>&1)
    $exitCode = $LASTEXITCODE
    $text = @($output | ForEach-Object { $_.ToString() })
    if ($exitCode -eq 0) {
        throw 'A restore without explicit database replacement confirmation unexpectedly succeeded.'
    }

    return $text
}

function Wait-ForDatabase {
    param([Parameter(Mandatory)][string] $ServiceName)

    for ($attempt = 0; $attempt -lt 60; $attempt++) {
        try {
            $null = Invoke-Compose -ComposeArguments @(
                'exec', '-T', $ServiceName, 'pg_isready', '-U', 'backup_test', '-d', 'backup_test'
            )
            return
        }
        catch {
            Start-Sleep -Seconds 1
        }
    }

    throw "Compose test database '$ServiceName' did not become ready."
}

function Get-Count {
    param([Parameter(Mandatory)][string[]] $ComposeArguments)

    $lines = Invoke-Compose -ComposeArguments $ComposeArguments
    $values = @($lines | ForEach-Object { $_.Trim() } | Where-Object { $_ -match '^\d+(\|\d+)*$' })
    if ($values.Count -ne 1) {
        throw "Compose count query returned an unexpected value: $($lines -join "`n")"
    }

    return $values[0]
}

try {
    $null = Invoke-Compose -ComposeArguments @('config', '--quiet')
    $started = $true
    $null = Invoke-Compose -ComposeArguments @('up', '-d', 'postgres-source', 'postgres-restore')
    Wait-ForDatabase -ServiceName 'postgres-source'
    Wait-ForDatabase -ServiceName 'postgres-restore'

    $seedSql = 'CREATE TABLE restore_fixture (id integer PRIMARY KEY, value text NOT NULL); INSERT INTO restore_fixture VALUES (1, ''alpha''), (2, ''bravo''), (3, ''charlie''); CREATE TABLE restore_metadata (id integer PRIMARY KEY); INSERT INTO restore_metadata VALUES (1);'
    $null = Invoke-Compose -ComposeArguments @(
        'exec', '-T', 'postgres-source', 'psql', '--username', 'backup_test', '--dbname', 'backup_test',
        '--set', 'ON_ERROR_STOP=1', '--command', $seedSql
    )

    $keyOutput = Invoke-Compose -ComposeArguments @(
        'run', '--rm', '--no-deps', '--entrypoint', 'age-keygen', 'backup', '-o', '/test-keys/identity'
    )
    $keyMatch = [regex]::Match(($keyOutput -join "`n"), 'Public key: (?<recipient>age1[a-z0-9]+)')
    if (-not $keyMatch.Success) {
        throw 'age-keygen did not return a public recipient for the temporary test key.'
    }
    $recipient = $keyMatch.Groups['recipient'].Value

    $null = Invoke-Compose -ComposeArguments @(
        'run', '--rm', '--no-deps', '--entrypoint', 'rclone', 'backup', '--config', '/test-keys/rclone.conf',
        'config', 'create', 'retention-test', 'local'
    )

    $seedBackups = 'set -eu; mkdir -p /rclone/remote; i=1; while [ "$i" -le 31 ]; do suffix=$(printf "%02d" "$i"); printf stale > "/backups/novais-0000000000-20000101T000000Z-${suffix}.dump.age"; printf stale > "/rclone/remote/novais-0000000000-20000101T000000Z-${suffix}.dump.age"; i=$((i + 1)); done'
    $null = Invoke-Compose -ComposeArguments @(
        'run', '--rm', '--no-deps', '--entrypoint', '/bin/sh', 'backup', '-ec', $seedBackups
    )

    $backupOutput = Invoke-Compose -ComposeArguments @(
        'run', '--rm', '--no-deps', '-e', "AGE_RECIPIENT=$recipient", '-e', 'RCLONE_REMOTE=retention-test:/rclone/remote',
        'backup', 'backup'
    )
    $backupMatch = [regex]::Match(($backupOutput -join "`n"), 'Backup created: (?<path>/backups/novais-[^\s]+\.dump\.age)')
    if (-not $backupMatch.Success) {
        throw 'Backup image did not report the encrypted archive path.'
    }
    $backupPath = $backupMatch.Groups['path'].Value

    $localCount = Get-Count -ComposeArguments @(
        'run', '--rm', '--no-deps', '--entrypoint', '/bin/sh', 'backup', '-ec',
        'set -- /backups/novais-*.dump.age; if [ -e "$1" ]; then echo "$#"; else echo 0; fi'
    )
    if ($localCount -ne '30') {
        throw "Local retention kept $localCount archives; expected 30."
    }

    $remoteCount = Get-Count -ComposeArguments @(
        'run', '--rm', '--no-deps', '--entrypoint', '/bin/sh', 'backup',
        '-ec', 'rclone --config /test-keys/rclone.conf lsjson --files-only --include ''novais-*.dump.age'' retention-test:/rclone/remote | jq ''length'''
    )
    if ($remoteCount -ne '30') {
        throw "Remote retention kept $remoteCount archives; expected 30."
    }

    $rejectedRestore = Invoke-ComposeFailure -ComposeArguments @(
        'run', '--rm', '--no-deps', '-e', "AGE_RECIPIENT=$recipient", 'backup', 'restore', '--file', $backupPath,
        '--identity', '/test-keys/identity'
    )
    if (-not (($rejectedRestore -join "`n").Contains('--confirm-database-replacement', [StringComparison]::Ordinal))) {
        throw 'Restore did not explain its required explicit confirmation.'
    }
    $unchangedTableCount = Get-Count -ComposeArguments @(
        'exec', '-T', 'postgres-restore', 'psql', '--username', 'backup_test', '--dbname', 'backup_test', '-At',
        '--command', "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'restore_fixture';"
    )
    if ($unchangedTableCount -ne '0') {
        throw 'Restore without confirmation changed the target database.'
    }

    $null = Invoke-Compose -ComposeArguments @(
        'run', '--rm', '--no-deps', '-e', "PGHOST=postgres-restore", '-e', "AGE_RECIPIENT=$recipient",
        'backup', 'restore', '--file', $backupPath, '--identity', '/test-keys/identity', '--confirm-database-replacement'
    )

    $restoredCounts = Get-Count -ComposeArguments @(
        'exec', '-T', 'postgres-restore', 'psql', '--username', 'backup_test', '--dbname', 'backup_test', '-At',
        '--command', 'SELECT (SELECT count(*) FROM restore_fixture)::text || ''|'' || (SELECT count(*) FROM restore_metadata)::text;'
    )
    if ($restoredCounts -ne '3|1') {
        throw "Restored row counts were '$restoredCounts'; expected '3|1'."
    }

    $localCountAfterRestore = Get-Count -ComposeArguments @(
        'run', '--rm', '--no-deps', '--entrypoint', '/bin/sh', 'backup', '-ec',
        'set -- /backups/novais-*.dump.age; if [ -e "$1" ]; then echo "$#"; else echo 0; fi'
    )
    $remoteCountAfterRestore = Get-Count -ComposeArguments @(
        'run', '--rm', '--no-deps', '--entrypoint', '/bin/sh', 'backup',
        '-ec', 'rclone --config /test-keys/rclone.conf lsjson --files-only --include ''novais-*.dump.age'' retention-test:/rclone/remote | jq ''length'''
    )
    if ($localCountAfterRestore -ne '30' -or $remoteCountAfterRestore -ne '30') {
        throw 'Pre-restore backup did not preserve the 30-archive local and remote retention limits.'
    }
    $sourceArchiveName = [IO.Path]::GetFileName($backupPath)
    $localSourceArchive = Get-Count -ComposeArguments @(
        'run', '--rm', '--no-deps', '--entrypoint', '/bin/sh', 'backup', '-ec',
        "test -f '/backups/$sourceArchiveName' && echo 1 || echo 0"
    )
    $remoteSourceArchive = Get-Count -ComposeArguments @(
        'run', '--rm', '--no-deps', '--entrypoint', '/bin/sh', 'backup',
        '-ec', "rclone --config /test-keys/rclone.conf lsjson --files-only --include 'novais-*.dump.age' retention-test:/rclone/remote | jq --arg name '$sourceArchiveName' '[.[] | select(.Name == `$name)] | length'"
    )
    if ($localSourceArchive -ne '1' -or $remoteSourceArchive -ne '1') {
        throw "Restore archive preservation check returned local='$localSourceArchive' and remote='$remoteSourceArchive'; expected both to be 1."
    }

    Write-Output 'Encrypted backup, local/remote retention (30), and database restore counts passed.'
}
finally {
    if ($started) {
        $null = & docker compose @composeBase down --volumes --remove-orphans 2>&1
        if ($LASTEXITCODE -ne 0) {
            Write-Warning "Could not clean isolated Compose project '$projectName'; remove only that project and its volumes."
        }
    }
}
