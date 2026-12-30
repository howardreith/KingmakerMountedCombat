param($Run, [double]$AnimalRadius)
# The strikes of a rider made Large on a Huge animal at the edge of reach (cavalier-plans/horse-rear-large, mammoth-rear-large). An order is taken up to 0.05 m beyond the
# reach, measured from the animal; the enemy is put 0.045 m beyond it straight behind (PlanBehind), so a strike without a step is the question. The animal then faces that enemy,
# and the next order finds it straight ahead at the same distance. An order waits for its action to be ready, so everything is judged where it counts: at the click ('before' of the
# step's edge, PlanEdge), whenever the verdict on the order changed ('gates'), at the blow itself ('standing' of the attack) and after it ('after'). The direction is that of the
# click: during the windup the animal turns to its enemy. $AnimalRadius is the radius of the Huge animal, known beforehand.
function Get-EdgeNumber($Value, [string]$What) {
    if (-not (Test-KmcPlanNumber $Value) -or [double]::IsNaN([double]$Value) -or [double]::IsInfinity([double]$Value)) { throw "$What is no number." }
    return [double]$Value
}
# A place on the ground: x and z, of a place with or without a height.
function Get-EdgePlace($Place, [string]$What) {
    $all = @($Place); if ($all.Count -lt 2) { throw "$What has no place." }
    return @((Get-EdgeNumber $all[0] $What), (Get-EdgeNumber $all[$(if ($all.Count -eq 3) { 2 } else { 1 })] $What))
}
function Get-EdgeApart($A, $B) { return [Math]::Sqrt([Math]::Pow($A[0] - $B[0], 2) + [Math]::Pow($A[1] - $B[1], 2)) }
# $Way is 'behind' or 'ahead', $Placed the step that put the enemy where it stands.
function Assert-LargeStrike([string]$Way, [string]$Mode, [string]$Foe, [string]$Placed) {
    $step = "hit-$(if ($Way -ceq 'behind') { 'rear' } else { 'front' })-$Mode"; $look = (Get-KmcPlanRow $Run ($step -creplace '^hit', 'look')).result.rules; $row = (Get-KmcPlanRow $Run $step).result
    $now = @((Get-KmcPlanState $Run $step 'rider' -Before), (Get-KmcPlanState $Run $step 'riderMount' -Before)), @((Get-KmcPlanState $Run $step 'rider'), (Get-KmcPlanState $Run $step 'riderMount'))
    foreach ($pair in $now) { if ([string]$pair[0].size -cne 'Large' -or [string]$pair[1].size -cne 'Huge') { throw "Not exercised: $step has a rider $($pair[0].size) on an animal $($pair[1].size)." } }
    $edge = Get-KmcPlanField $row 'edge'; if ($null -eq (Get-KmcPlanField $edge 'before') -or $null -eq (Get-KmcPlanField $edge 'after')) { throw "$step was not measured at its order." }
    # One strike of the rider at this enemy, by this very order.
    if ($row.attacks -ne 1 -or $row.acted -ne $true) { throw "$step made $($row.attacks) attacks." }
    $strikes = @(Get-KmcPlanEvents $Run $step 'attack' @{ by = 'rider'; to = $Foe }); if ($strikes.Count -ne 1) { throw "$step holds $($strikes.Count) strikes of the rider at this enemy." }
    $strike = $strikes[0]; if ($null -eq (Get-KmcPlanField $row 'order') -or $strike.order -ne $row.order -or $strike.opportunity -ne $false) { throw "The strike of $step is not that of its order." }
    $standing = Get-KmcPlanField $strike 'standing'; if ($null -eq (Get-KmcPlanField $standing 'riderMount') -or $null -eq (Get-KmcPlanField $standing $Foe)) { throw "The strike of $step does not say where the two stood." }
    # Animal and enemy: at the click, at the blow, after it. They stand still, and the enemy where the plan put it.
    $put = Get-EdgePlace (Get-KmcPlanRow $Run $Placed).result.to "$Placed place"; $mount = Get-EdgePlace $edge.before.mount "$step animal"; $enemy = Get-EdgePlace $edge.before.target "$step enemy"
    if ((Get-EdgeApart $put $enemy) -gt 0.003) { throw "Not exercised: at the click of $step the enemy no longer stands where $Placed put it." }
    $range = Get-EdgeNumber $look.range "$step range"; $reach = $AnimalRadius + (Get-EdgeNumber $Run.units.$Foe.body "$Foe body") + $range
    foreach ($at in @('at the click', $mount, $enemy, $edge.before), @('at the blow', (Get-EdgePlace @($standing.riderMount)[0, 1] "$step animal"), (Get-EdgePlace @($standing.$Foe)[0, 1] "$step enemy"), $null),
        @('after the blow', (Get-EdgePlace $edge.after.mount "$step animal"), (Get-EdgePlace $edge.after.target "$step enemy"), $edge.after)) {
        $moved = Get-EdgeApart $mount $at[1]; if ($moved -gt 0.003) { throw "The animal went $([Math]::Round($moved, 3)) m in ${step}: $($at[0])." }
        $moved = Get-EdgeApart $enemy $at[2]; if ($moved -gt 0.003) { throw "Not exercised: the enemy of $step moved $([Math]::Round($moved, 3)) m $($at[0])." }
        $beyond = (Get-EdgeApart $at[1] $at[2]) - $reach
        if ($beyond -lt 0.041 -or $beyond -gt 0.049) { throw "Not exercised: in $step the enemy is $([Math]::Round($beyond, 3)) m beyond the reach $($at[0])." }
        # What the game itself compares agrees with the bodies known beforehand.
        if ($null -ne $at[3] -and ([Math]::Abs((Get-EdgeNumber $at[3].reach "$step reach") - $reach) -gt 0.002 -or [Math]::Abs((Get-EdgeNumber $at[3].pair "$step distance") - $reach - $beyond) -gt 0.002)) {
            throw "Not exercised: $step gives a reach of $($at[3].reach) m and a distance of $($at[3].pair) m $($at[0]), not $([Math]::Round($reach, 3)) and $([Math]::Round($reach + $beyond, 3))." }
    }
    $line = $(if ($Way -ceq 'behind') { 180 } else { 0 })
    $off = [Math]::Abs([Math]::IEEERemainder([Math]::Atan2($enemy[0] - $mount[0], $enemy[1] - $mount[1]) * 180 / [Math]::PI - (Get-EdgeNumber $edge.before.heading "$step heading") - $line, 360))
    if (-not ($off -le 3)) { throw "Not exercised: at the click of $step the enemy stands $([Math]::Round($off, 1)) degrees off the line $Way." }
    # The order was taken from where the animal stood.
    $gates = @(Get-KmcPlanField $edge 'gates'); if ($gates.Count -eq 0 -or [string]$gates[-1].gate -cne 'Admitted') { throw "$step does not say that its order was taken." }
    foreach ($gate in $gates) { $moved = Get-EdgeNumber $gate.moved "$step gate"; if ($moved -gt 0.002) { throw "The animal went $([Math]::Round($moved, 3)) m before the order of $step was taken." } }
    # In real time it is nobody's turn; in turns it is the rider's from the click to the end, at the blow too. Move actions of both, and in turns the metres each has stepped: none.
    $turn = Get-KmcPlanField $strike 'turn'; $of = $(if ($Mode -ceq 'tb') { [string]$Run.units.rider.id } else { $null })
    if ($(if ($null -eq $of) { $null -ne $turn } else { $null -eq $turn -or [string]@($turn)[1] -cne 'rider' })) { throw "Not exercised: the blow of $step fell in the turn '$(@($turn) -join ' ')'." }
    foreach ($at in $edge.before, $edge.after) {
        if ($(if ($null -eq $of) { $null -ne $at.turnOf } else { [string]$at.turnOf -cne $of })) { throw "Not exercised: $step was ordered or ended in the turn of '$($at.turnOf)'." }
        $spent = @($at.movement); if ($spent.Count -ne 4) { throw "$step does not say what movement was spent." }
        foreach ($i in 0..3) { if ($i -ge 2 -and $null -eq $of) { if ($null -ne $spent[$i]) { throw "$step counts steps outside a turn." } } elseif ((Get-EdgeNumber $spent[$i] "$step movement") -ne 0) { throw "$step cost movement: $($spent -join ', ')." } }
    }
    foreach ($unit in 'rider','riderMount') { if ((Get-EdgeNumber @($standing.$unit)[3] "$step move action of $unit") -ne 0) { throw "At the blow of $step $unit had spent a move action." } }
    if (@($Run.events | Where-Object { $_.step -ceq $step -and $_.k -ceq 'command' -and [string]$_.unit -cin 'rider','riderMount' -and [string]$_.type -clike '*Move*' }).Count) { throw "The pair was sent walking in $step." }
    Write-Output "$step enemy $([Math]::Round((Get-EdgeApart $mount $enemy), 3)) m $Way at a reach of $([Math]::Round($reach, 3)) m, rule point $([Math]::Round((Get-EdgeNumber $look.ahead "$step point"), 3)) m ahead, no step"
}
Case 'a Large rider strikes an enemy at the edge of reach behind in real time' { Assert-LargeStrike 'behind' 'rt' 't-rt' 'rear-rt' }
Case 'the same enemy in front in real time' { Assert-LargeStrike 'ahead' 'rt' 't-rt' 'rear-rt' }
Case 'an enemy behind in a turn, without movement spent' { Assert-LargeStrike 'behind' 'tb' 't-tb' 'rear-tb' }
Case 'the same enemy in front in the next turn' {
    Assert-LargeStrike 'ahead' 'tb' 't-tb' 'rear-tb'
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0) { throw 'The plan did not end on foot.' }
}
