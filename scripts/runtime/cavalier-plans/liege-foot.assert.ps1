param($Run)
# Shield of the Liege on foot in turn-based combat, in the enemy's turn and in the Lion's own (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The helpers
# are those of liege-mounted and liege-turns; here the Lion stands on his own feet, so reach and adjacency are measured from himself.
. (Join-Path $PSScriptRoot 'LiegeRedirect.ps1') $Run
$owed = 'MountedCombatOwedBuff'
function Riding { if (@($Run.plan.steps | Where-Object { $_.do -ceq 'mount' }).Count) { throw 'The Lion was riding.' } }
function InReach($Strike, [string]$Step) {
    $gap = Gap $Strike 'rider' 't-one'; if (-not (Within $gap $reach "The foe of $Step")) { throw "The foe of $Step was $([Math]::Round($gap, 3)) m from the Lion, out of his reach." }
    $side = Gap $Strike 'rider' 'owner'; if (-not (Within $side $beside "The ally of $Step")) { throw "The ally of $Step was $([Math]::Round($side, 3)) m from the Lion, not beside him." }
}
# Whose turn it was, in which round.
function Turn($Event) { $turn = @(Get-KmcPlanField $Event 'turn'); if ($turn.Count -ne 3) { return 'none' }; return [string]$turn[1] }
function Round($Event) { return [int]@(Get-KmcPlanField $Event 'turn')[0] }
function Held([string]$Step, [switch]$Before) { return @(Uses (Get-KmcPlanState $Run $Step 'rider' -Before:$Before)).Count }
function Reacted([string]$Step) { Assert-KmcPlanEqual (Get-KmcPlanRow $Run $Step).result.reactions 1 "$Step reactions before"; Assert-KmcPlanEqual (Get-KmcPlanState $Run $Step 't-one').actions[3] 0 "$Step reactions after" }
# What he has left at the blow itself and after it: after the step, or in the look taken right after a step that he has no part in.
function Left([string]$Step, $Strike, [string]$Actions, [string]$After = $Step) {
    Assert-KmcPlanEqual ((@($Strike.attack.standing.rider)[2..4] | ForEach-Object { [double]$_ }) -join '/') $Actions "$Step actions of the Lion at the blow"
    Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run $After 'rider')) $Actions "$Step actions of the Lion"
}
# Taken in his own turn. There the immediate action is that turn's swift action: spent at once, with no debt and no mark.
function Own {
    Riding; if (-not (On 'strike-own' -Before)) { throw 'The toggle was off in strike-own.' }; if (-not (On 'strike-own')) { throw 'The toggle did not stay on in strike-own.' }
    $s = Get-KmcPlanStrike $Run 'strike-own' -By 't-one' -To 'rider' -Charge $false -Opportunity; InReach $s 'strike-own'; Assert-KmcPlanEqual (Turn $s.attack) 'rider' 'the turn of strike-own'
    Assert-KmcPlanEqual $s.roll.hit $true 'strike-own hit'; Assert-KmcPlanEqual $s.roll.ac ([int](Get-KmcPlanState $Run 'strike-own' 'rider' -Before).stats.AC) 'strike-own armor class of the Lion'
    if ((Hp 'strike-own' 'rider') -le 0) { throw 'The Lion lost no hit points in strike-own.' }; Assert-KmcPlanEqual (Hp 'strike-own' 'owner') 0 'strike-own hit points lost by the ally'
    Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run 'strike-own' 'rider' -Before)) '0/0/0' 'strike-own actions of the Lion before'; Left 'strike-own' $s '0/0/6'
    Assert-KmcPlanEqual @(Paid 'strike-own').Count 0 'strike-own marks of an immediate action'; Assert-KmcPlanEqual (Held 'strike-own') 0 'strike-own debts'; Reacted 'strike-own'; return $s
}
function Borrowed {
    $it = Taken 'strike-foot' 'owner' $owed; if ($null -ne $it.paid.seconds) { throw 'The debt has an end of its own.' }; InReach $it.strike 'strike-foot'
    foreach ($event in $it.strike.attack, $it.paid) { Assert-KmcPlanEqual (Turn $event) 't-one' 'the turn of strike-foot' }
    Left 'strike-foot' $it.strike (Actions (Get-KmcPlanState $Run 'strike-foot' 'rider' -Before)); Assert-KmcPlanEqual (Held 'strike-foot') 1 'debts after strike-foot'; return $it
}
Case 'KI09A4 in his own turn he takes an attack on the ally beside him, on foot, for the swift action of that turn' {
    if ((On 'redirect-on' -Before) -or (Get-KmcPlanRow $Run 'redirect-on').result.was -ne $false) { throw 'The toggle was not off at first.' }; Assert-KmcPlanToggleFree $Run 'redirect-on'; [void](Own)
}
Case 'KI09A4 in the enemy''s turn he takes the next attack on the same ally and only owes for it' {
    $first = Own; $it = Borrowed; Assert-KmcPlanEqual (Round $it.strike.attack) (Round $first.attack) 'the round of strike-foot'
}
Case 'KI09A4 his next turn starts without its swift action; an attack in it stays on the ally, and nothing is paid or owed' {
    $debt = (Borrowed).paid; $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $debt.instance }); $s = Stays 'strike-broke' 'owner' -Opportunity
    if ($gone.Count -ne 1 -or (Turn $gone[0]) -cne 'rider' -or (Round $gone[0]) -ne (Round $debt) + 1 -or $gone[0].n -ge $s.weapon.n) { throw 'The debt was not paid at the start of his next turn.' }
    Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run 'rider-two' 'rider')) '0/0/6' 'rider-two actions'; Assert-KmcPlanEqual (Turn $s.attack) 'rider' 'the turn of strike-broke'; Assert-KmcPlanEqual (Round $s.attack) (Round $gone[0]) 'the round of strike-broke'
    foreach ($at in 'rider-two','seen-broke') { if (-not (On $at)) { throw 'The toggle did not stay on in strike-broke.' }; Assert-KmcPlanEqual (Held $at) 0 'debts at strike-broke' }
    Left 'strike-broke' $s '0/0/6' 'seen-broke'; Reacted 'strike-broke'
}
Case 'KI09A4 the turn after that has its swift action, and the fight cost one debt' {
    Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run 'rider-three' 'rider')) '0/0/0' 'rider-three actions'; Assert-KmcPlanEqual (Held 'rider-three') 0 'debts at rider-three'
    Assert-KmcPlanEqual @($Run.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -cmatch $uses }).Count 1 'debts of the whole fight'
}
