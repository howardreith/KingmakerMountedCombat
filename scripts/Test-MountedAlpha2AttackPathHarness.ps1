[CmdletBinding()]
param([string]$RepositoryRoot,[string]$TemplatePath,[string]$OutputDirectory,[switch]$WithoutRangedProvocationBridge)
# Production-path check of the mounted pair attack's approach and start (reviews R3-F1, R4-F2, R4-F1). Splices the ACTUAL source
# of: the whole MountedPairSingleAttack class (strike admission, position admission, start admission) and its admission enum;
# the MountedPairAttackCommand members on the approach/start paths (own-move registry, pre-start approach for the rider's
# carrier and the horse's native approach, automatic perception guard, OnStart, OnTick, target invalidation, OnEnded,
# TickApproach, Repath, BeginDelegatedMove, StopDelegatedMove, StartChildAttack, end-cause recording, fault ending);
# MountedPatchController.MountedAttackApproachPrefix; PairedAttackClickProbe; MountedCombatController.RevalidateAdmittedClickRoute;
# PR #70 round 2 (R1-F10): MountedCombatController's click-proof members (AdmitTurnBasedAttackClick, the proof's take/bind/attach),
# RiderMeleeClickAdmitted and the fresh target-life rule; PairedActivationControls.AdmitPairedAttackClick;
# PairedActivationLifecycle.PairedMountGrantedMetres; MountedMovementStateAdapter's allocation, Get, TickDelegated, RemainingOrderMetres
# and HasGrantedMovement
# PR #70 round 7 (R1-F6): MountedCombatController.OwnsExactPairedNativeCommand/OwnsExactUnifiedMountCommand, TryOverrideMountTurnMovement,
# NativeRunKeepsHold and CommitAcceptedProvisional; PairedActivationLifecycle.NativeActorEligibleForCommand
# into tests/Chunk7Diagnostics/AttackPathHarnessTemplate.cs, compiles them with every real Domain source and runs the
# reviewers' counterexamples with controls on a facade of the native command surface. Offline evidence only (nativeProof=false).
$ErrorActionPreference='Stop';Set-StrictMode -Version Latest
if(-not$RepositoryRoot){$RepositoryRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))}
if(-not$TemplatePath){$TemplatePath=Join-Path $RepositoryRoot 'tests/Chunk7Diagnostics/AttackPathHarnessTemplate.cs'}
if(-not$OutputDirectory){$lab=[IO.Path]::GetDirectoryName([IO.Path]::GetDirectoryName($RepositoryRoot));$OutputDirectory=Join-Path $lab ('analysis-cache/mounted-alpha2-attack-path/run-'+[Guid]::NewGuid().ToString('N'))}
[void][IO.Directory]::CreateDirectory($OutputDirectory)
function Extract([string]$Text,[string]$Signature){$start=$Text.IndexOf($Signature,[StringComparison]::Ordinal);if($start-lt0){throw ('Actual source member absent: '+$Signature)};if($Text.IndexOf($Signature,$start+1,[StringComparison]::Ordinal)-ge0){throw ('Actual source member is ambiguous: '+$Signature)};$brace=$Text.IndexOf('{',$start);$depth=0;for($i=$brace;$i-lt$Text.Length;$i++){if($Text[$i]-eq'{'){$depth++}elseif($Text[$i]-eq'}'){$depth--;if($depth-eq0){return $Text.Substring($start,$i-$start+1)}}};throw 'Unbalanced actual source member.'}
function ExtractExpression([string]$Text,[string]$Signature){$start=$Text.IndexOf($Signature,[StringComparison]::Ordinal);if($start-lt0){throw ('Actual source member absent: '+$Signature)};if($Text.IndexOf($Signature,$start+1,[StringComparison]::Ordinal)-ge0){throw ('Actual source member is ambiguous: '+$Signature)};$end=$Text.IndexOf(';',$start);if($end-lt0){throw 'Unterminated actual expression member.'};return $Text.Substring($start,$end-$start+1)}
function ExtractRegion([string]$Text,[string]$First,[string]$Next){$start=$Text.IndexOf($First,[StringComparison]::Ordinal);if($start-lt0){throw ('Actual source region absent: '+$First)};if($Text.IndexOf($First,$start+1,[StringComparison]::Ordinal)-ge0){throw ('Actual source region is ambiguous: '+$First)};$end=$Text.IndexOf($Next,$start,[StringComparison]::Ordinal);if($end-lt0){throw ('Actual source region end absent: '+$Next)};return $Text.Substring($start,$end-$start).TrimEnd()}
$integration=Join-Path $RepositoryRoot 'src/KingmakerMountedCombat/Integration'
$commandPath=Join-Path $integration 'MountedPairAttackCommand.cs';$command=[IO.File]::ReadAllText($commandPath)
$childPath=Join-Path $integration 'MountedPairSingleAttack.cs';$child=[IO.File]::ReadAllText($childPath)
$patchPath=Join-Path $integration 'MountedPatchController.cs';$patch=[IO.File]::ReadAllText($patchPath)
$probePath=Join-Path $integration 'PairedAttackClickProbe.cs';$probe=[IO.File]::ReadAllText($probePath)
$controlsPath=Join-Path $integration 'PairedActivationControls.cs';$controls=[IO.File]::ReadAllText($controlsPath)
$riderAttack=[IO.File]::ReadAllText((Join-Path $integration 'PairedRiderFullAttack.cs'))
$lifecyclePath=Join-Path $integration 'PairedActivationLifecycle.cs';$lifecycle=[IO.File]::ReadAllText($lifecyclePath)
$adapterPath=Join-Path $integration 'MountedMovementStateAdapter.cs';$adapter=[IO.File]::ReadAllText($adapterPath)
$controllerPath=Join-Path $integration 'MountedCombatController.cs';$controller=[IO.File]::ReadAllText($controllerPath)
$followThrough=[IO.File]::ReadAllText((Join-Path $integration 'MountedCombatController.ChargeFollowThrough.cs'))
# The harness runs the production HasRiderPlayerOperation where the hand-over asks for it. That the hand-over does ask so is pinned here.
if(-not$followThrough.Contains('HasRiderPlayerOperation(relationship.Rider, relationship.Mount, true)')){throw 'The hand-over no longer looks past a rider reaction that waits.'}
$terminalBranchesPath=Join-Path $integration 'NativeCommandTerminalBranches.cs';$terminalBranches=[IO.File]::ReadAllText($terminalBranchesPath)
$directInputPath=Join-Path $RepositoryRoot 'src/KingmakerMountedCombat/Diagnostics/NativeOrdinaryAttackInput.cs';$directInput=[IO.File]::ReadAllText($directInputPath)
$encounterPath=Join-Path $RepositoryRoot 'src/KingmakerMountedCombat/Diagnostics/CrowdedEncounterObserver.cs'
$encounter=[IO.File]::ReadAllText($encounterPath)
$persistenceText=[IO.File]::ReadAllText((Join-Path $integration 'MountedMovementPersistence.cs'))
# PR #70 R11-F1 (round 15): the pair participation's production persistence binding (capture of the active activation and partner turn; the restore
# that rebinds the activation and sets partnerContext).
$participationPath=Join-Path $integration 'PairedActivationPersistence.cs';$participation=[IO.File]::ReadAllText($participationPath)
# PR #70 R12-F4/R14-F5 (round 15): the production teardown sequence CompositionRoot and MountedLifecycleSubscriber delegate to, and the world drain.
# PR #70 R17-F1/R18-F2 (round 19): the production observer of the exact carrier's issuance (PathTo) and delivery (OnPathComplete).
$carrierPathObserver=[IO.File]::ReadAllText((Join-Path $integration 'MountedCarrierPathObserver.cs'))
$teardownPath=Join-Path $integration 'MountedServiceTeardownSequence.cs';$teardown=[IO.File]::ReadAllText($teardownPath)
$worldPath=Join-Path $integration 'MountedWorldService.cs';$worldText=[IO.File]::ReadAllText($worldPath)
$ownershipPath=Join-Path $integration 'GameMountedRelationshipService.Ownership.cs';$ownershipText=[IO.File]::ReadAllText($ownershipPath)
# PR #70 R12-F4 (round 16): the production relationship cleanup, movement-authority restoration and lifecycle ModDisable cleanup.
$runtimePath=Join-Path $integration 'KingmakerMountedPairRuntime.cs';$runtimeText=[IO.File]::ReadAllText($runtimePath)
$relationshipPath=Join-Path $integration 'GameMountedRelationshipService.cs';$relationshipText=[IO.File]::ReadAllText($relationshipPath)
$lifecycleSubscriberPath=Join-Path $integration 'MountedLifecycleSubscriber.cs';$lifecycleSubscriberText=[IO.File]::ReadAllText($lifecycleSubscriberPath)
# PR #70 R11-F1 (round 14): the saved-row DTOs, the archive envelope and the SELECTED archive codec, compiled whole with the installed Newtonsoft.Json
# (the file set scripts/Test-PersistenceData.ps1 compiles), and the persistence tests' archive builder.
$persistenceFiles=@('MountedSaveData.cs','SavedCombatData.cs','MountedLoadAdmissionPolicy.cs','MountedArchiveData.cs','MountedArchiveCodec.cs','NativeMountedSaveFormat.cs','RetainedNativeReentryPolicy.cs'|ForEach-Object{Join-Path $integration $_})+@((Join-Path $RepositoryRoot 'tests/Chunk7PersistenceTests.cs'))
$labRoot=[IO.Path]::GetFullPath((Join-Path $RepositoryRoot '../..'));$layout=(Get-Content -Raw -LiteralPath (Join-Path $labRoot 'environment-intake.json')|ConvertFrom-Json).requestedLayout
$newtonsoft=Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data/Managed/Newtonsoft.Json.dll';if(-not(Test-Path -LiteralPath $newtonsoft)){throw 'Installed Newtonsoft.Json.dll not found.'}
$domain=@(Get-ChildItem -LiteralPath (Join-Path $RepositoryRoot 'src/KingmakerMountedCombat/Domain') -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
$members=[ordered]@{
 'ADMISSION_ENUM'=(Extract $child 'internal enum MountedPairNativeAdmissionState')
 'CHILD_ATTACK_CLASS'=(Extract $child 'internal class MountedPairSingleAttack : UnitAttack')
 'APPROACH_PREFIX'=(Extract $patch 'internal static bool MountedAttackApproachPrefix(UnitCommand __instance)')
 'PROBE_CLASS'=(Extract $probe 'internal static class PairedAttackClickProbe')
 'REVALIDATE'=(Extract $controller 'private PairedAttackClickProbe.Approach RevalidateAdmittedClickRoute(UnitEntityData target, Vector3? established,')
 'ENDS_UNKEPT_STEP'=(Extract $controller 'private bool EndsUnkeptStep()')
 'CONTROLLER_REVALIDATE'=(Extract $controller 'private PairedAttackClickProbe.Approach RevalidateAdmittedClickRoute(UnitEntityData target, Vector3? established,')
 # PR-2 round 65: the controller's correspondence-exhaustion record, which RevalidateAdmittedClickRoute writes, for the HarnessController copy too.
 'CORRESPONDENCE_NOTE'=(ExtractRegion $controller '        // PR-2 round 65: decisions ended because their route-correspondence allowance' '        internal string LastFirstTickDeferral { get; private set; }')
 'CONTROLLER_CLICK_PROOF'=(ExtractRegion $controller '        // MMR-02 (review R4-F1; PR #70 R1-F1, R1-F7, R1-F9): the proof of an overridden turn-based click' '        // Review R4-F1: the proof for a carrier of a click-admitted turn-based order')
 'CONTROLLER_FRESH_LIFE'=(Extract $controller 'private static bool FreshExplicitClickTargetLifeAdmits(UnitEntityData target)')
 'CONTROLLER_RIDER_CLICK_ADMITTED'=(ExtractExpression $controller 'internal bool RiderMeleeClickAdmitted(UnitEntityData target) =>')
 'PAIR_CAPTURE_CLICK'=(Extract $controls 'internal static UnitAttack CaptureClickAttack(UnitCommand command, TurnController context)')
 'PAIR_ADMIT_CLICK'=(Extract $controls 'internal void AdmitPairedAttackClick(TurnController context, ref bool result, UnitAttack predicted)')
 'PAIR_GRANT'=(Extract $lifecycle 'internal float PairedMountGrantedMetres(TurnController turn, out bool step, out bool singleMove, out string reason, TurnController movementInput = null)')
 'PAIR_CAN_MOVE_MOUNT'=(Extract $lifecycle 'internal bool CanMovePairedMount(TurnController turn)')
 'PAIR_CAN_ADDRESS'=(Extract $lifecycle 'internal bool CanAddressActor(UnitEntityData actor, TurnController turn)')
 'PAIR_IS_PARTNER'=(ExtractExpression $lifecycle 'internal bool IsPartnerContext(TurnController turn) =>')
 'PAIR_PRESERVE_SELECTION'=(ExtractExpression $controls 'internal bool PreservePartnerSelection(TurnController turn) =>')
 'PAIR_SELECTED_INPUT'=(Extract $controls 'internal TurnController SelectedNativeInputContext(TurnController native)')
 'PAIR_PREDICTED_STANDARD'=(ExtractExpression $riderAttack 'private static UnitCommand PredictedStandard(TurnController context) =>')
 'PAIR_ATTACK_STEP'=(ExtractExpression $riderAttack 'private bool IsRiderAttackStep(TurnController context) =>')
 'PAIR_MOVEMENT_CONTEXT'=(Extract $controls 'internal TurnController PairedMovementContext(TurnController native)')
 'PAIR_BEGIN_PREPARATION'=(Extract $lifecycle 'private bool BeginPairedPreparation(TurnController turn)')
 'PAIR_BIND_FIRST_TICK_GATE'=(Extract $lifecycle 'internal void BindMountFirstTickGate(IMountedFirstTickGate gate, bool bind)')
 'PAIR_SUPPRESS'=(Extract $lifecycle 'internal bool SuppressPairedCandidate(CombatController.TBUnitInfo candidate)')
 'ADAPTER_BEGIN_GRANTED'=(Extract $adapter 'internal void BeginGrantedPreparation(TurnController turn, string identity)')
 'ADAPTER_REMAINING_GRANTED'=(Extract $adapter 'internal float RemainingGrantedMetres(UnitEntityData actor, bool step, bool singleMove)')
 'ADAPTER_ALLOCATION'=((ExtractRegion $adapter '        private sealed class Allocation' '        private readonly ActorAllocationLifetime') +
  (ExtractRegion ([IO.File]::ReadAllText((Join-Path $integration 'MountedMovementStateAdapter.MountMetres.cs'))) '        internal sealed class MoveTravelRecord' '        // Ordinary movement and the step in'))
 'ADAPTER_GET'=(Extract $adapter 'private Allocation Get(UnitEntityData mount)')
 'ADAPTER_TICK'=((ExtractExpression $adapter 'internal bool DecidesFirstTick(UnitEntityData mount) =>')+"`n"+(Extract $adapter 'internal string TickDelegated(TurnController inputTurn, UnitEntityData mount, ref float deltaTime, UnitEntityData attacker = null, Func<UnitEntityData, bool> paidBlow = null)'))
 'ADAPTER_STEP_ENDPOINT'=(ExtractRegion $adapter '        // PR #70 round 16 (R13-F5, R15-F1, R15-F2): the step-executable duration' '        // The agent''s own speed (MaxSpeed), contained')
 'ADAPTER_ORDER'=(Extract $adapter 'internal float RemainingOrderMetres(UnitEntityData actor, bool step, bool singleMove, out bool stepCounterBinds)')
 'ADAPTER_STEP_SPENT'=(Extract $adapter 'internal bool StepIsSpent(UnitEntityData actor)')
 'ADAPTER_HAS'=(Extract $adapter 'internal bool HasGrantedMovement(UnitEntityData actor, bool step, bool singleMove)')
 'ADAPTER_FIRST_TICK'=(Extract $adapter 'internal bool FirstTickOnly(UnitEntityData actor, bool step, bool singleMove)')
 'STEERING_KEEP_TO_WAY'=(ExtractRegion ([IO.File]::ReadAllText((Join-Path $integration 'MountedAgentSteering.cs'))) '        // What a place may be off and still be the same one' '        private static FieldInfo Field(')
 'CONTROLLER_ORDERED_ATTACKER'=(ExtractExpression $controller 'internal UnitEntityData OrderedAttacker =>')
 'CONTROLLER_STOCK_ROUTE'=(Extract $controller 'public bool TryRouteMountedStockAttack(UnitCommands commands, UnitCommand command)')
 'CONTROLLER_ACCEPT_REQUEST'=(Extract $controller 'private bool AcceptStockRequest(')
 'CONTROLLER_STOCK_CLICK'=(Extract $controller 'private MountedStockClick ObserveStockClick(')
 'CONTROLLER_STOCK_TARGET_LIFE'=(Extract $controller 'private static bool StockClickTargetCanContinue(')
 'CONTROLLER_STOCK_LIVE'=(ExtractExpression $controller 'private bool StockIntentCommandLive =>')
 'CONTROLLER_STOCK_REQUESTED'=(Extract $controller 'internal void ObserveStockAttackRequested(UnitEntityData unit, UnitEntityData target)')
 'CONTROLLER_BIND_REQUEST'=(Extract $controller 'internal void BindObservedStockRequest(UnitCommands commands, UnitCommand command)')
 'APPROACH_FAILURE'=(Extract $command 'private sealed class ApproachFailure : InvalidOperationException')
 'RECORD_END_CAUSE'=(Extract $command 'internal void RecordEndCause(MountedAttackEndCause cause, string detail,')
 'END_AFTER_FAULT'=(Extract $command 'private void EndAfterFault(Exception exception, string phase)')
 'TARGET_LIFE'=(Extract $command 'private bool TargetLifeAdmits(UnitEntityData unit)')
 'OWN_MOVES_AND_PRE_START'=(ExtractRegion $command 'internal UnitMoveTo DelegatedMove => delegatedMove;' '        // A Hold that arrived while this command waited in the native queue')
 'CAN_MOVE_AFTER_START'=(ExtractExpression $command 'public override bool CanMoveAfterStart =>')
 'ON_START'=((Extract $command 'protected override void OnStart()') + (Extract $command 'private void LogNativePlan()'))
 'ON_TICK'=(Extract $command 'protected override void OnTick()')
 'TARGET_INVALIDATION'=(Extract $command 'private bool TryEndExpectedTargetInvalidation()')
 'ON_ENDED'=(Extract $command 'protected override void OnEnded(bool raiseEvent = true)')
 'TICK_APPROACH'=(Extract $command 'private void TickApproach()')
 'REPATH'=(Extract $command 'private bool Repath(string cause, bool targetDrift = false)')
 'BEGIN_DELEGATED'=(Extract $command 'private bool BeginDelegatedMove()')
 'STOP_DELEGATED'=(Extract $command 'private void StopDelegatedMove(bool requireSuccess)')
 'FORBID_APPROACH'=(Extract $command 'internal void ForbidApproach()')
 'SUCCESSOR_STEERS'=(ExtractExpression $command 'private bool SuccessorSteersMount(UnitCommands commands, UnitMoveTo exactMove) =>')
 'CARRIER_CLEANUP_CLASS'=(Extract $command 'internal sealed class MountedCarrierCleanup')
 'CARRIER_PATH_OBSERVER'=(Extract $carrierPathObserver 'internal static class MountedCarrierPathObserver')
 'CARRIER_PATH_HOOKS'=(ExtractRegion $patch '            internal static void CarrierPathRequestPrefix(UnitMovementAgent __instance, out Pathfinding.Path __state)' '            internal static bool CompleteMovementPrefix(UnitMovementAgent __instance)')
 'DEFERRED_CARRIER'=(ExtractRegion $command '        // PR-1 review R1-F4: a carrier waiting behind older work.' '        private void TickApproach()')
 'APPROACHING_BEFORE_ATTACK'=(ExtractRegion $command '        // PR-1 review R1-F8: also before native start' '        internal bool ValidateNativeSequenceTarget()')
 'START_CHILD'=(Extract $command 'private bool EndIfTheRideTookTheStrike()')+"`n"+(Extract $command 'private void StartChildAttack()')
 'OBSERVE_ADMISSION'=(Extract $command 'private void ObserveNativeAdmission(MountedPairNativeAdmissionState state)')
 'ON_ACTION'=(Extract $command 'protected override ResultType OnAction()')
 # PR #75 review round 3: the production in-routine continuation (native UnitAttack.UpdateTarget's rule over the actor's remembered enemies).
 'COMMAND_CONTINUE_ROUTINE'=(Extract $command 'private void TryContinueRoutineOnNextTarget()')
 'COMMAND_VALIDATE_SEQUENCE'=(Extract $command 'internal bool ValidateNativeSequenceTarget()')
 # PR #73 review: the production silent-Bite Hoof calls OnAction makes (the decision and containment are the real Domain HorseBiteHoofPresentation).
 'HOOF_PREPARE'=(ExtractExpression $command 'private void PrepareHoofAfterSilentBite() =>')
 'HOOF_PRESENT'=(Extract $command 'private void PresentHoofAfterSilentBite()')
 'CONTROLLER_RETIREMENT'=(ExtractRegion $controller '        private bool RetireSupersededPlayerOrder()' '        // PR-1 review R1-F2/R3-F1: native promotion')
 'CONTROLLER_RETAINED_SUPERSEDED'=(ExtractExpression $controller 'private bool RetainedOrderSuperseded() =>')
 'CONTROLLER_ADMIT_EXPLICIT'=(Extract $controller 'internal bool AdmitQueuedExplicitRun(MountedPairSingleAttack command)')
 'CONTROLLER_OBSERVE_ACCEPTED'=(Extract $controller 'internal void ObserveAcceptedWork(UnitCommands container, UnitCommand command, MountedAcceptedWorkRoute route)')
 'CONTROLLER_COMMAND_NEEDS_APPROACH'=(Extract $controller 'private static bool CommandNeedsApproach(UnitCommand command)')
 'CONTROLLER_OWN_DELEGATED'=(ExtractExpression $controller 'internal bool IsOwnDelegatedMove(UnitCommand command) =>')
 'CONTROLLER_CLICK'=(ExtractRegion $controller '        internal long ForeignSelectionWriteCount' '        internal MountedRetainedOrderLedger RetainedOrder => retainedOrder;')
 'CONTROLLER_OWNERSHIP'=(ExtractRegion $controller '        // PR-1 review R1-F11 (round 4): ownership of each actor' '        private void ClearStockAttackIntent(string reason, bool countCancellation)')
 'CONTROLLER_CLEAR_INTENT'=(Extract $controller 'private void ClearStockAttackIntent(string reason, bool countCancellation)')
 'CONTROLLER_INTERRUPT_OWNED'=(Extract $controller 'private void InterruptOwnedCommand(MountedPairAttackCommand command, MountedAttackEndCause cause, string reason)')
 'CONTROLLER_SWEEP'=(Extract $controller 'private void SweepFinishedCommand()')
 'CONTROLLER_PROBE'=(Extract $controller 'private bool PlannedStrikeAdmissibleNow(MountedCombatActionKind action, UnitEntityData target)')
 'CONTROLLER_FOLLOW_THROUGH'=(ExtractExpression $controller 'private bool FollowThroughStrikeAdmissibleNow(UnitEntityData target) =>')
 'CONTROLLER_SETTLE_TERMINAL'=(Extract $controller 'private void SettleOrderTerminal(MountedPairAttackCommand command, bool stockIntentOwned, MountedAttackTerminalKind terminal,')
 'CONTROLLER_HANDOFF'=(ExtractRegion $controller '        // alpha.8 playtest (section 5): the order handoff past a fallen target (MountedOrderHandoffPolicy).' '        // alpha.8 playtest (section 4): whether hovering this hostile')
 'CONTROLLER_PARTNER_CURSOR'=(ExtractRegion $controller '        // alpha.8 playtest (section 4): whether hovering this hostile' '        internal long RiderSpecificTerminalCount')
 'CONTROLLER_FINISH_TB'=(Extract $controller 'private void FinishTurnBasedIntent(string feedback, string trace, bool distinctActorRefusal)')
 'CONTROLLER_CANCEL_RETIRE'=(Extract $controller 'private void RetireOrderForCancel(string reason, bool ordinaryRetarget)')
 'CONTROLLER_INVALIDATION'=(Extract $controller 'private void RetireOrderOnTargetInvalidation()')
 'CONTROLLER_TRY_RETIRE'=(Extract $controller 'private bool TryRetireStockIntent(UnitEntityData rider, UnitEntityData mount, bool turnBased)')
 'CONTROLLER_STRIKE_ADMISSIBLE'=(ExtractExpression $controller 'private bool StockIntentStrikeAdmissibleNow() =>')
 'ADMIT_EXPLICIT_PROMOTION'=(Extract $patch 'internal static bool AdmitExplicitPromotion(MountedPairSingleAttack command, MountedCombatController owner)')
 'CONTROLLER_CANCEL_CORE'=(Extract $controller 'private void CancelCore(string reason, bool ordinaryRetarget, bool modDisableYieldsSuccessor = false, bool forStick = false)')
 'CONTROLLER_MOUNT_LEFT'=(ExtractExpression $controller 'private bool MountCommandLeftToNative() =>')
 'CONTROLLER_IF_INVALID'=(Extract $controller 'private bool RetireOrderIfTargetInvalid(bool targetValid)')
 'CONTROLLER_PLAN_DISPATCH'=(Extract $controller 'private MountedDispatchPlan PlanStockDispatch(UnitEntityData rider, UnitEntityData mount, UnitEntityData target, bool turnBased, bool targetValid,')
 'CONTROLLER_STATIONARY'=(ExtractExpression $controller 'private bool StationaryStrikeAdmissible(UnitEntityData target) =>')
 'OUTCOME_CLASS'=(Extract $command 'internal sealed class MountedPairAttackOutcome')
 'CLICK_RESULT_ENUM'=(Extract $controller 'internal enum MountedCombatClickResult')
 'COMMAND_DESCRIBE_OUTCOME'=(Extract $command 'private MountedPairAttackOutcome DescribeOutcome(MountedActorCapabilityBlock capabilityBlock, string actorName)')
 'COMMAND_REPORT_TERMINAL'=(Extract $command 'private void ReportTerminalOnce()')
 'COMMAND_TARGET_REASON'=(Extract $command 'private string TargetInvalidationReason()')
 'COMMAND_RECORD_TARGET_INVALIDATION'=(Extract $command 'internal void RecordTargetInvalidation()')
 'CONTROLLER_HANDLE_TERMINAL'=(Extract $controller 'private void HandleCommandTerminal(')
 'CONTROLLER_DESCRIBE_FAILURE'=(Extract $controller 'private string DescribeTerminalFailure(MountedPairAttackOutcome outcome, MountedAttackEndCause cause, MountedActorCapabilityBlock causalBlock)')
 'CONTROLLER_DESCRIBE_UNEXECUTED'=(Extract $controller 'private string DescribeUnexecutedTerminal(MountedPairAttackOutcome outcome, MountedAttackEndCause cause, MountedActorCapabilityBlock causalBlock)')
 'CONTROLLER_DRIVE'=(Extract $controller 'private void TryDriveStockAttackIntent()')
 'CONTROLLER_EXECUTE'=(Extract $controller 'private MountedCombatClickResult TryExecuteAction(')
 'CONTROLLER_PROPOSAL'=(Extract $controller 'private void ObserveAutomaticProposal(UnitAttack proposal, bool ownerIsRider, bool turnBased)')
 'CONTROLLER_TIE'=(Extract $controller 'private UnitEntityData ResolveEqualRankTie(UnitEntityData rider, UnitEntityData proposed, UnitAttack proposal)')
 'CONTROLLER_ADMIT_AUTOMATIC'=(Extract $controller 'internal bool AdmitQueuedAutomaticRun(MountedPairSingleAttack command)')
 'CONTROLLER_ADMISSION_DECISION'=(ExtractRegion $controller '        // ---- PR-1 round 11 (R10-F1..F4): one current admission decision' '        // ---- end of the automatic-order admission decision ----')
 'CONTROLLER_MOVEMENT_FORBIDDEN'=(Extract $controller 'private bool AutomaticMovementForbidden(UnitEntityData rider)')
 'CONTROLLER_END_QUEUED'=(Extract $controller 'private void EndQueuedCommand(MountedPairSingleAttack command, string reason)')
 'CONTROLLER_CAPTURE_CONTEXT'=(Extract $controller 'private MountedCombatActionContext CaptureContext(')
 'CONTROLLER_IN_COMBAT'=(Extract $controller 'private bool IsPairInCombat()')
 'CONTROLLER_TRY_CONTAIN'=(Extract $controller 'private void TryContain(string phase, Action step)')
 'CONTROLLER_CANCEL'=(ExtractExpression $controller 'public void Cancel(string reason) =>')
 'COMMAND_OPTIONAL_RANGED'=(Extract $command 'private static string DescribeOptionalRangedState(object weapon, params string[] terms)')
 'COMMAND_ADMIT_UNCONSCIOUS'=(Extract $command 'internal void AdmitTargetUnconsciousWhenOrdered()')
 'COMMAND_RECORD_NATIVE_TERMINAL'=(Extract $command 'internal void RecordNativeTerminal(MountedNativeTerminalBranch branch, MountedActorCapabilityBlock block)')
 'COMMAND_TARGET_INVALID_NOW'=(Extract $command 'internal bool TargetInvalidNow()')
 # The start of the native attack: the mount's Pounce is decided and planned here.
 'COMMAND_START_NATIVE_ATTACK'=(ExtractRegion $command '        private bool mountPounce;' '        private void LogNativePlan()')
 'COMMAND_CREATE_VALIDATE_CHILD'=(Extract $command 'private void CreateAndValidateChildAttack()')
 'CONTROLLER_EVALUATE_ACTOR'=(Extract $controller 'private MountedCombatActionAvailability EvaluateStockActor(MountedCombatActionKind action, UnitEntityData target,')
 'CLICK_ASSIGNMENT_HOOK'=(Extract $patch 'internal static void ClickManualTargetAssignment(UnitCombatState combatState, UnitEntityData target)')
 'TERMINAL_CAPTURE_CAN_ACT'=(ExtractExpression $terminalBranches 'internal static int CaptureCanAct(bool canAct) =>')
 'TERMINAL_TB_FORCE_FINISH'=(Extract $terminalBranches 'internal static void TurnBasedForceFinish(UnitCommand command, UnitCommand.ResultType result, int canActObservation)')
 'TERMINAL_RUNNING_SITE'=(Extract $terminalBranches 'internal static void InterruptAtRunningSite(UnitCommand command, bool raiseEvent, int canActObservation)')
 'TERMINAL_RECORD'=(Extract $terminalBranches 'private static void Record(UnitCommand command, MountedNativeTerminalBranch branch)')
 'POINTER_TICK_PREFIX'=(Extract $patch 'internal static void PointerTickPrefix()')
 'STORED_DISPATCH'=(Extract $patch 'internal static bool DispatchStoredClick(IClickEventHandler handler')
 'STORED_OBSERVERS'=(ExtractRegion $encounter '        private static void Dispatch(IClickEventHandler handler' '        private static void Handled(bool __result)')
 'POINTER_TICK_POSTFIX'=(Extract $patch 'internal static void PointerTickPostfix()')
 'BIND_SCOPED_TARGET'=(Extract $patch 'internal static void BindScopedDispatchTarget(UnitEntityData target, object turn)')
 'BEGIN_SCOPED_DISPATCH'=(Extract $patch 'internal static void BeginScopedInputDispatch(UnitEntityData target, object turn)')
 'END_SCOPED_DISPATCH'=(ExtractExpression $patch 'internal static void EndScopedInputDispatch() =>')
 'NATIVE_INPUT_CLICK'=(Extract $directInput 'internal bool Click(bool respectNativeAdmission = true, int button = 0)')
 'CONTROLLER_OWNS_UNIFIED'=(Extract $controller 'internal bool OwnsExactUnifiedMountCommand(UnitCommand command)')
 'CONTROLLER_OWNS_PAIRED'=(Extract $controller 'internal bool OwnsExactPairedNativeCommand(UnitCommand command)')
 'CONTROLLER_OVERRIDE_MOUNT'=(Extract $controller 'public bool TryOverrideMountTurnMovement(')
 'CONTROLLER_RUN_KEEPS_HOLD'=(Extract $controller 'internal bool NativeRunKeepsHold(UnitEntityData owner, UnitCommand command, bool fromQueue, bool doNotClearQueue)')
 # The mount's attack after a charge: the production record, drain hand-over, order identity and summary.
 'CONTROLLER_FOREIGN_QUEUED'=(Extract $controller 'private static int CountForeignQueued(UnitEntityData unit, bool reactionMayWait)')
 'CONTROLLER_PLAYER_OPERATION'=((Extract $controller 'private bool HasRiderPlayerOperation(UnitEntityData rider, UnitEntityData mount, bool reactionsMayWait = false)').Replace('HasRiderPlayerOperation(','ReadPlayerOperation('))
 'CONTROLLER_CHARGE_SLOT'=($followThrough.Substring($followThrough.IndexOf('        private string lastStockChargeSlot, lastMountedChargeSlot;')) -replace '\r?\n    }\r?\n}\s*$','')
 'CONTROLLER_CHARGE_FOLLOW_THROUGH'=((ExtractRegion $followThrough '        private long orderSequence;' '        private string lastRejectedChargeClick;') -creplace '\bChargeOwner\b','HarnessChargeOwner' -replace '\bCultureInfo\b','System.Globalization.CultureInfo')
 'CONTROLLER_COMMIT_PROVISIONAL'=(Extract $controller 'private bool CommitAcceptedProvisional(')
 'PAIR_ELIGIBLE'=(Extract $lifecycle 'internal bool NativeActorEligibleForCommand(UnitEntityData actor, UnitCommand command)')
 'ADAPTER_PHYSICAL_SPEED'=(Extract $adapter 'internal static float PhysicalSpeedOf(UnitEntityData actor)')
 'ADAPTER_NOMINAL_SPEED'=(Extract $adapter 'internal static float NominalSpeedOf(UnitEntityData actor)')
 'PERSISTENCE_ROWS'=(Extract ([IO.File]::ReadAllText((Join-Path $integration 'MountedMovementPersistence.cs'))) 'internal static class MountedMovementPersistenceRows')
 'ADAPTER_CAPTURE_PERSISTENCE'=(ExtractRegion $persistenceText '        internal SavedMovementAllocation[] CapturePersistence()' '        internal void RestorePersistence(')
 'ADAPTER_RESTORE_PERSISTENCE'=(Extract $persistenceText 'internal void RestorePersistence(SavedMovementAllocation[] saved, IDictionary<string, UnitEntityData> actors)')
 'ADAPTER_TURN_MEMBERS'=(ExtractRegion $adapter '        private static readonly BindingFlags Flags' '        private static readonly FieldInfo ForceModeField')
 'ADAPTER_TURN_PROPERTY'=(ExtractExpression $adapter 'private static PropertyInfo Property(string name) =>')
 'ADAPTER_TURN_FIELD'=(ExtractExpression $adapter 'private static FieldInfo Field(string name) =>')
 'ADAPTER_COPY_TO_CONTEXT'=(Extract $adapter 'internal void CopyGrantedMovementToContext(TurnController turn)')
 'ADAPTER_SHOWS_SPENT'=(ExtractExpression $adapter 'private static bool ShowsSpentStep(Allocation allocation, TurnController turn) =>')
 'ADAPTER_CHARGED_STEP'=(Extract $adapter 'internal float ChargedStepMetres(TurnController turn)')
 'ACCEPTED_WORK_ROUTING'=(Extract $patch 'internal static class MountedAcceptedWorkRouting')
 'CONTROLLER_RETAINED_PAIR_COMMANDS'=(ExtractExpression $controller 'internal bool HasRetainedPairCommands =>')
 'INTERNAL_RUN_POSTFIX'=(Extract $patch 'internal static void InternalRunPostfix(UnitCommands __instance, UnitCommand cmd, bool fromQueue)')
 'CONTROLLER_OBSERVE_OUTSTANDING'=(Extract $controller 'internal void ObserveOutstandingAssignment(UnitCommands container, UnitCommand command, MountedAcceptedWorkRoute route)')
 'CONTROLLER_OBSERVES_ACTOR'=(Extract $controller 'internal bool ObservesOutstandingActor(UnitCommands container)')
 'PAIR_STEP_FINAL'=(ExtractExpression $lifecycle 'internal bool PairedMountStepCounterFinal(float tick) =>')
 'PAIR_GRANT_PRICED'=(Extract $lifecycle 'internal float PairedMountGrantedMetres(TurnController turn, out bool step, out bool singleMove, out string reason, out bool stepCounterBinds,')
 'ADAPTER_STEP_FINAL'=(Extract $adapter 'internal bool StepCounterFinal(UnitEntityData actor, float tick)')
 'CONTROLLER_APPLY_EFFECTS'=(Extract $controller 'private void ApplyAcceptanceEffects(FirstTickProposal p)')
 'PAIR_REMEMBER_INPUT'=(Extract $controls 'internal void RememberPairedMovementInput()')
 'PAIR_MOVEMENT_INPUT'=(ExtractExpression $controls 'private TurnController MovementInputContext(TurnController turn) =>')
 'PAIR_CAPTURE_PARTICIPATION'=(Extract $participation 'internal SavedPairedState CaptureParticipation()')
 'PAIR_RESTORE_PARTICIPATION'=(Extract $participation 'internal void RestoreParticipation(SavedPairedState pair, IDictionary<string, UnitEntityData> actors, bool turnBased)')
 'PAIR_CAPTURE_ACTOR_PARTICIPATION'=(ExtractExpression $participation 'private static SavedParticipation CaptureParticipation(PairedActorSnapshot actor) =>')
 'TEARDOWN_SEQUENCE'=(Extract $teardown 'internal static class MountedServiceTeardownSequence')
 'WORLD_SETTLE_OUTSTANDING'=(Extract $worldText 'internal bool SettleOutstandingPairCleanup()')
 # PR #70 R11-F8 (round 15): the production custody lookups (PatchBridge World/Owner(commands)/CombatFor(commands)/Pairs), the world roster and the
 # relationship's ownership transitions over the real Domain MountedPairRegistry.
 'PATCH_BRIDGE_WORLD'=(ExtractExpression $patch 'internal static MountedWorldService World =>')
 'PATCH_BRIDGE_OWNER_COMMANDS'=(ExtractExpression $patch 'internal static GameMountedRelationshipService Owner(UnitCommands commands) =>')
 'PATCH_BRIDGE_COMBAT_FOR_COMMANDS'=(ExtractExpression $patch 'internal static MountedCombatController CombatFor(UnitCommands commands) =>')
 'PATCH_BRIDGE_PAIRS'=(ExtractExpression $patch 'internal static MountedPairServices[] Pairs =>')
 'WORLD_PAIRS'=(ExtractExpression $worldText 'internal MountedPairServices[] Pairs =>')
 'WORLD_FOR_COMMANDS'=(Extract $worldText 'internal MountedPairServices ForCommands(UnitCommands commands)')
 'RELATIONSHIP_COMMIT_OWNERSHIP'=(ExtractExpression $ownershipText 'private void CommitOwnership() =>')
 'RELATIONSHIP_COMPLETE_OWNERSHIP'=(Extract $ownershipText 'private void CompleteOwnershipAttempt()')
 'RELATIONSHIP_REFRESH_OWNERSHIP'=(Extract $ownershipText 'internal void RefreshOwnership()')
 'RELATIONSHIP_REFRESH_RETIRED'=(Extract $ownershipText 'internal void RefreshRetiredOwnership()')
 # PR #70 R12-F4 (round 16): production disable/unload cleanup through the relationship, the real Domain coordinator and the runtime restoration.
 'RELATIONSHIP_DISMOUNT'=(Extract $relationshipText 'public TransitionResult Dismount(CleanupTrigger trigger)')
 'RELATIONSHIP_MOUNT_COMMAND_OWNED'=(ExtractExpression $relationshipText 'private bool MountCommandOwnedByPair(')
 'RELATIONSHIP_CANCEL_IMPORT'=(Extract $ownershipText 'internal void CancelSavedOwnershipImport()')
 'RELATIONSHIP_TEARDOWN_READY'=(ExtractExpression $ownershipText 'internal bool AllTeardownOwnersReady =>')
 'RUNTIME_SUCCESSOR'=(ExtractRegion $runtimeText '        // PR #70 R12-F4 (round 16): set by the pair''s relationship service' '        public string ValidateMountedInvariants()')
 'RUNTIME_RESTORE_MOVEMENT'=(Extract $runtimeText 'public void RestoreMovementAuthority(MountedPair pair, CleanupTrigger trigger)')
 'RUNTIME_CLEAR_PREPARED'=(Extract $runtimeText 'public void ClearPreparedPairWhenUnmounted()')
 'RUNTIME_RELEASE_REFERENCES'=(Extract $runtimeText 'private void TryReleasePreparedReferences()')
 'RUNTIME_SHOULD_PLACE'=(Extract $runtimeText 'private static bool ShouldPlaceRiderAfterCleanup(CleanupTrigger trigger)')
 'LIFECYCLE_MOD_DISABLE'=(ExtractRegion $lifecycleSubscriberText '        internal bool HandleModDisable()' '        internal IReadOnlyList<NativeLifecycleDeliveryRecord> SnapshotNativeDeliveries()')
 'LIFECYCLE_CLEANUP'=(Extract $lifecycleSubscriberText 'private bool Cleanup(NativeLifecycleBoundary boundary, string source, CleanupTrigger trigger, string detail = null)')
 'LIFECYCLE_CLEANUP_OWNER'=(Extract $lifecycleSubscriberText 'private bool CleanupOwner(GameMountedRelationshipService owner, NativeLifecycleBoundary boundary, string source,')
 'WORLD_VISIT'=(Extract $worldText 'internal Exception[] Visit(Action<MountedPairServices> action)')
 'CONTROLLER_OWNS_MOTION'=(ExtractExpression $controller 'internal bool OwnsMountMotionCommand(UnitCommand command) =>')
 'CONTROLLER_GROUND_COMPLETE'=(Extract $controller 'public void CompleteGroundCommandAdmission(UnitEntityData routedUnit)')
 'CONTROLLER_GROUND_RELEASE'=(ExtractRegion $controller '        internal int ModDisableGroundMoveReleases { get; private set; }' '        private void CancelRiderTurnGroundMovement()')
 'CONTROLLER_GROUND_CANCEL'=(Extract $controller 'private void CancelRiderTurnGroundMovement()')
 'CONTROLLER_HANDLE_DISMOUNTING'=(Extract $controller 'private void HandleDismounting(CleanupTrigger trigger)')
 'RUNTIME_CANCEL_MOVE'=(Extract $runtimeText 'public void CancelMountMovement()')
 'RUNTIME_CANCEL_MOVE_TRIGGER'=(Extract $runtimeText 'public void CancelMountMovement(CleanupTrigger trigger)')
}
# Mounted ranged provocation (owner report 2026-12-09): the whole production bridge (its pair facts and class) and the PatchMethods helpers the
# three bound native call sites call, over the template's facade of the installed engagement controller. -WithoutRangedProvocationBridge
# splices none of them and compiles the template with every call site unbound: the installed game without the repair. That run is the
# reproduction's baseline (it also accepts a -RepositoryRoot that predates the repair) and its mutation check; its failures are expected.
$bridgePath=Join-Path $integration 'MountedRangedProvocationBridge.cs'
if(-not$WithoutRangedProvocationBridge){
 $bridgeText=[IO.File]::ReadAllText($bridgePath)
 $members['RANGED_PROVOCATION_PAIR']=(Extract $bridgeText 'internal struct MountedProvocationPair')
 $members['RANGED_PROVOCATION_BRIDGE']=(Extract $bridgeText 'internal sealed class MountedRangedProvocationBridge')
 # Leaving reach (owner decision 2026-12-24): the whole production adapter; its two postfixes are in the hooks' region.
 $members['LEAVING_ADAPTER']=(Extract ([IO.File]::ReadAllText((Join-Path $integration 'MountedLeavingAdapter.cs'))) 'internal static class MountedLeavingAdapter')
 $members['RANGED_PROVOCATION_HOOKS']=(ExtractRegion $patch '            // Mounted ranged provocation: the helpers the three bound call sites call' '            // (end of the mounted ranged provocation helpers)')
}
$text=[IO.File]::ReadAllText($TemplatePath);foreach($entry in $members.GetEnumerator()){$marker='/* '+$entry.Key+' */';if(-not$text.Contains($marker)){throw ('Template lacks '+$marker)};$text=$text.Replace($marker,$entry.Value)}
$actual=Join-Path $OutputDirectory 'actual.cs';[IO.File]::WriteAllText($actual,$text)
$exe=Join-Path $OutputDirectory 'actual.exe'
$compiler='C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe'
if(-not(Test-Path -LiteralPath $compiler)){$vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe';if(Test-Path -LiteralPath $vswhere){$compiler=[string](@(& $vswhere -latest -products * -find 'MSBuild\**\Bin\Roslyn\csc.exe')|Select-Object -First 1)}}
if(-not$compiler -or -not(Test-Path -LiteralPath $compiler)){throw 'csc.exe not found.'}
$compile=@('/nologo','/langversion:7.3','/target:exe','/warn:0',('/out:'+$exe),('/reference:'+$newtonsoft),$actual)+$domain+$persistenceFiles
if($WithoutRangedProvocationBridge){$compile=@('/define:KMC_WITHOUT_RANGED_PROVOCATION_BRIDGE')+$compile}
# The installed Newtonsoft.Json's converters reference the installed UnityEngine assemblies (metadata only; the harness's own facade types are unrelated).
foreach($dependency in @('Newtonsoft.Json.dll','UnityEngine.dll','UnityEngine.CoreModule.dll')){$source=Join-Path ([IO.Path]::GetDirectoryName($newtonsoft)) $dependency;if(Test-Path -LiteralPath $source){Copy-Item -LiteralPath $source -Destination (Join-Path $OutputDirectory $dependency) -Force}}
& $compiler @compile; if($LASTEXITCODE-ne0){throw 'Actual attack path members did not compile.'}
$timer=[Diagnostics.Stopwatch]::StartNew();$lines=@(& $exe);$code=$LASTEXITCODE;$timer.Stop();$lines|Write-Host
$pass=@($lines|Where-Object{$_-cmatch'^PASS '}).Count;$fail=@($lines|Where-Object{$_-cmatch'^FAIL '}).Count
$inputs=@($encounterPath,$commandPath,$childPath,$patchPath,$probePath,$controlsPath,$lifecyclePath,$adapterPath,$controllerPath,$terminalBranchesPath,$directInputPath,(Join-Path $integration 'MountedMovementPersistence.cs'),$participationPath,$teardownPath,$worldPath,$ownershipPath,$runtimePath,$relationshipPath,$lifecycleSubscriberPath,$TemplatePath)+$(if($WithoutRangedProvocationBridge){@()}else{@($bridgePath)})+$domain+$persistenceFiles|ForEach-Object{[pscustomobject]@{path=$_;sha256=(Get-FileHash -LiteralPath $_).Hash.ToLowerInvariant()}}
@{passes=$pass;failures=$fail;seconds=$timer.Elapsed.TotalSeconds;nativeProof=$false;exitCode=$code;rangedProvocationBridgeBound=(-not$WithoutRangedProvocationBridge);inputs=$inputs;actualSha256=(Get-FileHash -LiteralPath $actual).Hash.ToLowerInvariant()}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $OutputDirectory 'receipt.json')
# The unbound run is expected to fail its mounted cases, never to crash or to run nothing: the executable must have counted every check itself.
if($WithoutRangedProvocationBridge){$total=@($lines|Where-Object{$_-cmatch'^TOTAL PASS=\d+ FAIL=\d+$'});$printed=if($total.Count-eq1 -and $total[0]-cmatch'^TOTAL PASS=(\d+) FAIL=(\d+)$'){@([int]$Matches[1],[int]$Matches[2])}else{$null};$sent=@($lines|Where-Object{$_-cmatch'^PRINTED PASS=\d+ FAIL=\d+$'});$sentCounts=if($sent.Count-eq1 -and $sent[0]-cmatch'^PRINTED PASS=(\d+) FAIL=(\d+)$'){@([int]$Matches[1],[int]$Matches[2])}else{$null};if($null-eq$printed -or $null-eq$sentCounts -or $printed[0]-le0 -or $sentCounts[0]-ne$pass -or $sentCounts[1]-ne$fail -or $printed[0]-gt$pass -or $printed[1]-ne$fail -or $code-ne$(if($fail-eq0){0}else{1})){throw 'The attack path harness without the ranged provocation bridge did not complete (the lines it printed, the lines received, its own totals and its exit code must agree).'};Write-Host ('MOUNTED ATTACK PATH HARNESS WITHOUT THE RANGED PROVOCATION BRIDGE: PASS '+$pass+' FAIL '+$fail+' (the installed game without the repair; offline, not native evidence)');if($fail-ne0){exit 1};exit 0}
$boundSent=@($lines|Where-Object{$_-cmatch'^PRINTED PASS=\d+ FAIL=\d+$'});$allTotals=@($lines|Where-Object{$_-cmatch'^TOTAL PASS='});$boundTotal=@($allTotals|Where-Object{$allTotals.Count-eq1 -and $_-cmatch'^TOTAL PASS=(\d+) FAIL=0$'-and[int]$Matches[1]-gt0-and[int]$Matches[1]-le$pass});if($code-ne0 -or $pass-eq0 -or $fail-ne0){throw 'Actual attack path harness regressed.'};if($boundSent.Count-ne1 -or $boundTotal.Count-ne1 -or $boundSent[0]-cne('PRINTED PASS='+$pass+' FAIL=0')){throw 'The attack path harness did not complete (the lines it printed and the lines received must agree, with its own total).'}
Write-Host ('MOUNTED ATTACK PATH HARNESS PASS '+$pass+'/0 (offline, not native evidence)')
