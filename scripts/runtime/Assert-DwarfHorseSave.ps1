param($Run)
# The save run of a dwarf on the Horse (cavalier-plans/dwarf-horse-save.json). The generic reader binds the save step to its checkpoint
# (BearBoarCold.ps1); these cases say what was saved.
$Species = 'Horse'; $PetUnit = '4016c7db400ab721ff125aef9e65e202'; $Profile = 'medium-humanoid-horse-v1'
. (Join-Path $PSScriptRoot 'ShortLegSeatChecks.ps1')
Case 'a dwarf is mounted on the Horse and measured before the save' {
    Assert-KmcSavedSeat (Get-BarebackSeat $Run 'rest') 'rest' $Profile
    [void](Get-BarebackShots $Run 'rest' 4)
}
Case 'the game wrote one save of the mounted pair' {
    $saved = (Get-KmcPlanRow $Run 'save').result.saved; $row = Get-BarebackSeat $Run 'rest'
    if ($saved.mounted -ne $true -or [string]$saved.profile -cne $Profile -or [string]$saved.riderSize -cne 'Medium' -or [string]$saved.mountSize -cne 'Large' -or
        [string]$saved.mountId -cne [string]$row.companion.id -or [string]$saved.pairId -cne [string]$row.pair.id) { throw "The save holds $($saved.riderSize) on $($saved.mountSize), mounted=$($saved.mounted), profile $($saved.profile)." }
}
