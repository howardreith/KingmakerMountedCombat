# Barding, Sprint 04, supply (docs/missions/barding/SPRINT-04-COMMERCE.md). Offline: the smith's rows and deliveries with the installed game's own classes, the rules of the shop
# plan, and its reader on made-up runs. Not a game run: that is the plan barding-supply itself.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
function Refused([string]$What, [string]$Refusal, [scriptblock]$Change) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-supply.json")); & $Change; $said = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $said = $_.Exception.Message }
    if ([string]$said -cnotlike "*$Refusal*" -or ($null -ne $said -and -not $Refusal)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }; Pass $What
}
function Step([string]$Id) { return @($plan.steps | Where-Object { $_.id -ceq $Id })[0] }
Refused 'barding-supply is accepted as written' '' { }
Refused 'a purchase of nothing' 'no single thing' { (Step 'buy-light').PSObject.Properties.Remove('item') }
Refused 'a shelf of one suit' 'no single thing' { Add-Member -InputObject (Step 'first-shelf') item $L }
Refused 'a chapter that is none' 'no single thing' { (Step 'third').chapter = 6 }
Refused 'a victory before the war' 'no single thing' { $x = Step 'victory'; $rest = @($plan.steps | Where-Object { $_.id -cne 'victory' }); $plan.steps = @(foreach ($r in $rest) { if ($r.id -ceq 'war') { $x }; $r }) }
Refused 'a war that is not won' 'no single thing' { (Step 'victory').won = $false }
Refused 'a trade and a walk at once' 'no single thing' { Add-Member -InputObject (Step 'first-shelf') at 'smith' }
Refused 'a trade by another name' 'no single thing' { (Step 'first-shelf').trade = 'gift' }
Refused 'a trade at home' 'looks at no square' { $plan.steps = @($plan.steps | Where-Object { $_.id -cne 'village' }) }

$errands = Get-KmcPlanErrands (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-supply.json"))).steps; $talks = @($errands.Keys | Where-Object { $errands[$_] -ceq 'main:UnitInteractWithUnit' })
if ($talks.Count -ne $errands.Count -or $talks.Count -ne 15 -or $errands.ContainsKey('third') -or $errands.ContainsKey('victory') -or $errands.ContainsKey('home')) { throw "FAIL the orders of the shop plan: $($talks.Count) of $($errands.Count)" }; Pass 'a visit to the smith is one order of the main character, a chapter and a journey none'
$errands = Get-KmcPlanErrands (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-capital.json"))).steps; if (@($errands.Values | Where-Object { $_ -cne 'main:UnitMoveTo' }).Count -or -not $errands.Count) { throw 'FAIL the orders of the survey' }; Pass 'a walk across the square is one walk of the main character'

# ---- the shop
New-World; $w.training.Horse = @('None','Light'); $home0 = 'c49315fe499f0e5468af6f19242499a2'; $village = '0eed7a8820af0c549a7eee0a6bd1feb9'; $stone = '1544f37490679e4459c458199ed47240'
$deliveries = 0; function Come([string[]]$Guids) { if ($Guids.Count -eq 4) { $script:deliveries++ }; foreach ($g in $Guids) { $w.next++; $script:w.stock += @{ guid = $g; id = $w.next; on = $null; marks = @() } } }
$plate = $F; $studded = '1a933910cf6030989a79e3e27a467754'; $chain = '78d27fca6e096596e89cf22056b5d743'; $studded5 = '6b2234dd3b0bf60c9b7c2c371f6c96a6'; $breast2 = 'b13fcc277e2441a5ffb36d003bf9ea1b'
$plain = ${function:Look}; function Look([string]$Unit, [string]$Suit = '') { $k = & $plain $Unit $Suit; if ($k.worn -and $k.pet) { $g = ([string]$k.worn.item -split ':')[-1]; $k.worn.marks = @(if ($KmcSuits[$g][3]) { "ArmorEnhancementBonus$($KmcSuits[$g][3]):$($KmcMagic[$KmcSuits[$g][3]])" }) }; foreach ($x in @($k.suits) + @($k.stocked)) { if ($x) { $e = $KmcSuits[([string]$x.item -split ':')[-1]][3]; $x.marks = @(if ($e) { "ArmorEnhancementBonus${e}:$($KmcMagic[$e])" }) } }; return $k }
function Deal([string]$Id, [string]$Act, [string]$Suit = '') {
    if ($Act -ceq 'buy') { $w.money = [Math]::Max($w.money, $kinds[$Suit][1]) }
    $row = Act $Id 'Man' $Act $Suit; $row.do = 'square'; if ($Suit) { $row.result.name = $KmcSuits[$Suit][0] }
    $row.result.talk = @{ from = 20.0; near = 2.5; clicked = $true; orders = 1; dialog = '4a5fb1e37cf69544f8cdd6ae50a2972a'; speaker = 'smith'; smith = 'smith'; goods = @{ reached = $true }; cue = '1ee0a3b7fbb8c434c8e7c98e43849db0'; end = @{ reached = $true } }; $row.result.received = Remembered $script:deliveries; if ($Act -ceq 'shelf') { $row.result.Remove('left'); $row.result.others.kinds = 16 }; return $row
}
function Trip([string]$Id, [string]$To) { return @{ id = $Id; do = 'travel'; result = @{ area = $To; autoSave = 'None'; writes = 0 } } }
function Begin([string]$Id) { return @{ id = $Id; do = 'square'; result = @{ was = 'None'; is = 'Started' } } }
$better = @('53e859268b33afad169a1474b1aa0653',$breast2,'db33640e24e63539be9ec990739c9dc5','4e62cdaed22c203b2ab8f1c67f597e21'), @('b2f8995b1ea94be4f526dbb7b4ea383a','da97c92b5073976ad9e2037611d7c348','41578dd782d10d293291e378b8a222cc','5e2bfd4d6c9b09574cf967a5118ca7a0'),
    @('d272b21b7dfaa90f113d846e0587cd85','3754e12f254eec709e10362e81bf24c2','7182cea3c11ba7f27e4e99cba695c448','4e68fc8c10049c05a963abaa47249a37'), @($studded5,'c262ab8edbd96f6839b62e477abbc3bd','6643dc56cebf0d7aa26e2b613bbc5b7a','c8fbf93d233c3685fb7bb8c9feec6682')
Come $L,$L,$studded,$studded,$chain,$chain,$B,$B,$plate,$plate,'5be12256ce91e8322911a0c8d7a3d1b9','140991e7f20188d0db5b06a721749c8d','464f3a69800f5f1fc8ce193608eca1e1','2093ef9a7dd679e8054f3ff4c7de02ee'
$KmcTables[16] = $KmcTables[84] # the made-up smith has the made-up goods
function Remembered([int]$Deliveries) {
    $smith = '7de959347266092448d8a72089ef9778'; $was = [ordered]@{ $L = 2; '1a933910cf6030989a79e3e27a467754' = 2; '78d27fca6e096596e89cf22056b5d743' = 2; $B = 2; $plate = 2; '5be12256ce91e8322911a0c8d7a3d1b9' = 1; '140991e7f20188d0db5b06a721749c8d' = 1; '464f3a69800f5f1fc8ce193608eca1e1' = 1; '2093ef9a7dd679e8054f3ff4c7de02ee' = 1 }
    for ($i = 0; $i -lt $Deliveries; $i++) { "$smith had $(('2b015e7e5f67cd3d5b51066fc4680123','bb35fb4b160eb2d7a8147609099ec8dc','775d57a3fbbe93b94beab5198968a3d6','6b84bc7074f970567f411ce6babe02fc')[$i])"; foreach ($g in $better[$i]) { $was[$g] = 1 } }
    foreach ($g in $was.Keys) { "$smith knows ${g}x$($was[$g])" }; "f720440559fc00949900bfa1575196ac knows ${L}x2"
}
$s = @((Act 'leaving' 'Horse' 'look'), (Trip 'village' $village), (Deal 'first-shelf' 'shelf'), (Deal 'buy-light' 'buy' $L), (Deal 'buy-medium' 'buy' $B), (Deal 'buy-heavy' 'buy' $plate), (Deal 'buy-last-one' 'buy' $plate), (Begin 'third'))
Come $better[0]; $s += @((Deal 'third-shelf' 'shelf'), (Deal 'buy-magic' 'buy' $breast2), (Deal 'sell-back' 'sell' $L), (Deal 'village-shelf' 'shelf'), (Trip 'stone' $stone), (Deal 'stone-shelf' 'shelf'), (Begin 'fourth'))
Come $better[1]; $s += @((Deal 'fourth-shelf' 'shelf'), (Begin 'war')); Come $better[2]; $s += @((Deal 'war-shelf' 'shelf'), @{ id = 'victory'; do = 'square'; result = @{ was = 'None'; is = 'Completed'; quest = 'Started' } }); Come $better[3]; $s += @((Deal 'victory-shelf' 'shelf'), (Deal 'buy-best' 'buy' $studded5), (Deal 'last-shelf' 'shelf'), (Trip 'home' $home0), (Act 'back' 'Horse' 'look'), (Act 'wear-light' 'Horse' 'wear' $studded5), (Act 'off' 'Horse' 'off'))
$sound = @{ steps = $s }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-supply' $sound $What $Refusal $Change }
function Shelf-Of([string]$Id, [string]$Guid) { return @((Row $Id).shelf | Where-Object { [string]$_.item -clike "*:$Guid" })[0] }
Try-It 'a sound run' ''
Try-It 'a delivery the campaign does not remember' 'the deliveries he has had' { (Row 'third-shelf').received = @((Row 'third-shelf').received | Where-Object { $_ -cnotlike '* had *' }) }
Try-It 'a delivery it remembers twice' 'the deliveries he has had' { $r = Row 'fourth-shelf'; $r.received = @($r.received | ForEach-Object { $_ -creplace 'bb35fb4b160eb2d7a8147609099ec8dc', '2b015e7e5f67cd3d5b51066fc4680123' }) }
Try-It 'the last delivery in the place of the first' 'the deliveries he has had' { $r = Row 'third-shelf'; $r.received = @($r.received | ForEach-Object { $_ -creplace '2b015e7e5f67cd3d5b51066fc4680123', 'bb35fb4b160eb2d7a8147609099ec8dc' }) }
Try-It 'a delivery of his that Oleg had' 'the deliveries he has had' { $r = Row 'third-shelf'; $r.received = @($r.received | ForEach-Object { $_ -creplace '^7de959347266092448d8a72089ef9778 had', 'f720440559fc00949900bfa1575196ac had' }) }
Try-It 'a suit that was bought out and forgotten' 'what the campaign remembers' { $r = Row 'third-shelf'; $r.received = @($r.received | Where-Object { $_ -cnotlike "*$plate*" }) }
Try-It 'gold that came on the way home' 'back, the gold' { foreach ($id in 'back','wear-light','off') { foreach ($look in 'before','after') { (Row $id).$look.money += 1000 } } }
Try-It 'a suit of his exchanged between two visits' 'from third-shelf to buy-magic, piece by piece' { $r = Row 'buy-magic'; $x = @($r.before.stocked | Where-Object { [string]$_.item -clike "*$breast2" })[0]; $was = $x.id; $x.id = 993; $r.thing = 993; @($r.after.suits | Where-Object { [string]$_.id -ceq [string]$was })[0].id = 993 }
Try-It 'a better suit that is a worse one when it is sold' 'the magic of' { foreach ($id in 'third-shelf','buy-magic') { foreach ($look in 'before','after') { foreach ($x in @((Row $id).$look.stocked) + @((Row $id).$look.suits)) { if ([string]$x.item -clike "*$breast2" -and ($id -ceq 'buy-magic' -or $look -ceq 'after')) { $x.marks = @("ArmorEnhancementBonus1:$($KmcMagic[1])") } } } } }
Try-It 'a pile whose magic changes with a sale' 'the magic of' { foreach ($x in @((Row 'sell-back').after.stocked)) { if ([string]$x.item -clike "*$L") { $x.marks = @("ArmorEnhancementBonus1:$($KmcMagic[1])") } } }
Try-It 'the best suit destroyed when it is taken off' 'taking it off, the pieces' { $r = Row 'off'; $was = [string]$r.before.worn.id; $r.after.suits = @($r.after.suits | Where-Object { [string]$_.id -cne $was }) }
Try-It 'goods of the smith that the mod lost' 'goods of the game' { (Row 'first-shelf').others.kinds = 15 }
Try-It 'gold that came between two visits' 'the gold between the visits' { foreach ($look in 'before','after') { (Row 'village-shelf').$look.money += 1000 } }
Try-It 'magic of another kind' 'the magic of' { (Shelf-Of 'third-shelf' $breast2).enchantments = @("ArmorEnhancementBonus1:$($KmcMagic[1])") }
Try-It 'the best suits before the victory' 'from fourth-shelf to war-shelf, his shelf' { $r = Row 'war-shelf'; $v = Row 'victory-shelf'; foreach ($k in 'before','after') { $r.$k.stocked = Copy-Deep $v.$k.stocked }; $r.shelf = Copy-Deep $v.shelf; $r.received = $v.received }
Try-It 'a victory that brings nothing' 'from war-shelf to victory-shelf, his shelf' { $r = Row 'victory-shelf'; $v = Row 'war-shelf'; foreach ($k in 'before','after') { $r.$k.stocked = Copy-Deep $v.$k.stocked }; $r.shelf = Copy-Deep $v.shelf; $r.received = $v.received }
Try-It 'a war that ended with the task' 'the task in the palace' { (Row 'victory').quest = 'Completed' }
Try-It 'a better suit too early' 'first-shelf' { (Row 'first-shelf').shelf = @((Row 'first-shelf').shelf) + (Copy-Deep (Shelf-Of 'third-shelf' $breast2)) }
Try-It 'one of the basics missing' 'first-shelf' { (Row 'first-shelf').shelf = @((Row 'first-shelf').shelf | Where-Object { [string]$_.item -cnotlike "*:$chain" }) }
Try-It 'goods of the smith that went missing' 'goods of the game' { (Row 'last-shelf').others.missing = @('Longsword') }
Try-It 'a shelf filled up when a chapter begins' 'from buy-last-one to third-shelf, his shelf' { (Row 'third-shelf').before.stocked = @((Row 'third-shelf').before.stocked) + (Copy-Deep @{ item = "Suit:$plate"; id = 900; count = 2 }) }
Try-It 'a shelf filled up in the town' 'from village-shelf to stone-shelf, his shelf' { (Row 'stone-shelf').before.stocked = @((Row 'stone-shelf').before.stocked) + (Copy-Deep @{ item = "Suit:$breast2"; id = 900; count = 1 }) }
Try-It 'a suit sold back that the town forgot' 'stone-shelf' { (Shelf-Of 'stone-shelf' $L).count = 1 }
Try-It 'a delivery that came twice' 'fourth-shelf' { (Shelf-Of 'fourth-shelf' $breast2.Replace('b13fcc277e2441a5ffb36d003bf9ea1b', '53e859268b33afad169a1474b1aa0653')).count = 2 }
Try-It 'a chapter that had begun already' 'fourth, the quest' { (Row 'fourth').was = 'Started' }
Try-It 'a purchase for another price' 'the price' { (Row 'buy-heavy').price = 5000 }
Try-It 'two orders for one click' 'orders' { (Row 'buy-light').talk.orders = 2 }
Try-It 'somebody else who talks' 'who speaks' { (Row 'buy-light').talk.speaker = 'Hassuf' }
Try-It 'a talk across the square' 'he talks over' { (Row 'buy-light').talk.near = 30.0 }
Try-It 'an answer that was covered' 'by its own buttons' { (Row 'sell-back').talk.goods.reached = $false }
Try-It 'a last line that was covered' 'by its own buttons' { (Row 'sell-back').talk.end.reached = $false }
Try-It 'a talk that ended with another line' 'his last line' { (Row 'sell-back').talk.cue = '2f1c916ef0aedba40982188951f2d147' }
Try-It 'a window that stayed open' 'the window closed' { (Row 'buy-heavy').left = $false }
Try-It 'a suit lost between two visits' 'from buy-last-one to third-shelf, suits' { (Row 'third-shelf').before.suits = @((Row 'third-shelf').before.suits | Select-Object -Skip 1) }
Try-It 'a suit lost on the way home' 'the suits at home' { (Row 'back').after.suits = @((Row 'back').after.suits | Select-Object -Skip 1) }
Try-It 'a journey that saved' 'the town' { (Row 'stone').writes = 1 }

# ---- the rows, the deliveries and the campaign's memory, with the game's own classes
& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The rows or the deliveries failed.' }
"Barding supply: $($script:passed) checks passed."
