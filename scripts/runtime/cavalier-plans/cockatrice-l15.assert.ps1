param($Run)
# Sprint 05C at level 15, Moment of Triumph in both modes (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md).
$moment = 'CavalierCockatriceTriumphBuff'
function Free([string]$Step) { $before = (Get-KmcPlanState $Run $Step 'rider' -Before).actions; $after = (Get-KmcPlanState $Run $Step 'rider').actions; for ($i = 0; $i -lt 3; $i++) { if ([double]$after[$i] -gt [double]$before[$i]) { throw "$Step cost action $i." } }; Assert-KmcPlanEqual $after[3] $before[3] "$Step opportunities" }
function Uses([string]$Step, [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step 'rider' -Before:$Before) 'CavalierCockatriceTriumphResource' }
function Declared([string]$Step) {
    $all = @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${moment}:*" }); if ($all.Count -ne 1 -or $all[0].unit -cne 'rider' -or [double]$all[0].seconds -gt 6 -or [double]$all[0].seconds -le 0) { throw "$Step did not begin one round." }
    Assert-KmcPlanEqual (Uses $Step -Before) 1 "$Step uses before"; Assert-KmcPlanEqual (Uses $Step) 0 "$Step uses after"; return $all[0]
}
function Confirmed([string]$Step) {
    $s = Get-KmcPlanStrike $Run $Step -Charge $false; $c = Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run $Step 'rider' -Before) 'Charisma'; Assert-KmcPlanEqual $c 4 'Charisma bonus'
    Assert-KmcPlanModifier $s.roll.modifiers $moment $c 'Competence' "The attack roll of $Step"; Assert-KmcPlanModifier $s.weapon.modifiers $moment $c 'Competence' "The damage of $Step"
    Assert-KmcPlanEqual $s.roll.threat $true "$Step threat"; Assert-KmcPlanEqual $s.roll.autoConfirm $true "$Step automatic confirmation"; Assert-KmcPlanEqual $s.roll.confirmed $true "$Step critical"
    if (@(Get-KmcPlanEvents $Run $Step 'die' @{ roll = 'confirm' } | Where-Object { $_.rule -eq $s.roll.id }).Count) { throw "$Step rolled to confirm." }
    Assert-KmcPlanFactor $s ([int]$s.roll.multiplier) $Step; return $s
}
Case 'C05C-3 in real time the moment costs no movement or other action' { Assert-KmcPlanEnded $Run (Declared 'triumph-real') 6 'The moment'; Free 'triumph-real'; Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'triumph-real' 'command' @{ unit = 'rider'; phase = 'act' })[0].action 'Free' 'action' }
Case 'C05C-3 it adds Charisma to attack, damage, saves and armor class' {
    $before = (Get-KmcPlanState $Run 'triumph-real' 'rider' -Before).stats; $after = (Get-KmcPlanState $Run 'triumph-real' 'rider').stats; $ended = (Get-KmcPlanState $Run 'seen-real' 'rider').stats
    foreach ($stat in 'AdditionalAttackBonus','AdditionalDamage','SaveFortitude','SaveReflex','SaveWill','AC','SkillPersuasion') { Assert-KmcPlanEqual ([int]$after.$stat - [int]$before.$stat) 4 "$stat in the moment"; Assert-KmcPlanEqual $ended.$stat $before.$stat "$stat afterwards" }
}
Case 'C05C-3 it confirms his threat without a roll' { [void](Confirmed 'attack-real') }
Case 'C05C-3 a second use is refused and a rest returns it' {
    Assert-KmcPlanEqual (Uses 'triumph-again' -Before) 0 'uses left'; Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'triumph-again').result.acted $false 'the second use'; Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'triumph-again' 'buff+').Count 0 'moments of the refused use'
    Assert-KmcPlanEqual (Uses 'rest' -Before) 0 'uses before the rest'; Assert-KmcPlanEqual (Uses 'rest') 1 'uses after the rest'
}
Case 'C05C-3 in turn-based combat it costs nothing and is gone at his next turn' {
    $given = Declared 'triumph-turns'; Assert-KmcPlanEqual (@(Get-KmcPlanField $given 'turn')[1]) 'rider' 'the turn of the moment'; Free 'triumph-turns'; [void](Confirmed 'attack-turns')
    Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'settle-turns' 'rider') $moment).Count 1 'the moment in the other fighter''s turn'; Assert-KmcPlanRunning (Get-KmcPlanState $Run 'settle-turns' 'rider') $given 'The moment'; Assert-KmcPlanEnded $Run $given 6 'The moment'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'seen-next' 'rider') $moment).Count 0 'the moment in his next turn'
}
Case 'C05C-2 Steal Glory answers in an ally''s turn' {
    $c = Get-KmcPlanStrike $Run 'crit-turns' -By 'main' -Charge $false; Assert-KmcPlanEqual $c.roll.confirmed $true 'the ally''s critical'; $steps = 'crit-turns','answer-turns','settle-turns'
    $answers = @(foreach ($step in $steps) { Get-KmcPlanEvents $Run $step 'attack' | Where-Object { $_.opportunity -and $Run.party -ccontains [string]$_.by } })
    if ($answers.Count -ne 1 -or $answers[0].by -cne 'rider' -or $answers[0].to -cne 't-turns' -or $answers[0].n -le $c.attack.n -or (@($answers[0].turn)[1]) -cne 'main' -or (@($c.attack.turn)[1]) -cne 'main') { throw 'The rider did not answer once in the other fighter''s turn.' }
    Assert-KmcPlanEqual ([int]$c.attack.standing.rider[5] - [int](Get-KmcPlanState $Run 'settle-turns' 'rider').actions[3]) 1 'opportunities spent'
}
