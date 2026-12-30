# Barding, Sprint 07, renderer (docs/missions/barding/SPRINT-07-ARMOR.md). Offline: the reader of the drawn-armor plan on made-up runs, and that no measure of the animal's body can take
# the drawn armor for its coat. The shapes and the surfaces themselves are in tests/BardingShapeTests.cs. Not a game run: that is the plan itself.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
$document = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-drawn.json")); Assert-KmcCavalierPlanDocument $document; Pass 'barding-drawn is accepted as written'
function Try-Document([string]$What, [string]$Refusal, [scriptblock]$Change) { $d = Copy-Deep $document; & $Change $d; Try-Reader $What $Refusal { Assert-KmcCavalierPlanDocument $d } }
Try-Document 'a plan that leaves the armor hidden' 'never draws armor again' { param($d) $d.steps = @($d.steps | Where-Object { $_.id -cnotin 'show','readable','unreadable' }) }
Try-Document 'a plan that draws in another way' 'unknown way' { param($d) @($d.steps | Where-Object { $_.id -ceq 'hide' })[0].by = 'gone' }
Try-Document 'a suit put on by hiding it' 'unknown way' { param($d) @($d.steps | Where-Object { $_.id -ceq 'wear-leather' })[0] | Add-Member by 'hidden' }

# ---- what the test host writes down, for a sound run
$M = '140991e7f20188d0db5b06a721749c8d'; $script:made = @{}; $script:puts = 0; $script:coats = 0; $script:hidden = $false; $script:broken = $false; $script:riding = $false; $script:shaped = $false
$look = @{ $L = 'Light/Leather'; $B = 'Medium/Mail'; $M = 'Medium/Mail'; $F = 'Heavy/Plate' }
function Drawing([string]$Unit) {
    $suit = $w.suits | Where-Object { $_.on -ceq $Unit } | ForEach-Object { $_.guid } | Select-Object -First 1; $due = $(if ($suit -and -not $script:hidden -and -not ($script:shaped -and $Unit -ceq 'Horse')) { $look[$suit] } else { $null })
    $d = @{ unit = $Unit; kind = $kindOf[$Unit]; frame = 1; wears = $suit; shaped = $script:shaped -and $Unit -ceq 'Horse'; due = $due; count = $(if ($due -and -not $script:broken) { 1 } else { 0 }); view = $(if ($Unit -ceq 'Horse') { 5 } else { 6 }); coat = @{ name = "$Unit coat"; points = 5000; mesh = $Unit.Length; armor = $false; material = 70 }; saddle = @{ own = $false; due = $false; tack = 1 } }
    if (-not $due -or $script:broken) { return $d }; $script:coats++
    $key = "$Unit $due $($script:riding -and $Unit -ceq 'Horse')"; if (-not $made.ContainsKey($key)) { $made[$key] = 100 + $made.Count }
    return $d + @{ style = $due; open = 1; points = 2000 + [int][char]$due[0]; mesh = $made[$key]; material = 900 + $script:coats; picture = "KMC_Barding_$($due.Split('/')[1])"; shader = 'Coat'; adopted = $true; seen = $true; layer = $true; bones = $true; marked = $true
        armorBox = @(-0.4, 0.5, -0.8, 0.4, 1.6, 0.6); coatBox = @(-0.45, 0, -1.2, 0.45, 2.2, 1.4) }
}
function Draw([string]$Id, [string]$Unit, [bool]$Pictures = $false) {
    $s = Act $Id $Unit 'draw'; $r = $s.result; $r.waited = 0.3; $r.drawn = Drawing $Unit; $r.others = @(Drawing $(if ($Unit -ceq 'Horse') { 'RidingDog' } else { 'Horse' }))
    $parts = [int]$r.drawn.count + [int](@($r.others)[0].count); $fits = $made.Count; $script:puts++
    $r.service = @{ attachments = $script:puts; builds = $fits; refusals = 0; fits = $fits; pictures = 3; lastFit = 40.5; parts = $parts; meshes = $fits; materials = 3; textures = 3 }
    if ($script:riding) {
        $r.seat = @{ skins = 1; lost = 0; triangles = 8000; points = 700; bones = @{ Pelvis = @(0, 1.7, 0); Head = @(0, 2.4, 0); L_foot = @(-0.4, 1.1, 0.1); R_foot = @(0.4, 1.1, 0.1) } }
        $r.rider = $(if ($r.drawn.count) { @{ bodies = 1; unread = 0; points = 2077; worn = @{ inside = 6; deep = 1; deepest = 0.021; at = @(0, 0, 0) }; swollen = @{ inside = 300; deep = 180; deepest = 0.11; at = @(0, 0, 0) } } } else { $null })
    } else { $r.rider = $null; $r.seat = $null }
    if ($Pictures) { $r.shots = Shots $Id 4 }
    return $s
}

New-World; $w.friends = 'RidingDog'; $w.units.RidingDog = @(14, 13, 12, 40, 1, 2, 3, 1); $w.training.RidingDog = @('None','Light'); $w.training.Horse = @('None','Light','Medium','Heavy'); $s = @(Draw 'bare' 'Horse' $true); $plate = 0
foreach ($x in @(@('leather', $L), @('breastplate', $B), @('magic', $M), @('plate', $F), @('other', $L))) { $s += @((Act "stock-$($x[0])" 'Horse' 'stock' $x[1]), (Act "buy-$($x[0])" 'Horse' 'buy' $x[1])) }
$s += @((Act 'wear-other' 'RidingDog' 'wear' $L), (Draw 'other' 'RidingDog' $true))
foreach ($x in @(@('leather', $L), @('breastplate', $B), @('plate', $F))) { $s += @((Act "wear-$($x[0])" 'Horse' 'wear' $x[1]), (Draw "draw-$($x[0])" 'Horse' $true)) }
$s += @((Act 'wear-magic' 'Horse' 'wear' $M), (Draw 'draw-magic' 'Horse'))
foreach ($x in @(@('leather', $L), @('breastplate', $B), @('plate', $F))) { $s += @((Act "wear-$($x[0])-again" 'Horse' 'wear' $x[1]), (Draw "draw-$($x[0])-again" 'Horse')) }
$script:riding = $true; $w.riding = $true; $s += @((Draw 'draw-ridden' 'Horse' $true), (Draw 'draw-ridden-on' 'Horse')); $script:hidden = $true; $s += Draw 'hide' 'Horse'; $script:hidden = $false; $s += Draw 'show' 'Horse'
$script:broken = $true; $s += Draw 'unreadable' 'Horse'; $script:broken = $false; $s += Draw 'readable' 'Horse'; $script:riding = $false; $w.riding = $false
$turn = Act 'shape' 'Horse' 'shape'; $script:shaped = $true; $turn.result.during = @{ drawn = Drawing 'Horse' }; $script:shaped = $false; $s += @($turn, (Draw 'draw-back' 'Horse'))
$grow = Act 'grow' 'Horse' 'grow'; $grow.result.during = @{ drawn = Drawing 'Horse' }; $s += @($grow, (Draw 'draw-grown' 'Horse'), (Act 'off' 'Horse' 'off'), (Draw 'draw-off' 'Horse'), (Draw 'other-still' 'RidingDog'), (Act 'off-other' 'RidingDog' 'off'), (Draw 'draw-nobody' 'RidingDog'))
$sound = @{ steps = $s; units = @{ rider = @{ id = 'Man' } } }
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
Try-Drawn 'an armor made anew for every ride' 'armors were made after' { (Row 'draw-nobody').service.builds = 40 }
Try-Drawn 'armor taken for the coat' 'armor taken for a coat' { (Of 'draw-ridden').coat.armor = $true }
Try-Drawn 'another coat under the armor' 'the coat''s mesh' { (Of 'draw-ridden').coat.mesh = 4 }
Try-Drawn 'a coat of another color' 'the coat''s material' { (Of 'draw-plate').coat.material = 71 }
Try-Drawn 'armor on bones of its own' 'draw-leather, bones' { (Of 'draw-leather').bones = $false }
Try-Drawn 'armor the fog does not know' 'draw-leather, adopted' { (Of 'draw-leather').adopted = $false }
Try-Drawn 'armor nobody sees' 'draw-ridden, seen' { (Of 'draw-ridden').seen = $false }
Try-Drawn 'a panel that stands far out' 'stands out of the animal' { (Of 'draw-plate').armorBox[0] = -0.9 }
Try-Drawn 'an armor for a doll' 'too small' { (Of 'draw-plate').armorBox = @(-0.1, 0.5, -0.1, 0.1, 0.8, 0.1) }
Try-Drawn 'a rider who sits higher in armor' 'away from where it is' { (Row 'draw-ridden-on').seat.bones.Pelvis[1] = 1.8 }
Try-Drawn 'a seat measured on the armor' 'the body the seat is measured on' { (Row 'draw-ridden-on').seat.triangles = 12000 }
Try-Drawn 'armor through the rider''s legs' 'are inside the rider' { (Row 'draw-ridden').rider.worn.deep = 90 }
Try-Drawn 'a spike in the rider' 'are inside the rider' { (Row 'draw-ridden').rider.worn.deepest = 0.2 }
Try-Drawn 'a question that finds nothing' 'does not find an armor' { (Row 'draw-ridden').rider.swollen.deep = 3 }
Try-Drawn 'armor drawn although it is switched off' 'hide, armors' { (Of 'hide').count = 1 }
Try-Drawn 'a hidden armor that protects no more' 'everything the suit gives' { foreach ($k in 'before','after') { (Row 'hide').$k.ac -= 9 } }
Try-Drawn 'a saddle that goes with the armor' 'the saddle' { (Of 'unreadable').saddle.own = $true }
Try-Drawn 'armor on another shape' 'armors on its other shape' { (Row 'shape').during.drawn.count = 1 }
Try-Drawn 'a grown Horse without its armor' 'the grown Horse' { (Row 'grow').during.drawn.count = 0 }
Try-Drawn 'a Riding Dog that changes with the Horse' 'the Riding Dog at draw-plate' { $o = @((Row 'draw-plate').others)[0]; $o.style = 'Heavy/Plate'; $o.due = 'Heavy/Plate' }
Try-Drawn 'one material for both animals' 'share one material' { @((Row 'draw-ridden').others)[0].material = (Of 'draw-ridden').material }
Try-Drawn 'armor that stays when the suit is off' 'draw-off, armors' { (Of 'draw-off').count = 1 }
Try-Drawn 'a part left in the game' 'armors in the whole game' { (Row 'draw-nobody').service.parts = 1 }
Try-Drawn 'a picture that failed' 'no four pictures' { @((Row 'draw-plate').shots)[1].sha256 = '' }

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
Write-Output "Barding, drawn: $($script:passed) checks passed."
