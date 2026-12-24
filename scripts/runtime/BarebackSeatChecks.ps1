# Bear and Boar seats: what every plan of the family reads from an "observe seat" row (RuntimeAutomationHost.BarebackPlan.cs).
# Dot-sourced by Assert-BarebackSeat.ps1, Assert-BarebackSmall.ps1 and Assert-BarebackSweep.ps1 inside the plan reader.
# Lengths are in the mount's own frame (metres at the model's scale) unless a name says world.
$script:BarebackSizes = @{ Fine = 0; Diminutive = 1; Tiny = 2; Small = 3; Medium = 4; Large = 5; Huge = 6; Gargantuan = 7; Colossal = 8 }
function Get-BarebackSeat($Run, [string]$Step) {
    $rows = @((Get-KmcPlanRow $Run $Step).result.seat)
    if ($rows.Count -ne 1 -or $rows[0].unit -cne 'rider') { throw "$Step holds no single seat row of the rider." }
    return $rows[0]
}
function Get-BarebackShots($Run, [string]$Step, [int]$Least) {
    $shots = @((Get-KmcPlanRow $Run $Step).result.shots)
    if ($shots.Count -lt $Least -or @($shots | Where-Object { $_.error -or [string]$_.file -cnotmatch '^movement-visuals/sprint5-bareback-[A-Za-z0-9-]+\.png$' -or [string]$_.sha256 -cnotmatch '^[0-9a-f]{64}$' }).Count) { throw "$Step holds $($shots.Count) usable renders, not $Least." }
    return $shots
}
# The rule itself, read from the two live units. On foot the control is enabled exactly when the companion is larger than the
# rider and the rider is its own native size; seated, the pair has its profile.
function Test-BarebackRule($Row, [string]$Step, [string]$Species, [string]$PetUnit, [string]$RiderOwnSize) {
    $rider = $script:BarebackSizes[[string]$Row.riderSize]; $mount = $script:BarebackSizes[[string]$Row.companion.size]
    if ($null -eq $rider -or $null -eq $mount) { throw "$Step shows an unknown size." }
    Assert-KmcPlanEqual $Row.companion.blueprint $PetUnit "$Step companion unit"
    Assert-KmcPlanEqual $Row.companion.species $Species "$Step species"
    Assert-KmcPlanEqual $Row.riderOriginalSize $RiderOwnSize "$Step rider's own size"
    $legal = $mount -gt $rider -and [string]$Row.riderSize -ceq $RiderOwnSize
    if ($Row.mounted) { if (-not $legal -or [string]::IsNullOrEmpty([string]$Row.companion.pairProfile)) { throw "$Step is seated against the rule: $($Row.riderSize) on $($Row.companion.size)." } }
    else {
        Assert-KmcPlanEqual ([bool]$Row.mountControl.enabled) $legal "$Step control against the sizes $($Row.riderSize) and $($Row.companion.size)"
        if ($Row.mountControl.visible -ne $true) { throw "$Step lost the control." }
        if ($legal -ne ($null -ne $Row.companion.pairProfile)) { throw "$Step profile and rule disagree." }
    }
    return [pscustomobject]@{ rider = $rider; mount = $mount; legal = $legal }
}
# A refusal by size alone: the sizes and the rule, never ownership, the body or a polymorph.
function Assert-BarebackSizeRefusal($Row, [string]$Step, [string]$Species, [bool]$Promise) {
    $reason = [string]$Row.mountControl.reason
    if ($reason -cnotlike "*This $Species is $($Row.companion.size) now.*" -or $reason -cnotlike '*at least one size category larger*' -or
        $reason -clike '*own an exact*' -or $reason -clike '*body rig*' -or $reason -clike '*Polymorphed*') { throw "$Step refuses with: $reason" }
    if (($reason -clike '*once it is*') -ne $Promise) { throw "$Step promise of growth is wrong: $reason" }
    if ([string]$Row.companion.pairRefusal -cne $reason -or $null -ne $Row.companion.pairProfile) { throw "$Step names a profile or another refusal." }
}
function Assert-BarebackSeated($Row, [string]$Step, [string]$Profile) {
    if ($Row.mounted -ne $true -or $Row.poseHealthy -ne $true -or $Row.poseFailure -or $Row.poseProfile -cne $Profile -or $Row.companion.pairProfile -cne $Profile -or
        [string]$Row.presentation -cnotlike '*seatCalibration=bareback;*' -or $Row.footClamps -ne 0) { throw "$Step is not a healthy bareback seat on $Profile (pose $($Row.poseProfile), failure '$($Row.poseFailure)')." }
    $s = $Row.seat
    if ($s.surfacePoints -lt 500 -or $null -eq $s.hipsAboveSurface) { throw "$Step measured no live surface." }
    # The rider keeps its own size on a mount of any size.
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([Math]::Abs([double]$s.riderWorldScale.$axis) - [Math]::Abs([double]$Row.rig.worldScale.$axis)) -gt 0.002 -or [Math]::Abs([Math]::Abs([double]$s.riderWorldScale.$axis) - 1) -gt 0.002) { throw "$Step changed the rider's size: $($s.riderWorldScale.$axis)." } }
    # The declared seat point lies on the live coat, and the hips rest a thigh's thickness above it.
    if ([Math]::Abs([double]$s.declaredTopMinusSurface) -gt 0.06) { throw "$Step declared seat point is $($s.declaredTopMinusSurface) from the live coat." }
    if ([double]$s.hipsAboveSurface -lt -0.03 -or [double]$s.hipsAboveSurface -gt 0.25) { throw "$Step hips are $($s.hipsAboveSurface) above the coat." }
    # Both legs straddle: one foot on each side, outside the coat or in light contact, with a bent knee.
    if ([double]$s.leftFoot.x * [double]$s.rightFoot.x -ge 0 -or [double]$s.leftKnee.x * [double]$s.rightKnee.x -ge 0) { throw "$Step legs are on one side." }
    foreach ($part in 'leftKneeOutside','rightKneeOutside','leftFootOutside','rightFootOutside') { if ($null -eq $s.$part -or [double]$s.$part -lt -0.08) { throw "$Step $part is $($s.$part)." } }
    foreach ($part in 'leftKneeBendDegrees','rightKneeBendDegrees') { if ([double]$s.$part -lt 60 -or [double]$s.$part -gt 172) { throw "$Step $part is $($s.$part)." } }
    if ([Math]::Abs([double]$s.leftFoot.y - [double]$s.rightFoot.y) -gt 0.08) { throw "$Step feet hang unevenly." }
    # The rider's place for the rules stays within the mounted reach allowance of its mount's own place.
    if ([double]$Row.riderEntityDistance -gt 0.70) { throw "$Step rule position is $($Row.riderEntityDistance) m from the mount's." }
}
# Everything measured between two observations (every sixth frame of the mounted pair against the live coat).
function Assert-BarebackWatch($Run, [string]$Step, [int]$Frames, [int]$Moving) {
    $w = (Get-KmcPlanRow $Run $Step).result.sinceLast
    if ($null -eq $w -or $w.fault -or $w.frames -lt $Frames -or $w.moving -lt $Moving) { throw "$Step was measured on $($w.frames) frames, $($w.moving) moving: $($w.fault)" }
    if ([double]$w.minimumHipsAboveSurface -lt -0.08 -or [double]$w.maximumHipsAboveSurface -gt 0.30) { throw "Before $Step the hips were $($w.minimumHipsAboveSurface) to $($w.maximumHipsAboveSurface) above the coat ($($w.worstHips))." }
    if ([double]$w.minimumKneeOutside -lt -0.12 -or [double]$w.minimumFootOutside -lt -0.12) { throw "Before $Step a knee was $($w.minimumKneeOutside) and a foot $($w.minimumFootOutside) ($($w.worstKnee), $($w.worstFoot))." }
    if ([double]$w.maximumDeclaredTopError -gt 0.08 -or [double]$w.maximumRiderEntityDistance -gt 0.70) { throw "Before $Step the seat point erred $($w.maximumDeclaredTopError) and the rule position reached $($w.maximumRiderEntityDistance) m." }
}
# Size loss alone: no fall, no damage, no save, no attack, and no order of any party unit in these steps.
function Assert-BarebackNoRuleEvents($Run, [string[]]$Steps, [string]$What) {
    $bad = @($Run.events | Where-Object { $Steps -ccontains [string]$_.step -and ([string]$_.k -cin @('prone','deal','save','maneuver','attack','life') -or ([string]$_.k -ceq 'command' -and [string]$_.phase -ceq 'act')) })
    if ($bad.Count) { throw "$What raised $($bad.Count) rule event(s): $(@($bad | ForEach-Object { $_.k }) -join ',')." }
}
# The Small rig's own profile on this species, from its native skeleton name.
function Get-BarebackSmallProfile($Row, [string]$Species) {
    if ([string]$Row.rig.skeleton -cnotmatch '^(Male|Female)(Halfling|Gnome)(?:_(fat|thin))?$') { throw "Unknown Small skeleton $($Row.rig.skeleton)." }
    return 'small-' + $Matches[2].ToLowerInvariant() + '-' + $Matches[1].ToLowerInvariant() + $(if ($Matches[3]) { '-' + $Matches[3] }) + '-' + $Species.ToLowerInvariant() + '-v1'
}
