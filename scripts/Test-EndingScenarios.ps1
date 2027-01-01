# KI07B: an order to use something, and what can come between: no way to it, a charge, getting off, death, a fault (tests/MountedInteractions/Endings.cs), as a selected check of a gate.
[CmdletBinding()]
param([string]$DllPath, [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Write-Host ("Scenarios of revision {0}, {1} file(s) changed since" -f (& git -C $root rev-parse HEAD), @(& git -C $root status --porcelain -- tests/MountedInteractions).Count)
$choice = @{ Configuration = $Configuration }; if ($DllPath) { $choice.DllPath = $DllPath }
& (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario 'Endings.' @choice
