# One closed observer scope. Use only with a separately admitted, identity-checked
# step, unforced plan trace, matched roster and an independent display witness.
. (Join-Path $PSScriptRoot 'CrowdedTrajectory.ps1')
. (Join-Path $PSScriptRoot 'CrowdedReaction.ps1')

function Assert-KmcEncounterCoverage($Trace, [switch]$Recovery, [switch]$Press) {
    if ($Trace.recovery -isnot [bool] -or $Trace.recovery -ne $Recovery.IsPresent -or $Trace.complete -isnot [bool] -or !$Trace.complete -or $Trace.error -or
        $Trace.rows.Count -gt 2048 -or $Trace.rows[0].kind -cne 'armed' -or !$Trace.foe -or
        !$Trace.rider -or !$Trace.mount -or !$Trace.foeKey -or !$Trace.riderKey -or !$Trace.horseKey -or
        @($Trace.rider,$Trace.mount,$Trace.foe | Sort-Object -Unique).Count -ne 3 -or
        @($Trace.riderKey,$Trace.horseKey,$Trace.foeKey | Sort-Object -Unique).Count -ne 3) {
        throw 'Incomplete encounter or ambiguous actors'
    }
    if ($Trace.reaction -and ($Trace.requestCoverage -isnot [bool] -or !$Trace.requestCoverage)) {
        throw 'Missing request and veto instrumentation'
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
        if ($row.commandsEmpty -isnot [bool] -or $row.reactionsEmpty -isnot [bool] -or
            !(Test-KmcPlanInteger $row.provoked) -or !(Test-KmcPlanInteger $row.forced) -or
            $row.provoked -lt 0 -or $row.forced -lt 0 -or ($row.reactionsEmpty -and ($row.provoked -or $row.forced)) -or
            ($row.idle -and (!$row.commandsEmpty -or !$row.reactionsEmpty -or $row.live -or $row.order -or $row.selected))) {
            throw 'Unsettled commands or reactions'
        }
        if (!$row.idle -or !$row.commandsEmpty -or !$row.reactionsEmpty) { $idle=0 }
        if ($row.kind -ceq 'leave') {
            $last = $f
            $tick = $null
            if ($row.idle -is [bool] -and $row.idle -and $count -eq $Trace.events.Count) { $idle++ } else { $idle = 0 }
        }
    }
    if ($null -ne $tick -or $count -ne $Trace.events.Count -or (!$Press -and $idle -lt 3) -or
        $Trace.rows[-1].kind -cne 'leave') { throw 'Need terminal and two more quiet frames' }
    $seq = $Trace.firstEvent
    foreach ($e in $Trace.events) { if ($e.n -ne (++$seq)) { throw 'Plan event gap' } }
    if ($Press) { return ($idle -ge 3) }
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
        $cost[0].frame -ne $hit.f -or $cost[1].frame -ne $hit.f -or
        $cost[0].eventCount+$Trace.firstEvent -lt $hit.n -or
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

# Single TB carrier, from admission through its exact native end. No implicit
# completion just because a slot went empty. Use recovery for multiple IDs.
function Get-KmcEncounterMotion($Trace, $Order, $Owner, $Victim, $VictimKey, [int]$After = 0) {
    $start = $Trace.rows[0]
    $body = if ($Trace.mounted) { 'horse' } else { 'rider' }
    $last = $start.$body
    $stop = $null
    $first = $move = $max = 0
    $travel = 0.0
    $goal = $null
    foreach ($s in $Trace.rows) {
        $id = Get-KmcPlanField $s 'move'
        $terminal = $id -and $s.kind -ceq 'end'
        $point = $s.$body
        $segment = Get-KmcCrowdedDistance $last $point
        $delta = Get-KmcCrowdedDistance $start.$body $point
        if ($s.live -isnot [bool]) { throw 'Missing slot observation' }
        if ($s.live -or $terminal) {
            if ($s.n -le $After -or $null -ne $stop -or !$Order -or $s.order -ne $Order -or
                $s.owner -cne $Owner -or $s.victim -cne $Victim -or $s.victimKey -cne $VictimKey -or
                $s.turn -ne $start.turn -or $s.actor -cne $start.actor -or
                !$Trace.mounted -or !$s.carrier -or ($move -and $s.carrier -ne $move)) { throw 'Foreign movement owner' }
            if ($terminal) {
                if (!$move -or $s.live -or ($s.slot -and $s.slot -ne $move) -or $id -ne $move -or
                    $s.executor -cne $Trace.mount -or $s.command -ne $move -or !$s.owned -or !$s.finished -or
                    ($s.result -cne 'Success' -and !($s.result -ceq 'Interrupt' -and $s.stoppedInRange -is [bool] -and $s.stoppedInRange))) {
                    throw 'Missing owned movement stop'
                }
                $stop=$point
            } else {
                if ($s.slot -ne $s.carrier -or $s.slotActor -cne $Trace.mount -or !$s.exactMovement) { throw 'Foreign movement slot' }
                if (!$move) {
                    if ($s.kind -cne 'ran' -or !$s.owned -or $id -ne $s.slot -or $s.command -ne $id -or
                        $s.executor -cne $Trace.mount -or $delta -gt .001) { throw 'Missing owned admission before travel' }
                    $move=$id
                    $goal=$s.destination
                    Assert-KmcCrowdedPosition $goal
                } elseif ($s.kind -ceq 'ran' -and $id) { throw 'Second carrier admission' }
                if ($delta -gt .05 -and !$first) { $first=$s.n }
            }
            if ($id -and ($id -ne $move -or (Get-KmcCrowdedDistance $goal $s.destination -Spatial) -gt .001)) {
                throw 'Changed movement destination'
            }
            $travel += $segment
            $max = [Math]::Max([double]$max,[double]$delta)
        } elseif ($move -and $null -eq $stop) { throw 'Lost live movement slot' }
        elseif ((!$move -and $delta -gt .001) -or ($move -and (Get-KmcCrowdedDistance $stop $point -Spatial) -gt .001)) {
            throw 'Unowned travel before admission or after stop'
        }
        $last=$point
    }
    if ($move -and ($null -eq $stop -or !$first)) { throw 'Missing live travel or stop' }
    [pscustomobject]@{ carrier=$move; first=$first; travel=$travel; max=$max }
}

function Assert-KmcEncounterBalance($Value) {
    if (!(Test-KmcPlanNumber $Value) -or !($Value -ge 0) -or [double]::IsInfinity($Value)) { throw 'Invalid action counter' }
}

# The two step counters belong to different units. The effective mode comes
# from the input retained for this carrier, never from a new prediction.
function Assert-KmcEncounterTravelCost($Trace, $Motion, [bool]$Step) {
    $before = $Trace.rows[0].movement
    $prior = $before
    $wasLive = $false
    $limit = $Trace.rows[0].stepLimit
    foreach ($s in $Trace.rows) {
        $m=$s.movement
        Assert-KmcEncounterBalance $s.standard
        Assert-KmcEncounterBalance $s.horseStandard
        if ($m.Count -ne 4) { throw 'Missing movement balances' }
        foreach ($i in 0..3) {
            if (!$Trace.mounted -and $i -eq 3 -and $null -eq $m[$i] -and $null -eq $before[$i]) { continue }
            Assert-KmcEncounterBalance $m[$i]
        }
        if ($m[0] -ne $before[0] -or $m[2] -ne $before[2]) { throw 'Unexpected rider Move or step debit' }
        if ($m[1] -lt $prior[1] -or $m[3] -lt $prior[3] -or
            ((!$s.live -and !$wasLive) -and ($m[1] -ne $prior[1] -or $m[3] -ne $prior[3]))) {
            throw 'Movement debit outside owned travel'
        }
        if ($s.live) {
            if ($s.stepSelected -isnot [bool] -or $s.stepSelected -ne $Step -or
                $s.stepActor -cnotin $Trace.mount,$Trace.rider) { throw 'Unverified step selection' }
        }
        if ($Step -and ($s.live -or $wasLive)) {
            foreach ($value in $s.timeMoved,$s.stepTime,$s.stepLimit) { Assert-KmcEncounterBalance $value }
            if ([math]::Abs($s.timeMoved-$s.stepTime) -gt .001 -or
                $s.stepLimit -ne $limit -or $m[3] -gt $limit+.001) { throw 'Ordinary travel or invalid step limit' }
        }
        $prior=$m
        $wasLive=$s.live
    }
    if ($Step) {
        foreach ($value in $Trace.rows[0].timeMoved,$Trace.rows[0].stepTime,$limit) { Assert-KmcEncounterBalance $value }
        $spent=$prior[3]-$before[3]
        if (!$Motion.carrier -or $before[1] -ne 0 -or $prior[1] -ne $before[1] -or
            [math]::Abs($Trace.rows[0].timeMoved-$Trace.rows[0].stepTime) -gt .001 -or
            $limit -le $before[3] -or $spent -le 0 -or
            $spent -gt $limit-$before[3]+.001 -or $Motion.travel -gt $limit-$before[3]+.001 -or
            $Motion.travel -gt $spent+.001) {
            throw 'Step exceeds remaining distance or eligibility'
        }
    } elseif ($prior[3] -ne $before[3] -or ($Motion.carrier -and $prior[1] -le $before[1])) {
        throw 'Missing ordinary Move or unexpected step'
    }
    foreach ($act in $Trace.events) {
        if ($act.k -cne 'command' -or $act.unit -cnotin $Trace.riderKey,$Trace.horseKey -or
            $act.phase -cne 'act' -or $act.action -cne 'Standard') { continue }
        $i = if ($act.unit -ceq $Trace.riderKey) { 0 } elseif ($act.unit -ceq $Trace.horseKey) { 1 } else { continue }
        if ($act.paid.Count -ne 3 -or !(Test-KmcPlanNumber $act.paid[1]) -or [Math]::Abs($act.paid[1]-$prior[$i]) -gt .00051) { throw 'Contradictory act Move' }
    }
}

function Assert-KmcEncounterHorseCost($Trace, $Horse, $Rider) {
    $rows = $Trace.rows
    $debit = @($rows | Where-Object { $_.kind -cin 'paying','paid' -and $_.by -ceq $Trace.mount })
    $acts = @($Trace.events | Where-Object { $_.k -ceq 'command' -and $_.unit -ceq $Trace.horseKey -and
        $_.phase -ceq 'act' -and $_.action -ceq 'Standard' })
    $prior=$rows[0].horseStandard
    if (!$Horse.Count) {
        if ($acts.Count -or $debit.Count -or @($rows | Where-Object { $_.horseStandard -ne $prior }).Count) {
            throw 'Horse Standard without a corresponding attack'
        }
        return
    }
    $h=$Horse[0]
    $starts=@($Trace.events | Where-Object { $_.k -ceq 'command' -and $_.unit -ceq $Trace.horseKey -and
        $_.phase -ceq 'start' -and $_.command -eq $h.order })
    if (!$Trace.mounted -or $Horse.Count -ne 1 -or $prior -ne 0 -or $h.opportunity -isnot [bool] -or $h.opportunity -or
        $starts.Count -ne 1 -or $starts[0].n -ge $h.n -or $h.id -le 0 -or $h.charge -isnot [bool] -or $h.charge -or $h.order -le 0 -or $h.to -cne $Trace.foeKey -or ($Rider -and ($h.n -le $Rider.n -or $h.order -eq $Rider.order)) -or
        $acts.Count -ne 1 -or $acts[0].to -cne $h.to -or $acts[0].command -ne $h.order -or $acts[0].result -cne 'Success' -or
        $acts[0].n -le $h.n -or $acts[0].f -ne $h.f -or $acts[0].paid[0] -ne 6 -or
        $debit.Count -ne 2 -or $debit[0].kind -cne 'paying' -or $debit[1].kind -cne 'paid' -or
        $debit[0].command -ne $h.order -or $debit[1].command -ne $h.order -or
        $debit[0].frame -ne $h.f -or $debit[1].frame -ne $h.f -or
        $debit[0].eventCount+$Trace.firstEvent -lt $h.n -or
        $debit[1].victimKey -cne $Trace.foeKey -or $debit[1].order -ne $h.order -or $debit[1].owner -cne $Trace.mount -or $debit[1].victim -cne $Trace.foe) {
        throw 'Unbound horse attack or price'
    }
    foreach ($s in $rows) {
        $due = if ($s.n -ge $debit[1].n) { 6 } else { 0 }
        if ($s.horseStandard -ne $due) { throw 'Wrong horse Standard timing' }
    }
}

function Get-KmcEncounterPress($Trace) {
    $settled = Assert-KmcEncounterCoverage $Trace -Press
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
    $expected = if ($release[0].kind -ceq 'native') { 'native,paired,ignore' } else { 'ignore' }
    $blocked = !$ignored -and $release[-1].kind -ceq 'dispatched' -and
        $release[-1].accepted -is [bool] -and !$release[-1].accepted -and
        !@($release | Where-Object { $_.kind -ceq 'handler' }).Count
    if ($blocked) { $expected += ',dispatch,dispatched' }
    elseif (!$ignored) { $expected += ',dispatch,handler,handled,dispatched' }
    if (($release.kind -join ',') -cne $expected) { throw 'Missing or duplicate decision or dispatch' }
    foreach ($r in $release) {
        if (!$r.tick -or $r.f -ne $up.f -or $r.n -ge $up.n -or $r.turn -ne $down.turn -or
            $r.actor -cne $down.actor) { throw 'Foreign click' }
        if ($r.kind -cin 'handler','dispatch' -and ($r.simulate -isnot [bool] -or $r.simulate -or $r.muteEvents -isnot [bool] -or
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
    $end = $rows[-1]
    $accepted = !$ignored -and !$blocked -and $release[-1].accepted
    $native = if ($release[0].kind -ceq 'native') { $release[0] }
    $dispatch = @($release | Where-Object { $_.kind -ceq 'dispatch' })
    $handler = @($release | Where-Object { $_.kind -ceq 'handler' })
    if ($handler.Count -and $handler[0].muteEvents -ne $dispatch[0].muteEvents) { throw 'Changed mute flag' }
    $later = @($rows | Where-Object { $_.n -gt $down.n -and $_.n -lt $up.n -and $_.kind -cin 'clear','prediction' })
    $targeting = 'matched'
    $override = 'none'
    if (!$native -or !$native.selection) { $targeting = 'no-release-selection' }
    elseif ($native.by -cne $down.actor -or $native.to -cne $Trace.foe -or $native.context -ne $down.turn) {
        $targeting = 'release-mismatch'
    }
    if ($native -and $native.ignored -and !$ignored) {
        $paired = $release[1]
        $override = 'unproven'
        if ($Trace.mounted -and $paired.override -is [bool] -and $paired.override -and $paired.proof -gt 0 -and
            $paired.proofTarget -ceq $Trace.foe -and $paired.proofTurn -eq $down.turn -and $paired.proofFrame -eq $up.f -and
            $paired.pointerDispatch -gt 0 -and $paired.dispatch -eq $paired.pointerDispatch -and
            $paired.admissions -eq $native.admissions+1 -and $paired.route -is [array] -and
            $dispatch.Count -eq 1 -and $dispatch[0].pointerDispatch -eq $paired.dispatch -and
            $dispatch[0].proofFrame -eq $paired.proofFrame -and $dispatch[0].dispatch -eq $paired.dispatch -and
            $dispatch[0].proofTurn -eq $paired.proofTurn -and $dispatch[0].proofTarget -ceq $paired.proofTarget -and
            $dispatch[0].proof -eq $paired.proof -and $dispatch[0].override -and $dispatch[0].to -ceq $paired.proofTarget -and
            $targeting -ceq 'matched') { $override='bound' }
        elseif ($targeting -ceq 'matched') { $targeting='unproven-override' }
    }
    foreach ($change in $later) {
        if ($change.kind -ceq 'clear') { $targeting = 'prediction-cleared' }
        elseif (!$change.exact -or $change.to -cne $Trace.foe -or $change.by -cne $down.actor -or
            $change.turn -ne $down.turn) { $targeting='prediction-changed' }
    }
    if ($down.highlight -cne $Trace.foe -or $predictions[-1].to -cne $Trace.foe -or $down.hover -cne $Trace.foe) {
        $targeting = 'preview-mismatch'
    }
    $riderRules = @($Trace.events | Where-Object { $_.k -ceq 'attack' -and $_.by -ceq $Trace.riderKey })
    $horseRules = @($Trace.events | Where-Object { $_.k -ceq 'attack' -and $_.by -ceq $Trace.horseKey })
    $intents = @($rows | Where-Object { $_.kind -ceq 'intent' })
    $result = [ordered]@{
        scene=$w.scene; angle=$w.angle; press=$w.press; mounted=$Trace.mounted
        intended=$Trace.foe; key=$Trace.foeKey; stored=$down.stored; highlighted=$down.highlight; predicted=$predictions[-1].to
        changes=$later; native=$native; override=$override; release=$release; targeting=$targeting
        ignored=$ignored; accepted=$accepted; settled=$settled; transitions=$intents
        generation=$null; reason=$null; outcome='accepted-unresolved'; order=0; firstMotion=$null
        riderRules=$riderRules; riderPaid=$false; followUps=$horseRules; automatic=0; proposals=0
        disposition=$null; payment='unknown'; ownership='unknown'; qualified=$false
    }
    if ($Trace.mounted) {
        $result.automatic=$end.auto-$down.auto
        $result.proposals=$end.proposals-$down.proposals
    }
    if ($accepted -and $Trace.mounted -and $end.sent -eq $down.sent -and $end.mountSent -eq $down.mountSent -and
        !$riderRules.Count -and !$horseRules.Count) { $result.ownership='no-dispatch-observed' }
    if ($down.stored -cne $Trace.foe) {
        $result.targeting=$result.outcome='wrong-target'
        return [pscustomobject]$result
    }
    if (!$accepted) {
        if (!$settled -or $end.selected -or @($Trace.events | Where-Object { $_.k -ceq 'attack' }).Count -or $intents.Count -or
            @($rows | Where-Object { $_.standard -ne $down.standard -or $_.order -or $_.live -or
                $_.intents -ne $down.intents -or $_.sent -ne $down.sent -or $_.mountSent -ne $down.mountSent }).Count) {
            throw 'Activity after refusal'
        }
        $result.outcome = if ($down.standard -gt 0) { 'spent' } else { 'rejected' }
    } elseif ($result.proposals -or $result.automatic -or @($intents | Where-Object { $_.phase -ceq 'automatic' }).Count) {
        $result.outcome='automatic-proposal'
        return [pscustomobject]$result
    } elseif (@($intents | Where-Object { $_.phase -ceq 'continue' }).Count) {
        $result.outcome='continuation'
        return [pscustomobject]$result
    } elseif (!$settled) {
        if (!$end.selected -and !$end.order -and !$end.live) { throw 'Need two quiet frames' }
        $result.outcome='pending'
        return [pscustomobject]$result
    }
    $hit = $null
    if ($riderRules.Count) {
        $hit=Get-KmcEncounterSwing $Trace
        $result.riderPaid=$true
        $result.order=$hit.order
    }
    if ($accepted -and $Trace.mounted) {
        if ($end.mountSent -lt $down.mountSent -or $end.mountSent -gt $down.mountSent+1) { throw 'Unexpected secondary dispatch' }
        $starts = @($intents | Where-Object { $_.phase -ceq 'begin' })
        $stops = @($intents | Where-Object { $_.phase -ceq 'terminal' })
        $sent = @($intents | Where-Object { $_.phase -ceq 'dispatch' })
        if ($starts.Count -ne 1 -or $end.intents -ne $down.intents+1) { return [pscustomobject]$result }
        $begin=$starts[0]
        $result.generation=$begin.generation
        if (@($rows | Where-Object { $_.n -le $down.n -and
            ($_.selected -or $_.order -or $_.standardSlot -or $_.horseSlot -or $_.live) }).Count) {
            return [pscustomobject]$result
        }
        if (!(Test-KmcPlanInteger $begin.generation) -or $begin.generation -le $down.generation -or
            $begin.by -cne $Trace.rider -or $begin.to -cne $Trace.foe -or $begin.n -le $handler[0].n -or
            ($begin.n -gt $release[-2].n -and !($begin.reason -ceq 'first-tick' -and $override -ceq 'bound')) -or
            $stops.Count -ne 1 -or $stops[0].n -le $begin.n -or $stops[0].by -cne $Trace.rider -or
            !$stops[0].reason -or $end.selected -or $end.generation -le $begin.generation) { return [pscustomobject]$result }
        foreach ($item in $intents) {
            if ($item.generation -ne $begin.generation -or $item.to -cne $Trace.foe -or
                $item.selected -cne $Trace.foe -or $item.n -lt $begin.n -or $item.n -gt $stops[0].n -or
                $item.phase -cnotin 'begin','terminal','dispatch') { return [pscustomobject]$result }
        }
        $result.reason=$stops[0].reason
        if ($sent.Count -ne $riderRules.Count+$horseRules.Count -or $end.sent-$down.sent -ne $riderRules.Count -or
            $end.mountSent-$down.mountSent -ne $horseRules.Count) { return [pscustomobject]$result }
        foreach ($rule in $riderRules+$horseRules) {
            $by = if ($rule.by -ceq $Trace.riderKey) { $Trace.rider } else { $Trace.mount }
            if (@($sent | Where-Object { $_.by -ceq $by -and $_.order -eq $rule.order -and
                $_.owner -ceq $by -and $_.victim -ceq $Trace.foe -and
                $_.eventCount -lt $rule.n-$Trace.firstEvent }).Count -ne 1) { return [pscustomobject]$result }
        }
    }
    if (!$hit -and @($rows | Where-Object { $_.standard -ne $down.standard -or
        ($_.kind -cin 'paying','paid' -and $_.by -ceq $Trace.rider) }).Count) { throw 'Unexplained rider payment' }
    if ($accepted -and !$hit -and !$horseRules.Count -and (@($Trace.events | Where-Object {
        $_.k -ceq 'attack' -or ($_.k -ceq 'command' -and $_.phase -ceq 'act') }).Count -or
        @($rows | Where-Object { $_.order -or $_.standardSlot -or $_.horseSlot -or $_.live }).Count)) {
        return [pscustomobject]$result
    }
    $owner = if ($hit) { $Trace.rider } else { $Trace.mount }
    $order = if ($hit) { $hit.order } elseif ($horseRules.Count) { $horseRules[0].order } else { 0 }
    try {
        if ($hit -and !@($rows | Where-Object { $_.n -gt $decision[0].n -and $_.eventCount -lt ($hit.n-$Trace.firstEvent) -and
            (($_.order -eq $hit.order -and $_.owner -ceq $Trace.rider -and $_.victim -ceq $Trace.foe) -or
            (!$Trace.mounted -and $_.standardSlot -eq $hit.order -and $_.onFootTarget -ceq $Trace.foe)) }).Count) {
            throw 'Missing exact attack order'
        }
        $motion=Get-KmcEncounterMotion $Trace $order $owner $Trace.foe $Trace.foeKey $decision[0].n
        $result.firstMotion=$motion.first
        $result.ownership='verified'
    } catch {
        $result.ownership=$_.Exception.Message
        $result.outcome='ownership-unresolved'
        return [pscustomobject]$result
    }
    try {
        $step = @($rows | Where-Object { $_.live -and $_.stepSelected }).Count -gt 0
        Assert-KmcEncounterTravelCost $Trace $motion $step
        Assert-KmcEncounterHorseCost $Trace $horseRules $hit
        $result.payment='verified'
    } catch {
        $result.payment=$_.Exception.Message
        $result.outcome='payment-discrepancy'
        return [pscustomobject]$result
    }
    if ($accepted) {
        if ($hit) { $result.outcome='paid' }
        elseif ($horseRules.Count) { $result.outcome='horse-only' }
        elseif ($result.reason -ceq 'stock dispatch rejected') { $result.outcome='admission-failed' }
        elseif ($result.reason -ceq 'native actor resources exhausted') { $result.outcome='accepted-undispatched' }
    }
    $result.disposition=$result.outcome
    if ($targeting -ne 'matched') { $result.outcome=$targeting }
    $result.qualified = $targeting -ceq 'matched' -and $result.outcome -cne 'accepted-unresolved'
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
        $results[0].mounted.key -cne $results[1].mounted.key -or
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
        $owned = $row.order -eq $hit.order -and $row.owner -ceq $Trace.rider -and $row.victim -ceq $Trace.foe -and $row.victimKey -ceq $Trace.foeKey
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
                    start=$row.horse; travel=0; admitted=$false; movedLive=$false; stop=$null; result=$null; end=0 }
            }
            if ($null -eq $open -or $open.id -ne $move -or
                (Get-KmcCrowdedDistance $row.destination $open.destination -Spatial) -gt .001) { throw 'Changed move or goal' }
            if ($row.kind -ceq 'ran') {
                if (!$row.live -and !$row.slot -and !$open.admitted) {
                    throw 'Immediate rejection without observed admission is a separate control'
                }
                if ($open.admitted -or !$row.live -or $row.slot -ne $move -or $row.executor -cne $Trace.mount) {
                    throw 'Missing exact mount admission'
                }
                $open.admitted = $true
            }
        }
        if ($null -eq $open) { continue }
        if (!$owned -or $row.carrier -ne $open.id -or ($row.live -and $row.slot -ne $open.id) -or
            $row.eventCount -ge $hit.n-$Trace.firstEvent) { throw 'Lost carrier before end' }
        $ending = $move -and $row.kind -ceq 'end'
        if ($open.admitted -and !$ending -and (!$row.live -or $row.slotActor -cne $Trace.mount -or
            $row.exactMovement -isnot [bool] -or !$row.exactMovement)) { throw 'Lost admitted slot before end' }
        if ((!$open.admitted -and $row.live) -or ($ending -and $row.slot -and $row.slot -ne $move)) {
            throw 'Unexpected slot at carrier boundary'
        }
        $travel = Get-KmcCrowdedDistance $open.start $row.horse -Spatial
        if ($travel -gt .05 -and $open.admitted -and $row.live -and $row.kind -cne 'ran') { $open.movedLive=$true }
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
        } elseif ($row.result -ceq 'Success' -or ($row.result -ceq 'Interrupt' -and $row.stoppedInRange -is [bool] -and $row.stoppedInRange)) {
            if (!$attempts.Count) { throw 'Ordinary single carrier needs the single-move reader' }
            if (!$open.movedLive -or $open.travel -le .05) { throw 'Need a retry with actual travel' }
            $success = $true
        } else { throw 'Ambiguous stop' }
        $attempts += $open
        $open = $null
    }
    $gates = @($Trace.rows | Where-Object { $_.order -eq $hit.order -and $_.gate })
    if (!$gates.Count -or $gates[0].gate -cne 'OutsideNativeDistance' -or $gates[0].firstAdapter -cne 'enabled' -or
        !($gates[0].firstMinimum -gt 0) -or !$gates[0].shifted -or !$gates[0].firstInRange -or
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
    $ids=@{}
    $keys=@{}
    foreach ($pair in $Trace.roster) {
        if (!$pair.id -or !$pair.key -or $ids.ContainsKey($pair.id) -or $keys.ContainsKey($pair.key)) {
            throw 'Ambiguous departure roster'
        }
        $ids[$pair.id]=$pair.key
        $keys[$pair.key]=$pair.id
    }
    if ($ids[$Trace.foe] -cne $Trace.foeKey -or $ids[$Trace.rider] -cne $Trace.riderKey -or
        $ids[$Trace.mount] -cne $Trace.horseKey) { throw 'Wrong departure roster' }
    $move = $attack = 0
    $pursued = $victim = $null
    $cross = 0
    $stepBefore = $start.movement[3]
    $count = $start.left
    $requests = @($Trace.rows | Where-Object { $_.kind -ceq 'request' })
    $opens = @($Trace.rows | Where-Object { $_.kind -ceq 'request-start' })
    if ($opens.Count -ne $requests.Count) { throw 'Unclosed request scope' }
    if (!(Test-KmcPlanInteger $count) -or $count -lt 0 -or ($count -eq 0) -ne ($Case -ceq 'spent') -or
        $start.ready -isnot [bool] -or !$start.ready -or $start.remembers -isnot [bool] -or !$start.remembers -or
        !(Test-KmcPlanNumber $stepBefore) -or !$start.threatRider -or $requests.Count -gt 1) { throw 'Unqualified threat baseline' }
    foreach ($row in $Trace.rows) {
        if ($row.threatRider -isnot [bool] -or $row.threatHorse -isnot [bool] -or !(Test-KmcPlanInteger $row.left) -or
            !(Test-KmcPlanNumber $row.movement[3])) { throw 'Missing threat or counters' }
        if ($row.order -and (!$row.victim -or $row.victim -cin $Trace.foe,$Trace.rider,$Trace.mount -or
            !$row.victimKey -or $ids[$row.victim] -cne $row.victimKey -or $keys[$row.victimKey] -cne $row.victim)) {
            throw 'Inconsistent pursued actor or roster'
        }
        if ($row.live) {
            if (!$cross -and (!$row.ready -or !$row.remembers)) { throw 'Unready or unknown threat at departure' }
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
            $open=$opens[0]
            if ($open.n -ge $row.n -or !$open.live -or $open.frame -ne $row.frame -or $open.request -ne $row.request -or
                $open.by -cne $row.by -or $open.to -cne $row.to -or $open.left -ne $count -or
                $row.by -cne $Trace.foe -or $row.to -cne $Trace.rider -or $row.request -le 0 -or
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
    $motion=Get-KmcEncounterMotion $Trace $attack $Trace.rider $victim $pursued
    Assert-KmcEncounterTravelCost $Trace $motion ($Case -ceq 'step')
    if (($Case -cin 'rest','inside') -ne (!$cross) -or ($requests.Count -and
        (!$cross -or [math]::Abs($Trace.rows[$cross-1].f - $requests[0].f) -gt 1))) { throw 'Wrong threat transition' }
    $answer = $null
    $refusal = 'no request'
    if ($Case -ceq 'exit') {
        if (!$requests.Count -or !$requests[0].accepted) { throw 'No accepted hostile request' }
        $req=$requests[0]
        $pre=@($Trace.events | Where-Object { $_.k -ceq 'aoo' })
        if ($pre.Count -ne 1 -or $pre[0].unit -cne $Trace.foeKey -or $pre[0].to -cne $Trace.riderKey -or
            $pre[0].left -ne $req.before -or $pre[0].f -ne $req.frame -or
            $pre[0].n -gt $Trace.firstEvent+$req.eventCount -or
            $pre[0].n -le $Trace.firstEvent+$opens[0].eventCount -or
            $motion.first -gt $opens[0].n) { throw 'Missing pre-debit event at request' }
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
    if (!$swings.Count -and @($Trace.rows | Where-Object { $_.standard -ne $start.standard }).Count) {
        throw 'Rider spent without a follow-up'
    }
    Assert-KmcEncounterHorseCost $Trace @() $null
    [pscustomobject]@{ ready=$start.ready; remembers=$start.remembers; pursued=$victim; travel=$motion.travel; carrier=$move; crossing=$cross; answer=$answer; refusal=$refusal; ordinary=$swings }
}
