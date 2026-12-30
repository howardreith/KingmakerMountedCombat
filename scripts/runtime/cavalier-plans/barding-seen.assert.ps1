param($Run)
# What the drawn armor costs (docs/missions/barding/SPRINT-08-COVERAGE.md): the same two suited animals with their armor drawn and not, three times in turn in one run, and ten changes of suit.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
. (Join-Path $PSScriptRoot '../BardingDrawnChecks.ps1')
. (Join-Path $PSScriptRoot '../BardingWindows.ps1')
$read = Read-Windows
Case 'three suits are bought, and two are worn through every window' {
    Traded (Bard 'buy-one') 40 $true; Traded (Bard 'buy-two') 40 $true; Traded (Bard 'buy-three') 400 $true
    foreach ($x in 'wear','wear-other') { $r = Bard $x; if ($null -ne $r.before.worn -or $null -eq $r.after.worn) { throw "$x put nothing on." } }
    foreach ($n in 1..3) {
        foreach ($how in 'plain','drawn') {
            $r = Bard "draw-$how-$n"; Same $KmcLeatherSuit $r.drawn.wears "draw-$how-$n, the suit"; $other = @($r.others | Where-Object { [string](Get-KmcPlanField $_ 'wears') -ceq $KmcLeatherSuit }); Same 1 $other.Count "draw-$how-$n, the other animal in a suit"
            if ($how -ceq 'plain') { None $r.drawn "draw-$how-$n"; Same 0 $r.service.parts "draw-$how-$n, armors in the whole game" } else { One $r.drawn 'Light/Leather' "draw-$how-$n"; One $other[0] 'Light/Leather' "draw-$how-$n, the other animal"; Same 2 $r.service.parts "draw-$how-$n, armors in the whole game" }
        }
    }
}
Case 'every window counted its frames and its memory' { Whole-Windows $read; Struck $read @(foreach ($n in 1..3) { "fight-plain-$n"; "fight-drawn-$n" }) }
Case 'standing, a page and a fight cost with the armor drawn what they cost without it' { Same-Cost $read 'plain' 'drawn' 'the armor drawn' }
Case 'the first armor of a kind is made quickly, once, and nothing piles up over ten changes' {
    # A tenth of a second is where one begins to see that a game stops.
    $first = (Bard 'draw-drawn-1').service; if ($first.lastFit -le 0) { throw 'No armor was made.' }
    foreach ($id in 'draw-drawn-1','see-chain-1','see-leather-1','end') { $s = (Bard $id).service; foreach ($f in 'lastFit','longest') { if ($s.$f -gt 100) { throw "${id}: $(if ($f -ceq 'lastFit') { 'an armor took' } else { 'one look at the animals took' }) $($s.$f) ms." } } }
    foreach ($n in 1..5) { One (Bard "see-chain-$n").drawn 'Light/Rings' "see-chain-$n"; One (Bard "see-leather-$n").drawn 'Light/Leather' "see-leather-$n"
        # From the moment the game's slot holds the other suit until the animal wears its armor, with the page still open: within a second, as the service looks twice in one.
        foreach ($id in "swap-chain-$n","swap-leather-$n") { $after = Get-KmcPlanField (Bard $id) 'drawnAfter'; if ($null -eq $after -or $after -gt 1) { throw "${id}: the armor came $(if ($null -eq $after) { 'not within three seconds' } else { "after $after s" })." } } }
    # Of the two animals: leather on both and rings on one, whatever the number of changes; an opening for the saddle may make one more of each.
    $last = (Bard 'end').service; $early = (Bard 'see-leather-1').service; None (Bard 'end').drawn 'the end'; foreach ($f in 'parts','renderers') { Same 0 $last.$f "$f in the whole game at the end" }; Same 0 $last.refusals 'armors refused'
    # Like against like: both animals in leather after the first change and after the tenth. A worn armor has one material beside the one its shape was made with, and nothing else has any.
    $late = (Bard 'see-leather-5').service; foreach ($s in $early, $late) { foreach ($f in 'parts','renderers') { Same 2 $s.$f "$f in the whole game with two suits on" }; Same ($s.fits + 2) $s.materials 'materials with two suits on' }; Same $last.fits $last.materials 'materials with no suit on'
    foreach ($f in 'builds','fits','meshes','pictures','textures') { Same $early.$f $last.$f "$f after the first change and after the tenth" }; Same $last.fits $last.builds 'armors made and kept'
    "    an armor is made in $($first.lastFit) ms, the longest look took $($last.longest) ms; $($last.builds) were made for $($last.attachments) times put on"
}
