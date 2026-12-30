param($Run)
. (Join-Path $PSScriptRoot '../Assert-ChosenCompanion.ps1')
Case 'the Cavalier mounts the Smilodon he chose' {
    Assert-ChosenHire $Run 'rider'
    $pair = (Get-KmcPlanRow $Run 'mount').result.pair
    Assert-KmcPlanEqual $pair.mount $Run.units.riderMount.id 'mounted companion'
    Assert-KmcPlanEqual $pair.rider $Run.units.rider.id 'mounted rider'
}
Case 'the rider strikes once and the Smilodon bites once and claws four times in the same turn' {
    $result = (Get-KmcPlanRow $Run 'charge').result
    Assert-KmcPlanEqual $result.mountPounce $true 'the Smilodon has Pounce'
    Assert-KmcPlanEqual $result.admissions 1 'mounted charges'
    $rider = @(Assert-KmcPlanChargePaid $Run 'charge')
    Assert-KmcPlanEqual $rider.Count 1 'rider swings'
    $mount = @(Get-KmcPlanEvents $Run 'charge' 'attack' @{ by = 'riderMount' } | Where-Object { -not $_.opportunity })
    Assert-KmcPlanEqual (@($mount | ForEach-Object { $_.category } | Sort-Object) -join ',') 'Bite,Claw,Claw,Claw,Claw' 'natural attacks'
    $turn = @(Get-KmcPlanField $rider[0] 'turn')
    if ($turn.Count -ne 3 -or $turn[1] -cne 'rider') { throw 'The rider did not charge on his own turn.' }
    foreach ($hit in $mount) {
        if ((@(Get-KmcPlanField $hit 'turn') -join '|') -cne ($turn -join '|')) { throw 'The mount struck outside the charge turn.' }
    }
    $before = Get-KmcPlanState $Run 'charge' 'riderMount' -Before
    $after = Get-KmcPlanState $Run 'charge' 'riderMount'
    $metres = [Math]::Sqrt([Math]::Pow($after.at[0] - $before.at[0], 2) + [Math]::Pow($after.at[2] - $before.at[2], 2))
    if ($metres -le 3) { throw "The Smilodon moved only $metres m." }
    Assert-KmcPlanEqual $before.actions[0] 0 'mount Standard before charging'
    Assert-KmcPlanEqual $after.actions[0] 6 'mount Standard after Pounce'
    Assert-KmcPlanEqual (Get-KmcPlanState $Run 'charge' 't-charge').life 'Conscious' 'surviving target'
}
