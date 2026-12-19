param($Run)
# Sprint 07B at level 15 in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md): Foolhardy Rush by the natural die, and Daunting Success.
$rush = 'CavalierFlameRushBuff'; $offer = 'CavalierFlameOfferBuff'; $use = 'CavalierFlameDauntingUse'; $first = 'CavalierFlameRushUse'
function Given([string]$Step, [string]$Buff) { return @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${Buff}:*" }) }
function Uses([string]$Step, [string]$Pool, [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step 'rider' -Before:$Before) $Pool }
function Swift([string]$Step, [switch]$Before) { return [double](Get-KmcPlanState $Run $Step 'rider' -Before:$Before).actions[2] }
# The one initiative roll of the rider in a fight's first step, and the Rush it gave or did not give.
function Rolled([string]$Step, [int]$Die, [bool]$Rushed) {
    $all = @(Get-KmcPlanEvents $Run $Step 'init' @{ by = 'rider' }); Assert-KmcPlanEqual $all.Count 1 "$Step rolls"; Assert-KmcPlanEqual (Get-KmcPlanDie $all[0].d20) $Die "$Step natural die"; $given = @(Given $Step $rush); Assert-KmcPlanEqual $given.Count ([int]$Rushed) "$Step Rush"
    if ($Rushed) { if ($given[0].unit -cne 'rider') { throw "$Step gave the Rush to $($given[0].unit)." }; Assert-KmcPlanGiven $given[0] 6 "The Rush of $Step" }; return $all[0]
}
# The one order that walked a step's whole way: metres, seconds, speed. A walk is cut into parts where the mover's speed changes. The product may end the
# Rush before the frame in which the path is over is measured, so of a first move (Settled, the speed after it) the one last step may be a second part,
# at that speed and with the path over. No other walk has a second part, and none a third. (-or and -and bind alike in PowerShell: one test each.)
function Walk([string]$Step, [int]$Settled = 0) {
    $row = Get-KmcPlanRow $Run $Step; $walks = @($row.result.walks); if ($row.result.orders -ne 1 -or $walks.Count -ne 1) { throw "$Step took $($row.result.orders) orders: no single move." }; $parts = @($walks[0]); $all = 0.0; foreach ($part in $parts) { $all += [double]$part[0] }
    if ($all -lt 5) { throw "$Step walked $([Math]::Round($all, 2)) m only." }
    $whole = $parts.Count -eq 1; if ($parts.Count -eq 2) { $last = $parts[1]; $whole = ($Settled -ne 0) -and ([int]$last[2] -eq $Settled) -and ($last[3] -eq 1) -and ($last[4] -eq 0) }
    if (-not $whole) { throw "The speed changed on the way in ${Step}: $(@($parts | ForEach-Object { @($_) -join '/' }) -join ' ')" }
    return [pscustomobject]@{ rate = [double]$parts[0][0] / [double]$parts[0][1]; speed = [int]$parts[0][2] }
}
function FirstMove([string]$Roll, [string]$Out, [string]$Back, [string]$Mover) {
    $given = @(Given $Roll $rush)[0]; [void](Rolled $Roll 11 $true); $base = [int](Get-KmcPlanState $Run $Roll $Mover -Before).speed; $with = [int](Get-KmcPlanState $Run $Roll $Mover).speed; Assert-KmcPlanEqual ($with - $base) 10 "the speed of $Mover after the roll"
    $one = Walk $Out $base; $two = Walk $Back; Assert-KmcPlanEqual $one.speed $with 'the speed of the first move'; Assert-KmcPlanEqual $two.speed $base 'the speed of the second move'; Assert-KmcPlanEqual ([int](Get-KmcPlanState $Run $Out $Mover).speed) $base 'the speed after the first move'
    # What the two moves really covered a second, against their speeds: starting and stopping cost the faster one more.
    $ratio = $one.rate / $two.rate; $wanted = $with / $base; if ($ratio -lt 1 + 0.5 * ($wanted - 1) -or $ratio -gt 1.1 * $wanted) { throw "The first move was $([Math]::Round($ratio, 3)) times as fast as the second, not $([Math]::Round($wanted, 3))." }
    Assert-KmcPlanTrue ([double](Get-KmcPlanRow $Run $Out).done.t -lt [double]$given.end) 'The first move ended after the Rush''s six seconds.'
}
function Toggled($Strike) { return @($Strike.attack.toggles | Where-Object { [string]$_[0] -clike 'CavalierFlameDauntingToggle:*' }).Count }
function Fit([string]$Step, $Strike, [string]$Foe) { $own = @(Get-KmcPlanFoes $Run $Strike 'rider' 15 | Where-Object { $_.name -ceq $Foe }); Assert-KmcPlanTrue ($own.Count -eq 1 -and $own[0].fit -and $own[0].near) "$Foe could not have been demoralized at $Step." }
function Critical([string]$Step) { $s = Get-KmcPlanStrike $Run $Step -Charge $false; Assert-KmcPlanEqual $s.roll.confirmed $true "$Step critical"; Assert-KmcPlanFactor $s ([int]$s.roll.multiplier) $Step; return $s }
function Quiet([string]$Step) { Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run $Step 'skill' @{ stat = 'CheckIntimidate' }).Count 0 "$Step checks"; Assert-KmcPlanEqual @(Given $Step 'Shaken').Count 0 "$Step demoralizations"; Assert-KmcPlanEqual (Uses $Step $use) (Uses $Step $use -Before) "$Step uses"; Assert-KmcPlanEqual (Swift $Step) 0 "$Step swift action" }
function Daunted([string]$Step, [string[]]$Foes) {
    $s = Critical $Step; $checks = @(Get-KmcPlanEvents $Run $Step 'skill' @{ by = 'rider'; stat = 'CheckIntimidate' }); if ($checks.Count -ne $Foes.Count -or @($checks | Where-Object { $_.passed -ne $true -or $_.n -lt $s.roll.n }).Count) { throw "$Step made $($checks.Count) demoralize checks, not $($Foes.Count) that succeeded." }
    if ((@(Given $Step 'Shaken' | Where-Object { $_.caster -ceq 'rider' } | ForEach-Object { [string]$_.unit } | Sort-Object) -join ',') -cne (@($Foes | Sort-Object) -join ',')) { throw "$Step did not demoralize $($Foes -join ',')." }
    Assert-KmcPlanEqual (Uses $Step $use -Before) 1 "$Step uses before"; Assert-KmcPlanEqual (Uses $Step $use) 0 "$Step uses after"; Assert-KmcPlanTrue ((Swift $Step) -gt 4 -and (Swift $Step) -le 6) "$Step left a swift action of $(Swift $Step) s."; return $s
}
Case 'C07B-1 a natural 11 gives the Rush and a natural 10 with a higher total does not' {
    $eleven = Rolled 'roll-mounted' 11 $true; $ten = Rolled 'roll-ten' 10 $false; Assert-KmcPlanTrue ([int]$ten.result -gt [int]$eleven.result) "The natural 10 did not total more: $($ten.result) and $($eleven.result)."
    Assert-KmcPlanEqual (Uses 'roll-mounted' $first) 0 'the first roll''s use'; Assert-KmcPlanEqual (Uses 'roll-ten' $first) 0 'the first roll''s use'; $mount = [int](Get-KmcPlanState $Run 'roll-ten' 'riderMount').speed; Assert-KmcPlanEqual $mount ([int](Get-KmcPlanState $Run 'roll-ten' 'riderMount' -Before).speed) 'the speed after a natural 10'; Assert-KmcPlanEqual (Walk 'walk-ten').speed $mount 'the speed of that first move'
}
Case 'C07B-1 mounted, the mount has 10 feet more speed for all of its first move and not for the next one' { FirstMove 'roll-mounted' 'walk-mounted' 'back-mounted' 'riderMount'; Assert-KmcPlanEqual ([int](Get-KmcPlanState $Run 'roll-mounted' 'rider').speed) ([int](Get-KmcPlanState $Run 'roll-mounted' 'rider' -Before).speed) 'the rider''s own speed' }
Case 'C07B-1 on foot, he has 10 feet more speed for all of his first move and not for the next one' { Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'down-one').result.dismounted $true 'dismounted'; FirstMove 'roll-foot' 'walk-foot' 'back-foot' 'rider' }
Case 'C07B-1 struck while he waits to act he is not flat-footed with the Rush, and he is without it' {
    foreach ($row in @('roll-flat','strike-flat','t-flat',11,$false), @('roll-caught','strike-caught','t-caught',10,$true)) {
        [void](Rolled $row[0] $row[3] (-not $row[4])); $s = Get-KmcPlanStrike $Run $row[1] -By $row[2] -To 'rider' -Charge $false; $roll = @(Get-KmcPlanEvents $Run $row[0] 'init' @{ by = 'rider' })[0]; Assert-KmcPlanEqual (@($s.attack.waiting) -ccontains 'rider') $true "$($row[1]): he still waited at the blow"; Assert-KmcPlanTrue ([double]$s.attack.t - [double]$roll.t -lt 5) "$($row[1]) fell when his turn to act was near."; Assert-KmcPlanEqual $s.roll.flatFooted $row[4] "$($row[1]) flat-footed"
    }
}
Case 'C07B-2 with the preference off a critical demoralizes nobody and costs nothing' { $s = Critical 'crit-off'; Fit 'crit-off' $s 't-two'; Assert-KmcPlanSeen $s 't-two' 'crit-off'; Assert-KmcPlanEqual (Swift 'crit-off' -Before) 0 'the swift action before'; Quiet 'crit-off'; Assert-KmcPlanEqual (Uses 'crit-off' $use) 1 'uses left'; Assert-KmcPlanEqual (Toggled $s) 0 'the preference' }
Case 'C07B-2 with it on a critical demoralizes both foes once for one swift action and the fight''s one use' { [void](Daunted 'crit-on' @('t-one','t-two')) }
Case 'C07B-2 a second critical in the fight does nothing although his swift action is free, the preference on and both foes there' { $s = Critical 'crit-again'; Fit 'crit-again' $s 't-two'; Assert-KmcPlanSeen $s 't-two' 'crit-again'; Assert-KmcPlanEqual (Toggled $s) 1 'the preference'; Assert-KmcPlanEqual (Swift 'crit-again' -Before) 0 'the swift action before'; Quiet 'crit-again'; Assert-KmcPlanEqual (Uses 'crit-again' $use) 0 'uses left' }
Case 'C07B-2 in the next fight the use is back, and a critical that fells his mark demoralizes the other foe and leaves the offer, whose six seconds the spent swift action covers' {
    $s = Daunted 'crit-mark' @('t-side'); Assert-KmcPlanTrue ([int]$s.deal.hp -le 0) 'The mark stood.'; $given = @(Given 'crit-mark' $offer); Assert-KmcPlanEqual $given.Count 1 'offers'; Assert-KmcPlanEnded $Run $given[0] 6 'The offer'
    $state = Get-KmcPlanState $Run 'seen-offer' 'rider'; Assert-KmcPlanRunning $state $given[0] 'The offer'; $left = @(Get-KmcPlanBuffs $state $offer)[0]; Assert-KmcPlanTrue ([double]$state.actions[2] -ge [double]$left.seconds - 0.05) "His swift action is free $($state.actions[2]) s later, before the offer ends in $($left.seconds) s."
}
