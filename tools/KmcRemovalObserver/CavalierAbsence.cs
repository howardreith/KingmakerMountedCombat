using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace KmcRemovalObserver
{
    // The start without the mod after a Cavalier's removal (Sprint 08B): whom the launcher expects, and the two files it holds while the run may go on.
    public sealed class ObserverCavalier
    {
        [JsonProperty("lockPath")] public string LockPath { get; set; }
        [JsonProperty("livePath")] public string LivePath { get; set; }
        [JsonProperty("fighterIds")] public string[] FighterIds { get; set; }
        [JsonProperty("formerPetIds")] public string[] FormerPetIds { get; set; }
        [JsonProperty("fighterClassGuid")] public string FighterClassGuid { get; set; }

        internal IEnumerable<string> Problems()
        {
            if (new[] { LockPath, LivePath }.Any(path => string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path))) yield return "The launcher's two locks need absolute paths.";
            var ids = (FighterIds ?? new string[0]).Concat(FormerPetIds ?? new string[0]).ToArray();
            if (FighterIds?.Length != 2 || FormerPetIds?.Length != 2 || ids.Any(string.IsNullOrWhiteSpace) || ids.Distinct(StringComparer.Ordinal).Count() != 4) yield return "The two retrained characters and their two former companions are not named.";
            if (FighterClassGuid != "48ac8db94d5de7645906c7d0ad3bcfbd") yield return "The retrained class is not the Fighter.";
        }
    }

    // What the observation needs of this process: the launcher's locks, a clear screen, no save at all, and every identity of the mod that the
    // game asks for and does not find. The game reports such a miss in its own log only, which a released build does not write.
    internal sealed class CavalierAbsence : IDisposable
    {
        private const string HarmonyId = "KmcRemovalObserver.CavalierAbsence";
        private static CavalierAbsence current;
        private readonly ObserverCavalier expected;
        private readonly HashSet<string> identities;
        private readonly HashSet<string> missed = new HashSet<string>(StringComparer.Ordinal), found = new HashSet<string>(StringComparer.Ordinal), before = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> refusedSaves = new List<string>();
        private readonly Func<bool> dialog, working;
        private HarmonyInstance harmony;

        internal CavalierAbsence(ObserverCavalier expected, IEnumerable<string> identities) : this(expected, identities, DialogShown, NativeWorking) { }

        internal CavalierAbsence(ObserverCavalier expected, IEnumerable<string> identities, Func<bool> dialog, Func<bool> working)
        {
            this.expected = expected; this.identities = new HashSet<string>(identities, StringComparer.Ordinal); this.dialog = dialog; this.working = working;
            current = this;
        }

        internal void Install()
        {
            harmony = HarmonyInstance.Create(HarmonyId);
            Patch(typeof(SaveManager), "SaveRoutine", 0x06008029, new[] { typeof(SaveInfo), typeof(bool) }, nameof(SavePrefix), null);
            Patch(typeof(SaveManager), "DeleteSave", 0x06008021, new[] { typeof(string) }, nameof(DeletePrefix), null);
            Patch(typeof(SaveManager), "DeleteSave", 0x06008022, new[] { typeof(SaveInfo) }, nameof(DeletePrefix), null);
            Patch(typeof(ResourcesLibrary), "TryGetBlueprint", 0x06009708, new[] { typeof(string) }, null, nameof(LookupPostfix));
        }

        private void Patch(Type type, string name, int token, Type[] parameters, string prefix, string postfix)
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            var method = type.GetMethods(all).SingleOrDefault(candidate => candidate.Name == name && !candidate.IsGenericMethodDefinition && candidate.GetParameters().Select(part => part.ParameterType).SequenceEqual(parameters));
            if (method == null || method.MetadataToken != token) throw new InvalidOperationException("The observer's contract changed: " + type.FullName + "." + name);
            Func<string, HarmonyMethod> own = called => called == null ? null : new HarmonyMethod(typeof(CavalierAbsence).GetMethod(called, all));
            harmony.Patch(method, own(prefix), own(postfix), null);
        }

        // Every save of this game starts with this one routine. None is asked for here, so none is begun: an empty one ends at once.
        private static bool SavePrefix(SaveInfo saveInfo, ref IEnumerator<object> __result)
        {
            if (current == null) return true;
            current.refusedSaves.Add("save " + (saveInfo == null ? "<null>" : saveInfo.Type + " " + saveInfo.Name));
            __result = Enumerable.Empty<object>().GetEnumerator();
            return false;
        }

        private static bool DeletePrefix()
        {
            if (current == null) return true;
            current.refusedSaves.Add("delete");
            return false;
        }

        private static void LookupPostfix(string assetId, BlueprintScriptableObject __result)
        {
            if (current != null) current.Looked(assetId, !ReferenceEquals(__result, null));
        }

        // Set as the save is loaded. Before that another mod may ask whether this one is there, which says nothing about the save.
        internal volatile bool Loading;

        // Every lookup of an identity of the mod counts, also one that something in this process answers.
        internal void Looked(string identity, bool answered)
        {
            if (identity == null || !identities.Contains(identity)) return;
            lock (missed) (!Loading ? before : answered ? found : missed).Add(identity);
        }

        private string[] Sorted(HashSet<string> set) { lock (missed) return set.OrderBy(id => id, StringComparer.Ordinal).ToArray(); }
        internal string[] Missed => Sorted(missed);
        internal string[] Found => Sorted(found);
        internal string[] Before => Sorted(before);

        // The digest of the set this observer really looks for, as the launcher computes it for the candidate's list.
        internal string Registry
        {
            get
            {
                using (var sha = SHA256.Create())
                    return BitConverter.ToString(sha.ComputeHash(Encoding.ASCII.GetBytes(string.Join("\n", identities.OrderBy(id => id, StringComparer.Ordinal).ToArray())))).Replace("-", string.Empty).ToLowerInvariant();
            }
        }
        internal string[] RefusedSaves => refusedSaves.ToArray();

        // Whether a line of the engine's log speaks of the mod by one of its identities.
        internal bool Names(string text) => Loading && text != null && identities.Any(id => text.IndexOf(id, StringComparison.OrdinalIgnoreCase) >= 0);

        // Why the run may not go on, null when it may. Asked on every frame, and again when the menu calls back.
        internal string Lost()
        {
            try
            {
                if (dialog()) return "an unexpected native dialog is shown";
                if (refusedSaves.Count != 0) return "the game asked for a save: " + string.Join(", ", refusedSaves.ToArray());
                return Held(expected.LockPath, FileShare.ReadWrite) && Held(expected.LivePath, FileShare.Read) ? null : "the launcher's lock or launch phase is not held";
            }
            catch (Exception exception) { return "custody could not be read (" + exception.GetType().Name + ")"; }
        }

        // The launcher keeps each file open: it exists and cannot be opened beside it.
        private static bool Held(string path, FileShare share)
        {
            if (!File.Exists(path)) return false;
            try { using (new FileStream(path, FileMode.Open, FileAccess.Read, share)) { } return false; }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
            catch (IOException) { return true; }
        }

        // A result has to wait while the game still loads or writes.
        internal bool Working() { try { return working(); } catch (Exception) { return false; } }

        private static bool NativeWorking() => LoadingProcess.Instance != null && LoadingProcess.Instance.IsLoadingInProcess || Game.Instance?.SaveManager != null && Game.Instance.SaveManager.CommitInProgress;

        private static bool DialogShown() => Game.Instance != null && Game.Instance.IsModeActive(GameModeType.Dialog) || DialogMessageBox.Instance != null && DialogMessageBox.Instance.IsShown;

        // The two retrained characters, class by class, and whoever is left of their companions, wherever in the loaded world he is.
        internal JObject People(Game game)
        {
            var units = game.State.Units.Concat(game.Player.AllCharacters).Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>()).Where(unit => unit != null).Distinct().ToArray();
            return new JObject {
                ["fighters"] = new JArray(expected.FighterIds.Select(id => units.FirstOrDefault(unit => unit.UniqueId == id)).Where(unit => unit != null).Select(unit => (object)new JObject { ["id"] = unit.UniqueId, ["level"] = unit.Descriptor.Progression.CharacterLevel,
                    ["classes"] = new JArray(unit.Descriptor.Progression.Classes.Select(data => data.CharacterClass.AssetGuid + ":" + data.Level).ToArray()), ["hasPet"] = unit.Descriptor.Pet != null }).ToArray()),
                ["formerPets"] = new JArray(units.Where(unit => expected.FormerPetIds.Contains(unit.UniqueId)).Select(unit => unit.UniqueId).ToArray()),
                ["modUnits"] = new JArray(units.Where(unit => unit.Blueprint != null && identities.Contains(unit.Blueprint.AssetGuid)).Select(unit => unit.UniqueId).ToArray()) };
        }

        internal bool AsRetrained(JObject people) => ((JArray)people["formerPets"]).Count == 0 && ((JArray)people["modUnits"]).Count == 0 && ((JArray)people["fighters"]).Count == 2 &&
            people["fighters"].All(row => (int)row["level"] == 2 && !(bool)row["hasPet"] && ((JArray)row["classes"]).Count == 1 && (string)row["classes"][0] == expected.FighterClassGuid + ":2");

        public void Dispose() { if (ReferenceEquals(current, this)) current = null; try { harmony?.UnpatchAll(HarmonyId); } catch (Exception) { } }
    }
}
