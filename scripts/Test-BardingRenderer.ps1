# Barding, Sprint 07, renderer (docs/missions/barding/SPRINT-07-ARMOR.md). Offline: the reader of the drawn-armor plan on made-up runs, and that no measure of the animal's body can take
# the drawn armor for its coat. The shapes and the surfaces themselves are in tests/BardingShapeTests.cs. Not a game run: that is the plan itself.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
$document = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-drawn.json")); Assert-KmcCavalierPlanDocument $document; Pass 'barding-drawn is accepted as written'
function Try-Document([string]$What, [string]$Refusal, [scriptblock]$Change) { $d = Copy-Deep $document; & $Change $d; Try-Reader $What $Refusal { Assert-KmcCavalierPlanDocument $d } }
Try-Document 'a plan that leaves the armor hidden' 'looks at nothing' { param($d) $d.steps = @($d.steps | Where-Object { $_.id -cnotin 'show','readable','unreadable' }) }
Try-Document 'a plan that draws in another way' 'unknown way' { param($d) @($d.steps | Where-Object { $_.id -ceq 'hide' })[0].by = 'gone' }
Try-Document 'a count in the middle of a ride that is watched' 'only counts' { param($d) @($d.steps | Where-Object { $_.id -ceq 'draw-ridden-on' })[0] | Add-Member by 'count' }
Try-Document 'a figure looked at from the saddle' 'looks at nothing' { param($d) @($d.steps | Where-Object { $_.id -ceq 'draw-ridden-on' })[0] | Add-Member by 'figure' }
Try-Document 'a ride watched on foot' 'looks at nothing' { param($d) @($d.steps | Where-Object { $_.id -ceq 'draw-back' })[0] | Add-Member by 'watch' }
Try-Document 'armor hidden while the ride is watched' 'changes what is watched' { param($d) $d.steps = @($d.steps | Where-Object { $_.id -cne 'draw-ridden-on' }) }
Try-Document 'a plan that leaves the mod switched off' 'looks at nothing' { param($d) $d.steps = @($d.steps | Where-Object { $_.id -cne 'again' }) }
Try-Document 'a suit put on by hiding it' 'unknown way' { param($d) @($d.steps | Where-Object { $_.id -ceq 'wear-leather' })[0] | Add-Member by 'hidden' }

# ---- what the test host writes down, for a sound run
$M = '140991e7f20188d0db5b06a721749c8d'; $script:made = @{}; $script:puts = 0; $script:coats = 0; $script:hidden = $false; $script:broken = $false; $script:odd = $false; $script:refused = 0; $script:figure = 5; $script:riding = $false; $script:shaped = $false; $script:big = $false; $script:bleeds = $false
$look = @{ $L = 'Light/Leather'; $B = 'Medium/Mail'; $M = 'Medium/Mail'; $F = 'Heavy/Plate' }
function Drawing([string]$Unit) {
    $suit = $w.suits | Where-Object { $_.on -ceq $Unit } | ForEach-Object { $_.guid } | Select-Object -First 1; $due = $(if ($suit -and -not $script:hidden -and -not ($script:shaped -and $Unit -ceq 'Horse')) { $look[$suit] } else { $null })
    $d = @{ unit = $Unit; kind = $kindOf[$Unit]; frame = 1; wears = $suit; strays = 0; theirs = 0; size = $(if ($Unit -ceq 'Horse') { if ($script:big) { 'Huge' } else { 'Large' } } else { 'Medium' }); dead = $false; shaped = $script:shaped -and $Unit -ceq 'Horse'; due = $due; count = $(if ($due -and -not $script:broken -and -not ($script:odd -and $Unit -ceq 'Horse')) { 1 } else { 0 }); view = $(if ($Unit -ceq 'Horse') { $script:figure } else { 6 }); coat = @{ name = "$Unit coat"; points = 5000; mesh = $Unit.Length; armor = $false; material = 70 }; saddle = @{ own = $false; due = $false; tack = 1 } }
    if (-not $due -or $script:broken -or ($script:odd -and $Unit -ceq 'Horse')) { return $d }; $script:coats++
    $key = "$Unit $due "; if (-not $made.ContainsKey($key)) { $made[$key] = 100 + $made.Count }
    return $d + @{ style = $due; open = 1; points = 2000 + [int][char]$due[0]; mesh = $made[$key]; material = 900 + $script:coats; picture = "KMC_Barding_$($due.Split('/')[1])"; shader = 'Coat'; adopted = $true; seen = $true; layer = $true; bones = $true; marked = $true; blood = @{ coat = $script:bleeds -and $Unit -ceq 'Horse'; armor = $script:bleeds -and $Unit -ceq 'Horse' }
        armorBox = @(-0.4, 0.5, -0.8, 0.4, 1.6, 0.6); coatBox = @(-0.45, 0, -1.2, 0.45, 2.2, 1.4) }
}
function Draw([string]$Id, [string]$Unit, [bool]$Pictures = $false) {
    $s = Act $Id $Unit 'draw'; $r = $s.result; $r.waited = 0.3; $r.drawn = Drawing $Unit; $r.lies = $(if ($r.drawn.count) { Model-Lies } else { $null }); $r.others = @(Drawing $(if ($Unit -ceq 'Horse') { 'RidingDog' } else { 'Horse' }))
    $parts = [int]$r.drawn.count + [int](@($r.others)[0].count); $fits = $made.Count; $script:puts++
    $r.service = @{ attachments = $script:puts; builds = $fits; refusals = $script:refused; fits = $fits; pictures = 3; stained = 0; lastFit = 40.5; longest = 44.0; parts = $parts; renderers = $parts; meshes = $fits; materials = $fits + $parts; textures = 3 }
    if ($script:riding) {
        $r.seat = Model-Seat; $r.rider = $(if ($r.drawn.count) { Model-Rider } else { $null })
    } else { $r.rider = $null; $r.seat = $null }
    if ($Pictures) { $r.shots = Views $Id }
    return $s
}

New-World; $w.friends = 'RidingDog'; $w.units.RidingDog = @(14, 13, 12, 40, 1, 2, 3, 1); $w.training.RidingDog = @('None','Light'); $w.training.Horse = @('None','Light','Medium','Heavy'); $s = @(Draw 'bare' 'Horse' $true); $plate = 0
foreach ($x in @(@('leather', $L), @('breastplate', $B), @('magic', $M), @('plate', $F), @('other', $L))) { $s += @((Act "stock-$($x[0])" 'Horse' 'stock' $x[1]), (Act "buy-$($x[0])" 'Horse' 'buy' $x[1])) }
$s += @((Act 'wear-other' 'RidingDog' 'wear' $L), (Draw 'other' 'RidingDog' $true))
$s += @{ id = 'wound'; do = 'inject'; result = @{ before = 60; after = 1 } }; $script:bleeds = $true; $s += @((Act 'wear-leather' 'Horse' 'wear' $L), (Draw 'draw-leather' 'Horse' $true)); $script:bleeds = $false; $s += @{ id = 'heal'; do = 'inject'; result = @{ after = 60 } }
foreach ($x in @(@('breastplate', $B), @('plate', $F))) { $s += @((Act "wear-$($x[0])" 'Horse' 'wear' $x[1]), (Draw "draw-$($x[0])" 'Horse' $true)) }
$s += @((Act 'wear-magic' 'Horse' 'wear' $M), (Draw 'draw-magic' 'Horse'))
foreach ($x in @(@('leather', $L), @('breastplate', $B), @('plate', $F))) { $s += @((Act "wear-$($x[0])-again" 'Horse' 'wear' $x[1]), (Draw "draw-$($x[0])-again" 'Horse')) }
$script:riding = $true; $w.riding = $true; $s += @((Draw 'draw-ridden' 'Horse' $true), (Draw 'draw-ridden-on' 'Horse')); $s[-1].result.motion = Model-Motion 'stands','moves'; $s[-1].result.always = Model-Always; $s += @{ id = 'seat'; do = 'observe'; result = @{ seat = Model-Seated } }; $script:hidden = $true; $s += Draw 'hide' 'Horse'; $s += @{ id = 'seat-hidden'; do = 'observe'; result = @{ seat = Model-Seated } }; $script:hidden = $false; $s += Draw 'show' 'Horse'
$script:broken = $true; $s += Draw 'unreadable' 'Horse'; $script:broken = $false; $s += Draw 'readable' 'Horse'
$there = @{ riderShown = 9; riderClicks = 2; animalShown = 4; armorShown = $true }; $gone = @{ riderShown = 9; riderClicks = 2; animalShown = 0; armorShown = $false }
$s += Draw 'apart-ridden' 'Horse'; $s[-1].result.apart = @{ mounted = $true; before = $there; hidden = $gone; listed = $gone; theirs = 0; after = $there }; $script:riding = $false; $w.riding = $false
$s += Draw 'apart' 'Horse'; $s[-1].result.apart = @{ mounted = $false; before = $there; hidden = $gone; listed = $gone; theirs = 0; after = $there }
$script:hidden = $true; $s += Draw 'stop' 'Horse'; $s[-1].result.atOnce = 0; $script:hidden = $false; $s += Draw 'again' 'Horse'
$on = @{ there = $true; of = 'Horse'; count = 1; animal = 1; same = $true; seen = $true; bones = $true; ownMaterial = $true }; $s += Draw 'figure' 'Horse'; $s[-1].result.figure = @{ open = $on; without = @{ there = $true; of = 'Horse'; count = 0; animal = 0 }; with = $on; closed = @{ there = $false } }
$script:odd = $true; $script:refused = 1; $s += @((Draw 'misfit' 'Horse'), (Draw 'misfit-over' 'Horse')); $script:odd = $false; $script:figure = 7
$turn = Act 'shape' 'Horse' 'shape'; $script:shaped = $true; $turn.result.during = @{ drawn = Drawing 'Horse' }; $script:shaped = $false; $s += @($turn, (Draw 'draw-back' 'Horse'))
$script:big = $true; $grow = Act 'grow' 'Horse' 'grow'; $grow.result.during = @{ drawn = Drawing 'Horse' }; $script:big = $false; $s += @($grow, (Draw 'draw-grown' 'Horse'), (Act 'off' 'Horse' 'off'), (Draw 'draw-off' 'Horse'), (Draw 'other-still' 'RidingDog'), (Act 'off-other' 'RidingDog' 'off'), (Draw 'draw-nobody' 'RidingDog'))
$sound = @{ steps = $s; units = @{ rider = @{ id = 'Man' }; riderMount = @{ id = 'Horse' }; secondMount = @{ id = 'RidingDog' } } }
function Try-Drawn([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-drawn' $sound $What $Refusal $Change }
function Of([string]$Id) { return (Row $Id).drawn }
Try-Drawn 'a sound run' ''
Try-Drawn 'two armors on one Horse' 'draw-breastplate, armors' { (Of 'draw-breastplate').count = 2 }
Try-Drawn 'the armor of the suit before' 'the look it has' { (Of 'draw-plate').style = 'Medium/Mail' }
Try-Drawn 'magic that gives another shape' 'the magic breastplate' { (Of 'draw-magic').mesh = 5 }
Try-Drawn 'leather and mail of one shape' 'has the points' { (Of 'draw-breastplate').points = (Of 'draw-leather').points }
Try-Drawn 'a new armor for a suit worn before' 'worn again, its mesh' { (Of 'draw-leather-again').mesh = 9 }
Try-Drawn 'surfaces that pile up' 'all suits worn again, textures' { (Row 'draw-plate-again').service.textures = 6 }
Try-Drawn 'armors that pile up unseen' 'armors in the whole game' { foreach ($k in 'draw-plate','draw-plate-again') { (Row $k).service.parts = 3 } }
Try-Drawn 'an armor made anew for every ride' 'draw-nobody, builds' { (Row 'draw-nobody').service.builds = 40 }
Try-Drawn 'shapes that are kept unseen' 'draw-grown, fits' { (Row 'draw-grown').service.fits = 9 }
Try-Drawn 'materials that pile up' 'materials for' { (Row 'draw-back').service.materials = 30 }
Try-Drawn 'a drawn armor without its mark' 'without a mark' { (Row 'draw-back').service.renderers = 3 }
Try-Drawn 'the other animal in the Horse''s place' 'the grown Horse, the animal' { (Row 'grow').during.drawn.unit = 'RidingDog' }
Try-Drawn 'an animal that did not grow' 'its size' { (Row 'grow').during.drawn.size = 'Large' }
Try-Drawn 'another kind of animal' 'the kind of animal' { (Of 'draw-back').kind = $kindOf.RidingDog }
Try-Drawn 'the look of a suit that is not worn' 'the suit' { (Of 'draw-back').wears = $L }
Try-Drawn 'an armor that floats' 'off the coat' { (Row 'draw-plate').lies.worn = (Row 'draw-plate').lies.lifted }
Try-Drawn 'an armor inside the body' 'under the coat' { (Row 'draw-plate').lies.worn = (Row 'draw-plate').lies.pressed }
Try-Drawn 'one plate that stands off' 'off the coat' { (Row 'draw-back').lies.worn[4].far = 0.3 }
Try-Drawn 'a question that finds no floating armor' 'an armor that was lifted' { (Row 'draw-back').lies.lifted = (Row 'draw-back').lies.worn }
Try-Drawn 'an armor nobody measured' 'how the armor lies' { (Row 'draw-back').lies = $null }
Try-Drawn 'the rider''s parts in the Horse''s lists after the ride' 'another''s parts' { (Of 'apart').strays = 9 }
Try-Drawn 'a rider who vanishes with the Horse' 'riderShown, hidden' { (Row 'apart').apart.hidden.riderShown = 0 }
Try-Drawn 'a rider nobody can click any more' 'riderClicks, hidden' { (Row 'apart').apart.hidden.riderClicks = 0 }
Try-Drawn 'an armor that stays when the Horse is hidden' 'the hidden Horse' { (Row 'apart').apart.hidden.armorShown = $true }
Try-Drawn 'a rider who vanishes with the Horse they ride' 'apart-ridden, riderShown, hidden' { (Row 'apart-ridden').apart.hidden.riderShown = 0 }
Try-Drawn 'a rider who vanishes when the hidden Horse makes its lists anew' 'apart-ridden, riderClicks, listed' { (Row 'apart-ridden').apart.listed.riderClicks = 0 }
Try-Drawn 'a rider whose materials fade with the Horse' 'apart-ridden, the rider''s parts' { (Row 'apart-ridden').apart.theirs = 2 }
Try-Drawn 'the rider''s parts in the Horse''s lists on the ride' 'another''s parts' { (Of 'draw-ridden-on').theirs = 9 }
Try-Drawn 'one panel that sank into the animal' 'panel 3 is under the coat' { (Row 'draw-plate').lies.panels[3].under = 0.7 }
Try-Drawn 'one panel that hangs in the air' 'panel 4 lies' { (Row 'draw-plate').lies.panels[4].middle = 0.3 }
Try-Drawn 'a question that finds no single sunken panel' 'one panel that was sunk' { (Row 'draw-back').lies.sunk.under = 0.1 }
Try-Drawn 'a question that finds no single loose panel' 'one panel that was loose' { $x = (Row 'draw-back').lies.loose; $x.middle = 0.02; $x.far = 0.05 }
Try-Drawn 'a piece the coat lies over' 'the coat covers 0.9 of piece 4' { (Row 'draw-plate').lies.covered[4] = 0.9 }
Try-Drawn 'a question that finds no piece under the coat' 'does not find a piece' { (Row 'draw-back').lies.concealed = 0.4 }
Try-Drawn 'a question nobody asked of the coat' 'what the coat covers' { (Row 'draw-back').lies.covered = @() }
Try-Drawn 'a piece the coat covers at every step of the ride' 'at every ''moves''' { (Row 'draw-ridden-on').motion.moves.lasts.covered = 0.8 }
Try-Drawn 'a knee in the armor at every step, and out of it at rest' 'at every ''moves''' { (Row 'draw-ridden-on').motion.moves.lasts.leg = 20 }
Try-Drawn 'a piece the coat covers through the whole ride' 'all the while' { (Row 'draw-ridden-on').always.covered = 0.6 }
Try-Drawn 'a blow nobody looked at' 'the blows that were looked at' { $run.events = @([pscustomobject]@{ step = 'ride'; k = 'attack'; by = 'riderMount'; n = 7 }) }
Try-Drawn 'a game that shows no blood' '' { (Row 'draw-leather').drawn.blood.coat = $false; (Row 'draw-leather').drawn.blood.armor = $false }
Try-Drawn 'blood that stays on the leather' 'blood on the coat and the armor' { (Row 'draw-leather-again').drawn.blood.armor = $true }
Try-Drawn 'blood in what the service keeps' 'kept materials' { (Row 'draw-leather').service.stained = 1 }
Try-Drawn 'a bleeding Horse in clean leather' 'its coat and its armor' { (Row 'draw-leather').drawn.blood.armor = $false }
Try-Drawn 'panels nobody measured' 'how each panel lies' { (Row 'draw-back').lies.panels = @() }
Try-Drawn 'one panel that swings away on the ride' 'leaves the coat' { (Row 'draw-ridden-on').motion.moves.panel = 0.33 }
Try-Drawn 'a hem that flies on the ride' 'leaves the coat' { (Row 'draw-ridden-on').motion.moves.far = 0.5 }
Try-Drawn 'a panel in the animal at every look' 'all the while' { (Row 'draw-ridden-on').always.buried = 0.8 }
Try-Drawn 'a knee in the armor at every look' 'a leg is in the armor' { (Row 'draw-ridden-on').always.leg = 31 }
Try-Drawn 'a knee deep in the armor at every look' 'a leg is in the armor' { (Row 'draw-ridden-on').always.legDeep = 0.079 }
Try-Drawn 'an armor that was gone for a moment' 'looks at which there was no armor' { (Row 'draw-ridden-on').always.missed = 1 }
Try-Drawn 'armor that outlives the mod' 'right after switching off' { (Row 'stop').atOnce = 1 }
Try-Drawn 'the armor of another animal that outlives the mod' 'switched off, parts' { (Row 'stop').service.parts = 1 }
Try-Drawn 'a figure in the armor of before' 'without, armors' { (Row 'figure').figure.without.count = 1 }
Try-Drawn 'a figure that stays bare' 'with, armors' { (Row 'figure').figure.with.count = 0 }
Try-Drawn 'a figure in the bones of the Horse' 'with, bones' { (Row 'figure').figure.with.bones = $false }
Try-Drawn 'the figure of another animal' 'open, the figure' { (Row 'figure').figure.open.of = 'RidingDog' }
Try-Drawn 'armor taken for the coat' 'armor taken for a coat' { (Of 'draw-ridden').coat.armor = $true }
Try-Drawn 'another coat under the armor' 'the coat''s mesh' { (Of 'draw-ridden').coat.mesh = 4 }
Try-Drawn 'a coat of another color' 'the coat''s material' { (Of 'draw-plate').coat.material = 71 }
Try-Drawn 'armor on bones of its own' 'draw-leather, bones' { (Of 'draw-leather').bones = $false }
Try-Drawn 'armor the fog does not know' 'draw-leather, adopted' { (Of 'draw-leather').adopted = $false }
Try-Drawn 'armor nobody sees' 'draw-ridden, seen' { (Of 'draw-ridden').seen = $false }
Try-Drawn 'a panel that stands far out' 'stands out of the animal' { (Of 'draw-plate').armorBox[0] = -0.9 }
Try-Drawn 'an armor for a doll' 'too small' { (Of 'draw-plate').armorBox = @(-0.1, 0.5, -0.1, 0.1, 0.8, 0.1) }
Try-Drawn 'a rider who sits higher in armor' 'the rider sits 0.100 away' { $x = @((Row 'seat').seat)[0]; $x.presentation = $x.presentation.Replace('2.2040', '2.3040') }
Try-Drawn 'a Horse that sways with its rider' '' { $x = @((Row 'seat').seat)[0]; $x.presentation = $x.presentation.Replace('0.2810', '0.1810').Replace('0.4754', '0.3754'); foreach ($b in 'Pelvis','L_foot','R_foot') { (Row 'draw-ridden-on').seat.bones.$b[2] -= 0.1 } }
Try-Drawn 'a foot that armor lifts' 'away from where it is' { (Row 'draw-ridden-on').seat.bones.L_foot[1] = 1.2 }
Try-Drawn 'a seat nobody measured' 'where on the animal the rider sits' { @((Row 'seat-hidden').seat)[0].presentation = 'seatGeometry={unavailable}' }
Try-Drawn 'a rider who is not in the saddle' 'no sound seat' { @((Row 'seat').seat)[0].mounted = $false }
Try-Drawn 'a seat measured on the armor' 'the body the seat is measured on' { (Row 'draw-ridden-on').seat.triangles = 12000 }
Try-Drawn 'armor through the rider''s legs' 'are inside the rider' { (Row 'draw-ridden').rider.worn.deep = 90 }
Try-Drawn 'a spike in the rider' 'are inside the rider' { (Row 'draw-ridden').rider.worn.deepest = 0.2 }
Try-Drawn 'a question that finds nothing at the left leg' 'does not find a panel' { $x = (Row 'draw-ridden').rider.uncut.where; $x.LCalf = 3; $x.LThigh = 0 }
Try-Drawn 'a seat measured on nothing' 'no body was measured' { foreach ($k in 'draw-ridden-on','hide') { (Row $k).seat.points = 0 } }
Try-Drawn 'a seat measured on fewer points' 'the body the seat is measured on, points' { (Row 'show').seat.points = 600 }
Try-Drawn 'a ride nobody watched' 'nobody looked while' { (Row 'draw-ridden-on').motion.PSObject.Properties.Remove('moves') }
Try-Drawn 'a plate that swings through the leg on the ride' 'goes into the rider' { (Row 'draw-ridden-on').motion.moves.deepest = 0.12 }
Try-Drawn 'armor drawn although it is switched off' 'hide, armors' { (Of 'hide').count = 1 }
Try-Drawn 'a hidden armor that protects no more' 'everything the suit gives' { foreach ($k in 'before','after') { (Row 'hide').$k.ac -= 9 } }
Try-Drawn 'a saddle that goes with the armor' 'the saddle' { (Of 'unreadable').saddle.own = $true }
Try-Drawn 'armor on another shape' 'armors on its other shape' { (Row 'shape').during.drawn.count = 1 }
Try-Drawn 'a grown Horse without its armor' 'the grown Horse' { (Row 'grow').during.drawn.count = 0 }
Try-Drawn 'a Riding Dog that changes with the Horse' 'the Riding Dog at draw-plate' { $o = @((Row 'draw-plate').others)[0]; $o.style = 'Heavy/Plate'; $o.due = 'Heavy/Plate' }
Try-Drawn 'one material for both animals' 'share one material' { @((Row 'draw-ridden').others)[0].material = (Of 'draw-ridden').material }
Try-Drawn 'armor that stays when the suit is off' 'draw-off, armors' { (Of 'draw-off').count = 1 }
Try-Drawn 'a part left in the game' 'draw-nobody, parts' { (Row 'draw-nobody').service.parts = 1 }
Try-Drawn 'a picture that failed' 'no picture from the front' { @((Row 'draw-plate').shots)[1].sha256 = '' }
Try-Drawn 'a missing picture' 'no picture from the play' { (Row 'draw-plate').shots = @((Row 'draw-plate').shots | Select-Object -First 3) }
Try-Drawn 'pictures of the ride for those of the Horse' 'no picture from the side' { foreach ($x in @((Row 'draw-ridden').shots)) { $x.name = $x.name.Replace('barding-draw-ridden', 'ride-live1') } }
Try-Drawn 'one picture four times' 'one picture twice' { foreach ($x in @((Row 'draw-plate').shots)) { $x.sha256 = 'c' * 64 } }
Try-Drawn 'pictures of the ride beside its own' '' { (Row 'draw-ridden').shots = @((Row 'draw-ridden').shots) + @([pscustomobject]@{ name = 'bareback-ride-live1'; sha256 = 'e' * 64; error = $null }) }
Try-Drawn 'an armor drawn on bones that do not fit' 'misfit, armors' { (Of 'misfit').count = 1 }
Try-Drawn 'the Riding Dog stripped with the Horse' 'misfit, parts in the whole game' { (Row 'misfit').service.parts = 0 }
Try-Drawn 'an armor that is refused again and again' 'armors refused' { (Row 'misfit-over').service.refusals = 2 }
Try-Drawn 'a suit that is worth nothing on a figure that does not fit' 'everything the suit gives' { (Row 'misfit').after.ac = 11 }
Try-Drawn 'a Horse that keeps the figure that did not fit' 'kept the figure' { (Of 'draw-back').view = 5 }

# ---- every measure of an animal's body passes the drawn armor over
$source = Join-Path $PSScriptRoot '../src/KingmakerMountedCombat'
function Text([string]$File) { return [IO.File]::ReadAllText((Join-Path $source $File)) }
foreach ($p in @(@('Integration/RidingDogTackService.cs', 'BodyRenderer\([\s\S]{0,900}?IsBarding'), @('Diagnostics/RuntimeAutomationHost.BarebackMesh.cs', 'PlanMountSkins\([\s\S]{0,900}?IsBarding'), @('Diagnostics/RuntimeAutomationHost.BarebackPlan.cs', 'PlanMountSurface\(UnitEntityData[\s\S]{0,1500}?IsBarding'))) {
    if ((Text $p[0]) -cnotmatch $p[1]) { throw "$($p[0]) measures the drawn armor with the animal." }; Pass "$($p[0]) passes the drawn armor over"
}
# Any new place in the mod that goes through an animal's skinned renderers must be looked at; those that are there have been.
$known = [ordered]@{}
foreach ($f in Get-ChildItem -LiteralPath $source -Recurse -Filter '*.cs' | Where-Object { $_.FullName -cnotlike '*\Diagnostics\*' }) { $n = [regex]::Matches([IO.File]::ReadAllText($f.FullName), 'GetComponentsInChildren<SkinnedMeshRenderer>').Count; if ($n) { $known[$f.Name] = $n } }
$list = @($known.Keys | Sort-Object | ForEach-Object { "$_=$($known[$_])" }) -join ' '; $script:places = $list
Same 'BardingAppearanceService.cs=1 MountSaddleService.cs=2 RidingDogTackService.cs=1' $list 'places in the mod that go through skinned renderers'; Pass 'no other place in the mod reads an animal''s renderers'
# ---- where a mounted animal's lists and the mod's switch are seen to
foreach ($p in @(@('Integration/KingmakerMountedPairRuntime.cs', 'riderAttachmentLease\.Restore\(\);[\s\S]{0,700}?MountViewParts\.Parted\(mountView, ', 'a parting makes the animal''s lists anew'),
    @('CompositionRoot.cs', 'void DisableRemainingServices\(\)[\s\S]{0,1200}?bardingAppearance\.Show\(false\);', 'switching the mod off takes the drawn armor off'), @('CompositionRoot.cs', 'void EnableRemainingServices\(\)[\s\S]{0,1200}?bardingAppearance\.Show\(true\);', 'switching it on draws it again'))) {
    if ((Text $p[0]) -cnotmatch $p[1]) { throw "Not so any more: $($p[2])." }; Pass $p[2]
}
Write-Output "Barding, drawn: $($script:passed) checks passed."
