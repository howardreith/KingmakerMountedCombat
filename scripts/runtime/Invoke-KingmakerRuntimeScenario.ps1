[CmdletBinding(SupportsShouldProcess=$true,ConfirmImpact='High')]
param(
    [ValidateSet(
        'chunk7-normal-player-control','chunk7-stock-mammoth-fixture-preparation','chunk7-small-fixture-preparation','chunk7-assisted-cold-inventory','chunk7-assisted-fixture-preparation','chunk7-owned-two-pair-campaign','chunk7-cumulative-acquisition','chunk7-acquired-manual-derivative','chunk7-manual-derived-acquisition','chunk7-bootstrap-manual-seed','chunk7-bootstrap-cold-inventory','chunk7-native-main-bootstrap','chunk7-native-progression','chunk7-small-profile-calibration','chunk7-ordinary-field-admission','chunk7-ordinary-acquisition','chunk7-two-pair-exploration','chunk7-persistence-save','chunk7-persistence-load','chunk7-two-pair-combat-rider-first','chunk7-two-pair-combat-mount-first','chunk7-two-pair-realtime-core','chunk7-two-pair-realtime-casting','chunk7-two-pair-realtime-charge','chunk7-two-pair-native-life-cleanup',
        'mod-load-smoke','cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent','cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','finalize-f1-creation-ui','finalize-f1-finish','export-mounted-contracts','export-candidate-mount-rigs','observe-mount-diagnostic-availability','horse-native-asset-audit','horse-companion-blueprint-registration','horse-companion-unmounted-suite','horse-mounted-alpha-suite','horse-native-controls-ux-suite',
        'chunk6c-casting-rt','chunk6c-casting-tb','chunk6c-casting-unmounted-rt','chunk6c-casting-unmounted-tb','sprint3-approach-rt','sprint3-approach-rt-neighbor','sprint3-approach-rt-spells','sprint3-approach-rt-trap','sprint3-approach-tb','sprint4-natural-rt','finalize4-ai-rt','sprint4-natural-tb','sprint4-intent-rt','sprint5-small-rt','sprint5-dog-rt','sprint6-feat-rt','sprint6-feat-tb','sprint6-feat-forced-rt','sprint6-shield-rt','sprint6-shield-tb','sprint7-charge-rt','sprint7-charge-tb','sprint7-charge-tb-mount-first','sprint7-charge-pounce-rt','sprint7-charge-queue-rt','sprint7-charge-reforce-tb','sprint8-paladin-choice-rt','sprint8-paladin-mount-rt','sprint8-paladin-dog-rt','sprint8-paladin-mixed-rt','sprint8-paladin-celestial-rt','sprint8-paladin-tb','finalize-f2-controls-rt','finalize3-economy-tb','finalize3-economy-rt','finalize6-falls-tb','finalize6-falls-completion-tb',
        'chunk6d-staged-rt','chunk6d-staged-tb','chunk6e-reaction-rt','chunk6e-reaction-tb',
        'cavalier-public-create','cavalier-public-base','cavalier-mammoth-save','cavalier-mammoth-cold','cavalier-public-cold','cavalier-removal','cavalier-public-pre','cavalier-removal-absent',
        'chunk6b-charge-rt','chunk6b-charge-core-rt','chunk6b-charge-interruption-rt','chunk6b-charge-lifecycle-rt', 'chunk6b-charge-tb', 'chunk6b-charge-path-rt', 'chunk6b-charge-path-tb', 'chunk6a-combat-mount-rt', 'chunk6a-combat-mount-tb', 'chunk6a-mount-preamble', 'chunk6a-mammoth-mount-rt','chunk6a-mammoth-mount-tb','chunk6a-paused-queue','chunk6a-refused-policy-disabled','chunk6a-refused-foreign-companion','chunk6a-refused-wrong-creature-target','chunk6a-refused-mount-selected','chunk6a-refused-multiple-selection','chunk6a-refused-foreign-selection','chunk6a-mount-approach','chunk6a-geometry-change','chunk6a-obstruction','chunk6a-stop-approach','chunk6a-combat-end-approach','chunk6a-disable-approach','chunk6a-command-replacement','chunk6a-repeated-mount-request','chunk6a-ownership-change','chunk6a-size-form-change','chunk6a-lost-direct-control','chunk6a-rider-incapacitated','chunk6a-mount-incapacitated','chunk6a-hotbar-approach','chunk6a-allocation-rider-first-tb','chunk6a-allocation-mount-first-tb','chunk6a-mount-spent-move-tb','chunk6a-mount-spent-standard-tb','chunk6a-mount-spent-all-tb','chunk6a-rider-without-move-tb','chunk6a-rider-other-action-tb','chunk6a-unrelated-candidate-between-tb','chunk6a-dismount-after-rider-expenditure-tb','chunk6a-dismount-after-mount-expenditure-tb','chunk6a-dismount-immediately-after-mount-tb','chunk6a-dismount-feature-disabled-rt','chunk6a-dismount-policy-disabled-rt','chunk6a-auto-use-mount-rt','chunk6a-auto-use-dismount-rt', 'chunk6a-adoption-compensation-rt', 'chunk6a-adoption-compensation-tb', 'chunk6a-left-area', 'chunk6a-view-agent-lost', 'chunk6a-loading-cutscene', 'chunk6a-generation-change', 'chunk6a-injected-exception', 'chunk6a-rider-death-approach', 'chunk6a-mount-death-approach', 'chunk6a-turn-end-approach-tb', 'chunk6a-mode-exit-tb', 'chunk4-rider-incapacitation-tb', 'chunk4-rider-death-tb', 'chunk4-mount-death-tb', 'chunk4-targeting-rider-rt', 'chunk4-targeting-mount-rt', 'chunk4-ground-arrival-rt', 'chunk4-horse-strike-comparison-rt', 'chunk4-targeting-area-unmounted-rt', 'chunk4-obstruction-ranged-rt', 'chunk4-ranged-native-control-rt', 'chunk4-interrupt-melee-rt', 'chunk4-interrupt-ranged-rt', 'chunk4-inspection-rt', 'chunk4-session-rt', 'chunk4-session-tb', 'chunk4-sustained-melee-rt', 'chunk4-sustained-ranged-rt', 'chunk4-sustained-tb', 'chunk4-charge-safety-rt', 'chunk4-charge-safety-tb', 'actor-allocation-rider-first-tb', 'actor-allocation-mount-first-tb', 'actor-allocation-rider-first-unmounted-tb', 'actor-allocation-mount-first-unmounted-tb', 'ordinary-attack-controls-tb', 'unmounted-attack-controls-rt', 'phase3h-combat-loop-rt', 'phase3h-combat-loop-tb', 'phase3g-native-controls-rt', 'phase3g-native-controls-tb', 'phase3d-unified-combat-rt-suite','phase3d-unified-combat-tb-suite','phase3d-horse-presentation-suite',
        'player-action-availability','mount-dismount-user-flow',
        'mounted-pair-create-and-clear','mounted-pair-double-mount-rejected','mounted-pair-invalid-pair-rejected',
        'mounted-pair-cleanup-idempotent','mounted-pair-death-cleanup','mounted-pair-combat-start-cleanup',
        'mounted-pair-area-unload-cleanup','mounted-pair-mod-disable-cleanup',
        'mounted-pair-combat-start-retained','mounted-pair-combat-end-retained',
        'mounted-pair-rider-death-cleanup','mounted-pair-mount-death-cleanup',
        'mounted-pair-rider-incapacitated-cleanup','mounted-pair-mount-incapacitated-cleanup',
        'mounted-pair-rider-native-incapacitated-cleanup','mounted-pair-mount-native-incapacitated-cleanup',
        'mounted-pair-companion-removal-cleanup','mounted-pair-view-destroyed-cleanup','mounted-pair-exception-cleanup',
        'mounted-pair-open-ground',
        'mounted-pair-stop-start','mounted-pair-turns-and-corners','mounted-pair-doorway','mounted-distance-door-interaction','mounted-pair-selection',
        'mounted-pair-party-formation','mounted-pair-pause-unpause','mounted-pair-destination-cancel',
        'mounted-pair-turn-based-entry-cleanup','mounted-pair-realtime-entry-cleanup','mounted-pair-save-safety',
        'mounted-pair-load-safety','mounted-pair-area-transition-safety','fixture-intake','persistence-isolation','persistence-p07-save','persistence-p07-load','persistence-p01-save','persistence-p01-load','persistence-p02-save','persistence-p02-load','persistence-p03-save','persistence-p03-load','persistence-p04-save','persistence-p04-load','persistence-p05-save','persistence-p05-load','persistence-p06-load','lifecycle-suite','combat-lifecycle-suite',
        'native-save-clean-dismount','native-area-clean-dismount','native-mode-transition-cleanup',
        'presentation-residue-and-uninstall-safety','pose-idle','pose-walk-run','pose-turn-stop',
        'pose-doorway-formation','pose-equipment-variants','ui-selection-portrait-actionbar',
        'camera-follow-and-command-routing','chunk4-traversal-core','chunk4-traversal-slope','chunk4-area-cleanup','movement-suite','boundary-suite','presentation-suite',
        'mounted-rider-melee-hit-rt','mounted-rider-melee-hit-tb','mounted-rider-melee-miss-rt',
        'mounted-mammoth-primary-hit-rt','mounted-mammoth-primary-hit-tb',
        'mounted-rider-melee-move-to-attack-rt','mounted-rider-melee-move-to-attack-tb',
        'mounted-rider-melee-command-cancel-rt','mounted-rider-melee-command-cancel-tb',
        'mounted-rider-melee-command-interrupt-rt','mounted-rider-melee-command-interrupt-tb',
        'mounted-rider-melee-combat-end-rt','mounted-rider-melee-combat-end-tb',
        'mounted-rider-melee-human-play-path-rt','mounted-rider-melee-human-play-path-tb',
        'combat-core-control-suite',
        'manual-visual-review'
    )][string]$Scenario='mod-load-smoke',
    [ValidatePattern('^[A-Za-z0-9._-]{1,120}$')][string]$RunId,
    [ValidateRange(360,1200)][int]$TimeoutSeconds=360,
    [switch]$SaveAccessAllowed,
    # Explicit private compatibility selection. Other modes keep the actual live
    # mod set. This mode stages KMC alone while retaining installed UMM/Harmony.
    [switch]$BaseGameOnly,
    [switch]$DevelopmentScopedAudit,
    # Isolated persistence runs only: hand the engine the isolated root spelled exactly as a
    # player's Unity persistent data path (forward slashes joined with backslashes), so the
    # run keeps the player's path condition while every write stays in the same owned root.
    [switch]$EngineShapedSaveRoot,
    # Sprint 1 UPG-01: the genuine prior-version archive chain (the P05 Quick cold load that resaves one Manual; the P05
    # Manual cold load of that resave in a new process). Base-game staging with the archive's retained dependencies only.
    [switch]$UpgradeChain,
    # F2: the upgrade chain also carries the public control (two producer Manuals; the consumer loads both).
    [switch]$Finalize2Controls,
    # Explicitly retained foreign mod folders (the archive's own serialized dependencies) staged beside KMC in base-game mode.
    [string]$RetainedDependencySelectionPath,
    [switch]$ObserveWorkingDeserialization,
    [switch]$F11NativeAllocationProbe,
    [switch]$OwnerStockRemoval,
    [ValidateSet('authored-main-campaign')][string]$NativeBootstrapCase,
    [string]$OrdinarySelectionPath,
    [string]$OrdinaryFieldSelectionPath,
    [string]$BootstrapInventorySelectionPath,
    [string]$AssistedColdInventorySelectionPath,
    [string]$ManualSeedSelectionPath,
    [string]$AcquiredManualSelectionPath,
    [string]$AssistedFixtureSelectionPath,
    [string]$OwnedPairsSelectionPath,
    [string]$ManualDerivedSelectionPath,
    [string]$CumulativeAcquisitionSelectionPath,
    [string]$SmallCalibrationSelectionPath,
    [string]$SmallFixtureSelectionPath,
    [string]$StockMammothFixtureSelectionPath,
    [string]$ProgressionSelectionPath,
    [string]$PackagePath,
    [string]$FrozenSourceRoot,
    [string]$FrozenSourceFreezePath,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedFrozenSourceFreezeSha256,
    [ValidatePattern('^[A-Za-z0-9._-]{1,120}$')][string]$PersistenceSourceRunId,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedPersistenceSourceSha256,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedPersistenceAlternateSha256,
    # The foreign-header P06 derivative is campaign B's own manual archive from a
    # completed campaign-b run; the alternate hash above then names that archive.
    [ValidatePattern('^[A-Za-z0-9._-]{1,120}$')][string]$PersistenceForeignSourceRunId,
    # The genuine no-DLL cleanup-save observation: the removal observer package
    # (a separate minimal UMM mod) is staged in place of KMC for that one run.
    [string]$ObserverPackagePath,
    # Row 32 under run plan gate G7 (a): the executor's settled run map naming this
    # candidate's own final-campaign r31 (owner stock prepare-removal) as the no-DLL source.
    [string]$OwnerStockCleanupRunMapPath,
    # F12 upgrade/rollback rehearsal: a step of the request-free normal-player control
    # (planning/CHUNK7-7E-QUALIFICATION-MATRIX.md, X5). u2/u3 name the passed u1 run.
    [ValidateSet('u1-previous-install','u2-upgrade','u3-rollback')][string]$UpgradeRehearsalStep,
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9._-]{0,119}$')][string]$UpgradeCarrySourceRunId,
    # Shared by the three steps of one rehearsal; u2 and u3 require a passed u1 of the same id.
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$')][string]$UpgradeRehearsalId,
    [ValidateSet('mounted-charge-tb-committed-manual','integrated-tb-feat-charge-manual','mounted-combat-feat-tb-debt-manual','mounted-shield-tb-manual','multi-exploration-manual','riding-dog-exploration-manual','companion-names-tack-manual','rider-fall-integration-manual','paladin-bond-exploration-manual','multi-exploration-quick','multi-exploration-auto','multi-rt-debt-manual','multi-tb-debt-manual','zero-mounted-tb-retained-manual','legacy-mounted-pending-tb-manual','pending-schema3-control-manual','multi-area-autosave','legacy-schema1-resave-manual','multi-exploration-three-loads-manual','multi-exploration-three-area-transfers-manual','multi-exploration-capital-arrival-manual','multi-exploration-capital-arrival-cold-manual','multi-nonselected-mount-unsettled-manual','multi-owned-worker-cancel-manual','owned-schema1-manual','owned-schema1-resave-manual','owned-schema1-current-manual','owned-schema2-pending-current-manual','multi-malformed-refusal-manual','multi-future-refusal-manual','owner-seed-manticore-fixture-manual','owner-seed-tomb-door-fixture-manual','owner-seed-thorn-river-door-fixture-manual','manticore-fixture-cold-manual','multi-exploration-rotation-quick','multi-exploration-overwrite-manual','partial-movement','rider-spent','between-partner-orders','exhausted','explicit-end','combat-mount-tb','casting-items','step','conversion','round-effect','reaction','condition','condition-preparing','suspended','manual','quick','auto','manual-renamed','alternating','queued','unmounted-spent','mounted-spent','unmounted-attack','mounted-attack','unmounted-projectile','mounted-projectile','unmounted-approach','mounted-approach','unmounted-casting','mounted-casting','mounted-casting-items','combat-mount-rt','combat-dismount-rt','mounted-charge-pending','mounted-charge-settled','mounted-charge-cancelled','mounted-charge-failed','mounted-charge-drained','legacy','schema1','future','malformed','profile','campaign','missing-rider','missing-mount','mismatched-profile','policy','combat-missing','combat-ai','timeout','cancel-wait','locked-replace','serialization-cancel','serialization-cancel-output','disable-reenable','campaign-b','prepare-removal','disable-during-load','mounted-charge-area','mounted-charge-session','mounted-charge-disable','mounted-charge-removal','absent-kmc','removal-no-dll','mounted-charge-removal-no-dll','rider-death','mount-death','rider-size-change','area-reload','area-cross-entry','area-cross-exit','area-cross-entry-auto','area-cross-exit-auto','area-dungeon-entry','area-dungeon-entry-auto','failed-area-load','foreign-header-campaign','combat-mount-routes','combat-mount-unsettled-save','combat-mount-area-reload','pending-mount-area')][string]$PersistenceCase,
    [ValidatePattern('^[0-9a-f]{32}$')][string]$PersistenceAreaEnterPoint,
    [ValidatePattern('^[0-9a-f]{32}$')][string]$PersistenceAreaTargetArea,
    [ValidatePattern('^[0-9a-f]{32}$')][string[]]$PersistenceReplayAreaEnterPoints,
    [ValidatePattern('^[0-9a-f]{32}$')][string[]]$PersistenceReplayAreaAreas,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$CavalierDisplayPlanSha256,
    # Bear and Boar cold run (scripts/runtime/BearBoarCold.ps1): the game seconds to let pass after the load, and the outcome its reader expects.
    [ValidateRange(0,120)][int]$BearBoarColdWaitSeconds=0,
    [ValidateSet('restored','on-foot')][string]$BearBoarColdExpect='restored',
    # carry: one area change of the restored pair; expire: the same, with the mount's timed growth forced to run out on the way.
    [ValidateSet('none','carry','expire','lapse')][string]$BearBoarColdTransfer='none',
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedPackageSha256,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedPackageManifestSha256,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedDllSha256,
    [ValidatePattern('^[A-Za-z0-9._/-]{1,200}$')][string]$ExpectedBranch,
    [ValidatePattern('^[0-9a-f]{40}$')][string]$ExpectedCommit,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedCurrentQualificationSha256,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedSupersededWorkingSha256,
    [string]$PriorSaveTransactionStatePath,
    [ValidatePattern('^[A-Za-z0-9._-]{1,120}$')][string]$ExpectedPriorSaveTransactionRunId,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedPriorSaveTransactionStateSha256,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedPriorSaveMetadataDigest,
    [string]$ProtectedSaveContinuityAuthorityPath,
    [ValidatePattern('^[A-Za-z0-9._-]{1,120}$')][string]$ExpectedProtectedSaveContinuityEpochId,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedProtectedSaveContinuityAuthoritySha256,
    [string]$ExpectedProtectedAutoSaveName,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedProtectedAutoSaveSha256,
    [string]$ExpectedProtectedQuickSaveName,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedProtectedQuickSaveSha256,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedProtectedSavePinSetSha256,
    [string]$QualificationSuiteSnapshotPath,
    [ValidatePattern('^[A-Za-z0-9._-]{1,120}$')][string]$ExpectedQualificationSuiteId,
    [ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedQualificationSuiteSnapshotSha256,
    [switch]$BootstrapOfflineCloudEvidence,
    [string]$SteamPath='C:\Program Files (x86)\Steam\steam.exe'
)

$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
# Keep WhatIf for the one guarded ShouldProcess boundary. Selection intake is
# read-only, but PowerShell otherwise forwards WhatIf to Get-Item/Get-FileHash
# before the boundary and prevents those reads from returning their contracts.
$requestedWhatIf=[bool]$WhatIfPreference
$WhatIfPreference=$false
if($PSBoundParameters.ContainsKey('ObserveWorkingDeserialization') -and
    (-not$ObserveWorkingDeserialization -or $Scenario -cne 'export-mounted-contracts' -or -not$BaseGameOnly -or -not$SaveAccessAllowed)) {
    throw 'Working deserialization observation requires its exact true opt-in, export-mounted-contracts, qualified save access and explicit base-only staging.'
}
if($F11NativeAllocationProbe -and ($Scenario -cne 'chunk7-owned-two-pair-campaign' -or
    -not$BaseGameOnly -or -not$SaveAccessAllowed -or [string]::IsNullOrWhiteSpace($OwnedPairsSelectionPath))) {
    throw 'F11 native allocation observation requires the inherited two-pair exploration, an explicit owned selection, qualified save access and base-only staging.'
}
. (Join-Path $PSScriptRoot 'RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'PersistenceProfileProtection.ps1')
$isCavalierDisplay = $Scenario -cin @('cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent','cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','cavalier-isolated-paw','cavalier-isolated-paladin')
$plannedCavalierScenario = Get-KmcCavalierPlannedScenario $RunId
# Sprint 08B: the runs with the public offer (CavalierPublic.ps1), and the start without the mod that follows the removal run.
$isCavalierPublic=Test-KmcPublicScenario $Scenario
$isCavalierMinimal=Test-KmcCavalierMinimalCreate $Scenario $RunId ([bool]$BaseGameOnly)
$isCavalierMinimalOwn=Test-KmcOwnProfile $Scenario $RunId ([bool]$BaseGameOnly) ($PSBoundParameters.ContainsKey('RetainedDependencySelectionPath'))
$isCavalierAbsent=$Scenario-ceq'cavalier-removal-absent'
$cavalierPublicLoads=$isCavalierPublic-and-not(Test-KmcPublicScenario $Scenario 'Create')
$isCavalierDisplay=$isCavalierDisplay-or$isCavalierPublic
if($isCavalierPublic-and(-not$CavalierDisplayPlanSha256-or$plannedCavalierScenario-cne$Scenario)){throw 'A public Cavalier run needs its declared run id and display plan.'}
if (($CavalierDisplayPlanSha256 -or $plannedCavalierScenario -or $Scenario -cin @('cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent','cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold')) -and
    (-not $plannedCavalierScenario -or $Scenario -cne $plannedCavalierScenario -or -not $CavalierDisplayPlanSha256)) {
    throw 'Cavalier display plan requires its declared run, scenario and candidate checksum.'
}
. (Join-Path $PSScriptRoot 'PersistenceProfileAreasIsolation.ps1')
. (Join-Path $PSScriptRoot 'PersistenceSaveFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7PersistenceSaveFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7OrdinaryAcquisitionFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7OrdinaryFieldFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7BootstrapInventoryFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7AssistedColdInventoryFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7ManualSeedFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7ManualDerivedFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7CumulativeAcquisitionFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7AcquiredManualFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7AssistedFixtureFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7AssistedPreparationInput.ps1')
. (Join-Path $PSScriptRoot 'Chunk7OwnedPairsFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7OwnedSchema1Fixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7LoadRefusalFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7SmallCalibrationFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7SmallFixtureFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7StockMammothFixtureFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7OwnerStockRemovalFixtures.ps1')
. (Join-Path $PSScriptRoot 'Chunk7SmallFixtureColdSource.ps1')
. (Join-Path $PSScriptRoot 'Chunk7ProgressionFixtures.ps1')
# Stale level-up autosave families are refused here, before any selection intake, lock,
# transaction, Mods swap or launch (docs/CHUNK7-STALE-LEVELUP-AUTOSAVE-FAMILIES.md).
Assert-KmcChunk7FamilyReady $Scenario $null
# Retired persistence cases are refused at the same point (docs/CHUNK7-RETIRED-SCHEMA3-CONTROL-2026-10-23.md).
Assert-KmcChunk7PersistenceCaseSelected $PersistenceCase
# The F12 upgrade rehearsal (7E X5) is admitted only as a step of the normal-player control,
# and refused here, before any selection intake, approval, lock, transaction or launch.
if(-not[string]::IsNullOrEmpty($UpgradeRehearsalStep)-or-not[string]::IsNullOrEmpty($UpgradeCarrySourceRunId)-or-not[string]::IsNullOrEmpty($UpgradeRehearsalId)){
    if(-not(Test-KmcChunk7NormalPlayerScenario $Scenario)){throw 'The F12 upgrade rehearsal is a step of the request-free normal-player control only.'}
    if([string]::IsNullOrEmpty($UpgradeRehearsalStep)-or(($UpgradeRehearsalStep-ceq'u1-previous-install')-ne[string]::IsNullOrEmpty($UpgradeCarrySourceRunId))){
        throw 'The first install takes no carry source; the upgrade and rollback steps require the passed first-install run.'
    }
    if([string]::IsNullOrEmpty($UpgradeRehearsalId)){throw 'Every upgrade rehearsal step names its shared rehearsal id.'}
}
if(Test-KmcChunk7NativeBootstrapScenario $Scenario){
    if(-not$BaseGameOnly-or-not$PSBoundParameters.ContainsKey('NativeBootstrapCase')-or$NativeBootstrapCase-cne'authored-main-campaign'){
        throw 'Native main bootstrap requires explicit authored-main-campaign selection and base-only staging.'
    }
    foreach($name in @('PersistenceSourceRunId','ExpectedPersistenceSourceSha256','PersistenceCase','PersistenceAreaEnterPoint','PersistenceAreaTargetArea','PersistenceReplayAreaEnterPoints','PersistenceReplayAreaAreas')){
        if($PSBoundParameters.ContainsKey($name)){throw 'Native bootstrap cannot select a saved-game load, persistence case or area route.'}
    }
}elseif($PSBoundParameters.ContainsKey('NativeBootstrapCase')){throw 'Native bootstrap selection is forbidden under another scenario.'}
. (Join-Path $PSScriptRoot 'PersistenceValidationFixtures.ps1')
$assistedFixtureInput=$null
if(Test-KmcChunk7AssistedFixtureScenario $Scenario){
    if(-not$BaseGameOnly-or[string]::IsNullOrEmpty($AssistedFixtureSelectionPath)){throw 'Assisted setup requires explicit base-only staging and the exact owner-authorized closed selection.'}
    foreach($name in @('NativeBootstrapCase','PersistenceSourceRunId','ExpectedPersistenceSourceSha256','ExpectedPersistenceAlternateSha256','PersistenceForeignSourceRunId','PersistenceCase','PersistenceAreaEnterPoint','PersistenceAreaTargetArea','PersistenceReplayAreaEnterPoints','PersistenceReplayAreaAreas')){
        if($PSBoundParameters.ContainsKey($name)){throw 'Assisted setup permits only its authored new campaign, initial native Auto and final native Manual.'}
    }
    $assistedFixtureInput=Read-KmcChunk7AssistedPreparationSelectionFile $AssistedFixtureSelectionPath $(if($RunId){$RunId}else{'unassigned-assisted-fixture'})
}elseif($PSBoundParameters.ContainsKey('AssistedFixtureSelectionPath')){throw 'Assisted fixture selection is forbidden under another scenario.'}
$ownedPairsInput=$null;$ownedPairsSource=$null
if(Test-KmcChunk7OwnedPairsScenario $Scenario){
    if(-not$BaseGameOnly-or[string]::IsNullOrEmpty($OwnedPairsSelectionPath)){throw 'Inherited two-pair campaign requires explicit base-only staging and a qualified two-owner native Manual selection.'}
    foreach($name in @('PersistenceSourceRunId','ExpectedPersistenceSourceSha256','ExpectedPersistenceAlternateSha256','PersistenceForeignSourceRunId')){
        if($PSBoundParameters.ContainsKey($name)){throw 'Inherited pairs select only their closed source and checkpoint cases.'}
    }
    if(($PSBoundParameters.ContainsKey('PersistenceAreaEnterPoint')-or$PSBoundParameters.ContainsKey('PersistenceAreaTargetArea'))-and$PersistenceCase-cne'multi-area-autosave'-and-not(Test-KmcChunk7CapitalArrivalCase $PersistenceCase)){throw 'Only the exact owned area autosave or the scoped capital arrival may carry its original/destination pins.'}
    if(($PSBoundParameters.ContainsKey('PersistenceReplayAreaEnterPoints')-or$PSBoundParameters.ContainsKey('PersistenceReplayAreaAreas'))-and$PersistenceCase-cne'multi-exploration-three-area-transfers-manual'){throw 'Only the exact owned repeated-area cold case may carry route pins.'}
    $ownedPairsInput=Read-KmcChunk7OwnedPairsSelectionFile $OwnedPairsSelectionPath $(if($RunId){$RunId}else{'unassigned-owned-pairs'}) $PersistenceCase
}elseif($PSBoundParameters.ContainsKey('OwnedPairsSelectionPath')){throw 'Inherited pair selection is forbidden under another scenario.'}
$smallFixtureInput=$null;$smallFixtureSource=$null
Assert-KmcChunk7SmallFixtureLaunchArguments $PSBoundParameters $Scenario ([bool]$BaseGameOnly) $TimeoutSeconds $SmallFixtureSelectionPath
if(Test-KmcChunk7SmallFixtureScenario $Scenario){
    $smallFixtureInput=Read-KmcChunk7SmallFixtureSelectionFile $SmallFixtureSelectionPath $(if($RunId){$RunId}else{'unassigned-f09-fixture'})
}
$stockMammothFixtureInput=$null;$stockMammothFixtureSource=$null
Assert-KmcChunk7StockMammothFixtureLaunchArguments $PSBoundParameters $Scenario ([bool]$BaseGameOnly) $TimeoutSeconds $StockMammothFixtureSelectionPath
if(Test-KmcChunk7StockMammothFixtureScenario $Scenario){
    $stockMammothFixtureInput=Read-KmcChunk7StockMammothFixtureSelectionFile $StockMammothFixtureSelectionPath $(if($RunId){$RunId}else{'unassigned-stock-mammoth-fixture'})
}
if($PSBoundParameters.ContainsKey('OwnerStockRemoval')){
    $ownerProducer=$Scenario-ceq'persistence-p07-save'-and$PersistenceCase-ceq'prepare-removal'-and$BaseGameOnly-and
        -not$PSBoundParameters.ContainsKey('PersistenceSourceRunId')-and-not$PSBoundParameters.ContainsKey('ExpectedPersistenceSourceSha256')-and
        -not$PSBoundParameters.ContainsKey('ObserverPackagePath')
    # The no-DLL consumer reads batch65's cleanup Manual (history) or, under run plan gate G7 (a), the same
    # candidate's settled final-campaign r31 named by the executor's run map (source gate re-proves every pin).
    $ownerColdBatch65=$PersistenceSourceRunId-ceq'20261020-c7b-world81-b65s1-owner-stock-removal'-and
        $ExpectedPersistenceSourceSha256-ceq'2c46c2700f117b3f0d50f688d2c89bd879de79d4b0b40eaf3b2502c1015bdfc2'-and
        -not$PSBoundParameters.ContainsKey('OwnerStockCleanupRunMapPath')
    $ownerColdFinal=(Test-KmcOwnerStockFinalCleanupRunId $PersistenceSourceRunId)-and
        $PSBoundParameters.ContainsKey('ExpectedPersistenceSourceSha256')-and-not[string]::IsNullOrEmpty($OwnerStockCleanupRunMapPath)
    $ownerCold=$Scenario-ceq'persistence-p07-load'-and$PersistenceCase-ceq'removal-no-dll'-and-not$BaseGameOnly-and
        ($ownerColdBatch65-or$ownerColdFinal)-and-not[string]::IsNullOrEmpty($ObserverPackagePath)
    if(-not$OwnerStockRemoval-or-not($ownerProducer-or$ownerCold)-or$PSBoundParameters.ContainsKey('ObserveWorkingDeserialization')-or
        ($ownerProducer-and$PSBoundParameters.ContainsKey('OwnerStockCleanupRunMapPath'))){
        throw 'Owner stock removal selects only the closed batch64 P07 producer or its no-DLL cleanup consumer of the exact batch65 Manual or a same-candidate final-campaign r31 named by its settled run map.'
    }
}elseif($PSBoundParameters.ContainsKey('OwnerStockCleanupRunMapPath')){throw 'The owner stock cleanup run map is admitted only for the owner stock no-DLL consumer.'}
$acquiredManualInput=$null;$acquiredManualSource=$null
if(Test-KmcChunk7AcquiredManualScenario $Scenario){
    if(-not$BaseGameOnly-or[string]::IsNullOrEmpty($AcquiredManualSelectionPath)){throw 'Acquired Manual acquisition requires explicit base-only staging and exact successful Manual lineage plus observed readiness pins.'}
    foreach($name in @('PersistenceSourceRunId','ExpectedPersistenceSourceSha256','ExpectedPersistenceAlternateSha256','PersistenceForeignSourceRunId','PersistenceCase','PersistenceAreaEnterPoint','PersistenceAreaTargetArea','PersistenceReplayAreaEnterPoints','PersistenceReplayAreaAreas')){
        if($PSBoundParameters.ContainsKey($name)){throw 'Acquired Manual acquisition selects only its closed one-load one-terminal-write source file.'}
    }
    $acquiredManualInput=Read-KmcChunk7AcquiredManualSelectionFile $AcquiredManualSelectionPath $(if($RunId){$RunId}else{'unassigned-manual-derived'})
}elseif($PSBoundParameters.ContainsKey('AcquiredManualSelectionPath')){throw 'Acquired Manual selection is forbidden under another scenario.'}
$manualDerivedInput=$null;$manualDerivedSource=$null
if(Test-KmcChunk7ManualDerivedScenario $Scenario){
    if(-not$BaseGameOnly-or[string]::IsNullOrEmpty($ManualDerivedSelectionPath)){throw 'Manual-derived acquisition requires explicit base-only staging and exact successful Manual lineage plus observed readiness pins.'}
    foreach($name in @('PersistenceSourceRunId','ExpectedPersistenceSourceSha256','ExpectedPersistenceAlternateSha256','PersistenceForeignSourceRunId','PersistenceCase','PersistenceAreaEnterPoint','PersistenceAreaTargetArea','PersistenceReplayAreaEnterPoints','PersistenceReplayAreaAreas')){
        if($PSBoundParameters.ContainsKey($name)){throw 'Manual-derived acquisition selects only its closed one-load one-terminal-write source file.'}
    }
    $manualDerivedInput=Read-KmcChunk7ManualDerivedSelectionFile $ManualDerivedSelectionPath $(if($RunId){$RunId}else{'unassigned-manual-derived'})
}elseif($PSBoundParameters.ContainsKey('ManualDerivedSelectionPath')){throw 'Manual-derived selection is forbidden under another scenario.'}
$cumulativeAcquisitionInput=$null;$cumulativeAcquisitionSource=$null
if(Test-KmcChunk7CumulativeScenario $Scenario){
    if(-not$BaseGameOnly-or[string]::IsNullOrEmpty($CumulativeAcquisitionSelectionPath)){throw 'Manual-derived acquisition requires explicit base-only staging and exact successful Manual lineage plus observed readiness pins.'}
    foreach($name in @('PersistenceSourceRunId','ExpectedPersistenceSourceSha256','ExpectedPersistenceAlternateSha256','PersistenceForeignSourceRunId','PersistenceCase','PersistenceAreaEnterPoint','PersistenceAreaTargetArea','PersistenceReplayAreaEnterPoints','PersistenceReplayAreaAreas')){
        if($PSBoundParameters.ContainsKey($name)){throw 'Manual-derived acquisition selects only its closed one-load one-terminal-write source file.'}
    }
    $cumulativeAcquisitionInput=Read-KmcChunk7CumulativeSelectionFile $CumulativeAcquisitionSelectionPath $(if($RunId){$RunId}else{'unassigned-cumulative'})
    Assert-KmcChunk7FamilyReady $Scenario $(if(Test-KmcAssistedCumulativeMode $cumulativeAcquisitionInput.selection){'assisted-manual'}elseif(Test-KmcOwnerSeedCumulativeMode $cumulativeAcquisitionInput.selection){'owner-seed-manual'}else{'legacy-manual'})
}elseif($PSBoundParameters.ContainsKey('CumulativeAcquisitionSelectionPath')){throw 'Manual-derived selection is forbidden under another scenario.'}
$manualSeedInput=$null;$manualSeedSource=$null
if(Test-KmcChunk7ManualSeedScenario $Scenario){
    if(-not$BaseGameOnly-or[string]::IsNullOrEmpty($ManualSeedSelectionPath)){throw 'Manual seed requires explicit base-only staging and exact completed bootstrap plus cold-inventory source pins.'}
    foreach($name in @('PersistenceSourceRunId','ExpectedPersistenceSourceSha256','ExpectedPersistenceAlternateSha256','PersistenceForeignSourceRunId','PersistenceCase','PersistenceAreaEnterPoint','PersistenceAreaTargetArea','PersistenceReplayAreaEnterPoints','PersistenceReplayAreaAreas')){
        if($PSBoundParameters.ContainsKey($name)){throw 'Manual seed selects only its closed one-load one-write source file.'}
    }
    $manualSeedInput=Read-KmcChunk7ManualSeedSelectionFile $ManualSeedSelectionPath $(if($RunId){$RunId}else{'unassigned-manual-seed'})
}elseif($PSBoundParameters.ContainsKey('ManualSeedSelectionPath')){throw 'Manual seed selection is forbidden under another scenario.'}
$assistedColdInput=$null;$assistedColdSource=$null
if(Test-KmcChunk7AssistedColdInventoryScenario $Scenario){
    if(-not$BaseGameOnly-or[string]::IsNullOrEmpty($AssistedColdInventorySelectionPath)){throw 'Assisted cold inventory requires base-only staging and exact completed assisted final Manual source pins.'}
    foreach($name in @('PersistenceSourceRunId','ExpectedPersistenceSourceSha256','ExpectedPersistenceAlternateSha256','PersistenceForeignSourceRunId','PersistenceCase','PersistenceAreaEnterPoint','PersistenceAreaTargetArea','PersistenceReplayAreaEnterPoints','PersistenceReplayAreaAreas')){
        if($PSBoundParameters.ContainsKey($name)){throw 'Assisted cold inventory selects only its closed one-load zero-write Manual source file.'}
    }
    $assistedColdInput=Read-KmcChunk7AssistedColdInventorySelectionFile $AssistedColdInventorySelectionPath $(if($RunId){$RunId}else{'unassigned-assisted-cold'})
}elseif($PSBoundParameters.ContainsKey('AssistedColdInventorySelectionPath')){throw 'Assisted cold selection is forbidden under another scenario.'}
$bootstrapInventoryInput=$null;$bootstrapInventorySource=$null
if(Test-KmcChunk7BootstrapInventoryScenario $Scenario){
    if(-not$BaseGameOnly-or[string]::IsNullOrEmpty($BootstrapInventorySelectionPath)){throw 'Bootstrap cold inventory requires explicit base-only staging and exact completed bootstrap source pins.'}
    foreach($name in @('PersistenceSourceRunId','ExpectedPersistenceSourceSha256','ExpectedPersistenceAlternateSha256','PersistenceForeignSourceRunId','PersistenceCase','PersistenceAreaEnterPoint','PersistenceAreaTargetArea','PersistenceReplayAreaEnterPoints','PersistenceReplayAreaAreas')){
        if($PSBoundParameters.ContainsKey($name)){throw 'Bootstrap cold inventory selects only its closed one-load source file.'}
    }
    $bootstrapInventoryInput=Read-KmcChunk7BootstrapInventorySelectionFile $BootstrapInventorySelectionPath $(if($RunId){$RunId}else{'unassigned-cold-inventory'})
}elseif($PSBoundParameters.ContainsKey('BootstrapInventorySelectionPath')){throw 'Bootstrap inventory selection is forbidden under another scenario.'}
$smallSelectionInput=$null;$smallSource=$null
if(Test-KmcChunk7SmallScenario $Scenario){
    if(-not$BaseGameOnly-or[string]::IsNullOrEmpty($SmallCalibrationSelectionPath)){throw 'Small calibration requires explicit base-only staging and exact compiled declaration/source pins.'}
    if($PSBoundParameters.ContainsKey('PersistenceSourceRunId')-or$PSBoundParameters.ContainsKey('ExpectedPersistenceSourceSha256')){throw 'Small calibration source is selected only by its closed selection file.'}
    $smallSelectionInput=Read-KmcChunk7SmallSelectionFile $SmallCalibrationSelectionPath $(if($RunId){$RunId}else{'unassigned-small-run'})
}elseif($PSBoundParameters.ContainsKey('SmallCalibrationSelectionPath')){throw 'Small calibration selection is forbidden under another scenario.'}
$progressionSelectionInput=$null;$progressionSource=$null
if(Test-KmcChunk7ProgressionScenario $Scenario){
    if(-not$BaseGameOnly-or[string]::IsNullOrEmpty($ProgressionSelectionPath)){throw 'Native progression requires exact source/inventory pins and explicit base-only staging.'}
    if($PSBoundParameters.ContainsKey('PersistenceSourceRunId')-or$PSBoundParameters.ContainsKey('ExpectedPersistenceSourceSha256')){throw 'Progression source is selected only through its closed selection file.'}
    $progressionSelectionInput=Read-KmcChunk7ProgressionSelectionFile $ProgressionSelectionPath $(if($RunId){$RunId}else{'unassigned-progression-run'})
    # Progression readiness depends on the selected case; still before any lock or launch.
    Assert-KmcChunk7FamilyReady $Scenario ([string]$progressionSelectionInput.selection.case)
}elseif($PSBoundParameters.ContainsKey('ProgressionSelectionPath')){throw 'Progression selection is forbidden under another scenario.'}
$fieldSelectionInput=$null;$fieldSource=$null
if(Test-KmcChunk7FieldScenario $Scenario){
    if(-not$BaseGameOnly-or[string]::IsNullOrEmpty($OrdinaryFieldSelectionPath)){throw 'Field admission requires explicit base-only staging and exact paid acquisition source pins.'}
    if($PSBoundParameters.ContainsKey('PersistenceSourceRunId')-or$PSBoundParameters.ContainsKey('ExpectedPersistenceSourceSha256')){throw 'Field source is selected only by its closed selection file.'}
    $fieldSelectionInput=Read-KmcChunk7FieldSelectionFile $OrdinaryFieldSelectionPath $(if($RunId){$RunId}else{'unassigned-field-run'})
}elseif($PSBoundParameters.ContainsKey('OrdinaryFieldSelectionPath')){throw 'Field selection is forbidden under another scenario.'}
$ordinarySelectionInput=$null;$ordinaryInventorySource=$null
if(Test-KmcChunk7OrdinaryScenario $Scenario){
    if(-not$BaseGameOnly-or[string]::IsNullOrEmpty($OrdinarySelectionPath)){throw 'Ordinary acquisition requires explicit base-only isolation and a caller-pinned native inventory selection file.'}
    if(-not$PSBoundParameters.ContainsKey('TimeoutSeconds')){$TimeoutSeconds=900}
    elseif($TimeoutSeconds-ne900){throw 'Ordinary acquisition requires its declared 900-second outer native choice/worker/cleanup budget.'}
    $ordinarySelectionInput=Read-KmcChunk7OrdinarySelectionFile $OrdinarySelectionPath $(if($RunId){$RunId}else{'unassigned-run'})
}elseif($PSBoundParameters.ContainsKey('OrdinarySelectionPath')){throw 'Ordinary selection cannot be supplied to another native scenario.'}
if($PSBoundParameters.ContainsKey('PersistenceCase') -and $Scenario -cnotin @('chunk7-owned-two-pair-campaign','chunk7-persistence-save','chunk7-persistence-load','persistence-p07-save','persistence-p07-load','persistence-p02-save','persistence-p02-load','persistence-p03-save','persistence-p03-load','persistence-p04-save','persistence-p04-load','persistence-p05-save','persistence-p05-load','persistence-p06-load')) { throw 'PersistenceCase is restricted to the exact combat scenarios.' }
if(((Test-KmcChunk7CombatScenario $Scenario)-or(Test-KmcChunk7RealtimeScenario $Scenario)-or(Test-KmcChunk7NativeLifeScenario $Scenario))-and-not$BaseGameOnly){throw 'Chunk 7 combat requires explicit base-only staging.'}
if((Test-KmcChunk7OwnedPairsScenario $Scenario)-or(Test-KmcChunk7PersistenceScenario $Scenario)-or(Test-KmcChunk7CombatScenario $Scenario)-or(Test-KmcChunk7RealtimeScenario $Scenario)-or(Test-KmcChunk7NativeLifeScenario $Scenario)){
    if(-not$PSBoundParameters.ContainsKey('TimeoutSeconds')){$TimeoutSeconds=600}
    elseif($TimeoutSeconds-lt600){throw 'Selected Chunk 7 native scenarios require the declared 600-second outer worker/cleanup budget.'}
}
# Mounted Shield gameplay rows (supplemental review PN7-F7): a 480-second scenario and 640-second host deadline, plus startup,
# drain and restoration, so the outer budget is declared, never the generic 360-second default.
if($Scenario-cin@('sprint6-shield-rt','sprint6-shield-tb')){
    # Controller review R1-F1: only base-only staging takes the profile snapshot (Params.xml, PlayerPrefs, profile caches)
    # and enters the selected Areas isolation, so every other configuration is refused here, before any admission or mutation.
    if(-not$BaseGameOnly){throw 'Mounted Shield gameplay rows require explicit base-only staging, which takes the profile snapshot and enters Areas isolation.'}
    if(-not$PSBoundParameters.ContainsKey('TimeoutSeconds')){$TimeoutSeconds=900}
    elseif($TimeoutSeconds-lt900){throw 'Mounted Shield gameplay rows require the declared 900-second outer host/drain/restoration budget.'}
}
# The owner-seed kinds (exploration and the owner-seed-derived Manual producer) add their bounded
# native SETUP phase (ordinary level-ups) before the measured steps.
if((Test-KmcChunk7OwnedPairsScenario $Scenario)-and((Test-KmcChunk7OwnedPairsOwnerSeed ([pscustomobject]@{ownedPairs=$ownedPairsInput.selection}))-or(Test-KmcChunk7OwnedPairsSeedManual ([pscustomobject]@{ownedPairs=$ownedPairsInput.selection}))-or(Test-KmcChunk7OwnedPairsSmallThirdHorse ([pscustomobject]@{ownedPairs=$ownedPairsInput.selection}))-or(Test-KmcChunk7OwnedPairsSmallThirdHorseSave ([pscustomobject]@{ownedPairs=$ownedPairsInput.selection}))-or(Test-KmcChunk7OwnedPairsFourthHorse ([pscustomobject]@{ownedPairs=$ownedPairsInput.selection})))){
    if(-not$PSBoundParameters.ContainsKey('TimeoutSeconds')){$TimeoutSeconds=900}
    elseif($TimeoutSeconds-ne900){throw 'Selected ordinary native setup requires its declared 900-second outer setup/worker/cleanup budget.'}
}
if(Test-KmcChunk7RepeatedWorldCase $PersistenceCase){
    if($Scenario-cne'chunk7-persistence-load'-and-not((Test-KmcChunk7OwnedPairsScenario $Scenario)-and$ownedPairsInput.selection.case-cin@('persistence-load','owner-seed-persistence-load'))){throw 'Repeated world cases are cold-load only.'}
    if(-not$PSBoundParameters.ContainsKey('TimeoutSeconds')){$TimeoutSeconds=900}
    elseif($TimeoutSeconds-ne900){throw 'Repeated worlds require exactly the declared 900-second outer admission/cleanup budget.'}
}
if($PersistenceCase-ceq'multi-exploration-three-area-transfers-manual'){
    if(@($PersistenceReplayAreaEnterPoints).Count-ne3-or@($PersistenceReplayAreaAreas).Count-ne3){throw 'Repeated area transfer requires exactly three caller-pinned enter points and destination areas.'}
    Assert-KmcChunk7RouteAvoidsKnownCapitals $PersistenceReplayAreaEnterPoints $PersistenceReplayAreaAreas
}elseif($PSBoundParameters.ContainsKey('PersistenceReplayAreaEnterPoints')-or$PSBoundParameters.ContainsKey('PersistenceReplayAreaAreas')){throw 'Only the repeated-area case accepts native route pins.'}
# Matrix rows 58-59: the one scoped capital admission. Only the owned cold persistence-load selection may
# name it, and row 58 must pin exactly the reviewed capital entry and area; every other case still refuses capitals.
if(Test-KmcChunk7CapitalCase $PersistenceCase){
    if(-not(Test-KmcChunk7OwnedPairsScenario $Scenario)-or$ownedPairsInput.selection.case-cne'persistence-load'){throw 'Capital arrival belongs only to the owned cold persistence-load selection.'}
    if(Test-KmcChunk7CapitalArrivalCase $PersistenceCase){Assert-KmcChunk7CapitalArrivalRoute $PersistenceAreaEnterPoint $PersistenceAreaTargetArea}
}
if($PersistenceCase-ceq'legacy-schema1-resave-manual'-and$Scenario-cne'chunk7-persistence-load'){throw 'Schema-1 native resave is load-only.'}
if((Test-KmcOwnedSchema1Case $PersistenceCase)-and$Scenario-cne'chunk7-owned-two-pair-campaign'){throw 'Owned schema-1 cases belong only to the closed inherited family.'}
if($PersistenceCase-cin@('owner-seed-manticore-fixture-manual','owner-seed-tomb-door-fixture-manual','owner-seed-thorn-river-door-fixture-manual')-and$Scenario-cne'chunk7-owned-two-pair-campaign'){throw 'Area fixture preparation belongs only to its source-only inherited checkpoint.'}
if((Test-KmcChunk7OwnerSeedCurrentCheckpoint $PersistenceCase)-and$Scenario-cne'chunk7-owned-two-pair-campaign'){throw 'Current-format migration consumers belong only to the owner-seed checkpoint family.'}
if(Test-KmcChunk7PersistenceScenario $Scenario){
    if(-not$BaseGameOnly-or$PersistenceCase-cnotin(Get-KmcChunk7PersistenceCases)){throw 'Chunk 7 persistence requires explicit base-only staging and one declared native case.'}
    if($Scenario-ceq'chunk7-persistence-load'-and([string]::IsNullOrEmpty($PersistenceSourceRunId)-or[string]::IsNullOrEmpty($ExpectedPersistenceSourceSha256))){throw 'Chunk 7 cold load requires its exact completed source run and archive hash.'}
}elseif($PersistenceCase-cin(Get-KmcChunk7PersistenceCases)-and-not(Test-KmcChunk7OwnedPairsScenario $Scenario)){throw 'Chunk 7 persistence cases cannot run under a historical scenario.'}
if($Scenario -cin @('persistence-p05-save','persistence-p05-load')){
    $slotCases=if($Scenario-ceq'persistence-p05-load'){@('manual','quick','auto','manual-renamed','alternating','queued')}else{@('manual','quick','auto','alternating','queued')}
    if($PersistenceCase-cnotin $slotCases){throw 'P05 requires its exact native slot category.'}
}elseif($PersistenceCase-cin @('manual','quick','auto','manual-renamed','alternating','queued')){throw 'P05 slot category cannot run under another scenario.'}
if($Scenario -cin @('persistence-p04-save','persistence-p04-load')){
    if($PersistenceCase-cnotin @('unmounted-spent','mounted-spent','unmounted-attack','mounted-attack','unmounted-projectile','mounted-projectile','unmounted-approach','mounted-approach','unmounted-casting','mounted-casting','mounted-casting-items','combat-mount-rt','combat-dismount-rt','mounted-charge-pending','mounted-charge-settled','mounted-charge-cancelled','mounted-charge-failed','mounted-charge-drained','combat-mount-routes','combat-mount-unsettled-save','combat-mount-area-reload','pending-mount-area')){throw 'P04 requires its exact native RT checkpoint.'}
}elseif($PersistenceCase-cin @('unmounted-spent','mounted-spent','unmounted-attack','mounted-attack','unmounted-projectile','mounted-projectile','unmounted-approach','mounted-approach','unmounted-casting','mounted-casting','mounted-casting-items','combat-mount-rt','combat-dismount-rt','mounted-charge-pending','mounted-charge-settled','mounted-charge-cancelled','mounted-charge-failed','mounted-charge-drained','combat-mount-routes','combat-mount-unsettled-save','combat-mount-area-reload','pending-mount-area')){throw 'P04 checkpoint cannot run under another scenario.'}
if($Scenario -cin @('persistence-p03-save','persistence-p03-load')){
    if($PersistenceCase-cnotin @('step','conversion','round-effect','reaction','condition','condition-preparing','suspended')){throw 'P03 requires its exact step/conversion/round-effect checkpoint.'}
}elseif($PersistenceCase-cin @('step','conversion','round-effect','reaction','condition','condition-preparing','suspended')){throw 'P03 checkpoint cannot run under another scenario.'}
if($Scenario-ceq'persistence-p05-load'-and$PersistenceCase-ceq'alternating'){
    if([string]::IsNullOrEmpty($ExpectedPersistenceAlternateSha256)-or$ExpectedPersistenceAlternateSha256-ceq$ExpectedPersistenceSourceSha256){throw 'Alternating cold loads require two distinct exact archive hashes.'}
}elseif($Scenario-ceq'persistence-p06-load'-and$PersistenceCase-ceq'foreign-header-campaign'){
    if([string]::IsNullOrEmpty($ExpectedPersistenceAlternateSha256)-or$ExpectedPersistenceAlternateSha256-ceq$ExpectedPersistenceSourceSha256-or[string]::IsNullOrEmpty($PersistenceForeignSourceRunId)){throw 'A foreign-header validation load requires campaign B own archive from its completed campaign-b run.'}
}elseif($Finalize2Controls-and$Scenario-ceq'persistence-p05-load'-and$PersistenceCase-ceq'manual'){
    if([string]::IsNullOrEmpty($ExpectedPersistenceAlternateSha256)-or$ExpectedPersistenceAlternateSha256-ceq$ExpectedPersistenceSourceSha256){throw 'The F2 upgrade consumer requires the producer''s two distinct exact archive hashes.'}
}elseif(-not[string]::IsNullOrEmpty($ExpectedPersistenceAlternateSha256)){throw 'Only alternating P05 cold loads, the F2 upgrade consumer and the foreign-header P06 load may select a second archive.'}
if(-not[string]::IsNullOrEmpty($PersistenceForeignSourceRunId)-and-not($Scenario-ceq'persistence-p06-load'-and$PersistenceCase-ceq'foreign-header-campaign')){throw 'Only the foreign-header P06 load takes campaign B own archive.'}
if($Scenario -cin @('persistence-p07-save','persistence-p07-load')){
    if($PersistenceCase-cnotin @('timeout','cancel-wait','locked-replace','serialization-cancel','serialization-cancel-output','disable-reenable','campaign-b','prepare-removal','disable-during-load','mounted-charge-area','mounted-charge-session','mounted-charge-disable','mounted-charge-removal','absent-kmc','removal-no-dll','mounted-charge-removal-no-dll','rider-death','mount-death','rider-size-change','area-reload','area-cross-entry','area-cross-exit','area-cross-entry-auto','area-cross-exit-auto','area-dungeon-entry','area-dungeon-entry-auto')){throw 'P07 requires its exact owned recovery case.'}
    if($PersistenceCase-cin @('prepare-removal','disable-during-load','mounted-charge-area','mounted-charge-session','mounted-charge-disable','mounted-charge-removal')-and$Scenario-cne'persistence-p07-save'){throw 'A removal or disable-during-load case is save-only.'}
    if($PersistenceCase-ceq'absent-kmc'-and$Scenario-cne'persistence-p07-load'){throw 'The integration-absent case is cold-load only.'}
    if($PersistenceCase-cin @('removal-no-dll','mounted-charge-removal-no-dll')-and$Scenario-cne'persistence-p07-load'){throw 'The no-DLL removal case is cold-load only.'}
}elseif($PersistenceCase-cin @('timeout','cancel-wait','locked-replace','serialization-cancel','serialization-cancel-output','disable-reenable','campaign-b','prepare-removal','disable-during-load','mounted-charge-area','mounted-charge-session','mounted-charge-disable','mounted-charge-removal','absent-kmc','removal-no-dll','mounted-charge-removal-no-dll','rider-death','mount-death','rider-size-change','area-reload','area-cross-entry','area-cross-exit','area-cross-entry-auto','area-cross-exit-auto','area-dungeon-entry','area-dungeon-entry-auto')){throw 'Recovery faults require the exact P07 scenario.'}
if($PersistenceCase-ceq'multi-area-autosave'-or$PersistenceCase-cin @('area-cross-entry','area-cross-exit','area-cross-entry-auto','area-cross-exit-auto','area-dungeon-entry','area-dungeon-entry-auto')){
    if($PersistenceCase-cin @('area-cross-entry-auto','area-cross-exit-auto','area-dungeon-entry-auto')-and$Scenario-cne'persistence-p07-load'){throw 'A transition autosave case is cold-load only.'}
    if($PersistenceCase-ceq'area-dungeon-entry'-and$Scenario-cne'persistence-p07-save'){throw 'The dungeon entry is save-only.'}
    if([string]::IsNullOrEmpty($PersistenceAreaEnterPoint)-or[string]::IsNullOrEmpty($PersistenceAreaTargetArea)){
        throw 'A cross-area transfer requires its declared native enter point and destination area.'
    }
}elseif(Test-KmcChunk7CapitalArrivalCase $PersistenceCase){
    if([string]::IsNullOrEmpty($PersistenceAreaEnterPoint)-or[string]::IsNullOrEmpty($PersistenceAreaTargetArea)){throw 'Capital arrival requires its exact declared native enter point and destination area.'}
}elseif(-not[string]::IsNullOrEmpty($PersistenceAreaEnterPoint)-or-not[string]::IsNullOrEmpty($PersistenceAreaTargetArea)){
    throw 'Only an exact cross-area transfer may declare a native destination.'
}
if($Scenario-ceq'persistence-p06-load'){
    if($PersistenceCase-cnotin @('legacy','schema1','future','malformed','profile','campaign','missing-rider','missing-mount','mismatched-profile','policy','combat-missing','combat-ai','failed-area-load','foreign-header-campaign')){throw 'P06 requires its exact validation variant.'}
}elseif($PersistenceCase-cin @('legacy','schema1','future','malformed','profile','campaign','missing-rider','missing-mount','mismatched-profile','policy','combat-missing','combat-ai','failed-area-load','foreign-header-campaign')){throw 'Validation variants require the exact P06 scenario.'}
$isObserver=$isCavalierAbsent-or($Scenario-ceq'persistence-p07-load'-and$PersistenceCase-cin @('removal-no-dll','mounted-charge-removal-no-dll'))
if($isObserver-and[string]::IsNullOrWhiteSpace($ObserverPackagePath)){throw 'The no-DLL removal case requires the removal-observer package.'}
$isNormalPlayer=Test-KmcChunk7NormalPlayerScenario $Scenario
if(-not$isObserver-and-not$isNormalPlayer-and-not[string]::IsNullOrWhiteSpace($ObserverPackagePath)){throw 'Only the no-DLL removal case and the normal-player control take an observer package.'}
if($isNormalPlayer-and(-not$BaseGameOnly-or-not$SaveAccessAllowed-or[string]::IsNullOrWhiteSpace($ObserverPackagePath)-or-not[string]::IsNullOrEmpty($PersistenceCase)-or
    -not[string]::IsNullOrEmpty($OwnedPairsSelectionPath)-or$F11NativeAllocationProbe-or$ObserveWorkingDeserialization-or$TimeoutSeconds-ne$(if($Scenario-ceq'finalize-f1-finish'){1200}else{900}))){
    # 900 s outlasts the observer's own 600 s timeout plus boot and load, so a stalled
    # observer always writes its FAIL and quits before the runner deadline.
    throw 'The request-free normal-player control requires isolated base-game staging, save access, its observer package and a 900 s budget, and selects nothing else.'
}
$KmcFrozenProductContext=$null
$frozenParameters=@('FrozenSourceRoot','FrozenSourceFreezePath','ExpectedFrozenSourceFreezeSha256')
$boundFrozen=@($frozenParameters | Where-Object {$PSBoundParameters.ContainsKey($_)})
if($boundFrozen.Count -ne 0) {
    if($boundFrozen.Count -ne 3) { throw 'Frozen product execution requires the complete source and original-freeze pin set.' }
    $KmcFrozenProductContext=Get-KmcFrozenProductSource -RepositoryRoot (Get-KmcRepositoryRoot) -SourceRoot $FrozenSourceRoot -FreezePath $FrozenSourceFreezePath -ExpectedFreezeSha256 $ExpectedFrozenSourceFreezeSha256
}
$repoRoot=Get-KmcRepositoryRoot
$labRoot=Get-KmcLabRoot
$intake=Get-Content -Raw -LiteralPath (Join-Path $labRoot 'environment-intake.json')|ConvertFrom-Json
$fingerprintPath=Join-Path $repoRoot 'planning\ENVIRONMENT-FINGERPRINT.json'
$fingerprint=Read-KmcJson $fingerprintPath
# The runtime loader is whatever this game has installed, measured now. Any version from the mod's declared minimum up may
# run. The game must then report exactly these files; they are carried to the native inventory, the result reader and the
# run's evidence, so a result always names the loader it was made with.
. (Join-Path $repoRoot 'scripts\runtime\RuntimeLoaderProfile.ps1')
$runtimeLoaderProfile=Get-KmcInstalledLoaderProfile ([string]$intake.requestedLayout.kingmakerInstallDir) $repoRoot
$runtimeLoaderRecord=[ordered]@{id=$runtimeLoaderProfile.Id;ummVersion=$runtimeLoaderProfile.UmmVersion;umm=$runtimeLoaderProfile.UmmFullName;ummMvid=$runtimeLoaderProfile.UmmMvid;ummSha256=$runtimeLoaderProfile.UmmSha256;
    harmony2=$runtimeLoaderProfile.Harmony2FullName;harmony2Mvid=$runtimeLoaderProfile.Harmony2Mvid;harmony2Sha256=$runtimeLoaderProfile.Harmony2Sha256}
Write-Host ('Installed loader: Unity Mod Manager '+$runtimeLoaderProfile.UmmVersion+' ('+$runtimeLoaderProfile.Id+')')
$runtimeState=Join-Path $labRoot 'runtime-state'
$runtimeBackups=Join-Path $labRoot 'runtime-backups'
$runtimeStaging=Join-Path $labRoot 'runtime-staging'
$runtimeEvidence=Join-Path $labRoot 'runtime-evidence'
$cavalierAuthorizationPath=Join-Path (Join-Path $labRoot 'runtime-state') 'cavalier-publication-authorization.json'
$cavalierLivePath=Join-Path (Join-Path $labRoot 'runtime-state') 'cavalier-publication-live.lock'
$cavalierLiveStream=$null
$cavalierAuthorizationIssued=$false
$cavalierLiveCreated=$false
$lionColdPhase = $Scenario -ceq 'cavalier-own-cold' -and (Test-KmcLionReload $RunId)
$markColdPhase = $Scenario -ceq 'cavalier-own-cold' -and (Test-KmcMarkReload $RunId)
$passageColdPhase = $Scenario -ceq 'cavalier-own-cold' -and (Get-KmcCavalierPassage $RunId)
$recoveryColdPhase = $Scenario -ceq 'bearboar-cold' -and (Test-KmcRecoverySave $RunId)
if (($lionColdPhase -or $markColdPhase -or $passageColdPhase -or $recoveryColdPhase) -and ((Test-Path -LiteralPath $cavalierLivePath) -or (Test-Path -LiteralPath $cavalierAuthorizationPath))) {
    throw 'An earlier Cavalier launch phase or authorization needs verification before the active reload.'
}
# Parameter-shape refusals depend on the request alone: they are decided before the budget is
# asked, so a refused shape is never recorded as a native attempt of the sprint batch.
# The no-save schema-v1 scenarios: the mod-load smoke and the Cavalier's lab-only private publication (main menu only).
$noSaveScenarios=@('mod-load-smoke','cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent','cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold')
$noSaveScenarios+=@(Get-KmcPublicScenarios)
$isSaveBacked=@($noSaveScenarios|Where-Object { $_ -ceq [string]$Scenario }).Count -ne 1
$isManualReview=[string]$Scenario -ceq 'manual-visual-review'
# Development-scoped WhatIf is opt-in, WhatIf-only and never a release/milestone proof.
if($DevelopmentScopedAudit){
    if(-not$requestedWhatIf){throw 'The development-scoped audit is valid only together with -WhatIf; native runs always keep every guard.'}
    if($isManualReview){throw 'The development-scoped audit is refused for the manual-review scenario.'}
    if([string]::IsNullOrEmpty($RunId)){throw 'The development-scoped audit requires an explicit -RunId so its run-owned paths are defined.'}
}
if($BaseGameOnly-and($isObserver-or$isManualReview)){throw 'Base-game compatibility is a separate automated selection, not a removal-observer or human-review mode.'}
if([string]$Scenario -ceq 'cavalier-private-publication' -and ($BaseGameOnly -or $isObserver -or $isManualReview)){throw 'The Cavalier publication scenario needs the KMC product: no base-game, observer or human-review mode.'}
if([string]$Scenario -ceq 'cavalier-outfit-photo' -and ($BaseGameOnly -or $isObserver -or $isManualReview)){throw 'The Cavalier outfit pictures need the KMC product: no base-game, observer or human-review mode.'}
# Six pictures inside a 480-second host deadline, plus startup and restoration: a declared outer budget too.
if([string]$Scenario -ceq 'cavalier-outfit-photo'){
    if(-not$PSBoundParameters.ContainsKey('TimeoutSeconds')){$TimeoutSeconds=720}
    elseif($TimeoutSeconds-lt720){throw 'The Cavalier outfit pictures require their declared 720-second outer budget.'}
}
# The isolated-create run starts a native campaign, builds and saves inside a 540-second host deadline, plus startup and restoration:
# its outer budget is declared, never the generic 360-second default.
if([string]$Scenario -cin @('cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin')){
    Assert-KmcCavalierCreateMode $Scenario $RunId ([bool]$BaseGameOnly) ([bool]$isObserver) ([bool]$isManualReview) ([bool]$SaveAccessAllowed) `
        ($PSBoundParameters.ContainsKey('RetainedDependencySelectionPath')) ($PSBoundParameters.ContainsKey('PersistenceSourceRunId') -or $PSBoundParameters.ContainsKey('ExpectedPersistenceSourceSha256')) ($boundFrozen.Count -ne 0)
    if(-not$PSBoundParameters.ContainsKey('TimeoutSeconds')){$TimeoutSeconds=780}
    elseif($TimeoutSeconds-lt780){throw 'The Cavalier isolated-create scenario requires its declared 780-second outer budget.'}
}
# The isolated cold reload reads exactly one producer (scripts/runtime/CavalierColdSource.ps1): a create run whose launcher completed
# successfully in the workflow ledger, whose evidence passes the create reader's contract and whose root still holds its two recorded
# leaves, the Manual pinned by the caller. Checked before admission and again under the lock before its ordinary copy is made.
. (Join-Path $PSScriptRoot 'CavalierColdSource.ps1')
. (Join-Path $PSScriptRoot 'CavalierCombatFixture.ps1')
$ordinaryProfile=Test-KmcOrdinaryProfile $RunId $Scenario ([bool]$BaseGameOnly) ($PSBoundParameters.ContainsKey('RetainedDependencySelectionPath'))
$cavalierColdSource=$null
$cavalierPublicSource=$null
if($isCavalierPublic){
    if($BaseGameOnly-ne($Scenario-ceq'cavalier-public-base')-or$isManualReview-or$SaveAccessAllowed-or-not[string]::IsNullOrEmpty($RetainedDependencySelectionPath)-or$boundFrozen.Count-ne0-or
        $cavalierPublicLoads-ne$PSBoundParameters.ContainsKey('PersistenceSourceRunId')-or$cavalierPublicLoads-ne$PSBoundParameters.ContainsKey('ExpectedPersistenceSourceSha256')){
        throw 'A public Cavalier run takes no save access, the mod alone only for its own scenario, and a producer with its pinned save exactly when it loads one.'
    }
    if(-not$PSBoundParameters.ContainsKey('TimeoutSeconds')){$TimeoutSeconds=840}elseif($TimeoutSeconds-lt840){throw 'A public Cavalier run requires its declared 840-second outer budget.'}
}
# The reviewed native plan of this run (scripts/runtime/CavalierPlan.ps1): read, validated and hashed before admission, and again under the lock.
$cavalierPlanSelection=if([string]$Scenario -ceq 'cavalier-plan'){Get-KmcCavalierPlanSelection $RunId}else{$null}
if([string]$Scenario -cin @('cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent')){
    if(($BaseGameOnly-and-not$isCavalierMinimalOwn-and-not$ordinaryProfile)-or$isObserver-or$isManualReview-or$SaveAccessAllowed-or-not$PSBoundParameters.ContainsKey('PersistenceSourceRunId')-or-not$PSBoundParameters.ContainsKey('ExpectedPersistenceSourceSha256')){
        throw 'The Cavalier isolated-cold scenario needs the KMC product, no save access, and exactly its producer run and pinned Manual hash.'
    }
    if(-not$PSBoundParameters.ContainsKey('TimeoutSeconds')){$TimeoutSeconds=600}
    elseif($TimeoutSeconds-lt600){throw 'The Cavalier isolated-cold scenario requires its declared 600-second outer budget.'}
    # The load of a recovery save goes on to two real rests inside a 540-second host deadline.
    if((Test-KmcRecoverySave $RunId)-and$TimeoutSeconds-lt780){if($PSBoundParameters.ContainsKey('TimeoutSeconds')){throw 'The load of a recovery save requires its declared 780-second outer budget.'};$TimeoutSeconds=780}
}
if($BootstrapOfflineCloudEvidence -and [string]$Scenario -cne 'mod-load-smoke'){
    throw '-BootstrapOfflineCloudEvidence is restricted to the no-save mod-load-smoke scenario.'
}
# Shared sprint validation budget (scripts/WorkflowBudget.ps1): admission is decided here,
# before source/package validation, continuity preflight, the WhatIf/ShouldProcess boundary,
# Steam checks, evidence directories, locks, staging or launch, so every expensive phase is
# inside the accounted interval and a refusal can never strand a transaction. A real launch
# is also subject to the five-scenario batch rule. Work already running is never interrupted
# by the budget; settlement/restoration is recorded separately.
. (Join-Path $PSScriptRoot '..\WorkflowBudget.ps1')
$workflowBatchKey=$Scenario+'/'+$(if([string]::IsNullOrWhiteSpace($PersistenceCase)){'-'}else{$PersistenceCase})
# Each reviewed plan is its own case selection of the batch rule.
if($null-ne$cavalierPlanSelection){$workflowBatchKey=$Scenario+'/'+$cavalierPlanSelection.name}
. (Join-Path $PSScriptRoot 'FinalizeF1LaunchAdmission.ps1')
$f1Budget=Read-KmcWorkflowBudget $repoRoot (Get-KmcWorkflowBudgetId '')
# Before admission: an inadmissible producer refuses here, without a ledger entry, evidence, lock, copy or launch.
if([string]$Scenario -cin @('cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent')){
    $cavalierColdSource=Get-KmcCavalierColdSource $labRoot $f1Budget.Record $PersistenceSourceRunId $ExpectedPersistenceSourceSha256 -SpentCheckpoint:($Scenario -ceq 'cavalier-challenge-reload') -ChargeCheckpoint:($Scenario -ceq 'cavalier-strike-cold') -PartyCheckpoint:($Scenario -ceq 'cavalier-party-cold') -OwnCheckpoint:($Scenario -ceq 'cavalier-own-cold') -ConsumerRunId $RunId
    if ($Scenario -ceq 'bearboar-cold' -and (Test-KmcDwarfHorseSave $RunId) -and ($BearBoarColdTransfer -cne 'carry' -or $BearBoarColdExpect -cne 'restored')) { throw 'The dwarf''s load on the Horse needs -BearBoarColdTransfer carry and -BearBoarColdExpect restored.' }
    if ($Scenario -ceq 'bearboar-cold' -and (Test-KmcRecoverySave $RunId) -and ($BearBoarColdTransfer -cne 'none' -or $BearBoarColdExpect -cne 'on-foot' -or $BearBoarColdWaitSeconds -ne 0)) { throw 'The load of a recovery save needs -BearBoarColdExpect on-foot and nothing else.' }
    if (Test-KmcBoundProducerRun $RunId) {
        if (!$PackagePath -or ![IO.Path]::IsPathRooted($PackagePath)) {throw 'Use the exact absolute checkpoint package path.'}
        Assert-KmcStrikeProducerPackage $labRoot $RunId $PersistenceSourceRunId $PackagePath (Read-KmcJson ($PackagePath+'.manifest.json'))
    }
    if ($Scenario -cin @('cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent')) { Assert-KmcCavalierCombatProducer $cavalierColdSource $RunId }
}
if($isCavalierPublic){
    # The private candidate, and the producer of a loading run, before anything is recorded.
    if([string]::IsNullOrEmpty($PackagePath)-or-not[IO.Path]::IsPathRooted($PackagePath)){throw 'A public Cavalier run needs the exact absolute path of its package.'}
    $cavalierPublicSource=Get-KmcPublicAdmission $repoRoot $PackagePath (Read-KmcJson ($PackagePath+'.manifest.json')) ([string]$intake.requestedLayout.kingmakerInstallDir) $labRoot $f1Budget.Record $Scenario $PersistenceSourceRunId $ExpectedPersistenceSourceSha256 $RunId
}
$minimalWindow = $null
if ($isCavalierMinimal -and $RunId -ceq 'cav08-minimal-horse-02') {
    $minimalWindow = Get-KmcMinimalWindow $RunId
    Write-Host "Minimal foundation session and display $minimalWindow"
}
Assert-KmcFinalizeF1LaunchAllowance $f1Budget.Record $requestedWhatIf
$workflowAdmission=Request-KmcWorkflowAdmission -RepoRoot $repoRoot -Kind native `
    -Selection ($workflowBatchKey+'/'+$(if($requestedWhatIf){'whatif'}else{'launch'})+'/'+$(if([string]::IsNullOrWhiteSpace($RunId)){'auto'}else{$RunId})) `
    -EstimatedSeconds $(if($requestedWhatIf){$null}else{$TimeoutSeconds}) -Launch:(-not$requestedWhatIf) -BatchKey $workflowBatchKey
$workflowHeartbeatAt=[DateTime]::UtcNow
# Lifetime: a terminating error anywhere outside the transaction's own try/finally (an early
# refusal, a WhatIf failure, the final verdict) still completes this entry and restores the
# caller's context; the error itself propagates unchanged.
trap { try{Complete-KmcWorkflowEntry -RepoRoot $repoRoot -Admission $workflowAdmission -Status failed}catch{}; break }
$f11SourcePath='C:\Dev\KingmakerMountedCombatLab\analysis-cache\chunk7-continuation\f11-native-shim-20261021\KmcF11AllocationProbe.dll'
$f11HelperSha='fd7454205bc1b9be2e777f470b40559ed86c7c903dc9a338bd9cda41fab3c13d'
$f11MonoPath='C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker\MonoBleedingEdge\EmbedRuntime\mono-2.0-bdwgc.dll'
$f11MonoSha='9dde653c0eda16e02441437e64faa058cda6c5c8c82a193b17895249b2099534'
if($F11NativeAllocationProbe){
    if(-not(Test-Path -LiteralPath $f11SourcePath -PathType Leaf)-or-not(Test-Path -LiteralPath $f11MonoPath -PathType Leaf)){
        throw 'The reviewed F11 helper or exact installed Mono is absent.'
    }
    Assert-KmcNotReparsePoint $f11SourcePath 'F11 helper source'; Assert-KmcNotHardLink $f11SourcePath 'F11 helper source'
    if((Get-KmcSha256 $f11SourcePath)-cne$f11HelperSha-or(Get-KmcSha256 $f11MonoPath)-cne$f11MonoSha){
        throw 'The reviewed F11 helper or installed Mono bytes differ.'
    }
}
$liveMods=[string]$intake.requestedLayout.kingmakerModsRoot
$saveRoot=[string]$intake.requestedLayout.kingmakerSaveRoot
$gameExecutable=Join-Path ([string]$intake.requestedLayout.kingmakerInstallDir) 'Kingmaker.exe'
$expectedGameExecutableHash=[string](@($fingerprint.kingmaker.files|Where-Object role -eq 'executable')[0].sha256)
$baseGameDependencies=$null
if($BaseGameOnly){$baseGameDependencies=Get-KmcBaseGameDependencies -GameRoot ([string]$intake.requestedLayout.kingmakerInstallDir) -Fingerprint $fingerprint -RuntimeLoaderProfile $runtimeLoaderProfile}
$retainedDependencies=@()
if(-not[string]::IsNullOrEmpty($RetainedDependencySelectionPath)){
    if(-not$BaseGameOnly){throw 'Retained dependencies are staged only in the explicit base-game mode.'}
    $retainedDependencies=@(Read-KmcRetainedDependencySelection $RetainedDependencySelectionPath)
    Write-Host ('Retained dependencies selected (never installed; staged beside KMC in the owned transaction): '+(($retainedDependencies|ForEach-Object{$_.id+' '+$_.version+' dll='+$_.dllSha256.Substring(0,8)+' digest='+$_.digest.Substring(0,8)})-join ', '))
}
if(Get-KmcBesideMod $RunId){
    if(-not$BaseGameOnly-or$retainedDependencies.Count-ne0){throw 'A run beside one other mod needs base-game staging and no other selection.'}
    $retainedDependencies=@(New-KmcBesideDependency $RunId $liveMods $runtimeStaging)
    Write-Host ('Staged beside KMC from the run''s own copy of the live Mods: '+$retainedDependencies[0].id+' '+$retainedDependencies[0].version+' dll='+$retainedDependencies[0].dllSha256.Substring(0,8))
}
if($Scenario-ceq'finalize-f1-finish'-and($retainedDependencies.Count-ne1-or$retainedDependencies[0].id-cne'KingmakerLevelUpSelectionScrollFix'-or$retainedDependencies[0].dllSha256-cne'ca5c1cf454d1a66e44dc067dae2023c1d13cca3143730545e1ec5b317e440136')){throw 'F1 finish requires the exact supplied Scroll Fix input.'}
$legacyContinuityPinNames=@(
    'ExpectedCurrentQualificationSha256','ExpectedSupersededWorkingSha256','PriorSaveTransactionStatePath',
    'ExpectedPriorSaveTransactionRunId','ExpectedPriorSaveTransactionStateSha256','ExpectedPriorSaveMetadataDigest',
    'ProtectedSaveContinuityAuthorityPath','ExpectedProtectedSaveContinuityEpochId',
    'ExpectedProtectedSaveContinuityAuthoritySha256','ExpectedProtectedAutoSaveName','ExpectedProtectedAutoSaveSha256',
    'ExpectedProtectedQuickSaveName','ExpectedProtectedQuickSaveSha256','ExpectedProtectedSavePinSetSha256'
)
$boundLegacyContinuityPinNames=@($legacyContinuityPinNames|Where-Object{$PSBoundParameters.ContainsKey($_)})
$suitePinNames=@('QualificationSuiteSnapshotPath','ExpectedQualificationSuiteId','ExpectedQualificationSuiteSnapshotSha256')
$boundSuitePinNames=@($suitePinNames|Where-Object{$PSBoundParameters.ContainsKey($_)})
if($isSaveBacked -and ($boundSuitePinNames.Count-ne3 -or $boundLegacyContinuityPinNames.Count-ne0)){
    throw 'A save-backed runtime scenario requires exactly one complete qualification-suite snapshot pin set and rejects historical whole-directory admission pins.'
}
if(-not$isSaveBacked -and ($boundSuitePinNames.Count-ne0 -or $boundLegacyContinuityPinNames.Count-ne0)){
    throw 'A no-save runtime scenario rejects qualification-suite and historical save-continuity pins.'
}
$artifactPinNames=@('ExpectedPackageSha256','ExpectedPackageManifestSha256','ExpectedDllSha256','ExpectedBranch','ExpectedCommit')
$boundArtifactPinNames=@($artifactPinNames|Where-Object{$PSBoundParameters.ContainsKey($_)})
[void](Assert-KmcManualReviewArtifactPinCombination `
    -IsManualReview $isManualReview -BoundArtifactPinNames $boundArtifactPinNames `
    -ExpectedPackageSha256 $ExpectedPackageSha256 `
    -ExpectedPackageManifestSha256 $ExpectedPackageManifestSha256 `
    -ExpectedDllSha256 $ExpectedDllSha256 `
    -ExpectedBranch $ExpectedBranch -ExpectedCommit $ExpectedCommit)

if($isSaveBacked -and -not $SaveAccessAllowed){
    throw 'A save-backed Phase 1 scenario requires the explicit -SaveAccessAllowed operator gate; it authorizes only the exact qualified Working fixture.'
}
if(-not $isSaveBacked -and $SaveAccessAllowed){
    throw ('The schema-v1 '+$Scenario+' scenario is an exact no-save run and rejects -SaveAccessAllowed.')
}
if($isSaveBacked -and @(Get-KmcSaveBackedRuntimeScenarios|Where-Object { $_ -ceq $Scenario }).Count -ne 1){
    throw 'The requested scenario is outside the save-backed mission allowlist.'
}
if([string]::IsNullOrWhiteSpace($PackagePath)){
    $version=Read-KmcJson (Join-Path $repoRoot 'version.json')
    $PackagePath=Join-Path (Join-Path $labRoot 'artifacts') ("KingmakerMountedCombat-{0}-diagnostic.zip"-f $version.productVersion)
}
$PackagePath=[IO.Path]::GetFullPath($PackagePath)
$packageManifestPath=$PackagePath+'.manifest.json'
& (Join-Path $repoRoot 'scripts\Validate-Source.ps1')
# One standalone measurement per package, reused by every admission below.
$measuredPackage=Get-KmcMeasuredPackage -PackagePath $PackagePath
$manifest=Assert-KmcPackageManifest $PackagePath $packageManifestPath -Measured $measuredPackage
$observerManifest=$null
if($isNormalPlayer){
    $ObserverPackagePath=[IO.Path]::GetFullPath($ObserverPackagePath)
    $measuredObserver=Get-KmcMeasuredPackage -PackagePath $ObserverPackagePath -Generator 'scripts/Package-Observer.ps1'
    $observerManifest=Assert-KmcNormalPlayerObserverManifest $ObserverPackagePath -FrozenF1Observer:($Scenario-ceq'finalize-f1-finish') -Measured $measuredObserver
}
if($isObserver){
    # The observer is built from the exact candidate commit; the candidate DLL
    # itself is what this run keeps out of the process.
    $ObserverPackagePath=[IO.Path]::GetFullPath($ObserverPackagePath)
    $measuredObserver=Get-KmcMeasuredPackage -PackagePath $ObserverPackagePath -Generator 'scripts/Package-Observer.ps1'
    $observerManifest=Assert-KmcPackageManifest $ObserverPackagePath ($ObserverPackagePath+'.manifest.json') -Generator 'scripts/Package-Observer.ps1' -Measured $measuredObserver
    if([string]$observerManifest.commit-cne[string]$manifest.commit-or[string]$observerManifest.branch-cne[string]$manifest.branch){throw 'The removal-observer package was not built from the candidate commit.'}
}
if($isManualReview -and (
    (Get-KmcSha256 $PackagePath)-cne$ExpectedPackageSha256 -or
    (Get-KmcSha256 $packageManifestPath)-cne$ExpectedPackageManifestSha256 -or
    [string]$manifest.dllSha256-cne$ExpectedDllSha256 -or
    [string]$manifest.branch-cne$ExpectedBranch -or
    [string]$manifest.commit-cne$ExpectedCommit)){
    throw 'Manual-review package, manifest, DLL, branch, or commit differs from its explicit caller pin.'
}
Assert-KmcNoGameProcesses
if(Test-Path -LiteralPath (Join-Path $runtimeState 'active-transaction.lock')){throw 'A stale or active KMC runtime transaction sentinel exists.'}

# Save-backed preflight opens only the two exact canonical KMC fixture headers.
# Every foreign save is treated as opaque bytes: name/type/length/time/raw hash
# are compared to the admitted suite snapshot before ShouldProcess.
$qualificationPath=Assert-KmcChildPath (Join-Path $runtimeState 'fixture-qualification.json') $runtimeState 'fixture qualification'
$preflightContinuity=$null
$preflightPair=$null
$fixturePayload=$null
if($isSaveBacked){
    $preflightContinuity=Assert-KmcQualificationSuiteContinuity `
        -SnapshotPath $QualificationSuiteSnapshotPath -StateRoot $runtimeState -SaveRoot $saveRoot -ModsRoot $liveMods `
        -QualificationPath $qualificationPath -PackagePath $PackagePath -PackageManifest $manifest `
        -ExpectedSuiteId $ExpectedQualificationSuiteId -ExpectedSnapshotSha256 $ExpectedQualificationSuiteSnapshotSha256
    $preflightPair=$preflightContinuity.pair
    $fixturePayload=New-KmcRuntimeFixturePayload $preflightPair -ReadOnly:$isManualReview
}
if(Test-KmcChunk7OrdinaryScenario $Scenario){
    $ordinaryInventorySource=Get-KmcChunk7OrdinaryInventorySource $ordinarySelectionInput.selection $fixturePayload $manifest
}
# Round 24 (R22-F5): the selected package's exact product DLL, acquired once after package validation and before its first use in source
# qualification, verified against the manifest identity (SHA-256, then the reflected MVID), and carried through every Manual reader path.
$candidateArtifact=$null
if((Test-KmcChunk7SmallScenario $Scenario)-or(Test-KmcChunk7ProgressionScenario $Scenario)-or(Test-KmcChunk7OwnedPairsScenario $Scenario)-or(Test-KmcChunk7AcquiredManualScenario $Scenario)-or(Test-KmcChunk7ManualDerivedScenario $Scenario)-or(Test-KmcChunk7CumulativeScenario $Scenario)-or(Test-KmcChunk7ManualSeedScenario $Scenario)){$candidateArtifact=Get-KmcChunk7SelectedCandidateArtifact -PackagePath $PackagePath -Identity $manifest}
if(Test-KmcChunk7SmallScenario $Scenario){$smallSource=if(Test-KmcChunk7SmallF09Case $smallSelectionInput.selection){Get-KmcChunk7SmallF09CalibrationSource $smallSelectionInput.selection.fixtureSource $fixturePayload $manifest}elseif(Test-KmcChunk7SmallManualCase $smallSelectionInput.selection){Get-KmcChunk7SmallManualSource $smallSelectionInput.selection.manualSource $fixturePayload $manifest -Assisted:(Test-KmcChunk7SmallAssistedCase $smallSelectionInput.selection) -CandidateArtifact $candidateArtifact}else{Get-KmcChunk7FieldSource $smallSelectionInput.selection.source $fixturePayload $manifest}}
if(Test-KmcChunk7ProgressionScenario $Scenario){$progressionSource=Get-KmcChunk7ProgressionSource $progressionSelectionInput.selection $fixturePayload $manifest -CandidateArtifact $candidateArtifact}
if(Test-KmcChunk7FieldScenario $Scenario){$fieldSource=Get-KmcChunk7FieldSource $fieldSelectionInput.selection $fixturePayload $manifest}
$ownedAreaTarget=if((Test-KmcChunk7OwnedPairsScenario $Scenario)-and$PersistenceCase-ceq'multi-area-autosave'){[pscustomobject]@{enterPoint=$PersistenceAreaEnterPoint;area=$PersistenceAreaTargetArea;autoSaveMode='AfterEntry'}}elseif((Test-KmcChunk7OwnedPairsScenario $Scenario)-and(Test-KmcChunk7CapitalArrivalCase $PersistenceCase)){[pscustomobject]@{enterPoint=$PersistenceAreaEnterPoint;area=$PersistenceAreaTargetArea;autoSaveMode='None'}}else{$null}
# F12 upgrade rehearsal: the exact previous package, the carried first-install folder
# state, and the reference-free seed for the previous-package loads.
$upgradePrevious=$null;$upgradeCarry=@();$upgradeCarrySource=$null;$upgradeSection=$null
if(-not[string]::IsNullOrEmpty($UpgradeRehearsalStep)){
    $upgradePrevious=Get-KmcChunk7PreviousPackage
    if($UpgradeRehearsalStep-cne'u1-previous-install'){$upgradeCarrySource=Get-KmcChunk7UpgradeCarrySource $UpgradeCarrySourceRunId $UpgradeRehearsalId;$upgradeCarry=Get-KmcChunk7UpgradeCarry $UpgradeCarrySourceRunId $UpgradeRehearsalId}
    $upgradeSection=New-KmcChunk7UpgradeRehearsalSection $UpgradeRehearsalStep $UpgradeRehearsalId $upgradePrevious $manifest $upgradeCarrySource $upgradeCarry
}
$upgradeLoad=$null-ne$upgradeSection-and(Test-KmcChunk7UpgradePreviousStep $UpgradeRehearsalStep)
function Get-KmcRunNormalPlayerSource{if($Scenario-ceq'finalize-f1-finish'){Get-KmcF1FinishSource}elseif($upgradeLoad){Get-KmcChunk7UpgradeSeedSource $fixturePayload}else{Get-KmcChunk7SixPairCheckpointSource $fixturePayload}}
$normalPlayerSource=if($isNormalPlayer){Get-KmcRunNormalPlayerSource}else{$null}
if(Test-KmcChunk7OwnedPairsScenario $Scenario){$ownedPairsSource=Get-KmcChunk7OwnedPairsSource $ownedPairsInput.selection $PersistenceCase $fixturePayload $manifest $ownedAreaTarget -CandidateArtifact $candidateArtifact}
if(Test-KmcChunk7SmallFixtureScenario $Scenario){$smallFixtureSource=Get-KmcChunk7SmallFixtureSource $smallFixtureInput.selection $fixturePayload $manifest}
if(Test-KmcChunk7StockMammothFixtureScenario $Scenario){$stockMammothFixtureSource=Get-KmcChunk7StockMammothFixtureSource $stockMammothFixtureInput.selection $fixturePayload $manifest}
$ownerStockRemovalSource=if($OwnerStockRemoval-and$Scenario-ceq'persistence-p07-save'){Get-KmcOwnerStockRemovalSource $fixturePayload}else{$null}
if(Test-KmcChunk7AcquiredManualScenario $Scenario){$acquiredManualSource=Get-KmcChunk7AcquiredManualSource $acquiredManualInput.selection $fixturePayload $manifest $candidateArtifact}
if(Test-KmcChunk7ManualDerivedScenario $Scenario){$manualDerivedSource=Get-KmcChunk7ManualDerivedSource $manualDerivedInput.selection $fixturePayload $manifest $candidateArtifact}
if(Test-KmcChunk7CumulativeScenario $Scenario){$cumulativeAcquisitionSource=Get-KmcChunk7CumulativeSource $cumulativeAcquisitionInput.selection $fixturePayload $manifest $candidateArtifact}
if(Test-KmcChunk7ManualSeedScenario $Scenario){$manualSeedSource=Get-KmcChunk7ManualSeedSource $manualSeedInput.selection $fixturePayload $manifest}
if(Test-KmcChunk7BootstrapInventoryScenario $Scenario){$bootstrapInventorySource=Get-KmcChunk7BootstrapInventorySource $bootstrapInventoryInput.selection $fixturePayload $manifest}
if(Test-KmcChunk7AssistedColdInventoryScenario $Scenario){$assistedColdSource=Get-KmcChunk7AssistedColdInventorySource $assistedColdInput.selection $fixturePayload $manifest}
$beforeMods=Get-KmcDirectoryManifest $liveMods
$beforeSaves=Get-KmcSaveMetadataInventory $saveRoot
if($isSaveBacked){
    Assert-KmcSaveMetadataInventoriesEqual `
        -Before $preflightContinuity.saveMetadata `
        -After $beforeSaves `
        -Description 'runtime preflight fixture-continuity save metadata'
}
if ($isCavalierDisplay) {
    $displaySelection = [pscustomobject]@{runId=$RunId; scenario=$Scenario; commit=$manifest.commit; dllSha256=$manifest.dllSha256}
    [void](Get-KmcCavalierDisplayMode $displaySelection $CavalierDisplayPlanSha256 (Get-KmcPersistencePlayerPrefs))
    $strikeSession=Get-KmcStrikeSession $RunId
    if ($minimalWindow -and $minimalWindow -cne (Get-KmcMinimalWindow $RunId)) { throw 'Minimal session changed during qualification.' }
}
# Preflight validation is done: measured point for the budget before the guarded boundary.
try{Update-KmcWorkflowEntry -RepoRoot $repoRoot -Admission $workflowAdmission}catch{}
$WhatIfPreference=$requestedWhatIf
$action=if($isCavalierPublic){'run '+$Scenario+' on its own isolated saves with the private candidate'}elseif($Scenario -ceq 'cavalier-strike-save'){'run isolated charge against a read-only foundation and write one guarded Manual'}elseif($Scenario -ceq 'cavalier-strike-cold'){'load one read-only isolated charge checkpoint, zero writes'}elseif($Scenario -ceq 'cavalier-party-save'){'run the isolated party against a read-only foundation and write one guarded Manual'}elseif($Scenario -ceq 'cavalier-party-cold'){'load one read-only isolated party checkpoint, zero writes'}elseif(Test-KmcOwnWriter $RunId){"run guarded KMC native plan $($cavalierPlanSelection.name) ($($cavalierPlanSelection.sha256)) against one read-only isolated foundation Manual and write one guarded Manual"}elseif($Scenario -ceq 'cavalier-own-cold'){'load one read-only isolated own checkpoint, zero writes'}elseif($isManualReview){'open guarded read-only KMC manual visual review against Working fixture only'}elseif($isSaveBacked){"run guarded KMC $Scenario against Working fixture only"}elseif([string]$Scenario -ceq 'mod-load-smoke'){'run guarded KMC mod-load-smoke'}elseif($Scenario -ceq 'cavalier-plan'){"run guarded KMC native plan $($cavalierPlanSelection.name) ($($cavalierPlanSelection.sha256)) against one read-only isolated foundation Manual, zero writes"}elseif($Scenario -cin @('cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-banner-charge')){"run guarded KMC $Scenario against one read-only isolated foundation Manual, zero writes"}else{"run guarded KMC $Scenario (no save, main menu only)"}
# Bear and Boar: a plan that ends in save writes one guarded Manual; its cold run loads that Manual and writes nothing.
if($Scenario -ceq 'cavalier-plan' -and (Test-KmcBearBoarWriter $RunId)){$action="run guarded KMC native plan $($cavalierPlanSelection.name) ($($cavalierPlanSelection.sha256)) against one read-only isolated foundation Manual and write one guarded Manual"}
elseif($Scenario -ceq 'bearboar-cold'){$action='load one read-only isolated Bear and Boar checkpoint, zero writes'}
if(-not $PSCmdlet.ShouldProcess('Steam App 640820, exact live Kingmaker Mods, and guarded KMC save policy',$action)){
    $WhatIfPreference=$false
    # Historical archives are compared only by this purity check. Live runs
    # still snapshot every current Mods byte and retain all save/restore guards.
    $scopedArchiveBefore=$null
    if($DevelopmentScopedAudit){
        # Exposed surfaces keep whole-tree content identity; archives are run-scoped.
        Write-Host 'WhatIf audit scope: development-run-scoped (runtime-state and live Mods content identity; archive roots run-owned paths and top-level names only).'
        $beforeRoots=@((Get-KmcDirectoryManifest $runtimeState),$beforeMods)
        $scopedArchiveBefore=Get-KmcWhatIfRunScopedArchiveState -BackupRoot $runtimeBackups -StagingRoot $runtimeStaging -EvidenceRoot $runtimeEvidence -RunId $RunId
    }else{
    $beforeRoots=@(
        (Get-KmcDirectoryManifest $runtimeState),(Get-KmcDirectoryManifest $runtimeBackups),
        (Get-KmcDirectoryManifest $runtimeStaging),(Get-KmcDirectoryManifest $runtimeEvidence),
        $beforeMods
    )
    }
    if($isSaveBacked){
        $whatIfContinuity=Assert-KmcQualificationSuiteContinuity `
            -SnapshotPath $QualificationSuiteSnapshotPath -StateRoot $runtimeState -SaveRoot $saveRoot -ModsRoot $liveMods `
            -QualificationPath $qualificationPath -PackagePath $PackagePath -PackageManifest $manifest `
            -ExpectedSuiteId $ExpectedQualificationSuiteId -ExpectedSnapshotSha256 $ExpectedQualificationSuiteSnapshotSha256
        if((New-KmcRuntimeFixturePayload $whatIfContinuity.pair -ReadOnly:$isManualReview|ConvertTo-Json -Depth 10 -Compress)-cne
            ($fixturePayload|ConvertTo-Json -Depth 10 -Compress)){
            throw 'KMC fixture identity changed during runtime WhatIf continuity validation.'
        }
        Assert-KmcSaveMetadataInventoriesEqual `
            -Before $beforeSaves `
            -After $whatIfContinuity.saveMetadata `
            -Description 'runtime WhatIf fixture-continuity save metadata'
    }
    if($DevelopmentScopedAudit){
        $afterRoots=@((Get-KmcDirectoryManifest $runtimeState),(Get-KmcDirectoryManifest $liveMods))
        Assert-KmcWhatIfRunScopedArchiveUnchanged $scopedArchiveBefore (Get-KmcWhatIfRunScopedArchiveState -BackupRoot $runtimeBackups -StagingRoot $runtimeStaging -EvidenceRoot $runtimeEvidence -RunId $RunId)
    }else{
    $afterRoots=@(
        (Get-KmcDirectoryManifest $runtimeState),(Get-KmcDirectoryManifest $runtimeBackups),
        (Get-KmcDirectoryManifest $runtimeStaging),(Get-KmcDirectoryManifest $runtimeEvidence),
        (Get-KmcDirectoryManifest $liveMods)
    )
    }
    # Unchanged whole-tree comparison and failure detail (shared so it is testable).
    Assert-KmcWhatIfRootsUnchanged -Before $beforeRoots -After $afterRoots
    if((Get-KmcSaveMetadataInventory $saveRoot).digest-cne$beforeSaves.digest){throw 'WhatIf purity failed: save metadata changed.'}
    Assert-KmcNoGameProcesses
    if($BootstrapOfflineCloudEvidence){[void](Assert-KmcSteamSafety $SteamPath -AllowMissingCurrentSessionCloudState)}
    if($BaseGameOnly){Assert-KmcBaseGameDependencyReceipt $baseGameDependencies -VerifyFiles;Write-Host ('Base-game-only KMC staging selected; unchanged installed loader dependency digest: '+$baseGameDependencies.dependencyDigest)}
    if($DevelopmentScopedAudit){
        # Deliberately not the full-proof sentence: no reader may accept it as whole-lab equality.
        Write-Host ('Runtime WhatIf development-scoped check PASS (scope: development-run-scoped, run '+$RunId+'; NOT a full whole-lab purity proof): runtime-state and the live Mods tree were compared by whole-tree content identity and save metadata was compared; historical archives under runtime-backups, runtime-staging and runtime-evidence were checked only for run-owned paths and new top-level entries, not rehashed.')
        Complete-KmcWorkflowEntry -RepoRoot $repoRoot -Admission $workflowAdmission -Status completed
        return
    }
    Write-Host 'Runtime WhatIf purity PASS; exact fixture descriptors were validated when required, and no evidence, lock, transaction, Mods, process, game, or save mutation occurred.'
    Complete-KmcWorkflowEntry -RepoRoot $repoRoot -Admission $workflowAdmission -Status completed
    return
}
$WhatIfPreference=$false
$ConfirmPreference='None'
$steamSafety=Assert-KmcSteamSafety $SteamPath -AllowMissingCurrentSessionCloudState:$BootstrapOfflineCloudEvidence
$actualRunId=if([string]::IsNullOrWhiteSpace($RunId)){[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffffffZ')+'-'+$Scenario}else{$RunId}
$evidenceRoot=Assert-KmcChildPath (Join-Path $runtimeEvidence $actualRunId) $runtimeEvidence 'runtime evidence directory'
if(Test-Path -LiteralPath $evidenceRoot){throw "Runtime evidence ID already exists: $actualRunId"}
$startedAt=[DateTimeOffset]::UtcNow
$requestPath=Join-Path $evidenceRoot 'runtime-request.json'
$gameResultPath=Join-Path $evidenceRoot 'runtime-game-result.json'
$observerRequestPath=Join-Path $evidenceRoot 'observer-request.json'
$observerResultPath=Join-Path $evidenceRoot 'observer-result.json'
$finalResultPath=Join-Path $evidenceRoot 'runtime-result.json'
$manualReadyPath=Join-Path $evidenceRoot 'manual-review-ready.json'
$manualFailurePath=Join-Path $evidenceRoot 'manual-review-failure.json'
$manualResultPath=Join-Path $evidenceRoot 'manual-review-result.json'
if($isManualReview){$finalResultPath=$manualResultPath}
$orchestrationPath=Join-Path $evidenceRoot 'orchestration.json'
$lock=$null
$request=$null
$combinedStatePath=$null
$profileSnapshot=$null
$cavalierDisplay = @{ snapshotPath=$null; preflight=$null; receiptHash=$null; attributedReceiptHash=$null }
$areasIsolationSelected=Test-KmcPersistenceAreasIsolationSelection -Scenario $Scenario -PersistenceCase $PersistenceCase -ObserveWorkingDeserialization ([bool]$ObserveWorkingDeserialization) -OwnerStockRemoval ([bool]$OwnerStockRemoval)
$modsTransactionStatePath=$null
$baseGameStaged=$false
$baseGameDependenciesUnchanged=$false
$baseGameNativeInventoryObserved=$false
$baseGameNativeInventorySha256=$null
$profileCacheChanges=@()
$profileVerified=$false
$process=$null
$launchIssued=$false
$processExited=$false
$modsRestored=$false
$saveProtection=$false
$baselineImmutable=$false
$workingRestored=$false
$saveWriteAllowlistPassed=$false
$restoredSaveInventoryDigest='0'*64
$gamePassed=$false
$validatedGameResult=$null
$gameResultHash=$null
$requestHash=$null
$final=$null
$lockedWorkingPath=$null
$manualReady=$null
$manualReadyHash=$null
$manualReviewReady=$false
$manualFailureObserved=$false
$errors=New-Object 'System.Collections.Generic.List[string]'
# Re-admission before the live transaction: preflight above may have consumed the allowance
# or the block. A refusal here leaves no evidence directory, lock, staging or game.
Assert-KmcWorkflowStepAdmission -RepoRoot $repoRoot -Admission $workflowAdmission -StepName ('transaction lock '+$workflowBatchKey)
New-Item -ItemType Directory -Path $evidenceRoot|Out-Null
try{
    $lock=Open-KmcRuntimeLock $runtimeState $actualRunId
    try{Update-KmcWorkflowEntry -RepoRoot $repoRoot -Admission $workflowAdmission}catch{}
    $request=[ordered]@{
        schemaVersion=$(if($isSaveBacked){2}else{1})
        runId=$actualRunId
        scenario=$Scenario
        branch=[string]$manifest.branch
        commit=[string]$manifest.commit
        productVersion=[string]$manifest.version
        dllSha256=[string]$manifest.dllSha256
        dllMvid=[string]$manifest.dllMvid
        transactionToken=[string]$lock.Token
        evidenceRoot=$evidenceRoot
    }
    if($ObserveWorkingDeserialization){$request['observeWorkingDeserialization']=$true}
    if($EngineShapedSaveRoot){if(-not$isSaveBacked){throw 'The engine-shaped save root applies to save-backed isolated runs only.'};$request['engineShapedSaveRoot']=$true}
    if($UpgradeChain){
        if($Scenario-cne'persistence-p05-load'-or$PersistenceCase-cnotin@('quick','manual')-or-not$BaseGameOnly-or[string]::IsNullOrEmpty($RetainedDependencySelectionPath)){throw 'The upgrade chain is the P05 Quick cold load that resaves or the P05 Manual cold load of that resave, under base-game staging with the archive''s retained dependencies.'}
        $request['upgradeChain']=$true
    }
    if($Finalize2Controls){
        if(-not$UpgradeChain){throw 'The F2 public-control chain runs only on the upgrade chain.'}
        $request['finalize2Controls']=$true
    }
    if($F11NativeAllocationProbe){$request['f11AllocationProbe']=[ordered]@{
        contract='f11-native-allocation-v1';baseGameOnly=$true
        path=(Join-Path (Join-Path (Join-Path $runtimeStaging $actualRunId) 'f11-native-probe') 'KmcF11AllocationProbe.dll')
        sha256=$f11HelperSha;loadedMonoPath=$f11MonoPath;loadedMonoSha256=$f11MonoSha
    }}
    if($OwnerStockRemoval){$request['ownerStockRemoval']=$true}
    if(Test-KmcChunk7OrdinaryScenario $Scenario){$request['ordinaryAcquisition']=$ordinarySelectionInput.selection}
    if(Test-KmcChunk7SmallScenario $Scenario){$request['smallCalibration']=$smallSelectionInput.selection}
    if(Test-KmcChunk7SmallFixtureScenario $Scenario){$request['smallFixture']=$smallFixtureInput.selection}
    if(Test-KmcChunk7StockMammothFixtureScenario $Scenario){$request['stockMammothFixture']=$stockMammothFixtureInput.selection}
    if(Test-KmcChunk7FieldScenario $Scenario){$request['ordinaryField']=$fieldSelectionInput.selection}
    if(Test-KmcChunk7OwnedPairsScenario $Scenario){$request['ownedPairs']=$ownedPairsInput.selection}
    if($isNormalPlayer){$request['normalPlayer']=New-KmcChunk7NormalPlayerSection $normalPlayerSource $ObserverPackagePath $observerManifest $upgradeSection $Scenario}
    if(Test-KmcChunk7AssistedFixtureScenario $Scenario){$request['assistedFixture']=$assistedFixtureInput.selection}
    if(Test-KmcChunk7AcquiredManualScenario $Scenario){$request['acquiredManual']=$acquiredManualInput.selection}
    if(Test-KmcChunk7ManualDerivedScenario $Scenario){$request['manualDerived']=$manualDerivedInput.selection}
    if(Test-KmcChunk7CumulativeScenario $Scenario){$request['cumulativeAcquisition']=$cumulativeAcquisitionInput.selection}
    if(Test-KmcChunk7ManualSeedScenario $Scenario){$request['manualSeed']=$manualSeedInput.selection}
    if(Test-KmcChunk7BootstrapInventoryScenario $Scenario){$request['bootstrapInventory']=$bootstrapInventoryInput.selection}
    if(Test-KmcChunk7AssistedColdInventoryScenario $Scenario){$request['assistedColdInventory']=$assistedColdInput.selection}
    if(Test-KmcChunk7ProgressionScenario $Scenario){$request['progression']=$progressionSelectionInput.selection}
    if(Test-KmcChunk7NativeBootstrapScenario $Scenario){$request['nativeBootstrap']=[ordered]@{case=$NativeBootstrapCase;baseGameOnly=[bool]$BaseGameOnly;expectedNativeLoadCount=0;expectedNativeWriteCount=1;nativeWriteLeaf='Auto_1.zks'}}
    if($PSBoundParameters.ContainsKey('PersistenceCase')) { $request['persistenceCase']=$PersistenceCase }
    if($PersistenceCase-ceq'multi-exploration-three-area-transfers-manual'){
        $request['persistenceReplayTargets']=@(for($leg=0;$leg-lt3;$leg++){[ordered]@{enterPoint=$PersistenceReplayAreaEnterPoints[$leg];area=$PersistenceReplayAreaAreas[$leg];autoSaveMode='None'}})
    }
    # Row 58's scoped capital transfer requests no native autosave.
    if($PersistenceCase-ceq'multi-area-autosave'-or$PersistenceCase-cin @('area-cross-entry','area-cross-exit','area-cross-entry-auto','area-cross-exit-auto','area-dungeon-entry','area-dungeon-entry-auto','multi-exploration-capital-arrival-manual')){
        $request['persistenceAreaTarget']=[pscustomobject][ordered]@{
            enterPoint=$PersistenceAreaEnterPoint;area=$PersistenceAreaTargetArea
            autoSaveMode=if($PersistenceCase-ceq'multi-exploration-capital-arrival-manual'){'None'}elseif($PersistenceCase-ceq'multi-area-autosave'-or$PersistenceCase-cin @('area-cross-entry','area-cross-entry-auto','area-dungeon-entry','area-dungeon-entry-auto')){'AfterEntry'}else{'BeforeExit'}
        }
    }
    if($isSaveBacked){
        $request['fixture']=$fixturePayload
        $request['qualificationSuite']=[ordered]@{suiteId=$ExpectedQualificationSuiteId;snapshotSha256=$ExpectedQualificationSuiteSnapshotSha256}
    }else{$request['saveAccessAllowed']=$false;$request['saveName']=$null}
    if($cavalierPublicLoads){$request['cavalierCold']=$cavalierPublicSource.request}
    if($Scenario -cin @('cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent')){$request['cavalierCold']=$cavalierColdSource.request}

    # Bear and Boar cold run: whom its save run recorded, the wait after the load and the expected outcome.
    if($Scenario -ceq 'bearboar-cold'){$request['bearBoarCold']=[ordered]@{riderId=[string]$cavalierColdSource.pair.riderId;mountId=[string]$cavalierColdSource.pair.mountId;profileId=[string]$cavalierColdSource.pair.profileId;waitSeconds=[int]$BearBoarColdWaitSeconds;expect=[string]$BearBoarColdExpect;transfer=[string]$BearBoarColdTransfer;roof=[bool](Test-KmcRoofRun $actualRunId)}}
    if($null-ne$cavalierPlanSelection){
        $currentPlanSelection=Get-KmcCavalierPlanSelection $actualRunId
        if((ConvertTo-Json $currentPlanSelection -Compress)-cne(ConvertTo-Json $cavalierPlanSelection -Compress)){throw 'The reviewed plan changed before locked admission.'}
        $request['cavalierPlan']=$currentPlanSelection
    }
    if($isSaveBacked){
        # Recovery can restore an interrupted transaction, but never confers
        # runtime admission. Re-prove the caller-pinned prior-to-current Working-
        # only transition under this lock before any durable run-state mutation.
        [void](Assert-KmcRuntimeLockOwner $lock)
        Assert-KmcNoGameProcesses
        $lockedContinuity=Assert-KmcQualificationSuiteContinuity `
            -SnapshotPath $QualificationSuiteSnapshotPath -StateRoot $runtimeState -SaveRoot $saveRoot -ModsRoot $liveMods `
            -QualificationPath $qualificationPath -PackagePath $PackagePath -PackageManifest $manifest `
            -ExpectedSuiteId $ExpectedQualificationSuiteId -ExpectedSnapshotSha256 $ExpectedQualificationSuiteSnapshotSha256
        $lockedPair=$lockedContinuity.pair
        $lockedWorkingPath=[IO.Path]::GetFullPath([string]$lockedPair.working.path)
        $lockedPayload=New-KmcRuntimeFixturePayload $lockedPair -ReadOnly:$isManualReview
        if(($lockedPayload|ConvertTo-Json -Depth 10 -Compress)-cne($fixturePayload|ConvertTo-Json -Depth 10 -Compress)){
            throw 'KMC fixture identity changed between preflight and locked transaction entry.'
        }
        Assert-KmcSaveMetadataInventoriesEqual `
            -Before $beforeSaves `
            -After $lockedContinuity.saveMetadata `
            -Description 'runtime locked fixture-continuity save metadata'
    }
    if(Test-KmcChunk7OrdinaryScenario $Scenario){
        $currentSelection=Read-KmcChunk7OrdinarySelectionFile $ordinarySelectionInput.path $actualRunId
        if($currentSelection.sha256-cne$ordinarySelectionInput.sha256){throw 'Explicit ordinary native selection changed before locked admission.'}
        $currentInventory=Get-KmcChunk7OrdinaryInventorySource $request.ordinaryAcquisition $fixturePayload $manifest
        if($currentInventory.sha256-cne$ordinaryInventorySource.sha256-or$currentInventory.path-cne$ordinaryInventorySource.path){throw 'Ordinary native source changed before locked admission.'}
        $ordinaryInventorySource=$currentInventory
    }
    if(Test-KmcChunk7SmallScenario $Scenario){
        $currentSmallSelection=Read-KmcChunk7SmallSelectionFile $smallSelectionInput.path $actualRunId
        if($currentSmallSelection.sha256-cne$smallSelectionInput.sha256){throw 'Small calibration selection changed before locked admission.'}
        $currentSmallSource=if(Test-KmcChunk7SmallF09Case $request.smallCalibration){Get-KmcChunk7SmallF09CalibrationSource $request.smallCalibration.fixtureSource $fixturePayload $manifest}elseif(Test-KmcChunk7SmallManualCase $request.smallCalibration){Get-KmcChunk7SmallManualSource $request.smallCalibration.manualSource $fixturePayload $manifest -Assisted:(Test-KmcChunk7SmallAssistedCase $request.smallCalibration) -CandidateArtifact $candidateArtifact}else{Get-KmcChunk7FieldSource $request.smallCalibration.source $fixturePayload $manifest}
        if((ConvertTo-KmcChunk7Canonical $currentSmallSource)-cne(ConvertTo-KmcChunk7Canonical $smallSource)){throw 'Small calibration source changed before locked admission.'}
        $smallSource=$currentSmallSource
    }
    if(Test-KmcChunk7AssistedFixtureScenario $Scenario){
        $currentAssistedInput=Read-KmcChunk7AssistedPreparationSelectionFile $assistedFixtureInput.path $actualRunId
        if($currentAssistedInput.sha256-cne$assistedFixtureInput.sha256){throw 'Assisted fixture selection changed before locked admission.'}
        Assert-KmcChunk7AssistedFixtureSelection $request
    }
    if(Test-KmcChunk7OwnedPairsScenario $Scenario){
        $currentOwnedInput=Read-KmcChunk7OwnedPairsSelectionFile $ownedPairsInput.path $actualRunId $PersistenceCase
        if($currentOwnedInput.sha256-cne$ownedPairsInput.sha256){throw 'Inherited two-owner selection changed before locked admission.'}
        $currentOwnedSource=Get-KmcChunk7OwnedPairsSource $request.ownedPairs $PersistenceCase $fixturePayload $manifest $(if($PersistenceCase-ceq'multi-area-autosave'-or(Test-KmcChunk7CapitalArrivalCase $PersistenceCase)){$request.persistenceAreaTarget}else{$null}) -CandidateArtifact $candidateArtifact
        if((ConvertTo-KmcChunk7Canonical $currentOwnedSource)-cne(ConvertTo-KmcChunk7Canonical $ownedPairsSource)){throw 'Inherited source lineage changed before locked admission.'}
        $ownedPairsSource=$currentOwnedSource
    }
    if(Test-KmcChunk7SmallFixtureScenario $Scenario){
        $currentSmallFixtureInput=Read-KmcChunk7SmallFixtureSelectionFile $smallFixtureInput.path $actualRunId
        if($currentSmallFixtureInput.sha256-cne$smallFixtureInput.sha256){throw 'F09 exact selection changed before locked admission.'}
        $currentSmallFixtureSource=Get-KmcChunk7SmallFixtureSource $request.smallFixture $fixturePayload $manifest
        if((ConvertTo-KmcChunk7Canonical $currentSmallFixtureSource)-cne(ConvertTo-KmcChunk7Canonical $smallFixtureSource)){throw 'F09 seed or historical provenance changed before locked admission.'}
        $smallFixtureSource=$currentSmallFixtureSource
    }
    if(Test-KmcChunk7StockMammothFixtureScenario $Scenario){
        $currentStockInput=Read-KmcChunk7StockMammothFixtureSelectionFile $stockMammothFixtureInput.path $actualRunId
        if($currentStockInput.sha256-cne$stockMammothFixtureInput.sha256){throw 'Stock Mammoth exact selection changed before locked admission.'}
        $currentStockSource=Get-KmcChunk7StockMammothFixtureSource $request.stockMammothFixture $fixturePayload $manifest
        if((ConvertTo-KmcChunk7Canonical $currentStockSource)-cne(ConvertTo-KmcChunk7Canonical $stockMammothFixtureSource)){throw 'Stock Mammoth seed or provenance changed before locked admission.'}
        $stockMammothFixtureSource=$currentStockSource
    }
    if(Test-KmcChunk7AcquiredManualScenario $Scenario){
        $currentAcquiredInput=Read-KmcChunk7AcquiredManualSelectionFile $acquiredManualInput.path $actualRunId
        if($currentAcquiredInput.sha256-cne$acquiredManualInput.sha256){throw 'Acquired Manual selection changed before locked admission.'}
        $currentAcquiredSource=Get-KmcChunk7AcquiredManualSource $request.acquiredManual $fixturePayload $manifest $candidateArtifact
        if((ConvertTo-KmcChunk7Canonical $currentAcquiredSource)-cne(ConvertTo-KmcChunk7Canonical $acquiredManualSource)){throw 'Acquired Manual source changed before locked admission.'}
        $acquiredManualSource=$currentAcquiredSource
    }
    if(Test-KmcChunk7ManualDerivedScenario $Scenario){
        $currentDerivedInput=Read-KmcChunk7ManualDerivedSelectionFile $manualDerivedInput.path $actualRunId
        if($currentDerivedInput.sha256-cne$manualDerivedInput.sha256){throw 'Manual-derived selection changed before locked admission.'}
        $currentDerivedSource=Get-KmcChunk7ManualDerivedSource $request.manualDerived $fixturePayload $manifest $candidateArtifact
        if((ConvertTo-KmcChunk7Canonical $currentDerivedSource)-cne(ConvertTo-KmcChunk7Canonical $manualDerivedSource)){throw 'Manual-derived source changed before locked admission.'}
        $manualDerivedSource=$currentDerivedSource
    }
    if(Test-KmcChunk7CumulativeScenario $Scenario){
        $currentCumulativeInput=Read-KmcChunk7CumulativeSelectionFile $cumulativeAcquisitionInput.path $actualRunId
        if($currentCumulativeInput.sha256-cne$cumulativeAcquisitionInput.sha256){throw 'Manual-derived selection changed before locked admission.'}
        $currentCumulativeSource=Get-KmcChunk7CumulativeSource $request.cumulativeAcquisition $fixturePayload $manifest $candidateArtifact
        if((ConvertTo-KmcChunk7Canonical $currentCumulativeSource)-cne(ConvertTo-KmcChunk7Canonical $cumulativeAcquisitionSource)){throw 'Manual-derived source changed before locked admission.'}
        $cumulativeAcquisitionSource=$currentCumulativeSource
    }
    if(Test-KmcChunk7ManualSeedScenario $Scenario){
        $currentManualInput=Read-KmcChunk7ManualSeedSelectionFile $manualSeedInput.path $actualRunId
        if($currentManualInput.sha256-cne$manualSeedInput.sha256){throw 'Manual seed selection changed before locked admission.'}
        $currentManualSource=Get-KmcChunk7ManualSeedSource $request.manualSeed $fixturePayload $manifest
        if((ConvertTo-KmcChunk7Canonical $currentManualSource)-cne(ConvertTo-KmcChunk7Canonical $manualSeedSource)){throw 'Manual seed source changed before locked admission.'}
        $manualSeedSource=$currentManualSource
    }
    if(Test-KmcChunk7AssistedColdInventoryScenario $Scenario){
        $currentAssistedColdInput=Read-KmcChunk7AssistedColdInventorySelectionFile $assistedColdInput.path $actualRunId
        if($currentAssistedColdInput.sha256-cne$assistedColdInput.sha256){throw 'Assisted cold selection changed before locked admission.'}
        $currentAssistedColdSource=Get-KmcChunk7AssistedColdInventorySource $request.assistedColdInventory $fixturePayload $manifest
        if((ConvertTo-KmcChunk7Canonical $currentAssistedColdSource)-cne(ConvertTo-KmcChunk7Canonical $assistedColdSource)){throw 'Assisted cold source changed before locked admission.'}
        $assistedColdSource=$currentAssistedColdSource
    }
    if(Test-KmcChunk7BootstrapInventoryScenario $Scenario){
        $currentBootstrapInput=Read-KmcChunk7BootstrapInventorySelectionFile $bootstrapInventoryInput.path $actualRunId
        if($currentBootstrapInput.sha256-cne$bootstrapInventoryInput.sha256){throw 'Bootstrap inventory selection changed before locked admission.'}
        $currentBootstrapSource=Get-KmcChunk7BootstrapInventorySource $request.bootstrapInventory $fixturePayload $manifest
        if((ConvertTo-KmcChunk7Canonical $currentBootstrapSource)-cne(ConvertTo-KmcChunk7Canonical $bootstrapInventorySource)){throw 'Bootstrap inventory source changed before locked admission.'}
        $bootstrapInventorySource=$currentBootstrapSource
    }
    if(Test-KmcChunk7FieldScenario $Scenario){
        $currentFieldSelection=Read-KmcChunk7FieldSelectionFile $fieldSelectionInput.path $actualRunId
        if($currentFieldSelection.sha256-cne$fieldSelectionInput.sha256){throw 'Field selection changed before locked admission.'}
        $currentFieldSource=Get-KmcChunk7FieldSource $request.ordinaryField $fixturePayload $manifest
        if((ConvertTo-KmcChunk7Canonical $currentFieldSource)-cne(ConvertTo-KmcChunk7Canonical $fieldSource)){throw 'Field source changed before locked admission.'}
        $fieldSource=$currentFieldSource
    }
    if(Test-KmcChunk7ProgressionScenario $Scenario){
        $currentProgressionSelection=Read-KmcChunk7ProgressionSelectionFile $progressionSelectionInput.path $actualRunId
        if($currentProgressionSelection.sha256-cne$progressionSelectionInput.sha256){throw 'Progression selection changed before locked admission.'}
        $currentProgressionSource=Get-KmcChunk7ProgressionSource $request.progression $fixturePayload $manifest -CandidateArtifact $candidateArtifact
        if((ConvertTo-KmcChunk7Canonical $currentProgressionSource)-cne(ConvertTo-KmcChunk7Canonical $progressionSource)){throw 'Progression source/inventory changed before locked admission.'}
        $progressionSource=$currentProgressionSource
    }
    # Snapshot only after the under-lock fixture and save-metadata proof.
    # The Cavalier's lab-only publication run snapshots the profile too: UMM Params.xml, PlayerPrefs and the game profile are
    # restored and verified in settlement, and any difference fails the run.
    if($BaseGameOnly-or$isCavalierPublic-or$Scenario -cin @('chunk7-stock-mammoth-fixture-preparation','chunk7-small-fixture-preparation','chunk7-assisted-cold-inventory','chunk7-assisted-fixture-preparation','chunk7-owned-two-pair-campaign','chunk7-cumulative-acquisition','chunk7-acquired-manual-derivative','chunk7-manual-derived-acquisition','chunk7-bootstrap-manual-seed','chunk7-bootstrap-cold-inventory','chunk7-native-main-bootstrap','chunk7-native-progression','chunk7-small-profile-calibration','chunk7-ordinary-field-admission','chunk7-ordinary-acquisition','chunk7-persistence-save','chunk7-persistence-load','persistence-isolation','persistence-p07-save','persistence-p07-load','persistence-p01-save','persistence-p01-load','persistence-p02-save','persistence-p02-load','persistence-p03-save','persistence-p03-load','persistence-p04-save','persistence-p04-load','persistence-p05-save','persistence-p05-load','persistence-p06-load')-or$Scenario-cin@('cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent','cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold')){
        $profileSnapshot=New-KmcPersistenceProfileSnapshot -Lock $lock -SaveRoot $saveRoot -GameRoot ([string]$intake.requestedLayout.kingmakerInstallDir) -BackupRoot $runtimeBackups
        if ($isCavalierDisplay) {
            $cavalierDisplay.snapshotPath = Join-Path $runtimeBackups ('profile-' + $actualRunId + '/snapshot.json')
            $cavalierDisplay.preflight = New-KmcCavalierDisplayPreflight $lock $request $profileSnapshot $cavalierDisplay.snapshotPath $CavalierDisplayPlanSha256
            if ($minimalWindow) {
                $now = $cavalierDisplay.preflight
                if ($minimalWindow -cne "$($now.sessionStamp)/$($now.displayPixels)/$($now.logicalPixels)/$($now.remote)") { throw 'Minimal session changed before staging.' }
            }
            # A session transition during staging is not an impediment: the reading taken under the lock replaces the earlier one.
            if ($strikeSession -and $cavalierDisplay.preflight.sessionStamp -cne $strikeSession) { $strikeSession = $cavalierDisplay.preflight.sessionStamp }
        }
        if($areasIsolationSelected){
            [void](Enter-KmcPersistenceAreasIsolation -Lock $lock -Snapshot $profileSnapshot -BackupRoot $runtimeBackups)
        }
    }
    # The no-save mode must bind NO suite argument, not an empty one: the
    # receiving parameters are ValidatePattern-guarded, so an explicitly passed
    # empty string is rejected before the function's own completeness check
    # ('exactly three for a suite mode, exactly none otherwise') can run. The
    # save-backed binding is unchanged and still always supplies all three.
    # The no-save scenario owning the startup receipt is bound only for a no-save run (save-backed runs bind none).
    $startupBinding=@{}
    if(-not $isSaveBacked){$startupBinding['StartupSmokeScenario']=[string]$Scenario}
    $suiteBinding=@{}
    if($isSaveBacked){
        $suiteBinding['QualificationSuiteSnapshotPath']=$QualificationSuiteSnapshotPath
        $suiteBinding['QualificationSuiteId']=$ExpectedQualificationSuiteId
        $suiteBinding['QualificationSuiteSnapshotSha256']=$ExpectedQualificationSuiteSnapshotSha256
    }
    $combinedStatePath=New-KmcRunTransactionState -Lock $lock -Mode $(if($isSaveBacked){'save-backed-v3-suite'}else{'no-save-v1'}) `
        -LiveModsRoot $liveMods -SaveRoot $saveRoot -StateRoot $runtimeState -ModsBefore $beforeMods -SavesBefore $beforeSaves `
        -StartupSmoke:(-not $isSaveBacked -and (-not $BaseGameOnly -or $isCavalierPublic -or $isCavalierMinimal -or $isCavalierMinimalOwn -or $ordinaryProfile)) @startupBinding @suiteBinding
    if($isCavalierPublic){
        # Asked again in full, and from here on only what was read under the lock is used.
        $heldPublicSource=Get-KmcPublicAdmission $repoRoot $PackagePath $manifest ([string]$intake.requestedLayout.kingmakerInstallDir) $labRoot (Read-KmcWorkflowBudget $repoRoot (Get-KmcWorkflowBudgetId '')).Record $Scenario $PersistenceSourceRunId $ExpectedPersistenceSourceSha256 $RunId
        if((ConvertTo-Json $heldPublicSource -Depth 6 -Compress)-cne(ConvertTo-Json $cavalierPublicSource -Depth 6 -Compress)){throw 'The public producer changed before locked staging.'}
        $cavalierPublicSource=$heldPublicSource
        $profileRoot=New-KmcPublicRoot $lock $runtimeStaging $Scenario $manifest $cavalierPublicSource
        $isolatedSaves=Join-Path $profileRoot 'Saved Games'
        if($cavalierPublicLoads){$copySource=$cavalierPublicSource.path}
    }
    # Cavalier native milestone: the isolated-create run starts with ZERO input saves. Its own empty root (runtime-staging/
    # persistence-<runId>, empty Saved Games and Areas, owner.json binding run, token, scenario and package; no source save) is made
    # here under the lock, before the game starts; the game installs its save isolation over exactly this root at the empty menu.
    if($Scenario-cin@('cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin')){
        Assert-KmcNotReparsePoint $runtimeStaging 'runtime staging root'
        $isolatedRoot=Assert-KmcChildPath (Join-Path $runtimeStaging ('persistence-'+$actualRunId)) $runtimeStaging 'owned isolated campaign root'
        if(Test-Path -LiteralPath $isolatedRoot){throw 'The isolated campaign root already exists; refusing ambiguous ownership.'}
        [void][IO.Directory]::CreateDirectory($isolatedRoot)
        [void][IO.Directory]::CreateDirectory((Join-Path $isolatedRoot 'Saved Games'))
        [void][IO.Directory]::CreateDirectory((Join-Path $isolatedRoot 'Areas'))
        Assert-KmcNotReparsePoint $isolatedRoot 'owned isolated campaign root'
        Write-KmcJsonAtomic (Join-Path $isolatedRoot 'owner.json') ([ordered]@{runId=$actualRunId;transactionToken=[string]$lock.Token;scenario=$Scenario
            sourceSha256=$null;saveRoot=(Join-Path $isolatedRoot 'Saved Games');packageSha256=[string]$manifest.packageSha256;dllSha256=[string]$manifest.dllSha256;declaredOperations=@('native-new-game','first-autosave','builder-hire','manual-save')})
    }
    # The cold reload's own root: an ordinary copy (never a link) of the producer's verified Manual, re-proved under the lock.
    if($Scenario -cin @('cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent')){
        $currentColdSource=Get-KmcCavalierColdSource $labRoot (Read-KmcWorkflowBudget $repoRoot (Get-KmcWorkflowBudgetId '')).Record $PersistenceSourceRunId $ExpectedPersistenceSourceSha256 -SpentCheckpoint:($Scenario -ceq 'cavalier-challenge-reload') -ChargeCheckpoint:($Scenario -ceq 'cavalier-strike-cold') -PartyCheckpoint:($Scenario -ceq 'cavalier-party-cold') -OwnCheckpoint:($Scenario -ceq 'cavalier-own-cold') -ConsumerRunId $RunId
        if (Test-KmcBoundProducerRun $RunId) {
            Assert-KmcStrikeProducerPackage $labRoot $RunId $PersistenceSourceRunId $PackagePath $manifest
        }
        if((ConvertTo-Json $currentColdSource.request -Depth 6 -Compress)-cne(ConvertTo-Json $cavalierColdSource.request -Depth 6 -Compress)){throw 'The cold producer changed before locked staging.'}
        if($Scenario -ceq 'bearboar-cold'){Assert-KmcBearBoarSameSource $cavalierColdSource $currentColdSource}
        # Ordinary cold uses the identical candidate. The combat selection accepts only the verified foundation producer.
        if($Scenario -cin @('cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent')) { Assert-KmcCavalierCombatProducer $currentColdSource $RunId }
        # A recovery save may be an earlier build's: its writer was verified as it stands, and the root below names the build that loads it.
        elseif($Scenario -ceq 'bearboar-cold' -and (Test-KmcRecoverySave $actualRunId)){Write-Host ('Recovery save written by '+$currentColdSource.commit+' '+$currentColdSource.dllSha256)}
        elseif($currentColdSource.dllSha256-cne[string]$manifest.dllSha256-or$currentColdSource.commit-cne[string]$manifest.commit){throw 'The cold producer ran another candidate than this package.'}
        Assert-KmcNotReparsePoint $runtimeStaging 'runtime staging root'
        $coldRoot=Assert-KmcChildPath (Join-Path $runtimeStaging ('persistence-'+$actualRunId)) $runtimeStaging 'owned isolated cold root'
        if(Test-Path -LiteralPath $coldRoot){throw 'The isolated cold root already exists; refusing ambiguous ownership.'}
        [void][IO.Directory]::CreateDirectory((Join-Path $coldRoot 'Saved Games'))
        [void][IO.Directory]::CreateDirectory((Join-Path $coldRoot 'Areas'))
        Assert-KmcNotReparsePoint $coldRoot 'owned isolated cold root'
        $inputLeaf=if ($Scenario -ceq 'cavalier-strike-cold') { 'Manual_2_KMC_CAV_CHARGE.zks' } elseif ($Scenario -ceq 'cavalier-party-cold') { 'Manual_2_KMC_CAV_PARTY.zks' } elseif ($Scenario -ceq 'cavalier-own-cold') { $script:KmcOwnLeaf } elseif ($Scenario -ceq 'cavalier-challenge-reload') { 'Manual_2_KMC_CAV_SPENT.zks' } else { 'Manual_1_KMC_CAV.zks' }
        if ($Scenario -ceq 'bearboar-cold') { $inputLeaf = Get-KmcPlanSaveLeaf $actualRunId } elseif ($Scenario -ceq 'cavalier-plan') { $inputLeaf = Get-KmcPlanInputLeaf $actualRunId }
        if ($currentColdSource.request.manual.fileName -cne $inputLeaf) { throw 'Wrong verified Manual for locked staging.' }
        $coldCopy=Join-Path (Join-Path $coldRoot 'Saved Games') $inputLeaf
        Copy-Item -LiteralPath $currentColdSource.path -Destination $coldCopy
        $coldInfo=Get-Item -LiteralPath $coldCopy
        if($coldInfo.IsReadOnly){$coldInfo.IsReadOnly=$false}
        Assert-KmcNotHardLink $coldCopy 'isolated cold copy'
        if((Get-KmcSha256 $coldCopy)-cne$ExpectedPersistenceSourceSha256){throw 'The isolated cold copy differs from the pinned Manual.'}
        $coldOperations = @('native-menu-load')
        if ($Scenario -ceq 'cavalier-strike-save') { $coldOperations += 'charge-manual-save' }
        if ($Scenario -ceq 'cavalier-party-save') { $coldOperations += 'party-manual-save' }
        if ($Scenario -ceq 'cavalier-plan' -and (Test-KmcOwnWriter $actualRunId)) { $coldOperations += 'own-manual-save' }
        if ($Scenario -ceq 'cavalier-challenge-spent') { $coldOperations += 'spent-manual-save' }
        if ($Scenario -ceq 'cavalier-plan' -and (Test-KmcBearBoarWriter $actualRunId)) { $coldOperations += 'bearboar-manual-save' }
        $coldOwner = [ordered]@{runId=$actualRunId;transactionToken=[string]$lock.Token;scenario=$Scenario
            sourceSha256=$ExpectedPersistenceSourceSha256;producerRunId=$PersistenceSourceRunId;saveRoot=(Join-Path $coldRoot 'Saved Games')
            packageSha256=[string]$manifest.packageSha256;dllSha256=[string]$manifest.dllSha256;declaredOperations=$coldOperations}
        # The pair and the build as the producer was read again under the lock: the game compares both with its request before it loads.
        if ($Scenario -ceq 'bearboar-cold') { $coldOwner['commit'] = $(if (Test-KmcRecoverySave $actualRunId) { [string]$manifest.commit } else { [string]$currentColdSource.commit }); $coldOwner['producerCommit'] = [string]$currentColdSource.commit; $coldOwner['pair'] = $currentColdSource.pair }
        Write-KmcJsonAtomic (Join-Path $coldRoot 'owner.json') $coldOwner
    }
    if($isSaveBacked){
        [void](Assert-KmcRuntimeLockOwner $lock)
        Assert-KmcNoGameProcesses
        Assert-KmcSaveMetadataInventoriesEqual `
            -Before $beforeSaves `
            -After (Get-KmcSaveMetadataInventory $saveRoot) `
            -Description 'runtime immediate pre-save-transaction metadata'
        [void](Enter-KmcWorkingSaveTransaction -Lock $lock -Pair $lockedPair -SaveRoot $saveRoot -StateRoot $runtimeState -BackupRoot $runtimeBackups -StagingRoot $runtimeStaging -Scenario $Scenario)
        if($isNormalPlayer-or$Scenario -cin @('chunk7-stock-mammoth-fixture-preparation','chunk7-small-fixture-preparation','chunk7-assisted-cold-inventory','chunk7-assisted-fixture-preparation','chunk7-owned-two-pair-campaign','chunk7-cumulative-acquisition','chunk7-acquired-manual-derivative','chunk7-manual-derived-acquisition','chunk7-bootstrap-manual-seed','chunk7-bootstrap-cold-inventory','chunk7-native-main-bootstrap','chunk7-native-progression','chunk7-small-profile-calibration','chunk7-ordinary-field-admission','chunk7-ordinary-acquisition','chunk7-persistence-save','chunk7-persistence-load','persistence-isolation','persistence-p07-save','persistence-p07-load','persistence-p01-save','persistence-p01-load','persistence-p02-save','persistence-p02-load','persistence-p03-save','persistence-p03-load','persistence-p04-save','persistence-p04-load','persistence-p05-save','persistence-p05-load','persistence-p06-load')){
            $profileRoot=Assert-KmcChildPath (Join-Path $runtimeStaging ('persistence-'+$actualRunId)) $runtimeStaging 'owned persistence profile'
            if(Test-Path -LiteralPath $profileRoot){throw 'Persistence profile already exists; refusing ambiguous ownership.'}
            [void][IO.Directory]::CreateDirectory($profileRoot)
            $isolatedSaves=Join-Path $profileRoot 'Saved Games'
            [void][IO.Directory]::CreateDirectory($isolatedSaves)
            [void][IO.Directory]::CreateDirectory((Join-Path $profileRoot 'Areas'))
            $copySource=$lockedWorkingPath
            $copyDescriptor=$fixturePayload.working
            if($OwnerStockRemoval-and$Scenario-ceq'persistence-p07-save'){
                $currentStockRemovalSource=Get-KmcOwnerStockRemovalSource $fixturePayload
                if((ConvertTo-KmcChunk7Canonical $currentStockRemovalSource)-cne(ConvertTo-KmcChunk7Canonical $ownerStockRemovalSource)){throw 'Stock Mammoth producer changed before locked staging.'}
                $copySource=$currentStockRemovalSource.path;$copyDescriptor=$currentStockRemovalSource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif($isNormalPlayer){
                $currentNormalPlayerSource=Get-KmcRunNormalPlayerSource
                if((ConvertTo-KmcChunk7Canonical $currentNormalPlayerSource)-cne(ConvertTo-KmcChunk7Canonical $normalPlayerSource)){throw 'Normal-player fixture source changed before locked staging.'}
                $copySource=$currentNormalPlayerSource.path;$copyDescriptor=$currentNormalPlayerSource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif(Test-KmcChunk7OwnedPairsScenario $Scenario){
                $copySource=$ownedPairsSource.path;$copyDescriptor=$ownedPairsSource.descriptor
                if($PersistenceCase-ceq'owned-schema1-resave-manual'){
                    # Mutation is confined to a fresh project-owned derivative,
                    # only after ShouldProcess and current lock qualification.
                    $ownedSchema1Derivative=New-KmcOwnedSchema1Input $ownedPairsSource $request.ownedPairs $fixturePayload $manifest $lock -CandidateArtifact $candidateArtifact
                    $copySource=$ownedSchema1Derivative.path;$copyDescriptor=$ownedSchema1Derivative.descriptor
                    $request['schema1DerivationSha256']=$ownedSchema1Derivative.receiptSha256
                }elseif(Test-KmcOwnedSchema2ColdRequest ([pscustomobject]$request)){
                    $ownedSchema2Derivative=New-KmcOwnedSchema2Input $ownedPairsSource $request.ownedPairs $fixturePayload $manifest $lock -CandidateArtifact $candidateArtifact
                    $copySource=$ownedSchema2Derivative.path;$copyDescriptor=$ownedSchema2Derivative.descriptor
                    $request['schema2DerivationSha256']=$ownedSchema2Derivative.receiptSha256
                }
                $request['persistenceLoad']=$copyDescriptor
                if(Test-KmcChunk7LoadRefusal ([pscustomobject]$request)){
                    $ownedLoadRefusalDerivative=New-KmcChunk7LoadRefusalInput $ownedPairsSource $request.ownedPairs $PersistenceCase $fixturePayload $manifest $lock -CandidateArtifact $candidateArtifact
                    $request['persistenceAlternate']=$ownedLoadRefusalDerivative.descriptor
                    $request['loadRefusalDerivationSha256']=$ownedLoadRefusalDerivative.receiptSha256
                }
            }elseif(Test-KmcChunk7SmallScenario $Scenario){
                $copySource=$smallSource.path;$copyDescriptor=$smallSource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif(Test-KmcChunk7ProgressionScenario $Scenario){
                $copySource=$progressionSource.path;$copyDescriptor=$progressionSource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif(Test-KmcChunk7SmallFixtureScenario $Scenario){
                $copySource=$smallFixtureSource.path;$copyDescriptor=$smallFixtureSource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif(Test-KmcChunk7StockMammothFixtureScenario $Scenario){
                $copySource=$stockMammothFixtureSource.path;$copyDescriptor=$stockMammothFixtureSource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif(Test-KmcChunk7AcquiredManualScenario $Scenario){
                $copySource=$acquiredManualSource.path;$copyDescriptor=$acquiredManualSource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif(Test-KmcChunk7ManualDerivedScenario $Scenario){
                $copySource=$manualDerivedSource.path;$copyDescriptor=$manualDerivedSource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif(Test-KmcChunk7CumulativeScenario $Scenario){
                $copySource=$cumulativeAcquisitionSource.path;$copyDescriptor=$cumulativeAcquisitionSource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif(Test-KmcChunk7ManualSeedScenario $Scenario){
                $copySource=$manualSeedSource.path;$copyDescriptor=$manualSeedSource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif(Test-KmcChunk7AssistedColdInventoryScenario $Scenario){
                $copySource=$assistedColdSource.path;$copyDescriptor=$assistedColdSource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif(Test-KmcChunk7BootstrapInventoryScenario $Scenario){
                $copySource=$bootstrapInventorySource.path;$copyDescriptor=$bootstrapInventorySource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif(Test-KmcChunk7FieldScenario $Scenario){
                $copySource=$fieldSource.path;$copyDescriptor=$fieldSource.descriptor
                $request['persistenceLoad']=$copyDescriptor
            }elseif($Scenario -cin @('chunk7-persistence-load','persistence-p07-load','persistence-p01-load','persistence-p02-load','persistence-p03-load','persistence-p04-load','persistence-p05-load','persistence-p06-load')){
                $sourceCase=if($Scenario-ceq'persistence-p07-load'){$PersistenceCase}elseif($Scenario-ceq'persistence-p05-load'){if($PersistenceCase-ceq'manual-renamed'){'manual'}else{$PersistenceCase}}elseif($Scenario-ceq'persistence-p04-load'-or($Scenario-ceq'persistence-p03-load'-and$PersistenceCase-cin @('condition','condition-preparing','suspended'))){$PersistenceCase}else{$null}
                $source=if($Scenario-ceq'chunk7-persistence-load'-and$PersistenceCase-ceq'legacy-schema1-resave-manual'){
                    New-KmcChunk7Schema1Input $PersistenceSourceRunId $ExpectedPersistenceSourceSha256 $fixturePayload
                }elseif($Scenario-ceq'chunk7-persistence-load'){
                    Get-KmcChunk7PersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceSourceSha256 -Fixture $fixturePayload -Case $PersistenceCase -ExpectedDllSha256 $request.dllSha256 -ExpectedCommit $request.commit -AreaTarget $(if($PersistenceCase-ceq'multi-area-autosave'){$request.persistenceAreaTarget}else{$null})
                }elseif($Scenario-ceq'persistence-p06-load'){
                    Get-KmcPersistenceValidationSource $PersistenceSourceRunId $ExpectedPersistenceSourceSha256 $fixturePayload -Case $PersistenceCase
                }elseif($null-eq$sourceCase){Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceSourceSha256 -Fixture $fixturePayload}
                elseif($sourceCase-ceq'area-dungeon-entry-auto'){
                    # F4: the dungeon entry's one after-entry Auto, from its own completed PASS producer, committed on the floor.
                    Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceSourceSha256 -Fixture $fixturePayload -NativeCase area-dungeon-entry -ArtifactRole transition-auto -ExpectedArea '9d1278a2f599b2a4daab53abdfe88d2e'
                }
                elseif($sourceCase-cin @('area-cross-entry-auto','area-cross-exit-auto')){
                    # The transition autosave, selected by its producing run's
                    # own case and by the area that mode actually committed in:
                    # the destination for AfterEntry, the departure for BeforeExit.
                    $producing=if($sourceCase-ceq'area-cross-entry-auto'){'area-cross-entry'}else{'area-cross-exit'}
                    $committed=if($sourceCase-ceq'area-cross-entry-auto'){$PersistenceAreaTargetArea}else{[string]$fixturePayload.working.area}
                    Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceSourceSha256 -Fixture $fixturePayload -NativeCase $producing -ArtifactRole transition-auto -ExpectedArea $committed
                }
                elseif($sourceCase-cin @('area-cross-entry','area-cross-exit')){Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceSourceSha256 -Fixture $fixturePayload -NativeCase $sourceCase -ExpectedArea $PersistenceAreaTargetArea}
                elseif($sourceCase-ceq'mounted-charge-removal-no-dll'){
                    Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceSourceSha256 -Fixture $fixturePayload -NativeCase mounted-charge-removal -ArtifactRole cleanup-manual
                }
                elseif($sourceCase-cin @('absent-kmc','removal-no-dll')){
                    # The cleanup archive a prepare-removal run wrote, under its
                    # own name, is what the integration-absent process opens.
                    if($OwnerStockRemoval){Get-KmcOwnerStockCleanupSource $PersistenceSourceRunId $ExpectedPersistenceSourceSha256 $fixturePayload $manifest $ExpectedQualificationSuiteId $OwnerStockCleanupRunMapPath}
                    else{Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceSourceSha256 -Fixture $fixturePayload -NativeCase prepare-removal -ArtifactRole cleanup-manual}
                }
                elseif($sourceCase-ceq'rider-size-change'){
                    # The no-pair archive an eligibility run wrote, under its own name.
                    Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceSourceSha256 -Fixture $fixturePayload -NativeCase $sourceCase -ArtifactRole eligibility-manual
                }
                elseif($sourceCase-ceq'campaign-b'){
                    # Campaign B's own manual archive, under B's engine-minted identity.
                    Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceSourceSha256 -Fixture $fixturePayload -NativeCase campaign-b -ArtifactRole campaign-b-manual
                }
                elseif($sourceCase-cin @('rider-death','mount-death')){
                    # The no-pair archive a death run wrote, under its own name.
                    Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceSourceSha256 -Fixture $fixturePayload -NativeCase $sourceCase -ArtifactRole death-manual
                }
                elseif($UpgradeChain-and$Scenario-ceq'persistence-p05-load'-and$PersistenceCase-ceq'manual'){
                    # Sprint 1 UPG-01: the Manual the upgrade producer resaved after its cold load of the retained Quick.
                    Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceSourceSha256 -Fixture $fixturePayload -NativeCase quick -ArtifactRole upgrade-resave-manual
                }
                else{Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceSourceSha256 -Fixture $fixturePayload -NativeCase $sourceCase}
                $copySource=$source.path;$copyDescriptor=$source.descriptor
                # Copy the admitted immutable archive under one exact new leaf.
                # Only the destination descriptor changes; no archive/header rewrite.
                if($Scenario-ceq'persistence-p05-load'-and$PersistenceCase-ceq'manual-renamed'){
                    $copyDescriptor.fileName='Manual_811_KMC_RENAMED.zks'
                }
                if($Scenario-ceq'persistence-p06-load'){$copyDescriptor.fileName='Manual_300_KMC_P01.zks'}
                $request['persistenceLoad']=$copyDescriptor
                if($Scenario-ceq'chunk7-persistence-load'-and$PersistenceCase-ceq'legacy-schema1-resave-manual'){
                    $receiptPath=Join-Path $profileRoot 'validation-copy.json'
                    Copy-Item -LiteralPath $source.receiptPath -Destination $receiptPath
                    if((Get-KmcSha256 $receiptPath)-cne$source.receiptSha256){throw 'Schema-1 derivative provenance changed during staging.'}
                    $request['schema1DerivationSha256']=$source.receiptSha256
                }
                if($Scenario-ceq'persistence-p06-load'){
                    # Only the post-disposal failure case derives from the native
                    # area member; every other variant stays metadata-only.
                    $variant=if($PersistenceCase-ceq'failed-area-load'){
                        New-KmcPersistenceFailedAreaLoadCopy $PersistenceSourceRunId $ExpectedPersistenceSourceSha256 $fixturePayload
                    }else{
                        New-KmcPersistenceValidationCopy $PersistenceSourceRunId $ExpectedPersistenceSourceSha256 $fixturePayload -Case $PersistenceCase -ForeignSourceRunId $PersistenceForeignSourceRunId -ForeignSha256 $ExpectedPersistenceAlternateSha256
                    }
                    $secondPath=Join-Path $isolatedSaves $variant.descriptor.fileName
                    Copy-Item -LiteralPath $variant.path -Destination $secondPath
                    [IO.File]::SetLastWriteTimeUtc($secondPath,[IO.File]::GetLastWriteTimeUtc($variant.path))
                    if((Get-KmcSha256 $secondPath)-cne$variant.descriptor.sha256){throw 'Owned validation copy changed during intake.'}
                    $request['persistenceAlternate']=$variant.descriptor
                    Copy-Item -LiteralPath (Join-Path (Split-Path -Parent $variant.path) 'owner.json') -Destination (Join-Path $profileRoot 'validation-copy.json')
                }
                if($Scenario-ceq'persistence-p05-load'-and$PersistenceCase-ceq'alternating'){
                    $alternate=Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceAlternateSha256 -Fixture $fixturePayload -NativeCase alternating -Alternate
                    $secondPath=Join-Path $isolatedSaves $alternate.descriptor.fileName
                    Copy-Item -LiteralPath $alternate.path -Destination $secondPath
                    [IO.File]::SetLastWriteTimeUtc($secondPath,[IO.File]::GetLastWriteTimeUtc($alternate.path))
                    if((Get-KmcSha256 $secondPath)-cne$alternate.descriptor.sha256){throw 'Second exact owned archive changed during copy.'}
                    $request['persistenceAlternate']=$alternate.descriptor
                }
                if($Finalize2Controls-and$Scenario-ceq'persistence-p05-load'-and$PersistenceCase-ceq'manual'){
                    # F2: the same producer's removed-control Manual, opened read-only after the cold load of the first.
                    $removed=Get-KmcPersistenceSource -SourceRunId $PersistenceSourceRunId -ExpectedSha256 $ExpectedPersistenceAlternateSha256 -Fixture $fixturePayload -NativeCase quick -ArtifactRole upgrade-removed-manual
                    $secondPath=Join-Path $isolatedSaves $removed.descriptor.fileName
                    Copy-Item -LiteralPath $removed.path -Destination $secondPath
                    [IO.File]::SetLastWriteTimeUtc($secondPath,[IO.File]::GetLastWriteTimeUtc($removed.path))
                    if((Get-KmcSha256 $secondPath)-cne$removed.descriptor.sha256){throw 'The F2 removed-control archive changed during copy.'}
                    $request['persistenceAlternate']=$removed.descriptor
                }
            }elseif(-not [string]::IsNullOrEmpty($PersistenceSourceRunId)-or-not [string]::IsNullOrEmpty($ExpectedPersistenceSourceSha256)){
                throw 'Only the dedicated cold-load scenario may select an owned archive.'
            }
            $copiedFixture=Join-Path $isolatedSaves ([string]$copyDescriptor.fileName)
            Assert-KmcNotReparsePoint $copySource 'persistence fixture source'
            Assert-KmcNotHardLink $copySource 'persistence fixture source'
            Copy-Item -LiteralPath $copySource -Destination $copiedFixture
            # Copy-Item carries a read-only source attribute (the owner-seed master is
            # read-only) and SetLastWriteTimeUtc is then denied; the fresh run-owned copy
            # is an ordinary file. Only the copy's attribute changes; its bytes are
            # hash-verified below and the source is never modified.
            $copiedInfo=Get-Item -LiteralPath $copiedFixture
            if($copiedInfo.IsReadOnly){$copiedInfo.IsReadOnly=$false}
            [IO.File]::SetLastWriteTimeUtc($copiedFixture,([IO.File]::GetLastWriteTimeUtc($copySource)))
            if((Get-KmcSha256 $copiedFixture)-cne[string]$copyDescriptor.sha256){
                throw 'Copied persistence fixture bytes differ from the admitted Working fixture.'
            }
            $ownerRecord=[ordered]@{
                runId=$actualRunId;transactionToken=[string]$lock.Token;scenario=$Scenario;persistenceCase=$PersistenceCase
                sourceSha256=[string]$copyDescriptor.sha256;saveRoot=$isolatedSaves
            }
            if($UpgradeChain){$ownerRecord['upgradeChain']=$true}
            if($Finalize2Controls){$ownerRecord['finalize2Controls']=$true}
            if((Test-KmcChunk7OwnedPairsScenario $Scenario)-and$null-ne$ownedPairsSource.PSObject.Properties['existingAuto']){
                # Sprint 1 (SAVE-02): the admitted pre-existing Auto slot, copied beside the Manual input
                # under its own leaf so the genuine AfterEntry autosave overwrites it. Fixture preparation
                # only: never loaded, relabelled or edited; its bytes are pinned by the selection.
                $existing=$ownedPairsSource.existingAuto;$existingAutoCopy=Join-Path $isolatedSaves ([string]$existing.descriptor.fileName)
                if(Test-Path -LiteralPath $existingAutoCopy){throw 'The pre-existing Auto slot leaf already exists in the isolated root.'}
                Assert-KmcNotReparsePoint $existing.path 'pre-existing Auto source'
                Assert-KmcNotHardLink $existing.path 'pre-existing Auto source'
                Copy-Item -LiteralPath $existing.path -Destination $existingAutoCopy
                $existingInfo=Get-Item -LiteralPath $existingAutoCopy
                if($existingInfo.IsReadOnly){$existingInfo.IsReadOnly=$false}
                [IO.File]::SetLastWriteTimeUtc($existingAutoCopy,([IO.File]::GetLastWriteTimeUtc($existing.path)))
                if((Get-KmcSha256 $existingAutoCopy)-cne[string]$existing.descriptor.sha256-or[string]$existing.descriptor.sha256-cne[string]$request.ownedPairs.existingAutoSha256){
                    throw 'Copied pre-existing Auto bytes differ from the admitted pin.'
                }
                $ownerRecord['existingAutoSha256']=[string]$existing.descriptor.sha256
            }
            Write-KmcJsonAtomic (Join-Path $profileRoot 'owner.json') $ownerRecord
            if(Test-KmcChunk7SmallScenario $Scenario){if(Test-KmcChunk7SmallF09Case $request.smallCalibration){Copy-KmcChunk7SmallF09SourceArtifact $smallSource $profileRoot $lock}elseif(Test-KmcChunk7SmallManualCase $request.smallCalibration){Copy-KmcChunk7SmallManualSourceArtifact $smallSource $profileRoot $lock}else{Copy-KmcChunk7FieldSourceArtifact $smallSource $profileRoot $lock}}
            if(Test-KmcChunk7ProgressionScenario $Scenario){Copy-KmcChunk7ProgressionInputs $progressionSource $profileRoot $lock}
            if(Test-KmcChunk7FieldScenario $Scenario){Copy-KmcChunk7FieldSourceArtifact $fieldSource $profileRoot $lock}
            if(Test-KmcChunk7OwnedPairsScenario $Scenario){
                if($PersistenceCase-ceq'owned-schema1-resave-manual'){Copy-KmcOwnedSchema1Inputs $ownedPairsSource $ownedSchema1Derivative $profileRoot $lock $request}
                elseif(Test-KmcOwnedSchema2ColdRequest ([pscustomobject]$request)){Copy-KmcOwnedSchema2Inputs $ownedPairsSource $ownedSchema2Derivative $profileRoot $lock $request}
                else{Copy-KmcChunk7OwnedPairsSourceArtifact $ownedPairsSource $profileRoot $lock}
                if((Test-KmcChunk7OwnerSeedCurrentCheckpoint $PersistenceCase)-or(Test-KmcChunk7MigratableCombatCheckpointLoad ([pscustomobject]$request))){Copy-KmcChunk7OwnerSeedCheckpointParent $ownedPairsSource $profileRoot $lock ([pscustomobject]$request)}
                if(Test-KmcChunk7LoadRefusal ([pscustomobject]$request)){Copy-KmcChunk7LoadRefusalInputs $ownedLoadRefusalDerivative $profileRoot $lock $request}
            }
            if(Test-KmcChunk7SmallFixtureScenario $Scenario){[void](Copy-KmcChunk7SmallFixtureSource $smallFixtureSource $profileRoot $lock $request.smallFixture $fixturePayload $manifest)}
            if(Test-KmcChunk7StockMammothFixtureScenario $Scenario){[void](Copy-KmcChunk7StockMammothFixtureSource $stockMammothFixtureSource $profileRoot $lock $request.stockMammothFixture $fixturePayload $manifest)}
            if(Test-KmcChunk7AcquiredManualScenario $Scenario){Copy-KmcChunk7AcquiredManualSourceArtifact $acquiredManualSource $profileRoot $lock}
            if(Test-KmcChunk7ManualDerivedScenario $Scenario){Copy-KmcChunk7ManualDerivedSourceArtifact $manualDerivedSource $profileRoot $lock}
            if(Test-KmcChunk7CumulativeScenario $Scenario){if(Test-KmcAssistedCumulativeMode $request.cumulativeAcquisition){Copy-KmcAssistedCumulativeSourceArtifacts $cumulativeAcquisitionSource $profileRoot $lock $request.cumulativeAcquisition $fixturePayload $manifest}else{Copy-KmcChunk7CumulativeSourceArtifact $cumulativeAcquisitionSource $profileRoot $lock}}
            if(Test-KmcChunk7ManualSeedScenario $Scenario){Copy-KmcChunk7ManualSeedSourceArtifacts $manualSeedSource $profileRoot $lock}
            if(Test-KmcChunk7BootstrapInventoryScenario $Scenario){Copy-KmcChunk7BootstrapInventorySourceArtifact $bootstrapInventorySource $profileRoot $lock}
            if(Test-KmcChunk7AssistedColdInventoryScenario $Scenario){[void](Copy-KmcChunk7AssistedColdInventorySourceArtifact $assistedColdSource $profileRoot $lock $request.assistedColdInventory $fixturePayload $manifest)}
            if(Test-KmcChunk7OrdinaryScenario $Scenario){
                [void](Copy-KmcChunk7OrdinaryInventory $ordinaryInventorySource $profileRoot $lock)
            }
        }

    }
    $stageArguments=@{}
    if($BaseGameOnly){
        Assert-KmcBaseGameDependencyReceipt $baseGameDependencies -VerifyFiles
        $stageArguments['BaseGameDependencies']=$baseGameDependencies
        if($retainedDependencies.Count-ne0){$stageArguments['RetainedDependencies']=$retainedDependencies}
    }
    # Exactly two packages: KMC and the external normal-player observer.
    if($isNormalPlayer){$stageArguments['ObserverPackagePath']=$ObserverPackagePath}
    # u2/u3 lay the first install's exact KMC-folder runtime files under the staged package.
    if($upgradeCarry.Count-ne0){$stageArguments['KmcCarryFiles']=$upgradeCarry}
    $modsTransactionStatePath=Enter-KmcModsTransaction -Lock $lock -LiveModsRoot $liveMods -PackagePath $(if($isObserver){$ObserverPackagePath}elseif($upgradeLoad){$upgradePrevious.path}else{$PackagePath}) -StateRoot $runtimeState -BackupRoot $runtimeBackups -StagingRoot $runtimeStaging -StagingMode $(if($isNormalPlayer){'base-game-only-kmc-observer'}elseif($BaseGameOnly){'base-game-only-kmc'}elseif($isObserver){'live-clone-minus-kmc-plus-observer'}else{'live-clone-plus-kmc-overlay'}) @stageArguments
    if($isNormalPlayer){
        $coStagedState=Read-KmcJson $modsTransactionStatePath
        if([string]$coStagedState.observerPackageSha256-cne[string]$request.normalPlayer.observer.packageSha256-or[string]$coStagedState.observerPackageSha256-cne[string]$observerManifest.packageSha256){
            throw 'The staged observer package is not the declared observer package.'
        }
        if($null-ne$upgradeSection-and[string]$coStagedState.packageSha256-cne[string]$upgradeSection.stagedKmc.packageSha256){throw 'The staged KMC package is not the rehearsal step''s declared package.'}
    }
    if($F11NativeAllocationProbe){
        $f11RunRoot=Assert-KmcChildPath (Join-Path (Join-Path $runtimeStaging $actualRunId) 'f11-native-probe') $runtimeStaging 'F11 run-owned staging'
        if(Test-Path -LiteralPath $f11RunRoot){throw 'F11 run-owned staging already exists.'}
        New-Item -ItemType Directory -Path $f11RunRoot | Out-Null
        $f11Staged=Join-Path $f11RunRoot 'KmcF11AllocationProbe.dll'
        Copy-Item -LiteralPath $f11SourcePath -Destination $f11Staged
        Assert-KmcNotReparsePoint $f11Staged 'F11 staged helper'; Assert-KmcNotHardLink $f11Staged 'F11 staged helper'
        if((Get-KmcSha256 $f11SourcePath)-cne$f11HelperSha-or(Get-KmcSha256 $f11Staged)-cne$f11HelperSha){
            throw 'The F11 helper changed during its guarded run-owned copy.'
        }
    }
    if($BaseGameOnly){
        $baseGameStaged=$true
        $admissionReceipt=[ordered]@{schemaVersion=1;runId=$actualRunId;
            transactionToken=[string]$lock.Token;stagingMode=$(if($isNormalPlayer){'base-game-only-kmc-observer'}else{'base-game-only-kmc'});dependencies=$baseGameDependencies;
            transactionStatePath=$modsTransactionStatePath;stagedStateSha256=(Get-KmcSha256 $modsTransactionStatePath);
            nativeInventoryObserved=$false;nativeCompatibilityQualified=$false;
            runtimeLoaderProfile=$runtimeLoaderRecord}
        if($retainedDependencies.Count-ne0){$admissionReceipt['retainedDependencies']=@($retainedDependencies|ForEach-Object{[ordered]@{id=$_.id;version=$_.version;sourceRunId=$_.sourceRunId;dllName=$_.dllName;dllSha256=$_.dllSha256;digest=$_.digest;fileCount=$_.fileCount}})}
        Write-KmcJsonAtomic (Join-Path $evidenceRoot 'base-game-isolation-admission.json') $admissionReceipt
    }
    Write-KmcJsonAtomic $requestPath $request
    # The exact bytes the request reader validates are the ones pinned on the game's command line below.
    $validatedRequestHash=Get-KmcSha256 $requestPath
    & (Join-Path $repoRoot 'scripts\runtime\Test-RuntimeRequest.ps1') -RequestPath $requestPath -PackageManifestPath $packageManifestPath
    # The serialized file is the validated request shape; re-read it so every later reader receives the
    # same object tree the validators checked instead of the ordered dictionary used to build it.
    $request=Read-KmcJson $requestPath
    if($isNormalPlayer){
        # KMC receives no request at all; only the external observer is bound.
        Write-KmcJsonAtomic $observerRequestPath (New-KmcChunk7NormalPlayerObserverRequest $request ([string]$lock.Token) $evidenceRoot $profileRoot $liveMods $manifest)
    }
    if($isObserver){
        # What the observer process is bound to: the owned profile, the live Mods
        # root to prove empty of KMC, the prepared cleanup archive, and KMC's own
        # registered blueprint and Harmony identities to look for and not find.
        $observerRequest=[ordered]@{
            schemaVersion=1;runId=$actualRunId;transactionToken=[string]$lock.Token;evidenceRoot=$evidenceRoot
            profileRoot=$profileRoot;modsRoot=$liveMods;kmcModId='KingmakerMountedCombat';observerModId='KmcRemovalObserver'
            kmcHarmonyIds=@('KingmakerMountedCombat.Feasibility','KingmakerMountedCombat.PersistenceIsolation','KingmakerMountedCombat.Diagnostics.QueuedMountWindow','KingmakerMountedCombat.Diagnostics.ActorAllocation','KingmakerMountedCombat.Diagnostics.OrdinaryAttackTrace')
            archive=$(if($isCavalierAbsent){$request.cavalierCold.manual}else{$request.persistenceLoad})
            kmcBlueprintGuids=@('4016c7db400ab721ff125aef9e65e202','7db7c50677e39f09feef56f3831fc723','98e651899e6278d938de77af1d69bd32','6874a165bf8bda3531ee4e2abc10c899','f053faad986631688defa003cd7bda0e','3af2b81f4d72bbb30501fa730fcdf36e','27364df661b3c121eabb97a31aa73a83','f88a50d6fdbebbd709c3e323d2f52f5e','d79eaec224a7a832e738eb81baef9d49','26151090ad4744ea96dbb7e0537a4a7f')
            mammothBlueprintGuid='e7aa96d15a45238438ae4cfb476f6bb9'
            candidate=[ordered]@{commit=[string]$manifest.commit;productVersion=[string]$manifest.version;dllSha256=[string]$manifest.dllSha256;dllMvid=[string]$manifest.dllMvid}
            observer=[ordered]@{version=[string]$observerManifest.version;packageSha256=[string]$observerManifest.packageSha256;dllSha256=[string]$observerManifest.dllSha256;dllMvid=[string]$observerManifest.dllMvid}
            timeoutSeconds=300
        }
        if($isCavalierAbsent){
            # Every identity the removed build registers, as that build itself listed them in its removal run.
            $observerRequest.kmcBlueprintGuids=@($cavalierPublicSource.registered)
            $observerRequest.cavalier=Get-KmcPublicObserver $labRoot $cavalierPublicSource
        }
        if($PersistenceCase-ceq'mounted-charge-removal-no-dll'){
            $observerRequest.schemaVersion=2
            $observerRequest.chargeSource=Get-KmcChargeRemovalSourceProof $PersistenceSourceRunId $ExpectedPersistenceSourceSha256 $request.commit $request.dllSha256
        }
        Write-KmcJsonAtomic $observerRequestPath $observerRequest
    }
    $orchestration=[ordered]@{
        schemaVersion=2;runId=$actualRunId;scenario=$Scenario;status='IN PROGRESS';stage='transactions-staged';
        startedAtUtc=$startedAt.ToString('o');steamSafety=$steamSafety;combinedTransactionState=$combinedStatePath;
        protectedSaveDigestBefore=$beforeSaves.digest;liveModsDigestBefore=$beforeMods.digest;saveBacked=$isSaveBacked;
        runtimeLoaderProfile=$runtimeLoaderRecord
    }
    Write-KmcJsonAtomic $orchestrationPath $orchestration
    Assert-KmcNoGameProcesses
    $requestHash=Get-KmcSha256 $requestPath
    if($requestHash-cne$validatedRequestHash){throw 'The runtime request changed after its validation.'}
    $arguments=if($isObserver-or$isNormalPlayer){
        # No KMC arguments at all: even a stray KMC assembly would stay inert.
        @('-applaunch','640820','-kmcObserverRequest',('"'+$observerRequestPath+'"'),'-kmcObserverToken',[string]$lock.Token,'-kmcObserverRequestSha256',(Get-KmcSha256 $observerRequestPath))
    }else{@('-applaunch','640820','-kmcRuntimeRequest',('"'+$requestPath+'"'),'-kmcRuntimeToken',[string]$lock.Token,'-kmcRuntimeRequestSha256',$requestHash)}
    # Re-admission immediately before the game starts: lock and staging time is inside the
    # accounted interval. A refusal here propagates to this transaction's finally block, which
    # restores the staged installation normally; a game or save worker is never interrupted.
    Assert-KmcWorkflowStepAdmission -RepoRoot $repoRoot -Admission $workflowAdmission -StepName ('game launch '+$workflowBatchKey) -EstimatedSeconds $TimeoutSeconds
    $workflowLaunchStarted=[DateTime]::UtcNow
    # The Cavalier's lab-only publication is authorized only while this launcher runs this transaction: the run's id, token,
    # this launcher's process id and start time, written just before the game starts and deleted as soon as settlement begins.
    if($isCavalierPublic-or[string]$Scenario -cin @('cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin','cavalier-demanding-overlap','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-party-save','cavalier-plan') -or ($Scenario -ceq 'cavalier-strike-dual' -and $actualRunId -ceq 'cav02-strike-dual-01')){
        # A file left by an earlier run is moved aside (its bytes preserved), never deleted unverified.
        if(Test-Path -LiteralPath $cavalierAuthorizationPath){Move-Item -LiteralPath $cavalierAuthorizationPath -Destination ($cavalierAuthorizationPath+'.preserved-'+$actualRunId) -Force}
        Write-KmcJsonAtomic $cavalierAuthorizationPath ([ordered]@{schemaVersion=1;runId=$actualRunId;token=[string]$lock.Token;launcherProcessId=$PID;launcherStartedAtUtc=(Get-Process -Id $PID).StartTime.ToUniversalTime().ToString('o')})
        # The launch phase itself: held open with write access until settlement begins (closing a handle cannot fail).
        $cavalierAuthorizationIssued=$true
        $cavalierLiveStream=[IO.File]::Open($cavalierLivePath,[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::Read)
        $cavalierLiveCreated=$true
    } elseif ($markColdPhase -or $passageColdPhase -or $recoveryColdPhase) {
        $cavalierLiveStream=New-KmcActiveColdPhase $runtimeState $Scenario $actualRunId
        $cavalierLiveCreated=$true
    } elseif ($lionColdPhase) {
        # Same immediate revocation on failure and settlement. No publication token.
        $cavalierLiveStream=New-KmcLionLaunchPhase $runtimeState $Scenario $actualRunId
        $cavalierLiveCreated=$true
    }
    $startSteam = { [void](Start-Process -FilePath $SteamPath -ArgumentList $arguments -WindowStyle Hidden -PassThru) }
    Invoke-KmcFinalizeF1GameStart -RepoRoot $repoRoot -Admission $workflowAdmission -StartGame {
        if ($isCavalierDisplay) {
            $cavalierDisplay.receiptHash = Invoke-KmcCavalierDisplayStartRefreshed $cavalierDisplay.preflight $lock $profileSnapshot $cavalierDisplay.snapshotPath $requestPath $requestHash $startSteam
        } else { & $startSteam }
    }
    $launchIssued=$true
    $launchDeadline=[DateTimeOffset]::UtcNow.AddSeconds(60)
    while([DateTimeOffset]::UtcNow-lt$launchDeadline-and$null-eq$process){
        if(@(Get-KmcSuspiciousWindows).Count-ne0){throw 'Unexpected Steam/account UI appeared during launch.'}
        $new=@(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue)
        if($new.Count-gt1){throw 'More than one Kingmaker process appeared.'}
        if($new.Count-eq1){$process=$new[0];break}
        Start-Sleep -Milliseconds 250
    }
    if($null-eq$process){throw 'Steam launch was issued but no uniquely attributable Kingmaker process appeared; restoration is intentionally blocked pending recovery.'}
    $capturedProcessPath=$null
    $capturedProcessStartedAtUtc=$null
    while([DateTimeOffset]::UtcNow-lt$launchDeadline-and[string]::IsNullOrWhiteSpace($capturedProcessPath)){
        $process.Refresh()
        if($process.HasExited){throw 'Captured Kingmaker process exited before its identity metadata became available.'}
        try{
            $candidateProcessPath=[string]$process.Path
            $candidateProcessStartedAtUtc=$process.StartTime.ToUniversalTime()
            if(-not[string]::IsNullOrWhiteSpace($candidateProcessPath)){
                $capturedProcessPath=$candidateProcessPath
                $capturedProcessStartedAtUtc=$candidateProcessStartedAtUtc
                break
            }
        }catch{}
        Start-Sleep -Milliseconds 100
    }
    if([string]::IsNullOrWhiteSpace($capturedProcessPath)-or$null-eq$capturedProcessStartedAtUtc){
        throw 'Captured Kingmaker process identity metadata did not become available within the existing launch deadline.'
    }
    if(-not[string]::Equals($capturedProcessPath,[IO.Path]::GetFullPath($gameExecutable),[StringComparison]::OrdinalIgnoreCase)-or
        (Get-KmcSha256 $capturedProcessPath)-cne$expectedGameExecutableHash-or
        $capturedProcessStartedAtUtc-lt$startedAt.UtcDateTime.AddSeconds(-5)){
        throw 'Captured Kingmaker process identity/path/hash/start time is unexpected.'
    }
    $orchestration.stage=if($isManualReview){'waiting-for-manual-review-ready'}else{'waiting-for-game-result'}
    if ($cavalierDisplay.receiptHash) { $orchestration['cavalierDisplayReceiptSha256'] = $cavalierDisplay.receiptHash }
    $orchestration['kingmakerProcessId']=$process.Id
    Write-KmcJsonAtomic $orchestrationPath $orchestration
    $cavalierDisplay.attributedReceiptHash = $cavalierDisplay.receiptHash
    $deadline=[DateTimeOffset]::UtcNow.AddSeconds($TimeoutSeconds)
    if($isManualReview){
        while(-not(Test-Path -LiteralPath $manualReadyPath -PathType Leaf)){
            if(Test-Path -LiteralPath $manualFailurePath -PathType Leaf){
                $failure=Read-KmcJson $manualFailurePath
                throw 'Kingmaker rejected the manual review before READY: '+[string]$failure.reason
            }
            $process.Refresh()
            if($process.HasExited){$processExited=$true;throw 'Kingmaker exited before committing manual-review READY evidence.'}
            $all=@(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue)
            if($all.Count-ne1-or$all[0].Id-ne$process.Id){throw 'Kingmaker process attribution changed before manual-review READY.'}
            if(@(Get-KmcSuspiciousWindows).Count-ne0){throw 'Unexpected Steam/account UI appeared before manual-review READY.'}
            if([DateTimeOffset]::UtcNow-ge$deadline){throw 'Manual-review READY timed out; Kingmaker is intentionally left running and restoration is blocked.'}
            Start-Sleep -Milliseconds 250
        }
        & (Join-Path $repoRoot 'scripts\runtime\Test-KmcManualReviewReady.ps1') `
            -ReadyPath $manualReadyPath -RequestPath $requestPath -PackageManifestPath $packageManifestPath `
            -ExpectedProcessId $process.Id -NotBeforeUtc $startedAt
        $manualReady=Read-KmcJson $manualReadyPath
        $manualReadyHash=Get-KmcSha256 $manualReadyPath
        $manualReviewReady=$true
        $gamePassed=$true
        $orchestration.stage='manual-review-ready'
        $orchestration|Add-Member manualReviewReadySha256 $manualReadyHash -Force
        Write-KmcJsonAtomic $orchestrationPath $orchestration
        Write-Host 'KMC MANUAL VISUAL REVIEW READY.'
        Write-Host 'Review only presentation, selection, UI, camera, movement, and mount/dismount behavior. Do not save, load, enter combat, change area, or interrupt this launcher.'
        Write-Host 'Exit Kingmaker normally when review is complete; this launcher will then restore Working and Mods exactly.'
        $suspiciousReported=$false
        $attributionReported=$false
        while(-not$processExited){
            if(-not$manualFailureObserved-and(Test-Path -LiteralPath $manualFailurePath -PathType Leaf)){
                $failure=Read-KmcJson $manualFailurePath
                Assert-KmcExactProperties $failure @('schemaVersion','evidenceKind','runId','scenario','status','transactionToken','failedAtUtc','processId','reason') 'manual review failure evidence'
                if([int]$failure.schemaVersion-ne1-or[string]$failure.evidenceKind-cne'manual-visual-review-failure'-or
                    [string]$failure.runId-cne$actualRunId-or[string]$failure.scenario-cne$Scenario-or
                    [string]$failure.status-cne'FAIL'-or[string]$failure.transactionToken-cne[string]$lock.Token-or
                    [int]$failure.processId-ne$process.Id-or[string]::IsNullOrWhiteSpace([string]$failure.reason)){
                    $errors.Add('Manual review failure evidence identity is invalid.')
                }else{$errors.Add('Manual review failed closed: '+[string]$failure.reason)}
                $manualFailureObserved=$true
                $gamePassed=$false
            }
            $process.Refresh()
            if($process.HasExited){$processExited=$true;break}
            $all=@(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue)
            if(-not$attributionReported-and($all.Count-ne1-or$all[0].Id-ne$process.Id)){
                $errors.Add('Kingmaker process attribution changed during manual review; no automated action was taken while a game process remained open.')
                $attributionReported=$true
                $gamePassed=$false
                Write-Warning 'Kingmaker process attribution changed. Close every Kingmaker process normally so guarded restoration can proceed.'
            }
            if(-not$suspiciousReported-and@(Get-KmcSuspiciousWindows).Count-ne0){
                $errors.Add('Unexpected Steam/account UI appeared during manual review; no further automated action was taken while Kingmaker remained open.')
                $suspiciousReported=$true
                $gamePassed=$false
                Write-Warning 'Unexpected Steam/account UI observed. Close Kingmaker normally so guarded restoration can proceed.'
            }
            Start-Sleep -Milliseconds 250
        }
    }
    else{
        $awaitedResultPath=if($isObserver-or$isNormalPlayer){$observerResultPath}else{$gameResultPath}
        while(-not(Test-Path -LiteralPath $awaitedResultPath -PathType Leaf)){
            $process.Refresh()
            if($process.HasExited){$processExited=$true;throw 'Kingmaker exited before committing its atomic game result.'}
            $all=@(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue)
            if($all.Count-ne1-or$all[0].Id-ne$process.Id){throw 'Kingmaker process attribution changed during the run.'}
            if(([DateTime]::UtcNow-$workflowHeartbeatAt).TotalSeconds-ge60){try{Update-KmcWorkflowEntry -RepoRoot $repoRoot -Admission $workflowAdmission}catch{};$workflowHeartbeatAt=[DateTime]::UtcNow}
            if(@(Get-KmcSuspiciousWindows).Count-ne0){throw 'Unexpected Steam/account UI appeared during the run.'}
            if([DateTimeOffset]::UtcNow-ge$deadline){throw 'Runtime game result timed out; Kingmaker is intentionally left running and restoration is blocked.'}
            Start-Sleep -Milliseconds 250
        }
        # Measured launch-to-result duration of this selection, for later planning estimates.
        try{Update-KmcWorkflowEntry -RepoRoot $repoRoot -Admission $workflowAdmission -StepName ('native launch '+$workflowBatchKey) -StepSeconds ([DateTime]::UtcNow-$workflowLaunchStarted).TotalSeconds}catch{}
        if($isNormalPlayer){
            & (Join-Path $repoRoot 'scripts\runtime\Test-KmcNormalPlayerResult.ps1') -ObserverResultPath $observerResultPath -RequestPath $requestPath -ObserverRequestPath $observerRequestPath -GameResultPath $gameResultPath -ExpectedProcessId $process.Id -NotBeforeUtc $startedAt
            $gameResultHash=Get-KmcSha256 $gameResultPath
        }elseif($isObserver){
            # The observer's own result is validated against the request, the
            # observer binding and the archive bytes on disk, then composed into
            # the run's game-result record; KMC wrote nothing in this process.
            & (Join-Path $repoRoot 'scripts\runtime\Test-KmcObserverResult.ps1') -ObserverResultPath $observerResultPath -RequestPath $requestPath -ObserverRequestPath $observerRequestPath -GameResultPath $gameResultPath -ExpectedProcessId $process.Id -NotBeforeUtc $startedAt -SourceArchivePath $copySource
            $gameResultHash=Get-KmcSha256 $gameResultPath
        }else{
            $candidateHash=Get-KmcSha256 $gameResultPath
            $gameResultHash=$candidateHash
            & (Join-Path $repoRoot 'scripts\runtime\Test-RuntimeGameResult.ps1') -GameResultPath $gameResultPath -RequestPath $requestPath -FingerprintPath $fingerprintPath -RuntimeLoaderProfile $runtimeLoaderProfile -ExpectedProcessId $process.Id -NotBeforeUtc $startedAt -VerifyLiveWorkingIdentity -PackagePath $PackagePath -ExpectedLiveWorkingPath $lockedWorkingPath
        }
        $validatedGameResult=Read-KmcJson $gameResultPath
        $gamePassed=[string]$validatedGameResult.status -ceq 'PASS'
        if($isNormalPlayer){
            # KMC writes no loader inventory without a request. The observer proves exactly
            # two active UMM entries and both assembly identities, not the complete loaded-
            # assembly inventory, so no native inventory is claimed for this mode.
            $baseGameNativeInventoryObserved=$false
            $baseGameNativeInventorySha256=$null
        }elseif($BaseGameOnly){
            $inventoryManifestPath=Join-Path $evidenceRoot 'runtime-artifacts.json'
            if($isSaveBacked-and(Get-KmcSha256 $inventoryManifestPath)-cne$validatedGameResult.evidenceManifestSha256){throw 'Base-game inventory manifest is not the native result manifest.'}
            $inventoryManifest=Read-KmcJson $inventoryManifestPath
            $inventory=Read-KmcChunk7ManifestArtifact $request $inventoryManifest 'runtime-loader-inventory.json' 'runtime-loader-inventory'
            if($inventory.observations.processId-ne$process.Id){throw 'Loader inventory came from a different native process.'}
            Assert-KmcBaseGameNativeInventory $request $inventory $baseGameDependencies -RetainedDependencies $retainedDependencies -LoaderProfile $runtimeLoaderProfile
            $baseGameNativeInventoryObserved=$true
            $baseGameNativeInventorySha256=Get-KmcSha256 (Join-Path $evidenceRoot 'runtime-loader-inventory.json')
        }
        if($gamePassed-and(Test-KmcChunk7SmallScenario $Scenario)){
            if(Test-KmcChunk7SmallF09Case $request.smallCalibration){
                $verifiedSmallSource=Get-KmcChunk7SmallF09CalibrationSource $request.smallCalibration.fixtureSource $fixturePayload $manifest
                if((ConvertTo-KmcChunk7Canonical $verifiedSmallSource)-cne(ConvertTo-KmcChunk7Canonical $smallSource)-or
                   (Get-KmcSha256 (Join-Path $isolatedSaves $request.persistenceLoad.fileName))-cne$request.smallCalibration.fixtureSource.sourceArchiveSha256){throw 'Read-only F09 Small fixture source changed during the native process.'}
            }elseif(Test-KmcChunk7SmallManualCase $request.smallCalibration){
                $verifiedSmallSource=Get-KmcChunk7SmallManualSource $request.smallCalibration.manualSource $fixturePayload $manifest -Assisted:(Test-KmcChunk7SmallAssistedCase $request.smallCalibration) -CandidateArtifact $candidateArtifact
                if((ConvertTo-KmcChunk7Canonical $verifiedSmallSource)-cne(ConvertTo-KmcChunk7Canonical $smallSource)-or
                   (Get-KmcSha256 (Join-Path $isolatedSaves $request.persistenceLoad.fileName))-cne$request.smallCalibration.manualSource.sourceArchiveSha256){throw 'Read-only Small Manual source changed during the native process.'}
            }else{
                $verifiedSmallSource=Get-KmcChunk7FieldSource $request.smallCalibration.source $fixturePayload $manifest
                if((ConvertTo-KmcChunk7Canonical $verifiedSmallSource)-cne(ConvertTo-KmcChunk7Canonical $smallSource)-or
                   (Get-KmcSha256 (Join-Path $isolatedSaves 'Auto_1.zks'))-cne$request.smallCalibration.source.sourceArchiveSha256){throw 'Read-only Small calibration source changed during the native process.'}
            }
            $sourceArtifact=Read-KmcJson $smallSource.artifactPath
            $smallArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-small-calibration-evidence.json')
            if($sourceArtifact.observations.processId-eq$smallArtifact.observations.processId){throw 'Small calibration reused the acquisition process rather than cold loading.'}
            if((Test-KmcChunk7SmallManualCase $request.smallCalibration)-and(ConvertTo-KmcChunk7Canonical $sourceArtifact.observations)-cne(ConvertTo-KmcChunk7Canonical $smallArtifact.observations.source.acquiredManual)){throw 'Small Manual runtime source witness differs from the completely qualified artifact.'}
            if((Test-KmcChunk7SmallF09Case $request.smallCalibration)-and(ConvertTo-KmcChunk7Canonical $sourceArtifact.observations)-cne(ConvertTo-KmcChunk7Canonical $smallArtifact.observations.source.fixtureManual)){throw 'F09 Small runtime source witness differs from the qualified owner-seed producer.'}
        }
        if(Test-KmcChunk7AssistedFixtureScenario $Scenario){
            $verifiedAssistedInput=Read-KmcChunk7AssistedPreparationSelectionFile $assistedFixtureInput.path $actualRunId
            if($verifiedAssistedInput.sha256-cne$assistedFixtureInput.sha256){throw 'Assisted fixture selection changed during the native process.'}
            if($gamePassed){
                $assistedArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-assisted-fixture-evidence.json')
                Assert-KmcChunk7AssistedFixtureOutput $request $assistedArtifact
                Assert-KmcChunk7AssistedFixtureArchive $request $assistedArtifact
            }
        }
        if($gamePassed-and(Test-KmcChunk7NativeBootstrapScenario $Scenario)){
            $bootstrapArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-native-bootstrap-evidence.json')
            Assert-KmcChunk7NativeBootstrapOutput $request $bootstrapArtifact
        }
        if($gamePassed-and(Test-KmcChunk7ProgressionScenario $Scenario)){
            $verifiedProgressionSource=Get-KmcChunk7ProgressionSource $request.progression $fixturePayload $manifest -CandidateArtifact $candidateArtifact
            if((ConvertTo-KmcChunk7Canonical $verifiedProgressionSource)-cne(ConvertTo-KmcChunk7Canonical $progressionSource)-or
               (Get-KmcSha256 (Join-Path $isolatedSaves (Get-KmcChunk7ProgressionInputLeaf $request)))-cne$request.progression.sourceArchiveSha256){throw 'Native progression source/inventory changed during its cold process.'}
            $progressionArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-progression-evidence.json')
            if($progressionArtifact.observations.processId-eq$progressionSource.sourceProcessId){throw 'Progression did not cold-load its declared native source.'}
            Assert-KmcChunk7ProgressionNativeArchive $request $progressionArtifact
        }
        if($gamePassed-and(Test-KmcChunk7OwnedPairsScenario $Scenario)){
            $verifiedOwnedSource=Get-KmcChunk7OwnedPairsSource $request.ownedPairs $PersistenceCase $fixturePayload $manifest $(if($PersistenceCase-ceq'multi-area-autosave'-or(Test-KmcChunk7CapitalArrivalCase $PersistenceCase)){$request.persistenceAreaTarget}else{$null}) -CandidateArtifact $candidateArtifact
            if((ConvertTo-KmcChunk7Canonical $verifiedOwnedSource)-cne(ConvertTo-KmcChunk7Canonical $ownedPairsSource)){throw 'Inherited two-owner source lineage changed during native execution.'}
            $seedManualRun=Test-KmcChunk7OwnedPairsSeedManual ([pscustomobject]$request)
            if((Test-KmcChunk7OwnedPairsOwnerSeed ([pscustomobject]$request))-or(Test-KmcChunk7OwnedPairsOwnerSurfaceSpeed ([pscustomobject]$request))-or$seedManualRun){
                # Owner seed (exploration or Manual producer): the placed record is the honest seed-source record and the seed copy is never written.
                $seedRecord=Read-KmcJson (Join-Path $profileRoot 'owned-two-pair-source.json')
                if($seedRecord.kind-cne'kmc-owner-seed-source'-or$seedRecord.seedId-cne$request.ownedPairs.seedId-or$seedRecord.registrySha256-cne$verifiedOwnedSource.registrySha256-or
                    $seedRecord.producerAncestry-ne$false-or$seedRecord.nativeAuthorityGranted-ne$false-or
                    (Get-KmcSha256 (Join-Path $isolatedSaves $request.persistenceLoad.fileName))-cne$request.ownedPairs.seedSha256){throw 'Owner-seed source record or immutable native copy changed during execution.'}
            }elseif((Get-KmcSha256 (Join-Path $profileRoot 'owned-two-pair-source.json'))-cne$request.ownedPairs.sourceArtifactSha256-or
                (Get-KmcSha256 (Join-Path $isolatedSaves $request.persistenceLoad.fileName))-cne$request.persistenceLoad.sha256){throw 'Inherited source receipt or immutable native input changed during execution.'}
            if($request.ownedPairs.case-cin@('persistence-load','owner-seed-checkpoint-load')-and$PersistenceCase-ceq'multi-area-autosave'){
                $ownedColdArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-persistence-evidence.json')
                Assert-KmcChunk7OwnedAreaColdSource $verifiedOwnedSource $request $ownedColdArtifact
            }
            if(Test-KmcChunk7OwnedPairsSeedDerivedLoad ([pscustomobject]$request)){
                # Separate-process cold proof against the exact pinned producer receipt.
                $derivedColdArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-persistence-evidence.json')
                if((Get-KmcSha256 $verifiedOwnedSource.artifactPath)-cne$request.ownedPairs.sourceArtifactSha256){throw 'Owner-seed-derived producer receipt changed during the cold process.'}
                if(Test-KmcChunk7ManticoreManualCold ([pscustomobject]$request)){
                    Assert-KmcChunk7ManticoreManualColdSource ([pscustomobject]$request) (Read-KmcJson $verifiedOwnedSource.artifactPath) $derivedColdArtifact
                }else{
                    Assert-KmcChunk7OwnerSeedDerivedColdSource ([pscustomobject]$request) (Read-KmcJson $verifiedOwnedSource.artifactPath) $derivedColdArtifact
                }
            }
            if(Test-KmcChunk7OwnedPairsSeedCheckpointLoad ([pscustomobject]$request)){
                # Separate-process cold proof against the checkpoint producer's own recorded read-back.
                $checkpointColdArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-persistence-evidence.json')
                if((Get-KmcSha256 $verifiedOwnedSource.checkpointArtifactPath)-cne$request.ownedPairs.checkpointSourceArtifactSha256){throw 'Owner-seed checkpoint producer receipt changed during the cold process.'}
                if(Test-KmcChunk7MigratableCombatCheckpointLoad ([pscustomobject]$request)){
                    $stagedCheckpoint=Join-Path $profileRoot 'owner-seed-combat-checkpoint-parent.json'
                    Assert-KmcNotReparsePoint $stagedCheckpoint 'staged combat checkpoint parent'
                    Assert-KmcNotHardLink $stagedCheckpoint 'staged combat checkpoint parent'
                    if((Get-KmcSha256 $stagedCheckpoint)-cne$request.ownedPairs.checkpointSourceArtifactSha256){throw 'Staged combat checkpoint parent changed during the cold process.'}
                }
                Assert-KmcChunk7OwnerSeedCheckpointColdSource ([pscustomobject]$request) (Read-KmcJson $verifiedOwnedSource.checkpointArtifactPath) $checkpointColdArtifact
            }
            if((Test-KmcChunk7OwnedPairsSmallLoad ([pscustomobject]$request))-or(Test-KmcChunk7OwnedPairsMediumLoad ([pscustomobject]$request))){
                $paidColdArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-persistence-evidence.json')
                if((Get-KmcSha256 $verifiedOwnedSource.checkpointArtifactPath)-cne$request.ownedPairs.checkpointSourceArtifactSha256){throw 'Paid mounted checkpoint producer receipt changed during cold execution.'}
                Assert-KmcChunk7PaidMountedColdSource ([pscustomobject]$request) (Read-KmcJson $verifiedOwnedSource.checkpointArtifactPath) $paidColdArtifact
            }
            if(Test-KmcChunk7CapitalColdCase $PersistenceCase){
                # Row 59: separate-process proof against row 58's own read-back of the capital Manual.
                $capitalColdArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-persistence-evidence.json')
                if((Get-KmcSha256 $verifiedOwnedSource.checkpointArtifactPath)-cne$request.ownedPairs.checkpointSourceArtifactSha256){throw 'Capital-arrival producer receipt changed during the cold process.'}
                Assert-KmcChunk7CapitalColdSource ([pscustomobject]$request) (Read-KmcJson $verifiedOwnedSource.checkpointArtifactPath) $capitalColdArtifact
            }
            if(Test-KmcChunk7SixPairLoad ([pscustomobject]$request)){
                $sixColdArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-persistence-evidence.json')
                if((Get-KmcSha256 $verifiedOwnedSource.checkpointArtifactPath)-cne$request.ownedPairs.checkpointSourceArtifactSha256){throw 'Six-mounted Manual producer receipt changed during cold execution.'}
                Assert-KmcChunk7SixPairMountedColdSource ([pscustomobject]$request) (Read-KmcJson $verifiedOwnedSource.checkpointArtifactPath) $sixColdArtifact
            }
            $nativeLeaves=@(Get-ChildItem -LiteralPath $isolatedSaves -Filter '*.zks' -File|ForEach-Object Name)
            $writes=Get-KmcChunk7OwnedWriteCount $request
            if((Test-KmcChunk7OwnedPairsOwnerSeed ([pscustomobject]$request))-or(Test-KmcChunk7OwnedPairsOwnerSurfaceSpeed ([pscustomobject]$request))){
                # Owner seed: zero writes (the native game has no level-up autosave), so only the seed copy remains: no Auto_1 or any other entry.
                $allLeaves=@(Get-ChildItem -LiteralPath $isolatedSaves -Force|ForEach-Object Name)
                Assert-KmcChunk7OwnerSeedFinalSaveRoot ([pscustomobject]$request) $allLeaves
            }elseif($writes-eq0){Assert-KmcChunk7OwnedFinalSaveRoot ([pscustomobject]$request) @(Get-ChildItem -LiteralPath $isolatedSaves -Force|ForEach-Object Name) $null}
            if($writes-gt0-and-not(Test-KmcChunk7OwnedPairsOwnerSeed ([pscustomobject]$request))){
                # Exact exploration Manual producers publish their receipt in world evidence.
                $ownedArtifact=Read-KmcJson (Join-Path $evidenceRoot (Get-KmcChunk7OwnedWriteArtifactLeaf ([pscustomobject]$request)))
                if($PersistenceCase-ceq'owned-schema1-resave-manual'){Assert-KmcOwnedSchema1ColdSource $request $verifiedOwnedSource $ownedArtifact}
                if(Test-KmcOwnedSchema2ColdRequest ([pscustomobject]$request)){Assert-KmcOwnedSchema2ColdSource $request $verifiedOwnedSource $ownedArtifact}
                Assert-KmcChunk7OwnedOutputEvidence ([pscustomobject]$request) $ownedArtifact.observations
                Assert-KmcChunk7OwnedFinalSaveRoot ([pscustomobject]$request) @(Get-ChildItem -LiteralPath $isolatedSaves -Force|ForEach-Object Name) $ownedArtifact.observations
                $outputLeaf=Get-KmcChunk7OwnedOutputLeaf ([pscustomobject]$request) $ownedArtifact.observations
                if($outputLeaf-cnotin$nativeLeaves-or(Get-KmcSha256 (Join-Path $isolatedSaves $outputLeaf))-cne$ownedArtifact.observations.nativeWrite.sha256){throw 'Inherited fresh native output differs from its observed descriptor/hash.'}
                if($seedManualRun){Assert-KmcChunk7OwnerSeedManualFinalSaveRoot ([pscustomobject]$request) @(Get-ChildItem -LiteralPath $isolatedSaves -Force|ForEach-Object Name) $outputLeaf}
            }
        }
        if($gamePassed-and(Test-KmcChunk7SmallFixtureScenario $Scenario)){
            $verifiedSmallFixtureSource=Get-KmcChunk7SmallFixtureSource $request.smallFixture $fixturePayload $manifest
            if((ConvertTo-KmcChunk7Canonical $verifiedSmallFixtureSource)-cne(ConvertTo-KmcChunk7Canonical $smallFixtureSource)){throw 'F09 immutable seed/provenance changed during the native process.'}
            $smallFixtureArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-small-fixture-evidence.json')
            Assert-KmcChunk7SmallFixtureOutput $request $smallFixtureArtifact
        }
        if($gamePassed-and(Test-KmcChunk7StockMammothFixtureScenario $Scenario)){
            $verifiedStockSource=Get-KmcChunk7StockMammothFixtureSource $request.stockMammothFixture $fixturePayload $manifest
            if((ConvertTo-KmcChunk7Canonical $verifiedStockSource)-cne(ConvertTo-KmcChunk7Canonical $stockMammothFixtureSource)){throw 'Stock Mammoth immutable seed/provenance changed during the native process.'}
            $stockArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-stock-mammoth-fixture-evidence.json')
            Assert-KmcChunk7StockMammothFixtureOutput $request $stockArtifact
        }
        if($gamePassed-and(Test-KmcChunk7AcquiredManualScenario $Scenario)){
            $verifiedAcquiredSource=Get-KmcChunk7AcquiredManualSource $request.acquiredManual $fixturePayload $manifest $candidateArtifact
            if((ConvertTo-KmcChunk7Canonical $verifiedAcquiredSource)-cne(ConvertTo-KmcChunk7Canonical $acquiredManualSource)){throw 'Acquired Manual source lineage changed during the native process.'}
            $sourceArtifact=Read-KmcJson $verifiedAcquiredSource.artifactPath
            $acquiredArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-acquired-manual-evidence.json')
            Assert-KmcChunk7AcquiredManualEvidence $request $acquiredArtifact $sourceArtifact 'PASS'
            Assert-KmcChunk7AcquiredManualOutput $request $acquiredArtifact
        }
        if($gamePassed-and(Test-KmcChunk7ManualDerivedScenario $Scenario)){
            $verifiedDerivedSource=Get-KmcChunk7ManualDerivedSource $request.manualDerived $fixturePayload $manifest $candidateArtifact
            if((ConvertTo-KmcChunk7Canonical $verifiedDerivedSource)-cne(ConvertTo-KmcChunk7Canonical $manualDerivedSource)){throw 'Manual-derived source lineage changed during the native process.'}
            $sourceArtifact=Read-KmcJson $verifiedDerivedSource.artifactPath
            $derivedArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-manual-derived-evidence.json')
            Assert-KmcChunk7ManualDerivedEvidence $request $derivedArtifact $sourceArtifact 'PASS' -CandidateArtifact $candidateArtifact
            Assert-KmcChunk7ManualDerivedOutput $request $derivedArtifact
        }
        if($gamePassed-and(Test-KmcChunk7CumulativeScenario $Scenario)){
            $verifiedCumulativeSource=Get-KmcChunk7CumulativeSource $request.cumulativeAcquisition $fixturePayload $manifest $candidateArtifact
            if((ConvertTo-KmcChunk7Canonical $verifiedCumulativeSource)-cne(ConvertTo-KmcChunk7Canonical $cumulativeAcquisitionSource)){throw 'Manual-derived source lineage changed during the native process.'}
            $sourceArtifact=Read-KmcJson $verifiedCumulativeSource.artifactPath
            $cumulativeArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-cumulative-acquisition-evidence.json')
            $assistedColdArtifact=$null;if(Test-KmcAssistedCumulativeMode $request.cumulativeAcquisition){$assistedColdArtifact=(Read-KmcAssistedConnectionJson $verifiedCumulativeSource.coldArtifactPath $verifiedCumulativeSource.coldArtifactSha256).value}
            Assert-KmcChunk7CumulativeEvidence $request $cumulativeArtifact $sourceArtifact 'PASS' $assistedColdArtifact -CandidateArtifact $candidateArtifact
            Assert-KmcChunk7CumulativeOutput $request $cumulativeArtifact
        }
        if($gamePassed-and(Test-KmcChunk7ManualSeedScenario $Scenario)){
            $verifiedManualSource=Get-KmcChunk7ManualSeedSource $request.manualSeed $fixturePayload $manifest
            if((ConvertTo-KmcChunk7Canonical $verifiedManualSource)-cne(ConvertTo-KmcChunk7Canonical $manualSeedSource)){throw 'Manual seed bootstrap/cold source changed during the native process.'}
            $sourceArtifact=Read-KmcJson $manualSeedSource.artifactPath;$coldArtifact=Read-KmcJson $manualSeedSource.inventoryPath
            $seedArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-manual-seed-evidence.json')
            Assert-KmcChunk7ManualSeedEvidence $request $seedArtifact $sourceArtifact $coldArtifact 'PASS' -CandidateArtifact $candidateArtifact
            Assert-KmcChunk7ManualSeedOutput $request $seedArtifact
        }
        if($gamePassed-and(Test-KmcChunk7AssistedColdInventoryScenario $Scenario)){
            $verifiedAssistedColdSource=Get-KmcChunk7AssistedColdInventorySource $request.assistedColdInventory $fixturePayload $manifest
            if((ConvertTo-KmcChunk7Canonical $verifiedAssistedColdSource)-cne(ConvertTo-KmcChunk7Canonical $assistedColdSource)-or
               (Get-KmcSha256 (Join-Path $isolatedSaves $request.persistenceLoad.fileName))-cne$(if(Test-KmcChunk7OwnerSeedSelection $request.assistedColdInventory){$request.assistedColdInventory.seedSha256}else{$request.assistedColdInventory.sourceArchiveSha256})){throw 'Read-only assisted source changed during the cold process.'}
            $sourceArtifact=Read-KmcAssistedColdSourceArtifact $request
            $coldArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-assisted-cold-inventory-evidence.json')
            # World producers place their PID in the pinned game result, not the world artifact.
            Assert-KmcAssistedColdSeparateProcess $request.assistedColdInventory $sourceArtifact $coldArtifact $verifiedAssistedColdSource
            Assert-KmcChunk7AssistedColdInventoryEvidence $request $coldArtifact $sourceArtifact 'PASS'
        }
        if($gamePassed-and(Test-KmcChunk7BootstrapInventoryScenario $Scenario)){
            $verifiedBootstrapSource=Get-KmcChunk7BootstrapInventorySource $request.bootstrapInventory $fixturePayload $manifest
            if((ConvertTo-KmcChunk7Canonical $verifiedBootstrapSource)-cne(ConvertTo-KmcChunk7Canonical $bootstrapInventorySource)-or
               (Get-KmcSha256 (Join-Path $isolatedSaves 'Auto_1.zks'))-cne$request.bootstrapInventory.sourceArchiveSha256){throw 'Read-only bootstrap source changed during the cold process.'}
            $sourceArtifact=Read-KmcJson $bootstrapInventorySource.artifactPath
            $coldArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-bootstrap-inventory-evidence.json')
            if($sourceArtifact.observations.processId-eq$coldArtifact.observations.processId){throw 'Bootstrap inventory reused the authored creation process rather than cold loading.'}
            Assert-KmcChunk7BootstrapInventoryEvidence $request $coldArtifact $sourceArtifact 'PASS'
        }
        if($gamePassed-and(Test-KmcChunk7FieldScenario $Scenario)){
            $verifiedFieldSource=Get-KmcChunk7FieldSource $request.ordinaryField $fixturePayload $manifest
            if((ConvertTo-KmcChunk7Canonical $verifiedFieldSource)-cne(ConvertTo-KmcChunk7Canonical $fieldSource)-or
               (Get-KmcSha256 (Join-Path $isolatedSaves 'Auto_1.zks'))-cne$request.ordinaryField.sourceArchiveSha256){throw 'Read-only field source changed during the cold process.'}
            $sourceArtifact=Read-KmcJson $fieldSource.artifactPath
            $fieldArtifact=Read-KmcJson (Join-Path $evidenceRoot 'chunk7-ordinary-field-evidence.json')
            if($sourceArtifact.observations.processId-eq$fieldArtifact.observations.processId){throw 'Field bridge reused the acquisition process rather than cold loading.'}
        }
        if($gamePassed-and(Test-KmcChunk7OrdinaryScenario $Scenario)){
            $ordinaryArtifact=Read-KmcChunk7ManifestArtifact $request (Read-KmcJson (Join-Path $evidenceRoot 'runtime-artifacts.json')) 'chunk7-ordinary-acquisition-evidence.json' 'chunk7-ordinary-acquisition-evidence'
            Assert-KmcChunk7OrdinaryNativeArchive $request $ordinaryArtifact
        }
        if($gamePassed-and$Scenario-ceq'chunk7-persistence-load'){
            $coldArtifact=Read-KmcChunk7ManifestArtifact $request (Read-KmcJson (Join-Path $evidenceRoot 'runtime-artifacts.json')) 'chunk7-persistence-evidence.json' 'chunk7-persistence-evidence'
            Assert-KmcChunk7PersistenceColdSource -SourceRunId $PersistenceSourceRunId -Request $request -ColdArtifact $coldArtifact
        }
        $compareRealtime=$Scenario-ceq'persistence-p04-load'-and(
            (Test-KmcChargePersistenceCase $PersistenceCase)-or
            $PersistenceCase.EndsWith('-projectile',[StringComparison]::Ordinal)-or
            $PersistenceCase.EndsWith('-approach',[StringComparison]::Ordinal)-or
            $PersistenceCase.EndsWith('-casting',[StringComparison]::Ordinal))
        $compareCondition=$Scenario-ceq'persistence-p03-load'-and$PersistenceCase-cin @('condition','condition-preparing','suspended')
        if($gamePassed-and($compareRealtime-or$compareCondition-or($Scenario-cin@('persistence-p02-load','persistence-p04-load')-and$PersistenceCase-cin@('casting-items','mounted-casting-items')))){
            Assert-KmcRealtimeColdSource -SourceRunId $PersistenceSourceRunId -Request $request
        }
        if(-not$gamePassed){$errors.Add('Game reported FAIL: '+(@($validatedGameResult.errors) -join '; ')+$(if([string]$Scenario-ceq'cavalier-plan'){Get-KmcPlanStopNote $validatedGameResult}else{''}))}
    }
}
catch{
    # A stop revokes the Cavalier publication's launch phase before any failure I/O.
    if($null-ne$cavalierLiveStream){try{$cavalierLiveStream.Dispose()}catch{};$cavalierLiveStream=$null}
    $errors.Add($_.Exception.Message)
    Write-KmcJsonAtomic (Join-Path $evidenceRoot 'launcher-failure.json') ([ordered]@{
        runId=$actualRunId;scenario=$Scenario;failedAtUtc=[DateTimeOffset]::UtcNow.ToString('o')
        launchIssued=$launchIssued;errors=@($errors|ForEach-Object{[string]$_})
    })
    if(Test-Path -LiteralPath $orchestrationPath -PathType Leaf){
        try{
            $caughtOrchestration=Read-KmcJson $orchestrationPath
            $caughtOrchestration.stage='launcher-error-waiting-for-process-exit'
            $caughtOrchestration|Add-Member launcherErrorAtUtc ([DateTimeOffset]::UtcNow.ToString('o')) -Force
            $caughtOrchestration|Add-Member launcherErrors @($errors|ForEach-Object{[string]$_}) -Force
            Write-KmcJsonAtomic $orchestrationPath $caughtOrchestration
        }catch{$errors.Add('Durable launcher-error observation failed: '+$_.Exception.Message)}
    }
}
finally{
    # The Cavalier publication authorization ends with the launch phase (a late game publication is then refused). Only this
    # launcher's own authorization (its run, token and process) is removed: a launcher that lost the lock never touches another's.
    $removeOwnCavalierAuthorization={
        param([bool]$Final)
        if(Test-Path -LiteralPath $cavalierAuthorizationPath){
            $ownCavalierAuthorization=$false
            try{$existingAuthorization=Get-Content -Raw -LiteralPath $cavalierAuthorizationPath|ConvertFrom-Json;$ownCavalierAuthorization=($null-ne$lock-and[string]$existingAuthorization.runId-ceq[string]$actualRunId-and[string]$existingAuthorization.token-ceq[string]$lock.Token-and[int]$existingAuthorization.launcherProcessId-eq$PID)}
            catch{if($Final){throw ('Cavalier publication authorization ownership could not be verified; the file was preserved: '+$_.Exception.Message)}}
            if($ownCavalierAuthorization){Remove-Item -LiteralPath $cavalierAuthorizationPath -Force}
        }
    }
    # The launch phase ends first: closing the held live file is the revocation the game's write guard reads.
    if($null-ne$cavalierLiveStream){try{$cavalierLiveStream.Dispose()}catch{};$cavalierLiveStream=$null}
    if($cavalierLiveCreated){try{Remove-Item -LiteralPath $cavalierLivePath -Force -ErrorAction Stop}catch{}}
    # The game may still hold the authorization open here (expected): retried after the game exits, an error only then.
    if($cavalierAuthorizationIssued){try{& $removeOwnCavalierAuthorization}catch{Write-Warning ('Cavalier publication authorization removal deferred until the game exits: '+$_.Exception.Message)}}
    # Settlement/restoration: the entry's clock is suspended here, because restoration is never
    # skipped or shortened for a budget and is never charged to one. The entry stays pending:
    # it completes only after the final evidence readers below decide the actual verdict.
    try{Suspend-KmcWorkflowEntry -RepoRoot $repoRoot -Admission $workflowAdmission}catch{Write-Warning ('Workflow budget suspension failed: '+$_.Exception.Message)}
    $workflowRestorationStarted=[DateTime]::UtcNow
    if($null-ne$process){
        try{
            $exitDeadline=[DateTimeOffset]::UtcNow.AddSeconds(30)
            do{
                $process.Refresh()
                if($process.HasExited){$processExited=$true;break}
                if(@(Get-KmcSuspiciousWindows).Count-ne0){$errors.Add('Unexpected Steam/account UI appeared during exit wait.');break}
                Start-Sleep -Milliseconds 250
            }while([DateTimeOffset]::UtcNow-lt$exitDeadline)
            if(-not$processExited){$errors.Add('Kingmaker did not exit within the bounded grace period; restoration remains blocked.')}
        }catch{$errors.Add('Process exit verification failed: '+$_.Exception.Message)}
    }elseif(-not$launchIssued){$processExited=$true}
    else{$errors.Add('Launch was issued without a captured process; late-launch ambiguity blocks restoration.')}
    if($processExited){
        try{
            $expectedExitedProcessId=if($null-eq$process){0}else{$process.Id}
            if(-not(Wait-KmcStableNoKingmakerProcess -ExpectedProcessId $expectedExitedProcessId)){
                $processExited=$false
                $errors.Add('Kingmaker did not reach a stable no-process state after attributed exit.')
            }
        }catch{$processExited=$false;$errors.Add('Stable post-exit verification failed: '+$_.Exception.Message)}
    }
    # Once the game has exited, the launcher's own authorization is removed again if the game held it open before.
    if($processExited-and$cavalierAuthorizationIssued){try{& $removeOwnCavalierAuthorization $true}catch{$errors.Add('Cavalier publication authorization removal failed after exit: '+$_.Exception.Message)}}
    if($null-ne$combinedStatePath-and(Test-Path -LiteralPath $combinedStatePath)-and$processExited){
        try{
            $restoration=Restore-KmcRuntimeTransactions -Lock $lock -CombinedStatePath $combinedStatePath -StateRoot $runtimeState -BackupRoot $runtimeBackups -StagingRoot $runtimeStaging
            $modsRestored=[bool]$restoration.modsRestored
            $saveProtection=[bool]$restoration.saveProtectionPassed
            $baselineImmutable=[bool]$restoration.baselineImmutable
            $workingRestored=[bool]$restoration.workingRestored
            $saveWriteAllowlistPassed=[bool]$restoration.saveWriteAllowlistPassed
            $restoredSaveInventoryDigest=[string]$restoration.restoredSaveInventoryDigest
            if ($null -ne $restoration.startupSmokeRewrite) {
                Write-KmcJsonAtomic (Join-Path $evidenceRoot 'startup-smoke-quarantined-write.json') $restoration.startupSmokeRewrite
                Write-Host ('Startup smoke preserved the ZFavoredClass blueprint listing at ' + $restoration.startupSmokeRewrite.quarantinedFile)
            }
            foreach($restorationError in @($restoration.errors)){$errors.Add([string]$restorationError)}
            if($isSaveBacked){
                try{
                    [void](Assert-KmcQualificationSuiteContinuity `
                        -SnapshotPath $QualificationSuiteSnapshotPath -StateRoot $runtimeState -SaveRoot $saveRoot -ModsRoot $liveMods `
                        -QualificationPath $qualificationPath -PackagePath $PackagePath -PackageManifest $manifest `
                        -ExpectedSuiteId $ExpectedQualificationSuiteId -ExpectedSnapshotSha256 $ExpectedQualificationSuiteSnapshotSha256)
                }catch{
                    $modsRestored=$false;$saveProtection=$false;$baselineImmutable=$false
                    $workingRestored=$false;$saveWriteAllowlistPassed=$false
                    $errors.Add('Qualification-suite post-restoration audit failed: '+$_.Exception.Message)
                }
            }
        }catch{$errors.Add('Combined external-state restoration failed: '+$_.Exception.Message)}
    }elseif($processExited){
        try{
            $modsRestored=(Get-KmcDirectoryManifest $liveMods).digest-ceq$beforeMods.digest
            $currentSaves=Get-KmcSaveMetadataInventory $saveRoot
            $restoredSaveInventoryDigest=[string]$currentSaves.digest
            $saveProtection=$currentSaves.digest-ceq$beforeSaves.digest
            $baselineImmutable=$saveProtection;$workingRestored=$saveProtection;$saveWriteAllowlistPassed=$saveProtection
            if(-not$modsRestored-or-not$saveProtection){$errors.Add('External state differs after a run that created no combined transaction state.')}
        }catch{$errors.Add('Unmutated external-state verification failed: '+$_.Exception.Message)}
    }else{$errors.Add('Kingmaker process state is ambiguous; external-state restoration was intentionally not attempted.')}
    if($processExited-and$null-ne$profileSnapshot){
        try{
            if($areasIsolationSelected){
                $areasRestoration=Restore-KmcPersistenceAreasIsolation -Lock $lock -Snapshot $profileSnapshot -BackupRoot $runtimeBackups
                if($null-ne$areasRestoration){
                    try{
                        Write-KmcJsonAtomic (Join-Path $evidenceRoot 'profile-areas-isolation.json') ([ordered]@{
                            schemaVersion=1;runId=$actualRunId;profileRoot=[string]$areasRestoration.profile
                            originalDigest=[string]$areasRestoration.originalDigest
                            generatedDigest=[string]$areasRestoration.generatedDigest
                            generatedQuarantine=$areasRestoration.generatedQuarantine
                            originalAreasRestoredExactly=[bool]$areasRestoration.restored
                        })
                    }catch{$errors.Add('Areas restoration receipt failed: '+$_.Exception.Message);$saveProtection=$false}
                }
            }
            if($Scenario-ceq'finalize-f1-finish'){Restore-KmcF1FinishCreationPreferences -Lock $lock -Snapshot $profileSnapshot -EvidenceRoot $evidenceRoot}
            Restore-KmcPersistenceStartupSettings -Lock $lock -Snapshot $profileSnapshot -BackupRoot $runtimeBackups -ExpectedCurrentParamsSha256 (Get-KmcSha256 $profileSnapshot.paramsPath) -ExpectedCurrentPrefsSha256 (Get-KmcTextSha256 (Get-KmcPersistencePlayerPrefs)) -CavalierDisplayReceiptSha256 $cavalierDisplay.attributedReceiptHash -RemovalObserver:$isObserver -BaseGameOnly:$baseGameStaged -Confirm:$false
            # Admitted native achievement-cache churn is an expected external
            # change, not restored bytes, so it is recorded rather than implied
            # away by a bare "profile unchanged" result.
            $profileCacheChanges=@(Wait-KmcPersistenceProfileUnchanged $profileSnapshot)
            # The Cavalier run's settled marker exists only after restoration and verification succeeded: post-transaction
            # recovery refuses a marked run (no replay) and admits an unmarked one (a late exit or a refused settlement).
            if($isCavalierPublic-or$Scenario-cin@('cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent','cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold')){Write-KmcJsonAtomic (Join-Path $evidenceRoot 'cavalier-profile-settled.json') ([ordered]@{schemaVersion=1;runId=$actualRunId;profileRestoredAndVerified=$true})}
            $profileVerified=$true
        }
        catch{$errors.Add($_.Exception.Message);$saveProtection=$false}
        try{
            Write-KmcJsonAtomic (Join-Path $evidenceRoot 'profile-cache-changes.json') ([ordered]@{
                schemaVersion=1;runId=$actualRunId
                profileRoot=[string]$profileSnapshot.profile
                snapshotProfileDigest=[string]$profileSnapshot.profileDigest
                policy='native-achievement-cache-settled-size'
                acceptedNativeCacheChanges=@($profileCacheChanges|ForEach-Object{[ordered]@{
                    path=[string]$_.path;change=[string]$_.change;length=[long]$_.length
                    beforeSha256=[string]$_.beforeSha256;afterSha256=[string]$_.afterSha256}})
                # Exact only when restoration and verification both completed: a refused restoration is never reported exact.
                profileBytesRestoredExactly=($profileVerified-and$profileCacheChanges.Count-eq0)
            })
        }catch{$errors.Add('Profile cache change receipt failed: '+$_.Exception.Message)}
    }
    # The isolated campaign's own root after exit: every save leaf hashed into evidence; only the two declared leaves may exist.
    if($Scenario -cin @('cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent')-and$processExited){
        try{
            $coldRootAfter=Assert-KmcChildPath (Join-Path $runtimeStaging ('persistence-'+$actualRunId)) $runtimeStaging 'owned isolated cold root'
            $coldLeaves=@(Get-ChildItem -LiteralPath (Join-Path $coldRootAfter 'Saved Games') -Force | ForEach-Object {
                [ordered]@{name=$_.Name;directory=[bool]$_.PSIsContainer;length=$(if($_.PSIsContainer){0}else{[long]$_.Length});sha256=$(if($_.PSIsContainer){$null}else{Get-KmcSha256 $_.FullName})} })
            $expectedLeaves = @{}
            $inputLeaf=if ($Scenario -ceq 'cavalier-strike-cold') { 'Manual_2_KMC_CAV_CHARGE.zks' } elseif ($Scenario -ceq 'cavalier-party-cold') { 'Manual_2_KMC_CAV_PARTY.zks' } elseif ($Scenario -ceq 'cavalier-own-cold') { $script:KmcOwnLeaf } elseif ($Scenario -ceq 'cavalier-challenge-reload') { 'Manual_2_KMC_CAV_SPENT.zks' } else { 'Manual_1_KMC_CAV.zks' }
            if ($Scenario -ceq 'bearboar-cold') { $inputLeaf = Get-KmcPlanSaveLeaf $actualRunId } elseif ($Scenario -ceq 'cavalier-plan') { $inputLeaf = Get-KmcPlanInputLeaf $actualRunId }
            $expectedLeaves[$inputLeaf] = $ExpectedPersistenceSourceSha256
            # Bear and Boar: a plan that ended in save leaves its one declared Manual beside its input.
            if ($Scenario -ceq 'cavalier-plan' -and (Test-KmcBearBoarWriter $actualRunId)) {
                $bearBoarHash = ''
                try { $bearBoarHash = [string](Read-KmcJson (Join-Path $evidenceRoot 'runtime-game-result.json')).cavalierIsolatedCold.combatFixture.checkpoint.manual.sha256 }
                catch { $errors.Add('Bear and Boar Manual receipt unavailable: ' + $_.Exception.Message) }
                if ($bearBoarHash -cnotmatch '^[0-9a-f]{64}$') { $errors.Add('Missing native Bear and Boar Manual digest.') }
                $expectedLeaves[(Get-KmcPlanSaveLeaf $actualRunId)] = $bearBoarHash
            }
            if ($Scenario -cin @('cavalier-challenge-spent','cavalier-strike-save','cavalier-party-save') -or ($Scenario -ceq 'cavalier-plan' -and (Test-KmcOwnWriter $actualRunId))) {
                $spentHash = ''
                try { $spentHash = [string](Read-KmcJson (Join-Path $evidenceRoot 'runtime-game-result.json')).cavalierIsolatedCold.combatFixture.checkpoint.manual.sha256 }
                catch { $errors.Add('Spent Manual receipt unavailable: ' + $_.Exception.Message) }
                if ($spentHash -cnotmatch '^[0-9a-f]{64}$') { $errors.Add('Missing native spent Manual digest.') }
                $outputLeaf=if ($Scenario -ceq 'cavalier-strike-save') {'Manual_2_KMC_CAV_CHARGE.zks'} elseif ($Scenario -ceq 'cavalier-party-save') {'Manual_2_KMC_CAV_PARTY.zks'} elseif ($Scenario -ceq 'cavalier-plan') {$script:KmcOwnLeaf} else {'Manual_2_KMC_CAV_SPENT.zks'}
                $expectedLeaves[$outputLeaf] = $spentHash
            }
            $coldUnexpected=@($coldLeaves|Where-Object{$_.directory -or $_.name -cnotin $expectedLeaves.Keys -or $_.sha256 -cne $expectedLeaves[$_.name]}|ForEach-Object{$_.name})
            Write-KmcJsonAtomic (Join-Path $evidenceRoot 'isolated-campaign-root.json') ([ordered]@{schemaVersion=1;runId=$actualRunId;root=$coldRootAfter
                savedGames=$coldLeaves;areasFileCount=@(Get-ChildItem -LiteralPath (Join-Path $coldRootAfter 'Areas') -Recurse -Force -File).Count;unexpectedLeaves=$coldUnexpected})
            if($coldUnexpected.Count-ne0-or$coldLeaves.Count-ne$expectedLeaves.Count){$errors.Add('The isolated cold root no longer holds exactly its unchanged copied Manual: '+($coldUnexpected-join', '))}
        }catch{$errors.Add('Isolated cold root inventory failed: '+$_.Exception.Message)}
    }
    if($Scenario-cin@('cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin')-and$processExited){
        try{
            $isolatedRoot=Assert-KmcChildPath (Join-Path $runtimeStaging ('persistence-'+$actualRunId)) $runtimeStaging 'owned isolated campaign root'
            $isolatedLeaves=@(Get-ChildItem -LiteralPath (Join-Path $isolatedRoot 'Saved Games') -Force | ForEach-Object {
                [ordered]@{name=$_.Name;directory=[bool]$_.PSIsContainer;length=$(if($_.PSIsContainer){0}else{[long]$_.Length});sha256=$(if($_.PSIsContainer){$null}else{Get-KmcSha256 $_.FullName})} })
            $isolatedUnexpected=@($isolatedLeaves|Where-Object{$_.directory-or$_.name-cnotin@('Auto_1.zks','Manual_1_KMC_CAV.zks')}|ForEach-Object{$_.name})
            Write-KmcJsonAtomic (Join-Path $evidenceRoot 'isolated-campaign-root.json') ([ordered]@{schemaVersion=1;runId=$actualRunId;root=$isolatedRoot
                savedGames=$isolatedLeaves;areasFileCount=@(Get-ChildItem -LiteralPath (Join-Path $isolatedRoot 'Areas') -Recurse -Force -File).Count;unexpectedLeaves=$isolatedUnexpected})
            if($isolatedUnexpected.Count-ne0){$errors.Add('The isolated campaign root holds an undeclared save leaf: '+($isolatedUnexpected-join', '))}
        }catch{$errors.Add('Isolated campaign root inventory failed: '+$_.Exception.Message)}
    }
    if($isCavalierPublic-and$processExited-and$null-ne$lock){
        try{$publicRootProblem=Write-KmcPublicInventory $runtimeStaging $evidenceRoot $actualRunId $Scenario $(if($cavalierPublicLoads){$ExpectedPersistenceSourceSha256}else{''});if($publicRootProblem){$errors.Add($publicRootProblem)}}
        catch{$errors.Add('Public run root inventory failed: '+$_.Exception.Message)}
    }
    try{if($processExited){[void](Assert-KmcSteamSafety $SteamPath)}}catch{$errors.Add('Steam postflight safety failed: '+$_.Exception.Message)}
    if($BaseGameOnly-and$processExited){
        try{Assert-KmcBaseGameDependencyReceipt $baseGameDependencies -VerifyFiles;$baseGameDependenciesUnchanged=$true}
        catch{$errors.Add('Base-game loader dependency verification failed: '+$_.Exception.Message)}
    }
    $ummReceiptSha256=$null
    if($isNormalPlayer-and$processExited){
        # KMC's own one-session UMM log: ordinary load, quiet overlay, no accepted request, no error.
        # Only u1/u3 of the exact pinned preview.211 admit that release's known base-game defect line.
        # The receipt's SHA-256 is recorded in the outer result, which the reader verifies.
        try{
            $ummLog=Get-KmcChunk7NormalPlayerUmmLogSummary ([string]$intake.requestedLayout.kingmakerInstallDir) $startedAt $(if($upgradeLoad){[string]$upgradePrevious.version}else{[string]$manifest.version}) @(Get-KmcChunk7UpgradeAdmittedLogDefects $upgradeSection) $actualRunId
            Write-KmcJsonAtomic (Join-Path $evidenceRoot 'normal-player-umm-log.json') $ummLog
            $ummReceiptSha256=Get-KmcSha256 (Join-Path $evidenceRoot 'normal-player-umm-log.json')
            if(-not$ummLog.passed){$errors.Add('KMC UMM session log is not an ordinary quiet no-request start: '+(($ummLog|ConvertTo-Json -Depth 3 -Compress)))}
        }catch{$errors.Add('KMC UMM session log check failed: '+$_.Exception.Message)}
    }
    if($null-ne$lock){
        try{
            if($modsRestored-and$saveProtection-and$processExited){Close-KmcRuntimeLock $lock}else{Abandon-KmcRuntimeLock $lock}
        }catch{$errors.Add('Runtime lock finalization failed: '+$_.Exception.Message)}
    }
    if($BaseGameOnly){
        try{$isolationResult=[ordered]@{
            schemaVersion=1;runId=$actualRunId;stagingMode=$(if($isNormalPlayer){'base-game-only-kmc-observer'}else{'base-game-only-kmc'});dependencyDigest=[string]$baseGameDependencies.dependencyDigest;
            stageVerified=$baseGameStaged;dependenciesUnchanged=$baseGameDependenciesUnchanged;processExited=$processExited;
            modsRestored=$modsRestored;saveProtectionPassed=$saveProtection;gameReportedPass=$gamePassed;
            transactionStatePath=$modsTransactionStatePath;transactionStateSha256=$(if($null-ne$modsTransactionStatePath-and(Test-Path -LiteralPath $modsTransactionStatePath)){Get-KmcSha256 $modsTransactionStatePath}else{$null});
            nativeInventoryObserved=$baseGameNativeInventoryObserved;runtimeLoaderInventorySha256=$baseGameNativeInventorySha256;
            nativeCompatibilityQualified=($gamePassed-and$baseGameNativeInventoryObserved-and$baseGameDependenciesUnchanged-and$modsRestored-and$saveProtection-and$processExited-and$errors.Count-eq0);
            limitation=$(if($isNormalPlayer){'Request-free control under an external observer: exactly two active UMM entries (KMC and the observer) and both assembly identities are observed in-process; installed loader files are verified on disk; the complete loaded-assembly inventory is not observed.'}else{'Qualification is limited to this exact selected scenario and candidate. Loaded UMM entries and assembly identities are observed; broader gameplay is not inferred.'})}
            if($retainedDependencies.Count-ne0){$isolationResult['retainedDependencies']=@($retainedDependencies|ForEach-Object{[ordered]@{id=$_.id;version=$_.version;sourceRunId=$_.sourceRunId;dllName=$_.dllName;dllSha256=$_.dllSha256;digest=$_.digest;fileCount=$_.fileCount}})}
            Write-KmcJsonAtomic (Join-Path $evidenceRoot 'base-game-isolation-result.json') $isolationResult}
        catch{$errors.Add('Base-game isolation receipt failed: '+$_.Exception.Message)}
    }
    # The normal-player outer result binds its request (and so any u2/u3 carry source) by SHA-256;
    # a request changed after launch is refused.
    $normalPlayerRequestSha256=$null
    if($isNormalPlayer-and(Test-Path -LiteralPath $requestPath -PathType Leaf)){
        try{
            $normalPlayerRequestSha256=Get-KmcSha256 $requestPath
            if($null-ne$requestHash-and$normalPlayerRequestSha256-cne$requestHash){$errors.Add('Runtime request changed after launch.')}
        }catch{$errors.Add('Normal-player request hash failed: '+$_.Exception.Message)}
    }
    $errorArray=@($errors|ForEach-Object{[string]$_})
    if($null-ne$request){
        if($isManualReview){
            $status=if($manualReviewReady-and$gamePassed-and$processExited-and$modsRestored-and$saveProtection-and
                $baselineImmutable-and$workingRestored-and$saveWriteAllowlistPassed-and$errorArray.Count-eq0){'PASS'}else{'FAIL'}
            $final=[ordered]@{
                schemaVersion=1;evidenceKind='manual-visual-review-session';runId=$actualRunId;scenario=$Scenario;
                status=$status;branch=[string]$manifest.branch;commit=[string]$manifest.commit;
                productVersion=[string]$manifest.version;dllSha256=[string]$manifest.dllSha256;
                dllMvid=[string]$manifest.dllMvid;transactionToken=[string]$lock.Token;
                startedAtUtc=$startedAt.ToString('o');completedAtUtc=[DateTimeOffset]::UtcNow.ToString('o');
                reviewReady=$manualReviewReady;readyAtUtc=$(if($null-eq$manualReady){$null}else{[string]$manualReady.readyAtUtc});
                readyEvidenceSha256=$manualReadyHash;visualAcceptance='PENDING';processExited=$processExited;
                modsRestored=$modsRestored;saveProtectionPassed=$saveProtection;baselineImmutable=$baselineImmutable;
                workingRestored=$workingRestored;saveWriteAllowlistPassed=$saveWriteAllowlistPassed;
                restoredSaveInventoryDigest=$restoredSaveInventoryDigest;errors=$errorArray
            }
        }
        elseif($isSaveBacked){
            $final=New-KmcRuntimeResultV2 -Request $request -ValidatedGameResult $validatedGameResult -StartedAtUtc $startedAt -ModsRestored $modsRestored -BaselineImmutable $baselineImmutable -WorkingRestored $workingRestored -SaveWriteAllowlistPassed $saveWriteAllowlistPassed -RestoredSaveInventoryDigest $restoredSaveInventoryDigest -GameResultSha256 $gameResultHash -Errors $errorArray
            if($isNormalPlayer){$final['normalPlayerUmmReceiptSha256']=$ummReceiptSha256;$final['normalPlayerRequestSha256']=$normalPlayerRequestSha256}
        }
        else{
            $status=if($gamePassed-and$modsRestored-and$saveProtection-and$errorArray.Count-eq0){'PASS'}else{'FAIL'}
            $final=[ordered]@{
                schemaVersion=1;runId=$actualRunId;scenario=$Scenario;status=$status;branch=[string]$manifest.branch;
                commit=[string]$manifest.commit;productVersion=[string]$manifest.version;dllSha256=[string]$manifest.dllSha256;
                dllMvid=[string]$manifest.dllMvid;transactionToken=[string]$lock.Token;startedAtUtc=$startedAt.ToString('o');
                completedAtUtc=[DateTimeOffset]::UtcNow.ToString('o');modsRestored=$modsRestored;saveProtectionPassed=$saveProtection;
                gameResultSha256=$gameResultHash;errors=$errorArray
            }
        }
        try{Write-KmcJsonAtomic $finalResultPath $final}catch{Write-Error ('Final runtime evidence write failed: '+$_.Exception.Message)}
    }
    if(Test-Path -LiteralPath $orchestrationPath){
        try{
            $orchestration=Read-KmcJson $orchestrationPath
            $orchestration.status=if($null-ne$final){[string]$final.status}else{'FAIL'}
            $orchestration.stage=if($modsRestored-and$saveProtection){'restored'}else{'restoration-blocked'}
            $orchestration|Add-Member completedAtUtc ([DateTimeOffset]::UtcNow.ToString('o')) -Force
            Write-KmcJsonAtomic $orchestrationPath $orchestration
        }catch{Write-Error ('Orchestration evidence update failed: '+$_.Exception.Message)}
    }
    try{Update-KmcWorkflowEntry -RepoRoot $repoRoot -Admission $workflowAdmission -StepName ('restoration '+$Scenario+' '+$actualRunId) -StepSeconds ([DateTime]::UtcNow-$workflowRestorationStarted).TotalSeconds}catch{Write-Warning ('Workflow budget restoration record failed: '+$_.Exception.Message)}
    # Restoration is settled; the final evidence readers below are ordinary metered validation.
    try{Resume-KmcWorkflowEntry -RepoRoot $repoRoot -Admission $workflowAdmission}catch{Write-Warning ('Workflow budget resumption failed: '+$_.Exception.Message)}
}
# Every throw from here on reaches the script-scope trap above, which completes this run's
# budget entry as failed: a late restoration or reader failure stays a failed native attempt.
if(-not(Test-Path -LiteralPath $requestPath -PathType Leaf)-or-not(Test-Path -LiteralPath $finalResultPath -PathType Leaf)){
    throw "Runtime scenario failed before complete request/result evidence was written. Evidence: $evidenceRoot"
}
if($isManualReview){
    & (Join-Path $repoRoot 'scripts\runtime\Test-KmcManualReviewResult.ps1') -ResultPath $finalResultPath -RequestPath $requestPath
    if((Read-KmcJson $finalResultPath).status-cne'PASS'){throw "Manual review launcher failed its safety/restoration contract. Evidence: $finalResultPath"}
    Write-Host "Manual review session safely restored; visual acceptance remains PENDING: $finalResultPath"
}
else{
    & (Join-Path $repoRoot 'scripts\runtime\Test-RuntimeResult.ps1') -ResultPath $finalResultPath -RequestPath $requestPath -PackagePath $PackagePath
    if((Read-KmcJson $finalResultPath).status-cne'PASS'){throw "Runtime scenario failed. Evidence: $finalResultPath"}
    Write-Host "Runtime scenario PASS: $finalResultPath"
}
# The actual final verdict is known only now: the entry completes with it, reader time included.
Complete-KmcWorkflowEntry -RepoRoot $repoRoot -Admission $workflowAdmission -Status completed
