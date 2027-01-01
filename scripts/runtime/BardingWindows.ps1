# Windows of measured frames: shared by the plans barding-cost (Sprint 06) and barding-seen, barding-swaps, barding-fought (Sprint 08) and barding-crowded (review R2). Needs $Run.
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Middle([double[]]$All, [double]$Share = 0.5) { $sorted = @($All | Sort-Object); return $sorted[[Math]::Min($sorted.Count - 1, [int][Math]::Floor($Share * $sorted.Count))] }
function Read-Windows {
    $read = @{}
    foreach ($step in @($Run.plan.steps | Where-Object { $_.do -ceq 'measure' })) {
        $r = Bard $step.id; if ($null -eq (Get-KmcPlanField $r 'ms') -or @($r.ms).Count -ne $step.frames) { throw "$($step.id) did not time its $($step.frames) frames." }
        $ms = [double[]]@($r.ms)
        # The inventory is asked for in every 90th frame and the animal chosen 30 later: the longest of the five frames after each is what the player waits for.
        $waits = @{ open = 0; turn = 30 }; foreach ($k in @($waits.Keys)) { $from = $waits[$k]; $waits[$k] = $(if ($null -ne (Get-KmcPlanField $step 'page')) { Middle ([double[]]@(for ($i = $from; $i + 5 -lt $ms.Count; $i += 90) { ($ms[($i + 1)..($i + 5)] | Measure-Object -Maximum).Maximum })) } else { 0 }) }
        $read[[string]$step.id] = @{ middle = Middle $ms; high = Middle $ms 0.95; longest = Middle $ms 1; stalls = @($ms | Where-Object { $_ -gt 100 }).Count; open = $waits.open; turn = $waits.turn; kb = $(if ($r.counted) { $r.bytes / 1024 / $r.counted } else { -1 }); runs = [int]$r.collections; r = $r; step = $step; mean = ($ms | Measure-Object -Average).Average; seconds = ($ms | Measure-Object -Sum).Sum / 1000 }
    }
    return $read
}
function Whole-Windows($Read) {
    foreach ($id in $Read.Keys) {
        $w = $Read[$id]; if ([double]($w.r.ms | Measure-Object -Minimum).Minimum -le 0) { throw "$id has a frame without a time." }
        if ($w.r.counted -lt 0.5 * $w.step.frames) { throw "$id counted the memory of only $($w.r.counted) frames." }
        if (($null -ne (Get-KmcPlanField $w.step 'page')) -ne ($w.r.visits -gt 5)) { throw "$id opened the page $($w.r.visits) times." }
        Same (@(1..$w.r.visits | Where-Object { $w.r.visits } | ForEach-Object { [string]$Run.units.riderMount.id }) -join ',') (@($w.r.pages) -join ',') "$id, whose page was shown"
    }
}
function Struck($Read, [string[]]$Fights) { foreach ($k in $Fights) { $r = $Read[$k].r; if (@($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq $k -and $_.f -gt $r.from -and $_.f -le $r.to }).Count -lt 2) { throw "Fewer than two blows in the measured frames of $k." } } }
# A tenth of a second is where one begins to see that a game stops: no armor made and no look at the animals may take that long. The longest look counts from the start of the game, whatever went on.
function Never-Stops([string[]]$Ids) { foreach ($id in $Ids) { $s = (Bard $id).service; foreach ($f in 'lastFit','longest') { if ($s.$f -gt 100) { throw "${id}: $(if ($f -ceq 'lastFit') { 'an armor took' } else { 'one look at the animals took' }) $($s.$f) ms." } } } }
# Three windows of each kind one way and three the other, in turn. The numbers are printed for the report; only a difference that a player could notice fails.
function Same-Cost($Read, [string]$Without, [string]$With, [string]$What, [string[]]$Kinds = @('still','page','fight')) {
    foreach ($kind in $Kinds) {
        $line = @{}; foreach ($how in $Without, $With) { $all = @(1..3 | ForEach-Object { $Read["$kind-$how-$_"] }); $line[$how] = @{ mean = Middle @($all | ForEach-Object { $_.mean }); middle = Middle @($all | ForEach-Object { $_.middle }); high = Middle @($all | ForEach-Object { $_.high }); longest = Middle @($all | ForEach-Object { $_.longest }) 1; kb = Middle @($all | ForEach-Object { $_.kb }); runs = ($all | ForEach-Object { $_.runs } | Measure-Object -Sum).Sum; seconds = ($all | ForEach-Object { $_.seconds } | Measure-Object -Sum).Sum; stalls = ($all | ForEach-Object { $_.stalls } | Measure-Object -Sum).Sum; open = Middle @($all | ForEach-Object { $_.open }); turn = Middle @($all | ForEach-Object { $_.turn }) } }
        foreach ($how in $Without, $With) { $x = $line[$how]; "    ${kind}, ${how}: a frame takes $($x.mean.ToString('F2')) ms on average, the middle one $($x.middle.ToString('F2')) ms, 95 of 100 under $($x.high.ToString('F2')) ms, longest $($x.longest.ToString('F0')) ms, the heap grows $($x.kb.ToString('F1')) KB a frame, $($x.runs) collections in $($x.seconds.ToString('F0')) s, $($x.stalls) frames over 100 ms$(if ($kind -ceq 'page') { ", $($x.open.ToString('F0')) ms to open it and $($x.turn.ToString('F0')) ms to turn to the animal" })" }
        # A quarter and a millisecond more is what a player could begin to notice, and more than two windows of the same thing differ by.
        foreach ($f in 'middle','high') { if ($line[$With].$f -gt 1.25 * $line[$Without].$f + 1) { throw "${kind}: a frame takes $($line[$With].$f.ToString('F2')) ms with $What and $($line[$Without].$f.ToString('F2')) ms without ($f)." } }
        # With suits and without, nearly two megabytes are asked for in every frame of these windows, and one window differs from the next by a few in a hundred: a smaller difference cannot be seen here.
        if ($line[$With].kb -gt 1.1 * $line[$Without].kb + 8) { throw "${kind}: a frame asks for $($line[$With].kb.ToString('F1')) KB with $What and $($line[$Without].kb.ToString('F1')) KB without." }
        # Rare long frames show neither in the middle nor in 95 of 100: they are counted, and the wait for the page is compared by itself.
        if ($line[$With].stalls -gt 2 * $line[$Without].stalls + 3) { throw "${kind}: $($line[$With].stalls) frames over 100 ms with $What and $($line[$Without].stalls) without." }
        foreach ($f in 'open','turn') { if ($line[$With].$f -gt 1.25 * $line[$Without].$f + 10) { throw "${kind}: the player waits $($line[$With].$f.ToString('F0')) ms with $What and $($line[$Without].$f.ToString('F0')) ms without ($f)." } }
        # A few long frames make the same fight longer and show in no middle: the time of all frames together, of the middle one of the three windows, where the same thing differs by five in a hundred.
        if ($line[$With].mean -gt 1.1 * $line[$Without].mean + 0.5) { throw "${kind}: all frames together take $($line[$With].mean.ToString('F2')) ms each with $What and $($line[$Without].mean.ToString('F2')) ms without." }
    }
}
