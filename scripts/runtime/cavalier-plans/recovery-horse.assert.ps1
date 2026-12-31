param($Run)
# Companion recovery (scripts/runtime/Assert-CompanionRecovery.ps1): the chosen Horse, the Horse of the earlier save and the stock Dog in one camp.
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
Case "the three companions die by the hostile's blows, the ridden one after an earlier collapse" {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    $down = @(Get-KmcPlanEvents $Run 'collapse' 'life' @{ unit = 'riderMount' })
    if ($down.Count -lt 1 -or [string]$down[0].state -cne 'Unconscious' -or (Get-KmcPlanRow $Run 'collapse').result.unseated -ne $true) { throw 'The Horse did not collapse under its rider first.' }
    Assert-KmcPlanMountRecord (Get-KmcPlanRow $Run 'again').result.pair ([string]$Run.units.rider.id) ([string]$Run.units.riderMount.id)
    Assert-RecoveryDeath $Run 'blow' 'riderMount' 't-foe'; Assert-RecoveryLanding $Run 'blow' 'rider' $false
    Assert-RecoveryDeath $Run 'blow-second' 'secondMount' 't-foe'; Assert-RecoveryDeath $Run 'blow-owner' 'ownerMount' 't-foe'
    foreach ($unit in 'riderMount','secondMount','ownerMount') { Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' $unit) "$unit after the fight" }
}
Case 'the camp is one full rest of the party' { [void](Assert-RecoveryRest $Run 'camp' @('riderMount','secondMount','ownerMount')) }
Case 'the stock Dog comes back and is ridden' {
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'secondMount').blueprint '918939943bf32ba4a95470ea696c2ba5' 'the stock control'
    Assert-RecoveryBack $Run 'camp' 'secondMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'secondMount'; Assert-RecoveryRidden $Run 'dog-up' 'dog-ride' 'dog-off' 'second'
}
Case 'the chosen Horse comes back as it was' {
    $was = Get-RecoverySeen $Run 'alive' 'riderMount'
    Assert-KmcPlanEqual $was.blueprint '4016c7db400ab721ff125aef9e65e202' 'the chosen Horse'; Assert-KmcPlanEqual $was.customName 'Bramble' 'its name'
    Assert-RecoveryBack $Run 'camp' 'riderMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'riderMount'
}
Case 'the Horse of the earlier save comes back as it was' {
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'ownerMount').blueprint '4016c7db400ab721ff125aef9e65e202' 'the saved Horse'
    Assert-RecoveryBack $Run 'camp' 'ownerMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'ownerMount'
}
Case 'the chosen Horse is ridden, fights and is left again' {
    Assert-RecoveryRidden $Run 'horse-up' 'horse-ride' 'horse-off' 'rider'; Assert-RecoveryFought $Run 'hit' 'rider' 't-next'
    foreach ($unit in 'riderMount','secondMount','ownerMount') { Assert-RecoveryAlive $Run (Get-RecoverySeen $Run 'end' $unit) $unit "$unit at the end" }
}
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
