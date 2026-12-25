param($Run)
Case 'Q11.mark each rider pays one use for a Challenge before any fight' {
    foreach ($who in 'rider','second') {
        $step = 'paid-' + $who
        Assert-KmcPaidCommand $Run $step $who -Quiet
        $before = Get-KmcPlanPool (Get-KmcPlanState $Run $step $who -Before) 'CavalierChallengeResource'
        $after = Get-KmcPlanPool (Get-KmcPlanState $Run $step $who) 'CavalierChallengeResource'
        $saved = @((Get-KmcPlanRow $Run 'save').result.atSave.holders | Where-Object { $_.id -ceq $Run.units.$who.id })
        if ($saved.Count -ne 1 -or $before -ne $saved[0].pool.resourceMax -or $before -ne 1 + $after -or
            $after -ne $saved[0].pool.resourceLeft) { throw "The paid use was not carried to the write for $who." }
    }
}
Case 'Q11.mark the save at peace keeps both marks, their spent uses and the mounted pair' {
    $at = (Get-KmcPlanRow $Run 'save').result.atSave
    if ($at.inCombat -isnot [bool] -or $at.inCombat -or $at.markCount -ne 2) { throw 'The save was not made at peace with both marks.' }
    Assert-KmcPlanEqual $Run.actors.rider.sheet.level 20 'rider level'
    $pair = @($at.pairs)
    if ($pair.Count -ne 1 -or $pair[0].rider -cne $Run.units.rider.id -or $pair[0].mount -cne $Run.units.riderMount.id) { throw 'The save lost its level 20 pair.' }
}
