param($Run, [string]$Species, [string]$PetUnit)
# Two short riders on an animal that only stands (cavalier-plans/bearboar-*-stands.json). Which idle it plays is the game's own chance: the turn of the
# trunk is measured, and a minute without the watchful idle proves nothing about it.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
# From each animal's own animations: the Dog turns its trunk 30 degrees and more, the Smilodon 20, the Wolf 11 to 15, the Elk 10.
$watchful = if ($Species -ceq 'Dog') { 15 } else { 6 }
function Assert-Stood([string]$Step, [string]$Size, [string]$PetSize, [string]$Profile) {
    $row = Get-BarebackSeat $Run $Step; [void](Test-BarebackRule $row $Step $Species $PetUnit $Size)
    if ($row.companion.size -cne $PetSize) { throw "$Step stands on a $($row.companion.size) $Species, not a $PetSize one." }
    Assert-BarebackSeated $row $Step $(if ($Profile) { $Profile } else { Get-BarebackSmallProfile $row $Species })
    Assert-BarebackWatch $Run $Step 120 0; [void](Get-BarebackShots $Run $Step 4)
    $turned = Get-KmcPlanField (Get-KmcPlanRow $Run $Step).result.sinceLast 'maximumBackYawDegrees'
    if ($null -eq $turned) { throw "$Step does not say how far the trunk turned." }
    if ([double]$turned -lt $watchful) { throw "Not exercised: before $Step the trunk turned at most $turned degrees, so the watchful idle was not seen." }
}
Case "a dwarf sits a minute on the standing $Species" { Assert-Stood 'stood' 'Medium' 'Large' "medium-humanoid-$($Species.ToLowerInvariant())-v1" }
Case "a Gnome sits a minute on the standing $Species at its own size" {
    Assert-Stood 'gnome-stood' 'Small' 'Medium' ''
    if ((Get-KmcPlanRow $Run 'gnome-off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0) { throw 'The plan did not end with everybody on foot.' }
}
