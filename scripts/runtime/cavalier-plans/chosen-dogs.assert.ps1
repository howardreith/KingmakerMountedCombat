param($Run)
# The two dogs of the Cavalier's list beside Call of the Wild (scripts/runtime/Assert-ChosenCompanion.ps1).
. (Join-Path $PSScriptRoot '../Assert-ChosenCompanion.ps1')
$pet = '918939943bf32ba4a95470ea696c2ba5'; $id = [string]$Run.units.riderMount.id
Case 'the ordinary Dog and the Riding Dog are two choices of one list' {
    foreach ($who in 'rider','second') { Assert-ChosenHire $Run $who }; Assert-ChosenTries $Run 'rider'
    if ([string]$Run.actors.rider.granted.blueprint -ceq [string]$Run.actors.second.granted.blueprint) { throw 'Both dogs are one animal.' }
}
Case 'at level 3 the ordinary Dog is too small beside Call of the Wild' {
    $row = Get-BarebackSeat $Run 'young'; if ((Test-BarebackRule $row 'young' 'Dog' $pet 'Small').legal -or [string]$row.companion.size -cne 'Small') { throw "At level 3 the Dog is $($row.companion.size)." }
    Assert-BarebackSizeRefusal $row 'young' 'Dog' $true; Assert-ChosenRefusal $Run 'refused' 'Small' 'Small' $true
}
Case 'at level 4 the same Dog carries the halfling' {
    Assert-ChosenGrant (Get-KmcPlanRow $Run 'level').result.granted 'Dog' 4 $id 'level 4'; if ([string](Get-KmcPlanRow $Run 'mount').result.pair.mount -cne $id) { throw 'Another animal was mounted.' }
    $row = Get-BarebackSeat $Run 'rest'; [void](Test-BarebackRule $row 'rest' 'Dog' $pet 'Small'); Assert-KmcPlanEqual $row.companion.size 'Medium' 'the Dog at level 4'; Assert-BarebackSeated $row 'rest' (Get-BarebackSmallProfile $row 'Dog')
}
Case 'the Riding Dog carries a halfling at once' { if ([string](Get-KmcPlanRow $Run 'dog-up').result.pair.mount -cne [string]$Run.units.secondMount.id) { throw 'The Riding Dog was not mounted.' } }
