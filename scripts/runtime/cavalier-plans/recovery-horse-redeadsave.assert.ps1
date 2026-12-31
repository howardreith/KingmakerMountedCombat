param($Run)
# Companion recovery and progression over two restarts: the saved Cavalier of recovery-horse-deadsave retrained to a Gendarme (CompanionRecoverySave.ps1 holds the pair against
# that save, and reads the run that loads this one).
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
Case 'the run begins with the saved rider and the saved Horse, which lies finally dead until the retraining' {
    $then = Get-RecoveryBefore $Run 'gendarme'; Assert-RecoveryPolicy $Run 'settings' $true $false
    foreach ($look in 'loaded','later') { $lies = Get-RecoverySeen $then $look 'riderMount'; Assert-RecoveryLying $lies "The Horse of the save ($look)"; Assert-KmcPlanEqual $lies.id $then.units.riderMount.id "the Horse of the save ($look)" }
    # Neither the load nor the time before the retraining brought it back.
    foreach ($row in Select-RecoveryRows (Get-RecoveryLog $Run) 'life' '') { if ([string](Get-KmcPlanField $row 'id') -ceq [string]$then.units.riderMount.id) { throw "The dead Horse of the save became $($row.state) in $($row.step)." } }
    Assert-RecoveryOnlyRetrained $Run 'gendarme' 'rider'
    Assert-RecoverySameAnimal (Get-RecoverySeen $then 'loaded' 'riderMount') (Get-RecoverySeen $then 'later' 'riderMount') 'The Horse of the save'
}
Case 'the retrained Gendarme has a new Horse of rank 3, level 3 and 5,000 experience' {
    Assert-RecoveryRetrained $Run (Get-KmcPlanRow $Run 'gendarme').result 'rider' 'The retraining'
    Assert-RecoveryAlive $Run (Get-RecoverySeen $Run 'settled' 'riderMount') 'riderMount' 'The new Horse'
    Assert-RecoveryAlive $Run (Get-RecoverySeen $Run 'retrained' 'riderMount') 'riderMount' 'The new Horse at once' -New
    Assert-RecoveryRegraded $Run @('loaded','later') @('retrained','settled') 'save'
}
Case 'the save holds the new Horse alive' { $life = Get-RecoveryLife (Get-KmcPlanRow $Run 'save').result.lives 'riderMount' 'The save'; Assert-RecoveryAlive $Run $life 'riderMount' 'The saved companion'; Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'settled' 'riderMount') $life 'The saved companion' }
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
