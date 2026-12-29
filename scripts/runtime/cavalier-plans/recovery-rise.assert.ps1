param($Run)
# Companion recovery (scripts/runtime/Assert-CompanionRecovery.ps1): the setting under which the dead get up after the fight.
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
Case "both companions die by the hostile's blows and not for good" {
    Assert-RecoveryPolicy $Run 'settings' $false $false
    Assert-RecoveryDeath $Run 'blow' 'riderMount' 't-foe' $false; Assert-RecoveryDeath $Run 'blow-second' 'secondMount' 't-foe' $false
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'riderMount').blueprint '4016c7db400ab721ff125aef9e65e202' 'the chosen Horse'
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'secondMount').blueprint '918939943bf32ba4a95470ea696c2ba5' 'the stock control'
}
Case 'both are up after the fight without a rest' { Assert-RecoveryRose $Run 'blow' 'risen' 'riderMount'; Assert-RecoveryRose $Run 'blow-second' 'risen' 'secondMount' }
Case 'the camp heals them and revives nobody' {
    [void](Assert-RecoveryRest $Run 'camp' @()); if (@((Get-KmcPlanRow $Run 'camp').result.resurrected).Count) { throw 'The camp revived somebody who was alive.' }
    foreach ($unit in 'riderMount','secondMount') { Assert-RecoveryAsBefore $Run 'alive' 'woke' $unit; Assert-KmcPlanEqual (Get-RecoverySeen $Run 'woke' $unit).damage 0 "the wounds of $unit" }
}
Case 'the Horse is ridden and left again' { Assert-RecoveryRidden $Run 'horse-up' 'horse-ride' 'horse-off' 'rider' }
