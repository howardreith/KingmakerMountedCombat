# Bear and Boar seats: what every plan of the family reads from an "observe seat" row (RuntimeAutomationHost.BarebackPlan.cs).
# Dot-sourced by Assert-BarebackSeat.ps1, Assert-BarebackSmall.ps1 and Assert-BarebackSweep.ps1 inside the plan reader.
# Lengths are in the mount's own frame (metres at the model's scale) unless a name says world.
. (Join-Path $PSScriptRoot 'DogSaddle.ps1')
$script:BarebackSizes = @{ Fine = 0; Diminutive = 1; Tiny = 2; Small = 3; Medium = 4; Large = 5; Huge = 6; Gargantuan = 7; Colossal = 8 }
function Get-BarebackSeat($Run, [string]$Step, [string]$Unit = 'rider') {
    $rows = @((Get-KmcPlanRow $Run $Step).result.seat)
    if ($rows.Count -ne 1 -or $rows[0].unit -cne $Unit) { throw "$Step holds no single seat row of the $Unit." }
    # Whatever a plan reads of its watches: what was seen of the animal's head before this step, the way into the first pose too, is always read.
    $before = Get-KmcPlanField (Get-KmcPlanRow $Run $Step).result 'sinceLast'
    if ($null -ne $before -and ($null -ne (Get-KmcPlanField $before 'headBoneFrames') -or [int](Get-KmcPlanField $before 'framesHeadUnclear') -ne 0)) { Assert-BarebackHeadClear $before $Step $false }
    return $rows[0]
}
function Get-BarebackShots($Run, [string]$Step, [int]$Least) {
    $shots = @((Get-KmcPlanRow $Run $Step).result.shots)
    if ($shots.Count -lt $Least -or @($shots | Where-Object { $_.error -or [string]$_.file -cnotmatch '^movement-visuals/sprint5-bareback-[A-Za-z0-9-]+\.png$' -or [string]$_.sha256 -cnotmatch '^[0-9a-f]{64}$' }).Count) { throw "$Step holds $($shots.Count) usable renders, not $Least." }
    if (@($shots | ForEach-Object { [string]$_.file } | Sort-Object -Unique).Count -ne $shots.Count) { throw "$Step names one picture twice." }
    return $shots
}
# The two live sizes decide whether the companion can carry the rider. The rider's original body still names its saddle.
function Get-BarebackSizeRule($Row, [string]$Step) {
    $rider = $script:BarebackSizes[[string]$Row.riderSize]; $mount = $script:BarebackSizes[[string]$Row.companion.size]
    if ($null -eq $rider -or $null -eq $mount -or $Row.riderOriginalSize -cnotin 'Small','Medium') { throw "$Step shows an unknown size." }
    if ($Row.mounted -and $mount -le $rider) { throw "$Step is seated against the rule: $($Row.riderSize) on $($Row.companion.size)." }
    return [pscustomobject]@{ rider = $rider; mount = $mount; legal = $mount -gt $rider; saddleDue = $mount -gt $script:BarebackSizes[[string]$Row.riderOriginalSize] }
}
function Test-BarebackRule($Row, [string]$Step, [string]$Species, [string]$PetUnit, [string]$RiderOwnSize) {
    $size = Get-BarebackSizeRule $Row $Step
    Assert-KmcPlanEqual $Row.companion.blueprint $PetUnit "$Step companion unit"
    Assert-KmcPlanEqual $Row.companion.species $Species "$Step species"
    Assert-KmcPlanEqual $Row.riderOriginalSize $RiderOwnSize "$Step rider's own size"
    if ($Row.mounted) { if ([string]::IsNullOrEmpty([string]$Row.companion.pairProfile)) { throw "$Step is seated without a profile." } }
    else {
        Assert-KmcPlanEqual ([bool]$Row.mountControl.enabled) $size.legal "$Step control against the sizes $($Row.riderSize) and $($Row.companion.size)"
        if ($Row.mountControl.visible -ne $true) { throw "$Step lost the control." }
        if ($size.legal -ne ($null -ne $Row.companion.pairProfile)) { throw "$Step profile and rule disagree." }
    }
    Assert-BarebackSaddle $Row $Step $size.saddleDue
    return $size
}
# Owner's order of 25 December: an animal its owner could ride wears a saddle, any other does not. What counts is the drawn mesh, measured
# against the back: 0.806 of its size long and its seat 0.30 of its size above the coat (the installed Horse's own tack, Domain SaddleFit).
# A row without these fields is evidence from before the saddle and belongs to the reader of its own commit.
function Assert-BarebackSaddle($Row, [string]$Step, [bool]$Due) {
    $saddle = Get-KmcPlanField $Row.companion 'saddle'
    if ($null -eq $saddle) { throw "$Step does not say whether the companion wears a saddle." }
    if ([bool]$saddle.worn -ne $Due) { throw "$Step saddle is wrong: worn $($saddle.worn) on a $($Row.companion.size) companion of a $($Row.riderOriginalSize) rider." }
    if ($saddle.settled -ne $true -or $null -eq $Row.saddleWaitSeconds -or [double]$Row.saddleWaitSeconds -gt 0.75) { throw "$Step saddle was not settled in time (waited $($Row.saddleWaitSeconds) s)." }
    if (-not $Due) { return }
    if ($saddle.drawnWithAnimal -ne $true -or $saddle.enabled -ne $true -or [int]$saddle.vertices -lt 500 -or [double]$saddle.brightness -lt 4) { throw "$Step saddle is not drawn with its animal." }
    $drawn = $saddle.drawn; $size = $(if ([string]$Row.riderOriginalSize -ceq 'Small') { 0.55 } else { 0.90 })
    if ($null -eq $drawn -or (Get-KmcPlanField $drawn 'fault') -or $null -eq $drawn.length -or $null -eq $drawn.seatHeight -or $null -eq $drawn.askewDegrees) { throw "$Step drawn saddle was not measured: $(Get-KmcPlanField $drawn 'fault')" }
    if ([Math]::Abs([double]$drawn.length / $size - 0.806) -gt 0.03) { throw "$Step drawn saddle is $($drawn.length) m long, not $([Math]::Round(0.806 * $size, 3)) m." }
    if ([double]$drawn.seatHeight -lt 0.28 * $size -or [double]$drawn.seatHeight -gt 0.32 * $size) { throw "$Step drawn seat stands $($drawn.seatHeight) m over the back for a saddle of size $size." }
    if (-not ([Math]::Abs([double]$drawn.askewDegrees) -le 2)) { throw "$Step drawn saddle lies $($drawn.askewDegrees) degrees askew." }
    # The live coat under the seat, along the back's own upright and in the animal's metres: a slope excuses nothing, so saddle and rider cannot float or sink together.
    if ($null -eq (Get-KmcPlanField $drawn 'coat') -or -not ([double]$drawn.mountScale -gt 0)) { throw "$Step coat under the saddle was not measured." }
    # Its blanket reaches 0.40 of its size back from the seat and 0.24 ahead: the middle tells front from rear, which its length and direction do not.
    if ($null -eq (Get-KmcPlanField $drawn 'blanket') -or -not ([Math]::Abs([double]$drawn.blanket / $size + 0.08) -le 0.04)) { throw "$Step saddle lies back to front (its blanket's middle $(Get-KmcPlanField $drawn 'blanket') m ahead of the seat)." }
    $coat = [double]$drawn.coat / [double]$drawn.mountScale; if (-not ([Math]::Abs($coat) -le 0.06)) { throw "$Step coat under the saddle is $coat m from the place the saddle was made for." }
}
# A refusal by size alone: the sizes and the rule, never ownership, the body or a polymorph.
function Assert-BarebackSizeRefusal($Row, [string]$Step, [string]$Species, [bool]$Promise) {
    $reason = [string]$Row.mountControl.reason
    if ($reason -cnotlike "*This $Species is $($Row.companion.size) now.*" -or $reason -cnotlike '*at least one size category larger*' -or
        $reason -clike '*own an exact*' -or $reason -clike '*body rig*' -or $reason -clike '*Polymorphed*') { throw "$Step refuses with: $reason" }
    if (($reason -clike '*once it is*') -ne $Promise) { throw "$Step promise of growth is wrong: $reason" }
    if ([string]$Row.companion.pairRefusal -cne $reason -or $null -ne $Row.companion.pairProfile) { throw "$Step names a profile or another refusal." }
}
# The middle of the rider's hip joints has one place on the drawn saddle: its seat's height along the back, 0.06 of its size behind the dip and 0.30 of a
# thigh straight up. BarebackSeatSolver puts the hips 0.18 of a thigh straight above the coat, with no saddle offset.
function Assert-BarebackSaddleSeat($Row, [string]$Step, [bool]$Due = $true) {
    $s = $Row.seat; $off = 0.0
    foreach ($field in 'hips','declaredSeatTop','backUp','backForward','backTiltDegrees') { if ($null -eq (Get-KmcPlanField $s $field)) { throw "$Step does not say where the hips are on the saddle ($field)." } }
    $pad = $(if ($Due) { 0.30 } else { 0.18 }) * [double]$Row.rig.thigh
    foreach ($axis in 'x','y','z') {
        $place = $(if ($axis -ceq 'y') { $pad } else { 0.0 })
        if ($Due) { $place += [double]$Row.companion.saddle.drawn.seatHeight * [double]$s.backUp.$axis - 0.06 * [double]$Row.saddleSize * [double]$s.backForward.$axis }
        $off += [Math]::Pow(([double]$s.hips.$axis - [double]$s.declaredSeatTop.$axis) * [double]$s.mountWorldScale.y - $place, 2)
    }
    $off = [Math]::Sqrt($off); if (-not ($off -le 0.01)) { throw "$Step hips are $off m off their place on the $(if ($Due) { 'saddle' } else { 'back' })." }
}
function Assert-BarebackSeated($Row, [string]$Step, [string]$Profile, [double]$RiderScale = 1) {
    if ($Row.mounted -ne $true -or $Row.poseHealthy -ne $true -or $Row.poseFailure -or $Row.poseProfile -cne $Profile -or $Row.companion.pairProfile -cne $Profile -or
        [string]$Row.presentation -cnotlike '*seatCalibration=bareback;*' -or $Row.footClamps -ne 0) { throw "$Step is not a healthy bareback seat on $Profile (pose $($Row.poseProfile), failure '$($Row.poseFailure)')." }
    $s = $Row.seat
    if ($s.surfacePoints -lt 500 -or $null -eq $s.hipsAboveSurface) { throw "$Step measured no live surface." }
    # The rider keeps its own scale, including its own spell, on a mount of any size.
    foreach ($axis in 'x','y','z') {
        $scale = [Math]::Abs([double]$s.riderWorldScale.$axis)
        if (-not ([Math]::Abs($scale - [Math]::Abs([double]$Row.rig.worldScale.$axis)) -le 0.002 -and [Math]::Abs($scale - $RiderScale) -le 0.002)) { throw "$Step changed the rider's scale on $axis to $scale, expected $RiderScale." }
    }
    # The declared seat point lies on the live coat, and the hips rest a thigh's thickness above it.
    # The live coat is read in a column 0.08 to either side along the spine: on a back tilted by the ground its highest point
    # lies up to 0.08 x tan(tilt) above the seat's own place. Only that side is excused, never a seat above the coat.
    $low = 0.06 + 0.08 * [Math]::Tan([Math]::Min(60, [double]$s.backTiltDegrees) * [Math]::PI / 180)
    if ([double]$s.declaredTopMinusSurface -gt 0.06 -or [double]$s.declaredTopMinusSurface -lt -$low) { throw "$Step declared seat point is $($s.declaredTopMinusSurface) from the live coat." }
    # A reduced rider can still be seated when the animal is too small to wear the owner's saddle.
    $due = (Get-BarebackSizeRule $Row $Step).saddleDue
    Assert-BarebackSaddle $Row $Step $due
    if ($due) {
        if (-not ([Math]::Abs([double]$Row.saddleSize - [double]$Row.companion.saddle.size) -le 0.005)) { throw "$Step rider is seated for a saddle of size $($Row.saddleSize), its companion wears $($Row.companion.saddle.size)." }
        $over = ([double]$Row.companion.saddle.drawn.seatHeight + 0.30 * [double]$Row.rig.thigh) / [double]$s.mountWorldScale.y
    } else {
        if ($Row.saddleSize -ne 0 -or $Row.companion.saddle.size -ne 0 -or $null -ne $Row.companion.saddle.drawn) { throw "$Step bareback seat requires zero saddle size for both rider and animal and no drawn saddle." }
        $over = 0.18 * [double]$Row.rig.thigh / [double]$s.mountWorldScale.y
    }
    $least = $over - 0.10; $most = $over + 0.06
    Assert-BarebackSaddleSeat $Row $Step $due
    # That place is over the declared seat point, which the check above holds to the live coat. The coat straight below the hips says the same on a level
    # back only: on a Boar running uphill, 35 degrees, it is the lower coat behind the saddle. There only the least height is asked, and the coat along the
    # back's own upright (Assert-BarebackSaddle) holds the saddle down.
    if ([double]$s.backTiltDegrees -gt 20) { $most = [double]::PositiveInfinity }
    if ([double]$s.hipsAboveSurface -lt $least -or [double]$s.hipsAboveSurface -gt $most) { throw "$Step hips are $($s.hipsAboveSurface) above the coat, not between $least and $most." }
    # Both legs straddle: one foot on each side, a bent knee, and no joint or limb middle under the live skin (0.03 is the
    # coat's own depth: light contact with fur).
    if (Test-BarebackOneSide $s) { throw "$Step legs are on one side." }
    foreach ($part in 'hipsInside','thighInside','kneeInside','shinInside','footInside') { if ($null -eq $s.$part -or [double]$s.$part -gt 0.03) { throw "$Step $part is $($s.$part) under the skin." } }
    foreach ($part in 'leftKneeBendDegrees','rightKneeBendDegrees') { if ([double]$s.$part -lt 60 -or [double]$s.$part -gt 172) { throw "$Step $part is $($s.$part)." } }
    # The legs follow the back. On a level one the feet hang within 0.08 of each other; on a tilted one (a Bear in its own claw
    # swing) the line between them may slope as the back does, and no more than 0.03 beyond that.
    $uneven = [Math]::Abs([double]$s.leftFoot.y - [double]$s.rightFoot.y); $span = [Math]::Abs([double]$s.leftFoot.x - [double]$s.rightFoot.x)
    if ($uneven -gt [Math]::Max(0.08, 0.03 + $span * [Math]::Tan([Math]::Min(45, [double]$s.backTiltDegrees) * [Math]::PI / 180))) { throw "$Step feet hang unevenly: $uneven over $span on a back tilted $($s.backTiltDegrees) degrees." }
    # The depth bounds alone would pass a rider whose legs stick straight out: the feet hang below the hips, by a share of the leg.
    $drop = ([double]$s.hips.y - 0.5 * ([double]$s.leftFoot.y + [double]$s.rightFoot.y)) * [double]$s.mountWorldScale.y; $leg = [double]$Row.rig.thigh + [double]$Row.rig.shin
    if ($leg -le 0 -or $drop -lt 0.06 * $leg) { throw "$Step feet hang $drop m below the hips on a leg of $leg m: the legs are not astride." }
    # The rider's place for the rules stays within the mounted reach allowance of its mount's own place.
    if ([double]$Row.riderEntityDistance -gt 0.70) { throw "$Step rule position is $($Row.riderEntityDistance) m from the mount's." }
    Assert-BarebackHeadPosed $s $Step ([string]$Row.companion.blueprint -ceq '8e43d402ca1a2ad44ac9d2c9fe99f32c')
    Assert-BarebackMesh $Row $Step
}
# Both legs are drawn where they are posed. The game's female doll once left the right one hanging inside the animal.
function Assert-BarebackBothLegs($m, [string]$Step) {
    $legs = @(Get-KmcPlanField $m 'pointsBelowKnee')
    if ($legs.Count -ne 2 -or [int]$legs[0] -lt 60 -or [int]$legs[1] -lt 60 -or [Math]::Abs([int]$legs[0] - [int]$legs[1]) -gt 0.25 * [Math]::Max([int]$legs[0], [int]$legs[1])) { throw "$Step draws $($legs -join ' and ') points below the left and the right knee: a leg is not where it is posed." }
}
# The drawn rider against the drawn mount: the measurement itself must be sound before its depths mean anything. The skin
# test must find the spine bone inside the animal and a point above the back outside it, and the baked rider must lie on
# the rider's own bones. A vertex counts with the bone that moves it, so a leg is held to a bound and gear that hangs beside
# it (a scabbard, the flaps of a mail skirt) is recorded under its own bone for judgement. The seat of the trousers rests
# in the coat by design, so only the legs below the knee are bounded.
function Assert-BarebackMesh($Row, [string]$Step, [switch]$FixedSeat) {
    $m = Get-KmcPlanField $Row.seat 'riderMesh'; $fault = Get-KmcPlanField $m 'fault'
    if ($null -eq $m -or $fault -or [int](Get-KmcPlanField $m 'vertices') -lt 2000 -or [int]$m.mountTriangles -lt 1000) { throw "$Step holds no measurement of the drawn rider: $fault" }
    $skin = Get-KmcPlanField $m 'skinCheck'
    # Five centimetres over the ground under the spine is outside the animal; a paw in stride may touch that point by a few millimetres (Smilodon, 51948761308: 4 mm).
    # The skin test's own proof needs the measured back's bone. A released fixed seat names none; its row then has no such proof.
    if (-not ($FixedSeat -and $null -eq $skin) -and ($null -eq $skin -or [double]$skin.spineBoneDepth -lt 0.05 -or [double]$skin.underBellyDepth -gt 0.01)) { throw "$Step skin test is unsound: spine bone $(Get-KmcPlanField $skin 'spineBoneDepth') deep, under the belly $(Get-KmcPlanField $skin 'underBellyDepth')." }
    foreach ($near in 'nearestToHead','nearestToKnee','nearestToFoot') { $far = Get-KmcPlanField $m.bakeCheck $near; if ($null -eq $far -or [double]$far -gt 0.20) { throw "$Step baked rider is $far m from its own bones ($near)." } }
    $body = Get-KmcPlanField $m 'bodyCheck'
    if ($null -eq $body -or $body.skinned -ne $true -or $null -eq $body.farthestFromBaked -or [double]$body.farthestFromBaked -gt 0.02) { throw "$Step drawn body is not the merged one: $($body.points) of $($body.merged) points, $($body.farthestFromBaked) m apart." }
    if ([int](Get-KmcPlanField $m 'byNearest') -ne 0) { throw "$Step holds $(Get-KmcPlanField $m 'byNearest') drawn meshes without bone weights: leg and gear cannot be told apart." }
    Assert-BarebackBothLegs $m $Step
    foreach ($part in 'shin','boot') { if ([double]$m.$part.deepest -gt 0.08) { throw "$Step drawn $part lies $($m.$part.deepest) m under the mount's skin ($($m.$part.over5cm) vertices deeper than 5 cm)." } }
}
# Both legs on one side: of the back they sit on, which sways and rolls in the animal's own animations; a record from before that was asked tells it of the
# animal's standing place only.
function Test-BarebackOneSide($Seat) {
    $own = Get-KmcPlanField $Seat 'legsOnOneSide'; if ($null -ne $own) { return $own -ne $false }
    return [double]$Seat.leftFoot.x * [double]$Seat.rightFoot.x -ge 0 -or [double]$Seat.leftKnee.x * [double]$Seat.rightKnee.x -ge 0
}
# The animal's own head and antlers against the line from the rider's hips to their head (world metres). A body is some 15 cm thick about that line.
# One posed measurement counts like a watched frame: a sweep of poses has no watch of its own. Both read the animal's corner points, not its faces: the
# 0.17 m to the middle of the body leave the depth of the rider's own body and a little more.
# A Gnome or Halfling is thinner than that, and corner points miss what passes between them. Since 26 December 2026 the drawn faces are compared too
# (RuntimeAutomationHost.BarebackHead.cs): nothing of the head may cross the rider's body, skinned gear with it, however far from the line; a head nearer
# than 0.17 m to the line must in that very frame be 2 cm clear of the drawn body.
# An animal whose mesh the game keeps from being read (the Monitor Lizard) has no head to compare; an Elk without one is a fault.
function Assert-BarebackHeadPosed($Seat, [string]$Step, [bool]$Antlers = $false) {
    $head = Get-KmcPlanField $Seat 'headToTrunk'; if ($null -eq $head) { if ($Antlers) { throw "$Step the antlers were not measured." }
        # Without a readable skin the head's bones stand for it (half a metre: they lie up to 0.3 m inside). Only rows of older runs lack the field.
        if ($Seat.PSObject.Properties.Name -cnotcontains 'headBoneToTrunk') { return }
        $bone = $Seat.headBoneToTrunk
        if ($null -eq $bone) { throw "$Step neither the skin nor the bones of the animal's head were measured." }
        if (-not ([double]$bone -ge 0.5)) { throw "$Step the bones of the animal's head are $bone m from the middle of the rider's body." }
        return
    }
    $faces = Get-KmcPlanField $Seat 'headContact'
    if ($null -eq $faces) { if ([double]$head -lt 0.17) { throw "$Step the animal's head or antlers are $head m from the middle of the rider's body." }; return }
    $fault = Get-KmcPlanField $faces 'fault'; $gap = Get-KmcPlanField $faces 'gap'
    if ($fault -or [int]$faces.unread -ne 0) { throw "$Step the animal's head was not compared with the drawn rider: $fault, $($faces.unread) mesh(es) unread." }
    if ([int]$faces.touching -ne 0) { throw "$Step the animal's head or antlers cross the drawn rider ($($faces.part), $($faces.touching) faces)." }
    $line = Get-KmcPlanField $faces 'line'
    if (([double]$head -lt 0.17 -or ($null -ne $line -and [double]$line -lt 0.17)) -and ([int]$faces.headTriangles -lt 1 -or [int]$faces.riderTriangles -lt 1 -or ($null -ne $gap -and [double]$gap -lt 0.02))) { throw "$Step the animal's head or antlers are $head m from the middle of the rider's body and $gap m from its skin." }
}
function Assert-BarebackHeadClear($Watch, [string]$Step, [bool]$Antlers) {
    $frames = Get-KmcPlanField $Watch 'headFrames'
    if ($null -eq $frames) { throw "Before $Step nothing says how near the animal's head came to the rider." }
    if ($Antlers -and [int]$frames -ne [int]$Watch.frames) { throw "Before $Step the antlers were measured on $frames of $($Watch.frames) frames." }
    # A head whose skin cannot be read (the Monitor Lizard's) is followed by its bones, which lie up to 0.3 m inside it. Every frame has the one or the
    # other. Runs of a build without that field (before 28 December 2026) keep their verdict: of the Monitor Lizard's head they say nothing.
    $bones = Get-KmcPlanField $Watch 'headBoneFrames'
    if ($null -ne $bones) {
        if ([int]$bones + [int]$frames -ne [int]$Watch.frames) { throw "Before $Step neither the skin nor the bones of the animal's head were followed on $([int]$Watch.frames - [int]$bones - [int]$frames) of $($Watch.frames) frames." }
        if ([int]$bones -gt 0 -and ($null -eq $Watch.minimumHeadBoneToTrunk -or -not ([double]$Watch.minimumHeadBoneToTrunk -ge 0.5))) { throw "Before $Step the bones of the animal's head came within $($Watch.minimumHeadBoneToTrunk) m of the middle of the rider's body ($($Watch.worstHeadBone))." }
    }
    if ([int]$frames -eq 0) { return }
    if ($null -eq $Watch.minimumHeadToTrunk) { throw "Before $Step the animal's head came within an unknown distance of the rider." }
    $unclear = Get-KmcPlanField $Watch 'framesHeadUnclear'
    if ($null -eq $unclear) { if ([double]$Watch.minimumHeadToTrunk -lt 0.17) { throw "Before $Step the animal's head or antlers came within $($Watch.minimumHeadToTrunk) m of the middle of the rider's body ($($Watch.worstHead))." }; return }
    if ([int]$unclear -ne 0) { throw "Before $Step the animal's head or antlers touched the drawn rider or came too near in $unclear frame(s), first at $(Get-KmcPlanField $Watch 'firstHeadUnclear'); nearest $(Get-KmcPlanField $Watch 'minimumHeadGap') m." }
}
# Everything measured between two observations (every sixth frame of the mounted pair against the live coat).
function Assert-BarebackWatch($Run, [string]$Step, [int]$Frames, [int]$Moving) {
    Assert-BarebackWatched (Get-KmcPlanRow $Run $Step).result.sinceLast $Step $Frames $Moving (@(@(Get-KmcPlanField (Get-KmcPlanRow $Run $Step).result 'seat') | Where-Object { [string](Get-KmcPlanField (Get-KmcPlanField $_ 'companion') 'blueprint') -ceq '8e43d402ca1a2ad44ac9d2c9fe99f32c' }).Count -gt 0)
}
function Assert-BarebackWatched($w, [string]$Step, [int]$Frames, [int]$Moving, [bool]$Antlers) {
    if ($null -eq $w -or $w.fault -or $w.frames -lt $Frames -or $w.moving -lt $Moving) { throw "$Step was measured on $($w.frames) frames, $($w.moving) moving: $($w.fault)" }
    if ($null -eq (Get-KmcPlanField $w 'framesLegsOnOneSide') -or $w.framesLegsOnOneSide -ne 0) { throw "Before $Step both legs were on one side in $(Get-KmcPlanField $w 'framesLegsOnOneSide') frames." }
    # Measured against the live skin in each frame's own pose: the hips never under it, a limb at most in light contact.
    if ([double]$w.maximumHipsInside -gt 0.03 -or [double]$w.maximumHipsAboveSurface -gt 0.35) { throw "Before $Step the hips were up to $($w.maximumHipsInside) under the skin and $($w.maximumHipsAboveSurface) above the coat ($($w.worstHips))." }
    foreach ($part in 'maximumThighInside','maximumKneeInside','maximumShinInside','maximumFootInside') { if ([double]$w.$part -gt 0.06) { throw "Before $Step $part was $($w.$part) ($($w.worstLeg), back tilt up to $($w.maximumBackTiltDegrees) degrees)." } }
    if ([int](Get-KmcPlanField $w 'meshFrames') -lt 1 -or (Get-KmcPlanField $w 'meshFault')) { throw "Before $Step the drawn rider was measured on $(Get-KmcPlanField $w 'meshFrames') frames: $(Get-KmcPlanField $w 'meshFault')" }
    foreach ($part in 'shin','boot') { if ([double](Get-KmcPlanField $w.meshDeepest $part) -gt 0.10) { throw "Before $Step the drawn $part lay $($w.meshDeepest.$part) m under the mount's skin ($($w.meshWorst.$part))." } }
    if ([double]$w.maximumDeclaredTopError -gt 0.08 -or [double]$w.maximumRiderEntityDistance -gt 0.70) { throw "Before $Step the seat point erred $($w.maximumDeclaredTopError) and the rule position reached $($w.maximumRiderEntityDistance) m." }
    Assert-BarebackHeadClear $w $Step $Antlers
}
# Size loss alone: no fall, no damage, no save, no attack, and no order of any party unit in these steps.
function Assert-BarebackNoRuleEvents($Run, [string[]]$Steps, [string]$What) {
    $bad = @($Run.events | Where-Object { $Steps -ccontains [string]$_.step -and ([string]$_.k -cin @('prone','deal','save','maneuver','attack','life') -or ([string]$_.k -ceq 'command' -and [string]$_.phase -ceq 'act')) })
    if ($bad.Count) { throw "$What raised $($bad.Count) rule event(s): $(@($bad | ForEach-Object { $_.k }) -join ',')." }
}
# The one landing check of a rider whose mount went down: Mobility against the fixture's DC 15 (falls of these plans), rolled once, its outcome recorded and its
# total that of its own die. Falls: the steps of all falls of the run, this one's among them. Any other Mobility check of the rider is a second landing.
function Assert-BarebackLanding($Run, [string]$Step, [bool]$Safe, [string[]]$Falls = @($Step)) {
    $every = @($Run.events | Where-Object { [string]$_.k -ceq 'skill' -and [string]$_.by -ceq 'rider' -and [string](Get-KmcPlanField $_ 'stat') -ceq 'SkillMobility' })
    if ((@($every | ForEach-Object { [string]$_.step }) -join ',') -cne ($Falls -join ',')) { throw "The rider made $($every.Count) landing check(s), in '$(@($every | ForEach-Object { $_.step }) -join ', ')', not one in each of '$($Falls -join ', ')'." }
    $check = @($every | Where-Object { [string]$_.step -ceq $Step })[0]; $passed = Get-KmcPlanField $check 'passed'; $total = Get-KmcPlanField $check 'total'
    if ([string](Get-KmcPlanField $check 'dc') -cne '15') { throw "$Step rolled against DC $(Get-KmcPlanField $check 'dc'), not 15." }
    if ($passed -isnot [bool] -or ($total -isnot [int] -and $total -isnot [long])) { throw "$Step does not say how the landing went." }
    $dice = @($Run.events | Where-Object { [string]$_.k -ceq 'die' -and [string](Get-KmcPlanField $_ 'roll') -ceq 'skill' -and [string]$_.by -ceq 'rider' -and [string]$_.step -ceq $Step -and $_.rule -eq $check.id -and $_.die -eq 20 })
    if ($dice.Count -ne 1 -or $dice[0].value -ne $check.d20) { throw "$Step shows a d20 of $($check.d20) that was never rolled for it." }
    # A die the plan declares for the landing must be the landing's own: another check of the rider that took it would leave the outcome to chance.
    if (@($Run.events | Where-Object { [string]$_.k -ceq 'die' -and [string](Get-KmcPlanField $_ 'roll') -ceq 'skill' -and [string]$_.by -ceq 'rider' -and [string]$_.step -ceq $Step -and $null -ne (Get-KmcPlanField $_ 'forced') }).Count -and
        $null -eq (Get-KmcPlanField $dice[0] 'forced')) { throw "$Step gave its declared die to another check of the rider." }
    $more = 0; foreach ($bonus in @($check.modifiers)) { if ($null -ne $bonus) { $more += [int]$bonus.v } }
    if ([int]$check.d20 + [int]$check.value + $more -ne $total) { throw "$Step makes $total of a $($check.d20) and $([int]$check.value + $more)." }
    if ($passed -ne ($total -ge 15)) { throw "$Step calls a landing with $total against 15 $(if ($passed) { 'passed' } else { 'failed' })." }
    if ($passed -ne $Safe) { throw "$Step landed $(if ($passed) { 'safely' } else { 'badly' }) with $total against 15, and the plan sets the other." }
}
# What the unseating step itself recorded of both units, before and after: no hit point lost, nobody prone or unconscious,
# and no action taken from either (a cooldown only ever runs down).
function Assert-BarebackUnseatCost($Run, [string]$Step) {
    $row = Get-KmcPlanRow $Run $Step
    foreach ($name in 'rider','riderMount') {
        $before = @($row.before | Where-Object { $_.unit -ceq $name }); $after = @($row.after | Where-Object { $_.unit -ceq $name })
        if ($before.Count -ne 1 -or $after.Count -ne 1) { throw "$Step did not record $name before and after." }
        if ($after[0].hp -ne $before[0].hp -or $after[0].prone -ne $false -or $after[0].life -cne $before[0].life) { throw "$Step cost $name hit points, its footing or its consciousness." }
        for ($i = 0; $i -lt 3; $i++) { if ([double]$after[0].actions[$i] -gt [double]$before[0].actions[$i] + 0.01) { throw "$Step took an action from $name (cooldown $i went from $($before[0].actions[$i]) to $($after[0].actions[$i]))." } }
    }
}
# Whom a plan seats, from its declared profile: a dwarf, or a Halfling where the companion never grows enough for a Medium rider (the Leopard in the base game).
function Get-BarebackRider([string]$Profile) { if ($Profile -clike 'small-halfling-*') { return [pscustomobject]@{ size = 'Small'; race = 'Halfling' } }; return [pscustomobject]@{ size = 'Medium'; race = 'Dwarf' } }
# The Small rig's own profile on this species, from its native skeleton name.
function Get-BarebackSmallProfile($Row, [string]$Species) {
    if ([string]$Row.rig.skeleton -cnotmatch '^(Male|Female)(Halfling|Gnome)(?:_(fat|thin))?$') { throw "Unknown Small skeleton $($Row.rig.skeleton)." }
    return 'small-' + $Matches[2].ToLowerInvariant() + '-' + $Matches[1].ToLowerInvariant() + $(if ($Matches[3]) { '-' + $Matches[3] }) + '-' + $Species.ToLowerInvariant().Replace(' ', '') + '-v1'
}

function Assert-BarebackSameSeat {
    # The game pitches the animal's model to the ground it stands on, so the same seat is a different place over the
    # unit's root on a different slope. What must repeat is the rule position and where the hips sit over the back.
    param($First, $Second)
    # A rider's seat is worked out from its legs at the animal's drawn size: after a growth it is another place in the animal's own frame, and each seat
    # is then held to the fit itself (Assert-BarebackSeated), not to the other one.
    if ([Math]::Abs([double]$Second.seat.mountWorldScale.y / [double]$First.seat.mountWorldScale.y - 1) -gt 0.005) {
        if ([string]$First.companion.size -ceq [string]$Second.companion.size) { throw 'The animal is drawn at another scale without another size.' }; return }
    $far = 0.0
    foreach ($axis in 'x','y','z') {
        if ([Math]::Abs([double]$Second.seat.riderRoot.$axis - [double]$First.seat.riderRoot.$axis) -gt 0.005) { throw "The second rule position differs from the first by $([Math]::Round([double]$Second.seat.riderRoot.$axis - [double]$First.seat.riderRoot.$axis, 4)) on $axis." }
        # A saddle is raised along the back, which the ground tilts, and the hips sit 0.06 of its size behind its dip; the rider's own clearance over it is upright. The first two are taken off.
        $offsets = foreach ($row in $First, $Second) { [double]$row.seat.hips.$axis - [double]$row.seat.declaredSeatTop.$axis - [double]$row.saddleSize / [double]$row.seat.mountWorldScale.$axis * (0.30 * [double]$row.seat.backUp.$axis - 0.06 * [double]$row.seat.backForward.$axis) }
        # Both are measured along the animal's own axes; each times its own scale gives metres in the world.
        $far += [Math]::Pow($offsets[1] * [double]$Second.seat.mountWorldScale.$axis - $offsets[0] * [double]$First.seat.mountWorldScale.$axis, 2)
    }
    $far = [Math]::Sqrt($far); if (-not ($far -le 0.01)) { throw "The second seat sits $([Math]::Round($far, 4)) m away from the first, measured from the back." }
}
# The least turn of the trunk that shows an animal's watchful idle, from its own animations: the Dog turns 30 degrees and more, the Wolf 11 to 15, the Elk 10.
# The Smilodon has such an idle too, but the game never plays it: its varied idles (Smilodon_AnimationSet_VariantIdle) list no clip of their own, only one for
# a class that is not named, at chance 0.
function Get-BarebackWatchfulTurn([string]$Species) {
    switch -CaseSensitive ($Species) { 'Dog' { return 15 } 'Wolf' { return 6 } 'Elk' { return 6 } 'Smilodon' { return 0 } default { throw "Nothing is known of a watchful idle of the $Species." } }
}
# A pair that only stood, through the idle in which the animal turns its trunk under the seat (cavalier-plans/bearboar-*-stands.json).
function Assert-BarebackStood($Watch, [string]$Step, [string]$Wait, [double]$Least) {
    # Nobody moves or strikes here: every sampled frame is held to the depth of a posed seat, not to the 10 cm of a pair in motion.
    # The watch begins with the mounting: the last frames of that one order are no fault, and no turn counts in them.
    if ([int]$Watch.moving -ne 0 -or [int]$Watch.acting -gt 3) { throw "Before $Step the pair moved in $($Watch.moving) and acted in $($Watch.acting) frames; it was to stand." }
    foreach ($part in 'shin','boot') { $deep = Get-KmcPlanField $Watch.meshDeepest $part; if ($null -eq $deep -or [double]$deep -gt 0.08) { throw "Before $Step the drawn $part lay $deep m under the mount's skin while it only stood ($($Watch.meshWorst.$part))." } }
    $turned = Get-KmcPlanField $Watch 'maximumBackYawDegrees'; $when = [string](Get-KmcPlanField $Watch 'worstYaw')
    if ($null -eq $turned) { throw "$Step does not say how far the trunk turned." }
    # A newer record keeps the greatest turn of each step while nobody moved or acted: then a greater one under the pictures does not hide that of the wait.
    $still = Get-KmcPlanField $Watch 'stillYaw'; if ($null -ne $still -and $null -ne (Get-KmcPlanField $still $Wait)) { $turned = [double](Get-KmcPlanField $still $Wait); $when = "$Wait@0" }
    # An animal without a watchful idle has no turn to show; its seat was held to the same depth above.
    if ($Least -eq 0) { return }
    if ([double]$turned -lt $Least) { throw "Not exercised: before $Step the trunk turned at most $turned degrees, so the watchful idle was not seen." }
    # The turn belongs to this minute and this rider, not to the mounting or to the rider before.
    if ($when -cnotmatch ('^' + [Regex]::Escape($Wait) + '@\d+$')) { throw "Not exercised: before $Step the trunk turned most at '$when', not while the pair stood." }
}
# A Small rider on the released fixed seats: the Riding Dog and the Horse. $RiderSize is the size now; an enlarged one is drawn 1/0.66 times as large and sits that much higher.
function Assert-SmallSaddle($Row, [string]$Step, [string]$Mount, [string]$RiderSize = 'Small') {
    $scale = $(if ($RiderSize -ceq 'Medium') { 1 / 0.66 } elseif ($RiderSize -ceq 'Small') { 1.0 } else { throw "No rule for a $RiderSize Halfling." })
    $dog = 'RidingDog'; $horse = '4016c7db400ab721ff125aef9e65e202'
    if ($Mount -ceq $dog) { if ([string]$Row.companion.pairProfile -cnotmatch '^small-halfling-(male|female)(-fat|-thin)?-ridingdog-v1$') { throw "$Step rides $($Row.companion.blueprintName) on $($Row.companion.pairProfile)." } }
    else { Assert-KmcPlanEqual $Row.companion.blueprint $horse "$Step mount"; if ([string]$Row.companion.pairProfile -cnotmatch '^small-(default-halfling|halfling-(male|female)(-fat|-thin)?)-horse-v1$') { throw "$Step has the profile $($Row.companion.pairProfile)." } }
    # The Riding Dog wears the Horse's saddle in place of its older pad (owner's order of 25 December 2026).
    if ($Mount -ceq $dog) { $tack = Get-KmcPlanField $Row.companion 'tack'; if ($null -eq $tack -or $tack.horseSaddle -ne $true -or $tack.drawnWithAnimal -ne $true -or [int]$tack.vertices -lt 500) { throw "$Step dog does not wear the Horse's saddle." }; Assert-DogSaddle (Get-KmcPlanField $tack 'drawn') $Step }
    if ($Row.mounted -ne $true -or $Row.poseHealthy -ne $true -or $Row.poseFailure -or $Row.poseProfile -cne $Row.companion.pairProfile -or $Row.footClamps -ne 0) { throw "$Step is not a healthy seat (mounted $($Row.mounted), pose $($Row.poseProfile), failure '$($Row.poseFailure)', clamps $($Row.footClamps))." }
    Assert-KmcPlanEqual $Row.riderSize $RiderSize "$Step rider size"; Assert-KmcPlanEqual $Row.riderOriginalSize 'Small' "$Step rider's own size"
    $s = $Row.seat
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([Math]::Abs([double]$s.riderWorldScale.$axis) - $scale) -gt 0.002) { throw "$Step changed the rider's size: $($s.riderWorldScale.$axis) on $axis." } }
    if ($s.surfacePoints -lt 500 -or $null -eq $s.hipsAboveSurface) { throw "$Step measured no live surface." }
    if ([double]$s.hipsAboveSurface -lt -0.03 -or [double]$s.hipsAboveSurface -gt 0.30 * $scale) { throw "$Step hips are $($s.hipsAboveSurface) above the back." }
    # A dog that twists and barks swings its back up to 0.14 to one side of its own root, and the rider with it: there the middle is that of the coat under the hips. In six
    # recorded runs the rider was at most 0.046 off it.
    $aside = $(if ($Mount -ceq $dog) { [double]$s.hips.x - [double]$s.surfaceCentre } else { [double]$s.hips.x }); $most = $(if ($Mount -ceq $dog) { 0.06 } else { 0.10 })
    # Where the legs are judged from the Dog's live saddle, the hips are too, by what the seat hangs from: the middle of the coat wanders by itself, up to 0.077 from a rider who
    # sat 0.007 off his seat (run 52157344563). In 47 recorded seats the seated were at most 0.040 off it, and riders set aside on purpose 0.070 to 0.090 (52244646862).
    if ($Mount -ceq $dog -and [string](Get-KmcPlanField $s 'legsFrom') -ceq 'saddle of the Riding Dog') { $off = Get-KmcPlanField $s 'hipsBesideSeat'; if ($off -isnot [ValueType]) { throw "$Step does not say where the hips are beside the seat." }; $aside = [double]$off }
    if (-not ([Math]::Abs($aside) -le $most)) { throw "$Step hips are $aside beside the middle." }
    if (Test-BarebackOneSide $s) { throw "$Step legs are on one side." }
    Assert-BarebackMesh $Row $Step
}
# Two pairs side by side (Assert-BarebackParty.ps1, bearboar-bear-savepairs and its loading run): one unit's own row, and the pair on a released fixed seat.
function Get-BarebackPair($Run, [string]$Step, [string]$Unit) {
    $rows = @(@((Get-KmcPlanRow $Run $Step).result.seat) | Where-Object { $_.unit -ceq $Unit })
    if ($rows.Count -ne 1) { throw "$Step holds no single seat row of $Unit." }
    return $rows[0]
}
# The partner on its released fixed seat (a human sits 0.36 to 0.38 above the Horse's back): a healthy pose under its own profile, the rider over the middle with a leg on each side, drawn, and wearing its tack.
function Assert-BarebackPartner($Row, [string]$Step, [string]$partner) {
    Assert-KmcPlanEqual $Row.companion.species $partner "$Step second mount"
    if ($Row.mounted -ne $true -or $Row.poseHealthy -ne $true -or $Row.poseFailure -or [string]::IsNullOrEmpty([string]$Row.poseProfile) -or $Row.poseProfile -cne $Row.companion.pairProfile -or $Row.footClamps -ne 0) { throw "$Step second pair is not a healthy seat (pose $($Row.poseProfile), failure '$($Row.poseFailure)', clamps $($Row.footClamps))." }
    $s = $Row.seat; $dog = $partner -ceq 'Riding Dog'
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([Math]::Abs([double]$s.riderWorldScale.$axis) - 1) -gt 0.002) { throw "$Step changed the second rider's size: $($s.riderWorldScale.$axis) on $axis." } }
    if ($s.surfacePoints -lt 500 -or $null -eq $s.hipsAboveSurface -or [double]$s.hipsAboveSurface -lt -0.03 -or [double]$s.hipsAboveSurface -gt $(if ($dog) { 0.30 } else { 0.45 })) { throw "$Step second rider's hips are $($s.hipsAboveSurface) above the back." }
    $aside = $(if ($dog) { [double]$s.hips.x - [double]$s.surfaceCentre } else { [double]$s.hips.x }); if (-not ([Math]::Abs($aside) -le $(if ($dog) { 0.06 } else { 0.10 }))) { throw "$Step second rider's hips are $aside beside the middle." }
    if (Test-BarebackOneSide $s) { throw "$Step second rider's legs are on one side." }
    Assert-BarebackHeadPosed $s "$Step, second mount:"
    if ([double]$Row.riderEntityDistance -gt 0.70) { throw "$Step second rider's rule position is $($Row.riderEntityDistance) m from its mount's." }
    if ($dog) { $tack = Get-KmcPlanField $Row.companion 'tack'; if ($null -eq $tack -or $tack.worn -ne $true -or $tack.horseSaddle -ne $true -or $tack.drawnWithAnimal -ne $true -or [int]$tack.vertices -lt 500) { throw "$Step Riding Dog does not wear its saddle." }; Assert-DogSaddle (Get-KmcPlanField $tack 'drawn') $Step }
}
