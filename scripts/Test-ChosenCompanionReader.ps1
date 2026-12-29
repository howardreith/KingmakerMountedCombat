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
$kept = ConvertTo-Json -Depth 6 -InputObject ([ordered]@{ petLevels = @((Taken 1), (Taken 2)); granted = [ordered]@{ feature = 'wolf'; blueprint = $script:KmcPlanMounts['Wolf'][1]; id = 'pet'; rank = 2; level = 3 }
    companionBefore = [ordered]@{ feature = 'wolf'; blueprint = $script:KmcPlanMounts['Wolf'][1]; id = 'pet'; rank = 1; level = 2 }; companionAfter = [ordered]@{ feature = 'wolf'; blueprint = $script:KmcPlanMounts['Wolf'][1]; id = 'pet'; rank = 2; level = 3 } })
foreach ($case in @(
    @('cav07','two levels taken by the player',$null,{ param($s) }), @('cav08','levels the game gave',$null,{ param($s) $s.petLevels = @() }),
    @('cav07','levels nobody took','*took 0 levels*',{ param($s) $s.petLevels = @() }), @('cav08','levels the player had to take alone','*took 2 levels*',{ param($s) }),
    @('cav07','a level that was not committed','*levels of the companion*',{ param($s) $s.petLevels[1].committed = $false }),
    @('cav07','a companion that stays at its level','*not 2 and 3*',{ param($s) $s.companionAfter.level = 2 }), @('cav07','the first level of run 52416805343','*not 1 and 2*',{ param($s) $s.companionBefore.level = 1; $s.companionAfter.level = 1 }),
    @('cav07','a rank that does not rise','*not 2 and 3*',{ param($s) $s.companionAfter.rank = 1 }), @('cav07','another animal','*another one*',{ param($s) $s.companionAfter.id = 'other' }),
    @('cav07','another source','*another one*',{ param($s) $s.companionAfter.feature = 'cavalier' }), @('cav07','two sources','*this one source*',{ param($s) $s.granted = $null }),
    @('cav07','another animal at the end','*another id*',{ param($s) $s.granted.id = 'other' }), @('cav07','a level of another animal','*another companion*',{ param($s) $s.petLevels[1].after.id = 'other' }),
    @('cav07','a level of another owner''s animal','*another companion*',{ param($s) $s.petLevels[0].before.master = 'druid' }), @('cav07','the same level twice','*not from 2 to 3*',{ param($s) $s.petLevels[1] = $s.petLevels[0] }))) {
    $Request.runId = $case[0] + '-plan-chosen-continue-01'; $seen = ConvertFrom-Json -InputObject $kept; $null = & $case[3] $seen; $why = Reason { Assert-ChosenContinued $seen 'Wolf' 'wolf' 'pet' 'ranger' }
    Check ($(if ($null -eq $case[2]) { $null -eq $why } else { $why -clike $case[2] })) "$($case[0]) continued, $($case[1])$(if ($why) { ': ' + $why })"
}
$Request.runId = 'other'; Check ((Reason { Get-ChosenGrowth 'Dog' }) -clike 'Unknown run*') 'a run of an unknown installation is refused'
Write-Output "  Chosen companion reader: PASS=$($script:pass) FAIL=$($script:fail)"
if ($script:fail) { exit 1 }
