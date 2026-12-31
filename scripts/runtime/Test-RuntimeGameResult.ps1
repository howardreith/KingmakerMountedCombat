[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$GameResultPath,
    [Parameter(Mandatory = $true)][string]$RequestPath,
    [Parameter(Mandatory = $true)][string]$FingerprintPath,
    [Parameter(Mandatory = $true)][int]$ExpectedProcessId,
    [Parameter(Mandatory = $true)][DateTimeOffset]$NotBeforeUtc,
    [switch]$RequirePass,
    [switch]$VerifyLiveWorkingIdentity,
    [AllowNull()][string]$ExpectedLiveWorkingPath,
    # The loader the result is judged against. A current run passes the installed loader it measured before launch; a record
    # names a reviewed profile instead (default: the profile planning/ENVIRONMENT-FINGERPRINT.json describes).
    [string]$RuntimeLoaderProfileId,
    $RuntimeLoaderProfile,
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
. (Join-Path $PSScriptRoot 'RuntimeStartupEvidence.ps1')
. (Join-Path $PSScriptRoot 'PersistenceSaveFixtures.ps1')
. (Join-Path $PSScriptRoot 'PersistenceValidationFixtures.ps1')
. (Join-Path $PSScriptRoot 'RuntimeLoaderProfile.ps1')







function Assert-FixtureEcho {
    param($Actual, $Expected)
    Assert-KmcExactProperties $Actual @('baseline','working','writeAuthorization') 'runtime game-result fixture'
    foreach ($kind in @('baseline','working')) {
        Assert-KmcExactProperties $Actual.$kind @('internalName','fileName','sha256','length','lastWriteTimeUtcTicks','gameId','gameName','area') "runtime game-result $kind descriptor"
        foreach ($name in @('internalName','fileName','sha256','gameId','gameName','area')) {
            if ([string]$Actual.$kind.$name -cne [string]$Expected.$kind.$name) { throw "Runtime game-result fixture mismatch: $kind.$name" }
        }
        foreach ($name in @('length','lastWriteTimeUtcTicks')) {
            if ([long]$Actual.$kind.$name -ne [long]$Expected.$kind.$name) { throw "Runtime game-result fixture mismatch: $kind.$name" }
        }
    }
    Assert-KmcExactProperties $Actual.writeAuthorization @('mode','allowedInternalName','allowedFileName','baselineImmutable') 'runtime game-result write authorization'
    foreach ($name in @('mode','allowedInternalName','allowedFileName')) {
        if ([string]$Actual.writeAuthorization.$name -cne [string]$Expected.writeAuthorization.$name) { throw "Runtime game-result fixture mismatch: writeAuthorization.$name" }
    }
    if ($Actual.writeAuthorization.baselineImmutable -ne $Expected.writeAuthorization.baselineImmutable) { throw 'Runtime game-result fixture mismatch: writeAuthorization.baselineImmutable' }
}

function Assert-SubscenarioResults {
    param($Game)
    $missionScenarios = @(
        'persistence-p07-save','persistence-p07-load','persistence-p01-save','persistence-p01-load', 'persistence-p02-save', 'persistence-p02-load', 'persistence-p03-save', 'persistence-p03-load', 'persistence-p04-save', 'persistence-p04-load', 'persistence-p05-save', 'persistence-p05-load', 'persistence-p06-load',
        'mod-load-smoke','finalize-f1-creation-ui', 'export-mounted-contracts', 'export-candidate-mount-rigs', 'observe-mount-diagnostic-availability', 'horse-native-asset-audit', 'horse-companion-blueprint-registration', 'horse-companion-unmounted-suite', 'horse-mounted-alpha-suite', 'horse-native-controls-ux-suite',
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
    $missionScenarios += @(Get-KmcChunk7AssistedColdInventoryRows)
    $missionScenarios += @(Get-KmcChunk7AssistedFixtureRows)
    $missionScenarios += @(Get-KmcChunk7BootstrapInventoryRows)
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
    if ($null -eq $Game.subscenarioResults -or $Game.subscenarioResults -is [string]) { throw 'Runtime game-result subscenarioResults must be an array.' }
    $items = @($Game.subscenarioResults)
    if ($items.Count -eq 0) { throw 'Runtime game-result contains no named subscenarios.' }
    $names = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $pass = 0; $fail = 0; $assertionPass = 0; $assertionFail = 0
    foreach ($item in $items) {
        Assert-KmcExactProperties $item @('name','status','assertionPassCount','assertionFailCount','errors') 'runtime game-result subscenario'
        if (@($missionScenarios | Where-Object { $_ -ceq [string]$item.name }).Count -ne 1) { throw "Runtime game-result contains an unknown subscenario: $($item.name)" }
        if (-not $names.Add([string]$item.name)) { throw "Runtime game-result contains a duplicate subscenario: $($item.name)" }
        if ([string]$item.status -cnotin @('PASS','FAIL')) { throw 'Runtime game-result subscenario status is invalid.' }
        if ([int]$item.assertionPassCount -lt 0 -or [int]$item.assertionFailCount -lt 0 -or ([int]$item.assertionPassCount + [int]$item.assertionFailCount) -eq 0) { throw 'Runtime game-result subscenario assertion totals are invalid.' }
        if ($null -eq $item.errors -or $item.errors -is [string]) { throw 'Runtime game-result subscenario errors must be an array.' }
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
    if ([int]$Game.subscenarioTotal -ne $items.Count -or [int]$Game.subscenarioPassCount -ne $pass -or
        [int]$Game.subscenarioFailCount -ne $fail -or $pass + $fail -ne $items.Count -or
        [int]$Game.assertionPassCount -ne $assertionPass -or [int]$Game.assertionFailCount -ne $assertionFail) {
        throw 'Runtime game-result subscenario totals do not match the named results.'
    }
    Assert-KmcStockMammothSubscenarioSet $Game
    # A compound scenario (Get-KmcCompoundRuntimeScenarios) reports child case rows only; its dedicated validator owns the required case set.
    if (-not (Test-KmcCompoundRuntimeScenario ([string]$Game.scenario)) -and @($missionScenarios | Where-Object { $_ -ceq [string]$Game.scenario }).Count -eq 1 -and -not $names.Contains([string]$Game.scenario)) { throw 'Individual runtime scenario did not report its own named result.' }
}

& (Join-Path $PSScriptRoot 'Test-RuntimeRequest.ps1') -RequestPath $RequestPath
Assert-KmcManifestJsonMembersUnique $GameResultPath 'runtime game result'
$game = Read-KmcJson $GameResultPath
$request = Read-KmcJson $RequestPath
# Round 24 (R22-F5): acquired once and verified against the request identity; no local build output is consulted.
$candidateArtifact = if ((Test-KmcChunk7ManualDerivedScenario $request.scenario) -or (Test-KmcChunk7ManualSeedScenario $request.scenario) -or (Test-KmcChunk7CumulativeScenario $request.scenario)) { Get-KmcChunk7SelectedCandidateArtifact -PackagePath $PackagePath -ProductDllPath $ProductDllPath -Identity $request } else { $null }
$fingerprint = Read-KmcJson $FingerprintPath
$schemaVersion = [int]$request.schemaVersion
$commonRequired = @('schemaVersion','runId','scenario','status','branch','commit','productVersion','dllSha256','dllMvid','transactionToken','startedAtUtc','completedAtUtc','loadedModId','gameVersion','gameAssemblySha256','gameAssemblyMvid','ummVersion','ummSha256','harmony12Version','harmony12Sha256','relationshipState','movementExperimentEnabled','processId','currentGameMode','loadedAreaPresent','saveRequestCount','loadRequestCount','frameCount','elapsedSeconds','errors') + @(if ($null -ne $game.PSObject.Properties['startupTrace']) { Assert-KmcRuntimeStartupTrace $game.startupTrace; 'startupTrace' }) + @(if ($null -ne $game.PSObject.Properties['engineLogTail']) { Assert-KmcNativeEngineLogTail $game.engineLogTail; 'engineLogTail' })
if ($schemaVersion -eq 1) {
    # The no-save smoke is purely observational: it changes nothing and publishes the
    # live state it read, including the defaults the loaded build shipped with. This
    # list is the exact mirror of ModLoadSmokePolicy.PublishedFields, so a field cannot
    # be added on the product side and forgotten here.
    $v1Fields = @(
        'expectedModId','expectedProductVersion','gamePresent',
        'shippedMovementExperimentEnabled','shippedPairedActivationEnabled',
        'shippedUnifiedMountedTurnEnabled','shippedPairedCommandSchedulerEnabled',
        'shippedDiagnosticOverlayEnabled','settingsMutatedByScenario',
        'relationshipTransitionInFlight','registeredRelationshipShellCount',
        'relationshipProcessBindingCount','poisonedExecutionContextCount',
        'nativeCastRequestCount','dispatchAcceptedCount','dispatchRejectedCount',
        'pairedActivationPresent','pairedPartnerContextPresent',
        'managedControlFactCount','duplicateControlFactCount','managedHotbarSlotCount',
        'overlayObjectPresent','controlServiceSerializationSuspended')
    # The Cavalier's lab-only private publication scenario adds its own observation (the smoke's fields stay exact).
    # (A bootstrap failure, written before the composition root exists, has no such observation.)
    if ([string]$request.scenario -cin @('cavalier-private-publication','cavalier-outfit-photo') -and $null -ne $game.PSObject.Properties['cavalierPublication']) { $v1Fields += @('cavalierPublication') }
    if ((Test-KmcPublicScenario ([string]$request.scenario) 'Create') -and $null -ne $game.PSObject.Properties['cavalierIsolatedCreate']) { $v1Fields += @('cavalierIsolatedCreate') }
    if ((Test-KmcPublicScenario ([string]$request.scenario) 'Cold') -and $null -ne $game.PSObject.Properties['cavalierIsolatedCold']) { $v1Fields += @('cavalierIsolatedCold') }
    if ([string]$request.scenario -cin @('cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin') -and $null -ne $game.PSObject.Properties['cavalierIsolatedCreate']) { $v1Fields += @('cavalierIsolatedCreate') }
    if ([string]$request.scenario -cin @('cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent') -and $null -ne $game.PSObject.Properties['cavalierIsolatedCold']) { $v1Fields += @('cavalierIsolatedCold') }
    Assert-KmcExactProperties $game @($commonRequired + $v1Fields) 'runtime game result v1'
}
elseif ($schemaVersion -eq 2) {
    $v2Fields = @('fixture','fixtureIdentityVerified','baselineLoadRequestCount','workingLoadRequestCount','workingSaveRequestCount','suppressedWorkingSaveRequestCount','unauthorizedLoadRequestCount','unauthorizedSaveRequestCount','subscenarioTotal','subscenarioPassCount','subscenarioFailCount','assertionPassCount','assertionFailCount','evidenceManifestSha256','subscenarioResults')
    if($null-ne$game.PSObject.Properties['bootstrapDialogue']){
        Assert-KmcChunk7BootstrapDialogueResult $game $request
        $v2Fields+=@('bootstrapDialogue')
    }
    Assert-KmcExactProperties $game @($commonRequired + $v2Fields) 'runtime game result v2'
}
else { throw 'Runtime game-result request schema is unsupported.' }
if ([int]$game.schemaVersion -ne $schemaVersion) { throw 'Runtime game-result schemaVersion does not match the request.' }
foreach ($name in @('runId','scenario','branch','commit','productVersion','dllSha256','dllMvid','transactionToken')) {
    if ([string]$game.$name -cne [string]$request.$name) { throw "Game result identity mismatch: $name" }
}
$started = [DateTimeOffset]::MinValue; $completed = [DateTimeOffset]::MinValue
if (-not [DateTimeOffset]::TryParse([string]$game.startedAtUtc,[ref]$started) -or
    -not [DateTimeOffset]::TryParse([string]$game.completedAtUtc,[ref]$completed) -or
    $started -lt $NotBeforeUtc.AddSeconds(-5) -or $completed -lt $started -or
    $completed -gt [DateTimeOffset]::UtcNow.AddMinutes(1)) { throw 'Runtime game-result timestamps are invalid or outside the run.' }
$gameAuthority = @($fingerprint.kingmaker.files | Where-Object role -eq 'gameplayAssembly')[0]
$umm = @($fingerprint.kingmaker.files | Where-Object role -eq 'umm')[0]
$harmony = @($fingerprint.kingmaker.files | Where-Object role -eq 'harmony')[0]
if ($RuntimeLoaderProfileId -and $null -ne $RuntimeLoaderProfile) { throw 'Name a reviewed loader profile or pass the measured one, not both.' }
$loaderProfile = if ($null -ne $RuntimeLoaderProfile) { $RuntimeLoaderProfile } elseif ($RuntimeLoaderProfileId) { Get-KmcRuntimeLoaderProfile $RuntimeLoaderProfileId } else { Get-KmcRuntimeLoaderProfile }
if ($null -eq $RuntimeLoaderProfile -and ($loaderProfile.UmmSha256 -cne [string]$umm.sha256 -or $loaderProfile.UmmMvid -cne [string]$umm.mvid -or $loaderProfile.UmmFullName -cne [string]$umm.identity)) {
    throw "Runtime loader profile $($loaderProfile.Id) is not the measured environment's installed loader."
}
if ([string]$game.status -cnotin @('PASS','FAIL') -or [string]$game.loadedModId -cne 'KingmakerMountedCombat' -or
    [string]$game.gameVersion -cne [string]$fingerprint.kingmaker.displayVersion -or
    [string]$game.gameAssemblySha256 -cne [string]$gameAuthority.sha256 -or [string]$game.gameAssemblyMvid -cne [string]$gameAuthority.mvid -or
    [string]$game.ummVersion -cne $loaderProfile.UmmVersion -or [string]$game.ummSha256 -cne $loaderProfile.UmmSha256 -or
    [string]$game.harmony12Version -cne '1.2.0.1' -or [string]$game.harmony12Sha256 -cne [string]$harmony.sha256) { throw 'Runtime game-result platform identity is not exact.' }
if ([int]$game.processId -ne $ExpectedProcessId -or [string]::IsNullOrWhiteSpace([string]$game.currentGameMode) -or
    [int]$game.frameCount -lt 0 -or [double]$game.elapsedSeconds -lt 0.0 -or
    $null -eq $game.errors -or $game.errors -is [string]) { throw 'Runtime game-result process, timing, mode, or error shape is invalid.' }
if ([string]$game.status -ceq 'PASS' -and
    ([int]$game.frameCount -lt 10 -or [double]$game.elapsedSeconds -lt 1.0 -or @($game.errors).Count -ne 0)) {
    throw 'PASS runtime game result does not satisfy timing or zero-error qualification.'
}
if ([string]$game.status -ceq 'FAIL' -and @($game.errors).Count -eq 0) {
    throw 'FAIL runtime game result does not contain a structured error.'
}
if ($RequirePass -and [string]$game.status -cne 'PASS') { throw 'Runtime game result did not qualify as PASS.' }

if ($schemaVersion -eq 1) {
    $cavalierScenario = [string]$game.scenario -cin @('cavalier-private-publication','cavalier-outfit-photo')
    $createScenario = [string]$game.scenario -cin @('cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin')
    # The Paw case (cavalier-isolated-paw): the same isolated campaign and save, the Paw hire and its advancement instead of the human pair.
    $pawCase = [string]$game.scenario -ceq 'cavalier-isolated-paw'
    # The Paladin case (cavalier-isolated-paladin): two halfling Paladin 5 owners, a dog continued by Paw and a Horse refused by Paw.
    $paladinCase = [string]$game.scenario -ceq 'cavalier-isolated-paladin'
    $coldScenario = [string]$game.scenario -cin @('cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent')
    $publicScenario = Test-KmcPublicScenario ([string]$game.scenario) 'Game'
    if ([string]$game.scenario -cne 'mod-load-smoke' -and -not $publicScenario -and -not $cavalierScenario -and -not $createScenario -and -not $coldScenario) { throw 'Schema-v1 evidence names a scenario other than mod-load-smoke or the Cavalier publication, isolated-create and isolated-cold scenarios.' }
    # The bond's copied pet benefits as observed (CavalierBenefitObservation): well-formed rows, and a claim on the current pet
    # only while the pet holds the benefit. Their equality across the save is judged by the final reader.
    function Assert-KmcCavalierBenefitRows($Holder, [string]$What) {
        $rows = $Holder.PSObject.Properties['benefits']
        if ($null -eq $rows -or $rows.Value -isnot [System.Array] -or @($rows.Value | Where-Object { $null -eq $_ -or [string]::IsNullOrEmpty([string]$_.feature) -or
                [string]$_.featureGuid -cnotmatch '^[0-9a-f]{32}$' -or $_.claimsPet -isnot [bool] -or $_.petHolds -isnot [bool] -or $_.petEarns -isnot [bool] -or
                $_.nativeGrants -isnot [bool] -or -not (Test-KmcManifestJsonInteger $_.claimCount) -or -not (Test-KmcManifestJsonInteger $_.petRank) -or
                ($_.claimsPet -and (-not $_.petHolds -or [long]$_.claimCount -lt 1)) -or ($_.petHolds -ne ([long]$_.petRank -ge 1)) }).Count -ne 0) {
            throw ($What + ' PASS does not carry a consistent observation of the bond pet benefits and claims.')
        }
    }
    if ($coldScenario) {
        $chargeReload = $request.scenario -ceq 'cavalier-strike-cold'
        $spentReload = $request.scenario -ceq 'cavalier-challenge-reload'
        $advanced = $spentReload -or $chargeReload
        # The cold reload: every identity the create run recorded (the request's cold source), one load, no save, the class hidden.
        $co = if ($null -ne $game.PSObject.Properties['cavalierIsolatedCold']) { $game.cavalierIsolatedCold } else { $null }
        $src = $request.cavalierCold
        if ($null -eq $co -and [string]$game.status -ceq 'PASS') { throw 'Cavalier isolated-cold evidence is missing.' }
        if ([string]$game.status -ceq 'PASS') {
            if ($null -eq $co.PSObject.Properties['errors'] -or $co.errors -isnot [System.Array] -or @($co.errors).Count -ne 0 -or -not (Test-KmcManifestJsonInteger $co.assertionPassCount) -or
                [long]$co.assertionPassCount -ne (7 + [int]$advanced) -or -not (Test-KmcManifestJsonInteger $co.assertionFailCount) -or [long]$co.assertionFailCount -ne 0) { throw 'Cavalier isolated-cold PASS has an incorrect scenario assertion count or a recorded error.' }
            $expectedColdRoot = [IO.Path]::GetFullPath((Join-Path (Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-staging') ('persistence-' + [string]$request.runId)) 'Saved Games'))
            if ($null -eq $co.isolation -or [string]$co.isolation.root -cne $expectedColdRoot -or $co.isolation.runtimeBound -ne $true -or $co.isolation.nativeBound -ne $true) { throw 'Cavalier isolated-cold PASS does not show its own bound isolated root.' }
            if ([string]$co.world.gameId -cne [string]$src.manual.gameId -or [string]$co.world.area -cne [string]$src.manual.area -or [string]$co.world.mainActor -cne [string]$src.mainId) { throw 'Cavalier isolated-cold PASS does not restore the created campaign, area and main actor.' }
            $level = if ($chargeReload) { 3 } elseif ($spentReload) { 5 } else { 1 }
            $coOwner = $co.owner; $coPet = $co.pet
            if ($null -eq $coOwner -or $null -eq $coPet -or [string]$coOwner.id -cne [string]$src.ownerId -or [string]$coPet.id -cne [string]$src.petId -or [string]$coPet.master -cne [string]$src.ownerId -or
                [string]$coPet.blueprint -cne '4016c7db400ab721ff125aef9e65e202' -or ($advanced -and [long]$coPet.characterLevel -le 2) -or (!$advanced -and [long]$coPet.characterLevel -ne 2) -or [long]$coOwner.rank -ne $level -or [long]$coOwner.ownedPets -ne 1 -or
                @($coOwner.classes).Count -ne 1 -or [string]@($coOwner.classes)[0] -cne ("CavalierClass:$level") -or @($co.orders).Count -ne 1 -or [string]@($co.orders)[0] -cne 'Sword') {
                throw 'Cavalier isolated-cold PASS does not reload the declared Sword Cavalier level and its same one KMC Horse.'
            }
            Assert-KmcCavalierBenefitRows $co 'Cavalier isolated-cold'
            if ($chargeReload) { Assert-KmcCavalierChargeCold $request $co }
            if ($spentReload) { Assert-KmcCavalierSpentReload $request $co }
            if ($request.scenario -cin @('cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-banner-charge','cavalier-challenge-spent')) { Assert-KmcCavalierCombatFixtureEvidence $request $co }
            # The Tactician runs (cavalier-tactician-*) have their own readers, never the Challenge fixture assertions (only -combat enters combat).
            if ($request.scenario -cin @('cavalier-tactician-share','cavalier-tactician-swift')) { Assert-KmcCavalierTacticianEvidence $request $co }
            elseif ($request.scenario -ceq 'cavalier-tactician-life') { Assert-KmcCavalierTacticianLifeEvidence $request $co }
            elseif ($request.scenario -ceq 'cavalier-tactician-combat') { Assert-KmcCavalierTacticianCombatEvidence $request $co }
            # The Banner run (cavalier-banner-aura) never enters combat either: its own reader.
            if ($request.scenario -ceq 'cavalier-banner-aura') { Assert-KmcCavalierBannerEvidence $request $co }
            # The Banner charge run (cavalier-banner-charge) is a strike run: the Challenge fixture assertions above, then its own Banner reader.
            if ($request.scenario -ceq 'cavalier-banner-charge') { Assert-KmcCavalierBannerChargeEvidence $request $co }
            # The party pair (Sprint 03): the save run and the cold run each have their own reader.
            if ($request.scenario -ceq 'cavalier-party-save') { Assert-KmcCavalierPartySaveEvidence $request $co }
            # A native plan (Sprints 04 to 08): the generic plan reader, then the plan's own assertions.
            if ($request.scenario -ceq 'cavalier-plan') { Assert-KmcCavalierPlanEvidence $request $co -Game $game }
            if ($request.scenario -ceq 'cavalier-party-cold') { Assert-KmcCavalierPartyColdEvidence $request $co }
            if ($request.scenario -ceq 'cavalier-own-cold') { Assert-KmcCavalierOwnColdEvidence $request $co }
            # Bear and Boar: the cold run of a plan that ended in save (scripts/runtime/BearBoarCold.ps1); that plan itself wrote one Manual.
            if ($request.scenario -ceq 'bearboar-cold') { Assert-KmcBearBoarColdEvidence $request $co }
            if (-not (Test-KmcManifestJsonInteger $game.saveRequestCount) -or [long]$game.saveRequestCount -ne ([int]($request.scenario -cin @('cavalier-challenge-spent','cavalier-strike-save','cavalier-party-save') -or ($request.scenario -ceq 'cavalier-plan' -and (Test-KmcOwnWriter $request.runId))) + [int]($request.scenario -ceq 'cavalier-plan' -and (Test-KmcBearBoarWriter $request.runId))) -or -not (Test-KmcManifestJsonInteger $game.loadRequestCount) -or
                [long]$game.loadRequestCount -ne 1 -or $game.loadedAreaPresent -ne $true) { throw 'Cavalier isolated-cold PASS did not make the declared native load and write count in its loaded world.' }
        }
        elseif ($null -ne $co -and @($co.errors).Count -eq 0 -and @($game.errors).Count -eq 0) { throw 'Cavalier isolated-cold FAIL does not carry its own failure.' }
    }
    if ($createScenario) {
        # The isolated campaign and the first pair, as observed in-process: every one of the twelve assertions, the frozen
        # campaign identity, the declared Manual leaf, one human Cavalier 1 of the Sword with exactly one KMC Horse, the control.
        $ci = if ($null -ne $game.PSObject.Properties['cavalierIsolatedCreate']) { $game.cavalierIsolatedCreate } else { $null }
        if ($null -eq $ci -and [string]$game.status -ceq 'PASS') { throw 'Cavalier isolated-create evidence is missing.' }
        if ([string]$game.status -ceq 'PASS') {
            if ($null -eq $ci.PSObject.Properties['errors'] -or $ci.errors -isnot [System.Array] -or @($ci.errors).Count -ne 0 -or -not (Test-KmcManifestJsonInteger $ci.assertionPassCount) -or
                [long]$ci.assertionPassCount -ne $(if ($pawCase) { 10 } else { 12 }) -or -not (Test-KmcManifestJsonInteger $ci.assertionFailCount) -or [long]$ci.assertionFailCount -ne 0) { throw 'Cavalier isolated-create PASS does not carry its case''s passing assertions (twelve human, ten Paw) and no error.' }
            # Each case carries only its own hire: a Paw hire never in the human case, the human pair never in the Paw case.
            if (-not $pawCase -and $null -ne $ci.PSObject.Properties['paw']) { throw 'Cavalier isolated-create PASS carries a Paw hire; the human case has none.' }
            if (($pawCase -or $paladinCase) -and @(@('owner','pet','orders','builderLevels','benefits') | Where-Object { $null -ne $ci.PSObject.Properties[$_] }).Count -ne 0) { throw 'Cavalier isolated PASS of the Paw or Paladin case carries the human pair.' }
            if ($paladinCase -and $null -ne $ci.PSObject.Properties['paw']) { throw 'Cavalier isolated-paladin PASS carries a Paw hire.' }
            if (-not $paladinCase -and $null -ne $ci.PSObject.Properties['paladin']) { throw 'Cavalier isolated PASS carries the Paladin case outside its own scenario.' }
            $world = $ci.world; $manual = $ci.manual; $owner = $(if ($null -ne $ci.PSObject.Properties['owner']) { $ci.owner } else { $null }); $pet = $(if ($null -ne $ci.PSObject.Properties['pet']) { $ci.pet } else { $null })
            $guid = [Guid]::Empty
            if ($null -eq $world -or -not [Guid]::TryParse([string]$world.gameId, [ref]$guid) -or [string]$world.gameId -cne [string]$world.frozenGameId -or
                [string]$world.area -cne [string]$ci.preset.area) { throw 'Cavalier isolated-create PASS does not bind the native preset area to the frozen engine-minted campaign.' }
            if ($null -eq $manual -or [string]$manual.fileName -cne 'Manual_1_KMC_CAV.zks' -or [string]$manual.gameId -cne [string]$world.gameId -or
                [string]$manual.sha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'Cavalier isolated-create PASS does not record the declared Manual of the created campaign.' }
            $expectedRoot = [IO.Path]::GetFullPath((Join-Path (Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-staging') ('persistence-' + [string]$request.runId)) 'Saved Games'))
            if ($null -eq $ci.isolation -or [string]$ci.isolation.root -cne $expectedRoot -or $ci.isolation.runtimeBound -ne $true -or $ci.isolation.nativeBound -ne $true -or
                -not (Test-KmcManifestJsonInteger $world.autosaveWrites) -or [long]$world.autosaveWrites -ne 1 -or $game.loadedAreaPresent -ne $true) {
                throw 'Cavalier isolated-create PASS does not show its own bound isolated root, one first autosave and a loaded world.'
            }
            if ($paladinCase) {
                # A: Paladin 5 with the KMC Riding Dog, then Paw continuing that same dog (committed). B: Paladin 5 with the KMC Horse,
                # Paw refused before commit, a complete Sword preview continuing the Horse, cancelled with nothing changed.
                $pd = $ci.PSObject.Properties['paladin']
                if ($null -eq $pd -or $null -eq $pd.Value.caseA -or $null -eq $pd.Value.caseB) { throw 'Cavalier isolated-paladin PASS lacks its two Paladin cases.' }
                $pd = $pd.Value; $A = $pd.caseA; $B = $pd.caseB; $dog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431'; $horse = '4016c7db400ab721ff125aef9e65e202'
                foreach ($pair in @(@($A, $dog, 'RidingDog'), @($B, $horse, 'Horse'))) {
                    $case = $pair[0]; $base = $case.baseline
                    if ($null -eq $base -or [string]$case.race -cne 'Halfling' -or [long]$base.owner.characterLevel -ne 5 -or [long]$base.owner.paladinLevel -ne 5 -or @($base.owner.classes).Count -ne 1 -or
                        [long]$base.owner.rank -ne 5 -or [long]$base.owner.ownedPets -ne 1 -or [string]$base.owner.mountChoice -cne $pair[2] -or $null -eq $base.pet -or
                        [string]$base.pet.blueprint -cne $pair[1] -or [long]$base.pet.characterLevel -ne 5 -or [string]$base.pet.master -cne [string]$base.owner.id) {
                        throw ('Cavalier isolated-paladin PASS does not show a halfling Paladin 5 with its Divine Mount ' + $pair[2] + ' at rank 5 and 5 HD as its baseline.')
                    }
                    # Every grant, levels 2 to 6 in order, each to exactly its threshold at 100 percent.
                    $grants = @($case.experience)
                    if ($grants.Count -ne 5 -or @(0..4 | Where-Object { $null -eq $grants[$_] -or [long]$grants[$_].level -ne ($_ + 2) -or [long]$grants[$_].rate -ne 100 -or
                            [long]$grants[$_].after -ne [long]$grants[$_].target -or [long]$grants[$_].before -ge [long]$grants[$_].target }).Count -ne 0) {
                        throw 'Cavalier isolated-paladin PASS does not show the disclosed experience grants for levels 2 to 6, each to exactly its threshold at 100 percent.'
                    }
                }
                $after = $A.afterContinuation; $baseA = $A.baseline
                $levelA = $A.cavalierLevel; $choicesA = @(@($levelA.choices) | ForEach-Object { [string]$_ })
                if ($null -eq $after -or [string]$after.owner.id -cne [string]$baseA.owner.id -or @($after.owner.classes).Count -ne 2 -or @($after.owner.classes) -cnotcontains 'CavalierClass:1' -or
                    [long]$after.owner.paladinLevel -ne 5 -or [long]$after.owner.rank -ne 6 -or [long]$after.owner.ownedPets -ne 1 -or [string]$after.owner.mountChoice -cne 'RidingDog' -or
                    $null -eq $after.pet -or [string]$after.pet.id -cne [string]$baseA.pet.id -or [string]$after.pet.blueprint -cne $dog -or [long]$after.pet.characterLevel -ne 6 -or
                    [string]$after.pet.master -cne [string]$baseA.owner.id -or @($A.orders).Count -ne 1 -or [string]@($A.orders)[0] -cne 'Paw' -or
                    [string]$levelA.mode -cne 'LevelUp' -or [long]$levelA.nextLevel -ne 6 -or [string]$levelA.class -cne 'CavalierClass' -or
                    $choicesA -cnotcontains 'CavalierOrderSelection=CavalierOrderPawProgression' -or $choicesA -cnotcontains 'CavalierPawMountSelection=CavalierMountContinueRidingDog') {
                    throw 'Cavalier isolated-paladin PASS does not show Paw continuing the same Paladin dog: one companion, Paladin 5 + Cavalier 1, rank 6 and 6 HD.'
                }
                # Recomputed from the snapshots: each untiered Divine Mount benefit claimed at the baseline whose feature the Cavalier bond
                # carries must be claimed by both bonds and held once at rank 1; every other baseline claim must stay the Divine Mount's.
                $cavalierNow = @($after.cavalierBenefits); $divineNow = @($after.divineBenefits)
                $carried = @($cavalierNow | ForEach-Object { [string]$_.featureGuid })
                $baseClaims = @(@($baseA.divineBenefits) | Where-Object { $_.untiered -eq $true -and $_.claimsPet -eq $true })
                $expectedJoins = @($baseClaims | Where-Object { $carried -ccontains [string]$_.featureGuid })
                foreach ($claim in $baseClaims) {
                    $guid = [string]$claim.featureGuid
                    if (@($divineNow | Where-Object { [string]$_.featureGuid -ceq $guid -and $_.claimsPet -eq $true -and $_.petHolds -eq $true -and [long]$_.petRank -eq 1 }).Count -ne 1) {
                        throw ('Cavalier isolated-paladin PASS shows the Divine Mount no longer holding its claim on ' + [string]$claim.feature + '.')
                    }
                    if ($carried -ccontains $guid -and @($cavalierNow | Where-Object { [string]$_.featureGuid -ceq $guid -and $_.claimsPet -eq $true -and $_.petHolds -eq $true -and [long]$_.petRank -eq 1 }).Count -ne 1) {
                        throw ('Cavalier isolated-paladin PASS shows the Cavalier bond not joining the shared claim on ' + [string]$claim.feature + '.')
                    }
                }
                $shared = $A.sharedClaims
                if ($null -eq $shared -or $shared.observed -isnot [bool] -or $shared.observed -ne ($expectedJoins.Count -ne 0) -or @($shared.joins).Count -ne $expectedJoins.Count) {
                    throw 'Cavalier isolated-paladin PASS reports shared claims other than its snapshots show.'
                }
                $second = $A.secondPass
                if ($null -eq $second -or [long]$second.petCommits -ne 0 -or ($second.before | ConvertTo-Json -Depth 8 -Compress) -cne ($second.after | ConvertTo-Json -Depth 8 -Compress)) {
                    throw 'Cavalier isolated-paladin PASS does not show a second settlement pass that adds nothing.'
                }
                $preview = $B.preview; $choicesB = @(@($preview.choices) | ForEach-Object { [string]$_ })
                # The Paw is open to a halfling with any companion that advances (owner, 28 December 2026): the Horse goes on, and no second animal can be taken.
                $ordersB = $preview.PSObject.Properties['CavalierOrderSelectionIllegalAttempts']; $secondB = $preview.PSObject.Properties['CavalierPawMountSelectionIllegalAttempts']; $refusedB = @($(if ($null -ne $secondB) { $secondB.Value }) | Where-Object { $null -ne $_ })
                $closedB = @('Horse','RidingDog','Bear','Boar','Mammoth','Dog','Wolf','Elk','Smilodon','Leopard','MonitorLizard' | ForEach-Object { "CavalierMount$_" }) + 'CavalierMountContinueRidingDog'
                $takenB = @($choicesB | Where-Object { $_ -clike '*OrderSelection=*' -or $_ -clike '*MountSelection=*' })
                if ($null -eq $preview -or $preview.complete -isnot [bool] -or -not $preview.complete -or -not (Test-KmcManifestJsonInteger $preview.nextLevel) -or $preview.nextLevel -ne 6 -or [string]$preview.PSObject.Properties['class'].Value -cne 'CavalierClass' -or $takenB.Count -ne 2 -or $null -eq $ordersB -or @($ordersB.Value).Count -ne 0 -or $choicesB -cnotcontains 'CavalierOrderSelection=CavalierOrderPawProgression' -or
                    $choicesB -cnotcontains 'CavalierPawMountSelection=CavalierMountContinue' -or @($refusedB | Where-Object { $_.accepted -isnot [bool] -or $_.accepted }).Count -ne 0 -or
                    (@($refusedB | ForEach-Object { [string]$_.name } | Sort-Object) -join ',') -cne (@($closedB | Sort-Object) -join ',')) {
                    throw 'Cavalier isolated-paladin PASS does not show the Paw continuing the Horse in a complete preview that refuses every second animal.'
                }
                foreach ($seenB in @($B.beforePreview, $B.afterCancel)) {
                    if ($null -eq $seenB -or [string]$seenB.pet.master -cne [string]$B.baseline.owner.id -or [string]$seenB.pet.blueprint -cne [string]$B.baseline.pet.blueprint -or $seenB.owner.ownedPets -isnot [ValueType] -or $seenB.owner.ownedPets -is [bool] -or $seenB.owner.ownedPets -ne 1) {
                        throw 'Cavalier isolated-paladin PASS shows the Horse with another owner, or more than one companion, around its preview.'
                    }
                }
                if ($null -eq $B.beforePreview -or [string]$B.beforePreview.owner.id -cne [string]$B.baseline.owner.id -or [string]$B.beforePreview.pet.id -cne [string]$B.baseline.pet.id) {
                    throw 'Cavalier isolated-paladin PASS previews another Paladin or another Horse than its baseline.'
                }
                if ($null -eq $B.beforePreview -or ($B.beforePreview | ConvertTo-Json -Depth 8 -Compress) -cne ($B.afterCancel | ConvertTo-Json -Depth 8 -Compress) -or
                    @($B.afterCancel.owner.classes).Count -ne 1 -or [long]$B.afterCancel.owner.rank -ne 5) {
                    throw 'Cavalier isolated-paladin PASS does not show the cancelled preview leaving the Paladin and its Horse unchanged.'
                }
                if (@($pd.owners).Count -ne 2 -or [string]@($pd.owners)[0] -cne [string]$baseA.owner.id -or [string]@($pd.owners)[1] -cne [string]$B.baseline.owner.id) { throw 'Cavalier isolated-paladin PASS does not name its two owners.' }
                if ($null -eq $ci.control -or -not (Test-KmcCavalierControlUnchanged $ci.control.before $ci.control.after)) {
                    throw 'Cavalier isolated-paladin PASS does not show the control unchanged.'
                }
            }
            elseif ($pawCase) {
            # The Paw hire (RuntimeAutomationHost.CavalierIsolatedCreate.Paw.cs): a halfling Cavalier 1 of the Paw with one new KMC Riding
            # Dog at rank 1 and 2 HD; the disclosed experience to the level-4 threshold; three native level-ups; the same dog at rank 4
            # and 4 HD with Cavalier 4; a second settlement pass that adds nothing.
            $paw = $ci.PSObject.Properties['paw']
            if ($null -eq $paw -or $null -eq $paw.Value.first -or $null -eq $paw.Value.advanced) { throw 'Cavalier isolated-paw PASS lacks its Paw hire.' }
            $paw = $paw.Value; $dog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431'
            $f = $paw.first; $a = $paw.advanced
            if ([string]$f.race -cne 'Halfling' -or @($f.orders).Count -ne 1 -or [string]@($f.orders)[0] -cne 'Paw' -or @($f.owner.classes).Count -ne 1 -or [string]@($f.owner.classes)[0] -cne 'CavalierClass:1' -or
                [long]$f.owner.rank -ne 1 -or [long]$f.owner.ownedPets -ne 1 -or $null -eq $f.pet -or [string]$f.pet.blueprint -cne $dog -or [long]$f.pet.characterLevel -ne 2 -or
                [string]$f.pet.master -cne [string]$f.owner.id) {
                throw 'Cavalier isolated-paw PASS does not show a halfling Cavalier 1 of the Paw with one 2 HD KMC Riding Dog at rank 1.'
            }
            if ([string]$a.owner.id -cne [string]$f.owner.id -or @($a.orders).Count -ne 1 -or [string]@($a.orders)[0] -cne 'Paw' -or @($a.owner.classes).Count -ne 1 -or
                [string]@($a.owner.classes)[0] -cne 'CavalierClass:4' -or [long]$a.owner.rank -ne 4 -or [long]$a.owner.ownedPets -ne 1 -or $null -eq $a.pet -or
                [string]$a.pet.id -cne [string]$f.pet.id -or [string]$a.pet.blueprint -cne $dog -or [long]$a.pet.characterLevel -ne 4 -or [string]$a.pet.master -cne [string]$f.owner.id) {
                throw 'Cavalier isolated-paw PASS does not show the same Riding Dog, not replaced, at rank 4 and 4 HD with Cavalier 4.'
            }
            $xp = $paw.experienceSetup; $own = @($paw.ownLevels)
            if ($null -eq $xp -or [long]$xp.experienceRatePercent -ne 100 -or [long]$xp.targetLevel -ne 4 -or [long]$xp.before -ge [long]$xp.targetThreshold -or [long]$xp.after -ne [long]$xp.targetThreshold -or
                $own.Count -ne 3 -or @(0..2 | Where-Object { [string]$own[$_].mode -cne 'LevelUp' -or [long]$own[$_].nextLevel -ne ($_ + 2) -or [string]$own[$_].class -cne 'CavalierClass' }).Count -ne 0) {
                throw 'Cavalier isolated-paw PASS does not show the disclosed experience to exactly the level-4 threshold and three native Cavalier level-ups.'
            }
            $pawLevels = @($paw.builderLevels)
            $pawChoices = @(@($pawLevels | ForEach-Object { @($_.choices) }) | ForEach-Object { [string]$_ })
            if ($pawLevels.Count -ne 1 -or [string]$pawLevels[0].mode -cne 'CharGen' -or [string]$pawLevels[0].class -cne 'CavalierClass' -or
                @($pawChoices | Where-Object { $_ -clike 'CavalierOrderSelection=*' }).Count -ne 1 -or $pawChoices -cnotcontains 'CavalierOrderSelection=CavalierOrderPawProgression' -or
                @($pawChoices | Where-Object { $_ -clike 'CavalierPawMountSelection=*' }).Count -ne 1 -or $pawChoices -cnotcontains 'CavalierPawMountSelection=CavalierMountRidingDog' -or
                @(@($pawLevels[0].PSObject.Properties | Where-Object { $_.Name.EndsWith('IllegalAttempts', [StringComparison]::Ordinal) }) | ForEach-Object { @($_.Value) } |
                    Where-Object { $null -eq $_ -or $_.accepted -ne $false }).Count -ne 0 -or $null -ne $paw.PSObject.Properties['builderInProgress']) {
                throw 'Cavalier isolated-paw PASS does not show the Paw order and Riding Dog bond chosen once in the native builder with every illegal alternative refused.'
            }
            if ($null -eq $paw.controlAfter -or -not (Test-KmcCavalierControlUnchanged $ci.control.before $paw.controlAfter)) {
                throw 'Cavalier isolated-paw PASS does not show the control unchanged after the Paw hire.'
            }
            $second = $paw.secondPass
            if ($null -eq $second -or [long]$second.petCommits -ne 0 -or $null -eq $second.before -or
                ($second.before | ConvertTo-Json -Depth 8 -Compress) -cne ($second.after | ConvertTo-Json -Depth 8 -Compress)) {
                throw 'Cavalier isolated-paw PASS does not show a second settlement pass that adds nothing.'
            }
            Assert-KmcCavalierBenefitRows $f 'Cavalier isolated-paw (rank 1)'
            Assert-KmcCavalierBenefitRows $a 'Cavalier isolated-paw (rank 4)'
            }
            else {
            if ($null -eq $owner -or $null -eq $pet -or [string]$pet.master -cne [string]$owner.id -or [long]$owner.characterLevel -ne 1 -or [long]$owner.rank -ne 1 -or
                -not (Test-KmcManifestJsonInteger $owner.ownedPets) -or [long]$owner.ownedPets -ne 1 -or [string]$pet.blueprint -cne '4016c7db400ab721ff125aef9e65e202' -or
                @($owner.classes).Count -ne 1 -or [string]@($owner.classes)[0] -cne 'CavalierClass:1' -or
                [long]$pet.characterLevel -ne 2 -or @($ci.orders).Count -ne 1 -or [string]@($ci.orders)[0] -cne 'Sword' -or $ci.orderSkill.classSkill -ne $true -or
                [string]$ci.orderSkill.skill -cne 'SkillLoreReligion') {
                throw 'Cavalier isolated-create PASS does not show one Cavalier 1 of the Sword with its skill, rank 1 and one 2 HD Horse whose master it is.'
            }
            if ($null -eq $ci.control -or -not (Test-KmcCavalierControlUnchanged $ci.control.before $ci.control.after)) {
                throw 'Cavalier isolated-create PASS does not show the control unchanged.'
            }
            Assert-KmcCavalierBenefitRows $ci 'Cavalier isolated-create'
            # Sprint 02A: the Challenge grant the native game reports on the created Cavalier 1, when observed (receipts produced before
            # Sprint 02A carry none): the feature once, its ability once, one use as the resource's native maximum and amount, no mark.
            $challengeProperty = $ci.PSObject.Properties['challenge']
            if ($null -ne $challengeProperty) {
                $ch = $challengeProperty.Value
                $challengeNonInteger = @(@('featureCount', 'abilities', 'resourceMax', 'resourceLeft', 'marks') | Where-Object { $null -eq $ch -or -not (Test-KmcManifestJsonInteger $ch.$_) }).Count
                if ($null -eq $ch -or $ch.feature -ne $true -or $challengeNonInteger -ne 0 -or
                    [long]$ch.featureCount -ne 1 -or [long]$ch.abilities -ne 1 -or [long]$ch.resourceMax -ne 1 -or [long]$ch.resourceLeft -ne 1 -or [long]$ch.marks -ne 0) {
                    throw 'Cavalier isolated-create PASS carries a Challenge observation that is not one feature, one ability, one native use and no mark.'
                }
            }
            # The native builder's own record (Sprint8Build): exactly one CharGen level of the Cavalier, each selection chosen once, the
            # pinned Sword order and Horse bond, every illegal alternative of a pinned selection offered to the native controller and
            # refused (a repeated click on the chosen option is reported as DuplicateAccepted, a native no-op, not a grant: the owner's
            # one order and one pet above certify that), no avoided option chosen and no selection left unfilled by a skip.
            $levels = @($ci.builderLevels)
            if ($levels.Count -ne 1 -or $null -eq $levels[0] -or [string]$levels[0].mode -cne 'CharGen' -or -not (Test-KmcManifestJsonInteger $levels[0].nextLevel) -or
                [long]$levels[0].nextLevel -ne 1 -or [string]$levels[0].class -cne 'CavalierClass' -or $null -ne $ci.PSObject.Properties['builderInProgress']) {
                throw 'Cavalier isolated-create PASS does not carry exactly its one committed CharGen Cavalier level.'
            }
            # Choices per selection name (ordinal; a selection the native level holds twice may record two). The pinned rows and every
            # row with avoided options must hold exactly one choice.
            $level = $levels[0]; $selected = New-Object 'System.Collections.Generic.Dictionary[string,System.Collections.Generic.List[string]]' ([StringComparer]::Ordinal)
            foreach ($choice in @($level.choices)) {
                $text = [string]$choice; $at = $text.IndexOf('=')
                if ($at -lt 1 -or $at -eq $text.Length - 1) { throw 'Cavalier isolated-create PASS carries a malformed builder choice.' }
                $row = $text.Substring(0, $at)
                if (-not $selected.ContainsKey($row)) { $selected[$row] = New-Object 'System.Collections.Generic.List[string]' }
                $selected[$row].Add($text.Substring($at + 1))
            }
            $single = { param($Row) if ($selected.ContainsKey($Row) -and $selected[$Row].Count -eq 1) { $selected[$Row][0] } else { $null } }
            if ([string](& $single 'CavalierOrderSelection') -cne 'CavalierOrderSwordProgression' -or [string](& $single 'CavalierMountSelection') -cne 'CavalierMountHorse') {
                throw 'Cavalier isolated-create PASS does not show the pinned Sword order and Horse bond chosen in the builder.'
            }
            foreach ($pinned in @('CavalierOrderSelection', 'CavalierMountSelection')) {
                $attempts = $level.PSObject.Properties[$pinned + 'IllegalAttempts']; $repeat = $level.PSObject.Properties[$pinned + 'DuplicateAccepted']
                if ($null -eq $attempts -or $attempts.Value -isnot [System.Array] -or $null -eq $repeat -or $repeat.Value -isnot [bool] -or
                    @($attempts.Value | Where-Object { $null -eq $_ -or $_.accepted -ne $false -or [string]::IsNullOrEmpty([string]$_.name) -or [string]$_.name -ceq [string](& $single $pinned) }).Count -ne 0) {
                    throw ('Cavalier isolated-create PASS does not show every illegal ' + $pinned + ' alternative refused by the native controller.')
                }
            }
            foreach ($property in @($level.PSObject.Properties)) {
                if ($property.Name -ceq 'skippedOptionalSelections') { throw 'Cavalier isolated-create PASS records a skipped selection.' }
                if ($property.Name.EndsWith('AvoidedOptions', [StringComparison]::Ordinal)) {
                    $row = $property.Name.Substring(0, $property.Name.Length - 'AvoidedOptions'.Length)
                    $taken = & $single $row
                    if ($property.Value -isnot [System.Array] -or @($property.Value).Count -eq 0 -or $null -eq $taken -or @($property.Value | ForEach-Object { [string]$_ }) -ccontains [string]$taken) {
                        throw ('Cavalier isolated-create PASS shows ' + $row + ' without a safe choice distinct from its avoided options.')
                    }
                }
            }
            }
            if (-not (Test-KmcManifestJsonInteger $game.saveRequestCount) -or [long]$game.saveRequestCount -ne 2 -or -not (Test-KmcManifestJsonInteger $game.loadRequestCount) -or
                [long]$game.loadRequestCount -ne 0) { throw 'Cavalier isolated-create PASS did not make exactly two native saves and no load.' }
        }
        elseif ($null -ne $ci -and @($ci.errors).Count -eq 0 -and @($game.errors).Count -eq 0) { throw 'Cavalier isolated-create FAIL does not carry its own failure.' }
    }
    if ($publicScenario) { [void](Assert-KmcPublicGame $request $game (Get-KmcPublicProducerGame $request)) }
    if ($cavalierScenario) {
        # The publication of the exact Cavalier class (its stable identity), the exact list while published, the withdrawal and
        # the exact restoration, as observed in-process. Lists are compared element by element.
        $cp = if ($null -ne $game.PSObject.Properties['cavalierPublication']) { $game.cavalierPublication } else { $null }
        # Only a bootstrap failure (written before the composition root exists: its service observations are null, not observed)
        # may lack the publication observation.
        # The bootstrap writer leaves every service observation null (not observed).
        $unobserved = @('shippedMovementExperimentEnabled','shippedPairedActivationEnabled','shippedUnifiedMountedTurnEnabled','shippedPairedCommandSchedulerEnabled',
            'shippedDiagnosticOverlayEnabled','relationshipTransitionInFlight','registeredRelationshipShellCount','relationshipProcessBindingCount','poisonedExecutionContextCount',
            'nativeCastRequestCount','dispatchAcceptedCount','dispatchRejectedCount','pairedActivationPresent','pairedPartnerContextPresent','managedControlFactCount',
            'duplicateControlFactCount','managedHotbarSlotCount','overlayObjectPresent','controlServiceSerializationSuspended')
        $bootstrapShape = @($unobserved | Where-Object { $null -ne $game.$_ }).Count -eq 0 -and (Test-KmcManifestJsonInteger $game.frameCount) -and [long]$game.frameCount -eq 0 -and
            $null -ne $game.elapsedSeconds -and ($game.elapsedSeconds -is [double] -or $game.elapsedSeconds -is [long] -or $game.elapsedSeconds -is [int]) -and [double]$game.elapsedSeconds -eq 0.0 -and
            (Test-KmcManifestJsonInteger $game.loadRequestCount) -and [long]$game.loadRequestCount -eq 0 -and (Test-KmcManifestJsonInteger $game.saveRequestCount) -and [long]$game.saveRequestCount -eq 0
        if ($null -eq $cp -and ([string]$game.status -ceq 'PASS' -or -not $bootstrapShape)) { throw 'Cavalier publication evidence is missing.' }
        if ($null -eq $cp) { $cp = [pscustomobject]@{ status = 'FAIL'; errors = @($game.errors) } }
        # Every list element is a lowercase 32-digit class id (a null list or element is not an observation).
        function Get-CavalierList($Name) {
            if ($null -eq $cp.PSObject.Properties[$Name] -or $null -eq $cp.$Name -or $cp.$Name -isnot [System.Array]) { return $null }
            $items = @($cp.$Name)
            foreach ($item in $items) { if ($null -eq $item -or $item -isnot [string] -or [string]$item -cnotmatch '^[0-9a-f]{32}$') { return $null } }
            return ,@($items | ForEach-Object { [string]$_ })
        }
        function Test-SameList($Left, $Right) {
            if ($null -eq $Left -or $null -eq $Right -or @($Left).Count -ne @($Right).Count) { return $false }
            for ($index = 0; $index -lt @($Left).Count; $index++) { if ([string]@($Left)[$index] -cne [string]@($Right)[$index]) { return $false } }
            return $true
        }
        $cpStatus = if ($null -ne $cp.PSObject.Properties['status']) { [string]$cp.status } else { '' }
        $cpErrors = if ($null -ne $cp.PSObject.Properties['errors']) { @($cp.errors) } else { @() }
        if ($cpStatus -ceq 'PASS') {
            $before = Get-CavalierList 'classListBefore'; $published = Get-CavalierList 'classListPublished'; $after = Get-CavalierList 'classListAfter'
            if ($null -eq $cp.PSObject.Properties['errors'] -or $cp.errors -isnot [System.Array] -or -not (Test-KmcManifestJsonInteger $cp.assertionFailCount) -or -not (Test-KmcManifestJsonInteger $cp.assertionPassCount) -or
                [long]$cp.assertionFailCount -ne 0 -or [long]$cp.assertionPassCount -ne 5 -or @($cpErrors).Count -ne 0) { throw 'Cavalier publication PASS does not carry five passing assertions and an empty error list.' }
            if ($null -eq $cp.PSObject.Properties['withdrawAttempts'] -or -not (Test-KmcManifestJsonInteger $cp.withdrawAttempts) -or [long]$cp.withdrawAttempts -lt 1) { throw 'Cavalier publication PASS does not record its withdrawal calls.' }
            if ([string]$cp.classGuid -cne 'a6e90935699aeabbd4a3f3b15fe9f5f0') { throw 'Cavalier publication PASS published another class than the Cavalier.' }
            if ([string]$game.currentGameMode -cne 'None') { throw 'Cavalier publication PASS was not observed at the idle main menu (game mode None).' }
            if ($null -eq $before -or @($before).Count -eq 0 -or @($before) -ccontains [string]$cp.classGuid) { throw 'Cavalier publication PASS does not show the class hidden before publication.' }
            $place = if ($null -eq $published -or $null -eq $cp.PSObject.Properties['classesListed']) { 'the listed classes were not recorded' } else { Get-KmcCavalierPlaceProblem $before $published $cp.classesListed }
            if ($place -cne '') { throw ('Cavalier publication PASS does not show exactly the original classes with the Cavalier in its place among them while published: ' + $place + '.') }
            if (-not (Test-SameList $after $before)) { throw 'Cavalier publication PASS does not show the exact original class list after withdrawal.' }
            # The outfit run is a publication run that also took the six pictures; the publication run itself takes none.
            $outfit = if ($null -ne $cp.PSObject.Properties['outfit']) { $cp.outfit } else { $null }
            if ([string]$game.scenario -ceq 'cavalier-outfit-photo') { Assert-KmcCavalierOutfit $outfit ([string]$cp.classGuid) ([string]$request.evidenceRoot) }
            elseif ($null -ne $outfit) { throw 'The Cavalier publication run carries outfit pictures.' }
        }
        elseif ($cpStatus -cne 'FAIL' -or @($cpErrors).Count -eq 0) { throw 'Cavalier publication FAIL does not carry its own failure.' }
        # The overall verdict: a publication PASS with a failed smoke observation is an overall FAIL (its errors are the smoke's).
        if ([string]$game.status -ceq 'PASS' -and $cpStatus -cne 'PASS') { throw 'A PASS runtime result carries a failed Cavalier publication.' }
    }
    # Identity the observation itself carries, independent of the request echo above.
    if ([string]$game.expectedModId -cne 'KingmakerMountedCombat' -or
        [string]$game.loadedModId -cne [string]$game.expectedModId -or
        [string]$game.expectedProductVersion -cne [string]$request.productVersion -or
        [string]$game.productVersion -cne [string]$game.expectedProductVersion) {
        throw 'Mod-load smoke evidence does not bind the exact mod id and product version it observed.'
    }
    # The smoke changes nothing. This is asserted, not inferred from the absence of code.
    if ($game.settingsMutatedByScenario -ne $false) { throw 'Mod-load smoke reported mutating a diagnostic setting.' }
    # The shipped settings are published observations, not gates: either value is lawful.
    # All five must be recorded as booleans on a PASS so the evidence cannot claim a
    # default it never read, and the live movement-experiment reading must equal the
    # shipped one -- an observational smoke has no scope of its own to diverge from.
    $shippedFields = @('shippedMovementExperimentEnabled','shippedPairedActivationEnabled',
        'shippedUnifiedMountedTurnEnabled','shippedPairedCommandSchedulerEnabled','shippedDiagnosticOverlayEnabled')
    # Every forbidden active state, asserted directly rather than through a scoped proxy.
    $absentFlags = @('loadedAreaPresent','relationshipTransitionInFlight','pairedActivationPresent',
        'pairedPartnerContextPresent','overlayObjectPresent','controlServiceSerializationSuspended')
    $zeroCounts = @('saveRequestCount','loadRequestCount','registeredRelationshipShellCount',
        'relationshipProcessBindingCount','poisonedExecutionContextCount','nativeCastRequestCount',
        'dispatchAcceptedCount','dispatchRejectedCount','managedControlFactCount',
        'duplicateControlFactCount','managedHotbarSlotCount')
    # The isolated-create run loads its own world and makes its two declared saves (checked above); every other observation stays exact.
    # A Cavalier with a supported Horse leases the native mounted control fact (and may place its hotbar slot) even with the
    # feature off: for the one pair at most two of each, never a duplicate (the native run records the exact values).
    # The public runs have their own counts (Assert-KmcPublicGame); their characters lease mounted controls, and the removal run mounts once.
    if ($publicScenario) { $absentFlags = @($absentFlags | Where-Object { $_ -cne 'loadedAreaPresent' }); $zeroCounts = @() }
    if ($createScenario -or $coldScenario) {
        $absentFlags = @($absentFlags | Where-Object { $_ -cne 'loadedAreaPresent' })
        $zeroCounts = @($zeroCounts | Where-Object { $_ -cnotin @('saveRequestCount','loadRequestCount','managedControlFactCount','managedHotbarSlotCount') })
        if ($request.scenario -cin @('cavalier-challenge-mounted','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-cold','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-banner-charge') -and $game.status -ceq 'PASS') {
            Assert-KmcMountedChallengeFinalControls $game
            # NativeMountedControlService increments these totals at command registration
            # and context binding. Both must reconcile to the two completed controls above.
            $zeroCounts = @($zeroCounts | Where-Object { $_ -cnotin @('nativeCastRequestCount','dispatchAcceptedCount',
                'registeredRelationshipShellCount','relationshipProcessBindingCount') })
        }
        if ($request.scenario -ceq 'cavalier-own-cold' -and (Test-KmcLionReload $request.runId) -and $game.status -ceq 'PASS') {
            Assert-KmcLionCommands $game
            $zeroCounts = @($zeroCounts | Where-Object { $_ -cnotin @('nativeCastRequestCount','dispatchAcceptedCount','registeredRelationshipShellCount','relationshipProcessBindingCount') })
        }
        # A native plan's counters reconcile with its own finished mounts and charges.
        if ($request.scenario -ceq 'cavalier-plan' -and $game.status -ceq 'PASS') {
            Assert-KmcPlanFinalControls $game $request
            # It also holds the rejected count to the plan's own late mount orders, each refused for the size: zero for every other plan. That comparison allows
            # a measurement's tolerance; a count is a whole number, and then only the exact one is left.
            if (-not (Test-KmcManifestJsonInteger $game.dispatchRejectedCount)) { throw "The native plan's dispatchRejectedCount is no whole number: $($game.dispatchRejectedCount)" }
            $zeroCounts = @($zeroCounts | Where-Object { $_ -cnotin @('nativeCastRequestCount','dispatchAcceptedCount','dispatchRejectedCount','registeredRelationshipShellCount','relationshipProcessBindingCount') })
        }
        # A Bear and Boar cold run's counters reconcile with the one Dismount it ordered, if it ordered one.
        if ($request.scenario -ceq 'bearboar-cold' -and $game.status -ceq 'PASS') {
            Assert-KmcBearBoarColdFinalControls $game
            $zeroCounts = @($zeroCounts | Where-Object { $_ -cnotin @('nativeCastRequestCount','dispatchAcceptedCount','registeredRelationshipShellCount','relationshipProcessBindingCount') })
        }
        # The mounted controls per owner (controlOwners, the control service's own population and lease policy at the finish, when
        # the aggregate counters were taken): every fact exactly as the policy decides, the aggregates equal to the rows, no
        # duplicate; the one Cavalier owner holds exactly MountCompanion and MountState while movement is enabled (none when
        # disabled); the control and every other unit hold none.
        if ([string]$game.status -ceq 'PASS') {
            $holder = if ($createScenario) { $game.cavalierIsolatedCreate } else { $game.cavalierIsolatedCold }
            $ownerIds = @(if ($paladinCase) { @($holder.paladin.owners) | ForEach-Object { [string]$_ } } elseif ($pawCase) { [string]$holder.paw.advanced.owner.id }
                elseif ($request.scenario -cin @('cavalier-strike-ranger','cavalier-strike-company','cavalier-strike-dual')) { Get-KmcStrikeControlOwners $request $holder }
                elseif ($request.scenario -cin @('cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat')) { Get-KmcTacticianControlOwners $request $holder }
                elseif ($request.scenario -ceq 'cavalier-banner-aura') { Get-KmcBannerControlOwners $request $holder }
                elseif ($request.scenario -cin @('cavalier-party-save','cavalier-party-cold')) { Get-KmcPartyControlOwners $request $holder }
                elseif ($request.scenario -ceq 'cavalier-own-cold') { Assert-KmcOwnControlLeases $game $holder; Get-KmcOwnControlOwners $holder }
                elseif ($request.scenario -ceq 'bearboar-cold') { Get-KmcBearBoarColdControlOwners $holder }
                elseif ($request.scenario -ceq 'cavalier-plan') { Get-KmcPlanControlOwners $request $holder }
                else { [string]$holder.owner.id })
            $ownerId = [string]$ownerIds[0]
            $controlId = if ($createScenario) { [string]$holder.control.before.id } else { [string]$holder.world.mainActor }
            $rows = $holder.PSObject.Properties['controlOwners']
            if ($null -eq $rows -or $rows.Value -isnot [System.Array] -or @($rows.Value).Count -eq 0 -or [string]::IsNullOrEmpty($ownerId)) { throw 'Cavalier isolated PASS lacks its mounted-control owner observation.' }
            $factTotal = 0; $slotTotal = 0; $ownerSeen = $false; $ownersSeen = 0
            foreach ($row in @($rows.Value)) {
                if ($null -eq $row -or $null -ne $row.PSObject.Properties['fault'] -or [string]::IsNullOrEmpty([string]$row.unit) -or -not (Test-KmcManifestJsonInteger $row.hotbarSlots) -or $row.facts -isnot [System.Array]) {
                    throw 'Cavalier isolated PASS carries a malformed mounted-control owner row.'
                }
                $slotTotal += [long]$row.hotbarSlots
                foreach ($fact in @($row.facts)) {
                    if ($null -eq $fact -or [string]$fact.guid -cnotmatch '^[0-9a-f]{32}$' -or [string]::IsNullOrEmpty([string]$fact.kind) -or $fact.desired -isnot [bool] -or
                        -not (Test-KmcManifestJsonInteger $fact.count) -or [long]$fact.count -ne $(if ($fact.desired) { 1 } else { 0 })) {
                        throw ('Cavalier isolated PASS shows a mounted-control fact other than the lease policy decides on ' + [string]$row.unit + '.')
                    }
                    $factTotal += [long]$fact.count
                }
                $desiredKinds = @(@($row.facts) | Where-Object { $_.desired } | ForEach-Object { [string]$_.kind } | Sort-Object)
                if ($ownerIds -ccontains [string]$row.unit) {
                    $ownerSeen = $true; $ownersSeen++
                    # The policy leases MountState to a supported unmounted owner whatever the movement feature; MountCompanion only with it.
                    $expected = if ($game.movementExperimentEnabled -eq $true) { 'MountCompanion|MountState' } else { 'MountState' }
                    # The OWN-specific comparison above binds all three sets and their blueprint identities.
                    if ($request.scenario -cne 'cavalier-own-cold' -and ($desiredKinds -join '|') -cne $expected) { throw 'Cavalier isolated PASS does not lease exactly the expected mounted controls to its Cavalier owner.' }
                }
                elseif ($desiredKinds.Count -ne 0 -or [long]$row.hotbarSlots -ne 0) { throw ('Cavalier isolated PASS leases mounted controls to a unit other than its Cavalier owner (' + [string]$row.unit + $(if ([string]$row.unit -ceq $controlId) { ', the control' } else { '' }) + ').') }
            }
            if (-not $ownerSeen -or $ownersSeen -ne $ownerIds.Count) { throw 'Cavalier isolated PASS lacks the mounted-control row of a selected owner.' }
            if (-not (Test-KmcManifestJsonInteger $game.managedControlFactCount) -or [long]$game.managedControlFactCount -ne $factTotal -or
                -not (Test-KmcManifestJsonInteger $game.managedHotbarSlotCount) -or [long]$game.managedHotbarSlotCount -ne $slotTotal -or [long]$game.duplicateControlFactCount -ne 0) {
                throw 'Cavalier isolated PASS mounted-control aggregates do not equal its owner observation.'
            }
        }
    }
    if ([string]$game.status -ceq 'PASS') {
        if ($game.gamePresent -ne $true) { throw 'Mod-load smoke PASS observed no game singleton.' }
        # The own-state cold run ends with its loaded pair mounted; its reader holds the pair itself.
        if ([string]$game.relationshipState -cnotin @('Unmounted') + @(if ($request.scenario -ceq 'cavalier-own-cold') { 'Mounted' })) { throw 'Mod-load smoke PASS is not unmounted.' }
        foreach ($name in $shippedFields) {
            if ($game.$name -isnot [bool]) { throw "Mod-load smoke PASS did not record the shipped setting: $name" }
        }
        if ($game.movementExperimentEnabled -ne $game.shippedMovementExperimentEnabled) {
            throw 'Mod-load smoke PASS reported a live movement-experiment state that differs from the shipped default it published.'
        }
        foreach ($name in $absentFlags) {
            if ($name -ceq 'pairedActivationPresent' -and $request.scenario -ceq 'cavalier-own-cold' -and
                $game.$name -is [bool] -and $game.$name) {
                Assert-KmcOwnFinalActivation $game $game.cavalierIsolatedCold.party
                continue
            }
            if ($game.$name -isnot [bool] -or $game.$name -ne $false) { throw "Mod-load smoke PASS observed active state: $name" }
        }
        foreach ($name in $zeroCounts) {
            if (-not (Test-KmcManifestJsonInteger $game.$name) -or [long]$game.$name -ne 0) { throw "Mod-load smoke PASS observed a non-zero count: $name" }
        }
    }
    else {
        # A bootstrap failure never finished building the composition root, so it has no
        # settings and no services to read. Nulls are lawful there and nowhere else, and
        # a recorded value must still be of the right type.
        foreach ($name in ($shippedFields + $absentFlags)) {
            if ($null -ne $game.$name -and $game.$name -isnot [bool]) { throw "Mod-load smoke FAIL recorded a non-boolean observation: $name" }
        }
        foreach ($name in $zeroCounts) {
            if ($null -ne $game.$name -and -not (Test-KmcManifestJsonInteger $game.$name)) { throw "Mod-load smoke FAIL recorded a non-integral count: $name" }
        }
    }
    Write-Host 'TOTAL PASS=27 FAIL=0'
    return
}

Assert-FixtureEcho $game.fixture $request.fixture
Assert-KmcReadOnlyArtifactManifest $request $game.evidenceManifestSha256 -GameResult
. (Join-Path $PSScriptRoot 'WorkingLoadDeserializationEvidence.ps1')
Assert-KmcWorkingLoadDeserializationArtifact $request $game
if ([int]$game.loadRequestCount -ne ([int]$game.baselineLoadRequestCount + [int]$game.workingLoadRequestCount + [int]$game.unauthorizedLoadRequestCount) -or
    [int]$game.saveRequestCount -ne ([int]$game.workingSaveRequestCount + [int]$game.suppressedWorkingSaveRequestCount + [int]$game.unauthorizedSaveRequestCount)) { throw 'Save-backed runtime aggregate save/load counters do not reconcile.' }
Assert-SubscenarioResults $game
$validatedArtifactManifest = Read-KmcJson (Join-Path ([IO.Path]::GetFullPath([string]$request.evidenceRoot)) 'runtime-artifacts.json')
Assert-KmcLifecycleScenarioEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status) -SubscenarioResults $game.subscenarioResults
Assert-KmcMovementScenarioEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status) -SubscenarioResults $game.subscenarioResults
Assert-KmcBoundaryScenarioEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status) -SubscenarioResults $game.subscenarioResults -GameResult $game -VerifyLiveWorkingIdentity:$VerifyLiveWorkingIdentity -ExpectedLiveWorkingPath $ExpectedLiveWorkingPath
Assert-KmcCombatScenarioEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status) -SubscenarioResults $game.subscenarioResults
Assert-KmcHorseNativeAssetAuditEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status) -SubscenarioResults $game.subscenarioResults
Assert-KmcHorseCompanionBlueprintRegistrationEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status) -SubscenarioResults $game.subscenarioResults
Assert-KmcHorseCompanionUnmountedEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status) -SubscenarioResults $game.subscenarioResults
Assert-KmcPersistenceScenarioEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status) -GameResult $game
Assert-KmcNativeMammothArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7NativeBootstrapArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7AssistedColdInventoryArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7AssistedFixtureArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7BootstrapInventoryArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7SmallFixtureArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7StockMammothFixtureArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7AcquiredManualArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7ManualDerivedArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status) -CandidateArtifact $candidateArtifact
Assert-KmcChunk7CumulativeArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status) -CandidateArtifact $candidateArtifact
Assert-KmcChunk7ManualSeedArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status) -CandidateArtifact $candidateArtifact
Assert-KmcChunk7SmallArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7ProgressionArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7FieldArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7OrdinaryArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7WorldArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcMatchedPoolArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7PersistenceArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7CombatArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7RealtimeArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7NativeLifeArtifact -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcChunk7CleanupArtifacts -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status)
Assert-KmcPhase3dHorseScenarioEvidence -Request $request -Manifest $validatedArtifactManifest -Status ([string]$game.status) -SubscenarioResults $game.subscenarioResults
if ([string]$game.status -ceq 'PASS') {
    $nativeBootstrap=Test-KmcChunk7NativeBootstrapScenario $game.scenario
    $assistedFixture=Test-KmcChunk7AssistedFixtureScenario $game.scenario
    $assistedWriteCount=0
    if($assistedFixture){
        # The complete emitted contract was checked by the artifact validator above.
        $assistedOutput=Read-KmcJson (Join-Path $request.evidenceRoot 'chunk7-assisted-fixture-evidence.json')
        $assistedWriteCount=@($assistedOutput.observations.nativeWrites).Count
        if($assistedWriteCount-notin@(2,3)){throw 'Assisted setup lacks its exact initial Auto, optional level-up Auto and final Manual count.'}
    }
    if($game.fixtureIdentityVerified-isnot[bool]-or$game.fixtureIdentityVerified-ne(-not($nativeBootstrap-or$assistedFixture))-or[string]$game.relationshipState-cne'Unmounted'){
        throw 'PASS requires its exact fixture-deserialization disposition and an unmounted relationship.'
    }
    $alternating=$game.scenario-cin @('persistence-p05-save','persistence-p05-load')-and$request.persistenceCase-ceq'alternating'
    # Campaign B writes A twice and B's engine autosave always; its manual save
    # in B happens only when the authored start allows one, which the run
    # records and the evidence validator has already tied to the bytes on disk.
    $campaignB=$game.scenario-ceq'persistence-p07-save'-and$request.persistenceCase-ceq'campaign-b'
    $campaignBWrites=if($campaignB){
        $bRows=@(Get-Content -LiteralPath (Join-Path ([IO.Path]::GetFullPath([string]$request.evidenceRoot)) 'persistence-observations.jsonl')|ForEach-Object{$_|ConvertFrom-Json})
        $frozen=@($bRows|Where-Object kind -CEQ 'campaign-b-frozen')
        if($frozen.Count-ne1){throw 'P07 campaign B quota needs its exact frozen observation.'}
        if($frozen[0].detail.manualSaved-eq$true){4}else{3}
    }else{0}
    # The integration-absent cold load runs with every KMC guard removed before
    # the native load, so the authorization prefixes that count loads and
    # writes are not installed: both quotas are exactly zero.
    $absentKmc=$game.scenario-ceq'persistence-p07-load'-and$request.persistenceCase-ceq'absent-kmc'
    $f2Upgrade=$game.scenario-ceq'persistence-p05-load'-and$null-ne$request.PSObject.Properties['finalize2Controls']-and$request.finalize2Controls-eq$true
    $expectedNativeWrites = if($assistedFixture){$assistedWriteCount} elseif($f2Upgrade-and$request.persistenceCase-ceq'quick'){2} elseif($game.scenario-ceq'persistence-p05-load'-and$request.persistenceCase-ceq'quick'-and$null-ne$request.PSObject.Properties['upgradeChain']-and$request.upgradeChain-eq$true){1} elseif(Test-KmcChunk7OwnedPairsScenario $game.scenario){Get-KmcChunk7OwnedWriteCount $request} elseif($game.scenario-ceq'chunk7-persistence-save'-and$request.persistenceCase-ceq'multi-owned-worker-cancel-manual'){2} elseif($game.scenario-ceq'chunk7-cumulative-acquisition'){1} elseif($game.scenario-ceq'chunk7-acquired-manual-derivative'){1} elseif(Test-KmcChunk7StockMammothFixtureScenario $game.scenario){1} elseif(Test-KmcChunk7SmallFixtureScenario $game.scenario){1} elseif($game.scenario-ceq'chunk7-manual-derived-acquisition'){1} elseif($game.scenario-ceq'chunk7-bootstrap-manual-seed'){1} elseif($nativeBootstrap){1} elseif(Test-KmcChunk7ProgressionScenario $game.scenario){$request.progression.expectedNativeWriteCount} elseif($game.scenario-cin@('chunk7-ordinary-acquisition','chunk7-persistence-save')-or($game.scenario-ceq'chunk7-persistence-load'-and$request.persistenceCase-cin@('legacy-schema1-resave-manual','legacy-mounted-pending-tb-manual'))){1} elseif($game.scenario-ceq'persistence-p07-load'-and$request.persistenceCase-cin @('area-cross-entry-auto','area-cross-exit-auto')){1} elseif($campaignB){$campaignBWrites} elseif($game.scenario-ceq'persistence-p07-load'-and$request.persistenceCase-ceq'campaign-b'){1} elseif($game.scenario-ceq'persistence-p07-save'){if($request.persistenceCase-ceq'area-dungeon-entry'){1}elseif($request.persistenceCase-cin @('mounted-charge-area','mounted-charge-session','mounted-charge-disable')){0}elseif($request.persistenceCase-ceq'mounted-charge-removal'){2}elseif($request.persistenceCase-cin @('area-reload','area-cross-entry','area-cross-exit','serialization-cancel-output','prepare-removal','rider-death','mount-death','rider-size-change')){2}elseif($request.persistenceCase-ceq'disable-during-load'){1}else{3}} elseif($alternating){if($game.scenario-ceq'persistence-p05-save'){2}else{1}} elseif ([string]$game.scenario -ceq 'persistence-p05-save') { 3 } elseif ([string]$game.scenario -ceq 'persistence-p04-save' -and [string]$request.persistenceCase -ceq 'combat-mount-routes') { 3 } elseif ([string]$game.scenario -ceq 'persistence-p04-save' -and [string]$request.persistenceCase -ceq 'pending-mount-area') { 0 } elseif ([string]$game.scenario -cin @('persistence-p01-save','persistence-p02-save','persistence-p03-save','persistence-p04-save')) { 1 } else { 0 }
    $expectedWorkingLoads = if($nativeBootstrap-or$assistedFixture-or$game.scenario-ceq'finalize-f1-creation-ui'){0} elseif(Test-KmcChunk7OwnedPairsScenario $game.scenario){Get-KmcChunk7OwnedLoadCount $request} elseif($game.scenario-ceq'chunk7-persistence-load'-and$request.persistenceCase-ceq'multi-exploration-three-loads-manual'){3} elseif($absentKmc){0} elseif($game.scenario-ceq'persistence-p06-load'-and$request.persistenceCase-cin @('combat-missing','combat-ai')){4} elseif($game.scenario-ceq'persistence-p07-save'){if($request.persistenceCase-cin @('area-dungeon-entry','area-reload','area-cross-entry','area-cross-exit','mounted-charge-area','mounted-charge-session','mounted-charge-disable','mounted-charge-removal')){1}elseif($request.persistenceCase-ceq'cancel-wait'){4}elseif($request.persistenceCase-cin @('serialization-cancel','serialization-cancel-output','disable-reenable','prepare-removal')){1}elseif($campaignB-or$request.persistenceCase-cin @('rider-death','mount-death','rider-size-change')){2}else{3}} elseif($game.scenario-ceq'persistence-p06-load'-and$request.persistenceCase-cin @('legacy','schema1','missing-rider','missing-mount','mismatched-profile','failed-area-load')){3} elseif($alternating-and$game.scenario-ceq'persistence-p05-load'){3} elseif($f2Upgrade-and$request.persistenceCase-ceq'manual'){2} elseif ([string]$game.scenario -cin @('mounted-pair-load-safety','boundary-suite')) { 2 } else { 1 }
    if ([int]$game.baselineLoadRequestCount -ne 0 -or [int]$game.unauthorizedLoadRequestCount -ne 0 -or
        [int]$game.unauthorizedSaveRequestCount -ne 0 -or [int]$game.workingLoadRequestCount -ne $expectedWorkingLoads -or
        [int]$game.loadRequestCount -ne $expectedWorkingLoads -or [int]$game.workingSaveRequestCount -ne $expectedNativeWrites) {
        throw 'Save-backed PASS crossed its exact scenario-bound load/save quota.'
    }
    $expectedSuppressedSaves = if ([string]$game.scenario -ceq 'native-save-clean-dismount') { 1 } else { 0 }
    if ([int]$game.suppressedWorkingSaveRequestCount -ne $expectedSuppressedSaves -or
        [int]$game.saveRequestCount -ne ($expectedSuppressedSaves + $expectedNativeWrites)) {
        throw 'Save-backed PASS crossed its exact suppressed-save request quota.'
    }
    # The post-disposal failed-load case deliberately ends with no world: the
    # engine destroys the old one, fails to build the new one, and then cannot
    # load any archive in that process. For that one case the expectation is
    # INVERTED rather than skipped, so an accidental world would still fail.
    if (([string]$game.scenario -ceq 'persistence-p06-load' -and [string]$request.persistenceCase -ceq 'failed-area-load') -or ([string]$game.scenario -ceq 'persistence-p07-save' -and [string]$request.persistenceCase -ceq 'mounted-charge-session')) {
        if ($game.movementExperimentEnabled -ne $false -or $game.loadedAreaPresent -ne $false -or
            [string]$game.currentGameMode -cne 'None') {
            throw 'P06 failed-load PASS must end with no loaded world and no active native game mode.'
        }
    }
    elseif ($game.scenario -ceq 'finalize-f1-creation-ui') {
        if ($game.movementExperimentEnabled -ne $false -or $game.loadedAreaPresent -ne $false -or
            $game.saveRequestCount -ne 0 -or $game.loadRequestCount -ne 0) { throw 'F1 creator session entered an area or requested archive access.' }
    }
    elseif ($game.movementExperimentEnabled -ne $false -or $game.loadedAreaPresent -ne $true -or
        [string]$game.currentGameMode -cne 'Default') { throw 'Save-backed PASS did not restore its exact game-mode and diagnostic-setting boundary.' }
    if ([int]$game.subscenarioFailCount -ne 0 -or [int]$game.assertionFailCount -ne 0) { throw 'PASS runtime game result contains subscenario failures.' }
}
else {
    if ([int]$game.subscenarioFailCount -lt 1 -or [int]$game.assertionFailCount -lt 1) { throw 'FAIL runtime game result lacks a failed subscenario assertion.' }
}
Write-Host "TOTAL PASS=$(if([string]$game.status -ceq 'PASS'){39}else{34}) FAIL=0"
