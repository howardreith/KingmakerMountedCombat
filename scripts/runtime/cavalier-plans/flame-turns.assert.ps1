param($Run)
# Sprint 07A and 07B in turn-based combat at level 8 (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Game time stands still inside a turn: what a turn
# holds is read from its own states, what ends with a turn from the turn in which it went.
$offer = 'CavalierFlameOfferBuff'; $spree = 'CavalierFlameSpreeBuff'; $mark = 'CavalierChallengeBuff'; $use = 'CavalierFlameDauntingUse'; $owed = 'MountedCombatOwedBuff'
function Given([string]$Step, [string]$Buff) { return @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${Buff}:*" }) }
function Uses([string]$Step, [string]$Pool, [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step 'rider' -Before:$Before) $Pool }
function Swift([string]$Step, [switch]$Before) { return [double](Get-KmcPlanState $Run $Step 'rider' -Before:$Before).actions[2] }
function Offers([string]$Step) { return @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step 'rider') $offer) }
function Turn($Event) { $turn = @(Get-KmcPlanField $Event 'turn'); if ($turn.Count -ne 3) { throw "Event $($Event.n) was not in turn-based combat." }; return [string]$turn[1] }
# A confirmed critical of the rider whose damage the multiplier explains.
function Critical([string]$Step, [switch]$Opportunity) { $s = Get-KmcPlanStrike $Run $Step -By 'rider' -Charge $false -Opportunity:$Opportunity; Assert-KmcPlanEqual $s.roll.confirmed $true "$Step critical"; Assert-KmcPlanFactor $s ([int]$s.roll.multiplier) $Step; return $s }
# The critical took its mark from positive to 0 hit points or fewer, ended the mark and gave the one offer, for the turn and the next round.
function Offered([string]$Step) {
    $s = Critical $Step; if ([int](Get-KmcPlanState $Run $Step $s.attack.to -Before).hp -le 0 -or [int]$s.deal.hp -gt 0) { throw "$Step did not bring down its mark." }
    $given = @(Given $Step $offer); Assert-KmcPlanEqual $given.Count 1 "$Step offers"; Assert-KmcPlanGiven $given[0] 12 "The offer of $Step"; Assert-KmcPlanEqual (Turn $given[0]) 'rider' "the turn of $Step"
    $ended = @(Get-KmcPlanEvents $Run $Step 'buff-' | Where-Object { [string]$_.buff -clike "${mark}:*" -and $_.unit -ceq $s.attack.to }); if ($ended.Count -ne 1 -or $ended[0].n -gt $given[0].n -or $given[0].n -gt $s.attack.n) { throw "The blow of $Step did not end the mark and give the offer itself." }
    return $given[0]
}
# Daunting Success: one native check for each of these foes after the critical, each demoralized, the one use of the fight gone.
function Daunted([string]$Step, $Strike, [string[]]$Foes) {
    $checks = @(Get-KmcPlanEvents $Run $Step 'skill' @{ by = 'rider'; stat = 'CheckIntimidate' }); if ($checks.Count -ne $Foes.Count -or @($checks | Where-Object { $_.passed -ne $true -or $_.n -lt $Strike.roll.n }).Count) { throw "$Step made $($checks.Count) demoralize checks, not $($Foes.Count) that succeeded." }
    if ((@(Given $Step 'Shaken' | Where-Object { $_.caster -ceq 'rider' } | ForEach-Object { [string]$_.unit } | Sort-Object) -join ',') -cne (@($Foes | Sort-Object) -join ',')) { throw "$Step did not demoralize $($Foes -join ',')." }
    Assert-KmcPlanEqual (Uses $Step $use -Before) 1 "$Step uses before"; Assert-KmcPlanEqual (Uses $Step $use) 0 "$Step uses after"
}
Case 'C07B-2 his critical that fells the mark demoralizes the standing foe once for that turn''s swift action, and the offer stands beside it' {
    $given = Offered 'crit-two'; Daunted 'crit-two' (Critical 'crit-two') @('t-side'); Assert-KmcPlanEqual (Swift 'crit-two' -Before) 0 'the swift action before'; Assert-KmcPlanEqual (Swift 'crit-two') 6 'the swift action after'
    foreach ($step in 'seen-two','seen-main') { Assert-KmcPlanEqual @(Offers $step).Count 1 "offers at $step"; Assert-KmcPlanRunning (Get-KmcPlanState $Run $step 'rider') $given 'The offer' }
}
Case 'C07A-1 he uses the offer in his next turn for that turn''s swift action, and the chain counts one' {
    $row = Get-KmcPlanRow $Run 'glorious-three'; Assert-KmcPlanEqual $row.result.action 'Swift' 'action'; Assert-KmcPlanEqual (Swift 'glorious-three' -Before) 0 'the swift action before'; Assert-KmcPlanEqual (Swift 'glorious-three') 6 'the swift action after'
    Assert-KmcPlanEqual (Uses 'glorious-three' 'CavalierChallengeResource') (Uses 'glorious-three' 'CavalierChallengeResource' -Before) 'daily uses'
    $marks = @(Given 'glorious-three' $mark); if ($marks.Count -ne 1 -or $marks[0].unit -cne 't-side' -or (Turn $marks[0]) -cne 'rider' -or @($marks[0].turn)[0] -le @((Offered 'crit-two').turn)[0]) { throw 'The continuation is not one mark in his next turn.' }
    $s = Get-KmcPlanStrike $Run 'strike-three' -Charge $false; Assert-KmcPlanModifier $s.weapon.modifiers $spree 2 'Morale' 'The damage of the continuation'; Assert-KmcPlanModifier $s.weapon.modifiers 'CavalierChallengeFeature' 8 'UntypedStackable' 'The damage of the continuation'; Assert-KmcPlanFactor $s 1 'The continuation'
    Assert-KmcPlanEqual ([int]$s.weapon.additional - [int](Get-KmcPlanStrike $Run 'strike-four' -Charge $false).weapon.additional) 10 'the damage over the same blow at a foe without a mark'
}
Case 'C07B-2 a critical off his turn demoralizes both foes, and his next turn starts without its swift action' {
    $s = Critical 'crit-ally' -Opportunity; Assert-KmcPlanEqual (Turn $s.attack) 'main' 'the turn of the critical'; Daunted 'crit-ally' $s @('t-foe','t-near')
    Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'seen-ally' 'rider') $owed).Count 1 'the borrowed action'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'seen-five' 'rider') $owed).Count 0 'the debt in his turn'; Assert-KmcPlanEqual (Swift 'seen-five') 6 'the swift action of his next turn'
    Assert-KmcPlanEqual ([double](Get-KmcPlanState $Run 'seen-five' 'rider').actions[0]) 0 'the standard action of his next turn'
}
Case 'C07B-2 with the preference off a critical demoralizes nobody and costs nothing' {
    $s = Critical 'crit-six'; Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'crit-six' 'skill' @{ stat = 'CheckIntimidate' }).Count 0 'checks'; Assert-KmcPlanEqual @(Given 'crit-six' 'Shaken').Count 0 'demoralizations'; Assert-KmcPlanEqual (Uses 'crit-six' $use) 1 'uses'
    Assert-KmcPlanEqual @($s.attack.toggles | Where-Object { [string]$_[0] -clike 'CavalierFlameDauntingToggle:*' }).Count 0 'the preference at the critical'; Assert-KmcPlanEqual @((Critical 'crit-two').attack.toggles | Where-Object { [string]$_[0] -clike 'CavalierFlameDauntingToggle:*' }).Count 1 'the preference at the first critical'
}
Case 'C07A-1 mounted, an unused offer stands through the others'' turns and all of his next turn, and is gone when the turn after it begins' {
    Assert-KmcPlanTrue ($null -ne (Get-KmcPlanRow $Run 'mount-one').result.pair) 'He was not mounted.'; $given = Offered 'crit-six'
    foreach ($step in 'seen-between','seen-seven') { Assert-KmcPlanRunning (Get-KmcPlanState $Run $step 'rider') $given "The offer at $step" }
    $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $given.instance }); $ended = Get-KmcPlanRow $Run 'end-seven'
    if ($gone.Count -ne 1 -or $gone[0].n -le $ended.events -or (Turn $gone[0]) -ceq 'rider' -or (Turn $gone[0]) -ceq 'riderMount' -or @($gone[0].turn)[2] -lt @($given.turn)[2] + 5.9) { throw 'The offer did not go with the first turn after his next one.' }
    Assert-KmcPlanEqual @(Offers 'seen-after').Count 0 'offers after'; $late = (Get-KmcPlanRow $Run 'glorious-after').result; if ($late.held -ne $true -or $late.available -ne $false -or $late.acted -ne $false) { throw 'The late continuation is not the refusal of a held ability.' }
}
