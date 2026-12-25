param($Run)
# Alpha.2, A1 and A2 (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The clock of a charge runs from its order, or from the end of the pause it was ordered in,
# to the first frame in which the one who carries it (the rider on foot, the mount) has moved, in the game's own time: the PC's ran up to half a second
# ahead of it. A foe who sees the party begins the fight before the order
# starts; native then holds everyone, on foot too, for a second and more by the rank of the initiative. So the rider is always first here and the horse last.
function Get-Begin([string]$Step) {
    $row = (Get-KmcPlanRow $Run $Step).result; $s = Get-KmcPlanField $row 'start'; $from = if ($Step -clike '*paused') { $s.resume } else { $s.click }
    if (@($from).Count -ne 3 -or @($s.move).Count -ne 3 -or $s.move[0] -lt $from[0] -or $s.move[2] -lt $from[2]) { throw "$Step does not time its start." }
    return [pscustomobject]@{ frames = [int]$s.move[0] - [int]$from[0]; seconds = [double]$s.move[2] - [double]$from[2]; row = $row }
}
Case 'A1 on foot and mounted the charge starts at once: outside combat, outside combat from a pause, and in combat with the actions free' {
    foreach ($kind in 'running','paused','combat') {
        $foot = Get-Begin "charge-foot-$kind"; $ride = Get-Begin "charge-$kind"
        foreach ($s in $foot, $ride) {
            if ($kind -ceq 'combat') { if ($null -ne (Get-KmcPlanField $s.row 'opening')) { throw 'A fight that had begun was opened again.' } }
            else { Assert-KmcPlanEqual $s.row.opening $true "$kind outside combat"; Assert-KmcPlanEqual $s.row.pausedInput ($kind -ceq 'paused') "$kind pause at the order" }
        }
        # The horse carries the charge although its own initiative has not come up.
        if ($kind -cne 'combat') { Assert-KmcPlanEqual (Get-KmcPlanField $ride.row.start 'initiative') $false "$kind the mount's initiative when it moved" }
        # A few frames. How long a frame lasts differs from PC to PC, so more than a few must also be a noticeable time.
        if ($ride.seconds -gt $foot.seconds + 0.25 -or ($ride.frames -gt $foot.frames + 5 -and $ride.seconds -gt $foot.seconds + 0.1)) { throw "The mounted charge ($kind) moved after $($ride.frames) frames and $($ride.seconds) s, on foot after $($foot.frames) and $($foot.seconds) s." }
    }
}
Case 'A2 the mount strikes beside the rider, once, and each pays its own action' {
    foreach ($step in 'charge-running','charge-paused','charge-combat','charge-rush','charge-turn') {
        $strike = Get-KmcPlanStrike $Run $step; $row = $strike.step.result
        # The generic reader has already held the mount's one attack to its own command, its cost and its place beside the rider's strike.
        Assert-KmcPlanEqual (Get-KmcPlanField $row.follow 'together') $true "$step struck together"
        $acts = @{}; foreach ($order in $row.order, $row.alsoOrder) { $acts[[string]$order] = @(Get-KmcPlanEvents $Run $step 'command' @{ command = $order; phase = 'act' }) }
        foreach ($order in $row.order, $row.alsoOrder) { if ($acts[[string]$order].Count -ne 1) { throw "$step holds not one act of each strike." } }
        $apart = [Math]::Abs([double]$acts[[string]$row.order][0].t - [double]$acts[[string]$row.alsoOrder][0].t)
        if ($apart -gt 1.5) { throw "The two blows of $step landed $apart s apart." }
        $shell = @(Get-KmcPlanEvents $Run $step 'command' @{ command = $row.command; phase = 'act' })
        if ($shell.Count -ne 1) { throw "$step holds not one act of the charge's own ability." }
        # In a fight he pays the whole action once, with the charge's ability, and the mount its own once, with its blow. Outside one native charges nothing yet.
        if ($step -cin 'charge-running','charge-paused') { continue }
        $paid = @($shell[0].paid); $own = $acts[[string]$row.alsoOrder][0]; $began = @(Get-KmcPlanEvents $Run $step 'command' @{ command = $row.alsoOrder; phase = 'start' })
        if ($paid.Count -ne 3 -or [Math]::Abs([double]$paid[0] - 6) -gt 0.15) { throw "The rider paid $($paid -join '/') for $step." }
        if ($began.Count -ne 1 -or -not (Test-KmcPlanFirstSwing $began[0] $own @($own.paid)[0]) -or [double]@($own.paid)[0] -gt 6.01) { throw "The mount paid $(@($own.paid) -join '/') for $step." }
    }
}
Case 'A2 a bull rush comes after the mount''s blow and takes nothing from it' {
    $s = Get-KmcPlanStrike $Run 'charge-rush'; $mount = @(Get-KmcPlanEvents $Run 'charge-rush' 'attack' @{ by = 'riderMount' })
    if ($s.maneuvers.Count -ne 1 -or $mount.Count -ne 1) { throw 'Not one bull rush and one attack of the mount.' }
    $m = $s.maneuvers[0]; Assert-KmcPlanEqual $m.type 'BullRush' 'maneuver'; Assert-KmcPlanEqual $m.to 't-rush' 'maneuver target'; Assert-KmcPlanEqual $m.success $true 'maneuver outcome'
    if ($m.n -le $s.attack.n -or $m.n -le $mount[0].n) { throw 'The bull rush came before one of the two blows.' }
    $at = @((Get-KmcPlanState $Run 'seen-rush' 't-rush').at); $pushed = [Math]::Sqrt([Math]::Pow([double]$at[0] - $m.before.'t-rush'[0], 2) + [Math]::Pow([double]$at[2] - $m.before.'t-rush'[1], 2))
    Assert-KmcPlanTrue ($pushed -gt 1.2) "The target moved $pushed m."
    foreach ($step in 'charge-running','charge-paused','charge-combat','charge-turn') { if (@(Get-KmcPlanEvents $Run $step 'maneuver').Count) { throw "A maneuver was rolled in $step." } }
}
