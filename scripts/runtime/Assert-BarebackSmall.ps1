param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# A Small rider on the stock Bear or Boar through the companion's growth (cavalier-plans/bearboar-*-small.json).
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
        if ($row.pair.id -cne $first.pair.id -or $row.pair.generation -ne $first.pair.generation -or $row.companion.pairProfile -cne $first.companion.pairProfile) { throw "$step replaced the pair or its profile." }
        Assert-BarebackSeated $row $step (Get-BarebackSmallProfile $row $Species)
        Assert-BarebackWatch $Run $step 10 0
    }
    $large = Get-BarebackSeat $Run 'large'; $medium = Get-BarebackSeat $Run 'medium'
    if ($script:BarebackSizes[[string]$large.companion.size] -ne $script:BarebackSizes[[string]$first.companion.size] + 1 -or [string]$medium.companion.size -cne [string]$first.companion.size) { throw "The $Species went $($first.companion.size), $($large.companion.size), $($medium.companion.size)." }
    if ([double]$large.seat.mountWorldScale.y -le [double]$first.seat.mountWorldScale.y * 1.2 -or [Math]::Abs([double]$medium.seat.mountWorldScale.y - [double]$first.seat.mountWorldScale.y) -gt 0.01) { throw 'The companion did not grow and return on screen.' }
    Assert-BarebackNoRuleEvents $Run @('grow','grown','large','shrink','shrunk','medium') 'Growth while seated'
}
Case 'on foot when the rider is enlarged' {
    if ((Get-KmcPlanRow $Run 'enlarge').result.unseated -ne $true) { throw 'The enlarged rider did not end the mounted pair by itself.' }
    $row = Get-BarebackSeat $Run 'enlarged'
    $size = Test-BarebackRule $row 'enlarged' $Species $PetUnit 'Small'
    if ($size.legal -or $row.mounted -ne $false -or [string]$row.riderSize -ceq 'Small') { throw "The enlarged rider is $($row.riderSize) and $(if ($row.mounted) { 'mounted' } else { 'on foot' })." }
    # A rider away from its own size is told the rule, never a growth that would still be refused.
    $reason = [string]$row.mountControl.reason
    if ($reason -clike '*once it is*' -or $reason -clike '*own an exact*' -or ($reason -cnotlike '*size category*' -and $reason -cnotlike '*own native Small or Medium size*')) { throw "The enlarged rider is refused with: $reason" }
    Assert-BarebackNoRuleEvents $Run @('enlarge','enlarged') 'Enlarging the rider'
    Assert-BarebackUnseatCost $Run 'enlarge'
}
Case 'mounted again at its own size' {
    $row = Get-BarebackSeat $Run 'reseat'; [void](Test-BarebackRule $row 'reseat' $Species $PetUnit 'Small'); Assert-BarebackSeated $row 'reseat' (Get-BarebackSmallProfile $row $Species)
    $first = Get-BarebackSeat $Run 'rest'
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([double]$row.seat.hips.$axis - [double]$first.seat.hips.$axis) -gt 0.04) { throw "The second seat differs from the first by $([double]$row.seat.hips.$axis - [double]$first.seat.hips.$axis) on $axis." } }
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true) { throw 'The ordinary dismount failed.' }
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
