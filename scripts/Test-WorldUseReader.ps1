# The reader of the plan world-use (runtime/cavalier-plans/world-use.assert.ps1) on made-up runs: it accepts a sound one and names each defect. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
function Case([string]$Name, [scriptblock]$Body) { & $Body }
$reader = Join-Path $PSScriptRoot 'runtime/cavalier-plans/world-use.assert.ps1'
$script:n = 0
function New-Order([string]$Step, [string]$Unit, [string]$Type, [string]$Result) {
    $script:n++; $id = $script:n
    foreach ($phase in $(if ($Result -ceq 'Success') { 'start','act','end' } else { 'end' })) { @{ k = 'command'; step = $Step; command = $id; unit = $Unit; type = $Type; phase = $phase; result = $(if ($phase -ceq 'end') { $Result } else { 'None' }) } }
}
function New-Stage([string]$What, [double]$From, [double]$To, [int]$Uses, [bool]$Mounted = $true) { return @{ what = $What; from = @($From, 0.0, 0.0); to = @($To, 0.0, 0.0); uses = $Uses; mounted = $Mounted; idle = ($What -cne 'ride'); clicked = $true } }
function New-Row([string]$Step, [double]$At, [double]$UsedAt, [bool]$Mounted, $Stages) {
    return @{ id = $Step; do = 'use'; result = @{ at = @($At, 0.0, 0.0); stages = @($Stages); uses = @(@{ by = 'rider'; what = 'used'; mounted = $Mounted; distance = [Math]::Abs($At - $UsedAt) }) } }
}
$steps = @((New-Row 'foot' 9 7 $false @(New-Stage 'click' 0 7 1 $false)), (New-Row 'far' 10 8 $true @(New-Stage 'click' 0 8 1)), (New-Row 'near' 1 0 $true @(New-Stage 'click' 0 0 1)),
    (New-Row 'riding' 11 9 $true @((New-Stage 'ride' 6 4.7 0), (New-Stage 'click' 4.7 9 1))))
$events = @(foreach ($step in 'foot','far','near','riding','walked','held','stopped') { New-Order $step 'rider' 'UnitInteractWithObject' 'Success' })
$events += New-Order 'riding' 'riderMount' 'UnitMoveTo' 'Interrupt'
foreach ($step in 'walked','held','stopped') {
    $events += New-Order $step 'rider' 'UnitInteractWithObject' 'Interrupt'
    $first = New-Stage 'click' 0 $(if ($step -ceq 'walked') { 0.1 } else { 1.5 }) 0; $first.interrupted = @(1.3, 0.0, 0.0)
    $steps += New-Row $step 10 10 $true @($first, (New-Stage 'pass' 1.5 10 0), (New-Stage 'again' 10 10 1))
}
$healthy = ConvertTo-Json -Depth 12 -Compress -InputObject @{ finish = @{ mounted = 0 }; events = $events; steps = $steps + @(@{ id = 'off'; do = 'dismount'; result = @{ dismounted = $true } }) }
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
Test-Use 'a use from afar' 'used from 6 m' { @((Step 'far').uses)[0].distance = 6.0 }
Test-Use 'a rider who got off for it' 'mounted: False' { @((Step 'far').uses)[0].mounted = $false }
Test-Use 'a rider who fell off afterwards' 'seat changed' { (Stage 'far' 'click').mounted = $false }
Test-Use 'a use without the game''s own order' 'completed order' { $run.events = @($run.events | Where-Object { $_.step -cne 'far' }) }
Test-Use 'a rider who walked' 'another order' { @($run.events | Where-Object { $_.step -ceq 'riding' -and $_.type -ceq 'UnitMoveTo' })[0].unit = 'rider' }
Test-Use 'a mount that stayed' 'did not go to the bag' { (Stage 'far' 'click').to = @(0, 0, 0) }
Test-Use 'a needless step in reach' 'for a bag in reach' { (Stage 'near' 'click').to = @(0.6, 0, 0) }
Test-Use 'a ride that was finished first' 'not by the click' { @($run.events | Where-Object { $_.step -ceq 'riding' -and $_.type -ceq 'UnitMoveTo' })[0].result = 'Success' }
Test-Use 'a use after the ride instead' 'not called off' { (Stage 'walked' 'click').uses = 1 }
Test-Use 'a mount that goes on after Hold' 'went on for' { (Stage 'held' 'click').to = @(8, 0, 0) }
Test-Use 'a use in passing after Stop' 'in passing' { (Stage 'stopped' 'pass').uses = 1 }
Test-Use 'a ride that never passed the bag' 'did not pass it' { (Stage 'stopped' 'pass').to = @(4, 0, 0) }
Test-Use 'a second click without effect' 'next click did not work' { (Stage 'held' 'again').uses = 0 }
Test-Use 'an order that never came to rest' 'no finished stage' { (Stage 'held' 'again').idle = $false }
Test-Use 'a rider still up at the end' 'did not dismount' { $run.finish.mounted = 1 }
Write-Output "World use reader: $passed passed"
