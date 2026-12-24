param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# The assertions shared by the Bear and the Boar plan of a Medium dwarf (cavalier-plans/bearboar-*.assert.ps1).
$sizes = @{ Fine = 0; Diminutive = 1; Tiny = 2; Small = 3; Medium = 4; Large = 5; Huge = 6; Gargantuan = 7; Colossal = 8 }
function Seat([string]$Step) {
    $rows = @((Get-KmcPlanRow $Run $Step).result.seat)
    if ($rows.Count -ne 1 -or $rows[0].unit -cne 'rider') { throw "$Step holds no single seat row of the rider." }
    return $rows[0]
}
function Shots([string]$Step, [int]$Least) {
    $shots = @((Get-KmcPlanRow $Run $Step).result.shots)
    if ($shots.Count -lt $Least -or @($shots | Where-Object { $_.error -or [string]$_.file -cnotmatch '^movement-visuals/sprint5-bareback-[a-z0-9-]+\.png$' -or [string]$_.sha256 -cnotmatch '^[0-9a-f]{64}$' }).Count) { throw "$Step holds $($shots.Count) usable renders, not $Least." }
    return $shots
}
# The rule itself, read from the two live units: the control is enabled exactly when the companion is larger than the rider.
function Rule($Row, [string]$Step) {
    $rider = $sizes[[string]$Row.riderSize]; $mount = $sizes[[string]$Row.companion.size]
    if ($null -eq $rider -or $null -eq $mount) { throw "$Step shows an unknown size." }
    Assert-KmcPlanEqual $Row.companion.blueprint $PetUnit "$Step companion unit"
    Assert-KmcPlanEqual $Row.companion.species $Species "$Step species"
    Assert-KmcPlanEqual $Row.riderOriginalSize 'Medium' "$Step rider's own size"
    Assert-KmcPlanEqual ([bool]$Row.mountControl.enabled) ($mount -gt $rider) "$Step control against the sizes $($Row.riderSize) and $($Row.companion.size)"
    if ($Row.mountControl.visible -ne $true) { throw "$Step lost the control." }
    return [pscustomobject]@{ rider = $rider; mount = $mount }
}
function Refusal($Row, [string]$Step) {
    $reason = [string]$Row.mountControl.reason
    if ($reason -cnotlike "*This $Species is $($Row.companion.size) now.*" -or $reason -cnotlike '*at least one size category larger*' -or
        $reason -clike '*own an exact*' -or $reason -clike '*body rig*' -or $reason -clike '*Polymorphed*') { throw "$Step refuses with: $reason" }
    if ([string]$Row.companion.pairRefusal -cne $reason -or $null -ne $Row.companion.pairProfile) { throw "$Step names a profile or another refusal." }
}
function Seated($Row, [string]$Step) {
    if ($Row.mounted -ne $true -or $Row.poseHealthy -ne $true -or $Row.poseFailure -or $Row.poseProfile -cne $Profile -or $Row.companion.pairProfile -cne $Profile -or
        [string]$Row.presentation -cnotlike '*seatCalibration=bareback;*' -or $Row.footClamps -ne 0) { throw "$Step is not a healthy bareback seat on $Profile." }
    $s = $Row.seat
    if ($s.surfacePoints -lt 500) { throw "$Step measured no live surface." }
    # The rider keeps its own size on a mount of any size.
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([double]$s.riderWorldScale.$axis - [double]$Row.rig.worldScale.$axis) -gt 0.002 -or [Math]::Abs([Math]::Abs([double]$s.riderWorldScale.$axis) - 1) -gt 0.002) { throw "$Step changed the rider's size: $($s.riderWorldScale.$axis)." } }
    # The declared seat point lies on the live coat, and the hips rest a thigh's thickness above it.
    if ([Math]::Abs([double]$s.declaredTopMinusSurface) -gt 0.06) { throw "$Step declared seat point is $($s.declaredTopMinusSurface) from the live coat." }
    if ([double]$s.hipsAboveSurface -lt -0.03 -or [double]$s.hipsAboveSurface -gt 0.25) { throw "$Step hips are $($s.hipsAboveSurface) above the coat." }
    # Both legs straddle: one foot on each side, outside the coat or in light contact, with a bent knee.
    if ([double]$s.leftFoot.x * [double]$s.rightFoot.x -ge 0 -or [double]$s.leftKnee.x * [double]$s.rightKnee.x -ge 0) { throw "$Step legs are on one side." }
    foreach ($part in 'leftKneeOutside','rightKneeOutside','leftFootOutside','rightFootOutside') { if ([double]$s.$part -lt -0.08) { throw "$Step $part is $($s.$part)." } }
    foreach ($part in 'leftKneeBendDegrees','rightKneeBendDegrees') { if ([double]$s.$part -lt 60 -or [double]$s.$part -gt 172) { throw "$Step $part is $($s.$part)." } }
    if ([Math]::Abs([double]$s.leftFoot.y - [double]$s.rightFoot.y) -gt 0.08) { throw "$Step feet hang unevenly." }
    # The rider's place for the rules stays within the mounted reach allowance of its mount's own place.
    if ([double]$Row.riderEntityDistance -gt 0.70) { throw "$Step rule position is $($Row.riderEntityDistance) m from the mount's." }
}
Case 'refused while the sizes are equal' {
    $row = Seat 'equal'; $size = Rule $row 'equal'
    if ($size.mount -gt $size.rider) { throw "The $Species is already larger than the dwarf ($($row.companion.size)): this fixture cannot show the refusal." }
    if ($row.rig.race -cnotlike '*Dwarf*' -or $row.mounted -ne $false) { throw 'The rider is not a dwarf on foot.' }
    Refusal $row 'equal'
    [void](Shots 'equal' 5)
}
Case 'the ordinary control mounts the larger companion' {
    $before = Seat 'equal'; $row = Seat 'larger'; $size = Rule $row 'larger'
    if ($size.mount -le $size.rider -or $row.mountControl.reason -clike '*size category*') { throw "The upgrade left the $Species $($row.companion.size)." }
    # The same pet, grown: not another unit.
    Assert-KmcPlanEqual $row.companion.id $before.companion.id 'the same companion'
    Assert-KmcPlanEqual $row.companion.pairProfile $Profile 'the pair profile'
    $pair = (Get-KmcPlanRow $Run 'mount').result.pair
    if ($pair.rider -cne $Run.units.rider.id -or $pair.mount -cne $row.companion.id) { throw 'The mount step attached another pair.' }
}
Case 'the seat at rest' {
    $row = Seat 'rest'; [void](Rule $row 'rest'); Seated $row 'rest'
    if (@($row.mountBones).Count -lt 20 -or @($row.mountSlicesZTopCentreWidth10Width30Count).Count -lt 10) { throw 'The rest observation holds no rig record.' }
    [void](Shots 'rest' 8)
}
Case 'the seat through a walk' {
    $row = Seat 'walked'; Seated $row 'walked'
    $w = (Get-KmcPlanRow $Run 'walked').result.sinceLast
    if ($null -eq $w -or $w.fault -or $w.frames -lt 10 -or $w.moving -lt 5) { throw "The walk was measured on $($w.frames) frames, $($w.moving) moving: $($w.fault)" }
    if ([double]$w.minimumHipsAboveSurface -lt -0.08 -or [double]$w.maximumHipsAboveSurface -gt 0.30) { throw "Through the walk the hips were $($w.minimumHipsAboveSurface) to $($w.maximumHipsAboveSurface) above the coat ($($w.worstHips))." }
    if ([double]$w.minimumKneeOutside -lt -0.12 -or [double]$w.minimumFootOutside -lt -0.12) { throw "Through the walk a knee was $($w.minimumKneeOutside) and a foot $($w.minimumFootOutside) ($($w.worstKnee), $($w.worstFoot))." }
    if ([double]$w.maximumDeclaredTopError -gt 0.08 -or [double]$w.maximumRiderEntityDistance -gt 0.70) { throw "Through the walk the seat point erred $($w.maximumDeclaredTopError) and the rule position reached $($w.maximumRiderEntityDistance) m." }
    $live = @(Shots 'walked' 8 | Where-Object { [string]$_.name -clike 'bareback-walk-live*' })
    if ($live.Count -lt 1) { throw 'No render of the pair in motion.' }
}
Case 'on foot when the size is lost' {
    $row = Seat 'lost'; $size = Rule $row 'lost'
    if ((Get-KmcPlanRow $Run 'shrink').result.unseated -ne $true) { throw 'The size loss did not end the mounted pair by itself.' }
    if ($size.mount -gt $size.rider -or $row.mounted -ne $false) { throw "After the upgrade left, the $Species is $($row.companion.size) and the rider is $(if ($row.mounted) { 'mounted' } else { 'on foot' })." }
    Refusal $row 'lost'
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([Math]::Abs([double]$row.rig.worldScale.$axis) - 1) -gt 0.002) { throw 'The rider on foot is not its own size.' } }
    # Size loss alone: no fall, no damage, no save, and no order of the rider or the companion.
    $steps = @('shrink','shrunk','lost')
    $bad = @($Run.events | Where-Object { $steps -ccontains [string]$_.step -and ([string]$_.k -cin @('prone','deal','save','maneuver','attack','life') -or ([string]$_.k -ceq 'command' -and [string]$_.phase -ceq 'act')) })
    if ($bad.Count) { throw "Losing the size raised $($bad.Count) rule event(s): $(@($bad | ForEach-Object { $_.k }) -join ',')." }
    if ($Run.finish.mounted -ne 0) { throw 'A pair was left mounted.' }
}
Case 'mounted again when the size returns' {
    $row = Seat 'reseat'; [void](Rule $row 'reseat'); Seated $row 'reseat'
    $first = Seat 'rest'
    # The same seat as the first mount: nothing is taken from the frame of mounting.
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([double]$row.seat.hips.$axis - [double]$first.seat.hips.$axis) -gt 0.04) { throw "The second seat differs from the first by $([double]$row.seat.hips.$axis - [double]$first.seat.hips.$axis) on $axis." } }
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true) { throw 'The ordinary dismount did not end the plan on foot.' }
    if ((Get-KmcPlanRow $Run 'release').result.released -cne $row.companion.id) { throw 'The disposable companion was not released at the end.' }
}
