# A rider on the Horse or the Mammoth, and a dwarf on their measured backs: shared by Assert-DwarfSeat.ps1 and Assert-LeftHandSeat.ps1,
# whose parameters $Species, $PetUnit and $Profile these functions read.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
# The Mammoth's seat is fixed under its root for the whole ride: every rider sits at the declared resting place of its back
# (MountedRiderPoseProfiles.MammothRestingSeat), whatever the back was doing in the frame of mounting. Both the drawn rider and its place for the rules, at
# the moments looked at; 0.005 is a distance in the mount's own measure, 0.8 cm in the world on a Large Mammoth.
function Assert-MammothPlace($Row, [string]$Step) {
    $rest = @{ x = 0.0; y = 1.054; z = -0.15 }
    foreach ($kind in @(@('rider', (Get-KmcPlanField $Row.seat 'riderRoot')), @('rider''s place for the rules', (Get-KmcPlanField $Row 'riderEntityFromMount')))) {
        $place = $kind[1]; $sum = 0.0
        foreach ($axis in 'x','y','z') {
            $at = Get-KmcPlanField $place $axis; if ($at -isnot [int] -and $at -isnot [long] -and $at -isnot [double] -and $at -isnot [decimal]) { throw "$Step does not say where the $($kind[0]) is on the Mammoth ($axis)." }
            $sum += [Math]::Pow([double]$at - $rest[$axis], 2)
        }
        if (-not ([Math]::Sqrt($sum) -le 0.005)) { throw "$Step $($kind[0]) is at $($place.x), $($place.y), $($place.z), not at the Mammoth's resting place." }
    }
}
function Assert-ShortLegPair($Row, [string]$Step) {
    Assert-KmcPlanEqual $Row.companion.blueprint $PetUnit "$Step mount"
    Assert-KmcPlanEqual $Row.companion.species $Species "$Step species"
    if ($Row.mounted -ne $true -or $Row.poseHealthy -ne $true -or $Row.poseFailure -or $Row.poseProfile -cne $Profile -or $Row.companion.pairProfile -cne $Profile) { throw "$Step is not a healthy seat on $Profile (pose $($Row.poseProfile), failure '$($Row.poseFailure)')." }
    # The Horse's ordinary seat still settles underneath, for every rider: what it reports is what it always was.
    if ($Species -ceq 'Horse' -and [string]$Row.presentation -cnotlike '*seatCalibration=settled;*') { throw "$Step seat has not settled." }
    if ($Species -ceq 'Mammoth') { Assert-MammothPlace $Row $Step }
    Assert-BarebackBothLegs (Get-KmcPlanField $Row.seat 'riderMesh') $Step
    if ([double]$Row.seat.leftFoot.x * [double]$Row.seat.rightFoot.x -ge 0) { throw "$Step legs are on one side." }
}
function Assert-DwarfSeated($Row, [string]$Step) {
    Assert-ShortLegPair $Row $Step
    $s = $Row.seat
    if ($null -eq (Get-KmcPlanField $s 'declaredSeatTop')) { throw "$Step dwarf does not sit on the measured back." }
    # On the Horse the pose is tried once while it is set up, before the seat knows its back: the human's foot target, one per leg, is
    # beyond a dwarf's reach there. Nothing of that trial is drawn. Any later frame would add two more.
    if ($Row.footClamps -gt $(if ($Species -ceq 'Horse') { 2 } else { 0 })) { throw "$Step clamped $($Row.footClamps) foot target(s)." }
    # On a tilted back the highest coat beside the seat stands up to 0.08 x tan(tilt) over its own place (BarebackSeatChecks.ps1): only that side is excused.
    $tilt = Get-KmcPlanField $s 'backTiltDegrees'; $low = 0.06 + $(if ($null -eq $tilt) { 0 } else { 0.08 * [Math]::Tan([Math]::Min(60, [double]$tilt) * [Math]::PI / 180) })
    if ([double]$s.declaredTopMinusSurface -gt 0.06 -or [double]$s.declaredTopMinusSurface -lt -$low) { throw "$Step declared seat point is $($s.declaredTopMinusSurface) from the live back." }
    if ([double]$s.hipsAboveSurface -lt 0.02 -or [double]$s.hipsAboveSurface -gt 0.25) { throw "$Step hips are $($s.hipsAboveSurface) above the back." }
    # Over the middle of the animal, not beside it.
    if ([Math]::Abs([double]$s.hips.x - [double]$s.declaredSeatTop.x) -gt 0.01) { throw "$Step hips are $([double]$s.hips.x - [double]$s.declaredSeatTop.x) off the centre line." }
    foreach ($part in 'hipsInside','thighInside','kneeInside','shinInside','footInside') { if ($null -eq $s.$part -or [double]$s.$part -gt 0.03) { throw "$Step $part is $($s.$part) under the skin." } }
    foreach ($part in 'leftKneeBendDegrees','rightKneeBendDegrees') { if ([double]$s.$part -lt 60 -or [double]$s.$part -gt 172) { throw "$Step $part is $($s.$part)." } }
    $drop = ([double]$s.hips.y - 0.5 * ([double]$s.leftFoot.y + [double]$s.rightFoot.y)) * [double]$s.mountWorldScale.y; $leg = [double]$Row.rig.thigh + [double]$Row.rig.shin
    if ($leg -le 0 -or $drop -lt 0.06 * $leg) { throw "$Step feet hang $drop m below the hips on a leg of $leg m: the legs are not astride." }
    Assert-BarebackMesh $Row $Step
}
