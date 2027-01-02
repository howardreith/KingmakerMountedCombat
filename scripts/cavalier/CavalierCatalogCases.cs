using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Localization;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.Common;
using Kingmaker.UI.ServiceWindow.CharacterScreen;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// The cases of CavalierCatalogProbe.cs around the level records: the public offer, the level-up screen, the character sheet, saves and
// the removal check.
public static partial class CavalierChassisProbe
{
    // ---- The public offer itself, in the list the game reads (C08A-2). Offer waits between attempts; the probe does not.
    public static bool CatalogFinished(ref string __result) { __result = null; return false; }
    static void CatalogOffer(object service) { SetMember(service, "nextOfferUtc", default(DateTime)); InvokeOn(service, "Offer"); }
    static int Logged(int from, string word) { return logged.Skip(from).Count(line => line.Contains(word)); }
    static BlueprintProgression OrderOf(object graph, string order) { return (BlueprintProgression)((IDictionary)Get(graph, "Orders"))[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), order)]; }
    static void Fault(object service, BlueprintCharacterClass[] original, string name, string word, Action breaks, Action mends)
    {
        int from = logged.Count; breaks(); CatalogOffer(service); CatalogOffer(service);
        bool clean = ReferenceEquals(catalogRoot.Progression.CharacterClasses, original) && !(bool)Get(service, "PrivatelyPublished") && Logged(from, "not offered") == 1 && Logged(from, word) == 1; mends();
        Check(clean, "C08A-2 " + name + " refuses the offer: the game's list is the same array, and one log line names the cause");
    }
    // The place among named classes: by name among the base classes, before every prestige class, whatever the game's list holds then.
    static void CatalogPlaces(object service, BlueprintCharacterClass c, ProgressionRoot root)
    {
        FieldInfo packField = typeof(LocalizationManager).GetField("CurrentPack", F); object heldPack = packField.GetValue(null); var held = root.CharacterClasses;
        Func<string, bool, BlueprintCharacterClass> named = (name, prestige) => { var item = New<BlueprintCharacterClass>(name + "Class"); item.PrestigeClass = prestige; item.ComponentsArray = new BlueprintComponent[0]; item.LocalizedName = (LocalizedString)Invoke(K("KingmakerMountedCombat.Integration.CavalierClassService"), "NewText", name); return item; };
        Func<string> listed = () => string.Join(" ", root.CharacterClasses.Select(item => item.Name).ToArray());
        try
        {
            var pack = new LocalizationPack(); foreach (string name in new[] { "Alchemist", "Bard", "Brawler", "Cleric", "Wizard", "Arcane", "Duelist" }) pack.Strings.Add(name, name);
            pack.Strings.Add("KMC.Cavalier.Name", "Cavalier"); packField.SetValue(null, pack);
            BlueprintCharacterClass alchemist = named("Alchemist", false), bard = named("Bard", false), brawler = named("Brawler", false), cleric = named("Cleric", false), wizard = named("Wizard", false), arcane = named("Arcane", true), duelist = named("Duelist", true);
            Func<BlueprintCharacterClass[], string, bool> stands = (classes, expected) =>
            {
                root.CharacterClasses = classes; CatalogOffer(service); string seen = listed(); bool back = Withdraw(service) == null && root.CharacterClasses.SequenceEqual(classes);
                if (seen != expected || !back) Console.WriteLine("LOG listed " + seen + "; restored " + back); return seen == expected && back;
            };
            Check(stands(new[] { alchemist, bard, cleric, wizard, duelist, arcane }, "Alchemist Bard Cavalier Cleric Wizard Duelist Arcane") && stands(new[] { alchemist, bard, brawler, cleric, wizard, arcane, duelist }, "Alchemist Bard Brawler Cavalier Cleric Wizard Arcane Duelist"),
                "B1 the class stands by name among the base classes, with the game's classes alone and with another mod's among them, and the prestige classes keep their order after it");
            Check(stands(new[] { alchemist, bard, arcane }, "Alchemist Bard Cavalier Arcane") && stands(new[] { cleric, wizard }, "Cavalier Cleric Wizard") && stands(new[] { arcane }, "Cavalier Arcane"),
                "B1 the last base class by name stands before the first prestige class, and the first one at the top");
            root.CharacterClasses = new[] { alchemist, cleric, arcane }; CatalogOffer(service); root.CharacterClasses = new[] { alchemist, bard, c, cleric, duelist, arcane }; InvokeOn(service, "Offer"); bool kept = listed() == "Alchemist Bard Cavalier Cleric Duelist Arcane";
            string said = Withdraw(service);
            Check(kept && said != null && said.Contains("only the Cavalier entry") && listed() == "Alchemist Bard Cleric Duelist Arcane", "B1 a list another mod changed after the offer stays as it made it; the withdrawal takes out only the Cavalier: " + said);
        }
        finally { packField.SetValue(null, heldPack); root.CharacterClasses = held; }
    }
    // ---- The favored class (B2): the lists another mod adds, as it makes them, with an entry of its own for each base class.
    public static bool FavoredName(BlueprintUnitFact __instance, ref string __result) { __result = Shown(__instance); return false; }
    // As the mod's own rule plays: half a skill rank, then the whole one that follows it, in turn.
    public sealed class FavoredSkillRule : Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite
    {
        public BlueprintFeature Half, Whole; public bool Follows;
        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state) { return unit.Progression.Features.GetRank(Half) > unit.Progression.Features.GetRank(Whole) == Follows; }
        public override string GetUIText() { return "a half rank first"; }
    }
    static BlueprintFeatureSelection[] FavoredMod(Natives f)
    {
        Func<string, string, int, BlueprintFeature> reward = (name, guid, ranks) => { var item = New<BlueprintFeature>(name); item.Ranks = ranks; item.Groups = new FeatureGroup[0]; item.ComponentsArray = new BlueprintComponent[0]; f.Add(guid, item); return item; };
        var rewards = new[] { reward("Racial Speed", new string('8', 31) + "1", 20), reward("Bonus Hit Point", "c16eded5cc1948faab43177135fc7845", 20), reward("Bonus Skill Rank (Partial)", "e2aa9c64c4a20ac03e39e52e2c4897d3", 10), reward("Bonus Skill Rank", "c89e40e58ef24c59af77c50eff6dbc1b", 10) };
        foreach (bool follows in new[] { false, true }) { var rule = New<FavoredSkillRule>("$FavoredSkillRule"); rule.Half = rewards[2]; rule.Whole = rewards[3]; rule.Follows = follows; rewards[follows ? 3 : 2].ComponentsArray = new BlueprintComponent[] { rule }; }
        int made = 0;
        Func<string, BlueprintCharacterClass, BlueprintFeature> entry = (name, taken) =>
        {
            var bonus = New<BlueprintFeatureSelection>("Favored Class - " + name); bonus.Groups = new[] { FeatureGroup.AasimarHeritage }; bonus.Group = FeatureGroup.AasimarHeritage; bonus.Ranks = 1; bonus.ComponentsArray = new BlueprintComponent[0];
            bonus.HideInUI = bonus.HideInCharacterSheetAndLevelUp = true; bonus.AllFeatures = rewards; bonus.Features = new BlueprintFeature[0];
            var own = New<BlueprintProgression>("Favored Class - " + name); own.Groups = new FeatureGroup[0]; own.Ranks = 1; own.ComponentsArray = new BlueprintComponent[0]; own.Classes = new[] { taken }; own.Archetypes = new BlueprintArchetype[0]; own.UIGroups = new UIGroup[0]; own.UIDeterminatorsGroup = new BlueprintFeatureBase[0];
            own.LevelEntries = Enumerable.Range(1, 20).Select(level => new LevelEntry { Level = level, Features = new List<BlueprintFeatureBase> { bonus } }).ToArray();
            f.Add(name == "Fighter" ? "28822bba616fa53cf8859f5f2969e11c" : new string('8', 30) + (10 + made), own); f.Add(new string('8', 30) + (20 + made++), bonus); return own;
        };
        var entries = new[] { entry("Bard", New<BlueprintCharacterClass>("BardClass")), entry("Fighter", f.Fighter), entry("Wizard", f.Wizard) };
        return new[] { "FavoredClassSelection", "Multitalented", "SomebodyElsesList" }.Select((name, index) =>
        {
            var list = New<BlueprintFeatureSelection>(name); list.Ranks = 1; list.Groups = new FeatureGroup[0]; list.ComponentsArray = new BlueprintComponent[0]; list.Features = new BlueprintFeature[0];
            list.AllFeatures = index < 2 ? entries.ToArray() : new[] { entries[0], entries[2] }; f.Add(new string('8', 30) + (30 + index), list); return list;
        }).ToArray();
    }
    static string FavoredShort(BlueprintFeature item) { return Shown(item).Replace("Favored Class - ", "").Replace("Bonus ", ""); }
    // Levels of one class, with these lists opened at the first. Of them and of the entry's rewards the wishes are taken in turn; every other
    // choice is the first there is. Each wish is told with what could be taken in its place.
    static string FavoredLevels(UnitDescriptor unit, BlueprintCharacterClass taken, int from, int to, BlueprintProgression own, BlueprintFeatureSelection[] given, params string[] wishes)
    {
        var bonus = own.LevelEntries[0].Features[0]; var told = new List<string>(); int next = 0;
        for (int level = from; level <= to; level++)
        {
            var controller = CatalogLevel(unit, LevelUpState.CharBuildMode.LevelUp); if (!controller.SelectClass(taken, false)) throw new InvalidOperationException("refused"); controller.ApplyClassMechanics();
            if (level == 1) Kingmaker.UnitLogic.Class.LevelUp.Actions.LevelUpHelper.AddFeatures(controller.State, unit, given.Cast<BlueprintFeatureBase>().ToArray(), own, 1);
            while (true)
            {
                var open = controller.State.Selections.FirstOrDefault(s => !s.Selected && s.CanSelectAnything(controller.State, unit)); if (open == null) break;
                var can = open.Selection.Items.Where(i => open.Selection.CanSelect(unit, controller.State, open, i)).ToArray(); var item = can[0];
                if (ReferenceEquals(open.Selection, bonus) || given.Any(list => ReferenceEquals(list, open.Selection)))
                {
                    string wish = next < wishes.Length ? wishes[next++] : "nothing"; told.Add(level + ":" + wish + " of " + string.Join("/", can.Select(i => FavoredShort(i.Feature)).ToArray()));
                    item = can.FirstOrDefault(i => FavoredShort(i.Feature) == wish); if (item == null) return string.Join("; ", told.ToArray()) + ", which cannot be taken";
                }
                if (!controller.SelectFeature(open, item)) throw new InvalidOperationException("stuck at " + Title(open));
            }
        }
        return string.Join("; ", told.ToArray());
    }
    static void CatalogFavored()
    {
        Natives held = current; var progression = catalogRoot.Progression; object books = typeof(ResourcesLibrary).GetField("s_LibraryObject", F).GetValue(null), byId = Get(books, "BlueprintsByAssetId"), all = Get(books, "m_AllBlueprints"), animal = rootAnimalOverride;
        var naming = new HarmonyLib.Harmony("probe.favored"); naming.Patch(typeof(BlueprintUnitFact).GetMethod("get_Name", F), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("FavoredName", F)));
        Func<Natives, object> world = f =>
        {
            current = f; rootAnimalOverride = f.Animal; catalogRoot.Progression = Blank<ProgressionRoot>(); catalogRoot.Progression.CharacterClasses = new[] { f.Fighter, f.Wizard }; catalogRoot.Progression.AnimalCompanion = f.Animal; catalogRoot.Progression.XPTable = progression.XPTable;
            Put(books, "BlueprintsByAssetId", f.ById); Put(books, "m_AllBlueprints", f.All); return CatalogService(f);
        };
        Func<BlueprintFeatureSelection, string> listed = list => string.Join(" ", list.AllFeatures.Select(item => Shown(item).Replace("Favored Class - ", "")).ToArray());
        try
        {
            Natives f = CatalogNatives(); var lists = FavoredMod(f); var before = lists.Select(list => list.AllFeatures).ToArray(); object service = world(f), graph = Get(service, "Graph");
            var own = graph == null ? null : (BlueprintProgression)Get(graph, "FavoredClass"); var c = graph == null ? null : (BlueprintCharacterClass)Get(graph, "Class");
            if (own == null) { Check(false, "B2 the entry was not made: " + Get(service, "Failure")); return; }
            var bonus = own.LevelEntries[0].Features.Single() as BlueprintFeatureSelection; var donor = (BlueprintFeatureSelection)((BlueprintProgression)f.ById["28822bba616fa53cf8859f5f2969e11c"]).LevelEntries[0].Features[0];
            Check(CatalogGraph(graph).Select(b => b.AssetGuid).OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(Ids(true).OrderBy(x => x, StringComparer.Ordinal)) && lists.Select((list, i) => ReferenceEquals(list.AllFeatures, before[i])).All(x => x),
                "B2 beside the mod with favored classes every active identity is registered for saves, and a class that is not offered adds nothing to its lists");
            Check(own.Classes.Single() == c && own.LevelEntries.Select(e => e.Level).SequenceEqual(Enumerable.Range(1, 20)) && own.LevelEntries.All(e => ReferenceEquals(e.Features.Single(), bonus)) && Shown(own) == "Favored Class - Cavalier" && Shown(bonus) == "Favored Class - Cavalier" &&
                string.Join("+", bonus.AllFeatures.Select(Shown).ToArray()) == "Bonus Hit Point+Bonus Skill Rank (Partial)+Bonus Skill Rank" && bonus.HideInUI && bonus.HideInCharacterSheetAndLevelUp && !own.HideInUI && bonus.Group == donor.Group && donor.AllFeatures.Length == 4,
                "B2 the entry offers the general rewards and no racial one at each of the twenty levels, and looks as the fighter's own");
            CatalogOffer(service);
            Check(catalogRoot.Progression.CharacterClasses.Contains(c) && listed(lists[0]) == "Bard Cavalier Fighter Wizard" && listed(lists[1]) == "Bard Cavalier Fighter Wizard" && ReferenceEquals(lists[2].AllFeatures, before[2]), "B2 with the class offered, every list that offers the fighter offers the Cavalier in its place by name; no other list does");
            // The mod's own choice at the first level, then two levels: one reward of the player's choice at each.
            const string half = "Hit Point/Skill Rank (Partial)", whole = "Hit Point/Skill Rank", classes = "Bard/Cavalier/Fighter/Wizard"; Func<UnitDescriptor, BlueprintFeature, int> rank = (who, reward) => who.Progression.Features.GetRank(reward);
            var unit = CatalogUnit(f.Human, "favored"); string told = FavoredLevels(unit, c, 1, 3, own, new[] { lists[0] }, "Cavalier", "Hit Point", "Hit Point", "Hit Point");
            Check(told == "1:Cavalier of " + classes + "; 1:Hit Point of " + half + "; 2:Hit Point of " + half + "; 3:Hit Point of " + half && rank(unit, bonus.AllFeatures[0]) == 3, "B2 a favored Cavalier takes one general reward at each Cavalier level: " + told);
            var skilled = CatalogUnit(f.Human, "favored-skill"); told = FavoredLevels(skilled, c, 1, 4, own, new[] { lists[0] }, "Cavalier", "Skill Rank (Partial)", "Skill Rank", "Skill Rank (Partial)", "Skill Rank");
            Check(told == "1:Cavalier of " + classes + "; 1:Skill Rank (Partial) of " + half + "; 2:Skill Rank of " + whole + "; 3:Skill Rank (Partial) of " + half + "; 4:Skill Rank of " + whole && rank(skilled, bonus.AllFeatures[1]) == 2 && rank(skilled, bonus.AllFeatures[2]) == 2,
                "B2 a favored Cavalier takes half a skill rank and then the whole one, twice in four levels: " + told);
            // The half-elf's second list: the Cavalier as the second favored class, or as the first and then no longer in the second.
            var second = CatalogUnit(f.Human, "favored-second"); told = FavoredLevels(second, c, 1, 2, own, new[] { lists[0], lists[1] }, "Fighter", "Cavalier", "Hit Point", "Hit Point");
            Check(told == "1:Fighter of " + classes + "; 1:Cavalier of " + classes.Replace("Fighter/", "") + "; 1:Hit Point of " + half + "; 2:Hit Point of " + half && rank(second, bonus.AllFeatures[0]) == 2, "B2 a half-elf takes the Cavalier from the second list and has his reward at each Cavalier level: " + told);
            var first = CatalogUnit(f.Human, "favored-first"); told = FavoredLevels(first, c, 1, 2, own, new[] { lists[0], lists[1] }, "Cavalier", "Wizard", "Hit Point", "Hit Point");
            Check(told == "1:Cavalier of " + classes + "; 1:Wizard of " + classes.Replace("Cavalier/", "") + "; 1:Hit Point of " + half + "; 2:Hit Point of " + half && rank(first, bonus.AllFeatures[0]) == 2, "B2 a half-elf who took the Cavalier first is not offered him twice, and has one reward a level: " + told);
            // An offer that ends in ordinary play while a level of a favored Cavalier is open: the entry stays until the level is closed.
            object heldUi = Kingmaker.Game.Instance.UI; var ui = Blank<Kingmaker.UI.UIAccess>(); var window = New<Kingmaker.UI.LevelUp.CharacterBuildController>("Window"); ui.CharacterBuildController = window;
            try
            {
                Put(Kingmaker.Game.Instance, "UI", ui); var screen = CatalogLevel(unit, LevelUpState.CharBuildMode.LevelUp); Put(screen, "AutoCommit", false); Put(window, "LevelUpController", screen);
                Action rewritten = () => { catalogRoot.Progression.CharacterClasses = new[] { f.Fighter, f.Wizard }; InvokeOn(service, "Offer"); };
                rewritten(); InvokeOn(service, "Update"); bool gone = !catalogRoot.Progression.CharacterClasses.Contains(c), kept = listed(lists[0]) == "Bard Cavalier Fighter Wizard"; Put(window, "LevelUpController", null); InvokeOn(service, "Update");
                Check(gone && kept && listed(lists[0]) == "Bard Fighter Wizard" && listed(lists[1]) == "Bard Fighter Wizard", "B2 an offer that ends while a level of a favored Cavalier is open leaves the entry in the lists until the level is closed");
                CatalogOffer(service); Put(window, "LevelUpController", screen); rewritten(); InvokeOn(service, "Update"); kept = listed(lists[0]) == "Bard Cavalier Fighter Wizard"; Withdraw(service);
                Check(kept && listed(lists[0]) == "Bard Fighter Wizard", "B2 the mod's own withdrawal takes a kept entry out at once"); Put(window, "LevelUpController", null); CatalogOffer(service);
            }
            finally { Put(Kingmaker.Game.Instance, "UI", heldUi); }
            Check(Names(CatalogReferences(unit), own), "B2 the removal check names the favored Cavalier");
            var late = New<BlueprintProgression>("Favored Class - Late"); lists[1].AllFeatures = lists[1].AllFeatures.Concat(new[] { late }).ToArray();
            Check(Withdraw(service) == null && listed(lists[0]) == "Bard Fighter Wizard" && listed(lists[1]) == "Bard Fighter Wizard Late", "B2 the withdrawal takes out only the Cavalier's entry; an entry another mod added meanwhile stays");
            CatalogOffer(service); Check(listed(lists[0]) == "Bard Cavalier Fighter Wizard" && listed(lists[1]) == "Bard Cavalier Fighter Wizard Late", "B2 a second offer lists it again, once"); ((IDisposable)service).Dispose();

            // A mod of another shape, less or more of it: registered for the saves that name it, one warning, listed nowhere, and the class is
            // offered as without it. A favored Cavalier of a save (here from a list that names the entry) levels on with the rewards there are.
            foreach (bool bare in new[] { false, true })
            {
                f = CatalogNatives(); lists = FavoredMod(f); var known = f.ById["28822bba616fa53cf8859f5f2969e11c"]; donor = (BlueprintFeatureSelection)((BlueprintProgression)known).LevelEntries[0].Features[0]; donor.AllFeatures = donor.AllFeatures.Skip(2).ToArray();
                if (bare)
                {
                    var rankReward = f.ById["c89e40e58ef24c59af77c50eff6dbc1b"]; foreach (var item in new[] { known, rankReward }) { f.ById.Remove(item.AssetGuid); f.All.Remove(item); }
                    var other = New<BlueprintFeature>("Favored Class - Fighter"); other.Groups = new FeatureGroup[0]; other.ComponentsArray = new BlueprintComponent[0]; f.Add("28822bba616fa53cf8859f5f2969e11c", other); lists[0].AllFeatures = new[] { other };
                }
                string stock = bare ? "Fighter" : "Bard Fighter Wizard", what = bare ? "of another kind, with a reward gone," : "without the rewards";
                service = world(f); graph = Get(service, "Graph"); CatalogOffer(service); own = graph == null ? null : (BlueprintProgression)Get(graph, "FavoredClass"); if (own == null) { Check(false, "B2 a fighter's entry " + what + " left the Cavalier's unregistered: " + Get(service, "Failure")); continue; }
                c = (BlueprintCharacterClass)Get(graph, "Class");
                Check(CatalogGraph(graph).Select(b => b.AssetGuid).OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(Ids(true).OrderBy(x => x, StringComparer.Ordinal)) && ((IEnumerable<string>)Get(graph, "Warnings")).Count(w => w.Contains("unknown shape")) == 1 && catalogRoot.Progression.CharacterClasses.Contains(c) && listed(lists[0]) == stock,
                    "B2 a fighter's entry " + what + " gives the Cavalier none in the lists, with one warning; both of his blueprints are registered and the class is offered all the same");
                lists[2].AllFeatures = new BlueprintFeature[] { own }; unit = CatalogUnit(f.Human, "favored-saved"); told = FavoredLevels(unit, c, 1, 3, own, new[] { lists[2] }, "Cavalier", "Hit Point", "Skill Rank (Partial)", bare ? "Hit Point" : "Skill Rank");
                Check(told == "1:Cavalier of Cavalier; 1:Hit Point of " + half + "; 2:Skill Rank (Partial) of " + half + "; 3:" + (bare ? "Hit Point of Hit Point" : "Skill Rank of " + whole), "B2 a favored Cavalier of a save beside a fighter's entry " + what + " levels on with the rewards there are: " + told);
                ((IDisposable)service).Dispose();
            }
        }
        finally { naming.UnpatchAll("probe.favored"); current = held; rootAnimalOverride = animal; catalogRoot.Progression = progression; Put(books, "BlueprintsByAssetId", byId); Put(books, "m_AllBlueprints", all); }
    }
    static void CatalogOffers(Natives n, object service, object graph, Harmony12.HarmonyInstance harmony)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); ProgressionRoot root = catalogRoot.Progression; var original = root.CharacterClasses;
        Func<BlueprintCharacterClass[], bool> offered = classes => classes.SequenceEqual(original.Concat(new[] { c }));
        if (unfinished.Length > 0)
        {
            Fault(service, original, "an unfinished order", "no abilities yet for Order of the " + string.Join(", ", unfinished), () => { }, () => { });
            harmony.Patch(K("KingmakerMountedCombat.Integration.CavalierOrderBlueprints").GetMethod("Unfinished", F), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("CatalogFinished", F)), null, null);
            Console.WriteLine("NOTE the remaining offer cases run as if Order of the " + string.Join(", ", unfinished) + " were finished");
        }
        else
        {
            // The last order's module taken out: its abilities are then unfinished.
            var modules = (Array)Get(K("KingmakerMountedCombat.Integration.CavalierOrderBlueprints"), "Modules"); int last = modules.Length - 1; object module = modules.GetValue(last);
            Fault(service, original, "an unfinished order", "no abilities yet for Order of the " + Get(module, "Order"), () => modules.SetValue(modules.GetValue(0), last), () => modules.SetValue(module, last));
        }
        var menu = (BlueprintFeatureSelection)Get(graph, "OrderSelection"); string lion = OrderOf(graph, "Lion").AssetGuid; BlueprintScriptableObject held = n.ById[lion]; int[] table = n.Good.Bonuses;
        Fault(service, original, "a changed graph", "order prerequisites", () => menu.IgnorePrerequisites = true, () => menu.IgnorePrerequisites = false);
        Fault(service, original, "an identity taken by another mod", lion, () => n.ById[lion] = New<BlueprintFeature>("SomebodyElses"), () => n.ById[lion] = held);
        Fault(service, original, "a changed native save table", "save table", () => n.Good.Bonuses = new int[21], () => n.Good.Bonuses = table);
        int from = logged.Count; CatalogOffer(service); var list = root.CharacterClasses; InvokeOn(service, "Offer");
        Check(offered(list) && ReferenceEquals(list, root.CharacterClasses) && original.Length == 2 && Logged(from, "is offered in character creation") == 1, "C08A-1 once the graph validates the class joins the game's class list once, after the others, and stays there");
        // Another mod rewrites the list from its own copy, without the class.
        var foreign = New<BlueprintCharacterClass>("SomebodyElsesClass"); foreign.ComponentsArray = new BlueprintComponent[0]; root.CharacterClasses = original.Concat(new[] { foreign }).ToArray();
        InvokeOn(service, "Offer"); bool waits = !root.CharacterClasses.Contains(c); CatalogOffer(service);
        Check(waits && root.CharacterClasses.SequenceEqual(original.Concat(new[] { foreign, c })), "C08A-2 dropped from the list by another mod, the class returns after the waiting time and the other mod's class stays");
        // A reload replaces the progression root.
        catalogRoot.Progression = Blank<ProgressionRoot>(); catalogRoot.Progression.CharacterClasses = original; catalogRoot.Progression.AnimalCompanion = n.Animal; catalogRoot.Progression.XPTable = root.XPTable; CatalogOffer(service);
        Check(root.CharacterClasses.SequenceEqual(original.Concat(new[] { foreign })) && offered(catalogRoot.Progression.CharacterClasses), "C08A-2 after a reload the class leaves the old list and joins the new one");
        root = catalogRoot.Progression;
        Check(Withdraw(service) == null && root.CharacterClasses.SequenceEqual(original) && !(bool)Get(service, "PrivatelyPublished"), "C08A-2 switching the mod off gives the game its exact list back");
        InvokeOn(service, "Offer"); Check(offered(root.CharacterClasses), "C08A-2 switching it on again offers the class at once");
        Withdraw(service); CatalogPlaces(service, c, root); CatalogOffer(service);
        ((IDisposable)service).Dispose(); Check(root.CharacterClasses.SequenceEqual(original), "C08A-2 an unload gives the list back too");
        object second = CatalogService(n); CatalogOffer(second); Check(ReferenceEquals(Get(second, "Graph"), graph) && offered(root.CharacterClasses), "C08A-2 a new service of the same process adopts the registered class and offers it again");
        current = n; CatalogPatches(second, graph); CatalogRewrites(n, second, graph); second = catalogOffered; CatalogOffer(second); CatalogFighter(n); CatalogSessions(n, second, graph); CatalogRows(n, second, graph); CatalogForeign(n, second, graph); CatalogDisable(n, second, graph); CatalogGroups(n, graph); CatalogBoon(n, graph);
    }

    // ---- Another mod changes a method only the Cavalier patches (CavalierPatchPolicy), through the product's own registration.
    public static RulebookEvent.RollEntry SomebodyElsesDie() { return RulebookEvent.Dice.D20; }
    static IEnumerable<Harmony12.CodeInstruction> SomebodyElsesSave(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if (instruction.operand is MethodInfo && ((MethodInfo)instruction.operand).Name == "get_D20") instruction.operand = typeof(CavalierChassisProbe).GetMethod("SomebodyElsesDie", F);
            yield return instruction;
        }
    }
    // Keeps the attack roll's behavior, but not the one place the charge bonus is added at.
    static IEnumerable<Harmony12.CodeInstruction> SomebodyElsesRoll(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if (instruction.operand is MethodInfo && ((MethodInfo)instruction.operand).Name == "set_AttackBonusRule") yield return new Harmony12.CodeInstruction(System.Reflection.Emit.OpCodes.Nop);
            yield return instruction;
        }
    }
    static readonly List<string> rollHooks = new List<string>();
    static IEnumerable<Harmony12.CodeInstruction> ReadRoll(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        var list = instructions.ToList(); rollHooks.Clear(); rollHooks.AddRange(list.Select(i => i.operand as MethodInfo).Where(m => m != null && m.DeclaringType.Name == "PatchMethods").Select(m => m.Name)); return list;
    }
    static void CatalogPatches(object service, object graph)
    {
        Type policy = K("KingmakerMountedCombat.Integration.CavalierPatchPolicy"), type = K("KingmakerMountedCombat.Integration.MountedPatchController"); object controller = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
        var ours = Harmony12.HarmonyInstance.Create((string)type.GetField("HarmonyId", F).GetRawConstantValue()); var theirs = Harmony12.HarmonyInstance.Create("somebody.else"); Put(controller, "harmony", ours);
        var lines = new List<string>(); Invoke(policy, "Start", (Action<string>)lines.Add, Delegate.CreateDelegate(typeof(Func<MethodBase, string>), controller, type.GetMethod("DescribePatches", F)));
        Func<string> problem = () => (string)Get(policy, "Problem"); Func<string, Harmony12.HarmonyMethod> mine = name => new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(name, F));
        Type[] rule = { typeof(RulebookEventContext) }; MethodInfo save = typeof(RuleSavingThrow).GetMethod("OnTrigger", F), roll = typeof(RuleAttackRoll).GetMethod("OnTrigger", F);
        Action<string, int> patchSave = (register, token) => { if (register == "PatchExact") InvokeOn(controller, register, typeof(RuleSavingThrow), "OnTrigger", token, rule, null, null, "CavalierSaveTranspiler"); else InvokeOn(controller, register, null, typeof(RuleSavingThrow), "OnTrigger", token, rule, null, null, "CavalierSaveTranspiler"); };
        var root = catalogRoot.Progression; var held = root.CharacterClasses; var without = held.Where(x => !ReferenceEquals(x, Get(graph, "Class"))).ToArray();
        try
        {
            patchSave("PatchCavalier", 0x0600731C); Check(problem() == null && lines.Count == 0, "control: the product's saving throw patch fits the game's own method");
            // Later: the other mod's patch makes Harmony build the method again, with a higher priority before ours.
            theirs.Patch(save, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("SomebodyElsesSave", F)) { prioritiy = 800 }); InvokeOn(service, "Update");
            Check(problem().Contains("RuleSavingThrow.OnTrigger") && lines.Count == 1 && lines[0].Contains("RuleSavingThrow.OnTrigger") && lines[0].Contains("KingmakerMountedCombat.Feasibility") && root.CharacterClasses.SequenceEqual(without) && ours.GetPatchInfo(save).Owners.Contains("somebody.else"),
                "C08A-2 a mod that changes a patched method later still gets its patch; ours steps back with one log line, and the offered class is withdrawn");
            int from = logged.Count; CatalogOffer(service); object late = CatalogService(current);
            Check(root.CharacterClasses.SequenceEqual(without) && Logged(from, "RuleSavingThrow.OnTrigger") == 1 && ReferenceEquals(Get(late, "Graph"), graph) && CatalogGraph(graph).All(b => ReferenceEquals(ResourcesLibrary.TryGetBlueprint(b.AssetGuid), b)),
                "C08A-2 and it is not offered again, with the method as the reason, while every Cavalier identity a save names stays registered");
            theirs.UnpatchAll("somebody.else"); CatalogOffer(service); Check(problem() == null && root.CharacterClasses.Length == held.Length, "C08A-2 without that mod the patch fits again and the class is offered");
            ours.UnpatchAll(ours.Id); Withdraw(service);

            // Earlier: the other mod was there first.
            lines.Clear(); theirs.Patch(save, null, null, mine("SomebodyElsesSave")); patchSave("PatchCavalier", 0x0600731C);
            Check(problem().Contains("RuleSavingThrow.OnTrigger") && lines.Count == 1 && lines[0].Contains("owners somebody.else") && lines[0].Contains("SomebodyElsesSave"), "C08A-2 a method another mod changed first: Mounted Combat starts, and the log names the method and that mod's patch");
            theirs.UnpatchAll("somebody.else"); ours.UnpatchAll(ours.Id); Invoke(policy, "Start", (Action<string>)lines.Add, null);
            lines.Clear(); patchSave("PatchCavalier", 0x0600731D); Check(problem().Contains("RuleSavingThrow.OnTrigger") && lines.Count == 1 && (ours.GetPatchInfo(save) == null || ours.GetPatchInfo(save).Owners.Count == 0), "C08A-2 a method that is not the known one is left alone the same way");
            string refused = null; try { patchSave("PatchExact", 0x0600731D); } catch (MissingMethodException error) { refused = error.Message; }
            Check(refused != null, "control: a patch Mounted Combat itself needs still fails as a whole");

            // One method, two patches: the charge bonus is the Cavalier's, the defense Mounted Combat's.
            Invoke(policy, "Start", (Action<string>)lines.Add, null); lines.Clear();
            Func<string> hooks = () => { InvokeOn(controller, "PatchExact", typeof(RuleAttackRoll), "OnTrigger", 0x06007173, rule, null, null, "MountedCombatDefenseTranspiler"); InvokeOn(controller, "PatchCavalier", null, typeof(RuleAttackRoll), "OnTrigger", 0x06007173, rule, null, null, "CavalierRollTranspiler"); theirs.Patch(roll, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ReadRoll", F)) { prioritiy = 0 }); return Sorted(rollHooks); };
            string whole = hooks(); theirs.UnpatchAll("somebody.else"); ours.UnpatchAll(ours.Id);
            theirs.Patch(roll, null, null, mine("SomebodyElsesRoll")); string half = hooks();
            Check(whole == "CavalierRoll+MountedCombatDefense" && half == "MountedCombatDefense" && problem().Contains("RuleAttackRoll.OnTrigger") && lines.Count == 1, "C08A-2 an attack roll changed where only the charge bonus goes: the Mounted Combat defense stays, the Cavalier is not offered");
        }
        finally { theirs.UnpatchAll("somebody.else"); ours.UnpatchAll(ours.Id); Invoke(policy, "Start", null, null); }
        CatalogOffer(service); Check(root.CharacterClasses.Length == held.Length, "the class is offered again for the remaining cases");
    }

    // ---- The level-up screen: a preview rebuilt from the chosen actions (C08A-2). The character itself changes only at the commit.
    static LevelUpController CatalogScreen(Func<UnitDescriptor> make, LevelUpState.CharBuildMode mode)
    {
        swordPreview = make; var controller = CatalogLevel(make(), mode);
        Put(controller, "AutoCommit", false); controller.Preview = make(); controller.State = new LevelUpState(controller.Preview, mode);
        return controller;
    }
    static string Title(FeatureSelectionState open) { return Shown((BlueprintScriptableObject)open.Selection); }
    static FeatureSelectionState Choice(LevelUpController controller, string title) { return controller.State.Selections.SingleOrDefault(open => Title(open) == title); }
    static bool Choose(LevelUpController controller, string title, string name)
    {
        var open = Choice(controller, title); if (open == null) return false;
        var item = open.Selection.Items.FirstOrDefault(i => (name == null || Shown(i.Feature) == name) && open.Selection.CanSelect(controller.Preview, controller.State, open, i));
        return item != null && controller.SelectFeature(open, item);
    }
    static string Sorted(IEnumerable<string> values) { return string.Join("+", values.OrderBy(x => x, StringComparer.Ordinal).ToArray()); }
    static string CatalogState(UnitDescriptor unit)
    {
        return Sorted(CatalogFacts(unit)) + " / " + string.Join("+", StatTypeHelper.Skills.Where(s => (bool)unit.Stats.GetStat<ModifiableValueSkill>(s).ClassSkill).Select(s => s.ToString()).ToArray()) + " / " +
            Sorted(unit.Resources.PersistantResources.Select(r => r.Blueprint.AssetGuid)) + " / " + string.Join("+", unit.Progression.Classes.Select(d => names[d.CharacterClass] + d.Level + (d.Archetypes.Count > 0 ? "*" : "")).ToArray());
    }
    static void CatalogFighter(Natives n)
    {
        var progression = New<BlueprintProgression>("FighterProgression"); progression.Classes = new[] { n.Fighter }; progression.Archetypes = new BlueprintArchetype[0]; progression.Ranks = 1; progression.HideInUI = true;
        progression.ComponentsArray = new BlueprintComponent[0]; progression.UIGroups = new UIGroup[0]; progression.UIDeterminatorsGroup = new BlueprintFeatureBase[0]; progression.Groups = new FeatureGroup[0];
        progression.LevelEntries = new[] { 1, 2, 4, 6, 8, 10, 12, 14, 16, 18, 20 }.Select(level => new LevelEntry { Level = level, Features = new List<BlueprintFeatureBase> { n.CombatPick } }).ToArray();
        n.Fighter.Progression = progression; n.Fighter.ComponentsArray = new BlueprintComponent[0]; n.Fighter.HitDie = DiceType.D10; n.Fighter.Archetypes = new BlueprintArchetype[0];
        n.Fighter.ClassSkills = new[] { StatType.SkillAthletics, StatType.SkillKnowledgeWorld, StatType.SkillLoreNature, StatType.SkillPersuasion };
        n.CombatPick.ComponentsArray = new BlueprintComponent[0]; n.CombatPick.Groups = new FeatureGroup[0]; n.CombatPick.Ranks = 1;
    }
    // One committed level of a class, taking the first legal option of every choice except the order.
    static void CatalogAdvance(UnitDescriptor unit, BlueprintCharacterClass taken, string order, BlueprintArchetype archetype = null, bool asBuilder = false, BlueprintFeature[] picks = null, List<IFeatureSelection> asked = null)
    {
        var controller = CatalogLevel(unit, LevelUpState.CharBuildMode.LevelUp);
        if (!controller.SelectClass(taken, false)) throw new InvalidOperationException("refused " + names[taken]);
        if (archetype != null && unit.Progression.GetClassLevel(taken) == 1 && !controller.AddArchetype(archetype)) throw new InvalidOperationException("refused " + names[archetype]);
        controller.ApplyClassMechanics(); if (asked != null) asked.AddRange(controller.State.Selections.Select(s => s.Selection));
        for (FeatureSelectionState open; (open = controller.State.Selections.FirstOrDefault(s => !s.Selected && s.CanSelectAnything(controller.State, unit))) != null;)
            if (!controller.SelectFeature(open, (asBuilder && !Title(open).StartsWith("Mount") ? open.Selection.Items.OrderBy(i => i.Feature.AssetGuid, StringComparer.Ordinal) : open.Selection.Items).OrderBy(i => picks != null && picks.Contains(i.Feature) ? 0 : 1).First(i => open.Selection.CanSelect(unit, controller.State, open, i) && (Title(open) != "Order" || Shown(i.Feature) == order)))) throw new InvalidOperationException("stuck at " + Title(open));
    }

    static void CatalogPreviews(Natives n, object graph)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); var gendarme = (BlueprintArchetype)Get(graph, "Gendarme"); int units = 0;
        Func<UnitDescriptor> halfling = () => CatalogUnit(n.Halfling, "screen-" + units++);
        // The class list of every screen: a new character and a mercenary (character creation), an advancing character and a retrained one.
        foreach (var mode in new[] { LevelUpState.CharBuildMode.CharGen, LevelUpState.CharBuildMode.LevelUp, LevelUpState.CharBuildMode.Respec })
        {
            var screen = CatalogScreen(halfling, mode);
            var listed = catalogRoot.Progression.CharacterClasses.Where(x => x.IsDlcAvailable() && (x.MeetsPrerequisites(screen.Unit, screen.State) || !x.HideIfRestricted)).ToArray();
            UnitDescriptor pet = halfling(); Put(pet, "Master", Ref(halfling().Unit, "a-master")); var petScreen = CatalogLevel(pet, mode);
            Check(listed.Count(x => ReferenceEquals(x, c)) == 1 && screen.SelectClass(c) && !c.MeetsPrerequisites(pet, petScreen.State) && !petScreen.SelectClass(c, false), "C08A-2 " + mode + ": the class is listed once and can be taken; an animal companion on the same screen cannot take it");
        }

        const string PawMount = "Mount (Order of the Paw)", Shared = "Tactician Teamwork Feat", Pick = "Bonus Combat Feat";
        var level = CatalogScreen(halfling, LevelUpState.CharBuildMode.CharGen); string untouched = CatalogState(level.Unit);
        bool done = level.SelectClass(c) && Choose(level, "Order", "Order of the Paw") && Choose(level, PawMount, null) && Choose(level, Shared, null); string paw = CatalogState(level.Preview);
        Check(done && level.State.RemainingSelections() == 0 && paw.Contains("Mount: Riding Dog") && paw.Contains("SkillLoreNature"), "C08A-2 a halfling Order of the Paw at level 1: " + paw.Split('/')[0]);
        level.UnselectFeature(Choice(level, "Order")); string none = CatalogState(level.Preview);
        Check(!none.Contains("Order of") && !none.Contains("Mount:") && !none.Contains("SkillLore") && Choice(level, PawMount) == null && level.State.RemainingSelections() == 1, "C08A-2 back on the order takes its mount choice, mount, skill and abilities with it");
        done = Choose(level, "Order", "Order of the Sword") && Choose(level, "Mount", null); string sword = CatalogState(level.Preview);
        Check(done && level.State.RemainingSelections() == 0 && sword.Contains("Mount: Horse") && !sword.Contains("Paw") && !sword.Contains("Dog") && sword.Contains("SkillLoreReligion") && sword.Contains("SkillKnowledgeWorld") && !sword.Contains("SkillLoreNature"), "C08A-2 Order of the Sword instead: its own mount and skill, nothing of the Paw");
        level.UnselectFeature(Choice(level, "Order")); done = Choose(level, "Order", "Order of the Paw") && Choose(level, PawMount, null);
        Check(done && CatalogState(level.Preview) == paw, "C08A-2 and back to the Paw: exactly the first state");
        done = level.AddArchetype(gendarme); string armed = CatalogState(level.Preview);
        Check(done && !armed.Contains("Tactician") && Choice(level, Shared) == null && Choice(level, Pick) != null && armed.Contains("Riding Dog") && armed.EndsWith("*"), "C08A-2 Gendarme on: no Tactician and no shared feat, one combat feat, the same order and mount");
        Choose(level, Pick, null); level.RemoveArchetype(gendarme); done = Choose(level, Shared, null);
        Check(done && CatalogState(level.Preview) == paw && level.State.RemainingSelections() == 0, "C08A-2 Gendarme off again: exactly the first state, the combat feat is gone");
        done = level.SelectClass(n.Fighter);
        Check(done && !CatalogGraph(graph).OfType<BlueprintFeature>().Any(level.Preview.Progression.Features.HasFact) && level.Preview.Resources.PersistantResources.Count == 0 && level.Preview.Abilities.Count == 0 && CatalogState(level.Preview).EndsWith("FighterClass1"),
            "C08A-2 another class instead: no Cavalier feature, ability or pool is left");
        done = level.SelectClass(c) && Choose(level, "Order", "Order of the Paw") && Choose(level, PawMount, null) && Choose(level, Shared, null);
        Check(done && CatalogState(level.Preview) == paw && CatalogState(level.Unit) == untouched, "C08A-2 and the Cavalier again: the first state; the character itself was never changed");
        typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(level, new object[] { level.Unit });
        Check(CatalogState(level.Unit) == paw, "C08A-2 the commit gives the character exactly what the screen showed");

        // Multiclassing, both ways round.
        Func<UnitDescriptor> veteran = () => { var unit = CatalogUnit(n.Human, "veteran-" + units++); CatalogAdvance(unit, n.Fighter, null); return unit; };
        var multi = CatalogScreen(veteran, LevelUpState.CharBuildMode.LevelUp); string before = CatalogState(multi.Unit);
        done = multi.SelectClass(c) && Choose(multi, "Order", "Order of the Lion") && Choose(multi, "Mount", null) && Choose(multi, Shared, null);
        Check(done && multi.State.RemainingSelections() == 0 && CatalogState(multi.Preview).Contains("FighterClass1") && CatalogState(multi.Preview).Contains("CavalierClass1") && multi.Preview.Progression.Features.GetRank(n.LevelRank) == 1, "C08A-2 a fighter takes a first Cavalier level: one order, one mount, rank 1");
        done = multi.SelectClass(n.Fighter) && Choose(multi, "FighterFeatSelection", null);
        Check(done && CatalogState(multi.Preview).EndsWith("FighterClass2") && Choice(multi, Pick) == null && !CatalogState(multi.Preview).Contains("Order of") && CatalogState(multi.Unit) == before, "C08A-2 and goes back to fighter: the fighter's own feat choice, nothing of the Cavalier");
        Func<UnitDescriptor> sworn = () => { var unit = CatalogUnit(n.Human, "sworn-" + units++); CatalogAdvance(unit, c, "Order of the Lion"); return unit; };
        multi = CatalogScreen(sworn, LevelUpState.CharBuildMode.LevelUp);
        done = multi.SelectClass(n.Fighter) && Choose(multi, "FighterFeatSelection", null) && multi.SelectClass(c);
        Check(done && CatalogState(multi.Preview).EndsWith("CavalierClass2") && CatalogFacts(multi.Preview).Contains("Lion's Call") && Choice(multi, "Order") == null && multi.Preview.Progression.Features.GetRank(n.LevelRank) == 2,
            "C08A-2 a Cavalier looks at fighter and returns: level 2 of the same order, no second order choice, mount rank 2");

        // A Cavalier saved before the class named its mount: the next level asks for no mount and gives none, and his mount advances as before.
        var mount = (BlueprintFeature)Get(graph, "BondFeature"); var choices = new[] { "BondSelection", "BondPawSelection" }.Select(name => (BlueprintFeatureSelection)Get(graph, name)).ToArray();
        Func<UnitDescriptor> older = () => { var unit = sworn(); unit.Progression.Features.RemoveFact(mount); return unit; };
        multi = CatalogScreen(older, LevelUpState.CharBuildMode.LevelUp); done = !multi.Unit.Progression.Features.HasFact(mount) && multi.SelectClass(c);
        Check(done && Choice(multi, "Mount") == null && multi.State.RemainingSelections() == 0 && !multi.Preview.Progression.Features.HasFact(mount) && multi.Preview.Progression.Features.GetRank(n.LevelRank) == 2 &&
            CatalogFacts(multi.Preview).Count(name => name == "Mount: Horse") == 1, "B3 a Cavalier from an older save takes level 2: no mount choice, no second mount, rank 2");
        // What the class page and the character sheet list, and what they leave out: the class names its mount once, among its other features of level 1.
        Func<BlueprintFeatureBase, bool> listed1 = f => !f.HideInUI && !f.HideInCharacterSheetAndLevelUp;
        string page = string.Join(" > ", c.Progression.LevelEntries[0].Features.Where(listed1).Select(f => Shown((BlueprintFeature)f)).ToArray());
        Check(page == "Cavalier Proficiencies > Order > Mount > Challenge > Tactician > Tactician Teamwork Feat" && choices.All(s => !s.HideInUI && !listed1(s)) && c.Progression.LevelEntries.Skip(1).All(e => !e.Features.Contains(mount)) &&
            mount.ComponentsArray.Length == 0 && c.Progression.UIDeterminatorsGroup.Contains(mount), "B3 the class page names the mount once, at level 1, and the choice keeps its own page: " + page);
    }

    // ---- The class tabs of the character sheet, as the native progression layout and feat lookup build them (the display defect).
    static List<string> CatalogTab(UnitDescriptor unit, BlueprintCharacterClass tab, int level)
    {
        var processed = new List<UIUtilityUnit.FeatureSelectionInfo>(); var shown = new List<string>();
        foreach (var line in new UIProgressionLayout(unit.Progression.GetClassProgressions(tab)).Lines)
            foreach (var entry in line.Features)
            {
                var selection = entry.Feature as BlueprintFeatureSelection;
                string name = Shown(selection == null ? entry.Feature : UIUtilityUnit.TryGetSelected(selection, unit, entry.Level, line.Progression, processed));
                if (entry.Level == level) shown.Add(name);
            }
        return shown;
    }
    // KI10A4: a feat chooser that ignores prerequisites, beside the withdrawal of Mounted Shield. The publication, the feat's own availability check, the level-up
    // controller and its choices are the real ones; the lists are made for the comparison. asked: the game asks one of its own lists before the mod looks. Three moments: the feat is offered everywhere; another mod has taken it off a
    // list that has to offer it and the mod has not looked yet; the mod has looked.
    sealed class FeatList { public string Name; public BlueprintFeatureSelection Selection; public override string ToString() { return Name; } }
    static void CatalogLooseChooser(Natives n, BlueprintCharacterClass c, object graph, bool asked)
    {
        Type check = K("KingmakerMountedCombat.Integration.MountedShieldAvailabilityPrerequisite"); FieldInfo available = check.GetField("Available", F); object heldCheck = available.GetValue(null); var heldPick = n.CombatPick.AllFeatures;
        Func<string, BlueprintFeature> feat = name => { var made = New<BlueprintFeature>(name); made.Ranks = 1; made.Groups = heldPick[0].Groups; made.ComponentsArray = new BlueprintComponent[0]; return made; };
        BlueprintFeature combat = feat("ProbeMountedCombat"), archery = feat("ProbeMountedArchery"), shield = feat("ProbeMountedShield"), toughness = feat("ProbeToughness"), dodge = feat("ProbeDodge"), weapon = feat("ProbeWeaponBond"), steed = feat("ProbeMountBond");
        var needs = (Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite)NewNative(check, "ProbeAvailable"); needs.Group = Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite.GroupType.All; shield.ComponentsArray = new BlueprintComponent[] { needs };
        Func<string, bool, BlueprintFeature[], FeatList> list = (name, ignores, items) => { var made = New<BlueprintFeatureSelection>(name); made.Ranks = 1; made.Groups = new FeatureGroup[0]; made.ComponentsArray = new BlueprintComponent[0]; made.IgnorePrerequisites = ignores; made.AllFeatures = items; made.Features = items; return new FeatList { Name = name, Selection = made }; };
        FeatList basic = list("the Paladin's feat of a level", false, new[] { toughness, dodge }), fighter = new FeatList { Name = "the Gendarme's bonus feat", Selection = n.CombatPick }, loose = list("another mod's chooser on a published list", true, new[] { toughness, dodge });
        FeatList bond = list("the Paladin's divine bond", false, new[] { weapon, steed }), animals = list("the Ranger's companion", false, n.Stock.Values.Select(x => x.Donor).ToArray());
        Type set = K("KingmakerMountedCombat.Domain.KmcCombatFeatPublicationSet`2").MakeGenericType(typeof(FeatList), typeof(BlueprintFeature));
        object published = set.GetConstructors().Single(x => x.GetParameters().Length == 7).Invoke(new object[] { new[] { basic, fighter, loose }, new[] { basic, fighter }, combat, archery, shield,
            (Func<FeatList, BlueprintFeature[]>)(key => key.Selection.AllFeatures), (Action<FeatList, BlueprintFeature[]>)((key, value) => key.Selection.AllFeatures = value) });
        try
        {
            available.SetValue(null, (Func<bool>)(() => (bool)InvokeOn(published, "MountedShieldAvailable")));
            string drift = (string)InvokeOn(published, "Apply", true, (Func<FeatList, string>)(key => key.Name));
            // The other mod's own list, copied while the feat stood in it. Mounted Combat never wrote to it and does not know it.
            FeatList copied = list("another mod's own copy of the list", true, basic.Selection.AllFeatures.ToArray());
            var all = new[] { basic, fighter, loose, copied, bond, animals }; int person = 0;
            // What one list lets a fresh character take, by the game's question, and whether taking Mounted Shield from it is accepted and learned.
            Func<FeatList, string> offers = key =>
            {
                var unit = CatalogUnit(n.Human, "loose-" + person++); var controller = CatalogLevel(unit, LevelUpState.CharBuildMode.LevelUp); var step = controller.State.AddSelection(null, null, key.Selection, 1);
                string may = string.Join("+", key.Selection.AllFeatures.Where(x => key.Selection.CanSelect(unit, controller.State, step, x)).Select(Shown).ToArray());
                bool taken = controller.SelectFeature(step, shield); bool learned = unit.Progression.Features.HasFact(shield);
                if (taken != learned) throw new InvalidOperationException("taken but not learned from " + key.Name);
                return may + (taken ? " [taken]" : "");
            };
            Func<Dictionary<string, string>> look = () => all.ToDictionary(key => key.Name, offers);
            Func<string, string> without = text => string.Join("+", text.Replace(" [taken]", "").Split('+').Where(x => x != Shown(shield)).ToArray()); Func<Dictionary<string, string>, FeatList, bool> gives = (state, key) => state[key.Name].EndsWith(" [taken]");
            var before = look();
            basic.Selection.AllFeatures = basic.Selection.AllFeatures.Where(x => !ReferenceEquals(x, shield)).ToArray();   // another mod's rewrite
            // Nobody has asked yet: first the choosers that ignore prerequisites, then the game's own lists.
            var loosely = new[] { loose, copied }.ToDictionary(key => key.Name, offers); bool withdrew = !asked && (bool)InvokeOn(published, "Refresh", false); var after = look(); bool quiet = !(bool)InvokeOn(published, "Refresh", true);
            Check(drift == null && new[] { basic, fighter, loose, copied }.All(key => gives(before, key)) && !gives(before, bond) && !gives(before, animals), "KI10A4 before: every feat list gives Mounted Shield, the Paladin's bond and the Ranger's companions do not");
            Check(gives(loosely, loose) && gives(loosely, copied),
                "KI10A4 between the other mod's change and the next look: a chooser that ignores prerequisites still gives the feat (that mod's limit, one frame at most on a list the mod publishes to)");
            Check((asked || withdrew) && quiet && !gives(after, basic) && !gives(after, fighter) && !gives(after, loose) && !fighter.Selection.AllFeatures.Contains(shield) && !loose.Selection.AllFeatures.Contains(shield),
                "KI10A4 " + (asked ? "the game's own lists are asked first: they refuse at once, and that very question takes the feat off every list the mod publishes to" : "the mod's look of the next frame takes the feat off every list it publishes to, before anybody asks") + ", the other chooser's among them");
            Check(gives(after, copied) && copied.Selection.AllFeatures.Count(x => ReferenceEquals(x, shield)) == 1 && !(bool)InvokeOn(published, "MountedShieldAvailable"),
                "KI10A4 the other mod's own copy is left as it is: it can still give the feat, whose rule is off for this session");
            Check(all.All(key => without(before[key.Name]) == without(after[key.Name]) && without(before[key.Name]).Length > 0),
                "KI10A4 every other choice of these lists is the same before and after (a bond and a companion list made for this case, and the Gendarme's own; the game's Paladin and Ranger menus are in Selections.Withdrawal): " + without(after[bond.Name]) + " / " + without(after[animals.Name]).Split('+').Length + " companions / " + without(after[fighter.Name]).Split('+').Length + " combat feats");
            // A real Gendarme's first bonus feat is taken as ever while the feat is withdrawn.
            var knight = CatalogUnit(n.Human, "loose-gendarme"); CatalogAdvance(knight, c, "Order of the Lion", (BlueprintArchetype)Get(graph, "Gendarme"));
            Check(knight.Progression.GetClassLevel(c) == 1 && !knight.Progression.Features.HasFact(shield), "KI10A4 a Gendarme's level is completed while Mounted Shield is withdrawn");
        }
        finally { InvokeOn(published, "Apply", false, (Func<FeatList, string>)(key => key.Name)); n.CombatPick.AllFeatures = heldPick; available.SetValue(null, heldCheck); }
    }
    // Armor Focus taken at level 6 of both classes with different armor: its second step is filed under one list that both classes share.
    static void CatalogArmorTabs(Natives n, object graph, BlueprintCharacterClass c, BlueprintFeatureSelection own)
    {
        BlueprintFeature[] held = n.CombatPick.AllFeatures, heldOwn = own.AllFeatures;
        var types = new[] { "Light", "Medium", "Heavy" }.Select(type => { var feat = New<BlueprintFeature>("ArmorFocus" + type); feat.Ranks = 1; feat.Groups = held[0].Groups; return feat; }).ToArray();
        var focus = New<BlueprintFeatureSelection>("ArmorFocusSelection"); focus.Ranks = 2; focus.Groups = held[0].Groups; focus.AllFeatures = types; focus.Features = types;
        var native = typeof(UIUtilityUnit).GetMethod("TryGetSelected", F); var ours = Harmony12.HarmonyInstance.Create("probe.cavalier.tabs");
        Func<UnitDescriptor, BlueprintCharacterClass, string> tab = (unit, of) => string.Join(",", types.Select(Shown).Intersect(CatalogTab(unit, of, 6)).ToArray());
        Type challenge = K("KingmakerMountedCombat.Integration.CavalierChallengeService"); object session = new object();
        try
        {
            Invoke(challenge, "Start", (Action<string>)(text => reported.Add(text)), typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(graph.GetType()).Invoke(null, new[] { graph }), (Func<object>)(() => session), (Func<IEnumerable<UnitEntityData>>)(() => new UnitEntityData[0]), (Action<Kingmaker.UnitLogic.Buffs.Buff>)(buff => { }));
            n.CombatPick.AllFeatures = own.AllFeatures = held.Concat(new BlueprintFeature[] { focus }).ToArray();
            foreach (bool knightFirst in new[] { false, true })
            {
                var unit = CatalogUnit(n.Human, "armor-tabs-" + knightFirst); var other = CatalogUnit(n.Human, "armor-control-" + knightFirst);
                for (int i = 0; i < 5; i++) { CatalogAdvance(unit, n.Fighter, null); CatalogAdvance(unit, c, "Order of the Lion"); CatalogAdvance(other, n.Fighter, null); }
                BlueprintFeature fighters = types[2], cavaliers = types[0];
                foreach (bool knight in new[] { knightFirst, !knightFirst }) CatalogAdvance(unit, knight ? c : n.Fighter, "Order of the Lion", picks: new[] { focus, knight ? cavaliers : fighters });
                CatalogAdvance(other, n.Fighter, null, picks: new[] { focus, types[1] });
                string first = Shown(knightFirst ? cavaliers : fighters), order = "KI10A2 " + (knightFirst ? "Cavalier" : "fighter") + " first, the fighter tab / the Cavalier tab / the fighter without a Cavalier level: ";
                string nativeFighter = tab(unit, n.Fighter), nativeCavalier = tab(unit, c), nativeOther = tab(other, n.Fighter);
                string facts = string.Join(",", unit.Progression.Features.RawFacts.Where(f => types.Contains(f.Blueprint)).Select(f => Shown((BlueprintFeature)f.Blueprint)).ToArray()); string state = CatalogState(unit);
                ours.Patch(native, null, new Harmony12.HarmonyMethod(K("KingmakerMountedCombat.Integration.MountedPatchController").GetNestedType("PatchMethods", F).GetMethod("CavalierTabFeat", F)), null);
                string fighter = tab(unit, n.Fighter), cavalier = tab(unit, c), again = tab(unit, n.Fighter), alone = tab(other, n.Fighter);
                ours.UnpatchAll("probe.cavalier.tabs");
                Console.WriteLine("  OBSERVED " + order + "the game alone " + nativeFighter + " / " + nativeCavalier + " / " + nativeOther + "; with the mod " + fighter + " / " + cavalier + " / " + alone + "; learned " + facts + " / " + string.Join(",", other.Progression.Features.RawFacts.Where(f => types.Contains(f.Blueprint)).Select(f => Shown((BlueprintFeature)f.Blueprint)).ToArray()));
                Check(nativeFighter == first && nativeCavalier == first, "KI10A2 control, the game alone: both class tabs show the feat that was taken first (" + nativeFighter + " / " + nativeCavalier + ")");
                Check(fighter == Shown(fighters) && cavalier == Shown(cavaliers) && again == fighter && facts.Split(',').Length == 2, "KI10A2 Armor Focus at level 6 of both classes, " + (knightFirst ? "Cavalier" : "fighter") + " first: each tab shows its own armor, as learned (" + fighter + " / " + cavalier + "; facts " + facts + ")");
                Check(alone == nativeOther && alone == Shown(types[1]) && CatalogState(unit) == state, "KI10A2 a fighter without a Cavalier level sees what the game shows, and looking changes nothing (" + alone + ")");
            }
        }
        finally { ours.UnpatchAll("probe.cavalier.tabs"); Invoke(challenge, "Stop", new object[] { null }); n.CombatPick.AllFeatures = held; own.AllFeatures = heldOwn; }
    }
    static void CatalogTabs(Natives n, object graph)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); var own = (BlueprintFeatureSelection)Get(graph, "CombatSelection"); var unit = CatalogUnit(n.Human, "tabs");
        for (int i = 0; i < 6; i++) { CatalogAdvance(unit, n.Fighter, null); CatalogAdvance(unit, c, "Order of the Lion"); }
        BlueprintFeature fighterPick = unit.Progression.GetSelections(n.CombatPick, 6).Single(), cavalierPick = unit.Progression.GetSelections(own, 6).Single();
        List<string> fighter = CatalogTab(unit, n.Fighter, 6), cavalier = CatalogTab(unit, c, 6);
        Check(!ReferenceEquals(fighterPick, cavalierPick) && fighter.Contains(Shown(fighterPick)) && !fighter.Contains(Shown(cavalierPick)) && cavalier.Contains(Shown(cavalierPick)) && !cavalier.Contains(Shown(fighterPick)),
            "C08A-1 a fighter 6/cavalier 6: each class tab shows its own level 6 feat (" + string.Join(", ", fighter.ToArray()) + " / " + string.Join(", ", cavalier.ToArray()) + ")");
        CatalogArmorTabs(n, graph, c, own); CatalogLooseChooser(n, c, graph, true); CatalogLooseChooser(n, c, graph, false);
        Func<BlueprintFeature, bool> same = feat =>
        {
            var fresh = CatalogUnit(n.Human, "legal"); var state = new LevelUpState(fresh, LevelUpState.CharBuildMode.LevelUp);
            return n.CombatPick.CanSelect(fresh, state, new FeatureSelectionState(null, null, n.CombatPick, 0, 1), feat) == ((IFeatureSelection)own).CanSelect(fresh, state, new FeatureSelectionState(null, null, own, 0, 1), feat);
        };
        Check(n.CombatPick.AllFeatures.Concat(new[] { New<BlueprintFeature>("NotAFeat") }).All(same) && ((IFeatureSelection)own).Items.SequenceEqual(n.CombatPick.Items), "C08A-1 the class's own selection offers and allows exactly the fighter's feats");
        BlueprintFeature[] feats = n.CombatPick.AllFeatures; var late = New<BlueprintFeature>("LateModFeat"); late.Ranks = 1; late.Groups = feats[0].Groups; late.ComponentsArray = new BlueprintComponent[0];
        n.CombatPick.AllFeatures = feats.Concat(new[] { late }).ToArray(); bool follows = ((IFeatureSelection)own).Items.Contains(late) && same(late); n.CombatPick.AllFeatures = feats;
        Check(follows, "C08A-2 a combat feat another mod adds to the fighter's list later is offered here as well");

        // The rows of the sheet: what grows stays in one row; proficiencies, order and mount stand beside the class.
        foreach (bool gendarme in new[] { false, true })
        {
            var walk = new CatalogWalk { Order = "Sword", Gendarme = gendarme, Path = "rows", Unit = CatalogUnit(n.Human, "rows") };
            for (int level = 1; level <= 20; level++) CatalogTake(walk, graph, level, new Dictionary<string, int>());
            var lines = new UIProgressionLayout(walk.Unit.Progression.GetClassProgressions(c)).Lines;
            Func<UIProgressionLayout.LineEntry, string> row = line => string.Join(" > ", line.Features.Select(f => Shown(f.Feature)).Distinct().ToArray());
            string[] rows = lines.Where(l => !l.Determinators).Select(row).ToArray(), expected = gendarme ? new[] { "Challenge > Demanding Challenge", "Banner > Greater Banner", "Cavalier's Charge > Mighty Charge > Transfixing Charge", "Bonus Combat Feat" } :
                new[] { "Challenge > Demanding Challenge", "Tactician > Greater Tactician > Master Tactician", "Tactician Teamwork Feat", "Banner > Greater Banner", "Cavalier's Charge > Mighty Charge > Supreme Charge", "Bonus Combat Feat" };
            Check(expected.All(rows.Contains) && row(lines.Single(l => l.Determinators)) == "Cavalier Proficiencies > Order > Mount", "C08A-1 the " + (gendarme ? "Gendarme" : "Cavalier") + " tab groups its rows: " + string.Join(" | ", rows));
        }
    }

    // ---- Ownership of every kind in a save and in the removal check (C08A-3).
    static string[] CatalogReferences(UnitDescriptor unit) { return ((IEnumerable<string>)Invoke(K("KingmakerMountedCombat.Integration.MountedRemovalPreparation"), "CavalierReferences", unit)).ToArray(); }
    static Dictionary<string, string> catalogKeys;
    static string KeyOf(BlueprintScriptableObject blueprint)
    {
        if (catalogKeys == null) catalogKeys = ((IEnumerable)Get(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "All")).Cast<object>().ToDictionary(id => (string)Get(id, "Guid"), id => (string)Get(id, "Key"));
        return catalogKeys[blueprint.AssetGuid];
    }
    static bool Names(string[] lines, BlueprintScriptableObject blueprint) { return lines.Any(line => line.EndsWith(" " + KeyOf(blueprint))); }
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class SavedOwner
    {
        [JsonProperty] public UnitProgressionData Progression; [JsonProperty] public AbilityCollection Abilities; [JsonProperty] public ActivatableAbilityCollection Toggles; [JsonProperty] public UnitAbilityResourceCollection Resources;
    }
    static string Owned(UnitDescriptor unit, object graph)
    {
        return CatalogState(unit) + " / " + Sorted(unit.Progression.Features.Enumerable.Select(f => Shown(f.Blueprint) + f.Rank + "<" + (f.Source == null ? "" : f.Source.AssetGuid))) + " / " +
            Sorted(unit.Resources.PersistantResources.Select(r => r.Blueprint.AssetGuid + r.Amount)) + " / " + Sorted(unit.Abilities.Enumerable.Select(a => Shown(a.Blueprint)).Concat(unit.ActivatableAbilities.Enumerable.Select(a => Shown(a.Blueprint)))) + " / " +
            string.Join("+", CatalogGraph(graph).OfType<BlueprintFeatureSelection>().SelectMany(s => Enumerable.Range(1, 20).SelectMany(l => unit.Progression.GetSelections(s, l).Select(f => l + Shown(f)))).ToArray());
    }
    static void CatalogOwner(CatalogWalk walk, object graph)
    {
        var unit = walk.Unit; var own = new HashSet<string>(CatalogGraph(graph).Select(b => b.AssetGuid)); string[] lines = CatalogReferences(unit);
        var facts = unit.Progression.Features.RawFacts.Concat(unit.Abilities.RawFacts).Concat(unit.ActivatableAbilities.RawFacts).ToArray();
        var held = facts.Select(f => (BlueprintScriptableObject)f.Blueprint).Concat(unit.Resources.PersistantResources.Select(r => r.Blueprint)).Where(b => own.Contains(b.AssetGuid)).ToArray();
        string[] missed = held.Where(b => !Names(lines, b)).Select(KeyOf).ToArray();
        Check(held.Length > 15 && missed.Length == 0 && lines[0] == "has Cavalier class levels", "C08A-3 the removal check names the class and all " + held.Length + " features, abilities, toggles and pools of a level 20 " + walk.Name + ", with no pair present" +
            (missed.Length == 0 ? "" : ": not " + string.Join(", ", missed)));

        // Each pool is full when granted and after a rest, its own ability spends one use through the native logic, and a use of one fight
        // returns with the end of the fight.
        var wrong = new List<string>(); var pools = unit.Resources.PersistantResources.ToDictionary(p => p.Blueprint, p => p); int spends = 0;
        foreach (var ability in unit.Abilities.Enumerable.Select(a => a.Blueprint).SelectMany(a => a.Variants == null ? new[] { a } : a.Variants))
            foreach (var logic in ability.ComponentsArray.OfType<Kingmaker.UnitLogic.Abilities.Components.AbilityResourceLogic>().Where(x => x.IsSpendResource))
            {
                var pool = pools[logic.RequiredResource]; int full = pool.Amount; logic.Spend(new AbilityData(ability, unit)); int left = pool.Amount; unit.Resources.Restore(logic.RequiredResource); spends++;
                if (full != pool.GetMaxAmount(unit) || full < 1 || left != full - 1 || pool.Amount != full) wrong.Add(Shown(ability) + " " + full + " > " + left + " > " + pool.Amount);
            }
        foreach (var renew in CatalogGraph(graph).OfType<BlueprintFeature>().Where(f => unit.Progression.Features.HasFact(f)).SelectMany(f => f.ComponentsArray).Where(x => x.GetType().Name == "CavalierCombatUse"))
        {
            var copy = (GameLogicComponent)typeof(object).GetMethod("MemberwiseClone", F).Invoke(renew, null); Put(copy, "Owner", unit); var pool = pools[(BlueprintAbilityResource)Get(copy, "Resource")]; unit.Resources.Spend(pool.Blueprint, 1); int left = pool.Amount;
            InvokeOn(copy, "HandlePartyCombatStateChanged", false); if (left != 0 || pool.Amount != 1) wrong.Add(KeyOf(pool.Blueprint) + " is not renewed");
        }
        Check(wrong.Count == 0 && spends > 0, "C08A-1 a level 20 " + walk.Name + " spends " + spends + " abilities, one use each from a full pool, and has them back" + (wrong.Count == 0 ? "" : ": " + string.Join(", ", wrong.ToArray())));

        // Saved with the game's own serializer settings with a spent use in each pool, and read back while the class is not offered.
        foreach (var pool in unit.Resources.PersistantResources) pool.Amount = Math.Max(0, pool.GetMaxAmount(unit) - 1);
        var list = catalogRoot.Progression.CharacterClasses; catalogRoot.Progression.CharacterClasses = list.Where(x => !ReferenceEquals(x, Get(graph, "Class"))).ToArray();
        string json, was = Owned(unit, graph), now;
        try
        {
            JsonSerializer serializer = JsonSerializer.Create(GameSaveSettings()); serializer.ReferenceResolver = new SliceReferences(unit); var text = new StringWriter();
            serializer.Serialize(text, new SavedOwner { Progression = unit.Progression, Abilities = unit.Abilities, Toggles = unit.ActivatableAbilities, Resources = unit.Resources }); json = text.ToString();
            var loaded = CatalogUnit(null, "loaded"); serializer = JsonSerializer.Create(GameSaveSettings()); serializer.ReferenceResolver = new SliceReferences(loaded);
            var saved = serializer.Deserialize<SavedOwner>(new JsonTextReader(new StringReader(json)));
            Put(loaded, "Progression", saved.Progression); Put(loaded, "Abilities", saved.Abilities); Put(loaded, "ActivatableAbilities", saved.Toggles); Put(loaded, "Resources", saved.Resources);
            // The character's statistics are another part of the save: the class skills are taken over as they are.
            foreach (StatType skill in StatTypeHelper.Skills) if ((bool)unit.Stats.GetStat<ModifiableValueSkill>(skill).ClassSkill) loaded.Stats.GetStat<ModifiableValueSkill>(skill).ClassSkill.Retain();
            now = Owned(loaded, graph);
        }
        finally { catalogRoot.Progression.CharacterClasses = list; }
        Check(now == was && held.All(b => json.Contains(b.AssetGuid)), "C08A-3 the same character is written with spent pools and read back unchanged by the game's serializer while the class is not offered" + (now == was ? "" : ": " + now + " instead of " + was));
    }

    // ---- A retrained rider's next level, in the genuine level-up (known issue 10, KI10A1): the product's callback repairs the link, the game opens the level in the same frame, and the
    // player takes the Cavalier there and continues the animal. Looked at, canceled, opened again and completed. late: a save is still being written at that moment, so the link waits while the
    // window is already open. The rider is in the party or waits elsewhere. What the engine makes is set by hand in the game's order: the animal in the creation queue, the copy with ids alone.
    public static string OlderPaw;
    static void CatalogRetrained(Natives n, object graph, string who, BlueprintRace race, UnitDescriptor owner, UnitEntityData old, bool elsewhere, bool late, bool hurried = false)
    {
        who = "KI10A1 " + who + (elsewhere ? ", waiting elsewhere" : ", in the party") + (late ? ", a save is being written meanwhile" : "") + (hurried ? " and the level is completed before it ends" : "") + ": ";
        Type rule = K("KingmakerMountedCombat.Integration.CavalierExistingPetPrerequisite"); FieldInfo builder = rule.GetField("BuilderLookup", F), write = K("KingmakerMountedCombat.Integration.CavalierPetBenefit").GetField("WriteAllowed", F), spawned = typeof(AddPet).GetField("m_SpawnedPetRef", F), link = typeof(UnitDescriptor).GetField("m_Pet", F);
        object heldBuilder = builder.GetValue(null), heldWrite = write.GetValue(null); var game = Kingmaker.Game.Instance; var c = (BlueprintCharacterClass)Get(graph, "Class"); var keep = (BlueprintFeature)Get(graph, "BondContinue");
        var donor = n.Stock["Wolf"].Donor; var animal = donor.ComponentsArray.OfType<AddPet>().Single(); UnitEntityData rider = owner.Unit; int copies = 0; nextFrame.Clear();
        // The first level he takes again gives an animal, as a Druid's does: the rank of companions and the choice of the animal, taken in the game's own level-up. Until he is in the world it makes none.
        BlueprintCharacterClass keeper = CatalogKeeper(n, donor); int had = owner.Progression.Experience;
        Func<string, UnitDescriptor> beginner = id => { var unit = CatalogUnit(race, id); Put(unit.Unit, "HoldingState", null); Put(unit.Progression, "Experience", had); CatalogAdvance(unit, keeper, null); CatalogContexts(unit); return unit; };
        Func<UnitDescriptor, AddPet[]> brings = unit => unit.Progression.Features.Enumerable.SelectMany(f => f.SelectComponents<AddPet>()).ToArray();
        Action<UnitDescriptor, object> brought = (unit, reference) => spawned.SetValue(brings(unit).Single(), reference);
        var party = new List<UnitReference> { (UnitReference)Ref(rider, rider.UniqueId) }; Put(game.Player, "PartyCharacters", elsewhere ? new List<UnitReference>() : party); Put(game.Player, "RemoteCompanions", elsewhere ? party : new List<UnitReference>());
        Put(rider, "m_IsInGame", !elsewhere); Put(rider, "View", Blank<Kingmaker.View.UnitEntityView>()); var units = new Kingmaker.EntitySystem.EntityPool<UnitEntityData>(true); object heldUnits = game.State.Units; Put(game.State, "Units", units); units.All.Add(rider); ((Dictionary<string, UnitEntityData>)Get(units, "m_EntitiesById")).Add(rider.UniqueId, rider); units.All.Add(old);
        var creator = new Kingmaker.Controllers.EntityCreationController(); Put(game, "EntityCreator", creator); var queue = (List<Kingmaker.Controllers.EntityCreationController.CreateEntry>)Get(creator, "m_ToCreate");
        UnitEntityData pet = Entity(CatalogUnit(race, "new-animal"), rider.UniqueId + "-new-animal"); Put(pet.Descriptor, "Blueprint", animal.Pet); Put(pet, "HoldingState", null); Put(pet.Descriptor.Progression, "CharacterLevel", 2); Put(pet, "m_IsInGame", !elsewhere);
        var side = New<BlueprintFaction>("PlayerFaction"); side.AttackFactions = new BlueprintFaction[0]; foreach (var unit in new[] { owner, pet.Descriptor }) { Put(unit, "Faction", side); Put(unit, "AttackFactions", new UnitAttackFactions(unit)); }
        LevelUpController screen = null; string asOpened = null;
        Func<UnitDescriptor> copy = () => { var unit = beginner(rider.UniqueId + "-copy-" + ++copies); brought(unit, Ref(null, pet.UniqueId)); link.SetValue(unit, Ref(null, asOpened)); return unit; };
        Func<LevelUpController> open = () =>
        {
            if (!LevelUpController.CanLevelUp(owner)) throw new InvalidOperationException("the game would not open a level"); asOpened = owner.PetUniqueId; var made = CatalogScreen(copy, LevelUpState.CharBuildMode.LevelUp); Put(made, "Unit", owner);
            builder.SetValue(null, (Func<Tuple<UnitDescriptor, UnitDescriptor, string>>)(() => Tuple.Create(made.Unit, made.Preview, rider.UniqueId))); return made;
        };
        // The whole first level of the Cavalier, skill points too, and what the mount choice let him take.
        Func<LevelUpController, string> play = at =>
        {
            if (!at.SelectClass(c)) return "refused";
            if (!Choose(at, "Order", "Order of the Lion")) return "no order"; var mount = Choice(at, "Mount"); string legal = Sorted(mount.Selection.Items.Where(i => mount.Selection.CanSelect(at.Preview, at.State, mount, i)).Select(i => names[i.Feature]));
            bool taken = Choose(at, "Mount", null) && Choose(at, "Tactician Teamwork Feat", null), early = at.State.IsComplete(); foreach (var skill in StatTypeHelper.Skills) if (!at.State.IsSkillPointsComplete()) at.SpendSkillPoint(skill);
            return legal + (taken ? ", " : ", stuck, ") + at.State.RemainingSelections() + " open, " + at.State.SpentSkillPoints + " of " + at.State.TotalSkillPoints + " skill points" + (!early && at.State.IsComplete() ? ", complete" : ", not complete");
        };
        Func<UnitDescriptor, string> facts = unit => Sorted(unit.Progression.Features.RawFacts.Select(f => names[f.Blueprint])) + " / " + unit.Progression.GetClassLevel(c) + " / " + unit.PetUniqueId + " / " + StatTypeHelper.Skills.Sum(skill => unit.Stats.GetStat(skill).BaseValue);
        // The animals there really are, in the world and waiting to be created, and what the refresh asked of them.
        Func<string> animals = () => Sorted(units.All.Concat(queue.Select(entry => entry.Entity as UnitEntityData)).Where(unit => unit != null && !ReferenceEquals(unit, rider) && !unit.Destroyed && !unit.ShouldBeDestroyed).Distinct().Select(unit => unit.UniqueId)) + (catalogSpawns.Count == 0 ? "" : ", made anew: " + string.Join("+", catalogSpawns)) + (catalogLevels.Count == 0 ? "" : ", levels " + string.Join("+", catalogLevels));
        try
        {
            write.SetValue(null, new Func<bool>(() => true));
            var wrapped = (Action)Invoke(K("KingmakerMountedCombat.Integration.CavalierHorseRetraining"), "Wrap", rider, (Action)(() => screen = open()));
            // Player.RespecCompanion: the character starts again, his new first level brings the animal, and the old one's farewell clears his link.
            var anew = beginner("anew"); Put(owner, "Progression", anew.Progression); Put(owner.Progression, "Owner", owner); Put(owner.Progression.Features, "Owner", owner); foreach (var fact in owner.Progression.Features.RawFacts) { Put(fact, "Owner", owner); Put(fact, "m_Context", null); foreach (var part in fact.Components.OfType<OwnedGameLogicComponent<UnitDescriptor>>()) part.Owner = owner; } CatalogContexts(owner);
            foreach (string part in new[] { "Stats", "Abilities", "ActivatableAbilities", "Resources", "State" }) Put(owner, part, Get(anew, part));
            brought(owner, Ref(pet, pet.UniqueId)); typeof(UnitDescriptor).GetField("Master", F).SetValue(pet.Descriptor, Ref(rider, rider.UniqueId)); queue.Add(Queued(pet));
            old.Destroyed = true; typeof(UnitDescriptor).GetField("Master", F).SetValue(old.Descriptor, default(UnitReference)); link.SetValue(owner, default(UnitReference)); catalogPets.Clear(); catalogSpawns.Clear(); catalogLevels.Clear(); catalogReapply = true;
            if (late) write.SetValue(null, new Func<bool>(() => false)); wrapped();
            if (late)
            {
                // The list of classes is filled from these answers when the window opens, and not again.
                bool listed = c.MeetsPrerequisites(owner, screen.State), clicked = c.MeetsPrerequisites(screen.Preview, screen.State); bool unwritten = string.IsNullOrEmpty(owner.PetUniqueId); if (!hurried) for (int frame = 0; frame < nextFrame.Count && frame < 2000; frame++) { if (frame == 2) write.SetValue(null, new Func<bool>(() => true)); nextFrame[frame](); }
                Check(listed && clicked && unwritten, who + "the window offers the class from the first moment, though the link is not written yet (" + listed + "," + clicked + "," + unwritten + ")");
            }
            if (!hurried) Check(ReferenceEquals(owner.Pet, pet) && (late ? nextFrame.Count == 3 && string.IsNullOrEmpty(asOpened) : nextFrame.Count == 0 && asOpened == pet.UniqueId), who + "the rider has his new animal, which still waits to be created, " + (late ? "in the first frame after the save, the window open since before" : "before the window opens"));
            string before = facts(owner), seen = play(screen); UnitDescriptor shown = screen.Preview;
            Check(seen.StartsWith(names[keep] + ", 0 open, ") && seen.EndsWith(", complete") && shown.Progression.GetClassLevel(c) == 1 && shown.Progression.CharacterLevel == 2 && shown.Progression.Features.HasFact(keep) && brings(shown).Length == 1 && facts(owner) == before && animals() == pet.UniqueId,
                who + "that window takes the Cavalier, offers Continue alone and completes the level, skill points too; the character himself and his animal are unchanged (" + seen + "; animals: " + animals() + ")");
            // Once the window that was open all along is completed as it is; otherwise it is canceled and the level opened again.
            bool same = late && !elsewhere || hurried; LevelUpController second = screen; string again = seen;
            if (!same)
            {
                screen.Cancel(); Check(facts(owner) == before && ReferenceEquals(owner.Pet, pet) && ReferenceEquals(pet.Descriptor.Master.Value, rider) && animals() == pet.UniqueId && LevelUpController.CanLevelUp(owner), who + "canceled, nothing of it is left, the animal is his and the level waits");
                second = open(); again = play(second);
            }
            second.Commit();
            Check(again == seen && owner.Progression.GetClassLevel(c) == 1 && owner.Progression.GetClassLevel(keeper) == 1 && owner.Progression.Features.GetRank(n.LevelRank) == 2 && owner.Progression.Features.HasFact(keep) && owner.Progression.GetSelections((BlueprintFeatureSelection)Get(graph, "BondSelection"), 1).SequenceEqual(new[] { keep }),
                who + (same ? "that same window completed" : "opened again and completed") + ", he is a Cavalier of level 1 who continued his animal");
            Check(brings(owner).Length == 1 && catalogPets.Count == 0 && animals() == pet.UniqueId + ", levels " + pet.UniqueId + " +1" && owner.PetUniqueId == pet.UniqueId && ReferenceEquals(owner.Pet, pet) && pet.Descriptor.Master.UniqueId == rider.UniqueId && !pet.Destroyed && old.Destroyed,
                who + (hurried ? "the game itself linked him again: " : "") + "the game's own refresh of his features ran: one source, one animal there is, the same, one level higher for his second rank, and its master is the rider (" + animals() + "; " + owner.PetUniqueId + " of " + pet.Descriptor.Master.UniqueId + ")");
            if (!hurried) return;
            string done = facts(owner) + animals(); int held1 = nextFrame.Count; write.SetValue(null, new Func<bool>(() => true)); for (int frame = 0; frame < nextFrame.Count && frame < 2000; frame++) nextFrame[frame]();
            Check(held1 == 1 && nextFrame.Count == 1 && facts(owner) + animals() == done && ReferenceEquals(owner.Pet, pet), who + "when the save ends, nothing is left to do and nothing changes");
        }
        finally { catalogReapply = false; builder.SetValue(null, heldBuilder); write.SetValue(null, heldWrite); nextFrame.Clear(); Put(game.State, "Units", heldUnits); }
    }
    // A feature that did not come through the game's own constructor has no context yet; the constructor's is the same.
    static void CatalogContexts(UnitDescriptor unit) { foreach (Feature fact in unit.Progression.Features.RawFacts) if (Get(fact, "m_Context") == null) Put(fact, "m_Context", new MechanicsContext(null, unit, fact.Blueprint)); }
    // A class whose first level gives an animal: the fighter's numbers, one companion rank a level and the choice of this animal.
    static BlueprintCharacterClass CatalogKeeper(Natives n, BlueprintFeature animal)
    {
        var made = New<BlueprintCharacterClass>("DruidClass"); made.HitDie = DiceType.D8; made.SkillPoints = n.Fighter.SkillPoints; made.ClassSkills = n.Fighter.ClassSkills; made.Archetypes = new BlueprintArchetype[0]; made.ComponentsArray = new BlueprintComponent[0];
        made.BaseAttackBonus = n.Fighter.BaseAttackBonus; made.FortitudeSave = n.Fighter.FortitudeSave; made.ReflexSave = n.Fighter.ReflexSave; made.WillSave = n.Fighter.WillSave;
        var pick = New<BlueprintFeatureSelection>("DruidBondSelection"); pick.AllFeatures = new[] { animal }; pick.Groups = new FeatureGroup[0]; pick.ComponentsArray = new BlueprintComponent[0]; pick.Ranks = 1;
        var levels = New<BlueprintProgression>("DruidProgression"); levels.Classes = new[] { made }; levels.Archetypes = new BlueprintArchetype[0]; levels.Ranks = 1; levels.HideInUI = true; levels.ComponentsArray = new BlueprintComponent[0]; levels.Groups = new FeatureGroup[0];
        levels.UIGroups = new UIGroup[0]; levels.UIDeterminatorsGroup = new BlueprintFeatureBase[0]; levels.LevelEntries = new[] { new LevelEntry { Level = 1, Features = new List<BlueprintFeatureBase> { n.LevelRank, pick } }, new LevelEntry { Level = 2, Features = new List<BlueprintFeatureBase> { n.LevelRank } } };
        made.Progression = levels; return made;
    }
    static void CatalogRetraining(Natives n, object graph)
    {
        Type challenge = K("KingmakerMountedCombat.Integration.CavalierChallengeService"); object session = new object(); var patches = Harmony12.HarmonyInstance.Create("probe.cavalier.nextlevel");
        try
        {
            patches.Patch(typeof(Kingmaker.Utility.DelayedInvoker).GetMethod("InvokeInFrames", F), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("HoldNextFrame", F)), null, null);
            // The game's own commit and refresh run; what belongs to the scene does not: the unit's switch off and on, its group, its looks, and the animal's model and class levels, which are counted instead.
            Action<MethodBase, string> seam = (method, name) => patches.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(name, F)), null, null);
            foreach (string part in new[] { "TurnOn", "TurnOff" }) seam(typeof(UnitDescriptor).GetMethod(part, F), "StubSkip"); seam(typeof(UnitEntityData).GetMethod("UpdateGroup", F), "StubSkip"); seam(typeof(Kingmaker.View.UnitEntityView).GetMethod("UpdateClassEquipment", F), "StubSkip");
            seam(typeof(AddClassLevels).GetMethod("LevelUp", F, null, new[] { typeof(UnitDescriptor), typeof(int), typeof(bool) }, null), "CatalogPetLevels"); seam(typeof(Kingmaker.Controllers.EntityCreationController).GetMethods(F).Single(m => m.Name == "SpawnUnit" && m.GetParameters().Length == 4), "CatalogSpawn");
            Invoke(challenge, "Start", (Action<string>)(text => reported.Add(text)), typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(graph.GetType()).Invoke(null, new[] { graph }), (Func<object>)(() => session), (Func<IEnumerable<UnitEntityData>>)(() => new UnitEntityData[0]), (Action<Kingmaker.UnitLogic.Buffs.Buff>)(buff => { }));
            int riders = 0;
            foreach (bool elsewhere in new[] { true, false }) foreach (bool late in new[] { false, true }) foreach (bool hurried in late ? new[] { false, true } : new[] { false })
            {
                var dog = n.Stock["Dog"].Donor; var owner = CatalogUnit(n.Human, "retrained-" + ++riders); CatalogAdvance(owner, n.Fighter, null); Put(owner.Progression, "Experience", 2000); UnitEntityData old = Entity(CatalogUnit(n.Human, "old-animal"), owner.Unit.UniqueId + "-old-animal");
                var from = dog.ComponentsArray.OfType<AddPet>().Single(); var add = (AddPet)NewNative(from.GetType(), null); add.Pet = from.Pet; add.LevelRank = from.LevelRank; Put(add, "m_SpawnedPetRef", Ref(old, old.UniqueId)); Put(Grant(owner, dog, add), "Active", true);
                Put(old.Descriptor, "Blueprint", from.Pet); Put(old.Descriptor, "Master", Ref(owner.Unit, owner.Unit.UniqueId)); Put(owner, "m_Pet", Ref(old, old.UniqueId));
                CatalogRetrained(n, graph, "a rider retrained from a dog to a wolf", n.Human, owner, old, elsewhere, late, hurried);
            }
            CatalogOlderPaw(n, graph, patches);
        }
        finally { patches.UnpatchAll("probe.cavalier.nextlevel"); Invoke(challenge, "Stop", new object[] { null }); }
    }
    // A level 8 Order of the Paw from a save that an earlier build wrote in the game (the fixture names the build, the run and the save). The game's own serializer reads his progression, and
    // the game's own Fact.PostLoad gives the two features of his mount their saved data back.
    static void CatalogOlderPaw(Natives n, object graph, Harmony12.HarmonyInstance patches)
    {
        JObject save = JObject.Parse(OlderPaw), by = (JObject)save["writtenBy"]; var c = (BlueprintCharacterClass)Get(graph, "Class"); var held = n.ById.ToArray(); FieldInfo spawned = typeof(AddPet).GetField("m_SpawnedPetRef", F);
        string where = "KI10A1 a Paw rider from a save of build " + ((string)by["commit"]).Substring(0, 9) + " (" + (string)by["date"] + ")", rider = (string)save["rider"], beast = (string)save["pet"]["id"];
        string[] gone = save["ours"].Values<string>().Where(id => !n.ById.ContainsKey(id)).ToArray();
        Check(gone.Length == 0, where + ": this build still has all " + save["ours"].Count() + " of the mod's own blueprints he holds" + (gone.Length == 0 ? "" : ", except " + string.Join(", ", gone)));
        // The game's own features this world does not have, or has as a plain feature where the save needs the progression or the selection: empty stand-ins for the time of this case.
        foreach (var entry in ((JObject)save["native"]).Properties().Where(entry => !n.ById.ContainsKey(entry.Name) || n.ById[entry.Name].GetType().Name != (string)entry.Value && (string)entry.Value != "BlueprintFeature"))
        {
            BlueprintFeature made = (string)entry.Value == "BlueprintProgression" ? New<BlueprintProgression>(entry.Name) : (string)entry.Value == "BlueprintFeatureSelection" ? (BlueprintFeature)New<BlueprintFeatureSelection>(entry.Name) : New<BlueprintFeature>(entry.Name);
            made.AssetGuid = entry.Name; made.Ranks = 20; made.Groups = new FeatureGroup[0]; made.ComponentsArray = new BlueprintComponent[0]; if (made is BlueprintProgression) { ((BlueprintProgression)made).Classes = new BlueprintCharacterClass[0]; ((BlueprintProgression)made).Archetypes = new BlueprintArchetype[0]; ((BlueprintProgression)made).LevelEntries = new LevelEntry[0]; }
            if (made is BlueprintFeatureSelection) ((BlueprintFeatureSelection)made).AllFeatures = new BlueprintFeature[0]; n.ById[entry.Name] = made;
        }
        // The mod copies the third part of the game's companion selection, the one for the animal, and the saved data goes by the copy's name; in this world's stand-in it is the first.
        const string part3 = "$KMC_CavalierPawMountSelection_Stock_"; var forAnimal = ((BlueprintFeatureSelection)Get(graph, "BondPawSelection")).ComponentsArray.Single(part => names[part] == part3 + "1"); names[forAnimal] = part3 + "3";
        var seams = new HarmonyLib.Harmony("probe.cavalier.olderpaw");
        try
        {
            seams.Patch(typeof(Fact).GetMethod("PostLoad", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly), null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PostLoadSeams", F)));
            Func<UnitDescriptor> read = () =>
            {
                var unit = CatalogUnit(n.Halfling, rider); var progression = (JObject)save["progression"].DeepClone(); progression["Owner"] = new JObject(new JProperty("$ref", "unit")); progression["Features"]["Owner"] = new JObject(new JProperty("$ref", "unit"));
                JsonSerializer serializer = JsonSerializer.Create(GameSaveSettings()); serializer.ReferenceResolver = new SliceReferences(unit); Put(unit, "Progression", serializer.Deserialize<SavedOwner>(new JsonTextReader(new StringReader(new JObject(new JProperty("Progression", progression)).ToString()))).Progression);
                foreach (object part in ((IDictionary)Get(unit.Progression, "m_Progressions")).Values) ((ProgressionData)part).PostLoad();
                foreach (Fact fact in unit.Progression.Features.RawFacts)
                {
                    bool mount = ((BlueprintFeature)fact.Blueprint).AssetGuid == ((BlueprintFeature)Get(graph, "BondRidingDog")).AssetGuid || ReferenceEquals(fact.Blueprint, Get(graph, "BondPawSelection"));
                    Put(fact, "m_Components", new List<GameLogicComponent>()); if (!mount) { CatalogComponents(fact, true); continue; }
                    foreach (var part in fact.Blueprint.ComponentsArray) componentNames[part] = names[part]; fact.PostLoad();
                }
                UnitEntityData dog = Entity(CatalogUnit(n.Halfling, beast), beast); Put(dog.Descriptor, "Blueprint", ((BlueprintFeature)Get(graph, "BondRidingDog")).ComponentsArray.OfType<AddPet>().Single().Pet); Put(dog.Descriptor, "Master", Ref(unit.Unit, (string)save["pet"]["master"])); Put(unit, "m_Pet", Ref(dog, (string)save["linkedPet"]));
                foreach (AddPet source in unit.Progression.Features.Enumerable.SelectMany(f => f.SelectComponents<AddPet>())) spawned.SetValue(source, Ref(dog, ((UnitReference)spawned.GetValue(source)).UniqueId)); return unit;
            };
            Func<UnitDescriptor, AddPet[]> sources = unit => unit.Progression.Features.Enumerable.SelectMany(f => f.SelectComponents<AddPet>()).ToArray(); Func<AddPet, string> brought = source => (string)Invoke(K("KingmakerMountedCombat.Integration.CavalierExistingPetPrerequisite"), "SpawnedPetId", source);
            UnitDescriptor paw = read(); var facts = paw.Progression.Features.RawFacts; string told = string.Join("+", CatalogFacts(paw).Where(text => !save["native"].Any(entry => text.StartsWith(((JProperty)entry).Name))).ToArray());
            Check(facts.Count == save["progression"]["Features"]["m_Facts"].Count() && facts.All(f => f.Blueprint != null) && paw.Progression.GetClassLevel(c) == 8 && paw.Progression.CharacterLevel == 8 && paw.Progression.Features.HasFact((BlueprintFeature)((IDictionary)Get(graph, "Orders"))[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), "Paw")]),
                where + ": read by the game's serializer, he is a Cavalier of level 8 with all " + facts.Count + " facts kept in the fixture: " + told);
            var brings = sources(paw); var chosen = paw.Progression.GetSelections((BlueprintFeatureSelection)Get(graph, "BondPawSelection"), 1);
            Check(brings.Length == 1 && ReferenceEquals(brings[0].Fact.Blueprint, Get(graph, "BondRidingDog")) && chosen.SequenceEqual(new[] { (BlueprintFeature)Get(graph, "BondRidingDog") }) && brings[0].Pet.AssetGuid == (string)save["pet"]["blueprint"] && brought(brings[0]) == beast && paw.PetUniqueId == beast && Known(paw),
                where + ": his mount is the Riding Dog he chose at level 1, the one his own feature brought, and the class knows it (" + (brings.Length == 1 ? brought(brings[0]) : brings.Length + " sources") + ")");
            var challenged = (BlueprintFeature)n.ById["fc48ae0eca1db8dffa215a6ba501a0ef"]; bool knew = paw.Progression.Features.HasFact(challenged);
            // What the mount got through the choice at level 1 is noted there, by the animal's id: only what is noted may ever be taken from it again.
            Func<string> noted = () => Sorted(paw.Progression.Features.RawFacts.Single(f => ReferenceEquals(f.Blueprint, Get(graph, "BondPawSelection"))).Components.Where(part => part.GetType().Name == "CavalierPetBenefit").Select(part => ((BlueprintFeature)Get(part, "Feature")).AssetGuid + "=" + part.GetType().GetMethod("Claims", F).Invoke(part, new object[] { beast }))); string notes = noted();
            string owned = Sorted(facts.Select(f => names[f.Blueprint])); var asked = new List<IFeatureSelection>();
            catalogPets.Clear(); CatalogAdvance(paw, c, "Order of the Paw", null, false, null, asked); string[] more = paw.Progression.Features.RawFacts.Select(f => names[f.Blueprint]).ToArray();
            Check(paw.Progression.GetClassLevel(c) == 9 && sources(paw).Length == 1 && catalogPets.Count == 0 && paw.Progression.Features.GetRank(n.LevelRank) == 9 && paw.PetUniqueId == beast && Known(paw) && owned.Split('+').All(more.Contains) && knew && paw.Progression.Features.HasFact(challenged) && notes.Contains("=True") && noted() == notes &&
                new[] { "BondSelection", "BondPawSelection" }.All(mounts => !asked.Contains((IFeatureSelection)Get(graph, mounts)) && paw.Progression.GetSelections((BlueprintFeatureSelection)Get(graph, mounts), 9).Count == 0),
                where + ": he takes level 9: neither mount choice is asked for or given (asked: " + Sorted(asked.Select(s => names[(BlueprintScriptableObject)s])) + "), the same animal, one rank more, and nothing of his is lost, his order's challenge benefit and the note of what his mount got neither");
            foreach (bool elsewhere in new[] { true, false }) { UnitDescriptor one = read(); CatalogContexts(one); CatalogRetrained(n, graph, where.Substring(7) + ", retrained to a wolf", n.Halfling, one, one.Pet, elsewhere, elsewhere); }
        }
        finally { seams.UnpatchAll("probe.cavalier.olderpaw"); names[forAnimal] = part3 + "1"; n.ById.Clear(); foreach (var pair in held) n.ById.Add(pair.Key, pair.Value); }
    }

    static void CatalogRemoval(Natives n, object graph)
    {
        // Every registered blueprint a creature can hold, alone on a stranger.
        var missed = new List<string>(); int kinds = 0;
        foreach (var b in CatalogGraph(graph))
        {
            var unit = CatalogUnit(n.Human, "stranger"); Fact fact = null; List<Fact> into = null;
            if (b is BlueprintFeature) { fact = Blank<Feature>(); into = unit.Progression.Features.RawFacts; }
            else if (b is BlueprintBuff) { fact = Blank<Buff>(); into = unit.Buffs.RawFacts; }
            else if (b is BlueprintAbility) { fact = Blank<Ability>(); into = unit.Abilities.RawFacts; }
            else if (b is BlueprintActivatableAbility) { fact = Blank<ActivatableAbility>(); into = unit.ActivatableAbilities.RawFacts; }
            else if (b is BlueprintAbilityResource) unit.Resources.Add(b, false);
            else continue;
            if (fact != null) { Put(fact, "Blueprint", b); into.Add(fact); }
            kinds++; if (!Names(CatalogReferences(unit), b)) missed.Add(KeyOf(b));
        }
        Check(kinds > 100 && missed.Count == 0, "C08A-3 each of the " + kinds + " blueprints a creature can hold is found on it alone: a mark, a ward, a share, a banner effect, a lent toggle or a pool" + (missed.Count == 0 ? "" : ", except " + string.Join(", ", missed.ToArray())));
        // The whole live check, as the player starts it: a benched, unmounted cavalier is found among the cross-scene characters.
        var benched = CatalogUnit(n.Human, "benched"); for (int i = 0; i < 2; i++) CatalogAdvance(benched, (BlueprintCharacterClass)Get(graph, "Class"), "Order of the Lion");
        var ally = CatalogUnit(n.Human, "ally"); var lent = Blank<Buff>(); Put(lent, "Blueprint", CatalogGraph(graph).Single(b => b is BlueprintBuff && KeyOf(b) == "Order.Paw.Ward.Will.Buff")); ally.Buffs.RawFacts.Add(lent);
        var player = Kingmaker.Game.Instance.Player; Put(player, "m_AllCharacters", new List<UnitEntityData> { benched.Unit, CatalogUnit(n.Human, "plain").Unit, ally.Unit });
        object companions = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { Recorder() });
        var found = (List<string>)K("KingmakerMountedCombat.Integration.MountedRemovalPreparation").GetMethods(F).Single(m => m.Name == "FindPermanentReferences" && m.IsStatic).Invoke(null, new object[] { Kingmaker.Game.Instance, companions });
        string reason = (string)Invoke(K("KingmakerMountedCombat.Integration.MountedRemovalPreparation"), "ReferenceReason", found);
        Check(found.Count > 8 && !found.Any(line => line.Contains("[plain]")) && reason.Contains("[benched] has Cavalier class levels; ") && reason.Contains("[ally] carries the KMC Cavalier effect or ability Order.Paw.Ward.Will.Buff; and " + (found.Count - 2) + " more, listed in the mod log") && reason.Contains("respec"), "C08A-3 removal is refused for a benched cavalier and an ally under his ward, no pair present, with one line for each and what to do: " + reason);
        var victim = CatalogUnit(n.Human, "victim"); var shaken = New<BlueprintBuff>("NativeShaken"); shaken.AssetGuid = "0000000000000000000000000000d001"; var cause = CatalogGraph(graph).OfType<BlueprintAbility>().First(); var afraid = Blank<Buff>();
        Put(afraid, "Blueprint", shaken); Put(afraid, "m_Context", new MechanicsContext(victim.Unit, victim, cause).CloneFor(shaken, victim)); victim.Buffs.RawFacts.Add(afraid);
        Check(CatalogReferences(victim).SequenceEqual(new[] { "carries an effect caused by the KMC Cavalier " + KeyOf(cause) }) && CatalogReferences(CatalogUnit(n.Human, "clean")).Length == 0,
            "C08A-3 a native effect a Cavalier ability caused is named by its cause; a character without Cavalier content has none");
    }
}
