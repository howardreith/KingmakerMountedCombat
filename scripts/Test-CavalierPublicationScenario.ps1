[CmdletBinding()]
param()
# Cavalier Sprint 01 bond (second follow-up): offline checks of the guarded lab-only private publication scenarios
# (cavalier-private-publication, cavalier-private-publication-hold). The real request and game-result readers judge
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

    # Requests: both scenarios are exact schema-v1 no-save requests; neither is admitted as save-backed or with a save.
    foreach ($scenario in @('cavalier-private-publication', 'cavalier-private-publication-hold')) {
        Check (-not (Refused { Test-Request (New-Request $scenario) })) "request reader accepts the exact no-save $scenario request"
        $withSave = New-Request $scenario; $withSave.saveAccessAllowed = $true; $withSave.saveName = 'KMC_AUTOMATION_WORKING'
        Check (Refused { Test-Request $withSave }) "request reader refuses $scenario with save access"
        Check (Refused { Test-Request (New-Request $scenario 2) }) "request reader refuses $scenario as a save-backed (schema-2) request"
    }
    Check (Refused { Test-Request (New-Request 'cavalier-private-publication-other') }) 'request reader refuses an unknown schema-v1 scenario'

    # Game results: the smoke's exact fields plus the Cavalier observation.
    $started = [DateTimeOffset]::UtcNow.AddSeconds(-2)
    function New-GameResult([string]$Scenario) {
        $before = @('0937bec61c0dabc468428f496580c721', '17844e8d4e7e46c4bac4a1a1a7b8ec5e')
        $guid = 'f2a0e3c1b4d5968778695a4b3c2d1e0f'
        $cp = [ordered]@{ classGuid = $guid; classListBefore = $before; publishError = $null; classListPublished = @($before + $guid)
            withdrawError = $null; classListAfter = $before; assertionPassCount = 5; assertionFailCount = 0; errors = @(); status = 'PASS' }
        if ($Scenario -ceq 'cavalier-private-publication-hold') { $cp['creatorSessions'] = 2 }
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
    function Test-GameResult([string]$Scenario, $Game) {
        foreach ($path in @($requestPath, $gameResultPath)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
        Write-KmcJsonAtomic $requestPath (New-Request $Scenario)
        Write-KmcJsonAtomic $gameResultPath $Game
        & (Join-Path $PSScriptRoot 'runtime\Test-RuntimeGameResult.ps1') -GameResultPath $gameResultPath -RequestPath $requestPath -FingerprintPath $fingerprintPath -ExpectedProcessId $PID -NotBeforeUtc $started.AddSeconds(-1)
    }
    foreach ($scenario in @('cavalier-private-publication', 'cavalier-private-publication-hold')) {
        Check (-not (Refused { Test-GameResult $scenario (New-GameResult $scenario) })) "game-result reader accepts an exact $scenario PASS"
        $g = New-GameResult $scenario; $g.Remove('cavalierPublication')
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario result without its observation"
        $g = New-GameResult $scenario; $g.cavalierPublication.classListPublished = $g.cavalierPublication.classListBefore
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS whose published list lacks the Cavalier"
        $g = New-GameResult $scenario; $g.cavalierPublication.classListAfter = $g.cavalierPublication.classListPublished
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS that was not restored exactly"
        $g = New-GameResult $scenario; $g.cavalierPublication.classListBefore = @($g.cavalierPublication.classListBefore + $g.cavalierPublication.classGuid)
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS that published an already listed class"
        $g = New-GameResult $scenario; $g.cavalierPublication.assertionPassCount = 4
        Check (Refused { Test-GameResult $scenario $g }) "game-result reader refuses a $scenario PASS with fewer than five assertions"
        $g = New-GameResult $scenario; $g.status = 'FAIL'; $g.errors = @('Cavalier publication FAIL'); $g.cavalierPublication.status = 'FAIL'; $g.cavalierPublication.errors = @('the list was not restored'); $g.cavalierPublication.assertionFailCount = 1
        Check (-not (Refused { Test-GameResult $scenario $g })) "game-result reader records a structured $scenario FAIL"
    }
    $g = New-GameResult 'cavalier-private-publication-hold'; $g.cavalierPublication.Remove('creatorSessions')
    Check (Refused { Test-GameResult 'cavalier-private-publication-hold' $g }) 'game-result reader refuses a held PASS without two creator sessions'
    $g = New-GameResult 'mod-load-smoke'
    Check (Refused { Test-GameResult 'mod-load-smoke' $g }) 'game-result reader refuses a mod-load smoke result carrying a Cavalier observation (the smoke stays exact)'
    $g = New-GameResult 'mod-load-smoke'; $g.Remove('cavalierPublication')
    Check (-not (Refused { Test-GameResult 'mod-load-smoke' $g })) 'game-result reader still accepts the exact mod-load smoke result'

    # The launcher admits exactly the three no-save scenarios, and refuses base-game, observer and human-review modes for the Cavalier runs.
    $launcher = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime\Invoke-KingmakerRuntimeScenario.ps1'))
    Check ($launcher.Contains("`$noSaveScenarios=@('mod-load-smoke','cavalier-private-publication','cavalier-private-publication-hold')") -and
        $launcher.Contains("`$isSaveBacked=@(`$noSaveScenarios|Where-Object { `$_ -ceq [string]`$Scenario }).Count -ne 1")) 'launcher treats exactly the smoke and the two Cavalier scenarios as no-save runs'
    Check ($launcher.Contains("if([string]`$Scenario -clike 'cavalier-private-publication*' -and (`$BaseGameOnly -or `$isObserver -or `$isManualReview)){throw")) 'launcher refuses base-game, observer and human-review modes for the Cavalier scenarios'
    Check ($launcher.Contains("throw '-BootstrapOfflineCloudEvidence is restricted to the no-save mod-load-smoke scenario.'") -and $launcher.Contains("if(`$BootstrapOfflineCloudEvidence -and [string]`$Scenario -cne 'mod-load-smoke'){")) 'launcher keeps offline cloud bootstrap evidence to the smoke'

    # The host: dispatched only from the schema-v1 branch, never with the legacy overlay, withdrawn before a deadline failure.
    $hostRoot = Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics'
    $hostText = [IO.File]::ReadAllText((Join-Path $hostRoot 'RuntimeAutomationHost.cs'))
    $scenarioText = [IO.File]::ReadAllText((Join-Path $hostRoot 'RuntimeAutomationHost.CavalierPublication.cs'))
    Check ($hostText -match '!IsCavalierPublicationScenario\(request\.Scenario\) &&\s*!Chunk7SmallFixtureScenario') 'host never creates the legacy overlay for the Cavalier scenarios'
    Check ($hostText -match 'if \(IsCavalierPublicationScenario\(request\.Scenario\)\)\s*\{\s*//[^\n]*\n\s*cavalierFailures\.Add\([^;]*deadline[^;]*;\s*FinishCavalierPublication\(CavalierClass\);') 'host withdraws and verifies before completing a deadline failure'
    Check ($hostText.IndexOf('UpdateSaveBackedScenario();') -lt $hostText.IndexOf('UpdateCavalierPublication();') -and $hostText.IndexOf('UpdateCavalierPublication();') -lt $hostText.IndexOf('smokeObservation = ObserveModLoadSmoke();')) 'host dispatches the Cavalier scenarios in the schema-v1 branch, after the save-backed return and before the smoke'
    Check ($scenarioText -match 'if \(service\.PrivatelyPublished\) withdrawn = service\.WithdrawPrivatePublication\(out error\);' -and $scenarioText -match 'CurrentlyLoadedArea != null') 'scenario always withdraws a held publication and fails if an area loads'
}
finally {
    if ([IO.Directory]::Exists($testRoot)) { [IO.Directory]::Delete($testRoot, $true) }
}
Write-Output ('CAVALIER PUBLICATION SCENARIO PASS=' + $script:pass + ' FAIL=' + $script:fail + '; offline readers and source patterns, not a native run')
if ($script:fail -ne 0) { exit 1 }
exit 0
