using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.Designers.Mechanics.Recommendations;
using Kingmaker.Enums;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // One of the game's own companions as the loaded library holds it now. Problem says why it cannot be offered; the rest is then as good as
    // the library allows (a saved Cavalier's own animal must still load).
    internal sealed class CavalierStockCompanion
    {
        internal CavalierMount Mount;
        internal BlueprintFeature Donor;
        internal AddPet Source;
        internal CavalierStockSeen Seen;
        internal BlueprintUnit Unit;
        internal BlueprintFeature Upgrade;
        internal int UpgradeLevel;
        internal bool Reapply;
        internal UnityEngine.Sprite Icon;
        internal CavalierMountSizes? Sizes;
        internal string Problem;
        // Where the library's list held its feature and its pet unit when it was read, what stood there, and how long the list was.
        internal int FeatureAt = -1, UnitAt = -1, Listed = -1;
        // One that stands nowhere in the list leaves no place to look at: the whole list is read again now and then.
        private const double MissingSeconds = 10;
        internal DateTime ReadUtc;
        internal BlueprintScriptableObject FeatureThere, UnitThere;

        internal bool StillListed(IList<BlueprintScriptableObject> all) => all == null || Listed < 0 || all.Count == Listed &&
            (FeatureAt < 0 || ReferenceEquals(all[FeatureAt], FeatureThere)) && (UnitAt < 0 || ReferenceEquals(all[UnitAt], UnitThere)) &&
            (FeatureAt >= 0 && UnitAt >= 0 || (DateTime.UtcNow - ReadUtc).TotalSeconds < MissingSeconds);
    }

    // Everything of one animal that another mod could change and that decides the choice, taken without garbage: the frame compares it.
    internal struct CavalierStockSeen
    {
        private object donor, parts, source, pet, rank, growth, growthParts, unit, unitParts, unitFacts, race, levelClass, heldGrowth;
        private bool reapply;
        private string donorId, unitId;
        private int sources, level, steps;
        private Size size;

        internal static CavalierStockSeen Of(CavalierMount mount, IDictionary<string, BlueprintScriptableObject> byId)
        {
            var seen = new CavalierStockSeen();
            byId.TryGetValue(mount.DonorGuid, out var held); byId.TryGetValue(mount.UnitGuid, out var body);
            seen.donor = held; seen.unit = body;
            if (!ReferenceEquals(held, null)) { seen.donorId = held.AssetGuid; seen.parts = held.ComponentsArray; }
            var components = seen.parts as BlueprintComponent[];
            for (var index = 0; components != null && index < components.Length; index++)
                if (components[index] is AddPet found)
                {
                    seen.sources++; seen.source = found; seen.pet = found.Pet; seen.rank = found.LevelRank; seen.growth = found.UpgradeFeature; seen.level = found.UpgradeLevel;
                    seen.growthParts = ReferenceEquals(found.UpgradeFeature, null) ? null : found.UpgradeFeature.ComponentsArray;
                }
            if (seen.growth is BlueprintFeature grows && grows.AssetGuid != null && byId.TryGetValue(grows.AssetGuid, out var heldGrowth)) seen.heldGrowth = heldGrowth;
            if (held is BlueprintFeature granting) seen.reapply = granting.ReapplyOnLevelUp;
            seen.steps = Steps(seen.growthParts as BlueprintComponent[], 17);
            if (body is BlueprintUnit animal)
            {
                var facts = animal.AddFacts;
                for (var index = 0; facts != null && index < facts.Length; index++) seen.steps = Steps(ReferenceEquals(facts[index], null) ? null : facts[index].ComponentsArray, seen.steps);
                var own = animal.ComponentsArray;
                for (var index = 0; own != null && index < own.Length; index++) if (own[index] is AddClassLevels levels) { seen.levelClass = levels.CharacterClass; break; }   // the game reads the first
                seen.unitId = animal.AssetGuid; seen.unitParts = own; seen.unitFacts = facts; seen.race = animal.Race; seen.size = animal.Size;
            }
            return seen;
        }

        // The size changes among these parts, in order, as one number: the game's own and Call of the Wild's lasting override.
        private static int Steps(BlueprintComponent[] components, int so)
        {
            for (var index = 0; components != null && index < components.Length; index++)
            {
                if (ReferenceEquals(components[index], null)) continue;
                if (components[index] is ChangeUnitSize change) so = unchecked(so * 31 + change.SizeDelta * 16 + (int)change.Size + 1);
                else if (CavalierSizeOverride.Of(components[index].GetType()) is CavalierSizeOverride lasting) so = unchecked(so * 31 + lasting.Value(components[index]) + 1009);
            }
            return so;
        }

        internal bool Same(CavalierStockSeen other) =>
            ReferenceEquals(donor, other.donor) && ReferenceEquals(parts, other.parts) && ReferenceEquals(source, other.source) && ReferenceEquals(pet, other.pet) && ReferenceEquals(rank, other.rank) &&
            ReferenceEquals(growth, other.growth) && ReferenceEquals(growthParts, other.growthParts) && ReferenceEquals(unit, other.unit) && ReferenceEquals(unitParts, other.unitParts) &&
            ReferenceEquals(unitFacts, other.unitFacts) && ReferenceEquals(race, other.race) && donorId == other.donorId && unitId == other.unitId && sources == other.sources && level == other.level && steps == other.steps && ReferenceEquals(levelClass, other.levelClass) && ReferenceEquals(heldGrowth, other.heldGrowth) && reapply == other.reapply && size == other.size;
    }

    // The public "size" of another mod's lasting size component. Its type is looked at once; afterwards the frame reads the value without garbage.
    internal sealed class CavalierSizeOverride
    {
        private const int Unreadable = -1;
        private static readonly Dictionary<Type, CavalierSizeOverride> Known = new Dictionary<Type, CavalierSizeOverride>();
        private readonly Func<BlueprintComponent, int> read;

        private CavalierSizeOverride(Func<BlueprintComponent, int> read) { this.read = read; }

        // Null for every other kind of component.
        internal static CavalierSizeOverride Of(Type type)
        {
            if (Known.TryGetValue(type, out var known)) return known;
            CavalierSizeOverride made = null;
            if (type.Name.EndsWith("SizeOverride", StringComparison.Ordinal))
            {
                var field = type.GetField("size", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                made = new CavalierSizeOverride(field == null || field.FieldType != typeof(Size) ? null : Getter(type, field));
            }
            return Known[type] = made;
        }

        internal bool Readable => read != null;

        internal int Value(BlueprintComponent component) => read == null ? Unreadable : read(component);

        private static Func<BlueprintComponent, int> Getter(Type type, FieldInfo field)
        {
            try
            {
                var component = Expression.Parameter(typeof(BlueprintComponent), "component");
                return Expression.Lambda<Func<BlueprintComponent, int>>(Expression.Convert(Expression.Field(Expression.Convert(component, type), field), typeof(int)), component).Compile();
            }
            catch (Exception) { return held => (int)(Size)field.GetValue(held); }
        }
    }

    // The Cavalier's own granting feature for one of them. The feature and its parts stay the same objects while the process lives.
    internal sealed class CavalierStockGrant
    {
        internal CavalierMount Mount;
        internal BlueprintFeature Feature;
        internal CavalierExistingPetPrerequisite NoPet;
        internal HorseCompanionAddPet AddPet;
        internal CavalierStockCompanion Companion;
        internal string DescriptionKey;
        internal bool Offered => Companion != null && Companion.Problem == null;
    }

    // Reads the nine stock companions by identity. Nothing here writes to a blueprint of the game or of another mod.
    internal static class CavalierStockCompanions
    {
        internal const int NeverLevel = int.MaxValue;
        private static readonly FieldInfo ChangeType = typeof(ChangeUnitSize).GetField("m_Type", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static CavalierStockCompanion[] Read(IDictionary<string, BlueprintScriptableObject> byId, IList<BlueprintScriptableObject> all, BlueprintFeature levelRank)
        {
            var carriers = new Dictionary<string, int>(StringComparer.Ordinal); var places = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var mount in CavalierMounts.Stock) { carriers[mount.DonorGuid] = 0; carriers[mount.UnitGuid] = 0; }
            if (all != null)
                for (var index = 0; index < all.Count; index++)
                {
                    var item = all[index]; var guid = ReferenceEquals(item, null) ? null : item.AssetGuid;
                    if (guid == null || !carriers.TryGetValue(guid, out var count)) continue;
                    // Another object of the same identity than the index holds: the game's lists and a loaded save would name two different animals.
                    var same = byId != null && byId.TryGetValue(guid, out var held) && ReferenceEquals(held, item);
                    carriers[guid] = count + (same ? 1 : 2);
                    if (!same || !places.ContainsKey(guid)) places[guid] = index;
                }
            return CavalierMounts.Stock.Select(mount => Placed(One(mount), all, places)).ToArray();

            CavalierStockCompanion One(CavalierMount mount)
            {
                try { return Read(mount, byId, all == null ? null : carriers, levelRank); }
                // Remembers what it could not read, so the frame's look does not read the whole library again and again.
                catch (Exception exception) { return new CavalierStockCompanion { Mount = mount, Unit = UnitOf(mount, byId), Seen = CavalierStockSeen.Of(mount, byId), Problem = "it could not be read (" + exception.GetType().Name + ": " + exception.Message + ")" }; }
            }
        }

        private static CavalierStockCompanion Placed(CavalierStockCompanion read, IList<BlueprintScriptableObject> all, Dictionary<string, int> places)
        {
            if (all == null) return read;
            read.Listed = all.Count; read.ReadUtc = DateTime.UtcNow;
            if (places.TryGetValue(read.Mount.DonorGuid, out read.FeatureAt)) read.FeatureThere = all[read.FeatureAt]; else read.FeatureAt = -1;
            if (places.TryGetValue(read.Mount.UnitGuid, out read.UnitAt)) read.UnitThere = all[read.UnitAt]; else read.UnitAt = -1;
            return read;
        }

        private static BlueprintUnit UnitOf(CavalierMount mount, IDictionary<string, BlueprintScriptableObject> byId) =>
            byId != null && byId.TryGetValue(mount.UnitGuid, out var held) && held is BlueprintUnit unit && unit.AssetGuid == mount.UnitGuid ? unit : null;

        private static BlueprintFeature DonorOf(CavalierMount mount, IDictionary<string, BlueprintScriptableObject> byId) =>
            byId != null && byId.TryGetValue(mount.DonorGuid, out var held) ? held as BlueprintFeature : null;

        private static CavalierStockCompanion Read(CavalierMount mount, IDictionary<string, BlueprintScriptableObject> byId, Dictionary<string, int> carriers, BlueprintFeature levelRank)
        {
            var read = new CavalierStockCompanion { Mount = mount, Unit = UnitOf(mount, byId) };
            var donor = DonorOf(mount, byId);
            read.Donor = donor;
            read.Seen = CavalierStockSeen.Of(mount, byId);
            read.Icon = ReferenceEquals(donor, null) ? null : donor.Icon;
            read.Reapply = !ReferenceEquals(donor, null) && donor.ReapplyOnLevelUp;
            var sources = donor?.ComponentsArray?.OfType<AddPet>().ToArray() ?? new AddPet[0];
            if (ReferenceEquals(donor, null)) read.Problem = "the game's companion feature " + mount.DonorGuid + " is missing or is another kind of blueprint";
            else if (donor.GetType() != typeof(BlueprintFeature) || donor.AssetGuid != mount.DonorGuid) read.Problem = "the companion feature " + mount.DonorGuid + " was replaced";
            else if (ReferenceEquals(read.Unit, null)) read.Problem = "its pet unit " + mount.UnitGuid + " is missing or is another kind of blueprint";
            else if (carriers != null && (carriers[mount.DonorGuid] != 1 || carriers[mount.UnitGuid] != 1)) read.Problem = "its companion feature or pet unit is not in the library exactly once";
            else if (sources.Length != 1) read.Problem = "its companion feature grants " + sources.Length + " pets";
            else if (!ReferenceEquals(sources[0].Pet, read.Unit)) read.Problem = "its companion feature grants another pet than " + mount.UnitGuid;
            else if (ReferenceEquals(levelRank, null) || !ReferenceEquals(sources[0].LevelRank, levelRank)) read.Problem = "its companion feature does not follow the common companion rank";
            else if (ReferenceEquals(sources[0].UpgradeFeature, null) || !byId.TryGetValue(sources[0].UpgradeFeature.AssetGuid ?? "", out var upgrade) || !ReferenceEquals(upgrade, sources[0].UpgradeFeature) ||
                sources[0].UpgradeLevel < 1 || sources[0].UpgradeLevel > CavalierBondPolicy.RankCap) read.Problem = "its growth is missing or stands at no companion rank";
            else if (!CanAdvance(read.Unit)) read.Problem = "its pet unit has no class levels, so it could never advance";
            if (read.Problem != null) return read;
            read.Source = sources[0];
            read.Upgrade = read.Source.UpgradeFeature;
            read.UpgradeLevel = read.Source.UpgradeLevel;
            read.Sizes = SizesOf(read.Unit, read.Upgrade, read.UpgradeLevel);
            return read;
        }

        // The game raises and grows a pet only by the class levels its own unit names.
        internal static bool CanAdvance(BlueprintUnit pet) => !ReferenceEquals(pet, null) && !ReferenceEquals(pet.GetComponent<AddClassLevels>()?.CharacterClass, null);

        // Whether the library still holds what was read (asked for one animal each frame, so without garbage).
        internal static bool Unchanged(CavalierStockCompanion read, IDictionary<string, BlueprintScriptableObject> byId, IList<BlueprintScriptableObject> all) =>
            read != null && byId != null && read.StillListed(all) && read.Seen.Same(CavalierStockSeen.Of(read.Mount, byId));

        // The size the pet has at first and after its growth. Null when a part this cannot read sets one of them.
        internal static CavalierMountSizes? SizesOf(BlueprintUnit unit, BlueprintFeature upgrade, int upgradeLevel)
        {
            var natural = (int)(ReferenceEquals(unit.Race, null) ? unit.Size : unit.Race.Size);
            var first = natural; var addsUp = false;
            foreach (var fact in unit.AddFacts ?? new BlueprintUnitFact[0])
                if (!Apply(fact, ref natural, ref first, ref addsUp)) return null;
            var grown = first; addsUp = false;
            if (!Apply(upgrade, ref natural, ref grown, ref addsUp)) return null;
            return new CavalierMountSizes(first, upgradeLevel, grown, addsUp);
        }

        // The game's own size change counts from the natural size, and only the last one holds. Call of the Wild's lasting override (a component
        // of its own with a public "size") becomes the natural size, so later effects add to it.
        private static bool Apply(BlueprintUnitFact fact, ref int natural, ref int size, ref bool addsUp)
        {
            foreach (var component in fact?.ComponentsArray ?? new BlueprintComponent[0])
            {
                if (ReferenceEquals(component, null)) continue;
                if (component is ChangeUnitSize change)
                {
                    if (ChangeType == null) return false;
                    size = Convert.ToInt32(ChangeType.GetValue(change)) == 0 ? natural + change.SizeDelta : (int)change.Size;
                    addsUp = false;
                }
                else if (CavalierSizeOverride.Of(component.GetType()) is CavalierSizeOverride lasting)
                {
                    if (!lasting.Readable) return false;
                    size = natural = lasting.Value(component);
                    addsUp = true;
                }
            }
            return true;
        }
    }

    // Puts one animal at the head of one mount choice (the game sorts the rows by recommendation, then by name). It chooses nothing.
    internal sealed class CavalierFamiliarMount : LevelUpRecommendationComponent
    {
        public BlueprintScriptableObject Selection;

        public override RecommendationPriority GetPriority(LevelUpState levelUpState)
        {
            if (levelUpState?.Selections != null)
                foreach (var state in levelUpState.Selections)
                    if (!ReferenceEquals(state, null) && ReferenceEquals(state.Selection, Selection)) return RecommendationPriority.Good;
            return RecommendationPriority.Same;
        }
    }
}
