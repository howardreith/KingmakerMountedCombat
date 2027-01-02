# Barding, Sprint 02, custody (docs/missions/barding/SPRINT-02-OWNERSHIP.md). Offline: what releases a companion and what does not, with the installed game's own
# classes, and the reader of the custody plan on made-up runs. Not a game run: that is the plan itself.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
function Plan-Of { return ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-custody.json")) }
Assert-KmcCavalierPlanDocument (Plan-Of); Pass 'barding-custody is accepted as written'
foreach ($bad in @(@('a ridden companion', 'companion on foot', 'ridden-horse', { param($s) $s.act = 'shape' }), @('a marked sale', 'picks no suit', 'levelled', { param($s) $s | Add-Member marked $true }), @('a retraining of nobody', 'companion on foot', 'cancel', { param($s) $s.unit = 'rider' }))) {
    $plan = Plan-Of; & $bad[3] (@($plan.steps | Where-Object { $_.id -ceq $bad[2] })[0]); $said = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $said = $_.Exception.Message }
    if ([string]$said -cnotlike "*$($bad[1])*") { throw "FAIL $($bad[0]): $said" }; Pass "refused: $($bad[0])"
}

# ---- a sound run
New-World; $w.units.Second = @(17, 11, 15, 50, 0, 2, -3, 0); $w.training.Second = @('None'); $w.units.Third = $w.units.Bear; $w.training.Third = @('None')
# The mark counts as armor too.
function Seen([string]$Unit) { $l = Look $Unit $L; if ($null -ne $l.worn -and @($l.worn.marks).Count) { $l.armor = @(3); $l.ac++; $l.flatFooted++ }; return $l }
function Again($Row, [string]$Unit) { $Row.result.after = Seen $Unit; if ($Row.result.ContainsKey('sheet')) { $Row.result.sheet.ac = "$($Row.result.after.ac)"; $Row.result.sheet.flatFooted = "$($Row.result.after.flatFooted)" }; return $Row }
function Life([string]$Id, [string]$Unit, [string]$Act, $During) { return @{ id = $Id; do = 'barding'; result = @{ injected = $true; act = $Act; before = Seen $Unit; after = Seen $Unit; during = $During } } }
$s = @(1..3 | ForEach-Object { Act "stock-$_" 'Horse' 'stock' $L }); $s += Act 'buy-1' 'Horse' 'buy' $L; $m = Act 'mark' 'Horse' 'mark' $L; $w.suits[0].marks = @('ArmorEnhancementBonus1:a9ea95c5e02f9b7468447bc1010fe152'); $m.result.after = Look 'Horse' $L; $m.result.thing = $w.suits[0].id; $s += $m
$s += @((Act 'buy-2' 'Horse' 'buy' $L), (Act 'buy-3' 'Horse' 'buy' $L)); $s += Again (Act 'wear-horse' 'Horse' 'wear' $L) 'Horse'; $s += Act 'wear-dog' 'Dog' 'wear' $L
$levelled = Life 'levelled' 'Horse' 'look' $null; $levelled.result.after.level = 2; $s += $levelled
$s += Life 'cancel' 'Horse' 'cancel' @{ opened = 'Respec'; open = Seen 'Horse' }
$s += Life 'away' 'Horse' 'away' @{ reserved = $true; detached = $true; reserve = Seen 'Horse'; rejoined = Seen 'Horse'; detachment = Seen 'Horse' }
$wolf = Seen 'Horse'; $wolf.slot.polymorphed = $true; $wolf.slot.active = $false; $wolf.worn.wielder = $false; $wolf.armor = @(); $wolf.ac -= 3; $s += Life 'shape' 'Horse' 'shape' @{ on = $wolf; refusal = 'not in another shape' }
$big = Seen 'Horse'; $big.size = 'Huge'; $s += Life 'grow' 'Horse' 'grow' @{ on = $big }
foreach ($who in @(@('horse','Horse'),@('dog','Dog'))) { $dead = Seen $who[1]; $dead.dead = $true; $s += Life "raise-$($who[0])" $who[1] 'raise' @{ dead = $dead }; $ride = Life "ridden-$($who[0])" $who[1] 'look' $null; $ride.result.after.mounted = $true; $s += $ride }
$s += Life 'before-loss' 'Horse' 'look' $null; $w.suits[0].on = $null; $w.returned = 1; $again = { param($id, $was, $is) @{ id = $id; do = 'retrain'; result = @{ mount = @($was, $is) } } }; $people = @{ rider = @{ id = 'Man' }; second = @{ id = 'Friend' } }; $s += & $again 'lose' 'Horse' $null; $s += @((Life 'lost' 'Man' 'look' $null), (Life 'dog-still' 'Dog' 'look' $null)); $s += & $again 'regain' $null 'Second'; $s += Again (Act 'wear-new' 'Second' 'wear' $L) 'Second'
$w.suits[0].on = $null; $w.returned = 2; $s += & $again 'replace' 'Second' 'Third'; $s += Life 'replaced' 'Third' 'look' $null
$sound = @{ steps = $s; units = $people }
function Suit([string]$Step, [int]$Index) { return @((Row $Step).after.suits)[$Index] }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-custody' $sound $What $Refusal $Change }
Try-It 'a sound run' ''
Try-It 'a suit without its mark' 'its mark' { (Suit 'lost' 0).marks = @() }
Try-It 'a suit that a level takes off' 'the wearer' { (Suit 'levelled' 0).on = $null }
Try-It 'a retraining given up that takes the suit off' 'suits' { (Suit 'cancel' 0).on = $null }
Try-It 'a window that never opened' 'the opened window' { (Row 'cancel').during.opened = 'LevelUp' }
Try-It 'a suit lost in the reserve' 'suits' { (Row 'away').during.reserve.suits = @((Row 'away').during.reserve.suits[1..2]) }
Try-It 'a pair that was never detached' 'not away' { (Row 'away').during.detached = $false }
Try-It 'a bonus that stays in another shape' 'in the other shape' { (Row 'shape').during.on.armor = @(2, 1) }
Try-It 'a bonus doubled after another shape' 'own shape' { (Row 'shape').after.ac += 3 }
Try-It 'a Horse that kept its shape' 'no other shape' { (Row 'shape').during.on.slot.polymorphed = $false }
Try-It 'a Horse that did not grow' 'did not grow' { (Row 'grow').during.on.size = 'Large' }
Try-It 'a dead Horse without its suit' 'wearers' { @((Row 'raise-horse').during.dead.suits)[0].on = $null }
Try-It 'a raised dog with a doubled bonus' 'raised' { (Row 'raise-dog').after.ac += 2 }
Try-It 'a raised dog nobody rides' 'raised and ridden' { (Row 'ridden-dog').after.mounted = $false }
Try-It 'the loss as the game alone makes it' 'The marked suit is' { $x = Suit 'lost' 0; $x.worn = $true; $x.on = 'Horse' }
Try-It 'a plain suit in place of the marked one' 'the marked suit' { (Suit 'lost' 0).id = 9 }
Try-It 'a fourth suit' 'suits' { (Row 'lost').after.suits = @((Row 'lost').after.suits) + (Copy-Deep (Suit 'lost' 1)) }
Try-It 'the dog''s suit taken as well' 'still worn' { foreach ($x in (Row 'lost').after.suits) { $x.worn = $false; $x.on = $null } }
Try-It 'a suit brought back twice' 'brought back' { (Row 'lost').after.returned = 2 }
Try-It 'gold gone from the first level on' 'levelled, the merchant and the gold' { $on = $false; foreach ($s in $run.steps) { if (-not $s.result.PSObject.Properties['before']) { continue }; foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'levelled' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($on) { $k.money -= 10 } } } }
Try-It 'the rider''s armor gone with a death' 'raise-horse, other armor' { $on = $false; foreach ($s in $run.steps) { if (-not $s.result.PSObject.Properties['before']) { continue }; foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'raise-horse' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($on) { $k.armors = @($k.armors | Where-Object { $_.id -ne 77 }) } } } }
Try-It 'a first suit nobody clicked on' 'was not done by a player' { (Row 'wear-horse').click.reached = $false }
Try-It 'a sheet that lags behind the dog''s suit' 'on the sheet' { (Row 'wear-dog').sheet.ac = (Row 'wear-dog').before.ac }
Try-It 'the old Horse again' 'No new Horse' { $k = (Row 'wear-new').after; $k.unit = 'Horse'; foreach ($x in $k.suits) { if ($x.on -ceq 'Second') { $x.on = 'Horse' } } }
Try-It 'another kind of magic from the first level on' 'its mark is' { $on = $false; foreach ($s in $run.steps) { if (-not $s.result.PSObject.Properties['before']) { continue }; foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'levelled' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($s.id -ceq 'lost') { $on = $false }; if ($on) { foreach ($x in $k.suits) { if (@($x.marks).Count) { $x.marks = @('ArmorEnhancementBonus1:758b77a97640fd747abf149f5bf538d0') } } } } } }
Try-It 'magic on a second suit after the loss' 'plain suits' { $on = $false; foreach ($s in $run.steps) { if (-not $s.result.PSObject.Properties['before']) { continue }; foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'lost' -and [object]::ReferenceEquals($k, $s.result.before)) { $on = $true }; if ($on) { foreach ($x in $k.suits) { $x.marks = @('ArmorEnhancementBonus1:a9ea95c5e02f9b7468447bc1010fe152') } } } } }
Try-It 'the dog''s suit on somebody else when the Horse is lost' 'the slot and the bags' { $on = $false; foreach ($s in $run.steps) { if (-not $s.result.PSObject.Properties['before']) { continue }; foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'lost' -and [object]::ReferenceEquals($k, $s.result.before)) { $on = $true }; if ($on) { foreach ($x in $k.suits) { if ($x.on -ceq 'Dog') { $x.on = 'Man' } } } } } }
Try-It 'a purchase that takes the whole stack''s name' 'No single new suit' { $r = Row 'buy-1'; $r.after.suits[0].id = $r.thing }
Try-It 'a Horse that stays Huge' 'its body and slot' { (Row 'grow').after.size = 'Huge' }
Try-It 'a Horse that stays in another shape' 'its body and slot' { (Row 'shape').after.slot.polymorphed = $true }
Try-It 'a slot that stays switched off' 'its body and slot' { (Row 'shape').after.slot.active = $false }
Try-It 'a step that did something else than its plan says' 'replaced, what it does' { (Row 'replaced').act = 'wear' }
Try-It 'another suit than the last one bought' 'Another suit than the chosen one' { $r = Row 'buy-3'; foreach ($x in $r.after.suits) { if ($x.id -eq $r.thing) { $x.id = 731 } } }
Try-It 'a suit that works in another shape' 'whether the slot works' { $x = (Row 'shape').during.on; $x.slot.active = $true; $x.worn.wielder = $true }
Try-It 'a second, smaller bonus on the ridden Horse' 'ridden-horse, the armor bonus' { foreach ($k in 'before','after') { (Row 'ridden-horse').$k.armor = @(3, 2) } }
Try-It 'a second, smaller bonus on the dog after the loss' 'dog-still, the armor bonus' { foreach ($k in 'before','after') { (Row 'dog-still').$k.armor = @(2, 1) } }
Try-It 'the old Horse looked at after the replacement' 'replaced, the animal' { foreach ($k in 'before','after') { (Row 'replaced').$k.unit = 'Horse' } }
Try-It 'somebody else''s dog after the loss' 'whose animal' { foreach ($k in 'before','after') { (Row 'dog-still').$k.owner = 'Man' } }
Try-It 'another dog after the loss' 'dog-still, the animal' { foreach ($k in 'before','after') { $x = (Row 'dog-still').$k; $x.unit = 'Dog2'; foreach ($p in @($x.suits)) { if ($p.on -ceq 'Dog') { $p.on = 'Dog2' } } } }
Try-It 'a retraining that names another companion' 'the companion before it' { (Row 'replace').mount[0] = 'Horse' }
Try-It 'a slot without the magic its suit has in the bags' 'the magic in the slot' { foreach ($k in 'before','after') { $x = (Row 'ridden-horse').$k; $x.worn.marks = @(); $x.armor = @(2) } }
Try-It 'a replaced Horse that keeps the suit' 'not back' { $x = Suit 'replaced' 0; $x.worn = $true; $x.on = 'Second' }

# ---- fallen and raised
$fall = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-fall.json")); Assert-KmcCavalierPlanDocument $fall; Pass 'barding-fall is accepted as written'
foreach ($bad in @(@('a fall of a ridden companion', 'brings no companion on foot down', 'down-horse', { param($s) $s.target = 'rider' }), @('a fall for no reason', 'brings no companion on foot down', 'kill-horse', { param($s) $s.fells = 'Asleep' }), @('a living companion of no hit points', 'leaves no living companion', 'low-down-horse', { param($s) $s.left = 0 }))) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-fall.json")); & $bad[3] (@($plan.steps | Where-Object { $_.id -ceq $bad[2] })[0]); $said = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $said = $_.Exception.Message }
    if ([string]$said -cnotlike "*$($bad[1])*") { throw "FAIL $($bad[0]): $said" }; Pass "refused: $($bad[0])"
}
function Now([string]$Unit, [string]$LifeState, [bool]$Final, [bool]$Door, [int]$Hp) { $l = Look $Unit $L; $l.life = $LifeState; $l.dead = $LifeState -ceq 'Dead'; $l.finally = $Final; $l.door = $Door; $l.hp = $Hp; $l.whole = $Hp -eq 13; return $l }
New-World; $s = @(); $e = @()
foreach ($n in 1, 2) { $s += Act "stock-$n" 'Horse' 'stock' $L; $s += Act "buy-$n" 'Horse' 'buy' $L }; $s += @((Act 'wear-horse' 'Horse' 'wear' $L), (Act 'wear-dog' 'Dog' 'wear' $L))
foreach ($who in @(@('horse','Horse','riderMount'), @('dog','Dog','secondMount'), @('bear','Bear','riderMount'))) {
    $n, $u, $as = $who; if ($n -ceq 'bear') { @($w.suits | Where-Object { $_.on -ceq 'Horse' })[0].on = $null; $s += & $again 'bear' 'Horse' 'Bear'; $s += Act 'wear-bear' 'Bear' 'wear' $L }
    $strike = { param($kind, $life, $final, $door) $script:s += @{ id = "$kind-$n"; do = 'attack'; result = @{ attacks = 1; felled = Now $u $life $final $door -5 } }; $script:e += @(@{ step = "$kind-$n"; k = 'deal'; by = "t-$kind-$n"; to = $as }, @{ step = "$kind-$n"; k = 'life'; unit = $as; state = $life }) }
    $stand = { param($id, $was, $is) $script:s += @{ id = "$id-$n"; do = 'barding'; result = @{ injected = $true; act = @{ woke = 'woken'; door = 'woken'; slept = 'sleep'; raised = 'raise'; ridden = 'look' }[$id]; before = $was; after = $is; during = @{ dead = $was } } } }
    & $strike 'down' 'Unconscious' $false $false; & $stand 'woke' (Now $u 'Conscious' $false $false 1) (Now $u 'Conscious' $false $false 1)
    & $strike 'kill' 'Dead' $false $true; & $stand 'door' (Now $u 'Conscious' $false $true 1) (Now $u 'Conscious' $false $true 1); & $strike 'end' 'Dead' $true $true
    # A rest raises the Bear; the Horse and the dog stay dead until they are revived.
    $gone = Now $u 'Dead' $true $true -5; $well = Now $u 'Conscious' $false $false 13; & $stand 'slept' $gone $(if ($n -ceq 'bear') { $well } else { $gone }); $s[-1].result.during.raises = $n -ceq 'bear'; if ($n -cne 'bear') { & $stand 'raised' $gone $well }; $up = Now $u 'Conscious' $false $false 13; $up.mounted = $true; & $stand 'ridden' $up $up
}
$fallen = @{ steps = $s; events = $e; units = $people }
function Try-Fall([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-fall' $fallen $What $Refusal $Change }
Try-Fall 'a sound run' ''
Try-Fall 'a collapse that was a death' 'what became of the animal' { @($run.events | Where-Object { $_.step -ceq 'down-horse' -and $_.k -ceq 'life' })[0].state = 'Dead' }
Try-Fall 'a fall nobody caused' 'not the enemy' { $run.events = @($run.events | Where-Object { $_.step -cne 'kill-dog' -or $_.k -cne 'deal' }) }
Try-Fall 'a dead dog without its suit' 'the worn suit' { (Row 'end-dog').felled.worn = $null }
Try-Fall 'a suit that a collapse takes off' 'suits' { @((Row 'down-bear').felled.suits | Where-Object { $_.on -ceq 'Bear' })[0].on = $null }
Try-Fall 'a bonus doubled by the waking' 'the armor bonus' { (Row 'woke-horse').after.armor = @(2, 2) }
Try-Fall 'a death for good at the first blow' 'at Death''s Door' { (Row 'kill-bear').felled.finally = $true }
Try-Fall 'a dead one that stands up by itself' 'before the rest' { (Row 'slept-dog').during.dead.life = 'Conscious' }
Try-Fall 'a dog the rest raises' 'after the rest' { (Row 'slept-dog').after.life = 'Conscious' }
Try-Fall 'a Horse with the rule it does not have' 'whether a rest raises it' { (Row 'slept-horse').during.raises = $true }
Try-Fall 'a Bear without the rule it has' 'whether a rest raises it' { (Row 'slept-bear').during.raises = $false }
Try-Fall 'a dead Horse that the rest strips' 'the worn suit' { (Row 'slept-horse').after.worn = $null }
Try-Fall 'a revival that leaves it wounded' 'whole' { (Row 'raised-horse').after.whole = $false }
Try-Fall 'a rest that costs its speed' 'numbers' { (Row 'slept-bear').after.speed -= 10 }
Try-Fall 'a third suit after the rest' 'suits' { (Row 'raised-dog').after.suits = @((Row 'raised-dog').after.suits) + (Copy-Deep (Row 'raised-dog').after.suits[0]) }
Try-Fall 'gold gone with the rest' 'slept-dog, the merchant and the gold' { $on = $false; foreach ($s in $run.steps) { if (-not $s.result.PSObject.Properties['before']) { continue }; foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'slept-dog' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($on) { $k.money -= 10 } } } }
Try-Fall 'the rider''s armor gone with a fall' 'woke-dog, other armor' { $on = $false; foreach ($s in $run.steps) { if (-not $s.result.PSObject.Properties['before']) { continue }; foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'woke-dog' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($on) { $k.armors = @($k.armors | Where-Object { $_.id -ne 77 }) } } } }
Try-Fall 'a dead Bear whose suit is nobody''s' 'whose the worn piece is' { (Row 'kill-bear').felled.worn.wielder = $false }
Try-Fall 'a Horse whose suit is nobody''s from the rest on' 'whose the worn piece is' { foreach ($n in 'raised-horse','ridden-horse') { foreach ($k in 'before','after') { (Row $n).$k.worn.wielder = $false } } }
Try-Fall 'another suit than the one bought' 'another suit than the chosen one' { foreach ($k in 'before','after') { foreach ($x in @((Row 'buy-1').$k.stocked)) { if ($x) { $x.id = 731 } } }; (Row 'buy-1').thing = 731; foreach ($x in @((Row 'stock-1').after.stocked)) { if ($x) { $x.id = 731 } } }
Try-Fall 'a slot that is off from the rest on' 'whether the slot works' { foreach ($n in 'raised-horse','ridden-horse') { foreach ($k in 'before','after') { (Row $n).$k.slot.active = $false; (Row $n).$k.worn.wielder = $false } } }
foreach ($n in 'buy-1','buy-2') { Try-Fall "a merchant who loses another suit than the one picked, $n" 'another suit than the chosen one' { foreach ($x in @((Row $n).before.stocked) + @((Row ($n -replace 'buy','stock')).after.stocked)) { if ($x) { $x.id = 731 } } } }
Try-Fall 'a raised Horse nobody rides' 'mounted' { (Row 'ridden-horse').after.mounted = $false }
Try-Fall 'the dog''s suit on the Bear at the end' 'ridden-bear, suits' { @((Row 'ridden-bear').after.suits | Where-Object { $_.on -ceq 'Dog' })[0].on = 'Bear' }

# The game counts the highest of several enhancements.
$w.suits[0].on = 'Horse'; $two = Look 'Horse' $L; $names2 = @('ArmorEnhancementBonus1:a9ea95c5e02f9b7468447bc1010fe152', 'ArmorEnhancementBonus2:758b77a97640fd747abf149f5bf538d0'); $two.worn.marks = $names2; @($two.suits | Where-Object { $_.on -ceq 'Horse' })[0].marks = $names2
foreach ($n in @(4, ''), @(5, 'the armor bonus')) { $two.armor = @($n[0]); Try-Reader "a suit of +1 and +2 that gives $($n[0])" $n[1] { Seated $two 'two marks' } }

# ---- dead in its suit when the game was saved
Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/bearboar-bear-savedead.json"))); Pass 'bearboar-bear-savedead is accepted as written'
. (Join-Path $PSScriptRoot 'runtime/BearBoarCold.ps1')
New-World
$s = @((Act 'bare' 'Horse' 'look'), (Act 'stock' 'Horse' 'stock' $L), (Act 'buy' 'Horse' 'buy' $L), (Act 'wear-horse' 'Horse' 'wear' $L), (Act 'stock-2' 'Horse' 'stock' $L), (Act 'buy-2' 'Horse' 'buy' $L), (Act 'stash' 'Horse' 'stash' $L)); $w.dead = @('Horse')
$s += @((Act 'horse-at-save' 'Horse' 'look'), (Act 'bear-at-save' 'Bear' 'look')); $rows = [ordered]@{ 'loaded-horse' = (Act 'x' 'Horse' 'look').result; 'loaded-bear' = (Act 'x' 'Bear' 'look').result }; $gone = Look 'Horse' $L; $w.dead = @()
$up = (Act 'x' 'Horse' 'look').result; $up.act = 'raise'; $up.during = @{ dead = $gone }; $rows['cold-sleep'] = @{ injected = $true; act = 'sleep'; before = $gone; after = $gone; during = @{ dead = $gone; raises = $false } }; $rows['cold-raise'] = $up; $rows['cold-off-horse'] = (Act 'a' 'Horse' 'off').result; $rows['cold-fetch'] = (Act 'b' 'Horse' 'fetch' $L).result
$cold = @{ steps = $s; rows = $rows }
function Test-Dead([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $c = Copy-Deep $cold; & $Change; Try-Reader "loading savedead: $What" $Refusal { Assert-KmcBearBoarBarding @{ cavalierCold = @{ producerRunId = 'cav08-plan-bearboar-bear-savedead-04' } } $(Copy-Deep @{ barding = $c.rows }) $c.steps } }
Test-Dead 'a sound run' ''
Test-Dead 'a Horse that the load raises' 'life' { $c.rows.'loaded-horse'.after.life = 'Conscious' }
Test-Dead 'a dead Horse without its suit' 'the loaded Horse' { $c.rows.'loaded-horse'.after.worn = $null }
Test-Dead 'an empty chest' 'stash' { $c.rows.'loaded-horse'.after.stash = @() }
Test-Dead 'a bonus twice after the rest' 'the armor bonus' { $c.rows.'cold-raise'.after.armor = @(2, 2) }
Test-Dead 'a revival that raises nobody' 'the raised Horse' { $c.rows.'cold-raise'.after.life = 'Dead' }
Test-Dead 'a bonus left behind' 'without its suit' { Truly $c.rows.'cold-off-horse' 'ac' 20 }
Test-Dead 'the two suits exchanged by the rest' 'the suit of the Horse' { $a = $c.rows.'cold-raise'.after; $n = $a.stash[0].id; $a.stash[0].id = $a.worn.id; $a.worn.id = $n; $a.suits[0].id = $n }
Test-Dead 'the worn suit twice at the end' 'both suits at the end' { $x = $c.rows.'cold-fetch'.after.suits; $x[1].id = $x[0].id }
Test-Dead 'another suit in the chest after the rest' 'the suit in the chest' { $c.rows.'cold-raise'.after.stash[0].id = 99 }
Test-Dead 'another suit in the bags than the one it wears' 'the slot and the bags' { $c.rows.'loaded-horse'.after.suits[0].id = 98 }
Test-Dead 'another suit in the chest just before' 'by name' { $c.rows.'cold-fetch'.before.stash[0].id = 97 }
Test-Dead 'two of the suit from the chest' 'one by one' { foreach ($x in $c.rows.'cold-fetch'.after.suits) { if ($x.id -eq $c.rows.'cold-fetch'.thing) { $x.count = 2 } } }
Test-Dead 'a suit of another kind at the end' 'one by one' { $c.rows.'cold-fetch'.after.suits[1].item = "Suit:$B" }
Test-Dead 'another suit in the bags as the load shows it' 'by name' { $x = $c.rows.'loaded-horse'.before; $x.suits[0].id = 731; $x.worn.id = 731 }
Test-Dead 'the two suits exchanged while the Bear is looked at' 'by name' { foreach ($k in 'before','after') { $x = $c.rows.'loaded-bear'.$k; $n = $x.stash[0].id; $x.stash[0].id = $x.suits[0].id; $x.suits[0].id = $n } }
Test-Dead 'an empty slot on the dead Horse before the rest' 'the slot and the bags' { $c.rows.'cold-raise'.during.dead.worn = $null }
Test-Dead 'a suit that is nobody''s after the rest' 'whose the worn piece is' { $c.rows.'cold-raise'.after.worn.wielder = $false }
Test-Dead 'a Horse that still has a suit in its slot at the end' 'the slot and the bags' { $c.rows.'cold-fetch'.after.worn = Copy-Deep $c.rows.'loaded-horse'.after.worn }
function At-Save([scriptblock]$Do) { foreach ($n in 'horse-at-save','bear-at-save') { $x = @($c.steps | Where-Object { $_.id -ceq $n })[0].result; foreach ($look in $x.before, $x.after) { & $Do $look } } }
Test-Dead 'another suit in the chest at the save' 'the suit in the chest, by name' { At-Save { param($look) $look.stash[0].id = 731 } }
Test-Dead 'the worn suit in the chest as well at the save' 'the suit in the chest, by name' { At-Save { param($look) $look.stash[0].id = $look.suits[0].id } }
Test-Dead 'the dead Horse''s suit without the magic it has in the bags' 'the magic in the slot' { $c.rows.'cold-raise'.during.dead.suits[0].marks = @('ArmorEnhancementBonus1:a9ea95c5e02f9b7468447bc1010fe152') }
Test-Dead 'a rest that was none' 'cold-sleep, what it does' { $c.rows.'cold-sleep'.act = 'look' }
Test-Dead 'a Horse that the rest raises' 'over the rest' { $c.rows.'cold-sleep'.after.life = 'Conscious' }
Test-Dead 'a suit gone over the rest' 'the slot and the bags' { $c.rows.'cold-sleep'.after.worn = $null }
Test-Dead 'the chest changed over the rest' 'by name' { $c.rows.'cold-sleep'.after.stash[0].id = 97 }
Test-Dead 'a look before the rest that says nothing' 'does not say what the party has' { $c.rows.'cold-raise'.during.dead = Copy-Deep @{ life = 'Dead'; finally = $true } }
Test-Dead 'the Bear looked at instead of the dead Horse' 'the animal' { $x = $c.rows.'cold-raise'.during; $x.dead = Copy-Deep $c.rows.'loaded-bear'.after; $x.dead.life = 'Dead'; $x.dead.finally = $true }
Test-Dead 'a raised Horse that is nowhere' 'somebody who is gone' { $c.rows.'cold-raise'.after.suits[0].onLives = $false }
Test-Dead 'a bonus that returns without a suit' 'an armor bonus without armor' { $c.rows.'cold-fetch'.after.armor = @(2) }
Test-Dead 'the chest''s suit twice' 'the chest at the end' { $c.rows.'cold-fetch'.after.stash = @($c.rows.'loaded-horse'.after.stash) }

# ---- what an enemy's blows at a companion bring with them (the shared reader)
function Blow([string]$By, [string]$To, [int]$Bonus, [int]$Rolled, [int]$Against = 0, [int]$All = $Rolled, [int[]]$Rolls = @(5, 3), [double]$Half = 1, $Pre = $null) {
    $deal = @{ n = 9; k = 'deal'; id = 4; calc = 3; by = $By; to = $To; step = 's'; withoutReduction = $All; beforeDifficulty = $All; damage = $All; roll = 2; attack = 1; parent = 1; fake = $false }
    $calc = @{ n = 8; k = 'calc'; id = 3; deal = 4; by = $By; to = $To; step = 's'; chunks = @(@{ dice = '1d8'; bonus = $Bonus; bonusTarget = $Against; critical = 2; kept = 2; weapon = $true; maximized = $false; factors = @(1.0, 1.0, 1.0, $Half); preRolled = $Pre; rolled = $Rolled; before = $All; reduction = 0; immune = $false; after = $All }) }
    $dice = @($(if ($null -eq $Pre) { $Rolls })) | ForEach-Object { @{ n = 7; k = 'die'; rule = 3; roll = 'damage'; rolls = 1; die = 8; value = $_ } }
    return Copy-Deep @{ party = @('rider', 'riderMount'); events = @($dice) + $calc + $deal }
}
foreach ($case in @(
    @('a weak critical on the party', @(, @('t-foe', 'riderMount', 27, 35)), ''), @('a full critical on the party', @(, @('t-foe', 'riderMount', 27, 62)), ''), @('two weak ones', @(@('t-foe', 'riderMount', 27, 35), @('t-foe', 'rider', 4, 12)), ''),
    @('a weak one after a full one', @(@('t-foe', 'riderMount', 27, 62), @('t-foe', 'riderMount', 27, 35)), 'in another way'), @('a weak critical of the party''s own', @(, @('riderMount', 't-foe', 27, 35)), "is '35', not '62'"),
    @('a weak one that adds only against its target', @(@('t-foe', 'riderMount', 27, 35), @('t-foe', 'riderMount', 0, 8, 4, 12)), ''), @('the same, added twice after a weak one', @(@('t-foe', 'riderMount', 27, 35), @('t-foe', 'riderMount', 0, 8, 4, 16)), 'in another way'),
    @('a full one that adds only against its target', @(, @('t-foe', 'riderMount', 0, 8, 4, 16)), ''), @('a weak critical by somebody the plan does not know', @(, @('stranger', 'riderMount', 27, 35)), "is '35', not '62'"),
    @('a halved one that says nothing, and a full one after it', @(@('t-foe', 'riderMount', 0, 7, 1, 4, @(4, 3), 0.5), @('t-foe', 'riderMount', 27, 62)), ''), @('a halved one that says nothing, and a weak one after it', @(@('t-foe', 'riderMount', 0, 7, 1, 4, @(4, 3), 0.5), @('t-foe', 'riderMount', 27, 35)), ''),
    @('dice rolled before, weak', @(@('t-foe', 'riderMount', 27, 35), @('t-foe', 'riderMount', 0, 8, 4, 12, @(), 1, 8)), ''), @('dice rolled before, full after a weak one', @(@('t-foe', 'riderMount', 27, 35), @('t-foe', 'riderMount', 0, 8, 4, 16, @(), 1, 8)), 'in another way'),
    @('a critical that adds nothing', @(, @('t-foe', 'riderMount', 27, 8)), "is '8', not '62'"), @('a penalty taken once', @(, @('t-foe', 'riderMount', -2, 6)), "is '6', not '4'"))) {
    $crits = @{ foes = @('t-foe') }; $said = ''; try { foreach ($b in $case[1]) { $r = Blow @b; Assert-KmcPlanDelivery $r @($r.events | Where-Object { $_.k -ceq 'deal' })[0] $crits } } catch { $said = $_.Exception.Message }
    if ($(if ($case[2]) { $said -cnotlike "*$($case[2])*" } else { $said })) { throw "FAIL $($case[0]): $said" }; Pass "enemy blows: $($case[0])"
}
# ---- the arrows of the crowd a measured window adds (the shared reader)
$archer = '3d7689c4-895e-4b00-a4d3-6b22bb659817'; $second = '041f550c-d7c5-4025-aba8-5c527a1a7bb5'
function Shots { return Copy-Deep @{ plan = @{ steps = @(@{ id = 'fight'; do = 'measure'; crowd = 1 }, @{ id = 'still'; do = 'measure' }) }; events = @(
    @{ n = 2; k = 'roll'; id = 11; attack = 12; by = $archer; to = 'rider'; step = 'fight'; hit = $true }, @{ n = 3; k = 'attack'; id = 12; roll = 11; deal = 0; by = $archer; to = 'rider'; step = 'fight'; category = 'Longbow' },
    @{ n = 9; k = 'deal'; id = 13; attack = 12; roll = 11; by = $archer; to = 'rider'; step = 'fight'; fake = $false }) } }
foreach ($case in @(@('as shot', $true, { }), @('that lands after the window', $true, { $deal.step = 'still' }), @('of a miss', $false, { $roll.hit = $false }), @('on somebody else', $false, { $deal.to = 'riderMount' }), @('by somebody else of the crowd', $false, { $deal.by = $second }),
    @('of another shot''s roll', $false, { $deal.roll = 7 }), @('of no shot', $false, { $deal.attack = 0 }), @('of a shot nobody made', $false, { $deal.attack = 99 }), @('before its shot', $false, { $deal.n = 1 }), @('whose shot names a hit', $false, { $shot.deal = 14 }), @('of a sword', $false, { $shot.category = 'Longsword' }),
    @('that lands twice', $false, { $r.events = @($r.events) + (Copy-Deep $deal) }), @('in a window without a crowd', $false, { $shot.step = 'still' }), @('by somebody the plan knows', $false, { foreach ($e in $r.events) { $e.by = 't-foe' } }), @('that is a guess of the game', $false, { $deal.fake = $true }))) {
    $r = Shots; $roll = $r.events[0]; $shot = $r.events[1]; $deal = $r.events[2]; & $case[2]
    if ((Test-KmcPlanCrowdArrow $r $deal @($archer, $second)) -ne $case[1]) { throw "FAIL an arrow $($case[0])" }; Pass "an arrow of the crowd: $($case[0])"
}
$r = Shots; if ((@(Get-KmcPlanCrowd $r) -join ',') -cne $archer) { throw 'FAIL who is in the crowd' }; Pass 'the crowd is who shot in its window'
$r = Shots; foreach ($e in $r.events) { $e.step = 'still' }; if (@(Get-KmcPlanCrowd $r).Count) { throw 'FAIL a crowd without its window' }; Pass 'nobody is a crowd in a window without one'
$r = Shots; $r.events = @($r.events) + (Copy-Deep $r.events[1]); $r.events[3].by = $second; $said = ''; try { [void]@(Get-KmcPlanCrowd $r) } catch { $said = $_.Exception.Message }; if ($said -cnotlike '*2 strangers struck, and its crowd is of 1*') { throw "FAIL too many strangers: $said" }; Pass 'more strangers than the crowd has are refused'
$felled = Copy-Deep @{ events = @(@{ n = 6; k = 'life'; step = 'end-horse'; unit = 'riderMount'; state = 'Dead' }) }; $fells = [pscustomobject]@{ id = 'end-horse'; do = 'attack'; actor = 't-foe'; target = 'riderMount'; fells = 'Dead' }; $plainly = [pscustomobject]@{ id = 'x'; do = 'attack'; actor = 't-foe'; target = 'riderMount' }; $ours = [pscustomobject]@{ id = 'y'; do = 'attack'; actor = 'rider'; target = 'riderMount'; fells = 'Dead' }
foreach ($case in @(@('the animal at its enemy', $fells, 'riderMount', 't-foe', $true), @('the animal after it fell', $fells, 'riderMount', 't-foe', $false, 9), @('its rider', $fells, 'rider', 't-foe', $false), @('another companion', $fells, 'secondMount', 't-foe', $false), @('the animal at somebody else', $fells, 'riderMount', 't-other', $false), @('an attack that is to fell nobody', $plainly, 'riderMount', 't-foe', $false), @('an order of the party', $ours, 'riderMount', 'rider', $false))) {
    if ((Test-KmcPlanFightsBack $felled $case[1] ([pscustomobject]@{ n = $(if ($case.Count -gt 5) { $case[5] } else { 4 }); step = 'end-horse'; by = $case[2]; to = $case[3] })) -ne $case[4]) { throw "FAIL strikes back: $($case[0])" }; Pass "strikes back: $($case[0])"
}

# ---- what releases a companion, with the game's own classes
& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The custody rules failed.' }
Write-Output "Barding custody: $($script:passed) checks passed."
