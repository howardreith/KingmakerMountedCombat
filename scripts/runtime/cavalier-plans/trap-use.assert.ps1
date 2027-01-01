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

# The game starts a walk ("start", "act") only when it has arrived, so its start says nothing about when it set off, and a walk that is cut short has an end alone.
# Mounted Combat lets the mount's way go without any end event. Both are therefore judged by the live move itself, as the step saw it: its number, its unit, and that it moved.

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
    if ([int]$try.way -ne 0 -or [int]$try.walk -ne 0) { throw "In $Step somebody was still on the way to the trap when the rider tried it: way $($try.way), walk $($try.walk)." }
    if ($mounted -and ($try.riderWalks -ne $false -or [double]$try.seat -gt 0.75)) { throw "In $Step the rider was not carried." }
    # The game asks its script zone whether a body touches it: nobody came that close.
    if ((Get-Gap $try.mover $r.at) -lt [double]$trap.radius) { throw "In $Step the pair stood on the trap." }
    $rolls = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'skill' })
    if ($rolls.Count -ne 1 -or [string]$rolls[0].by -cne 'rider' -or [string]$rolls[0].stat -cne 'SkillThievery' -or [int]$rolls[0].value -ne [int]$trap.trickery) { throw "In $Step there were $($rolls.Count) skill roll(s), not one of the rider's Trickery." }
    # A die of the game's own, thrown for this very check, and its sum against the trap's own number. What the trap then did follows from it.
    $roll = $rolls[0]; $d20 = Get-KmcPlanDie $roll.d20
    $thrown = @($Run.events | Where-Object { [string]$_.k -ceq 'die' -and [string]$_.step -ceq $Step -and [int]$_.rule -eq [int]$roll.id -and [int]$_.die -eq 20 -and [int]$_.value -eq $d20 -and [string]$_.by -ceq 'rider' })
    if ([int]$roll.id -le 0 -or $d20 -lt 1 -or $d20 -gt 20 -or $thrown.Count -ne 1 -or $null -ne (Get-KmcPlanField $thrown[0] 'forced')) { throw "In $Step no die of the game's own was thrown for the check (d20 $d20)." }
    if ([int]$roll.dc -ne [int]$trap.dc + [int]$trap.dcShift) { throw "In $Step the check was against $($roll.dc), not the trap's $($trap.dc) with the difficulty's $($trap.dcShift)." }
    $extra = 0; foreach ($bonus in @($roll.modifiers)) { if ($null -ne $bonus) { $extra += [int]$bonus.v } }
    if ([int]$roll.total -ne $d20 + [int]$roll.value + $extra -or [bool]$roll.passed -ne ([int]$roll.total -ge [int]$roll.dc) -or [bool]$roll.passed -ne ([string]$try.what -ceq 'disarmed')) { throw "In $Step the check gave $($roll.total) against $($roll.dc), passed: $($roll.passed), and the trap was $($try.what)." }
    # The game's own consequence of the game's own result: disarmed it is gone, after a bare failure it is still armed.
    if ([string]$try.what -ceq 'disarmed' -and ($trap.after -ne $false -or $try.trapActive -ne $false) -or [string]$try.what -ceq 'failed' -and ($trap.after -ne $true -or $try.trapActive -ne $true)) { throw "In $Step the trap was $($try.what), but armed afterwards: $($trap.after)." }
    # The order went its whole way once. No other order for a thing, and no walk of a carried rider.
    $own = @(Get-Orders $Step 'rider' | Where-Object { [int]$_.command -eq [int]$last.order })
    if ((@($own | ForEach-Object { [string]$_.phase }) -join ',') -cne 'start,act,end' -or [string]$own[2].result -cne 'Success' -or [string]$own[0].type -cne 'UnitInteractWithObject') { throw "In $Step the rider's order went '$(@($own | ForEach-Object { $_.phase }) -join ',')'." }
    if ([int]$rolls[0].f -ne [int]$own[1].f -or [int]$try.frame -ne [int]$own[1].f) { throw "In $Step the roll did not belong to the order's act." }
    $clicked = @($stages | Where-Object { [string]$_.what -cin @('click','again') } | ForEach-Object { [int]$_.order })
    foreach ($order in @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' })) {
        $walk = [string]$order.type -cin @('UnitMoveTo','MountedApproachMove')
        if (-not $walk -and ($clicked -notcontains [int]$order.command -or [string]$order.unit -cne 'rider')) { throw "In $Step there is an unexpected order: $($order.type) $($order.command) of $($order.unit)." }
        if ($walk -and $mounted -and [string]$order.unit -ceq 'rider') { throw "In $Step the carried rider had a walk of their own." }
    }
    # Each click that gave an order gave one way to the trap: the mount's, for this order of this rider. On foot the order itself walks, and the mount's ways have no part in it.
    $ways = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' -and [string]$_.type -ceq 'MountedApproachMove' })
    $used = @(); foreach ($stage in $stages) {
        $own = @($stage.approaches)
        if (-not $mounted) { if ($own.Count -or $null -ne $stage.binds -or $ways.Count) { throw "In $Step somebody was carried." }; continue }
        $given = [string]$stage.what -cin @('click','again'); $called = $null -ne (Get-KmcPlanField $stage 'calledOff')
        if ([int]$stage.bindsAfter - [int]$stage.binds -ne [int]$given -or [int]$stage.terminalsAfter - [int]$stage.terminals -ne [int]$given -or $own.Count -ne [int]$given) { throw "In $Step '$($stage.what)' had $($own.Count) way(s) of the mount to the trap, $([int]$stage.bindsAfter - [int]$stage.binds) begun and $([int]$stage.terminalsAfter - [int]$stage.terminals) ended." }
        if (-not $given) { continue }
        if ([int]$own[0].order -ne [int]$stage.order -or [string]$own[0].rider -cne 'rider' -or [string]$own[0].mount -cne 'riderMount') { throw "In $Step the way of '$($stage.what)' belonged to order $($own[0].order) of $($own[0].rider) on $($own[0].mount)." }
        # From the first sight of the live move to the first that found it over. Whatever the game said of it besides lies within the same time.
        $way = $own[0]; $mine = @($ways | Where-Object { [int]$_.command -eq [int]$way.move }); $used += [int]$way.move; $gone = Get-KmcPlanField $way 'released'
        if ([int]$way.move -le 0 -or $null -eq $gone -or $way.finished -ne $true -or [int]$way.frame -lt [int]$stage.frame -or [int]$gone -lt [int]$way.frame -or [int]$gone -gt [int]$stage.endFrame -or
            @($mine | Where-Object { [string]$_.unit -cne 'riderMount' -or [int]$_.f -lt [int]$stage.frame -or [int]$_.f -gt [int]$stage.endFrame }).Count) { throw "In $Step the way of '$($stage.what)' did not begin and end within it." }
        if ([int]$stage.outcome.moves -ne 1 -or [bool]$stage.outcome.satisfied -ne (-not $called)) { throw "In $Step the way of '$($stage.what)' took $($stage.outcome.moves) start(s), arrived: $($stage.outcome.satisfied)." }
        if (-not $called -and [int]$gone -gt [int]$rolls[0].f + 1) { throw "In $Step the mount was still on its way when the rider tried it." }
        if ($called -and ([string]$way.result -cne 'Interrupt' -or [int]$gone -lt [int]$stage.calledOff -or [int]$gone - [int]$stage.calledOff -gt 3)) { throw "In $Step the way to the trap did not end when it was called off." }
    }
    if (@($ways | Where-Object { $used -notcontains [int]$_.command }).Count) { throw "In $Step there was another way to the trap than the order's." }
    if ($r.removed -ne $true) { throw "In $Step the trap was not removed." }
    return $r
}
# One walk by its own number: under way before the click and still the same one up to it, through the mouse and the refused order, really moving and not yet arrived.
function Get-Walk([string]$Step, [int]$Who, [string]$Unit) {
    $click = Get-Stage $Step 'click'; $id = [int]@((Get-Stage $Step 'walk').walksAfter)[$Who]; $seen = @()
    foreach ($what in 'hover','refused') { $stage = Get-Stage $Step $what; $seen += [int]@($stage.walks)[$Who], [int]@($stage.walksAfter)[$Who] }
    $seen += [int]@($click.walks)[$Who]
    if ($id -le 0 -or @($seen | Where-Object { $_ -ne $id }).Count) { throw "In $Step $Unit was not on one and the same walk until the click: $id, then $($seen -join ', ')." }
    foreach ($stage in (Get-Stage $Step 'hover'), (Get-Stage $Step 'refused'), $click) { if (@($stage.moving)[$Who] -ne $true -or @($stage.arrived)[$Who] -ne $false) { throw "In $Step $Unit was not walking when '$($stage.what)' began." } }
    foreach ($what in 'hover','refused') { $stage = Get-Stage $Step $what; if ((Get-Gap $stage.from[$Who] $stage.to[$Who]) -le 0.02) { throw "In $Step $Unit stood still during '$what'." } }
    $rows = @(Get-Orders $Step $Unit | Where-Object { [int]$_.command -eq $id })
    if (@($rows | Where-Object { [string]$_.type -cne 'UnitMoveTo' -or [int]$_.f -lt [int]$click.frame }).Count) { throw "In $Step the walk of $Unit was over before the click." }
    return $id
}
# The walk that the selected party was on, until the click on the trap and no longer. Before it the mouse rested on the trap and the friend without Trickery was sent there: neither stopped anybody.
function Assert-Stopped([string]$Step) {
    $hover = Get-Stage $Step 'hover'; $refused = Get-Stage $Step 'refused'; $click = Get-Stage $Step 'click'; $mine = $carrier[$Step]
    # The game's own word that the mouse came onto this trap and left it, and the trap's own answer.
    $mouse = @($hover.hovers)
    if ((@($mouse | ForEach-Object { [string]$_.what }) -join ',') -cne 'on,off' -or [int]$mouse[0].frame -lt [int]$hover.frame -or [int]$mouse[1].frame -le [int]$mouse[0].frame -or [int]$mouse[1].frame -gt [int]$hover.endFrame -or
        $hover.highlighted -ne $true -or $hover.highlightedAfter -ne $false) { throw "In $Step the mouse never rested on the trap: '$(@($mouse | ForEach-Object { $_.what }) -join ',')'." }
    if ([double]$hover.priority -ne 1 -or [int]$hover.seen -ne 0) { throw "In $Step the mouse on the trap found nothing, or set something off." }
    if ($refused.clicked -ne $false -or [int]$refused.order -ne 0 -or [int]$refused.seen -ne 1 -or [string]@((Get-KmcPlanRow $Run $Step).result.attempts)[0].what -cne 'no skill' -or [string]@((Get-KmcPlanRow $Run $Step).result.attempts)[0].by -cne 'second') { throw "In $Step the order of the friend without Trickery was not refused." }
    foreach ($unit in @(@($mine, 0), @('second', 1))) {
        $id = Get-Walk $Step $unit[1] $unit[0]
        $cut = @(Get-Orders $Step $unit[0] | Where-Object { [int]$_.command -eq $id -and [string]$_.phase -ceq 'end' })
        if ($cut.Count -ne 1 -or [string]$cut[0].result -cne 'Interrupt' -or [int]$cut[0].f -lt [int]$click.frame -or [int]$cut[0].f - [int]$click.frame -gt 3) { throw "In $Step the walk of $($unit[0]) ended $(if ($cut.Count) { "with $($cut[0].result) in frame $($cut[0].f)" } else { 'never' }), not by the click in frame $($click.frame)." }
    }
    if ((Get-Gap $click.from[1] (Get-Stage $Step $(if ($Step -cin @('foot','riding')) { 'click' } else { 'again' })).to[1]) -gt 0.75) { throw "In $Step the friend went on." }
}
function Assert-Other([string]$Step) {
    $click = Get-Stage $Step 'click'; $r = (Get-KmcPlanRow $Run $Step).result
    $id = Get-Walk $Step 2 'secondMount'
    if ([int]@($click.walksClicked)[2] -ne $id -or (Get-Gap $click.from[2] $click.to[2]) -le 0.3) { throw "In $Step the click took the animal that was not selected off its walk." }
    if (@(Get-Orders $Step 'secondMount' | Where-Object { [int]$_.command -ne $id }).Count) { throw "In $Step the animal that was not selected got another order." }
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
