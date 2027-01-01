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
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.View.MapObjects;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // The named suits as rows of the game's own fixed loot. The game alone fills its containers from there; the mod opens and refills none.
    // A container remembers by blueprint what it got from its list, for good, and that would bind a campaign to this mod that only passed by. So that memory does not outlast the visit:
    // a suit that nobody touched is out of its container again when the party leaves, as if the place had not been seen, and comes with the next visit; of one that was taken only a note stays, which
    // names nothing of this mod. With the note no list has the suit any more, also when the story throws the place away and the game makes it anew.
    internal sealed class BardingSites : IResourcePreloadHandler, IAreaLoadingStagesHandler, ISceneHandler, IItemsCollectionHandler, IDisposable
    {
        private static readonly FieldInfo Known = Memory();
        private static readonly PropertyInfo Stash = typeof(Kingmaker.EntitySystem.Persistence.SaveManager).Assembly.GetType("Kingmaker.EntitySystem.Persistence.AreaDataStash")?.GetProperty("Folder", BindingFlags.Static | BindingFlags.Public);
        private readonly HashSet<string> reported = new HashSet<string>(StringComparer.Ordinal);
        private readonly IModLogger logger;

        private readonly IDisposable events;
        private BardingGraph graph;
        private IDictionary<string, BlueprintScriptableObject> library;
        private bool on = true;

        internal BardingSites(IModLogger logger) { this.logger = logger; events = EventBus.Subscribe(this); }
        public void Dispose() => events?.Dispose();

        // The state of the place is there, and none of its containers has been compared with the lists yet.
        public void OnPreloadResources() { if (BardingOffer.Open && graph != null && Game.Instance?.State?.LoadedAreaState?.Blueprint != null) Publish(graph, library, on); }

        public void OnAreaScenesLoaded() { }

        // A container of an older save may still name a suit that was taken long ago.
        public void OnAreaLoadingComplete() => Look(null);

        public void HandleItemsAdded(ItemsCollection collection, ItemEntity item, int count) { }

        // Also while the mod is switched off: what is taken is taken.
        public void HandleItemsRemoved(ItemsCollection collection, ItemEntity item, int count)
        {
            if (collection != null && item?.Blueprint != null && BardingFinds.All.Any(find => BardingBlueprintIds.Guid(find.Suit) == item.Blueprint.AssetGuid)) Look(collection);
        }

        private void Look(ItemsCollection only)
        {
            var noted = false;
            foreach (var find in Here())
                try
                {
                    var kept = Kept(find); if (kept == null || only != null && !ReferenceEquals(kept.Loot, only) || Lying(kept, find) != null) continue;
                    if (Had(kept, find)) { Remember(Game.Instance.Player, Game.Instance.State.LoadedAreaState.Blueprint, find); noted = true; }
                    Forget(kept, find);
                }
                catch (Exception exception) { logger?.Error("That a place had its named suit could not be noted: " + exception.GetBaseException().Message); }
            // At once, not with the next place: the game can take a part of this one away and bring it back within the same visit, and compares its containers with their lists again.
            if (noted && graph != null && library != null && BardingOffer.Open) Publish(graph, library, on);
        }

        private static BardingFind[] Here() { var area = Game.Instance?.State?.LoadedAreaState?.Blueprint?.AssetGuid; return area == null ? new BardingFind[0] : BardingFinds.All.Where(find => find.Area == area).ToArray(); }

        // The suit as the game itself put it there, and nobody has touched it since: with the container's memory of it, and without the note. (Whoever takes it takes that memory along, so one that was put back is the player's.)
        // A review build wrote the note as soon as it laid a suit there and kept the memory for good, so of a suit with both nobody can tell whether the player had it and put it back: it counts as the player's.
        // The first one wrote no note at all. But the game writes on a thing when it came into the party's bags, for good, and on one that never was there nothing.
        // What lies at a former place was laid there by such a build, and stays that campaign's own.
        private static ItemEntity Lying(LootComponent.LootPersistentData kept, BardingFind find) =>
            find.Former || Known == null || kept?.Loot == null || Noted(Game.Instance?.Player, find) || !(Known.GetValue(kept) is Dictionary<BlueprintItem, int> known) || !known.Any(row => row.Value > 0 && row.Key != null && row.Key.AssetGuid == BardingBlueprintIds.Guid(find.Suit)) ? null
                : kept.Loot.Items.FirstOrDefault(item => item?.Blueprint != null && item.Time == TimeSpan.Zero && item.Blueprint.AssetGuid == BardingBlueprintIds.Guid(find.Suit));

        private static KeyValuePair<BlueprintItem, int>[] Forget(LootComponent.LootPersistentData kept, BardingFind find)
        {
            if (!(Known?.GetValue(kept) is Dictionary<BlueprintItem, int> known)) return new KeyValuePair<BlueprintItem, int>[0];
            var rows = known.Where(row => row.Key != null && row.Key.AssetGuid == BardingBlueprintIds.Guid(find.Suit)).ToArray(); foreach (var row in rows) known.Remove(row.Key); return rows;
        }

        // ---- a suit nobody touched
        private Action back, gone;
        private AreaPersistentState left;

        // Before the game writes the place away. It says the same when it only makes the mechanics of a place anew: then the place stays, and the suit is put back.
        public void OnAreaBeginUnloading()
        {
            OnAreaLoadingComplete(); Back(false);
            try { left = Game.Instance?.State?.LoadedAreaState; back = TakeOut(out gone); }
            catch (Exception exception) { logger?.Error("A place goes on naming its suit: " + exception.GetBaseException().Message); }
        }

        public void OnAreaDidLoad() => Back(left != null && ReferenceEquals(left, Game.Instance?.State?.LoadedAreaState));

        private void Back(bool same)
        {
            var now = same ? back : gone; back = gone = null; left = null;
            try { now?.Invoke(); } catch (Exception exception) { logger?.Error("A named suit that was not touched: " + exception.GetBaseException().Message); }
        }

        // Without a word to anybody: nothing was taken. Given back is how it all comes back, each to its own place.
        internal static Action TakeOut(out Action dispose)
        {
            var undo = new List<Action>(); var items = new List<ItemEntity>();
            try
            {
                foreach (var find in Here())
                {
                    var kept = Kept(find); var item = Lying(kept, find); if (item == null) continue;
                    var place = kept.Loot.Items.IndexOf(item); var known = (Dictionary<BlueprintItem, int>)Known.GetValue(kept); var rows = known.Where(row => row.Key != null && row.Key.AssetGuid == BardingBlueprintIds.Guid(find.Suit)).ToArray();
                    undo.Add(() =>
                    {
                        if (!kept.Loot.Items.Contains(item)) kept.Loot.Items.Insert(Math.Min(place, kept.Loot.Items.Count), item);
                        foreach (var row in rows) known[row.Key] = row.Value;
                    });
                    Forget(kept, find); kept.Loot.Items.RemoveAt(place); items.Add(item);
                }
            }
            // Of two places one may be done already: whoever asked has nothing in hand yet to undo it with.
            catch { foreach (var one in undo) one(); throw; }
            dispose = () => { foreach (var item in items) item.Dispose(); };
            return () => { foreach (var one in undo) one(); };
        }

        // The note stands with the player's own list of places visited (Player.VisitedAreasData), which the game saves with the campaign and never shortens. It reads of it only whether a place is there.
        // It names the container, which is the game's, and nothing of this mod: it is there without the mod too, and does not make the campaign need it.
        private static string Note(BardingFind find) => "had its find: " + find.Container;

        internal static bool Noted(Player player, BardingFind find) => player?.VisitedAreasData != null && player.VisitedAreasData.Any(place => place.Key != null && place.Key.AssetGuid == find.Area && place.Value != null && place.Value.Contains(Note(find)));

        // Of a suit that had two places in its time, a note from either counts for both, and so does a former container right here that still remembers it.
        private static bool Given(Player player, BardingFind find, bool elsewhere) => BardingFinds.All.Any(place => place.Suit == find.Suit && (!elsewhere || place.Container != find.Container) && (Noted(player, place) || !elsewhere && place.Former && Kept(place) is LootComponent.LootPersistentData kept && Had(kept, place)));

        // The first review build wrote no note, and what a place remembers is gone once the story is done with that place. So before a suit is laid anywhere new, or left lying where nobody has touched it, the campaign is asked
        // for one it has already: at a former place right here, in the bags, the chest, on anybody, with a merchant, and in what the game kept of every other place. If there is one, the former place gets its note now, or this one
        // if there was no other. Looked up once for each place the party comes to; what nobody can read counts as yes, for this time. (A suit that was had from that build and is nowhere any more leaves no trace to ask for.)
        private AreaPersistentState asked; private bool twin, unsure;
        private bool Ask(BardingFind find, LootComponent.LootPersistentData kept, bool had, IDictionary<string, BlueprintScriptableObject> byId)
        {
            // Of a place the party is not in nothing is asked, and the answer for this one stays what it was.
            var game = Game.Instance; var player = game?.Player; var here = game?.State?.LoadedAreaState; if (player?.VisitedAreasData == null || here?.Blueprint?.AssetGuid != find.Area) return false;
            if (ReferenceEquals(here, asked)) return twin || unsure && !had;
            twin = unsure = false;
            try
            {
                var guid = BardingBlueprintIds.Guid(find.Suit); var former = BardingFinds.All.FirstOrDefault(place => place.Former && place.Suit == find.Suit);
                twin = former != null && Had(Kept(former), former) || Owned(game, guid, kept) || Filed(here.Blueprint.AssetGuid, guid);
                // With one that lies here untouched the note would say that the party had this very one; it goes, and the next visit asks again.
                var from = former ?? find; if (twin && (former != null || !had) && byId.TryGetValue(from.Area, out var held) && held is BlueprintArea area) Remember(player, area, from);
            }
            catch (Exception exception) { twin = false; unsure = true; logger?.Error("Whether the campaign has " + find.Suit + " already could not be read; none is laid in " + find.Place + " for now: " + exception.GetBaseException().Message); }
            asked = here; return twin || unsure && !had;
        }

        // Anywhere in what is loaded, but for the container that is asked about: in the bags, the chest and a trade, with everybody, in every merchant's goods, on the ground. One that Craft Magic Items made of it is the same suit.
        private static bool Owned(Game game, string guid, LootComponent.LootPersistentData but)
        {
            var player = game.Player; var things = Things(game).ToArray(); var units = things.OfType<Kingmaker.EntitySystem.Entities.UnitEntityData>().ToArray();
            return new[] { player.Inventory, player.SharedStash, player.UISettings?.ItemsForBuy, player.UISettings?.ItemsForSell }.Concat(units.Select(unit => unit.Descriptor?.Inventory)).Concat(units.Select(Wares))
                .Concat(things.OfType<Kingmaker.EntitySystem.Entities.MapObjectEntityData>().Select(thing => thing.GetComponentData<LootComponent.LootPersistentData>()).Where(data => !ReferenceEquals(data, but)).Select(data => data?.Loot))
                .Where(items => items != null).Distinct().Any(items => items.Items.Any(item => BardingBlueprintIds.Is(item?.Blueprint?.AssetGuid, guid))) || BardingMerchantMemory.Has(player.SharedVendorTables, guid);
        }

        // The goods of a merchant who shares them with nobody (Bokken and others), as the game saves them with him; without making any.
        private static readonly FieldInfo Own = typeof(Kingmaker.UnitLogic.Parts.UnitPartVendor).GetField("m_OwnInventory", BindingFlags.Instance | BindingFlags.NonPublic);
        internal static ItemsCollection Wares(Kingmaker.EntitySystem.Entities.UnitEntityData unit)
        {
            var vendor = unit?.Descriptor?.Get<Kingmaker.UnitLogic.Parts.UnitPartVendor>(); if (vendor == null) return null;
            if (Own == null || Own.FieldType != typeof(ItemsCollection)) throw new MissingFieldException(vendor.GetType().FullName, "m_OwnInventory"); return (ItemsCollection)Own.GetValue(vendor);
        }

        // What the game kept of every place but this one, which is loaded.
        private static bool Filed(string here, string guid)
        {
            var folder = Stash?.GetValue(null, null) as string; if (folder == null) throw new InvalidOperationException("the places the party left could not be read");
            return Directory.Exists(folder) && Directory.GetFiles(folder, "*.json").Where(file => { var name = Path.GetFileName(file); return name.Length >= 37 && !name.StartsWith(here, StringComparison.OrdinalIgnoreCase) && name.Take(32).All(Uri.IsHexDigit); })
                .Any(file => Identified(File.ReadAllText(file), guid));
        }

        // As an identity stands in those files: at the beginning of a text of its own, and nothing after it but what Craft Magic Items adds. In the middle of a longer one it is only a name that somebody gave.
        private static bool Identified(string text, string guid)
        {
            for (var at = text.IndexOf('"' + guid, StringComparison.Ordinal); at >= 0; at = text.IndexOf('"' + guid, at + 1, StringComparison.Ordinal))
                if (at + guid.Length + 1 < text.Length && (text[at + guid.Length + 1] == '"' || text[at + guid.Length + 1] == '#')) return true;
            return false;
        }

        private static void Remember(Player player, BlueprintArea area, BardingFind find)
        {
            if (!player.VisitedAreasData.TryGetValue(area, out var place) || place == null) player.VisitedAreasData[area] = place = new List<string>();
            if (!place.Contains(Note(find))) place.Add(Note(find));
        }

        // Whether this container, as the game kept it from the last visit, got its own suit out of its list: the game would take that out again without the row, and put a new one in with the next.
        // What else lies in it does not count, whoever laid it there. (The window at the edge of a place puts a thing from the bags into a container.) A memory nobody can read counts as yes.
        internal static bool Had(LootComponent.LootPersistentData kept, BardingFind find) =>
            kept != null && (Known == null || Known.GetValue(kept) is Dictionary<BlueprintItem, int> known && known.Any(row => row.Value > 0 && row.Key != null && row.Key.AssetGuid == BardingBlueprintIds.Guid(find.Suit)));

        private static LootComponent.LootPersistentData Kept(BardingFind find)
        {
            var state = Game.Instance?.State?.LoadedAreaState;
            return state?.Blueprint?.AssetGuid != find.Area ? null : state.GetAllSceneStates().SelectMany(scene => scene.AllEntityData).OfType<Kingmaker.EntitySystem.Entities.MapObjectEntityData>().FirstOrDefault(thing => thing.UniqueId == find.Container)?.GetComponentData<LootComponent.LootPersistentData>();
        }

        internal int Rows { get; private set; }

        // Again and again is the same as once. A list that is not the expected one stays as it is, and the other two get theirs. A container that
        // remembers its suit keeps the row: without it the game would take the suit back and later put a new one there. Any other gets the row only if the mod is switched on, so that playing on
        // without it does not make a campaign need it, and only if the campaign has not had this find before, here or at a former place. A former place gets none, and keeps one only if the campaign has no other. The game reads a list only when it makes the place, so this is decided anew before each.
        internal void Publish(BardingGraph graph, IDictionary<string, BlueprintScriptableObject> byId, bool on = true)
        {
            this.graph = graph; library = byId; this.on = on;
            var rows = 0;
            foreach (var find in BardingFinds.All)
            {
                try
                {
                    var suit = graph.Suit(find.Suit); var guid = BardingBlueprintIds.Guid(find.Suit);
                    if (!byId.TryGetValue(find.Loot, out var held) || !(held is BlueprintLoot loot) || loot.name != find.LootName || loot.Area?.AssetGuid != find.Area || loot.Items == null)
                        throw new InvalidOperationException("the loot " + find.Loot + " is missing or another one");
                    var kept = Kept(find); var had = Had(kept, find); var open = !find.Former && (!had || Lying(kept, find) != null) && !BardingFinds.All.Any(place => place.Suit == find.Suit && Noted(Game.Instance?.Player, place)); var other = open && Ask(find, kept, had, byId);
                    // A piece the party had in hand and put back stays, whatever the lists say.
                    var returned = had && kept.Loot != null && kept.Loot.Items.Any(item => item?.Blueprint != null && item.Time != TimeSpan.Zero && item.Blueprint.AssetGuid == guid);
                    // One that is not offered now (the later part of the catalog, if it could not be made) comes to no new place, and its row of before goes.
                    if (suit == null || !(had ? returned || !other && !Given(Game.Instance?.Player, find, true) : on && !other && graph.Items.ContainsKey(find.Suit) && !find.Former && !Given(Game.Instance?.Player, find, false)))
                    {
                        if (loot.Items.Any(entry => IsSuit(entry, guid))) loot.Items = loot.Items.Where(entry => !IsSuit(entry, guid)).ToArray();
                        continue;
                    }
                    if (loot.Items.Count(entry => IsSuit(entry, guid)) != 1 || !loot.Items.Any(entry => ReferenceEquals(entry?.Item, suit) && entry.Count == 1))
                        loot.Items = loot.Items.Where(entry => !IsSuit(entry, guid)).Concat(new[] { new LootEntry { Item = suit, Count = 1 } }).ToArray();
                    if (!find.Former) rows++;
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
        private static bool IsSuit(LootEntry entry, string guid) => entry?.Item != null && entry.Item.AssetGuid == guid;

        // ---- the check before the mod is removed
        // A container names a suit that the player laid into it, and, in a save of an older version, one it ever had until the party comes there again. First the place the party is in, then those it left: the game keeps them as files,
        // and leaves the files of a place the story has done with where they are, without ever saving them again. So only the places it still keeps count. What cannot be read counts as a
        // reference. The scan of the written save, which sees every other place as well, stays the last word.
        internal static IEnumerable<string> References(Game game)
        {
            // Also what is not seen any more: the game hides a thing of the surroundings that was emptied, and the window at the edge of a place can still lay something into it. It is saved with the rest.
            foreach (var thing in Things(game).OfType<Kingmaker.EntitySystem.Entities.MapObjectEntityData>())
                if (thing.GetComponentData<LootComponent.LootPersistentData>() is LootComponent.LootPersistentData data)
                    foreach (var name in Names(data, Here().Where(find => find.Container == thing.UniqueId).Select(find => Lying(data, find)).FirstOrDefault(item => item != null))) yield return "a container here [" + thing.UniqueId + "] " + name;
            var kept = game.State.SavedAreaStates.Where(state => state != null && state != game.State.LoadedAreaState && state.Blueprint != null)
                .GroupBy(state => state.Blueprint.AssetGuid).ToDictionary(states => states.Key, states => states.First().GetAdditionalSceneStates().Select(scene => scene.SceneName).ToArray());
            var folder = Stash?.GetValue(null, null) as string;
            foreach (var reference in Left(folder, kept)) yield return reference;
            // And of the place the party is in, the parts that are not there now: the game writes only what it has loaded, and takes the file of any other part along as it is.
            var here = game.State.LoadedAreaState; if (here?.Blueprint == null || folder == null || !Directory.Exists(folder)) yield break;
            foreach (var reference in Files(folder, here.Blueprint.AssetGuid, here.GetAdditionalSceneStates().Where(scene => !scene.IsSceneLoadedThreadSafe).Select(scene => scene.SceneName))) yield return reference;
        }

        // Everything that is saved with the place the party is in and with the party itself, seen or not.
        internal static IEnumerable<Kingmaker.EntitySystem.EntityDataBase> Things(Game game) =>
            (game.State.LoadedAreaState?.GetAllSceneStates() ?? Enumerable.Empty<SceneEntitiesState>()).Concat(new[] { game.Player.CrossSceneState }).Where(scene => scene?.AllEntityData != null).SelectMany(scene => scene.AllEntityData)
                .Concat(game.State.MapObjects).Where(thing => thing != null).Distinct();

        // One that nobody touched belongs to nobody: that very piece and the memory of it are left out of the cleanup save, like what a merchant still offers. Whatever else lies there counts.
        internal static IEnumerable<string> Names(LootComponent.LootPersistentData data, ItemEntity untouched = null)
        {
            foreach (var item in data.Loot ?? Enumerable.Empty<Kingmaker.Items.ItemEntity>()) if (!(untouched != null && ReferenceEquals(item, untouched)) && IsBarding(item?.Blueprint?.AssetGuid)) yield return "holds " + item.Name;
            if (Known == null) { yield return "could not be read"; yield break; }
            foreach (var known in (Known.GetValue(data) as Dictionary<BlueprintItem, int>)?.Keys.ToArray() ?? new BlueprintItem[0]) if (IsBarding(known?.AssetGuid) && !(untouched != null && known.AssetGuid == untouched.Blueprint.AssetGuid)) yield return "remembers " + known.Name;
        }

        // Every place the game still keeps, with a find or without: the window at the edge of a place lets the player leave a suit anywhere. Of each the parts beside its main one. The names of the files are the game's (AreaDataStash.FileName).
        internal static IEnumerable<string> Left(string folder, IDictionary<string, string[]> kept)
        {
            if (folder == null) { yield return "the places the party left [places] could not be read"; yield break; }
            if (!Directory.Exists(folder)) yield break;
            foreach (var area in kept) foreach (var reference in Files(folder, area.Key, new[] { "" }.Concat(area.Value))) yield return reference;
        }

        private static IEnumerable<string> Files(string folder, string area, IEnumerable<string> parts)
        {
            var names = BardingSuits.All.ToDictionary(suit => BardingBlueprintIds.Guid(suit.Key), suit => suit.Name, StringComparer.Ordinal);
            foreach (var part in parts.Where(scene => scene != null).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var file = Path.Combine(folder, area + part.ToLower() + ".json");
                if (!File.Exists(file)) continue;
                foreach (var guid in Identities(File.ReadAllText(file)).Where(names.ContainsKey).Distinct().ToArray())
                    yield return (BardingFinds.All.FirstOrDefault(find => find.Area == area)?.Place ?? "a place the party left") + " [" + area + "] remembers " + names[guid];
            }
        }

        // Every run of exactly thirty-two hexadecimal signs. None can lie between two looks that are thirty-two signs apart, so a long file is read quickly.
        private static IEnumerable<string> Identities(string text)
        {
            const int length = 32;
            for (var look = length - 1; look < text.Length; look += length)
            {
                if (!IsHex(text[look])) continue;
                int first = look, last = look; while (first > 0 && IsHex(text[first - 1])) first--; while (last + 1 < text.Length && IsHex(text[last + 1])) last++;
                if (last - first + 1 == length) yield return text.Substring(first, length);
                look = Math.Max(look, last);
            }
        }
        private static bool IsHex(char sign) => sign >= '0' && sign <= '9' || sign >= 'a' && sign <= 'f';

        private static bool IsBarding(string guid) => guid != null && BardingBlueprintIds.Names(guid);

        private static FieldInfo Memory()
        {
            var field = typeof(LootComponent.LootPersistentData).GetField("m_KnownItems", BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null && field.FieldType == typeof(Dictionary<BlueprintItem, int>) ? field : null;
        }
    }
}
