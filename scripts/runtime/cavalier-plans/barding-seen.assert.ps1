param($Run)
# What the drawn armor costs (docs/missions/barding/SPRINT-08-COVERAGE.md): the same two suited animals with their armor drawn and not, three times in turn in one run, standing and on the page. The fights are in barding-fought, the changes of suit in barding-swaps.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
. (Join-Path $PSScriptRoot '../BardingDrawnChecks.ps1')
. (Join-Path $PSScriptRoot '../BardingWindows.ps1')
$read = Read-Windows
Case 'two suits are bought and worn through every window' {
    Traded (Bard 'buy-one') 40 $true; Traded (Bard 'buy-two') 40 $true
    foreach ($x in 'wear','wear-other') { $r = Bard $x; if ($null -ne $r.before.worn -or $null -eq $r.after.worn) { throw "$x put nothing on." } }
    foreach ($n in 1..3) {
        foreach ($how in 'plain','drawn') {
            $r = Bard "draw-$how-$n"; Same $KmcLeatherSuit $r.drawn.wears "draw-$how-$n, the suit"; $other = @($r.others | Where-Object { [string](Get-KmcPlanField $_ 'wears') -ceq $KmcLeatherSuit }); Same 1 $other.Count "draw-$how-$n, the other animal in a suit"
            if ($how -ceq 'plain') { None $r.drawn "draw-$how-$n"; Same 0 $r.service.parts "draw-$how-$n, armors in the whole game" } else { One $r.drawn 'Light/Leather' "draw-$how-$n"; One $other[0] 'Light/Leather' "draw-$how-$n, the other animal"; Same 2 $r.service.parts "draw-$how-$n, armors in the whole game" }
        }
    }
}
Case 'every window counted its frames and its memory' { Whole-Windows $read }
Case 'standing and a page cost with the armor drawn what they cost without it' { Same-Cost $read 'plain' 'drawn' 'the armor drawn' 'still','page' }
Case 'a blow is struck, no look stops the game, and nothing is left over when the suits come off' {
    if (-not @(Get-KmcPlanEvents $Run 'strike' 'attack' @{ by = 'rider'; to = 't-foe' }).Count) { throw 'The rider did not strike, so the trace of this run says nothing.' }
    Never-Stops 'draw-drawn-1','draw-drawn-3','end'; $last = (Bard 'end').service; None (Bard 'end').drawn 'the end'; foreach ($f in 'parts','renderers') { Same 0 $last.$f "$f in the whole game at the end" }; Same 0 $last.refusals 'armors refused'
    Same $last.fits $last.materials 'materials with no suit on'; Same $last.fits $last.builds 'armors made and kept'
}
