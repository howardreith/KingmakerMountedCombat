param($Run)
# A fight that a scene ends and starts again (docs/ENCOUNTER-RESTART.md). Both come from the game's own notices, and so does the dead time between
# them: each frame of the plan is one update of the mod. What the rider did comes from the game's own attack rules.
$scene = Get-KmcPlanRow $Run 'scene'; $rows = @($scene.result.rows); $order = @($Run.plan.steps | ForEach-Object { [string]$_.id })
function Get-EventsFrom([string]$Step) { $from = $order.IndexOf($Step); return @($Run.events | Where-Object { $order.IndexOf([string]$_.step) -ge $from }) }
# The rider's own blow at the enemy, neither an attack of opportunity nor a charge; a miss counts. Returns the turn it fell in.
function Get-Blow([string]$Step) {
    $blows = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'attack' -and [string]$_.by -ceq 'rider' })
    if ($blows.Count -ne 1 -or [string]$blows[0].to -cne 't-foe' -or $blows[0].opportunity -or $blows[0].charge) { throw "$Step is not one ordinary attack of the rider against the enemy." }
    $turn = @(Get-KmcPlanField $blows[0] 'turn'); if ($turn.Count -ne 3 -or [string]$turn[1] -cne 'rider') { throw "The blow of $Step fell outside the rider's turn." }
    if ([double](Get-KmcPlanState $Run $Step 'rider' -Before).actions[0] -ne 0) { throw "Before $Step the rider's standard action was already spent." }
    $act = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' -and [string]$_.phase -ceq 'act' -and [int]$_.command -eq [int]$blows[0].order })
    if ($act.Count -ne 1) { throw "$Step holds no single act of its order." }; Assert-KmcPlanPaid $Run $act[0] 0 $Step
    if ([double](Get-KmcPlanState $Run $Step 'rider').actions[0] -lt 5.5) { throw "$Step cost the rider no whole standard action." }
    return $turn -join '/'
}
# One shared allocation: the game prepared both of the pair exactly once in that very turn, after the scene or the blow before and before this blow.
function Assert-Shared([string]$Turn, [string]$After, [string]$Step) {
    $to = [int]@($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'attack' -and [string]$_.by -ceq 'rider' })[0].n
    $from = [int](@($Run.events | Where-Object { [string]$_.step -ceq $After -and [string]$_.k -ceq 'attack' -and [string]$_.by -ceq 'rider' }) + @(@{ n = 0 }))[0].n
    foreach ($unit in 'rider','riderMount') {
        $starts = @($Run.events | Where-Object { [int]$_.n -gt $from -and [int]$_.n -lt $to -and [string]$_.k -ceq 'turn' -and [string]$_.phase -ceq 'start' -and [string]$_.unit -ceq $unit -and (@(Get-KmcPlanField $_ 'turn') -join '/') -ceq $Turn })
        if ($starts.Count -ne 1) { throw "The $unit was prepared $($starts.Count) times for the turn $Turn." }
    }
}
Case 'the game ended one fight and began another without an update of the mod in between' {
    [void](Get-Blow 'hit-first')
    $before = @($rows | Where-Object { $_.at -ceq 'before' }); $inside = @($rows | Where-Object { $_.at -cin 'left','scene' }); $after = @($rows | Where-Object { $_.at -ceq 'after' })
    # The rest of the party may be drawn in; whoever fought must leave and come back.
    $fighters = @($scene.result.fighters | ForEach-Object { [string]$_ })
    if ($before.Count -ne 1 -or -not $before[0].party -or -not $before[0].fight -or [string]$before[0].turn -cne 'rider' -or [int]$before[0].fighting -ne $fighters.Count -or
        @('rider','riderMount','t-foe' | Where-Object { $fighters -cnotcontains $_ }).Count -or @($fighters | Where-Object { $_ -cnotin 'rider','riderMount','t-foe','owner','ownerMount','main' }).Count -or
        @($fighters | Select-Object -Unique).Count -ne $fighters.Count) { throw 'The scene did not begin in the pair''s own turn of a whole fight.' }
    if (@($inside | Where-Object { $_.at -ceq 'left' }).Count -ne 1 -or $inside.Count -lt 5 -or @($inside | Where-Object { $_.mode -cne 'Cutscene' -or [int]$_.fighting -ne 0 }).Count) { throw 'The scene did not take everybody out of the fight.' }
    # The game's own mark stays on in a scene: the state that kept the pair from being registered.
    if (@($inside | Where-Object { -not $_.party }).Count) { throw 'The party was out of combat during the scene, so this is not the reported case.' }
    # Every update of the mod left its row.
    $seen = @($rows | Where-Object { $_.at -cin 'scene','after' }); for ($i = 1; $i -lt $seen.Count; $i++) { if ([int]$seen[$i].u -ne [int]$seen[$i - 1].u + 1) { throw 'An update of the mod left no row.' } }
    $notices = @($scene.result.notices)
    if ($after.Count -eq 0 -or $scene.result.another -ne $true -or $notices.Count -ne 2 -or $notices[0].party -ne $false -or $notices[1].party -ne $true) { throw 'The game did not announce the end of one fight and the start of another.' }
    if (@($after | Where-Object { -not $_.party }).Count -or [int]$notices[0].f -ne [int]$notices[1].f -or [int]$notices[0].u -ne [int]$notices[1].u) { throw 'The mod had an update between the two fights: only the spaced case was shown.' }
    # Both came between the last update inside the scene and the first one after it, not at some other moment.
    $in = @($rows | Where-Object { $_.at -ceq 'scene' })[-1]; $out = $after[0]
    if ([int]$notices[0].u -ne [int]$in.u -or [int]$out.u -ne [int]$in.u + 1 -or [int]$notices[0].f -lt [int]$in.f -or [int]$notices[0].f -gt [int]$out.f) { throw 'The fights did not change as the scene ended.' }
    if (-not $after[-1].fight -or $after[-1].oldTurn -or [int]$after[-1].fighting -ne $fighters.Count) { throw 'The first fight''s turn still stood in the second, or somebody did not come back.' }
}
$turns = @{}
Case 'the rider strikes from the saddle in the first shared turn of the new fight' {
    if ((Get-KmcPlanState $Run 'hit-next' 'rider' -Before).combat -ne $true -or (Get-KmcPlanState $Run 'hit-next' 'riderMount' -Before).combat -ne $true) { throw 'The pair was not in the new fight.' }
    if ([double](Get-KmcPlanState $Run 'hit-next' 'riderMount' -Before).actions[0] -ne 0) { throw 'The animal could not act beside its rider.' }
    $turns.next = Get-Blow 'hit-next'; Assert-Shared $turns.next 'hit-first' 'hit-next'
    # Between the end of the first fight and the order in the new one nobody of the pair strikes.
    if (@($Run.events | Where-Object { [string]$_.step -cin 'scene','turn-next' -and [string]$_.k -ceq 'attack' -and [string]$_.by -cin 'rider','riderMount' -and -not $_.opportunity }).Count) { throw 'An attack of the first fight went on.' }
}
Case 'the animal has no turn of its own and the next turn brings one new allocation' {
    $later = Get-EventsFrom 'turn-next'
    if (@($later | Where-Object { $t = @(Get-KmcPlanField $_ 'turn'); $t.Count -eq 3 -and [string]$t[1] -ceq 'riderMount' }).Count) { throw 'The animal had a turn of its own.' }
    if (@($Run.steps | Where-Object { [string]$_.id -clike 'turn-*' } | ForEach-Object { @($_.result.ended) } | Where-Object { $_ -and [string]@($_)[1] -ceq 'riderMount' }).Count) { throw 'A turn of the animal had to be passed.' }
    $third = Get-Blow 'hit-third'; Assert-Shared $third 'hit-next' 'hit-third'
    if ([int]($third -split '/')[0] -ne [int]($turns.next -split '/')[0] + 1) { throw 'The two blows did not fall in consecutive rounds.' }
    # Nor is anybody of the pair prepared outside these two turns.
    if (@((Get-EventsFrom 'scene') | Where-Object { [string]$_.step -cin 'scene','turn-next','hit-next','end-next','turn-third','away','hit-third' -and [string]$_.k -ceq 'turn' -and [string]$_.phase -ceq 'start' -and [string]$_.unit -cin 'rider','riderMount' }).Count -ne 4) { throw 'The pair was prepared outside its two turns.' }
}
Case 'the rider rides up and strikes in the next turn' {
    $turns.third = Get-Blow 'hit-third'; if ($turns.third -ceq $turns.next) { throw 'Both blows fell in one turn.' }
    $from = (Get-KmcPlanState $Run 'hit-third' 'riderMount' -Before).at; $to = (Get-KmcPlanState $Run 'hit-third' 'riderMount').at
    if ([Math]::Sqrt([Math]::Pow([double]$to[0] - [double]$from[0], 2) + [Math]::Pow([double]$to[2] - [double]$from[2], 2)) -lt 1.5) { throw 'The pair did not ride up.' }
}
if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0) { throw 'The pair did not dismount at the end.' }
