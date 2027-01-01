[CmdletBinding()]
param()
# Cavalier native milestone (2026-12-13): offline checks of the lab-only isolated-create scenario (cavalier-isolated-create): a
# zero-input-save run that creates one disposable native campaign in its own root and the first real pair in it. The real request,
# game-result and final readers judge synthetic files; the launcher's admission, root creation, authorization and post-run inventory
# and the host's dispatch are pinned as source patterns. Nothing is built, launched, staged or written outside temporary folders.
# Not native evidence.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime\RuntimeHarness.Common.ps1')

$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Refused([scriptblock]$Block) { try { & $Block | Out-Null; return $false } catch { return $true } }

$repoRoot = Get-KmcRepositoryRoot
$productVersion = [string]((Get-Content -Raw -LiteralPath (Join-Path $repoRoot 'version.json') | ConvertFrom-Json).productVersion)
$testParent = [IO.Path]::GetFullPath((Join-Path $repoRoot 'obj\cavalier-isolated-create-tests'))
$testRoot = Assert-KmcChildPath (Join-Path $testParent ([Guid]::NewGuid().ToString('N'))) $testParent 'isolated-create test root'
$evidenceParent = [IO.Path]::GetFullPath((Join-Path (Get-KmcLabRoot) 'runtime-evidence'))
[void][IO.Directory]::CreateDirectory($testRoot)
$scenario = 'cavalier-isolated-create'
try {
    $requestPath = Join-Path $testRoot 'runtime-request.json'
    $gameResultPath = Join-Path $testRoot 'runtime-game-result.json'
    $fingerprintPath = Join-Path $repoRoot 'planning\ENVIRONMENT-FINGERPRINT.json'
    $fingerprint = Read-KmcJson $fingerprintPath
    $gameAssembly = @($fingerprint.kingmaker.files | Where-Object role -eq 'gameplayAssembly')[0]
    $ummAssembly = @($fingerprint.kingmaker.files | Where-Object role -eq 'umm')[0]
    $harmonyAssembly = @($fingerprint.kingmaker.files | Where-Object role -eq 'harmony')[0]
    function New-Request([int]$Schema = 1, [string]$EvidenceRoot = (Join-Path $evidenceParent 'cavalier-create-test')) {
        [ordered]@{ schemaVersion = $Schema; runId = 'cavalier-create-test'; scenario = $scenario; branch = 'codex/mounted-combat-cavalier-bond'
            commit = '0123456789abcdef0123456789abcdef01234567'; productVersion = $productVersion; dllSha256 = ('ab' * 32)
            dllMvid = '07fa1e4d-8618-41b3-9b8d-faa17d3b26f7'; transactionToken = ('cd' * 32); evidenceRoot = $EvidenceRoot
            saveAccessAllowed = $false; saveName = $null }
    }
    function Test-Request($Request) {
        if (Test-Path -LiteralPath $requestPath) { Remove-Item -LiteralPath $requestPath -Force }
        Write-KmcJsonAtomic $requestPath $Request
        & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeRequest.ps1') -RequestPath $requestPath
    }
    Check (-not (Refused { Test-Request (New-Request) })) 'request reader accepts the exact no-save isolated-create request'
    $withSave = New-Request; $withSave.saveAccessAllowed = $true; $withSave.saveName = 'KMC_AUTOMATION_WORKING'
    Check (Refused { Test-Request $withSave }) 'request reader refuses isolated-create with save access'
    Check (Refused { Test-Request (New-Request 2) }) 'request reader refuses isolated-create as a save-backed (schema-2) request'
    Check (@(Get-KmcSaveBackedRuntimeScenarios | Where-Object { $_ -clike 'cavalier*' }).Count -eq 0) 'no Cavalier scenario is in the save-backed allowlist'

    # Game results: the smoke's fields with the world loaded and two saves, plus the isolated-create observation.
    $started = [DateTimeOffset]::UtcNow.AddSeconds(-2)
    $gameId = [Guid]::NewGuid().ToString(); $area = '0123456789abcdef0123456789abcdef'
    function New-BenefitRows { @([ordered]@{ fact = 'CavalierMountHorse'; feature = 'StockCompanionBenefit'; featureGuid = ('12' * 16); claimsPet = $true; claimCount = 1
        petHolds = $true; petRank = 1; petSource = $null; petEarns = $false; nativeGrants = $false }
        # Since the barding the bond trains every mount for light armor.
        [ordered]@{ fact = 'CavalierMountSelection'; feature = 'LightArmorProficiency'; featureGuid = '6d3728d4e9c9898458fe5e9532951132'; claimsPet = $true; claimCount = 1; petHolds = $true; petRank = 1; petSource = $null; petEarns = $false; nativeGrants = $false }) }
    function New-ControlOwners([string]$Owner, [bool]$Movement = $true) {
        $state = [ordered]@{ guid = ('27' * 16); ability = 'MountStateAbility'; kind = 'MountState'; desired = $true; count = 1 }
        $facts = if ($Movement) { @([ordered]@{ guid = ('26' * 16); ability = 'MountCompanionAbility'; kind = 'MountCompanion'; desired = $true; count = 1 }, $state) } else { @($state) }
        @([ordered]@{ unit = $Owner; hotbarSlots = 1; facts = @($facts) },
            [ordered]@{ unit = 'main-1'; hotbarSlots = 0; facts = @() },
            [ordered]@{ unit = 'pet-1'; hotbarSlots = 0; facts = @() })
    }
    function New-PawEvidence($Control) {
        $dog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431'
        $level = { param($n) [ordered]@{ mode = 'LevelUp'; nextLevel = $n; class = 'CavalierClass'; choices = @() } }
        $snapshot = [ordered]@{ owner = [ordered]@{ id = 'paw-1'; rank = 4 }; pet = [ordered]@{ id = 'dog-1'; characterLevel = 4 }; features = 30; petFeatures = 12; benefits = @(New-BenefitRows) }
        [ordered]@{
            builderLevels = @([ordered]@{ mode = 'CharGen'; nextLevel = 1; class = 'CavalierClass'
                choices = @('CavalierOrderSelection=CavalierOrderPawProgression', 'CavalierPawMountSelection=CavalierMountRidingDog')
                CavalierPawMountSelectionIllegalAttempts = @([ordered]@{ name = 'CavalierMountContinueRidingDog'; accepted = $false }) })
            first = [ordered]@{ race = 'Halfling'; orders = @('Paw'); owner = [ordered]@{ id = 'paw-1'; classes = @('CavalierClass:1'); rank = 1; ownedPets = 1 }
                pet = [ordered]@{ id = 'dog-1'; blueprint = $dog; master = 'paw-1'; characterLevel = 2 }; benefits = @(New-BenefitRows) }
            experienceSetup = [ordered]@{ before = 0; targetThreshold = 6000; after = 6000; targetLevel = 4; experienceRatePercent = 100 }
            controlAfter = $Control
            ownLevels = @((& $level 2), (& $level 3), (& $level 4))
            advanced = [ordered]@{ orders = @('Paw'); owner = [ordered]@{ id = 'paw-1'; classes = @('CavalierClass:4'); rank = 4; ownedPets = 1 }
                pet = [ordered]@{ id = 'dog-1'; blueprint = $dog; master = 'paw-1'; characterLevel = 4 }; benefits = @(New-BenefitRows) }
            secondPass = [ordered]@{ before = $snapshot; after = $snapshot; petCommits = 0 } }
    }
    function New-GameResult {
        $control = [ordered]@{ id = 'main-1'; blueprint = ('ee' * 16); characterLevel = 1; classes = @('aa:1'); featureCount = 2; features = @('FeatA', 'FeatB'); featureIdentities = @('aa|1||FeatA', 'bb|1||FeatB'); cavalierLevel = 0; hasPet = $false }
        $ci = [ordered]@{
            preset = [ordered]@{ source = 'main-campaign'; guid = ('11' * 16); area = $area; makeAutosave = $true; charGen = $true; presetPlayer = $false; companions = 0 }
            isolation = [ordered]@{ root = [IO.Path]::GetFullPath((Join-Path (Get-KmcLabRoot) 'runtime-staging\persistence-cavalier-create-test\Saved Games')); runtimeBound = $true; nativeBound = $true }
            world = [ordered]@{ area = $area; gameId = $gameId; frozenGameId = $gameId; autosaveWrites = 1; mainActor = 'main-1'; mainBlueprint = ('ee' * 16) }
            benefits = @(New-BenefitRows)
            builderLevels = @([ordered]@{ mode = 'CharGen'; nextLevel = 1; class = 'CavalierClass'
                choices = @('AlternativeRacialTraitsSelection0HumanRace=SafeTrait', 'HumanExtraFeat=TowerShieldProficiency', 'CavalierOrderSelection=CavalierOrderSwordProgression', 'CavalierMountSelection=CavalierMountHorse')
                AlternativeRacialTraitsSelection0HumanRaceAvoidedOptions = @('FaultingTrait')
                CavalierOrderSelectionIllegalAttempts = @([ordered]@{ name = 'CavalierOrderPawProgression'; accepted = $false }); CavalierOrderSelectionDuplicateAccepted = $true
                CavalierMountSelectionIllegalAttempts = @([ordered]@{ name = 'CavalierMountContinue'; accepted = $false }); CavalierMountSelectionDuplicateAccepted = $false })
            orders = @('Sword'); orderSkill = [ordered]@{ skill = 'SkillLoreReligion'; classSkill = $true }
            owner = [ordered]@{ id = 'hired-1'; characterLevel = 1; rank = 1; ownedPets = 1; classes = @('CavalierClass:1') }
            pet = [ordered]@{ id = 'pet-1'; blueprint = '4016c7db400ab721ff125aef9e65e202'; master = 'hired-1'; characterLevel = 2 }
            control = [ordered]@{ before = $control; after = $control }
            manual = [ordered]@{ fileName = 'Manual_1_KMC_CAV.zks'; gameId = $gameId; gameName = 'Native Hero'; area = $area; sha256 = ('5a' * 32); length = 1000 }
            controlOwners = @(New-ControlOwners 'hired-1')
            assertionPassCount = 12; assertionFailCount = 0; errors = @(); stage = 8 }
        [ordered]@{
            schemaVersion = 1; runId = 'cavalier-create-test'; scenario = $scenario; status = 'PASS'; branch = 'codex/mounted-combat-cavalier-bond'
            commit = '0123456789abcdef0123456789abcdef01234567'; productVersion = $productVersion; dllSha256 = ('ab' * 32)
            dllMvid = '07fa1e4d-8618-41b3-9b8d-faa17d3b26f7'; transactionToken = ('cd' * 32)
            startedAtUtc = $started.ToString('o'); completedAtUtc = [DateTimeOffset]::UtcNow.ToString('o'); loadedModId = 'KingmakerMountedCombat'
            gameVersion = [string]$fingerprint.kingmaker.displayVersion; gameAssemblySha256 = [string]$gameAssembly.sha256; gameAssemblyMvid = [string]$gameAssembly.mvid
            ummVersion = '0.33.0.0'; ummSha256 = [string]$ummAssembly.sha256; harmony12Version = '1.2.0.1'; harmony12Sha256 = [string]$harmonyAssembly.sha256
            relationshipState = 'Unmounted'; movementExperimentEnabled = $true; processId = $PID; currentGameMode = 'Default'; loadedAreaPresent = $true
            expectedModId = 'KingmakerMountedCombat'; expectedProductVersion = $productVersion; gamePresent = $true
            shippedMovementExperimentEnabled = $true; shippedPairedActivationEnabled = $false; shippedUnifiedMountedTurnEnabled = $false
            shippedPairedCommandSchedulerEnabled = $false; shippedDiagnosticOverlayEnabled = $false; settingsMutatedByScenario = $false
            relationshipTransitionInFlight = $false; registeredRelationshipShellCount = 0; relationshipProcessBindingCount = 0; poisonedExecutionContextCount = 0
            nativeCastRequestCount = 0; dispatchAcceptedCount = 0; dispatchRejectedCount = 0; pairedActivationPresent = $false; pairedPartnerContextPresent = $false
            managedControlFactCount = 2; duplicateControlFactCount = 0; managedHotbarSlotCount = 1; overlayObjectPresent = $false; controlServiceSerializationSuspended = $false
            saveRequestCount = 2; loadRequestCount = 0; frameCount = 900; elapsedSeconds = 60.0; errors = @()
            cavalierIsolatedCreate = $ci }
    }
    function Test-GameResult($Game) {
        foreach ($path in @($requestPath, $gameResultPath)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
        Write-KmcJsonAtomic $requestPath (New-Request)
        Write-KmcJsonAtomic $gameResultPath $Game
        & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeGameResult.ps1') -GameResultPath $gameResultPath -RequestPath $requestPath -FingerprintPath $fingerprintPath -ExpectedProcessId $PID -NotBeforeUtc $started.AddSeconds(-1)
    }
    Check (-not (Refused { Test-GameResult (New-GameResult) })) 'game-result reader accepts an exact isolated-create PASS (world loaded, two saves, twelve assertions, one Cavalier owner with exactly MountCompanion and MountState)'
    # The Paw case (cavalier-isolated-paw, its own scenario name): the same campaign and save, the Paw hire instead of the human pair.
    function New-PawGameResult {
        $g = New-GameResult; $g.scenario = 'cavalier-isolated-paw'
        $ci = $g.cavalierIsolatedCreate
        foreach ($name in @('owner','pet','orders','orderSkill','builderLevels','benefits')) { $ci.Remove($name) }
        $ci['paw'] = (New-PawEvidence $ci.control.before)
        $ci.controlOwners = @(@(New-ControlOwners 'paw-1') | ForEach-Object { if ($_.unit -ceq 'pet-1') { $_.unit = 'dog-1' }; $_ })
        $ci.assertionPassCount = 10
        return $g
    }
    function Test-PawGameResult($Game) {
        foreach ($path in @($requestPath, $gameResultPath)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
        $r = New-Request; $r.scenario = 'cavalier-isolated-paw'
        Write-KmcJsonAtomic $requestPath $r
        Write-KmcJsonAtomic $gameResultPath $Game
        & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeGameResult.ps1') -GameResultPath $gameResultPath -RequestPath $requestPath -FingerprintPath $fingerprintPath -ExpectedProcessId $PID -NotBeforeUtc $started.AddSeconds(-1)
    }
    $createHostText = [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics\RuntimeAutomationHost.CavalierIsolatedCreate.cs'))
    Check ($createHostText.Contains('if (!CreatePawCase && !CreatePaladinCase) createEvidence["benefits"] = CavalierBenefitObservation.Observe(createHired);') -and
        [regex]::Matches($createHostText, 'createEvidence\["benefits"\]').Count -eq 2) 'the Paw case never writes the human benefit observation (the human case writes it at the pair check and before its save)'
    $pawRequest = New-Request; $pawRequest.scenario = 'cavalier-isolated-paw'
    Check (-not (Refused { Test-Request $pawRequest })) 'request reader accepts the exact Paw-case request'
    Check (-not (Refused { Test-PawGameResult (New-PawGameResult) })) 'game-result reader accepts an exact Paw-case PASS (ten assertions, the halfling and its dog from rank 1 to 4, controls on the Paw owner)'
    $pawMutations = [ordered]@{
        'without its Paw hire' = { param($g) $g.cavalierIsolatedCreate.Remove('paw') }
        'carrying the human pair' = { param($g) $g.cavalierIsolatedCreate['owner'] = [ordered]@{ id = 'hired-1' } }
        'carrying a human benefit observation, even empty' = { param($g) $g.cavalierIsolatedCreate['benefits'] = @() }
        'with twelve assertions' = { param($g) $g.cavalierIsolatedCreate.assertionPassCount = 12 }
        'whose hire is not a halfling' = { param($g) $g.cavalierIsolatedCreate.paw.first.race = 'Human' }
        'whose hire took another order' = { param($g) $g.cavalierIsolatedCreate.paw.first.orders = @('Sword') }
        'whose companion is not the KMC Riding Dog' = { param($g) $g.cavalierIsolatedCreate.paw.first.pet.blueprint = '4016c7db400ab721ff125aef9e65e202' }
        'whose dog was replaced' = { param($g) $g.cavalierIsolatedCreate.paw.advanced.pet.id = 'dog-2' }
        'whose advanced dog has 5 HD' = { param($g) $g.cavalierIsolatedCreate.paw.advanced.pet.characterLevel = 5 }
        'whose advanced rank is 3' = { param($g) $g.cavalierIsolatedCreate.paw.advanced.owner.rank = 3 }
        'with two own level-ups' = { param($g) $g.cavalierIsolatedCreate.paw.ownLevels = @($g.cavalierIsolatedCreate.paw.ownLevels[0..1]) }
        'with another experience rate' = { param($g) $g.cavalierIsolatedCreate.paw.experienceSetup.experienceRatePercent = 150 }
        'whose builder chose the Horse bond' = { param($g) $g.cavalierIsolatedCreate.paw.builderLevels[0].choices = @('CavalierOrderSelection=CavalierOrderPawProgression', 'CavalierMountSelection=CavalierMountHorse') }
        'whose builder record holds its level-ups' = { param($g) $g.cavalierIsolatedCreate.paw.builderLevels = @($g.cavalierIsolatedCreate.paw.builderLevels + $g.cavalierIsolatedCreate.paw.ownLevels) }
        'whose second pass committed a pet level' = { param($g) $g.cavalierIsolatedCreate.paw.secondPass.petCommits = 1 }
        'whose control changed' = { param($g) $g.cavalierIsolatedCreate.paw.controlAfter = [ordered]@{ id = 'main-1'; featureCount = 3 } }
        'whose Paw owner lacks its controls' = { param($g) $g.cavalierIsolatedCreate.controlOwners[0].facts = @(); $g.managedControlFactCount = 0; $g.cavalierIsolatedCreate.controlOwners[0].hotbarSlots = 0; $g.managedHotbarSlotCount = 0 }
    }
    foreach ($name in $pawMutations.Keys) {
        $g = New-PawGameResult; & $pawMutations[$name] $g
        Check (Refused { Test-PawGameResult $g }) "game-result reader refuses a Paw-case PASS $name"
    }
    # The Paladin case (cavalier-isolated-paladin): two halfling Paladin 5 owners; A's dog continued by Paw, B's Horse continued by Paw in a preview.
    function New-PaladinSnapshot([string]$Owner, [string]$Pet, [string]$Blueprint, [string]$Choice, [int]$Level, [string[]]$Classes, [int]$Paladin) {
        [ordered]@{ owner = [ordered]@{ id = $Owner; characterLevel = $Level; paladinLevel = $Paladin; classes = $Classes; rank = $Level; ownedPets = 1; mountChoice = $Choice }
            pet = [ordered]@{ id = $Pet; blueprint = $Blueprint; master = $Owner; characterLevel = $Level }; features = @('A'); petFeatures = @('B:1')
            cavalierBenefits = @(); divineBenefits = @([ordered]@{ fact = 'DivineMountSelection'; feature = 'ShareFavoredEnemyPet'; featureGuid = ('cd' * 16); untiered = $true; claimsPet = $true; petHolds = $true; petRank = 1 },
                [ordered]@{ fact = 'DivineMountIntelligenceLink'; feature = 'DivineMountIntelligence'; featureGuid = ('1e' * 16); untiered = $true; claimsPet = $true; petHolds = $true; petRank = 1 }) }
    }
    function New-PaladinGameResult {
        $g = New-GameResult; $g.scenario = 'cavalier-isolated-paladin'
        $ci = $g.cavalierIsolatedCreate
        foreach ($name in @('owner','pet','orders','orderSkill','builderLevels','benefits')) { $ci.Remove($name) }
        $dog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431'; $horse = '4016c7db400ab721ff125aef9e65e202'
        $thresholds = @(0, 0, 2000, 5000, 9000, 15000, 23000)
        $xp = @(2..6 | ForEach-Object { [ordered]@{ level = $_; before = $thresholds[$_ - 1]; target = $thresholds[$_]; after = $thresholds[$_]; rate = 100 } })
        $baseA = New-PaladinSnapshot 'pal-a' 'dog-a' $dog 'RidingDog' 5 @('PaladinClass:5') 5
        $afterA = New-PaladinSnapshot 'pal-a' 'dog-a' $dog 'RidingDog' 6 @('PaladinClass:5', 'CavalierClass:1') 5
        $afterA.cavalierBenefits = @([ordered]@{ fact = 'CavalierPawMountSelection'; feature = 'ShareFavoredEnemyPet'; featureGuid = ('cd' * 16); claimsPet = $true; claimCount = 1; petHolds = $true; petRank = 1; petSource = $null; petEarns = $false; nativeGrants = $false })
        $baseB = New-PaladinSnapshot 'pal-b' 'horse-b' $horse 'Horse' 5 @('PaladinClass:5') 5
        $ci['paladin'] = [ordered]@{ owners = @('pal-a', 'pal-b')
            caseA = [ordered]@{ race = 'Halfling'; baseline = $baseA; experience = $xp; orders = @('Paw'); afterContinuation = $afterA
                cavalierLevel = [ordered]@{ mode = 'LevelUp'; nextLevel = 6; class = 'CavalierClass'; choices = @('CavalierOrderSelection=CavalierOrderPawProgression', 'CavalierPawMountSelection=CavalierMountContinueRidingDog') }
                sharedClaims = [ordered]@{ observed = $true; joins = @([ordered]@{ featureGuid = ('cd' * 16); feature = 'ShareFavoredEnemyPet'; cavalierClaims = $true; divineStillClaims = $true })
                    divineOnly = @([ordered]@{ featureGuid = ('1e' * 16); feature = 'DivineMountIntelligence'; divineStillClaims = $true }) }
                secondPass = [ordered]@{ before = $afterA; after = $afterA; petCommits = 0 } }
            caseB = [ordered]@{ race = 'Halfling'; baseline = $baseB; experience = $xp; beforePreview = $baseB; afterCancel = $baseB
                preview = [ordered]@{ nextLevel = 6; class = 'CavalierClass'; complete = $true; choices = @('CavalierOrderSelection=CavalierOrderPawProgression', 'CavalierPawMountSelection=CavalierMountContinue')
                    CavalierOrderSelectionIllegalAttempts = @()
                    CavalierPawMountSelectionIllegalAttempts = @('ContinueRidingDog','Horse','RidingDog','Bear','Boar','Mammoth','Dog','Wolf','Elk','Smilodon','Leopard','MonitorLizard' | ForEach-Object { [ordered]@{ name = "CavalierMount$_"; accepted = $false } }) } } }
        $rows = @(New-ControlOwners 'pal-a')
        $ci.controlOwners = @($rows[0], [ordered]@{ unit = 'pal-b'; hotbarSlots = 1; facts = @($rows[0].facts) }, $rows[1], [ordered]@{ unit = 'dog-a'; hotbarSlots = 0; facts = @() }, [ordered]@{ unit = 'horse-b'; hotbarSlots = 0; facts = @() })
        $g.managedControlFactCount = 4; $g.managedHotbarSlotCount = 2
        $ci.assertionPassCount = 12
        return $g
    }
    function Test-PaladinGameResult($Game) {
        foreach ($path in @($requestPath, $gameResultPath)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
        $r = New-Request; $r.scenario = 'cavalier-isolated-paladin'
        Write-KmcJsonAtomic $requestPath $r
        Write-KmcJsonAtomic $gameResultPath $Game
        & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeGameResult.ps1') -GameResultPath $gameResultPath -RequestPath $requestPath -FingerprintPath $fingerprintPath -ExpectedProcessId $PID -NotBeforeUtc $started.AddSeconds(-1)
    }
    $paladinRequest = New-Request; $paladinRequest.scenario = 'cavalier-isolated-paladin'
    Check (-not (Refused { Test-Request $paladinRequest })) 'request reader accepts the exact Paladin-case request'
    Check (-not (Refused { Test-PaladinGameResult (New-PaladinGameResult) })) 'game-result reader accepts an exact Paladin-case PASS (two Paladin 5 owners, the dog continued by Paw to rank 6, the Horse continued by Paw in a cancelled preview, four owner controls)'
    $paladinMutations = [ordered]@{
        'without the Paladin cases' = { param($g) $g.cavalierIsolatedCreate.Remove('paladin') }
        'carrying the human pair' = { param($g) $g.cavalierIsolatedCreate['owner'] = [ordered]@{ id = 'hired-1' } }
        'carrying a Paw hire' = { param($g) $g.cavalierIsolatedCreate['paw'] = [ordered]@{} }
        'whose A baseline is Paladin 4' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.baseline.owner.paladinLevel = 4 }
        'whose B baseline is a Riding Dog' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.baseline.owner.mountChoice = 'RidingDog' }
        'whose continued dog was replaced' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.afterContinuation.pet.id = 'dog-z' }
        'whose continuation reached rank 7' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.afterContinuation.owner.rank = 7 }
        'whose continued dog has 5 HD' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.afterContinuation.pet.characterLevel = 5 }
        'whose continuation took a new dog' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.cavalierLevel.choices = @('CavalierOrderSelection=CavalierOrderPawProgression', 'CavalierPawMountSelection=CavalierMountRidingDog') }
        'whose continued owner has two pets' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.afterContinuation.owner.ownedPets = 2 }
        'whose Cavalier bond did not join the shared claim (snapshot)' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.afterContinuation.cavalierBenefits[0].claimsPet = $false }
        'whose Divine Mount lost the shared claim (snapshot)' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.afterContinuation.divineBenefits[0].claimsPet = $false }
        'whose Divine-only Intelligence claim was lost (snapshot)' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.afterContinuation.divineBenefits[1].claimsPet = $false }
        'whose host reported no join though the snapshots show one' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.sharedClaims.observed = $false; $g.cavalierIsolatedCreate.paladin.caseA.sharedClaims.joins = @() }
        'with only one experience grant recorded' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.experience = @($g.cavalierIsolatedCreate.paladin.caseB.experience[4]) }
        'whose second pass committed a pet level' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.secondPass.petCommits = 1 }
        'whose Paw was refused for the Horse' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.preview.CavalierOrderSelectionIllegalAttempts = @([ordered]@{ name = 'CavalierOrderPawProgression'; accepted = $false }) }
        'without the record of refused orders' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.preview.Remove('CavalierOrderSelectionIllegalAttempts') }
        'whose Paw accepted a second animal' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.preview.CavalierPawMountSelectionIllegalAttempts[6].accepted = $true }
        'whose Paw took a second animal beside the Horse' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.preview.choices += 'CavalierPawMountSelection=CavalierMountWolf' }
        'whose preview was a Fighter''s' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.preview.class = 'FighterClass' }
        'whose preview says nothing of being complete' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.preview.complete = @() }
        'whose preview level is no number' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.preview.nextLevel = $true }
        'whose Horse belongs to another' = { param($g) $b = $g.cavalierIsolatedCreate.paladin.caseB; $other = New-PaladinSnapshot 'pal-b' 'horse-b' '4016c7db400ab721ff125aef9e65e202' 'Horse' 5 @('PaladinClass:5') 5; $other.pet.master = 'pal-a'; $b.beforePreview = $other; $b.afterCancel = $other }
        'whose Paladin has two companions around the preview' = { param($g) $b = $g.cavalierIsolatedCreate.paladin.caseB; $other = New-PaladinSnapshot 'pal-b' 'horse-b' '4016c7db400ab721ff125aef9e65e202' 'Horse' 5 @('PaladinClass:5') 5; $other.owner.ownedPets = 2; $b.beforePreview = $other; $b.afterCancel = $other }
        'whose preview was of another level' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.preview.nextLevel = 5 }
        'whose Horse was replaced before the preview' = { param($g) $b = $g.cavalierIsolatedCreate.paladin.caseB; $other = New-PaladinSnapshot 'pal-b' 'horse-z' '4016c7db400ab721ff125aef9e65e202' 'Horse' 5 @('PaladinClass:5') 5; $b.beforePreview = $other; $b.afterCancel = $other }
        'whose Paw never tried the Smilodon' = { param($g) $p = $g.cavalierIsolatedCreate.paladin.caseB.preview; $p.CavalierPawMountSelectionIllegalAttempts = @($p.CavalierPawMountSelectionIllegalAttempts | Where-Object { $_.name -cne 'CavalierMountSmilodon' }) }
        'whose preview was incomplete' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.preview.complete = $false }
        'whose preview lacks the Horse continuation' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.preview.choices = @('CavalierOrderSelection=CavalierOrderPawProgression', 'CavalierPawMountSelection=CavalierMountHorse') }
        'whose cancel left a Cavalier level' = { param($g) $g.cavalierIsolatedCreate.paladin.caseB.afterCancel = (New-PaladinSnapshot 'pal-b' 'horse-b' '4016c7db400ab721ff125aef9e65e202' 'Horse' 6 @('PaladinClass:5', 'CavalierClass:1') 5) }
        'with an experience grant at another rate' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.experience[0].rate = 150 }
        'with an experience grant beyond its threshold' = { param($g) $g.cavalierIsolatedCreate.paladin.caseA.experience[2].after = 9500 }
        'whose second owner lacks its controls' = { param($g) $g.cavalierIsolatedCreate.controlOwners[1].facts = @(); $g.cavalierIsolatedCreate.controlOwners[1].hotbarSlots = 0; $g.managedControlFactCount = 2; $g.managedHotbarSlotCount = 1 }
        'with a mounted control on a mount' = { param($g) $g.cavalierIsolatedCreate.controlOwners[3].facts = @([ordered]@{ guid = ('f8' * 16); ability = 'MountPrimary'; kind = 'MountPrimary'; desired = $true; count = 1 }); $g.managedControlFactCount = 5 }
        'whose control changed' = { param($g) $g.cavalierIsolatedCreate.control.after = [ordered]@{ id = 'main-1'; featureCount = 9 } }
    }
    foreach ($name in $paladinMutations.Keys) {
        $g = New-PaladinGameResult; & $paladinMutations[$name] $g
        Check (Refused { Test-PaladinGameResult $g }) "game-result reader refuses a Paladin-case PASS $name"
    }
    # The one explained control transition (KingmakerGunslinger's feature added once), and nothing broader.
    $kmgId = '3ade320ab096401b9da60c6279701458|1||KMG_ExpandedSummoning_AlignmentMode_Feature'
    function New-ControlAfter([string[]]$Names, [string[]]$Ids, [int]$Count, [string[]]$Classes = @('aa:1'), [int]$Level = 1, [int]$CavalierLevel = 0, [bool]$HasPet = $false) {
        [ordered]@{ id = 'main-1'; blueprint = ('ee' * 16); characterLevel = $Level; classes = $Classes; featureCount = $Count; features = $Names; featureIdentities = $Ids; cavalierLevel = $CavalierLevel; hasPet = $HasPet }
    }
    $explainedAfter = New-ControlAfter @('FeatA', 'FeatB', 'KMG_ExpandedSummoning_AlignmentMode_Feature') @('aa|1||FeatA', 'bb|1||FeatB', $kmgId) 3
    $explained = New-GameResult; $explained.cavalierIsolatedCreate.control.after = $explainedAfter
    Check (-not (Refused { Test-GameResult $explained })) 'game-result reader admits exactly the explained KingmakerGunslinger feature added to the control'
    $explainedPaladin = New-PaladinGameResult; $explainedPaladin.cavalierIsolatedCreate.control.after = $explainedAfter
    Check (-not (Refused { Test-PaladinGameResult $explainedPaladin })) 'the Paladin-case reader admits the same explained transition'
    $kmgName = 'KMG_ExpandedSummoning_AlignmentMode_Feature'
    $controlMutations = [ordered]@{
        'another added feature' = (New-ControlAfter @('FeatA', 'FeatB', 'SomeOtherFeature') @('aa|1||FeatA', 'bb|1||FeatB', 'cc|1||SomeOtherFeature') 3)
        'the explained name with another guid' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', ('ff' * 16) + '|1||' + $kmgName) 3)
        'the explained name with another rank' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', '3ade320ab096401b9da60c6279701458|2||' + $kmgName) 3)
        'the explained name with a source' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', '3ade320ab096401b9da60c6279701458|1|src|' + $kmgName) 3)
        'the explained feature twice' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName, $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', $kmgId, $kmgId) 4)
        'the explained feature with another feature''s rank changed' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|2||FeatA', 'bb|1||FeatB', $kmgId) 3)
        'the explained feature with another feature''s source changed' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1|x|FeatB', $kmgId) 3)
        'the explained feature with a removed one' = (New-ControlAfter @('FeatA', $kmgName) @('aa|1||FeatA', $kmgId) 2)
        'the explained feature with a Cavalier level' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', $kmgId) 3 -CavalierLevel 1)
        'the explained feature with a pet' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', $kmgId) 3 -HasPet $true)
        'the explained feature with a wrong count' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', $kmgId) 4)
        'the explained feature with another class' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', $kmgId) 3 -Classes @('bb:1'))
        'the explained feature with another level' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', $kmgId) 3 -Level 2)
        'an extra copy beside another-rank instance' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName, $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', '3ade320ab096401b9da60c6279701458|2||' + $kmgName, $kmgId) 4)
        'features without identities (empty list)' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @($kmgId) 3)
        'a null identity list' = [ordered]@{ id = 'main-1'; blueprint = ('ee' * 16); characterLevel = 1; classes = @('aa:1'); featureCount = 3; features = @('FeatA', 'FeatB', $kmgName); featureIdentities = $null; cavalierLevel = 0; hasPet = $false }
        'the explained identity with a soft hyphen' = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', ('3ade320ab' + [char]0xAD + '096401b9da60c6279701458|1||' + $kmgName)) 3)
        'the explained feature without identities' = [ordered]@{ id = 'main-1'; blueprint = ('ee' * 16); characterLevel = 1; classes = @('aa:1'); featureCount = 3; features = @('FeatA', 'FeatB', $kmgName); cavalierLevel = 0; hasPet = $false }
    }
    foreach ($name in $controlMutations.Keys) {
        $g = New-GameResult; $g.cavalierIsolatedCreate.control.after = $controlMutations[$name]
        Check (Refused { Test-GameResult $g }) ("game-result reader refuses a control with " + $name)
    }
    $already = New-GameResult; $already.cavalierIsolatedCreate.control.before = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', $kmgId) 3)
    $already.cavalierIsolatedCreate.control.after = (New-ControlAfter @('FeatA', 'FeatB', $kmgName, $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', $kmgId, $kmgId) 4)
    $alreadySame = New-GameResult; $alreadySame.cavalierIsolatedCreate.control.before = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', $kmgId) 3); $alreadySame.cavalierIsolatedCreate.control.after = (New-ControlAfter @('FeatA', 'FeatB', $kmgName) @('aa|1||FeatA', 'bb|1||FeatB', $kmgId) 3)
    Check (-not (Refused { Test-GameResult $alreadySame })) 'game-result reader accepts an explained feature already present and unchanged'
    Check (Refused { Test-GameResult $already }) 'game-result reader refuses a control that already held the explained feature and gains it again'
    $noFeatures = New-GameResult; $noFeatures.cavalierIsolatedCreate.control.before.Remove('featureIdentities'); $noFeatures.cavalierIsolatedCreate.control.after = [ordered]@{ id = 'main-1'; blueprint = ('ee' * 16); characterLevel = 1; classes = @('aa:1'); featureCount = 3; features = @('FeatA', 'FeatB', $kmgName); cavalierLevel = 0; hasPet = $false }
    Check (Refused { Test-GameResult $noFeatures }) 'game-result reader refuses a changed control without feature names (older evidence admits only an exact match)'
    $pawExplained = New-PawGameResult; $pawExplained.cavalierIsolatedCreate.paw.controlAfter = $explainedAfter
    Check (-not (Refused { Test-PawGameResult $pawExplained })) 'the Paw-case reader admits the explained transition on its control after the Paw stages'
    $pawOther = New-PawGameResult; $pawOther.cavalierIsolatedCreate.paw.controlAfter = $controlMutations['another added feature']
    Check (Refused { Test-PawGameResult $pawOther }) 'the Paw-case reader refuses any other control change'
    $source = [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics\RuntimeAutomationHost.CavalierIsolatedCreate.cs'))
    Check ($source.Contains('CavalierControlContract.Compare(') -and [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics\CavalierControlContract.cs')).Contains('internal const string ExplainedIdentity = "3ade320ab096401b9da60c6279701458|1||KMG_ExpandedSummoning_AlignmentMode_Feature";') -and
        [regex]::Matches(([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics\RuntimeAutomationHost.CavalierIsolatedCreate.Paladin.cs')) + [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics\RuntimeAutomationHost.CavalierIsolatedCreate.Paw.cs')) + $source), 'JToken\.DeepEquals\(createControlBefore').Count -eq 0) 'every control assertion uses the one explained-transition comparison'
    $noMovement = New-GameResult; $noMovement.movementExperimentEnabled = $false; $noMovement.shippedMovementExperimentEnabled = $false; $noMovement.cavalierIsolatedCreate.controlOwners = @(New-ControlOwners 'hired-1' $false)
    $noMovement.managedControlFactCount = 1; $noMovement.managedHotbarSlotCount = 1
    Check (-not (Refused { Test-GameResult $noMovement })) 'game-result reader accepts the one-pair state with movement disabled (MountState only on the owner)'
    $twice = New-GameResult; $twice.cavalierIsolatedCreate.builderLevels[0].choices += 'HumanExtraFeat=Dodge'
    Check (-not (Refused { Test-GameResult $twice })) 'game-result reader accepts an unpinned, unavoided selection the native level held twice'
    # Sprint 02A: the Challenge observation on the created Cavalier 1 (absent from receipts produced before 02A).
    $withChallenge = New-GameResult; $withChallenge.cavalierIsolatedCreate['challenge'] = [ordered]@{ feature = $true; featureCount = 1; abilities = 1; resourceMax = 1; resourceLeft = 1; marks = 0 }
    Check (-not (Refused { Test-GameResult $withChallenge })) 'game-result reader accepts the Challenge observation: one feature, one ability, one native use, no mark'
    Check (-not (Refused { Test-GameResult (New-GameResult) })) 'game-result reader accepts a receipt without a Challenge observation (produced before Sprint 02A)'
    $challengeMutations = [ordered]@{
        'two native uses at level 1' = { param($c) $c.resourceMax = 2 }
        'no use left' = { param($c) $c.resourceLeft = 0 }
        'no ability' = { param($c) $c.abilities = 0 }
        'the ability twice' = { param($c) $c.abilities = 2 }
        'the feature twice' = { param($c) $c.featureCount = 2 }
        'no feature' = { param($c) $c.feature = $false }
        'a mark open' = { param($c) $c.marks = 1 }
        'a text count' = { param($c) $c.resourceMax = '1' }
        'a missing count' = { param($c) $c.Remove('resourceLeft') }
    }
    foreach ($name in $challengeMutations.Keys) {
        $g = New-GameResult; $g.cavalierIsolatedCreate['challenge'] = [ordered]@{ feature = $true; featureCount = 1; abilities = 1; resourceMax = 1; resourceLeft = 1; marks = 0 }
        & $challengeMutations[$name] $g.cavalierIsolatedCreate['challenge']
        Check (Refused { Test-GameResult $g }) "game-result reader refuses a Challenge observation with $name"
    }
    $nullChallenge = New-GameResult; $nullChallenge.cavalierIsolatedCreate['challenge'] = $null
    Check (Refused { Test-GameResult $nullChallenge }) 'game-result reader refuses a null Challenge observation'
    $mutations = [ordered]@{
        'without its observation' = { param($g) $g.Remove('cavalierIsolatedCreate') }
        'with eleven assertions' = { param($g) $g.cavalierIsolatedCreate.assertionPassCount = 11 }
        'with a Paw hire (the human case has none)' = { param($g) $g.cavalierIsolatedCreate['paw'] = (New-PawEvidence $g.cavalierIsolatedCreate.control.before) }
        'without its mounted-control owner observation' = { param($g) $g.cavalierIsolatedCreate.Remove('controlOwners') }
        'with an extra mounted-control fact on the owner' = { param($g) $g.cavalierIsolatedCreate.controlOwners[0].facts += [ordered]@{ guid = ('d7' * 16); ability = 'MountedCharge'; kind = 'MountedCharge'; desired = $false; count = 1 }; $g.managedControlFactCount = 3 }
        'with a missing mounted-control fact' = { param($g) $g.cavalierIsolatedCreate.controlOwners[0].facts[1].count = 0; $g.managedControlFactCount = 1 }
        'with a duplicate mounted-control fact' = { param($g) $g.cavalierIsolatedCreate.controlOwners[0].facts[0].count = 2; $g.managedControlFactCount = 3; $g.duplicateControlFactCount = 1 }
        'with a mounted-control fact on the control' = { param($g) $g.cavalierIsolatedCreate.controlOwners[1].facts = @([ordered]@{ guid = ('27' * 16); ability = 'MountStateAbility'; kind = 'MountState'; desired = $true; count = 1 }); $g.managedControlFactCount = 3 }
        'whose Cavalier owner lacks MountCompanion in policy' = { param($g) $g.cavalierIsolatedCreate.controlOwners[0].facts = @($g.cavalierIsolatedCreate.controlOwners[0].facts[1]); $g.managedControlFactCount = 1 }
        'whose aggregate fact count differs from the owners' = { param($g) $g.managedControlFactCount = 4 }
        'whose hotbar count differs from the owners' = { param($g) $g.managedHotbarSlotCount = 2 }
        'with a managed hotbar slot on the control' = { param($g) $g.cavalierIsolatedCreate.controlOwners[1].hotbarSlots = 1; $g.managedHotbarSlotCount = 2 }
        'without the Cavalier owner row' = { param($g) $g.cavalierIsolatedCreate.controlOwners = @($g.cavalierIsolatedCreate.controlOwners[1..2]); $g.managedControlFactCount = 0; $g.managedHotbarSlotCount = 0 }
        'with movement disabled but owner controls leased' = { param($g) $g.movementExperimentEnabled = $false; $g.shippedMovementExperimentEnabled = $false }
        'whose control gained a feature name' = { param($g) $g.cavalierIsolatedCreate.control.after = [ordered]@{ id = 'main-1'; blueprint = ('ee' * 16); characterLevel = 1; classes = @('aa:1'); featureCount = 2; features = @('FeatA', 'FeatC'); cavalierLevel = 0; hasPet = $false } }
        'with an error recorded' = { param($g) $g.cavalierIsolatedCreate.errors = @('x') }
        'whose campaign was not the frozen one' = { param($g) $g.cavalierIsolatedCreate.world.frozenGameId = [Guid]::NewGuid().ToString() }
        'whose world is another area' = { param($g) $g.cavalierIsolatedCreate.world.area = ('fe' * 16) }
        'whose Manual is another leaf' = { param($g) $g.cavalierIsolatedCreate.manual.fileName = 'Manual_2_KMC_CAV.zks' }
        'whose Manual is another campaign' = { param($g) $g.cavalierIsolatedCreate.manual.gameId = [Guid]::NewGuid().ToString() }
        'whose pet has another master' = { param($g) $g.cavalierIsolatedCreate.pet.master = 'someone' }
        'with two orders' = { param($g) $g.cavalierIsolatedCreate.orders = @('Sword','Lion') }
        'with another order' = { param($g) $g.cavalierIsolatedCreate.orders = @('Lion') }
        'without the order skill' = { param($g) $g.cavalierIsolatedCreate.orderSkill.classSkill = $false }
        'with rank 2' = { param($g) $g.cavalierIsolatedCreate.owner.rank = 2 }
        'with a 4 HD Horse' = { param($g) $g.cavalierIsolatedCreate.pet.characterLevel = 4 }
        'whose control changed' = { param($g) $g.cavalierIsolatedCreate.control.after = [ordered]@{ id = 'main-1'; cavalierLevel = 1 } }
        'with three saves' = { param($g) $g.saveRequestCount = 3 }
        'with a load' = { param($g) $g.loadRequestCount = 1 }
        'with a native cast' = { param($g) $g.nativeCastRequestCount = 1 }
        'with two owned pets' = { param($g) $g.cavalierIsolatedCreate.owner.ownedPets = 2 }
        'whose pet is not the KMC Horse' = { param($g) $g.cavalierIsolatedCreate.pet.blueprint = ('ab' * 16) }
        'whose pet is the stock game horse' = { param($g) $g.cavalierIsolatedCreate.pet.blueprint = '9e9e75c484e68734487e609714565202' }
        'whose one class is not the Cavalier' = { param($g) $g.cavalierIsolatedCreate.owner.classes = @('FighterClass:1') }
        'with two classes' = { param($g) $g.cavalierIsolatedCreate.owner.classes = @('CavalierClass:1','FighterClass:1') }
        'whose isolation root is another run' = { param($g) $g.cavalierIsolatedCreate.isolation.root = 'C:\elsewhere\Saved Games' }
        'without its builder record' = { param($g) $g.cavalierIsolatedCreate.builderLevels = @() }
        'without its benefit observation' = { param($g) $g.cavalierIsolatedCreate.Remove('benefits') }
        'whose bond claims a benefit the pet lacks' = { param($g) $g.cavalierIsolatedCreate.benefits[0].petHolds = $false; $g.cavalierIsolatedCreate.benefits[0].petRank = 0 }
        'whose held benefit has no rank' = { param($g) $g.cavalierIsolatedCreate.benefits[0].petRank = 0 }
        'whose claim names no pet' = { param($g) $g.cavalierIsolatedCreate.benefits[0].claimCount = 0 }
        'with two builder levels' = { param($g) $g.cavalierIsolatedCreate.builderLevels = @($g.cavalierIsolatedCreate.builderLevels[0], $g.cavalierIsolatedCreate.builderLevels[0]) }
        'with a level in progress' = { param($g) $g.cavalierIsolatedCreate['builderInProgress'] = [ordered]@{ mode = 'CharGen' } }
        'whose builder chose another order' = { param($g) $g.cavalierIsolatedCreate.builderLevels[0].choices[2] = 'CavalierOrderSelection=CavalierOrderLionProgression' }
        'whose builder chose the pinned order twice' = { param($g) $g.cavalierIsolatedCreate.builderLevels[0].choices += 'CavalierOrderSelection=CavalierOrderSwordProgression' }
        'whose avoided row holds two choices' = { param($g) $g.cavalierIsolatedCreate.builderLevels[0].choices += 'AlternativeRacialTraitsSelection0HumanRace=OtherTrait' }
        'with a malformed builder choice' = { param($g) $g.cavalierIsolatedCreate.builderLevels[0].choices += 'NoSeparator' }
        'whose builder record lacks the bond choice' = { param($g) $g.cavalierIsolatedCreate.builderLevels[0].choices = @($g.cavalierIsolatedCreate.builderLevels[0].choices[0..2]) }
        'whose illegal order was accepted' = { param($g) $g.cavalierIsolatedCreate.builderLevels[0].CavalierOrderSelectionIllegalAttempts[0].accepted = $true }
        'without the illegal-attempt record' = { param($g) $g.cavalierIsolatedCreate.builderLevels[0].Remove('CavalierMountSelectionIllegalAttempts') }
        'without the repeated-click record' = { param($g) $g.cavalierIsolatedCreate.builderLevels[0].Remove('CavalierOrderSelectionDuplicateAccepted') }
        'whose avoided option was chosen' = { param($g) $g.cavalierIsolatedCreate.builderLevels[0].AlternativeRacialTraitsSelection0HumanRaceAvoidedOptions = @('SafeTrait') }
        'whose avoided row was left unfilled' = { param($g) $g.cavalierIsolatedCreate.builderLevels[0].choices = @($g.cavalierIsolatedCreate.builderLevels[0].choices[1..3]) }
        'with a skipped selection' = { param($g) $g.cavalierIsolatedCreate.builderLevels[0]['skippedOptionalSelections'] = @('TraitsSelection') }
        'with another order skill' = { param($g) $g.cavalierIsolatedCreate.orderSkill.skill = 'SkillKnowledgeArcana' }
        'whose runtime authority was not bound' = { param($g) $g.cavalierIsolatedCreate.isolation.runtimeBound = $false }
        'with two first autosaves' = { param($g) $g.cavalierIsolatedCreate.world.autosaveWrites = 2 }
        'without a loaded world' = { param($g) $g.loadedAreaPresent = $false }
        'with three leased control facts' = { param($g) $g.managedControlFactCount = 3 }
        'with no leased control fact' = { param($g) $g.managedControlFactCount = 0 }
        'with a duplicate control fact' = { param($g) $g.duplicateControlFactCount = 1 }
        'with three hotbar slots' = { param($g) $g.managedHotbarSlotCount = 3 }
    }
    foreach ($name in $mutations.Keys) {
        $g = New-GameResult; & $mutations[$name] $g
        Check (Refused { Test-GameResult $g }) "game-result reader refuses an isolated-create PASS $name"
    }
    $failed = New-GameResult; $failed.status = 'FAIL'; $failed.errors = @('The authored start never reached an ordinary Default state without story input.')
    $failed.cavalierIsolatedCreate.errors = @($failed.errors); $failed.cavalierIsolatedCreate.assertionPassCount = 3; $failed.cavalierIsolatedCreate.assertionFailCount = 1
    Check (-not (Refused { Test-GameResult $failed })) 'game-result reader records a structured isolated-create FAIL'

    # The final reader: a PASS needs its preserved game result and the isolated root's exact two leaves with the recorded Manual bytes.
    $evidenceTestRoot = Assert-KmcChildPath (Join-Path $evidenceParent ('cavalier-create-test-' + [Guid]::NewGuid().ToString('N'))) $evidenceParent 'isolated-create evidence test root'
    [void][IO.Directory]::CreateDirectory($evidenceTestRoot)
    try {
        $finalRequest = New-Request 1 $evidenceTestRoot
        if (Test-Path -LiteralPath $requestPath) { Remove-Item -LiteralPath $requestPath -Force }
        Write-KmcJsonAtomic $requestPath $finalRequest
        $preserved = Join-Path $evidenceTestRoot 'runtime-game-result.json'
        Write-KmcJsonAtomic $preserved (New-GameResult)
        $rootPath = Join-Path $evidenceTestRoot 'isolated-campaign-root.json'
        function Set-Root($Leaves, $Unexpected = @()) {
            if (Test-Path -LiteralPath $rootPath) { Remove-Item -LiteralPath $rootPath -Force }
            Write-KmcJsonAtomic $rootPath ([ordered]@{ schemaVersion = 1; runId = $script:rootRunId; root = $script:rootPath2; savedGames = $Leaves; areasFileCount = 3; unexpectedLeaves = $Unexpected })
        }
        $script:rootRunId = 'cavalier-create-test'
        $script:rootPath2 = [IO.Path]::GetFullPath((Join-Path (Get-KmcLabRoot) 'runtime-staging\persistence-cavalier-create-test'))
        $goodLeaves = @([ordered]@{ name = 'Auto_1.zks'; directory = $false; length = 10; sha256 = ('6b' * 32) }, [ordered]@{ name = 'Manual_1_KMC_CAV.zks'; directory = $false; length = 1000; sha256 = ('5a' * 32) })
        $finalResultPath = Join-Path $testRoot 'runtime-result.json'
        function Test-FinalResult([string]$Digest) {
            if (Test-Path -LiteralPath $finalResultPath) { Remove-Item -LiteralPath $finalResultPath -Force }
            Write-KmcJsonAtomic $finalResultPath ([ordered]@{ schemaVersion = 1; runId = 'cavalier-create-test'; scenario = $scenario; status = 'PASS'
                branch = $finalRequest.branch; commit = $finalRequest.commit; productVersion = $productVersion; dllSha256 = $finalRequest.dllSha256; dllMvid = $finalRequest.dllMvid
                transactionToken = $finalRequest.transactionToken; startedAtUtc = '2026-12-13T00:00:00Z'; completedAtUtc = '2026-12-13T00:00:01Z'; modsRestored = $true
                saveProtectionPassed = $true; gameResultSha256 = $Digest; errors = @() })
            & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeResult.ps1') -ResultPath $finalResultPath -RequestPath $requestPath
        }
        Set-Root $goodLeaves
        Check (-not (Refused { Test-FinalResult (Get-KmcSha256 $preserved) })) 'final reader accepts an isolated-create PASS with its preserved game result and exact root'
        Check (Refused { Test-FinalResult ('e' * 64) }) 'final reader refuses an isolated-create PASS whose game result does not match its digest'
        Set-Root @($goodLeaves[0])
        Check (Refused { Test-FinalResult (Get-KmcSha256 $preserved) }) 'final reader refuses an isolated-create PASS whose root lacks the Manual'
        Set-Root @($goodLeaves + [ordered]@{ name = 'Manual_7_other.zks'; directory = $false; length = 1; sha256 = ('7c' * 32) }) @('Manual_7_other.zks')
        Check (Refused { Test-FinalResult (Get-KmcSha256 $preserved) }) 'final reader refuses an isolated-create PASS whose root holds an undeclared leaf'
        Set-Root @($goodLeaves[0], [ordered]@{ name = 'Manual_1_KMC_CAV.zks'; directory = $false; length = 10; sha256 = ('8d' * 32) })
        Check (Refused { Test-FinalResult (Get-KmcSha256 $preserved) }) 'final reader refuses an isolated-create PASS whose Manual bytes differ from the recorded ones'
        $script:rootRunId = 'another-run'; Set-Root $goodLeaves
        Check (Refused { Test-FinalResult (Get-KmcSha256 $preserved) }) 'final reader refuses an isolated-create PASS whose root inventory names another run'
        $script:rootRunId = 'cavalier-create-test'; $script:rootPath2 = 'C:\elsewhere'; Set-Root $goodLeaves
        Check (Refused { Test-FinalResult (Get-KmcSha256 $preserved) }) 'final reader refuses an isolated-create PASS whose root inventory is another root'
        Remove-Item -LiteralPath $rootPath -Force
        Check (Refused { Test-FinalResult (Get-KmcSha256 $preserved) }) 'final reader refuses an isolated-create PASS without its root inventory'
    }
    finally { if ([IO.Directory]::Exists($evidenceTestRoot)) { [IO.Directory]::Delete($evidenceTestRoot, $true) } }

    # The cold reload (cavalier-isolated-cold): its request carries the exact cold source; its PASS binds every identity to it.
    $coldGameId = [Guid]::NewGuid().ToString()
    function New-ColdRequest([string]$EvidenceRoot = (Join-Path $evidenceParent 'cavalier-cold-test')) {
        $r = New-Request 1 $EvidenceRoot; $r.runId = 'cavalier-cold-test'; $r.scenario = 'cavalier-isolated-cold'
        $r['cavalierCold'] = [ordered]@{ producerRunId = 'cavalier-create-test'; mainId = 'main-1'; ownerId = 'hired-1'; petId = 'pet-1'
            manual = [ordered]@{ internalName = 'KMC_CAV'; fileName = 'Manual_1_KMC_CAV.zks'; sha256 = ('5a' * 32); length = 1000; lastWriteTimeUtcTicks = 0; gameId = $coldGameId; gameName = 'Native Hero'; area = $area } }
        return $r
    }
    Check (-not (Refused { Test-Request (New-ColdRequest) })) 'request reader accepts the exact isolated-cold request with its cold source'
    $noSource = New-ColdRequest; $noSource.Remove('cavalierCold')
    Check (Refused { Test-Request $noSource }) 'request reader refuses isolated-cold without its cold source'
    $sourceOnCreate = New-Request; $sourceOnCreate['cavalierCold'] = (New-ColdRequest).cavalierCold
    Check (Refused { Test-Request $sourceOnCreate }) 'request reader refuses a cold source on another scenario'
    foreach ($corrupt in @(
        @('an empty source', { param($r) $r.cavalierCold.manual.sha256 = ''; $r.cavalierCold.manual.gameId = ''; $r.cavalierCold.ownerId = '' }),
        @('another Manual leaf', { param($r) $r.cavalierCold.manual.fileName = 'Manual_2_KMC_CAV.zks' }),
        @('an empty campaign', { param($r) $r.cavalierCold.manual.gameId = [Guid]::Empty.ToString() }),
        @('a pet that is the owner', { param($r) $r.cavalierCold.petId = $r.cavalierCold.ownerId }),
        @('an extra field', { param($r) $r.cavalierCold['extra'] = 1 }))) {
        $bad = New-ColdRequest; & $corrupt[1] $bad
        Check (Refused { Test-Request $bad }) ('request reader refuses a cold source with ' + $corrupt[0])
    }
    function New-ColdGameResult {
        $g = New-GameResult; $g.runId = 'cavalier-cold-test'; $g.scenario = 'cavalier-isolated-cold'; $g.Remove('cavalierIsolatedCreate'); $g.saveRequestCount = 0; $g.loadRequestCount = 1
        $g['cavalierIsolatedCold'] = [ordered]@{
            isolation = [ordered]@{ root = [IO.Path]::GetFullPath((Join-Path (Get-KmcLabRoot) 'runtime-staging\persistence-cavalier-cold-test\Saved Games')); runtimeBound = $true; nativeBound = $true }
            world = [ordered]@{ gameId = $coldGameId; area = $area; mainActor = 'main-1' }
            owner = [ordered]@{ id = 'hired-1'; characterLevel = 1; rank = 1; ownedPets = 1; classes = @('CavalierClass:1') }
            orders = @('Sword'); pet = [ordered]@{ id = 'pet-1'; blueprint = '4016c7db400ab721ff125aef9e65e202'; master = 'hired-1'; characterLevel = 2 }
            benefits = @(New-BenefitRows)
            controlOwners = @(New-ControlOwners 'hired-1')
            assertionPassCount = 7; assertionFailCount = 0; errors = @(); stage = 3 }
        return $g
    }
    function Test-ColdGameResult($Game) {
        foreach ($path in @($requestPath, $gameResultPath)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
        Write-KmcJsonAtomic $requestPath (New-ColdRequest)
        Write-KmcJsonAtomic $gameResultPath $Game
        & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeGameResult.ps1') -GameResultPath $gameResultPath -RequestPath $requestPath -FingerprintPath $fingerprintPath -ExpectedProcessId $PID -NotBeforeUtc $started.AddSeconds(-1)
    }
    Check (-not (Refused { Test-ColdGameResult (New-ColdGameResult) })) 'game-result reader accepts an exact isolated-cold PASS (one load, no save, the same identities)'
    $coldMutations = [ordered]@{
        'without its mounted-control owner observation' = { param($g) $g.cavalierIsolatedCold.Remove('controlOwners') }
        'with a mounted-control fact on another unit' = { param($g) $g.cavalierIsolatedCold.controlOwners[2].facts = @([ordered]@{ guid = ('f8' * 16); ability = 'MountPrimary'; kind = 'MountPrimary'; desired = $true; count = 1 }); $g.managedControlFactCount = 3 }
        'without its benefit observation' = { param($g) $g.cavalierIsolatedCold.Remove('benefits') }
        'whose bond claims a benefit the pet lacks' = { param($g) $g.cavalierIsolatedCold.benefits[0].petHolds = $false; $g.cavalierIsolatedCold.benefits[0].petRank = 0 }
        'with six assertions' = { param($g) $g.cavalierIsolatedCold.assertionPassCount = 6 }
        'of another campaign' = { param($g) $g.cavalierIsolatedCold.world.gameId = [Guid]::NewGuid().ToString() }
        'with another main actor' = { param($g) $g.cavalierIsolatedCold.world.mainActor = 'main-2' }
        'with another owner' = { param($g) $g.cavalierIsolatedCold.owner.id = 'hired-2' }
        'with another Horse' = { param($g) $g.cavalierIsolatedCold.pet.id = 'pet-2' }
        'whose Horse lost its master' = { param($g) $g.cavalierIsolatedCold.pet.master = 'nobody' }
        'with another order' = { param($g) $g.cavalierIsolatedCold.orders = @('Lion') }
        'with a save' = { param($g) $g.saveRequestCount = 1 }
        'with two loads' = { param($g) $g.loadRequestCount = 2 }
        'whose isolation root is another run' = { param($g) $g.cavalierIsolatedCold.isolation.root = 'C:\elsewhere\Saved Games' }
        'with no load' = { param($g) $g.loadRequestCount = 0 }
        'with no leased control fact' = { param($g) $g.managedControlFactCount = 0 }
        'whose Horse is the stock horse' = { param($g) $g.cavalierIsolatedCold.pet.blueprint = '9e9e75c484e68734487e609714565202' }
        'with another class' = { param($g) $g.cavalierIsolatedCold.owner.classes = @('FighterClass:1') }
    }
    $coldFailed = New-ColdGameResult; $coldFailed.status = 'FAIL'; $coldFailed.errors = @('The native load did not reach a settled ordinary state.')
    $coldFailed.cavalierIsolatedCold.errors = @($coldFailed.errors); $coldFailed.cavalierIsolatedCold.assertionPassCount = 1; $coldFailed.cavalierIsolatedCold.assertionFailCount = 1
    Check (-not (Refused { Test-ColdGameResult $coldFailed })) 'game-result reader records a structured isolated-cold FAIL'
    # The final reader for the cold reload: preserved game result, and its own root holding exactly the unchanged copied Manual.
    $coldEvidenceRoot = Assert-KmcChildPath (Join-Path $evidenceParent ('cavalier-cold-test-' + [Guid]::NewGuid().ToString('N'))) $evidenceParent 'isolated-cold evidence test root'
    [void][IO.Directory]::CreateDirectory($coldEvidenceRoot)
    $coldProducerRun = 'cavalier-create-test-' + [Guid]::NewGuid().ToString('N')
    $coldProducerRoot = Assert-KmcChildPath (Join-Path $evidenceParent $coldProducerRun) $evidenceParent 'isolated-cold producer evidence test root'
    [void][IO.Directory]::CreateDirectory($coldProducerRoot)
    try {
        $coldProducerGame = Join-Path $coldProducerRoot 'runtime-game-result.json'
        function Set-ColdProducer($Game) { if (Test-Path -LiteralPath $coldProducerGame) { Remove-Item -LiteralPath $coldProducerGame -Force }; Write-KmcJsonAtomic $coldProducerGame $Game }
        Set-ColdProducer (New-GameResult)
        $coldFinalRequest = New-ColdRequest $coldEvidenceRoot
        $coldFinalRequest.cavalierCold.producerRunId = $coldProducerRun
        if (Test-Path -LiteralPath $requestPath) { Remove-Item -LiteralPath $requestPath -Force }
        Write-KmcJsonAtomic $requestPath $coldFinalRequest
        $coldPreserved = Join-Path $coldEvidenceRoot 'runtime-game-result.json'
        Write-KmcJsonAtomic $coldPreserved (New-ColdGameResult)
        $coldRootFile = Join-Path $coldEvidenceRoot 'isolated-campaign-root.json'
        $script:coldRootPath = [IO.Path]::GetFullPath((Join-Path (Get-KmcLabRoot) 'runtime-staging\persistence-cavalier-cold-test'))
        function Set-ColdRoot($Leaves, $Unexpected = @()) {
            if (Test-Path -LiteralPath $coldRootFile) { Remove-Item -LiteralPath $coldRootFile -Force }
            Write-KmcJsonAtomic $coldRootFile ([ordered]@{ schemaVersion = 1; runId = 'cavalier-cold-test'; root = $script:coldRootPath; savedGames = $Leaves; areasFileCount = 2; unexpectedLeaves = $Unexpected })
        }
        $coldResultPath = Join-Path $testRoot 'runtime-result-cold.json'
        function Test-ColdFinal([string]$Digest) {
            if (Test-Path -LiteralPath $coldResultPath) { Remove-Item -LiteralPath $coldResultPath -Force }
            Write-KmcJsonAtomic $coldResultPath ([ordered]@{ schemaVersion = 1; runId = 'cavalier-cold-test'; scenario = 'cavalier-isolated-cold'; status = 'PASS'
                branch = $coldFinalRequest.branch; commit = $coldFinalRequest.commit; productVersion = $productVersion; dllSha256 = $coldFinalRequest.dllSha256; dllMvid = $coldFinalRequest.dllMvid
                transactionToken = $coldFinalRequest.transactionToken; startedAtUtc = '2026-12-13T00:00:00Z'; completedAtUtc = '2026-12-13T00:00:01Z'; modsRestored = $true
                saveProtectionPassed = $true; gameResultSha256 = $Digest; errors = @() })
            & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeResult.ps1') -ResultPath $coldResultPath -RequestPath $requestPath
        }
        $manualLeaf = [ordered]@{ name = 'Manual_1_KMC_CAV.zks'; directory = $false; length = 1000; sha256 = ('5a' * 32) }
        Set-ColdRoot @($manualLeaf)
        Check (-not (Refused { Test-ColdFinal (Get-KmcSha256 $coldPreserved) })) 'final reader accepts an isolated-cold PASS with its preserved game result and unchanged root'
        Check (Refused { Test-ColdFinal ('e' * 64) }) 'final reader refuses an isolated-cold PASS whose game result does not match its digest'
        Set-ColdRoot @([ordered]@{ name = 'Manual_1_KMC_CAV.zks'; directory = $false; length = 1000; sha256 = ('8d' * 32) })
        Check (Refused { Test-ColdFinal (Get-KmcSha256 $coldPreserved) }) 'final reader refuses an isolated-cold PASS whose copied Manual changed'
        Set-ColdRoot @($manualLeaf, [ordered]@{ name = 'Auto_1.zks'; directory = $false; length = 5; sha256 = ('6b' * 32) }) @('Auto_1.zks')
        Check (Refused { Test-ColdFinal (Get-KmcSha256 $coldPreserved) }) 'final reader refuses an isolated-cold PASS whose root gained a leaf'
        Set-ColdRoot @()
        Check (Refused { Test-ColdFinal (Get-KmcSha256 $coldPreserved) }) 'final reader refuses an isolated-cold PASS whose root lost its Manual'
        $script:coldRootPath = 'C:\elsewhere'; Set-ColdRoot @($manualLeaf)
        Check (Refused { Test-ColdFinal (Get-KmcSha256 $coldPreserved) }) 'final reader refuses an isolated-cold PASS whose root inventory is another root'
        $script:coldRootPath = [IO.Path]::GetFullPath((Join-Path (Get-KmcLabRoot) 'runtime-staging\persistence-cavalier-cold-test')); Set-ColdRoot @($manualLeaf)
        $changed = New-GameResult; $changed.cavalierIsolatedCreate.benefits[0].petRank = 2; Set-ColdProducer $changed
        Check (Refused { Test-ColdFinal (Get-KmcSha256 $coldPreserved) }) 'final reader refuses an isolated-cold PASS whose reloaded benefits differ from the producer before its save'
        $untrained = New-GameResult; $untrained.cavalierIsolatedCreate.benefits = @($untrained.cavalierIsolatedCreate.benefits[0]); Set-ColdProducer $untrained; $unlearned = New-ColdGameResult; $unlearned.cavalierIsolatedCold.benefits = @($unlearned.cavalierIsolatedCold.benefits[0])
        Remove-Item -LiteralPath $coldPreserved -Force; Write-KmcJsonAtomic $coldPreserved $unlearned
        Check (Refused { Test-ColdFinal (Get-KmcSha256 $coldPreserved) }) 'final reader refuses an isolated-cold PASS whose mount came back without its training for light armor'
        Remove-Item -LiteralPath $coldPreserved -Force; Write-KmcJsonAtomic $coldPreserved (New-ColdGameResult)
        $absent = New-GameResult; $absent.cavalierIsolatedCreate.Remove('benefits'); Set-ColdProducer $absent
        Check (Refused { Test-ColdFinal (Get-KmcSha256 $coldPreserved) }) 'final reader refuses an isolated-cold PASS whose producer did not observe the benefits'
        Set-ColdProducer (New-GameResult)
        Check (-not (Refused { Test-ColdFinal (Get-KmcSha256 $coldPreserved) })) 'final reader accepts the same benefits and claims after the reload'
    }
    finally { foreach ($root in @($coldEvidenceRoot, $coldProducerRoot)) { if ([IO.Directory]::Exists($root)) { [IO.Directory]::Delete($root, $true) } } }
    foreach ($name in $coldMutations.Keys) {
        $g = New-ColdGameResult; & $coldMutations[$name] $g
        Check (Refused { Test-ColdGameResult $g }) "game-result reader refuses an isolated-cold PASS $name"
    }
    $launcherForCold = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime\Invoke-KingmakerRuntimeScenario.ps1'))
    $coldSourceText = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime\CavalierColdSource.ps1'))
    Check ($launcherForCold.Contains("`$currentColdSource=Get-KmcCavalierColdSource `$labRoot (Read-KmcWorkflowBudget `$repoRoot (Get-KmcWorkflowBudgetId '')).Record `$PersistenceSourceRunId `$ExpectedPersistenceSourceSha256") -and
        $coldSourceText.Contains("throw 'The cold producer is not a passed Cavalier isolated-create run with its preserved game result.'") -and
        $launcherForCold.Contains("Assert-KmcNotHardLink `$coldCopy 'isolated cold copy'") -and $launcherForCold.Contains("`$errors.Add('The isolated cold root no longer holds exactly its unchanged copied Manual: '")) 'the launcher re-proves the passed producer under the lock, makes an ordinary copy and fails if the copy changes or the root gains a leaf'

    # The launcher (source patterns, read through the PowerShell parser where order matters).
    $launcherPath = Join-Path $PSScriptRoot 'runtime\Invoke-KingmakerRuntimeScenario.ps1'
    $launcher = [IO.File]::ReadAllText($launcherPath)
    . (Join-Path $PSScriptRoot 'runtime\CavalierDisplay.ps1')
    Check ($launcher.Contains('Assert-KmcCavalierCreateMode $Scenario $RunId ([bool]$BaseGameOnly) ([bool]$isObserver) ([bool]$isManualReview) ([bool]$SaveAccessAllowed)')) 'the launcher checks the declared creation mode'
    foreach ($minimalId in 'cav08-minimal-horse-01','cav08-minimal-horse-02') {
    $create = 'cavalier-isolated-create'
    Check ((Get-KmcCavalierPlannedScenario $minimalId) -ceq $create) 'the minimal horse requires the declared display and scenario'
    Check (!(Refused { Assert-KmcCavalierCreateMode $create $minimalId $true $false $false $false $false $false $false })) 'minimal creation has no inherited save or optional mod'
    foreach ($id in 'cav02-foundation-horse-01','cav02-foundation-horse-02','CAV08-MINIMAL-HORSE-01','CAV08-MINIMAL-HORSE-02','cav08-minimal-horse-03','') {
        Check (Refused { Assert-KmcCavalierCreateMode $create $id $true $false $false $false $false $false $false }) "no other id may request minimal creation [$id]"
    }
    foreach ($scenarioName in $create,'cavalier-isolated-paw','cavalier-isolated-paladin') {
        Check (!(Refused { Assert-KmcCavalierCreateMode $scenarioName 'ordinary' $false $false $false $false $false $false $false })) "$scenarioName still uses the ordinary overlay"
        if ($scenarioName -cne $create) { Check (Refused { Assert-KmcCavalierCreateMode $scenarioName $minimalId $true $false $false $false $false $false $false }) "minimal id cannot change to $scenarioName" }
        foreach ($i in 2..5) {
            $v = @($scenarioName,'ordinary',$false,$false,$false,$false,$false,$false,$false); $v[$i] = $true
            Check (Refused { Assert-KmcCavalierCreateMode @v }) "$scenarioName refused mode flag $i"
        }
    }
    foreach ($i in 2..8) {
        $v = @($create,$minimalId,$true,$false,$false,$false,$false,$false,$false); $v[$i] = !$v[$i]
        Check (Refused { Assert-KmcCavalierCreateMode @v }) "minimal creation refused altered flag $i"
    }
    }
    $tokens = $null; $parseErrors = $null
    $ast = [System.Management.Automation.Language.Parser]::ParseFile($launcherPath, [ref]$tokens, [ref]$parseErrors)
    $rootBlock = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.IfStatementAst] -and $n.Clauses[0].Item1.Extent.Text -ceq "`$Scenario-cin@('cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin')" -and $n.Extent.Text.Contains("'owned isolated campaign root'") -and $n.Extent.Text.Contains('owner.json') }, $true)
    $launchCall = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -ceq 'Invoke-KmcFinalizeF1GameStart' }, $true)
    Check ($null -ne $rootBlock -and $null -ne $launchCall -and $rootBlock.Extent.StartOffset -lt $launchCall.Extent.StartOffset -and
        $rootBlock.Extent.Text.Contains("throw 'The isolated campaign root already exists; refusing ambiguous ownership.'") -and $rootBlock.Extent.Text.Contains("'Areas'")) 'the launcher makes the run''s own empty root (refusing an existing one) before the game starts'
    Check ($launcher.Contains("if(`$isCavalierPublic-or[string]`$Scenario -cin @('cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin','cavalier-demanding-overlap','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-party-save','cavalier-plan') -or (`$Scenario -ceq 'cavalier-strike-dual' -and `$actualRunId -ceq 'cav02-strike-dual-01')){") -and
        $launcher.Contains("-or`$Scenario-cin@('cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent','cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold')){")) 'the launcher issues the publication authorization for isolated-create and the profile snapshot for both isolated scenarios'
    $inventory = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.IfStatementAst] -and $n.Clauses[0].Item1.Extent.Text -ceq "`$Scenario-cin@('cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin')-and`$processExited" }, $true)
    Check ($null -ne $inventory -and $inventory.Extent.Text.Contains('isolated-campaign-root.json') -and $inventory.Extent.Text.Contains("@('Auto_1.zks','Manual_1_KMC_CAV.zks')") -and
        $inventory.Extent.Text.Contains("`$errors.Add('The isolated campaign root holds an undeclared save leaf: '")) 'after exit the launcher hashes the isolated root and fails on any undeclared leaf'

    # The host (source patterns): dispatched once from the schema-v1 branch; isolation before the world; publication inside the builder.
    $sourceRoot = Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics'
    $hostText = [IO.File]::ReadAllText((Join-Path $sourceRoot 'RuntimeAutomationHost.cs'))
    $createText = [IO.File]::ReadAllText((Join-Path $sourceRoot 'RuntimeAutomationHost.CavalierIsolatedCreate.cs'))
    Check ([regex]::Matches($hostText, 'UpdateCavalierIsolatedCreate\(\)').Count -eq 1 -and $hostText.IndexOf('UpdateSaveBackedScenario();') -lt $hostText.IndexOf('UpdateCavalierIsolatedCreate();')) 'the host dispatches isolated-create once, after the save-backed branch (schema v1 only)'
    Check ($createText.IndexOf('createIsolation.TryPrepare()') -gt 0 -and $createText.IndexOf('createIsolation.TryPrepare()') -lt $createText.IndexOf('game.LoadNewGame(createPreset.Preset, null)') -and
        $createText.IndexOf('OpenBootstrapWindow()') -lt $createText.IndexOf('game.LoadNewGame(createPreset.Preset, null)')) 'the engine verifies isolation and opens the one bootstrap window before the native new game'
    $publishAt = $createText.IndexOf('service.PublishPrivately('); $hireAt = $createText.IndexOf('createBuild.StartHire();')
    Check ([regex]::Matches($createText, 'BeginCavalierBuilder\(service\);').Count -eq 1 -and $createText.IndexOf('BeginCavalierBuilder(service);') -gt $createText.IndexOf('case 4:') -and
        $publishAt -gt 0 -and $hireAt -gt $publishAt -and $createText.Substring($publishAt, $hireAt - $publishAt).Contains('if (createFailures.Count != 0) return;') -and
        $createText.Contains('createBuild.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[CavalierOrder.Sword].AssetGuid;') -and
        $createText.Contains('createBuild.Choices[graph.BondSelection.AssetGuid] = graph.BondHorse.AssetGuid;')) 'the engine publishes once, from stage 4 only, hires only after a verified publication, and pins the order and the Horse bond'
    $sprint8Text = [IO.File]::ReadAllText((Join-Path $sourceRoot 'Sprint8PaladinScenario.cs'))
    Check ($createText.Contains('AvoidOption = CreateFaultingForeignOption') -and [regex]::Matches($sprint8Text, 'AvoidOption = ').Count -eq 0 -and
        $createText.Contains('component.GetType().FullName == "TweakOrTreat.RemoveSelection" && component.GetType().Assembly.GetName().Name == "TweakOrTreat"') -and
        $sprint8Text.Contains('chosen = BuilderFallbackChoice.Pick(items, item => item.Feature != null,') -and [IO.File]::ReadAllText((Join-Path $sourceRoot 'BuilderFallbackChoice.cs')).Contains('!skipped.Contains(item)') -and $sprint8Text.Contains('var pending = controller.State.Selections.FirstOrDefault(selection => !selection.Selected && selection.CanSelectAnything(controller.State, controller.Preview));')) 'only the isolated-create hire avoids the faulting foreign alternate traits, by exact type and assembly; every selection is still filled'
    Check ($createText.Contains('if (createFailures.Count != 0) { FinishCavalierIsolatedCreate(service); return; }') -and $createText.IndexOf('if (createFailures.Count != 0) { FinishCavalierIsolatedCreate(service); return; }') -lt $createText.IndexOf('switch (createStage)')) 'every stage stops on an earlier failure (checked before the stage switch)'

    # The cold producer admission (scripts/runtime/CavalierColdSource.ps1), behaviorally: the real function against a temporary lab
    # and ledger. A producer is admitted only when its launcher completed successfully in the ledger, its evidence passes the create
    # reader's contract and its root holds exactly the recorded Auto and the pinned Manual; the PASS string alone is not enough.
    . (Join-Path $PSScriptRoot 'runtime\CavalierColdSource.ps1')
    $lab = Join-Path $testRoot 'lab'
    function New-ColdProducer([string]$RunId = 'cavalier-create-producer') {
        $evidence = Join-Path (Join-Path $lab 'runtime-evidence') $RunId
        $root = Join-Path (Join-Path $lab 'runtime-staging') ('persistence-' + $RunId)
        foreach ($d in @($evidence, (Join-Path $root 'Saved Games'), (Join-Path $root 'Areas'))) { [void][IO.Directory]::CreateDirectory($d) }
        $manual = Join-Path $root 'Saved Games\Manual_1_KMC_CAV.zks'; $auto = Join-Path $root 'Saved Games\Auto_1.zks'
        [IO.File]::WriteAllBytes($manual, [byte[]](1..64)); [IO.File]::WriteAllBytes($auto, [byte[]](65..96))
        $manualSha = Get-KmcSha256 $manual
        $game = [ordered]@{ status = 'PASS'; saveRequestCount = 2; loadRequestCount = 0
            cavalierIsolatedCreate = [ordered]@{ world = [ordered]@{ mainActor = 'main-1' }; owner = [ordered]@{ id = 'owner-1' }; pet = [ordered]@{ id = 'pet-1' }
                manual = [ordered]@{ fileName = 'Manual_1_KMC_CAV.zks'; sha256 = $manualSha; length = 64; gameId = '6e0f230e-83cc-4992-90be-5eac65083a49'; gameName = 'KMC'; area = 'area-1' } } }
        $gamePath = Join-Path $evidence 'runtime-game-result.json'; Write-KmcJsonAtomic $gamePath $game
        Write-KmcJsonAtomic (Join-Path $evidence 'runtime-request.json') ([ordered]@{ runId = $RunId; scenario = 'cavalier-isolated-create'; evidenceRoot = $evidence })
        Write-KmcJsonAtomic (Join-Path $evidence 'runtime-result.json') ([ordered]@{ runId = $RunId; scenario = 'cavalier-isolated-create'; status = 'PASS'
            gameResultSha256 = (Get-KmcSha256 $gamePath); dllSha256 = ('ef' * 32); commit = ('a7' * 20) })
        Write-KmcJsonAtomic (Join-Path $evidence 'isolated-campaign-root.json') ([ordered]@{ runId = $RunId; root = $root; unexpectedLeaves = @()
            savedGames = @([ordered]@{ name = 'Auto_1.zks'; directory = $false; length = 32; sha256 = (Get-KmcSha256 $auto) },
                [ordered]@{ name = 'Manual_1_KMC_CAV.zks'; directory = $false; length = 64; sha256 = $manualSha }) })
        $ledger = [pscustomobject]@{ entries = @([pscustomobject]@{ kind = 'native'; selection = ('cavalier-isolated-create/-/launch/' + $RunId); status = 'completed' }) }
        return [pscustomobject]@{ RunId = $RunId; Evidence = $evidence; Root = $root; Manual = $manual; Auto = $auto; Sha = $manualSha; Ledger = $ledger }
    }
    function Reset-ColdLab { if ([IO.Directory]::Exists($lab)) { [IO.Directory]::Delete($lab, $true) } }
    function Edit-ColdJson([string]$Path, [scriptblock]$Edit) { $j = Read-KmcJson $Path; & $Edit $j; Remove-Item -LiteralPath $Path -Force; Write-KmcJsonAtomic $Path $j }
    Reset-ColdLab; $producer = New-ColdProducer
    $admitted = Get-KmcCavalierColdSource $lab $producer.Ledger $producer.RunId $producer.Sha
    Check ($admitted.sha256 -ceq $producer.Sha -and $admitted.length -eq 64 -and $admitted.request.ownerId -ceq 'owner-1' -and $admitted.request.petId -ceq 'pet-1' -and
        $admitted.request.mainId -ceq 'main-1' -and $admitted.commit -ceq ('a7' * 20) -and $admitted.path -ceq $producer.Manual) 'cold admission admits a completed, verified producer and returns its pinned Manual and identities'
    $coldNegatives = [ordered]@{
        'a missing Auto on disk' = { param($p) Remove-Item -LiteralPath $p.Auto -Force }
        'a missing Auto in both the inventory and disk (the final reader rejects it; the PASS string stays)' = { param($p) Remove-Item -LiteralPath $p.Auto -Force
            Edit-ColdJson (Join-Path $p.Evidence 'isolated-campaign-root.json') { param($j) $j.savedGames = @($j.savedGames | Where-Object { $_.name -ceq 'Manual_1_KMC_CAV.zks' }) } }
        'changed Manual bytes' = { param($p) [IO.File]::WriteAllBytes($p.Manual, [byte[]](2..65)) }
        'an undeclared extra leaf' = { param($p) [IO.File]::WriteAllBytes((Join-Path $p.Root 'Saved Games\Manual_2.zks'), [byte[]](1..4)) }
        'a result of another run' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'runtime-result.json') { param($j) $j.runId = 'cavalier-create-other' } }
        'a request of another run' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'runtime-request.json') { param($j) $j.runId = 'cavalier-create-other' } }
        'an inventory of another run' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'isolated-campaign-root.json') { param($j) $j.runId = 'cavalier-create-other' } }
        'another scenario' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'runtime-result.json') { param($j) $j.scenario = 'cavalier-private-publication' } }
        'a late launcher failure (ledger failed, PASS string intact)' = { param($p) $p.Ledger.entries[0].status = 'failed' }
        'an incomplete launcher (ledger running)' = { param($p) $p.Ledger.entries[0].status = 'running' }
        'an interrupted launcher' = { param($p) $p.Ledger.entries[0].status = 'interrupted' }
        'no ledger entry' = { param($p) $p.Ledger.entries = @() }
        'two ledger entries' = { param($p) $p.Ledger.entries = @($p.Ledger.entries[0], $p.Ledger.entries[0]) }
        'a WhatIf entry only' = { param($p) $p.Ledger.entries[0].selection = ('cavalier-isolated-create/-/whatif/' + $p.RunId) }
        'a game result changed after the verdict' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'runtime-game-result.json') { param($j) $j.loadRequestCount = 0; $j.status = 'PASS'; $j.saveRequestCount = 2; $j.cavalierIsolatedCreate.pet.id = 'pet-2' } }
        'an inventory Manual length differing from the game evidence' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'isolated-campaign-root.json') { param($j) @($j.savedGames | Where-Object { $_.name -ceq 'Manual_1_KMC_CAV.zks' })[0].length = 63 } }
        'a failed launcher result' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'runtime-result.json') { param($j) $j.status = 'FAIL' } }
        'a failed game result' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'runtime-game-result.json') { param($j) $j.status = 'FAIL' }
            Edit-ColdJson (Join-Path $p.Evidence 'runtime-result.json') { param($j) $j.gameResultSha256 = (Get-KmcSha256 (Join-Path $p.Evidence 'runtime-game-result.json')) } }
        'an inventory naming an unexpected leaf' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'isolated-campaign-root.json') { param($j) $j.unexpectedLeaves = @('Manual_2.zks') } }
        'an inventory leaf that is a directory' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'isolated-campaign-root.json') { param($j) @($j.savedGames | Where-Object { $_.name -ceq 'Auto_1.zks' })[0].directory = $true } }
        'three save requests' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'runtime-game-result.json') { param($j) $j.saveRequestCount = 3 }
            Edit-ColdJson (Join-Path $p.Evidence 'runtime-result.json') { param($j) $j.gameResultSha256 = (Get-KmcSha256 (Join-Path $p.Evidence 'runtime-game-result.json')) } }
        'a load request' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'runtime-game-result.json') { param($j) $j.loadRequestCount = 1 }
            Edit-ColdJson (Join-Path $p.Evidence 'runtime-result.json') { param($j) $j.gameResultSha256 = (Get-KmcSha256 (Join-Path $p.Evidence 'runtime-game-result.json')) } }
        'a request whose evidence root is elsewhere' = { param($p) Edit-ColdJson (Join-Path $p.Evidence 'runtime-request.json') { param($j) $j.evidenceRoot = 'C:\elsewhere' } }
        'a non-native ledger entry' = { param($p) $p.Ledger.entries[0].kind = 'tier' }
        'a changed Auto' = { param($p) [IO.File]::WriteAllBytes($p.Auto, [byte[]](66..97)) }
    }
    foreach ($name in $coldNegatives.Keys) {
        Reset-ColdLab; $p = New-ColdProducer; & $coldNegatives[$name] $p
        Check (Refused { Get-KmcCavalierColdSource $lab $p.Ledger $p.RunId $p.Sha }) ('cold admission refuses ' + $name)
    }
    Reset-ColdLab; $p = New-ColdProducer
    Check (Refused { Get-KmcCavalierColdSource $lab $p.Ledger $p.RunId ('0' * 64) }) 'cold admission refuses a pin other than the recorded Manual'
    Check (Refused { Get-KmcCavalierColdSource $lab $p.Ledger '..\escape' $p.Sha }) 'cold admission refuses a malformed or escaping producer id'
    # Sprint 03: the foundation producer's launch is found in its declared Sprint 02 ledger when the current ledger has none.
    function Write-ProducerLedger($Entries, [string]$BudgetId = 'cavalier-sprint02-20261214') {
        $dir = Join-Path $lab 'runtime-state\workflow-budgets'; [void][IO.Directory]::CreateDirectory($dir)
        Write-KmcJsonAtomic (Join-Path $dir 'cavalier-sprint02-20261214.json') ([ordered]@{ schemaVersion = 1; budgetId = $BudgetId; entries = @($Entries) })
    }
    $foundationEntry = [pscustomobject]@{ kind = 'native'; selection = 'cavalier-isolated-create/-/launch/cav02-foundation-horse-01'; status = 'completed' }
    $empty = [pscustomobject]@{ entries = @() }
    Reset-ColdLab; $f = New-ColdProducer 'cav02-foundation-horse-01'; Write-ProducerLedger @($foundationEntry)
    Check ((Get-KmcCavalierColdSource $lab $empty $f.RunId $f.Sha).sha256 -ceq $f.Sha) 'cold admission finds the foundation producer''s completed launch in its declared Sprint 02 ledger'
    Reset-ColdLab; $f = New-ColdProducer 'cav02-foundation-horse-01'; Write-ProducerLedger @([pscustomobject]@{ kind = 'native'; selection = $foundationEntry.selection; status = 'failed' })
    Check (Refused { Get-KmcCavalierColdSource $lab $empty $f.RunId $f.Sha }) 'cold admission refuses a failed foundation launch in the declared ledger'
    Reset-ColdLab; $f = New-ColdProducer 'cav02-foundation-horse-01'; Write-ProducerLedger @($foundationEntry, $foundationEntry)
    Check (Refused { Get-KmcCavalierColdSource $lab $empty $f.RunId $f.Sha }) 'cold admission refuses two foundation launches in the declared ledger'
    Reset-ColdLab; $f = New-ColdProducer 'cav02-foundation-horse-01'
    Check (Refused { Get-KmcCavalierColdSource $lab $empty $f.RunId $f.Sha }) 'cold admission refuses when the declared ledger is absent'
    Reset-ColdLab; $f = New-ColdProducer 'cav02-foundation-horse-01'; Write-ProducerLedger @($foundationEntry) 'cavalier-sprint03-20261217'
    Check (Refused { Get-KmcCavalierColdSource $lab $empty $f.RunId $f.Sha }) 'cold admission refuses a declared ledger file that names another budget'
    Reset-ColdLab; $o = New-ColdProducer; Write-ProducerLedger @([pscustomobject]@{ kind = 'native'; selection = ('cavalier-isolated-create/-/launch/' + $o.RunId); status = 'completed' })
    Check (Refused { Get-KmcCavalierColdSource $lab $empty $o.RunId $o.Sha }) 'cold admission never consults another ledger for an undeclared producer'
    Reset-ColdLab; $f = New-ColdProducer 'cav02-foundation-horse-01'; Write-ProducerLedger @([pscustomobject]@{ kind = 'native'; selection = 'cavalier-isolated-create/-/whatif/cav02-foundation-horse-01'; status = 'completed' })
    Check (Refused { Get-KmcCavalierColdSource $lab $empty $f.RunId $f.Sha }) 'cold admission refuses a WhatIf-only foundation entry in the declared ledger'
    Reset-ColdLab; $f = New-ColdProducer 'cav02-foundation-horse-01'; Write-ProducerLedger @([pscustomobject]@{ kind = 'tier'; selection = $foundationEntry.selection; status = 'completed' })
    Check (Refused { Get-KmcCavalierColdSource $lab $empty $f.RunId $f.Sha }) 'cold admission refuses a non-native foundation entry in the declared ledger'
    Reset-ColdLab; $f = New-ColdProducer 'cav02-foundation-horse-01'; $dir = Join-Path $lab 'runtime-state/workflow-budgets'; New-Item -ItemType Directory -Force -Path $dir | Out-Null
    Write-KmcJsonAtomic (Join-Path $dir 'cavalier-sprint02-20261214.json') ([ordered]@{ budgetId = 'cavalier-sprint02-20261214'; entries = @($foundationEntry) })
    Check (Refused { Get-KmcCavalierColdSource $lab $empty $f.RunId $f.Sha }) 'cold admission refuses a declared producer ledger without schemaVersion 1'
    Reset-ColdLab; $v = New-ColdProducer 'CAV02-FOUNDATION-HORSE-01'; Write-ProducerLedger @([pscustomobject]@{ kind = 'native'; selection = 'cavalier-isolated-create/-/launch/CAV02-FOUNDATION-HORSE-01'; status = 'completed' })
    Check (Refused { Get-KmcCavalierColdSource $lab $empty $v.RunId $v.Sha }) 'cold admission never falls back for a differently-cased producer id'
    Reset-ColdLab; $f = New-ColdProducer 'cav02-foundation-horse-01'; Write-ProducerLedger @($foundationEntry)
    $failedHere = [pscustomobject]@{ entries = @([pscustomobject]@{ kind = 'native'; selection = $foundationEntry.selection; status = 'failed' }) }
    Check (Refused { Get-KmcCavalierColdSource $lab $failedHere $f.RunId $f.Sha }) 'an entry in the current ledger is decisive: no fallback past a failed current entry'
    Reset-ColdLab
    # The real launcher: an inadmissible producer refuses before admission, with no ledger entry, evidence, root or copy.
    $probeBudgets = Join-Path $testRoot 'budgets'; [void][IO.Directory]::CreateDirectory($probeBudgets)
    $probeRun = 'cav-cold-admission-probe-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
    $priorBudgetRoot = $env:KMC_WORKFLOW_BUDGET_ROOT; $env:KMC_WORKFLOW_BUDGET_ROOT = $probeBudgets
    $priorPreference = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
    try {
        $probeMessage = Join-Path $testRoot 'probe-message.txt'
        $probeOut = & powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -Command ("try { & '" + (Join-Path $PSScriptRoot 'runtime\Invoke-KingmakerRuntimeScenario.ps1') + "' -Scenario cavalier-isolated-cold -RunId " + $probeRun +
            " -PackagePath '" + (Join-Path $testRoot 'absent.zip') + "' -PersistenceSourceRunId cavalier-create-absent-" + $probeRun + " -ExpectedPersistenceSourceSha256 " + ('0' * 64) +
            " -WhatIf } catch { [IO.File]::WriteAllText('" + $probeMessage + "', `$_.Exception.Message); exit 3 }") 2>&1
        $probeExit = $LASTEXITCODE
    } finally { $env:KMC_WORKFLOW_BUDGET_ROOT = $priorBudgetRoot; $ErrorActionPreference = $priorPreference }
    $probeText = if (Test-Path -LiteralPath $probeMessage) { [IO.File]::ReadAllText($probeMessage) } else { '' }
    Check ($probeExit -eq 3 -and $probeText.Contains('JSON file is missing') -and $probeText.Contains('runtime-evidence\cavalier-create-absent-' + $probeRun + '\runtime-result.json') -and @(Get-ChildItem -LiteralPath $probeBudgets -Force).Count -eq 0 -and
        -not (Test-Path -LiteralPath (Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-evidence') $probeRun)) -and
        -not (Test-Path -LiteralPath (Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-staging') ('persistence-' + $probeRun)))) 'the real launcher refuses an absent producer before admission: no ledger entry, evidence, root or copy'
    $coldTokens = $null; $coldParseErrors = $null
    $coldAst = [Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'runtime\Invoke-KingmakerRuntimeScenario.ps1'), [ref]$coldTokens, [ref]$coldParseErrors)
    $coldCalls = @($coldAst.FindAll({ param($n) $n -is [Management.Automation.Language.CommandAst] -and $n.GetCommandName() -ceq 'Get-KmcCavalierColdSource' }, $true) | ForEach-Object { $_.Extent.StartOffset })
    $admissionAt = @($coldAst.FindAll({ param($n) $n -is [Management.Automation.Language.CommandAst] -and $n.GetCommandName() -ceq 'Request-KmcWorkflowAdmission' }, $true) | ForEach-Object { $_.Extent.StartOffset })
    $copyAt = $launcherForCold.IndexOf('Copy-Item -LiteralPath $currentColdSource.path -Destination $coldCopy')
    Check ($coldCalls.Count -eq 2 -and $admissionAt.Count -ge 1 -and $coldCalls[0] -lt ($admissionAt | Measure-Object -Minimum).Minimum -and $copyAt -gt $coldCalls[1] -and $coldCalls[1] -gt ($admissionAt | Measure-Object -Minimum).Minimum) 'the launcher proves the producer before admission and again under the lock before the copy'
    $resultReader = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime\Test-RuntimeResult.ps1'))
    Check ($resultReader.Contains('[void](Assert-KmcCavalierCreateEvidence $request $result (Get-KmcLabRoot))') -and $coldSourceText.Contains('$verified = Assert-KmcCavalierCreateEvidence $producerRequest $producerResult $LabRoot')) 'the final reader and the cold admission share one create evidence contract'
}
finally {
    if ([IO.Directory]::Exists($testRoot)) { [IO.Directory]::Delete($testRoot, $true) }
}
Write-Output ('CAVALIER ISOLATED CREATE PASS=' + $script:pass + ' FAIL=' + $script:fail + '; offline readers and source patterns, not a native run')
if ($script:fail -ne 0) { exit 1 }
exit 0
