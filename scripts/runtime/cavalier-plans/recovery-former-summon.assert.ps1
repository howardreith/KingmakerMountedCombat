param($Run)
# Companion recovery: two animals whose owners lost them after their death, and a creature called up by a spell.
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
$both = @('riderMount','secondMount')
Case "the two companions die by the hostile's blows, the summoned creature by its wounds after the fight" {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'riderMount').blueprint '4016c7db400ab721ff125aef9e65e202' 'the chosen Horse'; Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'secondMount').blueprint '918939943bf32ba4a95470ea696c2ba5' 'the stock Dog'
    Assert-RecoveryRiddenDeath $Run 'mount' 'blow' 'riderMount' 't-foe'; Assert-RecoveryDeath $Run 'blow-second' 'secondMount' 't-foe'
    foreach ($unit in $both) { Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' $unit) "$unit after the fight" }
    Assert-RecoverySummoned $Run 'call' 'dies-called' 'camp' 's-called' 'owner'
}
Case 'both owners lose their dead animals, which stay where they lie' { foreach ($step in 'lose','lose-second') { $r = (Get-KmcPlanRow $Run $step).result; if (-not $r.released -or (Get-KmcPlanField $r 'stays') -ne $true) { throw "$step did not leave the dead animal in the world." } } }
Case 'the camp is one full rest of the party' { [void](Assert-RecoveryRest $Run 'camp' @()) }
Case "the rest treats the former Horse as the game's own former Dog" { Assert-RecoveryFormer $Run 'camp' 'without' 'woke' $both }
Case 'the rest does nothing for the summoned creature' { Assert-RecoverySummoned $Run 'call' 'dies-called' 'camp' 's-called' 'owner' }
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
