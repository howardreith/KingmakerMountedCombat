# Barding, Sprint 01 (docs/missions/barding/SPRINT-01-PROOF.md). Offline: the wearer rule with the installed game's own classes, the plans that handle a suit,
# and their readers on made-up runs - a sound one is accepted, and each defect is named. Not a game run: those are the plans themselves.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
function Case([string]$Name, [scriptblock]$Body) { & $Body }
$plans = Join-Path $PSScriptRoot 'runtime/cavalier-plans'; $script:passed = 0
function Pass([string]$What) { $script:passed++; Write-Output "PASS $What" }
function Copy-Deep($Value) { return ConvertFrom-Json -InputObject (ConvertTo-Json -Depth 20 -Compress -InputObject $Value) }

# ---- the plans
foreach ($name in 'barding-horse','barding-retrain','bearboar-bear-savesuit','bearboar-bear-savesold') { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$name.json"))); Pass "$name is accepted as written" }
foreach ($bad in @(@('an unknown act', 'known act', { param($s) $s.act = 'steal' }), @('a purchase without a suit', 'names no suit', { param($s) $s.PSObject.Properties.Remove('item') }),
    @('a refused purchase', 'never refused', { param($s) $s | Add-Member refuse $true }), @('an unknown unit', 'unknown unit', { param($s) $s.unit = 'secondMount' }))) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-horse.json")); & $bad[2] (@($plan.steps | Where-Object { $_.id -ceq 'buy-leather' })[0])
    $said = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $said = $_.Exception.Message }
    if ([string]$said -cnotlike "*$($bad[1])*") { throw "FAIL $($bad[0]): $said" }; Pass "refused: $($bad[0])"
}

# ---- a small model of what the game does with a suit, for sound records
$L = '14a227093a21b7f73c8b5fe05329c937'; $B = '290dad4a3d51c1b1b7a1226f6fccf2ad'; $kinds = @{ $L = @(2, 40, 0, 0, 'Light'); $B = @(6, 800, -4, -10, 'Medium') }
$script:w = $null
function New-World { $script:w = @{ money = 2000; stock = @(); suits = @(); next = 0; riding = $false; gone = @(); units = @{ Horse = @(18, 11, 16, 50, 1, 3, -3, 0); Bear = @(15, 11, 14, 40, 2, 5, -1, 1); Man = @(17, 11, 16, 30, 0, 2, 0, 2) }; training = @{ Horse = @('None'); Bear = @('None'); Man = @('Light','Medium','Heavy') } } }
function Look([string]$Unit, [string]$Suit = '') {
    $n = $w.units[$Unit]; $worn = $w.suits | Where-Object { $_.on -ceq $Unit } | Select-Object -First 1; $k = $(if ($worn) { $kinds[$worn.guid] } else { @(0, 0, 0, 0, '') })
    $look = @{ money = $w.money; mounted = $w.riding; pet = $Unit -cne 'Man'; ac = $n[0] + $k[0]; touch = $n[1]; flatFooted = $n[2] + $k[0]; speed = $n[3] + $k[3]; mobility = $n[4] + $k[2]; athletics = $n[5] + $k[2]; stealth = $n[6] + $k[2]; attack = $n[7]; weapon = 'Bite'; dexterity = 1; attacks = @('Bite','Hoof','Hoof' | ForEach-Object { @{ weapon = $_; bonus = $n[7] + 3 } })
        armor = @(if ($worn) { $k[0] } elseif ($Unit -ceq 'Man') { 5 }); worn = $(if ($worn) { @{ item = "KMC_Suit:$($worn.guid)"; id = $worn.id; wielder = $true; listed = $true } } elseif ($Unit -ceq 'Man') { @{ item = 'Scalemail:0'; id = 77; wielder = $true; listed = $true } } else { $null })
        slot = @{ locked = $false; active = $true; polymorphed = $false; canRemove = $true }; training = $w.training[$Unit]; wearer = $(if ($Unit -ceq 'Man') { 'no animal' } else { $null })
        suits = @($w.suits | ForEach-Object { @{ item = "Suit:$($_.guid)"; id = $_.id; worn = $null -ne $_.on; count = 1; on = $_.on; onLives = $(if ($_.on) { $w.gone -cnotcontains $_.on } else { $null }) } })
        stocked = @($w.stock | ForEach-Object { @{ item = "Suit:$($_.guid)"; id = $_.id; count = 1 } }); guarded = @($w.suits | ForEach-Object { 'party inventory' }) }
    $kept = $w.suits | Where-Object { $_.guid -ceq $Suit -and -not $_.on } | Select-Object -First 1
    if ($kept) { $t = $w.training[$Unit] -ccontains $kinds[$Suit][4]; $r = $Unit -cne 'Man'; $look.asks = @{ slotOpen = $true; slotTakesKind = $true; trained = $t; wearerRule = $r; itemTakes = $t -and $r; all = $t -and $r } }
    return Copy-Deep $look
}
function Shots([string]$Id, [int]$Count) { return @(1..$Count | ForEach-Object { @{ name = "$Id$_"; file = "movement-visuals/barding-$Id$_.png"; sha256 = 'a' * 64 } }) }
function Act([string]$Id, [string]$Unit, [string]$Act, [string]$Suit = '') {
    $r = @{ injected = $true; act = $Act; before = Look $Unit $Suit }; $top = @{ reached = $true; met = @('Slot') }
    if ($Act -ceq 'stock') { $w.next++; $w.stock += @{ guid = $Suit; id = $w.next; on = $null } }
    if ($Act -cin 'buy','sell') {
        $buy = $Act -ceq 'buy'; $from = $(if ($buy) { $w.stock } else { $w.suits }); $thing = @($from | Where-Object { $_.guid -ceq $Suit -and -not $_.on })[0]; $price = $(if ($buy) { $kinds[$Suit][1] } else { [int]($kinds[$Suit][1] / 4) })
        if ($buy) { $w.stock = @($w.stock | Where-Object { $_.id -ne $thing.id }); $w.suits += $thing; $deal = -$price } else { $w.suits = @($w.suits | Where-Object { $_.id -ne $thing.id }); $w.stock += $thing; $deal = $price }
        $r += @{ trader = @{ name = 'Oleg'; ownTable = $true }; listed = $true; thing = $thing.id; name = 'Suit'; price = $price; pick = $top; deal = $deal; shownDeal = @("$(if ($deal -gt 0) { '+' })$deal"); shownMoney = "$($w.money)"; button = $top; shots = Shots $Id 1; left = $true }
        $w.money += $deal; $r.shownMoneyAfter = "$($w.money)"
    }
    if ($Act -cin 'wear','off') {
        $panel = $Unit -cne 'Man'; $own = { param($guid) $(if ($guid -ceq $L) { 'Leather Barding' } else { 'Breastplate Barding' }) }
        $r += @{ portrait = $true; ownPlace = $true; click = $top; shots = Shots $Id 2; route = $(if ($panel) { 'panel' } else { 'native' }); place = @{ reached = -not $panel; met = @('Papers/BlockRaycast') } }
        if ($panel) { $r.rows = @('Barding') + @($w.suits | ForEach-Object { if ($_.on -ceq $Unit) { "Take off: $(& $own $_.guid)" } elseif ($w.training[$Unit] -ccontains $kinds[$_.guid][4]) { "Put on: $(& $own $_.guid)" } else { "$(& $own $_.guid): not trained for $($kinds[$_.guid][4].ToLowerInvariant()) armor" } }) }
        $old = $w.suits | Where-Object { $_.on -ceq $Unit } | Select-Object -First 1
        if ($Act -ceq 'off') { $r.thing = $old.id; $old.on = $null; $r.done = $true; $r.returned = $true }
        else { $new = @($w.suits | Where-Object { $_.guid -ceq $Suit -and -not $_.on })[0]; $r.thing = $new.id; $r.done = [bool]$r.before.asks.all; if ($r.done) { if ($old) { $old.on = $null }; $new.on = $Unit } }
    }
    $r.after = Look $Unit $Suit; if ($Act -cin 'wear','off') { $r.sheet = @{ ac = "$($r.after.ac)"; touch = "$($r.after.touch)"; flatFooted = "$($r.after.flatFooted)"; speed = "$($r.after.speed)" } }
    return @{ id = $Id; do = 'barding'; result = $r }
}
New-World
$steps = @((Act 'bare' 'Horse' 'look'), (Act 'stock-leather' 'Horse' 'stock' $L), (Act 'stock-plate' 'Horse' 'stock' $B), (Act 'buy-leather' 'Horse' 'buy' $L), (Act 'untrained' 'Horse' 'wear' $L))
$w.training.Horse = @('Light'); $steps += Act 'wear' 'Horse' 'wear' $L
$w.riding = $true; $steps += Act 'ridden' 'Horse' 'look'; $w.riding = $false; $steps += @((Act 'on-foot' 'Horse' 'look'), (Act 'buy-plate' 'Horse' 'buy' $B), (Act 'no-medium' 'Horse' 'wear' $B), (Act 'human' 'Man' 'wear' $B))
$w.training.Horse = @('Light','Medium'); $steps += @((Act 'swap' 'Horse' 'wear' $B), (Act 'sell' 'Horse' 'sell' $L), (Act 'take-off' 'Horse' 'off'))
$horse = @{ steps = $steps }
New-World
$steps = @((Act 'stock' 'Horse' 'stock' $L), (Act 'buy' 'Horse' 'buy' $L)); $w.training.Horse = @('Light'); $steps += Act 'wear' 'Horse' 'wear' $L; $w.gone = @('Horse'); $steps += Act 'after-retrain' 'Man' 'look'
$retrain = @{ steps = $steps }

function Try-Reader([string]$What, [string]$Refusal, [scriptblock]$Read) {
    $said = $null; try { [void](& $Read) } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    Pass $What
}
function Test-Plan([string]$Plan, $Sound, [string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $run = Copy-Deep $Sound; & $Change; Try-Reader "${Plan}: $What" $Refusal { & "$plans/$Plan.assert.ps1" $run } }
# A wrong number that the sheet shows as well, so that only the rule itself can find it.
function Truly($R, [string]$Number, [int]$Value) { $R.after.$Number = $Value; $R.sheet.$Number = "$Value" }
function Row([string]$Id) { return @($run.steps | Where-Object { $_.id -ceq $Id })[0].result }
Test-Plan 'barding-horse' $horse 'a sound run' ''
Test-Plan 'barding-horse' $horse 'a locked slot' 'not open' { (Row 'bare').after.slot.locked = $true }
Test-Plan 'barding-horse' $horse 'another price' 'the price' { (Row 'buy-leather').price = 41 }
Test-Plan 'barding-horse' $horse 'gold that was not taken' 'the gold' { (Row 'buy-leather').after.money = 2000 }
Test-Plan 'barding-horse' $horse 'a window that shows other gold' 'gold the window shows' { (Row 'buy-leather').shownMoneyAfter = '2000' }
Test-Plan 'barding-horse' $horse 'a suit that stays with the merchant' 'suits left' { (Row 'buy-leather').after.stocked = @((Row 'buy-leather').before.stocked) }
Test-Plan 'barding-horse' $horse 'a merchant whose stack doubled' 'suits arrived' { (Row 'sell').after.stocked[0].count = 2 }
Test-Plan 'barding-horse' $horse 'a purchase that leaves a second suit in the stack' 'suits left' { (Row 'buy-leather').after.stocked[0].item = (Row 'buy-leather').before.stocked[0].item }
Test-Plan 'barding-horse' $horse 'another suit than the chosen one' 'Another suit' { (Row 'buy-leather').after.suits[0].id = 9 }
Test-Plan 'barding-horse' $horse 'a window that shows another deal' 'the deal the window shows' { (Row 'buy-leather').shownDeal = @('-41') }
Test-Plan 'barding-horse' $horse 'a sale for nothing' 'the price' { $r = Row 'sell'; $r.price = 0; $r.deal = 0 }
Test-Plan 'barding-horse' $horse 'a missing hoof' 'natural attacks' { (Row 'bare').after.attacks = @((Row 'bare').after.attacks[0..1]) }
Test-Plan 'barding-horse' $horse 'a hoof that hits worse in leather' 'attacks' { (Row 'wear').after.attacks[2].bonus -= 1 }
Test-Plan 'barding-horse' $horse 'a hoof that hits worse in the breastplate' 'attacks' { (Row 'swap').after.attacks[1].bonus -= 4 }
Test-Plan 'barding-horse' $horse 'a lower dexterity' 'dexterity' { (Row 'wear').after.dexterity = 0 }
Test-Plan 'barding-horse' $horse 'a ridden Horse with less armor class' 'numbers under the rider' { (Row 'ridden').after.ac -= 2 }
Test-Plan 'barding-horse' $horse 'another suit after the ride' 'the suit after the ride' { (Row 'on-foot').after.worn.id = 9 }
Test-Plan 'barding-horse' $horse 'a locked slot taken for missing medium training' 'another reason' { (Row 'no-medium').before.asks.slotOpen = $false }
Test-Plan 'barding-horse' $horse 'a human without armor' 'no armor of their own' { foreach ($s in 'before','after') { (Row 'human').$s.worn = $null; (Row 'human').$s.armor = @() } }
Test-Plan 'barding-horse' $horse 'a human who loses their armor' 'worn' { (Row 'human').after.worn = $null }
Test-Plan 'barding-horse' $horse 'a carried suit the removal check misses' 'removal check' { (Row 'buy-leather').after.guarded = @() }
Test-Plan 'barding-horse' $horse 'a covered control taken for a refusal' 'player''s clicks' { (Row 'untrained').click.reached = $false }
Test-Plan 'barding-horse' $horse 'a locked slot taken for missing training' 'another reason' { (Row 'untrained').before.asks.slotOpen = $false }
Test-Plan 'barding-horse' $horse 'a refusal that costs gold' 'gold' { (Row 'untrained').after.money = 1 }
Test-Plan 'barding-horse' $horse 'a suit put on without a click' 'player''s clicks' { (Row 'wear').click.reached = $false }
Test-Plan 'barding-horse' $horse 'a bonus counted twice' 'armor class' { Truly (Row 'wear') 'ac' 22 }
Test-Plan 'barding-horse' $horse 'a leather suit that slows' 'speed' { Truly (Row 'wear') 'speed' 40 }
Test-Plan 'barding-horse' $horse 'a suit that is lost under the rider' 'under the rider' { (Row 'ridden').after.worn = @{ id = 9 } }
Test-Plan 'barding-horse' $horse 'a bonus that stays doubled after the ride' 'after the ride' { (Row 'on-foot').after.ac += 2 }
Test-Plan 'barding-horse' $horse 'a human refused for training alone' 'another reason' { (Row 'human').before.asks.wearerRule = $true }
Test-Plan 'barding-horse' $horse 'the exchanged suit lost' 'suits' { (Row 'swap').after.suits = @(@((Row 'swap').after.suits)[1]) }
Test-Plan 'barding-horse' $horse 'a breastplate without its check penalty' 'mobility' { (Row 'swap').after.mobility += 4 }
Test-Plan 'barding-horse' $horse 'another suit sold' 'the traded suit before' { (Row 'sell').thing = 9 }
Test-Plan 'barding-horse' $horse 'a control nobody could reach' 'player''s clicks' { (Row 'take-off').click.reached = $false }
Test-Plan 'barding-horse' $horse 'a bonus left behind' 'the bare Horse' { Truly (Row 'take-off') 'ac' 24 }
Test-Plan 'barding-horse' $horse 'a refusal without its reason' 'the list says' { (Row 'untrained').rows = @('Barding', 'Put on: Leather Barding') }
Test-Plan 'barding-horse' $horse 'a sheet that still shows the old armor class' 'ac on the sheet' { (Row 'wear').sheet.ac = (Row 'wear').before.ac }
Test-Plan 'barding-horse' $horse 'a list where the game''s own slot is open' 'has no business' { (Row 'wear').place.reached = $true }
Test-Plan 'barding-horse' $horse 'a missing picture' 'pictures' { (Row 'wear').shots = @((Row 'wear').shots[0]) }
Test-Plan 'barding-retrain' $retrain 'the loss as the game makes it' ''
Test-Plan 'barding-retrain' $retrain 'another suit than the bought one' 'the suit that was bought' { @((Row 'after-retrain').after.suits)[0].id = 9 }
Test-Plan 'barding-retrain' $retrain 'a breastplate in its place' 'the party inventory' { @((Row 'after-retrain').after.suits)[0].item = "Suit:$B" }
Test-Plan 'barding-horse' $horse 'a refusal that doubles the suit' 'suits' { (Row 'untrained').after.suits[0].count = 2 }
Test-Plan 'barding-horse' $horse 'a refusal that gives the leather to another' 'suits' { @((Row 'human').after.suits | Where-Object { $_.worn })[0].on = 'Man' }
Test-Plan 'barding-horse' $horse 'a bonus that is gone after the ride' 'the armor bonus after the ride' { (Row 'on-foot').after.armor = @() }
Test-Plan 'barding-retrain' $retrain 'a suit that came back' 'The suit is' { $s = @((Row 'after-retrain').after.suits)[0]; $s.worn = $false; $s.on = $null }

# ---- the loading runs
. (Join-Path $PSScriptRoot 'runtime/BardingChecks.ps1'); . (Join-Path $PSScriptRoot 'runtime/BearBoarCold.ps1')
function New-Saved([bool]$Sold) {
    New-World; $w.training.Horse = @('Light'); $w.training.Bear = @('Light')
    $s = @((Act 'bare' 'Horse' 'look'), (Act 'stock' 'Horse' 'stock' $L), (Act 'buy' 'Horse' 'buy' $L), (Act 'wear-horse' 'Horse' 'wear' $L))
    if ($Sold) { $s += @((Act 'off-horse' 'Horse' 'off'), (Act 'wear-bear' 'Bear' 'wear' $L), (Act 'off-bear' 'Bear' 'off'), (Act 'sell' 'Bear' 'sell' $L)) }
    $s += @((Act 'horse-at-save' 'Horse' 'look'), (Act 'bear-at-save' 'Bear' 'look')); $rows = [ordered]@{ 'loaded-horse' = (Act 'x' 'Horse' 'look').result; 'loaded-bear' = (Act 'x' 'Bear' 'look').result }
    if (-not $Sold) { $rows['cold-off-horse'] = (Act 'a' 'Horse' 'off').result; $rows['cold-wear-bear'] = (Act 'b' 'Bear' 'wear' $L).result; $rows['cold-off-bear'] = (Act 'c' 'Bear' 'off').result; $rows['cold-sell'] = (Act 'd' 'Bear' 'sell' $L).result }
    return @{ steps = $s; rows = $rows }
}
$suit = New-Saved $false; $sold = New-Saved $true
function Test-Load([string]$Kind, $Sound, [string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $c = Copy-Deep $Sound; & $Change; Try-Reader "loading ${Kind}: $What" $Refusal { Assert-KmcBearBoarBarding @{ cavalierCold = @{ producerRunId = "cav08-plan-bearboar-bear-$Kind-04" } } $(Copy-Deep @{ barding = $c.rows }) $c.steps } }
Test-Load 'savesuit' $suit 'a sound run' ''
Test-Load 'savesuit' $suit 'nothing said' 'says nothing' { $c.rows = $null }
Test-Load 'savesuit' $suit 'a bonus doubled by the load' 'the loaded Horse' { $c.rows.'loaded-horse'.after.ac += 2 }
Test-Load 'savesuit' $suit 'a suit that does not come back' 'the loaded Horse' { $c.rows.'loaded-horse'.after.worn = $null }
Test-Load 'savesuit' $suit 'gold changed by the load' 'gold' { $c.rows.'loaded-horse'.after.money += 1 }
Test-Load 'savesuit' $suit 'another suit on the Bear' 'the suit' { $c.rows.'cold-wear-bear'.thing = 9 }
Test-Load 'savesuit' $suit 'a slower Bear' 'speed' { Truly $c.rows.'cold-wear-bear' 'speed' 30 }
Test-Load 'savesuit' $suit 'a bonus left on the Bear' 'without the suit' { Truly $c.rows.'cold-off-bear' 'ac' 17 }
Test-Load 'savesuit' $suit 'a suit both sold and kept' 'suits' { $c.rows.'cold-sell'.after.suits = @($c.rows.'cold-sell'.before.suits) }
Test-Load 'savesold' $sold 'a sound run' ''
Test-Load 'savesold' $sold 'the sold suit back in the bag' 'suits' { $c.rows.'loaded-horse'.after.suits = @(@{ item = 'x'; id = 1; count = 1; worn = $false; on = $null }) }
Test-Load 'savesold' $sold 'a stack doubled before the save' 'the table after the load' { foreach ($r in @($c.rows.'loaded-horse', $c.rows.'loaded-bear') + @($c.steps | Where-Object { $_.id -clike '*-at-save' } | ForEach-Object { $_.result })) { $r.after.stocked[0].count = 2 } }
Test-Load 'savesold' $sold 'a breastplate where the leather was sold' 'the table after the load' { foreach ($r in @($c.rows.'loaded-horse', $c.rows.'loaded-bear') + @($c.steps | Where-Object { $_.id -clike '*-at-save' } | ForEach-Object { $_.result })) { $r.after.stocked[0].item = "Suit:$B"; $r.after.stocked[0].id = 9 } }
Test-Load 'savesuit' $suit 'a second suit on the table from the start' 'the table at the save' {
    $two = Copy-Deep @{ item = "Suit:$L"; id = 8; count = 1 }; foreach ($r in @($c.steps | ForEach-Object { $_.result }) + @($c.rows.PSObject.Properties | ForEach-Object { $_.Value })) { foreach ($k in $r.before, $r.after) { if (@($k.stocked).Count) { $k.stocked[0].count = 2 } else { $k.stocked = @($two) } } } }
Test-Load 'savesuit' $suit 'another suit in the bags than the worn one' 'the suit after the load' { $c.rows.'loaded-horse'.after.suits[0].id = 9 }
Test-Load 'savesuit' $suit 'another suit in the bags at the save' 'the suit at the save' { (@($c.steps | Where-Object { $_.id -ceq 'horse-at-save' })[0]).result.after.suits[0].id = 9 }
Test-Load 'savesuit' $suit 'a suit doubled beside the Bear' 'the bags at the save, beside the Bear' { foreach ($r in $c.rows.'loaded-bear', (@($c.steps | Where-Object { $_.id -ceq 'bear-at-save' })[0]).result) { $r.after.suits[0].count = 2 } }
Test-Load 'savesuit' $suit 'gold lost before the save' 'the gold at the save' { foreach ($r in @($c.steps | Where-Object { $_.id -clike '*-at-save' } | ForEach-Object { $_.result }) + @($c.rows.PSObject.Properties | ForEach-Object { $_.Value })) { foreach ($k in $r.before, $r.after) { $k.money -= 20 } } }
Test-Load 'savesuit' $suit 'gold lost before the last sale' 'the gold before the last sale' { $r = $c.rows.'cold-sell'; $r.before.money -= 20; $r.after.money -= 20; $r.shownMoney = "$($r.before.money)"; $r.shownMoneyAfter = "$($r.after.money)" }
Test-Load 'savesold' $sold 'gold lost after the sale' 'the gold at the save' { foreach ($r in @($c.steps | Where-Object { $_.id -clike '*-at-save' } | ForEach-Object { $_.result }) + @($c.rows.PSObject.Properties | ForEach-Object { $_.Value })) { $r.after.money -= 20 } }
Test-Load 'savesold' $sold 'an empty table' 'stocked' { $c.rows.'loaded-bear'.after.stocked = @() }

# The whole reader of a loading run asks this one: a run of the game goes through it (scripts/runtime/Test-RuntimeGameResult.ps1).
$asks = (Get-Command Assert-KmcBearBoarCold).ScriptBlock.Ast.FindAll({ param($node) $node -is [Management.Automation.Language.CommandAst] -and $node.GetCommandName() -ceq 'Assert-KmcBearBoarBarding' }, $true)
if (@($asks).Count -ne 1) { throw 'The reader of a loading run no longer asks about the suit.' }; Pass 'the reader of a loading run asks about the suit'

# ---- the wearer rule, with the game's own classes
& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The wearer rule failed.' }
Write-Output "Barding proof: $($script:passed) checks passed."
