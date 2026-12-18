param($Run)
# Sprint 04B (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The flaming weapon adds one unmultiplied fire chunk; the generic reader has already
# recomputed every delivery from its own dice, so a case here names only the multiplier M + K - 1 of the weapon's own chunk.
$stunned = '09d39b38bb7c6014394b6daced9bacd3'; $staggered = 'df3950af5a783bd4d91ab73eb8fa0fd3'
function Hit([string]$Step, [int]$Factor, [bool]$Confirmed, [int]$Chunks = 2) {
    $s = Get-KmcPlanStrike $Run $Step
    Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"; Assert-KmcPlanEqual $s.roll.confirmed $Confirmed "$Step confirmation"
    Assert-KmcPlanFactor $s $Factor $Step $Chunks
    Assert-KmcPlanEqual @($s.chunks | Where-Object { $_.type -ceq 'Fire' }).Count 1 "$Step fire"
    return $s
}
# One Will save and one duration, both by the capstone; the condition is the rider's and lasts exactly the rolled rounds.
function Resolved([string]$Step, [bool]$Passed, [string]$Guid, [int]$Rounds) {
    $s = Get-KmcPlanStrike $Run $Step
    if (@(Get-KmcPlanEvents $Run $Step 'save').Count -ne 1 -or $s.saves.Count -ne 1) { throw "Not exactly one save in $Step." }
    $save = $s.saves[0]
    Assert-KmcPlanEqual $save.type 'Will' 'save'; Assert-KmcPlanEqual $save.dc (10 + [int](Get-KmcPlanRow $Run 'level-20').result.sheet.stats.BaseAttackBonus) 'difficulty'; Assert-KmcPlanEqual $save.dc 30 'difficulty at 20'
    Assert-KmcPlanEqual $save.passed $Passed 'save outcome'; Assert-KmcPlanEqual $save.caster 'rider' 'save caster'
    Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run $Step 'die' @{ roll = 'dice' }).Count 1 'duration rolls'
    $own = @($s.buffs | Where-Object { (Get-KmcPlanGuid $_.buff) -cin @($stunned,$staggered) })
    if ($own.Count -ne 1 -or (Get-KmcPlanGuid $own[0].buff) -cne $Guid -or $own[0].caster -cne 'rider') { throw "The target did not take exactly the one condition in $Step." }
    Assert-KmcPlanEqual $own[0].seconds (6 * $Rounds) 'duration in seconds'
}
Case 'C04B-1 level 19 multiplies nothing' { Assert-KmcPlanEqual $Run.actors.rider.sheet.level 19 'level'; [void](Hit 'charge-nineteen' 1 $false) }
Case 'C04B-1 a hit doubles the weapon''s own damage' { Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'level-20').result.sheet.level 20 'level'; [void](Hit 'charge-hit' 2 $false) }
Case 'C04B-1 a confirmed critical multiplies it by 3' { foreach ($step in 'charge-critical','charge-resisted') { $s = Hit $step 3 $true; Assert-KmcPlanEqual $s.weapon.multiplier 2 'weapon multiplier' } }
Case 'C04B-1 an unconfirmed threat stays at 2' { $s = Hit 'charge-unconfirmed' 2 $false; Assert-KmcPlanEqual $s.roll.threat $true 'threat' }
Case 'C04B-1 a miss deals and resolves nothing' { $s = Get-KmcPlanStrike $Run 'charge-miss'; Assert-KmcPlanEqual $s.roll.hit $false 'hit'; if (@(Get-KmcPlanEvents $Run 'charge-miss' 'deal').Count) { throw 'A miss dealt damage.' } }
Case 'C04B-1 critical immunity stays at 2' { $s = Hit 'charge-immune' 2 $false; Assert-KmcPlanEqual $s.roll.immuneCritical $true 'immunity'; Assert-KmcPlanEqual (Get-KmcPlanDie $s.roll.d20) 20 'die' }
Case 'C04B-1 precision and energy apply once' {
    $s = Hit 'charge-mixed' 2 $false 3
    $precision = @($s.chunks | Where-Object { $_.precision })
    Assert-KmcPlanEqual $precision.Count 1 'precision chunks'; Assert-KmcPlanEqual $precision[0].before 4 'precision damage'; Assert-KmcPlanEqual @($s.chunks | Where-Object { $_.type -ceq 'Fire' })[0].before 3 'fire damage'
}
Case 'C04B-1 a longspear hit triples' { $s = Hit 'charge-spearhit' 3 $false; Assert-KmcPlanTrue ([string]$s.weapon.weapon -clike 'Longspear*') 'The weapon is not a longspear.' }
Case 'C04B-1 a longspear critical multiplies by 5' { $s = Hit 'charge-spearcritical' 5 $true; Assert-KmcPlanEqual $s.weapon.multiplier 3 'weapon multiplier' }
Case 'C04B-2 a failed save stuns for the rolled rounds' { Resolved 'charge-critical' $false $stunned 4; Resolved 'charge-spearcritical' $false $stunned 2 }
Case 'C04B-2 a passed save staggers for the rolled rounds' { Resolved 'charge-resisted' $true $staggered 1 }
Case 'C04B-2 only a confirmed critical is resisted' {
    foreach ($step in @($Run.steps | Where-Object { $_.do -ceq 'charge' -and $_.id -cnotin @('charge-critical','charge-resisted','charge-spearcritical') })) {
        if (@(Get-KmcPlanEvents $Run $step.id 'save').Count -or @(Get-KmcPlanEvents $Run $step.id 'buff+' | Where-Object { (Get-KmcPlanGuid $_.buff) -cin @($stunned,$staggered) }).Count) { throw "$($step.id) asked for a save or left a condition." }
    }
}
