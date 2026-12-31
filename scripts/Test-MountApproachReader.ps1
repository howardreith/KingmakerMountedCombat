# The reader of the traced Mount orders (runtime/MountApproachChecks.ps1: horse-fades, horse-fades-tb) through the plans' own assert files, on made-up evidence.
# It shows which records decide the question and which do not; it proves nothing about the game. Offline.
# Afterwards the trace itself, on the built product: its hooks go on the two product methods it reads, one trace at a time, and come off again.
param([string]$Product = (Join-Path $PSScriptRoot '../bin/Release/KingmakerMountedCombat.dll'))
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
$passed = 0; $enlarge = '4f139d125bb602f48bfaec3d3e1937cb'; $growth = '3fca5d38053677044a7ffd9a872d3a0a'
function Case([string]$Name, [scriptblock]$Body) { & $Body }
# A walk of 0.5 m a row from ten metres away to the distance the order keeps. With -Stale the order keeps the distance of its click; else it comes closer when a body shrinks.
# A companion that became too small ends it unacted by the game's own question, or with -Delivered by the refusal of its delivery. In a turn the walk is charged as it goes.
$every = 5
function New-Walk([string]$Step, [string]$Fades = '', [double]$Ends = 0, [switch]$Taken, [switch]$Medium, [switch]$Stale, [switch]$Turn, [switch]$Delivered, [switch]$Thin, [double]$From = 10, [double]$Huge = 1.2424) {
    $rows = New-Object 'System.Collections.Generic.List[object]'; $f = 1000; $s = 500.0; $x = $From; $big = 0.7576; $small = 0.5; $horse = 0.82; $paid = 0.0; $took = $false; $skipped = 0; $pace = $(if ($Thin) { 0.1219 } else { 0.5 })
    $row = {
        param([string]$At, $Radius, [bool]$Moving, [bool]$Started, [bool]$Acted, [bool]$Finished, [bool]$Mounted, $Process)
        $walked = $From - $x; $gone = $Fades -and $(if ($Taken) { $took } else { $walked -ge $Ends }); $now = $(if ($Turn) { 500.0 } else { $s }); $long = $(if ($Turn) { $walked / 3 } else { 0.0 })
        $rider = $(if ($Medium -or ($gone -and $Fades -ceq 'rider')) { $small } else { $big }); $pet = $(if ($gone -and $Fades -ceq 'mount') { $horse } else { $huge })
        $due = 500.0 + $Ends / 3; $lasts = { param($Is) if ($Is) { @(($due - $now), $due) } else { @(200.0, 700.0) } }
        $r = [ordered]@{ at = $At; f = $f; s = $now; paused = $false; apart = $x; legal = $rider + $pet + 1.5; adjacent = $x -le $rider + $pet + 1.5; sight = $true; moving = $Moving; mounted = $Mounted; combat = @([bool]$Turn, [bool]$Turn); can = $true
            rider = @{ size = $(if ($rider -eq $big) { 'Large' } else { 'Medium' }); body = $rider; drawn = 1.0; where = @($x, 0.0, 0.0); model = @($x, 0.0, 0.0); actions = @(0.0, ($long + $paid), 0.0); facts = @() }
            mount = @{ size = $(if ($pet -eq $huge) { 'Huge' } else { 'Large' }); body = $pet; drawn = 1.5; where = @(0.0, 0.0, 0.0); model = @(0.0, 0.0, 0.0); actions = @(0.0, 0.0, 0.0); facts = @() } }
        if (-not $Stale) { $k.radius = [Math]::Min($k.radius, $rider + $pet + 1.45) }; $Radius = $k.radius
        if ($r.rider.size -ceq $r.mount.size) { $r.can = $false; $r.why = 'This Horse is Large now. The mount must be at least one size category larger than its rider. It can carry this Large rider once it is Huge or larger.' } elseif ($Mounted) { $r.can = $false; $r.why = 'Already mounted.' }
        if ($rider -eq $big) { $r.rider.facts = @(,(@($enlarge) + @(& $lasts ($Fades -ceq 'rider' -and -not $Taken)))) }
        if ($pet -eq $huge) { $r.mount.facts = @(,(@($growth) + @(& $lasts ($Fades -ceq 'mount')))) }
        if ($Turn) { $r.turn = @('owner', 'Acting', $false); $r.moved = $long }
        $r.slot = $(if ($At -cin 'click','init' -or $Finished) { $null } else { 7 })
        if ($At -cne 'click') { $r.order = 7; $r.radius = $Radius; $r.started = $Started; $r.acted = $Acted; $r.finished = $Finished; $r.process = $Process }
        if ($At -cin 'deliver','admit','delivered') { $r.caster = 'owner'; $r.target = 'pet' }; if ($At -cin 'deliver','delivered') { $r.own = $true }; if ($At -ceq 'admit') { $r.control = 'c-7' }
        $rows.Add($r)
    }
    $kept = $null; $k = @{ radius = $(if ($Medium) { $small } else { $big }) + $huge + 1.45 }
    & $row 'click' $kept $false $false $false $false $false $null; & $row 'init' $kept $false $false $false $false $false $null
    # With -Thin the recorder's own cadence: the walk of a native frame (0.1219 m, docs/CHUNK6A-COMBAT-MOUNT.md), and of frames that change nothing only every fifth.
    $key = { param($r) @($r.legal, $r.adjacent, $r.moving, $r.can, $r.rider.size, $r.mount.size, $r.rider.facts.Count, $r.mount.facts.Count) -join '|' }
    while ($x -gt $k.radius) {
        $f++; $s += $pace / 3; $x = [Math]::Max($k.radius, $x - $pace); $before = $rows[$rows.Count - 1]; & $row 'frame' $kept $true $false $false $false $false $null
        if ($Thin -and (& $key $before) -ceq (& $key $rows[$rows.Count - 1]) -and ++$skipped -lt $script:every) { $rows.RemoveAt($rows.Count - 1) } else { $skipped = 0 }
        if ($Taken -and -not $took -and $From - $x -ge $Ends) { & $row 'held' $kept $true $false $false $false $false $null; $took = $true; & $row 'removed' $kept $true $false $false $false $false $null; $skipped = 0 }
    }
    $f++; & $row 'start' $kept $false $true $false $false $false $null; $last = $rows[$rows.Count - 1]; $size = $last.rider.size -ceq $last.mount.size; $cut = $size -and -not $Delivered; $up = $last.adjacent -and -not $size
    $reason = $(if ($size) { 'This Horse is Large now. The mount must be at least one size category larger than its rider. It can carry this Large rider once it is Huge or larger.' } elseif (-not $up) { 'Move next to your companion before mounting.' }); $live = @(8, $false); $over = @(8, $true)
    if ($cut) { & $row 'end' $kept $false $true $false $true $false $null; $over = $null }
    else {
        $f += 20; if (-not $Turn) { $s += 0.6 }; & $row 'act' $kept $false $true $true $false $false $live; if ($Turn) { $paid = 3.0 }
        $f++; & $row 'deliver' $kept $false $true $true $false $false $live; & $row 'admit' $kept $false $true $true $false $false $live; & $row 'delivered' $kept $false $true $true $false $up $live; $rows[$rows.Count - 1].accepted = $up
        if (-not $up) { $rows[$rows.Count - 1].refusal = @{ kind = 'MountCompanion'; caster = 'owner'; target = 'pet'; reason = $reason } }
        $f++; & $row 'end' $kept $false $true $true $true $up $live
    }
    $rows[$rows.Count - 1].by = @($(if ($cut) { 'UnitCommand.Interrupt','UnitUseAbility.OnTick','UnitCommand.Tick' } else { 'UnitCommand.OnEnded','UnitCommand.Tick' })); $f += 10; & $row 'settled' $kept $false $true (-not $cut) $true $up $over
    $result = @{ trace = $rows.ToArray(); orders = 1; dropped = 0; orderActed = -not $cut; mounted = $up
        order = @{ id = 7; result = $(if ($cut) { 'Interrupt' } else { 'Success' }); started = $true; acted = -not $cut; finished = $true; over = $true; admitted = @{ order = 7; control = 'c-7'; caster = 'owner'; target = 'pet'; generation = 2; type = 'Move'; ability = 'f053faad986631688defa003cd7bda0e' } }
        counted = @{ shells = 1; bindings = [int](-not $cut); requests = 1; accepted = [int]$up; rejected = [int](-not $up -and -not $cut); refused = 0 }; refusal = $(if ($up -or $cut) { $null } else { @{ kind = 'MountCompanion'; caster = 'owner'; target = 'pet'; reason = $reason; own = $true } }) }
    if ($up) { $result.pair = @{ id = '11111111-2222-3333-4444-555555555555'; generation = 3; rider = 'owner'; mount = 'pet' } }
    if ($Taken) { $result.removed = @{ f = [int]@($rows | Where-Object { $_.at -ceq 'removed' })[0].f; injected = $true } }
    return @{ id = $Step; do = 'mount'; result = $result }
}
# In a turn an order keeps the distance of its click, so there -Stale is the other way about: a 'lost' that came closer.
# A Huge Mammoth's body is 1.607, as native run 52575800955 measured it (a Huge Horse's is 1.24): its order keeps 3.81 m.
function New-Run([string]$Plan, [switch]$Stale, [switch]$Delivered, [switch]$Thin, [double]$Body = 1.607) {
    $steps = if ($Plan -ceq 'mammoth-fades') { (New-Walk 'held' -Stale:$Stale -Huge $Body), (New-Walk 'faded' 'rider' 2 -Stale:$Stale -Huge $Body), @{ id = 'end'; do = 'observe'; result = @{ seat = @(@{ mounted = $true; riderSize = 'Medium'; pair = @{ id = '11111111-2222-3333-4444-555555555555' } }) } } }
        elseif ($Plan -ceq 'horse-fades') { (New-Walk 'plain' -Medium), (New-Walk 'held' -Stale:$Stale), (New-Walk 'gone' 'mount' 2 -Stale:$Stale -Delivered:$Delivered), (New-Walk 'fresh' -Stale:$Stale), (New-Walk 'faded' 'rider' 2 -Stale:$Stale), @{ id = 'end'; do = 'observe'; result = @{ seat = @(@{ mounted = $true; riderSize = 'Medium'; pair = @{ id = '11111111-2222-3333-4444-555555555555' } }) } } }
        else { (New-Walk 'plain' -Medium -Turn -From 6.5), (New-Walk 'frozen' -Turn -From 6.5 -Stale:$Stale), (New-Walk 'lost' 'rider' 0.5 -Taken -Turn -From 7.5 -Stale:(-not $Stale) -Thin:$Thin) }
    if ($Plan -ceq 'horse-fades-tb') { foreach ($r in $steps[1].result.trace) { foreach ($x in @($r.rider.facts)) { $x[1] = 1.0; $x[2] = 501.0 } } }
    $events = @(@('gone','riderMount',$growth), @('faded','rider',$enlarge) | ForEach-Object { @{ n = 1; step = $_[0]; k = 'buff-'; unit = $_[1]; buff = 'X:' + $_[2]; t = 500.6667; f = 1004 } })
    $run = @{ steps = @($steps); events = $events; units = @{ rider = @{ id = 'owner' }; riderMount = @{ id = 'pet' } }; finish = @{ mounted = 0 } }
    return ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $run -Depth 20 -Compress)
}
function Read-Mount([string]$Plan, [scriptblock]$Change = { }, [switch]$Stale, [switch]$Delivered, [switch]$Thin, [double]$Body = 1.607) {
    $run = New-Run $Plan -Stale:$Stale -Delivered:$Delivered -Thin:$Thin -Body $Body; $of = { param($Step) @($run.steps | Where-Object { $_.id -ceq $Step })[0].result }; $row = { param($Step, $At) @((& $of $Step).trace | Where-Object { $_.at -ceq $At })[0] }
    & $Change; & (Join-Path $PSScriptRoot "runtime/cavalier-plans/$Plan.assert.ps1") $run
}
function Good([string]$What, [scriptblock]$Body) { try { $null = & $Body } catch { throw "FAIL ${What}: $($_.Exception.Message)" }; $script:passed++; Write-Output "PASS $What" }
function Refused([string]$What, [string]$Reason, [scriptblock]$Body) {
    $said = $null; try { $null = & $Body } catch { $said = $_.Exception.Message }
    if ($null -eq $said -or $said -cnotlike "*$Reason*") { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS refused: $What"
}
$rt = 'horse-fades'; $tb = 'horse-fades-tb'
Good 'real time: every order that may, puts its rider up' { Read-Mount $rt }
# The first metre of run 52548734331: the rider faced away and turned about in a loop of 0.37 m.
Good 'real time: a rider who turns about first' { Read-Mount $rt { $t = (& $of 'faded').trace; $t[2].rider.where = @(10.08, 0.0, 0.09); $t[3].rider.where = @(9.77, 0.0, 0.37); $t[4].rider.where = @(9.3, 0.0, 0.3) } }
Good 'real time: the companion that became too small is refused at the delivery' { Read-Mount $rt -Delivered }
Good 'in a turn: two orders put their rider up, the third shows the limit' { Read-Mount $tb }
# The defect in question, as the engine's code predicts it: only the order whose rider shrinks on the way fails.
Refused 'real time: the order keeps the distance of its click' 'faded was delivered 3.45 m away, where 3.2424 m are legal: the order had kept 3.45 m. Refusal: Move next' { Read-Mount $rt -Stale }
Refused 'in a turn: an order that came closer' 'lost did not keep the distance of its click' { Read-Mount $tb -Stale }
Good 'to the Mammoth: both orders put their rider up' { Read-Mount 'mammoth-fades' }
Refused 'to the Mammoth: the order keeps the distance of its click' 'faded was delivered 3.8146*m away, where 3.607 m are legal' { Read-Mount 'mammoth-fades' -Stale }
Refused 'to the Mammoth: an order that keeps no more than to a Horse' 'Not exercised: the order of held kept 3.45' { Read-Mount 'mammoth-fades' -Body 1.2424 }
Refused 'to the Mammoth: a Mammoth that shrank' 'The Mammoth did not stay Huge' { Read-Mount 'mammoth-fades' { (& $of 'faded').trace[-1].mount.size = 'Large' } }
# The same with the recorder's own thinning: of the walk under the effect only its first frame (0.12 m) and the row just before the removal (0.61 m) are left.
Good 'in a turn, thinned: the moment before the removal is there' { $rows = @((New-Run $tb -Thin).steps | Where-Object { $_.id -ceq 'lost' })[0].result.trace; $under = @($rows | Where-Object { $_.moving -and $_.rider.facts.Count }); if (($under.at -join ',') -cne 'frame,held') { throw "rows: $($under.at -join ',')" }; Read-Mount $tb -Thin }
Refused 'in a turn, thinned: an order that came closer' 'lost did not keep the distance of its click' { Read-Mount $tb -Stale -Thin }
Refused 'in a turn, thinned: without the moment before the removal' 'no walking under the effect (0.12 m' { Read-Mount $tb { (& $of 'lost').trace = @((& $of 'lost').trace | Where-Object { $_.at -cne 'held' }) } -Thin }
$cases = @(
    @('clicked next to the companion', 'already next to the companion', { (& $row 'faded' 'click').apart = 3.3 }),
    @('clicked without the effect', 'was clicked without the effect', { (& $row 'faded' 'click').rider.facts = @() }),
    @('the effect outlives the order', 'outlived the order', { foreach ($r in (& $of 'faded').trace) { $r.rider.facts = (& $row 'faded' 'click').rider.facts } }),
    @('the effect ends before the first step', 'no walking under the effect', { $t = (& $of 'faded').trace; foreach ($i in 1..5) { $t[$i].rider.facts = @() } }),
    @('the first walking row has lost the effect already', 'no walking under the effect (0 m', { $t = (& $of 'faded').trace; foreach ($i in 2..5) { $t[$i].rider.facts = @() } }),
    @('a gap around the end of the effect', 'frames lie around the end', { $t = (& $of 'faded').trace; for ($i = 5; $i -lt $t.Count; $i++) { $t[$i].f += 40 } }),
    @('the game ended the effect in another frame', 'the game ended the effect in frame 1001', { @($run.events | Where-Object { $_.step -ceq 'faded' })[0].f = 1001 }),
    @('the order was over before the effect', 'had begun or was over', { foreach ($r in @((& $of 'faded').trace | Where-Object { $_.at -ceq 'frame' })) { $r.finished = $true } }),
    @('another command in the Move slot', 'lost the rider''s Move slot to 9', { (& $of 'faded').trace[4].slot = 9 }),
    @('an empty Move slot on the way', 'lost the rider''s Move slot', { (& $of 'faded').trace[4].slot = $null }),
    @('the delivery of another order for the same pair', 'the delivery of another order', { (& $row 'faded' 'deliver').own = $false }),
    @('carried out for another control', 'for the control c-8, not c-7', { (& $row 'faded' 'admit').control = 'c-8' }),
    @('nobody admitted', 'who was admitted', { (& $of 'faded').order.admitted = $null }),
    @('admitted for another companion', 'who was admitted', { (& $of 'faded').order.admitted.target = 'other' }),
    @('an ability process that still runs', 'before its own process had ended', { (& $row 'faded' 'settled').process[1] = $false }),
    @('a process that delivered nothing', 'before its own process had ended or delivered', { (& $of 'faded').trace = @((& $of 'faded').trace | Where-Object { $_.at -cnotin 'deliver','admit','delivered' }) }),
    @('a delivery without a process', 'without a process of its own', { (& $row 'faded' 'settled').process = $null }),
    @('rows after the end', 'did not settle', { $t = (& $of 'faded').trace; $x = ConvertFrom-Json (ConvertTo-Json $t[-1] -Depth 9); $x.at = 'frame'; $x.f++; (& $of 'faded').trace = @($t) + @($x) }),
    @('the effect ends when the order has begun', 'when the order had begun', { foreach ($r in @((& $of 'faded').trace | Where-Object { $_.at -cin 'init','frame' })) { $r.rider.facts = (& $row 'faded' 'click').rider.facts } }),
    @('the plan takes the effect away', 'the effect was taken away', { (& $of 'faded') | Add-Member removed ([pscustomobject]@{ f = 1 }) }),
    @('no end of the effect by the game', 'did not run out by itself', { $run.events = @($run.events | Where-Object { $_.step -cne 'faded' }) }),
    @('an end before its time', 'did not run out by itself', { @($run.events | Where-Object { $_.step -ceq 'faded' })[0].t = 500.2 }),
    @('a second order', 'is not one order', { (& $of 'faded').orders = 2 }),
    @('rows of another order', 'mixes two orders', { (& $row 'faded' 'start').order = 8 }),
    @('delivered for another pair', 'for somebody else', { (& $row 'faded' 'deliver').target = 'other' }),
    @('the companion walks', 'let the companion move', { (& $row 'faded' 'start').mount.where = @(1.0, 0.0, 0.0) }),
    @('a wander before the first half metre', 'the way was not clear', { $t = (& $of 'faded').trace; $t[2].rider.where = @(10.2, 0.0, 0.3); $t[3].rider.where = @(9.8, 0.0, -0.3); $t[4].rider.where = @(9.7, 0.0, 0.3) }),
    @('a detour', 'the way was not clear', { (& $of 'faded').trace[5].rider.where = @(8.0, 0.0, 3.0) }),
    # Sideways round something in the first half metre, then straight to the companion: 1.05 m more than the way, and next to none of it on either part alone.
    @('one early way round', 'the way was not clear', { $t = @((& $of 'faded').trace | Where-Object { $_.at -cin 'click','init','frame','start','act','deliver' }); $n = 0
        foreach ($at in @(10.0, 0.47), @(10.0, 0.94), @(9.81, 1.12), @(9.4, 1.16), @(8.92, 1.11)) { $n++; $t[$n].rider.where = @($at[0], 0.0, $at[1]) }
        for ($i = $n + 1; $i -lt $t.Count; $i++) { $far = [Math]::Min(1.0, ($i - $n) / ($t.Count - 4.0 - $n)); $t[$i].rider.where = @((8.92 - 5.62 * $far), 0.0, (1.11 * (1 - $far))) }
        foreach ($r in $t) { $dx = $r.rider.where[0] - $r.mount.where[0]; $dz = $r.rider.where[2] - $r.mount.where[2]; $r.apart = [Math]::Sqrt($dx * $dx + $dz * $dz) } }),
    @('a bend after the first half metre', 'the lane was not clear', { $t = (& $of 'faded').trace; $t[8].rider.where = @($t[8].rider.where[0], 0.0, 0.46) }),
    @('something in between', 'lost the line of sight', { (& $of 'faded').trace[5].sight = $false }),
    @('a cut trace', 'lost 3 rows', { (& $of 'faded').dropped = 3 }),
    @('a pause on the way', 'was paused', { (& $of 'faded').trace[5].paused = $true }),
    @('the Horse shrinks as well', 'did not stay Huge', { (& $row 'faded' 'settled').mount.size = 'Large' }),
    @('mounted, but refused as well', 'a refusal that is not its own', { (& $of 'faded').refusal = [pscustomobject]@{ reason = 'x'; own = $false } }),
    @('accepted twice', 'was counted as', { (& $of 'faded').counted.accepted = 2 }),
    @('another companion', 'does not identify the declared rider and pet', { (& $of 'faded').pair.mount = 'other' }),
    @('a charge out of combat', 'charged 0 s for walking and 3 s for the order out of combat', { foreach ($at in 'deliver','admit','delivered','end','settled') { (& $row 'faded' $at).rider.actions = @(0.0, 3.0, 0.0) } }),
    @('an order that costs a second action', 'charged the rider''s action 0', { (& $row 'faded' 'settled').rider.actions = @(3.0, 0.0, 0.0) }),
    @('a walk in combat', 'was in combat', { (& $row 'faded' 'start').combat = @($true, $false) }),
    @('a pair that ends at once', 'did not last', { (& $of 'end').seat[0].mounted = $false }),
    @('an enlarged rider who was not', 'has a Medium rider', { (& $row 'held' 'click').rider.size = 'Medium' }),
    @('a Large rider on a Large Horse', 'mounted a companion that is not larger', { (& $of 'gone').mounted = $true }),
    @('an order somebody stopped', 'that is no refusal for the size', { (& $row 'gone' 'end').by = @('UnitCommand.Interrupt','UnitCommands.InterruptAll','SelectionManager.Stop') }),
    @('an order that ended before the size changed', 'had begun or was over', { foreach ($r in @((& $of 'gone').trace | Where-Object { $_.at -ceq 'frame' })) { $r.finished = $true } }),
    @('an order that simply succeeded', 'that is no refusal for the size', { (& $of 'gone').order.result = 'Success' }),
    @('a control that still allows it', 'is not refused for the size', { (& $row 'gone' 'start').can = $true }),
    @('a control that refuses for another reason', 'is not refused for the size', { (& $row 'gone' 'start').why = 'You are not adjacent.' }),
    @('a control that refuses a polymorph', 'is not refused for the size', { (& $row 'gone' 'start').why = 'Polymorphed or otherwise unsupported size states cannot mount.' }),
    @('an order another command''s tick ended', 'that is no refusal for the size', { (& $row 'gone' 'end').by = @('UnitCommand.Interrupt','UnitMoveTo.OnTick','UnitCommand.Tick') }),
    @('a control that never allowed it', 'was not allowed before the size changed', { (& $row 'gone' 'init').can = $false }),
    @('a rejection nobody delivered', 'a rejection nobody delivered', { (& $of 'gone').counted.rejected = 1 }))
foreach ($c in $cases) { Refused "real time: $($c[0])" $c[1] { Read-Mount $rt $c[2] } }
$cases = @(
    @('for the distance instead of the size', 'for another reason', { (& $of 'gone').refusal.reason = (& $row 'gone' 'delivered').refusal.reason = 'Move next to your companion before mounting.' }),
    @('without a refusal', 'without a refusal of its own', { (& $of 'gone').refusal = $null }),
    @('with the refusal of another order', 'without a refusal of its own', { (& $of 'gone').refusal.own = $false }),
    @('with a refusal for another companion', 'without a refusal of its own', { (& $row 'gone' 'delivered').refusal.target = 'other' }),
    @('twice', 'was refused once and counted 2 times', { (& $of 'gone').counted.rejected = 2 }))
foreach ($c in $cases) { Refused "real time, too small and turned down $($c[0])" $c[1] { Read-Mount $rt $c[2] -Delivered } }
# A failed order keeps who it was for: the record of the predicted defect still names its order, control and generation.
Good 'the failed order keeps its own identity' { $w = (New-Run $rt -Stale).steps[4].result; if ($w.mounted -or $w.order.admitted.control -cne 'c-7' -or $w.order.admitted.generation -ne 2 -or $w.refusal.own -ne $true) { throw 'lost' } }
Refused 'the failed order with a foreign refusal says so first' 'without a refusal of its own' { Read-Mount $rt { (& $of 'faded').refusal.own = $false } -Stale }
$cases = @(
    @('game time passes', 'passed inside the turn', { (& $row 'frozen' 'deliver').s = 500.4; foreach ($at in 'admit','delivered','end','settled') { (& $row 'frozen' $at).s = 500.4 } }),
    @('the effect has long to go', 'not in its last second', { (& $row 'frozen' 'click').rider.facts[0][1] = 9.0 }),
    @('another turn', 'left the rider''s own turn', { (& $row 'lost' 'settled').turn = @('pet', 'Acting', $false) }),
    @('the surprise round', 'was given in the surprise round', { foreach ($r in (& $of 'plain').trace) { $r.turn = @('owner', 'Acting', $true) } }),
    @('a turn that does not say its round', 'left the rider''s own turn', { (& $row 'plain' 'click').turn = @('owner', 'Preparing') }),
    @('the limit: delivered within reach', 'Not exercised: lost was delivered', { (& $row 'lost' 'deliver').adjacent = $true }),
    @('the limit: refused for another reason', 'was not refused for the distance', { (& $of 'lost').refusal.reason = (& $row 'lost' 'delivered').refusal.reason = 'Another reason.' }),
    @('the limit: refused twice', 'lost was counted as', { (& $of 'lost').counted.rejected = 2 }),
    @('a spent action before', 'began with a spent action', { (& $row 'lost' 'click').rider.actions = @(6.0, 0.0, 0.0) }),
    @('a free walk in every order', 'and was charged 0 s for it', { foreach ($n in 'plain','frozen','lost') { foreach ($r in (& $of $n).trace) { $r.rider.actions[1] = $(if ($r.rider.actions[1] -ge 3) { 3.0 } else { 0.0 }) } } }),
    @('a free Mount in every order', 'charged 0 s for the order', { foreach ($n in 'plain','frozen','lost') { foreach ($r in (& $of $n).trace) { if ($r.rider.actions[1] -ge 3) { $r.rider.actions[1] -= 3.0 } } } }),
    @('two move actions in every order', 'charged 6 s for the order', { foreach ($n in 'plain','frozen','lost') { foreach ($r in (& $of $n).trace) { if ($r.rider.actions[1] -ge 3) { $r.rider.actions[1] += 3.0 } } } }),
    @('a standard action in every order', 'charged the rider''s action 0', { foreach ($n in 'plain','frozen','lost') { foreach ($r in (& $of $n).trace) { if ($r.rider.actions[1] -ge 3) { $r.rider.actions[1] -= 3.0; $r.rider.actions[0] = 6.0 } } } }),
    @('a move action given back', 'after its charge', { (& $row 'lost' 'settled').rider.actions[1] -= 3.0 }),
    @('a charge on the companion', 'charged the companion''s action 1', { (& $row 'lost' 'settled').mount.actions = @(0.0, 3.0, 0.0) }),
    @('a delivery nobody charged', 'delivered and charged differently', { (& $of 'lost').trace = @((& $of 'lost').trace | Where-Object { $_.at -cne 'act' }) }),
    @('taken at another moment', 'the moment before the plan took the effect', { (& $of 'lost').removed.f = 1000 }),
    @('no row from just before the plan took it', 'the moment before the plan took the effect', { (& $of 'lost').trace = @((& $of 'lost').trace | Where-Object { $_.at -cne 'held' }) }),
    @('taken from a rider who stood', 'no walking under the effect', { (& $row 'lost' 'held').moving = $false }),
    @('nothing taken away', 'took nothing away', { (& $row 'lost' 'removed').at = 'frame' }))
foreach ($c in $cases) { Refused "in a turn: $($c[0])" $c[1] { Read-Mount $tb $c[2] } }
# As recorded in OLD LAPTOP run 52563603264: the model stood where the rider had been, and the companion, mounted before its own turn, still owed something from the surprise round.
Refused 'in a turn: a model left where the rider was' "the rider's model stood elsewhere" { Read-Mount $tb { (& $row 'plain' 'click').rider.model = @(2.2, 0.0, 0.0) } }
$owed = { foreach ($r in (& $of 'plain').trace) { $r.mount.actions = $(if ($r.mounted) { @(0.0, 0.0, 0.0) } else { @(2.4, 0.0, 2.4) }) } }
$turn = { param($Step, $Round) $run.events += ConvertFrom-Json (ConvertTo-Json @{ n = 9; step = $Step; k = 'turn'; unit = 'riderMount'; phase = 'start'; t = 500.0; f = 1003; turn = @($Round, 'rider', 500.0) }) }
Good 'in a turn: the companion begins its own turn with the rider''s' { Read-Mount $tb { & $owed; & $turn 'plain' 1 } }
Refused 'in a turn: what the companion owed goes without a turn' "charged the companion's action 0" { Read-Mount $tb { & $owed } }
Refused 'in a turn: a second turn of the companion in the round' 'a second turn in round 1' { Read-Mount $tb { & $owed; & $turn 'turn-plain' 1; & $turn 'plain' 1 } }
Refused 'in a turn: two turns by one mounting' 'began 2 turns' { Read-Mount $tb { & $owed; & $turn 'plain' 1; & $turn 'plain' 1 } }
Refused 'in a turn: the companion pays for the mounting' "charged the companion's action 1" { Read-Mount $tb { & $turn 'plain' 1; foreach ($r in (& $of 'plain').trace) { if ($r.mounted) { $r.mount.actions = @(0.0, 3.0, 0.0) } } } }
# ---- the step's vocabulary, by the launcher's own validator
function Read-Plan([string]$Step, [scriptblock]$Change) {
    $plan = ConvertFrom-Json -InputObject (Read-KmcPlanText (Join-Path $PSScriptRoot 'runtime/cavalier-plans/horse-fades.json'))
    $it = @($plan.steps | Where-Object { $_.id -ceq $Step })[0]; & $Change; Assert-KmcCavalierPlanDocument $plan
}
Good 'the reviewed real-time plan' { Read-Plan 'faded' { } }
Good 'the untraced refusal at the click, of the plans with a companion that is too small' { Read-Plan 'gone' { foreach ($n in 'traced','fades','of','left') { $it.PSObject.Properties.Remove($n) } } }
foreach ($c in @(
    @('a fading effect without a trace', 'faded', 'is not traced', { $it.PSObject.Properties.Remove('traced') }),
    @('a click refused for the size that also loses it', 'gone', 'and for nothing else', { $it | Add-Member loses $it.fades; foreach ($n in 'traced','fades','of','left') { $it.PSObject.Properties.Remove($n) } }),
    @('a click refused while the rider rides', 'gone', 'and for nothing else', { foreach ($n in 'traced','fades','of','left') { $it.PSObject.Properties.Remove($n) }; $plan.steps = @($plan.steps | Where-Object { $_.id -cne 'off-held' }) }),
    @('a click refused with a time left', 'gone', 'is not traced', { foreach ($n in 'traced','fades','of') { $it.PSObject.Properties.Remove($n) } }),
    @('traced: false', 'faded', 'traces no one order', { $it.traced = $false }),
    @('traced as a word', 'faded', 'is not true or false', { $it.traced = 'yes' }),
    @('an effect that fades and is taken away', 'faded', 'traces no one order', { $it | Add-Member loses $it.fades }),
    @('an effect of nobody', 'faded', 'traces no one order', { $it.PSObject.Properties.Remove('of') }),
    @('an effect of another unit', 'faded', 'traces no one order', { $it.of = 'main' }),
    @('a holder without an effect', 'plain', 'traces no one order', { $it | Add-Member of 'rider' }),
    @('a click with too much time left', 'faded', 'traces no one order', { $it.left = 9 }),
    @('a click after the end', 'faded', 'traces no one order', { $it.left = 0 }),
    @('a refusal as a word', 'gone', 'is not true or false', { $it.refuse = 'yes' }),
    @('a second order while riding', 'off-plain', 'traces no one order', { $it.do = 'mount'; $it | Add-Member traced $true }))) { Refused "the step: $($c[0])" $c[2] { Read-Plan $c[1] $c[3] } }
# ---- the trace's own hooks
function Check([bool]$Is, [string]$What) { if (-not $Is) { throw "FAIL $What" }; $script:passed++; Write-Output "PASS $What" }
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$layout = (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path ([IO.Path]::GetFullPath((Join-Path $root '../..'))) 'environment-intake.json')))).requestedLayout
$managed = Join-Path (Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data') 'Managed'; $resolving = @{}
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($sender, $wanted)
    $short = ($wanted.Name -split ',')[0]; if ($short.EndsWith('.resources') -or $resolving.ContainsKey($short)) { return $null }
    $loaded = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $short }) | Select-Object -First 1; if ($loaded) { return $loaded }
    $resolving[$short] = $true
    try { foreach ($dir in $managed, (Join-Path $managed 'UnityModManager')) { $path = Join-Path $dir "$short.dll"; if (Test-Path -LiteralPath $path) { return [Reflection.Assembly]::LoadFile($path) } }; return $null } finally { $resolving.Remove($short) } })
[void][Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll')); $kmc = [Reflection.Assembly]::LoadFile([IO.Path]::GetFullPath($Product))
$any = [Reflection.BindingFlags]'Public,NonPublic,Static,Instance'; $type = $kmc.GetType('KingmakerMountedCombat.Diagnostics.MountApproachTrace', $true)
$own = $kmc.GetTypes() | Where-Object { $_.Name -cin 'NativeMountedControlService','MountedPlayerActionController' }
$targets = @(@($own | ForEach-Object { $_.GetMethods($any) }) | Where-Object { $_.Name -cin 'PrepareNativeMountApproach','ResolveDeliveringShell','RejectDispatch' -or ($_.Name -ceq 'TryExecuteNativeMount' -and $_.GetParameters().Count -eq 3) })
Check ($targets.Count -eq 4) 'the four product methods the trace reads exist once each'
$harmony = [Harmony12.HarmonyInstance]::Create('KmcTestMountApproach')
function Get-Hooks { $n = 0; $patched = @($harmony.GetPatchedMethods()); foreach ($m in $targets) { if ($patched -notcontains $m) { continue }; $info = $harmony.GetPatchInfo($m); if ($null -ne $info) { $n += @(@($info.Prefixes) + @($info.Postfixes) | Where-Object { $null -ne $_ -and $_.owner -ceq 'KingmakerMountedCombat.Diagnostics.MountApproach' }).Count } }; return $n }
$new = { $type.GetConstructors($any)[0].Invoke(@($null, $null, $null, [string[]]@('a','b','a'), $null)) }
Check ((Get-Hooks) -eq 0) 'nothing is hooked before a trace'
Check ([int]$type.GetField('Every', $any).GetRawConstantValue() -eq $every) 'the made-up walks are thinned as the recorder thins them'
$trace = & $new; Check ((Get-Hooks) -eq 5) 'a trace hooks the start of the order, whose delivery it is, both sides of the mounting, and a refusal'
$second = $null; try { $null = & $new } catch { $second = $_.Exception.ToString() }; Check ($second -clike '*Another mount order is being traced*' -and (Get-Hooks) -eq 5) 'a second trace is refused and leaves the first'
$trace.Dispose(); Check ((Get-Hooks) -eq 0) 'its end takes every hook back'; $trace.Dispose()
$trace = & $new; $trace.Dispose(); Check ((Get-Hooks) -eq 0) 'the next one works like the first'
# ---- how long it watches: the order's own process decides, not a number of frames
Add-Type -TypeDefinition @'
using System; using System.Collections; using System.Collections.Generic; using System.Reflection;
public sealed class KmcMountWatch
{
    public int Frame; public int Limit = 200; public int Delivered = -1; public string Closed; public string Error; public List<string> Rows = new List<string>();
    public bool Acquired; public int Lives; public int LostAt = -1;
    private IEnumerator Wait(Func<bool> done, double limit, string what) { var from = Frame; while (!done()) { if (Frame - from > Limit) throw new InvalidOperationException("waited for " + what); yield return null; } }
    // The step as the plan has it: it yields its walk, and the plan runner's own PlanFlatten asks for the custody before it resumes either.
    private static IEnumerator Step(IEnumerator walk) { yield return walk; }
    public void Run(Type trace, Func<IDisposable> hooks, int finishes, bool process, int ends, int delivers)
    {
        var over = trace.GetMethod("Over", BindingFlags.NonPublic | BindingFlags.Static); var tail = 0;
        Func<Func<bool>, double, string, IEnumerator> wait = Wait;
        Action click = () => Rows.Add("click"), begun = () => Rows.Add("begun"), settled = () => Rows.Add("settled " + Frame), close = () => Closed = Rows.Count + " rows at " + Frame;
        Func<bool> admitted = () => Frame >= 1, done = () => { Rows.Add("frame"); if (!(bool)over.Invoke(null, new object[] { Frame >= finishes, process, Frame >= ends })) return false; tail = Frame + 10; return true; }, after = () => { Rows.Add("tail"); return Frame >= tail; };
        Func<IDisposable> acquire = () => { Acquired = true; return hooks(); }; Action live = () => { if (++Lives == LostAt) throw new InvalidOperationException("custody lost"); };
        var walk = (IEnumerator)trace.GetMethod("Watch", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { acquire, click, admitted, begun, done, after, settled, close, wait });
        var plan = (IEnumerator)trace.Assembly.GetType("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost", true).GetMethod("PlanFlatten", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { Step(walk), live });
        try { while (true) { if (Frame == delivers) { Delivered = Frame; Rows.Add("delivered"); } if (!plan.MoveNext()) break; Frame++; } }
        catch (Exception e) { Error = e.Message; } finally { ((IDisposable)plan).Dispose(); }
    }
}
'@
$make = [Func[IDisposable]]{ & $new }; $late = New-Object KmcMountWatch; $late.Run($type, $make, 5, $true, 45, 40)
Check ($null -eq $late.Error -and $late.Delivered -eq 40 -and $late.Rows.IndexOf('delivered') -lt $late.Rows.Count - 1 -and $late.Rows[$late.Rows.Count - 1] -ceq 'settled 55' -and (Get-Hooks) -eq 0) 'an order whose process delivers 35 frames after it left its slot is watched to that process''s end'
$none = New-Object KmcMountWatch; $none.Run($type, $make, 5, $false, 0, -1)
Check ($null -eq $none.Error -and $none.Rows[$none.Rows.Count - 1] -ceq 'settled 15' -and (Get-Hooks) -eq 0) 'an order that ended without a process is over with its last frames'
$hung = New-Object KmcMountWatch; $hung.Run($type, $make, 5, $true, 100000, -1)
Check ($hung.Error -ceq 'waited for the end of the mount order' -and $hung.Closed -clike '20* rows at *' -and $hung.Rows -cnotcontains 'settled' -and (Get-Hooks) -eq 0) 'a process that never ends is given up: the rows so far are written down and every hook is back'
# The custody is asked for twice before the walk begins: for the step, and for the walk it yields. Lost there, nothing was hooked or clicked; lost a frame later, all is taken back.
$early = New-Object KmcMountWatch; $early.LostAt = 2; $early.Run($type, $make, 5, $true, 45, 40)
Check ($early.Error -ceq 'custody lost' -and -not $early.Acquired -and $early.Rows.Count -eq 0 -and $null -eq $early.Closed -and (Get-Hooks) -eq 0) 'a plan that lost its launcher before the walk began hooks nothing and clicks nothing'
$soon = New-Object KmcMountWatch; $soon.LostAt = 3; $soon.Run($type, $make, 5, $true, 45, 40)
Check ($soon.Error -ceq 'custody lost' -and $soon.Acquired -and $soon.Closed -ceq '1 rows at 0' -and (Get-Hooks) -eq 0) 'one that lost it right after the click writes its row and takes every hook back'
$trace = & $new; Check ((Get-Hooks) -eq 5) 'the next trace can be made after both'; $trace.Dispose(); Check ((Get-Hooks) -eq 0) 'and ends as well'
# ---- the plan's own counts and the result's outer reader agree. These are the outer reader's own statements, taken from its file.
$tree = [Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'runtime/Test-RuntimeGameResult.ps1'), [ref]$null, [ref]$null)
$pick = { param([string]$Kind, [scriptblock]$Is) $all = @($tree.FindAll({ param($n) $n.GetType().Name -ceq $Kind }, $true) | Where-Object $Is); if ($all.Count -ne 1) { throw "FAIL the outer reader has $($all.Count) such statements: $Is" }; [scriptblock]::Create($all[0].Extent.Text) }
$first = & $pick 'AssignmentStatementAst' { $_.Extent.Text -cmatch "^\`$zeroCounts = @\('saveRequestCount'" }
$own = & $pick 'IfStatementAst' { $_.Extent.Text -cmatch "^if \(\`$request\.scenario -ceq 'cavalier-plan' -and \`$game\.status -ceq 'PASS'\)" -and $_.Extent.Text -cmatch 'zeroCounts' }
$zero = & $pick 'ForEachStatementAst' { $_.Extent.Text -cmatch '^foreach \(\$name in \$zeroCounts\)' -and $_.Extent.Text -cmatch 'PASS observed a non-zero count' }
function Read-Outer([scriptblock]$Change = { }, [switch]$Delivered) {
    $run = New-Run $rt -Delivered:$Delivered; $gone = @($run.steps | Where-Object { $_.id -ceq 'gone' })[0].result; $all = @{ shells = 9; bindings = 8 + $gone.counted.bindings; requests = 9; accepted = 8; rejected = $gone.counted.rejected; refused = 0 }
    $run.finish | Add-Member controls ([pscustomobject]$all)
    $game = [pscustomobject]@{ status = 'PASS'; saveRequestCount = 0; loadRequestCount = 0; registeredRelationshipShellCount = $all.shells; relationshipProcessBindingCount = $all.bindings; poisonedExecutionContextCount = 0; nativeCastRequestCount = $all.requests
        dispatchAcceptedCount = $all.accepted; dispatchRejectedCount = $all.rejected; managedControlFactCount = 0; duplicateControlFactCount = 0; managedHotbarSlotCount = 0; cavalierIsolatedCold = [pscustomobject]@{ combatFixture = [pscustomobject]@{ plan = $run } } }
    $request = [pscustomobject]@{ scenario = 'cavalier-plan'; cavalierPlan = [pscustomobject]@{ text = (Read-KmcPlanText (Join-Path $PSScriptRoot 'runtime/cavalier-plans/horse-fades.json')) } }
    . $Change; & (Join-Path $PSScriptRoot 'runtime/cavalier-plans/horse-fades.assert.ps1') $run; . $first; . $own; . $zero
}
Good 'the outer reader takes the order the game ended' { Read-Outer }
Good 'the outer reader takes the one delivery refused for the size' { Read-Outer -Delivered }
foreach ($c in @(@('an extra rejected dispatch', 'dispatchRejectedCount', { $game.dispatchRejectedCount = 2 }), @('a rejection the plan does not know', 'native control count rejected', { $game.dispatchRejectedCount = $run.finish.controls.rejected = 2 }),
    @('a poisoned process', 'poisonedExecutionContextCount', { $game.poisonedExecutionContextCount = 1 }))) { Refused "the outer reader: $($c[0])" $c[1] { Read-Outer $c[2] -Delivered } }
Refused 'the outer reader: a rejection although the game ended the order' 'dispatchRejectedCount' { Read-Outer { $game.dispatchRejectedCount = 1 } }
# A count is a whole number: near zero or near one is neither. The plan without a late order keeps its exact zero.
foreach ($near in 0.0001, -0.0001) { Refused "the outer reader: $near rejections instead of none" 'is no whole number' { Read-Outer { $game.dispatchRejectedCount = [double]$near } } }
foreach ($near in 0.9999, 1.0001) { Refused "the outer reader: $near rejections instead of one" 'is no whole number' { Read-Outer { $game.dispatchRejectedCount = [double]$near } -Delivered } }
function Read-Plain($Count) {
    $game = [pscustomobject]@{ status = 'PASS'; dispatchRejectedCount = $Count; registeredRelationshipShellCount = 2; relationshipProcessBindingCount = 2; nativeCastRequestCount = 2; dispatchAcceptedCount = 2
        cavalierIsolatedCold = [pscustomobject]@{ combatFixture = [pscustomobject]@{ plan = [pscustomobject]@{ steps = @(); finish = [pscustomobject]@{ controls = [pscustomobject]@{ shells = 2; bindings = 2; requests = 2; accepted = 2; rejected = $Count } } } } } }
    $request = [pscustomobject]@{ scenario = 'cavalier-plan'; cavalierPlan = [pscustomobject]@{ text = '{"steps":[{"id":"up","do":"mount","actor":"rider"}]}' } }; $zeroCounts = @('dispatchRejectedCount')
    . $own; . $zero
}
Good 'the outer reader: a plan without a late order has no rejection' { Read-Plain 0 }
foreach ($count in 1, 0.0001) { Refused "the outer reader: a plan without a late order has $count" $(if ($count -eq 1) { 'native control count rejected' } else { 'is no whole number' }) { Read-Plain $count } }
# The turn plan's limit is a rejection for the distance; its own step alone excuses it.
Good 'the reviewed plan of a turn' { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject (Read-KmcPlanText (Join-Path $PSScriptRoot 'runtime/cavalier-plans/horse-fades-tb.json'))) }
function Read-TurnCounts([scriptblock]$Change = { }) {
    $run = New-Run $tb; $it = ConvertFrom-Json -InputObject (Read-KmcPlanText (Join-Path $PSScriptRoot 'runtime/cavalier-plans/horse-fades-tb.json')); $lost = @($run.steps | Where-Object { $_.id -ceq 'lost' })[0].result; $step = @($it.steps | Where-Object { $_.id -ceq 'lost' })[0]
    $run.finish | Add-Member controls ([pscustomobject]@{ shells = 5; bindings = 5; requests = 5; accepted = 4; rejected = 1 })
    $game = [pscustomobject]@{ registeredRelationshipShellCount = 5; relationshipProcessBindingCount = 5; nativeCastRequestCount = 5; dispatchAcceptedCount = 4; dispatchRejectedCount = 1; cavalierIsolatedCold = [pscustomobject]@{ combatFixture = [pscustomobject]@{ plan = $run } } }
    . $Change; Assert-KmcPlanFinalControls $game ([pscustomobject]@{ cavalierPlan = [pscustomobject]@{ text = (ConvertTo-Json -InputObject $it -Depth 20) } })
}
Good 'the limit is one rejection for the distance' { Read-TurnCounts }
foreach ($c in @(@('for another reason', 'for another reason than the size', { $lost.refusal.reason = 'The rider has no Move action available to mount.' }), @('of an order that lost nothing', 'for another reason than the size', { $step.PSObject.Properties.Remove('loses') }),
    @('when the companion shrank', 'for another reason than the size', { $step.of = 'riderMount' }), @('counted twice', 'native control count rejected', { $run.finish.controls.rejected = $game.dispatchRejectedCount = 2 }))) { Refused "the limit: a rejection $($c[0])" $c[1] { Read-TurnCounts $c[2] } }
# Ordinary play makes none: the one place is the traced step of a native plan.
$made = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Recurse -Filter '*.cs' | Where-Object { [IO.File]::ReadAllText($_.FullName).Contains('new MountApproachTrace(') } | ForEach-Object { $_.Name })
Check (($made -join ',') -ceq 'RuntimeAutomationHost.MountApproach.cs') 'only the plan engine makes a trace'
Write-Output "Mount approach: $passed checks passed"
