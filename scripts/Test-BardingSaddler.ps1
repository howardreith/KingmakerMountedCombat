# Barding, Sprint 04, saddler (docs/missions/barding/SPRINT-04-COMMERCE.md). Offline: what a plan may do on a journey, the reader of the capital survey on made-up runs, and
# that the seller who was looked for and not built is nowhere in the product. Not a game run: that is the plan barding-capital itself.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
function Plan-Of { return ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-capital.json")) }
function Refused([string]$What, [string]$Refusal, [scriptblock]$Change) {
    $plan = Plan-Of; & $Change; $said = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $said = $_.Exception.Message }
    if ([string]$said -cnotlike "*$Refusal*") { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }; Pass $What
}
function Without([string[]]$Ids) { $plan.steps = @($plan.steps | Where-Object { $Ids -cnotcontains $_.id }) }
Assert-KmcCavalierPlanDocument (Plan-Of); Pass 'barding-capital is accepted as written'
Refused 'a journey in the saddle' 'needs a party on foot' { Without 'foot' }
Refused 'a journey in the middle of turns' 'needs a party on foot' { $plan.steps = @($plan.steps | ForEach-Object { if ($_.id -ceq 'village') { [pscustomobject]@{ id = 'turns'; do = 'mode'; turnBased = $true } }; $_ }) }
Refused 'a plan that travels and saves' 'needs a party on foot' { $plan.steps += [pscustomobject]@{ id = 'saved'; do = 'save' } }
Refused 'a journey to anywhere' 'goes to no area' { @($plan.steps | Where-Object { $_.id -ceq 'village' })[0].preset = 'c394f1716ecdb2f418f725be32e99828' }
Refused 'a way home that leads elsewhere' 'goes to no area' { @($plan.steps | Where-Object { $_.id -ceq 'home' })[0].enter = 'c394f1716ecdb2f418f725be32e99828' }
Refused 'a journey nobody comes home from' "away from the plan's own area" { Without 'home' }
Refused 'an end in the capital' 'does not lead home' { Without 'home','back','mount-again','ridden','foot-again','off' }
Refused 'a square at home' 'looks at no square' { Without 'village' }
Refused 'a walk to somebody else' 'looks at no square' { @($plan.steps | Where-Object { $_.id -ceq 'village-smith' })[0].at = 'trader' }

# ---- the survey
New-World; $w.training.Horse = @('None','Light'); $at = @(1.0, 0.0, 1.0); $id = 'c49315fe499f0e5468af6f19242499a2'; $village = '0eed7a8820af0c549a7eee0a6bd1feb9'; $stone = '1544f37490679e4459c458199ed47240'
function Trip([string]$Id, [string]$From, [string]$To) { return @{ id = $Id; do = 'travel'; result = @{ injected = $true; from = $From; to = $To; area = $To; autoSave = 'None'; loads = 1; writes = 0; seconds = 20.0 } } }
function Person([string]$Name) { return @{ id = "u-$Name"; name = $Name; at = $at; conscious = $true; hostile = $false; dialog = $true; joined = $false; distance = 1.8 } }
function Square([string]$Id, [string]$Area, [bool]$Irlene) {
    return @{ id = $Id; do = 'square'; result = @{ injected = $true; square = @{ area = $Area; capital = $true; kingdom = $true; player = $at; group = @('man'); smith = @(, (Person 'Verdel')); trader = @(, (Person 'Hassuf')); irlene = @(if ($Irlene) { Person 'Irlene' })
        place = @(, $at); horses = @(, $at); smithTable = $true; tried = 30; spots = @(, @{ at = $at; irlene = 2.5; nearest = 2.0; horse = 6.0 }) } } }
}
function Walk([string]$Id) { return @{ id = $Id; do = 'square'; result = @{ injected = $true; start = $at; goal = $at; end = $at; result = 'Success'; left = 0.2; seconds = 12.0; shots = @(Shots $Id 1) } } }
$s = @((Act 'stock' 'Horse' 'stock' $L), (Act 'buy' 'Horse' 'buy' $L), (Act 'wear' 'Horse' 'wear' $L), (Act 'leaving' 'Horse' 'look'))
foreach ($stop in @(@('village', $id, $village), @('stone', $village, $stone))) { $n = $stop[0]; $s += @((Trip $n $stop[1] $stop[2]), (Square "$n-square" $stop[2] $false), (Walk "$n-spot"), (Walk "$n-smith"), (Square "$n-irlene" $stop[2] $true)) }
$s += @((Trip 'home' $stone $id), (Act 'back' 'Horse' 'look')); $w.riding = $true; $s += Act 'ridden' 'Horse' 'look'; $w.riding = $false; $s += Act 'off' 'Horse' 'off'; $sound = @{ steps = $s }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-capital' $sound $What $Refusal $Change }
Try-It 'a sound survey' ''
Try-It 'an arrival in the other square' 'village, the journey' { (Row 'village').area = $stone }
Try-It 'a journey that saved' 'saves and loads' { (Row 'stone').writes = 1 }
Try-It 'a square without its smith' 'village, smiths' { (Row 'village-square').square.smith = @() }
Try-It 'a smith who does not talk' 'not to be spoken to' { @((Row 'stone-square').square.smith)[0].dialog = $false }
Try-It 'a smith with other goods' 'his own table' { (Row 'stone-square').square.smithTable = $false }
Try-It 'a smith nobody gets to' 'm short' { (Row 'village-smith').left = 4.0 }
Try-It 'a walk that ended out of earshot' 'm from the smith' { @((Row 'stone-irlene').square.smith)[0].distance = 2.6 }
Try-It 'another smith at the end of the walk' 'the smith after the walk' { @((Row 'village-irlene').square.smith)[0].id = 'somebody' }
Try-It 'a walk that broke off' 'the walk to him' { (Row 'village-smith').result = 'Interrupt' }
Try-It 'no room near Irlene' 'no free place' { (Row 'village-square').square.spots = @() }
Try-It 'a place on top of a horse' 'm from somebody' { @((Row 'stone-irlene').square.spots)[0].nearest = 0.4 }
Try-It 'Irlene before her shop' 'before her shop' { (Row 'stone-square').square.irlene = @(, (Copy-Deep (Person 'Irlene'))) }
Try-It 'Irlene who never came' 'stone, Irlene' { (Row 'stone-irlene').square.irlene = @() }
Try-It 'a suit lost on the journey' 'its suit at home' { (Row 'back').after.worn = $null }
Try-It 'the rider''s own armor lost on the journey' 'home' { $a = (Row 'back').after; $a.armors = @($a.armors | Where-Object { [string]$_.on -cne 'Man' }) }

# ---- the seller who was not built. The capital's own smith sells the suits (supply): no person, talk or spawner of the mod's own may stand in the ordinary game, nor be in a save.
$product = @(Get-ChildItem (Join-Path $PSScriptRoot '../src/KingmakerMountedCombat') -Recurse -Filter '*.cs' | Where-Object { $_.FullName -cnotmatch '[\\/](Diagnostics|obj|bin)[\\/]' })
$sellers = 'UnitSpawner|ForceSpawn|SpawnUnit|BlueprintDialog|BlueprintCue|BlueprintAnswer|StartTrade|AddSharedVendor|AddVendorItems'
if ($product.Count -lt 50) { throw 'The product was not found.' }; foreach ($file in $product) { if ([IO.File]::ReadAllText($file.FullName) -cmatch $sellers) { throw "$($file.Name) has a seller of its own: $($Matches[0])." } }
Pass "no seller of the mod's own in $($product.Count) files of the product"
$steps = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.BardingTravel.cs'))
if (@([regex]::Matches($steps, 'fixtureAdmission\.Depart\(')).Count -ne 1 -or $steps.IndexOf('fixtureAdmission.Depart(') -gt $steps.IndexOf('SetupState()')) { throw 'A journey changes the campaign before the run is admitted to it.' }; Pass 'no journey outside an admitted plan run'
"Barding saddler: $($script:passed) checks passed."
