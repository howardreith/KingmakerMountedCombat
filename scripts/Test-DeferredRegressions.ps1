# The cases that the change to the mod's own updates (#172, 0.3.8) left without a test: units replaced under the same ids, a pet's link that breaks during a repair of the bar,
# markers in a fight, and a marked move behind an unmarked one (tests/MountedInteractions/Deferred.cs). Each is played as the mod is and with planted faults. Offline.
# -DllPath judges another build. The counts are exact, so a scenario that is not found is no pass.
[CmdletBinding()]
param([string]$DllPath)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Write-Host ("Scenarios of revision {0}, {1} file(s) changed since" -f (& git -C $root rev-parse HEAD), @(& git -C $root status --porcelain -- tests/MountedInteractions).Count)
$choice = @{}; if ($DllPath) { $choice.DllPath = $DllPath }
$pass = 0; $fail = 0
foreach ($group in @('Overhead.SameIds', 7), @('Overhead.BrokenLink', 6), @('Overhead.Marker', 10), @('Overhead.ObserverChangesNothing', 2)) {
    $said = @(& { $ErrorActionPreference = 'Continue'; try { & (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario $group[0] @choice *>&1 } catch { "$_" } } | ForEach-Object { "$_" })
    $said | Where-Object { $_ -cmatch '^(PASS|FAIL) |^    (error reported|noticed)|error CS|Judged DLL|^Mounted interaction' } | ForEach-Object { $_ }
    $good = @($said | Where-Object { $_ -cmatch '^PASS Overhead' }).Count; $bad = @($said | Where-Object { $_ -cmatch '^FAIL Overhead' }).Count
    $pass += $good; $fail += $bad
    if ($good + $bad -ne $group[1]) { $fail++; "FAIL $($group[0]) played $($good + $bad) cases, not $($group[1])" }
}
"PASS=$pass FAIL=$fail"
if ($fail) { exit 1 }
