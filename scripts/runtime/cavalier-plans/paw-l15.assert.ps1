param($Run)
# Sprint 06B, the Order of the Paw at level 15 in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The wards are read by
# Get-KmcPlanWard: one real save of a high difficulty class, its dice, its ward, and what the recipient paid.
$dodge = 'CavalierPawChallengeFeature'; $ferocity = 'CavalierPawFerocityFeature'
function Apart($Attack, [string]$One, [string]$Other) { $at = $Attack.standing; return [Math]::Sqrt([Math]::Pow($at.$One[0] - $at.$Other[0], 2) + [Math]::Pow($at.$One[1] - $at.$Other[1], 2)) }
function Dog([string]$Step, [string]$By, [int]$Adds) {
    $s = Get-KmcPlanStrike $Run $Step -By $By -To 'riderMount' -Charge $false; Assert-KmcPlanEqual $s.roll.flatFooted $false "$Step flat-footed"; Assert-KmcPlanModifier $s.roll.acModifiers $dodge $Adds 'Dodge' "The dog's armor class of $Step"
    Assert-KmcPlanEqual ([int]$s.roll.ac - [int](Get-KmcPlanState $Run $Step 'riderMount' -Before).stats.AC) $Adds "$Step armor class over the dog's own"; return $s
}
function Total($Rows) { $sum = 0; foreach ($row in $Rows) { $sum += [int]$row }; return $sum }
# One trip check of one unit: its maneuver bonus is its own parts and the listed bonuses, with or without Canine Ferocity.
function Trip([string]$Step, [string]$By, [string]$To, [int]$Bonus) {
    $m = @(Get-KmcPlanEvents $Run $Step 'maneuver'); if ($m.Count -ne 1 -or $m[0].by -cne $By -or $m[0].to -cne $To -or $m[0].type -cne 'Trip') { throw "$Step is not one trip of $By against $To." }
    $c = @(Get-KmcPlanEvents $Run $Step 'cmb' | Where-Object { $_.parent -eq $m[0].id }); if ($c.Count -ne 1) { throw "$Step shows no maneuver bonus." }; $own = @($c[0].sources | Where-Object { [string]$_.s -clike "${ferocity}:*" })
    if ($own.Count -ne [int]($Bonus -ne 0) -or ($own.Count -and $own[0].v -ne $Bonus)) { throw "The trip of $By in $Step has not $Bonus of Canine Ferocity." }; if (@($c[0].sources | Where-Object { -not $_.s }).Count) { throw "The trip of $By in $Step has a bonus without a source." }
    Assert-KmcPlanEqual $c[0].result ((Total $c[0].parts) + (Total @($c[0].sources | ForEach-Object { $_.v }))) "$Step maneuver bonus"; Assert-KmcPlanEqual $m[0].cmb $c[0].result "$Step maneuver bonus used"; return $m[0]
}
function Flat([string]$Step, [string]$Foe) { $s = Get-KmcPlanStrike $Run $Step -To $Foe -Charge $false; return [pscustomobject]@{ strike = $s; bonus = [int]$s.weapon.statBonus; size = [string](Get-KmcPlanState $Run $Step $Foe -Before).size } }
Case 'C06B-1 the ridden dog has 4 dodge against every attacker while it threatens the mark, and none while the mark is out of its reach' {
    foreach ($step in 'dog-far','dog-near','dog-mark') { Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'challenge' 't-mark') 'CavalierChallengeBuff' 'rider').Count 1 'the mark' }
    $far = Dog 'dog-far' 't-other' 0; $near = Dog 'dog-near' 't-other' 4; $own = Dog 'dog-mark' 't-mark' 4; Assert-KmcPlanEqual ([int]$near.roll.ac - [int]$far.roll.ac) 4 'the armor class against the same attacker'
    Assert-KmcPlanTrue ((Apart $far.attack 'riderMount' 't-mark') -gt 5 -and (Apart $near.attack 'riderMount' 't-mark') -lt 2.6 -and (Apart $own.attack 'riderMount' 't-mark') -lt 2.6) 'The mark did not stand as arranged.'
}
Case 'C06B-4 the dog''s tripping bite has 4 more from Canine Ferocity and succeeds with a die that fails without it' {
    $m = Trip 'trip' 'riderMount' 't-mark' 4; Assert-KmcPlanEqual $m.success $true 'the trip'; Assert-KmcPlanTrue ((Get-KmcPlanDie $m.d20) + [int]$m.cmb - 4 -lt [int]$m.cmd) 'The die would have succeeded without the bonus.'
    $s = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.id -eq $m.parent }); if ($s.Count -ne 1 -or $s[0].by -cne 'riderMount' -or $s[0].to -cne 't-mark' -or $s[0].step -cne 'trip') { throw 'The trip does not follow the dog''s own bite.' }
    Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'trip' 'prone' @{ unit = 't-mark' }).Count 1 'falls of the mark'
}
Case 'C06B-4 the rider''s own Mighty Charge trip has no part of it' { $s = Get-KmcPlanStrike $Run 'charge' -To 't-lane'; Assert-KmcPlanEqual $s.roll.hit $true 'the charge'; $m = Trip 'charge' 'rider' 't-lane' 0; Assert-KmcPlanEqual $m.success $false 'the trip'; Assert-KmcPlanTrue ((Get-KmcPlanDie $m.d20) + [int]$m.cmb + 4 -ge [int]$m.cmd) 'The die would have failed with the bonus too.' }
Case 'C06B-4 he has the bonus mounted feat' {
    $hire = $Run.actors.rider; Assert-KmcPlanEqual @($hire.sheet.archetypes | Where-Object { [string]$_ -clike 'CavalierGendarmeArchetype:*' }).Count 1 'the Gendarme'; Assert-KmcPlanEqual $hire.sheet.race 'Halfling' 'race'
    $row = @($hire.levels | Where-Object { $_.nextLevel -eq 8 }); Assert-KmcPlanEqual $row.Count 1 'level 8'; Assert-KmcPlanEqual @($row[0].choices | Where-Object { $_ -ceq 'CavalierBonusMountedFeatSelection=MountedCombatFeature' }).Count 1 'the choice of level 8'
    Assert-KmcPlanEqual @($hire.sheet.features | Where-Object { ([string]$_).Split(':')[1] -ceq 'a7d2e94c6f1b4830b5c9e28d17f3a604' }).Count 1 'the feat'
}
Case 'C06B-4 Giant Slayer adds 7 against his mark once it is two sizes larger than he, multiplied by a critical hit, and nothing against a Medium mark or another large foe' {
    $medium = Flat 'bite' 't-mark'; $large = Flat 'slay' 't-mark'; $other = Flat 'slay-other' 't-other'; Assert-KmcPlanEqual (Get-KmcPlanState $Run 'slay' 'rider' -Before).size 'Small' 'the rider''s size'
    Assert-KmcPlanEqual $medium.size 'Medium' 'the mark''s first size'; Assert-KmcPlanEqual $large.size 'Large' 'the mark''s later size'; Assert-KmcPlanEqual $other.size 'Large' 'the other foe''s size'
    Assert-KmcPlanEqual ($large.bonus - $medium.bonus) 7 'the damage over a Medium mark'; Assert-KmcPlanEqual ($large.bonus - $other.bonus) 7 'the damage over another large foe'
    Assert-KmcPlanEqual $large.strike.roll.confirmed $true 'the critical hit'; Assert-KmcPlanFactor $large.strike ([int]$large.strike.roll.multiplier) 'The critical hit'; Assert-KmcPlanFactor $medium.strike 1 'The hit on the Medium mark'; Assert-KmcPlanFactor $other.strike 1 'The hit on the other foe'
}
Case 'C06B-2 each ward is a standard action and one daily use, and reaches him and every ally within 30 feet for a minute' { foreach ($save in 'Fortitude','Reflex','Will') { Assert-KmcPlanWardCast $Run ('ward-' + $save.ToLowerInvariant()) $save @('rider','riderMount','main') } }
Case 'C06B-2 an ally who has not turned his reaction on fails with one die and keeps ward and action' {
    $s = Get-KmcPlanWard $Run 'flare-refused' 'main' 'Fortitude' 't-two' 1; Assert-KmcPlanEqual $s.agreed $false 'his reaction'; Assert-KmcPlanEqual $s.before.actions[2] 0 'his swift action'; Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'flare-refused' 'buff+' @{ unit = 'main' } | Where-Object { [string]$_.buff -clike 'DazzledBuff:*' }).Count 1 'the spell''s effect'
    foreach ($step in 'agree-main','agree-rider') { Assert-KmcPlanEqual (Get-KmcPlanRow $Run $step).result.was $false "$step before" }
}
Case 'C06B-2 each of the three wards rerolls the first failed save of its kind once at 4 more, for him and for an ally' {
    foreach ($row in @('flare-main','main','Fortitude','t-one'), @('litany-main','main','Will','t-one'), @('chains-main','main','Reflex','t-one'), @('chains-rider','rider','Reflex','t-two'), @('litany-rider','rider','Will','t-one')) {
        $s = Get-KmcPlanWard $Run $row[0] $row[1] $row[2] $row[3] 2; Assert-KmcPlanEqual $s.save.passed $true "$($row[0]) outcome"; Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run $row[0] 'buff+' | Where-Object { $_.caster -ceq $row[3] }).Count 0 "effects of the spell of $($row[0])" }
    Assert-KmcPlanEqual (Get-KmcPlanWard $Run 'flare-rider' 'rider' 'Fortitude' 't-two' 2).save.reroll 'Danger Ward: Fortitude' 'his Fortitude ward'
}
Case 'C06B-2 the second die counts even if it is worse, and the spell takes effect once' {
    $s = Get-KmcPlanWard $Run 'flare-rider' 'rider' 'Fortitude' 't-two' 2; $dice = @($s.save.d20); Assert-KmcPlanTrue ([int]$dice[2] -lt [int]$dice[1]) 'The second die was not worse.'; Assert-KmcPlanEqual $s.save.passed $false 'outcome'
    $taken = @(Get-KmcPlanEvents $Run 'flare-rider' 'buff+' @{ unit = 'rider' } | Where-Object { $_.caster -ceq 't-two' }); if ($taken.Count -ne 1 -or [string]$taken[0].buff -cnotlike 'DazzledBuff:*' -or $taken[0].n -lt $s.save.n) { throw 'The spell did not take effect once, after the save.' }
}
Case 'C06B-3 the reroll costs the recipient an immediate action, and a second failed save within six seconds is not answered and costs nothing' {
    $first = Get-KmcPlanWard $Run 'flare-main' 'main' 'Fortitude' 't-one' 2; $s = Get-KmcPlanWard $Run 'litany-spent' 'main' 'Will' 't-two' 1; Assert-KmcPlanEqual $s.agreed $true 'his reaction'; Assert-KmcPlanRunning $s.before $first.paid 'The six seconds of the first reroll'
    Assert-KmcPlanTrue ([double]$s.save.t - [double]$first.save.t -lt 6) 'The second save came later than six seconds.'
}
Case 'C06B-3 six seconds later the next ward answers again' {
    foreach ($pair in @('flare-main','main','Fortitude','t-one','litany-main','Will','t-one'), @('litany-main','main','Will','t-one','chains-main','Reflex','t-one'), @('flare-rider','rider','Fortitude','t-two','chains-rider','Reflex','t-two'), @('chains-rider','rider','Reflex','t-two','litany-rider','Will','t-one')) {
        $first = Get-KmcPlanWard $Run $pair[0] $pair[1] $pair[2] $pair[3] 2; $next = Get-KmcPlanWard $Run $pair[4] $pair[1] $pair[5] $pair[6] 2; Assert-KmcPlanTrue ([double]$next.save.t - [double]$first.save.t -ge 6) "$($pair[4]) came within six seconds of $($pair[0])." }
}
Case 'C06B-2 a spent ward cannot be given again' { Assert-KmcPlanSpent $Run 'ward-again' 'CavalierPawWardFortitudeResource' }
