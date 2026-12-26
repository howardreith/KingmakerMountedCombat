param($Run)
# Q10 in turn-based combat (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Game time stands still inside a turn, so a move shows its speed by the mount's own
# statistic in every frame of it; a charge shows the product's range and the speed its agent was given. Turns are counted by native's own announcements.
$rush = 'CavalierFlameRushBuff'; $blaze = 'CavalierFlameBlazeBuff'; $use = 'CavalierFlameBlazeUse'
function Speed([string]$Step, [string]$Unit, [switch]$Before) { return [int](Get-KmcPlanState $Run $Step $Unit -Before:$Before).speed }
# One order's whole walk at one speed: a speed that changes on the way begins another part. The Rush may go in the frame in which the path is over, so
# of a first move (Settled, the speed after it) the one last step may be a second part, at that speed and with the path over. No other walk has a
# second part, and none a third. (-or and -and bind alike in PowerShell: one test each.)
function Walked([string]$Step, [int]$Settled = 0) {
    $r = (Get-KmcPlanRow $Run $Step).result; $walks = @($r.walks); if ($r.orders -ne 1 -or $walks.Count -ne 1) { throw "$Step took $($r.orders) orders: no single move." }; $parts = @($walks[0])
    if ([double]$parts[0][0] -lt 2.5) { throw "$Step walked $([Math]::Round([double]$parts[0][0], 2)) m only at its first speed." }
    $whole = $parts.Count -eq 1; if ($parts.Count -eq 2) { $last = $parts[1]; $whole = ($Settled -ne 0) -and ([int]$last[2] -eq $Settled) -and ($last[3] -eq 1) -and ($last[4] -eq 0) }
    if (-not $whole) { throw "The speed changed on the way in ${Step}: $(@($parts | ForEach-Object { @($_) -join '/' }) -join ' ')" }; return [int]$parts[0][2]
}
function Given([string]$Buff) { return @($Run.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -clike "${Buff}:*" }) }
# Every preparation and every end that native announced, in their order: each turn opens with its own unit's, closes before another opens, and each of
# his holds one preparation of the mount inside it. Nothing else is prepared, and the mount opens none.
function Open-Turns {
    $all = @(); $open = $null
    foreach ($e in @($Run.events | Where-Object { $_.k -ceq 'turn' })) {
        $who = [string]$e.unit
        if ($e.phase -ceq 'end') { if (($null -eq $open) -or ($open.unit -cne $who)) { throw "A turn of $who ended that was not open." }; $open.to = [int]$e.n; $open = $null; continue }
        $turn = @(Get-KmcPlanField $e 'turn'); if ($turn.Count -ne 3) { throw "$who was prepared outside turn-based combat." }; $of = [string]$turn[1]
        if ($who -ceq $of) { if ($who -ceq 'riderMount') { throw 'The mount began a turn of its own.' }; if ($null -ne $open) { throw "$who began a turn inside that of $($open.unit)." }; $open = [pscustomobject]@{ unit = $who; from = [int]$e.n; to = [int]::MaxValue; mounts = 0 }; $all += $open; continue }
        if (($null -eq $open) -or ($open.unit -cne 'rider') -or ($of -cne 'rider') -or ($who -cne 'riderMount')) { throw "$who was prepared outside a turn of his." }; $open.mounts++
    }
    foreach ($one in $all) { if (($one.unit -ceq 'rider') -and ($one.mounts -ne 1)) { throw "A turn of his prepared the mount $($one.mounts) times." } }; return $all
}
# The turn of his in which a step ran, as its number among his turns: open when the step began, and none began or ended inside it.
function Nth([string]$Step) {
    $at = [int](Get-KmcPlanRow $Run $Step).events; $his = @(Open-Turns | Where-Object { $_.unit -ceq 'rider' }); $now = @($his | Where-Object { ($_.from -le $at) -and ($_.to -gt $at) })
    if (($now.Count -ne 1) -or @(Get-KmcPlanEvents $Run $Step 'turn').Count) { throw "$Step did not run inside one open turn of his." }; return @($his | Where-Object { $_.from -le $at }).Count
}
# The charge's whole run under the speed its mount's agent was given, frame by frame. That speed may come in the first frame of the run and go in its last;
# what moves the mount after the charge let it go is not the run, and is small.
function Driven([string]$Step, [double]$Pace) {
    $parts = @((Get-KmcPlanRow $Run $Step).result.drives); $run = @($parts | Where-Object { $_[4] }); $metres = 0.0; $late = 0.0
    for ($i = 0; $i -lt $parts.Count; $i++) {
        # The run's last step may be measured after the charge let the mount go in that very frame.
        if ((-not $parts[$i][4]) -and ($i -gt 0) -and ($i -eq $run.Count) -and ($parts[$i][1] -eq 1) -and ($null -ne $parts[$i][2]) -and ([Math]::Abs([double]$parts[$i][2] - $Pace) -lt 0.02)) { $metres += [double]$parts[$i][0]; continue }
        if (-not $parts[$i][4]) { $late += [double]$parts[$i][0]; continue }; if ($late -gt 0) { throw "The charge of $Step let the mount go on its way." }; $metres += [double]$parts[$i][0]
        $from = ($null -ne $parts[$i][2]) -and ([Math]::Abs([double]$parts[$i][2] - $Pace) -lt 0.02); $to = ($null -ne $parts[$i][3]) -and ([Math]::Abs([double]$parts[$i][3] - $Pace) -lt 0.02); $single = $parts[$i][1] -eq 1
        $came = ($i -eq 0) -and $single -and ($null -eq $parts[$i][2]) -and $to; $went = ($i -eq $run.Count - 1) -and $single -and $from -and ($null -eq $parts[$i][3])
        if (-not (($from -and $to) -or $came -or $went)) { throw "The mount of $Step did not run at $([Math]::Round($Pace, 2)) m a second all the way: $(@($parts | ForEach-Object { @($_ | ForEach-Object { if ($null -eq $_) { 'none' } else { $_ } }) -join '/' }) -join ' ')" }
    }
    if ($metres -lt 5) { throw "The charge of $Step ran $([Math]::Round($metres, 2)) m only." }; if ($late -gt 0.5) { throw "The mount of $Step moved $([Math]::Round($late, 2)) m after its charge." }
}
function Actions([string]$Step, [string]$Unit) { return (@((Get-KmcPlanState $Run $Step $Unit).actions)[0..2] | ForEach-Object { [double]$_ }) -join '/' }
function Reach([double]$Feet) { return $Feet * 0.3048 / 3 * 6 }
# The order refused for the creature on the landing point and for nothing else: whole turn left, target in range, nothing ordered, spent or admitted.
function Blocked([string]$Step, [double]$Feet, [bool]$Burning) {
    $r = (Get-KmcPlanRow $Run $Step).result; Assert-KmcPlanEqual $r.policy 'Another creature blocks the charge landing point.' "$Step reason"; Assert-KmcPlanEqual $r.admissions 0 "$Step admissions"; Assert-KmcPlanEqual $r.acted $false "$Step charge"; if ($null -ne (Get-KmcPlanField $r 'command')) { throw "$Step ordered something." }
    Assert-KmcPlanTrue ([Math]::Abs([double]$r.range - (Reach $Feet)) -lt 0.02 -and [double]$r.distance -lt [double]$r.range) "$Step measured $($r.distance) m of $($r.range) m, not of $Feet feet."
    $a = Get-KmcPlanState $Run $Step 'rider' -Before; $b = Get-KmcPlanState $Run $Step 'rider'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs $a $blaze).Count ([int]$Burning) "$Step Blaze"; for ($i = 0; $i -lt 3; $i++) { Assert-KmcPlanEqual ([double]$a.actions[$i]) 0 "$Step action $i before"; Assert-KmcPlanEqual ([double]$b.actions[$i]) 0 "$Step action $i after" }
    Assert-KmcPlanTrue (@((Get-KmcPlanState $Run $Step 'riderMount' -Before).conditions) -ccontains 'DifficultTerrain') "$Step was not in difficult terrain."
}
Case 'C12 the hire is a Gendarme of the Flame without Tactician' {
    $sheet = $Run.actors.rider.sheet; Assert-KmcPlanEqual (@($sheet.archetypes | ForEach-Object { Get-KmcPlanGuid $_ }) -join ',') '25d03c8015ffc2c5485ec5a7251a176b' 'archetype'; Assert-KmcPlanEqual (@($sheet.orders) -join ',') 'Flame' 'order'
    if (@(@($sheet.features) + @($sheet.abilities) + @($sheet.resources) | Where-Object { [string]$_ -clike 'Cavalier*Tactician*' }).Count) { throw 'He holds a feature of the base path.' }
}
Case 'Q10 a natural 11 gives the mount 10 feet for its first move of his first turn; its second move in that turn has not' {
    $roll = @(Get-KmcPlanEvents $Run 'roll' 'init' @{ by = 'rider' }); Assert-KmcPlanEqual $roll.Count 1 'initiative rolls'; Assert-KmcPlanEqual (Get-KmcPlanDie $roll[0].d20) 11 'the natural die'; $given = @(Given $rush); if ($given.Count -lt 1 -or $given[0].step -cne 'roll' -or $given[0].unit -cne 'rider') { throw 'The roll gave him no Rush.' }
    $base = Speed 'roll' 'riderMount' -Before; Assert-KmcPlanEqual (Speed 'turn-one' 'rider') (Speed 'roll' 'rider' -Before) 'his own speed'; Assert-KmcPlanEqual (Speed 'roll' 'riderMount') ($base + 10) 'the mount''s speed after the roll'; Assert-KmcPlanEqual (Nth 'walk-two') (Nth 'walk-one') 'the turn of the two moves'
    Assert-KmcPlanEqual (Walked 'walk-one' $base) ($base + 10) 'the speed of the first move'; Assert-KmcPlanEqual (Speed 'walk-one' 'riderMount') $base 'the speed after it'; Assert-KmcPlanEqual (Walked 'walk-two') $base 'the speed of the second move'
}
Case 'Q10 the Rush comes once: in the next turn no move has it and no roll gives it again' {
    $base = Speed 'roll' 'riderMount' -Before; Assert-KmcPlanEqual (Nth 'walk-three') ((Nth 'walk-one') + 1) 'the turn of the third move'; Assert-KmcPlanEqual (Nth 'home') (Nth 'walk-three') 'the turn of the fourth move'; foreach ($step in 'walk-three','home') { Assert-KmcPlanEqual (Walked $step) $base "the speed of $step" }
    Assert-KmcPlanEqual @(Given $rush).Count 1 'Rushes in the whole run'; Assert-KmcPlanEqual @($Run.events | Where-Object { $_.k -ceq 'init' -and $_.by -ceq 'rider' }).Count 1 'his initiative rolls in the whole run'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'walk-three' 'rider' -Before) $rush).Count 0 'the Rush in his second turn'
}
Case 'Q10 the pair has one turn a round in the whole fight, his, and the mount none of its own' {
    $all = @(Get-KmcPlanTurns $Run); $his = @($all | Where-Object { $_.unit -ceq 'rider' }); Assert-KmcPlanTrue ($his.Count -ge 5) "He had $($his.Count) turns."; Assert-KmcPlanEqual @(Open-Turns | Where-Object { $_.unit -ceq 'rider' }).Count $his.Count 'his turns with one preparation of the mount each'
    for ($i = 1; $i -lt $his.Count; $i++) { Assert-KmcPlanEqual @($his[$i].turn)[0] (@($his[$i - 1].turn)[0] + 1) "the round of his turn $i" }; foreach ($g in @($all | Group-Object { "$(@($_.turn)[0]) $($_.unit)" })) { if ($g.Count -ne 1) { throw "$($g.Name) began $($g.Count) turns." } }
    $first = Nth 'walk-one'; $at = 'walk-three','blaze','charge-terrain','blaze-again' | ForEach-Object { Nth $_ }; Assert-KmcPlanEqual ($at -join ',') ((1..4 | ForEach-Object { $first + $_ }) -join ',') 'the turns of his orders'; foreach ($pair in @('wall-plain','blaze'), @('wall-blaze','charge-terrain')) { Assert-KmcPlanEqual (Nth $pair[0]) (Nth $pair[1]) "the turn of $($pair[0])" }
}
Case 'Q10 Blaze of Glory takes the standard action and the fight''s one use, and a second use with the action free is refused' {
    Assert-KmcPlanEqual (Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run 'blaze' 'rider' -Before) 'Charisma') 4 'Charisma bonus'; $given = @(Given $blaze); Assert-KmcPlanEqual $given.Count 1 'Blazes in the whole run'; Assert-KmcPlanEqual $given[0].step 'blaze' 'the step of the Blaze'; Assert-KmcPlanGiven $given[0] 24 'Blaze of Glory'
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'blaze').result.action 'Standard' 'action'; Assert-KmcPlanCost $Run 'blaze' 'rider' 0; Assert-KmcPlanEqual (Actions 'blaze' 'rider') '6/0/0' 'his actions after'; Assert-KmcPlanEqual (Actions 'blaze' 'riderMount') '0/0/0' 'the mount''s actions after'; Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run 'blaze' 'rider' -Before) $use) 1 'uses before'
    Assert-KmcPlanEqual ((Speed 'blaze' 'riderMount') - (Speed 'blaze' 'riderMount' -Before)) 10 'the mount''s speed'; Assert-KmcPlanEqual ([double](Get-KmcPlanState $Run 'blaze-again' 'rider' -Before).actions[0]) 0 'the standard action at the second use'; Assert-KmcPlanSpent $Run 'blaze-again' $use
}
Case 'Q10 a creature on the landing point stops the mounted charge with Blaze of Glory and without it, and costs him nothing' { $base = Speed 'roll' 'riderMount' -Before; Blocked 'wall-plain' ($base / 2) $false; Blocked 'wall-blaze' ($base + 10) $true }
Case 'Q10 in the same turn, with the point free, the charge goes through the difficult terrain at the mount''s whole range' {
    $base = Speed 'roll' 'riderMount' -Before; $s = Get-KmcPlanStrike $Run 'charge-terrain'; $r = $s.step.result; Assert-KmcPlanEqual $s.roll.hit $true 'the hit'; Assert-KmcPlanEqual $r.admissions 1 'admissions'; Assert-KmcPlanTrue ([Math]::Abs([double]$r.range - (Reach ($base + 10))) -lt 0.02) "The range was $($r.range) m."
    foreach ($unit in 'rider','riderMount') { $mine = Get-KmcPlanState $Run 'charge-terrain' $unit -Before; if ($unit -ceq 'riderMount') { Assert-KmcPlanTrue (@($mine.conditions) -ccontains 'DifficultTerrain') 'The mount was not in difficult terrain.' } else { Assert-KmcPlanRunning $mine @(Given $blaze)[0] 'Blaze of Glory' } }
    Assert-KmcPlanEqual (Get-KmcPlanField (Get-KmcPlanRow $Run 'charge-terrain').result 'injectedLane') $null 'a hostile moved for the charge'; Assert-KmcPlanEqual (Actions 'charge-terrain' 'rider') '6/3/0' 'his actions after'; Assert-KmcPlanEqual ([double](Get-KmcPlanState $Run 'charge-terrain' 'riderMount').actions[0]) 6 'the mount''s standard action after its attack'
    # Twice the combat speed of all its feet, by its own agent in every frame of the run: the range alone is only what the product says of it.
    Driven 'charge-terrain' (($base + 10) * 0.3048 / 3 * 2)
}
