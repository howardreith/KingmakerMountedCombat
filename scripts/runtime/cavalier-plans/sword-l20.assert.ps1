param($Run)
# Sprint 05A, Order of the Sword (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Expected values come from the levels, statistics and dice of
# the run; the generic reader has already recomputed every roll and delivery.
$mounted = 'a7d2e94c6f1b4830b5c9e28d17f3a604','b81926bca1d24a3997cdc8471a84014b','671a301bd1774677a8bfa2873d33b191'; $slot = 'CavalierBonusMountedFeatSelection'
function Holds($Sheet, [string]$Name) { return @($Sheet.features | Where-Object { [string]$_ -clike "${Name}:*" }).Count }
function Known($Sheet) { return @($Sheet.features | ForEach-Object { ([string]$_).Split(':')[1] }) }
function Level8([string]$Actor) { $row = @($Run.actors.$Actor.levels | Where-Object { $_.nextLevel -eq 8 }); if ($row.Count -ne 1) { throw "$Actor has no single level 8." }; return $row[0] }
# The whole slot at level 8: what it offers, what it refuses when it is tried, the one feat taken, and its rank before and after.
function Slot([string]$Actor, [string]$Guid) {
    $row = Level8 $Actor; $refused = @($row.($slot + 'IllegalAttempts')); $offered = @($row.($slot + 'Offered') | ForEach-Object { [string]$_ }); $took = @($row.choices | Where-Object { [string]$_ -clike "$slot=*" })
    if (@($refused | Where-Object { $_.accepted -ne $false }).Count) { throw 'The slot accepted a feat it does not offer.' }
    if ($refused.Count -eq 0 -or @($refused | Where-Object { $offered -ccontains [string]$_.name }).Count) { throw 'The slot both offers and refuses a feat, or refuses none.' }
    if ($took.Count -ne 1) { throw "$Actor took $($took.Count) bonus feats." }; Assert-KmcPlanEqual $row.($slot + 'DuplicateAccepted') $false "$Actor taking the feat twice"; Assert-KmcPlanEqual $row.($slot + 'RankBefore') 0 "$Actor rank before"
    $own = @($Run.actors.$Actor.sheet.features | Where-Object { ([string]$_).Split(':')[1] -ceq $Guid }); if ($own.Count -ne 1 -or ([string]$own[0]).Split(':')[2] -cne '1') { throw "$Actor does not hold the feat once at rank 1." }
    $name = ([string]$took[0]).Split('=')[1]; Assert-KmcPlanEqual (([string]$own[0]).Split(':')[0]) $name "$Actor feat"; Assert-KmcPlanTrue ($offered -ccontains $name) 'The feat was not offered.'
    return [pscustomobject]@{ name = $name; offered = $offered; refused = @($refused | ForEach-Object { [string]$_.name }); own = [string]$own[0] }
}
function Uses([string]$Step, [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step 'rider' -Before:$Before) 'CavalierChallengeResource' }
# A second mark refused beside a living one: another foe, the swift action free, uses left, and nothing given or spent.
function Excluded([string]$Step, [string]$Marked, [string]$Other, [string]$After) {
    $row = Get-KmcPlanRow $Run $Step; $before = Get-KmcPlanState $Run $Step 'rider' -Before; Assert-KmcPlanEqual ([double]$before.actions[2]) 0 "$Step swift action"; Assert-KmcPlanTrue ((Uses $Step -Before) -gt 0) "No ordinary use was left to refuse in $Step."
    Assert-KmcPlanEqual $row.result.held $true "$Step ability"; Assert-KmcPlanEqual $row.result.available $true "$Step availability"; Assert-KmcPlanEqual $row.result.canTarget $false "$Step target"; Assert-KmcPlanEqual (Uses $Step) (Uses $Step -Before) "$Step uses"
    if (@(Get-KmcPlanEvents $Run $Step 'buff+').Count -or @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step $Other) 'CavalierChallengeBuff').Count) { throw "$Step set a second mark." }
    Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $After $Marked -Before) 'CavalierChallengeBuff' 'rider').Count 1 'the first mark'
}
function Charisma($State) { return [Math]::Max(0, (Get-KmcPlanAbilityBonus $State 'Charisma')) }
# The whole of one strike on a mark: the mounted bonus, the mark's level damage, and Knight's Challenge or none of it.
function Marked([string]$Step, [int]$Level, [bool]$Charge, [bool]$Knight, [int]$Factor, [bool]$Mastery = $Charge) {
    $s = Get-KmcPlanStrike $Run $Step -Charge $Charge; $rider = Get-KmcPlanState $Run $Step 'rider' -Before; $c = Charisma $rider; $m = Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run $Step 'riderMount' -Before) 'Strength'
    Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"; Assert-KmcPlanTrue ($m -gt 0) 'The mount adds nothing to show.'
    Assert-KmcPlanModifier $s.roll.modifiers 'CavalierSwordChallengeFeature' (1 + [Math]::Floor($Level / 4)) 'Morale' "$Step attack roll"
    Assert-KmcPlanModifier $s.roll.modifiers 'CavalierKnightsChallengeFeature' $(if ($Knight) { $c } else { 0 }) 'UntypedStackable' "$Step attack roll"
    Assert-KmcPlanModifier $s.weapon.modifiers 'CavalierChallengeFeature' $Level 'UntypedStackable' "$Step weapon damage"
    Assert-KmcPlanFactor $s $Factor $Step -Added ($(if ($Mastery) { $m } else { 0 }) + $(if ($Knight) { $c } else { 0 }))
    return $s
}
Case 'C05A-1 By My Honor gives +2 on the chosen save while the alignment is the chosen one and nothing for another' {
    foreach ($row in @('rider','hold-rider','LawfulGood',2), @('second','hold-second','LawfulEvil',0)) {
        $sheet = $Run.actors.($row[0]).sheet; Assert-KmcPlanEqual $sheet.alignment 'LawfulGood' "$($row[0]) alignment"
        foreach ($choice in "CavalierHonor$($row[2])",'CavalierHonorWill','CavalierByMyHonorFeature') { Assert-KmcPlanEqual (Holds $sheet $choice) 1 "$($row[0]) $choice" }
        $save = @(Get-KmcPlanEvents $Run $row[1] 'save'); if ($save.Count -ne 1 -or $save[0].by -cne $row[0] -or $save[0].type -cne 'Will') { throw "$($row[1]) is not one Will save of $($row[0])." }
        Assert-KmcPlanModifier $save[0].modifiers 'CavalierByMyHonorFeature' $row[3] 'Morale' "The save of $($row[0])"
        # The character sheet's own value, the bonus included, and nothing else in the save but a trait against this kind of spell.
        $trait = [int](@($save[0].modifiers | Where-Object { $_.d -ceq 'Trait' } | ForEach-Object { [int]$_.v }) + 0 | Measure-Object -Maximum).Maximum
        Assert-KmcPlanEqual $save[0].stat ([int](Get-KmcPlanState $Run $row[1] $row[0] -Before).stats.SaveWill + $trait) "$($row[0]) Will save"
    }
}
Case 'C05A-1 while he has a mark the mounted bonus is against the mark and not another foe, and it ends on foot' {
    $plain = Get-KmcPlanStrike $Run 'attack-unmarked' -Charge $false; $on = Marked 'attack-mounted' 8 $false $false 1; $other = Get-KmcPlanStrike $Run 'attack-other' -Charge $false; $foot = Get-KmcPlanStrike $Run 'attack-foot' -Charge $false
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'down-8').result.dismounted $true 'dismounted'
    foreach ($s in $plain,$other,$foot) { Assert-KmcPlanModifier $s.roll.modifiers 'CavalierSwordChallengeFeature' 0 '' "The attack of $($s.step.id)"; Assert-KmcPlanFactor $s 1 $s.step.id }
    Assert-KmcPlanEqual ((Get-KmcPlanBonus $on.roll) - (Get-KmcPlanBonus $plain.roll)) 3 'the mark''s attack bonus while mounted'; Assert-KmcPlanEqual ([int]$on.weapon.additional - [int]$plain.weapon.additional) 8 'the mark''s damage bonus'
    # The other foe while the mark lives: neither bonus, listed or not.
    Assert-KmcPlanEqual ((Get-KmcPlanBonus $other.roll) - (Get-KmcPlanBonus $plain.roll)) 0 'the attack bonus against another foe'; Assert-KmcPlanEqual ([int]$other.weapon.additional - [int]$plain.weapon.additional) 0 'the damage bonus against another foe'
    # Still his mark on foot: the level damage goes on.
    Assert-KmcPlanModifier $foot.weapon.modifiers 'CavalierChallengeFeature' 8 'UntypedStackable' 'The attack on foot'
    Excluded 'challenge-second' 't-mark' 't-other' 'attack-foot'
}
Case 'C05A-2 the bonus slot offers the one mounted feat that can be taken and nothing else' {
    $s = Slot 'rider' $mounted[0]; Assert-KmcPlanEqual ($s.offered -join ',') $s.name 'what the slot offers'
    # The very feat the other rider takes in the same slot is refused to this one.
    Assert-KmcPlanTrue ($s.refused -ccontains 'WeaponFocus') 'The slot did not refuse a combat feat.'
}
Case 'C05A-2 with every mounted feat known the bonus feat is a combat feat with its second step' {
    $sheet = $Run.actors.second.sheet; $s = Slot 'second' '1e1f627d26ad36f43bbd26cc2bf8ac7e'; $names = @($mounted | ForEach-Object { $g = $_; @($sheet.features | Where-Object { ([string]$_).Split(':')[1] -ceq $g } | ForEach-Object { ([string]$_).Split(':')[0] }) })
    Assert-KmcPlanEqual $names.Count 3 'mounted feats'; foreach ($name in $names) { if ($s.offered -ccontains $name) { throw "The slot offers $name again." } }
    Assert-KmcPlanEqual $s.name 'WeaponFocus' 'the combat feat'; Assert-KmcPlanEqual $s.own.Split(':').Count 4 'the weapon of Weapon Focus'
}
Case 'C05A-2 on a charge the mount''s Strength modifier joins the weapon damage once, before the critical' {
    $s = Marked 'charge-plain' 15 $true $false 2; Assert-KmcPlanEqual $s.roll.confirmed $true 'critical'; Assert-KmcPlanEqual $s.roll.multiplier 2 'weapon multiplier'; [void](Marked 'attack-mounted' 8 $false $false 1 $false)
}
Case 'C05A-3 Knight''s Challenge adds Charisma 5 and then 2 to attack and damage and always 4 to whatever confirmation bonus he has' {
    foreach ($row in @('charge-knight',15,5,2), @('charge-last',20,2,3)) {
        $c = Charisma (Get-KmcPlanState $Run $row[0] 'rider' -Before); Assert-KmcPlanEqual $c $row[2] "$($row[0]) Charisma bonus"; $s = Marked $row[0] $row[1] $true $true $row[3];
        # Over what the same rider has anyway, on an ordinary attack and on a charge at an ordinary mark.
        foreach ($base in 'attack-unmarked','charge-plain') { Assert-KmcPlanEqual ([int]$s.roll.confirmBonus - [int](Get-KmcPlanStrike $Run $base -Charge ($base -ceq 'charge-plain')).roll.confirmBonus) 4 "$($row[0]) confirmation bonus over $base" }
    }
    $s = Get-KmcPlanStrike $Run 'charge-knight'; $plain = Get-KmcPlanStrike $Run 'charge-plain'; Assert-KmcPlanEqual ((Get-KmcPlanBonus $s.roll) - (Get-KmcPlanBonus $plain.roll)) 5 'the attack bonus over an ordinary mark'
}
Case 'C05A-3 it has its own daily use, and no second foe can be marked beside it' {
    foreach ($row in @('knights-15','CavalierKnightsChallengeResource',1,0), @('challenge-15','CavalierKnightsChallengeResource',0,0)) { Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run $row[0] 'rider' -Before) $row[1]) $row[2] "$($row[0]) before"; Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run $row[0] 'rider') $row[1]) $row[3] "$($row[0]) after" }
    Assert-KmcPlanEqual (Uses 'knights-15') (Uses 'knights-15' -Before) 'ordinary uses after Knight''s Challenge'; Assert-KmcPlanEqual (Uses 'challenge-15') ((Uses 'challenge-15' -Before) - 1) 'ordinary uses after a challenge'
    Excluded 'challenge-beside' 't-knight' 't-beside' 'charge-knight'
    foreach ($row in @('knights-15','CavalierKnightsChallengeAbility'), @('challenge-15','CavalierChallengeAbility')) { $b = @(Get-KmcPlanEvents $Run $row[0] 'buff+' | Where-Object { [string]$_.buff -clike 'CavalierChallengeBuff:*' }); if ($b.Count -ne 1 -or [string]$b[0].source -cnotlike "$($row[1]):*") { throw "$($row[0]) did not set its one mark." } }
    Assert-KmcPlanSpent $Run 'knights-spent' 'CavalierKnightsChallengeResource'
}
Case 'C05A-3 a rest returns its use' { Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run 'rest-20' 'rider' -Before) 'CavalierKnightsChallengeResource') 0 'before the rest'; Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run 'rest-20' 'rider') 'CavalierKnightsChallengeResource') 1 'after the rest' }
Case 'Q05 at 20 Supreme Charge multiplies the same terms once' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'level-20').result.sheet.level 20 'level'; Assert-KmcPlanEqual (Holds (Get-KmcPlanRow $Run 'level-20').result.sheet 'CavalierSupremeChargeFeature') 1 'Supreme Charge'
    $s = Marked 'charge-last' 20 $true $true 3; Assert-KmcPlanEqual $s.roll.confirmed $true 'critical'; Assert-KmcPlanEqual $s.saves.Count 1 'Supreme saves'; Assert-KmcPlanTrue ([string]$s.saves[0].source -clike 'CavalierSupremeChargeFeature:*') 'The save is not Supreme Charge''s.'
}
