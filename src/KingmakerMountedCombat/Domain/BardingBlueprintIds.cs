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
            new BardingBlueprintId("Type.Breastplate", "e50b5f7c3314df029084c4accacc9a19"),
            // Suits: every save with a suit in it names these.
            new BardingBlueprintId("Leather", "14a227093a21b7f73c8b5fe05329c937"),
            new BardingBlueprintId("Breastplate", "290dad4a3d51c1b1b7a1226f6fccf2ad"),
            new BardingBlueprintId("Type.FullPlate", "5cd1d86ca38540aaadd9907b28ee686b"),
            new BardingBlueprintId("FullPlate", "9ed54d2df18439da00c29efdca719e9a"),
            // The feat (HorseCompanionBlueprintService.BardingTraining.cs): the save of a character who took it names it.
            new BardingBlueprintId("Training", "9f3393cb3f9c5c7504be719aab878698")
        };

        // Those of the suits. The feat is registered with the other feats and is in the library before them.
        internal static IEnumerable<string> Suits => All.Where(identity => identity.Key != "Training").Select(identity => identity.Guid);

        internal static string Guid(string key) => All.Single(identity => string.Equals(identity.Key, key, StringComparison.Ordinal)).Guid;
    }
}
