# One closed observer scope. Use only with a separately admitted, identity-checked
# step, unforced plan trace, matched roster and an independent display witness.
. (Join-Path $PSScriptRoot 'CrowdedTrajectory.ps1')
. (Join-Path $PSScriptRoot 'CrowdedReaction.ps1')

function Assert-KmcEncounterCoverage($Trace, [switch]$Recovery) {
    if ($Trace.recovery -isnot [bool] -or $Trace.recovery -ne $Recovery.IsPresent -or $Trace.complete -isnot [bool] -or !$Trace.complete -or $Trace.error -or
        $Trace.rows.Count -gt 2048 -or $Trace.rows[0].kind -cne 'armed' -or !$Trace.foe -or
        !$Trace.rider -or !$Trace.mount -or !$Trace.foeKey -or !$Trace.riderKey -or !$Trace.horseKey -or
        @($Trace.rider,$Trace.mount,$Trace.foe | Sort-Object -Unique).Count -ne 3 -or
        @($Trace.riderKey,$Trace.horseKey,$Trace.foeKey | Sort-Object -Unique).Count -ne 3) {
        throw 'Incomplete encounter or ambiguous actors'
    }
    $start = $Trace.rows[0]
    $n = $count = $idle = 0
    $tick = $null
    $last = $null
    $f = $start.f
    foreach ($row in $Trace.rows) {
        if ($row.n -ne (++$n) -or $row.f -lt $f -or $row.eventCount -lt $count -or
            $row.sim -isnot [bool] -or $row.sim -or $row.kind -ceq 'simulation' -or
            (Get-KmcCrowdedDistance $start.target $row.target -Spatial) -gt .01) { throw 'Broken or simulated encounter sequence' }
        $f = $row.f
        $count = $row.eventCount
        if ($row.kind -ceq 'enter') {
            if ($null -ne $tick -or ($null -ne $last -and $f -ne $last+1)) { throw 'Missing tick' }
            $tick = $f
        }
        if ($row.kind -cin 'enter','leave') {
            $w = $row.witness
            if ($w.valid -isnot [bool] -or !$w.valid -or $w.f -ne $f -or !$w.scene -or !$w.angle -or !$w.display -or
                !$w.fixture -or $w.pf2 -isnot [bool] -or $w.pf2 -ne $Recovery.IsPresent -or
                ($Recovery -and $w.mode -cne 'RT') -or (!$Recovery -and $w.mode -cne 'TB') -or $tick -ne $f) {
                throw 'Unqualified fixture, focus, display or frame'
            }
            if ($null -eq $last -and $row.kind -ceq 'enter') { $first = $w }
            foreach ($key in 'scene','angle','display','fixture') {
                if ($w.$key -cne $first.$key) { throw 'Changed observation conditions' }
            }
        }
        if ($row.kind -ceq 'leave') {
            $last = $f
            $tick = $null
            if ($row.idle -is [bool] -and $row.idle -and $count -eq $Trace.events.Count) { $idle++ } else { $idle = 0 }
        }
    }
    if ($null -ne $tick -or $count -ne $Trace.events.Count -or $idle -lt 3 -or
        $Trace.rows[-1].kind -cne 'leave') { throw 'Need terminal and two more quiet frames' }
    $seq = $Trace.firstEvent
    foreach ($e in $Trace.events) { if ($e.n -ne (++$seq)) { throw 'Plan event gap' } }
}

# Bind a paid ordinary swing independently of horse follow-ups and enemy reactions.
function Get-KmcEncounterSwing($Trace, [string]$TargetKey = $Trace.foeKey) {
    $attacks = @($Trace.events | Where-Object { $_.k -ceq 'attack' -and $_.by -ceq $Trace.riderKey })
    if ($attacks.Count -ne 1) { throw 'Missing or duplicate attack' }
    $hit = $attacks[0]
    if ($hit.opportunity -isnot [bool] -or $hit.opportunity -or
        $hit.charge -isnot [bool] -or $hit.charge -or !$TargetKey -or $hit.to -cne $TargetKey -or $hit.order -le 0 -or $hit.id -le 0) {
        throw 'Expected one ordinary rider rule'
    }
    $acts = @($Trace.events | Where-Object { $_.k -ceq 'command' -and $_.unit -ceq $Trace.riderKey -and
        $_.phase -ceq 'act' -and $_.action -ceq 'Standard' })
    if ($acts.Count -ne 1) { throw 'Missing or duplicate act' }
    $act = $acts[0]
    if ($act.command -ne $hit.order -or $act.result -cne 'Success' -or
        $act.to -cne $hit.to -or $act.paid.Count -ne 3 -or !(Test-KmcPlanNumber $act.paid[0]) -or $act.paid[0] -le 0 -or
        $act.f -ne $hit.f -or $act.n -le $hit.n) { throw 'Missing or duplicate paid rider act' }
    $starts = @($Trace.events | Where-Object { $_.k -ceq 'command' -and $_.unit -ceq $Trace.riderKey -and
        $_.phase -ceq 'start' -and $_.command -eq $hit.order })
    if ($starts.Count -ne 1 -or $starts[0].n -ge $hit.n -or
        ($Trace.recovery -and (Get-KmcPlanField $starts[0] 'turn')) -or
        (!$Trace.recovery -and $act.paid[0] -ne 6) -or
        !(Test-KmcPlanFirstSwing $starts[0] $act $act.paid[0])) { throw 'Wrong Standard price or start' }
    $cost = @($Trace.rows | Where-Object { $_.kind -cin 'paying','paid' -and $_.by -ceq $Trace.rider })
    if ($cost.Count -ne 2 -or $cost[0].kind -cne 'paying' -or $cost[1].kind -cne 'paid' -or
        $cost[0].command -ne $hit.order -or $cost[1].command -ne $hit.order -or
        $cost[0].standard -ne 0 -or $cost[1].standard -le 0) { throw 'Wrong cooldown command' }
    $movement = $Trace.rows[0].movement
    $previous = 0
    $debits = 0
    foreach ($row in $Trace.rows) {
        if (!(Test-KmcPlanNumber $row.standard) -or !($row.standard -ge 0) -or (!$Trace.recovery -and $row.standard -lt $previous) -or
            [double]::IsInfinity($row.standard)) { throw 'Unexplained Standard' }
        if ($Trace.recovery -and ($row.horseStandard -ne 0 -or $row.movement[0] -gt $movement[0] -or
            $row.movement[1] -gt $movement[1])) { throw 'Unexpected recovery debit' }
        $movement = $row.movement
        if ($row.standard -gt $previous) {
            if ($row.n -ne $cost[1].n -or ($row.order -ne $hit.order -and $row.standardSlot -ne $hit.order) -or
                [math]::Abs($row.standard - $act.paid[0]) -gt .00051) { throw 'Foreign Standard debit' }
            $debits++
        }
        $previous = $row.standard
    }
    if ($Trace.rows[0].standard -ne 0 -or $debits -ne 1) { throw 'Expected one Standard transition' }
    $hit
}

function Get-KmcEncounterPress($Trace) {
    Assert-KmcEncounterCoverage $Trace
    if ($Trace.reaction -isnot [bool] -or $Trace.reaction -or $Trace.mounted -isnot [bool]) { throw 'Not a physical step' }
    $rows = $Trace.rows
    $edges = @($rows | Where-Object { $_.kind -ceq 'leave' -and (Get-KmcPlanField $_ 'edge') })
    if ($edges.Count -ne 2 -or $edges[0].edge -cne 'down' -or $edges[1].edge -cne 'up') { throw 'Expected one press' }
    $down,$up = $edges
    $w = $down.witness
    foreach ($row in $rows) {
        if ($row.kind -ceq 'leave') {
            $proof = $row.witness
            if ($proof.source -cne 'hardware' -or !$proof.operator -or $proof.operator -cne $w.operator -or
                $proof.edge -cne (Get-KmcPlanField $row 'edge') -or
                ($proof.edge -and (!$proof.press -or $proof.press -cne $w.press))) { throw 'Missing independent physical edge' }
        }
        if ($row.n -ge $down.n -and $row.n -lt $up.n -and $row.kind -cin 'enter','leave' -and
            (!$row.held -or $row.handler -ne $down.handler -or $row.object -ne $down.object -or
             $row.stored -cne $down.stored -or (Get-KmcCrowdedDistance $row.point $down.point -Spatial) -gt .001)) {
            throw 'Changed stored press'
        }
    }
    if ($down.actor -cne $Trace.rider -or !$down.stored -or !$down.hover -or !$down.highlight -or $down.object -le 0 -or
        $down.handler -le 0 -or $down.handlerType -cne 'Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler' -or
        $up.held -or $up.f -le $down.f -or $up.f -ge $rows[-2].f) { throw 'Unbound click or settlement' }
    $predictions = @($rows | Where-Object { $_.n -lt $down.n -and $_.kind -cin 'clear','prediction' })
    if (!$predictions.Count -or $predictions[-1].kind -cne 'prediction' -or !$predictions[-1].exact -or
        $predictions[-1].by -cne $down.actor -or !$predictions[-1].to -or $predictions[-1].turn -ne $down.turn) {
        throw 'No live prediction'
    }
    $release = @($rows | Where-Object { $_.kind -cin 'native','paired','ignore','dispatch','handler','handled','dispatched' })
    $decision = @($release | Where-Object { $_.kind -ceq 'ignore' })
    if ($decision.Count -ne 1 -or $decision[0].ignored -isnot [bool]) { throw 'Missing final IgnoreClick' }
    $ignored = $decision[0].ignored
    $expected = if ($Trace.mounted -or $release[0].kind -ceq 'native') { 'native,paired,ignore' } else { 'ignore' }
    $blocked = !$ignored -and $release[-1].kind -ceq 'dispatched' -and
        $release[-1].accepted -is [bool] -and !$release[-1].accepted -and
        !@($release | Where-Object { $_.kind -ceq 'handler' }).Count
    if ($blocked) { $expected += ',dispatch,dispatched' }
    elseif (!$ignored) { $expected += ',dispatch,handler,handled,dispatched' }
    if (($release.kind -join ',') -cne $expected) { throw 'Missing or duplicate decision or dispatch' }
    foreach ($r in $release) {
        if (!$r.tick -or $r.f -ne $up.f -or $r.n -ge $up.n -or $r.turn -ne $down.turn -or
            $r.actor -cne $down.actor) { throw 'Foreign click' }
        if ($r.kind -cin 'handler','dispatch' -and ($r.simulate -isnot [bool] -or $r.simulate -or
            $r.object -ne $down.object -or $r.handler -ne $down.handler -or $r.to -cne $down.stored)) { throw 'Substituted handler' }
        if ($r.kind -ceq 'dispatch' -and ($r.button -ne 0 -or
            (Get-KmcCrowdedDistance $r.point $down.point -Spatial) -gt .001)) { throw 'Foreign release point' }
    }
    if ($release[0].kind -ceq 'native' -and ($release[0].ignored -isnot [bool] -or $release[1].ignored -ne $ignored)) { throw 'Ambiguous paired decision' }
    if (!$ignored -and !$blocked -and ($release[-1].accepted -isnot [bool] -or
        $release[-2].accepted -isnot [bool] -or $release[-2].accepted -ne $release[-1].accepted)) {
        throw 'Inconsistent stored handler return'
    }
    if ($blocked -and ($Trace.events.Count -or $rows[-1].sent -ne $down.sent -or
        $rows[-1].standard -ne $down.standard)) { throw 'Activity after blocked dispatch' }
    $result = [ordered]@{ scene=$w.scene; angle=$w.angle; press=$w.press; mounted=$Trace.mounted
        intended=$Trace.foe; key=$Trace.foeKey; stored=$down.stored; highlighted=$down.highlight; predicted=$predictions[-1].to
        ignored=$ignored; outcome='wrong-target'; order=0; automatic=0; followUps=@() }
    if ($down.stored -cne $Trace.foe) { return [pscustomobject]$result }
    if ($down.highlight -cne $Trace.foe -or $predictions[-1].to -cne $Trace.foe -or $down.hover -cne $Trace.foe) {
        $result.outcome = 'preview-mismatch'
        return [pscustomobject]$result
    }
    $end = $rows[-1]
    if ($ignored -or !$release[-1].accepted) {
        if (@($Trace.events | Where-Object { $_.k -ceq 'attack' }).Count -or
            @($rows | Where-Object { $_.standard -ne $down.standard -or $_.order -or $_.live -or
                $_.intents -ne $down.intents -or $_.sent -ne $down.sent }).Count) { throw 'Activity after refusal' }
        $result.outcome = if ($down.standard -gt 0) { 'spent' } else { 'rejected' }
        return [pscustomobject]$result
    }
    $hit = Get-KmcEncounterSwing $Trace
    $owned = @($rows | Where-Object { $_.n -gt $decision[0].n -and $_.eventCount -lt ($hit.n-$Trace.firstEvent) -and
        (($_.order -eq $hit.order -and $_.owner -ceq $Trace.rider -and $_.victim -ceq $Trace.foe) -or
        (!$Trace.mounted -and $_.standardSlot -eq $hit.order -and $_.onFootTarget -ceq $Trace.foe)) })
    if (!$owned.Count -or ($Trace.mounted -and ($end.intents -ne $down.intents+1 -or $end.sent -ne $down.sent+1))) {
        throw 'Missing exact dispatch to ordinary attack'
    }
    if ($Trace.mounted -and ($end.mountSent -lt $down.mountSent -or $end.mountSent -gt $down.mountSent+1 -or
        $end.auto -lt $down.auto -or $end.auto -gt $down.auto+1)) { throw 'Unexpected secondary dispatch' }
    $carrier = 0
    $firstMotion = $null
    $body = if ($Trace.mounted) { 'horse' } else { 'rider' }
    foreach ($row in $rows) {
        if ($row.eventCount -ge $hit.n-$Trace.firstEvent) { break }
        if ($Trace.mounted -and $row.live) {
            if (!$row.slot -or $row.slot -ne $row.carrier -or ($carrier -and $carrier -ne $row.slot) -or
                $row.owner -cne $Trace.rider -or $row.victim -cne $Trace.foe -or $row.order -ne $hit.order) {
                throw 'Foreign carrier during press'
            }
            $carrier = $row.slot
        }
        if ($firstMotion) { continue }
        if ((Get-KmcCrowdedDistance $row.$body $down.$body) -le .05) { continue }
        if ($row.n -le $decision[0].n -or ($Trace.mounted -and
            (!$row.live -or !$row.slot -or $row.slot -ne $row.carrier -or $row.order -ne $hit.order -or
            $row.owner -cne $Trace.rider -or $row.victim -cne $Trace.foe))) { throw 'Unowned first movement' }
        $firstMotion = $row.n
    }
    $result.firstMotion = $firstMotion
    $result.order = $hit.order
    $result.outcome = 'paid'
    $result.followUps = @($Trace.events | Where-Object { $_.k -ceq 'attack' -and $_.by -ceq $Trace.horseKey })
    foreach ($follow in $result.followUps) {
        if (!$Trace.mounted -or $follow.n -le $hit.n -or $follow.order -eq $hit.order -or $follow.order -le 0 -or
            $follow.to -cne $hit.to -or $follow.opportunity -isnot [bool] -or $follow.opportunity -or $follow.charge) {
            throw 'Ambiguous mount follow-up'
        }
    }
    if ($Trace.mounted) { $result.automatic = $end.auto - $down.auto }
    [pscustomobject]$result
}

function Assert-KmcEncounterComparison($Angles, $Assigned, $Foot) {
    if ($Angles.Count -ne 2 -or $Foot.Count -ne 2 -or $Assigned.Count -ne 2) { throw 'Need two matched triads' }
    $results = foreach ($i in 0,1) {
        $a = Get-KmcEncounterPress $Angles[$i]
        $b = Get-KmcEncounterPress $Foot[$i]
        $control = $Assigned[$i]
        if (!$a.mounted -or $b.mounted -or $a.scene -cne $b.scene -or $a.scene -cne $control.scene -or
            $a.key -cne $b.key -or $a.key -cne $control.foeKey -or $a.angle -cne $b.angle -or $a.angle -cne $control.angle -or $control.result.inputKind -cne 'assigned' -or
            $control.result.assignedTarget -cne $control.foe -or $control.result.intentStarts -ne 1) { throw 'Unmatched controls' }
        Assert-KmcOrdinaryClick $control.result $true $control.rider
        [pscustomobject]@{ mounted=$a; foot=$b; assigned=$control.foe }
    }
    if ($results[0].mounted.angle -ceq $results[1].mounted.angle -or $results[0].mounted.scene -cne $results[1].mounted.scene -or
        @($results.mounted.press + $results.foot.press | Sort-Object -Unique).Count -ne 4) { throw 'Reused or mismatched observation' }
    $results
}

# A separate chronology. Never splice multiple moves into a single-carrier PASS.
# The first useful movement must follow one or two stationary failed routes.
function Get-KmcEncounterRecovery($Trace) {
    Assert-KmcEncounterCoverage $Trace -Recovery
    $hit = Get-KmcEncounterSwing $Trace
    $attempts = @()
    $open = $null
    $stop = $Trace.rows[0].horse
    $success = $false
    foreach ($row in $Trace.rows) {
        $move = Get-KmcPlanField $row 'move'
        $owned = $row.order -eq $hit.order -and $row.owner -ceq $Trace.rider -and $row.victim -ceq $Trace.foe
        if ($row.order -and !$owned) { throw 'Changed attack' }
        if ($null -eq $open -and ($row.live -or (Get-KmcCrowdedDistance $row.horse $stop -Spatial) -gt .001)) {
            throw 'Unowned travel or live slot outside attempt'
        }
        if ($move) {
            if (!$owned -or $row.owned -isnot [bool] -or !$row.owned -or $row.by -cne $Trace.mount -or
                $row.command -ne $move -or $move -le 0 -or $success) { throw 'Foreign carrier' }
            Assert-KmcCrowdedPosition $row.destination
            if ($row.kind -ceq 'run') {
                if ($null -ne $open -or $attempts.Count -ge 3 -or
                    @($attempts | Where-Object { $_.id -eq $move -or
                        (Get-KmcCrowdedDistance $_.destination $row.destination -Spatial) -le .001 }).Count) {
                    throw 'Duplicate, overlapping or excess attempt'
                }
                $open = [pscustomobject]@{ id=$move; order=$row.order; owner=$row.by; destination=$row.destination
                    start=$row.horse; travel=0; admitted=$false; stop=$null; result=$null; end=0 }
            }
            if ($null -eq $open -or $open.id -ne $move -or
                (Get-KmcCrowdedDistance $row.destination $open.destination -Spatial) -gt .001) { throw 'Changed move or goal' }
            if ($row.kind -ceq 'ran') {
                if ($open.admitted -or !$row.live -or $row.slot -ne $move -or $row.executor -cne $Trace.mount) {
                    throw 'Missing exact mount admission'
                }
                $open.admitted = $true
            }
        }
        if ($null -eq $open) { continue }
        if (!$owned -or $row.carrier -ne $open.id -or ($row.live -and $row.slot -ne $open.id) -or
            $row.eventCount -ge $hit.n-$Trace.firstEvent) { throw 'Lost carrier before end' }
        $travel = Get-KmcCrowdedDistance $open.start $row.horse -Spatial
        if ($travel -gt $open.travel) {
            if (!$open.admitted -or (!$row.live -and !($move -and $row.kind -ceq 'end'))) { throw 'Motion outside live move' }
            $open.travel = $travel
        }
        if (!$move -or $row.kind -cne 'end') { continue }
        if (!$open.admitted -or $row.finished -isnot [bool] -or !$row.finished -or $row.live -or $row.executor -cne $Trace.mount) {
            throw 'Missing finished carrier'
        }
        $open.stop = $stop = $row.horse
        $open.result = $row.result
        $open.end = $row.n
        if ($row.result -ceq 'Fail') {
            if ($open.travel -gt .001) { throw 'Partial failure needs its own comparison' }
        } elseif ($row.result -ceq 'Success' -or ($row.result -ceq 'Interrupt' -and $row.inRange -is [bool] -and $row.inRange)) {
            if (!$attempts.Count -or $open.travel -le .05) { throw 'Need a retry with actual travel' }
            $success = $true
        } else { throw 'Ambiguous stop' }
        $attempts += $open
        $open = $null
    }
    $gates = @($Trace.rows | Where-Object { $_.order -eq $hit.order -and $_.gate })
    if (!$gates.Count -or $gates[0].gate -cne 'OutsideNativeDistance' -or $gates[0].firstAdapter -cne 'enabled' -or
        !($gates[0].firstMinimum -gt 0) -or !$gates[0].shifted -or !$gates[0].inRange -or
        !$gates[0].directSight -or $gates[-1].strikeGate -cne 'Admitted') { throw 'Missing recovery gates' }
    if (!$success -or $null -ne $open -or !$Trace.mounted -or $Trace.reaction) { throw 'Missing recovery' }
    [pscustomobject]@{ attempts=$attempts; attack=$hit.id; order=$hit.order }
}

# Compare the same moving pair against one named hostile. This measures the
# maintained native threat list. Sight and eligibility still need scene controls.
function Get-KmcEncounterDeparture($Trace, [string]$Step, [ValidateSet('rest','inside','step','spent','exit')]$Case) {
    Assert-KmcEncounterCoverage $Trace
    if (!$Trace.reaction -or !$Trace.mounted -or !$Step -or
        @($Trace.events | Where-Object { $_.step -cne $Step }).Count) { throw 'Wrong departure scope' }
    $start = $Trace.rows[0]
    $move = $attack = 0
    $pursued = $victim = $null
    $cross = 0
    $stepBefore = $start.movement[3]
    $count = $start.left
    $requests = @($Trace.rows | Where-Object { $_.kind -ceq 'request' })
    if (!(Test-KmcPlanInteger $count) -or $count -lt 0 -or ($count -eq 0) -ne ($Case -ceq 'spent') -or
        !(Test-KmcPlanNumber $stepBefore) -or !$start.threatRider -or $requests.Count -gt 1) { throw 'Unqualified threat baseline' }
    foreach ($row in $Trace.rows) {
        if ($row.threatRider -isnot [bool] -or $row.threatHorse -isnot [bool] -or !(Test-KmcPlanInteger $row.left) -or
            !(Test-KmcPlanNumber $row.movement[3])) { throw 'Missing threat or counters' }
        if ($row.live) {
            if ($row.order -le 0 -or ($attack -and $row.order -ne $attack) -or
                $row.slot -le 0 -or $row.slot -ne $row.carrier -or ($move -and $row.slot -ne $move) -or
                $row.owner -cne $Trace.rider -or $row.actor -cne $start.actor -or $row.turn -ne $start.turn) {
                throw 'Foreign departure'
            }
            $move = $row.slot
            $attack = $row.order
            if (!$row.victim -or !$row.victimKey -or ($pursued -and ($pursued -cne $row.victimKey -or $victim -cne $row.victim))) {
                throw 'Changed departure target'
            }
            $pursued = $row.victimKey
            $victim = $row.victim
        }
        if ($row.threatRider) {
            if ($cross) { throw 'Re-entry' }
        } elseif (!$cross) {
            if (!$move -or !$row.live -or (Get-KmcCrowdedDistance $row.horse $start.horse) -le .05 -or
                ($row.movement[3] -gt $stepBefore) -ne ($Case -ceq 'step')) { throw 'Unverified crossing or step' }
            $cross = $row.n
        }
        if ($row.kind -ceq 'request') {
            if ($row.by -cne $Trace.foe -or $row.to -cne $Trace.rider -or $row.request -le 0 -or
                $row.accepted -isnot [bool] -or $row.before -ne $count -or !$row.live -or
                $row.after -ne ($count - [int]$row.accepted) -or
                ($row.accepted -and $row.veto -cne '-') -or (!$row.accepted -and $row.veto -cnotin
                    'mounted-combat-guard','native-eligibility-or-another-patch')) { throw 'Foreign or unbound request' }
            $count = $row.after
        }
        if ($row.left -ne $count) { throw 'Unexplained reaction debit or replenishment' }
    }
    $travel = @($Trace.rows | Where-Object { (Get-KmcCrowdedDistance $_.horse $start.horse) -gt .05 })
    if (($Case -ceq 'rest' -and ($move -or $travel.Count)) -or
        ($Case -cne 'rest' -and (!$move -or !$travel.Count))) { throw 'Missing departure movement control' }
    if (($Case -cin 'rest','inside') -ne (!$cross) -or ($requests.Count -and
        (!$cross -or [math]::Abs($Trace.rows[$cross-1].f - $requests[0].f) -gt 1))) { throw 'Wrong threat transition' }
    $answer = $null
    $refusal = 'no request'
    if ($Case -ceq 'exit') {
        if (!$requests.Count -or !$requests[0].accepted) { throw 'No accepted hostile request' }
        $run = [pscustomobject]@{ steps=@(@{id=$Step}); events=$Trace.events }
        $answer = Get-KmcCrowdedReaction $run $Step $Trace.foeKey $Trace.riderKey
        if ($answer.remaining -ne $count -or $answer.before -ne $start.left) { throw 'Unmatched hostile debit' }
        $refusal = $null
    } else {
        if ($count -ne $start.left -or @($Trace.events | Where-Object { $_.k -ceq 'aoo' -or
            ($_.k -ceq 'attack' -and $_.opportunity) -or ($_.k -ceq 'command' -and $_.type -ceq 'UnitAttackOfOpportunity') }).Count) {
            throw 'Reaction in negative control'
        }
        if ($requests.Count) { $refusal = $requests[0].veto }
    }
    $swings = @($Trace.events | Where-Object { $_.k -ceq 'attack' -and $_.by -ceq $Trace.riderKey })
    if (@($swings | Where-Object { $_.opportunity -isnot [bool] -or $_.opportunity -or $_.charge -or
        $_.order -le 0 -or ($answer -and $_.order -eq $answer.order) }).Count) { throw 'Not an ordinary follow-up' }
    if ($swings.Count) {
        $ordinary = Get-KmcEncounterSwing $Trace $pursued
        if ($ordinary.order -ne $attack -or ($answer -and $ordinary.n -le
            @($Trace.events | Where-Object { $_.k -ceq 'attack' -and $_.id -eq $answer.rule })[0].n)) {
            throw 'Unmatched ordinary follow-up'
        }
    }
    [pscustomobject]@{ carrier=$move; crossing=$cross; answer=$answer; refusal=$refusal; ordinary=$swings }
}
