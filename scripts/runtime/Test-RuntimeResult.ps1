[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$ResultPath,
    [Parameter(Mandatory = $true)][string]$RequestPath,
    # Round 24 (R22-F5): the selected product for the Manual readers: the validated package, or an explicitly pinned DLL.
    [string]$PackagePath,
    [string]$ProductDllPath
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'CavalierOutfit.ps1')
. (Join-Path $PSScriptRoot 'Chunk7SmallFixtureColdSource.ps1')
. (Join-Path $PSScriptRoot 'PersistenceSaveFixtures.ps1')
. (Join-Path $PSScriptRoot 'PersistenceValidationFixtures.ps1')
. (Join-Path $PSScriptRoot 'CavalierColdSource.ps1')







function Assert-FixtureEcho {
    param($Actual, $Expected)
    Assert-KmcExactProperties $Actual @('baseline','working','writeAuthorization') 'runtime result fixture'
    foreach ($kind in @('baseline','working')) {
        Assert-KmcExactProperties $Actual.$kind @('internalName','fileName','sha256','length','lastWriteTimeUtcTicks','gameId','gameName','area') "runtime result $kind descriptor"
        foreach ($name in @('internalName','fileName','sha256','gameId','gameName','area')) {
            if ([string]$Actual.$kind.$name -cne [string]$Expected.$kind.$name) { throw "Runtime result fixture mismatch: $kind.$name" }
        }
        foreach ($name in @('length','lastWriteTimeUtcTicks')) {
            if ([long]$Actual.$kind.$name -ne [long]$Expected.$kind.$name) { throw "Runtime result fixture mismatch: $kind.$name" }
        }
    }
    Assert-KmcExactProperties $Actual.writeAuthorization @('mode','allowedInternalName','allowedFileName','baselineImmutable') 'runtime result write authorization'
    foreach ($name in @('mode','allowedInternalName','allowedFileName')) {
        if ([string]$Actual.writeAuthorization.$name -cne [string]$Expected.writeAuthorization.$name) { throw "Runtime result fixture mismatch: writeAuthorization.$name" }
    }
    if ($Actual.writeAuthorization.baselineImmutable -ne $Expected.writeAuthorization.baselineImmutable) { throw 'Runtime result fixture mismatch: writeAuthorization.baselineImmutable' }
}

function Assert-SubscenarioResults {
    param($Result)
    $missionScenarios = @(
        'persistence-p07-save','persistence-p07-load','persistence-p01-save','persistence-p01-load', 'persistence-p02-save', 'persistence-p02-load', 'persistence-p03-save', 'persistence-p03-load', 'persistence-p04-save', 'persistence-p04-load', 'persistence-p05-save', 'persistence-p05-load', 'persistence-p06-load',
        'mod-load-smoke', 'export-mounted-contracts', 'export-candidate-mount-rigs', 'observe-mount-diagnostic-availability', 'horse-native-asset-audit', 'horse-companion-blueprint-registration', 'horse-companion-unmounted-suite', 'horse-mounted-alpha-suite', 'horse-native-controls-ux-suite','finalize-f1-creation-ui',
        'player-action-availability', 'mount-dismount-user-flow',
        'mounted-pair-create-and-clear', 'mounted-pair-double-mount-rejected', 'mounted-pair-invalid-pair-rejected',
        'mounted-pair-cleanup-idempotent', 'mounted-pair-death-cleanup', 'mounted-pair-combat-start-cleanup',
        'mounted-pair-area-unload-cleanup', 'mounted-pair-mod-disable-cleanup',
        'mounted-pair-combat-start-retained', 'mounted-pair-combat-end-retained',
        'mounted-pair-rider-death-cleanup', 'mounted-pair-mount-death-cleanup',
        'mounted-pair-rider-incapacitated-cleanup', 'mounted-pair-mount-incapacitated-cleanup',
        'mounted-pair-rider-native-incapacitated-cleanup', 'mounted-pair-mount-native-incapacitated-cleanup',
        'mounted-pair-companion-removal-cleanup', 'mounted-pair-view-destroyed-cleanup', 'mounted-pair-exception-cleanup',
        'mounted-pair-slope', 'mounted-pair-open-ground',
        'mounted-pair-stop-start', 'mounted-pair-turns-and-corners', 'mounted-pair-doorway', 'mounted-distance-door-interaction', 'mounted-pair-selection',
        'mounted-pair-party-formation', 'mounted-pair-pause-unpause', 'mounted-pair-destination-cancel',
        'mounted-pair-turn-based-entry-cleanup', 'mounted-pair-realtime-entry-cleanup', 'mounted-pair-save-safety',
        'mounted-pair-load-safety', 'mounted-pair-area-transition-safety',
        'native-save-clean-dismount', 'native-area-clean-dismount', 'native-mode-transition-cleanup',
        'presentation-residue-and-uninstall-safety', 'pose-idle', 'pose-walk-run', 'pose-turn-stop',
        'pose-doorway-formation', 'pose-equipment-variants', 'ui-selection-portrait-actionbar',
        'camera-follow-and-command-routing', 'mounted-rider-melee-hit-rt', 'mounted-rider-melee-hit-tb',
        'mounted-rider-melee-miss-rt', 'mounted-mammoth-primary-hit-rt', 'mounted-mammoth-primary-hit-tb',
        'mounted-rider-melee-move-to-attack-rt', 'mounted-rider-melee-move-to-attack-tb',
        'mounted-rider-melee-command-cancel-rt', 'mounted-rider-melee-command-cancel-tb',
        'mounted-rider-melee-command-interrupt-rt', 'mounted-rider-melee-command-interrupt-tb',
        'mounted-rider-melee-combat-end-rt', 'mounted-rider-melee-combat-end-tb',
        'mounted-rider-melee-human-play-path-rt', 'mounted-rider-melee-human-play-path-tb',
        'mounted-rider-melee-invalid-target', 'mounted-rider-melee-target-death',
        'mounted-rider-melee-cleanup', 'non-mounted-melee-control'
    )
    $missionScenarios += @(Get-KmcPhase3dHorseRuntimeRows)
    $missionScenarios += @(Get-KmcChunk7NormalPlayerRows)
    $missionScenarios += @(Get-KmcChunk7NativeBootstrapRows)
    $missionScenarios += @(Get-KmcChunk7BootstrapInventoryRows)
    $missionScenarios += @(Get-KmcChunk7AssistedColdInventoryRows)
    $missionScenarios += @(Get-KmcChunk7AssistedFixtureRows)
    $missionScenarios += @(Get-KmcChunk7AcquiredManualRows)
    $missionScenarios += @(Get-KmcChunk7SmallFixtureRows)
    $missionScenarios += @(Get-KmcChunk7StockMammothFixtureRows)
    $missionScenarios += @(Get-KmcChunk7ManualDerivedRows)
    $missionScenarios += @(Get-KmcChunk7CumulativeRows)
    $missionScenarios += @('chunk7-owned-two-pair-campaign','C7-owned-pairs-inherited-custody')
    $missionScenarios += @(Get-KmcChunk7ManualSeedRows)
    $missionScenarios += @(Get-KmcChunk7SmallRows)
    $missionScenarios += @(Get-KmcChunk7ProgressionRows)
    $missionScenarios += @(Get-KmcChunk7FieldRows)
    $missionScenarios += @(Get-KmcChunk7OrdinaryRows)
    $missionScenarios += @(Get-KmcChunk7WorldRows)
    $missionScenarios += @(Get-KmcChunk7PersistenceRows)
    $missionScenarios += @(Get-KmcChunk7CombatRuntimeRows)
    $missionScenarios += @(Get-KmcChunk7RealtimeRuntimeRows | Where-Object { $missionScenarios -cnotcontains $_ })
    $missionScenarios += @(Get-KmcChunk7NativeLifeRuntimeRows | Where-Object { $missionScenarios -cnotcontains $_ })
    if ($null -eq $Result.subscenarioResults -or $Result.subscenarioResults -is [string]) { throw 'Runtime result subscenarioResults must be an array.' }
    $items = @($Result.subscenarioResults)
    if ($items.Count -eq 0) { throw 'Runtime result contains no named subscenarios.' }
    $names = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $pass = 0; $fail = 0; $assertionPass = 0; $assertionFail = 0
    foreach ($item in $items) {
        Assert-KmcExactProperties $item @('name','status','assertionPassCount','assertionFailCount','errors') 'runtime result subscenario'
        if (@($missionScenarios | Where-Object { $_ -ceq [string]$item.name }).Count -ne 1) { throw "Runtime result contains an unknown subscenario: $($item.name)" }
        if (-not $names.Add([string]$item.name)) { throw "Runtime result contains a duplicate subscenario: $($item.name)" }
        if ([string]$item.status -cnotin @('PASS','FAIL')) { throw 'Runtime result subscenario status is invalid.' }
        if ([int]$item.assertionPassCount -lt 0 -or [int]$item.assertionFailCount -lt 0 -or ([int]$item.assertionPassCount + [int]$item.assertionFailCount) -eq 0) { throw 'Runtime result subscenario assertion totals are invalid.' }
        if ($null -eq $item.errors -or $item.errors -is [string]) { throw 'Runtime result subscenario errors must be an array.' }
        if ([string]$item.status -ceq 'PASS') {
            $pass++
            if ([int]$item.assertionFailCount -ne 0 -or @($item.errors).Count -ne 0) { throw 'PASS runtime subscenario contains failures or errors.' }
        }
        else {
            $fail++
            if ([int]$item.assertionFailCount -eq 0) { throw 'FAIL runtime subscenario lacks a failed assertion.' }
        }
        $assertionPass += [int]$item.assertionPassCount
        $assertionFail += [int]$item.assertionFailCount
    }
    if ([int]$Result.subscenarioTotal -ne $items.Count -or [int]$Result.subscenarioPassCount -ne $pass -or
        [int]$Result.subscenarioFailCount -ne $fail -or $pass + $fail -ne $items.Count -or
        [int]$Result.assertionPassCount -ne $assertionPass -or [int]$Result.assertionFailCount -ne $assertionFail) {
        throw 'Runtime result subscenario totals do not match the named results.'
    }
    Assert-KmcStockMammothSubscenarioSet $Result
    # A compound scenario (Get-KmcCompoundRuntimeScenarios) reports child case rows only; its dedicated validator owns the required case set.
    if (-not (Test-KmcCompoundRuntimeScenario ([string]$Result.scenario)) -and @($missionScenarios | Where-Object { $_ -ceq [string]$Result.scenario }).Count -eq 1 -and -not $names.Contains([string]$Result.scenario)) { throw 'Individual runtime scenario did not report its own named result.' }
}

& (Join-Path $PSScriptRoot 'Test-RuntimeRequest.ps1') -RequestPath $RequestPath
Assert-KmcManifestJsonMembersUnique $ResultPath 'runtime result'
$result = Read-KmcJson $ResultPath
$request = Read-KmcJson $RequestPath
# Round 24 (R22-F5): acquired once and verified against the request identity; no local build output is consulted.
$candidateArtifact = if ((Test-KmcChunk7ManualDerivedScenario $request.scenario) -or (Test-KmcChunk7ManualSeedScenario $request.scenario) -or (Test-KmcChunk7CumulativeScenario $request.scenario)) { Get-KmcChunk7SelectedCandidateArtifact -PackagePath $PackagePath -ProductDllPath $ProductDllPath -Identity $request } else { $null }
$schemaVersion = [int]$request.schemaVersion
$commonRequired = @('schemaVersion','runId','scenario','status','branch','commit','productVersion','dllSha256','dllMvid','transactionToken','startedAtUtc','completedAtUtc','modsRestored','saveProtectionPassed','gameResultSha256','errors')
if ($schemaVersion -eq 1) {
    Assert-KmcExactProperties $result $commonRequired 'runtime result v1'
}
elseif ($schemaVersion -eq 2) {
    $v2Fields = @('fixture','baselineImmutable','workingRestored','saveWriteAllowlistPassed','restoredSaveInventoryDigest','subscenarioTotal','subscenarioPassCount','subscenarioFailCount','assertionPassCount','assertionFailCount','evidenceManifestSha256','subscenarioResults')
    # A normal-player result also records its UMM session receipt hash (absent on historical results).
    if ((Test-KmcChunk7NormalPlayerScenario $request.scenario) -and $null -ne $result.PSObject.Properties['normalPlayerUmmReceiptSha256']) { $v2Fields += 'normalPlayerUmmReceiptSha256' }
    # And the SHA-256 of its request (absent on results written before the field existed).
    if ((Test-KmcChunk7NormalPlayerScenario $request.scenario) -and $null -ne $result.PSObject.Properties['normalPlayerRequestSha256']) { $v2Fields += 'normalPlayerRequestSha256' }
    Assert-KmcExactProperties $result @($commonRequired + $v2Fields) 'runtime result v2'
}
else { throw 'Runtime result request schema is unsupported.' }
if ([int]$result.schemaVersion -ne $schemaVersion) { throw 'Runtime result schemaVersion does not match its request.' }
foreach ($name in @('runId','scenario','branch','commit','productVersion','dllSha256','dllMvid','transactionToken')) {
    if ([string]$result.$name -cne [string]$request.$name) { throw "Runtime result identity mismatch: $name" }
}
if ([string]$result.status -cnotin @('PASS','FAIL')) { throw 'Runtime result status must be PASS or FAIL.' }
if ($null -ne $result.PSObject.Properties['normalPlayerRequestSha256'] -and
    -not ($null -eq $result.normalPlayerRequestSha256 -and [string]$result.status -ceq 'FAIL') -and
    ([string]$result.normalPlayerRequestSha256 -cnotmatch '^[0-9a-f]{64}$' -or (Get-KmcSha256 $RequestPath) -cne [string]$result.normalPlayerRequestSha256)) {
    throw 'Runtime result normalPlayerRequestSha256 does not match its request bytes.'
}
$started = [DateTimeOffset]::MinValue; $completed = [DateTimeOffset]::MinValue
if (-not [DateTimeOffset]::TryParse([string]$result.startedAtUtc,[ref]$started) -or
    -not [DateTimeOffset]::TryParse([string]$result.completedAtUtc,[ref]$completed) -or $completed -lt $started) { throw 'Runtime result timestamps are invalid or reversed.' }
if ($result.modsRestored -ne $true) { throw 'Runtime result does not prove exact Mods restoration.' }
if ($null -eq $result.errors -or $result.errors -is [string]) { throw 'Runtime result errors must be an array.' }
if ([string]$result.status -ceq 'PASS' -and @($result.errors).Count -ne 0) { throw 'PASS runtime result contains errors.' }
if ([string]$result.status -ceq 'PASS' -and [string]$result.gameResultSha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'PASS runtime result lacks the atomic game-result hash.' }

if ($schemaVersion -eq 1) {
    if ($result.saveProtectionPassed -ne $true) { throw 'Runtime result does not prove no-save protection.' }
    if (Test-KmcPublicScenario ([string]$request.scenario)) { Assert-KmcPublicResult $request $result }
    if ($request.scenario -ceq 'cavalier-mammoth-cold' -and $result.status -ceq 'PASS') {
        $manifest = Read-KmcJson ($PackagePath+'.manifest.json')
        $writer = $request.cavalierCold.producerRunId
        Assert-KmcStrikeProducerPackage (Get-KmcLabRoot) $request.runId $writer $PackagePath $manifest -Comparison
        $prior = Get-KmcPublicProducerGame $request
        $observed = Read-KmcJson (Join-Path $request.evidenceRoot 'runtime-game-result.json')
        $writerFolder = Join-Path (Get-KmcLabRoot) "runtime-evidence/$writer"
        $proof = @{
            writer = Get-KmcComparisonInventory $writerFolder (Read-KmcJson (Join-Path $writerFolder 'runtime-request.json')) $prior
            reader = Get-KmcComparisonInventory $request.evidenceRoot $request $observed
            writerProcess = $prior.processId
            readerProcess = $observed.processId
        }
        Assert-KmcMammothLoad $request $prior $observed $proof
    }
    # A Cavalier publication PASS keeps its game evidence: the preserved runtime-game-result.json must match the recorded digest.
    if ([string]$request.scenario -cin @('cavalier-private-publication','cavalier-outfit-photo') -and [string]$result.status -ceq 'PASS') {
        $publicationGameResult = Join-Path ([IO.Path]::GetFullPath([string]$request.evidenceRoot)) 'runtime-game-result.json'
        if (-not (Test-Path -LiteralPath $publicationGameResult -PathType Leaf) -or (Get-KmcSha256 $publicationGameResult) -cne [string]$result.gameResultSha256) {
            throw 'Cavalier publication PASS lacks its preserved game result matching gameResultSha256.'
        }
        # The pictures are still the ones the game took.
        if ([string]$request.scenario -ceq 'cavalier-outfit-photo') {
            $outfitGame = Read-KmcJson $publicationGameResult
            Assert-KmcCavalierOutfit $outfitGame.cavalierPublication.outfit ([string]$outfitGame.cavalierPublication.classGuid) ([string]$request.evidenceRoot)
        }
    }
    # A Cavalier isolated-create PASS keeps its game evidence, and the isolated root holds exactly the two declared leaves, the
    # Manual's bytes being the ones the game recorded.
    if ([string]$request.scenario -cin @('cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent') -and [string]$result.status -ceq 'PASS') {
        $coldEvidence = [IO.Path]::GetFullPath([string]$request.evidenceRoot)
        $coldGameResult = Join-Path $coldEvidence 'runtime-game-result.json'
        if (-not (Test-Path -LiteralPath $coldGameResult -PathType Leaf) -or (Get-KmcSha256 $coldGameResult) -cne [string]$result.gameResultSha256) {
            throw 'Cavalier isolated-cold PASS lacks its preserved game result matching gameResultSha256.'
        }
        # The bond's pet benefits and claims reload exactly as the producer observed them before its save.
        $producerGame = Read-KmcJson (Join-Path (Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-evidence') ([string]$request.cavalierCold.producerRunId)) 'runtime-game-result.json')
        $coldGame = Read-KmcJson $coldGameResult
        if (Test-KmcOwnMinimal $request.runId) {
            Assert-KmcMinimalIsolation (Get-KmcLabRoot) $coldEvidence $request $coldGame $result
            $minimalDir = Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-evidence') $request.cavalierCold.producerRunId
            $minimalRequest = Read-KmcJson (Join-Path $minimalDir 'runtime-request.json')
            $minimalResult = Read-KmcJson (Join-Path $minimalDir 'runtime-result.json')
            if ($minimalRequest.runId -cne $request.cavalierCold.producerRunId -or
                $minimalResult.gameResultSha256 -cne (Get-KmcSha256 (Join-Path $minimalDir 'runtime-game-result.json'))) { throw 'Minimal source changed.' }
            Assert-KmcMinimalIsolation (Get-KmcLabRoot) $minimalDir $minimalRequest $producerGame $minimalResult
        }
        if ($request.scenario -cin @('cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-banner-charge','cavalier-challenge-spent')) { Assert-KmcCavalierCombatFixtureEvidence $request $coldGame.cavalierIsolatedCold }
        if ($request.scenario -cin @('cavalier-tactician-share','cavalier-tactician-swift')) { Assert-KmcCavalierTacticianEvidence $request $coldGame.cavalierIsolatedCold }
        elseif ($request.scenario -ceq 'cavalier-tactician-life') { Assert-KmcCavalierTacticianLifeEvidence $request $coldGame.cavalierIsolatedCold }
        elseif ($request.scenario -ceq 'cavalier-tactician-combat') { Assert-KmcCavalierTacticianCombatEvidence $request $coldGame.cavalierIsolatedCold }
        if ($request.scenario -ceq 'cavalier-banner-aura') { Assert-KmcCavalierBannerEvidence $request $coldGame.cavalierIsolatedCold }
        if ($request.scenario -ceq 'cavalier-banner-charge') { Assert-KmcCavalierBannerChargeEvidence $request $coldGame.cavalierIsolatedCold }
        if ($request.scenario -ceq 'cavalier-party-save') { Assert-KmcCavalierPartySaveEvidence $request $coldGame.cavalierIsolatedCold }
        if ($request.scenario -ceq 'cavalier-plan') { Assert-KmcCavalierPlanEvidence $request $coldGame.cavalierIsolatedCold -Game $coldGame; Assert-KmcPlanFinalControls $coldGame $request }
        if ($request.scenario -ceq 'cavalier-party-cold') { Assert-KmcCavalierPartyColdEvidence $request $coldGame.cavalierIsolatedCold }
        if ($request.scenario -ceq 'cavalier-own-cold') { Assert-KmcCavalierOwnColdEvidence $request $coldGame.cavalierIsolatedCold }
        # Bear and Boar cold run (scripts/runtime/BearBoarCold.ps1): its own evidence and counters, then, below, its save run again.
        if ($request.scenario -ceq 'bearboar-cold') { Assert-KmcBearBoarColdEvidence $request $coldGame.cavalierIsolatedCold; Assert-KmcBearBoarColdFinalControls $coldGame }
        if ($request.scenario -cin @('cavalier-challenge-mounted','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-cold','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-banner-charge')) { Assert-KmcMountedChallengeFinalControls $coldGame }
        $chargeReload = $request.scenario -ceq 'cavalier-strike-cold'
    $spentReload = $request.scenario -ceq 'cavalier-challenge-reload'
        $ownReload = $request.scenario -ceq 'cavalier-own-cold'
        $partyReload = $request.scenario -ceq 'cavalier-party-cold'
        if ($spentReload -or $chargeReload -or $partyReload -or $ownReload) {
            $producerDir=Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-evidence') $request.cavalierCold.producerRunId
            $producerRequest=Read-KmcJson (Join-Path $producerDir 'runtime-request.json')
            $producerResult=Read-KmcJson (Join-Path $producerDir 'runtime-result.json')
            if ($producerRequest.commit -cne $request.commit -or $producerRequest.dllSha256 -cne $request.dllSha256 -or
                $producerResult.status -cne 'PASS' -or $producerResult.gameResultSha256 -cne (Get-KmcSha256 (Join-Path $producerDir 'runtime-game-result.json'))) {
                throw 'Checkpoint source candidate or preserved result changed.'
            }
            [void](Get-KmcVerifiedSpentManual (Get-KmcLabRoot) $producerDir $request.cavalierCold.producerRunId $request.cavalierCold.manual.sha256 $producerRequest $producerResult $producerGame -ChargeCheckpoint:$chargeReload -PartyCheckpoint:$partyReload -OwnCheckpoint:$ownReload)
            $cp=$producerGame.cavalierIsolatedCold.combatFixture.checkpoint
            if ($partyReload) {
                $packageIdentity=Read-KmcJson ($PackagePath+'.manifest.json')
                if ($packageIdentity.dllMvid -cne $request.dllMvid -or $packageIdentity.dllSha256 -cne $request.dllSha256 -or
                    $packageIdentity.commit -cne $request.commit) {throw 'Cold candidate changed.'}
                Assert-KmcStrikeProducerPackage (Get-KmcLabRoot) $request.runId $request.cavalierCold.producerRunId $PackagePath $packageIdentity
            }
            if ($partyReload) { Assert-KmcCavalierPartyCold $request $coldGame.cavalierIsolatedCold $producerGame.cavalierIsolatedCold.combatFixture } else {
            if ($chargeReload) {
            if ($request.runId -cin (Get-KmcStrikeAttempts Clock)) {
                $packageIdentity=Read-KmcJson ($PackagePath+'.manifest.json')
                if ($packageIdentity.dllMvid -cne $request.dllMvid -or $packageIdentity.dllSha256 -cne $request.dllSha256 -or
                    $packageIdentity.commit -cne $request.commit) {throw 'Cold candidate changed.'}
                Assert-KmcStrikeProducerPackage (Get-KmcLabRoot) $request.runId $request.cavalierCold.producerRunId $PackagePath $packageIdentity
            }
            Assert-KmcCavalierChargeCold $request $coldGame.cavalierIsolatedCold $producerGame.cavalierIsolatedCold.combatFixture
        } elseif ($ownReload) {
                $packageIdentity=Read-KmcJson ($PackagePath+'.manifest.json')
                if ($packageIdentity.dllMvid -cne $request.dllMvid -or $packageIdentity.dllSha256 -cne $request.dllSha256 -or
                    $packageIdentity.commit -cne $request.commit) {throw 'Cold candidate changed.'}
                Assert-KmcStrikeProducerPackage (Get-KmcLabRoot) $request.runId $request.cavalierCold.producerRunId $PackagePath $packageIdentity
                $witness = @{
                    writer = Read-KmcJson (Join-Path $producerDir 'runtime-loader-inventory.json')
                    reader = Read-KmcJson (Join-Path (Split-Path -Parent $coldGameResult) 'runtime-loader-inventory.json')
                    writerProcess = $producerGame.processId
                    readerProcess = $coldGame.processId
                }
                Assert-KmcCavalierOwnCold $request $coldGame.cavalierIsolatedCold $producerGame.cavalierIsolatedCold.combatFixture -Witness $witness
        } else {
            Assert-KmcCavalierSpentReload $request $coldGame.cavalierIsolatedCold $cp $producerGame.cavalierIsolatedCold.combatFixture.controlIdentityAfter
        }
        }
        }
        # Bear and Boar cold run: its producer is verified on disk again (the same candidate, a passed and settled save run, both
        # leaves unchanged), and the loaded pair is bound to the record of the save step itself.
        $bearBoarReload = $request.scenario -ceq 'bearboar-cold'
        if ($bearBoarReload) {
            $bearBoarSource = Get-KmcBearBoarVerifiedManual (Get-KmcLabRoot) ([string]$request.cavalierCold.producerRunId) ([string]$request.cavalierCold.manual.sha256)
            if (-not (Test-KmcRecoverySave ([string]$request.runId)) -and ($bearBoarSource.commit -cne $request.commit -or $bearBoarSource.dllSha256 -cne $request.dllSha256)) { throw 'Checkpoint source candidate or preserved result changed.' }
            $cp = $producerGame.cavalierIsolatedCold.combatFixture.checkpoint
            Assert-KmcBearBoarColdPictures $coldGame.cavalierIsolatedCold ([string]$request.evidenceRoot)
            Assert-KmcBearBoarCold $request $coldGame.cavalierIsolatedCold $producerGame.cavalierIsolatedCold.combatFixture
        }
        # A plan that begins from another plan's save: that run is verified on disk again as it was before the launch, and the pair it begins with is that save's.
        $againFrom = $(if ($request.scenario -ceq 'cavalier-plan') { Get-KmcRecoveryInput ([string]$request.runId) })
        if ($againFrom) {
            [void](Get-KmcBearBoarVerifiedManual (Get-KmcLabRoot) $againFrom ([string]$request.cavalierCold.manual.sha256))
            $cp = $producerGame.cavalierIsolatedCold.combatFixture.checkpoint
            Assert-KmcRecoveryInputPair $request $coldGame.cavalierIsolatedCold.combatFixture.plan $producerGame.cavalierIsolatedCold.combatFixture.plan
        }
        $before = if ($againFrom -or $spentReload -or $chargeReload -or $partyReload -or $ownReload -or $bearBoarReload) { $cp.PSObject.Properties['benefits'] } else { $producerGame.cavalierIsolatedCreate.PSObject.Properties['benefits'] }; $after = $coldGame.cavalierIsolatedCold.PSObject.Properties['benefits']
        if ($null -eq $before -or $null -eq $after -or (ConvertTo-Json -InputObject @($before.Value) -Depth 6 -Compress) -cne (ConvertTo-Json -InputObject @($after.Value) -Depth 6 -Compress)) {
            throw 'Cavalier isolated-cold PASS does not reload the bond pet benefits and claims the producer observed before its save.'
        }
        $coldRoot = Read-KmcJson (Join-Path $coldEvidence 'isolated-campaign-root.json')
        $expectedColdRun = [IO.Path]::GetFullPath((Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-staging') ('persistence-' + [string]$request.runId)))
        $coldLeaves = @($coldRoot.savedGames)
        $ownSave = $request.scenario -ceq 'cavalier-plan' -and (Test-KmcOwnWriter $request.runId)
        $spentProducer = $ownSave -or $request.scenario -cin @('cavalier-challenge-spent','cavalier-strike-save','cavalier-party-save')
        $expectedInput = if ($chargeReload) { 'Manual_2_KMC_CAV_CHARGE.zks' } elseif ($ownReload) { $script:KmcOwnLeaf } elseif ($partyReload) { 'Manual_2_KMC_CAV_PARTY.zks' } elseif ($spentReload) { 'Manual_2_KMC_CAV_SPENT.zks' } else { 'Manual_1_KMC_CAV.zks' }
        # Bear and Boar: the cold run's input is its own leaf, and a plan that ended in save holds its one output beside the foundation.
        if ($bearBoarReload) { $expectedInput = Get-KmcPlanSaveLeaf $request.runId } elseif ($againFrom) { $expectedInput = Get-KmcPlanInputLeaf $request.runId }
        $bearBoarSave = $request.scenario -ceq 'cavalier-plan' -and (Test-KmcBearBoarWriter $request.runId)
        if ($bearBoarSave) { $spentProducer = $true }
        $inputLeaf = @($coldLeaves | Where-Object name -ceq $expectedInput)
        if ($spentProducer) {
            $outputName = if ($request.scenario -ceq 'cavalier-strike-save') {'Manual_2_KMC_CAV_CHARGE.zks'} elseif ($ownSave) {$script:KmcOwnLeaf} elseif ($request.scenario -ceq 'cavalier-party-save') {'Manual_2_KMC_CAV_PARTY.zks'} else {'Manual_2_KMC_CAV_SPENT.zks'}
            if ($bearBoarSave) { $outputName = Get-KmcPlanSaveLeaf $request.runId }
        $outputLeaf = @($coldLeaves | Where-Object name -ceq $outputName)
            $native = $coldGame.cavalierIsolatedCold.combatFixture.checkpoint.manual
            if ($outputLeaf.Count -ne 1 -or $outputLeaf[0].directory -ne $false -or
                $outputLeaf[0].length -ne $native.length -or $outputLeaf[0].sha256 -cne $native.sha256) {
                throw 'Challenge checkpoint root inventory differs from the committed Manual.'
            }
        }
        if ([string]$coldRoot.runId -cne [string]$request.runId -or [IO.Path]::GetFullPath([string]$coldRoot.root) -cne $expectedColdRun -or @($coldRoot.unexpectedLeaves).Count -ne 0 -or
            $coldLeaves.Count -ne (1 + [int]$spentProducer) -or $inputLeaf.Count -ne 1 -or $inputLeaf[0].directory -ne $false -or [string]$inputLeaf[0].sha256 -cne [string]$request.cavalierCold.manual.sha256) {
            throw 'Cavalier isolated-cold PASS does not show its own root holding exactly the unchanged copied Manual.'
        }
    }
    if ([string]$request.scenario -cin @('cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin') -and [string]$result.status -ceq 'PASS') {
        [void](Assert-KmcCavalierCreateEvidence $request $result (Get-KmcLabRoot))
    }
    Write-Host 'TOTAL PASS=11 FAIL=0'
    return
}

Assert-FixtureEcho $result.fixture $request.fixture
Assert-KmcReadOnlyArtifactManifest $request $result.evidenceManifestSha256
$gameResultPath = Join-Path ([IO.Path]::GetFullPath([string]$request.evidenceRoot)) 'runtime-game-result.json'
$gameEvidence = $null
if (Test-Path -LiteralPath $gameResultPath -PathType Leaf) {
    Assert-KmcNotReparsePoint $gameResultPath 'runtime game result evidence'
    Assert-KmcNotHardLink $gameResultPath 'runtime game result evidence'
    if ([string]$result.gameResultSha256 -cmatch '^[0-9a-f]{64}$' -and
        (Get-KmcSha256 $gameResultPath) -cne [string]$result.gameResultSha256) {
        throw 'Runtime result gameResultSha256 does not match the preserved game-result bytes.'
    }
    Assert-KmcManifestJsonMembersUnique $gameResultPath 'runtime game result evidence'
    $gameEvidence = Read-KmcJson $gameResultPath
    if ([int]$gameEvidence.schemaVersion -ne 2 -or
        [string]$gameEvidence.evidenceManifestSha256 -cne [string]$result.evidenceManifestSha256) {
        throw 'Runtime result and in-process result do not bind the same artifact manifest.'
    }
}
if ($result.baselineImmutable -ne $true -or $result.workingRestored -ne $true -or $result.saveWriteAllowlistPassed -ne $true) { throw 'Runtime result does not prove Baseline immutability, exact Working restoration, and the write allowlist.' }
if ($result.saveProtectionPassed -ne ($result.baselineImmutable -and $result.workingRestored -and $result.saveWriteAllowlistPassed)) { throw 'Runtime result saveProtectionPassed does not equal its three fixture safety proofs.' }
if ([string]$result.restoredSaveInventoryDigest -cnotmatch '^[0-9a-f]{64}$') { throw 'Runtime result lacks the restored save inventory digest.' }
Assert-SubscenarioResults $result
Assert-KmcChunk7NormalPlayerRuntimeBinding $request $gameEvidence ([string]$result.status) $result
$validatedArtifactManifest = Read-KmcJson (Join-Path ([IO.Path]::GetFullPath([string]$request.evidenceRoot)) 'runtime-artifacts.json')
Assert-KmcLifecycleScenarioEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status) -SubscenarioResults $result.subscenarioResults
Assert-KmcMovementScenarioEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status) -SubscenarioResults $result.subscenarioResults
Assert-KmcBoundaryScenarioEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status) -SubscenarioResults $result.subscenarioResults -GameResult $gameEvidence
Assert-KmcCombatScenarioEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status) -SubscenarioResults $result.subscenarioResults
Assert-KmcHorseNativeAssetAuditEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status) -SubscenarioResults $result.subscenarioResults
Assert-KmcHorseCompanionBlueprintRegistrationEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status) -SubscenarioResults $result.subscenarioResults
Assert-KmcHorseCompanionUnmountedEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status) -SubscenarioResults $result.subscenarioResults
Assert-KmcPersistenceScenarioEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status) -GameResult $gameEvidence
Assert-KmcNativeMammothArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7NativeBootstrapArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7BootstrapInventoryArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7AssistedColdInventoryArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7AssistedFixtureArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7SmallFixtureArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7StockMammothFixtureArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7AcquiredManualArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7ManualDerivedArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status) -CandidateArtifact $candidateArtifact
Assert-KmcChunk7CumulativeArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status) -CandidateArtifact $candidateArtifact
Assert-KmcChunk7ManualSeedArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status) -CandidateArtifact $candidateArtifact
Assert-KmcChunk7SmallArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7ProgressionArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7FieldArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7OrdinaryArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7WorldArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7PersistenceArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7CombatArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7RealtimeArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7NativeLifeArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcChunk7CleanupArtifacts -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status)
Assert-KmcPhase3dHorseScenarioEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$result.status) -SubscenarioResults $result.subscenarioResults
if ([string]$result.status -ceq 'PASS' -and ([int]$result.subscenarioFailCount -ne 0 -or [int]$result.assertionFailCount -ne 0)) { throw 'PASS runtime result contains subscenario failures.' }
Write-Host 'TOTAL PASS=29 FAIL=0'
