param($Run)
# Q04 and the turn-based part of Q05 (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). One cavalier charges at 3, 11 and 20 in both modes. What a roll holds is
# compared with an ordinary one of the same rider and weapon and the terms that belong to it; the order of two units is their own recorded initiative.
$feature = 'CavalierChargeFeature'; $stock = 'ChargeBuff'; $charges = 'charge-low','charge-pounce','charge-guarded','charge-first','charge-last'
function Sum($Rows, [scriptblock]$Match) { $all = 0; foreach ($row in @($Rows | Where-Object $Match)) { $all += [int]$row.v }; return $all }
# The whole bonus of a charged swing: the ordinary one, the stock charge's 2, the Banner's morale of that level, the feature's 2 on the first strike alone
# and 5 less for each swing before it. Each term stands once on the roll.
function Total($Roll, $Ordinary, [int]$Banner, [int]$At, [string]$What) {
    $own = if ($At) { 0 } else { 2 }; Assert-KmcPlanEqual (Sum $Roll.sources { [string]$_.s -clike "${feature}:*" }) $own "$What feature bonus"; Assert-KmcPlanModifier $Roll.modifiers $stock 2 'None' "The attack roll of $What"
    Assert-KmcPlanEqual (@($Roll.modifiers | Where-Object { $_.d -ceq 'Morale' } | ForEach-Object { [int]$_.v }) -join ',') $(if ($Banner) { "$Banner" } else { '' }) "$What morale"; Assert-KmcPlanEqual (Get-KmcPlanBonus $Roll) ((Get-KmcPlanBonus $Ordinary) + 2 + $Banner + $own - 5 * $At) "the whole attack bonus of $What"
}
function Plain($Roll, [string]$What) { Assert-KmcPlanEqual (Sum $Roll.sources { [string]$_.s -clike "${feature}:*" }) 0 "$What feature bonus"; Assert-KmcPlanEqual @($Roll.modifiers | Where-Object { $_.d -ceq 'Morale' }).Count 0 "$What morale"; return $Roll }
function Range($Roll, [int]$Edge, [string]$What) { Assert-KmcPlanEqual $Roll.nativeEdge 19 "$What native edge"; Assert-KmcPlanEqual $Roll.edge $Edge "$What edge"; Assert-KmcPlanEqual $Roll.doubleEdge ($Edge -lt 19) "$What doubled" }
function Moved([string]$Step, [string]$Unit) { $a = @((Get-KmcPlanState $Run $Step $Unit -Before).at); $b = @((Get-KmcPlanState $Run $Step $Unit).at); return [Math]::Sqrt([Math]::Pow($b[0] - $a[0], 2) + [Math]::Pow($b[2] - $a[2], 2)) }
function Turn($Event) { $turn = @(Get-KmcPlanField $Event 'turn'); if ($turn.Count -ne 3) { throw "Event $($Event.n) was not in turn-based combat." }; return [string]$turn[1] }
# The phases of one command in its step, in order.
function Ran([string]$Step, $Command) { return @(Get-KmcPlanEvents $Run $Step 'command' | Where-Object { $_.command -eq $Command } | Sort-Object n) }
# Who paid: the mounted charge's own ability starts, acts and ends once and is charged the whole full-round action (native writes its move action in
# turn-based combat only); the order it gave is marked as paid for, starts after it, acts once for each swing, ends once in success, and no act of it
# leaves more of the ability's cooldown than time has.
function Once([string]$Step) {
    $row = Get-KmcPlanRow $Run $Step; $r = $row.result; Assert-KmcPlanEqual $r.mounted $true "$Step mounted"; Assert-KmcPlanEqual $r.admissions 1 "$Step admissions"; $before = @((Get-KmcPlanState $Run $Step 'rider' -Before).actions)
    $shell = @(Ran $Step $r.command); $order = @(Ran $Step $r.order); $swings = @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'rider' } | Where-Object { -not $_.opportunity })
    Assert-KmcPlanEqual (@($shell | ForEach-Object { $_.phase }) -join ',') 'start,act,end' "$Step phases of the ability"; Assert-KmcPlanEqual (@($order | ForEach-Object { $_.phase }) -join ',') ((@('start') + @($swings | ForEach-Object { 'act' }) + @('end')) -join ',') "$Step phases of the order"
    if ([string]$shell[1].ability -cnotlike 'KMC_MountedChargeAbility:*' -or $shell[1].type -cne 'UnitUseAbility' -or $order[0].type -cne 'MountedPairAttackCommand' -or @(@($shell) + @($order) | Where-Object { $_.unit -cne 'rider' -or $_.to -cne $swings[0].to }).Count) { throw "$Step is not the mounted charge's own ability and order." }
    Assert-KmcPlanEqual "$($shell[1].result) $($shell[2].result) $($order[-1].result)" 'Success Success Success' "$Step ends"; Assert-KmcPlanEqual "$($shell[1].free) $(@($order | ForEach-Object { $_.free } | Select-Object -Unique) -join ',')" 'False True' "$Step which command native charges"
    $turns = $null -ne (Get-KmcPlanField $shell[1] 'turn'); $paid = @($shell[1].paid); foreach ($i in 0,1) { Assert-KmcPlanEqual ([double]$before[$i]) 0 "$Step action $i before" }
    if ([Math]::Abs([double]$paid[0] - 6) -gt 0.15 -or [double]$paid[1] -ne $(if ($turns) { 3 } else { 0 }) -or [double]$paid[2] -gt [double]$before[2]) { throw "The ability of $Step paid $($paid -join '/')." }
    for ($i = 0; $i -lt $swings.Count; $i++) {
        $act = $order[$i + 1]; if ($swings[$i].order -ne $r.order -or $swings[$i].n -gt $act.n -or ($i -and $swings[$i].n -lt $order[$i].n) -or $act.n -lt $shell[2].n -or $act.result -cne $(if ($i -eq $swings.Count - 1) { 'Success' } else { 'None' })) { throw "Act $i of $Step is not its own swing's." }
        $gone = [double]$act.t - [double]$shell[1].t; $now = @($act.paid); if ([Math]::Abs([double]$now[0] - $(if ($turns) { 6 } else { [Math]::Max(0.0, [double]$paid[0] - $gone) })) -gt 0.15 -or [double]$now[1] -ne [double]$paid[1]) { throw "Act $i of $Step left $($now -join '/') $gone s after $($paid -join '/')." }
    }
    if (@(Get-KmcPlanEvents $Run $Step 'command' @{ unit = 'rider'; phase = 'act' } | Where-Object { $_.command -notin @($r.command, $r.order) -and $_.type -cne 'UnitAttackOfOpportunity' }).Count -or @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'riderMount' } | Where-Object { -not $_.opportunity }).Count -ne 1) { throw "$Step holds an act beside the charge and the mount's one attack." }
    $ridden = Moved $Step 'riderMount'; Assert-KmcPlanTrue ($ridden -gt 3 -and $ridden -le [double]$r.distance + 0.5) "The mount moved $ridden m in $Step."
    $at = $swings[0].standing; Assert-KmcPlanTrue ([Math]::Abs($at.rider[0] - $at.riderMount[0]) + [Math]::Abs($at.rider[1] - $at.riderMount[1]) -lt 1.5) "He was not on his mount at the strike of $Step."; Assert-KmcPlanMountPaid $Run $Step $swings[0]
}
function Order([string]$Spawn, [string]$First, [string]$Last) { $r = @{}; foreach ($u in $First,$Last) { $i = @(Get-KmcPlanEvents $Run $Spawn 'init' @{ by = $u }); Assert-KmcPlanEqual $i.Count 1 "initiative rolls of $u"; $r[$u] = [int]$i[0].result }; Assert-KmcPlanTrue ($r[$First] -gt $r[$Last]) "$First was not before $Last." }
# The spent turn survives exploration. Only a fresh native encounter can prepare
# the dismounted rider. Observe a quiet round of real game time after readiness.
function Recovery {
    function Actions($State, [int[]]$Expected, [string]$Where) {
        if ($State.actions -isnot [array] -or $State.actions.Count -ne 4) { throw "$Where lacks the rider's action counters." }
        foreach ($i in 0,1,2) { Assert-KmcPlanEqual $State.actions[$i] $Expected[$i] "$Where action $i" }
    }
    $acts = @(Get-KmcPlanEvents $Run 'strike-next' 'command' @{ unit = 'rider'; phase = 'act' })
    Assert-KmcPlanEqual $acts.Count 1 'ordinary acts before recovery'
    Assert-KmcPlanEqual $acts[0].paid[0] 6 'ordinary Standard paid before recovery'
    Assert-KmcPlanEqual (Get-KmcPlanState $Run 'strike-next' 'rider').actions[0] 6 'ordinary Standard left before recovery'
    foreach ($step in 'down-first','arena-recovery','spawn-recovery') {
        $before = Get-KmcPlanState $Run $step 'rider' -Before
        Assert-KmcPlanEqual $before.combat $false "$step exploration"
        Actions $before @(6,3,6) "$step spent turn"
    }
    foreach ($unit in 'rider','t-recovery') {
        Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'spawn-recovery' 'init' @{ by = $unit }).Count 1 "$unit recovery initiative"
    }
    $interval = 'spawn-recovery','ready-recovery','quiet-recovery','clear-recovery'
    Assert-KmcPlanEqual @($Run.events | Where-Object { $_.step -cin $interval -and
        ($_.k -cin @('attack','aoo') -or ($_.k -ceq 'command' -and $_.phase -ceq 'act')) }).Count 0 'commands or attacks during recovery'
    $quiet = Get-KmcPlanRow $Run 'quiet-recovery'
    $start = Get-KmcPlanState $Run 'quiet-recovery' 'rider' -Before
    $end = Get-KmcPlanState $Run 'quiet-recovery' 'rider'
    foreach ($state in (Get-KmcPlanState $Run 'ready-recovery' 'rider'), $start, $end) {
        Assert-KmcPlanEqual $state.combat $true 'recovery in combat'
        Assert-KmcPlanEqual $state.idle $true 'idle rider during recovery'
        Assert-KmcPlanEqual $state.waits $false 'initiative complete before quiet round'
        Actions $state @(0,0,0) 'ready in recovery'
    }
    Assert-KmcPlanEqual $start.t $quiet.t 'start of recovery round'
    Assert-KmcPlanEqual $end.t $quiet.done.t 'end of recovery round'
    Assert-KmcPlanEqual $start.f $quiet.f 'first frame of recovery round'
    Assert-KmcPlanEqual $end.f $quiet.done.f 'last frame of recovery round'
    Assert-KmcPlanTrue ($quiet.t -ge (Get-KmcPlanRow $Run 'ready-recovery').done.t -and
        $quiet.done.t -le (Get-KmcPlanRow $Run 'clear-recovery').t) 'Quiet round lies outside the recovery encounter.'
    Assert-KmcPlanTrue ($quiet.done.f -gt $quiet.f -and [Math]::Round(([double]$end.t - $start.t), 3) -ge 6) 'No full round of quiet simulation time.'
    foreach ($step in 'level-20','mount-last') {
        $before = Get-KmcPlanState $Run $step 'rider' -Before
        Assert-KmcPlanEqual $before.combat $false "$step after recovery combat"
        Actions $before @(0,0,0) "$step after recovery"
    }
}
# The charge in his own turn: the whole of it, and the mount's standard action spent by its own one attack alone.
function Whole([string]$Step) {
    Once $Step; $s = Get-KmcPlanStrike $Run $Step; Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"; Assert-KmcPlanEqual (Turn $s.attack) 'rider' "the turn of $Step"; $b = @((Get-KmcPlanState $Run $Step 'rider').actions)
    Assert-KmcPlanEqual ([double]$b[0]) 6 "$Step standard action after"; Assert-KmcPlanEqual ([double]$b[1]) 3 "$Step move action after"; Assert-KmcPlanEqual ([double](Get-KmcPlanState $Run $Step 'riderMount').actions[0]) 6 "$Step standard action of the mount after its attack"
    # The game's clock stands still in his turn: his charge effect lasts when the step ends, so the mount's -2 has to be seen here.
    if (Get-KmcPlanField $Run 'mountCharges') { Assert-KmcPlanEqual $s.step.result.follow.defense.lasts $true "the charge effect at the end of $Step" }
    return $s
}
Case 'Q04 at 3 the first strike of a delivered charge has the feature''s 2 over the stock 2, the native threat range and no maneuver' {
    Assert-KmcPlanEqual $Run.actors.rider.sheet.level 3 'level'; $s = Get-KmcPlanStrike $Run 'charge-low'; $o = Get-KmcPlanStrike $Run 'strike-low' -Charge $false; Assert-KmcPlanEqual $s.roll.hit $true 'the hit'; Assert-KmcPlanFactor $s 1 'charge-low'
    $left = Sum $o.roll.modifiers { [string]$_.s -clike "${stock}:*" }; Assert-KmcPlanTrue ($left -in 0,2) "The ordinary strike holds $left of the stock charge."; Assert-KmcPlanEqual (Get-KmcPlanBonus $s.roll) ((Get-KmcPlanBonus (Plain $o.roll 'strike-low')) - $left + 4) 'the whole attack bonus of charge-low'
    Assert-KmcPlanEqual (Sum $s.roll.sources { [string]$_.s -clike "${feature}:*" }) 2 'the feature bonus'; Assert-KmcPlanModifier $s.roll.modifiers $stock 2 'None' 'The attack roll of charge-low'; Range $s.roll 19 'charge-low'; Assert-KmcPlanEqual $s.roll.threat $false 'threat'; Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'charge-low' 'maneuver').Count 0 'maneuvers'
}
Case 'Q04 at 11 a charge with Pounce is one command of three complete swings; only the first has the doubled threat range, the feature''s bonus and the trip, and each total is the ordinary one with its own terms' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'level-11').result.sheet.level 11 'level'; $plain = Plain (Get-KmcPlanStrike $Run 'strike-next' -Charge $false).roll 'strike-next'; Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'charge-pounce' 'attack' @{ by = 'rider' } | Where-Object { -not $_.opportunity }).Count 3 'swings'
    $all = @(0..2 | ForEach-Object { Get-KmcPlanStrike $Run 'charge-pounce' -Several -At $_ }); $dice = 17,18,18
    for ($i = 0; $i -lt 3; $i++) { $it = $all[$i]; Assert-KmcPlanEqual $it.attack.count 3 "planned swings at swing $i"; Assert-KmcPlanEqual (Get-KmcPlanDie $it.roll.d20) $dice[$i] "die of swing $i"; Assert-KmcPlanEqual $it.roll.hit $true "hit of swing $i"; Total $it.roll $plain 2 $i "swing $i"; Range $it.roll $(if ($i) { 19 } else { 17 }) "swing $i"; Assert-KmcPlanEqual $it.roll.threat ($i -eq 0) "threat of swing $i"; Assert-KmcPlanFactor $it 1 "swing $i" }
    $m = @(Get-KmcPlanEvents $Run 'charge-pounce' 'maneuver'); if ($m.Count -ne 1 -or $m[0].type -cne 'Trip' -or $m[0].by -cne 'rider' -or $m[0].to -cne 't-pounce' -or $m[0].success -ne $true -or $m[0].n -le $all[0].attack.n -or $m[0].n -ge $all[1].roll.n) { throw 'The trip is not one maneuver against the charged foe between the first and the second swing.' }
    Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'charge-pounce' 'prone' @{ unit = 't-pounce'; by = 'rider' }).Count 1 'falls of the charged foe'
}
Case 'Q04 each charge is one admission, one ability that pays the whole full-round action, one order that pays nothing, and one ride of the mount with the rider on it' { foreach ($step in $charges) { Once $step } }
Case 'Q04 in turn-based combat, with the rider first in initiative, the charge takes his whole turn and leaves the mount its standard action for its own one attack' { Order 'spawn-first' 'rider' 'riderMount'; $s = Whole 'charge-first'; Total $s.roll (Get-KmcPlanStrike $Run 'strike-next' -Charge $false).roll 2 0 'charge-first'; Range $s.roll 17 'charge-first'; Assert-KmcPlanFactor $s 1 'charge-first' }
Case 'Q04 with the mount first in initiative it is the same one charge in the rider''s turn' { Recovery; Order 'spawn-last' 'riderMount' 'rider'; $s = Whole 'charge-last'; Assert-KmcPlanEqual (Sum $s.roll.sources { [string]$_.s -clike "${feature}:*" }) 2 'the feature bonus'; Range $s.roll 17 'charge-last' }
Case 'Q04 a hostile whose reach the pair leaves makes one opportunity attack for it, and the charge still ends in its one strike' {
    Once 'charge-guarded'; $s = Get-KmcPlanStrike $Run 'charge-guarded'; Assert-KmcPlanEqual $s.roll.hit $true 'the hit'; Total $s.roll (Get-KmcPlanStrike $Run 'strike-next' -Charge $false).roll 2 0 'charge-guarded'; $steps = 'charge-guarded','seen-guarded'
    # The guard's blow falls when its own animation does, which may be after the pair has struck; the request comes first.
    $asked = @($steps | ForEach-Object { Get-KmcPlanEvents $Run $_ 'aoo' }); $made = @($steps | ForEach-Object { Get-KmcPlanEvents $Run $_ 'attack' | Where-Object { $_.opportunity } }); if ($asked.Count -ne 1 -or $made.Count -ne 1 -or $asked[0].unit -cne 't-guard' -or $made[0].by -cne 't-guard') { throw "The charge met $($asked.Count) requests and $($made.Count) opportunity attacks, not the guard's one." }
    if ([string]$made[0].to -cnotin @('rider','riderMount') -or $made[0].to -cne $asked[0].to -or $made[0].n -lt $asked[0].n -or $asked[0].n -gt $s.roll.n) { throw 'The opportunity attack did not come from the ride, before the pair''s strike.' }; $left = [int]$asked[0].left; Assert-KmcPlanTrue ($left -ge 1) 'The guard had no opportunity left.'
    Assert-KmcPlanEqual ([int]$s.attack.standing.'t-guard'[5]) ($left - 1) 'opportunities of the guard after it'; foreach ($step in 'charge-low','charge-first','charge-last') { Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run $step 'aoo').Count 0 "opportunity attacks in $step" }
}
Case 'Q04 in his next turn he has his actions back and an ordinary strike has nothing of the charge' {
    $now = @((Get-KmcPlanState $Run 'turn-next' 'rider').actions); Assert-KmcPlanEqual ([double]$now[0]) 0 'the standard action of the next turn'; Assert-KmcPlanEqual ([double]$now[1]) 0 'the move action of the next turn'; $s = Get-KmcPlanStrike $Run 'strike-next' -Charge $false; Range $s.roll 19 'strike-next'; Assert-KmcPlanFactor $s 1 'strike-next'
    Assert-KmcPlanEqual @((Plain $s.roll 'strike-next').modifiers | Where-Object { [string]$_.s -clike "${stock}:*" }).Count 0 'the stock charge''s bonus'
}
Case 'Q05 in turn-based combat a critical capstone charge multiplies by 3, asks for a Will save against 10 and his base attack, and really stuns for the rounds it rolled' {
    $sheet = (Get-KmcPlanRow $Run 'level-20').result.sheet; Assert-KmcPlanEqual $sheet.level 20 'level'; $s = Whole 'charge-last'; Assert-KmcPlanEqual $s.roll.confirmed $true 'the critical'; Assert-KmcPlanEqual $s.roll.multiplier 2 'weapon multiplier'; Assert-KmcPlanFactor $s 3 'charge-last'
    $save = @($s.saves); if ($save.Count -ne 1 -or $save[0].type -cne 'Will' -or $save[0].passed -ne $false) { throw 'The critical did not ask for one Will save that failed.' }; Assert-KmcPlanEqual $save[0].dc (10 + [int]$sheet.stats.BaseAttackBonus) 'the difficulty class'
    $die = @(Get-KmcPlanEvents $Run 'charge-last' 'die' @{ by = 'rider'; roll = 'dice' }); Assert-KmcPlanEqual $die.Count 1 'duration dice'; $stun = @($s.buffs | Where-Object { (Get-KmcPlanGuid $_.buff) -ceq '09d39b38bb7c6014394b6daced9bacd3' }); Assert-KmcPlanEqual $stun.Count 1 'stuns'; Assert-KmcPlanEnded $Run $stun[0] (6 * [int]$die[0].value) 'The stun'
    Assert-KmcPlanTrue (@((Get-KmcPlanState $Run 'seen-stunned' 't-last').conditions) -ccontains 'Stunned') 'The foe holds the buff and is not stunned.'; Assert-KmcPlanEqual @((Get-KmcPlanState $Run 'seen-over' 't-last').conditions | Where-Object { $_ -ceq 'Stunned' }).Count 0 'the stun after its rounds'
}
