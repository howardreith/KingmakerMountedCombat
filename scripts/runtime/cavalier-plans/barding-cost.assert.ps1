param($Run)
# What suited animals cost (docs/missions/barding/SPRINT-06-PLAYABLE.md): three windows with the suits and three without, in turn, in one run. The numbers are printed for the report; only a
# difference that a player could notice fails.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Middle([double[]]$All, [double]$Share = 0.5) { $sorted = @($All | Sort-Object); return $sorted[[Math]::Min($sorted.Count - 1, [int][Math]::Floor($Share * $sorted.Count))] }
$windows = @($Run.plan.steps | Where-Object { $_.do -ceq 'measure' }); $read = @{}
foreach ($step in $windows) {
    $r = Bard $step.id; if ($null -eq (Get-KmcPlanField $r 'ms') -or @($r.ms).Count -ne $step.frames) { throw "$($step.id) did not time its $($step.frames) frames." }
    $ms = [double[]]@($r.ms)
    # The inventory is asked for in every 90th frame and the animal chosen 30 later: the longest of the five frames after each is what the player waits for.
    $waits = @{ open = 0; turn = 30 }; foreach ($k in @($waits.Keys)) { $from = $waits[$k]; $waits[$k] = $(if ($null -ne (Get-KmcPlanField $step 'page')) { Middle ([double[]]@(for ($i = $from; $i + 5 -lt $ms.Count; $i += 90) { ($ms[($i + 1)..($i + 5)] | Measure-Object -Maximum).Maximum })) } else { 0 }) }
    $read[[string]$step.id] = @{ middle = Middle $ms; high = Middle $ms 0.95; longest = Middle $ms 1; stalls = @($ms | Where-Object { $_ -gt 100 }).Count; open = $waits.open; turn = $waits.turn; kb = $(if ($r.counted) { $r.bytes / 1024 / $r.counted } else { -1 }); runs = [int]$r.collections; r = $r; step = $step; seconds = ($ms | Measure-Object -Sum).Sum / 1000 }
}
Case 'two suits are bought, worn whenever they should be, and are there at the end' {
    Traded (Bard 'buy-one') 40 $true; Traded (Bard 'buy-two') 40 $true
    foreach ($k in '1','2','3','trip') {
        foreach ($x in "wear-$k", "wear-other-$k") { $r = Bard $x; if ($null -ne $r.before.worn -or $null -eq $r.after.worn) { throw "$x put nothing on." } }
        foreach ($x in "off-$k", "off-other-$k") { $r = Bard $x; if ($null -eq $r.before.worn -or $null -ne $r.after.worn) { throw "$x took nothing off." } }
    }
    Stand (Bard 'end').after.suits "${KmcLeatherSuit}x1,${KmcLeatherSuit}x1" 'the bags at the end'
    # Two animals, each the one its step names, and nothing else changes in all that time.
    if ([string]$Run.units.riderMount.id -ceq [string]$Run.units.ownerMount.id) { throw 'The two animals are one.' }; Accounted $Run
}
Case 'every window counted its frames and its memory' {
    foreach ($id in $read.Keys) {
        $w = $read[$id]; if ([double]($w.r.ms | Measure-Object -Minimum).Minimum -le 0) { throw "$id has a frame without a time." }
        if ($w.r.counted -lt 0.5 * $w.step.frames) { throw "$id counted the memory of only $($w.r.counted) frames." }
        if (($null -ne (Get-KmcPlanField $w.step 'page')) -ne ($w.r.visits -gt 5)) { throw "$id opened the page $($w.r.visits) times." }
        Same (@(1..$w.r.visits | Where-Object { $w.r.visits } | ForEach-Object { [string]$Run.units.riderMount.id }) -join ',') (@($w.r.pages) -join ',') "$id, whose page was shown"
    }
    foreach ($k in 'bare-1','bare-2','bare-3','worn-1','worn-2','worn-3') { $r = $read["fight-$k"].r; if (@($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq "fight-$k" -and $_.f -gt $r.from -and $_.f -le $r.to }).Count -lt 2) { throw "Fewer than two blows in the measured frames of fight-$k." } }
}
Case 'standing, a page and a fight cost with the suits what they cost without them' {
    foreach ($what in 'still','page','fight') {
        $line = @{}; foreach ($how in 'bare','worn') { $all = @(1..3 | ForEach-Object { $read["$what-$how-$_"] }); $line[$how] = @{ middle = Middle @($all | ForEach-Object { $_.middle }); high = Middle @($all | ForEach-Object { $_.high }); longest = Middle @($all | ForEach-Object { $_.longest }) 1; kb = Middle @($all | ForEach-Object { $_.kb }); runs = ($all | ForEach-Object { $_.runs } | Measure-Object -Sum).Sum; seconds = ($all | ForEach-Object { $_.seconds } | Measure-Object -Sum).Sum; stalls = ($all | ForEach-Object { $_.stalls } | Measure-Object -Sum).Sum; open = Middle @($all | ForEach-Object { $_.open }); turn = Middle @($all | ForEach-Object { $_.turn }) } }
        foreach ($how in 'bare','worn') { $x = $line[$how]; "    ${what}, ${how}: middle frame $($x.middle.ToString('F2')) ms, 95 of 100 under $($x.high.ToString('F2')) ms, longest $($x.longest.ToString('F0')) ms, the heap grows $($x.kb.ToString('F1')) KB a frame, $($x.runs) collections in $($x.seconds.ToString('F0')) s, $($x.stalls) frames over 100 ms$(if ($what -ceq 'page') { ", $($x.open.ToString('F0')) ms to open it and $($x.turn.ToString('F0')) ms to turn to the animal" })" }
        # A quarter and a millisecond more is what a player could begin to notice, and more than two windows of the same thing differ by.
        foreach ($f in 'middle','high') { if ($line.worn.$f -gt 1.25 * $line.bare.$f + 1) { throw "${what}: a frame takes $($line.worn.$f.ToString('F2')) ms with the suits and $($line.bare.$f.ToString('F2')) ms without ($f)." } }
        if ($line.worn.kb -gt 1.25 * $line.bare.kb + 8) { throw "${what}: a frame asks for $($line.worn.kb.ToString('F1')) KB with the suits and $($line.bare.kb.ToString('F1')) KB without." }
        # Rare long frames show neither in the middle nor in 95 of 100: they are counted, and the wait for the page is compared by itself.
        if ($line.worn.stalls -gt 2 * $line.bare.stalls + 3) { throw "${what}: $($line.worn.stalls) frames over 100 ms with the suits and $($line.bare.stalls) without." }
        foreach ($f in 'open','turn') { if ($line.worn.$f -gt 1.25 * $line.bare.$f + 10) { throw "${what}: the player waits $($line.worn.$f.ToString('F0')) ms with the suits and $($line.bare.$f.ToString('F0')) ms without ($f)." } }
    }
}
Case 'the journeys are timed' {
    foreach ($k in 'warm','bare','worn') { $t = @(foreach ($way in 'village','home') { [double](Bard "$way-$k").seconds }); if (@($t | Where-Object { $_ -le 0 }).Count) { throw "The journey $k took no time." }; "    ${k}: to the capital $($t[0].ToString('F1')) s, home $($t[1].ToString('F1')) s" }
}
