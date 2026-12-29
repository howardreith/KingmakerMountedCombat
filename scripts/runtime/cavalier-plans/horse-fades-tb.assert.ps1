param($Run)
# The same order in the rider's own turn (scripts/runtime/MountApproachChecks.ps1).
. (Join-Path $PSScriptRoot '../MountApproachChecks.ps1')
$plain = $null
function Assert-MountTurn($W) {
    foreach ($row in $W.rows) { if (@($row.turn).Count -ne 2 -or [string]@($row.turn)[0] -cne $Run.units.rider.id) { throw "$($W.step) left the rider's own turn." } }
    if (@($W.first.rider.actions | Where-Object { [double]$_ -ne 0 }).Count) { throw "$($W.step) began with a spent action." }
    # The walk and the Mount control are both paid by the game: something was spent, and nothing given back.
    if (([double]$W.settled.rider.actions[0] + [double]$W.settled.rider.actions[1]) -lt 2.5) { throw "$($W.step) cost only $(@($W.settled.rider.actions) -join '/')." }
}
Case 'a Medium rider mounts within their turn' {
    $script:plain = $w = Get-MountWalk 'plain'; Write-MountWalk $w; Assert-MountTurn $w
    foreach ($row in $w.walk) { Assert-MountSizes $row 'Medium' 'Huge' 'plain' }
    Assert-MountUp $w
}
Case 'the last second of Enlarge Person inside a turn' {
    $w = Get-MountWalk 'frozen'; Write-MountWalk $w; Assert-MountTurn $w
    $held = Get-MountFact $w.first.rider $script:MountEnlarge; if ($null -eq $held -or [double]$held[1] -gt 1.01) { throw 'The effect was not in its last second.' }
    # No game time passes from the click to the delivery, so the effect cannot run out in between.
    $passed = [double]$w.deliver.s - [double]$w.first.s; "    $passed s of game time passed over $([int]$w.deliver.f - [int]$w.first.f) frames and $([Math]::Round($w.long, 2)) m"
    if ($passed -gt 0.001) { throw "Not exercised: $passed s passed inside the turn." }
    foreach ($row in $w.walk) { Assert-MountSizes $row 'Large' 'Huge' 'frozen' }
    Assert-MountUp $w; Assert-MountCost $w $script:plain
}
Case 'Enlarge Person is taken away on the way' {
    $w = Get-MountWalk 'lost'; $change = Get-MountChange $w 'rider' $script:MountEnlarge -Taken; Write-MountWalk $w; Assert-MountTurn $w
    Assert-MountSizes $w.first 'Large' 'Huge' 'The click of lost'; Assert-MountSizes $change 'Medium' 'Huge' 'lost'
    Assert-MountUp $w; Assert-MountCost $w $script:plain
}
