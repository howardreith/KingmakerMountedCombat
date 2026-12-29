param($Run)
# A Cavalier's own Smilodon from the character builder to the saddle (scripts/runtime/Assert-ChosenCompanion.ps1).
. (Join-Path $PSScriptRoot '../Assert-ChosenCompanion.ps1')
$pet = '8a6986e17799d7d4b90f0c158b31c5b9'; $seatOf = 'medium-humanoid-smilodon-v1'; $id = [string]$Run.units.riderMount.id
if (@($Run.plan.steps | Where-Object { $_.do -ceq 'inject' -and ($null -ne (Get-KmcPlanField $_ 'fact') -or $_.unit -cne 'rider') }).Count) { throw 'The plan itself gives something.' }
Case "the six orders' list offers the eleven animals and the Smilodon is taken" { Assert-ChosenHire $Run 'rider' }
Case 'choices taken back on the page leave nothing behind' { Assert-ChosenTries $Run 'rider' }
Case 'at level 6 the click of Mount is refused in a fight and costs nothing, and the Smilodon fights on its own feet' {
    $row = Get-BarebackSeat $Run 'young'; $size = Test-BarebackRule $row 'young' 'Smilodon' $pet 'Medium'
    if ($size.legal -or $row.mounted -ne $false -or [string]$row.companion.id -cne $id) { throw "At level 6 the Smilodon is $($row.companion.size)." }
    Assert-BarebackSizeRefusal $row 'young' 'Smilodon' $true; Assert-ChosenRefusal $Run 'refused' 'Medium' 'Medium' $true
    if ((Get-KmcPlanRow $Run 'own-hit').result.acted -ne $true -or @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'own-hit' -and $_.by -ceq 'riderMount' -and $_.to -ceq 't-early' }).Count -lt 1) { throw 'The Smilodon made no attack of its own.' }
}
Case 'at level 7 the same Smilodon is large enough' {
    Assert-ChosenGrant (Get-KmcPlanRow $Run 'level').result.granted 'Smilodon' 7 $id 'level 7'
    $row = Get-BarebackSeat $Run 'larger'; if (-not (Test-BarebackRule $row 'larger' 'Smilodon' $pet 'Medium').legal -or [string]$row.companion.size -cne 'Large' -or [string]$row.companion.id -cne $id) { throw "At level 7 the Smilodon is $($row.companion.size)." }
}
Case 'mounted, ridden and fought from' {
    $pair = (Get-KmcPlanRow $Run 'mount').result.pair; if ($pair.mount -cne $id) { throw 'Another animal was mounted.' }
    foreach ($step in 'rest','rode','fought') { $row = Get-BarebackSeat $Run $step; [void](Test-BarebackRule $row $step 'Smilodon' $pet 'Medium'); Assert-BarebackSeated $row $step $seatOf; if ([string]$row.companion.id -cne $id) { throw "$step shows another animal." } }
    Assert-BarebackWatch $Run 'rode' 10 5
    if ((Get-KmcPlanRow $Run 'hit').result.acted -ne $true -or @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'hit' -and $_.by -ceq 'rider' -and $_.to -ceq 't-chosen' }).Count -lt 1) { throw 'He made no attack from the saddle.' }
    Assert-ChosenPaidAttack $Run 'hit' 'rider' 't-chosen'
    $end = Get-BarebackSeat $Run 'end'; if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $end.mounted -ne $false -or [string]$end.companion.id -cne $id) { throw 'He did not end on foot beside the same animal.' }
}
