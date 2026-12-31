param($Run)
# Companion recovery over a restart (scripts/runtime/CompanionRecoverySave.ps1 reads the save step itself and the runs that load it).
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
Case "the companion dies by the hostile's blow under its rider" {
    Assert-RecoveryPolicy $Run 'settings' $true $false; Assert-RecoveryRiddenDeath $Run 'mount' 'blow' 'riderMount' 't-foe'
    $was = Get-RecoverySeen $Run 'alive' 'riderMount'; Assert-KmcPlanEqual $was.blueprint '4016c7db400ab721ff125aef9e65e202' 'the companion'; Assert-KmcPlanEqual $was.customName 'Bramble' 'its name'
    Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' 'riderMount') 'riderMount after the fight'; Assert-RecoverySameAnimal $was (Get-RecoverySeen $Run 'lying' 'riderMount') 'riderMount after the fight'
}
Case 'the camp brings it back as it was' { Assert-RecoveryBack $Run 'camp' 'riderMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'riderMount' }
Case 'the save holds it alive' { $life = Get-RecoveryLife (Get-KmcPlanRow $Run 'save').result.lives 'riderMount' 'The save'; Assert-RecoveryAlive $Run $life 'riderMount' 'The saved companion'; Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'woke' 'riderMount') $life 'The saved companion' }
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
