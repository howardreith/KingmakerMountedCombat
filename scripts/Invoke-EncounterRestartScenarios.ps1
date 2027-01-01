# The encounter-restart and rejoin scenarios (tests/MountedInteractions/Restart.cs and Rejoin.cs) alone, on the offline game table: the installed game's own controllers,
# commands, turns and rules on stand-in Unity, no game window, no saves. Test-MountedInteractionBehavior.ps1 plays them with all the others.
# -DllPath judges any build with the same scenarios, before or after a change.
[CmdletBinding()]
param([string]$DllPath, [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release', [string[]]$Scenario = @('Restart.', 'Rejoin.'))
$ErrorActionPreference = 'Stop'
# Nothing selected is not a passed selection.
if (-not $Scenario -or @($Scenario | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'No scenario is selected: leave -Scenario out to play both groups.' }
if (-not $DllPath) { $DllPath = Join-Path $PSScriptRoot "../bin/$Configuration/KingmakerMountedCombat.dll" }
foreach ($part in $Scenario) { & (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -DllPath $DllPath -Scenario $part }
