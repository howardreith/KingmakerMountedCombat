# Barding, Sprint 03, combat (docs/missions/barding/SPRINT-03-RULES.md). Offline: the readers of the two combat plans on made-up runs, and the numbers of a suit
# with the installed game's own classes. Not a game run: those are the plans themselves.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
foreach ($n in 'barding-combat','barding-turns') { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$n.json"))); Pass "$n is accepted as written" }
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
    $k.touch = 10 + (Dex $on) + $h.haste; $k.flatFooted = $k.ac - (Dex $on) - $h.haste; Add-Member -InputObject $k -NotePropertyName defense -NotePropertyValue ([pscustomobject]@{ blow = $k.ac; touch = $k.touch; brilliant = $k.ac - $h.mage - $(if ($on) { $kinds[$on][0] } else { 0 }) })
    return $k
}
function Blow([string]$Tag, [int]$Class) { return @{ step = "hit-$Tag"; k = 'roll'; by = "t-$Tag"; to = 'riderMount'; flatFooted = $false; bonus = 6; ac = $Class; hit = 18 -ge $Class; result = 'Shown' } }
function Ride([string]$Id, [double]$Pace) { return @{ id = $Id; do = 'move'; result = @{ walks = @(,@(,@(4.9, (4.9 / $Pace), 20, 40, 40))) } } }
function Charge([string]$Id, [double]$Distance, [double]$Range) { return @{ id = $Id; do = 'charge'; result = @{ acted = $Distance -le $Range; policy = $(if ($Distance -le $Range) { '' } else { 'TooFar' }); distance = $Distance; range = $Range } } }

Fresh; $s = @(); $e = @()
foreach ($row in @(@('leather', $L), @('breast', $B), @('plate', $F))) { $s += Act "stock-$($row[0])" 'Horse' 'stock' $row[1]; $w.money = [Math]::Max($w.money, $kinds[$row[1]][1]); $s += Act "buy-$($row[0])" 'Horse' 'buy' $row[1] }
$s += Act 'bare' 'Horse' 'look'; $s += Act 'leather' 'Horse' 'wear' $L; $s += Act 'breast' 'Horse' 'wear' $B; $s += Act 'plate' 'Horse' 'wear' $F; $s += @{ id = 'hit-plate'; do = 'attack'; result = @{} }; $e += Blow 'plate' 27
$s += Act 'off' 'Horse' 'off'; $s += @{ id = 'hit-bare'; do = 'attack'; result = @{} }; $e += Blow 'bare' 18
$h.dex = 10; $s += @((Act 'quick-plate' 'Horse' 'wear' $F), (Act 'quick-breast' 'Horse' 'wear' $B), (Act 'quick-off' 'Horse' 'off')); $h.dex = -1; $s += @((Act 'slow-plate' 'Horse' 'wear' $F), (Act 'slow-off' 'Horse' 'off')); $h.dex = 1
$h.mage = 4; $h.bark = 2; $s += @((Act 'warded-leather' 'Horse' 'wear' $L), (Act 'warded-plate' 'Horse' 'wear' $F)); $h.mage = 0; $h.bark = 0; $s += Act 'unwarded' 'Horse' 'look'
$h.haste = 1; $s += @((Act 'hasted-plate' 'Horse' 'look'), (Act 'hasted-off' 'Horse' 'off')); $h.haste = 0; $s += Act 'settled' 'Horse' 'look'
$h.base = 20; $s += @((Ride 'ride-bare' 2.0), (Charge 'charge-bare' 10.5 12.19), (Act 'short-plate' 'Horse' 'wear' $F), (Ride 'ride-plate' 1.52), (Charge 'charge-beyond' 10.5 9.1425), (Charge 'charge-within' 8.6 9.1425), (Act 'short-off' 'Horse' 'off')); $h.base = 50; $s += Act 'end' 'Horse' 'look'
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
Try-It 'a charge as far as without plate' 'The range went' { (Row 'charge-beyond').range = 12.19 }
Try-It 'a charge beyond the range' 'Beyond' { (Row 'charge-beyond').acted = $true }
Try-It 'a bare Horse that charges no farther than one in plate' 'The bare Horse charged' { (Row 'charge-bare').distance = 9.0 }
Try-It 'a penalty that stays behind' 'the bare Horse' { (Row 'end').after.speed -= 5 }
Try-It 'a suit that is gone' 'suits' { (Row 'end').after.suits = @((Row 'end').after.suits[0..1]) }

# ---- the turns
Fresh; $s = @(); $e = @(); $s += @((Act 'stock-breast' 'Horse' 'stock' $B), (Act 'buy-breast' 'Horse' 'buy' $B), (Act 'bare' 'Horse' 'look'))
function State([string]$Unit, [double]$X, $Actions, [bool]$Fight = $true) { return @{ unit = $Unit; combat = $Fight; life = 'Conscious'; at = @($X, 0, 0); actions = $Actions } }
function Step([string]$Id, [string]$Do, $Before, $After, $Result = @{}) { return @{ id = $Id; do = $Do; before = $Before; after = $After; result = $Result } }
function Pair([double]$X, $Rider, $Mount) { return @((State 'rider' $X $Rider), (State 'riderMount' $X $Mount)) }
foreach ($f in 'bare','breast','mount') {
    if ($f -ceq 'breast') { $s += Act 'breast' 'Horse' 'wear' $B }
    $full = @(0, 0, 0, 1); $cost = [Math]::Round(4 / $(if ($f -ceq 'bare') { 5.08 } else { 3.556 }), 4); $class = (Look 'Horse').ac
    $s += Step "turn-$f" 'wait' @() (Pair 0 $full $full); $s += Step "walk-$f" 'move' (Pair 0 $full $full) (Pair 4 $full @(0, $cost, 0, 1)) @{ gap = 0.1; orders = 1; walks = @(,@(,@(4.0, 0, 50, 40, 40))) }
    $s += Step "again-$f" 'wait' @() (Pair 4 $full $full); $s += Step "hit-$f" 'attack' @() (Pair 4 @(6, 0, 0, 1) @(6, 0, 0, 1)); foreach ($id in 'own','stop','blow') { $s += Step "$id-$f" 'x' @() @() }; $s += Step "next-$f" 'wait' @() (Pair 4 $full $full)
    foreach ($phase in 'start','act','end') { $e += @{ step = "walk-$f"; k = 'command'; type = 'UnitMoveTo'; unit = 'riderMount'; phase = $phase; command = 5; result = $(if ($phase -ceq 'end') { 'Success' } else { 'None' }); turn = @(3, 'rider', 'x') } }
    foreach ($who in @(@('rider', 4, 'hit'), @('riderMount', 6, 'own'), @('riderMount', 1, 'own'))) { $e += @{ step = "$($who[2])-$f"; k = 'roll'; by = $who[0]; to = "t-$f"; bonus = $who[1] } }
    $e += @{ step = "blow-$f"; k = 'roll'; by = "t-$f"; to = 'riderMount'; flatFooted = $false; ac = $class }; $e += @{ step = "blow-$f"; k = 'defense'; mount = 'riderMount'; attempted = $true; negated = $true; refusal = 'None' }
}
$s += @((Act 'worn' 'Horse' 'look'), (Act 'off' 'Horse' 'off')); $sound = @{ steps = $s; events = $e }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-turns' $sound $What $Refusal $Change }
function Of-Step([string]$Id) { return @($run.steps | Where-Object { $_.id -ceq $Id })[0] }
function Seen([string]$Step, [string]$Kind) { return @($run.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq $Kind }) }
Try-It 'a sound run' ''
Try-It 'a suit that costs no pace' 'The pace went' { @((Of-Step 'walk-breast').after)[1].actions[1] = 0.7874 }
Try-It 'a suit that slows twice' 'The pace went' { @((Of-Step 'walk-mount').after)[1].actions[1] = 1.6 }
Try-It 'a rider hindered by the mount''s suit' 'the rider''s attack bonus' { (Seen 'hit-breast' 'roll')[0].bonus -= 4 }
Try-It 'a mount hindered by its own suit' 'the riderMount''s attack bonus' { foreach ($x in (Seen 'own-breast' 'roll')) { $x.bonus -= 4 } }
Try-It 'a mount that did not strike' 'made no attack' { $run.events = @($run.events | Where-Object { $_.step -cne 'own-mount' }) }
Try-It 'a blow defended twice' 'The defense' { $run.events = @($run.events) + (Copy-Deep (Seen 'blow-breast' 'defense')[0]) }
Try-It 'a blow not defended' 'The defense' { (Seen 'blow-mount' 'defense')[0].negated = $false }
Try-It 'a blow past the suit' 'the armor class met' { (Seen 'blow-breast' 'roll')[0].ac -= 6 }
Try-It 'an action fewer in the suit' 'actions at again' { @((Of-Step 'again-breast').after)[0].actions[0] = 3 }
Try-It 'a second reaction for a mount that comes first' 'actions at next' { @((Of-Step 'next-mount').after)[1].actions[3] = 2 }
Try-It 'an attack that costs nothing in the suit' 'standard action after hit' { @((Of-Step 'hit-breast').after)[1].actions[0] = 0 }
Try-It 'a suit changed by the fights' 'after both fights' { (Row 'worn').after.ac -= 1 }

# ---- the numbers, with the game's own classes
& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The rules of the suits failed.' }
Write-Output "Barding combat: $($script:passed) checks passed."
