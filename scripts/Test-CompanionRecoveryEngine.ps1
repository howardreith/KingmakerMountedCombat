param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# The compiled companion recovery engine (log, landing die, setting leases, area change, rest, custody) without a loaded world. Offline evidence only.
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources 'CompanionRecoveryProbe.cs'
if ([CompanionRecoveryProbe]::Run($kmc) -ne 0) { exit 1 }
exit 0
