param($Run)
# Sprint 06B, Danger Ward and its immediate action in turn-based combat (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md).
$owed = 'MountedCombatOwedBuff'
function Owes($State) { return @(Get-KmcPlanBuffs $State $owed).Count }
function Turn($Ward, [int]$Part) { return @(Get-KmcPlanField $Ward.save 'turn')[$Part] }
# One hostile casts in its own turns, so every save falls outside the recipient's turn.
function Saved([string]$Step, [string]$Unit, [string]$Type, [int]$Dice = 2) { $s = Get-KmcPlanWard $Run $Step $Unit $Type 't-one' $Dice; Assert-KmcPlanEqual (Turn $s 1) 't-one' "the turn of the save of $Step"; return $s }
$answers = @('litany-main','main','Will','main-three'), @('litany-rider','rider','Will','rider-four'), @('flare-main','main','Fortitude','main-four'), @('chains-main','main','Reflex','main-five'), @('chains-rider','rider','Reflex','rider-six'), @('flare-rider','rider','Fortitude','rider-seven')
# The start of a unit's next turn after a reroll: the debt goes there, once, for the swift action of that turn.
function Paid([string]$Step, [string]$Unit, $Given) {
    $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $Given.instance }); if ($gone.Count -ne 1 -or $gone[0].step -cne $Step -or $gone[0].unit -cne $Unit -or (@(Get-KmcPlanField $gone[0] 'turn')[1]) -cne $Unit) { throw "The debt of $Unit was not paid at the start of its turn in $Step." }
    $state = Get-KmcPlanState $Run $Step $Unit; Assert-KmcPlanEqual (Owes $state) 0 "$Step debts"; Assert-KmcPlanEqual $state.actions[2] 6 "$Step swift action"; Assert-KmcPlanEqual $state.actions[0] 0 "$Step standard action"; Assert-KmcPlanEqual $state.actions[1] 0 "$Step move action"
}
Case 'C06B-2 in turn-based combat each ward costs the standard action of his turn and reaches him and the ally for ten rounds' {
    foreach ($save in 'Fortitude','Will','Reflex') { $step = 'ward-' + $save.ToLowerInvariant(); $given = @(Assert-KmcPlanWardCast $Run $step $save @('rider','main')); Assert-KmcPlanEqual (@(Get-KmcPlanField $given[0] 'turn')[1]) 'rider' "the turn of $step" }
}
Case 'C06B-2 in a hostile''s turn each ward rerolls the first failed save of its kind once at 4 more, for him and for an ally' { foreach ($row in $answers) { Assert-KmcPlanEqual (Saved $row[0] $row[1] $row[2]).save.passed $true "$($row[0]) outcome" } }
Case 'C06B-3 the immediate action is owed at once, and while it is owed a second failed save is not answered' {
    $first = Saved 'litany-main' 'main' 'Will'; $s = Saved 'flare-owed' 'main' 'Fortitude' 1; Assert-KmcPlanEqual $s.agreed $true 'his reaction'; Assert-KmcPlanEqual @($s.before.buffs | Where-Object { $_.instance -eq $first.paid.instance -and $null -eq $_.seconds }).Count 1 'the debt of the first reroll'
    Assert-KmcPlanEqual (Turn $s 0) (Turn $first 0) 'the round of the second save'; Assert-KmcPlanEqual (Saved 'flare-main' 'main' 'Fortitude').ward $s.ward 'the ward that answered later'
}
Case 'C06B-3 the debt is paid with the swift action of the next turn, once, and the next ward can answer after it' {
    foreach ($row in $answers) { Paid $row[3] $row[1] (Saved $row[0] $row[1] $row[2]).paid }; Assert-KmcPlanEqual @($Run.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -clike "${owed}:*" }).Count 6 'debts in the whole run'
}
Case 'C06B-3 on a turn after a round without a reroll the swift action is free' { foreach ($row in @('main-six','main'), @('rider-five','rider')) { $state = Get-KmcPlanState $Run $row[0] $row[1]; Assert-KmcPlanEqual (Owes $state) 0 "$($row[0]) debts"; Assert-KmcPlanEqual $state.actions[2] 0 "$($row[0]) swift action" } }
