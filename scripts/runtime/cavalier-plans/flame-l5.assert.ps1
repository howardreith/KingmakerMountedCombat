param($Run)
# Sprint 07A at level 5 in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md): the chain of Glorious Challenge with its numbers, and the kills that give none.
$offer = 'CavalierFlameOfferBuff'; $spree = 'CavalierFlameSpreeBuff'; $mark = 'CavalierChallengeBuff'; $pool = 'CavalierChallengeResource'
function Uses([string]$Step, [string]$Unit = 'rider', [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step $Unit -Before:$Before) $pool }
function Given([string]$Step, [string]$Buff) { return @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${Buff}:*" }) }
function Gone([string]$Step, [string]$Buff) { return @(Get-KmcPlanEvents $Run $Step 'buff-' | Where-Object { [string]$_.buff -clike "${Buff}:*" }) }
function Offers([string]$Step, [string]$Unit = 'rider') { return @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step $Unit) $offer).Count }
# The changes of life of a foe: the engine decides them at a later tick than the blow, perhaps in the next step.
function Falls([string]$Unit) { return @($Run.events | Where-Object { $_.k -ceq 'life' -and $_.unit -ceq $Unit }) }
# The blow of one unit that brought a foe from positive to 0 hit points or fewer, and the foe's fall after it.
function Felled([string]$Step, [string]$By = 'rider') {
    $s = Get-KmcPlanStrike $Run $Step -By $By -Charge $false; $fall = @(Falls $s.attack.to)
    if ($null -eq $s.deal -or [int](Get-KmcPlanState $Run $Step $s.attack.to -Before).hp -le 0 -or [int]$s.deal.hp -gt 0 -or $fall.Count -eq 0 -or $fall[0].state -ceq 'Conscious' -or $fall[0].n -lt $s.deal.n) { throw "$Step did not bring down $($s.attack.to)." }
    return $s
}
# His own blow against his mark: the Challenge's 5 and the chain's morale bonus in the weapon's damage.
function Numbers($Strike, [int]$Count, [bool]$Marked, [string]$What) {
    Assert-KmcPlanModifier $Strike.weapon.modifiers 'CavalierChallengeFeature' $(if ($Marked) { 5 } else { 0 }) 'UntypedStackable' "The damage of $What"; Assert-KmcPlanModifier $Strike.weapon.modifiers $spree $(if ($Marked) { 2 * $Count } else { 0 }) 'Morale' "The damage of $What"
    Assert-KmcPlanFactor $Strike 1 $What
}
# The offer of one kill: given once, at the blow, for six seconds, and the mark gone before the foe fell.
function Offered([string]$Step) {
    $s = Felled $Step; $given = @(Given $Step $offer); if ($given.Count -ne 1 -or $given[0].unit -cne 'rider' -or $given[0].caster -cne 'rider') { throw "$Step gave $($given.Count) offers." }; Assert-KmcPlanGiven $given[0] 6 "The offer of $Step"
    $ended = @(Gone $Step $mark | Where-Object { $_.unit -ceq $s.attack.to -and $_.caster -ceq 'rider' }); $fall = @(Falls $s.attack.to)[0]
    if ($ended.Count -ne 1 -or $ended[0].n -gt $s.attack.n -or $ended[0].n -gt $given[0].n -or $given[0].n -gt $s.attack.n -or $ended[0].n -gt $fall.n) { throw "The blow of $Step did not end the mark and give the offer itself." }
    return $given[0]
}
function None([string]$Step, [string]$Why) { Assert-KmcPlanEqual @(Given $Step $offer).Count 0 "offers of $Why"; Assert-KmcPlanEqual (Offers $Step) 0 "the offer after $Why" }
# One cast on one foe: a swift action, its mark, and the daily uses it cost.
function Declared([string]$Step, [string]$To, [int]$Cost, [bool]$Continues) {
    $row = Get-KmcPlanRow $Run $Step; $before = Get-KmcPlanState $Run $Step 'rider' -Before; $after = Get-KmcPlanState $Run $Step 'rider'; Assert-KmcPlanEqual $row.result.action 'Swift' "$Step action"; # The engine starts a swift command only when the swift action is free, and sets six seconds less the command's own time.
    Assert-KmcPlanTrue ([double]$after.actions[2] -gt 4 -and [double]$after.actions[2] -le 6 -and [double]$after.actions[2] -gt [double]$before.actions[2]) "$Step left a swift action of $($after.actions[2]) s."
    foreach ($i in 0,1) { if ([double]$after.actions[$i] -gt [double]$before.actions[$i]) { throw "$Step cost another action." } }
    Assert-KmcPlanEqual ((Uses $Step -Before) - (Uses $Step)) $Cost "$Step daily uses"; $marks = @(Given $Step $mark); if ($marks.Count -ne 1 -or $marks[0].unit -cne $To -or $marks[0].caster -cne 'rider') { throw "$Step did not mark $To." }
    $chain = @(Given $Step $spree); Assert-KmcPlanEqual $chain.Count ([int]$Continues) "$Step chains"; if ($Continues) { Assert-KmcPlanEqual $row.result.canTarget $true "$Step target"; Assert-KmcPlanEqual @(Gone $Step $offer).Count 1 "$Step offers used"; Assert-KmcPlanEqual (Offers $Step) 0 "$Step offers left" }
}
Case 'C07A-2 the opener and three continuations add 0, 2, 4 and 6 morale damage to the 5 of the Challenge on the mark' {
    Numbers (Felled 'kill-a') 0 $true 'the opener''s blow'; Numbers (Felled 'kill-b') 1 $true 'the first continuation''s blow'; Numbers (Felled 'kill-c') 2 $true 'the second continuation''s blow'; $s = Get-KmcPlanStrike $Run 'strike-d' -Charge $false; Numbers $s 3 $true 'the third continuation''s blow'
    $plain = Get-KmcPlanStrike $Run 'strike-e' -Charge $false; Assert-KmcPlanEqual ([int]$s.weapon.additional - [int]$plain.weapon.additional) 11 'the damage of the third continuation over the same blow at another foe'
}
Case 'C07A-2 at the third continuation his armor class is 6 lower against the mark and 8 lower against another foe, and the damage counts against the mark only' {
    Numbers (Get-KmcPlanStrike $Run 'strike-e' -Charge $false) 3 $false 'the blow at another foe'
    foreach ($row in @('mark-strikes','t-d',6), @('other-strikes','t-e',8)) {
        $s = Get-KmcPlanStrike $Run $row[0] -By $row[1] -To 'rider' -Charge $false; Assert-KmcPlanEqual $s.roll.flatFooted $false "$($row[0]) flat-footed"; $own = @($s.roll.acSources | Where-Object { [string]$_.s -clike "${spree}:*" })
        if ($own.Count -ne 1 -or $own[0].v -ne -6) { throw "$($row[0]) does not show the chain's 6." }; Assert-KmcPlanEqual ([int](Get-KmcPlanState $Run $row[0] 'rider' -Before).stats.AC - [int]$s.roll.ac) $row[2] "the armor class lost in $($row[0])"
    }
}
Case 'C07A-1 each kill of his offers the foe beside it for six seconds and ends the mark at the blow' {
    foreach ($pair in @('kill-a','glorious-b'), @('kill-b','glorious-c'), @('kill-c','glorious-d')) { $given = Offered $pair[0]; $used = @(Gone $pair[1] $offer); if ($used.Count -ne 1 -or $used[0].instance -ne $given.instance -or [double]$used[0].seconds -le 0) { throw "$($pair[1]) did not use the offer of $($pair[0]) in its time." } }
}
Case 'C07A-2 the opener costs one daily use, a continuation none, and each one swift action' {
    Declared 'challenge-a' 't-a' 1 $false; Declared 'glorious-b' 't-b' 0 $true; Declared 'glorious-c' 't-c' 0 $true; Declared 'glorious-d' 't-d' 0 $true
}
Case 'C07A-3 after the kill its bonus and penalty are gone while the next offer stands, and a paid Challenge starts again without them' {
    $s = Felled 'kill-d'; Numbers $s 3 $true 'the fourth kill'; $given = Offered 'kill-d'; $state = Get-KmcPlanState $Run 'seen-pending' 'rider'; Assert-KmcPlanRunning $state $given 'The offer'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs $state $spree).Count 0 'the chain while the offer stands'
    Declared 'challenge-e' 't-e' 1 $false; $used = @(Gone 'challenge-e' $offer); Assert-KmcPlanEqual $used.Count 1 'offers ended by the paid Challenge'; Assert-KmcPlanTrue ([double]$used[0].seconds -gt 0) 'The offer had run out before the paid Challenge.'
    Numbers (Get-KmcPlanStrike $Run 'strike-again' -Charge $false) 0 $true 'the blow after the paid Challenge'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'strike-again' 'rider') $spree).Count 0 'the chain after the paid Challenge'
}
Case 'C07A-3 on a mark two cavaliers share only the one who brought it down is offered the next foe' {
    $foe = Get-KmcPlanState $Run 'kill-f' 't-f' -Before; foreach ($by in 'rider','second') { Assert-KmcPlanEqual @(Get-KmcPlanBuffs $foe $mark $by).Count 1 "the mark of $by" }; [void](Offered 'kill-f'); Assert-KmcPlanEqual (Offers 'seen-offer') 1 'his offer'; Assert-KmcPlanEqual (Offers 'seen-offer' 'second') 0 'the other cavalier''s offer'
    Assert-KmcPlanEqual (@($Run.actors.second.sheet.orders) -join ',') 'Flame' 'the other cavalier''s order'
}
Case 'C07A-1 an offer he does not use runs out after six seconds of game time, a pause costs it nothing, and the ability is refused then' {
    $paused = @((Get-KmcPlanRow $Run 'pause').result.paused); Assert-KmcPlanEqual $paused[2] $true 'paused'; Assert-KmcPlanEqual $paused[1] $paused[0] 'the pause let time pass: the game time after it'; $row = Get-KmcPlanRow $Run 'pause'; Assert-KmcPlanTrue ([int]$row.done.f - [int]$row.f -ge 90) 'The pause was shorter than 90 frames.'; Assert-KmcPlanEqual (Offers 'seen-paused') 1 'offers after the pause'
    Assert-KmcPlanEnded $Run (Offered 'kill-f') 6 'The unused offer'; $row = Get-KmcPlanRow $Run 'glorious-late'
    if ($row.result.held -ne $true -or $row.result.available -ne $false -or $row.result.acted -ne $false -or $null -ne (Get-KmcPlanField $row.result 'command')) { throw 'The late continuation is not the refusal of a held ability.' }; Assert-KmcPlanEqual @(Given 'glorious-late' $mark).Count 0 'late marks'
}
Case 'C07A-3 a kill of his mark by an ally or by his own mount offers nothing' {
    foreach ($row in @('ally-g','main','seen-ally'), @('mount-i','riderMount','seen-mount')) { $s = Felled $row[0] $row[1]; Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $row[0] $s.attack.to -Before) $mark 'rider').Count 1 "the mark of $($row[0])"; None $row[2] $row[0]; Assert-KmcPlanEqual @(Given $row[0] $offer).Count 0 "offers of $($row[0])" }
}
Case 'C07A-3 his kill of another foe offers nothing and leaves the mark' { $s = Felled 'kill-j'; Numbers $s 0 $false 'the blow at another foe'; None 'seen-unrelated' 'kill-j'; Assert-KmcPlanEqual @(Given 'kill-j' $offer).Count 0 'offers of kill-j'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'seen-unrelated' 't-i') $mark 'rider').Count 1 'the mark' }
Case 'C07A-1 with the only other foe beyond 15 feet nothing is offered' {
    $s = Felled 'kill-k'; Numbers $s 0 $true 'the blow with no other foe near'; None 'seen-alone' 'kill-k'; Assert-KmcPlanEqual @(Given 'kill-k' $offer).Count 0 'offers of kill-k'; $at = $s.attack.standing; $away = [Math]::Sqrt([Math]::Pow($at.rider[0] - $at.'t-far'[0], 2) + [Math]::Pow($at.rider[1] - $at.'t-far'[1], 2))
    Assert-KmcPlanTrue ($away -gt 6.2 -and $away -lt 15 -and (Get-KmcPlanState $Run 'seen-alone' 't-far').life -ceq 'Conscious') "The other foe stood $away m away."
}
