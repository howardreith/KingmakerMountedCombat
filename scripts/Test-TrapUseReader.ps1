# The reader of the plan trap-use (runtime/cavalier-plans/trap-use.assert.ps1) on made-up runs: it accepts a sound one and names each defect. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
function Case([string]$Name, [scriptblock]$Body) { & $Body }
$reader = Join-Path $PSScriptRoot 'runtime/cavalier-plans/trap-use.assert.ps1'
# The events come as the game gives them: a walk starts when it has arrived, one that is cut short only ends, and the way on which the mount carries its rider is let go without a word.
$script:n = 0; $events = @(); $steps = @()
function Add-Order([string]$Step, [string]$Unit, [string]$Type, [string]$Result, [int]$Frame, [int]$Start) {
    $script:n++
    foreach ($phase in $(if ($Type -ceq 'MountedApproachMove') { @() } elseif ($Result -ceq 'Success') { 'start','act','end' } else { 'end' })) {
        $script:events += @{ k = 'command'; f = $(if ($phase -ceq 'start') { $(if ($Start) { $Start } else { $Frame - 5 }) } else { $Frame }); step = $Step; command = $script:n; unit = $Unit; type = $Type; phase = $phase; result = $(if ($phase -ceq 'start') { 'None' } else { $Result }) }
    }
    return $script:n
}
# One thing the player does: who moved right before it and right after.
function New-Input([string]$What, [bool[]]$Before = @($true,$true,$true), [bool[]]$After = @($true,$true,$true)) { return @{ what = $What; before = $Before; after = $After } }
function New-Stage([string]$What, [int]$Frame, [double[]]$From, [double[]]$To, [bool]$Mounted) {
    $does = @(switch -CaseSensitive ($What) { 'walk' { } 'hover' { 'select','on','off' } default { 'select','click' } })
    return @{ inputs = @($does | ForEach-Object { New-Input $_ }); what = $What; frame = $Frame; endFrame = $Frame + 3; walks = $script:walks; walksAfter = $script:walks; moving = @($true,$true,$true); arrived = @($false,$false,$false); approaches = @(); binds = $(if ($Mounted) { 4 } else { $null }); bindsAfter = $(if ($Mounted) { 4 } else { $null }); terminals = $(if ($Mounted) { 4 } else { $null }); terminalsAfter = $(if ($Mounted) { 4 } else { $null }); from = @(@($From[0], 0.0, 0.0), @($From[1], 0.0, 3.0), @($From[2], 0.0, -6.0)); to = @(@($To[0], 0.0, 0.0), @($To[1], 0.0, 3.0), @($To[2], 0.0, -6.0)); seen = 0; selected = $(if ($What -ceq 'refused') { @('second') } else { @('rider','second') }); stops = $(if ($Mounted) { 7 } else { $null }); stopsAfter = $(if ($Mounted) { 7 } else { $null }); replaced = $(if ($Mounted) { 2 } else { $null }); replacedAfter = $(if ($Mounted) { 2 } else { $null }); mounted = $Mounted; idle = @($true, $true, $true) }
}
# One way of the mount to the trap, for that stage's order, as Mounted Combat and the trace number it.
function Add-Way([string]$Step, $Stage, [int]$End, [bool]$Arrived) {
    if (-not $Stage.mounted) { return }
    $id = Add-Order $Step 'riderMount' 'MountedApproachMove' 'Interrupt' $End ([int]$Stage.frame + 1)
    $Stage.approaches = @(@{ move = $id; order = $Stage.order; rider = 'rider'; mount = 'riderMount'; frame = [int]$Stage.frame + 1; released = $End; finished = $true; result = 'Interrupt' }); $Stage.bindsAfter = 5; $Stage.terminalsAfter = 5; $Stage.stopsAfter = 8
    $Stage.outcome = @{ satisfied = $Arrived; moves = 1; result = 'x' }
}
$walks = @(0,0,0)
foreach ($step in 'foot','riding','walked','held','stopped') {
    $mounted = $step -cne 'foot'; $mover = $(if ($mounted) { 'riderMount' } else { 'rider' }); $off = $step -cin @('walked','held','stopped')
    $walks = @((Add-Order $step $mover 'UnitMoveTo' 'Interrupt' 138 101), (Add-Order $step 'second' 'UnitMoveTo' 'Interrupt' 138 101), (Add-Order $step 'secondMount' 'UnitMoveTo' 'Success' 300 299))
    $walk = New-Stage 'walk' 100 @(7,7,7) @(5.5,6.2,6.5) $mounted; $walk.walks = @(0,0,0); $walk.selectedOther = @('secondMount'); $walk.targets = @(@(0.1, 0.0, 0.0), @(0.0, 0.0, 3.0), @(0.0, 0.0, -6.0))
    $hover = New-Stage 'hover' 130 @(5.5,6.2,6.5) @(5.3,6.1,6.3) $mounted; $hover.priority = 1.0; $hover.highlighted = $true; $hover.highlightedAfter = $false; $hover.hovers = @(@{ what = 'on'; frame = 130; highlighted = $false }, @{ what = 'off'; frame = 133; highlighted = $true })
    $refused = New-Stage 'refused' 134 @(5.3,6.1,6.3) @(5.1,6.0,6.1) $mounted; $refused.seen = 1; $refused.clicked = $false; $refused.order = 0
    $click = New-Stage 'click' 138 @(5.1,6.0,6.1) @(8.4,5.8,0) $mounted; $click.clicked = $true; $click.walksClicked = @(0, 0, $walks[2]); $click.walksAfter = @(0,0,0); $click.endFrame = 380
    $stages = @($walk, $hover, $refused, $click); $attempts = @(@{ by = 'second'; what = 'no skill'; frame = 134 }, @{ by = 'second'; what = 'no skill'; frame = 138 })
    if ($mounted) { $click.inputs[1].after = @($false, $false, $true) }
    $click.friendStrayed = 0.2; $last = $click; $act = 200
    if ($off) {
        $click.order = Add-Order $step 'rider' 'UnitInteractWithObject' 'Interrupt' 160; $click.pending = $click.order; $click.calledOff = 160; $click.interrupted = @(6.2, 0.0, 0.0); $click.strayed = $(if ($step -ceq 'walked') { 6.1 } else { 0.3 }); Add-Way $step $click 160 $false
        $click.to[0] = @($(if ($step -ceq 'walked') { 0.1 } else { 6.5 }), 0.0, 0.0)
        if ($step -ceq 'walked') { $click.ride = @{ order = (Add-Order $step 'riderMount' 'UnitMoveTo' 'Success' 290 289); to = @(0.0, 0.0, 0.0); asked = @(0.0, 0.0, 0.0) } }
        $click.calledOffBy = @('rider'); $click.carrying = @{ move = $click.approaches[0].move; order = $click.order; finished = $false; installed = $true; moving = $true; closed = 1.05 }
        $click.inputs += @((New-Input 'select rider' @($true,$false,$true) @($true,$false,$true)), (New-Input 'call off' @($true,$false,$true) @($false,$false,$true)))
        $last = New-Stage 'again' 400 @($click.to[0][0],5.8,0) @(8.4,5.8,0) $mounted; $last.clicked = $true; $last.walksClicked = @(0,0,0); $last.endFrame = 620; $last.walks = @(0,0,0); $last.walksAfter = @(0,0,0); $last.friendStrayed = 0.2; foreach ($one in $last.inputs) { $one.before = @($false,$false,$false); $one.after = @($false,$false,$false) }; $stages += $last; $act = 460
        $attempts += @{ by = 'second'; what = 'no skill'; frame = 400 }
    }
    $last.order = Add-Order $step 'rider' 'UnitInteractWithObject' 'Success' $act
    Add-Way $step $last ($act - 2) $true
    # The rows as CavalierPlanTrace writes them, within the order's act and told before it: the die first, the check with its maker under 'by', its number and its sum.
    $told = @($events | Where-Object { $_.k -cne 'command' -or $_.command -ne $last.order -or $_.phase -ceq 'start' }); $rest = @($events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $last.order -and $_.phase -cne 'start' }); $events = $told
    $events += @{ k = 'die'; f = $act; step = $step; rule = 9000 + $n; roll = 'skill'; by = 'rider'; rolls = 1; die = 20; value = 9 }
    $events += @{ k = 'skill'; f = $act; step = $step; id = 9000 + $n; parent = 0; by = 'rider'; to = $null; d20 = 9; total = 24; passed = $true; stat = 'SkillThievery'; dc = 20; value = 15; modifiers = @(); source = $null }
    $events += $rest
    $attempts += @{ by = 'rider'; what = 'disarmed'; frame = $act; order = $last.order; mounted = $mounted; mover = @(8.4, 0.0, 0.0); body = 0.9; ahead = $true; rider = $(if ($mounted) { @{ at = @(8.5, 1.4, 0.0); body = 0.5; ahead = $false } } else { @{ at = @(8.4, 0.0, 0.0); body = 0.9; ahead = $true } }); on = $false; inReach = $true; radius = 2.0; riderDistance = 2.6; seat = $(if ($mounted) { 0.1 } else { 0.0 }); riderWalks = -not $mounted; way = 0; walk = 0; trapActive = $false }
    $steps += @{ id = $step; do = 'trap'; result = @{ injected = $true; at = @(11.0, 0.0, 0.0); friend = @(7.0, 0.0, 3.0); other = @(7.0, 0.0, -6.0); goals = @(@(0.0, 0.0, 0.0), @(0.0, 0.0, 3.0)); otherTo = @(0.0, 0.0, -6.0); removed = $true; entered = @(); stages = $stages; attempts = $attempts
        trap = @{ kind = 'Trap:00'; dc = 20; dcShift = 0; margin = 5; radius = 1.5; trickery = 15; armed = $true; revealed = $true; usable = $true; ground = 1; after = $false; shown = $false } } }
}
$row = 0; foreach ($event in $events) { $row++; $event.n = $row }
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
function Roll([string]$Id, [string]$Kind = 'skill') { return @($run.events | Where-Object { $_.k -ceq $Kind -and $_.step -ceq $Id })[0] }
# The game's own bare failure: a low die, the sum below the trap's number, the trap still armed.
function Fail([string]$Id) { (Attempt $Id).what = 'failed'; (Attempt $Id).trapActive = $true; (Row $Id).trap.after = $true; (Roll $Id 'die').value = 2; (Roll $Id).d20 = 2; (Roll $Id).total = 17; (Roll $Id).passed = $false }
function Orders([string]$Id, [string]$Unit) { return @($run.events | Where-Object { $_.step -ceq $Id -and $_.k -ceq 'command' -and $_.unit -ceq $Unit }) }
Test-Trap 'a sound run' ''
Test-Trap 'a bare failure, after which the trap is still armed' '' { Fail 'riding' }
Test-Trap 'a bare failure on foot' '' { Fail 'foot' }
Test-Trap 'a trap nobody tried' 'tried 0 time(s)' { (Row 'riding').attempts = @((Row 'riding').attempts | Where-Object { $_.what -ceq 'no skill' }) }
Test-Trap 'a trap tried twice' 'tried 2 time(s)' { (Row 'riding').attempts = @((Row 'riding').attempts) + @(Attempt 'riding') }
Test-Trap 'a trap set off by the attempt' 'set off by rider' { (Attempt 'riding').what = 'set off' }
Test-Trap 'a friend who tried it' 'by second' { (Attempt 'riding').by = 'second' }
Test-Trap 'a rider who got off for it' 'mounted: False' { (Attempt 'riding').mounted = $false }
Test-Trap 'a rider beside the mount' 'was not carried' { (Attempt 'riding').seat = 1.5 }
Test-Trap 'an attempt from afar' 'out of the order' { (Attempt 'riding').inReach = $false }
Test-Trap 'an order whose own point was reached while the pair was metres away' 'before the mover had reached it' { (Attempt 'riding').mover = @(6.0, 0.0, 0.0); (Attempt 'riding').ahead = $false; (Attempt 'riding').rider.ahead = $false }
Test-Trap 'a slope on which the rider''s body reaches the trap and the mount''s does not' '' { (Row 'riding').at = @(11.0, 0.65, 0.0); (Attempt 'riding').mover = @(8.35, 0.0, 0.0); (Attempt 'riding').ahead = $false; (Attempt 'riding').seat = 0.47; (Attempt 'riding').rider = @{ at = @(8.82, 1.4, 0.0); body = 0.5; ahead = $true } }
Test-Trap 'the same slope, and neither body reaches it' 'before the mover had reached it' { (Row 'riding').at = @(11.0, 0.65, 0.0); (Attempt 'riding').mover = @(8.3, 0.0, 0.0); (Attempt 'riding').ahead = $false; (Attempt 'riding').rider = @{ at = @(8.77, 1.4, 0.0); body = 0.5; ahead = $false } }
Test-Trap 'a rider who says it is there and is not' 'before the mover had reached it' { (Attempt 'riding').ahead = $false; (Attempt 'riding').rider.ahead = $true }
Test-Trap 'the mount''s distance with the rider''s word' 'before the mover had reached it' { (Attempt 'riding').ahead = $false; (Attempt 'riding').rider = @{ at = @(8.5, 1.4, 0.0); body = 0.5; ahead = $true } }
Test-Trap 'a mover that says it is there and is not' 'before the mover had reached it' { (Attempt 'riding').mover = @(7.0, 0.0, 0.0) }
Test-Trap 'a pair that never moved' 'came no nearer' { (Attempt 'riding').mover = @(5.1, 0.0, 0.0) }
Test-Trap 'a pair on the trap''s ground by the game''s word' 'stood on the trap' { (Attempt 'riding').on = $true }
Test-Trap 'somebody who walked onto the trap' 'walked onto the trap' { (Row 'riding').entered = @('second') }
Test-Trap 'a disarmed trap, after which the game cut the movement of the hand short' '' { @(Orders 'riding' 'rider' | Where-Object { $_.phase -ceq 'end' })[0].result = 'Interrupt' }
Test-Trap 'the same on foot' '' { @(Orders 'foot' 'rider' | Where-Object { $_.phase -ceq 'end' -and $_.type -ceq 'UnitInteractWithObject' })[0].result = 'Interrupt' }
Test-Trap 'an order cut short after a bare failure' 'the rider''s order went' { Fail 'riding'; @(Orders 'riding' 'rider' | Where-Object { $_.phase -ceq 'end' })[0].result = 'Interrupt' }
Test-Trap 'an act without a success' 'the rider''s order went' { @(Orders 'riding' 'rider' | Where-Object { $_.phase -ceq 'act' })[0].result = 'None' }
Test-Trap 'a mount that went on moving without a way' 'the mount went on moving after the click' { (Stage 'riding' 'click').inputs[1].after = @($true, $false, $true) }
Test-Trap 'a mount called off later that had gone on moving' 'the mount went on moving after the click' { (Stage 'held' 'click').inputs[1].after = @($true, $false, $true) }
Test-Trap 'a mount that went on moving after the second click' 'the mount went on moving after the click of ''again''' { (Stage 'held' 'again').inputs[1].after = @($true, $false, $false) }
Test-Trap 'a mount already on its second way when the click returns' '' { $c = Stage 'held' 'again'; $c.walksClicked = @([int]$c.approaches[0].move, 0, 0); $c.inputs[1].after = @($true, $false, $false) }
Test-Trap 'a mount already on its way to the trap when the click returns' '' { $c = Stage 'riding' 'click'; $c.walksClicked = @([int]$c.approaches[0].move, 0, [int]$c.walksClicked[2]); $c.inputs[1].after = @($true, $false, $true) }
Test-Trap 'an act that failed' 'the rider''s order went' { @(Orders 'riding' 'rider' | Where-Object { $_.phase -ceq 'act' })[0].result = 'Fail' }
Test-Trap 'a pair that stood on the trap' 'stood on the trap' { (Attempt 'riding').mover = @(10.0, 0.0, 0.0) }
Test-Trap 'an attempt without a roll' '0 skill roll(s)' { $run.events = @($run.events | Where-Object { $_.k -cne 'skill' -or $_.step -cne 'riding' }) }
Test-Trap 'a check made by somebody else' '1 skill roll(s)' { (Roll 'riding').by = 'second' }
Test-Trap 'a check without its maker' '1 skill roll(s)' { (Roll 'riding').by = $null }
Test-Trap 'a check without a die' 'no die of the game' { $run.events = @($run.events | Where-Object { $_.k -cne 'die' -or $_.step -cne 'riding' }) }
Test-Trap 'a check whose d20 is zero' 'no die of the game' { (Roll 'riding').d20 = 0; (Roll 'riding').total = 15 }
Test-Trap 'a die of another check' 'no die of the game' { (Roll 'riding' 'die').rule = 77 }
Test-Trap 'a die of another number' 'no die of the game' { (Roll 'riding' 'die').value = 12 }
Test-Trap 'a second die of the same check' 'no die of the game' { $run.events += @(Roll 'riding' 'die' | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.value = 3; $c }) }
Test-Trap 'two dice thrown at once' 'no die of the game' { (Roll 'riding' 'die').rolls = 2 }
Test-Trap 'a die of another size' 'no die of the game' { (Roll 'riding' 'die').die = 6 }
Test-Trap 'a failure so bad that the game sets the trap off' 'was not set off' { Fail 'riding'; (Row 'riding').trap.margin = 2 }
Test-Trap 'a check of Trickery between the steps' '6 checks of Trickery' { $run.events += @(Roll 'riding' | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.step = 'out-3'; $c.id = 777; $c }) }
Test-Trap 'an order for a thing between the steps' 'another order for a thing' { $run.events += @(Orders 'riding' 'rider' | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.step = 'out-3'; $c.command = 907; $c }) }
Test-Trap 'a die the test had set' 'no die of the game' { (Roll 'riding' 'die') | Add-Member forced 1 }
Test-Trap 'a check against another number' 'the check was against' { (Roll 'riding').dc = 12 }
Test-Trap 'a sum that is not the die and the skill' 'the check gave' { (Roll 'riding').total = 30 }
Test-Trap 'a failed check after which the trap is disarmed' 'the check gave' { (Roll 'riding' 'die').value = 2; (Roll 'riding').d20 = 2; (Roll 'riding').total = 17; (Roll 'riding').passed = $false }
Test-Trap 'a passed check after which the trap is still armed' 'the check gave' { (Attempt 'riding').what = 'failed'; (Attempt 'riding').trapActive = $true; (Row 'riding').trap.after = $true }
Test-Trap 'a mouse that never came' 'never rested on the trap' { (Stage 'riding' 'hover').hovers = @() }
Test-Trap 'a mouse that never left' 'never rested on the trap' { (Stage 'foot' 'hover').hovers = @((Stage 'foot' 'hover').hovers)[0] }
Test-Trap 'a trap that did not notice the mouse' 'never rested on the trap' { (Stage 'riding' 'hover').highlighted = $false }
Test-Trap 'no way of the mount to the trap' '0 way(s)' { (Stage 'riding' 'click').approaches = @(); (Stage 'riding' 'click').bindsAfter = 4; (Stage 'riding' 'click').terminalsAfter = 4 }
Test-Trap 'two ways for one order' '2 begun' { (Stage 'riding' 'click').bindsAfter = 6 }
Test-Trap 'a way that began twice' 'took 2 start(s)' { (Stage 'riding' 'click').outcome.moves = 2 }
Test-Trap 'a way that did not arrive' 'arrived: False' { (Stage 'riding' 'click').outcome.satisfied = $false }
Test-Trap 'a way for another order' 'belonged to order 900' { @((Stage 'riding' 'click').approaches)[0].order = 900 }
Test-Trap 'a way of another pair' 'of second' { @((Stage 'riding' 'click').approaches)[0].rider = 'second' }
Test-Trap 'another way that nobody counted' 'another way to the trap' { $run.events += @(Orders 'riding' 'riderMount' | Select-Object -Last 1 | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.type = 'MountedApproachMove'; $c.command = 901; $c }) }
Test-Trap 'a second way that the step itself saw' '2 way(s)' { (Stage 'riding' 'click').approaches = @((Stage 'riding' 'click').approaches) + @((Stage 'riding' 'click').approaches) }
Test-Trap 'a way that the game itself ended on arrival' '' { $way = @((Stage 'riding' 'click').approaches)[0]; $way.result = 'Success'
    $run.events += @('start','act','end' | ForEach-Object { [pscustomobject]@{ k = 'command'; f = $way.released; step = 'riding'; command = $way.move; unit = 'riderMount'; type = 'MountedApproachMove'; phase = $_; result = $(if ($_ -ceq 'end') { 'Success' } else { 'None' }) } }) }
Test-Trap 'a way that nobody saw end' 'did not begin and end within it' { @((Stage 'riding' 'click').approaches)[0].PSObject.Properties.Remove('released') }
Test-Trap 'a way that was let go while the mount went on' 'did not begin and end within it' { @((Stage 'riding' 'click').approaches)[0].finished = $false }
Test-Trap 'a mount still on that way at the attempt' 'still on the way to the trap' { (Attempt 'riding').way = @((Stage 'riding' 'click').approaches)[0].move }
Test-Trap 'a mount on any walk at the attempt' 'still on the way to the trap' { (Attempt 'riding').walk = 905 }
Test-Trap 'a way that outlived the roll' 'still on its way when the rider tried it' { @((Stage 'riding' 'click').approaches)[0].released = 240 }
Test-Trap 'a way that went on after Hold' 'did not end when it was called off' { @((Stage 'held' 'click').approaches)[0].released = 190 }
Test-Trap 'a way that had arrived before it was called off' 'did not end when it was called off' { @((Stage 'held' 'click').approaches)[0].result = 'Success' }
Test-Trap 'a way begun while the mouse rested there' '''hover'' had' { (Stage 'riding' 'hover').bindsAfter = 5 }
Test-Trap 'an animal that set off after the click' 'secondMount was not walking when ''click'' began' { (Stage 'riding' 'click').moving = @($true,$true,$false) }
Test-Trap 'a friend whose walk had arrived before the click' 'second was not walking when ''click'' began' { (Stage 'riding' 'click').arrived = @($false,$true,$false) }
Test-Trap 'a mount that only set off after the mouse' 'riderMount was not walking when ''hover'' began' { (Stage 'held' 'hover').moving = @($false,$true,$true) }
Test-Trap 'an animal that stood while the mouse rested there' 'secondMount stood still during ''hover''' { (Stage 'riding' 'hover').to[2] = (Stage 'riding' 'hover').from[2] }
function Input([string]$Id, [string]$What, [string]$Does) { return @((Stage $Id $What).inputs | Where-Object { $_.what -ceq $Does })[0] }
Test-Trap 'an animal the click stopped for a moment' 'secondMount was moving before ''click'' of ''click'': True, and after it: False' { (Input 'riding' 'click' 'click').after = @($false,$false,$false) }
Test-Trap 'an animal that Hold stopped for a moment' 'secondMount was moving before ''call off'' of ''click'': True' { (Input 'held' 'click' 'call off').after = @($false,$false,$false) }
Test-Trap 'an animal the second click stopped for a moment' 'secondMount was moving before ''click'' of ''again'': True' { (Input 'held' 'again' 'click').before = @($false,$false,$true) }
Test-Trap 'a mouse that stopped the animal for a moment' 'secondMount was moving before ''on'' of ''hover''' { (Input 'foot' 'hover' 'on').after = @($true,$true,$false) }
Test-Trap 'a mouse that stopped the friend when it left' 'second was moving before ''off'' of ''hover''' { (Input 'riding' 'hover' 'off').after = @($true,$false,$true) }
Test-Trap 'a refused order that stopped the pair for a moment' 'riderMount was moving before ''click'' of ''refused''' { (Input 'riding' 'refused' 'click').after = @($false,$true,$true) }
Test-Trap 'a selection that stopped the pair, and not the click' 'riderMount was moving before ''select'' of ''click''' { (Input 'riding' 'click' 'select').after = @($false,$true,$true) }
Test-Trap 'a selection that stopped the friend, and not the click' 'second was moving before ''select'' of ''click''' { (Input 'foot' 'click' 'select').after = @($true,$false,$true) }
Test-Trap 'a selection that stopped the way to the trap, and not Hold' 'riderMount was moving before ''select rider'' of ''click''' { (Input 'held' 'click' 'select rider').after = @($false,$false,$true) }
Test-Trap 'a mount that stood when it was called off' 'was not moving when it was called off' { (Stage 'stopped' 'click').carrying.moving = $false }
Test-Trap 'a stage that does not say who moved' '''click'' of ''click'' does not say who was moving' { (Stage 'riding' 'click').inputs = @((Input 'riding' 'click' 'select')) }
Test-Trap 'a refused order that does not say who moved' 'the player did ''select'' in ''refused''' { (Stage 'riding' 'refused').inputs = @((Input 'riding' 'refused' 'select')) }
Test-Trap 'an animal sent off again by the click' 'off its walk' { (Stage 'riding' 'click').walksClicked = @(0,0,902) }
Test-Trap 'an animal with a second walk' 'secondMount had another walk' { $run.events += @(Orders 'riding' 'secondMount' | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.command = 903; $c }) }
Test-Trap 'a walk replaced while the mouse rested there' 'one and the same walk' { (Stage 'riding' 'hover').walksAfter = @(904,(Stage 'riding' 'hover').walks[1],(Stage 'riding' 'hover').walks[2]) }
Test-Trap 'two rolls' '2 skill roll(s)' { $run.events += @($run.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'riding' }) }
Test-Trap 'a roll of another skill instead' '0 skill roll(s)' { @($run.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'riding' })[0].stat = 'SkillPerception' }
Test-Trap 'a roll outside the order' 'did not belong' { @($run.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'riding' })[0].f = 150 }
Test-Trap 'somebody who noticed something on the way' '' { $run.events += @(Roll 'riding' | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.stat = 'SkillPerception'; $c.by = 'second'; $c.id = 778; $c.f = 120; $c }) }
Test-Trap 'a die that fell before the click' 'did not belong' { (Roll 'riding' 'die').f = 120 }
Test-Trap 'a die after its own check' 'did not belong' { $die = Roll 'riding' 'die'; $check = Roll 'riding'; $n = $die.n; $die.n = $check.n; $check.n = $n }
Test-Trap 'a check told after the act' 'did not belong' { (Roll 'riding').n = 9000 }
Test-Trap 'a check before the order began' 'did not belong' { (Roll 'riding').n = 2; (Roll 'riding' 'die').n = 1 }
Test-Trap 'a friend with another walk after the click' 'second had another walk' { $run.events += @(Orders 'riding' 'second' | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.command = 908; $c.f = 180; $c }) }
Test-Trap 'a mount with another walk during Hold' 'riderMount had another walk' { $run.events += @(Orders 'held' 'riderMount' | Select-Object -First 1 | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.command = 909; $c.f = 200; $c }) }
Test-Trap 'a walk that was replaced before all three were on their way' '' { $run.events += @(Orders 'riding' 'second' | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.command = 910; $c.f = 101; $c }) }
Test-Trap 'a walk of the animal that was replaced before all three were on their way' '' { $run.events += @(Orders 'riding' 'secondMount' | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.command = 912; $c.f = 101; $c }) }
Test-Trap 'somebody who noticed something before the click' '' { $run.events += @(Roll 'riding' | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.stat = 'SkillPerception'; $c.by = 'second'; $c.id = 776; $c.f = [int](Stage 'riding' 'click').frame - 1; $c }) }
Test-Trap 'a check of Trickery before the click' 'did not belong to the order' { $c = @(Roll 'riding')[0]; $c.f = [int](Stage 'riding' 'click').frame - 1 }
Test-Trap 'a friend who went off while the pair was on its way, before Hold' 'the friend went on' { (Stage 'held' 'click').friendStrayed = 1.4 }
Test-Trap 'a way that was no longer the mount''s own at Hold' 'no live way carried the order' { (Stage 'held' 'click').carrying.installed = $false }
Test-Trap 'a pair that had come nearer before the way began' 'no live way carried the order' { (Stage 'held' 'click').carrying.closed = 0.1 }
Test-Trap 'a check of Trickery while the mouse rested there' 'skill roll(s)' { $run.events += @(Roll 'riding' | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.id = 779; $c.f = 131; $c }) }
Test-Trap 'a friend who went off and came back' 'the friend went on' { (Stage 'held' 'again').friendStrayed = 2.0 }
Test-Trap 'a friend sent elsewhere than the formation' 'from where the step had looked' { (Stage 'riding' 'walk').targets[1] = @(0.0, 0.0, 5.0) }
Test-Trap 'an animal sent on its way with somebody else' 'not sent on its way alone' { (Stage 'riding' 'walk').selectedOther = @('second','secondMount') }
Test-Trap 'another selection under the mouse' 'was selected for ''hover''' { (Stage 'riding' 'hover').selected = @('rider') }
Test-Trap 'Hold given to both' 'was selected to call it off' { (Stage 'held' 'click').calledOffBy = @('rider','second') }
Test-Trap 'a pair that went the other way before Hold' 'was not on its way to the trap' { (Stage 'held' 'click').interrupted = @(4.1, 0.0, 0.0) }
Test-Trap 'a way first seen after Hold' 'no live way carried the order' { @((Stage 'held' 'click').approaches)[0].frame = 161; @((Stage 'held' 'click').approaches)[0].released = 162 }
Test-Trap 'a way that was over at Hold' 'no live way carried the order' { (Stage 'held' 'click').carrying.finished = $true }
Test-Trap 'a live way for another order' 'no live way carried the order' { (Stage 'held' 'click').carrying.order = 911 }
Test-Trap 'a ride to another place than asked' 'did not go where it was sent' { (Stage 'walked' 'click').ride.asked = @(1.0, 0.0, 0.0) }
Test-Trap 'a disarmed trap that is still armed' 'armed afterwards' { (Row 'riding').trap.after = $true }
Test-Trap 'a trap nobody had found' 'no armed trap' { (Row 'riding').trap.revealed = $false }
Test-Trap 'a trap that was never armed' 'no armed trap' { (Row 'riding').trap.armed = $false }
Test-Trap 'a trap without ground' 'no armed trap' { (Row 'riding').trap.ground = 0 }
Test-Trap 'a run from before the ground was asked for' "property 'ground' cannot be found" { (Row 'riding').trap.PSObject.Properties.Remove('ground') }
Test-Trap 'a trap at the rider''s feet' 'not 4 to 30' { (Row 'riding').at = @(8.0, 0.0, 0.0) }
Test-Trap 'only the rider selected' 'was selected for' { (Stage 'riding' 'click').selected = @('rider') }
Test-Trap 'a mount that went on after the click' 'the walk of riderMount ended with Success' { @(Orders 'riding' 'riderMount' | Where-Object { $_.phase -ceq 'end' })[0].result = 'Success' }
Test-Trap 'a friend who stopped late' 'the walk of second' { @(Orders 'riding' 'second' | Where-Object { $_.phase -ceq 'end' })[0].f = 170 }
Test-Trap 'a mount that stopped a frame after the click' 'the walk of riderMount ended' { @(Orders 'riding' 'riderMount' | Where-Object { $_.phase -ceq 'end' })[0].f = 139 }
Test-Trap 'a mount still on its walk when the click returned' 'riderMount was still on a walk' { (Stage 'riding' 'click').walksClicked[0] = (Stage 'riding' 'click').walks[0] }
Test-Trap 'a friend still on the walk when the click returned' 'second was still on a walk' { (Stage 'foot' 'click').walksClicked[1] = (Stage 'foot' 'click').walks[1] }
Test-Trap 'a mount already on its way to the trap when the click returned' '' { (Stage 'riding' 'click').walksClicked[0] = @((Stage 'riding' 'click').approaches)[0].move }
Test-Trap 'a stop that never reached the mount' 'with 0 stop(s)' { (Stage 'riding' 'click').stopsAfter = 7 }
Test-Trap 'a travel that the order had to end because the stop had not' 'ended 1 travel(s)' { (Stage 'riding' 'click').replacedAfter = 3 }
Test-Trap 'a stop by the refused order' 'stopped the mount' { (Stage 'riding' 'refused').stopsAfter = 8 }
Test-Trap 'somebody else selected for the walk' 'was selected for' { (Stage 'foot' 'walk').selected = @('rider') }
Test-Trap 'a friend who came along' 'the friend went on' { (Stage 'riding' 'click').to[1] = @(9.0, 0.0, 3.0) }
Test-Trap 'a stop already by the mouse on the trap' 'the walk of riderMount was over before the click' { @(Orders 'riding' 'riderMount' | Where-Object { $_.phase -ceq 'end' })[0].f = 131 }
Test-Trap 'somebody who stood still while the mouse rested there' 'stood still during ''hover''' { (Stage 'riding' 'hover').to = (Stage 'riding' 'hover').from }
Test-Trap 'an order the friend was given after all' 'was not refused' { (Stage 'foot' 'refused').clicked = $true }
Test-Trap 'an animal that was stopped, too' 'did not finish its own walk' { @(Orders 'riding' 'secondMount' | Where-Object { $_.phase -ceq 'end' })[0].result = 'Interrupt' }
Test-Trap 'an animal that arrived before the click' 'the walk of secondMount was over before the click' { @(Orders 'riding' 'secondMount') | ForEach-Object { $_.f = 120 } }
Test-Trap 'a second order for one click' 'unexpected order' { $run.events += @(Orders 'riding' 'rider' | Select-Object -Last 1 | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.command = 900; $c }) }
Test-Trap 'a carried rider who walked' 'a walk of their own' { $run.events += @(Orders 'riding' 'riderMount' | Select-Object -Last 1 | ForEach-Object { $c = $_ | ConvertTo-Json | ConvertFrom-Json; $c.unit = 'rider'; $c.command = 906; $c }) }
Test-Trap 'somebody busy at the end' 'still busy' { (Stage 'riding' 'click').idle = @($true, $false, $true) }
Test-Trap 'a trap left behind' 'was not removed' { (Row 'held').removed = $false }
Test-Trap 'a Hold that ended nothing' 'did not end at that moment' { @(Orders 'held' 'rider' | Where-Object { $_.result -ceq 'Interrupt' })[0].f = 300 }
Test-Trap 'an attempt although it was called off' 'still on its way when the rider tried it' { (Attempt 'stopped').frame = 250; (Roll 'stopped' 'die').f = 250; @($run.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'stopped' })[0].f = 250; @(Orders 'stopped' 'rider' | Where-Object { $_.phase -ceq 'act' })[0].f = 250 }
Test-Trap 'a mount that rode on after Stop' 'the mount went on' { (Stage 'stopped' 'click').to[0] = @(8.4, 0.0, 0.0) }
Test-Trap 'a mount that rode off after Hold and came back' 'the mount went on' { (Stage 'held' 'click').strayed = 3.0 }
Test-Trap 'no ride at all' 'did not carry out the ride' { $id = (Stage 'walked' 'click').ride.order; $run.events = @($run.events | Where-Object { $_.k -cne 'command' -or $_.command -ne $id }); (Stage 'walked' 'click').PSObject.Properties.Remove('ride') }
Test-Trap 'a ride that the step did not know of' 'riderMount had another walk' { (Stage 'walked' 'click').PSObject.Properties.Remove('ride') }
Test-Trap 'a ride that the game never saw arrive' 'did not carry out the ride' { $id = (Stage 'walked' 'click').ride.order; @(Orders 'walked' 'riderMount' | Where-Object { $_.command -eq $id -and $_.phase -ceq 'end' })[0].result = 'Interrupt' }
Test-Trap 'a ride to a place near the trap' 'did not go where it was sent' { (Stage 'walked' 'click').ride.to = @(8.0, 0.0, 0.0) }
Test-Trap 'a ride begun before the attempt was called off' 'did not carry out the ride' { $id = (Stage 'walked' 'click').ride.order; @(Orders 'walked' 'riderMount' | Where-Object { $_.command -eq $id -and $_.phase -ceq 'start' })[0].f = 150 }
Test-Trap 'a ride that was not carried out' 'did not go where it was sent' { (Stage 'walked' 'click').to[0] = @(6.0, 0.0, 0.0) }
Test-Trap 'a pair that stayed mounted' 'did not dismount' { $run.finish.mounted = 1 }
Write-Output "TOTAL PASS=$passed FAIL=0"
