param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# Whose animal wears a saddle (cavalier-plans/bearboar-*-owner.json): the present companion of one of the player's characters, no stranger's and no exchanged one,
# although each is large enough for the one who is named as its owner.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
function Get-Owners($Run, [string]$Step, [string[]]$As) {
    $rows = @(Get-KmcPlanField (Get-KmcPlanRow $Run $Step).result 'owners')
    if ((@($rows | ForEach-Object { [string]$_.as }) -join ',') -cne ($As -join ',')) { throw "$Step shows $(@($rows | ForEach-Object { $_.as }) -join ', '), not $($As -join ', ')." }
    foreach ($row in $rows) { if ($row.worn -isnot [bool] -or $row.due -isnot [bool] -or $row.worn -ne $row.due) { throw "$Step wears a saddle $($row.worn) where it is due $($row.due) ($($row.as))." }
        if ($row.drawn -ne $true) { throw "$Step looked at an animal that was not drawn ($($row.as))." } }
    return $rows
}
# Large enough by size alone: what decides here is whose it is.
# The rider's own companion beside a stranger's: its saddle at that moment.
function Assert-Beside($Row, [bool]$Worn) {
    $own = @(@($Row.others) | Where-Object { [string]$_.unit -ceq 'riderMount' }); if ($own.Count -ne 1 -or $own[0].drawn -ne $true -or $own[0].worn -isnot [bool]) { throw "Nothing says what the rider's own companion wore ($($Row.as))." }
    if ($own[0].worn -ne $Worn -or $own[0].due -ne $Worn) { throw "The rider's own companion wears a saddle $($own[0].worn), due $($own[0].due), not $Worn ($($Row.as))." }
}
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
    $rows = Get-Owners $Run 'strange' @('found','given','given','returned')
    foreach ($row in $rows[0], $rows[3]) { if ($row.worn -or $null -ne $row.owner) { throw 'An animal without an owner wears a saddle, or did not lose its owner again.' }; Assert-Beside $row $true }
    Assert-Bare $rows[1] 't-keeper' $true; Assert-Beside $rows[1] $true
}
Case 'of two animals that name one owner only the owner''s own wears one' {
    $row = (Get-Owners $Run 'strange' @('found','given','given','returned'))[2]
    if ([string]$row.owner -cne 'rider' -or $row.mutual -ne $true -or $row.worn -ne $true) { throw "The rider's new animal: owner $($row.owner), mutual $($row.mutual), saddle $($row.worn)." }
    Assert-Beside $row $false
}
Case 'the companion carries its rider afterwards' {
    $row = Get-BarebackSeat $Run 'seated'; [void](Test-BarebackRule $row 'seated' $Species $PetUnit 'Medium'); Assert-BarebackSeated $row 'seated' $Profile
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0 -or (Get-KmcPlanRow $Run 'release').result.released -cne $row.companion.id) { throw 'The plan did not end on foot with its companion released.' }
}
