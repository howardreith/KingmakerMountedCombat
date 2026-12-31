param($Run)
# A mounted rider disarms a trap in the game itself while the party moves (docs/MOUNTED-INTERACTIONS.md, WORLD-02). The attempts are the game's own events, the rolls and orders the traced native ones.
function Get-Gap($A, $B) { return [Math]::Sqrt([Math]::Pow([double]$A[0] - [double]$B[0], 2) + [Math]::Pow([double]$A[2] - [double]$B[2], 2)) }
function Get-Stage([string]$Step, [string]$What) {
    $found = @((Get-KmcPlanRow $Run $Step).result.stages | Where-Object { [string]$_.what -ceq $What })
    if ($found.Count -ne 1) { throw "$Step has no finished stage '$What'." }
    return $found[0]
}
function Get-Orders([string]$Step, [string]$Unit) { return @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' -and [string]$_.unit -ceq $Unit }) }
$carrier = @{ foot = 'rider' }; foreach ($id in 'riding','walked','held','stopped') { $carrier[$id] = 'riderMount' }

# The trap was real, armed, found and out of reach; one attempt in the whole step, by the rider, with one roll of their own Trickery inside their own order.
function Assert-Tried([string]$Step, [string[]]$Played) {
    $row = Get-KmcPlanRow $Run $Step; $r = $row.result; $mounted = $Step -cne 'foot'; $stages = @($r.stages)
    if ((@($stages | ForEach-Object { [string]$_.what }) -join ',') -cne ($Played -join ',')) { throw "In $Step the player did '$(@($stages | ForEach-Object { $_.what }) -join ',')', not '$($Played -join ',')'." }
    $trap = $r.trap
    if ($trap.armed -ne $true -or $trap.revealed -ne $true -or $trap.usable -ne $true -or [int]$trap.dc -lt 1 -or [string]::IsNullOrWhiteSpace([string]$trap.kind)) { throw "In $Step there was no armed trap that the party had found." }
    $last = $stages[-1]; $click = Get-Stage $Step 'click'
    foreach ($stage in $stages) { if ($stage.mounted -ne $mounted) { throw "In $Step the rider's seat changed." } }
    if (@($last.idle | Where-Object { $_ -ne $true }).Count) { throw "In $Step somebody was still busy at the end." }
    if ($last.clicked -ne $true -or [int]$last.order -le 0 -or (@($last.selected) -join ',') -cne 'rider,second') { throw "In $Step the click on the trap gave the selected party no order." }
    $away = Get-Gap $last.from[0] $r.at; if ($Step -cin @('foot','riding') -and ($away -lt 4 -or $away -gt 30)) { throw "In $Step the trap was $([Math]::Round($away, 1)) m away, not 4 to 30." }
    $tries = @($r.attempts | Where-Object { [string]$_.what -cne 'no skill' })
    if ($tries.Count -ne 1) { throw "In $Step the trap was tried $($tries.Count) time(s), not once." }
    $try = $tries[0]
    if ([string]$try.by -cne 'rider' -or [string]$try.what -cnotin @('disarmed','failed') -or $try.mounted -ne $mounted -or [int]$try.order -ne [int]$last.order) { throw "In $Step the trap was $($try.what) by $($try.by), mounted: $($try.mounted), by order $($try.order) and not $($last.order)." }
    if ($try.inReach -ne $true) { throw "In $Step the trap was tried from $([Math]::Round([double]$try.riderDistance, 2)) m, out of the order's reach." }
    if ($mounted -and ($try.riderWalks -ne $false -or [double]$try.seat -gt 0.75)) { throw "In $Step the rider was not carried." }
    # The game asks its script zone whether a body touches it: nobody came that close.
    if ((Get-Gap $try.mover $r.at) -lt [double]$trap.radius) { throw "In $Step the pair stood on the trap." }
    $rolls = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'skill' })
    if ($rolls.Count -ne 1 -or [string]$rolls[0].unit -cne 'rider' -or [string]$rolls[0].stat -cne 'SkillThievery' -or [int]$rolls[0].value -ne [int]$trap.trickery) { throw "In $Step there were $($rolls.Count) skill roll(s), not one of the rider's Trickery." }
    # The game's own consequence of the game's own result: disarmed it is gone, after a bare failure it is still armed.
    if ([string]$try.what -ceq 'disarmed' -and ($trap.after -ne $false -or $try.trapActive -ne $false) -or [string]$try.what -ceq 'failed' -and ($trap.after -ne $true -or $try.trapActive -ne $true)) { throw "In $Step the trap was $($try.what), but armed afterwards: $($trap.after)." }
    # The order went its whole way once. No other order for a thing, and no walk of a carried rider.
    $own = @(Get-Orders $Step 'rider' | Where-Object { [int]$_.command -eq [int]$last.order })
    if ((@($own | ForEach-Object { [string]$_.phase }) -join ',') -cne 'start,act,end' -or [string]$own[2].result -cne 'Success' -or [string]$own[0].type -cne 'UnitInteractWithObject') { throw "In $Step the rider's order went '$(@($own | ForEach-Object { $_.phase }) -join ',')'." }
    if ([int]$rolls[0].f -ne [int]$own[1].f -or [int]$try.frame -ne [int]$own[1].f) { throw "In $Step the roll did not belong to the order's act." }
    $clicked = @($stages | Where-Object { [string]$_.what -cin @('click','again') } | ForEach-Object { [int]$_.order })
    foreach ($order in @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' })) {
        $walk = [string]$order.type -ceq 'UnitMoveTo'
        if (-not $walk -and ($clicked -notcontains [int]$order.command -or [string]$order.unit -cne 'rider')) { throw "In $Step there is an unexpected order: $($order.type) $($order.command) of $($order.unit)." }
        if ($walk -and $mounted -and [string]$order.unit -ceq 'rider') { throw "In $Step the carried rider had a walk of their own." }
    }
    if ($r.removed -ne $true) { throw "In $Step the trap was not removed." }
    return $r
}
# The walk that the selected party was on, until the click on the trap and no longer. Before it the mouse rested on the trap and the friend without Trickery was sent there: neither stopped anybody.
function Assert-Stopped([string]$Step) {
    $hover = Get-Stage $Step 'hover'; $refused = Get-Stage $Step 'refused'; $click = Get-Stage $Step 'click'; $mine = $carrier[$Step]
    if ([double]$hover.priority -ne 1 -or [int]$hover.seen -ne 0) { throw "In $Step the mouse on the trap found nothing, or set something off." }
    if ($refused.clicked -ne $false -or [int]$refused.order -ne 0 -or [int]$refused.seen -ne 1 -or [string]@((Get-KmcPlanRow $Run $Step).result.attempts)[0].what -cne 'no skill' -or [string]@((Get-KmcPlanRow $Run $Step).result.attempts)[0].by -cne 'second') { throw "In $Step the order of the friend without Trickery was not refused." }
    foreach ($unit in @(@($mine, 0), @('second', 1))) {
        $cut = @(Get-Orders $Step $unit[0] | Where-Object { [string]$_.type -ceq 'UnitMoveTo' -and [string]$_.phase -ceq 'end' })
        if (-not $cut.Count -or [string]$cut[0].result -cne 'Interrupt' -or [int]$cut[0].f -lt [int]$click.frame -or [int]$cut[0].f - [int]$click.frame -gt 3) { throw "In $Step the walk of $($unit[0]) ended $(if ($cut.Count) { "with $($cut[0].result) in frame $($cut[0].f)" } else { 'never' }), not by the click in frame $($click.frame)." }
    }
    if ((Get-Gap $click.from[1] (Get-Stage $Step $(if ($Step -cin @('foot','riding')) { 'click' } else { 'again' })).to[1]) -gt 0.75) { throw "In $Step the friend went on." }
}
function Assert-Other([string]$Step) {
    $click = Get-Stage $Step 'click'; $r = (Get-KmcPlanRow $Run $Step).result
    $ends = @(Get-Orders $Step 'secondMount' | Where-Object { [string]$_.phase -ceq 'end' })
    if ($ends.Count -ne 1 -or [string]$ends[0].type -cne 'UnitMoveTo' -or [string]$ends[0].result -cne 'Success' -or [int]$ends[0].f -le [int]$click.frame -or (Get-Gap $click.to[2] $r.otherTo) -gt 1) { throw "In $Step the animal that was not selected did not finish its own walk." }
}
function Assert-CalledOff([string]$Step, [bool]$Stands) {
    $r = Assert-Tried $Step @('walk','hover','refused','click','again'); Assert-Stopped $Step; Assert-Other $Step
    $click = Get-Stage $Step 'click'; $again = Get-Stage $Step 'again'
    if ($click.clicked -ne $true -or [int]$click.order -le 0 -or [int]$click.pending -ne [int]$click.order -or [int]$again.order -eq [int]$click.order) { throw "In $Step nothing shows a waiting order." }
    if (@($r.attempts | Where-Object { [string]$_.what -cne 'no skill' -and [int]$_.frame -lt [int]$again.frame }).Count) { throw "In $Step the trap was tried after all." }
    $own = @(Get-Orders $Step 'rider' | Where-Object { [int]$_.command -eq [int]$click.order })
    if ($own.Count -ne 1 -or [string]$own[0].phase -cne 'end' -or [string]$own[0].result -cne 'Interrupt' -or [int]$own[0].f -lt [int]$click.calledOff -or [int]$own[0].f - [int]$click.calledOff -gt 3) { throw "In $Step the waiting order did not end at that moment." }
    $went = Get-Gap $click.interrupted $click.to[0]
    if ($Stands -and $went -gt 1.5) { throw "In $Step the mount went on for $([Math]::Round($went, 2)) m." }
    if (-not $Stands -and (Get-Gap $click.to[0] $r.at) -lt 9) { throw "In $Step the mount did not go where it was sent instead." }
}
Case 'on foot the order stops the selected and is tried once' { [void](Assert-Tried 'foot' @('walk','hover','refused','click')); Assert-Stopped 'foot' }
Case 'mounted the pair stops, rides there and the rider tries it once' { [void](Assert-Tried 'riding' @('walk','hover','refused','click')); Assert-Stopped 'riding' }
Case 'resting the mouse on it and an order nobody can carry out stop and roll nothing' {
    foreach ($step in 'foot','riding') {
        foreach ($what in 'hover','refused') { $stage = Get-Stage $step $what; if ((Get-Gap $stage.from[0] $stage.to[0]) -le 0.02 -or (Get-Gap $stage.from[1] $stage.to[1]) -le 0.02) { throw "In $step somebody stood still during '$what'." } }
        $click = Get-Stage $step 'click'; if (@($Run.events | Where-Object { [string]$_.step -ceq $step -and [string]$_.k -ceq 'skill' -and [int]$_.f -lt [int]$click.frame }).Count) { throw "In $step something was rolled before the click." }
    }
}
Case 'a companion who was not selected goes on' { Assert-Other 'foot'; Assert-Other 'riding' }
Case 'a ride calls the attempt off' { Assert-CalledOff 'walked' $false }
Case 'Hold calls the attempt off' { Assert-CalledOff 'held' $true }
Case 'Stop calls the attempt off' { Assert-CalledOff 'stopped' $true }
if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0) { throw 'The pair did not dismount at the end.' }
