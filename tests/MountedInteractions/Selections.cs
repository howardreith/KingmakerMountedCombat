using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Class.LevelUp;
using UnityEngine;

// The choices of two shipped classes that the mod's registration touches, taken through the game's own level-up: the Paladin's bond of
// level 5, whose slot the registered Divine Mount turned into a choice, and the Ranger's bond of level 4 with the companion list the
// registered Horse and Riding Dog were added to. The mod itself put them there; the classes around them hold what the shipped
// progressions hold on that level, by the game's ids.
static class Selections
{
    private const string Paladin = "bfa11238e7ae3544bbeb4d0b92e897ec", PaladinLevels = "fd325cbba872e5f40b618970678db002", WeaponBond = "1c7cdc1605554954f838d85bbdd22d90";
    private const string Ranger = "cda0615668a6df14eb36ba19ee881af6", RangerLevels = "97261d609529d834eba4fd4da1bc44dc", HuntersBond = "b705c5184a96a84428eeb35ae2517a14";
    private const string Companions = "ee63330662126374e8785cc901941ac7", Leopard = "2ee2ba60850dd064e8b98bf5c2c946ba", Ekun = "e992949eba096644784592dc7f51a5c7", Continue = "472091361cf118049a2b4339c4ea836a";
    private static readonly string[] Ours = { "DivineBondSelection", "DivineMountSelection" };

    private static BlueprintRoot Root(GameWorld world) { return world.Find<BlueprintRoot>("root"); }

    // What a class level reads beside the class itself, and the two classes' own entries. Before the mod registers anything.
    private static void Ship(GameWorld world)
    {
        Stock.Ship(world);
        Func<string, int, BlueprintStatProgression> table = (name, step) => world.Blueprint<BlueprintStatProgression>(name, made => made.Bonuses = Enumerable.Range(0, 42).Select(level => level * step).ToArray());
        var flat = table("class-statistics", 1);
        Root(world).Progression.XPTable = table("experience", 1000);
        Action<BlueprintCharacterClass, BlueprintProgression> settle = (owner, levels) =>
        {
            owner.Progression = levels; owner.HitDie = DiceType.D10; owner.SkillPoints = 2; owner.ClassSkills = new StatType[0]; owner.Archetypes = new BlueprintArchetype[0]; owner.ComponentsArray = new BlueprintComponent[0];
            owner.BaseAttackBonus = owner.FortitudeSave = owner.ReflexSave = owner.WillSave = flat;
            levels.Classes = new[] { owner }; levels.Archetypes = new BlueprintArchetype[0]; levels.Groups = new FeatureGroup[0]; levels.Ranks = 1; levels.ComponentsArray = new BlueprintComponent[0]; levels.UIGroups = new UIGroup[0];
            levels.UIDeterminatorsGroup = new BlueprintFeatureBase[0];
        };
        settle(world.Find<BlueprintCharacterClass>(Paladin), world.Find<BlueprintProgression>(PaladinLevels));
        var hunt = world.Shipped<BlueprintFeature>("6dddf5ba2291f41498df2df7f8fa2b35", "HuntersBondFeature", made => { made.Groups = new[] { FeatureGroup.RangerBond }; made.Ranks = 1; });
        var bond = world.Find<BlueprintFeatureSelection>(HuntersBond); bond.Group = FeatureGroup.RangerBond; bond.Groups = new FeatureGroup[0]; bond.Mode = SelectionMode.OnlyNew; bond.Ranks = 1;
        var companions = world.Find<BlueprintFeatureSelection>(Companions); companions.Group = FeatureGroup.AnimalCompanion; companions.Groups = new[] { FeatureGroup.RangerBond }; companions.Ranks = 1;
        bond.AllFeatures = new BlueprintFeature[] { companions, hunt };
        // The shipped names of the animals the fixture knows by their ids alone.
        foreach (var known in new Dictionary<string, string> { { "f6f1cdcc404f10c4493dc1e51208fd6f", "Bear" }, { "afb817d80b843cc4fa7b12289e6ebe3d", "Boar" }, { "f9ef7717531f5914a9b6ecacfad63f46", "Centipede" }, { Ekun, "Ekun" },
            { "aa92fea676be33d4dafd176d699d7996", "Elk" }, { Leopard, "Leopard" }, { "ece6bde3dfc76ba4791376428e70621a", "Monitor" }, { "126712ef923ab204983d6f107629c895", "Smilodon" }, { "67a9dc42b15d0954ca4689b13e8dedea", "Wolf" } })
            world.Find<BlueprintFeature>(known.Key).name = "AnimalCompanionFeature" + known.Value;
        foreach (var option in companions.AllFeatures) { option.Ranks = 1; option.Groups = new[] { FeatureGroup.AnimalCompanion }; }
        // What the shipped options ask of the character: Continue asks for a companion, every animal for none, and Ekundayo's wolf for a feature only he has.
        var hisOwn = world.Shipped<BlueprintFeature>("7229dea0672f94344a6969f5e86e4325", "AnimalCompanionFeatureEkunPrerequisite", made => made.Groups = new FeatureGroup[0]);
        foreach (var option in companions.AllFeatures)
        {
            var pet = ScriptableObject.CreateInstance<PrerequisitePet>(); pet.NoCompanion = !ReferenceEquals(option, world.Find<BlueprintFeature>(Continue)); var asks = new List<BlueprintComponent> { pet };
            if (ReferenceEquals(option, world.Find<BlueprintFeature>(Ekun))) { var feature = ScriptableObject.CreateInstance<PrerequisiteFeature>(); feature.Feature = hisOwn; asks.Add(feature); }
            option.ComponentsArray = (option.ComponentsArray ?? new BlueprintComponent[0]).Concat(asks).ToArray();
        }
        world.Find<BlueprintFeature>(WeaponBond).Ranks = 1;
        var ranger = world.Shipped<BlueprintCharacterClass>(Ranger, "RangerClass"); var levelsOfRanger = world.Shipped<BlueprintProgression>(RangerLevels, "RangerProgression");
        var four = new LevelEntry { Level = 4 }; four.Features.Add(bond); levelsOfRanger.LevelEntries = new[] { four };
        settle(ranger, levelsOfRanger);
        Root(world).Progression.CharacterClasses = new[] { world.Find<BlueprintCharacterClass>(Paladin), ranger };
    }

    private static string Name(BlueprintFeature feature) { return feature.name; }

    // What a level asks beside its choices: the ability point of every fourth level, and the skill points. Then the game calls the level complete;
    // of the very first one it also asks for a name, a face and so on, which this person has from elsewhere.
    private static void Spend(Table table, LevelUpController step)
    {
        if (step.State.AttributePoints > 0) table.Check(!step.State.IsComplete() && step.SpendAttributePoint(StatType.Charisma), "the ability point is spent");
        foreach (var skill in StatTypeHelper.Skills) if (!step.State.IsSkillPointsComplete()) step.SpendSkillPoint(skill);
        table.Check(step.State.IsSkillPointsComplete() && (step.State.IsFirstLevel || step.State.IsComplete()), "the game calls the level complete");
    }

    // Every way through the choices of one class level, each walked by a new character of the class through the game's controller: what each list offers, what it refuses,
    // and what the character holds when the level is done.
    private static List<string> Walk(Table table, string classId, int level, string moment, Action<UnitEntityData, LevelUpController> closer = null)
    {
        var world = table.World; var owner = world.Find<BlueprintCharacterClass>(classId); var lines = new List<string>(); var pending = new Queue<string[]>(); pending.Enqueue(new string[0]); var person = 0;
        while (pending.Count > 0)
        {
            var path = pending.Dequeue(); var unit = world.Person(owner.name + "-" + moment + "-" + ++person, 40 + person, 40, true); LevelUpController step = null;
            for (var at = 1; at <= level; at++)
            {
                step = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, true);
                table.Check(step.SelectClass(owner, false), owner.name + " " + at + " can be taken"); step.ApplyClassMechanics(); step.ApplySkillPoints();
                if (at < level) { table.Check(step.State.Selections.Count == 0, "no choice before level " + level); Spend(table, step); }
            }
            FeatureSelectionState open = null;
            foreach (var choice in path)
            {
                open = step.State.Selections.Single(state => !state.Selected);
                var taken = open.Selection.Items.Single(item => Name(item.Feature) == choice);
                table.Check(step.SelectFeature(open, taken), choice + " can be taken");
            }
            open = step.State.Selections.SingleOrDefault(state => !state.Selected);
            var way = owner.name + " " + level + (path.Length == 0 ? "" : " > " + string.Join(" > ", path));
            if (open == null)
            {
                Spend(table, step);
                table.Check(unit.Descriptor.Progression.GetClassLevel(owner) == level && path.All(name => unit.Descriptor.Progression.Features.Enumerable.Count(fact => fact.Blueprint.name == name) == 1), way + ": the level is complete and every choice is learned once");
                lines.Add(way + " = " + string.Join("+", unit.Descriptor.Progression.Features.Enumerable.Select(fact => fact.Blueprint.name).OrderBy(name => name, StringComparer.Ordinal).ToArray()));
                if (closer != null) closer(unit, step);
                continue;
            }
            var items = open.Selection.Items.Select(item => item.Feature).ToArray();
            var legal = open.Selection.Items.Where(item => open.Selection.CanSelect(unit.Descriptor, step.State, open, item)).Select(item => Name(item.Feature)).ToArray();
            lines.Add(way + " ? " + ((BlueprintFeatureSelection)open.Selection).name + ": " + string.Join("+", legal) + " | refused: " + string.Join("+", items.Select(Name).Except(legal).ToArray()));
            foreach (var name in legal) pending.Enqueue(path.Concat(new[] { name }).ToArray());
        }
        return lines;
    }

    [Scenario("The registered bond of the Paladin and companions of the Ranger offer and give the same before and after Mounted Shield is withdrawn", "Paladin", "Ranger")]
    private static void Withdrawal(string who)
    {
        var table = new Table(true, "Horse", world => { Ship(world); world.Service("horseCompanion").Call("Update"); Stock.Registered(world); });
        table.Frames(20);
        var animals = table.World.Service("horseCompanion"); var shield = (BlueprintFeature)animals.Get("mountedShieldFeature"); var basic = table.World.Find<BlueprintFeatureSelection>("BasicFeatSelection");
        bool paladin = who == "Paladin"; string id = paladin ? Paladin : Ranger; int level = paladin ? 5 : 4;
        // The list the mod's registration made or changed, found from the class and not by a name of the test.
        var slot = (BlueprintFeatureSelection)table.World.Find<BlueprintCharacterClass>(id).Progression.LevelEntries.Single(entry => entry.Level == level).Features.Single();
        var animalsOffered = paladin ? slot.AllFeatures.OfType<BlueprintFeatureSelection>().Single() : table.World.Find<BlueprintFeatureSelection>(Companions);
        table.Check(paladin ? slot.name == Ours[0] && animalsOffered.name == Ours[1] && slot.AllFeatures.Length == 2 : slot.AllFeatures.Contains(animalsOffered) && animalsOffered.AllFeatures.Length == 14, "the registration stands in the class: " + slot.name + " with " + slot.AllFeatures.Length + ", " + animalsOffered.name + " with " + animalsOffered.AllFeatures.Length);

        // A feat of a level, as control: what Mounted Shield's withdrawal does change. Asked of a character who has what the feat asks for.
        var asked = 0;
        Func<bool> feat = () =>
        {
            var unit = table.World.Person("feat-" + ++asked, 60 + asked, 60, true).Descriptor;
            foreach (var need in new[] { "mountedCombatFeature", "shieldFocusFeature" }) unit.Progression.Features.AddFeature((BlueprintFeature)animals.Get(need));
            unit.Stats.SkillMobility.BaseValue = 5; unit.Stats.BaseAttackBonus.BaseValue = 5;
            var step = LevelUpController.StartWithoutAssigningStaticInstance(unit, true); var open = step.State.AddSelection(null, null, basic, 1);
            var item = ((IFeatureSelection)basic).Items.SingleOrDefault(one => ReferenceEquals(one.Feature, shield));
            return step.SelectFeature(open, (IFeatureSelectionItem)item ?? new FeatureUIData(shield)) && unit.Progression.Features.HasFact(shield);
        };
        var offered = feat(); var before = Walk(table, id, level, "before");
        foreach (var line in before) Runner.Trace("before: " + line);
        table.Check(offered, "control: a level's feat gives Mounted Shield before");
        // A new character without a companion has nothing to continue; the Divine Mount's Riding Dog carries Small riders only, and a Ranger's companion need not carry him.
        var refused = before.Where(line => line.Contains("| refused: ")).SelectMany(line => line.Substring(line.IndexOf("| refused: ") + 11).Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries)).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        table.Check(refused.SequenceEqual(paladin ? new[] { "AnimalCompanionEmptyCompanion", "DivineMountRidingDogFeature" } : new[] { "AnimalCompanionEmptyCompanion", "AnimalCompanionFeatureEkun" }), "what is refused before: " + string.Join("+", refused));
        table.Check(before.Count(line => line.Contains(" = ")) == 1 + animalsOffered.AllFeatures.Length - refused.Length, "every other option was taken, each to the end of its level: " + before.Count);
        table.Check(!before.Any(line => line.Contains(shield.name)), "none of them offers Mounted Shield");

        // Another mod takes the feat off a list that has to offer it; the mod's next update withdraws it everywhere.
        basic.AllFeatures = basic.AllFeatures.Where(entry => !ReferenceEquals(entry, shield)).ToArray();
        table.Frames(1);
        table.Check((bool)animals.Get("mountedCombatPublication").Get("MountedShieldWithdrawn") && !(bool)animals.Call("IsMountedShieldAvailable") && !feat(), "Mounted Shield is withdrawn, and a level's feat no longer gives it");
        var after = Walk(table, id, level, "after");
        foreach (var line in after) Runner.Trace("after:  " + line);
        table.Check(before.SequenceEqual(after), "the same lists, the same legal and refused options, the same completed levels");

        // The comparison sees a change: one option taken out of the list, one left in it that can no longer be taken, and the list as it was.
        var held = animalsOffered.AllFeatures; var victim = held.First(option => option.name == (paladin ? "DivineMountHorseFeature" : "AnimalCompanionFeatureLeopard"));
        animalsOffered.AllFeatures = held.Where(option => !ReferenceEquals(option, victim)).ToArray();
        var removed = Walk(table, id, level, "removed"); animalsOffered.AllFeatures = held;
        var components = victim.ComponentsArray; var never = ScriptableObject.CreateInstance<PrerequisiteClassLevel>(); never.CharacterClass = table.World.Find<BlueprintCharacterClass>(paladin ? Ranger : Paladin); never.Level = 20; never.Group = Prerequisite.GroupType.All;
        victim.ComponentsArray = components.Concat(new BlueprintComponent[] { never }).ToArray();
        var disabled = Walk(table, id, level, "disabled"); victim.ComponentsArray = components;
        Runner.Trace("an option removed, first difference: " + removed.Except(before).FirstOrDefault()); Runner.Trace("an option disabled, first difference: " + disabled.Except(before).FirstOrDefault());
        table.Check(!removed.SequenceEqual(before) && !removed.Any(line => line.Contains(victim.name)), "control: without " + victim.name + " the comparison fails");
        table.Check(!disabled.SequenceEqual(before) && disabled.Any(line => line.Contains("| refused: ") && line.Substring(line.IndexOf("| refused: ")).Contains(victim.name)), "control: with " + victim.name + " listed and refused the comparison fails");
        table.Check(Walk(table, id, level, "restored").SequenceEqual(before), "with the option back it holds again");
    }
}
