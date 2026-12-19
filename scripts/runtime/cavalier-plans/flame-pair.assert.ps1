param($Run)
# Q10 in turn-based combat (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Game time stands still inside a turn, so a move shows its speed by the mount's own
# statistic at its first step and afterwards; a charge shows its range in the product's measure of the mount.
$rush = 'CavalierFlameRushBuff'; $blaze = 'CavalierFlameBlazeBuff'; $use = 'CavalierFlameBlazeUse'
function Speed([string]$Step, [string]$Unit, [switch]$Before) { return [int](Get-KmcPlanState $Run $Step $Unit -Before:$Before).speed }
# One order's whole walk at one speed: a speed that changes on the way begins another part. The Rush may go in the frame in which the path is over, so
# the one last step of a first move may be such a part; a mover still on its path may not.
function Walked([string]$Step, [bool]$Rushed = $false) {
    $r = (Get-KmcPlanRow $Run $Step).result; $walks = @($r.walks); if ($r.orders -ne 1 -or $walks.Count -ne 1) { throw "$Step took $($r.orders) orders: no single move." }; $parts = @($walks[0])
    if ([double]$parts[0][0] -lt 2.5 -or $parts.Count -gt 2 -or $parts.Count -eq 2 -and (-not $Rushed -or $parts[1][3] -ne 1 -or $parts[1][4] -ne 0)) { throw "$Step is not one walk of 2.5 m or more at one speed." }; return [int]$parts[0][2]
}
function Given([string]$Buff) { return @($Run.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -clike "${Buff}:*" }) }
# From the start of one step to the end of another: nothing inside one turn, a whole round to the next turn of the same unit.
function Between([string]$From, [string]$To) { return [double](Get-KmcPlanRow $Run $To).done.t - [double](Get-KmcPlanRow $Run $From).t }
function Reach([double]$Feet) { return $Feet * 0.3048 / 3 * 6 }
# The order refused for the creature on the landing point and for nothing else: whole turn left, target in range, nothing ordered, spent or admitted.
function Blocked([string]$Step, [double]$Feet, [bool]$Burning) {
    $r = (Get-KmcPlanRow $Run $Step).result; Assert-KmcPlanEqual $r.policy 'Another creature blocks the charge landing point.' "$Step reason"; Assert-KmcPlanEqual $r.admissions 0 "$Step admissions"; Assert-KmcPlanEqual $r.acted $false "$Step charge"; if ($null -ne (Get-KmcPlanField $r 'command')) { throw "$Step ordered something." }
    Assert-KmcPlanTrue ([Math]::Abs([double]$r.range - (Reach $Feet)) -lt 0.02 -and [double]$r.distance -lt [double]$r.range) "$Step measured $($r.distance) m of $($r.range) m, not of $Feet feet."
    $a = Get-KmcPlanState $Run $Step 'rider' -Before; $b = Get-KmcPlanState $Run $Step 'rider'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs $a $blaze).Count ([int]$Burning) "$Step Blaze"; for ($i = 0; $i -lt 3; $i++) { Assert-KmcPlanEqual ([double]$a.actions[$i]) 0 "$Step action $i before"; Assert-KmcPlanEqual ([double]$b.actions[$i]) 0 "$Step action $i after" }
    Assert-KmcPlanTrue (@((Get-KmcPlanState $Run $Step 'riderMount' -Before).conditions) -ccontains 'DifficultTerrain') "$Step was not in difficult terrain."
}
Case 'C12 the hire is a Gendarme of the Flame without Tactician' {
    $sheet = $Run.actors.rider.sheet; Assert-KmcPlanEqual (@($sheet.archetypes | ForEach-Object { Get-KmcPlanGuid $_ }) -join ',') '25d03c8015ffc2c5485ec5a7251a176b' 'archetype'; Assert-KmcPlanEqual (@($sheet.orders) -join ',') 'Flame' 'order'
    if (@(@($sheet.features) + @($sheet.abilities) + @($sheet.resources) | Where-Object { [string]$_ -clike 'Cavalier*Tactician*' }).Count) { throw 'He holds a feature of the base path.' }
}
Case 'Q10 a natural 11 gives the mount 10 feet for its first move of his first turn; its second move in that turn has not' {
    $roll = @(Get-KmcPlanEvents $Run 'roll' 'init' @{ by = 'rider' }); Assert-KmcPlanEqual $roll.Count 1 'initiative rolls'; Assert-KmcPlanEqual (Get-KmcPlanDie $roll[0].d20) 11 'the natural die'; $given = @(Given $rush); if ($given.Count -lt 1 -or $given[0].step -cne 'roll' -or $given[0].unit -cne 'rider') { throw 'The roll gave him no Rush.' }
    $base = Speed 'roll' 'riderMount' -Before; Assert-KmcPlanEqual (Speed 'turn-one' 'rider') (Speed 'roll' 'rider' -Before) 'his own speed'; Assert-KmcPlanEqual (Speed 'roll' 'riderMount') ($base + 10) 'the mount''s speed after the roll'; Assert-KmcPlanTrue ((Between 'walk-one' 'walk-two') -lt 1) 'The two moves were not in one turn.'
    Assert-KmcPlanEqual (Walked 'walk-one' $true) ($base + 10) 'the speed of the first move'; Assert-KmcPlanEqual (Speed 'walk-one' 'riderMount') $base 'the speed after it'; Assert-KmcPlanEqual (Walked 'walk-two') $base 'the speed of the second move'
}
Case 'Q10 the Rush comes once: in the next turn no move has it and no roll gives it again' {
    $base = Speed 'roll' 'riderMount' -Before; Assert-KmcPlanTrue ((Between 'walk-one' 'walk-three') -gt 5) 'It was not his next turn.'; foreach ($step in 'walk-three','home') { Assert-KmcPlanEqual (Walked $step) $base "the speed of $step" }
    Assert-KmcPlanEqual @(Given $rush).Count 1 'Rushes in the whole run'; Assert-KmcPlanEqual @($Run.events | Where-Object { $_.k -ceq 'init' -and $_.by -ceq 'rider' }).Count 1 'his initiative rolls in the whole run'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'walk-three' 'rider' -Before) $rush).Count 0 'the Rush in his second turn'
}
Case 'Q10 Blaze of Glory takes the standard action and the fight''s one use, and a second use with the action free is refused' {
    Assert-KmcPlanEqual (Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run 'blaze' 'rider' -Before) 'Charisma') 4 'Charisma bonus'; $given = @(Given $blaze); Assert-KmcPlanEqual $given.Count 1 'Blazes in the whole run'; Assert-KmcPlanEqual $given[0].step 'blaze' 'the step of the Blaze'; Assert-KmcPlanGiven $given[0] 24 'Blaze of Glory'
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'blaze').result.action 'Standard' 'action'; Assert-KmcPlanEqual ([double](Get-KmcPlanState $Run 'blaze' 'rider').actions[0]) 6 'the standard action after'; Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run 'blaze' 'rider' -Before) $use) 1 'uses before'
    Assert-KmcPlanEqual ((Speed 'blaze' 'riderMount') - (Speed 'blaze' 'riderMount' -Before)) 10 'the mount''s speed'; Assert-KmcPlanEqual ([double](Get-KmcPlanState $Run 'blaze-again' 'rider' -Before).actions[0]) 0 'the standard action at the second use'; Assert-KmcPlanSpent $Run 'blaze-again' $use
}
Case 'Q10 a creature on the landing point stops the mounted charge with Blaze of Glory and without it, and costs him nothing' { $base = Speed 'roll' 'riderMount' -Before; Blocked 'wall-plain' ($base / 2) $false; Blocked 'wall-blaze' ($base + 10) $true }
Case 'Q10 in the same turn, with the point free, the charge goes through the difficult terrain at the mount''s whole range' {
    $base = Speed 'roll' 'riderMount' -Before; $s = Get-KmcPlanStrike $Run 'charge-terrain'; $r = $s.step.result; Assert-KmcPlanEqual $s.roll.hit $true 'the hit'; Assert-KmcPlanEqual $r.admissions 1 'admissions'; Assert-KmcPlanTrue ([Math]::Abs([double]$r.range - (Reach ($base + 10))) -lt 0.02) "The range was $($r.range) m."
    foreach ($unit in 'rider','riderMount') { $mine = Get-KmcPlanState $Run 'charge-terrain' $unit -Before; if ($unit -ceq 'riderMount') { Assert-KmcPlanTrue (@($mine.conditions) -ccontains 'DifficultTerrain') 'The mount was not in difficult terrain.' } else { Assert-KmcPlanRunning $mine @(Given $blaze)[0] 'Blaze of Glory' } }
    Assert-KmcPlanEqual (Get-KmcPlanField (Get-KmcPlanRow $Run 'charge-terrain').result 'injectedLane') $null 'a hostile moved for the charge'; Assert-KmcPlanEqual ([double](Get-KmcPlanState $Run 'charge-terrain' 'rider').actions[0]) 6 'the standard action after'
}
