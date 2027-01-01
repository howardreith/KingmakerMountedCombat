# The Paladin's mount in the game's own rules, offline (tests/MountedInteractions), as a selected check of a gate: which build was judged, every verdict,
# and a failure if a group is missing, empty or red.
[CmdletBinding()]
param([string]$DllPath, [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
Write-Host ("Scenarios of revision {0}, {1} file(s) changed since" -f (& git -C (Split-Path $PSScriptRoot) rev-parse HEAD), @(& git -C (Split-Path $PSScriptRoot) status --porcelain -- tests/MountedInteractions).Count)
$choice = @{ Configuration = $Configuration }; if ($DllPath) { $choice.DllPath = $DllPath }
foreach ($group in 'Smite.', 'BondedMount.') { & (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario $group @choice }
