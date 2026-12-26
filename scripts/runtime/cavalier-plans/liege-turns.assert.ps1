param($Run)
# Shield of the Liege in turn-based combat: the redirect on an enemy's turn borrows the swift action of his next turn (NATIVE-PLAN-ENGINE.md).
. (Join-Path $PSScriptRoot 'LiegeRedirect.ps1') $Run
$owed = 'MountedCombatOwedBuff'
function Turn($Event) { $turn = @(Get-KmcPlanField $Event 'turn'); if ($turn.Count -ne 3) { throw "Event $($Event.n) was not in turn-based combat." }; return $turn }
function Held([string]$Step, [switch]$Before) { return (@(Uses (Get-KmcPlanState $Run $Step 'rider' -Before:$Before)) | ForEach-Object { '{0}/{1}' -f ([string]$_.buff).Split(':')[0], $_.instance }) -join ',' }
# Neither he nor his horse pays anything at the blow itself.
function Unpaid([string]$Step) { foreach ($unit in 'rider','riderMount') { Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run $Step $unit)) (Actions (Get-KmcPlanState $Run $Step $unit -Before)) "$Step actions of $unit" } }
function Borrowed {
    $it = Taken 'strike-on' 'riderMount' $owed; if ($null -ne $it.paid.seconds) { throw 'The debt has an end of its own.' }; Assert-KmcPlanEqual (Turn $it.strike.attack)[1] 't-one' 'the turn of strike-on'
    Unpaid 'strike-on'; Assert-KmcPlanEqual (Held 'strike-on') "$owed/$($it.paid.instance)" 'his debt after strike-on'; return $it
}
# The start of a turn of his: his own actions and the horse's, and no use of an immediate action left.
function Starts([string]$Step, [string]$Actions) {
    Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run $Step 'rider')) $Actions "$Step actions"; Assert-KmcPlanEqual (Actions (Get-KmcPlanState $Run $Step 'riderMount')) '0/0/0' "$Step actions of the horse"; Assert-KmcPlanEqual (Held $Step) '' "$Step immediate actions"
}
Case 'C05B-3 turn-based, with the toggle off an attack on his horse stays on it, with 2 more armor class, and his next turn has its swift action' {
    $s = Stays 'strike-off' 'riderMount'; Assert-KmcPlanEqual (Turn $s.attack)[1] 't-one' 'the turn of strike-off'; Unpaid 'strike-off'; Starts 'rider-two' '0/0/0'
    if ((On 'redirect-on' -Before) -or (Get-KmcPlanRow $Run 'redirect-on').result.was -ne $false) { throw 'The toggle was not off at first.' }; Assert-KmcPlanToggleFree $Run 'redirect-on'
}
Case 'C05B-3 with it on he takes the attack on his horse in the enemy''s turn, and only owes for it' { [void](Borrowed) }
Case 'C05B-3 the next attack in the same round stays on the horse while he owes' {
    $it = Borrowed; $s = Stays 'strike-next' 'riderMount' -Opportunity; Assert-KmcPlanEqual (Turn $s.attack)[0] (Turn $it.strike.attack)[0] 'the round of strike-next'; Assert-KmcPlanEqual (Turn $s.attack)[1] 'main' 'the turn of strike-next'
    if (-not (On 'strike-next')) { throw 'The toggle did not stay on.' }; Unpaid 'strike-next'; foreach ($at in $true,$false) { Assert-KmcPlanEqual (Held 'strike-next' -Before:$at) "$owed/$($it.paid.instance)" 'his debt at strike-next' }
}
Case 'C05B-3 his next turn starts without its swift action, once, and the turn after it has it again' {
    $it = Borrowed; $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $it.paid.instance }); if ($gone.Count -ne 1 -or $gone[0].step -cne 'rider-three' -or (Turn $gone[0])[1] -cne 'rider') { throw 'The debt was not paid at the start of his next turn.' }
    $turns = @(Get-KmcPlanTurns $Run | Where-Object { $_.unit -ceq 'rider' -and $_.n -gt $it.strike.attack.n } | ForEach-Object { '{0}+{1}' -f $_.step, ([int](Turn $_)[0] - [int](Turn $it.strike.attack)[0]) }) -join ','; Assert-KmcPlanEqual $turns 'rider-three+1,rider-four+2' 'his turns after the redirect'
    Starts 'rider-three' '0/0/6'; Starts 'rider-four' '0/0/0'; Assert-KmcPlanEqual @($Run.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -cmatch $uses }).Count 1 'immediate actions paid in the whole fight'
}
