using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using KingmakerMountedCombat.Domain;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // The toolbar side of the native control service: the narrow Kingmaker adapter of MountedToolbarLifecycle. Every
    // decision about the player's Mount / Dismount arrangement and its sequencing at each boundary is the lifecycle's; this
    // file only reads and writes native bars, facts, rosters and the player world, and keeps the unchanged handling of the
    // other exact KMC bindings (save-scope leases, an older Mounted Charge, retired helpers).
    internal sealed partial class NativeMountedControlService
    {
        private MountedToolbarLifecycle<UnitEntityData> toolbar;
        private ToolbarRoster toolbarRoster;
        private bool areaSuspended;

        private void CreateToolbarLifecycle()
        {
            toolbarRoster = new ToolbarRoster(this);
            toolbar = new MountedToolbarLifecycle<UnitEntityData>(new ToolbarHost(this));
        }

        // The open native slot operation's unit, owned by the lifecycle alone (released when it settles or is discarded).
        internal bool HoldsNativeOperationUnit => toolbar.NativeOperationUnit != null;

        internal void SuspendAreaControls()
        {
            if (serializationSuspended) throw new InvalidOperationException("Area unload overlaps native save serialization.");
            areaSuspended = true;
            try
            {
                ClearTargetingPresentation("area-unloading");
                CancelPendingNativeControls(CleanupTrigger.ModDisabled);
                // Every bar is observed before the sweep empties it; the public slots stay pending for the resume.
                toolbar.SuspendArea();
            }
            finally { toolbarRoster.Release(); }
        }

        internal void ResumeAreaControls()
        {
            areaSuspended = false;
            if (!disposed && enabled) Update();
        }

        internal bool BeginSaveSerializationScope()
        {
            if (disposed || serializationSuspended) return false;
            serializationSuspended = true;
            hotbarSerializationLeases.Clear();
            CancelPendingNativeControls(CleanupTrigger.ModDisabled);
            // Every bar is observed, then every swept unit loses its KMC bindings (public slots pending, the others leased),
            // its exact KMC auto-use selection and its KMC facts (MountedToolbarLifecycle.BeginSave).
            toolbar.BeginSave();
            logger.Info("Native mounted control facts and exact KMC hotbar bindings suspended before save serialization.");
            return true;
        }

        internal void EndSaveSerializationScope()
        {
            if (!serializationSuspended) return;
            serializationSuspended = false;
            try
            {
                if (enabled && !disposed) Update();
            }
            finally
            {
                ClearSerializationHotbarLeases(true);
            }
            logger.Info("Native mounted control save-serialization suspension ended; current runtime facts were rebuilt without saved residue.");
        }

        // Party characters, their pets and every current pair member.
        private List<UnitEntityData> CollectCurrentCandidateUnits()
        {
            var result = new List<UnitEntityData>();
            var player = Game.Instance?.Player;
            if (player?.PartyCharacters != null)
            {
                foreach (var reference in player.PartyCharacters)
                {
                    var unit = reference.Value;
                    AddUnique(result, unit);
                    AddUnique(result, unit?.Descriptor?.Pet);
                }
            }
            var ownership = relationship.Ownership;
            for (var index = 0; index < ownership.OwnerCount; index++)
            {
                var owner = ownership.OwnerAt(index);
                AddUnique(result, owner.Rider); AddUnique(result, owner.Mount);
            }
            return result;
        }

        // The current riders and the reserve owners, as one view. Every request reads the rosters they come from again and
        // compares each reference with the ones the view was built from: the same rosters give the same two lists without
        // building anything, any difference (a member, its order, a pet, a pair's rider or mount, a former companion, the
        // player) builds two new ones. So no caller needs to report a change, and a list already handed out never changes.
        // The view holds only units of the player it was read from and is released with that player, at an area unload, at
        // disable and at disposal. While the service is off, its area is gone or there is no player, nothing is kept.
        private sealed class ToolbarRoster
        {
            private static readonly object Separator = new object();
            private readonly NativeMountedControlService service;
            // Empty between requests; a request inside another one (a game getter called back) takes its own.
            private List<object> spare = new List<object>();
            private List<object> inputs = new List<object>();
            private List<UnitEntityData> riders, reserve;
            private object player;

            internal ToolbarRoster(NativeMountedControlService service) { this.service = service; }

            internal bool Holds => riders != null || reserve != null || inputs.Count != 0 || spare != null && spare.Count != 0 || player != null;

            internal List<UnitEntityData> Riders
            {
                get { Refresh(); var current = riders; if (!Keeps) Release(); return current; }
            }

            internal List<UnitEntityData> Reserve
            {
                get { Refresh(); var current = reserve; if (!Keeps) Release(); return current; }
            }

            private bool Keeps => player != null && ReferenceEquals(player, Game.Instance?.Player) &&
                service.enabled && !service.disposed && !service.areaSuspended;

            // The player world as it is now; a view of another one is dropped here (the lifecycle asks first at every update,
            // before the service's own gates).
            internal object CurrentPlayer()
            {
                var current = Game.Instance?.Player;
                if (player != null && !ReferenceEquals(player, current)) Release();
                return current;
            }

            internal void Release()
            {
                riders = null;
                reserve = null;
                player = null;
                inputs.Clear();
            }

            // The lists are built from the very references they are compared by, so whatever a getter changes meanwhile (or
            // changes and changes back), a view that is still found equal is the roster.
            private void Refresh()
            {
                var read = spare ?? new List<object>();
                spare = null;
                try
                {
                    var current = Game.Instance?.Player;
                    Read(current, read);
                    if (riders != null && ReferenceEquals(player, current) && Same(read, inputs)) return;
                    Release();
                    riders = new List<UnitEntityData>();
                    reserve = new List<UnitEntityData>();
                    Build(read, riders, reserve);
                    player = current;
                    inputs.AddRange(read);
                }
                finally
                {
                    read.Clear();
                    spare = read;
                }
            }

            private static bool Same(List<object> one, List<object> other)
            {
                if (one.Count != other.Count) return false;
                for (var index = 0; index < one.Count; index++)
                    if (!ReferenceEquals(one[index], other[index])) return false;
                return true;
            }

            // current: CollectCurrentCandidateUnits. others: the current world's player characters on the reserve (remote) roster
            // or detached that are not among them and did not leave for good.
            private static void Build(List<object> read, List<UnitEntityData> current, List<UnitEntityData> others)
            {
                var index = 0;
                for (var section = 0; section < 2; section++, index++)
                    for (; index < read.Count && !ReferenceEquals(read[index], Separator); index++) AddUnique(current, (UnitEntityData)read[index]);
                var gone = read.LastIndexOf(Separator);
                for (; index < gone; index++)
                {
                    if (ReferenceEquals(read[index], Separator)) continue;
                    var unit = (UnitEntityData)read[index];
                    if (read[++index] == null || current.Contains(unit) || others.Contains(unit)) continue;
                    if (read.FindIndex(gone, former => ReferenceEquals(former, unit)) < 0) others.Add(unit);
                }
            }

            // The party with its pets, the pairs, the reserve, the detached and the former companions, each of the last three with
            // its id: five parts in one fixed order, each but the first behind a separator.
            private void Read(Player current, List<object> read)
            {
                if (current?.PartyCharacters != null)
                    foreach (var reference in current.PartyCharacters)
                    {
                        var unit = reference.Value;
                        read.Add(unit);
                        read.Add(unit?.Descriptor?.Pet);
                    }
                read.Add(Separator);
                var ownership = service.relationship.Ownership;
                for (var index = 0; index < ownership.OwnerCount; index++)
                {
                    var owner = ownership.OwnerAt(index);
                    read.Add(owner.Rider);
                    read.Add(owner.Mount);
                }
                ReadList(read, current?.RemoteCompanions);
                ReadList(read, current?.DetachedPartyCharacters);
                ReadList(read, current?.ExCompanions);
            }

            private static void ReadList(List<object> read, List<UnitReference> list)
            {
                read.Add(Separator);
                if (list == null) return;
                foreach (var reference in list)
                {
                    var unit = reference.Value;
                    read.Add(unit);
                    read.Add(unit?.UniqueId);
                }
            }
        }

        // Current riders and the previously reconciled units whose departure cleanup has not run yet.
        private List<UnitEntityData> CollectCandidateUnits()
        {
            var result = CollectCurrentCandidateUnits();
            foreach (var unit in toolbar.ObservedUnits) AddUnique(result, unit);
            return result;
        }

        internal long InitialPlacementCount => toolbar.InitialPlacementCount;

        internal long InitialPlacementFullBarCount => toolbar.InitialPlacementFullBarCount;

        internal long LegacySlotRepairCount => chargeSlotRepairCount + toolbar.AliasMigrationCount;

        private long chargeSlotRepairCount;

        // Public controls returned to the player's chosen slot after a temporary absence.
        internal long PlacementIntentRestoreCount => toolbar.RestoreCount;

        internal int PlacementIntentCount => toolbar.ArrangementCount;

        internal long NativeSlotInvalidationCount => toolbar.NativeInvalidationCount;

        internal bool IsPlacementRecorded(UnitEntityData unit) => unit?.UniqueId != null && toolbar.IsPlaced(unit.UniqueId);

        // A new native load begins within the same world (diagnostics only): the placement records are forgotten as a
        // freshly loaded world's are, so the first placement runs again.
        internal void BeginLoadedWorld()
        {
            ClearTargetingPresentation("load");
            toolbar.ResetPlacementRecords();
            initialPlacements.Clear();
        }

        // A selected native load begins (MountedPersistenceService, at its iterator's first step). The outgoing world keeps
        // its records until native loading replaces the player object; loadOwner is the only scope that can end it.
        internal void BeginSelectedLoad(object loadOwner)
        {
            ClearTargetingPresentation("load");
            initialPlacements.Clear();
            toolbar.BeginSelectedLoad(loadOwner);
        }

        // The owning load scope ended without native completion (canceled, failed or superseded).
        internal void AbandonLoadedWorld(object loadOwner) => toolbar.AbandonSelectedLoad(loadOwner);

        // Native UnitUISettings.GetSlot(index, unit) / CleanupBadSlots begins (exact prefixes; slotIndex -1 for the whole bar,
        // unit: GetSlot's own unit argument). Returns this invocation's operation for its own postfix (Harmony __state), or
        // null when it opened none.
        internal object BeginNativeBadSlotCleanup(UnitUISettings settings, int slotIndex = -1, UnitEntityData unit = null)
        {
            var owner = disposed || !enabled || mountStateAbility == null ? null : ResolveBarUnit(settings, unit);
            return toolbar.BeginNativeSlotOperation(owner, slotIndex);
        }

        // The operation returned normally (exact postfixes): only the operation its own prefix opened is completed.
        internal void EndNativeBadSlotCleanup(object operation) => toolbar.EndNativeSlotOperation(operation);

        // Native UnitUISettings.SetSlot is about to write this bar (exact prefix): every player edit from the action bar UI
        // and every CleanupBadSlots write passes through it. Lets the lifecycle pin what an unread retirement's bar held
        // before the write; it never settles, observes or writes anything.
        internal void BeforeNativeSlotWrite(UnitUISettings settings)
        {
            if (disposed || !enabled || mountStateAbility == null) return;
            toolbar.BeforeSlotWrite(ResolveBarUnit(settings, null));
        }

        // Native CleanupBadSlots has just written this slot through one of its own SetSlot call sites (redirected by
        // MountedPatchController's transpiler): recorded as native's actual write on the open operation of the bar's owner.
        internal void RecordNativeCleanupWrite(UnitUISettings settings, int index)
        {
            var owner = disposed || !enabled || mountStateAbility == null ? null : ResolveBarUnit(settings, null);
            toolbar.RecordNativeSlotWrite(owner, index);
        }

        // The game has just retrained this character and emptied his bar (the end of native Player.RespecCompanion).
        internal void AfterRetraining(UnitEntityData unit)
        {
            if (disposed || !enabled || mountStateAbility == null || areaSuspended || serializationSuspended) return;
            toolbar.AfterRetraining(unit);
        }

        // The unit whose bar a native slot operation reads, from the verified native relationship between the bar and its
        // owner, never from a slot's contents (a stale slot can name a discarded rider object): GetSlot's unit argument when
        // that unit's own bar is this one, else the settings' Owner (UnitUISettings.Owner, the descriptor CleanupBadSlots
        // binds its writes to: installed contract), when its unit's bar is this one.
        private static UnitEntityData ResolveBarUnit(UnitUISettings settings, UnitEntityData unit)
        {
            if (settings == null) return null;
            if (unit != null && ReferenceEquals(unit.UISettings, settings)) return unit;
            var owner = settings.Owner?.Unit;
            return owner != null && ReferenceEquals(owner.UISettings, settings) ? owner : null;
        }

        // Every update: the adapter's own per-rider work, called by the lifecycle after the rider's bar was observed.
        private void PrepareRider(UnitEntityData unit)
        {
            ReconcileRetiredPrimaryReferences(unit);
            if (!ControlFactsSettled(unit)) RepairControlFacts(unit);
            MigrateLegacyChargeSlots(unit, false);
        }

        // One read of the unit's ability facts against every registered control: true when each control the unit gets now has
        // exactly one fact, an active one, and no other control has any. Nothing is written or allocated here, and the
        // answer is never remembered: the next update reads the facts again.
        private bool ControlFactsSettled(UnitEntityData unit)
        {
            var abilities = unit?.Descriptor?.Abilities;
            var present = 0;
            for (var index = 0; abilities != null && index < abilities.Count; index++)
            {
                // Anything that is no ability is the repair's to judge, too: its typed enumeration refuses it.
                if (!(abilities[index] is Ability fact)) return false;
                var blueprint = fact.Blueprint;
                for (var at = 0; at < RegisteredControlCount; at++)
                {
                    var control = RegisteredControl(at);
                    if (!ReferenceEquals(blueprint, control) || control == null) continue;
                    var bit = 1 << at;
                    // A duplicate or an inactive fact is the repair's to judge.
                    if ((present & bit) != 0 || !fact.Active) return false;
                    present |= bit;
                }
            }
            for (var at = 0; at < RegisteredControlCount; at++)
            {
                var control = RegisteredControl(at);
                if (control != null && ShouldLease(unit, ResolveKind(control)) != ((present & (1 << at)) != 0)) return false;
            }
            return true;
        }

        // Something differs: each control in registration order, its facts collected completely before the first is removed,
        // and each decision read again right before its own writes (a fact callback may have changed what the next one needs).
        private void RepairControlFacts(UnitEntityData unit)
        {
            foreach (var ability in EnumerateBlueprints())
            {
                var kind = ResolveKind(ability);
                var desired = ShouldLease(unit, kind);
                var facts = unit?.Descriptor?.Abilities?.Enumerable
                    .Where(item => ReferenceEquals(item.Blueprint, ability)).ToList() ?? new List<Ability>();
                if (desired && facts.Count == 1 && facts[0].Active) continue;
                foreach (var fact in facts) unit.Descriptor.Abilities.RemoveFact(fact);
                if (!desired) continue;
                var added = unit.Descriptor.Abilities.AddFact(ability, null) as Ability;
                if (added == null || !added.Active || !ReferenceEquals(added.Blueprint, ability))
                    throw new InvalidOperationException("The exact native control fact could not be leased: " + ability.name + ".");
                logger.Info("Native mounted control fact leased: ability=" + ability.name + "; unitId=" + unit.UniqueId + ".");
            }
        }

        // F2: an older Mounted Charge binding becomes the rider's own stock Charge in the same slot (when that Charge is
        // available and not already on the bar); otherwise it is emptied. Every other slot keeps its content and position.
        // clearOtherManaged: the reserve sweep also clears every other exact KMC binding that is not the public control.
        private void MigrateLegacyChargeSlots(UnitEntityData unit, bool clearOtherManaged)
        {
            var slots = unit?.UISettings?.Slots;
            if (slots == null || unit.Descriptor?.Abilities == null) return;
            var changed = false;
            for (var index = 0; index < slots.Length; index++)
            {
                var kind = ResolveKind((slots[index] as MechanicActionBarSlotAbility)?.Ability?.Blueprint);
                if (kind == NativeMountedControlKind.None || MountedControlSlotPolicy.IsPublicControlKind(kind)) continue;
                var charge = MountedControlSlotPolicy.RepairLiveSlot(kind) == MountedControlSlotRepair.StockCharge;
                if (!charge && !clearOtherManaged) continue;
                var replacement = charge ? ResolveStockChargeForSlot(unit, slots) : null;
                unit.UISettings.SetSlot(replacement == null
                    ? (MechanicActionBarSlot)new MechanicActionBarSlotEmpty { Unit = unit }
                    : new MechanicActionBarSlotAbility { Unit = unit, Ability = replacement }, index);
                changed = true;
                if (!charge) continue;
                chargeSlotRepairCount++;
                logger.Info("Old KMC control slot repaired: unitId=" + unit.UniqueId + "; slot=" + index + "; from=" + kind +
                    "; to=" + (replacement == null ? "empty" : replacement.Blueprint.name) + ".");
            }
            if (changed) MarkBarChanged(unit);
        }

        // legacySchema: the held schema-2 writer only knows kinds 1-4, so the public control is written as the shell it
        // runs now and F2's placement records are omitted.
        // includeAbsentIntent: the owned save archive, which carries every rider's arrangement, live or pending (for example
        // a companion on the capital's reserve roster), as kind-6 rows and one placement record (MountedToolbarLifecycle).
        internal SavedMountedSlot[] CapturePersistentSlots(bool legacySchema = false, bool includeAbsentIntent = false)
        {
            var result = new List<SavedMountedSlot>();
            if (PersistentRowsSuppressed != null && PersistentRowsSuppressed()) return result.ToArray();
            // The lifecycle prepares the capture (every placement bar observed now) and names the units that author rows,
            // before either category of row is produced.
            var authors = new List<UnitEntityData>();
            var publicRows = toolbar.CaptureRows(includeAbsentIntent, authors);
            CaptureOtherLiveSlots(result, legacySchema, authors);
            if (!legacySchema)
                foreach (var row in publicRows)
                    result.Add(new SavedMountedSlot { ActorId = row.ActorId, Index = row.Index, Kind = row.Kind });
            return result.ToArray();
        }

        // The live callable rows of every exact KMC binding other than the public control (and, for the held legacy writer,
        // the public control as its current shell), of the authoring units only: a former object kept by pair custody
        // never writes a row for its character's current instance.
        private void CaptureOtherLiveSlots(List<SavedMountedSlot> result, bool legacySchema, IEnumerable<UnitEntityData> authors)
        {
            foreach (var unit in authors)
            {
                var slots = unit?.UISettings?.Slots;
                if (slots == null) continue;
                // Saved indices are bounded to 0-127 by the archive contract; a binding further out is not persisted.
                for (var i = 0; i < slots.Length && i <= 127; i++)
                {
                    var kind = ResolveKind((slots[i] as MechanicActionBarSlotAbility)?.Ability?.Blueprint);
                    if (!legacySchema && MountedControlSlotPolicy.IsPublicControlKind(kind)) continue;
                    if (!IsCallableLiveBinding(unit, slots[i] as MechanicActionBarSlotAbility, kind)) continue;
                    var savedKind = legacySchema && kind == NativeMountedControlKind.MountState
                        ? (int)ResolveMountStateIntent(unit) : (int)kind;
                    if (legacySchema && savedKind > MountedControlSlotPolicy.SavedMountPrimary) continue;
                    result.Add(new SavedMountedSlot { ActorId = unit.UniqueId, Index = i, Kind = savedKind });
                }
            }
        }

        // Callable live data of an exact KMC binding: the rider still gets that control, its fact is active, and the slot
        // holds that fact's own data cast by the rider. Native hotbars can retain AbilityData after its runtime fact was
        // removed by a real dismount; that is not a live binding and must not require inventing a fact after loading.
        private bool IsCallableLiveBinding(UnitEntityData unit, MechanicActionBarSlotAbility slot, NativeMountedControlKind kind)
        {
            var ability = slot?.Ability;
            if (unit == null || ability == null || kind == NativeMountedControlKind.None || !ShouldLease(unit, kind)) return false;
            var fact = unit.Descriptor?.Abilities?.GetAbility(ability.Blueprint);
            return fact != null && fact.Active && ReferenceEquals(fact.Data, ability) && ability.Caster?.Unit == unit;
        }

        private static IEnumerable<MountedToolbarRow> PlacementRows(SavedMountedSlot[] bindings) =>
            bindings.Select(row => new MountedToolbarRow { ActorId = row.ActorId, Index = row.Index, Kind = row.Kind });

        internal bool SeedLoadedPlacement(MountedArchiveData archive, string campaign, string area) =>
            toolbar.SeedLoadedPlacement(archive.CampaignId, archive.AreaId, campaign, area, PlacementRows(archive.Slots));

        // loadedWorld: the rows of a freshly loaded save, which initialise the arrangements. Otherwise the rows replay a
        // capture made earlier in this same world (area transfer, retained remount): an arrangement observed since wins.
        // The public control returns through the lifecycle's update; the other exact KMC rows are restored here as before.
        internal void RestorePersistentSlots(SavedMountedSlot[] bindings, bool loadedWorld)
        {
            bindings = bindings ?? new SavedMountedSlot[0];
            toolbar.SeedFromRows(PlacementRows(bindings), loadedWorld);
            restoringSlots = true;
            try
            {
                Update();
                var candidates = CollectCandidateUnits();
                foreach (var binding in bindings)
                {
                    var repair = MountedControlSlotPolicy.RestoreSavedSlot(binding.Kind);
                    if (binding.Kind == MountedControlSlotPolicy.SavedPlacementRecord || repair == MountedControlSlotRepair.MountState) continue;
                    var units = candidates.Where(u => u.UniqueId == binding.ActorId).ToArray();
                    if (units.Length != 1) continue;
                    var unit = units[0];
                    var slots = unit.UISettings?.Slots;
                    if (slots == null || binding.Index < 0 || binding.Index >= slots.Length) continue;
                    var current = slots[binding.Index];
                    if (ResolveKind((current as MechanicActionBarSlotAbility)?.Ability?.Blueprint) == (NativeMountedControlKind)binding.Kind) continue;
                    if (current != null && !(current is MechanicActionBarSlotEmpty)) continue;
                    AbilityData restored = null;
                    if (repair == MountedControlSlotRepair.StockCharge) restored = ResolveStockChargeForSlot(unit, slots);
                    else
                    {
                        var blueprint = EnumerateBlueprints().SingleOrDefault(b => (int)ResolveKind(b) == binding.Kind);
                        var fact = blueprint == null ? null : unit.Descriptor.Abilities.GetAbility(blueprint);
                        if (fact != null && fact.Active) restored = fact.Data;
                    }
                    if (restored == null) continue;
                    unit.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = unit, Ability = restored }, binding.Index);
                    MarkBarChanged(unit);
                    if (repair == MountedControlSlotRepair.Keep) continue;
                    chargeSlotRepairCount++;
                    logger.Info("Saved KMC control slot migrated: unitId=" + unit.UniqueId + "; slot=" + binding.Index +
                        "; savedKind=" + binding.Kind + "; to=" + restored.Blueprint.name + ".");
                }
            }
            finally
            {
                restoringSlots = false;
            }
        }

        // The save scope's leases of exact KMC bindings other than the public control (whose slots the lifecycle keeps
        // pending and returns itself). A lease goes back when its placeholder is still in the slot and its fact is active.
        private void ClearSerializationHotbarLeases(bool restore)
        {
            foreach (var lease in hotbarSerializationLeases)
            {
                var slots = lease.Unit?.UISettings?.Slots;
                if (slots == null || lease.Index < 0 || lease.Index >= slots.Length || !ReferenceEquals(slots[lease.Index], lease.Placeholder)) continue;
                var fact = lease.Unit.Descriptor?.Abilities?.GetAbility(lease.Blueprint);
                if (!restore || fact == null || !fact.Active) continue;
                lease.Unit.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = lease.Unit, Ability = fact.Data }, lease.Index);
                MarkBarChanged(lease.Unit);
            }
            hotbarSerializationLeases.Clear();
        }

        private int CountManagedHotbarSlots(UnitEntityData unit)
        {
            var slots = unit?.UISettings?.Slots;
            return slots == null ? 0 : slots.Count(slot =>
                ResolveKind((slot as MechanicActionBarSlotAbility)?.Ability?.Blueprint) != NativeMountedControlKind.None);
        }

        // This exact unit instance is one of the current world's player characters: in the party, its detached part, or
        // the reserve (remote) roster the capital moves companions to. Ex-companions, units gone from every roster and an
        // earlier world's objects (a load replaces them, keeping actor ids) are not.
        private static bool IsOnPlayerRoster(UnitEntityData unit)
        {
            var player = Game.Instance?.Player;
            if (player == null || unit == null) return false;
            return !Holds(player.ExCompanions, unit) &&
                (Holds(player.PartyCharacters, unit) || Holds(player.RemoteCompanions, unit) || Holds(player.DetachedPartyCharacters, unit));
        }

        private static bool Holds(List<UnitReference> list, UnitEntityData unit)
        {
            if (list == null) return false;
            foreach (var reference in list) if (ReferenceEquals(reference.Value, unit)) return true;
            return false;
        }

        // CTRL-03: the native new-ability placement reads the visible main bar through native GetSlot (which also runs
        // native's own bad-slot replacement) and records what it saw. Observation only.
        private int SelectInitialPlacementSlot(UnitEntityData unit)
        {
            var empty = new bool[MountedControlSlotPolicy.MainBarSlotCount];
            var before = new string[empty.Length];
            for (var index = 0; index < empty.Length; index++)
            {
                var slot = unit.UISettings.GetSlot(index, unit);
                empty[index] = slot is MechanicActionBarSlotEmpty;
                before[index] = empty[index] ? "" : (slot as MechanicActionBarSlotAbility)?.Ability?.Blueprint?.AssetGuid ?? slot?.GetType().Name ?? "";
            }
            var chosen = MountedControlSlotPolicy.SelectInitialPlacementIndex(empty);
            if (initialPlacements.Count < 32)
                initialPlacements.Add(new InitialPlacementObservation { UnitId = unit.UniqueId, Index = chosen, Frame = Time.frameCount, MainBarBefore = before });
            if (chosen < 0) logger.Info("Mount / Dismount was not placed: the main action bar is full; unitId=" + unit.UniqueId + ".");
            else logger.Info("Mount / Dismount placed once on the main action bar: unitId=" + unit.UniqueId + "; slot=" + chosen + ".");
            return chosen;
        }

        private sealed class ToolbarHost : IMountedToolbarHost<UnitEntityData>
        {
            private readonly NativeMountedControlService service;

            internal ToolbarHost(NativeMountedControlService service) { this.service = service; }

            public object CurrentWorld => service.toolbarRoster.CurrentPlayer();

            public IList<UnitEntityData> CurrentRiders() => service.toolbarRoster.Riders;

            public IList<UnitEntityData> ReserveOwners() => service.toolbarRoster.Reserve;

            public UnitEntityData PersistentPet(UnitEntityData owner)
            {
                var pet = owner?.Descriptor?.Pet;
                return pet?.Descriptor != null && pet.Descriptor.IsPet && ReferenceEquals(pet.Descriptor.Master.Value, owner) ? pet : null;
            }

            public bool IsPet(UnitEntityData unit) => unit?.Descriptor == null || unit.Descriptor.IsPet;

            public string ActorId(UnitEntityData unit) => unit?.UniqueId;

            public string PetLink(UnitEntityData unit) => unit?.Descriptor?.PetUniqueId;

            public bool OnPlayerRoster(UnitEntityData unit) => IsOnPlayerRoster(unit);

            public UnitEntityData ResolveCharacter(string actorId)
            {
                var characters = Game.Instance?.Player?.AllCharacters;
                if (characters == null || !MountedSaveData.ActorId(actorId)) return null;
                UnitEntityData match = null;
                foreach (var unit in characters)
                {
                    if (unit == null || unit.UniqueId != actorId) continue;
                    if (match != null) return null;
                    match = unit;
                }
                return match;
            }

            public bool ControlDesired(UnitEntityData unit) =>
                service.mountStateAbility != null && service.ShouldLease(unit, NativeMountedControlKind.MountState);

            public bool ControlLive(UnitEntityData unit)
            {
                var fact = service.mountStateAbility == null ? null : unit?.Descriptor?.Abilities?.GetAbility(service.mountStateAbility);
                return fact != null && fact.Active;
            }

            public void PrepareRider(UnitEntityData unit) => service.PrepareRider(unit);

            public int SlotCount(UnitEntityData unit) => unit?.UISettings?.Slots?.Length ?? 0;

            private static MechanicActionBarSlot Slot(UnitEntityData unit, int index)
            {
                var slots = unit?.UISettings?.Slots;
                return slots == null || index < 0 || index >= slots.Length ? null : slots[index];
            }

            public MountedToolbarSlot ReadSlot(UnitEntityData unit, int index)
            {
                var slot = Slot(unit, index);
                if (slot == null || slot is MechanicActionBarSlotEmpty) return MountedToolbarSlot.Empty;
                var kind = service.ResolveKind((slot as MechanicActionBarSlotAbility)?.Ability?.Blueprint);
                if (kind == NativeMountedControlKind.None) return MountedToolbarSlot.Ordinary;
                if (kind == NativeMountedControlKind.MountState) return MountedToolbarSlot.PublicControl;
                return MountedControlSlotPolicy.IsPublicControlKind(kind) ? MountedToolbarSlot.LegacyAlias : MountedToolbarSlot.OtherManaged;
            }

            public object SlotIdentity(UnitEntityData unit, int index) => Slot(unit, index);

            public bool IsNativeEmptySlot(UnitEntityData unit, int index)
            {
                var empty = Slot(unit, index) as MechanicActionBarSlotEmpty;
                return empty != null && ReferenceEquals(empty.Unit, unit);
            }

            // Only the public control or a supported Mount / Dismount alias: a callable Mounted Charge or another KMC command
            // is never a public binding.
            public bool HoldsLiveBinding(UnitEntityData unit, int index)
            {
                var slot = Slot(unit, index) as MechanicActionBarSlotAbility;
                var kind = service.ResolveKind(slot?.Ability?.Blueprint);
                return MountedControlSlotPolicy.IsPublicControlKind(kind) && service.IsCallableLiveBinding(unit, slot, kind);
            }


            public void BindControl(UnitEntityData unit, int index)
            {
                var fact = service.mountStateAbility == null ? null : unit?.Descriptor?.Abilities?.GetAbility(service.mountStateAbility);
                if (fact == null || !fact.Active || unit.UISettings == null) return;
                unit.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = unit, Ability = fact.Data }, index);
            }

            public void ClearSlot(UnitEntityData unit, int index)
            {
                if (unit?.UISettings != null) unit.UISettings.SetSlot(new MechanicActionBarSlotEmpty { Unit = unit }, index);
            }

            public void BarChanged(UnitEntityData unit) => MarkBarChanged(unit);

            public void SanitizeOtherBindings(UnitEntityData unit, MountedToolbarBoundary boundary)
            {
                var slots = unit?.UISettings?.Slots;
                if (slots == null) return;
                if (boundary == MountedToolbarBoundary.ReserveSweep) { service.MigrateLegacyChargeSlots(unit, true); return; }
                var changed = false;
                for (var index = 0; index < slots.Length; index++)
                {
                    var blueprint = (slots[index] as MechanicActionBarSlotAbility)?.Ability?.Blueprint;
                    var kind = service.ResolveKind(blueprint);
                    if (kind == NativeMountedControlKind.None || MountedControlSlotPolicy.IsPublicControlKind(kind)) continue;
                    // An older Mounted Charge becomes the unit's own stock Charge in its slot before any sweep destroys it (the
                    // established F2 migration: only when that Charge is available and not already on the bar), so a save
                    // first keeps it as an update first would.
                    var stock = MountedControlSlotPolicy.RepairLiveSlot(kind) == MountedControlSlotRepair.StockCharge && unit.Descriptor?.Abilities != null
                        ? ResolveStockChargeForSlot(unit, slots) : null;
                    if (stock != null)
                    {
                        unit.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = unit, Ability = stock }, index);
                        service.chargeSlotRepairCount++;
                        changed = true;
                        continue;
                    }
                    var placeholder = new MechanicActionBarSlotEmpty { Unit = unit };
                    // A save scope leases the binding back afterwards; every other boundary clears it.
                    if (boundary == MountedToolbarBoundary.Save)
                        service.hotbarSerializationLeases.Add(new HotbarSerializationLease(unit, index, blueprint, placeholder));
                    unit.UISettings.SetSlot(placeholder, index);
                    changed = true;
                }
                if (changed) MarkBarChanged(unit);
            }

            public void ClearManagedAutoUse(UnitEntityData unit, MountedToolbarBoundary boundary)
            {
                if (unit == null) return;
                var kind = service.ResolveKind(unit.AutoUseAbility?.Blueprint);
                if (kind == NativeMountedControlKind.None) return;
                // An update keeps the unchanged per-rider rule (the public control, its older aliases and the older Mounted
                // Charge; retired helpers have their own rule); a sanitation boundary clears any exact KMC selection.
                if (boundary == MountedToolbarBoundary.Update && kind != NativeMountedControlKind.MountState &&
                    kind != NativeMountedControlKind.MountCompanion && kind != NativeMountedControlKind.Dismount &&
                    kind != NativeMountedControlKind.MountedCharge) return;
                unit.AutoUseAbility = null;
            }

            public void RemoveManagedFacts(UnitEntityData unit)
            {
                var abilities = unit?.Descriptor?.Abilities;
                if (abilities == null) return;
                foreach (var blueprint in service.EnumerateBlueprints())
                    foreach (var fact in abilities.Enumerable.Where(item => ReferenceEquals(item.Blueprint, blueprint)).ToList())
                        abilities.RemoveFact(fact);
            }

            public bool InitialPlacementAllowed(UnitEntityData unit)
            {
                var settled = !service.restoringSlots && (service.PlacementSettled == null || service.PlacementSettled());
                var autofill = Kingmaker.UI.SettingsUI.SettingsRoot.Instance?.AutofillActionbarSlots?.CurrentValue == true;
                return unit?.UISettings != null && MountedControlSlotPolicy.ShouldAttemptInitialPlacement(ControlLive(unit), false, settled, autofill);
            }

            public int SelectInitialPlacementSlot(UnitEntityData unit) => service.SelectInitialPlacementSlot(unit);
        }
    }
}
