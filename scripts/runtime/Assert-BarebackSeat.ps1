param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# A Medium dwarf on the stock Bear or Boar (cavalier-plans/bearboar-bear.json, bearboar-boar.json).
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
Case 'refused while the sizes are equal' {
    $row = Get-BarebackSeat $Run 'equal'; $size = Test-BarebackRule $row 'equal' $Species $PetUnit 'Medium'
    if ($size.legal) { throw "The $Species is already larger than the dwarf ($($row.companion.size)): this fixture cannot show the refusal." }
    if ([string]$row.rig.race -cnotlike '*Dwarf*' -or $row.mounted -ne $false) { throw 'The rider is not a dwarf on foot.' }
    Assert-BarebackSizeRefusal $row 'equal' $Species $true
    [void](Get-BarebackShots $Run 'equal' 5)
}
Case 'the ordinary control mounts the larger companion' {
    $before = Get-BarebackSeat $Run 'equal'; $row = Get-BarebackSeat $Run 'larger'; $size = Test-BarebackRule $row 'larger' $Species $PetUnit 'Medium'
    if (-not $size.legal) { throw "The upgrade left the $Species $($row.companion.size)." }
    # The same pet, grown: not another unit, and nothing of the earlier refusal sticks.
    Assert-KmcPlanEqual $row.companion.id $before.companion.id 'the same companion'
    Assert-KmcPlanEqual $row.companion.pairProfile $Profile 'the pair profile'
    $pair = (Get-KmcPlanRow $Run 'mount').result.pair
    if ($pair.rider -cne $Run.units.rider.id -or $pair.mount -cne $row.companion.id) { throw 'The mount step attached another pair.' }
}
Case 'the seat at rest' {
    $row = Get-BarebackSeat $Run 'rest'; [void](Test-BarebackRule $row 'rest' $Species $PetUnit 'Medium'); Assert-BarebackSeated $row 'rest' $Profile
    if (@($row.mountBones).Count -lt 20 -or @($row.mountSlicesZTopCentreWidth10Width30Count).Count -lt 10) { throw 'The rest observation holds no rig record.' }
    [void](Get-BarebackShots $Run 'rest' 8)
}
Case 'the seat through a walk' {
    $row = Get-BarebackSeat $Run 'walked'; Assert-BarebackSeated $row 'walked' $Profile
    Assert-BarebackWatch $Run 'walked' 10 5
    if (@(Get-BarebackShots $Run 'walked' 8 | Where-Object { [string]$_.name -clike 'bareback-walk-live*' }).Count -lt 1) { throw 'No render of the pair in motion.' }
}
Case 'the seat while the companion grows larger still' {
    $first = Get-BarebackSeat $Run 'rest'; $row = Get-BarebackSeat $Run 'huge'; $size = Test-BarebackRule $row 'huge' $Species $PetUnit 'Medium'
    if ($size.mount -le $script:BarebackSizes[[string]$first.companion.size]) { throw "The timed growth left the $Species $($row.companion.size)." }
    # The same pair through the growth, refitted at the rider's own size on the wider back.
    if ($row.pair.id -cne $first.pair.id -or $row.pair.generation -ne $first.pair.generation -or $row.companion.id -cne $first.companion.id) { throw 'The growth replaced the pair.' }
    Assert-BarebackSeated $row 'huge' $Profile
    Assert-BarebackWatch $Run 'huge' 10 0
    if ([double]$row.seat.mountWorldScale.y -le [double]$first.seat.mountWorldScale.y * 1.2) { throw 'The companion did not grow on screen.' }
    [void](Get-BarebackShots $Run 'huge' 8)
}
Case 'on foot when a timed growth runs out' {
    if ((Get-KmcPlanRow $Run 'expire').result.unseated -ne $true) { throw 'The size loss did not end the mounted pair by itself.' }
    $row = Get-BarebackSeat $Run 'lost'; $size = Test-BarebackRule $row 'lost' $Species $PetUnit 'Medium'
    if ($size.legal -or $row.mounted -ne $false) { throw "After the growth ran out, the $Species is $($row.companion.size) and the rider is $(if ($row.mounted) { 'mounted' } else { 'on foot' })." }
    Assert-BarebackSizeRefusal $row 'lost' $Species $true
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([Math]::Abs([double]$row.rig.worldScale.$axis) - 1) -gt 0.002) { throw 'The rider on foot is not its own size.' } }
    Assert-BarebackNoRuleEvents $Run @('expire','lost') 'Losing the size'
}
Case 'mounted again when the size returns' {
    $row = Get-BarebackSeat $Run 'reseat'; [void](Test-BarebackRule $row 'reseat' $Species $PetUnit 'Medium'); Assert-BarebackSeated $row 'reseat' $Profile
    $first = Get-BarebackSeat $Run 'rest'
    # The same seat as the first mount: nothing is taken from the frame of mounting.
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([double]$row.seat.hips.$axis - [double]$first.seat.hips.$axis) -gt 0.04) { throw "The second seat differs from the first by $([double]$row.seat.hips.$axis - [double]$first.seat.hips.$axis) on $axis." } }
    if ($row.pair.id -ceq $first.pair.id -and $row.pair.generation -eq $first.pair.generation) { throw 'The second mount reused the ended pair.' }
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true) { throw 'The ordinary dismount did not end the plan on foot.' }
    if ((Get-KmcPlanRow $Run 'release').result.released -cne $row.companion.id -or $Run.finish.mounted -ne 0) { throw 'The disposable companion was not released at the end.' }
}
