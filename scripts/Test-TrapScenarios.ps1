# WORLD-02: a party on the move and an armed trap, in the game's own rules, offline (tests/MountedInteractions/Traps.cs), as a selected check of a gate. The same story in the game is the plan trap-use.
[CmdletBinding()]
param([string]$DllPath, [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Write-Host ("Scenarios of revision {0}, {1} file(s) changed since" -f (& git -C $root rev-parse HEAD), @(& git -C $root status --porcelain -- tests/MountedInteractions).Count)
$choice = @{ Configuration = $Configuration }; if ($DllPath) { $choice.DllPath = $DllPath }
& (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario 'Traps.' @choice
