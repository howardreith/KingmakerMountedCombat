# Barding, Sprint 01 (docs/missions/barding/SPRINT-01-PROOF.md). Offline: the wearer rule with the installed game's own classes, the plans that handle a suit,
# and their readers on made-up runs - a sound one is accepted, and each defect is named. Not a game run: those are the plans themselves.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')

# ---- the plans
foreach ($name in 'barding-horse','barding-retrain','bearboar-bear-savesuit','bearboar-bear-savesold') { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$name.json"))); Pass "$name is accepted as written" }
foreach ($bad in @(@('an unknown act', 'known act', { param($s) $s.act = 'steal' }), @('a purchase without a suit', 'names no suit', { param($s) $s.PSObject.Properties.Remove('item') }),
    @('a refused purchase', 'never refused', { param($s) $s | Add-Member refuse $true }), @('an unknown unit', 'unknown unit', { param($s) $s.unit = 'secondMount' }))) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-horse.json")); & $bad[2] (@($plan.steps | Where-Object { $_.id -ceq 'buy-leather' })[0])
    $said = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $said = $_.Exception.Message }
    if ([string]$said -cnotlike "*$($bad[1])*") { throw "FAIL $($bad[0]): $said" }; Pass "refused: $($bad[0])"
}

New-World
$steps = @((Act 'bare' 'Horse' 'look'), (Act 'stock-leather' 'Horse' 'stock' $L), (Act 'stock-plate' 'Horse' 'stock' $B), (Act 'buy-leather' 'Horse' 'buy' $L), (Act 'untrained' 'Horse' 'wear' $L))
$w.training.Horse = @('Light'); $steps += Act 'wear' 'Horse' 'wear' $L
$w.riding = $true; $steps += Act 'ridden' 'Horse' 'look'; $w.riding = $false; $steps += @((Act 'on-foot' 'Horse' 'look'), (Act 'buy-plate' 'Horse' 'buy' $B), (Act 'no-medium' 'Horse' 'wear' $B), (Act 'human' 'Man' 'wear' $B))
$w.training.Horse = @('Light','Medium'); $steps += @((Act 'swap' 'Horse' 'wear' $B), (Act 'sell' 'Horse' 'sell' $L), (Act 'take-off' 'Horse' 'off'))
$horse = @{ steps = $steps }
New-World
$steps = @((Act 'stock' 'Horse' 'stock' $L), (Act 'buy' 'Horse' 'buy' $L)); $w.training.Horse = @('Light'); $steps += Act 'wear' 'Horse' 'wear' $L; $w.suits[0].on = $null; $steps += @{ id = 'retrain'; do = 'retrain'; result = @{ mount = @('Horse', $null) } }; $steps += Act 'after-retrain' 'Man' 'look'
$retrain = @{ steps = $steps; units = @{ rider = @{ id = 'Man' } } }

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
Test-Plan 'barding-horse' $horse 'a refusal without its reason' 'the list says' { (Row 'untrained').rows = @('Barding', 'Leather Barding: put on') }
Test-Plan 'barding-horse' $horse 'a sheet that still shows the old armor class' 'ac on the sheet' { (Row 'wear').sheet.ac = (Row 'wear').before.ac }
Test-Plan 'barding-horse' $horse 'a list where the game''s own slot is open' 'has no business' { (Row 'wear').place.reached = $true }
Test-Plan 'barding-horse' $horse 'a missing picture' 'pictures' { (Row 'wear').shots = @((Row 'wear').shots[0]) }
Test-Plan 'barding-retrain' $retrain 'a suit that came back' ''
Test-Plan 'barding-retrain' $retrain 'the loss as the game alone makes it' 'The suit is' { $s = @((Row 'after-retrain').after.suits)[0]; $s.worn = $true; $s.on = 'Horse'; $s.onLives = $false }
Test-Plan 'barding-retrain' $retrain 'another suit than the bought one' 'the suit that was bought' { @((Row 'after-retrain').after.suits)[0].id = 9 }
Test-Plan 'barding-retrain' $retrain 'a breastplate in its place' 'the party inventory' { @((Row 'after-retrain').after.suits)[0].item = "Suit:$B" }
Test-Plan 'barding-horse' $horse 'a refusal that doubles the suit' 'suits' { (Row 'untrained').after.suits[0].count = 2 }
Test-Plan 'barding-horse' $horse 'a refusal that gives the leather to another' 'suits' { @((Row 'human').after.suits | Where-Object { $_.worn })[0].on = 'Man' }
Test-Plan 'barding-horse' $horse 'a bonus that is gone after the ride' 'the armor bonus after the ride' { (Row 'on-foot').after.armor = @() }

# ---- the loading runs
. (Join-Path $PSScriptRoot 'runtime/BearBoarCold.ps1')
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
Test-Load 'savesuit' $suit 'a suit on somebody who is not there after the load' 'somebody who is gone' { foreach ($k in 'before','after') { $c.rows.'loaded-bear'.$k.suits[0].onLives = $null } }
Test-Load 'savesuit' $suit 'an armor bonus that stays when the suit is off' 'an armor bonus without armor' { $c.rows.'cold-off-bear'.after.armor = @(2) }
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
