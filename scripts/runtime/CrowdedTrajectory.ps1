# All coordinates are world metres. Only an open retreat has an outward
# direction requirement. Never infer a usable retreat from net displacement.
function Assert-KmcOrdinaryClick($Result, [bool]$TurnBased, [string]$Motion, [string]$Rider) {
    if ($Result.turnBased -isnot [bool] -or $Result.turnBased -ne $TurnBased -or
        ($Result.routed -and $Result.routed -cne $Result.assignedTarget)) { throw 'Foreign routed target or mode' }
    Assert-KmcCrowdedPayment $Result $TurnBased $Motion
    if (!$TurnBased) { return }
    $preview = $Result.preview
    if ($Result.ignored -isnot [bool] -or $Result.ignored -or $Result.assignedTarget -isnot [string] -or !$Result.assignedTarget -or
        $preview.highlighted -isnot [string] -or $preview.target -isnot [string] -or
        $preview.executor -isnot [string] -or $Result.routed -isnot [string] -or
        $preview.highlighted -cne $Result.assignedTarget -or $preview.target -cne $Result.assignedTarget -or
        !$Rider -or $preview.executor -cne $Rider -or !(Test-KmcPlanInteger $preview.events) -or $preview.events -lt 1 -or
        $preview.conflict -isnot [bool] -or $preview.conflict -or $Result.routed -cne $Result.assignedTarget) {
        throw 'UNQUALIFIED. Need a matching hover, predicted rider and target, and accepted TB click.'
    }
}

function Assert-KmcCrowdedPayment($Result, [bool]$TurnBased, [string]$Motion) {
    $previous = $Result.movementBefore
    $paid = $wasLive = $false
    if (!$Result.samples.Count) { throw 'UNQUALIFIED. Missing movement samples' }
    foreach ($s in $Result.samples) {
        $m = $s.movement
        if ($previous -isnot [array] -or $m -isnot [array] -or $s.debt -isnot [array] -or
            $m.Count -ne 4 -or $s.debt.Count -ne 4 -or $previous.Count -ne 4) { throw 'UNQUALIFIED. Missing movement counters' }
        foreach ($i in 0..3) {
            if (!(Test-KmcPlanNumber $s.debt[$i]) -or !($s.debt[$i] -ge 0) -or [double]::IsInfinity($s.debt[$i])) {
                throw 'UNQUALIFIED. Invalid movement debt'
            }
            if (!$TurnBased -and $i -ge 2 -and $null -eq $previous[$i] -and $null -eq $m[$i]) { continue }
            foreach ($v in $previous[$i],$m[$i]) {
                if (!(Test-KmcPlanNumber $v) -or !($v -ge 0) -or [double]::IsInfinity($v)) { throw 'UNQUALIFIED. Invalid movement counters' }
            }
            if ($i -ge 2 -and ($m[$i] -ne $previous[$i] -or !$TurnBased)) { throw 'Unexpected Move or step debit' }
        }
        if ($s.debt[1] -ne $m[0] -or $s.debt[3] -ne $m[1] -or $m[0] -gt $previous[0] -or
            ($TurnBased -and ($m[0] -ne $previous[0] -or $m[1] -lt $previous[1]))) { throw 'Unexpected Move owner or debt' }
        if ($m[1] -gt $previous[1]) {
            if ($Motion -ceq 'rest' -or !($wasLive -or $s.live)) { throw 'Unexpected Move outside mount travel' }
            $paid = $true
        }
        $previous = $m
        $wasLive = Get-KmcPlanField $s 'live'
    }
    if ($Motion -cne 'rest' -and !$paid) { throw 'UNQUALIFIED. No observed mount Move debit' }
}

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
    Assert-KmcCrowdedPoint $gate $Expected
}

function Assert-KmcCrowdedPoint($gate, $Expected) {
    foreach ($value in $gate.minimum,$gate.radius,$gate.weapon) {
        if (!(Test-KmcPlanNumber $value) -or !($value -gt 0) -or [double]::IsInfinity($value)) {
            throw 'UNQUALIFIED D2. Missing positive weapon and minimum distances.'
        }
    }
    if ($gate.adapter -cne 'enabled' -or $gate.inRange -isnot [bool] -or !$gate.inRange -or
        (Get-KmcPlanField $gate 'directSight') -isnot [bool] -or !$gate.directSight) {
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

function Assert-KmcStrikeGate($Result, $Sample, $Attack, $Earliest) {
    $g = Get-KmcPlanField $Result 'strikeGate'
    $first = $Result.weaponGate
    if (!$g -or !(Test-KmcPlanInteger $g.order) -or $g.order -ne $Attack.order -or $g.state -cne 'Admitted' -or
        !(Test-KmcPlanInteger $g.frame) -or !(Test-KmcPlanInteger $g.release) -or $g.release -ne $Attack.f -or
        $g.frame -lt $Earliest -or $g.frame -gt $g.release -or $g.adapter -cne $first.adapter -or
        $g.minimum -ne $first.minimum -or $g.weapon -ne $first.weapon) { throw 'UNQUALIFIED. Missing or foreign final weapon gate' }
    foreach ($key in 'target','horse','rider','eye') {
        if ((Get-KmcCrowdedDistance $g.$key $Sample.$key -Spatial) -gt .01) { throw "UNQUALIFIED. Final $key pose changed" }
    }
    $r = Get-KmcCrowdedMechanics $g.rider $g.target
    $radius = $Sample.pairRadius
    if ($r -gt $radius) { $radius = $r + .001 }
    if (!(Test-KmcPlanNumber $g.radius) -or [math]::Abs($g.radius - $radius) -gt .0001 -or
        $g.radius - $Sample.pairRadius -gt .75 -or (Get-KmcCrowdedMechanics $g.horse $g.target) -gt $Sample.pairRadius + .05) {
        throw 'UNQUALIFIED. Incorrect adjusted radius'
    }
    if ($g.adapter -ceq 'enabled') {
        Assert-KmcCrowdedPoint $g Admitted
        # The gate is at windup. Recheck the observed release pose independently,
        # even if the two positions are inside the permitted sampling drift.
        $d = Get-KmcCrowdedDistance $Sample.rider $Sample.target -Spatial
        if ($d -le 0 -or ($d -lt $g.minimum) -ne $g.shifted) { throw 'UNQUALIFIED. Final rider crossed minimum' }
        $point = $Sample.target
        if ($g.shifted) {
            $scale = ($g.radius + 1.1*($g.minimum-$d))/$d
            $point = @(foreach ($i in 0..2) { $Sample.rider[$i]+$scale*($Sample.rider[$i]-$Sample.target[$i]) })
        }
        if ((Get-KmcCrowdedMechanics $Sample.rider $point) -gt $g.radius + .0001 -or
            (Get-KmcCrowdedMechanics $Sample.rider $Sample.target) -gt $g.radius + .0001) { throw 'UNQUALIFIED. Outside final weapon gate' }
    }
    elseif (($g.adapter -cnotin 'unbound','disabled','exempt' -and !($g.adapter -ceq 'weapon' -and
        (Get-KmcPlanField $Attack 'category') -ceq 'Longsword')) -or !(Test-KmcPlanNumber $g.minimum) -or $g.minimum -ne 0 -or
        $g.shifted -isnot [bool] -or $g.shifted -or $g.directSight -isnot [bool] -or !$g.directSight -or
        $g.inRange -isnot [bool] -or !$g.inRange -or (Get-KmcCrowdedDistance $g.target $g.point -Spatial) -gt .001 -or
        (Get-KmcCrowdedMechanics $g.rider $g.point) -gt $g.radius + .0001) { throw 'UNQUALIFIED. Invalid unshifted strike' }
}

function Assert-KmcCrowdedTrajectory($Result, $Attack, [ValidateSet('approach','retreat','rest')][string]$Motion, [string]$Victim, [hashtable]$Checks = @{}) {
    $issues = [Collections.Generic.List[string]]::new()
    $nominal = $production = $standing = $weapon = $true
    $Order = $Attack.order
    $AttackFrame = $Attack.f
    if (!(Test-KmcPlanInteger $Order) -or !(Test-KmcPlanInteger $AttackFrame) -or
        $Attack.by -cne 'rider' -or $Attack.to -cne $Victim) { throw 'Unbound strike event' }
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
    $earliest = $frame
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
        $end = Get-KmcPlanField $s 'end'
        if (!$s.live -and $s.slot -and $s.slot -ne $carrier) { throw 'Foreign finished Move slot' }
        if (!$bound -and !$end -and $s.order -eq 0 -and $s.move -eq 0 -and !$s.release -and $travel -le 0.01) { continue }
        if ($s.order -ne $Order -or $s.exact -isnot [bool] -or !$s.exact) { throw 'Foreign crowded order' }
        if (!$bound) { $earliest = [math]::Max([int]$earliest, [int]$frame-1) }
        $bound = $true
        if ($s.live) {
            $earliest = $frame
            if ($Motion -ceq 'rest' -or $ended -or $released -or $end -or $s.slot -ne $s.move -or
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
            if (!$moved -and $travel -gt 0.05 -and !$s.move) { throw 'First displacement lacks its live move' }
            if (!$end -or !(Test-KmcPlanInteger $end.id) -or $end.id -ne $carrier -or
                ($s.move -and $s.move -ne $carrier) -or $end.stoppedInRange -isnot [bool] -or
                !($end.result -ceq 'Success' -or ($end.result -ceq 'Interrupt' -and $end.stoppedInRange -and
                    !$s.move -and $s.gate -ceq 'Admitted'))) { throw 'Foreign or unexpected mounted move end' }
            if (!$ended) {
                if (!$moved -or $frame -gt $AttackFrame) { throw 'Premature or late stop' }
                $stop = $s.horse
                $cause = $end.result
                $ended = $true
            }
            if ($cause -cne $end.result -or (Get-KmcCrowdedDistance $stop $s.horse -Spatial) -gt 0.01) {
                throw 'Travel after move ended or terminal result changed'
            }
        } elseif ($end -or $s.move) { throw 'Unexpected mounted move' }
        $d = Get-KmcCrowdedDistance $s.horse $s.target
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
            if ($s.live -or ($carrier -and !$ended) -or $frame -lt $AttackFrame -or $s.gate -cne 'Admitted') { throw 'Invalid strike release' }
            $gate = $Result.weaponGate
            $bodies = $Result.bodies
            foreach ($length in $s.pairRadius,$gate.weapon,$bodies[1],$bodies[2]) {
                if (!(Test-KmcPlanNumber $length) -or !($length -gt 0) -or [double]::IsInfinity($length)) { throw 'Invalid release radius' }
            }
            $distance = Get-KmcCrowdedMechanics $s.horse $s.target
            $Checks.distance = $distance
            if ($gate.order -ne $Order -or [math]::Abs($s.pairRadius - ($gate.weapon+$bodies[1]+$bodies[2])) -gt .001 -or
                $distance -gt $s.pairRadius + .05) { $production = $false }
            if ($distance -gt $s.pairRadius + .0001) { $nominal = $false }
            try { Assert-KmcStrikeGate $Result $s $Attack $earliest }
            catch { $weapon = $false; $issues.Add($_.Exception.Message) }
            foreach ($key in 'rider','riderMount',$Victim) {
                $xz = Get-KmcPlanField $Attack.standing $key
                $pose = if ($key -ceq 'rider') { $s.rider } elseif ($key -ceq 'riderMount') { $s.horse } else { $s.target }
                if ($xz -isnot [array] -or $xz.Count -lt 2 -or
                    (Get-KmcCrowdedDistance @($xz[0],0,$xz[1]) $pose) -gt .01) { $standing = $false }
            }
            $released = $true
        } elseif ($released) { throw 'Lost strike release' }
    }
    if (!$released) { throw 'Missing strike release' }
    $Checks.nominal = $nominal
    $Checks.production = $production
    $Checks.standing = $standing
    $Checks.weapon = $weapon
    $Checks.movement = $moved -eq ($Motion -cne 'rest')
    $Checks.direction = !(($Motion -ceq 'retreat' -and $d -le $d0) -or ($Motion -ceq 'approach' -and $d -ge $d0))
    if (!$production) { $issues.Add('Outside release radius') }
    if (!$nominal) { $issues.Add('UNQUALIFIED. Outside nominal radius') }
    if (!$standing) { $issues.Add('Strike standing pose mismatch') }
    if (!$Checks.movement) { $issues.Add('Unexpected physical movement') }
    if (!$Checks.direction) { $issues.Add('Wrong final direction') }
    if ($issues.Count) { throw ($issues -join ' / ') }
}
