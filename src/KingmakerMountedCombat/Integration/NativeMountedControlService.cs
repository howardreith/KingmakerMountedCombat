using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Localization;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.Selection;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerMountedCombat.Diagnostics;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // Diagnostics only (CaptureOwnerObservations).
    internal sealed class NativeMountedControlOwnerObservation
    {
        public string UnitId { get; set; }
        public int HotbarSlots { get; set; }
        public List<NativeMountedControlFactObservation> Facts { get; } = new List<NativeMountedControlFactObservation>();
    }

    internal sealed class NativeMountedControlFactObservation
    {
        public string AbilityGuid { get; set; }
        public string Ability { get; set; }
        public string Kind { get; set; }
        public bool Desired { get; set; }
        public int Count { get; set; }
    }

    internal sealed class NativeMountedControlSnapshot
    {
        public bool Registered { get; set; }
        public bool Enabled { get; set; }
        public bool SerializationSuspended { get; set; }
        public int ExactFactCount { get; set; }
        public int DuplicateFactCount { get; set; }
        public int ManagedHotbarSlotCount { get; set; }
        public long TargetSelectionStartCount { get; set; }
        public long TargetSelectionEndCount { get; set; }
        public long NativeCastRequestCount { get; set; }
        public long NativeRefusalCount { get; set; }
        public long DispatchAcceptedCount { get; set; }
        public long DispatchRejectedCount { get; set; }
        public long NativePrimaryShellPrepareCount { get; set; }
        public string LastNativePrimaryShellObservation { get; set; }
        public int ActivationRecordCount { get; set; }
        public int RiderPrimaryRelationshipEndCount { get; set; }
    }

    internal sealed partial class NativeMountedControlService : IDisposable,
        IClickActionHandler,
        IAbilityTargetSelectionUIHandler
    {
        internal const string MountAbilityGuid = "f053faad986631688defa003cd7bda0e";
        internal const string DismountAbilityGuid = "3af2b81f4d72bbb30501fa730fcdf36e";
        internal const string RiderPrimaryAbilityGuid = "27364df661b3c121eabb97a31aa73a83";
        internal const string MountPrimaryAbilityGuid = "f88a50d6fdbebbd709c3e323d2f52f5e";
        internal const string MountedChargeAbilityGuid = "d79eaec224a7a832e738eb81baef9d49";
        // F2 CTRL-02: the one public Mount / Dismount control.
        internal const string MountStateAbilityGuid = "26151090ad4744ea96dbb7e0537a4a7f";

        private const int DisplayNameFieldToken = 0x04006955;
        private const int DescriptionFieldToken = 0x04006956;
        private const int IconFieldToken = 0x04006957;
        private const int LocalizedStringKeyFieldToken = 0x04004C56;

        private static readonly FieldInfo DisplayNameField = ResolveField(
            typeof(BlueprintUnitFact), "m_DisplayName", DisplayNameFieldToken, typeof(LocalizedString));
        private static readonly FieldInfo DescriptionField = ResolveField(
            typeof(BlueprintUnitFact), "m_Description", DescriptionFieldToken, typeof(LocalizedString));
        private static readonly FieldInfo IconField = ResolveField(
            typeof(BlueprintUnitFact), "m_Icon", IconFieldToken, typeof(Sprite));
        private static readonly FieldInfo LocalizedStringKeyField = ResolveField(
            typeof(LocalizedString), "m_Key", LocalizedStringKeyFieldToken, typeof(string));
        private static readonly MethodInfo MountApproachRadiusSetter = ResolveMountApproachRadiusSetter();
        private static readonly FieldInfo RequestedPathField = ResolveMovementAgentField("m_RequestedPath", typeof(Pathfinding.Path));
        private static readonly FieldInfo StuckTimeField = ResolveMovementAgentField("m_StuckTimeStop", typeof(float));
        private static readonly FieldInfo WalkDestinationField = ResolveMovementAgentField("m_Destination", typeof(Vector3?));

        private readonly GameMountedRelationshipService relationship;
        private readonly MountedPlayerActionController playerAction;
        private readonly MountedCombatController combat;
        private readonly HorseCompanionBlueprintService horseCompanion;
        private readonly DiagnosticSettings settings;
        private readonly NativeLifecycleDeliveryLedger lifecycleLedger;
        private readonly NativeMountedAbilityActivationLedger activationLedger =
            new NativeMountedAbilityActivationLedger();
        private readonly IModLogger logger;
        private readonly List<UnityEngine.Object> ownedObjects = new List<UnityEngine.Object>();
        private readonly List<HotbarSerializationLease> hotbarSerializationLeases =
            new List<HotbarSerializationLease>();
        private readonly Dictionary<string, string> localization =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "KMC.Native.Mount.Name", "Mount Companion" },
                { "KMC.Native.Empty", "" },
                // The hidden delivery shell of the ordinary Charge while mounted: logs and target selection read "Charge".
                { "KMC.Native.MountedCharge.Name", "Charge" },
                { "KMC.Native.MountedCharge.Description", "Charge an enemy in a clear straight line as a full-round action. While mounted, your mount carries the charge, and you both attack when you reach the target. The mount's attack uses its own standard action. You both gain a +2 bonus on this attack roll and take a -2 penalty to Armor Class for 1 round." },
                { "KMC.Native.MountState.Name", "Mount / Dismount" },
                { "KMC.Native.MountState.Description", "Mount your eligible companion, or dismount if you are already riding. Outside combat this is free. In combat it costs a Move action." },
                { "KMC.Native.Mount.Description", "Select your own active companion: a Horse, Riding Dog, Mammoth, Bear, Boar, Dog, Wolf, Elk, Smilodon, Leopard or Monitor Lizard that is at least one size category larger than you. Walk into reach and mount. Outside combat this is free; during an encounter it costs one Move action, taken by the ability's own move order. You can queue this order while gameplay is paused; it executes after unpausing." },
                { "KMC.Native.Dismount.Name", "Dismount" },
                { "KMC.Native.Dismount.Description", "Get off your companion. Outside combat this is free; during an encounter it costs one Move action, taken by the ability's own move order." },
                { "KMC.Native.RiderPrimary.Name", "Rider Primary" },
                { "KMC.Native.RiderPrimary.Description", "Make one mounted attack with your equipped melee or ranged weapon. Uses the rider's Standard action. In turn-based mode, use this on the rider's own turn. Private preview: mounted turn-based movement costs are not yet qualified." },
                { "KMC.Native.MountPrimary.Name", "Mount Primary" },
                { "KMC.Native.MountPrimary.Description", "Make one natural attack with your mount, using its Standard action. In turn-based mode, select the companion on its own turn. You may then use its remaining legal actions. Private preview: mounted turn-based movement costs are not yet qualified." }
            };

        private List<BlueprintScriptableObject> blueprintList;
        private BlueprintAbility mountAbility;
        private BlueprintAbility dismountAbility;
        private BlueprintAbility riderPrimaryAbility;
        private BlueprintAbility mountPrimaryAbility;
        private BlueprintAbility mountedChargeAbility;
        private BlueprintAbility mountStateAbility;
        private LocalizationPack localizedPack;
        private bool restoringSlots;
        private bool registered;
        private bool enabled;
        private bool subscribed;
        private bool serializationSuspended;
        private bool targetSelectionMode;
        private PendingNativeActivation pendingActivation;
        private bool disposed;

        public NativeMountedControlService(
            GameMountedRelationshipService relationship,
            MountedPlayerActionController playerAction,
            MountedCombatController combat,
            HorseCompanionBlueprintService horseCompanion,
            DiagnosticSettings settings,
            NativeLifecycleDeliveryLedger lifecycleLedger,
            IModLogger logger)
        {
            this.relationship = relationship ?? throw new ArgumentNullException(nameof(relationship));
            this.playerAction = playerAction ?? throw new ArgumentNullException(nameof(playerAction));
            this.combat = combat ?? throw new ArgumentNullException(nameof(combat));
            this.horseCompanion = horseCompanion ?? throw new ArgumentNullException(nameof(horseCompanion));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.lifecycleLedger = lifecycleLedger ?? throw new ArgumentNullException(nameof(lifecycleLedger));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            CreateToolbarLifecycle();
            NativeMountedAbilityBridge.Service = this;
        }

        internal BlueprintAbility MountAbility => mountAbility;

        internal BlueprintAbility DismountAbility => dismountAbility;

        internal BlueprintAbility MountedChargeAbility => mountedChargeAbility;

        internal BlueprintAbility RiderPrimaryAbility => riderPrimaryAbility;

        internal BlueprintAbility MountPrimaryAbility => mountPrimaryAbility;

        internal BlueprintAbility MountStateAbility => mountStateAbility;

        // Set by persistence: false while a selected load still has slot bindings to restore. Null means no persistence.
        internal Func<bool> PlacementSettled { get; set; }

        // Set by the composition root: true while the prepare-to-remove cleanup save is written, so that archive records
        // no control slot or placement row. Native serialization already blanks the slots themselves.
        internal Func<bool> PersistentRowsSuppressed { get; set; }

        internal long PublicControlCommandRefusedCount { get; private set; }

        // What each automatic placement saw: the main bar before it, and the slot it chose (-1: full). Observation only.
        internal sealed class InitialPlacementObservation
        {
            internal string UnitId;
            internal int Index;
            internal int Frame;
            internal string[] MainBarBefore;
        }

        private readonly List<InitialPlacementObservation> initialPlacements = new List<InitialPlacementObservation>();

        internal IReadOnlyList<InitialPlacementObservation> InitialPlacements => initialPlacements;

        internal bool SerializationSuspended => serializationSuspended;

        // Mounted Combat's services are enabled (CompositionRoot.SetEnabled drives SetEnabled) and not disposed.
        internal bool IsActive => enabled && !disposed;

        // ATTACK-01: Rider Primary and Mount Primary are retired from gameplay. Their definitions stay registered so an
        // older reference resolves; the facts are leased only for a runtime scenario that explicitly selected them.
        internal bool RetiredPrimaryHelpersSelected { get; set; }

        internal long TargetSelectionStartCount { get; private set; }

        internal long TargetSelectionEndCount { get; private set; }

        internal long NativeCastRequestCount { get; private set; }

        internal long NativeRefusalCount { get; private set; }

        internal long DispatchAcceptedCount { get; private set; }

        internal long DispatchRejectedCount { get; private set; }

        // The last rejected dispatch with the reason the player was shown. Observation only.
        internal sealed class DispatchRefusal
        {
            internal NativeMountedControlKind Kind;
            internal string CasterId, TargetId, Reason;
        }

        internal DispatchRefusal LastDispatchRefusal { get; private set; }

        internal long NativePrimaryShellPrepareCount { get; private set; }

        internal string LastNativePrimaryShellObservation { get; private set; } = "not-observed";

        // One exact record per native relationship shell, taken at the command's
        // own Init boundary. It binds the transition that shell may later deliver
        // to the caster and the relationship generation it was created against, so
        // a stale shell cannot transition a relationship it never targeted and a
        // repeated delivery of the same shell is recognized as the same control.
        private sealed class NativeRelationshipShell
        {
            // The live native context may outlast its command slot. Its CWT value
            // retains the exact command until context custody itself is released.
            internal readonly UnitUseAbility Command;
            internal NativeRelationshipShell(UnitUseAbility command)
            { Command = command ?? throw new ArgumentNullException(nameof(command)); }
            public NativeMountedControlKind Kind;
            public long GenerationAtInit;
            public MountedPairRequest<UnitEntityData, GameMountedRelationshipService> PairRequest;
            public string CasterId;
            public string TargetId;
            public string ControlIdentity;
            // Bound to the exact AbilityExecutionContext this command created at its
            // own OnAction boundary. That binding, not the caster's current Move
            // slot, is what survives to Deliver.
            public bool ProcessBound;
            // Exactly-once: a shell that has already delivered its transition can
            // never deliver a second one.
            public bool Consumed;
            // A shell refused for a permanent reason is retired and can never become
            // valid again, whichever exact binding later presents it.
            public bool Retired;
            public string RetiredReason;
            // The paths the game had given this pending order when a body shrank on the way, by the game's own number, each with the distance it was asked for.
            public Dictionary<ushort, float> FormerWays;
        }

        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<UnitUseAbility, NativeRelationshipShell>
            relationshipShells = new System.Runtime.CompilerServices.ConditionalWeakTable<UnitUseAbility, NativeRelationshipShell>();
        // The exact process binding. Established at OnAction, consumed at Deliver.
        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<AbilityExecutionContext, NativeRelationshipShell>
            relationshipShellContexts = new System.Runtime.CompilerServices.ConditionalWeakTable<AbilityExecutionContext, NativeRelationshipShell>();
        private long relationshipShellSequence;

        // Read-only diagnostic projection; no lookup creates a shell or changes ownership.
        internal RelationshipCommandIdentity CaptureRelationshipCommandIdentity(UnitUseAbility command)
        {
            NativeRelationshipShell shell;
            if (command == null || !relationshipShells.TryGetValue(command, out shell)) return null;
            return new RelationshipCommandIdentity(command, shell.ControlIdentity,
                command.ExecutionProcess, command.ExecutionProcess?.Context, shell.CasterId,
                shell.TargetId, shell.GenerationAtInit, command.Type.ToString(), command.Spell?.Blueprint?.AssetGuid);
        }

        internal bool HasExactRelationshipProcessBinding(UnitUseAbility command)
        {
            NativeRelationshipShell shell, bound;
            var context = command?.ExecutionProcess?.Context;
            return context != null && relationshipShells.TryGetValue(command, out shell) &&
                relationshipShellContexts.TryGetValue(context, out bound) && ReferenceEquals(shell, bound) &&
                shell.ProcessBound && !poisonedContexts.TryGetValue(context, out _);
        }

        internal long NativeRelationshipShellCount { get; private set; }

        internal long NativeRelationshipProcessBindingCount { get; private set; }

        internal string LastNativeRelationshipShellObservation { get; private set; } = "not-observed";

        // A typed per-command lifecycle ledger. Every stage and every early-return
        // reason is recorded with the state that decided it, so a missing shell names
        // the exact failed predicate instead of only reporting a zero count.
        internal enum NativeShellStage
        {
            InitObserved = 0,
            InitRefused = 1,
            Registered = 2,
            ApproachClamped = 3,
            ProcessBound = 4,
            ProcessBindingRefused = 5,
            DeliverResolved = 6,
            DeliverRefused = 7,
            DeliverConsumed = 8,
            ApproachInterrupted = 9
        }

        internal sealed class NativeShellLifecycleRecord
        {
            public long Sequence;
            public NativeShellStage Stage;
            public string ControlIdentity;
            public string Predicate;
            public string State;

            public override string ToString() =>
                Sequence.ToString(CultureInfo.InvariantCulture) + ":" + Stage +
                ";control=" + (ControlIdentity ?? "<none>") +
                ";predicate=" + (Predicate ?? "<none>") +
                ";" + (State ?? string.Empty);
        }

        private const int MaxShellLifecycleRecords = 64;
        private readonly List<NativeShellLifecycleRecord> shellLifecycle = new List<NativeShellLifecycleRecord>();
        private long shellLifecycleSequence;

        internal IReadOnlyList<NativeShellLifecycleRecord> NativeShellLifecycle => shellLifecycle;

        internal string DescribeNativeShellLifecycle()
        {
            if (shellLifecycle.Count == 0) { return "no-shell-lifecycle-records"; }
            var parts = new string[shellLifecycle.Count];
            for (var index = 0; index < shellLifecycle.Count; index++) { parts[index] = shellLifecycle[index].ToString(); }
            return string.Join(" | ", parts);
        }

        // Contexts whose ownership is unresolvable. A poisoned context is permanently
        // terminal: no binding is admitted on it and no delivery resolves through it,
        // whatever the Move slot later contains.
        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<AbilityExecutionContext, string>
            poisonedContexts = new System.Runtime.CompilerServices.ConditionalWeakTable<AbilityExecutionContext, string>();

        internal long PoisonedExecutionContextCount { get; private set; }

        private void PoisonExecutionContext(
            AbilityExecutionContext context, NativeRelationshipShell first, NativeRelationshipShell second)
        {
            if (context == null) { return; }
            string existing;
            if (!poisonedContexts.TryGetValue(context, out existing))
            {
                poisonedContexts.Add(context,
                    "conflict:" + (first?.ControlIdentity ?? "<none>") + "|" + (second?.ControlIdentity ?? "<none>"));
                PoisonedExecutionContextCount++;
            }
            RetireShell(first, "context-conflict");
            RetireShell(second, "context-conflict");
            RecordShellLifecycle(NativeShellStage.ProcessBindingRefused, second?.ControlIdentity,
                "context-conflict-poisoned",
                "firstControl=" + (first?.ControlIdentity ?? "<none>") +
                ";secondControl=" + (second?.ControlIdentity ?? "<none>") +
                ";bothRetired=" + ((first == null || first.Retired) && (second == null || second.Retired)));
        }

        // Permanent refusal. A retired shell can never be resolved again, so a stale or
        // rejected transition cannot be revived by a later binding.
        private void RetireShell(NativeRelationshipShell shell, string reason)
        {
            if (shell == null || shell.Retired) { return; }
            shell.Retired = true;
            shell.RetiredReason = reason;
            NativeRelationshipShellRetiredCount++;
        }

        internal long NativeRelationshipShellRetiredCount { get; private set; }

        private void RecordShellLifecycle(NativeShellStage stage, string controlIdentity, string predicate, string state)
        {
            shellLifecycle.Add(new NativeShellLifecycleRecord
            {
                Sequence = ++shellLifecycleSequence,
                Stage = stage,
                ControlIdentity = controlIdentity,
                Predicate = predicate,
                State = state
            });
            while (shellLifecycle.Count > MaxShellLifecycleRecords) { shellLifecycle.RemoveAt(0); }
        }

        // The complete predicate state PrepareNativeMountApproach decides from. Every
        // early return names which of these failed rather than returning silently.
        private string DescribeInitPredicates(UnitUseAbility command)
        {
            var blueprint = command?.Spell?.Blueprint;
            var caster = command?.Executor;
            var target = command?.Target?.Unit;
            return "disposed=" + disposed + ";serviceEnabled=" + enabled + ";serviceRegistered=" + registered +
                ";serializationSuspended=" + serializationSuspended +
                ";commandPresent=" + (command != null) +
                ";commandStarted=" + (command == null ? "<none>" : command.IsStarted.ToString()) +
                ";commandFinished=" + (command == null ? "<none>" : command.IsFinished.ToString()) +
                ";blueprint=" + (blueprint == null ? "<none>" : blueprint.AssetGuid) +
                ";isMountBlueprint=" + ReferenceEquals(blueprint, mountAbility) +
                ";isDismountBlueprint=" + ReferenceEquals(blueprint, dismountAbility) +
                ";executor=" + (caster?.UniqueId ?? "<none>") +
                ";spellCaster=" + (command?.Spell?.Caster?.Unit?.UniqueId ?? "<none>") +
                ";executorIsSpellCaster=" + (caster != null && command.Spell?.Caster?.Unit == caster) +
                ";casterView=" + (caster?.View != null) +
                ";target=" + (target?.UniqueId ?? "<none>") +
                ";targetView=" + (target?.View != null) +
                ";targetIsCasterPet=" + (caster != null && target != null && target == caster.Descriptor?.Pet) +
                ";targetMasterIsCaster=" + (caster != null && target != null && target.Descriptor?.Master.Value == caster) +
                ";targetProfileSupported=" + (target != null && SupportedMountedProfiles.IsSupported(target)) +
                ";targetIsCaster=" + (caster != null && target == caster) +
                ";generation=" + relationship.MountedPairGeneration;
        }

        // The exact reason the last relationship delivery was refused, and what its
        // Move slot actually held. A shell refusal is raised as a native warning
        // rather than written to the player-action feedback, so without this a
        // refused delivery is invisible to a scenario that only samples feedback.
        internal string LastRelationshipShellRefusal { get; private set; } = "not-observed";

        // Read-only. Publishes what the shell recorded at its own Init boundary so a
        // scenario can prove the binding's identity instead of only its presence. Nothing
        // is registered, retired, consumed or created by asking.
        internal bool TryDescribeRelationshipShell(
            UnitCommand command,
            out NativeMountedControlKind kind,
            out string casterId,
            out string targetId,
            out long generationAtInit,
            out bool processBound)
        {
            kind = NativeMountedControlKind.None;
            casterId = null;
            targetId = null;
            generationAtInit = 0;
            processBound = false;
            var ability = command as UnitUseAbility;
            NativeRelationshipShell shell;
            if (ability == null || !relationshipShells.TryGetValue(ability, out shell) || shell == null)
            {
                return false;
            }
            kind = shell.Kind;
            casterId = shell.CasterId;
            targetId = shell.TargetId;
            generationAtInit = shell.GenerationAtInit;
            processBound = shell.ProcessBound;
            return true;
        }

        internal string DescribeRelationshipShellState(UnitEntityData caster)
        {
            var slot = caster?.Commands?.GetCommand(UnitCommand.CommandType.Move);
            NativeRelationshipShell shell = null;
            var ability = slot as UnitUseAbility;
            if (ability != null) { relationshipShells.TryGetValue(ability, out shell); }
            var mountFact = caster?.Descriptor?.Abilities?.GetAbility(mountAbility);
            return "lastShellRefusal=" + (LastRelationshipShellRefusal ?? "<none>") +
                ";serviceEnabled=" + enabled + ";serviceRegistered=" + registered +
                ";serializationSuspended=" + serializationSuspended +
                ";mountAbilityFactPresent=" + (mountFact != null) +
                ";registeredShells=" + NativeRelationshipShellCount +
                ";moveSlot=" + (slot == null ? "<none>" : slot.GetType().Name) +
                ";moveSlotIsUseAbility=" + (ability != null) +
                ";moveSlotHasShell=" + (shell != null) +
                ";moveSlotStarted=" + (slot == null ? "<none>" : slot.IsStarted.ToString()) +
                ";moveSlotFinished=" + (slot == null ? "<none>" : slot.IsFinished.ToString()) +
                ";moveSlotProcessPresent=" + (ability?.ExecutionProcess != null) +
                ";processBindings=" + NativeRelationshipProcessBindingCount +
                ";lastShellRegistration=" + (LastNativeRelationshipShellObservation ?? "<none>") +
                ";lifecycle={" + DescribeNativeShellLifecycle() + "}";
        }

        internal void PrepareNativeMountApproach(UnitUseAbility command)
        {
            // The blueprint test comes FIRST so the lifecycle ledger only ever records
            // relationship abilities. Ordinary gameplay casts thousands of other
            // abilities through this same Init postfix, and none of them may churn a
            // diagnostic ledger.
            // not-a-refusal: an unrelated ability is none of this service's business.
            var blueprint = command?.Spell?.Blueprint;
            var isMount = ReferenceEquals(blueprint, mountAbility);
            var isDismount = ReferenceEquals(blueprint, dismountAbility);
            if (!isMount && !isDismount) { return; }

            // From here every early return names the exact predicate that refused it. A
            // missing shell must never be diagnosable only as registeredShells=0.
            if (disposed || !enabled || !registered || serializationSuspended)
            {
                RecordShellLifecycle(NativeShellStage.InitRefused, null, "service-state", DescribeInitPredicates(command));
                return;
            }
            if (command.IsStarted || command.IsFinished)
            {
                RecordShellLifecycle(NativeShellStage.InitRefused, null, "command-state", DescribeInitPredicates(command));
                return;
            }
            RecordShellLifecycle(NativeShellStage.InitObserved, null, "relationship-blueprint", DescribeInitPredicates(command));
            var caster = command.Executor;
            if (caster == null || command.Spell.Caster?.Unit != caster)
            {
                RecordShellLifecycle(NativeShellStage.InitRefused, null, "caster-identity", DescribeInitPredicates(command));
                return;
            }
            var target = command.Target?.Unit;
            if (isMount && (caster.View == null || target?.View == null ||
                target != caster.Descriptor?.Pet || target.Descriptor?.Master.Value != caster ||
                !SupportedMountedProfiles.IsSupported(target)))
            {
                RecordShellLifecycle(NativeShellStage.InitRefused, null, "mount-target-ownership-view-profile",
                    DescribeInitPredicates(command));
                return;
            }
            if (isDismount && target != caster)
            {
                RecordShellLifecycle(NativeShellStage.InitRefused, null, "dismount-target-is-not-caster",
                    DescribeInitPredicates(command));
                return;
            }

            NativeRelationshipShell existing;
            if (!relationshipShells.TryGetValue(command, out existing))
            {
                if (this.relationship.World?.AdmissionFenced() == true)
                {
                    RecordShellLifecycle(NativeShellStage.InitRefused, null, "world-admission-fenced", DescribeInitPredicates(command));
                    return;
                }
                var requestOwner = isMount ? ResolveControlBoundary(caster, true) : ResolveControlBoundary(caster, false);
                var request = requestOwner?.CaptureNativeRequest(caster, isMount ? target : requestOwner.Mount, isDismount);
                if (request == null)
                {
                    RecordShellLifecycle(NativeShellStage.InitRefused, null, "pair-ownership", DescribeInitPredicates(command));
                    return;
                }
                // The local relationship is the captured owner, never the shared bridge projection.
                var relationship = request.Boundary;
                var shell = new NativeRelationshipShell(command)
                {
                    PairRequest = request,
                    Kind = isMount ? NativeMountedControlKind.MountCompanion : NativeMountedControlKind.Dismount,
                    GenerationAtInit = relationship.MountedPairGeneration,
                    CasterId = caster.UniqueId,
                    TargetId = target?.UniqueId,
                    ControlIdentity = "shell:" + (++relationshipShellSequence).ToString(CultureInfo.InvariantCulture) +
                        ":" + (isMount ? "mount" : "dismount") + ":" + caster.UniqueId
                };
                relationshipShells.Add(command, shell);
                admittedControlCommands.Add(new WeakReference<UnitUseAbility>(command));
                NativeRelationshipShellCount++;
                LastNativeRelationshipShellObservation = "control=" + shell.ControlIdentity +
                    ";generationAtInit=" + shell.GenerationAtInit +
                    ";target=" + (shell.TargetId ?? "<none>");
                RecordShellLifecycle(NativeShellStage.Registered, shell.ControlIdentity, "registered",
                    LastNativeRelationshipShellObservation);
            }

            // not-a-refusal: only the Mount approach radius is clamped.
            if (!isMount) { return; }
            float radius;
            if (CombatMountDismountPolicy.TryGetMountApproachRadius(command.ApproachRadius,
                caster.View.Corpulence, target.View.Corpulence, out radius))
            {
                MountApproachRadiusSetter.Invoke(command, new object[] { radius });
                RecordShellLifecycle(NativeShellStage.ApproachClamped, null, "approach-radius-clamped",
                    "radius=" + radius.ToString(CultureInfo.InvariantCulture));
            }
        }

        // The exact process binding, established at the command's own OnAction
        // boundary.
        //
        // This exists because of an exact native fact read from the installed
        // assembly: UnitUseAbility.OnAction (0x06002737) sets ExecutionProcess from
        // RuleCastSpell and then returns a TERMINAL result unless
        // AbilityExecutionProcess.IsEngageUnit (0x06008FD4). For a relationship
        // control the process does not engage a unit, so the command completes and
        // UnitCommands nulls m_Commands[Move] while the process goes on delivering on
        // later frames. Rediscovering ownership through the caster's current Move slot
        // therefore cannot work at Deliver: the command is no longer there.
        //
        // The binding is exact and one-to-one — this shell to this command's own
        // execution context — not a recent-shell or caster-only lookup.
        internal void BindNativeRelationshipProcess(UnitUseAbility command)
        {
            if (disposed || !enabled || !registered || serializationSuspended || command == null) { return; }
            BindNativeIntentProcess(command);
            NativeRelationshipShell shell;
            if (!relationshipShells.TryGetValue(command, out shell) || shell == null) { return; }
            var context = command.ExecutionProcess?.Context;
            if (context == null)
            {
                RecordShellLifecycle(NativeShellStage.ProcessBindingRefused, shell.ControlIdentity,
                    "execution-process-absent-at-onaction",
                    "processPresent=" + (command.ExecutionProcess != null) +
                    ";commandFinished=" + command.IsFinished + ";commandStarted=" + command.IsStarted);
                return;
            }
            NativeRelationshipShell bound;
            if (relationshipShellContexts.TryGetValue(context, out bound))
            {
                if (!ReferenceEquals(bound, shell))
                {
                    // Two different relationship shells claim one execution context. That
                    // is unresolvable, so the context is POISONED rather than resolved in
                    // favour of either: both shells are retired immediately and the
                    // poisoned context makes every later Deliver refuse, including after
                    // the Move slot has disappeared. Neither the first nor the second
                    // binding is preferred, and there is no fall-through to a slot shell.
                    PoisonExecutionContext(context, bound, shell);
                }
                return;
            }
            if (poisonedContexts.TryGetValue(context, out _))
            {
                RecordShellLifecycle(NativeShellStage.ProcessBindingRefused, shell.ControlIdentity,
                    "context-already-poisoned", "no binding is admitted on a poisoned context");
                RetireShell(shell, "poisoned-context");
                return;
            }
            relationshipShellContexts.Add(context, shell);
            shell.ProcessBound = true;
            NativeRelationshipProcessBindingCount++;
            RecordShellLifecycle(NativeShellStage.ProcessBound, shell.ControlIdentity, "bound-to-execution-context",
                "generationAtInit=" + shell.GenerationAtInit + ";caster=" + (shell.CasterId ?? "<none>") +
                ";target=" + (shell.TargetId ?? "<none>") + ";commandFinished=" + command.IsFinished);
        }

        // R5: the save barrier's exact relationship-transition term.
        //
        // A registered Mount/Dismount shell that has not finished defers a save
        // whether it is queued, approaching or delivering. This is strictly more
        // than NativeSaveEffectBoundary.CommandNeedsSettlement covers, because that
        // predicate requires the command to be RUNNING and so would let a queued but
        // unstarted relationship shell through.
        internal bool OwnsUnsettledRelationshipShell(UnitCommand command)
        {
            var ability = command as UnitUseAbility;
            if (ability == null || ability.IsFinished) { return false; }
            NativeRelationshipShell shell;
            return relationshipShells.TryGetValue(ability, out shell) && shell != null;
        }

        // The transition ledger's own in-flight window: between admission and
        // settlement the relationship is being mutated, so a save must not snapshot
        // it. The window is entirely inside one synchronous game-thread call, so this
        // term is a guard that fails closed rather than one a frame boundary is
        // expected to observe; it is queried instead of argued away.
        internal bool HasUnsettledRelationshipTransition => relationship.World == null ? playerAction.HasVoluntaryTransitionInFlight :
            relationship.World.Pairs.Any(pair => pair.PlayerActions.HasVoluntaryTransitionInFlight);

        // Read-only counters of the voluntary transition ledger, for persistence observations.
        internal MountedTransitionLedger RelationshipTransitionLedger => playerAction.TransitionLedger;

        internal string DescribeRelationshipTransitionSettlement() =>
            "ledgerInFlight=" + playerAction.HasVoluntaryTransitionInFlight +
            ";inFlightControl=" + (playerAction.TransitionLedger.InFlightControlIdentity ?? "<none>") +
            ";registeredShells=" + NativeRelationshipShellCount;

        // The exact shell whose delivery is running: the caster's own native Move
        // slot. A relationship control that cannot find its own shell there is not
        // delivering its own admitted command and is refused.
        private NativeRelationshipShell ResolveDeliveringShell(
            NativeMountedControlKind kind, UnitEntityData caster, UnitEntityData target,
            AbilityExecutionContext context, out string refusal)
        {
            // 1. The authoritative binding: the exact execution context this command
            //    established at its own OnAction boundary.
            NativeRelationshipShell contextShell = null;
            string poison = null;
            var contextPoisoned = context != null && poisonedContexts.TryGetValue(context, out poison);
            if (context != null && !contextPoisoned) { relationshipShellContexts.TryGetValue(context, out contextShell); }

            // 2. The synchronous route, and ONLY that. A Move-slot command is an owner
            //    solely when its own execution process created THIS very context, which
            //    is exactly the case where delivery happened inside OnAction before the
            //    postfix could bind. Anything else occupying that slot is a different
            //    command and is never an owner: this is not a recent-shell, last-shell,
            //    caster-only or generation-only lookup.
            var slot = caster?.Commands?.GetCommand(UnitCommand.CommandType.Move) as UnitUseAbility;
            NativeRelationshipShell slotShell = null;
            var slotOwnsThisContext = slot != null && context != null &&
                ReferenceEquals(slot.ExecutionProcess?.Context, context);
            if (slotOwnsThisContext) { relationshipShells.TryGetValue(slot, out slotShell); }

            // 3. One typed decision over the two bindings. NativeShellBindingPolicy owns
            //    the ordering — poisoned first, then disagreement, then the authoritative
            //    context, then the narrow synchronous slot — so every case is testable
            //    offline rather than only readable here.
            var outcome = NativeShellBindingPolicy.Resolve(
                context != null,
                contextPoisoned,
                contextShell != null,
                slot != null,
                slotOwnsThisContext,
                slotShell != null,
                ReferenceEquals(contextShell, slotShell),
                out refusal);
            var ownership = NativeShellBindingPolicy.DescribeOwnership(outcome);

            if (outcome == NativeShellBindingOutcome.PoisonedContext)
            {
                LastRelationshipShellRefusal = refusal + " " + (poison ?? "<none>");
                RecordShellLifecycle(NativeShellStage.DeliverRefused, null, ownership, poison ?? "<none>");
                return null;
            }
            if (outcome == NativeShellBindingOutcome.Disagreement)
            {
                LastRelationshipShellRefusal = refusal;
                // Poison the context as well as retiring both shells, so this stays
                // terminal after the Move slot disappears.
                PoisonExecutionContext(context, contextShell, slotShell);
                RecordShellLifecycle(NativeShellStage.DeliverRefused, contextShell.ControlIdentity,
                    ownership, "slotControl=" + (slotShell.ControlIdentity ?? "<none>"));
                return null;
            }
            if (outcome == NativeShellBindingOutcome.NoExactOwnership)
            {
                LastRelationshipShellRefusal = refusal + " " + DescribeRelationshipShellState(caster);
                RecordShellLifecycle(NativeShellStage.DeliverRefused, null, ownership,
                    "contextPresent=" + (context != null) +
                    ";slotOwnsThisContext=" + slotOwnsThisContext + ";" + DescribeRelationshipShellState(caster));
                return null;
            }

            var shell = outcome == NativeShellBindingOutcome.ExecutionContext ? contextShell : slotShell;
            var relationship = shell.PairRequest?.Boundary;
            if (relationship == null)
            {
                refusal = "The native command has no captured pair owner.";
                RetireShell(shell, "missing-pair-owner");
                return null;
            }
            // A shell that has already been refused for a permanent reason can never
            // become valid again, whichever binding later presents it.
            if (shell.Retired)
            {
                refusal = "This mounted transition was already refused and cannot be revived.";
                LastRelationshipShellRefusal = refusal + " retiredBecause=" + (shell.RetiredReason ?? "<none>");
                RecordShellLifecycle(NativeShellStage.DeliverRefused, shell.ControlIdentity, "retired",
                    "ownership=" + ownership + ";retiredBecause=" + (shell.RetiredReason ?? "<none>"));
                return null;
            }
            if (shell.Consumed)
            {
                refusal = "This exact mounted transition has already been delivered.";
                LastRelationshipShellRefusal = refusal;
                RetireShell(shell, "exactly-once");
                RecordShellLifecycle(NativeShellStage.DeliverRefused, shell.ControlIdentity, "exactly-once",
                    "ownership=" + ownership);
                return null;
            }
            if (shell.Kind != kind || !string.Equals(shell.CasterId, caster.UniqueId, StringComparison.Ordinal))
            {
                refusal = "This native Move command belongs to a different mounted control.";
                LastRelationshipShellRefusal = refusal;
                RetireShell(shell, "kind-or-caster");
                RecordShellLifecycle(NativeShellStage.DeliverRefused, shell.ControlIdentity, "kind-or-caster",
                    "ownership=" + ownership + ";shellKind=" + shell.Kind + ";deliverKind=" + kind);
                return null;
            }
            if (kind == NativeMountedControlKind.MountCompanion &&
                !string.Equals(shell.TargetId, target?.UniqueId, StringComparison.Ordinal))
            {
                refusal = "The mounted transition target changed after its native command was created.";
                LastRelationshipShellRefusal = refusal;
                RetireShell(shell, "target-changed");
                RecordShellLifecycle(NativeShellStage.DeliverRefused, shell.ControlIdentity, "target-changed",
                    "ownership=" + ownership);
                return null;
            }
            if (kind == NativeMountedControlKind.Dismount)
            {
                // A Dismount targets the rider itself. Both the target recorded at
                // the command's own Init boundary and the target being delivered now
                // must still be that exact caster, and that caster must still be the
                // exact rider of the live relationship. The decision itself lives in
                // DismountTargetIdentityPolicy so each rejected condition — missing,
                // foreign, changed, changed-rider and stale-generation — is testable.
                var liveRider = shell.PairRequest?.Owner?.Rider;
                refusal = DismountTargetIdentityPolicy.Refuse(
                    target != null,
                    target != null && ReferenceEquals(target, caster),
                    shell.TargetId,
                    caster.UniqueId,
                    liveRider != null,
                    liveRider != null && ReferenceEquals(liveRider, caster),
                    shell.GenerationAtInit,
                    relationship.MountedPairGeneration);
                if (refusal != null)
                {
                    LastRelationshipShellRefusal = refusal;
                    RetireShell(shell, "dismount-target-identity");
                    RecordShellLifecycle(NativeShellStage.DeliverRefused, shell.ControlIdentity,
                        "dismount-target-identity", "ownership=" + ownership);
                    return null;
                }
            }
            // Diagnostics-only one-shot seam (CM02-generation-change): null in production; an armed hook may only
            // advance the relationship generation through its guarded diagnostic invalidation, so the stale-shell
            // refusal below is the only thing it can reach.
            var diagnosticInvalidation = MountedRelationshipDeliveryFault.FireBeforeShellGenerationCheck();
            if (diagnosticInvalidation != null)
            {
                RecordShellLifecycle(NativeShellStage.Registered, shell.ControlIdentity, "diagnostic-generation-invalidation",
                    diagnosticInvalidation);
            }
            GameMountedRelationshipService boundOwner;
            if (shell.GenerationAtInit != relationship.MountedPairGeneration ||
                !relationship.ResolveNativeRequest(shell.PairRequest, out boundOwner) ||
                !ReferenceEquals(shell.PairRequest.Rider, caster) ||
                kind == NativeMountedControlKind.MountCompanion && !ReferenceEquals(shell.PairRequest.Mount, target))
            {
                refusal = "The mounted relationship changed after this transition was requested.";
                LastRelationshipShellRefusal = refusal;
                RetireShell(shell, "generation");
                RecordShellLifecycle(NativeShellStage.DeliverRefused, shell.ControlIdentity, "generation",
                    "shellGeneration=" + shell.GenerationAtInit + ";current=" + relationship.MountedPairGeneration);
                return null;
            }
            RecordShellLifecycle(NativeShellStage.DeliverResolved, shell.ControlIdentity, "resolved",
                "ownership=" + ownership + ";processBound=" + shell.ProcessBound +
                ";kind=" + shell.Kind + ";generation=" + shell.GenerationAtInit);
            return shell;
        }

        private static FieldInfo ResolveMovementAgentField(string name, Type type)
        {
            var field = typeof(UnitMovementAgent).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (field == null || field.FieldType != type) throw new InvalidOperationException("Exact native movement field is unavailable: " + name);
            return field;
        }

        private static MethodInfo ResolveMountApproachRadiusSetter()
        {
            var setter = typeof(UnitCommand).GetProperty("ApproachRadius")?.GetSetMethod(true);
            if (setter == null || setter.MetadataToken != 0x06002767 || setter.IsStatic ||
                setter.ReturnType != typeof(void) || setter.GetParameters().Length != 1 ||
                setter.GetParameters()[0].ParameterType != typeof(float))
            {
                throw new InvalidOperationException("Exact native Mount approach setter is unavailable.");
            }
            return setter;
        }

        internal bool PrepareNativePrimaryIntentShell(UnitUseAbility command)
        {
            var blueprint = command?.Spell?.Blueprint;
            var kind = ResolveKind(blueprint);
            var relationship = ResolveControlBoundary(command?.Executor, false);
            if (relationship == null || !CaptureNativeIntent(command, kind, relationship)) return false;
            var rider = relationship.Rider;
            var exactManagedAbility = ReferenceEquals(blueprint, riderPrimaryAbility) ||
                ReferenceEquals(blueprint, mountPrimaryAbility);
            var casterIsExactActor = command?.Executor != null && command.Spell?.Caster?.Unit == command.Executor &&
                NativeMountedControlPolicy.IsExpectedPrimaryCaster(kind, CombatController.IsInTurnBasedCombat(),
                    settings.UsePairedTurnControls, command.Executor == rider, command.Executor == relationship.Mount);
            if (!NativeMountedControlPolicy.ShouldPreparePrimaryIntentShell(
                    kind,
                    !disposed && enabled && registered && !serializationSuspended,
                    relationship.State == RelationshipState.Mounted,
                    exactManagedAbility,
                    casterIsExactActor))
            {
                return false;
            }

            var needLineOfSightBefore = command.NeedLoS;
            var ignoreCooldownBefore = command.IsIgnoreCooldown;
            command.NeedLoS = false;
            command.IgnoreCooldown();
            NativePrimaryShellPrepareCount++;
            LastNativePrimaryShellObservation = "kind=" + kind +
                ";commandOwner=" + command.Executor.UniqueId +
                ";target=" + (command.Target?.Unit?.UniqueId ?? "<none>") +
                ";needLoSBefore=" + needLineOfSightBefore +
                ";needLoSAfter=" + command.NeedLoS +
                ";ignoreCooldownBefore=" + ignoreCooldownBefore +
                ";ignoreCooldownAfter=" + command.IsIgnoreCooldown +
                ";approachRadius=" + command.ApproachRadius.ToString("R", CultureInfo.InvariantCulture);
            logger.Info("Prepared exact mounted primary native intent shell: " +
                LastNativePrimaryShellObservation + ".");
            return true;
        }

        internal void SetEnabled(bool value)
        {
            ThrowIfDisposed();
            enabled = value;
            if (enabled)
            {
                EnsureSubscribed();
                toolbar.Enable();
                Update();
            }
            else
            {
                // The roster view is released whatever part of the teardown fails.
                try
                {
                    ClearTargetingPresentation("disabled");
                    CancelPendingNativeControls(CleanupTrigger.ModDisabled);
                    // Disable is cleanup, not a temporary absence: every KMC binding, auto-use selection and fact leaves the
                    // units the sweep covers and nothing is remembered (MountedToolbarLifecycle.Disable).
                    toolbar.Disable();
                }
                finally { toolbarRoster.Release(); }
                ClearSerializationHotbarLeases(false);
                EnsureUnsubscribed();
            }
        }


        internal void Update()
        {
            ObservePendingRiderPrimaryOutcome();
            // Before any early return: an aborted native slot operation is settled and the toolbar records follow the
            // current player world (released on replacement or disposal).
            toolbar.Housekeeping();
            if (disposed || !enabled || serializationSuspended || areaSuspended)
            {
                return;
            }

            if (!registered)
            {
                TryRegister();
            }
            if (!registered)
            {
                return;
            }

            // A locale change replaces the native pack; the owned keys are registered again on the new one.
            if (!ReferenceEquals(LocalizationManager.CurrentPack, localizedPack) && !EnsureLocalization())
            {
                return;
            }

            toolbar.Reconcile();
        }

        internal NativeMountedControlAvailability Evaluate(
            NativeMountedControlKind kind,
            UnitEntityData caster)
        {
            if (disposed || !enabled || !registered || serializationSuspended || areaSuspended)
            {
                return new NativeMountedControlAvailability(false, false, "Mounted control services are not active.");
            }
            if (!RetiredPrimaryHelpersSelected && NativeMountedControlPolicy.IsRetiredPrimaryHelper(kind))
            {
                return new NativeMountedControlAvailability(false, false, "Attack with ordinary controls.");
            }
            if (kind == NativeMountedControlKind.MountState)
            {
                // The public control never vanishes; its availability and reason are the current shell's.
                var shell = Evaluate(ResolveMountStateIntent(caster), caster);
                return new NativeMountedControlAvailability(true, shell.IsEnabled, shell.IsTransitionReady, shell.Reason);
            }

            var relationship = ResolveControlBoundary(caster, kind == NativeMountedControlKind.MountCompanion);
            if (relationship == null) return new NativeMountedControlAvailability(false, false, "No exact mounted control owner is available.");
            var playerAction = relationship.PlayerActions;
            var combat = relationship.CombatOwner;
            // The escape hatch precedes the feature gate, through the same typed policy
            // that leasing uses. Without this a mounted rider keeps a VISIBLE but
            // DISABLED Dismount the moment the movement feature is switched off, which
            // strands the pair just as surely as removing the fact would.
            var escapeApplies = caster != null && NativeMountedControlPolicy.IsDismountEscape(
                kind,
                relationship.State == RelationshipState.Mounted,
                relationship.State == RelationshipState.Faulted,
                caster == relationship.Rider);

            if (!escapeApplies && !settings.EnableUnsafeMovementExperiment)
            {
                return new NativeMountedControlAvailability(
                    true,
                    false,
                    "Mounted controls are not available.");
            }

            if (caster == null || caster.Descriptor == null || !caster.IsInGame)
            {
                return new NativeMountedControlAvailability(false, false, "The ability owner is not active in the current area.");
            }

            switch (kind)
            {
                case NativeMountedControlKind.MountCompanion:
                {
                    var availability = playerAction.GetNativeMountAvailability(caster);
                    return RefuseRepeatedRelationshipRequest(
                        NativeMountedControlKind.MountCompanion,
                        caster,
                        availability,
                        "Mount Companion");
                }
                case NativeMountedControlKind.Dismount:
                {
                    var availability = playerAction.GetNativeDismountAvailability(caster);
                    return RefuseRepeatedRelationshipRequest(
                        NativeMountedControlKind.Dismount,
                        caster,
                        availability,
                        "Dismount");
                }
                case NativeMountedControlKind.RiderPrimary:
                    return combat.GetNativeAbilityAvailability(combat.ResolveRiderPrimaryAction(), caster);
                case NativeMountedControlKind.MountPrimary:
                    return combat.GetNativeAbilityAvailability(MountedCombatActionKind.MountPrimaryNatural, caster);
                case NativeMountedControlKind.MountedCharge:
                    return combat.EvaluateMountedCharge(caster);
                default:
                    return new NativeMountedControlAvailability(false, false, "Unknown mounted control.");
            }
        }

        private NativeMountedControlAvailability RefuseRepeatedRelationshipRequest(
            NativeMountedControlKind kind,
            UnitEntityData caster,
            NativeMountedControlAvailability availability,
            string controlName)
        {
            if (!availability.IsEnabled)
            {
                return availability;
            }

            var moveSlot = caster?.Commands?.GetCommand(UnitCommand.CommandType.Move);
            if (!NativeMountedControlPolicy.IsRepeatedRelationshipRequest(
                    kind,
                    targetSelectionMode,
                    OwnsUnsettledRelationshipShell(moveSlot)))
            {
                return availability;
            }

            return new NativeMountedControlAvailability(
                true,
                false,
                false,
                controlName + " already has a pending native relationship command.");
        }
        internal bool CanTarget(
            NativeMountedControlKind kind,
            UnitEntityData caster,
            UnitEntityData target)
        {
            if (!Evaluate(kind, caster).IsEnabled)
            {
                return false;
            }
            var relationship = ResolveControlBoundary(caster, kind == NativeMountedControlKind.MountCompanion);
            if (relationship == null) return false;
            var playerAction = relationship.PlayerActions;
            var combat = relationship.CombatOwner;
            switch (kind)
            {
                case NativeMountedControlKind.MountCompanion:
                    return playerAction.CanNativeMountTarget(caster, target);
                case NativeMountedControlKind.Dismount:
                    return target == caster;
                case NativeMountedControlKind.RiderPrimary:
                    return combat.CanNativeAbilityTarget(combat.ResolveRiderPrimaryAction(), caster, target);
                case NativeMountedControlKind.MountPrimary:
                    return combat.CanNativeAbilityTarget(MountedCombatActionKind.MountPrimaryNatural, caster, target);
                case NativeMountedControlKind.MountedCharge:
                    return combat.CanMountedChargeTarget(caster, target);
                default:
                    return false;
            }
        }

        internal bool TryDispatch(
            NativeMountedControlKind kind,
            UnitEntityData caster,
            UnitEntityData target) => TryDispatch(kind, caster, target, null);

        internal bool TryDispatch(
            NativeMountedControlKind kind,
            UnitEntityData caster,
            UnitEntityData target,
            AbilityExecutionContext context)
        {
            var activation = EnsureActivation(kind, caster);
            RecordActivation(
                activation,
                NativeMountedAbilityActivationPhase.DispatchStarted,
                caster,
                target,
                null,
                "dispatch-started");
            bool accepted;
            string shellRefusal = null;
            NativeRelationshipShell deliveringShell = null;
            if (kind == NativeMountedControlKind.MountCompanion || kind == NativeMountedControlKind.Dismount)
            {
                deliveringShell = ResolveDeliveringShell(kind, caster, target, context, out shellRefusal);
            }
            // Ownership, kind, caster, target and generation are validated by now, so THIS
            // shell has made its one delivery attempt whatever happens next. The terminal
            // state is set in a finally, so a business refusal or an exception cannot
            // leave a reusable shell behind. Native cost already committed by the command
            // stands; nothing is refunded here.
            NativeIntentShell intent = null;
            var relationship = deliveringShell?.PairRequest.Boundary;
            if (kind != NativeMountedControlKind.MountCompanion && kind != NativeMountedControlKind.Dismount)
            {
                intent = ResolveNativeIntent(kind, caster, target, context);
                relationship = intent?.Request.Boundary;
            }
            var playerAction = relationship?.PlayerActions;
            var combat = relationship?.CombatOwner;
            var deliveryOutcome = "not-attempted";
            try
            {
                switch (kind)
                {
                    case NativeMountedControlKind.MountCompanion:
                        accepted = deliveringShell != null &&
                            playerAction.TryExecuteNativeMount(caster, target, deliveringShell.ControlIdentity);
                        deliveryOutcome = accepted ? "consumed-success" : "consumed-refused";
                        break;
                    case NativeMountedControlKind.Dismount:
                        accepted = deliveringShell != null &&
                            playerAction.TryExecuteNativeDismount(caster, deliveringShell.ControlIdentity);
                        deliveryOutcome = accepted ? "consumed-success" : "consumed-refused";
                        break;
                    case NativeMountedControlKind.RiderPrimary:
                        accepted = combat != null && combat.TryExecuteNativeAbility(
                            combat.ResolveRiderPrimaryAction(), caster, target) ==
                            MountedCombatClickResult.HandledAccepted;
                        break;
                    case NativeMountedControlKind.MountPrimary:
                        accepted = combat != null && combat.TryExecuteNativeAbility(
                            MountedCombatActionKind.MountPrimaryNatural, caster, target) ==
                            MountedCombatClickResult.HandledAccepted;
                        break;
                    case NativeMountedControlKind.MountedCharge:
                        accepted = combat != null && combat.TryExecuteMountedCharge(caster, target, context) ==
                            MountedCombatClickResult.HandledAccepted;
                        break;
                    default:
                        accepted = false;
                        break;
                }
            }
            catch (Exception exception)
            {
                deliveryOutcome = "consumed-exception:" + exception.GetType().FullName;
                RecordActivation(
                    activation,
                    NativeMountedAbilityActivationPhase.DispatchCompleted,
                    caster,
                    target,
                    false,
                    "exception:" + exception.GetType().FullName);
                pendingActivation = null;
                throw;
            }
            finally
            {
                if (intent != null) intent.Consumed = true;
                // One terminal delivery attempt per resolved shell, on every path out of
                // the business dispatch: success, refusal, or exception.
                if (deliveringShell != null && !deliveringShell.Consumed)
                {
                    deliveringShell.Consumed = true;
                    if (!deliveryOutcome.StartsWith("consumed-success", StringComparison.Ordinal))
                    {
                        RetireShell(deliveringShell, deliveryOutcome);
                    }
                    RecordShellLifecycle(NativeShellStage.DeliverConsumed, deliveringShell.ControlIdentity,
                        deliveryOutcome, "kind=" + deliveringShell.Kind + ";retired=" + deliveringShell.Retired);
                }
            }

            if (accepted)
            {
                DispatchAcceptedCount++;
            }
            else
            {
                RejectDispatch(kind, caster, target, shellRefusal, playerAction, combat);
            }
            logger.Info("Native mounted ability dispatch: kind=" + kind +
                "; casterId=" + (caster?.UniqueId ?? "<none>") +
                "; targetId=" + (target?.UniqueId ?? "<none>") +
                "; accepted=" + accepted + ".");
            RecordActivation(
                activation,
                NativeMountedAbilityActivationPhase.DispatchCompleted,
                caster,
                target,
                accepted,
                accepted ? "accepted" : "rejected");
            if (kind == NativeMountedControlKind.RiderPrimary && accepted &&
                relationship?.State == RelationshipState.Mounted)
            {
                if (!awaitingActivations.Contains(activation)) awaitingActivations.Add(activation);
                activation.AwaitingCommandTerminal = true;
                activation.ActiveCommandObserved = combat.HasActiveCommand;
                activation.TerminalDeadline = Time.realtimeSinceStartup + 90.0f;
            }
            else
            {
                pendingActivation = null;
            }
            return accepted;
        }

        private void RejectDispatch(NativeMountedControlKind kind, UnitEntityData caster, UnitEntityData target, string shellRefusal,
            MountedPlayerActionController playerAction, MountedCombatController combat)
        {
            DispatchRejectedCount++;
            var refusal = shellRefusal;
            if (string.IsNullOrWhiteSpace(refusal))
            {
                refusal = kind == NativeMountedControlKind.MountCompanion || kind == NativeMountedControlKind.Dismount
                    ? playerAction?.LastFeedback : combat?.LastFeedback;
            }
            if (string.IsNullOrWhiteSpace(refusal)) refusal = DescribeRefusal(kind, caster, target);
            LastDispatchRefusal = new DispatchRefusal { Kind = kind, CasterId = caster?.UniqueId, TargetId = target?.UniqueId, Reason = refusal };
            if (kind != NativeMountedControlKind.MountedCharge || combat?.LastMountedChargeRefusalShown != true)
                RaiseWarning(MountedChargeSafetyPolicy.PresentPublicReason(refusal));
            logger.Info("Native mounted dispatch refusal: " + refusal);
        }

        internal IEnumerator<object> WrapSaveRoutine(IEnumerator<object> inner)
        {
            var ownsScope = false;
            return new ScopedEnumerator<object>(inner,
                () =>
                {
                    if (disposed || serializationSuspended)
                        throw new InvalidOperationException("Mounted control save scope is unavailable.");
                    // Set before acquisition so a partial hotbar/fact failure rolls back.
                    ownsScope = true;
                    if (!BeginSaveSerializationScope())
                        throw new InvalidOperationException("Mounted control save scope could not start.");
                },
                () => { if (ownsScope) EndSaveSerializationScope(); });
        }
        // Diagnostics only, read-only: per candidate unit (the population CaptureSnapshot counts), every managed control ability
        // the lease policy wants or the unit holds, with the policy's own decision and the unit's fact count, and its managed
        // hotbar slots. Lets a reader check each owner's facts against the production policy instead of an aggregate bound.
        internal IList<UnitEntityData> CandidateUnits() => CollectCandidateUnits();

        internal List<NativeMountedControlOwnerObservation> CaptureOwnerObservations()
        {
            var rows = new List<NativeMountedControlOwnerObservation>();
            foreach (var unit in CollectCandidateUnits())
            {
                var row = new NativeMountedControlOwnerObservation { UnitId = unit?.UniqueId, HotbarSlots = CountManagedHotbarSlots(unit) };
                foreach (var blueprint in EnumerateBlueprints())
                {
                    var kind = ResolveKind(blueprint);
                    var desired = ShouldLease(unit, kind);
                    var count = CountFacts(unit, blueprint);
                    if (desired || count != 0)
                        row.Facts.Add(new NativeMountedControlFactObservation { AbilityGuid = blueprint.AssetGuid, Ability = blueprint.name, Kind = kind.ToString(), Desired = desired, Count = count });
                }
                rows.Add(row);
            }
            return rows;
        }

        internal NativeMountedControlSnapshot CaptureSnapshot()
        {
            var units = CollectCandidateUnits();
            var exactCount = 0;
            var duplicateCount = 0;
            var slotCount = 0;
            foreach (var unit in units)
            {
                foreach (var blueprint in EnumerateBlueprints())
                {
                    var count = CountFacts(unit, blueprint);
                    exactCount += count;
                    duplicateCount += Math.Max(0, count - 1);
                }
                slotCount += CountManagedHotbarSlots(unit);
            }

            var activations = activationLedger.Snapshot();
            return new NativeMountedControlSnapshot
            {
                Registered = registered,
                Enabled = enabled,
                SerializationSuspended = serializationSuspended,
                ExactFactCount = exactCount,
                DuplicateFactCount = duplicateCount,
                ManagedHotbarSlotCount = slotCount,
                TargetSelectionStartCount = TargetSelectionStartCount,
                TargetSelectionEndCount = TargetSelectionEndCount,
                NativeCastRequestCount = NativeCastRequestCount,
                NativeRefusalCount = NativeRefusalCount,
                DispatchAcceptedCount = DispatchAcceptedCount,
                DispatchRejectedCount = DispatchRejectedCount,
                NativePrimaryShellPrepareCount = NativePrimaryShellPrepareCount,
                LastNativePrimaryShellObservation = LastNativePrimaryShellObservation,
                ActivationRecordCount = activations.Count,
                RiderPrimaryRelationshipEndCount = activations.Count(record =>
                    record.Kind == NativeMountedControlKind.RiderPrimary && record.RelationshipEnded)
            };
        }

        internal IReadOnlyList<NativeMountedAbilityActivationRecord> SnapshotAbilityActivations()
        {
            return activationLedger.Snapshot();
        }

        internal IReadOnlyList<NativeLifecycleDeliveryRecord> SnapshotLifecycleDeliveries()
        {
            return lifecycleLedger.Snapshot();
        }

        public void HandleAbilityTargetSelectionStart(AbilityData ability)
        {
            NoteTargetSelectionOperation("target-selection-start");
            var kind = ResolveKind(ability?.Blueprint);
            if (kind == NativeMountedControlKind.None)
            {
                return;
            }
            TargetSelectionStartCount++;
            targetSelectionMode = true;
            pendingActivation = StartActivation(kind, ability?.Caster?.Unit);
            RecordActivation(
                pendingActivation,
                NativeMountedAbilityActivationPhase.TargetSelectionStarted,
                ability?.Caster?.Unit,
                null,
                null,
                "target-selection-started");
            logger.Info("Native mounted target selection started: kind=" + kind +
                "; casterId=" + (ability?.Caster?.Unit?.UniqueId ?? "<none>") +
                "; frame=" + Time.frameCount + ".");
        }

        public void HandleAbilityTargetSelectionEnd(AbilityData ability)
        {
            NoteTargetSelectionOperation("target-selection-end");
            var kind = ResolveKind(ability?.Blueprint);
            if (kind == NativeMountedControlKind.None)
            {
                return;
            }
            TargetSelectionEndCount++;
            var activation = EnsureActivation(kind, ability?.Caster?.Unit);
            RecordActivation(
                activation,
                NativeMountedAbilityActivationPhase.TargetSelectionEnded,
                ability?.Caster?.Unit,
                null,
                null,
                activation.CastRequested ? "selection-ended-after-cast" : "target-selection-cancelled");
            targetSelectionMode = false;
            if (!activation.CastRequested)
            {
                pendingActivation = null;
            }
            logger.Info("Native mounted target selection ended: kind=" + kind +
                "; frame=" + Time.frameCount + ".");
        }

        public void OnCastRequested(AbilityData ability, TargetWrapper target)
        {
            // Any ordinary cast is a deliberate new order for the caster's pair, not only a KMC control.
            VisitInputOwners(owner => owner.ObservePlayerOrderFor(ability?.Caster?.Unit));
            var kind = ResolveKind(ability?.Blueprint);
            if (kind == NativeMountedControlKind.None)
            {
                return;
            }
            NativeCastRequestCount++;
            var activation = EnsureActivation(kind, ability?.Caster?.Unit);
            activation.CastRequested = true;
            RecordActivation(
                activation,
                NativeMountedAbilityActivationPhase.CastRequested,
                ability?.Caster?.Unit,
                target?.Unit,
                null,
                "native-cast-requested");
            logger.Info("Native mounted cast requested: kind=" + kind +
                "; casterId=" + (ability?.Caster?.Unit?.UniqueId ?? "<none>") +
                "; targetId=" + (target?.Unit?.UniqueId ?? "<none>") +
                "; frame=" + Time.frameCount + ".");
        }

        public void OnAbilityCastRefused(AbilityData ability, TargetWrapper target)
        {
            var kind = ResolveKind(ability?.Blueprint);
            if (kind == NativeMountedControlKind.None)
            {
                return;
            }
            NativeRefusalCount++;
            var activation = EnsureActivation(kind, ability?.Caster?.Unit);
            var reason = DescribeRefusal(kind, ability?.Caster?.Unit, target?.Unit);
            RecordActivation(
                activation,
                NativeMountedAbilityActivationPhase.CastRefused,
                ability?.Caster?.Unit,
                target?.Unit,
                false,
                reason);
            pendingActivation = null;
            RaiseWarning(reason);
            if (kind == NativeMountedControlKind.MountedCharge)
                ResolveControlBoundary(ability?.Caster?.Unit, false)?.CombatOwner?.LogRejectedChargeTarget(ability?.Caster?.Unit, target?.Unit, reason);
            logger.Info("Native mounted target rejected: kind=" + kind +
                "; casterId=" + (ability?.Caster?.Unit?.UniqueId ?? "<none>") +
                "; targetId=" + (target?.Unit?.UniqueId ?? "<none>") +
                "; reason=" + reason + ".");
        }

        public void OnMoveRequested(Vector3 target)
        {
            // Native ground input raises this event after publishing its new move.
            // Pre-admission already cancels the replaced pair action; only a live
            // stock targeting intent authorizes additional post-input cleanup.
            VisitInputOwners(owner =>
            {
                // The order supersedes Stop whatever becomes of the move; only its own completion can hold the pair.
                owner.ObserveSelectedPlayerOrder();
                if (owner.HasStockAttackIntent)
                    owner.CancelSelectedInput("native move request replaced stock attack intent");
            });
        }

        public void OnItemUseRequested(Kingmaker.Items.ItemEntity item, TargetWrapper target)
        {
            VisitInputOwners(owner =>
            {
                owner.ObserveSelectedPlayerOrder();
                if (owner.HasStockAttackIntent)
                    owner.CancelSelectedInput("native item-use request replaced stock attack intent");
            });
        }

        public void OnAttackRequested(UnitEntityData unit, Kingmaker.View.UnitEntityView target)
        {
            ResolveControlBoundary(unit, false)?.CombatOwner.ObserveStockAttackRequested(unit, target?.EntityData);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            try
            {
                ClearTargetingPresentation("disposed");
                CancelPendingNativeControls(CleanupTrigger.ModDisabled);
                toolbar.Disable();
            }
            finally { toolbarRoster.Release(); }
            ClearSerializationHotbarLeases(false);
            EnsureUnsubscribed();
            RemoveRegisteredBlueprints();
            RemoveLocalization();
            if (ReferenceEquals(NativeMountedAbilityBridge.Service, this))
            {
                NativeMountedAbilityBridge.Service = null;
            }
            disposed = true;
        }

        private void TryRegister()
        {
            var library = ResourcesLibrary.LibraryObject;
            if (library == null || library.BlueprintsByAssetId == null || library.BlueprintsByAssetId.Count == 0 ||
                horseCompanion.HorseFeature == null || !EnsureLocalization())
            {
                return;
            }

            blueprintList = library.GetAllBlueprints();
            if (blueprintList == null)
            {
                throw new InvalidOperationException("The initialized blueprint library has no canonical list.");
            }

            foreach (var guid in new[]
            {
                MountAbilityGuid,
                DismountAbilityGuid,
                RiderPrimaryAbilityGuid,
                MountPrimaryAbilityGuid,
                MountedChargeAbilityGuid,
                MountStateAbilityGuid
            })
            {
                AssertGuidAbsent(library, guid);
            }

            var horseIcon = horseCompanion.HorseFeature.Icon;
            var saddleIcon = horseCompanion.MountSaddleIcon;
            if (horseIcon == null)
            {
                throw new InvalidOperationException("The exact Horse feature has no icon for native controls.");
            }
            if (saddleIcon == null || horseCompanion.DismountSaddleIcon == null)
            {
                throw new InvalidOperationException("The original KMC saddle icon is unavailable for Mount/Dismount controls.");
            }
            if (horseCompanion.MountStateIcon == null)
            {
                throw new InvalidOperationException("The original KMC mount-state icon is unavailable for the Mount / Dismount control.");
            }

            mountAbility = CreateAbility(
                "KMC_MountCompanionAbility",
                MountAbilityGuid,
                "KMC.Native.Mount.Name",
                "KMC.Native.Mount.Description",
                NativeMountedControlKind.MountCompanion,
                AbilityRange.Unlimited,
                false,
                true,
                false,
                UnitCommand.CommandType.Move,
                saddleIcon);
            dismountAbility = CreateAbility(
                "KMC_DismountAbility",
                DismountAbilityGuid,
                "KMC.Native.Dismount.Name",
                "KMC.Native.Dismount.Description",
                NativeMountedControlKind.Dismount,
                AbilityRange.Personal,
                false,
                false,
                true,
                UnitCommand.CommandType.Move,
                horseCompanion.DismountSaddleIcon);
            riderPrimaryAbility = CreateAbility(
                "KMC_RiderPrimaryAbility",
                RiderPrimaryAbilityGuid,
                "KMC.Native.RiderPrimary.Name",
                "KMC.Native.RiderPrimary.Description",
                NativeMountedControlKind.RiderPrimary,
                AbilityRange.Unlimited,
                true,
                false,
                false,
                UnitCommand.CommandType.Free,
                horseIcon);
            mountPrimaryAbility = CreateAbility(
                "KMC_MountPrimaryAbility",
                MountPrimaryAbilityGuid,
                "KMC.Native.MountPrimary.Name",
                "KMC.Native.MountPrimary.Description",
                NativeMountedControlKind.MountPrimary,
                AbilityRange.Unlimited,
                true,
                false,
                false,
                UnitCommand.CommandType.Free,
                horseIcon);

            // The player reads this as the ordinary Charge, so it wears the ordinary Charge's own icon wherever it is shown.
            library.BlueprintsByAssetId.TryGetValue(MountedChargeSafetyPolicy.ChargeBlueprintId, out var stockCharge);
            var chargeIcon = (stockCharge as BlueprintAbility)?.Icon;
            mountedChargeAbility = CreateMountedChargeAbility(chargeIcon == null ? horseIcon : chargeIcon);
            // F2: one public control. It never executes itself: a click runs the current Mount or Dismount shell.
            mountStateAbility = CreateAbility(
                "KMC_MountStateAbility",
                MountStateAbilityGuid,
                "KMC.Native.MountState.Name",
                "KMC.Native.MountState.Description",
                NativeMountedControlKind.MountState,
                AbilityRange.Personal,
                false,
                false,
                true,
                UnitCommand.CommandType.Move,
                horseCompanion.MountStateIcon);
            // The delivery shells stay registered, leased and resolvable for saves, but leave the ability drawer: the
            // player sees Mount / Dismount and the ordinary Charge (Ability.Hidden reads Blueprint.Hidden).
            mountAbility.Hidden = true;
            dismountAbility.Hidden = true;
            mountedChargeAbility.Hidden = true;
            foreach (var ability in EnumerateBlueprints())
            {
                library.BlueprintsByAssetId.Add(ability.AssetGuid, ability);
                blueprintList.Add(ability);
            }
            registered = true;
            logger.Info("Registered six original KMC native mounted-control abilities with action-bar autofill disabled; Mount / Dismount is the public control and Mount, Dismount and the Mounted Charge shell are hidden delivery identities.");
        }

        internal bool WaitForOpeningCharge(UnitEntityData caster, UnitEntityData target, AbilityExecutionContext context)
        {
            var intent = ResolveNativeIntent(NativeMountedControlKind.MountedCharge, caster, target, context);
            return intent?.Request.Boundary.CombatOwner?.WaitForOpeningCharge(caster, target, context) == true;
        }

        internal bool HoldsOpeningShell => relationship.World?.HoldsOpeningShell ?? relationship.CombatOwner?.HoldsOpeningShell == true;

        internal float GetMountedChargeMinimumRange(UnitEntityData caster)
        {
            if (disposed || !enabled || !registered)
            {
                return 0f;
            }

            return ResolveControlBoundary(caster, false)?.CombatOwner.GetMountedChargeMinimumRange(caster) ?? 0f;
        }

        // The fifth original KMC ability: the rider's native full-round Standard charge shell. It differs from
        // the four controls in exactly the ways the stock charge differs from an ordinary ability: a Standard
        // full-round action, an enemy target, equipped weapons required, and a component that also provides the
        // stock minimum charge range. The range is the stock charge's, which is what draws its circle; MountedChargeAim reads
        // it from the mount and keeps the native shell from ever asking the rider to approach. The authoritative gate
        // is the component's CanTarget, read from the mount.
        private BlueprintAbility CreateMountedChargeAbility(Sprite icon)
        {
            var ability = CreateOwned<BlueprintAbility>("KMC_MountedChargeAbility");
            ability.AssetGuid = MountedChargeAbilityGuid;
            ability.Type = AbilityType.Extraordinary;
            ability.Range = AbilityRange.DoubleMove;
            ability.CanTargetPoint = false;
            ability.CanTargetEnemies = true;
            ability.CanTargetFriends = false;
            ability.CanTargetSelf = false;
            ability.SpellResistance = false;
            ability.LocalizedDuration = NewLocalizedString("KMC.Native.Empty");
            ability.LocalizedSavingThrow = NewLocalizedString("KMC.Native.Empty");
            ability.ActionBarAutoFillIgnored = true;
            ability.Hidden = false;
            ability.NeedEquipWeapons = true;
            ability.ActionType = UnitCommand.CommandType.Standard;
            ability.SetIsFullRoundAction(true);
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
            ability.HasFastAnimation = true;
            ability.DisableLog = false;
            ability.ResourceAssetIds = new string[0];
            DisplayNameField.SetValue(ability, NewLocalizedString("KMC.Native.MountedCharge.Name"));
            DescriptionField.SetValue(ability, NewLocalizedString("KMC.Native.MountedCharge.Description"));
            IconField.SetValue(ability, icon);
            var logic = CreateOwned<MountedChargeAbilityLogic>("KMC_MountedChargeAbility_Logic");
            ability.ComponentsArray = new BlueprintComponent[] { logic };
            return ability;
        }

        private BlueprintAbility CreateAbility(
            string objectName,
            string guid,
            string nameKey,
            string descriptionKey,
            NativeMountedControlKind kind,
            AbilityRange range,
            bool targetEnemies,
            bool targetFriends,
            bool targetSelf,
            UnitCommand.CommandType actionType,
            Sprite icon)
        {
            var ability = CreateOwned<BlueprintAbility>(objectName);
            ability.AssetGuid = guid;
            ability.Type = AbilityType.Extraordinary;
            ability.Range = range;
            ability.CanTargetPoint = false;
            ability.CanTargetEnemies = targetEnemies;
            ability.CanTargetFriends = targetFriends;
            ability.CanTargetSelf = targetSelf;
            ability.SpellResistance = false;
            ability.LocalizedDuration = NewLocalizedString("KMC.Native.Empty");
            ability.LocalizedSavingThrow = NewLocalizedString("KMC.Native.Empty");
            ability.ActionBarAutoFillIgnored = true;
            ability.Hidden = false;
            ability.NeedEquipWeapons = false;
            ability.ActionType = actionType;
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
            ability.HasFastAnimation = true;
            ability.DisableLog = false;
            ability.ResourceAssetIds = new string[0];
            DisplayNameField.SetValue(ability, NewLocalizedString(nameKey));
            DescriptionField.SetValue(ability, NewLocalizedString(descriptionKey));
            IconField.SetValue(ability, icon);
            var logic = CreateOwned<NativeMountedAbilityLogic>(objectName + "_Logic");
            logic.Kind = kind;
            ability.ComponentsArray = new BlueprintComponent[] { logic };
            return ability;
        }

        internal bool IsPlayerOnlyRelationshipControl(AbilityData ability)
        {
            return ability?.Blueprint != null &&
                (ReferenceEquals(ability.Blueprint, mountAbility) || ReferenceEquals(ability.Blueprint, dismountAbility) ||
                 ReferenceEquals(ability.Blueprint, mountStateAbility));
        }

        private NativeMountedControlKind ResolveMountStateIntent(UnitEntityData unit)
        {
            var owner = ResolveControlBoundary(unit, false);
            return NativeMountedControlPolicy.ResolveMountStateIntent(
                owner?.State == RelationshipState.Mounted,
                owner?.State == RelationshipState.Faulted,
                owner != null && unit != null && unit == owner.Rider);
        }

        // The AbilityData the public slot runs right now: the current Mount or Dismount shell for the public control, or
        // the mounted rider's Charge shell for the ordinary Charge. Null keeps the slot's own AbilityData.
        internal AbilityData ResolvePublicSlotDelivery(MechanicActionBarSlotAbility slot, bool mountedCharge)
        {
            var unit = slot?.Unit;
            var blueprint = slot?.Ability?.Blueprint;
            if (blueprint == null || unit?.Descriptor?.Abilities == null || disposed || !enabled || !registered ||
                serializationSuspended || areaSuspended) return null;
            BlueprintAbility shell = null;
            if (ReferenceEquals(blueprint, mountStateAbility))
                shell = ResolveMountStateIntent(unit) == NativeMountedControlKind.Dismount ? dismountAbility : mountAbility;
            else if (mountedCharge)
                shell = mountedChargeAbility;
            var fact = shell == null ? null : unit.Descriptor.Abilities.GetAbility(shell);
            return fact != null && fact.Active ? fact.Data : null;
        }

        // The public control is never a command of its own; any route that tries to cast it directly is refused before
        // the engine can charge for it.
        internal bool AdmitPublicControlCommand(UnitCommand command)
        {
            var cast = command as UnitUseAbility;
            if (mountStateAbility == null || cast?.Spell?.Blueprint == null ||
                !ReferenceEquals(cast.Spell.Blueprint, mountStateAbility)) return true;
            PublicControlCommandRefusedCount++;
            logger.Info("Refused a direct Mount / Dismount command; the public control runs its current shell from the slot.");
            return false;
        }

        // A slot or auto-use selection an older save restored would otherwise outlive its fact. Only these exact entries
        // are touched; every other slot keeps its content and position, and the check is idempotent every update.
        private void ReconcileRetiredPrimaryReferences(UnitEntityData unit)
        {
            if (RetiredPrimaryHelpersSelected || unit == null) return;
            var slots = unit.UISettings?.Slots;
            if (slots != null)
            {
                for (var index = 0; index < slots.Length; index++)
                {
                    var blueprint = (slots[index] as MechanicActionBarSlotAbility)?.Ability?.Blueprint;
                    if (blueprint == null || !NativeMountedControlPolicy.IsRetiredPrimaryHelper(ResolveKind(blueprint))) continue;
                    unit.UISettings.SetSlot(new MechanicActionBarSlotEmpty { Unit = unit }, index);
                    RetiredPrimarySlotsCleared++;
                    logger.Info("Retired mounted primary hotbar entry cleared: unitId=" + unit.UniqueId + "; slot=" + index + ".");
                }
            }
            if (NativeMountedControlPolicy.IsRetiredPrimaryHelper(ResolveKind(unit.AutoUseAbility?.Blueprint)))
            {
                unit.AutoUseAbility = null;
                RetiredPrimaryAutoUseCleared++;
                logger.Info("Retired mounted primary auto-use selection cleared: unitId=" + unit.UniqueId + ".");
            }
        }

        // Native ActionBarManager rebuilds the visible bar only when the unit's UISettings is dirty or an ability fact
        // changes. A slot KMC writes otherwise stays hidden behind the previous content until the next selection change
        // (run 20261105-finalize-f2-r03). Dirty runs the same native rebuild a selection change does.
        private static void MarkBarChanged(UnitEntityData unit) => unit.UISettings?.SetDirty();

        // The unit's own exact stock Charge, unless it is already on the bar (one Charge per bar, not a second copy).
        private static AbilityData ResolveStockChargeForSlot(UnitEntityData unit, MechanicActionBarSlot[] slots)
        {
            var charge = unit.Descriptor.Abilities.Enumerable.FirstOrDefault(fact => fact.Active &&
                MountedChargeSafetyService.IsExactNativeCharge(fact.Data));
            if (charge == null) return null;
            return slots.Any(slot => ReferenceEquals((slot as MechanicActionBarSlotAbility)?.Ability?.Blueprint, charge.Blueprint))
                ? null : charge.Data;
        }

        internal long RetiredPrimarySlotsCleared { get; private set; }

        internal long RetiredPrimaryAutoUseCleared { get; private set; }

        private bool ShouldLease(UnitEntityData unit, NativeMountedControlKind kind)
        {
            var relationship = ResolveControlBoundary(unit, false);
            var mounted = relationship?.State == RelationshipState.Mounted;
            var faulted = relationship?.State == RelationshipState.Faulted;
            var ownerHasSupportedMount = unit?.Descriptor?.Pet != null &&
                SupportedMountedProfiles.IsSupported(unit.Descriptor.Pet) &&
                unit.Descriptor.Pet.Descriptor?.Master.Value == unit;
            return NativeMountedControlPolicy.ShouldLease(
                kind,
                settings.EnableUnsafeMovementExperiment,
                settings.UsePairedTurnControls,
                ownerHasSupportedMount,
                mounted,
                faulted,
                relationship != null && unit == relationship.Rider,
                relationship != null && unit == relationship.Mount,
                settings.EnableMountedCharge,
                RetiredPrimaryHelpersSelected);
        }

        private void CancelPendingNativeControls(CleanupTrigger trigger) => CancelPairControls(null, trigger);

        private void CancelPairControls(GameMountedRelationshipService owner, CleanupTrigger trigger)
        {
            foreach (var unit in CollectCandidateUnits().Where(unit => owner == null ||
                ReferenceEquals(owner.Rider, unit) || ReferenceEquals(owner.Mount, unit) || owner.PairOwner?.Contains(unit) == true))
            {
                if (unit?.Commands == null) { continue; }
                var commands = unit.Commands.Raw.Concat(unit.Commands.Queue).OfType<UnitUseAbility>().Distinct().ToArray();
                foreach (var command in commands)
                {
                    if (NativeMountedControlPolicy.OwnsPendingControl(ResolveKind(command.Spell?.Blueprint),
                        command.Executor == unit && command.Spell?.Caster?.Unit == unit, command.IsStarted, command.IsFinished))
                        command.Interrupt();
                }
            }
        }

        private PendingNativeActivation StartActivation(
            NativeMountedControlKind kind,
            UnitEntityData caster)
        {
            var relationship = ResolveControlBoundary(caster, kind == NativeMountedControlKind.MountCompanion) ?? this.relationship;
            var deliveries = lifecycleLedger.Snapshot();
            var rider = relationship.Rider;
            var mount = relationship.Mount;
            return new PendingNativeActivation
            {
                Boundary = relationship,
                Generation = relationship.MountedPairGeneration,
                Id = activationLedger.BeginActivation(),
                Kind = kind,
                StateAtStart = relationship.State,
                RiderIdAtStart = rider?.UniqueId,
                MountIdAtStart = mount?.UniqueId,
                RiderViewAtStart = ViewIdentity(rider),
                MountViewAtStart = ViewIdentity(mount),
                LifecycleSequenceAtStart = deliveries.Count == 0 ? 0 : deliveries[deliveries.Count - 1].Sequence,
                TransitionAtStart = relationship.LastTransition,
                CasterId = caster?.UniqueId
            };
        }

        private PendingNativeActivation EnsureActivation(
            NativeMountedControlKind kind,
            UnitEntityData caster)
        {
            if (pendingActivation == null || pendingActivation.Kind != kind || pendingActivation.CasterId != caster?.UniqueId ||
                !ReferenceEquals(pendingActivation.Boundary, ResolveControlBoundary(caster, kind == NativeMountedControlKind.MountCompanion)) ||
                pendingActivation.Generation != pendingActivation.Boundary.MountedPairGeneration)
            {
                pendingActivation = StartActivation(kind, caster);
            }
            return pendingActivation;
        }

        private readonly List<PendingNativeActivation> awaitingActivations = new List<PendingNativeActivation>();

        private void ObservePendingRiderPrimaryOutcome()
        {
            if (awaitingActivations.Count == 0) return;
            foreach (var activation in awaitingActivations.ToArray()) ObserveRiderPrimaryOutcome(activation);
        }

        private void ObserveRiderPrimaryOutcome(PendingNativeActivation activation)
        {
            var relationship = activation.Boundary;
            var combat = relationship.CombatOwner;
            if (disposed || activation == null ||
                activation.Kind != NativeMountedControlKind.RiderPrimary ||
                !activation.AwaitingCommandTerminal)
            {
                return;
            }

            if (relationship.State != RelationshipState.Mounted)
            {
                RecordActivation(
                    activation,
                    NativeMountedAbilityActivationPhase.RelationshipEnded,
                    relationship.Rider,
                    null,
                    true,
                    "relationship-ended-before-primary-terminal");
                awaitingActivations.Remove(activation);
                if (ReferenceEquals(pendingActivation, activation)) pendingActivation = null;
                return;
            }

            if (combat.HasActiveCommand)
            {
                activation.ActiveCommandObserved = true;
                return;
            }

            if (!activation.ActiveCommandObserved && Time.realtimeSinceStartup < activation.TerminalDeadline)
            {
                return;
            }

            var outcome = combat.LastOutcome;
            var terminal = outcome == null
                ? "no-active-command-observed"
                : (outcome.Result ?? "<no-result>") + ":" + (outcome.TerminalReason ?? "<no-reason>");
            RecordActivation(
                activation,
                NativeMountedAbilityActivationPhase.CommandTerminal,
                relationship.Rider,
                null,
                true,
                terminal);
            awaitingActivations.Remove(activation);
            if (ReferenceEquals(pendingActivation, activation)) pendingActivation = null;
        }

        private void RecordActivation(
            PendingNativeActivation activation,
            NativeMountedAbilityActivationPhase phase,
            UnitEntityData caster,
            UnitEntityData target,
            bool? dispatchAccepted,
            string terminalResult)
        {
            if (activation == null)
            {
                return;
            }

            var relationship = activation.Boundary;
            var deliveries = lifecycleLedger.Snapshot();
            var newDeliveries = deliveries.Where(delivery =>
                delivery.Sequence > activation.LifecycleSequenceAtStart).ToArray();
            var lastDelivery = newDeliveries.LastOrDefault(delivery => delivery.CleanupAttempted) ??
                newDeliveries.LastOrDefault();
            var transition = relationship.LastTransition;
            var transitionChanged = !ReferenceEquals(activation.TransitionAtStart, transition);
            var rider = relationship.Rider;
            var mount = relationship.Mount;
            var riderView = ViewIdentity(rider);
            var mountView = ViewIdentity(mount);
            var relationshipEnded = activation.StateAtStart == RelationshipState.Mounted &&
                relationship.State != RelationshipState.Mounted;
            var cleanupTrigger = lastDelivery?.CleanupTrigger;
            if (!cleanupTrigger.HasValue && relationshipEnded && transitionChanged)
            {
                cleanupTrigger = transition?.Trigger;
            }
            var selected = SelectionManager.Instance?.SelectedUnits;
            var selectedIds = selected == null || selected.Count == 0
                ? "<none>"
                : string.Join(",", selected.Select(unit => unit?.UniqueId ?? "<null>").ToArray());
            var currentTurn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            var record = new NativeMountedAbilityActivationRecord
            {
                ActivationId = activation.Id,
                Phase = phase,
                Kind = activation.Kind,
                AbilityGuid = AbilityGuid(activation.Kind),
                Frame = Time.frameCount,
                CasterId = caster?.UniqueId ?? activation.CasterId ?? "<none>",
                ActiveSelectedUnitIds = selectedIds,
                TargetId = target?.UniqueId ?? "<none>",
                TargetSelectionMode = targetSelectionMode,
                RelationshipStateAtStart = activation.StateAtStart,
                RelationshipStateObserved = relationship.State,
                RiderIdAtStart = activation.RiderIdAtStart ?? "<none>",
                MountIdAtStart = activation.MountIdAtStart ?? "<none>",
                RiderViewAtStart = activation.RiderViewAtStart,
                MountViewAtStart = activation.MountViewAtStart,
                RiderViewObserved = riderView,
                MountViewObserved = mountView,
                RiderViewChanged = !string.Equals(activation.RiderViewAtStart, riderView, StringComparison.Ordinal),
                MountViewChanged = !string.Equals(activation.MountViewAtStart, mountView, StringComparison.Ordinal),
                InCombat = rider?.IsInCombat == true || mount?.IsInCombat == true,
                TurnBased = CombatController.IsInTurnBasedCombat(),
                GameMode = Game.Instance == null ? "<none>" : Game.Instance.CurrentMode.ToString(),
                CurrentTurnUnitId = currentTurn?.Unit?.UniqueId ?? "<none>",
                LifecycleSequenceAtStart = activation.LifecycleSequenceAtStart,
                LifecycleSequenceObserved = deliveries.Count == 0 ? 0 : deliveries[deliveries.Count - 1].Sequence,
                LifecycleDeliveries = newDeliveries.Length == 0
                    ? "<none>"
                    : string.Join("|", newDeliveries.Select(item =>
                        item.Sequence + ":" + item.Boundary + ":" + item.Source +
                        (item.CleanupTrigger.HasValue ? ":cleanup=" + item.CleanupTrigger.Value : string.Empty)).ToArray()),
                CleanupTrigger = cleanupTrigger,
                DispatchAccepted = dispatchAccepted,
                RelationshipEnded = relationshipEnded,
                RelationshipTransitionChanged = transitionChanged,
                RelationshipTransitionResult = transition == null
                    ? "<none>"
                    : "succeeded=" + transition.Succeeded + ";state=" + transition.State +
                        ";trigger=" + (transition.Trigger.HasValue ? transition.Trigger.Value.ToString() : "<none>"),
                TerminalResult = terminalResult ?? string.Empty
            };
            activationLedger.Record(record);
            logger.Info("Native mounted ability activation: activationId=" + record.ActivationId +
                "; phase=" + record.Phase +
                "; kind=" + record.Kind +
                "; casterId=" + record.CasterId +
                "; selected=" + record.ActiveSelectedUnitIds +
                "; targetId=" + record.TargetId +
                "; targetSelection=" + record.TargetSelectionMode +
                "; state=" + record.RelationshipStateAtStart + "->" + record.RelationshipStateObserved +
                "; lifecycle=" + record.LifecycleDeliveries +
                "; cleanup=" + (record.CleanupTrigger.HasValue ? record.CleanupTrigger.Value.ToString() : "<none>") +
                "; ended=" + record.RelationshipEnded +
                "; terminal=" + record.TerminalResult + ".");
        }

        private static string AbilityGuid(NativeMountedControlKind kind)
        {
            switch (kind)
            {
                case NativeMountedControlKind.MountCompanion: return MountAbilityGuid;
                case NativeMountedControlKind.Dismount: return DismountAbilityGuid;
                case NativeMountedControlKind.RiderPrimary: return RiderPrimaryAbilityGuid;
                case NativeMountedControlKind.MountPrimary: return MountPrimaryAbilityGuid;
                case NativeMountedControlKind.MountedCharge: return MountedChargeAbilityGuid;
                default: return "<none>";
            }
        }

        private static string ViewIdentity(UnitEntityData unit)
        {
            return unit?.View == null ? "<none>" : unit.View.GetInstanceID().ToString();
        }

        private int CountFacts(UnitEntityData unit, BlueprintAbility blueprint)
        {
            return unit?.Descriptor?.Abilities?.Enumerable.Count(
                item => ReferenceEquals(item.Blueprint, blueprint)) ?? 0;
        }

        private string DescribeRefusal(
            NativeMountedControlKind kind,
            UnitEntityData caster,
            UnitEntityData target)
        {
            var availability = Evaluate(kind, caster);
            if (!availability.IsEnabled)
            {
                return availability.Reason;
            }
            var relationship = ResolveControlBoundary(caster, kind == NativeMountedControlKind.MountCompanion);
            var playerAction = relationship?.PlayerActions;
            var combat = relationship?.CombatOwner;
            if (relationship == null) return "The exact mounted owner is no longer available.";
            if (kind == NativeMountedControlKind.MountCompanion)
            {
                return playerAction.DescribeNativeMountTargetRejection(caster, target);
            }
            if (kind == NativeMountedControlKind.RiderPrimary)
            {
                return combat.DescribeNativeAbilityTargetRejection(
                    combat.ResolveRiderPrimaryAction(), caster, target);
            }
            if (kind == NativeMountedControlKind.MountPrimary)
            {
                return combat.DescribeNativeAbilityTargetRejection(
                    MountedCombatActionKind.MountPrimaryNatural, caster, target);
            }
            if (kind == NativeMountedControlKind.MountedCharge)
            {
                return combat.DescribeMountedChargeTargetRejection(caster, target);
            }
            return "The mounted control target is no longer valid.";
        }

        private void RaiseWarning(string reason)
        {
            var message = string.IsNullOrWhiteSpace(reason)
                ? "The mounted control request was rejected."
                : reason;
            EventBus.RaiseEvent<IWarningNotificationUIHandler>(handler => handler.HandleWarning(message, true));
        }

        // A missing blueprint is never a KMC control, even while a control field is still unregistered (null).
        private NativeMountedControlKind ResolveKind(BlueprintAbility ability) =>
            MountedControlSlotPolicy.ResolveExactKind(ability, mountAbility, dismountAbility, riderPrimaryAbility,
                mountPrimaryAbility, mountedChargeAbility, mountStateAbility);

        private IEnumerable<BlueprintAbility> EnumerateBlueprints()
        {
            if (mountAbility != null) { yield return mountAbility; }
            if (dismountAbility != null) { yield return dismountAbility; }
            if (riderPrimaryAbility != null) { yield return riderPrimaryAbility; }
            if (mountPrimaryAbility != null) { yield return mountPrimaryAbility; }
            if (mountedChargeAbility != null) { yield return mountedChargeAbility; }
            if (mountStateAbility != null) { yield return mountStateAbility; }
        }

        // The same controls in the same order, read in place: null where one is not registered (yet).
        private const int RegisteredControlCount = 6;

        private BlueprintAbility RegisteredControl(int index)
        {
            switch (index)
            {
                case 0: return mountAbility;
                case 1: return dismountAbility;
                case 2: return riderPrimaryAbility;
                case 3: return mountPrimaryAbility;
                case 4: return mountedChargeAbility;
                case 5: return mountStateAbility;
                default: return null;
            }
        }

        private void RemoveRegisteredBlueprints()
        {
            var library = ResourcesLibrary.LibraryObject;
            foreach (var ability in EnumerateBlueprints().ToArray())
            {
                BlueprintScriptableObject current;
                if (library?.BlueprintsByAssetId != null &&
                    library.BlueprintsByAssetId.TryGetValue(ability.AssetGuid, out current) &&
                    ReferenceEquals(current, ability))
                {
                    library.BlueprintsByAssetId.Remove(ability.AssetGuid);
                }
                blueprintList?.Remove(ability);
            }
            for (var index = ownedObjects.Count - 1; index >= 0; index--)
            {
                if (ownedObjects[index] != null)
                {
                    UnityEngine.Object.Destroy(ownedObjects[index]);
                }
            }
            ownedObjects.Clear();
            registered = false;
        }

        private bool EnsureLocalization()
        {
            var pack = LocalizationManager.CurrentPack;
            if (pack?.Strings == null)
            {
                return false;
            }
            foreach (var entry in localization)
            {
                string current;
                if (pack.Strings.TryGetValue(entry.Key, out current))
                {
                    if (!string.Equals(current, entry.Value, StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException("A localization key collision exists for " + entry.Key + ".");
                    }
                }
                else
                {
                    pack.Strings.Add(entry.Key, entry.Value);
                }
            }
            localizedPack = pack;
            return true;
        }

        private void RemoveLocalization()
        {
            var strings = LocalizationManager.CurrentPack?.Strings;
            if (strings == null)
            {
                return;
            }
            foreach (var entry in localization)
            {
                string current;
                if (strings.TryGetValue(entry.Key, out current) &&
                    string.Equals(current, entry.Value, StringComparison.Ordinal))
                {
                    strings.Remove(entry.Key);
                }
            }
        }

        private LocalizedString NewLocalizedString(string key)
        {
            var value = new LocalizedString();
            LocalizedStringKeyField.SetValue(value, key);
            return value;
        }

        private T CreateOwned<T>(string name) where T : ScriptableObject
        {
            var value = ScriptableObject.CreateInstance<T>();
            value.name = name;
            value.hideFlags = HideFlags.HideAndDontSave;
            ownedObjects.Add(value);
            return value;
        }

        private void AssertGuidAbsent(LibraryScriptableObject library, string guid)
        {
            if (library.BlueprintsByAssetId.ContainsKey(guid) ||
                blueprintList.Any(item => item != null && string.Equals(item.AssetGuid, guid, StringComparison.Ordinal)))
            {
                throw new InvalidOperationException("Reserved native mounted-control GUID collision: " + guid + ".");
            }
        }

        private void EnsureSubscribed()
        {
            if (!subscribed)
            {
                EventBus.Subscribe(this);
                if (relationship.World != null) relationship.World.PairDismounting += CancelPairControls;
                else relationship.Dismounting += CancelPendingNativeControls;
                subscribed = true;
            }
        }

        private void EnsureUnsubscribed()
        {
            if (subscribed)
            {
                EventBus.Unsubscribe(this);
                if (relationship.World != null) relationship.World.PairDismounting -= CancelPairControls;
                else relationship.Dismounting -= CancelPendingNativeControls;
                subscribed = false;
            }
        }

        private static void AddUnique(List<UnitEntityData> units, UnitEntityData unit)
        {
            if (unit != null && !units.Contains(unit))
            {
                units.Add(unit);
            }
        }

        private static FieldInfo ResolveField(Type declaringType, string name, int token, Type fieldType)
        {
            var field = declaringType.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            if (field == null || field.MetadataToken != token || field.FieldType != fieldType)
            {
                throw new MissingFieldException(declaringType.FullName, name + " exact token " + token.ToString("X8"));
            }
            return field;
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(NativeMountedControlService));
            }
        }

        private sealed class HotbarSerializationLease
        {
            public HotbarSerializationLease(
                UnitEntityData unit,
                int index,
                BlueprintAbility blueprint,
                MechanicActionBarSlotEmpty placeholder)
            {
                Unit = unit;
                Index = index;
                Blueprint = blueprint;
                Placeholder = placeholder;
            }

            public UnitEntityData Unit { get; }
            public int Index { get; }
            public BlueprintAbility Blueprint { get; }
            public MechanicActionBarSlotEmpty Placeholder { get; }
        }

        private sealed class PendingNativeActivation
        {
            public GameMountedRelationshipService Boundary;
            public long Generation;
            public long Id { get; set; }
            public NativeMountedControlKind Kind { get; set; }
            public RelationshipState StateAtStart { get; set; }
            public string RiderIdAtStart { get; set; }
            public string MountIdAtStart { get; set; }
            public string RiderViewAtStart { get; set; }
            public string MountViewAtStart { get; set; }
            public long LifecycleSequenceAtStart { get; set; }
            public TransitionResult TransitionAtStart { get; set; }
            public string CasterId { get; set; }
            public bool CastRequested { get; set; }
            public bool AwaitingCommandTerminal { get; set; }
            public bool ActiveCommandObserved { get; set; }
            public float TerminalDeadline { get; set; }
        }
    }
}
