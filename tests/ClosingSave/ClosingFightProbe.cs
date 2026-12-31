using System;
using System.Collections.Generic;
using KingmakerMountedCombat.Diagnostics;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

// The made-up fights of scripts/Test-ClosingSaveReader.ps1, read into the product's own class and written by the recorder's own code under JSON defaults like the game's.
public static class ClosingFightProbe
{
    private sealed class OptInGameResolver : DefaultContractResolver
    {
        protected override IList<JsonProperty> CreateProperties(Type type, MemberSerialization memberSerialization)
            => base.CreateProperties(type, MemberSerialization.OptIn);
    }

    public static int Consulted;

    // A field that the product does not have is an error here, not a field more.
    public static string Record(string fight) { return Under(fight, ClosingFightRecord.Of); }
    public static string Bare(string fight) { return Under(fight, saved => JObject.FromObject(saved)); }

    private static string Under(string fight, Func<SavedCombatData, JObject> write)
    {
        SavedCombatData saved;
        using (var reader = new JsonTextReader(new System.IO.StringReader(fight))) saved = MountedSaveCodec.CreateSerializer().Deserialize<SavedCombatData>(reader);
        var previous = JsonConvert.DefaultSettings;
        Consulted = 0;
        try
        {
            JsonConvert.DefaultSettings = () => { Consulted++; return new JsonSerializerSettings { ContractResolver = new OptInGameResolver(), PreserveReferencesHandling = PreserveReferencesHandling.Objects }; };
            return write(saved).ToString(Formatting.None);
        }
        finally { JsonConvert.DefaultSettings = previous; }
    }
}
