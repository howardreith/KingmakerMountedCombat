# Barding, Sprint 04, catalog (docs/missions/barding/SPRINT-04-COMMERCE.md). Offline: the suits against the written catalog, Oleg's rows and what a campaign keeps of
# them with the installed game's own classes, and the readers of the two shop plans on made-up runs. Not a game run: those are the plans themselves.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
foreach ($n in 'barding-shop','bearboar-bear-saveshop') { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$n.json"))); Pass "$n is accepted as written" }

# ---- the written catalog says what the product has
$source = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Domain/BardingBlueprintIds.cs'))
$text = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../docs/missions/barding/CATALOG.md')); $rows = @([regex]::Matches($text, '(?m)^\| ([^|]+?) \| `([0-9a-f]{32})` \| (\w+) \| \+(\d+) \| \+(\d+) \| (-?\d+) \| ([\d,]+) \| ([\d,]+) \| (\d+) \|'))
if ($rows.Count -ne 29 -or $KmcSuits.Count -ne 29) { throw "The written catalog has $($rows.Count) suits." }
foreach ($row in $rows) {
    $v = @($row.Groups | ForEach-Object { $_.Value }); $s = $KmcSuits[$v[2]]; if ($null -eq $s) { throw "The written catalog has an unknown suit $($v[1])." }
    Same $s[0] $v[1] 'a name'; Same $s[1] ($v[7] -replace ',', '') "the price of $($s[0])"; Same ([int][Math]::Floor($s[1] / 4)) ($v[8] -replace ',', '') "the value of $($s[0])"; Same $s[2] $v[9] "the weight of $($s[0])"
    if ($source -cnotmatch $v[2]) { throw "The product has no $($s[0])." }
}
Pass 'the written catalog has the twenty-five suits of the merchants and the four named ones'

# ---- the shop
New-World; $w.money = 1841; $studded = '1a933910cf6030989a79e3e27a467754'; function Rows-On { foreach ($g in $L, $L, $studded, $studded) { $w.next++; $w.stock += @{ guid = $g; id = $w.next; on = $null; marks = @() } } }; Rows-On; $w.training.Horse = @('None','Light','Medium','Heavy')
# Every suit has the mark of its enhancement.
$plain = ${function:Look}; function Look([string]$Unit, [string]$Suit = '') { $k = & $plain $Unit $Suit; if ($k.worn -and $k.pet) { $g = ([string]$k.worn.item -split ':')[-1]; $k.worn.marks = @(if ($KmcSuits[$g][3]) { "ArmorEnhancementBonus$($KmcSuits[$g][3]):$($KmcMagic[$KmcSuits[$g][3]])" }) }; foreach ($x in @($k.suits) + @($k.stocked)) { if ($x) { $e = $KmcSuits[([string]$x.item -split ':')[-1]][3]; $x.marks = @(if ($e) { "ArmorEnhancementBonus${e}:$($KmcMagic[$e])" }) } }; return $k }
$s = @((Act 'purse' 'Horse' 'purse'), (Act 'first-shelf' 'Horse' 'shelf'), (Act 'buy-one' 'Horse' 'buy' $L), (Act 'buy-two' 'Horse' 'buy' $L), (Act 'buy-studded' 'Horse' 'buy' $studded), (Act 'sold-out' 'Horse' 'shelf'), (Act 'sell-one' 'Horse' 'sell' $L), (Act 'last-shelf' 'Horse' 'shelf'), (Act 'bare' 'Horse' 'look'), (Act 'wear-studded' 'Horse' 'wear' $studded))
foreach ($row in @(@('chain', '78d27fca6e096596e89cf22056b5d743'), @('studded1', '5be12256ce91e8322911a0c8d7a3d1b9'), @('studded3', 'b2f8995b1ea94be4f526dbb7b4ea383a'), @('breast2', 'b13fcc277e2441a5ffb36d003bf9ea1b'), @('plate3', '41578dd782d10d293291e378b8a222cc'))) {
    $s += Act "stock-$($row[0])" 'Horse' 'stock' $row[1]; $s += Act "buy-$($row[0])" 'Horse' 'buy' $row[1]; $s += Act "wear-$($row[0])" 'Horse' 'wear' $row[1]
}
$s += Act 'off' 'Horse' 'off'; $sound = @{ steps = $s; units = @{ riderMount = @{ id = 'Horse' }; ownerMount = @{ id = 'Bear' } } }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-shop' $sound $What $Refusal $Change }
Try-It 'a sound run' ''
Try-It 'rows put there twice' 'the first shelf' { (Row 'first-shelf').shelf[0].count = 4 }
Try-It 'a magic suit that leaked to Oleg' 'the first shelf' { (Row 'first-shelf').shelf = @((Row 'first-shelf').shelf) + (Copy-Deep @{ item = 'Suit:140991e7f20188d0db5b06a721749c8d'; count = 1 }) }
Try-It 'goods of Oleg that went missing' 'goods of the game' { (Row 'last-shelf').others.missing = @('Rations') }
Try-It 'a row of Oleg that the mod lost' 'goods of the game' { (Row 'first-shelf').others.kinds = 83 }
Try-It 'magic of another kind' 'its magic' { (Row 'wear-breast2').after.worn.marks = @("ArmorEnhancementBonus2:$($KmcMagic[1])") }
Try-It 'gold that came between two visits' 'the gold between the visits' { foreach ($id in 'sell-one','last-shelf','bare') { $r = Row $id; foreach ($look in 'before','after') { $r.$look.money += 1000 } }; $r = Row 'sell-one'; $r.shownMoney = "$($r.before.money)"; $r.shownMoneyAfter = "$($r.after.money)" }
Try-It 'another suit that went with the bought one' 'the other stocked' { $r = Row 'buy-one'; $one = @($r.after.stocked | Where-Object { [string]$_.item -clike "*$studded" })[0]; $one.item = "Suit:$('0' * 32)" }
Try-It 'a window that shows another stock than he has' 'his table after' { $r = Row 'first-shelf'; $r.after.stocked = @($r.after.stocked | Select-Object -Skip 1) }
Try-It 'one row of Oleg in the place of another' 'own rows' { $o = (Row 'first-shelf').others; $o.rows = @('something-else') + @($o.rows | Select-Object -Skip 1) }
Try-It 'a number in the window that is not true' 'the window draws' { (Row 'first-shelf').shelf[0].drawn.number = '1' }
Try-It 'a pile the window draws without its number' 'the window draws' { (Row 'first-shelf').shelf[0].drawn.number = $null }
Try-It 'a suit that is lost while the player only looks' 'the suits in the bags' { $r = Row 'last-shelf'; $r.after.suits = @($r.after.suits | Select-Object -Skip 1) }
Try-It 'his table changed while the player only looks' 'his table while the player looks' { (Row 'last-shelf').after.stocked[0].id = 998 }
Try-It 'the first of two equal suits exchanged when the second is bought' 'is gone (suits)' { $r = Row 'buy-two'; $new = Brought $r; @($r.after.suits | Where-Object { [string]$_.item -clike "*$L" -and [string]$_.id -cne $new })[0].id = 997 }
Try-It 'magic that comes to the pile a suit is bought from' 'the pile it came off' { $r = Row 'buy-one'; @($r.after.stocked | Where-Object { [string]$_.item -clike "*$L" })[0].marks = @("ArmorEnhancementBonus1:$($KmcMagic[1])") }
Try-It 'a suit that is destroyed when it is taken off' 'taking it off, the pieces' { $r = Row 'off'; $was = [string]$r.before.worn.id; $r.after.suits = @($r.after.suits | Where-Object { [string]$_.id -cne $was }) }
Try-It 'a suit exchanged between two visits' 'the suits between the visits' { $old = Brought (Row 'buy-one'); foreach ($id in 'buy-two','buy-studded','sold-out') { foreach ($look in 'before','after') { foreach ($x in @((Row $id).$look.suits)) { if ([string]$x.id -ceq $old) { $x.id = 991 } } } } }
Try-It 'a suit of his exchanged between two visits' 'his table between the visits' { foreach ($look in 'before','after') { @((Row 'last-shelf').$look.stocked)[0].id = 992 } }
Try-It 'a suit of another kind on the way out' 'the suits between the visits' { foreach ($look in 'before','after') { @((Row 'bare').$look.suits | Where-Object { [string]$_.item -clike "*$L" })[0].item = "Suit:$studded" } }
Try-It 'a suit drawn as something else' 'the window draws' { (Row 'first-shelf').shelf[0].drawn.icon = 'Rations' }
Try-It 'another suit in the bags exchanged for a new one in a trade' 'piece by piece' { $r = Row 'buy-studded'; @($r.after.suits | Where-Object { [string]$_.item -clike "*$L" })[0].id = 999 }
Try-It 'magic that comes to a suit in a trade' 'the magic of the traded suit' { $r = Row 'buy-studded'; @($r.after.suits | Where-Object { [string]$_.item -clike "*$studded" })[0].marks = @("ArmorEnhancementBonus1:$($KmcMagic[1])") }
Try-It 'a row filled up again' 'the shelf without leather' { (Row 'sold-out').shelf = @((Row 'first-shelf').shelf) }
Try-It 'a suit without a picture' 'no picture' { (Row 'first-shelf').shelf[0].icon = $null }
Try-It 'a suit named only by its kind' 'a name' { (Row 'first-shelf').shelf[1].name = 'Studded Leather' }
Try-It 'a list that does not say what armor it is' 'no picture' { (Row 'first-shelf').shelf[0].kind = 'Leather Barding' }
Try-It 'a suit of no weight' 'the weight' { (Row 'first-shelf').shelf[0].weight = 0 }
Try-It 'a suit out of the pointer''s reach' 'out of reach' { (Row 'first-shelf').shelf[1].reached = $false }
Try-It 'a stack that went over with one of its suits' 'No single new suit' { $r = Row 'buy-one'; $r.after.suits[0].id = $r.thing }
Try-It 'the last suit exchanged for another' 'Another suit than' { $r = Row 'buy-chain'; @($r.after.suits | Where-Object { $_.id -eq $r.thing })[0].id = 99 }
Try-It 'a purchase for another price' 'the price' { (Row 'buy-plate3').price = 15000 }
Try-It 'magic that counts twice' 'armor class' { $r = Row 'wear-breast2'; Truly $r 'ac' ([int]$r.after.ac + 2); $r.rows = @($r.rows | ForEach-Object { $_ -replace 'AC \+2', 'AC +4' }) }
Try-It 'magic that does not ease the penalty' 'stealth' { (Row 'wear-plate3').after.stealth -= 1 }
Try-It 'a penalty that turned into a bonus' 'mobility' { (Row 'wear-studded1').after.mobility += 1 }
# From a step on, in every look: what a fault does that stays.
function Since([string]$Id, [scriptblock]$Do) { $on = $false; foreach ($r in $run.steps) { if ($r.id -ceq $Id) { $on = $true }; if ($on) { foreach ($look in 'before','after') { & $Do $r.result.$look } } } }
Try-It 'a suit that turns into another while the player looks at the Horse' 'bare, the books: the suits' { $id = Brought (Row 'buy-two'); $turn = { param($k) foreach ($x in @($k.suits)) { if ([string]$x.id -ceq $id) { $x.item = "Suit:$studded" } } }; Since 'wear-studded' $turn; & $turn (Row 'bare').after }
Try-It 'his table filled up again later on' 'buy-chain, the books: the table since the last step' { Since 'buy-chain' { param($k) foreach ($x in @($k.stocked)) { if ([string]$x.item -clike "*$L") { $x.count = 2 } } } }
Try-It 'a second suit that a purchase puts into the chest' 'buy-chain, the books: other armor and the chest' { $k = $run.steps | Where-Object { $_.id -ceq 'buy-chain' }; $k.result.after.stash = @(Copy-Deep @{ item = "Suit:$L"; id = 981; count = 1; marks = @() }); Since 'wear-chain' { param($k) $k.stash = @(Copy-Deep @{ item = "Suit:$L"; id = 981; count = 1; marks = @() }) } }
Try-It 'a purchase that puts a spare suit on another animal' 'the other suits, piece by piece' { $do = { param($k) $x = @($k.suits | Where-Object { [string]$_.item -clike "*$L" -and -not $_.worn })[0]; if ($x) { $x.worn = $true; $x.on = 'Bear'; $x.onLives = $true } }; & $do (Row 'buy-chain').after; Since 'wear-chain' $do }
Try-It 'an exchange that takes the rider''s own armor' 'the pieces (armors)' { foreach ($k in (Row 'wear-plate3').after, (Row 'off').before, (Row 'off').after) { $k.armors = @() } }
Try-It 'another Horse than the one the plan names' 'the books: the animal' { foreach ($r in $run.steps) { foreach ($k in 'before','after') { $l = $r.result.$k; $l.unit = 'Dog'; foreach ($x in @($l.suits)) { if ($x.on) { $x.on = 'Dog' } } } } }
Try-It 'a suit left behind' 'speed on the sheet' { (Row 'off').after.speed -= 15 }

# ---- the shop over a save
. (Join-Path $PSScriptRoot 'runtime/BearBoarCold.ps1')
New-World; Rows-On; $s = @((Act 'bare' 'Horse' 'look'), (Act 'shelf' 'Horse' 'shelf'), (Act 'buy-one' 'Horse' 'buy' $L), (Act 'buy-two' 'Horse' 'buy' $L), (Act 'buy-studded' 'Horse' 'buy' $studded), (Act 'stock-magic' 'Horse' 'stock' '140991e7f20188d0db5b06a721749c8d'), (Act 'buy-magic' 'Horse' 'buy' '140991e7f20188d0db5b06a721749c8d'), (Act 'sell-magic' 'Horse' 'sell' '140991e7f20188d0db5b06a721749c8d'), (Act 'sell-leather' 'Horse' 'sell' $L), (Act 'horse-at-save' 'Horse' 'look'), (Act 'bear-at-save' 'Bear' 'look'))
$load = @{ steps = $s; rows = [ordered]@{ 'loaded-horse' = (Act 'x' 'Horse' 'look').result; 'loaded-bear' = (Act 'x' 'Bear' 'look').result; 'loaded-shelf' = (Act 'a' 'Horse' 'shelf').result; 'cold-buy' = (Act 'b' 'Horse' 'buy' $studded).result; 'cold-shelf' = (Act 'c' 'Horse' 'shelf').result } }
$load.first = @{ horse = $load.rows.'loaded-horse'.after; bear = $load.rows.'loaded-bear'.after }
function Test-Load([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $c = Copy-Deep $load; & $Change; Try-Reader "loading saveshop: $What" $Refusal { Assert-KmcBearBoarBarding @{ cavalierCold = @{ producerRunId = 'cav08-plan-bearboar-bear-saveshop-04' } } $(Copy-Deep @{ barding = $c.rows; bardingFirst = $c.first }) $c.steps } }
Test-Load 'a last purchase that puts the leather on another animal' 'the other suits, piece by piece' { foreach ($x in @($c.rows.'cold-buy'.after.suits | Where-Object { [string]$_.item -clike "*$L" })) { $x.worn = $true; $x.on = 'Dog'; $x.onLives = $true } }
Test-Load 'a sound run' ''
Test-Load 'leather filled up by the load' 'the shelf after the load' { $c.rows.'loaded-shelf'.shelf = @($c.rows.'loaded-shelf'.shelf) + (Copy-Deep @{ item = "Suit:$L"; count = 2 }) }
Test-Load 'a magic suit lost by the load' 'the shelf after the load' { $c.rows.'loaded-shelf'.shelf = @($c.rows.'loaded-shelf'.shelf | Where-Object { [string]$_.item -clike "*$studded" }) }
Test-Load 'the last one still there after it was bought' 'the shelf after the last one' { $c.rows.'cold-shelf'.shelf = @($c.rows.'loaded-shelf'.shelf) }
Test-Load 'the leather suit that was sold back lost by the load' 'the shelf after the load' { $c.rows.'loaded-shelf'.shelf = @($c.rows.'loaded-shelf'.shelf | Where-Object { [string]$_.item -cnotlike "*$L" }) }
Test-Load 'gold that came with the first shelf' 'the gold since the last step' { foreach ($look in 'before','after') { $c.rows.'loaded-shelf'.$look.money += 1000 } }
Test-Load 'the last suit gone before the last shelf' 'the suits since the last step' { foreach ($look in 'before','after') { $c.rows.'cold-shelf'.$look.suits = @($c.rows.'cold-shelf'.$look.suits | Where-Object { [string]$_.item -cnotlike "*$studded" }) } }
Test-Load 'gold that came after the last purchase' 'the gold between the visits' { foreach ($look in 'before','after') { $c.rows.'cold-shelf'.$look.money += 1000 } }
Test-Load 'magic that comes to a suit in the bags over the load' 'the loaded Horse, suits' { foreach ($r in $c.rows.PSObject.Properties) { foreach ($look in 'before','after') { foreach ($x in @($r.Value.$look.suits)) { if ([string]$x.item -clike "*$L") { $x.marks = @("ArmorEnhancementBonus3:$($KmcMagic[3])") } } } } }
Test-Load 'magic that his suit loses over the load' 'the loaded Horse, stocked' { foreach ($r in $c.rows.PSObject.Properties) { foreach ($look in 'before','after') { foreach ($x in @($r.Value.$look.stocked)) { $x.marks = @() } } } }
Test-Load 'magic that comes to his suits while the Bear is looked at' 'while it is looked at' { $r = $c.rows.'loaded-bear'; foreach ($x in @($r.before.stocked)) { $x.marks = @("ArmorEnhancementBonus2:$($KmcMagic[2])") } }
Test-Load 'a suit on somebody who is gone, before and after the load' 'is on somebody who is gone' { $do = { param($k) foreach ($x in @($k.suits)) { if ([string]$x.item -clike "*$studded") { $x.worn = $true; $x.on = 'Ghost'; $x.onLives = $false } } }; foreach ($r in @($c.steps | Where-Object { $_.id -clike '*-at-save' } | ForEach-Object { $_.result }) + @($c.rows.PSObject.Properties | ForEach-Object { $_.Value })) { foreach ($look in 'before','after') { & $do $r.$look } } }
Test-Load 'gold changed by the load' 'gold' { $c.rows.'loaded-horse'.after.money -= 40 }

# And up to the save. The seat and the save themselves are judged by the script every such plan has; here only the suits.
$whole = [IO.File]::ReadAllText("$plans/bearboar-bear-saveshop.assert.ps1"); $line = @($whole -split "`r?`n" | Where-Object { $_ -clike '*Assert-BarebackSave.ps1*' }); if ($line.Count -ne 1) { throw 'The save is not judged.' }
$body = [scriptblock]::Create($whole.Replace($line[0], '').Replace('(Join-Path $PSScriptRoot ''../BardingChecks.ps1'')', "'$((Join-Path $PSScriptRoot 'runtime/BardingChecks.ps1') -replace "'", "''")'")); $before = @{ steps = $load.steps; units = @{ ownerMount = @{ id = 'Horse' }; riderMount = @{ id = 'Bear' } } }; $breast1 = '140991e7f20188d0db5b06a721749c8d'
function Try-Save([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $run = As-Handed 'bearboar-bear-saveshop' (Copy-Deep $before); & $Change; Try-Reader "bearboar-bear-saveshop: $What" $Refusal { & $body $run } }
Try-Save 'a sound run' ''
Try-Save 'a bought suit that is gone after the last sale' 'the books: the suits since the last step' { Since 'horse-at-save' { param($k) $k.suits = @($k.suits | Where-Object { [string]$_.item -cnotlike "*$studded" }) } }
Try-Save 'a suit of his exchanged between two sales' 'sell-leather, the books: the table since the last step' { Since 'sell-leather' { param($k) foreach ($x in @($k.stocked)) { if ([string]$x.item -clike "*$breast1") { $x.id = 995 } } } }
Try-Save 'a magic suit that comes without its magic' 'buy-magic, the books: the magic' { $r = Row 'buy-magic'; foreach ($look in 'before','after') { foreach ($x in @($r.$look.suits) + @($r.$look.stocked)) { if ([string]$x.item -clike "*$breast1") { $x.marks = @() } } } }
Try-Save 'a second suit in the chest after a sale' 'the books: other armor and the chest since the last step' { Since 'horse-at-save' { param($k) $k.stash = @(Copy-Deep @{ item = "Suit:$L"; id = 982; count = 1; marks = @() }) } }
Try-Save 'a sale that puts another suit on somebody who is gone' 'the other suits, piece by piece' { $do = { param($k) foreach ($x in @($k.suits)) { if ([string]$x.item -clike "*$studded") { $x.worn = $true; $x.on = 'Ghost'; $x.onLives = $false } } }; & $do (Row 'sell-leather').after; Since 'horse-at-save' $do }
Try-Save 'gold that comes with the last look' 'the books: the gold since the last step' { Since 'bear-at-save' { param($k) $k.money += 5 } }

# ---- the rows and the suits, with the game's own classes
& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The rows or the suits failed.' }
Write-Output "Barding catalog: $($script:passed) checks passed."
