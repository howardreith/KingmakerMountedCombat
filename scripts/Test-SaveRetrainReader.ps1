# The readers of the plan bearboar-smilodon-saveretrain and of the bars its load shows (runtime/RetrainBars.ps1) on made-up runs: they accept a sound one and name each defect. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
foreach ($part in 'CavalierStrikeAttempts','OrdinaryAttackFoundation','CavalierPlan') { . (Join-Path $PSScriptRoot "runtime/$part.ps1") }
function Case([string]$Name, [scriptblock]$Body) { & $Body }
$reader = Join-Path $PSScriptRoot 'runtime/cavalier-plans/bearboar-smilodon-saveretrain.assert.ps1'
$selection = Get-KmcCavalierPlanSelection 'cav08-plan-bearboar-smilodon-saveretrain-01'   # the tracked plan at its reviewed hash, valid for the engine
if ($selection.name -cne 'bearboar-smilodon-saveretrain') { throw 'FAIL the plan is not the reviewed one' }
$mount = '26151090ad4744ea96dbb7e0537a4a7f'; $cat = '8a6986e17799d7d4b90f0c158b31c5b9'; $other = ('f' * 32)
function New-Place([string]$Who, [int]$At, [string]$Id, [string]$Kind = 'MechanicActionBarSlotAbility') { return @{ index = $At; kind = $Kind; unit = $Who; id = $Id; caster = $Who; live = $true } }
# The bars as the run reads them: the owner's never changes; the rider's holds the filled place once it is filled.
function New-Bars([int]$Rider, [bool]$Filled, [int]$Second) {
    $one = @(New-Place 'u-rider' 0 ('a' * 32)); if ($Filled) { $one += New-Place 'u-rider' 12 $other }; if ($Rider -ge 0) { $one += New-Place 'u-rider' $Rider $mount }
    $two = @(New-Place 'u-second' 0 ('b' * 32)); if ($Second -ge 0) { $two += New-Place 'u-second' $Second $mount }
    return @{ 'u-rider' = $one; 'u-second' = $two; 'u-owner' = @((New-Place 'u-owner' 2 $mount), (New-Place 'u-owner' 5 'Potion of Haste' 'MechanicActionBarSlotItem')) }
}
function New-Person([string]$Id, [int]$Level, [int]$Cavalier, [string]$Order, [string]$Animal) { return @{ id = $Id; level = $Level; cavalier = $Cavalier; continues = $Cavalier; orders = @(if ($Cavalier) { $Order }); linked = $Animal; sources = 1; spawned = @($Animal) } }
function New-Preview([string]$Id, [string]$Order, [string]$Animal) { return @{ complete = $true; class = 'CavalierClass'; copy = (New-Person $Id 2 1 $Order $Animal); unit = (New-Person $Id 1 0 $Order $Animal) } }
function New-Window([string]$Animal) { return @{ level = 2; linked = $Animal; copy = $Animal; row = $true; click = $true } }
function New-Way([string]$Step, [string]$Id, [string]$Order, [string]$Old, [string]$Animal, $Bars, [switch]$Closed) {
    $choices = @("CavalierOrder=$Order", 'CavalierMount=Continue'); $last = New-Window $Animal; $windows = @($last); $last.previews = @(New-Preview $Id $Order $Animal)
    if ($Closed) {
        $first = New-Window $Animal; $first.tried = @{ nextLevel = 2; class = 'CavalierClass'; choices = $choices }; $first.closed = @{ unit = (New-Person $Id 1 0 $Order $Animal); animals = @($Animal); due = $true }; $first.filled = @{ index = 12; id = $other }
        $last.previews = @((New-Preview $Id $Order $Animal), (New-Preview $Id $Order $Animal)); $windows = @($first, $last)
    }
    return @{ id = $Step; do = 'retrain'; result = @{ mount = @($Old, $Animal); button = @(12, 1); levels = @(@{ nextLevel = 1; class = 'DruidClass' }, @{ nextLevel = 2; class = 'CavalierClass'; choices = $choices })
        nextLevels = $windows; companion = @{ id = $Animal; blueprint = $cat; master = $Id }; after = (New-Person $Id 2 1 $Order $Animal); animals = @($Animal); bars = $Bars } }
}
$healthy = ConvertTo-Json -Depth 12 -Compress -InputObject @{ events = @(); units = @{ rider = @{ id = 'u-rider' }; riderMount = @{ id = 'cat-one' }; second = @{ id = 'u-second' }; secondMount = @{ id = 'cat-two' }; owner = @{ id = 'u-owner' } }; steps = @(
    @{ id = 'drag'; do = 'shortcut'; result = @{ from = 1; place = 12; bars = (New-Bars 12 $false 1) } }
    (New-Way 'to-smilodon' 'u-rider' 'Lion' 'horse' 'cat-one' (New-Bars 1 $true 1) -Closed)
    @{ id = 'drag-again'; do = 'shortcut'; result = @{ from = 1; place = 13; bars = (New-Bars 13 $true 1) } }
    @{ id = 'level'; do = 'levelUp'; result = @{ sheet = @{ level = 3 }; bars = (New-Bars 13 $true 1) } }
    @{ id = 'other-dog'; do = 'retrain'; result = @{ mount = @('dog-one', 'dog-two'); bars = (New-Bars 13 $true 1) } }
    @{ id = 'off'; do = 'shortcut'; result = @{ from = 1; place = $null; bars = (New-Bars 13 $true -1) } }
    (New-Way 'second-smilodon' 'u-second' 'Paw' 'dog-two' 'cat-two' (New-Bars 13 $true -1))
    @{ id = 'save'; do = 'save'; result = @{ saved = @{ mounted = $true }; barsAtSave = (New-Bars 13 $true -1) } }) }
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
Try-Run 'a window that was never opened again' 'to-smilodon opened the next level 1 time(s), not 2' { (Row 'to-smilodon').nextLevels = @((Row 'to-smilodon').nextLevels[1]) }
Try-Run 'a first window that was not filled' 'The level was not filled twice' { (Row 'to-smilodon').nextLevels[1].previews = @((Row 'to-smilodon').nextLevels[1].previews[0]) }
Try-Run 'a filled level that is not complete' 'Window 1 is no complete level of Cavalier' { (Row 'to-smilodon').nextLevels[1].previews[0].complete = $false }
Try-Run 'a preview linked to another animal' 'Window 2, the copy, is linked to ''horse''' { (Row 'to-smilodon').nextLevels[1].previews[1].copy.linked = 'horse' }
Try-Run 'a preview with two sources of a companion' 'has 2 sources of a companion' { (Row 'to-smilodon').nextLevels[1].previews[1].copy.sources = 2 }
Try-Run 'a preview that changes the character himself' 'Window 1, the character, is level 2 with Cavalier 1' { $p = (Row 'to-smilodon').nextLevels[1].previews[0]; $p.unit = $p.copy }
Try-Run 'a second window unlike the first' 'The window opened again shows another level than the first one' { (Row 'to-smilodon').nextLevels[1].previews[1].copy.spawned = @('horse') }
Try-Run 'another level taken than the one shown first' 'The level taken is not the one that was filled first' { (Row 'to-smilodon').levels[1].choices = @('CavalierOrder=Lion', 'CavalierMount=Horse') }
Try-Run 'a closed window that kept its level' 'After closing the window the character is level 2' { $c = (Row 'to-smilodon').nextLevels[0].closed; $c.unit = (Row 'to-smilodon').after }
Try-Run 'a second animal after closing' 'After closing the window the character has the animals cat-one+cat-three' { (Row 'to-smilodon').nextLevels[0].closed.animals = @('cat-one', 'cat-three') }
Try-Run 'two Druid levels' 'second-smilodon took the levels DruidClass+DruidClass' { (Row 'second-smilodon').levels[1].class = 'DruidClass' }
Try-Run 'a Cavalier without the continued companion' 'second-smilodon, the character, is level 2 with Cavalier 1, Paw and the continued companion 0 time(s)' { (Row 'second-smilodon').after.continues = 0 }
Try-Run 'another order' 'second-smilodon, the character, is level 2 with Cavalier 1, Lion' { (Row 'second-smilodon').after.orders = @('Lion') }
Try-Run 'a second animal' 'to-smilodon left the animals cat-one+horse' { (Row 'to-smilodon').animals = @('cat-one', 'horse') }
Try-Run 'an animal granted beside the living one' 'the granted horse' { (Row 'to-smilodon').after.spawned = @('horse') }
# KI10A3: the bars.
Try-Run 'a button that did not come back' 'The new companion''s Mount button is at -1' { $b = (Row 'to-smilodon').bars; $b.'u-rider' = @($b.'u-rider' | Where-Object { $_.id -cne $mount }) }
Try-Run 'a button that took its old place back' 'did not stay' { (Place (Row 'to-smilodon').bars 'u-rider' 12).id = 'e' * 32 }
Try-Run 'two Mount buttons' 'The retraining shows 2 Mount buttons' { (Place (Row 'to-smilodon').bars 'u-rider' 0).id = $mount }
Try-Run 'a stale Mount button' 'not his own live one' { (Place (Row 'to-smilodon').bars 'u-rider' 1).live = $false }
Try-Run 'a Mount button of somebody else' 'not his own live one' { (Place (Row 'to-smilodon').bars 'u-rider' 1).caster = 'u-second' }
Try-Run 'a place read twice' 'names a place of a bar twice' { (Place (Row 'to-smilodon').bars 'u-rider' 1).index = 0 }
Try-Run 'an old place nobody filled' 'Nothing else was put on the old place' { (Row 'to-smilodon').nextLevels[0].filled = $null }
Try-Run 'a dead ability on the old place' 'did not stay' { (Place (Row 'to-smilodon').bars 'u-rider' 12).live = $false }
Try-Run 'a new dog without a button' 'A new dog of the same kind brought no Mount button' { $b = (Row 'other-dog').bars; $b.'u-second' = @($b.'u-second' | Where-Object { $_.id -cne $mount }) }
Try-Run 'a button the player had taken off' 'The second retraining put back the Mount button' { (Row 'second-smilodon').bars = (Row 'other-dog').bars }
Try-Run 'a level that moved the button' 'The level moved the Mount button the player had placed' { (Place (Row 'level').bars 'u-rider' 13).index = 4 }
Try-Run 'a level that removed the other ability' 'The level removed the other ability' { $b = (Row 'level').bars; $b.'u-rider' = @($b.'u-rider' | Where-Object { $_.index -ne 12 }) }
Try-Run 'a change on the owner''s bar' 'second-smilodon changed the bar of u-owner' { (Place (Row 'second-smilodon').bars 'u-owner' 5).index = 6 }
Try-Run 'a bar nobody read' 'level does not show the bar of u-owner' { (Row 'level').bars.PSObject.Properties.Remove('u-owner') }
Try-Run 'a save of a rider on foot' 'The save does not hold the mounted rider' { (Row 'save').saved.mounted = $false }
# The load of that save.
function Try-Load([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $run = ConvertFrom-Json -InputObject $healthy; $save = Row 'save'
    $b = ConvertFrom-Json (ConvertTo-Json -Depth 8 @{ bars = @{ first = (New-Bars 13 $true -1); last = (New-Bars 13 $true -1); owners = @{ 'u-rider' = @('cat-one'); 'u-second' = @('cat-two'); 'u-owner' = @('horse-owner') } } }); . $Change
    $said = $null; try { Assert-KmcRetrainCold $b $save $run.units } catch { $said = $_.Exception.Message }; Settle $What $Refusal $said
}
Try-Load 'a sound load' ''
Try-Load 'a load that moved the button' 'The bar of u-rider changed over the load (first)' { (Place $b.bars.first 'u-rider' 13).index = 3 }
Try-Load 'a load with a stale button' 'not his own live one' { (Place $b.bars.first 'u-rider' 13).live = $false }
Try-Load 'a load that brought the removed button back' 'The bar of u-second changed over the load (last)' { $b.bars.last.'u-second' = @($b.bars.last.'u-second') + (ConvertFrom-Json (ConvertTo-Json (New-Place 'u-second' 1 $mount))) }
Try-Load 'a load that lost the other ability' 'The bar of u-rider changed over the load (last)' { $b.bars.last.'u-rider' = @($b.bars.last.'u-rider' | Where-Object { $_.index -ne 12 }) }
Try-Load 'a load without one of the bars' 'other characters than the save (first)' { $b.bars.first.PSObject.Properties.Remove('u-owner') }
Try-Load 'a second animal after the load' 'After the load second has the companions cat-two+cat-three' { $b.bars.owners.'u-second' = @('cat-two', 'cat-three') }
Try-Load 'no animal after the load' 'After the load rider has the companions' { $b.bars.owners.'u-rider' = @() }
foreach ($row in @('cav08-bearboar-cold-smilodon-saveretrain-01', $true), @('cav08-bearboar-cold-smilodon-save-01', $false)) { if ((Test-KmcRetrainCold $row[0]) -ne $row[1]) { throw "FAIL the load $($row[0])" }; $passed++ }
Write-Output "SUMMARY PASS=$passed FAIL=0"
