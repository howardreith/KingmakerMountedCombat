param($Run)
# Sprint 05B, Lion's Call and For the King with two Lions (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md).
$call = 'CavalierLionCallBuff'; $king = 'CavalierLionKingBuff'
function Own([string]$Step, [string]$Buff, [string]$Unit) { return @(Get-KmcPlanEvents $Run $Step 'buff+' @{ unit = $Unit } | Where-Object { [string]$_.buff -clike "${Buff}:*" })[0] }
function Spent([string]$Step, [string]$Unit, [int]$Action) {
    $before = (Get-KmcPlanState $Run $Step $Unit -Before).actions; $after = (Get-KmcPlanState $Run $Step $Unit).actions
    if ([double]$before[$Action] -ne 0) { throw "$Unit was not ready for $Step." }
    for ($i = 0; $i -lt 3; $i++) { if (($i -eq $Action) -ne ([double]$after[$i] -gt [double]$before[$i])) { throw "$Step did not cost exactly its own action." } }
}
function Charisma([string]$Step, [string]$Unit) { return [Math]::Max(0, (Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run $Step $Unit -Before) 'Charisma')) }
# One Will save against the caster's fear: this many dice for the save itself, the Charisma of these calls, and no earlier fright in the numbers.
function Courage([string]$Step, [string]$Unit, [int]$Dice, [int[]]$Calls) {
    $save = @(Get-KmcPlanEvents $Run $Step 'save'); if ($save.Count -ne 1 -or $save[0].by -cne $Unit -or $save[0].type -cne 'Will' -or $save[0].caster -cne 't-caster') { throw "$Step is not one Will save of $Unit." }
    # The penalty of a fright belongs to the game's own marker of the condition (ShakenSystemCondition, FrightenedSystemCondition), not to the buff that brought it.
    if (@($save[0].modifiers | Where-Object { [string]$_.s -clike 'Shaken*' -or [string]$_.s -clike 'Frightened*' -or [string]$_.d -ceq 'FearPenalty' }).Count) { throw "$Unit was still shaken in $Step." }
    $own = @($save[0].modifiers | Where-Object { [string]$_.s -clike "${call}:*" }); $held = @($save[0].modifiers | Where-Object { $_.d -ceq 'Competence' })
    if ((@($own | ForEach-Object { [int]$_.v } | Sort-Object) -join ',') -cne (@($Calls | Sort-Object) -join ',') -or $held.Count -ne $own.Count) { throw "The save of $Step does not hold the calls' own bonuses ($($Calls -join ','))." }
    $all = @(Get-KmcPlanEvents $Run $Step 'die' @{ by = $Unit; roll = 'save' }); if ($all.Count -ne $Dice -or @($all | Where-Object { $_.die -ne 20 -or $_.rolls -ne 1 }).Count) { throw "The save of $Step rolled $($all.Count) dice, not $Dice." }
    Assert-KmcPlanEqual @($save[0].d20).Count $(if ($Dice -eq 1) { 1 } else { $Dice + 1 }) "$Step dice kept"; return $save[0]
}
# The better of exactly the two declared dice.
function Better($Save, [string]$What) { Assert-KmcPlanEqual ((@(@($Save.d20)[1..2] | Sort-Object) -join ',')) '3,20' "$What dice"; Assert-KmcPlanEqual (Get-KmcPlanDie $Save.d20) 20 "$What better die"; Assert-KmcPlanEqual $Save.passed $true $What }
function Attack([string]$Step) { return [int](Get-KmcPlanState $Run $Step 'main').stats.AdditionalAttackBonus }
Case 'C05B-1 each Lion''s Call reaches every ally in its range and sight once, and no enemy, for a round per level' {
    Assert-KmcPlanEqual $Run.actors.rider.sheet.level 15 'level'; Assert-KmcPlanEqual $Run.actors.second.sheet.level 3 'the other Lion''s level'
    [void](Assert-KmcPlanReached $Run 'call-first' $call 60 90 @('rider','riderMount','main','owner','second')); [void](Assert-KmcPlanReached $Run 'call-second' $call 60 18 @('second','secondMount','main')); Spent 'call-first' 'rider' 0; Spent 'call-second' 'second' 0
}
Case 'C05B-1 each Lion''s call alone gives his own Charisma and the better of two dice to a save that could frighten' {
    # The same fighter without a call, under the weaker call alone and under the stronger alone.
    $none = Courage 'doom-none' 'main' 1 @(); $second = Courage 'fear-second' 'main' 2 @(2); $first = Courage 'fear-first' 'main' 2 @(4)
    Assert-KmcPlanEqual (Charisma 'call-second' 'second') 2 'the other Lion''s Charisma bonus'; Assert-KmcPlanEqual (Charisma 'call-first' 'rider') 4 'the Lion''s Charisma bonus'
    Assert-KmcPlanEqual ([int]$second.stat - [int]$none.stat) 2 'the other Lion''s bonus to the save'; Assert-KmcPlanEqual ([int]$first.stat - [int]$none.stat) 4 'the Lion''s bonus to the save'; Better $second 'the save under the other Lion''s call'; Better $first 'the save under the Lion''s call'
    foreach ($row in @('fear-second','second'), @('fear-first','rider')) { $held = @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $row[0] 'main' -Before) $call); if ($held.Count -ne 1 -or $held[0].caster -cne $row[1]) { throw "$($row[0]) was not under the call of $($row[1]) alone." } }
    foreach ($step in 'seen-second','seen-after') { Assert-KmcPlanEqual (Attack $step) ((Attack 'seen-none') + 1) "the attack bonus at $step" }
}
Case 'C05B-1 a fear save that cannot frighten gets the bonus and one die' { Assert-KmcPlanEqual (Courage 'doom-main' 'main' 1 @(4)).passed $true 'save' }
Case 'C05B-1 an ally who cannot be frightened rolls one die' { [void](Courage 'fear-immune' 'owner' 1 @(4)); Assert-KmcPlanEqual @((Get-KmcPlanState $Run 'fear-immune' 'owner' -Before).buffs | Where-Object { (Get-KmcPlanGuid $_.buff) -ceq '4e6df8781762e844b8532f61c099028a' }).Count 1 'his immunity' }
Case 'C05B-1 under both calls such a save has the greater Charisma once and still two dice, and the shorter call ends alone' {
    $both = Courage 'fear-both' 'main' 2 @(4, 2); $one = Courage 'fear-second' 'main' 2 @(2); Better $both 'the save under both calls'; Assert-KmcPlanEqual ([int]$both.stat - [int]$one.stat) 2 'the greater Charisma in place of the smaller'
    $before = Get-KmcPlanState $Run 'fear-both' 'main' -Before; foreach ($caster in 'rider','second') { Assert-KmcPlanEqual @(Get-KmcPlanBuffs $before $call $caster).Count 1 "calls of $caster" }
    foreach ($given in @(Get-KmcPlanEvents $Run 'call-second' 'buff+' | Where-Object { [string]$_.buff -clike "${call}:*" })) { Assert-KmcPlanEnded $Run $given 18 "The shorter call on $($given.unit)" }
    $after = Get-KmcPlanState $Run 'seen-after' 'main'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs $after $call).Count 1 'calls left'; foreach ($state in $before,$after) { Assert-KmcPlanRunning $state (Own 'call-first' $call 'main') 'The longer call' }
}
Case 'C05B-1 the dodge bonus counts against the mark only, as a dodge bonus, and stands in the attack''s numbers' {
    foreach ($row in @('mark-strikes','t-caster',4,0), @('other-strikes','t-other',0,-2)) {
        $s = Get-KmcPlanStrike $Run $row[0] -By $row[1] -To 'rider' -Charge $false; Assert-KmcPlanEqual $s.roll.flatFooted $false "$($row[0]) flat-footed"
        $own = @($s.roll.acSources | Where-Object { [string]$_.s -clike 'CavalierLionChallengeFeature:*' }); if ($own.Count -ne [int]($row[2] -ne 0) -or ($own.Count -and $own[0].v -ne $row[2])) { throw "$($row[0]) does not show the dodge bonus as it counts." }
        Assert-KmcPlanModifier $s.roll.acModifiers 'CavalierLionChallengeFeature' $row[2] 'Dodge' "The armor class of $($row[0])"
        Assert-KmcPlanEqual $s.roll.ac ([int](Get-KmcPlanState $Run $row[0] 'rider' -Before).stats.AC + $row[2] + $row[3]) "$($row[0]) armor class"
    }
    Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'mark-strikes' 't-caster' -Before) 'CavalierChallengeBuff' 'rider').Count 1 'the mark'
}
Case 'C05B-1 the call costs a standard action and lasts in turn-based combat' {
    foreach ($step in 'call-turns','king-turns','attack-king') { if (@($Run.events | Where-Object { $_.step -ceq $step -and $_.k -cin @('attack','buff+') -and $null -eq (Get-KmcPlanField $_ 'turn') }).Count) { throw "$step was not turn-based." } }
    foreach ($given in @(Assert-KmcPlanReached $Run 'call-turns' $call 60 90 @('rider','main'))) { if ($given.unit -cin @('rider','main')) { $state = Get-KmcPlanState $Run 'seen-last' $given.unit; Assert-KmcPlanEqual @(Get-KmcPlanBuffs $state $call 'rider').Count 1 "the call on $($given.unit) a round later"; Assert-KmcPlanRunning $state $given "The call on $($given.unit)" } }
    Spent 'call-turns' 'rider' 0
}
Case 'C05B-2 For the King ends at the start of the Lion''s next turn' {
    foreach ($given in @(Assert-KmcPlanReached $Run 'king-turns' $king 30 6 @('rider','main'))) { Assert-KmcPlanEnded $Run $given 6 "For the King on $($given.unit)" }
    Spent 'king-turns' 'rider' 2; Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run 'king-turns' 'rider' -Before) 'CavalierLionKingResource') 1 'uses before'; Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run 'king-turns' 'rider') 'CavalierLionKingResource') 0 'uses after'
    $s = Get-KmcPlanStrike $Run 'attack-king' -Charge $false; Assert-KmcPlanEqual (@($s.attack.turn)[1]) 'rider' 'the turn of the attack'
    Assert-KmcPlanModifier $s.roll.modifiers $king 4 'Competence' 'The Lion''s attack roll'; Assert-KmcPlanModifier $s.weapon.modifiers $king 4 'Competence' 'The Lion''s damage'; Assert-KmcPlanFactor $s 1 'The Lion''s hit'
    foreach ($unit in 'rider','main') { Assert-KmcPlanRunning (Get-KmcPlanState $Run 'seen-king' $unit) (Own 'king-turns' $king $unit) "For the King on $unit"; Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'seen-next' $unit) $king).Count 0 "For the King on $unit in his next turn" }
}
