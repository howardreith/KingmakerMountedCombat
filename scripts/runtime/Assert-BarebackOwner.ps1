param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# Whose animal wears a saddle (cavalier-plans/bearboar-*-owner.json): the present companion of one of the player's characters, no stranger's and no exchanged one,
# although each is large enough for the one who is named as its owner.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
function Get-Owners($Run, [string]$Step, [string[]]$As) {
    $rows = @(Get-KmcPlanField (Get-KmcPlanRow $Run $Step).result 'owners')
    if ((@($rows | ForEach-Object { [string]$_.as }) -join ',') -cne ($As -join ',')) { throw "$Step shows $(@($rows | ForEach-Object { $_.as }) -join ', '), not $($As -join ', ')." }
    foreach ($row in $rows) { if ($row.worn -isnot [bool] -or $row.due -isnot [bool] -or $row.worn -ne $row.due) { throw "$Step wears a saddle $($row.worn) where it is due $($row.due) ($($row.as))." } }
    return $rows
}
# Large enough by size alone: what decides here is whose it is.
function Assert-Bare($Row, [string]$Owner, [bool]$Mutual) {
    if ([string]$Row.size -cne 'Large' -or [string]$Row.ownerSize -cne 'Medium' -or [string]$Row.owner -cne $Owner -or $Row.mutual -ne $Mutual) { throw "Not exercised: a $($Row.size) animal of $($Row.owner), $($Row.ownerSize), mutual $($Row.mutual)." }
    if ($Row.worn) { throw "The animal of $Owner wears a saddle." }
}
Case 'the companion loses its saddle with its owner and gets it back' {
    $rows = Get-Owners $Run 'own' @('found','withdrawn','returned')
    foreach ($row in $rows[0], $rows[2]) { if ($row.worn -ne $true -or $row.owner -cne 'rider' -or $row.mutual -ne $true) { throw "The rider's own companion wears no saddle ($($row.as))." } }
    Assert-Bare $rows[1] 'rider' $false
}
Case 'a stranger''s animal of the same kind and size wears none' {
    $rows = Get-Owners $Run 'strange' @('found','given','returned')
    if ($rows[0].worn -or $null -ne $rows[0].owner -or $rows[2].worn -or $null -ne $rows[2].owner) { throw 'An animal without an owner wears a saddle, or did not lose its owner again.' }
    Assert-Bare $rows[1] 't-keeper' $true
}
Case 'the companion carries its rider afterwards' {
    $row = Get-BarebackSeat $Run 'seated'; [void](Test-BarebackRule $row 'seated' $Species $PetUnit 'Medium'); Assert-BarebackSeated $row 'seated' $Profile
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0 -or (Get-KmcPlanRow $Run 'release').result.released -cne $row.companion.id) { throw 'The plan did not end on foot with its companion released.' }
}
