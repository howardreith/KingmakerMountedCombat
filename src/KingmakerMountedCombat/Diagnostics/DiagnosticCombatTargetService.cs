using System;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using KingmakerMountedCombat.Logging;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Groups;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed class DiagnosticCombatTargetService :
        IUnitLifeStateChanged,
        IGlobalRulebookHandler<RuleAttackWithWeapon>,
        IGlobalRulebookHandler<RuleDealDamage>,
        IDisposable
    {
        private const int DiagnosticDurabilityTemporaryHitPoints = 128;
        private const int RepeatedNativeSequenceTemporaryHitPoints = 4096;
        private const string DiagnosticDurabilitySource = "KMC diagnostic target durability";
        private const string RuntimeGroupPrefix = "KMC.RuntimeHostile.";
        private static readonly FieldInfo AiBackingField = typeof(UnitEntityData).GetField(
            "m_AiEnabled",
            BindingFlags.Instance | BindingFlags.NonPublic);
        private readonly IModLogger logger;
        private readonly int durabilityTemporaryHitPoints;
        private readonly DiagnosticCombatTargetLifecycle lifecycle = new DiagnosticCombatTargetLifecycle();
        private readonly IDisposable lifeStateSubscription;
        private BlueprintFaction runtimeFaction;
        private bool borrowedNativeFaction;
        private UnitGroup runtimeGroup;
        private string runtimeGroupId;
        private UnitEntityData target;
        private UnitEntityData expectedRider;
        private UnitEntityData expectedMount;
        private DiagnosticNonPairPartyAiLease nonPairPartyAiLease;
        private UnitEntityData combatMemoryObserver;
        private UnitEntityData combatMemoryTarget;
        private UnitGroup combatMemoryObserverGroup;
        private UnitGroup combatMemoryTargetGroup;
        private ModifiableValue.Modifier targetDurabilityModifier;
        private bool targetDurabilityLeaseRequired;
        private bool targetDurabilityLeaseActive;
        private bool targetBrainActiveBefore;
        private bool targetBrainLeaseActive;
        private bool targetSleeplessBefore;
        private bool targetSleeplessLeaseActive;
        private bool combatMemoryQueued;
        private bool combatMemoryRemoved = true;
        private readonly ExpectedAttackDispatchLedger expectedAttackDispatchLedger =
            new ExpectedAttackDispatchLedger();
        private bool runtimeFactionDestroyPending;
        private bool disposed;

        public string CreatedRuntimeGroupId { get; private set; }

        public string BlueprintEmptyHandWeaponBlueprintId { get; private set; }

        public string TargetNativeSingleAttackWeaponBlueprintId { get; private set; }

        public string TargetNativeSingleAttackSlot { get; private set; }

        public int TargetPrimaryMainAttacks { get; private set; }

        public int TargetSecondaryMainAttacks { get; private set; }

        public int AdditionalLimbCountBefore { get; private set; }

        public int AdditionalLimbCountAfter { get; private set; }

        public bool NoWeaponProvisioningMutation { get; private set; }

        public bool TargetPrimaryHandHasItem { get; private set; }

        public bool TargetWeaponUsesEmptyHandFallback { get; private set; }

        public bool TargetNativeSingleAttackWeaponIsNatural { get; private set; }

        public bool TargetNativeSingleAttackWeaponIsMelee { get; private set; }

        public bool TargetHasNoLoot { get; private set; }

        public bool RawAiBackingDisabled { get; private set; }

        public bool TargetBrainActiveBefore => targetBrainActiveBefore;

        public bool TargetBrainLeaseAcquired { get; private set; }

        public bool TargetEffectiveAiEnabledDuringBrainLease { get; private set; }

        public int TargetBrainLeaseValidationCount { get; private set; }

        public bool TargetBrainLeaseViolationObserved { get; private set; }

        public bool TargetBrainSuppressedAtClick { get; private set; }

        public bool TargetBrainSuppressedAtOutcome { get; private set; }

        public bool TargetBrainActiveAfterRelease { get; private set; }

        public bool TargetBrainLeaseReleased { get; private set; } = true;

        public bool BidirectionalHostilityVerified { get; private set; }

        public bool NoExperienceReward { get; private set; }

        public bool TargetSleeplessBefore => targetSleeplessBefore;

        public bool TargetSleeplessLeaseAcquired { get; private set; }

        public bool TargetSleeplessLeaseReleased { get; private set; } = true;

        public int TargetTemporaryHitPointsBefore { get; private set; }

        public int TargetTemporaryHitPointsAfterProvisioning { get; private set; }

        public int TargetDurabilityLeaseAmount { get; private set; }

        public bool TargetDurabilityLeaseAcquired { get; private set; }

        public bool TargetDurabilityLeaseReleased { get; private set; } = true;

        public bool TargetFogOfWarCleared { get; private set; }

        public bool TargetViewVisible { get; private set; }

        public bool TargetVisibleForPlayer { get; private set; }

        public bool TargetCommandsEmptyAtClick { get; private set; }

        public bool TargetAgentEnabledAtClick { get; private set; }

        public bool TargetAgentStoppedAtClick { get; private set; }

        public DiagnosticTargetLifeSnapshot LifeImmediatelyAfterCreation { get; private set; }

        public DiagnosticTargetLifeSnapshot LifeAtActivation { get; private set; }

        public DiagnosticTargetLifeSnapshot LastObservedLife { get; private set; }

        public DiagnosticTargetLifeTransition FirstLifeTransition { get; private set; }

        public int LifeTransitionCount { get; private set; }

        public int IncomingAttackRuleCount { get; private set; }

        public int IncomingDamageRuleCount { get; private set; }

        public int PreDispatchIncomingAttackRuleCount { get; private set; }

        public int PreDispatchIncomingDamageRuleCount { get; private set; }

        public bool ExpectedAttackDispatchStarted => expectedAttackDispatchLedger.Started;

        public int ExpectedAttackDispatchMarkCount => expectedAttackDispatchLedger.MarkCount;

        public DiagnosticIncomingAttackSnapshot FirstIncomingAttack { get; private set; }

        public DiagnosticIncomingDamageSnapshot FirstIncomingDamage { get; private set; }

        public DiagnosticNonPairPartyAiLease NonPairPartyAiLease => nonPairPartyAiLease;

        public bool NonPairPartyAiLeaseRestored =>
            nonPairPartyAiLease == null || nonPairPartyAiLease.Restored;

        public DiagnosticCombatTargetService(IModLogger logger, bool repeatedNativeSequences = false)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            durabilityTemporaryHitPoints = repeatedNativeSequences
                ? RepeatedNativeSequenceTemporaryHitPoints : DiagnosticDurabilityTemporaryHitPoints;
            lifeStateSubscription = EventBus.Subscribe(this);
        }

        public UnitEntityData Target => target;

        public string TargetId => target?.UniqueId;

        public DiagnosticCombatTargetState State => lifecycle.State;

        public bool TargetEntityRemoved => target == null;

        public bool RuntimeGroupRemoved => runtimeGroup == null && string.IsNullOrEmpty(runtimeGroupId);

        public bool RuntimeFactionRemoved => runtimeFaction == null && !runtimeFactionDestroyPending;

        public bool CombatMemoryQueued => combatMemoryQueued;

        public bool PlayerGroupMemoryContainsTarget =>
            combatMemoryObserver != null && combatMemoryTarget != null &&
            combatMemoryObserverGroup != null && !combatMemoryObserverGroup.Disposed &&
            combatMemoryObserver.Group == combatMemoryObserverGroup &&
            combatMemoryObserverGroup.Memory.Contains(combatMemoryTarget);

        public bool TargetGroupMemoryContainsRider =>
            combatMemoryObserver != null && combatMemoryTarget != null &&
            combatMemoryTargetGroup != null && !combatMemoryTargetGroup.Disposed &&
            combatMemoryTarget.Group == combatMemoryTargetGroup &&
            combatMemoryTargetGroup.Memory.Contains(combatMemoryObserver);

        public bool CombatMemoryRemoved => combatMemoryRemoved;

        public UnitEntityData Spawn(
            UnitEntityData rider,
            UnitEntityData mount,
            Vector3 position,
            string runId,
            bool exactWorkingAuthorized,
            bool requireDurabilityLease, bool persistenceFixture = false, UnitEntityData[] otherPairActors = null)
        {
            return SpawnCore(rider, mount, position, runId, exactWorkingAuthorized, requireDurabilityLease, persistenceFixture, otherPairActors, null);
        }

        internal UnitEntityData SpawnForCavalier(CavalierCombatFixtureAdmission admission, Vector3 position, bool bystander = false)
        {
            if (admission == null) throw new ArgumentNullException(nameof(admission));
            UnitEntityData[] otherPair = null;
            if (admission.SecondCavalier || admission.HasRanger)
            {
                if (admission.HasRanger) admission.AssertRanger(); else admission.AssertSecondPair();
                otherPair = new[] { admission.SecondRider, admission.SecondHorse };
            }
            return SpawnCore(admission.Rider, admission.Horse, position, admission.TargetGroupKey(bystander), false,
                !admission.Checkpoint && (admission.RulesSelection || admission.ThresholdSelection || admission.MountedSelection),
                admission.Checkpoint, otherPair, admission);
        }

        // A plan's hostile (RuntimeAutomationHost.CavalierPlan): every party member is the plan's own actor under its one AI lease, so none is leased here.
        internal UnitEntityData SpawnForPlan(CavalierCombatFixtureAdmission admission, UnitEntityData rider, UnitEntityData mount, UnitEntityData[] others,
            Vector3 position, bool bystander, bool kept)
        {
            // The hostile that goes into a save needs a faction the library has; only the plan with a save step gets one.
            if (admission?.Plan != true || kept && (bystander || !admission.OwnSave)) throw new InvalidOperationException("No plan admission.");
            admission.AssertLive();
            return SpawnCore(rider, mount, position, admission.TargetGroupKey(bystander), false, false, kept, others, admission);
        }

        internal UnitEntityData SpawnComparison(RuntimeAutomationHost host, UnitEntityData rider, UnitEntityData mount,
            Vector3 position, string runId, UnitEntityData[] others)
        {
            if (host == null) throw new InvalidOperationException("Missing comparison owner");
            return SpawnCore(rider, mount, position, runId, false, false, true, others, null, host);
        }

        private UnitEntityData SpawnCore(UnitEntityData rider, UnitEntityData mount, Vector3 position, string runId,
            bool exactWorkingAuthorized, bool requireDurabilityLease, bool persistenceFixture, UnitEntityData[] otherPairActors,
            CavalierCombatFixtureAdmission cavalier, RuntimeAutomationHost comparison = null)
        {
            ThrowIfDisposed();
            var mountGuid = mount?.Blueprint?.AssetGuid;
            if (rider == null || !rider.IsInState || mount == null || !mount.IsInState ||
                (!string.Equals(mountGuid, KingmakerMountedPairRuntime.MammothBlueprintGuid, StringComparison.Ordinal) &&
                 !string.Equals(mountGuid, HorseCompanionBlueprintService.UnitGuid, StringComparison.Ordinal) &&
                 !string.Equals(mountGuid, HorseCompanionBlueprintService.RidingDogUnitGuid, StringComparison.Ordinal) &&
                 !string.Equals(mountGuid, SupportedMountedProfiles.BearBlueprintGuid, StringComparison.Ordinal) &&
                 !string.Equals(mountGuid, SupportedMountedProfiles.BoarBlueprintGuid, StringComparison.Ordinal)) ||
                string.IsNullOrWhiteSpace(runId))
            {
                throw new InvalidOperationException("Diagnostic target requires an exact live KMC rider/animal pair and run ID.");
            }
            var began = comparison != null
                ? comparison.BeginComparisonTarget(this, lifecycle, runId, rider, mount)
                : cavalier == null
                ? lifecycle.BeginCreate("pending:" + runId, exactWorkingAuthorized)
                : cavalier.BeginTarget(lifecycle, runId);
            if (!began)
            {
                throw new InvalidOperationException("Diagnostic target lifecycle rejected creation or Working authorization.");
            }

            try
            {
                ValidatePlacement(rider.Position, position);
                expectedRider = rider;
                expectedMount = mount;
                var game = Game.Instance;
                var state = game?.State?.LoadedAreaState?.MainState;
                var playerFaction = game?.BlueprintRoot?.PlayerFaction;
                var groupsController = game?.UnitGroupsController;
                if (state == null || game.EntityCreator == null || game.EntityDestroyer == null ||
                    groupsController == null || playerFaction == null || AiBackingField == null ||
                    AiBackingField.FieldType != typeof(bool))
                {
                    throw new InvalidOperationException("Loaded-area target creation services are unavailable.");
                }

                var blueprintId = cavalier == null ? KingmakerMountedPairRuntime.MammothBlueprintGuid : cavalier.TargetBlueprint(runId != cavalier.RunId);
                var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintUnit>(blueprintId);
                if (blueprint == null || !string.Equals(blueprint.AssetGuid, blueprintId, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Exact stock target source blueprint is unavailable.");
                }

                var proposedRuntimeGroupId = RuntimeGroupPrefix + runId;
                if (groupsController.Groups.Any(group =>
                    group != null && string.Equals(group.Id, proposedRuntimeGroupId, StringComparison.Ordinal)))
                {
                    throw new InvalidOperationException("Diagnostic target runtime group identity already exists.");
                }

                // Acquire before the hostile target exists. The lease refuses any
                // pre-existing non-pair command and therefore never clears or owns a
                // player command in order to make target provisioning deterministic.
                nonPairPartyAiLease = new DiagnosticNonPairPartyAiLease();
                nonPairPartyAiLease.Acquire(rider, mount, otherPairActors);

                var blueprintPrimary = blueprint.Body?.EmptyHandWeapon;
                if (blueprint.Body == null || blueprint.Body.DisableHands ||
                    blueprintPrimary == null || !blueprintPrimary.IsNatural ||
                    blueprintPrimary.IsRanged ||
                    string.IsNullOrWhiteSpace(blueprintPrimary.AssetGuid))
                {
                    throw new InvalidOperationException("Exact stock target empty-hand natural-weapon source is unavailable.");
                }
                BlueprintEmptyHandWeaponBlueprintId = blueprintPrimary.AssetGuid;

                if (persistenceFixture)
                {
                    // A cold fixture must contain a real native blueprint reference.
                    // Borrow an existing hostile faction without editing or destroying it.
                    runtimeFaction = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintFaction>()
                        .Where(f => f != playerFaction && f.AlwaysEnemy && MountedSaveData.HexId(f.AssetGuid))
                        .OrderBy(f => f.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
                    if (runtimeFaction == null || ResourcesLibrary.TryGetBlueprint<BlueprintFaction>(runtimeFaction.AssetGuid) != runtimeFaction)
                        throw new InvalidOperationException("No durable native hostile faction is available for the isolated combat fixture.");
                    borrowedNativeFaction = true;
                    logger.Info("Persistence fixture native hostile faction: " + runtimeFaction.AssetGuid + ".");
                }
                else
                {
                    runtimeFaction = ScriptableObject.CreateInstance<BlueprintFaction>();
                    runtimeFaction.name = "KMC_RuntimeHostile_" + runId;
                    runtimeFaction.hideFlags = HideFlags.HideAndDontSave;
                    runtimeFaction.AttackFactions = new[] { playerFaction };
                    runtimeFaction.AlwaysEnemy = true;
                }
                runtimeGroupId = proposedRuntimeGroupId;
                CreatedRuntimeGroupId = proposedRuntimeGroupId;

                var groupsBeforeSpawn = groupsController.Groups.Where(group => group != null).ToArray();
                target = game.EntityCreator.SpawnUnit(blueprint, position, Quaternion.identity, state);
                game.EntityCreator.Tick();
                if (target == null || !target.IsInState || target.View == null || target.View.AgentASP == null)
                {
                    throw new InvalidOperationException("Diagnostic target did not enter the exact loaded state.");
                }
                LifeImmediatelyAfterCreation = DiagnosticTargetLifeSnapshot.Capture(target);
                LastObservedLife = LifeImmediatelyAfterCreation;
                if (persistenceFixture)
                {
                    if (requireDurabilityLease || target.Damage != 0 || !target.Descriptor.State.IsConscious)
                        throw new InvalidOperationException("Persistence target requires a fresh healthy native entity, without a transient durability lease.");
                    // Stock companion blueprints spawn at one HP without a master.
                    // Native CharacterStats.HitPoints and ModifiableValue.m_BaseValue
                    // are serialized. Provision this disposable enemy once; a cold
                    // process resolves its saved health and never repairs it.
                    target.Stats.HitPoints.BaseValue = 256;
                    if (target.Stats.HitPoints.ModifiedValue < 256)
                        throw new InvalidOperationException("Native persistence target HP provision did not take effect.");
                    logger.Info("Persistence fixture native HP provisioned once: target=" + target.UniqueId + "; base=256.");
                }
                AcquireTargetDurabilityLease(target, requireDurabilityLease);
                targetSleeplessBefore = target.Sleepless;
                target.Sleepless = true;
                targetSleeplessLeaseActive = target.Sleepless;
                TargetSleeplessLeaseAcquired = !targetSleeplessBefore && targetSleeplessLeaseActive;
                TargetSleeplessLeaseReleased = false;
                var spawnGroup = target.Group;
                target.GroupId = runtimeGroupId;
                var detachedFromSpawnGroup = ReleaseDetachedSpawnGroup(
                    groupsController,
                    groupsBeforeSpawn,
                    spawnGroup,
                    target);
                target.Descriptor.SwitchFactions(runtimeFaction, true);
                runtimeGroup = target.Group;
                target.GiveExperienceOnDeath = false;
                target.IsAIEnabled = false;
                AcquireTargetBrainLease(target);
                target.HoldState = true;
                target.Commands.InterruptAll();

                AdditionalLimbCountBefore = target.Body.AdditionalLimbs.Count;
                var primaryHandHasItemBefore = target.Body.PrimaryHand.HasItem;
                var primaryHandItemBefore = target.Body.PrimaryHand.MaybeItem;
                var emptyHandWeaponBefore = target.Body.EmptyHandWeapon;
                var nativePrimary = NativeSingleAttackWeaponResolver.Resolve(target);
                AdditionalLimbCountAfter = target.Body.AdditionalLimbs.Count;
                var primary = nativePrimary?.Weapon;
                TargetNativeSingleAttackWeaponBlueprintId = primary?.Blueprint?.AssetGuid;
                TargetNativeSingleAttackSlot = nativePrimary?.Kind.ToString();
                TargetPrimaryMainAttacks = nativePrimary?.PrimaryMainAttacks ?? 0;
                TargetSecondaryMainAttacks = nativePrimary?.SecondaryMainAttacks ?? 0;
                NoWeaponProvisioningMutation = AdditionalLimbCountAfter == AdditionalLimbCountBefore &&
                    target.Body.PrimaryHand.HasItem == primaryHandHasItemBefore &&
                    target.Body.PrimaryHand.MaybeItem == primaryHandItemBefore &&
                    target.Body.EmptyHandWeapon == emptyHandWeaponBefore;
                TargetPrimaryHandHasItem = primaryHandHasItemBefore;
                TargetWeaponUsesEmptyHandFallback = !primaryHandHasItemBefore &&
                    primary == emptyHandWeaponBefore && primary?.Blueprint == blueprintPrimary;
                TargetNativeSingleAttackWeaponIsNatural = primary?.Blueprint != null && primary.Blueprint.IsNatural;
                TargetNativeSingleAttackWeaponIsMelee = primary?.Blueprint != null && !primary.Blueprint.IsRanged;
                var nativePrimaryResolvedWithoutProvisioning = NoWeaponProvisioningMutation &&
                    nativePrimary?.Kind == NativeSingleAttackSlotKind.PrimaryHand &&
                    nativePrimary.Slot == target.Body.PrimaryHand &&
                    nativePrimary.PrimaryMainAttacks > 0 &&
                    (TargetPrimaryHandHasItem != TargetWeaponUsesEmptyHandFallback);
                var dedicatedRuntimeGroup = detachedFromSpawnGroup && runtimeGroup != null &&
                    !runtimeGroup.IsPlayerParty &&
                    string.Equals(runtimeGroup.Id, runtimeGroupId, StringComparison.Ordinal) &&
                    runtimeGroup.Count == 1 && runtimeGroup[0] == target;
                var inventoryHasNoLoot = target.Inventory == null || !target.Inventory.HasLoot;
                var aiBackingDisabled = !(bool)AiBackingField.GetValue(target);
                var targetTreatsRiderAsEnemy = target.IsEnemy(rider);
                var riderTreatsTargetAsEnemy = rider.IsEnemy(target);
                var bidirectionalHostility = targetTreatsRiderAsEnemy && riderTreatsTargetAsEnemy;
                var durabilityPolicyPassed = requireDurabilityLease
                    ? TargetTemporaryHitPointsBefore == 0 &&
                        TargetTemporaryHitPointsAfterProvisioning == durabilityTemporaryHitPoints &&
                        TargetDurabilityLeaseAmount == durabilityTemporaryHitPoints &&
                        TargetDurabilityLeaseAcquired && !TargetDurabilityLeaseReleased
                    : TargetTemporaryHitPointsBefore == TargetTemporaryHitPointsAfterProvisioning &&
                        TargetDurabilityLeaseAmount == 0 && !TargetDurabilityLeaseAcquired &&
                        TargetDurabilityLeaseReleased;
                TargetHasNoLoot = inventoryHasNoLoot;
                RawAiBackingDisabled = aiBackingDisabled;
                BidirectionalHostilityVerified = bidirectionalHostility;
                NoExperienceReward = !target.GiveExperienceOnDeath;
                var brainPolicyPassed = TargetBrainActiveBefore && TargetBrainLeaseAcquired &&
                    !TargetBrainLeaseReleased && ValidateTargetBrainLeaseActive(target);
                var safety = new DiagnosticCombatTargetSafetySnapshot(
                    target.Blueprint == blueprint,
                    !target.IsDirectlyControllable,
                    !target.Descriptor.IsPet,
                    target.Descriptor.Master.Value == null,
                    target.Faction == runtimeFaction,
                    dedicatedRuntimeGroup,
                    targetTreatsRiderAsEnemy,
                    riderTreatsTargetAsEnemy,
                    NoExperienceReward,
                    aiBackingDisabled,
                    brainPolicyPassed,
                    TargetSleeplessLeaseAcquired,
                    target.Commands.Empty,
                    inventoryHasNoLoot,
                    nativePrimaryResolvedWithoutProvisioning,
                    primary?.Blueprint != null,
                    TargetNativeSingleAttackWeaponIsNatural,
                    TargetNativeSingleAttackWeaponIsMelee);
                if (!lifecycle.Activate("pending:" + runId, safety.AllPassed && durabilityPolicyPassed))
                {
                    throw new InvalidOperationException(
                        "Diagnostic target failed its exact transient safety gates: " + safety.FailureSummary +
                        "; durabilityPolicy=" + durabilityPolicyPassed + ".");
                }

                LifeAtActivation = DiagnosticTargetLifeSnapshot.Capture(target);
                LastObservedLife = LifeAtActivation;

                logger.Info("Created runtime-only diagnostic target " + target.UniqueId + " from " + blueprintId + ".");
                return target;
            }
            catch (Exception exception)
            {
                lifecycle.RequestDestroy("failed creation cleanup");
                var cleanupPassed = BestEffortDestroy();
                if (!lifecycle.ConfirmRemoved(lifecycle.TargetId, cleanupPassed))
                {
                    lifecycle.Fault();
                    throw new InvalidOperationException(
                        "Diagnostic target creation failed and immediate cleanup proof was unavailable: " + exception.Message,
                        exception);
                }
                throw;
            }
        }

        public bool DestroyAndVerify()
        {
            if (TargetEntityRemoved && RuntimeGroupRemoved && RuntimeFactionRemoved && CombatMemoryRemoved &&
                TargetDurabilityLeaseReleased && TargetBrainLeaseReleased &&
                TargetSleeplessLeaseReleased && NonPairPartyAiLeaseRestored)
            {
                if (State == DiagnosticCombatTargetState.DestroyRequested)
                {
                    return lifecycle.ConfirmRemoved(lifecycle.TargetId, true);
                }
                return State == DiagnosticCombatTargetState.Absent ||
                    State == DiagnosticCombatTargetState.Removed;
            }

            lifecycle.RequestDestroy("bounded cleanup");
            var zeroResidue = BestEffortDestroy();
            var confirmed = lifecycle.ConfirmRemoved(lifecycle.TargetId, zeroResidue);
            return zeroResidue && confirmed;
        }

        public bool PrepareForPlayerClick(UnitEntityData expectedTarget)
        {
            ThrowIfDisposed();
            TargetFogOfWarCleared = false;
            TargetViewVisible = false;
            TargetVisibleForPlayer = false;
            TargetCommandsEmptyAtClick = false;
            TargetAgentEnabledAtClick = false;
            TargetAgentStoppedAtClick = false;
            TargetBrainSuppressedAtClick = false;
            if (expectedTarget == null || expectedTarget != target ||
                State != DiagnosticCombatTargetState.Active ||
                !target.IsInState || target.View == null || target.View.AgentASP == null)
            {
                return false;
            }

            target.Commands.InterruptAll();
            target.Commands.RemoveFinishedAndUpdateQueue();
            target.View.AgentASP.Stop();
            TargetBrainSuppressedAtClick = ValidateTargetBrainLeaseActive(target);
            target.IsInFogOfWar = false;
            target.View.SetVisible(true, true);
            TargetFogOfWarCleared = !target.IsInFogOfWar;
            TargetViewVisible = target.View.IsVisible;
            TargetVisibleForPlayer = target.IsVisibleForPlayer;
            TargetCommandsEmptyAtClick = target.Commands.Empty;
            TargetAgentEnabledAtClick = target.View.AgentASP.enabled;
            TargetAgentStoppedAtClick = !target.View.AgentASP.WantsToMove &&
                !target.View.AgentASP.IsReallyMoving &&
                target.View.AgentASP.Speed == 0f &&
                target.View.AgentASP.Velocity.sqrMagnitude == 0f;
            return TargetFogOfWarCleared && TargetViewVisible && TargetVisibleForPlayer &&
                TargetCommandsEmptyAtClick && TargetAgentEnabledAtClick && TargetAgentStoppedAtClick &&
                TargetBrainSuppressedAtClick;
        }

        public bool CaptureCurrentLife(UnitEntityData expectedTarget)
        {
            ThrowIfDisposed();
            if (expectedTarget == null || expectedTarget != target || !target.IsInState)
            {
                return false;
            }
            TargetBrainSuppressedAtOutcome = ValidateTargetBrainLeaseActive(target);
            if (!TargetBrainSuppressedAtOutcome)
            {
                return false;
            }
            var current = DiagnosticTargetLifeSnapshot.Capture(target);
            if (current == null)
            {
                return false;
            }
            LastObservedLife = current;
            return true;
        }

        public bool QueueBidirectionalCombatMemory(UnitEntityData rider, UnitEntityData expectedTarget)
        {
            ThrowIfDisposed();
            if (combatMemoryQueued || rider == null || expectedTarget == null || expectedTarget != target ||
                State != DiagnosticCombatTargetState.Active || !rider.IsInState || !target.IsInState ||
                !targetSleeplessLeaseActive || !target.Sleepless ||
                rider.Group == null || target.Group == null || rider.Group == target.Group ||
                !rider.IsEnemy(target) || !target.IsEnemy(rider) ||
                !TargetFogOfWarCleared || !TargetViewVisible || !TargetVisibleForPlayer)
            {
                return false;
            }

            var game = Game.Instance;
            if (game?.TimeController == null)
            {
                return false;
            }

            combatMemoryObserver = rider;
            combatMemoryTarget = target;
            combatMemoryObserverGroup = rider.Group;
            combatMemoryTargetGroup = target.Group;
            combatMemoryRemoved = false;
            combatMemoryQueued = TryRefreshBidirectionalCombatMemoryLease();
            if (!combatMemoryQueued)
            {
                RemoveCombatMemory();
            }
            return combatMemoryQueued;
        }

        public string LastCombatMemoryLeaseFailure { get; private set; }

        public bool RefreshBidirectionalCombatMemoryLease()
        {
            ThrowIfDisposed();
            if (!combatMemoryQueued || combatMemoryRemoved)
            {
                LastCombatMemoryLeaseFailure = !combatMemoryQueued ? "combat memory was never queued" : "combat memory was removed";
                return false;
            }
            return TryRefreshBidirectionalCombatMemoryLease();
        }

        public void ObserveTargetLifeState()
        {
            ThrowIfDisposed();
            if (target != null)
            {
                LastObservedLife = DiagnosticTargetLifeSnapshot.Capture(target);
            }
        }

        public bool BeginExpectedAttackDispatch(UnitEntityData expectedTarget)
        {
            ThrowIfDisposed();
            if (expectedTarget == null || expectedTarget != target ||
                State != DiagnosticCombatTargetState.Active || !expectedTarget.IsInState)
            {
                return false;
            }

            return expectedAttackDispatchLedger.Mark();
        }

        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
        {
            if (!IsIncomingTarget(evt?.Target))
            {
                return;
            }

            IncomingAttackRuleCount++;
            var beforeExpectedDispatch = !expectedAttackDispatchLedger.Started;
            if (beforeExpectedDispatch)
            {
                PreDispatchIncomingAttackRuleCount++;
            }
            if (FirstIncomingAttack == null)
            {
                FirstIncomingAttack = DiagnosticIncomingAttackSnapshot.Capture(
                    evt,
                    beforeExpectedDispatch,
                    expectedRider,
                    expectedMount,
                    AiBackingField);
            }
        }

        public void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
        }

        public void OnEventAboutToTrigger(RuleDealDamage evt)
        {
        }

        public void OnEventDidTrigger(RuleDealDamage evt)
        {
            if (!IsIncomingTarget(evt?.Target))
            {
                return;
            }

            IncomingDamageRuleCount++;
            var beforeExpectedDispatch = !expectedAttackDispatchLedger.Started;
            if (beforeExpectedDispatch)
            {
                PreDispatchIncomingDamageRuleCount++;
            }
            if (FirstIncomingDamage == null)
            {
                FirstIncomingDamage = DiagnosticIncomingDamageSnapshot.Capture(
                    evt,
                    beforeExpectedDispatch);
            }
        }

        public void HandleUnitLifeStateChanged(UnitEntityData unit, UnitLifeState prevLifeState)
        {
            if (disposed || unit == null || unit != target)
            {
                return;
            }

            var current = DiagnosticTargetLifeSnapshot.Capture(unit);
            LifeTransitionCount++;
            if (FirstLifeTransition == null)
            {
                FirstLifeTransition = new DiagnosticTargetLifeTransition(
                    prevLifeState.ToString(),
                    current.LifeState,
                    current);
            }
            LastObservedLife = current;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            try
            {
                if (!DestroyAndVerify())
                {
                    throw new InvalidOperationException("Diagnostic target cleanup retained entity or faction residue.");
                }
            }
            finally
            {
                try { nonPairPartyAiLease?.Dispose(); }
                finally
                {
                    lifeStateSubscription.Dispose();
                    disposed = true;
                }
            }
        }

        private bool BestEffortDestroy()
        {
            var current = target;
            var combatMemoryClean = RemoveCombatMemory();
            var durabilityLeaseClean = ReleaseTargetDurabilityLease(current);
            var sleeplessLeaseClean = ReleaseTargetSleeplessLease(current);
            var brainLeaseClean = !targetBrainLeaseActive && TargetBrainLeaseReleased;
            if (current != null && durabilityLeaseClean)
            {
                current.Commands.InterruptAll();
                current.Commands.RemoveFinishedAndUpdateQueue();
                current.View?.StopMoving();
                brainLeaseClean = ReleaseTargetBrainLease(current);
                if (brainLeaseClean)
                {
                    current.Destroy();
                    Game.Instance?.EntityDestroyer?.Tick();
                }
            }
            var targetRemoved = current == null ||
                (!current.IsInState &&
                    (Game.Instance?.State?.Units == null || !Game.Instance.State.Units.Contains(current)));
            if (targetRemoved)
            {
                target = null;
            }
            var groupRemoved = targetRemoved && ReleaseRuntimeGroup();
            if (targetRemoved && groupRemoved && borrowedNativeFaction)
            {
                runtimeFaction = null;
                borrowedNativeFaction = false;
            }
            if (targetRemoved && groupRemoved && runtimeFaction != null && !runtimeFactionDestroyPending)
            {
                UnityEngine.Object.Destroy(runtimeFaction);
                runtimeFactionDestroyPending = true;
            }
            if (targetRemoved && groupRemoved && runtimeFaction == null)
            {
                runtimeFaction = null;
                runtimeFactionDestroyPending = false;
            }
            var nonPairPartyAiClean = targetRemoved && groupRemoved && RuntimeFactionRemoved &&
                (nonPairPartyAiLease == null || nonPairPartyAiLease.RestoreAndVerify());
            return targetRemoved && groupRemoved && RuntimeFactionRemoved && combatMemoryClean &&
                durabilityLeaseClean && brainLeaseClean && sleeplessLeaseClean && nonPairPartyAiClean;
        }

        private void AcquireTargetBrainLease(UnitEntityData current)
        {
            if (current == null)
            {
                throw new InvalidOperationException("Diagnostic target brain lease requires the exact target.");
            }

            targetBrainActiveBefore = current.IsBrainActive;
            TargetBrainLeaseAcquired = false;
            TargetEffectiveAiEnabledDuringBrainLease = false;
            TargetBrainLeaseValidationCount = 0;
            TargetBrainLeaseViolationObserved = false;
            TargetBrainSuppressedAtClick = false;
            TargetBrainSuppressedAtOutcome = false;
            TargetBrainActiveAfterRelease = false;
            TargetBrainLeaseReleased = true;
            if (!targetBrainActiveBefore)
            {
                throw new InvalidOperationException(
                    "Fresh diagnostic target did not begin with the exact active native brain state.");
            }

            TargetBrainLeaseReleased = false;
            targetBrainLeaseActive = true;
            current.IsBrainActive = false;
            TargetBrainLeaseAcquired = !current.IsBrainActive;
            if (!TargetBrainLeaseAcquired)
            {
                throw new InvalidOperationException(
                    "Diagnostic target brain lease did not suppress the exact native brain gate.");
            }
        }

        private bool ValidateTargetBrainLeaseActive(UnitEntityData current)
        {
            TargetBrainLeaseValidationCount++;
            TargetEffectiveAiEnabledDuringBrainLease = current != null && current.IsAIEnabled;
            var passed = targetBrainLeaseActive && TargetBrainLeaseAcquired &&
                !TargetBrainLeaseReleased && current != null && current == target && current.IsInState &&
                !current.IsBrainActive && TargetEffectiveAiEnabledDuringBrainLease;
            if (!passed)
            {
                TargetBrainLeaseViolationObserved = true;
            }
            return passed && !TargetBrainLeaseViolationObserved;
        }

        private bool ReleaseTargetBrainLease(UnitEntityData current)
        {
            if (!targetBrainLeaseActive)
            {
                return TargetBrainLeaseReleased;
            }
            if (current == null)
            {
                return false;
            }

            current.IsBrainActive = targetBrainActiveBefore;
            TargetBrainActiveAfterRelease = current.IsBrainActive;
            TargetBrainLeaseReleased =
                TargetBrainActiveAfterRelease == targetBrainActiveBefore;
            if (TargetBrainLeaseReleased)
            {
                targetBrainLeaseActive = false;
            }
            return TargetBrainLeaseReleased;
        }

        private void AcquireTargetDurabilityLease(UnitEntityData current, bool required)
        {
            var temporaryHitPoints = current?.Descriptor?.Stats?.TemporaryHitPoints;
            if (temporaryHitPoints == null)
            {
                throw new InvalidOperationException("Diagnostic target temporary-hit-point stat is unavailable.");
            }

            targetDurabilityLeaseRequired = required;
            TargetTemporaryHitPointsBefore = temporaryHitPoints.ModifiedValue;
            TargetTemporaryHitPointsAfterProvisioning = TargetTemporaryHitPointsBefore;
            TargetDurabilityLeaseAmount = 0;
            TargetDurabilityLeaseAcquired = false;
            TargetDurabilityLeaseReleased = true;
            if (!required)
            {
                return;
            }
            if (TargetTemporaryHitPointsBefore != 0)
            {
                throw new InvalidOperationException(
                    "Diagnostic target durability lease requires exactly zero pre-existing temporary hit points.");
            }

            TargetDurabilityLeaseReleased = false;
            targetDurabilityModifier = temporaryHitPoints.AddModifier(
                durabilityTemporaryHitPoints,
                (Fact)null,
                DiagnosticDurabilitySource,
                ModifierDescriptor.UntypedStackable);
            TargetDurabilityLeaseAmount = durabilityTemporaryHitPoints;
            TargetTemporaryHitPointsAfterProvisioning = temporaryHitPoints.ModifiedValue;
            targetDurabilityLeaseActive = targetDurabilityModifier != null &&
                targetDurabilityModifier.AppliedTo == temporaryHitPoints;
            TargetDurabilityLeaseAcquired = targetDurabilityLeaseActive &&
                targetDurabilityModifier.ModValue == durabilityTemporaryHitPoints &&
                TargetTemporaryHitPointsAfterProvisioning ==
                    TargetTemporaryHitPointsBefore + durabilityTemporaryHitPoints;
            if (!TargetDurabilityLeaseAcquired)
            {
                throw new InvalidOperationException(
                    "Diagnostic target durability lease did not acquire its exact temporary-hit-point modifier.");
            }
        }

        private bool ReleaseTargetDurabilityLease(UnitEntityData current)
        {
            if (!targetDurabilityLeaseRequired)
            {
                TargetDurabilityLeaseReleased = true;
                return true;
            }
            var temporaryHitPoints = current?.Descriptor?.Stats?.TemporaryHitPoints;
            if (temporaryHitPoints == null)
            {
                return false;
            }

            var modifierClean = true;
            if (targetDurabilityModifier != null)
            {
                if (targetDurabilityModifier.AppliedTo == temporaryHitPoints)
                {
                    modifierClean = targetDurabilityModifier.Remove();
                }
                else if (targetDurabilityModifier.AppliedTo != null)
                {
                    modifierClean = false;
                }
            }
            TargetDurabilityLeaseReleased = modifierClean &&
                temporaryHitPoints.ModifiedValue == TargetTemporaryHitPointsBefore;
            if (TargetDurabilityLeaseReleased)
            {
                targetDurabilityModifier = null;
                targetDurabilityLeaseActive = false;
            }
            return TargetDurabilityLeaseReleased;
        }

        private DiagnosticCombatTargetService lifePeer;
        // Only the primary writes or removes the shared group-to-rider memory.
        private DiagnosticCombatTargetService lifeMemoryOwner;

        private bool SharesLifeMemory()
        {
            var owner = lifeMemoryOwner;
            return owner != null && ReferenceEquals(owner.lifePeer, this) &&
                owner.combatMemoryQueued && !owner.combatMemoryRemoved &&
                ReferenceEquals(owner.combatMemoryObserver, combatMemoryObserver) &&
                ReferenceEquals(owner.combatMemoryObserverGroup, combatMemoryObserverGroup) &&
                ReferenceEquals(owner.combatMemoryTargetGroup, combatMemoryTargetGroup) &&
                ReferenceEquals(owner.runtimeGroup, combatMemoryTargetGroup);
        }

        // An empty native group retires on the next controller tick. Move only our already
        // admitted living bystander to the primary group, before giving it a memory lease.
        // Each service still destroys its own entity and faction. Only the primary owns
        // the shared group, and the fixture destroys the bystander first on every exit.
        internal void JoinLifeGroup(CavalierCombatFixtureAdmission admission, DiagnosticCombatTargetService peer,
            Newtonsoft.Json.Linq.JObject receipt)
        {
            AssertLifeIdentity(admission, target);
            var other = peer?.target;
            var registry = Game.Instance.UnitGroupsController.Groups;
            bool OwnsSingleton(DiagnosticCombatTargetService owner) =>
                owner.target.IsInGame && owner.target.IsInState && owner.target.Descriptor.State.IsConscious &&
                owner.runtimeGroup != null && !owner.runtimeGroup.Disposed && !owner.runtimeGroup.IsPlayerParty &&
                owner.runtimeGroup.Id == owner.runtimeGroupId && owner.target.GroupId == owner.runtimeGroupId &&
                registry.Single(g => g != null && g.Id == owner.runtimeGroupId) == owner.runtimeGroup &&
                ReferenceEquals(ReadLifeGroup(owner.target), owner.runtimeGroup) && owner.runtimeGroup.Count == 1 &&
                ReferenceEquals(owner.runtimeGroup[0], owner.target);
            if (admission.RunId != "cav02-challenge-life-04" || lifePeer != null || other == null ||
                ReferenceEquals(other, target) || other.IsPlayerFaction || other.Descriptor.IsPet || other.Descriptor.Master.Value != null ||
                other.Blueprint.AssetGuid != admission.TargetBlueprint(true) || peer.runtimeFaction == null ||
                peer.borrowedNativeFaction || other.Faction != peer.runtimeFaction || peer.combatMemoryQueued ||
                peer.CreatedRuntimeGroupId != RuntimeGroupPrefix + admission.TargetGroupKey(true) ||
                peer.runtimeGroupId != peer.CreatedRuntimeGroupId || !OwnsSingleton(this) || !OwnsSingleton(peer))
                throw new InvalidOperationException("Life grouping requires two owned registered singleton groups.");
            var old = peer.runtimeGroup;
            other.GroupId = runtimeGroupId;
            if (!ReferenceEquals(other.Group, runtimeGroup) || !old.Empty() || !peer.ReleaseRuntimeGroup() ||
                !old.Disposed || registry.Any(g => g != null && g.Id == peer.CreatedRuntimeGroupId))
                throw new InvalidOperationException("The living control did not release its original group.");
            lifePeer = peer;
            peer.lifeMemoryOwner = this;
            if (!RefreshBidirectionalCombatMemoryLease())
                throw new InvalidOperationException("Primary memory is unavailable for the shared encounter.");
            receipt["oldGroupReleased"] = true;
            ObserveLifeGroup(admission, target, receipt);
        }

        internal bool ConfirmLifePeerRemoved(CavalierCombatFixtureAdmission admission, DiagnosticCombatTargetService peer)
        {
            AssertLifeIdentity(admission, target);
            if (!ReferenceEquals(lifePeer, peer) || !peer.TargetEntityRemoved || !peer.RuntimeGroupRemoved ||
                !peer.CombatMemoryRemoved || !peer.RuntimeFactionRemoved || runtimeGroup.Disposed ||
                !ReferenceEquals(ReadLifeGroup(target), runtimeGroup) || runtimeGroup.Count != 1 ||
                !ReferenceEquals(runtimeGroup[0], target) ||
                !ReferenceEquals(Game.Instance.UnitGroupsController.Groups.Single(g => g != null && g.Id == runtimeGroupId), runtimeGroup))
                throw new InvalidOperationException("The primary did not regain its exclusive registered group.");
            if (!ReferenceEquals(peer.lifeMemoryOwner, this) || !combatMemoryQueued || combatMemoryRemoved ||
                !PlayerGroupMemoryContainsTarget || !TargetGroupMemoryContainsRider ||
                !RefreshBidirectionalCombatMemoryLease())
                throw new InvalidOperationException("Peer cleanup did not preserve the primary combat memory.");
            peer.lifeMemoryOwner = null;
            lifePeer = null;
            return true;
        }

        // Unlike UnitEntityData.Group this read cannot create or join a group.
        private static UnitGroup ReadLifeGroup(UnitEntityData subject)
        {
            var field = typeof(UnitEntityData).GetField("m_Group", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null || field.MetadataToken != 0x040054B6 || field.FieldType != typeof(UnitGroup) ||
                field.Module.ModuleVersionId != new Guid("07fa1e4d-8618-41b3-9b8d-faa17d3b26f7"))
                throw new InvalidOperationException("The installed group association changed.");
            return (UnitGroup)field.GetValue(subject);
        }

        internal void ObserveLifeGroup(CavalierCombatFixtureAdmission admission, UnitEntityData subject,
            Newtonsoft.Json.Linq.JObject snapshot)
        {
            void Require(bool condition, string name)
            {
                if (condition) return;
                snapshot["failedPredicate"] = name;
                throw new InvalidOperationException("Life group observation failed: " + name);
            }
            var groups = Game.Instance.UnitGroupsController.Groups.Where(g => g != null && g.Id == runtimeGroupId).ToArray();
            bool registered = groups.Length == 1 && ReferenceEquals(groups[0], runtimeGroup);
            snapshot["groupId"] = runtimeGroupId;
            snapshot["groupFrame"] = UnityEngine.Time.frameCount;
            snapshot["originalGroupDisposed"] = runtimeGroup == null || runtimeGroup.Disposed;
            snapshot["registeredGroups"] = groups.Length;
            snapshot["originalRegistered"] = registered;
            Require(runtimeGroup != null && !runtimeGroup.Disposed, "retired");
            Require(registered, "missing-ambiguous-or-replaced");
            snapshot["originalGroupSize"] = runtimeGroup.Count;
            AssertLifeIdentity(admission, subject);
            var other = lifePeer?.target;
            Require(other != null && other.IsInGame && other.IsInState && !other.Destroyed &&
                other.Descriptor.State.IsConscious && other.Faction == lifePeer.runtimeFaction &&
                other.GroupId == runtimeGroupId && ReferenceEquals(ReadLifeGroup(other), runtimeGroup), "living-peer-binding");
            snapshot["livingPeer"] = other.UniqueId;
            snapshot["inGame"] = subject.IsInGame;
            var link = ReadLifeGroup(subject);
            snapshot["nativePlaceholder"] = link != null && link.IsFake;
            Require(runtimeGroup.Count == (subject.IsInGame ? 2 : 1), "member-count");
            Require(Enumerable.Range(0, runtimeGroup.Count).Count(i => ReferenceEquals(runtimeGroup[i], other)) == 1,
                "living-peer-membership");
            if (subject.IsInGame)
            {
                Require(ReferenceEquals(link, runtimeGroup), "active-binding");
                Require(ReferenceEquals(runtimeGroup[0], subject) || ReferenceEquals(runtimeGroup[1], subject), "active-membership");
            }
            else Require(link == null || link.IsFake && !link.Disposed && link.Count == 1 && ReferenceEquals(link[0], subject),
                "detached-binding");
            snapshot["exactMembership"] = true;
        }

        private void AssertLifeIdentity(CavalierCombatFixtureAdmission admission, UnitEntityData subject)
        {
            admission.AssertLive();
            var failure = !admission.LifeSelection || subject == null || !ReferenceEquals(subject, target) ? "subject" :
                subject.Destroyed || subject.ShouldBeDestroyed || subject.ShouldFadeOutViewAndDestroy ? "destroying" :
                !subject.IsInState ? "unregistered-entity" :
                subject.Blueprint.AssetGuid != admission.TargetBlueprint(false) ? "blueprint" :
                subject.Descriptor.IsPet || subject.Descriptor.Master.Value != null || subject.IsPlayerFaction ? "ownership" :
                borrowedNativeFaction || runtimeFaction == null || subject.Faction != runtimeFaction ? "faction" :
                runtimeGroup == null || runtimeGroup.IsPlayerParty || runtimeGroup.Id != runtimeGroupId ||
                runtimeGroupId != CreatedRuntimeGroupId || subject.GroupId != runtimeGroupId ||
                CreatedRuntimeGroupId != RuntimeGroupPrefix + admission.TargetGroupKey(false) ? "group-identity" :
                !ReferenceEquals(combatMemoryTargetGroup, runtimeGroup) || !ReferenceEquals(combatMemoryObserver, admission.Rider) ||
                !ReferenceEquals(combatMemoryTarget, subject) ? "memory-owner" : null;
            if (failure != null) throw new InvalidOperationException("Life identity failed: " + failure);
        }

        internal void BeginRevivedAttack(CavalierCombatFixtureAdmission admission, UnitEntityData subject)
        {
            ObserveLifeGroup(admission, subject, new Newtonsoft.Json.Linq.JObject());
            if (!subject.IsInGame) throw new InvalidOperationException("Recovery attack requires native re-entry.");
            if (!subject.IsInGame || !subject.IsAwake || subject.View == null || !subject.Descriptor.State.IsConscious ||
                subject.HPLeft <= 0 || subject.Descriptor.State.IsFinallyDead || !ValidateTargetBrainLeaseActive(subject) ||
                targetDurabilityLeaseRequired || targetDurabilityModifier != null || !TargetDurabilityLeaseReleased ||
                !RefreshBidirectionalCombatMemoryLease())
                throw new InvalidOperationException("The revived foe did not return to the isolated encounter.");
            AcquireTargetDurabilityLease(subject, true);
        }

        internal bool EndRevivedAttack(UnitEntityData subject) =>
            ReferenceEquals(subject, target) && targetDurabilityLeaseRequired && ReleaseTargetDurabilityLease(subject);

        // The last owned opponent withdraws. Let the native party combat controller decide when combat ends.
        internal void WithdrawTypedOpponent(CavalierCombatFixtureAdmission admission, bool bystander,
            Newtonsoft.Json.Linq.JArray rows)
        {
            admission.AssertLive();
            // The installed TrueNeutrals object is a BlueprintFaction. Resolve the
            // untyped asset first so a changed asset kind fails before memory release.
            const string withdrawalFaction = "6e3318c9f3f1b044c8e72823ba2f9000";
            var neutral = ResourcesLibrary.TryGetBlueprint(withdrawalFaction) as BlueprintFaction;
            if (neutral == null || neutral.AssetGuid != withdrawalFaction || !neutral.Neutral ||
                neutral.AlwaysEnemy || neutral.IsDirectlyControllable || neutral.AttackFactions == null ||
                neutral.AttackFactions.Length != 0 || neutral == Game.Instance.BlueprintRoot.PlayerFaction)
                throw new InvalidOperationException("Invalid withdrawal faction");
            if (!admission.TypedSelection || target == null || target.Blueprint.AssetGuid != admission.TargetBlueprint(bystander) ||
                !OwnsWithdrawalGroup() || !ReferenceEquals(combatMemoryTargetGroup, runtimeGroup) ||
                !ReferenceEquals(combatMemoryObserverGroup, admission.Rider.Group) ||
                CreatedRuntimeGroupId != RuntimeGroupPrefix + admission.TargetGroupKey(bystander) || borrowedNativeFaction ||
                runtimeFaction == null || target.Faction != runtimeFaction || !target.Commands.Empty || !ValidateTargetBrainLeaseActive(target) ||
                !ReferenceEquals(combatMemoryObserver, admission.Rider) || !ReferenceEquals(combatMemoryTarget, target) || !RemoveCombatMemory())
                throw new InvalidOperationException("The withdrawing combatant is not the isolated opponent and its owned memory lease.");
            var row = new Newtonsoft.Json.Linq.JObject
            {
                ["frame"] = Time.frameCount, ["rider"] = admission.Rider.UniqueId, ["target"] = target.UniqueId,
                ["group"] = CreatedRuntimeGroupId, ["memoryRemoved"] = combatMemoryRemoved
            };
            rows.Add(row);
            target.Descriptor.SwitchFactions(neutral, true);
            var player = Game.Instance.BlueprintRoot.PlayerFaction;
            row["faction"] = target.Faction.AssetGuid;
            row["unitAttacksPlayer"] = target.AttackFactions.Contains(player);
            row["cachedPlayer"] = runtimeGroup.AttackFactions.Contains(player);
            row["immediateHostile"] = target.IsEnemy(admission.Rider) || admission.Rider.IsEnemy(target);
            if (!ReferenceEquals(target.Faction, neutral) || (bool)row["unitAttacksPlayer"] ||
                target.IsDirectlyControllable || !target.IsInState || !target.Descriptor.State.IsConscious)
                throw new InvalidOperationException("Failed typed faction switch");
        }

        internal bool OwnsPersistentTarget(UnitEntityData unit) =>
            unit != null && ReferenceEquals(unit, target) && borrowedNativeFaction && !TargetDurabilityLeaseAcquired &&
            ReferenceEquals(unit.Faction, runtimeFaction) && runtimeFaction.AlwaysEnemy && OwnsWithdrawalGroup() &&
            ReferenceEquals(ResourcesLibrary.TryGetBlueprint<BlueprintFaction>(runtimeFaction.AssetGuid), runtimeFaction) &&
            ReferenceEquals(ResourcesLibrary.TryGetBlueprint<BlueprintUnit>(unit.Blueprint.AssetGuid), unit.Blueprint);

        private bool OwnsWithdrawalGroup() =>
            runtimeGroup != null && !runtimeGroup.Disposed && !runtimeGroup.IsPlayerParty &&
            runtimeGroupId == CreatedRuntimeGroupId && runtimeGroup.Id == runtimeGroupId && target.GroupId == runtimeGroupId &&
            ReferenceEquals(ReadLifeGroup(target), runtimeGroup) && runtimeGroup.Count == 1 && ReferenceEquals(runtimeGroup[0], target) &&
            ReferenceEquals(Game.Instance.UnitGroupsController.Groups.Single(g => g != null && g.Id == runtimeGroupId), runtimeGroup);

        // SwitchFactions updates the unit now. UnitGroupsController.Tick refreshes
        // the attack list used by IsEnemy later. Observe both without driving either.
        internal bool ObserveWithdrawal(CavalierCombatFixtureAdmission admission, UnitEntityData subject,
            Newtonsoft.Json.Linq.JToken row)
        {
            if (!ReferenceEquals(subject, target) || !OwnsWithdrawalGroup() || target.UniqueId != (string)row["target"] ||
                target.Faction.AssetGuid != (string)row["faction"] || target.IsDirectlyControllable ||
                target.AttackFactions.Contains(Game.Instance.BlueprintRoot.PlayerFaction) || !combatMemoryRemoved)
                throw new InvalidOperationException("Withdrawal custody changed");
            row["observedFrame"] = Time.frameCount;
            row["registered"] = target.IsInState && target.IsInGame;
            row["conscious"] = target.Descriptor.State.IsConscious;
            row["cachedCount"] = runtimeGroup.AttackFactions.Count;
            row["hostile"] = target.IsEnemy(admission.Rider) || admission.Rider.IsEnemy(target);
            if (!(bool)row["registered"] || !(bool)row["conscious"])
                throw new InvalidOperationException("Withdrawal lost living opponent");
            return (int)row["cachedCount"] == 0 && !(bool)row["hostile"];
        }

        private bool RemoveCombatMemory()
        {
            if (combatMemoryRemoved)
            {
                return true;
            }
            if (combatMemoryObserver == null || combatMemoryTarget == null ||
                combatMemoryObserverGroup == null || combatMemoryTargetGroup == null)
            {
                return false;
            }

            combatMemoryObserverGroup.Memory.Remove(combatMemoryTarget);
            // A failed peer queue follows this same path. Never remove the primary's
            // reverse edge here. Its owner releases and verifies it after peer teardown.
            if (lifeMemoryOwner == null) combatMemoryTargetGroup.Memory.Remove(combatMemoryObserver);
            combatMemoryRemoved = !combatMemoryObserverGroup.Memory.Contains(combatMemoryTarget) &&
                (lifeMemoryOwner != null || !combatMemoryTargetGroup.Memory.Contains(combatMemoryObserver));
            if (combatMemoryRemoved)
            {
                combatMemoryObserver = null;
                combatMemoryTarget = null;
                combatMemoryObserverGroup = null;
                combatMemoryTargetGroup = null;
            }
            return combatMemoryRemoved;
        }

        private bool TryRefreshBidirectionalCombatMemoryLease()
        {
            var game = Game.Instance;
            // Each condition is named so a native refusal says which one failed (the first
            // owner-seed RT run, 20261018-c7b-world26-ownerseed-b4s2-rt, refused here without it).
            LastCombatMemoryLeaseFailure =
                game?.TimeController == null ? "no game time controller" :
                combatMemoryObserver == null || combatMemoryTarget == null ? "observer or target missing" :
                combatMemoryObserverGroup == null || combatMemoryTargetGroup == null ? "observer or target group missing" :
                combatMemoryObserverGroup.Disposed || combatMemoryTargetGroup.Disposed ? "observer or target group disposed" :
                combatMemoryObserver.Group != combatMemoryObserverGroup ? "observer changed group" :
                combatMemoryTarget.Group != combatMemoryTargetGroup ? "target changed group" :
                !ValidateTargetBrainLeaseActive(combatMemoryTarget) ? "target brain lease inactive" :
                !targetSleeplessLeaseActive || !combatMemoryTarget.Sleepless ? "target sleepless lease inactive" :
                !combatMemoryObserver.IsInState ? "observer not in state" :
                !combatMemoryTarget.IsInState ? "target not in state" :
                nonPairPartyAiLease == null ? "non-pair party AI lease missing" :
                !nonPairPartyAiLease.ValidateActive() ? "non-pair party AI lease: " + nonPairPartyAiLease.LastError : null;
            if (LastCombatMemoryLeaseFailure != null)
            {
                return false;
            }

            var observedTarget = combatMemoryObserverGroup.Memory.Add(combatMemoryTarget);
            if (lifeMemoryOwner != null)
            {
                if (observedTarget == null || !SharesLifeMemory() || !combatMemoryTargetGroup.Memory.Contains(combatMemoryObserver))
                {
                    LastCombatMemoryLeaseFailure = "life peer lacks a primary-owned reverse edge";
                    return false;
                }
                observedTarget.LastDetectTime = game.TimeController.GameTime;
                return PlayerGroupMemoryContainsTarget && TargetGroupMemoryContainsRider;
            }
            var observedRider = combatMemoryTargetGroup.Memory.Add(combatMemoryObserver);
            if (observedTarget == null || observedRider == null)
            {
                LastCombatMemoryLeaseFailure = "group memory refused an entry";
                return false;
            }
            observedTarget.LastDetectTime = game.TimeController.GameTime;
            observedRider.LastDetectTime = game.TimeController.GameTime;
            if (!combatMemoryObserver.IsAwake)
            {
                combatMemoryObserver.Wake();
            }
            if (!combatMemoryTarget.IsAwake)
            {
                combatMemoryTarget.Wake();
            }
            return PlayerGroupMemoryContainsTarget && TargetGroupMemoryContainsRider;
        }

        private bool ReleaseTargetSleeplessLease(UnitEntityData current)
        {
            if (!targetSleeplessLeaseActive)
            {
                return TargetSleeplessLeaseReleased;
            }
            if (current == null)
            {
                targetSleeplessLeaseActive = false;
                TargetSleeplessLeaseReleased = true;
                return true;
            }

            current.Sleepless = targetSleeplessBefore;
            TargetSleeplessLeaseReleased = current.Sleepless == targetSleeplessBefore;
            if (TargetSleeplessLeaseReleased)
            {
                targetSleeplessLeaseActive = false;
            }
            return TargetSleeplessLeaseReleased;
        }

        private bool IsIncomingTarget(UnitEntityData observedTarget)
        {
            return !disposed && target != null && observedTarget == target;
        }

        private bool ReleaseRuntimeGroup()
        {
            if (runtimeGroup == null)
            {
                if (string.IsNullOrEmpty(runtimeGroupId))
                {
                    return true;
                }
                var lookupController = Game.Instance?.UnitGroupsController;
                if (lookupController == null)
                {
                    return false;
                }
                var matchingGroups = lookupController.Groups.Where(group =>
                    group != null && string.Equals(group.Id, runtimeGroupId, StringComparison.Ordinal)).ToArray();
                if (matchingGroups.Length == 0)
                {
                    runtimeGroupId = null;
                    return true;
                }
                if (matchingGroups.Length != 1)
                {
                    return false;
                }
                runtimeGroup = matchingGroups[0];
            }
            var groupsController = Game.Instance?.UnitGroupsController;
            if (groupsController == null || !runtimeGroup.Empty())
            {
                return false;
            }
            if (groupsController.Groups.Any(group =>
                group != runtimeGroup && group != null &&
                string.Equals(group.Id, runtimeGroupId, StringComparison.Ordinal)))
            {
                return false;
            }
            groupsController.Groups.Remove(runtimeGroup);
            if (!runtimeGroup.Disposed)
            {
                runtimeGroup.Dispose();
            }
            var removed = runtimeGroup.Disposed && !groupsController.Groups.Contains(runtimeGroup);
            if (removed)
            {
                runtimeGroup = null;
                runtimeGroupId = null;
            }
            return removed;
        }

        private static bool ReleaseDetachedSpawnGroup(
            UnitGroupsController groupsController,
            UnitGroup[] groupsBeforeSpawn,
            UnitGroup spawnGroup,
            UnitEntityData spawnedTarget)
        {
            if (groupsController == null || groupsBeforeSpawn == null || spawnGroup == null ||
                spawnGroup.Any(unit => unit == spawnedTarget))
            {
                return false;
            }
            if (groupsBeforeSpawn.Contains(spawnGroup))
            {
                return true;
            }
            if (spawnGroup.IsPlayerParty || !spawnGroup.Empty())
            {
                return false;
            }
            groupsController.Groups.Remove(spawnGroup);
            if (!spawnGroup.Disposed)
            {
                spawnGroup.Dispose();
            }
            return spawnGroup.Disposed && !groupsController.Groups.Contains(spawnGroup);
        }

        internal static void ValidatePlacement(Vector3 riderPosition, Vector3 targetPosition)
        {
            var delta = targetPosition - riderPosition;
            delta.y = 0f;
            if (!MountedCombatSpatialPolicy.IsWithinDiagnosticSpawnBounds(delta.magnitude))
            {
                throw new InvalidOperationException("Diagnostic target placement is outside the bounded rider-relative range.");
            }
            if (global::AstarPath.active == null)
            {
                throw new InvalidOperationException("Diagnostic target placement requires the active native navigation graph.");
            }
            var nearest = global::AstarPath.active.GetNearest(targetPosition);
            if (nearest.node == null || !nearest.node.Walkable)
            {
                throw new InvalidOperationException("Diagnostic target placement is not on a walkable native node.");
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(DiagnosticCombatTargetService));
            }
        }
    }

    internal sealed class DiagnosticIncomingAttackSnapshot
    {
        private DiagnosticIncomingAttackSnapshot()
        {
        }

        public bool BeforeExpectedDispatch { get; private set; }

        public string InitiatorId { get; private set; }

        public string InitiatorBlueprintId { get; private set; }

        public bool InitiatorIsPlayerFaction { get; private set; }

        public bool InitiatorIsPlayersEnemy { get; private set; }

        public string InitiatorGroupId { get; private set; }

        public bool InitiatorGroupIsPlayerParty { get; private set; }

        public bool InitiatorSharesRiderGroup { get; private set; }

        public bool InitiatorSharesMountGroup { get; private set; }

        public bool InitiatorDirectlyControllable { get; private set; }

        public bool InitiatorEffectiveAiEnabled { get; private set; }

        public bool InitiatorRawAiEnabled { get; private set; }

        public bool InitiatorCommandsEmpty { get; private set; }

        public string WeaponBlueprintId { get; private set; }

        public bool IsAttackOfOpportunity { get; private set; }

        public bool IsCharge { get; private set; }

        public static DiagnosticIncomingAttackSnapshot Capture(
            RuleAttackWithWeapon rule,
            bool beforeExpectedDispatch,
            UnitEntityData expectedRider,
            UnitEntityData expectedMount,
            FieldInfo aiBackingField)
        {
            if (rule?.Initiator == null || rule.Target == null || rule.Weapon?.Blueprint == null ||
                aiBackingField == null || aiBackingField.FieldType != typeof(bool))
            {
                return null;
            }

            var initiatorGroup = rule.Initiator.Group;
            var riderGroup = expectedRider?.Group;
            var mountGroup = expectedMount?.Group;

            return new DiagnosticIncomingAttackSnapshot
            {
                BeforeExpectedDispatch = beforeExpectedDispatch,
                InitiatorId = rule.Initiator.UniqueId,
                InitiatorBlueprintId = rule.Initiator.Blueprint?.AssetGuid,
                InitiatorIsPlayerFaction = rule.Initiator.IsPlayerFaction,
                InitiatorIsPlayersEnemy = rule.Initiator.IsPlayersEnemy,
                InitiatorGroupId = initiatorGroup?.Id,
                InitiatorGroupIsPlayerParty = initiatorGroup != null && initiatorGroup.IsPlayerParty,
                InitiatorSharesRiderGroup = initiatorGroup != null && initiatorGroup == riderGroup,
                InitiatorSharesMountGroup = initiatorGroup != null && initiatorGroup == mountGroup,
                InitiatorDirectlyControllable = rule.Initiator.IsDirectlyControllable,
                InitiatorEffectiveAiEnabled = rule.Initiator.IsAIEnabled,
                InitiatorRawAiEnabled = (bool)aiBackingField.GetValue(rule.Initiator),
                InitiatorCommandsEmpty = rule.Initiator.Commands != null && rule.Initiator.Commands.Empty,
                WeaponBlueprintId = rule.Weapon.Blueprint.AssetGuid,
                IsAttackOfOpportunity = rule.IsAttackOfOpportunity,
                IsCharge = rule.IsCharge
            };
        }
    }

    internal sealed class DiagnosticIncomingDamageSnapshot
    {
        private DiagnosticIncomingDamageSnapshot()
        {
        }

        public bool BeforeExpectedDispatch { get; private set; }

        public string InitiatorId { get; private set; }

        public string InitiatorBlueprintId { get; private set; }

        public bool InitiatorIsPlayerFaction { get; private set; }

        public bool InitiatorIsPlayersEnemy { get; private set; }

        public int Damage { get; private set; }

        public bool IsFake { get; private set; }

        public bool IsDot { get; private set; }

        public bool AttackRollPresent { get; private set; }

        public string WeaponBlueprintId { get; private set; }

        public string SourceAbilityBlueprintId { get; private set; }

        public string SourceAreaBlueprintId { get; private set; }

        public static DiagnosticIncomingDamageSnapshot Capture(
            RuleDealDamage rule,
            bool beforeExpectedDispatch)
        {
            if (rule?.Initiator == null || rule.Target == null)
            {
                return null;
            }

            return new DiagnosticIncomingDamageSnapshot
            {
                BeforeExpectedDispatch = beforeExpectedDispatch,
                InitiatorId = rule.Initiator.UniqueId,
                InitiatorBlueprintId = rule.Initiator.Blueprint?.AssetGuid,
                InitiatorIsPlayerFaction = rule.Initiator.IsPlayerFaction,
                InitiatorIsPlayersEnemy = rule.Initiator.IsPlayersEnemy,
                Damage = rule.Damage,
                IsFake = rule.IsFake,
                IsDot = rule.IsDot,
                AttackRollPresent = rule.AttackRoll != null,
                WeaponBlueprintId = rule.AttackRoll?.Weapon?.Blueprint?.AssetGuid,
                SourceAbilityBlueprintId = rule.SourceAbility?.AssetGuid,
                SourceAreaBlueprintId = rule.SourceArea?.AssetGuid
            };
        }
    }

    internal sealed class DiagnosticTargetLifeSnapshot
    {
        private DiagnosticTargetLifeSnapshot()
        {
        }

        public string LifeState { get; private set; }

        public bool Conscious { get; private set; }

        public bool Dead { get; private set; }

        public bool FinallyDead { get; private set; }

        public int Damage { get; private set; }

        public int NonLethalDamage { get; private set; }

        public int HitPoints { get; private set; }

        public int Constitution { get; private set; }

        public bool ForceKill { get; private set; }

        public bool MarkedForDeath { get; private set; }

        public static DiagnosticTargetLifeSnapshot Capture(UnitEntityData unit)
        {
            var state = unit?.Descriptor?.State;
            if (unit == null || state == null || unit.Stats == null)
            {
                return null;
            }

            return new DiagnosticTargetLifeSnapshot
            {
                LifeState = state.LifeState.ToString(),
                Conscious = state.IsConscious,
                Dead = state.IsDead,
                FinallyDead = state.IsFinallyDead,
                Damage = unit.Damage,
                NonLethalDamage = unit.DamageNonLethal,
                HitPoints = (int)unit.Stats.HitPoints,
                Constitution = (int)unit.Stats.Constitution,
                ForceKill = state.ForceKill,
                MarkedForDeath = state.MarkedForDeath
            };
        }
    }

    internal sealed class DiagnosticTargetLifeTransition
    {
        public DiagnosticTargetLifeTransition(
            string previousLifeState,
            string currentLifeState,
            DiagnosticTargetLifeSnapshot snapshot)
        {
            PreviousLifeState = previousLifeState;
            CurrentLifeState = currentLifeState;
            Snapshot = snapshot;
        }

        public string PreviousLifeState { get; }

        public string CurrentLifeState { get; }

        public DiagnosticTargetLifeSnapshot Snapshot { get; }
    }
}
