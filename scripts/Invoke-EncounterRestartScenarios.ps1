# The encounter-restart scenarios (tests/MountedInteractions/Restart.cs) alone, on the offline game table: the installed game's own controllers,
# commands, turns and rules on stand-in Unity, no game window, no saves. Test-MountedInteractionBehavior.ps1 plays them with all the others.
# -DllPath judges any build with the same scenarios, before or after a change.
[CmdletBinding()]
param([string]$DllPath, [string]$Scenario = 'Restart.')
$ErrorActionPreference = 'Stop'
if (-not $DllPath) { $DllPath = Join-Path $PSScriptRoot '../bin/Release/KingmakerMountedCombat.dll' }
& (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -DllPath $DllPath -Scenario $Scenario
