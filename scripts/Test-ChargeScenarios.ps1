# Mounted Charge from its order to its end, and ordered attacks, in the game's own rules, offline (tests/MountedInteractions/Charges.cs), as a selected check of a gate.
[CmdletBinding()]
param([string]$DllPath)
$ErrorActionPreference = 'Stop'
Write-Host ("Scenarios of revision {0}, {1} file(s) changed since" -f (& git -C (Split-Path $PSScriptRoot) rev-parse HEAD), @(& git -C (Split-Path $PSScriptRoot) status --porcelain -- tests/MountedInteractions).Count)
$choice = @{}; if ($DllPath) { $choice.DllPath = $DllPath }
& (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario 'Charges.' @choice
