# Barding offline: what the focused checks share (Test-BardingProof.ps1, Test-BardingFitting.ps1): a small model of what the game does with a suit, for sound
# records of a run, and the way a reader is tried on a sound record and on one with a planted defect.
. (Join-Path $PSScriptRoot 'BardingChecks.ps1')
# The made-up merchants have made-up goods; the readers take a list that is there already.
$KmcTables[84] = Digest @(10..93 | ForEach-Object { "goods-${_}x1" })
$kindOf = @{ Horse = '4016c7db400ab721ff125aef9e65e202'; RidingDog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431'; Bear = 'a207eff7953731b44acf1a3fa4354c2d'; Boar = '3eb6ad60c8b9fe34fafa32e1f429ff5b'; Mammoth = 'e7aa96d15a45238438ae4cfb476f6bb9'; Dog = '918939943bf32ba4a95470ea696c2ba5'; Wolf = 'eab864d9ca3415644a792792fd81bf87'
    Elk = '8e43d402ca1a2ad44ac9d2c9fe99f32c'; Smilodon = '8a6986e17799d7d4b90f0c158b31c5b9'; Leopard = '54cf380dee486ff42b803174d1b9da1b'; MonitorLizard = '57381165c3f4b4740a872e54f62c3a14' }
$plans = Join-Path $PSScriptRoot 'cavalier-plans'; $script:passed = 0
$KmcTold = New-Object System.Collections.Generic.List[string]; function Case([string]$Name, [scriptblock]$Body) { $KmcTold.Add($Name); & $Body }
function Pass([string]$What) { $script:passed++; Write-Output "PASS $What" }
function Copy-Deep($Value) { return ConvertFrom-Json -InputObject (ConvertTo-Json -Depth 20 -Compress -InputObject $Value) }

# ---- a small model of what the game does with a suit, for sound records
$L = '14a227093a21b7f73c8b5fe05329c937'; $B = '290dad4a3d51c1b1b7a1226f6fccf2ad'; $F = '9ed54d2df18439da00c29efdca719e9a'; $kinds = @{ $L = @(2, 40, 0, 0, 'None'); $B = @(6, 800, -4, 1, 'Medium'); $F = @(9, 6000, -6, 1, 'Heavy') }
# An armor of the game's own: worn like a suit, but none.
$O = '9f76e9a3353e914479c5ddb4b4a82fb4'; $kinds[$O] = @(2, 10, 0, 0, 'Light')
# The rest of the catalog: armor bonus, price, check penalty as worn, whether it slows, training. An enhancement adds to the first and eases the third.
foreach ($row in @(@('1a933910cf6030989a79e3e27a467754', 3, 100, -1, 0, 'Light'), @('5be12256ce91e8322911a0c8d7a3d1b9', 4, 1250, 0, 0, 'Light'), @('b2f8995b1ea94be4f526dbb7b4ea383a', 6, 9250, 0, 0, 'Light'), @('6b2234dd3b0bf60c9b7c2c371f6c96a6', 8, 25250, 0, 0, 'Light'), @('78d27fca6e096596e89cf22056b5d743', 4, 400, -2, 0, 'Light'), @('140991e7f20188d0db5b06a721749c8d', 7, 1950, -3, 1, 'Medium'), @('b13fcc277e2441a5ffb36d003bf9ea1b', 8, 4950, -3, 1, 'Medium'), @('41578dd782d10d293291e378b8a222cc', 12, 15150, -5, 1, 'Heavy'))) { $kinds[$row[0]] = $row[1..5] }
$script:w = $null
function New-World { $script:w = @{ friends = 'Dog'; ranks = @{}; money = 2000; stock = @(); suits = @(); next = 0; chest = @(); dead = @(); returned = 0; riding = $false; gone = @(); units = @{ Horse = @(18, 11, 16, 50, 1, 3, -3, 0); Bear = @(15, 11, 14, 40, 2, 5, -1, 1); Man = @(17, 11, 16, 30, 0, 2, 0, 2); Dog = @(16, 13, 14, 40, 3, 2, 3, 1) }; training = @{ Horse = @('None','Light'); Bear = @('None','Light'); Man = @('None','Light','Medium','Heavy'); Dog = @('None') } } }
# What a kind takes from the wearer's speed: 15 feet from 50, 10 from 30 and 40.
function Drag([string]$Unit, [string]$Guid) { return $(if (-not $Guid -or -not $kinds[$Guid][3]) { 0 } elseif ($w.units[$Unit][3] -ge 50) { -15 } else { -10 }) }
# Armor class and speed of a unit in a suit, or in none; a check with more on the unit than a suit replaces this.
function Sums([string]$Unit, [string]$Guid) { return @(($w.units[$Unit][0] + $(if ($Guid) { $kinds[$Guid][0] } else { 0 })), ($w.units[$Unit][3] + (Drag $Unit $Guid))) }
# Never nothing: of a list that begins with two nothings, Windows PowerShell hands a pipeline none of the rest.
function Signed([string]$Name, [int]$Value) { if ($Value) { "$Name $(if ($Value -gt 0) { '+' })$Value" } else { '' } }
# What a suit takes from Mobility, Athletics and Stealth of its wearer; a check where a load does that too replaces this.
function Hinder([string]$Unit, [string]$Guid) { return $(if ($Guid) { [int]$kinds[$Guid][2] } else { 0 }) }
function Checks-Text([string]$Unit, [string]$Old, [string]$New, [bool]$Whole = $false) { return (Signed $(if ($Whole) { 'Mobility, Athletics and Stealth' } else { 'armor checks' }) ((Hinder $Unit $New) - (Hinder $Unit $Old))) }
function Offer([string]$Unit, [string]$Guid, [int]$Marks = 0) {
    $old = $w.suits | Where-Object { $_.on -ceq $Unit } | ForEach-Object { $_.guid } | Select-Object -First 1; $now = Sums $Unit $old; $then = Sums $Unit $Guid; $ac = $then[0] + $Marks - $now[0]
    $parts = @((Signed 'AC' $ac), (Signed 'speed' ($then[1] - $now[1])), (Checks-Text $Unit $old $Guid) | Where-Object { $_ }) + @(Gift-Text $old $Guid | Where-Object { $_ })
    return 'put on: ' + $(if (-not $parts.Count) { 'no change' } else { $(if (-not $ac) { 'no AC gain, ' }) + ($parts -join ', ') })
}
function Look([string]$Unit, [string]$Suit = '') {
    $n = $w.units[$Unit]; $worn = $w.suits | Where-Object { $_.on -ceq $Unit } | Select-Object -First 1; $k = $(if ($worn) { $kinds[$worn.guid] } else { @(0, 0, 0, 0, '') })
    $look = @{ unit = $Unit; level = 1; size = 'Large'; dead = $w.dead -ccontains $Unit; life = $(if ($w.dead -ccontains $Unit) { 'Dead' } else { 'Conscious' }); finally = $w.dead -ccontains $Unit; door = $false; hp = 13; whole = $true; stash = @($w.chest | Where-Object { $_ } | ForEach-Object { @{ item = "Suit:$($_.guid)"; id = $_.id; count = 1 } }); returned = $w.returned; money = $w.money; mounted = $w.riding; pet = $Unit -cne 'Man'; kind = "${Unit}Unit:$($kindOf[$Unit])"; owner = $(if ($Unit -ceq 'Man') { $null } elseif ($Unit -ceq $w.friends) { 'Friend' } else { 'Man' }); ac = $n[0] + $k[0]; touch = $n[1]; flatFooted = $n[2] + $k[0]; speed = $n[3] + $(if ($worn) { Drag $Unit $worn.guid } else { 0 }); mobility = $n[4] + $k[2]; athletics = $n[5] + $k[2]; stealth = $n[6] + $k[2]; attack = $n[7]; weapon = 'Bite'; dexterity = 1; attacks = @('Bite','Hoof','Hoof' | ForEach-Object { @{ weapon = $_; bonus = $n[7] + 3 } })
        armor = @(if ($worn) { $k[0] } elseif ($Unit -ceq 'Man') { 5 }); worn = $(if ($worn) { @{ item = "KMC_Suit:$($worn.guid)"; id = $worn.id; wielder = $true; listed = $true; marks = @($worn.marks | Where-Object { $_ }) } } elseif ($Unit -ceq 'Man') { @{ item = 'Scalemail:0'; id = 77; wielder = $true; listed = $true; marks = @() } } else { $null })
        slot = @{ locked = $false; active = $true; polymorphed = $false; canRemove = $true }; training = $w.training[$Unit]; trainingRank = [int]$w.ranks[$Unit]; wearer = $(if ($Unit -ceq 'Man') { 'no animal' } else { $null })
        suits = @($w.suits | Where-Object { $_.guid -cne $O } | ForEach-Object { @{ item = "Suit:$($_.guid)"; id = $_.id; worn = $null -ne $_.on; count = 1; marks = @($_.marks | Where-Object { $_ }); on = $_.on; onLives = $(if ($_.on) { $w.gone -cnotcontains $_.on } else { $null }) } })
        stocked = @($w.stock | Group-Object { $_.guid } | ForEach-Object { @{ item = "Suit:$($_.Name)"; id = $_.Group[0].id; count = $_.Count; marks = @($_.Group[0].marks) } }); guarded = @($w.suits | Where-Object { $_.guid -cne $O } | ForEach-Object { "party inventory [inventory] holds $($KmcSuits[$_.guid][0])$(if ($_.on) { ", worn by $($_.on)" })" }) }
    $look.armors = @(@{ item = 'Scalemail:0'; id = 77; worn = $true; count = 1; on = 'Man'; onLives = $true }) + @($w.suits | Where-Object { $_.guid -ceq $O } | ForEach-Object { @{ item = "Armor:$O"; id = $_.id; worn = $null -ne $_.on; count = 1; on = $_.on; onLives = $(if ($_.on) { $true } else { $null }) } })
    $kept = $w.suits | Where-Object { $_.guid -ceq $Suit -and -not $_.on } | Select-Object -First 1
    if ($kept) { $t = $w.training[$Unit] -ccontains $kinds[$Suit][4]; $r = $Unit -cne 'Man'; $look.asks = @{ slotOpen = $true; slotTakesKind = $true; trained = $t; wearerRule = $r; itemTakes = $t -and $r; all = $t -and $r } }
    # Whose animal it is where a check says so; and beside a mod that lets an untrained animal wear a suit, what that costs its attacks.
    if ($w.ContainsKey('friends') -and @($w.friends) -ccontains $Unit) { $look.owner = 'Friend' }
    if ($w.ContainsKey('lax') -and $Unit -cne 'Man') {
        if ($look.ContainsKey('asks')) { $look.asks.itemTakes = $true; $look.asks.all = $true }
        if ($worn -and $w.training[$Unit] -cnotcontains $k[4]) { $look.attack += $k[2]; foreach ($one in $look.attacks) { $one.bonus += $k[2] } }
    }
    return Copy-Deep $look
}
function Shots([string]$Id, [int]$Count) { return @(1..$Count | ForEach-Object { @{ name = "$Id$_"; file = "movement-visuals/barding-$Id$_.png"; sha256 = 'a' * 64 } }) }
function Views([string]$Id) { return @('side','front','rear','play' | ForEach-Object { @{ name = "bareback-barding-$Id-$_"; file = "movement-visuals/sprint5-bareback-barding-$Id-$_.png"; sha256 = ([string][char](97 + [Array]::IndexOf(@('side','front','rear','play'), $_))) * 64; error = $null } }) }
# The list as the mod makes it: what the animal wears first, then each spare suit.
function Rows([string]$Unit, [bool]$Laid = $false, [bool]$Locked = $false) {
    $own = { param($guid) $(if ($guid -ceq $O) { 'Leather Armor' } else { $KmcSuits[$guid][0] }) }; $list = @($w.suits | Where-Object { -not $_.on -or $_.on -ceq $Unit } | Sort-Object { $_.on -cne $Unit })
    return @($(if ($Laid) { 'Back to the equipment' } else { 'Barding' })) + @($list | ForEach-Object { if ($_.guid -ceq $O) { if ($_.on) { "$(& $own $_.guid): worn; not barding" } } elseif ($Locked) { "$(& $own $_.guid): $(if ($_.on) { 'worn; ' })its armor cannot be changed now" } elseif ($_.on -ceq $Unit) { "$(& $own $_.guid): worn, take off" } elseif ($w.training[$Unit] -ccontains $kinds[$_.guid][4]) { "$(& $own $_.guid): $(Offer $Unit $_.guid @($_.marks | Where-Object { $_ }).Count)" } else { "$(& $own $_.guid): not trained for $($kinds[$_.guid][4].ToLowerInvariant()) armor" } })
}
function Act([string]$Id, [string]$Unit, [string]$Act, [string]$Suit = '', [string]$Answer = '', [string]$By = '') {
    $r = @{ injected = $true; act = $Act; before = Look $Unit $Suit }; $top = @{ reached = $true; met = @('Slot') }
    if ($Act -ceq 'stock') { $w.next++; $w.stock += @{ guid = $Suit; id = $w.next; on = $null; marks = @() }; $w.money = [Math]::Max($(if ($kinds[$Suit][1] -gt 2000) { $kinds[$Suit][1] + 2000 } else { 2000 }), $w.money) }
    if ($Act -ceq 'purse') { $w.money = [Math]::Max($w.money, 2000) }
    if ($Act -ceq 'shelf') {
        $r += @{ trader = @{ name = 'Oleg'; ownTable = $true }; shots = Shots $Id 1; left = $true; others = @{ kinds = 84; missing = @(); rows = @(10..93 | ForEach-Object { "goods-${_}x1" }) }
            shelf = @($w.stock | Group-Object { $_.guid } | ForEach-Object { $s = $KmcSuits[$_.Name]; @{ item = "Suit:$($_.Name)"; count = $_.Count; name = $s[0]; text = 'Cut for an animal companion.'; kind = "$($(if ($s[0] -clike 'Breast*') { 'Medium' } elseif ($s[0] -clike 'Full*') { 'Heavy' } else { 'Light' })) Barding - $($s[0] -creplace ' Barding.*')"; icon = 'Icon'; weight = [double]$s[2]; price = $s[1]; back = [int][Math]::Floor($s[1] / 4); reached = $true; drawn = @{ number = "$($_.Count)"; icon = 'Icon' }; enchantments = @(if ($s[3]) { "ArmorEnhancementBonus$($s[3]):$($KmcMagic[$s[3]])" }) } }) }
    }
    if ($Act -ceq 'ordinary') { $w.next++; $w.suits += @{ guid = $Suit; id = $w.next; on = $null; marks = @() } }
    if ($Act -ceq 'stash') { $x = @($w.suits | Where-Object { $_.guid -ceq $Suit -and -not $_.on })[0]; $r.thing = $x.id; $w.suits = @($w.suits | Where-Object { $_.id -ne $x.id }); $w.chest += $x }
    if ($Act -ceq 'fetch') { $x = $w.chest[0]; $r.thing = $x.id; $w.chest = @(); $w.suits += $x }
    if ($Act -cin 'buy','sell') {
        $buy = $Act -ceq 'buy'; $from = $(if ($buy) { $w.stock } else { $w.suits }); $thing = @($from | Where-Object { $_.guid -ceq $Suit -and -not $_.on })[0]; $price = $(if ($buy) { $kinds[$Suit][1] } else { [int][Math]::Floor($kinds[$Suit][1] / 4) })
        $goes = $thing; if ($buy -and @($from | Where-Object { $_.guid -ceq $Suit }).Count -gt 1) { $goes = @($from | Where-Object { $_.guid -ceq $Suit })[-1]; $w.next++; $goes.id = $w.next }
        if ($buy) { $w.stock = @($w.stock | Where-Object { $_.id -ne $goes.id }); $w.suits += $goes; $deal = -$price } else { $w.suits = @($w.suits | Where-Object { $_.id -ne $thing.id }); $w.stock += $thing; $deal = $price }
        $r += @{ trader = @{ name = 'Oleg'; ownTable = $true }; listed = $true; thing = $thing.id; name = 'Suit'; price = $price; pick = $top; deal = $deal; shownDeal = @("$(if ($deal -gt 0) { '+' })$deal"); shownMoney = "$($w.money)"; button = $top; shots = Shots $Id 1; left = $true }
        $w.money += $deal; $r.shownMoneyAfter = "$($w.money)"
    }
    if ($Act -cin 'wear','off') {
        $panel = $Unit -cne 'Man' -and $By -cnotin 'slot','drag'; $own = { param($guid) $(if ($guid -ceq $O) { 'Leather Armor' } else { $KmcSuits[$guid][0] }) }
        $r += @{ portrait = $true; animal = $Unit; ownPlace = $true; click = $top; shots = Shots $Id 2; route = $(if ($panel) { 'panel' } else { 'native' }); place = @{ reached = -not $panel -or [bool]$By; met = @('Papers/BlockRaycast') } }
        if ($panel) { $r.rows = Rows $Unit ($By -ceq 'list') }
        $old = $w.suits | Where-Object { $_.on -ceq $Unit } | Select-Object -First 1
        if ($Act -ceq 'off') { $r.thing = $old.id; $r.done = -not ($panel -and $old.guid -ceq $O); if ($r.done) { $old.on = $null; $r.returned = $true } }
        else {
            $new = @($w.suits | Where-Object { $_.guid -ceq $Suit -and -not $_.on })[0]; $r.thing = $new.id; $r.done = [bool]$r.before.asks.all -and -not $Answer
            if ($old -and $panel -and $r.before.asks.all) { $r.asked = @("Put $(& $own $new.guid) on $Unit instead of $(& $own $old.guid)?`nArmor Class $($r.before.ac) to $((Sums $Unit $new.guid)[0]), speed $($r.before.speed) to $((Sums $Unit $new.guid)[1]).`n$($c = Checks-Text $Unit $old.guid $new.guid $true; if ($c) { "$c.`n" })$($g = Gift-Text $old.guid $new.guid; if ($g) { "$($g.Substring(0, 1).ToUpperInvariant())$($g.Substring(1)).`n" })$(& $own $old.guid) goes back to your inventory.", 'Yes', 'No'); $r.heldWhileAsked = $true; $r.answer = $top; $r.shots = Shots $Id 3 }
            if ($r.done) { if ($old) { $old.on = $null }; $new.on = $Unit }
        }
    }
    $r.after = Look $Unit $Suit; if ($Act -cin 'wear','off') { $r.sheet = @{ ac = "$($r.after.ac)"; touch = "$($r.after.touch)"; flatFooted = "$($r.after.flatFooted)"; speed = "$($r.after.speed)" } }
    if ($Act -cin 'wear','off') {
        $r.outcome = $(if ($Answer) { @{ no = 'cancelled'; late = 'the list has changed'; closing = 'the page is gone'; locked = 'its armor cannot be changed now' }[$Answer] } else { 'done' }); $r.gesture = $(if ($By -ceq 'drag') { 'drag' } elseif ($By -ceq 'list' -or $panel) { 'one click' } else { 'double click' })
        $r.locks = @('Belt=0', "Armor=$([int]($Answer -ceq 'locked'))", 'Head=1'); $r.locksAfter = $r.locks; $now = $(if ($r.after.worn) { $r.after.worn.id } else { $null }); if ($By -ceq 'drag') { $r.drawn = $true }
        $gone = -not $panel -or ($By -ceq 'list' -and $Answer -ceq 'late') -or $Answer -ceq 'closing'; if ($Answer -ceq 'closing') { $r.closing = @{ window = $false; page = $true; current = $Unit } }
        $r.shownThen = @{ slot = $now; list = $(if ($gone) { $null } else { Rows $Unit ($By -ceq 'list') ($Answer -ceq 'locked') }); wornRow = $(if ($gone -or $null -eq $now) { 0 } else { $now }) }
    }
    if ($By) {
        $r.slotShows = $(if ($r.after.worn) { $r.after.worn.id } else { $null }); $r.slotReached = $true
        if ($By -ceq 'list') { $r.open = $top; $r.back = $top; $r.closed = $true; $r.shots = Shots $Id (@($r.shots).Count + 1) }
    }
    return @{ id = $Id; do = 'barding'; result = $r }
}

# ---- readers on records
function Try-Reader([string]$What, [string]$Refusal, [scriptblock]$Read) {
    $said = $null; try { [void](& $Read) } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    Pass $What
}
# A made-up run comes to its reader in the very shape the common reader hands over (Assert-KmcCavalierPlanEvidence), with the plan as it is written.
function As-Handed([string]$Plan, $Run) {
    $handed = [ordered]@{ id = "cav08-plan-$Plan-01"; plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$Plan.json")); steps = @(); events = @(); forced = @(); units = $null; actors = $null; party = @(); finish = $null; minimalLion = $false; mountCharges = $true; strikePlans = $true }
    foreach ($p in $Run.PSObject.Properties) { if (-not $handed.Contains($p.Name) -or $p.Name -cin 'id','plan') { throw "A made-up run brings its own $($p.Name)." }; $handed[$p.Name] = $p.Value }
    return [pscustomobject]$handed
}
function Test-Plan([string]$Plan, $Sound, [string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $run = As-Handed $Plan (Copy-Deep $Sound); & $Change; $KmcTold.Clear(); Try-Reader "${Plan}: $What" $Refusal { & "$plans/$Plan.assert.ps1" $run }
    # A game is refused if its reader asks other cases than the plan names, or in another order; so is a made-up run that is accepted.
    if (-not $Refusal -and ($KmcTold -join '|') -cne (@($run.plan.cases) -join '|')) { throw "FAIL ${Plan}: its reader asks $($KmcTold.Count) cases that are not the $(@($run.plan.cases).Count) the plan names: $(@(Compare-Object @($run.plan.cases) $KmcTold | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" }) -join '; ')" } }
# A wrong number that the sheet shows as well, so that only the rule itself can find it.
function Truly($R, [string]$Number, [int]$Value) { $R.after.$Number = $Value; $R.sheet.$Number = "$Value" }
function Row([string]$Id) { return @($run.steps | Where-Object { $_.id -ceq $Id })[0].result }
# What the test host measures of drawn armor in a sound run (RuntimeAutomationHost.BardingDrawn.cs): how it lies on the coat, how it stands to its rider, and what was seen of a ride.
function Model-Parts([double]$Middle, [double]$Far, [double]$Under) { foreach ($a in 'front','middle','rear') { foreach ($b in 'lower','upper') { foreach ($c in 'left','right') { @{ part = "$a-$b-$c"; points = 40; middle = $Middle; far = $Far; under = $Under } } } } }
function Model-Lies { return @{ worn = @(Model-Parts 0.02 0.07 0.02); lifted = @(Model-Parts 0.36 0.4 0.0); pressed = @(Model-Parts 0.0 0.01 0.8)
    panels = @(0..5 | ForEach-Object { @{ panel = $_; points = 40; middle = 0.03; far = 0.08; under = 0.05 } }); sunk = @{ points = 40; middle = 0.0; far = 0.0; under = 0.95 }; loose = @{ points = 40; middle = 0.33; far = 0.36; under = 0.0 }; covered = @(0..9 | ForEach-Object { 0.1 }); concealed = 0.95 } }
function Model-Rider { return @{ bodies = 1; unread = 0; points = 2077; worn = @{ inside = 6; deep = 1; deepest = 0.021; at = @(0, 0, 0); where = @{ LCalf = 1 } }; uncut = @{ inside = 300; deep = 180; deepest = 0.11; at = @(0, 0, 0); where = @{ LCalf = 60; LThigh = 40; RCalf = 50; RThigh = 30 } } } }
function Model-Motion([string[]]$Kinds) { $m = @{}; foreach ($k in $Kinds) { $m[$k] = @{ looks = 4; asked = 520; unread = 0; deep = 3; deepest = 0.031; middle = 0.05; under = 0.1; far = 0.14; panel = 0.07; where = @{ RCalf = 3 }; lasts = Model-Lasts } }; return $m }
function Model-Lasts { return @{ panels = 6; pieces = 10; buried = 0.05; away = 0.04; covered = 0.1; leg = 1; legDeep = 0.024 } }
function Model-Always([int]$From = 0, [int]$To = 0, [int[]]$Blows = @()) { return (Model-Lasts) + @{ looks = 9; missed = 0; from = $From; to = $To; blows = @($Blows) } }
# A seat step's own record: on a saddled animal (the pelvis from the chest), on a bare back (the hips from the seat's place), and at a place of its own that hangs on no bone (the Mammoth's).
function Model-Seated([bool]$Saddle = $true, [bool]$Own = $false) { $s = @{ unit = 'rider'; mounted = $true; poseHealthy = $true; presentation = 'relationship=Mounted;seatGeometry={unavailable};seatCalibration=bareback;'; seat = @{ pelvis = @{ x = 0.0; y = 1.73; z = 0.1 }; hips = @{ x = 0.0; y = 1.7; z = 0.1 } } }
    if ($Own) { $s.presentation = 'relationship=Mounted;seatGeometry={unavailable};seatCalibration=none(no animated saddle);attachmentLease=True;' }
    elseif ($Saddle) { $s.presentation = 'relationship=Mounted;seatGeometry={pelvisMountLocal=(0.0198, 2.2040, 0.2810);chestMountLocal=(-0.0002, 1.4936, 0.4754);chestWorld=(1.0, 2.0, 3.0)};' } else { $s.seat.declaredSeatTop = @{ x = 0.0; y = 1.6; z = 0.12 } }; return ,@($s) }
function Model-Seat { return @{ skins = 1; lost = 0; triangles = 8000; points = 700; bones = @{ Pelvis = @(0, 1.7, 0); Head = @(0, 2.4, 0); L_foot = @(-0.4, 1.1, 0.1); R_foot = @(0.4, 1.1, 0.1) } } }
