param($Run)
# The orders during a mounted charge (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The generic reader has already held the whole sequence of
# "during" (Assert-KmcPlanDuring): Stop, the ride after it, the click, the wait, the two strikes, the one walk and its end.
$row = Get-KmcPlanRow $Run 'charge-hold'; $during = $row.result.during
Case 'Q04 Stop during the ride leaves the charge alone, and it ends in its one strike, paid once' {
    $strike = Get-KmcPlanStrike $Run 'charge-hold'
    Assert-KmcPlanTrue ($strike.attack.f -gt $during.stop.frame) 'The strike came before Stop.'
    Assert-KmcPlanModifier $strike.roll.modifiers 'ChargeBuff' 2 'None' 'The attack roll after Stop'
    $act = @(Get-KmcPlanEvents $Run 'charge-hold' 'command' @{ command = $row.result.command; phase = 'act' }); $paid = @($act[0].paid)
    if ($act.Count -ne 1 -or $paid.Count -ne 3 -or [Math]::Abs([double]$paid[0] - 6) -gt 0.15) { throw "The charge paid $($paid -join '/')." }
    Assert-KmcPlanMountPaid $Run 'charge-hold' $strike.attack
}
Case 'Q04 a ground order given during the ride waits for the strikes and is then done once' {
    if (@(Get-KmcPlanEvents $Run 'charge-hold' 'attack' @{ by = 't-hold' }).Count) { throw 'The hostile answered the walk away.' }
    # The pair is still there when nobody has ordered it anything more, and the strikes stay the only ones.
    $at = (Get-KmcPlanState $Run 'seen' 'riderMount').at; $from = $during.from
    $gap = [Math]::Sqrt([Math]::Pow([double]$at[0] - [double]$from[0], 2) + [Math]::Pow([double]$at[2] - [double]$from[2], 2))
    Assert-KmcPlanTrue ($gap -le 1.6) "The pair stands $gap m from where its ride began."
    foreach ($step in 'seen','clear') { if (@(Get-KmcPlanEvents $Run $step 'attack').Count) { throw "Somebody attacked in $step." } }
}
