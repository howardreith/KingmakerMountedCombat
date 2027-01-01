# The Ranger's companion list, and the animals the Horse and the Riding Dog are built from, changed by another mod: the built mod's whole registration and its own switch on stand-ins for the shipped
# blueprints, offline (tests/MountedInteractions/RangerList.cs), as a selected check of a gate. Not covered: the Cavalier's own registration, which waits for the game's root there.
[CmdletBinding()]
param([string]$DllPath, [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$choice = @{ Configuration = $Configuration }; if ($DllPath) { $choice.DllPath = $DllPath }
& (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario 'RangerList.' @choice
