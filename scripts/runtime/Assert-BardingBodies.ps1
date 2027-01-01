# The drawn armor on one animal in every class (the plans barding-on<animal>). Which animal, the plan's own steps say; a plan may name more than one.
# How it looks is for eyes: the pictures are kept with the run. Dot-sourced by each plan's reader with $Run.
. (Join-Path $PSScriptRoot 'BardingChecks.ps1')
. (Join-Path $PSScriptRoot 'BardingDrawnChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Drawn([string]$Id) { $r = Bard $Id; if ($null -eq (Get-KmcPlanField $r 'drawn')) { throw "$Id does not say what is drawn." }; return $r.drawn }
function Planned([string]$Id) { return @($Run.plan.steps | Where-Object { $_.id -ceq $Id }).Count -eq 1 }
# A halfling rides an animal of medium size at once, and it has its saddle from the start; all but the Leopard begin at that size.
$short = (Get-KmcPlanField $Run.plan.actors.rider 'race') -ceq 'halfling'
# The armor of another owner's animal, which some plans keep beside the others and nothing touches.
$beside = $(if (Planned 'neighbour') { 1 } else { 0 }); $next = $(if ($beside) { ([string]$Run.plan.actors.second.mount).ToLowerInvariant() })
# Written here apart from the product (BardingWearerPolicy.cs).
$kinds = @{ horse = '4016c7db400ab721ff125aef9e65e202'; ridingdog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431'; bear = 'a207eff7953731b44acf1a3fa4354c2d'; boar = '3eb6ad60c8b9fe34fafa32e1f429ff5b'; mammoth = 'e7aa96d15a45238438ae4cfb476f6bb9'; dog = '918939943bf32ba4a95470ea696c2ba5'
    wolf = 'eab864d9ca3415644a792792fd81bf87'; elk = '8e43d402ca1a2ad44ac9d2c9fe99f32c'; smilodon = '8a6986e17799d7d4b90f0c158b31c5b9'; leopard = '54cf380dee486ff42b803174d1b9da1b'; monitorlizard = '57381165c3f4b4740a872e54f62c3a14' }
$looks = [ordered]@{ light = 'Light/Leather'; medium = 'Medium/Mail'; heavy = 'Heavy/Plate' }
$suits = @{ light = '14a227093a21b7f73c8b5fe05329c937'; medium = '290dad4a3d51c1b1b7a1226f6fccf2ad'; heavy = '9ed54d2df18439da00c29efdca719e9a' }
$who = @($Run.plan.steps | Where-Object { [string]$_.id -cmatch '^bare-' } | ForEach-Object { ([string]$_.id).Substring(5) }); if (-not $who.Count) { throw 'The plan names no animal.' }
# Which animal it was, by the record of the hire or of taking the next one, and not by the drawing itself.
function Taken([string]$Animal) {
    $i = [Array]::IndexOf($who, $Animal); $own = $(if (Planned "take-$Animal") { @((Bard "take-$Animal").mount)[1] } elseif ($i + 1 -lt $who.Count) { @((Bard "take-$($who[$i + 1])").mount)[0] } else { $Run.units.riderMount.id })
    if (-not $own) { throw "Nobody knows which $Animal this was." }; return [pscustomobject]@{ id = [string]$own }
}
function Bare([string]$Id, [string]$Animal, [string]$Suit) { None (Drawn $Id) $Id; Whom (Drawn $Id) (Taken $Animal) $kinds[$Animal] $Suit $Id }
# The game with this mod alone counts one change of size at a time, always from the animal's own: Animal Growth adds nothing to a companion's lasting growth.
function Larger([string]$Animal) { $sizes = 'Small','Medium','Large','Huge'; return $sizes[[Array]::IndexOf($sizes, [string](Drawn "bare-$Animal").size) + 1] }
# The Mammoth never has a saddle: its armor is closed on the back, and open under a rider. Every other one is open for its saddle. How wide, is each animal's own (BardingFits.cs).
$openings = @{ horse = 1.0; ridingdog = 0.5; bear = 0.594; boar = 0.6; mammoth = 0.95; dog = 0.55; wolf = 0.6; elk = 0.5; smilodon = 0.65; leopard = 0.45; monitorlizard = 0.6 }
function Wide($D, [string]$What, [string]$Animal, [bool]$Due) { $wide = $(if ($Due) { $openings[$Animal] } else { 0.0 }); if ([Math]::Abs([double]$D.open - $wide) -gt 0.006) { throw "$What`: the opening on the back is $($D.open) wide, not $wide." } }
function Opened([string]$Id, [string]$Animal, [bool]$Due) { Wide (Drawn $Id) $Id $Animal $Due }
# One armor on this animal and no other in the whole game: the animal the plan gave, of its kind, on its own coat, in that very suit, and lying on the coat. A dead one lies as it fell.
$named = @{ 'Light/Stagrunner' = '9f02805c56462ebf2ee3a783439e6c66'; 'Medium/Cartguard' = '9b5900e0cc020332de6430ac46ee0509'; 'Heavy/LastOutrider' = 'df4f8d2cd280e075d5b3c6e307d66731'; 'Light/KingsCourier' = 'a8655d77220e123dfc042b590a242ac2' }
function Suit-Of([string]$Look) { if ($named.ContainsKey($Look)) { return $named[$Look] }; return $suits[@($looks.Keys | Where-Object { $looks[$_] -ceq $Look })[0]] }
function Whose([string]$Id, [string]$Look, [string]$Animal, [bool]$Fallen = $false) {
    $d = Drawn $Id; One $d $Look $Id $Fallen; Whom $d (Taken $Animal) $kinds[$Animal] (Suit-Of $Look) $Id; Same (Drawn "bare-$Animal").coat.points $d.coat.points "$Id, the coat's points"
    foreach ($f in 'parts','renderers') { Same (1 + $beside) (Bard $Id).service.$f "$Id, armors in the whole game" }; if ($Fallen) { Lies-Fallen (Bard $Id) $Id; Same (Drawn "draw-heavy-$Animal").mesh $d.mesh "$Id, the armor it wore standing" } else { Lies (Bard $Id) $Id }
}

Case 'each class has a shape and a surface of its own on every animal' {
    # The neighbour's armor is made for its kind: one animal of another kind may not wear it.
    $all = @{}; if ($beside -and $next -cne $who[0]) { $all[[string](Drawn 'neighbour').mesh] = 'neighbour' }
    foreach ($a in $who) {
        Bare "bare-$a" $a ''; Four "bare-$a"; $seen = @{}
        foreach ($k in $looks.Keys) {
            Whose "draw-$k-$a" $looks[$k] $a; $d = Drawn "draw-$k-$a"; Four "draw-$k-$a"; Opened "draw-$k-$a" $a ($a -cne 'mammoth')
            foreach ($f in 'mesh','picture','points') { if ($seen.ContainsKey("$f$($d.$f)")) { throw "$k on the $a has the $f of $($seen["$f$($d.$f)"])." }; $seen["$f$($d.$f)"] = $k }
            if ($all.ContainsKey([string]$d.mesh)) { throw "The $a wears the armor of the $($all[[string]$d.mesh])." }; $all[[string]$d.mesh] = $a
            "    ${a}, ${k}: $($d.points) points, $(@($d.armorBox) -join ' ') on $(@($d.coatBox) -join ' ')"
        }
    }
}
if (Planned 'draw-stagrunner') {
    Case 'a named suit keeps the shape of its class and has a surface of its own' {
        $a = $who[0]
        foreach ($n in @(@('stagrunner','Light/Stagrunner','light','9f02805c56462ebf2ee3a783439e6c66'), @('cartguard','Medium/Cartguard','medium','9b5900e0cc020332de6430ac46ee0509'), @('outrider','Heavy/LastOutrider','heavy','df4f8d2cd280e075d5b3c6e307d66731'), @('courier','Light/KingsCourier','light','a8655d77220e123dfc042b590a242ac2'))) {
            $id = "draw-$($n[0])"; Whose $id $n[1] $a; Same (Drawn "draw-$($n[2])-$a").points (Drawn $id).points "$id, the shape of its class"; Four $id }
    }
}
Case 'ridden, the armor stays out of the rider, who sits as without it' {
    foreach ($a in $who) {
        foreach ($k in $looks.Keys) { Whose "ridden-$k-$a" $looks[$k] $a; Four "ridden-$k-$a"; Opened "ridden-$k-$a" $a $true; Apart (Bard "ridden-$k-$a") "ridden-$k-$a" }
        if (Planned "before-light-$a") { if ((Bard "before-light-$a").service.builds -ge (Bard "ridden-light-$a").service.builds) { throw 'The open leather was there before anybody rode, so the first frames say nothing.' }; Room-At-Once (Bard "ridden-light-$a") $openings[$a] "the first frames on the $a" }
        Bare "hide-heavy-$a" $a $suits.heavy; Whose "show-heavy-$a" $looks.heavy $a; Sits (Bard "show-heavy-$a").seat (Bard "hide-heavy-$a").seat "the seat on the $a" @((Bard "ridden-heavy-$a").seat, (Bard "watch-heavy-$a").seat)
        Same-Seat (Bard "seat-heavy-$a") (Bard "seat-hidden-$a") "the seat on the $a"
    }
}
Case 'riding, striking and charging leave the armor on the animal, whole and near it' {
    foreach ($a in $who) {
        foreach ($k in $looks.Keys) {
            foreach ($by in 'rider','riderMount') { if (-not @(Get-KmcPlanEvents $Run "hit-$k-$a" 'attack' @{ by = $by; to = "t-$k-$a" }).Count -and -not @(Get-KmcPlanEvents $Run "own-$k-$a" 'attack' @{ by = $by; to = "t-$k-$a" }).Count) { throw "In $k on the $a the $by did not strike." } }
            Whose "after-$k-$a" $looks[$k] $a; Apart (Bard "after-$k-$a") "after-$k-$a"; if ($k -ceq 'heavy') { foreach ($seen in 'show','watch') { Apart (Bard "$seen-heavy-$a") "$seen-heavy-$a" } }
            # Not only once it is over: three times a second since the ride began, and in the frame of every blow.
            Moves "after-$k-$a" $(if ($k -ceq 'heavy') { 'moves','riderBlow','mountBlow','charge' } else { 'moves','riderBlow','mountBlow' }) "$a in $k"
        }
        if (-not @(Get-KmcPlanEvents $Run "charge-$a" 'attack' @{ by = 'rider'; to = "t-far-$a" }).Count) { throw "The rider of the $a did not charge." }
    }
}
# A fallen animal's legs say nothing about how long its armor should be, but the same armor standing does: wide, high and long, a fallen one keeps at least 0.6 of that. In the sixteen games before this was asked it kept 0.73 or more.
function Unfolded($Fallen, $Standing, [string]$What) { $f = @($Fallen.armorBox); $s = @($Standing.armorBox); foreach ($i in 0..2) { if (($f[$i + 3] - $f[$i]) -lt 0.6 * ($s[$i + 3] - $s[$i])) { throw "$What`: the armor is folded, $(($f[$i + 3] - $f[$i]).ToString('F2')) of $(($s[$i + 3] - $s[$i]).ToString('F2')) m $(@('wide','high','long')[$i])." } } }
Case 'an animal too small for its rider, a grown one, a dead one and a raised one keep one armor' {
    foreach ($a in $who) {
        if (Planned "draw-small-$a") { Whose "draw-small-$a" $looks.light $a; Four "draw-small-$a"; $sat = $short -and $a -cne 'leopard'; Same $sat ([double](Drawn "draw-small-$a").open -gt 0) "the small ${a}, an opening for a saddle"; Same $sat (Drawn "draw-small-$a").saddle.own "the small ${a}, a saddle"
            # In its leather through a growth for a moment and through the lasting one: nobody takes it off, and the armor grows with it.
            $up = Get-KmcPlanField (Bard "grow-small-$a").during 'drawn'; One $up $looks.light "the small $a, grown for a moment"; Whom $up (Taken $a) $kinds[$a] $suits.light "the small $a, grown for a moment"; Same (Larger $a) $up.size "the small $a, grown for a moment, its size"; Same (Drawn "bare-$a").size (Bard "grow-small-$a").after.size "the small $a once that moment is over, its size"
            Same (Larger $a) (Drawn "draw-light-$a").size "the $a after its lasting growth, its size" } else { Same (Drawn "bare-$a").size (Drawn "draw-light-$a").size "the $a, its size" }
        $big = Get-KmcPlanField (Bard "grow-$a").during 'drawn'; One $big $looks.heavy "the grown $a"; Whom $big (Taken $a) $kinds[$a] $suits.heavy "the grown $a"
        # It was ridden in this very suit and stands alone again: the Mammoth's back has closed.
        Wide $big "the grown $a, alone after the ride" $a ($a -cne 'mammoth'); Same (Drawn "after-heavy-$a").size (Bard "grow-$a").after.size "the $a once that moment is over, its size"
        Same (Larger $a) $big.size "the grown $a, its size"; Same (Drawn "after-heavy-$a").size (Drawn "raised-$a").size "the $a after it, its size"
        Whose "dead-$a" $looks.heavy $a $true; Four "dead-$a"; Same $true (Bard "dead-$a").after.dead "dead-${a}, a dead animal"; Unfolded (Drawn "dead-$a") (Drawn "draw-heavy-$a") "dead-$a"; Whose "raised-$a" $looks.heavy $a; Same $false (Bard "raised-$a").after.dead "raised-${a}, a dead animal"
    }
}
if ($beside) {
    Case 'a neighbour in leather keeps its own armor beside every other' {
        $n = Drawn 'neighbour'; One $n $looks.light 'the neighbour'; Four 'neighbour'; Whom $n $Run.units.secondMount $kinds[$next] $suits.light 'the neighbour'; $times = 0
        # The two dogs have one body, and the backs their armor is cut from lie 18 cm apart: whichever is dressed first, the other must not get its place.
        if ($next -cin 'dog','ridingdog' -and $who[0] -cin 'dog','ridingdog' -and $next -cne $who[0]) {
            foreach ($k in $looks.Keys) { $d = Drawn "draw-$k-$($who[0])"; $pair = @{ $next = @($n.back); $who[0] = @($d.back) }; if (@($n.back).Count -ne 3 -or @($d.back).Count -ne 3) { throw 'The backs of the dogs are not known.' }
                $apart = [double]$pair.ridingdog[2] - [double]$pair.dog[2]; if ([Math]::Abs($apart - 0.18) -gt 0.03) { throw "The two dogs in ${k}: their backs lie $($apart.ToString('F3')) apart along the animal, not 0.18." } } }
        foreach ($s in @($Run.plan.steps | Where-Object { (Get-KmcPlanField $_ 'act') -ceq 'draw' -and $_.unit -ceq 'riderMount' })) {
            $r = Bard $s.id; if ($r.drawn.unit -ceq $n.unit) { throw "$($s.id) looks at the neighbour." }; $o = @($r.others | Where-Object { [string]$_.unit -ceq $n.unit }); Same 1 $o.Count "$($s.id), the neighbour"
            if ((Get-KmcPlanField $s 'by') -cnotin 'hidden','unreadable') { One $o[0] $looks.light "the neighbour at $($s.id)"; Same $n.mesh $o[0].mesh "the neighbour at $($s.id), its armor"; Same "$(@($n.back))" "$(@($o[0].back))" "the neighbour at $($s.id), its back"; $times++ }
            if ($r.drawn.count -and $o[0].count -and $r.drawn.material -eq $o[0].material) { throw "$($s.id): two animals share one material." }
        }
        One (Drawn 'neighbour-still') $looks.light 'the neighbour at the end'; None (Drawn 'neighbour-bare') 'the neighbour without its suit'; Same 0 (Bard 'neighbour-bare').service.parts 'armors in the whole game at the end'
        "    the neighbour kept its armor in $times looks"
    }
}
if (Planned "back-$($who[-1])") {
    Case 'a model that cannot be read, a skeleton that does not fit and a journey leave the suit and one armor' {
        $a = $who[-1]; $lost = Drawn "unreadable-$a"; Bare "unreadable-$a" $a $suits.heavy; Same (Drawn "raised-$a").saddle.own $lost.saddle.own "the unreadable $a, its saddle"
        foreach ($f in 'ac','speed') { Same (Bard "raised-$a").after.$f (Bard "unreadable-$a").after.$f "the unreadable $a, its $f" }
        foreach ($k in 'readable','back') { Whose "$k-$a" $looks.heavy $a }
        # Refused by the service's own rule for an odd figure: once, and not tried again on that figure; the one the game makes after another shape has its armor.
        foreach ($k in "misfit-$a","misfit-over-$a") { Bare $k $a $suits.heavy; Same 1 (Bard $k).service.refusals "$k, armors refused"; Same $beside (Bard $k).service.parts "$k, armors in the whole game"; Same (Drawn "raised-$a").saddle.own (Drawn $k).saddle.own "$k, the saddle"; foreach ($f in 'ac','speed') { Same (Bard "raised-$a").after.$f (Bard $k).after.$f "$k, its $f" } }
        # On the very next figure, before anybody leaves the place.
        Whose "next-$a" $looks.heavy $a; Same 1 (Bard "next-$a").service.refusals "next-$a, armors refused"; if ((Drawn "next-$a").view -eq (Drawn "misfit-$a").view) { throw "next-$a is on the figure that did not fit." }
        Same (Drawn "readable-$a").view (Drawn "misfit-over-$a").view "the $a, its figure"; if ((Drawn "back-$a").view -eq (Drawn "misfit-$a").view) { throw "The $a kept the figure that did not fit." }
    }
}
Case 'taken off, nothing is left and nothing has piled up' {
    foreach ($a in $who) { Bare "draw-off-$a" $a ''; Same $beside (Bard "draw-off-$a").service.parts "draw-off-${a}, armors in the whole game" }
    $last = (Bard "draw-off-$($who[-1])").service; Same $(if (Planned "misfit-$($who[-1])") { 1 } else { 0 }) $last.refusals 'armors refused'
    # No more shapes than were seen, and two that may have come and gone between two looks; one material for each and one for each armor that is still worn; and nothing drawn without its mark.
    $seen = @(@($Run.plan.steps | Where-Object { $_.do -ceq 'barding' -and $_.act -cin 'draw','grow' } | ForEach-Object { $r = Bard $_.id; $r; Get-KmcPlanField $r 'during' }) | ForEach-Object { Get-KmcPlanField $_ 'drawn' } | Where-Object { $_ -and $_.count } | ForEach-Object { [string]$_.mesh } | Sort-Object -Unique).Count
    # And no more were seen than the plan can show: three classes on each animal, leather once more on a small one, the four named suits, and the neighbour's.
    $can = 3 * $who.Count + $(if ($who -ccontains 'mammoth') { 3 } else { 0 }) + @($who | Where-Object { Planned "draw-small-$_" }).Count + $(if (Planned 'draw-stagrunner') { 3 } else { 0 }) + $(if (Planned 'draw-courier') { 1 } else { 0 }) + $beside; if ($seen -gt $can) { throw "$seen armors were made where the plan shows $can." }
    foreach ($f in 'fits','builds','meshes') { if ($last.$f -lt $seen -or $last.$f -gt $seen + 2) { throw "$($last.$f) $f for $seen armors that were seen." } }; if ($last.materials -gt $last.fits + $beside) { throw "$($last.materials) materials for $($last.fits) armors." }
    if ($last.fits -ne $last.builds) { throw "$($last.builds) armors were made for $($last.fits) that are kept." }; Same $beside $last.renderers 'drawn armors at the end, with or without a mark'; Same $last.pictures $last.textures 'surfaces in the whole game'
    if ($last.pictures -ne 3 + $(if (Planned 'draw-stagrunner') { 3 } else { 0 }) + $(if (Planned 'draw-courier') { 1 } else { 0 })) { throw "$($last.pictures) surfaces were made." }
    "    $($last.builds) armors made, $($last.attachments) put on; the last took $($last.lastFit) ms of the game's own time, the longest look $($last.longest) ms, the game's memory cleared $(Get-KmcPlanField $last 'cleared') times in it"
}
