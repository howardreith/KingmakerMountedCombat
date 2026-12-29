# The save of a fight while the pair's size runs out (RuntimeAutomationHost.ClosingSave.cs), and the run that loads it: plan bearboar-bear-savepaused in real time and in
# a pause, plan bearboar-bear-saveturns in the rider's own turn. Kingmaker knows no pause in a fight in turns (Game.DoStartMode; its code is held in
# Test-PairedActivationContracts.ps1), so the two cannot be one. The growth ends in the frame of the request, before the product decides on the save for the first time.
# Loaded by BearBoarCold.ps1, whose readers hand these runs here. Offline test: scripts/Test-ClosingSaveReader.ps1.
$script:KmcClosingPlans = @('bearboar-bear-savepaused','bearboar-bear-saveturns')
$script:KmcClosingWait = 'PairOwnership: dismount after a size change is pending'
function Test-KmcClosingWriter([string]$RunId) { return $RunId -cmatch '^cav08-plan-bearboar-bear-save(paused|turns)-0[1-4]$' }
function Test-KmcClosingCold([string]$RunId) { return Test-KmcClosingWriter ([string](Get-KmcBearBoarProducer $RunId)) }
function Test-KmcClosingTurns([string]$RunId) { return $RunId -clike '*bear-saveturns-*' }

function Assert-KmcClosingSame($Actual, $Expected, [string]$What) {
    $texts = @(foreach ($side in @(,$Actual), @(,$Expected)) { ConvertTo-Json -InputObject $side[0] -Depth 12 -Compress })
    if ($texts[0] -cne $texts[1]) { throw "$What is $($texts[0]), not $($texts[1])." }
}
# What somebody has left: standard, move and swift action as time still owed, to the thousandth.
function Get-KmcClosingActions($Row) { return ,@(@($Row) | ForEach-Object { [Math]::Round([double]$_, 3) }) }

# The fight as the product saves it, without the clocks: round, whose turn, the order, and everybody's own state.
function Get-KmcClosingFight($State, [string]$What) {
    $f = Get-KmcPlanField $State 'fight'
    if ($null -eq $f -or $f.TurnBased -ne $true -or $null -eq $f.Current -or @($f.Roster).Count -lt 2 -or @($f.Actors).Count -lt 2) { throw "$What holds no fight in turns." }
    $moved = $f.Current.Movement
    return [ordered]@{
        round = [int]$f.Round; next = [string]$f.NextActor; surprise = [bool]$f.HasSurpriseRound
        turn = [ordered]@{ of = [string]$f.Current.ActorId; moved = [Math]::Round([double]$moved.TimeMoved, 3); stepped = [Math]::Round([double]$moved.MetresStepped, 3); surprise = [bool]$f.Current.ActingSurprise }
        list = @(@($f.Roster) | ForEach-Object { [string]$_.ActorId })
        order = @(@($f.Roster) | ForEach-Object { "$($_.ActorId)|$($_.Sequence)|$($_.InitiativeProcessed)|$($_.Surprising)|$($_.Surprised)|$($_.ActingSurprise)|$($_.InitiativeOverride)" })
        actors = @(@($f.Actors) | Sort-Object { [string]$_.Native.Id } | ForEach-Object { $n = $_.Native
            [ordered]@{ id = [string]$n.Id; fights = [bool]$_.InCombat; prepared = [bool]$_.Prepared; struck = [bool]$_.HitThisRound; initiative = "$($_.InitiativeRoll)|$($_.CachedInitiative)"; roll = [int]$_.InitiativeRoll; swings = [int]$_.ExecutedAttacks
                left = (Get-KmcClosingActions @($n.Standard, $n.Move, $n.Swift)); waits = [Math]::Round([double]$n.Initiative, 3); reaction = [Math]::Round([double]$n.Reaction, 3); reactions = [int]$n.ReactionsRemaining } })
        paired = $(if ($null -eq $f.Paired) { $null } else { [ordered]@{ rider = [string]$f.Paired.RiderId; mount = [string]$f.Paired.MountId; release = [int]$f.Paired.SplitReleaseRound; pending = [int]$f.Paired.PendingSplitRound
                split = $(if ($null -eq $f.Paired.Activation) { $null } else { [bool]$f.Paired.Activation.Split }) } })
    }
}

# The same in real time: who fights, with which initiative and reactions, and the clocks each one still owes (standard, move and swift action, initiative, reaction).
function Get-KmcClosingOwed($State, [string]$What) {
    $f = Get-KmcPlanField $State 'fight'
    if ($null -eq $f -or $f.TurnBased -ne $false -or $null -ne $f.Current -or @($f.Actors).Count -lt 2) { throw "$What holds no fight in real time." }
    return ,@(@($f.Actors) | Sort-Object { [string]$_.Native.Id } | ForEach-Object { $n = $_.Native
        [ordered]@{ id = [string]$n.Id; fights = [bool]$_.InCombat; initiative = "$($_.InitiativeRoll)|$($_.CachedInitiative)"; reactions = [int]$n.ReactionsRemaining
            left = @(@($n.Standard, $n.Move, $n.Swift, $n.Initiative, $n.Reaction) | ForEach-Object { [Math]::Round([double]$_, 3) }) } })
}

# In turns the ended pair stays registered until the round of the split is over: its Bear has had its part of that round with the rider and gets no other. Exactly that
# one is left, detached, under its own name; in real time, and once that round is over, nobody is.
function Assert-KmcClosingOwners($Owners, $Expected, [string]$What) {
    $all = @($Owners | Where-Object { $null -ne $_ })
    if ($null -eq $Expected) { if ($all.Count) { throw "$What still registers $($all.Count) pair(s): $(ConvertTo-Json $all -Compress)" }; return }
    if ($all.Count -ne 1) { throw "$What registers $($all.Count) pairs, not the one whose round is not over." }
    $o = $all[0]
    if ([string]$o.state -cne 'Detached' -or [string]$o.rider -cne [string]$Expected.rider -or [string]$o.mount -cne [string]$Expected.mount -or [string]$o.id -cnotmatch '^[0-9a-f-]{36}$' -or
        ($Expected.id -and ([string]$o.id -cne [string]$Expected.id -or [long]$o.generation -ne [long]$Expected.generation))) { throw "$What registers another pair than the ended one: $(ConvertTo-Json $o -Compress)" }
}

# On foot with nothing of the mounting left, for the size and for no other reason, both alive and still each other's. What the product may still register is $Owner's; a
# process that never saw the pair mounted cannot say what its boundary still holds, and says nothing ($Fresh).
function Assert-KmcClosingOnFoot($State, $Owner, [string]$What, [switch]$Fresh) {
    Assert-KmcBearBoarPairRecord $State $What
    if ($State.mounted -ne $false -or $State.activePair -ne $false -or $null -ne $State.pairId) { throw "$What still holds a pair ($($State.pairState))." }
    $left = Get-KmcPlanField $State 'residue'
    if ($null -eq $left -or $left.views -ne $true -or $left.poses -ne 0 -or $left.carried -ne $false -or $left.points -ne 0 -or $(if ($Fresh) { $null -ne $left.held } else { $left.held -ne $false })) { throw "$What left something of the mounting behind: $(ConvertTo-Json $left -Compress)" }
    if ($null -eq $State.PSObject.Properties['owners']) { throw "$What does not say which pairs are registered." }
    Assert-KmcClosingOwners $State.owners $Owner $What
    if ($left.owned -ne @($State.owners | Where-Object { $null -ne $_ }).Count) { throw "$What counts $($left.owned) registered pairs and names $(@($State.owners).Count)." }
    if ([string]$State.rider.size -cne 'Medium' -or [string]$State.mount.size -cne 'Medium') { throw "$What holds a $($State.rider.size) rider and a $($State.mount.size) Bear." }
    if (-not [string]::IsNullOrEmpty([string]$State.profile) -or [string]$State.refusal -cnotlike '*size*') { throw "$What is not refused for the size: '$($State.profile)', '$($State.refusal)'." }
    foreach ($unit in 'rider','mount') { if ($State.$unit.conscious -ne $true -or $State.$unit.dead -ne $false -or $State.$unit.inGame -ne $true) { throw "$What has a $unit who is not up and present." } }
    if ([string]$State.petOfRider -cne [string]$State.mount.id -or [string]$State.masterOfMount -cne [string]$State.rider.id) { throw "$What parted the rider and the companion." }
}

# What the game announced ($Events, RuntimeAutomationHost.ClosingSave.cs): complete, in order, without a fault.
function Get-KmcClosingEvents($Events, [string]$What) {
    if ($null -eq $Events) { throw "$What has no record of the game's announcements." }
    $all = @($Events | Where-Object { $null -ne $_ }); $n = 0
    if ($all.Count -ge 4000) { throw "$What has a record of announcements that was cut off." }
    foreach ($e in $all) { $n++; if ([string]$e.k -cnotin 'prepared','turn','act','reaction' -or $e.n -ne $n) { throw "$What has a faulty record of announcements at $n`: $(ConvertTo-Json $e -Compress)" } }
    return $all
}
# Everybody in the fight: standard, move and swift action, initiative, reaction, reactions left and at most, the clock of the own round.
function Get-KmcClosingAll($All, [int]$Fields = 8) {
    if ($null -eq $All) { throw 'A look does not say what everybody owes.' }
    return ,@($All.PSObject.Properties | Sort-Object Name | ForEach-Object { if (@($_.Value).Count -ne 8) { throw "A look says too little of $($_.Name)." }
        "$($_.Name): " + ((@($_.Value)[0..($Fields - 1)] | ForEach-Object { [Math]::Round([double]$_, 3).ToString([Globalization.CultureInfo]::InvariantCulture) }) -join '/') })
}

# The turns the saved order still owes until the rider's next one, by the game's own rule (CombatController.ChooseNextUnit and StartRound): down the order from him in
# this round, then from its top in the next. The Bear had its part of this round with him; standing before him it has its own turn in the next, standing after him it
# does not come to it. The next round is sorted by the same initiatives, so an order that is not in that sequence, or that a surprise or a delay bent, is not this case.
function Get-KmcClosingDue($Saved, [string]$RiderId, [string]$MountId, [string]$What) {
    $list = @($Saved.list); $at = [Array]::IndexOf($list, $RiderId); $rolls = @{}; foreach ($a in $Saved.actors) { $rolls[$a.id] = $a.roll }
    if ($at -lt 0 -or [Array]::IndexOf($list, $MountId) -lt 0 -or @($list | Sort-Object -Unique).Count -ne $list.Count) { throw "$What has an order without the two, or with somebody twice." }
    if ((@($list | Sort-Object) -join ',') -cne (@($Saved.actors | Where-Object { $_.fights } | ForEach-Object { $_.id } | Sort-Object) -join ',')) { throw "$What has others in its order than fight in it." }
    if ($Saved.next -or $Saved.round -lt 1 -or @($Saved.order | Where-Object { $_ -cnotlike '*|True|False|False|False|' }).Count) { throw "Not exercised: the order of $What is bent by a surprise, a delay or somebody new." }
    for ($i = 1; $i -lt $list.Count; $i++) { if ($rolls[$list[$i]] -gt $rolls[$list[$i - 1]]) { throw "Not exercised: the order of $What is not by initiative." } }
    $r = [int]$Saved.round; $due = New-Object 'System.Collections.Generic.List[string]'; $due.Add("$r|$RiderId")
    for ($i = $at + 1; $i -lt $list.Count; $i++) { if ($list[$i] -cne $MountId) { $due.Add("$r|$($list[$i])") } }
    for ($i = 0; $i -le $at; $i++) { $due.Add("$($r + 1)|$($list[$i])") }
    return ,$due.ToArray()
}

# The rest of the round after the split, from the saved turn to the rider's next one, held against the fight as it was saved ($Saved, Get-KmcClosingFight; $All, everybody's
# clocks then) and against nothing else: exactly the turns that order owes; one native preparation for each that begins, and none for the turn that goes on or for anybody
# out of turn; what everybody owed still owed until the rider's turn is ended; a fresh start for each that begins. A round that is wrong in the same way in both
# processes is refused here, by itself.
function Get-KmcClosingRound($Round, $Saved, $All, $Events, [long]$Since, [string]$RiderId, [string]$MountId, [string]$What) {
    $turns = @(Get-KmcPlanField $Round 'turns' | Where-Object { $null -ne $_ }); $first = [int]$Saved.round; $until = Get-KmcPlanField $Round 'until'; $due = Get-KmcClosingDue $Saved $RiderId $MountId $What
    if ($Round.from -ne $first -or $null -eq $until -or $turns.Count -lt 2) { throw "$What does not go from the rider's turn in round $first to the next one." }
    foreach ($turn in $turns) { if ($null -ne (Get-KmcPlanField $turn 'pair')) { throw "$What has a pair again in the turn of $($turn.unit)." } }
    $ran = @($turns | ForEach-Object { "$($_.round)|$($_.unit)" }); if (($ran -join ', ') -cne ($due -join ', ')) { throw "$What has the turns $($ran -join ', '), not $($due -join ', ')." }
    $began = @(Get-KmcClosingEvents $Events $What | Where-Object { $_.f -ge $Since -and $_.f -le $until })
    foreach ($kind in 'prepared','turn') {
        $seen = @($began | Where-Object { [string]$_.k -ceq $kind }); $names = @($seen | ForEach-Object { "$($_.round)|$($_.unit)" }); $right = @($due[1..($due.Count - 1)])
        if (($names -join ', ') -cne ($right -join ', ')) { throw "$What has the native $(if ($kind -ceq 'turn') { 'turn starts' } else { 'preparations' }) $($names -join ', '), not $($right -join ', ')." }
        foreach ($e in $seen) { if ([string]$e.current -cne [string]$e.unit) { throw "$What prepared $($e.unit) in the turn of $($e.current)." }
            Assert-KmcClosingSame (Get-KmcClosingActions $e.left) @(0.0, 0.0, 0.0) "$What`: what $($e.unit) owes as its turn begins"
            if ($e.reactions -ne $e.most) { throw "$What`: $($e.unit) begins its turn with $($e.reactions) of $($e.most) reactions." } }
    }
    foreach ($end in $turns[0], $turns[-1]) { if ($null -eq (Get-KmcPlanField $end 'ready') -or $null -eq (Get-KmcPlanField $end 'all')) { throw "$What does not say what the rider owes in round $($end.round)." } }
    Assert-KmcClosingSame (Get-KmcClosingActions $turns[0].ready) (@($Saved.actors | Where-Object { $_.id -ceq $RiderId })[0].left) "$What`: what the rider owes as his turn goes on"
    Assert-KmcClosingSame (Get-KmcClosingAll $turns[0].all 7) (Get-KmcClosingAll $All 7) "$What`: what everybody owes as his turn goes on"
    if ($null -eq (Get-KmcPlanField $turns[0] 'ended')) { throw "$What does not say what everybody owes as the rider's turn is ended." }
    foreach ($turn in $turns) { if ($null -ne (Get-KmcPlanField $turn 'ended')) { Assert-KmcClosingSame (Get-KmcClosingAll $turn.ended 7) (Get-KmcClosingAll $turn.all 7) "$What`: what everybody owes at the end of the turn of $($turn.unit)" } }
    Assert-KmcClosingSame (Get-KmcClosingActions $turns[-1].ready) @(0.0, 0.0, 0.0) "$What`: what the rider owes as the next turn begins"
    Assert-KmcClosingOwners $Round.owners $null "$What, over,"
    return ,@($turns | ForEach-Object { [ordered]@{ round = $_.round - $first; unit = [string]$_.unit; ready = $(if ($null -ne (Get-KmcPlanField $_ 'ready')) { Get-KmcClosingActions $_.ready }) } })
}

# A fight in real time from $Start on (a row: frame, ticks, everybody's clocks), look by look, held against the game's own rules (UnitCombatCooldownsController,
# UnitTicksController, UnitActionController.UpdateCooldowns, UnitCombatState.AttackOfOpportunity) and its clock. What each fighter owes runs off with that clock from the
# value at the start, never from the look before, so that nothing adds up unseen; a clock may rise only by an action or a reaction that the game announced, and by its
# very cost; reactions come back only as their clock has run off; a new round of his own begins as a standard action has run off, and only then, once; and the six seconds
# of everybody's round go on without a jump. The tolerance is that of the two clocks, for the whole of it.
function Assert-KmcClosingClock($Rows, $Start, $Events, [string]$What, [double]$Tolerance = 0.1) {
    $news = @(Get-KmcClosingEvents $Events $What | Where-Object { $_.f -ge $Start.f }); $used = @{}; $names = @('standard action','move action','swift action'); $costs = @(6.0, 3.0, 6.0); $clock = @{ Standard = 0; Move = 1; Free = 1; Swift = 2 }
    $ids = @($Start.all.PSObject.Properties | ForEach-Object { $_.Name } | Sort-Object); if ($ids.Count -lt 2) { throw "$What has nobody to look at." }
    $due = @{}; $was = @{}; foreach ($id in $ids) { $v = @($Start.all.$id | ForEach-Object { [double]$_ }); if ($v.Count -ne 8) { throw "$What says too little of $id." }; $due[$id] = @($v); $was[$id] = @($v) }
    $ticks = [long]$Start.ticks; $frame = [long]$Start.f
    $next = 0; $open = New-Object 'System.Collections.Generic.List[object]'; $line = $ids -join ','
    foreach ($row in @($Rows | Where-Object { $null -ne $_ })) {
        if ($null -eq $row.PSObject.Properties['pair'] -or $null -ne $row.pair) { throw "$What has a pair again in frame $($row.f)." }
        if ([long]$row.ticks -lt $ticks -or [long]$row.f -lt $frame) { throw "$What`: the clock went back." }
        $dt = ([long]$row.ticks - $ticks) / 1e7; $ticks = [long]$row.ticks; $frame = [long]$row.f
        $here = @(foreach ($p in $row.all.PSObject.Properties) { $p.Name }); if (($here -join ',') -cne $line) { [Array]::Sort($here); if (($here -join ',') -cne $line) { throw "$What has others in the fight in frame $frame." } }
        # What the game has announced up to this frame and no look has accounted for yet.
        while ($next -lt $news.Count -and $news[$next].f -le $frame) { if ([string]$news[$next].k -ceq 'turn') { throw "$What has a turn of its own in real time." }; $open.Add($news[$next]); $next++ }
        for ($k = $open.Count - 1; $k -ge 0; $k--) { if ($used[[int]$open[$k].n]) { $open.RemoveAt($k) } }
        foreach ($id in $ids) {
            $now = [double[]]@($row.all.$id); if ($now.Count -ne 8) { throw "$What says too little of $id." }
            $d = $due[$id]; $old = $was[$id]; $run = [Math]::Max(0.0, $dt - $d[3]); $d[3] = [Math]::Max(0.0, $d[3] - $dt); $mine = @(foreach ($e in $open) { if ([string]$e.unit -ceq $id) { $e } }); $charged = $false; $said = "$What, frame $frame`: $id"
            if ([Math]::Abs($now[3] - $d[3]) -gt $Tolerance) { throw "$said waits $($now[3]) s for initiative, not $([Math]::Round($d[3], 3))." }
            foreach ($i in 0..2) {
                $d[$i] = [Math]::Max(0.0, $d[$i] - $run)
                if ($mine.Count) { foreach ($act in @($mine | Where-Object { [string]$_.k -ceq 'act' -and $_.free -ne $true -and $clock[[string]$_.type] -eq $i })) {
                    $cost = [Math]::Max(0.0, $costs[$i] - [double]$act.since - ([long]$row.ticks - [long]$act.ticks) / 1e7)
                    if ([Math]::Abs($now[$i] - $cost) -le $Tolerance) { $d[$i] = $now[$i]; $used[[int]$act.n] = $true; if ($i -eq 0) { $charged = $true } }
                    elseif ($act.f -lt $frame -and $act.f -gt $Start.f) { throw "$said did not pay for its $($names[$i]): it owes $($now[$i]) s, not $([Math]::Round($cost, 3))." }
                } }
                if ($now[$i] -lt $d[$i] - $Tolerance) { throw "$said owes $($now[$i]) s of a $($names[$i]), not $([Math]::Round($d[$i], 3)): it was given back." }
                if ($now[$i] -gt $d[$i] + $Tolerance) { throw "$said owes $($now[$i]) s of a $($names[$i]), not $([Math]::Round($d[$i], 3)): nobody announced an action." }
            }
            $d[4] = [Math]::Max(0.0, $d[4] - $run); $d[6] = $now[6]; $taken = @(foreach ($e in $mine) { if ([string]$e.k -ceq 'reaction') { $e } }); $back = $d[6] -gt 0 -and $d[5] -le $d[6]
            # Mostly nothing happened: then the count stands and its clock runs.
            if (-not $taken.Count -and $now[5] -eq $d[5] -and ($d[5] -eq $d[6] -or $d[4] -gt $Tolerance) -and [Math]::Abs($now[4] - $d[4]) -le $Tolerance) { $fits = $false } else {
            $ways = @(if ($d[4] -le $Tolerance -and $back) { ,@($d[4], $d[6]) }; if ($d[4] -gt 0 -or -not $back) { ,@($d[4], $d[5]) }); $fits = $null
            foreach ($way in $ways) { foreach ($with in $(if ($taken.Count) { $true, $false } else { $false })) {
                $r, $c = $way; if ($with) { foreach ($e in $taken) { if ($c -eq $d[6]) { $r = 5.4 - ([long]$row.ticks - [long]$e.ticks) / 1e7 }; $c-- } }
                if ($null -eq $fits -and $now[5] -eq $c -and [Math]::Abs($now[4] - $r) -le $Tolerance) { $fits = $with }
            } } }
            if ($null -eq $fits) { throw "$said has $($now[5]) reaction(s) and waits $($now[4]) s for them, not $($d[5]) and $([Math]::Round($d[4], 3))." }
            if ($fits) { foreach ($e in $taken) { $used[[int]$e.n] = $true }; $d[4] = $now[4] } elseif (@($taken | Where-Object { $_.f -lt $frame -and $_.f -gt $Start.f }).Count) { throw "$said did not pay for its reaction." }
            $d[5] = $now[5]
            $rounds = @(foreach ($e in $mine) { if ([string]$e.k -ceq 'prepared') { $e } }); $over = $old[0] -gt 0 -and $now[0] -le 0; $may = $charged -and $old[0] -gt 0 -and $old[0] -le $run + $Tolerance
            if ($over -and -not $rounds.Count) { throw "$said lost the new round its standard action had run off to." }
            if ($rounds.Count -gt 1) { throw "$said began $($rounds.Count) rounds at once." }
            if ($rounds.Count) { if ($over -or $may) { $used[[int]$rounds[0].n] = $true } elseif ($rounds[0].f -lt $frame -and $rounds[0].f -gt $Start.f) { throw "$said began a new round out of its time." } }
            $d[7] = ($d[7] + $dt) % 6.0; $off = [Math]::Abs($now[7] - $d[7]); if ([Math]::Min($off, 6.0 - $off) -gt $Tolerance) { throw "$said is $($now[7]) s into its six seconds, not $([Math]::Round($d[7], 3))." }
            $was[$id] = $now
        }
    }
    if (@($news | Where-Object { $_.f -lt $frame -and $_.f -gt $Start.f -and -not $used[[int]$_.n] -and $_.k -cne 'act' }).Count) { throw "$What has an announcement that belongs to nothing." }
}
# Seven seconds of it, a look in nearly every frame.
function Assert-KmcClosingSeconds($Rows, $Start, $Events, [string]$What) {
    $rows = @($Rows | Where-Object { $null -ne $_ }); if ($rows.Count -lt 60) { throw "$What has $($rows.Count) looks." }
    if (([long]$rows[-1].ticks - [long]$Start.ticks) / 1e7 -lt 6.5) { throw "$What ends too early." }
    Assert-KmcClosingClock $rows $Start $Events $What
}

# The step save of those plans: the growth gone in the frame of the request, the product's first decision to wait for the dismount and for nothing else, one ordinary
# dismount during the wait, the save written after it, and nobody's actions, turn or round changed. In real time the pause and the clock stand to the end.
function Assert-KmcClosingSaveStep($R, [bool]$Turns) {
    $at = Get-KmcPlanField $R 'before'; $done = Get-KmcPlanField $R 'committed'; $rows = @(Get-KmcPlanField $R 'rows'); $off = @(Get-KmcPlanField $R 'dismounts' | Where-Object { $null -ne $_ })
    if ($null -eq $at -or $null -eq $done -or $rows.Count -lt 5) { throw 'The save step did not record its two states and its frames.' }
    if ($R.turns -isnot [bool] -or $R.turns -ne $Turns) { throw 'The save step was run in the other kind of fight.' }
    Assert-KmcBearBoarPairRecord $at 'The state before the save'
    if ($at.paused -ne (-not $Turns) -or [string]$at.mode -cne $(if ($Turns) { 'Default' } else { 'Pause' })) { throw "Not exercised: the save was prepared in mode $($at.mode), paused $($at.paused)." }
    if ($at.mounted -ne $true -or $at.inCombat -ne $true -or [string]$at.rider.size -cne 'Medium' -or [string]$at.mount.size -cne 'Large') { throw 'The save was not prepared in the fight, with a Medium rider on the Large Bear.' }
    if ([string]$at.petOfRider -cne [string]$at.mount.id -or [string]$at.masterOfMount -cne [string]$at.rider.id) { throw 'The mount is not the rider''s own companion.' }
    $rider = [string]$at.rider.id; $mount = [string]$at.mount.id; $left = Get-KmcClosingActions $at.row.rider
    if ($left[0] -le 0 -or ($Turns -and [string]$at.row.turn -cne $rider)) { throw 'The save was not asked in the rider''s turn after the attack: there is nothing a load could give back.' }
    $owner = @($at.owners | Where-Object { [string]$_.id -ceq [string]$at.pairId }); if ($owner.Count -ne 1) { throw 'The ridden pair is not registered under its own name.' }
    if ((@($rows[0..2] | ForEach-Object { [string]$_.at }) -join ',') -cne 'rest,ended,asked' -or [string]$rows[-1].at -cne 'after') { throw 'The frames do not begin with the end of the effect and the request.' }
    $rest, $ended, $asked = $rows[0..2]; $waited = [int]$at.deferred
    if ((@($rest.sizes) -join ',') -cne 'Medium,Large' -or (@($ended.sizes) -join ',') -cne 'Medium,Medium' -or [string]$rest.pair -cne 'Mounted' -or [string]$ended.pair -cne 'Mounted' -or $rest.f -ne $asked.f) { throw "Not exercised: as the save was asked for, the pair was $($ended.pair) with $(@($ended.sizes) -join ' on ')." }
    foreach ($row in $rest, $ended) { if ($row.scope -ne $false -or $row.deferred -ne $waited -or $null -ne (Get-KmcPlanField $row 'waitsFor')) { throw 'Not exercised: a save was under way before the effect ended.' } }
    if ($asked.deferred -ne $waited + 1 -or $asked.scope -ne $false -or [string]$asked.pair -cne 'Mounted' -or [string]$asked.waitsFor -cne $script:KmcClosingWait) { throw "The first decision on the save was not to wait for the dismount: $($asked.deferred - $waited) wait(s), for '$($asked.waitsFor)', the pair $($asked.pair)." }
    $gone = -1; $free = -1
    for ($i = 0; $i -lt $rows.Count; $i++) {
        $row = $rows[$i]; $name = "Frame $($row.f) ($($row.at))"
        if ($row.paused -ne (-not $Turns)) { throw "$name is $(if ($Turns) { 'paused' } else { 'not paused' })." }
        if ($i -and ($row.f -lt $rows[$i - 1].f -or ($i -lt $rows.Count - 1 -and $row.f - $rows[$i - 1].f -gt 1))) { throw "$name does not follow frame $($rows[$i - 1].f)." }
        if (-not $Turns -and [long]$row.ticks -ne [long]$rows[0].ticks) { throw "$name`: the game's clock ran during the pause." }
        if ($row.round -ne $at.row.round -or [string]$row.turn -cne [string]$at.row.turn) { throw "$name is in round $($row.round), the turn of '$($row.turn)'." }
        foreach ($unit in 'rider','mount') { Assert-KmcClosingSame (Get-KmcClosingActions $row.$unit) (Get-KmcClosingActions $at.row.$unit) "$name`: what the $unit owes" }
        Assert-KmcClosingSame (Get-KmcClosingAll $row.all) (Get-KmcClosingAll $at.row.all) "$name`: what everybody owes"
        $pair = Get-KmcPlanField $row 'pair'; $why = Get-KmcPlanField $row 'waitsFor'
        if ($gone -lt 0 -and $null -eq $pair) { $gone = $i } elseif ($gone -ge 0 -and $null -ne $pair) { throw "$name has a pair again." }
        if ($i -lt 2) { continue }
        if ($null -eq $why) { if ($free -lt 0) { $free = $i } } elseif ($free -ge 0 -or [string]$why -cne $script:KmcClosingWait) { throw "$name`: the save waited for '$why'." }
        if ($row.scope -ne $false -and ($gone -lt 0 -or $free -lt 0)) { throw "$name`: the save was being written with the rider still mounted." }
        if ($row.deferred -ne $waited + 1) { throw "$name`: the save waited $($row.deferred - $waited) time(s), not once." }
    }
    if ($gone -lt 0) { throw 'The rider was never dismounted.' }
    if ($free -lt $gone) { throw 'The save was let go before the rider was dismounted.' }
    if ($off.Count -ne 1) { throw "The pair was ended $($off.Count) time(s), not once." }
    $end = $off[0]
    if ([string]$end.trigger -cne 'CompanionInvalidated' -or [string]$end.rider -cne $rider -or [string]$end.mount -cne $mount) { throw "The pair was ended by '$($end.trigger)', not by the check of its size." }
    if ($end.paused -ne (-not $Turns) -or $end.deferred -ne $waited + 1 -or $end.scope -ne $false -or $end.f -lt $asked.f -or $end.f -gt $rows[$gone].f) { throw "The pair was not ended during the wait: frame $($end.f), waits $($end.deferred - $waited), paused $($end.paused)." }
    if ([string]$done.row.wait -cne 'ReadyToSerialize') { throw "The save's wait ended with '$($done.row.wait)'." }
    $keeps = $(if ($Turns) { @{ rider = $rider; mount = $mount; id = [string]$owner[0].id; generation = $owner[0].generation } } else { $null })
    Assert-KmcClosingOnFoot $done $keeps 'The state after the commit'
    if ($done.paused -ne (-not $Turns) -or $done.inCombat -ne $true) { throw 'After the commit the fight or its pause was over.' }
    foreach ($unit in 'rider','mount') { foreach ($field in 'id','blueprint','originalSize','level','reactions') { if ([string]$at.$unit.$field -cne [string]$done.$unit.$field) { throw "The wait changed the $unit's $field from $($at.$unit.$field) to $($done.$unit.$field)." } }
        # The end of the growth takes Constitution from the Bear, and hit points with it; nobody is hurt.
        if ($at.damage.$unit -ne $done.damage.$unit -or $done.$unit.hp -gt $at.$unit.hp -or ($unit -ceq 'rider' -and $done.$unit.hp -ne $at.$unit.hp)) { throw "The wait hurt the $unit`: damage $($at.damage.$unit) to $($done.damage.$unit), hp $($at.$unit.hp) to $($done.$unit.hp)." } }
    $events = @(Get-KmcClosingEvents (Get-KmcPlanField $R 'events') 'The save')
    $early = @($events | Where-Object { $_.f -ge $rows[0].f -and $_.f -le $rows[-1].f }); if ($early.Count) { throw "During the wait the game announced $($early.Count) thing(s), first '$($early[0].k)' of $($early[0].unit)." }
    if (-not $Turns) {
        Assert-KmcClosingSame (Get-KmcClosingOwed $done 'The state after the commit') (Get-KmcClosingOwed $at 'The state before the save') 'After the wait what everybody owes'
        Assert-KmcClosingSeconds $R.clock $done.row $events 'The fight after the save'; return
    }
    $was = Get-KmcClosingFight $at 'The state before the save'; $is = Get-KmcClosingFight $done 'The state after the commit'
    foreach ($field in 'round','turn','actors') { Assert-KmcClosingSame $is.$field $was.$field "After the wait the fight's $field" }
    Assert-KmcClosingSplit $is $rider $mount 'The saved fight'
    [void](Get-KmcClosingRound $R.round $is $done.row.all $events $rows[0].f $rider $mount 'The round after the save')
}

# The Bear is held back for the round in which its rider got off, and for no longer.
function Assert-KmcClosingSplit($Fight, [string]$RiderId, [string]$MountId, [string]$What) {
    $p = $Fight.paired
    if ($null -eq $p -or $p.rider -cne $RiderId -or $p.mount -cne $MountId -or $p.split -ne $true -or $p.release -ne $Fight.round) { throw "$What does not hold the Bear back for round $($Fight.round): $(ConvertTo-Json $p -Compress)" }
}

# The request of the loading run: the saved fight's enemy is named, the rider is expected on foot at once, and nothing else is done.
function Assert-KmcClosingColdRequest($Cold, $Pick) {
    $foe = [guid]::Empty
    if (-not [guid]::TryParse([string](Get-KmcPlanField $Cold 'chargeTargetId'), [ref]$foe) -or $foe -eq [guid]::Empty -or [string]$Cold.chargeTargetId -cin @([string]$Cold.mainId, [string]$Cold.ownerId, [string]$Cold.petId, [string]$Pick.riderId, [string]$Pick.mountId)) { throw 'The load of the saved fight does not name its hostile.' }
    if ([string]$Pick.expect -cne 'on-foot' -or $Pick.waitSeconds -ne 0 -or [string]$Pick.transfer -cne 'none' -or $Pick.roof -ne $false) { throw 'The load of the saved fight expects the rider on foot at once and changes no area.' }
}

# The loading run by itself.
function Assert-KmcClosingColdEvidence($Request, $Cold, [switch]$PassThru) {
    $b = Get-KmcPlanField $Cold 'bearBoarCold'; $pick = $Request.bearBoarCold; $passed = New-Object 'System.Collections.Generic.List[string]'
    if ($null -eq $b) { throw 'Bear and Boar cold evidence is missing.' }
    if ($Request.scenario -cne 'bearboar-cold' -or [string]$b.producer -cne [string]$Request.cavalierCold.producerRunId -or [string]$b.expect -cne 'on-foot' -or [int]$b.waitSeconds -ne 0 -or [string]$b.riderId -cne [string]$pick.riderId -or
        [string]$b.mountId -cne [string]$pick.mountId -or [string]$b.profileId -cne [string]$pick.profileId) { throw 'The run does not echo its request.' }
    if ($b.finished -ne $true -or $b.admitted -ne $true -or $b.riderFound -ne $true -or $b.mountFound -ne $true) { throw 'The load did not find the saved rider and mount, or the run did not reach its end.' }
    $passed.Add('identity')
    foreach ($name in 'restoration','restorationAfter') { $r = Get-KmcPlanField $b $name
        if ($null -eq $r -or [int]$r.nativeLoadFailures -ne 0 -or -not [string]::IsNullOrEmpty([string]$r.nativeLoadFailure) -or $r.loadInFlight -ne $false) { throw "The product recorded a failed or unfinished load ($name)." }
        if ($r.semanticRestores -lt 1 -or $r.presentationRestores -ne 0) { throw "The product gave back $($r.semanticRestores) unit(s) and showed $($r.presentationRestores) pair(s), not some and none ($name)." } }
    if ([int]$b.restoration.semanticRestores -ne [int]$b.restorationAfter.semanticRestores) { throw 'Something was given back a second time after the load.' }
    $passed.Add('load'); $turns = Test-KmcClosingTurns ([string]$b.producer)
    foreach ($name in 'first','again','dismount','transfer','roof') { if ($null -ne (Get-KmcPlanField $b $name)) { throw "This load records no '$name'." } }
    if ($b.dismountOrdered -ne $false) { throw 'A Dismount was ordered.' }
    $kept = $(if ($turns) { @{ rider = [string]$pick.riderId; mount = [string]$pick.mountId; id = $null } } else { $null })
    foreach ($name in 'loaded','later') { $state = Get-KmcPlanField $b $name; if ($null -eq $state) { throw "The $name record is missing." }
        Assert-KmcClosingOnFoot $state $kept "The $name record" -Fresh
        # From the first look on it is this one, under its own name and generation.
        if ($turns) { $o = @($state.owners)[0]; $kept.id = [string]$o.id; $kept.generation = $o.generation }
        if ($state.inCombat -ne $true -or [string]$state.rider.id -cne [string]$pick.riderId -or [string]$state.mount.id -cne [string]$pick.mountId) { throw "The $name record is not of the saved two in their fight." } }
    if ($b.laterRow.mounted -ne $false -or [string]$b.laterRow.unit -cne 'rider') { throw 'The rider is still seated after the load.' }
    if ($b.encounter -ne $true) { throw 'The fight is not the one with the saved hostile.' }
    $passed.Add('on foot in the fight')
    $events = @(Get-KmcClosingEvents (Get-KmcPlanField $b 'events') 'The load')
    if ($turns) {
        $was = Get-KmcClosingFight $b.loaded 'The loaded fight'; $is = Get-KmcClosingFight $b.later 'The loaded fight, settled'
        foreach ($field in 'round','turn','actors') { Assert-KmcClosingSame $is.$field $was.$field "As the load settled the fight's $field" }
        if ([string]$was.turn.of -cne [string]$pick.riderId) { throw 'The loaded fight is not in the rider''s turn.' }
        Assert-KmcClosingSplit $is ([string]$pick.riderId) ([string]$pick.mountId) 'The loaded fight'
        # From the first frame of the process on: the load itself prepares nobody.
        [void](Get-KmcClosingRound $b.round $is $b.loaded.row.all $events 0 ([string]$pick.riderId) ([string]$pick.mountId) 'The round after the load')
    } else { [void](Get-KmcClosingOwed $b.loaded 'The loaded fight'); Assert-KmcClosingSeconds $b.clock $b.loaded.row $events 'The fight after the load' }
    $passed.Add('the fight goes on')
    $last = $b.final.state; Assert-KmcClosingOnFoot $last $null 'The end' -Fresh
    if ($last.inCombat -ne $false -or $b.final.row.mounted -ne $false -or $b.final.row.mountControl.enabled -ne $false) { throw 'The run did not end at peace, on foot and with Mount refused.' }
    $mode = Get-KmcPlanField $b 'mode'; if ($null -eq $mode -or $mode.turnBased -ne $turns -or $mode.autoEndRestored -ne $true) { throw 'The mode of the saved fight was not lent and given back.' }
    if ((Get-KmcPlanField $b 'modeRefreshes') -isnot [ValueType]) { throw 'The run does not say how often the game read its settings again.' }
    Assert-KmcPlanPreference $mode $turns
    $passed.Add('the end')
    if ($PassThru) { return ,$passed.ToArray() }
}

# The loading run against the record of the save.
function Assert-KmcClosingCold($Request, $Cold, $ProducerFixture) {
    $b = $Cold.bearBoarCold; $pick = $Request.bearBoarCold; $steps = @($ProducerFixture.plan.steps)
    if ($steps.Count -eq 0 -or [string]$steps[-1].do -cne 'save') { throw 'The producer''s last step is not its save.' }
    $r = $steps[-1].result; $saved = $r.saved; $done = $r.committed
    if ([string]$saved.riderId -cne [string]$pick.riderId -or [string]$saved.mountId -cne [string]$pick.mountId -or [string]$saved.profile -cne [string]$pick.profileId -or [string]$saved.foeId -cne [string]$Request.cavalierCold.chargeTargetId -or
        [string]$saved.manual.sha256 -cne [string]$Request.cavalierCold.manual.sha256) { throw 'The cold run was not told the pair, the hostile and the Manual its save run recorded.' }
    foreach ($unit in 'rider','mount') { foreach ($field in 'id','name','blueprint','size','originalSize','level','hp','reactions') { if ([string]$b.loaded.$unit.$field -cne [string]$done.$unit.$field) { throw "The loaded $unit's $field is $($b.loaded.$unit.$field), the saved one was $($done.$unit.$field)." } } }
    if ([Math]::Abs([double]$b.loaded.gameSeconds - [double]$saved.gameSeconds) -gt 1) { throw "The fight was loaded at game second $($b.loaded.gameSeconds), saved at $($saved.gameSeconds)." }
    if (Test-KmcClosingTurns ([string]$b.producer)) {
        $was = Get-KmcClosingFight $done 'The saved fight'; $is = Get-KmcClosingFight $b.loaded 'The loaded fight'
        foreach ($field in $was.Keys) { Assert-KmcClosingSame $is.$field $was.$field "The loaded fight's $field" }
        $kept = @($done.owners)[0]; Assert-KmcClosingOwners $b.loaded.owners @{ rider = $kept.rider; mount = $kept.mount; id = $kept.id; generation = $kept.generation } 'The loaded fight'
        # The rest of the round is that of the world that was never loaded: the same turns, begun with the same actions.
        Assert-KmcClosingSame (Get-KmcClosingAll $b.loaded.row.all 7) (Get-KmcClosingAll $done.row.all 7) 'The loaded fight: what everybody owes'
        Assert-KmcClosingSame (Get-KmcClosingRound $b.round $is $b.loaded.row.all $b.events 0 ([string]$pick.riderId) ([string]$pick.mountId) 'The round after the load') (Get-KmcClosingRound $r.round $was $done.row.all $r.events $r.rows[0].f ([string]$pick.riderId) ([string]$pick.mountId) 'The round after the save') 'The loaded round'
        Write-Host ("Saved fight: round $($was.round), turn of the rider, owed $(@($done.row.rider) -join '/'); loaded the same, on foot, $(@($b.round.turns).Count) turns to the next one of the rider"); return
    }
    # In real time what is owed has run off by the time that passed between the two looks, for everybody, and whatever anybody began since was announced.
    $was = Get-KmcClosingOwed $done 'The saved fight'; $is = Get-KmcClosingOwed $b.loaded 'The loaded fight'; $passed = ([long]$b.loaded.row.ticks - [long]$done.row.ticks) / 1e7
    if ($passed -lt 0) { throw "The fight was loaded $(-$passed) s before it was saved." }
    if ((@($was | ForEach-Object { "$($_.id)|$($_.fights)|$($_.initiative)" }) -join ';') -cne (@($is | ForEach-Object { "$($_.id)|$($_.fights)|$($_.initiative)" }) -join ';')) { throw 'Others fight in the loaded fight, or with another initiative.' }
    # The frames of the two processes have nothing to do with each other: the saved look stands before the first of the second.
    Assert-KmcClosingClock @($b.loaded.row) ([pscustomobject]@{ f = 0; ticks = $done.row.ticks; all = $done.row.all }) (@($b.events | Where-Object { $null -ne $_ -and $_.f -le $b.loaded.row.f })) 'The loaded fight'
    Write-Host ("Saved fight in real time, paused, owed $(@($done.row.rider) -join '/'); loaded $([Math]::Round($passed, 3)) s of its clock later, on foot, owed $(@($b.loaded.row.rider) -join '/')")
}
