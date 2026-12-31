param($Run)
# What the drawn armor costs in a fight (docs/missions/barding/SPRINT-08-COVERAGE.md): the same two suited animals with their armor drawn and not, three times in turn in one run.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
. (Join-Path $PSScriptRoot '../BardingDrawnChecks.ps1')
. (Join-Path $PSScriptRoot '../BardingWindows.ps1')
$read = Read-Windows
Case 'two suits are bought and worn through every fight' {
    Traded (Bard 'buy-one') 40 $true; Traded (Bard 'buy-two') 40 $true
    foreach ($x in 'wear','wear-other') { $r = Bard $x; if ($null -ne $r.before.worn -or $null -eq $r.after.worn) { throw "$x put nothing on." } }
    foreach ($n in 1..3) {
        foreach ($how in 'plain','drawn') {
            $r = Bard "draw-$how-$n"; Same $KmcLeatherSuit $r.drawn.wears "draw-$how-$n, the suit"; $other = @($r.others | Where-Object { [string](Get-KmcPlanField $_ 'wears') -ceq $KmcLeatherSuit }); Same 1 $other.Count "draw-$how-$n, the other animal in a suit"
            if ($how -ceq 'plain') { None $r.drawn "draw-$how-$n"; Same 0 $r.service.parts "draw-$how-$n, armors in the whole game" } else { One $r.drawn 'Light/Leather' "draw-$how-$n"; One $other[0] 'Light/Leather' "draw-$how-$n, the other animal"; Same 2 $r.service.parts "draw-$how-$n, armors in the whole game" }
        }
    }
}
Case 'every window counted its frames and its memory' { Whole-Windows $read; Struck $read @(foreach ($n in 1..3) { "fight-plain-$n"; "fight-drawn-$n" }) }
Case 'a fight costs with the armor drawn what it costs without it' { Same-Cost $read 'plain' 'drawn' 'the armor drawn' 'fight' }
Case 'nothing is left over when the suits come off' { $s = (Bard 'end').service; None (Bard 'end').drawn 'the end'; foreach ($f in 'parts','renderers') { Same 0 $s.$f "$f in the whole game at the end" }; Same 0 $s.refusals 'armors refused'; Same $s.fits $s.materials 'materials with no suit on' }
