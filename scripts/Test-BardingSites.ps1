# Barding, Sprint 05, sites (docs/missions/barding/SPRINT-05-LOOT.md). Offline: what a plan may do at the place of a find, the reader of barding-sites on made-up runs, and the rules of the
# rows with the installed game's own classes (scenario Barding). Not a game run: that is the plan barding-sites itself.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
function Plan-Of { return ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-sites.json")) }
function Refused([string]$What, [string]$Refusal, [scriptblock]$Change) {
    $plan = Plan-Of; & $Change; $said = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $said = $_.Exception.Message }
    if ([string]$said -cnotlike "*$Refusal*") { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }; Pass $What
}
function Without([string[]]$Ids) { $plan.steps = @($plan.steps | Where-Object { $Ids -cnotcontains $_.id }) }
function Step([string]$Id) { return @($plan.steps | Where-Object { $_.id -ceq $Id })[0] }
Assert-KmcCavalierPlanDocument (Plan-Of); Pass 'barding-sites is accepted as written'
Refused 'a find looked for in another place' 'not at the place of that find' { (Step 'look-fort').find = 'Cartguard' }
Refused 'a find looked for at home' 'not at the place of that find' { Without 'fort-before' }
Refused 'a former place of another find' 'no single thing' { (Step 'look-former').find = 'Cartguard' ; (Step 'look-former').id = 'x'; $x = Step 'x'; $plan.steps = @($plan.steps | Where-Object { $_.id -cne 'x' }); $plan.steps = @($plan.steps | ForEach-Object { $_; if ($_.id -ceq 'look-hodag') { $x } }) }
Refused 'a former place that is opened' 'no single thing' { $x = Step 'take-stag'; $x | Add-Member former $true }
Refused 'a former place that is none' 'no single thing' { (Step 'look-former').former = $false }
Refused 'an unknown find' 'not at the place of that find' { (Step 'look-fort').find = 'Rainhoof' }
Refused 'an offer that begins twice' 'more than once' { (Step 'look-fort').act = 'offer'; $x = Step 'look-fort'; $x.PSObject.Properties.Remove('find') }
Refused 'a container the Horse opens' 'no single thing' { (Step 'take-stag').unit = 'riderMount' }
Refused 'a suit put back' 'no single thing' { (Step 'take-stag').take = 'back' }
Refused 'something else taken' 'no single thing' { (Step 'take-stag').take = 'cloak' }
Refused 'a look that takes' 'no single thing' { (Step 'take-stag').act = 'look' }
Refused 'a place thrown away while the party is in it' 'throws away no place' { (Step 'retire').find = 'Cartguard' }
Refused 'a place thrown away from home' 'throws away no place' { $x = Step 'retire'; $rest = @($plan.steps | Where-Object { $_.id -cne 'retire' }); $plan.steps = @($rest[0]) + $x + @($rest | Select-Object -Skip 1) }
Refused 'boxes cleared at the grassland' 'no single thing' { $x = Step 'take-outrider'; $x.act = 'clear'; $x.PSObject.Properties.Remove('take') }
Refused 'boxes the Horse clears' 'no single thing' { $x = Step 'take-stag'; $x.act = 'clear'; $x.unit = 'riderMount'; $x.PSObject.Properties.Remove('take') }
Refused 'an attack at the place of a find' "away from the plan's own area" { $x = Step 'quiet-fort'; $x.do = 'stop'; $x.PSObject.Properties.Remove('act'); $x.PSObject.Properties.Remove('find'); $x | Add-Member actor 'rider' }
Refused 'a journey in the saddle' 'needs a party on foot' { Without 'foot' }
Refused 'an end away from home' 'does not lead home' { Without 'home','wear','worn','off' }

$errands = Get-KmcPlanErrands (Plan-Of).steps; if (($errands['take-stag'] -join ',') -cne 'rider:UnitInteractWithObject,rider:UnitMoveTo' -or ($errands['take-cart'] -join ',') -cne 'rider:UnitInteractWithObject,riderMount:UnitMoveTo' -or $errands.Count -ne 7) { throw 'FAIL the orders at the containers' }; Pass 'whoever is sent opens the container, and from the saddle the mount walks'

# ---- the plan's reader
New-World; $w.training.Horse = @('None','Light'); $stag = '9f02805c56462ebf2ee3a783439e6c66'; $kinds[$stag] = @(4, 2250, 0, 0, 'Light'); $courier = 'a8655d77220e123dfc042b590a242ac2'; $outrider = 'df4f8d2cd280e075d5b3c6e307d66731'
$gold = 'f2bc0997c24e573448c6c91d2be88afa'; $dagger = 'aa514dbf4c3d61f4e9c0738bd4d373cb'; $cure = 'd52566ae8cbe8dc4dae977ef51c27d91'; $cloak = '4aea6773c1da01c42bd382c1b7c384bc'; $blade = '539d7b188db4a24449cdffa46171f8bf'; $scroll = 'd784ca4606b0e534786a140c1debf7d7'; $n = 10
# As the game keeps them: coins, rations and draughts on one pile, of arms and armor each piece for itself.
function Things($Goods, [string[]]$Single = @()) { return @(foreach ($g in $Goods.Keys) { if ($Single -ccontains $g) { 1..$Goods[$g] | ForEach-Object { $script:n++; @{ item = $g; count = 1; id = $script:n } } } else { $script:n++; @{ item = $g; count = $Goods[$g]; id = $script:n } } }) }
$grassGoods = [ordered]@{ $blade = 1; 'efa6c2ee9e630384188a50b1ce6600fe' = 17 }
$places = [ordered]@{
    fort = @{ suit = $stag; name = 'Stagrunner'; list = 'ba2429d0f5b0f7043af90e00ee9d34a1'; area = '083fa331576e43047b3159d32c3474e5'; box = '8c4b6427-8cbf-489e-89a2-ff7b018cd71b'; things = Things ([ordered]@{ $gold = 19; '0e0a31aaffda6464d9dd7fe97a14d267' = 1; 'bc93a78d71bef084fa155e529660ed0d' = 1; $dagger = 2 }) $dagger; here = $false; noted = $false }
    hodag = @{ suit = '9b5900e0cc020332de6430ac46ee0509'; name = 'Cartguard'; list = 'da9b19f85f722ea41bf67489b01c35ed'; area = 'b73e04776eac5e7499b1dbfd1690f4cd'; box = '9dc89475-b413-4bde-8811-651e7fe8e32c'; things = Things ([ordered]@{ $cure = 4; '42f01c3ad12d4f84c93f89e165384780' = 1 }); here = $false; noted = $false }
    grass = @{ suit = $outrider; name = 'The Last Outrider'; list = '9e0182371c1285c4a92bd82505a52bdb'; area = '609170613556500419cc6e051db1dc0a'; box = 'a623aa52-91d8-4017-9219-da489fc832c3'; things = Things $grassGoods; here = $false; noted = $false }
    harbor = @{ suit = $courier; name = "The King's Courier"; list = '1b319e91ea2c9a343920fe60291bcb55'; area = '87eb9e17e4d796741960c48b0226e124'; box = '31696a9e-937e-4ef6-bf4f-c9f27de8c424'; things = Things ([ordered]@{ 'f4cef3ba1a15b0f4fa7fd66b602ff32b' = 2; $scroll = 2; 'f59bd0c7c1f32074aa898b7cdcc563a3' = 1; '550aee738b3c3fc40b7be5dba9d152c0' = 1; $gold = 344 }) 'f4cef3ba1a15b0f4fa7fd66b602ff32b'; here = $false; noted = $false }
}
$old = @{ suit = $stag; name = 'Stagrunner'; list = '666567493e164a441abe48a38f06957b'; area = $places.fort.area; box = 'ef1ca02a-1fc3-4a2c-a3c6-b5197e038469'; things = Things ([ordered]@{ $cloak = 1 }); here = $false; noted = $false }
$script:bags = @(); $script:offered = $false; $script:here = $null; $script:new = 500; $s = @()
function Site-Look([string]$At) {
    $p = $(if ($At -ceq 'old') { $old } else { $places[$At] })
    return Copy-Deep @{ area = $p.area; container = $p.box; name = "Box$At"; at = @(1, 0, 1); player = @(9, 0, 9); distance = 11.3; lists = @($p.list); revealed = $true; noticed = $true; usable = $true; kind = 'Chest'; unlocked = $p.ContainsKey('open'); trap = $null; locks = @(if ($At -ceq 'old') { @{ kind = 'DisableDeviceRestriction'; dc = 22 } }); items = @($p.things)
        noted = $p.noted; had = $p.here; remembers = @(if ($p.here) { "holds $($p.name)"; "remembers $($p.name)" }); elsewhere = @(if ($At -ceq 'old' -and $places.fort.here) { $places.fort.box }); neighbours = @(@{ id = 'near'; at = @(2, 0, 2); items = @(@{ item = $cure; count = 1; id = 9; name = 'Cure' }) }); bags = @($bags); money = 2000; foes = 3; foesNear = 0; references = @() }
}
function Go([string]$Id, [string]$At) {
    $from = $(if ($here) { $places[$here].area } else { 'c49315fe499f0e5468af6f19242499a2' }); $script:here = $At; $p = $places[$At]; $script:s += @{ id = $Id; do = 'travel'; result = @{ injected = $true; from = $from; to = $p.area; area = $p.area; autoSave = 'None'; loads = 1; writes = 0; seconds = 20.0 } }
    # A suit that was passed by is another piece at the next visit.
    $p.things = @($p.things | Where-Object { $_.item -cne $p.suit }); if ($offered -and -not $p.noted) { $script:new++; $p.things = @($p.things) + @{ item = $p.suit; count = 1; id = $script:new; name = $p.name }; $p.here = $true }
    $script:s += @{ id = "look-$Id"; do = 'site'; result = @{ injected = $true; act = 'look'; before = Site-Look $At } }
}
function Quiet([string]$Id) { $script:s += @{ id = "quiet-$Id"; do = 'site'; result = @{ injected = $true; act = 'quiet'; foes = @('Bandit'); zones = @('Zone') } } }
function Open-It([string]$Id, [string]$Take, [bool]$Mounted = $false) {
    $p = $places[$here]; $r = @{ injected = $true; act = 'open'; mounted = $Mounted; before = Site-Look $here; available = $true; clicked = $true; orders = @(@{ by = 'Man'; on = $p.box; result = 'Success' }); near = 1.4; checks = @()
        window = @{ mode = 'Default'; containers = 1; own = $true; bags = $false; title = 'Chest' }; pick = @{ reached = $true; met = @('Slot') }; shots = Shots $Id 2; there = @(Shots "$Id-there" 1) }
    if (-not $Mounted) { $r.walk = @{ joined = $true; result = 'Success'; seconds = 6.1; left = 0.1; arrived = $true; from = @(9, 0, 9); goal = @(1, 0, 2) }; if ($Id -cin 'take-stag','take-courier','take-outrider') { $entry = @{ 'take-stag' = 'StagLordFort_StagFortOut'; 'take-courier' = 'PitaxTownPort_Enter'; 'take-outrider' = 'BrevoyBorderlandsOutdoor_BattleStart' }[$Id]; $r.walk.entry = @{ injected = $true; name = $entry }; $r.walk.entries = @(@{ name = $entry; at = @(9.2, 0, 9.1); joined = $true }, @{ name = 'FirstEntry'; at = @(60, 0, 45); joined = $false }) }; if ($Id -cin 'shut-again','rest-outrider') { $r.walk.from = @(1, 0, 2.4); $r.before.player = @(1, 0, 2.4) } }
    $p.open = $true; if ($Take -ceq 'all') { $p.things = @() }
    if ($Take -ceq 'suit') { $x = @($p.things | Where-Object { $_.item -ceq $p.suit })[0]; $r.thing = $x.id; $r.shown = $p.name; $r.shownAfter = $p.name; $r.identifiedBefore = $false; $r.identified = $true; $p.things = @($p.things | Where-Object { $_.id -ne $x.id }); $p.here = $false; $p.noted = $true; $script:bags = @($bags) + $x }
    if ($Take -ceq 'nothing') { $r.Remove('pick') }
    $r.after = Site-Look $here; $r.after.player = @(1, 0, 2.1); $script:s += @{ id = $Id; do = 'site'; result = $r }
}
$s += Act 'bare' 'Horse' 'look'
Go 'fort-before' 'fort'; Go 'hodag-before' 'hodag'; Quiet 'hodag-before'; Open-It 'empty' 'all'
$script:offered = $true; $s += @{ id = 'offer'; do = 'site'; result = @{ injected = $true; act = 'offer'; before = @(); after = @($places.Values | ForEach-Object { "$($_.list) $($_.suit) 1" }) } }
Go 'fort' 'fort'; $s += @{ id = 'look-former'; do = 'site'; result = @{ injected = $true; act = 'look'; before = Site-Look 'old' } }; Quiet 'fort'; Open-It 'take-stag' 'suit'; Open-It 'shut-again' 'nothing'
Go 'grass' 'grass'; Go 'harbor' 'harbor'; Quiet 'harbor'; Open-It 'take-courier' 'suit'; Go 'grass-again' 'grass'; Quiet 'grass-again'; Open-It 'take-outrider' 'suit'; Open-It 'rest-outrider' 'all'; Go 'hodag' 'hodag'; Quiet 'hodag'; Open-It 'take-cart' 'suit' $true
$s += @{ id = 'retire'; do = 'site'; result = @{ injected = $true; act = 'retire'; named = @(); namedAfter = @() } }; [void]$places.grass.Remove('open'); $places.grass.things = Things $grassGoods; Go 'fort-last' 'fort'; Go 'grass-anew' 'grass'
$home0 = 'c49315fe499f0e5468af6f19242499a2'; $s += @{ id = 'home'; do = 'travel'; result = @{ injected = $true; from = $places.grass.area; to = $home0; area = $home0; autoSave = 'None'; loads = 1; writes = 0; seconds = 20.0 } }
foreach ($b in $bags) { $kinds[$b.item] = $(if ($b.item -ceq $stag) { $kinds[$stag] } else { @(7, 2950, -3, -15, 'Medium') }); $w.suits += @{ guid = $b.item; id = $b.id; on = $null; marks = @() } }
# Each has the magic of its kind and its gift.
function Enchanted([string]$Item) { $g = ($Item -split ':')[-1]; return @("ArmorEnhancementBonus$($KmcSuits[$g][3]):$($KmcMagic[$KmcSuits[$g][3]])", "Gift:$($KmcGiftMagic[$g])") }
$plain = ${function:Look}; function Look([string]$Unit, [string]$Suit = '') { $k = & $plain $Unit $Suit; foreach ($x in @($k.suits)) { $x.marks = @(Enchanted $x.item) }; if ($k.worn) { $k.worn.marks = @(Enchanted $k.worn.item); if ([string]$k.worn.item -clike "*:$stag") { $k.stealth += 5 } }; return $k }
$s += Act 'wear' 'Horse' 'wear' $stag; $s += Act 'worn' 'Horse' 'look'; $s += Act 'off' 'Horse' 'off'
$sound = @{ steps = $s; units = @{ riderMount = @{ id = 'Horse' }; rider = @{ id = 'Man' } } }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-sites' $sound $What $Refusal $Change }
function In-It([string]$Id, [string]$When = 'before') { return (Row $Id).$When }
Try-It 'a sound run' ''
Try-It 'a walk that ended a little beside its spot, and suits the member does not know' '' { $x = (Row 'take-courier').walk; $x.result = 'Interrupt'; $x.left = 0.53; foreach ($id in 'take-stag','take-courier','take-outrider','take-cart') { (Row $id).identified = $false } }
Try-It 'a suit there before the offer' 'suits in the container' { (In-It 'look-fort-before').items = @((In-It 'look-fort-before').items) + (Copy-Deep @{ item = $stag; count = 1; id = 3 }) }
Try-It 'a list with two rows' 'rows after it' { (Row 'offer').after = @((Row 'offer').after) + (Row 'offer').after[0] }
Try-It 'a list that lost its row' 'rows after it' { (Row 'offer').after = @((Row 'offer').after[0..2]) }
Try-It 'a former list with a row' 'rows after it' { (Row 'offer').after = @((Row 'offer').after) + "$($old.list) $stag 1" }
Try-It 'the old chest with a suit as well' 'suits in the container' { (In-It 'look-former').items = @((In-It 'look-former').items) + (Copy-Deep @{ item = $stag; count = 1; id = 3 }) }
Try-It 'an old chest that remembers a suit' 'whether the container remembers' { (In-It 'look-former').remembers = @('remembers Stagrunner') }
Try-It 'the new chest in the place of the old one' 'look-former, the container' { (Row 'look-former').before = Copy-Deep (In-It 'look-fort') }
Try-It 'two suits in one chest' 'suits in the container' { foreach ($x in (In-It 'look-fort').items) { if ($x.item -ceq $stag) { $x.count = 2 } } }
Try-It 'no suit in the emptied cart' 'suits in the container' { (In-It 'look-hodag').items = @() }
Try-It 'a cart that filled again' 'the rest of the emptied cart' { (In-It 'look-hodag').items = @((In-It 'look-hodag').items) + (Copy-Deep @{ item = $cure; count = 4; id = 12 }) }
Try-It 'an emptied cart nobody can open' 'can be opened' { (In-It 'look-hodag').usable = $false }
Try-It 'daggers that are gone' 'the goods of the chest' { (In-It 'look-fort').items = @((In-It 'look-fort').items | Where-Object { $_.item -cne $dagger }) }
Try-It 'one pile of gold too few in the harbor' 'the other goods' { foreach ($x in (In-It 'look-harbor').items) { if ($x.item -ceq $gold) { $x.count = 172 } } }
Try-It 'a suit that did not come again' 'suits in the container' { (In-It 'look-grass-again').items = @((In-It 'look-grass-again').items | Where-Object { $_.item -cne $outrider }) }
Try-It 'a suit that came again beside the first' 'suits in the container' { (In-It 'look-grass-again').items = @((In-It 'look-grass-again').items) + (Copy-Deep @{ item = $outrider; count = 1; id = 3 }) }
Try-It 'a suit passed by that the campaign notes as found' 'whether the campaign knows' { (In-It 'look-grass').noted = $true }
Try-It 'a place passed by that still names its suit' 'still named' { (In-It 'look-harbor').references = @("the Flintrock Grassland [$($places.grass.area)] remembers The Last Outrider") }
Try-It 'the suit in a neighbour as well' 'a neighbour has a suit' { (In-It 'look-harbor').neighbours[0].items[0].item = $courier }
Try-It 'the suit somewhere else in the place' 'elsewhere' { (In-It 'look-harbor').elsewhere = @('far') }
Try-It 'another container' 'the container' { (In-It 'take-outrider').container = 'other' }
Try-It 'another place' 'the journey' { (Row 'harbor').area = $places.fort.area }
Try-It 'a journey that saves' 'saves' { (Row 'harbor').writes = 1 }
Try-It 'a member who was carried there' 'nobody walked there' { (Row 'take-stag').walk.arrived = $false }
Try-It 'a member who was put beside the chest' 'did not begin at an entry' { (Row 'take-stag').walk.from = @(9, 0, 3) }
Try-It 'an entry beside the chest' 'nobody came walking' { $x = (Row 'take-courier').walk; $x.from = @(1, 0, 3); $x.entries[0].at = @(1, 0, 3) }
Try-It 'a member who already stood there' 'nobody came walking' { $x = (Row 'take-courier').walk; $x.PSObject.Properties.Remove('entry'); $x.from = $x.goal; $x.seconds = 0 }
Try-It 'an entry the place does not have' 'did not begin at an entry' { (Row 'take-courier').walk.entry.name = 'NoSuchPlace' }
Try-It 'an entry nobody recorded' 'did not begin at an entry' { (Row 'take-courier').walk.entries = @() }
Try-It 'a member put at another entry of the grassland' 'did not begin at an entry' { $x = (Row 'take-outrider').walk; $x.entry.name = 'BrevoyBorderlandsOutdoor_LebedaAmbush'; $x.entries[0].name = 'BrevoyBorderlandsOutdoor_LebedaAmbush' }
Try-It 'a member who came down from the ledge of the grassland on foot' 'nobody came walking' { $x = (Row 'take-outrider').walk; $x.PSObject.Properties.Remove('entry') }
Try-It 'a member put somewhere at the cart' 'did not begin at an entry' { $x = (Row 'empty').walk; $x | Add-Member entry ([pscustomobject]@{ name = 'CartEntry' }); $x | Add-Member entries (Copy-Deep @(, @{ name = 'CartEntry'; at = @(9, 0, 9); joined = $true })) }
Try-It 'a walk broken off on the way' 'nobody walked there' { $x = (Row 'take-courier').walk; $x.result = 'Interrupt'; $x.left = 1.2 }
Try-It 'a walk that does not say how far it was from its end' 'nobody walked there' { $x = (Row 'take-courier').walk; $x.result = 'Interrupt'; $x.left = $null }
Try-It 'a walk the game gave up' 'nobody walked there' { (Row 'take-courier').walk.result = 'Fail' }
Try-It 'a lock where none is known' 'its locks' { foreach ($look in 'before','after') { (Row 'take-stag').$look.locks = Copy-Deep @(, @{ kind = 'DisableDeviceRestriction'; dc = 22 }) } }
Try-It 'other daggers after a look into the chest' 'every piece in it' { $x = @((Row 'shut-again').after.items | Where-Object { $_.item -ceq $dagger })[0]; $x.id = 995 }
Try-It 'a cart that never remembers its suit' 'whether the container remembers' { foreach ($id in 'look-hodag','take-cart') { foreach ($look in 'before','after') { $x = Get-KmcPlanField (Row $id) $look; if ($x) { $x.remembers = @() } } } }
Try-It 'a window over two containers' 'not opened by a player' { (Row 'take-stag').window.containers = 2 }
Try-It 'a click on something above it' 'not opened by a player' { (Row 'take-stag').pick.reached = $false }
Try-It 'a window nobody ordered' 'no order of the game' { (Row 'take-stag').orders = @() }
Try-It 'the daggers taken with it' 'the rest of the container' { (Row 'take-stag').after.items = @() }
Try-It 'a suit that is copied' 'take-stag, all suits' { (Row 'take-stag').after.items = (Row 'take-stag').before.items }
Try-It 'another suit than the one taken' 'take-outrider, all suits' { (Row 'take-outrider').after.bags[-1].id = 99 }
Try-It 'gold with it' 'the gold' { (Row 'take-outrider').after.money = 2589 }
Try-It 'a suit without its name' 'its name' { (Row 'take-outrider').shown = 'Full Plate' }
Try-It 'a rider on foot at the cart' 'riding' { $x = Row 'take-cart'; $x.mounted = $false }
Try-It 'a suit that came back into the chest' 'look-fort-last, suits' { (In-It 'look-fort-last').items = @((In-It 'look-fort').items) }
Try-It 'a window with a side for the bags' 'not opened by a player' { (Row 'shut-again').window.bags = $true }
Try-It 'a chest robbed of the rest' 'look-fort-last, the rest' { (In-It 'look-fort-last').items = @() }
Try-It 'a suit lost on the way' 'the suits in the bags' { (In-It 'look-fort-last').bags = @((In-It 'look-fort-last').bags[0..2]) }
Try-It 'a copy that shows in the bags for a moment' 'take-stag, all suits' { $a = (Row 'take-stag').after; $one = Copy-Deep $a.bags[-1]; $one.id = 777; $a.bags = @($a.bags) + $one }
Try-It 'a suit that is in the bags and in the chest' 'suits in one place' { $b = (Row 'take-stag').before; $a = (Row 'take-stag').after; $one = $b.items[-1]; $b.bags = @($b.bags) + $one; $a.items = @($a.items) + $one }
Try-It 'a check at a container without a lock that failed' 'a check that failed' { (Row 'take-outrider').checks = Copy-Deep @(, @{ by = 'Man'; stat = 'SkillThievery'; dc = 22; d20 = 2; value = 1; passed = $false }) }
Try-It 'rations gone between the look and the opening' 'since the last look' { foreach ($a in (Row 'take-outrider').before, (Row 'take-outrider').after, (Row 'rest-outrider').before) { $a.items = @($a.items | Where-Object { $_.item -cne 'efa6c2ee9e630384188a50b1ce6600fe' }) } }
Try-It 'an extra suit in the bags for one step' 'since the last look' { foreach ($look in 'before','after') { $a = (Row 'take-outrider').$look; $a.bags = @($a.bags) + (Copy-Deep @{ item = $stag; count = 1; id = 778 }) } }
Try-It 'a cart somebody else opened' 'somebody else opened' { (Row 'take-cart').orders[0].by = 'Friend' }
Try-It 'an order for another container' 'somebody else opened' { (Row 'take-cart').orders[0].on = 'near' }
Try-It 'a member in the saddle whom the plan has on foot' 'take-stag, riding' { $r = Row 'take-stag'; $r.mounted = $true; $r.PSObject.Properties.Remove('walk') }
Try-It 'a member who already stood there and says he meant to walk far' 'did not end beside the container' { $r = Row 'empty'; $r.before.player = @(1, 0, 2); $r.walk.goal = @(9, 0, 9); $r.walk.from = @(1, 0, 2); $r.walk.left = 10.65 }
Try-It 'a walk that began somewhere else' 'did not end beside the container' { (Row 'empty').before.player = @(1, 0, 2) }
Try-It 'one find that turned into another on the way home' 'the suits on the way home' { foreach ($id in 'wear','worn','off') { foreach ($look in 'before','after') { foreach ($x in @((Row $id).$look.suits)) { if ([string]$x.item -clike '*9b5900e0cc020332de6430ac46ee0509') { $x.item = "Suit:$outrider" } } } } }
Try-It 'a find that lost its gift on the way home' 'the books: the magic of Cartguard' { foreach ($id in 'wear','worn','off') { foreach ($look in 'before','after') { foreach ($x in @((Row $id).$look.suits)) { if ([string]$x.item -clike '*9b5900e0cc020332de6430ac46ee0509') { $x.marks = @($x.marks | Select-Object -First 1) } } } } }
Try-It 'a rider who already stood beside the cart' 'nobody came riding' { (Row 'take-cart').before.player = @(1, 0, 2) }
Try-It 'gold lost on the way home' 'the gold on the way home' { foreach ($id in 'wear','worn','off') { foreach ($look in 'before','after') { (Row $id).$look.money = 0 } } }
Try-It 'a chest that had no suit out of its list' 'got its suit out of its list' { (In-It 'look-fort').had = $false }
Try-It 'a chest that forgets that its suit was taken' 'whether the campaign knows' { (In-It 'look-fort-last').noted = $false }
Try-It 'a chest that goes on naming a suit that was taken' 'whether the container remembers' { (Row 'take-stag').after.remembers = @('remembers Stagrunner') }
Try-It 'a second Cartguard that came home into the chest' 'other armor and the chest over all the journeys' { foreach ($id in 'wear','worn','off') { foreach ($look in 'before','after') { (Row $id).$look.stash = @(Copy-Deep @{ item = 'Suit:9b5900e0cc020332de6430ac46ee0509'; id = 98; count = 1; marks = @() }) } } }
Try-It 'the rider''s own armor lost on a journey' 'other armor and the chest over all the journeys' { foreach ($id in 'wear','worn','off') { foreach ($look in 'before','after') { (Row $id).$look.armors = @() } } }
Try-It 'a find worn at home by another Horse' 'the books: the animal' { foreach ($id in 'bare','wear','worn','off') { foreach ($look in 'before','after') { $l = (Row $id).$look; $l.unit = 'Dog'; foreach ($x in @($l.suits)) { if ($x.on) { $x.on = 'Dog' } } } } }
Try-It 'a cart opened from far away' 'm away' { (Row 'take-cart').near = 50 }
Try-It 'a suit of which nobody says whether it is identified' 'whether the suit is identified' { (Row 'take-outrider').identified = $null }
Try-It 'a second suit in a place made again' 'look-grass-anew, suits' { (In-It 'look-grass-anew').items = @((In-It 'look-grass').items) }
Try-It 'a place made again that will have it at the next visit' 'the campaign knows' { (In-It 'look-grass-anew').noted = $false }
Try-It 'a place made again that needs the mod' 'whether the container remembers' { (In-It 'look-grass-anew').remembers = @('remembers The Last Outrider') }
Try-It 'a place that was not made again' 'the goods of the new chest' { (In-It 'look-grass-anew').items = @() }
Try-It 'a chest that was not emptied before' 'the emptied chest' { (Row 'rest-outrider').after.items = (Row 'rest-outrider').before.items }
Try-It 'a lock that shut by itself' 'its lock since the last look' { (In-It 'look-fort-last').unlocked = $false }
Try-It 'gold gone while the chest is shut' 'the gold' { (Row 'shut-again').after.money = 0 }
Try-It 'another dagger than before' 'every piece of the rest' { $x = @((Row 'take-stag').after.items | Where-Object { $_.item -ceq $dagger })[0]; $x.id = 996 }
Try-It 'a place thrown away that still binds the campaign' 'what names the mod' { (Row 'retire').named = @("the Flintrock Grassland [$($places.grass.area)] remembers The Last Outrider") }
Try-It 'another suit worn at home' 'the slot and the bags' { (Row 'worn').after.worn.id = 99 }

& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The rows of the finds failed.' }
Write-Output "Barding sites: $($script:passed) checks passed."
