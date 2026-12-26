param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# A mounted pair rides by one ordinary ground order inside its own turn (cavalier-plans/turnwalk-horse.json, bearboar-elk-walks.json): on a
# fresh turn, on the turn after it, and after rider and mount have both attacked. No spell, no foreign mod's rule and no charge is involved.
# The mount's full attack takes its move action too; the game then leaves it one step (TurnController.FiveFootStep, 7.5 feet or 2.29 m), which costs nothing.
function Assert-TurnWalk([string]$Step, [double]$Least, [switch]$AfterFullAttack) {
    $row = Get-KmcPlanRow $Run $Step; $way = @{}
    foreach ($unit in 'rider','riderMount') {
        $from = Get-KmcPlanState $Run $Step $unit -Before; $to = Get-KmcPlanState $Run $Step $unit
        if ($from.combat -ne $true -or $to.life -cne 'Conscious') { throw "$Step does not show a living $unit in combat." }
        $way[$unit] = @{ from = $from; to = $to; ridden = [Math]::Sqrt([Math]::Pow([double]$to.at[0] - [double]$from.at[0], 2) + [Math]::Pow([double]$to.at[2] - [double]$from.at[2], 2)) }
    }
    if ([double]$row.result.gap -ge 1 -or [int]$row.result.orders -ne 1) { throw "$Step ended $($row.result.gap) m from its point after $($row.result.orders) order(s)." }
    foreach ($unit in 'rider','riderMount') { if ($way[$unit].ridden -lt $Least) { throw "In $Step the $unit covered $([Math]::Round($way[$unit].ridden, 2)) m, not $Least." } }
    $apart = [Math]::Sqrt([Math]::Pow([double]$way.rider.to.at[0] - [double]$way.riderMount.to.at[0], 2) + [Math]::Pow([double]$way.rider.to.at[2] - [double]$way.riderMount.to.at[2], 2))
    if ($apart -gt 0.7) { throw "After $Step rider and mount stand $([Math]::Round($apart, 2)) m apart." }
    if ($AfterFullAttack) {
        if ([double]$way.riderMount.from.actions[1] -lt 3) { throw "Before $Step the mount had not spent its move action in a full attack." }
        if ($way.riderMount.ridden -gt 2.4) { throw "In $Step the mount covered $([Math]::Round($way.riderMount.ridden, 2)) m, more than the one step left." }
        if ([double]$way.riderMount.to.actions[1] -ne [double]$way.riderMount.from.actions[1]) { throw "$Step cost the mount movement: $($way.riderMount.from.actions -join '/') to $($way.riderMount.to.actions -join '/')." }
    }
    # The way is the mount's own move action: standard, move, swift.
    elseif ([double]$way.riderMount.to.actions[1] -le [double]$way.riderMount.from.actions[1]) { throw "$Step cost the mount no move action: $($way.riderMount.from.actions -join '/') to $($way.riderMount.to.actions -join '/')." }
    if ([double]$way.rider.to.actions[1] -gt [double]$way.rider.from.actions[1]) { throw "$Step cost the rider a move action." }
    if ([double]$way.riderMount.to.actions[0] -gt [double]$way.riderMount.from.actions[0] -or [double]$way.rider.to.actions[0] -gt [double]$way.rider.from.actions[0]) { throw "$Step cost a standard action." }
    # One ground order, carried out by the mount's own native move, along a path that was measured, in one turn of the pair.
    $moves = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' -and [string]$_.type -ceq 'UnitMoveTo' })
    if (@($moves | Where-Object { [string]$_.unit -ceq 'riderMount' -and [string]$_.phase -ceq 'end' -and [string]$_.result -ceq 'Success' }).Count -ne 1 -or @($moves | ForEach-Object { $_.command } | Select-Object -Unique).Count -ne 1 -or
        @('start','act','end' | Where-Object { $phase = $_; @($moves | Where-Object { [string]$_.phase -ceq $phase }).Count -ne 1 }).Count -or @($moves | Where-Object { [string]$_.unit -cne 'riderMount' }).Count) { throw "$Step shows no single completed move of the mount: $(@($moves | ForEach-Object { "$($_.unit) $($_.phase) $($_.result)" }) -join ', ')." }
    $parts = @($row.result.walks); $length = 0.0; foreach ($order in $parts) { foreach ($part in @($order)) { $length += [double]@($part)[0] } }
    if ($parts.Count -ne 1 -or $length -lt $Least -or $length -gt $(if ($AfterFullAttack) { 1.25 } else { 2 }) * $way.riderMount.ridden) { throw "$Step measured a path of $([Math]::Round($length, 2)) m in $($parts.Count) order(s)." }
    # The parts say in how many frames the mount moved and in how many it was on its path: a jump is one frame, off any path. Game time may stand still.
    $moving = 0; $onPath = 0; foreach ($part in @($parts[0])) { $moving += [int]@($part)[3]; $onPath += [int]@($part)[4] }
    if ($moving -lt $(if ($AfterFullAttack) { 5 } else { 10 }) -or $onPath -lt $moving - 2) { throw "In $Step the mount moved in $moving frame(s), $onPath of them on its path." }
    return Get-TurnOf $Step
}
# The turn a step took place in, from every event of it: one, and the pair's own.
function Get-TurnOf([string]$Step) {
    $turns = @($Run.events | Where-Object { [string]$_.step -ceq $Step } | ForEach-Object { $t = Get-KmcPlanField $_ 'turn'; if ($null -eq $t) { 'none' } else { @($t) -join '/' } } | Select-Object -Unique)
    if ($turns.Count -ne 1 -or $turns[0] -cnotmatch '^\d+/(rider|riderMount)/') { throw "$Step did not take place in one turn of the pair: $($turns -join ', ')." }
    return $turns[0]
}
$rides = @{}
Case 'a ride on a fresh turn' {
    $seen = @((Get-KmcPlanRow $Run 'seen').result.seat)
    if ($seen.Count -ne 1 -or $seen[0].mounted -ne $true -or $seen[0].companion.species -cne $Species -or $seen[0].companion.blueprint -cne $PetUnit -or $seen[0].companion.pairProfile -cne $Profile) { throw "The plan did not seat its rider on the $Species." }
    $rides.first = Assert-TurnWalk 'walk-1' 3
}
Case 'a ride on the next turn' { $rides.second = Assert-TurnWalk 'walk-2' 3; if ($rides.second -ceq $rides.first) { throw 'Both rides were in one turn.' } }
Case 'a step after rider and mount have attacked' {
    $span = @('hit-3','own-3','stop-3')
    foreach ($by in 'rider','riderMount') { if (@($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and $span -ccontains [string]$_.step -and [string]$_.by -ceq $by -and [string]$_.to -ceq 't-pair' -and -not $_.opportunity }).Count -lt 1) { throw "The $by made no attack before the ride." } }
    # The attacks and the ride after them belong to one turn.
    $ride = Assert-TurnWalk 'walk-3' 1.2 -AfterFullAttack; if ($ride -cin @($rides.first, $rides.second)) { throw 'The third ride was in the turn of an earlier one.' }
    foreach ($step in $span) { if (@($Run.events | Where-Object { [string]$_.step -ceq $step }).Count -and (Get-TurnOf $step) -cne $ride) { throw "$step was in another turn than the ride." } }
}
if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0) { throw 'The pair did not dismount at the end.' }
