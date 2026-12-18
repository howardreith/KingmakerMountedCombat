param($Run)
# Sprint 04A on one rider at level 10, then 11 (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The mammoth's armor and maneuver defense are
# raised so that the forced dice decide: 12 and 17 hit, 1 confirms nothing, a maneuver 20 succeeds and a 1 fails.
function Off([string]$Step) { if (@(Get-KmcPlanEvents $Run $Step 'maneuver').Count) { throw "A maneuver was rolled in $Step." } }
function Standing([string]$Step, [string]$Target) {
    if ((Get-KmcPlanState $Run $Step $Target).prone -ne $false -or @(Get-KmcPlanEvents $Run $Step 'prone').Count) { throw "$Target was knocked down in $Step." }
}
# One native check by the rider against the target, sourced by Mighty Charge, that provokes nothing.
function Check([string]$Step, [string]$Type, [bool]$Success) {
    $s = Get-KmcPlanStrike $Run $Step
    Assert-KmcPlanEqual $s.roll.hit $true 'the strike'
    if ($s.maneuvers.Count -ne 1 -or @(Get-KmcPlanEvents $Run $Step 'maneuver').Count -ne 1) { throw "Not exactly one maneuver in $Step." }
    $m = $s.maneuvers[0]
    Assert-KmcPlanEqual $m.type $Type 'maneuver'; Assert-KmcPlanEqual $m.to $s.attack.to 'maneuver target'; Assert-KmcPlanEqual $m.success $Success 'maneuver outcome'
    Assert-KmcPlanTrue ([string]$m.source -clike 'CavalierMightyChargeFeature:*') 'The maneuver is not Mighty Charge''s.'
    Assert-KmcPlanTrue ($m.n -gt $s.deal.n) 'The maneuver came before the delivered strike.'
    Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run $Step 'aoo').Count 0 'opportunity attacks'
    return $s
}
Case 'C04A-1 level 10 keeps the native threat range' {
    Assert-KmcPlanEqual $Run.actors.rider.sheet.level 10 'level'
    $s = Get-KmcPlanStrike $Run 'charge-ten'
    Assert-KmcPlanEqual $s.weapon.nativeEdge 19 'native edge'; Assert-KmcPlanEqual $s.weapon.edge 19 'edge'; Assert-KmcPlanEqual $s.weapon.doubleEdge $false 'doubled'
    Assert-KmcPlanEqual (Get-KmcPlanDie $s.roll.d20) 17 'die'; Assert-KmcPlanEqual $s.roll.hit $true 'hit'; Assert-KmcPlanEqual $s.roll.threat $false 'threat'
    Off 'charge-ten'
}
Case 'C04A-1 level 11 doubles it for the charge strike' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'level-11').result.sheet.level 11 'level'
    $s = Get-KmcPlanStrike $Run 'charge-off'
    Assert-KmcPlanEqual $s.weapon.nativeEdge 19 'native edge'; Assert-KmcPlanEqual $s.weapon.edge 17 'edge'; Assert-KmcPlanEqual $s.weapon.edgeBonus 0 'edge bonus'
    Assert-KmcPlanEqual (Get-KmcPlanDie $s.roll.d20) 17 'die'; Assert-KmcPlanEqual $s.roll.threat $true 'threat'; Assert-KmcPlanEqual $s.roll.confirmed $false 'confirmation'
    foreach ($e in @($Run.events | Where-Object { $_.k -ceq 'weapon' -and -not ($_.by -ceq 'rider' -and [string]$_.step -clike 'charge-*') })) { Assert-KmcPlanEqual $e.edge $e.nativeEdge "the edge of $($e.by)" }
}
Case 'C04A-2 Off attempts nothing' { foreach ($step in 'charge-off','charge-after') { Assert-KmcPlanEqual (Get-KmcPlanStrike $Run $step).roll.hit $true 'hit'; Off $step } }
Case 'C04A-2 Trip knocks a legal target down once' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'spawn-trip').result.target.canProne $true 'legal target'
    [void](Check 'charge-trip' 'Trip' $true)
    Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'charge-trip' 'prone' @{ unit = 't-trip'; by = 'rider' }).Count 1 'knock down events'
    Assert-KmcPlanEqual (Get-KmcPlanState $Run 'charge-trip' 't-trip').prone $true 'prone'
}
Case 'C04A-2 a failed trip leaves the strike intact' { $s = Check 'charge-tripfails' 'Trip' $false; Standing 'charge-tripfails' 't-tripfails'; Assert-KmcPlanFactor $s 1 'the strike' }
Case 'C04A-2 an immune target is not attempted' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'spawn-tripimmune').result.target.canProne $false 'immune target'
    $s = Get-KmcPlanStrike $Run 'charge-tripimmune'
    Assert-KmcPlanEqual $s.roll.hit $true 'hit'; Off 'charge-tripimmune'; Standing 'charge-tripimmune' 't-tripimmune'; Assert-KmcPlanFactor $s 1 'the strike'
}
Case 'C04A-2 a miss attempts nothing' { $s = Get-KmcPlanStrike $Run 'charge-tripmiss'; Assert-KmcPlanEqual $s.roll.hit $false 'hit'; Off 'charge-tripmiss'; Standing 'charge-tripmiss' 't-tripmiss' }
Case 'C04A-2 Bull Rush pushes the target and moves nobody else' {
    [void](Check 'charge-rush' 'BullRush' $true); Standing 'charge-rush' 't-rush'
    # From where the hostile stood when the charge was ordered; the pair must stay where the charge left it.
    function Gap($A, $B) { return [Math]::Sqrt([Math]::Pow([double]$A.at[0] - [double]$B.at[0], 2) + [Math]::Pow([double]$A.at[2] - [double]$B.at[2], 2)) }
    Assert-KmcPlanTrue ((Gap (Get-KmcPlanState $Run 'charge-rush' 't-rush' -Before) (Get-KmcPlanState $Run 'seen-rush' 't-rush')) -gt 2.0) 'The target was not pushed.'
    foreach ($unit in 'rider','riderMount') { Assert-KmcPlanTrue ((Gap (Get-KmcPlanState $Run 'charge-rush' $unit) (Get-KmcPlanState $Run 'seen-rush' $unit)) -lt 0.25) "$unit moved with the bull rush." }
}
Case 'C04A-2 the two preferences exclude each other' {
    $on = @((Get-KmcPlanState $Run 'trip-on' 'rider').toggles | Where-Object { [string]$_ -clike 'CavalierMightyCharge*' })
    Assert-KmcPlanEqual ($on -join ',') 'CavalierMightyChargeTripToggle:ec6d76d48e70963ed378f2716e4797ed' 'the first preference'
    $on = @((Get-KmcPlanState $Run 'rush-on' 'rider').toggles | Where-Object { [string]$_ -clike 'CavalierMightyCharge*' })
    Assert-KmcPlanEqual ($on -join ',') 'CavalierMightyChargeBullRushToggle:89ef64ef7634f5488f1e265b08ee635f' 'the second preference'
    Assert-KmcPlanEqual @((Get-KmcPlanState $Run 'rush-off' 'rider').toggles | Where-Object { [string]$_ -clike 'CavalierMightyCharge*' }).Count 0 'preferences after both were off'
}
