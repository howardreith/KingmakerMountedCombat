param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# A Medium dwarf on the stock Bear or Boar (cavalier-plans/bearboar-bear.json, bearboar-boar.json).
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$own = Get-BarebackRider $Profile
Case 'a Horse rides in this build' {
    # The hire's own Horse, before the hire becomes a Fighter with the stock companion: the legacy pair mounts, rides and dismounts.
    $on = Get-KmcPlanRow $Run 'control-on'; $ride = Get-KmcPlanRow $Run 'control-ride'; $off = Get-KmcPlanRow $Run 'control-off'
    $horse = @((Get-KmcPlanRow $Run 'fighter').result.mount)[0]
    if ($null -eq $on.result.pair -or [string]$on.result.pair.rider -cne $Run.units.rider.id -or [string]::IsNullOrEmpty([string]$horse) -or [string]$on.result.pair.mount -cne [string]$horse) { throw 'The control ride was not the hire on its own Horse.' }
    if ([int]$ride.result.orders -lt 1 -or [double]$ride.result.gap -gt 0.6 -or $off.result.dismounted -ne $true) { throw "The Horse pair did not ride and dismount (orders $($ride.result.orders), gap $($ride.result.gap))." }
}
Case 'refused while the sizes are equal' {
    $row = Get-BarebackSeat $Run 'equal'; $size = Test-BarebackRule $row 'equal' $Species $PetUnit $own.size
    if ($size.mount -ne $size.rider) { throw "The $Species is $($row.companion.size) under a $($row.riderSize) rider: this fixture does not show equal sizes." }
    if ([string]$row.rig.race -cnotlike "*$($own.race)*" -or $row.mounted -ne $false) { throw "The rider is not the plan's $($own.race) on foot." }
    Assert-BarebackSizeRefusal $row 'equal' $Species $true
    [void](Get-BarebackShots $Run 'equal' 5)
}
Case 'the ordinary control mounts the larger companion' {
    $before = Get-BarebackSeat $Run 'equal'; $row = Get-BarebackSeat $Run 'larger'; $size = Test-BarebackRule $row 'larger' $Species $PetUnit $own.size
    if (-not $size.legal) { throw "The upgrade left the $Species $($row.companion.size)." }
    # The same pet, grown: not another unit, and nothing of the earlier refusal sticks.
    Assert-KmcPlanEqual $row.companion.id $before.companion.id 'the same companion'
    Assert-KmcPlanEqual $row.companion.pairProfile $Profile 'the pair profile'
    $pair = (Get-KmcPlanRow $Run 'mount').result.pair
    if ($pair.rider -cne $Run.units.rider.id -or $pair.mount -cne $row.companion.id) { throw 'The mount step attached another pair.' }
}
Case 'the seat at rest' {
    $row = Get-BarebackSeat $Run 'rest'; [void](Test-BarebackRule $row 'rest' $Species $PetUnit $own.size); Assert-BarebackSeated $row 'rest' $Profile
    if (@($row.mountBones).Count -lt 20 -or @($row.mountSlicesZTopCentreWidth10Width30Count).Count -lt 10) { throw 'The rest observation holds no rig record.' }
    [void](Get-BarebackShots $Run 'rest' 8)
}
Case 'the seat through a walk' {
    $row = Get-BarebackSeat $Run 'walked'; Assert-BarebackSeated $row 'walked' $Profile
    Assert-BarebackWatch $Run 'walked' 10 5
    if (@(Get-BarebackShots $Run 'walked' 8 | Where-Object { [string]$_.name -clike 'bareback-walk-live*' }).Count -lt 1) { throw 'No render of the pair in motion.' }
}
Case 'the seat through a long ride and a turn back' {
    $row = Get-BarebackSeat $Run 'ran'; Assert-BarebackSeated $row 'ran' $Profile
    Assert-BarebackWatch $Run 'ran' 12 8
    if (@(Get-BarebackShots $Run 'ran' 8 | Where-Object { [string]$_.name -clike 'bareback-run-live*' }).Count -lt 1) { throw 'No render of the pair on its long ride.' }
    $row = Get-BarebackSeat $Run 'turned'; Assert-BarebackSeated $row 'turned' $Profile
    Assert-BarebackWatch $Run 'turned' 6 4
    if (@(Get-BarebackShots $Run 'turned' 4 | Where-Object { [string]$_.name -clike 'bareback-turn-live*' }).Count -lt 1) { throw 'No render of the pair turning back.' }
}
Case 'on foot when a timed growth runs out' {
    $expire = Get-KmcPlanRow $Run 'expire'
    if ($expire.result.unseated -ne $true) { throw 'The size loss did not end the mounted pair by itself.' }
    # The pair stayed seated while the timed growth still held the size, and ended when it ran out: not when the upgrade left.
    if ([double]$expire.done.t - [double]$expire.t -lt 5) { throw "The pair was unseated $([double]$expire.done.t - [double]$expire.t) s after the upgrade left, before the timed growth ran out." }
    $timed = Get-KmcPlanRow $Run 'timed'
    if (@($timed.after | Where-Object { $_.unit -ceq 'riderMount' }).Count -ne 1) { throw 'The timed growth step did not observe the companion.' }
    $row = Get-BarebackSeat $Run 'lost'; $size = Test-BarebackRule $row 'lost' $Species $PetUnit $own.size
    if ($size.legal -or $row.mounted -ne $false) { throw "After the growth ran out, the $Species is $($row.companion.size) and the rider is $(if ($row.mounted) { 'mounted' } else { 'on foot' })." }
    Assert-BarebackSizeRefusal $row 'lost' $Species $true
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([Math]::Abs([double]$row.rig.worldScale.$axis) - 1) -gt 0.002) { throw 'The rider on foot is not its own size.' } }
    Assert-BarebackNoRuleEvents $Run @('timed','expire','lost') 'Losing the size'
    Assert-BarebackUnseatCost $Run 'expire'
    if (@($expire.after | Where-Object { $_.unit -ceq 'riderMount' })[0].size -cne [string]$row.companion.size) { throw 'The companion changed size again after the pair ended.' }
}
Case 'mounted again when the size returns' {
    $row = Get-BarebackSeat $Run 'reseat'; [void](Test-BarebackRule $row 'reseat' $Species $PetUnit $own.size); Assert-BarebackSeated $row 'reseat' $Profile
    $first = Get-BarebackSeat $Run 'rest'
    # The same seat as the first mount: nothing is taken from the frame of mounting.
    Assert-BarebackSameSeat $first $row
    if ($row.pair.id -ceq $first.pair.id -and $row.pair.generation -eq $first.pair.generation) { throw 'The second mount reused the ended pair.' }
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true) { throw 'The ordinary dismount did not end the plan on foot.' }
    if ((Get-KmcPlanRow $Run 'release').result.released -cne $row.companion.id -or $Run.finish.mounted -ne 0) { throw 'The disposable companion was not released at the end.' }
}
