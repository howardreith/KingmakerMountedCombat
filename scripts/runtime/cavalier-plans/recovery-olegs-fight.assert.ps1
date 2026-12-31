param($Run)
# Companion recovery (scripts/runtime/Assert-CompanionRecovery.ps1): a fight in the wild, and the rest scene at Oleg's.
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
Case "the three companions die by the hostile's blows, two under their riders" {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    Assert-RecoveryRiddenDeath $Run 'mount' 'blow' 'riderMount' 't-foe' 'dog-up'; Assert-RecoveryRiddenDeath $Run 'mount-second' 'blow-second' 'secondMount' 't-foe' 'stock-up'; Assert-RecoveryDeath $Run 'blow-owner' 'ownerMount' 't-foe'
}
Case "they still lie dead after the journey to Oleg's" { foreach ($unit in 'riderMount','secondMount','ownerMount') { foreach ($look in 'lying','arrived') { Assert-RecoveryLying (Get-RecoverySeen $Run $look $unit) "$unit ($look)" }; Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'alive' $unit) (Get-RecoverySeen $Run 'arrived' $unit) "$unit (arrived)" } }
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
