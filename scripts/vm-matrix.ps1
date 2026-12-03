#requires -Version 5.1
<#
.SYNOPSIS
    SÓ PARA MÁQUINA VIRTUAL. Uma célula da matriz de Windows da F29.7 (versão × edição × arquitetura).
.DESCRIPTION
    Identifica build, edição e arquitetura da VM e escolhe o roteiro:
      - Windows 11 (build >= 22000): modos de leitura + vm-test.ps1 (nível 3 → reverter → registro igual).
      - Windows 10 22H2 (19045) ou LTSC/IoT 2021 (19044): só modos de leitura; confere que --aplicar é recusado (código 1).
      - Builds mais antigas: só o --doctor, que deve marcar o Windows em vermelho.
    Grava artifacts\vm-matrix\<build>-<edição>-<arquitetura>.json com o resultado de cada passo.
    Com -WhatIf, só mostra o roteiro escolhido; não executa o app.
.EXAMPLE
    pwsh .\scripts\vm-matrix.ps1 -IUnderstandThisIsAVm -Exe "C:\NOVAIS\NOVAIS boost.exe"
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [switch] $IUnderstandThisIsAVm,
    [string] $Exe = (Join-Path $PSScriptRoot "..\artifacts\publish\NOVAIS boost.exe"),
    [string] $ResultsDirectory = (Join-Path $PSScriptRoot "..\artifacts\vm-matrix")
)
$ErrorActionPreference = "Stop"

$os = Get-CimInstance Win32_OperatingSystem
$computer = Get-CimInstance Win32_ComputerSystem
$bios = Get-CimInstance Win32_BIOS
$build = [int] $os.BuildNumber
$edition = (Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion").EditionID
$architecture = $env:PROCESSOR_ARCHITECTURE
$fingerprint = "$($computer.Manufacturer) $($computer.Model) $($bios.SerialNumber) $($bios.Manufacturer)"

$plan = if ($build -ge 22000) { "Windows11" } elseif ($build -ge 19044) { "Windows10ReadOnly" } else { "Unsupported" }
Write-Host "Célula: build $build · $edition · $architecture · roteiro $plan"
if (-not $PSCmdlet.ShouldProcess("$build-$edition-$architecture", "Executar o roteiro $plan")) { return }

if ($fingerprint -notmatch 'Virtual Machine|VMware|VirtualBox|innotek|QEMU|KVM|Parallels|Xen|Bochs') {
    throw "Este script só roda em máquina virtual. Detectado: $fingerprint"
}
if (-not $IUnderstandThisIsAVm) { throw "Confirme com -IUnderstandThisIsAVm (e faça um snapshot da VM antes)." }
if (-not (Test-Path -LiteralPath $Exe -PathType Leaf)) { throw "Executável não encontrado: $Exe" }

$steps = New-Object System.Collections.Generic.List[object]
function Invoke-Step([string] $Name, [string[]] $Arguments, [int] $ExpectedCode) {
    $output = & $Exe @Arguments 2>&1 | Out-String
    $code = $LASTEXITCODE
    $steps.Add([ordered]@{ name = $Name; arguments = ($Arguments -join " "); expected = $ExpectedCode; code = $code; ok = ($code -eq $ExpectedCode) })
    Write-Host ("{0,-28} código {1} (esperado {2})" -f $Name, $code, $ExpectedCode)
    return $output
}

$doctor = Invoke-Step "doctor" @("--doctor", "--json") 0
if ($plan -ne "Unsupported") {
    Invoke-Step "diagnostico" @("--diagnostico", "--json") 0 | Out-Null
    Invoke-Step "metricas" @("--metricas", "--json") 0 | Out-Null
    Invoke-Step "simular" @("--simular", "--json") 0 | Out-Null
    Invoke-Step "reparar (leitura)" @("--reparar", "--json") 0 | Out-Null
}
if ($plan -eq "Windows10ReadOnly") {
    Invoke-Step "aplicar recusado" @("--aplicar", "1", "--confirmar") 1 | Out-Null
}
if ($plan -eq "Unsupported") {
    $windows = (($doctor | ConvertFrom-Json).checks | Where-Object { $_.id -eq "windows" }).status
    $steps.Add([ordered]@{ name = "doctor marca o Windows"; expected = "Red"; code = $windows; ok = ("$windows" -eq "Red") })
}
if ($plan -eq "Windows11") {
    & (Join-Path $PSScriptRoot "vm-test.ps1") -IUnderstandThisIsAVm -Exe $Exe
    $steps.Add([ordered]@{ name = "vm-test (nível 3 e reverter)"; expected = 0; code = $LASTEXITCODE; ok = ($LASTEXITCODE -eq 0) })
}

$null = New-Item -ItemType Directory -Force -Path $ResultsDirectory
$failed = @($steps | Where-Object { -not $_.ok }).Count
$result = [ordered]@{
    date = (Get-Date).ToString("o"); build = $build; edition = $edition; architecture = $architecture; plan = $plan
    caption = $os.Caption; ok = ($failed -eq 0); steps = $steps
}
$path = Join-Path $ResultsDirectory "$build-$edition-$architecture.json"
$result | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $path -Encoding UTF8
Write-Host "Resultado: $path"
if ($failed -gt 0) { throw "$failed passo(s) falharam." }
Write-Host "OK"
