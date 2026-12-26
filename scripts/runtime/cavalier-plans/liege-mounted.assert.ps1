param($Run)
# Shield of the Liege from the saddle, the redirected attack in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md).
. (Join-Path $PSScriptRoot 'LiegeRedirect.ps1') $Run
# Within so many meters of the horse's footprint, and not within them of the rider's own: only a measure taken from the horse finds it there.
function ByHorse($Strike, [string]$Unit, [double]$Meters, [string]$What) {
    foreach ($from in 'riderMount','rider') { $gap = Gap $Strike $from $Unit; if ((Within $gap $Meters $What) -ne ($from -ceq 'riderMount')) { throw "$What was $([Math]::Round($gap, 3)) m from the footprint of $from, with $Meters m asked of the horse alone." } }
}
# The three actions of both at the blow and in the states after it: all free, but for the swift action he paid, which runs off with the clock.
function Costs($Strike, [string]$What, $After, [double]$Swift) {
    $at = $Strike.attack.standing; if ([double]$at.rider[2] -ne 0 -or [double]$at.rider[3] -ne 0 -or [Math]::Abs((Ms $at.rider[4]) - (Ms $Swift)) -gt 50) { throw "At the blow of $What his actions were $(@(@($at.rider)[2..4] | ForEach-Object { [double]$_ }) -join '/')." }
    if ([double]$at.riderMount[2] -ne 0 -or [double]$at.riderMount[3] -ne 0 -or [double]$at.riderMount[4] -ne 0) { throw "At the blow of $What the actions of the horse were $(@(@($at.riderMount)[2..4] | ForEach-Object { [double]$_ }) -join '/')." }
    foreach ($state in $After) {
        $due = if ($state.unit -ceq 'rider') { [Math]::Max(0, (Ms $Swift) - (Ms $state.t) + (Ms $Strike.attack.t)) } else { 0 }
        if ([double]$state.actions[0] -ne 0 -or [double]$state.actions[1] -ne 0 -or [Math]::Abs((Ms $state.actions[2]) - $due) -gt 100) { throw "After $What the actions of $($state.unit) were $(Actions $state), with $($due / 1000) s of the swift one due." }
    }
}
function Both([string]$Step, [switch]$Before) { return @(foreach ($unit in 'rider','riderMount') { Get-KmcPlanState $Run $Step $unit -Before:$Before }) }
# Paid at once in real time: his swift action for a round, no other action of his and none of the horse's, at the blow, after it and halfway.
function PaidNow([string]$Step, [string]$Ally, [string]$Half) {
    $it = Taken $Step $Ally 'MountedCombatWindowBuff'; Assert-KmcPlanGiven $it.paid 6 "The immediate action of $Step"; foreach ($state in Both $Step -Before) { Assert-KmcPlanEqual (Actions $state) '0/0/0' "$Step actions of $($state.unit) before" }
    Costs $it.strike $Step (Both $Step) 6; $mid = Both $Half; $spent = (Ms $mid[0].t) - (Ms $it.strike.attack.t); if ($spent -lt 2500 -or $spent -gt 4300) { throw "$Half was seen $($spent / 1000) s after the blow of $Step." }
    Costs $it.strike "$Step at $Half" $mid 6; Assert-KmcPlanEqual ((@(Uses $mid[0]) | ForEach-Object { $_.instance }) -join ',') ([string]$it.paid.instance) "his immediate action at $Half"; return $it
}
Case 'C05B-3 riding, with the toggle off an attack on his horse stays on it, with 2 more armor class, and costs nothing' {
    if ((On 'redirect-on' -Before) -or (Get-KmcPlanRow $Run 'redirect-on').result.was -ne $false) { throw 'The toggle was not off at first.' }; Costs (Stays 'horse-off' 'riderMount') 'horse-off' (Both 'horse-off') 0; Assert-KmcPlanToggleFree $Run 'redirect-on'
}
Case 'C05B-3 with it on he takes an attack on his own horse, from a foe whom only the horse''s footprint brings within his reach' {
    $it = PaidNow 'horse-on' 'riderMount' 'seen-half'; ByHorse $it.strike 't-one' $reach 'The foe'
}
Case 'C05B-3 with it off again an attack on an ally beside the horse stays on him, with 2 more armor class, and costs nothing' {
    Assert-KmcPlanToggleFree $Run 'redirect-off'; if (On 'redirect-off') { throw 'The toggle did not go off.' }; $s = Stays 'ally-off' 'owner'; ByHorse $s 'owner' $beside 'The ally'; Costs $s 'ally-off' (Both 'redirect-again' -Before) 0
}
Case 'C05B-3 with it on he takes an attack on that ally, who is adjacent to the horse alone' {
    Assert-KmcPlanToggleFree $Run 'redirect-again'; $it = PaidNow 'ally-on' 'owner' 'seen-late'; ByHorse $it.strike 'owner' $beside 'The ally'
}
Case 'C05B-3 the fight cost two immediate actions, and a round after the last nothing is left of either' {
    $all = @($Run.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -cmatch $uses }); Assert-KmcPlanEqual $all.Count 2 'immediate actions paid in the whole fight'
    foreach ($one in $all) { $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $one.instance }); if ($gone.Count -ne 1) { throw 'An immediate action did not end once.' }
        # The clock's rounding before its end, a native tick or two after it.
        $late = (Ms $gone[0].t) - (Ms $one.end); if ($late -lt -5 -or $late -gt 300 -or $gone[0].seconds -ne 0) { throw "An immediate action ended $($late / 1000) s after its round, with $($gone[0].seconds) s left." } }
    foreach ($unit in 'rider','riderMount') { $state = Get-KmcPlanState $Run 'seen-end' $unit; Assert-KmcPlanEqual (Actions $state) '0/0/0' "$unit actions at the end"; Assert-KmcPlanEqual @(Uses $state).Count 0 "$unit immediate actions at the end" }
}
