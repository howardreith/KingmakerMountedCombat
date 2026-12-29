# Barding, Sprint 02: the list of suits in the inventory (docs/missions/barding/SPRINT-02-OWNERSHIP.md). Offline: the plan and its reader on made-up runs, and the
# orders with the installed game's own classes, given late and given wrong. Not a game run: that is the plan barding-fitting itself.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')

Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-fitting.json"))); Pass 'barding-fitting is accepted as written'
foreach ($bad in @(@('a cancelled exchange that is not a refusal', 'nobody asks', { param($s) $s.PSObject.Properties.Remove('refuse') }), @('another answer', 'nobody asks', { param($s) $s.answer = 'maybe' }),
    @('a question before a purchase', 'nobody asks', { param($s) $s.act = 'buy'; $s.PSObject.Properties.Remove('refuse') }))) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-fitting.json")); & $bad[2] (@($plan.steps | Where-Object { $_.id -ceq 'keep' })[0])
    $said = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $said = $_.Exception.Message }
    if ([string]$said -cnotlike "*$($bad[1])*") { throw "FAIL $($bad[0]): $said" }; Pass "refused: $($bad[0])"
}

function Page([string]$What, [string]$On, $Rows) {
    $rows = @($Rows); $suits = @($rows | Where-Object { $_ -clike '*Barding: *' }).Count
    return @{ what = $What; on = $On; shown = $(if ($rows.Count) { $On } else { $null }); lists = [int]($rows.Count -gt 0); buttons = $rows.Count; pictures = $suits; openers = 0; rows = $rows }
}
New-World; $w.training.Horse = @('None','Light','Medium')
$steps = @((Act 'stock-one' 'Horse' 'stock' $L), (Act 'stock-plate' 'Horse' 'stock' $B), (Act 'buy-leather' 'Horse' 'buy' $L), (Act 'buy-plate' 'Horse' 'buy' $B), (Act 'wear' 'Horse' 'wear' $L), (Act 'keep' 'Horse' 'wear' $B 'no'), (Act 'swap' 'Horse' 'wear' $B))
$look = Act 'pages' 'Horse' 'look' $L; $own = @('Barding', 'Breastplate Barding: worn, take off', 'Leather Barding: put on: AC -4, speed +15'); $again = 'Leather Barding: put on: AC -4, speed +15'
$first = @($own[0], $own[1]) + @(1..6 | ForEach-Object { $again }) + 'More suits (1/2)'
$look.result += @{ seen = @((Page 'rider0' 'Man' @()), (Page 'animal0' 'Horse' $own), (Page 'rider1' 'Man' @()), (Page 'animal1' 'Horse' $own), (Page 'long' 'Horse' $first), (Page 'turned' 'Horse' @('Barding', $again, $again, $again, 'More suits (2/2)')), (Page 'small' 'Horse' $first))
    tooltip = @('Breastplate Barding', 'Medium armor'); next = @{ reached = $true }; shots = Shots 'pages' 3 }
$steps += @($look, (Act 'young' 'Dog' 'wear' $L), (Act 'horse-still' 'Horse' 'look'), (Act 'young-off' 'Dog' 'off'), (Act 'off' 'Horse' 'off'))
$run0 = @{ steps = $steps }
function Seen([string]$What) { return @((Row 'pages').seen | Where-Object { $_.what -ceq $What })[0] }
Test-Plan 'barding-fitting' $run0 'a sound run' ''
Test-Plan 'barding-fitting' $run0 'a cancelled exchange that happened' 'the cancelled exchange' { $k = Row 'keep'; $k.after = Copy-Deep (Row 'swap').after; $k.sheet = Copy-Deep (Row 'swap').sheet }
Test-Plan 'barding-fitting' $run0 'a suit taken off before the answer' 'The question was' { (Row 'keep').heldWhileAsked = $false }
Test-Plan 'barding-fitting' $run0 'a question without the suit given up' 'The question was' { (Row 'swap').asked = @('Put Breastplate Barding on?') }
Test-Plan 'barding-fitting' $run0 'a promise the exchange does not keep' 'the promised speed' { (Row 'swap').asked = @((Row 'swap').asked | ForEach-Object { $_ -replace 'to 35', 'to 40' }) }
Test-Plan 'barding-fitting' $run0 'a row that promises too much' 'the announced armor class' { (Row 'swap').rows = @('Barding', 'Leather Barding: worn, take off', 'Breastplate Barding: put on: AC +6, speed -15') }
Test-Plan 'barding-fitting' $run0 'a row that cannot tell' 'cannot tell' { (Row 'swap').rows = @('Barding', 'Leather Barding: worn, take off', 'Breastplate Barding: put on: effect shown once worn') }
Test-Plan 'barding-fitting' $run0 'an answer nobody could click' 'The question was' { (Row 'swap').answer.reached = $false }
Test-Plan 'barding-fitting' $run0 'the old suit lost' 'suits' { (Row 'swap').after.suits = @((Row 'swap').after.suits | Where-Object { $_.worn }) }
Test-Plan 'barding-fitting' $run0 'a list on the rider''s page' 'has a list' { (Seen 'rider1').lists = 1 }
Test-Plan 'barding-fitting' $run0 'two lists after the window was opened again' 'has 2 lists' { (Seen 'animal1').lists = 2 }
Test-Plan 'barding-fitting' $run0 'a stale row' 'visit 1' { (Seen 'animal1').rows = @('Barding', 'Leather Barding: put on: AC +2', 'Breastplate Barding: put on: AC +6, speed -15') }
Test-Plan 'barding-fitting' $run0 'a row without its picture' 'pictures' { (Seen 'animal0').pictures = 1 }
Test-Plan 'barding-fitting' $run0 'an empty tooltip' 'The tooltip says' { (Row 'pages').tooltip = @() }
Test-Plan 'barding-fitting' $run0 'a page that does not turn' 'the second page' { (Seen 'turned').buttons = 9 }
Test-Plan 'barding-fitting' $run0 'a suit left over from the long list' 'suits' { (Row 'pages').after.suits = @((Row 'pages').after.suits) + @((Row 'pages').after.suits)[0] }
Test-Plan 'barding-fitting' $run0 'a small interface with fewer rows' 'the small interface' { (Seen 'small').rows = @('Barding') }
Test-Plan 'barding-fitting' $run0 'the young animal''s suit on the Horse as well' 'the Horse beside it' { (Row 'horse-still').after.ac += 2 }

# ---- beside a mod that uncovers the page
$beside = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-beside.json")); Assert-KmcCavalierPlanDocument $beside; Pass 'barding-beside is accepted as written'
(@($beside.steps | Where-Object { $_.id -ceq 'off' })[0]).by = 'drag'; $said = $null; try { Assert-KmcCavalierPlanDocument $beside } catch { $said = $_.Exception.Message }
if ([string]$said -cnotlike '*an unknown way*') { throw "FAIL a suit drawn off: $said" }; Pass 'refused: a suit drawn off'
New-World; $w.training.Horse = @('None','Light')
$run1 = @{ steps = @((Act 'stock' 'Horse' 'stock' $L), (Act 'buy' 'Horse' 'buy' $L), (Act 'ordinary' 'Horse' 'ordinary' $O), (Act 'bare' 'Horse' 'look'), (Act 'wear-ordinary' 'Horse' 'wear' $O '' 'slot'), (Act 'keep' 'Horse' 'wear' $L 'no' 'list'), (Act 'swap' 'Horse' 'wear' $L '' 'list'),
    (Act 'return' 'Horse' 'wear' $O '' 'slot'), (Act 'not-ours' 'Horse' 'off' '' '' 'list'), (Act 'ordinary-off' 'Horse' 'off' '' '' 'slot'), (Act 'drag' 'Horse' 'wear' $L '' 'drag'), (Act 'off' 'Horse' 'off' '' '' 'slot')) }
Test-Plan 'barding-beside' $run1 'a sound run' ''
Test-Plan 'barding-beside' $run1 'a slot that shows the old armor after an exchange' 'the game''s own slot' { (Row 'swap').slotShows = (Row 'wear-ordinary').slotShows }
Test-Plan 'barding-beside' $run1 'a list that stays over the page' 'open and close' { (Row 'swap').closed = $false }
Test-Plan 'barding-beside' $run1 'a cancelled exchange that happened' 'the cancelled exchange' { $k = Row 'keep'; $s = Copy-Deep (Row 'swap'); $k.after = $s.after; $k.sheet = $s.sheet; $k.slotShows = $s.slotShows }
Test-Plan 'barding-beside' $run1 'a question that does not name the armor' 'The question was' { (Row 'swap').asked = @('Put Leather Barding on Horse?') }
Test-Plan 'barding-beside' $run1 'the ordinary armor lost in the exchange' 'ordinary armor kept' { (Row 'return').before.pieces = 0 }
Test-Plan 'barding-beside' $run1 'ordinary armor the list takes off' 'the refusal' { $n = Row 'not-ours'; $n.after = Copy-Deep (Row 'ordinary-off').after; $n.sheet = Copy-Deep (Row 'ordinary-off').sheet; $n.slotShows = $null }
Test-Plan 'barding-beside' $run1 'a drawn suit that leaves its bonus' 'the bare Horse' { Truly (Row 'off') 'ac' 20 }
Test-Plan 'barding-beside' $run1 'a covered slot' 'could not be reached' { (Row 'wear-ordinary').place.reached = $false }

& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The orders failed.' }
Write-Output "Barding fitting: $($script:passed) checks passed."
