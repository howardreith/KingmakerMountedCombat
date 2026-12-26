param($Run)
# The penalty is judged by the entries the attack roll itself holds (event 'sources'), never by the product's log line or by the total.
# "UNQUALIFIED" is a fault of the setup and says nothing about the rule; "row ..." is a fault of the rule.
# No row is judged when anything common to the run failed: a general check of the reader, the list of mods, or the rider's feats.
$label = 'KMC_MountedRangedMovement_'; $bow = 'StandardLongbow:201f6150321e09048bd59e9b7f558cb0'; $threshold = 3.25; $margin = 0.1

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
        [pscustomobject]@{ id = $id; t = [double]$row.t; f = [int]$row.f; frames = $frames; seconds = $seconds; metres = $metres; least = $least } }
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
function Assert-Mounted([string]$Step) { if (-not (Test-KmcPlanRidden $Run.plan $Step) -or @((Get-KmcPlanRow $Run $Step).before | Where-Object { $_.unit -ceq 'riderMount' }).Count -ne 1) { throw "UNQUALIFIED the rider does not ride in $Step." }
    if ((Get-KmcPlanState $Run $Step 'riderMount' -Before).combat -ne $true) { throw "UNQUALIFIED the mount is not in combat in $Step." } }
# Turn-based: the rides and the shot belong to one turn of the rider, and native charged the mount this much movement in it.
function Get-TurnTravel([string]$Wait, [string]$Shot, $Roll) {
    $turn = @(Get-KmcPlanField $Roll 'turn'); $start = @(Get-KmcPlanTurns $Run | Where-Object { $_.step -ceq $Wait -and $_.unit -ceq 'rider' } | Select-Object -Last 1)
    if ($turn.Count -ne 3 -or $turn[1] -cne 'rider' -or $start.Count -ne 1 -or (@($start[0].turn) -join '/') -cne ($turn -join '/') -or
        @($Run.events | Where-Object { $_.k -ceq 'turn' -and $_.n -gt $start[0].n -and $_.n -lt $Roll.n -and [string]$_.unit -cnotin @('rider','riderMount') }).Count -or
        @($Run.events | Where-Object { $_.k -ceq 'turn' -and $_.n -gt $start[0].n -and $_.n -lt $Roll.n -and $_.phase -ceq 'end' }).Count) { throw "UNQUALIFIED $Shot is not in the turn of the rider that began in $Wait." }
    Assert-Mounted $Shot
    return [double]@((Get-KmcPlanState $Run $Shot 'riderMount' -Before).actions)[1]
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
}

Case 'D a shot on foot has no movement penalty' {
    $roll = Get-Shot 'shot-foot' 't-foot'
    if (Test-KmcPlanRidden $Run.plan 'shot-foot') { throw 'UNQUALIFIED the rider is not on foot in shot-foot.' }
    Assert-Penalty $roll 0 'D (on foot)'
}

Case 'C real time, a shot right after a long ride has -4 once' {
    $roll = Get-Shot 'shot-ride' 't-ride'; Assert-Mounted 'shot-ride'
    $names = 'ride-out','ride-back','ride-again','ride-return','ride-last'; foreach ($id in $names) { Assert-Mounted $id }
    $moved = Get-LeastTravel @(Get-Rides $names) $roll
    if ($moved -lt $threshold + $margin) { throw "UNQUALIFIED the mount surely moved for only $([Math]::Round($moved, 2)) s in the six seconds before shot-ride, and more than $threshold s are needed." }
    Assert-Penalty $roll -4 'C (real time, after the ride)'
}

Case 'A turn-based, a shot after one move has no movement penalty' {
    $roll = Get-Shot 'shot-one' 't-turns'; $used = Get-TurnTravel 'turn-one' 'shot-one' $roll; [void]@(Get-Rides 'one-back')
    if ($used -le 0 -or $used -gt 3) { throw "UNQUALIFIED the mount used $used s of movement before shot-one, not one move of up to 3 s." }
    Assert-Penalty $roll 0 'A (turn-based, one move)'
}

Case 'B turn-based, a shot after more than one move has -4 once' {
    $roll = Get-Shot 'shot-two' 't-turns'; $used = Get-TurnTravel 'turn-two' 'shot-two' $roll; $least = 0.0
    foreach ($ride in @(Get-Rides 'two-out','two-back','two-again')) { $least += $ride.least }
    # Twice: the time native charged the mount, and the least time the metres take at its full speed.
    if ($used -lt $threshold + $margin -or $least -lt $threshold + $margin) { throw "UNQUALIFIED the mount used $used s of movement before shot-two (at least $([Math]::Round($least, 2)) s by its metres), and more than $threshold s are needed." }
    Assert-Penalty $roll -4 'B (turn-based, more than one move)'
}
