# The reader of the companions' own attacks (runtime/Assert-BarebackArms.ps1) on made-up runs: a full attack swings every natural weapon the game says the
# animal bears, and each bite that hit is followed by exactly one trip attempt that names it. Offline; needs no game.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
function Case([string]$Name, [scriptblock]$Body) { }   # the reader's own cases are not run here, only its functions
$bite = 'WolfBite1d6:aa'; $claw = 'Claw1d4:bb'; $gore = 'Gore1d6:cc'; $hoof = 'Hoof1d4:dd'
# Swings: weapon, hit. Trips: the index of the swing it names, its target.
function New-Run([string]$Id, [string[]]$Bears, $Swings, $Trips, [bool]$Full = $true) {
    $events = New-Object System.Collections.ArrayList; $n = 0
    [void]$events.Add([pscustomobject]@{ k = 'command'; id = 1; step = 'hit-own'; unit = 'riderMount'; phase = 'act' })   # a command names no attacker
    foreach ($s in $Swings) {
        $n++; [void]$events.Add([pscustomobject]@{ k = 'attack'; id = 100 + $n; step = 'hit-own'; by = 'riderMount'; to = 't-own'; weapon = $s[0]; category = $(if ($s[0] -clike '*Bite*') { 'Bite' } else { 'Claw' }); count = $(if ($Full) { @($Swings).Count } else { 1 }); full = $Full; roll = 200 + $n; opportunity = $false; charge = $false; order = 1; turn = @(2, 'riderMount', 40.5) })
        [void]$events.Add([pscustomobject]@{ k = 'roll'; id = 200 + $n; step = 'hit-own'; hit = [bool]$s[1]; attack = 100 + $n })
    }
    foreach ($t in $Trips) { [void]$events.Add([pscustomobject]@{ k = 'maneuver'; id = 300 + $events.Count; step = 'hit-own'; by = 'riderMount'; to = $t[1]; type = 'Trip'; parent = 100 + $t[0] }) }
    return [pscustomobject]@{ id = $Id; plan = [pscustomobject]@{ name = 'bearboar-made-up-turns' }; events = @($events)
        steps = @([pscustomobject]@{ id = 'hit-own'; do = 'attack'; result = [pscustomobject]@{ acted = $true; weapons = $Bears; command = 1 } }) }
}
. (Join-Path $PSScriptRoot 'runtime/Assert-BarebackArms.ps1') (New-Run 'cav08-plan-x-01' @($bite) @() @()) 'Dog' 'x' 'medium-humanoid-dog-v1'
$passed = 0
function Test-Run([string]$What, $Made, [string]$Species, [string]$Refusal, [switch]$One) {
    $said = $null; try { Assert-BarebackOwnAttack $Made 'hit-own' $Species -One:$One } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
$base = 'cav08-plan-x-01'; $mods = 'cav07-plan-x-01'
Test-Run 'a Dog bites and trips once' (New-Run $base @($bite) @(,@($bite, $true)) @(,@(1, 't-own'))) 'Dog'
Test-Run 'a Dog misses and trips nobody' (New-Run $base @($bite) @(,@($bite, $false)) @()) 'Dog'
Test-Run 'a landed bite without its trip' (New-Run $base @($bite) @(,@($bite, $true)) @()) 'Dog' 'made 0 trip attempt(s), not 1'
Test-Run 'two trips of one bite' (New-Run $base @($bite) @(,@($bite, $true)) @(@(1, 't-own'), @(1, 't-own'))) 'Dog' 'made 2 trip attempt(s), not 1'
Test-Run 'a trip after a miss' (New-Run $base @($bite) @(,@($bite, $false)) @(,@(1, 't-own'))) 'Dog' 'made 1 trip attempt(s), not 0'
Test-Run 'a trip of another target' (New-Run $base @($bite) @(,@($bite, $true)) @(,@(1, 't-pair'))) 'Dog' 'made 0 trip attempt(s), not 1'
Test-Run 'a Leopard with bite and claws' (New-Run $base @($bite, $claw, $claw) @(@($claw, $true), @($bite, $true), @($claw, $false)) @(,@(2, 't-own'))) 'Leopard'
Test-Run 'a claw that trips' (New-Run $base @($bite, $claw, $claw) @(@($claw, $true), @($bite, $false), @($claw, $false)) @(,@(1, 't-own'))) 'Leopard' 'made 1 trip attempt(s) for 0 landed bite(s)'
Test-Run 'an Elk with gore and hooves' (New-Run $base @($gore, $hoof, $hoof) @(@($gore, $true), @($hoof, $true), @($hoof, $true)) @()) 'Elk'
Test-Run 'the same number of other weapons' (New-Run $base @($gore, $hoof, $hoof) @(@($gore, $true), @($gore, $true), @($hoof, $true)) @()) 'Elk' 'not one full attack with'
Test-Run 'a base-game Elk that bears claws' (New-Run $base @($gore, $claw, $claw) @(@($gore, $true), @($claw, $true), @($claw, $true)) @()) 'Elk' 'In the base game the Elk bears'
Test-Run 'the same Elk where a mod armed it' (New-Run $mods @($gore, $claw, $claw) @(@($gore, $true), @($claw, $true), @($claw, $true)) @()) 'Elk'
Test-Run 'a Smilodon short of one claw' (New-Run $base @($bite, $claw, $claw, $claw, $claw) @(@($bite, $false), @($claw, $true), @($claw, $true), @($claw, $true)) @()) 'Smilodon' 'not one full attack with'
Test-Run 'all swings, but no full attack' (New-Run $base @($bite) @(,@($bite, $false)) @() $false) 'Dog' 'not one full attack with'
Test-Run 'one attack where one was ordered' (New-Run $base @($gore, $hoof, $hoof) @(,@($gore, $true)) @() $false) 'Elk' -One
Test-Run 'one attack where all were ordered' (New-Run $base @($gore, $hoof, $hoof) @(,@($gore, $true)) @() $false) 'Elk' 'not one full attack with'
Test-Run 'two attacks where one was ordered' (New-Run $base @($gore, $hoof, $hoof) @(@($gore, $true), @($hoof, $true)) @() $false) 'Elk' 'Ordered to attack once' -One
$foreign = New-Run $base @($bite, $claw, $claw) @(@($claw, $false), @($bite, $true), @($claw, $false)) @(); @($foreign.events | Where-Object { $_.k -ceq 'attack' -and $_.category -ceq 'Bite' })[0].roll = 201
Test-Run 'a landed bite that points at a missed claw''s roll' $foreign 'Leopard' 'no single attack roll of its own'
$silent = New-Run $base @($bite) @(,@($bite, $false)) @(); $silent.steps[0].result.weapons = $null
Test-Run 'an order that does not say what the animal bears' $silent 'Dog' 'does not say which natural weapons'
# A reaction in the same seconds is neither counted against the order nor for it.
function Add-Reaction($Made, [string]$By) { $Made.events = @($Made.events) + @([pscustomobject]@{ k = 'attack'; id = 190; step = 'hit-own'; by = $By; to = 't-own'; weapon = $(if ($By -ceq 'rider') { 'Longsword:ee' } else { $bite }); category = $(if ($By -ceq 'rider') { 'Longsword' } else { 'Bite' }); count = 1; full = $false; roll = 290; opportunity = $true; charge = $false; order = 9; turn = @(2, 't-own', 41.0) }, [pscustomobject]@{ k = 'roll'; id = 290; step = 'hit-own'; hit = $false; attack = 190 }); return $Made }
Test-Run 'a full bite and a reaction beside it' (Add-Reaction (New-Run $base @($bite) @(,@($bite, $false)) @()) 'riderMount') 'Dog'
Test-Run 'the rider''s own reaction' (Add-Reaction (New-Run $base @($bite) @(,@($bite, $false)) @()) 'rider') 'Dog'
Test-Run 'a reaction instead of the ordered bite' (Add-Reaction (New-Run $base @($bite) @() @()) 'riderMount') 'Dog' 'made 0 attack(s) on its target' -One
$other = New-Run $base @($bite) @(,@($bite, $false)) @() $false; @($other.events | Where-Object { $_.k -ceq 'attack' })[0].order = 7
Test-Run 'a bite of another order' $other 'Dog' 'outside its order' -One
$rush = New-Run $base @($bite) @(,@($bite, $false)) @() $false; @($rush.events | Where-Object { $_.k -ceq 'attack' })[0].charge = $true
Test-Run 'a charge where a plain attack was ordered' $rush 'Dog' 'charged' -One
# Its own charge: Pounce brings the Smilodon and the Leopard every weapon once, any other animal one attack.
function New-Rush([string[]]$Bears, $Swings, [bool]$Full) { $made = New-Run $base $Bears $Swings @() $Full; foreach ($e in $made.events) { if ($e.k -ceq 'attack') { $e.charge = $true } }; return $made }
function Test-Rush([string]$What, $Made, [string]$Species, [string]$Refusal) {
    $said = $null; try { Assert-BarebackRush $Made 'hit-own' $Species @($Made.steps[0].result.weapons) } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
$cat = @($bite, $claw, $claw); $three = @(@($bite, $true), @($claw, $false), @($claw, $true))
Test-Rush 'a Leopard pounces' (New-Rush $cat $three $true) 'Leopard'
Test-Rush 'a Leopard that strikes once in its charge' (New-Rush $cat @(,@($bite, $true)) $false) 'Leopard' 'brought the Leopard 1 attack(s)'
Test-Rush 'a pounce with one claw twice and no bite' (New-Rush $cat @(@($claw, $true), @($claw, $false), @($claw, $true)) $true) 'Leopard' 'not each weapon once'
Test-Rush 'an Elk strikes once in its charge' (New-Rush @($gore, $hoof, $hoof) @(,@($gore, $true)) $false) 'Elk'
Test-Rush 'an Elk that pounces' (New-Rush @($gore, $hoof, $hoof) @(@($gore, $true), @($hoof, $true), @($hoof, $true)) $true) 'Elk' 'brought the Elk 3 attack(s)'
Test-Rush 'a pounce that was no charge' (New-Run $base $cat $three @() $true) 'Leopard' 'brought the Leopard 3 attack(s)'
$cut = New-Run $base @($bite) @(,@($bite, $false)) @() $false; @($cut.events | Where-Object { $_.k -ceq 'attack' })[0].count = 5
Test-Run 'one swing of five where one was ordered' $cut 'Dog' 'Ordered to attack once' -One
function Test-Turn([string]$What, [string]$Owner, [string]$Refusal) {
    $made = New-Run $base @($bite) @(,@($bite, $false)) @() $false; @($made.events | Where-Object { $_.k -ceq 'attack' })[0].turn = @(2, $Owner, 40.5)
    $said = $null; try { [void](Get-BarebackTurn $made @('hit-own') 'riderMount' @('riderMount')) } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $said" }; $script:passed++; Write-Output "PASS $What"
}
Test-Turn 'the animal''s own turn' 'riderMount' ''; Test-Turn 'the enemy''s turn' 't-own' 'not in one turn of riderMount'
# The game's own exception to the trip: a target that lies already or is getting up when the bite lands.
function New-Down([bool]$Down, $Trips) { $made = New-Run $base @($bite) @(,@($bite, $true)) $Trips; @($made.events | Where-Object { $_.k -ceq 'attack' })[0] | Add-Member -NotePropertyName down -NotePropertyValue $Down; return $made }
Test-Run 'a bite of a target that lies already' (New-Down $true @()) 'Dog'
Test-Run 'a trip of a target that lies already' (New-Down $true @(,@(1, 't-own'))) 'Dog' 'made 1 trip attempt(s), not 0'
Test-Run 'a standing target that is not tripped' (New-Down $false @()) 'Dog' 'made 0 trip attempt(s), not 1'
# The mount's part in its rider's charge.
function Test-Strike([string]$What, $Made, [string]$Species, [string]$Refusal) {
    $said = $null; try { Assert-BarebackStrike $Made 'hit-own' $Species } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
Test-Strike 'a Dog bites and trips in its rider''s charge' (New-Run $base @($bite) @(,@($bite, $true)) @(,@(1, 't-own')) $false) 'Dog'
Test-Strike 'the same bite without its trip' (New-Run $base @($bite) @(,@($bite, $true)) @() $false) 'Dog' 'made 0 trip attempt(s), not 1'
Test-Strike 'an Elk that gores in its rider''s charge' (New-Run $base @($gore, $hoof, $hoof) @(,@($gore, $true)) @() $false) 'Elk'
Test-Strike 'an Elk that bites in its rider''s charge' (New-Run $base @($gore, $hoof, $hoof) @(,@($bite, $true)) @() $false) 'Elk' 'but it bears'
Test-Strike 'a mount whose target was out of its reach' (New-Run $base @($gore, $hoof, $hoof) @() @() $false) 'Elk'
foreach ($case in @(@('the pair''s next turn', '1/rider/43221.3', '2/rider/43227.3', ''), @('the same turn', '1/rider/43221.3', '1/rider/43221.3', 'not in the pair''s next one'), @('the turn after the next', '1/rider/43221.3', '3/rider/43233.3', 'not in the pair''s next one'))) {
    $said = $null; try { Assert-BarebackNextTurn $case[1] $case[2] } catch { $said = $_.Exception.Message }
    if (($case[3] -and [string]$said -cnotlike "*$($case[3])*") -or (-not $case[3] -and $null -ne $said)) { throw "FAIL $($case[0]): $said" }; $passed++; Write-Output "PASS $($case[0])"
}
# The arms plans exist to show the trip: a run without one is sound and still shows nothing.
foreach ($case in @(@('a Dog that tripped', @(,@($bite, $true)), @(,@(1, 't-own')), 'Dog', ''), @('a Dog whose declared 19 missed', @(,@($bite, $false)), @(), 'Dog', 'Not exercised'), @('an Elk, which never trips', @(,@($gore, $true)), @(), 'Elk', ''))) {
    $said = $null; try { Assert-BarebackTripShown (New-Run $base @($bite) $case[1] $case[2]) @('hit-own') $case[3] } catch { $said = $_.Exception.Message }
    if (($case[4] -and [string]$said -cnotlike "*$($case[4])*") -or (-not $case[4] -and $null -ne $said)) { throw "FAIL $($case[0]): $said" }; $passed++; Write-Output "PASS the trip is shown: $($case[0])"
}
$answer = Add-Reaction (New-Run $base @($bite) @(,@($bite, $false)) @()) 'riderMount'; @($answer.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq 290 })[0].hit = $true
$answer.events = @($answer.events) + @([pscustomobject]@{ k = 'maneuver'; id = 390; step = 'hit-own'; by = 'riderMount'; to = 't-own'; type = 'Trip'; parent = 190 })
$said = $null; try { Assert-BarebackTripShown $answer @('hit-own') 'Dog' } catch { $said = $_.Exception.Message }
if ([string]$said -cnotlike '*Not exercised*') { throw 'FAIL a trip of a reaction stood for the ordered bite' }; $passed++; Write-Output 'PASS a trip of a reaction does not stand for the ordered bite'
Write-Output "Companion attack reader: $passed passed"
