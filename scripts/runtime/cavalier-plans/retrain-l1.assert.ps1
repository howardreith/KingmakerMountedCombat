param($Run)
# The retraining at character level 1 (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The engine itself waits for the rider's link to an animal in the
# world whose master he is, and refuses the step without it; the generic reader holds every mount to the animal he had at that step.
function Assert-Retrained([string]$Step, [string]$Before, [string]$Order, [string]$Mount) {
    $result = (Get-KmcPlanRow $Run "to-$Step").result; $sheet = $result.sheet; $animals = @($result.mount)
    $ridden = foreach ($name in $Before, $Step) { [string](Get-KmcPlanRow $Run "on-$name").result.pair.mount }
    if ($animals.Count -ne 2 -or $animals[0] -ceq $animals[1] -or $animals[0] -cne $ridden[0] -or $animals[1] -cne $ridden[1]) { throw "to-$Step did not replace the animal he rode with the one he rides next." }
    Assert-KmcPlanEqual $sheet.level 1 "to-$Step level"; Assert-KmcPlanEqual $sheet.cavalier 1 "to-$Step class level"; Assert-KmcPlanEqual (@($sheet.orders) -join ',') $Order "to-$Step order"
    foreach ($bond in 'Horse','RidingDog') { Assert-KmcPlanEqual @($sheet.features | Where-Object { [string]$_ -clike "CavalierMount${bond}:*" }).Count ([int]($bond -ceq $Mount)) "to-$Step bond with the $bond" }
    $seen = @((Get-KmcPlanRow $Run "seen-$Step").result.units | Where-Object { $_.unit -ceq 'riderMount' })
    if ($seen.Count -ne 1 -or $seen[0].life -cne 'Conscious') { throw "The new animal was not there after to-$Step." }
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run "off-$Step").result.dismounted $true "off-$Step"
}
Case 'C08 from the Riding Dog to the Horse at level 1' { Assert-Retrained 'horse' 'first' 'Sword' 'Horse' }
Case 'C08 from the Horse to the Riding Dog at level 1' { Assert-Retrained 'dog' 'horse' 'Paw' 'RidingDog' }
Case 'C08 from one Riding Dog to another at level 1' { Assert-Retrained 'other-dog' 'dog' 'Paw' 'RidingDog' }
