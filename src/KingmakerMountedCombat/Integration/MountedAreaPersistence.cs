using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Area;
using Kingmaker.EntitySystem.Persistence;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    internal sealed partial class MountedPersistenceService
    {
        private AreaTransfer areaTransfer;
        private AreaTransfer failedAreaTransfer;
        internal int FailedAreaPairCount => failedAreaTransfer?.Pairs?.Length ?? 0;
        private string areaRestoreFailure;
        internal bool AreaTransitionPending => areaTransfer != null;
        internal int AreaSuspensionCount { get; private set; }
        internal int AreaResumeCount { get; private set; }
        internal int AreaRetiredPairCount { get; private set; }
        internal int RefusedAreaTransferCount { get; private set; }

        // Area TRAVEL in the same world (a door, a world-map arrival, a scripted area change): the 0.2.4 terms in their
        // exact order and with the same lazy evaluation; the first refusing term is now named in the log.
        internal bool AdmitChargeAreaTransition()
        {
            string participant = null;
            var refusal = MountedWorldBoundaryAdmissionPolicy.DecideTravel(areaRestoreFailure != null,
                () => HasAreaParticipationObligations(out participant), HasActiveSaveScope, HasSaveAdmissionFence, AnyChargeFence,
                () => DrainWorldCharge("area transition admission"));
            if (refusal == MountedWorldBoundaryRefusal.None) return true;
            RefusedAreaTransferCount++;
            Report("Area change refused: a mounted activation, pending survivor, command, cleanup or save still owns this world boundary.");
            TraceBoundary("Mounted world boundary refused: operation=area-travel; entry=Game.LoadArea(06000CD5, saveInfo=null); reason=" +
                refusal + " (" + MountedWorldBoundaryAdmissionPolicy.Describe(refusal) + ")" + (participant != null ? "; " + participant : "") +
                "; " + BoundaryStateDetail() + ".");
            return false;
        }

        // Save/load repair: Game.LoadGame (06000CE0) admitted this exact descriptor in its prefix and calls the full LoadArea
        // synchronously with it, so the binding is the same object within the same frame. Anything else re-runs the
        // selected-load admission here.
        private WeakReference admittedLoadSave;
        private int admittedLoadFrame = -1;
        internal int SavedWorldReplacementCount { get; private set; }
        internal int RefusedSavedWorldReplacementCount { get; private set; }

        internal void BindAdmittedLoad(SaveInfo save)
        {
            admittedLoadSave = save == null ? null : new WeakReference(save);
            admittedLoadFrame = UnityEngine.Time.frameCount;
        }

        // A saved-world REPLACEMENT through the full LoadArea (saveInfo != null). It never applies the exploration travel
        // guard, and it releases nothing itself (independent review F1/F2): the established load path releases the
        // outgoing world (OnAreaBeginUnloading cleanup, then WrapLoadRoutine, which retires the previous load scope before
        // BeginLoadHousekeeping). Archive workers, a queued save, a charge fence, retained charge cleanup on any pair and
        // the selected archive's own admission still refuse.
        internal bool AdmitSavedWorldReplacement(BlueprintArea area, SaveInfo save)
        {
            var bound = admittedLoadSave != null && ReferenceEquals(admittedLoadSave.Target, save) &&
                admittedLoadFrame == UnityEngine.Time.frameCount;
            admittedLoadSave = null; admittedLoadFrame = -1;
            var game = Game.Instance;
            var detail = "operation=saved-world-replacement; entry=Game.LoadArea(06000CD5, saveInfo); save=" + (save?.Name ?? "none") +
                "; selectedCampaign=" + (save?.GameId ?? "none") + "; selectedArea=" + (save?.Area?.AssetGuidThreadSafe ?? "none") +
                "; outgoingCampaign=" + (game?.Player?.GameId ?? "none") + "; outgoingArea=" +
                (game?.CurrentlyLoadedArea?.AssetGuidThreadSafe ?? "none") + "; admittedByLoadGame=" + bound +
                "; inCombat=" + (game?.Player?.IsInCombat ?? false) + "; turnBased=" + TurnBased.Controllers.CombatController.IsInTurnBasedCombat() +
                "; activation=" + (unifiedTurn.ActivationIdentity ?? "none");
            var before = BoundaryStateDetail();
            var refusal = DecideSavedWorldReplacement(save, bound);
            if (refusal != MountedWorldBoundaryRefusal.None)
            {
                RefusedSavedWorldReplacementCount++;
                TraceBoundary("Mounted world boundary refused: " + detail + "; reason=" + refusal + " (" +
                    MountedWorldBoundaryAdmissionPolicy.Describe(refusal) + "); " + before + "; chargeOwnersAfterDrain=" + RetainedChargeOwnerCount + ".");
                // The selected-load admission reports its own refusal; every other refusal is reported here once.
                if (refusal != MountedWorldBoundaryRefusal.SelectedLoadRefused)
                {
                    var message = "Load canceled: " + MountedWorldBoundaryAdmissionPolicy.Describe(refusal) + "; try again once it finishes.";
                    Report(message);
                    try { Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IWarningNotificationUIHandler>(
                        handler => handler.HandleWarning(message, true)); }
                    catch (Exception error) { logger.Exception("Mounted load warning display failed", error); }
                }
                return false;
            }
            SavedWorldReplacementCount++;
            BeginAreaTransition(area, save, true);
            TraceBoundary("Mounted world boundary admitted: " + detail + "; " + before +
                "; the outgoing mounted world is released by the native unload and load housekeeping.");
            return true;
        }

        // The admission decision itself, free of frame and game-instance reads so the contract probe can drive it over real
        // pair controllers. Every pair's charge custody is drained (not only the primary's, and not only a fenced one);
        // a drain that throws refuses the load rather than letting the native unload begin over unresolved custody.
        private MountedWorldBoundaryRefusal DecideSavedWorldReplacement(SaveInfo save, bool bound) =>
            MountedWorldBoundaryAdmissionPolicy.DecideSavedReplacement(() => bound || CanLoadBeforeWorldReplacement(save),
                HasActiveSaveScope, SaveDraining, HasSaveAdmissionFence, AnyChargeFence,
                () => TryDrainWorldChargeForLoad("saved-world replacement admission"));

        private bool TryDrainWorldChargeForLoad(string reason)
        {
            try { return DrainWorldCharge(reason); }
            catch (Exception error)
            {
                try { logger.Exception("Mounted charge cleanup failed during load admission", error); } catch { }
                return false;
            }
        }

        // Boundary diagnostics never change the boundary decision: the admitted line is written after the transition
        // began, and the logger itself has no exception guard (review of PR #31).
        private void TraceBoundary(string message)
        {
            try { logger.Info(message); } catch { }
        }

        private int RetainedChargeOwnerCount => WorldCombats.Count(c => c.HasChargeOwnership);

        private string BoundaryStateDetail() =>
            "transfer=" + (areaTransfer?.Lifecycle.Describe() ?? "none") + "; restoreFailure=" + (areaRestoreFailure != null) +
            "; saveScope=" + HasActiveSaveScope + "; saveFence=" + HasSaveAdmissionFence + "; saveDraining=" + SaveDraining +
            "; saveSuspended=" + SaveSuspended + "; chargeFence=" + AnyChargeFence + "; chargeOwners=" + RetainedChargeOwnerCount + "; mode=" + (Game.Instance?.CurrentMode.ToString() ?? "none");

        private bool HasAreaParticipationObligations() { string ignored; return HasAreaParticipationObligations(out ignored); }

        // Every participant is still visited (the settlement's side effects are unchanged); the first unsettled one is named.
        private bool HasAreaParticipationObligations(out string first)
        {
            first = null;
            var unsettled = false;
            foreach (var participant in unifiedTurn.SnapshotParticipants)
            {
                var participation = participant.TrySettleExplorationParticipation();
                var shell = controls.HasUnsettledShellFor(participant.Relationship);
                if (participation && !shell) continue;
                unsettled = true;
                if (first != null) continue;
                var relationship = participant.Relationship;
                first = "participant=" + (relationship?.Rider?.UniqueId ?? "none") + "/" + (relationship?.Mount?.UniqueId ?? "none") +
                    "; owner=" + (relationship?.PairOwner?.Id.ToString("N") ?? "none") + ":" + (relationship?.PairOwner?.Generation ?? 0) +
                    "; participationSettled=" + participation + "; controlShellUnsettled=" + shell +
                    "; riderInCombat=" + (relationship?.Rider?.IsInCombat ?? false) + "; mountInCombat=" + (relationship?.Mount?.IsInCombat ?? false) +
                    "; activation=" + (unifiedTurn.ActivationIdentity ?? "none");
            }
            return unsettled;
        }

        // nativeDispatch: true from the admitted full Game.LoadArea (06000CD5) prefix, false from the party-leave event
        // that precedes the native dispatch (Ratnook door repair: the dispatch may instead be a same-area Game.Teleport).
        internal void BeginAreaTransition(BlueprintArea area, SaveInfo saveInfo, bool nativeDispatch, BlueprintAreaEnterPoint enterPoint = null)
        {
            var world = Game.Instance?.Player;
            if (saveInfo != null) { CancelAreaTransition(); DropRetainedIntent("a save is being loaded"); return; }
            // The same unfinished transfer: a full-load dispatch only records its route. A transfer that already attempted
            // restoration is finished, so a newer load of the same area starts its own transfer instead of inheriting it.
            if (areaTransfer != null && areaTransfer.World.Target == world && areaTransfer.AreaId == area?.AssetGuidThreadSafe &&
                !areaTransfer.Lifecycle.ResumeAttempted)
            {
                // Travel-encounter repair (review R3 F5): another dispatch into the same unfinished transfer through a
                // different entrance is not the encounter's single entry any more.
                if (nativeDispatch && areaTransfer.FreshWorldMapTravel &&
                    !string.Equals(areaTransfer.EnterPointId, enterPoint?.AssetGuidThreadSafe, StringComparison.Ordinal))
                {
                    areaTransfer.FreshWorldMapTravel = false;
                    TraceAreaTransfer(areaTransfer, "a superseding dispatch through another entrance; travel evidence withdrawn");
                }
                if (nativeDispatch && areaTransfer.Lifecycle.ObserveFullLoadDispatch()) TraceAreaTransfer(areaTransfer, "full area load dispatched");
                if (nativeDispatch)
                    TraceTravelDeparture(areaTransfer, area, enterPoint, true, areaTransfer.Pairs?.Any(p => p.Carried) == true,
                        areaTransfer.CarriedKind, "a full-load dispatch into transfer " + areaTransfer.Sequence +
                        ", which already began; its evidence stands as decided at its beginning");
                return;
            }
            CancelAreaTransition();
            if (restoreLoad != null && (!restoreLoad.World.NativeCompleted || presentationPending))
            {
                EnsureLoadedPlacement(world);
                FenceAbandonedCombat(); restoreLoad.World.Close(); restoreLoad = null;
                presentationPending = false; restoredActors.Clear(); loaded = null; ClearArchiveRestoration(); loadSequence++;
            }
            if (!Enabled || world == null || area == null) return;
            // Review R2 F9 and R3 F11: every accepted departure, an empty one included, ends the correlation trace of an
            // earlier travel restore.
            ClearFreshTravelTrace();
            if (HasAreaParticipationObligations())
                throw new InvalidOperationException("Area transfer cannot discard retained native participation.");
            var mounted = WorldRelationships.Where(r => r.State == RelationshipState.Mounted).ToArray();
            // Exploration repair (issue 7): intent retained by world-map travel or by a scripted event in this world
            // is carried by the transfer like the pairs mounted at departure; an area change never discards it.
            var carried = retainedIntent != null && ReferenceEquals(retainedIntent.World.Target, world) &&
                retainedIntent.CampaignId == world.GameId ? retainedIntent : null;
            if (retainedIntent != null && carried == null) DropRetainedIntent("the world changed");
            if (mounted.Length == 0 && carried == null)
            {
                TraceTravelDeparture(null, area, enterPoint, nativeDispatch, false, retainedIntentKind, "nothing was mounted or carried; no transfer");
                return;
            }
            if (world.IsInCombat || mounted.Any(r => r.Rider.IsInCombat || r.Mount.IsInCombat))
            {
                TraceTravelDeparture(null, area, enterPoint, nativeDispatch, carried != null, retainedIntentKind,
                    "combat had already begun at departure; no transfer");
                if (carried != null) DropRetainedIntent("combat began");
                return;
            }
            if (SaveDraining || SaveSuspended || HasSaveAdmissionFence)
            {
                TraceTravelDeparture(null, area, enterPoint, nativeDispatch, carried != null, retainedIntentKind,
                    "a mounted save was still owned; no transfer");
                RefusedAreaTransferCount++;
                if (carried != null) DropRetainedIntent("a mounted save is still owned");
                Report("A mounted save is still owned; pairs are not carried across this area change.");
                return;
            }
            var departing = mounted.Select(r => new AreaPair { RiderId = r.Rider.UniqueId, MountId = r.Mount.UniqueId,
                ProfileId = r.Runtime.MountProfileId, OwnerId = r.PairOwner?.Id.ToString("N"),
                Generation = r.PairOwner?.Generation ?? 0, Participation = unifiedTurn.SnapshotParticipants
                    .Single(p => ReferenceEquals(p.Relationship, r)).CaptureParticipation(), RodeMounted = true }).ToArray();
            var departingIds = new HashSet<string>(departing.SelectMany(p => new[] { p.RiderId, p.MountId }), StringComparer.Ordinal);
            var carriedPairs = (carried?.Pairs ?? new AreaPair[0])
                .Where(p => !departingIds.Contains(p.RiderId) && !departingIds.Contains(p.MountId))
                .Select(p => p.CarriedCopy()).ToArray();
            var slots = controls.CapturePersistentSlots();
            // Third owner review: merge live and retained control rows per logical row, never per actor.
            var mergedSlots = MountedRetainedIntentRecord.MergeSlotRows(
                slots.Select(s => new MountedRetainedIntentSlotRecord { ActorId = s.ActorId, Index = s.Index, Kind = s.Kind }),
                (carried?.Slots ?? new SavedMountedSlot[0]).Select(s => new MountedRetainedIntentSlotRecord { ActorId = s.ActorId, Index = s.Index, Kind = s.Kind }))
                .Select(s => new SavedMountedSlot { ActorId = s.ActorId, Index = s.Index, Kind = s.Kind }).ToArray();
            // Travel-encounter repair: the entry of a non-camp world-map encounter into this area, observed on this
            // transfer itself (GlobalMapRules.EnterEncounter loads exactly the encounter's selected entrance while it is
            // current; review R2 F4: another entrance of the same area is not that entry).
            var encounter = world.GlobalMap?.CurrentEncounterData;
            var freshWorldMapTravel = MountedTravelEncounterPolicy.DepartsFreshWorldMapTravel(IsWorldMapArea(Game.Instance.CurrentlyLoadedArea),
                carried != null, retainedIntentKind, encounter != null, nativeDispatch && IsEncounterEntrance(encounter, area, enterPoint, out _),
                encounter?.RestStatus != null, Game.Instance.IsModeActive(Kingmaker.GameModes.GameModeType.Rest));
            areaTransfer = new AreaTransfer {
                Lifecycle = new MountedAreaTransferLifecycle(nativeDispatch ? MountedAreaTransferRoute.FullLoad : MountedAreaTransferRoute.Requested),
                Sequence = ++areaTransferSequence, DepartureAreaId = Game.Instance.CurrentlyLoadedArea?.AssetGuidThreadSafe,
                EnterPointId = enterPoint?.AssetGuidThreadSafe,
                World = new WeakReference(world), CampaignId = world.GameId, AreaId = area.AssetGuidThreadSafe,
                Pairs = departing.Concat(carriedPairs).ToArray(),
                TurnBased = TurnBased.Controllers.CombatController.IsInTurnBasedCombat(),
                Slots = mergedSlots,
                NonPhysicalDestination = NonPhysicalDestination(area),
                CarriedKind = carried != null ? retainedIntentKind : MountedRetainedIntentKind.WorldMapTravel,
                FreshWorldMapTravel = freshWorldMapTravel
            };
            TraceTravelDeparture(areaTransfer, area, enterPoint, nativeDispatch, carried != null, areaTransfer.CarriedKind, null);
            if (carried != null) { retainedIntent = null; ResetRetainedSettle(); }
            TraceAreaTransfer(areaTransfer, nativeDispatch ? "began at full area load" : "began at party leave");
        }

        private const int MaximumTravelDepartureTraces = 64;
        internal int TravelDepartureTraceCount { get; private set; }

        // Diagnostic playtest (owner review 2026-12-12): one line per departure from the world map, or while a world-map
        // encounter is current, bounded per session. It records whether the transfer qualified for the travel-encounter
        // restore and, if not, why (the first refusing condition of MountedTravelEncounterPolicy.DepartsFreshWorldMapTravel,
        // or the reason no transfer began), with the encounter's selected and the received entrance identities, their
        // reference equality, the carried travel custody and the camp status. It re-reads the same native state the
        // departure read and never changes a decision; a failure to describe is swallowed.
        private void TraceTravelDeparture(AreaTransfer transfer, BlueprintArea area, BlueprintAreaEnterPoint enterPoint,
            bool nativeDispatch, bool carriesCustody, MountedRetainedIntentKind carriedKind, string outcome)
        {
            try
            {
                if (TravelDepartureTraceCount >= MaximumTravelDepartureTraces) return;
                var departureIsWorldMap = IsWorldMapArea(Game.Instance.CurrentlyLoadedArea);
                var encounter = Game.Instance.Player?.GlobalMap?.CurrentEncounterData;
                if (!departureIsWorldMap && encounter == null) return;
                TravelDepartureTraceCount++;
                var entranceMatches = IsEncounterEntrance(encounter, area, enterPoint, out var selected);
                var camp = encounter?.RestStatus != null;
                var rest = Game.Instance.IsModeActive(Kingmaker.GameModes.GameModeType.Rest);
                var evaluation = MountedTravelEncounterPolicy.FreshWorldMapTravelRefusal(departureIsWorldMap, carriesCustody, carriedKind,
                    encounter != null, nativeDispatch && entranceMatches, camp, rest);
                var qualified = transfer != null && transfer.FreshWorldMapTravel;
                string Describe(BlueprintAreaEnterPoint point) => point != null
                    ? point.name + "/" + point.AssetGuidThreadSafe + "@" + (point.Area != null ? point.Area.AssetGuidThreadSafe : "none") : "none";
                logger.Info("Mounted travel departure: transfer=" + (transfer != null ? transfer.Sequence.ToString() : "none") +
                    "; qualified=" + qualified + "; reason=" + (outcome ?? (qualified ? "qualified" : evaluation ?? "refused")) +
                    "; evaluation=" + (evaluation ?? "qualifies") + "; dispatch=" + (nativeDispatch ? "full-load" : "party-leave") +
                    "; from=" + (Game.Instance.CurrentlyLoadedArea?.AssetGuidThreadSafe ?? "none") + "; worldMap=" + departureIsWorldMap +
                    "; to=" + (area?.AssetGuidThreadSafe ?? "none") +
                    "; encounter=" + (encounter?.Blueprint != null ? encounter.Blueprint.name + "/" + encounter.Blueprint.AssetGuidThreadSafe : "none") +
                    "; avoidance=" + (encounter != null ? encounter.AvoidanceCheckResult.ToString() : "none") +
                    "; selected=" + Describe(selected) + "; received=" + Describe(enterPoint != null ? enterPoint : null) +
                    "; sameReference=" + (selected != null && ReferenceEquals(selected, enterPoint)) + "; entranceMatches=" + entranceMatches +
                    "; custody=" + (carriesCustody ? carriedKind.ToString() : "none") + "; camp=" + camp + "; rest=" + rest +
                    "; pairs=" + (transfer?.Pairs?.Length ?? 0) + "; trace=" + TravelDepartureTraceCount + "/" + MaximumTravelDepartureTraces + ".");
            }
            catch { }
        }

        internal bool SuspendAreaPair()
        {
            var transfer = areaTransfer;
            if (transfer == null || !Enabled || transfer.World.Target != Game.Instance?.Player) return false;
            if (transfer.Lifecycle.Suspended) return true;
            try
            {
                if (!DrainWorldCharge("area suspension"))
                    throw new InvalidOperationException("Area suspension retained charge cleanup ownership.");
                if (HasAreaParticipationObligations())
                    throw new InvalidOperationException("Area suspension encountered retained native participation.");
                // Ordinary exploration area transfer does NOT clear the shared
                // actor allocation ledger. Native encounter/actor lifetime owns
                // its retirement; attachment cleanup cannot erase expenditure.
                controls.SuspendAreaControls();
                relationship?.World?.Presentation?.ReleaseAtWorldBoundary("area-unloading");
                var errors = new List<Exception>();
                foreach (var owner in WorldRelationships)
                    try
                    {
                        if (!owner.GuardWorldBoundary(CleanupTrigger.AreaSuspension))
                            errors.Add(new InvalidOperationException("Area suspension retained mounted references."));
                    }
                    catch (Exception error) { errors.Add(error); }
                if (errors.Count != 0) throw new AggregateException(errors);
                mountedWorld?.DiscardAdmissionBindings();
                transfer.Lifecycle.ObserveSuspended(); AreaSuspensionCount++;
                Report("All " + transfer.Pairs.Length + " mounted relationships suspended for native area placement.");
                return true;
            }
            catch (Exception error)
            {
                failedAreaTransfer = transfer;
                areaRestoreFailure = "Mounted area suspension failed: " + error.Message;
                Report(areaRestoreFailure + " Original transfer custody is retained; new participation and saving remain blocked.");
                CancelAreaTransition();
                throw;
            }
        }

        // A non-physical destination keeps the same suspended rows as a save taken in flight. Only
        // these actors' control rows travel. A missing unrelated actor must not block the return load.
        private bool TryRetainNonPhysicalArrival(AreaTransfer transfer)
        {
            if (!transfer.NonPhysicalDestination.HasValue) return false;
            var actors = new HashSet<string>(transfer.Pairs.SelectMany(p => new[] { p.RiderId, p.MountId }), StringComparer.Ordinal);
            retainedIntent = new AreaTransfer { World = transfer.World, CampaignId = transfer.CampaignId, AreaId = transfer.AreaId,
                Pairs = transfer.Pairs.Select(p => p.CarriedCopy()).ToArray(),
                Slots = transfer.Slots.Where(s => actors.Contains(s.ActorId)).ToArray() };
            retainedIntentKind = MountedRetainedIntentCapture.TransferKind(transfer.NonPhysicalDestination, transfer.CarriedKind);
            ResetRetainedSettle();
            areaTransfer = null;
            RetainedSuspensionCount++;
            return true;
        }

        internal void RestoreAreaPair()
        {
            var transfer = areaTransfer;
            if (transfer == null || !transfer.Lifecycle.BeginRestore()) return;
            var game = Game.Instance;
            try
            {
                if (!Enabled || transfer.World.Target != game?.Player || game.Player.GameId != transfer.CampaignId ||
                    game.CurrentlyLoadedArea?.AssetGuidThreadSafe != transfer.AreaId)
                    throw new InvalidOperationException("Area world changed before mounted restoration.");
                // Management, settlements and the world map put the party to sleep. Retain before resolving
                // any local actor or attempting a physical restore, after the same world and placement checks.
                if (TryRetainNonPhysicalArrival(transfer))
                {
                    Report(transfer.Pairs.Length + " mounted relationship" + (transfer.Pairs.Length == 1 ? "" : "s") +
                        (transfer.NonPhysicalDestination == MountedRetainedIntentKind.KingdomManagement
                            ? " suspended during kingdom management. Eligible pairs remount on return to a local area."
                            : " carried across the world map; the pair remounts on arrival in the next area."), true);
                    return;
                }
                var carriedDropped = new List<string>();
                var carriedDroppedPairs = new List<AreaPair>();
                // The uncertain case of the review: a carried refusal that may be transient (a mode or agent not settled
                // at OnAreaLoaded, an earlier owner identity not yet retired) is retained for the in-area retry.
                var carriedRetained = new List<AreaPair>();
                var arrivalInCombat = game.Player.IsInCombat;
                // Resolve every pair and slot before changing the first attachment.
                var resolved = new Dictionary<string, Kingmaker.EntitySystem.Entities.UnitEntityData>(StringComparer.Ordinal);
                foreach (var id in transfer.Pairs.SelectMany(p => new[] { p.RiderId, p.MountId })
                    .Concat(transfer.Slots.Select(s => s.ActorId)).Distinct(StringComparer.Ordinal))
                {
                    var matches = game.State.Units.Concat(game.Player.AllCharacters).Where(u => u != null && u.UniqueId == id).Distinct().ToArray();
                    if (matches.Length == 1) { resolved.Add(id, matches[0]); continue; }
                    // A carried pair (intent retained over the world map or an earlier event) whose actor is gone stays
                    // dismounted on its own; it never blocks the other pairs or later area changes. A control row of
                    // such an actor is skipped the same way (RestorePersistentSlots ignores unresolved actors).
                    if (transfer.Pairs.Any(p => p.Carried && (p.RiderId == id || p.MountId == id)) &&
                        !transfer.Pairs.Any(p => !p.Carried && (p.RiderId == id || p.MountId == id))) continue;
                    throw new InvalidOperationException("An area actor did not resolve uniquely: " + id);
                }
                // Admission is all-pair: a destination that cannot directly
                // control the second pair must not attach the first pair. The one
                // exception is the native capital rule (owner decision): that pair is
                // retired, dismounted, after its separation is observed, and the rest restore.
                var area = game.CurrentlyLoadedArea;
                var restore = new List<AreaPair>(); var retire = new List<AreaPair>();
                // Pairs whose size alone no longer allows riding on arrival (growth ended, a rider was resized).
                var sizeRetired = new List<string>();
                foreach (var pair in transfer.Pairs)
                {
                    if (pair.Carried)
                    {
                        Kingmaker.EntitySystem.Entities.UnitEntityData carriedRider, carriedMount;
                        resolved.TryGetValue(pair.RiderId, out carriedRider); resolved.TryGetValue(pair.MountId, out carriedMount);
                        var present = carriedRider != null && carriedMount != null;
                        string carriedRefusal = null;
                        var sameProfile = false;
                        var permanent = false;
                        var capitalRetirement = false;
                        // Known issues S02: the exact views of an otherwise eligible pair, read only when nothing else refuses.
                        string carriedViewRefusal = null, carriedViews = null;
                        // Known issues sprint 3 (review of fe22563a): still held by its earlier owner's stick-movement cleanup.
                        var carriedHeld = false; var carriedHeldAgentOnly = false;
                        try
                        {
                            if (present)
                            {
                                carriedHeld = relationship.PairHeldByDetachedCleanup(carriedRider, carriedMount, pair.OwnerId);
                                sameProfile = SupportedMountedProfiles.Resolve(carriedRider, carriedMount)?.Id == pair.ProfileId;
                                var carriedCandidate = KingmakerMountedPairRuntime.CreateCandidate(carriedRider, carriedMount);
                                permanent = PermanentlyIneligible(carriedCandidate);
                                carriedRefusal = carriedCandidate?.ValidateSavedRelationship();
                                capitalRetirement = carriedRefusal != null &&
                                    IsCapitalControlRetirement(area, carriedRider, carriedMount, carriedCandidate, carriedRefusal);
                                if (carriedRefusal == null)
                                    carriedViewRefusal = KingmakerMountedPairRuntime.RestoreViewReadinessRefusal(carriedRider, carriedMount, out carriedViews);
                                // Review R2 F6: a rider of this encounter's own entry waits for the native wake of its actual
                                // views; the party selector's allowance never attaches it to sleeping views at placement.
                                // Review R5 F1: only a row that can still be marked waits; a row a scripted placement moved keeps
                                // the ordinary readiness (it gets no mark, so it must not lose the immediate restore either).
                                if (carriedRefusal == null && carriedViewRefusal == null && transfer.FreshWorldMapTravel && pair.RodeMounted &&
                                    !pair.ScenePlacedInFlight && !KingmakerMountedPairRuntime.BothViewsActive(carriedRider, carriedMount))
                                {
                                    carriedViewRefusal = MountedRestoreViewReadinessPolicy.NotReady;
                                    carriedViews = (carriedViews ?? "") + ";actualViewsAsleep=True";
                                }
                                // Review of 119088ed: only an override owned by this pair's retained cleanup qualifies.
                                carriedHeldAgentOnly = carriedHeld && carriedRefusal != null &&
                                    relationship.ArrivalRefusedOnlyForRetainedAgent(carriedRider, carriedMount, pair.OwnerId, pair.Generation, carriedCandidate);
                            }
                        }
                        catch (Exception classification) { carriedRefusal = classification.Message; }
                        var decided = MountedRetainedIntentPolicy.DecideCarriedArrival(arrivalInCombat, present, sameProfile, permanent,
                            carriedRefusal, capitalRetirement, carriedViewRefusal);
                        var arrival = MountedRetainedIntentPolicy.DeferHeldCarriedArrival(carriedHeld, carriedHeldAgentOnly, decided);
                        var heldDeferral = MountedRetainedIntentPolicy.HeldCarriedArrivalPlacement(carriedHeld, carriedHeldAgentOnly, decided, arrival);
                        // Travel-encounter repair (review R3 F2): at a world-map encounter's own entry, a carried row that did
                        // not ride onto the world map (handed in by scene staging or the camp) is never attached at placement;
                        // it keeps the established retained-intent rules (and is cancelled if the encounter begins).
                        if (MountedTravelEncounterPolicy.HoldsWalkerAtEncounterEntry(transfer.FreshWorldMapTravel, pair.RodeMounted, arrival))
                        {
                            arrival = MountedCarriedArrivalDecision.Retain;
                            try { logger.Info("Mounted travel arrival: rider=" + pair.RiderId + "; mount=" + pair.MountId +
                                " did not ride onto the world map; not attached at the encounter's entry."); } catch { }
                        }
                        if (arrival == MountedCarriedArrivalDecision.Restore) restore.Add(pair);
                        // The established capital retirement, with its clean-separation checks below; never pending intent.
                        else if (arrival == MountedCarriedArrivalDecision.Retire) retire.Add(pair);
                        else if (arrival == MountedCarriedArrivalDecision.Retain)
                        {
                            carriedRetained.Add(pair);
                            if (heldDeferral || carriedRefusal == null && carriedViewRefusal != null)
                                MarkArrivalDeferred(transfer, pair, carriedRider, carriedMount, carriedViews, heldDeferral);
                            // Travel-encounter repair: this pair rode in from the world map and only its sleeping views held
                            // it back; it may restore at the native combat-join prefix once native has woken it.
                            // Review R4 F2: a row a scripted placement moved before this placement is never marked.
                            if (MountedTravelEncounterPolicy.MarksFreshArrival(transfer.FreshWorldMapTravel, pair.RodeMounted && !pair.ScenePlacedInFlight, arrival,
                                    carriedHeld, carriedRefusal, carriedViewRefusal))
                                MarkFreshTravelArrival(transfer, pair);
                        }
                        else
                        {
                            carriedDroppedPairs.Add(pair);
                            carriedDropped.Add((carriedRider?.CharacterName ?? pair.RiderId) + " and " + (carriedMount?.CharacterName ?? pair.MountId) +
                                " (" + (!present ? "an actor is not present" : !sameProfile ?
                                    SupportedMountedProfiles.OrdinarySizeExpiry(carriedRider, carriedMount, pair.ProfileId) ?? "the mount profile changed" :
                                    arrivalInCombat ? "the party arrived in combat" : carriedRefusal ?? "the pair is no longer eligible") + ")");
                        }
                        continue;
                    }
                    var rider = resolved[pair.RiderId]; var mount = resolved[pair.MountId];
                    var profile = SupportedMountedProfiles.Resolve(rider, mount);
                    var candidate = KingmakerMountedPairRuntime.CreateCandidate(rider, mount);
                    var refusal = candidate?.ValidateSavedRelationship();
                    if (profile?.Id != pair.ProfileId)
                    {
                        // The same two units, ownership and mount species, refused by their current sizes alone: that rider
                        // arrives on foot, observed separate like a capital retirement, and every other pair restores.
                        // A profile that changed for any other reason keeps the all-pair failure.
                        var sizeExpiry = SupportedMountedProfiles.OrdinarySizeExpiry(rider, mount, pair.ProfileId);
                        if (sizeExpiry == null)
                            throw new InvalidOperationException("Area relationship was not eligible: The saved mount profile changed.");
                        retire.Add(pair);
                        sizeRetired.Add(rider.CharacterName + " and " + mount.CharacterName + " (" + sizeExpiry + ")");
                        continue;
                    }
                    // Known issues S02: an eligible pair is never attached to views that are not active yet. It joins the
                    // retained custody of this same world (its exact owner identity and control rows with it) and restores
                    // through the established in-area retry; every refusal keeps its established outcome.
                    string views = null;
                    // Known issues sprint 3 (review of fe22563a): a pair still held by its earlier owner, which owes only
                    // its stick-movement cleanup, is deferred like a pair whose views are not active: it joins the
                    // retained custody with its exact owner identity and restores through the in-area retry once that
                    // owner has retired. Only Restore, Defer, or a refusal caused solely by an override that its retained
                    // cleanup owns (its captured view and agent) are deferred.
                    var held = relationship.PairHeldByDetachedCleanup(rider, mount, pair.OwnerId);
                    // Review of 119088ed: only an override owned by this pair's retained cleanup qualifies.
                    var heldAgentOnly = held && refusal != null &&
                        relationship.ArrivalRefusedOnlyForRetainedAgent(rider, mount, pair.OwnerId, pair.Generation, candidate);
                    var departing = MountedRetainedIntentPolicy.DeferHeldArrival(held, heldAgentOnly, MountedRetainedIntentPolicy.DecideDepartingArrival(refusal,
                        refusal != null && IsCapitalControlRetirement(area, rider, mount, candidate, refusal),
                        refusal == null ? KingmakerMountedPairRuntime.RestoreViewReadinessRefusal(rider, mount, out views) : null));
                    if (departing == MountedDepartingArrivalDecision.Restore) { restore.Add(pair); continue; }
                    if (departing == MountedDepartingArrivalDecision.Fail)
                        throw new InvalidOperationException("Area relationship was not eligible: " + refusal);
                    if (departing == MountedDepartingArrivalDecision.Retire) { retire.Add(pair); continue; }
                    var deferred = pair.CarriedCopy();
                    carriedRetained.Add(deferred);
                    MarkArrivalDeferred(transfer, deferred, rider, mount, views, held);
                }
                foreach (var pair in retire)
                {
                    var residue = RetiredAreaPairResidue(pair, resolved[pair.RiderId], resolved[pair.MountId]);
                    if (residue != null) throw new InvalidOperationException("Arrival retirement was not clean: " + residue);
                }
                foreach (var pair in restore)
                {
                    if (pair.Carried)
                    {
                        // Retained intent (world-map travel, an earlier event or a loaded record): the established import
                        // lifecycle with the captured owner identity (review findings 1 and 4). A clean refusal is retried
                        // in ordinary play; an attempt that left owned state is never reported as a clean dismount.
                        string carriedDetail;
                        var carriedOutcome = RestoreRetainedPair(pair, resolved[pair.RiderId], resolved[pair.MountId], resolved,
                            transfer.TurnBased, out carriedDetail);
                        if (carriedOutcome == MountedRetainedRestoreOutcome.RetainedResidue)
                            throw new InvalidOperationException("Carried mounted restoration left owned state for " +
                                resolved[pair.RiderId].CharacterName + " and " + resolved[pair.MountId].CharacterName + ": " + carriedDetail);
                        if (carriedOutcome == MountedRetainedRestoreOutcome.CleanRefusal) { carriedRetained.Add(pair); continue; }
                        AreaResumeCount++; RetainedRestoreCount++;
                        continue;
                    }
                    var owner = ArchiveNativeEnabled ? mountedWorld.CreateRestoredBoundary().Relationship : relationship;
                    if (ArchiveNativeEnabled)
                        owner.ImportSavedOwnership(resolved[pair.RiderId], resolved[pair.MountId], pair.OwnerId, pair.Generation, true);
                    // Native OnAreaLoaded completed placement; this hook still
                    // precedes after-entry autosaving for every attachment.
                    var result = owner.RestoreSavedPair(resolved[pair.RiderId], resolved[pair.MountId], pair.ProfileId);
                    if (!result.Succeeded) throw new InvalidOperationException("Area relationship was not eligible: " + string.Join("; ", result.Errors));
                    var participant = unifiedTurn.SnapshotParticipants.Single(p => ReferenceEquals(p.Relationship, owner));
                    participant.RestoreParticipation(pair.Participation, resolved, transfer.TurnBased);
                    owner.CompleteSavedParticipationImport();
                    AreaResumeCount++;
                }
                controls.ResumeAreaControls();
                // A carried pair that stayed dismounted (dropped or retained for retry) keeps its current control bindings.
                var droppedActors = new HashSet<string>(carriedDroppedPairs.Concat(carriedRetained)
                    .SelectMany(p => new[] { p.RiderId, p.MountId }), StringComparer.Ordinal);
                if (carriedRetained.Count != 0)
                {
                    var retainedActors = new HashSet<string>(carriedRetained.SelectMany(p => new[] { p.RiderId, p.MountId }), StringComparer.Ordinal);
                    retainedIntent = new AreaTransfer { World = transfer.World, CampaignId = transfer.CampaignId, AreaId = transfer.AreaId,
                        Pairs = carriedRetained.ToArray(), Slots = transfer.Slots.Where(s => retainedActors.Contains(s.ActorId)).ToArray() };
                    retainedIntentKind = transfer.CarriedKind;
                    ResetRetainedSettle();
                }
                controls.RestorePersistentSlots(transfer.Slots.Where(s => !droppedActors.Contains(s.ActorId)).ToArray(), false);
                AreaRetiredPairCount += retire.Count;
                RetainedDropCount += carriedDropped.Count;
                if (carriedDropped.Count != 0)
                {
                    Report("Stayed dismounted on arrival: " + string.Join(", ", carriedDropped.ToArray()) + ". Mount again when ready. " +
                        (transfer.Pairs.Length - carriedDropped.Count - carriedRetained.Count - retire.Count) + " of " + transfer.Pairs.Length +
                        " mounted relationships restored without Mount or preparation.");
                    return;
                }
                if (carriedRetained.Count != 0 && retire.Count == 0)
                {
                    Report((transfer.Pairs.Length - carriedRetained.Count) + " of " + transfer.Pairs.Length +
                        " mounted relationships restored on arrival without Mount or preparation; " + carriedRetained.Count +
                        " will remount when ordinary play settles.", true);
                    return;
                }
                if (sizeRetired.Count != 0)
                {
                    Report("On foot on arrival: " + string.Join(", ", sizeRetired.ToArray()) + " Mount again when the size allows. " +
                        restore.Count + " of " + transfer.Pairs.Length + " mounted relationships restored without Mount or preparation.");
                    return;
                }
                // Report keeps one feedback line, so the dismounted pairs are named in the summary itself.
                Report(retire.Count == 0
                    ? "All " + transfer.Pairs.Length + " mounted relationships restored before area autosave without Mount or preparation."
                    : "Dismounted on arrival because the companion is not directly controllable in this area: " +
                        string.Join(", ", retire.Select(pair => resolved[pair.RiderId].CharacterName + " and " + resolved[pair.MountId].CharacterName).ToArray()) +
                        ". Mount again after leaving. " + restore.Count + " of " + transfer.Pairs.Length +
                        " mounted relationships restored without Mount or preparation.");
            }
            catch (Exception error)
            {
                failedAreaTransfer = transfer;
                areaRestoreFailure = "All-pair area restoration failed: " + error.Message;
                Report(areaRestoreFailure + " Saving and new native participation remain blocked; load a valid save to resume.");
            }
            finally { controls.ResumeAreaControls(); }
        }

        // Narrow to the native capital rule: every other refusal keeps the all-pair failure.
        // The hypothetical re-validation only asks whether anything else would refuse; it grants nothing.
        private static bool IsCapitalControlRetirement(BlueprintArea area, Kingmaker.EntitySystem.Entities.UnitEntityData rider,
            Kingmaker.EntitySystem.Entities.UnitEntityData mount, MountedPairCandidate candidate, string refusal)
        {
            if (area == null || candidate == null) return false;
            var main = Game.Instance?.Player?.MainCharacter.Value;
            bool MainOrMainPet(Kingmaker.EntitySystem.Entities.UnitEntityData unit) =>
                main != null && (unit == main || unit.Descriptor?.Master.Value == main);
            var assumed = KingmakerMountedPairRuntime.CreateCandidate(rider, mount);
            if (assumed == null) return false;
            assumed.RiderIsDirectlyControllable = true; assumed.MountIsDirectlyControllable = true;
            return MountedAreaControlRule.IsCapitalControlRetirement(area.IsCapital, refusal, assumed.ValidateSavedRelationship(),
                candidate.RiderIsDirectlyControllable, MainOrMainPet(rider), candidate.MountIsDirectlyControllable, MainOrMainPet(mount));
        }

        // Observed separation for a retired pair: no active owner, no world relationship holding
        // either unit or any owned residue, settled saved participation, distinct live views at
        // finite positions and no installed agent override. Any residue fails closed.
        private string RetiredAreaPairResidue(AreaPair pair, Kingmaker.EntitySystem.Entities.UnitEntityData rider,
            Kingmaker.EntitySystem.Entities.UnitEntityData mount)
        {
            var p = pair.Participation;
            if (p != null && (p.Activation != null || p.Boundary != null || p.Partner != null || p.PendingSplitId != null))
                return "saved participation still carries obligations";
            if (mountedWorld != null && (mountedWorld.Registry.FindActive(rider) != null || mountedWorld.Registry.FindActive(mount) != null))
                return "a pair owner is still active";
            foreach (var r in WorldRelationships)
                if ((ReferenceEquals(r.Rider, rider) || ReferenceEquals(r.Mount, mount) || ReferenceEquals(r.Rider, mount) || ReferenceEquals(r.Mount, rider)) &&
                    (r.State != RelationshipState.Unmounted || !r.Runtime.NoPreparedPairResidue || r.Runtime.HasPresentationAttachmentResidue))
                    return "a world relationship still holds the pair or owned residue";
            if (rider.View == null || mount.View == null || rider.View.transform.IsChildOf(mount.View.transform) ||
                mount.View.transform.IsChildOf(rider.View.transform))
                return "rider and mount views are not separate";
            if (!Finite(rider.Position) || !Finite(mount.Position)) return "a unit position is not finite";
            if (rider.View.AgentOverride != null || mount.View.AgentOverride != null) return "an agent override remains installed";
            return null;
        }
        private static bool Finite(UnityEngine.Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsInfinity(v.x) && !float.IsNaN(v.y) && !float.IsInfinity(v.y) && !float.IsNaN(v.z) && !float.IsInfinity(v.z);

        // Ratnook door repair: the exact installed TeleportParty loading process (Game.Teleport 06000CCB queues it).
        internal const string NativeTeleportProcessName = "<TeleportParty>d__161";

        // Harmony prefix of Game.Teleport (06000CCB). Only an enter point of the transfer's own destination, which must
        // be the loaded area, is this transfer's dispatch; any other teleport (a cutscene, the capital exit) is foreign.
        internal void ObserveLocalTeleportDispatch(BlueprintAreaEnterPoint enterPoint)
        {
            var transfer = areaTransfer;
            var game = Game.Instance;
            if (transfer == null || enterPoint == null || transfer.World.Target != game?.Player) return;
            var areaId = enterPoint.Area?.AssetGuidThreadSafe;
            if (areaId == null || areaId != transfer.AreaId || game.CurrentlyLoadedArea?.AssetGuidThreadSafe != areaId) return;
            if (!transfer.Lifecycle.ObserveLocalTeleportDispatch()) return;
            transfer.EnterPointId = transfer.EnterPointId ?? enterPoint.AssetGuidThreadSafe;
            TraceAreaTransfer(transfer, "local teleport dispatched");
        }

        // Native ITeleportHandler.HandlePartyTeleport: Player.MoveCharacters has placed the party for this transfer's
        // own teleport, inside the native loading process exactly as OnAreaLoaded is for a full load.
        internal void CompleteLocalTeleportPlacement()
        {
            // Travel-encounter repair: a native party teleport is a placement that is not the encounter's arrival.
            SpendFreshTravelAt("a native party teleport");
            var transfer = areaTransfer;
            if (transfer == null || transfer.World.Target != Game.Instance?.Player) return;
            // Review P2: a TeleportParty still queued places the party later; restore only at the last one.
            var anotherQueued = LoadingProcess.Instance != null &&
                LoadingProcess.Instance.QueuedNames.Any(name => string.Equals(name, NativeTeleportProcessName, StringComparison.Ordinal));
            if (!transfer.Lifecycle.ObserveLocalTeleportPlacement(anotherQueued))
            {
                if (anotherQueued && transfer.Lifecycle.Route == MountedAreaTransferRoute.LocalTeleport && !transfer.Lifecycle.Placed)
                    TraceAreaTransfer(transfer, "teleport placement deferred to a later queued teleport");
                return;
            }
            TraceAreaTransfer(transfer, "native local placement observed");
            RestoreAreaPair();
        }

        // Native Game.OnAreaLoaded postfix: only a transfer whose full load was dispatched completes here.
        internal void CompleteFullAreaPlacement()
        {
            var transfer = areaTransfer;
            if (transfer == null || !transfer.Lifecycle.ObserveFullLoadPlacement()) return;
            RestoreAreaPair();
        }

        private void CompleteAreaTransitionIfReady()
        {
            var transfer = areaTransfer;
            if (transfer == null) return;
            if (transfer.World.Target != Game.Instance?.Player) { CancelAreaTransition(); return; }
            if (LoadingProcess.Instance.IsLoadingInProcess || LoadingProcess.Instance.QueuedNames.Any() ||
                NativeDeferredSave.Waiting(LoadingProcess.Instance)) return;
            var decision = transfer.Lifecycle.DecideAtIdleLoader();
            // Review P2: the refusal that left the transfer undispatched may be an owned save or charge boundary. Wait
            // (state-based, never a timer) until that boundary settles before re-attaching anything; an earlier latched
            // failure keeps its own custody record and is never replaced by this transfer.
            if (decision == MountedAreaTransferIdleDecision.RestoreInPlace)
            {
                if (HasActiveSaveScope || HasSaveAdmissionFence || SaveDraining || SaveSuspended || AnyChargeFence) return;
                if (areaRestoreFailure != null)
                {
                    TraceAreaTransfer(transfer, "no native dispatch under an existing restore failure; left dismounted");
                    CancelAreaTransition();
                    return;
                }
            }
            // The native dispatch is synchronous with the party-leave event (ExecuteTransition 0600263E), so an idle queue
            // with no observed dispatch is a refused transition: the party was never moved. Restore in place only when the
            // same world still holds the departure area; anything else stays an unknown placement.
            if (decision == MountedAreaTransferIdleDecision.RestoreInPlace && transfer.DepartureAreaId != null &&
                Game.Instance.CurrentlyLoadedArea?.AssetGuidThreadSafe == transfer.DepartureAreaId &&
                transfer.Lifecycle.ObserveRefusedBeforeDispatch())
            {
                TraceAreaTransfer(transfer, "no native dispatch; restoring in the departure area");
                // Travel-encounter repair: a transfer the native never dispatched brought nobody into a new area.
                transfer.AreaId = transfer.DepartureAreaId;
                transfer.NonPhysicalDestination = NonPhysicalDestination(Game.Instance.CurrentlyLoadedArea);
                transfer.FreshWorldMapTravel = false;
                RestoreAreaPair();
            }
            else if (decision != MountedAreaTransferIdleDecision.Finish)
            {
                TraceAreaTransfer(transfer, "idle without native placement");
                failedAreaTransfer = transfer;
                areaRestoreFailure = "Native area placement did not complete before the mounted restore boundary.";
                Report(areaRestoreFailure);
            }
            CancelAreaTransition();
        }

        private long areaTransferSequence;

        // Bounded correlation for one transfer: begin, route, placement and failure only (never per frame).
        private void TraceAreaTransfer(AreaTransfer transfer, string phase)
        {
            if (transfer == null) return;
            logger.Info("Mounted area transfer " + transfer.Sequence + ": " + phase + "; from=" + (transfer.DepartureAreaId ?? "none") +
                "; to=" + (transfer.AreaId ?? "none") + "; enter=" + (transfer.EnterPointId ?? "none") + "; pairs=" + (transfer.Pairs?.Length ?? 0) +
                "; " + transfer.Lifecycle.Describe() + "; sameWorld=" + ReferenceEquals(transfer.World.Target, Game.Instance?.Player) + ".");
        }

        internal int ArrivalViewDeferralCount { get; private set; }
        internal int ArrivalCleanupDeferralCount { get; private set; }

        // Known issues S02: the pair keeps where native arrival placed its rider and mount, so the in-area retry can tell
        // the arrival placement from a later relocation. Review R1: a save written before the remount carries it (retained
        // intent record version 2), so loading that save judges the pair as the session of the arrival would. One bounded
        // line per deferred pair per arrival (never per frame).
        private void MarkArrivalDeferred(AreaTransfer transfer, AreaPair pair, Kingmaker.EntitySystem.Entities.UnitEntityData rider,
            Kingmaker.EntitySystem.Entities.UnitEntityData mount, string views, bool heldByDetachedCleanup)
        {
            pair.Arrival = new MountedRetainedArrivalPlacement(transfer.AreaId, rider.Position.x, rider.Position.y, rider.Position.z,
                mount.Position.x, mount.Position.y, mount.Position.z);
            if (heldByDetachedCleanup)
            {
                ArrivalCleanupDeferralCount++;
                try
                {
                    logger.Info("Mounted arrival restoration deferred: transfer=" + transfer.Sequence + "; rider=" + pair.RiderId +
                        "; mount=" + pair.MountId + "; owner=" + (pair.OwnerId ?? "none") + "/" + pair.Generation +
                        "; the earlier owner still owes its stick-movement cleanup; nothing was attached; the pair restores with that" +
                        " owner identity once the cleanup is established, under the bounded retained-intent patience.");
                }
                catch { }
                return;
            }
            ArrivalViewDeferralCount++;
            try
            {
                logger.Info("Mounted arrival restoration deferred until the exact views are active: transfer=" + transfer.Sequence +
                    "; rider=" + pair.RiderId + "; mount=" + pair.MountId + "; owner=" + (pair.OwnerId ?? "none") + "/" + pair.Generation +
                    "; " + (views ?? "views=unobserved") + "; mode=" + (Game.Instance?.CurrentMode.ToString() ?? "none") +
                    "; nothing was attached; the pair restores once ordinary play has settled, under the bounded retained-intent patience.");
            }
            catch { }
        }

        internal int FreshTravelArrivalMarkCount { get; private set; }

        // Travel-encounter repair: the per-pair evidence of this transfer's own fresh world-map arrival. It lives only on
        // the custody row (never saved, never copied into a newer transfer) and is spent at the first native combat-join
        // prefix (RestoreFreshTravelBeforeCombatJoin). One bounded line per marked pair per arrival.
        private void MarkFreshTravelArrival(AreaTransfer transfer, AreaPair pair)
        {
            pair.FreshTravelTransfer = transfer.Sequence;
            pair.FreshTravelAreaId = transfer.AreaId;
            FreshTravelArrivalMarkCount++;
            freshTravelWaits = 0;
            try
            {
                logger.Info("Mounted travel arrival marked: transfer=" + transfer.Sequence + "; from=" + (transfer.DepartureAreaId ?? "none") +
                    "; to=" + (transfer.AreaId ?? "none") + "; rider=" + pair.RiderId + "; mount=" + pair.MountId + "; owner=" +
                    (pair.OwnerId ?? "none") + "/" + pair.Generation + "; participation=" + (pair.Participation != null) +
                    "; frame=" + UnityEngine.Time.frameCount + "; the pair restores before the native combat join once native wakes it.");
            }
            catch { }
        }

        // Whether this full load is exactly the world-map encounter's selected entrance, as GlobalMapRules.EnterEncounter
        // selects it: a randomized combat's good-avoidance enter point after a passed check (when it has one), otherwise its
        // default enter point; a custom encounter's entrance. The loaded enter point and its area must both match.
        private static bool IsEncounterEntrance(Kingmaker.Controllers.GlobalMap.RandomEncounterData encounter, BlueprintArea area,
            BlueprintAreaEnterPoint enterPoint, out BlueprintAreaEnterPoint selected)
        {
            selected = null;
            var blueprint = encounter?.Blueprint;
            if (blueprint == null) return false;
            // Unity's own null test normalizes a missing reference before the domain selection compares references.
            BlueprintAreaEnterPoint Present(BlueprintAreaEnterPoint point) => point != null ? point : null;
            var settings = blueprint.CombatSettings;
            selected = MountedTravelEncounterPolicy.SelectEncounterEntrance(blueprint.IsRandomizedCombat && settings != null, blueprint.IsCustom,
                encounter.AvoidanceCheckResult == Kingmaker.Controllers.GlobalMap.RandomEncounterAvoidanceCheckResult.Success,
                Present(settings?.GoodAvoidanceCheckEnterPoint), Present(settings?.DefaultEnterPoint), Present(blueprint.AreaEntrance));
            if (area == null || enterPoint == null) return false;
            return selected != null && ReferenceEquals(selected, enterPoint) && selected.Area != null &&
                string.Equals(selected.Area.AssetGuidThreadSafe, area.AssetGuidThreadSafe, StringComparison.Ordinal);
        }

        private void CancelAreaTransition()
        {
            if (areaTransfer == null) return;
            areaTransfer = null; controls.ResumeAreaControls();
        }

        private sealed class AreaPair
        {
            internal string RiderId, MountId, ProfileId, OwnerId; internal long Generation; internal SavedPairedState Participation; internal bool Carried;
            // Cutscene continuity repair, transient (never saved): this pair's own eligibility patience start, its bounded
            // regroup move and attempts, and the boundary that handed it to scene staging (diagnostics only).
            internal float EligibleSince = -1f;
            internal Kingmaker.UnitLogic.Commands.UnitMoveTo RegroupMove;
            // Native game seconds (TimeController.GameTime), double so a long campaign clock keeps sub-second precision.
            internal double RegroupStartedAt = -1d;
            // Native game seconds since a scene has continuously owned this pair's staging in settled ordinary play.
            internal double StagingOwnedSince = -1d;
            internal int RegroupAttempts;
            internal string StagingBoundary;
            // Known issues S02: this pair was eligible at its arrival placement but its views were not active; where
            // native arrival placed its rider and mount (null for every other row). Written only by MarkArrivalDeferred
            // and by the adoption of a saved record that holds it; every copy of a row into a newer transfer or a
            // world-map custody leaves it out, so it never outlives the arrival it describes.
            internal MountedRetainedArrivalPlacement Arrival;
            // Travel-encounter repair, transient (never saved, never copied): the transfer and area of this row's own fresh
            // world-map arrival (-1 and null for every other row). Written only by MarkFreshTravelArrival and spent at the
            // first native combat-join prefix evaluation of the custody that holds the row.
            internal long FreshTravelTransfer = -1;
            internal string FreshTravelAreaId;
            internal bool HasFreshTravel => FreshTravelTransfer >= 0;
            // Travel-encounter repair (review F6): this row's pair was physically mounted when it entered this custody line
            // (mounted at a transfer's departure, or adopted from a world-map record), not handed in by scene staging or
            // the camp. Carried through every copy; a save carries it only as its record's kind.
            internal bool RodeMounted;
            // Review R4 F2, transient (never saved or copied): a scripted placement moved this in-flight row before its
            // transfer's placement, so the placement never marks it.
            internal bool ScenePlacedInFlight;

            // This row as a newer transfer, the world-map custody or a deferral carries it: its identity and captured
            // participation, as carried intent. Nothing transient travels, and never an arrival placement.
            internal AreaPair CarriedCopy() => new AreaPair { RiderId = RiderId, MountId = MountId, ProfileId = ProfileId,
                OwnerId = OwnerId, Generation = Generation, Participation = Participation, Carried = true, RodeMounted = RodeMounted };
        }
        private sealed class AreaTransfer
        {
            internal WeakReference World;
            internal string CampaignId, AreaId;
            internal AreaPair[] Pairs;
            internal SavedMountedSlot[] Slots;
            internal bool TurnBased;
            // Ratnook door repair: the native route and phase of this transfer (retained-intent custody never uses it).
            internal MountedAreaTransferLifecycle Lifecycle = new MountedAreaTransferLifecycle(MountedAreaTransferRoute.Requested);
            internal long Sequence;
            internal string DepartureAreaId, EnterPointId;
            // Null for physical destinations. Separate from evidence of a world-map encounter.
            internal MountedRetainedIntentKind? NonPhysicalDestination;
            // The kind of the retained intent this transfer carries (its carried pairs restore under its rules).
            internal MountedRetainedIntentKind CarriedKind;
            // Travel-encounter repair: this transfer departed the world map carrying this world's world-map travel custody
            // (MountedTravelEncounterPolicy.DepartsFreshWorldMapTravel). Retained-intent custody never uses it.
            internal bool FreshWorldMapTravel;
        }
    }
}
