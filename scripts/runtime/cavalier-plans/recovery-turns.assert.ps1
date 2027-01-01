param($Run)
# Companion recovery: two deaths in a fight in turns, one camp, and the next level of both riders.
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
$kinds = @{ rider = @('4016c7db400ab721ff125aef9e65e202','98e651899e6278d938de77af1d69bd32'); second = @('b7a14f25d3c94e0d8e6f1a2c5d90e431','e31d6f08a95c47b2b8c4f27a6d10e5c7') }
Case "both companions die for good in the hostile's own turns" {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    Assert-RecoveryDeath $Run 'blow' 'riderMount' 't-foe'; Assert-RecoveryLanding $Run 'blow' 'rider' $true; Assert-RecoveryDeath $Run 'blow-second' 'secondMount' 't-foe'
    foreach ($one in @('blow','riderMount'), @('blow-second','secondMount')) {
        $open = @($Run.events | Where-Object { [string]$_.k -ceq 'turn' -and $_.f -le (Get-KmcPlanRow $Run $one[0]).f }); if (-not $open.Count -or [string](Get-KmcPlanField $open[-1] 'unit') -cne 't-foe') { throw "$($one[0]) is no blow in the hostile's own turn." }
        Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' $one[1]) "$($one[1]) after the fight"
    }
}
Case 'the camp is one full rest of the party' { [void](Assert-RecoveryRest $Run 'camp' @('riderMount','secondMount')) }
foreach ($one in @('the Horse','rider','first'), @('the Riding Dog','second','other')) {
    Case "$($one[0]) comes back as it was and is ridden" {
        $pet = $one[1] + 'Mount'; Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' $pet).blueprint $kinds[$one[1]][0] $one[0]
        Assert-RecoveryBack $Run 'camp' $pet; Assert-RecoveryAsBefore $Run 'alive' 'woke' $pet; Assert-RecoveryRidden $Run "$($one[2])-up" "$($one[2])-ride" "$($one[2])-off" $one[1]
    }
}
Case 'both grow with their riders and are ridden again' {
    foreach ($one in @('rider','third'), @('second','last')) {
        $pet = $one[0] + 'Mount'; $was = Get-RecoverySeen $Run 'woke' $pet; $owner = Get-RecoverySeen $Run 'grown' $one[0]
        if (@($was.features) -clike ($kinds[$one[0]][1] + ':*')) { throw "$pet had the growth of rank 4 before its rider's level 4." }
        foreach ($look in 'grown','end') {
            $is = Get-RecoverySeen $Run $look $pet; Assert-RecoveryAlive $Run $is $pet "$pet ($look)"
            foreach ($field in 'id','blueprint','name','customName','master') { if ([string](Get-KmcPlanField $was $field) -cne [string](Get-KmcPlanField $is $field)) { throw "The level changed the $field of $pet ($look)." } }
            $rank = @($owner.features | Where-Object { [string]$_ -clike '1670990255e4fe948a863bafd5dbda5d:*' } | ForEach-Object { ([string]$_).Split(':')[1] }) -join '+'
            $now = "owner level $($owner.level), rank $rank, companion level $($is.level) with $($is.experience) experience"; if ($now -cne 'owner level 4, rank 4, companion level 4 with 9000 experience') { throw "$pet (${look}): $now." }
            if (@($is.features | Where-Object { [string]$_ -ceq ($kinds[$one[0]][1] + ':1') }).Count -ne 1) { throw "$pet ($look) has not its growth of rank 4." }
        }
        Assert-RecoveryRidden $Run "$($one[1])-up" "$($one[1])-ride" "$($one[1])-off" $one[0]
    }
}
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
