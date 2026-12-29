param($Run)
# Companion recovery over a restart (scripts/runtime/CompanionRecoverySave.ps1 reads the save step itself and the runs that load it).
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
Case 'the companion lies finally dead' {
    Assert-RecoveryPolicy $Run 'settings' $true $false; Assert-RecoveryDeath $Run 'dies' 'riderMount' ''
    $was = Get-RecoverySeen $Run 'alive' 'riderMount'; Assert-KmcPlanEqual $was.blueprint 'b7a14f25d3c94e0d8e6f1a2c5d90e431' 'the companion'; Assert-KmcPlanEqual $was.customName 'Bramble' 'its name'
    Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' 'riderMount') 'riderMount before the save'; Assert-RecoverySameAnimal $was (Get-RecoverySeen $Run 'lying' 'riderMount') 'riderMount before the save'
}
Case 'the save holds it as it lies' { $life = Get-RecoveryLife (Get-KmcPlanRow $Run 'save').result.lives 'riderMount' 'The save'; Assert-RecoveryLying $life 'The saved companion'; Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'lying' 'riderMount') $life 'The saved companion' }
