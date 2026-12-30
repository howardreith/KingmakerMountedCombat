# What the plans of a mount's own Pounce in its rider's charge share (cavalier-plans/pounce-*.json and chosen-pounce.json). The generic reader has already
# bound every blow to the mount's one command, the game's own plan, its payment, its target and the one +2 (Assert-KmcPlanFollowThrough); these say how many
# of which kind, and when.
$script:PounceSmilodon = 'Bite,Claw,Claw,Claw,Claw'; $script:PounceElk = 'Gore,Hoof,Hoof'
# PowerShell hands on no list for one row or none: count only @(Get-PounceSwings ...).
function Get-PounceSwings($Run, [string]$Step, [string]$By) { return @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = $By } | Where-Object { -not $_.opportunity } | Sort-Object n) }
# Not the weapon's category: the game calls a Hoof by another one.
function Get-PounceKinds($Swings) { return (@(foreach ($a in $Swings) { if (([string]$a.weapon).Split(':')[0] -cnotmatch 'Bite|Claw|Gore|Hoof') { throw "Unknown natural weapon $($a.weapon)." }; $Matches[0] }) | Sort-Object) -join ',' }
function Get-PounceEvent($Run, [string]$Step, $Command, [string]$Phase) {
    $found = @(Get-KmcPlanEvents $Run $Step 'command' @{ phase = $Phase } | Where-Object { $_.command -eq $Command } | Sort-Object n); if ($found.Count -eq 0) { throw "$Step holds no $Phase of the command '$Command'." }; return $found[0]
}
# The plan of the mount's strike as the game made it when that strike began.
function Get-PouncePlan($Run, [string]$Step) {
    $order = (Get-KmcPlanRow $Run $Step).result.alsoOrder
    $plan = Get-KmcPlanStrikePlan @(Get-KmcPlanEvents $Run $Step 'command' @{ phase = 'act' } | Where-Object { $_.command -eq $order }) $Step ([string]@($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0].target)
    if ($null -eq $plan) { throw "$Step does not show the plan of the mount's strike." }; return $plan
}
# The rider's own blows: so many were really made, and each says so many were planned.
function Assert-PounceRider($Run, [string]$Step, [int]$Count) {
    $blows = @(Get-PounceSwings $Run $Step 'rider'); Assert-KmcPlanEqual $blows.Count $Count "$Step rider's blows"
    for ($i = 0; $i -lt $Count; $i++) { if ($blows[$i].count -ne $Count -or $blows[$i].number -ne $i -or $blows[$i].full -ne ($Count -gt 1) -or $blows[$i].charge -ne $true) { throw "The rider's blow $i in $Step is number $($blows[$i].number) of $($blows[$i].count), full $($blows[$i].full)." } }
}
# One charge: the rider's blows, the mount's by kind, beside him or after him, and a foe that lives.
function Assert-PounceCharge($Run, [string]$Step, [string]$Kinds, [bool]$Pounce, [bool]$Together, [int]$Rider = 1) {
    $row = Get-KmcPlanRow $Run $Step; $want = @($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0]
    Assert-KmcPlanEqual $row.result.admissions 1 "$Step mounted charges"
    Assert-PounceRider $Run $Step $Rider
    Assert-KmcPlanEqual (Get-PounceKinds @(Get-PounceSwings $Run $Step 'riderMount')) $Kinds "$Step mount's blows"
    Assert-KmcPlanEqual (Get-PouncePlan $Run $Step).pounce $Pounce "$Step Pounce when the mount's strike began"
    Assert-KmcPlanEqual $row.result.follow.together $Together "$Step struck beside the rider"
    Assert-KmcPlanEqual (Get-KmcPlanState $Run $Step ([string]$want.target)).life 'Conscious' "$Step foe"
    if (-not $Together) { Assert-PounceCooling $Run $Step }
}
# The delayed path was needed and waited: when the rider's strike began the mount still owed the end of a Standard action it had really paid, and its own
# strike, if it made one, began only when that was over.
function Assert-PounceCooling($Run, [string]$Step) {
    $result = (Get-KmcPlanRow $Run $Step).result; $began = Get-PounceEvent $Run $Step $result.order 'act'; $struck = [double]$began.t - [double]$began.attackAge
    $paid = @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.unit -ceq 'riderMount' -and $_.n -lt $began.n -and $_.free -eq $false -and $null -ne (Get-KmcPlanField $_ 'paid') -and [double]@($_.paid)[0] -gt 0 } | Sort-Object n)
    if ($paid.Count -eq 0) { throw "Before $Step the mount had paid for nothing." }
    $free = [double]$paid[-1].t + [double]@($paid[-1].paid)[0]
    # An action that stood still for the initiative is back later than that. What the mount owed at the end of the step in which it paid says when.
    $then = Get-KmcPlanState $Run ([string]$paid[-1].step) 'riderMount'; $free = [Math]::Max($free, [double]$then.t + [double]@($then.actions)[0])
    if ($struck -ge $free) { throw "At the rider's strike in $Step the mount was free again since $($struck - $free) s." }
    $command = Get-KmcPlanField $result.follow 'command'; if ($null -eq $command) { return }
    $own = Get-PounceEvent $Run $Step $command 'act'; $start = [double]$own.t - [double]$own.attackAge
    if ($start -lt $free - 0.1) { throw "The mount's strike in $Step began $($free - $start) s before its action was back." }
}
# Everything a charge gave is over: the mount's ordinary blow has nothing of it.
function Assert-PounceOrdinary($Run, [string[]]$Steps, [string]$Target) {
    $blows = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $Steps -ccontains [string]$_.step -and $_.by -ceq 'riderMount' -and -not $_.opportunity })
    if ($blows.Count -lt 1) { throw 'The mount made no ordinary attack.' }
    foreach ($a in $blows) {
        $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $a.roll }); if ($a.to -cne $Target -or $a.charge -ne $false -or $roll.Count -ne 1 -or $roll[0].charge -ne $false -or @(Get-KmcPlanChargeRows $roll[0].sources).Count) { throw 'The mount''s ordinary attack still has something of the charge.' }
        if (@($Run.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $a.order -and $null -ne (Get-KmcPlanField $_ 'plan') }).Count) { throw 'The mount''s ordinary attack was planned as a charge.' }
    }
    return $blows
}
# The one reaction the plan asked for: that very command, delivered between two blows of the mount's strike, with a roll of its own and nothing of the charge.
function Assert-PounceReaction($Run, [string]$Step) {
    $row = Get-KmcPlanRow $Run $Step; $want = @($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0].meanwhile; $asked = Get-KmcPlanField $row.result.meanwhile 'command'
    $answer = @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'riderMount'; opportunity = $true })
    if ($null -eq $asked -or $answer.Count -ne 1 -or $answer[0].order -ne $asked -or $answer[0].to -cne $want.unit -or $answer[0].charge -ne $false -or $answer[0].full -ne $false -or $asked -eq $row.result.alsoOrder) { throw "The mount made $($answer.Count) reaction(s), not the one asked for." }
    $act = Get-PounceEvent $Run $Step $asked 'act'; $blows = @(Get-PounceSwings $Run $Step 'riderMount')
    if ($act.type -cne 'UnitAttackOfOpportunity' -or $blows.Count -le $want.swings -or $answer[0].n -le $blows[$want.swings - 1].n -or $answer[0].n -ge $blows[-1].n) { throw 'The reaction was not delivered in the middle of the Pounce.' }
    $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $answer[0].roll })
    if ($roll.Count -ne 1 -or $roll[0].attack -ne $answer[0].id -or $roll[0].by -cne 'riderMount' -or $roll[0].to -cne $want.unit -or $roll[0].charge -ne $false -or @(Get-KmcPlanChargeRows $roll[0].sources).Count) { throw 'The roll of the reaction is another''s or has something of the charge.' }
}
# Whose initiative was higher in the fight of this step: the last rolls before its first command.
function Assert-PounceInitiative($Run, [string]$Step, [bool]$MountFirst) {
    $from = @(Get-KmcPlanEvents $Run $Step 'command' | Sort-Object n)[0].n; $score = @{}
    foreach ($unit in 'rider','riderMount') { $rolls = @($Run.events | Where-Object { $_.k -ceq 'init' -and $_.by -ceq $unit -and $_.n -lt $from } | Sort-Object n); if ($rolls.Count -eq 0) { throw "No initiative of $unit before $Step." }; $score[$unit] = [int]$rolls[-1].result }
    if ($score.rider -eq $score.riderMount -or ($score.riderMount -gt $score.rider) -ne $MountFirst) { throw "Initiative in ${Step}: rider $($score.rider), mount $($score.riderMount)." }
}
# From the turn of the first step to that of the second, from the encounter's first turns on: the pair's turn once in every round, each with one preparation of the mount, none before the
# first step, and no turn of the mount's own. The turns the plan itself passed say the same.
function Assert-PounceTurns($Run, [string]$From, [string]$To, [switch]$Later) {
    $at = @(foreach ($step in $From, $To) { $e = @($Run.events | Where-Object { $_.step -ceq $step -and $_.k -ceq 'command' -and $null -ne (Get-KmcPlanField $_ 'turn') } | Sort-Object n); if ($e.Count -eq 0 -or @($e[0].turn)[1] -cne 'rider') { throw "$step was not on the rider's turn." }; $e[0] })
    $first = [int]@($at[0].turn)[0]; $last = [int]@($at[1].turn)[0]; if ($last -le $first) { throw "$To was not on a later turn than $From." }
    $rolled = @($Run.events | Where-Object { $_.k -ceq 'init' -and $_.by -ceq 'rider' -and $_.n -lt $at[0].n } | Sort-Object n); if ($rolled.Count -eq 0) { throw "No initiative before $From." }
    $starts = @($Run.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.n -gt $rolled[-1].n -and $_.n -lt $at[1].n } | Sort-Object n); if ($starts.Count -eq 0) { throw "No turn began before $To." }
    # Later: another tested turn came before this one in the same encounter, so only the rounds in between must be whole.
    $opening = [int]@($starts[0].turn)[0]; if (-not $Later -and $opening -ne $first) { throw "$From came in the round $first, but the encounter began with $opening." }
    $have = @($starts | Where-Object { $_.unit -cin 'rider','riderMount' } | ForEach-Object { "$(@($_.turn)[0]) $($_.unit) in $(@($_.turn)[1])" }) -join '; '
    $due = @(for ($r = $opening; $r -le $last; $r++) { "$r rider in rider"; "$r riderMount in rider" }) -join '; '; if ($have -cne $due) { throw "The turns of the pair from $From to ${To}: $have." }
    # Only the rider's own turn is ever passed, and only after its tested step.
    $from1 = [int](Get-KmcPlanRow $Run $From).done.events; $to1 = [int](Get-KmcPlanRow $Run $To).done.events
    foreach ($row in @($Run.steps | Where-Object { $_.do -ceq 'wait' -and $_.done.events -gt $rolled[-1].n -and $_.done.events -le $to1 })) {
        foreach ($turn in @(Get-KmcPlanField $row.result 'ended' | Where-Object { $_ })) {
            if (@($turn)[1] -ceq 'riderMount') { throw "The plan passed a turn of the mount's own in $($row.id)." }
            if (@($turn)[1] -ceq 'rider' -and -not $Later -and $row.done.events -lt $from1) { throw "The plan passed the rider's turn in $($row.id), before $From." }
        }
    }
}
# Left alone beside a living foe it reaches until its action is back and longer, the mount begins nothing: the charge's strike is not repeated. A wait step records no
# units, so an observation after it does; between the charge and that observation the plan has cancelled nothing. What lies between is told by the
# order of the steps: an observation takes no time, and the next step of the plan begins in its very frame.
function Assert-PounceQuiet($Run, [string]$Charge, [string]$Seen, [string]$Foe) {
    $row = Get-KmcPlanRow $Run $Charge; $watch = Get-KmcPlanRow $Run $Seen; $end = Get-KmcPlanState $Run $Charge 'riderMount'; $now = Get-KmcPlanState $Run $Seen 'riderMount'; $enemy = Get-KmcPlanState $Run $Seen $Foe
    if ($watch.do -cne 'observe') { throw "$Seen is no observation." }
    if ((Get-KmcPlanField $row.result 'orderStopped') -eq $true) { throw "The plan itself stopped the order of $Charge." }
    $order = @($Run.steps | ForEach-Object { [string]$_.id }); $from = [array]::IndexOf($order, $Charge); $to = [array]::IndexOf($order, $Seen)
    if ($to -le $from) { throw "$Seen does not follow $Charge." }
    $between = @(for ($i = $from + 1; $i -lt $to; $i++) { $Run.steps[$i] })
    if (@($between | Where-Object { $_.do -cnotin 'wait','inject','observe' }).Count) { throw "Between $Charge and $Seen the plan gave another order." }
    # When the action is back is told by its payment at the first blow: in real time five blows last about as long as the action, which may be back when the step ends.
    $acts = @(Get-KmcPlanEvents $Run $Charge 'command' @{ unit = 'riderMount'; phase = 'act' } | Where-Object { $_.type -ceq 'MountedPairAttackCommand' } | Sort-Object n); if ($acts.Count -eq 0 -or [double]@($acts[0].paid)[0] -le 0) { throw "$Charge shows no payment of the mount's strike." }
    $back = [Math]::Max([double]$acts[0].t + [double]@($acts[0].paid)[0], [double]$end.t + [double]@($end.actions)[0])
    if ([double]$now.t - $back -lt 0.5 -or [double]@($now.actions)[0] -ne 0) { throw "$Seen came before the mount's action was back for a while ($([Math]::Round([double]$now.t - $back, 2)) s after it was due, $(@($now.actions)[0]) s left)." }
    # Where both stand now, against the reach measured at the charge: bodies and weapon are the same.
    $reach = @($row.result.follow.others | Where-Object { @($_)[0] -ceq $Foe }); $far = [Math]::Sqrt([Math]::Pow([double]$now.at[0] - [double]$enemy.at[0], 2) + [Math]::Pow([double]$now.at[2] - [double]$enemy.at[2], 2))
    if ($enemy.life -cne 'Conscious' -or $enemy.combat -ne $true -or $now.combat -ne $true -or $now.life -cne 'Conscious' -or $reach.Count -ne 1 -or $far -gt [double]@($reach[0])[3] + 0.05) { throw "In $Seen the mount had no enemy it could have struck ($($enemy.life), $far m)." }
    $again = @($Run.events | Where-Object { $_.n -gt $row.done.events -and $_.n -le $watch.done.events -and $(if ($_.k -ceq 'attack') { $_.by -ceq 'riderMount' -and -not $_.opportunity } else { $_.k -ceq 'command' -and $_.unit -ceq 'riderMount' -and ($_.type -cin 'MountedPairAttackCommand','UnitAttack' -or ($null -ne (Get-KmcPlanField $_ 'paid') -and $_.free -eq $false -and $_.type -cne 'UnitAttackOfOpportunity')) }) })
    if ($again.Count) { throw "Before $Seen the mount attacked or paid again." }
}
