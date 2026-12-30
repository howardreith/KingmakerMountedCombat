param($Run)
# The same three fights: a bare Horse, one in a breastplate, and one in a breastplate whose own initiative comes first.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
. (Join-Path $PSScriptRoot '../TurnWalkChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$fights = 'bare','breast','mount'; $bare = (Bard 'bare').after; $worn = (Bard 'breast').after
# What the ride cost the mount: the game counts a move action in seconds, so metres over that cost is the pace the ride really had.
function Pace([string]$Step) {
    $m = 0.0; foreach ($part in @(@((Get-KmcPlanRow $Run $Step).result.walks)[0])) { $m += [double]@($part)[0] }
    $cost = [double]@((Get-KmcPlanState $Run $Step 'riderMount').actions)[1] - [double]@((Get-KmcPlanState $Run $Step 'riderMount' -Before).actions)[1]
    if ($cost -le 0) { throw "$Step cost the mount nothing." }; return $m / $cost
}
function Span([string]$Fight, [string]$Kind, $Of) { foreach ($step in "hit-$Fight","own-$Fight","stop-$Fight") { Get-KmcPlanEvents $Run $step $Kind $Of } }
Case 'the ride in a turn is slowed as the sheet says' {
    Same ([int]$bare.speed - 15) $worn.speed 'the sheet'; $pace = @{}; foreach ($f in $fights) { [void](Assert-TurnWalk "walk-$f" 3); $pace[$f] = Pace "walk-$f" }
    # A move action of three seconds carries the mount as far as its sheet says, in each fight by itself.
    foreach ($f in $fights) { $feet = $pace[$f] * 3 / 0.3048; $due = [double]$(if ($f -ceq 'bare') { $bare.speed } else { $worn.speed }); if ([Math]::Abs($feet / $due - 1) -gt 0.05) { throw "The ride in the $f fight went at $([Math]::Round($feet, 1)) feet, the sheet says $due." } }
    foreach ($f in 'breast','mount') { if ([Math]::Abs($pace[$f] / $pace.bare - [double]$worn.speed / [double]$bare.speed) -gt 0.08) { throw "The pace went from $($pace.bare) to $($pace[$f]) in the $f fight." } }
    "    $([Math]::Round($pace.bare, 2)) and $([Math]::Round($pace.breast, 2)) m a second of the move action"
}
Case 'rider and mount attack as well in the suit as without' {
    Same (Attacks $bare) (Attacks $worn) 'every weapon of the Horse on the sheet'
    foreach ($by in 'rider','riderMount') {
        $was = @{}; $lead = $null
        foreach ($f in $fights) {
            $rolls = @(Span $f 'roll' @{ by = $by; to = "t-$f" }); $hits = @(Span $f 'attack' @{ by = $by; to = "t-$f" }); if ($rolls.Count -lt 1 -or $hits.Count -ne $rolls.Count) { throw "The $by made no attack in the $f fight." }
            # The same weapon strikes first in each fight, so that none is missing from the comparison.
            if (-not $lead) { $lead = [string]$hits[0].weapon }; Same $lead ([string]$hits[0].weapon) "the $by's first weapon in the $f fight"
            # A weapon's later blows are worse for everybody; its first one is compared.
            foreach ($weapon in @($hits | ForEach-Object { [string]$_.weapon } | Select-Object -Unique)) {
                $first = @($hits | Where-Object { [string]$_.weapon -ceq $weapon })[0]; $bonus = @($rolls | Where-Object { $_.id -eq $first.roll })[0].bonus; if ($null -eq $bonus) { throw "The $by's $weapon in the $f fight has no roll." }
                if (-not $was.ContainsKey($weapon)) { $was[$weapon] = $bonus }; Same $was[$weapon] $bonus "the $by's attack bonus with $weapon in the $f fight"
            }
        }
    }
}
Case 'a blow at the ridden mount is defended once' {
    foreach ($f in $fights) {
        $d = @(Get-KmcPlanEvents $Run "blow-$f" 'defense' @{ mount = 'riderMount' }); if ($d.Count -ne 1 -or $d[0].attempted -ne $true -or $d[0].negated -ne $true) { throw "The defense in the $f fight: $(ConvertTo-Json @($d) -Compress -Depth 4)." }
        $all = @(Get-KmcPlanEvents $Run "blow-$f" 'roll' @{ to = 'riderMount' }); Same 1 $all.Count "blows at the mount in the $f fight"; $roll = $all[0]; Same "t-$f`:$($roll.id):rider" "$($d[0].by):$($d[0].roll):$($d[0].unit)" "whose blow was defended in the $f fight, and by whom"
        $n = $(if ($roll.flatFooted) { 'flatFooted' } else { 'ac' }); Same $(if ($f -ceq 'bare') { $bare.$n } else { $worn.$n }) $roll.ac "the armor class met in the $f fight"
        Same 1 @(Get-KmcPlanEvents $Run "blow-$f" 'skill' @{ by = 'rider' } | Where-Object { [string]$_.stat -ceq 'SkillMobility' }).Count "checks of the rider in the $f fight"
    }
}
# Standard, move and swift action in seconds. The fourth number counts attacks of opportunity.
function Spent([string]$Step, [string]$Unit, [switch]$Before) { return (@((Get-KmcPlanState $Run $Step $Unit -Before:$Before).actions)[0..2] | ForEach-Object { [Math]::Round([double]$_, 3) }) -join '/' }
function Rolled([string]$Fight, [string]$Unit) { $all = @(Get-KmcPlanEvents $Run "spawn-$Fight" 'init' @{ by = $Unit }); if ($all.Count -ne 1) { throw "The $Unit rolled $($all.Count) times for initiative in the $Fight fight." }; return [int]$all[0].result }
Case 'a suit gives and takes no action, whoever comes first' {
    foreach ($f in $fights) {
        # Who comes first is what the plan arranged: the rider, or in the last fight the mount by its own roll. The pair has its one turn then, before the enemy.
        $rider = Rolled $f 'rider'; $mount = Rolled $f 'riderMount'; $foe = Rolled $f "t-$f"
        if (($mount -gt $rider) -ne ($f -ceq 'mount') -or $foe -ge $rider) { throw "Initiative in the $f fight: rider $rider, mount $mount, enemy $foe." }
        # The turns of the pair, each at its step and no other, and the enemy's after them. Whether an enemy that came as a surprise already has a turn in the first round is the game's own matter.
        $turns = @($Run.events | Where-Object { $_.k -ceq 'turn' -and [string]$_.step -clike "*-$f" -and [string]$_.unit -cin 'rider','riderMount',"t-$f" -and [string]$_.step -cnotlike 'clear-*' -and -not ([string]$_.unit -cne 'rider' -and [string]$_.phase -ceq 'end') -and -not ([string]$_.unit -ceq "t-$f" -and [string]$_.step -clike 'again-*') } | ForEach-Object { "$(([string]$_.step).Split('-')[0]):$($_.unit):$($_.phase)" })
        $due = 'turn:rider:start','turn:riderMount:start','end:rider:end','again:rider:start','again:riderMount:start','done:rider:end',"theirs:t-${f}:start",'next:rider:start','next:riderMount:start'
        Same ($due -join ' ') ($turns -join ' ') "the turns of the $f fight"
        # A fresh turn is whole. The ride costs the mount a part of its move and the rider nothing. The rider's attack costs him his standard action, the mount's own whole attack its standard and move action, each once.
        foreach ($u in 'rider','riderMount') { foreach ($at in 'turn','again') { Same '0/0/0' (Spent "$at-$f" $u) "the $u's actions at $at in the $f fight" } }
        Same '0/0/0' (Spent "walk-$f" 'rider') "the rider's actions after the ride in the $f fight"; if ((Spent "walk-$f" 'riderMount') -cnotmatch '^0/[012](\.\d+)?/0$') { throw "The ride cost the mount $(Spent "walk-$f" 'riderMount') in the $f fight." }
        foreach ($step in 'hit','own','stop') { Same '6/0/0' (Spent "$step-$f" 'rider') "the rider's actions after $step in the $f fight" }
        $m = Spent "hit-$f" 'riderMount'; if ($m -cnotin '0/0/0','6/3/0') { throw "The mount's actions after hit in the $f fight: $m." }
        foreach ($step in 'own','stop') { Same '6/3/0' (Spent "$step-$f" 'riderMount') "the mount's actions after $step in the $f fight" }
        foreach ($who in @(@('rider', '6/0/0'), @('riderMount', '6/3/0'))) {
            $paid = @(Span $f 'command' @{ unit = $who[0]; phase = 'act' }); $orders = @($paid | ForEach-Object { $_.command } | Select-Object -Unique); Same 1 $orders.Count "attack orders of the $($who[0]) in the $f fight"
            # The game notes an order at each of its swings, and every swing belongs to the one order.
            $swings = @(Span $f 'attack' @{ by = $who[0]; to = "t-$f" }); Same $swings.Count $paid.Count "swings of the $($who[0]) in the $f fight"; Same "$($orders[0])" (@($swings | ForEach-Object { $_.order } | Select-Object -Unique) -join ',') "whose order the $($who[0])'s swings in the $f fight were"
            foreach ($p in $paid) { Same $who[1] ((@($p.paid) | ForEach-Object { [Math]::Round([double]$_, 3) }) -join '/') "what the $($who[0]) paid in the $f fight" }
             Same 'Standard' $paid[0].action "the action of the $($who[0])'s attack"
        }
        # The defense outside his turn costs nothing there; his next turn starts without its swift action, once, and is otherwise whole.
        foreach ($u in 'rider','riderMount') { Same (Spent "blow-$f" $u -Before) (Spent "blow-$f" $u) "the $u's actions through the blow in the $f fight" }
        Same '0/0/6' (Spent "next-$f" 'rider') "the rider's next turn in the $f fight"; Same '0/0/0' (Spent "next-$f" 'riderMount') "the mount's next turn in the $f fight"
        $debt = @(Get-KmcPlanEvents $Run "blow-$f" 'buff+' @{ unit = 'rider' } | Where-Object { [string]$_.buff -clike 'MountedCombatOwedBuff:*' }); Same 1 $debt.Count "the borrowed action in the $f fight"
        Same "next-$f" (@($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $debt[0].instance } | ForEach-Object { $_.step }) -join ',') "when it was paid in the $f fight"
    }
    foreach ($step in 'turn','again','hit','own','next') { foreach ($u in 'rider','riderMount') { Same 1 @($fights | ForEach-Object { @((Get-KmcPlanState $Run "$step-$_" $u).actions)[3] } | Select-Object -Unique).Count "the $u's attacks of opportunity at $step" } }
    Same (Numbers $worn) (Numbers (Bard 'worn').after) 'the suit after both fights'; Same (Numbers $bare) (Numbers (Bard 'off').after) 'the bare Horse'
}
