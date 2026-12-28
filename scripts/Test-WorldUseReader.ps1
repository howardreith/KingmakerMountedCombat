# The reader of the plan world-use (runtime/cavalier-plans/world-use.assert.ps1) on made-up runs: it accepts a sound one and names each defect. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
function Case([string]$Name, [scriptblock]$Body) { & $Body }
$reader = Join-Path $PSScriptRoot 'runtime/cavalier-plans/world-use.assert.ps1'
$script:n = 0
function New-Order([string]$Step, [string]$Unit, [string]$Type, [string]$Result, [int]$Frame) {
    $script:n++; $id = $script:n
    foreach ($phase in $(if ($Result -ceq 'Success') { 'start','act','end' } else { 'end' })) { @{ k = 'command'; f = $Frame; step = $Step; command = $id; unit = $Unit; type = $Type; ability = $null; phase = $phase; result = $(if ($phase -ceq 'end') { $Result } else { 'None' }) } }
}
function New-Stage([string]$What, [double]$From, [double]$To, [int]$Uses, [bool]$Mounted = $true, [int]$Frame = 100) { return @{ frame = $Frame; shown = $Uses; strayed = [Math]::Abs($To - $From); receded = 0.0; what = $What; from = @($From, 0.0, 0.0); to = @($To, 0.0, 0.0); uses = $Uses; mounted = $Mounted; idle = ($What -cne 'ride'); clicked = $true } }
function New-Row([string]$Step, [double]$At, [double]$UsedAt, [bool]$Mounted, $Stages) {
    return @{ id = $Step; do = 'use'; result = @{ removed = $true; at = @($At, 0.0, 0.0); stages = @($Stages); uses = @(@{ by = 'rider'; what = 'used'; mounted = $Mounted; inReach = $true; radius = 2.0; riderDistance = [Math]::Abs($At - $UsedAt); seat = 0.1; riderWalks = -not $Mounted }) } }
}
$steps = @((New-Row 'foot' 9 7 $false @(New-Stage 'click' 0 7 1 $false)), (New-Row 'far' 10 8 $true @(New-Stage 'click' 0 8 1)), (New-Row 'near' 1 0 $true @(New-Stage 'click' 0 0 1)),
    (New-Row 'riding' 11 9 $true @((New-Stage 'ride' 6 4.7 0), (New-Stage 'click' 4.7 9 1))))
$events = @(foreach ($step in 'foot','far','near') { New-Order $step 'rider' 'UnitInteractWithObject' 'Success' 140 })
$events += New-Order 'riding' 'riderMount' 'UnitMoveTo' 'Interrupt' 100
$events += New-Order 'riding' 'rider' 'UnitInteractWithObject' 'Success' 140
foreach ($step in 'walked','held','stopped') {
    $events += New-Order $step 'rider' 'UnitInteractWithObject' 'Interrupt' 121
    $events += New-Order $step 'rider' 'UnitInteractWithObject' 'Success' 300
    $first = New-Stage 'click' 0 $(if ($step -ceq 'walked') { 0.1 } else { 1.5 }) 0; $first.interrupted = @(1.3, 0.0, 0.0); $first.calledOff = 121
    $steps += New-Row $step 10 10 $true @($first, (New-Stage 'pass' 1.5 10 0), (New-Stage 'again' 10 10 1))
}
foreach ($seat in @(@('mount','KMC_MountCompanionAbility:f053faad986631688defa003cd7bda0e'), @('off','KMC_DismountAbility:3af2b81f4d72bbb30501fa730fcdf36e'))) { $events += @(New-Order $seat[0] 'rider' 'UnitUseAbility' 'Success' 50 | ForEach-Object { $_.ability = $seat[1]; $_ }) }
# Each click made one order: the last one was carried out and used the bag, an earlier one was waiting when it was called off.
foreach ($step in $steps) {
    $own = @($events | Where-Object { $_.step -ceq $step.id -and $_.type -ceq 'UnitInteractWithObject' -and $_.phase -ceq 'end' })
    foreach ($order in $own) {
        if ($order.result -ceq 'Success') { @($step.result.stages)[-1].order = $order.command; @($step.result.uses)[0].order = $order.command }
        else { @($step.result.stages)[0].order = $order.command; @($step.result.stages)[0].pending = $order.command }
    }
}
$healthy = ConvertTo-Json -Depth 12 -Compress -InputObject @{ finish = @{ mounted = 0 }; events = $events; steps = $steps + @(@{ id = 'mount'; do = 'mount'; result = @{} }, @{ id = 'home-1'; do = 'move'; result = @{} }, @{ id = 'off'; do = 'dismount'; result = @{ dismounted = $true } }) }
$passed = 0
function Test-Use([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $run = ConvertFrom-Json -InputObject $healthy; & $Change
    $said = $null; try { [void](& $reader $run) } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
function Step([string]$Id) { return @($run.steps | Where-Object { $_.id -ceq $Id })[0].result }
function Stage([string]$Id, [string]$What) { return @((Step $Id).stages | Where-Object { $_.what -ceq $What })[0] }
Test-Use 'a sound run' ''
Test-Use 'a bag that nobody used' 'used 0 time(s)' { (Step 'far').uses = @() }
Test-Use 'a bag used twice' 'used 2 time(s)' { (Step 'far').uses = @((Step 'far').uses) * 2 }
Test-Use 'the mount as user' 'used by riderMount' { @((Step 'far').uses)[0].by = 'riderMount' }
Test-Use 'a use refused by the game' 'refused by rider' { @((Step 'far').uses)[0].what = 'refused' }
Test-Use 'a use from afar' 'used from 6 m' { $use = @((Step 'far').uses)[0]; $use.inReach = $false; $use.riderDistance = 6.0 }
Test-Use 'a rider who got off for it' 'mounted: False' { @((Step 'far').uses)[0].mounted = $false }
Test-Use 'a rider who fell off afterwards' 'seat changed' { (Stage 'far' 'click').mounted = $false }
Test-Use 'a use without the game''s own order' 'completed order' { $run.events = @($run.events | Where-Object { $_.step -cne 'far' }) }
Test-Use 'a rider who walked' 'another order' { @($run.events | Where-Object { $_.step -ceq 'riding' -and $_.type -ceq 'UnitMoveTo' })[0].unit = 'rider' }
Test-Use 'a mount that stayed' 'did not go to the bag' { (Stage 'far' 'click').to = @(0, 0, 0) }
Test-Use 'a needless step in reach, there and back' 'for a bag in reach' { (Stage 'near' 'click').strayed = 0.6 }
Test-Use 'a rider beside the mount' 'was not carried' { @((Step 'far').uses)[0].seat = 1.5 }
Test-Use 'a rider with a walk of their own' 'was not carried' { @((Step 'far').uses)[0].riderWalks = $true }
Test-Use 'a use that showed no loot' 'loot event came 0' { (Stage 'far' 'click').shown = 0 }
Test-Use 'a bag left behind' 'was not removed' { (Step 'near').removed = $false }
Test-Use 'an act and an end of two different orders' 'went ''start,act''' { @($run.events | Where-Object { $_.step -ceq 'far' -and $_.phase -ceq 'end' })[0].command = 99 }
Test-Use 'a ride that goes on for a while after the click' 'went on after the click for 30 frames' { @($run.events | Where-Object { $_.step -ceq 'riding' -and $_.type -ceq 'UnitMoveTo' })[0].f = 130 }
Test-Use 'a mount that turns back late' 'and 2 m' { (Stage 'riding' 'click').receded = 2.0 }
Test-Use 'a Hold that ended nothing' 'nothing shows' { $run.events = @($run.events | Where-Object { $_.step -cne 'held' -or $_.result -cne 'Interrupt' }) }
Test-Use 'an order that ended long after Stop' 'nothing shows' { @($run.events | Where-Object { $_.step -ceq 'stopped' -and $_.result -ceq 'Interrupt' })[0].f = 400 }
Test-Use 'an order that was over before the ride' 'nothing shows' { (Stage 'walked' 'click').pending = 0 }
Test-Use 'another order that ended when the waiting one had vanished' 'unexpected order' { $stage = Stage 'held' 'click'; $stage.order = 77; $stage.pending = 77 }
Test-Use 'a use by an order that no click made' 'not by order' { @((Step 'far').uses)[0].order = 88 }
# Each click makes one order. Another one, however it ended, is a second order for one click.
Test-Use 'extra interrupted order on one click' 'unexpected order' {
    $run.events += @(New-Order 'far' 'rider' 'UnitInteractWithObject' 'Interrupt' 110)
}
Test-Use 'an order besides the one that was called off' 'unexpected order' { $run.events += @(New-Order 'held' 'rider' 'UnitInteractWithObject' 'Interrupt' 121) }
Test-Use 'an order of another kind on one click' 'unexpected order' { $run.events += @(New-Order 'foot' 'rider' 'UnitLootUnit' 'Interrupt' 110) }
Test-Use 'an order nobody clicked for that began and was broken off' 'unexpected order' { $run.events += @(New-Order 'near' 'rider' 'UnitInteractWithObject' 'Success' 110 | Where-Object { $_.phase -cne 'act' } | ForEach-Object { $_.result = 'None'; $_ }) }
Test-Use 'an order of a thing between the uses' 'unexpected order in home-1' { $run.events += @(New-Order 'home-1' 'rider' 'UnitInteractWithObject' 'Interrupt' 150) }
Test-Use 'an ability between the uses' 'unexpected order in home-1' { $run.events += @(New-Order 'home-1' 'rider' 'UnitUseAbility' 'Interrupt' 150) }
Test-Use 'another ability while getting on' 'unexpected order in mount' { $run.events += @(New-Order 'mount' 'rider' 'UnitUseAbility' 'Success' 55) }
Test-Use 'getting off twice' 'unexpected order in off' { $run.events += @(New-Order 'off' 'rider' 'UnitUseAbility' 'Success' 55 | ForEach-Object { $_.ability = 'KMC_DismountAbility:3af2b81f4d72bbb30501fa730fcdf36e'; $_ }) }
Test-Use 'an ability that only bears the name of the mounting one' 'unexpected order in mount' { foreach ($e in $run.events) { if ($e.step -ceq 'mount' -and $e.ability) { $e.ability = 'KMC_MountCompanionAbility:3af2b81f4d72bbb30501fa730fcdf36e' } } }
Test-Use 'a click recorded for a walk' 'recorded a click' { (Step 'home-1') | Add-Member stages @([pscustomobject]@{ what = 'again'; clicked = $true }) -Force }
Test-Use 'a second click that the plan does not have' 'the player did' {
    $extra = @(New-Order 'far' 'rider' 'UnitInteractWithObject' 'Interrupt' 110); $run.events += $extra; $stages = (Step 'far').stages; $first = ConvertFrom-Json (ConvertTo-Json -Depth 5 $stages[0]); $first.order = $extra[0].command
    $stages[0].what = 'again'; (Step 'far').stages = @($first, $stages[0])
}
Test-Use 'the first order used again by the second click' 'nothing shows' { $ended = @($run.events | Where-Object { $_.step -ceq 'held' -and $_.result -ceq 'Interrupt' })[0]; $run.events = @($run.events | Where-Object { $_ -ne $ended }); (Stage 'held' 'click').order = (Stage 'held' 'again').order }
Test-Use 'a needless step that stayed' 'for a bag in reach' { (Stage 'near' 'click').to = @(0.6, 0, 0) }
Test-Use 'a mount that goes on after Stop and comes back' 'went on for 4 m' { (Stage 'stopped' 'click').strayed = 4.0 }
Test-Use 'a ride that was finished first' 'not by the click' { @($run.events | Where-Object { $_.step -ceq 'riding' -and $_.type -ceq 'UnitMoveTo' })[0].result = 'Success' }
Test-Use 'a use after the ride instead' 'not called off' { (Stage 'walked' 'click').uses = 1 }
Test-Use 'a mount that goes on after Hold' 'went on for' { (Stage 'held' 'click').to = @(8, 0, 0) }
Test-Use 'a use in passing after Stop' 'in passing' { (Stage 'stopped' 'pass').uses = 1 }
Test-Use 'a ride that never passed the bag' 'did not pass it' { (Stage 'stopped' 'pass').to = @(4, 0, 0) }
Test-Use 'a second click without effect' 'next click did not work' { (Stage 'held' 'again').uses = 0 }
Test-Use 'an order that never came to rest' 'no finished stage' { (Stage 'held' 'again').idle = $false }
Test-Use 'a rider still up at the end' 'did not dismount' { $run.finish.mounted = 1 }
Write-Output "World use reader: $passed passed"
