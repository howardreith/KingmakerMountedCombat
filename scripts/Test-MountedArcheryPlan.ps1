[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# The native plan mounted-archery, played offline on the compiled product: its own reader, in a world where every attack bonus is worked out once, in one
# where it is worked out before the roll's body too (what Proper Flanking 2 does), and on altered records. Offline only; it launches nothing.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier/Start-CavalierGate.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCockatriceProbe.cs, CavalierChargeProbe.cs, CavalierPlanWorld.cs, CavalierOrderWorld.cs, CavalierOrderWorldSix.cs, CavalierOrderGround.cs, CavalierArcheryWorld.cs, CavalierFlameWorld.cs, CavalierPlanProbe.cs
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/RuntimeArtifactManifestEvidence.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'cavalier/New-CavalierPlanSample.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output "    PASS $Name" } else { $script:fail++; Write-Output "    FAIL $Name" } }
$run = 'cav08-plan-mounted-archery-01'
$folder = Join-Path ([IO.Path]::GetTempPath()) ('kmc-archery-' + [Guid]::NewGuid().ToString('N')); [void][IO.Directory]::CreateDirectory($folder)
# The game's list of its mods as RuntimeLoaderInventory writes it, bound by the run's artifact list.
function Set-Mods([scriptblock]$Edit, [switch]$Unbound) {
    $mods = [pscustomobject]@{ runId = $run; commit = 'a' * 40; dllSha256 = 'b' * 64; status = 'PASS'; observations = [pscustomobject]@{ modEntries = @([pscustomobject]@{ id = 'ProperFlanking2'; active = $true; enabled = $true }); loadedAssemblies = @([pscustomobject]@{ name = 'ProperFlanking20' }) } }
    if ($Edit) { $null = & $Edit $mods }
    $path = Join-Path $folder 'runtime-loader-inventory.json'; [IO.File]::WriteAllText($path, (ConvertTo-Json $mods -Depth 6))
    $sha = if ($Unbound) { 'c' * 64 } else { (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash.ToLowerInvariant() }
    [IO.File]::WriteAllText((Join-Path $folder 'runtime-artifacts.json'), (ConvertTo-Json @{ artifacts = @(@{ relativePath = 'runtime-loader-inventory.json'; sha256 = $sha }) } -Depth 4))
}
# Every failed check of one record; none when the reader accepts it.
function Read-Record([string]$Json, [scriptblock]$Edit) {
    $o = ConvertFrom-Json -InputObject $Json; $o.request | Add-Member -NotePropertyName evidenceRoot -NotePropertyValue $folder; $p = $o.game.cavalierIsolatedCold.combatFixture.plan
    if ($Edit) { $null = & $Edit $p }
    try { $null = Assert-KmcCavalierPlanEvidence $o.request $o.game.cavalierIsolatedCold; Assert-KmcPlanFinalControls $o.game $o.request; return } catch { return @($_.Exception.Message.Substring($_.Exception.Message.IndexOf(': ') + 2) -split ' \|\| ') }
}
function Refused([string]$Json, [string[]]$Why, [string]$Name, [scriptblock]$Edit) {
    $got = @(Read-Record $Json $Edit); $wrong = @($got | Where-Object { $line = $_; @($Why | Where-Object { $line -clike "*$_*" }).Count -eq 0 })
    Check ($got.Count -eq $Why.Count -and $wrong.Count -eq 0) ("refused: $Name" + $(if ($got.Count -ne $Why.Count -or $wrong.Count) { ' -- ' + $(if ($got.Count) { $got -join ' || ' } else { 'ACCEPTED' }) }))
}
# A fault common to the run: named, and no row judged.
$unjudged = @('D','C','A','B' | ForEach-Object { "case $_ *UNQUALIFIED not judged" })
function Unjudged([string]$Json, [string]$Why, [string]$Name, [scriptblock]$Edit) { Refused $Json (@($Why) + $unjudged) $Name $Edit; Check (@(Read-Record $Json $Edit | Where-Object { $_ -clike '*: row *' }).Count -eq 0) 'and no row is judged' }
# Everything from a step on happens later: by this much time and this many frames.
function Delay($Plan, [string]$From, [double]$Seconds, [int]$Frames) {
    $on = $false; $ids = @(); foreach ($row in $Plan.steps) { if ($row.id -ceq $From) { $on = $true }; if ($on) { $ids += $row.id; foreach ($at in $row,$row.done) { $at.t += $Seconds; $at.f += $Frames } } }
    foreach ($e in $Plan.events) { if ($ids -ccontains [string]$e.step -or $e.step -ceq 'finish') { $e.t += $Seconds; $e.f += $Frames } }
}
# The five rides and the wait before the shot anew, in frames of 8.49 ms that the record's clock takes for 8 ms: each ride with two still frames before
# and after it. $due is the travel in the product's own window (its class MountedRealTimeTravel), $shown what the record's clock alone would show, and the
# roll of shot-ride holds the penalty that is due.
function Drift($Plan, [int]$Idle) {
    $type = $kmc.GetType('KingmakerMountedCombat.Domain.MountedRealTimeTravel', $true); $any = [Reflection.BindingFlags]'Instance,Public,NonPublic'
    $window = [Activator]::CreateInstance($type, $true); $begin = $type.GetMethod('BeginFrame', $any); $record = $type.GetMethod('RecordMovement', $any); $clock = @{ f = 0; t = 0.0 }
    function Frames([int]$Count, [bool]$Moves, [double]$Real = 0.00849, [double]$Told = 0.008) {
        for ($n = 0; $n -lt $Count; $n++) { $clock.f++; $clock.t += $Told; [void]$begin.Invoke($window, @([int]$clock.f, [float]$Real)); if ($Moves) { [void]$record.Invoke($window, @([int]$clock.f, [float]0.04, [float]0)) } }
    }
    $names = 'ride-out','ride-back','ride-again','ride-return','ride-last'; $f0 = (Row $Plan 'ride-out').f; $t0 = (Row $Plan 'ride-out').t; $old = (Row $Plan 'ride-last').done; $of = $old.f; $ot = $old.t; $starts = @()
    foreach ($id in $names) {
        $row = Row $Plan $id; $row.f = $f0 + $clock.f; $row.t = $t0 + $clock.t; $starts += $row.t; Frames 2 $false; Frames 180 $true; Frames 2 $false
        $row.done.f = $f0 + $clock.f; $row.done.t = $t0 + $clock.t; $row.result.walks[0][0][1] = 1.44; $row.result.walks[0][0][3] = 180; $row.result.walks[0][0][4] = 179
    }
    Frames $Idle $false; Delay $Plan 'shot-ride' ($t0 + $clock.t - $ot) ($f0 + $clock.f - $of)
    $roll = At $Plan 'shot-ride' 'roll'; $start = Row $Plan 'shot-ride'; $count = $roll.f - $start.f; $each = ($roll.t - $start.t) / $count; Frames $count $false ($each + 0.00049) $each
    $script:due = [double]$type.GetProperty('NormalTravelSeconds', $any).GetValue($window, $null); $script:shown = 0.0; foreach ($at in $starts) { $script:shown += [Math]::Max(0.0, 1.44 - [Math]::Max(0.0, $roll.t - 6 - $at)) }
    if ($script:due -le 3.25) { $roll.sources = @() }
}
function At($Plan, [string]$Step, [string]$Kind) { return @($Plan.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq $Kind })[0] }
function Row($Plan, [string]$Step) { return @($Plan.steps | Where-Object { $_.id -ceq $Step })[0] }
function Entries($Json, [string]$Step) { return @((At (ConvertFrom-Json -InputObject $Json).game.cavalierIsolatedCold.combatFixture.plan $Step 'roll').sources | ForEach-Object { "$($_.v)" }) -join ',' }
try {
    Set-Mods
    # One calculation for each roll: the penalty is in the roll, and the reader accepts it.
    $once = New-KmcPlanSample $kmc $run ''; $lines = @([CavalierChassisProbe]::ArcheryLines)
    $why = @(Read-Record $once $null); $reports = @((ConvertFrom-Json -InputObject $once).reports)
    Check ($why.Count -eq 0 -and $reports.Count -eq 0) ('with one calculation for each roll the reader accepts the run' + $(if ($why.Count) { ' -- ' + ($why -join ' || ') } elseif ($reports.Count) { ' -- ' + ($reports -join ' || ') }))
    Check ((@('shot-foot','shot-ride','shot-one','shot-two' | ForEach-Object { $_ + '=' + (Entries $once $_) }) -join ' ') -ceq 'shot-foot= shot-ride=-4 shot-one= shot-two=-4') 'and the four rolls hold: none on foot, -4, none after one move, -4'
    $ride = @($lines)[0]; Check ($lines.Count -eq 3 -and @($lines | Where-Object { $_ -clike '*;contribution=-4;*' }).Count -eq 2) 'the product''s service itself judged the three mounted shots'
    # A calculation before the roll's body too: whatever the product build does with it, the reader judges the roll. 0.2.29 loses the penalty.
    $early = New-KmcPlanSample $kmc $run 'bonus-early'; $lines = @([CavalierChassisProbe]::ArcheryLines)
    Refused $early @('row C (real time, after the ride): the attack roll holds the mounted movement penalty 0 times, not once (-4).','row B (turn-based, more than one move): the attack roll holds the mounted movement penalty 0 times, not once (-4).') 'with an early calculation the product of 0.2.29 loses both penalties, and the reader names the two rows'
    Check (@($lines | Where-Object { $_ -clike '*;contribution=-4;*' }).Count -eq 2) 'while the product''s own log line still claims -4 for both'
    # The rule on altered records.
    foreach ($bad in @(@('shot-ride','C'),@('shot-two','B'))) {
        Refused $once @("row $($bad[1]) (*2 times, not once (-4).") "the penalty of $($bad[0]) entered twice" { param($p) $r = At $p $bad[0] 'roll'; $r.sources = @($r.sources) + @($r.sources) }
        Refused $once @("row $($bad[1]) (*holds -2 of*not -4.") "$($bad[0]) with -2" { param($p) (At $p $bad[0] 'roll').sources[0].v = -2 }
    }
    foreach ($bad in @(@('shot-foot','D'),@('shot-one','A'))) { Refused $once @("row $($bad[1]) (*(-4), and none is due.") "the penalty in $($bad[0])" { param($p) (At $p $bad[0] 'roll').sources = @([pscustomobject]@{ v = -4; s = 'KMC_MountedRangedMovement_Label:' }) } }
    # A faulty setup never reads as a fault of the rule.
    Refused $once @('UNQUALIFIED the mount surely moved for only*shot-ride') 'rides too short in time' { param($p) foreach ($id in 'ride-out','ride-back','ride-again','ride-return','ride-last') { (Row $p $id).result.walks[0][0][1] = 0.5 } }
    Refused $once @('UNQUALIFIED the mount surely moved for only*shot-ride') 'rides that ended long before the shot' { param($p) Delay $p 'shot-ride' 6 180 }
    Refused $once @('UNQUALIFIED ride-back does not hold the 9999 frames') 'more frames on the move than the ride had' { param($p) (Row $p 'ride-back').result.walks[0][0][3] = 9999 }
    Refused $once @('UNQUALIFIED the mount is not in combat in ride-again') 'a ride out of combat' { param($p) @((Row $p 'ride-again').before | Where-Object { $_.unit -ceq 'riderMount' })[0].combat = $false }
    Refused $once @('UNQUALIFIED ride-back is no ride') 'a ride that never happened' { param($p) (Row $p 'ride-back').result.walks[0][0][0] = 0.2 }
    Refused $once @('UNQUALIFIED the mount used 3.2 s*shot-two') 'a second move of the mount that was too short' { param($p) @((Row $p 'shot-two').before | Where-Object { $_.unit -ceq 'riderMount' })[0].actions[1] = 3.2 }
    Refused $once @('UNQUALIFIED the mount used 3.4 s*shot-one') 'more than one move before the shot of row A' { param($p) @((Row $p 'shot-one').before | Where-Object { $_.unit -ceq 'riderMount' })[0].actions[1] = 3.4 }
    Refused $once @('UNQUALIFIED shot-two is not in the turn') 'the ride and the shot in two turns' { param($p) $e = At $p 'shot-two' 'roll'; $e.turn = @(($e.turn[0] + 1), 'rider', $e.turn[2]) }
    Refused $once @('UNQUALIFIED shot-one is not the rider''s own shot') 'another weapon' { param($p) (At $p 'shot-one' 'attack').weapon = 'StandardLongsword:6fd0a849531617844b195f452661b2cd' }
    # The world's window holds every frame on the move, each ride's arrival too: the last three rides whole, and of the one before what the window reaches.
    $first = (ConvertFrom-Json -InputObject $once).game.cavalierIsolatedCold.combatFixture.plan; $rides = @('ride-again','ride-return','ride-last' | ForEach-Object { (Row $first $_).result.walks[0][0][1] })
    $whole = ($rides | Measure-Object -Sum).Sum; $edge = (Row $first 'ride-again').t - (At $first 'shot-ride' 'roll').t + 6; $travel = [double]([regex]::Match($ride, 'normalTravel=([0-9.]+)').Groups[1].Value)
    Check ($edge -gt 0 -and $travel -ge $whole - 0.001 -and $travel -le $whole + $edge + 0.001) "the product's window holds the rides whole, arrivals included ($travel s)"
    # The record's clock rounds each frame to a millisecond and the product's does not. Frames of 8.49 ms, which that clock takes for 8, and a longer and
    # longer wait before the shot; the product's own window says whether the penalty is due, and the roll holds what is due. The reader may leave the ride
    # unproven, but it never calls that roll wrong. At 150 frames of waiting the record's own six seconds would still show more than 3.35 s of travel.
    $told = @(); $trap = $false
    foreach ($idle in 0,50,100,150,200) {
        $script:due = 0.0; $script:shown = 0.0
        $why = @(Read-Record $once { param($p) Drift $p $idle })
        if ($script:due -le 3.25 -and $script:shown -ge 3.35) { $trap = $true }
        $told += $(if ($why.Count -eq 0) { 'accepted' } elseif ($why.Count -eq 1 -and $why[0] -clike '*UNQUALIFIED the mount surely moved for only*') { 'unproven' } else { $why -join ' || ' })
    }
    Check ($trap -and ($told -join ',') -ceq 'accepted,accepted,accepted,unproven,unproven') "a clock that drifts across the window's edge never reads as a fault of the rule ($($told -join ','))"
    # What is common to the run: with a fault there no row is judged, in the sound world and in the one that loses the penalty.
    foreach ($world in $once,$early) {
        Unjudged $world 'case The rider does not have the feat*UNQUALIFIED the rider has the feat' 'a rider with Mounted Archery' { param($p) $p.actors.rider.sheet.features = @($p.actors.rider.sheet.features) + 'MountedArcheryFeature:b81926bca1d24a3997cdc8471a84014b:1' }
        Unjudged $world 'case The rider does not have the feat*UNQUALIFIED the rider''s sheet lists no features' 'a sheet without features' { param($p) $p.actors.rider.sheet.features = @() }
        Unjudged $world 'events: The trace is empty or faulted' 'a general check that fails' { param($p) $p.errors = @('x') }
    }
    # The proof that the mod is there.
    foreach ($world in $once,$early) {
        foreach ($bad in @(@('not active', { param($m) $m.observations.modEntries[0].active = $false }),@('not active', { param($m) $m.observations.modEntries = @() }),@('not active', { param($m) $m.observations.loadedAssemblies = @() }),@('has another runId', { param($m) $m.runId = 'cav08-plan-mounted-archery-02' }),@('has another dllSha256', { param($m) $m.dllSha256 = 'd' * 64 }))) {
            Set-Mods $bad[1]; Unjudged $world ('case Proper Flanking 2 is active in this game: UNQUALIFIED*' + $bad[0]) "a list of mods whose proof fails ($($bad[1].ToString().Trim()))" }
        Set-Mods $null -Unbound; Unjudged $world 'UNQUALIFIED the list of mods is not the one this run wrote' 'a list of mods the run did not bind'
        [IO.File]::Delete((Join-Path $folder 'runtime-loader-inventory.json')); Unjudged $world 'UNQUALIFIED the game left no list of its mods' 'no list of mods'
    }
} finally { Remove-Item -LiteralPath $folder -Recurse -Force }
Write-Output ("  Mounted archery plan: PASS=$($script:pass) FAIL=$($script:fail), offline checks only")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
