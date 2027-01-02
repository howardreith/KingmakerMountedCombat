using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.Group;
using Kingmaker.UI.Selection;
using Kingmaker.View;
using KingmakerMountedCombat.Diagnostics;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KingmakerMountedCombat.Integration
{
    internal sealed class KingmakerMountedPairRuntime : IMountedPairRuntime
    {
        internal const string MammothBlueprintGuid = SupportedMountedProfiles.MammothBlueprintGuid;
        internal const string HorseBlueprintGuid = SupportedMountedProfiles.HorseBlueprintGuid;
        private const int MammothAiBackingFieldToken = 0x040054BA;
        private static readonly FieldInfo MammothAiBackingField = ResolveMammothAiBackingField();

        private readonly IModLogger logger;
        private readonly DiagnosticSettings settings;
        private readonly ScopedTransformAttachmentLease<Transform, Vector3, Quaternion, Vector3> riderAttachmentLease;
        private UnitEntityData rider;
        private UnitEntityData mount;
        private SupportedMountedProfile supportedProfile;
        private UnitEntityView riderView;
        private UnitEntityView mountView;
        private UnitMovementAgent riderStockAgent;
        private bool riderStockAgentWasEnabled;
        private bool riderAvoidanceWasDisabled;
        private bool avoidanceLeaseOwned;
        private RiderMovementAgent riderOverride;
        private bool overrideComponentOwned;
        private bool overrideInstalled;
        private bool movementAuthorityConfigured;
        private bool mountAiBackingWasEnabled;
        private bool mountAiLeaseOwned;
        private bool riderForbidRotationWasEnabled;
        private bool riderForbidRotationLeaseOwned;
        private Transform sourceAnchor;
        private GameObject positionAnchorObject;
        private Transform positionAnchor;
        private MountedRiderPoseAdapter poseAdapter;
        private SmallRiderRigCompletion smallRiderRig;
        // Unity's List<T> overload preserves the exact component-cardinality
        // check without allocating a new array on every mounted Update.
        private readonly List<MountedRiderPoseAdapter> poseComponents = new List<MountedRiderPoseAdapter>(1);
        private bool poseComponentOwned;
        private bool poseBaselineRestoreVerified;
        private bool replacementRiderViewReleaseVerified;
        private bool presentationConfigured;
        private Vector3 preMountRiderPosition;
        private float preMountRiderOrientation;

        public KingmakerMountedPairRuntime(IModLogger logger, DiagnosticSettings settings)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            riderAttachmentLease = new ScopedTransformAttachmentLease<Transform, Vector3, Quaternion, Vector3>(
                transform => transform.parent,
                transform => transform.GetSiblingIndex(),
                transform => transform.position,
                transform => transform.rotation,
                transform => transform.localScale,
                (transform, parent, worldPositionStays) => transform.SetParent(parent, worldPositionStays),
                (transform, siblingIndex) => transform.SetSiblingIndex(siblingIndex),
                (transform, position) => transform.position = position,
                (transform, rotation) => transform.rotation = rotation,
                (transform, scale) => transform.localScale = scale,
                SiblingContainer,
                MoveToSiblingContainer,
                CreateSiblingReservation,
                SiblingReservationExists,
                DestroySiblingReservation,
                null,
                new BoundedVector3Comparer(0.0001f),
                new BoundedQuaternionComparer(0.01f),
                new BoundedVector3Comparer(0.0001f));
        }

        public UnitEntityData Rider => rider;

        public UnitEntityData Mount => mount;

        public RiderMovementAgent MovementAgent => riderOverride;

        public string MountProfileId => supportedProfile?.Id;

        internal Action SuspendSerializedAiLease()
        {
            if (!mountAiLeaseOwned || mount == null) return () => { };
            var actor = mount;
            if ((bool)MammothAiBackingField.GetValue(actor))
                throw new InvalidOperationException("Mounted AI lease changed before saving.");
            var original = mountAiBackingWasEnabled;
            // Native saving has already paused game updates; only the serialized
            // backing field is returned to its pre-mount value for the worker.
            MammothAiBackingField.SetValue(actor, original);
            return () =>
            {
                if (!mountAiLeaseOwned || mount != actor) return;
                if ((bool)MammothAiBackingField.GetValue(actor) != original)
                    throw new InvalidOperationException("Mounted AI serialization field changed outside its scope.");
                MammothAiBackingField.SetValue(actor, false);
            };
        }

        public string MountDisplayName => supportedProfile?.DisplayName;

        public bool PresentationAttachmentLeaseActive => riderAttachmentLease.IsAcquired;

        public bool PresentationAttachmentRestoreVerified => riderAttachmentLease.LastRestoreVerified;

        public string PresentationAttachmentParentName => positionAnchor == null ? null : positionAnchor.name;

        public string PresentationSourceAnchorName => sourceAnchor == null ? null : sourceAnchor.name;

        public bool RiderParentMatchesAttachment => riderView != null && positionAnchor != null && riderView.transform.parent == positionAnchor;

        public bool HasPresentationAttachmentResidue => AttachmentLeaseCustodyRetained || positionAnchorObject != null || positionAnchor != null ||
            poseAdapter != null || poseComponentOwned;

        // Read-only residue observation. After a compensated combat mount nothing
        // owned may remain: no configured movement authority or presentation, no
        // borrowed lease or sibling slot reservation, no installed override, no
        // anchor and no pose adapter.
        public bool NoPreparedPairResidue => !movementAuthorityConfigured && !presentationConfigured &&
            !mountAiLeaseOwned && !avoidanceLeaseOwned && !riderForbidRotationLeaseOwned &&
            !overrideInstalled && !overrideComponentOwned && !AttachmentLeaseCustodyRetained &&
            positionAnchorObject == null && positionAnchor == null && poseAdapter == null &&
            !poseComponentOwned;

        // The lease keeps its sibling slot reservation until the rider verifies in
        // front of it; that inert native object is owned custody like the lease.
        private bool AttachmentLeaseCustodyRetained => riderAttachmentLease.IsAcquired || riderAttachmentLease.HoldsSiblingReservation;

        public bool PoseConfigured => poseAdapter != null && poseAdapter.IsConfigured;

        public bool PoseHealthy => poseAdapter != null && poseAdapter.IsHealthy;

        public bool PoseFrameApplied => poseAdapter != null && poseAdapter.FramePoseApplied;

        internal bool MountAiLeaseOwned => mountAiLeaseOwned;

        internal bool MountRawAiEnabled => mount != null && (bool)MammothAiBackingField.GetValue(mount);

        public bool PoseBaselineRestoreVerified => poseAdapter != null ? poseAdapter.BaselineRestoreVerified : poseBaselineRestoreVerified;

        public bool ReplacementRiderViewReleaseVerified => replacementRiderViewReleaseVerified;

        public int PoseBoneCount => poseAdapter == null ? 0 : poseAdapter.BoneCount;

        public int PoseComponentCount => riderView == null ? 0 : riderView.GetComponents<MountedRiderPoseAdapter>().Length;

        public string PoseProfileId => poseAdapter == null ? null : poseAdapter.ProfileId;

        public string PoseBoneInventory => poseAdapter == null ? null : poseAdapter.BoneInventory;

        public string PoseFailure => poseAdapter == null ? null : poseAdapter.LastFailure;

        public long PoseApplicationFrameCount => poseAdapter == null ? 0 : poseAdapter.PoseApplicationFrameCount;

        public long PoseFootTargetClampCount => poseAdapter == null ? 0 : poseAdapter.FootTargetClampCount;

        public double PoseMaximumFootTargetResidualWorldUnits => poseAdapter == null ? 0d : poseAdapter.MaximumFootTargetResidualWorldUnits;

        public double PoseMaximumKneeTargetResidualWorldUnits => poseAdapter == null ? 0d : poseAdapter.MaximumKneeTargetResidualWorldUnits;

        public double PoseMaximumSegmentLengthResidualWorldUnits => poseAdapter == null ? 0d : poseAdapter.MaximumSegmentLengthResidualWorldUnits;

        public double PoseMaximumApplyMicroseconds => poseAdapter == null ? 0d : poseAdapter.MaximumApplyMicroseconds;

        public double PoseAverageApplyMicroseconds => poseAdapter == null ? 0d : poseAdapter.AverageApplyMicroseconds;

        public string PresentationAttachmentRiskState
        {
            get
            {
                if (!riderAttachmentLease.IsAcquired)
                {
                    return HasPresentationAttachmentResidue ? "owned anchor exists without an active lease" : "none";
                }
                if (riderView == null)
                {
                    return "rider view was destroyed or detached while its parent lease remained active";
                }
                if (mountView == null)
                {
                    return "mount view was destroyed or detached while the rider parent lease remained active";
                }
                if (positionAnchor == null || positionAnchorObject == null)
                {
                    return "owned attachment anchor was destroyed while its rider lease remained active";
                }
                if (!riderAttachmentLease.SiblingReservationIntact)
                {
                    return "owned sibling slot reservation is unverified, destroyed or displaced while its rider lease remained active";
                }
                if (poseComponentOwned && poseBaselineRestoreVerified)
                {
                    return "presentation teardown retained attachment custody after verified pose baseline restoration";
                }
                if (!poseComponentOwned || poseAdapter == null)
                {
                    return "owned rider pose adapter was destroyed or detached while mounted";
                }
                if (!poseAdapter.IsHealthy)
                {
                    return "owned rider pose adapter is unhealthy: " + (poseAdapter.LastFailure ?? "unknown failure");
                }
                if (riderView.transform.parent != positionAnchor)
                {
                    return "rider parent changed outside the owned attachment lease";
                }
                return "active and internally consistent";
            }
        }

        public void Prepare(UnitEntityData riderUnit, UnitEntityData mountUnit)
        {
            if (rider != null || mount != null)
            {
                throw new InvalidOperationException("A game pair is already prepared.");
            }

            rider = riderUnit ?? throw new ArgumentNullException(nameof(riderUnit));
            mount = mountUnit ?? throw new ArgumentNullException(nameof(mountUnit));
            supportedProfile = SupportedMountedProfiles.Resolve(rider, mount);
        }

        public MountedPairCandidate CreateCandidate()
        {
            if (rider == null || mount == null)
            {
                return null;
            }

            return CreateCandidate(rider, mount);
        }

        internal static MountedPairCandidate CreateCandidate(UnitEntityData riderUnit, UnitEntityData mountUnit)
        {
            if (riderUnit == null || mountUnit == null)
            {
                return null;
            }

            var riderState = riderUnit.Descriptor?.State;
            var mountState = mountUnit.Descriptor?.State;
            var exactCompanion = riderUnit.Descriptor?.Pet == mountUnit && mountUnit.Descriptor?.Master.Value == riderUnit && mountUnit.Descriptor.IsPet;
            var candidateProfile = SupportedMountedProfiles.Resolve(riderUnit, mountUnit);
            var exactSupportedMount = candidateProfile != null;
            return new MountedPairCandidate(riderUnit.UniqueId, mountUnit.UniqueId)
            {
                RiderIsDirectlyControllable = riderUnit.IsInGame && riderUnit.IsDirectlyControllable,
                MountIsDirectlyControllable = mountUnit.IsInGame && mountUnit.IsDirectlyControllable,
                RiderIsAliveAndConscious = riderState != null && riderState.IsConscious && !riderState.IsFinallyDead,
                MountIsAliveAndConscious = mountState != null && mountState.IsConscious && !mountState.IsFinallyDead,
                ExactReciprocalCompanionRelationship = exactCompanion && exactSupportedMount,
                RiderIsInCombat = riderUnit.IsInCombat,
                MountIsInCombat = mountUnit.IsInCombat,
                PartyIsInCombat = Game.Instance?.Player?.IsInCombat ?? false,
                RiderSizeOrdinal = riderState == null ? int.MaxValue : (int)riderState.Size,
                MountSizeOrdinal = mountState == null ? int.MinValue : (int)mountState.Size,
                RiderViewAndStockAgentAvailable = riderUnit.View != null && riderUnit.View.AgentASP != null,
                MountViewAndStockAgentAvailable = mountUnit.View != null && mountUnit.View.AgentASP != null,
                RiderStockAgentEnabled = riderUnit.View != null && riderUnit.View.AgentASP != null && riderUnit.View.AgentASP.enabled,
                MountStockAgentEnabled = mountUnit.View != null && mountUnit.View.AgentASP != null && mountUnit.View.AgentASP.enabled,
                RiderAgentOverrideAvailable = riderUnit.View != null && riderUnit.View.AgentOverride == null,
                MountAgentOverrideAvailable = mountUnit.View != null && mountUnit.View.AgentOverride == null,
                RiderIsExactlyMedium = candidateProfile != null && candidateProfile.SmallRiderBody == null,
                SmallRiderBodyMatch = SupportedMountedProfiles.MatchSmall(riderUnit, mountUnit, candidateProfile),
                SafeMovementMode = Game.Instance != null && IsSafeMovementMode(Game.Instance.CurrentMode)
            };
        }

        // Known issues S02: a read-only observation of the exact current views for the restore decision. It reads the
        // same activity values and the same native party selector the mounted invariant reads, and changes no native
        // view state.
        internal static string RestoreViewReadinessRefusal(UnitEntityData riderUnit, UnitEntityData mountUnit, out string observed)
        {
            var riderObject = riderUnit?.View != null ? riderUnit.View.gameObject : null;
            var mountObject = mountUnit?.View != null ? mountUnit.View.gameObject : null;
            if (riderObject == null || mountObject == null)
            {
                observed = "riderView=" + (riderObject != null) + ";mountView=" + (mountObject != null);
                return MountedRestoreViewReadinessPolicy.NotReady;
            }

            var riderActiveSelf = riderObject.activeSelf;
            var mountActiveSelf = mountObject.activeSelf;
            var riderActiveInHierarchy = riderObject.activeInHierarchy;
            var mountActiveInHierarchy = mountObject.activeInHierarchy;
            var nativePartySelector = Game.Instance?.UI?.Canvas?.GroupManager;
            var nativePartySelectorActive = nativePartySelector != null &&
                nativePartySelector.gameObject.activeSelf && nativePartySelector.gameObject.activeInHierarchy;
            observed = "riderSelf=" + riderActiveSelf + ";mountSelf=" + mountActiveSelf +
                ";riderHierarchy=" + riderActiveInHierarchy + ";mountHierarchy=" + mountActiveInHierarchy +
                ";nativePartySelectorActive=" + nativePartySelectorActive;
            return MountedRestoreViewReadinessPolicy.Refusal(
                riderActiveSelf, mountActiveSelf, riderActiveInHierarchy, mountActiveInHierarchy, nativePartySelectorActive);
        }

        // Travel-encounter repair (review F8): both exact view objects are themselves active (native woke both units). The
        // native party selector's allowance, which the restore readiness above grants to inactive views, does not count.
        internal static bool BothViewsActive(UnitEntityData riderUnit, UnitEntityData mountUnit)
        {
            var riderObject = riderUnit?.View != null ? riderUnit.View.gameObject : null;
            var mountObject = mountUnit?.View != null ? mountUnit.View.gameObject : null;
            return riderObject != null && mountObject != null && riderObject.activeSelf && riderObject.activeInHierarchy &&
                mountObject.activeSelf && mountObject.activeInHierarchy;
        }

        // Set by the pair's relationship service: whether an override of the mount is its bound live stick movement.
        internal Func<object, bool> MountOverrideOwner { get; set; }

        // PR #70 R12-F4 (round 16): set by the pair's relationship service: whether a mount command is the pair's own (the combat owner's exact
        // carriers, retained carrier cleanups and paired native commands, and the stick movement's bound or retained command). Unbound, every
        // command counts as the pair's (the earlier behavior).
        internal Func<Kingmaker.UnitLogic.Commands.Base.UnitCommand, bool> MountCommandOwned { get; set; }

        internal int PreservedMountSuccessorCount { get; private set; }

        // PR #70 R12-F4 (round 16): mod disable and unload only (CleanupTrigger.ModDisabled, the trigger MountedLifecycleSubscriber's
        // ModDisable cleanup and the coordinator's Dispose pass; every other trigger, the player's ordinary dismount included, keeps stopping
        // both actors). A live command in the mount's Move slot that the pair does not own is a newer native order (the player's ground order)
        // that the exact-carrier drain has already yielded to: the mod's obligations are its own leases, not that order, so its command, path
        // and cursor stay the engine's. The ownership query runs before anything is stopped; if it throws, nothing is stopped and the
        // restoration keeps its residue for the coordinator's retry.
        internal bool PreservesMountSuccessor(CleanupTrigger trigger) => MountSuccessor(trigger) != null;

        // PR #70 R16-F1 (round 17): the steering successor is the live command the pair does not own that currently steers the mount: the Move
        // slot's command, or (with that slot empty or owned) an approaching command in another slot (an unstarted command not yet close enough,
        // the reading the exact-carrier cleanup uses: MountedCarrierCleanup.ApproachSteers), e.g. a newer Standard command native promoted
        // after the exact carrier was removed.
        // PR #70 R16-F1 (round 18): ownership, not proximity. Any live command on the mount the pair does not own that holds the mount's motion:
        // the Move-slot command, a command still carrying IsMoveUnit (native TickApproaching's mark, which is also what installed InterruptMove
        // selects), or one still approaching (ApproachSteers). A command whose target has just entered reach keeps its IsMoveUnit mark until
        // native starts it, so it stays the successor.
        internal Kingmaker.UnitLogic.Commands.Base.UnitCommand MountSuccessor(CleanupTrigger trigger)
        {
            if (trigger != CleanupTrigger.ModDisabled || MountCommandOwned == null) return null;
            var commands = mount?.Commands;
            if (commands == null) return null;
            var move = commands.GetCommand(Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Move);
            if (move != null && !move.IsFinished && !MountCommandOwned(move)) return move;
            foreach (var command in commands.Raw)
            {
                if (command == null || command.IsFinished || command is Kingmaker.UnitLogic.Commands.UnitMoveTo || MountCommandOwned(command)) continue;
                if (command.IsMoveUnit || MountedCarrierCleanup.ApproachSteers(command)) return command;
            }
            return null;
        }

        // PR #70 R16-F1 (round 18): under ModDisabled, with any live command on the mount the pair does not own, native InterruptMove (which
        // interrupts every IsMoveUnit command) is not called: only the pair's own live movement commands are interrupted, one by one.
        internal bool MountHoldsUnownedCommand(CleanupTrigger trigger)
        {
            if (trigger != CleanupTrigger.ModDisabled || MountCommandOwned == null) return false;
            var commands = mount?.Commands;
            if (commands == null) return false;
            foreach (var command in commands.Raw)
                if (command != null && !command.IsFinished && !MountCommandOwned(command)) return true;
            return false;
        }

        private void InterruptOwnedMountCommands()
        {
            var commands = mount?.Commands;
            if (commands == null) return;
            foreach (var command in commands.Raw.ToArray())
                if (command != null && !command.IsFinished && MountCommandOwned(command) &&
                    (command.IsMoveUnit || command.Type == Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Move)) command.Interrupt();
        }

        public string ValidateMountedInvariants()
        {
            return ValidateMountedInvariants(MountedAiLeaseCheck.Observe);
        }

        // Native save temporarily serializes the mount's pre-lease AI field.
        // Keep every other mounted invariant while that exact save scope owns it.
        internal string ValidateMountedSaveSerializationInvariants()
        {
            return ValidateMountedInvariants(MountedAiLeaseCheck.SaveSerialization);
        }

        internal string ValidateMountedInvariants(MountedAiLeaseCheck aiCheck)
        {
            if (rider == null || mount == null || riderView == null || mountView == null)
            {
                return "Prepared pair or exact mounted views are missing.";
            }

            var riderState = rider.Descriptor?.State;
            var mountState = mount.Descriptor?.State;
            if (rider.View != riderView || mount.View != mountView || riderView.EntityData != rider || mountView.EntityData != mount)
            {
                return "A mounted unit view was detached or replaced.";
            }

            var exactMode = Game.Instance == null ? "unavailable" : Game.Instance.CurrentMode.ToString();
            var modeDisposition = MountedGameModePolicy.Classify(exactMode);
            var riderActiveSelf = riderView.gameObject.activeSelf;
            var mountActiveSelf = mountView.gameObject.activeSelf;
            var riderActiveInHierarchy = riderView.gameObject.activeInHierarchy;
            var mountActiveInHierarchy = mountView.gameObject.activeInHierarchy;
            var nativePartySelector = Game.Instance?.UI?.Canvas?.GroupManager;
            var nativePartySelectorActive = nativePartySelector != null &&
                nativePartySelector.gameObject.activeSelf && nativePartySelector.gameObject.activeInHierarchy;
            if (!MountedViewActivityPolicy.IsAdmissible(
                modeDisposition,
                riderActiveSelf,
                mountActiveSelf,
                riderActiveInHierarchy,
                mountActiveInHierarchy,
                nativePartySelectorActive))
            {
                // Only this failing boundary emits the activity values used by
                // the decision. Do not change native view or cleanup behavior.
                return "Mounted rider/mount view activity is incoherent for the exact current game mode: rider=" + rider.UniqueId +
                    ";mount=" + mount.UniqueId + ";mode=" + exactMode +
                    ";disposition=" + modeDisposition + ";riderSelf=" + riderActiveSelf +
                    ";mountSelf=" + mountActiveSelf + ";riderHierarchy=" + riderActiveInHierarchy +
                    ";mountHierarchy=" + mountActiveInHierarchy +
                    ";nativePartySelectorActive=" + nativePartySelectorActive + ".";
            }

            if (rider.Descriptor?.Pet != mount || mount.Descriptor?.Master.Value != rider || !mount.Descriptor.IsPet)
            {
                return "The reciprocal active-companion relationship changed.";
            }

            if (supportedProfile == null || mount.Blueprint == null ||
                !string.Equals(mount.Blueprint.AssetGuid, supportedProfile.BlueprintGuid, StringComparison.Ordinal))
            {
                return "The active companion is no longer the selected supported mount blueprint.";
            }

            if (!rider.IsInGame || !mount.IsInGame || !rider.IsDirectlyControllable || !mount.IsDirectlyControllable ||
                riderState == null || mountState == null || !riderState.IsConscious || !mountState.IsConscious ||
                riderState.IsFinallyDead || mountState.IsFinallyDead)
            {
                try
                {
                    return "Mounted controllability or life-state invariant changed: rider=" + rider.UniqueId +
                        ";mount=" + mount.UniqueId + ";riderInGame=" + rider.IsInGame +
                        ";mountInGame=" + mount.IsInGame + ";riderControllable=" + rider.IsDirectlyControllable +
                        ";mountControllable=" + mount.IsDirectlyControllable +
                        ";riderConscious=" + (riderState != null && riderState.IsConscious) +
                        ";mountConscious=" + (mountState != null && mountState.IsConscious) +
                        ";riderFinallyDead=" + (riderState != null && riderState.IsFinallyDead) +
                        ";mountFinallyDead=" + (mountState != null && mountState.IsFinallyDead) +
                        ";nativePartySelectorActive=" + nativePartySelectorActive +
                        ";riderSelf=" + riderActiveSelf + ";mountSelf=" + mountActiveSelf + ".";
                }
                catch (Exception observationError)
                {
                    return "Mounted controllability or life-state invariant changed; observation error=" +
                        observationError.GetType().Name + ".";
                }
            }

            if (SupportedMountedProfiles.Resolve(rider, mount)?.Id != supportedProfile.Id || (int)mountState.Size <= (int)riderState.Size)
            {
                return "Mounted size or exact rider body profile invariant changed.";
            }

            if (Game.Instance == null || !MountedGameModePolicy.CanRetainMountedRelationship(Game.Instance.CurrentMode.ToString()))
            {
                return "An unsupported mounted game-mode boundary was crossed.";
            }

            if (!movementAuthorityConfigured || riderView.AgentASP != riderStockAgent || riderStockAgent == null ||
                riderStockAgent.enabled || !avoidanceLeaseOwned || riderOverride == null || !overrideInstalled ||
                riderView.AgentOverride != riderOverride || !riderForbidRotationLeaseOwned || !riderView.ForbidRotation)
            {
                return "Owned rider movement-authority state no longer matches the mounted invariant.";
            }

            // Known issues sprint 3 continuation (M05): the one override the mount may carry is the continuous agent of
            // this pair's bound, live stick movement (MountedContinuousDriveWatch). Any other override is still a fault.
            var mountOverride = mountView.AgentOverride;
            if (mountView.AgentASP == null || !mountView.AgentASP.enabled ||
                !MountedContinuousDrivePolicy.MountOverrideAdmissible(mountOverride != null,
                    mountOverride != null && MountOverrideOwner != null && MountOverrideOwner(mountOverride)))
            {
                return "The authoritative mount movement agent changed.";
            }

            if (!presentationConfigured || sourceAnchor == null || positionAnchor == null ||
                positionAnchor.parent != mountView.transform || !riderAttachmentLease.IsAcquired ||
                riderView.transform.parent != positionAnchor || !poseComponentOwned || poseAdapter == null ||
                !poseAdapter.IsHealthy || supportedProfile == null ||
                poseAdapter.ProfileId != supportedProfile.RiderPoseProfile.Id ||
                poseAdapter.BoneCount != 7 || !HasExactOwnedPoseComponent())
            {
                return "The scoped mount position attachment or exact supported rider pose is unavailable or changed.";
            }

            if (!mountAiLeaseOwned) return "The scoped mount AI lease changed.";
            var expectedAi = aiCheck == MountedAiLeaseCheck.SaveSerialization && mountAiBackingWasEnabled;
            if ((bool)MammothAiBackingField.GetValue(mount) != expectedAi)
            {
                // Group AI can enable the horse while we still own its movement and its original AI value.
                // Only the active relationship update may repair it, after every other invariant has passed.
                if (aiCheck != MountedAiLeaseCheck.MaintainRealtime) return "The scoped mount AI lease changed.";
                try
                {
                    var controller = Game.Instance?.TurnBasedCombatController;
                    if (!MountedAiLeasePolicy.TryRestoreRealtime(exactMode, controller != null && !controller.Initialized,
                        TurnBased.Controllers.CombatController.IsInTurnBasedCombat(), ReassertOwnedMountAiLease))
                        return "The scoped mount AI lease changed.";
                }
                catch (Exception e)
                {
                    return "The scoped mount AI lease could not be reasserted: " + e.Message;
                }
            }

            return null;
        }

        private bool HasExactOwnedPoseComponent()
        {
            poseComponents.Clear();
            try
            {
                riderView.GetComponents(poseComponents);
                return poseComponents.Count == 1 && ReferenceEquals(poseComponents[0], poseAdapter);
            }
            finally { poseComponents.Clear(); } // Do not retain a detached Unity component.
        }

        public void AcquireMovementAuthority(MountedPair pair)
        {
            RequirePreparedPair(pair);
            riderView = rider.View;
            mountView = mount.View;
            riderStockAgent = riderView.AgentASP;
            riderStockAgentWasEnabled = riderStockAgent.enabled;
            riderAvoidanceWasDisabled = riderStockAgent.AvoidanceDisabled;
            riderForbidRotationWasEnabled = riderView.ForbidRotation;
            replacementRiderViewReleaseVerified = false;
            preMountRiderPosition = rider.Position;
            preMountRiderOrientation = rider.Orientation;
            movementAuthorityConfigured = true;
            rider.Commands.InterruptMove();
            riderView.StopMoving();
            mount.Commands.InterruptMove();
            mountView.StopMoving();

            mountAiBackingWasEnabled = (bool)MammothAiBackingField.GetValue(mount);
            mount.IsAIEnabled = false;
            if ((bool)MammothAiBackingField.GetValue(mount))
            {
                throw new InvalidOperationException("Mount AI backing state did not enter the scoped disabled lease.");
            }
            mountAiLeaseOwned = true;

            riderStockAgent.AvoidanceDisabled = true;
            avoidanceLeaseOwned = true;
            riderStockAgent.enabled = false;
            riderView.ForbidRotation = true;
            riderForbidRotationLeaseOwned = true;

            riderOverride = riderView.gameObject.AddComponent<RiderMovementAgent>();
            overrideComponentOwned = true;
            riderOverride.Init(riderView.gameObject);
            riderView.AgentOverride = riderOverride;
            overrideInstalled = true;
            logger.Info("Movement authority acquired: mount AgentASP authoritative; rider AgentASP stopped, avoidance-leased, and disabled.");
        }

        public void AttachPresentation(MountedPair pair)
        {
            RequirePreparedPair(pair);
            if (supportedProfile == null)
            {
                throw new InvalidOperationException("The prepared mount has no exact supported mounted profile.");
            }
            PlaceUnderNativeRoot(mountView);
            PlaceUnderNativeRoot(riderView);

            sourceAnchor = FindTransform(mountView.transform, supportedProfile.SourceAnchorName);
            if (sourceAnchor == null)
            {
                throw new InvalidOperationException("Selected " + supportedProfile.DisplayName +
                    " view has no exact " + supportedProfile.SourceAnchorName + " transform.");
            }

            // Pilot evidence showed the animated Spine moved 0.113 world units
            // between the engine Update and LateUpdate phases, and inheriting its
            // full quaternion rolled the humanoid root by about 161 degrees every
            // frame. Keep mechanics in a fixed authoritative-root child. The
            // Horse pose adapter separately projects its pelvis from the current
            // animated Chest after animation; bone motion never reaches entity
            // position, LoS, reach, heading, selection or navigation.
            var sourceOffset = supportedProfile.UsesDiagnosticMammothOffsets
                ? new Vector3(settings.RiderOffsetX, settings.RiderOffsetY, settings.RiderOffsetZ)
                : ToUnity(supportedProfile.SourceAnchorOffset);
            var riderEuler = supportedProfile.UsesDiagnosticMammothOffsets
                ? new Vector3(0f, settings.RiderYawDegrees, 0f)
                : ToUnity(supportedProfile.RiderEulerOffset);
            var desiredWorldPosition = sourceAnchor.TransformPoint(sourceOffset);
            positionAnchorObject = new GameObject("KMC_RiderPositionAnchor");
            positionAnchorObject.hideFlags = HideFlags.HideAndDontSave;
            positionAnchor = positionAnchorObject.transform;
            positionAnchor.SetParent(mountView.transform, false);
            // A bareback seat (the stock companions) takes nothing from the animated bone here: its anchor starts at the declared
            // seat on the mount root's own frame, and ConfigureBarebackSeat lowers it by the rider's own standing height.
            // A declared resting place (Horse, Riding Dog, Mammoth) stands in for the bone; the offsets from the bone stay as they were.
            positionAnchor.localPosition = supportedProfile.Bareback != null
                ? ToUnity(supportedProfile.Bareback.MechanicsSeat)
                : supportedProfile.RestingSeat is PoseVector3 resting
                ? ToUnity(resting) + (mountView.transform.InverseTransformPoint(desiredWorldPosition) - mountView.transform.InverseTransformPoint(sourceAnchor.position)) +
                    ToUnity(supportedProfile.MountRootPositionOffset)
                : mountView.transform.InverseTransformPoint(desiredWorldPosition) + ToUnity(supportedProfile.MountRootPositionOffset);
            positionAnchor.localRotation = Quaternion.identity;
            // Where the anchor undoes the mount's scale, it stands at the world's own scale from the first frame. Under an anchor that
            // carried an already enlarged mount's scale, the rider's own local scale became its inverse, and a Small rider's rig check
            // read that as another body and ended the pair.
            var enlarged = mountView.transform.lossyScale;
            // An animal that is already larger than usual: the rider starts where they would be after it had grown under them.
            var ordinaryAnchor = positionAnchor.localPosition;
            if (supportedProfile.GrownBack != null)
                positionAnchor.localPosition = MountedRiderPoseAdapter.GrownAnchor(ordinaryAnchor, supportedProfile.GrownBack, supportedProfile.UsesAnimatedSaddle,
                    GrownMountSeat.Of(enlarged.y, supportedProfile.OrdinaryMountScale), enlarged.y);
            positionAnchor.localScale = supportedProfile.Bareback != null || supportedProfile.SmallRiderBody != null || supportedProfile.GrownBack != null
                ? ToUnity(MountScaleCompensation.AnchorScale(new PoseVector3(1f, 1f, 1f), new PoseVector3(enlarged.x, enlarged.y, enlarged.z)))
                : Vector3.one;
            // Lowered by the rider's own standing height before the rider is moved onto it, so its root and entity
            // position are written once. ConfigureBarebackSeat places the same point again from the same lengths.
            if (supportedProfile.Bareback != null)
                MountedRiderPoseAdapter.TryPlaceBarebackAnchor(riderView, supportedProfile.RiderPoseProfile, supportedProfile.Bareback, mountView.transform, positionAnchor);

            ObserveAttachmentBoundary("acquire-before");
            try { riderAttachmentLease.Acquire(riderView.transform, positionAnchor); }
            catch { ObserveAttachmentBoundary("acquire-failed"); throw; }
            ObserveAttachmentBoundary("acquire-after");
            MountViewParts.Joined(mountView, riderView);
            riderOverride.Configure(
                mount,
                positionAnchor,
                Vector3.zero,
                riderEuler);
            poseAdapter = riderView.gameObject.AddComponent<MountedRiderPoseAdapter>();
            poseComponentOwned = true;
            poseBaselineRestoreVerified = false;
            poseAdapter.Configure(riderView, supportedProfile.RiderPoseProfile);
            if (supportedProfile.GrownBack != null)
                poseAdapter.FollowMountSize(mountView.transform, positionAnchor, ordinaryAnchor, supportedProfile.GrownBack, supportedProfile.OrdinaryMountScale,
                    supportedProfile.UsesAnimatedSaddle, supportedProfile.SmallRiderBody == null);
            if (supportedProfile.Bareback != null)
            {
                poseAdapter.ConfigureBarebackSeat(mountView.transform, sourceAnchor, supportedProfile.Bareback, positionAnchor,
                    supportedProfile.SmallRiderBody != null);
            }
            else if (supportedProfile.UsesAnimatedSaddle)
            {
                // MMR-01 (review R1-F12): the attachment and settled seat samples are logged on every successful attachment.
                var calibrationRider = rider?.UniqueId;
                var calibratedAdapter = poseAdapter;
                poseAdapter.SeatCalibrationNotice = (phase, observed, applied, frames, seconds, anchorFromSource) =>
                    logger.Info(AnimatedSaddleCalibration.FormatNotice(phase, calibrationRider, observed, applied, calibratedAdapter.AppliedSeatCorrection, frames,
                        seconds, anchorFromSource));
                // Review R5-F3: the adapter normalizes the seat by the rider position anchor this attachment placed.
                poseAdapter.ConfigureAnimatedSaddle(mountView.transform, sourceAnchor,
                    ToUnity(supportedProfile.AnimatedSeatCorrection), supportedProfile.SmallRiderBody != null,
                    supportedProfile.SettlesSeatFromIdlePose, positionAnchor,
                    supportedProfile.RestingSeat is PoseVector3 rest ? ToUnity(rest) : (Vector3?)null);
                if (supportedProfile.OutgrownSaddle != null) poseAdapter.LayLegsOverSaddle(supportedProfile.OutgrownSaddle);
                if (supportedProfile.SmallRiderBody != null && supportedProfile.GrownBack == null)
                {
                    poseAdapter.CompensateMountScale(positionAnchor);
                }
            }
            // A dwarf on the Horse or the Mammoth sits on the animal's measured back. Whether the rider has short legs is read from the
            // live rig every frame, because the game can finish the skeleton after the attachment.
            if (supportedProfile.ShortLegSeat != null)
            {
                var shortLegBone = FindTransform(mountView.transform, supportedProfile.ShortLegSeat.AnchorBoneName);
                if (shortLegBone != null) poseAdapter.ConfigureShortLegSeat(mountView.transform, shortLegBone, supportedProfile.ShortLegSeat);
                else logger.Warning("The " + supportedProfile.DisplayName + " view has no " + supportedProfile.ShortLegSeat.AnchorBoneName +
                    " bone; a rider with short legs keeps the ordinary seat.");
            }
            // Every seat poses the legs, so every rider on every mount needs the native merge repair: the female doll of any race
            // leaves its right leg on the first merged bone, hanging inside the animal. It finds nothing to do on a whole rig.
            smallRiderRig = new SmallRiderRigCompletion(riderView.CharacterAvatar, logger);
            presentationConfigured = true;
            logger.Info("Rider presentation attached through an owned " + supportedProfile.DisplayName +
                "-root mechanics lease and exact " + supportedProfile.RiderPoseProfile.Id + " procedural pose profile; animatedSeat=" +
                supportedProfile.UsesAnimatedSaddle + "; barebackSeat=" + (supportedProfile.Bareback != null) + ".");
        }

        internal bool ReassertMountAiLeaseAfterNativeTurnBasedExit()
        {
            return ReassertOwnedMountAiLease();
        }

        private bool ReassertOwnedMountAiLease()
        {
            if (!mountAiLeaseOwned || mount == null)
            {
                return false;
            }

            mount.IsAIEnabled = false;
            return !(bool)MammothAiBackingField.GetValue(mount);
        }

        public void RestorePresentation(MountedPair pair)
        {
            Exception first = null;
            smallRiderRig?.Dispose();
            smallRiderRig = null;
            try
            {
                ReleaseReplacementRiderViewFromOwnedAnchor();
            }
            catch (Exception exception)
            {
                first = first ?? exception;
            }
            try
            {
                // Return the bones to their animation baseline before the rider
                // leaves the carrier, but keep the deconfigured component owned until
                // the attachment and its sibling slot verify. A failed restoration
                // then retries against this exact component; Deconfigure is
                // idempotent. A component destroyed after verification holds no pose.
                if (poseComponentOwned)
                {
                    if (poseAdapter != null)
                    {
                        poseAdapter.Deconfigure();
                        if (poseAdapter.HasPoseResidue || !poseAdapter.BaselineRestoreVerified)
                        {
                            throw new InvalidOperationException("Owned rider pose adapter retained bone state after deconfiguration.");
                        }
                        poseBaselineRestoreVerified = true;
                    }
                    else if (!poseBaselineRestoreVerified)
                    {
                        throw new InvalidOperationException("Owned rider pose adapter was destroyed before baseline restoration could be verified.");
                    }
                }
            }
            catch (Exception exception)
            {
                first = first ?? exception;
            }

            if (!poseComponentOwned || poseBaselineRestoreVerified)
            {
                try
                {
                    if (riderOverride != null)
                    {
                        riderOverride.Deconfigure();
                    }
                }
                catch (Exception exception)
                {
                    first = first ?? exception;
                }

                try
                {
                    var observeRestore = riderAttachmentLease.IsAcquired;
                    // The rider can grow or shrink while seated. Only the completed attachment on this same view
                    // has a scale-neutral anchor. Rollback, view replacement and unrelated changes keep the snapshot.
                    if (observeRestore && presentationConfigured && riderView != null && rider?.View == riderView &&
                        positionAnchor != null &&
                        riderAttachmentLease.OriginalParent != null && Vector3.Distance(riderAttachmentLease.OriginalParent.lossyScale, Vector3.one) < 0.0001f)
                    {
                        var before = riderAttachmentLease.OriginalLocalScale;
                        var now = riderView.transform.localScale;
                        if (MountScaleCompensation.IsUniformResize(new PoseVector3(before.x, before.y, before.z), new PoseVector3(now.x, now.y, now.z)))
                            riderAttachmentLease.TryRetainLocalScale(Vector3.Distance(before, now) <= 0.0001f ? before : now);
                    }
                    if (observeRestore) ObserveAttachmentBoundary("restore-before");
                    try { riderAttachmentLease.Restore(); }
                    catch { if (observeRestore) ObserveAttachmentBoundary("restore-failed"); throw; }
                    if (observeRestore) ObserveAttachmentBoundary("restore-after");
                    // Appearance only: it neither holds up nor fails the parting.
                    if (observeRestore) try { MountViewParts.Parted(mountView, rider?.View ?? riderView); } catch (Exception exception) { logger.Warning("The mount's view could not make its lists anew: " + exception.Message); }
                    if (observeRestore && riderAttachmentLease.LastRestoreUsedCapturedOrdinal)
                    {
                        logger.Warning("Rider view returned to its parent by its captured sibling ordinal because its slot reservation was lost.");
                    }
                }
                catch (Exception exception)
                {
                    first = first ?? exception;
                }
            }

            if (!AttachmentLeaseCustodyRetained && poseComponentOwned && poseBaselineRestoreVerified)
            {
                try
                {
                    // Only a verified attachment and slot release the pose component.
                    if (poseAdapter != null)
                    {
                        UnityEngine.Object.Destroy(poseAdapter);
                    }
                    poseComponentOwned = false;
                    poseAdapter = null;
                }
                catch (Exception exception)
                {
                    first = first ?? exception;
                }
            }

            // Never destroy an attachment parent while a failed lease may still
            // own a rider beneath it. A coordinator retry will repeat restoration.
            if (!poseComponentOwned && poseAdapter == null && !AttachmentLeaseCustodyRetained)
            {
                try
                {
                    if (positionAnchorObject != null)
                    {
                        if (riderView != null && riderView.transform.parent == positionAnchor)
                        {
                            throw new InvalidOperationException("Refusing to destroy an owned attachment anchor while the rider remains parented beneath it.");
                        }
                        // A native object can adopt the owned anchor (an item familiar's TeleportToMaster copies the
                        // rider view's parent). It is not ours: it keeps its world pose under the rider's restored
                        // parent and is never destroyed with the anchor.
                        var adoptiveParent = riderView != null ? riderView.transform.parent : positionAnchor.parent?.parent;
                        for (var child = positionAnchor.childCount - 1; child >= 0; child--)
                            positionAnchor.GetChild(child).SetParent(adoptiveParent, true);
                        positionAnchor.SetParent(null, true);
                        UnityEngine.Object.Destroy(positionAnchorObject);
                    }
                    positionAnchor = null;
                    positionAnchorObject = null;
                    sourceAnchor = null;
                }
                catch (Exception exception)
                {
                    first = first ?? exception;
                }
            }

            if (first != null || AttachmentLeaseCustodyRetained || positionAnchorObject != null || positionAnchor != null ||
                poseAdapter != null || poseComponentOwned)
            {
                throw new InvalidOperationException("Best-effort rider presentation restoration retained attachment residue.", first);
            }

            presentationConfigured = false;
            // MountedRelationshipCoordinator always invokes this presentation
            // restoration before RestoreMovementAuthority. Therefore the rider is
            // detached and its captured world pose is verified before the stock
            // agent/avoidance lease is restored and nav-safe dismount placement is
            // attempted.
            TryReleasePreparedReferences();
        }

        private void ObserveAttachmentBoundary(string phase)
        {
            if (!SixPairAttachmentObservation.IsActive) return;
            // Even Unity object lookup failure is observational only.
            try
            {
                SixPairAttachmentObservation.Record(phase, rider?.UniqueId, riderView == null ? null : riderView.transform,
                    riderAttachmentLease.OriginalParent, riderAttachmentLease.OriginalSiblingIndex, positionAnchor);
            }
            catch { }
        }

        public void RestoreMovementAuthority(MountedPair pair, CleanupTrigger trigger)
        {
            if (AttachmentLeaseCustodyRetained || positionAnchorObject != null || positionAnchor != null || poseAdapter != null || poseComponentOwned)
            {
                // The coordinator performs best-effort cleanup even after a
                // presentation failure. Do not re-enable the rider nav agent or
                // place the logical rider while its view may still be parented
                // under the owned carrier. Both coordinator residue flags remain
                // set, and its ordinary retry must first restore presentation.
                throw new InvalidOperationException("Movement authority cannot be restored while the rider presentation attachment retains residue: " + PresentationAttachmentRiskState + ".");
            }

            Exception first = null;
            try
            {
                // PR #70 R12-F4 (round 16): a mount successor the pair does not own keeps its command and motion (PreservesMountSuccessor). The
                // rider's own movement is still stopped: it is placed beside the mount below, and its agent, avoidance, rotation and override
                // leases are the ones released here. The mount's AI lease below writes only its captured AI flag (no command or path).
                // Round 18 (R16-F1): both decisions are made before anything is interrupted; with an unowned live command only the pair's own
                // commands are interrupted, and the view is not stopped while an unowned command holds the mount's motion.
                var preserveMountSuccessor = PreservesMountSuccessor(trigger);
                var unownedLive = MountHoldsUnownedCommand(trigger);
                if (unownedLive) InterruptOwnedMountCommands();
                else mount?.Commands?.InterruptMove();
                rider?.Commands?.InterruptMove();
                if (mountView != null && !preserveMountSuccessor) { mountView.StopMoving(); }
                if (riderView != null) { riderView.StopMoving(); }
                if (preserveMountSuccessor) PreservedMountSuccessorCount++;
            }
            catch (Exception exception)
            {
                first = exception;
            }

            try
            {
                if (mountAiLeaseOwned)
                {
                    if (mount == null)
                    {
                        throw new InvalidOperationException("Mount disappeared before its AI lease could be restored.");
                    }
                    mount.IsAIEnabled = mountAiBackingWasEnabled;
                    if ((bool)MammothAiBackingField.GetValue(mount) != mountAiBackingWasEnabled)
                    {
                        throw new InvalidOperationException("Mount AI backing state did not return to its captured value.");
                    }
                    mountAiLeaseOwned = false;
                }
            }
            catch (Exception exception)
            {
                first = first ?? exception;
            }

            try
            {
                if (riderOverride == null)
                {
                    overrideInstalled = false;
                    overrideComponentOwned = false;
                }
                else if (overrideInstalled && riderView != null && riderView.AgentOverride == riderOverride)
                {
                    riderView.AgentOverride = null;
                    // UnitEntityView's setter destroys the prior component. Unity's
                    // destroyed-object equality makes that retained reference compare
                    // equal to null, so the postcondition must inspect the property,
                    // not compare it with the now-destroyed owned reference.
                    if (riderView.AgentOverride != null)
                    {
                        throw new InvalidOperationException("Owned rider AgentOverride remained installed after clear.");
                    }
                    overrideInstalled = false;
                    overrideComponentOwned = false;
                }
                else if (overrideInstalled && (riderView == null || riderView.AgentOverride == null))
                {
                    overrideInstalled = false;
                    overrideComponentOwned = false;
                }
                else if (overrideInstalled)
                {
                    throw new InvalidOperationException("Rider AgentOverride ownership changed before cleanup.");
                }

                if (!overrideInstalled && overrideComponentOwned && riderOverride != null)
                {
                    UnityEngine.Object.Destroy(riderOverride);
                    overrideComponentOwned = false;
                }
            }
            catch (Exception exception)
            {
                first = first ?? exception;
            }

            try
            {
                if (riderForbidRotationLeaseOwned)
                {
                    if (riderView == null)
                    {
                        throw new InvalidOperationException("Rider view was destroyed before its rotation lease could be restored.");
                    }
                    riderView.ForbidRotation = riderForbidRotationWasEnabled;
                    if (riderView.ForbidRotation != riderForbidRotationWasEnabled)
                    {
                        throw new InvalidOperationException("Rider ForbidRotation did not return to its captured value.");
                    }
                    riderForbidRotationLeaseOwned = false;
                }
            }
            catch (Exception exception)
            {
                first = first ?? exception;
            }

            try
            {
                if (riderStockAgent != null)
                {
                    riderStockAgent.enabled = riderStockAgentWasEnabled;
                }
            }
            catch (Exception exception)
            {
                first = first ?? exception;
            }

            try
            {
                if (avoidanceLeaseOwned)
                {
                    if (riderStockAgent != null)
                    {
                        // AvoidanceDisabled is backed by a CountingGuard. Release
                        // exactly the single KMC lease; assigning a captured true
                        // value would acquire a second lease instead of restoring.
                        riderStockAgent.AvoidanceDisabled = false;
                        // A successful setter call is the exact KMC lease release.
                        // The effective getter also reports true whenever Owlcat's
                        // unit state is unconscious, independently of CountingGuard.
                        // Clear KMC ownership before validating that combined stock
                        // contract so a later cleanup retry can never release twice.
                        avoidanceLeaseOwned = false;
                        var riderIsConscious = rider == null || rider.Descriptor.State.IsConscious;
                        if (!AvoidanceRestorationExpectation.Matches(
                            riderAvoidanceWasDisabled,
                            riderIsConscious,
                            riderStockAgent.AvoidanceDisabled))
                        {
                            throw new InvalidOperationException("Rider avoidance state did not match the captured lease state plus native consciousness after releasing the KMC lease.");
                        }
                    }
                    else
                    {
                        avoidanceLeaseOwned = false;
                    }
                }
            }
            catch (Exception exception)
            {
                first = first ?? exception;
            }

            try
            {
                if (ShouldPlaceRiderAfterCleanup(trigger) && rider != null && mount != null && riderView != null && mountView != null)
                {
                    var radius = Math.Max(rider.Corpulence, mount.Corpulence) + 0.25f;
                    if (global::AstarPath.active != null)
                    {
                        rider.Translocate(SetDownPlace.Beside(mount, rider, 2, radius), mount.Orientation);
                    }
                    else
                    {
                        var side = Quaternion.Euler(0f, mount.Orientation, 0f) * Vector3.right * radius;
                        rider.Translocate(mount.Position + side, mount.Orientation);
                    }
                }
                else if (ShouldPlaceRiderAfterCleanup(trigger) && rider != null && riderView != null)
                {
                    rider.Translocate(preMountRiderPosition, preMountRiderOrientation);
                }
            }
            catch (Exception exception)
            {
                first = first ?? exception;
            }

            if (first != null)
            {
                throw new InvalidOperationException("Best-effort movement-authority restoration encountered residue.", first);
            }

            movementAuthorityConfigured = false;
            riderOverride = null;
            riderStockAgent = null;
            TryReleasePreparedReferences();
        }

        public void CancelMountMovement()
        {
            mount?.Commands?.InterruptMove();
            mountView?.StopMoving();
        }

        // PR #70 R12-F4 (round 16): the combat owner's mod-disable cancellation. A mount successor the pair does not own keeps its command and
        // motion (PreservesMountSuccessor); every other approaching mount command is still interrupted as InterruptMove would. Any other
        // trigger is the ordinary CancelMountMovement.
        public void CancelMountMovement(CleanupTrigger trigger)
        {
            var successor = MountSuccessor(trigger);
            if (!MountHoldsUnownedCommand(trigger)) { CancelMountMovement(); return; }
            // Round 18 (R16-F1): an unowned live command is on the mount: only the pair's own movement commands are interrupted; the view is
            // stopped only when no unowned command holds the mount's motion.
            InterruptOwnedMountCommands();
            if (successor == null) mountView?.StopMoving();
            else PreservedMountSuccessorCount++;
        }

        public void ClearPreparedPairWhenUnmounted()
        {
            if (!movementAuthorityConfigured && !presentationConfigured && !mountAiLeaseOwned && !avoidanceLeaseOwned && !riderForbidRotationLeaseOwned && !overrideInstalled && !overrideComponentOwned &&
                !AttachmentLeaseCustodyRetained && positionAnchorObject == null && positionAnchor == null && poseAdapter == null && !poseComponentOwned)
            {
                TryReleasePreparedReferences();
            }
        }

        private void TryReleasePreparedReferences()
        {
            if (movementAuthorityConfigured || presentationConfigured || mountAiLeaseOwned || avoidanceLeaseOwned || riderForbidRotationLeaseOwned || overrideInstalled || overrideComponentOwned ||
                AttachmentLeaseCustodyRetained || positionAnchorObject != null || positionAnchor != null || poseAdapter != null || poseComponentOwned)
            {
                return;
            }

            riderOverride = null;
            riderStockAgent = null;
            riderView = null;
            mountView = null;
            rider = null;
            mount = null;
            supportedProfile = null;
        }

        internal bool IsExactCapturedView(UnitEntityData unit)
        {
            if (unit == null)
            {
                return false;
            }
            if (unit == rider)
            {
                return unit.View == riderView;
            }
            return unit == mount && unit.View == mountView;
        }

        internal bool HasRiderViewReplacement => rider != null && riderView != null && rider.View != null && rider.View != riderView;

        internal bool IsChangedViewChildOfOwnedAnchor(UnitEntityData unit)
        {
            return unit != null && unit == rider && unit.View != null &&
                unit.View != riderView && positionAnchor != null &&
                unit.View.transform.parent == positionAnchor;
        }

        internal string CapturePresentationObservation(bool includeUiOwnership = true)
        {
            var currentRiderView = rider?.View;
            var currentMountView = mount?.View;
            var selection = Kingmaker.UI.Selection.SelectionManager.Instance?.SelectedUnits;
            var riderSelected = rider != null && selection != null && selection.Count == 1 && selection[0] == rider;
            return "mode=" + (Game.Instance == null ? "unavailable" : Game.Instance.CurrentMode.ToString()) +
                ";turnBased=" + TurnBased.Controllers.CombatController.IsInTurnBasedCombat() +
                ";riderViewExact=" + (currentRiderView != null && currentRiderView == riderView) +
                ";riderViewActiveSelf=" + (currentRiderView != null && currentRiderView.gameObject.activeSelf) +
                ";riderViewActiveInHierarchy=" + (currentRiderView != null && currentRiderView.gameObject.activeInHierarchy) +
                ";riderParent=" + (currentRiderView?.transform.parent == null ? "<root>" : currentRiderView.transform.parent.name) +
                ";riderSibling=" + (currentRiderView == null ? -1 : currentRiderView.transform.GetSiblingIndex()) +
                ";riderRendererCount=" + CountRenderers(currentRiderView) +
                ";riderEnabledRendererCount=" + CountEnabledRenderers(currentRiderView) +
                ";mountViewExact=" + (currentMountView != null && currentMountView == mountView) +
                ";mountViewActiveSelf=" + (currentMountView != null && currentMountView.gameObject.activeSelf) +
                ";mountViewActiveInHierarchy=" + (currentMountView != null && currentMountView.gameObject.activeInHierarchy) +
                ";poseLease=" + (poseAdapter != null && poseAdapter.IsConfigured) +
                ";animatedSeatSamples=" + (poseAdapter?.AnimatedSaddleSampleCount ?? 0) +
                ";animatedSeatObservedResidual=" + (poseAdapter?.ObserveCurrentAnimatedSeatResidual()?.ToString("R") ?? "<unavailable>") +
                ";animatedSeatWriteResidual=" + (poseAdapter?.MaximumAnimatedSeatError ?? 0d).ToString("R") +
                ";animatedSeatWorld=" + (poseAdapter?.LastAnimatedSeatPosition.ToString("F4") ?? "<none>") +
                ";seatGeometry={" + (poseAdapter?.ObserveSeatGeometry() ?? "unavailable") + "}" +
                // PR-3 review R1-F4: only what this adapter measured or applied (none, fixed basis, attachment, provisional/settled).
                ";seatCalibration=" + MountedRiderPoseAdapter.FormatSeatCalibration(poseAdapter) +
                ";attachmentLease=" + riderAttachmentLease.IsAcquired +
                ";replacementReleased=" + replacementRiderViewReleaseVerified +
                ";riderSelected=" + riderSelected +
                ";observationScope=" + (includeUiOwnership ? "full-ui" : "mode-lightweight") +
                (includeUiOwnership ? ";" + CaptureUiOwnershipObservation() : string.Empty);
        }

        private string CaptureUiOwnershipObservation()
        {
            try
            {
                var actionBar = ActionBarManager.Instance;
                var actionBarOwnerField = typeof(ActionBarManager).GetField(
                    "m_Selected",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var actionBarOwner = actionBar == null || actionBarOwnerField == null
                    ? null
                    : actionBarOwnerField.GetValue(actionBar) as UnitEntityData;

                var portraitOwnerField = typeof(GroupCharacterPortraitController).GetField(
                    "m_Unit",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var portraitSelectionField = typeof(GroupCharacterPortraitController).GetField(
                    "m_SelectionSprite",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var portraitFrameField = typeof(GroupCharacterPortraitController).GetField(
                    "Frame",
                    BindingFlags.Instance | BindingFlags.Public);
                var portraitCount = 0;
                var portraitActiveOwnerCount = 0;
                var portraitActive = false;
                var portraitSelected = false;
                foreach (var candidate in Resources.FindObjectsOfTypeAll<GroupCharacterPortraitController>())
                {
                    if (candidate == null || portraitOwnerField == null || portraitOwnerField.GetValue(candidate) != rider)
                    {
                        continue;
                    }
                    portraitCount++;
                    if (candidate.gameObject.activeInHierarchy)
                    {
                        portraitActiveOwnerCount++;
                        portraitActive = true;
                    }
                    var selectedSprite = portraitSelectionField?.GetValue(candidate) as Sprite;
                    var frame = portraitFrameField?.GetValue(candidate) as Component;
                    var currentSprite = frame?.GetType().GetProperty(
                        "sprite",
                        BindingFlags.Instance | BindingFlags.Public)?.GetValue(frame, null) as Sprite;
                    portraitSelected |= candidate.gameObject.activeInHierarchy &&
                        selectedSprite != null && currentSprite == selectedSprite;
                }

                var follower = Game.Instance?.CameraController?.Follower;
                var followerType = follower?.GetType();
                var cameraOnField = followerType?.GetField("m_IsOn", BindingFlags.Instance | BindingFlags.NonPublic);
                var cameraUnitField = followerType?.GetField("m_Unit", BindingFlags.Instance | BindingFlags.NonPublic);
                var cameraOn = cameraOnField != null && (bool)cameraOnField.GetValue(follower);
                var cameraUnit = cameraUnitField?.GetValue(follower) as UnitEntityData;
                var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
                var pointer = Game.Instance?.DefaultPointerController;
                var selected = SelectionManager.Instance?.SelectedUnits;
                var selectedUnit = selected != null && selected.Count == 1 ? selected[0] : null;

                return "actionBarOwner=" + (actionBarOwner?.UniqueId ?? "<none>") +
                    ";actionBarActive=" + (actionBar != null && actionBar.isActiveAndEnabled && actionBar.gameObject.activeInHierarchy) +
                    ";actionBarEnabled=" + (actionBar != null && actionBar.enabled) +
                    ";actionBarActiveSelf=" + (actionBar != null && actionBar.gameObject.activeSelf) +
                    ";actionBarActiveInHierarchy=" + (actionBar != null && actionBar.gameObject.activeInHierarchy) +
                    ";actionBarReactiveActive=" + ReactiveBooleanValueReader.Read(actionBar, "Active") +
                    ";actionBarCanUseAbilities=" + ReactiveBooleanValueReader.Read(actionBar, "CanUseAbilities") +
                    ";actionBarSectionShown=" + (actionBar != null && actionBar.UISection != null && actionBar.UISection.IsShowed) +
                    ";portraitOwnerCount=" + portraitCount +
                    ";portraitActiveOwnerCount=" + portraitActiveOwnerCount +
                    ";portraitActive=" + portraitActive +
                    ";portraitSelected=" + portraitSelected +
                    ";cameraOn=" + cameraOn +
                    ";cameraOwner=" + (cameraUnit?.UniqueId ?? "<none>") +
                    ";selectedUnit=" + (selectedUnit?.UniqueId ?? "<none>") +
                    ";turnUnit=" + (turn?.Unit?.UniqueId ?? "<none>") +
                    ";turnStatus=" + (turn == null ? "<none>" : turn.Status.ToString()) +
                    ";turnUnitDirectlyControllable=" + (turn?.Unit != null && turn.Unit.IsDirectlyControllable) +
                    ";turnCanMove=" + (turn != null && turn.CanMove) +
                    ";turnCanEndNoActing=" + (turn != null && turn.CanEndTurnAndNoActing()) +
                    ";pointerInGui=" + Kingmaker.Controllers.Clicks.PointerController.InGui +
                    ";pointerControllerAvailable=" + (Game.Instance?.ClickEventsController != null) +
                    ";pointerMode=" + (pointer == null ? "<none>" : pointer.Mode.ToString()) +
                    ";riderCommands=" + (rider?.Commands == null ? -1 : rider.Commands.Raw.Count(command => command != null)) +
                    ";mountCommands=" + (mount?.Commands == null ? -1 : mount.Commands.Raw.Count(command => command != null)) +
                    ";riderAiEnabled=" + (rider != null && rider.IsAIEnabled) +
                    ";mountAiEnabled=" + (mount != null && mount.IsAIEnabled);
            }
            catch (Exception exception)
            {
                return "uiOwnershipObservationError=" + exception.GetType().Name;
            }
        }

        private void ReleaseReplacementRiderViewFromOwnedAnchor()
        {
            var replacement = rider?.View;
            if (replacement == null || replacement == riderView || positionAnchor == null ||
                replacement.transform.parent != positionAnchor)
            {
                return;
            }

            var transform = replacement.transform;
            var activeSelf = replacement.gameObject.activeSelf;
            var worldPosition = transform.position;
            var worldRotation = transform.rotation;
            var worldScale = transform.lossyScale;
            if (!riderAttachmentLease.ReleaseInheritedReplacement(transform) ||
                transform.parent != riderAttachmentLease.OriginalParent ||
                Vector3.Distance(transform.position, worldPosition) > 0.0001f ||
                Quaternion.Angle(transform.rotation, worldRotation) > 0.01f ||
                Vector3.Distance(transform.lossyScale, worldScale) > 0.0001f ||
                replacement.gameObject.activeSelf != activeSelf)
            {
                throw new InvalidOperationException("Replacement rider view did not leave the owned attachment anchor without transform or visibility mutation.");
            }
            replacementRiderViewReleaseVerified = true;
            logger.Info("Released the stock replacement rider view from the owned mounted anchor before presentation cleanup.");
        }

        private static int CountRenderers(UnitEntityView view)
        {
            return view == null ? 0 : view.GetComponentsInChildren<Renderer>(true).Length;
        }

        private static int CountEnabledRenderers(UnitEntityView view)
        {
            if (view == null)
            {
                return 0;
            }
            var count = 0;
            foreach (var renderer in view.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer != null && renderer.enabled)
                {
                    count++;
                }
            }
            return count;
        }

        private void RequirePreparedPair(MountedPair pair)
        {
            if (pair == null || rider == null || mount == null || !string.Equals(pair.RiderId, rider.UniqueId, StringComparison.Ordinal) || !string.Equals(pair.MountId, mount.UniqueId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Runtime pair does not match the validated domain pair.");
            }
        }

        private static Transform FindTransform(Transform current, string exactName)
        {
            if (current == null)
            {
                return null;
            }

            if (string.Equals(current.name, exactName, StringComparison.Ordinal))
            {
                return current;
            }

            for (var index = 0; index < current.childCount; index++)
            {
                var found = FindTransform(current.GetChild(index), exactName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static bool IsSafeMovementMode(GameModeType mode)
        {
            return MountedGameModePolicy.CanAdmitMountedAction(mode.ToString());
        }

        private static Vector3 ToUnity(PoseVector3 value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }

        private static FieldInfo ResolveMammothAiBackingField()
        {
            var field = typeof(UnitEntityData).GetField("m_AiEnabled", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null || field.MetadataToken != MammothAiBackingFieldToken || field.FieldType != typeof(bool))
            {
                throw new MissingFieldException(typeof(UnitEntityData).FullName, "m_AiEnabled exact token " + MammothAiBackingFieldToken.ToString("X8"));
            }
            return field;
        }

        // Native gives the view of every unit it creates a parent, its root of dynamic objects (EntityCreationController, LevelUpController).
        // It leaves that out where it rebuilds one: for a retrained unit and after a change of area. Such a view is a root of the scene that
        // was active then, often a lighting scene, which the next time of day discards with all that stands in it; and the game's player keeps
        // no order of scene roots in which a place could be held. Before the pair is joined it gets the parent native left out.
        private static void PlaceUnderNativeRoot(UnitEntityView view)
        {
            if (view.transform.parent != null) return;
            var root = Game.Instance?.DynamicRoot;
            if (root == null) throw new InvalidOperationException("A unit's view has no parent, and the area has no root to place it under.");
            view.transform.SetParent(root, true);
        }

        // Native views live under the dynamic or cross-area root; a parentless
        // view is held in its scene's root list, which is its exact container.
        private static object SiblingContainer(Transform transform)
        {
            var parent = transform.parent;
            return parent != null ? (object)parent : transform.gameObject.scene;
        }

        private static void MoveToSiblingContainer(Transform transform, object container)
        {
            var parent = container as Transform;
            if (parent != null)
            {
                transform.SetParent(parent, true);
                return;
            }
            if (!(container is Scene) || !((Scene)container).IsValid() || !((Scene)container).isLoaded)
            {
                // Refuse before unparenting, so a failed return never strands the
                // node as a root of whichever scene its current hierarchy lives in.
                throw new InvalidOperationException("A sibling container must be a live native parent or a loaded scene.");
            }
            var scene = (Scene)container;
            transform.SetParent(null, true);
            if (transform.gameObject.scene != scene)
            {
                SceneManager.MoveGameObjectToScene(transform.gameObject, scene);
            }
        }

        private static Transform CreateSiblingReservation()
        {
            // Inert slot holder: no components, inactive, never saved or listed.
            var reservation = new GameObject("KMC_RiderSiblingSlot");
            reservation.hideFlags = HideFlags.HideAndDontSave;
            reservation.SetActive(false);
            return reservation.transform;
        }

        private static bool SiblingReservationExists(Transform reservation)
        {
            return reservation != null;
        }

        private static void DestroySiblingReservation(Transform reservation)
        {
            var gameObject = reservation.gameObject;
            // Leave the slot within this call; Unity completes Destroy at frame end.
            if (reservation.parent != null)
            {
                reservation.SetParent(null, false);
            }
            else
            {
                UnityEngine.Object.DontDestroyOnLoad(gameObject);
            }
            UnityEngine.Object.Destroy(gameObject);
        }

        private static bool ShouldPlaceRiderAfterCleanup(CleanupTrigger trigger)
        {
            return trigger != CleanupTrigger.AreaUnloading &&
                trigger != CleanupTrigger.ViewDetached &&
                trigger != CleanupTrigger.ViewReplaced &&
                trigger != CleanupTrigger.LoadRequested &&
                trigger != CleanupTrigger.ProcessTeardown;
        }

        private sealed class BoundedVector3Comparer : IEqualityComparer<Vector3>
        {
            private readonly float maximumDistance;

            public BoundedVector3Comparer(float maximumDistance)
            {
                this.maximumDistance = maximumDistance;
            }

            public bool Equals(Vector3 first, Vector3 second)
            {
                return Vector3.Distance(first, second) <= maximumDistance;
            }

            public int GetHashCode(Vector3 value)
            {
                return 0;
            }
        }

        private sealed class BoundedQuaternionComparer : IEqualityComparer<Quaternion>
        {
            private readonly float maximumAngleDegrees;

            public BoundedQuaternionComparer(float maximumAngleDegrees)
            {
                this.maximumAngleDegrees = maximumAngleDegrees;
            }

            public bool Equals(Quaternion first, Quaternion second)
            {
                return Quaternion.Angle(first, second) <= maximumAngleDegrees;
            }

            public int GetHashCode(Quaternion value)
            {
                return 0;
            }
        }
    }
}
