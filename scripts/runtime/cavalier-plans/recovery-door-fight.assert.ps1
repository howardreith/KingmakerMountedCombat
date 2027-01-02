param($Run)
# Companion recovery: the setting with Death's Door, and the second death that is final.
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
$both = @('riderMount','secondMount')
Case "both companions die by the hostile's blows and not for good" {
    Assert-RecoveryPolicy $Run 'settings' $true $true
    Assert-RecoveryDeath $Run 'blow' 'riderMount' 't-foe' $false; Assert-RecoveryLanding $Run 'blow' 'rider' $true; Assert-RecoveryDeath $Run 'blow-second' 'secondMount' 't-foe' $false
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'riderMount').blueprint '4016c7db400ab721ff125aef9e65e202' 'the chosen Horse'; Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'secondMount').blueprint '918939943bf32ba4a95470ea696c2ba5' 'the stock control'
}
Case "both are up after the fight, at Death's Door" {
    foreach ($unit in $both) {
        $is = Get-RecoverySeen $Run 'risen' $unit; if ($is.conscious -ne $true -or $is.dead -ne $false -or $is.finallyDead -ne $false -or $is.deathDoor -ne $true) { throw "$unit after the fight is $($is.life), at Death's Door: $($is.deathDoor)." }
        Assert-RecoveryUpAfter $Run $(if ($unit -ceq 'riderMount') { 'blow' } else { 'blow-second' }) $unit
        Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'alive' $unit) $is "$unit after the fight"
    }
}
Case "the second fight's blows are final" {
    foreach ($one in @('dies','riderMount'), @('dies-second','secondMount')) { Assert-RecoveryDeath $Run $one[0] $one[1] 't-last'; Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' $one[1]) "$($one[1]) before the rest" }
}
Case 'the camp is one full rest of the party' { [void](Assert-RecoveryRest $Run 'camp' $both) }
Case 'the camp brings both back as they were' { foreach ($unit in $both) { Assert-RecoveryBack $Run 'camp' $unit; Assert-RecoveryAsBefore $Run 'alive' 'woke' $unit } }
Case 'the Horse is ridden and left again' { Assert-RecoveryRidden $Run 'horse-up' 'horse-ride' 'horse-off' 'rider'; Assert-RecoveryAlive $Run (Get-RecoverySeen $Run 'end' 'riderMount') 'riderMount' 'The Horse at the end' }
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
