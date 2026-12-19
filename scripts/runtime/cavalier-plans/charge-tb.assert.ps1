param($Run)
# Q04 and the turn-based part of Q05 (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). One cavalier charges at 3, 11 and 20 in both modes. What a bonus adds is read
# against another roll of the same rider; the order of two units from their own recorded initiative.
$feature = 'CavalierChargeFeature'; $stock = 'ChargeBuff'
function Sum($Rows, [scriptblock]$Match) { $all = 0; foreach ($row in @($Rows | Where-Object $Match)) { $all += [int]$row.v }; return $all }
# A roll's bonus without what a charge gives it: the stock buff, the Banner's morale and the feature.
function Plain($Roll) { return (Get-KmcPlanBonus $Roll) - (Sum $Roll.modifiers { [string]$_.s -clike "${stock}:*" -or $_.d -ceq 'Morale' }) - (Sum $Roll.sources { [string]$_.s -clike "${feature}:*" }) }
function Gives($Roll, [int]$Adds, [string]$What) { Assert-KmcPlanEqual (Sum $Roll.sources { [string]$_.s -clike "${feature}:*" }) $Adds "$What feature bonus"; Assert-KmcPlanModifier $Roll.modifiers $stock 2 'None' "The attack roll of $What" }
function Range($Roll, [int]$Edge, [string]$What) { Assert-KmcPlanEqual $Roll.nativeEdge 19 "$What native edge"; Assert-KmcPlanEqual $Roll.edge $Edge "$What edge"; Assert-KmcPlanEqual $Roll.doubleEdge ($Edge -lt 19) "$What doubled" }
function Moved([string]$Step, [string]$Unit) { $a = @((Get-KmcPlanState $Run $Step $Unit -Before).at); $b = @((Get-KmcPlanState $Run $Step $Unit).at); return [Math]::Sqrt([Math]::Pow($b[0] - $a[0], 2) + [Math]::Pow($b[2] - $a[2], 2)) }
function Turn($Event) { $turn = @(Get-KmcPlanField $Event 'turn'); if ($turn.Count -ne 3) { throw "Event $($Event.n) was not in turn-based combat." }; return [string]$turn[1] }
function Swings([string]$Step) { return @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'rider' } | ForEach-Object { $a = $_; $r = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $a.roll -and $_.attack -eq $a.id }); if ($r.Count -ne 1) { throw "A swing of $Step has no single roll." }; [pscustomobject]@{ attack = $a; roll = $r[0] } }) }
# One admission, one ability paid once, one order that the mount carried to the target, and no attack of the mount.
function Once([string]$Step) {
    $row = Get-KmcPlanRow $Run $Step; Assert-KmcPlanEqual $row.result.mounted $true "$Step mounted"; Assert-KmcPlanEqual $row.result.admissions 1 "$Step admissions"; $all = @(Swings $Step)
    if (@($all | Where-Object { $_.attack.order -ne $row.result.order -or $_.attack.charge -ne $true -or $_.attack.opportunity }).Count) { throw "A swing of $Step is not the charge's own." }
    $acts = @(Get-KmcPlanEvents $Run $Step 'command' @{ unit = 'rider'; phase = 'act' }); Assert-KmcPlanEqual (@($acts | Where-Object { $_.type -ceq 'UnitUseAbility' } | ForEach-Object { $_.command }) -join ',') ([string]$row.result.command) "$Step paid abilities"
    if (@($acts | Where-Object { $_.command -notin @($row.result.command, $row.result.order) }).Count -or @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'riderMount' }).Count) { throw "$Step holds an act beside the charge." }
    $ridden = Moved $Step 'riderMount'; Assert-KmcPlanTrue ($ridden -gt 3 -and $ridden -le [double]$row.result.distance + 0.5) "The mount moved $ridden m in $Step."
    $at = $all[0].attack.standing; Assert-KmcPlanTrue ([Math]::Abs($at.rider[0] - $at.riderMount[0]) + [Math]::Abs($at.rider[1] - $at.riderMount[1]) -lt 1.5) "He was not on his mount at the strike of $Step."; Assert-KmcPlanEqual ([double]$at.riderMount[2]) 0 "$Step standard action of the mount"
}
function Order([string]$Spawn, [string]$First, [string]$Last) { $r = @{}; foreach ($u in $First,$Last) { $i = @(Get-KmcPlanEvents $Run $Spawn 'init' @{ by = $u }); Assert-KmcPlanEqual $i.Count 1 "initiative rolls of $u"; $r[$u] = [int]$i[0].result }; Assert-KmcPlanTrue ($r[$First] -gt $r[$Last]) "$First was not before $Last." }
function Actions($At, [double]$Standard, [double]$Move, [string]$What) { Assert-KmcPlanEqual $At[0] $Standard "the standard action, $What"; Assert-KmcPlanEqual $At[1] $Move "the move action, $What" }
# The charge in his own turn: before it nothing spent, after it his standard and move actions, and the mount's standard action untouched.
function Whole([string]$Step) {
    $s = Get-KmcPlanStrike $Run $Step; Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"; Assert-KmcPlanEqual (Turn $s.attack) 'rider' "the turn of $Step"; $a = @((Get-KmcPlanState $Run $Step 'rider' -Before).actions); $b = @((Get-KmcPlanState $Run $Step 'rider').actions)
    Actions $a 0 0 "$Step before"; Actions $b 6 3 "$Step after"; Assert-KmcPlanEqual $b[2] $a[2] "$Step swift action"; Assert-KmcPlanEqual ([double](Get-KmcPlanState $Run $Step 'riderMount').actions[0]) 0 "$Step standard action of the mount"
    Once $Step; return $s
}
Case 'Q04 at 3 the first strike of a delivered charge has the feature''s 2 over the stock 2, the native threat range and no maneuver' {
    Assert-KmcPlanEqual $Run.actors.rider.sheet.level 3 'level'; $s = Get-KmcPlanStrike $Run 'charge-low'; Assert-KmcPlanEqual $s.roll.hit $true 'the hit'; Gives $s.roll 2 'charge-low'; Range $s.roll 19 'charge-low'; Assert-KmcPlanEqual $s.roll.threat $false 'threat'; Assert-KmcPlanFactor $s 1 'charge-low'
    Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'charge-low' 'maneuver').Count 0 'maneuvers'; $o = Get-KmcPlanStrike $Run 'strike-low' -Charge $false; Assert-KmcPlanEqual (Sum $o.roll.sources { [string]$_.s -clike "${feature}:*" }) 0 'the feature on an ordinary strike'; Assert-KmcPlanEqual (Plain $s.roll) (Plain $o.roll) 'the bonus beside the charge''s own'
}
Case 'Q04 at 11 only the first strike of a charge with Pounce has the doubled threat range, the feature''s bonus and the trip; the later swings keep the stock bonus alone' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'level-11').result.sheet.level 11 'level'; $all = @(Swings 'charge-pounce'); Assert-KmcPlanEqual $all.Count 3 'swings'; $one = $all[0]
    for ($i = 0; $i -lt 3; $i++) {
        $it = $all[$i]; Assert-KmcPlanEqual $it.attack.number $i "number of swing $i"; Assert-KmcPlanEqual $it.attack.first ($i -eq 0) "first of swing $i"; Assert-KmcPlanEqual $it.attack.qualifies ($i -eq 0) "ownership of swing $i"; Assert-KmcPlanEqual $it.roll.hit $true "hit of swing $i"
        Gives $it.roll $(if ($i) { 0 } else { 2 }) "swing $i"; Range $it.roll $(if ($i) { 19 } else { 17 }) "swing $i"; Assert-KmcPlanEqual $it.roll.threat ($i -eq 0) "threat of swing $i"; Assert-KmcPlanEqual (Plain $it.roll) ((Plain $one.roll) - 5 * $i) "bonus of swing $i"
    }
    Assert-KmcPlanEqual (Get-KmcPlanDie $one.roll.d20) 17 'the first die'; $m = @(Get-KmcPlanEvents $Run 'charge-pounce' 'maneuver'); if ($m.Count -ne 1 -or $m[0].type -cne 'Trip' -or $m[0].by -cne 'rider' -or $m[0].n -le $one.attack.n -or $m[0].n -ge $all[1].roll.n) { throw 'The trip is not one maneuver between the first and the second swing.' }
}
Case 'Q04 each charge is one admission, one paid ability and one ride of the mount, with the rider on it at the strike' { foreach ($step in 'charge-low','charge-pounce','charge-first','charge-last') { Once $step } }
Case 'Q04 in turn-based combat, with the rider first in initiative, the charge takes his whole turn and leaves the mount its standard action' { Order 'spawn-first' 'rider' 'riderMount'; $s = Whole 'charge-first'; Gives $s.roll 2 'charge-first'; Range $s.roll 17 'charge-first'; Assert-KmcPlanFactor $s 1 'charge-first' }
Case 'Q04 with the mount first in initiative it is the same one charge in the rider''s turn' { Order 'spawn-last' 'riderMount' 'rider'; $s = Whole 'charge-last'; Gives $s.roll 2 'charge-last'; Range $s.roll 17 'charge-last' }
Case 'Q04 a hostile whose reach the pair leaves makes one opportunity attack for it, and the charge still ends in its one strike' {
    $s = Whole 'charge-first'; $asked = @(Get-KmcPlanEvents $Run 'charge-first' 'aoo'); # The guard's blow falls when its own animation does, which may be after the pair has struck; the request comes first.
    $made = @('charge-first','seen-first','turn-next' | ForEach-Object { Get-KmcPlanEvents $Run $_ 'attack' | Where-Object { $_.opportunity } }); if ($asked.Count -ne 1 -or $made.Count -ne 1 -or $asked[0].unit -cne 't-guard' -or $made[0].by -cne 't-guard') { throw "The charge met $($asked.Count) requests and $($made.Count) opportunity attacks, not the guard's one." }
    if ([string]$made[0].to -cnotin @('rider','riderMount') -or $made[0].to -cne $asked[0].to -or $made[0].n -lt $asked[0].n -or $asked[0].n -gt $s.roll.n -or (Turn $asked[0]) -cne 'rider') { throw 'The opportunity attack did not come from the ride, before the pair''s strike.' }
    Assert-KmcPlanEqual ([int]$asked[0].left) 1 'opportunities of the guard'; Assert-KmcPlanEqual ([int](Get-KmcPlanState $Run 'seen-first' 't-guard').actions[3]) 0 'opportunities after it'; foreach ($step in 'charge-low','charge-pounce','charge-last') { Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run $step 'aoo').Count 0 "opportunity attacks in $step" }
}
Case 'Q04 in his next turn he has his actions back and an ordinary strike has nothing of the charge' {
    $now = @((Get-KmcPlanState $Run 'turn-next' 'rider').actions); Actions $now 0 0 'the next turn'; $s = Get-KmcPlanStrike $Run 'strike-next' -Charge $false; Range $s.roll 19 'strike-next'; Assert-KmcPlanFactor $s 1 'strike-next'
    Assert-KmcPlanEqual (Get-KmcPlanBonus $s.roll) (Plain (Get-KmcPlanStrike $Run 'charge-first').roll) 'the bonus without the charge''s own'
}
Case 'Q05 in turn-based combat a critical capstone charge multiplies by 3 and stuns for the rounds it rolled' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'level-20').result.sheet.level 20 'level'; $s = Whole 'charge-last'; Assert-KmcPlanEqual $s.roll.confirmed $true 'the critical'; Assert-KmcPlanEqual $s.roll.multiplier 2 'weapon multiplier'; Assert-KmcPlanFactor $s 3 'charge-last'
    $save = @($s.saves); if ($save.Count -ne 1 -or $save[0].type -cne 'Will' -or $save[0].passed -ne $false) { throw 'The critical did not ask for one Will save that failed.' }
    $die = @(Get-KmcPlanEvents $Run 'charge-last' 'die' @{ by = 'rider'; roll = 'dice' }); Assert-KmcPlanEqual $die.Count 1 'duration dice'; $stun = @($s.buffs | Where-Object { (Get-KmcPlanGuid $_.buff) -ceq '09d39b38bb7c6014394b6daced9bacd3' }); Assert-KmcPlanEqual $stun.Count 1 'stuns'; Assert-KmcPlanEnded $Run $stun[0] (6 * [int]$die[0].value) 'The stun'
}
