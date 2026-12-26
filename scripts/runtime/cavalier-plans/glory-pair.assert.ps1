param($Run)
# Q07 with two Gendarmes of the Cockatrice (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md): what a critical hit of Steal Glory's own attack gives the other one
# and an ordinary ally. Which critical hit caused an opportunity attack, and by which feature it was given, is the product's own record of the request; an
# opportunity of the game itself has neither.
$glory = 'CavalierCockatriceStealGloryFeature'; $pair = 'rider','second'
function Other([string]$Unit) { if ($Unit -ceq 'rider') { return 'second' } else { return 'rider' } }
function RollOf($Strike) { $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $Strike.roll }); if ($roll.Count -ne 1) { throw "Attack $($Strike.n) has $($roll.Count) rolls." }; return $roll[0] }
# Every opportunity attack, or every request for one, of a critical hit's step and of the wait after it, in which any request would have run out.
function Reacted([string]$Of, [string]$Kind, [string]$Unit) { return @(foreach ($step in "crit-$Of","settle-$Of") { Get-KmcPlanEvents $Run $step $Kind | Where-Object { ($Kind -cne 'attack' -or $_.opportunity) -and (-not $Unit -or $(if ($Kind -ceq 'attack') { $_.by } else { $_.unit }) -ceq $Unit) } }) }
# The ally's critical hit, with both of the two threatening and three opportunities left to each.
function Opener([string]$Of, [string]$By) {
    $s = Get-KmcPlanStrike $Run "crit-$Of" -By $By -Charge $false; Assert-KmcPlanEqual $s.roll.confirmed $true "the critical of $By"; Assert-KmcPlanTrue ([double](Get-KmcPlanRow $Run "settle-$Of").done.t - [double]$s.attack.t -gt 3) 'The wait was shorter than a waiting request.'
    foreach ($unit in $pair) { Assert-KmcPlanTrue (@($s.attack.threats) -ccontains $unit) "$unit did not threaten the foe at crit-$Of."; Assert-KmcPlanEqual ([int]$s.attack.standing.$unit[5]) 3 "opportunities of $unit at crit-$Of" }; return $s
}
# The one attack that this unit made for that critical hit, by Steal Glory's delivery.
function Answer([string]$Unit, $Cause, [string]$What) { $all = @(Get-KmcPlanAnswers $Run $Unit $glory $Cause); Assert-KmcPlanEqual $all.Count 1 "attacks of $Unit for $What"; return $all[0] }
# So many opportunity attacks of a unit in all, each asked for and paid once.
function Spent([string]$Of, [string]$Unit, [int]$Count, [int]$Had) {
    Assert-KmcPlanEqual @(Reacted $Of 'attack' $Unit).Count $Count "opportunity attacks of $Unit at $Of"; Assert-KmcPlanEqual @(Reacted $Of 'aoo' $Unit).Count $Count "requests for $Unit at $Of"; Assert-KmcPlanEqual ([int](Get-KmcPlanState $Run "seen-$Of" $Unit).actions[3]) ($Had - $Count) "opportunities left to $Unit after $Of"
}
function Nobody([string]$Of, [int]$Count) { Assert-KmcPlanEqual @(Reacted $Of 'attack').Count $Count "opportunity attacks in all at $Of"; Assert-KmcPlanEqual @(Reacted $Of 'aoo').Count $Count "requests in all at $Of" }
# What one critical hit asks of native for a unit against the foe, before the product decides about it: one call for each feat that asks.
function Asked([string]$Of, [string]$Unit, $Roll, [int]$Count) { Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run "crit-$Of" 'request' @{ unit = $Unit } | Where-Object { $_.roll -eq $Roll.id -and $_.to -ceq 't-foe' -and $_.by -ceq $Roll.by }).Count $Count "feats that asked for $Unit at the critical hit of $($Roll.by)" }
function Calls([string]$Of, [int]$Count) { Assert-KmcPlanEqual @(Reacted $Of 'request').Count $Count "calls of feats in all at $Of" }
# Two units on opposite sides of a foe at a blow, as the installed flanking mod asks of Outflank: their angle around it, in the plane.
function Opposite($Attack, [string]$One, [string]$Two, [string]$What) {
    $at = $Attack.standing; $foe = $at.([string]$Attack.to); $a = [Math]::Atan2([double]$at.$One[1] - [double]$foe[1], [double]$at.$One[0] - [double]$foe[0]); $b = [Math]::Atan2([double]$at.$Two[1] - [double]$foe[1], [double]$at.$Two[0] - [double]$foe[0])
    $turn = [Math]::Abs($a - $b) * 180 / [Math]::PI; if ($turn -gt 180) { $turn = 360 - $turn }; if ($turn -lt 140) { throw "$One and $Two stood $([Math]::Round($turn)) degrees apart at ${What}: no flanking pair." }
}
Case 'Q07 both hires are Gendarmes of the Cockatrice at 8, and only those the plan names are given a feat' {
    foreach ($unit in $pair) { $sheet = $Run.actors.$unit.sheet; Assert-KmcPlanEqual (@($sheet.orders) -join ',') 'Cockatrice' "$unit order"; Assert-KmcPlanEqual (@($sheet.archetypes | ForEach-Object { Get-KmcPlanGuid $_ }) -join ',') '25d03c8015ffc2c5485ec5a7251a176b' "$unit archetype"; Assert-KmcPlanEqual ([int]$sheet.level) 8 "$unit level" }
    $given = @($Run.plan.steps | Where-Object { $_.do -ceq 'inject' -and (Get-KmcPlanField $_ 'fact') }); foreach ($step in $given) { Assert-KmcPlanEqual (Get-KmcPlanRow $Run $step.id).result.injected $true "$($step.id) given" }
    Assert-KmcPlanEqual (@($given | ForEach-Object { $_.id }) -join ',') 'seize-owner,solo-owner,outflank-rider,seize-rider,outflank-second,seize-second' 'the feats given, in their order'; Assert-KmcPlanTrue ((Get-KmcPlanRow $Run 'seize-owner').events -ge (Get-KmcPlanRow $Run 'seen-plain').events -and (Get-KmcPlanRow $Run 'outflank-rider').events -ge (Get-KmcPlanRow $Run 'seen-ally').events) 'A feat came before the critical hit that stands without it.'
}
Case 'Q07 without a teamwork feat an ally''s critical hit gives each of the two one answer, and the critical hit of one answer gives the other nothing' {
    $c = Opener 'plain' 'main'; foreach ($unit in $pair) { $a = Answer $unit $c.roll 'the ally''s critical hit'; Assert-KmcPlanEqual (RollOf $a.strike).confirmed ($unit -ceq 'rider') "the critical hit of the answer of $unit"; Spent 'plain' $unit 1 3 }; Nobody 'plain' 2; Calls 'plain' 0
}
Case 'Q07 an ally with Seize the Moment and Solo Tactics has his own opportunity from the critical hit of an answer, and his critical hit on it gives neither of the two anything' {
    $c = Opener 'ally' 'owner'; foreach ($unit in $pair) { $a = Answer $unit $c.roll 'the ally''s critical hit'; $roll = RollOf $a.strike; Assert-KmcPlanEqual $roll.confirmed ($unit -ceq 'rider') "the critical hit of the answer of $unit"; if ($unit -ceq 'rider') { $earned = $roll } }
    $own = @(Reacted 'ally' 'attack' 'owner'); Assert-KmcPlanEqual $own.Count 1 'opportunity attacks of the ally'; $act = @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $own[0].order }); if ($act.Count -ne 1 -or $null -ne $act[0].source -or $act[0].type -cne 'UnitAttackOfOpportunity' -or $own[0].n -lt $earned.n -or $own[0].to -cne 't-foe') { throw 'The ally''s opportunity is not the game''s own after the critical hit of the answer.' }
    Asked 'ally' 'owner' $earned 1; Calls 'ally' 1; Assert-KmcPlanEqual (RollOf $own[0]).confirmed $true 'the critical hit of the ally''s opportunity attack'; Spent 'ally' 'owner' 1 ([int]$c.attack.standing.owner[5]); foreach ($unit in $pair) { Spent 'ally' $unit 1 3; Assert-KmcPlanEqual @(Get-KmcPlanAnswers $Run $unit $glory (RollOf $own[0])).Count 0 "answers of $unit to the ally's opportunity attack" }; Nobody 'ally' 3
}
Case 'Q07 with Outflank and Seize the Moment on both, an ally''s critical hit still gives each one answer, for one opportunity' {
    $c = Opener 'both' 'main'; Assert-KmcPlanTrue (@($c.attack.threats) -cnotcontains 'owner') 'The other ally still threatened the foe.'; foreach ($unit in $pair) { $a = Answer $unit $c.roll 'the ally''s critical hit'; Assert-KmcPlanEqual (RollOf $a.strike).confirmed $true "the critical hit of the answer of $unit" }
}
Case 'Q07 then the critical hit of each answer gives the other one more attack for one more opportunity, and nobody anything after that' {
    $c = Opener 'both' 'main'; foreach ($unit in $pair) {
        $other = Other $unit; $first = Answer $other $c.roll 'the ally''s critical hit'; Opposite $first.strike $unit $other "the critical hit of $other"; $a = Answer $unit (RollOf $first.strike) "the critical hit of the answer of $other"
        Asked 'both' $unit (RollOf $first.strike) 2; $roll = RollOf $a.strike; Assert-KmcPlanEqual $roll.hit $true "the second attack of $unit"; Assert-KmcPlanEqual $roll.confirmed $false "a critical hit of the second attack of $unit"; Spent 'both' $unit 2 3
    }; Nobody 'both' 4; Calls 'both' 4
}
