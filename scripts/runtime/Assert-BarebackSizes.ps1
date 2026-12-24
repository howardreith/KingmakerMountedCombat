param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# The size rule at every size the stock Bear or Boar takes in this installation (cavalier-plans/bearboar-*-sizes.json).
# Nothing here expects a particular size: each observation is held to the rule on the two effective sizes it shows, so the
# same plan reads the base game and an installation whose mods give the companion other sizes.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
function Assert-BarebackSizeRow($Run, [string]$Step, [string]$Species, [string]$PetUnit, [string]$Own) {
    $row = Get-BarebackSeat $Run $Step; $size = Test-BarebackRule $row $Step $Species $PetUnit $Own
    if ($row.mounted -ne $false) { throw "$Step is mounted: this plan never mounts." }
    if ($size.legal) { if ([string]$row.mountControl.reason -cne 'Ready to mount.') { throw "$Step is legal but says: $($row.mountControl.reason)" } }
    else { Assert-BarebackSizeRefusal $row $Step $Species $true }
    [void](Get-BarebackShots $Run $Step 2)
    return "$Step $($row.riderSize) rider, $Species $($row.companion.size) (own size $($row.companion.originalSize)): $(if ($size.legal) { 'may ride' } else { 'refused' })"
}
Case 'the rule for a Medium rider at every size of the companion' {
    $seen = @(foreach ($step in 'base','upgraded','both','growth','after') { Assert-BarebackSizeRow $Run $step $Species $PetUnit 'Medium' })
    # The same pet throughout, back at its first size when every effect has gone.
    $first = Get-BarebackSeat $Run 'base'; $last = Get-BarebackSeat $Run 'after'
    if ($last.companion.id -cne $first.companion.id -or $last.companion.size -cne $first.companion.size) { throw "The companion did not return to its own state: $($seen -join '; ')" }
}
Case 'the rule for a Small rider' {
    foreach ($step in 'small-base','small-upgraded') { [void](Assert-BarebackSizeRow $Run $step $Species $PetUnit 'Small') }
    if ((Get-KmcPlanRow $Run 'release').result.released -cne (Get-BarebackSeat $Run 'small-upgraded').companion.id) { throw 'The disposable companion was not released at the end.' }
}
