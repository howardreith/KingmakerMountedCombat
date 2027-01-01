# Barding, Sprint 03, combat (docs/missions/barding/SPRINT-03-RULES.md). Offline: the readers of the two combat plans on made-up runs, and the numbers of a suit
# with the installed game's own classes. Not a game run: those are the plans themselves.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
foreach ($n in 'barding-combat','barding-turns','barding-wards') { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$n.json"))); Pass "$n is accepted as written" }
# Without the feat the game rolls no defense, and the plan's third die stays unused.
if (-not @((ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-turns.json"))).steps | Where-Object { $_.do -ceq 'inject' -and $_.unit -ceq 'rider' -and $_.PSObject.Properties['fact'] -and $_.fact -ceq 'a7d2e94c6f1b4830b5c9e28d17f3a604' }).Count) { throw 'The rider of barding-turns has no Mounted Combat.' }

# ---- the Horse with everything that counts beside a suit
$most = @{ $L = 6; $B = 3; $F = 1 }; $h = $null; $plain = ${function:Look}
function Fresh { New-World; $w.training.Horse = @('None','Light','Medium','Heavy'); $script:h = @{ dex = 1; mage = 0; bark = 0; haste = 0; base = 50 } }
function Dex([string]$Guid) { if ($Guid) { return [Math]::Min($h.dex, $most[$Guid]) }; return $h.dex }
function Drag([string]$Unit, [string]$Guid) { if (-not $Guid -or -not $kinds[$Guid][3]) { return 0 }; return $(if ($h.base -ge 50) { -15 } elseif ($h.base -ge 30) { -10 } else { -5 }) }
function Sums([string]$Unit, [string]$Guid) { return @((17 + (Dex $Guid) + $h.bark + $h.haste + [Math]::Max($h.mage, $(if ($Guid) { $kinds[$Guid][0] } else { 0 }))), ($h.base + 30 * $h.haste + (Drag $Unit $Guid))) }
function Look([string]$Unit, [string]$Suit = '') {
    $k = & $plain $Unit $Suit; $on = $w.suits | Where-Object { $_.on -ceq $Unit } | ForEach-Object { $_.guid } | Select-Object -First 1; $n = Sums $Unit $on; $k.ac = $n[0]; $k.speed = $n[1]; $k.dexterity = $h.dex
    Gives $k $(if ($on) { $kinds[$on][0] } else { 0 }) (Drag $Unit $on) $(if ($on) { $kinds[$on][2] } else { 0 }); if ($h.mage) { $k.armor = @(@($k.armor) + $h.mage) }
    $k.touch = 10 + (Dex $on) + $h.haste; $k.flatFooted = $k.ac - (Dex $on) - $h.haste; Add-Member -InputObject $k -NotePropertyName defense -NotePropertyValue ([pscustomobject]@{ blow = $k.ac; touch = $k.touch; brilliant = $k.ac - $h.mage - $(if ($on) { $kinds[$on][0] } else { 0 }) })
    return $k
}
# What the suit itself gives, one by one, and how far a charge would go.
function Gives($Look, [int]$Armor, [int]$Speed, [int]$Check) {
    $g = @($(if ($Armor) { "AC $Armor" }), $(if ($Speed) { "Speed $Speed" })) + @($(if ($Check) { 'SkillMobility','SkillAthletics','SkillStealth' | ForEach-Object { "$_ $Check" } }))
    Add-Member -InputObject $Look -NotePropertyName given -NotePropertyValue @($g | Where-Object { $_ }) -Force; Add-Member -InputObject $Look -NotePropertyName chargeRange -NotePropertyValue ($Look.speed * 0.6096) -Force
}
function Blow([string]$Tag, [int]$Class) { return @{ step = "hit-$Tag"; k = 'roll'; by = "t-$Tag"; to = 'riderMount'; flatFooted = $false; bonus = 6; ac = $Class; hit = 18 -ge $Class; result = 'Shown' } }
function Ride([string]$Id, [double]$Pace) { return @{ id = $Id; do = 'move'; result = @{ walks = @(,@(,@(4.9, (4.9 / $Pace), 20, 40, 40))) } } }
function Charge([string]$Id, [double]$Distance, [double]$Range) { return @{ id = $Id; do = 'charge'; result = @{ acted = $Distance -le $Range; policy = $(if ($Distance -le $Range) { 'Mounted Charge is available.' } else { 'The charge target is farther than the maximum charge distance of 9.14 m.' }); distance = $Distance; range = $Range; circle = $Range + 0.8; breadth = 0.8 } } }

Fresh; $s = @(); $e = @()
foreach ($row in @(@('leather', $L), @('breast', $B), @('plate', $F))) { $s += Act "stock-$($row[0])" 'Horse' 'stock' $row[1]; $w.money = [Math]::Max($w.money, $kinds[$row[1]][1]); $s += Act "buy-$($row[0])" 'Horse' 'buy' $row[1] }
$s += Act 'bare' 'Horse' 'look'; $s += Act 'leather' 'Horse' 'wear' $L; $s += Act 'breast' 'Horse' 'wear' $B; $s += Act 'plate' 'Horse' 'wear' $F; $s += @{ id = 'hit-plate'; do = 'attack'; result = @{} }; $e += Blow 'plate' 27
$s += Act 'off' 'Horse' 'off'; $s += @{ id = 'hit-bare'; do = 'attack'; result = @{} }; $e += Blow 'bare' 18
$h.dex = 10; $s += @((Act 'quick-plate' 'Horse' 'wear' $F), (Act 'quick-breast' 'Horse' 'wear' $B), (Act 'quick-off' 'Horse' 'off')); $h.dex = -1; $s += @((Act 'slow-plate' 'Horse' 'wear' $F), (Act 'slow-off' 'Horse' 'off')); $h.dex = 1
$h.mage = 4; $h.bark = 2; $s += @((Act 'warded-leather' 'Horse' 'wear' $L), (Act 'warded-plate' 'Horse' 'wear' $F)); $h.mage = 0; $h.bark = 0; $s += Act 'unwarded' 'Horse' 'look'
$h.haste = 1; $s += @((Act 'hasted-plate' 'Horse' 'look'), (Act 'hasted-off' 'Horse' 'off')); $h.haste = 0; $s += Act 'settled' 'Horse' 'look'
$h.base = 20; $s += @((Ride 'ride-bare' 2.0), (Charge 'charge-bare' 10.5 12.192), (Act 'short-plate' 'Horse' 'wear' $F), (Ride 'ride-plate' 1.52), (Charge 'charge-beyond' 10.5 9.144), (Charge 'charge-within' 8.6 9.144), (Act 'short-off' 'Horse' 'off')); $h.base = 50; $s += Act 'end' 'Horse' 'look'
$sound = @{ steps = $s; events = $e }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-combat' $sound $What $Refusal $Change }
function Hit([string]$Tag) { return @($run.events | Where-Object { $_.step -ceq "hit-$Tag" })[0] }
Try-It 'a sound run' ''
Try-It 'plate that gives a point too much' 'the announced armor class' { Truly (Row 'plate') 'ac' 28 }
Try-It 'the game''s own ten feet from fifty' 'speed' { Truly (Row 'breast') 'speed' 40 }
Try-It 'a list that promises more than it holds' 'the announced armor class' { (Row 'leather').rows = @((Row 'leather').rows | ForEach-Object { $_ -replace 'AC \+2', 'AC +3' }) }
Try-It 'a check penalty counted twice' 'stealth' { (Row 'plate').after.stealth -= 6 }
Try-It 'a suit that stops a touch' 'touch' { (Row 'plate').after.defense.touch += 9 }
Try-It 'a suit that stops a brilliant weapon' 'a brilliant weapon' { (Row 'breast').after.defense.brilliant += 6 }
Try-It 'a quick Horse with all its dexterity in plate' 'dexterity in plate' { Truly (Row 'quick-plate') 'touch' 20 }
Try-It 'a quick Horse with too much of it in the breastplate' 'dexterity in the breastplate' { Truly (Row 'quick-breast') 'touch' 14 }
Try-It 'a suit that takes from the dexterity itself' 'the dexterity of the quick Horse' { (Row 'quick-plate').after.dexterity = 1 }
Try-It 'a blow at a flat-footed Horse in plate' '' { (Hit 'plate').flatFooted = $true; (Hit 'plate').ac = (Row 'plate').after.flatFooted }
Try-It 'a flat-footed Horse that still dodges' 'the Horse in plate' { (Hit 'plate').flatFooted = $true }
Try-It 'a list silent about plate that gains nothing' 'without a gain' { (Row 'quick-plate').rows = @((Row 'quick-plate').rows | ForEach-Object { $_ -replace 'no AC gain, ', '' }) }
Try-It 'mage armor on top of plate' 'the announced armor class' { Truly (Row 'warded-plate') 'ac' 33 }
Try-It 'natural armor that plate swallows' 'plate and natural armor' { foreach ($id in 'warded-leather','warded-plate') { foreach ($x in (Row $id).before, (Row $id).after) { $x.ac -= 2 }; (Row $id).sheet.ac = "$((Row $id).after.ac)" }; (Row 'warded-leather').before.ac += 2; Truly (Row 'warded-leather') 'ac' 24; (Row 'warded-leather').rows = @('Leather Barding: put on: no change'); (Row 'warded-plate').asked = @((Row 'warded-plate').asked | ForEach-Object { $_ -replace 'Class 24 to 29', 'Class 22 to 27' }) }
Try-It 'a hastened Horse slowed twice' 'the hastened Horse' { (Row 'hasted-plate').after.speed -= 15 }
Try-It 'haste that never came' 'not hastened' { (Row 'hasted-off').after.speed = 50 }
Try-It 'a blow at another number than the sheet' 'the Horse in plate' { (Hit 'plate').ac = 18 }
Try-It 'a blow that hits though it does not reach' 'against 27' { (Hit 'plate').hit = $true }
Try-It 'a ride as fast as without plate' 'three quarters' { (Row 'ride-plate').walks[0][0][1] = (Row 'ride-bare').walks[0][0][1] }
Try-It 'a charge as far as without plate' 'in plate, beyond is' { (Row 'charge-beyond').range = 12.192 }
Try-It 'ranges that are wrong in the same measure' 'The range without a suit' { (Row 'charge-bare').range = 12.8; (Row 'charge-beyond').range = 9.6; (Row 'charge-within').range = 9.6 }
Try-It 'a circle that is not the range' 'The circle in plate, within' { (Row 'charge-within').circle = 13 }
Try-It 'a target that was moved' 'The target in plate, within' { (Row 'charge-within') | Add-Member injectedLane 8.0 }
Try-It 'a charge refused for something else' 'was refused for' { (Row 'charge-beyond').policy = 'The way is blocked.' }
Try-It 'the game''s own ten feet in the charge from fifty' 'a charge would go' { (Row 'breast').after.chargeRange = 24.384 }
Try-It 'an armor bonus counted twice under another one' 'the two armor bonuses in plate' { (Row 'warded-plate').after.armor = @(4, 9, 9) }
Try-It 'a second armor bonus of the same suit' 'plate, what the suit gives' { $k = (Row 'plate').after; $k.given = @($k.given) + 'AC 9' }
Try-It 'the game''s own penalty left beside the right one' 'breast, what the suit gives' { $k = (Row 'breast').after; $k.given = @($k.given) + 'Speed -10' }
Try-It 'a check penalty twice on one skill' 'plate, what the suit gives' { $k = (Row 'plate').after; $k.given = @($k.given) + 'SkillStealth -6' }
Try-It 'a penalty that outlives the suit' 'without the suit, what the suit gives' { (Row 'off').after.given = @('Speed -15') }
Try-It 'natural armor a brilliant weapon ignores' 'a brilliant weapon against plate over mage armor' { (Row 'warded-plate').after.defense.brilliant -= 2 }
Try-It 'a charge beyond the range' 'Beyond' { (Row 'charge-beyond').acted = $true }
Try-It 'a bare Horse that charges no farther than one in plate' 'The target without a suit' { (Row 'charge-bare').distance = 9.0 }
Try-It 'a penalty that stays behind' 'the bare Horse' { (Row 'end').after.speed -= 5 }
Try-It 'a suit that is gone' 'suits' { (Row 'end').after.suits = @((Row 'end').after.suits[0..1]) }

# ---- the turns
Fresh; $s = @(); $e = @(); $s += @((Act 'stock-breast' 'Horse' 'stock' $B), (Act 'buy-breast' 'Horse' 'buy' $B), (Act 'bare' 'Horse' 'look'))
function State([string]$Unit, [double]$X, $Actions, [bool]$Fight = $true) { return @{ unit = $Unit; combat = $Fight; life = 'Conscious'; at = @($X, 0, 0); actions = $Actions } }
function Step([string]$Id, [string]$Do, $Before, $After, $Result = @{}) { return @{ id = $Id; do = $Do; before = $Before; after = $After; result = $Result } }
function Pair([double]$X, $Rider, $Mount) { return @((State 'rider' $X $Rider), (State 'riderMount' $X $Mount)) }
foreach ($f in 'bare','breast','mount') {
    if ($f -ceq 'breast') { $s += Act 'breast' 'Horse' 'wear' $B }
    $full = @(0, 0, 0, 1); $paid = @(6, 3, 0, 1); $late = @(3.6, 0.6, 3.6, 1); $n = @{ bare = 10; breast = 20; mount = 30 }[$f]; $cost = [Math]::Round(4 / $(if ($f -ceq 'bare') { 5.08 } else { 3.556 }), 4); $class = (Look 'Horse').ac; foreach ($id in 'spawn','end','done','theirs') { $s += Step "$id-$f" 'x' @() @() }
    $s += Step "turn-$f" 'wait' @() (Pair 0 $full $full); $s += Step "walk-$f" 'move' (Pair 0 $full $full) (Pair 4 $full @(0, $cost, 0, 1)) @{ gap = 0.1; orders = 1; walks = @(,@(,@(4.0, 0, 50, 40, 40))) }
    $s += Step "again-$f" 'wait' @() (Pair 4 $full $full); $s += Step "hit-$f" 'attack' @() (Pair 4 @(6, 0, 0, 1) $full); foreach ($id in 'own','stop') { $s += Step "$id-$f" 'x' @() (Pair 4 @(6, 0, 0, 1) $paid) }; $s += Step "blow-$f" 'attack' (Pair 4 $late $late) (Pair 4 $late $late); $s += Step "next-$f" 'wait' @() (Pair 4 @(0, 0, 6, 1) $full)
    foreach ($u in @(@('rider', 204), @('riderMount', $(if ($f -ceq 'mount') { 606 } else { 6 })), @("t-$f", 10))) { $e += @{ step = "spawn-$f"; k = 'init'; by = $u[0]; result = $u[1] } }
    foreach ($u in @('turn','rider','start'), @('turn','riderMount','start'), @('end','rider','end'), @('again','rider','start'), @('again','riderMount','start'), @('done','rider','end'), @('theirs',"t-$f",'start'), @('next',"t-$f",'end'), @('next','rider','start'), @('next','riderMount','start')) { $e += @{ step = "$($u[0])-$f"; k = 'turn'; unit = $u[1]; phase = $u[2] } }
    foreach ($u in @('hit','rider',@(6, 0, 0),1), @('own','riderMount',@(6, 3, 0),2), @('own','riderMount',@(6, 3, 0),2)) { $e += @{ step = "$($u[0])-$f"; k = 'command'; unit = $u[1]; phase = 'act'; type = 'MountedPairAttackCommand'; action = 'Standard'; command = 400 + $n + $u[3]; paid = $u[2] } }; $order = 400 + $n
    foreach ($phase in 'start','act','end') { $e += @{ step = "walk-$f"; k = 'command'; type = 'UnitMoveTo'; unit = 'riderMount'; phase = $phase; command = 5; result = $(if ($phase -ceq 'end') { 'Success' } else { 'None' }); turn = @(3, 'rider', 'x') } }
    foreach ($who in @(@('rider', 4, 'hit', 'Sword:1'), @('riderMount', 6, 'own', 'Bite:2'), @('riderMount', 1, 'own', 'Hoof:3'))) { $n++; $e += @{ step = "$($who[2])-$f"; k = 'roll'; id = $n; by = $who[0]; to = "t-$f"; bonus = $who[1] }; $e += @{ step = "$($who[2])-$f"; k = 'attack'; by = $who[0]; to = "t-$f"; weapon = $who[3]; roll = $n; order = $order + $(if ($who[0] -ceq 'rider') { 1 } else { 2 }) } }
    $e += @{ step = "blow-$f"; k = 'roll'; id = 90 + $n; by = "t-$f"; to = 'riderMount'; flatFooted = $false; ac = $class }; $e += @{ step = "blow-$f"; k = 'defense'; unit = 'rider'; by = "t-$f"; roll = 90 + $n; mount = 'riderMount'; attempted = $true; negated = $true; refusal = 'None' }
    $e += @{ step = "blow-$f"; k = 'skill'; by = 'rider'; stat = 'SkillMobility' }; $e += @{ step = "blow-$f"; k = 'buff+'; unit = 'rider'; buff = 'MountedCombatOwedBuff:0'; instance = 700 + $n }; $e += @{ step = "next-$f"; k = 'buff-'; unit = 'rider'; buff = 'MountedCombatOwedBuff:0'; instance = 700 + $n }
}
$s += @((Act 'worn' 'Horse' 'look'), (Act 'off' 'Horse' 'off')); $sound = @{ steps = $s; events = $e }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-turns' $sound $What $Refusal $Change }
function Of-Step([string]$Id) { return @($run.steps | Where-Object { $_.id -ceq $Id })[0] }
function Seen([string]$Step, [string]$Kind) { return @($run.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq $Kind }) }
Try-It 'a sound run' ''
Try-It 'a mount that pays half its way in every fight' 'The ride in the bare fight' { foreach ($f in 'bare','breast','mount') { $a = @((Of-Step "walk-$f").after)[1].actions; $a[1] = $a[1] / 2 } }
Try-It 'a suit that costs no pace' 'The ride in the breast fight' { @((Of-Step 'walk-breast').after)[1].actions[1] = 0.7874 }
Try-It 'a suit that slows twice' 'The ride in the mount fight' { @((Of-Step 'walk-mount').after)[1].actions[1] = 1.6 }
Try-It 'a rider hindered by the mount''s suit' 'the rider''s attack bonus' { (Seen 'hit-breast' 'roll')[0].bonus -= 4 }
Try-It 'a mount hindered by its own suit' 'the riderMount''s attack bonus' { foreach ($x in (Seen 'own-breast' 'roll')) { $x.bonus -= 4 } }
Try-It 'a mount that did not strike' 'made no attack' { $run.events = @($run.events | Where-Object { $_.step -cne 'own-mount' }) }
Try-It 'a blow defended twice' 'The defense' { $run.events = @($run.events) + (Copy-Deep (Seen 'blow-breast' 'defense')[0]) }
Try-It 'a blow not defended' 'The defense' { (Seen 'blow-mount' 'defense')[0].negated = $false }
Try-It 'a blow past the suit' 'the armor class met' { (Seen 'blow-breast' 'roll')[0].ac -= 6 }
Try-It 'an action fewer in the suit' 'actions at again' { @((Of-Step 'again-breast').after)[0].actions[0] = 3 }
Try-It 'an attack of opportunity more for a mount that comes first' 'attacks of opportunity at next' { @((Of-Step 'next-mount').after)[1].actions[3] = 2 }
Try-It 'an attack that costs nothing in the suit' 'the rider''s actions after hit' { @((Of-Step 'hit-breast').after)[0].actions[0] = 0 }
Try-It 'actions given back when the order stops, in all three fights' 'the mount''s actions after stop' { foreach ($f in 'bare','breast','mount') { @((Of-Step "stop-$f").after)[1].actions = $full } }
Try-It 'a mount that strikes without paying, in all three fights' 'the mount''s actions after own' { foreach ($f in 'bare','breast','mount') { foreach ($k in 'own','stop') { @((Of-Step "$k-$f").after)[1].actions = $full } } }
Try-It 'a second attack order' 'attack orders of the rider' { $k = Copy-Deep @(Seen 'hit-breast' 'command' | Where-Object { $_.unit -ceq 'rider' })[0]; $k.command = 999; $run.events = @($run.events) + $k }
Try-It 'a swing of another order' 'whose order the riderMount''s swings' { @(Seen 'own-mount' 'attack')[1].order = 999 }
Try-It 'a bite that is missing in one fight' 'the riderMount''s first weapon' { $id = @(Seen 'own-breast' 'attack')[0].roll; $run.events = @($run.events | Where-Object { -not ($_.step -ceq 'own-breast' -and $_.k -cin @('attack','roll') -and $(if ($_.k -ceq 'attack') { $_.roll } else { $_.id }) -eq $id) }) }
Try-It 'an order that cost a move action too' 'what the rider paid' { @(Seen 'hit-mount' 'command' | Where-Object { $_.unit -ceq 'rider' })[0].paid = @(6, 3, 0) }
Try-It 'a mount that rolled lower and still counts as first' 'Initiative in the mount fight' { @(Seen 'spawn-mount' 'init' | Where-Object { $_.by -ceq 'riderMount' })[0].result = 7 }
Try-It 'a second turn of the pair' 'the turns of the breast fight' { $run.events = @($run.events) + (Copy-Deep @(Seen 'again-breast' 'turn')[0]) }
Try-It 'a defense of another blow' 'whose blow was defended' { (Seen 'blow-breast' 'defense')[0].roll = 5 }
Try-It 'a defense nobody pays for, in all three fights' 'the rider''s next turn' { foreach ($f in 'bare','breast','mount') { @((Of-Step "next-$f").after)[0].actions = $full } }
Try-It 'a defense that costs an action at once' 'through the blow' { @((Of-Step 'blow-mount').after)[0].actions = @(6, 3, 6, 1) }
Try-It 'a debt that stays' 'when it was paid' { $run.events = @($run.events | Where-Object { -not ($_.step -ceq 'next-breast' -and $_.k -ceq 'buff-') }) }
Try-It 'a hoof hindered by the suit' 'with Hoof' { @(Seen 'own-breast' 'roll')[1].bonus -= 4 }
Try-It 'a suit changed by the fights' 'after both fights' { (Row 'worn').after.ac -= 1 }

# ---- magic, growth, a burden, the rider's shield, the step and the way to an attack
$offer = ${function:Offer}; function Offer([string]$Unit, [string]$Guid, [int]$Marks = 0) { return & $offer $Unit $Guid 0 }
$weights = @{ $L = 30; $B = 60 }; $six = $kinds[$B]; Fresh; foreach ($n in 'vest','grown','weak','shield') { $h[$n] = 0 }
# A weak Horse carries 24 pounds lightly, 47 as a medium load.
function Burden([string]$Guid) { $x = $(if ($Guid) { $weights[$Guid] } else { 0 }); return $(if (-not $h.weak -or $x -le 24) { 0 } elseif ($x -le 47) { 1 } else { 2 }) }
function Dex([string]$Guid) { return [Math]::Min($h.dex - $h.grown, [Math]::Min($(if ($Guid) { $most[$Guid] } else { 99 }), @(99, 3, 1)[(Burden $Guid)])) }
function Hinder([string]$Unit, [string]$Guid) { return [Math]::Min($(if ($Guid) { [int]$kinds[$Guid][2] } else { 0 }), @(0, -3, -6)[(Burden $Guid)]) }
function Sums([string]$Unit, [string]$Guid) { return @((17 + (Dex $Guid) + $h.vest + $h.grown + $(if ($w.riding) { $h.shield } else { 0 }) + $(if ($Guid) { $kinds[$Guid][0] } else { 0 })), ($h.base + [Math]::Min((Drag $Unit $Guid), @(0, -10, -10)[(Burden $Guid)]))) }
function Look([string]$Unit, [string]$Suit = '') {
    $k = & $plain $Unit $Suit; $on = $w.suits | Where-Object { $_.on -ceq $Unit } | ForEach-Object { $_.guid } | Select-Object -First 1; $n = Sums $Unit $on; $k.ac = $n[0]; $k.speed = $n[1]; $k.dexterity = $h.dex - $h.grown
    Gives $k $(if ($on) { $kinds[$on][0] } else { 0 }) (Drag $Unit $on) $(if ($on) { $kinds[$on][2] } else { 0 }); $k.touch = 10 + (Dex $on) - $h.grown; $k.flatFooted = $k.ac - (Dex $on); $k.size = $(if ($h.grown) { 'Huge' } else { 'Large' }); $load = Burden $on; Add-Member -InputObject $k -NotePropertyName load -NotePropertyValue @('Light','Medium','Heavy')[$load]
    foreach ($c in 'mobility','athletics','stealth') { $own = $(if ($on) { $kinds[$on][2] } else { 0 }); $k.$c += [Math]::Min($own, @(0, -3, -6)[$load]) - $own - 4 * $(if ($h.weak -and $c -ceq 'athletics') { 1 } else { 0 }) }
    Add-Member -InputObject $k -NotePropertyName defense -NotePropertyValue ([pscustomobject]@{ blow = $k.ac; touch = $k.touch; brilliant = $k.ac - $h.vest - $(if ($on) { $kinds[$on][0] } else { 0 }) }); return $k
}
$s = @(); $e = @(); foreach ($row in @(@('leather', $L), @('breast', $B))) { $s += Act "stock-$($row[0])" 'Horse' 'stock' $row[1]; $s += Act "buy-$($row[0])" 'Horse' 'buy' $row[1] }
$mark = Act 'mark' 'Horse' 'mark' $B; $x = @($w.suits | Where-Object { $_.guid -ceq $B })[0]; $x.marks = @('ArmorEnhancementBonus1:a9ea95c5e02f9b7468447bc1010fe152'); $kinds[$B] = @(7, $six[1], ($six[2] + 1)) + $six[3..4]; $mark.result.after = Look 'Horse' $B; $mark.result.thing = $x.id; $s += $mark
$s += @((Act 'bare' 'Horse' 'look'), (Act 'breast' 'Horse' 'wear' $B)); $h.vest = 5; $s += @{ id = 'vest'; do = 'inject'; result = @{ injected = $true; level = 20 } }; $s += Act 'vested' 'Horse' 'look'; $h.vest = 0; $s += Act 'unvested' 'Horse' 'look'
$h.grown = 1; $s += @((Act 'big' 'Horse' 'look'), (Act 'big-off' 'Horse' 'off'), (Act 'big-on' 'Horse' 'wear' $B)); $h.grown = 0; $s += @((Act 'small' 'Horse' 'look'), (Act 'small-off' 'Horse' 'off'))
$h.weak = 1; $s += @((Act 'weak' 'Horse' 'look'), (Act 'weak-leather' 'Horse' 'wear' $L), (Act 'weak-breast' 'Horse' 'wear' $B), (Act 'weak-off' 'Horse' 'off')); $h.weak = 0; $s += Act 'strong' 'Horse' 'look'
$h.shield = 2; $w.riding = $true; $s += Act 'guard-bare' 'Horse' 'look'; $w.riding = $false; $s += Act 'guard-breast' 'Horse' 'wear' $B; $w.riding = $true; $s += Act 'guarded' 'Horse' 'look'
$full = @(0, 0, 0, 1); $s += Step 'turn-step' 'wait' @() (Pair 5 $full $full); $s += Step 'step' 'move' @() @() @{ stepping = $true; orders = 1; stepped = @(1.4, 0.4, 0.4) }; $s += Step 'turn-near' 'wait' @() (Pair 3.7 $full $full)
$s += Step 'approach' 'attack' (Pair 3.7 $full $full) (Pair 7.256 @(6, 0, 0, 1) @(0, 1, 0, 1)) @{ acted = $true }; $e += @{ step = 'approach'; k = 'roll'; by = 'rider'; to = 't-foe'; bonus = 4 }
$w.riding = $false; $s += @((Act 'alone' 'Horse' 'look'), (Act 'off' 'Horse' 'off')); $kinds[$B] = $six; Set-Item function:Offer $offer; $sound = @{ units = @{ rider = @{ id = 'Man' }; riderMount = @{ id = 'Horse' } }; steps = $s; events = $e }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-wards' $sound $What $Refusal $Change }
Try-It 'a sound run' ''
foreach ($level in 0, 21, 2.5, 'high', $null, @(), @(, 20)) {
    $d = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-wards.json")); @($d.steps | Where-Object { $_.id -ceq 'vest' })[0].level = $level; $said = ''; try { Assert-KmcCavalierPlanDocument $d } catch { $said = $_.Exception.Message }
    if ($said -cnotlike '*no level from 1 to 20*') { throw "FAIL a spell of level ${level}: $said" }; Pass "barding-wards: a spell of level $(ConvertTo-Json -InputObject $level -Compress) is refused"
}
# No rule of this change may refuse a plan that was sound before it.
$all = @(Get-ChildItem -LiteralPath $plans -Filter *.json | Where-Object { $_.Name -cne 'manifest.json' }); foreach ($one in $all) { try { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($one.FullName))) } catch { throw "FAIL the plan $($one.BaseName): $($_.Exception.Message)" } }
Pass "all $($all.Count) plans are sound"
Try-It 'a spell without its caster''s level' 'the level the spell was cast at' { (Row 'vest').level = 0 }
Try-It 'a spell that gives nothing' 'the spell of +5' { (Row 'vested').after.ac -= 5 }
Try-It 'a suit whose magic does not count' 'the announced armor class' { Truly (Row 'breast') 'ac' 24 }
Try-It 'a spell that replaces the suit''s magic' 'the spell of +5' { (Row 'vested').after.ac -= 1 }
Try-It 'a spell that stops a brilliant weapon' 'a brilliant weapon against both' { (Row 'vested').after.defense.brilliant += 5 }
Try-It 'a spell that stays' 'the suit after the spell' { (Row 'unvested').after.ac += 5 }
Try-It 'growth that never came' 'did not grow' { foreach ($k in 'big','big-off') { (Row $k).after.size = 'Large' } }
Try-It 'a grown Horse slowed twice' 'speed of the grown Horse in the suit' { (Row 'big').after.speed -= 15 }
Try-It 'growth that stays in the suit' 'the suit after the growth' { (Row 'small').after.ac += 1 }
Try-It 'a list silent about the burden' 'the announced speed' { (Row 'weak-leather').rows = @((Row 'weak-leather').rows | ForEach-Object { $_ -replace ', speed -10', '' }) }
Try-It 'a list that still counts with the load of a moment ago' 'the list after the load has come' { $r = (Row 'weak-leather').shownThen; $r.list = @($r.list | ForEach-Object { $_ -replace 'speed -5', 'speed -15' }) }
Try-It 'a check penalty its magic does not ease' 'the suit on the grown Horse, what the suit gives' { $k = (Row 'big').after; $k.given = @($k.given | ForEach-Object { $_ -replace ' -3$', ' -4' }) }
Try-It 'a suit that gives its armor twice to a grown Horse' 'the suit on the grown Horse, what the suit gives' { $k = (Row 'big').after; $k.given = @($k.given) + 'AC 7' }
Try-It 'a burden and a suit added up' 'the announced speed' { Truly (Row 'weak-breast') 'speed' 25 }
Try-It 'a burden that is not there' 'the weak Horse in leather' { (Row 'weak-leather').after.load = 'Light' }
Try-It 'a burden that stays' 'the bare Horse' { (Row 'strong').after.load = 'Medium' }
Try-It 'a shield lost under the suit' 'suit and shield' { (Row 'guarded').after.ac -= 2 }
Try-It 'no shield at all' 'The shield gives' { (Row 'guard-bare').after.ac -= 2 }
Try-It 'a shorter step' 'The step covered' { (Row 'step').stepped = @(0.6, 0.2, 0.2) }
Try-It 'a step that is also a ride' 'otherwise than by its step' { (Row 'step').stepped[2] = 0.9 }
Try-It 'a way at the bare pace' 'the sheet says 35' { @((Of-Step 'approach').after)[1].actions[1] = 0.7 }
Try-It 'an approach without a blow' 'made no attack' { $run.events = @() }
Try-It 'a suit exchanged during the fight' 'the animal since its last step' { $k = (Row 'alone').before; $k.worn.id = 99; foreach ($s in @($k.suits)) { if ($s.worn) { $s.id = 99 } } }

# ---- the numbers, with the game's own classes
& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The rules of the suits failed.' }
Write-Output "Barding combat: $($script:passed) checks passed."
