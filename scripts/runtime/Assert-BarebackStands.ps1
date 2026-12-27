param($Run, [string]$Species, [string]$PetUnit)
# Two short riders on an animal that only stands (cavalier-plans/bearboar-*-stands.json). Which idle it plays is the game's own chance: the turn of the
# trunk is measured, and a minute without the watchful idle proves nothing about it.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$watchful = Get-BarebackWatchfulTurn $Species
function Assert-Stood([string]$Step, [string]$Wait, [string]$Race, [string]$Size, [string]$PetSize, [string]$Profile) {
    $row = Get-BarebackSeat $Run $Step; [void](Test-BarebackRule $row $Step $Species $PetUnit $Size)
    if ([string]$row.rig.race -cne $Race) { throw "$Step carries a $($row.rig.race), not a $Race." }
    if ($row.companion.size -cne $PetSize) { throw "$Step stands on a $($row.companion.size) $Species, not a $PetSize one." }
    Assert-BarebackSeated $row $Step $(if ($Profile) { $Profile } else { Get-BarebackSmallProfile $row $Species })
    Assert-BarebackWatch $Run $Step 120 0; [void](Get-BarebackShots $Run $Step 4)
    Assert-BarebackStood (Get-KmcPlanRow $Run $Step).result.sinceLast $Step $Wait $watchful
}
Case "a dwarf sits a minute on the standing $Species" { Assert-Stood 'stood' 'stand' 'DwarfRace' 'Medium' 'Large' "medium-humanoid-$($Species.ToLowerInvariant())-v1" }
Case "a Gnome sits a minute on the standing $Species at its own size" {
    Assert-Stood 'gnome-stood' 'gnome-stand' 'GnomeRace' 'Small' 'Medium' ''
    if ((Get-KmcPlanRow $Run 'gnome-off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0) { throw 'The plan did not end with everybody on foot.' }
}
