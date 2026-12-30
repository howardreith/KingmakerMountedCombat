using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Loot;
using Kingmaker.EntitySystem;
using Kingmaker.PubSubSystem;
using Kingmaker.View.MapObjects;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // The three named suits as rows of the game's own fixed loot. The game alone fills its containers from there; the mod opens and refills none.
    // The story can throw away what the game kept of a place. If the party gets there again (Bag of Tricks can send it), the game fills the place anew, and would add a second suit. So a container it
    // makes anew gets none, neither then nor later, the mod switched on or off: the game still knows that the party has been there, and the container is not among what it kept.
    internal sealed class BardingSites : IResourcePreloadHandler, IAreaLoadingStagesHandler, IDisposable
    {
        private static readonly FieldInfo Known = Memory();
        private static readonly PropertyInfo Stash = typeof(Kingmaker.EntitySystem.Persistence.SaveManager).Assembly.GetType("Kingmaker.EntitySystem.Persistence.AreaDataStash")?.GetProperty("Folder", BindingFlags.Static | BindingFlags.Public);
        private readonly HashSet<string> reported = new HashSet<string>(StringComparer.Ordinal);
        private readonly IModLogger logger;

        private readonly IDisposable events;
        private BardingGraph graph;
        private IDictionary<string, BlueprintScriptableObject> library;
        private bool on = true;
        private BardingFind again;

        internal BardingSites(IModLogger logger) { this.logger = logger; events = EventBus.Subscribe(this); }
        public void Dispose() => events?.Dispose();

        // The state of the place is there, and none of its containers has been compared with the lists yet.
        public void OnPreloadResources()
        {
            again = null;
            if (!BardingOffer.Open || graph == null) return;
            var game = Game.Instance; var state = game?.State?.LoadedAreaState; var area = state?.Blueprint;
            if (area == null) return;
            again = Refilled(area.AssetGuid, state.MainState.AllEntityData.Select(thing => thing.UniqueId), Visited(game.Player, area));
            Publish(graph, library, on);
        }

        public void OnAreaScenesLoaded()
        {
            var find = again; again = null;
            if (find == null) return;
            var container = Game.Instance.State.MapObjects.FirstOrDefault(thing => thing.UniqueId == find.Container)?.View?.InteractionComponent as LootComponent;
            if (container?.Data is LootComponent.LootPersistentData data && Close(data)) logger?.Info(find.Place + " was made anew by the game. Its find was there once and does not come again.");
            else logger?.Error("The container of " + find.Suit + " in " + find.Place + " could not be closed to a second suit.");
        }

        public void OnAreaLoadingComplete() { }

        // The party has been to the place, and what the game kept of it does not have the container: the game will make it again.
        internal static BardingFind Refilled(string area, IEnumerable<string> kept, bool visited)
        {
            var find = visited ? BardingFinds.All.FirstOrDefault(row => row.Area == area) : null;
            return find == null || kept.Contains(find.Container) ? null : find;
        }

        // The note that a container gets no suit any more stands in the game's own memory of it, saved with the place: none of the game's bare hand, a thing no list has. It means nothing to the game
        // and names nothing of this mod, so it is there with the mod switched off and does not make the campaign need it.
        private const string Note = "20375b5a0c9243d45966bd72c690ab74";

        internal static bool Close(LootComponent.LootPersistentData data)
        {
            if (!(Known?.GetValue(data) is Dictionary<BlueprintItem, int> known) || !(ResourcesLibrary.TryGetBlueprint(Note) is BlueprintItem hand)) return false;
            known[hand] = 0; return true;
        }

        internal static bool Closed(LootComponent.LootPersistentData data) => data != null && Known?.GetValue(data) is Dictionary<BlueprintItem, int> known && known.Keys.Any(item => item != null && item.AssetGuid == Note);

        // Whether this container, as the game kept it from the last visit, had a suit of this mod. What it has but nobody can read counts as yes: a row too few would take a suit out of it.
        internal static bool Had(LootComponent.LootPersistentData kept) => kept != null && Names(kept).Any();

        private static LootComponent.LootPersistentData Kept(BardingFind find)
        {
            var state = Game.Instance?.State?.LoadedAreaState;
            return state?.Blueprint?.AssetGuid != find.Area ? null : state.MainState?.AllEntityData.OfType<Kingmaker.EntitySystem.Entities.MapObjectEntityData>().FirstOrDefault(thing => thing.UniqueId == find.Container)?.GetComponentData<LootComponent.LootPersistentData>();
        }

        private static bool Visited(Player player, BlueprintArea area) => player?.VisitedAreasData != null && player.VisitedAreasData.ContainsKey(area);

        internal int Rows { get; private set; }

        // Again and again is the same as once. A list that is not the expected one stays as it is, and the other two get theirs. A container that was made
        // anew has no row, ever. While the mod is switched off, a place has its
        // row only if its container had a suit before, so playing on does not make a campaign need the mod. There the row stays: without it the game would take the suit back and later put a new one
        // there. The game reads a list only when it makes the place, so this is decided anew before each.
        internal void Publish(BardingGraph graph, IDictionary<string, BlueprintScriptableObject> byId, bool on = true)
        {
            this.graph = graph; library = byId; this.on = on;
            var rows = 0;
            foreach (var find in BardingFinds.All)
            {
                try
                {
                    if (!byId.TryGetValue(find.Loot, out var held) || !(held is BlueprintLoot loot) || loot.name != find.LootName || loot.Area?.AssetGuid != find.Area || loot.Items == null)
                        throw new InvalidOperationException("the loot " + find.Loot + " is missing or another one");
                    var suit = graph.Items[find.Suit];
                    var kept = Kept(find);
                    if (find == again || Closed(kept) || !on && !Had(kept))
                    {
                        if (loot.Items.Any(entry => IsSuit(entry, suit))) loot.Items = loot.Items.Where(entry => !IsSuit(entry, suit)).ToArray();
                        continue;
                    }
                    if (loot.Items.Count(entry => IsSuit(entry, suit)) != 1 || !loot.Items.Any(entry => ReferenceEquals(entry?.Item, suit) && entry.Count == 1))
                        loot.Items = loot.Items.Where(entry => !IsSuit(entry, suit)).Concat(new[] { new LootEntry { Item = suit, Count = 1 } }).ToArray();
                    rows++;
                }
                catch (Exception exception)
                {
                    var message = BardingSuits.All.Single(suit => suit.Key == find.Suit).Name + " lies nowhere: " + exception.GetBaseException().Message + ".";
                    if (reported.Add(message)) logger?.Error(message);
                }
            }
            Rows = rows;
        }

        // By identity, not by object: after the game's library was replaced the row of before holds the suit of before.
        private static bool IsSuit(LootEntry entry, BlueprintItem suit) => entry?.Item != null && (ReferenceEquals(entry.Item, suit) || entry.Item.AssetGuid == suit.AssetGuid);

        // ---- the check before the mod is removed
        // A container that had a suit goes on naming it, taken or not, for as long as the game keeps that place. First the place the party is in, then those it left: the game keeps them as files,
        // and leaves the files of a place the story has done with where they are, without ever saving them again. So only the places it still keeps count. What cannot be read counts as a
        // reference. The scan of the written save, which sees every other place as well, stays the last word.
        internal static IEnumerable<string> References(Game game)
        {
            foreach (var thing in game.State.MapObjects)
                if (thing?.View?.InteractionComponent is LootComponent container && container.Data is LootComponent.LootPersistentData data)
                    foreach (var name in Names(data)) yield return "a container here [" + thing.UniqueId + "] " + name;
            var kept = game.State.SavedAreaStates.Where(state => state != null && state != game.State.LoadedAreaState && state.Blueprint != null)
                .GroupBy(state => state.Blueprint.AssetGuid).ToDictionary(states => states.Key, states => states.First().GetAdditionalSceneStates().Select(scene => scene.SceneName).ToArray());
            foreach (var reference in Left(Stash?.GetValue(null, null) as string, kept)) yield return reference;
        }

        internal static IEnumerable<string> Names(LootComponent.LootPersistentData data)
        {
            foreach (var item in data.Loot ?? Enumerable.Empty<Kingmaker.Items.ItemEntity>()) if (IsBarding(item?.Blueprint?.AssetGuid)) yield return "holds " + item.Name;
            if (Known == null) { yield return "could not be read"; yield break; }
            foreach (var known in (Known.GetValue(data) as Dictionary<BlueprintItem, int>)?.Keys.ToArray() ?? new BlueprintItem[0]) if (IsBarding(known?.AssetGuid)) yield return "remembers " + known.Name;
        }

        // Of each place the game still keeps, the parts beside its main one. The names of the files are the game's (AreaDataStash.FileName).
        internal static IEnumerable<string> Left(string folder, IDictionary<string, string[]> kept)
        {
            if (folder == null) { yield return "the places the party left [places] could not be read"; yield break; }
            if (!Directory.Exists(folder)) yield break;
            foreach (var find in BardingFinds.All.Where(find => kept.ContainsKey(find.Area)))
                foreach (var part in new[] { "" }.Concat(kept[find.Area].Where(scene => scene != null)).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    var file = Path.Combine(folder, find.Area + part.ToLower() + ".json");
                    if (!File.Exists(file)) continue;
                    var text = File.ReadAllText(file);
                    foreach (var suit in BardingSuits.All) if (text.IndexOf(BardingBlueprintIds.Guid(suit.Key), StringComparison.Ordinal) >= 0) yield return find.Place + " [" + find.Area + "] remembers " + suit.Name;
                }
        }

        private static bool IsBarding(string guid) => guid != null && BardingBlueprintIds.Names(guid);

        private static FieldInfo Memory()
        {
            var field = typeof(LootComponent.LootPersistentData).GetField("m_KnownItems", BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null && field.FieldType == typeof(Dictionary<BlueprintItem, int>) ? field : null;
        }
    }
}
