# The save of a fight in turns, paused, while the pair's size runs out (plan bearboar-bear-savepaused, RuntimeAutomationHost.ClosingSave.cs), and the run that loads
# it. The mount's growth ends between the request and the loader's first step on it, the one moment in which a save meets a pair that is too close in size and
# still mounted. Loaded by BearBoarCold.ps1, whose readers hand these two runs here. Offline test: scripts/Test-ClosingSaveReader.ps1.
function Test-KmcClosingWriter([string]$RunId) { return $RunId -cmatch '^cav08-plan-bearboar-bear-savepaused-0[1-4]$' }
function Test-KmcClosingCold([string]$RunId) { return Test-KmcClosingWriter ([string](Get-KmcBearBoarProducer $RunId)) }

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
        paired = $(if ($null -eq $f.Paired) { $null } else { [ordered]@{ rider = [string]$f.Paired.RiderId; mount = [string]$f.Paired.MountId; release = [int]$f.Paired.SplitReleaseRound; pending = [int]$f.Paired.PendingSplitRound; activation = ($null -ne $f.Paired.Activation) } })
    }
}

# On foot with nothing of the mounting left, for the size and for no other reason, both alive and still each other's.
function Assert-KmcClosingOnFoot($State, [string]$What) {
    Assert-KmcBearBoarPairRecord $State $What
    if ($State.mounted -ne $false -or $State.activePair -ne $false -or $null -ne $State.pairId) { throw "$What still holds a pair ($($State.pairState))." }
    $left = Get-KmcPlanField $State 'residue'
    if ($null -eq $left -or $left.views -ne $true -or $left.poses -ne 0 -or $left.carried -ne $false -or $left.points -ne 0 -or $left.owned -ne 0 -or $left.held -ne $false) { throw "$What left something of the mounting behind: $(ConvertTo-Json $left -Compress)" }
    if ([string]$State.rider.size -cne 'Medium' -or [string]$State.mount.size -cne 'Medium') { throw "$What holds a $($State.rider.size) rider and a $($State.mount.size) Bear." }
    if (-not [string]::IsNullOrEmpty([string]$State.profile) -or [string]$State.refusal -cnotlike '*size*') { throw "$What is not refused for the size: '$($State.profile)', '$($State.refusal)'." }
    foreach ($unit in 'rider','mount') { if ($State.$unit.conscious -ne $true -or $State.$unit.dead -ne $false -or $State.$unit.inGame -ne $true) { throw "$What has a $unit who is not up and present." } }
    if ([string]$State.petOfRider -cne [string]$State.mount.id -or [string]$State.masterOfMount -cne [string]$State.rider.id) { throw "$What parted the rider and the companion." }
}

# The rest of the round, from the saved turn to the rider's next one.
function Get-KmcClosingRound($Round, [string]$RiderId, [string]$What) {
    $turns = @(Get-KmcPlanField $Round 'turns')
    if ($turns.Count -lt 2 -or [string]$turns[0].unit -cne $RiderId -or [string]$turns[-1].unit -cne $RiderId -or $turns[0].round -ne $Round.from -or $turns[-1].round -ne $Round.from + 1) { throw "$What does not go from the rider's turn to the next one." }
    foreach ($turn in $turns) { if ($null -ne (Get-KmcPlanField $turn 'pair')) { throw "$What has a pair again in the turn of $($turn.unit)." } }
    if ($null -eq (Get-KmcPlanField $turns[-1] 'ready')) { throw "$What does not reach the rider's next turn." }
    Assert-KmcClosingSame (Get-KmcClosingActions $turns[-1].ready) @(0.0, 0.0, 0.0) "$What`: what the rider owes as the next turn begins"
    return ,@($turns | ForEach-Object { [ordered]@{ round = $_.round - $Round.from; unit = [string]$_.unit; ready = $(if ($null -ne (Get-KmcPlanField $_ 'ready')) { Get-KmcClosingActions $_.ready }) } })
}

# The step save of that plan: asked in the pair's own turn and in a pause, the effect gone before the save begins, one ordinary dismount during the wait, the pause and
# the clock untouched to the end, and nobody's actions, turn or round changed by it.
function Assert-KmcClosingSaveStep($R) {
    $at = Get-KmcPlanField $R 'before'; $done = Get-KmcPlanField $R 'committed'; $rows = @(Get-KmcPlanField $R 'rows')
    if ($null -eq $at -or $null -eq $done -or $rows.Count -lt 5) { throw 'The save step did not record its two states and its frames.' }
    Assert-KmcBearBoarPairRecord $at 'The state before the save'
    if ($at.mounted -ne $true -or $at.inCombat -ne $true -or $at.paused -ne $true -or [string]$at.mode -cne 'Default' -or [string]$at.rider.size -cne 'Medium' -or [string]$at.mount.size -cne 'Large') { throw 'The save was not prepared in a pause of the fight, with a Medium rider on the Large Bear.' }
    if ([string]$at.petOfRider -cne [string]$at.mount.id -or [string]$at.masterOfMount -cne [string]$at.rider.id) { throw 'The mount is not the rider''s own companion.' }
    $rider = [string]$at.rider.id; $left = Get-KmcClosingActions $at.row.rider
    if ([string]$at.row.turn -cne $rider -or $left[0] -le 0) { throw 'The save was not asked in the rider''s turn after the attack: there is nothing a load could give back.' }
    if ((@($rows[0..2] | ForEach-Object { [string]$_.at }) -join ',') -cne 'asked,effect,ended' -or [string]$rows[-1].at -cne 'after') { throw 'The frames do not begin with the request and the end of the effect.' }
    $ended = $rows[2]
    if ((@($rows[1].sizes) -join ',') -cne 'Medium,Large' -or (@($ended.sizes) -join ',') -cne 'Medium,Medium' -or [string]$rows[1].pair -cne 'Mounted' -or [string]$ended.pair -cne 'Mounted') { throw "Not exercised: as the save began, the pair was $($ended.pair) with $(@($ended.sizes) -join ' on ')." }
    if ($ended.scope -ne $false) { throw 'Not exercised: the save had begun before the effect ended.' }
    $off = -1
    for ($i = 0; $i -lt $rows.Count; $i++) {
        $row = $rows[$i]; $name = "Frame $($row.f) ($($row.at))"
        if ($row.paused -ne $true) { throw "$name is not paused." }
        if ($i -and ($row.f -lt $rows[$i - 1].f -or ($i -gt 2 -and $i -lt $rows.Count - 1 -and $row.f - $rows[$i - 1].f -gt 1))) { throw "$name does not follow frame $($rows[$i - 1].f)." }
        if ([long]$row.ticks -ne [long]$rows[0].ticks) { throw "$name`: the game's clock ran during the pause." }
        if ($row.round -ne $at.row.round -or [string]$row.turn -cne $rider) { throw "$name is in round $($row.round), the turn of '$($row.turn)'." }
        foreach ($unit in 'rider','mount') { Assert-KmcClosingSame (Get-KmcClosingActions $row.$unit) (Get-KmcClosingActions $at.row.$unit) "$name`: what the $unit owes" }
        $pair = Get-KmcPlanField $row 'pair'
        if ($off -lt 0 -and $null -eq $pair) { $off = $i } elseif ($off -ge 0 -and $null -ne $pair) { throw "$name has a pair again." }
        if ($off -lt 0 -and $row.scope -ne $false -and $i -ge 2) { throw "$name`: the save was being written with the rider still mounted." }
    }
    if ($off -lt 0) { throw 'The rider was never dismounted.' }
    if ($done.deferred - $at.deferred -ne 1) { throw "The save waited $($done.deferred - $at.deferred) time(s), not once." }
    if ([string]$done.row.wait -cne 'ReadyToSerialize') { throw "The save's wait ended with '$($done.row.wait)'." }
    Assert-KmcClosingOnFoot $done 'The state after the commit'
    if ($done.paused -ne $true -or $done.inCombat -ne $true) { throw 'After the commit the fight or its pause was over.' }
    foreach ($unit in 'rider','mount') { foreach ($field in 'id','blueprint','originalSize','level','hp','reactions') { if ([string]$at.$unit.$field -cne [string]$done.$unit.$field) { throw "The wait changed the $unit's $field from $($at.$unit.$field) to $($done.$unit.$field)." } } }
    $was = Get-KmcClosingFight $at 'The state before the save'; $is = Get-KmcClosingFight $done 'The state after the commit'
    foreach ($field in 'round','turn','actors') { Assert-KmcClosingSame $is.$field $was.$field "After the wait the fight's $field" }
    [void](Get-KmcClosingRound $R.round $rider 'The round after the save')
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
    $passed.Add('load')
    foreach ($name in 'first','again','dismount','transfer','roof') { if ($null -ne (Get-KmcPlanField $b $name)) { throw "This load records no '$name'." } }
    if ($b.dismountOrdered -ne $false) { throw 'A Dismount was ordered.' }
    foreach ($name in 'loaded','later') { $state = Get-KmcPlanField $b $name; if ($null -eq $state) { throw "The $name record is missing." }
        Assert-KmcClosingOnFoot $state "The $name record"
        if ($state.inCombat -ne $true -or [string]$state.rider.id -cne [string]$pick.riderId -or [string]$state.mount.id -cne [string]$pick.mountId) { throw "The $name record is not of the saved two in their fight." } }
    if ($b.laterRow.mounted -ne $false -or [string]$b.laterRow.unit -cne 'rider') { throw 'The rider is still seated after the load.' }
    if ($b.encounter -ne $true) { throw 'The fight is not the one with the saved hostile.' }
    $passed.Add('on foot in the fight')
    $was = Get-KmcClosingFight $b.loaded 'The loaded fight'; $is = Get-KmcClosingFight $b.later 'The loaded fight, settled'
    foreach ($field in 'round','turn','actors') { Assert-KmcClosingSame $is.$field $was.$field "As the load settled the fight's $field" }
    if ([string]$was.turn.of -cne [string]$pick.riderId) { throw 'The loaded fight is not in the rider''s turn.' }
    [void](Get-KmcClosingRound $b.round ([string]$pick.riderId) 'The round after the load')
    $passed.Add('the fight goes on')
    $last = $b.final.state; Assert-KmcClosingOnFoot $last 'The end'
    if ($last.inCombat -ne $false -or $b.final.row.mounted -ne $false -or $b.final.row.mountControl.enabled -ne $false) { throw 'The run did not end at peace, on foot and with Mount refused.' }
    $mode = Get-KmcPlanField $b 'mode'; if ($null -eq $mode -or $mode.turnBased -ne $true -or $mode.autoEndRestored -ne $true) { throw 'The turn-based preference was not lent and given back.' }
    Assert-KmcPlanPreference $mode $true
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
    $was = Get-KmcClosingFight $done 'The saved fight'; $is = Get-KmcClosingFight $b.loaded 'The loaded fight'
    foreach ($field in $was.Keys) { Assert-KmcClosingSame $is.$field $was.$field "The loaded fight's $field" }
    if ([Math]::Abs([double]$b.loaded.gameSeconds - [double]$saved.gameSeconds) -gt 1) { throw "The fight was loaded at game second $($b.loaded.gameSeconds), saved at $($saved.gameSeconds)." }
    # The rest of the round is that of the world that was never loaded: the same turns, begun with the same actions.
    Assert-KmcClosingSame (Get-KmcClosingRound $b.round ([string]$pick.riderId) 'The round after the load') (Get-KmcClosingRound $r.round ([string]$pick.riderId) 'The round after the save') 'The loaded round'
    Write-Host ("Saved fight: round $($was.round), turn of the rider, owed $(@($done.row.rider) -join '/'); loaded the same, on foot, $(@($b.round.turns).Count) turns to the next one of the rider")
}
