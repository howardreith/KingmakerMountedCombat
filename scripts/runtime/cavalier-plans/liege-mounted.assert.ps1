param($Run)
# Shield of the Liege from the saddle, the redirected attack in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md).
. (Join-Path $PSScriptRoot 'LiegeRedirect.ps1') $Run
# Space between two units at the blow, and their native footprints together.
function Apart($Strike, [string]$One, [string]$Other) { $a = $Strike.attack.standing.$One; $b = $Strike.attack.standing.$Other; return [Math]::Sqrt([Math]::Pow([double]$a[0] - [double]$b[0], 2) + [Math]::Pow([double]$a[1] - [double]$b[1], 2)) }
function Bodies([string]$One, [string]$Other) { return [double]$Run.units.$One.body + [double]$Run.units.$Other.body }
# Within so many meters of the horse's footprint, and not within them of the rider's own: only a measure taken from the horse finds it there.
function ByHorse($Strike, [string]$Unit, [double]$Meters, [string]$What) {
    foreach ($from in 'riderMount','rider') { $gap = (Apart $Strike $from $Unit) - (Bodies $from $Unit); if (($gap -lt $Meters) -ne ($from -ceq 'riderMount')) { throw "$What was $([Math]::Round($gap, 3)) m from the footprint of $from, with $Meters m asked of the horse alone." } }
}
# Paid at once in real time: his swift action for a round, no other action of his and none of the horse's.
function PaidNow([string]$Step, [string]$Ally) {
    $it = Taken $Step $Ally 'MountedCombatWindowBuff'; Assert-KmcPlanGiven $it.paid 6 "The immediate action of $Step"; $had = @($it.strike.attack.standing.rider); $after = Get-KmcPlanState $Run $Step 'rider'
    foreach ($unit in 'rider','riderMount') { Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run $Step $unit -Before)) '0/0/0' "$Step actions of $unit before" }
    if ([Math]::Abs([double]$had[4] - 6) -gt 0.05) { throw "$Step cost a swift action of $($had[4]) s." }; if ([double]$had[2] -ne 0 -or [double]$had[3] -ne 0) { throw "$Step cost more than the immediate action." }
    $due = [Math]::Max(0.0, 6 - ([double]$after.t - [double]$it.strike.attack.t)); if ([Math]::Abs([double]$after.actions[2] - $due) -gt 0.3) { throw "$Step left a swift action of $($after.actions[2]) s, not $([Math]::Round($due, 2))." }
    Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run $Step 'riderMount')) '0/0/0' "$Step actions of the horse"; return $it
}
Case 'C05B-3 riding, with the toggle off an attack on his horse stays on it, with 2 more armor class, and costs nothing' {
    if ((On 'redirect-on' -Before) -or (Get-KmcPlanRow $Run 'redirect-on').result.was -ne $false) { throw 'The toggle was not off at first.' }; [void](Stays 'horse-off' 'riderMount'); Assert-KmcPlanToggleFree $Run 'redirect-on'
}
Case 'C05B-3 with it on he takes an attack on his own horse, from a foe whom only the horse''s footprint brings within his reach' {
    $it = PaidNow 'horse-on' 'riderMount'; ByHorse $it.strike 't-one' 0.6096 'The foe'
}
Case 'C05B-3 with it off again an attack on an ally beside the horse stays on him, with 2 more armor class, and costs nothing' {
    Assert-KmcPlanToggleFree $Run 'redirect-off'; if (On 'redirect-off') { throw 'The toggle did not go off.' }; ByHorse (Stays 'ally-off' 'owner') 'owner' 1.5 'The ally'
}
Case 'C05B-3 with it on he takes an attack on that ally, who is adjacent to the horse alone' {
    Assert-KmcPlanToggleFree $Run 'redirect-again'; $it = PaidNow 'ally-on' 'owner'; ByHorse $it.strike 'owner' 1.5 'The ally'
}
Case 'C05B-3 the fight cost two immediate actions, and a round after the last nothing is left of either' {
    $all = @($Run.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -cmatch $uses }); Assert-KmcPlanEqual $all.Count 2 'immediate actions paid in the whole fight'
    foreach ($one in $all) { $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $one.instance }); if ($gone.Count -ne 1 -or [Math]::Abs([double]$gone[0].t - [double]$one.end) -gt 0.3) { throw 'An immediate action did not end with its round.' } }
    foreach ($unit in 'rider','riderMount') { $state = Get-KmcPlanState $Run 'seen-end' $unit; Assert-KmcPlanEqual (Actions $state) '0/0/0' "$unit actions at the end"; Assert-KmcPlanEqual @(Uses $state).Count 0 "$unit immediate actions at the end" }
}
