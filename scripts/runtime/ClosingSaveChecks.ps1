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
        order = @(@($f.Roster) | Sort-Object { [int]$_.Sequence } | ForEach-Object { "$($_.ActorId)|$($_.InitiativeProcessed)|$($_.Surprising)|$($_.Surprised)|$($_.ActingSurprise)|$($_.InitiativeOverride)" })
        actors = @(@($f.Actors) | Sort-Object { [string]$_.Native.Id } | ForEach-Object { $n = $_.Native
            [ordered]@{ id = [string]$n.Id; fights = [bool]$_.InCombat; prepared = [bool]$_.Prepared; struck = [bool]$_.HitThisRound; initiative = "$($_.InitiativeRoll)|$($_.CachedInitiative)"; swings = [int]$_.ExecutedAttacks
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
    Assert-KmcClosingOwners $State.owners $Owner $What
    if ($left.owned -ne @($State.owners | Where-Object { $null -ne $_ }).Count) { throw "$What counts $($left.owned) registered pairs and names $(@($State.owners).Count)." }
    if ([string]$State.rider.size -cne 'Medium' -or [string]$State.mount.size -cne 'Medium') { throw "$What holds a $($State.rider.size) rider and a $($State.mount.size) Bear." }
    if (-not [string]::IsNullOrEmpty([string]$State.profile) -or [string]$State.refusal -cnotlike '*size*') { throw "$What is not refused for the size: '$($State.profile)', '$($State.refusal)'." }
    foreach ($unit in 'rider','mount') { if ($State.$unit.conscious -ne $true -or $State.$unit.dead -ne $false -or $State.$unit.inGame -ne $true) { throw "$What has a $unit who is not up and present." } }
    if ([string]$State.petOfRider -cne [string]$State.mount.id -or [string]$State.masterOfMount -cne [string]$State.rider.id) { throw "$What parted the rider and the companion." }
}

# The rest of the round after the split, from the saved turn to the rider's next one, held against the fight as it was saved ($Saved, Get-KmcClosingFight): the rider's
# turn goes on with what he had left; everybody else who fights has exactly one turn before his next; the Bear has none in this round, for it had its part with the
# rider, and at most one in the next, before him. A round that is wrong in the same way in both processes is refused here, by itself.
function Get-KmcClosingRound($Round, $Saved, [string]$RiderId, [string]$MountId, [string]$What) {
    $turns = @(Get-KmcPlanField $Round 'turns'); $first = [int]$Saved.round
    if ($Round.from -ne $first -or $turns.Count -lt 2 -or [string]$turns[0].unit -cne $RiderId -or [string]$turns[-1].unit -cne $RiderId -or $turns[0].round -ne $first -or $turns[-1].round -ne $first + 1) { throw "$What does not go from the rider's turn in round $first to the next one." }
    $at = $first
    foreach ($turn in $turns) {
        if ($null -ne (Get-KmcPlanField $turn 'pair')) { throw "$What has a pair again in the turn of $($turn.unit)." }
        if ($turn.round -lt $at -or $turn.round -gt $first + 1) { throw "$What has the turn of $($turn.unit) in round $($turn.round), after round $at." }; $at = $turn.round
    }
    foreach ($end in $turns[0], $turns[-1]) { if ($null -eq (Get-KmcPlanField $end 'ready')) { throw "$What does not say what the rider owes in round $($end.round)." } }
    Assert-KmcClosingSame (Get-KmcClosingActions $turns[0].ready) (@($Saved.actors | Where-Object { $_.id -ceq $RiderId })[0].left) "$What`: what the rider owes as his turn goes on"
    Assert-KmcClosingSame (Get-KmcClosingActions $turns[-1].ready) @(0.0, 0.0, 0.0) "$What`: what the rider owes as the next turn begins"
    $between = @(if ($turns.Count -gt 2) { $turns[1..($turns.Count - 2)] })
    if (@($between | Where-Object { [string]$_.unit -ceq $MountId -and $_.round -eq $first }).Count) { throw "$What gives the Bear a turn of its own in the round of the split." }
    foreach ($id in @($Saved.actors | Where-Object { $_.fights } | ForEach-Object { $_.id }) + @($between | ForEach-Object { [string]$_.unit }) | Sort-Object -Unique) {
        $count = @($between | Where-Object { [string]$_.unit -ceq $id }).Count
        if ($id -ceq $RiderId) { $right = $count -eq 0 } elseif ($id -ceq $MountId) { $right = $count -le 1 } else { $right = $count -eq 1 }
        if (-not $right) { throw "$What gives $id $count turn(s) before the rider's next one." }
    }
    Assert-KmcClosingOwners $Round.owners $null "$What, over,"
    return ,@($turns | ForEach-Object { [ordered]@{ round = $_.round - $first; unit = [string]$_.unit; ready = $(if ($null -ne (Get-KmcPlanField $_ 'ready')) { Get-KmcClosingActions $_.ready }) } })
}

# Seven seconds of a fight in real time after $Start (ticks, rider, mount): what the two owe runs off no faster than the game's own clock. New actions may be paid for;
# nothing is given back.
function Assert-KmcClosingClock($Rows, $Start, [string]$What) {
    $rows = @($Rows | Where-Object { $null -ne $_ }); if ($rows.Count -lt 20) { throw "$What has $($rows.Count) looks." }
    if (([long]$rows[-1].ticks - [long]$Start.ticks) / 1e7 -lt 6.5) { throw "$What ends too early." }
    $was = $Start
    foreach ($row in $rows) {
        if ($null -ne (Get-KmcPlanField $row 'pair')) { throw "$What has a pair again in frame $($row.f)." }
        $passed = ([long]$row.ticks - [long]$was.ticks) / 1e7; if ($passed -lt 0) { throw "$What`: the clock went back." }
        foreach ($unit in 'rider','mount') { for ($i = 0; $i -lt 3; $i++) {
            if ([double]@($row.$unit)[$i] -lt [double]@($was.$unit)[$i] - $passed - 0.05) { throw "$What`: in $([Math]::Round($passed, 3)) s the $unit's $(@('standard','move','swift')[$i]) action went from $(@($was.$unit)[$i]) to $(@($row.$unit)[$i]) s: it was given back." } } }
        $was = $row
    }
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
    foreach ($unit in 'rider','mount') { foreach ($field in 'id','blueprint','originalSize','level','hp','reactions') { if ([string]$at.$unit.$field -cne [string]$done.$unit.$field) { throw "The wait changed the $unit's $field from $($at.$unit.$field) to $($done.$unit.$field)." } } }
    if (-not $Turns) {
        Assert-KmcClosingSame (Get-KmcClosingOwed $done 'The state after the commit') (Get-KmcClosingOwed $at 'The state before the save') 'After the wait what everybody owes'
        Assert-KmcClosingClock $R.clock $done.row 'The fight after the save'; return
    }
    $was = Get-KmcClosingFight $at 'The state before the save'; $is = Get-KmcClosingFight $done 'The state after the commit'
    foreach ($field in 'round','turn','actors') { Assert-KmcClosingSame $is.$field $was.$field "After the wait the fight's $field" }
    Assert-KmcClosingSplit $is $rider $mount 'The saved fight'
    [void](Get-KmcClosingRound $R.round $is $rider $mount 'The round after the save')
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
    foreach ($name in 'loaded','later') { $state = Get-KmcPlanField $b $name; if ($null -eq $state) { throw "The $name record is missing." }
        Assert-KmcClosingOnFoot $state $(if ($turns) { @{ rider = [string]$pick.riderId; mount = [string]$pick.mountId; id = $null } } else { $null }) "The $name record" -Fresh
        if ($state.inCombat -ne $true -or [string]$state.rider.id -cne [string]$pick.riderId -or [string]$state.mount.id -cne [string]$pick.mountId) { throw "The $name record is not of the saved two in their fight." } }
    if ($b.laterRow.mounted -ne $false -or [string]$b.laterRow.unit -cne 'rider') { throw 'The rider is still seated after the load.' }
    if ($b.encounter -ne $true) { throw 'The fight is not the one with the saved hostile.' }
    $passed.Add('on foot in the fight')
    if ($turns) {
        $was = Get-KmcClosingFight $b.loaded 'The loaded fight'; $is = Get-KmcClosingFight $b.later 'The loaded fight, settled'
        foreach ($field in 'round','turn','actors') { Assert-KmcClosingSame $is.$field $was.$field "As the load settled the fight's $field" }
        if ([string]$was.turn.of -cne [string]$pick.riderId) { throw 'The loaded fight is not in the rider''s turn.' }
        Assert-KmcClosingSplit $is ([string]$pick.riderId) ([string]$pick.mountId) 'The loaded fight'
        [void](Get-KmcClosingRound $b.round $is ([string]$pick.riderId) ([string]$pick.mountId) 'The round after the load')
    } else { [void](Get-KmcClosingOwed $b.loaded 'The loaded fight'); Assert-KmcClosingClock (@($b.later.row) + @($b.clock)) $b.loaded.row 'The fight after the load' }
    $passed.Add('the fight goes on')
    $last = $b.final.state; Assert-KmcClosingOnFoot $last $null 'The end' -Fresh
    if ($last.inCombat -ne $false -or $b.final.row.mounted -ne $false -or $b.final.row.mountControl.enabled -ne $false) { throw 'The run did not end at peace, on foot and with Mount refused.' }
    $mode = Get-KmcPlanField $b 'mode'; if ($null -eq $mode -or $mode.turnBased -ne $turns -or $mode.autoEndRestored -ne $true) { throw 'The mode of the saved fight was not lent and given back.' }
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
        Assert-KmcClosingSame (Get-KmcClosingRound $b.round $is ([string]$pick.riderId) ([string]$pick.mountId) 'The round after the load') (Get-KmcClosingRound $r.round $was ([string]$pick.riderId) ([string]$pick.mountId) 'The round after the save') 'The loaded round'
        Write-Host ("Saved fight: round $($was.round), turn of the rider, owed $(@($done.row.rider) -join '/'); loaded the same, on foot, $(@($b.round.turns).Count) turns to the next one of the rider"); return
    }
    # In real time what is owed has run off by the time that passed between the two looks, and by nothing else; the enemy may have begun something new.
    $was = Get-KmcClosingOwed $done 'The saved fight'; $is = Get-KmcClosingOwed $b.loaded 'The loaded fight'; $passed = ([long]$b.loaded.row.ticks - [long]$done.row.ticks) / 1e7
    if ($passed -lt 0) { throw "The fight was loaded $(-$passed) s before it was saved." }
    if ((@($was | ForEach-Object { "$($_.id)|$($_.fights)|$($_.initiative)" }) -join ';') -cne (@($is | ForEach-Object { "$($_.id)|$($_.fights)|$($_.initiative)" }) -join ';')) { throw 'Others fight in the loaded fight, or with another initiative.' }
    for ($k = 0; $k -lt $was.Count; $k++) { for ($i = 0; $i -lt 5; $i++) {
        $due = [Math]::Max(0.0, $was[$k].left[$i] - $passed); $owes = $is[$k].left[$i]
        if ($owes -lt $due - 0.05 -or ($owes -gt $due + 0.05 -and $was[$k].id -cin @([string]$pick.riderId, [string]$pick.mountId))) { throw "The loaded fight: $($was[$k].id) owes $owes s of $(@('a standard action','a move action','a swift action','initiative','a reaction')[$i]), not $([Math]::Round($due, 3))." } } }
    Write-Host ("Saved fight in real time, paused, owed $(@($done.row.rider) -join '/'); loaded $([Math]::Round($passed, 3)) s of its clock later, on foot, owed $(@($b.loaded.row.rider) -join '/')")
}
