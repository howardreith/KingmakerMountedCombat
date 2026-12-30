param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# A mounted pair rides by one ordinary ground order inside its own turn (cavalier-plans/turnwalk-horse.json, bearboar-elk-walks.json): on a
# fresh turn, on the turn after it, and after rider and mount have both attacked. No spell, no foreign mod's rule and no charge is involved.
. (Join-Path $PSScriptRoot 'TurnWalkChecks.ps1')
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
