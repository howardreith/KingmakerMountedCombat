param($Run)
# The two dogs by the same feat (scripts/runtime/Assert-AllyCompanion.ps1).
. (Join-Path $PSScriptRoot '../Assert-AllyCompanion.ps1')
Case 'before the feat there is no companion and no Mount' { foreach ($name in 'rider','second') { Assert-KmcAllyHire $name $Run.plan.actors.$name $Run.actors.$name } }
Case "both Wizards take their dog from the feat's own list" { Assert-AllyTaken $Run 'take' 'rider' 'RidingDog' 'AnimalCompanionFeatureRidingDog'; Assert-AllyTaken $Run 'stock-take' 'second' 'Dog' 'AnimalCompanionFeatureDog' }
Case 'the halfling rides the Riding Dog' { Assert-AllyRide $Run 'rider' 'mount' @('ride','back') 'off' 5 }
Case 'the stock Dog has the same ranks and levels as the Horse' { Assert-AllyRow $Run 'stock-sixth' 'second' 'Dog' 6 3 3 0 'stock-take'; Assert-AllyRow $Run 'stock-seventh' 'second' 'Dog' 7 4 4 1 'stock-sixth' }
Case 'released' { Assert-AllyReleased $Run 'release' 'rider'; Assert-AllyReleased $Run 'stock-release' 'second' }
