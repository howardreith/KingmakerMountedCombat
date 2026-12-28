param($Run)
# A rider uses a dropped bag in the game itself (docs/MOUNTED-INTERACTIONS.md). Uses are the game's own events; the orders are the traced native commands.
function Get-Gap($A, $B) { return [Math]::Sqrt([Math]::Pow([double]$A[0] - [double]$B[0], 2) + [Math]::Pow([double]$A[2] - [double]$B[2], 2)) }
function Get-Orders([string]$Step, [string]$Type) { return @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' -and [string]$_.type -ceq $Type }) }
function Get-Stage([string]$Step, [string]$What) {
    $found = @((Get-KmcPlanRow $Run $Step).result.stages | Where-Object { [string]$_.what -ceq $What })
    if ($found.Count -ne 1 -or $found[0].idle -ne ($What -cne 'ride')) { throw "$Step has no finished stage '$What'." }
    return $found[0]
}
# So many uses in this step, all by the rider, from beside the bag; so many completed orders of the rider's own; nobody else used anything.
function Assert-Used([string]$Step, [int]$Uses, [bool]$Mounted) {
    $row = Get-KmcPlanRow $Run $Step; $seen = @($row.result.uses)
    if ($seen.Count -ne $Uses) { throw "In $Step the bag was used $($seen.Count) time(s), not $Uses." }
    foreach ($use in $seen) {
        if ([string]$use.by -cne 'rider' -or [string]$use.what -cne 'used' -or $use.mounted -ne $Mounted) { throw "In $Step the bag was $($use.what) by $($use.by), mounted: $($use.mounted)." }
        if ([double]$use.distance -gt 3.5) { throw "In $Step the bag was used from $([Math]::Round([double]$use.distance, 2)) m." }
    }
    $orders = Get-Orders $Step 'UnitInteractWithObject'
    if (@($orders | Where-Object { [string]$_.unit -cne 'rider' }).Count) { throw "In $Step somebody other than the rider had the order." }
    if (@($orders | Where-Object { [string]$_.phase -ceq 'act' }).Count -ne $Uses -or @($orders | Where-Object { [string]$_.phase -ceq 'end' -and [string]$_.result -ceq 'Success' }).Count -ne $Uses) { throw "$Step does not show $Uses completed order(s) of the game's own kind." }
    # The rider never walks while the mount carries them.
    if ($Mounted -and @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' -and [string]$_.unit -ceq 'rider' -and [string]$_.type -cne 'UnitInteractWithObject' }).Count) { throw "In $Step the rider had another order." }
    foreach ($stage in @($row.result.stages)) { if ($stage.mounted -ne $Mounted) { throw "In $Step the rider's seat changed." } }
    return $row
}
Case 'on foot the bag is used once' {
    [void](Assert-Used 'foot' 1 $false); $click = Get-Stage 'foot' 'click'
    if ($click.clicked -ne $true -or (Get-Gap $click.from $click.to) -lt 3) { throw 'The rider did not walk to the bag.' }
}
Case 'mounted the mount goes there and the rider uses it once' {
    [void](Assert-Used 'far' 1 $true); $click = Get-Stage 'far' 'click'
    if ($click.clicked -ne $true -or (Get-Gap $click.from $click.to) -lt 5) { throw 'The mount did not go to the bag.' }
}
Case 'in reach the mount stays where it is' {
    [void](Assert-Used 'near' 1 $true); $click = Get-Stage 'near' 'click'
    if ($click.clicked -ne $true -or (Get-Gap $click.from $click.to) -gt 0.1) { throw "The mount moved $([Math]::Round((Get-Gap $click.from $click.to), 2)) m for a bag in reach." }
}
Case 'a click during a ride turns the pair at once' {
    $row = Assert-Used 'riding' 1 $true; $ride = Get-Stage 'riding' 'ride'; $click = Get-Stage 'riding' 'click'
    if ((Get-Gap $ride.from $ride.to) -lt 1 -or $click.clicked -ne $true) { throw 'No ride was under way.' }
    # The ride went the other way, to the start of the lane, and was not finished first.
    $cut = @(Get-Orders 'riding' 'UnitMoveTo' | Where-Object { [string]$_.unit -ceq 'riderMount' -and [string]$_.phase -ceq 'end' })
    if (-not $cut.Count -or [string]$cut[0].result -cne 'Interrupt') { throw "The ride ended with $(if ($cut.Count) { $cut[0].result } else { 'nothing' }), not by the click." }
    if ((Get-Gap $click.from $click.to) -lt 3 -or (Get-Gap $click.to $row.result.at) -ge (Get-Gap $click.from $row.result.at)) { throw 'The pair did not turn to the bag.' }
}
function Assert-CalledOff([string]$Step, [bool]$Stands) {
    $row = Assert-Used $Step 1 $true; $click = Get-Stage $Step 'click'; $pass = Get-Stage $Step 'pass'; $again = Get-Stage $Step 'again'
    if ($click.clicked -ne $true -or [int]$click.uses -ne 0 -or (Get-Gap $click.from $click.interrupted) -lt 1) { throw "In $Step the click was not called off on the way." }
    if ($Stands -and (Get-Gap $click.interrupted $click.to) -gt 1.5) { throw "In $Step the mount went on for $([Math]::Round((Get-Gap $click.interrupted $click.to), 2)) m." }
    if (-not $Stands -and (Get-Gap $click.to $click.from) -gt 1) { throw "In $Step the mount did not go where it was sent instead." }
    if ([int]$pass.uses -ne 0 -or (Get-Gap $pass.to $row.result.at) -gt 1) { throw "In $Step the bag was used in passing, or the pair did not pass it." }
    if ($again.clicked -ne $true -or [int]$again.uses -ne 1) { throw "In $Step the next click did not work." }
}
Case 'a ride calls the click off' { Assert-CalledOff 'walked' $false }
Case 'Hold calls the click off' { Assert-CalledOff 'held' $true }
Case 'Stop calls the click off' { Assert-CalledOff 'stopped' $true }
if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0) { throw 'The pair did not dismount at the end.' }
