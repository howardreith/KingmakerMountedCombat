param($Run)
# The armor as it is drawn (BardingAppearanceService.cs), by the game's own objects. What it looks like is for eyes: the pictures are kept with the run.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
. (Join-Path $PSScriptRoot '../BardingDrawnChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Drawn([string]$Id) { $r = Bard $Id; if ($null -eq (Get-KmcPlanField $r 'drawn')) { throw "$Id does not say what is drawn." }; return $r.drawn }
$other = [string](Drawn 'other').unit; $mine = [string](Drawn 'bare').unit
$looks = [ordered]@{ 'draw-leather' = 'Light/Leather'; 'draw-breastplate' = 'Medium/Mail'; 'draw-plate' = 'Heavy/Plate'; 'draw-magic' = 'Medium/Mail'; 'draw-leather-again' = 'Light/Leather'; 'draw-breastplate-again' = 'Medium/Mail'; 'draw-plate-again' = 'Heavy/Plate'
    'draw-ridden' = 'Heavy/Plate'; 'draw-ridden-on' = 'Heavy/Plate'; 'show' = 'Heavy/Plate'; 'readable' = 'Heavy/Plate'; 'draw-back' = 'Heavy/Plate'; 'draw-grown' = 'Heavy/Plate' }
$none = @('bare','hide','unreadable','draw-off')
Case 'one suit shows one armor, in the look of its class, and magic changes nothing' {
    foreach ($k in $looks.Keys) { $d = Drawn $k; Same $mine $d.unit "$k, the animal"; One $d $looks[$k] $k }
    $seen = @{}; foreach ($k in 'draw-leather','draw-breastplate','draw-plate') { $d = Drawn $k; foreach ($f in 'mesh','material','picture','points') { if ($seen.ContainsKey("$f$($d.$f)")) { throw "$k has the $f of $($seen["$f$($d.$f)"])." }; $seen["$f$($d.$f)"] = $k } }
    # The game gives every part of a view a copy of its material, so the material itself is another one each time.
    foreach ($f in 'mesh','shader') { Same (Drawn 'draw-breastplate').$f (Drawn 'draw-magic').$f "the magic breastplate, its $f" }
    foreach ($p in @(@('wear-leather','14a227093a21b7f73c8b5fe05329c937'), @('wear-breastplate','290dad4a3d51c1b1b7a1226f6fccf2ad'), @('wear-plate','9ed54d2df18439da00c29efdca719e9a'), @('wear-magic','140991e7f20188d0db5b06a721749c8d'))) { Same $p[1] ([string](Worn (Bard $p[0]).after 'item') -split ':')[-1] "$($p[0]), the suit" }
}
Case 'worn a second time, no new armor is made and nothing piles up' {
    foreach ($k in 'leather','breastplate','plate') { foreach ($f in 'mesh','shader','points') { Same (Drawn "draw-$k").$f (Drawn "draw-$k-again").$f "$k worn again, its $f" } }
    $first = (Bard 'draw-plate').service; $again = (Bard 'draw-plate-again').service
    foreach ($f in 'builds','fits','pictures','meshes','materials','textures','parts') { Same $first.$f $again.$f "all suits worn again, $f" }
    # Two animals wear armor then; a part that is thrown away is gone by the next look.
    foreach ($k in $looks.Keys) { Same 2 (Bard $k).service.parts "$k, armors in the whole game" }
    Same 0 (Bard 'draw-plate-again').service.refusals 'armors refused'; $last = (Bard 'draw-nobody').service
    # The other opening for the saddle, for a ride, is one more fit; a change of size or shape none.
    if ($last.builds -gt $first.builds + 3) { throw "$($last.builds - $first.builds) armors were made after every suit had been worn." }; Same $first.pictures $last.pictures 'surfaces at the end'
    "    one armor took $($first.lastFit) ms to make; $($last.builds) made, $($last.attachments) put on"
}
Case 'the armor hangs on the Horse''s own bones and is never taken for its coat' {
    $bare = Drawn 'bare'; None $bare 'the bare Horse'
    foreach ($k in @($looks.Keys) + $none) { $d = Drawn $k; if ($d.view -eq $bare.view) { foreach ($f in 'name','points','mesh','material') { Same $bare.coat.$f $d.coat.$f "$k, the coat's $f" } } else { Same $bare.coat.points $d.coat.points "$k, the coat's points" } }
}
Case 'the rider sits as before, and the armor stays out of the rider' {
    $without = (Bard 'hide').seat; Sits (Bard 'draw-ridden-on').seat $without 'draw-ridden-on'; Sits (Bard 'show').seat $without 'show'
    foreach ($k in 'draw-ridden','draw-ridden-on','show') { Apart (Bard $k) $k }
}
Case 'switched off, unreadable or in another shape, the suit works and the Horse is drawn as it was' {
    foreach ($k in $none) { None (Drawn $k) $k }
    foreach ($k in 'hide','unreadable') { $r = Bard $k; Same (Numbers (Bard 'draw-ridden-on').after) (Numbers $r.after) "$k, everything the suit gives"; Same (Worn (Bard 'wear-plate-again').after 'id') (Worn $r.after 'id') "$k, the suit"; Same (Drawn 'draw-ridden-on').saddle.own (Drawn $k).saddle.own "$k, the saddle" }
    $shape = Get-KmcPlanField (Bard 'shape').during 'drawn'; Same $true $shape.shaped 'its other shape'; Same 0 $shape.count 'armors on its other shape'
    One (Get-KmcPlanField (Bard 'grow').during 'drawn') 'Heavy/Plate' 'the grown Horse'
}
Case 'a second animal keeps its own look' {
    $d = Drawn 'other'; One $d 'Light/Leather' 'the Riding Dog'; if ($other -ceq $mine) { throw 'There is one animal only.' }
    foreach ($k in $looks.Keys) { $o = @((Bard $k).others | Where-Object { [string]$_.unit -ceq $other }); Same 1 $o.Count "$k, the Riding Dog"; One $o[0] 'Light/Leather' "the Riding Dog at $k"; Same $d.mesh $o[0].mesh "the Riding Dog at $k, its mesh"
        # Two animals never share one material, so nothing the game does to the one colors the other.
        if ($o[0].material -eq (Drawn $k).material) { throw "$k`: the Horse and the Riding Dog share one material." } }
    One (Drawn 'other-still') 'Light/Leather' 'the Riding Dog at the end'; Same $d.saddle.tack (Drawn 'other-still').saddle.tack 'the Riding Dog''s own tack'
    if ($d.mesh -eq (Drawn 'draw-leather').mesh) { throw 'The Horse and the Riding Dog share one armor.' }
}
Case 'taken off, nothing is left' {
    None (Drawn 'draw-off') 'the Horse without its suit'; None (Drawn 'draw-nobody') 'the Riding Dog without its suit'; Same 0 (Bard 'draw-nobody').service.parts 'armors in the whole game'
    foreach ($k in 'bare','other','draw-leather','draw-breastplate','draw-plate','draw-ridden') { $s = @((Bard $k).shots); if ($s.Count -ne 4 -or @($s | Where-Object { (Get-KmcPlanField $_ 'error') -or [string]$_.sha256 -cnotmatch '^[0-9a-f]{64}$' }).Count) { throw "$k has no four pictures." } }
}
