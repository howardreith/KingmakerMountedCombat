param($Run)
# Two Gendarmes in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md): the Sword's charge damage under Transfixing Charge (Q05) and the Cockatrice's answers
# to critical hits (Q07). Terms come from the levels and statistics of the run; what causes an opportunity attack is the product's own record of it.
$glory = 'CavalierCockatriceStealGloryFeature'; $sole = 'CavalierCockatriceChallengeFeature'
function Critical([string]$Step, [string]$By, [switch]$Opportunity) { $s = Get-KmcPlanStrike $Run $Step -By $By -Charge $false -Opportunity:$Opportunity; Assert-KmcPlanEqual $s.roll.confirmed $true "the critical of $By in $Step"; return $s }
function Left([string]$Step, [switch]$Before) { return [int](Get-KmcPlanState $Run $Step 'second' -Before:$Before).actions[3] }
function Own([string[]]$Steps, [string]$Kind) { return @(foreach ($step in $Steps) { Get-KmcPlanEvents $Run $step $Kind | Where-Object { $(if ($Kind -ceq 'attack') { $_.by -ceq 'second' -and $_.opportunity } else { $_.unit -ceq 'second' }) } }) }
# A charge of the Sword Gendarme: the mount's Strength modifier joins the weapon damage once, before the multiplier.
function Charge([string]$Step, [int]$Factor, [bool]$Confirmed, [string]$Weapon) {
    $s = Get-KmcPlanStrike $Run $Step; $m = Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run $Step 'riderMount' -Before) 'Strength'; Assert-KmcPlanTrue ($m -gt 0) 'The mount adds nothing to show.'; Assert-KmcPlanTrue ([string]$s.weapon.weapon -clike "*${Weapon}*") "The weapon of $Step is no $Weapon."
    Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"; Assert-KmcPlanEqual $s.roll.confirmed $Confirmed "$Step critical"; Assert-KmcPlanFactor $s $Factor $Step -Added $m -Extra ([int]$Confirmed); return $s
}
Case 'C12 both hires are Gendarmes of their orders, without Tactician, the one of 20 with Transfixing Charge' {
    foreach ($row in @('rider','Sword',1), @('second','Cockatrice',0)) {
        $sheet = $Run.actors.($row[0]).sheet; Assert-KmcPlanEqual (@($sheet.archetypes | ForEach-Object { Get-KmcPlanGuid $_ }) -join ',') '25d03c8015ffc2c5485ec5a7251a176b' "$($row[0]) archetype"; Assert-KmcPlanEqual (@($sheet.orders) -join ',') $row[1] "$($row[0]) order"
        if (@(@($sheet.features) + @($sheet.abilities) + @($sheet.resources) | Where-Object { [string]$_ -clike 'Cavalier*Tactician*' -or [string]$_ -clike 'CavalierSupremeCharge*' }).Count) { throw "$($row[0]) holds a feature of the base path." }
        Assert-KmcPlanEqual @($sheet.features | Where-Object { [string]$_ -clike 'CavalierTransfixingChargeFeature:*' }).Count $row[2] "$($row[0]) capstone"
    }
}
Case 'Q05 a confirmed critical charge on his mark multiplies weapon, challenge and the mount''s Strength together by 4 and rolls the weapon dice once more' {
    $s = Charge 'charge-sword' 4 $true 'Longsword'; Assert-KmcPlanEqual $s.roll.multiplier 2 'weapon multiplier'; Assert-KmcPlanModifier $s.weapon.modifiers 'CavalierChallengeFeature' 20 'UntypedStackable' 'The charge damage'; Assert-KmcPlanModifier $s.roll.modifiers 'CavalierSwordChallengeFeature' 6 'Morale' 'The charge roll'
}
Case 'Q05 a longspear hit multiplies by 4 with the mount''s Strength in it and no more dice, and neither charge stuns or asks for a save' {
    $s = Charge 'charge-spear' 4 $false 'Longspear'; Assert-KmcPlanEqual $s.roll.multiplier 3 'weapon multiplier'
    foreach ($step in 'charge-sword','charge-spear') { if (@(Get-KmcPlanEvents $Run $step 'save').Count -or @(Get-KmcPlanEvents $Run $step 'cond' | Where-Object { $_.condition -cin @('Stunned','Staggered') }).Count -or @(@($Run.steps | Where-Object { $_.id -ceq $step })[0].after | Where-Object { @($_.conditions | Where-Object { $_ -cin @('Stunned','Staggered') }).Count }).Count) { throw "$step stunned, staggered or asked for a save." } }
}
Case 'Q07 the Gendarme of the Cockatrice adds 8 of the challenge and 3 of the only threat to his damage' {
    $s = Get-KmcPlanStrike $Run 'second-alone' -By 'second' -Charge $false; $o = Get-KmcPlanStrike $Run 'second-before' -By 'second' -Charge $false; Assert-KmcPlanEqual (@($s.attack.threats) -join ',') 'second' 'who threatens the mark'
    foreach ($row in @($s,8,3), @($o,0,0)) { Assert-KmcPlanEqual $row[0].roll.hit $true 'the hit'; Assert-KmcPlanModifier $row[0].weapon.modifiers 'CavalierChallengeFeature' $row[1] 'UntypedStackable' "The damage of $($row[0].step.id)"; Assert-KmcPlanModifier $row[0].weapon.modifiers $sole $row[2] 'Morale' "The damage of $($row[0].step.id)"; Assert-KmcPlanFactor $row[0] 1 $row[0].step.id }
    Assert-KmcPlanEqual ([int]$s.weapon.additional - [int]$o.weapon.additional) 11 'the damage over the blow before the challenge'
}
Case 'Q07 his own critical hit on an opportunity attack gives him no second one, with opportunities left' {
    $c = Critical 'crit-own' 'second' -Opportunity; $steps = 'crit-own','settle-own'; Assert-KmcPlanTrue ([double](Get-KmcPlanRow $Run 'settle-own').done.t - [double]$c.attack.t -gt 3) 'The wait was shorter than a waiting request.'; Assert-KmcPlanEqual @(Own $steps 'attack').Count 1 'his opportunity attacks'; Assert-KmcPlanEqual @(Own $steps 'aoo').Count 1 'requests for him'
    Assert-KmcPlanEqual @(Get-KmcPlanAnswers $Run 'second' $glory $c.roll).Count 0 'answers to himself'; Assert-KmcPlanEqual (Left 'crit-own' -Before) 3 'opportunities before'; Assert-KmcPlanEqual (Left 'crit-own') 2 'opportunities after'
}
Case 'Q07 an ally''s critical hit on a foe immune to opportunity attacks gives him none and costs nothing' {
    $c = Critical 'crit-immune' 'main'; $steps = 'crit-immune','settle-immune'; $foe = Get-KmcPlanState $Run 'crit-immune' 't-foe' -Before; Assert-KmcPlanTrue (@($foe.conditions) -ccontains 'ImmuneToAttackOfOpportunity') 'The foe was not immune.'; Assert-KmcPlanTrue (@($c.attack.threats) -ccontains 'second') 'He did not threaten the foe.'
    Assert-KmcPlanTrue ([int]$c.attack.standing.second[5] -gt 0) 'He had no opportunity left at the critical.'; Assert-KmcPlanTrue ([double](Get-KmcPlanRow $Run 'settle-immune').done.t - [double]$c.attack.t -gt 3) 'The wait was shorter than a waiting request.'
    Assert-KmcPlanEqual (@(Own $steps 'attack').Count + @(Own $steps 'aoo').Count) 0 'his opportunity attacks and requests'; Assert-KmcPlanTrue ((Left 'settle-immune') -ge [int]$c.attack.standing.second[5]) 'It cost him an opportunity.'
}
Case 'Q07 with Outflank on both the ally''s critical hit gives him one opportunity attack, Steal Glory''s, and spends one' {
    $c = Critical 'crit-both' 'main'; $steps = 'crit-both','answer','settle-both'; Assert-KmcPlanTrue (@($c.attack.threats) -ccontains 'second') 'He did not threaten the foe.'; $foe = Get-KmcPlanState $Run 'crit-both' 't-foe' -Before; Assert-KmcPlanEqual @($foe.conditions | Where-Object { $_ -ceq 'ImmuneToAttackOfOpportunity' }).Count 0 'the immunity'
    $all = @(Get-KmcPlanAnswers $Run 'second' $glory $c.roll); Assert-KmcPlanEqual $all.Count 1 'answers'; Assert-KmcPlanEqual @(Own $steps 'attack').Count 1 'his opportunity attacks'; Assert-KmcPlanEqual @(Own $steps 'aoo').Count 1 'requests for him'
    Assert-KmcPlanEqual $all[0].left 3 'opportunities at the answer'; Assert-KmcPlanEqual (Left 'answer') 2 'opportunities after it'; foreach ($unit in 'second','main') { Assert-KmcPlanEqual (Get-KmcPlanRow $Run "outflank-$unit").result.injected $true "Outflank of $unit" }
}
