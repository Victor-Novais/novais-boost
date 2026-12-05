$ErrorActionPreference = "Stop"
$scriptPath = Join-Path (Split-Path $PSScriptRoot -Parent) "update-mutation-evidence.ps1"
$tempRoot = Join-Path ([IO.Path]::GetTempPath()) ("novais-mutation-evidence-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tempRoot | Out-Null

function Assert-True([bool] $Condition, [string] $Message) {
    if (-not $Condition) { throw $Message }
}

try {
    $logPath = Join-Path $tempRoot "mutation.log"
    $evidencePath = Join-Path $tempRoot "audit-evidence.json"
    $whatIfPath = Join-Path $tempRoot "whatif.json"
    $boundaryPath = Join-Path $tempRoot "boundary.json"
    $missingScorePath = Join-Path $tempRoot "missing-score.log"
    $initial = '{"_comment":"keep","mutation":{"score":81.91,"source":"old","date":"2026-12-04"},"other":{"keep":true}}'
    [IO.File]::WriteAllText($evidencePath, $initial, [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($whatIfPath, $initial, [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($boundaryPath, $initial, [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($logPath, "noise`nThe final mutation score is 84.28 %`n", [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($missingScorePath, "Stryker did not produce a score.", [Text.UTF8Encoding]::new($false))

    & $scriptPath -LogPath $logPath -EvidencePath $evidencePath -RunId "12345" -Date "2026-12-05T01:02:03+00:00" | Out-Null
    $updated = Get-Content -LiteralPath $evidencePath -Raw -Encoding utf8 | ConvertFrom-Json
    Assert-True ($updated.mutation.score -eq 84.28) "The Stryker score was not saved."
    Assert-True ($updated.mutation.source -eq "GitHub Actions mutation.yml run 12345") "The workflow run was not recorded."
    Assert-True ($updated.mutation.date -eq "2026-12-05") "The UTC date was not recorded."
    Assert-True ($updated._comment -eq "keep" -and $updated.other.keep) "Unrelated audit evidence was changed."

    $beforeRejectedScore = [IO.File]::ReadAllText($evidencePath)
    $rejected = $false
    [IO.File]::WriteAllText($logPath, "The final mutation score is 82.99 %", [Text.UTF8Encoding]::new($false))
    try { & $scriptPath -LogPath $logPath -EvidencePath $evidencePath -RunId "12346" | Out-Null }
    catch { $rejected = $true }
    Assert-True $rejected "A score below the configured minimum was accepted."
    Assert-True ([IO.File]::ReadAllText($evidencePath) -eq $beforeRejectedScore) "A rejected score changed the evidence file."

    [IO.File]::WriteAllText($logPath, "The final mutation score is 83.00 %", [Text.UTF8Encoding]::new($false))
    & $scriptPath -LogPath $logPath -EvidencePath $boundaryPath -RunId "12349" | Out-Null
    $boundary = Get-Content -LiteralPath $boundaryPath -Raw -Encoding utf8 | ConvertFrom-Json
    Assert-True ($boundary.mutation.score -eq 83) "The configured 83% boundary was rejected."

    $missingRejected = $false
    try { & $scriptPath -LogPath $missingScorePath -EvidencePath $evidencePath -RunId "12347" | Out-Null }
    catch { $missingRejected = $true }
    Assert-True $missingRejected "A log without a Stryker score was accepted."

    $beforeWhatIf = [IO.File]::ReadAllText($whatIfPath)
    [IO.File]::WriteAllText($logPath, "The final mutation score is 84.28 %", [Text.UTF8Encoding]::new($false))
    & $scriptPath -LogPath $logPath -EvidencePath $whatIfPath -RunId "12348" -WhatIf | Out-Null
    Assert-True ([IO.File]::ReadAllText($whatIfPath) -eq $beforeWhatIf) "WhatIf changed the evidence file."

    Write-Output "Mutation evidence tests passed (score parsing, minimum, missing score, preservation, and WhatIf)."
}
finally {
    Remove-Item -LiteralPath $tempRoot -Recurse -Force
}
