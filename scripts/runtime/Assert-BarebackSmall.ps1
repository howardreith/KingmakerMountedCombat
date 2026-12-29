param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# Each small-rider plan checks growth of the companion and a rider growing to match it.
# The Bear and Boar plans also enlarge both units while riding and before mounting.
$growBoth = $Species -cin 'Bear','Boar'
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
Case 'a Small rider mounts the companion at its own size' {
    $row = Get-BarebackSeat $Run 'foot'; $size = Test-BarebackRule $row 'foot' $Species $PetUnit 'Small'
    if (-not $size.legal) { throw "The $Species at its own size ($($row.companion.size)) is not larger than a Small rider: this fixture cannot show the mount." }
    Assert-KmcPlanEqual $row.companion.pairProfile (Get-BarebackSmallProfile $row $Species) 'the Small rig profile'
    $pair = (Get-KmcPlanRow $Run 'mount').result.pair
    if ($pair.rider -cne $Run.units.rider.id -or $pair.mount -cne $row.companion.id) { throw 'The mount step attached another pair.' }
}
Case 'the seat at rest and through a walk' {
    $row = Get-BarebackSeat $Run 'rest'; [void](Test-BarebackRule $row 'rest' $Species $PetUnit 'Small'); Assert-BarebackSeated $row 'rest' (Get-BarebackSmallProfile $row $Species)
    [void](Get-BarebackShots $Run 'rest' 8)
    $walked = Get-BarebackSeat $Run 'walked'; Assert-BarebackSeated $walked 'walked' (Get-BarebackSmallProfile $walked $Species)
    Assert-BarebackWatch $Run 'walked' 10 5
}
Case 'the same seat while the companion grows and returns' {
    $first = Get-BarebackSeat $Run 'rest'
    foreach ($step in 'large','medium') {
        $row = Get-BarebackSeat $Run $step; $size = Test-BarebackRule $row $step $Species $PetUnit 'Small'
        # One pair and one profile through both changes; the rider never changes size with its mount.
        Assert-KmcPlanEqual $row.riderSize 'Small' "$step rider size"
        if ($row.pair.id -cne $first.pair.id -or $row.pair.generation -ne $first.pair.generation -or $row.companion.pairProfile -cne $first.companion.pairProfile) { throw "$step replaced the pair or its profile." }
        Assert-BarebackSeated $row $step (Get-BarebackSmallProfile $row $Species)
        Assert-BarebackWatch $Run $step 10 0
    }
    $large = Get-BarebackSeat $Run 'large'; $medium = Get-BarebackSeat $Run 'medium'
    if ($script:BarebackSizes[[string]$large.companion.size] -ne $script:BarebackSizes[[string]$first.companion.size] + 1 -or [string]$medium.companion.size -cne [string]$first.companion.size) { throw "The $Species went $($first.companion.size), $($large.companion.size), $($medium.companion.size)." }
    if ([double]$large.seat.mountWorldScale.y -le [double]$first.seat.mountWorldScale.y * 1.2 -or [Math]::Abs([double]$medium.seat.mountWorldScale.y - [double]$first.seat.mountWorldScale.y) -gt 0.01) { throw 'The companion did not grow and return on screen.' }
    Assert-BarebackNoRuleEvents $Run @('grow','grown','large','shrink','shrunk','medium') 'Growth while seated'
}
# The game's view scales up by 1/0.66 for one category of growth (docs/BEAR-BOAR-SEATS.json).
if ($growBoth) {
    # A saddle can fit the live model even if mounting or enlarging the rider shrank the animal.
    function Assert-BarebackCompanionScale($Row, [string]$Step, $Expected) {
        foreach ($axis in 'x','y','z') {
            foreach ($scale in $Row.companion.viewScale, $Row.seat.mountWorldScale) {
                if (-not ([Math]::Abs([double]$scale.$axis - [double]$Expected.$axis) -le 0.01)) { throw "$Step changed the companion scale on $axis." }
            }
        }
    }
    Case 'the same pair while the rider grows and returns on a Large companion' {
        $first = Get-BarebackSeat $Run 'large'
        foreach ($step in 'both-grown','rider-back') {
            $row = Get-BarebackSeat $Run $step; [void](Test-BarebackRule $row $step $Species $PetUnit 'Small')
            Assert-KmcPlanEqual $row.riderSize $(if ($step -ceq 'both-grown') { 'Medium' } else { 'Small' }) "$step rider size"
            Assert-KmcPlanEqual $row.companion.size 'Large' "$step companion size"
            if ($row.companion.id -cne $first.companion.id -or $row.pair.id -cne $first.pair.id -or $row.pair.generation -ne $first.pair.generation -or $row.companion.pairProfile -cne $first.companion.pairProfile) { throw "$step replaced the pair or its profile." }
            Assert-BarebackCompanionScale $row $step $first.seat.mountWorldScale
            Assert-BarebackSeated $row $step (Get-BarebackSmallProfile $row $Species) $(if ($step -ceq 'both-grown') { 1 / 0.66 } else { 1 })
            Assert-BarebackWatch $Run $step 10 0
            [void](Get-BarebackShots $Run $step 4)
        }
        Assert-BarebackSameSeat $first (Get-BarebackSeat $Run 'rider-back')
        Assert-BarebackNoRuleEvents $Run @('grow-rider','grown-rider','both-grown','expire-rider','settle-rider','rider-back') 'The rider growing and returning'
    }
}
Case 'on foot when the rider is enlarged' {
    if ((Get-KmcPlanRow $Run 'enlarge').result.unseated -ne $true) { throw 'The enlarged rider did not end the mounted pair by itself.' }
    $row = Get-BarebackSeat $Run 'enlarged'
    $size = Test-BarebackRule $row 'enlarged' $Species $PetUnit 'Small'
    if ($size.legal -or $row.mounted -ne $false -or $row.riderSize -cne 'Medium' -or $row.companion.size -cne 'Medium') { throw "Expected both units Medium and the rider on foot." }
    Assert-BarebackSizeRefusal $row 'enlarged' $Species $true
    if ($row.mountControl.reason -cnotlike '*Medium rider once it is Large or larger*') { throw "Wrong required size: $($row.mountControl.reason)" }
    Assert-BarebackNoRuleEvents $Run @('enlarge','enlarged') 'Enlarging the rider'
    Assert-BarebackUnseatCost $Run 'enlarge'
}
Case 'mounted again at its own size' {
    $row = Get-BarebackSeat $Run 'reseat'; [void](Test-BarebackRule $row 'reseat' $Species $PetUnit 'Small'); Assert-BarebackSeated $row 'reseat' (Get-BarebackSmallProfile $row $Species)
    $first = Get-BarebackSeat $Run 'rest'
    Assert-BarebackSameSeat $first $row
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true) { throw 'The ordinary dismount failed.' }
}
if ($growBoth) {
    Case 'an already enlarged rider mounts a Large companion' {
        $foot = Get-BarebackSeat $Run 'grown-foot'; [void](Test-BarebackRule $foot 'grown-foot' $Species $PetUnit 'Small')
        if ($foot.mounted -ne $false -or $foot.riderSize -cne 'Medium' -or $foot.companion.size -cne 'Large' -or $foot.mountControl.enabled -ne $true) { throw 'The enlarged rider cannot choose Mount on the larger companion.' }
        $pair = (Get-KmcPlanRow $Run 'grown-on').result.pair
        $row = Get-BarebackSeat $Run 'grown-seat'; [void](Test-BarebackRule $row 'grown-seat' $Species $PetUnit 'Small')
        if ($pair.rider -cne $Run.units.rider.id -or $pair.mount -cne $foot.companion.id -or $row.companion.id -cne $pair.mount -or $row.pair.id -cne $pair.id -or $row.pair.generation -ne $pair.generation) { throw 'Mount attached another pair.' }
        Assert-KmcPlanEqual $row.riderSize 'Medium' 'rider still enlarged after mounting'
        Assert-KmcPlanEqual $row.companion.size 'Large' 'companion still larger after mounting'
        Assert-BarebackCompanionScale $row 'grown-seat' $foot.companion.viewScale
        Assert-BarebackSeated $row 'grown-seat' (Get-BarebackSmallProfile $foot $Species) (1 / 0.66)
        if ($null -eq (Get-KmcPlanField (Get-KmcPlanRow $Run 'grown-seat').result 'sinceLast')) { throw 'No frames were measured while the enlarged pair settled.' }
        Assert-BarebackWatch $Run 'grown-seat' 10 0
        [void](Get-BarebackShots $Run 'grown-seat' 4)
        if ((Get-KmcPlanRow $Run 'grown-off').result.dismounted -ne $true) { throw 'Dismount while enlarged failed.' }
        # Compare each model to its own on-foot size before either spell. The companion can have a non-unit base scale.
        $first = Get-BarebackSeat $Run 'foot'
        foreach ($step in 'grown-foot','grown-landed','both-normal') {
            $seen = Get-BarebackSeat $Run $step
            # Dismount may finish before the next sample. Check any recorded frames or fault before the watch resets.
            $watch = Get-KmcPlanField (Get-KmcPlanRow $Run $step).result 'sinceLast'
            if ($null -ne $watch -and ($watch.frames -gt 0 -or $watch.fault -or $watch.meshFault)) { Assert-BarebackWatch $Run $step 1 0 }
            $normal = $step -ceq 'both-normal'; $factor = if ($normal) { 1 } else { 1 / 0.66 }
            if ($normal) { [void](Test-BarebackRule $seen $step $Species $PetUnit 'Small') }
            if ($seen.mounted -ne $false -or $seen.companion.id -cne $first.companion.id -or $seen.companion.pairProfile -cne $first.companion.pairProfile -or $seen.rig.skeleton -cne $first.rig.skeleton) { throw "$step lost the original rider or companion on foot." }
            Assert-KmcPlanEqual $seen.riderSize $(if ($normal) { 'Small' } else { 'Medium' }) "$step rider size"
            Assert-KmcPlanEqual $seen.companion.size $(if ($normal) { 'Medium' } else { 'Large' }) "$step companion size"
            foreach ($axis in 'x','y','z') {
                if (-not ([Math]::Abs([double]$seen.rig.worldScale.$axis - $factor * [double]$first.rig.worldScale.$axis) -le 0.01)) { throw "$step changed the rider scale on $axis." }
                if (-not ([Math]::Abs([double]$seen.companion.viewScale.$axis - $factor * [double]$first.companion.viewScale.$axis) -le 0.01)) { throw "$step changed the companion scale on $axis." }
            }
        }
    }
}
Case 'two more Small rigs on the same companion' {
    $seen = @((Get-BarebackSeat $Run 'rest').companion.pairProfile)
    foreach ($step in 'gnome-seat','left-seat') {
        $row = Get-BarebackSeat $Run $step; [void](Test-BarebackRule $row $step $Species $PetUnit 'Small')
        $own = Get-BarebackSmallProfile $row $Species
        Assert-BarebackSeated $row $step $own
        if ($seen -ccontains $own) { throw "$step repeats the profile $own." }; $seen += $own
        [void](Get-BarebackShots $Run $step 4)
    }
    if ((Get-BarebackSeat $Run 'left-seat').rig.mirror -ne $true) { throw 'The left-handed rig is not mirrored.' }
    if ((Get-KmcPlanRow $Run 'release').result.released -cne (Get-BarebackSeat $Run 'rest').companion.id -or $Run.finish.mounted -ne 0) { throw 'The disposable companion was not released at the end.' }
}
