param($Run)
. (Join-Path $PSScriptRoot '../Assert-ChosenCompanion.ps1'); . (Join-Path $PSScriptRoot '../MountedPounceChecks.ps1')
Case 'the Cavalier mounts the Smilodon he chose' {
    Assert-ChosenHire $Run 'rider'
    $pair = (Get-KmcPlanRow $Run 'mount').result.pair
    Assert-KmcPlanEqual $pair.mount $Run.units.riderMount.id 'mounted companion'
    Assert-KmcPlanEqual $pair.rider $Run.units.rider.id 'mounted rider'
}
Case 'the rider strikes once and the Smilodon bites once and claws four times in the same turn' {
    $result = (Get-KmcPlanRow $Run 'charge').result
    Assert-KmcPlanEqual $result.mountPounce $true 'the Smilodon has Pounce'
    Assert-PounceInitiative $Run 'charge' $false; Assert-PounceCharge $Run 'charge' $PounceSmilodon $true $true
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
Case 'on the next turn both have their actions back and he strikes again' {
    foreach ($unit in 'rider','riderMount') { $now = Get-KmcPlanState $Run 'strike-next' $unit -Before; foreach ($i in 0,1) { Assert-KmcPlanEqual $now.actions[$i] 0 "$unit action $i on the next turn" } }
    Assert-PounceTurns $Run 'charge' 'strike-next'; $charged = @(@(Get-PounceSwings $Run 'charge' 'rider')[0].turn); $next = @(Get-PounceSwings $Run 'strike-next' 'rider')
    if ($next.Count -lt 1 -or $next[0].to -cne 't-charge' -or $next[0].charge -ne $false -or @($next[0].turn)[1] -cne 'rider' -or [int]@($next[0].turn)[0] -ne [int]$charged[0] + 1) { throw 'He did not strike by an ordinary order on his next turn.' }
}
