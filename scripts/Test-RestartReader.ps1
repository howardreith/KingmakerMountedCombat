# The reader of a fight that a scene ends and starts again (runtime/cavalier-plans/restart-tb.assert.ps1) on made-up runs. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
function Case([string]$Name, [scriptblock]$Body) { & $Body }
$reader = Join-Path $PSScriptRoot 'runtime/cavalier-plans/restart-tb.assert.ps1'
$plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/cavalier-plans/restart-tb.json')))
function New-States([double]$X, [double]$Spent) { return @(foreach ($u in 'rider','riderMount') { @{ unit = $u; life = 'Conscious'; combat = $true; at = @($X, 0.0, 0.0); actions = @($(if ($u -ceq 'rider') { $Spent } else { 0.0 }), 0.0, 0.0) } }) }
function New-Hit([string]$Id, [double]$From, [double]$To) { return @{ id = $Id; do = 'attack'; before = (New-States $From 0); after = (New-States $To 6); result = @{ } } }
function New-Frame([string]$At, [string]$Mode, [bool]$Party, [bool]$Fight, [int]$Fighting, $Turn, [bool]$Old, [int]$U = 0) { return @{ at = $At; f = 10 + $U; u = $U; mode = $Mode; party = $Party; fight = $Fight; round = 1; turn = $Turn; oldTurn = $Old; fighting = $Fighting } }
$script:n = 0
function New-Event([string]$Step, [string]$Kind, $Turn, $More) { $script:n++; return @{ n = $script:n; step = $Step; k = $Kind; turn = $Turn } + $More }
$blow = @{ by = 'rider'; to = 't-foe'; opportunity = $false; charge = $false }
$script:order = 0
function New-Blow([string]$Step, $Turn) {
    $script:order++; $c = $script:order
    New-Event $Step 'command' $Turn @{ unit = 'rider'; phase = 'start'; command = $c; t = 1.0 }; New-Event $Step 'attack' $Turn ($blow + @{ order = $c }); New-Event $Step 'command' $Turn @{ unit = 'rider'; phase = 'act'; command = $c; t = 1.5; paid = @(6.0, 0.0, 0.0) }
}
$one = @(1, 'rider', 100.5); $two = @(1, 'rider', 110.5); $foe = @(1, 't-foe', 110.5); $three = @(2, 'rider', 116.5)
$events = @(@(New-Blow 'hit-first' $one) + @(New-Event 'turn-next' 'turn' $two @{ unit = 'rider'; phase = 'start' }) + @(New-Event 'turn-next' 'turn' $two @{ unit = 'riderMount'; phase = 'start' }) +
    @(New-Blow 'hit-next' $two) + @(New-Event 'end-next' 'turn' $foe @{ unit = 't-foe'; phase = 'start' }) + @(New-Event 'turn-third' 'turn' $three @{ unit = 'rider'; phase = 'start' }) +
    @(New-Event 'turn-third' 'turn' $three @{ unit = 'riderMount'; phase = 'start' }) + @(New-Blow 'hit-third' $three))
$scene = @{ id = 'scene'; do = 'scene'; result = @{ injected = $true; another = $true; notices = @(@{ party = $false; f = 18; u = 7 }, @{ party = $true; f = 18; u = 7 }); fighters = @('rider','riderMount','t-foe'); rows = @((New-Frame 'before' 'Default' $true $true 3 'rider' $true), (New-Frame 'left' 'Cutscene' $true $true 0 $null $false 1)) +
    @(foreach ($u in 2..7) { New-Frame 'scene' 'Cutscene' $true $true 0 $null $false $u }) + @(New-Frame 'after' 'Default' $true $true 3 $null $false 8) } }
$healthy = ConvertTo-Json -Depth 12 -Compress -InputObject @{ plan = $plan; finish = @{ mounted = 0 }; events = $events
    steps = @((New-Hit 'hit-first' 0 0), $scene, @{ id = 'turn-next'; do = 'wait'; result = @{ ended = @() } }, (New-Hit 'hit-next' 0 0), @{ id = 'turn-third'; do = 'wait'; result = @{ ended = @() } }, (New-Hit 'hit-third' 0 3), @{ id = 'off'; do = 'dismount'; result = @{ dismounted = $true } }) }
$passed = 0
function Row([string]$Id) { return @($run.steps | Where-Object { $_.id -ceq $Id })[0] }
function Events([string]$Step, [string]$Kind) { return @($run.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq $Kind }) }
function Test-Restart([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $run = ConvertFrom-Json -InputObject $healthy; & $Change
    $said = $null; try { [void](& $reader $run) } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
Test-Restart 'a restart and two blows' ''
Test-Restart 'the whole party in the fight' '' { $r = (Row 'scene').result; $r.fighters = @($r.fighters) + 'owner','ownerMount','main'; $r.rows[0].fighting = 6; $r.rows[-1].fighting = 6 }
Test-Restart 'one of the party who did not come back' 'did not come back' { $r = (Row 'scene').result; $r.fighters = @($r.fighters) + 'main'; $r.rows[0].fighting = 4 }
Test-Restart 'a stranger in the fight' 'did not begin in the pair' { $r = (Row 'scene').result; $r.fighters = @($r.fighters) + 'x'; $r.rows[0].fighting = 4; $r.rows[-1].fighting = 4 }
Test-Restart 'the next round of the same fight' 'did not announce' { (Row 'scene').result.notices = @() }
Test-Restart 'a start without an end' 'did not announce' { $r = (Row 'scene').result; $r.notices = @($r.notices[1]) }
Test-Restart 'notices in different updates of one frame' 'only the spaced case' { (Row 'scene').result.notices[1].u = 8 }
Test-Restart 'notices in different frames' 'only the spaced case' { (Row 'scene').result.notices[1].f = 19 }
Test-Restart 'an update without a row' 'left no row' { $r = (Row 'scene').result; $r.rows = @($r.rows | Where-Object { $_.u -ne 4 }) }
Test-Restart 'an animal that was never prepared for the first shared turn' 'riderMount was prepared 0 times' { $run.events = @($run.events | Where-Object { -not ($_.step -ceq 'turn-next' -and $_.unit -ceq 'riderMount') }) }
Test-Restart 'an animal prepared during the scene as well' 'outside its two turns' { $e = (Events 'turn-next' 'turn')[1] | Select-Object *; $e.step = 'scene'; $e.turn = @(2, 'rider', 105.5); $run.events = @($e) + @($run.events) }
Test-Restart 'an update of the mod in peace between the fights' 'only the spaced case' { $r = (Row 'scene').result; $last = $r.rows[-1] | Select-Object *; $last.u = 9; $r.rows[-1].party = $false; $r.rows = @($r.rows) + $last }
Test-Restart 'the party out of combat during the scene' 'not the reported case' { (Row 'scene').result.rows[1].party = $false }
Test-Restart 'a scene that left the animal fighting' 'did not take everybody out' { (Row 'scene').result.rows[1].fighting = 1 }
Test-Restart 'the same fight going on' 'did not announce' { (Row 'scene').result.another = $false }
Test-Restart 'the old turn still standing' 'still stood in the second' { (Row 'scene').result.rows[-1].oldTurn = $true }
Test-Restart 'a scene outside the pair''s turn' 'did not begin in the pair' { (Row 'scene').result.rows[0].turn = 't-foe' }
Test-Restart 'no blow in the new fight' 'hit-next is not one ordinary attack' { $run.events = @($run.events | Where-Object { -not ($_.step -ceq 'hit-next') }) }
Test-Restart 'the animal striking instead of the rider' 'hit-next is not one ordinary attack' { (Events 'hit-next' 'attack')[0].by = 'riderMount' }
Test-Restart 'only an attack of opportunity' 'hit-next is not one ordinary attack' { (Events 'hit-next' 'attack')[0].opportunity = $true }
Test-Restart 'an attack of opportunity at an enemy who is put out of reach' '' { $e = (Events 'hit-third' 'attack')[0] | Select-Object *; $e.opportunity = $true; $e.order = 99; $run.events = @($run.events | Where-Object { $_.step -cne 'hit-third' }) + $e + @($run.events | Where-Object { $_.step -ceq 'hit-third' }) }
Test-Restart 'two ordinary blows for one order' 'hit-next is not one ordinary attack' { $run.events = @($run.events) + (Events 'hit-next' 'attack')[0] }
Test-Restart 'a blow in the animal''s turn' 'outside the rider''s turn' { (Events 'hit-next' 'attack')[0].turn[1] = 'riderMount' }
Test-Restart 'a blow that cost nothing' 'cost the rider no whole standard action' { @((Row 'hit-next').after)[0].actions[0] = 0.0 }
Test-Restart 'a blow at half its price' 'hit-next paid 3' { (Events 'hit-next' 'command')[1].paid[0] = 3.0 }
Test-Restart 'half a standard action left after the blow' 'no whole standard action' { @((Row 'hit-next').after)[0].actions[0] = 3.0 }
Test-Restart 'the blows in each other''s turns' 'prepared 0 times' { foreach ($e in @($run.events | Where-Object { $_.step -ceq 'hit-next' })) { $e.turn = @(2, 'rider', 116.5) }; foreach ($e in @($run.events | Where-Object { $_.step -ceq 'hit-third' })) { $e.turn = @(1, 'rider', 110.5) } }
Test-Restart 'a round without the pair' 'consecutive rounds' { foreach ($e in @($run.events | Where-Object { $_.step -cin 'turn-third','hit-third' })) { $e.turn[0] = 3 } }
Test-Restart 'fights that changed before the scene' 'as the scene ended' { foreach ($e in (Row 'scene').result.notices) { $e.f = 10; $e.u = 0 } }
Test-Restart 'a rider who had already acted' 'already spent' { @((Row 'hit-next').before)[0].actions[0] = 6.0 }
Test-Restart 'an animal that had already acted' 'could not act beside' { @((Row 'hit-next').before)[1].actions[0] = 6.0 }
Test-Restart 'the first attack going on by itself' 'went on' { $e = (Events 'hit-first' 'attack')[0] | Select-Object *; $e.step = 'turn-next'; $run.events = @($run.events) + $e }
Test-Restart 'a turn of the animal' 'had a turn of its own' { (Events 'end-next' 'turn')[0].turn[1] = 'riderMount' }
Test-Restart 'a turn of the animal that the plan passed' 'had to be passed' { (Row 'turn-next').result.ended = @(, @(1, 'riderMount')) }
Test-Restart 'two allocations for one turn' 'prepared 2 times' { $run.events = @($run.events) + (Events 'turn-third' 'turn')[1] }
Test-Restart 'both blows in one turn' 'prepared 0 times' { (Events 'hit-third' 'attack')[0].turn = @(1, 'rider', 110.5) }
Test-Restart 'no ride before the last blow' 'did not ride up' { foreach ($s in @((Row 'hit-third').after)) { $s.at[0] = 0.5 } }
Test-Restart 'a pair still mounted at the end' 'did not dismount' { $run.finish.mounted = 1 }
# The shared validator takes the scene as the engine records it, marked as arranged by the plan, and not without the mark.
$run = ConvertFrom-Json -InputObject $healthy; Assert-KmcPlanInjected 'scene' 'scene' (Row 'scene').result
(Row 'scene').result.PSObject.Properties.Remove('injected'); $said = $null; try { Assert-KmcPlanInjected 'scene' 'scene' (Row 'scene').result } catch { $said = $_.Exception.Message }
if ($said -cnotlike '*injected setup*') { throw 'FAIL an unmarked scene: accepted' }; $passed++; Write-Output 'PASS the mark of the scene in the shared validator'
Write-Output "Restart reader: $passed passed"
