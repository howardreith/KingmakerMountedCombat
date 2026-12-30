# The reader of the companions' own attacks (runtime/Assert-BarebackArms.ps1) on made-up runs: a full attack swings every natural weapon the game says the
# animal bears, and each bite that hit is followed by exactly one trip attempt that names it. Offline; needs no game.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
function Case([string]$Name, [scriptblock]$Body) { }   # the reader's own cases are not run here, only its functions
$bite = 'WolfBite1d6:aa'; $claw = 'Claw1d4:bb'; $gore = 'Gore1d6:cc'; $hoof = 'Hoof1d4:dd'
# Swings: weapon, hit. Trips: the index of the swing it names, its target.
function New-Run([string]$Id, [string[]]$Bears, $Swings, $Trips, [bool]$Full = $true) {
    $events = New-Object System.Collections.ArrayList; $n = 0
    [void]$events.Add([pscustomobject]@{ k = 'command'; id = 0; step = 'hit-own'; unit = 'riderMount'; phase = 'start'; command = 1 })
    [void]$events.Add([pscustomobject]@{ k = 'command'; id = 1; step = 'hit-own'; unit = 'riderMount'; phase = 'act'; command = 1 })   # a command names no attacker
    foreach ($s in $Swings) {
        $n++; [void]$events.Add([pscustomobject]@{ k = 'attack'; id = 100 + $n; step = 'hit-own'; by = 'riderMount'; to = 't-own'; weapon = $s[0]; category = $(if ($s[0] -clike '*Bite*') { 'Bite' } else { 'Claw' }); count = $(if ($Full) { @($Swings).Count } else { 1 }); full = $Full; roll = 200 + $n; opportunity = $false; charge = $false; order = 1; turn = @(2, 'riderMount', 40.5) })
        [void]$events.Add([pscustomobject]@{ k = 'roll'; id = 200 + $n; step = 'hit-own'; hit = [bool]$s[1]; attack = 100 + $n })
    }
    foreach ($t in $Trips) { [void]$events.Add([pscustomobject]@{ k = 'maneuver'; id = 300 + $events.Count; step = 'hit-own'; by = 'riderMount'; to = $t[1]; type = 'Trip'; parent = 100 + $t[0] }) }
    return [pscustomobject]@{ id = $Id; plan = [pscustomobject]@{ name = 'bearboar-made-up-turns' }; events = @($events)
        steps = @([pscustomobject]@{ id = 'hit-own'; do = 'attack'; result = [pscustomobject]@{ acted = $true; weapons = $Bears; command = 1; order = 1 } }) }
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
# Simulated charge trace with one paid command and several attack rules. The last claw misses after a hit.
function Test-MountRoutine([string]$What, [string[]]$Weapons, [bool]$Pounce, [scriptblock]$Change, [string]$Refusal) {
    $row = [pscustomobject]@{ id = 'charge'; result = [pscustomobject]@{
        order = 1; alsoOrder = 2; mountPounce = $Pounce; weapons = $Weapons
        follow = [pscustomobject]@{ strike = 'miss'; reason = $null; together = $true; within = $true; distance = 2.0; reach = 2.4 }
    } }
    $want = [pscustomobject]@{ actor = 'rider'; target = 't-charge'; follow = 'attack' }
    $events = @(
        [pscustomobject]@{ k = 'command'; command = 1; phase = 'start'; n = 1 }
        [pscustomobject]@{ k = 'command'; command = 2; phase = 'start'; n = 2 }
        [pscustomobject]@{ k = 'roll'; step = 'charge'; by = 'rider'; id = 99; charge = $true; modifiers = @() }
        [pscustomobject]@{ k = 'command'; command = 1; phase = 'end'; n = 4 }
    )
    $count = if ($Pounce) { $Weapons.Count } else { 1 }
    for ($i = 0; $i -lt $count; $i++) {
        $events += [pscustomobject]@{ k = 'roll'; step = 'charge'; by = 'riderMount'; to = 't-charge'; id = 200 + $i; attack = 100 + $i; parent = 100 + $i; hit = $i -lt $count - 1; charge = $true; modifiers = @()
            sources = @([pscustomobject]@{ s = $script:KmcPlanChargeBuff; v = 2 }) }
        $events += [pscustomobject]@{ k = 'attack'; step = 'charge'; by = 'riderMount'; to = 't-charge'; id = 100 + $i; roll = 200 + $i; order = 2; charge = $true; full = $Pounce
            opportunity = $false; qualifies = $false; weapon = $Weapons[$i]; number = $i; count = $count }
        $events += [pscustomobject]@{ k = 'command'; command = 2; phase = 'act'; paid = @((5.5 - $i), 0, 0); free = $false; attackAge = 0.5 + $i }
    }
    $events += [pscustomobject]@{ k = 'command'; command = 2; phase = 'end'; result = 'Success' }
    if ($Change) { & $Change $row.result @($events | Where-Object { $_.k -ceq 'attack' }) @($events | Where-Object { $_.k -ceq 'roll' -and $_.by -ceq 'riderMount' }) }
    $said = $null; try { Assert-KmcPlanFollowThrough ([pscustomobject]@{ events = $events; mountCharges = $true; strikePlans = $false }) $row $want } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
$smilodon = @($bite, $claw, $claw, $claw, $claw); $elk = @($gore, $hoof, $hoof)
Test-MountRoutine 'the Smilodon bites once and claws four times' $smilodon $true
Test-MountRoutine 'a mount without Pounce strikes once' $elk $false
Test-MountRoutine 'the same mount gains Pounce' $elk $true
Test-MountRoutine 'one swing with Pounce' $elk $false { param($r) $r.mountPounce = $true } 'Pounce in charge used'
Test-MountRoutine 'an entire routine without Pounce' $elk $true { param($r) $r.mountPounce = $false } 'made 3 attacks'
Test-MountRoutine 'an extra bite instead of a claw' $smilodon $true { param($r, $a) $a[3].weapon = $bite } 'Pounce in charge used'
Test-MountRoutine 'one swing against a different enemy' $smilodon $true { param($r, $a) $a[2].to = 't-other' } 'not its own charged one'
Test-MountRoutine 'a later claw without the charge bonus' $smilodon $true { param($r, $a, $roll) $roll[4].sources = @() } 'without its one +2'
Test-MountRoutine 'a summary from the bite alone' $smilodon $true { param($r) $r.follow.strike = 'hit' } 'summary of charge'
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
function New-Skip([double]$Distance) { $made = New-Run $base @($gore, $hoof, $hoof) @() @() $false; $made.steps[0].result | Add-Member -NotePropertyName follow -NotePropertyValue ([pscustomobject]@{ strike = 'skipped'; distance = $Distance; reach = 2.37 }); return $made }
Test-Strike 'a mount left 5 cm short by its rider''s charge' (New-Skip 2.418) 'Elk' 'just short of its reach'
Test-Strike 'a mount left far short by a reach weapon' (New-Skip 3.6) 'Elk'
# Since the repair the recorded reach holds the 5 cm: short of it no strike may be missing, beyond it none is owed.
function New-Allowed([double]$Distance) { $made = New-Skip $Distance; $made.steps[0].result.follow.reach = 2.42; foreach ($f in @{ within = ($Distance -le 2.42); allowance = 0.05; allowanceUsed = ($Distance -gt 2.37 -and $Distance -le 2.42) }.GetEnumerator()) { $made.steps[0].result.follow | Add-Member -NotePropertyName $f.Key -NotePropertyValue $f.Value }; return $made }
Test-Strike 'a mount inside its allowance without a strike' (New-Allowed 2.41) 'Elk' 'just short of its reach'
Test-Strike 'a mount a centimetre beyond its allowance' (New-Allowed 2.43) 'Elk'
Test-Strike 'a mount half a millimetre beyond its allowance' (New-Allowed 2.4205) 'Elk'
$none = New-Allowed 2.418; $none.steps[0].result.follow.allowance = 0; Test-Strike 'a record that calls no allowance one' $none 'Elk' 'allowance of 0 m'
$wrong = New-Allowed 2.41; $wrong.steps[0].result.follow.allowanceUsed = $false; Test-Strike 'a record that denies the allowance it used' $wrong 'Elk' 'says of its allowance'
$near = New-Allowed 2.3695; $near.steps[0].result.follow.allowanceUsed = $true; Test-Strike 'half a millimetre inside the ordinary reach that claims the allowance' $near 'Elk' 'says of its allowance'
$past = New-Allowed 2.4205; $past.steps[0].result.follow.within = $true; Test-Strike 'half a millimetre beyond the allowance that claims to be within' $past 'Elk' 'says of its allowance'
# A minute on an animal that only stands: held to 8 cm in every frame, and the turned trunk must fall into that minute.
foreach ($case in @(@('through the watchful idle', 10, 'stand@4404', 0.05, ''), @('with a boot 9.1 cm in the flank', 10, 'stand@4404', 0.091, 'lay 0.091 m'), @('without the watchful idle', 2, 'stand@4404', 0.02, 'Not exercised'),
        @('with a turn from the rider before', 10, 'off@4300', 0.02, 'Not exercised'), @('with a step in between', 10, 'stand@4404', 0.02, 'it was to stand', 3), @('after the end of its own mounting', 10, 'stand@4404', 0.02, '', 0, 1), @('with an order in between', 10, 'stand@4404', 0.02, 'it was to stand', 0, 4), @('with a turn in an order', 10, 'stand@4404:acting', 0.02, 'Not exercised'), @('that never says when', 10, $null, 0.02, 'Not exercised'))) {
    $watch = [pscustomobject]@{ moving = $(if ($case.Count -gt 5) { $case[5] } else { 0 }); acting = $(if ($case.Count -gt 6) { $case[6] } else { 0 }); maximumBackYawDegrees = $case[1]; worstYaw = $case[2]; meshDeepest = [pscustomobject]@{ shin = 0.0; boot = $case[3] }; meshWorst = [pscustomobject]@{ shin = 'stand@1'; boot = 'stand@2' } }
    $said = $null; try { Assert-BarebackStood $watch 'stood' 'stand' 6 } catch { $said = $_.Exception.Message }
    if (($case[4] -and [string]$said -cnotlike "*$($case[4])*") -or (-not $case[4] -and $null -ne $said)) { throw "FAIL standing $($case[0]): $said" }; $passed++; Write-Output "PASS standing $($case[0])"
}
foreach ($case in @(@('Dog', 15), @('Wolf', 6), @('Elk', 6), @('Smilodon', 0))) { if ((Get-BarebackWatchfulTurn $case[0]) -ne $case[1]) { throw "FAIL the turn asked of the $($case[0])" }; $passed++; Write-Output "PASS the turn asked of the $($case[0])" }
$said = $null; try { [void](Get-BarebackWatchfulTurn 'Leopard') } catch { $said = $_.Exception.Message }; if ([string]$said -cnotlike 'Nothing is known*') { throw 'FAIL an animal nobody measured was given a turn' }; $passed++; Write-Output 'PASS an animal nobody measured is given no turn'
# The Smilodon has no watchful idle in play: nothing is asked of its trunk, and all else stays asked.
foreach ($case in @(@('without a watchful idle to show', 0.0, 0.02, 0, ''), @('without a watchful idle, a boot 9.1 cm in the flank', 0.0, 0.091, 0, 'lay 0.091 m'), @('without a watchful idle, a step in between', 0.0, 0.02, 3, 'it was to stand'), @('without a watchful idle, no word of the trunk', $null, 0.02, 0, 'does not say'))) {
    $watch = [pscustomobject]@{ moving = $case[3]; acting = 0; maximumBackYawDegrees = $case[1]; worstYaw = $null; meshDeepest = [pscustomobject]@{ shin = 0.0; boot = $case[2] }; meshWorst = [pscustomobject]@{ shin = 'stand@1'; boot = 'stand@1' } }
    $said = $null; try { Assert-BarebackStood $watch 'stood' 'stand' 0 } catch { $said = $_.Exception.Message }
    if (($case[4] -and [string]$said -cnotlike "*$($case[4])*") -or (-not $case[4] -and $null -ne $said)) { throw "FAIL standing $($case[0]): $said" }; $passed++; Write-Output "PASS standing $($case[0])"
}
foreach ($case in @(@('legs astride a back that sways far aside', $false, 0.05, $false), @('both legs on one side of the back', $true, -0.2, $true), @('an older record, astride', $null, -0.2, $false), @('an older record, one side', $null, 0.05, $true))) {
    $seat = [pscustomobject]@{ leftFoot = [pscustomobject]@{ x = $case[2] }; rightFoot = [pscustomobject]@{ x = 0.3 }; leftKnee = [pscustomobject]@{ x = $case[2] }; rightKnee = [pscustomobject]@{ x = 0.3 } }
    if ($null -ne $case[1]) { $seat | Add-Member -NotePropertyName legsOnOneSide -NotePropertyValue $case[1] }
    if ((Test-BarebackOneSide $seat) -ne $case[3]) { throw "FAIL $($case[0])" }; $passed++; Write-Output "PASS the legs' sides: $($case[0])"
}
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
# Nor does another ordinary bite of the same span, which the step never ordered.
$second = New-Run $base @($bite) @(,@($bite, $true)) @(,@(1, 't-own')); @($second.events | Where-Object { $_.k -ceq 'attack' })[0].order = 7
$said = $null; try { Assert-BarebackTripShown $second @('hit-own') 'Dog' } catch { $said = $_.Exception.Message }
if ([string]$said -cnotlike '*Not exercised*') { throw 'FAIL a trip of another order stood for the ordered bite' }; $passed++; Write-Output 'PASS a trip of another order does not stand for the ordered bite'
# In the ridden span the rider's order is recorded too: a bite that names the rider's order is not the animal's ordered one.
$rider = New-Run $base @($bite) @(,@($bite, $true)) @(,@(1, 't-own')); @($rider.events | Where-Object { $_.k -ceq 'attack' })[0].order = 10
$rider.steps = @($rider.steps) + @([pscustomobject]@{ id = 'hit-pair'; do = 'attack'; result = [pscustomobject]@{ acted = $true; order = 10 } }); $rider.events = @($rider.events) + @([pscustomobject]@{ k = 'command'; id = 2; step = 'hit-pair'; unit = 'rider'; phase = 'start'; command = 10 })
$said = $null; try { Assert-BarebackTripShown $rider @('hit-pair','hit-own') 'Dog' } catch { $said = $_.Exception.Message }
if ([string]$said -cnotlike '*Not exercised*') { throw 'FAIL a trip under the rider''s order stood for the ordered bite' }; $passed++; Write-Output 'PASS a trip under the rider''s order does not stand for the ordered bite'
$said = $null; try { Assert-BarebackTripShown $answer @('hit-own') 'Dog' } catch { $said = $_.Exception.Message }
if ([string]$said -cnotlike '*Not exercised*') { throw 'FAIL a trip of a reaction stood for the ordered bite' }; $passed++; Write-Output 'PASS a trip of a reaction does not stand for the ordered bite'
# The Elk throws its head back while it waits: the antlers pass before the rider, never through them, and are measured in every frame.
foreach ($case in @(@('antlers a hand before the rider', 35, 0.23, $true, ''), @('antlers through the rider', 35, 0.05, $true, 'came within 0.05 m'), @('antlers measured in some frames only', 20, 0.23, $true, 'on 20 of 35 frames'), @('a mesh that cannot be read', 0, $null, $false, ''),
        @('frames without a distance', 35, $null, $true, 'came within'), @('a run that never asked', $null, $null, $false, 'nothing says'))) {
    $watch = [pscustomobject]@{ frames = 35; headFrames = $case[1]; minimumHeadToTrunk = $case[2]; worstHead = 'charge@4410' }
    $said = $null; try { Assert-BarebackHeadClear $watch 'charged' $case[3] } catch { $said = $_.Exception.Message }
    if (($case[4] -and [string]$said -cnotlike "*$($case[4])*") -or (-not $case[4] -and $null -ne $said)) { throw "FAIL $($case[0]): $said" }; $passed++; Write-Output "PASS the head and the rider: $($case[0])"
}
# A skin that cannot be read: the bones of the head stand for it, in every frame and half a metre off, because they lie inside the head.
foreach ($case in @(@('head bones far before the rider', 35, 0.9, ''), @('bones followed without a distance', 35, $null, 'came within'), @('head bones at the rider', 35, 0.4, 'came within 0.4 m'), @('head bones followed in some frames only', 20, 0.9, 'on 15 of 35 frames'), @('neither skin nor bones', 0, $null, 'on 35 of 35 frames'))) {
    $watch = [pscustomobject]@{ frames = 35; headFrames = 0; minimumHeadToTrunk = $null; worstHead = $null; headBoneFrames = $case[1]; minimumHeadBoneToTrunk = $case[2]; worstHeadBone = 'fought@4410' }
    $said = $null; try { Assert-BarebackHeadClear $watch 'fought' $false } catch { $said = $_.Exception.Message }
    if (($case[3] -and [string]$said -cnotlike "*$($case[3])*") -or (-not $case[3] -and $null -ne $said)) { throw "FAIL $($case[0]): $said" }; $passed++; Write-Output "PASS an unread skin: $($case[0])"
}
foreach ($case in @(@('the skin in one frame and the bones in the others', 34, ''), @('the skin in one frame and nothing in the others', 0, 'on 34 of 35 frames'))) {
    $watch = [pscustomobject]@{ frames = 35; headFrames = 1; minimumHeadToTrunk = 0.9; worstHead = 'x'; framesHeadUnclear = 0; headBoneFrames = $case[1]; minimumHeadBoneToTrunk = 0.9; worstHeadBone = 'x' }
    $run = [pscustomobject]@{ steps = @([pscustomobject]@{ id = 'rest'; result = [pscustomobject]@{ seat = @([pscustomobject]@{ unit = 'rider' }); sinceLast = $watch } }) }
    foreach ($way in { Assert-BarebackHeadClear $watch 'rest' $false }, { [void](Get-BarebackSeat $run 'rest') }) {
        $said = $null; try { & $way } catch { $said = $_.Exception.Message }
        if (($case[2] -and [string]$said -cnotlike "*$($case[2])*") -or (-not $case[2] -and $null -ne $said)) { throw "FAIL $($case[0]): $said" }; $passed++; Write-Output "PASS a skin read in part: $($case[0])"
    }
}
foreach ($case in @(@('head bones far off', 0.9, ''), @('head bones at the rider', 0.4, 'are 0.4 m'), @('neither skin nor bones', $null, 'neither the skin nor the bones'))) {
    $said = $null; try { Assert-BarebackHeadPosed ([pscustomobject]@{ headToTrunk = $null; headBoneToTrunk = $case[1] }) 'pose' } catch { $said = $_.Exception.Message }
    if (($case[2] -and [string]$said -cnotlike "*$($case[2])*") -or (-not $case[2] -and $null -ne $said)) { throw "FAIL $($case[0]): $said" }; $passed++; Write-Output "PASS one pose of an unread skin: $($case[0])"
}
foreach ($case in @(@('a posed head a hand away', 0.23, ''), @('a posed head in the rider', 0.05, 'are 0.05 m'), @('a pose without a readable mesh', $null, ''))) {
    $said = $null; try { Assert-BarebackHeadPosed ([pscustomobject]@{ headToTrunk = $case[1] }) 'pose' } catch { $said = $_.Exception.Message }
    if (($case[2] -and [string]$said -cnotlike "*$($case[2])*") -or (-not $case[2] -and $null -ne $said)) { throw "FAIL $($case[0]): $said" }; $passed++; Write-Output "PASS one pose: $($case[0])"
}
# Face against face: a crossing is one however far the line is, and one frame's clearance never stands for another's.
foreach ($case in @(@('a tine 14 cm from a Gnome''s middle, clear of the body', 0.14, 0, 0.04, ''), @('a tine through a broad rider''s arm', 0.25, 1, 0.0, 'touched the drawn rider'), @('no tine near', 0.5, 0, $null, ''))) {
    $watch = [pscustomobject]@{ frames = 35; headFrames = 35; minimumHeadToTrunk = $case[1]; worstHead = 'stand@4410'; framesHeadNear = 3; framesHeadUnclear = $case[2]; firstHeadUnclear = 'stand@4410/body'; minimumHeadGap = $case[3] }
    $said = $null; try { Assert-BarebackHeadClear $watch 'stood' $true } catch { $said = $_.Exception.Message }
    if (($case[4] -and [string]$said -cnotlike "*$($case[4])*") -or (-not $case[4] -and $null -ne $said)) { throw "FAIL $($case[0]): $said" }; $passed++; Write-Output "PASS face against face: $($case[0])"
}
foreach ($case in @(@('14 cm from the middle and 4 from the skin', 0.14, 40, 900, 0, 0.04, 0, ''), @('14 cm from the middle and nothing within 5', 0.14, 40, 900, 0, $null, 0, ''), @('1 cm from the skin', 0.14, 40, 900, 0, 0.01, 0, 'm from its skin'),
        @('through the rider far from the line', 0.25, 40, 900, 2, 0.0, 0, 'cross the drawn rider'), @('near, with no faces to compare', 0.14, 0, 0, 0, $null, 0, 'from the middle'), @('a mesh of the rider unread', 0.5, 40, 900, 0, $null, 1, 'not compared'))) {
    $seat = [pscustomobject]@{ headToTrunk = $case[1]; headContact = [pscustomobject]@{ headTriangles = $case[2]; riderTriangles = $case[3]; touching = $case[4]; gap = $case[5]; unread = $case[6]; part = 'body' } }
    $said = $null; try { Assert-BarebackHeadPosed $seat 'pose' } catch { $said = $_.Exception.Message }
    if (($case[7] -and [string]$said -cnotlike "*$($case[7])*") -or (-not $case[7] -and $null -ne $said)) { throw "FAIL a pose $($case[0]): $said" }; $passed++; Write-Output "PASS a pose: $($case[0])"
}
# The antlers were not measured at all; a line that a face crosses between its corners; a crossing on the way into the first pose, which no plan's own case reads.
$said = $null; try { Assert-BarebackHeadPosed ([pscustomobject]@{ headToTrunk = $null }) 'pose' $true } catch { $said = $_.Exception.Message }
if ([string]$said -cnotlike '*antlers were not measured*') { throw 'FAIL an Elk without measured antlers passed' }; $passed++; Write-Output 'PASS an Elk without measured antlers is refused'
$seat = [pscustomobject]@{ headToTrunk = 0.175; headContact = [pscustomobject]@{ headTriangles = 40; riderTriangles = 900; touching = 0; gap = 0.01; unread = 0; part = 'body'; line = 0.16 } }
$said = $null; try { Assert-BarebackHeadPosed $seat 'pose' } catch { $said = $_.Exception.Message }
if ([string]$said -cnotlike '*m from its skin*') { throw 'FAIL a face nearer than its corners passed' }; $passed++; Write-Output 'PASS a face nearer than its corners is refused'
foreach ($case in @(@('a crossing before the first pose', 1, 'touched the drawn rider'), @('nothing before the first pose', 0, ''))) {
    $made = [pscustomobject]@{ steps = @([pscustomobject]@{ id = 'rest'; result = [pscustomobject]@{ seat = @([pscustomobject]@{ unit = 'rider' }); sinceLast = [pscustomobject]@{ frames = 9; headFrames = 9; minimumHeadToTrunk = 0.2; worstHead = 'settle@9'; framesHeadUnclear = $case[1]; firstHeadUnclear = 'settle@9/body'; minimumHeadGap = 0.0 } } }) }
    $said = $null; try { [void](Get-BarebackSeat $made 'rest') } catch { $said = $_.Exception.Message }
    if (($case[2] -and [string]$said -cnotlike "*$($case[2])*") -or (-not $case[2] -and $null -ne $said)) { throw "FAIL $($case[0]): $said" }; $passed++; Write-Output "PASS $($case[0])"
}
Write-Output "Companion attack reader: $passed passed"
