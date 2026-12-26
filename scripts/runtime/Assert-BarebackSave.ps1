param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# The writer of the Bear and Boar save-and-reload pair of launches (cavalier-plans/bearboar-*-save.json and -savetimed.json).
# The generic reader binds the save step to its checkpoint (BearBoarCold.ps1); these cases say what was saved.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
Case 'the pair is mounted and measured before the save' {
    $row = Get-BarebackSeat $Run 'rest'; [void](Test-BarebackRule $row 'rest' $Species $PetUnit 'Medium'); Assert-BarebackSeated $row 'rest' $Profile
    if ([string]$row.companion.size -cne 'Large' -or [string]$row.companion.originalSize -cne 'Medium') { throw "The $Species is $($row.companion.size), born $($row.companion.originalSize): this writer needs one grown to Large." }
}
Case 'the game wrote one save of the mounted pair' {
    $saved = (Get-KmcPlanRow $Run 'save').result.saved; $row = Get-BarebackSeat $Run 'rest'
    if ($saved.mounted -ne $true -or [string]$saved.profile -cne $Profile -or [string]$saved.riderSize -cne 'Medium' -or [string]$saved.mountSize -cne 'Large' -or
        [string]$saved.mountId -cne [string]$row.companion.id -or [string]$saved.pairId -cne [string]$row.pair.id) { throw "The save holds $($saved.riderSize) on $($saved.mountSize), mounted=$($saved.mounted), profile $($saved.profile)." }
}
