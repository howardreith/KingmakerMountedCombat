using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // The saved fight as the closing-save runs write it down. The game's own JSON defaults keep only marked members, and nothing of ours is marked: a bare conversion leaves
    // {"$id":"1"}. The archive's serializer never asks those defaults. No engine types: scripts/Test-ClosingSaveReader.ps1 runs this very code with such defaults installed.
    internal static class ClosingFightRecord
    {
        internal static JObject Of(SavedCombatData fight) => JObject.FromObject(fight, MountedSaveCodec.CreateSerializer());
    }
}
