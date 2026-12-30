# The reader of a mount's Pounce in its rider's charge (runtime/CavalierPlan.ps1, runtime/MountedPounceChecks.ps1 and the assertions of the plans pounce-*
# and chosen-pounce) on made-up runs in the shape of the engine's own record: the wants come from the real plan files, and a case is judged by the real
# assertion of its plan. A sound record passes; each defect is refused by name. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1'); . (Join-Path $PSScriptRoot 'runtime/MountedPounceChecks.ps1')
$plans = Join-Path $PSScriptRoot 'runtime/cavalier-plans'; $passed = 0; $docs = @{}
foreach ($name in 'pounce-late','pounce-cases','chosen-pounce','bearboar-smilodon-charge') { $docs[$name] = [IO.File]::ReadAllText((Join-Path $plans "$name.json")) }
$kinds = @{ cat = @('SmilodonBite:aa','SmilodonClaw:bb','SmilodonClaw:bb','SmilodonClaw:bb','SmilodonClaw:bb'); elk = @('ElkGore:cc','ElkHoof:dd','ElkHoof:dd') }
$buff = $script:KmcPlanChargeBuff
function O([hashtable]$Row) { return [pscustomobject]$Row }
# One charge step of a real plan in real time. Made: the mount's blows. Planned: what native planned. At: whom it struck. Rider: his blows.
function New-Charge([string]$Plan, [string]$Step, [int]$Made, [int]$Planned, [bool]$Pounce, [bool]$Together, [string]$Bears = 'cat', [int]$Rider = 1, [bool]$Had = $Pounce) {
    $doc = ConvertFrom-Json -InputObject $docs[$Plan]; $want = @($doc.steps | Where-Object { $_.id -ceq $Step })[0]; $follow = [string]$want.follow; $change = Get-KmcPlanField $want 'meanwhile'
    $foe = [string]$want.target; $second = if ($Plan -cne 'pounce-cases') { $null } elseif ($Step -cin 'cut','fell-cooling','reaction') { 't-f' } elseif ($Step -ceq 'fell-first') { 't-side' } elseif ($Step -cin 'joint','late') { 't-b' } else { $null }; $script:n = 0; $rows = New-Object System.Collections.ArrayList; $weapons = $kinds[$Bears]
    $did = $null; $seen = @{ rider = 0; riderMount = 0 }; $far = $follow -ceq $script:KmcPlanFallen; $others = { , @(@(, @($foe, $true, 2.0, 2.4)) + @(if ($second) { , @($second, $true, 2.2, 2.4) })) }
    $back = if ($Together) { 0.6 } elseif ($far) { 13.0 } else { 10.6 }   # when the mount's earlier strike lets it act again
    function Add([string]$K, [double]$T, [hashtable]$Row) { $Row.k = $K; $Row.t = $T; $Row.n = ++$script:n; $Row.step = $Step; [void]$rows.Add((O $Row)) }
    function Command([int]$Id, [string]$Unit, [string]$Phase, [double]$T, [string]$To, [hashtable]$More = @{}) {
        $row = @{ command = $Id; unit = $Unit; type = 'MountedPairAttackCommand'; phase = $Phase; to = $To; free = ($Unit -ceq 'rider'); result = 'None' }; foreach ($key in $More.Keys) { $row[$key] = $More[$key] }; Add 'command' $T $row }
    function Blow([int]$Id, [string]$By, [string]$At, [int]$Order, [int]$Number, [int]$Count, [string]$Weapon, [bool]$Charge, [double]$T) {
        $plus = @(if ($Charge -and $By -ceq 'riderMount') { O @{ s = $buff; v = 2 } })
        Add 'roll' $T @{ by = $By; to = $At; id = 200 + $Id; attack = 100 + $Id; parent = 100 + $Id; hit = $false; charge = $Charge; modifiers = @(); sources = $plus }
        Add 'attack' $T @{ by = $By; to = $At; id = 100 + $Id; roll = 200 + $Id; order = $Order; charge = $Charge; full = ($Count -gt 1); opportunity = $false; qualifies = ($By -ceq 'rider'); weapon = $Weapon; number = $Number; count = $Count }
        $seen[$By]++; if ($null -ne $change -and $change.after -ceq $By -and $seen[$By] -eq $change.swings) { Set-Variable did (O @{ seen = $seen[$By]; event = $script:n + 1; t = $T; done = $true; mountStandard = [Math]::Max(0.0, $back - $T); others = (& $others) }) -Scope 1 } }
    # An earlier strike, paid at 5.0 s and back at 10.6 s, when the mount is to recover still.
    Command 90 'riderMount' 'act' 5 'x' @{ type = 'UnitAttack'; paid = @(5.6, 0.0, 0.0) }; $rows[0].step = 'earlier'; if ($Together) { $rows[0].t = -5 } elseif ($far) { $rows[0].t = 7.4 }
    foreach ($phase in 'start','act','end') { $more = @{ type = 'UnitUseAbility'; free = $false; ability = 'KMC_MountedChargeAbility:x'; result = $(if ($phase -ceq 'start') { 'None' } else { 'Success' }) }; if ($phase -ceq 'act') { $more.paid = @(6.0, 0.0, 0.0) }; Command 9 'rider' $phase 9.4 $foe $more }
    $to = if ($follow -ceq $script:KmcPlanOther) { $second } else { $foe }; $charged = $to -ceq $foe; $from = if ($Together) { 10.1 } else { 10.7 + 0.8 * ($Rider - 1) }
    $mount = {
        Command 2 'riderMount' 'start' $from $to @{ owed = 0.0; waiting = $false }
        for ($i = 0; $i -lt $Made; $i++) {
            $t = $from + 0.5 + 0.8 * $i; Blow (10 + $i) 'riderMount' $to 2 $i $Planned $weapons[$i] $charged $t
            $more = @{ paid = @([Math]::Round(6 - $t + $from, 3), 0.0, 0.0); attackAge = [Math]::Round($t - $from, 3); result = $(if ($i -eq $Planned - 1) { 'Success' } else { 'None' }) }
            if ($charged) { $more.plan = O @{ pounce = $Pounce; feature = $Pounce; staggered = $false; slot = $true; full = $Pounce; single = -not $Pounce; count = $Planned; charged = $foe; weapons = @($weapons | Select-Object -First $Planned); admitted = @($weapons[0]) } }
            Command 2 'riderMount' 'act' $t $to $more
        }
        $cause = if ($Made -eq $Planned) { 'Unrecorded' } elseif ($null -ne $change -and $change.do -ceq 'stop') { 'Cancelled' } else { 'TargetInvalid' }
        if ($Made -eq $Planned) { Command 2 'riderMount' 'end' ($from + 0.6 + 0.8 * ($Made - 1)) $to @{ result = 'Success'; cause = $cause } }
        else { Command 2 'riderMount' 'end' ($from + 0.6 + 0.8 * ($Made - 1)) $to @{ result = 'Interrupt'; cause = $cause; lost = ($cause -ceq 'TargetInvalid'); life = $(if ($cause -ceq 'TargetInvalid') { 'Dead' } else { 'Conscious' }); able = $true; asked = $false } }
    }
    Command 1 'rider' 'start' 10 $foe @{ owed = 5.4; waiting = $false }
    if ($Together) { . $mount }
    for ($i = 0; $i -lt $Rider; $i++) { $t = 10.5 + 0.8 * $i; Blow (1 + $i) 'rider' $foe 1 $i $Rider 'Sword:cc' $true $t; Command 1 'rider' 'act' $t $foe @{ paid = @([Math]::Round(6 - $t + 9.4, 3), 0.0, 0.0); attackAge = $t - 10; result = $(if ($i -eq $Rider - 1) { 'Success' } else { 'None' }) } }
    Command 1 'rider' 'end' (10.6 + 0.8 * ($Rider - 1)) $foe @{ result = 'Success' }
    if (-not $Together -and $Made) { . $mount }
    $over = [double]$rows[$rows.Count - 1].t; foreach ($e in $rows) { $over = [Math]::Max($over, [double]$e.t) }; $over += 0.2
    $owed = if ($Made) { [Math]::Max(0.0, 6 - $over + $from) } elseif ($Together) { 0.0 } else { [Math]::Max(0.0, $back - $over) }
    $life = if ($null -ne $change -and $change.do -ceq 'kill') { 'Dead' } else { 'Conscious' }
    $follow2 = @{ strike = $(if ($Made) { 'miss' } else { 'skipped' }); reason = $(if ($Made) { $null } else { $follow }); together = $Together; within = $true; distance = 2.0; reach = 2.45; allowance = 0.05; allowanceUsed = $false
        measured = $(if ($Made -and $charged) { 'mount strike' } else { 'charge end' }); command = $(if ($Made) { 2 } else { $null }); stood = @(4.0, 1.0); others = (& $others)
        carried = $(if ($Made -and -not $charged) { O @{ command = 2; to = $to; distance = 2.2; reach = 2.4; admitted = 2.4; at = @(4.0, 1.0) } }) }
    $result = O @{ command = 9; order = 1; alsoOrder = $(if ($Made -and $charged) { 2 } else { $null }); mountPounce = $Had; weapons = $weapons; admissions = 1; opening = $true; meanwhile = $did; follow = (O $follow2); start = (O @{ initiative = $false }) }
    $before = @((O @{ unit = 'rider'; t = 9.4; actions = @(0.0, 0.0, 0.0) }), (O @{ unit = 'riderMount'; t = 9.4; actions = @([Math]::Max(0.0, $back - 9.4), 0.0, 0.0) }))
    $after = @((O @{ unit = 'riderMount'; t = $over; actions = @($owed, 0.0, 0.0) }), (O @{ unit = $foe; t = $over; life = $life; combat = $true }))
    $row = O @{ id = $Step; do = 'charge'; t = 9.4; before = $before; after = $after; result = $result; done = (O @{ events = $script:n }) }
    return [pscustomobject]@{ want = $want; plan = $Plan; row = $row; r = $result; run = O @{ id = 'cav08-plan-made-up-01'; plan = $doc; mountCharges = $true; strikePlans = $true; events = $rows.ToArray(); steps = @((O @{ id = 'earlier'; do = 'attack'; before = @(); after = @(O @{ unit = 'riderMount'; t = $rows[0].t + 1; actions = @(4.6, 0.0, 0.0) }); result = (O @{ }) }), $row) } }
}
# All of the plan's own steps after the charge, as the engine writes them, those behind the observation too (the first of them begins in its frame): a wait or an effect names no unit it returns, an observation holds its
# units in its result. Whether a step names units is asked of the engine's own list (Diagnostics/PlanStepUnits.cs), as Test-PlanStepUnits.ps1 does.
$named = @([regex]::Matches(([regex]::Match([IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/PlanStepUnits.cs')), 'new\[\] \{([^}]*)\}\.Select').Groups[1].Value), '"(\w+)"') | ForEach-Object { $_.Groups[1].Value }); if (($named -join ',') -cne 'actor,target,unit,taker') { throw 'The engine names the units of a step in another way.' }
function Add-Rest($Made, [string]$Until = 'rested', [double]$Seconds = 8, $Left = 0.0) {
    $foe = [string]$Made.want.target; $t = [double]@($Made.row.after)[0].t; $past = $false; $steps = @($Made.run.plan.steps); $i = [array]::IndexOf(@($steps | ForEach-Object { $_.id }), [string]$Made.want.id)
    do {
        $i++; $s = $steps[$i]; $before = $t; if ($s.id -ceq $Until) { $past = $true } elseif ($s.do -ceq 'wait') { $t += $Seconds }; $units = { param($at) @((O @{ unit = 'rider'; t = $at }), (O @{ unit = 'riderMount'; t = $at; life = 'Conscious'; combat = $true; at = @(4.0, 0.0, 1.0); actions = @($Left, 0.0, 0.0) }), (O @{ unit = $foe; t = $at; life = 'Conscious'; combat = $true; at = @(6.0, 0.0, 1.0); actions = @(0.0, 0.0, 0.0) })) }
        $who = @($named | ForEach-Object { Get-KmcPlanField $s $_ } | Where-Object { $_ }); $after = @(if ($s.do -ceq 'wait' -and $who.Count -eq 0) { } else { & $units $t | Where-Object { $who -ccontains $_.unit } })
        $Made.run.steps += O @{ id = $s.id; do = $s.do; t = $before; before = @(); after = $after; result = $(if ($s.do -ceq 'observe') { O @{ units = (& $units $t) } } else { O @{ } }); done = (O @{ events = $script:n }) }
    } while ($i -lt $steps.Count - 1)
    if (-not $past) { throw "The plan has no $Until after $($Made.want.id)." }
    return $Made
}
function Seen($Made, [string]$Unit) { return @(@($Made.run.steps | Where-Object { $_.id -ceq 'rested' })[0].result.units | Where-Object { $_.unit -ceq $Unit })[0] }
function Get-Rows($Made, [string]$K, [string]$Who, [string]$Phase) { return @($Made.run.events | Where-Object { $_.k -ceq $K -and $(if ($K -ceq 'command') { $_.unit -ceq $Who -and $_.phase -ceq $Phase -and $_.command -ne 90 -and $_.command -ne 9 } else { $_.by -ceq $Who }) }) }
function Judge([string]$What, [scriptblock]$Read, [string]$Refusal) {
    $said = $null; try { & $Read } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
# The generic reader's rule for this step. The edit gets the record, the mount's acts and its blows.
function Read-Charge([string]$What, $Made, [scriptblock]$Edit, [string]$Refusal) {
    if ($Edit) { & $Edit $Made (Get-Rows $Made 'command' 'riderMount' 'act') (Get-Rows $Made 'attack' 'riderMount') }
    Judge $What { Assert-KmcPlanFollowThrough $Made.run $Made.row $Made.want } $Refusal
}
# The real assertion of the plan: the one case whose name begins so.
$only = $null; $ran = 0
function Case([string]$Name, [scriptblock]$Body) { if ($Name.StartsWith($script:only, [StringComparison]::Ordinal)) { $script:ran++; & $Body } }
function Read-Case([string]$What, $Made, [string]$Case, [scriptblock]$Edit, [string]$Refusal) {
    if ($Edit) { & $Edit $Made (Get-Rows $Made 'command' 'riderMount' 'act') (Get-Rows $Made 'attack' 'riderMount') }
    $script:only = $Case; $script:ran = 0; Judge $What { . (Join-Path $plans "$($Made.plan).assert.ps1") $Made.run } $Refusal; if ($script:ran -ne 1) { throw "FAIL ${What}: $($script:ran) cases begin with '$Case'." }
}
$joint = { New-Charge 'pounce-cases' 'joint' 5 5 $true $true }; $late = { New-Charge 'pounce-late' 'late-pounce' 3 3 $true $false 'elk' }; $gore = { New-Charge 'pounce-late' 'late-plain' 1 1 $false $false 'elk' }
$gained = { New-Charge 'pounce-late' 'late-gained' 3 3 $true $false 'elk' 1 $false }; $lost = { New-Charge 'pounce-late' 'late-lost' 1 1 $false $false 'elk' 1 $true }
$cut = { param([int]$Made = 3) New-Charge 'pounce-cases' 'cut' $Made 5 $true $true }; $stop = { param([int]$Made = 3) New-Charge 'pounce-cases' 'stopped' $Made 5 $true $true }
$other = { New-Charge 'pounce-cases' 'fell-first' 1 1 $false $false 'cat' 1 $true }; $fallen = { New-Charge 'pounce-cases' 'fell-cooling' 0 5 $true $false }
# ---- the native plan and its delivery
Read-Charge 'five blows beside the rider' (& $joint)
Read-Charge 'three blows after the rider' (& $late)
Read-Charge 'one gore after the rider' (& $gore)
Read-Charge 'a late strike said to be beside the rider' (& $late) { param($m) $m.r.follow.together = $true } 'did not strike beside the rider'
Read-Charge 'four blows of five' (New-Charge 'pounce-cases' 'joint' 4 5 $true $true) $null 'Pounce in joint used'
Read-Charge 'a blow made twice' (& $joint) { param($m, $a, $b) $b[4].number = 3 } 'lacks full attack swing 4'
Read-Charge 'a claw at the second foe' (& $joint) { param($m, $a, $b) $b[3].to = 't-b' } 'not its own charged one'
Read-Charge 'one more attack that an effect put into the native plan' (& $joint) { param($m, $a, $b) foreach ($x in $a) { $x.plan.weapons = @('SmilodonBite:aa','SmilodonBite:aa','SmilodonClaw:bb','SmilodonClaw:bb','SmilodonClaw:bb') }; $b[1].weapon = 'SmilodonBite:aa' }
Read-Charge 'a second bite that is not in the native plan' (& $joint) { param($m, $a, $b) $b[1].weapon = 'SmilodonBite:aa' } 'Pounce in joint used'
Read-Charge 'a weapon that is not in the native plan' (& $joint) { param($m, $a, $b) $b[2].weapon = 'Gore1d6:zz' } 'Pounce in joint used'
Read-Charge 'a hoof in place of the planned gore' (& $gore) { param($m, $a, $b) $b[0].weapon = 'ElkHoof:dd' } 'not the planned ElkGore:cc'
Read-Charge 'a plan without its weapons' (& $joint) { param($m, $a) foreach ($x in $a) { $x.plan.weapons = @() } } 'was admitted with'
Read-Charge 'a plan admitted with a weapon it then drops' (& $joint) { param($m, $a) foreach ($x in $a) { $x.plan.admitted = @('Gore1d6:zz') } } 'was admitted with'
Read-Charge 'a feature lost on the way that nobody declared' (& $joint) { param($m) $m.r.mountPounce = $false } 'began with Pounce True, not False'
Read-Charge 'a full attack without the feature' (& $joint) { param($m, $a) foreach ($x in $a) { $x.plan.feature = $false } } 'decided on Pounce True with the feature False'
Read-Charge 'a full attack of a staggered mount' (& $joint) { param($m, $a) foreach ($x in $a) { $x.plan.staggered = $true } } 'staggered True'
Read-Charge 'a strike that did not hold its slot' (& $joint) { param($m, $a) foreach ($x in $a) { $x.plan.slot = $false } } 'did not hold its Standard slot'
Read-Charge 'a plan that grows between two blows' (& $joint) { param($m, $a) $a[4].plan.admitted = @('SmilodonClaw:bb') } 'changed between its blows'
Read-Charge 'a blow without its plan' (& $joint) { param($m, $a) $a[2].PSObject.Properties.Remove('plan') } 'does not show its plan at each blow'
Read-Charge 'a last blow that hits after four misses' (& $joint) { param($m) (Get-Rows $m 'roll' 'riderMount')[4].hit = $true; $m.r.follow.strike = 'hit' }
Read-Charge 'a first blow that hits, summed up as a hit' (& $joint) { param($m) (Get-Rows $m 'roll' 'riderMount')[0].hit = $true; $m.r.follow.strike = 'hit' } 'is not what its mount did'
Read-Charge 'another command than the one the product reports' (& $joint) { param($m) $m.r.follow.command = 7 } 'charge ended with the command 7'
# ---- its payment
Read-Charge 'a routine nobody paid' (& $joint) { param($m, $a) $a[0].paid = @(0.0, 0.0, 0.0) } 'cost no standard action'
Read-Charge 'a routine free of charge' (& $joint) { param($m, $a) $a[0].free = $true } 'free of charge'
Read-Charge 'a strike that began before its action was back' (& $late) { param($m) (Get-Rows $m 'command' 'riderMount' 'start')[0].owed = 0.4 } 'while it still owed'
Read-Charge 'a third blow that gives the action back' (& $joint) { param($m, $a) $a[2].paid = @(0.0, 0.0, 0.0) } 'At a later blow'
Read-Charge 'a third blow that pays again' (& $joint) { param($m, $a) $a[2].paid = @(6.0, 0.0, 0.0) } 'At a later blow'
Read-Charge 'an action given back at the end' (& $joint) { param($m) $m.row.after[0].actions[0] = 0.0 } 'At the end of the step'
Read-Charge 'an action paid again at the end' (& $joint) { param($m) $m.row.after[0].actions[0] = 6.0 } 'At the end of the step'
# On a turn the game's time stands: all six seconds stay owed.
$onTurn = { param($m, $a) foreach ($e in $m.run.events) { $e.t = 9.4; $e | Add-Member turn @(1, 'rider', 9.0) }; foreach ($x in $a) { $x.paid = @(6.0, 0.8, 0.0) }; $m.row.after[0].t = 9.4; $m.row.after[0].actions[0] = 6.0 }
# As in cav08-plan-bearboar-elk-charge-01: a mount that strikes before its initiative has come up counts that down first, and its action stands still. Here
# it waits at the first three blows, and its initiative comes up 0.4 s later.
$waits = { param($m, $a) $blows = @(Get-Rows $m 'attack' 'riderMount'); for ($i = 0; $i -lt 5; $i++) { $blows[$i] | Add-Member -Force waiting @(if ($i -lt 3) { 'riderMount' }); $a[$i].paid[0] = [Math]::Round($a[$i].paid[0] + (0.0, 0.8, 1.6, 2.0, 2.0)[$i], 3) }
    $m.row.after[0] | Add-Member -Force waits $false; $m.row.after[0].actions[0] += 2.0 }
Read-Charge 'an action that stands still while its mount waits for its initiative' (& $joint) $waits
Read-Charge 'an action that stands still though nobody waits' (& $joint) { param($m, $a) & $waits $m $a; foreach ($x in (Get-Rows $m 'attack' 'riderMount')) { $x.waiting = @() } } 'At a later blow'
Read-Charge 'an action that stands still though another waits' (& $joint) { param($m, $a) & $waits $m $a; foreach ($x in (Get-Rows $m 'attack' 'riderMount')) { $x.waiting = @('owner') } } 'At a later blow'
Read-Charge 'an action that runs down while its mount waits' (& $joint) { param($m, $a) & $waits $m $a; $a[2].paid[0] = 3.9 } 'At a later blow'
Read-Charge 'a waiting mount that pays twice' (& $joint) { param($m, $a) & $waits $m $a; $m.row.after[0].actions[0] = 6.0 } 'At the end of the step'
Read-Charge 'a mount that waits a second time' (& $joint) { param($m, $a) & $waits $m $a; @(Get-Rows $m 'attack' 'riderMount')[4].waiting = @('riderMount') } 'again'
Read-Charge 'a routine on a turn' (& $joint) $onTurn
Read-Charge 'a routine on a turn that gives time back' (& $joint) { param($m, $a) & $onTurn $m $a; $a[3].paid = @(4.0, 0.8, 0.0) } 'At a later blow'
# The rule for every command of a run, as cav08-plan-pounce-loss-01 showed it: the Smilodon waited at all five blows and owed 5.602 s at each.
function Read-Paid([string]$What, [object[]]$Paid, [int]$Waits, [string]$Refusal) {
    $acts = @(for ($i = 0; $i -lt 5; $i++) { O @{ unit = 'riderMount'; t = 1.2 + 0.6 * $i; paid = @($Paid[$i], 0.0, 0.0) } }); $swings = @(for ($i = 0; $i -lt 5; $i++) { O @{ t = 1.2 + 0.6 * $i; waiting = @('owner'; if ($i -lt $Waits) { 'riderMount' }) } })
    Judge $What { Assert-KmcPlanPaidOnce 22 $swings $acts } $Refusal
}
Read-Paid 'five blows of an action that stands still' @(5.6, 5.6, 5.6, 5.6, 5.6) 5
Read-Paid 'five blows of an action that runs down' @(5.6, 5.0, 4.4, 3.8, 3.2) 0
Read-Paid 'an action that begins to run down after two blows' @(5.6, 5.6, 5.3, 4.7, 4.1) 2
Read-Paid 'an action that stands still though its actor does not wait' @(5.6, 5.6, 5.6, 5.6, 5.6) 0 'paid again at swing 1'
Read-Paid 'an action that stands still after the wait' @(5.6, 5.6, 5.6, 5.6, 5.6) 2 'paid again at swing 3'
Read-Paid 'a second payment while its actor waits' @(5.6, 5.6, 6.0, 6.0, 6.0) 5 'paid again at swing 2'
# ---- a change on the way
Read-Charge 'a change nobody declared' (& $joint) { param($m) $m.r.meanwhile = O @{ done = $true } } 'nobody declared'
Read-Charge 'Pounce gained while the strike waits' (& $gained)
Read-Charge 'Pounce lost while the strike waits' (& $lost)
Read-Charge 'one blow although Pounce was gained' (New-Charge 'pounce-late' 'late-gained' 1 1 $false $false 'elk' 1 $false) $null 'began with Pounce False, not True'
Read-Charge 'a full attack although Pounce was lost' (New-Charge 'pounce-late' 'late-lost' 3 3 $true $false 'elk') $null 'began with Pounce True, not False'
Read-Charge 'a change that never came' (& $gained) { param($m) $m.r.meanwhile = $null } 'did not happen as declared'
Read-Charge 'a change after the mount had begun' (New-Charge 'pounce-late' 'late-gained' 3 3 $true $true 'elk' 1 $false) $null 'had begun its strike'
# ---- cut short
foreach ($how in @('death', $cut, 'Cancelled'), @('Stop', $stop, 'TargetInvalid')) {
    $make = $how[1]; Read-Charge "three blows and then none, by $($how[0])" (& $make)
    foreach ($made in 2, 4) { Read-Charge "$made blows, by $($how[0]) after three" (& $make $made) $(if ($made -eq 2) { { param($m) $m.r.meanwhile = O @{ seen = 3; event = $m.run.events.Count; done = $true; others = @() } } }) $(if ($made -eq 2) { 'does not follow swing 3' } else { 'The mount made 4 of 5 blows' }) }
    Read-Charge "all five blows, by $($how[0]) after three" (& $make 5) $null 'The mount made 5 of 5 blows'
    Read-Charge "an end by another cause than $($how[0])" (& $make) { param($m) (Get-Rows $m 'command' 'riderMount' 'end')[0].cause = $how[2] } 'which was to be cut short'
    Read-Charge "an end whose cause nobody knows, by $($how[0])" (& $make) { param($m) $e = (Get-Rows $m 'command' 'riderMount' 'end')[0]; $e.cause = 'Unrecorded'; $e.able = $false } 'which was to be cut short'
    Read-Charge "an end in success, by $($how[0])" (& $make) { param($m) (Get-Rows $m 'command' 'riderMount' 'end')[0].result = 'Success' } 'ended as Success'
    Read-Charge "a fresh attack after the $($how[0])" (& $make) { param($m) $m.run.events += O @{ k = 'command'; command = 7; unit = 'riderMount'; type = 'UnitAttack'; phase = 'start'; step = $m.want.id; n = 99; t = 18.0; free = $false; result = 'None'; to = 't-b' } } 'Another attack of the mount began'
}
Read-Charge 'the game itself ending an attack on the dead foe' (& $cut) { param($m) (Get-Rows $m 'command' 'riderMount' 'end')[0].cause = 'Unrecorded' }
Read-Charge 'an attack that something had asked to end' (& $cut) { param($m) $e = (Get-Rows $m 'command' 'riderMount' 'end')[0]; $e.cause = 'Unrecorded'; $e.asked = $true } 'which was to be cut short'
Read-Charge 'a foe that died only after the attack had ended' (& $cut) { param($m) $e = (Get-Rows $m 'command' 'riderMount' 'end')[0]; $e.lost = $false; $e.life = 'Conscious' } 'which was to be cut short'
Read-Charge 'a Stop that finds the foe gone' (& $stop) { param($m) (Get-Rows $m 'command' 'riderMount' 'end')[0].lost = $true } 'which was to be cut short'
Read-Charge 'a charged foe that did not die' (& $cut) { param($m) $m.row.after[1].life = 'Conscious' } 'did not die'
Read-Charge 'a claw carried to the second foe' (& $cut) { param($m, $a, $b) $b[1].to = 't-f' } 'not its own charged one'
Read-Charge 'a Stop that names itself' (& $stop) { param($m) $m.r.follow.reason = 'ended by stop or hold' }
Read-Charge 'a death that is called a Stop' (& $cut) { param($m) $m.r.follow.reason = 'ended by stop or hold' } "'ended by stop or hold'"
Read-Charge 'a Stop that is called something else' (& $stop) { param($m) $m.r.follow.reason = 'a newer order' } "'a newer order'"
# ---- carried to another foe, or to nobody
Read-Charge 'one ordinary bite at another foe' (& $other)
Read-Charge 'a late bite at the foe that fell' (& $other) { param($m, $a, $b) $b[0].to = 't-three' } 'went to t-three'
Read-Charge 'a late bite with the bonus of the charge' (& $other) { param($m) (Get-Rows $m 'roll' 'riderMount')[0].sources = @(O @{ s = $buff; v = 2 }) } 'something of the charge'
Read-Charge 'a late bite with the roll of another attack' (& $other) { param($m) (Get-Rows $m 'roll' 'riderMount')[0].parent = 77 } 'belongs to another attack'
Read-Charge 'a second late bite' (New-Charge 'pounce-cases' 'fell-first' 2 2 $false $false 'cat' 1 $true) $null 'made 2 attacks'
Read-Charge 'a late bite planned as a charge' (& $other) { param($m, $a) $a[0] | Add-Member plan (O @{ pounce = $false }) } 'not one whole command'
Read-Charge 'a late bite by a fresh order' (& $other) { param($m) foreach ($phase in 'start','act','end') { (Get-Rows $m 'command' 'riderMount' $phase)[0].type = 'UnitAttack' } } 'not one whole command'
Read-Charge 'a late bite the charge did not carry' (& $other) { param($m) $m.r.follow.command = $null } 'not the one its charge carried on'
Read-Charge 'a late bite of another command' (& $other) { param($m) $m.r.follow.carried.command = 7 } 'not the one its charge carried on'
Read-Charge 'a late bite after a walk' (& $other) { param($m) $m.r.follow.carried.at = @(4.6, 1.0) } 'moved for its late attack'
Read-Charge 'a late bite out of reach' (& $other) { param($m) $m.r.follow.carried.distance = 2.43 } 'did not reach'
Read-Charge 'a late bite just inside its own reach' (& $other) { param($m) $m.r.follow.carried.distance = 2.39 }
Read-Charge 'a late bite admitted from nearer than it was made' (& $other) { param($m) $m.r.follow.carried.admitted = 2.1 } 'did not reach'
Read-Charge 'a foe that only the charge would reach when the first one fell' (& $other) { param($m) $m.r.meanwhile.others[1][2] = 2.43 } 'did not reach'
Read-Charge 'a charge from within its own 5 cm' (& $joint) { param($m) $m.r.follow.distance = 2.43; $m.r.follow.allowanceUsed = $true }
Read-Charge 'a foe called in reach that was not when the first one fell' (& $other) { param($m) $m.r.meanwhile.others[1][2] = 4.0 } 'did not reach'
Read-Charge 'a late bite that claims the charge''s own measurement' (& $other) { param($m) $m.r.follow.measured = 'mount strike' } 'does not measure'
Read-Charge 'a late bite nobody paid' (& $other) { param($m, $a) $a[0].paid = @(0.0, 0.0, 0.0) } 'paid 0/0/0'
Read-Charge 'no attack while the mount still recovers, a second foe in reach' (& $fallen)
Read-Charge 'an attack that was not made but paid' (& $fallen) { param($m) $m.row.after[0].actions[0] = 5.5 } 'for an attack it did not make'
Read-Charge 'an attack that was not made and gives time back' (& $fallen) { param($m) $m.row.before[1].actions[0] = 5.0; $m.row.after[0].actions[0] = 0.0 } 'for an attack it did not make'
Read-Charge 'an attack that was not made and gives its time back as the foe falls' (& $fallen) { param($m) $m.r.meanwhile.mountStandard = 0.0; $m.row.after[0].actions[0] = 0.0 } 'for an attack it did not make'
Read-Charge 'time given back between the fall and the end' (& $fallen) { param($m) $m.row.after[0].actions[0] -= 0.5 } 'for an attack it did not make'
# The two recorded losses of cav08-plan-pounce-loss-01, whose Smilodon still waited for its initiative at the start: its action stood still for a while and ran on before the enemy fell.
function Read-Debt([string]$What, [double[]]$T, [double[]]$Owed, [object[]]$Told, [string]$Refusal) {
    $unit = { param($I) O @{ unit = 'riderMount'; t = $T[$I]; actions = @($Owed[$I], 0.0, 0.0); waits = $Told[$I] } }
    $made = O @{ id = 'fell'; before = @(& $unit 0); after = @(& $unit 2); result = (O @{ start = $(if ($null -ne $Told[3]) { O @{ initiative = -not $Told[3]; move = @(1, 2.0, $T[3]) } }) }) }; $change = O @{ t = $T[1]; mountStandard = $Owed[1] }
    $events = @(if ($null -ne $Told[1]) { O @{ k = 'attack'; step = 'fell'; by = 'rider'; t = $T[1]; waiting = @(if ($Told[1]) { 'riderMount' }) } })
    Judge $What { Assert-KmcPlanSkippedDebt (O @{ steps = @($made); events = $events }) 'fell' 'riderMount' $change } $Refusal
}
$losses = @(@('alone', 43230.417, 43235.016, 43235.546, 43234.148, 5.598, 3.47283387, 2.942), @('first', 43207.959, 43210.511, 43211.045, 43209.679, 5.602, 3.48261, 2.951))
foreach ($l in $losses) {
    $t = [double[]]$l[1..4]; $o = [double[]]$l[5..7]; $told = @($true, $false, $false, $false); $n = "the recorded loss '$($l[0])'"
    Read-Debt "${n}: the action stood still first and then ran on" $t $o $told
    Read-Debt "${n}, given back as the enemy fell" $t @($o[0], 0.0, 0.0) $told 'for an attack it did not make'
    Read-Debt "${n}, given back after the enemy fell" $t @($o[0], $o[1], 0.0) $told 'for an attack it did not make'
    Read-Debt "${n}, paid once more as the enemy fell" $t @($o[0], 6.0, 5.47) $told 'for an attack it did not make'
    Read-Debt "${n}, paid once more after the enemy fell" $t @($o[0], $o[1], 6.0) $told 'for an attack it did not make'
    Read-Debt "${n}, standing still after the wait was over" $t @($o[0], $o[1], $o[1]) $told 'for an attack it did not make'
    Read-Debt "${n}, standing still though nobody waited" $t $o @($false, $false, $false, $false) 'for an attack it did not make'
    Read-Debt "${n}, waiting again" $t $o @($true, $true, $false, $false) 'again'
}
Read-Debt 'an action that ran all the time' @(10, 12, 12.5, 11) @(5.0, 3.0, 2.5) @($false, $false, $false, $false)
Read-Debt 'an action that ran all the time, of an older record' @(10, 12, 12.5, 11) @(5.0, 3.0, 2.5) @($null, $null, $null, $null)
Read-Debt 'an action that stood still all the time' @(10, 12, 12.5, 11) @(5.0, 5.0, 5.0) @($true, $true, $true, $true)
Read-Debt 'an action that ran while its mount waited' @(10, 12, 12.5, 11) @(5.0, 3.0, 2.5) @($true, $true, $true, $true) 'for an attack it did not make'
# ---- a record without its plans: only a writer named as older may leave them out
$bare = { param($m) foreach ($e in $m.run.events) { $e.PSObject.Properties.Remove('plan') } }
foreach ($c in @(@('the five blows of a Smilodon', $joint), @('the single gore of an Elk', $gore))) {
    Read-Charge "$($c[0]) without any plan" (& $c[1]) $bare "does not show the mount's Pounce"
    Read-Charge "$($c[0]) without any plan, of a run that does not say who wrote it" (& $c[1]) { param($m) & $bare $m; $m.run.PSObject.Properties.Remove('strikePlans') } "does not show the mount's Pounce"
}
Read-Charge 'the single gore without a plan, of an older writer' (& $gore) { param($m) & $bare $m; $m.run.strikePlans = $false }
foreach ($c in @(@('a Smilodon', $joint), @('an Elk', $gore))) {
    Read-Charge "a summary of $($c[0]) without its command" (& $c[1]) { param($m) $m.r.follow.command = $null } 'charge ended with the command'
    Read-Charge "too little left of the action of $($c[0]), nothing declared" (& $c[1]) { param($m) $m.row.after[0].actions[0] = 0.4 } 'At the end of the step'
}
Read-Charge 'another reason for no attack' (& $fallen) { param($m) $m.r.follow.reason = 'a newer order' } "ended as 'skipped', 'a newer order'"
# ---- the plans' own cases
$alone = 'a mount that still recovers when'; $first = 'when the charged foe falls before'; $react = 'a reaction in the middle'; $both = 'when both have Pounce'; $open = 'an opening charge'; $quiet = 'left alone until'
Read-Case 'no blow at all counts as none' (& $fallen) $alone
Read-Case 'a second foe out of reach that was to be in it' (& $fallen) $alone { param($m) $m.r.meanwhile.others[1][2] = 4.0 } 'reaches the second foe'
Read-Case 'a mount that had recovered and still made no attack' (& $fallen) $alone { param($m) $m.row.after[0].actions[0] = 0.0 } 'had its action back'
Read-Case 'the carried bite as the plan wants it' (& $other) $first
Read-Case 'a late strike that did not wait for its action' (& $late) 'with Pounce lent before' { param($m, $a) foreach ($x in $a) { $x.attackAge += 0.4 } } 'before its action was back'
Read-Case 'the late Pounce as the plan wants it' (& $late) 'with Pounce lent before'
Read-Case 'a mount that was free all the time' (& $late) 'with Pounce lent before' { param($m) $m.run.events[0].paid = @(4.0, 0.0, 0.0); $m.run.steps[0].after[0].actions[0] = 3.0 } 'was free again since'
Read-Case 'a mount whose action stood still for its initiative' (& $late) 'with Pounce lent before' { param($m) $m.run.events[0].paid = @(4.0, 0.0, 0.0) }
Read-Case 'a strike that did not wait for the action that had stood still' (& $late) 'with Pounce lent before' { param($m) $m.run.steps[0].after[0].actions[0] = 5.0 } 'before its action was back'
foreach ($blows in 1, 2, 3) { Read-Case "$blows blow(s) of a rider with a plan of three" (New-Charge 'pounce-cases' 'both' 5 5 $true $true 'cat' $blows) $both { param($m) foreach ($x in (Get-Rows $m 'attack' 'rider')) { $x.count = 3; $x.full = $true } } $(if ($blows -lt 3) { "rider's blows is '$blows', not '3'" }) }
$opened = { $m = New-Charge 'pounce-cases' 'opening' 5 5 $true $true; $s = (Get-Rows $m 'command' 'riderMount' 'start')[0]; $s.waiting = $true; $m }
Read-Case 'an opening strike before the mount''s initiative' (& $opened) $open
Read-Case 'an opening strike when that had come up' (& $opened) $open { param($m) (Get-Rows $m 'command' 'riderMount' 'start')[0].waiting = $false } 'waits for its initiative'
$paused = { Add-Rest (& $gained) }
Read-Case 'no second strike after recovery' (& $paused) $quiet
Read-Case 'a wait that ends too early' (Add-Rest (& $gained) 'rested' 2 2.0) $quiet $null 'came before the mount''s action was back'
Read-Case 'a second strike after recovery' (& $paused) $quiet { param($m) $m.run.events += O @{ k = 'command'; command = 7; unit = 'riderMount'; type = 'MountedPairAttackCommand'; phase = 'start'; step = 'rest'; n = $script:n + 1; t = 19.0 }; foreach ($s in @($m.run.steps)[2..3]) { $s.done.events = $script:n + 1 } } 'attacked or paid again'
Read-Case 'an action paid by another command' (& $paused) $quiet { param($m) $m.run.events += O @{ k = 'command'; command = 7; unit = 'riderMount'; type = 'UnitUseAbility'; phase = 'act'; free = $false; paid = @(6.0, 0.0, 0.0); step = 'rest'; n = $script:n + 1; t = 19.0 }; foreach ($s in @($m.run.steps)[2..3]) { $s.done.events = $script:n + 1 } } 'attacked or paid again'
Read-Case 'an observation without the mount' (& $paused) $quiet { param($m) $o = @($m.run.steps | Where-Object { $_.id -ceq 'rested' })[0].result; $o.units = @($o.units | Where-Object { $_.unit -cne 'riderMount' }) } 'holds no state of riderMount'
Read-Case 'an order of the plan between the charge and the observation' (& $paused) $quiet { param($m) $m.run.steps = @($m.run.steps[0..1]) + (O @{ id = 'halt'; do = 'stop'; t = $m.run.steps[2].t; before = @(); after = @(); result = (O @{ }); done = $m.run.steps[1].done }) + @($m.run.steps | Select-Object -Skip 2) } 'gave another order'
Read-Case 'an observation before the charge' (& $paused) $quiet { param($m) $m.run.steps = @($m.run.steps | Where-Object { $_.id -ceq 'rested' }) + @($m.run.steps | Where-Object { $_.id -cne 'rested' }) } 'does not follow'
Read-Case 'no observation at all' (& $paused) $quiet { param($m) $m.run.steps = @($m.run.steps | Where-Object { $_.id -cne 'rested' }) } 'rested'
Read-Case 'an order that the plan itself stopped' (& $paused) $quiet { param($m) $m.r | Add-Member orderStopped $true } 'The plan itself stopped'
Read-Case 'a foe that went out of reach' (& $paused) $quiet { param($m) (Seen $m 't-elk').at = @(7.0, 0.0, 1.0) } 'no enemy it could have struck'
Read-Case 'a foe that left the fight' (& $paused) $quiet { param($m) (Seen $m 't-elk').combat = $false } 'no enemy it could have struck'
Read-Case 'no foe left to strike' (& $paused) $quiet { param($m) (Seen $m 't-elk').life = 'Dead' } 'no enemy it could have struck'
Read-Case 'Stop, and no second strike after recovery' (Add-Rest (& $stop)) 'Stop after three blows'
# The Smilodon's own plan to its last step, judged by the call of Assert-BarebackArms.ps1: clear begins in the frame of rested, and the plan goes on.
$cat = { Add-Rest (New-Charge 'bearboar-smilodon-charge' 'charge' 5 5) }
$whole = & $cat; $ran = @($whole.run.steps | ForEach-Object { $_.id }) -join ','; if ($ran -cne 'earlier,charge,charged,calm,quiet,rested,clear,off,release' -or @($whole.run.steps)[6].t -ne @($whole.run.steps)[5].t) { throw "The Smilodon's record is not its plan: $ran" }
Judge 'the Smilodon is not to strike again, the whole plan' { Assert-PounceQuiet $whole.run 'charge' 'rested' 't-charge' }
# As in cav08-plan-bearboar-smilodon-charge-01: five blows in real time last as long as the action, which is back when the step ends.
$spent = { $m = & $cat; @($m.row.after | Where-Object { $_.unit -ceq 'riderMount' })[0].actions[0] = 0.0; $m }
Judge 'an action that is back as its fifth blow ends' { Assert-PounceQuiet (& $spent).run 'charge' 'rested' 't-charge' }
Judge 'an observation before that action was due' { $m = & $spent; $first = @(Get-Rows $m 'command' 'riderMount' 'act')[0]; foreach ($u in @($m.run.steps | Where-Object { $_.id -ceq 'rested' })[0].result.units) { $u.t = $first.t + $first.paid[0] + 0.3 }; Assert-PounceQuiet $m.run 'charge' 'rested' 't-charge' } 'came before the mount''s action was back'
Judge 'a strike nobody paid' { $m = & $spent; @(Get-Rows $m 'command' 'riderMount' 'act')[0].paid = @(0.0, 0.0, 0.0); Assert-PounceQuiet $m.run 'charge' 'rested' 't-charge' } 'shows no payment'
Judge 'the Smilodon''s foe removed before the observation' { $m = & $cat; $s = @($m.run.steps); $m.run.steps = @($s[0..4]) + $s[6] + $s[5] + @($s[7..8]); Assert-PounceQuiet $m.run 'charge' 'rested' 't-charge' } 'gave another order'
Judge 'the Smilodon strikes again before the observation' { $m = & $cat; $m.run.events += O @{ k = 'attack'; by = 'riderMount'; opportunity = $false; step = 'quiet'; n = $script:n + 1; t = 19.0 }; foreach ($s in @($m.run.steps)[4..8]) { $s.done.events = $script:n + 1 }; Assert-PounceQuiet $m.run 'charge' 'rested' 't-charge' } 'attacked or paid again'
# The reaction goes between the second blow and the third.
function Add-Reaction($Made, [int]$After = 2) {
    $blows = @(Get-Rows $Made 'attack' 'riderMount'); $at = [array]::IndexOf($Made.run.events, @(Get-Rows $Made 'command' 'riderMount' 'act')[$After - 1]) + 1; $t = $blows[$After - 1].t + 0.2; $step = $Made.want.id
    $own = foreach ($e in @{ k = 'command'; phase = 'start' }, @{ k = 'roll'; id = 330; attack = 331; parent = 331; hit = $false; charge = $false; modifiers = @(); sources = @(); by = 'riderMount' },
        @{ k = 'attack'; id = 331; roll = 330; by = 'riderMount'; order = 8; charge = $false; full = $false; opportunity = $true; qualifies = $false; weapon = 'SmilodonBite:aa'; number = 0; count = 1 }, @{ k = 'command'; phase = 'act'; paid = @(4.0, 0.0, 0.0) }, @{ k = 'command'; phase = 'end' }) {
        if ($e.k -ceq 'command') { $e.command = 8; $e.unit = 'riderMount'; $e.type = 'UnitAttackOfOpportunity'; $e.free = $true; $e.result = 'Success' }; $e.to = 't-f'; $e.t = $t; $e.step = $step; $e.n = 0; O $e }
    $all = @($Made.run.events); $Made.run.events = @(@($all[0..($at - 1)]) + @($own) + @($all[$at..($all.Count - 1)])); $i = 0; foreach ($e in $Made.run.events) { $e.n = ++$i }
    $Made.r.meanwhile | Add-Member command 8 -Force; return $Made
}
$answered = { param([int]$After = 2) Add-Reaction (New-Charge 'pounce-cases' 'reaction' 5 5 $true $true) $After }
Read-Case 'one reaction between two blows' (& $answered) $react
Read-Case 'a reaction after the last claw' (& $answered 5) $react $null 'not delivered in the middle'
Read-Case 'a reaction of another command' (& $answered) $react { param($m) $m.r.meanwhile.command = 6 } 'not the one asked for'
Read-Case 'a reaction with another roll' (& $answered) $react { param($m) @($m.run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq 330 })[0].attack = 110 } 'roll of the reaction'
Read-Case 'a reaction with the bonus of the charge' (& $answered) $react { param($m) @($m.run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq 330 })[0].sources = @(O @{ s = $buff; v = 2 }) } 'roll of the reaction'
Read-Case 'no reaction' (New-Charge 'pounce-cases' 'reaction' 5 5 $true $true) $react $null 'not the one asked for'
# ---- turns and initiative
# Starts as "round unit in-whose-turn", tested steps as "step!round", and a wait of the plan as "step?round unit,round unit": the turns it passed, as the engine lists them.
function New-Turns([string[]]$Rows, [int]$Rider = 12, [int]$Mount = 30) {
    $script:at = 0; $events = New-Object Collections.ArrayList; $steps = New-Object Collections.ArrayList
    foreach ($e in @{ by = 'rider'; result = 99 }, @{ by = 'riderMount'; result = 1 }, @{ by = 'rider'; result = $Rider }, @{ by = 'riderMount'; result = $Mount }) { $e.k = 'init'; $e.step = 'x'; $e.n = ++$script:at; [void]$events.Add((O $e)) }
    foreach ($s in $Rows) {
        if ($s -cmatch '^([-\w]+)!(\d)$') { [void]$events.Add((O @{ k = 'command'; step = $Matches[1]; turn = @([int]$Matches[2], 'rider', 0.0); n = ++$script:at })); [void]$steps.Add((O @{ id = $Matches[1]; do = 'charge'; result = (O @{ }); done = (O @{ events = $script:at }) })) }
        elseif ($s -cmatch '^([-\w]+)\?(.*)$') { $ended = New-Object Collections.ArrayList; $id = $Matches[1]; foreach ($x in @($Matches[2].Split(',') | Where-Object { $_ })) { $p = $x.Split(' '); [void]$ended.Add(@([int]$p[0], $p[1])) }; [void]$steps.Add((O @{ id = $id; do = 'wait'; result = (O @{ ended = $ended.ToArray() }); done = (O @{ events = $script:at }) })) }
        else { $p = $s.Split(' '); [void]$events.Add((O @{ k = 'turn'; phase = 'start'; step = 'x'; unit = $p[1]; turn = @([int]$p[0], $p[2], 0.0); n = ++$script:at })) }
    }
    return O @{ events = $events.ToArray(); steps = $steps.ToArray() }
}
$sound = '1 foe foe','1 rider rider','1 riderMount rider','turn?1 foe','charge!1','2 foe foe','2 rider rider','2 riderMount rider','turn-next?1 rider,2 foe','next!2'
Judge 'one turn of the pair in each round, mount first' { Assert-PounceTurns (New-Turns $sound) 'charge' 'next' }
Judge 'one turn of the pair in each round, rider first' { Assert-PounceTurns (New-Turns (@($sound[1..2]) + 'turn?' + @($sound[4..9])) 30 12) 'charge' 'next' }
Judge 'a turn of the mount''s own between the two' { Assert-PounceTurns (New-Turns (@($sound[0..4]) + '1 riderMount riderMount' + @($sound[5..9]))) 'charge' 'next' } 'The turns of the pair'
Judge 'a turn of the mount''s own before the first charge' { Assert-PounceTurns (New-Turns (@('1 riderMount riderMount') + $sound)) 'charge' 'next' } 'The turns of the pair'
Judge 'a turn of the mount''s own that the plan passed' { Assert-PounceTurns (New-Turns (@($sound[0..2]) + 'turn?1 foe,1 riderMount' + @($sound[4..9]))) 'charge' 'next' } 'passed a turn of the mount''s own'
Judge 'the rider''s first turn passed before the charge' { Assert-PounceTurns (New-Turns ('1 rider rider','1 riderMount rider','2 rider rider','2 riderMount rider','turn?1 rider','charge!2','3 rider rider','3 riderMount rider','next!3')) 'charge' 'next' } 'the encounter began with 1'
Judge 'the rider''s turn passed in the same round' { Assert-PounceTurns (New-Turns (@($sound[0..2]) + 'turn?1 foe,1 rider' + @($sound[4..9]))) 'charge' 'next' } 'passed the rider''s turn'
Judge 'a second preparation in one round' { Assert-PounceTurns (New-Turns (@($sound[0..2]) + '1 riderMount rider' + @($sound[3..9]))) 'charge' 'next' } 'The turns of the pair'
Judge 'a round without the pair' { Assert-PounceTurns (New-Turns (@($sound[0..4]) + '2 foe foe','3 rider rider','3 riderMount rider','next!3')) 'charge' 'next' } 'The turns of the pair'
Judge 'a turn without the mount''s preparation' { Assert-PounceTurns (New-Turns (@($sound[0..6]) + 'next!2')) 'charge' 'next' } 'The turns of the pair'
Judge 'a third tested turn of one encounter' { Assert-PounceTurns (New-Turns ($sound + '3 rider rider','3 riderMount rider','turn-ride?2 rider','hit!3')) 'next' 'hit' -Later }
Judge 'the mount first' { Assert-PounceInitiative (New-Turns $sound) 'charge' $true }
Judge 'the rider first' { Assert-PounceInitiative (New-Turns $sound 30 12) 'charge' $false }
Judge 'the mount first where the rider was to be' { Assert-PounceInitiative (New-Turns $sound) 'charge' $false } 'Initiative in charge'
Judge 'the same initiative' { Assert-PounceInitiative (New-Turns $sound 12 12) 'charge' $true } 'Initiative in charge'
# What a plan may declare.
$text = $docs['pounce-cases']
foreach ($case in @(@('as written',$null), @('a mount that knows of the change beforehand',{ param($s) $s.meanwhile.swings = 0 }), @('the death of the wrong foe',{ param($s) $s.meanwhile.unit = 't-e' }), @('an end that does not follow from it',{ param($s) $s.follow = 'attack' }),
    @('an unknown change',{ param($s) $s.meanwhile.do = 'refund' }), @('a change after a blow of the foe',{ param($s) $s.meanwhile.after = 't-b' }), @('a further property',{ param($s) $s.meanwhile | Add-Member again $true }), @('an early end without a change',{ param($s) $s.PSObject.Properties.Remove('meanwhile') }))) {
    $plan = ConvertFrom-Json -InputObject $text; if ($case[1]) { & $case[1] @($plan.steps | Where-Object { $_.id -ceq 'cut' })[0] }
    $why = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $why = $_.Exception.Message }
    if (($null -eq $why) -ne ($null -eq $case[1]) -or ($why -and $why -cnotlike '*step cut (charge)*')) { throw "FAIL plan $($case[0]): $why" }
    $passed++; Write-Output "PASS plan $($case[0])"
}
Write-Output "Mounted Pounce reader checks passed: $passed"
