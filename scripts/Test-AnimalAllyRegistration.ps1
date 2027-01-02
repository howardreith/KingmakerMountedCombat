# Call of the Wild's feat Animal Ally and this mod's two companions: the built mod's whole registration and its own switch on stand-ins for the shipped blueprints, offline
# (tests/MountedInteractions/AnimalAlly.cs), as a selected check of a gate. -DllPath judges any build, so the released one shows what changed.
[CmdletBinding()]
param([string]$DllPath, [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$choice = @{ Configuration = $Configuration }; if ($DllPath) { $choice.DllPath = $DllPath }
& (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario 'AnimalAlly.' @choice
