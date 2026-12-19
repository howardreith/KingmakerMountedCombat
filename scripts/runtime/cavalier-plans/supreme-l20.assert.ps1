param($Run)
# Sprint 04B (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Every strike meets the same exposed target: the weapon's own damage, one flaming
# die (3) and one sneak attack die (4). The generic reader has already recomputed every delivery from its own dice.
$stunned = '09d39b38bb7c6014394b6daced9bacd3'; $staggered = 'df3950af5a783bd4d91ab73eb8fa0fd3'
function Hit([string]$Step, [int]$Factor, [bool]$Confirmed, [bool]$Charge = $true) {
    $s = Get-KmcPlanStrike $Run $Step -Charge $Charge
    Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"; Assert-KmcPlanEqual $s.roll.confirmed $Confirmed "$Step confirmation"
    Assert-KmcPlanFactor $s $Factor $Step -Sneak 1 -Added $(if ($Charge) { Get-KmcPlanMastery $Run $Step } else { 0 })
    Assert-KmcPlanEqual ((@($s.roll.prepared) | ForEach-Object { "$($_[0]) $($_[2])" }) -join ', ') '1d8 Physical, 1d6 Fire' "$Step weapon damage"
    Assert-KmcPlanEqual ((@($s.chunks | Where-Object { -not $_.weapon }) | ForEach-Object { "$($_.before) $(if ($_.precision) { 'precision' } else { $_.type })" }) -join ', ') '3 Fire, 4 precision' "$Step fire and precision"
    return $s
}
function Miss([string]$Step) { $s = Get-KmcPlanStrike $Run $Step; Assert-KmcPlanEqual $s.roll.hit $false "$Step hit"; if (@(Get-KmcPlanEvents $Run $Step 'deal' @{ by = 'rider' }).Count) { throw "The miss of $Step dealt damage." } }
function Conditions($State) { return (@($State.conditions | Where-Object { $_ -cin @('Stunned','Staggered') }) -join ',') }
function Unaffected([string]$Step) {
    if (@(Get-KmcPlanEvents $Run $Step 'save').Count -or @(Get-KmcPlanEvents $Run $Step 'die' @{ roll = 'dice' }).Count -or @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { (Get-KmcPlanGuid $_.buff) -cin @($stunned,$staggered) }).Count -or
        @(Get-KmcPlanEvents $Run $Step 'cond' | Where-Object { $_.condition -cin @('Stunned','Staggered') }).Count) { throw "$Step asked for a save or left a condition." }
    foreach ($state in @((Get-KmcPlanRow $Run $Step).after)) { Assert-KmcPlanEqual (Conditions $state) '' "$Step condition of $($state.unit)" }
}
# One Will save and one duration, both by the capstone. The target really takes the one condition, from one buff of the rider's that lasts the
# rolled rounds and is still there when the strike has ended, unless those rounds have run out by then.
function Resolved([string]$Step, [bool]$Passed, [string]$Guid, [string]$Condition, [int]$Rounds) {
    $s = Get-KmcPlanStrike $Run $Step; $to = [string]$s.attack.to
    if (@(Get-KmcPlanEvents $Run $Step 'save').Count -ne 1 -or $s.saves.Count -ne 1) { throw "Not exactly one save in $Step." }
    $save = $s.saves[0]
    Assert-KmcPlanEqual $save.type 'Will' 'save'; Assert-KmcPlanEqual $save.dc (10 + [int](Get-KmcPlanRow $Run 'level-20').result.sheet.stats.BaseAttackBonus) 'difficulty'; Assert-KmcPlanEqual $save.dc 30 'difficulty at 20'
    Assert-KmcPlanEqual $save.passed $Passed 'save outcome'; Assert-KmcPlanEqual $save.caster 'rider' 'save caster'; Assert-KmcPlanTrue ([string]$save.source -clike 'CavalierSupremeChargeFeature:*') 'The save is not Supreme Charge''s.'
    $dice = @(Get-KmcPlanEvents $Run $Step 'die' @{ roll = 'dice' }); if ($dice.Count -ne 1 -or $dice[0].by -cne 'rider' -or $dice[0].rolls -ne 1 -or $dice[0].die -ne 4 -or $dice[0].value -ne $Rounds) { throw "The duration of $Step is not one d4 of $Rounds." }
    $own = @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { (Get-KmcPlanGuid $_.buff) -cin @($stunned,$staggered) })
    if ($own.Count -ne 1 -or $own[0].unit -cne $to -or (Get-KmcPlanGuid $own[0].buff) -cne $Guid -or $own[0].caster -cne 'rider' -or [string]$own[0].source -cnotlike 'CavalierSupremeChargeFeature:*') { throw "The target did not take exactly the one condition in $Step." }
    Assert-KmcPlanEqual $own[0].seconds (6 * $Rounds) 'duration in seconds'
    $changes = @(Get-KmcPlanEvents $Run $Step 'cond' | Where-Object { $_.condition -cin @('Stunned','Staggered') })
    $off = @($changes | Where-Object { -not $_.on }); $changes = @($changes | Where-Object { $_.on })
    if ($changes.Count -ne 1 -or $changes[0].unit -cne $to -or $changes[0].condition -cne $Condition -or $changes[0].on -ne $true -or $changes[0].n -le $save.n -or $save.n -le $s.attack.n) { throw "The target did not become $Condition from the save of $Step." }
    Assert-KmcPlanEqual (Conditions (Get-KmcPlanState $Run $Step $to -Before)) '' 'condition before'; $after = Get-KmcPlanState $Run $Step $to
    $ended = @(Get-KmcPlanEvents $Run $Step 'buff-' @{ unit = $to } | Where-Object { $_.instance -eq $own[0].instance })
    # The condition itself ends with its buff, at the end of the rounds: a buff can be suppressed, and its condition gone, long before it expires.
    $expiry = [double]$own[0].t + 6 * $Rounds
    $held = @($after.buffs | Where-Object { $_.instance -eq $own[0].instance })
    if ($ended.Count) {
        if ($ended.Count -ne 1 -or $off.Count -ne 1 -or $off[0].unit -cne $to -or $off[0].condition -cne $Condition -or $off[0].f -ne $ended[0].f -or $off[0].t -ne $ended[0].t) { throw "The condition of $Step did not end once, with its buff." }
        # The engine ends a buff only once its time has run out: never early, at most a tick late, with nothing left.
        if ($null -eq $ended[0].seconds -or [double]$ended[0].seconds -ne 0 -or [double]$ended[0].t -lt $expiry - 0.002 -or [double]$ended[0].t -gt $expiry + 0.5) { throw "The condition of $Step did not last its rounds." }
        Assert-KmcPlanEqual (Conditions $after) '' 'condition after its rounds'; Assert-KmcPlanEqual $held.Count 0 'buff after its rounds'
        return
    }
    if ($off.Count) { throw "The condition of $Step ended before its buff." }
    Assert-KmcPlanEqual (Conditions $after) $Condition 'condition after'
    # No remaining time (null) is a permanent buff; zero is the last instant of a finite one.
    if ($held.Count -ne 1 -or $null -eq $held[0].seconds -or [double]$held[0].seconds -lt 0 -or [Math]::Abs([double]$after.t + [double]$held[0].seconds - $expiry) -gt 0.002) { throw "The condition of $Step will not last its rounds." }
}
Case 'C04B-1 the base path holds Supreme Charge alone, from level 20' {
    foreach ($sheet in $Run.actors.rider.sheet,(Get-KmcPlanRow $Run 'level-20').result.sheet) {
        Assert-KmcPlanEqual @($sheet.features | Where-Object { [string]$_ -clike 'CavalierSupremeChargeFeature:*' }).Count ([int]($sheet.level -eq 20)) "Supreme Charge at $($sheet.level)"
        Assert-KmcPlanEqual @($sheet.features | Where-Object { [string]$_ -clike 'CavalierTransfixing*' }).Count 0 "the other capstone at $($sheet.level)"
    }
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'level-20').result.sheet.level 20 'level'
}
Case 'C04B-1 level 19 multiplies nothing' { Assert-KmcPlanEqual $Run.actors.rider.sheet.level 19 'level'; [void](Hit 'charge-nineteen' 1 $false) }
Case 'C04B-1 a hit doubles the weapon''s own damage, precision and energy once' { [void](Hit 'charge-hit' 2 $false) }
Case 'C04B-1 a confirmed critical multiplies it by 3' { foreach ($step in 'charge-critical','charge-resisted') { $s = Hit $step 3 $true; Assert-KmcPlanEqual $s.roll.multiplier 2 'weapon multiplier' } }
Case 'C04B-1 an unconfirmed threat stays at 2' { $s = Hit 'charge-unconfirmed' 2 $false; Assert-KmcPlanEqual $s.roll.threat $true 'threat' }
Case 'C04B-1 a miss deals and resolves nothing' { foreach ($step in 'charge-miss','charge-spearmiss') { Miss $step; Unaffected $step } }
Case 'C04B-1 critical immunity stays at 2' { $s = Hit 'charge-immune' 2 $false; Assert-KmcPlanEqual $s.roll.immuneCritical $true 'immunity'; Assert-KmcPlanEqual (Get-KmcPlanDie $s.roll.d20) 20 'die' }
Case 'C04B-1 a longspear hit triples' { $s = Hit 'charge-spearhit' 3 $false; Assert-KmcPlanTrue ([string]$s.weapon.weapon -clike 'Longspear*') 'The weapon is not a longspear.' }
Case 'C04B-1 a longspear critical multiplies by 5' { $s = Hit 'charge-spearcritical' 5 $true; Assert-KmcPlanEqual $s.roll.multiplier 3 'weapon multiplier' }
Case 'C04B-2 a failed save stuns for the rolled rounds' { Resolved 'charge-critical' $false $stunned 'Stunned' 4; Resolved 'charge-spearcritical' $false $stunned 'Stunned' 2 }
Case 'C04B-2 a passed save staggers for the rolled rounds' { Resolved 'charge-resisted' $true $staggered 'Staggered' 1 }
Case 'C04B-2 only a confirmed critical is resisted' { foreach ($step in @($Run.steps | Where-Object { $_.do -ceq 'charge' -and $_.id -cnotin @('charge-critical','charge-resisted','charge-spearcritical') })) { Unaffected $step.id } }
Case 'C04B-3 an ordinary critical of the same rider is the native one' { $s = Hit 'strike-ordinary' 2 $true $false; Assert-KmcPlanEqual $s.roll.multiplier 2 'weapon multiplier'; Unaffected 'strike-ordinary' }
