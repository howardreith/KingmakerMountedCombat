param($Run)
# Check both native navmesh samples against each other and against the actors
# waiting to charge. An occupied landing point is a different control.
function BarrierPoint($Value, [string]$Name) {
    if ($Value -isnot [array] -or $Value.Count -ne 3) { throw "Invalid position of $Name." }
    foreach ($n in $Value) {
        if (!(Test-KmcPlanNumber $n) -or [double]::IsNaN($n) -or [double]::IsInfinity($n)) { throw "Invalid coordinate of $Name." }
    }
}
function Gap($A,$B) { return [Math]::Sqrt([Math]::Pow($A[0]-$B[0],2)+[Math]::Pow($A[2]-$B[2],2)) }
function Check-Line([string]$Step, [bool]$Blocked) {
    $row = Get-KmcPlanRow $Run $Step
    $r = $row.result
    $line = $r.line
    if (!(Test-KmcPlanInteger $line.frame) -or $line.frame -lt $row.f -or $line.frame -gt $row.done.f) { throw "$Step route is from another frame." }
    Assert-KmcPlanEqual $line.freeOfOthers $true "$Step clear of creatures"
    Assert-KmcPlanEqual $r.mounted $true "$Step mounted"
    Assert-KmcPlanEqual $line.walkable $true "$Step walkable ends"
    Assert-KmcPlanEqual $line.landingBlocked $false "$Step free landing"
    Assert-KmcPlanEqual $line.visible $true "$Step visible target"
    Assert-KmcPlanEqual $line.attackable $true "$Step attackable target"
    if ($r.clicked -isnot [bool] -or $null -ne (Get-KmcPlanField $r 'injectedLane')) { throw "$Step needs its own native click at the measured position." }
    foreach ($name in 'from','to','forward','reverse') { BarrierPoint $line.$name "$Step $name" }
    $mount = Get-KmcPlanState $Run $Step 'riderMount' -Before
    $foe = Get-KmcPlanState $Run $Step 't-foe' -Before
    if ((Gap $line.from $mount.at) -gt 0.05 -or (Gap $line.to $foe.at) -gt 0.05) { throw "$Step traced a different line." }
    $length = Gap $line.from $line.to
    if ($length -lt 7.5 -or $length -gt 10.5 -or !(Test-KmcPlanNumber $r.distance) -or
        !([Math]::Abs($length - $r.distance) -le 0.05) -or !(Test-KmcPlanNumber $r.range) -or
        !($r.range -gt $length) -or !([Math]::Abs([double]$mount.speed * 0.3048 * 2 - $r.range) -le 0.02)) {
        throw "$Step is outside the measured lane or native charge range."
    }
    if ($Blocked) {
        $near = Gap $line.from $line.forward
        $far = Gap $line.from $line.reverse
        foreach ($point in $line.forward,$line.reverse) {
            if ([Math]::Abs((Gap $line.from $point) + (Gap $line.to $point) - $length) -gt 0.01) { throw 'Native stop off the charge line.' }
        }
        if ($near -lt 1.49 -or $near -gt $length - 2.99 -or $far -lt $near - 0.06 -or $far -gt $length - 1.49) { throw 'No interior native barrier on both traces.' }
    } elseif ((Gap $line.forward $line.to) -gt 0.01 -or (Gap $line.reverse $line.from) -gt 0.01) { throw 'Control line is obstructed.' }
}
Case 'Q10 a native barrier blocks a mounted charge under Blaze of Glory while the same foe on a clear line is chargeable' {
    $buff = @(Get-KmcPlanEvents $Run 'blaze' 'buff+' @{ unit='rider'; caster='rider' } | Where-Object { $_.buff -clike 'CavalierFlameBlazeBuff:*' })
    Assert-KmcPlanEqual $buff.Count 1 'Blaze activations'
    Assert-KmcPlanGiven $buff[0] 24 'Blaze duration'
    $acts = @(Get-KmcPlanEvents $Run 'blaze' 'command' @{ phase='act'; unit='rider' })
    Assert-KmcPlanEqual $acts.Count 1 'Blaze use'
    Assert-KmcPlanEqual $acts[0].action 'Standard' 'Blaze action'
    Assert-KmcPlanPaid $Run $acts[0] 0 'Blaze'
    foreach ($step in 'blocked','clear') {
        Check-Line $step ($step -ceq 'blocked')
        Assert-KmcPlanRunning (Get-KmcPlanState $Run $step 'rider' -Before) $buff[0] "$step under the same Blaze"
    }
    $blocked = (Get-KmcPlanRow $Run 'blocked').result
    Assert-KmcPlanEqual $blocked.policy 'The charge line to the target is obstructed.' 'refusal for native obstruction'
    Assert-KmcPlanEqual $blocked.acted $false 'refused'
    Assert-KmcPlanEqual $blocked.admissions 0 'refused admissions'
    Assert-KmcPlanEqual $blocked.attacks 0 'refused attacks'
    foreach ($key in 'command','order') { Assert-KmcPlanEqual (Get-KmcPlanField $blocked $key) $null "refused $key" }
    foreach ($unit in 'rider','riderMount') {
        $before = Get-KmcPlanState $Run 'blocked' $unit -Before
        $after = Get-KmcPlanState $Run 'blocked' $unit
        foreach ($i in 0,1,2) {
            Assert-KmcPlanEqual $before.actions[$i] 0 "$unit ready"
            Assert-KmcPlanEqual $after.actions[$i] 0 "$unit unspent"
        }
        Assert-KmcPlanEqual $after.actions[3] $before.actions[3] "$unit reactions"
        if ((Gap $before.at $after.at) -gt 0.05 -or @(Get-KmcPlanEvents $Run 'blocked' 'command' @{ unit=$unit }).Count -or
            @(Get-KmcPlanEvents $Run 'blocked' 'attack' @{ by=$unit }).Count) { throw "$unit acted on the refusal." }
    }
    $clear = (Get-KmcPlanRow $Run 'clear').result
    Assert-KmcPlanEqual $clear.policy 'Mounted Charge is available.' 'clear line allowed'
    Assert-KmcPlanEqual $clear.admissions 1 'clear admissions'
    Assert-KmcPlanEqual $clear.attacks 1 'clear charge attacks'
    Assert-KmcPlanEqual $clear.acted $true 'clear acted'
    $strike = Get-KmcPlanStrike $Run 'clear' -To 't-foe'
    Assert-KmcPlanEqual $strike.roll.hit $true 'matched charge hit'
}
