param($Run)
# Q09, Danger Ward and Mounted Combat in contention for one immediate action (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md).
$owed = 'MountedCombatOwedBuff'; $spent = 'MountedCombatSpentBuff'
function Turn($Event) { $turn = @(Get-KmcPlanField $Event 'turn'); if ($turn.Count -ne 3) { throw "Event $($Event.n) was not in turn-based combat." }; return $turn }
function Owes($State) { return @(Get-KmcPlanBuffs $State $owed) }
# One blow of a hostile at the dog that beats its armor class: the rider's Mobility checks it asked for, and what is left of the blow.
function Blow([string]$Step, [string]$By, [int]$Checks, [bool]$Negated) {
    $s = Get-KmcPlanStrike $Run $Step -By $By -To 'riderMount' -Charge $false; Assert-KmcPlanEqual (Get-KmcPlanDie $s.roll.d20) 20 "$Step die"; Assert-KmcPlanEqual (Turn $s.attack)[1] $By "the turn of $Step"; Assert-KmcPlanEqual $s.roll.result $(if ($Negated) { 'Parried' } else { 'Hit' }) "$Step result"; Assert-KmcPlanEqual $s.roll.hit (-not $Negated) "$Step hit"
    $all = @(Get-KmcPlanEvents $Run $Step 'skill'); Assert-KmcPlanEqual $all.Count $Checks "$Step checks"; if ($Checks) { $it = $all[0]; if ($it.by -cne 'rider' -or $it.stat -cne 'SkillMobility' -or $it.passed -ne $Negated -or [int]$it.dc -ne (Get-KmcPlanDie $s.roll.d20) + [int]$s.roll.bonus + 1) { throw "$Step was not checked by the rider's Mobility against the attack." } }
    $lost = [int](Get-KmcPlanState $Run $Step 'riderMount' -Before).hp - [int](Get-KmcPlanState $Run $Step 'riderMount').hp; Assert-KmcPlanTrue (($lost -gt 0) -eq (-not $Negated)) "The dog lost $lost hit points in $Step."
    $debts = @(Get-KmcPlanEvents $Run $Step 'buff+' @{ unit = 'rider' } | Where-Object { [string]$_.buff -clike "${owed}:*" }); Assert-KmcPlanEqual $debts.Count $Checks "$Step debts"; return [pscustomobject]@{ strike = $s; debt = $(if ($debts.Count) { $debts[0] }) }
}
# His next turn: the debt goes at its start, and its swift action with it.
function Paid([string]$Step, $Debt) {
    $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $Debt.instance }); if ($gone.Count -ne 1 -or $gone[0].step -cne $Step -or (Turn $gone[0])[1] -cne 'rider') { throw "The debt was not paid at the start of his turn in $Step." }
    $s = Get-KmcPlanState $Run $Step 'rider'; Assert-KmcPlanEqual @(Owes $s).Count 0 "$Step debts"; Assert-KmcPlanEqual ([double]$s.actions[2]) 6 "$Step swift action"; Assert-KmcPlanEqual ([double]$s.actions[0]) 0 "$Step standard action"
}
Case 'Q09 he holds Mounted Combat and a Will ward, and the hostiles act between two of his turns' {
    $sheet = $Run.actors.rider.sheet; Assert-KmcPlanEqual @($sheet.archetypes).Count 0 'archetypes'; Assert-KmcPlanEqual @($sheet.features | Where-Object { ([string]$_).Split(':')[1] -ceq 'a7d2e94c6f1b4830b5c9e28d17f3a604' }).Count 1 'Mounted Combat'; [void](Assert-KmcPlanWardCast $Run 'ward-will' 'Will' @('rider'))
    $one = (Blow 'hit-checked' 't-one' 1 $true).strike; $two = Get-KmcPlanWard $Run 'litany-owed' 'rider' 'Will' 't-two' 1; $three = Get-KmcPlanWard $Run 'litany-answered' 'rider' 'Will' 't-one' 2; $four = (Blow 'hit-owed' 't-two' 0 $false).strike; foreach ($w in $two,$three) { Assert-KmcPlanEqual $w.agreed $true 'his reaction' }
    Assert-KmcPlanTrue ([double]$two.save.t - [double]$one.attack.t -lt 6 -and [double]$four.attack.t - [double]$three.save.t -lt 6) 'A pair of attacks was not in one round.'; foreach ($between in @($one.attack,$two.save), @($three.save,$four.attack)) { if (@($Run.events | Where-Object { $_.n -gt $between[0].n -and $_.n -lt $between[1].n -and $null -ne (Get-KmcPlanField $_ 'turn') -and @($_.turn)[1] -ceq 'rider' }).Count) { throw 'A turn of his lies between the two.' } }
}
Case 'Q09 a hit on the dog is checked first and negated, and his failed save in the same round keeps its one die and the ward' {
    $first = Blow 'hit-checked' 't-one' 1 $true; $s = Get-KmcPlanWard $Run 'litany-owed' 'rider' 'Will' 't-two' 1; Assert-KmcPlanEqual (@(Owes $s.before | ForEach-Object { $_.instance }) -join ',') ([string]$first.debt.instance) 'the debt at the save'; Assert-KmcPlanEqual $s.save.passed $false 'the save'
}
Case 'Q09 the failed save comes first and the ward answers it, and a hit on the dog in the same round stands without a check' {
    $s = Get-KmcPlanWard $Run 'litany-answered' 'rider' 'Will' 't-one' 2; [void](Blow 'hit-owed' 't-two' 0 $false)
    Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'litany-answered' 'rider') $spent).Count 0 'the round''s own use of Mounted Combat'; Assert-KmcPlanEqual (@(Owes (Get-KmcPlanState $Run 'litany-answered' 'rider') | ForEach-Object { $_.instance }) -join ',') ([string]$s.paid.instance) 'the debt of the ward'
}
Case 'Q09 each answer is paid with the swift action of his next turn, once' { Paid 'rider-two' (Blow 'hit-checked' 't-one' 1 $true).debt; Paid 'rider-three' (Get-KmcPlanWard $Run 'litany-answered' 'rider' 'Will' 't-one' 2).paid; Assert-KmcPlanEqual @($Run.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -clike "${owed}:*" -and $null -eq $_.seconds }).Count 3 'debts in the whole fight' }
Case 'Q09 after a round that owed nothing new the dog is defended again, and a check that fails leaves the hit' { [void](Blow 'hit-again' 't-two' 1 $false) }
