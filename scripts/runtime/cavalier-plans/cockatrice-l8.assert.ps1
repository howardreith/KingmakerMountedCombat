param($Run)
# Sprint 05C at level 8 in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Who threatens the foe is the native test of each
# attack's own moment, recorded with it.
$sole = 'CavalierCockatriceChallengeFeature'; $bragging = 'CavalierCockatriceBraggartFeature'
function Strike([string]$Step, [bool]$Alone) {
    $s = Get-KmcPlanStrike $Run $Step -Charge $false; $others = @($s.attack.threats | Where-Object { $_ -cnotin @('rider','riderMount','t-foe') }); Assert-KmcPlanTrue (@($s.attack.threats) -ccontains 'rider' -and @($s.attack.threats) -ccontains 'riderMount') "The pair did not threaten in $Step."
    Assert-KmcPlanEqual ($others.Count -eq 0) $Alone "$Step without another threat"
    Assert-KmcPlanModifier $s.weapon.modifiers $sole $(if ($Alone) { 1 + [Math]::Floor(8 / 4) } else { 0 }) 'Morale' "The damage of $Step"
    Assert-KmcPlanModifier $s.weapon.modifiers 'CavalierChallengeFeature' 8 'UntypedStackable' "The damage of $Step"; Assert-KmcPlanFactor $s 1 $Step; return $s
}
function Away($Strike) { $at = $Strike.attack.standing; return [Math]::Sqrt([Math]::Pow($at.main[0] - $at.'t-foe'[0], 2) + [Math]::Pow($at.main[1] - $at.'t-foe'[1], 2)) }
function Reactions([string]$Step, [switch]$Before) { return [int](Get-KmcPlanState $Run $Step 'rider' -Before:$Before).actions[3] }
# The critical of one ally, and how often the rider answered from it to the end of the steps that wait for it.
function Critical([string]$Step, [string]$By) { $s = Get-KmcPlanStrike $Run $Step -By $By -Charge $false; Assert-KmcPlanEqual $s.roll.confirmed $true "the critical of $By in $Step"; return $s }
function Answers([string[]]$Steps, $After) {
    $attacks = @(foreach ($step in $Steps) { Get-KmcPlanEvents $Run $step 'attack' @{ by = 'rider'; to = 't-foe' } | Where-Object { $_.opportunity } }); $calls = @(foreach ($step in $Steps) { Get-KmcPlanEvents $Run $step 'aoo' })
    if ($calls.Count -ne $attacks.Count -or @($attacks | Where-Object { $_.n -le $After.attack.n -or [double]$_.t - [double]$After.attack.t -gt 6 }).Count) { throw "The answers to $($Steps[0]) are not one native attack of opportunity each, after the critical." }
    foreach ($a in $attacks) { $orders = @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.unit -ceq 'rider' -and [string]$_.type -ceq 'UnitAttackOfOpportunity' -and $_.step -cin $Steps }); if ($orders.Count -ne $attacks.Count) { throw 'An answer has no native command of its own.' } }
    return $attacks.Count
}
Case 'C05C-1 alone with his own mount the rider has the damage bonus' { $s = Strike 'attack-alone' $true; Assert-KmcPlanEqual ([int]$s.weapon.additional - [int](Strike 'attack-shared' $false).weapon.additional) 3 'the damage over a shared foe' }
Case 'C05C-1 a threatening ally ends it and a near one that does not threaten does not' {
    $with = Strike 'attack-shared' $false; Assert-KmcPlanTrue (@($with.attack.threats) -ccontains 'main') 'The other fighter did not threaten.'; $back = Strike 'attack-again' $true; Assert-KmcPlanEqual ([int]$back.weapon.additional - [int]$with.weapon.additional) 3 'the damage after he stepped back'; $away = Away $back; Assert-KmcPlanTrue ($away -gt 3 -and $away -lt 8) "The other fighter stood $away m away."
}
Case 'C05C-1 the free display demoralizes and gives 2 on melee attacks against that foe' {
    $skill = @(Get-KmcPlanEvents $Run 'display' 'skill' @{ by = 'rider' }); if ($skill.Count -ne 1 -or $skill[0].stat -cne 'CheckIntimidate' -or $skill[0].passed -ne $true -or [string]$skill[0].source -cnotlike 'CavalierCockatriceDisplayAbility:*') { throw 'The display is not one Intimidate check that succeeded.' }
    $given = @(Get-KmcPlanEvents $Run 'display' 'buff+' @{ unit = 't-foe' } | ForEach-Object { ([string]$_.buff).Split(':')[0] } | Sort-Object); if (($given -join ',') -cne 'CavalierCockatriceDemoralizedBuff,Shaken') { throw "The foe took $($given -join ',')." }
    $before = (Get-KmcPlanState $Run 'display' 'rider' -Before).actions; $after = (Get-KmcPlanState $Run 'display' 'rider').actions; Assert-KmcPlanTrue ([double]$after[0] -gt [double]$before[0]) 'It cost no standard action.'
    foreach ($buff in 'Shaken','CavalierCockatriceDemoralizedBuff') { $own = @(Get-KmcPlanEvents $Run 'display' 'buff+' @{ unit = 't-foe' } | Where-Object { [string]$_.buff -clike "${buff}:*" })[0]; Assert-KmcPlanRunning (Get-KmcPlanState $Run 'attack-shaken' 't-foe' -Before) $own $buff }
    $plain = Strike 'attack-again' $true; $s = Strike 'attack-shaken' $true; Assert-KmcPlanModifier $plain.roll.modifiers $bragging 0 '' 'The attack before'; Assert-KmcPlanModifier $s.roll.modifiers $bragging 2 'Morale' 'The attack after'
    Assert-KmcPlanEqual ((Get-KmcPlanBonus $s.roll) - (Get-KmcPlanBonus $plain.roll)) 2 'the attack bonus against the demoralized foe'
}
Case 'C05C-2 an ally''s confirmed critical gives one opportunity attack and spends it' {
    $c = Critical 'crit-first' 'main'; Assert-KmcPlanEqual (Reactions 'round-one') 1 'opportunities before'; Assert-KmcPlanEqual (Answers @('crit-first','answer-first','settle-first') $c) 1 'answers'; Assert-KmcPlanEqual (Reactions 'answer-first') 0 'opportunities after'
}
Case 'C05C-2 without an opportunity left there is none' {
    $c = Critical 'crit-spent' 'owner'; Assert-KmcPlanEqual ([int]$c.attack.standing.rider[5]) 0 'opportunities at the critical'; Assert-KmcPlanTrue (@($c.attack.threats) -ccontains 'rider') 'The rider did not threaten.'; Assert-KmcPlanEqual (Answers @('crit-spent','settle-spent') $c) 0 'answers'
}
Case 'C05C-2 two criticals in one moment give two attacks and spend two' {
    $first = Critical 'crit-both' 'main'; $other = Critical 'crit-both' 'owner'; Assert-KmcPlanTrue ([Math]::Abs([double]$first.attack.t - [double]$other.attack.t) -lt 3) 'The two criticals were not close together.'
    Assert-KmcPlanEqual (Reactions 'round-two') 3 'opportunities before'; Assert-KmcPlanEqual (Answers @('crit-both','answer-both','settle-both') $(if ($first.attack.n -lt $other.attack.n) { $first } else { $other })) 2 'answers'; Assert-KmcPlanEqual (Reactions 'answer-both') 1 'opportunities after'
}
Case 'C05C-2 the answer comes during a running full attack' {
    $steps = 'crit-running','answer-running','settle-running'; $c = Critical 'crit-running' 'main'; Assert-KmcPlanEqual (Answers $steps $c) 1 'answers'
    $answer = @(foreach ($step in $steps) { Get-KmcPlanEvents $Run $step 'attack' @{ by = 'rider' } | Where-Object { $_.opportunity } })[0]; $own = @(foreach ($step in @('running') + $steps) { Get-KmcPlanEvents $Run $step 'attack' @{ by = 'rider'; to = 't-foe' } | Where-Object { -not $_.opportunity } })
    if (@($own | Where-Object { $_.n -lt $answer.n }).Count -eq 0 -or @($own | Where-Object { $_.n -gt $answer.n }).Count -eq 0) { throw 'The rider''s own attacks did not go on around the answer.' }
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'stop-running').result.stopped $true 'the order at its end'
}
Case 'C05C-2 nobody else answers' { if (@($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.opportunity -and $Run.party -ccontains [string]$_.by -and $_.by -cne 'rider' }).Count -or @($Run.events | Where-Object { $_.k -ceq 'aoo' -and $Run.party -ccontains [string]$_.unit -and $_.unit -cne 'rider' }).Count) { throw 'Another party member attacked out of turn.' } }
