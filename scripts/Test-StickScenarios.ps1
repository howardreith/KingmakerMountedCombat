# Direct control of a pair with the mouse and with a pad: every order, the held stick beside a charge and beside a busy unit, followers, the AI switch, in the game's own rules, offline (tests/MountedInteractions/Stick.cs), as a selected check of a gate.
[CmdletBinding()]
param([string]$DllPath, [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Write-Host ("Scenarios of revision {0}, {1} file(s) changed since" -f (& git -C $root rev-parse HEAD), @(& git -C $root status --porcelain -- tests/MountedInteractions).Count)
# With a pad the mouse's selection does not exist. Only the place that chooses between the two, and the one that counts as the game's own turn start counts, may read it.
$allowed = 'NativeSelection.cs', 'MountedCombatController.Charge.cs'
$readers = @(Get-ChildItem -LiteralPath (Join-Path $root 'src/KingmakerMountedCombat/Integration') -Filter *.cs | Where-Object { $allowed -cnotcontains $_.Name } |
    Select-String -CaseSensitive -Pattern '(?<!Unit)SelectionManager\.Instance')
if ($readers.Count) { throw "The mouse's selection is read directly, which finds nobody with a pad: $(($readers | ForEach-Object { "$($_.Filename):$($_.LineNumber)" }) -join ', ')" }
Write-Host 'PASS everybody asks for the selection the game itself uses'
$choice = @{ Configuration = $Configuration }; if ($DllPath) { $choice.DllPath = $DllPath }
& (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario 'Stick.' @choice
