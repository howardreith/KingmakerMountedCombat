param($Run)
# Sprint 07A at level 5 in real time, mounted (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md): the chain of Glorious Challenge with its numbers.
$offer = 'CavalierFlameOfferBuff'; $spree = 'CavalierFlameSpreeBuff'; $mark = 'CavalierChallengeBuff'; $pool = 'CavalierChallengeResource'
function Uses([string]$Step, [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step 'rider' -Before:$Before) $pool }
function Given([string]$Step, [string]$Buff) { return @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${Buff}:*" }) }
function Gone([string]$Step, [string]$Buff) { return @(Get-KmcPlanEvents $Run $Step 'buff-' | Where-Object { [string]$_.buff -clike "${Buff}:*" }) }
function Offers([string]$Step, [switch]$Before) { return @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step 'rider' -Before:$Before) $offer) }
$neutral = Get-KmcPlanStrike $Run 'neutral' -Charge $false
# One blow of his: what it really adds to the weapon's damage over the neutral blow, beside the named bonuses, and the damage delivered from it.
function Adds($Strike, [int]$Challenge, [int]$Chain, [string]$What) {
    Assert-KmcPlanEqual ([int]$Strike.weapon.additional - [int]$neutral.weapon.additional) ($Challenge + $Chain) "The damage of $What over a blow at a foe without a mark"; Assert-KmcPlanEqual $Strike.weapon.statBonus $neutral.weapon.statBonus "The weapon's own bonus of $What"
    Assert-KmcPlanModifier $Strike.weapon.modifiers 'CavalierChallengeFeature' $Challenge 'UntypedStackable' "The damage of $What"; Assert-KmcPlanModifier $Strike.weapon.modifiers $spree $Chain 'Morale' "The damage of $What"; Assert-KmcPlanFactor $Strike 1 $What
}
# A foe's blow at him: what his armor class really loses, beside the chain's named penalty.
function Loses([string]$Step, [string]$By, [int]$All, [int]$Chain) {
    $s = Get-KmcPlanStrike $Run $Step -By $By -To 'rider' -Charge $false; Assert-KmcPlanEqual $s.roll.flatFooted $false "$Step flat-footed"; $own = @($s.roll.acSources | Where-Object { [string]$_.s -clike "${spree}:*" }); if ($own.Count -ne [int]($Chain -ne 0) -or ($own.Count -and $own[0].v -ne -$Chain)) { throw "$Step does not show the chain's $Chain." }
    Assert-KmcPlanEqual ([int](Get-KmcPlanState $Run 'neutral' 'rider' -Before).stats.AC - [int]$s.roll.ac) $All "the armor class lost in $Step"; return $s
}
# A blow of his that took the mark from positive hit points to 0 or fewer, ended it and gave the one offer for six seconds, with a foe to take it.
function Offered([string]$Step, [string]$Next) {
    $s = Get-KmcPlanStrike $Run $Step -Charge $false; if ([int]$s.deal.hp -gt 0 -or [int]$s.deal.hp + [int]$s.deal.damage -le 0) { throw "$Step did not bring down $($s.attack.to)." }; $given = @(Given $Step $offer); if ($given.Count -ne 1 -or $given[0].unit -cne 'rider' -or $given[0].caster -cne 'rider') { throw "$Step gave $($given.Count) offers." }; Assert-KmcPlanGiven $given[0] 6 "The offer of $Step"
    $ended = @(Gone $Step $mark | Where-Object { $_.unit -ceq $s.attack.to -and $_.caster -ceq 'rider' }); if ($ended.Count -ne 1 -or $ended[0].n -gt $given[0].n -or $given[0].n -gt $s.attack.n) { throw "The blow of $Step did not end the mark and give the offer itself." }
    $foe = @(Get-KmcPlanFoes $Run $s 'rider' 15 'riderMount' | Where-Object { $_.name -ceq $Next }); Assert-KmcPlanTrue ($foe.Count -eq 1 -and $foe[0].fit -and $foe[0].near) "$Next could not have been offered at $Step."; return $given[0]
}
function Declared([string]$Step, [string]$To, [int]$Cost, [bool]$Continues) {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run $Step).result.action 'Swift' "$Step action"; Assert-KmcPlanCost $Run $Step 'rider' 2; Assert-KmcPlanEqual ((Uses $Step -Before) - (Uses $Step)) $Cost "$Step daily uses"
    $marks = @(Given $Step $mark); if ($marks.Count -ne 1 -or $marks[0].unit -cne $To -or $marks[0].caster -cne 'rider') { throw "$Step did not mark $To." }; Assert-KmcPlanEqual @(Given $Step $spree).Count ([int]$Continues) "$Step chains"
}
# The very offer of that kill went in this cast, within its time, and none is left.
function Used([string]$Step, $Given) { $used = @(Gone $Step $offer); if ($used.Count -ne 1 -or $used[0].instance -ne $Given.instance -or [double]$used[0].seconds -le 0) { throw "$Step did not use the offer of $($Given.step) in its time." }; Assert-KmcPlanEqual @(Offers $Step).Count 0 "$Step offers left"; Assert-KmcPlanEqual @(Given $Step $offer).Count 0 "$Step new offers" }
Case 'C07A-2 the opener''s blow and those of three continuations do 5, 7, 9 and 11 more damage to the mark than a blow at a foe without one' {
    Adds $neutral 0 0 'the neutral blow'; $n = 0; foreach ($step in 'kill-a','kill-b','kill-c','strike-d') { Adds (Get-KmcPlanStrike $Run $step -Charge $false) 5 (2 * $n) $step; $n++ }; Adds (Get-KmcPlanStrike $Run 'kill-d' -Charge $false) 5 6 'kill-d'
}
Case 'C07A-2 at the third continuation his armor class is 6 lower against the mark and 8 lower against another foe, whom his blow hurts no more than before' { [void](Loses 'mark-strikes' 't-d' 6 6); [void](Loses 'other-strikes' 't-e' 8 6); Adds (Get-KmcPlanStrike $Run 'strike-e' -Charge $false) 0 0 'strike-e' }
Case 'C07A-1 each kill of his offers the foe beside it for six seconds, at the blow that ends the mark, and the continuation uses up that offer' {
    foreach ($row in @('kill-a','t-b','glorious-b'), @('kill-b','t-c','glorious-c'), @('kill-c','t-d','glorious-d')) { Assert-KmcPlanEqual (Get-KmcPlanRow $Run $row[2]).result.canTarget $true "$($row[2]) target"; Used $row[2] (Offered $row[0] $row[1]) }
}
Case 'C07A-2 the opener costs one daily use, a continuation none, and each one swift action and nothing else' { Declared 'challenge-a' 't-a' 1 $false; Declared 'glorious-b' 't-b' 0 $true; Declared 'glorious-c' 't-c' 0 $true; Declared 'glorious-d' 't-d' 0 $true }
Case 'C07A-3 while the next offer stands his armor class and his damage are as before the first Challenge' {
    $given = Offered 'kill-d' 't-e'; $in = Loses 'pending-strikes' 't-e' 0 0; $out = Get-KmcPlanStrike $Run 'pending-blow' -Charge $false -Opportunity; Adds $out 0 0 'the blow while the offer stands'
    # Both blows fell inside the offer's own life.
    foreach ($s in $in, $out) { if ($s.attack.n -lt $given.n -or [double]$s.attack.t -ge [double]$given.end) { throw 'A blow fell outside the offer''s time.' } }; foreach ($step in 'pending-strikes','pending-blow') { Assert-KmcPlanRunning (Get-KmcPlanState $Run $step 'rider') $given "The offer at $step"; Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $step 'rider') $spree).Count 0 "the chain at $step" }
}
Case 'C07A-3 a paid Challenge ends that offer and starts again at 5 damage and without a penalty' { Declared 'challenge-e' 't-e' 1 $false; Used 'challenge-e' (Offered 'kill-d' 't-e'); [void](Loses 'restart-strikes' 't-e' 0 0); Adds (Get-KmcPlanStrike $Run 'strike-again' -Charge $false) 5 0 'the blow after the paid Challenge' }
