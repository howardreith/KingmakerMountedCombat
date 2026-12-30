param($Run)
# What suited animals cost (docs/missions/barding/SPRINT-06-PLAYABLE.md): three windows with the suits and three without, in turn, in one run. The numbers are printed for the report; only a
# difference that a player could notice fails.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Middle([double[]]$All, [double]$Share = 0.5) { $sorted = @($All | Sort-Object); return $sorted[[Math]::Min($sorted.Count - 1, [int][Math]::Floor($Share * $sorted.Count))] }
$windows = @($Run.plan.steps | Where-Object { $_.do -ceq 'measure' }); $read = @{}
foreach ($step in $windows) {
    $r = Bard $step.id; if ($null -eq (Get-KmcPlanField $r 'ms') -or @($r.ms).Count -ne $step.frames) { throw "$($step.id) did not time its $($step.frames) frames." }
    $ms = [double[]]@($r.ms); $read[[string]$step.id] = @{ middle = Middle $ms; high = Middle $ms 0.95; longest = Middle $ms 1; kb = $(if ($r.counted) { $r.bytes / 1024 / $r.counted } else { -1 }); runs = [int]$r.collections; r = $r; step = $step; seconds = ($ms | Measure-Object -Sum).Sum / 1000 }
}
Case 'two suits are bought, worn whenever they should be, and are there at the end' {
    Traded (Bard 'buy-one') 40 $true; Traded (Bard 'buy-two') 40 $true
    foreach ($k in '1','2','3','trip') {
        foreach ($x in "wear-$k", "wear-other-$k") { $r = Bard $x; if ($null -ne $r.before.worn -or $null -eq $r.after.worn) { throw "$x put nothing on." } }
        foreach ($x in "off-$k", "off-other-$k") { $r = Bard $x; if ($null -eq $r.before.worn -or $null -ne $r.after.worn) { throw "$x took nothing off." } }
    }
    Stand (Bard 'end').after.suits "${KmcLeatherSuit}x1,${KmcLeatherSuit}x1" 'the bags at the end'
}
Case 'every window counted its frames and its memory' {
    foreach ($id in $read.Keys) {
        $w = $read[$id]; if ([double]($w.r.ms | Measure-Object -Minimum).Minimum -le 0) { throw "$id has a frame without a time." }
        if ($w.r.counted + $w.runs -lt 0.9 * $w.step.frames) { throw "$id counted the memory of only $($w.r.counted) frames." }
        if (($null -ne (Get-KmcPlanField $w.step 'page')) -ne ($w.r.visits -gt 5)) { throw "$id opened the page $($w.r.visits) times." }
    }
    foreach ($k in 'bare-1','bare-2','bare-3','worn-1','worn-2','worn-3') { if (-not @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq "fight-$k" }).Count) { throw "Nobody struck in fight-$k." } }
}
Case 'standing, a page and a fight cost with the suits what they cost without them' {
    foreach ($what in 'still','page','fight') {
        $line = @{}; foreach ($how in 'bare','worn') { $all = @(1..3 | ForEach-Object { $read["$what-$how-$_"] }); $line[$how] = @{ middle = Middle @($all | ForEach-Object { $_.middle }); high = Middle @($all | ForEach-Object { $_.high }); longest = Middle @($all | ForEach-Object { $_.longest }) 1; kb = Middle @($all | ForEach-Object { $_.kb }); runs = ($all | ForEach-Object { $_.runs } | Measure-Object -Sum).Sum; seconds = ($all | ForEach-Object { $_.seconds } | Measure-Object -Sum).Sum } }
        foreach ($how in 'bare','worn') { $x = $line[$how]; "    ${what}, ${how}: middle frame $($x.middle.ToString('F2')) ms, 95 of 100 under $($x.high.ToString('F2')) ms, longest $($x.longest.ToString('F0')) ms, $($x.kb.ToString('F1')) KB a frame, $($x.runs) collections in $($x.seconds.ToString('F0')) s" }
        # A quarter and a millisecond more is what a player could begin to notice, and more than two windows of the same thing differ by.
        foreach ($f in 'middle','high') { if ($line.worn.$f -gt 1.25 * $line.bare.$f + 1) { throw "${what}: a frame takes $($line.worn.$f.ToString('F2')) ms with the suits and $($line.bare.$f.ToString('F2')) ms without ($f)." } }
        if ($line.worn.kb -gt 1.25 * $line.bare.kb + 8) { throw "${what}: a frame asks for $($line.worn.kb.ToString('F1')) KB with the suits and $($line.bare.kb.ToString('F1')) KB without." }
    }
}
Case 'the journeys are timed' {
    foreach ($k in 'warm','bare','worn') { $t = @(foreach ($way in 'village','home') { [double](Bard "$way-$k").seconds }); if (@($t | Where-Object { $_ -le 0 }).Count) { throw "The journey $k took no time." }; "    ${k}: to the capital $($t[0].ToString('F1')) s, home $($t[1].ToString('F1')) s" }
}
