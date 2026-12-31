param($Run)
# Companion recovery: what a dead companion can and cannot do, a camp that is closed again, and the next fight, in turns.
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
. (Join-Path $PSScriptRoot '../Assert-ChosenCompanion.ps1'); . (Join-Path $PSScriptRoot '../TurnWalkChecks.ps1')
$both = @('riderMount','secondMount')
Case "both companions die by the hostile's blows under their riders" {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'riderMount').blueprint '4016c7db400ab721ff125aef9e65e202' 'the Horse'; Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'secondMount').blueprint 'b7a14f25d3c94e0d8e6f1a2c5d90e431' 'the Riding Dog'
    foreach ($one in @('blow','riderMount'), @('blow-second','secondMount')) { Assert-RecoveryDeath $Run $one[0] $one[1] 't-foe'; Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' $one[1]) "$($one[1]) after the fight" }
}
Case 'each death ends its pair once, and a dead companion is not mounted' {
    Assert-RecoveryRiddenDeath $Run 'mount' 'blow' 'riderMount' 't-foe' 'horse-up'; Assert-RecoveryRiddenDeath $Run 'mount-second' 'blow-second' 'secondMount' 't-foe' 'dog-up'
    Assert-RecoveryNotRidden $Run 'refused' 'riderMount' 'lying' 'asked'; Assert-RecoveryNotRidden $Run 'refused-second' 'secondMount' 'lying' 'asked'
}
Case 'a camp whose window is closed again brings nobody back' { Assert-RecoveryClosedCamp $Run 'closed' $both; foreach ($unit in $both) { Assert-RecoveryLying (Get-RecoverySeen $Run 'still' $unit) "$unit after the closed camp" } }
Case 'the camp is one full rest of the party' { [void](Assert-RecoveryRest $Run 'camp' $both) }
Case 'both come back as they were' { foreach ($unit in $both) { Assert-RecoveryBack $Run 'camp' $unit; Assert-RecoveryAsBefore $Run 'alive' 'woke' $unit } }
Case "the Horse's pair has its one turn a round and pays for a ride and both their attacks" {
    Assert-RecoveryTurnOrder $Run 'horse-foe' 'horse-clear' 'rider' 3
    [void](Assert-TurnWalk 'horse-ride' 3); Assert-RecoveryRideCost $Run 'horse-ride' 'rider'; Assert-RecoveryTurnSpent $Run 'horse-turn' 'horse-done' 'rider'; Assert-ChosenPaidAttack $Run 'horse-hit' 'rider' 't-horse'; Assert-RecoveryAttackCost $Run 'horse-hit' 'horse-own' 'horse-stop' 'horse-last' 'rider' 't-horse'; Assert-RecoveryTurnSpent $Run 'horse-again' 'horse-last' 'rider'; Assert-RecoveryTurnSpent $Run 'horse-third' '' 'rider'
    if ((Assert-RecoveryOwnTurn $Run 'horse-ride' 'rider') -eq (Assert-RecoveryOwnTurn $Run 'horse-hit' 'rider')) { throw 'The ride and the attack were in one turn.' }
}
Case "the Riding Dog's pair has its one turn a round and pays for both their attacks" { Assert-RecoveryTurnOrder $Run 'dog-foe' 'dog-clear' 'second' 3; Assert-ChosenPaidAttack $Run 'dog-hit' 'second' 't-dog'; Assert-RecoveryAttackCost $Run 'dog-hit' 'dog-own' 'dog-stop' 'dog-done' 'second' 't-dog'; Assert-RecoveryTurnSpent $Run 'dog-turn' 'dog-done' 'second'; Assert-RecoveryTurnSpent $Run 'dog-again' 'dog-last' 'second'; Assert-RecoveryTurnSpent $Run 'dog-third' '' 'second' }
Case 'both are alive and on their own feet at the end' {
    foreach ($off in 'horse-off','dog-off') { if ((Get-KmcPlanRow $Run $off).result.dismounted -ne $true) { throw "Nobody got off in $off." } }
    foreach ($unit in $both) { $is = Get-RecoverySeen $Run 'end' $unit; Assert-RecoveryAlive $Run $is $unit "$unit at the end"; Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'alive' $unit) $is "$unit at the end" }
}
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
