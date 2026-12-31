# Barding, Sprint 05, treasures (docs/missions/barding/SPRINT-05-LOOT.md). Offline: the pictures of the three named suits, the rules and the reader of their plan on made-up runs, and
# their gifts with the installed game's own classes. Not a game run: that is the plan barding-treasures itself.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
$repo = Split-Path $PSScriptRoot -Parent; $assets = Join-Path $repo 'src/KingmakerMountedCombat/Assets'; $dll = Join-Path $repo 'bin/Release/KingmakerMountedCombat.dll'
if (-not (Test-Path -LiteralPath $dll)) { throw 'Build the mod first.' }

# ---- each has a picture of its own, in the mod and like no other
$held = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll)).GetManifestResourceNames(); $prints = @{}; foreach ($file in Get-ChildItem -LiteralPath $assets -Filter '*.png') { $prints[$file.Name] = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash }
Add-Type -AssemblyName System.Drawing
foreach ($n in 'Stagrunner','Cartguard','LastOutrider') {
    if ($held -cnotcontains "KingmakerMountedCombat.Assets.Barding$n.png") { throw "The mod has no picture of $n." }
    if (@($prints.Values | Where-Object { $_ -ceq $prints["Barding$n.png"] }).Count -ne 1) { throw "The picture of $n is another one's." }
    $image = New-Object Drawing.Bitmap (Join-Path $assets "Barding$n.png")
    try { if ($image.Width -ne 128 -or $image.Height -ne 128 -or $image.GetPixel(1, 1).A -ne 0 -or $image.GetPixel(64, 70).A -ne 255) { throw "The picture of $n is no cut-out of 128 by 128." } } finally { $image.Dispose() }
    Pass "$n has a picture of its own"
}

# ---- the rules of the plan
function Refused([string]$What, [string]$Refusal, [scriptblock]$Change) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-treasures.json")); & $Change; $said = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $said = $_.Exception.Message }
    if ([string]$said -cnotlike "*$Refusal*" -or ($null -ne $said -and -not $Refusal)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }; Pass $What
}
function Step([string]$Id) { return @($plan.steps | Where-Object { $_.id -ceq $Id })[0] }
Refused 'barding-treasures is accepted as written' '' { }
Refused 'a hiding that never ends before the next' 'hides twice' { $plan.steps = @($plan.steps | Where-Object { $_.id -cne 'show-stag' }) }
Refused 'the end of a hiding nobody began' 'ends no hiding' { $plan.steps = @($plan.steps | Where-Object { $_.id -cne 'hide-stag' }) }
Refused 'a person who hides' 'companion on foot' { (Step 'hide-stag').unit = 'rider'; (Step 'show-stag').unit = 'rider' }

# ---- the plan's reader
$stag = '9f02805c56462ebf2ee3a783439e6c66'; $cart = '9b5900e0cc020332de6430ac46ee0509'; $out = 'df4f8d2cd280e075d5b3c6e307d66731'; $s1 = '5be12256ce91e8322911a0c8d7a3d1b9'; $b1 = '140991e7f20188d0db5b06a721749c8d'; $p3 = '41578dd782d10d293291e378b8a222cc'
$kinds[$stag] = @(4, 2250, 0, 0, 'Light'); $kinds[$b1] = @(7, 1950, -3, 1, 'Medium'); $kinds[$cart] = @(7, 2950, -3, 1, 'Medium'); $kinds[$p3] = @(12, 15150, -5, 1, 'Heavy'); $kinds[$out] = @(12, 18150, -5, 1, 'Heavy')
New-World; $w.training.Horse = @('None','Light','Medium','Heavy'); $gift = @{ $stag = 'Stealth 5'; $cart = 'KingsHeartFeature'; $out = 'ColdResistance10Feature' }
# The magic of each kind, the same in the slot and in the bags.
function Enchanted([string]$Guid) { $bonus = [int]$kinds[$Guid][0] - $KmcSuitArmor[$Guid]; return @("ArmorEnhancementBonus${bonus}:$(@('', 'a9ea95c5e02f9b7468447bc1010fe152', '758b77a97640fd747abf149f5bf538d0', '9448d3026111d6d49b31fc85e7f3745a')[$bonus])") + @(if ($gift.ContainsKey($Guid)) { "Gift:$(@{ '9f02805c56462ebf2ee3a783439e6c66' = 'd64d7aa52626bc24da3906dce17dbc7d'; '9b5900e0cc020332de6430ac46ee0509' = '35c2191e8fb0e1749b79fdb5a4b5e5ed'; 'df4f8d2cd280e075d5b3c6e307d66731' = 'c872314ecfab32949ad2e0eebd834919' }[$Guid])" }) }
$plain = ${function:Look}; function Look([string]$Unit, [string]$Suit = '') {
    $k = & $plain $Unit $Suit; $on = $w.suits | Where-Object { $_.on -ceq $Unit } | ForEach-Object { $_.guid } | Select-Object -First 1; Add-Member -InputObject $k -NotePropertyName gifts -NotePropertyValue @(if ($on -and $gift.ContainsKey($on)) { $gift[$on] })
    foreach ($x in @($k.suits) + @($k.stocked)) { $x.marks = @(Enchanted ([string]$x.item -split ':')[-1]) }; if ($on) { $k.worn.marks = @(Enchanted $on); if ($on -ceq $stag) { $k.stealth = [int]$k.stealth + 5 } }; return $k
}
$s = @(); $e = @(); $order = @(@('stag', $stag), @('studded', $s1), @('cart', $cart), @('breast', $b1), @('outrider', $out), @('plate', $p3))
foreach ($r in $order) { $s += Act "stock-$($r[0])" 'Horse' 'stock' $r[1]; $b = Act "buy-$($r[0])" 'Horse' 'buy' $r[1]; $s += $b }
$s += Act 'bare' 'Horse' 'look'
function Hidden([string]$N, [int]$Die) {
    $look = Look 'Horse'; $a = Act "hide-$N" 'Horse' 'hide'; $a.result.hidden = @{ roll = $Die; stealth = $look.stealth }; $b = Act "show-$N" 'Horse' 'show'
    $b.result.watched = @(, @{ by = "foe-$N"; dc = $Die + [int]$look.stealth + 2; d20 = 9; perception = 6; passed = (15 -ge $Die + [int]$look.stealth + 2); roll = $Die; stealth = $look.stealth; penalty = 0; increment = 3.048; metres = 6.9 })
    return @($a, @{ id = "spawn-look-$N"; do = 'spawn'; result = @{ target = @{ id = "foe-$N" } } }, $b)
}
$s += Act 'wear-stag' 'Horse' 'wear' $stag; $s += Hidden 'stag' 11; $s += Act 'wear-studded' 'Horse' 'wear' $s1; $s += Hidden 'studded' 4; $s += Act 'stag-again' 'Horse' 'wear' $stag
$w.riding = $true; $s += Act 'ridden' 'Horse' 'look'; $s += Act 'rider-beside-stag' 'Man' 'look'; $w.riding = $false; $s += Act 'on-foot' 'Horse' 'look'
function Save-Of([string]$Id, [string]$Who, [string]$Type, [string]$Spell, [int]$Stat, [int]$Brave) { return @(@{ id = $Id; do = 'cast'; result = @{} }), @{ step = $Id; k = 'save'; by = $Who; type = $Type; source = "${Spell}:1"; stat = $Stat + $Brave; modifiers = @(if ($Brave) { @{ v = $Brave; d = 'Morale'; s = 'KingsHeartFeature:2' } }) } }
# A spell's hit: the cast with its attack roll, and the damage, which lands before the cast is over (the snowball, for which the plan waits) or in the wait after it.
$script:next = 100; $abilities = @{ Cold = 'Snowball:9f10909f0be1f5141bf1c102041f93d9'; Acid = 'AcidSplash:0c852a2405dd9f14a8bbcfaf245ff823' }
function Hit-Of([string]$Id, [string]$Who, [string]$Type, [int]$Rolled, [int]$Less) {
    $n = $script:next; $script:next += 10; $by = $(if ($Id -ceq 'snow-plate') { 't-cold-plate' } else { 't-cold-outrider' }); $off = [Math]::Min($Less, $Rolled); $at = $(if ($Type -ceq 'Cold') { $Id } else { "land-$Id" })
    return @(@{ id = $Id; do = 'cast'; result = @{} }, @{ id = "land-$Id"; do = 'wait'; result = @{} }), @(@{ n = $n; step = $Id; k = 'command'; phase = 'act'; type = 'UnitUseAbility'; unit = $by; to = $Who; ability = $abilities[$Type] },
        @{ n = $n + 1; step = $Id; k = 'roll'; id = $n + 1; by = $by; to = $Who; hit = $true; attack = 0 }, @{ n = $n + 2; step = $at; k = 'calc'; id = $n + 2; deal = $n + 3; by = $by; to = $Who; chunks = @(, @{ type = $Type; weapon = $false; before = $Rolled; reduction = $off; after = $Rolled - $off }) },
        @{ n = $n + 3; step = $at; k = 'deal'; id = $n + 3; calc = $n + 2; roll = $n + 1; attack = 0; fake = $false; by = $by; to = $Who; source = $abilities[$Type] })
}
function Add-Both($Pair) { $script:s += $Pair[0]; $script:e += $Pair[1] }
$s += Act 'wear-cart' 'Horse' 'wear' $cart; Add-Both (Save-Of 'flare-cart' 'riderMount' 'Fortitude' 'Flare' 5 0); Add-Both (Save-Of 'fright-cart' 'riderMount' 'Will' 'CauseFear' 1 4); Add-Both (Save-Of 'fright-rider' 'rider' 'Will' 'CauseFear' 0 0)
$s += Act 'wear-breast' 'Horse' 'wear' $b1; Add-Both (Save-Of 'flare-breast' 'riderMount' 'Fortitude' 'Flare' 5 0); Add-Both (Save-Of 'fright-breast' 'riderMount' 'Will' 'CauseFear' 1 0)
$s += Act 'wear-outrider' 'Horse' 'wear' $out; Add-Both (Hit-Of 'snow-outrider' 'riderMount' 'Cold' 25 10); Add-Both (Hit-Of 'acid-outrider' 'riderMount' 'Acid' 2 0); Add-Both (Hit-Of 'snow-rider' 'rider' 'Cold' 18 0); Add-Both (Hit-Of 'snow-warmer' 'riderMount' 'Cold' 28 15)
$s += Act 'wear-plate' 'Horse' 'wear' $p3; Add-Both (Hit-Of 'snow-plate' 'riderMount' 'Cold' 25 0); $s += Act 'off' 'Horse' 'off'
$sound = @{ steps = $s; events = $e; units = @{ riderMount = @{ id = 'Horse' }; rider = @{ id = 'Man' } } }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-treasures' $sound $What $Refusal $Change }
function Event([string]$Id) { return @($run.events | Where-Object { $_.step -ceq $Id })[0] }
function Landed([string]$Id, [string]$Kind = 'calc') { return @($run.events | Where-Object { $_.step -cin $Id, "land-$Id" -and $_.k -ceq $Kind })[0] }
Try-It 'a sound run' ''
Try-It 'a named suit without its gift' 'Stagrunner, its gift' { (Row 'wear-stag').after.gifts = @() }
Try-It 'a gift that came twice' 'Cartguard, its gift' { (Row 'wear-cart').after.gifts = @('KingsHeartFeature', 'KingsHeartFeature') }
Try-It 'a gift that stayed behind' 'its gift' { (Row 'wear-studded').after.gifts = @('Stealth 5') }
Try-It 'a named suit that also protects better' 'the announced armor class' { Truly (Row 'wear-outrider') 'ac' ([int](Row 'wear-outrider').after.ac + 1) }
Try-It 'a named suit sold as its like' 'buy-cart, the gold' { (Row 'buy-cart').price = 1950 }
Try-It 'a stealth that shows and does not count' 'how hard it is to notice' { (Row 'show-stag').watched[0].dc -= 5 }
Try-It 'nobody who looked' 'Nobody looked' { (Row 'show-stag').watched = @() }
Try-It 'somebody else who looked' 'Nobody looked' { (Row 'show-stag').watched[0].by = 'the Horse of another' }
Try-It 'an enemy that notices what it cannot' 'whether it was noticed' { $q = (Row 'show-stag').watched[0]; $q.passed = -not $q.passed }
Try-It 'a save against fear without the bonus' 'the bonus against fear' { (Event 'fright-cart').modifiers = @() }
Try-It 'a bonus that is listed and does not count' 'the save against fear' { (Event 'fright-cart').stat = 1 }
Try-It 'a bonus against everything' 'the bonus against a flare' { (Event 'flare-cart').modifiers = @(, [pscustomobject]@{ v = 4; d = 'Morale'; s = 'KingsHeartFeature:2' }) }
Try-It 'a Horse still frightened by the spell before' 'was still frightened' { (Event 'fright-breast').modifiers = @(, [pscustomobject]@{ v = -2; d = 'FearPenalty'; s = 'Shaken:3' }) }
Try-It 'a rider who is braver too' 'the rider against fear' { (Event 'fright-rider').modifiers = @(, [pscustomobject]@{ v = 4; d = 'Morale'; s = 'KingsHeartFeature:2' }) }
Try-It 'cold that goes through' 'snow-outrider, what is kept off' { (Landed 'snow-outrider').chunks[0].reduction = 0 }
Try-It 'a reduction that takes nothing off' 'snow-outrider, what goes through' { (Landed 'snow-outrider').chunks[0].after = 25 }
Try-It 'a suit against every element' 'acid-outrider, what is kept off' { (Landed 'acid-outrider').chunks[0].reduction = 10 }
Try-It 'two resistances that add up' 'snow-warmer, what is kept off' { $c = (Landed 'snow-warmer').chunks[0]; $c.reduction = 25; $c.after = 3 }
Try-It 'a hit too small to tell one resistance from two' 'too little to tell' { $c = (Landed 'snow-warmer').chunks[0]; $c.before = 19; $c.after = 4 }
Try-It 'a rider who is warm too' 'snow-rider, what is kept off' { (Landed 'snow-rider').chunks[0].reduction = 10 }
Try-It 'a spell of another kind' 'the damage' { (Landed 'snow-outrider').chunks[0].type = 'Fire' }
Try-It 'a hit too small to tell ten from thirty' 'too little to tell' { $c = (Landed 'snow-outrider').chunks[0]; $c.before = 9; $c.reduction = 9; $c.after = 0 }
foreach ($bad in @(@('a cast that waits for no die', { param($c) $c.dice = @($c.dice | Where-Object { $_.roll -cne 'damage' }) }), @('a cast that says it does not wait', { param($c) $c.lands = $false }))) {
    $copy = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/cavalier-plans/barding-treasures.json'))); & $bad[1] @($copy.steps | Where-Object { $_.id -ceq 'snow-outrider' })[0]
    $said = ''; try { Assert-KmcCavalierPlanDocument $copy } catch { $said = $_.Exception.Message }; if ($said -cnotlike '*waits for nothing that lands*') { throw "FAIL $($bad[0]): '$said'" }; Pass "$($bad[0]) is refused"
}
Try-It 'a snowball that lands in the next cast' 'did not land once' { (Landed 'snow-outrider' 'deal').step = 'acid-outrider' }
Try-It 'a snowball that lands twice' 'did not land once' { $run.events = @($run.events) + (Copy-Deep (Landed 'snow-rider' 'deal')) }
Try-It 'a snowball that missed' 'is not one hit' { @($run.events | Where-Object { $_.step -ceq 'snow-plate' -and $_.k -ceq 'roll' })[0].hit = $false }
# The common reader's rule for damage that no attack dealt: the hit of a spell the plan has cast (Test-KmcPlanSpellHit).
function Spell([string]$What, [bool]$Fits, [scriptblock]$Change = { }) {
    $run = As-Handed 'barding-treasures' (Copy-Deep $sound); $deal = Landed 'snow-outrider' 'deal'; $roll = @($run.events | Where-Object { $_.step -ceq 'snow-outrider' -and $_.k -ceq 'roll' })[0]; $command = @($run.events | Where-Object { $_.step -ceq 'snow-outrider' -and $_.k -ceq 'command' })[0]; $calc = Landed 'snow-outrider'; & $Change
    if ((Test-KmcPlanSpellHit $run $deal) -ne $Fits) { throw "FAIL a spell's hit: $What" }; Pass "a spell's hit: $What"
}
Spell 'as cast' $true
Spell 'no roll' $false { $deal.roll = 0 }
Spell 'a roll nobody made' $false { $deal.roll = 9 }
Spell 'a miss' $false { $roll.hit = $false }
Spell 'on somebody else' $false { $deal.to = 'rider' }
Spell 'by somebody else' $false { $deal.by = 't-fear-cart' }
Spell 'before its roll' $false { $deal.n = 1 }
Spell 'a second time for one roll' $false { $run.events = @($run.events) + (Copy-Deep $deal) }
Spell 'of another ability than was cast' $false { $deal.source = $abilities.Acid }
Spell 'of an ability the plan did not order' $false { $deal.source = 'Other:1'; $command.ability = 'Other:1' }
Spell 'never used' $false { $command.phase = 'end' }
Spell 'with a weapon''s damage' $false { $calc.chunks[0].weapon = $true }
Spell 'of a weapon''s attack' $false { $deal.attack = 5 }
Try-It 'a gift that did not come back' 'on again, the gift' { foreach ($id in 'stag-again','ridden','on-foot') { (Row $id).after.gifts = @() } }
Try-It 'a gift that stayed beside the new one' 'on again, the gift' { foreach ($id in 'stag-again','ridden','on-foot') { (Row $id).after.gifts = @('Stealth 5', 'ColdResistance10Feature') } }
Try-It 'a stealth of something else' 'Stagrunner, its gift' { (Row 'wear-stag').after.gifts = @('Stealth 5 of something else') }
Try-It 'an exchange that hides what is lost' 'the announced gifts' { (Row 'wear-plate').rows = @((Row 'wear-plate').rows | ForEach-Object { $_ -replace 'no AC gain, loses cold resistance 10', 'no change' }) }
Try-It 'a question that hides what is lost' 'The question was' { (Row 'wear-plate').asked = @((Row 'wear-plate').asked | ForEach-Object { $_ -replace 'Loses cold resistance 10\.\s*', '' }) }
Try-It 'a second exchange that hides what is lost' 'the announced gifts' { $r = Row 'stag-again'; $r.rows = @($r.rows | ForEach-Object { $_ -creplace '(Stagrunner: put on:).*', '$1 no change' }) }
Try-It 'a second exchange nobody was asked about' 'The question was' { (Row 'stag-again').asked = @('Put Stagrunner on Horse instead of nothing? Armor Class 22 to 22, speed 50 to 50.') }
Try-It 'a gift that stayed while the Horse hid in the plain suit' 'the gift at every look' { foreach ($look in 'before','after') { (Row 'hide-studded').$look.gifts = @('Stealth 5') } }
Try-It 'another enhancement than the suit has' 'the magic of the worn suit' {
    # The same wrong one in the shop, in the bags and on the Horse, all the way.
    foreach ($row in @($run.steps | Where-Object { $_.do -ceq 'barding' })) { foreach ($look in $row.result.before, $row.result.after) { foreach ($x in @($look.suits) + @($look.stocked) + @($look.worn)) { if ($x -and [string]$x.item -clike '*41578dd782d10d293291e378b8a222cc') { $x.marks = @("ArmorEnhancementBonus3:$($KmcMagic[1])") } } } } }
Try-It 'a gift lost in the saddle' 'ridden, the gift' { (Row 'ridden').after.gifts = @(); (Row 'ridden').before.gifts = @() }
Try-It 'a gift left on the bare Horse' 'off, the gift at every look' { (Row 'off').after.gifts = @('ColdResistance10Feature') }
Try-It 'the last suit exchanged as it comes off' 'taking the last one off' { $r = Row 'off'; $x = @($r.after.suits | Where-Object { [string]$_.id -ceq [string]$r.before.worn.id })[0]; $x.id = 994 }
Try-It 'the last suit without its magic once it is off' 'taking the last one off' { $r = Row 'off'; $x = @($r.after.suits | Where-Object { [string]$_.id -ceq [string]$r.before.worn.id })[0]; $x.marks = @('Other:0') }
Try-It 'a suit in the bags changed as the last one comes off' 'taking the last one off' { $r = Row 'off'; $x = @($r.after.suits | Where-Object { [string]$_.id -cne [string]$r.before.worn.id })[0]; $x.marks = @('Other:0') }
Try-It 'a named suit that loses its magic as another takes its place' 'wear-plate, the books: the magic of The Last Outrider' { foreach ($r in @((Row 'wear-plate').after, (Row 'off').before, (Row 'off').after)) { foreach ($x in @($r.suits)) { if ([string]$x.item -clike "*$out") { $x.marks = @() } } } }
Try-It 'a named suit exchanged as another takes its place' 'wear-plate, the books: the suits' { foreach ($r in @((Row 'wear-plate').after, (Row 'off').before, (Row 'off').after)) { foreach ($x in @($r.suits)) { if ([string]$x.item -clike "*$out") { $x.id = 996 } } } }
Try-It 'a named suit that an exchange puts on another animal' 'worn suits' { $on = $false; foreach ($look in @(foreach ($r in $run.steps) { if ($on -and $r.do -ceq 'barding') { $r.result.before; $r.result.after } elseif ($r.id -ceq 'wear-cart') { $on = $true; $r.result.after } })) { foreach ($x in @($look.suits)) { if ([string]$x.item -clike "*$stag") { $x.worn = $true; $x.on = 'Dog'; $x.onLives = $true } } } }
Try-It 'an exchange that destroys the rider''s own armor' 'the books: other armor and the chest' { foreach ($look in (Row 'wear-plate').after, (Row 'off').before, (Row 'off').after) { $look.armors = @() } }
Try-It 'a rider who had the gift for a moment' 'the gifts of the rider' { $r = Row 'rider-beside-stag'; $r.before.gifts = (Row 'ridden').after.gifts }

# ---- the three suits around a save, two of them worn
New-World; $w.training.Horse = @('None','Light','Medium','Heavy'); $w.training.Bear = @('None','Light','Medium'); $s = @((Act 'bare-horse' 'Horse' 'look'), (Act 'bare' 'Bear' 'look'))
foreach ($r in @('stag', $stag), @('cart', $cart), @('outrider', $out)) { $s += Act "stock-$($r[0])" 'Bear' 'stock' $r[1]; $s += Act "buy-$($r[0])" 'Bear' 'buy' $r[1] }
$s += @((Act 'wear-horse' 'Horse' 'wear' $out), (Act 'wear-bear' 'Bear' 'wear' $cart), (Act 'horse-at-save' 'Horse' 'look'), (Act 'bear-at-save' 'Bear' 'look')); $both = @{ steps = $s; units = @{ riderMount = @{ id = 'Bear' }; ownerMount = @{ id = 'Horse' } } }
$cold = @{ steps = $s; rows = [ordered]@{ 'loaded-horse' = (Act 'a' 'Horse' 'look').result; 'loaded-bear' = (Act 'b' 'Bear' 'look').result; 'cold-off-bear' = (Act 'c' 'Bear' 'off').result; 'cold-wear-bear' = (Act 'd' 'Bear' 'wear' $stag).result
    'cold-wear-horse' = (Act 'e' 'Horse' 'wear' $cart).result; 'cold-off-horse' = (Act 'f' 'Horse' 'off').result; 'cold-bare-bear' = (Act 'g' 'Bear' 'off').result } }
# The seat and the save themselves are judged by the script every such plan has; here only the suits.
$whole = [IO.File]::ReadAllText("$plans/bearboar-bear-savegifts.assert.ps1"); $line = @($whole -split "`r?`n" | Where-Object { $_ -clike '*Assert-BarebackSave.ps1*' }); if ($line.Count -ne 1) { throw 'The save is not judged.' }
$body = [scriptblock]::Create($whole.Replace($line[0], '').Replace('(Join-Path $PSScriptRoot ''../BardingChecks.ps1'')', "'$((Join-Path $PSScriptRoot 'runtime/BardingChecks.ps1') -replace "'", "''")'"))
function Try-Save([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $run = As-Handed 'bearboar-bear-savegifts' (Copy-Deep $both); & $Change; Try-Reader "bearboar-bear-savegifts: $What" $Refusal { & $body $run } }
Try-Save 'a sound run' ''
Try-Save 'a Horse in The Last Outrider without its gift' 'wear-horse, the gift' { (Row 'wear-horse').after.gifts = @() }
Try-Save 'a Bear with a gift twice at the save' 'bear-at-save, the gift' { (Row 'bear-at-save').after.gifts = @('KingsHeartFeature', 'KingsHeartFeature') }
Try-Save 'a suit in the bags without its gift' 'the magic of Stagrunner' { @((Row 'bear-at-save').before.suits | Where-Object { [string]$_.item -clike "*$stag" })[0].marks = @(Enchanted $s1) }
$cold.first = @{ horse = $cold.rows.'loaded-horse'.after; bear = $cold.rows.'loaded-bear'.after }
function Try-Load([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $c = Copy-Deep $cold; & $Change; Try-Reader "loading savegifts: $What" $Refusal { Assert-KmcBearBoarBarding @{ cavalierCold = @{ producerRunId = 'cav08-plan-bearboar-bear-savegifts-04' } } $(Copy-Deep @{ barding = $c.rows; bardingFirst = $c.first }) $c.steps } }
Try-Load 'a run that is silent about its first moment' 'as soon as it had settled' { $c.first = $null }
Try-Load 'a question that names other numbers' 'the armor class in the question' { $r = $c.rows.'cold-wear-horse'; $r.asked = @($r.asked | ForEach-Object { $_ -replace 'Armor Class \d+ to \d+, speed \d+ to \d+', 'Armor Class 99 to 111, speed 100 to 20' }) }
Try-Load 'a question that says nothing of the gift it takes' 'The question was' { $r = $c.rows.'cold-wear-horse'; $r.asked = @($r.asked | ForEach-Object { $_ -replace '(?i), loses cold resistance 10', '' }) }
Try-Load 'a second Stagrunner in the chest once it is on' 'other armor and the chest' { $on = $false; foreach ($n in @($c.rows.PSObject.Properties.Name)) { foreach ($k in 'before','after') { if ($n -ceq 'cold-wear-bear' -and $k -ceq 'after') { $on = $true }; if ($on) { $c.rows.$n.$k.stash = @(Copy-Deep @{ item = "Suit:$stag"; id = 98; count = 1; marks = @() }) } } } }
Try-Load 'a sound run' ''
Try-Load 'a gift lost over the load' 'loaded-horse, the gift' { foreach ($k in 'before','after') { $c.rows.'loaded-horse'.$k.gifts = @() } }
Try-Load 'a gift that is there twice after the load' 'loaded-bear, the gift' { foreach ($k in 'before','after') { $c.rows.'loaded-bear'.$k.gifts = @('KingsHeartFeature', 'KingsHeartFeature') } }
Try-Load 'a gift that stays when its suit comes off' 'cold-off-bear, the gift' { $c.rows.'cold-off-bear'.after.gifts = @('KingsHeartFeature') }
Try-Load 'a gift that does not go to the other animal' 'cold-wear-horse, the gift' { $c.rows.'cold-wear-horse'.after.gifts = @() }
Try-Load 'stealth that does not come with Stagrunner' 'the Bear in Stagrunner, stealth' { $c.rows.'cold-wear-bear'.after.stealth -= 5 }
Try-Load 'a second suit made by the load' 'the loaded' { foreach ($k in 'before','after') { $c.rows.'loaded-horse'.$k.suits += @{ item = "Suit:$stag"; id = 990; worn = $false; count = 1; marks = @(Enchanted $stag); on = $null; onLives = $null } } }
Try-Load 'a suit exchanged between two steps' 'the three suits' { $x = $c.rows.'cold-bare-bear'; foreach ($k in 'before','after') { foreach ($p in $x.$k.suits) { if ([string]$p.item -clike "*$out") { $p.id = 991 } } } }
Try-Load 'armor class that stays on the Horse' 'the Horse without a suit' { $r = $c.rows.'cold-off-horse'; Truly $r 'ac' ([int]$r.after.ac + 1) }
Try-Load 'a step that was left out' 'The loading run did' { $c.rows.PSObject.Properties.Remove('cold-bare-bear') }

# ---- a creature that looks for the hidden Horse keeps its die until it notices
function Look-At([int]$N, [int]$D20, [bool]$Passed, [string]$By = 'guard', [string]$Source = 'RuleCachedPerceptionCheck', [string]$Stat = 'SkillPerception') { return [pscustomobject]@{ stat = $Stat; n = $N; k = 'skill'; id = 100 + $N; by = $By; d20 = $D20; passed = $Passed; source = $Source } }
function Die-Of([int]$N, [int]$Value, [string]$By = 'guard', [int]$At = 0, [int]$Rolls = 1) { return [pscustomobject]@{ n = $(if ($At) { $At } else { $N - 1 }); k = 'die'; rule = 100 + $N; roll = 'skill'; by = $By; rolls = $Rolls; die = 20; value = $Value } }
foreach ($c in @(@('looks again with its die', '4,6', @((Die-Of 2 7), (Look-At 2 7 $false), (Look-At 4 7 $false), (Look-At 6 7 $true))),
    @('another number than its die', '', @((Die-Of 2 7), (Look-At 2 7 $false), (Look-At 4 19 $true))), @('the die of somebody else', '', @((Die-Of 2 7), (Look-At 2 7 $false), (Look-At 4 7 $false 'friend'))),
    @('a die kept after it noticed', '', @((Die-Of 2 17), (Look-At 2 17 $true), (Look-At 4 17 $true))), @('a die nobody threw', '', @((Look-At 2 7 $false), (Look-At 4 7 $false))),
    @('a die thrown for it by somebody else', '', @((Die-Of 2 7 'friend'), (Look-At 2 7 $false), (Look-At 4 7 $false))), @('a die thrown after the check', '', @((Look-At 2 7 $false), (Die-Of 2 7 'guard' 3), (Look-At 4 7 $false))),
    @('a check of another skill', '', @((Die-Of 2 7), (Look-At 2 7 $false 'guard' 'RuleCachedPerceptionCheck' 'SkillStealth'), (Look-At 4 7 $false 'guard' 'RuleCachedPerceptionCheck' 'SkillStealth'))), @('a first look that shows another number', '', @((Die-Of 2 7), (Look-At 2 9 $false), (Look-At 4 9 $false))),
    @('the sum of two dice', '', @((Die-Of 2 7 'guard' 0 2), (Look-At 2 7 $false), (Look-At 4 7 $false))),
    @('two dice that show the number it keeps', '', @((Die-Of 2 7), (Look-At 2 7 $false), (Die-Of 4 7 'guard' 0 2), (Look-At 4 7 $false))),
    @('a die that is no number of a die', '', @((Die-Of 2 27), (Look-At 2 27 $false), (Look-At 4 27 $false))),
    @('a check of another kind', '', @((Die-Of 2 7), (Look-At 2 7 $false), (Look-At 4 7 $false 'guard' 'RuleSkillCheck'))), @('a second die', '6', @((Die-Of 2 17), (Look-At 2 17 $true), (Die-Of 4 3), (Look-At 4 3 $false), (Look-At 6 3 $false))))) {
    Same $c[1] (@((Get-KmcPlanRecalled $c[2]).Keys | Sort-Object) -join ',') "looks for somebody who hides: $($c[0])"; Pass "looks for somebody who hides: $($c[0])"
}

# ---- the gifts with the game's own classes
& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The suits or their gifts failed.' }
"Barding treasures: $($script:passed) checks passed."
