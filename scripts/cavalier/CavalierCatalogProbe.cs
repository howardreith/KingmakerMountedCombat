using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Root;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Localization;
using Kingmaker.RuleSystem;
using Kingmaker.UI.Common;
using Kingmaker.UI.ServiceWindow.CharacterScreen;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Alignments;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;

// Cavalier Sprint 08A: the complete class through the genuine level-up of 2.1.7b. The compiled product registers its graph in a library of
// genuine native objects and offers the class in the genuine class list; the genuine LevelUpController, its actions, the progression data,
// feature collections, facts, resources and statistics then take every class and order path from level 1 to 20. What needs the engine is
// stubbed and named below (Catalog*): copying a component, the pet's unit, names, the DLC settings and the log. Offline evidence only.
public static partial class CavalierChassisProbe
{
    // ---- The expected class, transcribed from the charter ("Level contract" and "Shared rules for all six orders"). Nothing here is read
    // from the product.
    static readonly string[] CatalogOrders = { "Sword", "Lion", "Cockatrice", "Shroud", "Paw", "Flame" };
    static readonly Dictionary<int, string> CatalogBoth = new Dictionary<int, string> { { 1, "Challenge" }, { 3, "Cavalier's Charge" }, { 5, "Banner" }, { 11, "Mighty Charge" }, { 12, "Demanding Challenge" }, { 14, "Greater Banner" } };
    static readonly Dictionary<int, string> CatalogBase = new Dictionary<int, string> { { 1, "Tactician" }, { 9, "Greater Tactician" }, { 17, "Master Tactician" }, { 20, "Supreme Charge" } };
    static readonly Dictionary<int, string> CatalogGendarme = new Dictionary<int, string> { { 20, "Transfixing Charge" } };
    static readonly int[] CatalogBasePicks = { 6, 12, 18 }, CatalogGendarmePicks = { 1, 3, 6, 9, 12, 15, 18, 20 }, CatalogTeamworkPicks = { 1, 9, 17 };
    // The order's abilities at 2, 8 and 15, and its additional class skills.
    static readonly Dictionary<string, string[]> CatalogAbilities = new Dictionary<string, string[]>
    {
        { "Sword", new[] { "By My Honor", "Mounted Mastery", "Knight's Challenge" } }, { "Lion", new[] { "Lion's Call", "For the King", "Shield of the Liege" } },
        { "Cockatrice", new[] { "Braggart", "Steal Glory", "Moment of Triumph" } }, { "Shroud", new[] { "Spiritual Shield", "Destroyer of the Undead", "Stand Against Darkness" } },
        { "Paw", new[] { "Danger Ward", "Canine Ferocity", "Giant Slayer" } }, { "Flame", new[] { "Foolhardy Rush", "Daunting Success", "Blaze of Glory" } }
    };
    static readonly Dictionary<string, StatType[]> CatalogSkills = new Dictionary<string, StatType[]>
    {
        { "Sword", new[] { StatType.SkillKnowledgeWorld, StatType.SkillLoreReligion } }, { "Lion", new[] { StatType.SkillKnowledgeWorld } }, { "Cockatrice", new StatType[0] }, { "Shroud", new[] { StatType.SkillKnowledgeWorld, StatType.SkillLoreReligion } },
        { "Paw", new[] { StatType.SkillLoreNature } }, { "Flame", new[] { StatType.SkillKnowledgeWorld, StatType.SkillLoreNature } }
    };
    // Limited uses the charter gives an order: level, the ability's name, how many pools of one use.
    static readonly Dictionary<string, KeyValuePair<int, string>[]> CatalogUses = new Dictionary<string, KeyValuePair<int, string>[]>
    {
        { "Sword", new[] { Use(15, "Knight's Challenge") } }, { "Lion", new[] { Use(8, "For the King") } }, { "Cockatrice", new[] { Use(15, "Moment of Triumph") } }, { "Shroud", new KeyValuePair<int, string>[0] },
        { "Paw", new[] { Use(2, "Danger Ward: Fortitude"), Use(2, "Danger Ward: Reflex"), Use(2, "Danger Ward: Will") } }, { "Flame", new[] { Use(8, "Daunting Success"), Use(15, "Blaze of Glory") } }
    };
    static KeyValuePair<int, string> Use(int level, string name) { return new KeyValuePair<int, string>(level, name); }
    // Challenge 1 per day, one more at 4, 7, 10, 13, 16 and 19; Tactician 1 per day, one more at 5, 10, 15 and 20.
    static int CatalogChallenges(int level) { return new[] { 1, 4, 7, 10, 13, 16, 19 }.Count(at => at <= level); }
    static int CatalogTacticians(int level) { return new[] { 1, 5, 10, 15, 20 }.Count(at => at <= level); }

    // The cases of the Sprint 08B gate, which run in this world instead of these.
    static Action<Natives, object, object> publicCases = null;

    // ---- The engine boundary.
    static BlueprintRoot catalogRoot;
    static readonly List<string> catalogPets = new List<string>();
    public static bool CatalogRoot(ref BlueprintRoot __result) { __result = catalogRoot; return false; }
    // UnityEngine.Object.Instantiate copies a component for its fact; here the copy is a managed clone with its own empty lists. Only the
    // components that grant something are copied, and the mount's: what an ability does in play has its own gates.
    static readonly Type[] CatalogGrants = { typeof(AddFacts), typeof(AddClassSkill), typeof(AddFeatureOnApply), typeof(AddAbilityResources), typeof(AddProficiencies), typeof(AddPet) };
    // The native constructor calls CatalogComponents where it calls its own InitializeLogicInternal.
    public static IEnumerable<Harmony12.CodeInstruction> CatalogFact(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            var called = instruction.operand as MethodInfo;
            if (called != null && called.Name == "InitializeLogicInternal") instruction.operand = typeof(CavalierChassisProbe).GetMethod("CatalogComponents", F);
            yield return instruction;
        }
    }
    public static void CatalogComponents(Fact __instance, bool isPostLoad)
    {
        var components = new List<GameLogicComponent>();
        foreach (var source in __instance.Blueprint.ComponentsArray.OfType<GameLogicComponent>().Where(c => CatalogGrants.Any(type => type.IsInstanceOfType(c)) || c.GetType().Name == "CavalierSuppliedFeat"))
        {
            var copy = (GameLogicComponent)typeof(object).GetMethod("MemberwiseClone", F).Invoke(source, null);
            for (Type type = copy.GetType(); type != typeof(object); type = type.BaseType)
                foreach (var list in type.GetFields(F | BindingFlags.DeclaredOnly).Where(f => !f.IsStatic && f.FieldType.IsGenericType && f.FieldType.GetGenericTypeDefinition() == typeof(List<>) && f.GetValue(copy) == null))
                    list.SetValue(copy, Activator.CreateInstance(list.FieldType));
            names[copy] = names[source]; copy.Fact = __instance;
            var owned = copy as OwnedGameLogicComponent<UnitDescriptor>; if (owned != null) owned.Owner = ((OwnedFact<UnitDescriptor>)__instance).Owner;
            components.Add(copy);
        }
        Put(__instance, "m_Components", components);
    }
    // The companion's own unit: which one was granted is recorded.
    public static bool CatalogPet(AddPet __instance) { if (!__instance.IsReapplying) catalogPets.Add(names[__instance.Pet]); return false; }

    // The refresh of every feature at the end of a level is left out, except where a case asks for the game's own.
    static bool catalogReapply;
    public static bool CatalogReapply() { return catalogReapply; }
    // What the game's own refresh asks of the animal: its further levels, and a new animal where it finds none.
    static readonly List<string> catalogLevels = new List<string>(), catalogSpawns = new List<string>();
    public static bool CatalogPetLevels(UnitDescriptor unit, int levels) { catalogLevels.Add(unit.Unit.UniqueId + " +" + levels); Put(unit.Progression, "CharacterLevel", unit.Progression.CharacterLevel + levels); return false; }
    public static bool CatalogSpawn(Kingmaker.Controllers.EntityCreationController __instance, BlueprintUnit unit, ref UnitEntityData __result)
    {
        catalogSpawns.Add(names[unit]); __result = Entity(CatalogUnit(null, "spawned"), "spawned-" + catalogSpawns.Count); Put(__result.Descriptor, "Blueprint", unit); Put(__result, "HoldingState", null);
        ((List<Kingmaker.Controllers.EntityCreationController.CreateEntry>)Get(__instance, "m_ToCreate")).Add(Queued(__result)); return false;
    }

    static UnitDescriptor CatalogUnit(BlueprintRace race, string id, params BlueprintFact[] facts)
    {
        UnitDescriptor unit = Unit(race, false, null, 0, facts); UnitEntityData entity = Entity(unit, id);
        Put(unit, "Stats", new CharacterStats(unit)); Put(unit, "Buffs", new BuffCollection(unit)); Put(unit, "Abilities", new AbilityCollection(unit)); Put(unit, "ActivatableAbilities", new ActivatableAbilityCollection(unit));
        Put(unit, "State", Blank<UnitState>()); Put(unit, "m_Parts", new UnitPartsManager(unit)); Put(unit, "Resources", new UnitAbilityResourceCollection(unit));
        Put(unit.Resources, "m_Resources", new Dictionary<BlueprintScriptableObject, UnitAbilityResource>());
        var alignment = new UnitAlignment(unit); alignment.Initialize(Kingmaker.Enums.Alignment.TrueNeutral); Put(unit, "Alignment", alignment);
        Put(unit, "m_Spellbooks", new Dictionary<BlueprintSpellbook, Spellbook>()); Put(unit, "Blueprint", New<BlueprintUnit>(id)); Put(unit, "UISettings", new UnitUISettings()); Put(unit, "Proficiencies", new UnitProficiency());
        Put(unit.Progression, "Owner", unit);
        foreach (var map in new[] { "m_Selections", "m_Progressions", "ClassSkills", "m_LevelPlans" }) { var field = typeof(UnitProgressionData).GetField(map, F); field.SetValue(unit.Progression, Activator.CreateInstance(field.FieldType)); }
        Put(entity, "m_IsInGame", true);
        foreach (ModifiableValueAttributeStat stat in unit.Stats.Attributes) stat.BaseValue = 10;
        unit.Stats.SkillMobility.BaseValue = 1;
        return unit;
    }

    static LevelUpController CatalogLevel(UnitDescriptor unit, LevelUpState.CharBuildMode mode)
    {
        var controller = Blank<LevelUpController>();
        Put(controller, "Unit", unit); Put(controller, "Preview", unit); Put(controller, "AutoCommit", true); Put(controller, "LevelUpActions", new List<ILevelUpAction>()); Put(controller, "m_ApplyingPlan", new Kingmaker.Utility.CountingGuard());
        FieldInfo late = typeof(LevelUpController).GetField("<UpdateCommandOnLateUpdate>k__BackingField", F); late.SetValue(controller, Activator.CreateInstance(late.FieldType, true));
        controller.State = new LevelUpState(unit, mode);
        return controller;
    }

    // ---- What the player sees.
    static Dictionary<string, string> catalogText;
    static string Key(object fact, string field) { var text = (LocalizedString)typeof(BlueprintUnitFact).GetField(field, F).GetValue(fact); return text == null ? null : text.Key; }
    static string TextOf(string key) { string text; return key != null && catalogText.TryGetValue(key, out text) ? text : null; }
    // A Cavalier fact by its displayed English name, a native one by its object's name.
    static string Shown(BlueprintScriptableObject blueprint) { string name = blueprint is BlueprintUnitFact ? TextOf(Key(blueprint, "m_DisplayName")) : null; string native; return name ?? (names.TryGetValue(blueprint, out native) ? native : "?"); }

    sealed class CatalogWalk
    {
        public string Path, Order, Animal; public bool Gendarme, Unfinished; public UnitDescriptor Unit; public List<string> Wrong = new List<string>(); public int Records;
        public string Name { get { return Path + " " + Order + (Animal == null ? "" : " " + Animal); } } public string Mount { get { return Animal ?? (Order == "Paw" ? "Riding Dog" : "Horse"); } }
    }

    // One level through the native level-up: the class, the archetype at 1, the class mechanics, then every open choice until none is left.
    static LevelUpController CatalogTake(CatalogWalk walk, object graph, int level, Dictionary<string, int> choices)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); var controller = CatalogLevel(walk.Unit, LevelUpState.CharBuildMode.LevelUp);
        Action<bool, string> need = (ok, text) => { if (!ok) walk.Wrong.Add("level " + level + ": " + text); };
        need(catalogRoot.Progression.CharacterClasses.Count(x => x.IsDlcAvailable() && ReferenceEquals(x, c) && x.MeetsPrerequisites(walk.Unit, controller.State)) == 1, "the class is offered once");
        need(controller.SelectClass(c, false), "the class can be taken");
        if (level == 1 && walk.Gendarme) need(controller.AddArchetype((BlueprintArchetype)Get(graph, "Gendarme")), "the archetype can be taken");
        controller.ApplyClassMechanics();
        for (int guard = 0; guard < 40; guard++)
        {
            var open = controller.State.Selections.FirstOrDefault(s => !s.Selected && s.CanSelectAnything(controller.State, walk.Unit));
            if (open == null) break;
            string title = Shown((BlueprintScriptableObject)open.Selection);
            var legal = open.Selection.ExtractSelectionItems(walk.Unit, walk.Unit).Where(i => open.Selection.CanSelect(walk.Unit, controller.State, open, i)).ToArray();
            int had; choices.TryGetValue(title, out had); choices[title] = had + 1;
            need(open.Level == level, title + " is filed under class level " + open.Level);
            if (legal.Length == 0) { need(false, title + " has nothing to choose"); break; }
            var pick = ReferenceEquals(open.Selection, Get(graph, "OrderSelection")) ? legal.SingleOrDefault(i => Shown(i.Feature) == "Order of the " + walk.Order) : title.StartsWith("Mount") ? legal.SingleOrDefault(i => Shown(i.Feature) == "Mount: " + walk.Mount) : legal[0];
            if (pick == null) { need(false, "Order of the " + walk.Order + ", " + walk.Mount + " cannot be chosen"); break; }
            if (title.StartsWith("Mount")) need(legal.Length == 11 && Animals.All(row => legal.Count(i => Shown(i.Feature) == "Mount: " + row[1] && i.Feature.AssetGuid == row[4] && i.Feature.ComponentsArray.OfType<AddPet>().Single().Pet.AssetGuid == row[3]) == 1), "the eleven legal mounts, offered: " + string.Join(", ", legal.Select(i => Shown(i.Feature)).ToArray()));
            if (!controller.SelectFeature(open, pick)) { need(false, title + " refuses " + Shown(pick.Feature)); break; }
        }
        need(controller.State.RemainingSelections() == 0 && controller.State.Selections.All(s => s.Selected), "every choice is made: " + string.Join(", ", controller.State.Selections.Where(s => !s.Selected).Select(s => Shown((BlueprintScriptableObject)s.Selection)).ToArray()));
        return controller;
    }

    // The selections themselves are facts too, natively: the choices cover them.
    static string[] CatalogFacts(UnitDescriptor unit) { return unit.Progression.Features.Enumerable.Where(f => !f.Blueprint.HideInUI && !(f.Blueprint is BlueprintRace) && !(f.Blueprint is BlueprintFeatureSelection)).Select(f => Shown(f.Blueprint)).ToArray(); }

    static void CatalogPath(CatalogWalk walk, Natives n, object graph)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); var feats = new HashSet<string>(n.CombatPick.AllFeatures.Select(Shown)); var teamwork = new HashSet<string>(n.Teamwork.Select(Shown)); var mounted = new HashSet<string>(n.MountedFeats.Select(Shown));
        walk.Unit = CatalogUnit(walk.Order == "Paw" ? n.Halfling : n.Human, "catalog-" + walk.Path + "-" + walk.Order); catalogPets.Clear();
        string[] owned = new string[0];
        for (int level = 1; level <= 20; level++)
        {
            Action<bool, string> need = (ok, text) => { if (!ok) walk.Wrong.Add("level " + level + ": " + text); };
            var choices = new Dictionary<string, int>(); var uses = walk.Unit.Resources.PersistantResources.ToDictionary(p => p.Blueprint, p => p.Amount);
            CatalogTake(walk, graph, level, choices);
            string[] now = CatalogFacts(walk.Unit); var gained = new List<string>(now); foreach (string old in owned) gained.Remove(old); owned = now;

            // The choices of this level.
            int combat = (walk.Gendarme ? CatalogGendarmePicks : CatalogBasePicks).Contains(level) ? 1 : 0, shared = !walk.Gendarme && CatalogTeamworkPicks.Contains(level) ? 1 : 0, bonus = level == 8 && (walk.Order == "Sword" || walk.Order == "Paw") ? 1 : 0;
            var expectedChoices = new List<string>();
            if (level == 1) { expectedChoices.Add("Order"); expectedChoices.Add(walk.Order == "Paw" ? "Mount (Order of the Paw)" : "Mount"); }
            if (combat > 0) expectedChoices.Add("Bonus Combat Feat");
            if (shared > 0) expectedChoices.Add("Tactician Teamwork Feat");
            if (bonus > 0) expectedChoices.Add("Bonus Mounted Feat");
            if (level == 2 && walk.Order == "Sword") { expectedChoices.Add("By My Honor: Alignment"); expectedChoices.Add("By My Honor: Saving Throw"); }
            string chosen = string.Join(", ", choices.SelectMany(p => Enumerable.Repeat(p.Key, p.Value)).OrderBy(x => x, StringComparer.Ordinal).ToArray());
            need(chosen == string.Join(", ", expectedChoices.OrderBy(x => x, StringComparer.Ordinal).ToArray()), "choices " + chosen);

            // The features of this level, by the names the player reads.
            var expected = new List<string>(); string feature;
            if (CatalogBoth.TryGetValue(level, out feature)) expected.Add(feature);
            if ((walk.Gendarme ? CatalogGendarme : CatalogBase).TryGetValue(level, out feature)) expected.Add(feature);
            if (level == 1) { expected.Add("Cavalier"); expected.Add("Cavalier Proficiencies"); expected.AddRange(new[] { n.Simple, n.Martial, n.Light, n.Medium, n.Heavy, n.Shields }.Select(Shown)); expected.Add("Order of the " + walk.Order); expected.Add("Mount"); expected.Add("Mount: " + walk.Mount); }
            if (!walk.Unfinished && (level == 2 || level == 8 || level == 15)) expected.Add(CatalogAbilities[walk.Order][level == 2 ? 0 : level == 8 ? 1 : 2]);
            foreach (string name in expected) need(gained.Remove(name), name + " is not gained");
            for (int i = 0; i < combat + bonus; i++) { string feat = gained.FirstOrDefault(g => feats.Contains(g) && (i < combat || mounted.Contains(g))); need(feat != null, "no combat feat gained"); if (feat != null) gained.Remove(feat); }
            if (shared > 0) { string feat = gained.FirstOrDefault(teamwork.Contains); need(feat != null, "no teamwork feat gained"); if (feat != null) gained.Remove(feat); }
            // What is left is the order's own Challenge modifier at 1, the Sword's two vows at 2, and the choices themselves.
            if (level == 1 && !walk.Unfinished) { string modifier = gained.SingleOrDefault(g => g != "Challenge" && g.Contains("Challenge")); need(modifier != null, "no Challenge modifier of the order"); gained.Remove(modifier); }
            if (level == 2 && walk.Order == "Sword") need(gained.RemoveAll(g => g.StartsWith("By My Honor: ")) == 2, "the vow's alignment and saving throw");
            if (level == 2 && walk.Order == "Cockatrice") need(gained.Remove("DazzlingDisplayFeature"), "Dazzling Display as a bonus feat");
            need(gained.Count == 0, "also gained " + string.Join(", ", gained.ToArray()));
            need(now.GroupBy(x => x).All(g => g.Count() == 1), "held twice: " + string.Join(", ", now.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToArray()));

            // Numbers: base attack bonus, saves, class levels, the one archetype, skills, the mount's rank and every pool.
            var stats = walk.Unit.Stats; ClassData data = walk.Unit.Progression.Classes.Single();
            need(ReferenceEquals(data.CharacterClass, c) && data.Level == level && data.Archetypes.Count == (walk.Gendarme ? 1 : 0) && walk.Unit.Progression.CharacterLevel == level, "one class entry, its level and its archetype");
            need(stats.BaseAttackBonus.BaseValue == level && stats.SaveFortitude.BaseValue == 2 + level / 2 && stats.SaveReflex.BaseValue == level / 3 && stats.SaveWill.BaseValue == level / 3, "base attack bonus and saves");
            var skills = new[] { StatType.SkillAthletics, StatType.SkillMobility, StatType.SkillPersuasion }.Concat(CatalogSkills[walk.Order]).ToArray();
            need(StatTypeHelper.Skills.All(s => (bool)stats.GetStat<ModifiableValueSkill>(s).ClassSkill == skills.Contains(s)), "class skills " + string.Join(",", StatTypeHelper.Skills.Where(s => (bool)stats.GetStat<ModifiableValueSkill>(s).ClassSkill).Select(s => s.ToString()).ToArray()));
            need(walk.Unit.Progression.Features.GetRank(n.LevelRank) == level && catalogPets.Count == 1 && catalogPets[0] == names[((BlueprintFeature)n.ById[Animals.Single(row => row[1] == walk.Mount)[4]]).ComponentsArray.OfType<AddPet>().Single().Pet], "one " + walk.Mount + " at rank " + level);
            var pools = walk.Unit.Resources.PersistantResources.Select(r => r.Blueprint).Cast<BlueprintAbilityResource>().ToDictionary(r => r, r => r.GetMaxAmount(walk.Unit));
            // A new pool starts full; a level alone refills nothing; a rest fills it to the new maximum.
            foreach (var pool in walk.Unit.Resources.PersistantResources)
            {
                int had; need(pool.Amount == (uses.TryGetValue(pool.Blueprint, out had) ? had : pool.GetMaxAmount(walk.Unit)), "the pool " + TextOf(((BlueprintAbilityResource)pool.Blueprint).LocalizedName.Key) + " holds " + pool.Amount);
                walk.Unit.Resources.Restore(pool.Blueprint); need(pool.Amount == pool.GetMaxAmount(walk.Unit), "the pool is not full after a rest");
            }
            var counts = pools.Select(p => TextOf(p.Key.LocalizedName == null ? null : p.Key.LocalizedName.Key) + "=" + p.Value).ToList();
            need(counts.Remove("Challenge=" + CatalogChallenges(level)), "Challenge uses, pools " + string.Join(", ", counts.ToArray()));
            if (!walk.Gendarme) need(counts.Remove("Tactician=" + CatalogTacticians(level)), "Tactician uses");
            foreach (var use in CatalogUses[walk.Order].Where(u => !walk.Unfinished && u.Key <= level)) need(counts.Remove(use.Value + "=1"), "one use of " + use.Value);
            // Foolhardy Rush works once in each combat: the charter names no pool, an order may keep one.
            if (walk.Order == "Flame" && level >= 2) counts.Remove("Foolhardy Rush=1");
            need(counts.Count == 0, "other pools " + string.Join(", ", counts.ToArray()));
            walk.Records++;
        }
    }

    // ---- Identities (C08A-2): the ones main already has, each once, derived from its key, and none shared with another product blueprint.
    static void CatalogIdentities(object graph, string[] prior)
    {
        Type ids = K("KingmakerMountedCombat.Domain.CavalierBlueprintIds");
        var rows = ((IEnumerable)Get(ids, "All")).Cast<object>().Select(id => new { Key = (string)Get(id, "Key"), Guid = (string)Get(id, "Guid"), Active = (bool)Get(id, "Active") }).ToArray();
        Check(rows.Select(x => x.Key).Distinct().Count() == rows.Length && rows.Select(x => x.Guid).Distinct().Count() == rows.Length && rows.All(x => x.Guid == (string)Invoke(ids, "Derive", x.Key)), "C08A-2 " + rows.Length + " identities, each key and GUID once, each derived from its key");
        var wrong = new List<string>();
        foreach (string line in prior)
        {
            string[] part = line.Split('='); string[] name = part[0].Split(':');
            string now = name[0] == "Cavalier" ? rows.Where(x => x.Key == name[1]).Select(x => x.Guid).SingleOrDefault() :
                kmc.GetTypes().Where(t => t.Name == name[0]).Select(t => t.GetField(name[1], F)).Where(f => f != null && f.IsLiteral).Select(f => (string)f.GetRawConstantValue()).SingleOrDefault();
            if (now != part[1]) wrong.Add(part[0] + " was " + part[1] + ", is " + (now ?? "missing"));
        }
        Check(prior.Length > 150 && wrong.Count == 0, "C08A-2 all " + prior.Length + " earlier Mounted Combat identities are unchanged" + (wrong.Count == 0 ? "" : ": " + string.Join("; ", wrong.ToArray())));
        var registered = CatalogGraph(graph).Select(b => b.AssetGuid).ToArray(); var guarded = (string[])Get(K("KingmakerMountedCombat.Integration.MountedRemovalPreparation"), "RegisteredBlueprintGuids");
        Check(registered.Distinct().Count() == registered.Length && registered.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(rows.Where(x => x.Active && !x.Key.StartsWith("FavoredClass.")).Select(x => x.Guid).OrderBy(x => x, StringComparer.Ordinal)) && registered.All(guarded.Contains) && guarded.Distinct().Count() == guarded.Length,
            "C08A-2 the graph registers exactly the active identities (without another mod's favored classes, neither of theirs), each once, and the removal guard's archive scan knows every one");
        string[] own = { "KingmakerMountedCombat", "Assembly-CSharp", "Assembly-CSharp-firstpass", "0Harmony12", "UnityModManager", "mscorlib", "netstandard", "Newtonsoft.Json" };
        string[] foreign = kmc.GetReferencedAssemblies().Select(a => a.Name).Where(a => !own.Contains(a) && !a.StartsWith("System") && !a.StartsWith("UnityEngine")).ToArray();
        Check(foreign.Length == 0, "C08A-2 no reference to an optional mod; this library holds none and the class registers" + (foreign.Length == 0 ? "" : ": " + string.Join(", ", foreign)));
    }

    // ---- What every visible blueprint shows, and that nothing registered, pooled, selectable or written is dead (C08A-1).
    static void CatalogPresentation(Natives n, object graph, string dump)
    {
        var all = CatalogGraph(graph).ToArray(); var reached = new HashSet<object>(); var keys = new HashSet<string>(); var uses = new Dictionary<object, List<object>>();
        CatalogReach(Get(graph, "Class"), null, reached, keys, uses);
        var wrong = new List<string>(); Action<bool, BlueprintScriptableObject, string> need = (ok, b, text) => { if (!ok) wrong.Add(names[b] + " " + text); };
        Func<BlueprintScriptableObject, LocalizedString, bool> written = (b, text) => text != null && (keys.Add(text.Key) || true) && (!text.Key.StartsWith("KMC.") ? text.Key.Length > 0 : !string.IsNullOrEmpty(TextOf(text.Key)));
        foreach (var b in all)
        {
            need(reached.Contains(b), b, "is registered but nothing of the class refers to it");
            var fact = b as BlueprintUnitFact; var ability = b as BlueprintAbility; var feature = b as BlueprintFeature; var pool = b as BlueprintAbilityResource;
            if (fact != null)
            {
                var name = (LocalizedString)typeof(BlueprintUnitFact).GetField("m_DisplayName", F).GetValue(fact); var text = (LocalizedString)typeof(BlueprintUnitFact).GetField("m_Description", F).GetValue(fact);
                need(written(b, name), b, "has no name"); need(written(b, text), b, "has no description");
                bool unfinishedOrder = unfinished.Any(order => ReferenceEquals(((IDictionary)Get(graph, "Orders"))[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), order)], fact));
                need(!ReferenceEquals(fact.Icon, null) || unfinishedOrder, b, "has no icon");
            }
            if (feature != null) need(feature.IsClassFeature && feature.Ranks == 1, b, "is not a rank 1 class feature");
            if (ability != null)
            {
                need(written(b, ability.LocalizedDuration) && written(b, ability.LocalizedSavingThrow), b, "lacks its duration or saving throw line");
                need(ability.Type == AbilityType.Extraordinary && !ability.Hidden && !ability.ActionBarAutoFillIgnored, b, "does not join the class abilities of the action bar");
            }
            if (pool != null)
            {
                need(written(b, pool.LocalizedName) && written(b, pool.LocalizedDescription) && !ReferenceEquals(Get(pool, "m_Icon"), null), b, "has no name, description or icon");
                List<object> by; uses.TryGetValue(pool, out by); by = by ?? new List<object>();
                need(by.Count(x => x is AddAbilityResources) == 1, b, "is held by " + by.Count(x => x is AddAbilityResources) + " features"); need(by.Any(x => !(x is AddAbilityResources)), b, "is an orphan: nothing spends it");
            }
            var selection = b as BlueprintFeatureSelection;
            if (selection != null)
            {
                var items = ((IFeatureSelection)selection).Items == null ? new BlueprintFeature[0] : selection.AllFeatures;
                need(items.Length > 0 && items.All(i => !ReferenceEquals(i, null) && n.ById.ContainsKey(i.AssetGuid)) && items.Distinct().Count() == items.Length && !selection.IgnorePrerequisites, b, "is a dead selector, or repeats or misses an option");
            }
        }
        var c = (BlueprintCharacterClass)Get(graph, "Class"); var gendarme = (BlueprintArchetype)Get(graph, "Gendarme");
        need(written(c, c.LocalizedName) && written(c, c.LocalizedDescription) && !ReferenceEquals(c.Icon, null), c, "has no name, description or icon"); need(written(gendarme, gendarme.LocalizedName) && written(gendarme, gendarme.LocalizedDescription) && !ReferenceEquals(gendarme.Icon, null), gendarme, "has no name, description or icon");
        Check(wrong.Count == 0, "C08A-1 every one of the " + all.Length + " registered blueprints is in use, and every feature, ability, toggle, effect, choice and pool has a name, a description and an icon" + (wrong.Count == 0 ? "" : ": " + string.Join("; ", wrong.Take(12).ToArray())));

        var bad = new List<string>();
        foreach (var pair in catalogText)
        {
            if (string.IsNullOrEmpty(pair.Value) || pair.Value.Trim() != pair.Value || pair.Value.Contains("  ")) bad.Add(pair.Key + " is blank or badly spaced");
            if (System.Text.RegularExpressions.Regex.IsMatch(pair.Value, @"later version|under construction|not yet|placeholder|TODO|TBD|lorem|\bKMC\b|Wrath|Pounce|revision", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) bad.Add(pair.Key + " is a placeholder or names the mod");
            if (System.Text.RegularExpressions.Regex.IsMatch(pair.Value, @"armour|honour|colour|favour|defence|manoeuvre|centre\b|\w+ise\b(?<!otherwise|raise|exercise|rise|wise|noise|surprise|promise|premise|precise|advise)", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) bad.Add(pair.Key + " is not American spelling");
            if (pair.Value.Any(x => x > 126)) bad.Add(pair.Key + " is not plain text");
            if (pair.Key.EndsWith(".Description") && !pair.Value.EndsWith(".")) bad.Add(pair.Key + " is not a sentence");
            // The favored class entry is shown only beside the mod whose lists it stands in (CatalogFavored).
            // An animal's descriptions differ with its loaded sizes: one of them is shown, and which one is checked on its own (MC-7).
            string animal = Animals.Select(row => "KMC.Cavalier.Bond." + row[0] + ".Description").FirstOrDefault(start => pair.Key == start || pair.Key.StartsWith(start + "."));
            if (!keys.Contains(pair.Key) && !(animal != null && keys.Any(k => k == animal || k.StartsWith(animal + "."))) && pair.Key != "KMC.Cavalier.FavoredClass.Name" && !unfinished.Any(order => pair.Key.Contains("." + order + "."))) bad.Add(pair.Key + " is shown nowhere");
            // Every localized text with a brace goes through the game's template engine first.
            if (Kingmaker.TextTools.TextTemplateEngine.Process(pair.Value) != pair.Value) bad.Add(pair.Key + " is changed by the game's text templates");
        }
        foreach (string key in keys.Where(k => k.StartsWith("KMC.") && TextOf(k) == null)) bad.Add(key + " has no text");
        Check(bad.Count == 0, "C08A-1 all " + catalogText.Count + " texts are written, shown somewhere, American English and no placeholder" + (bad.Count == 0 ? "" : ": " + string.Join("; ", bad.Take(12).ToArray())));

        // The localization fallback: a translation keeps its own text, every other key falls back to English, also in a pack loaded later.
        FieldInfo packField = typeof(LocalizationManager).GetField("CurrentPack", F); object heldPack = packField.GetValue(null);
        try
        {
            object service = NewService(false);
            foreach (string translated in new[] { "KMC.Cavalier.Name", null })
            {
                var pack = new LocalizationPack(); if (translated != null) pack.Strings.Add(translated, "Ritter"); packField.SetValue(null, pack);
                bool filled = (bool)InvokeOn(service, "EnsureLocalization") && catalogText.All(p => pack.Strings[p.Key] == (p.Key == translated ? "Ritter" : p.Value)) && pack.GetText(c.LocalizedName.Key) == (translated != null ? "Ritter" : "Cavalier");
                Check(filled, "C08A-1 a language " + (translated != null ? "with one translated text keeps it and shows the rest in English" : "loaded later shows every text in English"));
            }
        }
        finally { packField.SetValue(null, heldPack); }

        // The borrowed icons exist in the game: each donor the product names has one in the native blueprint dump, when the lab has the dump.
        var donors = kmc.GetTypes().Where(t => t.Namespace == "KingmakerMountedCombat.Integration" && t.Name.StartsWith("Cavalier")).SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .Where(f => f.Name.EndsWith("IconGuid") || f.Name.EndsWith("IconGuids") || f.Name == "IconDonorGuid" || f.Name == "VanguardBaseGuid" || f.Name == "MartialWeaponsGuid" || f.Name == "DazzlingDisplayGuid" || f.Name == "DemoralizeGuid")
            .SelectMany(f => { object value = f.GetValue(null); return value as string[] ?? new[] { (string)value }; })).Distinct().ToArray();
        if (string.IsNullOrEmpty(dump) || !System.IO.Directory.Exists(dump)) Console.WriteLine("NOT CHECKED the icon donors against the native blueprint dump: no dump on this machine");
        else
        {
            string[] effects = CatalogFxDonors(); var files = new HashSet<string>(donors.Concat(effects)); var found = new Dictionary<string, bool>(); var showing = new HashSet<string>();
            foreach (string path in System.IO.Directory.EnumerateFiles(dump, "*.json", System.IO.SearchOption.AllDirectories))
            {
                string[] parts = System.IO.Path.GetFileName(path).Split('.'); string guid = parts.Length > 2 ? parts[parts.Length - 2] : "";
                if (!files.Contains(guid)) continue;
                string made = System.IO.File.ReadAllText(path); found[guid] = made.Contains("\"m_Icon\": {");
                if (System.Text.RegularExpressions.Regex.IsMatch(made, "\"(FxOnStart|PrefabLink)\": \"Resource:[0-9a-f]{32}:")) showing.Add(guid);
            }
            string[] dark = effects.Where(d => !showing.Contains(d)).ToArray();
            Check(effects.Length == 8 && dark.Length == 0, "alpha.3 D2 all " + effects.Length + " native effect donors exist in 2.1.7b and show an effect" + (dark.Length == 0 ? "" : ", except " + string.Join(", ", dark)));
            string[] none = donors.Where(d => !found.ContainsKey(d) || !found[d]).ToArray();
            Check(donors.Length > 15 && none.Length == 0, "C08A-1 all " + donors.Length + " native icon donors exist in 2.1.7b and have an icon" + (none.Length == 0 ? "" : ", except " + string.Join(", ", none)));
        }
    }
    // ---- What the player sees of each active ability: a gesture, and effects borrowed from native facts.
    static void CatalogLooks(object graph)
    {
        Type ids = K("KingmakerMountedCombat.Domain.CavalierBlueprintIds");
        Func<PrefabLink, string> fx = link => ReferenceEquals(link, null) || string.IsNullOrEmpty(link.AssetId) ? "none" : link.AssetId;
        Func<BlueprintScriptableObject, string> look = made =>
        {
            var buff = made as BlueprintBuff; if (!ReferenceEquals(buff, null)) return fx(buff.FxOnStart) + (fx(buff.FxOnRemove) == "none" ? "" : " and an end");
            var ability = (BlueprintAbility)made; var spawns = ability.ComponentsArray.OfType<AbilitySpawnFx>().ToArray();
            // A swift or free action acts in its first frame; only the fast gesture shows beside it.
            return (ability.ActionType == Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard || ability.HasFastAnimation ? "" : "unseen ") + ability.Animation + string.Join("", spawns.Select(s => " " + s.Time + " " + s.Anchor + " " + fx(s.PrefabLink)).ToArray());
        };
        var expected = new Dictionary<string, string>();
        foreach (string key in new[] { "Challenge.Ability", "Order.Sword.KnightsAbility", "Order.Flame.ContinueAbility" }) expected[key] = "Point OnStart ClickedTarget fx-Challenge/FlashFxGuid";
        expected["Challenge.Buff"] = "fx-Challenge/MarkFxGuid";
        foreach (string key in (string[])Get(K("KingmakerMountedCombat.Domain.CavalierTacticianFeats"), "Keys"))
        {
            expected["Tactician." + key + ".Standard"] = expected["Tactician." + key + ".Swift"] = "Omni OnStart Caster fx-Tactician/ShareFxGuid-Caster";
            expected["Tactician." + key + ".Buff"] = "fx-Tactician/ShareFxGuid-SelectedTarget";
        }
        expected["Tactician.Ability"] = expected["Tactician.SwiftAbility"] = expected["Order.Paw.Ward.Ability"] = expected["Order.Flame.BlazeAbility"] = expected["Order.Cockatrice.TriumphAbility"] = "Omni";
        expected["Order.Lion.Call.Ability"] = "Omni OnStart Caster fx-Lion/CallFxGuid-Caster"; expected["Order.Lion.Call.Buff"] = "fx-Lion/CallFxGuid-SelectedTarget";
        expected["Order.Lion.King.Ability"] = "Self"; expected["Order.Lion.King.Buff"] = "fx-Lion/KingFxGuid";
        expected["Order.Cockatrice.TriumphBuff"] = "fx-Cockatrice/TriumphFxGuid"; expected["Order.Flame.BlazeBuff"] = "fx-Flame/BlazeFxGuid";
        foreach (string save in new[] { "Fortitude", "Reflex", "Will" }) { expected["Order.Paw.Ward." + save + ".Ability"] = "Omni"; expected["Order.Paw.Ward." + save + ".Buff"] = "fx-Paw/WardFxGuid-SelectedTarget"; }
        var byGuid = expected.ToDictionary(p => (string)Invoke(ids, "Guid", p.Key), p => p);
        Func<object, string[]> wrong = made => byGuid.Where(p => look(CatalogGraph(made).Single(b => b.AssetGuid == p.Key)) != p.Value.Value).Select(p => p.Value.Key + " shows " + look(CatalogGraph(made).Single(b => b.AssetGuid == p.Key))).ToArray();
        string display = (string)Invoke(ids, "Guid", "Order.Cockatrice.DisplayAbility"); string[] differ = wrong(graph);
        var others = CatalogGraph(graph).Where(b => b is BlueprintAbility && b.AssetGuid != display && !byGuid.ContainsKey(b.AssetGuid)).Select(b => names[b]).ToArray();
        Check(differ.Length == 0 && others.Length == 0, "alpha.3 D2 each active ability has its gesture and its borrowed effect (Dazzling Display keeps the native one's)" + (differ.Length + others.Length == 0 ? "" : ": " + string.Join("; ", differ.Concat(others).ToArray())));
        string[] unloaded = CatalogGraph(graph).OfType<BlueprintBuff>().Where(b => fx(b.FxOnStart) != "none" && !b.ResourceAssetIds.SequenceEqual(new[] { b.FxOnStart.AssetId })).Select(b => names[b]).ToArray();
        Check(unloaded.Length == 0, "alpha.3 D2 each shown buff names its effect for the engine to load ahead" + (unloaded.Length == 0 ? "" : ": " + string.Join("; ", unloaded)));

        CatalogGestures(graph);

        // The game without any of the donors, and one whose donors show nothing.
        string[] donors = CatalogFxDonors();
        foreach (bool gone in new[] { true, false })
        {
            Natives bare = CatalogNatives(); object heldAnimal = rootAnimalOverride; rootAnimalOverride = bare.Animal;
            foreach (string donor in donors)
                if (gone) { bare.All.Remove(bare.ById[donor]); bare.ById.Remove(donor); }
                else { var buff = bare.ById[donor] as BlueprintBuff; if (ReferenceEquals(buff, null)) bare.ById[donor].ComponentsArray = new BlueprintComponent[0]; else buff.FxOnStart = null; }
            object plain = Register(bare.ById, bare.All); rootAnimalOverride = heldAnimal;
            var warnings = (List<string>)Get(plain, "Warnings"); var left = CatalogGraph(plain).ToArray();
            string[] shown = left.Where(b => b.AssetGuid != display && (b is BlueprintAbility && (((BlueprintAbility)b).ResourceAssetIds.Length > 0 || b.ComponentsArray.OfType<AbilitySpawnFx>().Any(s => fx(s.PrefabLink) != "none")) ||
                b is BlueprintBuff && (fx(((BlueprintBuff)b).FxOnStart) != "none" || ((BlueprintBuff)b).ResourceAssetIds.Length > 0))).Select(b => names[b]).ToArray();
            Check(donors.Length == 8 && left.Length == CatalogGraph(graph).Count() && shown.Length == 0 && donors.All(d => warnings.Any(w => w.Contains(d) && w.Contains("no effect to borrow"))),
                "alpha.3 D2 with every effect donor " + (gone ? "missing" : "empty") + " the whole class registers without the effects and reports each" + (shown.Length == 0 ? "" : ": " + string.Join("; ", shown)));
        }
    }
    // The gesture a command shows is its own field, not its blueprint's: the native Init leaves it at the touch (0) on a swift or free command.
    // The product's own postfix runs here on commands as that Init leaves them.
    static void CatalogGestures(object graph)
    {
        Type service = K("KingmakerMountedCombat.Integration.CavalierChallengeService"), gesture = K("KingmakerMountedCombat.Integration.CavalierGesture");
        MethodInfo after = K("KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods").GetMethod("NativeAbilityInitPostfix", F); FieldInfo style = gesture.GetField("style", F), once = gesture.GetField("reported", F);
        Func<BlueprintAbility, string> shown = ability =>
        {
            var data = Blank<AbilityData>(); Put(data, "Blueprint", ability);
            var command = Blank<Kingmaker.UnitLogic.Commands.UnitUseAbility>(); Put(command, "Spell", data); Put(command, "Type", ability.ActionType);
            string before = Get(command, "m_CastTime") + "/" + Get(command, "m_Special"); after.Invoke(null, new object[] { command });
            return Get(command, "m_CastAnimStyle") + (Get(command, "m_CastTime") + "/" + Get(command, "m_Special") == before && command.IsOneFrameCommand == (ability.ActionType != Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard) ? "" : " and changes the cast");
        };
        var heard = new List<string>(); object found = style.GetValue(null);
        Action start = () => Invoke(service, "Start", (Action<string>)heard.Add, typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(graph.GetType()).Invoke(null, new[] { graph }),
            (Func<object>)(() => null), (Func<IEnumerable<UnitEntityData>>)(() => new UnitEntityData[0]), (Action<Buff>)(buff => { }));
        try
        {
            start();
            var own = CatalogGraph(graph).OfType<BlueprintAbility>().ToArray(); var quick = own.Where(a => a.ActionType != Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard).ToArray();
            string[] wrong = quick.Where(a => shown(a) != a.Animation.ToString() || shown(a) == "SelfTouch").Select(a => names[a] + " shows " + shown(a)).ToArray();
            // Challenge, Knight's and Glorious Challenge, the swift Tactician and its eleven feats, For the King, Moment of Triumph.
            Check(quick.Length == 17 && wrong.Length == 0, "alpha.3 D2 the command of each of the " + quick.Length + " swift and free abilities shows its blueprint's gesture and still acts at once" + (wrong.Length == 0 ? "" : ": " + string.Join("; ", wrong)));
            string[] touched = own.Where(a => a.ActionType == Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard && shown(a) != "SelfTouch").Select(a => names[a]).ToArray();
            Check(touched.Length == 0, "alpha.3 D2 a standard command keeps what the native Init chose" + (touched.Length == 0 ? "" : ": " + string.Join("; ", touched)));

            var stock = New<BlueprintAbility>("StockSwift"); stock.ActionType = quick[0].ActionType; stock.Animation = quick[0].Animation; stock.HasFastAnimation = true;
            string native = shown(stock); quick[0].HasFastAnimation = false; string slow = shown(quick[0]); quick[0].HasFastAnimation = true;
            Check(native == "SelfTouch" && slow == "SelfTouch" && heard.Count == 0, "alpha.3 D2 a stock swift ability, and one without the fast gesture, are left alone (" + native + ", " + slow + ")");
            style.SetValue(null, null); string lost = shown(quick[0]) + "," + shown(quick[1]);
            Check(lost == "SelfTouch,SelfTouch" && heard.Count == 1, "alpha.3 D2 without the native field the abilities stay as the game shows them, with one warning (" + lost + ", " + heard.Count + ")");
            style.SetValue(null, found); Invoke(service, "Stop", new object[] { null });
            Check(shown(quick[0]) == "SelfTouch", "alpha.3 D2 with the class's service stopped nothing is changed");
        }
        finally { style.SetValue(null, found); once.SetValue(null, false); Invoke(service, "Stop", new object[] { null }); }
    }
    static string[] CatalogFxDonors()
    {
        return kmc.GetTypes().Where(t => t.Namespace == "KingmakerMountedCombat.Integration" && t.Name.StartsWith("Cavalier")).SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
            .Where(f => f.Name.EndsWith("FxGuid")).Select(f => (string)f.GetValue(null)).Distinct().ToArray();
    }

    // Everything the class refers to, through fields, components, level entries and actions; who refers to what; and every text key on the way.
    static void CatalogReach(object node, object from, HashSet<object> reached, HashSet<string> keys, Dictionary<object, List<object>> uses)
    {
        if (node == null || node is string || node.GetType().IsPrimitive || node.GetType().IsEnum || node is UnityEngine.Sprite || node is Delegate) return;
        var text = node as LocalizedString; if (text != null) { keys.Add(text.Key); return; }
        if (node is BlueprintScriptableObject && from != null) { List<object> by; if (!uses.TryGetValue(node, out by)) uses[node] = by = new List<object>(); by.Add(from); }
        if (!node.GetType().IsValueType && !reached.Add(node)) return;
        var items = node as IEnumerable; if (items != null) { foreach (object item in items) CatalogReach(item, from, reached, keys, uses); return; }
        string space = node.GetType().Namespace ?? ""; if (!space.StartsWith("Kingmaker")) return;
        for (Type type = node.GetType(); type != null && type != typeof(object) && !type.FullName.StartsWith("UnityEngine"); type = type.BaseType)
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) CatalogReach(field.GetValue(node), node, reached, keys, uses);
    }

    // ---- A dependency the game does not have, and an identity something else holds (C08A-2).
    static void CatalogRefusals()
    {
        Natives probe = CatalogNatives(); object graph = Register(probe.ById, probe.All);
        var natives = ((IEnumerable<string>)Get(graph, "NativeInputs")).Select(x => System.Text.RegularExpressions.Regex.Match(x, "=([0-9a-f]{32})/").Groups[1].Value).Where(g => g != "").Distinct().ToArray();
        int refused = 0, kept = 0; var wrong = new List<string>(); object rootAnimal = rootAnimalOverride;
        foreach (string guid in natives)
        {
            Natives x = CatalogNatives(); x.All.Remove(x.ById[guid]); x.ById.Remove(guid); string before = Snapshot(x); rootAnimalOverride = x.Animal;
            try { object made = Register(x.ById, x.All); if (((IEnumerable<string>)Get(made, "DonorWarnings")).Any()) kept++; else wrong.Add(guid + " is missing unnoticed"); }
            catch (InvalidOperationException error) { if (error.Message.Contains(guid) && Snapshot(x) == before) refused++; else wrong.Add(guid + ": " + error.Message); }
        }
        Check(natives.Length > 20 && wrong.Count == 0, "C08A-2 each of the " + natives.Length + " native blueprints the class needs, missing in turn: " + refused + " refuse the registration by name with nothing changed, " + kept + " register for saves and are never offered" + (wrong.Count == 0 ? "" : ": " + string.Join("; ", wrong.ToArray())));
        wrong.Clear();
        foreach (string guid in Ids(true))
        {
            Natives x = CatalogNatives(); x.Add(guid, New<BlueprintFeature>("SomebodyElses")); string before = Snapshot(x); rootAnimalOverride = x.Animal;
            string message = Refusal(x.ById, x.All); if (message == null || !message.Contains(guid) || Snapshot(x) != before) wrong.Add(guid + ": " + (message ?? "registered over it"));
        }
        rootAnimalOverride = rootAnimal; current = probe;
        Check(wrong.Count == 0, "C08A-2 each active identity already held by another blueprint refuses the registration by name, and changes nothing" + (wrong.Count == 0 ? "" : ": " + wrong[0]));
        rootAnimalOverride = probe.Animal; string same = Snapshot(probe); object again = Register(probe.ById, probe.All); rootAnimalOverride = rootAnimal;
        Check(ReferenceEquals(again, graph) && Snapshot(probe) == same, "C08A-2 a repeated load adopts the same graph and changes nothing");
    }

    // ---- Each order shows its own picture (alpha.4), and the icon of its Challenge when the picture cannot be had.
    static void CatalogPictures()
    {
        var made = new Dictionary<string, UnityEngine.Sprite>(); var embedded = kmc.GetManifestResourceNames();
        Func<object, Dictionary<string, BlueprintProgression>> orders = graph => CatalogOrders.ToDictionary(o => o, o => (BlueprintProgression)((IDictionary)Get(graph, "Orders"))[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), o)]);
        Func<object, string, UnityEngine.Sprite> challenge = (graph, order) => ((BlueprintFeature)Get(((IDictionary)Get(graph, "OrderContents"))[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), order)], "Challenge")).Icon;
        Func<Func<string, UnityEngine.Sprite>, object> register = picture =>
        {
            Natives n = CatalogNatives(); object host = Host(), service = NewService(false); SetMember(host, "OwnPicture", picture);
            InvokeOn(service, "TryRegister", n.ById, n.All, host, n.Animal, BondInputs(n));
            if (Get(service, "State").ToString() != "Registered") throw new InvalidOperationException("not registered: " + Get(service, "Failure"));
            return Get(service, "Graph");
        };
        Func<object, string[]> told = graph => ((List<string>)Get(graph, "Warnings")).Where(w => w.Contains("its own picture")).ToArray();

        object full = register(resource => made[resource] = NewIcon());
        var shown = orders(full);
        Check(made.Count == 7 && made.Keys.All(embedded.Contains) && CatalogOrders.All(o => ReferenceEquals(shown[o].Icon, made["KingmakerMountedCombat.Assets.CavalierOrder" + o + ".png"])) && told(full).Length == 0,
            "alpha.4 each of the six orders shows its own embedded picture");
        const string dogPicture = "KingmakerMountedCombat.Assets.CavalierRidingDog.png"; string[] dogs = { "CavalierMountContinueRidingDog", "CavalierMountRidingDog", "CavalierPawMountSelection" };
        Check(dogs.SequenceEqual(CatalogGraph(full).OfType<BlueprintFeature>().Where(b => ReferenceEquals(b.Icon, made[dogPicture])).Select(b => names[b]).OrderBy(x => x, StringComparer.Ordinal)), "MC-2 the Riding Dog's own picture stands on its choice, its continuation and Paw's mount choice, and nowhere else");
        var pictures = new HashSet<object>(made.Where(p => p.Key != dogPicture).Select(p => p.Value));
        string[] others = CatalogGraph(full).Where(b => pictures.Contains(b is BlueprintUnitFact ? ((BlueprintUnitFact)b).Icon : b is BlueprintAbilityResource ? Get(b, "m_Icon") : null) && !shown.Values.Contains(b)).Select(b => names[b]).ToArray();
        Check(others.Length == 0 && CatalogOrders.All(o => !ReferenceEquals(challenge(full, o), null)), "alpha.4 no other feature, ability, buff, choice or pool changes its icon" + (others.Length == 0 ? "" : ": " + string.Join(", ", others)));

        object part = register(resource => { if (resource.Contains("Paw")) throw new InvalidOperationException("unreadable"); return resource.Contains("Lion") ? null : NewIcon(); });
        var left = orders(part);
        Check(CatalogOrders.All(o => ReferenceEquals(left[o].Icon, challenge(part, o)) == (o == "Paw" || o == "Lion")) && told(part).Length == 2 && told(part).Any(w => w.Contains("Paw") && w.Contains("unreadable")) && told(part).Any(w => w.Contains("Lion")),
            "alpha.4 an order whose picture is missing or unreadable shows the icon of its Challenge and is named in the log; the class and the other orders stand");

        // The product's own loader, without the engine that decodes a picture: it fails, and the class registers with the borrowed icons.
        var loader = (Func<string, UnityEngine.Sprite>)Get(InvokeOn(NewService(false), "ProductionHost"), "OwnPicture");
        object bare = register(loader); var plain = orders(bare);
        Check(told(bare).Length == 7 && told(bare).Count(w => w.Contains("Riding Dog")) == 1 && CatalogOrders.All(o => ReferenceEquals(plain[o].Icon, challenge(bare, o))), "alpha.4 a failure of the product's own loader never stops the class: all six orders keep the borrowed icons");
    }

    static Natives CatalogNatives()
    {
        Natives n = NativeLibrary();
        // The fighter's list: the mounted feats and enough ordinary combat feats for the gendarme's eight picks.
        n.CombatPick.AllFeatures = n.CombatPick.AllFeatures.Concat(n.MountedFeats).Concat(Enumerable.Range(1, 12).Select(i =>
        {
            var feat = New<BlueprintFeature>("CombatFeat" + i); feat.Ranks = 1; feat.Groups = new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat }; feat.ComponentsArray = new BlueprintComponent[0];
            n.Add("0000000000000000000000000000c" + (100 + i), feat); return feat;
        })).ToArray();
        n.CombatPick.AllFeatures[0].Ranks = 1; n.CombatPick.AllFeatures[0].ComponentsArray = new BlueprintComponent[0];
        foreach (var feat in n.MountedFeats) feat.ComponentsArray = new BlueprintComponent[0];
        // The native teamwork feats carry their own localized texts, which their shares show.
        foreach (var feat in n.Teamwork)
            foreach (string field in new[] { "m_DisplayName", "m_Description" }) { var text = new LocalizedString(); typeof(LocalizedString).GetField("m_Key", F).SetValue(text, "native-" + names[feat] + field); typeof(BlueprintUnitFact).GetField(field, F).SetValue(feat, text); }
        n.LevelRank.HideInUI = true; n.LevelRank.ComponentsArray = new BlueprintComponent[0];
        return n;
    }
    static string[] unfinished = new string[0];
    static object CatalogService(Natives n) { object service = NewService(false); InvokeOn(service, "TryRegister", n.ById, n.All, Host(), n.Animal, BondInputs(n)); return service; }
    static IEnumerable<BlueprintScriptableObject> CatalogGraph(object graph) { return ((IEnumerable)Get(graph, "Registered")).Cast<BlueprintScriptableObject>(); }

    public static int RunCatalog(Assembly product, string dump, string[] priorIdentities)
    {
        kmc = product; passed = 0; failures.Clear(); reported.Clear();
        Type unity = typeof(BlueprintFeature); while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
        catalogText = ((IEnumerable<KeyValuePair<string, string>>)Get(K("KingmakerMountedCombat.Integration.CavalierClassService"), "EnglishText")).ToDictionary(p => p.Key, p => p.Value);
        Natives n = CatalogNatives();
        var harmony = Harmony12.HarmonyInstance.Create("probe.cavalier.catalog");
        Action<MethodBase, string> stub = (method, name) => { if (method == null) throw new MissingMethodException(name); try { harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(name, F)), null, null); } catch (Exception error) { throw new InvalidOperationException(method.DeclaringType + "." + method + " <- " + name, error); } };
        stub(typeof(Game).GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), "StubSkip");
        FieldInfo instance = typeof(Game).GetField("s_Instance", F); object held = instance.GetValue(null);
        FieldInfo library = typeof(ResourcesLibrary).GetField("s_LibraryObject", F); object heldLibrary = library.GetValue(null);
        try
        {
            var game = Blank<Game>(); Put(game, "Rulebook", new Rulebook()); Put(game, "TimeController", Blank<Kingmaker.Controllers.TimeController>());
            var player = Blank<Player>(); Put(player, "Difficulty", FormatterServices.GetUninitializedObject(typeof(Player).GetField("Difficulty", F).FieldType));
            var state = FormatterServices.GetUninitializedObject(typeof(Game).GetField("State", F).FieldType); Put(state, "PlayerState", player); Put(state, "Units", new Kingmaker.EntitySystem.EntityPool<UnitEntityData>()); Put(game, "State", state);
            instance.SetValue(null, game);
            catalogRoot = New<BlueprintRoot>("BlueprintRoot"); catalogRoot.Progression = Blank<ProgressionRoot>();
            catalogRoot.Progression.CharacterClasses = new[] { n.Fighter, n.Wizard }; catalogRoot.Progression.AnimalCompanion = n.Animal; catalogRoot.Progression.XPTable = Table("XPTable", level => level * 1000);
            var books = (LibraryScriptableObject)NewNative(typeof(LibraryScriptableObject), "Library"); Put(books, "BlueprintsByAssetId", n.ById); Put(books, "m_AllBlueprints", n.All); library.SetValue(null, books);
            stub(typeof(Game).GetMethod("get_BlueprintRoot", F), "CatalogRoot"); stub(typeof(LibraryScriptableObject).GetMethod("get_Root", F), "CatalogRoot"); stub(typeof(GameDifficulty).GetMethod("get_TrueDeath", F), "StubNo");
            foreach (var method in LogType().GetMethods(F).Where(m => m.Name == "LogException")) stub(method, "StubFault");
            foreach (var method in LogType().GetMethods(F).Where(m => m.Name == "Log" || m.Name == "LogError")) stub(method, "StubSkip");
            stub(typeof(BlueprintFeatureBase).GetMethod("IsDlcAvailable", F), "StubYes"); stub(typeof(BlueprintCharacterClass).GetMethod("IsDlcAvailable", F), "StubYes");
            harmony.Patch(typeof(Fact).GetConstructors(F).Single(m => m.GetParameters().Length == 2), null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("CatalogFact", F)));
            foreach (var method in typeof(ModifiableValue).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(ModifiableValue))).Select(t => t.GetMethod("UpdateInternalModifiers", F | BindingFlags.DeclaredOnly)).Where(m => m != null))
                harmony.Patch(method, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("StubCalls", F)));
            Type addPet = K("KingmakerMountedCombat.Integration.HorseCompanionAddPet");
            foreach (var method in addPet.GetMethods(F | BindingFlags.DeclaredOnly).Where(m => m.Name.StartsWith("On") && m.IsVirtual && m.GetParameters().Length == 0)) stub(method, method.Name == "OnFactActivate" ? "CatalogPet" : "StubSkip");
            stub(typeof(UnitProgressionData).GetMethod("ReapplyFeaturesOnLevelUp", F), "CatalogReapply");
            stub(typeof(UnitDescriptor).GetProperty("IsPlayerFaction", F).GetGetMethod(true), "StubYes");
            stub(typeof(LevelUpController).GetMethod("RequestPreview", F), "StubPreview"); stub(typeof(UnitEntityData).GetMethod("Dispose", F), "StubSkip"); stub(typeof(Player).GetMethod("UpdateCharacterLists", F), "StubSkip");
            HarmonyLib.Harmony.ReversePatch(typeof(Fact).Assembly.GetType("Kingmaker.EntitySystem.Persistence.JsonUtility.BlueprintConverter", true).GetMethod("WriteJson"),
                new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("NativeBlueprintWrite", F)), typeof(CavalierChassisProbe).GetMethod("PreSaveNames", F));

            object service = CatalogService(n); object graph = Get(service, "Graph");
            if (graph == null) throw new InvalidOperationException("not registered: " + Get(service, "Failure"));
            var finished = ((IEnumerable)Get(K("KingmakerMountedCombat.Integration.CavalierOrderBlueprints"), "Modules")).Cast<object>().Select(m => Get(m, "Order").ToString()).ToArray();
            unfinished = CatalogOrders.Except(finished).ToArray();
            // The gate of Sprint 08B plays its own cases in this world (CavalierPublicProbe.cs).
            if (publicCases != null) { publicCases(n, service, graph); Console.WriteLine("CAVALIER PUBLIC RUNS PASS=" + passed + " FAIL=" + failures.Count); return failures.Count > 0 || passed == 0 ? 1 : 0; }
            CatalogIdentities(graph, priorIdentities);
            CatalogPresentation(n, graph, dump);
            CatalogLooks(graph);
            CatalogPictures();
            CatalogRefusals();
            CatalogOffers(n, service, graph, harmony);
            int records = 0;
            foreach (string order in CatalogOrders)
                foreach (bool gendarme in new[] { false, true })
                {
                    var walk = new CatalogWalk { Order = order, Gendarme = gendarme, Path = gendarme ? "Gendarme" : "Base", Unfinished = unfinished.Contains(order) };
                    CatalogPath(walk, n, graph); if (!walk.Unfinished) records += walk.Records;
                    Check(walk.Wrong.Count == 0 && walk.Records == 20, "C08A-1 " + (walk.Unfinished ? "(without the order's own abilities) " : "") + walk.Name + ": 20 level records" + (walk.Wrong.Count == 0 ? "" : ", " + walk.Wrong.Count + " differences: " + string.Join(" | ", walk.Wrong.Take(6).ToArray())));
                    CatalogOwner(walk, graph);
                    if (reported.Count > 0) { Check(false, walk.Name + " fault: " + reported[0]); reported.Clear(); }
                }
            // Every other animal as well, on each path once, with the orders in turn: the mount's own unit and rank through all twenty levels.
            int turn = 0;
            foreach (bool gendarme in new[] { false, true })
                foreach (string[] animal in Animals)
                {
                    string order = CatalogOrders[turn++ % CatalogOrders.Length]; if (unfinished.Contains(order) || animal[1] == (order == "Paw" ? "Riding Dog" : "Horse")) continue;
                    var walk = new CatalogWalk { Order = order, Gendarme = gendarme, Animal = animal[1], Path = gendarme ? "Gendarme" : "Base" }; CatalogPath(walk, n, graph);
                    Check(walk.Wrong.Count == 0 && walk.Records == 20, "MC-1 " + walk.Name + ": 20 level records" + (walk.Wrong.Count == 0 ? "" : ", " + walk.Wrong.Count + " differences: " + string.Join(" | ", walk.Wrong.Take(6).ToArray())));
                    if (reported.Count > 0) { Check(false, walk.Name + " fault: " + reported[0]); reported.Clear(); }
                }
            Check(records == 20 * 2 * finished.Length, "C08A-1 " + records + " complete level records on the paths of " + finished.Length + " finished orders (240 with all six)");
            CatalogPreviews(n, graph);
            CatalogTabs(n, graph);
            CatalogRetraining(n, graph);
            CatalogRemoval(n, graph);
            CatalogBars(n, graph);
            CatalogFavored();
            Check(reported.Count == 0, "no native or product fault was logged" + (reported.Count == 0 ? "" : ": " + reported[0]));
        }
        finally { instance.SetValue(null, held); library.SetValue(null, heldLibrary); harmony.UnpatchAll("probe.cavalier.catalog"); }
        Console.WriteLine("CAVALIER CATALOG PASS=" + passed + " FAIL=" + failures.Count + " INCOMPLETE=" + unfinished.Length);
        if (unfinished.Length > 0) Console.WriteLine("INCOMPLETE C08A-1 Order of the " + string.Join(", ", unfinished) + " has no abilities in this build: " + 40 * unfinished.Length + " of the 240 level records are not established, and the class stays out of ordinary play.");
        return failures.Count > 0 || passed == 0 ? 1 : unfinished.Length > 0 ? 3 : 0;
    }
}
