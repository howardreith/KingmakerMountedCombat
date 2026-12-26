param($Run)
# The native range test measures to the receiving body's edge at cast time.
Case 'Q06 Lion''s Call reaches the visible ally just inside 60 feet and leaves the visible ally just outside untouched' {
    $sheet = $Run.actors.rider.sheet
    Assert-KmcPlanEqual ($sheet.orders -join ',') 'Lion' 'order'
    Assert-KmcPlanEqual @($sheet.archetypes).Count 0 'base class'
    Assert-KmcPlanEqual $sheet.level 3 'level'
    $row = Get-KmcPlanRow $Run 'call'
    $act = @(Get-KmcPlanEvents $Run 'call' 'command' @{ unit='rider'; phase='act' })
    Assert-KmcPlanEqual $act.Count 1 'calls'
    Assert-KmcPlanEqual $act[0].action 'Standard' 'action'
    Assert-KmcPlanEqual $act[0].command $row.result.command 'call command'
    Assert-KmcPlanEqual (Get-KmcPlanField $act[0] 'turn') $null 'real time'
    Assert-KmcPlanEqual (Get-KmcPlanState $Run 'call' 'rider' -Before).combat $true 'combat'
    Assert-KmcPlanEqual (Get-KmcPlanState $Run 'call' 'rider' -Before).actions[0] 0 'ready for call'
    Assert-KmcPlanPaid $Run $act[0] 0 'call'
    $buff = 'CavalierLionCallBuff'
    $given = @(Assert-KmcPlanReached $Run 'call' $buff 60 18 @('rider','main'))
    foreach ($unit in 'main','owner') {
        $inside = $unit -ceq 'main'
        $seen = @($row.result.field | Where-Object { $_[0] -ceq $unit })
        if ($seen.Count -ne 1 -or @($seen[0]).Count -ne 6) { throw "Missing field sample of $unit." }
        $sample = $seen[0]
        foreach ($i in 3,4,5) { Assert-KmcPlanEqual $sample[$i] $true "$unit in sight, allied and conscious" }
        Assert-KmcPlanEqual $sample[2] 0.5 "$unit body radius"
        if (!(Test-KmcPlanNumber $sample[1])) { throw "Missing distance of $unit." }
        $margin = ([double]$sample[1] - [double]$sample[2] - 60 * 0.3048) * $(if ($inside) { -1 } else { 1 })
        if (!($margin -ge 0.04 -and $margin -le 0.38)) { throw "Wrong side or too far from the 60 foot edge for $unit." }
        $before = Get-KmcPlanState $Run 'before' $unit
        $after = Get-KmcPlanState $Run 'after' $unit
        $origin = (Get-KmcPlanState $Run 'call' 'rider' -Before).at
        $horizontal = [Math]::Pow($origin[0] - $before.at[0],2) + [Math]::Pow($origin[2] - $before.at[2],2)
        $space = $horizontal + [Math]::Pow($origin[1] - $before.at[1],2)
        if ([Math]::Abs([Math]::Sqrt($horizontal) - $sample[1]) -gt 0.06 -and [Math]::Abs([Math]::Sqrt($space) - $sample[1]) -gt 0.06) {
            throw "The recorded position of $unit does not support the distance at cast time."
        }
        Assert-KmcPlanEqual @(Get-KmcPlanBuffs $before $buff).Count 0 "$unit before"
        Assert-KmcPlanEqual @(Get-KmcPlanBuffs $after $buff 'rider').Count ([int]$inside) "$unit after"
        Assert-KmcPlanEqual ($after.stats.AdditionalAttackBonus - $before.stats.AdditionalAttackBonus) ([int]$inside) "$unit attack bonus"
        if ($inside) { Assert-KmcPlanRunning $after @($given | Where-Object unit -ceq $unit)[0] 'inside call' }
    }
}
