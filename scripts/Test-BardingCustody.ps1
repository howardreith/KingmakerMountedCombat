# Barding, Sprint 02, custody (docs/missions/barding/SPRINT-02-OWNERSHIP.md). Offline: what releases a companion and what does not, with the installed game's own
# classes, and the reader of the custody plan on made-up runs. Not a game run: that is the plan itself.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
function Plan-Of { return ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-custody.json")) }
Assert-KmcCavalierPlanDocument (Plan-Of); Pass 'barding-custody is accepted as written'
foreach ($bad in @(@('a ridden companion', 'companion on foot', 'ridden-horse', { param($s) $s.act = 'shape' }), @('a marked sale', 'picks no suit', 'levelled', { param($s) $s | Add-Member marked $true }), @('a retraining of nobody', 'companion on foot', 'cancel', { param($s) $s.unit = 'rider' }))) {
    $plan = Plan-Of; & $bad[3] (@($plan.steps | Where-Object { $_.id -ceq $bad[2] })[0]); $said = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $said = $_.Exception.Message }
    if ([string]$said -cnotlike "*$($bad[1])*") { throw "FAIL $($bad[0]): $said" }; Pass "refused: $($bad[0])"
}

# ---- a sound run
New-World; $w.training.Horse = @('Light'); $w.training.Dog = @('Light'); $w.units.Second = @(17, 11, 15, 50, 0, 2, -3, 0); $w.training.Second = @('Light'); $w.units.Third = $w.units.Bear; $w.training.Third = @('Light')
# The mark counts as armor too.
function Seen([string]$Unit) { $l = Look $Unit $L; if ($null -ne $l.worn -and @($l.worn.marks).Count) { $l.armor = @($l.armor) + 1; $l.ac++; $l.flatFooted++ }; return $l }
function Again($Row, [string]$Unit) { $Row.result.after = Seen $Unit; if ($Row.result.ContainsKey('sheet')) { $Row.result.sheet.ac = "$($Row.result.after.ac)" }; return $Row }
function Life([string]$Id, [string]$Unit, [string]$Act, $During) { return @{ id = $Id; do = 'barding'; result = @{ injected = $true; act = $Act; before = Seen $Unit; after = Seen $Unit; during = $During } } }
$s = @(1..3 | ForEach-Object { Act "stock-$_" 'Horse' 'stock' $L }); $s += Act 'buy-1' 'Horse' 'buy' $L; $w.suits[0].marks = @('Plus1'); $s += @{ id = 'mark'; do = 'barding'; result = @{ thing = $w.suits[0].id } }
$s += @((Act 'buy-2' 'Horse' 'buy' $L), (Act 'buy-3' 'Horse' 'buy' $L)); $s += Again (Act 'wear-horse' 'Horse' 'wear' $L) 'Horse'; $s += Act 'wear-dog' 'Dog' 'wear' $L
$levelled = Life 'levelled' 'Horse' 'look' $null; $levelled.result.after.level = 2; $s += $levelled
$s += Life 'cancel' 'Horse' 'cancel' @{ opened = 'Respec'; open = Seen 'Horse' }
$s += Life 'away' 'Horse' 'away' @{ reserved = $true; detached = $true; reserve = Seen 'Horse'; rejoined = Seen 'Horse'; detachment = Seen 'Horse' }
$wolf = Seen 'Horse'; $wolf.slot.polymorphed = $true; $wolf.armor = @(); $wolf.ac -= 3; $s += Life 'shape' 'Horse' 'shape' @{ on = $wolf; refusal = 'not in another shape' }
$big = Seen 'Horse'; $big.size = 'Huge'; $s += Life 'grow' 'Horse' 'grow' @{ on = $big }
foreach ($who in @(@('horse','Horse'),@('dog','Dog'))) { $dead = Seen $who[1]; $dead.dead = $true; $s += Life "raise-$($who[0])" $who[1] 'raise' @{ dead = $dead }; $ride = Life "ridden-$($who[0])" $who[1] 'look' $null; $ride.result.after.mounted = $true; $s += $ride }
$s += Life 'before-loss' 'Horse' 'look' $null; $w.suits[0].on = $null; $w.returned = 1; $s += @((Life 'lost' 'Man' 'look' $null), (Life 'dog-still' 'Dog' 'look' $null)); $s += Again (Act 'wear-new' 'Second' 'wear' $L) 'Second'
$w.suits[0].on = $null; $w.returned = 2; $s += Life 'replaced' 'Third' 'look' $null
$sound = @{ steps = $s }
function Suit([string]$Step, [int]$Index) { return @((Row $Step).after.suits)[$Index] }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-custody' $sound $What $Refusal $Change }
Try-It 'a sound run' ''
Try-It 'a suit without its mark' 'its mark' { (Suit 'lost' 0).marks = @() }
Try-It 'a suit that a level takes off' 'the wearer' { (Suit 'levelled' 0).on = $null }
Try-It 'a retraining given up that takes the suit off' 'wearer' { (Suit 'cancel' 0).on = $null }
Try-It 'a window that never opened' 'the opened window' { (Row 'cancel').during.opened = 'LevelUp' }
Try-It 'a suit lost in the reserve' 'suits' { (Row 'away').during.reserve.suits = @((Row 'away').during.reserve.suits[1..2]) }
Try-It 'a pair that was never detached' 'not away' { (Row 'away').during.detached = $false }
Try-It 'a bonus that stays in another shape' 'in the other shape' { (Row 'shape').during.on.armor = @(2, 1) }
Try-It 'a bonus doubled after another shape' 'own shape' { (Row 'shape').after.ac += 3 }
Try-It 'a Horse that kept its shape' 'no other shape' { (Row 'shape').during.on.slot.polymorphed = $false }
Try-It 'a Horse that did not grow' 'did not grow' { (Row 'grow').during.on.size = 'Large' }
Try-It 'a dead Horse without its suit' 'wearers' { @((Row 'raise-horse').during.dead.suits)[0].on = $null }
Try-It 'a raised dog with a doubled bonus' 'raised' { (Row 'raise-dog').after.ac += 2 }
Try-It 'a raised dog nobody rides' 'raised and ridden' { (Row 'ridden-dog').after.mounted = $false }
Try-It 'the loss as the game alone makes it' 'The marked suit is' { $x = Suit 'lost' 0; $x.worn = $true; $x.on = 'Horse' }
Try-It 'a plain suit in place of the marked one' 'the marked suit' { (Suit 'lost' 0).id = 9 }
Try-It 'a fourth suit' 'suits' { (Row 'lost').after.suits = @((Row 'lost').after.suits) + (Copy-Deep (Suit 'lost' 1)) }
Try-It 'the dog''s suit taken as well' 'still worn' { foreach ($x in (Row 'lost').after.suits) { $x.worn = $false; $x.on = $null } }
Try-It 'a suit brought back twice' 'brought back' { (Row 'lost').after.returned = 2 }
Try-It 'the old Horse again' 'No new Horse' { (Row 'wear-new').after.unit = 'Horse' }
Try-It 'a replaced Horse that keeps the suit' 'not back' { $x = Suit 'replaced' 0; $x.worn = $true; $x.on = 'Second' }

# ---- what releases a companion, with the game's own classes
& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The custody rules failed.' }
Write-Output "Barding custody: $($script:passed) checks passed."
