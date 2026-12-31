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

# The clocks of a fight in turns, in seconds: when it, the round and the turn began, against the game's clock, how long it has gone on, what is left of the round.
function Get-KmcClosingTime($Time, [string]$What) {
    foreach ($name in 'now','start','round','turn','since','until') { if ($null -eq (Get-KmcPlanField $Time $name)) { throw "$What does not say how the clocks of the fight stand ($name)." } }
    if ([Math]::Abs(([long]$Time.now - [long]$Time.start) / 1e7 - [double]$Time.since) -gt 0.05) { throw "$What`: the fight has gone on for $($Time.since) s, by the game's clock $([Math]::Round(([long]$Time.now - [long]$Time.start) / 1e7, 3))." }
    return [ordered]@{ start = [Math]::Round([long]$Time.start / 1e7, 3); round = [Math]::Round([long]$Time.round / 1e7, 3); turn = [Math]::Round([long]$Time.turn / 1e7, 3); now = [Math]::Round([long]$Time.now / 1e7, 3)
        since = [Math]::Round([double]$Time.since, 3); until = [Math]::Round([double]$Time.until, 3) }
}
# The whole fight as the product saves it (SavedCombatData), each value by its path: the order as a list, everybody's own state and movement by who it is, the turn, the pair's part
# of it. Left out is what no turn and no action hangs on, or what follows from places and sizes: whom somebody threatens, where the AI would walk back to and when it thinks again,
# how the player's pointer would attack or step, how long a turn has waited for its end. The clocks of the fight are compared by themselves, in seconds.
$script:KmcClosingFree = '^(Start|RoundStart|TurnStart)Ticks$|^TimeSinceStart$|^TimeToNextRound$|^Engagements(\.|$)|^Actors\.[^.]+\.(ReturnPoint|ReturnYaw|DisengageTargets|AiDelayTicks)(\.|$)|^(Current|Paired\.Partner|Paired\.Boundary)\.(AttackMode|MovementLimit|GroundLimit|ModifyCurrent|ModifyRequested|SmartIndex|SmartManual|WaitedToEnd)$'
function Get-KmcClosingHeld($Record) {
    $held = @{}; $open = New-Object Collections.Stack; $open.Push(@('', $Record))
    while ($open.Count) { $path, $value = $open.Pop(); if ($path -cmatch $script:KmcClosingFree) { continue }
        if ($value -is [Management.Automation.PSCustomObject]) { foreach ($p in $value.PSObject.Properties) { $open.Push(@($(if ($path) { "$path.$($p.Name)" } else { $p.Name }), $p.Value)) }; continue }
        if ($value -is [array]) { $held["$path.Count"] = "$($value.Count)"
            for ($i = 0; $i -lt $value.Count; $i++) { $of = $(if ($path -ceq 'Actors') { [string]$value[$i].Native.Id } elseif ($path -ceq 'Allocations') { [string]$value[$i].ActorId } else { "$i" }); $open.Push(@("$path.$of", $value[$i])) }; continue }
        if ($held.ContainsKey($path)) { throw "The saved fight has $path twice." }
        $held[$path] = $(if ($null -eq $value) { 'nothing' } elseif ($value -is [bool] -or $value -is [string]) { "$value" } else { [string][Math]::Round([double]$value, 3) }) }
    return $held
}
function Assert-KmcClosingHeld($Is, $Right, [string]$What) {
    foreach ($k in @(@($Right.Keys) + @($Is.Keys) | Sort-Object -Unique)) { $a = $(if ($Is.ContainsKey($k)) { $Is[$k] } else { 'gone' }); $b = $(if ($Right.ContainsKey($k)) { $Right[$k] } else { 'nowhere' })
        if ($a -cne $b) { throw "$What has $k as $a, not $b." } }
}
# The initiative bonus and Dexterity, or the hash, of everybody in the order, by which the game parts two with one initiative; empty where a record says nothing of it.
function Get-KmcClosingTies($State, $Roster, [int[]]$At) {
    $ties = Get-KmcPlanField $State 'ties'; $of = [ordered]@{}; if ($null -eq $ties) { return $of }
    foreach ($id in @($Roster | ForEach-Object { [string]$_.ActorId } | Sort-Object)) { $v = @(Get-KmcPlanField $ties $id); if ($v.Count -eq 3) { $of[$id] = @($At | ForEach-Object { [long]$v[$_] }) } }
    return $of
}
# The fight as the product saves it: its clocks, round, whose turn, the order, and everybody's own state.
function Get-KmcClosingFight($State, [string]$What) {
    $f = Get-KmcPlanField $State 'fight'
    if ($null -eq $f -or $f.TurnBased -ne $true -or $null -eq $f.Current -or @($f.Roster).Count -lt 2 -or @($f.Actors).Count -lt 2) { throw "$What holds no fight in turns." }
    $moved = $f.Current.Movement
    return [ordered]@{
        clock = (Get-KmcClosingTime ([pscustomobject]@{ now = $State.row.ticks; start = $f.StartTicks; round = $f.RoundStartTicks; turn = $f.TurnStartTicks; since = $f.TimeSinceStart; until = $f.TimeToNextRound }) $What)
        round = [int]$f.Round; next = [string]$f.NextActor; surprise = [bool]$f.HasSurpriseRound
        turn = [ordered]@{ of = [string]$f.Current.ActorId; moved = [Math]::Round([double]$moved.TimeMoved, 3); stepped = [Math]::Round([double]$moved.MetresStepped, 3); surprise = [bool]$f.Current.ActingSurprise }
        list = @(@($f.Roster) | ForEach-Object { [string]$_.ActorId })
        order = @(@($f.Roster) | ForEach-Object { "$($_.ActorId)|$($_.Sequence)|$($_.InitiativeProcessed)|$($_.Surprising)|$($_.Surprised)|$($_.ActingSurprise)|$($_.InitiativeOverride)" })
        actors = @(@($f.Actors) | Sort-Object { [string]$_.Native.Id } | ForEach-Object { $n = $_.Native
            [ordered]@{ id = [string]$n.Id; fights = [bool]$_.InCombat; prepared = [bool]$_.Prepared; struck = [bool]$_.HitThisRound; initiative = "$($_.InitiativeRoll)|$($_.CachedInitiative)"; roll = [int]$_.InitiativeRoll; random = [int]$_.InitiativeRandom; swings = [int]$_.ExecutedAttacks
                left = (Get-KmcClosingActions @($n.Standard, $n.Move, $n.Swift)); waits = [Math]::Round([double]$n.Initiative, 3); reaction = [Math]::Round([double]$n.Reaction, 3); reactions = [int]$n.ReactionsRemaining } })
        paired = $(if ($null -eq $f.Paired) { $null } else { [ordered]@{ rider = [string]$f.Paired.RiderId; mount = [string]$f.Paired.MountId; release = [int]$f.Paired.SplitReleaseRound; pending = [int]$f.Paired.PendingSplitRound
                split = $(if ($null -eq $f.Paired.Activation) { $null } else { [bool]$f.Paired.Activation.Split })
                # The Bear's part of the rider's turn, which the product keeps after the dismount and ends with that turn (partnerContext, FinishPairedActivation).
                part = [bool]($f.Paired.BoundaryIsCurrent -eq $true -and $null -ne $f.Paired.Partner -and [string]$f.Paired.Partner.ActorId -ceq [string]$f.Paired.MountId) } })
        ties = (Get-KmcClosingTies $State $f.Roster @(0, 1)); hash = (Get-KmcClosingTies $State $f.Roster @(2))
        held = (Get-KmcClosingHeld $f)
    }
}

# The same in real time: who fights, with which initiative and reactions, what each one has done in his own round, and the clocks each one still owes (standard, move and
# swift action, initiative, reaction).
function Get-KmcClosingOwed($State, [string]$What) {
    $f = Get-KmcPlanField $State 'fight'
    if ($null -eq $f -or $f.TurnBased -ne $false -or $null -ne $f.Current -or @($f.Actors).Count -lt 2) { throw "$What holds no fight in real time." }
    return ,@(@($f.Actors) | Sort-Object { [string]$_.Native.Id } | ForEach-Object { $n = $_.Native
        [ordered]@{ id = [string]$n.Id; fights = [bool]$_.InCombat; prepared = [bool]$_.Prepared; struck = [bool]$_.HitThisRound; swings = [int]$_.ExecutedAttacks; initiative = "$($_.InitiativeRoll)|$($_.CachedInitiative)"; reactions = [int]$n.ReactionsRemaining
            left = @(@($n.Standard, $n.Move, $n.Swift, $n.Initiative, $n.Reaction) | ForEach-Object { [Math]::Round([double]$_, 3) }) } })
}

# What each one has done in his own round, from one look at a fight in real time to a later one: kept as it was, until a new round of his own begins and clears it
# (UnitCombatState.OnNewRound). Whether that round was due is for the clocks to say. A round announced in the very frame of the later look counts if the look shows its action run off.
function Assert-KmcClosingDone($Was, $Is, $Events, [string]$What) {
    foreach ($a in $Is.owed) { $b = @($Was.owed | Where-Object { $_.id -ceq $a.id }); if ($b.Count -ne 1) { throw "$What has others in the fight." }; $b = $b[0]
        $new = @($Events | Where-Object { [string]$_.k -ceq 'prepared' -and [string]$_.unit -ceq $a.id -and $_.f -ge $Was.f -and ($_.f -gt $Was.f -or $b.left[0] -gt 0) -and ($_.f -lt $Is.f -or ($_.f -eq $Is.f -and $a.left[0] -eq 0)) }).Count
        $right = @($b.prepared, $(if ($new) { $false } else { $b.struck }), $(if ($new) { 0 } else { $b.swings }))
        Assert-KmcClosingSame @($a.prepared, $a.struck, $a.swings) $right "$What`: what $($a.id) has done in its round (prepared, struck, blows)" }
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
# does not come to it. The rest of this round goes on in the saved order. The game sorts the next one anew (CombatController.StartRound): by the same initiatives and
# sequence, but between two that share both by what they are then, and the end of the growth has changed the Bear. An order that is not by initiative, or that a surprise or a
# delay bent, is not this case.
function Get-KmcClosingDue($Saved, [string]$RiderId, [string]$MountId, [string]$What) {
    $list = @($Saved.list); $at = [Array]::IndexOf($list, $RiderId); $rolls = @{}; foreach ($a in $Saved.actors) { $rolls[$a.id] = $a.roll }
    if ($at -lt 0 -or [Array]::IndexOf($list, $MountId) -lt 0 -or @($list | Sort-Object -Unique).Count -ne $list.Count) { throw "$What has an order without the two, or with somebody twice." }
    if ((@($list | Sort-Object) -join ',') -cne (@($Saved.actors | Where-Object { $_.fights } | ForEach-Object { $_.id } | Sort-Object) -join ',')) { throw "$What has others in its order than fight in it." }
    if ($Saved.next -or $Saved.round -lt 1 -or @($Saved.order | Where-Object { $_ -cnotlike '*|True|False|False|False|' }).Count) { throw "Not exercised: the order of $What is bent by a surprise, a delay or somebody new." }
    for ($i = 1; $i -lt $list.Count; $i++) { if ($rolls[$list[$i]] -gt $rolls[$list[$i - 1]]) { throw "Not exercised: the order of $What is not by initiative." } }
    $r = [int]$Saved.round; $due = New-Object 'System.Collections.Generic.List[string]'; $due.Add("$r|$RiderId")
    for ($i = $at + 1; $i -lt $list.Count; $i++) { if ($list[$i] -cne $MountId) { $due.Add("$r|$($list[$i])") } }
    foreach ($id in (Get-KmcClosingOrder $Saved $What)) { $due.Add("$($r + 1)|$id"); if ($id -ceq $RiderId) { break } }
    return ,$due.ToArray()
}

# The order of the next round as the game will sort it (CombatController.UnitsOrderComaprer, once surprises and delays are cleared): the higher initiative, the lower sequence,
# the higher bonus, Dexterity, random number and hash. Told from what everybody is once the growth is over, never from the turns that came.
function Get-KmcClosingOrder($Saved, [string]$What) {
    $all = @($Saved.order | ForEach-Object { $row = ([string]$_).Split('|'); $id = $row[0]; $a = @($Saved.actors | Where-Object { $_.id -ceq $id })[0]
        [pscustomobject]@{ id = $id; roll = $a.roll; sequence = [int]$row[1]; random = $a.random; tie = $(if ($Saved.ties.Contains($id) -and $Saved.hash.Contains($id)) { @($Saved.ties[$id]) + @($Saved.hash[$id]) } else { @($null, $null, $null) }) } })
    foreach ($same in @($all | Group-Object roll, sequence | Where-Object { $_.Count -gt 1 })) { foreach ($one in $same.Group) { if ($null -eq $one.tie[0]) { throw "$What does not say what parts $($one.id) from another with its initiative." } } }
    if (@($all | Group-Object { "$($_.roll)|$($_.sequence)|$($_.tie -join '|')|$($_.random)" } | Where-Object { $_.Count -gt 1 }).Count) { throw "Not exercised: nothing parts two in the order of $What." }
    $down = { param($By) @{ Expression = $By; Descending = $true } }
    return @($all | Sort-Object (& $down { $_.roll }), sequence, (& $down { $_.tie[0] }), (& $down { $_.tie[1] }), (& $down { $_.random }), (& $down { $_.tie[2] }) | ForEach-Object { $_.id })
}

# Nobody acts after the save: no order is given, the party's AI is off and the enemy's brain asleep, and both are saved so. An action or a reaction is no part of this case.
function Assert-KmcClosingQuiet($Events, [string]$What) {
    $loud = @($Events | Where-Object { [string]$_.k -cin 'act','reaction' }); if ($loud.Count) { throw "Not exercised: $What is not quiet, $($loud[0].unit) has $(if ([string]$loud[0].k -ceq 'act') { 'acted' } else { 'taken a reaction' }) in frame $($loud[0].f)." }
}

# The rest of the round after the split, from the saved turn to the rider's next one, held against the fight as it was saved ($Saved, Get-KmcClosingFight; $All, everybody's
# clocks then) and against nothing else: exactly the turns that order owes; one native preparation for each that begins, and none for the turn that goes on or for anybody
# out of turn; and through all of it one account of what everybody owes and of the clocks of the fight (UnitCombatCooldownsController.TickOnUnitTurnBased,
# TurnController.Prepare, ForceToEnd and End, CombatController.TickTime and StartRound). Time passes between two turns only, and runs off for everybody alike. Who ends a turn
# owes a standard action, and the player, who ends his at once, a move and a swift action too. The next one begins when nothing of his initiative and of the longer of his
# standard and move action is left (UnitEntityData.GetTimeToNextTurn), not before and not after. Then he owes nothing and has every reaction: as his turn starts, as it is
# his to play and until it is ended. The end of the rider's first turn is also that of the Bear's part of it, if the saved record holds one (paired.part): that says what the Bear has to pay, not the payment. A round that is
# wrong in the same way in both processes is refused here, by itself.
function Get-KmcClosingRound($Round, $Saved, $All, $Events, [long]$Since, [string]$RiderId, [string]$MountId, [string]$FoeId, [string]$What) {
    $turns = @(Get-KmcPlanField $Round 'turns' | Where-Object { $null -ne $_ }); $first = [int]$Saved.round; $until = Get-KmcPlanField $Round 'until'; $due = Get-KmcClosingDue $Saved $RiderId $MountId $What
    if ($Round.from -ne $first -or $null -eq $until -or $turns.Count -lt 2) { throw "$What does not go from the rider's turn in round $first to the next one." }
    foreach ($turn in $turns) { if ($null -ne (Get-KmcPlanField $turn 'pair')) { throw "$What has a pair again in the turn of $($turn.unit)." } }
    $ran = @($turns | ForEach-Object { "$($_.round)|$($_.unit)" }); if (($ran -join ', ') -cne ($due -join ', ')) { throw "$What has the turns $($ran -join ', '), not $($due -join ', ')." }
    if (@($Saved.list) -cnotcontains $FoeId) { throw "$What is without its hostile." }
    $began = @(Get-KmcClosingEvents $Events $What | Where-Object { $_.f -ge $Since -and $_.f -le $until }); Assert-KmcClosingQuiet $began $What
    foreach ($kind in 'prepared','turn') {
        $seen = @($began | Where-Object { [string]$_.k -ceq $kind }); $names = @($seen | ForEach-Object { "$($_.round)|$($_.unit)" }); $right = @($due[1..($due.Count - 1)])
        if (($names -join ', ') -cne ($right -join ', ')) { throw "$What has the native $(if ($kind -ceq 'turn') { 'turn starts' } else { 'preparations' }) $($names -join ', '), not $($right -join ', ')." }
        foreach ($e in $seen) { if ([string]$e.current -cne [string]$e.unit) { throw "$What prepared $($e.unit) in the turn of $($e.current)." }
            Assert-KmcClosingSame (Get-KmcClosingActions $e.left) @(0.0, 0.0, 0.0) "$What`: what $($e.unit) owes as its turn begins"
            if ($e.reactions -ne $e.most) { throw "$What`: $($e.unit) begins its turn with $($e.reactions) of $($e.most) reactions." } }
    }
    $owes = @{}; $ids = @(foreach ($p in $All.PSObject.Properties) { $p.Name; $v = @($p.Value | ForEach-Object { [double]$_ }); if ($v.Count -ne 8) { throw "$What says too little of $($p.Name)." }; $owes[$p.Name] = $v })
    if ((@($ids | Sort-Object) -join ',') -cne (@($Saved.list | Sort-Object) -join ',')) { throw "$What does not say what everybody in the order owes." }
    $starts = @($began | Where-Object { [string]$_.k -ceq 'turn' }); $clock = $Saved.clock; $part = $null -ne $Saved.paired -and $Saved.paired.part
    for ($i = 0; $i -lt $turns.Count; $i++) {
        $turn = $turns[$i]; $unit = [string]$turn.unit; $at = "the turn of $unit in round $($turn.round)"
        if ($i) {
            $e = $starts[$i - 1]; $new = $turn.round -ne $turns[$i - 1].round; $ended = [string]$turns[$i - 1].unit; $over = Get-KmcPlanField $turns[$i - 1] 'over'; if ($null -eq $over) { throw "$What does not say what the turn of $ended in round $($turns[$i - 1].round) cost." }
            # The end of the last turn, looked at before the next one begins.
            $after = "after the turn of $ended in round $($turns[$i - 1].round)"; $now = Get-KmcClosingTime (Get-KmcPlanField $over 'time') "$What, $after,"; $gone = $now.since - $clock.since
            Assert-KmcClosingTimes $now @($clock.start, $(if ($new) { $clock.now } else { $clock.round }), $clock.turn, $(if ($new) { 6.0 - $gone } else { $clock.until - $gone })) $gone "$What, $after"
            Assert-KmcClosingFighters $over.all $ids "$What, $after,"; $d = $owes[$ended]; $d[0] = 6.0; if ($ended -cne $FoeId) { $d[1] = [Math]::Max(3.0, $d[1]); $d[2] = 6.0 }
            if ($i -eq 1 -and $part) { $b = $owes[$MountId]; $b[0] = 6.0; $b[1] = [Math]::Max(3.0, $b[1]); $b[2] = 6.0 }
            # All the next one has to wait, from the end of this turn on: what ran off before this look counts with it.
            $d = $owes[$unit]; $wait = $d[3] + [Math]::Max($d[0], $d[1]); $ends = $clock.since
            Step-KmcClosingOwed $owes $gone; Assert-KmcClosingOwed $over.all $owes "$What, $after"; $clock = $now
            # The next one's start.
            $now = Get-KmcClosingTime (Get-KmcPlanField $e 'time') "$What, $at,"; $gone = $now.since - $clock.since
            Assert-KmcClosingTimes $now @($clock.start, $clock.round, $now.now, ($clock.until - $gone)) $gone "$What, $at"
            $waited = $now.since - $ends; if ([Math]::Abs($waited - $wait) -gt 0.05) { throw "$What`: $unit begins its turn in round $($turn.round) after $([Math]::Round($waited, 3)) s, and was to wait $([Math]::Round($wait, 3))." }
            Step-KmcClosingOwed $owes $gone; $d = $owes[$unit]; foreach ($k in 0..4) { $d[$k] = 0.0 }; $d[5] = $d[6]
            $seen = Get-KmcPlanField $e 'all'; Assert-KmcClosingFighters $seen $ids "$What, $at,"; Assert-KmcClosingOwed $seen $owes "$What, as $at begins"; $clock = $now
        }
        if ($unit -ceq $FoeId) { continue }
        # Everybody but the hostile is the player's: what he may do is what the game gave him, as his turn is his to play and until he ends it.
        foreach ($look in @('all','ended')[0..$(if ($i -eq $turns.Count - 1) { 0 } else { 1 })]) { $seen = Get-KmcPlanField $turn $look; if ($null -eq $seen) { throw "$What does not say what everybody owes in $at ($look)." }
            Assert-KmcClosingFighters $seen $ids "$What, $at,"; Assert-KmcClosingOwed $seen $owes "$What, $(if ($look -ceq 'all') { "in $at, his to play" } else { "as $at is ended" })" }
        if ($null -eq (Get-KmcPlanField $turn 'ready')) { throw "$What does not say what $unit owes in $at." }
        Assert-KmcClosingSame (Get-KmcClosingActions $turn.ready) (Get-KmcClosingActions @($turn.all.$unit)[0..2]) "$What`: what $unit owes in $at"
    }
    Assert-KmcClosingOwners $Round.owners $null "$What, over,"
    return ,@($turns | ForEach-Object { [ordered]@{ round = $_.round - $first; unit = [string]$_.unit; ready = $(if ($null -ne (Get-KmcPlanField $_ 'ready')) { Get-KmcClosingActions $_.ready }) } })
}
# Time that passes between two turns, for everybody: initiative first, then what is owed.
function Step-KmcClosingOwed($Owes, [double]$Gone) { foreach ($d in $Owes.Values) { $run = [Math]::Max(0.0, $Gone - $d[3]); $d[3] = [Math]::Max(0.0, $d[3] - $Gone); foreach ($k in 0, 1, 2, 4) { $d[$k] = [Math]::Max(0.0, $d[$k] - $run) } } }
function Assert-KmcClosingTimes($Now, $Right, [double]$Gone, [string]$What) {
    $is = @($Now.start, $Now.round, $Now.turn, $Now.until); $names = 'the start of the fight','the start of the round','the start of the turn','the rest of the round'
    foreach ($k in 0..3) { if ([Math]::Abs($is[$k] - $Right[$k]) -gt 0.05) { throw "$What`: $($names[$k]) is $($is[$k]) s, not $([Math]::Round($Right[$k], 3))." } }
    if ($Gone -lt -0.001) { throw "$What`: the time of the fight went back by $([Math]::Round(-$Gone, 3)) s." }
}
function Assert-KmcClosingFighters($All, $Ids, [string]$What) {
    if ($null -eq $All) { throw "$What does not say what everybody owes." }
    $here = @(foreach ($p in $All.PSObject.Properties) { $p.Name; if (@($p.Value).Count -ne 8) { throw "$What says too little of $($p.Name)." } })
    if (($here -join ',') -cne ($Ids -join ',') -and (@($here | Sort-Object) -join ',') -cne (@($Ids | Sort-Object) -join ',')) { throw "$What has others in the fight." }
}
$script:KmcClosingNames = 'a standard action','a move action','a swift action','initiative','a reaction'
function Assert-KmcClosingOwed($All, $Owes, [string]$What) {
    foreach ($id in $Owes.Keys) { $v = @($All.$id | ForEach-Object { [double]$_ }); $d = $Owes[$id]
        foreach ($k in 0..4) { if ([Math]::Abs($v[$k] - $d[$k]) -gt 0.05) { throw "$What`: $id owes $($v[$k]) s for $($script:KmcClosingNames[$k]), not $([Math]::Round($d[$k], 3))." } }
        if ($v[5] -ne $d[5] -or $v[6] -ne $d[6]) { throw "$What`: $id has $($v[5]) of $($v[6]) reactions, not $($d[5]) of $($d[6])." }
        if ([Math]::Abs($v[7] - $d[7]) -gt 0.001) { throw "$What`: $id is $($v[7]) s into its six seconds, not $($d[7])." } }
}

# A quiet fight in real time from $Start on (a row: frame, ticks, everybody's clocks), look by look, held against the game's own rules (UnitCombatCooldownsController,
# UnitTicksController) and its clock. Nobody acts, so that every look is a function of the start and of the time since, never of the look before: initiative first, then
# what is owed, runs off; a spent reaction is back once its clock has run off; a new round of somebody's own begins as his standard action has run off, once, and none for
# who owed none; the six seconds of everybody's round go on without a jump. The tolerance is that of the two clocks, for the whole of it, and on both sides of a boundary.
function Assert-KmcClosingClock($Rows, $Start, $Events, [string]$What, [double]$Tolerance = 0.1) {
    $ids = @($Start.all.PSObject.Properties | ForEach-Object { $_.Name }); if ($ids.Count -lt 2) { throw "$What has nobody to look at." }
    $from = @{}; foreach ($id in $ids) { $from[$id] = @($Start.all.$id | ForEach-Object { [double]$_ }); if ($from[$id].Count -ne 8) { throw "$What says too little of $id." } }
    # A round that began in the very frame of the start, before it was looked at, belongs to the time before.
    $news = @(Get-KmcClosingEvents $Events $What | Where-Object { $_.f -gt $Start.f -or ($_.f -eq $Start.f -and -not ([string]$_.k -ceq 'prepared' -and $from.ContainsKey([string]$_.unit) -and $from[[string]$_.unit][0] -le 0)) }); Assert-KmcClosingQuiet $news $What
    $rows = @($Rows | Where-Object { $null -ne $_ }); if (-not $rows.Count) { throw "$What was never looked at." }; $ticks = [long]$Start.ticks; $frame = [long]$Start.f; $gone = 0.0
    foreach ($row in $rows) {
        if ($null -eq $row.PSObject.Properties['pair'] -or $null -ne $row.pair) { throw "$What has a pair again in frame $($row.f)." }
        if ([long]$row.ticks -lt $ticks -or [long]$row.f -lt $frame) { throw "$What`: the clock went back." }
        $ticks = [long]$row.ticks; $frame = [long]$row.f; $gone = ($ticks - [long]$Start.ticks) / 1e7; Assert-KmcClosingFighters $row.all $ids "$What, frame $frame,"
        foreach ($id in $ids) {
            $v = [double[]]@($row.all.$id); $d = $from[$id]; $run = [Math]::Max(0.0, $gone - $d[3]); $said = "$What, frame $frame`: $id"
            foreach ($k in 0..4) { $right = [Math]::Max(0.0, $d[$k] - $(if ($k -eq 3) { $gone } else { $run }))
                if ([Math]::Abs($v[$k] - $right) -gt $Tolerance) { throw "$said owes $($v[$k]) s for $($script:KmcClosingNames[$k]), not $([Math]::Round($right, 3))." } }
            $back = $d[4] - $run; $may = @(if ($d[5] -ge $d[6]) { $d[5] } else { if ($back -ge -$Tolerance) { $d[5] }; if ($back -le $Tolerance) { $d[6] } })
            if ($v[6] -ne $d[6] -or $may -notcontains $v[5]) { throw "$said has $($v[5]) of $($v[6]) reactions, not $($may -join ' or ') of $($d[6])." }
            $off = [Math]::Abs($v[7] - ($d[7] + $gone) % 6.0); if ([Math]::Min($off, 6.0 - $off) -gt $Tolerance) { throw "$said is $($v[7]) s into its six seconds, not $([Math]::Round(($d[7] + $gone) % 6.0, 3))." }
        }
    }
    foreach ($e in @($news | Where-Object { $_.f -le $frame })) {
        if ([string]$e.k -ceq 'turn') { throw "$What has a turn of its own in real time." }
        $d = $from[[string]$e.unit]; $since = ([long]$e.ticks - [long]$Start.ticks) / 1e7
        if ($null -eq $d -or $d[0] -le 0 -or [Math]::Abs($since - $d[3] - $d[0]) -gt $Tolerance) { throw "$What, frame $($e.f)`: $($e.unit) began a new round out of its time." }
    }
    foreach ($id in $ids) { $n = @($news | Where-Object { $_.f -le $frame -and [string]$_.unit -ceq $id }).Count; $left = $from[$id][0] - [Math]::Max(0.0, $gone - $from[$id][3])
        if ($n -gt 1) { throw "$What`: $id began $n rounds of its own, not one." }
        if ($from[$id][0] -gt 0 -and -not $n -and $left -lt -$Tolerance) { throw "$What`: $id lost the new round its standard action had run off to." } }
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
    if (@($at.fight.Actors | Where-Object { [string]$_.Native.Id -ceq $rider -and $_.ExecutedAttacks -ge 1 }).Count -ne 1) { throw 'Not exercised: the game counts no blow of the rider in this round, so a load could lose none.' }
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
        # Time stood still: all the rest of the fight is as it was too. The parts that belong to turns, and to a pair, mean nothing here.
        $was = Get-KmcClosingHeld $at.fight; $is = Get-KmcClosingHeld $done.fight; foreach ($of in $was, $is) { foreach ($k in @($of.Keys | Where-Object { $_ -cmatch '^(Paired|Allocations)(\.|$)' })) { $of.Remove($k) } }
        # The dismount sets the rider down with the game's own Translocate, which bars reactions by and against him until the fight's next tick (UnitCombatEngagementController.Tick
        # takes the mark back as its last act). In a pause there is none, so the save holds that mark: his, and nobody else's.
        $mark = "Actors.$rider.PreventNextReaction"; if ($was[$mark] -cne 'False') { throw 'Not exercised: the rider was already barred from reactions before the save.' }; $was[$mark] = 'True'
        Assert-KmcClosingHeld $is $was 'After the wait the fight'
        Assert-KmcClosingSeconds $R.clock $done.row $events 'The fight after the save'; return
    }
    $was = Get-KmcClosingFight $at 'The state before the save'; $is = Get-KmcClosingFight $done 'The state after the commit'
    foreach ($field in 'clock','round','turn','actors') { Assert-KmcClosingSame $is.$field $was.$field "After the wait the fight's $field" }
    Assert-KmcClosingSplit $is $rider $mount 'The saved fight'; Assert-KmcClosingKept $was $is $rider $mount 'After the wait the fight'
    [void](Get-KmcClosingRound $R.round $is $done.row.all $events $rows[0].f $rider $mount ([string]$R.saved.foeId) 'The round after the save')
}

# The Bear is held back for the round in which its rider got off, and for no longer.
function Assert-KmcClosingSplit($Fight, [string]$RiderId, [string]$MountId, [string]$What) {
    $p = $Fight.paired
    if ($null -eq $p -or $p.rider -cne $RiderId -or $p.mount -cne $MountId -or $p.split -ne $true -or $p.release -ne $Fight.round) { throw "$What does not hold the Bear back for round $($Fight.round): $(ConvertTo-Json $p -Compress)" }
}

# What the dismount may change in the fight: the pair is split, the Bear held back for this round, and what either had spent by then may be noted (SplitPairedActivationAtRound,
# ObservePairedCosts). All else is as it was before the save was asked for: the order, whose turn it is, the Bear's part of it, what everybody was granted, has done and still owes.
function Assert-KmcClosingKept($Was, $Is, [string]$RiderId, [string]$MountId, [string]$What) {
    $right = $Was.held.Clone(); $right['Paired.Activation.Split'] = 'True'; $right['Paired.SplitReleaseRound'] = [string]$Was.round
    foreach ($side in @('Rider', $RiderId), @('Mount', $MountId)) { $left = @($Was.actors | Where-Object { $_.id -ceq $side[1] })[0].left; $i = 0
        foreach ($cost in 'Standard','Move','Swift') { $k = "Paired.Activation.$($side[0]).${cost}Observed"; $paid = $left[$i]; $i++
            if ($right.ContainsKey($k) -and $Is.held.ContainsKey($k) -and $right["Paired.Activation.$($side[0]).Granted"] -ceq 'True' -and $Is.held[$k] -ceq [string][Math]::Max([double]$right[$k], $paid)) { $right[$k] = $Is.held[$k] } } }
    Assert-KmcClosingHeld $Is.held $right $What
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
    # The mark of the dismount (Assert-KmcClosingSaveStep) may come back with the fight, for the rider alone, and is gone with its first tick.
    foreach ($look in @('loaded', [string]$pick.riderId), @('later', '')) { foreach ($a in @((Get-KmcPlanField $b $look[0]).fight.Actors)) { if ($a.PreventNextReaction -isnot [bool] -or ($a.PreventNextReaction -and [string]$a.Native.Id -cne $look[1])) { throw "The $($look[0]) fight bars $($a.Native.Id) from reactions." } } }
    $passed.Add('on foot in the fight')
    $events = @(Get-KmcClosingEvents (Get-KmcPlanField $b 'events') 'The load')
    if ($turns) {
        $was = Get-KmcClosingFight $b.loaded 'The loaded fight'; $is = Get-KmcClosingFight $b.later 'The loaded fight, settled'
        foreach ($field in 'clock','round','turn','actors','ties','hash') { Assert-KmcClosingSame $is.$field $was.$field "As the load settled the fight's $field" }; Assert-KmcClosingHeld $is.held $was.held 'As the load settled the fight'
        if ([string]$was.turn.of -cne [string]$pick.riderId) { throw 'The loaded fight is not in the rider''s turn.' }
        Assert-KmcClosingSplit $is ([string]$pick.riderId) ([string]$pick.mountId) 'The loaded fight'
        # From the first frame of the process on: the load itself prepares nobody.
        [void](Get-KmcClosingRound $b.round $is $b.loaded.row.all $events 0 ([string]$pick.riderId) ([string]$pick.mountId) ([string]$Request.cavalierCold.chargeTargetId) 'The round after the load')
    } else { Assert-KmcClosingDone @{ f = $b.loaded.row.f; owed = (Get-KmcClosingOwed $b.loaded 'The loaded fight') } @{ f = $b.later.row.f; owed = (Get-KmcClosingOwed $b.later 'The loaded fight, settled') } $events 'As the load settled'; Assert-KmcClosingSeconds $b.clock $b.loaded.row $events 'The fight after the load' }
    $passed.Add('the fight goes on')
    # A group is in combat for as long as it counts a fighter. One counted twice by the load outlives its last fighter, and the fight in turns goes on (runs cav08-bearboar-cold-bear-saveturns-01 and -02).
    $ending = @(Get-KmcPlanField $b 'ending' | Where-Object { $null -ne $_ }); if (-not $ending.Count) { throw 'The end of the loaded fight was not looked at.' }
    if (@($ending[0].groups | Where-Object { @($_.fighters).Count }).Count -lt 2) { throw 'The loaded fight has no two sides.' }
    foreach ($look in $ending) { foreach ($group in @($look.groups)) { $counted = Get-KmcPlanField $group 'counted'; $fight = @($group.fighters | Where-Object { $null -ne $_ }).Count
        if ($null -eq $counted -or [int]$counted -ne $fight) { throw "After the load the group $($group.id) counts $counted fighters for $fight." } } }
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
    # In real time a reaction may have come back since: the clocks below decide on it.
    foreach ($unit in 'rider','mount') { foreach ($field in @('id','name','blueprint','size','originalSize','level','hp') + @(if (Test-KmcClosingTurns ([string]$b.producer)) { 'reactions' })) { if ([string]$b.loaded.$unit.$field -cne [string]$done.$unit.$field) { throw "The loaded $unit's $field is $($b.loaded.$unit.$field), the saved one was $($done.$unit.$field)." } } }
    if ([Math]::Abs([double]$b.loaded.gameSeconds - [double]$saved.gameSeconds) -gt 1) { throw "The fight was loaded at game second $($b.loaded.gameSeconds), saved at $($saved.gameSeconds)." }
    if (Test-KmcClosingTurns ([string]$b.producer)) {
        $was = Get-KmcClosingFight $done 'The saved fight'; $is = Get-KmcClosingFight $b.loaded 'The loaded fight'
        # What the pair's turn held before the dismount is what both processes have to go on with: two that lost the same agree with each other.
        Assert-KmcClosingKept (Get-KmcClosingFight $r.before 'The fight before the save') $was ([string]$pick.riderId) ([string]$pick.mountId) 'After the wait the saved fight'
        foreach ($field in @($was.Keys | Where-Object { $_ -cnotin 'held','hash' })) { Assert-KmcClosingSame $is.$field $was.$field "The loaded fight's $field" }; Assert-KmcClosingHeld $is.held $was.held 'The loaded fight'
        $kept = @($done.owners)[0]; Assert-KmcClosingOwners $b.loaded.owners @{ rider = $kept.rider; mount = $kept.mount; id = $kept.id; generation = $kept.generation } 'The loaded fight'
        # The rest of the round is that of the world that was never loaded: the same turns, begun with the same actions.
        Assert-KmcClosingSame (Get-KmcClosingAll $b.loaded.row.all 7) (Get-KmcClosingAll $done.row.all 7) 'The loaded fight: what everybody owes'
        # The six seconds of each one's own round stand still in turns; the frames of the load before the turns are back may move them on by a little, never back.
        foreach ($p in $done.row.all.PSObject.Properties) { $on = ([double]@($b.loaded.row.all.($p.Name))[7] - [double]@($p.Value)[7] + 6.0) % 6.0; if ($on -gt 0.25 -and $on -lt 5.999) { throw "The loaded fight: $($p.Name) is $($on) s further into its six seconds than it was saved." } }
        $after = Get-KmcClosingRound $b.round $is $b.loaded.row.all $b.events 0 ([string]$pick.riderId) ([string]$pick.mountId) ([string]$saved.foeId) 'The round after the load'
        $then = Get-KmcClosingRound $r.round $was $done.row.all $r.events $r.rows[0].f ([string]$pick.riderId) ([string]$pick.mountId) ([string]$saved.foeId) 'The round after the save'
        # Two whom nothing but the hash of their objects parts may come in either order in either process: everything before it is held equal above, and each round against its own order.
        if ((@(Get-KmcClosingOrder $is 'The loaded fight') -join ',') -ceq (@(Get-KmcClosingOrder $was 'The saved fight') -join ',')) { Assert-KmcClosingSame $after $then 'The loaded round' }
        Write-Host ("Saved fight: round $($was.round), turn of the rider, owed $(@($done.row.rider) -join '/'); loaded the same, on foot, $(@($b.round.turns).Count) turns to the next one of the rider"); return
    }
    # In real time what is owed has run off by the time that passed between the two looks, for everybody, and whatever anybody began since was announced.
    $was = Get-KmcClosingOwed $done 'The saved fight'; $is = Get-KmcClosingOwed $b.loaded 'The loaded fight'; $passed = ([long]$b.loaded.row.ticks - [long]$done.row.ticks) / 1e7
    if ($passed -lt 0) { throw "The fight was loaded $(-$passed) s before it was saved." }
    if ((@($was | ForEach-Object { "$($_.id)|$($_.fights)|$($_.initiative)" }) -join ';') -cne (@($is | ForEach-Object { "$($_.id)|$($_.fights)|$($_.initiative)" }) -join ';')) { throw 'Others fight in the loaded fight, or with another initiative.' }
    # The frames of the two processes have nothing to do with each other: the saved look stands before the first of the second.
    Assert-KmcClosingClock @($b.loaded.row) ([pscustomobject]@{ f = 0; ticks = $done.row.ticks; all = $done.row.all }) (@($b.events | Where-Object { $null -ne $_ -and $_.f -le $b.loaded.row.f })) 'The loaded fight'
    Assert-KmcClosingDone @{ f = 0; owed = $was } @{ f = $b.loaded.row.f; owed = $is } @($b.events) 'The loaded fight'
    Write-Host ("Saved fight in real time, paused, owed $(@($done.row.rider) -join '/'); loaded $([Math]::Round($passed, 3)) s of its clock later, on foot, owed $(@($b.loaded.row.rider) -join '/')")
}
