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
            # The frames say nothing of what was drawn in them: so both animals are asked in the saddle, before the first enemy comes and when the last one is gone, and nothing was put on or made in between: armor that was lost in the fight and came back would be counted.
            $seen = @(foreach ($at in "ridden-$how-$n","fought-$how-$n") {
                $x = Bard $at; $o = @($x.others | Where-Object { [string](Get-KmcPlanField $_ 'wears') -ceq $KmcLeatherSuit }); Same $KmcLeatherSuit $x.drawn.wears "$at, the suit"; Same 1 $o.Count "$at, the other animal in a suit"
                if ($how -ceq 'plain') { None $x.drawn $at; Same 0 $x.service.parts "$at, armors in the whole game" } else { One $x.drawn 'Light/Leather' $at; One $o[0] 'Light/Leather' "$at, the other animal"; Same 2 $x.service.parts "$at, armors in the whole game" }; $x })
            foreach ($f in 'attachments','builds') { Same $seen[0].service.$f $seen[1].service.$f "fight-$how-$n, $f before and after it" }
        }
    }
}
Case 'every window counted its frames and its memory' { Whole-Windows $read; Struck $read @(foreach ($n in 1..3) { "fight-plain-$n"; "fight-drawn-$n" }) }
Case 'a fight costs with the armor drawn what it costs without it' { Same-Cost $read 'plain' 'drawn' 'the armor drawn' 'fight' }
Case 'no look stops the fight, and nothing is left over when the suits come off' { Never-Stops 'draw-drawn-1','fought-drawn-1','fought-drawn-2','fought-drawn-3','end'; $s = (Bard 'end').service; None (Bard 'end').drawn 'the end'; foreach ($f in 'parts','renderers') { Same 0 $s.$f "$f in the whole game at the end" }; Same 0 $s.refusals 'armors refused'; Same $s.fits $s.materials 'materials with no suit on'; Same $s.fits $s.builds 'armors made and kept' }
