param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# A Small rider on the stock Bear or Boar (cavalier-plans/bearboar-*-grown.json): growing under the rider and mounting the
# already grown animal give the same held seat. The second once ended by itself within a second.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
function Assert-BarebackLargeSeat($Run, [string]$Step) {
    $row = Get-BarebackSeat $Run $Step; [void](Test-BarebackRule $row $Step $Species $PetUnit 'Small'); Assert-BarebackSeated $row $Step $Profile
    if ([string]$row.companion.size -cne 'Large') { throw "$Step shows a $($row.companion.size) $Species." }
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([Math]::Abs([double]$row.rig.avatarLocalScale.$axis) - 1) -gt 0.0001) { throw "$Step left the rider's own scale at $($row.rig.avatarLocalScale.$axis) on $axis." } }
    return $row
}
Case 'the seat after growing under the rider' { [void](Assert-BarebackLargeSeat $Run 'grew') }
Case 'the seat after mounting the already grown companion' {
    $first = Assert-BarebackLargeSeat $Run 'grew'; $second = Assert-BarebackLargeSeat $Run 'already'
    if ([string]$first.pair.id -ceq [string]$second.pair.id) { throw 'The second mounting reused the first pair.' }
    Assert-BarebackSameSeat $first $second
}
Case 'the pair rides on' {
    $row = Assert-BarebackLargeSeat $Run 'rode'
    if ([string]$row.pair.id -cne [string](Get-BarebackSeat $Run 'already').pair.id -or $Run.finish.mounted -ne 0) { throw 'The pair changed during the ride, or the plan ended mounted.' }
}
