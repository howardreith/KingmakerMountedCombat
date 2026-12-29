param($Run)
# A thing clicked during a mounted charge (docs/MOUNTED-INTERACTIONS.md). The generic reader has already held the charge itself: one admission, its
# charged strike and the mount's own. What the pair does with the click is held here.
$row = Get-KmcPlanRow $Run 'charge-use'; $during = $row.result.during
$order = [int]$row.result.order; $also = [int]$row.result.alsoOrder
foreach ($part in 'from','click','waited','early','given','uses','settled') { if ($null -eq $during.PSObject.Properties[$part]) { throw "The charge does not show '$part' of the click during its ride." } }
$click = $during.click; $given = $during.given; $settled = $during.settled
function Assert-Is($Value, [string]$Name, $Expected, [string]$What) { $have = Get-KmcPlanField $Value $Name; if ($null -eq $have -or $have.GetType() -ne $Expected.GetType() -and -not ($Expected -is [int] -and (Test-KmcPlanInteger $have)) -or $have -cne $Expected) { throw "$What ($Name is '$have')." } }
function Get-Flat($A, $B) { return [Math]::Sqrt([Math]::Pow([double]$A[0] - [double]$B[0], 2) + [Math]::Pow([double]$A[2] - [double]$B[2], 2)) }
$commands = @($Run.events | Where-Object { [string]$_.k -ceq 'command' })
$orders = @($commands | Where-Object { [string]$_.type -cmatch 'Interact|Loot' })
Case 'the click leaves the charge alone: one ride, paid once, and both strikes' {
    foreach ($flag in 'charging','moving','clicked','underWay') { Assert-Is $click $flag $true 'The bag was not clicked during the ride, or the click ended the charge' }
    if ([double]$click.ridden -lt 1 -or [int]$click.order -ne $order -or [int]$click.frame -lt [int]$row.f) { throw 'The bag was not clicked during this ride.' }
    Assert-Is $click 'struck' $false 'The click came after the strike'; Assert-Is $click 'uses' 0 'The bag was used at the click'
    Assert-Is $click 'waits' $true 'The click did not wait for the charge'; Assert-Is $click 'feedback' 'The pair does this after the charge.' 'The player was told something else'
    if ([int]$during.waited -lt 1 -or [int]$during.early -ne 0) { throw 'The bag was used before the charge was over.' }
    Assert-Is $given 'underWay' $false 'The order was given during the charge'; Assert-Is $given 'finished' $true 'The order was given during the charge'
    Assert-Is $given 'struck' $true 'The order was given before the strike'; Assert-Is $given 'mountStriking' $false 'The order was given before the mount had struck'
    if ([int]$given.frame -gt [int]$settled.frame) { throw 'The order was given after the end of the step.' }
    $begun = @($commands | Where-Object { [int]$_.command -eq [int]$row.result.command -and $_.phase -ceq 'act' })
    if ($begun.Count -ne 1 -or [int]$click.frame -lt [int]$begun[0].f) { throw 'The click came before the charge had begun.' }
    $strike = Get-KmcPlanStrike $Run 'charge-use'
    if ([int]$strike.attack.f -le [int]$click.frame) { throw 'The strike came before the click.' }
    foreach ($id in $order, $also) {
        $act = @($commands | Where-Object { [int]$_.command -eq $id -and $_.phase -ceq 'act' }); $end = @($commands | Where-Object { [int]$_.command -eq $id -and $_.phase -ceq 'end' })
        if ($act.Count -ne 1 -or $end.Count -ne 1 -or [int]$act[0].f -le [int]$click.frame -or [int]$end[0].f -gt [int]$given.frame) { throw "The order was not kept until strike $id was over." }
    }
    # The ability paid the one Standard action; the strike shows what time has left of it, and nobody owes a Move action.
    Assert-KmcPlanEqual $row.result.admissions 1 'charge-use admissions'; [void](Assert-KmcPlanChargePaid $Run 'charge-use')
    Assert-KmcPlanMountPaid $Run 'charge-use' $strike.attack
    # The mount's own blow in its order: begun, struck, done, ended.
    $blow = @(@($commands | Where-Object { [int]$_.command -eq $also }) + @(Get-KmcPlanEvents $Run 'charge-use' 'attack' @{ by = 'riderMount' }) | Sort-Object n | ForEach-Object { if ($_.k -ceq 'attack') { 'attack' } else { [string]$_.phase } })
    if (($blow -join ',') -cne 'start,attack,act,end') { throw "The mount's blow ran $($blow -join ', ')." }
}
Case 'after the strikes the mount goes back to the bag and the rider uses it once' {
    $ids = @($orders | ForEach-Object { [int]$_.command } | Sort-Object -Unique); $uses = @($during.uses)
    if ($ids.Count -ne 1 -or $uses.Count -ne 1) { throw "One click made $($ids.Count) order(s) and $($uses.Count) use(s)." }
    if ((@($orders | ForEach-Object { "$($_.step) $($_.unit) $($_.type) $($_.phase) $($_.result)" }) -join ',') -cne 'charge-use rider UnitInteractWithObject start None,charge-use rider UnitInteractWithObject act Success,charge-use rider UnitInteractWithObject end Success') { throw 'The order of the click did not run once, by the rider, to its end.' }
    # By the trace's own sequence, also within one frame: the frame in which the plan engine saw the order given may be a later one.
    foreach ($id in $order, $also) { $end = @($commands | Where-Object { [int]$_.command -eq $id -and $_.phase -ceq 'end' }); if ($end.Count -ne 1 -or [int]$orders[0].n -le [int]$end[0].n) { throw "The order of the click began before strike $id had ended." } }
    if ([int]$settled.frame -lt [int]$orders[-1].f) { throw 'The last look came before the use had ended.' }
    $use = $uses[0]
    if ([string]$use.by -cne 'rider' -or [string]$use.what -cne 'used' -or [int]$use.order -ne $ids[0] -or [int]$use.frame -ne [int]$orders[1].f) { throw "The bag was $($use.what) by $($use.by) in frame $($use.frame), by order $($use.order)." }
    if ($use.mounted -ne $true -or $use.riderWalks -ne $false -or [double]$use.seat -gt 0.75 -or $use.inReach -ne $true) { throw 'The rider was not carried into reach of the bag.' }
    # From where it stood at the strike back to the bag: nearer to where the ride began by more than a metre, and beside the bag.
    $at = (Get-KmcPlanStrike $Run 'charge-use').attack.standing.riderMount; $stood = @([double]$at[0], 0.0, [double]$at[1])
    if ((Get-Flat $stood $during.from) - (Get-Flat $use.mover $during.from) -lt 1 -or (Get-Flat $use.mover $row.result.bag.at) -gt [double]$use.radius + 1) { throw 'The mount did not go back to the bag.' }
    # The charge, its strike, the mount's and the use: nobody of the pair did anything else, walks and opportunities apart.
    $acts = @($commands | Where-Object { $_.step -ceq 'charge-use' -and $_.phase -ceq 'act' -and [string]$_.unit -cin 'rider','riderMount' -and [string]$_.type -cnotin 'UnitMoveTo','UnitAttackOfOpportunity' } | ForEach-Object { [int]$_.command } | Sort-Object)
    if (($acts -join ',') -cne (@([int]$row.result.command, $order, $also, $ids[0] | Sort-Object) -join ',')) { throw "The pair did more than the charge and the one use: $($acts -join ',')." }
    Assert-Is $settled 'owned' $false 'The charge still owned the pair at the end'; Assert-Is $settled 'waits' $false 'An order still waited at the end'
    Assert-Is $settled 'uses' 1 'The bag was used again'; Assert-Is $settled 'shown' 1 'The loot event did not come once'; Assert-Is $settled 'idle' $true 'Something was left to do'
    foreach ($flag in 'removed','mounted') { Assert-Is $row.result.bag $flag $true 'The bag stayed, or the rider did not' }
}
