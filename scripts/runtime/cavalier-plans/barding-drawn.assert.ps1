param($Run)
# The armor as it is drawn (BardingAppearanceService.cs), by the game's own objects. What it looks like is for eyes: the pictures are kept with the run.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Drawn([string]$Id) { $r = Bard $Id; if ($null -eq (Get-KmcPlanField $r 'drawn')) { throw "$Id does not say what is drawn." }; return $r.drawn }
$other = [string](Drawn 'other').unit; $mine = [string](Drawn 'bare').unit
$looks = [ordered]@{ 'draw-leather' = 'Light/Leather'; 'draw-breastplate' = 'Medium/Mail'; 'draw-plate' = 'Heavy/Plate'; 'draw-magic' = 'Medium/Mail'; 'draw-leather-again' = 'Light/Leather'; 'draw-breastplate-again' = 'Medium/Mail'; 'draw-plate-again' = 'Heavy/Plate'
    'draw-ridden' = 'Heavy/Plate'; 'draw-ridden-on' = 'Heavy/Plate'; 'show' = 'Heavy/Plate'; 'readable' = 'Heavy/Plate'; 'draw-back' = 'Heavy/Plate'; 'draw-grown' = 'Heavy/Plate' }
$none = @('bare','hide','unreadable','draw-off')
# One armor, whole and in its look, on the animal's own bones, in its view's own list; nothing of it for a coat.
function One($D, [string]$Look, [string]$What) {
    Same 1 $D.count "$What, armors"; Same $Look $D.due "$What, the look it is due"; Same $Look (Get-KmcPlanField $D 'style') "$What, the look it has"
    foreach ($f in 'adopted','seen','layer','bones','marked') { Same $true $D.$f "$What, $f" }; Same "KMC_Barding_$($Look.Split('/')[1])" $D.picture "$What, its surface"
    Coat $D $What; $a = @($D.armorBox); $c = @($D.coatBox); if ($a.Count -ne 6 -or $c.Count -ne 6) { throw "$What has no size." }
    # It covers the trunk and stays near it: nowhere more than a hand outside the animal, and at least half as wide as the animal.
    foreach ($i in 0..2) { if ($a[$i] -lt $c[$i] - 0.12 -or $a[$i + 3] -gt $c[$i + 3] + 0.12) { throw "$What stands out of the animal ($($a -join ', ') against $($c -join ', '))." } }
    if ($a[3] - $a[0] -lt 0.5 * ($c[3] - $c[0]) -or $a[5] - $a[2] -lt 0.25 * ($c[5] - $c[2])) { throw "$What is too small for the animal ($($a -join ', ') against $($c -join ', '))." }
}
function Coat($D, [string]$What) { if ($null -eq $D.coat) { throw "$What has no coat." }; Same $false $D.coat.armor "$What, armor taken for a coat"; Same $true ($D.coat.points -gt 500) "$What, a whole coat" }
function None($D, [string]$What) { Same 0 $D.count "$What, armors"; Same '' (Get-KmcPlanField $D 'style') "$What, a look"; Coat $D $What }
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
    $with = (Bard 'draw-ridden-on').seat; $without = (Bard 'hide').seat; $since = (Bard 'show').seat
    foreach ($s in $with, $without, $since) { if ($null -eq $s) { throw 'Nobody rides.' }; Same 0 $s.lost 'bodies nobody could read' }
    foreach ($s in $with, $since) { foreach ($f in 'skins','triangles') { Same $without.$f $s.$f "the body the seat is measured on, $f" }
        foreach ($b in 'Pelvis','L_foot','R_foot') { foreach ($i in 0..2) { $far = [Math]::Abs([double]@($s.bones.$b)[$i] - [double]@($without.bones.$b)[$i]); if ($far -gt 0.05) { throw "The rider's $b is $($far.ToString('F3')) away from where it is without armor." } } } }
    foreach ($k in 'draw-ridden','draw-ridden-on','show') {
        $r = (Bard $k).rider; if ($null -eq $r -or $r.bodies -lt 1 -or $r.unread) { throw "$k does not say how the armor stands to its rider." }
        if ($r.worn.deep -gt 0.01 * $r.points -or $r.worn.deepest -gt 0.06) { throw "${k}: $($r.worn.deep) points of the armor are inside the rider, the deepest $($r.worn.deepest) m." }
        # The same armor swollen by up to a hand's breadth must be found, or the question finds nothing.
        if ($r.swollen.deep -le $r.worn.deep + 10 -or $r.swollen.deepest -le 0.02) { throw "${k}: the question does not find an armor that is far too wide ($($r.swollen.deep) points)." }
        "    ${k}: $($r.worn.inside) of $($r.points) points inside the rider, $($r.worn.deep) of them deep; swollen $($r.swollen.deep)"
    }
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
