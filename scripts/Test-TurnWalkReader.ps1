# The reader of plain rides inside the pair's own turns (runtime/Assert-TurnWalk.ps1) on made-up runs: a displacement alone proves no ride. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
function Case([string]$Name, [scriptblock]$Body) { & $Body }
$reader = Join-Path $PSScriptRoot 'runtime/Assert-TurnWalk.ps1'
function New-States([double]$X, [double]$Spent) { return @(foreach ($u in 'rider','riderMount') { @{ unit = $u; life = 'Conscious'; combat = $true; at = @($X, 0.0, $(if ($u -ceq 'rider') { 0.3 } else { 0.0 })); actions = @(0.0, $(if ($u -ceq 'rider') { 0.0 } else { $Spent }), 0.0, 1) } }) }
function New-Ride([int]$N, [double]$From, [double]$To) {
    return @{ id = "walk-$N"; do = 'move'; before = (New-States $From $(if ($N -eq 3) { 3 } else { 0 })); after = (New-States $To 3); result = @{ gap = 0.05; orders = 1; walks = @(, @(, @($(if ($N -eq 3) { 2.05 } else { 4.1 }), 1.5, 40, 54, 53))); shifts = @(0.0) } }
}
$script:n = 0
function New-Event([string]$Step, [int]$Turn, $More) { $script:n++; return @{ n = $script:n; step = $Step; turn = @($Turn, 'rider', (100.5 + $Turn)) } + $More }
$seat = @{ unit = 'rider'; mounted = $true; companion = @{ species = 'Horse'; blueprint = 'pet'; pairProfile = 'profile' } }
$events = @(foreach ($i in 1..3) { foreach ($phase in 'start','act','end') { New-Event "walk-$i" $i @{ k = 'command'; command = $i; unit = 'riderMount'; type = 'UnitMoveTo'; phase = $phase; result = $(if ($phase -ceq 'start') { 'None' } else { 'Success' }) } } })
$events += New-Event 'hit-3' 3 @{ k = 'attack'; by = 'rider'; to = 't-pair'; opportunity = $false }
$events += New-Event 'own-3' 3 @{ k = 'attack'; by = 'riderMount'; to = 't-pair'; opportunity = $false }
$healthy = ConvertTo-Json -Depth 12 -Compress -InputObject @{ plan = @{ name = 'made-up' }; finish = @{ mounted = 0 }; events = $events
    steps = @(@{ id = 'seen'; do = 'observe'; result = @{ seat = @($seat) } }, (New-Ride 1 0 4), (New-Ride 2 4 0), (New-Ride 3 0 2), @{ id = 'off'; do = 'dismount'; result = @{ dismounted = $true } }) }
$passed = 0
function Test-Ride([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $run = ConvertFrom-Json -InputObject $healthy; & $Change
    $said = $null; try { [void](& $reader $run 'Horse' 'pet' 'profile') } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
Test-Ride 'three rides in three turns' ''
Test-Ride 'a displacement without any move' 'no single completed move' { $run.events = @($run.events | Where-Object { $_.step -cne 'walk-1' }) }
Test-Ride 'an interrupted move' 'no single completed move' { @($run.events | Where-Object { $_.step -ceq 'walk-2' -and $_.phase -ceq 'end' })[0].result = 'Interrupt' }
Test-Ride 'the rider walking under its own order' 'no single completed move' { @($run.events | Where-Object { $_.step -ceq 'walk-2' })[0].unit = 'rider' }
Test-Ride 'no path measured' 'measured a path of 0 m' { $run.steps[1].result.walks = @(, @()) }
Test-Ride 'a ride in an enemy''s turn' 'did not take place in one turn of the pair' { $run.events | Where-Object { $_.step -ceq 'walk-1' } | ForEach-Object { $_.turn[1] = 't-pair' } }
Test-Ride 'a ride through two turns' 'did not take place in one turn of the pair' { @($run.events | Where-Object { $_.step -ceq 'walk-1' })[2].turn[0] = 2 }
Test-Ride 'two rides in one turn' 'Both rides were in one turn' { $run.events | Where-Object { $_.step -ceq 'walk-2' } | ForEach-Object { $_.turn = @(1, 'rider', 101.5) } }
Test-Ride 'an attack from an earlier turn' 'was in another turn than the ride' { @($run.events | Where-Object { $_.step -ceq 'hit-3' })[0].turn = @(2, 'rider', 102.5) }
Test-Ride 'the third ride in the second turn' 'in the turn of an earlier one' { $run.events | Where-Object { $_.step -clike '*-3' } | ForEach-Object { $_.turn = @(2, 'rider', 102.5) } }
Test-Ride 'the mount''s attack in another turn, seen while stopping' 'stop-3 was in another turn than the ride' { $e = @($run.events | Where-Object { $_.step -ceq 'own-3' })[0]; $e.step = 'stop-3'; $e.turn = @(2, 'rider', 102.5) }
Test-Ride 'a move that only ends' 'no single completed move' { $run.events = @($run.events | Where-Object { -not ($_.step -ceq 'walk-1' -and $_.phase -cne 'end') }) }
Test-Ride 'the start of one move and the end of another' 'no single completed move' { @($run.events | Where-Object { $_.step -ceq 'walk-1' -and $_.phase -ceq 'end' })[0].command = 99 }
Test-Ride 'one jump of 4 m' 'moved in 1 frame(s)' { $run.steps[1].result.walks = @(, @(, @(4.0, 0.0, 40, 1, 0))) }
Test-Ride 'a push off the path' 'moved in 40 frame(s), 12' { $run.steps[1].result.walks = @(, @(, @(4.0, 1.5, 40, 40, 12))) }
Test-Ride 'a ride while game time stands still' '' { $run.steps[1].result.walks = @(, @(, @(4.3, 0.0, 40, 27, 26))) }
Test-Ride 'a ride that cost nothing' 'cost the mount no move action' { @($run.steps[1].after)[1].actions[1] = 0.0 }
Test-Ride 'a long ride after a full attack' 'more than the one step left' { foreach ($s in @($run.steps[3].after)) { $s.at[0] = 4.0 } }
Test-Ride 'a last ride with the move action still there' 'had not spent its move action' { @($run.steps[3].before)[1].actions[1] = 0.0 }
Test-Ride 'a last step that cost movement' 'cost the mount movement' { @($run.steps[3].after)[1].actions[1] = 6.0 }
Test-Ride 'a ride that the rider paid for' 'cost the rider a move action' { @($run.steps[1].after)[0].actions[1] = 3.0 }
Test-Ride 'a last step along a far longer path' 'measured a path of 4.1 m' { $run.steps[3].result.walks = @(, @(, @(4.1, 1.5, 40, 54, 53))) }
Test-Ride 'a rider left behind' 'stand' { @($run.steps[1].after)[0].at[2] = 1.4 }
Write-Output "Turn walk reader: $passed passed"
