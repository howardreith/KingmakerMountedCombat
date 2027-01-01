# Barding, Sprint 04, saddler (docs/missions/barding/SPRINT-04-COMMERCE.md). Offline: what a plan may do on a journey, the reader of the capital survey on made-up runs, and
# that the seller who was looked for and not built is nowhere in the product. Not a game run: that is the plan barding-capital itself.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
function Plan-Of { return ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-capital.json")) }
function Refused([string]$What, [string]$Refusal, [scriptblock]$Change) {
    $plan = Plan-Of; & $Change; $said = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $said = $_.Exception.Message }
    if ([string]$said -cnotlike "*$Refusal*") { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }; Pass $What
}
function Without([string[]]$Ids) { $plan.steps = @($plan.steps | Where-Object { $Ids -cnotcontains $_.id }) }
Assert-KmcCavalierPlanDocument (Plan-Of); Pass 'barding-capital is accepted as written'
Refused 'a journey in the saddle' 'needs a party on foot' { Without 'foot' }
Refused 'a journey in the middle of turns' 'needs a party on foot' { $plan.steps = @($plan.steps | ForEach-Object { if ($_.id -ceq 'village') { [pscustomobject]@{ id = 'turns'; do = 'mode'; turnBased = $true } }; $_ }) }
Refused 'a plan that travels and saves' 'needs a party on foot' { $plan.steps += [pscustomobject]@{ id = 'saved'; do = 'save' } }
Refused 'a journey to anywhere' 'goes to no area' { @($plan.steps | Where-Object { $_.id -ceq 'village' })[0].preset = 'c394f1716ecdb2f418f725be32e99828' }
Refused 'a way home that leads elsewhere' 'goes to no area' { @($plan.steps | Where-Object { $_.id -ceq 'home' })[0].enter = 'c394f1716ecdb2f418f725be32e99828' }
Refused 'a journey nobody comes home from' "away from the plan's own area" { Without 'home' }
Refused 'an end in the capital' 'does not lead home' { Without 'home','back','mount-again','ridden','foot-again','off' }
Refused 'a square at home' 'looks at no square' { Without 'village' }
Refused 'a walk to somebody else' 'looks at no square' { @($plan.steps | Where-Object { $_.id -ceq 'village-smith' })[0].at = 'trader' }

# ---- the survey
New-World; $w.training.Horse = @('None','Light'); $at = @(1.0, 0.0, 1.0); $id = 'c49315fe499f0e5468af6f19242499a2'; $village = '0eed7a8820af0c549a7eee0a6bd1feb9'; $stone = '1544f37490679e4459c458199ed47240'
function Trip([string]$Id, [string]$From, [string]$To) { return @{ id = $Id; do = 'travel'; result = @{ injected = $true; from = $From; to = $To; area = $To; autoSave = 'None'; loads = 1; writes = 0; seconds = 20.0 } } }
function Person([string]$Name) { return @{ id = "u-$Name"; name = $Name; at = $at; conscious = $true; hostile = $false; dialog = $true; joined = $false; distance = 1.8 } }
function Square([string]$Id, [string]$Area, [bool]$Irlene) {
    return @{ id = $Id; do = 'square'; result = @{ injected = $true; square = @{ area = $Area; capital = $true; kingdom = $true; player = $at; group = @('man'); smith = @(, (Person 'Verdel')); trader = @(, (Person 'Hassuf')); irlene = @(if ($Irlene) { Person 'Irlene' })
        place = @(, $at); horses = @(, $at); smithTable = $true; tried = 30; spots = @(, @{ at = $at; irlene = 2.5; nearest = 2.0; horse = 6.0 }) } } }
}
function Walk([string]$Id) { return @{ id = $Id; do = 'square'; result = @{ injected = $true; start = $at; goal = $at; end = $at; result = 'Success'; left = 0.2; seconds = 12.0; shots = @(Shots $Id 1) } } }
$s = @((Act 'stock' 'Horse' 'stock' $L), (Act 'buy' 'Horse' 'buy' $L), (Act 'wear' 'Horse' 'wear' $L), (Act 'leaving' 'Horse' 'look'))
foreach ($stop in @(@('village', $id, $village), @('stone', $village, $stone))) { $n = $stop[0]; $s += @((Trip $n $stop[1] $stop[2]), (Square "$n-square" $stop[2] $false), (Walk "$n-spot"), (Walk "$n-smith"), (Square "$n-irlene" $stop[2] $true)) }
$s += @((Trip 'home' $stone $id), (Act 'back' 'Horse' 'look')); $w.riding = $true; $s += Act 'ridden' 'Horse' 'look'; $w.riding = $false; $s += Act 'off' 'Horse' 'off'; $sound = @{ steps = $s }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-capital' $sound $What $Refusal $Change }
Try-It 'a sound survey' ''
Try-It 'an arrival in the other square' 'village, the journey' { (Row 'village').area = $stone }
Try-It 'a journey that saved' 'saves and loads' { (Row 'stone').writes = 1 }
Try-It 'a square without its smith' 'village, smiths' { (Row 'village-square').square.smith = @() }
Try-It 'a smith who does not talk' 'not to be spoken to' { @((Row 'stone-square').square.smith)[0].dialog = $false }
Try-It 'a smith with other goods' 'his own table' { (Row 'stone-square').square.smithTable = $false }
Try-It 'a smith nobody gets to' 'm short' { (Row 'village-smith').left = 4.0 }
Try-It 'a walk that ended out of earshot' 'm from the smith' { @((Row 'stone-irlene').square.smith)[0].distance = 2.6 }
Try-It 'another smith at the end of the walk' 'the smith after the walk' { @((Row 'village-irlene').square.smith)[0].id = 'somebody' }
Try-It 'a walk that broke off' 'the walk to him' { (Row 'village-smith').result = 'Interrupt' }
Try-It 'no room near Irlene' 'no free place' { (Row 'village-square').square.spots = @() }
Try-It 'a place on top of a horse' 'm from somebody' { @((Row 'stone-irlene').square.spots)[0].nearest = 0.4 }
Try-It 'Irlene before her shop' 'before her shop' { (Row 'stone-square').square.irlene = @(, (Copy-Deep (Person 'Irlene'))) }
Try-It 'Irlene who never came' 'stone, Irlene' { (Row 'stone-irlene').square.irlene = @() }
Try-It 'a suit lost on the journey' 'its suit at home' { (Row 'back').after.worn = $null }
Try-It 'the rider''s own armor lost on the journey' 'home' { $a = (Row 'back').after; $a.armors = @($a.armors | Where-Object { [string]$_.on -cne 'Man' }) }

# ---- the saddler who is tried in isolation: what her plan may do, and its reader on made-up runs
function Plan-Of { return ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-saddler.json")) }
Assert-KmcCavalierPlanDocument (Plan-Of); Pass 'barding-saddler is accepted as written'
Refused 'a saddler before anybody looked for her spot' 'no saddler there' { Without 'village-square' }
Refused 'a saddler who comes twice' 'no saddler there' { $plan.steps = @($plan.steps | ForEach-Object { $_; if ($_.id -ceq 'village-saddler') { [pscustomobject]@{ id = 'twice'; do = 'square'; saddler = $true } } }) }
Refused 'a trade with a saddler who is not there' 'no saddler there' { Without 'stone-saddler' }
Refused 'a trade with another seller' 'no saddler there' { @($plan.steps | Where-Object { $_.id -ceq 'first-shelf' })[0].seller = 'trader' }
Refused 'a saddler at home' 'looks at no square' { Without 'village' }
Refused 'a saddler who comes and trades in one step' 'no single thing' { Add-Member -InputObject @($plan.steps | Where-Object { $_.id -ceq 'village-saddler' })[0] trade 'shelf' }
New-World; $w.training.Horse = @('None','Light'); $w.money = 20000; $plate = $F; $S1 = '5be12256ce91e8322911a0c8d7a3d1b9'; $KmcTables[0] = Digest @(); $near = @{ at = $at; irlene = 2.5; nearest = 2.0; horse = 3.0 }
$plain = ${function:Look}; function Look([string]$Unit, [string]$Suit = '') { $k = & $plain $Unit $Suit; if ($k.worn -and $k.pet) { $e = $KmcSuits[([string]$k.worn.item -split ':')[-1]][3]; $k.worn.marks = @(if ($e) { "ArmorEnhancementBonus${e}:$($KmcMagic[$e])" }) }; foreach ($x in @($k.suits) + @($k.stocked)) { if ($x) { $e = $KmcSuits[([string]$x.item -split ':')[-1]][3]; $x.marks = @(if ($e) { "ArmorEnhancementBonus${e}:$($KmcMagic[$e])" }) } }; return $k }
foreach ($g in $L,$L,'1a933910cf6030989a79e3e27a467754','1a933910cf6030989a79e3e27a467754','78d27fca6e096596e89cf22056b5d743','78d27fca6e096596e89cf22056b5d743',$B,$B,$plate,$plate,$S1,'140991e7f20188d0db5b06a721749c8d','464f3a69800f5f1fc8ce193608eca1e1','2093ef9a7dd679e8054f3ff4c7de02ee') { $w.next++; $w.stock += @{ guid = $g; id = $w.next; on = $null; marks = @() } }
function Deal([string]$Id, [string]$Act, [string]$Suit = '') {
    $row = Act $Id 'Man' $Act $Suit; $row.do = 'square'; if ($Suit) { $row.result.name = $KmcSuits[$Suit][0] }
    $row.result.talk = @{ from = 20.0; near = 2.5; clicked = $true; orders = 1; dialog = 'ac28c9be28a239d0993aba4224b472e6'; speaker = 'mara'; smith = 'mara'; goods = @{ reached = $true }; cue = 'bffd7aeb1b889aa309d18701ca526b24'; end = @{ reached = $true } }
    if ($Act -ceq 'shelf') { $row.result.Remove('left'); $row.result.others = @{ kinds = 0; rows = @(); missing = @() } }; return $row
}
function Mara([string]$Name) { return @{ id = "$Name-saddler"; do = 'square'; result = @{ injected = $true; spot = $near; ownTable = $true; count = 1; saddler = @{ id = 'mara'; name = 'Mara Venn'; at = $at; conscious = $true; hostile = $false; dialog = $true; joined = $true; distance = 12.0 } } } }
$s = @((Act 'leaving' 'Horse' 'look'), (Trip 'village' $id $village), (Square 'village-square' $village $false), (Mara 'village'), (Deal 'first-shelf' 'shelf'), (Deal 'buy-heavy' 'buy' $plate), (Deal 'buy-last-one' 'buy' $plate), (Deal 'buy-magic' 'buy' $S1), (Deal 'sell-back' 'sell' $S1), (Deal 'buy-again' 'buy' $S1), (Deal 'sell-again' 'sell' $S1), (Deal 'village-shelf' 'shelf'),
    (Square 'village-irlene' $village $true), (Deal 'beside-irlene' 'shelf'), (Trip 'stone' $village $stone), (Square 'stone-square' $stone $false), (Mara 'stone'), (Deal 'stone-shelf' 'shelf'), (Deal 'buy-sold' 'buy' $S1), (Square 'stone-irlene' $stone $true), (Deal 'last-shelf' 'shelf'), (Trip 'home' $stone $id), (Act 'back' 'Horse' 'look'), (Act 'wear' 'Horse' 'wear' $S1), (Act 'off' 'Horse' 'off'))
$sound = @{ steps = $s }
function Try-Her([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-saddler' $sound $What $Refusal $Change }
Try-Her 'a sound visit to her' ''
Try-Her 'two saddlers' 'saddlers' { (Row 'stone-saddler').count = 2 }
Try-Her 'a saddler who sells from somebody else''s table' 'her own table' { (Row 'village-saddler').ownTable = $false }
Try-Her 'a saddler nobody can talk to' 'not to be spoken to' { (Row 'village-saddler').saddler.dialog = $false }
Try-Her 'a saddler far from any horse' 'm from a horse' { (Row 'stone-saddler').spot.horse = 30.0 }
Try-Her 'the smith''s talk in her place' 'the talk' { (Row 'buy-heavy').talk.dialog = '4a5fb1e37cf69544f8cdd6ae50a2972a' }
Try-Her 'somebody else who answers' 'who speaks' { (Row 'buy-again').talk.speaker = 'irlene' }
Try-Her 'goods that are no suits' 'goods of the game' { (Row 'first-shelf').others.kinds = 16 }
Try-Her 'a suit sold back that she lost' 'the traded suit before' { $r = Row 'buy-again'; $r.before.stocked = @($r.before.stocked | Where-Object { [string]$_.item -cnotlike "*:$S1" }) }
Try-Her 'a shelf filled up in the town' 'from beside-irlene to stone-shelf, his shelf' { (Row 'stone-shelf').before.stocked = @((Row 'stone-shelf').before.stocked) + (Copy-Deep @{ item = "Suit:$plate"; id = 900; count = 2; marks = @() }) }
Try-Her 'Irlene who never came' 'Irlene' { (Row 'stone-irlene').square.irlene = @() }
Try-Her 'a window that stayed open' 'the window closed' { (Row 'sell-back').left = $false }
Try-Her 'a suit lost on the way home' 'the suits at home' { (Row 'back').after.suits = @((Row 'back').after.suits | Select-Object -Skip 1) }

# ---- she stands in no ordinary game. The capital's own smith sells the suits (supply): no person, talk or spawner of the mod's own may be in the product outside its test host, nor be in a save.
$product = @(Get-ChildItem (Join-Path $PSScriptRoot '../src/KingmakerMountedCombat') -Recurse -Filter '*.cs' | Where-Object { $_.FullName -cnotmatch '[\\/](Diagnostics|obj|bin)[\\/]' })
$sellers = 'UnitSpawner|ForceSpawn|SpawnUnit|BlueprintDialog|BlueprintCue|BlueprintAnswer|StartTrade|AddSharedVendor|AddVendorItems'
if ($product.Count -lt 50) { throw 'The product was not found.' }; foreach ($file in $product) { if ([IO.File]::ReadAllText($file.FullName) -cmatch 'PrototypeSaddler|687590347d14a9aa43ac6c64708cf46f') { throw "$($file.Name) knows the saddler who is only tried." }; if ([IO.File]::ReadAllText($file.FullName) -cmatch $sellers) { throw "$($file.Name) has a seller of its own: $($Matches[0])." } }
Pass "no seller of the mod's own in $($product.Count) files of the product"
$steps = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.BardingTravel.cs'))
if (@([regex]::Matches($steps, 'fixtureAdmission\.Depart\(')).Count -ne 1 -or $steps.IndexOf('fixtureAdmission.Depart(') -gt $steps.IndexOf('SetupState()')) { throw 'A journey changes the campaign before the run is admitted to it.' }; Pass 'no journey outside an admitted plan run'
"Barding saddler: $($script:passed) checks passed."
