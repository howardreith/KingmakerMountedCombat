param($Run)
# Companion recovery and progression over a restart: the save of a Cavalier whom the game retrained to a Gendarme (CompanionRecoverySave.ps1 reads the run that loads it).
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
Case 'the retrained Gendarme has a new Horse of rank 3, level 3 and 5,000 experience' {
    $then = Get-RecoveryBefore $Run 'gendarme'; Assert-RecoveryAlive $then (Get-RecoverySeen $then 'alive' 'riderMount') 'riderMount' 'The Horse before the retraining'
    Assert-RecoveryOnlyRetrained $Run 'gendarme' 'rider'
    Assert-RecoveryRetrained $Run (Get-KmcPlanRow $Run 'gendarme').result 'rider' 'The retraining'
    Assert-RecoveryAlive $Run (Get-RecoverySeen $Run 'settled' 'riderMount') 'riderMount' 'The new Horse'
    Assert-RecoveryAlive $Run (Get-RecoverySeen $Run 'retrained' 'riderMount') 'riderMount' 'The new Horse at once' -New
    Assert-RecoveryRegraded $Run @('alive') @('retrained','settled') 'save'
}
Case 'the save holds the new Horse alive' { $life = Get-RecoveryLife (Get-KmcPlanRow $Run 'save').result.lives 'riderMount' 'The save'; Assert-RecoveryAlive $Run $life 'riderMount' 'The saved companion'; Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'settled' 'riderMount') $life 'The saved companion' }
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
