param($Run)
# The Order of the Paw with an animal that is not the Riding Dog, and beside it the Riding Dog itself (scripts/runtime/Assert-ChosenCompanion.ps1).
. (Join-Path $PSScriptRoot '../Assert-ChosenCompanion.ps1')
Case "the Paw's list offers the eleven animals: a Gendarme takes the Wolf, a Cavalier the Riding Dog" {
    foreach ($who in 'rider','second') { Assert-ChosenHire $Run $who; Assert-KmcPlanEqual $Run.actors.$who.sheet.race 'Halfling' "$who race"; Assert-KmcPlanEqual (@($Run.actors.$who.sheet.orders) -join ',') 'Paw' "$who order" }
    Assert-KmcPlanEqual @($Run.actors.rider.sheet.archetypes | Where-Object { [string]$_ -clike 'CavalierGendarmeArchetype:*' }).Count 1 'the Gendarme'; Assert-KmcPlanEqual @($Run.actors.second.sheet.archetypes).Count 0 'archetypes of the base Cavalier'
}
Case 'an animal that is no dog, and another order, are taken and taken back on the page' { Assert-ChosenTries $Run 'rider' }
Case "the ridden Wolf has the Paw's dodge while it threatens the mark" { [void](Get-KmcPlanDogArmor $Run 'dog-mark' 't-mark' 't-mark' $true 3) }
Case "the ridden Wolf's tripping bite has the Paw's bonus" { Assert-KmcPlanDogTrip $Run 'trip' 't-mark' }
Case 'the Riding Dog is mounted, left and mounted again' {
    $one = (Get-KmcPlanRow $Run 'dog-up').result.pair; $two = (Get-KmcPlanRow $Run 'dog-again').result.pair; $dog = [string]$Run.units.secondMount.id
    if ([string]$one.mount -cne $dog -or [string]$two.mount -cne $dog -or [string]$one.rider -cne [string]$two.rider -or [string]$one.id -ceq [string]$two.id) { throw 'The same dog was not mounted twice.' }
    if ((Get-KmcPlanRow $Run 'dog-off').result.dismounted -ne $true) { throw 'He never came off between the two.' }
}
