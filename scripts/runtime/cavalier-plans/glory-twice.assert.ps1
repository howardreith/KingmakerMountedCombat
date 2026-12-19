param($Run)
# Q07, the recursive case (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md): what a critical hit of Steal Glory's own attack gives a second Gendarme of the Cockatrice.
# Whose critical hit caused an opportunity attack, and by which feature it was given, is the product's own record of the request.
$glory = 'CavalierCockatriceStealGloryFeature'; $pair = 'rider','second'; $steps = 'crit','settle'
function Other([string]$Unit) { if ($Unit -ceq 'rider') { return 'second' } else { return 'rider' } }
function RollOf($Strike) { $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $Strike.roll }); if ($roll.Count -ne 1) { throw "Attack $($Strike.n) has $($roll.Count) rolls." }; return $roll[0] }
function Reacted([string]$Kind) { return @(foreach ($step in $steps) { Get-KmcPlanEvents $Run $step $Kind | Where-Object { $Kind -cne 'attack' -or $_.opportunity } }) }
function Opener { $s = Get-KmcPlanStrike $Run 'crit' -By 'owner' -Charge $false; Assert-KmcPlanEqual $s.roll.confirmed $true 'the critical of the ally'; return $s }
# The one attack that this unit made for that critical hit, by Steal Glory's delivery.
function Answer([string]$Unit, $Cause, [string]$What) { $all = @(Get-KmcPlanAnswers $Run $Unit $glory $Cause); Assert-KmcPlanEqual $all.Count 1 "attacks of $Unit for $What"; return $all[0] }
Case 'Q07 both hires are Gendarmes of the Cockatrice at 8 and are given Outflank and Seize the Moment, and the ally who hits has none of them' {
    foreach ($unit in $pair) {
        $sheet = $Run.actors.$unit.sheet; Assert-KmcPlanEqual (@($sheet.orders) -join ',') 'Cockatrice' "$unit order"; Assert-KmcPlanTrue ([int]$sheet.level -ge 8) "$unit is below level 8."
        foreach ($feat in 'outflank','seize') { Assert-KmcPlanEqual (Get-KmcPlanRow $Run "$feat-$unit").result.injected $true "$feat of $unit" }
    }
    Assert-KmcPlanEqual @($Run.plan.steps | Where-Object { $_.do -ceq 'inject' -and $_.unit -cnotin $pair }).Count 0 'things given to anybody else'
}
Case 'Q07 an ally''s critical hit gives each of the two one answer, for one opportunity' {
    $c = Opener; foreach ($unit in $pair) { Assert-KmcPlanTrue (@($c.attack.threats) -ccontains $unit) "$unit did not threaten the foe."; Assert-KmcPlanEqual ([int]$c.attack.standing.$unit[5]) 3 "opportunities of $unit at the critical"; $a = Answer $unit $c.roll 'the ally''s critical hit'; Assert-KmcPlanEqual (RollOf $a.strike).confirmed $true "the critical hit of the answer of $unit" }
}
Case 'Q07 the critical hit of each answer gives the other one more attack for one more opportunity, though two feats ask, and nobody anything after that' {
    $c = Opener; foreach ($unit in $pair) {
        $first = RollOf (Answer (Other $unit) $c.roll 'the ally''s critical hit').strike; $a = Answer $unit $first "the critical hit of the answer of $(Other $unit)"; $roll = RollOf $a.strike; Assert-KmcPlanEqual $roll.hit $true "the second attack of $unit"; Assert-KmcPlanEqual $roll.confirmed $false "a critical hit of the second attack of $unit"
        Assert-KmcPlanEqual @(Reacted 'attack' | Where-Object { $_.by -ceq $unit }).Count 2 "opportunity attacks of $unit"; Assert-KmcPlanEqual @(Reacted 'aoo' | Where-Object { $_.unit -ceq $unit }).Count 2 "requests for $unit"; Assert-KmcPlanEqual ([int](Get-KmcPlanState $Run 'after' $unit).actions[3]) 1 "opportunities left to $unit"
    }
    Assert-KmcPlanEqual @(Reacted 'attack').Count 4 'opportunity attacks in all'; Assert-KmcPlanEqual @(Reacted 'aoo').Count 4 'requests in all'
}
