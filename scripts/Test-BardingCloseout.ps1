# Barding, the end of Sprint 08 (docs/missions/barding/SPRINT-08-COVERAGE.md). Offline: the readers of the two last plans (a suit's life with nothing drawn, and what drawing costs) on runs
# made up from each plan's own steps, with faults planted. Not a game run: those are the plans themselves.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
$studded = '1a933910cf6030989a79e3e27a467754'; $chain = '78d27fca6e096596e89cf22056b5d743'; $looks = @{ $L = 'Light/Leather'; $studded = 'Light/Leather'; $chain = 'Light/Rings' }
$plain = ${function:Look}; function Look([string]$Unit, [string]$Suit = '') { $k = & $plain $Unit $Suit; $k | Add-Member defense (Copy-Deep @{ blow = $k.ac; touch = $k.touch; brilliant = $k.ac - (@($k.armor) | Measure-Object -Sum).Sum }); return $k }
function Drawing([string]$Unit) {
    $worn = $w.suits | Where-Object { $_.on -ceq $Unit } | ForEach-Object { $_.guid } | Select-Object -First 1; $due = $(if ($worn -and -not $m.hidden) { $looks[$worn] } else { $null })
    $d = @{ unit = $Unit; kind = $kindOf[$Unit]; wears = $worn; strays = 0; theirs = 0; due = $due; count = [int]($null -ne $due); coat = @{ name = 'coat'; points = 3000; armor = $false } }; if (-not $due) { return $d }
    $m.made["$Unit $due"] = 1; $m.pictures[$due] = 1; $m.puts++
    return $d + @{ style = $due; open = 0.6; points = 2100; mesh = 1; material = $m.puts; picture = "KMC_Barding_$($due.Split('/')[1])"; adopted = $true; seen = $true; layer = $true; bones = $true; marked = $true; armorBox = @(-0.4, 0.5, -0.8, 0.4, 1.6, 0.6); coatBox = @(-0.45, 0, -1.2, 0.45, 2.2, 1.4) }
}
# The run as the plan orders it, step by step.
function Play([string]$Plan, [string]$Mine, [string]$Other, [int]$Money) {
    New-World; $w.friends = ''; foreach ($g in $L, $L, $studded, $studded) { $w.next++; $w.stock += @{ guid = $g; id = $w.next; on = $null; marks = @() } }
    $w.money = $Money; $w.units.Bear = @(16, 11, 15, 40, 4, 3, 1, 1); foreach ($u in 'Bear','Horse') { $w.training[$u] = @('None','Light') }
    $script:m = @{ hidden = $false; made = @{}; pictures = @{}; puts = 0 }; $steps = @(); $events = @(); $camp = 'c49315fe499f0e5468af6f19242499a2'
    foreach ($step in (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$Plan.json"))).steps) {
        $id = [string]$step.id; $act = Get-KmcPlanField $step 'act'; $on = $(if ((Get-KmcPlanField $step 'unit') -ceq 'ownerMount') { $Other } else { $Mine }); $r = @{}
        switch ($step.do) {
            'barding' {
                if ($act -cne 'draw') { $steps += Act $id $on $act ([string](Get-KmcPlanField $step 'item')); continue }
                $by = Get-KmcPlanField $step 'by'; if ($by) { $m.hidden = $by -cne 'shown' }; $a = Act $id $on 'look'; $own = Drawing $on; $next = Drawing $(if ($on -ceq $Mine) { $Other } else { $Mine }); $n = $m.made.Count
                $a.result.act = 'draw'; $a.result += @{ drawn = $own; others = @($next); service = @{ attachments = $m.puts; builds = $n; fits = $n; refusals = 0; pictures = $m.pictures.Count; lastFit = 41.5; parts = $own.count + $next.count; meshes = $n; materials = $n; textures = $m.pictures.Count } }; $steps += $a }
            'retrain' { $steps += @{ id = $id; do = 'retrain'; result = @{ mount = @('Old', $Mine) } } }
            { $_ -cin 'attack','charge' } { $steps += @{ id = $id; do = [string]$step.do; result = @{ attacks = 1 } }; $events += @{ step = $id; k = 'attack'; by = [string]$step.actor; to = [string]$step.target }
                if ($id -ceq 'struck') { $ac = [int](Look $Mine).ac; $events += @{ step = $id; k = 'roll'; by = 't-foe'; to = 'riderMount'; flatFooted = $false; ac = $ac; bonus = 9; hit = (12 + 9 -ge $ac); result = 'x'; acModifiers = @(@{ v = 3; d = 'Armor'; s = $null }) } } }
            'measure' { $steps += @{ id = $id; do = 'measure'; result = @{ injected = $true; cap = 60; sync = 1; ms = @(1..$step.frames | ForEach-Object { 8 + ($_ % 10) / 10 }); counted = $step.frames - 1; collections = 1; bytes = 20480 * ($step.frames - 1); visits = $(if (Get-KmcPlanField $step 'page') { 10 } else { 0 }); pages = @(if (Get-KmcPlanField $step 'page') { 1..10 | ForEach-Object { $Mine } }); from = 1000; to = 1000 + $step.frames; warmup = 60 } }
                if ($id -clike 'fight-*') { $events += @(1100, 1300 | ForEach-Object { @{ step = $id; f = $_; k = 'attack'; by = 'rider'; to = 't-first' } }) } }
            'travel' { $to = $(if ($id -ceq 'home') { $camp } else { '0eed7a8820af0c549a7eee0a6bd1feb9' }); $steps += @{ id = $id; do = 'travel'; result = @{ to = $to; area = $to; autoSave = 'None'; writes = 0; seconds = 14.5 } } }
        }
    }
    return @{ steps = $steps; events = $events; units = @{ rider = @{ id = 'Man' }; owner = @{ id = 'Man' }; riderMount = @{ id = $Mine }; ownerMount = @{ id = $Other } } }
}
foreach ($n in 'barding-plain','barding-seen') { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$n.json"))); Pass "$n is accepted as written" }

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
Try-Plain 'a blow that met no armor' 'armor in that armor class' { @($run.events | Where-Object { $_.k -ceq 'roll' })[0].acModifiers = @() }

# ---- what drawing costs
$seen = Play 'barding-seen' 'Horse' 'Bear' 2000
function Try-Seen([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-seen' $seen $What $Refusal $Change }
function Slower([string]$Like, [double]$By) { foreach ($x in $run.steps) { if ($x.id -clike $Like) { $x.result.ms = @($x.result.ms | ForEach-Object { $_ * $By }) } } }
Try-Seen 'a sound run' ''
Try-Seen 'drawn armor that makes a fight slower' 'fight: a frame takes' { Slower 'fight-drawn-*' 1.6 }
Try-Seen 'a fight that was over before it was measured' 'Fewer than two blows' { foreach ($x in $run.events) { if ([string]$x.step -clike 'fight-*') { $x.f = 990 } } }
Try-Seen 'somebody else''s page' 'whose page was shown' { (Row 'page-drawn-2').pages = @(1..10 | ForEach-Object { 'Man' }) }
Try-Seen 'frames that stop the fight now and then' 'frames over 100 ms' { foreach ($x in $run.steps) { if ($x.id -clike 'fight-drawn-*') { foreach ($i in 50, 150, 350) { $x.result.ms[$i] = 250 } } } }
Try-Seen 'one slow window among three' '' { Slower 'still-drawn-2' 1.6 }
Try-Seen 'drawn armor that asks for memory in every frame' 'still: a frame asks for' { foreach ($x in $run.steps) { if ($x.id -clike 'still-drawn-*') { $x.result.bytes = $x.result.bytes * 4 } } }
Try-Seen 'a window that compares nothing' 'draw-drawn-2, armors' { (Row 'draw-drawn-2').drawn.count = 0 }
Try-Seen 'a window with the armor still there' 'draw-plain-3' { $r = Row 'draw-plain-3'; $r.drawn = Copy-Deep (Row 'draw-drawn-1').drawn }
Try-Seen 'the other animal without its armor' 'the other animal, armors' { @((Row 'draw-drawn-3').others)[0].count = 0 }
Try-Seen 'a game that stops for the first armor' 'ms to make' { (Row 'draw-drawn-1').service.lastFit = 380 }
Try-Seen 'an armor made anew at every change' 'after the tenth' { (Row 'end').service.builds = 12 }
Try-Seen 'materials that pile up' 'Materials pile up' { (Row 'end').service.materials = 30 }
Try-Seen 'an armor nobody took off' 'at the end' { (Row 'end').service.parts = 1 }
Try-Seen 'rings that stay after leather is put on' 'the look it has' { (Row 'see-leather-4').drawn.style = 'Light/Rings' }
Write-Output "Barding, the end: $($script:passed) checks passed."
