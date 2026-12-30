param($Run)
# Pounce in turn-based combat with the mount first in initiative (scripts/runtime/MountedPounceChecks.ps1).
. (Join-Path $PSScriptRoot '../MountedPounceChecks.ps1')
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
Case 'when both have Pounce each makes its own full attack and pays once' {
    $rider = @(Assert-KmcPlanChargePaid $Run 'both'); Assert-PounceCharge $Run 'both' $PounceSmilodon $true $true 2; $turn.both = Get-ChargeTurn 'both'
    Assert-KmcPlanEqual $rider.Count 2 'the blows his ability paid'; Assert-PounceTurns $Run 'mount-first' 'both'
    if ([int]$turn.both.Split('/')[0] -ne [int]$turn.first.Split('/')[0] + 1) { throw "The next charge was in the turn $($turn.both) after $($turn.first)." }
}
Case 'after a ride the mount''s ordinary attack has neither Pounce nor the bonus of a charge' {
    $ride = [Math]::Abs([double](Get-KmcPlanState $Run 'ride' 'riderMount').at[0] - [double](Get-KmcPlanState $Run 'ride' 'riderMount' -Before).at[0]) + [Math]::Abs([double](Get-KmcPlanState $Run 'ride' 'riderMount').at[2] - [double](Get-KmcPlanState $Run 'ride' 'riderMount' -Before).at[2])
    if ($ride -lt 1.5) { throw "The mount rode $ride m." }
    $blows = @(Assert-PounceOrdinary $Run @('hit','own','stop') 't-turns'); if ($blows.Count -ne 1 -or $blows[0].full -ne $false) { throw "After its ride the mount made $($blows.Count) blow(s), full $($blows[0].full)." }
    Assert-PounceTurns $Run 'both' 'hit' -Later
    if ([int]@($blows[0].turn)[0] -ne [int]$turn.both.Split('/')[0] + 1) { throw 'The ordinary attack was not in the next turn.' }
}
