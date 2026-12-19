param($Run)
# Sprint 05A, Order of the Sword (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Expected values come from the levels, statistics and dice of
# the run; the generic reader has already recomputed every roll and delivery.
$mounted = 'a7d2e94c6f1b4830b5c9e28d17f3a604','b81926bca1d24a3997cdc8471a84014b','671a301bd1774677a8bfa2873d33b191'; $slot = 'CavalierBonusMountedFeatSelection'
function Holds($Sheet, [string]$Name) { return @($Sheet.features | Where-Object { [string]$_ -clike "${Name}:*" }).Count }
function Known($Sheet) { return @($Sheet.features | ForEach-Object { ([string]$_).Split(':')[1] }) }
function Level8([string]$Actor) { $row = @($Run.actors.$Actor.levels | Where-Object { $_.nextLevel -eq 8 }); if ($row.Count -ne 1) { throw "$Actor has no single level 8." }; return $row[0] }
function Refused($Row) { $all = @($Row.($slot + 'IllegalAttempts')); if (@($all | Where-Object { $_.accepted -ne $false }).Count) { throw 'The slot accepted a feat it does not offer.' }; return @($all | ForEach-Object { [string]$_.name }) }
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
        # The character sheet's own value, the bonus included, and nothing else in the save.
        Assert-KmcPlanEqual $save[0].stat (Get-KmcPlanState $Run $row[1] $row[0] -Before).stats.SaveWill "$($row[0]) Will save"
    }
}
Case 'C05A-1 the mounted bonus is against the mark only and ends on foot' {
    $plain = Get-KmcPlanStrike $Run 'attack-unmarked' -Charge $false; $on = Marked 'attack-mounted' 8 $false $false 1; $foot = Get-KmcPlanStrike $Run 'attack-foot' -Charge $false
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'down-8').result.dismounted $true 'dismounted'
    foreach ($s in $plain,$foot) { Assert-KmcPlanModifier $s.roll.modifiers 'CavalierSwordChallengeFeature' 0 '' "The attack of $($s.step.id)"; Assert-KmcPlanFactor $s 1 $s.step.id }
    Assert-KmcPlanEqual ((Get-KmcPlanBonus $on.roll) - (Get-KmcPlanBonus $plain.roll)) 3 'the mark''s attack bonus while mounted'; Assert-KmcPlanEqual ([int]$on.weapon.additional - [int]$plain.weapon.additional) 8 'the mark''s damage bonus'
    # Still his mark on foot: the level damage goes on.
    Assert-KmcPlanModifier $foot.weapon.modifiers 'CavalierChallengeFeature' 8 'UntypedStackable' 'The attack on foot'; Assert-KmcPlanModifier $plain.weapon.modifiers 'CavalierChallengeFeature' 0 '' 'The attack before the mark'
}
Case 'C05A-2 a mounted feat is the only bonus feat while one can be taken' {
    $row = Level8 'rider'; $refused = Refused $row; $known = Known $Run.actors.rider.sheet
    Assert-KmcPlanEqual @($row.choices | Where-Object { [string]$_ -clike "$slot=*" }).Count 1 'bonus feats at 8'; Assert-KmcPlanEqual @($known | Where-Object { $_ -ceq $mounted[0] }).Count 1 'Mounted Combat'
    # The very feat the other rider takes in the same slot is not for this one.
    if ($refused -cnotcontains 'WeaponFocus' -or $refused -ccontains ([string]@($row.choices | Where-Object { [string]$_ -clike "$slot=*" })[0]).Split('=')[1]) { throw 'The slot did not refuse a combat feat.' }
}
Case 'C05A-2 with every mounted feat known the bonus feat is a combat feat with its second step' {
    $row = Level8 'second'; $sheet = $Run.actors.second.sheet; $known = Known $sheet; $names = @($mounted | ForEach-Object { $g = $_; @($sheet.features | Where-Object { ([string]$_).Split(':')[1] -ceq $g } | ForEach-Object { ([string]$_).Split(':')[0] }) })
    Assert-KmcPlanEqual $names.Count 3 'mounted feats'; [void](Refused $row)
    Assert-KmcPlanTrue (@($row.choices) -ccontains "$slot=WeaponFocus") 'The slot did not take Weapon Focus.'
    $focus = @($sheet.features | Where-Object { ([string]$_).Split(':')[1] -ceq '1e1f627d26ad36f43bbd26cc2bf8ac7e' }); if ($focus.Count -ne 1 -or ([string]$focus[0]).Split(':').Count -ne 4) { throw 'Weapon Focus was not learned once with a weapon.' }
}
Case 'C05A-2 Mounted Mastery joins the charge damage once, before the critical' {
    $s = Marked 'charge-plain' 15 $true $false 2; Assert-KmcPlanEqual $s.roll.confirmed $true 'critical'; Assert-KmcPlanEqual $s.roll.multiplier 2 'weapon multiplier'; [void](Marked 'attack-mounted' 8 $false $false 1 $false)
}
Case 'C05A-3 Knight''s Challenge adds Charisma to attack and damage and 4 to the confirmation, beside the ordinary mark' {
    $s = Marked 'charge-knight' 15 $true $true 2; $plain = Get-KmcPlanStrike $Run 'charge-plain'; $c = Charisma (Get-KmcPlanState $Run 'charge-knight' 'rider' -Before); Assert-KmcPlanEqual $c 4 'Charisma bonus'
    Assert-KmcPlanEqual ((Get-KmcPlanBonus $s.roll) - (Get-KmcPlanBonus $plain.roll)) $c 'the attack bonus over an ordinary mark'; Assert-KmcPlanEqual ([int]$s.roll.confirmBonus - [int]$plain.roll.confirmBonus) 4 'the confirmation bonus over an ordinary mark'
}
Case 'C05A-3 it has its own daily use and shares the one mark' {
    $cast = Get-KmcPlanRow $Run 'knights-15'
    foreach ($row in @('knights-15','CavalierKnightsChallengeResource',1,0), @('challenge-15','CavalierKnightsChallengeResource',0,0)) { Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run $row[0] 'rider' -Before) $row[1]) $row[2] "$($row[0]) before"; Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run $row[0] 'rider') $row[1]) $row[3] "$($row[0]) after" }
    $uses = { param($Step, [switch]$Before) Get-KmcPlanPool (Get-KmcPlanState $Run $Step 'rider' -Before:$Before) 'CavalierChallengeResource' }
    Assert-KmcPlanEqual (& $uses 'knights-15') (& $uses 'knights-15' -Before) 'ordinary uses after Knight''s Challenge'; Assert-KmcPlanEqual (& $uses 'challenge-beside') (& $uses 'challenge-beside' -Before) 'ordinary uses after a refused challenge'; Assert-KmcPlanEqual (& $uses 'challenge-15') ((& $uses 'challenge-15' -Before) - 1) 'ordinary uses after a challenge'
    Assert-KmcPlanTrue ((& $uses 'challenge-beside' -Before) -gt 0) 'No ordinary use was left to refuse.'; Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'challenge-beside').result.canTarget $false 'a second mark'
    $marks = Get-KmcPlanBuffs (Get-KmcPlanState $Run 'challenge-beside' 't-knight') 'CavalierChallengeBuff' 'rider'; Assert-KmcPlanEqual @($marks).Count 1 'marks on the foe'
    foreach ($row in @('knights-15','CavalierKnightsChallengeAbility'), @('challenge-15','CavalierChallengeAbility')) { $b = @(Get-KmcPlanEvents $Run $row[0] 'buff+' | Where-Object { [string]$_.buff -clike 'CavalierChallengeBuff:*' }); if ($b.Count -ne 1 -or [string]$b[0].source -cnotlike "$($row[1]):*") { throw "$($row[0]) did not set its one mark." } }
    Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run 'knights-spent' 'rider' -Before) 'CavalierKnightsChallengeResource') 0 'the spent use'; Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'knights-spent' 'buff+').Count 0 'marks without a use'
}
Case 'C05A-3 a rest returns its use' { Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run 'rest-20' 'rider' -Before) 'CavalierKnightsChallengeResource') 0 'before the rest'; Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run 'rest-20' 'rider') 'CavalierKnightsChallengeResource') 1 'after the rest' }
Case 'Q05 at 20 Supreme Charge multiplies the same terms once' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'level-20').result.sheet.level 20 'level'; Assert-KmcPlanEqual (Holds (Get-KmcPlanRow $Run 'level-20').result.sheet 'CavalierSupremeChargeFeature') 1 'Supreme Charge'
    $s = Marked 'charge-last' 20 $true $true 3; Assert-KmcPlanEqual $s.roll.confirmed $true 'critical'; Assert-KmcPlanEqual $s.saves.Count 1 'Supreme saves'; Assert-KmcPlanTrue ([string]$s.saves[0].source -clike 'CavalierSupremeChargeFeature:*') 'The save is not Supreme Charge''s.'
}
