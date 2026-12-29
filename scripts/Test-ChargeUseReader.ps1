# The reader of the plan charge-use (runtime/cavalier-plans/charge-use.assert.ps1) on made-up runs, with the generic reader's own checks: it accepts
# a sound one and names each defect. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
function Case([string]$Name, [scriptblock]$Body) { & $Body }
$reader = Join-Path $PSScriptRoot 'runtime/cavalier-plans/charge-use.assert.ps1'
# Thirty frames a second. What a unit has left of a Standard action falls with the time, as in the game: the charge's own strike shows the rest of
# what its ability paid. Both strikes miss, so there is no damage to bind; the generic checks of the strike and of both payments are the real ones.
function Get-Time([int]$Frame) { return [Math]::Round(43200 + $Frame / 30, 3) }
function New-Order([int]$Id, [string]$Unit, [string]$Type, [int]$Start, [int]$Act, [int]$End, [double]$Left, [bool]$Free, $To) {
    foreach ($phase in 'start','act','end') {
        $f = switch ($phase) { 'start' { $Start } 'act' { $Act } default { $End } }
        $e = @{ n = 0; k = 'command'; step = 'charge-use'; command = $Id; unit = $Unit; type = $Type; action = 'Standard'; to = $To; ability = $(if ($Type -ceq 'UnitUseAbility') { 'KMC_MountedChargeAbility:d79eaec224a7a832e738eb81baef9d49' }); free = $Free; phase = $phase; f = $f; t = (Get-Time $f); result = $(if ($phase -ceq 'start') { 'None' } else { 'Success' }) }
        if ($phase -ceq 'act') { $e.paid = @($Left, 0.0, 0.0) }; $e
    }
}
function New-Swing([int]$Id, [string]$By, [int]$Order, [int]$Frame, [double]$RiderLeft, [double]$MountLeft) {
    $own = @{ step = 'charge-use'; n = 0; f = $Frame; t = (Get-Time $Frame); by = $By; to = 't-use' }
    $own + @{ k = 'weapon'; id = $Id + 1; attack = $Id; weapon = 'W' }
    $own + @{ k = 'roll'; id = $Id + 2; parent = $Id; attack = $Id; charge = $true; hit = $false; d20 = 2 }
    $own + @{ k = 'attack'; id = $Id; weapon = 'W'; roll = $Id + 2; deal = 0; charge = $true; opportunity = $false; full = $false; first = $true; number = 0; count = 1; order = $Order; qualifies = ($By -ceq 'rider'); standing = @{ rider = @(6.5, 0.5, $RiderLeft, 0.0, 0.0, 1); riderMount = @(6.5, 0.0, $MountLeft, 0.0, 0.0, 1) } }
}
# By frame, and within a frame in the order given, numbered like a trace.
function Set-Sequence($Events) { $at = 0; $all = @($Events | ForEach-Object { [pscustomobject]@{ e = $_; f = [int]$_.f; at = $at++ } } | Sort-Object f, at | ForEach-Object { $_.e }); $n = 0; foreach ($e in $all) { $e.n = ++$n }; return $all }
$charge = @(New-Order 1 'rider' 'UnitUseAbility' 101 101 101 5.96 $false 't-use')
$mounts = @(New-Order 3 'riderMount' 'MountedPairAttackCommand' 116 129 141 5.567 $false 't-use'); $strike = @(New-Order 2 'rider' 'MountedPairAttackCommand' 103 130 140 4.993 $true 't-use')
$events = @(Set-Sequence (@($charge) + @($mounts[0]) + @(New-Swing 20 'riderMount' 3 129 5.027 0.0) + @($mounts[1..2]) + @($strike[0]) + @(New-Swing 30 'rider' 2 130 4.993 5.533) + @($strike[1..2]) +
    @(New-Order 5 'riderMount' 'UnitMoveTo' 143 180 180 0 $false $null) + @(New-Order 4 'rider' 'UnitInteractWithObject' 282 282 282 5.967 $false $null)))
$during = @{ from = @(0.0, 0.0, 0.0); waited = 20; early = 0
    click = @{ frame = 115; order = 2; ridden = 1.2; charging = $true; moving = $true; clicked = $true; waits = $true; feedback = 'The pair does this after the charge.'; underWay = $true; struck = $false; uses = 0 }
    given = @{ frame = 142; underWay = $false; finished = $true; struck = $true; mountStriking = $false; gap = 6.5 }
    uses = @(@{ by = 'rider'; what = 'used'; order = 4; frame = 282; mounted = $true; mover = @(3.9, 0.0, 0.0); inReach = $true; radius = 2.0; riderDistance = 1.9; seat = 0.2; riderWalks = $false })
    settled = @{ frame = 290; owned = $false; waits = $false; uses = 1; shown = 1; idle = $true } }
function New-State([string]$Unit) { return @{ unit = $Unit; hp = 3000; actions = @(0.0, 0.0, 0.0, 1) } }
$states = @('rider','riderMount','t-use' | ForEach-Object { New-State $_ })
$healthy = ConvertTo-Json -Depth 12 -Compress -InputObject @{ mountCharges = $true; forced = @(); events = $events
    plan = @{ name = 'charge-use'; steps = @(@{ id = 'ride'; do = 'mount'; actor = 'rider' }, @{ id = 'charge-use'; do = 'charge'; actor = 'rider'; target = 't-use'; follow = 'attack' }) }
    steps = @(@{ id = 'charge-use'; do = 'charge'; f = 100; events = 0; done = @{ f = 291; events = $events.Count }; before = $states; after = $states
        result = @{ command = 1; order = 2; alsoOrder = 3; issued = 0; admissions = 1; attacks = 1; mounted = $true; follow = @{ strike = 'miss'; within = $true }; bag = @{ at = @(2.0, 0.0, 0.0); peaceOnly = $false; removed = $true; mounted = $true }; during = $during } }) }
$passed = 0
function Test-Use([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $run = ConvertFrom-Json -InputObject $healthy; $r = $run.steps[0].result; $d = $r.during; & $Change; $run.steps[0].done.events = $run.events.Count
    $said = $null; try { [void](& { . $reader $run }) } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
function Find([int]$Command, [string]$Phase) { return @($run.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $Command -and $_.phase -ceq $Phase })[0] }
function Update-Sequence { $run.events = @(Set-Sequence $run.events) }
function Add-Order([int]$Id, [string]$Unit, [string]$Type) { $run.events += @(ConvertFrom-Json (ConvertTo-Json -Depth 5 @(New-Order $Id $Unit $Type 285 285 285 0 $false $null)) | ForEach-Object { $_ }); Update-Sequence }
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
Test-Use 'a charge without the mount''s blow' 'no matching act for each attack of riderMount' { $run.events = @($run.events | Where-Object { $_.k -cne 'command' -or $_.command -ne 3 }) }
Test-Use 'a charge that was not paid' 'left 0 s to wait after its charge ability' { (Find 1 'act').paid = @(0.0, 0.0, 0.0) }
Test-Use 'a charge that owes a Move action, too' 'The ability of charge-use paid 6/3/0' { (Find 1 'act').paid = @(6.0, 3.0, 0.0) }
Test-Use 'a strike that shows a second Standard action' 'charged rider a second time: his strike left 12 s' { (Find 2 'act').paid = @(12.0, 0.0, 0.0) }
Test-Use 'a strike that starts the six seconds again' 'charged rider a second time: his strike left 6 s' { (Find 2 'act').paid = @(6.0, 0.0, 0.0) }
Test-Use 'a strike that costs a Move action' 'Act 0 of charge-use left 4.993/3/0' { (Find 2 'act').paid = @(4.993, 3.0, 0.0) }
Test-Use 'a strike the game charges for' 'charged rider a second time' { foreach ($p in 'start','act','end') { (Find 2 $p).free = $false } }
Test-Use 'an ability that nobody is charged for' 'not a whole standard action' { (Find 1 'act').free = $true }
Test-Use 'a six seconds'' restart hidden by a wrong time' 'before what came before it' { $e = Find 2 'act'; $e.t = (Find 1 'act').t; $e.paid = @(6.0, 0.0, 0.0) }
Test-Use 'a strike that costs a Swift action' 'Act 0 of charge-use left 4.993/0/6' { (Find 2 'act').paid = @(4.993, 0.0, 6.0) }
Test-Use 'an ability with a fourth counter' 'The ability of charge-use paid' { (Find 1 'act').paid = @(5.96, 0.0, 0.0, 12.0) }
Test-Use 'an ability with a counter that is no number' 'The ability of charge-use paid' { (Find 1 'act').paid = @(5.96, 0.0, '0') }
Test-Use 'a mount whose command ended before its blow' 'The mount''s blow ran' { (Find 3 'end').f = 120; Update-Sequence }
Test-Use 'a charge admitted twice' 'charge-use admissions' { $r.admissions = 2 }
Test-Use 'a mount that strikes for nothing' 'mount''s own attack paid' { (Find 3 'act').paid = @(0.0, 0.0, 0.0) }
Test-Use 'a rider who had not all of the action before' 'charge-use action 0 before' { $r = $run.steps[0].before[0]; $r.actions[0] = 2.0 }
# The sequence of the trace decides, not the frame in which the plan engine looked.
Test-Use 'a use that begins before the strikes end' 'began before strike 2 had ended' { (Find 4 'start').f = 135; Update-Sequence }
Test-Use 'a use that begins between the two ends' 'began before strike 3 had ended' { (Find 4 'start').f = 140; Update-Sequence }
Test-Use 'a use that begins before the last end in its frame' 'began before strike 3 had ended' { $run.events = @((Find 4 'start')) + @($run.events | Where-Object { $_.k -cne 'command' -or $_.command -ne 4 -or $_.phase -cne 'start' }); (Find 4 'start').f = 141; Update-Sequence }
Test-Use 'a use that begins after the last end in its frame' '' { (Find 4 'start').f = 141; Update-Sequence }
Test-Use 'an order seen given only after its use' '' { $d.given.frame = 283; $d.given.gap = 3.9 }
Test-Use 'an order seen given after the end' 'after the end of the step' { $d.given.frame = 291 }
Test-Use 'a restart hidden by the ability''s own time' 'runs back in the game''s time' { (Find 1 'act').t = (Find 2 'act').t; (Find 2 'act').paid = @(6.0, 0.0, 0.0) }
Test-Use 'a mount whose blow costs a Move action' 'mount''s own attack left 5.567/3/0' { (Find 3 'act').paid = @(5.567, 3.0, 0.0) }
Test-Use 'a mount whose blow costs a Swift action' 'mount''s own attack left 5.567/0/6' { (Find 3 'act').paid = @(5.567, 0.0, 6.0) }
Test-Use 'a click before the charge began' 'before the charge had begun' { $d.click.frame = 100 }
Test-Use 'a last look before the use' 'before the use had ended' { $d.settled.frame = 160 }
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
