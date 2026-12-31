# The reader of the plan trap-use (runtime/cavalier-plans/trap-use.assert.ps1) on made-up runs: it accepts a sound one and names each defect. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
function Case([string]$Name, [scriptblock]$Body) { & $Body }
$reader = Join-Path $PSScriptRoot 'runtime/cavalier-plans/trap-use.assert.ps1'
$script:n = 0; $events = @(); $steps = @()
function Add-Order([string]$Step, [string]$Unit, [string]$Type, [string]$Result, [int]$Frame) {
    $script:n++
    foreach ($phase in $(if ($Type -ceq 'UnitMoveTo') { 'start','end' } elseif ($Result -ceq 'Success') { 'start','act','end' } else { 'end' })) {
        $script:events += @{ k = 'command'; f = $(if ($phase -ceq 'start') { $Frame - 5 } else { $Frame }); step = $Step; command = $script:n; unit = $Unit; type = $Type; phase = $phase; result = $(if ($phase -ceq 'end') { $Result } else { 'None' }) }
    }
    return $script:n
}
function New-Stage([string]$What, [int]$Frame, [double[]]$From, [double[]]$To, [bool]$Mounted) {
    return @{ what = $What; frame = $Frame; from = @(@($From[0], 0.0, 0.0), @($From[1], 0.0, 3.0), @($From[2], 0.0, -6.0)); to = @(@($To[0], 0.0, 0.0), @($To[1], 0.0, 3.0), @($To[2], 0.0, -6.0)); seen = 0; mounted = $Mounted; idle = @($true, $true, $true) }
}
foreach ($step in 'foot','riding','walked','held','stopped') {
    $mounted = $step -cne 'foot'; $mover = $(if ($mounted) { 'riderMount' } else { 'rider' }); $off = $step -cin @('walked','held','stopped')
    $walk = New-Stage 'walk' 100 @(7,7,7) @(5.5,6.2,6.5) $mounted
    $hover = New-Stage 'hover' 130 @(5.5,6.2,6.5) @(5.3,6.1,6.3) $mounted; $hover.priority = 1.0
    $refused = New-Stage 'refused' 134 @(5.3,6.1,6.3) @(5.1,6.0,6.1) $mounted; $refused.seen = 1; $refused.clicked = $false; $refused.order = 0
    [void](Add-Order $step $mover 'UnitMoveTo' 'Interrupt' 138); [void](Add-Order $step 'second' 'UnitMoveTo' 'Interrupt' 138); [void](Add-Order $step 'secondMount' 'UnitMoveTo' 'Success' 300)
    $click = New-Stage 'click' 138 @(5.1,6.0,6.1) @(8.4,5.8,0) $mounted; $click.clicked = $true; $click.selected = @('rider','second')
    $stages = @($walk, $hover, $refused, $click); $attempts = @(@{ by = 'second'; what = 'no skill'; frame = 134 }, @{ by = 'second'; what = 'no skill'; frame = 138 })
    $last = $click; $act = 200
    if ($off) {
        $click.order = Add-Order $step 'rider' 'UnitInteractWithObject' 'Interrupt' 160; $click.pending = $click.order; $click.calledOff = 160; $click.interrupted = @(6.2, 0.0, 0.0)
        $click.to[0] = @($(if ($step -ceq 'walked') { 0.1 } else { 6.5 }), 0.0, 0.0)
        $last = New-Stage 'again' 400 @($click.to[0][0],5.8,0) @(8.4,5.8,0) $mounted; $last.clicked = $true; $last.selected = @('rider','second'); $stages += $last; $act = 460
        $attempts += @{ by = 'second'; what = 'no skill'; frame = 400 }
    }
    $last.order = Add-Order $step 'rider' 'UnitInteractWithObject' 'Success' $act
    $events += @{ k = 'skill'; f = $act; step = $step; unit = 'rider'; stat = 'SkillThievery'; dc = 20; value = 15 }
    $attempts += @{ by = 'rider'; what = 'disarmed'; frame = $act; order = $last.order; mounted = $mounted; mover = @(8.4, 0.0, 0.0); inReach = $true; radius = 2.0; riderDistance = 2.6; seat = $(if ($mounted) { 0.1 } else { 0.0 }); riderWalks = -not $mounted; trapActive = $false }
    $steps += @{ id = $step; do = 'trap'; result = @{ injected = $true; at = @(11.0, 0.0, 0.0); friend = @(7.0, 0.0, 3.0); other = @(7.0, 0.0, -6.0); otherTo = @(0.0, 0.0, -6.0); removed = $true; stages = $stages; attempts = $attempts
        trap = @{ kind = 'Trap:00'; dc = 20; margin = 5; radius = 1.5; trickery = 15; armed = $true; revealed = $true; usable = $true; after = $false; shown = $false } } }
}
$healthy = ConvertTo-Json -Depth 12 -Compress -InputObject @{ finish = @{ mounted = 0 }; events = $events; steps = $steps + @(@{ id = 'off'; do = 'dismount'; result = @{ dismounted = $true } }) }
$passed = 0
function Test-Trap([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $run = ConvertFrom-Json -InputObject $healthy; & $Change
    $said = $null; try { [void](& $reader $run) } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
function Row([string]$Id) { return @($run.steps | Where-Object { $_.id -ceq $Id })[0].result }
function Stage([string]$Id, [string]$What) { return @((Row $Id).stages | Where-Object { $_.what -ceq $What })[0] }
function Attempt([string]$Id) { return @((Row $Id).attempts | Where-Object { $_.what -cne 'no skill' })[0] }
function Orders([string]$Id, [string]$Unit) { return @($run.events | Where-Object { $_.step -ceq $Id -and $_.k -ceq 'command' -and $_.unit -ceq $Unit }) }
Test-Trap 'a sound run' ''
Test-Trap 'a bare failure, after which the trap is still armed' '' { (Attempt 'riding').what = 'failed'; (Attempt 'riding').trapActive = $true; (Row 'riding').trap.after = $true }
Test-Trap 'a trap nobody tried' 'tried 0 time(s)' { (Row 'riding').attempts = @((Row 'riding').attempts | Where-Object { $_.what -ceq 'no skill' }) }
Test-Trap 'a trap tried twice' 'tried 2 time(s)' { (Row 'riding').attempts = @((Row 'riding').attempts) + @(Attempt 'riding') }
Test-Trap 'a trap set off by the attempt' 'set off by rider' { (Attempt 'riding').what = 'set off' }
Test-Trap 'a friend who tried it' 'by second' { (Attempt 'riding').by = 'second' }
Test-Trap 'a rider who got off for it' 'mounted: False' { (Attempt 'riding').mounted = $false }
Test-Trap 'a rider beside the mount' 'was not carried' { (Attempt 'riding').seat = 1.5 }
Test-Trap 'an attempt from afar' 'out of the order' { (Attempt 'riding').inReach = $false }
Test-Trap 'a pair that stood on the trap' 'stood on the trap' { (Attempt 'riding').mover = @(10.0, 0.0, 0.0) }
Test-Trap 'an attempt without a roll' '0 skill roll(s)' { $run.events = @($run.events | Where-Object { $_.k -cne 'skill' -or $_.step -cne 'riding' }) }
Test-Trap 'two rolls' '2 skill roll(s)' { $run.events += @($run.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'riding' }) }
Test-Trap 'a roll of another skill' '1 skill roll(s)' { @($run.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'riding' })[0].stat = 'SkillPerception' }
Test-Trap 'a roll outside the order' 'did not belong' { @($run.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'riding' })[0].f = 150 }
Test-Trap 'a disarmed trap that is still armed' 'armed afterwards' { (Row 'riding').trap.after = $true }
Test-Trap 'a trap nobody had found' 'no armed trap' { (Row 'riding').trap.revealed = $false }
Test-Trap 'a trap that was never armed' 'no armed trap' { (Row 'riding').trap.armed = $false }
Test-Trap 'a trap at the rider''s feet' 'not 4 to 30' { (Row 'riding').at = @(8.0, 0.0, 0.0) }
Test-Trap 'only the rider selected' 'no order' { (Stage 'riding' 'click').selected = @('rider') }
Test-Trap 'a mount that went on after the click' 'the walk of riderMount ended with Success' { @(Orders 'riding' 'riderMount' | Where-Object { $_.phase -ceq 'end' })[0].result = 'Success' }
Test-Trap 'a friend who stopped late' 'the walk of second' { @(Orders 'riding' 'second' | Where-Object { $_.phase -ceq 'end' })[0].f = 170 }
Test-Trap 'a friend who came along' 'the friend went on' { (Stage 'riding' 'click').to[1] = @(9.0, 0.0, 3.0) }
Test-Trap 'a stop already by the mouse on the trap' 'the walk of riderMount' { @(Orders 'riding' 'riderMount' | Where-Object { $_.phase -ceq 'end' })[0].f = 131 }
Test-Trap 'somebody who stood still while the mouse rested there' 'stood still during ''hover''' { (Stage 'riding' 'hover').to = (Stage 'riding' 'hover').from }
Test-Trap 'an order the friend was given after all' 'was not refused' { (Stage 'foot' 'refused').clicked = $true }
Test-Trap 'an animal that was stopped, too' 'did not finish its own walk' { @(Orders 'riding' 'secondMount' | Where-Object { $_.phase -ceq 'end' })[0].result = 'Interrupt' }
Test-Trap 'an animal that arrived before the click' 'did not finish its own walk' { @(Orders 'riding' 'secondMount' | Where-Object { $_.phase -ceq 'end' })[0].f = 120 }
Test-Trap 'a second order for one click' 'unexpected order' { $run.events += @(Orders 'riding' 'rider' | Select-Object -Last 1 | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.command = 900; $c }) }
Test-Trap 'a carried rider who walked' 'a walk of their own' { @(Orders 'riding' 'riderMount' | Where-Object { $_.phase -ceq 'start' })[0].unit = 'rider' }
Test-Trap 'somebody busy at the end' 'still busy' { (Stage 'riding' 'click').idle = @($true, $false, $true) }
Test-Trap 'a trap left behind' 'was not removed' { (Row 'held').removed = $false }
Test-Trap 'a Hold that ended nothing' 'did not end at that moment' { @(Orders 'held' 'rider' | Where-Object { $_.result -ceq 'Interrupt' })[0].f = 300 }
Test-Trap 'an attempt although it was called off' 'tried after all' { (Attempt 'stopped').frame = 250; @($run.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'stopped' })[0].f = 250; @(Orders 'stopped' 'rider' | Where-Object { $_.phase -ceq 'act' })[0].f = 250 }
Test-Trap 'a mount that rode on after Stop' 'the mount went on' { (Stage 'stopped' 'click').to[0] = @(8.4, 0.0, 0.0) }
Test-Trap 'a ride that was not carried out' 'did not go where it was sent' { (Stage 'walked' 'click').to[0] = @(6.0, 0.0, 0.0) }
Test-Trap 'a pair that stayed mounted' 'did not dismount' { $run.finish.mounted = 1 }
Write-Output "TOTAL PASS=$passed FAIL=0"
