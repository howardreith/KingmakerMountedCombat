param($Run)
# A fight that a scene ends and starts again (docs/ENCOUNTER-RESTART.md). The dead time between the fights is read from the frames of the plan, each
# of which is one update of the mod; what the rider did, from the game's own attack rules.
$scene = Get-KmcPlanRow $Run 'scene'; $rows = @($scene.result.rows); $order = @($Run.plan.steps | ForEach-Object { [string]$_.id })
function Get-EventsFrom([string]$Step) { $from = $order.IndexOf($Step); return @($Run.events | Where-Object { $order.IndexOf([string]$_.step) -ge $from }) }
# The rider's own blow at the enemy, neither an attack of opportunity nor a charge; a miss counts. Returns the turn it fell in.
function Get-Blow([string]$Step) {
    $blows = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'attack' -and [string]$_.by -ceq 'rider' })
    if ($blows.Count -ne 1 -or [string]$blows[0].to -cne 't-foe' -or $blows[0].opportunity -or $blows[0].charge) { throw "$Step is not one ordinary attack of the rider against the enemy." }
    $turn = @(Get-KmcPlanField $blows[0] 'turn'); if ($turn.Count -ne 3 -or [string]$turn[1] -cne 'rider') { throw "The blow of $Step fell outside the rider's turn." }
    if ([double](Get-KmcPlanState $Run $Step 'rider' -Before).actions[0] -ne 0) { throw "Before $Step the rider's standard action was already spent." }
    if ([double](Get-KmcPlanState $Run $Step 'rider').actions[0] -le 0) { throw "$Step cost the rider no standard action." }
    return $turn -join '/'
}
Case 'the game ended one fight and began another without an update of the mod in between' {
    [void](Get-Blow 'hit-first')
    $before = @($rows | Where-Object { $_.at -ceq 'before' }); $inside = @($rows | Where-Object { $_.at -cin 'left','scene' }); $after = @($rows | Where-Object { $_.at -ceq 'after' })
    if ($before.Count -ne 1 -or -not $before[0].party -or -not $before[0].fight -or [string]$before[0].turn -cne 'rider' -or (@($scene.result.fighters | Sort-Object) -join ',') -cne 'rider,riderMount,t-foe') { throw 'The scene did not begin in the pair''s own turn of a whole fight.' }
    if ($inside.Count -ne 2 -or @($inside | Where-Object { $_.mode -cne 'Cutscene' -or [int]$_.fighting -ne 0 }).Count) { throw 'The scene did not take everybody out of the fight.' }
    # The game's own mark stays on in a scene: the state that kept the pair from being registered.
    if (-not $inside[1].party) { throw 'The party was out of combat during the scene, so this is not the reported case.' }
    if ($after.Count -eq 0 -or $scene.result.another -ne $true) { throw 'No other fight began after the scene.' }
    if (@($after | Where-Object { -not $_.party }).Count) { throw 'The mod had an update between the two fights: only the spaced case was shown.' }
    if (-not $after[-1].fight -or $after[-1].oldTurn) { throw 'The turn of the first fight still stood in the second.' }
}
$turns = @{}
Case 'the rider strikes from the saddle in the first shared turn of the new fight' {
    if ((Get-KmcPlanState $Run 'hit-next' 'rider' -Before).combat -ne $true -or (Get-KmcPlanState $Run 'hit-next' 'riderMount' -Before).combat -ne $true) { throw 'The pair was not in the new fight.' }
    if ([double](Get-KmcPlanState $Run 'hit-next' 'riderMount' -Before).actions[0] -ne 0) { throw 'The animal could not act beside its rider.' }
    $turns.next = Get-Blow 'hit-next'
    # Between the end of the first fight and the order in the new one nobody of the pair strikes.
    if (@($Run.events | Where-Object { [string]$_.step -cin 'scene','turn-next' -and [string]$_.k -ceq 'attack' -and [string]$_.by -cin 'rider','riderMount' -and -not $_.opportunity }).Count) { throw 'An attack of the first fight went on.' }
}
Case 'the animal has no turn of its own and the next turn brings one new allocation' {
    $later = Get-EventsFrom 'turn-next'
    if (@($later | Where-Object { $t = @(Get-KmcPlanField $_ 'turn'); $t.Count -eq 3 -and [string]$t[1] -ceq 'riderMount' }).Count) { throw 'The animal had a turn of its own.' }
    if (@($Run.steps | Where-Object { [string]$_.id -clike 'turn-*' } | ForEach-Object { @($_.result.ended) } | Where-Object { $_ -and [string]@($_)[1] -ceq 'riderMount' }).Count) { throw 'A turn of the animal had to be passed.' }
    foreach ($unit in 'rider','riderMount') {
        $starts = @($Run.events | Where-Object { [string]$_.step -cin 'end-next','turn-third' -and [string]$_.k -ceq 'turn' -and [string]$_.phase -ceq 'start' -and [string]$_.unit -ceq $unit })
        if ($starts.Count -ne 1) { throw "The $unit was prepared $($starts.Count) times for the next turn." }
    }
}
Case 'the rider rides up and strikes in the next turn' {
    $turns.third = Get-Blow 'hit-third'; if ($turns.third -ceq $turns.next) { throw 'Both blows fell in one turn.' }
    $from = (Get-KmcPlanState $Run 'hit-third' 'riderMount' -Before).at; $to = (Get-KmcPlanState $Run 'hit-third' 'riderMount').at
    if ([Math]::Sqrt([Math]::Pow([double]$to[0] - [double]$from[0], 2) + [Math]::Pow([double]$to[2] - [double]$from[2], 2)) -lt 1.5) { throw 'The pair did not ride up.' }
}
if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0) { throw 'The pair did not dismount at the end.' }
