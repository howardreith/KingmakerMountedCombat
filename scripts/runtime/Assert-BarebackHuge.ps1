param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# A Huge stock Bear or Boar (cavalier-plans/bearboar-*-huge.json), for an installation that adds growth up: the lasting upgrade makes
# the companion Large and a timed growth on top makes it Huge. The base game keeps the latest growth only, so there this plan fails.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
function Assert-BarebackHugeSeat($Run, [string]$Step, [string]$Size, [string]$Own) {
    $row = Get-BarebackSeat $Run $Step; [void](Test-BarebackRule $row $Step $Species $PetUnit $Own)
    if ([string]$row.companion.size -cne $Size -or [string]$row.companion.originalSize -cne 'Medium') { throw "$Step shows a $($row.companion.size) $Species born $($row.companion.originalSize), not a $Size one." }
    Assert-BarebackSeated $row $Step $(if ($Own -ceq 'Small') { Get-BarebackSmallProfile $row $Species } else { $Profile })
    [void](Get-BarebackShots $Run $Step 4)
    return $row
}
Case 'the seat after growing to Huge under the rider' { [void](Assert-BarebackHugeSeat $Run 'grew' 'Huge' 'Medium'); Assert-BarebackWatch $Run 'grew' 4 0 }
Case 'the ride on the Huge companion' {
    $row = Assert-BarebackHugeSeat $Run 'rode' 'Huge' 'Medium'; Assert-BarebackWatch $Run 'rode' 5 3
    if ([string]$row.pair.id -cne [string](Get-BarebackSeat $Run 'grew').pair.id) { throw 'The pair changed during the ride.' }
}
Case 'the seat after mounting the Huge companion' {
    $first = Get-BarebackSeat $Run 'grew'; $second = Assert-BarebackHugeSeat $Run 'already' 'Huge' 'Medium'
    if ([string]$first.pair.id -ceq [string]$second.pair.id) { throw 'The second mounting reused the first pair.' }
    Assert-BarebackSameSeat $first $second
}
Case 'a stout dwarf on the Huge companion' {
    $row = Assert-BarebackHugeSeat $Run 'stout' 'Huge' 'Medium'
    if ([string]$row.rig.skeleton -ceq [string](Get-BarebackSeat $Run 'grew').rig.skeleton) { throw 'The stout dwarf has the first dwarf''s body.' }
}
Case 'a Halfling on the Huge companion' { [void](Assert-BarebackHugeSeat $Run 'small' 'Huge' 'Small') }
Case 'back to Large under the rider' {
    $row = Assert-BarebackHugeSeat $Run 'shrunk' 'Large' 'Small'; Assert-BarebackWatch $Run 'shrunk' 4 0
    if ([string]$row.pair.id -cne [string](Get-BarebackSeat $Run 'small').pair.id) { throw 'The pair did not survive the lost growth.' }
    Assert-BarebackNoRuleEvents $Run @('timed','swollen','grew','small','expired','shrunk') 'A change of size that stays legal'
    if ((Get-KmcPlanRow $Run 'release').result.released -cnotmatch '^[0-9a-f-]{36}$' -or $Run.finish.mounted -ne 0) { throw 'The plan ended mounted, or the disposable companion was not released.' }
}
