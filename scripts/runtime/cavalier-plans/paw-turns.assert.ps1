param($Run)
# Sprint 06B, Danger Ward and its immediate action in turn-based combat (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md).
$owed = 'MountedCombatOwedBuff'
function Owes($State) { return @(Get-KmcPlanBuffs $State $owed).Count }
# A save in the turn of the hostile that cast the spell, never in the recipient's own.
function InTurnOf($Ward, [string]$Foe) { Assert-KmcPlanEqual (@(Get-KmcPlanField $Ward.save 'turn')[1]) $Foe 'the turn of the save' }
# The start of a unit's next turn after a reroll: the debt goes there, once, for the swift action of that turn.
function Paid([string]$Step, [string]$Unit, $Given) {
    $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $Given.instance }); if ($gone.Count -ne 1 -or $gone[0].step -cne $Step -or $gone[0].unit -cne $Unit -or (@(Get-KmcPlanField $gone[0] 'turn')[1]) -cne $Unit) { throw "The debt of $Unit was not paid at the start of its turn in $Step." }
    $state = Get-KmcPlanState $Run $Step $Unit; Assert-KmcPlanEqual (Owes $state) 0 "$Step debts"; Assert-KmcPlanEqual $state.actions[2] 6 "$Step swift action"; Assert-KmcPlanEqual $state.actions[0] 0 "$Step standard action"; Assert-KmcPlanEqual $state.actions[1] 0 "$Step move action"
}
Case 'C06B-2 in turn-based combat each ward costs the standard action of his turn and reaches him and the ally for ten rounds' {
    foreach ($save in 'Fortitude','Will','Reflex') { $step = 'ward-' + $save.ToLowerInvariant(); $given = @(Assert-KmcPlanWardCast $Run $step $save @('rider','main')); Assert-KmcPlanEqual (@(Get-KmcPlanField $given[0] 'turn')[1]) 'rider' "the turn of $step" }
}
Case 'C06B-2 in a hostile''s turn each ward rerolls the first failed save of its kind once at 4 more, for him and for an ally' {
    foreach ($row in @('flare-main','main','Fortitude','t-one'), @('litany-main','main','Will','t-one'), @('chains-main','main','Reflex','t-one'), @('flare-rider','rider','Fortitude','t-two'), @('chains-rider','rider','Reflex','t-two'), @('litany-rider','rider','Will','t-one')) {
        $s = Get-KmcPlanWard $Run $row[0] $row[1] $row[2] $row[3] 2; InTurnOf $s $row[3]; Assert-KmcPlanEqual $s.save.passed $true "$($row[0]) outcome" }
}
Case 'C06B-3 the immediate action is owed at once, and while it is owed a second failed save is not answered' {
    $first = Get-KmcPlanWard $Run 'flare-main' 'main' 'Fortitude' 't-one' 2; $s = Get-KmcPlanWard $Run 'litany-owed' 'main' 'Will' 't-two' 1; InTurnOf $s 't-two'; Assert-KmcPlanEqual $s.agreed $true 'his reaction'
    Assert-KmcPlanEqual @($s.before.buffs | Where-Object { $_.instance -eq $first.paid.instance -and $null -eq $_.seconds }).Count 1 'the debt of the first reroll'; Assert-KmcPlanEqual (@(Get-KmcPlanField $s.save 'turn')[0]) (@(Get-KmcPlanField $first.save 'turn')[0]) 'the round of the second save'
}
Case 'C06B-3 the debt is paid with the swift action of the next turn, once, and the next ward can answer after it' {
    foreach ($row in @('flare-main','main','Fortitude','t-one','main-three'), @('litany-main','main','Will','t-one','main-four'), @('chains-main','main','Reflex','t-one','main-five'), @('flare-rider','rider','Fortitude','t-two','rider-four'), @('chains-rider','rider','Reflex','t-two','rider-five'), @('litany-rider','rider','Will','t-one','rider-six')) { Paid $row[4] $row[1] (Get-KmcPlanWard $Run $row[0] $row[1] $row[2] $row[3] 2).paid }
    Assert-KmcPlanEqual @($Run.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -clike "${owed}:*" }).Count 6 'debts in the whole run'
}
Case 'C06B-3 on a turn after a round without a reroll the swift action is free' { foreach ($row in @('main-six','main'), @('rider-three','rider')) { $state = Get-KmcPlanState $Run $row[0] $row[1]; Assert-KmcPlanEqual (Owes $state) 0 "$($row[0]) debts"; Assert-KmcPlanEqual $state.actions[2] 0 "$($row[0]) swift action" } }
