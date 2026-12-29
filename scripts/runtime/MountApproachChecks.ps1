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
    $one = @{}; foreach ($at in 'init','start','act','end','deliver','delivered','removed','settled') { $one[$at] = @($rows | Where-Object { [string]$_.at -ceq $at }) }
    if ($result.orders -ne 1 -or $one.init.Count -ne 1 -or $result.counted.requests -gt 1) { throw "$Step is not one order: $($result.orders) were made, $($result.counted.requests) requested." }
    $id = $result.order.id; if (-not (Test-KmcPlanInteger $id) -or $id -lt 1 -or @($rows | Where-Object { $null -ne (Get-KmcPlanField $_ 'order') -and $_.order -ne $id }).Count) { throw "$Step mixes two orders." }
    foreach ($at in 'start','act','end','settled') { if ($one[$at].Count -gt 1) { throw "$Step has $($one[$at].Count) rows '$at'." } }
    if ($one.settled.Count -ne 1 -or $result.order.finished -ne $true) { throw "$Step did not settle." }
    if ($one.deliver.Count -gt 1 -or $one.delivered.Count -ne $one.deliver.Count) { throw "$Step was delivered $($one.deliver.Count) times." }
    foreach ($row in @($one.deliver) + @($one.delivered)) { if ($row.caster -cne $Run.units.rider.id -or $row.target -cne $Run.units.riderMount.id) { throw "$Step was delivered for somebody else." } }
    $first = $rows[0]; if ($first.mounted -ne $false -or $first.paused -ne $false) { throw "$Step was not clicked by a rider on foot in running time." }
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
    if ($long - $straight -gt 0.3) { throw "$Step went $([Math]::Round($long, 2)) m for $([Math]::Round($straight, 2)): the lane was not clear." }
    $init = $one.init[0]; $start = $(if ($one.start.Count) { $one.start[0] })
    if ((Get-MountNumber $first 'apart' $Step) - (Get-MountNumber $first 'legal' $Step) -lt 2) { throw "$Step began $($first.apart) m away: already next to the companion." }
    if ((Get-MountNumber $init 'radius' $Step) -gt (Get-MountNumber $init 'legal' $Step)) { throw "$Step kept a distance of $($init.radius) m, more than the legal $($init.legal)." }
    return [pscustomobject]@{ step = $Step; result = $result; rows = $rows; walk = $walk; first = $first; init = $init; start = $start; deliver = $(if ($one.deliver.Count) { $one.deliver[0] }); delivered = $(if ($one.delivered.Count) { $one.delivered[0] }); removed = @($one.removed); settled = $one.settled[0]; long = $straight }
}
# What was measured, whether the order got its rider up or not.
function Write-MountWalk($W) {
    foreach ($row in @($W.first, $W.init, (Get-KmcPlanField $W 'changed'), $W.start, $W.deliver, $W.settled | Where-Object { $null -ne $_ })) {
        "    $($W.step) $($row.at) f$($row.f) $($row.s) s: $($row.rider.size) $($row.rider.body) on $($row.mount.size) $($row.mount.body), drawn $($row.rider.drawn)/$($row.mount.drawn), apart $($row.apart), legal $($row.legal), kept $(Get-KmcPlanField $row 'radius'), moving $($row.moving)"
    }
    "    $($W.step): $($W.result.order.result), acted $($W.result.order.acted), mounted $($W.result.mounted), refusal $(Get-KmcPlanField $W.result.refusal 'reason'), rider's actions $(@($W.first.rider.actions) -join '/') to $(@($W.settled.rider.actions) -join '/')"
}
function Assert-MountSizes($Row, [string]$Rider, [string]$Mount, [string]$What) { if ([string]$Row.rider.size -cne $Rider -or [string]$Row.mount.size -cne $Mount) { throw "$What has a $($Row.rider.size) rider and a $($Row.mount.size) companion, not $Rider and $Mount." } }
# Where on the way the effect ended: after the click and real walking, before the order began, still too far away for either body. Else the run decides nothing.
function Get-MountChange($W, [string]$Unit, [string]$Fact, [switch]$Taken) {
    $held = Get-MountFact $W.first.$Unit $Fact; if ($null -eq $held) { throw "Not exercised: $($W.step) was clicked without the effect." }
    $without = @($W.rows | Where-Object { $null -eq (Get-MountFact $_.$Unit $Fact) }); if (-not $without.Count) { throw "Not exercised: in $($W.step) the effect outlived the order." }
    $row = $without[0]; $at = [Array]::IndexOf($W.rows, $row)
    if ($at -ge $W.walk.Count -or $row.started -ne $false -or $row.acted -ne $false) { throw "Not exercised: in $($W.step) the effect ended when the order had begun." }
    if (@($W.rows | Select-Object -Skip $at | Where-Object { $null -ne (Get-MountFact $_.$Unit $Fact) }).Count) { throw "$($W.step) shows the effect again." }
    $walked = Get-MountApart $row.rider.where $W.first.rider.where
    if ($walked -lt 0.3 -or @($W.rows[0..$at] | Where-Object { $_.moving -eq $true }).Count -eq 0) { throw "Not exercised: in $($W.step) the effect ended before the rider walked." }
    if ([double]$row.apart -le [double]$W.first.legal -or [double]$row.apart -le [double]$W.init.radius) { throw "Not exercised: in $($W.step) the effect ended $($row.apart) m away, within reach." }
    if ($Taken) { if ($W.removed.Count -ne 1) { throw "In $($W.step) the plan took nothing away." } }
    else {
        if ($W.removed.Count -or $null -ne (Get-KmcPlanField $W.result 'removed')) { throw "In $($W.step) the effect was taken away." }
        # The game ended it, and not before its own time.
        $over = @(Get-KmcPlanEvents $Run $W.step 'buff-' @{ unit = $(if ($Unit -ceq 'mount') { 'riderMount' } else { $Unit }) } | Where-Object { (Get-KmcPlanGuid ([string]$_.buff)) -ceq $Fact })
        if ($over.Count -ne 1 -or $null -eq $held[2] -or [double]$row.s -lt [double]$held[2] - 0.001 -or [double]$over[0].t -lt [double]$held[2] - 0.01) { throw "In $($W.step) the effect did not run out by itself." }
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
# One Mount order costs its rider the same, whatever happened to their size: never less than the plain one, never more.
function Assert-MountCost($W, $Plain) {
    foreach ($i in 0..2) {
        $spent = [double]$W.settled.rider.actions[$i] - [double]$W.first.rider.actions[$i]; $due = [double]$Plain.settled.rider.actions[$i] - [double]$Plain.first.rider.actions[$i]
        if ([Math]::Abs($spent - $due) -gt 0.35) { throw "$($W.step) cost $spent s of action $i, the plain order $due s." }
        if ([double]$W.settled.mount.actions[$i] - [double]$W.first.mount.actions[$i] -gt 0.001 + [Math]::Max(0.0, [double]$Plain.settled.mount.actions[$i] - [double]$Plain.first.mount.actions[$i])) { throw "$($W.step) cost the companion action $i." }
    }
}
