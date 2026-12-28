using System;
using System.Collections.Generic;
using System.Linq;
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
        internal BlueprintComponent[] Parts;
        internal BlueprintUnit Unit;
        internal BlueprintFeature Upgrade;
        internal int UpgradeLevel;
        internal bool Reapply;
        internal UnityEngine.Sprite Icon;
        internal CavalierMountSizes? Sizes;
        internal string Problem;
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
            var carriers = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var mount in CavalierMounts.Stock) { carriers[mount.DonorGuid] = 0; carriers[mount.UnitGuid] = 0; }
            if (all != null)
                foreach (var item in all)
                {
                    var guid = ReferenceEquals(item, null) ? null : item.AssetGuid;
                    if (guid != null && carriers.TryGetValue(guid, out var count)) carriers[guid] = count + 1;
                }
            return CavalierMounts.Stock.Select(mount =>
            {
                try { return Read(mount, byId, all == null ? null : carriers, levelRank); }
                catch (Exception exception)
                {
                    // Remembers what it could not read, so the frame's look does not read the whole library again and again.
                    var donor = DonorOf(mount, byId);
                    return new CavalierStockCompanion { Mount = mount, Unit = UnitOf(mount, byId), Donor = donor, Parts = donor?.ComponentsArray, Problem = "it could not be read (" + exception.GetType().Name + ": " + exception.Message + ")" };
                }
            }).ToArray();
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
            read.Parts = donor?.ComponentsArray;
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
            if (read.Problem != null) return read;
            read.Source = sources[0];
            read.Upgrade = read.Source.UpgradeFeature;
            read.UpgradeLevel = read.Source.UpgradeLevel;
            read.Sizes = SizesOf(read.Unit, read.Upgrade, read.UpgradeLevel);
            return read;
        }

        // Whether the library still holds what was read (asked for one animal each frame, so without garbage).
        internal static bool Unchanged(CavalierStockCompanion read, IDictionary<string, BlueprintScriptableObject> byId)
        {
            if (read == null || byId == null) return false;
            byId.TryGetValue(read.Mount.DonorGuid, out var donor);
            byId.TryGetValue(read.Mount.UnitGuid, out var unit);
            if (!ReferenceEquals(donor as BlueprintFeature, read.Donor) || !ReferenceEquals(unit as BlueprintUnit, read.Unit)) return false;
            if (read.Problem != null) return ReferenceEquals(read.Donor?.ComponentsArray, read.Parts);
            AddPet source = null; var sources = 0;
            var components = read.Donor.ComponentsArray;
            for (var index = 0; components != null && index < components.Length; index++) if (components[index] is AddPet pet) { source = pet; sources++; }
            return sources == 1 && ReferenceEquals(source, read.Source) && ReferenceEquals(source.Pet, read.Unit) && ReferenceEquals(source.UpgradeFeature, read.Upgrade) &&
                source.UpgradeLevel == read.UpgradeLevel && read.Donor.AssetGuid == read.Mount.DonorGuid;
        }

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
                else if (component.GetType().Name.EndsWith("SizeOverride", StringComparison.Ordinal))
                {
                    var field = component.GetType().GetField("size", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (field == null || field.FieldType != typeof(Size)) return false;
                    size = natural = (int)(Size)field.GetValue(component);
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
