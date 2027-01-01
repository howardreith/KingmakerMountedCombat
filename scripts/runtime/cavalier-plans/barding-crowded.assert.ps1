param($Run)
# The fight of barding-fought among ten more enemies. First that they were there; then the same questions.
. (Join-Path $PSScriptRoot '../BardingWindows.ps1')
Case 'ten more enemies fought in every measured window and left with it' {
    foreach ($n in 1..3) { foreach ($how in 'plain','drawn') {
        $r = Bard "fight-$how-$n"; $c = Get-KmcPlanField $r 'crowd'; if ($null -eq $c -or $c.count -ne 10 -or $c.fighting -ne 10) { throw "fight-$how-$n had no ten more enemies in the fight to its end." }
        if ($c.struck -lt 5) { throw "In fight-$how-$n only $($c.struck) of them struck." }; if ((Get-KmcPlanField $r 'gone') -ne $true) { throw "Somebody of the crowd stayed after fight-$how-$n." }
    } }
}
. (Join-Path $PSScriptRoot 'barding-fought.assert.ps1') $Run
