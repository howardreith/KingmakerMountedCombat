# Barding, Sprints 07 and 08 (docs/missions/barding/SPRINT-07-ARMOR.md). Offline: the plans that look at drawn armor on each animal, and their one reader, on runs made up from the
# plan's own steps, with faults planted. Not a game run, and nothing about how it looks: that is for the plans themselves and for eyes.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
$styles = @{ '14a227093a21b7f73c8b5fe05329c937' = 'Light/Leather'; '290dad4a3d51c1b1b7a1226f6fccf2ad' = 'Medium/Mail'; '9ed54d2df18439da00c29efdca719e9a' = 'Heavy/Plate'
    '9f02805c56462ebf2ee3a783439e6c66' = 'Light/Stagrunner'; '9b5900e0cc020332de6430ac46ee0509' = 'Medium/Cartguard'; 'df4f8d2cd280e075d5b3c6e307d66731' = 'Heavy/LastOutrider'; 'a8655d77220e123dfc042b590a242ac2' = 'Light/KingsCourier' }
$kindOf = @{ Horse = '4016c7db400ab721ff125aef9e65e202'; RidingDog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431'; Bear = 'a207eff7953731b44acf1a3fa4354c2d'; Boar = '3eb6ad60c8b9fe34fafa32e1f429ff5b'; Mammoth = 'e7aa96d15a45238438ae4cfb476f6bb9'; Dog = '918939943bf32ba4a95470ea696c2ba5'
    Wolf = 'eab864d9ca3415644a792792fd81bf87'; Elk = '8e43d402ca1a2ad44ac9d2c9fe99f32c'; Smilodon = '8a6986e17799d7d4b90f0c158b31c5b9'; Leopard = '54cf380dee486ff42b803174d1b9da1b'; MonitorLizard = '57381165c3f4b4740a872e54f62c3a14' }
function Drawing([string]$Id) {
    $due = $(if ($m.suit -and -not $m.hidden -and -not $m.odd) { $styles[$m.suit] } else { $null }); $m.frame++
    $d = @{ unit = "$($m.animal)$($m.nr)"; kind = $kindOf[$m.animal]; frame = $m.frame; wears = $m.suit; shaped = $false; strays = 0; theirs = 0; dead = $m.dead; size = ('Small','Medium','Large','Huge')[$(if ($m.animal -ceq 'Leopard') { 0 } elseif ($m.animal -ceq 'Horse') { 2 } else { 1 }) + $(if ($m.big -or $m.up) { 1 } else { 0 })]; due = $due; count = $(if ($due) { 1 } else { 0 }); view = $m.view; coat = @{ name = 'coat'; points = 3000 + $m.nr; mesh = $m.nr; armor = $false; material = 70 }; saddle = @{ own = $m.grown -and $m.saddles; due = $m.grown -and $m.saddles; tack = 0 } }
    if (-not $due) { return $d }
    $open = $(if ($($m.riding -or ($m.animal -cne 'Mammoth' -and $m.grown))) { @{ Horse = 1.0; RidingDog = 0.5; Bear = 0.594; Boar = 0.6; Mammoth = 0.95; Dog = 0.55; Wolf = 0.6; Elk = 0.5; Smilodon = 0.65; Leopard = 0.45; MonitorLizard = 0.6 }[$m.animal] } else { 0.0 }); $key = "$($m.animal) $due $open"; if (-not $m.made.ContainsKey($key)) { $m.made[$key] = 100 + $m.made.Count }; $m.pictures["$due"] = 1
    return $d + @{ style = $due; open = $open; points = 2000 + [int][char]$due[0] + [int](100 * $open); back = @(0.0, 0.87, $(switch ($m.animal) { 'RidingDog' { 0.12 } 'Dog' { -0.06 } default { 0.0 } })); mesh = $m.made[$key]; material = 5000 + $m.frame; picture = "KMC_Barding_$($due.Split('/')[1])"; shader = 'Coat'; adopted = $true; seen = $true; layer = $true; bones = $true; marked = $true
        armorBox = @(-0.4, 0.5, -0.8, 0.4, 1.6, 0.6); coatBox = $(if ($m.dead) { @(-1.36, -0.02, -1.79, 1.53, 1.71, 1.37) } else { @(-0.45, 0, -1.2, 0.45, 2.2, 1.4) }) }
}
# The neighbour, which the plan leaves alone.
function Neighbour { if (-not $m.beside) { return $null }
    $keep = $m.animal, $m.nr, $m.suit, $m.grown, $m.hidden, $m.odd, $m.dead, $m.riding; $m.odd = $m.riding = $false; $m.dead = $false; $m.animal = $m.beside; $m.nr = 90; $m.suit = $m.wears; $m.grown = $false
    try { return Drawing 'neighbour' } finally { $m.animal, $m.nr, $m.suit, $m.grown, $m.hidden, $m.odd, $m.dead, $m.riding = $keep } }
# The run as the plan orders it, step by step.
function Play([string]$Plan) {
    $script:m = @{ at = 900; watched = $null; fresh = $false; view = 5; odd = $false; refused = 0; big = $false; up = $false; animal = $null; nr = 0; suit = $null; hidden = $false; grown = $true; saddles = $true; riding = $false; dead = $false; made = @{}; pictures = @{}; frame = 0; puts = 0; beside = $null; wears = $null; short = $false }; $steps = @(); $events = @(); $n = 0
    foreach ($s in $Plan | ForEach-Object { (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$_.json"))) }) { $m.animal = [string]$s.actors.rider.mount; $m.nr = 1; $planned = $s.steps; $m.short = (Get-KmcPlanField $s.actors.rider 'race') -ceq 'halfling'; $o = Get-KmcPlanField $s.actors 'second'; if ($o) { $m.beside = [string]$o.mount } }
    function Small-First { return @($planned | Where-Object { $_.id -ceq "grow-up-$($m.animal.ToLowerInvariant())" }).Count -gt 0 -and -not ($m.short -and $m.animal -cne 'Leopard') }; $m.grown = -not (Small-First) -and $Plan -cnotlike 'barding-reduced*'
    foreach ($s in $planned) {
        $r = @{}; $id = [string]$s.id; $act = Get-KmcPlanField $s 'act'
        switch ($s.do) {
            'retrain' { $m.up = $false; $before = "$($m.animal)$($m.nr)"; $m.animal = [string]$s.mount; $m.nr++; $r.mount = @($before, "$($m.animal)$($m.nr)"); $m.grown = -not (Small-First); $m.saddles = $true }
            'mount' { $m.riding = $true; $r.pair = @{ id = 'pair'; generation = 1 } } 'dismount' { $m.riding = $false } 'move' { if ($m.watched) { $m.watched += 'moves' } }
            'inject' { if (Get-KmcPlanField $s 'kill') { $m.dead = $true }; if ($id -clike 'grow-up-*') { $m.up = $true }; if ($id -cin 'regrow','reduce-again') { $m.up = $m.grown = $id -ceq 'regrow'; $m.at = $(if ($m.up) { 900 } else { 1900 }); $sizes = @(@('Small','Medium'), @('Medium','Large')); if (-not $m.up) { $sizes = $sizes[1], $sizes[0] }
                $r = @{ injected = $true; fault = $null; changedAt = $m.at + 20; sizes = @{ rider = $sizes[1][0]; mount = $sizes[1][1]; riderDrawn = @{ Small = 0.66; Medium = 1.0 }[$sizes[0][0]]; mountDrawn = @{ Medium = 1.0; Large = 1.5152 }[$sizes[0][1]] }; frames = @(foreach ($f in 0..127) { $z = $sizes[[int]($f -ge 20)]; $w = 1 - [Math]::Pow(0.94, [Math]::Max(0, $f - 19)); if (-not $m.up) { $w = 1 - $w }; ,@(($m.at + $f), 0.03, $z[0], $z[1], (0.66 + 0.34 * $w), (1.0 + 0.5152 * $w), ($z[1] -ceq 'Large'), 'pair', 1) }) } } }
            'wait' { if ($id -clike 'grown-*') { $m.grown = $true } }
            { $_ -cin 'attack','charge' } { if ($m.watched) { $m.watched += 'riderStrikes','mountStrikes','riderBlow','mountBlow'; if ($s.do -ceq 'charge') { $m.watched += 'charge' } }; foreach ($by in 'rider','riderMount') { $n++; $events += @{ step = $id; k = 'attack'; n = $n; id = $n; parent = 0; by = $by; to = [string]$s.target; weapon = 'W:1'; roll = 12 } } }
            'observe' { $r.seat = Model-Seated ($m.animal -cin 'Horse','RidingDog') ($m.animal -ceq 'Mammoth') }
        }
        $theirs = (Get-KmcPlanField $s 'unit') -ceq 'secondMount'
        if ($theirs -and $act -ceq 'wear') { $m.wears = [string]$s.item; $m.puts++ } elseif ($theirs -and $act -ceq 'off') { $m.wears = $null } elseif ($act -ceq 'wear') { $m.suit = [string]$s.item; $m.puts++ } elseif ($act -ceq 'off') { $m.suit = $null } elseif ($act -ceq 'raise') { $m.dead = $false } elseif ($act -ceq 'shape') { $m.odd = $false; $m.view++ } elseif ($act -ceq 'grow') { $m.big = $true; $r.during = @{ drawn = Drawing $id }; $m.big = $false; $r.after = @{ size = (Drawing $id).size } }
        elseif ($act -ceq 'draw') {
            $by = Get-KmcPlanField $s 'by'; if ($m.watched -and (-not $by -or $by -ceq 'watch')) { $r.motion = Model-Motion @($m.watched | Sort-Object -Unique); $r.always = Model-Always $m.from $n @($events | Where-Object { $_.n -gt $m.from } | ForEach-Object { $_.n }); $m.watched = $null
                $wide = @{ Horse = 1.0; RidingDog = 0.5; Bear = 0.594; Boar = 0.6; Mammoth = 0.95; Dog = 0.55; Wolf = 0.6; Elk = 0.5; Smilodon = 0.65; Leopard = 0.45; MonitorLizard = 0.6 }[$m.animal]; $r.first = @{ before = $(if ($m.fresh) { 899 } else { -1 }); due = $wide; fault = $null; frames = @(if ($m.riding) { foreach ($f in 0..79) { , @(($m.at + $f), (10 + $f / 50), $(if ($f -lt 9 -and $m.fresh) { -1.0 } else { $wide }), 0) } }) }; $m.fresh = $false }
            if ($by -ceq 'watch') { $m.watched = @('stands'); $m.fresh = -not $m.riding; $m.from = $n } elseif ($by -ceq 'misfit') { $m.odd = $true; $m.refused++ } elseif ($by) { $m.hidden = $by -cne 'shown' }
            $own = Drawing $id; $o = Neighbour; if ($theirs) { $r.drawn = $o; $r.others = @($own) } else { $r.drawn = $own; $r.others = @($o | Where-Object { $_ }) }; $r.after = @{ dead = $m.dead; ac = 22; speed = 35 }; $f = $m.made.Count; $parts = $own.count + $(if ($o) { $o.count } else { 0 }); $r.service = @{ attachments = $m.puts; builds = $f; refusals = $m.refused; fits = $f; pictures = $m.pictures.Count; lastFit = 40.5; longest = 44.0; parts = $parts; renderers = $parts; meshes = $f; materials = $f + $(if ($o) { $o.count } else { 0 }); textures = $m.pictures.Count }; $r.lies = $(if ($r.drawn -and $r.drawn.count) { Model-Lies } else { $null })
            $r.seat = $(if ($m.riding) { Model-Seat } else { $null })
            $r.rider = $(if ($m.riding -and $r.drawn.count) { Model-Rider } else { $null })
            if (Get-KmcPlanField $s 'marked') { $r.shots = Views $id }
        }
        # In which frames each step of a growth ran, and when the watch looked.
        $steps += @{ id = $id; do = [string]$s.do; result = $r }; $ran = @{ 'before-growth' = 898, 899; regrow = 900, 1028; 'grown-heavy' = 1037, 1040; 'before-reduction' = 1898, 1899; 'reduce-again' = 1900, 2028; 'again-heavy' = 2037, 2040 }[$id]
        if ($ran) { $steps[-1].f = $ran[0]; $steps[-1].done = @{ f = $ran[1] }; if ($id -cin 'grown-heavy','again-heavy' -and $r.always) { $r.always.at = @(0..12 | ForEach-Object { $m.at + 5 + 11 * $_ }); $r.always.looks = $r.motion.stands.looks = 13; $r.first.frames = @(foreach ($f in 0..138) { , @(($m.at + $f), (10 + 0.03 * $f), $r.first.due, 0) }) } }
    }
    return @{ steps = $steps; events = $events; units = @{ rider = @{ id = 'Man' }; riderMount = @{ id = "$($m.animal)$($m.nr)" }; secondMount = @{ id = "$($m.beside)90" } } }
}
foreach ($name in @(Get-ChildItem $plans -Filter 'barding-*.assert.ps1' | Where-Object { [IO.File]::ReadAllText($_.FullName) -clike '*Assert-BardingBodies.ps1*' } | ForEach-Object { $_.Name -creplace '\.assert\.ps1$', '' })) {
    Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$name.json"))); Pass "$name is accepted as written"; if (-not (Test-KmcOrdinaryRun "cav08-plan-$name-01")) { throw "No game of $name would be let in." }; Pass "$name may be played"; Test-Plan $name (Play $name) 'a sound run' ''
}
# Each fault goes into the run of the animal it names.
$sound = @{}; foreach ($a in 'horse','bear','smilodon') { $sound[$a] = Play "barding-on$a" }
function Try-Bodies([string]$What, [string]$Refusal, [scriptblock]$Change) { $a = 'bear','smilodon','horse' | Where-Object { "$Change" -cmatch "-$_'" } | Select-Object -First 1; if (-not $a) { $a = 'horse' }; Test-Plan "barding-on$a" $sound[$a] $What $Refusal $Change }
function Of([string]$Id) { return (Row $Id).drawn }
function Blows([string]$Step, [string]$By) { $run.events = @($run.events | Where-Object { $_.step -cne $Step -or $_.by -cne $By }); foreach ($s in $run.steps) { $a = Get-KmcPlanField $s.result 'always'; if ($a) { $a.blows = @($a.blows | Where-Object { @($run.events | ForEach-Object { $_.n }) -contains $_ }) } } }
Try-Bodies 'the armor of the class before' 'the look it has' { (Of 'draw-heavy-bear').style = 'Medium/Mail' }
Try-Bodies 'two classes of one shape' 'has the points' { (Of 'draw-medium-bear').points = (Of 'draw-light-bear').points }
Try-Bodies 'a Horse in the Smilodon''s place' 'the kind of animal' { (Of 'draw-heavy-smilodon').kind = $kindOf.Horse }
Try-Bodies 'an armor left on the animal before' 'armors in the whole game' { (Row 'draw-light-smilodon').service.parts = 2 }
Try-Bodies 'a named suit that looks like any other' 'the look it has' { (Of 'draw-cartguard').style = 'Medium/Mail' }
Try-Bodies 'a named suit in the shape of another class' 'the shape of its class' { (Of 'draw-outrider').points = 7 }
Try-Bodies 'armor through the rider of the Bear' 'inside the rider' { (Row 'ridden-heavy-bear').rider.worn.deep = 90 }
Try-Bodies 'armor through the rider in motion' 'inside the rider' { (Row 'after-light-smilodon').rider.worn.deepest = 0.09 }
Try-Bodies 'a question that finds nothing' 'does not find a panel' { (Row 'ridden-light-horse').rider.uncut.where.RCalf = 1; (Row 'ridden-light-horse').rider.uncut.where.RThigh = 1 }
Try-Bodies 'a Horse''s drawing for the grown Bear' 'the grown bear, the animal' { $d = (Row 'grow-bear').during.drawn; $d.unit = 'Horse1'; $d.kind = $kindOf.Horse }
Try-Bodies 'a Bear that did not grow' 'its size' { (Row 'grow-bear').during.drawn.size = 'Medium' }
Try-Bodies 'a drawing of a suit it does not wear' 'the suit' { (Of 'after-light-bear').wears = $null }
Try-Bodies 'plate that floats over the Bear' 'off the coat' { (Row 'draw-heavy-bear').lies.worn = (Row 'draw-heavy-bear').lies.lifted }
Try-Bodies 'plate inside the Smilodon' 'under the coat' { (Row 'after-heavy-smilodon').lies.worn = (Row 'after-heavy-smilodon').lies.pressed }
Try-Bodies 'a panel through the leg while the Smilodon strikes' 'smilodon in medium, mountStrikes' { (Row 'after-medium-smilodon').motion.mountStrikes.deepest = 0.2 }
Try-Bodies 'plate that flies off in the charge' 'leaves the coat' { (Row 'after-heavy-bear').motion.charge.middle = 0.4 }
Try-Bodies 'a bare Horse in the bare Bear''s place' 'draw-off-bear, the animal' { (Row 'draw-off-bear').drawn.unit = 'Horse1' }
Try-Bodies 'a bare Horse for the Bear whose armor is hidden' 'hide-heavy-bear, the animal' { (Row 'hide-heavy-bear').drawn.unit = 'Horse1' }
Try-Bodies 'another Bear than the owner has' 'the animal' { $run.units.riderMount.id = 'Bear77'; $null = 'draw-off-bear' }
Try-Bodies 'a blow of the Bear nobody looked at' 'nobody looked while' { (Row 'after-light-bear').motion.PSObject.Properties.Remove('mountBlow') }
Try-Bodies 'armor that is gone during a blow' 'looks at which there was no armor' { (Row 'after-medium-smilodon').always.missed = 1 }
Try-Bodies 'a second swing of the Smilodon that nobody looked at' 'the blows that were looked at' { $a = (Row 'after-medium-smilodon').always; $a.to++; $run.events += [pscustomobject]@{ step = 'own-medium-smilodon'; k = 'attack'; n = $a.to; id = $a.to; parent = 0; by = 'riderMount'; to = 't-medium-smilodon'; weapon = 'W:1'; roll = 12 } }
Try-Bodies 'a watch that ends before the last swing' 'the blows that were looked at' { $a = (Row 'after-heavy-smilodon').always; $a.blows = @($a.blows | Select-Object -First ($a.blows.Count - 1)); $a.to = @($a.blows)[-1] }
Try-Bodies 'a panel in the animal at every blow, and out of it between them' 'at every ''mountBlow''' { (Row 'after-medium-smilodon').motion.mountBlow.lasts.buried = 0.9 }
Try-Bodies 'plate the coat covers in every charge' 'at every ''charge''' { (Row 'after-heavy-bear').motion.charge.lasts.covered = 0.8 }
Try-Bodies 'a knee in the plate for the whole ride' 'a leg is in the armor' { (Row 'after-heavy-smilodon').always.leg = 31 }
Try-Bodies 'one panel inside the Bear for the whole ride' 'all the while' { (Row 'after-heavy-bear').always.buried = 0.9 }
Try-Bodies 'more armors than the plan can show' 'where the plan shows' { $i = 0; foreach ($x in @($run.steps | Where-Object { $_.id -clike 'after-*' })) { $x.result.drawn.mesh = 7000 + $i++ } }
Try-Bodies 'a charge nobody watched' 'nobody looked while' { (Row 'after-heavy-horse').motion.PSObject.Properties.Remove('charge') }
Try-Bodies 'a drawn armor without its mark' 'armors in the whole game' { (Row 'draw-light-bear').service.renderers = 2 }
Try-Bodies 'the rider''s parts in the Bear''s lists' 'another''s parts' { (Of 'raised-bear').strays = 4 }
Try-Bodies 'shapes nobody ever saw' 'that were seen' { foreach ($f in 'fits','builds','meshes') { (Row 'draw-off-smilodon').service.$f += 9 } }
Try-Bodies 'a rider lifted by the armor' 'the seat on the smilodon: the rider sits 0.100 away' { @((Row 'seat-heavy-smilodon').seat)[0].seat.hips.y += 0.1 }
Try-Bodies 'a rider the armor pushes back on the Horse' 'the seat on the horse: the rider sits 0.060 away' { $x = @((Row 'seat-heavy-horse').seat)[0]; $x.presentation = $x.presentation.Replace('0.2810', '0.2210') }
Try-Bodies 'a foot that armor lifts' 'away from where it is' { (Row 'show-heavy-smilodon').seat.bones.L_foot[1] = 1.2 }
# The Bear turns its rider by so many degrees about the spine, as one stiff body; what armor does to the legs is planted before that.
function Turns([string]$Look, [double]$By) { $b = (Row $Look).seat.bones; $p = @($b.Pelvis); $c = [Math]::Cos($By * [Math]::PI / 180); $s = [Math]::Sin($By * [Math]::PI / 180); foreach ($n in 'Head','L_foot','R_foot') { $u = $b.$n[0] - $p[0]; $v = $b.$n[2] - $p[2]; $b.$n[0] = $p[0] + $c * $u - $s * $v; $b.$n[2] = $p[2] + $s * $u + $c * $v } }
function Push([string[]]$Looks, [string[]]$Feet, [int]$Axis, [double]$By) { foreach ($k in $Looks) { foreach ($f in $Feet) { (Row "$k-heavy-bear").seat.bones.$f[$Axis] += $By } } }
$three = 'ridden','show','watch'; $feet = 'L_foot','R_foot'
# A rider whom the animal turns is no fault of the armor; one whose legs it moves is, turned or not, and so is one who is turned though the animal stands still.
Try-Bodies 'a Bear that turns its rider' '' { Turns 'show-heavy-bear' 9; Turns 'watch-heavy-bear' -5 }
Try-Bodies 'a turned rider whose foot armor lifts in every look' 'their posture is' { Push $three 'R_foot' 1 0.07; Turns 'show-heavy-bear' 9; Turns 'watch-heavy-bear' -5 }
Try-Bodies 'a turned rider whose feet armor pushes ahead in every look' 'their posture is' { Push $three $feet 2 0.07; Turns 'show-heavy-bear' 9; Turns 'watch-heavy-bear' -5 }
Try-Bodies 'a turned rider whose leg armor pushes aside in one look' 'their posture is' { Push 'watch' 'L_foot' 0 -0.12; Turns 'show-heavy-bear' 9; Turns 'watch-heavy-bear' -5 }
Try-Bodies 'a foot lifted in one look while the rider sits still' 'their posture is' { (Row 'show-heavy-bear').seat.bones.R_foot[1] += 0.07 }
Try-Bodies 'a turned rider whom armor turns farther in every look' 'they are turned by' { Turns 'ridden-heavy-bear' 8; Turns 'show-heavy-bear' 17; Turns 'watch-heavy-bear' 11 }
Try-Bodies 'a foot far out of place in another look' 'no animal moves a leg so far' { (Row 'watch-heavy-bear').seat.bones.R_foot[2] += 0.18 }
Try-Bodies 'a rider who is turned far at the one look alone' 'no animal moves a leg so far' { Turns 'show-heavy-bear' 40 }
Try-Bodies 'a rider whom armor turns on a still Bear' 'they are turned by' { Turns 'ridden-heavy-bear' 9; Turns 'show-heavy-bear' 9; Turns 'watch-heavy-bear' 9 }
Try-Bodies 'a Bear that sways with its rider' '' { foreach ($o in 'hips','declaredSeatTop') { @((Row 'seat-heavy-bear').seat)[0].seat.$o.z += 0.16 }; foreach ($b in 'Pelvis','L_foot','R_foot') { (Row 'show-heavy-bear').seat.bones.$b[2] += 0.16 } }
Try-Bodies 'an armor that lies beside the dead Horse' 'dead-horse: ' { foreach ($x in @((Row 'dead-horse').lies.panels)) { $x.middle = 0.4; $x.far = 0.6 } }
Try-Bodies 'a saddle opening as wide as the Horse''s on the Bear' 'the opening on the back is 1' { (Of 'draw-heavy-bear').open = 1.0 }
Try-Bodies 'a small Bear that stays grown when the spell ends' 'once that moment is over' { (Row 'grow-small-bear').after.size = 'Large' }
Try-Bodies 'a Smilodon that stays grown when the spell ends' 'once that moment is over' { (Row 'grow-smilodon').after.size = 'Huge' }
Try-Bodies 'plate folded under the dead Bear' 'the armor is folded' { (Of 'dead-bear').armorBox = @(-0.4, 0.5, -0.4, 0.4, 1.6, 0.2) }
Try-Bodies 'plate in the rider just before they set off' 'watch-heavy-horse' { (Row 'watch-heavy-horse').rider.worn.deepest = 0.09 }
Try-Bodies 'plate in the rider when it is seen again' 'show-heavy-horse' { (Row 'show-heavy-horse').rider.worn.deepest = 0.09 }
Try-Bodies 'a dead Bear in another armor' 'the armor it wore standing' { (Of 'dead-bear').mesh = 1 }
Try-Bodies 'armor that stays when it is switched off' 'hide-heavy-bear, armors' { $k = Row 'hide-heavy-bear'; $k.drawn = Copy-Deep (Row 'show-heavy-bear').drawn }
Try-Bodies 'a seat that fell apart' 'no sound seat' { @((Row 'seat-heavy-bear').seat)[0].poseHealthy = $false }
Try-Bodies 'a Bear that never struck' 'the riderMount did not strike' { Blows 'hit-medium-bear' 'riderMount' }
Try-Bodies 'a charge that never came' 'did not charge' { Blows 'charge-smilodon' 'rider' }
Try-Bodies 'armor that flies off in a charge' 'stands out of the animal' { (Of 'after-heavy-horse').armorBox = @(-0.4, 0.5, -0.8, 0.4, 2.9, 0.6) }
Try-Bodies 'a small Bear with an opening for a saddle' 'an opening for a saddle' { (Of 'draw-small-bear').open = 0.6 }
Try-Bodies 'a grown Horse without armor' 'the grown horse, armors' { (Row 'grow-horse').during.drawn.count = 0 }
Try-Bodies 'a dead Bear that lives' 'a dead animal' { (Row 'dead-bear').after.dead = $false }
Try-Bodies 'a raised Bear without its armor' 'raised-bear, armors' { (Of 'raised-bear').count = 0 }
Try-Bodies 'materials that pile up' 'materials for' { (Row 'draw-off-smilodon').service.materials = 60 }
Try-Bodies 'a refused armor' 'armors refused' { (Row 'draw-off-smilodon').service.refusals = 1 }
Try-Bodies 'a surface too many' 'surfaces were made' { foreach ($f in 'pictures','textures') { (Row 'draw-off-smilodon').service.$f = 7 } }
Try-Bodies 'an armor nobody took off' 'draw-off-bear' { (Row 'draw-off-bear').service.parts = 1 }
Try-Bodies 'a Bear that keeps its size in the lasting growth' 'after its lasting growth' { foreach ($x in 'draw-light-bear','after-heavy-bear','raised-bear') { (Of $x).size = 'Medium' } }
Try-Bodies 'a suit that comes off when the Bear grows' 'the small bear, grown for a moment' { (Row 'grow-small-bear').during.drawn.count = 0 }
Try-Bodies 'a spell that grows a grown Smilodon once more' 'the grown smilodon, its size' { (Row 'grow-smilodon').during.drawn.size = 'Huge' }
Try-Bodies 'a Horse without room for its saddle' 'the opening on the back is 0' { (Of 'draw-heavy-horse').open = 0 }
Try-Bodies 'pictures of the ride in the place of the dead Horse''s' 'no picture from the side' { foreach ($x in @((Row 'dead-horse').shots)) { $x.name = $x.name.Replace('barding-dead', 'charge') } }
Try-Bodies 'a missing picture' 'no picture from the play' { (Row 'dead-smilodon').shots = @((Row 'dead-smilodon').shots | Select-Object -First 3) }
# A reduced rider on a Bear without a saddle.
$n = 'barding-reduced'; Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$n.json"))); Pass "$n is accepted as written"; if (-not (Test-KmcOrdinaryRun "cav08-plan-$n-01")) { throw "No game of $n would be let in." }; Pass "$n may be played"
$less = Play $n
$b = 'barding-reducedboar'; Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$b.json"))); if (-not (Test-KmcOrdinaryRun "cav08-plan-$b-01")) { throw "No game of $b would be let in." }; Pass "$b may be played"; $boar = Play $b; Test-Plan $b $boar 'a sound run' ''
Test-Plan $b $boar 'the Bear in the place of the Boar' 'the kind of animal' { (Of 'ridden-heavy').kind = $kindOf.Bear }; Test-Plan $b $boar 'the room of a Bear' 'the opening on the back is 0.5' { (Of 'ridden-heavy').open = 0.55 }
function Try-Reduced([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan $n $less $What $Refusal $Change }
Try-Reduced 'a sound run' ''
Try-Reduced 'a back that stays closed under the rider' 'ridden-heavy: the opening on the back is 0' { (Of 'ridden-heavy').open = 0 }
Try-Reduced 'a suit changed in the saddle that closes the back' 'ridden-light: the opening on the back is 0' { (Of 'ridden-light').open = 0 }
Try-Reduced 'a back that closes when the saddle goes' 'again-heavy: the opening on the back is 0' { (Of 'again-heavy').open = 0 }
Try-Reduced 'a back that stays open when the rider is down' 'foot-heavy: the opening on the back is 0.594' { (Of 'foot-heavy').open = 0.594 }
Try-Reduced 'a closed back in the first frame of the ride' 'whose back is only 0 wide' { (Row 'ridden-heavy').first.frames[0][2] = 0.0 }
Try-Reduced 'a closed back for one frame of the growth' 'the frames around the growth: in the frame 30' { (Row 'grown-heavy').first.frames[30][2] = 0.0 }
Try-Reduced 'plate that never comes back' 'did not come back' { foreach ($f in (Row 'ridden-heavy').first.frames) { $f[2] = -1.0 } }
Try-Reduced 'plate that is gone again in the last frame' 'did not come back' { (Row 'ridden-heavy').first.frames[-1][2] = -1.0 }
Try-Reduced 'plate that comes back nine frames before the end' '' { foreach ($i in 0..70) { (Row 'ridden-heavy').first.frames[$i][2] = -1.0 } }
Try-Reduced 'a frame before the ride that comes after its first' 'the last one before the ride was 905' { (Row 'ridden-heavy').first.before = 905 }
Try-Reduced 'a frame that is the last before the ride and the first of it' 'the last one before the ride was 900' { (Row 'ridden-heavy').first.before = 900 }
Try-Reduced 'frames without a time' 'lacks its number, its time' { foreach ($i in 0..76) { (Row 'ridden-heavy').first.frames[$i][1] = $null; (Row 'ridden-heavy').first.frames[$i][2] = -1.0 } }
Try-Reduced 'a width that is no number' 'lacks its number, its time' { (Row 'ridden-heavy').first.frames[3][2] = [double]::NaN }
Try-Reduced 'plate that is back after three seconds to the thousandth' '' { $f = (Row 'ridden-heavy').first.frames; foreach ($i in 0..79) { $f[$i][1] = 125.002 + $i * 0.05; if ($i -lt 60) { $f[$i][2] = -1.0 } }; $f[60][1] = 128.002 }
Try-Reduced 'plate that is back a thousandth too late' 'the armor was gone 1 times' { $f = (Row 'ridden-heavy').first.frames; foreach ($i in 0..79) { $f[$i][1] = 125.002 + $i * 0.05; if ($i -lt 60) { $f[$i][2] = -1.0 } }; $f[60][1] = 128.003 }
Try-Reduced 'a clock that runs back' 'the time of the frame 20' { (Row 'ridden-heavy').first.frames[20][1] = 1.0 }
Try-Reduced 'a look that saw three frames' 'only 3 frames' { (Row 'ridden-heavy').first.frames = @((Row 'ridden-heavy').first.frames | Select-Object -First 3) }
Try-Reduced 'an open plate that was there before' 'there before anybody rode' { (Row 'before-mount').service.builds = (Row 'ridden-heavy').service.builds }
Try-Reduced 'plate in the reduced rider' 'inside the rider' { (Row 'ridden-heavy').rider.worn.deepest = 0.09 }
Try-Reduced 'mail in the reduced rider' 'inside the rider' { (Row 'ridden-medium').rider.worn.deep = 90 }
Try-Reduced 'plate in the rider at a blow' 'the armor goes into the rider' { (Row 'after-heavy').motion.riderBlow.deepest = 0.2 }
Try-Reduced 'a foot that the armor lifts' 'away from where it is' { (Row 'show-heavy').seat.bones.L_foot[1] = 1.2 }
Try-Reduced 'a rider whom the armor lifts as a whole' 'the seat on the Bear: the rider sits 0.100 away' { @((Row 'seat-heavy').seat)[0].seat.hips.y += 0.1 }
Try-Reduced 'armor that closes for a moment when the saddle goes' 'again-heavy, attachments since the fight' { (Row 'again-heavy').service.attachments += 2 }
Try-Reduced 'armor that was gone while the two grew' 'armor that was there was gone for' { foreach ($i in 10..40) { (Row 'grown-heavy').first.frames[$i][2] = -1.0 } }
Try-Reduced 'frames that end before the two grew' 'does not show the frame of the change' { (Row 'regrow').changedAt = 1200 }
Try-Reduced 'a growth whose very frame nobody saw' 'nobody saw the armor in the frame 920' { $f = (Row 'grown-heavy').first; $f.frames = @($f.frames | Where-Object { $_[0] -ne 920 }) }
Try-Reduced 'a watch that ended before the bodies had grown' 'nobody saw the armor in the frame 962' { $f = (Row 'grown-heavy').first; $f.frames = @($f.frames | Where-Object { $_[0] -lt 962 }) }
Try-Reduced 'a later look that found no armor' 'looks found no sound armor' { (Row 'again-heavy').always.missed = 1 }
Try-Reduced 'another pair on the way back' 'reduce-again drew another pair' { foreach ($r in (Row 'reduce-again').frames) { $r[7] = 'other' } }
Try-Reduced 'a later ride of the pair on the way back' 'reduce-again drew another pair' { foreach ($r in (Row 'reduce-again').frames) { $r[8] = 2 } }
Try-Reduced 'bodies that stay small under the new sizes' 'in frame 920 the rider is drawn at 0.66, which is not on its way' { foreach ($r in (Row 'regrow').frames) { $r[4] = 0.66; $r[5] = 1.0 } }
Try-Reduced 'a way back in the frames of the way there' 'reduce-again went from frame 1900' { foreach ($r in (Row 'reduce-again').frames) { $r[0] -= 1000 }; (Row 'reduce-again').changedAt -= 1000 }
Try-Reduced 'bodies that vanish for a frame of the growth' 'is not on its way' { $r = (Row 'regrow').frames[22]; $r[4] = 0.0; $r[5] = 0.0 }
Try-Reduced 'a rider who stays small while the animal grows' 'the rider is drawn at 0.66, which is not on its way' { foreach ($i in 20..23) { (Row 'regrow').frames[$i][4] = 0.66 } }
Try-Reduced 'bodies that jump to the new size at once' 'before either body could move' { (Row 'regrow').sizes.riderDrawn = 1.0; (Row 'regrow').sizes.mountDrawn = 1.5152 }
Try-Reduced 'frames before the change that nobody handed on' 'regrow went from frame 900' { $r = Row 'regrow'; $r.frames = @($r.frames | Where-Object { $_[0] -eq 919 -or $_[0] -ge 920 }) + @(foreach ($i in 1028..1046) { $l = @($r.frames[-1]); $l[0] = $i; , $l }) }
Try-Reduced 'a change in the last frame' 'too little on one side' { $r = Row 'reduce-again'; $r.changedAt = 2027; $k = $r.frames[0]; foreach ($i in 20..126) { foreach ($c in 2..6) { $r.frames[$i][$c] = $k[$c] } } }
Try-Reduced 'a watch that began long before' 'the watch went from frame 898' { $f = (Row 'grown-heavy').first; $f.frames = @(foreach ($i in 890..899) { , @($i, 9.9, 0.594, 0) }) + @($f.frames) }
Try-Reduced 'a growth at which nobody looked' 'does not say what lasted' { (Row 'grown-heavy').always.looks = 0 }
Try-Reduced 'looks that all fell before and after the change' 'only 0 looks' { $a = (Row 'again-heavy').always; $a.at = @(1905, 2030); $a.looks = 2 }
Try-Reduced 'a rider nobody could read in the growth' 'a look that saw nothing' { (Row 'grown-heavy').motion.stands.unread = 1 }
Try-Reduced 'plate in the rider while they grow' 'the armor goes into the rider' { (Row 'grown-heavy').motion.stands.deepest = 0.2 }
Try-Reduced 'a leg in the armor all the way back' 'a leg is in the armor' { (Row 'again-heavy').always.legDeep = 0.12 }
Try-Reduced 'a rider who grew a frame before the animal' 'regrow, the sizes in frame 919' { (Row 'regrow').frames[19][2] = 'Medium' }
Try-Reduced 'a saddle on an animal too small for it' 'regrow, the saddle in frame 905' { (Row 'regrow').frames[5][6] = $true }
Try-Reduced 'armor that was gone while the two shrank' 'the frames around the way back: armor that was there' { foreach ($i in 10..40) { (Row 'again-heavy').first.frames[$i][2] = -1.0 } }
Try-Reduced 'a growth that says no frame' 'does not show the frame of the change' { (Row 'regrow').changedAt = $null }
Try-Reduced 'a growth watched from before the ride' 'did not begin in the saddle' { (Row 'grown-heavy').first.before = 899 }
Try-Reduced 'bodies that shrink for sixty frames while they grow' 'which is not on its way' { foreach ($i in 30..89) { $r = (Row 'regrow').frames[$i]; $r[4] -= 0.0031 * ($i - 29); $r[5] -= 0.0046 * ($i - 29) } }
Try-Reduced 'bodies that are at their new size in one frame' 'in frame 920 the rider is drawn at 1, which is not on its way' { foreach ($i in 20..127) { $r = (Row 'regrow').frames[$i]; $r[4] = 1.0; $r[5] = 1.5152 } }
Try-Reduced 'bodies that wait for a moment' 'in frame 930 the rider' { $f = (Row 'regrow').frames; foreach ($i in 30..127) { $f[$i][4] = $f[$i - 1][4]; $f[$i][5] = $f[$i - 1][5] } }
Try-Reduced 'an animal that stops short of its new size' 'the animal is drawn at 1.5' { foreach ($i in 83..127) { (Row 'regrow').frames[$i][5] = 1.5 } }
Try-Reduced 'a last frame that both records leave out' 'regrow went from frame 900 to 1028, and its frames from 900 to 1026' { $r = Row 'regrow'; $r.frames = @($r.frames | Select-Object -First 127); $f = (Row 'grown-heavy').first; $f.frames = @($f.frames | Where-Object { $_[0] -ne 1027 }) }
Try-Reduced 'a change that ends before both have settled' 'not yet settled' { $s = @($run.steps | Where-Object { $_.id -ceq 'regrow' })[0]; $s.done.f = 1022; $s.result.frames = @($s.result.frames | Select-Object -First 122) }
Try-Reduced 'one look told three times' 'two looks in the frame 960' { $a = (Row 'grown-heavy').always; $a.at = @(905, 916, 960, 960, 960, 1026); $a.looks = 6 }
Try-Reduced 'more times than looks' '2 looks, and 13 of them say when' { (Row 'grown-heavy').always.looks = 2 }
Try-Reduced 'two looks that were due and did not come' 'nobody looked between the frames 938 and 971' { $a = (Row 'grown-heavy').always; $a.at = @($a.at | Where-Object { $_ -notin 949, 960 }); $a.looks = 11 }
Try-Reduced 'looks that end before both have settled' 'nobody looked after both had settled' { $a = (Row 'grown-heavy').always; $a.at = @($a.at | Where-Object { $_ -lt 983 }); $a.looks = @($a.at).Count }
Try-Reduced 'a rider who was never small' 'regrow, the sizes before' { foreach ($i in 0..19) { (Row 'regrow').frames[$i][2] = 'Medium' } }
Try-Reduced 'a rider who falls off as the Bear shrinks' 'another pair or none' { (Row 'reduce-again').frames[40][7] = $null }
Try-Reduced 'a change nobody watched to its end' 'was not watched to its end' { (Row 'regrow').fault = 'InvalidOperationException: lost' }
Try-Reduced 'a Bear that was large all the time' 'its size' { (Of 'ridden-heavy').size = 'Large' }
Try-Reduced 'a Bear with a saddle too large for it' 'a saddle' { (Of 'ridden-medium').saddle.own = $true }
Try-Reduced 'a grown Bear without its saddle' 'grown-heavy, a saddle' { (Of 'grown-heavy').saddle.own = $false }
Try-Reduced 'a Bear that never struck' 'The riderMount did not strike' { $run.events = @($run.events | Where-Object { $_.by -cne 'riderMount' }) }
Try-Reduced 'an armor nobody took off' 'in the whole game' { (Row 'draw-off').service.parts = 1 }
Try-Reduced 'an armor made anew at every change' 'armors made' { (Row 'draw-off').service.builds = 7 }
# A neighbour beside the others: with the plan that has one.
if (Test-Path "$plans/barding-ondog.json") {
foreach ($a in 'dog','ridingdog','leopard') { $sound[$a] = Play "barding-on$a" }
function Try-Group([string]$What, [string]$Refusal, [scriptblock]$Change) { $a = 'ridingdog','dog','leopard' | Where-Object { "$Change" -cmatch "-$_'" } | Select-Object -First 1; Test-Plan "barding-on$a" $sound[$a] $What $Refusal $Change }
function Beside([string]$Id) { return @((Row $Id).others)[0] }
Try-Group 'a neighbour that changes with the Riding Dog' 'the neighbour at draw-heavy-ridingdog' { $o = Beside 'draw-heavy-ridingdog'; $o.style = 'Heavy/Plate'; $o.due = 'Heavy/Plate' }
Try-Group 'a neighbour whose armor goes with another Dog''s' 'the neighbour at draw-off-dog, armors' { (Beside 'draw-off-dog').count = 0; (Row 'draw-off-dog').service.parts = 1 }
Try-Group 'one color for two Dogs' 'share one material' { (Beside 'draw-light-dog').material = (Of 'draw-light-dog').material }
Try-Group 'the Riding Dog''s armor cut for the Dog that was dressed first' 'two dogs in light' { foreach ($x in 'light','medium','heavy') { (Of "draw-$x-ridingdog").back = @(0.0, 0.87, -0.06) }; $null = 'draw-light-ridingdog' }
Try-Group 'the Dog''s armor cut for the Riding Dog that was dressed first' 'two dogs in medium' { (Of 'draw-medium-dog').back = @(0.0, 0.87, 0.12) }
Try-Group 'a neighbour whose armor moves' 'its back' { (Beside 'after-heavy-dog').back = @(0.0, 0.87, 0.0) }
Try-Group 'another animal in the neighbour''s place' 'the neighbour, the animal' { (Of 'neighbour').unit = 'Dog1'; $null = 'draw-light-dog' }
Try-Group 'a neighbour nobody sees' 'the neighbour: wanted 1' { (Row 'ridden-heavy-dog').others = @() }
Try-Group 'the Riding Dog in the Dog''s armor' 'wears the armor of' { (Of 'draw-light-ridingdog').mesh = (Of 'neighbour').mesh }
Try-Group 'an armor on bones that do not fit' 'misfit-leopard, armors' { (Of 'misfit-leopard').count = 1 }
Try-Group 'an odd figure tried again and again' 'armors refused' { (Row 'misfit-over-leopard').service.refusals = 9; $null = 'back-leopard' }
Try-Group 'an armor that comes back only with the journey' 'next-leopard, armors' { (Of 'next-leopard').count = 0 }
Try-Group 'the next look at the same figure' 'did not fit' { (Of 'next-leopard').view = 5 }
Try-Group 'a figure that keeps its fault for ever' 'kept the figure' { (Of 'back-leopard').view = 5 }
Try-Group 'a suit that goes with its picture' 'the suit' { (Of 'unreadable-leopard').wears = $null }
Try-Group 'a suit that is worth nothing without its picture' 'its ac' { (Row 'unreadable-leopard').after.ac = 18 }
Try-Group 'a saddle that goes with the armor' 'its saddle' { (Of 'unreadable-leopard').saddle.own = $false }
Try-Group 'an armor that a journey leaves behind' 'back-leopard, armors in the whole game' { (Row 'back-leopard').service.parts = 3 }
Try-Group 'an armor lost on a journey' 'back-leopard, armors' { (Of 'back-leopard').count = 0 }
}
# The Mammoth: a seat of its own, and armor that is closed while nobody rides.
if (Test-Path "$plans/barding-onmammoth.json") {
$sound.mammoth = Play 'barding-onmammoth'; function Try-Mammoth([string]$What, [string]$Refusal, [scriptblock]$Change) { Test-Plan 'barding-onmammoth' $sound.mammoth $What $Refusal $Change }
Try-Mammoth 'a rider the armor pushes aside on the Mammoth' 'the seat on the mammoth: the rider sits 0.080 away' { @((Row 'seat-heavy-mammoth').seat)[0].seat.pelvis.x += 0.08 }
Try-Mammoth 'a seat that says nothing of where it is' 'does not say where on the animal' { $x = @((Row 'seat-heavy-mammoth').seat)[0]; $x.presentation = $x.presentation.Replace('none(no animated saddle)', 'bareback') }
Try-Mammoth 'a closed plate whose planted fault is none' 'does not find one panel that was sunk' { $x = (Row 'draw-heavy-mammoth').lies.sunk; $x.under = 0.093; $x.middle = 0.037; $x.far = 0.124 }
Try-Mammoth 'an uncut panel that is found at one leg alone' 'does not find a panel' { (Row 'after-medium-mammoth').rider.uncut.where = @{ LFoot = 3; RCalf = 35 } }
Try-Mammoth 'armor in the Mammoth''s rider' 'inside the rider' { (Row 'after-medium-mammoth').rider.worn.deep = 60 }
Try-Mammoth 'a closed back in the Mammoth''s first ridden frame' 'whose back is only 0 wide' { (Row 'ridden-light-mammoth').first.frames[0][2] = 0.0 }
Try-Mammoth 'a Mammoth with a hole in its back' 'the opening on the back' { (Of 'draw-heavy-mammoth').open = 0.95 }
}
"Barding, drawn on each animal: $($script:passed) checks passed."
