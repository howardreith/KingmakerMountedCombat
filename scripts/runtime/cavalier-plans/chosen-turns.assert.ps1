param($Run)
# A Cavalier's own Bear in turn-based combat (scripts/runtime/Assert-ChosenCompanion.ps1). The ride and the turns are read by the shared rules of rides
# inside a turn (scripts/runtime/TurnWalkChecks.ps1).
. (Join-Path $PSScriptRoot '../Assert-ChosenCompanion.ps1'); . (Join-Path $PSScriptRoot '../TurnWalkChecks.ps1')
$pet = 'a207eff7953731b44acf1a3fa4354c2d'; $seatOf = 'medium-humanoid-bear-v1'; $id = [string]$Run.units.riderMount.id; $turn = @{}
if (@($Run.plan.steps | Where-Object { $_.do -ceq 'inject' -and ($null -ne (Get-KmcPlanField $_ 'fact') -or $_.unit -cne 'rider') }).Count) { throw 'The plan itself gives something.' }
Case "the six orders' list offers the eleven animals and the Bear is taken" { Assert-ChosenHire $Run 'rider' }
Case 'he mounts the Bear he chose' {
    $pair = (Get-KmcPlanRow $Run 'mount').result.pair; if ([string]$pair.mount -cne $id -or [string]$pair.rider -cne [string]$Run.units.rider.id) { throw 'Another pair was mounted.' }
    # The first look can fall into the moment in which the Bear is still drawn growing: its saddle is then held to the later look, and the seat itself is judged there.
    $seen = Get-BarebackSeat $Run 'seen'; $fought = Get-BarebackSeat $Run 'fought'
    foreach ($row in $seen,$fought) { if ([string]$row.companion.id -cne $id) { throw 'A look shows another animal.' } }
    [void](Test-BarebackRule $fought 'fought' 'Bear' $pet 'Medium'); Assert-BarebackSeated $fought 'fought' $seatOf
    $grown = Get-ChosenGrownRow $seen $fought 'seen'; [void](Test-BarebackRule $grown 'seen' 'Bear' $pet 'Medium'); if ([object]::ReferenceEquals($grown, $seen)) { Assert-BarebackSeated $seen 'seen' $seatOf }
    if ($seen.mounted -ne $true -or $seen.poseHealthy -ne $true -or $seen.poseFailure -or $seen.poseProfile -cne $seatOf -or $seen.companion.pairProfile -cne $seatOf) { throw 'He did not sit on the Bear at the first look.' }
}
Case 'a ride inside his own turn costs the Bear its move action' { $turn.ride = Assert-TurnWalk 'ride' 3 }
Case 'an attack from the saddle on the next turn costs one standard action' {
    Assert-ChosenPaidAttack $Run 'hit' 'rider' 't-chosen'
    $turn.hit = Get-TurnOf 'hit'; if ($turn.hit -ceq $turn.ride) { throw 'The ride and the attack were in one turn.' }
}
Case 'he dismounts beside the same Bear' { $end = Get-BarebackSeat $Run 'end'; if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $end.mounted -ne $false -or [string]$end.companion.id -cne $id -or $Run.finish.mounted -ne 0) { throw 'He did not end on foot beside the same animal.' } }
