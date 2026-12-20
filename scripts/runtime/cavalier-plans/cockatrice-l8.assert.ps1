param($Run)
# Sprint 05C at level 8 in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Who threatens the foe is the native test of each
# attack's own moment, recorded with it.
$sole = 'CavalierCockatriceChallengeFeature'; $bragging = 'CavalierCockatriceBraggartFeature'; $glory = 'CavalierCockatriceStealGloryFeature'
function Strike([string]$Step, [bool]$Alone) {
    $s = Get-KmcPlanStrike $Run $Step -Charge $false; $others = @($s.attack.threats | Where-Object { $_ -cnotin @('rider','riderMount','t-foe') }); Assert-KmcPlanTrue (@($s.attack.threats) -ccontains 'rider' -and @($s.attack.threats) -ccontains 'riderMount') "The pair did not threaten in $Step."
    Assert-KmcPlanEqual ($others.Count -eq 0) $Alone "$Step without another threat"
    Assert-KmcPlanModifier $s.weapon.modifiers $sole $(if ($Alone) { 1 + [Math]::Floor(8 / 4) } else { 0 }) 'Morale' "The damage of $Step"
    Assert-KmcPlanModifier $s.weapon.modifiers 'CavalierChallengeFeature' 8 'UntypedStackable' "The damage of $Step"; Assert-KmcPlanFactor $s 1 $Step; return $s
}
function Away($Strike) { $at = $Strike.attack.standing; return [Math]::Sqrt([Math]::Pow($at.main[0] - $at.'t-foe'[0], 2) + [Math]::Pow($at.main[1] - $at.'t-foe'[1], 2)) }
function Reactions([string]$Step, [switch]$Before) { return [int](Get-KmcPlanState $Run $Step 'rider' -Before:$Before).actions[3] }
# The confirmed critical roll of one ally.
function Critical([string]$Step, [string]$By) { $s = Get-KmcPlanStrike $Run $Step -By $By -Charge $false; Assert-KmcPlanEqual $s.roll.confirmed $true "the critical of $By in $Step"; return $s }
Case 'C05C-1 alone with the mount he rides, or on foot with his mount away, he has the damage bonus, and beside the unridden mount he has not' {
    $s = Strike 'attack-alone' $true; Assert-KmcPlanEqual ([int]$s.weapon.additional - [int](Strike 'attack-shared' $false).weapon.additional) 3 'the damage over a shared foe'
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'down').result.dismounted $true 'dismounted'
    foreach ($row in @('attack-foot','riderMount',0), @('attack-footalone','',3)) {
        $s = Get-KmcPlanStrike $Run $row[0] -Charge $false; $others = @($s.attack.threats | Where-Object { $_ -cnotin @('rider','t-foe') }); Assert-KmcPlanEqual ($others -join ',') $row[1] "$($row[0]) other threats"
        Assert-KmcPlanModifier $s.weapon.modifiers $sole $row[2] 'Morale' "The damage of $($row[0])"; Assert-KmcPlanFactor $s 1 $row[0]
    }
}
Case 'C05C-1 a threatening ally ends it and a near one that does not threaten does not' {
    $with = Strike 'attack-shared' $false; Assert-KmcPlanTrue (@($with.attack.threats) -ccontains 'main') 'The other fighter did not threaten.'; $back = Strike 'attack-again' $true; Assert-KmcPlanEqual ([int]$back.weapon.additional - [int]$with.weapon.additional) 3 'the damage after he stepped back'; $away = Away $back; Assert-KmcPlanTrue ($away -gt 3 -and $away -lt 8) "The other fighter stood $away m away."
}
Case 'C05C-1 he has the Dazzling Display feat and the free display, which gives 2 on melee attacks against the demoralized foe and not against one shaken otherwise' {
    $sheet = $Run.actors.rider.sheet; Assert-KmcPlanEqual @($sheet.features | Where-Object { ([string]$_).Split(':')[1] -ceq 'bcbd674ec70ff6f4894bb5f07b6f4095' }).Count 1 'the Dazzling Display feat'; Assert-KmcPlanEqual @($sheet.abilities | Where-Object { [string]$_ -clike 'CavalierCockatriceDisplayAbility:*' }).Count 1 'the free display'
    $skill = @(Get-KmcPlanEvents $Run 'display' 'skill' @{ by = 'rider' }); if ($skill.Count -ne 1 -or $skill[0].stat -cne 'CheckIntimidate' -or $skill[0].passed -ne $true -or [string]$skill[0].source -cnotlike 'CavalierCockatriceDisplayAbility:*') { throw 'The display is not one Intimidate check that succeeded.' }
    # The game itself shows a marker of its own on whoever becomes shaken by anything: at most one, of his own.
    $took = @(Get-KmcPlanEvents $Run 'display' 'buff+' @{ unit = 't-foe' }); $marker = @($took | Where-Object { (Get-KmcPlanGuid $_.buff) -ceq '54754f00bb628d547a089d7c94ee3c68' })
    if ($marker.Count -gt 1 -or @($marker | Where-Object { $_.caster -cne 't-foe' }).Count) { throw 'The marker of the game for a shaken foe is not his own one.' }
    $given = @($took | Where-Object { $marker -cnotcontains $_ } | ForEach-Object { ([string]$_.buff).Split(':')[0] } | Sort-Object); if (($given -join ',') -cne 'CavalierCockatriceDemoralizedBuff,Shaken') { throw "The foe took $($given -join ',')." }
    $before = (Get-KmcPlanState $Run 'display' 'rider' -Before).actions; $after = (Get-KmcPlanState $Run 'display' 'rider').actions; $act = @(Get-KmcPlanEvents $Run 'display' 'command' @{ unit = 'rider'; phase = 'act' })
    if ([double]$before[0] -ne 0 -or $act.Count -ne 1 -or $act[0].action -cne 'Standard' -or [double]$act[0].paid[0] -le 0 -or [double]$after[0] -le 0) { throw 'It did not cost a standard action of a ready rider.' }
    foreach ($buff in 'Shaken','CavalierCockatriceDemoralizedBuff') { $own = @(Get-KmcPlanEvents $Run 'display' 'buff+' @{ unit = 't-foe' } | Where-Object { [string]$_.buff -clike "${buff}:*" })[0]; Assert-KmcPlanRunning (Get-KmcPlanState $Run 'attack-shaken' 't-foe' -Before) $own $buff }
    $plain = Strike 'attack-again' $true; $s = Strike 'attack-shaken' $true; Assert-KmcPlanModifier $plain.roll.modifiers $bragging 0 '' 'The attack before'; Assert-KmcPlanModifier $s.roll.modifiers $bragging 2 'Morale' 'The attack after'
    Assert-KmcPlanEqual ((Get-KmcPlanBonus $s.roll) - (Get-KmcPlanBonus $plain.roll)) 2 'the attack bonus against the demoralized foe'
    # Shaken, and not by a demoralization: on foot, against his last strike on foot, when the first foe had long recovered.
    $other = Get-KmcPlanStrike $Run 'attack-frightened' -Charge $false; $calm = Get-KmcPlanStrike $Run 'attack-footalone' -Charge $false; Assert-KmcPlanModifier $calm.roll.modifiers $bragging 0 '' 'The last strike at the first foe'; $foe = Get-KmcPlanState $Run 'attack-frightened' 't-other' -Before; Assert-KmcPlanTrue (@($foe.conditions) -ccontains 'Shaken') 'The other foe was not shaken.'
    Assert-KmcPlanEqual @(Get-KmcPlanBuffs $foe 'CavalierCockatriceDemoralizedBuff').Count 0 'demoralizations of the other foe'; Assert-KmcPlanModifier $other.roll.modifiers $bragging 0 '' 'The attack on a foe shaken otherwise'; Assert-KmcPlanEqual ((Get-KmcPlanBonus $other.roll) - (Get-KmcPlanBonus $calm.roll)) 0 'the attack bonus against it'
}
Case 'C05C-2 an ally''s confirmed critical gives one opportunity attack and spends it' {
    $all = @(Get-KmcPlanAnswers $Run 'rider' $glory (Critical 'crit-first' 'main').roll); Assert-KmcPlanEqual $all.Count 1 'answers'; Assert-KmcPlanEqual (Reactions 'round-one') 1 'opportunities before'; Assert-KmcPlanEqual $all[0].left 1 'opportunities at the answer'; Assert-KmcPlanEqual (Reactions 'answer-first') 0 'opportunities after'
}
Case 'C05C-2 without an opportunity left there is none' {
    $c = Critical 'crit-spent' 'owner'; Assert-KmcPlanEqual ([int]$c.attack.standing.rider[5]) 0 'opportunities at the critical'; Assert-KmcPlanTrue (@($c.attack.threats) -ccontains 'rider') 'The rider did not threaten.'
    # A request that waits is given up three seconds after the critical.
    Assert-KmcPlanEqual @(Get-KmcPlanAnswers $Run 'rider' $glory $c.roll).Count 0 'answers'; Assert-KmcPlanTrue ([double](Get-KmcPlanRow $Run 'settle-spent').done.t - [double]$c.attack.t -gt 3) 'The wait was shorter than a waiting request.'
}
Case 'C05C-2 two criticals close together are each answered once and spend two' {
    $first = Critical 'crit-both' 'main'; $other = Critical 'crit-both' 'owner'; Assert-KmcPlanTrue ([Math]::Abs([double]$first.attack.t - [double]$other.attack.t) -lt 3) 'The two criticals were not close together.'; Assert-KmcPlanEqual (Reactions 'round-two') 3 'opportunities before'
    $left = @(foreach ($c in $first,$other) { $all = @(Get-KmcPlanAnswers $Run 'rider' $glory $c.roll); Assert-KmcPlanEqual $all.Count 1 "answers to $($c.attack.by)"; $all[0].left })
    Assert-KmcPlanEqual ((@($left | Sort-Object) -join ',')) '2,3' 'opportunities at the two answers'; Assert-KmcPlanEqual (Reactions 'answer-both') 1 'opportunities after'
}
Case 'C05C-2 the answer to an ally''s critical comes between two swings of one held full attack' {
    $c = Critical 'crit-running' 'main'; $all = @(Get-KmcPlanAnswers $Run 'rider' $glory $c.roll); Assert-KmcPlanEqual $all.Count 1 'answers'; $answer = $all[0]
    $spent = [int](Get-KmcPlanState $Run 'answer-running' 'rider').actions[3]; Assert-KmcPlanEqual $spent ($answer.left - 1) 'opportunities after'
    # The held order's own command, swinging before the critical and again after the answer.
    $own = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.by -ceq 'rider' -and -not $_.opportunity }); $before = @($own | Where-Object { $_.n -lt $c.attack.n } | Select-Object -Last 1); $after = @($own | Where-Object { $_.n -gt $answer.strike.n } | Select-Object -First 1)
    if ($before.Count -ne 1 -or $after.Count -ne 1 -or $before[0].order -eq 0 -or $before[0].order -ne $after[0].order -or $before[0].full -ne $true -or $after[0].full -ne $true -or $after[0].number -ne $before[0].number + 1 -or $before[0].to -cne 't-foe' -or $after[0].to -cne 't-foe') { throw 'The answer did not come between two swings of one full attack.' }
    if ($before[0].step -cnotin @('running','crit-running') -or $after[0].step -cnotin @('crit-running','answer-running','settle-running')) { throw 'The full attack is not the held one.' }
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'stop-running').result.stopped $true 'the order at its end'
}
Case 'C05C-2 the rider has no other opportunity attack in the whole run and nobody else of the party has one' {
    $due = @(@('crit-first','main'), @('crit-both','main'), @('crit-both','owner'), @('crit-running','main') | ForEach-Object { (Critical $_[0] $_[1]).roll.id })
    $strikes = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.opportunity -and $Run.party -ccontains [string]$_.by }); $acts = @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.type -ceq 'UnitAttackOfOpportunity' -and $Run.party -ccontains [string]$_.unit }); $asked = @($Run.events | Where-Object { $_.k -ceq 'aoo' -and $Run.party -ccontains [string]$_.unit })
    if ($strikes.Count -ne 4 -or $acts.Count -ne 4 -or $asked.Count -ne 4 -or @(@($strikes | ForEach-Object { $_.by }) + @(@($acts) + @($asked) | ForEach-Object { $_.unit }) | Where-Object { $_ -cne 'rider' }).Count) { throw "The party made $($strikes.Count) opportunity attacks, not the rider's four." }
    if ((@($acts | ForEach-Object { $_.cause } | Sort-Object) -join ',') -cne (@($due | Sort-Object) -join ',')) { throw 'An opportunity attack answers something else.' }
}
