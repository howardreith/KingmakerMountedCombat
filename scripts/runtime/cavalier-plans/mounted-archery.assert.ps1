param($Run)
# The penalty is judged by the entries the attack roll itself holds (event 'sources'), never by the product's log line or by the total.
# "UNQUALIFIED" is a fault of the setup and says nothing about the rule; "row ..." is a fault of the rule.
# No row is judged when anything common to the run failed: a general check of the reader, the list of mods, the rider's feats, or the proof that the
# product's rule was on. A missing penalty needs that proof from the game's mod log of this run (Read-CavalierPlanRun.ps1 -SessionLog, or a copy of the
# log in the run's folder); the log also tells how far the product itself saw the mount travel. It never decides whether the roll holds the penalty.
$label = 'KMC_MountedRangedMovement_'; $bow = 'StandardLongbow:201f6150321e09048bd59e9b7f558cb0'; $threshold = 3.25; $margin = 0.1

# The lines of this product in the game's mod log, or nothing without a log. A log is this run's when it holds the acceptance of this run's request.
function Get-SessionLines {
    $given = [string](Get-KmcPlanField $Request 'sessionLog'); $folder = [string](Get-KmcPlanField $Request 'evidenceRoot'); $files = @($given)
    if (-not $given) { $files = @(if ($folder -and (Test-Path -LiteralPath $folder)) { Get-ChildItem -LiteralPath $folder -File | Where-Object { $_.Extension -in '.txt','.log' } | ForEach-Object { $_.FullName } }) }
    $found = @(foreach ($file in $files) {
        $lines = @([IO.File]::ReadAllText($file) -split "`r?`n" | Where-Object { $_.StartsWith('[KingmakerMountedCombat] ', [StringComparison]::Ordinal) } | ForEach-Object { $_.Substring(25) })
        if (@($lines | Where-Object { $_ -ceq "Runtime automation request accepted: $($Request.runId) / cavalier-plan" }).Count -eq 1) { [pscustomobject]@{ lines = $lines } } })
    if ($found.Count -gt 1 -or ($given -and $found.Count -eq 0)) { throw "UNQUALIFIED $($found.Count) of the $($files.Count) mod logs are this run's, not one." }
    if ($found.Count) { return $found[0].lines }
}
# What the product itself wrote about the shots of this pair: mode, round, travel, outcome, contribution.
function Get-Judgements($Lines) {
    foreach ($line in @($Lines | Where-Object { $_ -clike 'Mounted ranged movement: *' })) {
        $of = @{}; foreach ($part in $line.Substring(25).TrimEnd('.').Split(';')) { $at = $part.IndexOf('='); if ($at -gt 0) { $of[$part.Substring(0, $at)] = $part.Substring($at + 1) } }
        if ($of.rider -cne $Run.units.rider.id -or $of.mount -cne $Run.units.riderMount.id -or $of.weapon -cne 'StandardLongbow') { continue }
        if ($of.normalTravel -cnotmatch '^\d+(\.\d+)?(E-\d+)?$') { throw "UNQUALIFIED the product's line has no readable travel: $line" }
        [pscustomobject]@{ mode = $of.mode; round = $of.round; travel = [double]::Parse($of.normalTravel, [Globalization.CultureInfo]::InvariantCulture); outcome = $of.outcome; contribution = $of.contribution }
    }
}
# The travel that the product saw for one shot, from the log, or nothing without a log. A shot of which the log is silent was never judged.
function Get-Seen([string]$Shot, $Roll) {
    $lines = @(Get-SessionLines); if ($lines.Count -eq 0) { return }
    $turn = Get-KmcPlanField $Roll 'turn'; $mode = $(if ($null -eq $turn) { 'RT' } else { 'TB' })
    $own = @(Get-Judgements $lines | Where-Object { $_.mode -ceq $mode } | Where-Object { $mode -ceq 'RT' -or $_.round -ceq [string]@($turn)[0] })
    if (@($own | ForEach-Object { "$($_.travel) $($_.outcome)" } | Select-Object -Unique).Count -ne 1) { throw "UNQUALIFIED the product's log holds $($own.Count) lines for $Shot, not one judgement." }
    return $own[0]
}
function Assert-Seen([string]$Shot, $Seen) { if ($null -ne $Seen -and ($Seen.travel -le $threshold -or $Seen.outcome -cne 'Applied')) { throw "UNQUALIFIED the product saw the mount travel for $($Seen.travel) s before $Shot ($($Seen.outcome)), and more than $threshold s are needed." } }
# One fight from the first ride to the roll. When the party's combat ends, the product forgets the travel, and native rolls the initiative of the pair
# anew when it begins again: that roll must stand before the first ride, and never after it.
function Assert-OneFight([string]$Spawn, [string[]]$Rides, [string]$Shot, $Roll) {
    $from = (Get-KmcPlanRow $Run $Rides[0]).events; $begun = (Get-KmcPlanRow $Run $Spawn).events; $rolled = @($Run.events | Where-Object { $_.k -ceq 'init' -and $_.n -gt $begun -and $_.n -lt $Roll.n })
    foreach ($unit in 'rider','riderMount') {
        if (@($rolled | Where-Object { $_.by -ceq $unit -and $_.n -le $from }).Count -eq 0) { throw "UNQUALIFIED the initiative of $unit before $($Rides[0]) is not in the record." }
        if (@($rolled | Where-Object { $_.by -ceq $unit -and $_.n -gt $from }).Count) { throw "UNQUALIFIED combat began anew for $unit between $($Rides[0]) and the roll of $Shot." }
        foreach ($id in $Rides) { foreach ($state in @((Get-KmcPlanState $Run $id $unit -Before), (Get-KmcPlanState $Run $id $unit))) { if ($state.combat -ne $true) { throw "UNQUALIFIED $unit is not in combat in $id." } } }
        if ((Get-KmcPlanState $Run $Shot $unit -Before).combat -ne $true) { throw "UNQUALIFIED $unit is not in combat in $Shot." }
    }
}

# The one bow shot of a step: one attack of the rider, its one roll with the declared natural 1, and no other attack by anyone.
function Get-Shot([string]$Step, [string]$Target) {
    $attacks = @(Get-KmcPlanEvents $Run $Step 'attack'); $rolls = @(Get-KmcPlanEvents $Run $Step 'roll')
    if ($attacks.Count -ne 1 -or $rolls.Count -ne 1) { throw "UNQUALIFIED $Step holds $($attacks.Count) attacks and $($rolls.Count) attack rolls, not one shot." }
    $a = $attacks[0]; $r = $rolls[0]
    if ($a.by -cne 'rider' -or $a.to -cne $Target -or $a.weapon -cne $bow -or $a.charge -or $a.opportunity -or $a.roll -ne $r.id) { throw "UNQUALIFIED $Step is not the rider's own shot with the longbow at $Target." }
    if ($r.attack -ne $a.id -or $r.by -cne 'rider' -or $r.to -cne $Target -or (Get-KmcPlanDie $r.d20) -ne 1 -or $r.hit -or $null -ne $r.auto) { throw "UNQUALIFIED $Step does not bind the declared natural 1 to its shot." }
    return $r
}
# The product's own entries in the roll: exactly one of Value from the full penalty's source, or with 0 none.
function Assert-Penalty($Roll, [int]$Value, [string]$Row) {
    if (@($failures | Where-Object { $_ -cnotmatch '^case [ABCD] ' }).Count) { throw 'UNQUALIFIED not judged, because a check common to the whole run failed.' }
    $own = @($Roll.sources | Where-Object { [string]$_.s -clike "${label}*" }); $have = @($own | ForEach-Object { "$($_.v)" }) -join ', '
    if ($Value -eq 0) { if ($own.Count) { throw "row ${Row}: the attack roll holds the mounted movement penalty ($have), and none is due." }; return }
    if ($own.Count -ne 1) { throw "row ${Row}: the attack roll holds the mounted movement penalty $($own.Count) times, not once ($Value)." }
    if ($own[0].v -ne $Value -or [string]$own[0].s -cnotlike "${label}Label:*") { throw "row ${Row}: the attack roll holds $have of $($own[0].s), not $Value." }
}
# The mount's rides of the named steps, each at least five metres long: its start, metres, seconds and frames on the move.
function Get-Rides([string[]]$Steps) {
    foreach ($id in $Steps) { $row = Get-KmcPlanRow $Run $id; $parts = @($row.result.walks | ForEach-Object { $_ } | Where-Object { $null -ne $_ })
        $metres = 0.0; $seconds = 0.0; $least = 0.0; $frames = 0
        foreach ($part in $parts) { $metres += [double]$part[0]; $seconds += [double]$part[1]; $frames += [int]$part[3]; $least += [double]$part[0] / ([double]$part[2] * 0.3048 / 3) }
        if ($parts.Count -eq 0 -or $metres -lt 5) { throw "UNQUALIFIED $id is no ride of five metres or more." }
        if ($frames -lt 1 -or $frames -gt $row.done.f - $row.f -or $seconds -gt $row.done.t - $row.t + 0.001) { throw "UNQUALIFIED $id does not hold the $frames frames and $seconds s of its ride." }
        [pscustomobject]@{ id = $id; t = [double]$row.t; f = [int]$row.f; endT = [double]$row.done.t; endF = [int]$row.done.f; frames = $frames; seconds = $seconds; metres = $metres; least = $least } }
}
# The least time on the move in the last six seconds before the roll. The product adds the exact length of each frame; the record's clock rounds each
# to a millisecond, so it is wrong by at most half of one for each frame. Counted from the start of a ride: all the time on the move since then, or six
# seconds without the time that the mount stood, whichever is less. Each start gives a true lower bound, so the best one holds.
function Get-LeastTravel($Rides, $Roll) {
    $half = 0.0005; $best = 0.0
    for ($i = 0; $i -lt $Rides.Count; $i++) {
        $moved = 0.0; $frames = 0; for ($j = $i; $j -lt $Rides.Count; $j++) { $moved += $Rides[$j].seconds; $frames += $Rides[$j].frames }
        $stood = [double]$Roll.t - $Rides[$i].t - $moved + $half * ([int]$Roll.f - $Rides[$i].f - $frames)
        $best = [Math]::Max($best, [Math]::Min($moved - $half * $frames, 6 - $stood))
    }
    return $best
}
# The most time on the move that the record allows there. No ride moved for longer than its own time, or than from the window's start to its end, and
# together they moved for no longer than from the window's start to the end of the last one; the clock's error is added this time.
function Get-MostTravel($Rides, $Roll) {
    $half = 0.0005; $sum = 0.0; $span = 0.0
    foreach ($ride in $Rides) {
        $left = [Math]::Max(0.0, [Math]::Min(6.0, 6 - ([double]$Roll.t - $ride.endT) + $half * ([int]$Roll.f - $ride.endF)))
        $sum += [Math]::Min($ride.seconds + $half * $ride.frames, $left); $span = [Math]::Max($span, $left)
    }
    return [Math]::Min($sum, $span)
}
function Assert-Mounted([string]$Step) { if (-not (Test-KmcPlanRidden $Run.plan $Step) -or @((Get-KmcPlanRow $Run $Step).before | Where-Object { $_.unit -ceq 'riderMount' }).Count -ne 1) { throw "UNQUALIFIED the rider does not ride in $Step." } }
# Turn-based: the rides and the shot belong to one turn of the rider, and native charged the mount this much movement in it.
function Get-TurnTravel([string]$Wait, [string]$Shot, $Roll) {
    $turn = @(Get-KmcPlanField $Roll 'turn'); $start = @(Get-KmcPlanTurns $Run | Where-Object { $_.step -ceq $Wait -and $_.unit -ceq 'rider' } | Select-Object -Last 1)
    if ($turn.Count -ne 3 -or $turn[1] -cne 'rider' -or $start.Count -ne 1 -or (@($start[0].turn) -join '/') -cne ($turn -join '/') -or
        @($Run.events | Where-Object { $_.k -ceq 'turn' -and $_.n -gt $start[0].n -and $_.n -lt $Roll.n -and [string]$_.unit -cnotin @('rider','riderMount') }).Count -or
        @($Run.events | Where-Object { $_.k -ceq 'turn' -and $_.n -gt $start[0].n -and $_.n -lt $Roll.n -and $_.phase -ceq 'end' }).Count) { throw "UNQUALIFIED $Shot is not in the turn of the rider that began in $Wait." }
    Assert-Mounted $Shot; $mount = Get-KmcPlanState $Run $Shot 'riderMount' -Before
    if ($mount.combat -ne $true) { throw "UNQUALIFIED riderMount is not in combat in $Shot." }
    return [double]@($mount.actions)[1]
}

Case 'Proper Flanking 2 is active in this game' {
    # The game's own list of its mods, written before its result and bound by the run's artifact list.
    $folder = [string](Get-KmcPlanField $Request 'evidenceRoot'); $leaf = 'runtime-loader-inventory.json'
    if (-not $folder -or -not (Test-Path -LiteralPath (Join-Path $folder $leaf)) -or -not (Test-Path -LiteralPath (Join-Path $folder 'runtime-artifacts.json'))) { throw 'UNQUALIFIED the game left no list of its mods.' }
    $listed = @((ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $folder 'runtime-artifacts.json')))).artifacts | Where-Object { $_.relativePath -ceq $leaf })
    if ($listed.Count -ne 1 -or $listed[0].sha256 -cne (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $folder $leaf)).Hash.ToLowerInvariant()) { throw 'UNQUALIFIED the list of mods is not the one this run wrote.' }
    $mods = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $folder $leaf)))
    foreach ($field in 'runId','commit','dllSha256') { if ([string]$mods.$field -cne [string]$Request.$field) { throw "UNQUALIFIED the list of mods has another $field." } }
    $entry = @($mods.observations.modEntries | Where-Object { $_.id -ceq 'ProperFlanking2' }); $loaded = @($mods.observations.loadedAssemblies | Where-Object { $_.name -ceq 'ProperFlanking20' })
    if ($mods.status -cne 'PASS' -or $entry.Count -ne 1 -or $entry[0].active -ne $true -or $entry[0].enabled -ne $true -or $loaded.Count -ne 1) { throw 'UNQUALIFIED Proper Flanking 2 is not active in this game.' }
}

Case 'The rider does not have the feat Mounted Archery' {
    # With it the penalty is -2, and an entry of -4 would be the fault.
    $known = @($Run.actors.rider.sheet.features | ForEach-Object { ([string]$_).Split(':')[1] })
    if ($known.Count -eq 0) { throw 'UNQUALIFIED the rider''s sheet lists no features.' }
    if ($known -ccontains 'b81926bca1d24a3997cdc8471a84014b') { throw 'UNQUALIFIED the rider has the feat Mounted Archery.' }
    # The product switches the whole rule off on purpose when the feat did not register or another mod withdrew it.
    $lines = @(Get-SessionLines)
    if ($lines.Count) {
        if (@($lines | Where-Object { $_ -clike '*Mounted Archery withdrawn for this session*' -or $_ -clike '*Mounted Archery feat blueprint registration*' }).Count) { throw 'UNQUALIFIED the product switched the rule off in this game.' }
        if (@($lines | Where-Object { $_ -clike 'Mounted Archery feat contract: *' }).Count -eq 0 -and @(Get-Judgements $lines | Where-Object { [string]$_.contribution -cne '0' }).Count -eq 0) { throw 'UNQUALIFIED the log does not show that the rule was on in this game.' }
    }
    elseif (@($Run.events | Where-Object { $_.k -ceq 'roll' } | ForEach-Object { $_.sources } | Where-Object { [string]$_.s -clike "${label}*" }).Count -eq 0) {
        throw 'UNQUALIFIED no roll holds the penalty, and without the mod log of this run nothing shows that the rule was on.' }
}

Case 'D a shot on foot has no movement penalty' {
    $roll = Get-Shot 'shot-foot' 't-foot'
    if (Test-KmcPlanRidden $Run.plan 'shot-foot') { throw 'UNQUALIFIED the rider is not on foot in shot-foot.' }
    Assert-Penalty $roll 0 'D (on foot)'
}

Case 'C real time, a shot right after a long ride has -4 once' {
    $roll = Get-Shot 'shot-ride' 't-ride'; Assert-Mounted 'shot-ride'
    $names = 'ride-out','ride-back','ride-again','ride-return','ride-last'; foreach ($id in $names) { Assert-Mounted $id }
    Assert-OneFight 'spawn-ride' $names 'shot-ride' $roll
    # The product's own window where the log holds it, if the record allows that figure; without the log only the travel that is certain by the record.
    $rides = @(Get-Rides $names); $moved = Get-LeastTravel $rides $roll; $most = Get-MostTravel $rides $roll; $seen = Get-Seen 'shot-ride' $roll; Assert-Seen 'shot-ride' $seen
    if ($null -ne $seen -and ($seen.travel -lt $moved - $margin -or $seen.travel -gt $most + $margin)) { throw "UNQUALIFIED the product's log has $($seen.travel) s of travel before shot-ride, and the record only $([Math]::Round($moved, 2)) to $([Math]::Round($most, 2)) s." }
    if ($null -eq $seen -and $moved -lt $threshold + $margin) { throw "UNQUALIFIED the mount surely moved for only $([Math]::Round($moved, 2)) s in the six seconds before shot-ride, and more than $threshold s are needed." }
    Assert-Penalty $roll -4 'C (real time, after the ride)'
}

Case 'A turn-based, a shot after one move has no movement penalty' {
    $roll = Get-Shot 'shot-one' 't-turns'; $used = Get-TurnTravel 'turn-one' 'shot-one' $roll; [void]@(Get-Rides 'one-back')
    if ($used -le 0 -or $used -gt 3) { throw "UNQUALIFIED the mount used $used s of movement before shot-one, not one move of up to 3 s." }
    # The product must have counted this move: without a movement record of this turn it adds nothing, whatever its rule for one move is.
    $seen = Get-Seen 'shot-one' $roll
    if ($null -ne $seen -and ($seen.travel -le 0 -or $seen.travel -gt $threshold -or $seen.outcome -cnotin @('WithinFirstMove','Applied'))) { throw "UNQUALIFIED the product saw the mount travel for $($seen.travel) s before shot-one ($($seen.outcome)), and one move of up to $threshold s is needed." }
    Assert-Penalty $roll 0 'A (turn-based, one move)'
}

Case 'B turn-based, a shot after more than one move has -4 once' {
    $roll = Get-Shot 'shot-two' 't-turns'; $used = Get-TurnTravel 'turn-two' 'shot-two' $roll; $least = 0.0
    foreach ($ride in @(Get-Rides 'two-out','two-back','two-again')) { $least += $ride.least }
    # Twice: the time native charged the mount, and the least time the metres take at its full speed.
    if ($used -lt $threshold + $margin -or $least -lt $threshold + $margin) { throw "UNQUALIFIED the mount used $used s of movement before shot-two (at least $([Math]::Round($least, 2)) s by its metres), and more than $threshold s are needed." }
    Assert-Seen 'shot-two' (Get-Seen 'shot-two' $roll)
    Assert-Penalty $roll -4 'B (turn-based, more than one move)'
}
