# Barding, the end of Sprint 08 (docs/missions/barding/SPRINT-08-COVERAGE.md). Offline: the readers of the two last plans (a suit's life with nothing drawn, and what drawing costs) on runs
# made up from each plan's own steps, with faults planted. Not a game run: those are the plans themselves.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
$studded = '1a933910cf6030989a79e3e27a467754'; $chain = '78d27fca6e096596e89cf22056b5d743'; $looks = @{ $L = 'Light/Leather'; $studded = 'Light/Leather'; $chain = 'Light/Rings' }
$plain = ${function:Look}; function Look([string]$Unit, [string]$Suit = '') { $k = & $plain $Unit $Suit; $k | Add-Member defense (Copy-Deep @{ blow = $k.ac; touch = $k.touch; brilliant = $k.ac - (@($k.armor) | Measure-Object -Sum).Sum }); return $k }
function Drawing([string]$Unit) {
    $worn = $w.suits | Where-Object { $_.on -ceq $Unit } | ForEach-Object { $_.guid } | Select-Object -First 1; $due = $(if ($worn -and -not $m.hidden) { $looks[$worn] } else { $null })
    $d = @{ unit = $Unit; kind = $kindOf[$Unit]; wears = $worn; strays = 0; theirs = 0; due = $due; count = [int]($null -ne $due); coat = @{ name = 'coat'; points = 3000; armor = $false } }; if (-not $due) { $m.on.Remove($Unit); return $d }
    # One armor hangs on the animal until its look changes.
    $m.made["$Unit $due"] = 1; $m.pictures[$due] = 1; if (-not $m.on.ContainsKey($Unit) -or $m.on[$Unit].due -cne $due) { $m.puts++; $m.on[$Unit] = @{ due = $due; material = $m.puts } }
    return $d + @{ style = $due; open = 0.6; points = 2100; mesh = 1; material = $m.on[$Unit].material; picture = "KMC_Barding_$($due.Split('/')[1])"; adopted = $true; seen = $true; layer = $true; bones = $true; marked = $true; armorBox = @(-0.4, 0.5, -0.8, 0.4, 1.6, 0.6); coatBox = @(-0.45, 0, -1.2, 0.45, 2.2, 1.4) }
}
# The run as the plan orders it, step by step.
function Play([string]$Plan, [string]$Mine, [string]$Other, [int]$Money) {
    New-World; $w.friends = ''; foreach ($g in $L, $L, $studded, $studded) { $w.next++; $w.stock += @{ guid = $g; id = $w.next; on = $null; marks = @() } }
    $w.money = $Money; $w.units.Bear = @(16, 11, 15, 40, 4, 3, 1, 1); foreach ($u in 'Bear','Horse') { $w.training[$u] = @('None','Light') }
    $script:m = @{ hidden = $false; made = @{}; pictures = @{}; puts = 0; on = @{} }; $steps = @(); $events = @(); $camp = 'c49315fe499f0e5468af6f19242499a2'
    foreach ($step in (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$Plan.json"))).steps) {
        $id = [string]$step.id; $act = Get-KmcPlanField $step 'act'; $on = $(if ((Get-KmcPlanField $step 'unit') -ceq 'ownerMount') { $Other } else { $Mine }); $r = @{}
        switch ($step.do) {
            'barding' {
                if ($act -cne 'draw') { $steps += Act $id $on $act ([string](Get-KmcPlanField $step 'item')); if ($act -ceq 'wear') { $steps[-1].result.drawnAfter = 0.35 }; continue }
                $by = Get-KmcPlanField $step 'by'; if ($by -and $by -cne 'count') { $m.hidden = $by -cne 'shown' }; $a = Act $id $on 'look'; $own = Drawing $on; $next = Drawing $(if ($on -ceq $Mine) { $Other } else { $Mine }); $n = $m.made.Count
                $a.result.act = 'draw'; $a.result += @{ waited = 0.4; drawn = $own; others = @($next); service = @{ attachments = $m.puts; builds = $n; fits = $n; refusals = 0; pictures = $m.pictures.Count; lastFit = 41.5; longest = 44.0; parts = $own.count + $next.count; renderers = $own.count + $next.count; meshes = $n; materials = $n + $own.count + $next.count; textures = $m.pictures.Count } }; $steps += $a }
            'retrain' { $steps += @{ id = $id; do = 'retrain'; result = @{ mount = @('Old', $Mine) } } }
            { $_ -cin 'attack','charge' } { $steps += @{ id = $id; do = [string]$step.do; result = @{ attacks = 1 } }; $events += @{ step = $id; k = 'attack'; by = [string]$step.actor; to = [string]$step.target; weapon = 'Sword:1'; charge = $step.do -ceq 'charge'; opportunity = $false; full = $false; number = 0; count = 1 }
                if ($step.do -ceq 'charge') { foreach ($by in 'rider','riderMount') { $foe = [string]$step.target; $t = $steps.Count * 10.0 + $events.Count / 100; $late = $events.Count % 9 / 10; $rolled = 5 + $events.Count % 7; $order = 900 + $events.Count; $events += @(@{ step = $id; k = 'command'; command = $order; t = $t; unit = $by; type = 'Pair'; action = 'Standard'; phase = 'start'; to = $foe; ability = $null; free = $false; result = 'None' }, @{ step = $id; k = 'command'; command = $order; t = $t + $late; unit = $by; type = 'Pair'; action = 'Standard'; phase = 'act'; to = $foe; ability = $null; free = $false; result = 'Success'; paid = @((5.96 - $late), 0, 0) }, @{ step = $(if ($by -ceq 'rider') { $id } else { 'later' }); k = 'command'; command = $order; t = $t + 1; unit = $by; type = 'Pair'; action = 'Standard'; phase = 'end'; to = $foe; ability = $null; free = $false; result = 'Success' }, @{ step = $id; k = 'calc'; id = 700 + $events.Count; by = $by; to = $foe; chunks = @(@{ dice = '1d8'; bonus = 5; bonusTarget = 0; type = 'Physical'; weapon = $true; precision = $false; critical = $null; factors = @(1.0, 1.0); reduction = 0; immune = $false; alignment = '0'; ignores = $false; maximized = $false; preRolled = $null; kept = $null; rolled = $rolled; before = $rolled; after = $rolled }) }, @{ step = $id; k = 'deal'; calc = 700 + $events.Count; by = $by; to = $foe; fake = $false; damage = $rolled; source = 'RuleAttackWithWeapon' },
                    @{ step = $id; k = 'weapon'; by = $by; weapon = 'Sword:1'; edge = 19; multiplier = 2; statBonus = 5; additional = 0; damage = @(,@('1d8', 5, 'Physical')); modifiers = @() }, @{ step = $id; k = 'roll'; by = $by; to = $foe; charge = $true; bonus = 10; d20 = 3 + $events.Count % 17; sources = @(); modifiers = @(@{ v = 2; d = 'None'; s = 'ChargeBuff' }) }) } }
                if ($id -ceq 'struck') { $ac = [int](Look $Mine).ac; $events += @{ step = $id; k = 'roll'; by = 't-foe'; to = 'riderMount'; flatFooted = $false; ac = $ac; bonus = 9; hit = (12 + 9 -ge $ac); result = 'x'; acModifiers = @(@{ v = 3; d = 'Armor'; s = $null }) } } }
            'measure' { $steps += @{ id = $id; do = 'measure'; result = @{ injected = $true; cap = 60; sync = 1; ms = @(1..$step.frames | ForEach-Object { 8 + ($_ % 10) / 10 }); counted = $step.frames - 1; collections = 1; bytes = 20480 * ($step.frames - 1); visits = $(if (Get-KmcPlanField $step 'page') { 10 } else { 0 }); pages = @(if (Get-KmcPlanField $step 'page') { 1..10 | ForEach-Object { $Mine } }); from = 1000; to = 1000 + $step.frames; warmup = 60 } }
                if ($id -clike 'fight-*') { $events += @(1100, 1300 | ForEach-Object { @{ step = $id; f = $_; k = 'attack'; by = 'rider'; to = 't-first' } }) } }
            'travel' { $to = $(if ($id -ceq 'home') { $camp } else { '0eed7a8820af0c549a7eee0a6bd1feb9' }); $steps += @{ id = $id; do = 'travel'; result = @{ to = $to; area = $to; autoSave = 'None'; writes = 0; seconds = 14.5 } } }
        }
    }
    return @{ steps = $steps; events = $events; units = @{ rider = @{ id = 'Man' }; owner = @{ id = 'Man' }; riderMount = @{ id = $Mine }; ownerMount = @{ id = $Other } } }
}
foreach ($n in 'barding-plain','barding-seen','barding-swaps','barding-fought','barding-crowded') { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$n.json"))); Pass "$n is accepted as written" }

# ---- one suit's life with nothing drawn
$life = Play 'barding-plain' 'Bear' 'Horse' 1500
function Try-Plain([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-plain' $life $What $Refusal $Change }
Try-Plain 'a sound run' ''
Try-Plain 'an armor that is drawn all the same' 'plain-fought, armors' { $r = Row 'plain-fought'; $r.drawn = Copy-Deep (Row 'drawn-again').drawn }
Try-Plain 'an armor left on another animal' 'armors in the whole game' { (Row 'plain-travelled').service.parts = 1 }
Try-Plain 'a suit that is gone because nobody sees it' 'the suit' { (Row 'plain-travelled').drawn.wears = $null }
Try-Plain 'drawing that does not come back' 'drawn-again, armors' { (Row 'drawn-again').drawn.count = 0 }
Try-Plain 'a suit that does nothing unseen' 'armor class' { Truly (Row 'wear-studded') 'ac' ([int](Row 'wear-studded').before.ac) }
Try-Plain 'a charge that did not come' 'did not charge' { $run.events = @($run.events | Where-Object { $_.step -cne 'charge' }) }
Try-Plain 'a drawn charge that did not come' 'did not charge' { $run.events = @($run.events | Where-Object { $_.step -cne 'charge-again' }) }
Try-Plain 'a rider who strikes harder with the armor drawn' 'the charge of the rider' { @($run.events | Where-Object { $_.step -ceq 'charge-again' -and $_.k -ceq 'weapon' -and $_.by -ceq 'rider' })[0].damage[0][1] = 6 }
Try-Plain 'a Bear that charges for nothing with the armor drawn' 'the charge of the riderMount' { @($run.events | Where-Object { $_.step -ceq 'charge-again' -and $_.k -ceq 'command' -and $_.unit -ceq 'riderMount' -and $_.phase -ceq 'act' })[0].paid = @(0, 0, 0) }
Try-Plain 'a rider who is ready again too soon' 'the charge of the rider' { $e = @($run.events | Where-Object { $_.step -ceq 'charge-again' -and $_.k -ceq 'command' -and $_.unit -ceq 'rider' -and $_.phase -ceq 'act' })[0]; $e.paid[0] -= 3.5 }
Try-Plain 'three points more by the foe' 'the charge of the rider' { $c = @($run.events | Where-Object { $_.step -ceq 'charge-again' -and $_.k -ceq 'calc' -and $_.by -ceq 'rider' })[0]; $c.chunks[0].bonusTarget = 3; $c.chunks[0].rolled += 3; $c.chunks[0].after += 3; @($run.events | Where-Object { $_.k -ceq 'deal' -and $_.calc -eq $c.id })[0].damage += 3 }
Try-Plain 'three points more that nobody reckoned' 'the charge of the rider' { @($run.events | Where-Object { $_.step -ceq 'charge-again' -and $_.k -ceq 'deal' -and $_.by -ceq 'rider' })[0].damage += 3 }
Try-Plain 'a Bear that is better armored after its charge undrawn' 'plain-charged' { (Row 'plain-charged').after.ac += 1 }
Try-Plain 'a better roll with the armor drawn' 'the charge of the rider' { @($run.events | Where-Object { $_.step -ceq 'charge-again' -and $_.k -ceq 'roll' -and $_.by -ceq 'rider' })[0].bonus = 12 }
Try-Plain 'a second blow with the armor drawn' 'the charge of the rider' { $run.events += (Copy-Deep @($run.events | Where-Object { $_.step -ceq 'charge-again' -and $_.k -ceq 'attack' })[0]) }
Try-Plain 'a charge that strikes and ends otherwise with the armor drawn' 'the charge of the rider' { $n = @($run.events | Where-Object { $_.step -ceq 'charge-again' -and $_.k -ceq 'command' -and $_.unit -ceq 'rider' })[0].command; @($run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'end' -and $_.command -eq $n })[0].result = 'Interrupt' }
Try-Plain 'a Bear''s order that ends otherwise in the next step' 'the charge of the riderMount' { $n = @($run.events | Where-Object { $_.step -ceq 'charge-again' -and $_.k -ceq 'command' -and $_.unit -ceq 'riderMount' })[0].command; @($run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'end' -and $_.command -eq $n })[0].result = 'Fail' }
Try-Plain 'an order that nobody saw end' 'nobody saw end' { $run.events = @($run.events | Where-Object { $_.k -cne 'command' -or $_.phase -cne 'end' }) }
Try-Plain 'the highest damage without a die' 'the charge of the rider' { @($run.events | Where-Object { $_.step -ceq 'charge-again' -and $_.k -ceq 'calc' -and $_.by -ceq 'rider' })[0].chunks[0].maximized = $true }
Try-Plain 'a charge nobody wrote down' 'has no record' { $run.events = @($run.events | Where-Object { $_.step -cnotlike 'charge*' -or $_.k -ceq 'attack' }) }
Try-Plain 'other dice in the second charge' '' { foreach ($e in $run.events) { if ($e.step -ceq 'charge-again' -and $e.k -ceq 'roll') { $e.d20 = 20 } } }
Try-Plain 'the Horse with its armor drawn though nothing is' 'plain-horse, armors' { $r = Row 'plain-horse'; $r.drawn.count = 1 }
Try-Plain 'nothing drawn in the second charge' 'drawn-charged, armors' { (Row 'drawn-charged').drawn.count = 0 }
Try-Plain 'a blow that met no armor' 'armor in that armor class' { @($run.events | Where-Object { $_.k -ceq 'roll' })[0].acModifiers = @() }

# ---- what drawing costs
$seen = Play 'barding-seen' 'Horse' 'Bear' 2000
function Try-Seen([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-seen' $seen $What $Refusal $Change }
function Slower([string]$Like, [double]$By) { foreach ($x in $run.steps) { if ($x.id -clike $Like) { $x.result.ms = @($x.result.ms | ForEach-Object { $_ * $By }) } } }
Try-Seen 'a sound run' ''
Try-Seen 'somebody else''s page' 'whose page was shown' { (Row 'page-drawn-2').pages = @(1..10 | ForEach-Object { 'Man' }) }
Try-Seen 'one slow window among three' '' { Slower 'still-drawn-2' 1.6 }
Try-Seen 'drawn armor that asks for memory in every frame' 'still: a frame asks for' { foreach ($x in $run.steps) { if ($x.id -clike 'still-drawn-*') { $x.result.bytes = $x.result.bytes * 4 } } }
Try-Seen 'a window that compares nothing' 'draw-drawn-2, armors' { (Row 'draw-drawn-2').drawn.count = 0 }
Try-Seen 'a window with the armor still there' 'draw-plain-3' { $r = Row 'draw-plain-3'; $r.drawn = Copy-Deep (Row 'draw-drawn-1').drawn }
Try-Seen 'the other animal without its armor' 'the other animal, armors' { @((Row 'draw-drawn-3').others)[0].count = 0 }
Try-Seen 'a game that stops for the first armor' 'an armor took 380' { (Row 'draw-drawn-1').service.lastFit = 380 }
Try-Seen 'a look that stops the game later on' 'one look at the animals took 345' { (Row 'end').service.longest = 345 }
Try-Seen 'two materials that stay behind' 'materials with no suit on' { (Row 'end').service.materials += 2 }
Try-Seen 'drawn parts without a mark that stay behind' 'renderers in the whole game at the end' { (Row 'end').service.renderers = 2 }
Try-Seen 'materials that pile up' 'materials with no suit on' { (Row 'end').service.materials = 30 }
Try-Seen 'an armor nobody took off' 'at the end' { (Row 'end').service.parts = 1 }
Try-Seen 'an armor made anew in every window' 'armors made and kept' { (Row 'end').service.builds = 12 }
Try-Seen 'a run whose trace holds no blow' 'says nothing' { $run.events = @($run.events | Where-Object { $_.k -cne 'attack' }) }
$swaps = Play 'barding-swaps' 'Horse' 'Bear' 2000
function Try-Swaps([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-swaps' $swaps $What $Refusal $Change }
Try-Swaps 'a sound run' ''
Try-Swaps 'a game that stops for the first rings' 'an armor took 305' { (Row 'see-chain-1').service.lastFit = 305 }
Try-Swaps 'an armor that comes long after its suit' 'the armor came after' { (Row 'swap-chain-3').drawnAfter = 2.6 }
Try-Swaps 'an armor that never comes while the page is open' 'not within three seconds' { (Row 'swap-leather-2').drawnAfter = $null }
Try-Swaps 'materials that pile up with the suits on' 'materials with two suits on' { (Row 'see-leather-5').service.materials += 1 }
Try-Swaps 'an armor made anew at every change' 'after the tenth' { (Row 'end').service.builds = 12 }
Try-Swaps 'rings that stay after leather is put on' 'the look it has' { (Row 'see-leather-4').drawn.style = 'Light/Rings' }
Try-Swaps 'a game that stops for the first armor' 'an armor took 380' { (Row 'first').service.lastFit = 380 }
Try-Swaps 'a look that stops the game later on' 'one look at the animals took 345' { (Row 'end').service.longest = 345 }
Try-Swaps 'the other animal without its armor' 'the other animal, armors' { @((Row 'first').others)[0].count = 0 }
Try-Swaps 'an armor nobody took off' 'at the end' { (Row 'end').service.parts = 1 }
Try-Swaps 'a run whose trace holds no blow' 'says nothing' { $run.events = @($run.events | Where-Object { $_.k -cne 'attack' }) }
$fought = Play 'barding-fought' 'Horse' 'Bear' 2000
function Try-Fought([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-fought' $fought $What $Refusal $Change }
Try-Fought 'a sound run' ''
Try-Fought 'drawn armor that makes a fight slower' 'fight: a frame takes' { Slower 'fight-drawn-*' 1.6 }
Try-Fought 'a fight that was over before it was measured' 'Fewer than two blows' { foreach ($x in $run.events) { if ([string]$x.step -clike 'fight-*') { $x.f = 990 } } }
Try-Fought 'frames that stop the fight now and then' 'frames over 100 ms' { foreach ($x in $run.steps) { if ($x.id -clike 'fight-drawn-*') { foreach ($i in 50, 150, 350) { $x.result.ms[$i] = 110 } } } }
Try-Fought 'a few long frames in every fight' 'fight: all frames together' { foreach ($x in $run.steps) { if ($x.id -clike 'fight-drawn-*') { foreach ($i in 1..13) { $x.result.ms[$i * 30] = 90 } } } }
Try-Fought 'a fight that compares nothing' 'draw-drawn-2, armors' { (Row 'draw-drawn-2').drawn.count = 0 }
Try-Fought 'armor that is gone in the saddle' 'ridden-drawn-2, armors' { (Row 'ridden-drawn-2').drawn.count = 0 }
Try-Fought 'armor that is lost in the fight' 'fought-drawn-3, armors' { (Row 'fought-drawn-3').drawn.count = 0 }
Try-Fought 'the other animal without its armor in the fight' 'fought-drawn-1, the other animal, armors' { @((Row 'fought-drawn-1').others)[0].count = 0 }
Try-Fought 'armor that goes and comes back in the fight' 'attachments before and after it' { (Row 'fought-drawn-2').service.attachments += 1 }
Try-Fought 'armor drawn in the fight that is to go without' 'fought-plain-2' { $r = Row 'fought-plain-2'; $r.drawn = Copy-Deep (Row 'fought-drawn-1').drawn }
Try-Fought 'a look that stops the game in a fight' 'one look at the animals took 345' { (Row 'fought-drawn-2').service.longest = 345 }
Try-Fought 'a look that stops the game on the way down' 'one look at the animals took 345' { (Row 'end').service.longest = 345 }
Try-Fought 'an armor made anew and thrown away in the fight' 'armors made and kept' { foreach ($x in $run.steps) { if ($x.id -cin 'ridden-drawn-3','fought-drawn-3','end') { $x.result.service.builds += 1 } } }
Try-Fought 'an armor nobody took off' 'at the end' { (Row 'end').service.parts = 1 }
$crowded = Play 'barding-crowded' 'Horse' 'Bear' 2000; foreach ($x in $crowded.steps) { if ([string]$x.id -clike 'fight-*') { $x.result.crowd = @{ count = 10; fighting = 10; struck = 8 }; $x.result.gone = $true } }
function Try-Crowd([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-crowded' $crowded $What $Refusal $Change }
Try-Crowd 'a sound run' ''
Try-Crowd 'a crowd that is not there' 'no ten more enemies' { (Row 'fight-plain-2').PSObject.Properties.Remove('crowd') }
Try-Crowd 'a crowd of which two fell or fled' 'no ten more enemies' { (Row 'fight-drawn-3').crowd.fighting = 8 }
Try-Crowd 'a crowd that only stands there' 'only 1 of them struck' { (Row 'fight-drawn-1').crowd.struck = 1 }
Try-Crowd 'a crowd that stays' 'Somebody of the crowd stayed' { (Row 'fight-plain-1').gone = $false }
Try-Crowd 'drawn armor that makes the crowded fight slower' 'fight: a frame takes' { Slower 'fight-drawn-*' 1.6 }
$d = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-crowded.json")); @($d.steps | Where-Object { $_.id -ceq 'still-warm' })[0] | Add-Member crowd 10; Try-Reader 'a crowd without a fight' 'brings its crowd to no fight' { Assert-KmcCavalierPlanDocument $d }
Write-Output "Barding, the end: $($script:passed) checks passed."
