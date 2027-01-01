# Ordinary attacks of a mounted archer: whom an order may be aimed at, who acts, what is paid and the roll as applied, in the game's own rules, offline (tests/MountedInteractions/Archery.cs), as a selected check of a gate.
[CmdletBinding()]
param([string]$DllPath, [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
Write-Host ("Scenarios of revision {0}, {1} file(s) changed since" -f (& git -C (Split-Path $PSScriptRoot) rev-parse HEAD), @(& git -C (Split-Path $PSScriptRoot) status --porcelain -- tests/MountedInteractions).Count)
$choice = @{ Configuration = $Configuration }; if ($DllPath) { $choice.DllPath = $DllPath }
& (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario 'Archery.' @choice
