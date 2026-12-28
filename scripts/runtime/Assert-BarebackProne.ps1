param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# The ridden animal tripped by a stock Wolf's bite (cavalier-plans/bearboar-*-prone.json): one native trip, one fall of the rider with one landing check,
# nothing else lost, the game's own recovery, and the same pair riding again as a new mounting.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$own = Get-BarebackRider $Profile
$first = Get-BarebackSeat $Run 'seated'
Case 'the bite throws the ridden companion down' {
    [void](Test-BarebackRule $first 'seated' $Species $PetUnit $own.size); Assert-BarebackSeated $first 'seated' $Profile
    $trip = @($Run.events | Where-Object { [string]$_.k -ceq 'maneuver' })
    if ($trip.Count -ne 1 -or $trip[0].step -cne 'trip' -or $trip[0].by -cne 't-wolf' -or $trip[0].to -cne 'riderMount' -or $trip[0].type -cne 'Trip' -or $trip[0].success -ne $true) { throw "Not one successful trip of the $Species by the Wolf: $(@($trip | ForEach-Object { "$($_.step) $($_.by)>$($_.to) $($_.type) $($_.success)" }) -join ', ')." }
    $mount = Get-KmcPlanState $Run 'trip' 'riderMount'; $before = Get-KmcPlanState $Run 'trip' 'riderMount' -Before
    if ($before.prone -ne $false -or $mount.prone -ne $true -or [string]$mount.life -cne 'Conscious') { throw "After the trip the $Species is prone $($mount.prone) and $($mount.life)." }
    if (@($Run.events | Where-Object { [string]$_.k -ceq 'life' }).Count) { throw 'Somebody lost consciousness: this was not a fall by prone alone.' }
}
Case 'its rider falls once and lands' {
    # From the trip to the end of the plan: the later callbacks of the same fall, the recovery and the second mounting replay nothing.
    $checks = @($Run.events | Where-Object { [string]$_.k -ceq 'skill' -and [string]$_.by -ceq 'rider' })
    if ($checks.Count -ne 1 -or $checks[0].step -cne 'trip') { throw "The rider made $($checks.Count) landing checks, in $(@($checks | ForEach-Object { $_.step }) -join ', ')." }
    Assert-BarebackLanding $Run @('trip') $true
    if (@($Run.events | Where-Object { [string]$_.k -ceq 'deal' -and [string]$_.to -ceq 'rider' }).Count) { throw 'The rider was hurt.' }
    $row = Get-BarebackSeat $Run 'fallen'; if ($row.mounted -ne $false -or $row.companion.id -cne $first.companion.id) { throw 'The rider is still shown mounted.' }
    # The Wolf struck the animal; what the fall did to the rider shows in the first look after it.
    $rider = Get-KmcPlanState $Run 'fallen' 'rider'; $was = Get-KmcPlanState $Run 'spawn-wolf' 'rider'
    if ($rider.hp -ne $was.hp -or $rider.prone -ne $false -or [string]$rider.life -cne 'Conscious') { throw "The rider has $($rider.hp) of $($was.hp) hit points, prone $($rider.prone)." }
}
Case 'both recover and ride again' {
    $row = Get-BarebackSeat $Run 'reseat'; [void](Test-BarebackRule $row 'reseat' $Species $PetUnit $own.size); Assert-BarebackSeated $row 'reseat' $Profile; Assert-BarebackSameSeat $first $row
    if ($row.companion.id -cne $first.companion.id -or [int]$row.pair.generation -le [int]$first.pair.generation) { throw 'Not a new mounting of the same pair.' }
    foreach ($unit in 'rider','riderMount') { $state = Get-KmcPlanState $Run 'off' $unit -Before; if ($state.prone -ne $false -or [string]$state.life -cne 'Conscious') { throw "$unit did not recover." } }
}
Case 'on foot and released' {
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0 -or (Get-KmcPlanRow $Run 'release').result.released -cne $first.companion.id) { throw 'The plan did not end on foot with its companion released.' }
}
