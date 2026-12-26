param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# A mounted pair rides by one ordinary ground order inside its own turn (cavalier-plans/turnwalk-horse.json, bearboar-elk-walks.json): on a
# fresh turn, on the turn after it, and after rider and mount have both attacked. No spell, no foreign mod's rule and no charge is involved.
function Assert-TurnWalk([string]$Step, [double]$Least) {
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
    # The way is the mount's own move action: standard, move, swift.
    if ([double]$way.riderMount.to.actions[1] -le [double]$way.riderMount.from.actions[1]) { throw "$Step cost the mount no move action: $($way.riderMount.from.actions -join '/') to $($way.riderMount.to.actions -join '/')." }
    if ([double]$way.riderMount.to.actions[0] -gt [double]$way.riderMount.from.actions[0] -or [double]$way.rider.to.actions[0] -gt [double]$way.rider.from.actions[0]) { throw "$Step cost a standard action." }
    if (@($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'turn' -and [string]$_.phase -ceq 'start' }).Count) { throw "$Step ran into another turn." }
}
Case 'a ride on a fresh turn' {
    $seen = @((Get-KmcPlanRow $Run 'seen').result.seat)
    if ($seen.Count -ne 1 -or $seen[0].mounted -ne $true -or $seen[0].companion.species -cne $Species -or $seen[0].companion.blueprint -cne $PetUnit -or $seen[0].companion.pairProfile -cne $Profile) { throw "The plan did not seat its rider on the $Species." }
    Assert-TurnWalk 'walk-1' 3
}
Case 'a ride on the next turn' { Assert-TurnWalk 'walk-2' 3 }
Case 'a ride after rider and mount have attacked' {
    $span = @('hit-3','own-3','stop-3')
    foreach ($by in 'rider','riderMount') { if (@($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and $span -ccontains [string]$_.step -and [string]$_.by -ceq $by -and [string]$_.to -ceq 't-pair' -and -not $_.opportunity }).Count -lt 1) { throw "The $by made no attack before the ride." } }
    Assert-TurnWalk 'walk-3' 3
}
if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0) { throw 'The pair did not dismount at the end.' }
