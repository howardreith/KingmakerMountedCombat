param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# Riders with short legs on the Horse or the Mammoth (cavalier-plans/dwarf-horse.json and dwarf-mammoth.json). A dwarf sits on the
# animal's measured back; a human keeps the older fixed seat, which these plans only recognise and record.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
function Assert-ShortLegPair($Row, [string]$Step) {
    Assert-KmcPlanEqual $Row.companion.blueprint $PetUnit "$Step mount"
    Assert-KmcPlanEqual $Row.companion.species $Species "$Step species"
    if ($Row.mounted -ne $true -or $Row.poseHealthy -ne $true -or $Row.poseFailure -or $Row.poseProfile -cne $Profile -or $Row.companion.pairProfile -cne $Profile) { throw "$Step is not a healthy seat on $Profile (pose $($Row.poseProfile), failure '$($Row.poseFailure)')." }
    # The Horse's ordinary seat still settles underneath, for every rider: what it reports is what it always was.
    if ($Species -ceq 'Horse' -and [string]$Row.presentation -cnotlike '*seatCalibration=settled;*') { throw "$Step seat has not settled." }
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
    if ([Math]::Abs([double]$s.declaredTopMinusSurface) -gt 0.06) { throw "$Step declared seat point is $($s.declaredTopMinusSurface) from the live back." }
    if ([double]$s.hipsAboveSurface -lt 0.02 -or [double]$s.hipsAboveSurface -gt 0.25) { throw "$Step hips are $($s.hipsAboveSurface) above the back." }
    # Over the middle of the animal, not beside it.
    if ([Math]::Abs([double]$s.hips.x - [double]$s.declaredSeatTop.x) -gt 0.01) { throw "$Step hips are $([double]$s.hips.x - [double]$s.declaredSeatTop.x) off the centre line." }
    foreach ($part in 'hipsInside','thighInside','kneeInside','shinInside','footInside') { if ($null -eq $s.$part -or [double]$s.$part -gt 0.03) { throw "$Step $part is $($s.$part) under the skin." } }
    foreach ($part in 'leftKneeBendDegrees','rightKneeBendDegrees') { if ([double]$s.$part -lt 60 -or [double]$s.$part -gt 172) { throw "$Step $part is $($s.$part)." } }
    $drop = ([double]$s.hips.y - 0.5 * ([double]$s.leftFoot.y + [double]$s.rightFoot.y)) * [double]$s.mountWorldScale.y; $leg = [double]$Row.rig.thigh + [double]$Row.rig.shin
    if ($leg -le 0 -or $drop -lt 0.06 * $leg) { throw "$Step feet hang $drop m below the hips on a leg of $leg m: the legs are not astride." }
    Assert-BarebackMesh $Row $Step
}
foreach ($step in @($Run.plan.steps | Where-Object { $_.do -ceq 'observe' -and [string]$_.id -clike 'seat-*' })) {
    $key = ([string]$step.id).Substring(5); $parts = $key.Split('-'); $left = $parts.Count -gt 3
    Case ("$($parts[0]) $($parts[1]) preset $($parts[2])" + $(if ($left) { ' left-handed' })) {
        $row = Get-BarebackSeat $Run $step.id
        if ([string]$row.rig.race -notlike "*$($parts[0])*" -or ([string]$row.rig.gender).ToLowerInvariant() -cne $parts[1] -or [bool]$row.rig.mirror -ne $left) { throw "$($step.id) seats $($row.rig.race) $($row.rig.gender), mirror $($row.rig.mirror)." }
        if ($parts[0] -ceq 'dwarf') { Assert-DwarfSeated $row $step.id }
        else {
            Assert-ShortLegPair $row $step.id
            if ($null -ne (Get-KmcPlanField $row.seat 'declaredSeatTop')) { throw "$($step.id) human left the older seat." }
        }
        [void](Get-BarebackShots $Run $step.id 4)
        if ((Get-KmcPlanRow $Run ('off-' + $key)).result.dismounted -ne $true) { throw "$($step.id) did not dismount by the ordinary control." }
    }
    # The first dwarf rides and fights before the next body mounts, and the plan declares its cases in that order.
    if ($key -cne 'dwarf-male-0') { continue }
    Case 'the seat through a ride' {
        Assert-DwarfSeated (Get-BarebackSeat $Run 'rode') 'rode'
        Assert-BarebackWatch $Run 'rode' 8 5
    }
    Case 'the seat through an attack' {
        $swings = @($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and [string]$_.step -ceq 'hit-pair' -and [string]$_.by -ceq 'rider' -and [string]$_.to -ceq 't-pair' })
        if ((Get-KmcPlanRow $Run 'hit-pair').result.acted -ne $true -or $swings.Count -lt 1) { throw "Mounted, the dwarf made $($swings.Count) attack(s)." }
        Assert-DwarfSeated (Get-BarebackSeat $Run 'fought') 'fought'
        Assert-BarebackWatch $Run 'fought' 5 1
    }
}
if ($Run.finish.mounted -ne 0) { throw 'The rider was still mounted at the end.' }
if ($Species -ceq 'Mammoth' -and (Get-KmcPlanRow $Run 'release').result.released -cnotmatch '^[0-9a-f-]{36}$') { throw 'The disposable companion was not released at the end.' }
