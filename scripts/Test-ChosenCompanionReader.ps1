# The reader of a Cavalier's chosen animal (scripts/runtime/Assert-ChosenCompanion.ps1) against small SYNTHETIC records: a right one passes and each single
# fault is refused for its own reason. The animals' identities are held to the product's registered ones. Offline; no evidence about the game.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot; $script:pass = 0; $script:fail = 0
function Check([bool]$Ok, [string]$Name) { if ($Ok) { $script:pass++; Write-Output "    PASS $Name" } else { $script:fail++; Write-Output "    FAIL $Name" } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')
. (Join-Path $PSScriptRoot 'runtime/Assert-ChosenCompanion.ps1')

# Eleven, each once, and each the feature and the unit the product registers under that name.
$ids = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Domain/CavalierBlueprintIds.cs')); $mounts = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Domain/CavalierMounts.cs'))
$stock = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Domain/StockCompanionMounts.cs'))
Check ($script:KmcPlanMounts.Count -eq 11 -and @($script:KmcPlanMounts.Values | ForEach-Object { $_[0]; $_[1] } | Sort-Object -Unique).Count -eq 22) 'eleven animals, no identity twice'
foreach ($name in $script:KmcPlanMounts.Keys) {
    $line = [regex]::Match($ids, '"Bond\.' + $name + '"[^\r\n]*?"([0-9a-f]{32})"'); Check ($line.Success -and $line.Groups[1].Value -ceq $script:KmcPlanMounts[$name][0]) "$name is granted by the registered feature"
    if ($name -cin 'Horse','RidingDog') { continue }
    $row = [regex]::Match($mounts, 'new CavalierMount\("' + $name + '", "[^"]+", "an?", "[0-9a-f]{32}", (?:"([0-9a-f]{32})"|StockCompanionMounts\.(\w+))'); $unit = $row.Groups[1].Value
    if ($row.Groups[2].Success) { $unit = [regex]::Match($stock, '\b' + $row.Groups[2].Value + '\s*=\s*"([0-9a-f]{32})"').Groups[1].Value }
    Check ($unit -ceq $script:KmcPlanMounts[$name][1]) "$name is the registered pet unit"
}

$Request = [pscustomobject]@{ runId = 'cav08-plan-chosen-paw-01' }
$names = @($script:KmcPlanMounts.Keys | ForEach-Object { "CavalierMount$_" })
function Offer { @($script:KmcPlanMounts.Keys | ForEach-Object { [ordered]@{ feature = $script:KmcPlanMounts[$_][0]; name = "CavalierMount$_" } }) }
function Try-Row([string]$Order, [string]$Mount) { [ordered]@{ order = $Order; mount = $Mount; offered = @(Offer); preview = [ordered]@{ orders = @($Order); bonds = @($Mount); complete = $true } } }
$good = ConvertTo-Json -Depth 12 -InputObject ([ordered]@{
    plan = [ordered]@{ actors = [ordered]@{ rider = [ordered]@{ level = 7; order = 'Paw'; mount = 'Wolf'; tries = @([ordered]@{ order = 'Sword'; mount = 'Elk' }) } } }
    units = [ordered]@{ riderMount = [ordered]@{ id = 'pet' } }
    actors = [ordered]@{ rider = [ordered]@{ granted = [ordered]@{ feature = '0c3c515e4886f2d570d2586595f5e702'; blueprint = 'eab864d9ca3415644a792792fd81bf87'; id = 'pet'; rank = 7; upgradeAt = 7; upgraded = $true }
        levels = @([ordered]@{ choices = @('CavalierOrderSelection=CavalierOrderPawProgression','CavalierPawMountSelection=CavalierMountWolf'); CavalierPawMountSelectionOffered = $names
            CavalierPawMountSelectionIllegalAttempts = @([ordered]@{ name = 'CavalierMountContinue'; accepted = $false }, [ordered]@{ name = 'CavalierMountContinueRidingDog'; accepted = $false }); tries = @((Try-Row 'Sword' 'Elk'), (Try-Row 'Paw' 'Wolf')) }) } }
    steps = @([ordered]@{ id = 'refused'; result = [ordered]@{ riderSize = 'Medium'; mountSize = 'Medium'; inCombat = $true; reason = 'The mount must be at least one size category larger than the rider.' } })
})
function Judge([scriptblock]$Edit) { $run = ConvertFrom-Json -InputObject $good; if ($Edit) { $null = & $Edit $run }; return Reason { Assert-ChosenHire $run 'rider'; Assert-ChosenTries $run 'rider'; Assert-ChosenRefusal $run 'refused' 'Medium' 'Medium' $true } }
Check ($null -eq (Judge $null)) "a right record passes$(' ' + (Judge $null))"
foreach ($case in @(
    @('a list without the Monitor Lizard','*missing ''MonitorLizard''*',{ param($r) $l = $r.actors.rider.levels[0]; $l.CavalierPawMountSelectionOffered = @($l.CavalierPawMountSelectionOffered | Select-Object -First 10) }),
    @('a twelfth animal','*offers 12 animals*',{ param($r) $r.actors.rider.levels[0].CavalierPawMountSelectionOffered += 'AnimalCompanionFeatureCentipede' }),
    @('one animal twice','*offers 12 animals*',{ param($r) $r.actors.rider.levels[0].CavalierPawMountSelectionOffered += 'CavalierMountWolf' }),
    @('another animal taken','*rider chose*',{ param($r) $r.actors.rider.levels[0].choices[1] = 'CavalierPawMountSelection=CavalierMountHorse' }),
    @('a Horse in the place of the Wolf','*not the Wolf*',{ param($r) $r.actors.rider.granted.blueprint = '4016c7db400ab721ff125aef9e65e202' }),
    @('the Druid''s feature as the source','*not the Wolf*',{ param($r) $r.actors.rider.granted.feature = '67a9dc42b15d0954ca4689b13e8dedea' }),
    @('two sources or none','*exactly one companion*',{ param($r) $r.actors.rider.granted = $null }), @('a rank too many','*rank 8*',{ param($r) $r.actors.rider.granted.rank = 8 }),
    @('a growth set for another rank','*the Wolf grows at 7*',{ param($r) $r.actors.rider.granted.upgradeAt = 4 }), @('a growth set for a later rank','*the Wolf grows at 7*',{ param($r) $r.actors.rider.granted.upgradeAt = 9 }),
    @('a growth rank that is no number','*the Wolf grows at 7*',{ param($r) $r.actors.rider.granted.upgradeAt = $true }), @('a rank that is a list','*not pet at 7*',{ param($r) $r.actors.rider.granted.rank = @(7) }),
    @('no growth at its rank','*shows the growth*',{ param($r) $r.actors.rider.granted.upgraded = $false }), @('another pet','*has companion other*',{ param($r) $r.actors.rider.granted.id = 'other' }),
    @('Continue without a companion','*does not have*',{ param($r) $r.actors.rider.levels[0].CavalierPawMountSelectionIllegalAttempts[0].accepted = $true }),
    @('a try that kept the other order','*previews the orders*',{ param($r) $r.actors.rider.levels[0].tries[1].preview.orders = @('Paw','Sword') }),
    @('a try that kept the other animal','*previews the orders*',{ param($r) $r.actors.rider.levels[0].tries[1].preview.bonds = @('Elk','Wolf') }),
    @('a missing try','*tried 1 builds*',{ param($r) $r.actors.rider.levels[0].tries = @($r.actors.rider.levels[0].tries[1]) }),
    @('an offered name with another feature','*by another feature*',{ param($r) $r.actors.rider.levels[0].tries[0].offered[4].feature = 'b9cfcda10883b8e6a33f85f7ba829127' }),
    @('a refusal for another reason','*refused with*',{ param($r) $r.steps[0].result.reason = 'He is busy.' }), @('a refusal outside the fight','*in a fight*',{ param($r) $r.steps[0].result.inCombat = $false }))) {
    $why = Judge $case[2]; Check ($null -ne $why -and $why -clike $case[1]) "refused: $($case[0])$(if ($why -cnotlike $case[1]) { ' - said: ' + $why })"
}
# The growth ranks, written apart from the product: alone, and beside Call of the Wild.
foreach ($side in @('cav08','Boar',7), @('cav07','Boar',4), @('cav08','Dog',7), @('cav07','Dog',4), @('cav08','Leopard',4), @('cav07','Leopard',4), @('cav07','Elk',7), @('cav08','Horse',4), @('cav08','RidingDog',4)) {
    $Request.runId = $side[0] + '-plan-x-01'; Check ((Get-ChosenGrowth $side[1]) -eq $side[2]) "$($side[0]): the $($side[1]) grows at $($side[2])"
}
# A companion continued by a first level of Cavalier, in both installations.
function Taken([int]$Level) { [ordered]@{ committed = $true; before = [ordered]@{ id = 'pet'; master = 'ranger'; characterLevel = $Level }; after = [ordered]@{ id = 'pet'; master = 'ranger'; characterLevel = $Level + 1 } } }
function Owned { [ordered]@{ owner = 'ranger'; petId = 'pet'; spawnedId = 'pet'; masterId = 'ranger'; master = 'ranger'; sources = 1; active = $true; ofOwner = @('pet'); ofKind = @('pet') } }
$kept = ConvertTo-Json -Depth 6 -InputObject ([ordered]@{ petLevels = @((Taken 1), (Taken 2)); granted = [ordered]@{ feature = 'wolf'; blueprint = $script:KmcPlanMounts['Wolf'][1]; id = 'pet'; rank = 2; level = 3; ownership = (Owned) }
    companionBefore = [ordered]@{ feature = 'wolf'; blueprint = $script:KmcPlanMounts['Wolf'][1]; id = 'pet'; rank = 1; level = 2; ownership = (Owned) }; companionAfter = [ordered]@{ feature = 'wolf'; blueprint = $script:KmcPlanMounts['Wolf'][1]; id = 'pet'; rank = 2; level = 3; ownership = (Owned) } })
foreach ($case in @(
    @('cav07','two levels taken by the player',$null,{ param($s) }), @('cav08','levels the game gave',$null,{ param($s) $s.petLevels = @() }),
    @('cav07','levels nobody took','*took 0 levels*',{ param($s) $s.petLevels = @() }), @('cav08','levels the player had to take alone','*took 2 levels*',{ param($s) }),
    @('cav07','a level that was not committed','*levels of the companion*',{ param($s) $s.petLevels[1].committed = $false }),
    @('cav07','a companion that stays at its level','*not 2 and 3*',{ param($s) $s.companionAfter.level = 2 }), @('cav07','the first level of run 52416805343','*not 1 and 2*',{ param($s) $s.companionBefore.level = 1; $s.companionAfter.level = 1 }),
    @('cav07','a rank that does not rise','*not 2 and 3*',{ param($s) $s.companionAfter.rank = 1 }), @('cav07','another animal','*another one*',{ param($s) $s.companionAfter.id = 'other' }),
    @('cav07','another source','*another one*',{ param($s) $s.companionAfter.feature = 'cavalier' }), @('cav07','two sources','*this one source*',{ param($s) $s.granted = $null }),
    @('cav07','another animal at the end','*another id*',{ param($s) $s.granted.id = 'other' }), @('cav07','a level of another animal','*another companion*',{ param($s) $s.petLevels[1].after.id = 'other' }),
    @('cav07','a record without its ownership','*does not show who has*',{ param($s) $s.companionBefore.PSObject.Properties.Remove('ownership') }),
    @('cav07','another master stored before','*before Continue the companion''s stored master is*',{ param($s) $s.companionBefore.ownership.masterId = 'druid' }), @('cav07','another master stored after','*after Continue the companion''s stored master is*',{ param($s) $s.companionAfter.ownership.masterId = 'druid' }),
    @('cav07','a master the game does not find','*companion''s master is*',{ param($s) $s.companionAfter.ownership.master = $null }), @('cav07','a master that is another unit','*companion''s master is*',{ param($s) $s.companionAfter.ownership.master = 'druid' }),
    @('cav07','no spawned animal in the source','*its source spawned is*',{ param($s) $s.companionAfter.ownership.spawnedId = $null }), @('cav07','another spawned animal in the source','*its source spawned is*',{ param($s) $s.companionBefore.ownership.spawnedId = 'other' }),
    @('cav07','a link of the owner to another animal','*owner''s stored companion is*',{ param($s) $s.companionAfter.ownership.petId = 'other' }), @('cav07','another owner','*the owner is*',{ param($s) $s.companionAfter.ownership.owner = 'druid' }),
    @('cav07','a second Wolf of the owner','*2 animals (ofOwner)*',{ param($s) $s.companionAfter.ownership.ofOwner = @('pet','twin') }), @('cav07','a second Wolf with the same blueprint','*2 animals (ofKind)*',{ param($s) $s.companionAfter.ownership.ofKind = @('pet','twin') }),
    @('cav07','no living animal','*0 animals (ofKind)*',{ param($s) $s.companionAfter.ownership.ofKind = @() }), @('cav07','a second source','*2 sources*',{ param($s) $s.companionAfter.ownership.sources = 2 }),
    @('cav07','a source that is off','*not active*',{ param($s) $s.companionBefore.ownership.active = $false }), @('cav07','another pair at the end','*at the end the companion''s stored master*',{ param($s) $s.granted.ownership.masterId = 'druid' }),
    @('cav07','a level of another owner''s animal','*another companion*',{ param($s) $s.petLevels[0].before.master = 'druid' }), @('cav07','the same level twice','*not from 2 to 3*',{ param($s) $s.petLevels[1] = $s.petLevels[0] }))) {
    $Request.runId = $case[0] + '-plan-chosen-continue-01'; $seen = ConvertFrom-Json -InputObject $kept; $null = & $case[3] $seen; $why = Reason { Assert-ChosenContinued $seen 'Wolf' 'wolf' 'pet' 'ranger' }
    Check ($(if ($null -eq $case[2]) { $null -eq $why } else { $why -clike $case[2] })) "$($case[0]) continued, $($case[1])$(if ($why) { ': ' + $why })"
}
# What an ordinary attack from the saddle cost, in real time and in turns.
$ride = [ordered]@{ n = 10; f = 5; t = 100.0; step = 'hit'; k = 'command'; unit = 'rider'; phase = 'start'; command = 41; type = 'MountedPairAttackCommand'; action = 'Standard'; to = 'foe'; free = $false; result = 'None' }
function Act([int]$N, [double]$T, $Paid) { $e = [ordered]@{}; foreach ($k in $ride.Keys) { $e[$k] = $ride[$k] }; $e.n = $N; $e.t = $T; $e.phase = 'act'; $e.attackAge = 0.8; $e.paid = $Paid; return $e }
function Swing([int]$N, [int]$Number, [double]$T) { [ordered]@{ n = $N; f = 5; t = $T; step = 'hit'; k = 'attack'; by = 'rider'; to = 'foe'; charge = $false; opportunity = $false; full = $true; number = $Number; count = 2; order = 41; standing = [ordered]@{ rider = @(0.0,0.0,$(if ($Number) { 4.0 } else { 0.0 }),0.0,0.0,1); riderMount = @(0.0,0.0,0.0,0.0,0.0,1) } } }
function Spent($Rider) { @([ordered]@{ unit = 'rider'; actions = $Rider }, [ordered]@{ unit = 'riderMount'; actions = @(0.0,0.0,0.0,1) }) }
$fight = [ordered]@{ events = @($ride, (Swing 11 0 101.8), (Act 12 101.8 @(5.2,0.0,0.0))); steps = @([ordered]@{ id = 'hit'; before = @(Spent @(0.0,0.0,0.0,1)); after = @(Spent @(5.2,0.0,0.0,1)); done = [ordered]@{ t = 101.8 }; result = [ordered]@{ order = 41; acted = $true } }) }
$fight = ConvertTo-Json -Depth 8 -InputObject $fight
$turns = { param($r) foreach ($e in $r.events) { if ($e.k -ceq 'command') { $e | Add-Member turn @(1,'rider',0.0) } }; $r.events[1].full = $false; $r.events[2].paid = @(6.0,0.0,0.0); $r.steps[0].after[0].actions = @(6.0,0.0,0.0,1) }
$whole = { param($r) & $turns $r; $r.events[1].full = $true; $r.events[2].paid = @(6.0,3.0,0.0); $r.steps[0].after[0].actions = @(6.0,3.0,0.0,1) }
$second = { param($r, $Paid) $more = ConvertFrom-Json -InputObject (ConvertTo-Json -Depth 6 -InputObject @((Swing 13 1 103.0), (Act 14 103.0 $Paid))); $r.events = @($r.events) + @($more); $r.steps[0].done.t = 103.0; $r.steps[0].after[0].actions = @(4.0,0.0,0.0,1) }
$other = { param($r, $Edit) $e = ConvertFrom-Json -InputObject (ConvertTo-Json -Depth 6 -InputObject $r.events[2]); $e.n = 20; $e.command = 44; $null = & $Edit $e; $r.events = @($r.events) + $e }
foreach ($case in @(
    @('one standard action',$null,{ }), @('one standard action in turns',$null,$turns), @('two swings of one action',$null,{ param($r) & $second $r @(4.0,0.0,0.0) }),
    @('a full attack in turns, which costs the move action too',$null,$whole), @('a move action of a full attack in real time','*also paid a move*',{ param($r) $r.events[2].paid = @(5.2,3.0,0.0) }),
    @('a move action for a single attack in turns','*also paid a move*',{ param($r) & $turns $r; $r.events[2].paid = @(6.0,3.0,0.0) }), @('a move action left at the end','*another action spent*',{ param($r) $r.steps[0].after[0].actions = @(5.2,3.0,0.0,1) }),
    @('a move action of a full attack given back','*got a move or a swift action back*',{ param($r) & $whole $r; $r.steps[0].after[0].actions = @(6.0,0.0,0.0,1) }), @('a move action given back at the second swing','*got an action back at swing 1*',{ param($r) & $second $r @(6.0,0.0,0.0); & $whole $r; $r.events[3].standing.rider[2] = 6.0 }),
    @('two swings of a full attack in turns',$null,{ param($r) & $second $r @(6.0,3.0,0.0); & $whole $r; $r.events[3].standing.rider = @(0.0,0.0,6.0,3.0,0.0,1) }), @('a move action gone at the second swing and charged again by its act','*got an action back at swing 1*',{ param($r) & $second $r @(6.0,3.0,0.0); & $whole $r; $r.events[3].standing.rider = @(0.0,0.0,6.0,0.0,0.0,1) }),
    @('a little more at the second swing in turns','*paid again at swing 1*',{ param($r) & $second $r @(6.2,3.0,0.0); & $whole $r; $r.events[3].standing.rider = @(0.0,0.0,6.0,3.0,0.0,1) }), @('a move action seen at a swing and gone at its act','*got an action back at swing 1*',{ param($r) & $second $r @(6.0,0.0,0.0); & $turns $r; $r.events[1].full = $true; $r.events[3].standing.rider = @(0.0,0.0,6.0,3.0,0.0,1) }),
    @('a little of the standard action given back in turns','*left its rider*',{ param($r) & $turns $r; $r.steps[0].after[0].actions = @(5.8,0.0,0.0,1) }),
    @('two move actions of a full attack in turns','*also paid a move*',{ param($r) & $whole $r; $r.events[2].paid = @(6.0,6.0,0.0) }), @('a standard action paid before the first swing','*spent as swing 0 fell*',{ param($r) $r.events[1].standing.rider = @(0.0,0.0,5.2,0.0,0.0,1) }),
    @('a move action paid before the first swing','*also paid a move*',{ param($r) $r.events[1].standing.rider = @(0.0,0.0,0.0,3.0,0.0,1) }), @('a standard action paid again before the second swing','*spent as swing 1 fell*',{ param($r) & $second $r @(4.0,0.0,0.0); $r.events[3].standing.rider = @(0.0,0.0,6.0,0.0,0.0,1) }),
    @('a swift action at the second swing','*also paid a swift*',{ param($r) & $second $r @(4.0,0.0,6.0) }), @('a swift action left at the end','*another action spent*',{ param($r) $r.steps[0].after[0].actions = @(5.2,0.0,6.0,1) }), @('a swing without his actions','*does not show its rider''s actions at swing*',{ param($r) $r.events[1].PSObject.Properties.Remove('standing') }),
    @('the mount''s own attack beside it',$null,{ param($r) & $other $r { param($e) $e.unit = 'riderMount'; $e.type = 'UnitAttack' } }), @('a strike of opportunity beside it',$null,{ param($r) & $other $r { param($e) $e.type = 'UnitAttackOfOpportunity'; $e.free = $true; $e.paid = @(0.0,0.0,0.0) } }),
    @('a free attack','*free attack*',{ param($r) $r.events[2].free = $true }), @('a free start','*free attack*',{ param($r) $r.events[0].free = $true }), @('a swift action','*another kind of action*',{ param($r) $r.events[2].action = 'Swift' }),
    @('no payment','*does not show what it paid*',{ param($r) $r.events[2].PSObject.Properties.Remove('paid') }), @('a payment of zero','*not one standard action*',{ param($r) $r.events[2].paid = @(0.0,0.0,0.0) }), @('a payment of zero in turns','*not one standard action*',{ param($r) & $turns $r; $r.events[2].paid = @(0.0,0.0,0.0) }),
    @('half a payment in turns','*not one standard action*',{ param($r) & $turns $r; $r.events[2].paid = @(3.0,0.0,0.0) }), @('a payment without its attack age','*not one standard action*',{ param($r) $r.events[2].PSObject.Properties.Remove('attackAge') }), @('two standard actions at once','*not one standard action*',{ param($r) $r.events[2].paid = @(11.2,0.0,0.0) }),
    @('a swift action besides','*also paid a swift*',{ param($r) $r.events[2].paid = @(5.2,0.0,6.0) }), @('a second charge at the second swing','*paid again at swing 1*',{ param($r) & $second $r @(5.2,0.0,0.0) }), @('a second charge after the swing','*left its rider*',{ param($r) $r.steps[0].after[0].actions = @(11.2,0.0,0.0,1) }),
    @('an action given back','*left its rider*',{ param($r) $r.steps[0].after[0].actions = @(0.0,0.0,0.0,1) }), @('an action spent before','*already spent*',{ param($r) $r.steps[0].before[0].actions = @(3.0,0.0,0.0,1) }), @('a second order of his','*another order*',{ param($r) & $other $r { param($e) } }),
    @('another order in the result','*began its order 0 times*',{ param($r) $r.steps[0].result.order = 40 }), @('no order in the result','*no order that struck*',{ param($r) $r.steps[0].result.order = $null }), @('two starts','*began its order 2 times*',{ param($r) $r.events = @($r.events) + $r.events[0] }),
    @('a swing of another order','*not this order''s own*',{ param($r) $r.events[1].order = 40 }), @('a swing at another target','*not this order''s own*',{ param($r) $r.events[1].to = 'other' }), @('another actor''s swing','*1 acts for 0 swings*',{ param($r) $r.events[1].by = 'riderMount' }),
    @('an order on another target','*on other*',{ param($r) $r.events[2].to = 'other' }), @('an ordinary command in the place of the pair''s','*is a UnitAttack*',{ param($r) $r.events[2].type = 'UnitAttack' }), @('a charge','*not this order''s own*',{ param($r) $r.events[1].charge = $true }))) {
    $seen = ConvertFrom-Json -InputObject $fight; $null = & $case[2] $seen; $why = Reason { Assert-ChosenPaidAttack $seen 'hit' 'rider' 'foe' }
    Check ($(if ($null -eq $case[1]) { $null -eq $why } else { $why -clike $case[1] })) "the rider's attack, $($case[0])$(if ($why) { ': ' + $why })"
}
# A look while an animal that has just grown is still drawn growing.
$look = { param([double]$Scale) [ordered]@{ companion = [ordered]@{ id = 'pet'; size = 'Large'; originalSize = 'Medium'; viewScale = [ordered]@{ x = $Scale; y = $Scale; z = $Scale }; saddle = [ordered]@{ key = 'bear'; size = 0.594 * $Scale; drawn = [ordered]@{ length = 0.4787 * $Scale; width = 0.5586 * $Scale; seatHeight = 0.1778 * $Scale; coat = -0.02 * $Scale; blanket = -0.0475 * $Scale; mountScale = $Scale } } } } }
$grownUp = ConvertTo-Json -Depth 8 -InputObject (& $look 1.5152); $growing = ConvertTo-Json -Depth 8 -InputObject (& $look 1.384)
foreach ($case in @(
    @('a saddle that grows with its animal',$null,{ }), @('an animal fully grown',$null,{ param($a) $a.companion = (ConvertFrom-Json $grownUp).companion }),
    @('a saddle that stays small','*drawn saddle does not grow*',{ param($a) $a.companion.saddle.drawn.length = 0.60 }), @('a saddle of full length already','*drawn saddle does not grow*',{ param($a) $a.companion.saddle.drawn.length = 0.7254 }),
    @('a seat that stands too high','*seat''s height does not grow*',{ param($a) $a.companion.saddle.drawn.seatHeight = 0.260 }), @('a saddle too wide','*width does not grow*',{ param($a) $a.companion.saddle.drawn.width = 0.8464 }), @('a blanket out of place','*place of the blanket*',{ param($a) $a.companion.saddle.drawn.blanket = 0.0658 }),
    @('a coat that was not measured','*does not show the drawn saddle''s coat*',{ param($a) $a.companion.saddle.drawn.coat = $null }), @('another saddle size','*saddle size does not grow*',{ param($a) $a.companion.saddle.size = 0.9 }), @('another saddle','*another saddle*',{ param($a) $a.companion.saddle.key = 'wolf' }), @('another animal','*without a growth*',{ param($a) $a.companion.id = 'other' }),
    @('an animal that shrinks','*at scale 1.6*',{ param($a) $a.companion.viewScale.y = 1.6 }), @('an animal of another size','*without a growth*',{ param($a) $a.companion.size = 'Medium' }), @('an animal drawn out of shape','*width of the animal does not grow*',{ param($a) $a.companion.viewScale.x = 1.5152 }))) {
    $a = ConvertFrom-Json $growing; $null = & $case[2] $a; $row = $null; $why = Reason { $script:made = Get-ChosenGrownRow $a (ConvertFrom-Json $grownUp) 'seen' }
    Check ($(if ($null -eq $case[1]) { $null -eq $why -and [Math]::Abs([double]$script:made.companion.saddle.drawn.length - 0.7254) -lt 0.001 } else { $why -clike $case[1] })) "a look at a growing animal, $($case[0])$(if ($why) { ': ' + $why })"
}
$Request.runId = 'other'; Check ((Reason { Get-ChosenGrowth 'Dog' }) -clike 'Unknown run*') 'a run of an unknown installation is refused'
Write-Output "  Chosen companion reader: PASS=$($script:pass) FAIL=$($script:fail)"
if ($script:fail) { exit 1 }
