param($Run)
Case 'Q11.mark each rider pays for a distinct Challenge on the one persistent enemy' {
    foreach ($who in 'rider','second') {
        $step = 'paid-' + $who
        Assert-KmcPaidCommand $Run $step $who
        $before = Get-KmcPlanPool (Get-KmcPlanState $Run $step $who -Before) 'CavalierChallengeResource'
        $after = Get-KmcPlanPool (Get-KmcPlanState $Run $step $who) 'CavalierChallengeResource'
        $saved = @((Get-KmcPlanRow $Run 'save').result.atSave.holders | Where-Object { $_.id -ceq $Run.units.$who.id })
        if ($saved.Count -ne 1 -or $before -ne $saved[0].pool.resourceMax -or $before -ne 1 + $after -or
            $after -ne $saved[0].pool.resourceLeft) { throw "The paid use was not carried to the write for $who." }
    }
}
Case 'Q02.twenty a mounted level 20 rider saves with the same animal' {
    Assert-KmcPlanEqual $Run.actors.rider.sheet.level 20 'rider level'
    $pair = (Get-KmcPlanRow $Run 'save').result.atSave.pairs
    if ($pair.Count -ne 1 -or $pair[0].rider -cne $Run.units.rider.id -or $pair[0].mount -cne $Run.units.riderMount.id) { throw 'The save lost its level 20 pair.' }
}
