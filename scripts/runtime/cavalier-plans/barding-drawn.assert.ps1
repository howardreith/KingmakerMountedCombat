param($Run)
# The armor as it is drawn (BardingAppearanceService.cs), by the game's own objects. What it looks like is for eyes: the pictures are kept with the run.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
. (Join-Path $PSScriptRoot '../BardingDrawnChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Drawn([string]$Id) { $r = Bard $Id; if ($null -eq (Get-KmcPlanField $r 'drawn')) { throw "$Id does not say what is drawn." }; return $r.drawn }
# Which animals, by the plan's own list of units, and the suits, written here apart from the product.
$mine = [string]$Run.units.riderMount.id; $other = [string]$Run.units.secondMount.id; $horse = '4016c7db400ab721ff125aef9e65e202'; $dog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431'
$suit = @{ Leather = '14a227093a21b7f73c8b5fe05329c937'; Mail = '290dad4a3d51c1b1b7a1226f6fccf2ad'; Plate = '9ed54d2df18439da00c29efdca719e9a' }; $magic = '140991e7f20188d0db5b06a721749c8d'
$looks = [ordered]@{ 'draw-leather' = 'Light/Leather'; 'draw-breastplate' = 'Medium/Mail'; 'draw-plate' = 'Heavy/Plate'; 'draw-magic' = 'Medium/Mail'; 'draw-leather-again' = 'Light/Leather'; 'draw-breastplate-again' = 'Medium/Mail'; 'draw-plate-again' = 'Heavy/Plate'
    'draw-ridden' = 'Heavy/Plate'; 'draw-ridden-on' = 'Heavy/Plate'; 'show' = 'Heavy/Plate'; 'readable' = 'Heavy/Plate'; 'apart-ridden' = 'Heavy/Plate'; 'apart' = 'Heavy/Plate'; 'again' = 'Heavy/Plate'; 'figure' = 'Heavy/Plate'; 'draw-back' = 'Heavy/Plate'; 'draw-grown' = 'Heavy/Plate' }
$none = @('bare','hide','unreadable','misfit','misfit-over','stop','draw-off')
Case 'one suit shows one armor, in the look of its class, and magic changes nothing' {
    foreach ($k in $looks.Keys) { $d = Drawn $k; Whom $d $Run.units.riderMount $horse $(if ($k -ceq 'draw-magic') { $magic } else { $suit[$looks[$k].Split('/')[1]] }) $k; One $d $looks[$k] $k; Lies (Bard $k) $k }
    $seen = @{}; foreach ($k in 'draw-leather','draw-breastplate','draw-plate') { $d = Drawn $k; foreach ($f in 'mesh','material','picture','points') { if ($seen.ContainsKey("$f$($d.$f)")) { throw "$k has the $f of $($seen["$f$($d.$f)"])." }; $seen["$f$($d.$f)"] = $k } }
    # The game gives every part of a view a copy of its material, so the material itself is another one each time.
    foreach ($f in 'mesh','shader') { Same (Drawn 'draw-breastplate').$f (Drawn 'draw-magic').$f "the magic breastplate, its $f" }
    foreach ($p in @(@('wear-leather','14a227093a21b7f73c8b5fe05329c937'), @('wear-breastplate','290dad4a3d51c1b1b7a1226f6fccf2ad'), @('wear-plate','9ed54d2df18439da00c29efdca719e9a'), @('wear-magic','140991e7f20188d0db5b06a721749c8d'))) { Same $p[1] ([string](Worn (Bard $p[0]).after 'item') -split ':')[-1] "$($p[0]), the suit" }
}
Case 'worn a second time, no new armor is made and nothing piles up' {
    foreach ($k in 'leather','breastplate','plate') { foreach ($f in 'mesh','shader','points') { Same (Drawn "draw-$k").$f (Drawn "draw-$k-again").$f "$k worn again, its $f" } }
    $first = (Bard 'draw-plate').service; $again = (Bard 'draw-plate-again').service
    foreach ($f in 'builds','fits','pictures','meshes','materials','textures','parts','renderers') { Same $first.$f $again.$f "all suits worn again, $f" }
    # Two animals wear armor then; a part that is thrown away is gone by the next look. As many shapes as were ever seen: two for the leather of the two animals, one for mail and one for plate.
    $shapes = @(@(@($looks.Keys) + 'other' | ForEach-Object { [string](Drawn $_).mesh }) | Sort-Object -Unique).Count; Same 4 $shapes 'shapes that were seen'
    foreach ($k in $looks.Keys) { Same 2 (Bard $k).service.parts "$k, armors in the whole game"; Same 2 (Bard $k).service.renderers "$k, drawn armors without a mark counted too" }
    foreach ($k in @($looks.Keys | Where-Object { [Array]::IndexOf(@($looks.Keys), $_) -ge [Array]::IndexOf(@($looks.Keys), 'draw-magic') })) { Kept-Small $k (Bard $k).service 2 $shapes 3 $(if ($k -cin 'draw-back','draw-grown') { 1 } else { 0 }) }
    $last = (Bard 'draw-nobody').service; Kept-Small 'draw-nobody' $last 0 $shapes 3 1
    "    one armor took $($first.lastFit) ms of the game's own time to make, the longest look at the animals $($last.longest) ms; $($last.builds) made, $($last.attachments) put on"
}
Case 'armor first made for a bleeding Horse is clean on a healthy one' {
    # The game may be told to show no blood. Then this says so, and only that the kept material is clean is known.
    $b = (Drawn 'draw-leather').blood; Same 1 (Get-KmcPlanRow $Run 'wound').result.after 'the wounded Horse, hit points'
    foreach ($k in @($looks.Keys) + $none + 'other') { $d = Drawn $k; Same 0 (Bard $k).service.stained "$k, kept materials with blood on them"; if ($k -cnotin $none -and $k -cne 'draw-leather') { Same 'False/False' "$($d.blood.coat)/$($d.blood.armor)" "$k, blood on the coat and the armor" } }
    Same ([string]$b.coat) ([string]$b.armor) 'the bleeding Horse, its coat and its armor'; "    $(if ($b.coat) { 'the wounded Horse and its leather bled, and the same leather is clean after it' } else { 'this game shows no blood at all: only the kept materials were looked at' })"
}
Case 'the armor hangs on the Horse''s own bones and is never taken for its coat' {
    $bare = Drawn 'bare'; None $bare 'the bare Horse'
    foreach ($k in @($looks.Keys) + $none) { $d = Drawn $k; if ($d.view -eq $bare.view) { foreach ($f in 'name','points','mesh','material') { Same $bare.coat.$f $d.coat.$f "$k, the coat's $f" } } else { Same $bare.coat.points $d.coat.points "$k, the coat's points" } }
}
Case 'the rider sits as before, and the armor stays out of the rider' {
    $without = (Bard 'hide').seat; Sits (Bard 'draw-ridden-on').seat $without 'draw-ridden-on'; Sits (Bard 'show').seat $without 'show'; Same-Seat (Bard 'seat') (Bard 'seat-hidden') 'the seat on the Horse'; Moves 'draw-ridden-on' @('moves') 'the ride'
    foreach ($k in 'draw-ridden','draw-ridden-on','show') { Apart (Bard $k) $k }
}
Case 'switched off, unreadable or in another shape, the suit works and the Horse is drawn as it was' {
    foreach ($k in $none) { None (Drawn $k) $k; Whom (Drawn $k) $Run.units.riderMount $horse $(if ($k -cin 'bare','draw-off') { '' } else { $suit.Plate }) $k }
    foreach ($k in 'hide','unreadable','misfit','misfit-over') { $r = Bard $k; Same (Numbers (Bard 'draw-ridden-on').after) (Numbers $r.after) "$k, everything the suit gives"; Same (Worn (Bard 'wear-plate-again').after 'id') (Worn $r.after 'id') "$k, the suit"; Same (Drawn 'draw-ridden-on').saddle.own (Drawn $k).saddle.own "$k, the saddle" }
    $shape = Get-KmcPlanField (Bard 'shape').during 'drawn'; Same $true $shape.shaped 'its other shape'; Same $mine $shape.unit 'its other shape, the animal'; Same 0 $shape.count 'armors on its other shape'
    $big = Get-KmcPlanField (Bard 'grow').during 'drawn'; One $big 'Heavy/Plate' 'the grown Horse'; Whom $big $Run.units.riderMount $horse $suit.Plate 'the grown Horse'; Same 'Huge/Large' "$($big.size)/$((Drawn 'draw-grown').size)" 'its size, grown and after'
}
Case 'a skeleton that does not fit costs one animal its armor, until it has a new figure' {
    # Refused once, for that figure alone: the fault is over at the next look and still nothing is tried again; the figure the game makes after another shape gets its armor.
    foreach ($k in 'misfit','misfit-over') { Same 1 (Bard $k).service.refusals "$k, armors refused"; foreach ($f in 'parts','renderers') { Same 1 (Bard $k).service.$f "$k, $f in the whole game" }
        $o = @((Bard $k).others | Where-Object { [string]$_.unit -ceq $other }); Same 1 $o.Count "$k, the Riding Dog"; One $o[0] 'Light/Leather' "the Riding Dog at $k"; Same (Drawn 'other').mesh $o[0].mesh "the Riding Dog at $k, its mesh"; Same (Drawn 'figure').view (Drawn $k).view "$k, the figure of the Horse" }
    Same 0 (Bard 'figure').service.refusals 'armors refused before'; if ((Drawn 'draw-back').view -eq (Drawn 'misfit').view) { throw 'The Horse kept the figure that did not fit.' }; Same (Drawn 'figure').mesh (Drawn 'draw-back').mesh 'the armor on the new figure'
}
Case 'the rider stays their own in the saddle and after the ride, and the mod switched off takes the armor along at once' {
    # The armor was changed four times under the rider. The animal is hidden alone, first with its rider in the saddle, then on foot, and makes its lists anew while nobody sees it: the rider stays in sight, and can be clicked.
    foreach ($k in 'apart-ridden','apart') {
        $r = (Bard $k).apart; Same ($k -ceq 'apart-ridden') $r.mounted "$k, riding"; if ($r.before.riderShown -lt 1 -or $r.before.riderClicks -lt 1 -or $r.before.animalShown -lt 2) { throw "$k`: nobody was in sight before." }
        foreach ($f in 'riderShown','riderClicks') { foreach ($t in 'hidden','listed','after') { Same $r.before.$f $r.$t.$f "$k, $f, $t" } }; Same 0 $r.theirs "$k, the rider's parts in the Horse's lists"
        foreach ($t in 'hidden','listed') { Same '0/False' "$($r.$t.animalShown)/$($r.$t.armorShown)" "$k, the hidden Horse and its armor" }; if ($r.after.animalShown -lt $r.before.animalShown -or $r.after.armorShown -ne $true) { throw "$k`: the Horse did not come back whole." }
    }
    # Without another look of the service: with the mod switched off there is none.
    Same 0 (Bard 'stop').atOnce 'armors on the Horse right after switching off'; foreach ($f in 'parts','renderers') { Same 0 (Bard 'stop').service.$f "switched off, $f in the whole game" }
}
Case 'the figure on the equipment page wears what the Horse wears' {
    $f = (Bard 'figure').figure; Same 'False' ([string]$f.closed.there) 'the closed page'
    foreach ($k in 'open','without','with') { $x = $f.$k; Same "True/$mine" "$($x.there)/$($x.of)" "$k, the figure"; $n = $(if ($k -ceq 'without') { 0 } else { 1 }); Same "$n/$n" "$($x.count)/$($x.animal)" "$k, armors on the figure and on the Horse"; if ($n) { foreach ($q in 'same','seen','bones','ownMaterial') { Same $true $x.$q "$k, $q" } } }
}
Case 'a second animal keeps its own look' {
    $d = Drawn 'other'; Whom $d $Run.units.secondMount $dog $suit.Leather 'the Riding Dog'; One $d 'Light/Leather' 'the Riding Dog'; Lies (Bard 'other') 'the Riding Dog'; if ($other -ceq $mine) { throw 'There is one animal only.' }
    foreach ($k in @($looks.Keys | Where-Object { $_ -cne 'other' })) { $o = @((Bard $k).others | Where-Object { [string]$_.unit -ceq $other }); Same 1 $o.Count "$k, the Riding Dog"; One $o[0] 'Light/Leather' "the Riding Dog at $k"; Same $d.mesh $o[0].mesh "the Riding Dog at $k, its mesh"
        # Two animals never share one material, so nothing the game does to the one colors the other.
        if ($o[0].material -eq (Drawn $k).material) { throw "$k`: the Horse and the Riding Dog share one material." } }
    One (Drawn 'other-still') 'Light/Leather' 'the Riding Dog at the end'; Same $d.saddle.tack (Drawn 'other-still').saddle.tack 'the Riding Dog''s own tack'
    if ($d.mesh -eq (Drawn 'draw-leather').mesh) { throw 'The Horse and the Riding Dog share one armor.' }
}
Case 'taken off, nothing is left' {
    None (Drawn 'draw-off') 'the Horse without its suit'; None (Drawn 'draw-nobody') 'the Riding Dog without its suit'; Whom (Drawn 'draw-nobody') $Run.units.secondMount $dog '' 'the Riding Dog without its suit'; Same 0 (Bard 'draw-nobody').service.parts 'armors in the whole game'
    foreach ($k in 'bare','other','draw-leather','draw-breastplate','draw-plate','draw-ridden') { Four $k }
}
