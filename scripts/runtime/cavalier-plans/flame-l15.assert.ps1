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
# One ground order's walk: metres, seconds, the mover's speed at its first step.
function Walk([string]$Step, [int]$At = 0) { $walks = @((Get-KmcPlanRow $Run $Step).result.walks); if ($walks.Count -le $At -or [double]$walks[$At][0] -lt 4 -or [double]$walks[$At][1] -le 0) { throw "$Step holds no walk $At of 4 m or more." }; return [pscustomobject]@{ rate = [double]$walks[$At][0] / [double]$walks[$At][1]; speed = [int]$walks[$At][2]; seconds = [double]$walks[$At][1] } }
function FirstMove([string]$Roll, [string]$Out, [string]$Back, [string]$Mover) {
    $given = (Rolled $Roll 11 $true); $base = [int](Get-KmcPlanState $Run $Roll $Mover -Before).speed; $with = [int](Get-KmcPlanState $Run $Roll $Mover).speed; Assert-KmcPlanEqual ($with - $base) 10 "the speed of $Mover after the roll"
    $one = Walk $Out; $two = Walk $Back; Assert-KmcPlanEqual $one.speed $with 'the speed of the first move'; Assert-KmcPlanEqual $two.speed $base 'the speed of the second move'; Assert-KmcPlanEqual ([int](Get-KmcPlanState $Run $Out $Mover).speed) $base 'the speed after the first move'
    # The walks' own rates. Starting and stopping cost the faster walk more: at least two fifths of the gain has to be there, and not much over all of it.
    $ratio = $one.rate / $two.rate; $wanted = $with / $base; if ($ratio -lt 1 + 0.4 * ($wanted - 1) -or $ratio -gt 1.15 * $wanted) { throw "The first move was $([Math]::Round($ratio, 3)) times as fast as the second, not $([Math]::Round($wanted, 3))." }
    Assert-KmcPlanTrue ([double](Get-KmcPlanRow $Run $Out).done.t - [double]$given.t -lt 6) 'The first move ended after the Rush''s six seconds.'
}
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
Case 'C07B-1 mounted, the mount''s first move has 10 feet more speed and the next one has not' { FirstMove 'roll-mounted' 'walk-mounted' 'back-mounted' 'riderMount'; Assert-KmcPlanEqual ([int](Get-KmcPlanState $Run 'roll-mounted' 'rider').speed) ([int](Get-KmcPlanState $Run 'roll-mounted' 'rider' -Before).speed) 'the rider''s own speed' }
Case 'C07B-1 on foot, his own first move has 10 feet more speed and the next one has not' { Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'down-one').result.dismounted $true 'dismounted'; FirstMove 'roll-foot' 'walk-foot' 'back-foot' 'rider' }
Case 'C07B-1 struck while he waits to act he is not flat-footed with the Rush, and he is without it' {
    foreach ($row in @('roll-flat','strike-flat','t-flat',11,$false), @('roll-caught','strike-caught','t-caught',10,$true)) {
        [void](Rolled $row[0] $row[3] (-not $row[4])); $s = Get-KmcPlanStrike $Run $row[1] -By $row[2] -To 'rider' -Charge $false; $state = Get-KmcPlanState $Run $row[1] 'rider'; Assert-KmcPlanEqual $state.waits $true "$($row[1]): he still waited"; Assert-KmcPlanEqual $s.roll.flatFooted $row[4] "$($row[1]) flat-footed"
    }
}
Case 'C07B-2 with the preference off a critical demoralizes nobody and costs nothing' { $s = Critical 'crit-off'; Quiet 'crit-off'; Assert-KmcPlanEqual (Uses 'crit-off' $use) 1 'uses left'; Assert-KmcPlanEqual @($s.attack.toggles | Where-Object { [string]$_[0] -clike 'CavalierFlameDauntingToggle:*' }).Count 0 'the preference' }
Case 'C07B-2 with it on a critical demoralizes both foes once for one swift action and the fight''s one use' { [void](Daunted 'crit-on' @('t-one','t-two')) }
Case 'C07B-2 a second critical in the fight does nothing although his swift action is free' { [void](Critical 'crit-again'); Assert-KmcPlanEqual (Swift 'crit-again' -Before) 0 'the swift action before'; Quiet 'crit-again'; Assert-KmcPlanEqual (Uses 'crit-again' $use) 0 'uses left' }
Case 'C07B-2 in the next fight the use is back, and a critical that fells his mark demoralizes the other foe and leaves the offer, whose six seconds the spent swift action covers' {
    $s = Daunted 'crit-mark' @('t-side'); Assert-KmcPlanTrue ([int]$s.deal.hp -le 0) 'The mark stood.'; $given = @(Given 'crit-mark' $offer); Assert-KmcPlanEqual $given.Count 1 'offers'; Assert-KmcPlanEnded $Run $given[0] 6 'The offer'
    $state = Get-KmcPlanState $Run 'seen-offer' 'rider'; Assert-KmcPlanRunning $state $given[0] 'The offer'; $left = @(Get-KmcPlanBuffs $state $offer)[0]; Assert-KmcPlanTrue ([double]$state.actions[2] -ge [double]$left.seconds - 0.05) "His swift action is free $($state.actions[2]) s later, before the offer ends in $($left.seconds) s."
}
