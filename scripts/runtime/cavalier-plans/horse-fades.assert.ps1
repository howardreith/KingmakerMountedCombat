param($Run)
# A Mount order whose rider or Horse changes size on the way (scripts/runtime/MountApproachChecks.ps1).
. (Join-Path $PSScriptRoot '../MountApproachChecks.ps1')
Case 'the rider is Medium before the click' {
    $w = Get-MountWalk 'plain'; Write-MountWalk $w
    foreach ($row in $w.walk) { Assert-MountSizes $row 'Medium' 'Huge' 'plain' }
    Assert-MountUp $w; Assert-MountSpending $w
}
Case 'Enlarge Person lasts until the rider is up' {
    $w = Get-MountWalk 'held'; Write-MountWalk $w
    foreach ($row in $w.rows) { Assert-MountSizes $row 'Large' 'Huge' 'held' }
    Assert-MountUp $w; Assert-MountSpending $w
}
Case 'Animal Growth ends on the way' {
    $w = Get-MountWalk 'gone'; $change = Get-MountChange $w 'mount' $script:MountGrowth; Write-MountWalk $w
    Assert-MountSizes $w.first 'Large' 'Huge' 'The click of gone'; Assert-MountSizes $change 'Large' 'Large' 'gone'
    Assert-MountTooSmall $w $change; Assert-MountSpending $w
}
Case 'the next order works once the Horse is Huge again' {
    $w = Get-MountWalk 'fresh'; Write-MountWalk $w
    foreach ($row in $w.rows) { Assert-MountSizes $row 'Large' 'Huge' 'fresh' }
    Assert-MountUp $w; Assert-MountSpending $w
}
Case 'Enlarge Person ends on the way' {
    $w = Get-MountWalk 'faded'; $change = Get-MountChange $w 'rider' $script:MountEnlarge; Write-MountWalk $w
    Assert-MountSizes $w.first 'Large' 'Huge' 'The click of faded'; Assert-MountSizes $change 'Medium' 'Huge' 'faded'
    foreach ($row in $w.rows) { if ([string]$row.mount.size -cne 'Huge' -or $null -eq (Get-MountFact $row.mount $script:MountGrowth)) { throw 'The Horse did not stay Huge.' } }
    Assert-MountUp $w; Assert-MountSpending $w
    $seat = @((Get-KmcPlanRow $Run 'end').result.seat); if ($seat.Count -ne 1 -or $seat[0].mounted -ne $true -or $seat[0].riderSize -cne 'Medium' -or $seat[0].pair.id -cne $w.result.pair.id) { throw 'The pair did not last.' }
}
