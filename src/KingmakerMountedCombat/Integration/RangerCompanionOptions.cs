using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic.FactLogic;

namespace KingmakerMountedCombat.Integration
{
    // The Ranger companion list that Mounted Combat appends to. Two base lists are known exactly: the game's own twelve options, and the
    // seven that Call of the Wild leaves. Another mod may have added companions behind them (Evocation Plus adds Sir Maximus). Any other
    // list, or an addition that is no sound companion, is reported and kept as it was found: Mounted Combat uses none of these options, so
    // another mod's fault in one of them costs nothing of its own. Nothing here writes.
    internal static class RangerCompanionOptions
    {
        private const int ReportedOptions = 32, ReportedCharacters = 64;

        private static readonly string[] RewrittenBase =
        {
            "472091361cf118049a2b4339c4ea836a",
            HorseCompanionBlueprintService.DogFeatureGuid,
            "e992949eba096644784592dc7f51a5c7",
            "aa92fea676be33d4dafd176d699d7996",
            "2ee2ba60850dd064e8b98bf5c2c946ba",
            "ece6bde3dfc76ba4791376428e70621a",
            "67a9dc42b15d0954ca4689b13e8dedea"
        };

        private static readonly string[] NativeBase =
        {
            "472091361cf118049a2b4339c4ea836a",
            "f6f1cdcc404f10c4493dc1e51208fd6f",
            "afb817d80b843cc4fa7b12289e6ebe3d",
            "f9ef7717531f5914a9b6ecacfad63f46",
            HorseCompanionBlueprintService.DogFeatureGuid,
            "e992949eba096644784592dc7f51a5c7",
            "aa92fea676be33d4dafd176d699d7996",
            "2ee2ba60850dd064e8b98bf5c2c946ba",
            HorseCompanionBlueprintService.MammothFeatureGuid,
            "ece6bde3dfc76ba4791376428e70621a",
            "126712ef923ab204983d6f107629c895",
            "67a9dc42b15d0954ca4689b13e8dedea"
        };

        internal static int NativeBaseCount => NativeBase.Length;

        // The length of the complete, ordered base list that these options begin with; 0 when they begin with neither.
        internal static int BaseCount(BlueprintFeature[] features) =>
            Matching(features, NativeBase) == NativeBase.Length ? NativeBase.Length :
            Matching(features, RewrittenBase) == RewrittenBase.Length ? RewrittenBase.Length : 0;

        // Why nothing can be added to this list, null when something can: it is not there, a place in it is empty, or an option has the id of
        // one of Mounted Combat's own blueprints. Only the Ranger goes without the Horse and the Riding Dog then.
        internal static string Unusable(BlueprintFeature[] features)
        {
            if (features == null) return "there is no list";
            for (var index = 0; index < features.Length; index++)
            {
                if (ReferenceEquals(features[index], null)) return "the option at index " + Number(index) + " is missing";
                if (HorseCompanionBlueprintService.OwnsIdentity(features[index].AssetGuid))
                    return "the option at index " + Number(index) + " has an id that belongs to Mounted Combat";
            }
            return null;
        }

        // What was wrong, and the identities that were found.
        internal static string Described(BlueprintFeature[] features, string reason) => reason + "; observedCount=" +
            (features == null ? "null" : Number(features.Length)) + "; observedFirst32=" + (features == null ? "<null>" :
                string.Join(",", features.Take(ReportedOptions).Select(feature => feature == null ? "<null>" : Shown(feature.AssetGuid)))) + ".";

        // Another mod chose this text: one value never fills the log.
        internal static string Shown(string text) => text == null || text.Length <= ReportedCharacters ? text : text.Substring(0, ReportedCharacters) + "...";

        // How the list differs from a known one with sound additions, null when it does not.
        internal static string Refusal(BlueprintFeature[] features, LibraryScriptableObject library, IList<BlueprintScriptableObject> allBlueprints)
        {
            if (features == null) return "there is no list";
            var count = BaseCount(features);
            if (count == 0)
            {
                var native = Matching(features, NativeBase);
                var rewritten = Matching(features, RewrittenBase);
                return "it does not begin with the native twelve or the Call of the Wild seven options; the first difference from the " +
                    (native > rewritten ? "native twelve" : "Call of the Wild seven") + " is at index " + Number(Math.Max(native, rewritten));
            }
            for (var index = count; index < features.Length; index++)
            {
                var fault = AdditionFault(features, index, library, allBlueprints);
                if (fault != null) return "its " + Number(count) + " base options are exact, but the addition at index " + Number(index) + " " + fault;
            }
            return null;
        }

        // An addition is a registered feature of its own whose one AddPet brings a registered animal.
        private static string AdditionFault(BlueprintFeature[] features, int index, LibraryScriptableObject library, IList<BlueprintScriptableObject> allBlueprints)
        {
            var feature = features[index];
            if (feature == null) return "is missing";
            if (string.IsNullOrWhiteSpace(feature.AssetGuid)) return "has no id";
            for (var earlier = 0; earlier < index; earlier++)
            {
                if (ReferenceEquals(features[earlier], feature) || SameId(features[earlier].AssetGuid, feature.AssetGuid))
                    return "repeats the option at index " + Number(earlier);
            }
            if (HorseCompanionBlueprintService.OwnsIdentity(feature.AssetGuid)) return "has an id that belongs to Mounted Combat";
            if (feature is IFeatureSelection) return "is a list of its own, not one companion";
            var fault = RegistrationFault(feature, library, allBlueprints);
            if (fault != null) return fault;
            var pets = feature.ComponentsArray == null ? new AddPet[0] : feature.ComponentsArray.OfType<AddPet>().ToArray();
            if (pets.Length != 1) return "has " + Number(pets.Length) + " AddPet components, not one";
            // A destroyed component is still in the array, but no longer in the game.
            if (pets[0] == null) return "has an AddPet that no longer exists";
            var pet = pets[0].Pet;
            if (pet == null) return "names no animal";
            if (string.IsNullOrWhiteSpace(pet.AssetGuid)) return "names an animal without an id";
            if (HorseCompanionBlueprintService.OwnsIdentity(pet.AssetGuid)) return "names an animal whose id belongs to Mounted Combat";
            fault = RegistrationFault(pet, library, allBlueprints);
            return fault == null ? null : "names an animal that " + fault;
        }

        // The library resolves the id to exactly this object, and its list of all blueprints holds that id once.
        private static string RegistrationFault(BlueprintScriptableObject value, LibraryScriptableObject library, IList<BlueprintScriptableObject> allBlueprints)
        {
            BlueprintScriptableObject registered;
            if (library?.BlueprintsByAssetId == null || allBlueprints == null) return "cannot be checked against the blueprint library";
            if (!library.BlueprintsByAssetId.TryGetValue(value.AssetGuid, out registered)) return "is not registered in the blueprint library";
            if (!ReferenceEquals(registered, value)) return "is not the blueprint that the library holds under its id";
            var same = allBlueprints.Where(item => !ReferenceEquals(item, null) && SameId(item.AssetGuid, value.AssetGuid)).ToArray();
            return same.Length == 1 && ReferenceEquals(same[0], value) ? null : "is not listed exactly once among all blueprints";
        }

        private static int Matching(BlueprintFeature[] features, string[] expected)
        {
            var index = 0;
            while (features != null && index < features.Length && index < expected.Length && features[index] != null &&
                string.Equals(features[index].AssetGuid, expected[index], StringComparison.Ordinal)) index++;
            return index;
        }

        private static bool SameId(string first, string second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
