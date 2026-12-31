param($Run)
# Dot-sourced by the readers of liege-mounted and liege-turns: one blow of t-one at an ally of the riding Lion, who is his own horse or a man beside it.
# The generic reader has already held each attack to one target from its roll to its damage, and the attacker's command to the ally.
$liege = 'CavalierLionLiegeFeature'; $toggle = 'CavalierLionLiegeRedirectToggle'; $uses = '^MountedCombat(Owed|Window|Spent)Buff:'
function Paid([string]$Step) { return @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -cmatch $uses }) }
function Uses($State) { return @($State.buffs | Where-Object { [string]$_.buff -cmatch $uses }) }
function Actions($State) { return (@($State.actions)[0..2] | ForEach-Object { [double]$_ }) -join '/' }
function On([string]$Step, [switch]$Before) { return @((Get-KmcPlanState $Run $Step 'rider' -Before:$Before).toggles | Where-Object { [string]$_ -clike "${toggle}:*" }).Count -eq 1 }
# A recorded time in whole milliseconds, as it was written: a difference of doubles can pass a limit that it only reaches.
function Ms($Seconds) { return [long][Math]::Round(1000 * [double]$Seconds) }
function Hp([string]$Step, [string]$Unit) { return [int](Get-KmcPlanState $Run $Step $Unit -Before).hp - [int](Get-KmcPlanState $Run $Step $Unit).hp }
# The space between the native footprints of two units at the blow, and whether it lies within so many meters: a weapon's reach ends before them, adjacency
# holds at them. A recorded place is rounded, so one on the edge proves neither.
function Gap($Strike, [string]$From, [string]$Unit) { $a = $Strike.attack.standing.$From; $b = $Strike.attack.standing.$Unit; return [Math]::Sqrt([Math]::Pow([double]$a[0] - [double]$b[0], 2) + [Math]::Pow([double]$a[1] - [double]$b[1], 2)) - [double]$Run.units.$From.body - [double]$Run.units.$Unit.body }
$reach = 0.6096; $beside = 1.5
function Within([double]$Gap, [double]$Meters, [string]$What) { if ([Math]::Abs($Gap - $Meters) -lt 0.005) { throw "$What stands on the edge of $Meters m." }; if ($Meters -eq $beside) { return $Gap -le $Meters }; return $Gap -lt $Meters }
# At every blow, those that stay too, the attacker is within the Lion's reach from his horse: so it was not the distance that decided.
function InReach($Strike, [string]$Step) { $gap = Gap $Strike 'riderMount' 't-one'; if (-not (Within $gap $reach "The foe of $Step")) { throw "The foe of $Step was $([Math]::Round($gap, 3)) m from the horse, out of the Lion's reach." } }
function Riding { if ($null -eq (Get-KmcPlanRow $Run 'mount').result.pair) { throw 'The Lion was not riding.' } }
# It stays on the ally: his own armor class and the Lion's 2, and nothing of the Lion's actions.
function Stays([string]$Step, [string]$Ally, [switch]$Opportunity) {
    Riding; $s = Get-KmcPlanStrike $Run $Step -By 't-one' -To $Ally -Charge $false -Opportunity:$Opportunity
    InReach $s $Step; Assert-KmcPlanEqual $s.roll.flatFooted $false "$Step flat-footed"; Assert-KmcPlanEqual ([int]$s.roll.ac - [int](Get-KmcPlanState $Run $Step $Ally -Before).stats.AC) 2 "$Step armor class over the ally's own"
    $shown = @($s.roll.acSources | Where-Object { [string]$_.s -clike "${liege}:*" }); if ($shown.Count -ne 1 -or $shown[0].v -ne 2) { throw "$Step does not show the Lion's shield of 2 once." }
    Assert-KmcPlanEqual @(Paid $Step).Count 0 "$Step immediate actions paid"; return $s
}
# The Lion takes it: a hit against his own armor class that costs him alone hit points, paid once by him before the roll.
function Taken([string]$Step, [string]$Ally, [string]$Buff, [switch]$Opportunity) {
    Riding; if (-not (On $Step -Before)) { throw "The toggle was off in $Step." }; if (-not (On $Step)) { throw "The toggle did not stay on in $Step." }
    $s = Get-KmcPlanStrike $Run $Step -By 't-one' -To 'rider' -Charge $false -Opportunity:$Opportunity; InReach $s $Step; Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"
    Assert-KmcPlanEqual $s.roll.ac ([int](Get-KmcPlanState $Run $Step 'rider' -Before).stats.AC) "$Step armor class of the Lion"
    if ((Hp $Step 'rider') -le 0) { throw "The Lion lost no hit points in $Step." }; Assert-KmcPlanEqual (Hp $Step $Ally) 0 "$Step hit points lost by the ally"
    # On foot his horse stands apart, and the steps hold no state of it.
    if (@($Run.plan.steps | Where-Object { $_.do -ceq 'mount' }).Count) { Assert-KmcPlanEqual (Hp $Step 'riderMount') 0 "$Step hit points lost by the horse" }
    $paid = @(Paid $Step); Assert-KmcPlanEqual $paid.Count 1 "$Step immediate actions paid"
    if ($paid[0].unit -cne 'rider' -or [string]$paid[0].buff -cnotlike "${Buff}:*") { throw "$Step was paid by $($paid[0].unit) with $($paid[0].buff)." }
    Assert-KmcPlanEqual ([double]$paid[0].t) ([double]$s.attack.t) "$Step moment of the payment"; Assert-KmcPlanTrue ($paid[0].n -lt $s.weapon.n) "$Step was paid after its attack had begun."
    return [pscustomobject]@{ strike = $s; paid = $paid[0] }
}
