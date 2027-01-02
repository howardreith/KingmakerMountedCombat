param($Run)
# The Horse by Call of the Wild's feat Animal Ally (scripts/runtime/Assert-AllyCompanion.ps1).
. (Join-Path $PSScriptRoot '../Assert-AllyCompanion.ps1')
Case 'before the feat there is no companion and no Mount' { foreach ($name in 'rider','second') { Assert-KmcAllyHire $name $Run.plan.actors.$name $Run.actors.$name; if (-not (Test-AllyFeature $Run.actors.$name.sheet $script:AllySkillFocus)) { throw "$name lacks Skill Focus." } } }
Case 'the feat asks for its level and for no companion' {
    foreach ($name in 'rider','second') { $fourth = Assert-AllyLevelRule $Run.actors.$name $name; Assert-KmcPlanEqual $fourth.meets $true "$name qualifies at 4"; Assert-AllyRule $fourth 'PrerequisitePet' $true "$name at 4" }
    # Once the Horse is there, the same feat refuses a second companion, and nothing else about it has changed.
    $sixth = Get-AllyRules (Get-AllyLevel (Get-KmcPlanRow $Run 'sixth').result.levels 6) 'filled'; Assert-AllyRule $sixth 'PrerequisitePet' $false 'rider at 6'; Assert-AllyRest $sixth 'PrerequisitePet' 'rider at 6'; Assert-KmcPlanEqual $sixth.meets $false 'a second companion'
}
Case "both Wizards take the Horse from the feat's own list" { Assert-AllyTaken $Run 'take' 'rider' 'Horse' 'AnimalCompanionFeatureHorse'; Assert-AllyTaken $Run 'small-take' 'second' 'Horse' 'AnimalCompanionFeatureHorse' }
Case 'the human rides at once' { Assert-AllyRide $Run 'rider' 'mount' @('ride','back') 'off' 5 }
Case 'the halfling rides at once' { Assert-AllyRide $Run 'second' 'small-mount' @('small-ride','small-back') 'small-off' 5 }
Case 'the Wizard shares his own spell with the Horse alone' { Assert-AllyShared $Run 'prepare' 'share' 'rider' 'riderMount' 'main' }
Case 'without Boon Companion the same Horse reaches ranks 3 and 4' {
    Assert-AllyRow $Run 'sixth' 'rider' 'Horse' 6 3 3 0 'take'; Assert-AllyRow $Run 'seventh' 'rider' 'Horse' 7 4 4 1 'sixth'
    if (Test-AllyFeature (Get-KmcPlanRow $Run 'seventh').result.sheet $script:AllyBoon) { throw 'The rider has Boon Companion.' }
    Assert-AllyRide $Run 'rider' 'again-mount' 'again-ride' 'again-off' 5
}
Case 'with Boon Companion the same Horse reaches rank 7' {
    Assert-AllyRow $Run 'small-sixth' 'second' 'Horse' 6 3 3 0 'small-take'; Assert-AllyRow $Run 'small-boon' 'second' 'Horse' 7 7 6 1 'small-sixth'
    if (-not (Test-AllyFeature (Get-KmcPlanRow $Run 'small-boon').result.sheet $script:AllyBoon)) { throw 'The halfling lacks Boon Companion.' }
}
Case 'released' { Assert-AllyReleased $Run 'release' 'rider'; Assert-AllyReleased $Run 'small-release' 'second' }
