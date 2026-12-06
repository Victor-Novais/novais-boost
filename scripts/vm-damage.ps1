<#
.SYNOPSIS
    SÓ PARA MÁQUINA VIRTUAL. Reproduz o estrago típico de "pacotes de FPS" para testar o Modo Reparar (F14).
.DESCRIPTION
    Em uma VM descartável, deixa o Windows em um estado degradado para o Modo Reparar detectar e restaurar:
      - BCD: useplatformclock, disabledynamictick e tscsyncpolicy forçados
      - serviços BITS e Windows Update desativados
      - FeatureSettingsOverride = 3 (mitigações Spectre/Meltdown desligadas)
      - política NoAutoUpdate
      - Win32PrioritySeparation fora da faixa, LargeSystemCache e DisablePagingExecutive ligados
      - TCP: autotuning desligado e RSS desligado
    O estado do BCD, serviços, registro e TCP é exportado antes da primeira alteração. Não desliga o Defender nem o arquivo de paginação.
    Recusa rodar fora de uma VM (Hyper-V, VMware, VirtualBox, QEMU/KVM, Parallels) e sem -IUnderstandThisIsAVm.
    Faça um snapshot da VM antes. Depois: NOVAIS boost → [10] Modo Reparar → restaurar → reiniciar → --reparar sem itens.
.EXAMPLE
    pwsh .\scripts\vm-damage.ps1 -IUnderstandThisIsAVm
#>
 [CmdletBinding(SupportsShouldProcess = $true)]
param(
    [switch] $IUnderstandThisIsAVm,
    [string] $BackupDirectory = (Join-Path ([IO.Path]::GetTempPath()) ("NOVAIS-vm-damage-backup-" + (Get-Date -Format 'yyyyMMdd-HHmmss')))
)
$ErrorActionPreference = "Stop"

$computer = Get-CimInstance Win32_ComputerSystem
$bios = Get-CimInstance Win32_BIOS
$fingerprint = "$($computer.Manufacturer) $($computer.Model) $($bios.SerialNumber) $($bios.Manufacturer)"
$isVm = $fingerprint -match 'Virtual Machine|VMware|VirtualBox|innotek|QEMU|KVM|Parallels|Xen|Bochs'
if (-not $isVm) {
    throw "Este script só roda em máquina virtual. Detectado: $fingerprint"
}
if (-not $IUnderstandThisIsAVm) {
    throw "Confirme com -IUnderstandThisIsAVm (e faça um snapshot da VM antes)."
}
$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw "Rode como administrador."
}

Write-Host "VM detectada ($fingerprint). Estragando de propósito..." -ForegroundColor Yellow
if (-not $PSCmdlet.ShouldProcess($computer.Manufacturer + " " + $computer.Model, "modify the VM for repair testing")) { return }

# Keep a durable record of everything this fixture changes before touching the guest.
$backup = [IO.Path]::GetFullPath($BackupDirectory)
if (Test-Path -LiteralPath $backup) { throw "O diretório de backup já existe: $backup" }
$null = New-Item -ItemType Directory -Path $backup -Force
$registryBackups = @(
    @{ Key = 'HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management'; Path = 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management'; File = 'memory-management.reg' },
    @{ Key = 'HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl'; Path = 'HKLM:\SYSTEM\CurrentControlSet\Control\PriorityControl'; File = 'priority-control.reg' },
    @{ Key = 'HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU'; Path = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU'; File = 'windows-update-au.reg' }
)
$registryState = foreach ($entry in $registryBackups) {
    $exists = Test-Path -LiteralPath $entry.Path
    if ($exists) {
        & reg.exe export $entry.Key (Join-Path $backup $entry.File) /y | Out-Null
        if ($LASTEXITCODE) { throw "Falha ao exportar $($entry.Key) para backup." }
    }
    [ordered]@{ key = $entry.Key; existed = $exists; export = $(if ($exists) { $entry.File } else { $null }) }
}
$serviceState = @('BITS', 'wuauserv') | ForEach-Object {
    $service = Get-CimInstance Win32_Service -Filter "Name='$_'"
    if ($null -eq $service) { throw "Serviço obrigatório para a fixture não existe: $_" }
    [ordered]@{ name = $service.Name; startMode = $service.StartMode; state = $service.State }
}
$bcdPath = Join-Path $backup 'bcd-store'
& bcdedit.exe /export $bcdPath | Out-Null
if ($LASTEXITCODE) { throw 'Falha ao exportar o BCD antes das alterações.' }
$inventory = [ordered]@{
    createdAt = [datetimeoffset]::UtcNow.ToString('o')
    fingerprint = $fingerprint
    registry = @($registryState)
    services = @($serviceState)
    tcpGlobal = (& netsh.exe int tcp show global | Out-String)
    bcdExport = 'bcd-store'
}
$inventory | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $backup 'backup.json') -Encoding UTF8
Write-Host "Backup exportado antes da fixture: $backup" -ForegroundColor Cyan

bcdedit /set "{current}" useplatformclock yes | Out-Null
bcdedit /set "{current}" disabledynamictick yes | Out-Null
bcdedit /set "{current}" tscsyncpolicy legacy | Out-Null

Set-Service -Name BITS -StartupType Disabled
Set-Service -Name wuauserv -StartupType Disabled

$mm = "HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management"
Set-ItemProperty $mm -Name FeatureSettingsOverride -Value 3 -Type DWord
Set-ItemProperty $mm -Name FeatureSettingsOverrideMask -Value 3 -Type DWord
Set-ItemProperty $mm -Name LargeSystemCache -Value 1 -Type DWord
Set-ItemProperty $mm -Name DisablePagingExecutive -Value 1 -Type DWord
Set-ItemProperty "HKLM:\SYSTEM\CurrentControlSet\Control\PriorityControl" -Name Win32PrioritySeparation -Value 0xFF -Type DWord

New-Item "HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU" -Force | Out-Null
Set-ItemProperty "HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU" -Name NoAutoUpdate -Value 1 -Type DWord

netsh int tcp set global autotuninglevel=disabled | Out-Null
netsh int tcp set global rss=disabled | Out-Null

Write-Host "Pronto. Reinicie a VM e rode: NOVAIS boost.exe --reparar" -ForegroundColor Green
