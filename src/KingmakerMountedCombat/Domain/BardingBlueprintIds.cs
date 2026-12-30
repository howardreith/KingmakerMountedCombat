using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Domain
{
    // Stable identities of the barding blueprints: MD5("KMC.Barding/" + key) in lowercase hexadecimal, written out so that a save never depends
    // on a computation. The component tests recompute each one. An identity is never given another meaning, and a retired one stays listed.
    internal sealed class BardingBlueprintId
    {
        internal BardingBlueprintId(string key, string guid) { Key = key; Guid = guid; }
        internal readonly string Key, Guid;
    }

    internal static class BardingBlueprintIds
    {
        internal const string Namespace = "KMC.Barding/";

        internal static readonly BardingBlueprintId[] All =
        {
            // Armor types: the numbers of a suit. No save names them, but they are in the library.
            new BardingBlueprintId("Type.Leather", "d6c2ef4d3b9d6c33b77a4ac0d7bacc89"),
            new BardingBlueprintId("Type.StuddedLeather", "a4439dc3873b6d27968ef7b76f506f15"),
            new BardingBlueprintId("Type.ChainShirt", "9ed1056fee9d7099ce0d63455e374a33"),
            new BardingBlueprintId("Type.Breastplate", "e50b5f7c3314df029084c4accacc9a19"),
            new BardingBlueprintId("Type.FullPlate", "5cd1d86ca38540aaadd9907b28ee686b"),
            // Suits: every save with a suit in it names these.
            new BardingBlueprintId("Leather", "14a227093a21b7f73c8b5fe05329c937"),
            new BardingBlueprintId("StuddedLeather", "1a933910cf6030989a79e3e27a467754"),
            new BardingBlueprintId("StuddedLeather.1", "5be12256ce91e8322911a0c8d7a3d1b9"),
            new BardingBlueprintId("StuddedLeather.2", "53e859268b33afad169a1474b1aa0653"),
            new BardingBlueprintId("StuddedLeather.3", "b2f8995b1ea94be4f526dbb7b4ea383a"),
            new BardingBlueprintId("ChainShirt", "78d27fca6e096596e89cf22056b5d743"),
            new BardingBlueprintId("Breastplate", "290dad4a3d51c1b1b7a1226f6fccf2ad"),
            new BardingBlueprintId("Breastplate.1", "140991e7f20188d0db5b06a721749c8d"),
            new BardingBlueprintId("Breastplate.2", "b13fcc277e2441a5ffb36d003bf9ea1b"),
            new BardingBlueprintId("Breastplate.3", "da97c92b5073976ad9e2037611d7c348"),
            new BardingBlueprintId("FullPlate", "9ed54d2df18439da00c29efdca719e9a"),
            new BardingBlueprintId("FullPlate.1", "464f3a69800f5f1fc8ce193608eca1e1"),
            new BardingBlueprintId("FullPlate.2", "db33640e24e63539be9ec990739c9dc5"),
            new BardingBlueprintId("FullPlate.3", "41578dd782d10d293291e378b8a222cc"),
            // The three named ones, each found in one place of the campaign.
            new BardingBlueprintId("Stagrunner", "9f02805c56462ebf2ee3a783439e6c66"),
            new BardingBlueprintId("Cartguard", "9b5900e0cc020332de6430ac46ee0509"),
            new BardingBlueprintId("LastOutrider", "df4f8d2cd280e075d5b3c6e307d66731"),
            // What the capital's smith gets later (BardingStock.Deliveries): his table in a save names these from then on.
            new BardingBlueprintId("Stock.2", "2b015e7e5f67cd3d5b51066fc4680123"),
            new BardingBlueprintId("Stock.3", "bb35fb4b160eb2d7a8147609099ec8dc"),
            // The feat (HorseCompanionBlueprintService.BardingTraining.cs): the save of a character who took it names it.
            new BardingBlueprintId("Training", "9f3393cb3f9c5c7504be719aab878698")
        };

        // Those of the suits and of the deliveries. The feat is registered with the other feats and is in the library before them.
        internal static IEnumerable<string> Suits => All.Where(identity => identity.Key != "Training").Select(identity => identity.Guid);

        // A copy of a blueprint that another mod keeps under a longer name of the same identity: Craft Magic Items writes "<identity>#CraftMagicItems(...)" for a suit that was enchanted there.
        internal static bool IsCopy(string guid, string of) => guid != null && of != null && guid.Length > of.Length && guid[of.Length] == '#' && guid.StartsWith(of, StringComparison.Ordinal);

        // Whether a save that holds this name needs the mod for it.
        internal static bool Names(string guid) => All.Any(identity => string.Equals(identity.Guid, guid, StringComparison.Ordinal) || IsCopy(guid, identity.Guid));

        internal static string Guid(string key) => All.Single(identity => string.Equals(identity.Key, key, StringComparison.Ordinal)).Guid;
    }
}
