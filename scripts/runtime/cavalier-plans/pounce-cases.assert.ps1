param($Run)
# The charged foe falls, or another reaction comes, in the middle of a charge with Pounce. The generic reader holds the declared change to its moment.
. (Join-Path $PSScriptRoot '../MountedPounceChecks.ps1')
# Nobody but the charged foe is struck by the pair in this step, reactions aside, and the second foe stood in the mount's reach.
function Assert-OnlyCharged([string]$Step, [string]$Foe) {
    $stray = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq $Step -and $_.by -cin 'rider','riderMount' -and -not $_.opportunity -and $_.to -cne $Foe })
    if ($stray.Count) { throw "$($stray[0].by) struck $($stray[0].to) in $Step." }
}
# Whether the mount reached the second foe where the charge ended, or in the moment of the declared change.
function Assert-SecondReached([string]$Step, [bool]$Reached) {
    $second = if ($Step -cin 'cut','fell-cooling','reaction') { 't-f' } elseif ($Step -ceq 'fell-first') { 't-side' } else { 't-b' }
    $result = (Get-KmcPlanRow $Run $Step).result; $rows = if ($null -ne (Get-KmcPlanField $result 'meanwhile')) { $result.meanwhile.others } else { $result.follow.others }
    Assert-KmcPlanEqual (Test-KmcPlanReached $rows $second) $Reached "$Step the mount reaches the second foe"
}
Case 'beside a second foe the Smilodon bites once and claws four times, all at the charged one' {
    Assert-PounceCharge $Run 'joint' $PounceSmilodon $true $true; Assert-OnlyCharged 'joint' 't-a'; Assert-SecondReached 'joint' $true
}
Case 'when the charged foe falls before the mount''s first blow and its action is back in time, it bites once at the second foe, an ordinary attack' {
    $blow = @(Get-PounceSwings $Run 'fell-first' 'riderMount'); Assert-KmcPlanEqual (Get-PounceKinds $blow) 'Bite' 'the late attack'; Assert-KmcPlanEqual $blow[0].to 't-side' 'its target'; Assert-SecondReached 'fell-first' $true
    Assert-PounceCooling $Run 'fell-first'; Assert-KmcPlanEqual (Get-KmcPlanState $Run 'fell-first' 't-three').life 'Dead' 'the charged foe'
}
Case 'a late Pounce of the Smilodon is the same one paid full attack' { Assert-PounceCharge $Run 'late' $PounceSmilodon $true $false; Assert-OnlyCharged 'late' 't-a' }
Case 'when the charged foe falls after three blows, the other claws are lost: none goes to the second foe' {
    Assert-KmcPlanEqual (Get-PouncePlan $Run 'cut').count 5 'planned blows'; Assert-OnlyCharged 'cut' 't-d'; Assert-KmcPlanEqual (Get-KmcPlanState $Run 'cut' 't-d').life 'Dead' 'the charged foe'
    Assert-SecondReached 'cut' $true
}
Case 'a mount that still recovers when the charged foe falls attacks nobody and pays nothing, though a second foe stands in its reach' {
    Assert-PounceCooling $Run 'fell-cooling'; Assert-SecondReached 'fell-cooling' $true; Assert-KmcPlanEqual @(Get-PounceSwings $Run 'fell-cooling' 'riderMount').Count 0 'the mount''s blows'
    # Its action was still away when the charge was over, or it would have had an attack for the second foe.
    if ([double]@((Get-KmcPlanState $Run 'fell-cooling' 'riderMount').actions)[0] -le 0) { throw 'The mount had its action back when the charge was over.' }
    if (@(Get-KmcPlanEvents $Run 'fell-cooling' 'command' @{ unit = 'riderMount' } | Where-Object { $_.type -cin 'MountedPairAttackCommand','UnitAttack' }).Count) { throw 'The mount began an attack.' }
}
Case 'a reaction in the middle of the Pounce has nothing of the charge and takes nothing from it' {
    Assert-PounceCharge $Run 'reaction' $PounceSmilodon $true $true; Assert-OnlyCharged 'reaction' 't-g'
    Assert-SecondReached 'reaction' $true; Assert-PounceReaction $Run 'reaction'
}
# Pounce where something else of the charge meets it.
Case 'an opening charge brings the whole Pounce although the mount''s own initiative has not come up' {
    $r = (Get-KmcPlanRow $Run 'opening').result; Assert-KmcPlanEqual $r.opening $true 'opened outside combat'; Assert-KmcPlanEqual (Get-KmcPlanField $r.start 'initiative') $false 'the mount''s initiative when it moved'
    Assert-PounceCharge $Run 'opening' $PounceSmilodon $true $true
    # Still waiting for it when its strike began. The exemption that lets it begin is over in the record of that start, so the strike paid like any other (the generic reader holds the payment).
    $own = Get-PounceEvent $Run 'opening' $r.alsoOrder 'start'; Assert-KmcPlanEqual $own.waiting $true 'the mount waits for its initiative at its strike'; Assert-KmcPlanEqual $own.free $false 'the exemption once it has started'; Assert-KmcPlanEqual (Get-PounceEvent $Run 'opening' $r.alsoOrder 'act').free $false 'the exemption at the blow'
}
Case 'Stop after three blows ends the Pounce: nothing is made up for and nothing is given back' {
    Assert-KmcPlanEqual (Get-PouncePlan $Run 'stopped').count 5 'planned blows'; Assert-KmcPlanEqual @(Get-PounceSwings $Run 'stopped' 'riderMount').Count 3 'blows'; Assert-PounceQuiet $Run 'stopped' 'rested' 't-three'
}
Case 'when both have Pounce each makes its own full attack and pays once' {
    Assert-PounceCharge $Run 'both' $PounceSmilodon $true $true 3; Assert-KmcPlanEqual @(Assert-KmcPlanChargePaid $Run 'both').Count 3 'the blows his ability paid'
}
Case 'a staggered Smilodon bites once' { Assert-PounceCharge $Run 'staggered' 'Bite' $false $true; $p = Get-PouncePlan $Run 'staggered'; Assert-KmcPlanEqual $p.feature $true 'the feature'; Assert-KmcPlanEqual $p.staggered $true 'staggered' }
# On turns, with the mount first in initiative.
# Every blow of a charge fell in one turn, the rider's own, and each of the two paid one whole Standard action in it.
function Get-ChargeTurn([string]$Step) {
    $turns = @(@(Get-PounceSwings $Run $Step 'rider') + @(Get-PounceSwings $Run $Step 'riderMount') | ForEach-Object { @(Get-KmcPlanField $_ 'turn') -join '/' } | Select-Object -Unique)
    if ($turns.Count -ne 1 -or $turns[0].Split('/')[1] -cne 'rider') { throw "The blows of $Step fell in the turn(s) $($turns -join ', ')." }
    Assert-KmcPlanEqual (Get-KmcPlanState $Run $Step 'riderMount' -Before).actions[0] 0 "$Step mount's Standard before"; Assert-KmcPlanEqual (Get-KmcPlanState $Run $Step 'riderMount').actions[0] 6 "$Step mount's Standard after"
    return $turns[0]
}
$turn = @{}
Case 'with the mount first in initiative the rider''s turn still brings one blow of his and the Smilodon''s five' {
    Assert-PounceInitiative $Run 'mount-first' $true
    [void](Assert-KmcPlanChargePaid $Run 'mount-first'); Assert-PounceCharge $Run 'mount-first' $PounceSmilodon $true $true; $turn.first = Get-ChargeTurn 'mount-first'
}
Case 'on a turn with Pounce on both each makes its own full attack and pays once' {
    $rider = @(Assert-KmcPlanChargePaid $Run 'turn-again'); Assert-PounceCharge $Run 'turn-again' $PounceSmilodon $true $true 3; $turn.both = Get-ChargeTurn 'turn-again'
    Assert-KmcPlanEqual $rider.Count 3 'the blows his ability paid'; Assert-PounceTurns $Run 'mount-first' 'turn-again'
    if ([int]$turn.both.Split('/')[0] -ne [int]$turn.first.Split('/')[0] + 1) { throw "The next charge was in the turn $($turn.both) after $($turn.first)." }
}
Case 'after a ride the mount''s ordinary attack has neither Pounce nor the bonus of a charge' {
    $ride = [Math]::Abs([double](Get-KmcPlanState $Run 'ride' 'riderMount').at[0] - [double](Get-KmcPlanState $Run 'ride' 'riderMount' -Before).at[0]) + [Math]::Abs([double](Get-KmcPlanState $Run 'ride' 'riderMount').at[2] - [double](Get-KmcPlanState $Run 'ride' 'riderMount' -Before).at[2])
    if ($ride -lt 1.5) { throw "The mount rode $ride m." }
    $blows = @(Assert-PounceOrdinary $Run @('hit','own','stop') 't-turns'); if ($blows.Count -ne 1 -or $blows[0].full -ne $false) { throw "After its ride the mount made $($blows.Count) blow(s), full $($blows[0].full)." }
    Assert-PounceTurns $Run 'turn-again' 'hit' -Later
    if ([int]@($blows[0].turn)[0] -ne [int]$turn.both.Split('/')[0] + 1) { throw 'The ordinary attack was not in the next turn.' }
}
Case 'the bull rush waits for the last claw and comes once' {
    Assert-PounceCharge $Run 'rush' $PounceSmilodon $true $true
    $m = @(Get-KmcPlanEvents $Run 'rush' 'maneuver' | Where-Object { $_.by -ceq 'rider' }); $last = (Get-PounceSwings $Run 'rush' 'riderMount')[-1]
    if ($m.Count -ne 1 -or $m[0].type -cne 'BullRush' -or $m[0].to -cne 't-rush' -or $m[0].success -ne $true) { throw 'Not one bull rush.' }
    if ($m[0].n -le $last.n) { throw 'The bull rush came before the last blow of the mount.' }
    $at = @((Get-KmcPlanState $Run 'seen-rush' 't-rush').at); $pushed = [Math]::Sqrt([Math]::Pow([double]$at[0] - $m[0].before.'t-rush'[0], 2) + [Math]::Pow([double]$at[2] - $m[0].before.'t-rush'[1], 2)); if ($pushed -le 1.2) { throw "The target moved $pushed m." }
}
