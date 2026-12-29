# One traced Mount order of a native plan (Diagnostics/MountApproachTrace.cs), judged from its own rows: the distance the order kept, the distance its delivery
# asked for, and when a size effect ended between the two. Dot-sourced by a plan's assertions with $Run; what cannot decide the question is refused by name.
$script:MountEnlarge = '4f139d125bb602f48bfaec3d3e1937cb'; $script:MountGrowth = '3fca5d38053677044a7ffd9a872d3a0a'
function Get-MountNumber($Of, [string]$Name, [string]$What) {
    $value = Get-KmcPlanField $Of $Name
    if (-not (Test-KmcPlanNumber $value) -or [double]::IsNaN([double]$value) -or [double]::IsInfinity([double]$value)) { throw "$What does not say $Name." }
    return [double]$value
}
function Get-MountFact($Unit, [string]$Fact) { $held = @($Unit.facts | Where-Object { [string]@($_)[0] -ceq $Fact }); if ($held.Count -gt 1) { throw 'One effect is held twice.' }; if ($held.Count) { return ,@($held[0]) }; return $null }
function Get-MountApart($A, $B) { $x = [double]$A[0] - [double]$B[0]; $z = [double]$A[2] - [double]$B[2]; return [Math]::Sqrt($x * $x + $z * $z) }
# The rows that show the walk, checked for being one order of this rider for this mount, over open ground to an animal that stands still.
function Get-MountWalk([string]$Step) {
    $result = (Get-KmcPlanRow $Run $Step).result; $rows = @(Get-KmcPlanField $result 'trace')
    if ($rows.Count -lt 5 -or [string]$rows[0].at -cne 'click') { throw "$Step holds no trace." }
    if ($result.dropped -ne 0) { throw "$Step lost $($result.dropped) rows of its trace." }
    for ($i = 1; $i -lt $rows.Count; $i++) { if ([int]$rows[$i].f -lt [int]$rows[$i - 1].f -or [double]$rows[$i].s -lt [double]$rows[$i - 1].s) { throw "$Step has rows out of order." } }
    $one = @{}; foreach ($at in 'init','start','act','deliver','admit','delivered','end','removed','settled') { $one[$at] = @($rows | Where-Object { [string]$_.at -ceq $at }) }
    if ($result.orders -ne 1 -or $one.init.Count -ne 1 -or $result.counted.requests -gt 1) { throw "$Step is not one order: $($result.orders) were made, $($result.counted.requests) requested." }
    $id = $result.order.id; if (-not (Test-KmcPlanInteger $id) -or $id -lt 1 -or @($rows | Where-Object { $null -ne (Get-KmcPlanField $_ 'order') -and $_.order -ne $id }).Count) { throw "$Step mixes two orders." }
    foreach ($at in 'start','act','admit','end','settled') { if ($one[$at].Count -gt 1) { throw "$Step has $($one[$at].Count) rows '$at'." } }
    # The one order as the mod admitted it at the click: this rider, this companion, its own control and the relationship generation of that moment.
    $mine = Get-KmcPlanField $result.order 'admitted'
    if ($null -eq $mine -or $mine.order -ne $id -or [string]::IsNullOrEmpty([string]$mine.control) -or $mine.caster -cne $Run.units.rider.id -or $mine.target -cne $Run.units.riderMount.id -or
        $mine.type -cne 'Move' -or [string]$mine.ability -cnotmatch '^[0-9a-f]{32}$' -or -not (Test-KmcPlanInteger $mine.generation)) { throw "$Step does not say who was admitted at the click: $(ConvertTo-Json $mine -Compress)" }
    if ($one.settled.Count -ne 1 -or $result.order.finished -ne $true -or $result.order.over -ne $true -or $rows[-1].at -cne 'settled') { throw "$Step did not settle." }
    # Until it is over the order itself holds the rider's Move slot: another command there walks for somebody else.
    $begun = [Array]::IndexOf($rows, $one.init[0])
    for ($i = $begun + 1; $i -lt $rows.Count; $i++) { if ((Get-KmcPlanField $rows[$i] 'finished') -eq $false -and (Get-KmcPlanField $rows[$i] 'slot') -ne $id) { throw "$Step lost the rider's Move slot to $(Get-KmcPlanField $rows[$i] 'slot') before it was over." } }
    # What was delivered came out of this very order's own process, once; without a process there is nothing to deliver.
    if ($one.deliver.Count -gt 1 -or $one.delivered.Count -ne $one.deliver.Count) { throw "$Step was delivered $($one.deliver.Count) times." }
    foreach ($row in @($one.deliver) + @($one.admit) + @($one.delivered)) { if ($row.caster -cne $Run.units.rider.id -or $row.target -cne $Run.units.riderMount.id) { throw "$Step was delivered for somebody else." } }
    foreach ($row in @($one.deliver) + @($one.delivered)) { if ($row.own -ne $true) { throw "$Step shows the delivery of another order." } }
    foreach ($row in $one.admit) { if ($row.control -cne $mine.control) { throw "$Step was carried out for the control $($row.control), not $($mine.control)." } }
    $process = Get-KmcPlanField $one.settled[0] 'process'
    if ($null -eq $process) { if ($one.deliver.Count -or $result.counted.bindings -ne 0) { throw "$Step was delivered without a process of its own." } }
    elseif (@($process).Count -ne 2 -or @($process)[1] -ne $true -or $one.deliver.Count -ne 1 -or $result.counted.bindings -ne 1) { throw "$Step was read before its own process had ended or delivered." }
    # A refusal counts only as the answer to this delivery.
    if ($one.delivered.Count -and $one.delivered[0].accepted -ne $true) {
        $said = Get-KmcPlanField $one.delivered[0] 'refusal'
        if ($null -eq $said -or $said.kind -cne 'MountCompanion' -or $said.caster -cne $mine.caster -or $said.target -cne $mine.target -or $null -eq $result.refusal -or $result.refusal.own -ne $true -or $result.refusal.reason -cne $said.reason) { throw "$Step was turned down without a refusal of its own." }
    } elseif ($null -ne $result.refusal) { throw "$Step carries a refusal that is not its own: $($result.refusal.reason)" }
    $first = $rows[0]; if ($first.mounted -ne $false -or $first.paused -ne $false) { throw "$Step was not clicked by a rider on foot in running time." }
    # The game measures the way from the models: one that stands elsewhere than its unit walks another way (run 52563603264).
    foreach ($unit in 'rider','mount') { $model = Get-KmcPlanField $first.$unit 'model'; if ($null -eq $model -or (Get-MountApart $model $first.$unit.where) -gt 0.05) { throw "Not exercised: at the click of $Step the $unit's model stood elsewhere than the $unit." } }
    # Up to the delivery. Once they are up, the pair's places say nothing about the walk.
    $end = if ($one.deliver.Count) { [Array]::IndexOf($rows, $one.deliver[0]) } else { [Array]::IndexOf($rows, $one.settled[0]) }
    $walk = @($rows[0..$end])
    foreach ($row in $walk) {
        if ((Get-MountApart $row.mount.where $first.mount.where) -gt 0.05) { throw "$Step let the companion move." }
        if ($row.sight -ne $true) { throw "$Step lost the line of sight." }
        if ($row.paused -ne $false) { throw "$Step was paused." }
    }
    $long = 0.0; for ($i = 1; $i -lt $walk.Count; $i++) { $long += Get-MountApart $walk[$i].rider.where $walk[$i - 1].rider.where }
    $straight = Get-MountApart $walk[$end].rider.where $first.rider.where
    # A rider who faces away turns about first, in a loop: the walks of run 52548734331 cost 0.36 to 0.37 m that way, all in their first half metre (the fifth faced the companion
    # and cost nothing). So the whole way may cost half a metre, the corner between turn and way included, and from half a metre on it has to be straight.
    $away = 0; while ($away -lt $end -and (Get-MountApart $walk[$away].rider.where $first.rider.where) -lt 0.5) { $away++ }
    $turn = 0.0; for ($i = 1; $i -le $away; $i++) { $turn += Get-MountApart $walk[$i].rider.where $walk[$i - 1].rider.where }
    $beside = $long - $straight; $bent = $long - $turn - (Get-MountApart $walk[$end].rider.where $walk[$away].rider.where)
    if ($beside -gt 0.5) { throw "$Step went $([Math]::Round($long, 2)) m for $([Math]::Round($straight, 2)): the way was not clear." }
    if ($bent -gt 0.3) { throw "$Step went $([Math]::Round($long, 2)) m for $([Math]::Round($straight, 2)), $([Math]::Round($bent, 2)) of them beside its way: the lane was not clear." }
    $init = $one.init[0]; $start = $(if ($one.start.Count) { $one.start[0] })
    if ((Get-MountNumber $first 'apart' $Step) - (Get-MountNumber $first 'legal' $Step) -lt 2) { throw "$Step began $($first.apart) m away: already next to the companion." }
    if ((Get-MountNumber $init 'radius' $Step) -gt (Get-MountNumber $init 'legal' $Step)) { throw "$Step kept a distance of $($init.radius) m, more than the legal $($init.legal)." }
    return [pscustomobject]@{ step = $Step; result = $result; rows = $rows; walk = $walk; first = $first; init = $init; start = $start; act = $(if ($one.act.Count) { $one.act[0] }); end = $(if ($one.end.Count) { $one.end[0] }); admitted = $mine; deliver = $(if ($one.deliver.Count) { $one.deliver[0] }); delivered = $(if ($one.delivered.Count) { $one.delivered[0] }); removed = @($one.removed); settled = $one.settled[0]; long = $straight }
}
# What was measured, whether the order got its rider up or not.
function Write-MountWalk($W) {
    foreach ($row in @($W.first, $W.init, (Get-KmcPlanField $W 'changed'), $W.start, $W.deliver, $W.settled | Where-Object { $null -ne $_ })) {
        "    $($W.step) $($row.at) f$($row.f) $($row.s) s: $($row.rider.size) $($row.rider.body) on $($row.mount.size) $($row.mount.body), drawn $($row.rider.drawn)/$($row.mount.drawn), apart $($row.apart), legal $($row.legal), kept $(Get-KmcPlanField $row 'radius'), moving $($row.moving)"
    }
    "    $($W.step): order $($W.admitted.order), control $($W.admitted.control), generation $($W.admitted.generation) at the click, ended by $(@(Get-KmcPlanField $W.end 'by') -join ' < ')"
    if ($null -ne $W.act) { "    $($W.step): the walk took the move action from $($W.first.rider.actions[1]) to $($W.act.rider.actions[1]) and the turn's time moved from $(Get-KmcPlanField $W.first 'moved') to $(Get-KmcPlanField $W.act 'moved'); the order itself took it to $(if ($null -ne $W.deliver) { $W.deliver.rider.actions[1] } else { 'nothing seen' })" }
    "    $($W.step): $($W.result.order.result), acted $($W.result.order.acted), mounted $($W.result.mounted), refusal $(Get-KmcPlanField $W.result.refusal 'reason'), rider's actions $(@($W.first.rider.actions) -join '/') to $(@($W.settled.rider.actions) -join '/')"
}
function Assert-MountSizes($Row, [string]$Rider, [string]$Mount, [string]$What) { if ([string]$Row.rider.size -cne $Rider -or [string]$Row.mount.size -cne $Mount) { throw "$What has a $($Row.rider.size) rider and a $($Row.mount.size) companion, not $Rider and $Mount." } }
# Where on the way the effect ended. The run decides something only if a row shows the rider under way with the effect still held, the next row shows it gone with the
# order still pending and too far away for either body, and the game's own event lies between the two. Else it is not exercised, whatever the outcome.
function Get-MountChange($W, [string]$Unit, [string]$Fact, [switch]$Taken) {
    $held = Get-MountFact $W.first.$Unit $Fact; if ($null -eq $held) { throw "Not exercised: $($W.step) was clicked without the effect." }
    $without = @($W.rows | Where-Object { $null -eq (Get-MountFact $_.$Unit $Fact) }); if (-not $without.Count) { throw "Not exercised: in $($W.step) the effect outlived the order." }
    $row = $without[0]; $at = [Array]::IndexOf($W.rows, $row); $prior = $W.rows[$at - 1]
    if ($at -ge $W.walk.Count -or (Get-KmcPlanField $row 'started') -ne $false -or $row.acted -ne $false -or $row.finished -ne $false) { throw "Not exercised: in $($W.step) the effect ended when the order had begun or was over." }
    if (@($W.rows | Select-Object -Skip $at | Where-Object { $null -ne (Get-MountFact $_.$Unit $Fact) }).Count) { throw "$($W.step) shows the effect again." }
    $walked = Get-MountApart $prior.rider.where $W.first.rider.where
    if ($walked -lt 0.3 -or $prior.moving -ne $true -or (Get-KmcPlanField $prior 'started') -ne $false -or $prior.finished -ne $false) { throw "Not exercised: $($W.step) shows no walking under the effect ($([Math]::Round($walked, 2)) m before it ended)." }
    if ([int]$row.f - [int]$prior.f -gt 6) { throw "Not exercised: in $($W.step) $([int]$row.f - [int]$prior.f) frames lie around the end of the effect." }
    if ([double]$row.apart -le [double]$W.first.legal -or [double]$row.apart -le [double]$W.init.radius) { throw "Not exercised: in $($W.step) the effect ended $($row.apart) m away, within reach." }
    if ($Taken) {
        $took = Get-KmcPlanField $W.result 'removed'
        if ($W.removed.Count -ne 1 -or $null -eq $took -or $took.injected -ne $true) { throw "In $($W.step) the plan took nothing away." }
        if ([string]$prior.at -cne 'held' -or [int]$prior.f -ne [int]$took.f) { throw "Not exercised: $($W.step) does not show the moment before the plan took the effect." }
        if ([int]$took.f -lt [int]$prior.f -or [int]$took.f -gt [int]$row.f) { throw "In $($W.step) the effect went at another moment than the plan took it." }
    }
    else {
        if ($W.removed.Count -or $null -ne (Get-KmcPlanField $W.result 'removed')) { throw "In $($W.step) the effect was taken away." }
        # The game ended it, not before its own time, and between those two rows.
        $over = @(Get-KmcPlanEvents $Run $W.step 'buff-' @{ unit = $(if ($Unit -ceq 'mount') { 'riderMount' } else { $Unit }) } | Where-Object { (Get-KmcPlanGuid ([string]$_.buff)) -ceq $Fact })
        if ($over.Count -ne 1 -or $null -eq $held[2] -or [double]$row.s -lt [double]$held[2] - 0.001 -or [double]$over[0].t -lt [double]$held[2] - 0.01) { throw "In $($W.step) the effect did not run out by itself." }
        if ([int]$over[0].f -lt [int]$prior.f -or [int]$over[0].f -gt [int]$row.f) { throw "In $($W.step) the game ended the effect in frame $($over[0].f), the trace between $($prior.f) and $($row.f)." }
    }
    $W | Add-Member -NotePropertyName changed -NotePropertyValue $row; return $row
}
# The one order put its rider up, on the pair this very order made, and was asked for once.
function Assert-MountUp($W) {
    $r = $W.result; $what = $W.step
    if ($null -eq $W.deliver) { throw "$what ended as $($r.order.result) without a delivery, $($W.settled.apart) m away." }
    if ($W.deliver.adjacent -ne $true -or $W.delivered.accepted -ne $true) { throw "$what was delivered $($W.deliver.apart) m away, where $($W.deliver.legal) m are legal: the order had kept $($W.deliver.radius) m. Refusal: $(Get-KmcPlanField $r.refusal 'reason')" }
    if ($r.mounted -ne $true -or $W.settled.mounted -ne $true -or $r.order.result -cne 'Success' -or $r.order.acted -ne $true -or $null -ne $r.refusal) { throw "$what did not mount: $($r.order.result), $(Get-KmcPlanField $r.refusal 'reason')" }
    if ($r.counted.requests -ne 1 -or $r.counted.accepted -ne 1 -or $r.counted.rejected -ne 0 -or $r.counted.refused -ne 0) { throw "$what was counted as $(ConvertTo-Json $r.counted -Compress)." }
    Assert-KmcPlanMountRecord $r.pair $Run.units.rider.id $Run.units.riderMount.id
}
# The companion became too small on the way: the control allowed the order until then and refuses it for the size ever after. Two ends prove that this ended it.
# Either the game's own question to a begun order (UnitUseAbility.OnTick: not acted and no longer a legal target) stopped it unacted, or its delivery was refused for the size.
function Assert-MountTooSmall($W, $Change) {
    $r = $W.result; $what = $W.step; $at = [Array]::IndexOf($W.rows, $Change)
    if ($r.mounted -ne $false -or $W.settled.mounted -ne $false -or $r.counted.accepted -ne 0) { throw "$what mounted a companion that is not larger." }
    foreach ($row in @($W.rows[0..($at - 1)])) { if ($row.can -ne $true) { throw "$what was not allowed before the size changed: $(Get-KmcPlanField $row 'why')" } }
    foreach ($row in @($W.rows | Select-Object -Skip $at)) { if ($row.can -ne $false -or [string](Get-KmcPlanField $row 'why') -cnotlike '*at least one size category larger*') { throw "$what is not refused for the size: $(Get-KmcPlanField $row 'why')" } }
    if ($null -eq $W.deliver) {
        $by = @(Get-KmcPlanField $W.end 'by')
        if ($null -eq $W.end -or $r.order.result -cne 'Interrupt' -or $r.order.acted -ne $false -or [Array]::IndexOf($W.rows, $W.end) -lt $at -or -not @($by | Where-Object { [string]$_ -cmatch '^(UnitUseAbility)?\.OnTick(_Patch\d+)?$' }).Count) { throw "$what ended as $($r.order.result) by $($by -join ' < '): that is no refusal for the size." }
        if ($r.counted.rejected -ne 0) { throw "$what counts a rejection nobody delivered." }
    } else {
        if ($W.delivered.accepted -ne $false -or [string]$r.refusal.reason -cnotlike '*at least one size category larger*') { throw "$what was refused for another reason: $($r.refusal.reason)" }
        if ($r.counted.rejected -ne 1) { throw "$what was refused once and counted $($r.counted.rejected) times." }
    }
    if ($r.counted.requests -ne 1 -or $r.counted.refused -ne 0) { throw "$what was counted as $(ConvertTo-Json $r.counted -Compress)." }
}
# The order kept the distance of its click although the rider became smaller, and was refused for just that, once.
function Assert-MountTooFar($W) {
    $r = $W.result; $what = $W.step
    foreach ($row in $W.walk) { $kept = Get-KmcPlanField $row 'radius'; if ($null -ne $kept -and [Math]::Abs([double]$kept - [double]$W.init.radius) -gt 0.0005) { throw "$what did not keep the distance of its click: $kept m, not $($W.init.radius)." } }
    if ($null -eq $W.deliver) { throw "$what ended as $($r.order.result) without a delivery, $($W.settled.apart) m away." }
    if ($W.deliver.adjacent -ne $false) { throw "Not exercised: $what was delivered $($W.deliver.apart) m away, within the legal $($W.deliver.legal) m." }
    if ($W.delivered.accepted -ne $false -or $r.mounted -ne $false -or $W.settled.mounted -ne $false -or $r.refusal.reason -cne 'Move next to your companion before mounting.') { throw "$what was not refused for the distance: $(Get-KmcPlanField $r.refusal 'reason')" }
    if ($r.counted.requests -ne 1 -or $r.counted.accepted -ne 0 -or $r.counted.rejected -ne 1 -or $r.counted.refused -ne 0) { throw "$what was counted as $(ConvertTo-Json $r.counted -Compress)." }
}
# What the game charged. In a turn the walk adds the same time to the turn's own TimeMoved and to the rider's move action, and an acted Mount order adds one move action (3 s): the
# game charges it after the order's act and before its delivery, so those two rows hold nothing else. Out of combat neither costs anything. The companion pays nothing, and no other action is touched;
# mounted before its own turn of the round it begins that turn with its rider's, once, as the game begins any turn: what it still owed from the round before is over then.
function Assert-MountSpending($W, [switch]$Turn) {
    $what = $W.step; $last = if ($null -ne $W.act) { $W.act } else { $W.settled }; $rider = { param($Row) @($Row.rider.actions | ForEach-Object { [double]$_ }) }
    if (($null -ne $W.deliver) -ne ($null -ne $W.act)) { throw "$what was delivered and charged differently." }
    $begun = @(if ($Turn) { Get-KmcPlanEvents $Run $what 'turn' @{ unit = 'riderMount'; phase = 'start' } })
    if ($begun.Count -gt 1) { throw "$what began $($begun.Count) turns of the companion." }
    if ($begun.Count) {
        $round = @($begun[0].turn)[0]
        if (@($Run.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -ceq 'riderMount' -and @($_.turn)[0] -eq $round }).Count -ne 1) { throw "$what gave the companion a second turn in round $round." }
    }
    foreach ($row in $W.rows) {
        if (@($row.combat).Count -ne 2 -or @($row.combat)[0] -ne [bool]$Turn) { throw "$what was $(if ($Turn) { 'not ' })in combat." }
        foreach ($i in 0, 2) { if ([Math]::Abs((& $rider $row)[$i] - (& $rider $W.first)[$i]) -gt 0.001) { throw "$what charged the rider's action $i." } }
        foreach ($i in 0..2) { $owes = [double]$row.mount.actions[$i]; if ([Math]::Abs($owes - [double]$W.first.mount.actions[$i]) -gt 0.001 -and -not ($begun.Count -and $row.mounted -eq $true -and $owes -eq 0)) { throw "$what charged the companion's action $i." } }
    }
    $walked = (& $rider $last)[1] - (& $rider $W.first)[1]; $order = if ($null -ne $W.act) { [Math]::Round((& $rider $W.deliver)[1] - (& $rider $W.act)[1], 4) } else { 0.0 }
    if ($null -ne $W.act -and [Array]::IndexOf($W.rows, $W.act) -ge [Array]::IndexOf($W.rows, $W.deliver)) { throw "$what was delivered before it acted." }
    if ($Turn) {
        $timed = (Get-MountNumber $last 'moved' $what) - (Get-MountNumber $W.first 'moved' $what)
        if ($walked -lt 0.1 -or [Math]::Abs($walked - $timed) -gt 0.01) { throw "$what walked for $timed s and was charged $walked s for it." }
        if ($null -ne $W.act -and [Math]::Abs($order - 3) -gt 0.001) { throw "$what was charged $order s for the order, not one move action." }
    } elseif ([Math]::Abs($walked) -gt 0.001 -or [Math]::Abs($order) -gt 0.001) { throw "$what was charged $walked s for walking and $order s for the order out of combat." }
    if ($null -ne $W.deliver -and [Math]::Abs((& $rider $W.settled)[1] - (& $rider $W.deliver)[1]) -gt 0.001) { throw "$what changed the rider's move action after its charge." }
}
