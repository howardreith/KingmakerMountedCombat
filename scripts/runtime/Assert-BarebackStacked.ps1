param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# A stock Boar born Small (cavalier-plans/bearboar-boar-stacked.json), as Call of the Wild makes it: Medium with its lasting upgrade,
# Large only with a timed growth on top. In the base game the upgraded Boar is Large already, so there this plan fails.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
function Assert-BarebackStackedSeat($Run, [string]$Step, [string]$Size, [string]$Own) {
    $row = Get-BarebackSeat $Run $Step; [void](Test-BarebackRule $row $Step $Species $PetUnit $Own)
    if ([string]$row.companion.size -cne $Size) { throw "$Step shows a $($row.companion.size) $Species, not a $Size one." }
    Assert-BarebackSeated $row $Step $(if ($Own -ceq 'Small') { Get-BarebackSmallProfile $row $Species } else { $Profile })
    [void](Get-BarebackShots $Run $Step 4)
    return $row
}
Case 'a Medium companion refuses the dwarf' {
    $row = Get-BarebackSeat $Run 'refused'; [void](Test-BarebackRule $row 'refused' $Species $PetUnit 'Medium')
    if ($row.mounted -ne $false -or [string]$row.companion.size -cne 'Medium') { throw "The upgraded $Species is $($row.companion.size), mounted $($row.mounted)." }
    Assert-BarebackSizeRefusal $row 'refused' $Species $true
}
Case 'the dwarf on the Large companion' {
    $first = Assert-BarebackStackedSeat $Run 'rest' 'Large' 'Medium'; $second = Assert-BarebackStackedSeat $Run 'rode' 'Large' 'Medium'; Assert-BarebackWatch $Run 'rode' 5 3
    if ([string]$first.pair.id -cne [string]$second.pair.id) { throw 'The pair changed during the ride.' }
}
Case 'a Halfling on the Large companion' { [void](Assert-BarebackStackedSeat $Run 'small' 'Large' 'Small') }
Case 'back to Medium under the rider' {
    $row = Assert-BarebackStackedSeat $Run 'shrunk' 'Medium' 'Small'; Assert-BarebackWatch $Run 'shrunk' 4 0
    if ([string]$row.pair.id -cne [string](Get-BarebackSeat $Run 'small').pair.id) { throw 'The pair did not survive the lost growth.' }
    Assert-BarebackNoRuleEvents $Run @('small','expired','shrunk') 'A change of size that stays legal'
    if ((Get-KmcPlanRow $Run 'release').result.released -cnotmatch '^[0-9a-f-]{36}$' -or $Run.finish.mounted -ne 0) { throw 'The plan ended mounted, or the disposable companion was not released.' }
}
