param($Run)
# Sprint 04A on one rider at level 10, then 11 (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Each target's defenses are fitted to the rider's
# own bonuses when it is created, so the declared dice decide: 16 to 18 hit, 1 misses or confirms nothing, a maneuver 14 or 20 succeeds and a 1 fails.
# The rider's maneuver preference as it stood at the strike itself: switched on and running, or neither for both.
function Strike([string]$Step, [string]$Preference, [bool]$Hits = $true, [bool]$Charge = $true) {
    $s = Get-KmcPlanStrike $Run $Step -Charge $Charge
    $held = (@($s.attack.toggles | Where-Object { [string]$_[0] -clike 'CavalierMightyCharge*' } | ForEach-Object { "$((Get-KmcPlanGuid $_[0])) on=$($_[1]) running=$($_[2])" }) -join ', ')
    $want = switch ($Preference) { 'Trip' { 'ec6d76d48e70963ed378f2716e4797ed on=True running=True' } 'BullRush' { '89ef64ef7634f5488f1e265b08ee635f on=True running=True' } 'Off' { '' } }
    Assert-KmcPlanEqual $held $want "$Step preference at the strike"
    Assert-KmcPlanEqual $s.roll.hit $Hits "$Step hit"; if ($Hits) { Assert-KmcPlanFactor $s 1 $Step -Added $(if ($Charge) { Get-KmcPlanMastery $Run $Step } else { 0 }) }
    return $s
}
function Off([string]$Step) {
    if (@(Get-KmcPlanEvents $Run $Step 'maneuver').Count -or @(Get-KmcPlanEvents $Run $Step 'die' @{ roll = 'maneuver' }).Count) { throw "A maneuver was rolled in $Step." }
    if (@(Get-KmcPlanEvents $Run $Step 'prone').Count) { throw "Somebody was knocked down in $Step." }
}
function Standing([string]$Step, [string]$Target) { if ((Get-KmcPlanState $Run $Step $Target).prone -ne $false -or @(Get-KmcPlanEvents $Run $Step 'prone').Count) { throw "$Target was knocked down in $Step." } }
function Range($Strike, [int]$Edge, [bool]$Doubled, [int]$Die, [string]$What) {
    Assert-KmcPlanEqual $Strike.roll.nativeEdge 19 "$What native edge"; Assert-KmcPlanEqual $Strike.roll.edge $Edge "$What edge"; Assert-KmcPlanEqual $Strike.roll.edgeBonus 0 "$What edge bonus"
    Assert-KmcPlanEqual $Strike.roll.doubleEdge $Doubled "$What doubled"; Assert-KmcPlanEqual (Get-KmcPlanDie $Strike.roll.d20) $Die "$What die"
}
# One native check by the rider against the struck target, sourced by Mighty Charge, after the delivered strike. It provokes nothing, moves
# nobody but its target, and changes no action or reaction.
function Check([string]$Step, [string]$Type, [bool]$Success) {
    $s = Strike $Step $Type; $to = [string]$s.attack.to
    if ($s.maneuvers.Count -ne 1 -or @(Get-KmcPlanEvents $Run $Step 'maneuver').Count -ne 1) { throw "Not exactly one maneuver in $Step." }
    $m = $s.maneuvers[0]
    Assert-KmcPlanEqual $m.type $Type 'maneuver'; Assert-KmcPlanEqual $m.to $to 'maneuver target'; Assert-KmcPlanEqual $m.success $Success 'maneuver outcome'; Assert-KmcPlanEqual $m.autoFail $false 'automatic failure'
    Assert-KmcPlanTrue ([string]$m.source -clike 'CavalierMightyChargeFeature:*') 'The maneuver is not Mighty Charge''s.'
    Assert-KmcPlanTrue ($m.n -gt $s.attack.n) 'The maneuver came before the finished strike.'
    foreach ($unit in 'rider','riderMount',$to) {
        $a = @($s.attack.standing.$unit); $b = @($m.before.$unit); $c = @($m.standing.$unit)
        if ($a.Count -ne 6 -or $b.Count -ne 6 -or $c.Count -ne 6) { throw "$Step records no place and actions of $unit." }
        # Between the finished attack and the maneuver nobody moves and no cooldown drops or reaction returns; the maneuver itself changes nothing.
        for ($i = 0; $i -lt 6; $i++) {
            # A bull rush waits for the mount's blow, so an action's own time runs on until then; nothing more comes back.
            $ran = if ($Type -ceq 'BullRush') { [double]$m.t - [double]$s.attack.t } else { 0 }
            $between = [double]$b[$i] - [double]$a[$i]; # The pair may still come to rest from its charge until then; the foe stands.
            $still = if ($Type -ceq 'BullRush' -and $unit -cne $to) { 0.5 } else { 0.002 }
            $changed = if ($i -lt 2) { [Math]::Abs($between) -gt $still } elseif ($i -lt 5) { $between -lt -0.002 - $ran } else { $between -gt 0 }
            if ($changed -or [Math]::Abs([double]$c[$i] - [double]$b[$i]) -gt 0.002) { throw "The maneuver in $Step changed the place or actions of $unit at once." }
        }
    }
    # Afterwards an action cooldown only runs down with the game's own time; a returned action would have dropped it at once.
    foreach ($unit in 'rider','riderMount') {
        $state = Get-KmcPlanState $Run $Step $unit; $spent = [double]$state.t - [double]$m.t
        foreach ($i in 0,1,2) { Assert-KmcPlanTrue ([double]$state.actions[$i] -ge [double]$m.standing.$unit[$i + 2] - $spent - 0.5) "$unit got an action back in $Step." }
    }
    Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run $Step 'aoo').Count 0 'opportunity attacks'
    return $s
}
Case 'C04A-1 level 10 keeps the native threat range' {
    Assert-KmcPlanEqual $Run.actors.rider.sheet.level 10 'level'
    $s = Strike 'charge-ten' 'Off'; Range $s 19 $false 17 'charge-ten'; Assert-KmcPlanEqual $s.roll.threat $false 'threat'; Off 'charge-ten'
}
Case 'C04A-1 level 11 doubles it for the charge strike' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'level-11').result.sheet.level 11 'level'
    $s = Strike 'charge-off' 'Off'; Range $s 17 $true 17 'charge-off'; Assert-KmcPlanEqual $s.roll.threat $true 'threat'; Assert-KmcPlanEqual $s.roll.confirmed $false 'confirmation'
    foreach ($e in @($Run.events | Where-Object { $_.k -ceq 'roll' -and -not ($_.by -ceq 'rider' -and $_.charge) })) { Assert-KmcPlanEqual $e.edge $e.nativeEdge "the edge of $($e.by) in $($e.step)" }
}
Case 'C04A-1 an ordinary attack of the same rider keeps its range and attempts nothing' {
    $s = Strike 'strike-ordinary' 'Trip' $true $false; Range $s 19 $false 18 'strike-ordinary'; Assert-KmcPlanEqual $s.roll.threat $false 'threat'; Off 'strike-ordinary'
}
Case 'C04A-2 Off attempts nothing' { foreach ($step in 'charge-off','charge-after') { [void](Strike $step 'Off'); Off $step } }
Case 'C04A-2 Trip knocks a legal target down once' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'spawn-trip').result.target.canProne $true 'legal target'
    [void](Check 'charge-trip' 'Trip' $true)
    Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'charge-trip' 'prone' @{ unit = 't-trip'; by = 'rider' }).Count 1 'knock down events'
    Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'charge-trip' 'prone').Count 1 'units knocked down'
    Assert-KmcPlanEqual (Get-KmcPlanState $Run 'charge-trip' 't-trip').prone $true 'prone'
}
Case 'C04A-2 a failed trip leaves the strike intact' { [void](Check 'charge-tripfails' 'Trip' $false); Standing 'charge-tripfails' 't-tripfails' }
Case 'C04A-2 a target immune to Trip or Bull Rush is not attempted' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'spawn-tripimmune').result.target.canProne $false 'target that cannot fall'
    [void](Strike 'charge-tripimmune' 'Trip'); Off 'charge-tripimmune'; Standing 'charge-tripimmune' 't-tripimmune'
    Assert-KmcPlanEqual @((Get-KmcPlanRow $Run 'spawn-rushimmune').result.target.features | Where-Object { [string]$_ -clike '*:783c4048cef012c4382457e37b528e4c' }).Count 1 'immunity to Bull Rush'
    [void](Strike 'charge-rushimmune' 'BullRush'); Off 'charge-rushimmune'
}
Case 'C04A-2 a miss attempts nothing' { foreach ($pair in @('charge-tripmiss','Trip'), @('charge-rushmiss','BullRush'), @('charge-offmiss','Off')) { $step = $pair[0]; [void](Strike $step $pair[1] $false); Off $step; Standing $step ($step.Replace('charge-', 't-')) } }
Case 'C04A-2 Bull Rush pushes the target, moves nobody else and returns no action' {
    $s = Check 'charge-rush' 'BullRush' $true; Standing 'charge-rush' 't-rush'; $m = $s.maneuvers[0]
    # From the instant before the maneuver to the settled end. A native push is 5 feet and one for each point of success, shorter against an
    # obstacle; the pair may still settle by less than any native step.
    function Moved([string]$Unit) { $at = @((Get-KmcPlanState $Run 'seen-rush' $Unit).at); return [Math]::Sqrt([Math]::Pow([double]$at[0] - $m.before.$Unit[0], 2) + [Math]::Pow([double]$at[2] - $m.before.$Unit[1], 2)) }
    $most = (5 + (Get-KmcPlanDie $m.d20) + $m.cmb - $m.cmd) * 0.3048
    $pushed = Moved 't-rush'; Assert-KmcPlanTrue ($pushed -gt 1.2 -and $pushed -lt $most + 0.5) "The target moved $pushed m of $most m."
    foreach ($unit in 'rider','riderMount') { Assert-KmcPlanTrue ((Moved $unit) -lt 1.0) "$unit moved with the bull rush." }
}
Case 'C04A-2 the two preferences exclude each other' {
    function On([string]$Step) { return (@((Get-KmcPlanState $Run $Step 'rider').toggles | Where-Object { [string]$_ -clike 'CavalierMightyCharge*' }) -join ',') }
    Assert-KmcPlanEqual (On 'trip-on') 'CavalierMightyChargeTripToggle:ec6d76d48e70963ed378f2716e4797ed' 'the first preference'
    Assert-KmcPlanEqual (On 'rush-on') 'CavalierMightyChargeBullRushToggle:89ef64ef7634f5488f1e265b08ee635f' 'the second preference'
    Assert-KmcPlanEqual (On 'rush-off') '' 'the preference after both were off'
}
