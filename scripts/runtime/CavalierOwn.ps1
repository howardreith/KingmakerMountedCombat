# Cavalier Sprint 08, what a player owns over a save (plan own-save, then scenario cavalier-own-cold): the readers of the save run's
# save step, of one cold run by itself, and of a cold run against its one save run. Everything is compared by native unique IDs and blueprint
# GUIDs; an effect's end is absolute game time, so it has to be the same number before the save and after the load.
#   - A record is refused unless it shows the eight expected units, one mounted pair and every kind of timed effect: an empty record proves nothing.
#   - What lasts (level, companions, hit points, pools, toggles, permanent effects, features) is the same in every record until an effect ends;
#     then only what the effect itself had given may go: the ward's reaction toggle and the shared feat.
#   - Each effect is there in every record before its end and gone in every one after it, and none appears that was not saved.
# Needs CavalierStrikeAttempts.ps1, CavalierPlan.ps1, CavalierTactician.ps1 and CavalierParty.ps1.

$script:KmcOwnHorizon = 120.0
$script:KmcOwnToggle = '3153e7c406cf55eea13e28bfc307300b'
$script:KmcOwnToggleBuff = '8ed41dab8e42b64cb5709668cde42ed3'
$script:KmcOwnEffects = [ordered]@{ "Lion's Call" = @('c4dbaf87690aadafe54ad2d5209fd4a8')
    'Danger Ward' = @('a5eb4e4826472ba29d887fa82377a975','91f919a8ccbdcfc27e9005ad2070d272','32856f6bc8ed6614615c215071957a9d')
    'Tactician share' = @('d43627e1ca57cb5b9cd47bd854b277e2','dcfb8dcde6d6a4e72e6216b4be920ebd','49fa1aaa57e7c0b1364b8950c7e9d09e','ecdbbee148c77d7e0e647f5d6078851a','177454335270efb2af1bd5008aa9d0e7',
        '2b725dc651ddffaf8a57668d3cfdc435','4e905840356d6bd2dcebd1b860f9dd24','6adb20e161903f14eae0075faf0d4715','5c59b6528e9bf130b956d3676b93d39c','716a064c8f0b02d4eead4cd6524eb107','b34c680e00fca056a4b8907c91784681') }

function Get-KmcOwnNumber($Value, [string]$What) { if (-not (Test-KmcPlanNumber $Value)) { throw "$What is not a number." }; return [double]$Value }
function Get-KmcOwnUnit($State, [string]$Id, [string]$What) { $rows = @($State.units | Where-Object { [string]$_.id -ceq $Id }); if ($rows.Count -ne 1) { throw "$What holds $($rows.Count) rows of $Id." }; return $rows[0] }

# A record that can be judged at all.
function Assert-KmcOwnRecord($State, [string]$What, [switch]$Whole, [switch]$Calm) {
    if ($null -eq $State) { throw "$What is missing." }
    [void](Get-KmcOwnNumber $State.gameSeconds "$What time")
    foreach ($flag in 'inCombat','paused','peaceful','turnBased') { if ($State.$flag -isnot [bool]) { throw "$What does not record $flag." } }
    if ($Calm -and ($State.inCombat -or $State.paused -or $State.turnBased -or -not $State.peaceful)) { throw "$What is not a quiet real-time record." }
    $units = @($State.units)
    if ($units.Count -ne 8 -or @($units | ForEach-Object { [string]$_.id } | Select-Object -Unique).Count -ne 8) { throw "$What does not hold the seven of the party and the hostile, each once." }
    foreach ($unit in $units) {
        if ([string]$unit.id -cnotmatch '^[0-9a-f-]{36}$' -or [string]$unit.blueprint -cnotmatch ':[0-9a-f]{32}$' -or -not (Test-KmcPlanInteger $unit.level) -or -not (Test-KmcPlanInteger $unit.hp)) { throw "$What names a unit without its identity." }
        foreach ($list in @('pools','toggles','buffs') + @(if ($Whole) { 'features' })) { if ($unit.$list -isnot [array]) { throw "$What lacks $list of $($unit.id)." } }
        foreach ($row in $unit.pools) { if (@($row).Count -ne 2 -or -not (Test-KmcPlanInteger $row[1])) { throw "$What has a malformed pool." } }
        foreach ($row in $unit.toggles) { if (@($row).Count -ne 2 -or $row[1] -isnot [bool]) { throw "$What has a malformed toggle." } }
        foreach ($row in $unit.buffs) { if (@($row).Count -ne 5 -or [string]$row[0] -cnotmatch ':[0-9a-f]{32}$') { throw "$What has a malformed effect." }; if ($null -ne $row[4]) { [void](Get-KmcOwnNumber $row[4] "$What effect end") } }
    }
}

# The timed effects that end within the two minutes the run watches, one row each.
function Get-KmcOwnTimed($State, [double]$Until) {
    foreach ($unit in $State.units) { foreach ($row in $unit.buffs) {
        if ($null -ne $row[4] -and [double]$row[4] -le $Until) { [pscustomobject]@{ unit = [string]$unit.id; buff = Get-KmcPlanGuid ([string]$row[0]); caster = [string]$row[1]; end = [double]$row[4]
            key = (@([string]$unit.id) + @($row[0..3] | ForEach-Object { [string]$_ })) -join '|' } } } }
}

# Everything else of one unit, as one line for each thing. After an effect has ended its own gifts are left out.
function Get-KmcOwnLasting($Unit, [double]$Until, [switch]$Ended, [switch]$Whole) {
    foreach ($name in 'blueprint','level','hp','master','pet','ai') { "$name " + [string]$Unit.$name }
    foreach ($row in $Unit.pools) { "pool $($row[0]) $($row[1])" }
    foreach ($row in $Unit.toggles) { if (-not $Ended -or (Get-KmcPlanGuid ([string]$row[0])) -cne $script:KmcOwnToggle) { "toggle $($row[0]) $($row[1])" } }
    foreach ($row in $Unit.buffs) { if (($null -eq $row[4] -or [double]$row[4] -gt $Until) -and (-not $Ended -or (Get-KmcPlanGuid ([string]$row[0])) -cne $script:KmcOwnToggleBuff)) { 'effect ' + (@($row | ForEach-Object { [string]$_ }) -join '|') } }
    if ($Whole) { foreach ($row in $Unit.features) { "feature $row" } }
}

function Assert-KmcOwnLasting($Before, $After, [double]$Until, [string]$What, [switch]$Ended, [switch]$Whole) {
    if ((@($Before.units | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') -cne (@($After.units | ForEach-Object { [string]$_.id } | Sort-Object) -join ',')) { throw "$What has other units." }
    foreach ($unit in $Before.units) {
        $a = @(Get-KmcOwnLasting $unit $Until -Ended:$Ended -Whole:$Whole | Sort-Object); $b = @(Get-KmcOwnLasting (Get-KmcOwnUnit $After ([string]$unit.id) $What) $Until -Ended:$Ended -Whole:$Whole | Sort-Object)
        if (($a -join "`n") -cne ($b -join "`n")) { $d = @(Compare-Object $a $b -CaseSensitive); throw "$What changes $($unit.id): $(@($d | Select-Object -First 3 | ForEach-Object { $_.SideIndicator + ' ' + $_.InputObject }) -join '; ')$(if ($d.Count -eq 0) { 'one thing is there twice' })." }
    }
}

# Two records between which nothing ends: the same things, the same effects and the same ends.
function Assert-KmcOwnSame($Before, $After, [double]$Until, [string]$What, [switch]$Whole) {
    Assert-KmcOwnLasting $Before $After $Until $What -Whole:$Whole
    if ([double]$After.gameSeconds -lt [double]$Before.gameSeconds - 0.001) { throw "$What runs backwards." }
    $a = @(Get-KmcOwnTimed $Before $Until | Sort-Object key, end); $b = @(Get-KmcOwnTimed $After $Until | Sort-Object key, end)
    foreach ($row in $a) { if (@($b | Where-Object { $_.key -ceq $row.key }).Count -eq 0) { throw "$What loses the effect $($row.key)." } }
    foreach ($row in $b) { if (@($a | Where-Object { $_.key -ceq $row.key }).Count -eq 0) { throw "$What gains the effect $($row.key)." } }
    if ($a.Count -ne $b.Count) { throw "$What has $($b.Count) timed effects, not $($a.Count)." }
    for ($i = 0; $i -lt $a.Count; $i++) { if ([Math]::Abs($a[$i].end - $b[$i].end) -gt 0.002) { throw "$What ends $($a[$i].key) at $($b[$i].end), not $($a[$i].end)." } }
}

# Every kind of effect the plan cast, and each key once.
function Assert-KmcOwnMix($State, [double]$Until, [string]$What) {
    $timed = @(Get-KmcOwnTimed $State $Until)
    foreach ($kind in $script:KmcOwnEffects.Keys) { if (@($timed | Where-Object { $_.buff -cin $script:KmcOwnEffects[$kind] }).Count -eq 0) { throw "$What shows no $kind." } }
    if (@($timed | ForEach-Object { $_.key } | Select-Object -Unique).Count -ne $timed.Count) { throw "$What holds one effect twice." }
    foreach ($row in $timed) { if ([double]$row.end -le [double]$State.gameSeconds) { throw "$What holds an effect past its end." } }
    $on = @($State.units | Where-Object { @($_.toggles | Where-Object { (Get-KmcPlanGuid ([string]$_[0])) -ceq $script:KmcOwnToggle -and $_[1] }).Count })
    $off = @($State.units | Where-Object { @($_.toggles | Where-Object { (Get-KmcPlanGuid ([string]$_[0])) -ceq $script:KmcOwnToggle -and -not $_[1] }).Count })
    if ($on.Count -ne 1 -or $off.Count -eq 0) { throw "$What shows the ward's reaction on for $($on.Count) and off for $($off.Count) units, not on for one and off for the others." }
}

# The one mounted pair: who, and whether the rider is where his mount is.
function Assert-KmcOwnPair($State, [string]$What, [string]$Rider, [string]$Mount, [switch]$Seated) {
    $pairs = @($State.pairs)
    if ($pairs.Count -ne 1 -or $pairs[0].state -cne 'Mounted' -or ($Rider -and ($pairs[0].rider -cne $Rider -or $pairs[0].mount -cne $Mount))) { throw "$What does not hold its one mounted pair." }
    $gap = 0.0; foreach ($i in 0,1,2) { $gap += [Math]::Pow((Get-KmcOwnNumber $pairs[0].riderAt[$i] "$What rider's place") - (Get-KmcOwnNumber $pairs[0].mountAt[$i] "$What mount's place"), 2) }; $gap = [Math]::Sqrt($gap)
    if ($Seated -and ($pairs[0].seated -ne $true -or $gap -gt 3)) { throw "$What shows the rider off his saddle (seated $($pairs[0].seated), $([Math]::Round($gap, 2)) m)." }
    return $gap
}

# What a record after the first one may hold: each effect before its end, none after it (later by no more than Late), none that is new.
function Assert-KmcOwnRoster($State, $First, [double]$Until, [double]$Late, [string]$What) {
    $now = @(Get-KmcOwnTimed $State $Until); $had = @(Get-KmcOwnTimed $First $Until); $at = [double]$State.gameSeconds
    foreach ($row in $now) { if (@($had | Where-Object { $_.key -ceq $row.key -and [Math]::Abs($_.end - $row.end) -le 0.002 }).Count -ne 1) { throw "$What holds $($row.key) until $($row.end), which the first record did not." } }
    if (@($now | ForEach-Object { $_.key } | Select-Object -Unique).Count -ne $now.Count) { throw "$What holds one effect twice." }
    foreach ($row in $had) {
        $held = @($now | Where-Object { $_.key -ceq $row.key }).Count -eq 1
        if (-not $held -and $at -lt $row.end - 0.002) { throw "$What lacks $($row.key), which ends at $($row.end), at $at." }
        if ($held -and $at -gt $row.end + $Late) { throw "$What still holds $($row.key), which ended at $($row.end), at $at." }
    }
    # The reaction toggle goes with the unit's last ward.
    foreach ($unit in $State.units) {
        $ward = @($now | Where-Object { $_.unit -ceq $unit.id -and $_.buff -cin $script:KmcOwnEffects['Danger Ward'] }).Count; $toggle = @($unit.toggles | Where-Object { (Get-KmcPlanGuid ([string]$_[0])) -ceq $script:KmcOwnToggle })
        $before = @((Get-KmcOwnUnit $First ([string]$unit.id) 'the first record').toggles | Where-Object { (Get-KmcPlanGuid ([string]$_[0])) -ceq $script:KmcOwnToggle })
        if ($toggle.Count -ne $(if ($ward) { $before.Count } else { 0 }) -or ($toggle.Count -and $toggle[0][1] -ne $before[0][1])) { throw "$What changes the ward's reaction of $($unit.id)." }
    }
    Assert-KmcOwnLasting $First $State $Until $What -Ended
}

function Get-KmcOwnGone($Before, $After, [double]$Until) { $keys = @(Get-KmcOwnTimed $After $Until | ForEach-Object { $_.key }); return @(Get-KmcOwnTimed $Before $Until | Where-Object { $keys -cnotcontains $_.key }) }

# In real time each change is recorded on the frame it happens, beside the moment just before it.
function Assert-KmcOwnExpiries($Rows, $Calm, $First, $Final, [double]$Until) {
    $rows = @($Rows); if ($rows.Count -eq 0) { throw 'No end of an effect is recorded.' }
    if (@($Calm).Count -ne $rows.Count -or @(@($Calm) | Where-Object { $_ -ne $true }).Count) { throw 'An effect ended in combat.' }
    $last = $First; $number = 0
    foreach ($row in $rows) {
        $number++; $what = "end $number"; $state = @($row.world); if ($state.Count -ne 1) { throw "$what holds no single record." }; $state = $state[0]
        Assert-KmcOwnRecord $state $what -Calm
        if ([Math]::Abs([double]$state.gameSeconds - (Get-KmcOwnNumber $row.gameSeconds "$what time")) -gt 0.002) { throw "$what is recorded at another time." }
        Assert-KmcOwnRoster $state $First $Until ($script:KmcTacticianTickSeconds + $script:KmcTacticianClockSlack) $what
        $gone = @(Get-KmcOwnGone $last $state $Until); if ($gone.Count -eq 0) { throw "$what ends nothing." }
        foreach ($effect in $gone) { Assert-KmcTacticianLag $row.gameSeconds ($effect.end - 0.001) "$what ($($effect.key))"; Assert-KmcTacticianBracket $script:KmcPartyRecord $row ($effect.end - 0.001) "$what ($($effect.key))" }
        [void](Assert-KmcOwnPair $state $what -Seated); $last = $state
    }
    if (@(Get-KmcOwnTimed $last $Until).Count) { throw 'The record stops before the last effect has ended.' }
    if ([double]$Final.gameSeconds -lt [double]$last.gameSeconds) { throw 'The final record precedes the last end.' }
}

# Turn by turn: the preferences set and returned, each new turn one record of one observed unit in order, and an effect gone only on a turn of
# its holder or its caster, at most one round after its end.
function Assert-KmcOwnRounds($Rows, $Mode, $First, $Final, [double]$Until) {
    $rows = @($Rows); $m = @($Mode)
    if ($m.Count -ne 4 -or $m[1] -ne $true -or $m[2] -ne $true -or $m[3] -ne $true) { throw 'The turn-based and automatic-End preferences were not set and restored exactly.' }
    if ($rows.Count -lt 2) { throw 'The turn-based run recorded fewer than two turns.' }
    $round = -1; $time = -1.0; $token = $null; $last = $First; $ids = @($First.units | ForEach-Object { [string]$_.id })
    foreach ($row in $rows) {
        $what = "round $($row.turn.round), turn of $($row.turn.unit)"
        Assert-KmcOwnRecord $row.state $what
        if ($row.turn.turnBased -ne $true -or $row.state.turnBased -ne $true -or $row.state.inCombat -ne $true -or $row.state.peaceful -ne $false -or -not (Test-KmcPlanInteger $row.turn.round) -or $row.turn.round -lt $round -or
            [double]$row.state.gameSeconds -lt $time -or $ids -cnotcontains [string]$row.turn.unit -or -not (Test-KmcPlanInteger $row.turn.token) -or $row.turn.token -eq 0 -or $row.turn.token -eq $token) { throw "$what is not the next turn of turn-based combat." }
        $round = $row.turn.round; $time = [double]$row.state.gameSeconds; $token = $row.turn.token
    }
    if ($rows[-1].turn.round -le $rows[0].turn.round) { throw 'The turn-based run never passed a round.' }
    $turns = @($rows | ForEach-Object { [string]$_.turn.round + '/' + [string]$_.turn.unit }); if (@($turns | Select-Object -Unique).Count -ne $turns.Count) { throw 'A unit has two recorded turns in one round.' }
    if ($Final.inCombat -ne $true -or [double]$Final.gameSeconds -lt $time -or [double]$Final.gameSeconds - $time -gt 6.0) { throw 'The final record is not the last turn''s.' }
    for ($i = 0; $i -le $rows.Count; $i++) {
        $state = if ($i -lt $rows.Count) { $rows[$i].state } else { $Final }; $turn = $rows[[Math]::Min($i, $rows.Count - 1)].turn; $what = "round $($turn.round), turn of $($turn.unit)"
        Assert-KmcOwnRoster $state $First $Until $script:KmcPartyTurnLate $what
        foreach ($effect in @(Get-KmcOwnGone $last $state $Until)) { if ([string]$turn.unit -cnotin @($effect.unit, $effect.caster)) { throw "$($effect.key) ends in $what." } }
        [void](Assert-KmcOwnPair $state $what); $last = $state
    }
    if (@(Get-KmcOwnTimed $Final $Until).Count) { throw 'The run stops before the last effect has ended.' }
}

# The plan's save step, called by the generic plan reader for every plan: without a declared save there is no trace of one.
function Assert-KmcOwnSaveStep($Request, $Fixture, $Plan, $Run) {
    $steps = @($Run.plan.steps | Where-Object { $_.do -ceq 'save' })
    if ((Test-KmcOwnWriter ([string]$Request.runId)) -ne ($steps.Count -eq 1) -or $steps.Count -gt 1) { throw 'The declared writer and the save step do not belong together.' }
    if ($steps.Count -eq 0) { if ($null -ne (Get-KmcPlanField $Fixture 'checkpoint') -or $null -ne (Get-KmcPlanField $Fixture 'foe') -or $null -ne (Get-KmcPlanField $Plan 'peace')) { throw 'A plan without a save step carries a save.' }; return }
    $result = (Get-KmcPlanRow $Run ([string]$steps[0].id)).result; $at = $result.atSave; $done = $result.committed; $cp = $Fixture.checkpoint; $src = $Request.cavalierCold.manual
    Assert-KmcOwnRecord $at 'the record at the save' -Whole -Calm; Assert-KmcOwnRecord $done 'the record after the write' -Whole -Calm
    $until = [double]$at.gameSeconds + $script:KmcOwnHorizon
    Assert-KmcOwnMix $at $until 'the record at the save'; Assert-KmcOwnSame $at $done $until 'the write' -Whole
    $ridden = [pscustomobject]@{ rider = [string]$Run.units.rider.id; mount = [string]$Run.units.riderMount.id }
    [void](Assert-KmcOwnPair $at 'the record at the save' $ridden.rider $ridden.mount -Seated); [void](Assert-KmcOwnPair $done 'the record after the write' $ridden.rider $ridden.mount -Seated)
    $kept = @($Run.plan.steps | Where-Object { $_.do -ceq 'spawn' -and (Get-KmcPlanField $_ 'peace') })
    if ($kept.Count -ne 1 -or $Fixture.foe.id -cne $Run.units.([string]$kept[0].as).id -or (@($at.units | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') -cne (@((@($Run.party) + [string]$kept[0].as) | ForEach-Object { [string]$Run.units.$_.id } | Sort-Object) -join ',')) { throw 'The save does not hold the party and its one kept hostile.' }
    if ($cp.manual.fileName -cne $script:KmcOwnLeaf -or $cp.manual.internalName -cne 'KMC_CAV_OWN' -or $cp.manual.sha256 -cnotmatch '^[0-9a-f]{64}$' -or -not (Test-KmcPlanInteger $cp.manual.length) -or $cp.manual.length -le 0 -or
        $cp.manual.gameId -cne $src.gameId -or $cp.manual.area -cne $src.area -or $cp.inputSha256 -cne $src.sha256 -or $cp.inCombat -ne $false -or $cp.saveAllowed -ne $true -or $cp.nativeNumber -ne 2 -or
        $cp.loads -ne 1 -or $cp.writes -ne 1 -or $cp.callbacks -ne 1 -or $cp.requestedFrame -ne $at.frame -or $cp.completedFrame -lt $cp.requestedFrame -or $done.frame -lt $cp.completedFrame) { throw 'The guarded Manual is not the one declared checkpoint, written on the frame of its record.' }
    if ((ConvertTo-Json $cp.before -Depth 8 -Compress) -cne (ConvertTo-Json $cp.after -Depth 8 -Compress)) { throw 'Saving changed the foundation owner.' }
    Assert-KmcPartyPeace $Plan.peace
}

# The owners of the mounted controls at the finish of a cold run: everybody with a companion, his mounted one first.
function Get-KmcOwnControlOwners($Holder) {
    $ids = @($Holder.party.first.units | Where-Object { $null -ne $_.pet } | ForEach-Object { [string]$_.id })
    if ($ids.Count -ne 3) { throw 'The own-state control owners are not the three Cavaliers.' }
    return $ids
}

function Get-KmcOwnUntil($Party) { return (Get-KmcOwnNumber $Party.first.gameSeconds 'load time') + $script:KmcOwnHorizon }

# One cold run by itself.
function Assert-KmcCavalierOwnColdEvidence($Request, $Cold) {
    $p = $Cold.party; $turns = $Request.runId -cin @('cav08-own-cold-03','cav08-own-cold-04')
    Invoke-KmcPartySteps @(
        { if ($Request.scenario -cne 'cavalier-own-cold' -or !(Test-KmcOwnPair $Request.runId $Request.cavalierCold.producerRunId) -or $p.hostile -cne $Request.cavalierCold.chargeTargetId -or
            $null -ne (Get-KmcPlanField $Cold 'combatFixture') -or ($null -ne (Get-KmcPlanField $p 'rounds')) -ne $turns -or ($null -ne (Get-KmcPlanField $p 'expiries')) -eq $turns) { throw 'The own cold source, run or mode differs.' } }
        { foreach ($name in 'first','settled','later') { Assert-KmcOwnRecord $p.$name $name -Whole -Calm }
          if ((Get-KmcOwnNumber $p.first.gameSeconds 'load time') -lt (Get-KmcOwnNumber $p.savedGameSeconds 'serialized clock') - 0.001) { throw 'The first loaded record precedes the serialized game clock.' }
          Assert-KmcOwnMix $p.first (Get-KmcOwnUntil $p) 'the first record' }
        { $until = Get-KmcOwnUntil $p; Assert-KmcOwnSame $p.first $p.settled $until 'settling' -Whole; Assert-KmcOwnSame $p.settled $p.later $until 'three seconds' -Whole
          if ([double]$p.later.gameSeconds - [double]$p.settled.gameSeconds -lt 1) { throw 'The clock stood still.' } }
        { $pair = @($p.first.pairs); if ($pair.Count -ne 1) { throw "The first record holds $($pair.Count) mounted pairs." }
          $gap = Assert-KmcOwnPair $p.first 'the first record'; foreach ($name in 'settled','later') { [void](Assert-KmcOwnPair $p.$name $name $pair[0].rider $pair[0].mount -Seated) }
          Write-Host ("OWN first frame after the load: pair $($pair[0].state), seated $($pair[0].seated), rider at $(@($pair[0].riderAt) -join ' '), mount at $(@($pair[0].mountAt) -join ' '), {0:0.00} m apart" -f $gap) }
        { $until = Get-KmcOwnUntil $p; Assert-KmcOwnRecord $p.final 'the final record' -Whole -Calm:(!$turns)
          if ($turns) { Assert-KmcOwnRounds $p.rounds $p.mode $p.first $p.final $until } else { Assert-KmcOwnExpiries $p.expiries $p.expiryCalm $p.first $p.final $until }
          Assert-KmcOwnRoster $p.final $p.first $until $script:KmcPartyTurnLate 'the final record'
          # Beside what ended, only the one shared feat leaves its recipients.
          $feats = @(); foreach ($unit in $p.first.units) {
            $after = @((Get-KmcOwnUnit $p.final ([string]$unit.id) 'the final record').features); $lost = @(Compare-Object @($unit.features) $after -CaseSensitive)
            if (@($lost | Where-Object { $_.SideIndicator -cne '<=' }).Count -or $lost.Count -gt 1) { throw "The features of $($unit.id) changed: $(@($lost | ForEach-Object { $_.SideIndicator + ' ' + $_.InputObject }) -join '; ')." }
            if ($lost.Count) { if (@(Get-KmcOwnTimed $p.first $until | Where-Object { $_.unit -ceq $unit.id -and $_.buff -cin $script:KmcOwnEffects['Tactician share'] }).Count -eq 0) { throw "$($unit.id) lost a feature nobody had shared." }; $feats += [string]$lost[0].InputObject } }
          if (@($feats | Select-Object -Unique).Count -gt 1) { throw 'More than one shared feat went.' } }
        { Assert-KmcPartyPeace $p.peace }
    ) @('identity','loaded state','continuity','pair','ends','guard')
}

# A cold run against its one save run: the same state, at a clock the save run wrote.
function Assert-KmcCavalierOwnCold($Request, $Cold, $Producer) {
    $p = $Cold.party; $step = @($Producer.plan.steps | Where-Object { $_.do -ceq 'save' }); $q = if ($step.Count -eq 1) { $step[0].result } else { $null }; $units = $Producer.plan.units
    Invoke-KmcPartySteps @(
        { if ($null -eq $q -or !(Test-KmcOwnPair $Request.runId $Request.cavalierCold.producerRunId) -or $Producer.runId -cne $Request.cavalierCold.producerRunId -or $Producer.foe.id -cne $p.hostile -or
            $Request.cavalierCold.manual.sha256 -cne $Producer.checkpoint.manual.sha256) { throw 'The cold run does not read its own producer.' } }
        { $until = [double]$q.atSave.gameSeconds + $script:KmcOwnHorizon; Assert-KmcOwnSame $q.atSave $p.first $until 'the save and load' -Whole }
        { $saved = Get-KmcOwnNumber $p.savedGameSeconds 'serialized clock'
          if ($saved -lt [double]$q.atSave.gameSeconds - 0.001 -or $saved -gt [double]$q.committed.gameSeconds + 0.001) { throw 'The serialized game clock is not the producer''s write.' }
          if ([double]$p.first.gameSeconds - $saved -gt 2) { throw 'The first record is later than the load explains.' } }
        { [void](Assert-KmcOwnPair $p.first 'the first record' ([string]$units.rider.id) ([string]$units.riderMount.id)) }
    ) @('lineage','persistence','clock','pair')
}
