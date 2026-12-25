param($Run)
# Shield of the Liege, the redirected attack (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The generic reader has already held each attack to one
# target from its roll to its damage: the taker's where the plan names one, while the attacker's command keeps its own.
$liege = 'CavalierLionLiegeFeature'; $toggle = 'CavalierLionLiegeRedirectToggle'
function Paid([string]$Step) { return @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -cmatch '^MountedCombat(Owed|Window|Spent)Buff:' }) }
function On([string]$Step, [switch]$Before) { return @((Get-KmcPlanState $Run $Step 'rider' -Before:$Before).toggles | Where-Object { [string]$_ -clike "${toggle}:*" }).Count -eq 1 }
# An attack that stays on the ally: his own armor class and the Lion's 2, and nothing of the Lion's actions.
function Stays([string]$Step, [switch]$Opportunity) {
    $s = Get-KmcPlanStrike $Run $Step -By 't-one' -To 'owner' -Charge $false -Opportunity:$Opportunity; $own = [int](Get-KmcPlanState $Run $Step 'owner' -Before).stats.AC
    Assert-KmcPlanEqual $s.roll.flatFooted $false "$Step flat-footed"; Assert-KmcPlanEqual ([int]$s.roll.ac - $own) 2 "$Step armor class over the ally's own"
    $shown = @($s.roll.acSources | Where-Object { [string]$_.s -clike "${liege}:*" }); if ($shown.Count -ne 1 -or $shown[0].v -ne 2) { throw "$Step does not show the Lion's shield of 2 once." }
    Assert-KmcPlanEqual @(Paid $Step).Count 0 "$Step immediate actions paid"; return $s
}
# An attack the Lion takes: against his own armor class, a hit, his hit points alone, and one immediate action in the moment before the roll.
function Taken([string]$Step, [switch]$Opportunity) {
    if (-not (On $Step -Before)) { throw "The toggle was off in $Step." }; if (-not (On $Step)) { throw "The toggle did not stay on in $Step." }
    $s = Get-KmcPlanStrike $Run $Step -By 't-one' -To 'rider' -Charge $false -Opportunity:$Opportunity; $before = Get-KmcPlanState $Run $Step 'rider' -Before; $after = Get-KmcPlanState $Run $Step 'rider'
    Assert-KmcPlanEqual $s.roll.ac ([int]$before.stats.AC) "$Step armor class of the Lion"; Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"
    Assert-KmcPlanTrue ([int]$after.hp -lt [int]$before.hp) "The Lion lost no hit points in $Step."
    Assert-KmcPlanEqual (Get-KmcPlanState $Run $Step 'owner').hp ([int](Get-KmcPlanState $Run $Step 'owner' -Before).hp) "$Step hit points of the ally"
    $paid = @(Paid $Step); Assert-KmcPlanEqual $paid.Count 1 "$Step immediate actions paid"
    if ($paid[0].unit -cne 'rider' -or [string]$paid[0].buff -cnotlike 'MountedCombatWindowBuff:*') { throw "$Step was paid by $($paid[0].unit) with $($paid[0].buff)." }
    Assert-KmcPlanGiven $paid[0] 6 "The immediate action of $Step"; Assert-KmcPlanEqual ([double]$paid[0].t) ([double]$s.attack.t) "$Step moment of the payment"
    Assert-KmcPlanTrue ($paid[0].n -lt $s.weapon.n) "$Step was paid after its attack had begun."
    Assert-KmcPlanEqual $before.actions[2] 0 "$Step swift action before"; $had = @($s.attack.standing.rider); if ([Math]::Abs([double]$had[4] - 6) -gt 0.05) { throw "$Step cost a swift action of $($had[4]) s." }
    foreach ($i in 0,1) { if ([double]$had[$i + 2] -gt [double]$before.actions[$i]) { throw "$Step cost more than the immediate action." } }
    $due = [Math]::Max(0.0, 6 - ([double]$after.t - [double]$s.attack.t)); if ([Math]::Abs([double]$after.actions[2] - $due) -gt 0.3) { throw "$Step left a swift action of $($after.actions[2]) s, not $([Math]::Round($due, 2))." }
    return $s
}
Case 'C05B-3 with the toggle off the attack stays on the ally, who has 2 more armor class, and the Lion pays nothing' {
    if ((On 'redirect-on' -Before) -or (Get-KmcPlanRow $Run 'redirect-on').result.was -ne $false) { throw 'The toggle was not off at first.' }; [void](Stays 'strike-off'); Assert-KmcPlanToggleFree $Run 'redirect-on'
}
Case 'C05B-3 with it on the next attack is made against the Lion and hurts him alone, for one immediate action' { [void](Taken 'strike-on') }
Case 'C05B-3 the next attack in the same round stays on the ally, and nothing more is paid' {
    $first = Taken 'strike-on'; $s = Stays 'strike-next' -Opportunity
    $gap = [double]$s.attack.t - [double]$first.attack.t; if ($gap -lt 0 -or $gap -ge 6) { throw "The two attacks are $gap s apart." }
    # What is left of the one payment: neither his action back nor a second one taken without its buff.
    $left = [double]@($s.attack.standing.rider)[4]; if ([Math]::Abs($left - (6 - $gap)) -gt 0.3) { throw "The Lion had a swift action of $left s at the second attack, not $([Math]::Round(6 - $gap, 2))." }
}
Case 'C05B-3 an attack of opportunity a round later is taken the same way, and the fight cost two immediate actions' {
    [void](Taken 'strike-reaction' -Opportunity); $all = @($Run.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -cmatch '^MountedCombat(Owed|Window|Spent)Buff:' }); Assert-KmcPlanEqual $all.Count 2 'immediate actions paid in the whole fight'
}
