param($Run)
# What the repair of rides in turns must leave alone (docs/TURN-WALK-HOOK.md): one ground order each, on foot and mounted, in real time and in turns, and
# the refusal once the mount's movement is spent. standard, move and swift are what the game's own cooldowns say.
function Get-Way([string]$Step, [string]$Unit) {
    $from = Get-KmcPlanState $Run $Step $Unit -Before; $to = Get-KmcPlanState $Run $Step $Unit
    return [pscustomobject]@{ from = $from; to = $to; length = [Math]::Sqrt([Math]::Pow([double]$to.at[0] - [double]$from.at[0], 2) + [Math]::Pow([double]$to.at[2] - [double]$from.at[2], 2)) }
}
# One order, carried out by one completed move of this unit and by nobody else's.
function Assert-OneMove([string]$Step, [string]$Unit, [double]$Least, [switch]$Clipped) {
    $row = Get-KmcPlanRow $Run $Step; $way = Get-Way $Step $Unit
    if ([int]$row.result.orders -ne 1 -or $way.length -lt $Least) { throw "In $Step the $Unit covered $([Math]::Round($way.length, 2)) m, not $Least, after $($row.result.orders) order(s)." }
    $moves = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' -and [string]$_.type -ceq 'UnitMoveTo' })
    $ends = @($moves | Where-Object { [string]$_.phase -ceq 'end' -and ($Clipped -or [string]$_.result -ceq 'Success') })
    if ($ends.Count -ne 1 -or @($moves | ForEach-Object { $_.command } | Select-Object -Unique).Count -ne 1 -or @($moves | Where-Object { [string]$_.unit -cne $Unit }).Count) {
        throw "$Step shows no single completed move of the ${Unit}: $(@($moves | ForEach-Object { "$($_.unit) $($_.phase) $($_.result)" }) -join ', ')." }
    return $way
}
function Assert-Turns([string]$Step, [bool]$Turns) {
    foreach ($e in @($Run.events | Where-Object { [string]$_.step -ceq $Step })) { $t = Get-KmcPlanField $e 'turn'; if (($null -ne $t) -ne $Turns) { throw "$Step was $(if ($Turns) { 'not ' })in turns." } }
}
Case 'a rider on foot in real time' {
    foreach ($step in 'foot-1','foot-2') { [void](Assert-OneMove $step 'rider' 1.5); Assert-Turns $step $false } # a step on foot holds no state of the Horse; that it got no order is in Assert-OneMove
}
Case 'a ride in real time' {
    $seen = @((Get-KmcPlanRow $Run 'seen').result.seat); if ($seen.Count -ne 1 -or $seen[0].mounted -ne $true -or $seen[0].companion.species -cne 'Horse') { throw 'The rider does not sit on the Horse.' }
    foreach ($step in 'real-1','real-2') { [void](Assert-OneMove $step 'riderMount' 3); Assert-Turns $step $false; if ((Get-Way $step 'rider').length -lt 3) { throw "In $step the rider stayed behind." } }
}
Case 'a rider on foot in turns' {
    # He got off beside the Horse, so the way is 1.8 or 2.5 m long: what counts is that he stands where he was sent.
    $way = Assert-OneMove 'foot-3' 'rider' 1.5; Assert-Turns 'foot-3' $true; $gap = [double](Get-KmcPlanRow $Run 'foot-3').result.gap
    if ($gap -gt 0.1) { throw "foot-3 ended $([Math]::Round($gap, 2)) m from the ordered point." }
    if ([double]$way.to.actions[1] -le [double]$way.from.actions[1] -or [double]$way.to.actions[0] -gt [double]$way.from.actions[0]) { throw "foot-3 cost $($way.from.actions -join '/') to $($way.to.actions -join '/'), not one move action." }
}
Case 'a ride once the movement is spent' {
    # After its full attack the Horse has one step left (TurnController.FiveFootStep, 2.286 m); the order asks for more and ends where the step does.
    $step = Assert-OneMove 'step-1' 'riderMount' 2 -Clipped; Assert-Turns 'step-1' $true
    if ([double]$step.from.actions[1] -lt 3 -or $step.length -gt 2.4) { throw "The step was $([Math]::Round($step.length, 2)) m from $($step.from.actions -join '/')." }
    $spent = Get-KmcPlanRow $Run 'spent-1'
    if ($spent.result.acted -ne $false -or [int]$spent.result.orders -ne 1 -or [string]$spent.result.said -cne 'The mount has no movement available in this paired activation.') { throw "The spent mount was not refused for its movement: $($spent.result.said)" }
    foreach ($unit in 'rider','riderMount') {
        $way = Get-Way 'spent-1' $unit
        if ($way.length -gt 0.05 -or (@($way.from.actions)[0..2] -join '/') -cne (@($way.to.actions)[0..2] -join '/')) { throw "The refused order moved the $unit $([Math]::Round($way.length, 2)) m or cost it something: $($way.from.actions -join '/') to $($way.to.actions -join '/')." }
    }
    if (@($Run.events | Where-Object { [string]$_.step -ceq 'spent-1' -and [string]$_.k -ceq 'command' }).Count) { throw 'The refused order still started a command.' }
    # The next turn has its movement again, and no more than its own.
    $next = Assert-OneMove 'fresh-2' 'riderMount' 3; Assert-Turns 'fresh-2' $true
    if ([double]$next.from.actions[1] -ne 0 -or [double]$next.to.actions[1] -le 0 -or [double]$next.to.actions[0] -gt [double]$next.from.actions[0]) { throw "The next turn's ride cost $($next.from.actions -join '/') to $($next.to.actions -join '/')." }
}
if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0) { throw 'The pair did not dismount at the end.' }
