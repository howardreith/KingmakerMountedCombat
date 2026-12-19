param($Run)
# Q03 and the turn-based half of Q08 (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Whose mark costs the target armor class is read from the record of
# each attack: the marks that were on it, who threatened it by the native test, and who had fallen by then.
$mark = 'CavalierChallengeBuff'; $pool = 'CavalierChallengeResource'; $wrath = 'CavalierShroudChallengeFeature'; $stand = 'CavalierShroudStandFeature'
function Marks($State) { return @(Get-KmcPlanBuffs $State $mark) }
function Uses([string]$Step, [string]$Unit, [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step $Unit -Before:$Before) $pool }
function Turn($Event) { $turn = @(Get-KmcPlanField $Event 'turn'); if ($turn.Count -ne 3) { throw "Event $($Event.n) was not in turn-based combat." }; return [string]$turn[1] }
function Given([string]$Step, [string]$By, [string]$Foe) {
    $all = @(Get-KmcPlanEvents $Run $Step 'buff+' @{ unit = $Foe } | Where-Object { [string]$_.buff -clike "${mark}:*" }); if ($all.Count -ne 1 -or $all[0].caster -cne $By -or $null -ne $all[0].seconds) { throw "$Step did not put one lasting mark of $By on $Foe." }
    $row = Get-KmcPlanRow $Run $Step; Assert-KmcPlanEqual $row.result.action 'Swift' "$Step action"; $before = Get-KmcPlanState $Run $Step $By -Before; $after = Get-KmcPlanState $Run $Step $By
    if ([double]$before.actions[2] -ne 0 -or [double]$after.actions[2] -le 0 -or [double]$after.actions[0] -gt [double]$before.actions[0]) { throw "$Step did not cost the swift action alone." }
    Assert-KmcPlanEqual (Uses $Step $By -Before) 4 "$Step uses before"; Assert-KmcPlanEqual (Uses $Step $By) 3 "$Step uses after"; return $all[0]
}
# One hit: the Challenge damage of the attacker's own mark or none, and 2 less armor class exactly while a standing caster other than the attacker threatens.
function Hit([string]$Step, [string]$By, [string]$Foe, [int]$Damage, [string[]]$Holders, [string[]]$Near, [int]$Resisted = 0) {
    $s = Get-KmcPlanStrike $Run $Step -By $By -To $Foe -Charge $false; Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"; Assert-KmcPlanEqual $s.roll.flatFooted $false "$Step flat-footed"; $state = Get-KmcPlanState $Run $Step $Foe -Before
    Assert-KmcPlanEqual (@(Marks $state | ForEach-Object { [string]$_.caster } | Sort-Object) -join ',') (@($Holders | Sort-Object) -join ',') "$Step marks on $Foe"
    $up = { param($unit) $life = @($Run.events | Where-Object { $_.k -ceq 'life' -and $_.unit -ceq $unit -and $_.n -lt $s.attack.n } | Select-Object -Last 1); $life.Count -eq 0 -or $life[0].state -ceq 'Conscious' }
    $due = @($Holders | Where-Object { $_ -cne $By -and @($s.attack.threats) -ccontains $_ -and (& $up $_) } | Sort-Object); Assert-KmcPlanEqual ($due -join ',') (@($Near | Sort-Object) -join ',') "$Step standing casters who threaten $Foe"
    $rows = @($s.roll.acSources | Where-Object { [string]$_.s -clike "${mark}:*" }); if ($rows.Count -ne [int]($due.Count -gt 0) -or @($rows | Where-Object { $_.v -ne -2 }).Count) { throw "$Step met $($rows.Count) penalties of the marks with $($due.Count) casters near." }
    Assert-KmcPlanEqual ([int]$s.roll.ac - [int]$state.stats.AC) $(if ($due.Count) { -2 } else { 0 }) "$Step armor class over the foe's own"
    Assert-KmcPlanModifier $s.weapon.modifiers 'CavalierChallengeFeature' $Damage 'UntypedStackable' "The damage of $Step"
    if ($s.chunks.Count -ne 1) { throw "$Step is not one damage." }; Assert-KmcPlanFactor $s 1 $Step -Reduction ([Math]::Min($Resisted, [int]$s.chunks[0].before)); return $s
}
function Adds($Late, $Early, [int]$Amount) { Assert-KmcPlanEqual ([int]$Late.weapon.additional - [int]$Early.weapon.additional) $Amount "the damage of $($Late.step.id) over $($Early.step.id)" }
Case 'Q03 two riders mark one foe, each with his own mark, one daily use and one swift action' {
    $one = Given 'mark' 'rider' 't-foe'; $two = Given 'mark-second' 'second' 't-foe'; Assert-KmcPlanTrue ($one.instance -ne $two.instance) 'The two marks are one buff.'
    foreach ($step in 'mount','mount-second') { Assert-KmcPlanTrue ($null -ne (Get-KmcPlanRow $Run $step).result.pair) "$step made no pair." }; Assert-KmcPlanEqual @($Run.steps | Where-Object { $_.do -ceq 'dismount' -and $_.events -lt $two.n }).Count 0 'dismounts before the marks'
    $seen = @(Marks (Get-KmcPlanState $Run 'marked' 't-foe')); Assert-KmcPlanEqual (@($seen | ForEach-Object { "$($_.caster):$($_.instance)" } | Sort-Object) -join ',') ("rider:$($one.instance),second:$($two.instance)") 'marks on the foe'
    foreach ($unit in 'rider','second') { Assert-KmcPlanEqual (Uses 'marked' $unit) 3 "uses of $unit" }
}
Case 'Q03 each adds 12 damage against the shared mark and neither has anything of the other''s' {
    Adds (Hit 'rider-both' 'rider' 't-foe' 12 @('rider','second') @('second')) (Hit 'rider-before' 'rider' 't-foe' 0 @() @()) 12; Adds (Hit 'second-both' 'second' 't-foe' 12 @('rider','second') @('rider')) (Hit 'second-before' 'second' 't-foe' 0 @() @()) 12
}
Case 'Q03 with both marks and both casters near, a third attacker meets one penalty of 2, and before the challenges none' { $s = Hit 'main-before' 'main' 't-foe' 0 @() @(); foreach ($unit in 'rider','second') { if (@($s.attack.threats) -cnotcontains $unit) { throw "$unit did not threaten the foe before the challenges." } }; Adds (Hit 'main-both' 'main' 't-foe' 0 @('rider','second') @('rider','second')) $s 0 }
Case 'Q03 on foot his mark and its damage stay, and his own mount has none of it' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'down-second').result.dismounted $true 'on foot'; Adds (Hit 'second-foot' 'second' 't-foe' 12 @('rider','second') @('rider')) (Hit 'second-before' 'second' 't-foe' 0 @() @()) 12; [void](Hit 'horse-second' 'secondMount' 't-foe' 0 @('rider','second') @('rider','second'))
}
Case 'Q03 the penalty follows threat: the caster on foot keeps it alone, with him fallen and the other out of reach it is gone, and it returns with the other''s return' {
    $both = @('rider','second'); [void](Hit 'main-away' 'main' 't-foe' 0 $both @('second')); [void](Hit 'main-fallen' 'main' 't-foe' 0 $both @()); Adds (Hit 'rider-back' 'rider' 't-foe' 12 $both @()) (Hit 'rider-before' 'rider' 't-foe' 0 @() @()) 12; [void](Hit 'main-back' 'main' 't-foe' 0 $both @('rider'))
}
Case 'Q03 the fallen caster''s mark stays to the end of the fight and no use came back with the fall' {
    $fell = @(Get-KmcPlanEvents $Run 'fall-second' 'life' @{ unit = 'second' }) + @(Get-KmcPlanEvents $Run 'fallen' 'life' @{ unit = 'second' }); if ($fell.Count -ne 1 -or $fell[0].state -cne 'Unconscious') { throw 'The second caster did not fall once, unconscious.' }
    $given = Given 'mark-second' 'second' 't-foe'; foreach ($state in (Get-KmcPlanState $Run 'main-fallen' 't-foe'), (Get-KmcPlanState $Run 'fight-end' 't-foe')) { Assert-KmcPlanEqual @(Marks $state | Where-Object { $_.instance -eq $given.instance -and $_.caster -ceq 'second' }).Count 1 'the fallen caster''s mark' }
    foreach ($unit in 'rider','second') { Assert-KmcPlanEqual (Uses 'fight-end' $unit) 3 "uses of $unit" }
}
Case 'Q03 after the fight and a rest the uses are full and no bonus or penalty of the old marks is left' {
    foreach ($unit in 'rider','second') { $s = Get-KmcPlanState $Run 'rested' $unit; Assert-KmcPlanEqual $s.combat $false "$unit in combat"; Assert-KmcPlanEqual (Get-KmcPlanPool $s $pool) 4 "uses of $unit" }
    $s = Hit 'main-fresh' 'main' 't-dead' 0 @() @() 10; Assert-KmcPlanTrue (@($s.attack.threats) -ccontains 'second') 'The second caster did not threaten the new foe.'; [void](Hit 'rider-fresh' 'rider' 't-dead' 0 @() @() 10)
}
Case 'Q03 in turn-based combat both mark one foe in their own turns, with one penalty for the third attacker and for each of the two' {
    $both = @('rider','second'); foreach ($row in @('mark-turns','rider'), @('mark-second-turns','second')) {
        $given = @(Get-KmcPlanEvents $Run $row[0] 'buff+' @{ unit = 't-dead'; caster = $row[1] } | Where-Object { [string]$_.buff -clike "${mark}:*" }); Assert-KmcPlanEqual $given.Count 1 "marks of $($row[0])"; Assert-KmcPlanEqual (Turn $given[0]) $row[1] "the turn of $($row[0])"
        Assert-KmcPlanEqual ((Uses $row[0] $row[1] -Before) - (Uses $row[0] $row[1])) 1 "uses spent by $($row[0])"; Assert-KmcPlanEqual ([double](Get-KmcPlanState $Run $row[0] $row[1]).actions[2]) 6 "the swift action of $($row[0])"
    }
    Assert-KmcPlanEqual (Turn (Hit 'main-marked' 'main' 't-dead' 0 $both $both 10).attack) 'main' 'the turn of the third attacker'; Assert-KmcPlanEqual (Turn (Hit 'second-marked' 'second' 't-dead' 12 $both @('rider') 10).attack) 'second' 'the turn of the second'; Assert-KmcPlanEqual (Turn (Hit 'rider-marked' 'rider' 't-dead' 15 $both @('second')).attack) 'rider' 'the turn of the rider'
}
Case 'Q08 in turn-based combat the Shroud cavalier has his attack bonus, his deflection and no damage reduction against him with the mark, and nothing of it before' {
    $t = (Get-KmcPlanRow $Run 'spawn-dead').result.target; Assert-KmcPlanEqual $t.undead $true 'undead'; Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'level-15').result.sheet.level 15 'level'; $old = Hit 'rider-fresh' 'rider' 't-dead' 0 @() @() 10; $new = Hit 'rider-marked' 'rider' 't-dead' 15 @('rider','second') @('second')
    Assert-KmcPlanModifier $old.roll.modifiers $wrath 0 '' 'The attack before the mark'; Assert-KmcPlanModifier $new.roll.modifiers $wrath 4 'Morale' 'The attack on the mark'; Assert-KmcPlanEqual ((Get-KmcPlanBonus $new.roll) - (Get-KmcPlanBonus $old.roll)) 4 'the attack bonus over the one before the mark'; Adds $new $old 15
    $hit = Get-KmcPlanStrike $Run 'dead-hits' -By 't-dead' -To 'rider' -Charge $false; $own = Get-KmcPlanState $Run 'dead-hits' 'rider' -Before; Assert-KmcPlanEqual (Get-KmcPlanAbilityBonus $own 'Charisma') 4 'Charisma bonus'; Assert-KmcPlanEqual $hit.roll.flatFooted $false 'flat-footed'
    Assert-KmcPlanModifier $hit.roll.acModifiers 'CavalierShroudShieldFeature' 4 'Deflection' 'The armor class against the mark'; Assert-KmcPlanEqual ([int]$hit.roll.ac - [int]$own.stats.AC) 4 'the armor class over his own'
}
Case 'Q08 in the undead''s turn its hit on him gives him one opportunity attack, and the challenge''s higher morale bonus covers the 2 on its roll' {
    $hit = Get-KmcPlanStrike $Run 'dead-hits' -By 't-dead' -To 'rider' -Charge $false; Assert-KmcPlanEqual $hit.roll.hit $true 'the hit'; Assert-KmcPlanEqual (Turn $hit.attack) 't-dead' 'the turn of the hit'; $all = @(Get-KmcPlanAnswers $Run 'rider' $stand $hit.roll -Against 't-dead'); Assert-KmcPlanEqual $all.Count 1 'answers'
    Assert-KmcPlanEqual (Turn $all[0].strike) 't-dead' 'the turn of the answer'; $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $all[0].strike.roll }); Assert-KmcPlanEqual $roll.Count 1 'rolls of the answer'
    foreach ($row in @($stand, 2), @($wrath, 4)) { Assert-KmcPlanEqual (@($roll[0].modifiers | Where-Object { [string]$_.s -clike "$($row[0]):*" } | ForEach-Object { "$($_.v) $($_.d)" }) -join ',') "$($row[1]) Morale" "$($row[0]) on the answer" }
    Assert-KmcPlanEqual (Get-KmcPlanBonus $roll[0]) (Get-KmcPlanBonus (Get-KmcPlanStrike $Run 'rider-marked' -Charge $false).roll) 'the attack bonus of the answer'; Assert-KmcPlanEqual $all[0].left 1 'opportunities at the answer'; Assert-KmcPlanEqual ([int](Get-KmcPlanState $Run 'settled' 'rider').actions[3]) 0 'opportunities after it'
}
