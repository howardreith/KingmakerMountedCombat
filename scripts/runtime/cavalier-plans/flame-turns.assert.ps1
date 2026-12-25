param($Run)
# Sprint 07A and 07B in turn-based combat at level 8 (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Game time stands still inside a turn: what a turn
# holds is read from its own states, what ends with a turn from the turn in which it went.
$offer = 'CavalierFlameOfferBuff'; $spree = 'CavalierFlameSpreeBuff'; $mark = 'CavalierChallengeBuff'; $use = 'CavalierFlameDauntingUse'; $owed = 'MountedCombatOwedBuff'
function Given([string]$Step, [string]$Buff) { return @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${Buff}:*" }) }
# Who stood beside the target, fit and within 15 feet of him.
function Fit([string]$Step, $Strike, [string]$Foe, [string]$With) { $own = @(Get-KmcPlanFoes $Run $Strike 'rider' 15 $With | Where-Object { $_.name -ceq $Foe }); Assert-KmcPlanTrue ($own.Count -eq 1 -and $own[0].fit -and $own[0].near) "$Foe could not have been reached at $Step." }
function Toggled($Strike) { return @($Strike.attack.toggles | Where-Object { [string]$_[0] -clike 'CavalierFlameDauntingToggle:*' }).Count }
function Uses([string]$Step, [string]$Pool, [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step 'rider' -Before:$Before) $Pool }
function Swift([string]$Step, [switch]$Before) { return [double](Get-KmcPlanState $Run $Step 'rider' -Before:$Before).actions[2] }
function Offers([string]$Step) { return @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step 'rider') $offer) }
function Turn($Event) { $turn = @(Get-KmcPlanField $Event 'turn'); if ($turn.Count -ne 3) { throw "Event $($Event.n) was not in turn-based combat." }; return [string]$turn[1] }
# A confirmed critical of the rider whose damage the multiplier explains.
function Critical([string]$Step, [switch]$Opportunity) { $s = Get-KmcPlanStrike $Run $Step -By 'rider' -Charge $false -Opportunity:$Opportunity; Assert-KmcPlanEqual $s.roll.confirmed $true "$Step critical"; Assert-KmcPlanFactor $s ([int]$s.roll.multiplier) $Step; return $s }
# The critical took its mark from positive to 0 hit points or fewer, ended the mark and gave the one offer, for the turn and the next round.
function Offered([string]$Step) {
    $s = Critical $Step; if ([int]$s.deal.hp -gt 0 -or [int]$s.deal.hp + [int]$s.deal.damage -le 0) { throw "$Step did not bring down its mark." }
    $given = @(Given $Step $offer); Assert-KmcPlanEqual $given.Count 1 "$Step offers"; Assert-KmcPlanGiven $given[0] 12 "The offer of $Step"; Assert-KmcPlanEqual (Turn $given[0]) 'rider' "the turn of $Step"
    $ended = @(Get-KmcPlanEvents $Run $Step 'buff-' | Where-Object { [string]$_.buff -clike "${mark}:*" -and $_.unit -ceq $s.attack.to }); if ($ended.Count -ne 1 -or $ended[0].n -gt $given[0].n -or $given[0].n -gt $s.attack.n) { throw "The blow of $Step did not end the mark and give the offer itself." }
    return $given[0]
}
# Daunting Success: one native check for each of these foes after the critical, each demoralized, the one use of the fight gone.
function Daunted([string]$Step, $Strike, [string[]]$Foes) {
    $checks = @(Get-KmcPlanEvents $Run $Step 'skill' @{ by = 'rider'; stat = 'CheckIntimidate' }); if ($checks.Count -ne $Foes.Count -or @($checks | Where-Object { $_.passed -ne $true -or $_.n -lt $Strike.roll.n }).Count) { throw "$Step made $($checks.Count) demoralize checks, not $($Foes.Count) that succeeded." }
    if ((@(Given $Step 'Shaken' | Where-Object { $_.caster -ceq 'rider' } | ForEach-Object { [string]$_.unit } | Sort-Object) -join ',') -cne (@($Foes | Sort-Object) -join ',')) { throw "$Step did not demoralize $($Foes -join ',')." }
    Assert-KmcPlanEqual (Uses $Step $use -Before) 1 "$Step uses before"; Assert-KmcPlanEqual (Uses $Step $use) 0 "$Step uses after"
}
Case 'C07B-2 his critical that fells the mark demoralizes the standing foe once for that turn''s swift action, and the offer stands beside it' {
    $given = Offered 'crit-two'; $s = Critical 'crit-two'; Fit 'crit-two' $s 't-side'; Daunted 'crit-two' $s @('t-side'); Assert-KmcPlanEqual (Toggled $s) 1 'the preference'; Assert-KmcPlanEqual (Swift 'crit-two' -Before) 0 'the swift action before'; Assert-KmcPlanEqual (Swift 'crit-two') 6 'the swift action after'
    foreach ($step in 'seen-two','seen-main') { Assert-KmcPlanEqual @(Offers $step).Count 1 "offers at $step"; Assert-KmcPlanRunning (Get-KmcPlanState $Run $step 'rider') $given 'The offer' }
}
Case 'C07A-1 he uses that offer in his very next turn for that turn''s swift action, nothing of it is left, and the chain counts one' {
    $given = Offered 'crit-two'; Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'glorious-three').result.action 'Swift' 'action'; Assert-KmcPlanCost $Run 'glorious-three' 'rider' 2; Assert-KmcPlanEqual (Uses 'glorious-three' 'CavalierChallengeResource') (Uses 'glorious-three' 'CavalierChallengeResource' -Before) 'daily uses'
    $marks = @(Given 'glorious-three' $mark); if ($marks.Count -ne 1 -or $marks[0].unit -cne 't-side') { throw 'The continuation is not one mark.' }; $own = @(Get-KmcPlanTurns $Run | Where-Object { $_.unit -ceq 'rider' -and $_.n -gt $given.n -and $_.n -lt $marks[0].n }); Assert-KmcPlanEqual $own.Count 1 'his turns from the kill to the continuation'; Assert-KmcPlanEqual (Turn $marks[0]) 'rider' 'the turn of the continuation'
    $used = @(Get-KmcPlanEvents $Run 'glorious-three' 'buff-' | Where-Object { [string]$_.buff -clike "${offer}:*" }); if ($used.Count -ne 1 -or $used[0].instance -ne $given.instance) { throw 'The continuation did not use that offer.' }; Assert-KmcPlanEqual @(Given 'glorious-three' $offer).Count 0 'new offers'; foreach ($step in 'glorious-three','strike-three') { Assert-KmcPlanEqual @(Offers $step).Count 0 "offers left at $step" }
    $s = Get-KmcPlanStrike $Run 'strike-three' -Charge $false; Assert-KmcPlanModifier $s.weapon.modifiers $spree 2 'Morale' 'The damage of the continuation'; Assert-KmcPlanModifier $s.weapon.modifiers 'CavalierChallengeFeature' 8 'UntypedStackable' 'The damage of the continuation'; Assert-KmcPlanFactor $s 1 'The continuation'
    Assert-KmcPlanEqual ([int]$s.weapon.additional - [int](Get-KmcPlanStrike $Run 'strike-four' -Charge $false).weapon.additional) 10 'the damage over the same blow at a foe without a mark'
}
Case 'C07B-2 a critical off his turn demoralizes both foes, and his next turn starts without its swift action' {
    $s = Critical 'crit-ally' -Opportunity; Assert-KmcPlanEqual (Turn $s.attack) 'main' 'the turn of the critical'; Daunted 'crit-ally' $s @('t-foe','t-near'); Assert-KmcPlanEqual ([int](Get-KmcPlanRow $Run 'crit-ally').result.reactions - [int](Get-KmcPlanState $Run 'crit-ally' 'rider').actions[3]) 1 'opportunities spent'
    Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'seen-ally' 'rider') $owed).Count 1 'the borrowed action'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'seen-five' 'rider') $owed).Count 0 'the debt in his turn'; Assert-KmcPlanEqual (Swift 'seen-five') 6 'the swift action of his next turn'; Assert-KmcPlanEqual ([double](Get-KmcPlanState $Run 'seen-five' 'rider').actions[0]) 0 'the standard action of his next turn'
}
Case 'C07B-2 with the preference off a critical demoralizes nobody and costs nothing, with the swift action, the use and a foe all there' {
    $s = Critical 'crit-seven'; Fit 'crit-seven' $s 't-stand' 'riderMount'; Assert-KmcPlanSeen $s 't-stand' 'crit-seven'; Assert-KmcPlanEqual (Toggled $s) 0 'the preference'; $before = Get-KmcPlanState $Run 'crit-seven' 'rider' -Before; Assert-KmcPlanEqual ([double]$before.actions[2]) 0 'the swift action before'; Assert-KmcPlanEqual (Uses 'crit-seven' $use -Before) 1 'uses before'
    foreach ($state in $before, (Get-KmcPlanState $Run 'crit-seven' 'rider')) { foreach ($buff in $owed,'MountedCombatWindowBuff') { Assert-KmcPlanEqual @(Get-KmcPlanBuffs $state $buff).Count 0 "$buff at the critical" } }
    Assert-KmcPlanEqual (Swift 'crit-seven') 0 'the swift action after'; Assert-KmcPlanEqual (Uses 'crit-seven' $use) 1 'uses after'; Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'crit-seven' 'skill' @{ stat = 'CheckIntimidate' }).Count 0 'checks'; Assert-KmcPlanEqual @(Given 'crit-seven' 'Shaken').Count 0 'demoralizations'
}
Case 'C07A-1 mounted, an unused offer stands through the others'' turns and all of his next turn, and is gone when the very next turn begins' {
    Assert-KmcPlanTrue ($null -ne (Get-KmcPlanRow $Run 'mount-one').result.pair) 'He was not mounted.'; $given = Offered 'crit-seven'; Fit 'crit-seven' (Critical 'crit-seven') 't-stand' 'riderMount'; Assert-KmcPlanEqual ((Get-KmcPlanTakes $Run 'seen-seven') -join ',') 't-stand' 'whom he could take after the kill'
    foreach ($step in 'seen-between','seen-eight') { Assert-KmcPlanRunning (Get-KmcPlanState $Run $step 'rider') $given "The offer at $step" }
    # Its end: between the end of his next turn and the start of the one after, when nobody's turn runs, or in the very frame in which that one is
    # announced, before or after the trace hears of it. Game time stands still inside a turn, so only the order and the frame tell this.
    $next = @(Get-KmcPlanTurns $Run | Where-Object { $_.unit -ceq 'rider' -and $_.n -gt $given.n })[0]; $after = @(Get-KmcPlanTurns $Run | Where-Object { $_.n -gt $next.n })[0]; $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $given.instance }); $ended = (Get-KmcPlanRow $Run 'end-eight').events
    if ($gone.Count -ne 1 -or $gone[0].n -le $ended) { throw 'The offer did not last to the end of his next turn.' }; $stamp = @(Get-KmcPlanField $gone[0] 'turn'); if ($stamp.Count -ne 3) { throw 'The offer went outside turn-based combat.' }
    $between = $null -eq $stamp[1] -and $gone[0].n -gt $next.n -and $gone[0].n -lt $after.n; $over = @($Run.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'end' -and $_.unit -ceq $after.unit -and $_.n -gt $after.n -and $_.n -lt $gone[0].n }).Count
    if (-not $between -and -not ($gone[0].f -eq $after.f -and $stamp[1] -ceq $after.unit -and $over -eq 0)) { throw "The offer went in the turn of $($stamp[1]) at frame $($gone[0].f), not with the start of the turn of $($after.unit) at frame $($after.f)." }
    Assert-KmcPlanEqual @(Offers 'seen-after').Count 0 'offers after'; $late = (Get-KmcPlanRow $Run 'glorious-after').result; if ($late.held -ne $true -or $late.available -ne $false -or $late.acted -ne $false) { throw 'The late continuation is not the refusal of a held ability.' }
}
Case 'Q10 the mounted pair has one rider turn per round through Daunting Success, the continuation and their next turn' {
    # The first fight alone exercises both paid actions on the mounted pair.
    # Observe the start after the continuation too. Never count the mount's
    # preparation on the rider's initiative as another turn.
    $from = (Get-KmcPlanRow $Run 'mount-chain').events
    $to = (Get-KmcPlanRow $Run 'down-chain').events
    $open = $null; $his = @(); $previous = 0; $seen = @{}
    foreach ($event in $Run.events) {
        if ($event.k -cne 'turn' -or $event.n -le $from -or $event.n -gt $to) { continue }
        $who = $event.unit
        if ($who -isnot [string] -or $event.phase -isnot [string] -or [string]::IsNullOrWhiteSpace($who) -or
            $who -cnotin @('rider','riderMount','main','owner','ownerMount','t-mark','t-side')) {
            throw 'Invalid native turn identity in the mounted chain.'
        }
        if ($event.phase -ceq 'end') {
            if ($null -eq $open -or $open.unit -cne $who) { throw "Unmatched end for $who in the mounted chain." }
            $open.end = $event.n; $open = $null; continue
        }
        $stamp = @(Get-KmcPlanField $event 'turn')
        if ($event.phase -cne 'start' -or $stamp.Count -ne 3 -or $stamp[1] -isnot [string] -or !(Test-KmcPlanInteger $stamp[0]) -or
            $stamp[0] -lt 1 -or !(Test-KmcPlanNumber $stamp[2]) -or !([double]$stamp[2] -ge 0 -and [double]$stamp[2] -lt [double]::PositiveInfinity)) {
            throw 'Invalid native turn in the mounted chain.'
        }
        if ($who -ceq 'riderMount') {
            if ($null -eq $open -or $open.unit -cne 'rider' -or $stamp[1] -cne 'rider' -or $open.mounts -ne 0 -or
                $open.round -ne $stamp[0] -or $open.time -ne $stamp[2]) { throw 'Extra or independent mount activation during the chain.' }
            $open.mounts++; $open.prepared = $event.n; continue
        }
        if ($null -ne $open -or $who -cne $stamp[1] -or $stamp[0] -lt $previous -or $seen.ContainsKey("$who/$($stamp[0])")) {
            throw 'Overlapping, repeated or out-of-order starts during the chain.'
        }
        $previous = $stamp[0]; $seen["$who/$previous"] = $true
        $open = [pscustomobject]@{ unit=$who; round=$previous; time=$stamp[2]; start=$event.n; end=$null; mounts=0; prepared=$null }
        if ($who -ceq 'rider') { $his += $open }
    }
    if ($null -ne $open -or $his.Count -ne 4) { throw 'Expected four complete rider turns during the chain.' }
    $steps = 'challenge-one','crit-two','glorious-three','after-chain'
    for ($i=0; $i -lt 4; $i++) {
        $now = $his[$i]; $step = $steps[$i]; $at = (Get-KmcPlanRow $Run $step).events
        if ($now.round -ne ($i + 1) -or $now.mounts -ne 1 -or $now.prepared -gt $at -or $now.end -le $at -or
            @(Get-KmcPlanEvents $Run $step 'turn').Count -or ($i -gt 0 -and [Math]::Abs($now.time - $his[$i - 1].time - 6.0) -gt 0.002)) {
            throw "No unique mounted turn at $step in the expected round."
        }
        foreach ($action in $Run.events | Where-Object { $_.step -ceq $step }) {
            $stamp = @(Get-KmcPlanField $action 'turn')
            if ($action.n -le $now.prepared -or $action.n -ge $now.end -or $stamp.Count -ne 3 -or
                !(Test-KmcPlanInteger $stamp[0]) -or $stamp[0] -ne $now.round -or
                $stamp[1] -isnot [string] -or $stamp[1] -cne $now.unit -or
                !(Test-KmcPlanNumber $stamp[2]) -or [double]$stamp[2] -ne [double]$now.time) {
                throw "Inconsistent action stamp at $step during the chain."
            }
        }
    }
}
