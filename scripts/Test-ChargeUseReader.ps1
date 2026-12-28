# The reader of the plan charge-use (runtime/cavalier-plans/charge-use.assert.ps1) on made-up runs: it accepts a sound one and names each defect. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
# The two of the generic reader that need a whole run; they have their own tests (Test-CavalierPlan.ps1).
function Get-KmcPlanStrike($Run, [string]$Step) { return @{ attack = @{ f = 130; n = 6 } } }
function Assert-KmcPlanMountPaid($Run, [string]$Step, $Swing) { }
function Case([string]$Name, [scriptblock]$Body) { & $Body }
$reader = Join-Path $PSScriptRoot 'runtime/cavalier-plans/charge-use.assert.ps1'
$script:n = 0
function New-Order([int]$Id, [string]$Unit, [string]$Type, [int]$Act, [int]$End) {
    foreach ($phase in 'start','act','end') { $script:n++; @{ n = $script:n; k = 'command'; step = 'charge-use'; command = $Id; unit = $Unit; type = $Type; phase = $phase; f = $(if ($phase -ceq 'end') { $End } else { $Act }); result = $(if ($phase -ceq 'start') { 'None' } else { 'Success' }); paid = @(6.0, 0.0, 0.0) } }
}
$events = @(New-Order 1 'rider' 'UnitUseAbility' 101 131) + @(New-Order 2 'rider' 'MountedPairAttackCommand' 130 140) + @(New-Order 3 'riderMount' 'MountedPairAttackCommand' 132 141) +
    @(New-Order 5 'riderMount' 'UnitMoveTo' 180 180) + @(New-Order 4 'rider' 'UnitInteractWithObject' 180 180)
$during = @{ from = @(0.0, 0.0, 0.0); waited = 20; early = 0
    click = @{ frame = 115; order = 2; ridden = 1.2; charging = $true; moving = $true; clicked = $true; waits = $true; feedback = 'The pair does this after the charge.'; underWay = $true; struck = $false; uses = 0 }
    given = @{ frame = 142; underWay = $false; finished = $true; struck = $true; mountStriking = $false; gap = 6.5 }
    uses = @(@{ by = 'rider'; what = 'used'; order = 4; frame = 180; mounted = $true; mover = @(3.9, 0.0, 0.0); inReach = $true; radius = 2.0; riderDistance = 1.9; seat = 0.2; riderWalks = $false })
    settled = @{ frame = 200; owned = $false; waits = $false; uses = 1; shown = 1; idle = $true } }
$healthy = ConvertTo-Json -Depth 12 -Compress -InputObject @{ events = $events; steps = @(@{ id = 'charge-use'; do = 'charge'; f = 100; result = @{ command = 1; order = 2; alsoOrder = 3; bag = @{ at = @(2.0, 0.0, 0.0); peaceOnly = $false; removed = $true; mounted = $true }; during = $during } }) }
$passed = 0
function Test-Use([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $run = ConvertFrom-Json -InputObject $healthy; $r = $run.steps[0].result; $d = $r.during; & $Change
    $said = $null; try { [void](& $reader $run) } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
function Find([int]$Command, [string]$Phase) { return @($run.events | Where-Object { $_.command -eq $Command -and $_.phase -ceq $Phase })[0] }
function Add-Order([int]$Id, [string]$Unit, [string]$Type) { $run.events += @(ConvertFrom-Json (ConvertTo-Json -Depth 5 @(New-Order $Id $Unit $Type 190 190)) | ForEach-Object { $_ }) }
Test-Use 'a sound run' ''
Test-Use 'a run without the click' 'does not show ''click''' { $d.PSObject.Properties.Remove('click') }
Test-Use 'an order that was never given' 'does not show ''given''' { $d.PSObject.Properties.Remove('given') }
Test-Use 'a click before the ride' 'not clicked during this ride' { $d.click.ridden = 0.4 }
Test-Use 'a click while the mount stands' 'moving is' { $d.click.moving = $false }
Test-Use 'a click the game did not take' 'clicked is' { $d.click.clicked = $false }
Test-Use 'a click that ended the charge' 'underWay is' { $d.click.underWay = $false }
Test-Use 'a click after the strike' 'after the strike' { $d.click.struck = $true }
Test-Use 'a click during another charge' 'during this ride' { $d.click.order = 9 }
Test-Use 'a click that did not wait' 'did not wait' { $d.click.waits = $false }
Test-Use 'a click the player was told nothing about' 'told something else' { $d.click.feedback = 'Mounted Charge is available.' }
Test-Use 'a use during the ride' 'before the charge was over' { $d.early = 1 }
Test-Use 'an order given during the charge' 'given during the charge' { $d.given.underWay = $true }
Test-Use 'an order given into the mount''s blow' 'before the mount had struck' { $d.given.mountStriking = $true }
Test-Use 'an order given before the mount''s blow ended' 'until strike 3' { $d.given.frame = 140 }
Test-Use 'a charge without the mount''s blow' 'until strike 3' { $run.events = @($run.events | Where-Object { $_.command -ne 3 }) }
Test-Use 'a charge that was not paid' 'The charge paid' { (Find 1 'act').paid = @(0.0, 0.0, 0.0) }
Test-Use 'a bag nobody used' '0 use(s)' { $d.uses = @() }
Test-Use 'a bag used twice' '2 use(s)' { $d.uses = @($d.uses) * 2 }
Test-Use 'a second order for one click' '2 order(s)' { Add-Order 7 'rider' 'UnitInteractWithObject' }
Test-Use 'an order of another kind for the click' '2 order(s)' { Add-Order 7 'rider' 'UnitLootUnit' }
Test-Use 'an order that was broken off' 'did not run once' { (Find 4 'end').result = 'Interrupt' }
Test-Use 'an order of the mount' 'did not run once' { foreach ($p in 'start','act','end') { (Find 4 $p).unit = 'riderMount' } }
Test-Use 'the mount as user' 'by riderMount' { $d.uses[0].by = 'riderMount' }
Test-Use 'a use by an order nobody clicked for' 'by order 8' { $d.uses[0].order = 8 }
Test-Use 'a use in another frame than its order' 'in frame 170' { $d.uses[0].frame = 170 }
Test-Use 'a rider who got off for it' 'was not carried' { $d.uses[0].mounted = $false }
Test-Use 'a rider beside the mount' 'was not carried' { $d.uses[0].seat = 1.4 }
Test-Use 'a use from afar' 'was not carried' { $d.uses[0].inReach = $false }
Test-Use 'a mount that stayed at the hostile' 'did not go back' { $d.uses[0].mover = @(6.4, 0.0, 0.0) }
Test-Use 'a mount at another place' 'did not go back' { $d.uses[0].mover = @(2.0, 0.0, 4.0) }
Test-Use 'another attack of the rider' 'more than the charge' { Add-Order 8 'rider' 'UnitAttack' }
Test-Use 'a charge that still owns the pair' 'still owned the pair' { $d.settled.owned = $true }
Test-Use 'an order that still waits' 'still waited' { $d.settled.waits = $true }
Test-Use 'a use after the last look' 'used again' { $d.settled.uses = 2 }
Test-Use 'a use that showed no loot' 'loot event' { $d.settled.shown = 0 }
Test-Use 'a pair that is still busy' 'left to do' { $d.settled.idle = $false }
Test-Use 'a bag left behind' 'removed is' { $r.bag.removed = $false }
Test-Use 'a rider on foot at the end' 'mounted is' { $r.bag.mounted = $false }
Write-Output "Charge use reader: $passed passed"
