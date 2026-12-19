param($Run)
# Sprint 05B, Lion's Call and For the King with two Lions (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md).
$call = 'CavalierLionCallBuff'; $king = 'CavalierLionKingBuff'; $turns = @('call-turns','king-turns','attack-king')
function Own([string]$Step, [string]$Buff, [string]$Unit) { return @(Get-KmcPlanEvents $Run $Step 'buff+' @{ unit = $Unit } | Where-Object { [string]$_.buff -clike "${Buff}:*" })[0] }
function Given([string]$Step, [string]$Buff, [string]$Caster, [double]$Seconds, [string[]]$To, [double]$Less = 0.005) {
    $all = @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${Buff}:*" })
    if ($all.Count -eq 0 -or @($all | Where-Object { $_.caster -cne $Caster -or $Run.party -cnotcontains [string]$_.unit -or [double]$_.seconds -gt $Seconds -or [double]$_.seconds -lt $Seconds - $Less }).Count) { throw "$Step did not give $Buff of $Caster for $Seconds s to his allies alone." }
    foreach ($group in @($all | Group-Object unit)) { if ($group.Count -ne 1) { throw "$Step reached $($group.Name) $($group.Count) times." } }
    foreach ($unit in $To) { if (@($all | Where-Object { $_.unit -ceq $unit }).Count -ne 1) { throw "$Step did not reach $unit." } }
}
function Spent([string]$Step, [int]$Action) {
    $before = (Get-KmcPlanState $Run $Step 'rider' -Before).actions; $after = (Get-KmcPlanState $Run $Step 'rider').actions
    for ($i = 0; $i -lt 3; $i++) { if (($i -eq $Action) -ne ([double]$after[$i] -gt [double]$before[$i])) { throw "$Step did not cost exactly its own action." } }
}
# One fear save of one unit under the first Lion's call: his Charisma bonus once, and this many dice for the save itself.
function Courage([string]$Step, [string]$Unit, [int]$Dice) {
    $save = @(Get-KmcPlanEvents $Run $Step 'save'); if ($save.Count -ne 1 -or $save[0].by -cne $Unit -or $save[0].type -cne 'Will' -or $save[0].caster -cne 't-caster') { throw "$Step is not one Will save of $Unit." }
    Assert-KmcPlanModifier $save[0].modifiers $call (Charisma 'call-first' 'rider') 'Competence' "The save of $Step"
    $thrown = @(Get-KmcPlanEvents $Run $Step 'die' | Where-Object { $_.rule -eq $save[0].id }); $all = @($thrown) + @(Get-KmcPlanEvents $Run $Step 'die' @{ by = $Unit; roll = 'save' } | Where-Object { $thrown -cnotcontains $_ })
    if ($all.Count -ne $Dice) { throw "The save of $Step rolled $($all.Count) dice, not $Dice." }
    return $save[0]
}
function Charisma([string]$Step, [string]$Unit) { return [Math]::Max(0, (Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run $Step $Unit -Before) 'Charisma')) }
function Attack([string]$Step) { return [int](Get-KmcPlanState $Run $Step 'main').stats.AdditionalAttackBonus }
Case 'C05B-1 Lion''s Call reaches his allies once each and no enemy, for a round per level' {
    Given 'call-first' $call 'rider' 90 @('rider','main','owner','second'); Assert-KmcPlanEqual $Run.actors.rider.sheet.level 15 'level'; Spent 'call-first' 0
}
Case 'C05B-1 a save that could frighten is rolled twice and keeps the better' {
    Assert-KmcPlanEqual (Charisma 'call-first' 'rider') 4 'the Lion''s Charisma bonus'
    $save = Courage 'fear-main' 'main' 2; if (@($save.d20).Count -ne 3) { throw 'The save kept no reroll.' }; $rolled = @(@($save.d20)[1..2] | Sort-Object); Assert-KmcPlanEqual ($rolled -join ',') '3,20' 'both dice'; Assert-KmcPlanEqual (Get-KmcPlanDie $save.d20) 20 'the better die'; Assert-KmcPlanEqual $save.passed $true 'save'
}
Case 'C05B-1 a fear save that cannot frighten gets the bonus and one die' { $save = Courage 'doom-main' 'main' 1; Assert-KmcPlanEqual @($save.d20).Count 1 'dice kept' }
Case 'C05B-1 an ally who cannot be frightened rolls one die' {
    $save = Courage 'fear-immune' 'owner' 1; Assert-KmcPlanEqual @($save.d20).Count 1 'dice kept'; Assert-KmcPlanEqual @((Get-KmcPlanState $Run 'fear-immune' 'owner' -Before).buffs | Where-Object { (Get-KmcPlanGuid $_.buff) -ceq '4e6df8781762e844b8532f61c099028a' }).Count 1 'his immunity'
}
Case 'C05B-1 two Lions leave two calls and one bonus, and the shorter ends alone' {
    Assert-KmcPlanEqual $Run.actors.second.sheet.level 3 'level'; Given 'call-second' $call 'second' 18 @('main'); Assert-KmcPlanEqual (Charisma 'call-second' 'second') 0 'the other Lion''s Charisma bonus'
    $none = Get-KmcPlanState $Run 'seen-none' 'main'; $both = Get-KmcPlanState $Run 'seen-second' 'main'; $after = Get-KmcPlanState $Run 'seen-after' 'main'
    Assert-KmcPlanEqual @(Get-KmcPlanBuffs $none $call).Count 0 'calls before the first'
    foreach ($caster in 'rider','second') { Assert-KmcPlanEqual @(Get-KmcPlanBuffs $both $call $caster).Count 1 "calls of $caster" }; Assert-KmcPlanEqual @(Get-KmcPlanBuffs $after $call 'rider').Count 1 'the longer call'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs $after $call).Count 1 'calls left'
    foreach ($step in 'seen-first','seen-second','seen-after') { Assert-KmcPlanEqual (Attack $step) ((Attack 'seen-none') + 1) "the attack bonus at $step" }
    foreach ($given in @(Get-KmcPlanEvents $Run 'call-second' 'buff+' | Where-Object { [string]$_.buff -clike "${call}:*" })) { Assert-KmcPlanEnded $Run $given 18 "The shorter call on $($given.unit)" }
    foreach ($state in $both,$after) { Assert-KmcPlanRunning $state (Own 'call-first' $call 'main') 'The longer call' }
}
Case 'C05B-1 the dodge bonus counts against the mark only and stands in the attack''s numbers' {
    foreach ($row in @('mark-strikes','t-caster',4,0), @('other-strikes','t-other',0,-2)) {
        $s = Get-KmcPlanStrike $Run $row[0] -By $row[1] -To 'rider' -Charge $false; Assert-KmcPlanEqual $s.roll.flatFooted $false "$($row[0]) flat-footed"
        $own = @($s.roll.acSources | Where-Object { [string]$_.s -clike 'CavalierLionChallengeFeature:*' }); if ($own.Count -ne [int]($row[2] -ne 0) -or $own.Count -and $own[0].v -ne $row[2]) { throw "$($row[0]) does not show the dodge bonus as it counts." }
        Assert-KmcPlanEqual $s.roll.ac ([int](Get-KmcPlanState $Run $row[0] 'rider' -Before).stats.AC + $row[2] + $row[3]) "$($row[0]) armor class"
    }
    Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'mark-strikes' 't-caster' -Before) 'CavalierChallengeBuff' 'rider').Count 1 'the mark'
}
Case 'C05B-1 the call costs a standard action and lasts in turn-based combat' {
    foreach ($step in $turns) { if (@($Run.events | Where-Object { $_.step -ceq $step -and $_.k -cin @('attack','buff+') -and $null -eq (Get-KmcPlanField $_ 'turn') }).Count) { throw "$step was not turn-based." } }
    # In turn-based combat the rounds count from the start of his turn.
    Given 'call-turns' $call 'rider' 90 @('rider','main') 6; Spent 'call-turns' 0; foreach ($unit in 'rider','main') { $state = Get-KmcPlanState $Run 'seen-last' $unit; Assert-KmcPlanEqual @(Get-KmcPlanBuffs $state $call 'rider').Count 1 "the call on $unit a round later"; Assert-KmcPlanRunning $state (Own 'call-turns' $call $unit) "The call on $unit" }
}
Case 'C05B-2 For the King ends at the start of the Lion''s next turn' {
    $all = @(Get-KmcPlanEvents $Run 'king-turns' 'buff+' | Where-Object { [string]$_.buff -clike "${king}:*" }); if (@($all | Where-Object { $_.unit -ceq 'main' }).Count -ne 1 -or @($all | Where-Object { [double]$_.seconds -gt 6 -or [double]$_.seconds -le 0 }).Count) { throw 'For the King did not reach the other fighter for its round.' }
    Spent 'king-turns' 2; Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run 'king-turns' 'rider' -Before) 'CavalierLionKingResource') 1 'uses before'; Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run 'king-turns' 'rider') 'CavalierLionKingResource') 0 'uses after'
    $s = Get-KmcPlanStrike $Run 'attack-king' -Charge $false; Assert-KmcPlanEqual (@($s.attack.turn)[1]) 'rider' 'the turn of the attack'
    Assert-KmcPlanModifier $s.roll.modifiers $king 4 'Competence' 'The Lion''s attack roll'; Assert-KmcPlanModifier $s.weapon.modifiers $king 4 'Competence' 'The Lion''s damage'; Assert-KmcPlanFactor $s 1 'The Lion''s hit'
    foreach ($unit in 'rider','main') { Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'seen-king' $unit) $king 'rider').Count 1 "For the King on $unit"; Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'seen-next' $unit) $king).Count 0 "For the King on $unit in his next turn"; Assert-KmcPlanRunning (Get-KmcPlanState $Run 'seen-king' $unit) (Own 'king-turns' $king $unit) "For the King on $unit"; Assert-KmcPlanEnded $Run (Own 'king-turns' $king $unit) 6 "For the King on $unit" }
}
