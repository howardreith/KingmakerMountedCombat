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
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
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
using Kingmaker.UnitLogic.Mechanics;
using Newtonsoft.Json;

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
        ((IDisposable)service).Dispose(); Check(root.CharacterClasses.SequenceEqual(original), "C08A-2 an unload gives the list back too");
        object second = CatalogService(n); CatalogOffer(second); Check(ReferenceEquals(Get(second, "Graph"), graph) && offered(root.CharacterClasses), "C08A-2 a new service of the same process adopts the registered class and offers it again");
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
    static void CatalogAdvance(UnitDescriptor unit, BlueprintCharacterClass taken, string order)
    {
        var controller = CatalogLevel(unit, LevelUpState.CharBuildMode.LevelUp);
        if (!controller.SelectClass(taken, false)) throw new InvalidOperationException("refused " + names[taken]);
        controller.ApplyClassMechanics();
        for (FeatureSelectionState open; (open = controller.State.Selections.FirstOrDefault(s => !s.Selected && s.CanSelectAnything(controller.State, unit))) != null;)
            if (!controller.SelectFeature(open, open.Selection.Items.First(i => open.Selection.CanSelect(unit, controller.State, open, i) && (Title(open) != "Order" || Shown(i.Feature) == order)))) throw new InvalidOperationException("stuck at " + Title(open));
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
        Check(done && level.State.RemainingSelections() == 0 && sword.Contains("Mount: Horse") && !sword.Contains("Paw") && !sword.Contains("Dog") && sword.Contains("SkillLoreReligion") && !sword.Contains("SkillLoreNature"), "C08A-2 Order of the Sword instead: its own mount and skill, nothing of the Paw");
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
    static void CatalogTabs(Natives n, object graph)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); var own = (BlueprintFeatureSelection)Get(graph, "CombatSelection"); var unit = CatalogUnit(n.Human, "tabs");
        for (int i = 0; i < 6; i++) { CatalogAdvance(unit, n.Fighter, null); CatalogAdvance(unit, c, "Order of the Lion"); }
        BlueprintFeature fighterPick = unit.Progression.GetSelections(n.CombatPick, 6).Single(), cavalierPick = unit.Progression.GetSelections(own, 6).Single();
        List<string> fighter = CatalogTab(unit, n.Fighter, 6), cavalier = CatalogTab(unit, c, 6);
        Check(!ReferenceEquals(fighterPick, cavalierPick) && fighter.Contains(Shown(fighterPick)) && !fighter.Contains(Shown(cavalierPick)) && cavalier.Contains(Shown(cavalierPick)) && !cavalier.Contains(Shown(fighterPick)),
            "C08A-1 a fighter 6/cavalier 6: each class tab shows its own level 6 feat (" + string.Join(", ", fighter.ToArray()) + " / " + string.Join(", ", cavalier.ToArray()) + ")");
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
        var victim = CatalogUnit(n.Human, "victim"); var shaken = New<BlueprintBuff>("NativeShaken"); shaken.AssetGuid = "0000000000000000000000000000d001"; var cause = CatalogGraph(graph).OfType<BlueprintAbility>().First(); var afraid = Blank<Buff>();
        Put(afraid, "Blueprint", shaken); Put(afraid, "m_Context", new MechanicsContext(victim.Unit, victim, cause).CloneFor(shaken, victim)); victim.Buffs.RawFacts.Add(afraid);
        Check(CatalogReferences(victim).SequenceEqual(new[] { "carries an effect caused by the KMC Cavalier " + KeyOf(cause) }) && CatalogReferences(CatalogUnit(n.Human, "clean")).Length == 0,
            "C08A-3 a native effect a Cavalier ability caused is named by its cause; a character without Cavalier content has none");

        // Retrained: the native respec keeps the action bar's memory of what it placed. Only the abilities that are gone are forgotten.
        var retrained = CatalogUnit(n.Human, "retrained"); FieldInfo placed = typeof(UnitUISettings).GetField("m_AlreadyAutomaniclyAdded", F), toggled = typeof(UnitUISettings).GetField("m_ActivatableAbilityAlreadyAutomaniclyAdded", F);
        var mine = CatalogGraph(graph).OfType<BlueprintAbility>().ToArray(); var toggle = CatalogGraph(graph).OfType<BlueprintActivatableAbility>().First();
        placed.SetValue(retrained.UISettings, new List<BlueprintAbility>(mine) { n.Vanguard }); toggled.SetValue(retrained.UISettings, new List<BlueprintActivatableAbility> { toggle });
        var kept = Blank<Ability>(); Put(kept, "Blueprint", mine[0]); retrained.Abilities.RawFacts.Add(kept); Invoke(K("KingmakerMountedCombat.Integration.MountedRemovalPreparation"), "ForgetLostAbilities", retrained);
        Check(((List<BlueprintAbility>)placed.GetValue(retrained.UISettings)).SequenceEqual(new[] { mine[0], n.Vanguard }) && ((List<BlueprintActivatableAbility>)toggled.GetValue(retrained.UISettings)).Count == 0,
            "C08A-3 before the cleanup save the action bar forgets the Cavalier abilities a retrained character lost, and keeps what it has and what others gave");
    }
}
