param($Run)
# A Wizard without Skill Focus in Lore (Nature) (scripts/runtime/Assert-AllyCompanion.ps1).
. (Join-Path $PSScriptRoot '../Assert-AllyCompanion.ps1')
Case 'before level 5 there is no companion and no Mount' { Assert-KmcAllyHire 'rider' $Run.plan.actors.rider $Run.actors.rider; if (Test-AllyFeature $Run.actors.rider.sheet $script:AllySkillFocus) { throw 'This Wizard has the Skill Focus.' } }
Case 'at level 5 only the missing Skill Focus refuses the feat' {
    foreach ($when in 'feat','filled') {
        $rules = Get-AllyRules (Get-AllyLevel (Get-KmcPlanRow $Run 'fifth').result.levels 5) $when; Assert-AllyOptions $rules "the rider at 5 ($when)"; Assert-KmcPlanEqual $rules.meets $false "the feat at 5 ($when)"
        Assert-AllyRule $rules 'PrerequisiteFeature' $false 'rider at 5'; foreach ($type in 'PrerequisiteCharacterLevel','PrerequisitePet') { Assert-AllyRule $rules $type $true 'rider at 5' }; Assert-AllyRest $rules 'PrerequisiteFeature' 'rider at 5'
        # The slot of the level's ordinary feat itself refuses it: the player could not take it there.
        if ($when -ceq 'feat') { Assert-KmcPlanEqual $rules.slot $false 'the feat in the ordinary feat slot at 5' }
    }
}
Case 'without a companion his own spell goes to himself and to no other ally' { Assert-AllyShared $Run 'prepare' 'own' 'rider' 'rider' 'main' }
Case 'still no companion' {
    $result = (Get-KmcPlanRow $Run 'fifth').result; if (Test-AllyFeature $result.sheet $script:AllySkillFocus) { throw 'This Wizard has the Skill Focus.' }
    if ($null -ne $result.granted -or $result.companionLevels -isnot [array] -or $result.companionLevels.Count -or $null -ne $Run.units.PSObject.Properties['riderMount']) { throw 'A companion came without the feat.' }
}
