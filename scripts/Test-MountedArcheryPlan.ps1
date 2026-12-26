[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# The native plan mounted-archery, played offline on the compiled product: its own reader, in a world where every attack bonus is worked out once, in one
# where it is worked out before the roll's body too (what Proper Flanking 2 does), and on altered records. Offline only; it launches nothing.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier/Start-CavalierGate.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCockatriceProbe.cs, CavalierChargeProbe.cs, CavalierPlanWorld.cs, CavalierOrderWorld.cs, CavalierOrderWorldSix.cs, CavalierOrderGround.cs, CavalierArcheryWorld.cs, CavalierFlameWorld.cs, CavalierBreadthWorld.cs, CavalierOwnWorld.cs, CavalierPlanProbe.cs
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
# The game's mod log of the run, as UMM writes it: the acceptance of the request, the rule's registration, and what the product wrote of its shots.
$enabled = 'Mounted Archery feat contract: groups=[CombatFeat,Feat] ranks=1.'
function Set-Log([string[]]$Lines, [string]$Run = $script:run) {
    [IO.File]::WriteAllText((Join-Path $folder 'umm-log.txt'), ((@('[Manager] Version: 0.33.0.0.') + @(@("Runtime automation request accepted: $Run / cavalier-plan") + $Lines | ForEach-Object { '[KingmakerMountedCombat] ' + $_ })) -join "`r`n"))
}
function No-Log { [IO.File]::Delete((Join-Path $folder 'umm-log.txt')) }
# Every failed check of one record; none when the reader accepts it.
function Read-Record([string]$Json, [scriptblock]$Edit) {
    $o = ConvertFrom-Json -InputObject $Json; $o.request | Add-Member -NotePropertyName evidenceRoot -NotePropertyValue $folder; $p = $o.game.cavalierIsolatedCold.combatFixture.plan
    if ($Edit) { $null = & $Edit $p }
    try { $null = Assert-KmcCavalierPlanEvidence $o.request $o.game.cavalierIsolatedCold -Game $o.game; Assert-KmcPlanFinalControls $o.game $o.request; return } catch { return @($_.Exception.Message.Substring($_.Exception.Message.IndexOf(': ') + 2) -split ' \|\| ') }
}
function Refused([string]$Json, [string[]]$Why, [string]$Name, [scriptblock]$Edit) {
    $got = @(Read-Record $Json $Edit); $wrong = @($got | Where-Object { $line = $_; @($Why | Where-Object { $line -clike "*$_*" }).Count -eq 0 })
    Check ($got.Count -eq $Why.Count -and $wrong.Count -eq 0) ("refused: $Name" + $(if ($got.Count -ne $Why.Count -or $wrong.Count) { ' -- ' + $(if ($got.Count) { $got -join ' || ' } else { 'ACCEPTED' }) }))
}
# A fault common to the run: named, and no row judged.
$unjudged = @('D','C','A','B' | ForEach-Object { "case $_ *UNQUALIFIED" })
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
    $once = New-KmcPlanSample $kmc $run 'bonus-once'; $lines = @([CavalierChassisProbe]::ArcheryLines); $soundLog = $lines; $way = @([CavalierChassisProbe]::ArcheryWay | ForEach-Object { , @($_) })
    $why = @(Read-Record $once $null); $reports = @((ConvertFrom-Json -InputObject $once).reports)
    Check ($why.Count -eq 0 -and $reports.Count -eq 0) ('with one calculation for each roll the reader accepts the run' + $(if ($why.Count) { ' -- ' + ($why -join ' || ') } elseif ($reports.Count) { ' -- ' + ($reports -join ' || ') }))
    Check ((@('shot-foot','shot-ride','shot-one','shot-two' | ForEach-Object { $_ + '=' + (Entries $once $_) }) -join ' ') -ceq 'shot-foot= shot-ride=-4 shot-one= shot-two=-4') 'and the four rolls hold: none on foot, -4, none after one move, -4'
    $ride = @($lines)[0]; Check ($lines.Count -eq 3 -and @($lines | Where-Object { $_ -clike '*;contribution=-4;*' }).Count -eq 2) 'the product''s service itself judged the three mounted shots'
    Check ([CavalierChassisProbe]::ArcheryEarly[0] -eq 0) 'no roll of that world was given an early calculation'
    # A calculation before the roll's body too, left in the roll, as Proper Flanking 2 does: the native one replaces it and holds the penalty as well, once.
    $twice = New-KmcPlanSample $kmc $run ''; $lines = @([CavalierChassisProbe]::ArcheryLines); $earlyLog = $lines
    foreach ($log in $false,$true) { if ($log) { Set-Log (@($enabled) + $earlyLog) } else { No-Log }; $why = @(Read-Record $twice $null); Check ($why.Count -eq 0) ("with an early calculation the reader accepts the run $(if ($log) { 'with' } else { 'without' }) its log" + $(if ($why.Count) { ' -- ' + ($why -join ' || ') })) }
    Check ((@('shot-foot','shot-ride','shot-one','shot-two' | ForEach-Object { $_ + '=' + (Entries $twice $_) }) -join ' ') -ceq 'shot-foot= shot-ride=-4 shot-one= shot-two=-4') 'and its four rolls hold the same: none on foot, -4, none after one move, -4'
    $given = [CavalierChassisProbe]::ArcheryEarly; Check ($given[0] -eq 4 -and $given[1] -eq 4) "each of the four rolls had stored an early calculation and kept another ($($given -join ' of which '))"
    Check ($lines.Count -eq 3) 'with one line for each mounted shot, however often its bonus is worked out'
    # 0.2.29 lost the penalty there, as cav08-plan-mounted-archery-01 shows: its log claimed -4 for both rolls and they held nothing.
    $o = ConvertFrom-Json -InputObject $twice; foreach ($shot in 'shot-ride','shot-two') { (At $o.game.cavalierIsolatedCold.combatFixture.plan $shot 'roll').sources = @() }; $early = ConvertTo-Json $o -Depth 40 -Compress
    Set-Log (@($enabled) + $earlyLog)
    Refused $early @('row C (real time, after the ride): the attack roll holds the mounted movement penalty 0 times, not once (-4).','row B (turn-based, more than one move): the attack roll holds the mounted movement penalty 0 times, not once (-4).') 'a record like that of 0.2.29 without both penalties: the reader names the two rows'
    Check (@($lines | Where-Object { $_ -clike '*;contribution=-4;*' }).Count -eq 2) 'while the product''s own log line still claims -4 for both'
    No-Log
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
    Refused $once @('UNQUALIFIED riderMount is not in combat in ride-again') 'a ride out of combat' { param($p) @((Row $p 'ride-again').before | Where-Object { $_.unit -ceq 'riderMount' })[0].combat = $false }
    Refused $once @('UNQUALIFIED ride-back is no ride') 'a ride that never happened' { param($p) (Row $p 'ride-back').result.walks[0][0][0] = 0.2 }
    Refused $once @('UNQUALIFIED the mount used 3.2 s*shot-two') 'a second move of the mount that was too short' { param($p) @((Row $p 'shot-two').before | Where-Object { $_.unit -ceq 'riderMount' })[0].actions[1] = 3.2 }
    Refused $once @('UNQUALIFIED the mount used 3.4 s*shot-one') 'more than one move before the shot of row A' { param($p) @((Row $p 'shot-one').before | Where-Object { $_.unit -ceq 'riderMount' })[0].actions[1] = 3.4 }
    foreach ($shot in 'shot-one','shot-two') { Refused $once @("UNQUALIFIED riderMount is not in combat in $shot") "a mount out of combat before $shot" { param($p) @((Row $p $shot).before | Where-Object { $_.unit -ceq 'riderMount' })[0].combat = $false } }
    Refused $once @('UNQUALIFIED shot-two is not in the turn') 'the ride and the shot in two turns' { param($p) $e = At $p 'shot-two' 'roll'; $e.turn = @(($e.turn[0] + 1), 'rider', $e.turn[2]) }
    Refused $once @('UNQUALIFIED shot-one is not the rider''s own shot') 'another weapon' { param($p) (At $p 'shot-one' 'attack').weapon = 'StandardLongsword:6fd0a849531617844b195f452661b2cd' }
    # The world's window against the walk's own list of the stretches in which it moved the mount, arrivals included: the same travel, but for the
    # clock's milliseconds, and one lost frame would be 0.05 s.
    $at = (At (ConvertFrom-Json -InputObject $once).game.cavalierIsolatedCold.combatFixture.plan 'shot-ride' 'roll').t; $exact = 0.0
    foreach ($part in $way) { $exact += [Math]::Max(0.0, [Math]::Min($part[1], $at) - [Math]::Max($part[0], $at - 6)) }
    $travel = [double]([regex]::Match($ride, 'normalTravel=([0-9.]+)').Groups[1].Value)
    Check ($way.Count -eq 130 -and $exact -gt 3.35 -and [Math]::Abs($travel - $exact) -lt 0.01) "the product's window holds the travel of the walks, no frame lost ($travel s, $([Math]::Round($exact, 4)) s)"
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
    # With the log the product's own window decides whether the ride was long enough, whatever the record's clock leaves open; never what the roll holds.
    Set-Log (@($enabled) + $soundLog); Check ($null -eq (Read-Record $once $null)) 'the sound run with its log is accepted'
    # A wait after which the product's own window is just long enough (3.31 s) and the record's clock cannot prove it: the log, with that figure, does.
    function Set-Travel([double]$Seconds) { Set-Log (@($enabled) + @($soundLog | ForEach-Object { if ($_ -clike '*mode=RT;*') { $_ -creplace 'normalTravel=[0-9.]+', ('normalTravel=' + $Seconds.ToString('R', [Globalization.CultureInfo]::InvariantCulture)) } else { $_ } })) }
    No-Log; Refused $once @('UNQUALIFIED the mount surely moved for only*shot-ride') 'a ride that the record alone does not prove' { param($p) Drift $p 145 }
    $why = @(Read-Record $once { param($p) Drift $p 145; Set-Travel $script:due }); Check ($why.Count -eq 0 -and $script:due -gt 3.25 -and $script:due -lt 3.35) "a ride that only the log proves is judged ($($script:due) s)$(if ($why.Count) { ' -- ' + ($why -join ' || ') })"
    Set-Log (@($enabled) + $soundLog); Refused $once @('case C*UNQUALIFIED the product''s log has 4 s of travel before shot-ride, and the record only*to 3.19 s') 'a log with travel from before the last six seconds' { param($p) Drift $p 200 }
    Refused $once @('case C*UNQUALIFIED the product''s log has 4 s of travel before shot-ride, and the record only') 'a log that the record contradicts' { param($p) foreach ($id in 'ride-out','ride-back','ride-again','ride-return','ride-last') { (Row $p $id).result.walks[0][0][1] = 0.5 } }
    $short = @($soundLog | ForEach-Object { if ($_ -clike '*mode=RT;*') { $_ -creplace 'normalTravel=[0-9.]+', 'normalTravel=1.3' -creplace 'outcome=Applied;contribution=-4', 'outcome=WithinFirstMove;contribution=0' } else { $_ } })
    Set-Log (@($enabled) + $short); Refused $once @('case C*UNQUALIFIED the product saw the mount travel for 1.3 s before shot-ride') 'a ride the product did not see, though the roll holds the penalty'
    foreach ($bad in @('0','NoCurrentAllocation'),@('1.3','NoCurrentAllocation'),@('0','WithinFirstMove'),@('3.4','Applied')) {
        Set-Log (@($enabled) + @($soundLog | ForEach-Object { if ($_ -clike '*outcome=WithinFirstMove*') { $_ -creplace 'normalTravel=[0-9.]+', "normalTravel=$($bad[0])" -creplace 'outcome=WithinFirstMove', "outcome=$($bad[1])" } else { $_ } }))
        Refused $once @("case A*UNQUALIFIED the product saw the mount travel for $($bad[0]) s before shot-one ($($bad[1]))") "one move that the product did not count as one ($($bad -join ' s, '))"
    }
    Set-Log (@($enabled) + @($soundLog | Where-Object { $_ -cnotlike '*mode=RT;*' })); Refused $once @('case C*UNQUALIFIED the product''s log holds 0 lines for shot-ride') 'a shot the log does not mention'
    Set-Log (@($enabled) + @($soundLog | ForEach-Object { $_ -creplace 'round=2', 'round=3' })); Refused $once @('case B*UNQUALIFIED the product''s log holds 0 lines for shot-two') 'a judgement of another round'
    # Combat that ends and begins again between two rides: the product forgets the travel and rightly adds nothing in real time. No sampled state shows it.
    foreach ($fault in 'combat-renewed') {
        $again = New-KmcPlanSample $kmc $run $fault; $lines = @([CavalierChassisProbe]::ArcheryLines); No-Log
        Check ((Entries $again 'shot-ride') -ceq '' -and (Entries $again 'shot-two') -ceq '-4') 'in combat that began anew the product adds no penalty to the shot after the ride'
        Refused $again @('case C*UNQUALIFIED combat began anew for rider between ride-out and the roll of shot-ride') 'combat that began anew, by the record alone'
        Set-Log (@($enabled) + $lines); Refused $again @('case C*UNQUALIFIED combat began anew for rider between ride-out and the roll of shot-ride') 'combat that began anew, with the log'
    }
    Refused $once @('case C*UNQUALIFIED the initiative of rider before ride-out is not in the record') 'a start of combat that is not in the record' { param($p) foreach ($e in @($p.events | Where-Object { $_.k -ceq 'init' -and $_.step -ceq 'spawn-ride' -and $_.by -ceq 'rider' })) { $e.by = 'main' } }
    # The proof that the product's rule was on. A penalty in some roll proves it; where none is, only the log can.
    No-Log; Unjudged $early 'case The rider does not have the feat*UNQUALIFIED no roll holds the penalty, and without the mod log' 'both penalties missing, and no log'
    Set-Log (@($enabled) + $earlyLog) 'cav08-plan-mounted-archery-02'; Unjudged $early 'case The rider does not have the feat*UNQUALIFIED no roll holds the penalty, and without the mod log' 'both penalties missing, and the log of another run'
    Set-Log @(); Unjudged $early 'case The rider does not have the feat*UNQUALIFIED the log does not show that the rule was on' 'a log in which the rule never registered'
    $off = '[Warning] Mounted Archery withdrawn for this session: a required feat selection no longer offers it (x).'
    foreach ($world in @($once,$soundLog),@($early,$earlyLog)) { Set-Log (@($enabled) + $world[1] + $off); Unjudged $world[0] 'case The rider does not have the feat*UNQUALIFIED the product switched the rule off' 'a rule that another mod switched off' }
    Set-Log (@($enabled) + $earlyLog)
    # The reader of a recorded run (Read-CavalierPlanRun.ps1), on a folder of this kind and with the log kept elsewhere.
    No-Log; $kept = Join-Path $folder 'kept'; [void][IO.Directory]::CreateDirectory($kept); $o = ConvertFrom-Json -InputObject $early; $o.request | Add-Member -NotePropertyName evidenceRoot -NotePropertyValue 'C:\elsewhere'
    $o.game | Add-Member -NotePropertyMembers ([ordered]@{ status = 'FAIL'; commit = 'a' * 40; dllSha256 = 'b' * 64 }); foreach ($part in @('runtime-request',$o.request),@('runtime-game-result',$o.game)) { [IO.File]::WriteAllText((Join-Path $folder ($part[0] + '.json')), (ConvertTo-Json $part[1] -Depth 40 -Compress)) }
    Set-Log (@($enabled) + $earlyLog); [IO.File]::Move((Join-Path $folder 'umm-log.txt'), (Join-Path $kept 'Log-01.txt')); $again = Join-Path $PSScriptRoot 'runtime/Read-CavalierPlanRun.ps1'
    $bare = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $again -RunFolder $folder); $bareExit = $LASTEXITCODE; $told = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $again -RunFolder $folder -SessionLog (Join-Path $kept 'Log-01.txt')); $exit = $LASTEXITCODE
    Check ($bareExit -eq 1 -and $exit -eq 1 -and @($bare | Where-Object { $_ -clike '*: row *' }).Count -eq 0 -and @($told | Where-Object { $_ -clike '  FAIL case * row *' }).Count -eq 2 -and @($told | Where-Object { $_ -clike '  FAIL *' }).Count -eq 2) ('a recorded run is read again: unproven without its log, the two rows with it' + $(if ($exit -ne 1 -or $told.Count -ne 3) { ' -- ' + ($told -join ' || ') }))
    Set-Log (@($enabled) + $earlyLog)
    # The process counters are a common check too.
    foreach ($world in $once,$early) { Unjudged $world 'native controls: native control count requests' 'one request too many in the counters' { param($p) $p.finish.controls.requests++ } }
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
