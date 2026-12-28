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
    return [pscustomobject]@{ step = $Step; id = [string]$row.companion.id; mount = $size.mount; legal = $size.legal; text = "$Step $($row.riderSize) rider, $Species $($row.companion.size) (own size $($row.companion.originalSize)): $(if ($size.legal) { 'may ride' } else { 'refused' })" }
}
# The sizes are the installation's own, but they must be there to see: the lasting upgrade makes the companion larger. Printed, so that nobody reads
# a size into the record that this run never showed.
function Assert-BarebackSizesSeen($Seen, [string]$From, [string[]]$Larger) {
    $Seen | ForEach-Object { "    $($_.text)" }
    if (@($Seen | ForEach-Object { $_.id } | Select-Object -Unique).Count -ne 1) { throw 'The sizes are those of more than one companion.' }
    $small = @($Seen | Where-Object { $_.step -ceq $From })[0]
    foreach ($to in $Larger) { if (@($Seen | Where-Object { $_.step -ceq $to })[0].mount -le $small.mount) { throw "The companion did not grow from $From to ${to}: $(@($Seen | ForEach-Object { $_.text }) -join '; ')" } }
}
# Call of the Wild's Monitor Lizard stays Medium through its lasting upgrade (read from that mod's code); everywhere else the upgrade makes the animal larger.
function Get-BarebackGrown([string]$Run, [string]$Species, [string]$Upgraded, [string[]]$Others) {
    if ($Species -ceq 'Monitor Lizard' -and $Run -clike 'cav07-*') { return ,@($Others) }
    return ,@(@($Upgraded) + @($Others))
}
Case 'the rule for a Medium rider at every size of the companion' {
    $seen = @(foreach ($step in 'base','upgraded','both','growth','after') { Assert-BarebackSizeRow $Run $step $Species $PetUnit 'Medium' })
    # The same pet throughout, back at its first size when every effect has gone.
    Assert-BarebackSizesSeen $seen 'base' (Get-BarebackGrown ([string]$Run.id) $Species 'upgraded' @('both','growth'))
    # In the base game the Leopard is never larger than Medium: a Medium rider sees refusals alone there.
    if ($Species -ceq 'Leopard' -and [string]$Run.id -clike 'cav08-*') { if (@($seen | Where-Object { $_.legal }).Count) { throw "In the base game a Leopard carries a Medium rider: $(@($seen | ForEach-Object { $_.text }) -join '; ')" } }
    elseif (@($seen | Where-Object { $_.legal }).Count -eq 0 -or @($seen | Where-Object { -not $_.legal }).Count -eq 0) { throw "This run never showed both verdicts for a Medium rider: $(@($seen | ForEach-Object { $_.text }) -join '; ')" }
    $first = Get-BarebackSeat $Run 'base'; $last = Get-BarebackSeat $Run 'after'
    if ($last.companion.id -cne $first.companion.id -or $last.companion.size -cne $first.companion.size) { throw "The companion did not return to its own state: $(@($seen | ForEach-Object { $_.text }) -join '; ')" }
}
Case 'the rule for a Small rider' {
    Assert-BarebackSizesSeen @(foreach ($step in 'small-base','small-upgraded') { Assert-BarebackSizeRow $Run $step $Species $PetUnit 'Small' }) 'small-base' (Get-BarebackGrown ([string]$Run.id) $Species 'small-upgraded' @())
    if ((Get-KmcPlanRow $Run 'release').result.released -cne (Get-BarebackSeat $Run 'small-upgraded').companion.id) { throw 'The disposable companion was not released at the end.' }
}
