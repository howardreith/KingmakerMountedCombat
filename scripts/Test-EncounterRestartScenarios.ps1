# The scenarios of a fight that a scene interrupts and of a partner who leaves and returns (Restart.cs, Rejoin.cs), as a selected check of a gate:
# which build and which scenarios were judged, every verdict, and what native did in every round. Before that, that an empty selection is refused.
[CmdletBinding()]
param([string]$DllPath, [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$play = Join-Path $PSScriptRoot 'Invoke-EncounterRestartScenarios.ps1'
foreach ($case in @{ Name = 'an empty selection'; Value = @() }, @{ Name = 'no selection at all'; Value = $null }, @{ Name = 'an empty name'; Value = @('Rejoin.', '') }, @{ Name = 'a scenario that does not exist'; Value = @('NoSuchScenario.') }) {
    $refused = $false
    # One process of its own would do the same; the refusal is all that counts here.
    try { & $play -Scenario $case.Value 6>&1 | Out-Null } catch { $refused = $true }
    if (-not $refused) { throw "FAIL $($case.Name) is reported as passed" }
    Write-Host "PASS $($case.Name) is refused"
}
$root = Split-Path $PSScriptRoot
$tests = Join-Path $root 'tests/MountedInteractions'
$revision = & git -C $root rev-parse HEAD
$changed = @(& git -C $root status --porcelain -- $tests).Count
Write-Host ("Scenarios of revision {0}{1}" -f $revision, $(if ($changed) { ", $changed file(s) changed since" }))
$choice = @{ Configuration = $Configuration }; if ($DllPath) { $choice.DllPath = $DllPath }
& $play @choice
