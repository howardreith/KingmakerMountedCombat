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
    function New-GameResult {
        $control = [ordered]@{ id = 'main-1'; blueprint = ('ee' * 16); characterLevel = 1; classes = @('aa:1'); featureCount = 20; cavalierLevel = 0; hasPet = $false }
        $ci = [ordered]@{
            preset = [ordered]@{ source = 'main-campaign'; guid = ('11' * 16); area = $area; makeAutosave = $true; charGen = $true; presetPlayer = $false; companions = 0 }
            isolation = [ordered]@{ root = [IO.Path]::GetFullPath((Join-Path (Get-KmcLabRoot) 'runtime-staging\persistence-cavalier-create-test\Saved Games')); runtimeBound = $true; nativeBound = $true }
            world = [ordered]@{ area = $area; gameId = $gameId; frozenGameId = $gameId; autosaveWrites = 1; mainActor = 'main-1'; mainBlueprint = ('ee' * 16) }
            builderLevels = @(); orders = @('Sword'); orderSkill = [ordered]@{ skill = 'SkillLoreReligion'; classSkill = $true }
            owner = [ordered]@{ id = 'hired-1'; characterLevel = 1; rank = 1; ownedPets = 1; classes = @('CavalierClass:1') }
            pet = [ordered]@{ id = 'pet-1'; blueprint = '4016c7db400ab721ff125aef9e65e202'; master = 'hired-1'; characterLevel = 2 }
            control = [ordered]@{ before = $control; after = $control }
            manual = [ordered]@{ fileName = 'Manual_1_KMC_CAV.zks'; gameId = $gameId; gameName = 'Native Hero'; area = $area; sha256 = ('5a' * 32); length = 1000 }
            assertionPassCount = 12; assertionFailCount = 0; errors = @(); stage = 6 }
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
            managedControlFactCount = 1; duplicateControlFactCount = 0; managedHotbarSlotCount = 1; overlayObjectPresent = $false; controlServiceSerializationSuspended = $false
            saveRequestCount = 2; loadRequestCount = 0; frameCount = 900; elapsedSeconds = 60.0; errors = @()
            cavalierIsolatedCreate = $ci }
    }
    function Test-GameResult($Game) {
        foreach ($path in @($requestPath, $gameResultPath)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
        Write-KmcJsonAtomic $requestPath (New-Request)
        Write-KmcJsonAtomic $gameResultPath $Game
        & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeGameResult.ps1') -GameResultPath $gameResultPath -RequestPath $requestPath -FingerprintPath $fingerprintPath -ExpectedProcessId $PID -NotBeforeUtc $started.AddSeconds(-1)
    }
    Check (-not (Refused { Test-GameResult (New-GameResult) })) 'game-result reader accepts an exact isolated-create PASS (world loaded, two saves, twelve assertions)'
    $mutations = [ordered]@{
        'without its observation' = { param($g) $g.Remove('cavalierIsolatedCreate') }
        'with eleven assertions' = { param($g) $g.cavalierIsolatedCreate.assertionPassCount = 11 }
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
        $goodLeaves = @([ordered]@{ name = 'Auto_1.zks'; directory = $false; length = 10; sha256 = ('6b' * 32) }, [ordered]@{ name = 'Manual_1_KMC_CAV.zks'; directory = $false; length = 10; sha256 = ('5a' * 32) })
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
    try {
        $coldFinalRequest = New-ColdRequest $coldEvidenceRoot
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
    }
    finally { if ([IO.Directory]::Exists($coldEvidenceRoot)) { [IO.Directory]::Delete($coldEvidenceRoot, $true) } }
    foreach ($name in $coldMutations.Keys) {
        $g = New-ColdGameResult; & $coldMutations[$name] $g
        Check (Refused { Test-ColdGameResult $g }) "game-result reader refuses an isolated-cold PASS $name"
    }
    $launcherForCold = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime\Invoke-KingmakerRuntimeScenario.ps1'))
    Check ($launcherForCold.Contains("`$currentColdSource=Get-KmcCavalierColdSource `$PersistenceSourceRunId `$ExpectedPersistenceSourceSha256") -and
        $launcherForCold.Contains("throw 'The cold producer is not a passed Cavalier isolated-create run with its preserved game result.'") -and
        $launcherForCold.Contains("Assert-KmcNotHardLink `$coldCopy 'isolated cold copy'") -and $launcherForCold.Contains("`$errors.Add('The isolated cold root no longer holds exactly its unchanged copied Manual: '")) 'the launcher re-proves the passed producer under the lock, makes an ordinary copy and fails if the copy changes or the root gains a leaf'

    # The launcher (source patterns, read through the PowerShell parser where order matters).
    $launcherPath = Join-Path $PSScriptRoot 'runtime\Invoke-KingmakerRuntimeScenario.ps1'
    $launcher = [IO.File]::ReadAllText($launcherPath)
    Check ($launcher.Contains("if([string]`$Scenario -ceq 'cavalier-isolated-create' -and (`$BaseGameOnly -or `$isObserver -or `$isManualReview -or `$SaveAccessAllowed)){throw")) 'the launcher refuses isolated-create with base-game, observer, manual review or save access'
    $tokens = $null; $parseErrors = $null
    $ast = [System.Management.Automation.Language.Parser]::ParseFile($launcherPath, [ref]$tokens, [ref]$parseErrors)
    $rootBlock = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.IfStatementAst] -and $n.Clauses[0].Item1.Extent.Text -ceq "`$Scenario-ceq'cavalier-isolated-create'" -and $n.Extent.Text.Contains("'owned isolated campaign root'") -and $n.Extent.Text.Contains('owner.json') }, $true)
    $launchCall = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -ceq 'Invoke-KmcFinalizeF1GameStart' }, $true)
    Check ($null -ne $rootBlock -and $null -ne $launchCall -and $rootBlock.Extent.StartOffset -lt $launchCall.Extent.StartOffset -and
        $rootBlock.Extent.Text.Contains("throw 'The isolated campaign root already exists; refusing ambiguous ownership.'") -and $rootBlock.Extent.Text.Contains("'Areas'")) 'the launcher makes the run''s own empty root (refusing an existing one) before the game starts'
    Check ($launcher.Contains("if([string]`$Scenario -cin @('cavalier-private-publication','cavalier-isolated-create')){") -and
        $launcher.Contains("-or`$Scenario-cin@('cavalier-private-publication','cavalier-isolated-create','cavalier-isolated-cold')){")) 'the launcher issues the publication authorization for isolated-create and the profile snapshot for both isolated scenarios'
    $inventory = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.IfStatementAst] -and $n.Clauses[0].Item1.Extent.Text -ceq "`$Scenario-ceq'cavalier-isolated-create'-and`$processExited" }, $true)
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
        $sprint8Text.Contains('!avoided.Contains(item)') -and $sprint8Text.Contains('var pending = controller.State.Selections.FirstOrDefault(selection => !selection.Selected && selection.CanSelectAnything(controller.State, controller.Preview));')) 'only the isolated-create hire avoids the faulting foreign alternate traits, by exact type and assembly; every selection is still filled'
    Check ($createText.Contains('if (createFailures.Count != 0) { FinishCavalierIsolatedCreate(service); return; }') -and $createText.IndexOf('if (createFailures.Count != 0) { FinishCavalierIsolatedCreate(service); return; }') -lt $createText.IndexOf('switch (createStage)')) 'every stage stops on an earlier failure (checked before the stage switch)'
}
finally {
    if ([IO.Directory]::Exists($testRoot)) { [IO.Directory]::Delete($testRoot, $true) }
}
Write-Output ('CAVALIER ISOLATED CREATE PASS=' + $script:pass + ' FAIL=' + $script:fail + '; offline readers and source patterns, not a native run')
if ($script:fail -ne 0) { exit 1 }
exit 0
