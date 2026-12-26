param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# Left-handed riders on the Horse and the Mammoth (cavalier-plans/left-horse.json and left-mammoth.json): each left-handed human and elf is
# the mirror image of the same body right-handed, which keeps the released seat. A dwarf and a Halfling keep their own seats.
. (Join-Path $PSScriptRoot 'ShortLegSeatChecks.ps1')
. (Join-Path $PSScriptRoot 'MirroredSeatChecks.ps1')
# Both hands are watched long: sixteen seconds standing, and six more after each strike. The animal's idle has rare deep moments and one strike
# is not the next, so two watches never see the same: over eight seconds the same right-handed human's boot read 0.130 m in one run and 0.106 in
# the next (51810963076, 51822069482). The legs of both hands are therefore judged on the same frames, those of both riders' watches together
# (Get-HandFrames, Assert-HandsAlike): 1 cm at rest, 2 cm in a ride and an attack, as before.
# Each observation measures one frame of its own beside the watch before it, and both count.
$script:handFrames = @{}; $script:handSeen = @{}
# The steps a watch may hold: from the observation that began it to the one that reports it, each with its first and last frame.
function Get-Spans([string]$From, [string]$To) {
    $spans = @{}; $within = $false
    foreach ($step in $Run.plan.steps) {
        if ([string]$step.id -ceq $From) { $within = $true }
        if ($within) { $row = Get-KmcPlanRow $Run $step.id; $spans[[string]$step.id] = @([long]$row.f, [long]$row.done.f) }
        if ([string]$step.id -ceq $To) { if (-not $within) { break }; return $spans }
    }
    throw "$To does not follow $From."
}
function Get-Watched([string]$Key, [string]$From, [string]$To, [int]$Least) {
    $id = "$To-$Key"
    if (-not $script:handFrames.ContainsKey($id)) {
        $watch = (Get-KmcPlanRow $Run $id).result.sinceLast
        $script:handFrames[$id] = @(Get-HandFrames $watch ($Key -clike '*-left*') $Least $id (Get-Spans "$From-$Key" $id) $script:handSeen) + @(Get-HandLook (Get-BarebackSeat $Run $id) $id)
    }
    return $script:handFrames[$id]
}
function Get-Frames([string]$Key, [string]$Phase) {
    if ($Phase -ceq 'rest') { return @(Get-HandLook (Get-BarebackSeat $Run "seat-$Key") "seat-$Key") + @(Get-Watched $Key 'seat' 'still' 80) }
    return @(Get-Watched $Key 'still' 'rode' 8) + @(Get-Watched $Key 'rode' 'fought' 40)
}
function Assert-PairLegs($Pair, [string[]]$Steps) { foreach ($step in $Steps) { Assert-LegsAlike (Get-KmcPlanRow $Run "$step-$($Pair.right)").result.sinceLast (Get-KmcPlanRow $Run "$step-$($Pair.left)").result.sinceLast "$($Pair.name) $step" } }
$seats = @($Run.plan.steps | Where-Object { $_.do -ceq 'observe' -and [string]$_.id -clike 'seat-*' } | ForEach-Object { ([string]$_.id).Substring(5) })
# Which hand comes first does not matter: a body is compared with its twin in the case of whichever of the two comes second.
$twinOf = @{}; foreach ($pair in @(Get-HandPairs $seats)) { $twinOf[$(if ([Array]::IndexOf($seats, $pair.left) -gt [Array]::IndexOf($seats, $pair.right)) { $pair.left } else { $pair.right })] = $pair }
if ($twinOf.Count -lt 1) { throw 'No body is there with both hands.' }
foreach ($step in @($Run.plan.steps | Where-Object { $_.do -ceq 'observe' -and [string]$_.id -clike 'seat-*' })) {
    $key = ([string]$step.id).Substring(5); $race, $hand, $turn = $key.Split('-'); $left = $hand -ceq 'left'; $rides = $race -cin 'human','elf'
    $again = $(if ($turn) { ", turn $turn" } else { '' }); $pair = $twinOf[$key]
    $row = $null
    Case "$race $hand-handed at rest$again" {
        $row = Get-BarebackSeat $Run $step.id
        if ([string]$row.rig.race -notlike "*$race*" -or (Get-MirrorHand $row $step.id) -ne $left) { throw "$($step.id) seats $($row.rig.race), mirror $($row.rig.mirror)." }
        if ($race -ceq 'dwarf') { Assert-DwarfSeated $row $step.id }
        elseif ($race -ceq 'halfling') {
            if ($row.mounted -ne $true -or $row.poseHealthy -ne $true -or $row.poseFailure -or [string]$row.poseProfile -cnotmatch '^small-(default-halfling|halfling-male(-fat|-thin)?)-horse-v1$' -or $row.footClamps -ne 0) { throw "$($step.id) is not a healthy Small seat: $($row.poseProfile), '$($row.poseFailure)'." }
            Assert-BarebackMesh $row $step.id; Assert-Astride $row $Species $step.id
        }
        else {
            Assert-ShortLegPair $row $step.id
            if ($null -ne (Get-KmcPlanField $row.seat 'declaredSeatTop')) { throw "$($step.id) left the older seat." }
            Assert-Astride $row $Species $step.id
            if ($race -ceq 'human' -and -not $left) { Assert-ReleasedHuman $row $Species $step.id }
        }
        if ($null -ne $pair) { Assert-MirrorOf (Get-BarebackSeat $Run "seat-$($pair.right)") (Get-BarebackSeat $Run "seat-$($pair.left)") $Species $step.id }
        if ($rides) {
            $still = Get-BarebackSeat $Run "still-$key"; Assert-ShortLegPair $still "still-$key"; Assert-SameRider $row $still "still-$key"; Assert-Astride $still $Species "still-$key"
            $w = (Get-KmcPlanRow $Run "still-$key").result.sinceLast
            if ($null -eq $w -or $w.fault -or $w.meshFault -or $w.frames -lt 80 -or $w.meshFrames -lt 80 -or $w.moving -ne 0) { throw "still-$key was measured on $($w.frames) frames, $($w.moving) moving: $($w.fault) $($w.meshFault)" }
            if ($null -ne $pair) { Assert-PairLegs $pair 'still'; Assert-HandsAlike (Get-Frames $pair.right 'rest') (Get-Frames $pair.left 'rest') $Species 'rest' "$($pair.name) at rest" }
        }
        [void](Get-BarebackShots $Run $step.id 4)
        if ((Get-KmcPlanRow $Run ('off-' + $key)).result.dismounted -ne $true) { throw "$($step.id) did not dismount by the ordinary control." }
    }
    if (-not $rides) { continue }
    Case "$race $hand-handed through a ride and an attack$again" {
        foreach ($part in @('rode', 8, 5), @('fought', 40, 0)) {
            $id = "$($part[0])-$key"; $row = Get-BarebackSeat $Run $id; Assert-ShortLegPair $row $id; Assert-SameRider (Get-BarebackSeat $Run "seat-$key") $row $id; Assert-Astride $row $Species $id
            $w = (Get-KmcPlanRow $Run $id).result.sinceLast
            if ($null -eq $w -or $w.fault -or $w.meshFault -or $w.frames -lt $part[1] -or $w.moving -lt $part[2] -or $w.meshFrames -lt 1) { throw "$id was measured on $($w.frames) frames, $($w.moving) moving: $($w.fault) $($w.meshFault)" }
            if ($null -eq (Get-KmcPlanField $w 'framesLegsOnOneSide') -or $w.framesLegsOnOneSide -ne 0) { throw "Before $id both legs were on one side in $($w.framesLegsOnOneSide) frames." }
            if ([double]$w.maximumHipsBesideCentre -gt 0.10) { throw "Before $id the hips were $($w.maximumHipsBesideCentre) beside the seat's own middle." }
        }
        foreach ($more in @($Run.plan.steps | Where-Object { [string]$_.id -cmatch "^hit[2-9]-$key$" })) { if ((Get-KmcPlanRow $Run $more.id).result.acted -ne $true) { throw "$($more.id) made no attack." } }
        $swings = @($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and [string]$_.step -ceq "hit-$key" -and [string]$_.by -ceq 'rider' -and [string]$_.to -ceq "t-$key" })
        if ((Get-KmcPlanRow $Run "hit-$key").result.acted -ne $true -or $swings.Count -lt 1) { throw "Mounted, $key made $($swings.Count) attack(s)." }
        if ($null -ne $pair) { Assert-PairLegs $pair 'rode','fought'; Assert-HandsAlike (Get-Frames $pair.right 'motion') (Get-Frames $pair.left 'motion') $Species 'motion' "$($pair.name) in the ride and the attack" }
    }
}
if ($Run.finish.mounted -ne 0) { throw 'The rider was still mounted at the end.' }
if ($Species -ceq 'Mammoth' -and (Get-KmcPlanRow $Run 'release').result.released -cnotmatch '^[0-9a-f-]{36}$') { throw 'The disposable companion was not released at the end.' }
