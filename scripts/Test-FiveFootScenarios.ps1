# The five-foot step and the rider's attack: what the cursor promises and what is walked, struck and paid, in the game's own rules, offline (tests/MountedInteractions/FiveFoot.cs), as a selected check of a gate.
[CmdletBinding()]
param([string]$DllPath, [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
Write-Host ("Scenarios of revision {0}, {1} file(s) changed since" -f (& git -C (Split-Path $PSScriptRoot) rev-parse HEAD), @(& git -C (Split-Path $PSScriptRoot) status --porcelain -- tests/MountedInteractions).Count)
$choice = @{ Configuration = $Configuration }; if ($DllPath) { $choice.DllPath = $DllPath }
& (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario 'FiveFoot.' @choice
