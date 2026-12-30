# The reader of a mount's Pounce in its rider's charge (runtime/CavalierPlan.ps1, runtime/MountedPounceChecks.ps1) on made-up runs: the plan its strike began
# with, a strike after the rider's, and a declared change in the middle of the charge. A sound record passes; each defect is refused by name. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1'); . (Join-Path $PSScriptRoot 'runtime/MountedPounceChecks.ps1')
$bite = 'Bite1d8:aa'; $claw = 'Claw1d6:bb'; $cat = @($bite,$claw,$claw,$claw,$claw); $passed = 0
# One charge step. Mount: how many blows it made of how many planned, at whom, beside or after the rider, with or without Pounce.
function New-Charge([string]$Follow, $Change, [int]$Made, [int]$Planned, [bool]$Pounce, [bool]$Together, [string]$To = 't-one') {
    $script:n = 0; $rows = New-Object System.Collections.ArrayList
    function Add($Row) { $Row.n = ++$script:n; $Row.step = 'charge'; [void]$rows.Add([pscustomobject]$Row) }
    function Command([int]$Id, [string]$Unit, [string]$Phase, [double]$T, [hashtable]$More = @{}) { $row = @{ k = 'command'; command = $Id; unit = $Unit; type = 'MountedPairAttackCommand'; phase = $Phase; t = $T; free = ($Unit -ceq 'rider'); result = 'None'; to = 't-one' }; foreach ($k in $More.Keys) { $row[$k] = $More[$k] }; Add $row }
    function Blow([int]$Id, [string]$By, [string]$At, [int]$Order, [int]$Number, [int]$Count, [string]$Weapon, [bool]$Charge) {
        $rows2 = if ($Charge) { @([pscustomobject]@{ s = $script:KmcPlanChargeBuff; v = 2 }) } else { @() }
        Add @{ k = 'roll'; by = $By; to = $At; id = 200 + $Id; attack = 100 + $Id; parent = 100 + $Id; hit = $false; charge = $Charge; modifiers = @(); sources = $rows2 }
        Add @{ k = 'attack'; by = $By; to = $At; id = 100 + $Id; roll = 200 + $Id; order = $Order; charge = $Charge; full = ($Count -gt 1); opportunity = $false; qualifies = ($By -ceq 'rider'); weapon = $Weapon; number = $Number; count = $Count }
    }
    $did = $null; $charged = $To -ceq 't-one'
    $act = { param([int]$i, [double]$T) $more = @{ paid = @((5.5 - $i), 0.0, 0.0); attackAge = 0.5 + $i; result = $(if ($i -eq $Planned - 1) { 'Success' } else { 'None' }); to = $To }
        if ($charged) { $more.plan = [pscustomobject]@{ pounce = $Pounce; feature = $Pounce; staggered = $false; full = $Pounce; single = -not $Pounce; count = $Planned; charged = 't-one' } }; $more }
    $mark = { if ($Change) { [pscustomobject]@{ seen = [int]$Change.swings; event = $script:n; done = $true } } }
    $mount = { Command 2 'riderMount' 'start' 11 @{ to = $To }; for ($i = 0; $i -lt $Made; $i++) { Blow (10 + $i) 'riderMount' $To 2 $i $Planned $cat[$i] $charged; $m = & $act $i (11.5 + $i); Command 2 'riderMount' 'act' (11.5 + $i) $m
            if ($Change -and $Change.after -ceq 'riderMount' -and $i -eq $Change.swings - 1) { $did = & $mark } } }
    Command 1 'rider' 'start' 10
    if ($Together) { . $mount }
    Blow 1 'rider' 't-one' 1 0 1 'Sword:cc' $true; Command 1 'rider' 'act' 10.5 @{ paid = @(5.0, 0.0, 0.0); attackAge = 0.5; result = 'Success' }
    if ($Change -and $Change.after -ceq 'rider') { $did = & $mark }
    Command 1 'rider' 'end' 10.9 @{ result = 'Success' }
    if (-not $Together -and $Made) { . $mount }
    if ($Made) { Command 2 'riderMount' 'end' 17 @{ result = $(if ($Made -eq $Planned) { 'Success' } else { 'Interrupt' }) } }
    $result = [pscustomobject]@{ order = 1; alsoOrder = $(if ($Made -and $charged) { 2 } else { $null }); mountPounce = $Pounce; weapons = $cat; admissions = 1; meanwhile = $did
        follow = [pscustomobject]@{ strike = $(if ($Made) { 'miss' } else { 'skipped' }); reason = $(if ($Made) { $null } else { $Follow }); together = $Together; within = $true; distance = 2.0; reach = 2.4 } }
    $want = [pscustomobject]@{ id = 'charge'; do = 'charge'; actor = 'rider'; target = 't-one'; follow = $Follow }; if ($Change) { $want | Add-Member meanwhile ([pscustomobject]$Change) }
    $plan = [pscustomobject]@{ steps = @([pscustomobject]@{ id = 'one'; do = 'spawn'; as = 't-one' }, [pscustomobject]@{ id = 'two'; do = 'spawn'; as = 't-two' }, $want) }
    $state = { param($Left) @([pscustomobject]@{ unit = 'riderMount'; actions = @($Left, 0.0, 0.0) }) }
    return [pscustomobject]@{ want = $want; run = [pscustomobject]@{ plan = $plan; mountCharges = $true; events = $rows.ToArray(); steps = @([pscustomobject]@{ id = 'charge'; before = (& $state 3.0); after = (& $state 1.0); result = $result }) } }
}
function Read-Charge([string]$What, $Made, [scriptblock]$Edit, [string]$Refusal) {
    $row = $Made.run.steps[0]; $r = $row.result; $acts = @($Made.run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.unit -ceq 'riderMount' }); $blows = @($Made.run.events | Where-Object { $_.k -ceq 'attack' -and $_.by -ceq 'riderMount' })
    if ($Edit) { & $Edit $r $acts $blows $Made.run }
    $said = $null; try { Assert-KmcPlanFollowThrough $Made.run $row $Made.want } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
function Turned([string]$After, [int]$Swings, [string]$Do, [string]$Unit) { $c = @{ after = $After; swings = $Swings; do = $Do }; if ($Unit) { $c.unit = $Unit }; return $c }
$joint = { New-Charge 'attack' $null 5 5 $true $true }; $late = { New-Charge 'attack' $null 5 5 $true $false }; $give = Turned 'rider' 1 'give' 'riderMount'; $take = Turned 'rider' 1 'take' 'riderMount'
$cut = { New-Charge 'cut short' (Turned 'riderMount' 2 'kill' 't-one') 2 5 $true $true }; $other = { New-Charge 'another enemy' (Turned 'rider' 1 'kill' 't-one') 1 1 $false $false 't-two' }
$fallen = { New-Charge $script:KmcPlanFallen (Turned 'rider' 1 'kill' 't-one') 0 5 $true $false }
Read-Charge 'five blows beside the rider' (& $joint)
Read-Charge 'five blows after the rider' (& $late)
Read-Charge 'a late strike said to be beside the rider' (& $late) { param($r) $r.follow.together = $true } 'did not strike beside the rider'
Read-Charge 'four blows of five' (New-Charge 'attack' $null 4 5 $true $true) $null 'Pounce in charge used'
Read-Charge 'a blow made twice' (& $joint) { param($r, $a, $b) $b[4].number = 3 } 'lacks full attack swing 4'
Read-Charge 'a claw at the second foe' (& $joint) { param($r, $a, $b) $b[3].to = 't-two' } 'not its own charged one'
Read-Charge 'a routine nobody paid' (& $joint) { param($r, $a) $a[0].paid = @(0.0, 0.0, 0.0) } 'cost no standard action'
Read-Charge 'a routine free of charge' (& $joint) { param($r, $a) $a[0].free = $true } 'free of charge'
Read-Charge 'a feature lost on the way that nobody declared' (& $joint) { param($r) $r.mountPounce = $false } 'began with Pounce True, not False'
Read-Charge 'a full attack without the feature' (& $joint) { param($r, $a) foreach ($x in $a) { $x.plan.feature = $false } } 'decided on Pounce True with the feature False'
Read-Charge 'a full attack of a staggered mount' (& $joint) { param($r, $a) foreach ($x in $a) { $x.plan.staggered = $true } } 'staggered True'
Read-Charge 'a plan that grows between two blows' (& $joint) { param($r, $a) $a[4].plan.count = 6 } 'changed between its blows'
Read-Charge 'a blow without its plan' (& $joint) { param($r, $a) $a[2].PSObject.Properties.Remove('plan') } 'does not show its plan at each blow'
Read-Charge 'a change nobody declared' (& $joint) { param($r) $r.meanwhile = [pscustomobject]@{ done = $true } } 'nobody declared'
Read-Charge 'Pounce gained while the strike waits' (New-Charge 'attack' $give 5 5 $true $false) { param($r) $r.mountPounce = $false }
Read-Charge 'Pounce lost while the strike waits' (New-Charge 'attack' $take 1 1 $false $false) { param($r) $r.mountPounce = $true }
Read-Charge 'one blow although Pounce was gained' (New-Charge 'attack' $give 1 1 $false $false) $null 'began with Pounce False, not True'
Read-Charge 'a full attack although Pounce was lost' (New-Charge 'attack' $take 5 5 $true $false) $null 'began with Pounce True, not False'
Read-Charge 'a change that never came' (New-Charge 'attack' $give 5 5 $true $false) { param($r) $r.meanwhile = $null } 'did not happen as declared'
Read-Charge 'a change after the mount had begun' (New-Charge 'attack' $give 5 5 $true $true) $null 'had begun its strike'
Read-Charge 'two blows and then none' (& $cut)
Read-Charge 'the whole Pounce although it was to be cut' (New-Charge 'cut short' (Turned 'riderMount' 2 'kill' 't-one') 5 5 $true $true) $null 'was to be cut short'
Read-Charge 'a cut Pounce that ends in success' (& $cut) { param($r, $a, $b, $run) @($run.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq 2 -and $_.phase -ceq 'end' })[0].result = 'Success' } 'ended as Success'
Read-Charge 'a claw carried to the second foe' (& $cut) { param($r, $a, $b) $b[1].to = 't-two' } 'not its own charged one'
Read-Charge 'a fresh attack after the cut' (& $cut) { param($r, $a, $b, $run) $run.events += [pscustomobject]@{ k = 'command'; command = 9; unit = 'riderMount'; type = 'UnitAttack'; phase = 'start'; step = 'charge'; n = 99; t = 18.0; free = $false; result = 'None'; to = 't-two' } } 'Another attack of the mount began'
Read-Charge 'one ordinary bite at another foe' (& $other)
Read-Charge 'a late bite at the foe that fell' (& $other) { param($r, $a, $b) $b[0].to = 't-one' } 'went to t-one'
Read-Charge 'a late bite with the bonus of the charge' (& $other) { param($r, $a, $b, $run) @($run.events | Where-Object { $_.k -ceq 'roll' -and $_.by -ceq 'riderMount' })[0].sources = @([pscustomobject]@{ s = $script:KmcPlanChargeBuff; v = 2 }) } 'something of the charge'
Read-Charge 'a late full attack at another foe' (New-Charge 'another enemy' (Turned 'rider' 1 'kill' 't-one') 5 5 $false $false 't-two') $null 'made 5 attacks'
Read-Charge 'a late bite planned as a charge' (& $other) { param($r, $a) $a[0] | Add-Member plan ([pscustomobject]@{ pounce = $false }) } 'not one whole command'
Read-Charge 'a late bite nobody paid' (& $other) { param($r, $a) $a[0].paid = @(0.0, 0.0, 0.0) } 'paid 0/0/0'
Read-Charge 'no attack without a foe in reach' (& $fallen)
Read-Charge 'an attack that was not made but paid' (& $fallen) { param($r, $a, $b, $run) $run.steps[0].after[0].actions[0] = 5.5 } 'for an attack it did not make'
Read-Charge 'another reason for no attack' (& $fallen) { param($r) $r.follow.reason = 'a newer order' } "ended as 'skipped', 'a newer order'"
# What a plan may declare.
$text = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/cavalier-plans/pounce-loss.json'))
foreach ($case in @(@('as written',$null), @('a mount that knows of the change beforehand',{ param($s) $s.meanwhile.swings = 0 }), @('the death of the wrong foe',{ param($s) $s.meanwhile.unit = 't-b' }), @('an end that does not follow from it',{ param($s) $s.follow = 'attack' }),
    @('an unknown change',{ param($s) $s.meanwhile.do = 'refund' }), @('a change after a blow of the foe',{ param($s) $s.meanwhile.after = 't-b' }), @('a further property',{ param($s) $s.meanwhile | Add-Member again $true }), @('an early end without a change',{ param($s) $s.PSObject.Properties.Remove('meanwhile') }))) {
    $plan = ConvertFrom-Json -InputObject $text; if ($case[1]) { & $case[1] @($plan.steps | Where-Object { $_.id -ceq 'cut' })[0] }
    $why = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $why = $_.Exception.Message }
    if (($null -eq $why) -ne ($null -eq $case[1]) -or ($why -and $why -cnotlike '*step cut (charge)*')) { throw "FAIL plan $($case[0]): $why" }
    $passed++; Write-Output "PASS plan $($case[0])"
}
Write-Output "Mounted Pounce reader checks passed: $passed"
