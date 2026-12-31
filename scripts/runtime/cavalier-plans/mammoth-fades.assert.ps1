param($Run)
# The walk of horse-fades to a Huge Mammoth, the widest animal (scripts/runtime/MountApproachChecks.ps1).
. (Join-Path $PSScriptRoot '../MountApproachChecks.ps1')
# An enlarged rider keeps 3.57 m to a Huge Horse: no more than that, and this plan is only the Horse's walk again. Native run 52575800955 measured 3.8146 m to the Mammoth
# (body 1.607). The game's other search, for orders that keep 3.9 m and more (UnitMovementAgent.PathTo), is out of reach of every supported pair and is not claimed here.
function Assert-MountFar($W) { if ([double]$W.init.radius -le 3.7) { throw "Not exercised: the order of $($W.step) kept $($W.init.radius) m." } }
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
