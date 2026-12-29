param($Run)
# A companion of another class continued by a first level of Cavalier (scripts/runtime/Assert-ChosenCompanion.ps1).
. (Join-Path $PSScriptRoot '../Assert-ChosenCompanion.ps1')
$wolf = '67a9dc42b15d0954ca4689b13e8dedea'; $take = (Get-KmcPlanRow $Run 'take').result; $step = (Get-KmcPlanRow $Run 'level').result
Case "the Ranger's own list is the one the game and its mods made" {
    $level = @($take.levels)[3]; $offers = @($level.PSObject.Properties | Where-Object { $_.Name -clike 'AnimalCompanionSelection*Offered' }); if ($offers.Count -ne 1) { throw "Level 4 opened $($offers.Count) lists of companions." }
    $names = @($offers[0].Value | ForEach-Object { ([string]$_) -creplace '^AnimalCompanionFeature', '' }); $more = @('Bear','Boar','Mammoth','Smilodon' | Where-Object { $names -ccontains $_ })
    # The run's name says what stands beside the mod (OrdinaryAttackFoundation.ps1): cav07 all the machine's mods, cav08 nothing.
    $alone = [string]$Request.runId -clike 'cav08-plan-*'; if (-not $alone -and [string]$Request.runId -cnotlike 'cav07-plan-*') { throw "Unknown run $($Request.runId)." }
    if ($more.Count -ne $(if ($alone) { 4 } else { 0 })) { throw "The Ranger's list offers $($names -join ', ')." }
    foreach ($name in 'Dog','Elk','Leopard','Monitor','Wolf') { if ($names -cnotcontains $name) { throw "The Ranger's list lacks the $name." } }
    if (@($names | Where-Object { $_ -clike 'CavalierMount*' }).Count) { throw 'The Ranger is offered a mount of the Cavalier.' }
    "    offered: $((@($names) | Sort-Object) -join ', ')"
}
Case 'his first level of Cavalier offers one row: his current companion' {
    $level = @($step.levels); if ($level.Count -ne 1 -or -not (Test-KmcPlanInteger $level[0].nextLevel) -or $level[0].nextLevel -ne 5 -or [string]$level[0].class -cne 'CavalierClass') { throw 'The step is not one level of Cavalier.' }
    if ((@($level[0].CavalierMountSelectionOffered) -join ',') -cne 'CavalierMountContinue' -or @($level[0].choices) -cnotcontains 'CavalierMountSelection=CavalierMountContinue') { throw "Offered: $(@($level[0].CavalierMountSelectionOffered) -join ', ')." }
    $tried = @($level[0].CavalierMountSelectionIllegalAttempts); Assert-ChosenList @($tried | ForEach-Object { $_.name }) 'What was refused'; if (@($tried | Where-Object { $_.accepted -isnot [bool] -or $_.accepted }).Count) { throw 'A second companion could be taken.' }
}
Case 'the same Wolf goes on, one companion rank higher' {
    # What the Ranger got is the animal that goes on: the step that gave it names the same one twice.
    $got = @($take.companionLevels | Where-Object { $null -ne $_ }); $own = [string]$Run.units.riderMount.id
    if (@($take.mount).Count -ne 2 -or [string]@($take.mount)[1] -cne $own -or $got.Count -lt 1 -or [string]$got[0].id -cne $own) { throw "The Ranger's own Wolf was $(@($take.mount)[1]) and $($got[0].id), not $own." }
    Assert-ChosenContinued $step 'Wolf' $wolf ([string]$Run.units.riderMount.id) ([string]$Run.units.rider.id)
    Assert-KmcPlanEqual $step.sheet.cavalier 1 'Cavalier levels'; Assert-KmcPlanEqual $step.sheet.level 5 'character level'
}
