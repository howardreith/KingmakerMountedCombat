param($Run)
# Companion recovery (scripts/runtime/Assert-CompanionRecovery.ps1): the Riding Dog and the stock Dog in one camp.
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
Case "both companions die by the hostile's blows and the thrown rider lands safely" {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    Assert-RecoveryDeath $Run 'blow' 'riderMount' 't-foe'; Assert-RecoveryLanding $Run 'blow' 'rider' $true; Assert-RecoveryDeath $Run 'blow-second' 'secondMount' 't-foe'
    foreach ($unit in 'riderMount','secondMount') { Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' $unit) "$unit after the fight" }
}
Case 'the camp is one full rest of the party' { [void](Assert-RecoveryRest $Run 'camp' @('riderMount','secondMount')) }
Case 'the stock Dog comes back and is ridden' {
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'secondMount').blueprint '918939943bf32ba4a95470ea696c2ba5' 'the stock control'
    Assert-RecoveryBack $Run 'camp' 'secondMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'secondMount'; Assert-RecoveryRidden $Run 'stock-up' 'stock-ride' 'stock-off' 'second'
}
Case 'the Riding Dog comes back as it was' {
    $was = Get-RecoverySeen $Run 'alive' 'riderMount'
    Assert-KmcPlanEqual $was.blueprint 'b7a14f25d3c94e0d8e6f1a2c5d90e431' 'the Riding Dog'; Assert-KmcPlanEqual $was.customName 'Bramble' 'its name'
    Assert-RecoveryBack $Run 'camp' 'riderMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'riderMount'
}
Case 'the Riding Dog is ridden, fights and is left again' {
    Assert-RecoveryRidden $Run 'dog-up' 'dog-ride' 'dog-off' 'rider'; Assert-RecoveryFought $Run 'hit' 'rider' 't-next'
    foreach ($unit in 'riderMount','secondMount') { Assert-RecoveryAlive $Run (Get-RecoverySeen $Run 'end' $unit) $unit "$unit at the end" }
}
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
