param($Run)
# Q09, Danger Ward and Mounted Combat in contention for one immediate action (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Why the dog was or was not
# defended is the product's own record of that decision (the event "defense"), which asks for the action owed last of all.
$owed = 'MountedCombatOwedBuff'; $spent = 'MountedCombatSpentBuff'; $ward = 'CavalierPawWardWillBuff'
function Turn($Event) { $turn = @(Get-KmcPlanField $Event 'turn'); if ($turn.Count -ne 3) { throw "Event $($Event.n) was not in turn-based combat." }; return $turn }
function Owes($State) { return @(Get-KmcPlanBuffs $State $owed) }
function Actions($State) { return (@($State.actions)[0..2] | ForEach-Object { [double]$_ }) -join '/' }
# Both of the pair keep their actions through a step: a reaction off his turn is borrowed, not paid.
function Unpaid([string]$Step) { foreach ($unit in 'rider','riderMount') { Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run $Step $unit)) (Actions (Get-KmcPlanState $Run $Step $unit -Before)) "$Step actions of $unit" } }
function Ward { $given = @(Assert-KmcPlanWardCast $Run 'ward-will' 'Will' @('rider') | Where-Object { $_.unit -ceq 'rider' }); Assert-KmcPlanEqual $given.Count 1 'wards given to him'; return $given[0] }
function Holds([string]$Step, [switch]$Before) { return (@(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step 'rider' -Before:$Before) $ward) | ForEach-Object { $_.instance }) -join ',' }
# One blow of the hostile at the dog that beats its armor class: the product's decision about it, the check it led to with its own die and sum, and what is
# left of the blow.
function Blow([string]$Step, [string]$Refusal, [int]$Die, [bool]$Negated) {
    $s = Get-KmcPlanStrike $Run $Step -By 't-one' -To 'riderMount' -Charge $false; Assert-KmcPlanEqual (Get-KmcPlanDie $s.roll.d20) 20 "$Step die"; Assert-KmcPlanEqual (Turn $s.attack)[1] 't-one' "the turn of $Step"; Assert-KmcPlanEqual $s.roll.result $(if ($Negated) { 'Parried' } else { 'Hit' }) "$Step result"; Assert-KmcPlanEqual $s.roll.hit (-not $Negated) "$Step hit"
    $said = @(Get-KmcPlanEvents $Run $Step 'defense'); if ($said.Count -ne 1 -or $said[0].unit -cne 'rider' -or $said[0].mount -cne 'riderMount' -or $said[0].by -cne 't-one' -or $said[0].roll -ne $s.roll.id) { throw "$Step holds no single decision about its own blow." }; Assert-KmcPlanEqual $said[0].refusal $Refusal "the reason of $Step"; $asked = $Refusal -ceq 'None'
    Assert-KmcPlanEqual $said[0].attempted $asked "$Step attempt"; Assert-KmcPlanEqual $said[0].negated $Negated "$Step negation"; $all = @(Get-KmcPlanEvents $Run $Step 'skill'); Assert-KmcPlanEqual $all.Count ([int]$asked) "$Step checks"; $result = (Get-KmcPlanDie $s.roll.d20) + [int]$s.roll.bonus
    if ($asked) {
        $it = $all[0]; $more = 0; foreach ($m in @($it.modifiers)) { $more += [int]$m.v }; $thrown = @($Run.events | Where-Object { $_.k -ceq 'die' -and $_.rule -eq $it.id }); if ($thrown.Count -ne 1 -or $thrown[0].value -ne $Die -or (Get-KmcPlanDie $it.d20) -ne $Die -or $it.by -cne 'rider' -or $it.stat -cne 'SkillMobility') { throw "$Step was not checked by the rider's Mobility with its declared die." }
        Assert-KmcPlanEqual $it.dc ($result + 1) "$Step difficulty"; Assert-KmcPlanEqual $it.total ($Die + [int]$it.value + $more) "$Step total"; Assert-KmcPlanEqual $it.passed ($it.total -ge $it.dc) "$Step outcome"; Assert-KmcPlanEqual $it.passed $Negated "$Step negation by the check"
    }
    $lost = [int](Get-KmcPlanState $Run $Step 'riderMount' -Before).hp - [int](Get-KmcPlanState $Run $Step 'riderMount').hp; Assert-KmcPlanTrue (($lost -gt 0) -eq (-not $Negated)) "The dog lost $lost hit points in $Step."; Unpaid $Step
    $debts = @(Get-KmcPlanEvents $Run $Step 'buff+' @{ unit = 'rider' } | Where-Object { [string]$_.buff -clike "${owed}:*" }); Assert-KmcPlanEqual $debts.Count ([int]$asked) "$Step debts"; return [pscustomobject]@{ strike = $s; debt = $(if ($debts.Count) { $debts[0] }) }
}
# His next turn: the debt goes at its start, with the swift action of that turn and nothing else, his or the dog's.
function Paid([string]$Step, $Debt) {
    $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $Debt.instance }); if ($gone.Count -ne 1 -or $gone[0].step -cne $Step -or (Turn $gone[0])[1] -cne 'rider') { throw "The debt was not paid at the start of his turn in $Step." }
    $s = Get-KmcPlanState $Run $Step 'rider'; Assert-KmcPlanEqual @(Owes $s).Count 0 "$Step debts"; Assert-KmcPlanEqual (Actions $s) '0/0/6' "$Step actions"; Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run $Step 'riderMount')) '0/0/0' "$Step actions of the dog"
}
# What a failed save against the Litany leaves on him for one round.
function Rooted([string]$Step) { return @(Get-KmcPlanEvents $Run $Step 'buff+' @{ unit = 'rider' } | Where-Object { (Get-KmcPlanGuid $_.buff) -ceq 'baf513d97f4194c44a82cb08647e8835' }) }
Case 'Q09 he holds Mounted Combat and one Will ward, and both defenses are asked in one turn of the hostile, twice' {
    $sheet = $Run.actors.rider.sheet; Assert-KmcPlanEqual @($sheet.archetypes).Count 0 'archetypes'; Assert-KmcPlanEqual @($sheet.features | Where-Object { ([string]$_).Split(':')[1] -ceq 'a7d2e94c6f1b4830b5c9e28d17f3a604' }).Count 1 'Mounted Combat'; [void](Ward)
    $one = (Blow 'hit-checked' 'None' 20 $true).strike; $two = Get-KmcPlanWard $Run 'litany-owed' 'rider' 'Will' 't-one' 1; $three = Get-KmcPlanWard $Run 'litany-answered' 'rider' 'Will' 't-one' 2; $four = (Blow 'hit-owed' 'SwiftOwed' 0 $false).strike; foreach ($w in $two,$three) { Assert-KmcPlanEqual $w.agreed $true 'his reaction' }
    Assert-KmcPlanEqual ((Turn $one.attack) -join ',') ((Turn $two.save) -join ',') 'the turn of the first two'; Assert-KmcPlanEqual ((Turn $three.save) -join ',') ((Turn $four.attack) -join ',') 'the turn of the second two'; Assert-KmcPlanTrue ($one.attack.n -lt $two.save.n -and $three.save.n -lt $four.attack.n) 'The two did not come in their order.'
}
Case 'Q09 a hit on the dog is checked first and negated, and his failed save afterwards keeps its one die, takes effect and leaves him the same ward' {
    $first = Blow 'hit-checked' 'None' 20 $true; $own = [string](Ward).instance; $s = Get-KmcPlanWard $Run 'litany-owed' 'rider' 'Will' 't-one' 1; Assert-KmcPlanEqual (@(Owes $s.before | ForEach-Object { $_.instance }) -join ',') ([string]$first.debt.instance) 'the debt at the save'; Assert-KmcPlanEqual $s.save.passed $false 'the save'
    Assert-KmcPlanEqual (Holds 'litany-owed' -Before) $own 'his ward at the save'; Assert-KmcPlanEqual (Holds 'litany-owed') $own 'his ward after it'; Unpaid 'litany-owed'; $effect = @(Rooted 'litany-owed'); Assert-KmcPlanEqual $effect.Count 1 'effects of the spell'; Assert-KmcPlanGiven $effect[0] 6 'The effect of the spell'
}
Case 'Q09 the failed save comes first and that ward answers it, and a hit on the dog afterwards stands, refused for the action already owed and for nothing else' {
    $own = Ward; $s = Get-KmcPlanWard $Run 'litany-answered' 'rider' 'Will' 't-one' 2; Assert-KmcPlanEqual (Holds 'litany-answered' -Before) ([string]$own.instance) 'his ward at the second save'; Assert-KmcPlanEqual (Holds 'litany-answered') '' 'his ward after it'; Assert-KmcPlanEqual $s.save.passed $true 'the save'; Assert-KmcPlanEqual @(Rooted 'litany-answered').Count 0 'effects of the spell'; Unpaid 'litany-answered'
    [void](Blow 'hit-owed' 'SwiftOwed' 0 $false); $at = Get-KmcPlanState $Run 'hit-owed' 'rider' -Before; Assert-KmcPlanEqual @(Get-KmcPlanBuffs $at $spent).Count 0 'the round''s own use of Mounted Combat'; Assert-KmcPlanEqual (@(Owes $at | ForEach-Object { $_.instance }) -join ',') ([string]$s.paid.instance) 'the debt of the ward'
}
Case 'Q09 nothing is paid when he reacts, and each debt is paid once with the swift action of his next turn alone, the dog paying nothing' {
    Paid 'rider-two' (Blow 'hit-checked' 'None' 20 $true).debt; Paid 'rider-three' (Get-KmcPlanWard $Run 'litany-answered' 'rider' 'Will' 't-one' 2).paid; Assert-KmcPlanEqual @($Run.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -clike "${owed}:*" -and $null -eq $_.seconds }).Count 3 'debts in the whole fight'
}
Case 'Q09 after that turn the dog is defended again, and a check that fails leaves the hit' { [void](Blow 'hit-again' 'None' 1 $false) }
