param($Run)
# Sprint 06A, the Order of the Shroud at level 15 in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Who was marked, undead and near
# is read from the record of each attack's own moment.
$wrath = 'CavalierShroudChallengeFeature'; $shield = 'CavalierShroudShieldFeature'; $stand = 'CavalierShroudStandFeature'
function Hostile([string]$Spawn, [bool]$Undead, [string[]]$Holds) {
    $t = (Get-KmcPlanRow $Run $Spawn).result.target; $guids = @($t.features | ForEach-Object { Get-KmcPlanGuid ([string]$_) })
    Assert-KmcPlanEqual ($t.undead -eq $true) $Undead "$($t.name) undead"; foreach ($guid in $Holds) { if ($guids -cnotcontains $guid) { throw "$($t.name) lacks the reduction $guid." } }
}
function Marked([string]$Step, [string]$Foe, [string]$By = 'rider') { return @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step $Foe -Before) 'CavalierChallengeBuff' $By).Count }
function Given([string]$Step, [string]$Foe) { $all = @(Get-KmcPlanEvents $Run $Step 'buff+' @{ unit = $Foe } | Where-Object { [string]$_.buff -clike 'CavalierChallengeBuff:*' }); if ($all.Count -ne 1) { throw "$Step did not mark $Foe once." }; return $all[0] }
# An attack of a Shroud cavalier of level 15: his Challenge bonus on the roll, the Challenge damage against a mark, and how much was resisted.
function Attack([string]$Step, [string]$Foe, [int]$Marks, [int]$Bonus, [int]$Resisted, [string]$By = 'rider') {
    $s = Get-KmcPlanStrike $Run $Step -By $By -To $Foe -Charge $false; Assert-KmcPlanEqual (Marked $Step $Foe $By) $Marks "$Step marks on $Foe"; Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"
    Assert-KmcPlanModifier $s.roll.modifiers $wrath $Bonus 'Morale' "The attack roll of $Step"; Assert-KmcPlanModifier $s.weapon.modifiers 'CavalierChallengeFeature' $(if ($Marks) { 15 } else { 0 }) 'UntypedStackable' "The damage of $Step"
    $undead = [bool](Get-KmcPlanRow $Run (@($Run.plan.steps | Where-Object { $_.do -ceq 'spawn' -and $_.as -ceq $Foe })[0].id)).result.target.undead
    Resisted $s $Resisted $Step $(if ($undead) { 'Good','Lawful' }) ($undead -and $Marks -eq 1); return $s
}
# The weapon's one physical damage counts as exactly these alignments, ignores reduction or not, and loses exactly this much, or all of a smaller
# hit: a low roll that any reduction would swallow still shows whose alignment it carried.
function Resisted($Strike, [int]$Amount, [string]$What, [string[]]$Own, [bool]$Ignores = $false) { if ($Strike.chunks.Count -ne 1 -or $Strike.chunks[0].type -cne 'Physical') { throw "$What is not one physical damage." }; $Lends = if ($Own) { $Own } else { @() }; $chunk = $Strike.chunks[0]; foreach ($kind in 'Good','Lawful') { Assert-KmcPlanEqual (([string]$chunk.alignment).Split(',').Trim() -ccontains $kind) ($Lends -ccontains $kind) "$What counts as $kind" }; Assert-KmcPlanEqual $chunk.ignores $Ignores "$What ignores reduction"; Assert-KmcPlanFactor $Strike $(if ($Strike.roll.confirmed) { [int]$Strike.roll.multiplier } else { 1 }) $What -Reduction ([Math]::Min($Amount, [int]$Strike.chunks[0].before)) }
# The armor class of one roll over the target's own statistic, by which modifier, and less 2 (Exposed) against everybody but his mark.
function Deflects([string]$Step, [string]$By, [string]$To, [int]$Adds, [int]$Exposed = 0) {
    $s = Get-KmcPlanStrike $Run $Step -By $By -To $To -Charge $false; Assert-KmcPlanEqual $s.roll.flatFooted $false "$Step flat-footed"; Assert-KmcPlanModifier $s.roll.acModifiers $shield $Adds 'Deflection' "The armor class of $Step"
    Assert-KmcPlanEqual ([int]$s.roll.ac - [int](Get-KmcPlanState $Run $Step $To -Before).stats.AC) ($Adds - $Exposed) "$Step armor class over his own"; return $s
}
function Apart($Attack, [string]$One, [string]$Other) { $at = $Attack.standing; return [Math]::Sqrt([Math]::Pow($at.$One[0] - $at.$Other[0], 2) + [Math]::Pow($at.$One[1] - $at.$Other[1], 2)) }
function Left([string]$Step, [string]$Unit = 'rider', [switch]$Before) { return [int](Get-KmcPlanState $Run $Step $Unit -Before:$Before).actions[3] }
# The rider's one opportunity attack that answers this hit: after it, with 2 morale of this ability on its roll and nothing of the minute, at the cost of one opportunity.
function Answer([string]$Step, [string]$To, [string]$Seen) {
    $c = Get-KmcPlanStrike $Run $Step -By 't-marked' -To $To -Charge $false; Assert-KmcPlanEqual $c.roll.hit $true "$Step hit"; Assert-KmcPlanEqual (Marked $Step 't-marked') 1 "$Step mark"
    $all = @(Get-KmcPlanAnswers $Run 'rider' $stand $c.roll -Against 't-marked'); Assert-KmcPlanEqual $all.Count 1 "answers to $Step"; $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $all[0].strike.roll }); Assert-KmcPlanEqual $roll.Count 1 "$Step roll of the answer"
    Assert-KmcPlanModifier $roll[0].modifiers $stand 2 'Morale' "The answer to $Step"; Assert-KmcPlanModifier $roll[0].modifiers $wrath 0 '' "The answer to $Step"; Assert-KmcPlanEqual ((Get-KmcPlanBonus $roll[0]) - (Get-KmcPlanBonus (Get-KmcPlanStrike $Run 'attack-late' -Charge $false).roll)) 2 "the attack bonus of the answer to $Step"
    Assert-KmcPlanEqual $all[0].left 1 "opportunities at the answer to $Step"; Assert-KmcPlanEqual (Left $Seen) 0 "opportunities after the answer to $Step"; return $c
}
# A hit that the rider does not answer, long enough afterwards for a request that waits.
function Unanswered([string]$Step, [string]$By, [string]$To, [string]$Seen) {
    $c = Get-KmcPlanStrike $Run $Step -By $By -To $To -Charge $false; Assert-KmcPlanEqual $c.roll.hit $true "$Step hit"; Assert-KmcPlanEqual (Marked $Step $By) 1 "$Step mark"
    Assert-KmcPlanEqual @(Get-KmcPlanAnswers $Run 'rider' $stand $c.roll -Against $By).Count 0 "answers to $Step"; Assert-KmcPlanTrue ([double](Get-KmcPlanRow $Run $Seen).done.t - [double]$c.attack.t -gt 3) "The wait after $Step was shorter than a waiting request."; return $c
}
Case 'C06A-1 he has 4 on attacks against the marked undead inside the minute, and none against an unmarked undead, a marked living foe or after the minute' {
    Hostile 'spawn-living' $false @(); Hostile 'spawn-marked' $true @(); Hostile 'spawn-other' $true @(); $given = Given 'challenge' 't-marked'
    $before = Attack 'attack-before' 't-marked' 0 0 10; $first = Attack 'attack-marked' 't-marked' 1 4 0; $late = Attack 'attack-late' 't-marked' 1 0 0; $other = Attack 'attack-other' 't-other' 0 0 5; $living = Attack 'attack-living' 't-living' 1 0 10
    foreach ($s in $other,$living) { Assert-KmcPlanEqual ((Get-KmcPlanBonus $s.roll) - (Get-KmcPlanBonus $before.roll)) 0 "the attack bonus against $($s.attack.to)" }
    Assert-KmcPlanEqual ((Get-KmcPlanBonus $first.roll) - (Get-KmcPlanBonus $before.roll)) 4 'the attack bonus against the mark'; Assert-KmcPlanEqual ((Get-KmcPlanBonus $late.roll) - (Get-KmcPlanBonus $before.roll)) 0 'the attack bonus after the minute'
    Assert-KmcPlanTrue ([double]$first.attack.t - [double]$given.t -lt 60 -and [double]$late.attack.t - [double]$given.t -gt 60) 'The two attacks did not lie on either side of the minute.'
    Assert-KmcPlanEqual @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $given.instance -and $_.n -lt $late.attack.n }).Count 0 'ends of that mark before the last attack'
}
Case 'C06A-1 Spiritual Shield adds 4 deflection against the marked undead, still after the minute, and none against an unmarked undead or a marked living foe' {
    Assert-KmcPlanEqual (Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run 'strike-marked' 'rider' -Before) 'Charisma') 4 'Charisma bonus'
    [void](Deflects 'strike-marked' 't-marked' 'rider' 4); $late = Deflects 'strike-late' 't-marked' 'rider' 4; [void](Deflects 'strike-other' 't-other' 'rider' 0 2); [void](Deflects 'hit-living' 't-living' 'rider' 0)
    Assert-KmcPlanTrue ([double]$late.attack.t - [double](Given 'challenge' 't-marked').t -gt 60) 'The second attack came inside the minute.'; Assert-KmcPlanEqual (Marked 'hit-living' 't-living') 1 'the mark on the living foe'
}
Case 'C06A-2 damage reduction holds before the challenge and for another fighter, and is ignored against the marked undead' {
    Hostile 'spawn-marked' $true @('f0937c058e82a2146adadff86887f014'); [void](Attack 'attack-before' 't-marked' 0 0 10); [void](Attack 'attack-marked' 't-marked' 1 4 0); [void](Attack 'attack-late' 't-marked' 1 0 0)
    $s = Get-KmcPlanStrike $Run 'main-marked' -By 'main' -Charge $false; Assert-KmcPlanEqual (Marked 'main-marked' 't-marked') 1 'the rider''s mark'; Assert-KmcPlanEqual $s.roll.hit $true 'the other fighter''s hit'; Resisted $s 10 'The other fighter''s hit'
}
Case 'C06A-2 against an unmarked undead his own alignment overcomes the reduction that good overcomes and no other, and a marked living foe keeps all of it' {
    Assert-KmcPlanEqual $Run.actors.rider.sheet.alignment 'LawfulGood' 'alignment'; Hostile 'spawn-other' $true @('e19200a99d215074c935cb04175c5665'); Hostile 'spawn-living' $false @('e19200a99d215074c935cb04175c5665')
    [void](Attack 'attack-other' 't-other' 0 0 5); $s = Get-KmcPlanStrike $Run 'main-other' -By 'main' -Charge $false; Assert-KmcPlanEqual $s.roll.hit $true 'the other fighter''s hit'; Resisted $s 10 'The other fighter''s hit'; [void](Attack 'attack-living' 't-living' 1 0 10)
}
Case 'C06A-3 a melee hit of the marked undead on him gives one opportunity attack with 2 on its roll and spends his opportunity' { [void](Answer 'hit-rider' 'rider' 'settle-rider') }
Case 'C06A-3 a hit on an adjacent ally gives one too, and a hit on an ally who stands away gives none' {
    $near = Answer 'hit-near' 'main' 'settle-near'; $far = Unanswered 'hit-far' 't-marked' 'main' 'settle-far'; Assert-KmcPlanEqual ([int]$far.attack.standing.rider[5]) 1 'opportunities at the hit on the distant ally'; Assert-KmcPlanEqual (Left 'settle-far') 1 'opportunities long after the hit on the distant ally'; $proof = (Get-KmcPlanStrike $Run 'spend' -Charge $false -Opportunity).attack
    # He threatened the mark at that blow: it stood no farther from him than when the game let him strike it on the same ground afterwards. Otherwise its place, not the ally's, would be the reason.
    Assert-KmcPlanTrue (@($proof.threats) -ccontains 'rider' -and (Apart $far.attack 'rider' 't-marked') -le (Apart $proof 'rider' 't-marked') + 0.005) 'He did not threaten the mark at the hit on the distant ally.'
    $close = Apart $near.attack 'riderMount' 'main'; $away = Apart $far.attack 'riderMount' 'main'; Assert-KmcPlanTrue ($close -le 2.9 -and $away -gt 3) "The ally stood $close m and $away m from the mount."
}
Case 'C06A-3 with his opportunity spent there is none, and that ordinary opportunity attack has no bonus' {
    Assert-KmcPlanEqual (Left 'spend' -Before) 1 'opportunities before'; $own = Get-KmcPlanStrike $Run 'spend' -Charge $false -Opportunity; Assert-KmcPlanModifier $own.roll.modifiers $stand 0 '' 'The ordinary opportunity attack'; Assert-KmcPlanEqual ((Get-KmcPlanBonus $own.roll) - (Get-KmcPlanBonus (Get-KmcPlanStrike $Run 'attack-late' -Charge $false).roll)) 0 'the attack bonus of the ordinary opportunity attack'; Assert-KmcPlanEqual $own.roll.hit $true 'its hit'; Resisted $own 0 'The ordinary opportunity attack' 'Good','Lawful' $true
    $c = Unanswered 'hit-spent' 't-marked' 'rider' 'settle-spent'; Assert-KmcPlanEqual ([int]$c.attack.standing.rider[5]) 0 'opportunities at the hit'
}
Case 'C06A-3 his deflection counts once on a roll to confirm against him, and an ally has none' {
    foreach ($row in @('hit-rider','rider',4), @('hit-near','main',0)) {
        $s = Get-KmcPlanStrike $Run $row[0] -By 't-marked' -To $row[1] -Charge $false; $own = [int](Get-KmcPlanState $Run $row[0] $row[1] -Before).stats.AC; Assert-KmcPlanEqual $s.roll.threat $true "$($row[0]) threat"; Assert-KmcPlanEqual $s.roll.confirmed $false "$($row[0]) confirmation"
        Assert-KmcPlanEqual ([int]$s.roll.confirmAC - $own) $row[2] "$($row[0]) confirmation armor class over his own"; Assert-KmcPlanEqual ([int]$s.roll.ac - $own) $row[2] "$($row[0]) armor class over his own"
    }
}
Case 'C06A-3 neither he nor another of the party makes another opportunity attack in the whole run' {
    $due = @('hit-rider','rider'), @('hit-near','main') | ForEach-Object { (Get-KmcPlanStrike $Run $_[0] -By 't-marked' -To $_[1] -Charge $false).roll.id }; $own = (Get-KmcPlanStrike $Run 'spend' -Charge $false -Opportunity).attack.id
    $strikes = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.opportunity -and $Run.party -ccontains [string]$_.by }); $causes = @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.type -ceq 'UnitAttackOfOpportunity' -and $Run.party -ccontains [string]$_.unit } | ForEach-Object { $_.cause } | Sort-Object)
    # Each opportunity is asked for and paid for before it is delivered: the party's requests, commands and strikes are the same three.
    $asked = @($Run.events | Where-Object { $_.k -ceq 'aoo' -and $Run.party -ccontains [string]$_.unit }); if ($asked.Count -ne 3 -or @($asked | Where-Object { $_.unit -cne 'rider' -or $_.to -cne 't-marked' -or $_.left -ne 1 }).Count) { throw "The party asked for and paid $($asked.Count) opportunities, not the rider's three." }
    if ($strikes.Count -ne 3 -or @($strikes | Where-Object { $_.by -cne 'rider' }).Count -or @($strikes | Where-Object { $_.id -eq $own }).Count -ne 1 -or ($causes -join ',') -cne ((@(0) + @($due) | Sort-Object) -join ',')) { throw "The party made $($strikes.Count) opportunity attacks, not the rider's three." }
}
Case 'Q08 a Gendarme of the order has the same attack bonus, deflection and damage against his own marked undead' {
    $sheet = $Run.actors.second.sheet; Assert-KmcPlanEqual @($sheet.archetypes | Where-Object { [string]$_ -clike 'CavalierGendarmeArchetype:*' }).Count 1 'the Gendarme'; Hostile 'spawn-second' $true @('f0937c058e82a2146adadff86887f014'); [void](Given 'challenge-second' 't-second')
    $before = Attack 'attack-second-before' 't-second' 0 0 10 'second'; $s = Attack 'attack-second' 't-second' 1 4 0 'second'; Assert-KmcPlanEqual ((Get-KmcPlanBonus $s.roll) - (Get-KmcPlanBonus $before.roll)) 4 'his attack bonus'; [void](Deflects 'strike-second' 't-second' 'second' 4)
}
