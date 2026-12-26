[CmdletBinding()]
param()
# Cavalier Sprint 01 bond (second follow-up): offline checks of the guarded lab-only private publication scenario
# (cavalier-private-publication). The real request and game-result readers judge
# synthetic files, the launcher's admission is read from its source, and the host's dispatch is pinned as source patterns.
# Nothing is built, launched, staged or written outside a temporary folder. Not native evidence: the native run is a
# separate guarded launch that needs the owner's consent.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime\RuntimeHarness.Common.ps1')

$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Refused([scriptblock]$Block) { try { & $Block | Out-Null; return $false } catch { return $true } }

$repoRoot = Get-KmcRepositoryRoot
$productVersion = [string]((Get-Content -Raw -LiteralPath (Join-Path $repoRoot 'version.json') | ConvertFrom-Json).productVersion)
$testParent = [IO.Path]::GetFullPath((Join-Path $repoRoot 'obj\cavalier-publication-tests'))
$testRoot = Assert-KmcChildPath (Join-Path $testParent ([Guid]::NewGuid().ToString('N'))) $testParent 'Cavalier publication test root'
$evidenceParent = [IO.Path]::GetFullPath((Join-Path (Get-KmcLabRoot) 'runtime-evidence'))
[void][IO.Directory]::CreateDirectory($testRoot)
try {
    $requestPath = Join-Path $testRoot 'runtime-request.json'
    $gameResultPath = Join-Path $testRoot 'runtime-game-result.json'
    $fingerprintPath = Join-Path $repoRoot 'planning\ENVIRONMENT-FINGERPRINT.json'
    $fingerprint = Read-KmcJson $fingerprintPath
    $gameAssembly = @($fingerprint.kingmaker.files | Where-Object role -eq 'gameplayAssembly')[0]
    $ummAssembly = @($fingerprint.kingmaker.files | Where-Object role -eq 'umm')[0]
    $harmonyAssembly = @($fingerprint.kingmaker.files | Where-Object role -eq 'harmony')[0]

    function New-Request([string]$Scenario, [int]$Schema = 1) {
        [ordered]@{
            schemaVersion = $Schema; runId = 'cavalier-test'; scenario = $Scenario
            branch = 'codex/mounted-combat-cavalier-bond'; commit = '0123456789abcdef0123456789abcdef01234567'
            productVersion = $productVersion; dllSha256 = ('ab' * 32); dllMvid = '07fa1e4d-8618-41b3-9b8d-faa17d3b26f7'
            transactionToken = ('cd' * 32); evidenceRoot = (Join-Path $evidenceParent 'cavalier-test')
            saveAccessAllowed = $false; saveName = $null
        }
    }
    function Test-Request($Request) {
        if (Test-Path -LiteralPath $requestPath) { Remove-Item -LiteralPath $requestPath -Force }
        Write-KmcJsonAtomic $requestPath $Request
        & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeRequest.ps1') -RequestPath $requestPath
    }

    # Requests: the scenario is an exact schema-v1 no-save request; it is not admitted as save-backed or with a save.
    foreach ($scenario in @('cavalier-private-publication','cavalier-outfit-photo')) {
        Check (-not (Refused { Test-Request (New-Request $scenario) })) "request reader accepts the exact no-save $scenario request"
        $withSave = New-Request $scenario; $withSave.saveAccessAllowed = $true; $withSave.saveName = 'KMC_AUTOMATION_WORKING'
        Check (Refused { Test-Request $withSave }) "request reader refuses $scenario with save access"
        Check (Refused { Test-Request (New-Request $scenario 2) }) "request reader refuses $scenario as a save-backed (schema-2) request"
    }
    Check (Refused { Test-Request (New-Request 'cavalier-private-publication-hold') }) 'request reader refuses the withdrawn held variant and any other schema-v1 scenario'
    $requestReader = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime\Test-RuntimeRequest.ps1'))
    Check ([regex]::Matches($requestReader, 'cavalier-private-publication').Count -eq 1 -and @(Get-KmcSaveBackedRuntimeScenarios | Where-Object { $_ -clike 'cavalier*' }).Count -eq 0) 'the Cavalier scenario appears only in the schema-v1 rule: no save-backed allowlist names it'

    # The final result reader: a publication PASS needs its preserved game result, matching the recorded digest.
    $evidenceTestRoot = Assert-KmcChildPath (Join-Path $evidenceParent ('cavalier-test-' + [Guid]::NewGuid().ToString('N'))) $evidenceParent 'Cavalier publication evidence test root'
    [void][IO.Directory]::CreateDirectory($evidenceTestRoot)
    try {
        $finalRequest = New-Request 'cavalier-private-publication'; $finalRequest.evidenceRoot = $evidenceTestRoot
        if (Test-Path -LiteralPath $requestPath) { Remove-Item -LiteralPath $requestPath -Force }
        Write-KmcJsonAtomic $requestPath $finalRequest
        $preserved = Join-Path $evidenceTestRoot 'runtime-game-result.json'
        [IO.File]::WriteAllText($preserved, '{"preserved":true}')
        $finalResultPath = Join-Path $testRoot 'runtime-result.json'
        function Test-FinalResult([string]$Digest) {
            if (Test-Path -LiteralPath $finalResultPath) { Remove-Item -LiteralPath $finalResultPath -Force }
            Write-KmcJsonAtomic $finalResultPath ([ordered]@{ schemaVersion = 1; runId = 'cavalier-test'; scenario = 'cavalier-private-publication'; status = 'PASS'
                branch = $finalRequest.branch; commit = $finalRequest.commit; productVersion = $productVersion; dllSha256 = $finalRequest.dllSha256; dllMvid = $finalRequest.dllMvid
                transactionToken = $finalRequest.transactionToken; startedAtUtc = '2026-12-13T00:00:00Z'; completedAtUtc = '2026-12-13T00:00:01Z'; modsRestored = $true
                saveProtectionPassed = $true; gameResultSha256 = $Digest; errors = @() })
            & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeResult.ps1') -ResultPath $finalResultPath -RequestPath $requestPath
        }
        Check (-not (Refused { Test-FinalResult (Get-KmcSha256 $preserved) })) 'final reader accepts a publication PASS whose preserved game result matches its digest'
        Check (Refused { Test-FinalResult ('e' * 64) }) 'final reader refuses a publication PASS whose preserved game result does not match its digest'
        Remove-Item -LiteralPath $preserved -Force
        Check (Refused { Test-FinalResult ('e' * 64) }) 'final reader refuses a publication PASS whose game result is missing'
    }
    finally { if ([IO.Directory]::Exists($evidenceTestRoot)) { [IO.Directory]::Delete($evidenceTestRoot, $true) } }

    # Game results: the smoke's exact fields plus the Cavalier observation.
    $started = [DateTimeOffset]::UtcNow.AddSeconds(-2)
    function New-GameResult([string]$Scenario) {
        $before = @('0937bec61c0dabc468428f496580c721', '17844e8d4e7e46c4bac4a1a1a7b8ec5e')
        $guid = 'a6e90935699aeabbd4a3f3b15fe9f5f0'
        $cp = [ordered]@{ classGuid = $guid; classListBefore = $before; publishError = $null; classListPublished = @($before[0], $guid, $before[1])
            classesListed = @(@{ id = $before[0]; name = 'Alchemist'; prestige = $false }, @{ id = $guid; name = 'Cavalier'; prestige = $false }, @{ id = $before[1]; name = 'Fighter'; prestige = $false })
            withdrawError = $null; withdrawAttempts = 1; classListAfter = $before; assertionPassCount = 5; assertionFailCount = 0; errors = @(); status = 'PASS' }
        [ordered]@{
            schemaVersion = 1; runId = 'cavalier-test'; scenario = $Scenario; status = 'PASS'; branch = 'codex/mounted-combat-cavalier-bond'
            commit = '0123456789abcdef0123456789abcdef01234567'; productVersion = $productVersion; dllSha256 = ('ab' * 32)
            dllMvid = '07fa1e4d-8618-41b3-9b8d-faa17d3b26f7'; transactionToken = ('cd' * 32)
            startedAtUtc = $started.ToString('o'); completedAtUtc = [DateTimeOffset]::UtcNow.ToString('o'); loadedModId = 'KingmakerMountedCombat'
            gameVersion = [string]$fingerprint.kingmaker.displayVersion; gameAssemblySha256 = [string]$gameAssembly.sha256; gameAssemblyMvid = [string]$gameAssembly.mvid
            ummVersion = '0.33.0.0'; ummSha256 = [string]$ummAssembly.sha256; harmony12Version = '1.2.0.1'; harmony12Sha256 = [string]$harmonyAssembly.sha256
            relationshipState = 'Unmounted'; movementExperimentEnabled = $true; processId = $PID; currentGameMode = 'None'; loadedAreaPresent = $false
            expectedModId = 'KingmakerMountedCombat'; expectedProductVersion = $productVersion; gamePresent = $true
            shippedMovementExperimentEnabled = $true; shippedPairedActivationEnabled = $false
            shippedUnifiedMountedTurnEnabled = $false; shippedPairedCommandSchedulerEnabled = $false
            shippedDiagnosticOverlayEnabled = $false; settingsMutatedByScenario = $false
            relationshipTransitionInFlight = $false; registeredRelationshipShellCount = 0
            relationshipProcessBindingCount = 0; poisonedExecutionContextCount = 0
            nativeCastRequestCount = 0; dispatchAcceptedCount = 0; dispatchRejectedCount = 0
            pairedActivationPresent = $false; pairedPartnerContextPresent = $false
            managedControlFactCount = 0; duplicateControlFactCount = 0; managedHotbarSlotCount = 0
            overlayObjectPresent = $false; controlServiceSerializationSuspended = $false
            saveRequestCount = 0; loadRequestCount = 0; frameCount = 10; elapsedSeconds = 1.0; errors = @()
            cavalierPublication = $cp
        }
    }
    # The bootstrap writer's shape: FAIL, no publication observation, every service observation null, zero frames, time and requests.
    function New-BootstrapResult([string]$Scenario) {
        $g = New-GameResult $Scenario; $g.status = 'FAIL'; $g.errors = @('Bootstrap failure: InvalidOperationException'); $g.Remove('cavalierPublication')
        foreach ($name in @('shippedMovementExperimentEnabled','shippedPairedActivationEnabled','shippedUnifiedMountedTurnEnabled','shippedPairedCommandSchedulerEnabled','shippedDiagnosticOverlayEnabled',
            'relationshipTransitionInFlight','registeredRelationshipShellCount','relationshipProcessBindingCount','poisonedExecutionContextCount','nativeCastRequestCount','dispatchAcceptedCount',
            'dispatchRejectedCount','pairedActivationPresent','pairedPartnerContextPresent','managedControlFactCount','duplicateControlFactCount','managedHotbarSlotCount','overlayObjectPresent',
            'controlServiceSerializationSuspended')) { $g[$name] = $null }
        $g.frameCount = 0; $g.elapsedSeconds = 0.0; $g.movementExperimentEnabled = $false
        return $g
    }
    function Test-GameResult([string]$Scenario, $Game) {
        foreach ($path in @($requestPath, $gameResultPath)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
        Write-KmcJsonAtomic $requestPath (New-Request $Scenario)
        Write-KmcJsonAtomic $gameResultPath $Game
        & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeGameResult.ps1') -GameResultPath $gameResultPath -RequestPath $requestPath -FingerprintPath $fingerprintPath -ExpectedProcessId $PID -NotBeforeUtc $started.AddSeconds(-1)
    }
    foreach ($scenario in @('cavalier-private-publication')) {
        Check (-not (Refused { Test-GameResult $scenario (New-GameResult $scenario) })) "game-result reader accepts an exact $scenario PASS"
        $g = New-GameResult $scenario; $g.Remove('cavalierPublication')
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario result without its observation"
        $g = New-GameResult $scenario; $g.cavalierPublication.classListPublished = $g.cavalierPublication.classListBefore
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS whose published list lacks the Cavalier"
        $g = New-GameResult $scenario; $g.cavalierPublication.classListAfter = $g.cavalierPublication.classListPublished
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS that was not restored exactly"
        $g = New-GameResult $scenario; $cpg = $g.cavalierPublication; $cpg.classListPublished = @($cpg.classListBefore + $cpg.classGuid); $cpg.classesListed = @($cpg.classesListed[0], $cpg.classesListed[2], $cpg.classesListed[1])
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS whose Cavalier stands last instead of in its place by name"
        $g = New-GameResult $scenario; $g.cavalierPublication.Remove('classesListed')
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS that does not record the listed classes by name"
        $g = New-GameResult $scenario; $cpg = $g.cavalierPublication; $cpg.classListBefore = @($cpg.classListBefore + $cpg.classGuid)
        $cpg.classListPublished = @($cpg.classListBefore + $cpg.classGuid); $cpg.classListAfter = $cpg.classListBefore
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS whose class was already listed before publication (lists otherwise consistent)"
        $g = New-GameResult $scenario; $g.cavalierPublication.classListBefore = $null; $g.cavalierPublication.classListAfter = $null; $g.cavalierPublication.classListPublished = @($null, 'a6e90935699aeabbd4a3f3b15fe9f5f0')
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS with null class lists"
        $g = New-GameResult $scenario; $cpg = $g.cavalierPublication; $cpg.classListBefore = @($cpg.classListBefore[0], $null); $cpg.classListPublished = @($cpg.classListBefore + $cpg.classGuid); $cpg.classListAfter = $cpg.classListBefore
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS with a null element in otherwise consistent lists"
        $g = New-GameResult $scenario; $cpg = $g.cavalierPublication; $one = [string]$cpg.classListBefore[0]; $cpg.classListBefore = $one; $cpg.classListAfter = $one; $cpg.classListPublished = @($one, $cpg.classGuid)
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS whose class lists are scalars, not arrays"
        $g = New-BootstrapResult $scenario
        Check (-not (Refused { Test-GameResult $scenario $g })) "game-result reader records a $scenario bootstrap FAIL (services not observed) that has no publication observation"
        $g = New-BootstrapResult $scenario; $g.loadRequestCount = 1
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a bootstrap-shaped $scenario FAIL that reports a load request"
        $g = New-BootstrapResult $scenario; $g['registeredRelationshipShellCount'] = 1
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a bootstrap-shaped $scenario FAIL that reports an observed service count"
        $g = New-GameResult $scenario; $g.status = 'FAIL'; $g.errors = @('Runtime automation aborted'); $g.Remove('cavalierPublication')
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario FAIL after startup that lost its publication observation"
        $g = New-GameResult $scenario; $g.status = 'FAIL'; $g.errors = @('smoke observation fault'); $g.Remove('cavalierPublication'); $g['shippedMovementExperimentEnabled'] = $null
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario FAIL after startup (frames counted) whose observation was lost, even with a not-observed setting"
        $g = New-BootstrapResult $scenario; $g.frameCount = $null
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a bootstrap-shaped $scenario FAIL whose frame count is null (only that field changed)"
        $g = New-BootstrapResult $scenario; $g.elapsedSeconds = $null
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a bootstrap-shaped $scenario FAIL whose elapsed time is null (only that field changed)"
        $g = New-BootstrapResult $scenario; $g.frameCount = 10
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a bootstrap-shaped $scenario FAIL with counted frames (only that field changed)"
        $g = New-GameResult $scenario; $g.status = 'FAIL'; $g.errors = @('Runtime automation exceeded the bounded 300-second in-process deadline.'); $g.currentGameMode = 'Unavailable'; $g.gamePresent = $false
        $g.cavalierPublication = [ordered]@{ assertionPassCount = 0; assertionFailCount = 1; errors = @('Runtime automation exceeded the bounded 300-second in-process deadline.'); status = 'FAIL' }
        Check (-not (Refused { Test-GameResult $scenario $g })) "game-result reader records an early $scenario FAIL whose game mode is Unavailable"
        $g = New-GameResult $scenario; $g.currentGameMode = 'Dialog'
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS observed in the dialog game mode"
        $g = New-GameResult $scenario; $g.cavalierPublication.Remove('errors'); $g.cavalierPublication.assertionFailCount = $null
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS without an error list and with a null failure count"
        $g = New-GameResult $scenario; $g.cavalierPublication.Remove('withdrawAttempts')
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS that records no withdrawal call"
        $g = New-GameResult $scenario; $g.cavalierPublication.assertionPassCount = 4
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS with fewer than five assertions"
        $g = New-GameResult $scenario; $g.status = 'FAIL'; $g.errors = @('Cavalier publication FAIL'); $g.cavalierPublication.status = 'FAIL'; $g.cavalierPublication.errors = @('the list was not restored'); $g.cavalierPublication.assertionFailCount = 1
        Check (-not (Refused { Test-GameResult $scenario $g })) "game-result reader records a structured $scenario FAIL"
        $g = New-GameResult $scenario; $g.cavalierPublication.classGuid = 'f2a0e3c1b4d5968778695a4b3c2d1e0f'; $g.cavalierPublication.classListPublished = @($g.cavalierPublication.classListBefore + 'f2a0e3c1b4d5968778695a4b3c2d1e0f')
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS that published another class"
        $g = New-GameResult $scenario; $g.cavalierPublication.classListAfter = @(($g.cavalierPublication.classListBefore -join ','))
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS whose restored list only joins to the original (element by element)"
        $g = New-GameResult $scenario; $g.status = 'FAIL'; $g.errors = @('The Cavalier class is not registered: Faulted')
        $g.cavalierPublication = [ordered]@{ assertionPassCount = 0; assertionFailCount = 1; errors = @('The Cavalier class is not registered: Faulted'); status = 'FAIL' }
        Check (-not (Refused { Test-GameResult $scenario $g })) "game-result reader records a $scenario FAIL from before publication (no class lists)"
        $g = New-GameResult $scenario; $g.status = 'FAIL'; $g.errors = @('Mod-load smoke observed active state: overlayObjectPresent')
        Check (-not (Refused { Test-GameResult $scenario $g })) "game-result reader records an overall FAIL from the smoke observation after a passing publication"
        $g = New-GameResult $scenario; $g.cavalierPublication.status = 'FAIL'; $g.cavalierPublication.errors = @('x')
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses an overall PASS carrying a failed publication"
    }
    $g = New-GameResult 'mod-load-smoke'
    Check (Refused { Test-GameResult 'mod-load-smoke' $g }) 'game-result reader refuses a mod-load smoke result carrying a Cavalier observation (the smoke stays exact)'
    $g = New-GameResult 'mod-load-smoke'; $g.Remove('cavalierPublication')
    Check (-not (Refused { Test-GameResult 'mod-load-smoke' $g })) 'game-result reader still accepts the exact mod-load smoke result'

    # The outfit pictures: a publication result with six pictures, read against files of the run's own evidence folder.
    . (Join-Path $PSScriptRoot 'runtime\CavalierOutfit.ps1')
    $outfitSource = [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Integration\CavalierOutfitPhoto.cs'))
    $sourceRows = @([regex]::Matches($outfitSource, '(?s)Name = "([^"]+)", Primary = (\d+), Secondary = (\d+),.*?Male = new\[\] \{ ([^}]*) \},\s*Female = new\[\] \{ ([^}]*) \}') | ForEach-Object {
        $_.Groups[1].Value + '|' + $_.Groups[2].Value + '|' + $_.Groups[3].Value + '|' + ($_.Groups[4].Value -replace '[" ]', '') + '|' + ($_.Groups[5].Value -replace '[" ]', '') })
    $readerRows = @($KmcCavalierOutfits | ForEach-Object { $_.name + '|' + $_.primary + '|' + $_.secondary + '|' + ($_.Male -join ',') + '|' + ($_.Female -join ',') })
    Check ($sourceRows.Count -eq 3 -and ($sourceRows -join "`n") -ceq ($readerRows -join "`n")) 'the picture reader names the same three outfits, parts and colors as the game code'
    Check (@([regex]::Matches($outfitSource, 'Chosen => Candidates\[(\d)\];')).Count -eq 1 -and $KmcCavalierOutfits[[int][regex]::Match($outfitSource, 'Chosen => Candidates\[(\d)\];').Groups[1].Value].name -ceq $KmcCavalierOutfitChosen) 'the picture reader names the same chosen outfit as the game code'
    $outfitRoot = Assert-KmcChildPath (Join-Path $evidenceParent ('cavalier-outfit-' + [Guid]::NewGuid().ToString('N'))) $evidenceParent 'Cavalier outfit evidence test root'
    [void][IO.Directory]::CreateDirectory((Join-Path $outfitRoot 'outfit'))
    try {
        # Only the header of a PNG file is read, so the rest is filler that differs from picture to picture.
        function Write-TestPicture([string]$Path, [int]$Width, [int]$Height, [byte]$Filler, [int]$Length = 120000) {
            $data = New-Object byte[] $Length
            [byte[]]$head = 137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82,0,0,($Width -shr 8),($Width -band 255),0,0,($Height -shr 8),($Height -band 255)
            [Array]::Copy($head, $data, $head.Length); $data[$Length - 1] = $Filler
            [IO.File]::WriteAllBytes($Path, $data)
        }
        function Update-TestPicture($Row) { $path = Join-Path $outfitRoot $Row.file; $Row.bytes = [int](Get-Item -LiteralPath $path).Length; $Row.sha256 = Get-KmcSha256 $path }
        function New-OutfitResult {
            Get-ChildItem -LiteralPath (Join-Path $outfitRoot 'outfit') | Remove-Item -Force
            $pictures = @(for ($index = 0; $index -lt 6; $index++) {
                $outfit = $KmcCavalierOutfits[$index % 3]; $gender = if ($index -lt 3) { 'Male' } else { 'Female' }
                $row = [ordered]@{ candidate = $outfit.name; gender = $gender; classGuid = 'a6e90935699aeabbd4a3f3b15fe9f5f0'; parts = @($outfit.$gender); primary = $outfit.primary; secondary = $outfit.secondary
                    textures = 38; frame = 1000 + 100 * $index; width = 1920; height = 1200; bytes = 0; sha256 = ''; file = 'outfit/' + $outfit.name.Substring(0, 1) + $(if ($gender -ceq 'Male') { '-man.png' } else { '-woman.png' }) }
                Write-TestPicture (Join-Path $outfitRoot $row.file) 1920 1200 ($index + 1)
                Update-TestPicture $row
                $row
            })
            $game = New-GameResult 'cavalier-outfit-photo'
            $chosen = $KmcCavalierOutfits[1]
            $own = [ordered]@{ gender = 'Male'; classGuid = 'a6e90935699aeabbd4a3f3b15fe9f5f0'; parts = @($chosen.Male); primary = $chosen.primary; secondary = $chosen.secondary; textures = 38; frame = 900 }
            $game.cavalierPublication.outfit = [ordered]@{ step = 'the closed screen'; own = $own; pictures = $pictures; cancelled = $true; restored = $true }
            return $game
        }
        function Test-OutfitResult($Game) {
            foreach ($path in @($requestPath, $gameResultPath)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
            $outfitRequest = New-Request 'cavalier-outfit-photo'; $outfitRequest.evidenceRoot = $outfitRoot
            Write-KmcJsonAtomic $requestPath $outfitRequest
            Write-KmcJsonAtomic $gameResultPath $Game
            & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeGameResult.ps1') -GameResultPath $gameResultPath -RequestPath $requestPath -FingerprintPath $fingerprintPath -ExpectedProcessId $PID -NotBeforeUtc $started.AddSeconds(-1)
        }
        # The reason matters: a case refused for another reason proves nothing.
        function OutfitRefusal($Game) { try { Test-OutfitResult $Game | Out-Null; return '' } catch { return $_.Exception.Message } }
        Check ((OutfitRefusal (New-OutfitResult)) -ceq '') 'game-result reader accepts six exact outfit pictures'
        $cases = [ordered]@{
            'whose Cavalier stands last instead of in its place' = @('not in its place by name', { param($g) $p = $g.cavalierPublication; $p.classListPublished = @($p.classListBefore + $p.classGuid); $p.classesListed = @($p.classesListed[0], $p.classesListed[2], $p.classesListed[1]) })
            'without the listed classes by name' = @('were not recorded', { param($g) $g.cavalierPublication.Remove('classesListed') })
            'without its record' = @('no record', { param($g) $g.cavalierPublication.Remove('outfit') })
            'without what the class itself wears' = @('what the class itself wears', { param($g, $o) $o.own = $null })
            'from before the class had an own outfit' = @('property set is not exact', { param($g, $o) $o.Remove('own') })
            'whose class itself wears other parts' = @('does not wear B harness', { param($g, $o) $o.own.parts = @($o.pictures[0].parts) })
            'whose class itself wears other colors' = @('does not wear B harness', { param($g, $o) $o.own.primary = 7 })
            'whose own outfit is another class''s' = @('does not wear B harness', { param($g, $o) $o.own.classGuid = '0937bec61c0dabc468428f496580c721' })
            'whose own outfit was read after a picture' = @('not taken after', { param($g, $o) $o.own.frame = 1000 })
            'with five pictures' = @('Six outfit pictures', { param($g, $o) $o.pictures = @($o.pictures[0..4]) })
            'with a missing picture file' = @('exactly the six pictures', { param($g, $o) Remove-Item -LiteralPath (Join-Path $outfitRoot 'outfit/B-man.png') -Force })
            'with a picture file under another name' = @('on the man is missing', { param($g, $o) Move-Item -LiteralPath (Join-Path $outfitRoot 'outfit/B-man.png') -Destination (Join-Path $outfitRoot 'outfit/D-man.png') })
            'with a stray file' = @('exactly the six pictures', { param($g, $o) [IO.File]::WriteAllText((Join-Path $outfitRoot 'outfit/other.txt'), 'x') })
            'whose file size differs from the record' = @('wrong size: 120000 bytes', { param($g, $o) $o.pictures[1].bytes = 120001 })
            'with a picture too small to show a screen' = @('wrong size: 5000 bytes', { param($g, $o) Write-TestPicture (Join-Path $outfitRoot 'outfit/B-man.png') 1920 1200 2 5000; Update-TestPicture $o.pictures[1] })
            'with a picture of another width and height' = @('wrong size: 1280 x 720', { param($g, $o) Write-TestPicture (Join-Path $outfitRoot 'outfit/B-man.png') 1280 720 2; Update-TestPicture $o.pictures[1]; $o.pictures[1].width = 1280; $o.pictures[1].height = 720 })
            'whose recorded width is not the picture''s' = @('wrong size: 1920 x 1200', { param($g, $o) $o.pictures[1].width = 1919 })
            'with a file that is no picture' = @('not a PNG', { param($g, $o) [IO.File]::WriteAllBytes((Join-Path $outfitRoot 'outfit/B-man.png'), (New-Object byte[] 120000)); Update-TestPicture $o.pictures[1] })
            'with a picture changed after the game took it' = @('not the one the game took', { param($g, $o) Write-TestPicture (Join-Path $outfitRoot 'outfit/B-man.png') 1920 1200 99 })
            'with the same picture twice' = @('is the same as', { param($g, $o) Copy-Item -LiteralPath (Join-Path $outfitRoot 'outfit/A-man.png') -Destination (Join-Path $outfitRoot 'outfit/B-man.png') -Force; Update-TestPicture $o.pictures[1] })
            'that names another candidate' = @('not candidate', { param($g, $o) $o.pictures[1].candidate = 'A surcoat' })
            'that names another gender' = @('not gender', { param($g, $o) $o.pictures[1].gender = 'Female' })
            'that names another class' = @('another class', { param($g, $o) $o.pictures[1].classGuid = '0937bec61c0dabc468428f496580c721' })
            'that wears another part' = @('other parts', { param($g, $o) $o.pictures[1].parts = @($o.pictures[0].parts) })
            'in other colors' = @('other colors', { param($g, $o) $o.pictures[1].primary = 18 })
            'that did not check its textures' = @('property set is not exact', { param($g, $o) $o.pictures[3].Remove('textures') })
            'without any texture' = @('without textures', { param($g, $o) $o.pictures[3].textures = 0 })
            'whose pictures are not in order of time' = @('not taken after', { param($g, $o) $o.pictures[1].frame = 1000 })
            'whose picture has another file name' = @('is named', { param($g, $o) $o.pictures[1].file = 'outfit/A-man.png' })
            'with an unknown field in a picture' = @('property set is not exact', { param($g, $o) $o.pictures[1]['error'] = 'x' })
            'that did not cancel the screen' = @('not cancelled', { param($g, $o) $o.cancelled = $false })
            'that did not give everything back' = @('did not go back', { param($g, $o) $o.restored = $false })
        }
        foreach ($case in $cases.Keys) {
            $g = New-OutfitResult; $outfitRecord = $g.cavalierPublication.outfit
            [void](& $cases[$case][1] $g $outfitRecord)
            $reason = OutfitRefusal $g
            Check ($reason.Contains($cases[$case][0])) ("game-result reader refuses an outfit PASS $case" + $(if ($reason) { ' (' + $reason + ')' } else { '' }))
        }
        $g = New-OutfitResult; $g.status = 'FAIL'; $g.errors = @('the screen stayed blank'); $g.cavalierPublication.status = 'FAIL'; $g.cavalierPublication.errors = $g.errors; $g.cavalierPublication.assertionFailCount = 1
        $g.cavalierPublication.outfit.pictures = @(); $g.cavalierPublication.outfit.cancelled = $false
        Check ((OutfitRefusal $g) -ceq '') 'game-result reader records an outfit FAIL with what it had reached'
        $g = New-GameResult 'cavalier-private-publication'; $g.cavalierPublication.outfit = [ordered]@{ step = 'x' }
        Check (Refused { Test-GameResult 'cavalier-private-publication' $g }) 'game-result reader refuses a publication PASS that carries outfit pictures'

        # The final reader reads the pictures again.
        $preserved = Join-Path $outfitRoot 'runtime-game-result.json'; $finalResultPath = Join-Path $testRoot 'outfit-result.json'
        Test-OutfitResult (New-OutfitResult) | Out-Null
        [IO.File]::Copy($gameResultPath, $preserved, $true)
        function Test-FinalOutfit {
            if (Test-Path -LiteralPath $finalResultPath) { Remove-Item -LiteralPath $finalResultPath -Force }
            $finalOutfitRequest = Read-KmcJson $requestPath
            Write-KmcJsonAtomic $finalResultPath ([ordered]@{ schemaVersion = 1; runId = 'cavalier-test'; scenario = 'cavalier-outfit-photo'; status = 'PASS'
                branch = $finalOutfitRequest.branch; commit = $finalOutfitRequest.commit; productVersion = $productVersion; dllSha256 = $finalOutfitRequest.dllSha256; dllMvid = $finalOutfitRequest.dllMvid
                transactionToken = $finalOutfitRequest.transactionToken; startedAtUtc = '2026-12-25T00:00:00Z'; completedAtUtc = '2026-12-25T00:00:01Z'; modsRestored = $true
                saveProtectionPassed = $true; gameResultSha256 = (Get-KmcSha256 $preserved); errors = @() })
            & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeResult.ps1') -ResultPath $finalResultPath -RequestPath $requestPath
        }
        Check (-not (Refused { Test-FinalOutfit })) 'final reader accepts an outfit PASS with its game result and pictures'
        Remove-Item -LiteralPath (Join-Path $outfitRoot 'outfit/C-woman.png') -Force
        Check (Refused { Test-FinalOutfit }) 'final reader refuses an outfit PASS that has lost a picture'
    }
    finally { if ([IO.Directory]::Exists($outfitRoot)) { [IO.Directory]::Delete($outfitRoot, $true) } }

    # The launcher admits exactly the three no-save scenarios, and refuses base-game, observer and human-review modes for the Cavalier runs.
    $launcher = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime\Invoke-KingmakerRuntimeScenario.ps1'))
    Check ($launcher.Contains("`$noSaveScenarios=@('mod-load-smoke','cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent','cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold')") -and
        $launcher.Contains("`$isSaveBacked=@(`$noSaveScenarios|Where-Object { `$_ -ceq [string]`$Scenario }).Count -ne 1")) 'launcher treats exactly the smoke and the Cavalier scenario as no-save runs'
    Check ($launcher.Contains("if([string]`$Scenario -ceq 'cavalier-private-publication' -and (`$BaseGameOnly -or `$isObserver -or `$isManualReview)){throw")) 'launcher refuses base-game, observer and human-review modes for the Cavalier scenario'
    Check ($launcher.Contains("if([string]`$Scenario -ceq 'cavalier-outfit-photo' -and (`$BaseGameOnly -or `$isObserver -or `$isManualReview)){throw")) 'launcher refuses the same modes for the outfit pictures'
    Check ($launcher -match "(?s)if\(\[string\]\`$Scenario -ceq 'cavalier-outfit-photo'\)\{\s*if\(-not\`$PSBoundParameters\.ContainsKey\('TimeoutSeconds'\)\)\{\`$TimeoutSeconds=720\}\s*elseif\(\`$TimeoutSeconds-lt720\)\{throw") 'launcher declares the outfit pictures'' own 720-second outer budget'
    Check ($launcher.Contains("if(-not `$isSaveBacked){`$startupBinding['StartupSmokeScenario']=[string]`$Scenario}") -and
        $launcher.Contains('$isCavalierMinimal=Test-KmcCavalierMinimalCreate $Scenario $RunId ([bool]$BaseGameOnly)') -and
        $launcher.Contains('$isCavalierMinimalOwn=Test-KmcOwnProfile $Scenario $RunId ([bool]$BaseGameOnly) ($PSBoundParameters.ContainsKey(''RetainedDependencySelectionPath''))') -and
        $launcher.Contains('$ordinaryProfile=Test-KmcOrdinaryProfile $RunId $Scenario ([bool]$BaseGameOnly) ($PSBoundParameters.ContainsKey(''RetainedDependencySelectionPath''))') -and
        $launcher.Contains('-StartupSmoke:(-not $isSaveBacked -and (-not $BaseGameOnly -or $isCavalierPublic -or $isCavalierMinimal -or $isCavalierMinimalOwn -or $ordinaryProfile)) @startupBinding @suiteBinding') -and
        -not $launcher.Contains('-StartupSmokeScenario $Scenario')) 'launcher binds the startup-receipt scenario only for a no-save run including the minimal foundation (a save-backed launch binds none)'
    Check ($launcher.Contains("throw '-BootstrapOfflineCloudEvidence is restricted to the no-save mod-load-smoke scenario.'") -and $launcher.Contains("if(`$BootstrapOfflineCloudEvidence -and [string]`$Scenario -cne 'mod-load-smoke'){")) 'launcher keeps offline cloud bootstrap evidence to the smoke'

    # The host: dispatched only from the schema-v1 branch, never with the legacy overlay, withdrawn before a deadline failure.
    $hostRoot = Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics'
    $hostText = [IO.File]::ReadAllText((Join-Path $hostRoot 'RuntimeAutomationHost.cs'))
    $scenarioText = [IO.File]::ReadAllText((Join-Path $hostRoot 'RuntimeAutomationHost.CavalierPublication.cs'))
    Check ($hostText -match '!IsCavalierPublicationScenario\(request\.Scenario\) &&\s*!IsCavalierIsolatedCreateScenario\(request\.Scenario\) &&\s*!IsCavalierIsolatedColdScenario\(request\.Scenario\) &&\s*!Chunk7SmallFixtureScenario') 'host never creates the legacy overlay for the Cavalier scenario'
    Check ($hostText.Contains('if (request.Scenario == RuntimeRequest.CavalierOutfitScenario) hostDeadline = 480.0;')) 'host gives the outfit pictures alone their own 480-second deadline'
    Check (-not [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Integration\CavalierOutfitPhoto.cs')).Contains('TryGetResource')) 'an outfit loads no part itself: the creation screen would unload its textures'
    Check ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics\RuntimeAutomationHost.CavalierOutfit.cs')) -match '(?s)^(?:(?!CavalierOutfitPhoto\.Dress\().)*OutfitDrawn\(cavalier, CavalierOutfitPhoto\.Chosen, Gender\.Male\)(?:(?!CavalierOutfitPhoto\.Dress\().)*outfitEvidence\["own"\] = OutfitShown\(\);') 'the class''s own outfit is read before the run dresses it'
    Check ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Integration\CavalierClassBlueprints.cs')) -notmatch 'TryGetResource|PreloadResource|\.Load\(|\.Preload\(') 'the class builder loads no part of its outfit either'
    Check ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics\RuntimeAutomationHost.CavalierOutfit.cs')).Contains('outfitMissing = parts.Select(OutfitLost)')) 'an outfit counts as drawn only if its parts have every texture'
    Check ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics\RuntimeAutomationHost.CavalierOutfit.cs')).Contains('garment.PrimaryRamps.Count > outfit.Primary && garment.SecondaryRamps.Count > outfit.Secondary')) 'an outfit counts as drawn only if its main garment has both chosen colors'
    Check ($hostText -match 'if \(IsCavalierPublicationScenario\(request\.Scenario\)\)\s*\{\s*//[^\n]*\n\s*var deadlineText = [^;]*deadline[^;]*;\s*if \(!cavalierFailures\.Contains\(deadlineText\)\) cavalierFailures\.Add\(deadlineText\);\s*FinishCavalierPublication\(CavalierClass\);') 'host withdraws and verifies before completing a deadline failure'
    Check ($hostText.IndexOf('UpdateSaveBackedScenario();') -lt $hostText.IndexOf('UpdateCavalierPublication();') -and $hostText.IndexOf('UpdateCavalierPublication();') -lt $hostText.IndexOf('smokeObservation = ObserveModLoadSmoke();')) 'host dispatches the Cavalier scenario in the schema-v1 branch, after the save-backed return and before the smoke'
    Check ($scenarioText -match 'while \(service != null && service\.PrivatelyPublished && cavalierWithdrawTries < CavalierWithdrawAttempts\)' -and $scenarioText -match 'CurrentlyLoadedArea != null' -and
        $scenarioText.IndexOf('cavalierFinished = true;') -gt $scenarioText.IndexOf('cavalierWithdrawTries++;')) 'scenario retries a failed withdrawal before it completes, and fails if an area loads'
    Check ($scenarioText.IndexOf('var authorization = OpenGuardedAuthorization(request.EvidenceRoot, request.RunId, request.TransactionToken);') -gt 0 -and $scenarioText.IndexOf('var authorization = OpenGuardedAuthorization(request.EvidenceRoot, request.RunId, request.TransactionToken);') -lt $scenarioText.IndexOf('service.PublishPrivately(') -and
        $scenarioText.IndexOf('if (!LockStillHeld(request.EvidenceRoot))') -gt 0 -and $scenarioText.IndexOf('if (!LockStillHeld(request.EvidenceRoot))') -lt $scenarioText.IndexOf('service.PublishPrivately(')) 'scenario publishes only while a live guarded transaction holds the lab lock'
    Check ($hostText -match 'public void Update\(float deltaTime\)\s*\{\s*//[^\n]*\n\s*//[^\n]*\n\s*if \(completed && !disposed && \(IsCavalierPublicationScenario\(request\.Scenario\) \|\| IsCavalierIsolatedCreateScenario\(request\.Scenario\) \|\|\s*request\.Scenario == RuntimeRequest\.CavalierDemandingOverlapScenario \|\| request\.Scenario == "cavalier-strike-dual" \|\| RuntimeRequest\.IsCavalierTactician\(request\.Scenario\) \|\|\s*request\.Scenario == RuntimeRequest\.CavalierBannerAuraScenario \|\| request\.Scenario == RuntimeRequest\.PartySave \|\| request\.Scenario == RuntimeRequest\.CavalierPlanScenario\)\) RetryCavalierWithdrawalAfterCompletion\(\);') 'host keeps withdrawing after a failed completion, on every update until the process exits'
    Check ($scenarioText -match 'smoke observation fault[\s\S]{0,200}smokeObservation = new ModLoadSmokeObservation' -and $scenarioText -match 'cavalierEvidence\["withdrawAttempts"\] = service\.WithdrawCalls;') 'a smoke observation fault records a not-observed placeholder (a result is always written), and the evidence counts every withdrawal call'
    $rootText = [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\CompositionRoot.cs'))
    $disposeAt = $rootText.IndexOf('public void Dispose()')
    Check ($disposeAt -gt 0 -and $rootText.IndexOf('throw new InvalidOperationException("The Cavalier class could not be withdrawn from the class list; the unload is refused until it is.");', $disposeAt) -gt $disposeAt -and
        $rootText.IndexOf('throw new InvalidOperationException("The Cavalier class could not be withdrawn from the class list', $disposeAt) -lt $rootText.IndexOf('.Dispose();', $disposeAt)) 'an unload while the publication is still held retries and then refuses before anything is disposed'
    Check ($launcher.IndexOf("Write-KmcJsonAtomic `$cavalierAuthorizationPath") -gt 0 -and $launcher.IndexOf("Write-KmcJsonAtomic `$cavalierAuthorizationPath") -lt $launcher.IndexOf('Invoke-KmcFinalizeF1GameStart -RepoRoot') -and
        $launcher.IndexOf("finally{`r`n    # The Cavalier publication authorization ends with the launch phase") -gt 0) 'launcher writes the publication authorization just before the game starts and removes it first thing in settlement'
    Check ($scenarioText -match 'while \(service != null && service\.PrivatelyPublished && cavalierWithdrawTries < CavalierWithdrawAttempts\)' -and -not ($scenarioText -match 'retried on the next update')) 'the withdrawal is retried within the same call (publication, checks and withdrawal in one update call)'
    Check ($rootText -match 'if \(root\.cavalierClass\.PrivatelyPublished\)\s*\{[\s\S]{0,300}?return false;\s*\}\s*return root\.horseCompanion\.SetSelectionEnabled\(false\);' ) 'a disable refuses while the publication could not be withdrawn'
    Check ($launcher.Contains('$ownCavalierAuthorization=($null-ne$lock-and[string]$existingAuthorization.runId-ceq[string]$actualRunId-and[string]$existingAuthorization.token-ceq[string]$lock.Token-and[int]$existingAuthorization.launcherProcessId-eq$PID)') -and
        $launcher.Contains('if($ownCavalierAuthorization){Remove-Item -LiteralPath $cavalierAuthorizationPath -Force}')) 'settlement removes only the launcher''s own authorization (its run, token and process)'
    Check ($scenarioText -match 'while published the native class list is exactly the original classes, with the Cavalier in its place among them"\);\s*FinishCavalierPublication\(service\);\s*\}\s*catch' -and
        $scenarioText -match 'var authorization = OpenGuardedAuthorization\(request\.EvidenceRoot, request\.RunId, request\.TransactionToken\);\s*cavalierAuthorizationInUse = authorization;\s*if \(authorization == null\)\s*\{[^{}]*\}\s*try \{ PublishVerifyAndWithdraw\(service, authorization\); \}\s*finally\s*\{\s*//[^\n]*\n\s*if \(service\.PrivatelyPublished\) cavalierHeldAuthorization = authorization; else authorization\.Dispose\(\);') 'the success path withdraws in the same call while the authorization is held; it is released only once nothing is published'
    Check ($hostText -match 'CurrentGameMode = smoke\.CurrentGameMode \?\? SafeCurrentGameMode\(\),\s*LoadedAreaPresent = smoke\.CurrentGameMode != null \? smoke\.LoadedAreaPresent : SafeLoadedAreaPresent\(\),') 'the no-save result publishes the validated snapshot''s game mode and loaded area'
    Check ($scenarioText -match 'SceneManager\.GetSceneByName\(SceneName\.MainMenu\)\.isLoaded' -and $scenarioText -match 'LoadingProcess\.Instance\.IsLoadingInProcess\) return;') 'the scenario waits for the exact loaded, idle main menu before publishing'
    $benefitText = [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Integration\CavalierBondBlueprints.cs')) + [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Integration\DivineMountComponents.cs'))
    Check (-not ($benefitText -match 'State\.Units|PetById|GetEntity')) 'the bond benefits touch only the current pet: no unit-pool lookup (a respec preview shares the owner''s unit id)'
    Check ($scenarioText -match 'Game\.Instance\.IsModeActive\(GameModeType\.Dialog\) \|\| DialogMessageBox\.Instance != null && DialogMessageBox\.Instance\.IsShown' -and
        $scenarioText.IndexOf('if (CavalierDialogShown())') -gt 0 -and
        $scenarioText.IndexOf('if (CavalierDialogShown())') -lt $scenarioText.IndexOf('if (service.State == CavalierClassState.Pending) return;') -and
        $scenarioText.IndexOf('if (CavalierDialogShown())') -lt $scenarioText.IndexOf('SceneManager.GetSceneByName(SceneName.MainMenu).isLoaded') -and
        $scenarioText.IndexOf('if (CavalierDialogShown())') -lt $scenarioText.IndexOf('service.PublishPrivately(')) 'an unexpected native dialog (the dialog mode or a message box, loading or not) stops the run before the readiness wait and before publication'
    Check ($scenarioText -match 'service\.PublishPrivately\(out var publishError, \(\) => LockStillHeld\(request\.EvidenceRoot\) && LaunchPhaseHeld\(request\.EvidenceRoot\)\)' -and $scenarioText -match 'Path\.Combine\(Path\.Combine\(lab, "runtime-state"\), "cavalier-publication-live\.lock"\)') 'the publication''s write guard re-checks the lock and the launcher''s held launch phase (runtime-state/cavalier-publication-live.lock) at the actual write'
    $liveOpen = $launcher.IndexOf('$cavalierLiveStream=[IO.File]::Open($cavalierLivePath,[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::Read)')
    $liveClose = $launcher.LastIndexOf('if($null-ne$cavalierLiveStream){try{$cavalierLiveStream.Dispose()}')
    Check ($liveOpen -gt 0 -and $liveOpen -lt $launcher.IndexOf('Invoke-KmcFinalizeF1GameStart -RepoRoot') -and $liveClose -gt $launcher.IndexOf("finally{`r`n    # The Cavalier publication authorization ends with the launch phase") -and
        $liveClose -lt $launcher.IndexOf('try{& $removeOwnCavalierAuthorization}catch{Write-Warning')) 'launcher holds the live file from just before the game starts and closes it first thing in settlement'
    Check ($launcher.Contains("try{& `$removeOwnCavalierAuthorization}catch{Write-Warning ('Cavalier publication authorization removal deferred until the game exits: '") -and
        $launcher.Contains("if(`$processExited-and`$cavalierAuthorizationIssued){try{& `$removeOwnCavalierAuthorization `$true}catch{`$errors.Add(")) 'the first, expected authorization removal failure is a warning; only a failure after the game exits is an error'
    Check ($hostText -match 'return Kingmaker\.Game\.Instance == null \? "Unavailable" : Kingmaker\.Game\.Instance\.CurrentMode\.ToString\(\);') 'an early result before the game singleton exists reports the game mode Unavailable'
    Check ($hostText -match 'if \(IsCavalierPublicationScenario\(request\.Scenario\) && CavalierDialogShown\(\)\)\s*\{\s*var dialogText = "[^"]*dialog[^"]*";\s*if \(!cavalierFailures\.Contains\(dialogText\)\) cavalierFailures\.Add\(dialogText\);\s*FinishCavalierPublication\(CavalierClass\);\s*return;\s*\}\s*if \(IsLoadingProcessActive\(\)\)') 'past the deadline, a dialog is recorded as a failure and reported before the loading wait'
    Check ($launcher.Contains('if($processExited-and$cavalierAuthorizationIssued){try{& $removeOwnCavalierAuthorization $true}') -and $launcher.Contains('if($cavalierAuthorizationIssued){try{& $removeOwnCavalierAuthorization}catch{Write-Warning') -and
        $launcher.IndexOf('try{& $removeOwnCavalierAuthorization}catch{Write-Warning') -lt $launcher.IndexOf('if($processExited-and$cavalierAuthorizationIssued){try{& $removeOwnCavalierAuthorization $true}') -and
        $launcher.Contains("Move-Item -LiteralPath `$cavalierAuthorizationPath -Destination (`$cavalierAuthorizationPath+'.preserved-'+`$actualRunId) -Force") -and
        $launcher.Contains('if($cavalierLiveCreated){try{Remove-Item -LiteralPath $cavalierLivePath -Force -ErrorAction Stop}catch{}}') -and
        $launcher.Contains("catch{if(`$Final){throw ('Cavalier publication authorization ownership could not be verified; the file was preserved: '")) 'settlement removes its own authorization first and again once the game has exited; an unverifiable file then is preserved and reported'
    Check ($launcher.IndexOf("catch{`r`n    # A stop revokes the Cavalier publication's launch phase before any failure I/O.`r`n    if(`$null-ne`$cavalierLiveStream){try{`$cavalierLiveStream.Dispose()}") -gt 0 -and
        $launcher.IndexOf("if(`$null-ne`$cavalierLiveStream){try{`$cavalierLiveStream.Dispose()}catch{};`$cavalierLiveStream=`$null}`r`n    `$errors.Add(`$_.Exception.Message)`r`n    Write-KmcJsonAtomic (Join-Path `$evidenceRoot 'launcher-failure.json')") -gt 0) 'the launcher revokes the launch phase on entry to its failure handler, before any failure I/O'
    Check ($scenarioText -match '// A dialog state that cannot be read is not a clear menu: the run stops as for a dialog\.\s*catch \(Exception\) \{ return true; \}') 'an unreadable dialog state stops the run (fail-safe)'
    Check ($scenarioText -match 'try \{ if \(cavalierAuthorizationInUse != null && \(service == null \|\| !service\.PrivatelyPublished\)\) cavalierAuthorizationInUse\.Dispose\(\); \} catch \(Exception\) \{ \}\s*Complete\(errors\.Count == 0 \? "PASS" : "FAIL", errors\);') 'nothing published, the authorization is released immediately before the result is committed (never while the class is still published)'
    Check ($hostText -match 'private void TryCompleteFailure\(Exception exception\)\s*\{\s*//[^\n]*\n\s*if \(IsCavalierPublicationScenario\(request\.Scenario\)\)\s*\{\s*WithdrawCavalierPublicationOnAbort\(exception\);') 'every failure path withdraws the publication before the failure is committed'
}
finally {
    if ([IO.Directory]::Exists($testRoot)) { [IO.Directory]::Delete($testRoot, $true) }
}
Write-Output ('CAVALIER PUBLICATION SCENARIO PASS=' + $script:pass + ' FAIL=' + $script:fail + '; offline readers and source patterns, not a native run')
if ($script:fail -ne 0) { exit 1 }
exit 0
