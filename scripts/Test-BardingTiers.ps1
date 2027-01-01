# Barding, review R2 (docs/missions/barding/CATALOG.md). Offline: the two plans that go through every design of the merchants, the plan of The King's Courier, and their readers on made-up runs.
# Not a game run: those are the plans barding-tiers-light, barding-tiers-heavy and barding-courier themselves.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
foreach ($n in 'barding-tiers-light','barding-tiers-heavy','barding-courier') { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$n.json"))); Pass "$n is accepted as written" }
# Every suit there is, by its own class, tier and price.
$classes = @{ 2 = @(0, 0, 'None'); 3 = @(-1, 0, 'Light'); 4 = @(-2, 0, 'Light'); 6 = @(-4, 1, 'Medium'); 9 = @(-6, 1, 'Heavy') }
foreach ($g in $KmcSuits.Keys) { $c = $classes[$KmcSuitArmor[$g]]; $e = $KmcSuits[$g][3]; $kinds[$g] = @(($KmcSuitArmor[$g] + $e), $KmcSuits[$g][1], [Math]::Min(0, $c[0] + $(if ($e) { 1 } else { 0 })), $c[1], $c[2]) }
function Enchanted([string]$Item) { $g = ($Item -split ':')[-1]; return @(if ($KmcSuits[$g][3]) { "ArmorEnhancementBonus$($KmcSuits[$g][3]):$($KmcMagic[$KmcSuits[$g][3]])" }) + @(if ($KmcGiftMagic[$g]) { "Gift:$($KmcGiftMagic[$g])" }) }
$script:held = @(); $plain = ${function:Look}
function Look([string]$Unit, [string]$Suit = '') {
    $k = & $plain $Unit $Suit; foreach ($x in @($k.suits) + @($k.stocked)) { if ($x) { $x.marks = @(Enchanted $x.item) } }; $on = $(if ($k.worn -and $Unit -cne 'Man') { ([string]$k.worn.item -split ':')[-1] } else { '' }); if ($on) { $k.worn.marks = @(Enchanted $on) }
    Add-Member -InputObject $k -NotePropertyName defense -NotePropertyValue @{ blow = [int]$k.ac - 2; touch = 9; brilliant = 13 }; Add-Member -InputObject $k -NotePropertyName gifts -NotePropertyValue @($(if ($on) { $KmcGiftFacts[$on] }) | Where-Object { $_ }); Add-Member -InputObject $k -NotePropertyName hindered -NotePropertyValue @($held); return $k
}
function Since([string]$Id, [scriptblock]$Do) { $on = $false; foreach ($r in $run.steps) { if ($r.id -ceq $Id) { $on = $true }; if ($on -and $r.do -ceq 'barding') { foreach ($look in 'before','after') { & $Do $r.result.$look } } } }

# ---- every design
foreach ($which in 'light','heavy') {
    $name = "barding-tiers-$which"; $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$name.json")); New-World; $w.training.Horse = @('None','Light','Medium','Heavy')
    $s = @(foreach ($q in @($plan.steps | Where-Object { $_.do -ceq 'barding' })) { $row = Act $q.id 'Horse' $q.act ([string](Get-KmcPlanField $q 'item')); if ($q.act -ceq 'buy') { $row.result.name = $KmcSuits[$q.item][0] }; $row }); $sound = @{ steps = $s; units = @{ riderMount = @{ id = 'Horse' }; rider = @{ id = 'Man' } } }
    function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan $name $sound $What $Refusal $Change }
    $best, $before, $plainOne = $(if ($which -ceq 'light') { 'chainshirt-5','chainshirt-4','chainshirt' } else { 'fullplate-5','fullplate-4','fullplate' }); $of = { param($n) @($run.plan.steps | Where-Object { $_.id -ceq "wear-$n" })[0].item }
    Try-It 'a sound run' ''
    Try-It 'a best suit for the price of the one before' ', the gold' { $r = Row "buy-$best"; $r.price = $KmcSuits[(& $of $before)][1] }
    Try-It 'a best suit with the magic of the one before' 'its magic' { $g = & $of $best; $e = $KmcSuits[$g][3]; foreach ($row in $run.steps) { foreach ($look in $row.result.before, $row.result.after) { foreach ($x in @($look.suits) + @($look.stocked) + @($look.worn)) { if ($x -and [string]$x.item -clike "*:$g") { $x.marks = @("ArmorEnhancementBonus${e}:$($KmcMagic[$e - 1])") } } } } }
    Try-It 'a best suit no better than the one before' 'the armor bonus' { $r = Row "wear-$best"; $n = [int]$r.after.armor[0] - 1; $r.after.armor = @($n) }
    Try-It 'an armor class that does not come' 'the announced armor class' { $r = Row "wear-$best"; Truly $r 'ac' ([int]$r.after.ac - 1) }
    Try-It 'a penalty the magic does not ease' 'mobility' { (Row "wear-$best").after.mobility -= 1 }
    Try-It 'a penalty the magic eases at every step' 'stealth' { (Row "wear-$best").after.stealth += 1 }
    Try-It 'an exchange nobody was asked about' 'pictures' { $r = Row "wear-$best"; $r.shots = @($r.shots | Select-Object -First 2) }
    Try-It 'a question with other numbers' 'the armor class in the question' { $r = Row "wear-$best"; $r.asked = @($r.asked | ForEach-Object { $_ -replace 'Armor Class \d+', 'Armor Class 3' }) }
    Try-It 'a suit sold back for its whole price' ', the gold' { $r = Row "sell-$best"; $r.price = $KmcSuits[(& $of $best)][1] }
    Try-It 'another name in the shop' 'its name' { (Row "buy-$best").name = 'Full Plate' }
    Try-It 'a design that gives freedom' 'a gift' { (Row "wear-$best").after.gifts = @('FreedomOfMovementBuffPermanent') }
    Try-It 'a plan that leaves a design out' 'the designs of the plan' { $run.plan.steps = @($run.plan.steps | Where-Object { $_.id -cnotlike "*-$best" }) }
    Try-It 'suits that help nothing against a blow' 'a blow' { foreach ($row in $run.steps) { foreach ($look in $row.result.before, $row.result.after) { $look.defense.blow = 13 } } }
    Try-It 'a suit that helps against a touch' 'a touch' { (Row "wear-$best").after.defense.touch += 1 }
    Try-It 'a suit that helps against a brilliant weapon' 'a brilliant weapon' { (Row "wear-$best").after.defense.brilliant += 1 }
    Try-It 'a bonus that stays when the last suit is off' 'rule=17/9/13' { (Row 'end').after.defense.blow += 1 }
    Try-It 'a check before the removal that finds nothing' 'what the check before a removal finds' { foreach ($row in $run.steps) { foreach ($look in $row.result.before, $row.result.after) { $look.guarded = @() } } }
    Try-It 'a check that takes the best suit for the one before' 'what the check before a removal finds' { (Row "wear-$best").after.guarded = @((Row "buy-$best").after.guarded) }
    Try-It 'another animal in the question' 'The question was' { $r = Row "wear-$best"; $r.asked = @($r.asked | ForEach-Object { $_ -replace ' on Horse', ' on Bear' }) }
    Try-It 'another animal on the page' 'who wears it' { (Row "wear-$best").animal = 'Bear' }
    Try-It 'a suit that stays in the bags' 'looking, suits' { (Row 'end').after.suits = @(Copy-Deep @{ item = "Suit:$(& $of $best)"; id = 990; worn = $false; count = 1; marks = @(); on = $null; onLives = $null }) }
}

# ---- freedom of movement
$K = 'a8655d77220e123dfc042b590a242ac2'; $C = 'c262ab8edbd96f6839b62e477abbc3bd'; New-World; $w.training.Horse = @('None','Light'); $e = @(); $s = @((Act 'stock-courier' 'Horse' 'stock' $K), (Act 'buy-courier' 'Horse' 'buy' $K), (Act 'stock-chain' 'Horse' 'stock' $C), (Act 'buy-chain' 'Horse' 'buy' $C), (Act 'bare' 'Horse' 'look'), (Act 'wear-courier' 'Horse' 'wear' $K))
function Save-Of([string]$Id, [string]$Who, [string]$Spell) { $script:s += @{ id = $Id; do = 'cast'; result = @{} }; $script:e += @{ step = $Id; k = 'save'; by = $Who; type = 'Will'; source = "${Spell}:$(if ($Spell -ceq 'HoldPerson') { 'c7104f7526c4c524f91474614054547e' } else { '41bab342089c0254ca222eb918e98cd4' })"; caster = $(if ($Id -ceq 'hold-chain') { 't-chain' } else { 't-courier' }); stat = 2; dc = 13; total = 3; auto = $false; passed = $false; modifiers = @() } }
function Mid([string]$Id, [string]$Unit) { $k = Look $Unit; return @{ id = $Id; do = 'condition'; result = @{ unit = $Unit; fighting = $true; worn = $k.worn; gifts = $k.gifts; hindered = $k.hindered } } }
Save-Of 'hold-courier' 'riderMount' 'HoldAnimal'; $s += Mid 'held-courier' 'Horse'; Save-Of 'hold-rider' 'rider' 'HoldPerson'; $held = @('Paralyzed','HoldPersonBuff'); $s += Mid 'held-rider' 'Man'; $held = @(); $s += Act 'wear-chain' 'Horse' 'wear' $C
Save-Of 'hold-chain' 'riderMount' 'HoldAnimal'; $held = @('Paralyzed','HoldAnimalBuff'); $s += Mid 'held-chain' 'Horse'; $held = @(); $s += Act 'courier-again' 'Horse' 'wear' $K; $w.riding = $true; $s += Act 'ridden' 'Horse' 'look'; $s += Act 'rider-beside-courier' 'Man' 'look'; $w.riding = $false; $s += Act 'on-foot' 'Horse' 'look'; $s += Act 'off' 'Horse' 'off'
$sound = @{ steps = $s; events = $e; units = @{ riderMount = @{ id = 'Horse' }; rider = @{ id = 'Man' } } }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-courier' $sound $What $Refusal $Change }
function Event([string]$Id) { return @($run.events | Where-Object { $_.step -ceq $Id })[0] }
Try-It 'a sound run' ''
Try-It 'a Courier without its gift' 'its gift' { (Row 'wear-courier').after.gifts = @() }
Try-It 'an ordinary suit with the gift' 'its gift' { (Row 'wear-chain').after.gifts = @('FreedomOfMovementBuffPermanent') }
Try-It 'a Horse that is held in it' "the Horse in The King's Courier" { (Row 'held-courier').hindered = @('Paralyzed','HoldAnimalBuff') }
Try-It 'a spell that takes hold of nobody' 'the Horse in the ordinary suit' { (Row 'held-chain').hindered = @() }
Try-It 'a save that was made' 'not one failed Will save' { $x = Event 'hold-courier'; $x.total = 20; $x.passed = $true }
Try-It 'a spell that was never cast' 'not one failed Will save' { $run.events = @($run.events | Where-Object { $_.step -cne 'hold-courier' }) }
Try-It 'a spell of somebody else' 'not one failed Will save' { (Event 'hold-chain').caster = 't-courier' }
Try-It 'another spell with a longer name' 'not one failed Will save' { $x = Event 'hold-courier'; $x.source = $x.source -creplace '^HoldAnimal', 'HoldAnimalMass' }
Try-It 'the spell for people at the Horse' 'not one failed Will save' { (Event 'hold-courier').source = 'HoldAnimal:c7104f7526c4c524f91474614054547e' }
Try-It 'a spell without an identity' 'not one failed Will save' { (Event 'hold-courier').source = 'HoldAnimal' }
Try-It 'nothing told of whether it can move' 'Whether it can move was not told' { (Row 'held-courier').hindered = $null }
Try-It 'nothing in what hinders it' 'Whether it can move was not told' { (Row 'held-courier').hindered = @($null) }
Try-It 'a suit that lost its magic in the fight' 'held-courier, its magic' { (Row 'held-courier').worn.marks = @() }
Try-It 'a suit with other magic in the fight' 'held-chain, its magic' { (Row 'held-chain').worn.marks = @('ArmorEnhancementBonus1') }
Try-It 'a Horse without its gift in the fight' 'held-courier, the gift in the fight' { (Row 'held-courier').gifts = @() }
Try-It 'a gift that is there twice in the fight' 'held-courier, the gift in the fight' { (Row 'held-courier').gifts = @('FreedomOfMovementBuffPermanent','FreedomOfMovementBuffPermanent') }
Try-It 'an ordinary suit with the gift in the fight' 'held-chain, the gift in the fight' { (Row 'held-chain').gifts = @('FreedomOfMovementBuffPermanent') }
Try-It 'another piece of the same suit in the fight' 'held-courier, the piece' { (Row 'held-courier').worn.id = 4711 }
Try-It 'a weaker spell at the Horse in it' 'the same spell' { (Event 'hold-courier').dc = 5 }
Try-It 'a rider who is free as well' 'the rider' { (Row 'held-rider').hindered = @() }
Try-It 'a rider who has the gift' 'the gifts of the rider' { (Row 'rider-beside-courier').after.gifts = @('FreedomOfMovementBuffPermanent') }
Try-It 'a run that does not say who can move' 'Nobody looked' { (Row 'held-courier').PSObject.Properties.Remove('hindered') }
Try-It 'a look after the fight was over' 'in the fight' { (Row 'held-chain').fighting = $false }
Try-It 'a gift lost in the saddle' 'ridden, the gift' { foreach ($k in 'before','after') { (Row 'ridden').$k.gifts = @() } }
Try-It 'a gift that is there twice' 'the gift' { (Row 'courier-again').after.gifts = @('FreedomOfMovementBuffPermanent','FreedomOfMovementBuffPermanent') }
Try-It 'a gift left on the bare Horse' 'off, the gift' { (Row 'off').after.gifts = @('FreedomOfMovementBuffPermanent') }
Try-It 'a faster Horse' 'speed' { $r = Row 'wear-courier'; Truly $r 'speed' ([int]$r.after.speed + 10); $r.rows = @($r.rows | ForEach-Object { $_ -creplace "(King's Courier: put on: AC \+9)", '$1, speed +10' }) }
Try-It 'an exchange that hides what is lost' 'The question was' { (Row 'wear-chain').asked = @((Row 'wear-chain').asked | ForEach-Object { $_ -replace 'Loses freedom of movement\.\s*', '' }) }
"Barding tiers: $($script:passed) checks passed."
