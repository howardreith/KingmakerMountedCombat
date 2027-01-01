param($Run)
# Companion recovery (scripts/runtime/Assert-CompanionRecovery.ps1): the rest scene at Oleg's.
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
Case 'the three companions die for good' {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    foreach ($pair in @('dies','riderMount'), @('dies-second','secondMount'), @('dies-owner','ownerMount')) { Assert-RecoveryDeath $Run $pair[0] $pair[1] ''; Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' $pair[1]) "$($pair[1]) before the rest" }
}
Case "the scene at Oleg's is one full rest of the party" { [void](Assert-RecoveryRest $Run 'camp' @('riderMount','secondMount','ownerMount')); Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'camp').result.at 'olegs' 'the place' }
Case 'the stock Dog comes back and is ridden' {
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'secondMount').blueprint '918939943bf32ba4a95470ea696c2ba5' 'the stock control'
    Assert-RecoveryBack $Run 'camp' 'secondMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'secondMount'; Assert-RecoveryRidden $Run 'stock-up' 'stock-ride' 'stock-off' 'second'
}
Case 'the Riding Dog comes back as it was and is ridden' {
    $was = Get-RecoverySeen $Run 'alive' 'riderMount'
    Assert-KmcPlanEqual $was.blueprint 'b7a14f25d3c94e0d8e6f1a2c5d90e431' 'the Riding Dog'; Assert-KmcPlanEqual $was.customName 'Bramble' 'its name'
    Assert-RecoveryBack $Run 'camp' 'riderMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'riderMount'; Assert-RecoveryRidden $Run 'dog-up' 'dog-ride' 'dog-off' 'rider'
}
Case 'the Horse of the earlier save comes back as it was' {
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'ownerMount').blueprint '4016c7db400ab721ff125aef9e65e202' 'the saved Horse'
    Assert-RecoveryBack $Run 'camp' 'ownerMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'ownerMount'
}
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
