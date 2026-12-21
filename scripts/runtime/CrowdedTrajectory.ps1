# All coordinates are world metres. Only an open retreat has an outward
# direction requirement. Never infer a usable retreat from net displacement.
function Assert-KmcCrowdedPosition($Point) {
    if ($Point -isnot [array] -or $Point.Count -ne 3) { throw 'Missing crowded position' }
    foreach ($n in $Point) {
        if (!(Test-KmcPlanNumber $n) -or [double]::IsNaN($n) -or [double]::IsInfinity($n)) { throw 'Invalid crowded position' }
    }
}

function Get-KmcCrowdedDistance($A, $B, [switch]$Spatial) {
    Assert-KmcCrowdedPosition $A
    Assert-KmcCrowdedPosition $B
    $d = [math]::Pow(($A[0]-$B[0]),2) + [math]::Pow(($A[2]-$B[2]),2)
    if ($Spatial) { $d += [math]::Pow(($A[1]-$B[1]),2) }
    return [math]::Sqrt($d)
}

# Installed SqrMechanicsDistance applies the vertical term only above 1.5 m.
function Get-KmcCrowdedMechanics($A, $B) {
    $flat = Get-KmcCrowdedDistance $A $B
    $height = [math]::Abs($A[1]-$B[1])
    if ($height -le 1.5) { return $flat }
    return [math]::Max($flat, $height/2.0)
}

function Assert-KmcCrowdedGate($Result, [string]$Expected) {
    $gate = Get-KmcPlanField $Result 'weaponGate'
    $before = $Result.beforeClick
    $first = @($Result.samples | Where-Object { $_.order -and $_.gate -cne 'Unavailable' } | Select-Object -First 1)
    if ($first.Count -ne 1 -or $first[0].gate -cne $Expected -or
        (Get-KmcCrowdedDistance $before.horse $first[0].horse -Spatial) -gt 0.01) {
        throw 'UNQUALIFIED D2. Initial order admission missing or already moving.'
    }
    if (!$gate -or $gate.order -ne $first[0].order -or $gate.state -cne $Expected -or $before.visible -isnot [bool] -or !$before.visible) {
        throw "UNQUALIFIED D2. Need initial $Expected with visible target."
    }
    foreach ($key in 'target','horse','rider','eye') {
        if ((Get-KmcCrowdedDistance $before.$key $gate.$key -Spatial) -gt 0.01) {
            throw "UNQUALIFIED D2. $key changed before the weapon check."
        }
    }
    foreach ($value in $gate.minimum,$gate.radius,$gate.weapon) {
        if (!(Test-KmcPlanNumber $value) -or !($value -gt 0) -or [double]::IsInfinity($value)) {
            throw 'UNQUALIFIED D2. Missing positive weapon and minimum distances.'
        }
    }
    if ($gate.adapter -cne 'enabled' -or $gate.inRange -isnot [bool] -or !$gate.inRange) {
        throw 'UNQUALIFIED D2. Need active, non-exempt PF2 and a reachable unshifted target.'
    }
    $actual = Get-KmcCrowdedMechanics $gate.point $gate.rider
    $direct = Get-KmcCrowdedMechanics $gate.target $gate.rider
    $distance = Get-KmcCrowdedDistance $gate.rider $gate.target -Spatial
    $reject = $Expected -ceq 'OutsideNativeDistance'
    if ($gate.shifted -isnot [bool] -or $direct -gt $gate.radius + 0.0001 -or
        ($reject -and (!$gate.shifted -or $actual -le $gate.radius)) -or
        (!$reject -and $actual -gt $gate.radius + 0.0001)) {
        throw 'UNQUALIFIED D2. Measured point or target contradicts the weapon gate.'
    }
    if ($gate.shifted) {
        if ($distance -le 0 -or $distance -ge $gate.minimum) { throw 'UNQUALIFIED D2. Not inside minimum.' }
        $scale = ($gate.radius + 1.1*($gate.minimum-$distance))/$distance
        $expectedPoint = @(foreach ($i in 0..2) { $gate.rider[$i]+$scale*($gate.rider[$i]-$gate.target[$i]) })
        if ((Get-KmcCrowdedDistance $expectedPoint $gate.point -Spatial) -gt 0.001) {
            throw 'UNQUALIFIED D2. Point does not match the active shift.'
        }
    } elseif ($distance -lt $gate.minimum -or (Get-KmcCrowdedDistance $gate.point $gate.target -Spatial) -gt 0.001) {
        throw 'UNQUALIFIED D2. Unshifted control does not match the actual target.'
    }
}

function Assert-KmcCrowdedTrajectory($Result, [int]$Order, [int]$AttackFrame, [ValidateSet('approach','retreat','rest')][string]$Motion) {
    $before = $Result.beforeClick
    $samples = @($Result.samples)
    if (!$before -or $Order -le 0 -or $samples.Count -lt 2 -or $samples.Count -gt 128 -or
        !(Test-KmcPlanInteger $Result.dispatchFrame) -or $AttackFrame -lt $Result.dispatchFrame) { throw 'Missing crowded trajectory' }
    if ((Get-KmcPlanField $Result 'targetMoved')) { throw 'Crowded target moved' }
    if ((Get-KmcPlanField $Result 'unownedTravel')) { throw 'Travel after move ended' }
    if ($Motion -ceq 'retreat' -and (Get-KmcPlanField $Result 'inwardFirst')) { throw 'First retreat displacement is not outward' }
    $origin = $before.horse
    $target = $before.target
    $d0 = Get-KmcCrowdedDistance $origin $target
    $frame = $Result.dispatchFrame
    $carrier = 0
    $moved = $ended = $released = $bound = $false
    foreach ($s in $samples) {
        if (!(Test-KmcPlanInteger $s.frame) -or $s.frame -lt $frame -or !(Test-KmcPlanInteger $s.order) -or
            !(Test-KmcPlanInteger $s.move) -or $s.move -lt 0 -or $s.release -isnot [bool]) { throw 'Invalid trajectory transition' }
        $frame = $s.frame
        if ((Get-KmcCrowdedDistance $s.target $target -Spatial) -gt 0.01) { throw 'Crowded target moved' }
        $travel = Get-KmcCrowdedDistance $s.horse $origin
        if (!(Test-KmcPlanInteger $s.slot) -or $s.live -isnot [bool] -or ($s.live -and (!$s.move -or $s.move -ne $s.slot))) {
            throw 'Foreign live Move slot'
        }
        if (!$bound -and $s.order -eq 0 -and $s.move -eq 0 -and !$s.release -and $travel -le 0.01) { continue }
        if ($s.order -ne $Order -or $s.exact -isnot [bool] -or !$s.exact) { throw 'Foreign crowded order' }
        $bound = $true
        if ($s.move) {
            if ($Motion -ceq 'rest' -or $ended -or $released -or !$s.live -or $s.slot -ne $s.move -or
                ($carrier -and $s.move -ne $carrier)) { throw 'Foreign or unexpected mounted move' }
            if (!$carrier) {
                if ($travel -gt 0.01 -or $frame -gt $AttackFrame) { throw 'Missing first destination before travel' }
                $carrier = $s.move
                $goal = $s.destination
                Assert-KmcCrowdedPosition $goal
                $dot = ($goal[0]-$origin[0])*($origin[0]-$target[0]) + ($goal[2]-$origin[2])*($origin[2]-$target[2])
                if ($Motion -ceq 'retreat' -and $dot -le 0) { throw 'First retreat goal is not outward' }
            } elseif ((Get-KmcCrowdedDistance $goal $s.destination -Spatial) -gt 0.01) { throw 'Mounted destination changed' }
        } elseif ($carrier) {
            if (!$ended) { $stop = $s.horse; $ended = $true }
            if ((Get-KmcCrowdedDistance $stop $s.horse) -gt 0.01) { throw 'Travel after move ended' }
        }
        $d = Get-KmcCrowdedDistance $s.horse $target
        if (!$moved -and $Motion -ceq 'retreat') {
            $outward = ($s.horse[0]-$origin[0])*($origin[0]-$target[0]) + ($s.horse[2]-$origin[2])*($origin[2]-$target[2])
            if ($outward -lt (-0.001*$d0) -or ($travel -gt 0.05 -and $outward -le 0)) { throw 'First retreat displacement is not outward' }
        }
        if (!$moved -and $travel -gt 0.05) {
            if (!$carrier -or $ended -or $frame -gt $AttackFrame) { throw 'First displacement lacks its live move' }
            if ($Motion -ceq 'retreat' -and $d -le $d0) { throw 'First retreat displacement is not outward' }
            $moved = $true
        }
        if ($s.release) {
            if ($s.move -or $frame -lt $AttackFrame -or $s.gate -cne 'Admitted') { throw 'Invalid strike release' }
            $released = $true
        } elseif ($released) { throw 'Lost strike release' }
    }
    if (!$released) { throw 'Missing strike release' }
    if ($moved -ne ($Motion -cne 'rest')) { throw 'Unexpected physical movement' }
    if (($Motion -ceq 'retreat' -and $d -le $d0) -or ($Motion -ceq 'approach' -and $d -ge $d0)) { throw 'Wrong final direction' }
}
