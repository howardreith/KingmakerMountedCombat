# Barding, Sprint 05, sites (docs/missions/barding/SPRINT-05-LOOT.md). Offline: what a plan may do at the place of a find, the reader of barding-sites on made-up runs, and the rules of the
# three rows with the installed game's own classes (scenario Barding). Not a game run: that is the plan barding-sites itself.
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
Refused 'an unknown find' 'not at the place of that find' { (Step 'look-fort').find = 'Rainhoof' }
Refused 'an offer that begins twice' 'more than once' { (Step 'look-fort').act = 'offer'; $x = Step 'look-fort'; $x.PSObject.Properties.Remove('find') }
Refused 'a container the Horse opens' 'no single thing' { (Step 'take-stag').unit = 'riderMount' }
Refused 'a suit put back' 'no single thing' { (Step 'take-stag').take = 'back' }
Refused 'something else taken' 'no single thing' { (Step 'take-stag').take = 'cloak' }
Refused 'a look that takes' 'no single thing' { (Step 'take-stag').act = 'look' }
Refused 'a place thrown away while the party is in it' 'throws away no place' { (Step 'retire').find = 'Stagrunner' }
Refused 'a place thrown away from home' 'throws away no place' { $x = Step 'retire'; $rest = @($plan.steps | Where-Object { $_.id -cne 'retire' }); $plan.steps = @($rest[0]) + $x + @($rest | Select-Object -Skip 1) }
Refused 'boxes cleared at the tomb' 'no single thing' { $x = Step 'take-outrider'; $x.act = 'clear'; $x.PSObject.Properties.Remove('take') }
Refused 'boxes the Horse clears' 'no single thing' { (Step 'clear-boxes').unit = 'riderMount' }
Refused 'an attack at the place of a find' "away from the plan's own area" { $x = Step 'fingers'; $x.do = 'stop'; $x.PSObject.Properties.Remove('unit'); $x.PSObject.Properties.Remove('stat'); $x.PSObject.Properties.Remove('set'); $x | Add-Member actor 'rider' }
Refused 'a journey in the saddle' 'needs a party on foot' { Without 'foot' }
Refused 'an end away from home' 'does not lead home' { Without 'home','wear','worn','off' }

$errands = Get-KmcPlanErrands (Plan-Of).steps; if (($errands['take-stag'] -join ',') -cne 'rider:UnitInteractWithObject,rider:UnitMoveTo' -or ($errands['take-cart'] -join ',') -cne 'rider:UnitInteractWithObject,riderMount:UnitMoveTo' -or ($errands['clear-boxes'] -join ',') -cne 'rider:UnitInteractWithObject,rider:UnitMoveTo' -or $errands.Count -ne 7) { throw 'FAIL the orders at the containers' }; Pass 'whoever is sent opens the container, and from the saddle the mount walks'

# ---- the plan's reader
New-World; $w.training.Horse = @('None','Light'); $stag = '9f02805c56462ebf2ee3a783439e6c66'; $kinds[$stag] = @(4, 2250, 0, 0, 'Light')
$cloak = '4aea6773c1da01c42bd382c1b7c384bc'; $cure = 'd52566ae8cbe8dc4dae977ef51c27d91'; $heroism = '42f01c3ad12d4f84c93f89e165384780'; $tombGoods = [ordered]@{ 'f2bc0997c24e573448c6c91d2be88afa' = 589; 'c114efc6d19807646ab34a069303c019' = 1; 'd7963e1fcf260c148877afd3252dbc91' = 2; '9d0287136fe35344e855ff111cbb824d' = 2; 'b47455bac4f039747ad5e4ddc4e981a4' = 1 }
$places = [ordered]@{
    fort = @{ suit = $stag; name = 'Stagrunner'; list = '666567493e164a441abe48a38f06957b'; area = '083fa331576e43047b3159d32c3474e5'; box = 'ef1ca02a-1fc3-4a2c-a3c6-b5197e038469'; place = "the Stag Lord's Fort"; things = @(@{ item = $cloak; count = 1; id = 11 }); known = $false; seen = $false }
    hodag = @{ suit = '9b5900e0cc020332de6430ac46ee0509'; name = 'Cartguard'; list = 'da9b19f85f722ea41bf67489b01c35ed'; area = 'b73e04776eac5e7499b1dbfd1690f4cd'; box = '9dc89475-b413-4bde-8811-651e7fe8e32c'; place = "the Hodag's lair"; things = @(@{ item = $cure; count = 4; id = 12 }, @{ item = $heroism; count = 1; id = 13 }); known = $false; seen = $false }
    armag = @{ suit = 'df4f8d2cd280e075d5b3c6e307d66731'; name = 'The Last Outrider'; list = '2d63e87d70f79884ab344b2487ff511a'; area = 'f0e41714d8f2bc14bb604bc0d4cfe40d'; box = '904f4210-574a-44b1-8dbf-4e62b13c886f'; place = "Armag's Tomb"; things = @($n = 30; foreach ($g in $tombGoods.Keys) { if ($tombGoods[$g] -eq 2) { 1, 2 | ForEach-Object { $n++; @{ item = $g; count = 1; id = $n } } } else { $n++; @{ item = $g; count = $tombGoods[$g]; id = $n } } }); known = $false; seen = $false }
}
$dcs = @{ fort = 22; armag = 33 }; $script:bags = @(); $script:offered = $false; $script:here = $null; $script:new = 500; $s = @()
function Site-Look([string]$At) {
    $p = $places[$At]; $refs = @(foreach ($i in $bags) { }) ; if ($p.known) { $refs += @(if (@($p.things | Where-Object { $_.item -ceq $p.suit }).Count) { "a container here [$($p.box)] holds $($p.name)" }) + "a container here [$($p.box)] remembers $($p.name)" }
    foreach ($o in $places.Keys) { if ($o -cne $At -and $places[$o].known) { $refs += "$($places[$o].place) [$($places[$o].area)] remembers $($places[$o].name)" } }
    return Copy-Deep @{ area = $p.area; container = $p.box; name = "Box$At"; at = @(1, 0, 1); player = @(9, 0, 9); distance = 11.3; lists = @($p.list); revealed = $true; noticed = $true; usable = $true; kind = 'Chest'; unlocked = $p.ContainsKey('open'); trap = $null; locks = @(if ($At -cne 'hodag') { @{ kind = 'DisableDeviceRestriction'; dc = $dcs[$At] } }); items = @($p.things)
        noted = $p.ContainsKey('noted'); had = [bool]$p.known; remembers = @(if ($p.known) { "remembers $($p.name)" }); elsewhere = @(); neighbours = @(@{ id = 'near'; at = @(2, 0, 2); items = @(@{ item = $cure; count = 1; id = 9; name = 'Cure' }) }); bags = @($bags); money = 2000; foes = 3; foesNear = 0; references = $refs }
}
function Go([string]$Id, [string]$At) {
    $from = $(if ($here) { $places[$here].area } else { 'c49315fe499f0e5468af6f19242499a2' }); $script:here = $At; $p = $places[$At]; $script:s += @{ id = $Id; do = 'travel'; result = @{ injected = $true; from = $from; to = $p.area; area = $p.area; autoSave = 'None'; loads = 1; writes = 0; seconds = 20.0 } }
    if ($offered -and -not $p.known) { $script:new++; $p.things = @($p.things) + @{ item = $p.suit; count = 1; id = $script:new; name = $p.name }; $p.known = $true; $p.noted = $true }
    $script:s += @{ id = "look-$Id"; do = 'site'; result = @{ injected = $true; act = 'look'; before = Site-Look $At } }
}
function Quiet([string]$Id) { $script:s += @{ id = "quiet-$Id"; do = 'site'; result = @{ injected = $true; act = 'quiet'; foes = @('Bandit'); zones = @('Zone') } } }
function Open-It([string]$Id, [string]$Take, [bool]$Mounted = $false) {
    $p = $places[$here]; $r = @{ injected = $true; act = 'open'; mounted = $Mounted; before = Site-Look $here; available = $true; clicked = $true; orders = @(@{ by = 'Man'; on = $p.box; result = 'Success' }); near = 1.4; checks = @(if (-not $p.ContainsKey('open') -and $here -cne 'hodag') { @{ by = 'Man'; stat = 'SkillThievery'; dc = $dcs[$here]; d20 = 7; value = 40; passed = $true } })
        window = @{ mode = 'Default'; containers = 1; own = $true; bags = $false; title = 'Chest' }; pick = @{ reached = $true; met = @('Slot') }; shots = Shots $Id 2 }
    if (-not $Mounted) { $r.walk = @{ joined = $true; result = 'Success'; seconds = 6.1; left = 0.1; arrived = $true; from = @(9, 0, 9); goal = @(1, 0, 2) }; if ($Id -ceq 'take-cloak') { $r.walk.entry = @{ injected = $true; name = 'StagLordFort_StagFortIn' }; $r.walk.entries = @(@{ name = 'StagLordFort_StagFortIn'; at = @(9.2, 0, 9.1); joined = $true }, @{ name = 'StagLordFort_Enter'; at = @(60, 0, 45); joined = $false }) }; if ($Id -ceq 'shut-again') { $r.walk.from = @(1, 0, 2.4); $r.before.player = @(1, 0, 2.4) } }
    $p.open = $true; if ($Take -ceq 'all') { $p.things = @() }
    if ($Take -ceq 'suit') { $x = @($p.things | Where-Object { $_.item -ceq $p.suit })[0]; $r.thing = $x.id; $r.shown = $p.name; $r.shownAfter = $p.name; $r.identifiedBefore = $false; $r.identified = $true; $p.things = @($p.things | Where-Object { $_.id -ne $x.id }); $script:bags = @($bags) + $x }
    if ($Take -ceq 'nothing') { $r.Remove('pick') }
    $r.after = Site-Look $here; $r.after.player = @(1, 0, 2.1); $script:s += @{ id = $Id; do = 'site'; result = $r }
}
$s += Act 'bare' 'Horse' 'look'
Go 'fort-before' 'fort'; Go 'hodag-before' 'hodag'; Quiet 'hodag-before'; Open-It 'empty' 'all'
$script:offered = $true; $s += @{ id = 'offer'; do = 'site'; result = @{ injected = $true; act = 'offer'; before = @(); after = @($places.Values | ForEach-Object { "$($_.list) $($_.suit) 1" }) } }
Go 'fort' 'fort'; Quiet 'fort'
$pile = '16f9b2b9-f291-4b31-9c6a-dc6eaa0f7846'; $s += @{ id = 'clear-boxes'; do = 'site'; result = @{ injected = $true; act = 'clear'; pile = @{ id = $pile; name = 'BoxesAndBarreslToClear'; at = @(1, 0, 4); skill = 'SkillAthletics'; dc = 18; used = $false; passed = $false }; player = @(60, 0, 45); available = $true; clicked = $true; passed = $true; reach = 0; reachAfter = 9; reachThere = 9; stood = @(1, 0, 6.1); scenes = @('Clear'); playerAfter = @(9, 0, 9)
    walk = @{ joined = $true; result = 'Success'; seconds = 8.0; left = 0.1; arrived = $true; from = @(30, 0, 9); goal = @(1, 0, 6); entry = @{ injected = $true; name = 'StagLordFort_StagFortIn' }; entries = @(@{ name = 'StagLordFort_StagFortIn'; at = @(30.2, 0, 9.1); joined = $true }) }
    orders = @(@{ by = 'Man'; on = $pile; result = 'Success' }); checks = @(@{ by = 'Man'; stat = 'SkillAthletics'; dc = 18; d20 = 4; value = 40; passed = $true }) } }
Open-It 'take-stag' 'suit'; Open-It 'shut-again' 'nothing'; Go 'armag' 'armag'; Quiet 'armag'; Open-It 'take-outrider' 'suit'; Go 'hodag' 'hodag'; Quiet 'hodag'; Open-It 'take-cart' 'suit' $true
Go 'fort-again' 'fort'; Quiet 'fort-again'; Open-It 'take-cloak' 'all'; Go 'armag-again' 'armag'; Go 'hodag-again' 'hodag'; Go 'fort-last' 'fort'
$p = $places.armag; $line = "$($p.place) [$($p.area)] remembers $($p.name)"; $others = @($s[-1].result.before.references | Where-Object { $_ -cne $line })
$s += @{ id = 'retire'; do = 'site'; result = @{ injected = $true; act = 'retire'; named = $others + $line; namedAfter = $others } }; [void]$p.Remove('open'); $p.known = $false; $old = $offered; $script:offered = $false; Go 'armag-anew' 'armag'; $script:offered = $old
$home0 = 'c49315fe499f0e5468af6f19242499a2'; $s += @{ id = 'home'; do = 'travel'; result = @{ injected = $true; from = $places.armag.area; to = $home0; area = $home0; autoSave = 'None'; loads = 1; writes = 0; seconds = 20.0 } }
foreach ($b in $bags) { $kinds[$b.item] = $(if ($b.item -ceq $stag) { $kinds[$stag] } else { @(7, 2950, -3, -15, 'Medium') }); $w.suits += @{ guid = $b.item; id = $b.id; on = $null; marks = @() } }
# Each has the magic of its kind and its gift.
function Enchanted([string]$Item) { $g = ($Item -split ':')[-1]; return @("ArmorEnhancementBonus$($KmcSuits[$g][3]):$($KmcMagic[$KmcSuits[$g][3]])", "Gift:$($KmcGiftMagic[$g])") }
$plain = ${function:Look}; function Look([string]$Unit, [string]$Suit = '') { $k = & $plain $Unit $Suit; foreach ($x in @($k.suits)) { $x.marks = @(Enchanted $x.item) }; if ($k.worn) { $k.worn.marks = @(Enchanted $k.worn.item) }; return $k }
$s += Act 'wear' 'Horse' 'wear' $stag; $s += Act 'worn' 'Horse' 'look'; $s += Act 'off' 'Horse' 'off'
$sound = @{ steps = $s; units = @{ riderMount = @{ id = 'Horse' }; rider = @{ id = 'Man' } } }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-sites' $sound $What $Refusal $Change }
function In-It([string]$Id, [string]$When = 'before') { return (Row $Id).$When }
Try-It 'a sound run' ''
Try-It 'a suit there before the offer' 'suits in the container' { (In-It 'look-fort-before').items = @((In-It 'look-fort-before').items) + (Copy-Deep @{ item = $stag; count = 1; id = 3 }) }
Try-It 'a list with two rows' 'rows after it' { (Row 'offer').after = @((Row 'offer').after) + (Row 'offer').after[0] }
Try-It 'a list that lost its row' 'rows after it' { (Row 'offer').after = @((Row 'offer').after[0..1]) }
Try-It 'two suits in one chest' 'suits in the container' { foreach ($x in (In-It 'look-fort').items) { if ($x.item -ceq $stag) { $x.count = 2 } } }
Try-It 'no suit in the emptied cart' 'suits in the container' { (In-It 'look-hodag').items = @() }
Try-It 'a cart that filled again' 'the rest of the emptied cart' { (In-It 'look-hodag').items = @((In-It 'look-hodag').items) + (Copy-Deep @{ item = $cure; count = 4; id = 12 }) }
Try-It 'an emptied cart nobody can open' 'can be opened' { (In-It 'look-hodag').usable = $false }
Try-It 'a cloak that is gone' 'the cloak' { (In-It 'look-fort').items = @((In-It 'look-fort').items | Where-Object { $_.item -cne $cloak }) }
Try-It 'the suit in a neighbour as well' 'a neighbour has a suit' { (In-It 'look-armag').neighbours[0].items[0].item = 'df4f8d2cd280e075d5b3c6e307d66731' }
Try-It 'the suit somewhere else in the place' 'elsewhere' { (In-It 'look-armag').elsewhere = @('far') }
Try-It 'another container' 'the container' { (In-It 'take-outrider').container = 'other' }
Try-It 'another place' 'the journey' { (Row 'armag').area = $places.fort.area }
Try-It 'a journey that saves' 'saves' { (Row 'armag').writes = 1 }
Try-It 'a member who was carried there' 'nobody walked there' { (Row 'take-stag').walk.arrived = $false }
Try-It 'a member who was put beside the chest' 'the walk did not end beside' { (Row 'take-stag').walk.from = @(9, 0, 3); (Row 'clear-boxes').playerAfter = @(9, 0, 3) }
Try-It 'an entry beside the chest' 'nobody came walking' { $x = (Row 'take-cloak').walk; $x.from = @(1, 0, 3); $x.entries[0].at = @(1, 0, 3) }
Try-It 'a member who already stood there' 'nobody came walking' { $x = (Row 'take-cloak').walk; $x.PSObject.Properties.Remove('entry'); $x.from = $x.goal; $x.seconds = 0 }
Try-It 'an entry the place does not have' 'did not begin at an entry' { (Row 'take-cloak').walk.entry.name = 'StagLordFort_NoSuchPlace' }
Try-It 'an entry nobody recorded' 'did not begin at an entry' { (Row 'take-cloak').walk.entries = @() }
function Boxes { return Row 'clear-boxes' }
Try-It 'boxes that did not bar the way' 'ways to the chest before' { (Boxes).reach = 3 }
Try-It 'boxes that still bar the way' 'still bar the way' { (Boxes).reachAfter = 0 }
Try-It 'ways counted from another place' 'not counted from the boxes' { (Boxes).stood = @(9, 0, 9) }
Try-It 'a member who is not where the scene left them' 'did not begin where the scene' { (Boxes).playerAfter = @(30, 0, 30) }
Try-It 'other boxes' 'the boxes' { (Boxes).pile.id = 'other' }
Try-It 'boxes cleared before' 'the boxes before' { (Boxes).pile.used = $true }
Try-It 'boxes that nobody checked' 'Not one check' { (Boxes).checks = @() }
Try-It 'boxes that gave way to a failed check' 'Not one check' { (Boxes).checks[0].value = 2 }
Try-It 'boxes cleared by another' 'not cleared by the member' { (Boxes).orders[0].by = 'Horse' }
Try-It 'boxes nobody walked to' 'Nobody walked to the boxes' { (Boxes).walk.from = @(1, 0, 5) }
Try-It 'a member set down behind the gate a second time' 'did not begin at the boxes' { (Row 'take-stag').walk | Add-Member entry ([pscustomobject]@{ name = 'StagLordFort_StagFortIn' }) }
Try-It 'a tomb that stood open' 'the lock nobody has opened yet' { (In-It 'look-armag').unlocked = $true; (In-It 'take-outrider').unlocked = $true; (Row 'take-outrider').checks = @() }
Try-It 'an impossible die beside the right one' 'a check that failed' { $c = (Row 'take-outrider').checks; $x = Copy-Deep $c[0]; $x.d20 = 35; (Row 'take-outrider').checks = @($c) + $x }
Try-It 'another cloak after a look into the chest' 'every piece in it' { $x = @((Row 'shut-again').after.items)[0]; $x.id = 995 }
Try-It 'a cart that never remembers its suit' 'whether the container remembers' { foreach ($id in 'look-hodag','take-cart','look-hodag-again') { foreach ($look in 'before','after') { $x = Get-KmcPlanField (Row $id) $look; if ($x) { $x.remembers = @() } } } }
Try-It 'a member put somewhere at the tomb' 'did not begin at an entry' { $x = (Row 'take-outrider').walk; $x | Add-Member entry ([pscustomobject]@{ name = 'ArmagsTomb_Enter' }); $x | Add-Member entries (Copy-Deep @(, @{ name = 'ArmagsTomb_Enter'; at = @(9, 0, 9); joined = $true })) }
Try-It 'a window over two containers' 'not opened by a player' { (Row 'take-stag').window.containers = 2 }
Try-It 'a click on something above it' 'not opened by a player' { (Row 'take-stag').pick.reached = $false }
Try-It 'a window nobody ordered' 'no order of the game' { (Row 'take-stag').orders = @() }
Try-It 'the cloak taken with it' 'the rest of the container' { (Row 'take-stag').after.items = @() }
Try-It 'a suit that is copied' 'take-stag, all suits' { (Row 'take-stag').after.items = (Row 'take-stag').before.items }
Try-It 'another suit than the one taken' 'take-outrider, all suits' { (Row 'take-outrider').after.bags[-1].id = 99 }
Try-It 'gold with it' 'the gold' { (Row 'take-outrider').after.money = 2589 }
Try-It 'a suit without its name' 'its name' { (Row 'take-outrider').shown = 'Full Plate' }
Try-It 'a rider on foot at the cart' 'riding' { $x = Row 'take-cart'; $x.mounted = $false }
Try-It 'a suit that came back into the chest' 'look-fort-again, suits' { (In-It 'look-fort-again').items = @((In-It 'look-fort').items) }
Try-It 'a window with a side for the bags' 'not opened by a player' { (Row 'shut-again').window.bags = $true }
Try-It 'an emptied chest that filled again' 'look-fort-last, the rest' { (In-It 'look-fort-last').items = @((In-It 'look-fort-again').items) }
Try-It 'a chest that filled again' 'look-armag-again, suits' { (In-It 'look-armag-again').items = @((In-It 'look-armag').items) }
Try-It 'a chest robbed of the rest' 'look-armag-again, the rest' { (In-It 'look-armag-again').items = @() }
Try-It 'a suit lost on the way' 'the suits in the bags' { (In-It 'look-fort-last').bags = @((In-It 'look-fort-last').bags[0..1]) }
Try-It 'a place the check forgets' 'is not named' { (In-It 'look-fort-last').references = @((In-It 'look-fort-last').references | Where-Object { $_ -cnotlike '*Hodag*' }) }
Try-It 'a suit here the check forgets' 'is not named' { (In-It 'look-armag').references = @() }
Try-It 'a copy that shows in the bags for a moment' 'take-stag, all suits' { $a = (Row 'take-stag').after; $one = Copy-Deep $a.bags[-1]; $one.id = 777; $a.bags = @($a.bags) + $one }
Try-It 'a suit that is in the bags and in the chest' 'suits in one place' { $b = (Row 'take-stag').before; $a = (Row 'take-stag').after; $one = $b.items[-1]; $b.bags = @($b.bags) + $one; $a.items = @($a.items) + $one }
Try-It 'a lock that nobody could open' 'a check that failed' { (Row 'take-outrider').checks[0].passed = $false }
Try-It 'a lock that is not in the record' 'its locks' { foreach ($look in 'before','after') { (Row 'take-stag').$look.locks = @() }; (Row 'take-stag').checks = @() }
Try-It 'a check at an easier lock' 'did not give way to a check' { (Row 'take-outrider').checks[0].dc = 1 }
Try-It 'gold gone between the look and the opening' 'since the last look' { foreach ($a in (Row 'take-outrider').before, (Row 'take-outrider').after, (In-It 'look-armag-again')) { $a.items = @($a.items | Where-Object { $_.item -cne 'f2bc0997c24e573448c6c91d2be88afa' }) } }
Try-It 'an extra suit in the bags for one step' 'since the last look' { foreach ($look in 'before','after') { $a = (Row 'take-outrider').$look; $a.bags = @($a.bags) + (Copy-Deep @{ item = $stag; count = 1; id = 778 }) } }
Try-It 'a lock nobody tried' 'did not give way to a check' { (Row 'take-outrider').checks = @() }
Try-It 'a cart somebody else opened' 'somebody else opened' { (Row 'take-cart').orders[0].by = 'Friend' }
Try-It 'an order for another container' 'somebody else opened' { (Row 'take-cart').orders[0].on = 'near' }
Try-It 'a member in the saddle whom the plan has on foot' 'take-stag, riding' { $r = Row 'take-stag'; $r.mounted = $true; $r.PSObject.Properties.Remove('walk') }
Try-It 'a member who already stood there and says he meant to walk far' 'did not end beside the container' { $r = Row 'empty'; $r.before.player = @(1, 0, 2); $r.walk.goal = @(9, 0, 9); $r.walk.from = @(1, 0, 2); $r.walk.left = 10.65 }
Try-It 'a walk that began somewhere else' 'did not end beside the container' { (Row 'empty').before.player = @(1, 0, 2) }
Try-It 'one find that turned into another on the way home' 'the suits on the way home' { foreach ($id in 'wear','worn','off') { foreach ($look in 'before','after') { foreach ($x in @((Row $id).$look.suits)) { if ([string]$x.item -clike '*9b5900e0cc020332de6430ac46ee0509') { $x.item = 'Suit:df4f8d2cd280e075d5b3c6e307d66731' } } } } }
Try-It 'a find that lost its gift on the way home' 'the books: the magic of Cartguard' { foreach ($id in 'wear','worn','off') { foreach ($look in 'before','after') { foreach ($x in @((Row $id).$look.suits)) { if ([string]$x.item -clike '*9b5900e0cc020332de6430ac46ee0509') { $x.marks = @($x.marks | Select-Object -First 1) } } } } }
Try-It 'a rider who already stood beside the cart' 'nobody came riding' { (Row 'take-cart').before.player = @(1, 0, 2) }
Try-It 'gold lost on the way home' 'the gold on the way home' { foreach ($id in 'wear','worn','off') { foreach ($look in 'before','after') { (Row $id).$look.money = 0 } } }
Try-It 'a container that remembers its suit as none' 'got its suit out of its list' { $on = $false; foreach ($r in $run.steps) { if ($r.id -ceq 'look-fort-last') { $r.result.before.had = $false } } }
Try-It 'a second Cartguard that came home into the chest' 'other armor and the chest over all the journeys' { foreach ($id in 'wear','worn','off') { foreach ($look in 'before','after') { (Row $id).$look.stash = @(Copy-Deep @{ item = 'Suit:9b5900e0cc020332de6430ac46ee0509'; id = 98; count = 1; marks = @() }) } } }
Try-It 'the rider''s own armor lost on a journey' 'other armor and the chest over all the journeys' { foreach ($id in 'wear','worn','off') { foreach ($look in 'before','after') { (Row $id).$look.armors = @() } } }
Try-It 'a find worn at home by another Horse' 'the books: the animal' { foreach ($id in 'bare','wear','worn','off') { foreach ($look in 'before','after') { $l = (Row $id).$look; $l.unit = 'Dog'; foreach ($x in @($l.suits)) { if ($x.on) { $x.on = 'Dog' } } } } }
Try-It 'a cart opened from far away' 'm away' { (Row 'take-cart').near = 50 }
Try-It 'a suit nobody can identify' 'identified in the bags' { (Row 'take-outrider').identified = $false }
Try-It 'a tomb without its gold' 'the goods of the tomb' { (In-It 'look-armag').items = @((In-It 'look-armag').items | Where-Object { $_.item -cne 'f2bc0997c24e573448c6c91d2be88afa' }) }
Try-It 'a second suit in a place made again' 'look-armag-anew, suits' { (In-It 'look-armag-anew').items = @((In-It 'look-armag').items) }
Try-It 'a place made again that will have it at the next visit' 'the campaign knows' { (In-It 'look-armag-anew').noted = $false }
Try-It 'a place made again that needs the mod' 'whether the container remembers' { (In-It 'look-armag-anew').remembers = @('remembers The Last Outrider') }
Try-It 'an emptied cart that forgets its suit' 'whether the container remembers' { (In-It 'look-hodag-again').remembers = @() }
Try-It 'a note before the offer' 'the campaign knows' { (In-It 'look-hodag-before').noted = $true }
Try-It 'a lock that shut by itself' 'its lock since the last look' { (In-It 'look-fort-again').unlocked = $false }
Try-It 'a die with thirty-five sides' 'a check that failed' { $c = (Row 'take-outrider').checks[0]; $c.d20 = 35; $c.value = 0 }
Try-It 'gold gone while the chest is shut' 'the gold' { (Row 'shut-again').after.money = 0 }
Try-It 'another cloak than before' 'every piece of the rest' { $x = @((Row 'take-stag').after.items | Where-Object { $_.item -ceq $cloak })[0]; $x.id = 996 }
Try-It 'a place that was not made again' 'the lock of the new chest' { (In-It 'look-armag-anew').unlocked = $true }
Try-It 'a place thrown away that is still in the way' 'Named before and after' { (Row 'retire').namedAfter = (Row 'retire').named }
Try-It 'another suit worn at home' 'the slot and the bags' { (Row 'worn').after.worn.id = 99 }

& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The rows of the three finds failed.' }
Write-Output "Barding sites: $($script:passed) checks passed."
