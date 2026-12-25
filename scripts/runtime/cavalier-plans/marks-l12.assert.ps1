param($Run)
# Q03 and the turn-based half of Q08 (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Whose mark costs the target armor class is read from the record of
# each attack: the marks that were on it, who threatened it by the native test, and who had fallen by then.
$mark = 'CavalierChallengeBuff'; $pool = 'CavalierChallengeResource'; $wrath = 'CavalierShroudChallengeFeature'; $stand = 'CavalierShroudStandFeature'; $riding = 'CavalierSwordChallengeFeature'; $shield = 'CavalierShroudShieldFeature'
function Marks($State) { return @(Get-KmcPlanBuffs $State $mark) }
function Uses([string]$Step, [string]$Unit, [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step $Unit -Before:$Before) $pool }
function Turn($Event) { $turn = @(Get-KmcPlanField $Event 'turn'); if ($turn.Count -ne 3) { throw "Event $($Event.n) was not in turn-based combat." }; return [string]$turn[1] }
function Given([string]$Step, [string]$By, [string]$Foe) {
    $all = @(Get-KmcPlanEvents $Run $Step 'buff+' @{ unit = $Foe } | Where-Object { [string]$_.buff -clike "${mark}:*" }); if ($all.Count -ne 1 -or $all[0].caster -cne $By -or $null -ne $all[0].seconds) { throw "$Step did not put one lasting mark of $By on $Foe." }
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run $Step).result.action 'Swift' "$Step action"; Assert-KmcPlanCost $Run $Step $By 2
    Assert-KmcPlanEqual (Uses $Step $By -Before) 4 "$Step uses before"; Assert-KmcPlanEqual (Uses $Step $By) 3 "$Step uses after"; return $all[0]
}
# One hit: the Challenge damage of the attacker's own mark or none, and 2 less armor class exactly while a standing caster other than the attacker threatens.
# Resisted: what damage reduction took, or -1 where that is not the matter.
function Hit([string]$Step, [string]$By, [string]$Foe, [int]$Damage, [string[]]$Holders, [string[]]$Near, [int]$Resisted = 0) {
    $s = Get-KmcPlanStrike $Run $Step -By $By -To $Foe -Charge $false; Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"; Assert-KmcPlanEqual $s.roll.flatFooted $false "$Step flat-footed"; $state = Get-KmcPlanState $Run $Step $Foe -Before
    Assert-KmcPlanEqual (@(Marks $state | ForEach-Object { [string]$_.caster } | Sort-Object) -join ',') (@($Holders | Sort-Object) -join ',') "$Step marks on $Foe"
    $up = { param($unit) $life = @($Run.events | Where-Object { $_.k -ceq 'life' -and $_.unit -ceq $unit -and $_.n -lt $s.attack.n } | Select-Object -Last 1); $life.Count -eq 0 -or $life[0].state -ceq 'Conscious' }
    $due = @($Holders | Where-Object { $_ -cne $By -and @($s.attack.threats) -ccontains $_ -and (& $up $_) } | Sort-Object); Assert-KmcPlanEqual ($due -join ',') (@($Near | Sort-Object) -join ',') "$Step standing casters who threaten $Foe"
    $rows = @($s.roll.acSources | Where-Object { [string]$_.s -clike "${mark}:*" }); if ($rows.Count -ne [int]($due.Count -gt 0) -or @($rows | Where-Object { $_.v -ne -2 }).Count) { throw "$Step met $($rows.Count) penalties of the marks with $($due.Count) casters near." }
    $expected = if ($due.Count) { -2 } else { 0 }
    if ($Step -ceq 'horse-fresh') {
        # The unmarked control can have partial soft cover. Account for the exact
        # source on this roll only. The marked strike still requires its full penalty.
        $sources = $s.roll.acSources
        if ($By -cne 'secondMount' -or $Foe -cne 't-dead' -or $Holders.Count -or $due.Count -or
            $sources -isnot [array] -or $sources.Count -gt 1 -or
            !(Test-KmcPlanInteger $s.roll.ac) -or !(Test-KmcPlanInteger $state.stats.AC)) { throw 'Invalid horse-fresh control.' }
        if ($sources.Count -eq 1) {
            $cover = $sources[0]
            if ($cover -isnot [pscustomobject] -or $cover.s -isnot [string] -or
                $cover.s -cne 'PartialSoftCoverFact:7e1f43698239476ba573054aa200bd94' -or
                !(Test-KmcPlanInteger $cover.v) -or $cover.v -ne 2) { throw 'Invalid horse-fresh cover.' }
            $expected = 2
        }
    }
    Assert-KmcPlanEqual ([int]$s.roll.ac - [int]$state.stats.AC) $expected "$Step armor class over the foe's own"
    Assert-KmcPlanModifier $s.weapon.modifiers 'CavalierChallengeFeature' $Damage 'UntypedStackable' "The damage of $Step"
    if ($s.chunks.Count -ne 1) { throw "$Step is not one damage." }; Assert-KmcPlanFactor $s 1 $Step -Reduction $(if ($Resisted -lt 0) { [int]$s.chunks[0].reduction } else { [Math]::Min($Resisted, [int]$s.chunks[0].before) }); return $s
}
# The whole attack bonus, beside native flanking, over another strike of the same unit and weapon, and what of it is the Sword's riding bonus.
function Blow($Late, $Early, [int]$Amount, [int]$Own) { Assert-KmcPlanEqual ((Get-KmcPlanBonus $Late.roll) - (Get-KmcPlanBonus $Early.roll)) $Amount "the attack bonus of $($Late.step.id) over $($Early.step.id)"; Assert-KmcPlanModifier $Late.roll.modifiers $riding $Own 'Morale' "The attack roll of $($Late.step.id)" }
function Adds($Late, $Early, [int]$Amount) { Assert-KmcPlanEqual ([int]$Late.weapon.additional - [int]$Early.weapon.additional) $Amount "the damage of $($Late.step.id) over $($Early.step.id)" }
Case 'Q03 two riders, each on his own horse, mark one foe, each with his own mark, one daily use and the swift action alone' {
    $one = Given 'mark' 'rider' 't-foe'; $two = Given 'mark-second' 'second' 't-foe'; Assert-KmcPlanTrue ($one.instance -ne $two.instance) 'The two marks are one buff.'
    foreach ($row in @('mount','rider'), @('mount-second','second')) { $pair = (Get-KmcPlanRow $Run $row[0]).result.pair; Assert-KmcPlanEqual $pair.rider $Run.units.($row[1]).id "the rider of $($row[0])"; Assert-KmcPlanEqual $pair.mount $Run.units.($row[1] + 'Mount').id "the horse of $($row[0])" }
    Assert-KmcPlanEqual @($Run.steps | Where-Object { $_.do -ceq 'dismount' -and $_.events -lt $two.n }).Count 0 'dismounts before the marks'
    $seen = @(Marks (Get-KmcPlanState $Run 'marked' 't-foe')); Assert-KmcPlanEqual (@($seen | ForEach-Object { "$($_.caster):$($_.instance)" } | Sort-Object) -join ',') ("rider:$($one.instance),second:$($two.instance)") 'marks on the foe'
    foreach ($unit in 'rider','second') { Assert-KmcPlanEqual (Uses 'marked' $unit) 3 "uses of $unit" }
}
Case 'Q03 each adds 12 damage against the shared mark, the Sword''s rider 4 to his attacks, and neither has anything of the other''s' {
    $r0 = Hit 'rider-before' 'rider' 't-foe' 0 @() @(); $s0 = Hit 'second-before' 'second' 't-foe' 0 @() @(); $r1 = Hit 'rider-both' 'rider' 't-foe' 12 @('rider','second') @('second'); $s1 = Hit 'second-both' 'second' 't-foe' 12 @('rider','second') @('rider')
    Adds $r1 $r0 12; Adds $s1 $s0 12; Blow $r1 $r0 0 0; Blow $s1 $s0 4 4; Assert-KmcPlanModifier $s0.roll.modifiers $riding 0 '' 'The attack roll before the mark'
}
Case 'Q12 the foundation fighter is unpaired and has no Cavalier levels on both sides of the two attacks' {
    # Q12 also needs an ordinary unmounted attacker. Check the foundation fighter
    # on both sides of each native strike, before and after the marks appear.
    foreach ($id in 'main-before','main-both') {
        $attackRow = Get-KmcPlanRow $Run $id
        foreach ($phase in 'footBefore','footAfter') {
            $foot = $attackRow.result.$phase
            $frame = if ($phase -ceq 'footBefore') { $attackRow.f } else { $attackRow.done.f }
            if ($foot -isnot [pscustomobject] -or $foot.id -isnot [string] -or $foot.id -cne $Run.units.main.id -or
                $foot.blueprint -isnot [string] -or $foot.blueprint -cne 'b5625271e8820de42ae05f1e5d05ec9b' -or
                !(Test-KmcPlanInteger $foot.frame) -or $foot.frame -ne $frame -or
                !(Test-KmcPlanInteger $foot.cavalier) -or $foot.cavalier -ne 0 -or
                $foot.paired -isnot [bool] -or $foot.paired) { throw "Invalid on-foot fighter at $id $phase." }
        }
    }
}
Case 'Q03 with both marks and both casters near, a third attacker meets one penalty of 2 and gains nothing else, and before the challenges none' {
    $s = Hit 'main-before' 'main' 't-foe' 0 @() @(); foreach ($unit in 'rider','second') { if (@($s.attack.threats) -cnotcontains $unit) { throw "$unit did not threaten the foe before the challenges." } }; $t = Hit 'main-both' 'main' 't-foe' 0 @('rider','second') @('rider','second'); Adds $t $s 0; Blow $t $s 0 0
}
Case 'Q03 on foot his mark and its damage stay and his riding bonus goes, and his own horse has nothing of either' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'down-second').result.dismounted $true 'on foot'; $s0 = Hit 'second-before' 'second' 't-foe' 0 @() @(); $s = Hit 'second-foot' 'second' 't-foe' 12 @('rider','second') @('rider'); Adds $s $s0 12; Blow $s $s0 0 0
    # The same horse against a foe that nobody has marked yet.
    $h = Hit 'horse-second' 'secondMount' 't-foe' 0 @('rider','second') @('rider','second'); $h0 = Hit 'horse-fresh' 'secondMount' 't-dead' 0 @() @() -1; Assert-KmcPlanEqual $h.weapon.weapon $h0.weapon.weapon 'the horse''s weapon'; Adds $h $h0 0; Blow $h $h0 0 0
    Assert-KmcPlanEqual ([int]$h.weapon.statBonus) ([int]$h0.weapon.statBonus) 'the horse''s weapon bonus'
}
Case 'Q03 the penalty follows threat: the caster on foot keeps it alone, with him fallen and the other out of reach it is gone, and it returns with the other''s return' {
    $both = @('rider','second'); [void](Hit 'main-away' 'main' 't-foe' 0 $both @('second')); [void](Hit 'main-fallen' 'main' 't-foe' 0 $both @()); Adds (Hit 'rider-back' 'rider' 't-foe' 12 $both @()) (Hit 'rider-before' 'rider' 't-foe' 0 @() @()) 12; [void](Hit 'main-back' 'main' 't-foe' 0 $both @('rider'))
}
Case 'Q03 the fallen caster''s mark stays to the end of the fight, and no use comes back with the fall or with that end' {
    $fell = @(Get-KmcPlanEvents $Run 'fall-second' 'life' @{ unit = 'second' }) + @(Get-KmcPlanEvents $Run 'fallen' 'life' @{ unit = 'second' }); if ($fell.Count -ne 1 -or $fell[0].state -cne 'Unconscious') { throw 'The second caster did not fall once, unconscious.' }
    $given = Given 'mark-second' 'second' 't-foe'; foreach ($state in (Get-KmcPlanState $Run 'main-fallen' 't-foe'), (Get-KmcPlanState $Run 'fight-end' 't-foe')) { Assert-KmcPlanEqual @(Marks $state | Where-Object { $_.instance -eq $given.instance -and $_.caster -ceq 'second' }).Count 1 'the fallen caster''s mark' }
    foreach ($unit in 'rider','second') { Assert-KmcPlanEqual (Get-KmcPlanState $Run 'peace' $unit).combat $false "$unit in combat after the fight"; foreach ($step in 'fight-end','peace') { Assert-KmcPlanEqual (Uses $step $unit) 3 "uses of $unit at $step" } }
}
Case 'Q03 after a rest the uses are full, and against the next foe no bonus or penalty of the old marks is left' {
    foreach ($unit in 'rider','second') { $s = Get-KmcPlanState $Run 'rested' $unit; Assert-KmcPlanEqual $s.combat $false "$unit in combat"; Assert-KmcPlanEqual (Get-KmcPlanPool $s $pool) 4 "uses of $unit" }
    $s = Hit 'main-fresh' 'main' 't-dead' 0 @() @() -1; Assert-KmcPlanTrue (@($s.attack.threats) -ccontains 'second') 'The second caster did not threaten the new foe.'; $o = Hit 'main-before' 'main' 't-foe' 0 @() @(); Adds $s $o 0; Blow $s $o 0 0; [void](Hit 'rider-fresh' 'rider' 't-dead' 0 @() @() 10)
}
Case 'Q03 in turn-based combat the penalty comes with the first mark for everybody but its caster, and once with both' {
    $both = @('rider','second'); foreach ($row in @('mark-second-turns','second'), @('mark-turns','rider')) {
        $given = @(Get-KmcPlanEvents $Run $row[0] 'buff+' @{ unit = 't-dead'; caster = $row[1] } | Where-Object { [string]$_.buff -clike "${mark}:*" }); Assert-KmcPlanEqual $given.Count 1 "marks of $($row[0])"; Assert-KmcPlanEqual (Turn $given[0]) $row[1] "the turn of $($row[0])"
        Assert-KmcPlanEqual ((Uses $row[0] $row[1] -Before) - (Uses $row[0] $row[1])) 1 "uses spent by $($row[0])"; Assert-KmcPlanCost $Run $row[0] $row[1] 2
    }
    $s = Hit 'second-marked' 'second' 't-dead' 12 @('second') @() -1; Assert-KmcPlanEqual (Turn $s.attack) 'second' 'the turn of the second'; $o = Hit 'second-fresh' 'second' 't-dead' 0 @() @() -1; Adds $s $o 12; Blow $s $o 0 0; Assert-KmcPlanEqual (Turn (Hit 'rider-marked' 'rider' 't-dead' 15 $both @('second')).attack) 'rider' 'the turn of the rider'
    # The first mark alone, its caster near, against somebody else: before the second is cast and after it.
    Assert-KmcPlanEqual (Turn (Hit 'main-single' 'main' 't-dead' 0 @('second') @('second') -1).attack) 'main' 'the turn of the third attacker under one mark'; Assert-KmcPlanEqual (Turn (Hit 'main-marked' 'main' 't-dead' 0 $both $both -1).attack) 'main' 'the turn of the third attacker under both'
}
Case 'Q08 in turn-based combat the Shroud cavalier has his attack bonus, his deflection, once on the confirmation too, and no damage reduction against him with the mark, and none of it before' {
    $t = (Get-KmcPlanRow $Run 'spawn-dead').result.target; Assert-KmcPlanEqual $t.undead $true 'undead'; Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'level-15').result.sheet.level 15 'level'; $old = Hit 'rider-fresh' 'rider' 't-dead' 0 @() @() 10; $new = Hit 'rider-marked' 'rider' 't-dead' 15 @('rider','second') @('second')
    Assert-KmcPlanTrue ([int]$old.chunks[0].before -gt 10) 'The blow before the mark was too small to show its reduction.'; Assert-KmcPlanModifier $old.roll.modifiers $wrath 0 '' 'The attack before the mark'; Assert-KmcPlanModifier $new.roll.modifiers $wrath 4 'Morale' 'The attack on the mark'
    Assert-KmcPlanEqual ((Get-KmcPlanBonus $new.roll) - (Get-KmcPlanBonus $old.roll)) 4 'the attack bonus over the one before the mark'; Adds $new $old 15
    foreach ($row in @('dead-before',0), @('dead-hits',4)) {
        $hit = Get-KmcPlanStrike $Run $row[0] -By 't-dead' -To 'rider' -Charge $false; $own = Get-KmcPlanState $Run $row[0] 'rider' -Before; Assert-KmcPlanEqual (Get-KmcPlanAbilityBonus $own 'Charisma') 4 'Charisma bonus'; Assert-KmcPlanEqual $hit.roll.flatFooted $false "$($row[0]) flat-footed"; Assert-KmcPlanEqual (Turn $hit.attack) 't-dead' "the turn of $($row[0])"
        Assert-KmcPlanEqual @(Marks (Get-KmcPlanState $Run $row[0] 't-dead' -Before) | Where-Object { $_.caster -ceq 'rider' }).Count ([int]($row[1] -ne 0)) "his marks at $($row[0])"; Assert-KmcPlanModifier $hit.roll.acModifiers $shield $row[1] 'Deflection' "The armor class of $($row[0])"; Assert-KmcPlanEqual ([int]$hit.roll.ac - [int]$own.stats.AC) $row[1] "$($row[0]) armor class over his own"
    }
    Assert-KmcPlanEqual $hit.roll.threat $true 'the threat'; Assert-KmcPlanEqual $hit.roll.confirmed $false 'the confirmation'; Assert-KmcPlanEqual ([int]$hit.roll.confirmAC - [int]$own.stats.AC) 4 'the confirmation armor class over his own'
}
Case 'Q08 in the undead''s turn its hit on him gives him one opportunity attack, and the challenge''s higher morale bonus covers the 2 on its roll' {
    $hit = Get-KmcPlanStrike $Run 'dead-hits' -By 't-dead' -To 'rider' -Charge $false; Assert-KmcPlanEqual $hit.roll.hit $true 'the hit'; $all = @(Get-KmcPlanAnswers $Run 'rider' $stand $hit.roll -Against 't-dead'); Assert-KmcPlanEqual $all.Count 1 'answers'
    Assert-KmcPlanEqual (Turn $all[0].strike) 't-dead' 'the turn of the answer'; $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $all[0].strike.roll }); Assert-KmcPlanEqual $roll.Count 1 'rolls of the answer'
    foreach ($row in @($stand, 2), @($wrath, 4)) { Assert-KmcPlanEqual (@($roll[0].modifiers | Where-Object { [string]$_.s -clike "$($row[0]):*" } | ForEach-Object { "$($_.v) $($_.d)" }) -join ',') "$($row[1]) Morale" "$($row[0]) on the answer" }
    Assert-KmcPlanEqual (Get-KmcPlanBonus $roll[0]) (Get-KmcPlanBonus (Get-KmcPlanStrike $Run 'rider-marked' -Charge $false).roll) 'the attack bonus of the answer'; Assert-KmcPlanEqual $all[0].left 1 'opportunities at the answer'; Assert-KmcPlanEqual ([int](Get-KmcPlanState $Run 'settled' 'rider').actions[3]) 0 'opportunities after it'
}
