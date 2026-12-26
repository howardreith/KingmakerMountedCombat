param($Run)
# A Small rider on the released mounts (cavalier-plans/small-saddles.json): the Riding Dog, the Horse, and a Horse that had already grown
# when the rider mounted it. The anchor under a Small rider stands at the world's own scale since 24 December 2026; the released mod ended
# the last of these pairs at once, so its fit is measured here for the first time.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$dog = 'RidingDog'; $horse = '4016c7db400ab721ff125aef9e65e202'
function Assert-SmallSaddle($Row, [string]$Step, [string]$Mount) {
    if ($Mount -ceq $dog) { if ([string]$Row.companion.pairProfile -cnotmatch '^small-halfling-(male|female)(-fat|-thin)?-ridingdog-v1$') { throw "$Step rides $($Row.companion.blueprintName) on $($Row.companion.pairProfile)." } }
    else { Assert-KmcPlanEqual $Row.companion.blueprint $horse "$Step mount"; if ([string]$Row.companion.pairProfile -cnotmatch '^small-(default-halfling|halfling-(male|female)(-fat|-thin)?)-horse-v1$') { throw "$Step has the profile $($Row.companion.pairProfile)." } }
    # The Riding Dog wears the Horse's saddle in place of its older pad (owner's order of 25 December 2026).
    if ($Mount -ceq $dog) { $tack = Get-KmcPlanField $Row.companion 'tack'; if ($null -eq $tack -or $tack.horseSaddle -ne $true -or $tack.drawnWithAnimal -ne $true -or [int]$tack.vertices -lt 500) { throw "$Step dog does not wear the Horse's saddle." }; Assert-DogSaddle (Get-KmcPlanField $tack 'drawn') $Step }
    if ($Row.mounted -ne $true -or $Row.poseHealthy -ne $true -or $Row.poseFailure -or $Row.poseProfile -cne $Row.companion.pairProfile -or $Row.footClamps -ne 0) { throw "$Step is not a healthy seat (mounted $($Row.mounted), pose $($Row.poseProfile), failure '$($Row.poseFailure)', clamps $($Row.footClamps))." }
    Assert-KmcPlanEqual $Row.riderSize 'Small' "$Step rider size"; Assert-KmcPlanEqual $Row.riderOriginalSize 'Small' "$Step rider's own size"
    $s = $Row.seat
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([Math]::Abs([double]$s.riderWorldScale.$axis) - 1) -gt 0.002) { throw "$Step changed the rider's size: $($s.riderWorldScale.$axis) on $axis." } }
    if ($s.surfacePoints -lt 500 -or $null -eq $s.hipsAboveSurface) { throw "$Step measured no live surface." }
    if ([double]$s.hipsAboveSurface -lt -0.03 -or [double]$s.hipsAboveSurface -gt 0.30) { throw "$Step hips are $($s.hipsAboveSurface) above the back." }
    # A dog that twists and barks swings its back up to 0.14 to one side of its own root, and the rider with it: there the middle is that of the coat under the hips. In six
    # recorded runs the rider was at most 0.046 off it.
    $aside = $(if ($Mount -ceq $dog) { [double]$s.hips.x - [double]$s.surfaceCentre } else { [double]$s.hips.x }); $most = $(if ($Mount -ceq $dog) { 0.06 } else { 0.10 })
    if (-not ([Math]::Abs($aside) -le $most)) { throw "$Step hips are $aside beside the middle." }
    if ([double]$s.leftFoot.x * [double]$s.rightFoot.x -ge 0 -or [double]$s.leftKnee.x * [double]$s.rightKnee.x -ge 0) { throw "$Step legs are on one side." }
    Assert-BarebackMesh $Row $Step
}
foreach ($where in @(@('dog', $dog, 'a Halfling on the Riding Dog'), @('horse', $horse, 'a Halfling on the Horse'), @('grown', $horse, 'a Halfling mounts a Horse that had already grown'))) {
    $key = $where[0]; $mount = $where[1]; $who = if ($key -ceq 'dog') { 'rider' } else { 'second' }
    Case $where[2] {
        $row = Get-BarebackSeat $Run "seat-$key" $who; Assert-SmallSaddle $row "seat-$key" $mount
        [void](Get-BarebackShots $Run "seat-$key" 8)
        $rode = Get-BarebackSeat $Run "rode-$key" $who; Assert-SmallSaddle $rode "rode-$key" $mount
        # And in between: this seat is a fixed one, sampled while it is ridden since the left-handed riders' correction.
        $w = (Get-KmcPlanRow $Run "rode-$key").result.sinceLast
        if ($null -eq $w -or $w.fault -or $w.meshFault -or $w.frames -lt 8 -or $w.moving -lt 5 -or $w.meshFrames -lt 1) { throw "The ride on $key was measured on $($w.frames) frames, $($w.moving) moving: $($w.fault) $($w.meshFault)" }
        if ($null -eq (Get-KmcPlanField $w 'framesLegsOnOneSide') -or $w.framesLegsOnOneSide -ne 0) { throw "In the ride on $key both legs were on one side in $($w.framesLegsOnOneSide) frames." }
        foreach ($part in 'shin','boot') { if ([double](Get-KmcPlanField $w.meshDeepest $part) -gt 0.10) { throw "In the ride on $key the drawn $part lay $($w.meshDeepest.$part) m under the skin ($($w.meshWorst.$part))." } }
        # One pair through the ride: nothing ended and replaced it.
        if ($rode.pair.id -cne $row.pair.id -or $rode.pair.generation -ne $row.pair.generation) { throw "The pair on $key was replaced during its ride." }
        if ((Get-KmcPlanRow $Run "off-$key").result.dismounted -ne $true) { throw "$key did not dismount by the ordinary control." }
        if ($key -ceq 'grown') {
            $before = Get-BarebackSeat $Run 'seat-horse' $who
            if ($script:BarebackSizes[[string]$row.companion.size] -ne $script:BarebackSizes[[string]$before.companion.size] + 1 -or [double]$row.seat.mountWorldScale.y -le [double]$before.seat.mountWorldScale.y * 1.2) { throw "The Horse did not grow: $($before.companion.size) to $($row.companion.size)." }
        }
    }
}
if ($Run.finish.mounted -ne 0) { throw 'The rider was still mounted at the end.' }
