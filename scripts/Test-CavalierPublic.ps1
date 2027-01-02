[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [ValidateSet('On','Off')][string]$Switch = 'On')
# Cavalier Sprint 08B focused gate: the guarded runs that use the public offer. Offline only; not native evidence.
#  1. The compiled product's host plays PUB, BASE, PUB-COLD, PRE and REM stage by stage (scripts/cavalier/CavalierPublicProbe.cs), with the
#     public switch on. A second process has it off, as in this source: every run then ends in its first stage.
#  2. The readers accept those records and refuse altered ones.
#  3. The launcher's admission on temporary repositories, DLLs, producers and roots.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCatalogProbe.cs, CavalierCatalogCases.cs, CavalierCatalogSafety.cs, CavalierPublicProbe.cs, CavalierPublicWorld.cs
$prior = [string[]][IO.File]::ReadAllLines((Join-Path $PSScriptRoot 'cavalier\fixtures\prior-identities-607afd67.txt'))
if ($Switch -ceq 'Off') { try { exit ([CavalierChassisProbe]::RunPublic($kmc, $prior, $false)) } catch { Write-Output $_.Exception.ToString(); exit 1 } }
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('PASS ' + $Name) } else { $script:fail++; Write-Output ('FAIL ' + $Name) } }
function Why([scriptblock]$Action) { try { [void](& $Action); return '' } catch { return $_.Exception.Message } }

& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $PSCommandPath -Configuration $Configuration -Switch Off | Where-Object { $_ -cnotmatch '^LOG' }
Check ($LASTEXITCODE -eq 0) 'with the switch off, as committed, the product admits no run'
Check ([CavalierChassisProbe]::RunPublic($kmc, $prior, $true) -eq 0) 'with the switch on, the product plays PUB, BASE, PUB-COLD, PRE and REM offline'

. (Join-Path $PSScriptRoot 'runtime\RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime\CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime\CavalierDisplay.ps1')
$lab = Join-Path ([IO.Path]::GetTempPath()) ('kmc-public-gate-' + [Guid]::NewGuid().ToString('N'))
function Get-KmcLabRoot { return $script:lab }
$cavalier = 'a6e90935699aeabbd4a3f3b15fe9f5f0'
function Copy-Record($Value) { return (ConvertTo-Json -InputObject $Value -Depth 30 -Compress | ConvertFrom-Json) }

try {
# ---- The readers. A record of the offline play, in the shape the game writes around it.
$campaign = [ordered]@{ gameId = '9f8b9852-3134-4548-b4f4-0b1626d539d4'; gameName = 'Baron'; area = 'c49315fe499f0e5468af6f19242499a2' }
function New-Sample([string]$Scenario, $Public) {
    $record = $Public.ToString() | ConvertFrom-Json
    $run = @{ 'cavalier-public-create' = 'cav08-public-create-01'; 'cavalier-public-base' = 'cav08-public-base-01'; 'cavalier-public-cold' = 'cav08-public-cold-01'; 'cavalier-public-pre' = 'cav08-public-pre-01'; 'cavalier-removal' = 'cav08-removal-01' }[$Scenario]
    $create = Test-KmcPublicScenario $Scenario 'Create'
    $holder = $Public['holder'].ToString().Replace('LAB', $lab.Replace('\','\\')) | ConvertFrom-Json; $record.PSObject.Properties.Remove('holder'); $holder | Add-Member public $record
    $request = [ordered]@{ scenario = $Scenario; runId = $run; commit = ('c' * 40); dllSha256 = ('d' * 64); evidenceRoot = (Join-Path (Join-Path $lab 'runtime-evidence') $run) }
    if (-not $create) {
        $older = $Scenario -ceq 'cavalier-public-pre'
        $manual = [ordered]@{ internalName = $(if ($older) { 'Autosave 1' } else { 'KMC_CAV' }); fileName = (Get-KmcPublicInputLeaf $Scenario); sha256 = [string]$record.inputSha256; length = 10; lastWriteTimeUtcTicks = 0 }; foreach ($name in $campaign.Keys) { $manual[$name] = $campaign[$name] }
        $source = [ordered]@{ producerRunId = $(if ($older) { 'cavalier-create-ac9ecd65-live-1' } else { 'cav08-public-create-01' }); manual = $manual; mainId = 'main' }
        if (-not $older) { $source.ownerId = 'hire-0'; $source.petId = 'hire-0-pet'; $source.pawOwnerId = 'hire-1'; $source.pawPetId = 'hire-1-pet' }
        $request.cavalierCold = $source
    }
    $game = [ordered]@{ status = 'PASS'; scenario = $Scenario; errors = @(); saveRequestCount = $(if ($create) { 2 } elseif ($Scenario -ceq 'cavalier-removal') { 1 } else { 0 }); loadRequestCount = $(if ($create) { 0 } else { 1 }); loadedAreaPresent = $true; currentGameMode = 'Default'; movementExperimentEnabled = $true; duplicateControlFactCount = 0; poisonedExecutionContextCount = 0
        managedControlFactCount = [int](@($holder.controlOwners | ForEach-Object { $_.facts }) | Measure-Object).Count; managedHotbarSlotCount = [int](@($holder.controlOwners | ForEach-Object { $_.hotbarSlots }) | Measure-Object -Sum).Sum; dispatchRejectedCount = 0 }
    foreach ($name in @('nativeCastRequestCount','dispatchAcceptedCount','registeredRelationshipShellCount','relationshipProcessBindingCount')) { $game[$name] = $(if ($Scenario -ceq 'cavalier-removal') { 2 } else { 0 }) }
    $game[$(if ($create) { 'cavalierIsolatedCreate' } else { 'cavalierIsolatedCold' })] = $holder
    return [pscustomobject]@{ request = (Copy-Record $request); game = (Copy-Record $game) }
}
$samples = [ordered]@{ PUB = (New-Sample 'cavalier-public-create' ([CavalierChassisProbe]::PublicSample)); BASE = (New-Sample 'cavalier-public-base' ([CavalierChassisProbe]::PublicBase)); COLD = (New-Sample 'cavalier-public-cold' ([CavalierChassisProbe]::PublicColdSample))
    PRE = (New-Sample 'cavalier-public-pre' ([CavalierChassisProbe]::PublicOlderSample)); REM = (New-Sample 'cavalier-removal' ([CavalierChassisProbe]::PublicRemovalSample)) }
# The offline world has no merchants: what the run records of barding is made up here, once sound and then with faults.
Check ((Read-KmcPublic $samples.REM.game 'cavalierIsolatedCold.public.removal.barding') -ceq 'not offered') 'a campaign without the suits says so'
function Barding-Record {
    $oleg = 'f720440559fc00949900bfa1575196ac'; $smith = '7de959347266092448d8a72089ef9778'; $plain = '14a227093a21b7f73c8b5fe05329c937','1a933910cf6030989a79e3e27a467754','78d27fca6e096596e89cf22056b5d743','290dad4a3d51c1b1b7a1226f6fccf2ad','9ed54d2df18439da00c29efdca719e9a'
    $stand = @(@($plain[0..1] | ForEach-Object { "$oleg has ${_}x2" }) + @($plain | ForEach-Object { "$smith has ${_}x2" }) + @('5be12256ce91e8322911a0c8d7a3d1b9','140991e7f20188d0db5b06a721749c8d','464f3a69800f5f1fc8ce193608eca1e1','2093ef9a7dd679e8054f3ff4c7de02ee' | ForEach-Object { "$smith has ${_}x1" }))
    $table = [pscustomobject]@{ stand = $stand; remembered = @($stand | ForEach-Object { $_ -creplace ' has ', ' knows ' }) }; $files = [pscustomobject]@{ 'Manual_1_KMC_CAV.zks' = ('a' * 64) }
    return Copy-Record ([pscustomobject]@{ tables = $table; moneyBefore = 340; moneyBought = 300; moneySold = 310; bags = @("$($plain[0])x1"); bagsAfter = 0; tablesSold = $table; tablesAfter = $table
        refusal = [pscustomobject]@{ accepted = $false; state = 'Refused'; status = 'Not prepared'; references = @('Leather Barding is in the bags'); filesBefore = $files; filesAfter = $files } })
}
$samples.REM.game.cavalierIsolatedCold.public.removal.barding = Barding-Record
foreach ($fault in @(@('not offered', 'not offered', { $r.barding = 'not offered' }), @('a table without a suit', 'first suits', { $r.barding.tables.stand = @($r.barding.tables.stand | Select-Object -Skip 1) }), @('a suit nobody remembers', 'remembers other suits', { $r.barding.tables.remembered = @($r.barding.tables.remembered | Select-Object -Skip 1) }),
    @('another price', '40 gold', { $r.barding.moneyBought = 200 }), @('a suit still in the bags', '40 gold', { $r.barding.bagsAfter = 1 }), @('a preparation that went on', 'accepted is not', { $r.barding.refusal.accepted = $true }), @('another reason', 'not the one reason', { $r.barding.refusal.references = @('something else') }),
    @('a save after all', 'wrote a save', { $r.barding.refusal.filesAfter = [pscustomobject]@{} }), @('a suit that did not come back to its table', 'not as it was', { $r.barding.tablesAfter.stand = @($r.barding.tablesAfter.stand | Select-Object -Skip 1) }), @('a memory that did not come back', 'not as it was', { $r.barding.tablesAfter.remembered = @() }))) {
    $r = [pscustomobject]@{ barding = Barding-Record }; & $fault[2]; $why = Why { Assert-KmcPublicBarding $r }; Check ($why -clike "*$($fault[1])*") ("the reader refuses $($fault[0]): $why")
}
$producers = @{ COLD = $samples.PUB.game; REM = $samples.PUB.game; PRE = (Copy-Record ([pscustomobject]@{ cavalierIsolatedCreate = [pscustomobject]@{ control = [pscustomobject]@{ before = $samples.PRE.game.cavalierIsolatedCold.public.older.main }; owner = [pscustomobject]@{ id = 'hire-8' }; pet = [pscustomobject]@{ id = 'hire-8-pet' }
    controlOwners = @([pscustomobject]@{ unit = 'main' },[pscustomobject]@{ unit = 'hire-8' },[pscustomobject]@{ unit = 'hire-8-pet' }) } })); PUB = $null; BASE = $null }
foreach ($name in $samples.Keys) {
    $sample = $samples[$name]; $why = Why { $script:rows = Assert-KmcPublicGame $sample.request $sample.game $producers[$name]; if ($name -ceq 'PUB' -and $script:rows -cne 'proved') { throw $script:rows } }
    Check ($why -ceq '') ("the reader accepts the offline record of $name" + $(if ($why) { ': ' + $why } else { '' }))
    if ((Test-KmcPublicScenario ([string]$sample.request.scenario) 'Cold') -and $name -cne 'PRE') { $why = Why { Assert-KmcPublicRequest $sample.request }; Check ($why -ceq '') ("the request reader accepts $name" + $(if ($why) { ': ' + $why } else { '' })) }
}
# Each record is really altered, then refused, and for its own reason.
function Refuse([string]$Sample, [string]$Reason, [string]$Name, [scriptblock]$Alter) {
    $request = Copy-Record $samples[$Sample].request; $game = Copy-Record $samples[$Sample].game; $producer = if ($null -eq $producers[$Sample]) { $null } else { Copy-Record $producers[$Sample] }
    $holder = if ($null -ne $game.PSObject.Properties['cavalierIsolatedCreate']) { $game.cavalierIsolatedCreate } else { $game.cavalierIsolatedCold }
    $was = @($request,$game,$producer | ForEach-Object { ConvertTo-Json -InputObject $_ -Depth 30 -Compress }) -join '|'; & $Alter $holder.public $holder $game $request $producer
    if ((@($request,$game,$producer | ForEach-Object { ConvertTo-Json -InputObject $_ -Depth 30 -Compress }) -join '|') -ceq $was) { Check $false "$Sample refused: $Name, but nothing was altered"; return }
    $why = Why { Assert-KmcPublicGame $request $game $producer }
    Check ($why -cmatch $Reason) ("$Sample refused: $Name" + $(if ($why -cmatch $Reason) { '' } elseif ($why) { ', but for another reason: ' + $why } else { ', but it was accepted' }))
}
foreach ($s in @('PUB','COLD','PRE','REM')) {
    Refuse $s 'public offer' 'a private publication' { param($p) $p.route = 'Private' }
    Refuse $s 'privateAuthorization' 'a private authorization in use' { param($p) $p.privateAuthorization = $true }
    Refuse $s 'switchOn' 'a build with the switch off' { param($p) $p.switchOn = $false }
    Refuse $s 'class in it once' 'the class twice' { param($p) $p.classesOffered = @($p.classesOffered) + $cavalier }
    Refuse $s 'by name and kind' 'a class without its name' { param($p) $p.classesListed[0].name = '' }
    # The class after the last base class (as the first alpha had it), before the class it follows, and among the prestige classes.
    foreach ($to in @(4, 0, 3)) { Refuse $s 'in its place by name' ("the class at place $to") { param($p)
        foreach ($list in @('classesOffered','classesListed')) { $own = @($p.$list | Where-Object { $_ -ceq $cavalier -or $_.id -ceq $cavalier }); $rest = @($p.$list | Where-Object { $_ -cne $cavalier -and $_.id -cne $cavalier })
            $p.$list = @($rest | Select-Object -First $to) + $own + @($rest | Select-Object -Skip $to) } }.GetNewClosure() }
    Refuse $s 'without the class' 'the class there before the offer' { param($p) $p.classesBefore = @($p.classesBefore) + $cavalier }
    Refuse $s 'not restored' 'the class left behind' { param($p) $p.classesAfter = @($p.classesOffered) }
    Refuse $s 'not restored' 'a foreign class lost' { param($p) $p.classesAfter = @($p.classesAfter[0]) }
    Refuse $s 'assertionPassCount' 'an early end' { param($p, $h) $h.assertionPassCount = 4 }
    Refuse $s 'carries an error' 'a recorded error' { param($p, $h) $h.errors = @('x') }
    Refuse $s 'own root' 'the saves of the player' { param($p, $h) $h.isolation.savePath = 'C:\Users\owner\Saved Games' }
    Refuse $s 'nativeBound' 'saves not bound' { param($p, $h) $h.isolation.nativeBound = $false }
    Refuse $s 'saveRequestCount' 'one save more' { param($p, $h, $g) $g.saveRequestCount = 3 }
    Refuse $s 'loadRequestCount' 'one load more' { param($p, $h, $g) $g.loadRequestCount = 2 }
    Refuse $s 'lacks public' 'no record at all' { param($p, $h) $h.PSObject.Properties.Remove('public') }
}
Refuse 'BASE' 'another mod was active' 'another mod beside it' { param($p) $p.mods = @('CallOfTheWild') + @($p.mods) }
Refuse 'PUB' 'was not active' 'a partner mod missing' { param($p) $p.mods = @($p.mods | Where-Object { $_ -cne 'ProperFlanking2' }) }
Refuse 'PUB' 'offered to a human' 'a human offered the Paw' { param($p) $row = $p.sword.ladder | Where-Object order -ceq 'Paw'; $row.can = $true; $row.reason = '' }
Refuse 'PUB' 'without a reason' 'the Paw refused without a reason' { param($p) ($p.sword.ladder | Where-Object order -ceq 'Paw').reason = '' }
Refuse 'PUB' 'not freely offered' 'the halfling refused the Lion' { param($p) ($p.paw.ladder | Where-Object order -ceq 'Lion').can = $false }
Refuse 'PUB' 'not the six orders' 'five orders' { param($p) $p.paw.ladder = @($p.paw.ladder | Select-Object -First 5) }
Refuse 'PUB' 'refused choice' 'the game took the Paw for the human' { param($p) $p.sword.builder[0].CavalierOrderSelectionIllegalAttempts[0].accepted = $true }
Refuse 'PUB' 'not tried' 'the Paw never tried' { param($p) $p.sword.builder[0].CavalierOrderSelectionIllegalAttempts = @() }
Refuse 'PUB' 'where it began' 'a trace of the Sword after the change back' { param($p) $p.paw.switch[2].ofMod = @($p.paw.switch[2].ofMod) + 'CavalierSwordChallengeFeature:1' }
Refuse 'PUB' 'where it began$' 'no change at all' { param($p) $p.paw.switch[1] = Copy-Record $p.paw.switch[0] }
Refuse 'PUB' 'keeps something' 'the dog beside the horse' { param($p) $p.paw.switch[1].ofMod = @($p.paw.switch[1].ofMod) + 'CavalierMountRidingDog:1' }
Refuse 'PUB' 'complete is not True$' 'an incomplete level' { param($p) $p.paw.switch[1].complete = $false }
Refuse 'PUB' 'where it began' 'only two states' { param($p) $p.paw.switch = @($p.paw.switch[0],$p.paw.switch[1]) }
Refuse 'PUB' ': race$' 'a human Paw' { param($p) $p.paw.created.race = 'Human' }
Refuse 'PUB' 'class, level or archetype$' 'a base Paw instead of a Gendarme' { param($p) $p.paw.advanced.classes = @('CavalierClass:2') }
Refuse 'PUB' 'one order' 'two orders' { param($p) $p.sword.created.orders = @('Lion','Sword') }
Refuse 'PUB' 'one mount bond' 'the wrong bond' { param($p) $p.sword.created.bonds = @('RidingDog') }
Refuse 'PUB' 'ownedPets is not 1$' 'two pets' { param($p) $p.sword.created.ownedPets = 2 }
Refuse 'PUB' 'not its own' 'the pet of another master' { param($p) $p.sword.created.pet.master = 'main' }
Refuse 'PUB' 'not its own' 'a pony' { param($p) $p.sword.created.pet.blueprint = '0' * 32 }
Refuse 'PUB' 'pet.characterLevel' 'a pet that did not grow' { param($p) $p.paw.advanced.pet.characterLevel = 2 }
Refuse 'PUB' 'rank is not 2$' 'a companion rank left behind' { param($p) $p.paw.advanced.rank = 1 }
Refuse 'PUB' 'limited uses' 'a ward without its use' { param($p) $p.paw.advanced.pools = @($p.paw.advanced.pools | Where-Object { $_ -cnotmatch 'Will' }) }
Refuse 'PUB' 'limited uses' 'an empty Challenge' { param($p) $p.sword.created.pools[0] = 'CavalierChallengeResource:0/1' }
Refuse 'PUB' 'at level 2: Tactician or Danger Ward does not follow the path$' 'a level 2 without Danger Ward' { param($p) $p.paw.advanced.ofMod = @($p.paw.advanced.ofMod | Where-Object { $_ -cne 'CavalierPawWardFeature:1' }) }
Refuse 'PUB' 'Tactician or Danger Ward does not follow the path$' 'a Gendarme with Tactician' { param($p) $p.paw.created.ofMod = @($p.paw.created.ofMod) + 'CavalierTacticianFeature:1' }
Refuse 'PUB' 'one builder level' 'a missing level' { param($p) $p.paw.builder = @($p.paw.builder[0]) }
Refuse 'PUB' 'not the one that was built' 'another character saved' { param($p) $p.saved.sword.id = 'hire-9' }
Refuse 'PUB' 'another one' 'another pet saved' { param($p) $p.saved.paw.pet.id = 'other' }
Refuse 'PUB' 'main character changed' 'a changed main character' { param($p, $h) $h.control.after.characterLevel = 2 }
Refuse 'PUB' 'declared one' 'a Manual of another campaign' { param($p, $h) $h.manual.gameId = [Guid]::NewGuid().ToString() }
Refuse 'PUB' 'stage is not 60$' 'an end before the last stage' { param($p, $h) $h.stage = 41 }
Refuse 'PUB' 'for another' 'a new dog at the second level' { param($p) $p.paw.advanced.pet.id = 'new'; $p.paw.advanced.mounts = @($p.paw.advanced.mounts | ForEach-Object { $_.Replace('hire-1-pet','new') }); $p.saved.paw = Copy-Record $p.paw.advanced }
foreach ($where in @('created','advanced')) { Refuse 'PUB' 'a mount without a master, or a second one' "the first dog left behind without a master, $where" { param($p) $p.paw.$where.mounts = @($p.paw.$where.mounts) + ('old:b7a14f25d3c94e0d8e6f1a2c5d90e431:') } }
Refuse 'PUB' 'a mount without a master, or a second one' 'two dogs of one master' { param($p) $p.paw.advanced.mounts = @($p.paw.advanced.mounts) + ('old:b7a14f25d3c94e0d8e6f1a2c5d90e431:hire-1') }
Refuse 'PUB' 'pet.classLevel' 'a dog with fewer class levels than hit dice' { param($p) foreach ($row in @($p.paw.advanced,$p.saved.paw)) { $row.pet.classLevel = 2 } }
Refuse 'PUB' 'pet.canLevelUp' 'a dog with a level left to take' { param($p) foreach ($row in @($p.paw.advanced,$p.saved.paw)) { $row.pet.canLevelUp = $true } }
Refuse 'PUB' 'abilities are' 'Danger Ward without its ability, also in the save' { param($p) foreach ($row in @($p.paw.advanced,$p.saved.paw)) { $row.abilities = @('CavalierChallengeAbility') } }
Refuse 'PUB' 'abilities are' 'the Challenge ability twice, also in the save' { param($p) foreach ($row in @($p.sword.created,$p.saved.sword)) { $row.abilities = @('CavalierChallengeAbility') + @($row.abilities) } }
Refuse 'PUB' 'one of them twice' 'a feature given twice, also in the save' { param($p) foreach ($row in @($p.sword.created,$p.saved.sword)) { $row.ofMod = @($row.ofMod | ForEach-Object { if ($_ -ceq 'CavalierChallengeFeature:1') { $_; $_ } else { $_ } }) } }
Refuse 'PUB' 'one of them twice' 'a feature of rank two, also in the save' { param($p) foreach ($row in @($p.sword.created,$p.saved.sword)) { $row.ofMod = @($row.ofMod | ForEach-Object { $_.Replace('CavalierSwordChallengeFeature:1','CavalierSwordChallengeFeature:2') }) } }
Refuse 'PUB' 'one choice twice' 'the same order taken twice by the builder' { param($p) $p.sword.builder[0].CavalierOrderSelectionDuplicateAccepted = $true }
Refuse 'PUB' 'CombatFeatSelection was made 0' 'a Gendarme without his feat' { param($p) $p.paw.builder[0].choices = @($p.paw.builder[0].choices | Where-Object { $_ -cnotmatch '^CavalierCombatFeat' }) }
# The game's own entry of each choice, with the feature left as it is: lost, doubled, at another level, for another feature or another choice.
$entries = @(@('lost',{ param($rows, $at) @($rows | Where-Object { $_.selection -cne $at }) }),@('doubled',{ param($rows, $at) @($rows) + @($rows | Where-Object { $_.selection -ceq $at }) }),@('at another level',{ param($rows, $at) foreach ($row in $rows) { if ($row.selection -ceq $at) { $row.level = 9 } }; $rows }),
    @('for another feature',{ param($rows, $at) foreach ($row in $rows) { if ($row.selection -ceq $at) { $row.feature = $KmcPublicTeamwork['Outflank'] } }; $rows }),@('under another choice',{ param($rows, $at) foreach ($row in $rows) { if ($row.selection -ceq $at) { $row.selection = '7' * 32 } }; $rows }),@('without its feature held',{ param($rows, $at) foreach ($row in $rows) { if ($row.selection -ceq $at) { $row.held = @() } }; $rows }))
foreach ($how in $entries) {
    foreach ($choice in @('Tactician','Order','Mount')) { Refuse 'PUB' 'on file' "the human's $choice entry $($how[0]), also in the save" { param($p) foreach ($unit in @($p.sword.created,$p.saved.sword)) { $unit.selections = @(& $how[1] @($unit.selections) $KmcPublicChoices[$choice]) } } }
    foreach ($choice in @('Combat','Order','PawMount')) { Refuse 'PUB' 'on file' "the halfling's $choice entry $($how[0]), also in the save" { param($p) foreach ($unit in @($p.paw.created,$p.paw.advanced,$p.saved.paw)) { $unit.selections = @(& $how[1] @($unit.selections) $KmcPublicChoices[$choice]) } } }
    foreach ($index in 0, 1, 2) { Refuse 'PUB' $(if ($index -eq 1) { 'state 2 of the changed order: the choice Combat is not on file' } else { 'where it began$' }) "the Combat entry $($how[0]) in state $($index + 1) of the changed order" { param($p) $p.paw.switch[$index].selections = @(& $how[1] @($p.paw.switch[$index].selections) $KmcPublicChoices.Combat) } }
    Refuse 'PUB' 'state 1 of the changed order: the choice Combat is not on file' "the Combat entry $($how[0]) in the first and the third state alike" { param($p) foreach ($index in 0, 2) { $p.paw.switch[$index].selections = @(& $how[1] @($p.paw.switch[$index].selections) $KmcPublicChoices.Combat) } }
    foreach ($row in @('loaded','advanced')) { Refuse 'COLD' $(if ($row -ceq 'loaded') { 'came back with another selections$' } else { 'the human at level 2: the choice Tactician is not on file' }) "the Tactician entry $($how[0]), $row" { param($p) $p.sword.$row.selections = @(& $how[1] @($p.sword.$row.selections) $KmcPublicChoices.Tactician) } }
    Refuse 'COLD' 'the loaded human: the choice Tactician is not on file' "the Tactician entry $($how[0]), in the save as well as after it" { param($p, $h, $g, $r, $pr) foreach ($unit in @($p.sword.loaded,$pr.cavalierIsolatedCreate.public.saved.sword)) { $unit.selections = @(& $how[1] @($unit.selections) $KmcPublicChoices.Tactician) } }
    Refuse 'REM' 'the halfling came back with another selections$' "the Combat entry $($how[0]) after the load" { param($p) $p.paw.loaded.selections = @(& $how[1] @($p.paw.loaded.selections) $KmcPublicChoices.Combat) }
}
Refuse 'COLD' 'on file' 'the entry of By My Honor lost' { param($p) $p.sword.advanced.selections = @($p.sword.advanced.selections | Where-Object { $_.selection -cne $KmcPublicChoices.HonorSave }) }
# Both entries of By My Honor by identity, through the whole reader: the right name with another identity, none, or twice.
foreach ($one in @(@('HonorAlignment',$KmcPublicHonor,'CavalierHonorLawfulGood'),@('HonorSave',$KmcPublicHonorSave,'CavalierHonorWill'))) {
    $at = $KmcPublicChoices[$one[0]]
    foreach ($how in @(@('another identity under the right name',{ param($rows) foreach ($row in $rows) { if ($row.selection -ceq $at) { $row.feature = $one[1][$one[2]] } }; $rows }),@('no identity',{ param($rows) foreach ($row in $rows) { if ($row.selection -ceq $at) { $row.feature = $null } }; $rows }),
            @('the entry twice',{ param($rows) @($rows) + @($rows | Where-Object { $_.selection -ceq $at }) }),@('two entries, one with another identity',{ param($rows) $more = Copy-Record @($rows | Where-Object { $_.selection -ceq $at })[0]; $more.feature = $one[1][$one[2]]; @($rows) + $more }),@('the entry lost',{ param($rows) @($rows | Where-Object { $_.selection -cne $at }) }))) {
        Refuse 'COLD' 'on file' "$($one[0]) with $($how[0])" { param($p) $p.sword.advanced.selections = @(& $how[1] @($p.sword.advanced.selections)) }
    }
    Refuse 'COLD' ("the world after the level: hire-0 has other things of the mod than it may: (=>choice:${at}:2:$($one[1][$one[2]])|<=choice:${at}:2:[0-9a-f]{32}|, ){3}$") "$($one[0]) with another identity in the world alone" { param($p) $row = @($p.worldAdvanced.held | Where-Object { $_.id -ceq 'hire-0' })[0]; $row.has = @($row.has | ForEach-Object { if ($_.StartsWith('choice:' + $at + ':')) { 'choice:' + $at + ':2:' + $one[1][$one[2]] } else { $_ } }) }
}
Refuse 'REM' 'keeps selections' 'an entry of the class left on a retrained Fighter' { param($p) $p.removal.sword.selections = @($p.sword.loaded.selections[0]) }
# A choice that is none of the choice's own: a proficiency he holds anyway, put in everywhere.
Refuse 'PUB' 'was not offered' 'a proficiency in place of the teamwork feat' { param($p) $p.sword.builder[0].choices = @($p.sword.builder[0].choices | ForEach-Object { $_ -creplace '^CavalierTacticianSelection=.*$','CavalierTacticianSelection=HeavyArmorProficiency' })
    foreach ($unit in @($p.sword.created,$p.saved.sword)) { foreach ($row in $unit.selections) { if ($row.selection -ceq $KmcPublicChoices.Tactician) { $row.name = 'HeavyArmorProficiency' } } } }
Refuse 'PUB' 'no native teamwork feat' 'a proficiency in place of the teamwork feat, offered as well' { param($p) $p.sword.builder[0].choices = @($p.sword.builder[0].choices | ForEach-Object { $_ -creplace '^CavalierTacticianSelection=.*$','CavalierTacticianSelection=HeavyArmorProficiency' }); $p.sword.offered = @($p.sword.offered) + [pscustomobject]@{ feature = ('1' * 32); name = 'HeavyArmorProficiency' } }
Refuse 'PUB' 'was not offered' 'a combat feat that was not offered' { param($p) $p.paw.offered = @($p.paw.offered | Where-Object { $_.name -cne (Get-KmcPublicPick $samples.PUB.game.cavalierIsolatedCreate.public.paw 'Paw').name }) }
. { . (Join-Path $PSScriptRoot 'runtime\CavalierTactician.ps1'); $script:eleven = @($script:KmcTacticianNativeFeats.GetEnumerator() | ForEach-Object { $_.Key + '=' + $_.Value } | Sort-Object) -join '|' }
Check ($script:eleven -ceq (@($KmcPublicTeamwork.Keys | ForEach-Object { $_ + '=' + $KmcPublicTeamwork[$_] } | Sort-Object) -join '|') -and $KmcPublicTeamwork.Count -eq 11) 'the eleven teamwork feats are those Cavalier Tactician pins'
$ids = $kmc.GetType('KingmakerMountedCombat.Domain.CavalierBlueprintIds').GetMethod('Guid', [Reflection.BindingFlags]'Static,NonPublic,Public'); $named = @{ Order = 'OrderSelection'; Tactician = 'Tactician.Selection'; Combat = 'Gendarme.CombatSelection'; Mount = 'Bond.Selection'; PawMount = 'Bond.PawSelection'; HonorAlignment = 'Order.Sword.HonorAlignmentSelection'; HonorSave = 'Order.Sword.HonorSaveSelection'; Sword = 'Order.Sword'; Paw = 'Order.Paw'; Horse = 'Bond.Horse'; RidingDog = 'Bond.RidingDog' }
Check (@($named.Keys | Where-Object { [string]$ids.Invoke($null, @($named[$_])) -cne $(if ($KmcPublicChoices.ContainsKey($_)) { $KmcPublicChoices[$_] } else { $KmcPublicChosen[$_] }) }).Count -eq 0) 'the readers know the choices of the class by the identities of the product'
$honorKeys = @($KmcPublicHonor.Keys) + @($KmcPublicHonorSave.Keys)
Check (@($honorKeys | Where-Object { [string]$ids.Invoke($null, [object[]]@('Order.Sword.Honor.' + $_.Substring('CavalierHonor'.Length))) -cne $(if ($KmcPublicHonor.Contains($_)) { $KmcPublicHonor[$_] } else { $KmcPublicHonorSave[$_] }) }).Count -eq 0 -and $honorKeys.Count -eq 12 -and @($KmcPublicIds.Keys | Where-Object { [string]$ids.Invoke($null, [object[]]@([string]$_.ToString())) -cne $KmcPublicIds[$_] }).Count -eq 0) 'the readers know the nine alignments, the three saves and every other thing of the class by the identities of the product'
$constants = [Reflection.BindingFlags]'Static,NonPublic,Public'; $companions = $kmc.GetType('KingmakerMountedCombat.Integration.HorseCompanionBlueprintService'); $controls = $kmc.GetType('KingmakerMountedCombat.Integration.NativeMountedControlService')
Check ($companions.GetField('UnitGuid', $constants).GetValue($null) -ceq $KmcPublicMounts.Horse -and $companions.GetField('RidingDogUnitGuid', $constants).GetValue($null) -ceq $KmcPublicMounts.RidingDog -and $companions.GetField('RidingDogSizeGuid', $constants).GetValue($null) -ceq $KmcPublicDogSize -and
    $controls.GetField('MountAbilityGuid', $constants).GetValue($null) -ceq $KmcPublicControls.MountCompanion -and $controls.GetField('MountStateAbilityGuid', $constants).GetValue($null) -ceq $KmcPublicControls.MountState -and $controls.GetField('DismountAbilityGuid', $constants).GetValue($null) -ceq $KmcPublicControls.Dismount -and $controls.GetField('MountedChargeAbilityGuid', $constants).GetValue($null) -ceq $KmcPublicControls.MountedCharge) 'and the companions and mounted controls by theirs'
# The native feats both chose for the class: once, at rank one, at every reading.
$picked = @{ sword = (Get-KmcPublicPick $samples.PUB.game.cavalierIsolatedCreate.public.sword 'Sword').name; paw = (Get-KmcPublicPick $samples.PUB.game.cavalierIsolatedCreate.public.paw 'Paw').name }; $teamwork = $picked.sword
Check ($teamwork -cin @('AlliedSpellcaster','CoordinatedDefense','CoordinatedManeuvers','ShakeItOff','ShieldedCaster','ShieldWall')) ('the offline builder gives a level 1 Sword a teamwork feat whose native requirements he meets: ' + $teamwork)
foreach ($who in @(@('human','sword',$picked.sword,@('created')),@('halfling','paw',$picked.paw,@('created','advanced')))) {
    foreach ($row in $who[3] + 'saved') { foreach ($how in @(@('missing',{ param($f, $n) @($f | Where-Object { $_ -cne ($n + ':1') }) }),@('twice',{ param($f, $n) @($f) + ($n + ':1') }),@('of rank two',{ param($f, $n) @($f | ForEach-Object { if ($_ -ceq ($n + ':1')) { $n + ':2' } else { $_ } }) }),@('replaced',{ param($f, $n) @($f | ForEach-Object { if ($_ -ceq ($n + ':1')) { 'Dodge:1' } else { $_ } }) }))) {
        Refuse 'PUB' 'chosen feat' "the feat of the $($who[0]) $($how[0]), $row" { param($p) $unit = if ($row -ceq 'saved') { $p.saved.($who[1]) } else { $p.($who[1]).$row }; $unit.features = & $how[1] $unit.features $who[2] }
    } }
}
foreach ($row in @('loaded','advanced')) { foreach ($how in @(@('twice',{ param($f) @($f) + ($teamwork + ':1') }),@('of rank two',{ param($f) @($f | ForEach-Object { $_.Replace($teamwork + ':1', $teamwork + ':2') }) }),@('replaced',{ param($f) @($f | ForEach-Object { $_.Replace($teamwork + ':1','Dodge:1') }) }))) {
    Refuse 'COLD' 'the chosen feat .* is not there exactly once' "the teamwork feat $($how[0]), $row" { param($p) $p.sword.$row.features = & $how[1] $p.sword.$row.features } } }
Refuse 'REM' 'chosen feat' 'the teamwork feat twice after the load' { param($p) $p.sword.loaded.features = @($p.sword.loaded.features) + ($teamwork + ':1') }
Refuse 'PUB' 'TacticianSelection was made 0' 'a Sword without a teamwork feat chosen' { param($p) $p.sword.builder[0].choices = @($p.sword.builder[0].choices | Where-Object { $_ -cnotmatch '^CavalierTactician' }) }
Refuse 'PUB' 'chosen feat' 'the feat chosen and not there, also in the save' { param($p) foreach ($row in @($p.paw.advanced,$p.saved.paw)) { $row.features = @($row.features | Where-Object { -not $_.StartsWith($picked.paw + ':') }) } }
Refuse 'PUB' 'class skill' 'the skill of the order missing, also in the save' { param($p) foreach ($row in @($p.paw.created,$p.paw.advanced,$p.saved.paw)) { $row.skills = @($row.skills | Where-Object { $_ -cne 'SkillLoreNature' }) } }
Refuse 'PUB' 'does not follow the order' 'a skill of the Paw that stays with the Sword' { param($p) $p.paw.switch[1].skillGrants.SkillLoreNature = 1 }
Refuse 'PUB' 'does not follow the order' 'a Sword without his skill in the preview' { param($p) $p.paw.switch[1].skillGrants.SkillLoreReligion = 0 }
Refuse 'PUB' 'does not follow the order' 'a Sword without Knowledge (World) in the preview' { param($p) $p.paw.switch[1].skillGrants.SkillKnowledgeWorld = 0 }
$samples['SKILL'] = (ConvertTo-Json -InputObject $samples.PUB -Depth 30 -Compress).Replace('cav08-public-create-01','cav08-public-create-04') | ConvertFrom-Json
$producers['SKILL'] = $null
$why = Why { Assert-KmcPublicGame $samples.SKILL.request $samples.SKILL.game $null }
Check ($why -ceq '') ("exact class skill sets and native counters on both sheets " + $why)
foreach ($edit in @(
    { param($p) $p.sword.created.skills += 'SkillLoreNature' }
    { param($p) $p.paw.created.skillGrants.SkillLoreNature = 0 }
    { param($p) $p.paw.advanced.skillGrants.SkillLoreReligion = 1 }
    { param($p) $p.saved.paw.skillGrants.SkillLoreNature = 2 }
    { param($p) $p.sword.created.skillGrants.SkillLoreReligion = 2; $p.saved.sword.skillGrants.SkillLoreReligion = 2 }
    { param($p) $p.saved.paw.skillGrants.SkillMobility++ }
    { param($p) $p.saved.sword.skillGrants.SkillLoreReligion = '1' }
    { param($p) $p.saved.paw.skills[1] = @('SkillLoreNature') }
    { param($p) $p.saved.paw.skillGrants.PSObject.Properties.Remove('SkillLoreReligion') }
)) {
    Refuse 'SKILL' 'class skill' 'skill inventory corruption' $edit
}
$samples.Remove('SKILL')
$producers.Remove('SKILL')
Refuse 'COLD' 'pet.classLevel' 'a dog that came back with two of its three class levels' { param($p) $p.paw.loaded.pet.classLevel = 2 }
Refuse 'COLD' 'lost featureIds' 'a native feature lost by the load' { param($p) $own = @($p.world.held | ForEach-Object { $_.has }) -join '|'; $native = @($p.sword.loaded.featureIds | Where-Object { -not $own.Contains($_.Split(':')[0]) }); $p.sword.loaded.featureIds = @($p.sword.loaded.featureIds | Where-Object { $_ -cne $native[0] }) }
Refuse 'COLD' 'By My Honor' 'By My Honor filled with another thing' { param($p) $p.sword.builder[0].choices = @($p.sword.builder[0].choices | ForEach-Object { $_ -creplace '=CavalierHonorLawful.*$', '=CavalierHonorReflex' }) }
foreach ($s in @('PUB','COLD','PRE','REM')) {
    Refuse $s 'nativeCastRequestCount is not [02]$' 'one command more' { param($p, $h, $g) $g.nativeCastRequestCount = [int]$g.nativeCastRequestCount + 1 }
    Refuse $s 'dispatchAcceptedCount' 'a command accepted and not asked for' { param($p, $h, $g) $g.dispatchAcceptedCount = [int]$g.dispatchAcceptedCount + 1 }
    Refuse $s 'dispatchRejectedCount' 'a command that was turned down' { param($p, $h, $g) $g.dispatchRejectedCount = 1 }
    Refuse $s 'relationshipProcessBindingCount' 'a binding left over' { param($p, $h, $g) $g.relationshipProcessBindingCount = 5 }
    Refuse $s 'mounted controls of main' 'the main character with a mounted control' { param($p, $h, $g) $row = @($h.controlOwners | Where-Object unit -ceq 'main')[0]; $row.facts = @([pscustomobject]@{ guid = 'f053faad986631688defa003cd7bda0e'; ability = 'x'; kind = 'MountCompanion'; desired = $true; count = 1 }); $g.managedControlFactCount = [int]$g.managedControlFactCount + 1 }
    Refuse $s 'managedControlFactCount' 'a mounted control nobody is named for' { param($p, $h, $g) $g.managedControlFactCount = [int]$g.managedControlFactCount + 1 }
    Refuse $s 'not read once' 'a character whose controls were not read' { param($p, $h) $h.controlOwners = @($h.controlOwners | Where-Object unit -cne 'main') }
    Refuse $s 'ended in the mode Dialog$' 'an end in another mode' { param($p, $h, $g) $g.currentGameMode = 'Dialog' }
    Refuse $s 'stage is not [0-9]+$' 'another last stage' { param($p, $h) $h.stage = [int]$h.stage - 1 }
}
$script:stuck = [CavalierChassisProbe]::PublicStuck.ToString() | ConvertFrom-Json | ForEach-Object { $_.classRows }
# A window whose rows are not proved excuses its own mode while it is on record as open, and no other.
foreach ($s in @('PUB','BASE')) {
    foreach ($mode in @('Dialog','Cutscene','GameOver','Pause','FullScreenUi')) { Refuse $s 'ended in the mode' "rows not proved, and an end in the mode $mode" { param($p, $h, $g) $p.classRows | Add-Member problem 'window rows: x' -Force; $g.currentGameMode = $mode } }
    Refuse $s 'ended in the mode' 'an open window on record, and an end in a dialog' { param($p, $h, $g) foreach ($name in @('problem','stillOpen')) { $p.classRows | Add-Member $name $script:stuck.$name -Force }; $g.currentGameMode = 'Dialog' }
    foreach ($other in @(@('a closed level-up window behind another full-screen window','shown',$false),@('another level in the window','ownLevel',$false),@('the level of somebody else','unit','hire-1'),@('no word on the level','ownLevel',$null))) {
        Refuse $s 'ended in the mode' "full-screen mode with $($other[0])" { param($p, $h, $g) foreach ($name in @('problem','stillOpen')) { $p.classRows | Add-Member $name (Copy-Record $script:stuck.$name) -Force }; $p.classRows.stillOpen.($other[1]) = $other[2]; $g.currentGameMode = 'FullScreenUi' } }
    Refuse $s 'ended in the mode' 'full-screen mode with the mode alone on record' { param($p, $h, $g) $p.classRows | Add-Member problem 'x' -Force; $p.classRows | Add-Member stillOpen 'FullScreenUi' -Force; $g.currentGameMode = 'FullScreenUi' }
}
Refuse 'PUB' 'ended in the mode' 'proved rows with the window still open' { param($p, $h, $g) $p.classRows | Add-Member stillOpen $script:stuck.stillOpen -Force; $g.currentGameMode = 'FullScreenUi' }
Refuse 'PUB' 'mounted controls of hire-0' 'a Cavalier without his mounted controls' { param($p, $h, $g) $row = @($h.controlOwners | Where-Object unit -ceq 'hire-0')[0]; $row.facts = @(); $g.managedControlFactCount = 2 }
Refuse 'COLD' 'not as the policy decides$' 'a control kept against the policy' { param($p, $h, $g) @($h.controlOwners | Where-Object unit -ceq 'hire-0')[0].facts[0].desired = $false }
Refuse 'PRE' 'lost Dodge' 'a feat the older main character had' { param($p) $p.older.main.features = @('FighterProgression','WeaponFinesse') }
Refuse 'PRE' 'another party' 'a companion that was not there' { param($p) $p.older.party = @($p.older.party) + 'hire-3' }
Refuse 'PRE' 'another party' 'the Cavalier hired after that save' { param($p) $p.older.unitIds = @($p.older.unitIds) + 'hire-8' }
Refuse 'COLD' 'another classIds' 'an archetype lost by the load' { param($p, $h, $g, $r, $pr) $pr.cavalierIsolatedCreate.public.saved.sword.classIds = @($cavalier + ':1/' + $KmcPublicIds['Archetype.Gendarme']) }
Refuse 'COLD' 'another pools' 'a use given back by the load' { param($p, $h, $g, $r, $pr) $pr.cavalierIsolatedCreate.public.saved.sword.pools[0] = 'CavalierChallengeResource:0/1' }
Refuse 'COLD' 'another ofMod' 'a feature lost by the load' { param($p, $h, $g, $r, $pr) $pr.cavalierIsolatedCreate.public.saved.paw.ofMod = @($pr.cavalierIsolatedCreate.public.saved.paw.ofMod) + 'CavalierExtra:1' }
Refuse 'COLD' 'another pet id' 'a new dog after the load' { param($p, $h, $g, $r, $pr) $pr.cavalierIsolatedCreate.public.saved.paw.pet.id = 'another' }
Refuse 'COLD' 'action bar slot' 'a lost action bar slot' { param($p, $h, $g, $r, $pr) $pr.cavalierIsolatedCreate.public.saved.paw.bar = @('3:CavalierPawWardAbility') }
Refuse 'COLD' 'the loaded world: hire-7 is not in it$' 'a stale request' { param($p, $h, $g, $r) $r.cavalierCold.ownerId = 'hire-7' }
Refuse 'COLD' 'other saves' 'a save written' { param($p) $p.files | Add-Member 'Manual_2.zks' ('2' * 64) }
Refuse 'COLD' 'other saves' 'the loaded save changed' { param($p) $p.files.'Manual_1_KMC_CAV.zks' = '2' * 64 }
Refuse 'COLD' 'another campaign' 'another campaign' { param($p, $h) $h.world.gameId = [Guid]::NewGuid().ToString() }
Refuse 'COLD' 'at level 2: a mount without a master, or a second one' 'a new horse at level 2' { param($p) $p.sword.advanced.pet.id = 'other' }
Refuse 'COLD' 'lacks sword.advanced' 'no level taken' { param($p) $p.sword.PSObject.Properties.Remove('advanced') }
Refuse 'PRE' 'names the mod' 'a trace of the mod' { param($p) $p.older.references = @('character main [main] has Cavalier class levels') }
Refuse 'PRE' 'has nobody in it$' 'nobody in the world' { param($p) $p.older.units = 0 }
Refuse 'PRE' 'another characterLevel' 'another main character' { param($p) $p.older.main.characterLevel = 3 }
Refuse 'REM' 'not cast successfully' 'a ward that acted and failed' { param($p) $p.removal.cast.result = 'Fail' }
Refuse 'REM' 'not cast successfully' 'another ward' { param($p) $p.removal.cast.ability = 'CavalierPawWardReflexAbility' }
Refuse 'REM' 'acted is not' 'a ward never cast' { param($p) $p.removal.cast.acted = $false }
Refuse 'REM' 'somebody else' 'the cast of another caster' { param($p) $p.removal.cast.executor = 'hire-0' }
Refuse 'REM' 'one use' 'two uses taken' { param($p) $p.removal.cast.poolsAfter = @($p.removal.cast.poolsAfter | ForEach-Object { $_.Replace('ReflexResource:1/1','ReflexResource:0/1') }) }
Refuse 'REM' 'one use' 'no use taken' { param($p) $p.removal.cast.poolsAfter = @($p.removal.cast.poolsBefore) }
Refuse 'REM' 'and its caster' 'a caster without his own ward' { param($p) $p.removal.wards = @($p.removal.wards | Where-Object { $_ -cnotmatch '^hire-1:' }) }
Refuse 'REM' 'stand once' 'the ward twice on one' { param($p) $p.removal.wards = @($p.removal.wards) + $p.removal.wards[0] }
Refuse 'REM' 'no ally' 'a ward on an enemy' { param($p) $p.removal.wards = @($p.removal.wards) + 'enemy:CavalierPawWardWillBuff'; $p.removal.wardedNoAlly = @('enemy') }
Refuse 'REM' 'as the Horse' 'the two companions named the wrong way round' { param($p) $p.removal.refusal.references = @($p.removal.refusal.references | ForEach-Object { if ($_ -cmatch 'is the KMC Horse$') { $_ -creplace 'Horse$','Riding Dog' } elseif ($_ -cmatch 'is the KMC Riding Dog$') { $_ -creplace 'Riding Dog$','Horse' } else { $_ } }) }
# As many lines as before, but of something else, or of one thing twice.
foreach ($swap in @(@('a pool','hire-1','Ward.Will.Resource','Ward.Reflex.Resource'),@('a pool of the human','hire-0','Tactician.Resource','Challenge.Resource'),@('a feature','hire-1','fact Order.Paw.Ability2','fact Order.Paw'),@('the mount','hire-0','fact Bond.Horse','fact Bond.RidingDog'),@('an ability','hire-1','Order.Paw.Ward.Ability','Challenge.Ability'),@('an ability he has not','hire-0','Tactician.Ability','Order.Paw.Ward.Ability'))) {
    Refuse 'REM' ("exactly what is there: (=>$($swap[1])[^,]*" + [regex]::Escape($swap[3]) + "|<=$($swap[1])[^,]*" + [regex]::Escape($swap[2]) + '|, ){3}$') "$($swap[0]) named as another one" { param($p) $p.removal.refusal.references = @($p.removal.refusal.references | ForEach-Object { if ($_.Contains('[' + $swap[1] + ']') -and $_.EndsWith($swap[2], [StringComparison]::Ordinal)) { $_.Substring(0, $_.Length - $swap[2].Length) + $swap[3] } else { $_ } }) }
}
foreach ($extra in @('Tactician.SwiftAbility','Tactician.Outflank.Buff','DemandingChallenge.Ability','Banner.Aura.Buff','Order.Paw.Ward.Reflex.Buff')) { Refuse 'REM' ('exactly what is there: =>hire-0.*effect or ability ' + [regex]::Escape($extra) + '$') "the level 1 human with $extra" { param($p) $p.removal.refusal.references = @($p.removal.refusal.references) + ('character hire-0 [hire-0] carries the KMC Cavalier effect or ability ' + $extra) } }
foreach ($extra in @('Order.Paw.Ward.Will.Buff','Order.Paw.Ward.Toggle')) { Refuse 'REM' ('exactly what is there: =>hire-0.*effect or ability ' + [regex]::Escape($extra) + '$') "a ward that is over and still named: $extra" { param($p) $p.removal.refusal.references = @($p.removal.refusal.references) + ('character hire-0 [hire-0] carries the KMC Cavalier effect or ability ' + $extra) } }
# The same for everybody else in the world, and for the world itself: whatever the refusal says, what stands on a unit is judged there.
foreach ($who in @('hire-0-pet','hire-1-pet','main','townsman')) { foreach ($line in @('carries the KMC Cavalier effect or ability Tactician.SwiftAbility','has the KMC Cavalier pool Challenge.Resource','carries an effect caused by the KMC Cavalier Challenge.Ability','has Cavalier class levels','has a fact granted by the KMC Cavalier Order.Lion')) {
    Refuse 'REM' ('exactly what is there: ' + [regex]::Escape('=>' + $who + '|' + $line) + '$') "$who named with: $line" { param($p) $p.removal.refusal.references = @($p.removal.refusal.references) + ("character x [$who] $line") } } }
Refuse 'REM' 'another kind' 'a line nobody knows' { param($p) $p.removal.refusal.references = @($p.removal.refusal.references) + 'something else' }
# One thing of the mod more on somebody: written out whole, of a registered identity, and there afterwards; otherwise the gate stops here.
$registered = @($samples.REM.game.cavalierIsolatedCold.public.removal.registered)
$people = @(1..6 | ForEach-Object { [Guid]::NewGuid().ToString() })
$comp = [pscustomobject]@{world=@{mainActor=$people[0]};public=@{horseRider=$people[1];horse=$people[2];dogRider=$people[3];dog=$people[4];hostile=$people[5]}}
$quiet = [pscustomobject]@{gameSeconds=1;frame=2;paused=$false;turnBased=$false;inCombat=$false;peaceful=$true;registered=$registered;pairs=@()
    units=@(foreach ($actor in $people) { [pscustomobject]@{id=$actor;level=5;hp=10;blueprint=('Unit:'+('1'*32));master=$null;pet=$null;pools=@();toggles=@();loans=@();buffs=@();features=@();picks=@()} })
    classes=@(foreach ($actor in $people) { [pscustomobject]@{id=$actor;cavalier=0;paladin=5} })}
foreach ($index in 1,3) { $quiet.units[$index].pet=$people[$index+1]; $quiet.units[$index+1].master=$people[$index] }
$quiet.units[2].blueprint='Horse:'+$KmcPublicMounts.Horse; $quiet.units[4].blueprint='Dog:'+$KmcPublicMounts.RidingDog
$quiet.units[5].blueprint='AnimalCompanionUnitMammoth:e7aa96d15a45238438ae4cfb476f6bb9'
Assert-KmcMammothState $quiet $comp 'atSave'
Check ((Why { Assert-KmcOwnRecord $quiet 'ordinary OWN' -Whole }) -match '8 actors') 'the non-Cavalier snapshot is not a scored OWN party'
foreach ($bad in @(
    { $q.classes[0].cavalier=1 }, { $q.classes[1].paladin=4 }, { $q.units[4].master=$people[1] },
    { $q.units[5].blueprint=$q.units[4].blueprint }, { $q.pairs=@(1) }, { $q.peaceful=$false }, { $q.units[0].id=$people[2] }
)) {
    $q = Copy-Record $quiet; & $bad
    Check ((Why { Assert-KmcMammothState $q $comp 'first' }) -cne '') ('comparison rejects ' + $bad)
}
# The quiet snapshot is taken while the guard is held. On cold completion the
# live hostile outlasts that guard, so the engine must pause before reporting.
function Check-ComparisonModes {
    $writer = Copy-Record $samples.PUB
    $reload = Copy-Record $samples.COLD
    $w = $writer.game.cavalierIsolatedCreate
    $c = $reload.game.cavalierIsolatedCold
    $ids = @{'main'=$people[0]; 'hire-0'=$people[1]; 'hire-0-pet'=$people[2]; 'hire-1'=$people[3]; 'hire-1-pet'=$people[4]}
    foreach ($actor in $quiet.units) { $actor | Add-Member -NotePropertyMembers @{ ai=$false; origins=@() } }
    foreach ($run in @($writer,$reload)) {
        $writing = $run -eq $writer
        $kind = if ($writing) { 'save' } else { 'cold' }
        $h = if ($writing) { $w } else { $c }
        $run.request.runId = "cav08-mammoth-$kind-01"
        $run.request.scenario = $run.game.scenario = "cavalier-mammoth-$kind"
        $run.game | Add-Member runId $run.request.runId -Force
        $h.isolation.root = $h.isolation.savePath = Join-Path $lab ("runtime-staging/persistence-" + $run.request.runId + "/Saved Games")
        $h.world.mainActor = $people[0]
        foreach ($row in $h.controlOwners) { if ($ids.ContainsKey($row.unit)) { $row.unit = $ids[$row.unit] } }
        $h.public | Add-Member -NotePropertyMembers @{
            peace=@(0,1,1,0); mods=@('KingmakerMountedCombat','CallOfTheWild','KingmakerGunslinger','ProperFlanking2')
            hostile=$people[5]; modVersions=@('same')
        } -Force
    }
    $w.stage = 60
    $w.public | Add-Member -NotePropertyMembers @{
        horseRider=$people[1]; horse=$people[2]; dogRider=$people[3]; dog=$people[4]; removed=$true
        injected=[pscustomobject]@{group='KMC.RuntimeHostile.'+$writer.request.runId;blueprint='e7aa96d15a45238438ae4cfb476f6bb9';noLoot=$true;noXp=$true;hostile=$true}
        atSave=(Copy-Record $quiet); committed=(Copy-Record $quiet)
    } -Force
    $w.public.committed.frame = 4
    $reload.request.cavalierCold = [pscustomobject]@{
        producerRunId=$writer.request.runId; manual=$w.manual; mainId=$people[0]; ownerId=$people[1]; petId=$people[2]
        pawOwnerId=$people[3]; pawPetId=$people[4]; chargeTargetId=$people[5]
    }
    $c.assertionPassCount = 6
    $reload.game.currentGameMode = 'Pause'
    $c.public | Add-Member -NotePropertyMembers @{ savedGameSeconds=1; files=[pscustomobject]@{'Manual_1_KMC_CAV.zks'=$w.manual.sha256} } -Force
    $tick = 0
    foreach ($phase in 'first','settled','later','final') {
        $s = Copy-Record $quiet
        $s.frame += $tick; $s.gameSeconds += $tick
        $c.public | Add-Member $phase $s -Force
        $tick++
    }
    foreach ($run in @($writer,$reload)) {
        $good = $run.game.currentGameMode
        $why = Why { Assert-KmcPublicGame $run.request $run.game $writer.game }
        Check ($why -ceq '') "comparison $($run.request.scenario) finishes in $good $why"
        foreach ($badMode in 'Pause','Default','FullScreenUI',$true) {
            if ($good -ceq $badMode) { continue }
            $run.game.currentGameMode = $badMode
            $why = Why { Assert-KmcPublicGame $run.request $run.game $writer.game }
            Check ($why -clike '*comparison terminal mode*') "comparison $($run.request.scenario) refuses $badMode $why"
        }
        $run.game.currentGameMode = $good
    }
    $c.public.final.paused=$true
    $why = Why { Assert-KmcPublicGame $reload.request $reload.game $writer.game }
    Check ($why -clike '*quiet real-time record*') "comparison requires a quiet final sample before pausing $why"
}
Check-ComparisonModes
function Add-ToWorld($World, [string]$Who, [string]$Thing) {
    $shape = [regex]::Match($Thing, '^(fact|ability|toggle|buff|caused|granted|control|pool|choice|bar:[0-9]+):(?<id>[0-9a-f]{32})(:[^:]+)*$')
    if (-not $shape.Success -or $registered -cnotcontains $shape.Groups['id'].Value) { throw ('No thing of the mod: ' + $Thing) }
    if ($World.units -cnotcontains $Who) { $World.units = @($World.units) + $Who }
    $row = @($World.held | Where-Object { $_.id -ceq $Who }); $was = [string[]]@($row | ForEach-Object { $_.has })
    if ($row.Count) { $row[0].has = @($was) + $Thing } else { $World.held = @($World.held) + [pscustomobject]@{ id = $Who; has = @($Thing) } }
    $now = @(@($World.held | Where-Object { $_.id -ceq $Who })[0].has); if ($now.Count -ne $was.Count + 1 -or $now[-1] -cne $Thing) { throw ('Not put in: ' + $Thing) }
}
function Only-This([string]$Where, [string]$Who, [string]$Difference) { return ([regex]::Escape($Where + ': ' + $Who + ' has other things of the mod than it may: ' + $Difference) + '$') }
$control = [ordered]@{ MountState = '26151090ad4744ea96dbb7e0537a4a7f'; MountCompanion = 'f053faad986631688defa003cd7bda0e'; Dismount = '3af2b81f4d72bbb30501fa730fcdf36e'; MountedCharge = 'd79eaec224a7a832e738eb81baef9d49'; RiderPrimary = '27364df661b3c121eabb97a31aa73a83'; MountPrimary = 'f88a50d6fdbebbd709c3e323d2f52f5e' }
$worlds = @(@('REM','loaded',{ param($p) $p.world },'the loaded world'),@('REM','warded',{ param($p) $p.removal.worldWithWard },'the world under the ward'),@('REM','refused',{ param($p) $p.removal.refusal.world },'the world at the refusal'),@('REM','retrained',{ param($p) $p.removal.worldRetrained },'the world after the retraining'),
    @('COLD','loaded',{ param($p) $p.world },'the loaded world'),@('COLD','advanced',{ param($p) $p.worldAdvanced },'the world after the level'),@('PUB','saved',{ param($p) $p.saved.world },'the world right before the save'),@('PRE','older',{ param($p) $p.world },'the older world'))
$things = @(@('a swift Tactician',('ability:' + [string]$ids.Invoke($null, [object[]]@('Tactician.SwiftAbility')))),@('an effect',('buff:' + $KmcPublicIds['Order.Paw.Ward.ToggleBuff'])),@('a use',('pool:' + $KmcPublicIds['Challenge.Resource'] + ':1/1')),@('an effect of the class',('caused:' + $KmcPublicIds['Challenge.Ability'])),
    @('a feature given by another order',('granted:' + [string]$ids.Invoke($null, [object[]]@('Order.Lion')))),@('a choice on file',('choice:' + $KmcPublicChoices.Order + ':1:' + $KmcPublicChosen.Sword)))
foreach ($at in $worlds) {
    foreach ($who in @('main','hire-0-pet','townsman')) { foreach ($thing in $things) {
        if ($at[0] -ceq 'PRE' -and $who -ceq 'hire-0-pet') { continue }
        Refuse $at[0] (Only-This $at[3] $who ('=>' + $thing[1])) "$($thing[0]) on $who, $($at[1])" { param($p) Add-ToWorld (& $at[2] $p) $who $thing[1] }
    } }
}
$people = @('main','hire-0','hire-0-pet','hire-1','hire-1-pet')
foreach ($at in $worlds) {
    # Left out, and read twice, each for itself: somebody who has to be there, with all that is recorded of him.
    foreach ($who in $(if ($at[0] -ceq 'PRE') { @('main') } elseif ($at[1] -ceq 'retrained') { @('main','hire-0','hire-1') } else { $people })) {
        $why = if ($at[1] -ceq 'warded' -and $who -cnotmatch 'pet$') { 'the wards are not on the units the run named$' } else { [regex]::Escape($at[3] + ': ' + $who + ' is not in it') + '$' }
        Refuse $at[0] $why "$who left out, $($at[1])" { param($p) $world = & $at[2] $p; $world.units = @($world.units | Where-Object { $_ -cne $who }) + 'townsman'; $world.held = @($world.held | Where-Object { $_.id -cne $who }) }
        Refuse $at[0] ([regex]::Escape($at[3] + ': its units were not each read once') + '$') "$who read twice, $($at[1])" { param($p) $world = & $at[2] $p; $world.units = @($world.units) + $who }
    }
    Refuse $at[0] 'not among the units$' "somebody with a thing of the mod who is not among the units, $($at[1])" { param($p) $world = & $at[2] $p; Add-ToWorld $world 'townsman' $things[0][1]; $world.units = @($world.units | Where-Object { $_ -cne 'townsman' }) }
    # The mounted controls by who may hold them, at this reading, whatever the last one says.
    $mounted = $at[1] -ceq 'refused'; $over = $at[1] -ceq 'retrained' -or $at[0] -ceq 'PRE'
    foreach ($who in @('main','hire-0','hire-0-pet','hire-1','hire-1-pet','townsman')) { foreach ($kind in $control.Keys) {
        if ($at[0] -ceq 'PRE' -and $who -cmatch '^hire') { continue }; if ($over -and $who -cmatch 'pet$') { continue }
        $may = -not $over -and ($who -ceq 'hire-1' -or $who -ceq 'hire-0') -and $kind -cin $(if ($mounted -and $who -ceq 'hire-0') { @('MountState','Dismount','MountedCharge') } else { @('MountState','MountCompanion') }); $thing = 'control:' + $control[$kind]
        $name = "$kind " + $(if ($may) { 'twice ' } else { '' }) + "on $who, $($at[1])"
        $why = if ($over -or $who -cin @('main','townsman')) { [regex]::Escape($at[3] + ': ' + $who + ', who is no Cavalier of this run, holds the mounted control ' + $control[$kind]) + '.*does not fit the run$' } elseif ($may) { [regex]::Escape($at[3] + ': ' + $who + ' has other things of the mod than it may: =>' + $thing) } else { Only-This $at[3] $who ('=>' + $thing) }
        Refuse $at[0] $why $name { param($p) $world = & $at[2] $p; if ($may) { $row = @($world.held | Where-Object { $_.id -ceq $who })[0]; $row.has = @($row.has | Where-Object { $_ -cne $thing }) + $thing }; Add-ToWorld $world $who $thing }
    } }
    # Each one he has to hold, taken away alone, while the last reading stays clean: only right after a load may it still be missing.
    if (-not $over -and $at[1] -cne 'loaded') { foreach ($who in @('hire-0','hire-1')) { foreach ($kind in $(if ($mounted -and $who -ceq 'hire-0') { @('MountState','Dismount','MountedCharge') } else { @('MountState','MountCompanion') })) {
        Refuse $at[0] ([regex]::Escape($at[3] + ': ' + $who + ' lacks the mounted control ' + $kind) + '$') "$who without $kind, $($at[1])" { param($p) $row = @((& $at[2] $p).held | Where-Object { $_.id -ceq $who })[0]; $row.has = @($row.has | Where-Object { $_ -cne ('control:' + $control[$kind]) }) }
    } } }
    # The source of a native feature: his own order's for a Cavalier, for a companion his own rider's, and nobody's for anybody else.
    if ($over) { continue }
    foreach ($row in @(@('hire-0','Order.Paw'),@('hire-0','Bond.RidingDog'),@('hire-0-pet','Order.Paw'),@('hire-0-pet','Bond.PawSelection'),@('hire-1','Order.Sword'),@('hire-1','Tactician.Feature'),@('hire-1-pet','Order.Sword'),@('hire-1-pet','Bond.Horse'),@('main','Bond.Progression'))) {
        $thing = 'granted:' + $KmcPublicIds[$row[1]]; Refuse $at[0] (Only-This $at[3] $row[0] ('=>' + $thing)) "a feature that $($row[1]) gave to $($row[0]), $($at[1])" { param($p) Add-ToWorld (& $at[2] $p) $row[0] $thing }
    }
    foreach ($key in @('Challenge.Ability','Challenge.Resource','Order.Sword.Challenge','Bond.Horse')) {
        $of = [regex]::Escape($at[3] + ': hire-0 has other things of the mod than it may: ')
        foreach ($how in @('missing','twice')) { Refuse $at[0] ($of + $(if ($how -ceq 'missing') { '<=' } else { '=>' }) + '[a-z]+:' + $KmcPublicIds[$key] + '(:[0-9/]+)?$') "$key $how on the human, $($at[1])" { param($p) $row = @((& $at[2] $p).held | Where-Object { $_.id -ceq 'hire-0' })[0]
            $its = @($row.has | Where-Object { $_ -cmatch ('^(fact|ability|pool):' + $KmcPublicIds[$key]) }); if ($its.Count -ne 1) { throw ($key + ' stands there ' + $its.Count + ' times') }
            $row.has = if ($how -ceq 'missing') { @($row.has | Where-Object { $_ -cne $its[0] }) } else { @($row.has) + $its } } } }
}
foreach ($who in @('main','hire-0','hire-1','hire-0-pet')) { foreach ($thing in @('Order.Paw.Ward.Will.Buff','Order.Paw.Ward.ToggleBuff')) {
    $one = 'buff:' + $KmcPublicIds[$thing]; Refuse 'REM' (Only-This 'the world at the refusal' $who ('=>' + $one)) "the ward over, and $thing still on $who" { param($p) Add-ToWorld $p.removal.refusal.world $who $one } } }
# The ward's reaction is the player's to switch on, and this run never does: its effect is out of place on everybody, warded or not.
foreach ($who in @('hire-0','hire-1','hire-1-pet')) { $one = 'buff:' + $KmcPublicIds['Order.Paw.Ward.ToggleBuff']; Refuse 'REM' (Only-This 'the world under the ward' $who ('=>' + $one)) "the reaction switched on for $who" { param($p) Add-ToWorld $p.removal.worldWithWard $who $one } }
# What gave a native feature, in the refusal against the world read with it: unit, source and as often as there.
$given = { param($p, $who, $key) @($p.removal.refusal.references | Where-Object { $_.EndsWith('[' + $who + '] has a fact granted by the KMC Cavalier ' + $key, [StringComparison]::Ordinal) }) }
Check (@(& $given $samples.REM.game.cavalierIsolatedCold.public 'hire-0' 'Progression').Count -gt 1 -and @(& $given $samples.REM.game.cavalierIsolatedCold.public 'hire-1' 'Bond.Progression').Count -eq 1) 'the accepted refusal names one source several times, and another one once'
foreach ($row in @(@('hire-1','Bond.Progression','Order.Paw'),@('hire-0','Progression','Order.Sword'),@('hire-0','Order.Sword','Order.Paw'),@('hire-1','Class','Bond.Progression'))) {
    $line = '[' + $row[0] + '] has a fact granted by the KMC Cavalier '; $off = [regex]::Escape('<=' + $row[0] + '|has a fact granted by the KMC Cavalier ' + $row[1]); $on = [regex]::Escape('=>' + $row[0] + '|has a fact granted by the KMC Cavalier ')
    $edit = { param($p, $act) $done = $false; $p.removal.refusal.references = @(foreach ($one in $p.removal.refusal.references) { if (-not $done -and $one.EndsWith($line + $row[1], [StringComparison]::Ordinal)) { $done = $true; & $act $one } else { $one } }); if (-not $done) { throw 'no such line' } }
    Refuse 'REM' ('^[^<=]*exactly what is there: ' + $off + '$') "a source left out of the refusal: $($row[1]) of $($row[0])" { param($p) & $edit $p { } }
    Refuse 'REM' ('^[^<=]*exactly what is there: ' + $on + [regex]::Escape($row[1]) + '$') "a source twice in the refusal: $($row[1]) of $($row[0])" { param($p) & $edit $p { param($one) $one; $one } }
    Refuse 'REM' ('exactly what is there: .*' + $on + [regex]::Escape($row[2])) "another source in the refusal: $($row[2]) for $($row[1]) of $($row[0])" { param($p) & $edit $p { param($one) $one.Substring(0, $one.Length - $row[1].Length) + $row[2] } }
    Refuse 'REM' ('exactly what is there: .*=>' + [regex]::Escape($row[0] + '-pet|has a fact granted by the KMC Cavalier ' + $row[1])) "the source of $($row[0]) named on his companion: $($row[1])" { param($p) & $edit $p { param($one) $one.Replace('[' + $row[0] + ']', '[' + $row[0] + '-pet]') } }
}
Refuse 'REM' ('exactly what is there: ' + [regex]::Escape('<=hire-1|has a fact granted by the KMC Cavalier Bond.Progression') + '$') 'a source in the world that the refusal does not name' { param($p) Add-ToWorld $p.removal.refusal.world 'hire-1' ('granted:' + $KmcPublicIds['Bond.Progression']) }
Refuse 'REM' (Only-This 'the world at the refusal' 'main' ('=>toggle:' + $KmcPublicIds['Order.Paw.Ward.Toggle'])) 'the ward over, and the lent toggle still on the main character' { param($p) $row = @($p.removal.refusal.world.held | Where-Object { $_.id -ceq 'main' })[0]; $row.has = @($row.has) + ('toggle:' + $KmcPublicIds['Order.Paw.Ward.Toggle']) }
Refuse 'REM' 'exactly what is there: <=hire-0.still shows .* action bar slot 3 [^,]*$' 'a stale slot on the human that the refusal leaves out' { param($p) $row = @($p.removal.refusal.world.held | Where-Object { $_.id -ceq 'hire-0' })[0]; $row.has = @($row.has) + ('bar:3:' + $KmcPublicIds['Order.Paw.Ward.Toggle']) }
Refuse 'REM' (Only-This 'the world at the refusal' 'main' ('=>bar:3:' + $KmcPublicIds['Challenge.Ability'])) 'a slot with an ability nobody lent him' { param($p) $row = @($p.removal.refusal.world.held | Where-Object { $_.id -ceq 'main' })[0]; $row.has = @($row.has) + ('bar:3:' + $KmcPublicIds['Challenge.Ability']) }
Refuse 'REM' 'not on the units' 'the ward buff on somebody the run did not name' { param($p) $world = $p.removal.worldWithWard; $world.units = @($world.units) + 'townsman'; $world.held = @($world.held) + [pscustomobject]@{ id = 'townsman'; has = @('buff:' + $KmcPublicIds['Order.Paw.Ward.Will.Buff']) } }
Refuse 'REM' (Only-This 'the world under the ward' 'hire-0-pet' ('=>toggle:' + $KmcPublicIds['Order.Paw.Ward.Toggle'])) 'the lent toggle where no ward stands' { param($p) $row = @($p.removal.worldWithWard.held | Where-Object { $_.id -ceq 'hire-0-pet' })[0]; $row.has = @($row.has) + ('toggle:' + $KmcPublicIds['Order.Paw.Ward.Toggle']) }
Refuse 'REM' 'not cast successfully' 'another ability under the name of the Will ward' { param($p) $p.removal.cast.abilityId = 'e76e0cda4da676941c99133c797f5d23' }
foreach ($s in @('PUB','COLD')) { Refuse $s 'another ability than its kind' 'a mounted control that is another ability' { param($p, $h) @($h.controlOwners | Where-Object unit -ceq 'hire-0')[0].facts[0].guid = '3af2b81f4d72bbb30501fa730fcdf36e' } }
Refuse 'COLD' 'by its identity' 'another class under the name of the Cavalier' { param($p) $p.sword.loaded.classIds = @($KmcPublicFighter + ':1') }
Refuse 'REM' 'now a Fighter 2' 'another class under the name of the Fighter' { param($p) $p.removal.sword.classIds = @($cavalier + ':2') }
Refuse 'COLD' 'lost featureIds' 'a feature replaced by another one of the same name' { param($p) $p.sword.loaded.featureIds = @('9' * 32 + ':1') + @($p.sword.loaded.featureIds | Select-Object -Skip 1) }
Refuse 'REM' 'exactly what is there: =>hire-1.has the KMC Cavalier pool Challenge[.]Resource$' 'a pool named twice' { param($p) $p.removal.refusal.references = @($p.removal.refusal.references) + 'character hire-1 [hire-1] has the KMC Cavalier pool Challenge.Resource' }
Refuse 'REM' 'exactly what is there: =>hire-1.carries the KMC Cavalier effect or ability Challenge[.]Ability$' 'an ability named twice' { param($p) $p.removal.refusal.references = @($p.removal.refusal.references) + 'character hire-1 [hire-1] carries the KMC Cavalier effect or ability Challenge.Ability' }
Refuse 'REM' 'exactly what is there: <=hire-1.has the KMC Cavalier fact Order[.]Paw[.]Ability2$' 'a feature the refusal leaves out' { param($p) $p.removal.refusal.references = @($p.removal.refusal.references | Where-Object { $_ -cnotmatch 'hire-1\].*Order\.Paw\.Ability2' }) }
Refuse 'REM' 'exactly what is there: <=hire-0.has the KMC Cavalier pool Tactician[.]Resource$' 'a pool the refusal leaves out' { param($p) $p.removal.refusal.references = @($p.removal.refusal.references | Where-Object { $_ -cnotmatch 'pool Tactician' }) }
Refuse 'REM' 'another reason' 'a refusal for combat beside the content' { param($p) $p.removal.refusal.reasons = @('The party is in combat; end the encounter first.') + @($p.removal.refusal.reasons) }
Refuse 'REM' 'another reason' 'a world that was not ready' { param($p) $p.removal.refusal.worldReasons = @('Saving is not allowed right now; retry when the game allows a manual save.') }
Refuse 'REM' 'exactly what is there: =>main.still shows "Dodge".*, <=main.still shows "CavalierPawWardReactionToggle"' 'a kept slot under another name' { param($p) $p.removal.refusal.references = @($p.removal.refusal.references | ForEach-Object { $_.Replace('still shows "CavalierPawWardReactionToggle"','still shows "Dodge"') }) }
Refuse 'REM' 'controls.rejected' 'a mount request that was rejected first' { param($p) $p.removal.controls.rejected = 1 }
Refuse 'REM' 'switchOff.active' 'the manager that calls the mod off during the open level' { param($p) $p.removal.openLevel.switchOff.active = $false }
Refuse 'REM' 'switchOff.setting' 'a manager setting left off after the refusal' { param($p) $p.removal.openLevel.switchOff.setting = $false }
Refuse 'REM' 'switchOff.active' 'a mod the manager still calls on at the end' { param($p) $p.removal.switchOff.active = $true }
Refuse 'REM' 'not the one of this candidate' 'a list of identities without the Will ward use' { param($p) $p.removal.registered = @($p.removal.registered | Where-Object { $_ -cne '81b4ed99145b35d86b933c1410d50ea4' }) }
Refuse 'REM' 'not the one of this candidate' 'a list with one identity changed for another' { param($p) $p.removal.registered = @($p.removal.registered | ForEach-Object { if ($_ -ceq '81b4ed99145b35d86b933c1410d50ea4') { '81b4ed99145b35d86b933c1410d50ea5' } else { $_ } }) }
Check ((Get-KmcPublicRegistry $samples.REM.game.cavalierIsolatedCold.public.removal.registered) -ceq $KmcPublicRegistry) ('the pinned list of identities is the one of the compiled product: ' + (Get-KmcPublicRegistry $samples.REM.game.cavalierIsolatedCold.public.removal.registered))
Refuse 'REM' 'not the one of this candidate' 'a list of identities without the Riding Dog' { param($p) $p.removal.registered = @($p.removal.registered | Where-Object { $_ -cne 'b7a14f25d3c94e0d8e6f1a2c5d90e431' }) }
Refuse 'REM' 'lacks belongingsBefore' 'nothing on record of what retraining costs' { param($p) $p.removal.PSObject.Properties.Remove('belongingsBefore') }
Refuse 'REM' 'did not stand once on the main character and its caster: hire-0' 'a ward that missed the main character' { param($p) $p.removal.wards = @($p.removal.wards | Where-Object { $_ -cnotmatch '^main' }) }
Refuse 'REM' 'lacks barFilling' 'no toggle on the bar, and no word why' { param($p) $p.removal.barWithWard = @() }
Refuse 'REM' 'accepted is not False$' 'an accepted removal with Cavaliers' { param($p) $p.removal.refusal.accepted = $true }
Refuse 'REM' 'name the Cavalier' 'one Cavalier not named' { param($p) $p.removal.refusal.references = @($p.removal.refusal.references | Where-Object { $_ -cnotmatch 'hire-1\] has Cavalier' }) }
Refuse 'REM' 'name the companion' 'one companion not named' { param($p) $p.removal.refusal.references = @($p.removal.refusal.references | Where-Object { $_ -cnotmatch 'hire-0-pet\] is' }) }
Refuse 'REM' 'exactly what is there: <=main.still shows [^<>]*$' 'a kept slot not named' { param($p) $p.removal.refusal.references = @($p.removal.refusal.references | Where-Object { $_ -cnotmatch '\[main\]' }) }
Refuse 'REM' 'kept slot' 'a slot named that is empty' { param($p) $p.removal.barAfterWard = @() }
Refuse 'REM' '^Public Cavalier run: (refusal[.])?mounted is not True$' 'a dismounted pair' { param($p) $p.removal.refusal.mounted = $false }
Refuse 'REM' 'wrote or changed' 'a save written by the refusal' { param($p) $p.removal.refusal.filesAfter | Add-Member 'Manual_2_KMC_CLEANUP.zks' ('2' * 64) }
Refuse 'REM' 'levelAfterCancel' 'a canceled level that was kept' { param($p) $p.removal.openLevel.levelAfterCancel = 2 }
Refuse 'REM' 'rebuilt' 'one character not retrained' { param($p) $p.removal.retrainedHalfling = @() }
Refuse 'REM' 'keeps ofMod' 'a feature left on a Fighter' { param($p) $p.removal.sword.ofMod = @('CavalierMountHorse:1') }
Refuse 'REM' 'keeps bar' 'a slot left on a Fighter' { param($p) $p.removal.paw.bar = @('1:CavalierPawWardAbility') }
Refuse 'REM' 'found clean' 'a cleanup save that names the mod' { param($p) $p.removal.cleanup.hits = @('a6e90935') }
Refuse 'REM' 'found clean' 'a cleanup save that was not checked' { param($p) $p.removal.cleanup.state = 'Unconfirmed' }
Refuse 'REM' 'not the declared one' 'a cleanup save of another campaign' { param($p) $p.removal.cleanup.gameId = [Guid]::NewGuid().ToString() }
Refuse 'REM' 'own memory' 'a bar that forgot the lent toggle' { param($p) foreach ($unit in $p.removal.memoryAfter) { if ($unit[0] -ceq 'main') { $unit[1][1] = @() } } }
Refuse 'REM' 'not read once' 'a bar that was not read after the save' { param($p) $p.removal.memoryAfter = @($p.removal.memoryAfter | Select-Object -Skip 1) }
# What a correct run may look like on another player's machine.
function Accept([string]$Sample, [string]$Note, [string]$Name, [scriptblock]$Alter) {
    $request = Copy-Record $samples[$Sample].request; $game = Copy-Record $samples[$Sample].game; $holder = if ($null -ne $game.PSObject.Properties['cavalierIsolatedCreate']) { $game.cavalierIsolatedCreate } else { $game.cavalierIsolatedCold }
    & $Alter $holder.public $game; $why = Why { Assert-KmcPublicGame $request $game $producers[$Sample] }; $notes = $script:KmcPublicNotes -join ' | '
    Check ($why -ceq '' -and (($Note -ceq '' ) -or $notes -cmatch $Note)) ("$Sample accepted: $Name" + $(if ($why) { ', but: ' + $why } elseif ($Note) { ' (' + $notes + ')' } else { '' }))
}
Accept 'REM' 'automatic filling off' 'a bar that takes nothing by itself' { param($p) $p.removal.barWithWard = @(); $p.removal.barAfterWard = @(); $p.removal | Add-Member barFilling $false -Force; $p.removal.refusal.references = @($p.removal.refusal.references | Where-Object { $_ -cnotmatch '\[main\]' }) ; foreach ($world in @($p.removal.worldWithWard,$p.removal.refusal.world)) { foreach ($row in $world.held) { $row.has = @($row.has | Where-Object { $_ -cnotmatch '^bar:' }) }; $world.held = @($world.held | Where-Object { @($_.has).Count -ne 0 }) } }
Accept 'REM' '' 'an allied stranger of the map within the ward' { param($p) $p.removal.wards = @($p.removal.wards) + 'townsman:CavalierPawWardWillBuff'; $p.removal.worldWithWard.units = @($p.removal.worldWithWard.units) + 'townsman'; $p.removal.worldWithWard.held = @($p.removal.worldWithWard.held) + [pscustomobject]@{ id = 'townsman'; has = @('buff:' + $KmcPublicIds['Order.Paw.Ward.Will.Buff']) } }
Accept 'REM' '' 'bars read in another order, with an ability placed during the save' { param($p) $later = @($p.removal.memoryAfter); [Array]::Reverse($later); $later[0][1][0] = @($later[0][1][0]) + ('9' * 32); $p.removal.memoryAfter = $later }
Accept 'PUB' '' 'an unproved window that is still open with the level of the human in it' { param($p, $g) $stuck = $script:stuck; foreach ($name in @('problem','stillOpen')) { $p.classRows | Add-Member $name $stuck.$name -Force }; $g.currentGameMode = 'FullScreenUi' }
# The favored class beside the mod that has them (the offline world has none): the record of a run with it, then altered.
$favored = {
    param($p) $p.mods = @($p.mods) + 'ZFavoredClass'; $state = Copy-Record $p.paw.switch[2]; $during = Copy-Record $state; $during.ofMod = @($during.ofMod) + 'CavalierFavoredClassProgression:1' + 'CavalierFavoredClassSelection:1'
    $names = @(@('1','Favored Class - Alchemist'),@('own','Favored Class - Cavalier'),@('2','Favored Class - Fighter')); $listed = @($names | ForEach-Object { [pscustomobject]@{ id = $(if ($_[0] -ceq 'own') { $KmcPublicFavored.entry } else { $_[0] * 32 }); name = $_[1]; prestige = $false } })
    $p | Add-Member favoredLists @(@('list','halfElf','eclectic') | ForEach-Object { [pscustomobject]@{ id = $KmcPublicFavored[$_]; name = $_; listed = @(Copy-Record $listed) } }) -Force
    $p.paw | Add-Member favored ([pscustomobject]@{ former = 'FavoredClassAlchemistClassProgression'; before = $state; after = (Copy-Record $state); during = $during; offered = @([pscustomobject]@{ feature = $KmcPublicFavored.hitPoint; name = 'hp' },[pscustomobject]@{ feature = $KmcPublicFavored.partialRank; name = 'half' }); hitPoints = 11; reward = $KmcPublicFavored.hitPoint; rank = 1; hitPointsAfter = 12 }) -Force
}
Accept 'PUB' '' 'the Cavalier taken as a favored class and given back' $favored
foreach ($row in @(@('without the mod','an entry without the mod that has the lists',{ param($p) $p.mods = @($p.mods | Where-Object { $_ -cne 'ZFavoredClass' }) }),
        @('not recorded: list','no list',{ param($p) $p.favoredLists = @() }),
        @('not recorded: halfElf','no second list of the half-elf',{ param($p) $p.favoredLists = @($p.favoredLists[0],$p.favoredLists[2]) }),
        @('not recorded: eclectic','no list of the eclectic trait',{ param($p) $p.favoredLists = @($p.favoredLists[0],$p.favoredLists[1]) }),
        @('list halfElf .* not the native one with the class in it once','the second list of the half-elf with the fighter and without the Cavalier',{ param($p) $l = $p.favoredLists[1]; $l.listed = @($l.listed[0],$l.listed[2]) }),
        @('list eclectic .* not the native one with the class in it once','another list with the Cavalier twice',{ param($p) $l = $p.favoredLists[2]; $l.listed = @($l.listed[0],$l.listed[1],$l.listed[1],$l.listed[2]) }),
        @('in its place by name','the entry at the end of the list',{ param($p) $l = $p.favoredLists[0]; $l.listed = @($l.listed[0],$l.listed[2],$l.listed[1]) }),
        @('exactly the general rewards','a racial reward offered',{ param($p) $p.paw.favored.offered = @($p.paw.favored.offered) + [pscustomobject]@{ feature = '9' * 32; name = 'speed' } }),
        @('did not arrive','no hit point',{ param($p) $p.paw.favored.hitPointsAfter = 11 }),
        @('something else of the mod','the order gone with it',{ param($p) $p.paw.favored.during.ofMod = @($p.paw.favored.during.ofMod | Where-Object { $_ -cne 'CavalierOrderPawProgression:1' }) }),
        @('does not end where it began','the reward kept',{ param($p) $p.paw.favored.after = Copy-Record $p.paw.favored.during }))) {
    $change = $row[2]; Refuse 'PUB' $row[0] $row[1] { param($p) & $favored $p; & $change $p }.GetNewClosure()
}
Accept 'PUB' '' 'an unproved window that closed' { param($p) $p.classRows | Add-Member problem 'window rows: x' -Force }
Accept 'PUB' '' 'creation remains qualified when the stock row was missing' { param($p) $p.classRows.PSObject.Properties.Remove('stock') }
# Every alignment and every save, put in everywhere the choice shows.
$taken = @($samples.COLD.game.cavalierIsolatedCold.public.sword.builder[0].choices | Where-Object { $_ -cmatch '^CavalierHonor' } | ForEach-Object { $_.Split('=')[1] })
foreach ($name in @($KmcPublicHonor.Keys) + @($KmcPublicHonorSave.Keys)) {
    $table = if ($KmcPublicHonor.Contains($name)) { $KmcPublicHonor } else { $KmcPublicHonorSave }; $was = @($taken | Where-Object { $table.Contains($_) })[0]
    $text = (ConvertTo-Json $samples.COLD.game -Depth 30 -Compress).Replace($was, $name).Replace($table[$was], $table[$name]) | ConvertFrom-Json; $public = $text.cavalierIsolatedCold.public
    foreach ($row in @($public.sword.advanced)) { $sorted = [string[]]@($row.ofMod); [Array]::Sort($sorted, [StringComparer]::Ordinal); $row.ofMod = $sorted }
    $why = Why { Assert-KmcPublicGame (Copy-Record $samples.COLD.request) $text $producers.COLD }; Check ($why -ceq '') ("COLD accepted with $name" + $(if ($why) { ': ' + $why } else { '' }))
}
Accept 'COLD' '' 'a class skill another mod adds on load' { param($p) $p.sword.loaded.skills = @($p.sword.loaded.skills) + 'SkillPerception' }
Accept 'COLD' 'nothing is shown about its slots' 'a feature of another mod that joins on load' { param($p) $p.sword.loaded.features = @($p.sword.loaded.features) + 'KMG_ExpandedSummoning_AlignmentMode_Feature:1'; $p.sword.loaded.featureIds = @($p.sword.loaded.featureIds) + ('9' * 32 + ':1') }
Refuse 'COLD' 'lost featureIds: 9{32}:1$' 'a feature of another mod that does not come back' { param($p, $h, $g, $r, $pr) $saved = $pr.cavalierIsolatedCreate.public.saved.sword; $saved.featureIds = @($saved.featureIds) + ('9' * 32 + ':1') }
# The companion's native rank names the bond of his own rider, as often as the game records it; a control that is not there yet is no fault here.
Accept 'REM' '' 'features of a companion that his own rider''s bond gave, one of them twice' { param($p) foreach ($one in @(@('hire-0-pet','Bond.Progression'),@('hire-0-pet','Bond.Progression'),@('hire-1-pet','Order.Paw'))) { foreach ($world in @($p.world,$p.removal.worldWithWard,$p.removal.refusal.world)) { Add-ToWorld $world $one[0] ('granted:' + $KmcPublicIds[$one[1]]) }
    $p.removal.refusal.references = @($p.removal.refusal.references) + ('character x [' + $one[0] + '] has a fact granted by the KMC Cavalier ' + $one[1]) } }
Accept 'REM' '' 'a Horse of the map without a thing of the mod, and mounted controls not given yet' { param($p) $p.world.units = @($p.world.units) + 'townsman'; foreach ($row in $p.world.held) { $row.has = @($row.has | Where-Object { $_ -cnotmatch '^control:' }) } }
foreach ($row in @(@('REM','hire-0',{ param($p) $p.removal.refusal.world },'Dismount|MountedCharge|MountState'),@('REM','hire-1',{ param($p) $p.removal.refusal.world },'MountCompanion|MountState'),@('REM','hire-0',{ param($p) $p.removal.worldWithWard },'MountCompanion|MountState'),@('COLD','hire-0',{ param($p) $p.worldAdvanced },'MountCompanion|MountState'))) {
    $has = @(@((& $row[2] $samples[$row[0]].game.cavalierIsolatedCold.public).held | Where-Object { $_.id -ceq $row[1] })[0].has | Where-Object { $_ -cmatch '^control:' } | ForEach-Object { $one = $_.Substring(8); @($control.Keys | Where-Object { $control[$_] -ceq $one }) } | Sort-Object)
    Check (($has -join '|') -ceq $row[3]) ("the accepted record of $($row[0]) has the controls the product's own policy gives $($row[1]): " + ($has -join '|')) }
Check ([CavalierChassisProbe]::PublicNoFilling -cmatch 'plays through') ('REM with the automatic filling off: ' + [CavalierChassisProbe]::PublicNoFilling)
Refuse 'REM' 'other saves' 'a third save' { param($p) $p.files | Add-Member 'Auto_2.zks' ('3' * 64) }
$failed = Copy-Record $samples.PUB.game; $failed.status = 'FAIL'; Check ((Why { Assert-KmcPublicGame $samples.PUB.request $failed $null }) -cmatch 'no failure') 'a failed run without a failure is refused'
$failed.errors = @('x'); Check ((Why { Assert-KmcPublicGame $samples.PUB.request $failed $null }) -ceq '') 'a failed run with its failure is recorded as it is'
# The class rows are never counted as shown when they were not.
function Rows([scriptblock]$Alter) { $public = Copy-Record $samples.PUB.game.cavalierIsolatedCreate.public; & $Alter $public.classRows; return (Get-KmcPublicRows $public) }
$shown = @((Rows { param($r) $r | Add-Member problem 'window rows: x' }), (Rows { param($r) $r.afterLateClick = $cavalier }), (Rows { param($r) $r.rowsAfter = @($r.rows) }), (Rows { param($r) $r.rowsAfter = @($r.rowsAfter | Where-Object { $_ -cne $r.fighter }) }), (Rows { param($r) $r.rows = @($r.rowsAfter) }), (Rows { param($r) $r.PSObject.Properties.Remove('rowsAfter') }))
Check (@($shown | Where-Object { $_ -cnotmatch '^not shown: ' }).Count -eq 0 -and (Rows { }) -ceq 'proved') 'the class rows are reported as not shown for each way they can fail, apart from the verdict'
foreach ($sampleId in 'PUB','BASE') {
    $verdict = Get-KmcPublicRows $samples[$sampleId].game.cavalierIsolatedCreate.public
    Check ($verdict -ceq 'proved') "$sampleId has stock, class, replacement and withdrawal observations on one level ($verdict)"
}
$loaded = $samples.COLD.game.cavalierIsolatedCold.public
Check ((Get-KmcPublicColdRows $loaded) -ceq 'proved') ('COLD has the same observations on the loaded human (' + (Get-KmcPublicColdRows $loaded) + ')')
Check ((Get-KmcPublicRows $loaded) -cne 'proved') 'the rows of the loaded human are not taken for those of a saved one'
$loaded = Copy-Record $loaded; $loaded.sword.loaded.id = 'hire-1'
Check ((Get-KmcPublicColdRows $loaded) -cmatch '^not shown: ') 'the rows of somebody else prove nothing about the loaded human'
foreach ($bad in @(
    { param($r) $r.PSObject.Properties.Remove('stock') },
    { param($r) $r | Add-Member stillOpen ([pscustomobject]@{ shown = $true }) },
    { param($r) $r.opened.controller = 'OtherWindow' },
    { param($r) $r.take.actor = 'another-unit' },
    { param($r) $r.replace.ownLevel = $false },
    { param($r) $r.take.phase = 'Race' },
    { param($r) $r.take.shown = $false },
    { param($r) $r.stock.visible += $r.cavalier; $r.rows = $r.stock.visible },
    { param($r) $r.take.candidates.creation = $r.take.candidates.level; $r.take.candidates.level = @($r.fighter) },
    { param($r) $r.stock.selected = $r.fighter },
    { param($r) $r.take.selected = $null },
    { param($r) $r.replace.target = $r.cavalier },
    { param($r) $r.late.after = $r.cavalier },
    { param($r) $r.late.offered = $true },
    { param($r) $r.late.clickable = $false },
    { param($r) $r.late.retained = $r.fighter },
    { param($r) $r.late.beforeClick = $null },
    { param($r) $r.redrawn.selected = $r.cavalier },
    { param($r) $r.redrawn.visible += $r.cavalier; $r.redrawn.candidates.level += $r.cavalier; $r.rowsAfter = $r.redrawn.visible },
    { param($r) $r.withdrawn = 'true' },
    { param($r) $r.readyFrames[3] = $r.readyFrames[2] },
    { param($r) $r.stock.frame = $r.take.frame },
    { param($r) $r.redrawFrames = @($r.redrawn.frame) },
    { param($r) $r.redrawFrames[0] = [string]$r.redrawFrames[0] },
    { param($r) $r.before.inSetup = $true },
    { param($r) $r.PSObject.Properties.Remove('before') },
    { param($r) $r | Add-Member tabClick $r.opened })) {
    Check ((Rows $bad) -cmatch '^not shown: ') ('unproved UI observation refused: ' + [string]$bad)
}
foreach ($pair in @(@('PUB','05'),@('PUB','06'),@('PUB','07'),@('PUB','08'),@('PUB','09'),@('PUB','10'),@('BASE','03'),@('BASE','04'))) {
    $old = $samples[$pair[0]]
    $id = $old.request.runId.Replace('-01','-' + $pair[1])
    $fresh = (ConvertTo-Json -InputObject $old -Depth 30 -Compress).Replace($old.request.runId,$id) | ConvertFrom-Json
    $why = Why { Assert-KmcPublicGame $fresh.request $fresh.game $null }
    Check ($why -ceq '' -and (Get-KmcPublicPlannedScenario $id) -ceq $old.request.scenario) ("fresh creation record $id " + $why)
    $fresh.game.cavalierIsolatedCreate.public.saved.paw.skillGrants.SkillLoreNature = 2
    Check ((Why { Assert-KmcPublicGame $fresh.request $fresh.game $null }) -cmatch 'class skill') ("exact class skill counts on $id")
}
foreach ($suffix in '03','04') {
    foreach ($name in 'public-cold','removal') {
        $current = "cav08-$name-$suffix"
        Check ((Test-KmcPublicProducer "cavalier-$name" 'cav08-public-create-05' $current) -and
            (Test-KmcPublicProducer "cavalier-$name" 'cav08-public-create-06' $current) -and
            (Test-KmcPublicProducer "cavalier-$name" 'cav08-public-create-07' $current) -and
            (Test-KmcPublicProducer "cavalier-$name" 'cav08-public-create-08' $current) -and
            (Test-KmcPublicProducer "cavalier-$name" 'cav08-public-create-09' $current) -and
            (Test-KmcPublicProducer "cavalier-$name" 'cav08-public-create-10' $current) -and
            !(Test-KmcPublicProducer "cavalier-$name" 'cav08-public-create-11' $current) -and
            !(Test-KmcPublicProducer "cavalier-$name" 'cav08-public-create-04' $current) -and
            !(Test-KmcPublicProducer "cavalier-$name" 'cav08-public-create-05' "cav08-$name-02")) ("same batch on $current")
    }
    Check ((Test-KmcPublicProducer 'cavalier-removal-absent' "cav08-removal-$suffix" "cav08-removal-absent-$suffix") -and
        !(Test-KmcPublicProducer 'cavalier-removal-absent' 'cav08-removal-01' "cav08-removal-absent-$suffix") -and
        !(Test-KmcPublicProducer 'cavalier-removal-absent' "cav08-removal-$suffix" 'cav08-removal-absent-02')) ("same removal batch $suffix")
    Check ((Test-KmcPublicProducer 'cavalier-public-pre' 'cavalier-create-ac9ecd65-live-1' "cav08-public-pre-$suffix") -and
        (Test-KmcPublicProducer 'cavalier-mammoth-cold' "cav08-mammoth-save-$suffix" "cav08-mammoth-cold-$suffix") -and
        !(Test-KmcPublicProducer 'cavalier-mammoth-cold' 'cav08-mammoth-save-02' "cav08-mammoth-cold-$suffix")) ("matched PRE and Mammoth $suffix")
}
Check ((Test-KmcPublicProducer 'cavalier-public-cold' 'cav08-public-create-08' 'cav08-public-cold-05') -and
    !(Test-KmcPublicProducer 'cavalier-public-cold' 'cav08-public-create-01' 'cav08-public-cold-05') -and
    !(Test-KmcPublicProducer 'cavalier-removal' 'cav08-public-create-08' 'cav08-public-cold-05')) 'the spare load run reads only the current creations'
foreach ($forbidden in 'cav08-public-create-03','cav08-public-create-11','cav08-public-cold-06','cav08-public-pre-05','cav08-removal-05','cav08-mammoth-cold-05') {
    Check ((Get-KmcPublicPlannedScenario $forbidden) -ceq '') ("undeclared $forbidden")
}
# End window checks

# ---- Requests: the declared run ids and sources, here and in the product.
function Admitted($Request) { $errors = [Collections.Generic.List[string]]::new(); $type = $kmc.GetType('KingmakerMountedCombat.Diagnostics.RuntimeRequest'); $flags = [Reflection.BindingFlags]'Instance,Static,NonPublic,Public'
    $object = [Newtonsoft.Json.JsonConvert]::DeserializeObject((ConvertTo-Json $Request -Depth 8), $type); [void]$type.GetMethod('ValidateLegacyNoSaveRequest', $flags).Invoke($object, @(,$errors)); return @($errors) }
[void][Reflection.Assembly]::LoadFrom((Join-Path $managed 'Newtonsoft.Json.dll'))
foreach ($name in $samples.Keys) {
    $request = Copy-Record $samples[$name].request; $said = @(Admitted $request)
    # PRE alone is pinned to one real save, which the offline play cannot have.
    if ($name -ceq 'PRE') { if ($said.Count -eq 0) { Check $false 'PRE with another save' }; $request.cavalierCold.manual.sha256 = $KmcPublicOlderSha256; $said = @(Admitted $request) + @(Why { Assert-KmcPublicRequest $request } | Where-Object { $_ }) }
    Check ($said.Count -eq 0) ("the product admits the request of $name" + $(if ($said.Count) { ': ' + $said[0] } else { '' }))
    foreach ($run in @('cav08-public-create-03','cavalier-public-1','cav08-removal-absent-01')) { $other = Copy-Record $request; $other.runId = $run; if (@(Admitted $other).Count -eq 0 -or (Why { Assert-KmcPublicRequest $other }) -ceq '') { Check $false "$name under run id $run" } }
}
foreach ($alter in @({ param($c) $c.producerRunId = 'cav08-public-base-01' }, { param($c) $c.manual.sha256 = 'x' }, { param($c) $c.manual.fileName = 'Auto_1.zks' }, { param($c) $c.pawPetId = $c.petId }, { param($c) $c.ownerId = '' }, { param($c) $c.manual.gameId = [Guid]::Empty.ToString() }, { param($c) $c.manual.length = 0 })) {
    $request = Copy-Record $samples.REM.request; & $alter $request.cavalierCold; Check (@(Admitted $request).Count -ne 0 -and (Why { Assert-KmcPublicRequest $request }) -cne '') ('the product and the request reader refuse' + ([string]$alter).Replace('param($c)', '').TrimEnd())
}
Check ((Get-KmcPublicPlannedScenario 'CAV08-PUBLIC-CREATE-01') -ceq '' -and (Get-KmcPublicPlannedScenario '') -ceq '' -and @(Get-KmcPublicScenarios | Where-Object { (Get-KmcCavalierPlannedScenario ('cav08-' + $_.Substring(9) + '-01')) -cne $_ }).Count -eq 0) 'every public scenario has its declared, case-sensitive run ids'

# ---- The private candidate, on a small repository with the same history: reviewed source, the switch commit, and main without either.
$repo = Join-Path $lab 'repo'; $file = Join-Path $repo $KmcPublicSwitchFile; [void][IO.Directory]::CreateDirectory((Split-Path $file))
# Whoever runs this may have told git by GIT_DIR, GIT_INDEX_FILE and the like to work elsewhere, or have hooks: this small repository knows nothing of them.
function In-Repo {
    $ErrorActionPreference = 'Continue'; $told = @(Get-ChildItem Env: | Where-Object { $_.Name -like 'GIT_*' }); foreach ($one in $told) { Remove-Item -LiteralPath ('Env:' + $one.Name) }
    try { $out = & git.exe -C $repo -c core.autocrlf=false -c core.fsmonitor=false -c ('core.hooksPath=' + (Join-Path $repo 'no-hooks')) -c user.name=gate -c user.email=gate@invalid -c commit.gpgsign=false @args 2>$null; $code = $LASTEXITCODE }
    finally { foreach ($one in $told) { Set-Item -LiteralPath ('Env:' + $one.Name) -Value $one.Value } }
    if ($code -ne 0) { throw ('git ' + ($args -join ' ')) }; return $out
}
function Put-Switch([string]$Value, [string]$Extra = '') { [IO.File]::WriteAllText($file, "class A {`r`n" + ($KmcPublicSwitchLine -f $Value) + "`r`n}`r`n" + $Extra) }
function Commit([string]$Message) { [void](In-Repo add -A); [void](In-Repo commit -q -m $Message); return (In-Repo rev-parse HEAD) }
$dlls = @{}
foreach ($value in @('true','false','Other()')) {
    $code = 'namespace KingmakerMountedCombat.Integration { internal class CavalierClassService { internal static readonly bool OfferedInOrdinaryPlay = ' + $value + '; internal static readonly int Number = 3; static bool Other() { return true; } static bool Read() { return OfferedInOrdinaryPlay; } } }'
    $path = Join-Path $lab ($value.Substring(0, 4) + '\KingmakerMountedCombat.dll'); [void][IO.Directory]::CreateDirectory((Split-Path $path)); Add-Type -TypeDefinition $code -OutputAssembly $path -OutputType Library; $dlls[$value] = $path
}
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
function New-Package([string]$Dll) { $zip = Join-Path $lab ([Guid]::NewGuid().ToString('N') + '.zip'); $archive = [IO.Compression.ZipFile]::Open($zip, 'Create'); try { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $Dll, 'KingmakerMountedCombat/KingmakerMountedCombat.dll') } finally { $archive.Dispose() }; return $zip }
$install = $probeLayout.kingmakerInstallDir
Check ((Read-KmcPublicSwitch ([IO.File]::ReadAllBytes($dlls['true'])) $install) -and -not (Read-KmcPublicSwitch ([IO.File]::ReadAllBytes($dlls['false'])) $install) -and (Why { Read-KmcPublicSwitch ([IO.File]::ReadAllBytes($dlls['Other()'])) $install }) -cmatch 'unknown way') 'the switch is read from the DLL itself: on, off, and refused when it is set in any other way'
$source = [regex]::Match([IO.File]::ReadAllText((Join-Path $repoRoot $KmcPublicSwitchFile)), '(?m)^ *internal static readonly bool OfferedInOrdinaryPlay = (true|false);\r?$')
Check ($source.Success -and (Read-KmcPublicSwitch ([IO.File]::ReadAllBytes($dll)) $install) -eq ($source.Groups[1].Value -ceq 'true') -and $source.Value.TrimEnd("`r") -ceq ($KmcPublicSwitchLine -f $source.Groups[1].Value)) ('the built product has the switch of its source, ' + $source.Groups[1].Value + ', on the line the launcher expects')
[void](In-Repo init -q -b reviewed --template= .); Put-Switch 'false'; [void](Commit 'reviewed'); [void](In-Repo branch main); [void](In-Repo update-ref refs/remotes/origin/main HEAD)
$state = @{ dll = 'true'; commit = $null; branch = $null }
function Candidate([scriptblock]$Change, [string]$Alias) {
    [void](In-Repo checkout -q --detach main); & $Change; $head = In-Repo rev-parse HEAD; $branch = if ($Alias) { $Alias } else { 'codex/mounted-combat-cavalier-sprint08-' + $head.Substring(0, 8) }
    [void](In-Repo checkout -q -B $branch); $package = New-Package $dlls[$state.dll]
    $manifest = [pscustomobject]@{ commit = $(if ($state.commit) { $state.commit } else { $head }); branch = $branch; dllSha256 = (Get-KmcSha256 $dlls[$state.dll]) }
    return (Why { Assert-KmcPublicCandidate $repo $package $manifest $install })
}
$why = Candidate { Put-Switch 'true'; [void](Commit 'switch') } ''; Check ($why -ceq '') ('the launcher admits the private candidate' + $(if ($why) { ': ' + $why } else { '' }))
Check ((Candidate { } '') -cmatch 'not exactly|cannot be read|exactly one parent') 'refused: the reviewed source without the switch commit'
Check ((Candidate { Put-Switch 'true' "// more`r`n"; [void](Commit 'switch') } '') -cmatch 'not exactly the public switch') 'refused: a switch commit that changes a second line'
Check ((Candidate { Put-Switch 'true'; [IO.File]::WriteAllText((Join-Path $repo 'other.txt'), 'x'); [void](Commit 'switch') } '') -cmatch 'not exactly the public switch') 'refused: a switch commit that changes a second file'
Check ((Candidate { Put-Switch 'true'; [void](Commit 'switch'); [IO.File]::WriteAllText((Join-Path $repo 'other.txt'), 'x'); [void](Commit 'later') } '') -cmatch 'not exactly the public switch') 'refused: a commit after the switch'
Check ((Candidate { Put-Switch 'true'; [void](Commit 'switch') } 'codex/mounted-combat-cavalier-sprint08-00000000') -cmatch 'run alias') 'refused: the alias of another commit'
Check ((Candidate { Put-Switch 'true'; [void](Commit 'switch') } 'codex/kmc-cav-08-scenarios') -cmatch 'run alias') 'refused: a development branch'
$state.dll = 'false'; Check ((Candidate { Put-Switch 'true'; [void](Commit 'switch') } '') -cmatch 'switch off') 'refused: a package built before the switch'; $state.dll = 'true'
$state.commit = 'e' * 40; Check ((Candidate { Put-Switch 'true'; [void](Commit 'switch') } '') -cmatch 'not built from this commit') 'refused: a package of another commit'; $state.commit = $null
$why = Candidate { Put-Switch 'true'; [void](Commit 'switch'); [void](In-Repo update-ref refs/remotes/origin/main HEAD) } ''; [void](In-Repo update-ref refs/remotes/origin/main main); Check ($why -cmatch 'is on main') 'refused: a candidate that is on main'
$why = Candidate { [void](In-Repo checkout -q --detach main); [IO.File]::WriteAllText((Join-Path (Split-Path $file) 'B.cs'), 'bool OfferedInOrdinaryPlay  =  true;'); [void](Commit 'elsewhere'); [void](In-Repo update-ref refs/remotes/origin/main HEAD); [void](In-Repo checkout -q --detach main); Put-Switch 'true'; [void](Commit 'switch') } ''; [void](In-Repo update-ref refs/remotes/origin/main main); Check ($why -cmatch 'on in main') 'refused: the switch on anywhere in main'
# Since 0.3.0 main itself offers the class: the candidate is then any commit beyond main with the same one switch, and everything else is asked as before.
function Released([scriptblock]$Main, [scriptblock]$Beyond, [string]$Alias = '') {
    try { return (Candidate { Put-Switch 'true'; if ($Main) { & $Main }; [void](Commit 'released'); [void](In-Repo update-ref refs/remotes/origin/main HEAD); & $Beyond } $Alias) } finally { [void](In-Repo update-ref refs/remotes/origin/main main) }
}
$work = { [IO.File]::WriteAllText((Join-Path $repo 'other.txt'), 'work'); [void](Commit 'work') }; $beside = Join-Path (Split-Path $file) 'B.cs'
# Whoever runs git may have these set. They are written into this small repository's own file by its name: GIT_CONFIG would lead a plain 'git config' into somebody else's.
$odd = Join-Path $repo '.git\config'; foreach ($set in @('grep.lineNumber','true'), @('grep.column','true'), @('color.ui','always'), @('diff.noprefix','true')) { [void](In-Repo config --file $odd $set[0] $set[1]) }
$why = Released $null $work; Check ($why -ceq '') ('the launcher admits a commit beyond a main that offers the class' + $(if ($why) { ': ' + $why } else { '' }))
$why = Candidate { Put-Switch 'true'; [void](Commit 'switch') } ''; Check ($why -ceq '') ('the launcher admits the switch commit before a main without the class, whatever git is set to' + $(if ($why) { ': ' + $why } else { '' }))
foreach ($name in 'grep.lineNumber','grep.column','color.ui','diff.noprefix') { [void](In-Repo config --file $odd --unset $name) }   # and the rest is asked as it was before
foreach ($case in @(
    @('the released main itself','is on main',$null,{ }), @('a build that switches the class off again','not hold the same one switch',$null,{ Put-Switch 'false'; [void](Commit 'off') }),
    @('a second file that sets the switch','not hold the same one switch',$null,{ [IO.File]::WriteAllText($beside, 'bool OfferedInOrdinaryPlay = false;'); [void](Commit 'beside') }),
    @('a switch set again on two lines','not hold the same one switch',$null,{ Put-Switch 'true' "class B { static B() {`r`n OfferedInOrdinaryPlay`r`n = false; } }`r`n"; [void](Commit 'two lines') }),
    @('a main that sets its switch again on two lines','not exactly the public switch',{ Put-Switch 'true' "class B { static B() {`r`n OfferedInOrdinaryPlay`r`n = false; } }`r`n" },$work),
    @('a main whose static constructor takes the switch back','not exactly the public switch',{ [IO.File]::WriteAllText($file, "class CavalierClassService {`r`n" + ($KmcPublicSwitchLine -f 'true') + "`r`n static CavalierClassService() { OfferedInOrdinaryPlay &= false; }`r`n}`r`n") },$work),
    @('a second part of the class with a static constructor','not hold the same one switch',$null,{ [IO.File]::WriteAllText($beside, 'partial class CavalierClassService { static CavalierClassService() { Other(); } }'); [void](Commit 'beside') }),
    @('a main that sets its switch again behind a comment','not exactly the public switch',{ Put-Switch 'true' "class B { static B() { OfferedInOrdinaryPlay /* off */ = false; } }`r`n" },$work),
    @('a main whose second file sets the switch','not exactly the public switch',{ [IO.File]::WriteAllText($beside, 'bool OfferedInOrdinaryPlay = true;') },$work))) {
    $why = Released $case[2] $case[3]; Check ($why -cmatch $case[1]) ('refused beyond a released main: ' + $case[0] + $(if ($why -cnotmatch $case[1]) { ' - said: ' + $why } else { '' }))
}
Check ((Released $null $work 'codex/kmc-cav-08-scenarios') -cmatch 'run alias') 'refused beyond a released main: a development branch'
$state.dll = 'false'; Check ((Released $null $work) -cmatch 'switch off') 'refused beyond a released main: a package with the switch off'; $state.dll = 'true'
$state.commit = 'e' * 40; Check ((Released $null $work) -cmatch 'not built from this commit') 'refused beyond a released main: a package of another commit'; $state.commit = $null
# A switch commit that is whole in itself, beside a main that has the switch on in another spelling: the last question, about main, refuses it.
foreach ($case in @(@('in brackets','bool OfferedInOrdinaryPlay = (true);'), @('on the next line',"bool OfferedInOrdinaryPlay`r`n = true;"), @('behind a comment','bool OfferedInOrdinaryPlay /* now */ = true;'))) {
    $why = Candidate { [IO.File]::WriteAllText($beside, $case[1]); [void](Commit 'elsewhere'); [void](In-Repo update-ref refs/remotes/origin/main HEAD); [void](In-Repo checkout -q --detach main); Put-Switch 'true'; [void](Commit 'switch') } ''; [void](In-Repo update-ref refs/remotes/origin/main main)
    Check ($why -cmatch 'on in main') ('refused: a switch commit beside a main that has it on ' + $case[0] + $(if ($why -cnotmatch 'on in main') { ' - said: ' + $why } else { '' }))
}
# What only reads the switch, or names it in a comment or in a text, gives it no value.
$why = Released $null { [IO.File]::WriteAllText($beside, "class B { bool offered = A.OfferedInOrdinaryPlay /* from the field */; bool gate /* ordinary */ = true;`r`n // OfferedInOrdinaryPlay = false;`r`n string s = `"OfferedInOrdinaryPlay = false`"; bool same = A.OfferedInOrdinaryPlay == true; }"); [void](Commit 'readers') }
Check ($why -ceq '') ('the launcher admits a build that reads the switch and speaks of it' + $(if ($why) { ': ' + $why } else { '' }))
Check ((Candidate { Put-Switch 'false' " -- a/2;`r`n"; [void](Commit 'base'); Put-Switch 'true' " ++ b/2;`r`n"; [void](Commit 'switch') } '') -cmatch 'not exactly the public switch') 'refused: a switch commit whose second change looks like the head of a comparison'
# The producer is asked together with the candidate, as the launcher does before its ledger: two candidates, each whole in itself, do not mix.
$script:dry = @{}
function Dry-Admission([string]$Commit, [string]$DllHash) {
    $head = In-Repo rev-parse HEAD; $manifest = [pscustomobject]@{ commit = $head; branch = [string](In-Repo branch --show-current); dllSha256 = (Get-KmcSha256 $dlls['true']) }; $package = New-Package $dlls['true']
    $kept = ${function:Get-KmcPublicSource}; function Get-KmcPublicSource { return [pscustomobject]@{ older = $false; commit = $(if ($Commit) { $Commit } else { $head }); dllSha256 = $(if ($DllHash) { $DllHash } else { $manifest.dllSha256 }) } }
    return (Why { Get-KmcPublicAdmission $repo $package $manifest $install $lab $null 'cavalier-public-cold' 'cav08-public-create-01' ('1' * 64) })
}
[void](Candidate { Put-Switch 'true'; [void](Commit 'switch') } ''); $why = @((Dry-Admission '' ''), (Dry-Admission ('a' * 40) ''), (Dry-Admission '' ('b' * 64)))
Check ($why[0] -ceq '' -and $why[1] -cmatch 'another candidate' -and $why[2] -cmatch 'another candidate') ('refused before the ledger: a producer of another commit or another DLL than this package ' + $why[0])
$why = Candidate { Put-Switch 'true'; [void](Commit 'switch'); [void](In-Repo update-ref -d refs/remotes/origin/main) } ''; [void](In-Repo update-ref refs/remotes/origin/main main); Check ($why -cmatch 'cannot be read') 'refused: main unknown'

# ---- The producer of a loading run, and the run's own root.
function New-Producer([string]$Scenario, [string]$Run, $Sample) {
    $evidence = Join-Path (Join-Path $lab 'runtime-evidence') $Run; $saves = Join-Path (Join-Path (Join-Path $lab 'runtime-staging') ('persistence-' + $Run)) 'Saved Games'; foreach ($folder in @($evidence,$saves)) { if (Test-Path -LiteralPath $folder) { Remove-Item -LiteralPath $folder -Recurse -Force }; [void][IO.Directory]::CreateDirectory($folder) }
    $game = Copy-Record $Sample.game; $request = Copy-Record $Sample.request; $removal = $Scenario -ceq 'cavalier-removal'
    foreach ($leaf in $(if ($removal) { @('Manual_1_KMC_CAV.zks','Manual_2_KMC_CLEANUP.zks') } else { @('Auto_1.zks','Manual_1_KMC_CAV.zks') })) { [IO.File]::WriteAllText((Join-Path $saves $leaf), $leaf + $Run) }
    $leafName = if ($removal) { 'Manual_2_KMC_CLEANUP.zks' } else { 'Manual_1_KMC_CAV.zks' }; $hash = Get-KmcSha256 (Join-Path $saves $leafName)
    if ($removal) { $game.cavalierIsolatedCold.public.removal.cleanup.sha256 = $hash; $game.cavalierIsolatedCold.public.removal.cleanup.checkedSha256 = $hash } else { $game.cavalierIsolatedCreate.manual.sha256 = $hash }
    foreach ($row in @($game,$request)) { foreach ($pair in @(@('runId',$Run),@('scenario',$Scenario),@('commit',('c' * 40)),@('dllSha256',('d' * 64)))) { $row | Add-Member $pair[0] $pair[1] -Force } }
    Write-KmcJsonAtomic (Join-Path $evidence 'runtime-game-result.json') $game; Write-KmcJsonAtomic (Join-Path $evidence 'runtime-request.json') $request
    Write-KmcJsonAtomic (Join-Path $evidence 'runtime-result.json') ([ordered]@{ runId = $Run; scenario = $Scenario; status = 'PASS'; commit = ('c' * 40); dllSha256 = ('d' * 64); modsRestored = $true; saveProtectionPassed = $true; gameResultSha256 = (Get-KmcSha256 (Join-Path $evidence 'runtime-game-result.json')) })
    [void](Write-KmcPublicInventory (Join-Path $lab 'runtime-staging') $evidence $Run $Scenario '')
    [void][IO.Directory]::CreateDirectory((Join-Path (Split-Path $saves) 'Areas'))
    return [pscustomobject]@{ sha = $hash; evidence = $evidence; saves = $saves; ledger = [pscustomobject]@{ entries = @([pscustomobject]@{ kind = 'native'; selection = ($Scenario + '/-/launch/' + $Run); status = 'completed' }) } }
}
foreach ($folder in @('runtime-staging','runtime-evidence')) { [void][IO.Directory]::CreateDirectory((Join-Path $lab $folder)) }
function Produced { foreach ($run in @('cav08-public-create-01','cav08-removal-01')) { $areas = Join-Path (Join-Path (Join-Path $lab 'runtime-staging') ('persistence-' + $run)) 'Areas'; [void][IO.Directory]::CreateDirectory($areas) }
    $script:pub = New-Producer 'cavalier-public-create' 'cav08-public-create-01' $samples.PUB; $script:rem = New-Producer 'cavalier-removal' 'cav08-removal-01' $samples.REM }
Produced
$found = Get-KmcPublicSource $lab $pub.ledger 'cavalier-removal' 'cav08-public-create-01' $pub.sha
Check ($found.request.ownerId -ceq 'hire-0' -and $found.request.pawPetId -ceq 'hire-1-pet' -and $found.request.mainId -ceq 'main' -and $found.request.manual.fileName -ceq 'Manual_1_KMC_CAV.zks' -and $found.request.manual.gameName -ceq 'Baron') 'the Manual of a completed PUB run is found with its five characters'
$gone = Get-KmcPublicSource $lab $rem.ledger 'cavalier-removal-absent' 'cav08-removal-01' $rem.sha
Check (@($gone.registered).Count -ge 100 -and $gone.registered -ccontains 'b7a14f25d3c94e0d8e6f1a2c5d90e431' -and $gone.request.manual.internalName -ceq 'KMC_CLEANUP' -and $gone.request.manual.fileName -ceq 'Manual_2_KMC_CLEANUP.zks' -and $gone.request.ownerId -ceq 'hire-0') 'the cleanup save of a completed REM run is found for the start without the mod, with every identity that build registers'
function NoSource([string]$Reason, [string]$Name, [scriptblock]$Alter) { Produced; $ledger = $pub.ledger; $sha = $pub.sha; $arguments = @{ scenario = 'cavalier-public-cold'; run = 'cav08-public-create-01'; sha = $sha; ledger = $ledger }; & $Alter $arguments $pub; $why = Why { Get-KmcPublicSource $lab $arguments.ledger $arguments.scenario $arguments.run $arguments.sha }; Check ($why -cmatch $Reason) ("no source from $Name" + $(if ($why -cmatch $Reason) { '' } else { ': ' + $why })) }
function Edit-Json([string]$Path, [scriptblock]$Change) { $value = Read-KmcJson $Path; & $Change $value; Write-KmcJsonAtomic $Path $value }
NoSource 'completed launch' 'a producer whose launcher did not complete' { param($a) $a.ledger.entries[0].status = 'failed' }
foreach ($name in @('mainId','ownerId','petId','pawOwnerId','pawPetId')) {
    Produced; Edit-Json (Join-Path $rem.evidence 'runtime-request.json') { param($v) $v.cavalierCold.$name = 'somebody-else' }
    $why = @((Why { Get-KmcPublicSource $lab $rem.ledger 'cavalier-removal-absent' 'cav08-removal-01' $rem.sha }), (Why { function Assert-KmcPublicCandidate { }; Get-KmcPublicAdmission $null $null ([pscustomobject]@{ commit = ('c' * 40); dllSha256 = ('d' * 64) }) $null $lab $rem.ledger 'cavalier-removal-absent' 'cav08-removal-01' $rem.sha }))
    Check (@($why | Where-Object { $_ -cnotmatch ('names another ' + $name) }).Count -eq 0) ("no start without the mod from a removal run whose request names another $name; the same question is asked before the ledger and under the lock")
}
NoSource 'completed launch' 'a WhatIf alone' { param($a) $a.ledger.entries[0].selection = 'cavalier-public-create/-/whatif/cav08-public-create-01' }
NoSource 'completed launch' 'a producer launched twice' { param($a) $a.ledger.entries = @($a.ledger.entries[0],$a.ledger.entries[0]) }
NoSource 'not a passed, restored run' 'a failed producer' { param($a, $p) Edit-Json (Join-Path $p.evidence 'runtime-result.json') { param($v) $v.status = 'FAIL' } }
NoSource 'not a passed, restored run' 'an unrestored producer' { param($a, $p) Edit-Json (Join-Path $p.evidence 'runtime-result.json') { param($v) $v.modsRestored = $false } }
NoSource 'not a passed, restored run' 'a changed game result' { param($a, $p) [IO.File]::AppendAllText((Join-Path $p.evidence 'runtime-game-result.json'), ' ') }
NoSource 'changed since its run' 'a changed autosave beside it' { param($a, $p) [IO.File]::AppendAllText((Join-Path $p.saves 'Auto_1.zks'), ' ') }
NoSource 'exactly its two saves' 'a third save beside it' { param($a, $p) [IO.File]::WriteAllText((Join-Path $p.saves 'x.zks'), 'x') }
NoSource 'not the pinned one' 'another pin' { param($a) $a.sha = '4' * 64 }
NoSource 'does not load from' 'the BASE run' { param($a) $a.run = 'cav08-public-base-01' }
NoSource 'does not load from' 'the older build, for another run than PRE' { param($a) $a.run = 'cavalier-create-ac9ecd65-live-1' }
Produced
$token = '5' * 64; function Assert-KmcRuntimeLockOwner($Lock) { if ($Lock.Token -cne $token) { throw 'lock' } }
$staging = Join-Path $lab 'runtime-staging'; $manifest = [pscustomobject]@{ commit = ('c' * 40); dllSha256 = ('d' * 64); packageSha256 = ('6' * 64) }
$root = New-KmcPublicRoot ([pscustomobject]@{ RunId = 'cav08-removal-02'; Token = $token }) $staging 'cavalier-removal' $manifest $found
$owner = Read-KmcJson (Join-Path $root 'owner.json')
Check ((@(Get-ChildItem -LiteralPath (Join-Path $root 'Saved Games')).Name -join '|') -ceq 'Manual_1_KMC_CAV.zks' -and (Get-KmcSha256 (Join-Path $root 'Saved Games\Manual_1_KMC_CAV.zks')) -ceq $pub.sha -and $owner.producerRunId -ceq 'cav08-public-create-01' -and (@($owner.declaredOperations) -join '|') -ceq 'native-menu-load|cleanup-save') 'a loading run gets a root of its own with one ordinary copy'
Check ((Why { New-KmcPublicRoot ([pscustomobject]@{ RunId = 'cav08-removal-02'; Token = $token }) $staging 'cavalier-removal' $manifest $found }) -cmatch 'already exists' -and (Why { New-KmcPublicRoot ([pscustomobject]@{ RunId = 'cav08-public-cold-02'; Token = $token }) $staging 'cavalier-public-cold' ([pscustomobject]@{ commit = ('f' * 40); dllSha256 = ('d' * 64); packageSha256 = 'x' }) $found }) -cmatch 'another candidate') 'an existing root, or a producer of another candidate, is refused'
$evidence = Join-Path $lab 'runtime-evidence\x'; [void][IO.Directory]::CreateDirectory($evidence); $audit = { Write-KmcPublicInventory $staging $evidence 'cav08-removal-02' 'cavalier-removal' $pub.sha }
$clean = & $audit; [IO.File]::WriteAllText((Join-Path $root 'Saved Games\Manual_2_KMC_CLEANUP.zks'), 'x'); $declared = & $audit; [IO.File]::WriteAllText((Join-Path $root 'Saved Games\Auto_7.zks'), 'x'); $extra = & $audit; Remove-Item -LiteralPath (Join-Path $root 'Saved Games\Auto_7.zks'); [IO.File]::AppendAllText((Join-Path $root 'Saved Games\Manual_1_KMC_CAV.zks'), 'x'); $changed = & $audit
Check ($null -eq $clean -and $null -eq $declared -and $extra -cmatch 'Auto_7' -and $changed -cmatch 'Manual_1') 'after the run the root is hashed: the cleanup save is declared, an extra save or a changed input is reported'

# The real older save, where it is on this machine: read only, through the same function the launcher uses.
$labReal = [IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))
if (-not (Test-Path -LiteralPath (Join-Path $labReal 'runtime-evidence\cavalier-create-ac9ecd65-live-1') -PathType Container)) { Write-Output 'NOT CHECKED the older save of PRE: it is not on this machine' }
else { $older = $null; $why = Why { $script:older = Get-KmcPublicSource $labReal $null 'cavalier-public-pre' 'cavalier-create-ac9ecd65-live-1' $KmcPublicOlderSha256 }; Check ($why -ceq '' -and [string]$script:older.request.manual.internalName -cne '' -and $script:older.request.manual.area -ceq $campaign.area -and $script:older.request.mainId -cmatch '^[0-9a-f-]{36}$' -and $script:older.request.Count -eq 3) ('the older save of PRE is there with its recorded bytes and campaign ' + $why) }

# ---- The final reader over whole runs: result, root, producer and the loader's own list of mods.
function Finish([string]$Name, [scriptblock]$Alter) {
    Produced; $sample = $samples[$Name]; $request = Copy-Record $sample.request; $game = Copy-Record $sample.game; $base = [string]$request.evidenceRoot
    if ($Name -cin @('COLD','REM')) { $request.cavalierCold.manual.sha256 = $pub.sha; $public = $game.cavalierIsolatedCold.public; $public.files.'Manual_1_KMC_CAV.zks' = $pub.sha; if ($Name -ceq 'REM') { foreach ($side in @('filesBefore','filesAfter')) { $public.removal.refusal.$side.'Manual_1_KMC_CAV.zks' = $pub.sha } } }
    [void][IO.Directory]::CreateDirectory($base); $leaves = switch ($Name) { 'PUB' { [ordered]@{ 'Auto_1.zks' = ('7' * 64); 'Manual_1_KMC_CAV.zks' = [string]$game.cavalierIsolatedCreate.manual.sha256 } } 'COLD' { [ordered]@{ 'Manual_1_KMC_CAV.zks' = $pub.sha } } 'REM' { [ordered]@{ 'Manual_1_KMC_CAV.zks' = $pub.sha; 'Manual_2_KMC_CLEANUP.zks' = [string]$game.cavalierIsolatedCold.public.removal.cleanup.sha256 } } }
    $bundle = [pscustomobject]@{ request = $request; game = $game; leaves = $leaves; mods = @('CallOfTheWild','KingmakerGunslinger','KingmakerMountedCombat','ProperFlanking2'); result = [pscustomobject]@{ status = 'PASS'; gameResultSha256 = ''; modsRestored = $true; saveProtectionPassed = $true }; stale = $false; settled = $true }
    if ($Name -ceq 'BASE') {
        $bundle.leaves = [ordered]@{ 'Auto_1.zks' = ('7' * 64); 'Manual_1_KMC_CAV.zks' = [string]$game.cavalierIsolatedCreate.manual.sha256 }
        $bundle.mods = @('KingmakerMountedCombat')
    }
    $bundle | Add-Member -NotePropertyName duplicate -NotePropertyValue $false
    & $Alter $bundle
    $result = Join-Path $base 'runtime-game-result.json'; $keep = $null; if ($Name -ceq 'PUB') { $keep = [IO.File]::ReadAllBytes((Join-Path $pub.evidence 'runtime-game-result.json')) }
    Write-KmcJsonAtomic $result $bundle.game; $bundle.result.gameResultSha256 = if ($bundle.stale) { '0' * 64 } else { Get-KmcSha256 $result }
    $settled = Join-Path $base 'cavalier-profile-settled.json'; if (Test-Path -LiteralPath $settled) { Remove-Item -LiteralPath $settled -Force }; if ($null -ne $bundle.settled) { Write-KmcJsonAtomic $settled ([ordered]@{ schemaVersion = 1; runId = [string]$request.runId; profileRestoredAndVerified = $bundle.settled }) }
    $saves = @($bundle.leaves.Keys | ForEach-Object { [ordered]@{ name = $_; directory = $false; length = 1; sha256 = $bundle.leaves[$_] } })
    if ($bundle.duplicate) { $saves[1] = $saves[0] }
    Write-KmcJsonAtomic (Join-Path $base 'isolated-campaign-root.json') ([ordered]@{ runId = [string]$request.runId; unexpectedLeaves = @(); savedGames = $saves })
    Write-KmcJsonAtomic (Join-Path $base 'runtime-loader-inventory.json') ([ordered]@{ observations = [ordered]@{ modEntries = @($bundle.mods | ForEach-Object { [ordered]@{ id = $_; active = $true } }) } })
    return (Why { Assert-KmcPublicResult $bundle.request $bundle.result })
}
foreach ($name in @('PUB','BASE','COLD','REM')) { $why = Finish $name { }; Check ($why -ceq '') ("the final reader accepts $name" + $(if ($why) { ': ' + $why } else { '' })) }
foreach ($name in 'PUB','BASE','REM') {
    Check ((Finish $name { param($b) $b.duplicate = $true }) -cmatch 'exactly the declared saves') "final reader refuses $name with the second save replaced by another copy of the first"
}
Check ((Finish 'PUB' { param($b) $b.leaves['Auto_1.zks'] = 'missing' }) -cmatch 'exactly the declared saves') 'final reader requires a digest for the automatic save'
foreach ($name in @('PUB','COLD','REM')) { Check ((Finish $name { param($b) $b.settled = $null }) -cmatch 'restored profile is missing' -and (Finish $name { param($b) $b.settled = $false }) -cmatch 'not restored' -and (Finish $name { param($b) $b.result.saveProtectionPassed = $false }) -cmatch 'not restored') "final reader refuses $name without the settled profile, or with saves that are not verified" }
Check ((Finish 'PUB' { param($b) $b.stale = $true }) -cmatch 'preserved game result') 'final reader refuses a stale result hash'
Check ((Finish 'PUB' { param($b) $b.mods = @('KingmakerMountedCombat') }) -cmatch 'other mods') 'final reader refuses a mod list the loader does not confirm'
Check ((Finish 'REM' { param($b) $b.leaves['Quick_1.zks'] = '8' * 64 }) -cmatch 'exactly the declared saves') 'final reader refuses an extra save'
Check ((Finish 'REM' { param($b) $b.leaves['Manual_2_KMC_CLEANUP.zks'] = '8' * 64 }) -cmatch 'exactly the declared saves') 'final reader refuses a cleanup save with other bytes than recorded'
Check ((Finish 'COLD' { param($b) $b.request.commit = 'f' * 40 }) -cmatch 'another candidate') 'final reader refuses a producer of another candidate'
Check ((Finish 'COLD' { param($b) Edit-Json (Join-Path $pub.evidence 'runtime-result.json') { param($v) $v.status = 'FAIL' } }) -cmatch 'did not pass') 'final reader refuses a producer that did not pass'

# The start without the mod: what its observer must have seen.
$bare = [pscustomobject]@{ status = 'PASS'; kmcDllInstalled = $false; checkFailCount = 0; observations = [pscustomobject]@{ world = [pscustomobject]@{ mainCharacter = 'main'; partyIds = @('main','hire-0','hire-1'); kmcBlueprintUnits = 0 }; log = [pscustomobject]@{ kmcRelated = @() }; absent = [pscustomobject]@{ missed = @(); found = @(); refusedSaves = @(); registry = $KmcPublicRegistry }
    people = [pscustomobject]@{ formerPets = @(); modUnits = @(); fighters = @(foreach ($id in @('hire-0','hire-1')) { [pscustomobject]@{ id = $id; level = 2; classes = @('48ac8db94d5de7645906c7d0ad3bcfbd:2'); hasPet = $false } }) } }; archiveMembers = [pscustomobject]@{ changed = @('header.json'); missing = @(); added = @(); header = [pscustomobject]@{ changed = @('LoadedTimes'); loadedBefore = 0; loadedAfter = 1 } } }
$bareRequest = [pscustomobject]@{ scenario = 'cavalier-removal-absent'; cavalierCold = [pscustomobject]$gone.request }
Check ((Why { Assert-KmcPublicAbsent $bareRequest $bare }) -ceq '') 'the reader accepts a clean start without the mod'
foreach ($row in @(@('a retrained character missing','lacks hire-1',{ param($g) $g.observations.world.partyIds = @('main','hire-0') }),@('the mod installed','kmcDllInstalled',{ param($g) $g.kmcDllInstalled = $true }),@('a unit of the mod','kmcBlueprintUnits',{ param($g) $g.observations.world.kmcBlueprintUnits = 1 }),@('a member of the save changed','changed the cleanup save',{ param($g) $g.archiveMembers.changed = @('header.json','party.json') }),@('another main character','another main character',{ param($g) $g.observations.world.mainCharacter = 'x' }),
        @('a former companion still in the world','companion of the mod',{ param($g) $g.observations.people.formerPets = @('hire-1-pet') }),@('a Riding Dog of the mod in the world','companion of the mod',{ param($g) $g.observations.people.modUnits = @('x') }),@('a Fighter of another level','is not a Fighter 2',{ param($g) $g.observations.people.fighters[1].classes = @('48ac8db94d5de7645906c7d0ad3bcfbd:1') }),
        @('a Fighter with a second class','is not a Fighter 2',{ param($g) $g.observations.people.fighters[0].classes = @('48ac8db94d5de7645906c7d0ad3bcfbd:1',($cavalier + ':1')) }),@('an identity of the mod that was looked up','missed',{ param($g) $g.observations.absent.missed = @('b7a14f25d3c94e0d8e6f1a2c5d90e431') }),@('a save that was asked for','refusedSaves',{ param($g) $g.observations.absent.refusedSaves = @('save Quick') }),
        @('a warning with an identity','spoke of the mod',{ param($g) $g.observations.log.kmcRelated = @('Warning: Cannot find blueprint b7a14f25d3c94e0d8e6f1a2c5d90e431') }),@('another list of identities','whole list',{ param($g) $g.observations.absent.registry = ('0' * 64) }),
        @('another value of the header changed','more in the header',{ param($g) $g.archiveMembers.header.changed = @('GameName','LoadedTimes') }),@('two loads counted','more in the header',{ param($g) $g.archiveMembers.header.loadedAfter = 2 }),
        @('an identity of the mod that something answered','found',{ param($g) $g.observations.absent.found = @('b7a14f25d3c94e0d8e6f1a2c5d90e431') }))) { $copy = Copy-Record $bare; & $row[2] $copy; Check ((Why { Assert-KmcPublicAbsent $bareRequest $copy }) -cmatch $row[1]) ('without the mod refused: ' + $row[0]) }

function Finish-Absent([scriptblock]$Alter) {
    Produced; $base = Join-Path $lab 'runtime-evidence\cav08-removal-absent-01'; [void][IO.Directory]::CreateDirectory($base); $game = Copy-Record $bare; $game.observations | Add-Member archive ([pscustomobject]@{ sha256After = ('9' * 64) })
    $request = Copy-Record ([ordered]@{ scenario = 'cavalier-removal-absent'; runId = 'cav08-removal-absent-01'; commit = ('c' * 40); dllSha256 = ('d' * 64); evidenceRoot = $base; cavalierCold = $gone.request }); & $Alter $request $game
    $path = Join-Path $base 'runtime-game-result.json'; Write-KmcJsonAtomic $path $game; Write-KmcJsonAtomic (Join-Path $base 'cavalier-profile-settled.json') ([ordered]@{ runId = $request.runId; profileRestoredAndVerified = $true })
    Write-KmcJsonAtomic (Join-Path $base 'isolated-campaign-root.json') ([ordered]@{ runId = $request.runId; unexpectedLeaves = @(); savedGames = @([ordered]@{ name = 'Manual_2_KMC_CLEANUP.zks'; directory = $false; length = 1; sha256 = ('9' * 64) }) })
    return (Why { Assert-KmcPublicResult $request ([pscustomobject]@{ status = 'PASS'; gameResultSha256 = (Get-KmcSha256 $path); modsRestored = $true; saveProtectionPassed = $true }) })
}
$why = Finish-Absent { }; Check ($why -ceq '') ('the final reader accepts a start without the mod' + $(if ($why) { ': ' + $why } else { '' }))
foreach ($name in @('mainId','ownerId','petId','pawOwnerId','pawPetId')) { $why = Finish-Absent { param($r, $g) $r.cavalierCold.$name = 'somebody-else' }; Check ($why -cmatch ('names another ' + $name)) ("the final reader refuses a start without the mod that asked for another $name" + $(if ($why -cmatch $name) { '' } else { ': ' + $why })) }

# ---- The launcher's own reader scripts, whole, on files as a run leaves them (the lab's real root is only named, never read or written).
$files = Join-Path $lab 'files'; [void][IO.Directory]::CreateDirectory($files); $runtime = Join-Path $PSScriptRoot 'runtime'
$version = [string](Read-KmcJson (Join-Path $repoRoot 'version.json')).productVersion; $begun = [DateTimeOffset]::UtcNow.AddSeconds(-5)
function Full-Request([string]$Scenario, [string]$Run, $Source) { $full = [ordered]@{ schemaVersion = 1; runId = $Run; scenario = $Scenario; branch = 'codex/mounted-combat-cavalier-sprint08-0123abcd'; commit = ('c' * 40); productVersion = $version; dllSha256 = ('d' * 64); dllMvid = '07fa1e4d-8618-41b3-9b8d-faa17d3b26f7'; transactionToken = $token
    evidenceRoot = (Join-Path $labReal ('runtime-evidence\' + $Run)); saveAccessAllowed = $false; saveName = $null }; if ($null -ne $Source) { $full.cavalierCold = $Source }; $path = Join-Path $files 'runtime-request.json'; Write-KmcJsonAtomic $path $full; return $path }
function Read-Request([string]$Path) { return (Why { & (Join-Path $runtime 'Test-RuntimeRequest.ps1') -RequestPath $Path *> $null }) }
$why = @((Read-Request (Full-Request 'cavalier-public-create' 'cav08-public-create-04' $null)), (Read-Request (Full-Request 'cavalier-public-create' 'cav08-public-create-02' $null)), (Read-Request (Full-Request 'cavalier-removal' 'cav08-removal-02' $found.request)), (Read-Request (Full-Request 'cavalier-removal-absent' 'cav08-removal-absent-01' $gone.request)))
Check (($why -join '') -ceq '') ('the request script accepts a creating, a loading and an observing run' + ($why -join ' / '))
$cmp = Copy-Record $found.request
$cmp.producerRunId = 'cav08-mammoth-save-01'
$cmp | Add-Member -NotePropertyName chargeTargetId -NotePropertyValue ([Guid]::NewGuid().ToString())
Check ((Read-Request (Full-Request 'cavalier-mammoth-save' 'cav08-mammoth-save-01' $null)) -ceq '') 'comparison uses a new campaign'
Check ((Read-Request (Full-Request 'cavalier-mammoth-cold' 'cav08-mammoth-cold-01' $cmp)) -ceq '') 'comparison uses its own source'
Check ((Read-Request (Full-Request 'cavalier-mammoth-cold' 'cav08-mammoth-cold-02' $cmp)) -cne '') 'comparison refuses another suffix'
Check ((Read-Request (Full-Request 'cavalier-public-cold' 'cav08-public-cold-01' $cmp)) -cne '') 'PUB-COLD refuses the comparison'
Check ((Read-Request (Full-Request 'cavalier-mammoth-cold' 'cav08-mammoth-cold-01' $found.request)) -cne '') 'comparison refuses PUB'
$why = @((Read-Request (Full-Request 'cavalier-public-create' 'cav08-public-cold-01' $null)), (Read-Request (Full-Request 'cavalier-public-create' 'cav08-public-create-01' $found.request)), (Read-Request (Full-Request 'cavalier-removal' 'cav08-removal-01' $null)), (Read-Request (Full-Request 'cavalier-removal-absent' 'cav08-removal-absent-01' $found.request)))
Check (@($why | Where-Object { $_ -ceq '' }).Count -eq 0) 'the request script refuses another run id, a source too many, a missing source and the wrong one'
$fingerprint = Read-KmcJson (Join-Path $repoRoot 'planning\ENVIRONMENT-FINGERPRINT.json'); $role = { param($Name) @($fingerprint.kingmaker.files | Where-Object role -eq $Name)[0] }
function Full-Result([string]$Name, [string]$Status) {
    $sample = Copy-Record $samples[$Name].game; $request = Read-KmcJson (Full-Request ([string]$sample.scenario) ([string]$samples[$Name].request.runId) $null); $holder = $sample.cavalierIsolatedCreate
    $holder.isolation.root = $holder.isolation.savePath = Join-Path $labReal ('runtime-staging\persistence-' + $request.runId + '\Saved Games')
    $game = [ordered]@{}; foreach ($field in @('schemaVersion','runId','scenario','branch','commit','productVersion','dllSha256','dllMvid','transactionToken')) { $game[$field] = $request.$field }
    $more = [ordered]@{ status = $Status; startedAtUtc = $begun.ToString('o'); completedAtUtc = [DateTimeOffset]::UtcNow.ToString('o'); loadedModId = 'KingmakerMountedCombat'; gameVersion = [string]$fingerprint.kingmaker.displayVersion; gameAssemblySha256 = [string](& $role 'gameplayAssembly').sha256; gameAssemblyMvid = [string](& $role 'gameplayAssembly').mvid
        ummVersion = '0.33.0.0'; ummSha256 = [string](& $role 'umm').sha256; harmony12Version = '1.2.0.1'; harmony12Sha256 = [string](& $role 'harmony').sha256; relationshipState = 'Unmounted'; movementExperimentEnabled = $true; processId = $PID; currentGameMode = 'Default'; loadedAreaPresent = $true; expectedModId = 'KingmakerMountedCombat'; expectedProductVersion = $version; gamePresent = $true
        shippedMovementExperimentEnabled = $true; shippedPairedActivationEnabled = $false; shippedUnifiedMountedTurnEnabled = $false; shippedPairedCommandSchedulerEnabled = $false; shippedDiagnosticOverlayEnabled = $false; settingsMutatedByScenario = $false; relationshipTransitionInFlight = $false; registeredRelationshipShellCount = 0; relationshipProcessBindingCount = 0; poisonedExecutionContextCount = 0
        nativeCastRequestCount = 0; dispatchAcceptedCount = 0; dispatchRejectedCount = 0; pairedActivationPresent = $false; pairedPartnerContextPresent = $false; managedControlFactCount = 4; duplicateControlFactCount = 0; managedHotbarSlotCount = 2; overlayObjectPresent = $false; controlServiceSerializationSuspended = $false; saveRequestCount = 2; loadRequestCount = 0; frameCount = 900; elapsedSeconds = 60.0; errors = @(); cavalierIsolatedCreate = $holder }
    foreach ($field in $more.Keys) { $game[$field] = $more[$field] }; return $game
}
function Read-Game($Game) { $path = Join-Path $files 'runtime-game-result.json'; Write-KmcJsonAtomic $path $Game; return (Why { & (Join-Path $runtime 'Test-RuntimeGameResult.ps1') -GameResultPath $path -RequestPath (Join-Path $files 'runtime-request.json') -FingerprintPath (Join-Path $repoRoot 'planning\ENVIRONMENT-FINGERPRINT.json') -ExpectedProcessId $PID -NotBeforeUtc $begun.AddSeconds(-1) *> $null }) }
$why = @((Read-Game (Full-Result 'PUB' 'PASS')), (Read-Game (Full-Result 'BASE' 'PASS'))); Check (($why -join '') -ceq '') ('the game-result script accepts PUB and BASE' + ($why -join ' / '))
$bad = Full-Result 'PUB' 'PASS'; $bad.cavalierIsolatedCreate.public.route = 'Private'; $one = Read-Game $bad; $bad = Full-Result 'PUB' 'PASS'; $bad.Remove('cavalierIsolatedCreate'); $two = Read-Game $bad; $bad = Full-Result 'PUB' 'PASS'; $bad.cavalierIsolatedCold = $bad.cavalierIsolatedCreate; $three = Read-Game $bad; $bad = Full-Result 'PUB' 'FAIL'; $bad.errors = @('x'); $four = Read-Game $bad
Check ($one -cmatch 'public offer' -and $two -cmatch 'missing' -and $three -cne '' -and $four -ceq '') 'the game-result script refuses a private route, a missing record and a foreign one, and keeps a failed run as failed'

# The observer's own record of the start without the mod, composed by its script.
function Full-Observer([scriptblock]$Alter, [scriptblock]$Told = { }) {
    $request = Full-Request 'cavalier-removal-absent' 'cav08-removal-absent-01' $gone.request; $profile = Join-Path $lab 'runtime-staging\persistence-absent'; if (Test-Path -LiteralPath $profile) { Remove-Item -LiteralPath $profile -Recurse -Force }; foreach ($folder in @('Saved Games','Areas')) { [void][IO.Directory]::CreateDirectory((Join-Path $profile $folder)) }
    $source = Join-Path $files 'cleanup.zks'; $copy = Join-Path $profile 'Saved Games\Manual_2_KMC_CLEANUP.zks'
    foreach ($pair in @(@($source,'0'),@($copy,'1'))) { if (Test-Path -LiteralPath $pair[0]) { Remove-Item -LiteralPath $pair[0] -Force }; $zip = [IO.Compression.ZipFile]::Open($pair[0], 'Create'); try { foreach ($member in @(@('header.json',('{"Name":"KMC_CLEANUP","LoadedTimes":' + $pair[1] + '}')),@('party.json','p'))) { $writer = New-Object IO.StreamWriter($zip.CreateEntry($member[0]).Open()); $writer.Write($member[1]); $writer.Dispose() } } finally { $zip.Dispose() } }
    $value = Read-KmcJson $request; $value.cavalierCold.manual.sha256 = Get-KmcSha256 $source; Write-KmcJsonAtomic $request $value; $manual = $value.cavalierCold.manual
    $observer = Join-Path $files 'observer-request.json'; $asked = [ordered]@{ observer = [ordered]@{ version = '1' }; modsRoot = 'C:\Mods'; profileRoot = $profile; kmcBlueprintGuids = @($gone.registered); cavalier = (Get-KmcPublicObserver $labReal $gone) }; & $Told $asked; Write-KmcJsonAtomic $observer $asked
    $names = @('no-KMC-directory-or-DLL-under-Mods','no-KMC-assembly-loaded-in-the-process','UMM-lists-the-observer-and-no-KMC-entry','no-KMC-Harmony-patch-owner','native-save-and-stash-paths-resolve-inside-the-owned-profile','cleanup-archive-bytes-are-exactly-the-prepared-ones','engine-reads-the-cleanup-archive-header-as-declared','the-cleanup-archive-opened-its-own-campaign-and-area','the-world-holds-a-party-and-no-KMC-blueprint-unit','the-engine-raised-no-exception-while-loading-without-KMC','the-engine-logged-nothing-about-KMC-or-its-save-member','the-main-character-moved-through-ordinary-native-input-without-KMC')
    $names += @('both-retrained-characters-are-Fighters-and-no-companion-of-KMC-is-left','the-game-looked-for-no-identity-of-KMC','the-game-asked-for-no-save'); $saves = Join-Path $profile 'Saved Games'
    $result = [ordered]@{ schemaVersion = 1; evidenceKind = 'kmc-removal-observer'; runId = $value.runId; transactionToken = $token; processId = $PID; startedAtUtc = $begun.ToString('o'); completedAtUtc = [DateTimeOffset]::UtcNow.ToString('o'); status = 'PASS'; observerVersion = '1'; observerAssembly = 'KmcRemovalObserver'; requestSha256 = (Get-KmcSha256 $observer); stage = 2
        checks = @($names | ForEach-Object { [ordered]@{ name = $_; passed = $true } }); checkPassCount = 15; checkFailCount = 0; errors = @(); observations = [ordered]@{ routing = [ordered]@{ savePath = $saves; stashFolder = (Join-Path $profile 'Areas') }
            absence = [ordered]@{ kmcAssemblyLoaded = $false; kmcModsDirectoryPresent = $false; kmcModsDirectories = @(); kmcDllFiles = @(); kmcAssemblies = @(); kmcModEntries = @(); observerModEntryPresent = $true; kmcHarmonyOwners = @(); modsRoot = 'C:\Mods'; modDirectories = @('CallOfTheWild','KmcRemovalObserver') }
            descriptor = [ordered]@{ name = 'KMC_CLEANUP'; type = 'Manual'; gameId = $manual.gameId; gameName = $manual.gameName; area = $manual.area; fileName = $manual.fileName; path = $copy }
            world = [ordered]@{ gameId = $manual.gameId; area = $manual.area; mode = 'Default'; party = 3; partyIds = @('main','hire-0','hire-1'); mainCharacter = 'main'; kmcBlueprintUnits = 0; kmcBlueprintUnitIds = @(); inCombat = $false }
            movement = [ordered]@{ mover = 'main'; displacement = 3.0; inCombat = $false; mode = 'Default' }; archive = [ordered]@{ path = $copy; fileName = $manual.fileName; sha256Before = $manual.sha256; sha256After = (Get-KmcSha256 $copy); changedOnDisk = $true; length = 1 }; log = [ordered]@{ loadWindowExceptions = 0; kmcRelated = @(); exceptions = 0; errors = 0 }; people = (Copy-Record $bare.observations.people); absent = (Copy-Record $bare.observations.absent) } }
    & $Alter $result; $path = Join-Path $files 'observer-result.json'; Write-KmcJsonAtomic $path $result; $script:composed = Join-Path $files 'absent-game-result.json'; if (Test-Path -LiteralPath $script:composed) { Remove-Item -LiteralPath $script:composed -Force }
    return (Why { & (Join-Path $runtime 'Test-KmcObserverResult.ps1') -ObserverResultPath $path -RequestPath $request -ObserverRequestPath $observer -GameResultPath $script:composed -ExpectedProcessId $PID -NotBeforeUtc $begun.AddSeconds(-1) -SourceArchivePath $source *> $null })
}
$told = @((Full-Observer { } { param($o) $o.Remove('cavalier') }), (Full-Observer { } { param($o) $o.kmcBlueprintGuids = @($o.kmcBlueprintGuids | Where-Object { $_ -cne '81b4ed99145b35d86b933c1410d50ea4' }) }), (Full-Observer { } { param($o) $o.kmcBlueprintGuids = @($o.kmcBlueprintGuids | Where-Object { $_ -cne '81b4ed99145b35d86b933c1410d50ea4' }) + ('8' * 32) }),
    (Full-Observer { } { param($o) $o.cavalier.formerPetIds = @('hire-0-pet','other') }), (Full-Observer { } { param($o) $o.cavalier.livePath = 'C:\other.lock' }), (Full-Observer { param($r) $r.observations.absent.registry = '0' * 64 }), (Full-Observer { param($r) $r.observations.absent.found = @('b7a14f25d3c94e0d8e6f1a2c5d90e431') }))
Check ($told[0] -cmatch 'lacks cavalier' -and $told[1] -cmatch 'this candidate' -and $told[2] -cmatch 'this candidate' -and $told[3] -cmatch 'other people' -and $told[4] -cmatch 'other people' -and $told[5] -cmatch 'whole list' -and $told[6] -cmatch 'found') ('the observer script refuses a request without the guard, with an identity less or another one, other people or locks, a set that was not the whole list, and a lookup that was answered' + $(if ($told -contains '') { ': ' + ($told -join ' / ') } else { '' }))
$why = Full-Observer { }; $made = if (Test-Path -LiteralPath $script:composed) { Read-KmcJson $script:composed } else { $null }
Check ($why -ceq '' -and $null -ne $made -and [int]$made.schemaVersion -eq 1 -and $made.kmcDllInstalled -eq $false -and (@($made.archiveMembers.changed) -join '|') -ceq 'header.json') ('the observer script composes the result of a start without the mod ' + $why)
$one = Full-Observer { param($r) $r.observations.world.partyIds = @('main','hire-0'); $r.observations.world.party = 2 }; $two = Full-Observer { param($r) $r.observations.absence.kmcModEntries = @('KingmakerMountedCombat') }; $three = Full-Observer { param($r) $r.observations.log.kmcRelated = @('x') }; $four = Full-Observer { param($r) $r.checks = @($r.checks | Select-Object -Skip 1); $r.checkPassCount = 14 }
Check ($one -cmatch 'lacks hire-1' -and $two -cmatch 'absent' -and $three -cmatch 'about KMC' -and $four -cmatch 'required check') 'the observer script refuses a lost character, a listed mod, an engine complaint and a missing check'

# ---- The observer's own guard, compiled: the two locks, a box on the screen, a save, an identity of the mod, and who must be there.
$observerDll = Join-Path $repoRoot ('bin\Observer\' + $Configuration + '\KmcRemovalObserver.dll')
if (-not (Test-Path -LiteralPath $observerDll -PathType Leaf)) { Check $false 'the observer is not built' }
else {
    $observerTypes = [Reflection.Assembly]::LoadFrom($observerDll); $inner = [Reflection.BindingFlags]'Instance,Static,NonPublic,Public'
    $observer = New-Object KmcRemovalObserver.ObserverCavalier; $told = Get-KmcPublicObserver $lab $gone; [void][IO.Directory]::CreateDirectory((Split-Path $told.lockPath))
    $observer.LockPath = $told.lockPath; $observer.LivePath = $told.livePath; $observer.FighterIds = [string[]]$told.fighterIds; $observer.FormerPetIds = [string[]]$told.formerPetIds; $observer.FighterClassGuid = $told.fighterClassGuid
    $problems = { param($Of) @($Of.GetType().GetMethod('Problems', $inner).Invoke($Of, @())).Count }; $named = & $problems $observer; $observer.FormerPetIds = [string[]]@('hire-0','hire-1'); $mixed = & $problems $observer; $observer.FormerPetIds = [string[]]$told.formerPetIds
    $box = @{ shown = $false; working = $false }; $guardType = $observerTypes.GetType('KmcRemovalObserver.CavalierAbsence'); $make = @($guardType.GetConstructors($inner) | Where-Object { -not $_.IsStatic -and $_.GetParameters().Count -eq 4 })[0]
    $guard = $make.Invoke([object[]]@($observer.PSObject.BaseObject, [string[]]$gone.registered, [Func[bool]]{ $box.shown }, [Func[bool]]{ $box.working }))
    $ask = { param($Name) $guardType.GetMethod($Name, $inner).Invoke($guard, @()) }
    $nothing = & $ask 'Lost'; $lockFile = [IO.File]::Open($told.lockPath, 'OpenOrCreate', 'ReadWrite', 'None'); $one = & $ask 'Lost'; $liveFile = [IO.File]::Open($told.livePath, 'OpenOrCreate', 'ReadWrite', 'Read'); $held = & $ask 'Lost'
    $box.shown = $true; $boxed = & $ask 'Lost'; $box.shown = $false; $liveFile.Dispose(); $phase = & $ask 'Lost'; $liveFile = [IO.File]::Open($told.livePath, 'OpenOrCreate', 'ReadWrite', 'Read'); $again = & $ask 'Lost'
    $saveArguments = [object[]]@($null, $null); $begun = $guardType.GetMethod('SavePrefix', $inner).Invoke($null, $saveArguments); $empty = $null -ne $saveArguments[1] -and -not $saveArguments[1].MoveNext(); $saving = & $ask 'Lost'
    $liveFile.Dispose(); $lockFile.Dispose()
    Check ($named -eq 0 -and $mixed -ne 0 -and $nothing -cmatch 'launcher' -and $one -cmatch 'launcher' -and $null -eq $held -and $boxed -cmatch 'dialog' -and $phase -cmatch 'launcher' -and $null -eq $again) ('the observer goes on only while both locks are held and no box is shown: ' + (@($nothing,$one,$held,$boxed,$phase,$again) -join ' / '))
    Check (-not $begun -and $empty -and $saving -cmatch 'asked for a save') ('a save the game asks for is not begun, and ends the observation: ' + $saving)
    $guardType.GetMethod('LookupPostfix', $inner).Invoke($null, [object[]]@('4016c7db400ab721ff125aef9e65e202', $null)); $early = (@($guardType.GetProperty('Missed', $inner).GetValue($guard, $null)).Count -eq 0) -and (@($guardType.GetProperty('Before', $inner).GetValue($guard, $null)) -join '') -ceq '4016c7db400ab721ff125aef9e65e202'
    $guardType.GetField('Loading', $inner).SetValue($guard, $true); $guardType.GetMethod('LookupPostfix', $inner).Invoke($null, [object[]]@('b7a14f25d3c94e0d8e6f1a2c5d90e431', $null)); $guardType.GetMethod('LookupPostfix', $inner).Invoke($null, [object[]]@(('1' * 32), $null)); $missed = $guardType.GetProperty('Missed', $inner).GetValue($guard, $null)
    $answer = [Runtime.Serialization.FormatterServices]::GetUninitializedObject([Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll')).GetType('Kingmaker.Blueprints.Classes.BlueprintFeature')); $lookup = New-Object object[] 2; $lookup[0] = '81b4ed99145b35d86b933c1410d50ea4'; $lookup[1] = $answer; $guardType.GetMethod('LookupPostfix', $inner).Invoke($null, $lookup)
    Check ((@($guardType.GetProperty('Found', $inner).GetValue($guard, $null)) -join '|') -ceq '81b4ed99145b35d86b933c1410d50ea4' -and $guardType.GetProperty('Registry', $inner).GetValue($guard, $null) -ceq $KmcPublicRegistry) 'the observer also records a lookup that something answers, and gives the digest of the list it really uses'
    $names = $guardType.GetMethod('Names', $inner); Check ($early -and (@($missed) -join '|') -ceq 'b7a14f25d3c94e0d8e6f1a2c5d90e431' -and $names.Invoke($guard, @('Cannot find blueprint B7A14F25D3C94E0D8E6F1A2C5D90E431')) -and -not $names.Invoke($guard, @('Cannot find blueprint ' + ('1' * 32)))) 'the observer records an identity of the mod the game does not find, by the lookup itself and in a warning, and no other; what another mod asks before the load is kept apart'
    $people = { param($Text) $parsed = New-Object object[] 1; $parsed[0] = [Newtonsoft.Json.Linq.JObject]::Parse($Text); $guardType.GetMethod('AsRetrained', $inner).Invoke($guard, $parsed) }; $good = ConvertTo-Json $bare.observations.people -Depth 6 -Compress
    Check ((& $people $good) -and -not (& $people $good.Replace('"formerPets":[]','"formerPets":["hire-1-pet"]')) -and -not (& $people $good.Replace(':2"]',':1"]')) -and -not (& $people $good.Replace('"modUnits":[]','"modUnits":["x"]'))) 'the observer itself checks the two Fighters and the companions that must be gone'
    $session = [IO.File]::ReadAllText((Join-Path $repoRoot 'tools\KmcRemovalObserver\RemovalObserverSession.cs')); $ask1 = $session.IndexOf('cavalier?.Lost() is string lost'); $ask2 = $session.IndexOf('cavalier.Lost() is string lost')
    Check ($ask1 -gt 0 -and $ask1 -lt $session.IndexOf('switch (stage)') -and $ask2 -gt 0 -and $ask2 -lt $session.IndexOf('game.LoadGameFromMainMenu(descriptor)') -and $session.Contains('if (cavalier != null && cavalier.Working()) { ending = reason; return; }')) 'the observer asks on every frame and again in the callback that loads, and gives its result only when nothing is loading'
    $guardType.GetMethod('Dispose').Invoke($guard, @())
    $observerFacts = [IO.File]::ReadAllText((Join-Path $repoRoot 'tools\KmcRemovalObserver\CavalierAbsence.cs')); $native = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll'))
    $tokens = @(foreach ($row in @(@('Kingmaker.EntitySystem.Persistence.SaveManager','SaveRoutine',2),@('Kingmaker.EntitySystem.Persistence.SaveManager','DeleteSave',1),@('Kingmaker.Blueprints.ResourcesLibrary','TryGetBlueprint',1))) { $native.GetType($row[0]).GetMethods($inner) | Where-Object { $_.Name -ceq $row[1] -and -not $_.IsGenericMethodDefinition -and $_.GetParameters().Count -eq $row[2] } | ForEach-Object { '0x{0:X8}' -f $_.MetadataToken } })
    Check ($tokens.Count -eq 4 -and @($tokens | Where-Object { -not $observerFacts.Contains($_) }).Count -eq 0) ('the observer guards the methods of the installed game by their own tokens: ' + ($tokens -join ', '))
}

# The host's own time limit is not played offline: it is read here that it ends a public run through the same ending, before it would wait for a load.
$hostText = [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics\RuntimeAutomationHost.cs')); $limit = $hostText.IndexOf('if (!IsManualReview && elapsedSeconds > hostDeadline)'); $own = $hostText.IndexOf('if (!runEnding) PublicFailures.Add(', $limit)
Check ($limit -gt 0 -and $own -gt $limit -and $own -lt $hostText.IndexOf('if (IsLoadingProcessActive())', $limit)) 'past its time a public run ends, also while it loads, and still waits for a save'

# ---- The launcher asks in this order: the shape of the request, the candidate and the producer, then the ledger, the lock and the game.
$tokens = $null; $parse = $null; $launcherPath = Join-Path $PSScriptRoot 'runtime\Invoke-KingmakerRuntimeScenario.ps1'; $launcher = [IO.File]::ReadAllText($launcherPath); [void][Management.Automation.Language.Parser]::ParseFile($launcherPath, [ref]$tokens, [ref]$parse)
$order = @('$isCavalierPublic=Test-KmcPublicScenario $Scenario','A public Cavalier run takes no save access','$cavalierPublicSource=Get-KmcPublicAdmission $repoRoot $PackagePath (Read-KmcJson','Assert-KmcFinalizeF1LaunchAllowance $f1Budget.Record','$workflowAdmission=Request-KmcWorkflowAdmission','$lock=Open-KmcRuntimeLock','$heldPublicSource=Get-KmcPublicAdmission','$cavalierPublicSource=$heldPublicSource','$profileRoot=New-KmcPublicRoot $lock','Enter-KmcModsTransaction -Lock $lock','Write-KmcJsonAtomic $cavalierAuthorizationPath','Invoke-KmcFinalizeF1GameStart -RepoRoot','$publicRootProblem=Write-KmcPublicInventory') | ForEach-Object { $launcher.IndexOf($_) }
Check (@($parse).Count -eq 0 -and @($order | Where-Object { $_ -lt 0 }).Count -eq 0 -and ($order -join ',') -ceq (@($order | Sort-Object) -join ',')) ('the launcher admits, locks, stages, authorizes and starts in that order: ' + ($order -join ','))
Check ($launcher.Contains("if(`$isCavalierPublic-or[string]`$Scenario -cin @('cavalier-private-publication',") -and $launcher.Contains('$observerRequest.cavalier=Get-KmcPublicObserver $labRoot $cavalierPublicSource') -and $launcher.Contains('$observerRequest.kmcBlueprintGuids=@($cavalierPublicSource.registered)') -and $launcher.Contains("if(`$isCavalierPublic-or`$Scenario-cin@('cavalier-private-publication',") -and $launcher.Contains('$noSaveScenarios+=@(Get-KmcPublicScenarios)') -and $launcher.Contains('if($BaseGameOnly-or$isCavalierPublic-or$Scenario -cin @(')) 'the launcher holds the launch phase, the profile snapshot, the settled marker and the no-save mode for these runs'
}
finally { if (Test-Path -LiteralPath $lab) { Get-ChildItem -LiteralPath $lab -Recurse -Force -File | ForEach-Object { $_.IsReadOnly = $false }; Remove-Item -LiteralPath $lab -Recurse -Force } }
Write-Output ("CAVALIER PUBLIC PASS=$($script:pass) FAIL=$($script:fail); offline play, readers and admission, not a native run")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
