param($Run)
# Companion recovery: whom the game's own Raise Dead and Resurrection would take. Their target rule asks for a member of the party, and the game counts no
# companion among them, a stock one as little as Mounted Combat's own. So a rest is the only way back for a companion that is finally dead.
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
Case 'both companions die for good' {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    foreach ($one in @('dies','riderMount','4016c7db400ab721ff125aef9e65e202'), @('dies-second','secondMount','918939943bf32ba4a95470ea696c2ba5')) {
        Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' $one[1]).blueprint $one[2] $one[1]; Assert-RecoveryDeath $Run $one[0] $one[1] ''
        foreach ($look in 'lying','asked') { Assert-RecoveryLying (Get-RecoverySeen $Run $look $one[1]) "$($one[1]) ($look)" }
    }
}
Case 'Raise Dead and Resurrection take the halfling and neither companion' {
    foreach ($step in 'raise-dead','resurrection') { if ((Get-KmcPlanRow $Run $step).result.injected -ne $true) { throw "$step was not given." } }
    foreach ($step in 'ask-raise','ask-resurrection') {
        Assert-RecoveryAsked $Run $step @('rider','second') @('riderMount','secondMount')
        $said = @((Get-KmcPlanRow $Run $step).result.targets | ForEach-Object { if (@($_).Count -ne 3 -or @($_)[2] -isnot [bool]) { throw "$step has no answer of the game." }; "$(@($_)[0])=$(@($_)[2])" }) -join ' '
        if ($said -cne 'rider=False second=True riderMount=False secondMount=False') { throw "${step}: $said." }
    }
}
Case 'the camp is one full rest of the party' { [void](Assert-RecoveryRest $Run 'camp' @('riderMount','secondMount')) }
Case 'the camp brings both back as they were' { foreach ($unit in 'riderMount','secondMount') { Assert-RecoveryBack $Run 'camp' $unit; Assert-RecoveryAsBefore $Run 'alive' 'woke' $unit } }
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
