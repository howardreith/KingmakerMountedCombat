# The readers of the plan bearboar-smilodon-saveretrain and of the bars its load shows (runtime/RetrainBars.ps1) on made-up runs: they accept a sound one and name each defect. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
foreach ($part in 'CavalierStrikeAttempts','OrdinaryAttackFoundation','CavalierPlan') { . (Join-Path $PSScriptRoot "runtime/$part.ps1") }
# The two cases of the saved pair's seat belong to Assert-BarebackSave and its own tests: here only that this plan asks them, of this animal.
$seat = $false
function Case([string]$Name, [scriptblock]$Body) { if ($seat -or $Name -cnotin 'the pair is mounted and measured before the save','the game wrote one save of the mounted pair') { & $Body } }
$reader = Join-Path $PSScriptRoot 'runtime/cavalier-plans/bearboar-smilodon-saveretrain.assert.ps1'
$selection = Get-KmcCavalierPlanSelection 'cav08-plan-bearboar-smilodon-saveretrain-01'   # the tracked plan at its reviewed hash, valid for the engine
if ($selection.name -cne 'bearboar-smilodon-saveretrain') { throw 'FAIL the plan is not the reviewed one' }
$mount = '26151090ad4744ea96dbb7e0537a4a7f'; $cat = '8a6986e17799d7d4b90f0c158b31c5b9'; $other = ('f' * 32)
function New-Place([string]$Who, [int]$At, [string]$Id, [string]$Kind = 'MechanicActionBarSlotAbility') { return @{ index = $At; kind = $Kind; unit = $Who; id = $Id; caster = $Who; live = $true; bad = $false } }
# The bars as the run reads them: the owner's never changes; the rider's holds the filled place once it is filled.
function New-Bars([int]$Rider, [bool]$Filled, [int]$Second) {
    $one = @(New-Place 'u-rider' 0 ('a' * 32)); if ($Filled) { $one += New-Place 'u-rider' 12 $other }; if ($Rider -ge 0) { $one += New-Place 'u-rider' $Rider $mount }
    $two = @(New-Place 'u-second' 0 ('b' * 32)); if ($Second -ge 0) { $two += New-Place 'u-second' $Second $mount }
    return @{ 'u-rider' = $one; 'u-second' = $two; 'u-owner' = @((New-Place 'u-owner' 2 $mount), (New-Place 'u-owner' 5 ('c' * 32) 'MechanicActionBarSlotItem')); 'u-main' = @() }
}
function New-Person([string]$Id, [int]$Level, [int]$Cavalier, [string]$Order, [string]$Animal) { return @{ id = $Id; level = $Level; cavalier = $Cavalier; continues = $Cavalier; orders = @(if ($Cavalier) { $Order }); linked = $Animal; sources = 1; spawned = @($Animal) } }
function New-Preview([string]$Id, [string]$Order, [string]$Animal) { return @{ complete = $true; class = 'CavalierClass'; copy = (New-Person $Id 2 1 $Order $Animal); unit = (New-Person $Id 1 0 $Order $Animal) } }
# The one companion as the game stores it on both sides, and the one placement of a new button: place 0 was taken, 1 is the first free one.
function New-Owned([string]$Id, [string]$Animal, [int]$Level, [string]$Kind = $cat) { return @{ id = $Animal; blueprint = $Kind; feature = '126712ef923ab204983d6f107629c895'; ownerLevel = $Level; rank = $Level; level = 3; ownership = @{ owner = $Id; petId = $Animal; spawnedId = $Animal; masterId = $Id; master = $Id; sources = 1; active = $true; ofOwner = @($Animal) } } }
function New-Placed { return @(@{ index = 1; frame = 100; bar = @('x') + @('') * 13 }) }
function New-Window([string]$Animal, [switch]$Again) { return @{ level = 2; by = $(if ($Again) { 'button' } else { 'level' }); linked = $Animal; copy = $Animal; row = $true; settled = $true; shown = $true; click = $true
    judged = @{ mode = 'FullScreenUi'; found = $(if ($Again) { $Animal } else { $null }); waiting = [int](-not $Again); unit = [int][bool]$Again; spawned = @($Animal) } } }
# What one filled level wrote down about its list of companions.
function New-Filled([string]$Order, $Choices) {
    $list = $(if ($Order -ceq 'Paw') { 'CavalierPawMountSelection' } else { 'CavalierMountSelection' }); $level = @{ nextLevel = 2; class = 'CavalierClass'; choices = $Choices; ($list + 'Offered') = @('CavalierMountContinue') }
    $level[$list + 'IllegalAttempts'] = @(@($script:KmcPlanMounts.Keys) + @(if ($Order -ceq 'Paw') { 'ContinueRidingDog' }) | ForEach-Object { @{ name = "CavalierMount$_"; accepted = $false } }); return $level
}
function New-Way([string]$Step, [string]$Id, [string]$Order, [string]$Old, [string]$Animal, $Bars, [switch]$Closed) {
    $choices = @("CavalierOrderSelection=CavalierOrder${Order}Progression", $(if ($Order -ceq 'Paw') { 'CavalierPawMountSelection=CavalierMountContinue' } else { 'CavalierMountSelection=CavalierMountContinue' })); $last = New-Window $Animal -Again:$Closed; $windows = @($last); $last.previews = @(New-Preview $Id $Order $Animal)
    if ($Closed) {
        $first = New-Window $Animal; $first.tried = New-Filled $Order $choices; $first.closed = @{ unit = (New-Person $Id 1 0 $Order $Animal); animals = @($Animal); due = $true }; $first.filled = @{ index = 12; id = $other; button = 1 }
        $last.previews = @((New-Preview $Id $Order $Animal), (New-Preview $Id $Order $Animal)); $windows = @($first, $last)
    }
    return @{ id = $Step; do = 'retrain'; result = @{ mount = @($Old, $Animal); button = @(if ($Closed) { 12, 1 } else { -1, -1 }); levels = @(@{ nextLevel = 1; class = 'DruidClass' }, (New-Filled $Order $choices))
        nextLevels = $windows; owned = (New-Owned $Id $Animal 2); placements = @(if ($Closed) { New-Placed }); after = (New-Person $Id 2 1 $Order $Animal); animals = @($Animal); bars = $Bars } }
}
$healthy = ConvertTo-Json -Depth 12 -Compress -InputObject @{ events = @(); units = @{ rider = @{ id = 'u-rider' }; riderMount = @{ id = 'cat-one' }; second = @{ id = 'u-second' }; secondMount = @{ id = 'cat-two' }; owner = @{ id = 'u-owner' }; main = @{ id = 'u-main' } }; steps = @(
    @{ id = 'drag'; do = 'shortcut'; result = @{ from = 1; place = 12; before = (New-Bars 1 $false 1); bars = (New-Bars 12 $false 1) } }
    (New-Way 'to-smilodon' 'u-rider' 'Lion' 'horse' 'cat-one' (New-Bars 1 $true 1) -Closed)
    @{ id = 'drag-again'; do = 'shortcut'; result = @{ from = 1; place = 13; before = (New-Bars 1 $true 1); bars = (New-Bars 13 $true 1) } }
    @{ id = 'level'; do = 'levelUp'; result = @{ sheet = @{ level = 3 }; granted = (New-Owned 'u-rider' 'cat-one' 3); bars = (New-Bars 13 $true 1) } }
    @{ id = 'other-dog'; do = 'retrain'; result = @{ mount = @('dog-one', 'dog-two'); button = @(1, 1); placements = @(New-Placed); bars = (New-Bars 13 $true 1) } }
    @{ id = 'off'; do = 'shortcut'; result = @{ from = 1; place = $null; before = (New-Bars 13 $true 1); bars = (New-Bars 13 $true -1) } }
    (New-Way 'second-smilodon' 'u-second' 'Paw' 'dog-two' 'cat-two' (New-Bars 13 $true -1))
    @{ id = 'save'; do = 'save'; result = @{ saved = @{ mounted = $true }; barsAtSave = (New-Bars 13 $true -1); ownedAtSave = @{ 'u-rider' = (New-Owned 'u-rider' 'cat-one' 3); 'u-second' = (New-Owned 'u-second' 'cat-two' 2); 'u-owner' = (New-Owned 'u-owner' 'horse-owner' 5 'horse'); 'u-main' = $null } } }) }
$passed = 0
function Row([string]$Id) { return @($run.steps | Where-Object { $_.id -ceq $Id })[0].result }
function Place($Bars, [string]$Who, [int]$At) { return @($Bars.$Who | Where-Object { $_.index -eq $At })[0] }
function Settle([string]$What, [string]$Refusal, $Said) {
    if (($Refusal -and [string]$Said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $Said)) { throw "FAIL ${What}: $(if ($null -eq $Said) { 'accepted' } else { $Said })" }
    $script:passed++; Write-Output "PASS $What"
}
function Try-Run([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $run = ConvertFrom-Json -InputObject $healthy; . $Change
    $said = $null; try { [void](& $reader $run) } catch { $said = $_.Exception.Message }; Settle $What $Refusal $said
}
Try-Run 'a sound run' ''
# KI10A1: the level that opens by itself, closed and opened again, and taken.
Try-Run 'a second level opened without a link' 'to-smilodon opened level 2 without the link to the new animal (linked)' { (Row 'to-smilodon').nextLevels[0].linked = $null }
Try-Run 'a window that copied the character too early' 'second-smilodon opened level 2 without the link to the new animal (copy)' { (Row 'second-smilodon').nextLevels[0].copy = $null }
Try-Run 'a link to the animal he gave up' 'to-smilodon opened level 2 without the link to the new animal (linked)' { (Row 'to-smilodon').nextLevels[0].linked = 'horse' }
Try-Run 'a retraining that kept the animal' 'to-smilodon brought no new animal' { (Row 'to-smilodon').mount = @('horse', 'horse') }
Try-Run 'Cavalier barred when the level opens' 'to-smilodon bars Cavalier at level 2 (row)' { (Row 'to-smilodon').nextLevels[0].row = $false }
Try-Run 'Cavalier barred when it is clicked' 'second-smilodon bars Cavalier at level 2 (click)' { (Row 'second-smilodon').nextLevels[0].click = $false }
Try-Run 'a new animal that was among the units before the window opened' 'second-smilodon, window 1: the new animal waits 0 time(s), is there 1 time(s)' { $seen = (Row 'second-smilodon').nextLevels[0].judged; $seen.waiting = 0; $seen.unit = 1; $seen.found = 'cat-two' }
Try-Run 'a new animal that is nowhere' 'to-smilodon, window 1: the new animal waits 0 time(s), is there 0 time(s)' { (Row 'to-smilodon').nextLevels[0].judged.waiting = 0 }
Try-Run 'a new animal still not among the units after the window was closed' 'to-smilodon, window 2: the new animal waits 1 time(s)' { $seen = (Row 'to-smilodon').nextLevels[1].judged; $seen.waiting = 1; $seen.unit = 0; $seen.found = $null }
Try-Run 'an empty text where the copy found nothing' "to-smilodon, window 1: the new animal waits 1 time(s), is there 0 time(s) and is found as ''" { (Row 'to-smilodon').nextLevels[0].judged.found = '' }
foreach ($row in @('an empty list', @()), @('a list of nothing', @($null))) { Try-Run "$($row[0]) where the copy found nothing" 'to-smilodon, window 1: the new animal waits 1 time(s), is there 0 time(s)' { (Row 'to-smilodon').nextLevels[0].judged.found = $row[1] } }
Try-Run 'a list where the copy found the animal' 'to-smilodon, window 2: the new animal waits 0 time(s), is there 1 time(s)' { (Row 'to-smilodon').nextLevels[1].judged.found = @('cat-one') }
foreach ($who in 'copy','unit') { Try-Run "a window of somebody else ($who)" "Window 1 shows somebody else ($who)" { foreach ($one in (Row 'to-smilodon').nextLevels[1].previews) { $one.$who.id = 'u-owner' } } }
Try-Run 'a window of somebody else, the other retraining' 'second-smilodon, the window, shows somebody else (copy)' { (Row 'second-smilodon').nextLevels[0].previews[0].copy.id = 'u-rider' }
Try-Run 'another level taken' 'second-smilodon took the levels number 1+3' { (Row 'second-smilodon').levels[1].nextLevel = 3 }
Try-Run 'another level filled first' 'The first window was filled for level 3' { (Row 'to-smilodon').nextLevels[0].tried.nextLevel = 3 }
Try-Run 'the same window with its fields in another order' '' { $one = (Row 'to-smilodon').nextLevels[1].previews[1]; $names = @($one.copy.PSObject.Properties.Name); [array]::Reverse($names); $one.copy = $one.copy | Select-Object $names }
Try-Run 'a second window with one field more' 'The window opened again shows another level than the first one' { (Row 'to-smilodon').nextLevels[1].previews[1].copy | Add-Member feats 3 }
Try-Run 'a copy that found nothing behind the closed window' "to-smilodon, window 2: the new animal waits 0 time(s), is there 1 time(s) and is found as ''" { (Row 'to-smilodon').nextLevels[1].judged.found = $null }
Try-Run 'a window that does not say where the animal stood' 'to-smilodon, window 2, was opened by' { (Row 'to-smilodon').nextLevels[1].judged = $null }
foreach ($row in @('to-smilodon', 0), @('to-smilodon', 1), @('second-smilodon', 0)) { Try-Run "a window that does not say what the copy found, $($row[0]) $($row[1] + 1)" "$($row[0]), window $($row[1] + 1), does not say whether the copy found the new animal" { (Row $row[0]).nextLevels[$row[1]].judged.PSObject.Properties.Remove('found') } }
Try-Run 'a window opened again by the level before' 'to-smilodon, window 2, was opened by' { (Row 'to-smilodon').nextLevels[1].by = 'level' }
Try-Run 'a copy whose grant names the old animal' 'second-smilodon, window 1, names the granted horse' { (Row 'second-smilodon').nextLevels[0].judged.spawned = @('horse') }
Try-Run 'a window that was never opened again' 'to-smilodon opened the next level 1 time(s), not 2' { (Row 'to-smilodon').nextLevels = @((Row 'to-smilodon').nextLevels[1]) }
Try-Run 'a first window that was not filled' 'The level was not filled twice' { (Row 'to-smilodon').nextLevels[1].previews = @((Row 'to-smilodon').nextLevels[1].previews[0]) }
Try-Run 'a filled level that is not complete' 'Window 1 is no complete level of Cavalier' { (Row 'to-smilodon').nextLevels[1].previews[0].complete = $false }
Try-Run 'a preview linked to another animal' 'Window 2, the copy, is linked to ''horse''' { (Row 'to-smilodon').nextLevels[1].previews[1].copy.linked = 'horse' }
Try-Run 'a preview with two sources of a companion' 'has 2 sources of a companion' { (Row 'to-smilodon').nextLevels[1].previews[1].copy.sources = 2 }
Try-Run 'a preview that changes the character himself' 'Window 1, the character, is level 2 with Cavalier 1' { $p = (Row 'to-smilodon').nextLevels[1].previews[0]; $p.unit = $p.copy }
Try-Run 'a second window unlike the first' 'Window 2 shows somebody else (copy)' { (Row 'to-smilodon').nextLevels[1].previews[1].copy.id = 'u-second' }
Try-Run 'another level taken than the one shown first' 'The level taken is not the one that was filled first' { (Row 'to-smilodon').levels[1].choices = @('CavalierOrderSelection=CavalierOrderLionProgression', 'CavalierMountSelection=CavalierMountHorse') }
Try-Run 'Cavalier missing in the list of classes' 'second-smilodon bars Cavalier at level 2 (shown)' { (Row 'second-smilodon').nextLevels[0].shown = $false }
Try-Run 'a window that never settled' 'to-smilodon bars Cavalier at level 2 (settled)' { (Row 'to-smilodon').nextLevels[1].settled = $false }
Try-Run 'another mount than the continued one, both times' 'The first window was filled without CavalierMountSelection=CavalierMountContinue' { $c = @('CavalierOrderSelection=CavalierOrderLionProgression', 'CavalierMountSelection=CavalierMountHorse'); (Row 'to-smilodon').levels[1].choices = $c; (Row 'to-smilodon').nextLevels[0].tried.choices = $c }
Try-Run 'a companion of somebody else' 'do not name each other' { (Row 'second-smilodon').owned.ownership.master = 'u-rider' }
Try-Run 'a second animal that names him' 'do not name each other' { (Row 'to-smilodon').owned.ownership.ofOwner = @('cat-one', 'horse') }
Try-Run 'a companion without the rank of the level' 'with a companion of rank 1, not 2 and 2' { (Row 'second-smilodon').owned.rank = 1 }
Try-Run 'another animal' 'has the companion cat-three' { (Row 'to-smilodon').owned.id = 'cat-three' }
Try-Run 'no single companion' 'has not exactly one companion from one source' { (Row 'to-smilodon').owned = $null }
Try-Run 'a run that went on with another animal' 'an animal the run does not go on with' { $run.units.secondMount.id = 'cat-three' }
Try-Run 'a level that left the animal behind' 'After the level the rider is level 3 with a companion of rank 2' { (Row 'level').granted.rank = 2 }
Try-Run 'a companion lost by the save' 'At the save second has not exactly one companion' { (Row 'save').ownedAtSave.'u-second' = $null }
Try-Run 'a closed window that kept its level' 'After closing the window the character is level 2' { $c = (Row 'to-smilodon').nextLevels[0].closed; $c.unit = (Row 'to-smilodon').after }
Try-Run 'a second animal after closing' 'After closing the window the character has the animals cat-one+cat-three' { (Row 'to-smilodon').nextLevels[0].closed.animals = @('cat-one', 'cat-three') }
Try-Run 'two Druid levels' 'second-smilodon took the levels DruidClass+DruidClass' { (Row 'second-smilodon').levels[1].class = 'DruidClass' }
Try-Run 'a Cavalier without the continued companion' 'second-smilodon, the character, is level 2 with Cavalier 1, Paw and the continued companion 0 time(s)' { (Row 'second-smilodon').after.continues = 0 }
Try-Run 'another order' 'second-smilodon, the character, is level 2 with Cavalier 1, Lion' { (Row 'second-smilodon').after.orders = @('Lion') }
Try-Run 'a second animal' 'to-smilodon left the animals cat-one+horse' { (Row 'to-smilodon').animals = @('cat-one', 'horse') }
Try-Run 'an animal granted beside the living one' 'the granted horse' { (Row 'to-smilodon').after.spawned = @('horse') }
# What the filled windows offered, and the animal each look names.
Try-Run 'a Paw who could also continue a Riding Dog' 'second-smilodon, the level taken, offers' { (Row 'second-smilodon').levels[1].CavalierPawMountSelectionOffered = @('CavalierMountContinue', 'CavalierMountContinueRidingDog') }
Try-Run 'a second companion taken beside the first' 'The first window let a second companion be taken' { (Row 'to-smilodon').nextLevels[0].tried.CavalierMountSelectionIllegalAttempts[3].accepted = $true }
Try-Run 'a new animal nobody tried' 'to-smilodon, the level taken, refused' { $l = (Row 'to-smilodon').levels[1]; $l.CavalierMountSelectionIllegalAttempts = @($l.CavalierMountSelectionIllegalAttempts | Select-Object -Skip 1) }
Try-Run 'a Riding Dog''s row that was never tried' 'second-smilodon, the level taken, refused' { $l = (Row 'second-smilodon').levels[1]; $l.CavalierPawMountSelectionIllegalAttempts = @($l.CavalierPawMountSelectionIllegalAttempts | Where-Object { $_.name -cne 'CavalierMountContinueRidingDog' }) }
Try-Run 'both windows granting the old animal' 'has the granted horse, not the new animal' { foreach ($p in (Row 'to-smilodon').nextLevels[1].previews) { $p.copy.spawned = @('horse') } }
Try-Run 'a wrong animal granted after closing' 'After closing the window the character has the granted horse' { (Row 'to-smilodon').nextLevels[0].closed.unit.spawned = @('horse') }
Try-Run 'a Smilodon granted by the Cavalier' 'not from the Druid''s own choice' { (Row 'to-smilodon').owned.feature = '3fb4702cf3c22f2284c87c2a00cb171c' }
# KI10A3: the bars.
Try-Run 'a second rider who never had a button' 'had no Mount button that the other dog could replace' { foreach ($b in (Row 'drag').before, (Row 'drag').bars, (Row 'to-smilodon').bars, (Row 'drag-again').before, (Row 'drag-again').bars, (Row 'level').bars) { $b.'u-second' = @($b.'u-second' | Where-Object { $_.id -cne $mount }) }; (Row 'other-dog').button = @(-1, 1) }
Try-Run 'a retraining that found the button elsewhere' 'to-smilodon found the Mount button at 4' { (Row 'to-smilodon').button = @(4, 1) }
Try-Run 'a new button that stood elsewhere first' 'to-smilodon showed the new Mount button at 5 for a moment' { (Row 'to-smilodon').button = @(12, 5) }
Try-Run 'another dog whose button stood elsewhere first' 'other-dog showed the new Mount button at 5 for a moment' { (Row 'other-dog').button = @(1, 5) }
Try-Run 'a new button that stood elsewhere while the window was closed' 'to-smilodon showed the new Mount button at 5 for a moment' { (Row 'to-smilodon').nextLevels[0].filled.button = 5 }
Try-Run 'two new buttons for a moment' 'to-smilodon showed the new Mount button at -2 for a moment' { (Row 'to-smilodon').button = @(12, -2) }
Try-Run 'two new buttons while the window was closed' 'to-smilodon showed the new Mount button at -2 for a moment' { (Row 'to-smilodon').nextLevels[0].filled.button = -2 }
Try-Run 'a new button never looked for' 'to-smilodon showed the new Mount button at' { (Row 'to-smilodon').nextLevels[0].filled.button = $null }
Try-Run 'a level that lost an ordinary ability' 'level changed the bar of u-rider at 0' { $b = (Row 'level').bars; $b.'u-rider' = @($b.'u-rider' | Where-Object { $_.index -ne 0 }) }
Try-Run 'an ability that could not be read on a cleared bar' 'could not read the ability' { $b = (Row 'save').barsAtSave; $b.'u-second' = @($b.'u-second') + (ConvertFrom-Json (ConvertTo-Json @{ index = 1; kind = 'MechanicActionBarSlotAbility'; unit = 'u-second'; id = $mount; bad = $true; fault = 'NullReferenceException' })) }
Try-Run 'an unread ability whose name is lost as well' 'could not read the ability' { $b = (Row 'off').bars; $b.'u-second' = @($b.'u-second') + (ConvertFrom-Json (ConvertTo-Json @{ index = 1; kind = 'MechanicActionBarSlotAbility'; unit = 'u-second'; id = $null; bad = $true; fault = 'NullReferenceException' })) }
Try-Run 'a button that did not come back' 'left it at -1; the first free place was 1' { $b = (Row 'to-smilodon').bars; $b.'u-rider' = @($b.'u-rider' | Where-Object { $_.id -cne $mount }) }
Try-Run 'a button that was never placed' 'to-smilodon placed the Mount button 0 time(s)' { (Row 'to-smilodon').placements = @() }
Try-Run 'a button placed twice' 'other-dog placed the Mount button 2 time(s)' { $r = Row 'other-dog'; $r.placements = @($r.placements) + @($r.placements) }
Try-Run 'a button beyond the first free place' 'the first free place was 1' { (Row 'to-smilodon').placements[0].index = 3; (Place (Row 'to-smilodon').bars 'u-rider' 1).index = 3 }
Try-Run 'a button on the second bar' 'left it at 20; the first free place was 1' { (Place (Row 'other-dog').bars 'u-second' 1).index = 20 }
Try-Run 'a button back on its old place' 'put the new Mount button back where the old one stood' { $r = Row 'to-smilodon'; $r.placements[0].bar = @('x') * 12 + @('', ''); $r.placements[0].index = 12; (Place $r.bars 'u-rider' 12).index = 1; (@($r.bars.'u-rider' | Where-Object { $_.id -ceq $mount })[0]).index = 12 }
Try-Run 'an ability that gave way' 'the other ability did not stay at 12' { (Place (Row 'to-smilodon').bars 'u-rider' 12).id = 'e' * 32 }
Try-Run 'two Mount buttons' 'to-smilodon shows 2 Mount buttons' { (Place (Row 'to-smilodon').bars 'u-rider' 0).id = $mount }
Try-Run 'a stale Mount button' 'not his own live one' { (Place (Row 'to-smilodon').bars 'u-rider' 1).live = $false }
Try-Run 'a Mount button the game calls bad' 'not his own live one' { (Place (Row 'to-smilodon').bars 'u-rider' 1).bad = $true }
Try-Run 'a Mount button of somebody else' 'not his own live one' { (Place (Row 'to-smilodon').bars 'u-rider' 1).caster = 'u-second' }
Try-Run 'an ability behind the button on a bar' 'one of the abilities behind the Mount button on the bar of u-rider' { (Place (Row 'level').bars 'u-rider' 0).id = 'f053faad986631688defa003cd7bda0e' }
Try-Run 'a place read twice' 'names a place of a bar twice' { (Place (Row 'to-smilodon').bars 'u-rider' 1).index = 0 }
Try-Run 'an old place nobody filled' 'Nothing else was put on the old place' { (Row 'to-smilodon').nextLevels[0].filled = $null }
Try-Run 'a dead ability on the old place' 'the other ability did not stay at 12' { (Place (Row 'to-smilodon').bars 'u-rider' 12).live = $false }
Try-Run 'a dead ability on the old place at the save' 'The save: the other ability did not stay at 12' { (Place (Row 'save').barsAtSave 'u-rider' 12).live = $false }
Try-Run 'a dog that stayed the same' 'The second rider did not get another dog' { (Row 'other-dog').mount = @('dog-two', 'dog-two') }
Try-Run 'a button the player had taken off' 'The second retraining put back the Mount button' { (Row 'second-smilodon').bars = (Row 'other-dog').bars }
Try-Run 'a button that was there for a moment' 'had a Mount button at 1 that the player had taken off' { (Row 'second-smilodon').button = @(-1, 1) }
Try-Run 'an animal below its rank''s level' 'second-smilodon, the character, has a companion of level 2, not 3' { (Row 'second-smilodon').owned.level = 2 }
Try-Run 'a button placed and gone again' 'placed a Mount button the player had taken off' { (Row 'second-smilodon').placements = @((Row 'other-dog').placements) }
Try-Run 'a level that moved the button' 'The level moved the Mount button the player had placed' { (Place (Row 'level').bars 'u-rider' 13).index = 4 }
Try-Run 'a level that removed the other ability' 'The level: the other ability did not stay' { $b = (Row 'level').bars; $b.'u-rider' = @($b.'u-rider' | Where-Object { $_.index -ne 12 }) }
Try-Run 'a change on the owner''s bar' 'second-smilodon changed the bar of u-owner at 5' { (Place (Row 'second-smilodon').bars 'u-owner' 5).index = 6 }
Try-Run 'a change on the other rider''s bar, mended before the save' 'other-dog changed the bar of u-rider at 0' { (Place (Row 'other-dog').bars 'u-rider' 0).id = 'd' * 32 }
Try-Run 'the other rider''s button moved and moved back' 'to-smilodon changed the bar of u-second' { (Place (Row 'to-smilodon').bars 'u-second' 1).index = 2 }
Try-Run 'a drag that took something else along' 'drag changed the bar of u-rider at 0' { (Row 'drag').bars.'u-rider' = @((Row 'drag').bars.'u-rider' | Where-Object { $_.index -ne 0 }) }
Try-Run 'a change between two steps' 'off, before, changed the bar of u-owner at 2' { (Place (Row 'off').before 'u-owner' 2).index = 3 }
Try-Run 'a bar the game filled at first sight' '' { foreach ($b in (Row 'level').bars, (Row 'other-dog').bars, (Row 'off').before, (Row 'off').bars, (Row 'second-smilodon').bars, (Row 'save').barsAtSave) { $b.'u-owner' = @($b.'u-owner') + (ConvertFrom-Json (ConvertTo-Json (New-Place 'u-owner' 7 ('9' * 32)))) } }
Try-Run 'a bad place the game emptied' '' { (Place (Row 'drag').before 'u-owner' 5).bad = $true; foreach ($b in (Row 'drag').bars, (Row 'to-smilodon').bars, (Row 'drag-again').before, (Row 'drag-again').bars, (Row 'level').bars, (Row 'other-dog').bars, (Row 'off').before, (Row 'off').bars, (Row 'second-smilodon').bars, (Row 'save').barsAtSave) { $b.'u-owner' = @($b.'u-owner' | Where-Object { $_.index -ne 5 }) } }
Try-Run 'a bar nobody read' 'other characters than the four' { (Row 'level').bars.PSObject.Properties.Remove('u-main') }
Try-Run 'a fifth character' 'other characters than the four' { Add-Member -InputObject (Row 'level').bars 'u-five' @() }
$seat = $true; Try-Run 'a save whose pair was never measured' 'rest' { }; $seat = $false
# The load of that save.
function New-Companions { return @{ 'u-rider' = (New-Owned 'u-rider' 'cat-one' 3); 'u-second' = (New-Owned 'u-second' 'cat-two' 2); 'u-owner' = (New-Owned 'u-owner' 'horse-owner' 5 'horse'); 'u-main' = $null } }
function Try-Load([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $run = ConvertFrom-Json -InputObject $healthy; $save = Row 'save'
    $b = ConvertFrom-Json (ConvertTo-Json -Depth 8 @{ bars = @{ first = (New-Bars 13 $true -1); last = (New-Bars 13 $true -1); owned = @{ first = (New-Companions); last = (New-Companions) }; owners = @{ 'u-rider' = @('cat-one'); 'u-second' = @('cat-two'); 'u-owner' = @('horse-owner') } } }); . $Change
    $said = $null; try { Assert-KmcRetrainCold $b $save $run.units } catch { $said = $_.Exception.Message }; Settle $What $Refusal $said
}
Try-Load 'a sound load' ''
Try-Load 'a load that moved the button' 'The load (first) changed the bar of u-rider at 13' { (Place $b.bars.first 'u-rider' 13).index = 3 }
Try-Load 'an animal that lost a level after the load' 'After the load (last) second has a companion of level 2, not 3' { $b.bars.owned.last.'u-second'.level = 2 }
foreach ($row in @('nothing', $null), @('a list of nothing', @($null))) { Try-Load "a loaded bar that is $($row[0])" 'The load (last) does not show the bar of u-main as a list of places' { $b.bars.last.'u-main' = $row[1] } }
Try-Load 'a load with a stale button' 'The load (first) changed the bar of u-rider at 13' { (Place $b.bars.first 'u-rider' 13).live = $false }
Try-Load 'a load that brought the removed button back' 'The load (last) changed the bar of u-second: its Mount button went from -1 to 1' { $b.bars.last.'u-second' = @($b.bars.last.'u-second') + (ConvertFrom-Json (ConvertTo-Json (New-Place 'u-second' 1 $mount))) }
Try-Load 'a load that lost the other ability' 'The load (last) changed the bar of u-rider at 12' { $b.bars.last.'u-rider' = @($b.bars.last.'u-rider' | Where-Object { $_.index -ne 12 }) }
Try-Load 'an ordinary ability that went after the first look' 'The time after the load changed the bar of u-owner at 7' { $b.bars.first.'u-owner' = @($b.bars.first.'u-owner') + (ConvertFrom-Json (ConvertTo-Json (New-Place 'u-owner' 7 ('9' * 32)))) }
Try-Load 'a loaded Smilodon that the Cavalier granted' 'not from the Druid''s own choice' { $b.bars.owned.last.'u-second'.feature = '3fb4702cf3c22f2284c87c2a00cb171c' }
Try-Load 'a load without one of the bars' 'The load (first) shows the bars of other characters' { $b.bars.first.PSObject.Properties.Remove('u-owner') }
Try-Load 'a second animal after the load' 'After the load second has the companions cat-two+cat-three' { $b.bars.owners.'u-second' = @('cat-two', 'cat-three') }
Try-Load 'a link lost at the end of the load' 'After the load (last) second has not exactly one companion' { $b.bars.owned.last.'u-second' = $null }
Try-Load 'a loaded animal that lost its rank' 'After the load (first) rider is level 3 with a companion of rank 2' { $b.bars.owned.first.'u-rider'.rank = 2 }
Try-Load 'no animal after the load' 'After the load rider has the companions' { $b.bars.owners.'u-rider' = @() }
# Who may hold the mounted controls when that load ends, as the whole result is judged (BearBoarCold.ps1): the foundation's owner, the rider whose pair was saved,
# and the second rider, whose button is off his bar and whose controls are leased to him all the same.
. (Join-Path $PSScriptRoot 'runtime/BearBoarCold.ps1')
function Try-Owners([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $h = ConvertFrom-Json (ConvertTo-Json -Depth 9 @{ owner = @{ id = 'u-owner' }; bearBoarCold = @{ final = @{ state = @{ petOfRider = 'cat-one'; rider = @{ id = 'u-rider' }; mount = @{ id = 'cat-one'; blueprint = $cat } } }; bars = @{ owned = @{ last = (New-Companions) } } } }); $want = 'u-owner+u-rider+u-second'; . $Change
    $said = $null; try { $ids = @(Get-KmcBearBoarColdControlOwners $h); if (($ids -join '+') -cne $want) { $said = 'owners ' + ($ids -join '+') } } catch { $said = $_.Exception.Message }; Settle $What $Refusal $said
}
Try-Owners 'the three who hold the controls after the load' ''
Try-Owners 'a second rider without his companion' 'ends with 0 further owner(s)' { $h.bearBoarCold.bars.owned.last.'u-second' = $null }
Try-Owners 'a fourth owner' 'ends with 2 further owner(s)' { $h.bearBoarCold.bars.owned.last.'u-main' = $h.bearBoarCold.bars.owned.last.'u-second' }
Try-Owners 'the load of any other save' '' { $h.bearBoarCold.PSObject.Properties.Remove('bars'); $want = 'u-owner+u-rider' }
foreach ($row in @('cav08-bearboar-cold-smilodon-saveretrain-01', $true), @('cav08-bearboar-cold-smilodon-save-01', $false)) { if ((Test-KmcRetrainCold $row[0]) -ne $row[1]) { throw "FAIL the load $($row[0])" }; $passed++ }
Write-Output "SUMMARY PASS=$passed FAIL=0"
