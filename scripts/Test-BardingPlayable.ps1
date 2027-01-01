# Barding, Sprint 06 (docs/missions/barding/SPRINT-06-PLAYABLE.md). Offline: the readers of the two whole-game plans on made-up runs, what an ordinary game offers with the installed
# game's own classes, every animal's suit over the game's own save format, and the ledger of evidence. Not a game run: those are the plans themselves.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingLedger.ps1')
foreach ($n in 'barding-wearers','barding-life','barding-cost','barding-trips','bearboar-bear-saveplay') { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$n.json"))); Pass "$n is accepted as written" }
$studded = '1a933910cf6030989a79e3e27a467754'
# The mod's own test host refuses a step with a word it does not know before the first one is played. Its list is read from its source, so that no plan can be sound here and refused there.
$shapes = @{}; foreach ($m in [regex]::Matches([IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierPlanSteps.cs')), '\{ "(\w+)", "([A-Za-z ]*)" \}')) { $shapes[$m.Groups[1].Value] = @('id','do','dice') + @($m.Groups[2].Value -split ' ') }
function Unknown-Words($Plan) { return @(foreach ($step in $Plan.steps) { $p = @($step.PSObject.Properties.Name); if (-not $shapes.ContainsKey([string]$step.do)) { "$($step.id): $($step.do)" } else { foreach ($n in $p) { if ($shapes[[string]$step.do] -cnotcontains $n) { "$($step.id): $n" } } } }) }
$files = @(Get-ChildItem -LiteralPath $plans -Filter '*.json' | Where-Object { $_.Name -cne 'manifest.json' }); $strange = @(foreach ($file in $files) { $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($file.FullName)); if ($null -ne (Get-KmcPlanField $plan 'steps')) { Unknown-Words $plan | ForEach-Object { "$($file.BaseName) $_" } } })
if ($shapes.Count -lt 30 -or $strange.Count) { throw "FAIL the host would refuse: $($strange -join '; ')" }; Pass "the test host knows every word of all $($files.Count) plans"
$odd = ConvertFrom-Json -InputObject '{"steps":[{"id":"a","do":"square","won":true},{"id":"b","do":"square","lost":true},{"id":"c","do":"fly"}]}'; Same 'b: lost,c: fly' ((Unknown-Words $odd) -join ',') 'words nobody knows'; Pass 'and a word it does not know is found'
# What a blow, a touch and a brilliant weapon meet, as the game's own rule says.
$plain = ${function:Look}; function Look([string]$Unit, [string]$Suit = '') { $k = & $plain $Unit $Suit; $k | Add-Member defense (Copy-Deep @{ blow = $k.ac; touch = $k.touch; brilliant = $k.ac - (@($k.armor) | Measure-Object -Sum).Sum }); return $k }
function Open-Shop { foreach ($g in $L, $L, $studded, $studded) { $w.next++; $w.stock += @{ guid = $g; id = $w.next; on = $null; marks = @() } } }

# ---- every animal once
$who = 'Horse','RidingDog','Bear','Boar','Mammoth','Dog','Wolf','Elk','Smilodon','Leopard','MonitorLizard'
$text = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Domain/CavalierMounts.cs')); $names = @([regex]::Matches($text, 'new CavalierMount\("(\w+)"') | ForEach-Object { $_.Groups[1].Value } | Sort-Object)
Same ($names -join ',') (@($who | Sort-Object) -join ',') 'the animals of the product and those of the plan'; Pass 'the plan has every animal the product has'
New-World; $w.friends = ''; Open-Shop; $w.money = 1500; $e = @(); $last = 'Horse'; $place = 12; foreach ($n in $who) { $w.units[$n] = @($place, 11, ($place - 1), 40, 2, 3, 1, 1); $w.training[$n] = @('None','Light'); $place++ }
$s = @((Act 'purse' 'Horse' 'purse'), (Act 'buy' 'Horse' 'buy' $L))
foreach ($n in $who) {
    $i = $n.ToLowerInvariant(); if ($n -cne 'Horse') { $s += @{ id = "take-$i"; do = 'retrain'; result = @{ mount = @($last, $n) } }; $last = $n }
    $s += @((Act "bare-$i" $n 'look'), (Act "wear-$i" $n 'wear' $L)); $weapon = [string]@((Look $n).attacks)[0].weapon
    $s += @{ id = "hit-$i"; do = 'attack'; result = @{ attacks = 1 } }; $e += @{ step = "hit-$i"; k = 'attack'; by = 'riderMount'; to = "t-$i"; weapon = $weapon; roll = 5 }; $s += Act "off-$i" $n 'off'
}
$people = @{ rider = @{ id = 'Man' }; ownerMount = @{ id = 'Horse' }; riderMount = @{ id = 'Bear' } }; $sound = @{ steps = $s; events = $e; units = $people }
function Try-All([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-wearers' $sound $What $Refusal $Change }
Try-All 'a sound run' ''
Try-All 'an animal that is the one before' 'bare-boar, the animal' { foreach ($k in 'bare','wear','off') { foreach ($x in 'before','after') { $y = (Row "$k-boar").$x; $y.unit = 'Bear'; foreach ($p in @($y.suits)) { if ($p.on) { $p.on = 'Bear' } } } } }
Try-All 'an Elk that is a Wolf' 'its kind' { (Row 'bare-elk').after.kind = 'Wolf:eab864d9ca3415644a792792fd81bf87' }
Try-All 'somebody else''s animal' 'whose animal it is' { (Row 'bare-leopard').after.owner = 'Second' }
Try-All 'a Smilodon the suit does nothing for' 'armor class' { Truly (Row 'wear-smilodon') 'ac' ([int](Row 'wear-smilodon').before.ac) }
Try-All 'a slower Mammoth' 'speed' { Truly (Row 'wear-mammoth') 'speed' 30 }
Try-All 'a sheet that says more than the rule' 'a blow' { (Row 'wear-dog').after.defense.blow -= 2 }
Try-All 'a Monitor Lizard that only stands there' 'did not attack' { $run.events = @($run.events | Where-Object { $_.step -cne 'hit-monitorlizard' }) }
Try-All 'an attack with another weapon' 'attacked with' { @($run.events | Where-Object { $_.step -ceq 'hit-wolf' })[0].weapon = 'Longsword:0' }
Try-All 'an attack that costs the suit''s armor' 'after its attack' { foreach ($k in 'before') { (Row 'off-bear').$k.ac -= 2 } }
Try-All 'a second suit from nowhere' 'the one suit' { foreach ($k in 'before','after') { (Row 'bare-elk').$k.suits = @((Row 'bare-elk').$k.suits) + (Copy-Deep @{ item = "Suit:$L"; id = 99; worn = $false; count = 1; marks = @(); on = $null; onLives = $null }) } }
Try-All 'a copy of the suit in the chest' 'the chest' { $on = $false; foreach ($x in $run.steps) { if ($x.do -ceq 'barding') { foreach ($k in 'before','after') { if ($x.id -ceq 'buy' -and $k -ceq 'after') { $on = $true }; if ($on) { $x.result.$k.stash = @(Copy-Deep @{ item = "Suit:$L"; id = 98; count = 1; marks = @() }) } } } } }
Try-All 'an attack that costs what the sheet does not show' 'after its attack' { (Row 'off-dog').before.defense.blow -= 2 }
Try-All 'armor left on the Boar' 'as before' { (Row 'off-boar').after.mobility -= 1 }

# ---- one suit's life, in one game
. (Join-Path $PSScriptRoot 'runtime/BearBoarCold.ps1')
function New-Life { New-World; Open-Shop; $w.training.Bear = @('None','Light'); $w.training.Horse = @('None','Light') }
$people.owner = @{ id = 'Man' }; New-Life
$s = @(@{ id = 'take'; do = 'retrain'; result = @{ mount = @('Old', 'Bear') } }, (Act 'bare' 'Bear' 'look'), (Act 'purse' 'Bear' 'purse'), (Act 'shelf' 'Bear' 'shelf'), (Act 'buy-leather' 'Bear' 'buy' $L), (Act 'buy-studded' 'Bear' 'buy' $studded), (Act 'wear-leather' 'Bear' 'wear' $L), (Act 'wear-studded' 'Bear' 'wear' $studded))
$ac = [int]$s[-1].result.after.ac; $s += @(@{ id = 'strike'; do = 'attack'; result = @{ attacks = 1 } }, @{ id = 'struck'; do = 'attack'; result = @{ attacks = 1 } }, (Act 'fought' 'Bear' 'look'))
$there = { param($id, $area) @{ id = $id; do = 'travel'; result = @{ to = $area; area = $area; autoSave = 'None'; writes = 0 } } }; $s += @((& $there 'village' '0eed7a8820af0c549a7eee0a6bd1feb9'), (& $there 'home' 'c49315fe499f0e5468af6f19242499a2'), (Act 'travelled' 'Bear' 'look'))
$s += @((Act 'off-bear' 'Bear' 'off'), (Act 'wear-horse' 'Horse' 'wear' $studded), (Act 'off-horse' 'Horse' 'off'), (Act 'sell' 'Bear' 'sell' $studded), (Act 'rebuy' 'Bear' 'buy' $studded), (Act 'shelf-end' 'Bear' 'shelf'))
$e = @(@{ step = 'strike'; k = 'attack'; by = 'rider'; to = 't-foe' }, @{ step = 'struck'; k = 'roll'; by = 't-foe'; to = 'riderMount'; flatFooted = $false; ac = $ac; bonus = 9; hit = (12 + 9 -ge $ac); result = 'x'; acModifiers = @(@{ v = 3; d = 'Armor'; s = $null }) })
$life = @{ steps = $s; events = $e; units = $people }
function Try-Life([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-life' $life $What $Refusal $Change }
Try-Life 'a sound run' ''
Try-Life 'a shelf that somebody filled by hand' 'the shelf' { (Row 'shelf').shelf[0].count = 3 }
Try-Life 'a price that is not the shown one' 'the price' { (Row 'buy-studded').price = 90 }
Try-Life 'a comparison that promises too much' 'the studded leather' { $r = Row 'wear-studded'; $r.rows = @($r.rows | ForEach-Object { $_ -replace 'AC \+1', 'AC +3' }) }
Try-Life 'an exchange without a question' 'The question was' { (Row 'wear-studded').asked = @() }
Try-Life 'a blow that met no armor' 'armor in that armor class' { @($run.events | Where-Object { $_.k -ceq 'roll' })[0].acModifiers = @() }
Try-Life 'a blow against another number than the sheet''s' 'the armor class the blow met' { @($run.events | Where-Object { $_.k -ceq 'roll' })[0].ac = 14 }
Try-Life 'a rider who struck nobody' 'struck nobody' { $run.events = @($run.events | Where-Object { $_.step -cne 'strike' }) }
Try-Life 'a journey that ended elsewhere' 'the journey' { (Row 'village').area = 'c49315fe499f0e5468af6f19242499a2' }
Try-Life 'gold gone on the way' 'gold' { $on = $false; foreach ($x in $run.steps) { if ($x.id -ceq 'travelled') { $on = $true }; if ($on -and $x.do -ceq 'barding') { foreach ($k in 'before','after') { $x.result.$k.money -= 5 } } } }
Try-Life 'a Bear that came back without its suit' 'at home again' { foreach ($k in 'before','after') { $x = (Row 'travelled').$k; $x.worn = $null; $x.armor = @(); $x.ac -= 3; foreach ($p in @($x.suits)) { $p.worn = $false; $p.on = $null } } }
function Onward-From([string]$From, [scriptblock]$Do) { $on = $false; foreach ($x in $run.steps) { if ($x.do -cne 'barding') { continue }; foreach ($k in 'before','after') { if ("$($x.id)/$k" -ceq $From) { $on = $true }; if ($on) { & $Do $x.result.$k $x } } } }
Try-Life 'an exchange that leaves a copy in the chest' 'the chest' { Onward-From 'wear-studded/after' { param($k) $k.stash = @(Copy-Deep @{ item = "Suit:$studded"; id = 98; count = 1; marks = @() }) } }
Try-Life 'a rule that forgets the suit on the way home' 'at home again' { foreach ($k in 'before','after') { (Row 'travelled').$k.defense.blow -= 3 } }
Try-Life 'a suit that teaches the Horse to bite' 'the Horse, attacks' { foreach ($a in @((Row 'wear-horse').after.attacks)) { $a.bonus += 5 } }
Try-Life 'the Horse in another suit' 'on the Horse' { (Row 'wear-horse').after.worn.id = 88 }
Try-Life 'a suit bought back that he still has' 'the shelf at the end' { (Row 'shelf-end').shelf[-1].count = 2 }

# ---- what the suits cost
New-World; $w.friends = 'RidingDog'; $w.money = 2000; $w.next = 2; $w.stock = @(1, 2 | ForEach-Object { @{ guid = $L; id = $_; on = $null; marks = @() } }); $w.units.Bear = @(16, 11, 15, 40, 4, 3, 1, 1); $w.training.Bear = @('None','Light'); $w.training.Horse = @('None','Light'); $s = @(); $e = @()
foreach ($step in (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-cost.json"))).steps) {
    $id = [string]$step.id; $on = $(if ((Get-KmcPlanField $step 'unit') -ceq 'ownerMount') { 'Bear' } else { 'Horse' })
    switch ($step.do) {
        'barding' { $s += Act $id $on $step.act ([string](Get-KmcPlanField $step 'item')) }
        'measure' { $n = 0; $page = $null -ne (Get-KmcPlanField $step 'page'); $s += @{ id = $id; do = 'measure'; result = @{ injected = $true; cap = 60; sync = 1; ms = @(1..$step.frames | ForEach-Object { 8 + ($_ % 10) / 10 }); counted = $step.frames - 1; collections = 1; bytes = 20480 * ($step.frames - 1); visits = $(if ($page) { 10 } else { 0 }); pages = @(if ($page) { 1..10 | ForEach-Object { 'Horse' } }); from = 1000; to = 1000 + $step.frames; warmup = 60 } }
            if ($id -clike 'fight-*') { $e += @(1100, 1300, 1500 | ForEach-Object { @{ step = $id; f = $_; k = 'attack'; by = 'rider'; to = 't-first'; weapon = 'W:1'; roll = 5 } }) } }
    }
}
$cost = @{ steps = $s; events = $e; units = @{ riderMount = @{ id = 'Horse' }; ownerMount = @{ id = 'Bear' } } }
function Try-Cost([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-cost' $cost $What $Refusal $Change }
function Slower([string]$Like, [double]$By) { foreach ($x in $run.steps) { if ($x.id -clike $Like) { $x.result.ms = @($x.result.ms | ForEach-Object { $_ * $By }) } } }
Try-Cost 'a sound run' ''
Try-Cost 'a fight that is slower in suits' 'fight: a frame takes' { Slower 'fight-worn-*' 1.6 }
Try-Cost 'a single slow window among three' '' { Slower 'still-worn-2' 1.6 }
Try-Cost 'suits that ask for memory in every frame' 'still: a frame asks for' { foreach ($x in $run.steps) { if ($x.id -clike 'still-worn-*') { $x.result.bytes = $x.result.bytes * 4 } } }
Try-Cost 'hitches while the page is open' 'page: a frame takes' { foreach ($x in $run.steps) { if ($x.id -clike 'page-worn-*') { $n = 0; $x.result.ms = @($x.result.ms | ForEach-Object { $n++; if ($n % 12) { $_ } else { 40 } }) } } }
Try-Cost 'a window that lost frames' 'did not time' { (Row 'still-bare-2').ms = @(1, 2, 3) }
Try-Cost 'a page nobody opened' 'opened the page' { (Row 'page-worn-1').visits = 0 }
Try-Cost 'memory nobody counted' 'counted the memory' { (Row 'fight-bare-3').counted = 20 }
Try-Cost 'a fight without a blow' 'Fewer than two blows' { $run.events = @($run.events | Where-Object { $_.step -cne 'fight-worn-1' }) }
Try-Cost 'a fight that was over before it was measured' 'Fewer than two blows' { foreach ($x in $run.events) { $x.f = 990 } }
Try-Cost 'somebody else''s page' 'whose page was shown' { (Row 'page-worn-2').pages = @(1..10 | ForEach-Object { 'Man' }) }
Try-Cost 'one animal looked at twice' 'the animal' { foreach ($x in $run.steps) { if ($x.id -like 'wear-other-*' -or $x.id -like 'off-other-*') { foreach ($k in 'before','after') { $x.result.$k = Copy-Deep (Row ($x.id -replace 'other-', '')).$k } } } }
Try-Cost 'collections in every frame' 'counted the memory' { foreach ($x in $run.steps) { if ($x.do -ceq 'measure') { $x.result.counted = 0; $x.result.collections = @($x.result.ms).Count } } }
Try-Cost 'a page that takes a second to open' 'page: 18 frames over 100 ms' { foreach ($x in $run.steps) { if ($x.id -clike 'page-worn-*') { $n = -1; $x.result.ms = @($x.result.ms | ForEach-Object { $n++; if ($n % 90 -eq 1) { 1000 } else { $_ } }) } } }
Try-Cost 'a page that opens a little later every time' 'the player waits' { foreach ($x in $run.steps) { if ($x.id -clike 'page-worn-*') { $n = -1; $x.result.ms = @($x.result.ms | ForEach-Object { $n++; if ($n % 90 -eq 31) { 60 } else { $_ } }) } } }
Try-Cost 'a window without the suits it should have' 'put nothing on' { (Row 'wear-other-2').after.worn = $null }
# ---- the way to the capital with the suits and without
New-World; $w.friends = 'RidingDog'; $w.money = 2000; $w.next = 2; $w.stock = @(1, 2 | ForEach-Object { @{ guid = $L; id = $_; on = $null; marks = @() } }); $w.units.Bear = @(16, 11, 15, 40, 4, 3, 1, 1); $w.training.Bear = @('None','Light'); $w.training.Horse = @('None','Light'); $s = @()
foreach ($step in (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-trips.json"))).steps) {
    $id = [string]$step.id; $on = $(if ((Get-KmcPlanField $step 'unit') -ceq 'ownerMount') { 'Bear' } else { 'Horse' }); $to = $(if ($id -clike 'home-*') { 'c49315fe499f0e5468af6f19242499a2' } else { '0eed7a8820af0c549a7eee0a6bd1feb9' })
    if ($step.do -ceq 'barding') { $s += Act $id $on $step.act ([string](Get-KmcPlanField $step 'item')) } elseif ($step.do -ceq 'travel') { $s += @{ id = $id; do = 'travel'; result = @{ to = $to; area = $to; autoSave = 'None'; writes = 0; seconds = 14.5 } } }
}
$trips = @{ steps = $s; events = @(); units = @{ riderMount = @{ id = 'Horse' }; ownerMount = @{ id = 'Bear' } } }
function Try-Trips([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-trips' $trips $What $Refusal $Change }
Try-Trips 'a sound run' ''
Try-Trips 'a journey nobody timed' 'took no time' { (Row 'home-worn-1').seconds = 0 }
Try-Trips 'suits that hold up both ways to the capital' 'The way village takes' { foreach ($k in 1, 2) { (Row "village-worn-$k").seconds = 22 } }
Try-Trips 'one way of two held up by something else' '' { (Row 'home-worn-2').seconds = 40 }
Try-Trips 'a first way that is slow for everybody' '' { (Row 'village-warm').seconds = 60 }
Try-Trips 'a journey that ends somewhere else' 'ended in' { (Row 'village-worn-2').area = 'c49315fe499f0e5468af6f19242499a2' }
Try-Trips 'an animal that went without its suit' 'put nothing on' { (Row 'wear-other').after.worn = $null }
Try-Trips 'a suit lost on the way' 'was gone after the journeys' { (Row 'off').before.worn = $null }

# ---- two suits around a save
New-Life
$s = @((Act 'bare' 'Bear' 'look'), (Act 'purse' 'Bear' 'purse'), (Act 'shelf' 'Bear' 'shelf'), (Act 'buy-leather' 'Bear' 'buy' $L), (Act 'buy-studded' 'Bear' 'buy' $studded), (Act 'wear-leather' 'Bear' 'wear' $L), (Act 'wear-studded' 'Bear' 'wear' $studded), (Act 'horse-at-save' 'Horse' 'look'), (Act 'bear-at-save' 'Bear' 'look'))
$cold = @{ steps = $s; rows = [ordered]@{ 'loaded-horse' = (Act 'a' 'Horse' 'look').result; 'loaded-bear' = (Act 'b' 'Bear' 'look').result; 'cold-off-bear' = (Act 'c' 'Bear' 'off').result; 'cold-wear-horse' = (Act 'd' 'Horse' 'wear' $studded).result
    'cold-off-horse' = (Act 'e' 'Horse' 'off').result; 'cold-sell' = (Act 'f' 'Horse' 'sell' $studded).result; 'cold-buy' = (Act 'g' 'Horse' 'buy' $studded).result; 'cold-shelf' = (Act 'h' 'Horse' 'shelf').result } }
# The seat and the save themselves are judged by the script every such plan has; here only the suit.
$whole = [IO.File]::ReadAllText("$plans/bearboar-bear-saveplay.assert.ps1"); $line = @($whole -split "`r?`n" | Where-Object { $_ -clike '*Assert-BarebackSave.ps1*' }); if ($line.Count -ne 1) { throw 'The save is not judged.' }
$body = [scriptblock]::Create($whole.Replace($line[0], '').Replace('(Join-Path $PSScriptRoot ''../Assert-BardingLife.ps1'')', "'$((Join-Path $PSScriptRoot 'runtime/Assert-BardingLife.ps1') -replace "'", "''")'"))
$both = @{ steps = $s; units = @{ riderMount = @{ id = 'Bear' }; ownerMount = @{ id = 'Horse' } } }
function Try-Save([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $run = As-Handed 'bearboar-bear-saveplay' (Copy-Deep $both); & $Change; Try-Reader "bearboar-bear-saveplay: $What" $Refusal { & $body $run } }
Try-Save 'a sound run' ''
Try-Save 'gold gone before the save' 'the gold at the save' { foreach ($k in 'before','after') { foreach ($n in 'horse-at-save','bear-at-save') { (Row $n).$k.money -= 5 } } }
Try-Save 'a Bear without its suit at the save' 'the Bear at the save' { foreach ($k in 'before','after') { $x = (Row 'bear-at-save').$k; $x.worn = $null; $x.armor = @(); $x.ac -= 3; foreach ($p in @($x.suits)) { $p.worn = $false; $p.on = $null } } }
$cold.first = @{ horse = $cold.rows.'loaded-horse'.after; bear = $cold.rows.'loaded-bear'.after }
function Try-Load([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $c = Copy-Deep $cold; & $Change; Try-Reader "loading saveplay: $What" $Refusal { Assert-KmcBearBoarBarding @{ cavalierCold = @{ producerRunId = 'cav08-plan-bearboar-bear-saveplay-04' } } $(Copy-Deep @{ barding = $c.rows; bardingFirst = $c.first }) $c.steps } }
Try-Load 'a sound run' ''
function Later([string]$From, [scriptblock]$Do) { $on = $false; foreach ($n in @($c.rows.PSObject.Properties.Name)) { foreach ($k in 'before','after') { if ("$n/$k" -ceq $From) { $on = $true }; if ($on) { & $Do $c.rows.$n.$k } } } }
Try-Load 'the same Bear in the Horse''s place' 'the books: the animal' { foreach ($n in 'cold-wear-horse','cold-off-horse') { foreach ($k in 'before','after') { $x = $c.rows.$n.$k; $x.unit = 'Bear'; foreach ($p in @($x.suits)) { if ($p.on) { $p.on = 'Bear' } } } } }
Try-Load 'a Horse that comes back as the Bear' 'the loaded Horse' { foreach ($k in 'before','after') { $c.rows.'loaded-horse'.$k = Copy-Deep $c.rows.'loaded-bear'.$k } }
Try-Load 'the rider''s own armor gone over the load' 'armors' { $c.first.horse.armors = @(); $c.first.bear.armors = @(); Later 'loaded-horse/before' { param($k) $k.armors = @() } }
Try-Load 'a sale that leaves a copy in the chest' 'other armor and the chest' { Later 'cold-sell/after' { param($k) $k.stash = @(Copy-Deep @{ item = "Suit:$studded"; id = 98; count = 1; marks = @() }) } }
Try-Load 'a sale that puts the leather on somebody else' 'the other suits' { Later 'cold-sell/after' { param($k) foreach ($p in @($k.suits | Where-Object { [string]$_.item -clike "*:$L" })) { $p.worn = $true; $p.on = 'Dog'; $p.onLives = $true } } }
Try-Load 'a Bear that is bare until it is dismounted' 'the first look at the horse, suits' { $x = $c.first.bear; $x.worn = $null; $x.armor = @(); $x.ac -= 3; foreach ($k in 'horse','bear') { foreach ($p in @($c.first.$k.suits)) { $p.worn = $false; $p.on = $null } } }
Try-Load 'a rule that forgets the suit after the load' 'the first look at the bear, numbers' { $c.first.bear.defense.blow -= 3 }
Try-Load 'a Bear that comes back bare' 'the loaded Bear' { $x = $c.rows.'loaded-bear'.after; $x.worn = $null; $x.ac -= 3 }
Try-Load 'another suit on the Horse' 'the slot and the bags' { $c.rows.'cold-wear-horse'.after.worn.id = 88 }
Try-Load 'a suit of two points on the Horse' 'the armor bonus' { $c.rows.'cold-wear-horse'.after.armor = @(2) }
Try-Load 'a check penalty nobody feels' 'the announced stealth' { $c.rows.'cold-wear-horse'.after.stealth += 1 }
Try-Load 'a suit sold at its full price' 'the price' { $c.rows.'cold-sell'.price = 100 }
Try-Load 'gold lost on the way to the merchant' 'the gold since the last step' { foreach ($n in 'cold-sell','cold-buy','cold-shelf') { foreach ($k in 'before','after') { $c.rows.$n.$k.money -= 3 } } }
Try-Load 'a shelf that was filled up again' 'the shelf at the end' { $c.rows.'cold-shelf'.shelf[0].count = 2 }
Try-Load 'the other suit gone as well' 'the two suits' { foreach ($n in 'cold-off-bear','cold-wear-horse','cold-off-horse') { foreach ($k in 'before','after') { $c.rows.$n.$k.suits = @($c.rows.$n.$k.suits | Where-Object { [string]$_.item -clike "*:$studded" }) } } }

# ---- the other animals' saves in their suit
foreach ($n in 'boar','dog','wolf','ekunwolf','elk','smilodon','leopard','monitorlizard') { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/bearboar-$n-saveworn.json"))); Pass "bearboar-$n-saveworn is accepted as written" }
New-World; Open-Shop; $w.training.Bear = @('None','Light'); $w.training.Horse = @('None','Light')
$s = @((Act 'bare' 'Bear' 'look'), (Act 'purse' 'Bear' 'purse'), (Act 'buy' 'Bear' 'buy' $L), (Act 'wear' 'Bear' 'wear' $L), (Act 'horse-at-save' 'Horse' 'look'), (Act 'bear-at-save' 'Bear' 'look'))
$worn = @{ steps = $s; units = $people }; $wornCold = @{ steps = $s; rows = [ordered]@{ 'loaded-horse' = (Act 'a' 'Horse' 'look').result; 'loaded-bear' = (Act 'b' 'Bear' 'look').result; 'loaded-drawn' = (Act 'x' 'Bear' 'look').result; 'cold-off-bear' = (Act 'c' 'Bear' 'off').result; 'cold-drawn' = (Act 'y' 'Bear' 'look').result } }
# What is drawn of the one suit, after the load and without it.
foreach ($n in 'loaded-drawn','cold-drawn') { $wornCold.rows.$n.act = 'draw' }
$bare = @{ unit = 'Bear'; kind = '3eb6ad60c8b9fe34fafa32e1f429ff5b'; wears = $null; strays = 0; theirs = 0; due = $null; count = 0; coat = @{ points = 3000; armor = $false } }; $wornCold.rows.'cold-drawn'.drawn = $bare; $wornCold.rows.'cold-drawn'.service = @{ parts = 0; renderers = 0; refusals = 0 }
$wornCold.rows.'loaded-drawn'.lies = Model-Lies; $wornCold.rows.'loaded-drawn'.drawn = @{ unit = 'Bear'; kind = '3eb6ad60c8b9fe34fafa32e1f429ff5b'; wears = $L; strays = 0; theirs = 0; due = 'Light/Leather'; style = 'Light/Leather'; count = 1; coat = $bare.coat; adopted = $true; seen = $true; layer = $true; bones = $true; marked = $true; picture = 'KMC_Barding_Leather'; armorBox = @(-0.4, 0.5, -0.8, 0.4, 1.6, 0.6); coatBox = @(-0.45, 0, -1.2, 0.45, 2.2, 1.4) }
$wornCold.rows.'loaded-drawn'.service = @{ parts = 1; renderers = 1; refusals = 0 }
function Try-Worn([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $run = As-Handed 'bearboar-boar-saveworn' (Copy-Deep $worn); & $Change; Try-Reader "the save of a worn suit: $What" $Refusal { & (Join-Path $PSScriptRoot 'runtime/Assert-BardingWornSave.ps1') $run } }
Try-Worn 'a sound run' ''
Try-Worn 'an animal that saves without it' 'bear-at-save' { foreach ($k in 'before','after') { $x = (Row 'bear-at-save').$k; $x.worn = $null; $x.armor = @() } }
Try-Worn 'a suit that weighs on it' 'speed' { Truly (Row 'wear') 'speed' 30 }
Try-Worn 'a suit nobody paid for' 'the price' { (Row 'buy').price = 0 }
$wornCold.first = @{ horse = $wornCold.rows.'loaded-horse'.after; bear = $wornCold.rows.'loaded-bear'.after }
function Try-WornLoad([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $c = Copy-Deep $wornCold; & $Change; Try-Reader "loading saveworn: $What" $Refusal { Assert-KmcBearBoarBarding @{ cavalierCold = @{ producerRunId = 'cav08-plan-bearboar-boar-saveworn-04' } } $(Copy-Deep @{ barding = $c.rows; bardingFirst = $c.first }) $c.steps } }
Try-WornLoad 'a sound run' ''
Try-WornLoad 'a merchant with more suits once it is taken off' 'the books: the table' { foreach ($p in @($c.rows.'cold-off-bear'.after.stocked)) { $p.count = 23 } }
Try-WornLoad 'an animal that is bare when it is first looked at' 'the slot and the bags' { $c.rows.'loaded-bear'.before.worn = $null }
Try-WornLoad 'an animal that comes back bare' 'the loaded Bear' { $x = $c.rows.'loaded-bear'.after; $x.worn = $null; $x.ac -= 2 }
Try-WornLoad 'a second suit after the load' 'the bags' { foreach ($r in $c.rows.PSObject.Properties) { foreach ($k in 'before','after') { $r.Value.$k.suits = @($r.Value.$k.suits) + (Copy-Deep @{ item = "Suit:$L"; id = 99; worn = $false; count = 1; marks = @(); on = $null; onLives = $null }) } }; foreach ($k in 'horse','bear') { $c.first.$k.suits = @($c.first.$k.suits) + (Copy-Deep @{ item = "Suit:$L"; id = 99; worn = $false; count = 1; marks = @(); on = $null; onLives = $null }) }; foreach ($x in @($c.steps | Where-Object { $_.id -clike '*-at-save' })) { $x.result.after.suits = @($x.result.after.suits) + (Copy-Deep @{ item = "Suit:$L"; id = 99; worn = $false; count = 1; marks = @(); on = $null; onLives = $null }) } }
Try-WornLoad 'a suit that is not drawn after the load' 'after the load, armors' { $c.rows.'loaded-drawn'.drawn.count = 0 }
Try-WornLoad 'an armor drawn twice after the load' 'armors in the whole game' { $c.rows.'loaded-drawn'.service.parts = 2 }
Try-WornLoad 'an armor that hangs beside the animal after the load' 'off the coat' { $c.rows.'loaded-drawn'.lies.worn = $c.rows.'loaded-drawn'.lies.lifted }
Try-WornLoad 'the drawing of another animal after the load' 'the animal' { $c.rows.'loaded-drawn'.drawn.unit = 'Horse' }
Try-WornLoad 'two drawings of another kind of animal' 'the kind of animal' { foreach ($k in 'loaded-drawn','cold-drawn') { $c.rows.$k.drawn.kind = 'a207eff7953731b44acf1a3fa4354c2d' } }
Try-WornLoad 'a drawing that says it is bare' 'the suit' { $c.rows.'loaded-drawn'.drawn.wears = $null }
Try-WornLoad 'an armor drawn on without the suit' 'the suit off, armors' { $c.rows.'cold-drawn'.drawn.count = 1 }
Try-WornLoad 'armor that stays when the suit is off' 'without the suit' { Truly $c.rows.'cold-off-bear' 'ac' 20 }

Try-Reader 'a loading run whose word of a suit nobody reads' 'nothing here reads it' { Assert-KmcBearBoarBarding @{ cavalierCold = @{ producerRunId = 'cav08-plan-bearboar-boar-savenew-04' } } $(Copy-Deep @{ barding = $wornCold.rows }) $s }

# ---- the ledger: every criterion once, no evidence without its run, and none that the product has left behind
Test-KmcBardingLedgerFaults; Assert-KmcBardingLedger (Split-Path $PSScriptRoot -Parent); Pass 'the ledger of evidence is complete and true to this tree'

# ---- a player's game offers the suits without being asked, and no older plan is disturbed by it
$mod = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Join-Path $PSScriptRoot '../bin/Release/KingmakerMountedCombat.dll'))); $offer = $mod.GetType('KingmakerMountedCombat.Integration.BardingOffer', $true).GetProperty('Open', [Reflection.BindingFlags]'Static,Public,NonPublic')
if ($offer.GetValue($null) -ne $true) { throw 'An ordinary game offers nothing.' }; Pass 'an ordinary game offers the suits'

# ---- what an ordinary game has, with the game's own classes
& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The offer or an animal failed.' }
Write-Output "Barding, the whole: $($script:passed) checks passed."
