param($Run)
# Sprint 06B, the Order of the Paw at level 15 in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The shared readers
# of the dog's armor class and trip, Giant Slayer and the wards bind each case to its cause at that moment.
$slot = 'CavalierBonusMountedFeatSelection'
Case 'C06B-1 the ridden dog has 4 dodge against every attacker while it threatens the mark, and none while the mark is out of its reach' {
    $far = Get-KmcPlanDogArmor $Run 'dog-far' 't-other' 't-mark' $false 0; $near = Get-KmcPlanDogArmor $Run 'dog-near' 't-other' 't-mark' $true 4; [void](Get-KmcPlanDogArmor $Run 'dog-mark' 't-mark' 't-mark' $true 4); Assert-KmcPlanEqual ([int]$near.roll.ac - [int]$far.roll.ac) 4 'the armor class against the same attacker'
}
Case 'C06B-4 the dog''s tripping bite has 4 more from Canine Ferocity and succeeds with a die that fails without it' { Assert-KmcPlanDogTrip $Run 'trip' 't-mark' }
Case 'C06B-4 the rider''s own Mighty Charge trip has no part of it' {
    $s = Get-KmcPlanStrike $Run 'charge' -To 't-lane'; Assert-KmcPlanEqual $s.roll.hit $true 'the charge'; $every = @(Get-KmcPlanEvents $Run 'charge' 'maneuver'); $m = @($every | Where-Object { $_.by -ceq 'rider' })
    # The dog's own bite after the charge may trip too, by its own feature and after his.
    if (@($every | Where-Object { $_.by -cne 'rider' -and ($_.by -cne 'riderMount' -or $_.to -cne 't-lane' -or $_.type -cne 'Trip' -or !$m.Count -or $_.n -le $m[0].n -or [string]$_.source -clike 'CavalierMightyChargeFeature:*') }).Count) { throw 'Another maneuver was made in the charge.' }
    if ($m.Count -ne 1 -or $m[0].by -cne 'rider' -or $m[0].to -cne 't-lane' -or $m[0].type -cne 'Trip' -or [string]$m[0].source -cnotlike 'CavalierMightyChargeFeature:*' -or $m[0].n -lt $s.attack.n) { throw 'The charge is not followed by his one Mighty Charge trip.' }
    Assert-KmcPlanFerocity $Run $m[0] 0; Assert-KmcPlanEqual $m[0].success $false 'the trip'; Assert-KmcPlanTrue ((Get-KmcPlanDie $m[0].d20) + [int]$m[0].cmb + 4 -ge [int]$m[0].cmd) 'The die would have failed with the bonus too.'
}
Case 'C06B-4 he has the bonus mounted feat' {
    $hire = $Run.actors.rider; Assert-KmcPlanEqual @($hire.sheet.archetypes | Where-Object { [string]$_ -clike 'CavalierGendarmeArchetype:*' }).Count 1 'the Gendarme'; Assert-KmcPlanEqual $hire.sheet.race 'Halfling' 'race'
    $row = @($hire.levels | Where-Object { $_.nextLevel -eq 8 }); Assert-KmcPlanEqual $row.Count 1 'level 8'; $row = $row[0]; $refused = @($row.($slot + 'IllegalAttempts')); $offered = @($row.($slot + 'Offered') | ForEach-Object { [string]$_ })
    Assert-KmcPlanEqual (@($row.choices | Where-Object { [string]$_ -clike "$slot=*" }) -join ',') "$slot=MountedCombatFeature" 'the choice of level 8'; Assert-KmcPlanEqual ($offered -join ',') 'MountedCombatFeature' 'what the slot offers'
    if ($refused.Count -eq 0 -or @($refused | Where-Object { $_.accepted -ne $false -or $offered -ccontains [string]$_.name }).Count) { throw 'The slot accepted a feat it does not offer, or refused none.' }
    Assert-KmcPlanEqual $row.($slot + 'RankBefore') 0 'the rank before'; Assert-KmcPlanEqual $row.($slot + 'DuplicateAccepted') $false 'taking the feat twice'
    $own = @($hire.sheet.features | Where-Object { ([string]$_).Split(':')[1] -ceq 'a7d2e94c6f1b4830b5c9e28d17f3a604' }); if ($own.Count -ne 1 -or ([string]$own[0]).Split(':')[2] -cne '1') { throw 'He does not hold the feat once at rank 1.' }
}
Case 'C06B-4 Giant Slayer adds 7 against his mark once it is two sizes larger than he, multiplied by a critical hit, and nothing against a Medium mark or another large foe' {
    [void](Get-KmcPlanSlay $Run 'bite' 't-mark' 'Medium' $true 0); [void](Get-KmcPlanSlay $Run 'slay' 't-mark' 'Large' $true 7 $true); [void](Get-KmcPlanSlay $Run 'slay-other' 't-other' 'Large' $false 0)
}
Case 'C06B-2 each ward is a standard action and one daily use, and reaches him and every ally within 30 feet for a minute' { foreach ($save in 'Fortitude','Reflex','Will') { [void](Assert-KmcPlanWardCast $Run ('ward-' + $save.ToLowerInvariant()) $save @('rider','riderMount','main')) } }
Case 'C06B-2 an ally who has not turned his reaction on fails with one die and keeps ward and action' {
    $s = Get-KmcPlanWard $Run 'flare-refused' 'main' 'Fortitude' 't-two' 1; Assert-KmcPlanEqual $s.agreed $false 'his reaction'; if ([string]$s.taken[0].buff -cnotlike 'DazzledBuff:*') { throw 'Flare did not dazzle him.' }
    foreach ($step in 'agree-main','agree-rider') { Assert-KmcPlanEqual (Get-KmcPlanRow $Run $step).result.was $false "$step before" }; Assert-KmcPlanEqual (Get-KmcPlanWard $Run 'flare-main' 'main' 'Fortitude' 't-one' 2).ward $s.ward 'the ward that answered later'
}
Case 'C06B-2 each of the three wards rerolls the first failed save of its kind once at 4 more, for him and for an ally' {
    foreach ($row in @('flare-main','main','Fortitude','t-one'), @('litany-main','main','Will','t-one'), @('chains-main','main','Reflex','t-one'), @('chains-rider','rider','Reflex','t-two'), @('litany-rider','rider','Will','t-one')) { Assert-KmcPlanEqual (Get-KmcPlanWard $Run $row[0] $row[1] $row[2] $row[3] 2).save.passed $true "$($row[0]) outcome" }
    Assert-KmcPlanEqual (Get-KmcPlanWard $Run 'flare-rider' 'rider' 'Fortitude' 't-two' 2).save.reroll 'Danger Ward: Fortitude' 'his Fortitude ward'
}
Case 'C06B-2 the second die counts even if it is worse, and the spell takes effect once' {
    $s = Get-KmcPlanWard $Run 'flare-rider' 'rider' 'Fortitude' 't-two' 2; $dice = @($s.save.d20); Assert-KmcPlanTrue ([int]$dice[2] -lt [int]$dice[1]) 'The second die was not worse.'; Assert-KmcPlanEqual $s.save.passed $false 'outcome'; if ([string]$s.taken[0].buff -cnotlike 'DazzledBuff:*') { throw 'Flare did not dazzle him.' }
}
Case 'C06B-3 the reroll costs the recipient an immediate action, and a second failed save within six seconds is not answered and costs nothing' {
    $first = Get-KmcPlanWard $Run 'flare-main' 'main' 'Fortitude' 't-one' 2; $s = Get-KmcPlanWard $Run 'litany-spent' 'main' 'Will' 't-two' 1 $false; Assert-KmcPlanEqual $s.agreed $true 'his reaction'; Assert-KmcPlanRunning $s.before $first.paid 'The six seconds of the first reroll'
    Assert-KmcPlanTrue ([double]$s.save.t - [double]$first.save.t -lt 6) 'The second save came later than six seconds.'; Assert-KmcPlanEqual (Get-KmcPlanWard $Run 'litany-main' 'main' 'Will' 't-one' 2).ward $s.ward 'the ward that answered later'
}
Case 'C06B-3 six seconds later the next ward answers again' {
    foreach ($pair in @('flare-main','main','Fortitude','t-one','litany-main','Will','t-one'), @('litany-main','main','Will','t-one','chains-main','Reflex','t-one'), @('flare-rider','rider','Fortitude','t-two','chains-rider','Reflex','t-two'), @('chains-rider','rider','Reflex','t-two','litany-rider','Will','t-one')) {
        $first = Get-KmcPlanWard $Run $pair[0] $pair[1] $pair[2] $pair[3] 2; $next = Get-KmcPlanWard $Run $pair[4] $pair[1] $pair[5] $pair[6] 2; Assert-KmcPlanTrue ([double]$next.save.t - [double]$first.save.t -ge 6) "$($pair[4]) came within six seconds of $($pair[0])." }
}
Case 'C06B-2 a spent ward cannot be given again' { Assert-KmcPlanSpent $Run 'ward-again' 'CavalierPawWardFortitudeResource' }
