param($Run)
# The walk of horse-fades to a Huge Mammoth, whose path the game ends short of it (scripts/runtime/MountApproachChecks.ps1).
. (Join-Path $PSScriptRoot '../MountApproachChecks.ps1')
# From 3.9 m the game searches its path to within 0.2 m of the distance kept (UnitMovementAgent.PathTo): below that this plan is only the Horse's walk again.
function Assert-MountFar($W) { if ([double]$W.init.radius -le 3.9) { throw "Not exercised: the order of $($W.step) kept $($W.init.radius) m." } }
Case 'Enlarge Person lasts until the rider is up' {
    $w = Get-MountWalk 'held'; Write-MountWalk $w; Assert-MountFar $w
    foreach ($row in $w.rows) { Assert-MountSizes $row 'Large' 'Huge' 'held' }
    Assert-MountUp $w; Assert-MountSpending $w
}
Case 'Enlarge Person ends on the way' {
    $w = Get-MountWalk 'faded'; $change = Get-MountChange $w 'rider' $script:MountEnlarge; Write-MountWalk $w; Assert-MountFar $w
    Assert-MountSizes $w.first 'Large' 'Huge' 'The click of faded'; Assert-MountSizes $change 'Medium' 'Huge' 'faded'
    foreach ($row in $w.rows) { if ([string]$row.mount.size -cne 'Huge') { throw 'The Mammoth did not stay Huge.' } }
    Assert-MountUp $w; Assert-MountSpending $w
    $seat = @((Get-KmcPlanRow $Run 'end').result.seat); if ($seat.Count -ne 1 -or $seat[0].mounted -ne $true -or $seat[0].riderSize -cne 'Medium' -or $seat[0].pair.id -cne $w.result.pair.id) { throw 'The pair did not last.' }
}
