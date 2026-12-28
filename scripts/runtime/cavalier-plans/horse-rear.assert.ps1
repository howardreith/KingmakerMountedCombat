param($Run)
# The rider's attack at an enemy straight behind a Huge Horse. An order is taken up to 0.05 m beyond the reach, measured from the Horse; the rider's own distance may be
# 0.75 m greater than that reach, 0.001 m of it for rounding (MountedCombatSpatialPolicy). At the very edge the rider's point may therefore lie at most 0.699 m ahead of the Horse's.
function Get-RearNumber($Of, [string]$Name, [string]$Step) {
    $value = Get-KmcPlanField $Of $Name
    if ($null -eq $value -or $value -is [bool] -or $value -is [string] -or [double]::IsNaN([double]$value) -or [double]::IsInfinity([double]$value)) { throw "$Step does not say $Name." }
    return [double]$value
}
function Assert-Rear([string]$Step, [double]$Least, [double]$Most) {
    $row = (Get-KmcPlanRow $Run $Step).result; $edge = Get-KmcPlanField $row 'edge'
    if ($null -eq $edge -or $null -eq $edge.before -or $null -eq $edge.after) { throw "$Step was not measured." }
    $before = $edge.before; $after = $edge.after; $reach = Get-RearNumber $before 'reach' $Step; $pair = Get-RearNumber $before 'pair' $Step
    if (-not ((Get-RearNumber $before 'scale' $Step) -ge 1.5)) { throw "Not exercised: in $Step the Horse is drawn $($before.scale) times." }
    if (-not ($pair - $reach -ge $Least -and $pair - $reach -le $Most)) { throw "Not exercised: in $Step the enemy stands $([Math]::Round($pair - $reach, 4)) m beyond the reach." }
    $x = [double]$before.target[0] - [double]$before.mount[0]; $z = [double]$before.target[2] - [double]$before.mount[2]
    $off = [Math]::Abs([Math]::IEEERemainder([Math]::Atan2($x, $z) * 180 / [Math]::PI - [double]$before.heading - 180, 360))
    if (-not ($off -le 3)) { throw "Not exercised: in $Step the enemy stands $([Math]::Round($off, 1)) degrees off the line behind the Horse." }
    if (@($edge.gates | Where-Object { [string]$_.gate -ceq 'UnsupportedExecutorOffset' }).Count) { throw "$Step was refused: the rider's point is $([Math]::Round((Get-RearNumber $before 'rider' $Step) - $reach, 4)) m beyond the reach." }
    if ($row.attacks -lt 1) { throw "$Step made no attack." }
    # At this very attack: the enemy stands straight behind, so the rider is as much farther from it as their point lies ahead.
    $ahead = (Get-RearNumber $before 'rider' $Step) - $pair; if (-not ($ahead -le 0.699)) { throw "The rider's point lies $([Math]::Round($ahead, 4)) m ahead in $Step." }
    # The Horse stands where it stood whenever the verdict on the order changed, when it was taken, and after the strike. In the rider's turn its metres are counted too.
    if (@($edge.gates).Count -eq 0 -or [string]@($edge.gates)[-1].gate -cne 'Admitted') { throw "$Step does not say that its order was taken." }
    foreach ($gate in $edge.gates) { if (-not ((Get-RearNumber $gate 'moved' $Step) -le 0.002)) { throw "The Horse went $([Math]::Round([double]$gate.moved, 3)) m before the order of $Step was taken." } }
    $moved = [Math]::Sqrt([Math]::Pow([double]$after.mount[0] - [double]$before.mount[0], 2) + [Math]::Pow([double]$after.mount[2] - [double]$before.mount[2], 2))
    if (-not ($moved -le 0.002)) { throw "The Horse went $([Math]::Round($moved, 3)) m before $Step." }
    return $row
}
Case 'the Horse is Huge and the enemy stands at the edge of reach behind it' {
    $look = (Get-KmcPlanRow $Run 'look').result.rules
    if (-not ([double]$look.scale -ge 1.5 -and [double]$look.ahead -le 0.699)) { throw "The rider's point lies $($look.ahead) m ahead on a Horse drawn $($look.scale) times." }
}
Case 'in real time the ordered attack is made from where the pair stands' { [void](Assert-Rear 'hit-rt' 0.041 0.049) }
Case 'in a turn the ordered attack is made without spending movement' {
    $row = Assert-Rear 'hit-tb' 0.041 0.049; $a = $row.edge.before; $b = $row.edge.after
    if ($null -eq $a.turnOf -or [string]$a.turnOf -cne [string]$b.turnOf) { throw 'Not exercised: it was nobody''s turn.' }
    # Rider and Horse: the cooldown of each, then the metres each has stepped.
    foreach ($edge in $a, $b) { if (@($edge.movement).Count -ne 4 -or @($edge.movement | Where-Object { $null -eq $_ -or $_ -is [string] }).Count) { throw 'The movement of rider and Horse was not measured.' } }
    foreach ($what in 0..3) { if ([double]$a.movement[$what] -ne [double]$b.movement[$what]) { throw "The attack at the edge of reach cost movement: $($a.movement -join ', ') became $($b.movement -join ', ')." } }
}
Case 'a step nearer the same order is taken as well' {
    [void](Assert-Rear 'hit-in' -0.12 -0.08)
    if ($Run.finish.mounted -ne 0) { throw 'The plan did not end on foot.' }
}
