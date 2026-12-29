param($Run, [string]$Species, [string]$PetUnit, [string]$Profile, [string]$Called = '', [switch]$Enlarged)
# The writer of the Bear and Boar save-and-reload pair of launches (cavalier-plans/bearboar-*-save.json and -savetimed.json).
# The generic reader binds the save step to its checkpoint (BearBoarCold.ps1); these cases say what was saved.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$own = Get-BarebackRider $Profile
$born = if ($own.size -ceq 'Small') { 'Small' } else { 'Medium' }; $needs = if ($own.size -ceq 'Small') { 'Medium' } else { 'Large' }
# With Enlarge Person on the rider both are one size larger still.
$now = [string]$own.size; $drawn = 1.0; if ($Enlarged) { if ($now -cne 'Medium') { throw 'Only a Medium rider is saved enlarged.' }; $now = 'Large'; $needs = 'Huge'; $drawn = 1 / 0.66 }
Case 'the pair is mounted and measured before the save' {
    $row = Get-BarebackSeat $Run 'rest'; [void](Test-BarebackRule $row 'rest' $Species $PetUnit $own.size); Assert-BarebackSeated $row 'rest' $Profile $drawn; Assert-KmcPlanEqual $row.riderSize $now 'rest rider size'
    if ([string]$row.companion.size -cne $needs -or [string]$row.companion.originalSize -cne $born) { throw "The $Species is $($row.companion.size), born $($row.companion.originalSize): this writer needs one grown to $needs." }
}
Case 'the game wrote one save of the mounted pair' {
    $saved = (Get-KmcPlanRow $Run 'save').result.saved; $row = Get-BarebackSeat $Run 'rest'
    if ($saved.mounted -ne $true -or [string]$saved.profile -cne $Profile -or [string]$saved.riderSize -cne $now -or [string]$saved.mountSize -cne $needs -or
        [string]$saved.mountId -cne [string]$row.companion.id -or [string]$saved.pairId -cne [string]$row.pair.id) { throw "The save holds $($saved.riderSize) on $($saved.mountSize), mounted=$($saved.mounted), profile $($saved.profile)." }
}
# Not $Name: Case and Step have a parameter of that name, and a case's body would see theirs.
if ($Called) {
    Case 'the companion has the name the player gave it, and only that changed' {
        $given = (Get-KmcPlanRow $Run 'name').result; $saved = (Get-KmcPlanRow $Run 'save').result
        if ([string]$given.verdict -cne 'Accepted' -or $null -ne $given.refusal -or [int]$given.writes -ne 1 -or [string]$given.before -ceq $Called -or [string]$given.after -cne $Called -or [string]$given.customName -cne $Called) { throw "The companion was called '$($given.before)', then '$($given.after)' ($($given.verdict), $($given.refusal))." }
        if ([string]$saved.atSave.mount.customName -cne $Called -or [string]$saved.atSave.mount.name -cne $Called -or [string]$saved.atSave.rider.name -ceq $Called) { throw "The save holds a companion called '$($saved.atSave.mount.name)' and a rider called '$($saved.atSave.rider.name)'." }
    }
}
