# Windows of measured frames: shared by the plans barding-cost (Sprint 06) and barding-seen (Sprint 08). Needs $Run.
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Middle([double[]]$All, [double]$Share = 0.5) { $sorted = @($All | Sort-Object); return $sorted[[Math]::Min($sorted.Count - 1, [int][Math]::Floor($Share * $sorted.Count))] }
function Read-Windows {
    $read = @{}
    foreach ($step in @($Run.plan.steps | Where-Object { $_.do -ceq 'measure' })) {
        $r = Bard $step.id; if ($null -eq (Get-KmcPlanField $r 'ms') -or @($r.ms).Count -ne $step.frames) { throw "$($step.id) did not time its $($step.frames) frames." }
        $ms = [double[]]@($r.ms); $read[[string]$step.id] = @{ middle = Middle $ms; high = Middle $ms 0.95; longest = Middle $ms 1; kb = $(if ($r.counted) { $r.bytes / 1024 / $r.counted } else { -1 }); runs = [int]$r.collections; r = $r; step = $step; seconds = ($ms | Measure-Object -Sum).Sum / 1000 }
    }
    return $read
}
function Whole-Windows($Read) {
    foreach ($id in $Read.Keys) {
        $w = $Read[$id]; if ([double]($w.r.ms | Measure-Object -Minimum).Minimum -le 0) { throw "$id has a frame without a time." }
        if ($w.r.counted + $w.runs -lt 0.9 * $w.step.frames) { throw "$id counted the memory of only $($w.r.counted) frames." }
        if (($null -ne (Get-KmcPlanField $w.step 'page')) -ne ($w.r.visits -gt 5)) { throw "$id opened the page $($w.r.visits) times." }
    }
}
function Struck([string[]]$Fights) { foreach ($k in $Fights) { if (-not @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq $k }).Count) { throw "Nobody struck in $k." } } }
# Three windows of each kind one way and three the other, in turn. The numbers are printed for the report; only a difference that a player could notice fails.
function Same-Cost($Read, [string]$Without, [string]$With, [string]$What) {
    foreach ($kind in 'still','page','fight') {
        $line = @{}; foreach ($how in $Without, $With) { $all = @(1..3 | ForEach-Object { $Read["$kind-$how-$_"] }); $line[$how] = @{ middle = Middle @($all | ForEach-Object { $_.middle }); high = Middle @($all | ForEach-Object { $_.high }); longest = Middle @($all | ForEach-Object { $_.longest }) 1; kb = Middle @($all | ForEach-Object { $_.kb }); runs = ($all | ForEach-Object { $_.runs } | Measure-Object -Sum).Sum; seconds = ($all | ForEach-Object { $_.seconds } | Measure-Object -Sum).Sum } }
        foreach ($how in $Without, $With) { $x = $line[$how]; "    ${kind}, ${how}: middle frame $($x.middle.ToString('F2')) ms, 95 of 100 under $($x.high.ToString('F2')) ms, longest $($x.longest.ToString('F0')) ms, $($x.kb.ToString('F1')) KB a frame, $($x.runs) collections in $($x.seconds.ToString('F0')) s" }
        # A quarter and a millisecond more is what a player could begin to notice, and more than two windows of the same thing differ by.
        foreach ($f in 'middle','high') { if ($line[$With].$f -gt 1.25 * $line[$Without].$f + 1) { throw "${kind}: a frame takes $($line[$With].$f.ToString('F2')) ms with $What and $($line[$Without].$f.ToString('F2')) ms without ($f)." } }
        if ($line[$With].kb -gt 1.25 * $line[$Without].kb + 8) { throw "${kind}: a frame asks for $($line[$With].kb.ToString('F1')) KB with $What and $($line[$Without].kb.ToString('F1')) KB without." }
    }
}
