// Offline wiring fixture of the toolbar adapter (review R1-F14). scripts/Test-ToolbarLifecycleMutations.ps1 compiles the
// actual production file src/KingmakerMountedCombat/Integration/NativeMountedControlService.Toolbar.cs (its ToolbarHost,
// roster adapter, save-scope and area forwarding, native slot brackets, archive capture and restore) together with the
// production lifecycle and this file. Everything below is a labeled substitute:
// - the Kingmaker types the adapter touches (Game, Player, UnitEntityData, UnitUISettings, slots, facts, AbilityData), as
//   minimal in-memory facades;
// - the members of NativeMountedControlService that live in its main file (Update, blueprints, ShouldLease, ResolveKind,
//   leases, logger), reduced to what the adapter calls. Update mirrors the main file's order (Housekeeping, the
//   disabled/suspended gates, Reconcile).
// The checks drive the service's own entry points; a wiring mutation in the adapter file must make a named check fail.
// Not native evidence.
using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;

namespace UnityEngine
{
    public static class Time { public static int frameCount; }
}

namespace Kingmaker.UnitLogic.Abilities.Blueprints
{
    public sealed class BlueprintAbility
    {
        public string name;
        public string AssetGuid;
    }
}

namespace Kingmaker.EntitySystem.Entities
{
    using Kingmaker.UI.UnitSettings;
    using Kingmaker.UnitLogic.Abilities;

    public struct UnitReference
    {
        // Called at every resolution, as native code can be.
        internal static Action Resolving;
        private readonly UnitEntityData value;
        public UnitEntityData Value { get { Resolving?.Invoke(); return value; } }
        public UnitReference(UnitEntityData value) { this.value = value; }
    }

    public sealed class UnitDescriptor
    {
        public UnitEntityData Unit;
        public UnitEntityData Pet;
        public bool IsPet;
        public UnitReference Master;
        public string PetUniqueId;
        public AbilityCollection Abilities;
    }

    public sealed class UnitEntityData
    {
        public string UniqueId;
        public UnitUISettings UISettings;
        public UnitDescriptor Descriptor;
        public AbilityData AutoUseAbility;

        public UnitEntityData(string id)
        {
            UniqueId = id;
            UISettings = new UnitUISettings();
            Descriptor = new UnitDescriptor { Unit = this };
            Descriptor.Abilities = new AbilityCollection(Descriptor);
            UISettings.Owner = Descriptor;
        }
    }
}

namespace Kingmaker.UnitLogic.Abilities
{
    using Kingmaker.EntitySystem.Entities;
    using Kingmaker.UnitLogic.Abilities.Blueprints;

    public sealed class AbilityData
    {
        public BlueprintAbility Blueprint;
        public UnitDescriptor Caster;
    }

    public sealed class Ability
    {
        public BlueprintAbility Blueprint;
        public bool Active;
        public AbilityData Data;
    }

    public sealed class AbilityCollection
    {
        private readonly UnitDescriptor owner;
        private readonly List<Ability> facts = new List<Ability>();
        public AbilityCollection(UnitDescriptor owner) { this.owner = owner; }
        // FactCollection.Count and its indexer (installed contract: public, the facts in place, no copy).
        public int Count => facts.Count;
        public Ability this[int index] => facts[index];
        // Counted: a settled update reads the facts in place and never enumerates or writes them.
        public static int Enumerations, Writes;
        public IEnumerable<Ability> Enumerable { get { Enumerations++; return facts.ToArray(); } }
        public Ability GetAbility(BlueprintAbility blueprint) => facts.FirstOrDefault(fact => ReferenceEquals(fact.Blueprint, blueprint));
        public void RemoveFact(Ability fact) { Writes++; facts.Remove(fact); FactRemoved?.Invoke(owner, fact); }
        // Native fact callbacks (EventBus) run inside the removal and the addition.
        public static Action<UnitDescriptor, Ability> FactRemoved, FactAdded;
        public object AddFact(BlueprintAbility blueprint, object context)
        {
            var fact = new Ability { Blueprint = blueprint, Active = true, Data = new AbilityData { Blueprint = blueprint, Caster = owner } };
            Writes++;
            facts.Add(fact);
            FactAdded?.Invoke(owner, fact);
            return fact;
        }
    }
}

namespace Kingmaker.UI.UnitSettings
{
    using Kingmaker.EntitySystem.Entities;
    using Kingmaker.UnitLogic.Abilities;

    public class MechanicActionBarSlot { public UnitEntityData Unit; }
    public sealed class MechanicActionBarSlotEmpty : MechanicActionBarSlot { }
    public sealed class MechanicActionBarSlotAbility : MechanicActionBarSlot { public AbilityData Ability; }

    public sealed class UnitUISettings
    {
        // UnitUISettings.Owner: the descriptor whose bar this is (installed contract: CleanupBadSlots binds through it).
        public UnitDescriptor Owner { get; set; }
        public MechanicActionBarSlot[] Slots = new MechanicActionBarSlot[140];
        public int DirtyCount;
        // KMC's Harmony prefix on the exact native SetSlot (MountedPatchController.SlotWritePrefix, mirrored): every write,
        // KMC's own included, reaches the service's BeforeNativeSlotWrite first.
        public static Action<UnitUISettings> SetSlotPrefix;
        public void SetSlot(MechanicActionBarSlot slot, int index) { SetSlotPrefix?.Invoke(this); Slots[index] = slot; }
        public MechanicActionBarSlot GetSlot(int index, UnitEntityData unit) =>
            Slots[index] ?? (Slots[index] = new MechanicActionBarSlotEmpty { Unit = unit });
        public void SetDirty() { DirtyCount++; }
    }
}

namespace Kingmaker.UI.SettingsUI
{
    public sealed class SettingsValue { public bool CurrentValue = true; }
    public sealed class SettingsRoot
    {
        public static SettingsRoot Instance = new SettingsRoot();
        public SettingsValue AutofillActionbarSlots = new SettingsValue();
    }
}

namespace Kingmaker
{
    using Kingmaker.EntitySystem.Entities;

    public sealed class Player
    {
        public List<UnitReference> PartyCharacters = new List<UnitReference>();
        public List<UnitReference> RemoteCompanions = new List<UnitReference>();
        public List<UnitReference> DetachedPartyCharacters = new List<UnitReference>();
        public List<UnitReference> ExCompanions = new List<UnitReference>();
        // Player.AllCharacters: the roster characters and their pets.
        public IEnumerable<UnitEntityData> AllCharacters
        {
            get
            {
                var owners = PartyCharacters.Concat(RemoteCompanions).Concat(DetachedPartyCharacters).Select(reference => reference.Value).ToList();
                return owners.Concat(owners.Where(unit => unit.Descriptor.Pet != null).Select(unit => unit.Descriptor.Pet)).Distinct().ToList();
            }
        }
    }

    public sealed class Game
    {
        public static Game Instance = new Game();
        public Player Player;
    }
}

namespace KingmakerMountedCombat.Integration
{
    using Kingmaker.EntitySystem.Entities;
    using Kingmaker.UI.UnitSettings;
    using Kingmaker.UnitLogic.Abilities;
    using Kingmaker.UnitLogic.Abilities.Blueprints;

    // Substitute: the archive row DTO and actor-id check (MountedSaveData.cs).
    internal sealed class MountedArchiveData { public string CampaignId, AreaId; public SavedMountedSlot[] Slots; }
    internal sealed class SavedMountedSlot { public string ActorId; public int Index; public int Kind; }
    internal static class MountedSaveData { internal static bool ActorId(string id) => !string.IsNullOrEmpty(id); }

    // Substitute: the pair registry's owners (relationship.Ownership.Owners).
    internal sealed class PairOwner { public UnitEntityData Rider = null, Mount = null; }
    internal sealed class PairOwnership
    {
        public List<PairOwner> Owners = new List<PairOwner>();
        public int OwnerCount => Owners.Count;
        public PairOwner OwnerAt(int index) => Owners[index];
    }
    internal sealed class GameMountedRelationshipService { public PairOwnership Ownership = new PairOwnership(); }

    internal sealed class FixtureLogger { internal readonly List<string> Lines = new List<string>(); internal void Info(string line) => Lines.Add(line); }

    // Substitute of the members NativeMountedControlService keeps in its main file.
    internal sealed partial class NativeMountedControlService
    {
        internal static readonly BlueprintAbility MountStateBlueprint = new BlueprintAbility { name = "KMC_MountState", AssetGuid = "state" };
        internal static readonly BlueprintAbility MountPrimaryBlueprint = new BlueprintAbility { name = "KMC_MountPrimary", AssetGuid = "mp" };
        internal static readonly BlueprintAbility MountedChargeBlueprint = new BlueprintAbility { name = "KMC_MountedCharge", AssetGuid = "mc" };
        internal static readonly BlueprintAbility StockChargeBlueprint = new BlueprintAbility { name = "Charge", AssetGuid = "charge" };
        // The older Mount / Dismount controls (supported aliases of the public control).
        internal static readonly BlueprintAbility MountBlueprint = new BlueprintAbility { name = "KMC_Mount", AssetGuid = "mount" };
        internal static readonly BlueprintAbility DismountBlueprint = new BlueprintAbility { name = "KMC_Dismount", AssetGuid = "dismount" };
        // A rider that gets the Mounted Charge command (Charge enabled on a mounted rider).
        internal bool LeaseCharge;

        private readonly BlueprintAbility mountStateAbility = MountStateBlueprint;
        private readonly FixtureLogger logger = new FixtureLogger();
        internal readonly GameMountedRelationshipService relationship = new GameMountedRelationshipService();
        private readonly List<HotbarSerializationLease> hotbarSerializationLeases = new List<HotbarSerializationLease>();
        private readonly List<InitialPlacementObservation> initialPlacements = new List<InitialPlacementObservation>();
        private bool disposed = false, enabled, serializationSuspended, restoringSlots;
        internal Func<bool> PlacementSettled { get; set; }
        internal Func<bool> PersistentRowsSuppressed { get; set; }

        internal NativeMountedControlService() { CreateToolbarLifecycle(); UnitUISettings.SetSlotPrefix = BeforeNativeSlotWrite; }

        internal sealed class InitialPlacementObservation { internal string UnitId; internal int Index; internal int Frame; internal string[] MainBarBefore; }

        private sealed class HotbarSerializationLease
        {
            public HotbarSerializationLease(UnitEntityData unit, int index, BlueprintAbility blueprint, MechanicActionBarSlotEmpty placeholder)
            { Unit = unit; Index = index; Blueprint = blueprint; Placeholder = placeholder; }
            public UnitEntityData Unit { get; }
            public int Index { get; }
            public BlueprintAbility Blueprint { get; }
            public MechanicActionBarSlotEmpty Placeholder { get; }
        }

        internal void FixtureEnable() { enabled = true; toolbar.Enable(); Update(); }

        // Enabled without a first update (a native operation can precede the first scan).
        internal void FixtureEnableWithoutUpdate() { enabled = true; toolbar.Enable(); }

        // The production ToolbarHost's public-binding predicate, reached directly (this substitute is part of the service).
        internal bool FixtureHostHoldsLiveBinding(UnitEntityData unit, int index) => new ToolbarHost(this).HoldsLiveBinding(unit, index);

        internal void FixtureDisable() { enabled = false; toolbar.Disable(); toolbarRoster.Release(); ClearSerializationHotbarLeases(false); }

        internal bool FixtureHoldsRoster => toolbarRoster.Holds;
        internal IList<UnitEntityData> FixtureRiders => new ToolbarHost(this).CurrentRiders();
        internal IList<UnitEntityData> FixtureReserve => new ToolbarHost(this).ReserveOwners();
        internal UnitEntityData FixtureResolve(string id) => new ToolbarHost(this).ResolveCharacter(id);
        // The two lists built from the rosters directly, as every request built them before the view existed.
        internal List<UnitEntityData> FixtureFreshRiders => CollectCurrentCandidateUnits();
        internal List<UnitEntityData> FixtureFreshReserve => ReserveRosterUnits(CollectCurrentCandidateUnits());

        // As production built the reserve before the view existed.
        // The current world's player characters on the reserve (remote) roster or detached, that are not candidates now.
        private static List<UnitEntityData> ReserveRosterUnits(List<UnitEntityData> candidates)
        {
            var result = new List<UnitEntityData>();
            var player = Kingmaker.Game.Instance?.Player;
            if (player == null) return result;
            foreach (var list in new[] { player.RemoteCompanions, player.DetachedPartyCharacters })
            {
                if (list == null) continue;
                foreach (var reference in list)
                {
                    var unit = reference.Value;
                    if (unit?.UniqueId == null || candidates.Contains(unit) || result.Contains(unit) || !IsOnPlayerRoster(unit)) continue;
                    result.Add(unit);
                }
            }
            return result;
        }

        // The main file's Update order: housekeeping before the gates, then the lifecycle's reconciliation.
        internal void Update()
        {
            toolbar.Housekeeping();
            if (disposed || !enabled || serializationSuspended || areaSuspended) return;
            toolbar.Reconcile();
        }

        private void ClearTargetingPresentation(string reason) { }
        internal bool FixtureCancelFails;
        private void CancelPendingNativeControls(CleanupTrigger trigger) { if (FixtureCancelFails) throw new InvalidOperationException("cancel"); }
        private void ReconcileRetiredPrimaryReferences(UnitEntityData unit) { }
        private NativeMountedControlKind ResolveMountStateIntent(UnitEntityData unit) => NativeMountedControlKind.MountCompanion;

        private NativeMountedControlKind ResolveKind(BlueprintAbility ability) =>
            MountedControlSlotPolicy.ResolveExactKind(ability, MountBlueprint, DismountBlueprint, null, MountPrimaryBlueprint, MountedChargeBlueprint, mountStateAbility);

        private IEnumerable<BlueprintAbility> EnumerateBlueprints()
        {
            yield return MountPrimaryBlueprint;
            yield return MountedChargeBlueprint;
            yield return mountStateAbility;
        }

        // The main file's in-place reading of the same controls in the same order.
        private const int RegisteredControlCount = 3;
        private BlueprintAbility RegisteredControl(int index) =>
            index == 0 ? MountPrimaryBlueprint : index == 1 ? MountedChargeBlueprint : index == 2 ? mountStateAbility : null;

        // The public control (and, with LeaseCharge, the Mounted Charge command) is leased to an owner of a pet that names it
        // as master.
        private bool ShouldLease(UnitEntityData unit, NativeMountedControlKind kind) =>
            (kind == NativeMountedControlKind.MountState || LeaseCharge && kind == NativeMountedControlKind.MountedCharge) &&
            unit?.Descriptor?.Pet != null && ReferenceEquals(unit.Descriptor.Pet.Descriptor.Master.Value, unit);

        private static void MarkBarChanged(UnitEntityData unit) => unit.UISettings?.SetDirty();

        private static void AddUnique(List<UnitEntityData> units, UnitEntityData unit)
        {
            if (unit != null && !units.Contains(unit)) units.Add(unit);
        }

        private static AbilityData ResolveStockChargeForSlot(UnitEntityData unit, MechanicActionBarSlot[] slots)
        {
            var charge = unit.Descriptor.Abilities.GetAbility(StockChargeBlueprint);
            if (charge == null || !charge.Active) return null;
            return slots.Any(slot => ReferenceEquals((slot as MechanicActionBarSlotAbility)?.Ability?.Blueprint, StockChargeBlueprint)) ? null : charge.Data;
        }
    }
}

namespace KingmakerMountedCombat.Tests
{
    using Kingmaker;
    using Kingmaker.EntitySystem.Entities;
    using Kingmaker.UI.UnitSettings;
    using Kingmaker.UnitLogic.Abilities;

    internal static class ToolbarAdapterWiringFixture
    {
        private static int passed, failed;

        private static void True(bool value, string message) { if (!value) throw new Exception(message); }

        private static void Check(string name, Action body)
        {
            try { body(); passed++; Console.WriteLine("PASS wiring: " + name); }
            catch (Exception error) { failed++; Console.WriteLine("FAIL wiring: " + name + ": " + error.Message); }
        }

        private static Player NewWorld()
        {
            var player = new Player();
            Game.Instance.Player = player;
            return player;
        }

        // A character with its persistent pet (IsPet, master = owner, pet link set).
        private static UnitEntityData Owner(string id)
        {
            // A text of its own for each object, as after a load: equal ids, never the same string.
            var owner = new UnitEntityData(new string(id.ToCharArray()));
            var pet = new UnitEntityData("pet-" + id);
            pet.Descriptor.IsPet = true;
            pet.Descriptor.Master = new UnitReference(owner);
            owner.Descriptor.Pet = pet;
            owner.Descriptor.PetUniqueId = pet.UniqueId;
            return owner;
        }

        private static MechanicActionBarSlotAbility Binding(UnitEntityData unit, Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility blueprint, AbilityData data = null) =>
            new MechanicActionBarSlotAbility { Unit = unit, Ability = data ?? new AbilityData { Blueprint = blueprint, Caster = unit.Descriptor } };

        private static bool IsBlueprint(UnitEntityData unit, int index, Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility blueprint) =>
            ReferenceEquals((unit.UISettings.Slots[index] as MechanicActionBarSlotAbility)?.Ability?.Blueprint, blueprint);

        private static int[] Controls(UnitEntityData unit) => Enumerable.Range(0, unit.UISettings.Slots.Length)
            .Where(index => IsBlueprint(unit, index, NativeMountedControlService.MountStateBlueprint)).ToArray();

        // Native IsBad for an ability slot, as the fixture models it: the bar owner holds no active fact with this data.
        private static bool IsBad(UnitEntityData owner, MechanicActionBarSlot slot)
        {
            var ability = (slot as MechanicActionBarSlotAbility)?.Ability;
            return ability != null && !owner.Descriptor.Abilities.Enumerable.Any(fact => fact.Active && ReferenceEquals(fact.Data, ability));
        }

        // Native GetSlot(index, unit) through the service's prefix and postfix (the Harmony forwarders pass the unit argument
        // and the prefix's __state): a bad slot becomes an empty slot bound to the unit argument. throws: no postfix.
        private static void NativeGetSlot(NativeMountedControlService service, UnitUISettings settings, int index, UnitEntityData unit, bool throws = false)
        {
            var operation = service.BeginNativeBadSlotCleanup(settings, index, unit);
            if (IsBad(settings.Owner?.Unit ?? unit, settings.Slots[index])) settings.SetSlot(new MechanicActionBarSlotEmpty { Unit = unit }, index);
            if (!throws) service.EndNativeBadSlotCleanup(operation);
        }

        // Native CleanupBadSlots through the service's prefix and postfix: each bad ability slot is rebound to the owner's
        // active fact of its blueprint (a new slot with that fact's data), or emptied, both bound to Owner.Unit. Each write
        // is reported to the service as MountedPatchController's transpiled SetSlot call sites report it (a labeled mirror of
        // NativeCleanupSetSlot). throwAfter: native threw after that many writes (no postfix).
        private static void NativeCleanup(NativeMountedControlService service, UnitUISettings settings, int throwAfter = -1)
        {
            var operation = service.BeginNativeBadSlotCleanup(settings);
            var owner = settings.Owner.Unit;
            var writes = 0;
            for (var index = 0; index < settings.Slots.Length; index++)
            {
                var slot = settings.Slots[index];
                if (!IsBad(owner, slot)) continue;
                if (writes == throwAfter) return;
                var blueprint = ((MechanicActionBarSlotAbility)slot).Ability.Blueprint;
                var fact = owner.Descriptor.Abilities.Enumerable.FirstOrDefault(item => ReferenceEquals(item.Blueprint, blueprint) && item.Active);
                settings.SetSlot(fact == null ? (MechanicActionBarSlot)new MechanicActionBarSlotEmpty { Unit = owner }
                    : new MechanicActionBarSlotAbility { Unit = owner, Ability = fact.Data }, index);
                service.RecordNativeCleanupWrite(settings, index);
                writes++;
            }
            if (throwAfter < 0) service.EndNativeBadSlotCleanup(operation);
        }

        private static int[] Rows(SavedMountedSlot[] rows, string actorId, int kind) =>
            rows.Where(row => row.ActorId == actorId && row.Kind == kind).Select(row => row.Index).OrderBy(index => index).ToArray();

        // The owned archive's row validation (MountedArchiveData.ValidateSlots: the row bound, valid rows, and unique keys from
        // the production MountedControlSlotPolicy.SavedRowKey); the fixture's actor ids stand for the Guid keys.
        private static void ValidArchive(SavedMountedSlot[] rows, string message)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            True(MountedControlSlotPolicy.FitsArchive(rows.Length) && rows.All(row => MountedControlSlotPolicy.IsValidSavedRow(row.Index, row.Kind) &&
                keys.Add(MountedControlSlotPolicy.SavedRowKey(row.ActorId, row.Index, row.Kind))),
                message + ": the owned archive would reject these rows: " + string.Join(",", rows.Select(row => row.ActorId + ":" + row.Index + "/" + row.Kind)));
        }

        private static void Autofill(bool on) => Kingmaker.UI.SettingsUI.SettingsRoot.Instance.AutofillActionbarSlots.CurrentValue = on;

        // A rider arranged at slot (the automatic placement at 0 moved there, then one update).
        private static UnitEntityData ArrangedRider(Player player, NativeMountedControlService service, string id, int slot)
        {
            Autofill(true);
            var rider = Owner(id);
            player.PartyCharacters.Add(new UnitReference(rider));
            service.FixtureEnable();
            var slots = rider.UISettings.Slots;
            True(Controls(rider).SequenceEqual(new[] { 0 }), id + ": the automatic placement did not run.");
            slots[slot] = slots[0]; slots[0] = null;
            service.Update();
            True(Controls(rider).SequenceEqual(new[] { slot }), id + ": not arranged at " + slot + ".");
            return rider;
        }

        private static Ability Lease(UnitEntityData unit, Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility blueprint) =>
            (Ability)unit.Descriptor.Abilities.AddFact(blueprint, null);

        public static int Main()
        {
            // Both loads finish in management before Default presentation. The compiled contract
            // checks that both header capture and departure reach this same placement decision.
            foreach (var removed in new[] { false, true })
            foreach (var settlement in new[] { false, true })
            foreach (var occupied in new[] { false, true })
            {
                Check("management re-save " + (removed ? "removed" : "slot 9") + (settlement ? " via settlement" : " direct") +
                    (occupied ? " occupied" : " free"), () =>
                {
                    var service = new NativeMountedControlService();
                    var rider = ArrangedRider(NewWorld(), service, "R", 9);
                    if (removed) { rider.UISettings.Slots[9] = null; service.Update(); }
                    var expected = removed ? new int[0] : new[] { 9 };
                    var carried = service.CapturePersistentSlots();
                    service.SuspendAreaControls();
                    service.ResumeAreaControls();
                    Func<MountedArchiveData> save = () =>
                    {
                        var rows = service.CapturePersistentSlots(includeAbsentIntent: true);
                        ValidArchive(rows, "management save");
                        True(service.BeginSaveSerializationScope(), "could not begin serialization");
                        True(Controls(rider).Length == 0, "native save contains a mounted binding");
                        service.EndSaveSerializationScope();
                        return new MountedArchiveData { CampaignId = "C", AreaId = "K", Slots = rows };
                    };
                    Action load = () =>
                    {
                        service.PlacementSettled = () => false;
                        service.BeginSelectedLoad(new object());
                        rider = Owner("R");
                        NewWorld().PartyCharacters.Add(new UnitReference(rider));
                        service.Update();
                        True(Controls(rider).Length == 0, "autofill before presentation");
                    };
                    var first = save();
                    True(first.Slots.Length == (removed ? 1 : 2), "bad initial archive");
                    load();
                    True(service.SeedLoadedPlacement(first, "C", "K"), "save boundary refused A");
                    var second = save();
                    True(Rows(second.Slots, "R", MountedControlSlotPolicy.SavedMountState).SequenceEqual(expected) &&
                        Rows(second.Slots, "R", MountedControlSlotPolicy.SavedPlacementRecord).Length == 1, "B lost the selected arrangement");
                    load();
                    var ordinary = new MechanicActionBarSlot();
                    if (occupied) { rider.UISettings.Slots[9] = ordinary; expected = new int[0]; }
                    True(service.SeedLoadedPlacement(second, "C", "K"), "departure refused B");
                    service.PlacementSettled = () => true;
                    for (var hop = 0; hop < (settlement ? 2 : 1); hop++)
                    {
                        service.CapturePersistentSlots();
                        service.SuspendAreaControls();
                        service.ResumeAreaControls();
                    }
                    // Give the rider the entire original retained selection even if the new archive lost it.
                    service.RestorePersistentSlots(carried, false);
                    True(Controls(rider).SequenceEqual(expected), "second archive rows=" + second.Slots.Length +
                        ", retained rows=" + carried.Length + ", expected=[" + string.Join(",", expected) +
                        "], actual=[" + string.Join(",", Controls(rider)) + "]");
                    True(second.Slots.Length == first.Slots.Length, "re-save lost rows");
                    var third = save();
                    True(Rows(third.Slots, "R", MountedControlSlotPolicy.SavedMountState).SequenceEqual(expected) &&
                        Rows(third.Slots, "R", MountedControlSlotPolicy.SavedPlacementRecord).Length == 1, "third save changed");
                    if (occupied) True(ReferenceEquals(ordinary, rider.UISettings.Slots[9]), "ordinary binding overwritten");
                });
            }
            Check("kingdom departure seeds only the loaded area before resume and keeps a later edit", () =>
            {
                var service = new NativeMountedControlService();
                ArrangedRider(NewWorld(), service, "R", 6);
                service.BeginSelectedLoad(new object());
                var player = NewWorld();
                var rider = Owner("R");
                player.PartyCharacters.Add(new UnitReference(rider));
                var archive = new MountedArchiveData { CampaignId = "C", AreaId = "K", Slots = new[] {
                    new SavedMountedSlot { ActorId = "R", Index = 9, Kind = MountedControlSlotPolicy.SavedMountState },
                    new SavedMountedSlot { ActorId = "R", Index = 0, Kind = MountedControlSlotPolicy.SavedPlacementRecord } } };
                service.SeedLoadedPlacement(archive, "other", "K");
                service.SeedLoadedPlacement(archive, "C", "other");
                True(service.CapturePersistentSlots(false, true).Length == 0, "A different campaign or area seeded the toolbar.");
                service.SeedLoadedPlacement(archive, "C", "K");
                True(!Controls(rider).Any(), "Seeding ran Update on the outgoing area.");
                service.SuspendAreaControls();
                service.ResumeAreaControls();
                True(Controls(rider).SequenceEqual(new[] { 9 }), "Autofill ran before the saved rows.");
                var slots = rider.UISettings.Slots;
                slots[5] = slots[9]; slots[9] = null;
                service.Update();
                service.RestorePersistentSlots(archive.Slots, false);
                True(Controls(rider).SequenceEqual(new[] { 5 }), "Retained replay erased a newer edit.");
            });
            Check("a remote owner in pair custody and a detached owner: save and disable carry their slots and sanitize their pets", () =>
            {
                foreach (var boundary in new[] { "save", "disable" })
                {
                    var player = NewWorld();
                    var service = new NativeMountedControlService();
                    var remote = Owner("Remote");
                    var detached = Owner("Detached");
                    player.RemoteCompanions.Add(new UnitReference(remote));
                    player.DetachedPartyCharacters.Add(new UnitReference(detached));
                    service.relationship.Ownership.Owners.Add(new PairOwner { Rider = remote });
                    foreach (var owner in new[] { remote, detached })
                    {
                        owner.UISettings.SetSlot(Binding(owner, NativeMountedControlService.MountStateBlueprint), 5);
                        var pet = owner.Descriptor.Pet;
                        pet.UISettings.SetSlot(Binding(pet, NativeMountedControlService.MountPrimaryBlueprint), 2);
                        pet.AutoUseAbility = new AbilityData { Blueprint = NativeMountedControlService.MountPrimaryBlueprint };
                    }
                    service.FixtureEnable();
                    if (boundary == "save")
                    {
                        var rows = service.CapturePersistentSlots(false, true);
                        foreach (var owner in new[] { remote, detached })
                            True(rows.Count(row => row.ActorId == owner.UniqueId && row.Kind == MountedControlSlotPolicy.SavedMountState && row.Index == 5) == 1 &&
                                rows.Count(row => row.ActorId == owner.UniqueId && row.Kind == MountedControlSlotPolicy.SavedPlacementRecord) == 1,
                                owner.UniqueId + ": the archive does not carry slot 5 and one record.");
                        True(service.BeginSaveSerializationScope(), "The save scope did not begin.");
                    }
                    else service.FixtureDisable();
                    foreach (var owner in new[] { remote, detached })
                    {
                        var pet = owner.Descriptor.Pet;
                        True(!IsBlueprint(owner, 5, NativeMountedControlService.MountStateBlueprint), boundary + ": " + owner.UniqueId + " kept its KMC binding.");
                        True(!IsBlueprint(pet, 2, NativeMountedControlService.MountPrimaryBlueprint) && pet.AutoUseAbility == null,
                            boundary + ": " + pet.UniqueId + " kept a managed slot or auto-use.");
                    }
                    if (boundary == "save") service.EndSaveSerializationScope();
                }
            });
            Check("native GetSlot through the service brackets: an emptied chosen slot returns once; a removal stays", () =>
            {
                var player = NewWorld();
                var service = new NativeMountedControlService();
                var rider = Owner("Rider");
                player.PartyCharacters.Add(new UnitReference(rider));
                service.FixtureEnable();
                True(Controls(rider).SequenceEqual(new[] { 0 }), "The automatic placement did not run.");
                var slots = rider.UISettings.Slots;
                slots[9] = slots[0]; slots[0] = null;
                service.Update();
                var fact = rider.Descriptor.Abilities.GetAbility(NativeMountedControlService.MountStateBlueprint);
                fact.Active = false;
                // The Harmony prefix and postfix around native GetSlot(9), which empties the bad slot with an empty slot bound
                // to the unit.
                var operation = service.BeginNativeBadSlotCleanup(rider.UISettings, 9, rider);
                rider.UISettings.SetSlot(new MechanicActionBarSlotEmpty { Unit = rider }, 9);
                service.EndNativeBadSlotCleanup(operation);
                fact.Active = true;
                service.Update();
                True(Controls(rider).SequenceEqual(new[] { 9 }), "The emptied slot did not return once: " + string.Join(",", Controls(rider)));
                slots[9] = null;
                service.Update(); service.Update();
                True(Controls(rider).Length == 0, "A removal came back.");
            });
            Check("a native slot operation that threw is released by the main menu and by disable, in service and lifecycle", () =>
            {
                foreach (var exit in new[] { "main menu", "disable" })
                {
                    var player = NewWorld();
                    var service = new NativeMountedControlService();
                    var rider = Owner("Rider");
                    player.PartyCharacters.Add(new UnitReference(rider));
                    service.FixtureEnable();
                    service.BeginNativeBadSlotCleanup(rider.UISettings, 0, rider);
                    True(service.HoldsNativeOperationUnit, "The prefix did not open an operation.");
                    if (exit == "main menu") { Game.Instance.Player = null; service.Update(); }
                    else service.FixtureDisable();
                    True(!service.HoldsNativeOperationUnit, exit + ": the thrown operation's unit is still held.");
                }
            });
            Check("save first on an older reserve bar migrates its Mounted Charge to the stock Charge at its index", () =>
            {
                var player = NewWorld();
                var service = new NativeMountedControlService();
                var rider = Owner("Reserve");
                player.RemoteCompanions.Add(new UnitReference(rider));
                rider.Descriptor.Abilities.AddFact(NativeMountedControlService.StockChargeBlueprint, null);
                rider.UISettings.SetSlot(Binding(rider, NativeMountedControlService.MountedChargeBlueprint), 8);
                service.FixtureEnable();
                // Enabling runs one update; the older bar is restored again as a cold load would leave it.
                rider.UISettings.SetSlot(Binding(rider, NativeMountedControlService.MountedChargeBlueprint), 8);
                service.CapturePersistentSlots(false, true);
                True(service.BeginSaveSerializationScope(), "The save scope did not begin.");
                True(IsBlueprint(rider, 8, NativeMountedControlService.StockChargeBlueprint), "Serialization lost the Charge shortcut at 8.");
                service.EndSaveSerializationScope();
                True(IsBlueprint(rider, 8, NativeMountedControlService.StockChargeBlueprint), "The release lost the Charge shortcut at 8.");
            });
            Check("archive rows naming a party pet own no arrangement and are not saved again; the rider's rows are", () =>
            {
                var player = NewWorld();
                var service = new NativeMountedControlService();
                var rider = Owner("Rider");
                player.PartyCharacters.Add(new UnitReference(rider));
                // A loaded world restores its rows before any automatic placement (the setting off keeps it out of the way).
                Kingmaker.UI.SettingsUI.SettingsRoot.Instance.AutofillActionbarSlots.CurrentValue = false;
                service.FixtureEnable();
                var pet = rider.Descriptor.Pet;
                service.RestorePersistentSlots(new[]
                {
                    new SavedMountedSlot { ActorId = rider.UniqueId, Index = 9, Kind = MountedControlSlotPolicy.SavedMountState },
                    new SavedMountedSlot { ActorId = rider.UniqueId, Index = 0, Kind = MountedControlSlotPolicy.SavedPlacementRecord },
                    new SavedMountedSlot { ActorId = pet.UniqueId, Index = 5, Kind = MountedControlSlotPolicy.SavedMountState },
                    new SavedMountedSlot { ActorId = pet.UniqueId, Index = 0, Kind = MountedControlSlotPolicy.SavedPlacementRecord }
                }, true);
                var rows = service.CapturePersistentSlots(false, true);
                True(rows.All(row => row.ActorId != pet.UniqueId), "A pet row was saved again.");
                True(rows.Any(row => row.ActorId == rider.UniqueId && row.Index == 9 && row.Kind == MountedControlSlotPolicy.SavedMountState), "The rider's row was lost.");
            });
            var chargeKind = (int)NativeMountedControlKind.MountedCharge;
            Check("review R1-F10 a former rider object kept by pair custody authors no row in in-world or owned captures; its managed control never collides", () =>
            {
                var player = NewWorld();
                var service = new NativeMountedControlService();
                var former = ArrangedRider(player, service, "A", 9);
                // The former object stays in pair custody; its replacement (same actor id, same companion id) is in the party
                // and places the live control at 11. Captures run before any update.
                player.PartyCharacters.Clear();
                service.relationship.Ownership.Owners.Add(new PairOwner { Rider = former });
                var current = Owner("A");
                True(former.UniqueId == current.UniqueId && !ReferenceEquals(former.UniqueId, current.UniqueId), "Equal ids in two strings.");
                player.PartyCharacters.Add(new UnitReference(current));
                var fact = Lease(current, NativeMountedControlService.MountStateBlueprint);
                current.UISettings.SetSlot(Binding(current, NativeMountedControlService.MountStateBlueprint, fact.Data), 11);
                // The former object also holds a callable managed control at the replacement's index 11.
                service.LeaseCharge = true;
                var charge = Lease(former, NativeMountedControlService.MountedChargeBlueprint);
                former.UISettings.SetSlot(Binding(former, NativeMountedControlService.MountedChargeBlueprint, charge.Data), 11);
                foreach (var owned in new[] { false, true })
                {
                    var label = owned ? "owned save" : "in-world capture (area transfer, retained remount)";
                    var rows = service.CapturePersistentSlots(false, owned);
                    True(Rows(rows, "A", MountedControlSlotPolicy.SavedMountState).SequenceEqual(new[] { 11 }) &&
                        Rows(rows, "A", MountedControlSlotPolicy.SavedPlacementRecord).Length == 1,
                        label + ": not 11 once with one marker: " + string.Join(",", rows.Select(row => row.ActorId + ":" + row.Index + "/" + row.Kind)));
                    True(Rows(rows, "A", chargeKind).Length == 0, label + ": the former object's managed control was written.");
                    ValidArchive(rows, label);
                }
            });
            Check("review R3-F1 an in-world capture before reconciliation records a callable Mounted Charge at the former public slot as Charge only", () =>
            {
                foreach (var moved in new[] { false, true })
                {
                    var player = NewWorld();
                    var service = new NativeMountedControlService();
                    var rider = ArrangedRider(player, service, "R", 9);
                    service.LeaseCharge = true;
                    var charge = Lease(rider, NativeMountedControlService.MountedChargeBlueprint);
                    var publicSlot = rider.UISettings.Slots[9];
                    rider.UISettings.SetSlot(Binding(rider, NativeMountedControlService.MountedChargeBlueprint, charge.Data), 9);
                    if (moved) rider.UISettings.SetSlot(publicSlot, 11);
                    var label = moved ? "moved to 11" : "removed";
                    var rows = service.CapturePersistentSlots();
                    True(Rows(rows, "R", chargeKind).SequenceEqual(new[] { 9 }), label + ": Charge at 9 was not recorded once.");
                    True(Rows(rows, "R", MountedControlSlotPolicy.SavedMountState).SequenceEqual(moved ? new[] { 11 } : new int[0]),
                        label + ": wrong Mount / Dismount rows: " + string.Join(",", Rows(rows, "R", MountedControlSlotPolicy.SavedMountState)));
                    True(Rows(rows, "R", MountedControlSlotPolicy.SavedPlacementRecord).Length == 1, label + ": not one marker.");
                    ValidArchive(rows, label);
                    True(!service.FixtureHostHoldsLiveBinding(rider, 9), label + ": the host's public-binding predicate accepted a callable Mounted Charge.");
                    True(!moved || service.FixtureHostHoldsLiveBinding(rider, 11), label + ": the host's public-binding predicate refused the live control.");
                }
            });
            Check("review R2-F4 a thrown native write survives an unrelated complete GetSlot during the open load's missing player", () =>
            {
                var player = NewWorld();
                var service = new NativeMountedControlService();
                var rider = ArrangedRider(player, service, "R", 9);
                var stock = Lease(rider, NativeMountedControlService.StockChargeBlueprint);
                rider.UISettings.SetSlot(Binding(rider, NativeMountedControlService.StockChargeBlueprint, stock.Data), 2);
                var fact = rider.Descriptor.Abilities.GetAbility(NativeMountedControlService.MountStateBlueprint);
                fact.Active = false;
                NativeGetSlot(service, rider.UISettings, 9, rider, throws: true);
                True(rider.UISettings.Slots[9] is MechanicActionBarSlotEmpty, "The fixture's native GetSlot did not empty 9.");
                var scope = new object();
                service.BeginSelectedLoad(scope);
                Game.Instance.Player = null;
                // Complete GetSlot calls on an ordinary slot and on an empty slot: prefix and postfix both run.
                NativeGetSlot(service, rider.UISettings, 2, rider);
                NativeGetSlot(service, rider.UISettings, 5, rider);
                service.Update();
                True(service.HoldsNativeOperationUnit, "The thrown operation was dropped during the missing-player interval.");
                Game.Instance.Player = player;
                service.AbandonLoadedWorld(scope);
                fact.Active = true;
                var rows = service.CapturePersistentSlots(false, true);
                True(Rows(rows, "R", MountedControlSlotPolicy.SavedMountState).SequenceEqual(new[] { 9 }) &&
                    Rows(rows, "R", MountedControlSlotPolicy.SavedPlacementRecord).Length == 1, "The outgoing world's native emptying was not saved as 9 with one marker.");
                service.Update();
                True(Controls(rider).SequenceEqual(new[] { 9 }), "The shortcut did not return once at 9: " + string.Join(",", Controls(rider)));
                True(IsBlueprint(rider, 2, NativeMountedControlService.StockChargeBlueprint), "The ordinary slot changed.");
            });
            Check("review R3-F2 a stale slot naming a discarded rider object never hides native invalidation of the current rider's bar", () =>
            {
                // GetSlot of a stale public slot naming the discarded object, before the first scan: identified by native's
                // unit argument (also with no owner attached to the settings yet) or the settings' owner.
                foreach (var attach in new[] { "unit argument and settings owner", "unit argument only" })
                {
                    var player = NewWorld();
                    var service = new NativeMountedControlService();
                    Autofill(false);
                    var current = Owner("A");
                    var discarded = Owner("A");
                    player.PartyCharacters.Add(new UnitReference(current));
                    current.UISettings.SetSlot(Binding(discarded, NativeMountedControlService.MountStateBlueprint), 9);
                    if (attach == "unit argument only") current.UISettings.Owner = null;
                    service.FixtureEnableWithoutUpdate();
                    NativeGetSlot(service, current.UISettings, 9, current);
                    True(current.UISettings.Slots[9] is MechanicActionBarSlotEmpty, attach + ": the fixture's native GetSlot did not empty the stale slot.");
                    current.UISettings.Owner = current.Descriptor;
                    service.Update();
                    True(Controls(current).SequenceEqual(new[] { 9 }), attach + ": the current rider did not recover 9: " + string.Join(",", Controls(current)));
                    True(Controls(discarded).Length == 0, attach + ": the discarded object received a binding.");
                    var rows = service.CapturePersistentSlots(false, true);
                    True(Rows(rows, "A", MountedControlSlotPolicy.SavedMountState).SequenceEqual(new[] { 9 }), attach + ": not saved at 9.");
                }
                // A whole-bar cleanup meets a stale-owner alias at 4 before the current rider's chosen binding at 9.
                {
                    var player = NewWorld();
                    var service = new NativeMountedControlService();
                    var current = ArrangedRider(player, service, "A", 9);
                    var discarded = Owner("A");
                    current.UISettings.SetSlot(Binding(discarded, NativeMountedControlService.MountBlueprint), 4);
                    var fact = current.Descriptor.Abilities.GetAbility(NativeMountedControlService.MountStateBlueprint);
                    fact.Active = false;
                    NativeCleanup(service, current.UISettings);
                    True(current.UISettings.Slots[4] is MechanicActionBarSlotEmpty && current.UISettings.Slots[9] is MechanicActionBarSlotEmpty,
                        "The fixture's native cleanup did not empty 4 and 9.");
                    fact.Active = true;
                    service.Update();
                    True(Controls(current).SequenceEqual(new[] { 9 }), "whole bar: the chosen 9 did not return once: " + string.Join(",", Controls(current)));
                    True(!IsBlueprint(current, 4, NativeMountedControlService.MountBlueprint), "whole bar: the stale alias came back.");
                }
            });
            Check("review R2-F5 (Pro review of 74fa9931) a thrown cleanup is settled from the writes its own SetSlot calls reported", () =>
            {
                foreach (var variant in new[] { "rebind then fact deactivated", "no write then the player's placement" })
                {
                    // 3 pending with a known stale copy at 9 (GetSlot emptied 3 before any scan).
                    var player = NewWorld();
                    var service = new NativeMountedControlService();
                    Autofill(false);
                    var rider = Owner("A");
                    player.PartyCharacters.Add(new UnitReference(rider));
                    var fact = Lease(rider, NativeMountedControlService.MountStateBlueprint);
                    rider.UISettings.SetSlot(Binding(rider, NativeMountedControlService.MountStateBlueprint), 3);
                    rider.UISettings.SetSlot(Binding(rider, NativeMountedControlService.MountStateBlueprint), 9);
                    service.FixtureEnableWithoutUpdate();
                    NativeGetSlot(service, rider.UISettings, 3, rider);
                    var expected = 3;
                    if (variant.StartsWith("rebind", StringComparison.Ordinal))
                    {
                        NativeCleanup(service, rider.UISettings, throwAfter: 1);
                        True(ReferenceEquals((rider.UISettings.Slots[9] as MechanicActionBarSlotAbility)?.Ability, fact.Data), variant + ": the fixture's cleanup did not rebind 9.");
                        fact.Active = false;
                    }
                    else
                    {
                        NativeCleanup(service, rider.UISettings, throwAfter: 0);
                        rider.UISettings.SetSlot(Binding(rider, NativeMountedControlService.MountStateBlueprint, fact.Data), 9);
                        NativeGetSlot(service, rider.UISettings, 9, rider);
                        expected = 9;
                    }
                    var rows = service.CapturePersistentSlots(false, true);
                    True(Rows(rows, "A", MountedControlSlotPolicy.SavedMountState).SequenceEqual(new[] { expected }) &&
                        Rows(rows, "A", MountedControlSlotPolicy.SavedPlacementRecord).Length == 1,
                        variant + ": not saved as " + expected + " with one marker: " + string.Join(",", Rows(rows, "A", MountedControlSlotPolicy.SavedMountState)));
                    fact.Active = true;
                    service.Update(); service.Update();
                    True(Controls(rider).SequenceEqual(new[] { expected }), variant + ": not one shortcut at " + expected + ": " + string.Join(",", Controls(rider)));
                }
            });
            Check("review R2-F3 (second Pro review) a fresh placement on a never-read loaded bar survives the companion's retirement through the SetSlot boundary", () =>
            {
                var player = NewWorld();
                var service = new NativeMountedControlService();
                Autofill(false);
                var rider = Owner("A");
                player.PartyCharacters.Add(new UnitReference(rider));
                var bar = rider.UISettings.Slots;
                rider.UISettings.Slots = null;
                service.FixtureEnableWithoutUpdate();
                service.RestorePersistentSlots(new[]
                {
                    new SavedMountedSlot { ActorId = "A", Index = 9, Kind = MountedControlSlotPolicy.SavedMountState },
                    new SavedMountedSlot { ActorId = "A", Index = 0, Kind = MountedControlSlotPolicy.SavedPlacementRecord }
                }, true);
                // A is replaced by B while the bar is unreadable; the update records the retirement.
                var petB = new UnitEntityData("pet-B");
                petB.Descriptor.IsPet = true;
                petB.Descriptor.Master = new UnitReference(rider);
                rider.Descriptor.Pet = petB;
                rider.Descriptor.PetUniqueId = petB.UniqueId;
                service.Update();
                rider.UISettings.Slots = bar;
                // The player's placement of B's control at 11: the action bar UI writes it through SetSlot, whose prefix
                // forwards to the service (the Harmony forwarder is mirrored by the facade's SetSlot; its shape is a contract
                // row and Test-ToolbarCleanupWriteHook.ps1 executes it).
                var fact = rider.Descriptor.Abilities.GetAbility(NativeMountedControlService.MountStateBlueprint);
                True(fact != null && fact.Active, "The update did not lease B's rider a live control.");
                rider.UISettings.SetSlot(Binding(rider, NativeMountedControlService.MountStateBlueprint, fact.Data), 11);
                service.Update(); service.Update();
                True(Controls(rider).SequenceEqual(new[] { 11 }), "B's fresh placement was not kept once at 11: " + string.Join(",", Controls(rider)));
                var rows = service.CapturePersistentSlots(false, true);
                True(Rows(rows, "A", MountedControlSlotPolicy.SavedMountState).SequenceEqual(new[] { 11 }) &&
                    Rows(rows, "A", MountedControlSlotPolicy.SavedPlacementRecord).Length == 1, "Not saved as 11 with one marker.");
            });
            Check("review R6-F1 the service's own cleanup of a former object in pair custody never supplies the current rider's retirement evidence", () =>
            {
                var player = NewWorld();
                var service = new NativeMountedControlService();
                Autofill(false);
                var rider = Owner("A");
                player.PartyCharacters.Add(new UnitReference(rider));
                var bar = rider.UISettings.Slots;
                bar[9] = Binding(rider, NativeMountedControlService.MountStateBlueprint);
                rider.UISettings.Slots = null;
                var former = Owner("A");
                service.relationship.Ownership.Owners.Add(new PairOwner { Rider = former });
                service.FixtureEnableWithoutUpdate();
                service.RestorePersistentSlots(new[]
                {
                    new SavedMountedSlot { ActorId = "A", Index = 9, Kind = MountedControlSlotPolicy.SavedMountState },
                    new SavedMountedSlot { ActorId = "A", Index = 0, Kind = MountedControlSlotPolicy.SavedPlacementRecord }
                }, true);
                // The former object's own shortcut object at 9 (after the restore's own update), cleaned by the update that
                // records the retirement: the current party rider is reconciled first, then the former object.
                former.UISettings.Slots[9] = Binding(former, NativeMountedControlService.MountStateBlueprint);
                var petB = new UnitEntityData("pet-B");
                petB.Descriptor.IsPet = true;
                petB.Descriptor.Master = new UnitReference(rider);
                rider.Descriptor.Pet = petB;
                rider.Descriptor.PetUniqueId = petB.UniqueId;
                service.Update();
                True(!IsBlueprint(former, 9, NativeMountedControlService.MountStateBlueprint), "The former object's bar was not cleaned.");
                rider.UISettings.Slots = bar;
                var fact = rider.Descriptor.Abilities.GetAbility(NativeMountedControlService.MountStateBlueprint);
                True(fact != null && fact.Active, "The update did not lease B's rider a live control.");
                rider.UISettings.SetSlot(Binding(rider, NativeMountedControlService.MountStateBlueprint, fact.Data), 11);
                service.Update(); service.Update();
                True(Controls(rider).SequenceEqual(new[] { 11 }), "Not one shortcut at 11 (the leftover 9 cleared): " + string.Join(",", Controls(rider)));
                var rows = service.CapturePersistentSlots(false, true);
                True(Rows(rows, "A", MountedControlSlotPolicy.SavedMountState).SequenceEqual(new[] { 11 }) &&
                    Rows(rows, "A", MountedControlSlotPolicy.SavedPlacementRecord).Length == 1, "Not saved as 11 with one marker.");
            });
            Check("a settled update reads the control facts in place and writes no fact, slot or bar", () =>
            {
                var player = NewWorld();
                Autofill(true);
                var service = new NativeMountedControlService { LeaseCharge = true };
                var riders = new[] { Owner("A"), Owner("B") };
                foreach (var rider in riders)
                {
                    player.PartyCharacters.Add(new UnitReference(rider));
                    // An unrelated ability of the rider, and another one on its bar.
                    rider.Descriptor.Abilities.AddFact(NativeMountedControlService.StockChargeBlueprint, null);
                    rider.UISettings.Slots[13] = Binding(rider, NativeMountedControlService.StockChargeBlueprint);
                }
                service.FixtureEnable();
                service.Update();
                var facts = riders.Select(rider => rider.Descriptor.Abilities.Enumerable.ToArray()).ToArray();
                var bars = riders.Select(rider => (MechanicActionBarSlot[])rider.UISettings.Slots.Clone()).ToArray();
                var dirty = riders.Select(rider => rider.UISettings.DirtyCount).ToArray();
                True(facts.All(list => list.Length == 3 && list.All(fact => fact.Active)), "Not every control was leased once.");
                AbilityCollection.Enumerations = AbilityCollection.Writes = 0;
                var writes = 0;
                var native = UnitUISettings.SetSlotPrefix;
                UnitUISettings.SetSlotPrefix = settings => { writes++; native(settings); };
                for (var pass = 0; pass < 10; pass++) service.Update();
                UnitUISettings.SetSlotPrefix = native;
                True(AbilityCollection.Enumerations == 0 && AbilityCollection.Writes == 0 && writes == 0, "A settled update enumerated or wrote: enumerations=" +
                    AbilityCollection.Enumerations + "; fact writes=" + AbilityCollection.Writes + "; slot writes=" + writes);
                for (var at = 0; at < riders.Length; at++)
                    True(riders[at].Descriptor.Abilities.Enumerable.SequenceEqual(facts[at]) && riders[at].UISettings.Slots.SequenceEqual(bars[at]) &&
                        riders[at].UISettings.DirtyCount == dirty[at], "A settled update replaced a fact or a slot.");
            });
            Check("a duplicate, inactive, missing or unwanted control fact is repaired by the next update, the other facts keep their objects", () =>
            {
                foreach (var fault in new[] { "duplicate", "inactive", "missing", "replaced", "unwanted" })
                {
                    var player = NewWorld();
                    Autofill(true);
                    var service = new NativeMountedControlService { LeaseCharge = true };
                    var rider = Owner("A");
                    player.PartyCharacters.Add(new UnitReference(rider));
                    var abilities = rider.Descriptor.Abilities;
                    var own = abilities.AddFact(NativeMountedControlService.StockChargeBlueprint, null);
                    service.FixtureEnable();
                    service.Update(); service.Update();
                    var at = Controls(rider).Single();
                    var state = abilities.GetAbility(NativeMountedControlService.MountStateBlueprint);
                    var charge = abilities.GetAbility(NativeMountedControlService.MountedChargeBlueprint);
                    if (fault == "duplicate") abilities.AddFact(NativeMountedControlService.MountStateBlueprint, null);
                    if (fault == "inactive") state.Active = false;
                    if (fault == "missing") abilities.RemoveFact(state);
                    // The same number of facts, one of them of another ability.
                    if (fault == "replaced") { abilities.RemoveFact(state); abilities.AddFact(NativeMountedControlService.MountPrimaryBlueprint, null); }
                    if (fault == "unwanted") service.LeaseCharge = false;
                    service.Update();
                    // Exactly one, whatever state the others would be in; its shortcut stands on it in this same update.
                    var controls = abilities.Enumerable.Where(fact => ReferenceEquals(fact.Blueprint, NativeMountedControlService.MountStateBlueprint)).ToArray();
                    True(controls.Length == 1 && controls[0].Active && ReferenceEquals(controls[0], state) == (fault == "unwanted"), fault + ": not one whole control: " + controls.Length);
                    True(Controls(rider).SequenceEqual(new[] { at }) && service.FixtureHostHoldsLiveBinding(rider, at), fault + ": the shortcut does not stand on the control that is there now.");
                    True(
                        abilities.Enumerable.Count(fact => ReferenceEquals(fact.Blueprint, NativeMountedControlService.MountedChargeBlueprint)) == (fault == "unwanted" ? 0 : 1) &&
                        !abilities.Enumerable.Any(fact => ReferenceEquals(fact.Blueprint, NativeMountedControlService.MountPrimaryBlueprint)), fault + ": not repaired.");
                    True(abilities.Enumerable.Contains(own) && (fault == "unwanted" || abilities.Enumerable.Contains(charge)), fault + ": an unrelated fact was replaced.");
                    service.Update(); service.Update();
                    AbilityCollection.Writes = 0;
                    service.Update();
                    True(AbilityCollection.Writes == 0 && Controls(rider).Length == 1, fault + ": not settled again with one shortcut.");
                }
            });
            Check("a control that a fact callback takes away while an earlier one is repaired is put back in the same update", () =>
            {
                var player = NewWorld();
                Autofill(true);
                var service = new NativeMountedControlService { LeaseCharge = true };
                var rider = Owner("A");
                player.PartyCharacters.Add(new UnitReference(rider));
                service.FixtureEnable();
                service.Update(); service.Update();
                var abilities = rider.Descriptor.Abilities;
                var at = Controls(rider).Single();
                var state = abilities.GetAbility(NativeMountedControlService.MountStateBlueprint);
                abilities.RemoveFact(abilities.GetAbility(NativeMountedControlService.MountedChargeBlueprint));
                // Only the Mounted Charge is missing when the update begins; the public control is whole then.
                AbilityCollection.FactAdded = (owner, fact) =>
                {
                    if (!ReferenceEquals(fact.Blueprint, NativeMountedControlService.MountedChargeBlueprint)) return;
                    AbilityCollection.FactAdded = null;
                    abilities.RemoveFact(state);
                };
                try { service.Update(); } finally { True(AbilityCollection.FactAdded == null, "The callback did not run."); AbilityCollection.FactAdded = null; }
                var held = abilities.Enumerable.Where(fact => ReferenceEquals(fact.Blueprint, NativeMountedControlService.MountStateBlueprint)).ToArray();
                True(held.Length == 1 && held[0].Active && !ReferenceEquals(held[0], state), "The public control is missing after the update: " + held.Length);
                True(Controls(rider).SequenceEqual(new[] { at }) && service.FixtureHostHoldsLiveBinding(rider, at), "Its shortcut does not stand on the new one.");
                True(abilities.Enumerable.Count(fact => ReferenceEquals(fact.Blueprint, NativeMountedControlService.MountedChargeBlueprint)) == 1, "The Mounted Charge was not repaired.");
            });
            Check("the roster view equals a fresh reading after every change, is the same list only while nothing changed and never edits a list it handed out", () =>
            {
                var player = NewWorld();
                var service = new NativeMountedControlService();
                UnitEntityData a = Owner("A"), b = Owner("B"), c = Owner("C"), d = Owner("D"), stranger = Owner("S"), other = Owner("O");
                player.PartyCharacters.Add(new UnitReference(a));
                player.RemoteCompanions.Add(new UnitReference(b));
                service.FixtureEnable();
                var steps = new List<KeyValuePair<string, Action>>
                {
                    new KeyValuePair<string, Action>("another character in the same place", () => player.PartyCharacters[0] = new UnitReference(c)),
                    new KeyValuePair<string, Action>("another reserve character in the same place", () => player.RemoteCompanions[0] = new UnitReference(d)),
                    new KeyValuePair<string, Action>("a reserve character without an id", () => d.UniqueId = null),
                    new KeyValuePair<string, Action>("and with one again", () => d.UniqueId = "D"),
                    new KeyValuePair<string, Action>("a replaced pet", () => c.Descriptor.Pet = a.Descriptor.Pet),
                    new KeyValuePair<string, Action>("a missing pet", () => c.Descriptor.Pet = null),
                    new KeyValuePair<string, Action>("a pair", () => service.relationship.Ownership.Owners.Add(new PairOwner { Rider = stranger, Mount = stranger.Descriptor.Pet })),
                    new KeyValuePair<string, Action>("a second pair", () => service.relationship.Ownership.Owners.Add(new PairOwner { Rider = other, Mount = other.Descriptor.Pet })),
                    new KeyValuePair<string, Action>("another mount of the second pair", () => service.relationship.Ownership.Owners[1].Mount = b.Descriptor.Pet),
                    new KeyValuePair<string, Action>("another pair in the same place", () => service.relationship.Ownership.Owners[0] = new PairOwner { Rider = d, Mount = d.Descriptor.Pet }),
                    new KeyValuePair<string, Action>("no pair", () => service.relationship.Ownership.Owners.Clear()),
                    new KeyValuePair<string, Action>("a detached character", () => player.DetachedPartyCharacters.Add(new UnitReference(a))),
                    new KeyValuePair<string, Action>("a detached character that left for good", () => player.ExCompanions.Add(new UnitReference(a))),
                    new KeyValuePair<string, Action>("a reserve character that joins the party", () => { player.RemoteCompanions.Clear(); player.PartyCharacters.Add(new UnitReference(d)); }),
                    new KeyValuePair<string, Action>("the party in another order", () => player.PartyCharacters.Reverse()),
                    new KeyValuePair<string, Action>("another player", () => { player = NewWorld(); player.PartyCharacters.Add(new UnitReference(b)); })
                };
                foreach (var step in steps)
                {
                    var riders = service.FixtureRiders;
                    var reserve = service.FixtureReserve;
                    var ridersBefore = riders.ToArray();
                    var reserveBefore = reserve.ToArray();
                    True(ReferenceEquals(riders, service.FixtureRiders) && ReferenceEquals(reserve, service.FixtureReserve), step.Key + ": an unchanged roster was built again.");
                    step.Value();
                    var ridersAfter = service.FixtureRiders;
                    var reserveAfter = service.FixtureReserve;
                    True(ridersAfter.SequenceEqual(service.FixtureFreshRiders) && reserveAfter.SequenceEqual(service.FixtureFreshReserve), step.Key + ": the view is not the roster.");
                    True(!ReferenceEquals(riders, ridersAfter) && !ReferenceEquals(reserve, reserveAfter) && riders.SequenceEqual(ridersBefore) &&
                        reserve.SequenceEqual(reserveBefore), step.Key + ": a list already handed out changed.");
                }
                True(service.FixtureHoldsRoster, "The view holds nothing while it is used.");
                Game.Instance.Player = null;
                service.Update();
                True(service.FixtureRiders.Count == 0 && service.FixtureReserve.Count == 0, "A missing player still has a roster.");
                foreach (var release in new[] { "main menu during a save scope", "area unload", "disable" })
                {
                    player = NewWorld();
                    player.PartyCharacters.Add(new UnitReference(a));
                    service = new NativeMountedControlService();
                    service.FixtureEnable();
                    True(service.FixtureHoldsRoster, release + ": the fixture holds no view.");
                    if (release == "area unload") service.SuspendAreaControls();
                    else if (release == "disable") service.FixtureDisable();
                    else { service.BeginSaveSerializationScope(); Game.Instance.Player = null; service.Update(); }
                    True(!service.FixtureHoldsRoster, release + ": units are still held.");
                }
            });
            Check("a character is found by an id that one alone has", () =>
            {
                var player = NewWorld();
                var service = new NativeMountedControlService();
                UnitEntityData a = Owner("A"), b = Owner("B"), twin = Owner("A");
                player.PartyCharacters.Add(new UnitReference(a));
                player.RemoteCompanions.Add(new UnitReference(b));
                True(ReferenceEquals(service.FixtureResolve("A"), a) && ReferenceEquals(service.FixtureResolve("B"), b) && ReferenceEquals(service.FixtureResolve("pet-B"), b.Descriptor.Pet), "Not found by its id.");
                True(service.FixtureResolve("C") == null && service.FixtureResolve(null) == null, "Nobody has this id.");
                player.DetachedPartyCharacters.Add(new UnitReference(twin));
                True(service.FixtureResolve("A") == null && ReferenceEquals(service.FixtureResolve("B"), b), "Two have this id: neither is the answer.");
            });
            Check("a save while the service is off, or its area gone, still reads every rider and keeps none of them", () =>
            {
                foreach (var gone in new[] { "off", "area" })
                {
                    var player = NewWorld();
                    Autofill(true);
                    var service = new NativeMountedControlService();
                    UnitEntityData a = Owner("A"), b = Owner("B");
                    player.PartyCharacters.Add(new UnitReference(a));
                    player.RemoteCompanions.Add(new UnitReference(b));
                    service.FixtureEnable();
                    if (gone == "off") service.FixtureDisable(); else service.SuspendAreaControls();
                    True(service.FixtureRiders.Count == 2 && service.FixtureReserve.SequenceEqual(new[] { b }), gone + ": the rosters are not read.");
                    // Put there after the teardown has swept: only the save's own sweep can take it away again.
                    foreach (var owner in new[] { a, b })
                    {
                        var pet = owner.Descriptor.Pet;
                        owner.UISettings.SetSlot(Binding(owner, NativeMountedControlService.MountStateBlueprint), 5);
                        owner.Descriptor.Abilities.AddFact(NativeMountedControlService.MountStateBlueprint, null);
                        owner.AutoUseAbility = new AbilityData { Blueprint = NativeMountedControlService.MountStateBlueprint };
                        pet.UISettings.SetSlot(Binding(pet, NativeMountedControlService.MountPrimaryBlueprint), 2);
                        pet.Descriptor.Abilities.AddFact(NativeMountedControlService.MountPrimaryBlueprint, null);
                        pet.AutoUseAbility = new AbilityData { Blueprint = NativeMountedControlService.MountPrimaryBlueprint };
                    }
                    Func<UnitEntityData, int> managed = unit => unit.Descriptor.Abilities.Enumerable.Count(fact =>
                        ReferenceEquals(fact.Blueprint, NativeMountedControlService.MountStateBlueprint) || ReferenceEquals(fact.Blueprint, NativeMountedControlService.MountPrimaryBlueprint));
                    True(new[] { a, b }.All(owner => Controls(owner).SequenceEqual(new[] { 5 }) && managed(owner) == 1 && managed(owner.Descriptor.Pet) == 1 && owner.AutoUseAbility != null && owner.Descriptor.Pet.AutoUseAbility != null), gone + ": nothing is there for the save to take away.");
                    True(service.BeginSaveSerializationScope(), gone + ": the save scope did not begin.");
                    foreach (var owner in new[] { a, b })
                    {
                        var pet = owner.Descriptor.Pet;
                        True(Controls(owner).Length == 0 && managed(owner) == 0 && owner.AutoUseAbility == null, gone + ": " + owner.UniqueId + " is saved with a KMC binding, fact or auto-use.");
                        True(!IsBlueprint(pet, 2, NativeMountedControlService.MountPrimaryBlueprint) && managed(pet) == 0 && pet.AutoUseAbility == null, gone + ": " + pet.UniqueId + " is saved with a managed slot, fact or auto-use.");
                    }
                    True(!service.FixtureHoldsRoster, gone + ": units are held inside the save.");
                    service.EndSaveSerializationScope();
                    service.Update();
                    True(!service.FixtureHoldsRoster, gone + ": units are held after the save.");
                }
            });
            Check("no unit is kept without a player though a pair is, nor after a teardown whose cancellation fails", () =>
            {
                var player = NewWorld();
                Autofill(true);
                var service = new NativeMountedControlService();
                UnitEntityData a = Owner("A");
                player.PartyCharacters.Add(new UnitReference(a));
                service.relationship.Ownership.Owners.Add(new PairOwner { Rider = a, Mount = a.Descriptor.Pet });
                service.FixtureEnable();
                True(service.FixtureHoldsRoster, "The fixture holds no view.");
                Game.Instance.Player = null;
                service.Update();
                True(service.FixtureRiders.Count == 2 && !service.FixtureHoldsRoster, "The pair is not read, or kept, without a player.");
                Game.Instance.Player = player;
                service.Update();
                True(service.FixtureHoldsRoster, "The fixture holds no view again.");
                service.FixtureCancelFails = true;
                var failed = false;
                try { service.SuspendAreaControls(); } catch (InvalidOperationException) { failed = true; }
                True(failed && !service.FixtureHoldsRoster, "Units are held after a failed area unload.");
            });
            Check("a roster asked for while it is being read never outlives the change made then", () =>
            {
                for (var at = 1; at < 40; at++)
                {
                    var player = NewWorld();
                    Autofill(true);
                    var service = new NativeMountedControlService();
                    UnitEntityData a = Owner("A"), b = Owner("B"), c = Owner("C");
                    player.PartyCharacters.Add(new UnitReference(a));
                    player.RemoteCompanions.Add(new UnitReference(c));
                    service.FixtureEnableWithoutUpdate();
                    var count = 0;
                    UnitReference.Resolving = () =>
                    {
                        if (++count != at) return;
                        UnitReference.Resolving = null;
                        player.PartyCharacters = new List<UnitReference> { new UnitReference(b), new UnitReference(c) };
                        player.RemoteCompanions = new List<UnitReference> { new UnitReference(a) };
                        True(service.FixtureRiders.SequenceEqual(service.FixtureFreshRiders), at + ": the inner request is wrong.");
                    };
                    try { var ignored = service.FixtureRiders; ignored = service.FixtureReserve; } finally { UnitReference.Resolving = null; }
                    True(service.FixtureRiders.SequenceEqual(service.FixtureFreshRiders) && service.FixtureReserve.SequenceEqual(service.FixtureFreshReserve), at + ": an old roster is shown as current.");
                    // The player is gone for a moment, in one request of either list, and is back unchanged.
                    foreach (var reserveFirst in new[] { false, true })
                    {
                        service = new NativeMountedControlService();
                        service.FixtureEnableWithoutUpdate();
                        count = 0;
                        var gone = false;
                        // The request answers with what it had read when the player went (0.3.6 looked at the player again and left the
                        // reserve out; no getter of the installed game calls back like this).
                        var before = reserveFirst ? service.FixtureFreshReserve : service.FixtureFreshRiders;
                        UnitReference.Resolving = () =>
                        {
                            if (++count != at) return;
                            UnitReference.Resolving = null;
                            gone = true;
                            Game.Instance.Player = null;
                            True(service.FixtureRiders.Count == 0, at + ": riders without a player.");
                        };
                        IList<UnitEntityData> answer;
                        try { answer = reserveFirst ? service.FixtureReserve : service.FixtureRiders; } finally { UnitReference.Resolving = null; }
                        True(!gone || answer.SequenceEqual(before), at + ": the request that had started lost its units.");
                        True(!gone || !service.FixtureHoldsRoster, at + ": units are held without a player.");
                        Game.Instance.Player = player;
                        True(service.FixtureRiders.SequenceEqual(service.FixtureFreshRiders) && service.FixtureReserve.SequenceEqual(service.FixtureFreshReserve), at + ": the returned player has a wrong roster.");
                    }
                    // Another party for one reading, or for a few, then the first one again.
                    for (var length = 1; length < 6; length++)
                    {
                        service = new NativeMountedControlService();
                        service.FixtureEnableWithoutUpdate();
                        var party = player.PartyCharacters;
                        var remote = player.RemoteCompanions;
                        count = 0;
                        UnitReference.Resolving = () =>
                        {
                            count++;
                            if (count == at) { player.PartyCharacters = new List<UnitReference> { new UnitReference(a) }; player.RemoteCompanions = new List<UnitReference> { new UnitReference(b) }; }
                            else if (count == at + length) { player.PartyCharacters = party; player.RemoteCompanions = remote; UnitReference.Resolving = null; }
                        };
                        try { var ignored = service.FixtureRiders; } finally { UnitReference.Resolving = null; player.PartyCharacters = party; player.RemoteCompanions = remote; }
                        True(service.FixtureRiders.SequenceEqual(service.FixtureFreshRiders) && service.FixtureReserve.SequenceEqual(service.FixtureFreshReserve), at + ": a roster of a moment is shown as current.");
                    }
                    // A reading that fails while the service is off.
                    service.FixtureDisable();
                    count = 0;
                    UnitReference.Resolving = () => { if (++count == at) throw new InvalidOperationException("resolve"); };
                    try { var ignored = service.FixtureReserve; } catch (InvalidOperationException) { } finally { UnitReference.Resolving = null; }
                    True(!service.FixtureHoldsRoster, at + ": units are held after a failed reading.");
                }
            });
            Check("a fact callback that moves a rider to the reserve during the repair leaves both riders' controls and slots whole", () =>
            {
                var player = NewWorld();
                Autofill(true);
                var service = new NativeMountedControlService();
                UnitEntityData a = Owner("A"), b = Owner("B");
                player.PartyCharacters.Add(new UnitReference(a));
                player.PartyCharacters.Add(new UnitReference(b));
                service.FixtureEnable();
                service.Update();
                True(Controls(a).Length == 1 && Controls(b).Length == 1, "Not placed.");
                a.Descriptor.Abilities.GetAbility(NativeMountedControlService.MountStateBlueprint).Active = false;
                var broken = b.Descriptor.Abilities.GetAbility(NativeMountedControlService.MountStateBlueprint);
                var slot = Controls(b).Single();
                AbilityCollection.FactRemoved = (owner, fact) =>
                {
                    AbilityCollection.FactRemoved = null;
                    broken.Active = false;
                    player.PartyCharacters.RemoveAll(reference => ReferenceEquals(reference.Value, b));
                    player.RemoteCompanions.Add(new UnitReference(b));
                };
                service.Update();
                True(AbilityCollection.FactRemoved == null, "The callback did not run.");
                // This update finishes the riders it began with; the next one sweeps the rider that left.
                var whole = b.Descriptor.Abilities.Enumerable.ToArray();
                True(whole.Length == 1 && whole[0].Active && !ReferenceEquals(whole[0], broken), "The rider that left was not repaired in the update it left in.");
                True(Controls(b).SequenceEqual(new[] { slot }) && service.FixtureHostHoldsLiveBinding(b, slot), "Its shortcut does not stand on the new control.");
                service.Update();
                True(Controls(a).Length == 1 && a.Descriptor.Abilities.GetAbility(NativeMountedControlService.MountStateBlueprint).Active, "The repaired rider lost its control.");
                True(Controls(b).Length == 0 && b.Descriptor.Abilities.Count == 0, "The rider that left kept a binding or a fact.");
                player.RemoteCompanions.Clear();
                player.PartyCharacters.Add(new UnitReference(b));
                service.Update();
                True(Controls(b).SequenceEqual(new[] { slot }) && service.FixtureHostHoldsLiveBinding(b, slot), "The rider that came back does not have its shortcut where it was.");
            });
            Check("the reserve is swept as it stands after the riders' own work: who joined the party meanwhile keeps the shortcut, who came to the reserve does not", () =>
            {
                var player = NewWorld();
                Autofill(true);
                var service = new NativeMountedControlService();
                UnitEntityData a = Owner("A"), b = Owner("B"), c = Owner("C");
                player.PartyCharacters.Add(new UnitReference(a));
                player.RemoteCompanions.Add(new UnitReference(b));
                service.FixtureEnable();
                service.Update();
                True(Controls(a).Length == 1 && Controls(b).Length == 0 && service.FixtureReserve.SequenceEqual(new[] { b }), "Not begun with one in the party and one in reserve.");
                // Both get a shortcut from outside, after the last sweep.
                foreach (var unit in new[] { b, c }) unit.UISettings.Slots[7] = Binding(unit, NativeMountedControlService.MountStateBlueprint, Lease(unit, NativeMountedControlService.MountStateBlueprint).Data);
                var ofB = b.UISettings.Slots[7];
                a.Descriptor.Abilities.GetAbility(NativeMountedControlService.MountStateBlueprint).Active = false;
                AbilityCollection.FactRemoved = (owner, fact) =>
                {
                    AbilityCollection.FactRemoved = null;
                    player.RemoteCompanions.Clear();
                    player.PartyCharacters.Add(new UnitReference(b));
                    player.RemoteCompanions.Add(new UnitReference(c));
                };
                service.Update();
                True(AbilityCollection.FactRemoved == null, "The callback did not run.");
                True(ReferenceEquals(b.UISettings.Slots[7], ofB), "Who joined the party lost the shortcut in the same update.");
                True(Controls(c).Length == 0, "Who came to the reserve kept the shortcut in the same update.");
                service.Update();
                True(Controls(b).SequenceEqual(new[] { 7 }) && service.FixtureHostHoldsLiveBinding(b, 7) && Controls(a).Length == 1 && Controls(c).Length == 0, "Not settled in the next update.");
            });
            Console.WriteLine("TOTAL PASS=" + passed + " FAIL=" + failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
