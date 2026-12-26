param($Run)
# Shield of the Liege in turn-based combat: the redirect on an enemy's turn borrows the swift action of his next turn (NATIVE-PLAN-ENGINE.md).
. (Join-Path $PSScriptRoot 'LiegeRedirect.ps1') $Run
$owed = 'MountedCombatOwedBuff'
function Stamp($Event) { $turn = @(Get-KmcPlanField $Event 'turn'); if ($turn.Count -ne 3) { return 'none' }; return '{0}/{1}/{2}' -f $turn[0], $turn[1], [Math]::Round([double]$turn[2], 3) }
# Every turn of the fight up to the enemy's removal, one at a time. The horse is prepared once inside each turn of its rider and has none of its own.
$rounds = @(); $open = $null
foreach ($event in @($Run.events | Where-Object { $_.k -ceq 'turn' -and $_.n -le (Get-KmcPlanRow $Run 'clear').events })) {
    if ($event.phase -ceq 'end') { if ($null -eq $open -or $open.unit -cne $event.unit) { throw "Unmatched end of a turn of $($event.unit)." }; $open.end = $event.n; $open = $null; continue }
    $stamp = Stamp $event
    if ($event.unit -ceq 'riderMount') { if ($null -eq $open -or $open.unit -cne 'rider' -or $open.stamp -cne $stamp -or $open.mounts) { throw 'The horse had a turn or a preparation of its own.' }; $open.mounts = 1; $open.ready = $event.n; continue }
    if ($null -ne $open -or $event.unit -cne @($event.turn)[1]) { throw "The turn of $($event.unit) in $($event.step) began inside another." }
    $open = [pscustomobject]@{ unit = [string]$event.unit; round = [int]@($event.turn)[0]; time = [double]@($event.turn)[2]; stamp = $stamp; step = [string]$event.step; start = $event.n; ready = $event.n; end = [int]::MaxValue; mounts = 0 }; $rounds += $open
}
# The turn a step waited for is the one it ended in.
function Turn([string]$Step, [string]$Unit) { $all = @($rounds | Where-Object { $_.step -ceq $Step }); if (-not $all.Count -or $all[-1].unit -cne $Unit) { throw "$Step did not end in a turn of $Unit." }; return $all[-1] }
function During($Event, $Turn, [string]$What) { if ((Stamp $Event) -cne $Turn.stamp -or $Event.n -le $Turn.ready -or $Event.n -ge $Turn.end) { throw "$What was not in the turn of $($Turn.unit) begun in $($Turn.step)." } }
function Held([string]$Step, [switch]$Before) { return (@(Uses (Get-KmcPlanState $Run $Step 'rider' -Before:$Before)) | ForEach-Object { '{0}/{1}' -f ([string]$_.buff).Split(':')[0], $_.instance }) -join ',' }
# Neither he nor his horse pays anything, seen at the blow itself and after it: an action spent and given back is no debt.
function Unpaid([string]$Step, $Strike) {
    foreach ($unit in 'rider','riderMount') {
        $before = Actions (Get-KmcPlanState $Run $Step $unit -Before); Assert-KmcPlanEqual ((@($Strike.attack.standing.$unit)[2..4] | ForEach-Object { [double]$_ }) -join '/') $before "$Step actions of $unit at the blow"
        Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run $Step $unit)) $before "$Step actions of $unit"
    }
}
# An attack of opportunity takes one reaction of the enemy, his last.
function Reacted([string]$Step) { Assert-KmcPlanEqual (Get-KmcPlanRow $Run $Step).result.reactions 1 "$Step reactions before"; Assert-KmcPlanEqual (Get-KmcPlanState $Run $Step 't-one').actions[3] 0 "$Step reactions after" }
function Borrowed([string]$Step, $In, [switch]$Opportunity) {
    $it = Taken $Step 'riderMount' $owed -Opportunity:$Opportunity; if ($null -ne $it.paid.seconds) { throw 'The debt has an end of its own.' }; foreach ($event in $it.strike.attack, $it.paid) { During $event $In $Step }
    Assert-KmcPlanEqual (Held $Step -Before) '' "immediate actions before $Step"; Unpaid $Step $it.strike; Assert-KmcPlanEqual (Held $Step) "$owed/$($it.paid.instance)" "his debt after $Step"; return $it
}
# The start of a turn of his: his own actions and the horse's, and no use of an immediate action left.
function Starts([string]$Step, [string]$Actions) {
    Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run $Step 'rider')) $Actions "$Step actions"; Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run $Step 'riderMount')) '0/0/0' "$Step actions of the horse"; Assert-KmcPlanEqual (Held $Step) '' "$Step immediate actions"
}
# The debt goes with the preparation of that very turn. The game clears it just before it tells of the turn (paw-reaction-01), so its stamp counts.
function Pays($Debt, [string]$Step) {
    $in = Turn $Step 'rider'; $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $Debt.instance }); $last = @($rounds | Where-Object { $_.start -lt $in.start })[-1]
    if ($gone.Count -ne 1 -or $gone[0].unit -cne 'rider' -or (Stamp $gone[0]) -cne $in.stamp -or $gone[0].n -le $last.end -or $gone[0].n -gt $in.ready) { throw "The debt was not paid at the start of his turn in $Step." }; Starts $Step '0/0/6'
}
Case 'C05B-3 turn-based, the enemy acts after him and before the others, and the horse has only its place in his turn' {
    # The party of every plan and this plan's one enemy. Everybody rolls, and everybody but the ridden horse has a turn of his own in every whole round.
    $all = 'main','owner','ownerMount','rider','riderMount','t-one'; Assert-KmcPlanEqual (@($Run.units.PSObject.Properties | ForEach-Object { $_.Name } | Sort-Object) -join ',') ($all -join ',') 'the fighters'; $own = @($all | Where-Object { $_ -cne 'riderMount' })
    $rolled = @{}; foreach ($unit in $all) { $roll = @($Run.events | Where-Object { $_.k -ceq 'init' -and $_.by -ceq $unit }); Assert-KmcPlanEqual $roll.Count 1 "initiative rolls of $unit"; $rolled[$unit] = [int]$roll[0].result }
    if ($rolled['rider'] -le $rolled['t-one'] -or $rolled['t-one'] -le $rolled['main']) { throw "The initiative was $($rolled['rider']), $($rolled['t-one']) and $($rolled['main'])." }
    $his = @($rounds | Where-Object { $_.unit -ceq 'rider' }); Assert-KmcPlanEqual (($his | ForEach-Object { $_.step }) -join ',') 'rider-one,rider-two,rider-three,rider-four,rider-five' 'the steps of his turns'
    foreach ($turn in $his) {
        Assert-KmcPlanEqual $turn.mounts 1 "preparations of the horse in $($turn.step)"; $k = $turn.round - $his[0].round; if ([Math]::Abs((Ms $turn.time) - (Ms $his[0].time) - 6000 * $k) -gt 5 -or $k -ne [array]::IndexOf($his, $turn)) { throw "His turn in $($turn.step) is not a round after the last." }
        # Four whole rounds, and of the fifth his turn alone.
        $of = @($rounds | Where-Object { $_.round -eq $turn.round } | ForEach-Object { $_.unit }); $whole = $turn -ne $his[-1]
        if ((-not $whole -and ($of -join ',') -cne 'rider') -or ($whole -and (($of[0..1] -join ',') -cne 'rider,t-one' -or (@($of | Sort-Object) -join ',') -cne ($own -join ',')))) { throw "The turns of round $($turn.round) were $($of -join ',')." }
        for ($i = 1; $i -lt $of.Count; $i++) { if ($rolled[$of[$i]] -gt $rolled[$of[$i - 1]]) { throw "$($of[$i]) came after $($of[$i - 1]) against their initiative." } }
    }
    $last = 0; foreach ($turn in $rounds) { if ($turn.round -lt $last -or $turn.round -lt $his[0].round -or $turn.round -gt $his[-1].round) { throw "The turn of $($turn.unit) in round $($turn.round) is out of its place." }; $last = $turn.round }
}
Case 'C05B-3 with the toggle off an attack on his horse stays on it, with 2 more armor class, and his next turn has its swift action' {
    $s = Stays 'strike-off' 'riderMount'; During $s.attack (Turn 'one-one' 't-one') 'strike-off'; Unpaid 'strike-off' $s; [void](Turn 'rider-two' 'rider'); Starts 'rider-two' '0/0/0'
    if ((On 'redirect-on' -Before) -or (Get-KmcPlanRow $Run 'redirect-on').result.was -ne $false) { throw 'The toggle was not off at first.' }; Assert-KmcPlanToggleFree $Run 'redirect-on'
}
Case 'C05B-3 with it on he takes the attack on his horse in the enemy''s turn, and only owes for it' { [void](Borrowed 'strike-on' (Turn 'one-two' 't-one')) }
Case 'C05B-3 the next attack in the same round, an attack of opportunity, stays on the horse while he owes' {
    $it = Borrowed 'strike-on' (Turn 'one-two' 't-one'); $in = Turn 'main-two' 'main'; Assert-KmcPlanEqual $in.round (Turn 'one-two' 't-one').round 'the round of strike-next'; $s = Stays 'strike-next' 'riderMount' -Opportunity; During $s.attack $in 'strike-next'; Reacted 'strike-next'
    foreach ($at in $true,$false) { if (-not (On 'strike-next' -Before:$at)) { throw 'The toggle did not stay on.' }; Assert-KmcPlanEqual (Held 'strike-next' -Before:$at) "$owed/$($it.paid.instance)" 'his debt at strike-next' }; Unpaid 'strike-next' $s
}
Case 'C05B-3 his next turn starts without its swift action, once, and the turn after it has it again' {
    Pays (Borrowed 'strike-on' (Turn 'one-two' 't-one')).paid 'rider-three'; [void](Turn 'rider-four' 'rider'); Starts 'rider-four' '0/0/0'
}
Case 'C05B-3 owing nothing he takes the same attack of opportunity in the same place of the round, and pays for it in his next turn' {
    $it = Borrowed 'strike-again' (Turn 'main-four' 'main') -Opportunity; Reacted 'strike-again'; Pays $it.paid 'rider-five'
    Assert-KmcPlanEqual @($Run.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -cmatch $uses }).Count 2 'immediate actions paid in the whole fight'
}
