param($Run)
# A rider uses a dropped bag in the game itself (docs/MOUNTED-INTERACTIONS.md). Uses are the game's own events; the orders are the traced native commands.
function Get-Gap($A, $B) { return [Math]::Sqrt([Math]::Pow([double]$A[0] - [double]$B[0], 2) + [Math]::Pow([double]$A[2] - [double]$B[2], 2)) }
function Get-Orders([string]$Step, [string]$Type) { return @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' -and [string]$_.type -ceq $Type }) }
function Get-Stage([string]$Step, [string]$What) {
    $found = @((Get-KmcPlanRow $Run $Step).result.stages | Where-Object { [string]$_.what -ceq $What })
    if ($found.Count -ne 1 -or $found[0].idle -ne ($What -cne 'ride')) { throw "$Step has no finished stage '$What'." }
    return $found[0]
}
# Every order traced in this step, whatever became of it, is one that a click of this step made. Walks are judged on their own.
function Assert-OnlyClicked([string]$Step, $Stages) {
    # What the player did in this step, in this order: no click more than the plan has.
    $played = @($Stages | ForEach-Object { [string]$_.what }) -join ','; $planned = $(if ($Step -cin @('walked','held','stopped')) { 'click,pass,again' } elseif ($Step -ceq 'riding') { 'ride,click' } else { 'click' })
    if ($played -cne $planned) { throw "In $Step the player did '$played', not '$planned'." }
    $clicked = @($Stages | Where-Object { [string]$_.what -cin @('click','again') } | ForEach-Object { [int]$_.order })
    foreach ($order in @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' -and [string]$_.type -cne 'UnitMoveTo' })) {
        if ($clicked -notcontains [int]$order.command) { throw "In $Step there is an unexpected order: $($order.type) $($order.command) of $($order.unit), $($order.phase) $($order.result); the click(s) made $($clicked -join ', ')." }
    }
}
# So many uses in this step, all by the rider, from beside the bag; so many completed orders of the rider's own; nobody else used anything.
function Assert-Used([string]$Step, [int]$Uses, [bool]$Mounted) {
    $row = Get-KmcPlanRow $Run $Step; $seen = @($row.result.uses)
    if ($seen.Count -ne $Uses) { throw "In $Step the bag was used $($seen.Count) time(s), not $Uses." }
    foreach ($use in $seen) {
        if ([string]$use.by -cne 'rider' -or [string]$use.what -cne 'used' -or $use.mounted -ne $Mounted) { throw "In $Step the bag was $($use.what) by $($use.by), mounted: $($use.mounted)." }
        # The game's own measure of its own order; a carried rider sits on the mount and has no walk of their own.
        if ($use.inReach -ne $true) { throw "In $Step the bag was used from $([Math]::Round([double]$use.riderDistance, 2)) m, out of the order's reach of $([Math]::Round([double]$use.radius, 2)) m." }
        if ($Mounted -and ($use.riderWalks -ne $false -or [double]$use.seat -gt 0.75)) { throw "In $Step the rider was not carried: seat $([Math]::Round([double]$use.seat, 2)) m from the mount, own walk $($use.riderWalks)." }
    }
    $orders = Get-Orders $Step 'UnitInteractWithObject'
    # The order the last click made is the one that was carried out, and the one the bag was used by.
    $last = [int]@($row.result.stages)[-1].order; $acted = @($orders | Where-Object { [string]$_.phase -ceq 'act' } | ForEach-Object { [int]$_.command })
    if ($last -le 0 -or @($acted | Where-Object { $_ -ne $last }).Count -or @($seen | Where-Object { [int]$_.order -ne $last }).Count) { throw "In $Step the bag was used by order $($acted -join ', '), not by order $last of the click." }
    if ([int]@($row.result.stages)[-1].shown -ne $Uses) { throw "In $Step the game's loot event came $(@($row.result.stages)[-1].shown) time(s), not $Uses." }
    if ($row.result.removed -ne $true) { throw "In $Step the bag was not removed." }
    if (@($orders | Where-Object { [string]$_.unit -cne 'rider' }).Count) { throw "In $Step somebody other than the rider had the order." }
    if (@($orders | Where-Object { [string]$_.phase -ceq 'act' }).Count -ne $Uses -or @($orders | Where-Object { [string]$_.phase -ceq 'end' -and [string]$_.result -ceq 'Success' }).Count -ne $Uses) { throw "$Step does not show $Uses completed order(s) of the game's own kind." }
    foreach ($used in @($orders | Where-Object { [string]$_.phase -ceq 'act' })) {
        $own = @($orders | Where-Object { [int]$_.command -eq [int]$used.command }); $phases = @($own | ForEach-Object { [string]$_.phase }) -join ','
        if ($phases -cne 'start,act,end' -or [string]$own[2].result -cne 'Success') { throw "In $Step order $($used.command) went '$phases'." }
    }
    Assert-OnlyClicked $Step @($row.result.stages)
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
    if ($click.clicked -ne $true -or [Math]::Max([double]$click.strayed, (Get-Gap $click.from $click.to)) -gt 0.1) { throw "The mount moved $([Math]::Round([Math]::Max([double]$click.strayed, (Get-Gap $click.from $click.to)), 2)) m for a bag in reach." }
}
Case 'a click during a ride turns the pair at once' {
    $row = Assert-Used 'riding' 1 $true; $ride = Get-Stage 'riding' 'ride'; $click = Get-Stage 'riding' 'click'
    if ((Get-Gap $ride.from $ride.to) -lt 1 -or $click.clicked -ne $true) { throw 'No ride was under way.' }
    # The ride went the other way, to the start of the lane, and was not finished first.
    $cut = @(Get-Orders 'riding' 'UnitMoveTo' | Where-Object { [string]$_.unit -ceq 'riderMount' -and [string]$_.phase -ceq 'end' })
    if (-not $cut.Count -or [string]$cut[0].result -cne 'Interrupt') { throw "The ride ended with $(if ($cut.Count) { $cut[0].result } else { 'nothing' }), not by the click." }
    if ([int]$cut[0].f -lt [int]$click.frame -or [int]$cut[0].f - [int]$click.frame -gt 3 -or [double]$click.receded -gt 1) { throw "The ride went on after the click for $([int]$cut[0].f - [int]$click.frame) frames and $([Math]::Round([double]$click.receded, 2)) m." }
    if ((Get-Gap $click.from $click.to) -lt 3 -or (Get-Gap $click.to $row.result.at) -ge (Get-Gap $click.from $row.result.at)) { throw 'The pair did not turn to the bag.' }
}
function Assert-CalledOff([string]$Step, [bool]$Stands) {
    $row = Assert-Used $Step 1 $true; $click = Get-Stage $Step 'click'; $pass = Get-Stage $Step 'pass'; $again = Get-Stage $Step 'again'
    if ($click.clicked -ne $true -or [int]$click.uses -ne 0 -or (Get-Gap $click.from $click.interrupted) -lt 1) { throw "In $Step the click was not called off on the way." }
    # The first order was still to come when it was called off, ended there and then, and never acted; the second click made another one.
    $orders = Get-Orders $Step 'UnitInteractWithObject'; $ended = @($orders | Where-Object { [string]$_.phase -ceq 'end' -and [string]$_.result -ceq 'Interrupt' })
    if ([int]$click.order -le 0 -or [int]$click.pending -ne [int]$click.order -or $ended.Count -ne 1 -or [int]$ended[0].command -ne [int]$click.order -or [int]$again.order -eq [int]$click.order -or [int]$ended[0].f -lt [int]$click.calledOff -or [int]$ended[0].f - [int]$click.calledOff -gt 3) { throw "In $Step nothing shows that the waiting order was ended at that moment." }
    if (@($orders | Where-Object { [int]$_.command -eq [int]$ended[0].command }).Count -ne 1) { throw "In $Step the order that was called off was carried out after all." }
    $went = [Math]::Max([double]$click.strayed, (Get-Gap $click.interrupted $click.to))
    if ($Stands -and $went -gt 1.5) { throw "In $Step the mount went on for $([Math]::Round($went, 2)) m." }
    if (-not $Stands -and (Get-Gap $click.to $click.from) -gt 1) { throw "In $Step the mount did not go where it was sent instead." }
    if ([int]$pass.uses -ne 0 -or (Get-Gap $pass.to $row.result.at) -gt 1) { throw "In $Step the bag was used in passing, or the pair did not pass it." }
    if ($again.clicked -ne $true -or [int]$again.uses -ne 1) { throw "In $Step the next click did not work." }
}
Case 'a ride calls the click off' { Assert-CalledOff 'walked' $false }
Case 'Hold calls the click off' { Assert-CalledOff 'held' $true }
Case 'Stop calls the click off' { Assert-CalledOff 'stopped' $true }
# Only a use has clicks.
foreach ($row in @($Run.steps | Where-Object { [string]$_.do -cne 'use' })) { if (@(Get-KmcPlanField $row.result 'stages').Where({ $null -ne $_ }).Count) { throw "$($row.id) is no use and recorded a click." } }
# Between the uses there are walks, and the rider gets on once and off once.
$seat = @{}
foreach ($order in @($Run.events | Where-Object { [string]$_.k -ceq 'command' -and [string]$_.type -cne 'UnitMoveTo' })) {
    $do = [string](Get-KmcPlanRow $Run ([string]$order.step)).do; if ($do -ceq 'use') { continue }
    $ability = [string](Get-KmcPlanField $order 'ability'); $own = ($do -ceq 'mount' -and $ability -ceq 'KMC_MountCompanionAbility:f053faad986631688defa003cd7bda0e') -or ($do -ceq 'dismount' -and $ability -ceq 'KMC_DismountAbility:3af2b81f4d72bbb30501fa730fcdf36e')
    if (-not $own -or [string]$order.type -cne 'UnitUseAbility' -or [string]$order.unit -cne 'rider' -or ($seat.ContainsKey($do) -and $seat[$do] -ne [int]$order.command)) {
        throw "There is an unexpected order in $($order.step): $($order.type) $($order.command) of $($order.unit)."
    }
    $seat[$do] = [int]$order.command
}
if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0) { throw 'The pair did not dismount at the end.' }
