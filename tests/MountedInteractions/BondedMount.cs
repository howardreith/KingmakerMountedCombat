using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using UnityEngine;

// A Paladin's bonded Horse between two attacks: what its levels, a rest, its owner's absence and its Celestial Smite give it and cost it.
static class BondedMount
{
    private static Table table;
    private static object service;
    private static T Of<T>(string name) where T : class => (T)service.Get(name);
    private static BlueprintAbilityResource Uses => Of<BlueprintAbilityResource>("divineMountSmiteResource");
    private static int Left(UnitEntityData animal) => animal.Descriptor.Resources.GetResourceAmount(Uses);

    private static void Begin(bool smites = true, bool mounted = false)
    {
        Restart.Install();
        table = new Table(mounted, "Horse", Stock.Register);
        // The table does not carry out what a cast ability does; here that is the game's own controller, once a frame.
        table.Watch = () => Game.Instance.AbilityExecutor.Tick();
        table.Frames(5);
        service = table.World.Service("horseCompanion");
        table.Mount.Descriptor.SetMaster(table.Rider);
        table.Mount.Stats.Charisma.BaseValue = 14;
        // As Table.Teach does for the rider: using an ability puts away what is in the hands.
        table.Mount.View.Set("HandsEquipment", new Kingmaker.View.Equipment.UnitViewHandsEquipment(table.Mount, null));
        if (smites) table.Mount.Descriptor.Progression.Features.AddFeature(Of<BlueprintFeature>("divineMountSmite"));
        table.Check(Left(table.Mount) == (smites ? 1 : 0), "one use a day, and only with the feature");
    }

    // The base game levels a companion by itself: AddPet asks the class levels on the animal's blueprint, which here is a stand-in class with plain numbers.
    private static void NativeLevels(UnitEntityData animal)
    {
        var levels = animal.Blueprint.GetComponent<AddClassLevels>();
        var plain = table.World.Blueprint<BlueprintStatProgression>("plain numbers", made => made.Bonuses = new int[21]);
        Kingmaker.Blueprints.Root.BlueprintRoot.Instance.Progression.Set("XPTable", plain);
        var kind = levels.CharacterClass;
        kind.BaseAttackBonus = kind.FortitudeSave = kind.ReflexSave = kind.WillSave = plain;
        kind.HitDie = Kingmaker.RuleSystem.DiceType.D8;
        kind.Progression = table.World.Blueprint<BlueprintProgression>("no features", made => { made.LevelEntries = new LevelEntry[0]; made.Classes = new[] { kind }; });
        var before = animal.Descriptor.Progression.CharacterLevel;
        levels.LevelUp(animal.Descriptor, 1);
        table.Check(animal.Descriptor.Progression.CharacterLevel == before + 1, "the animal has one more Hit Die: " + animal.Descriptor.Progression.CharacterLevel);
    }

    [Scenario("The base game's own levelling of the animal ends with a rest: a spent Celestial Smite stays spent until a true rest", "spent", "unspent", "twice", "without the feature")]
    static void LevelsAreNoRest(string kind)
    {
        Begin(kind != "without the feature");
        // Something else the animal has a use of: native gives it back, and that stays native's.
        var other = table.World.Blueprint<BlueprintAbilityResource>("another use", made => made.Set("m_MaxAmount", Uses.Get("m_MaxAmount")));
        table.Mount.Descriptor.Resources.Add(other, true);
        table.Mount.Descriptor.Resources.Spend(other, 1);
        var spent = kind == "spent" || kind == "twice";
        if (spent) table.Mount.Descriptor.Resources.Spend(Uses, 1);
        for (var time = 0; time < (kind == "twice" ? 2 : 1); time++) NativeLevels(table.Mount);
        table.Check(table.Mount.Descriptor.Resources.GetResourceAmount(other) == 1, "native did let the animal rest");
        table.Check(Left(table.Mount) == (kind == "unspent" ? 1 : 0), "Celestial Smite is as it was: " + Left(table.Mount));
        table.Check(kind != "without the feature" || !table.Mount.Descriptor.Resources.ContainsResource(Uses), "and nobody gets one from it");
        RestController.ApplyRest(table.Mount.Descriptor);
        table.Check(Left(table.Mount) == (kind == "without the feature" ? 0 : 1), "a true rest gives it back: " + Left(table.Mount));
    }

    // The two tiers and the first one, on whom they are.
    private static string Tiers(UnitEntityData animal) => string.Join(" ", new[] { "divineMountLesserCelestial", "divineMountCelestial", "divineMountGreaterCelestial" }
        .Select(name => animal.Descriptor.Progression.Features.RawFacts.Count(fact => ReferenceEquals(fact.Blueprint, Of<BlueprintFeature>(name))).ToString()).ToArray());

    [Scenario("The owner waits in reserve while the animal's Hit Dice pass a step: the celestial powers follow once when they are back, and nobody else's animal changes", "from 4 to 5", "from 10 to 11", "no step")]
    static void OwnerInReserve(string kind)
    {
        Begin(smites: false);
        var middle = kind == "from 10 to 11"; var at = middle ? 10 : 4; var first = middle ? "0 1 0" : "1 0 0";
        var features = table.Rider.Descriptor.Progression.Features;
        features.AddFeature(Of<BlueprintFeature>("divineMountSelection"));
        table.Mount.Descriptor.Progression.Set("CharacterLevel", at);
        // Both powers come as in the game, by the owner's own features: the mod looks after them for as long as it keeps the animal's.
        features.AddFeature(Of<BlueprintFeature>("divineMountCelestialLink"));
        features.AddFeature(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("41e9f6a2c8d0473db7f2085a3ec6d19c"));
        var stranger = table.World.Animal("Stranger", 2, 6, Table.Mounts["Horse"][0], Table.Mounts["Horse"].Skip(1).ToArray());
        table.World.Join(stranger);
        stranger.Descriptor.Progression.Set("CharacterLevel", at);
        table.Frames(3);
        table.Check(Tiers(table.Mount) == first && Tiers(stranger) == "0 0 0", "at first the step of its Hit Dice, on the bonded animal alone: " + Tiers(table.Mount) + ", " + Tiers(stranger));
        var smite = Held(Of<BlueprintFeature>("divineMountSmite"));
        table.Check(smite.Length == 1 && Left(table.Mount) == 1, "and Celestial Smite with its use, from the owner's feature");
        table.Check(Smites(table.Mount) == "1 1 True" && Smites(stranger) == "0 0 False", "the other animal has no smite, no ability and no use: " + Smites(table.Mount) + ", " + Smites(stranger));
        table.Mount.Descriptor.Resources.Spend(Uses, 1);
        var player = Game.Instance.Player;
        player.PartyCharacters.Remove(table.Rider); player.PartyCharacters.Remove(table.Mount);
        player.InvalidateCharacterLists();
        var dice = kind == "no step" ? 4 : at + 1;
        table.Mount.Descriptor.Progression.Set("CharacterLevel", dice); stranger.Descriptor.Progression.Set("CharacterLevel", dice);
        table.Frames(5);
        table.Check(Tiers(table.Mount) == first, "nothing is written while the owner is away: " + Tiers(table.Mount));
        table.Check(Tiers(stranger) == "0 0 0" && Smites(stranger) == "0 0 False", "nor on the other animal: " + Tiers(stranger) + ", " + Smites(stranger));
        table.World.Join(table.Rider); table.World.Join(table.Mount);
        var wanted = kind == "from 4 to 5" ? "0 1 0" : middle ? "0 0 1" : "1 0 0";
        object[] settled = null;
        for (var frame = 0; frame < 10; frame++)
        {
            table.Frames(1);
            if (frame == 0) continue;
            table.Check(Tiers(table.Mount) == wanted, "exactly one step, the right one: " + Tiers(table.Mount));
            var now = Held(Of<BlueprintFeature>("divineMountLesserCelestial"), Of<BlueprintFeature>("divineMountCelestial"), Of<BlueprintFeature>("divineMountGreaterCelestial"));
            table.Check(settled == null || now.SequenceEqual(settled), "it is granted once and stays the same one");
            settled = now;
            table.Check(Held(Of<BlueprintFeature>("divineMountSmite")).SequenceEqual(smite), "Celestial Smite was not taken away and granted anew");
        }
        table.Check(Tiers(stranger) == "0 0 0" && Smites(stranger) == "0 0 False", "the other animal has none of it: " + Tiers(stranger) + ", " + Smites(stranger));
        table.Check(Left(table.Mount) == 0, "and the spent use did not come back");
    }

    // Celestial Smite on an animal: the feature, the ability, and whether it has uses of it at all.
    private static string Smites(UnitEntityData animal) => animal.Descriptor.Progression.Features.RawFacts.Count(fact => ReferenceEquals(fact.Blueprint, Of<BlueprintFeature>("divineMountSmite"))) + " " +
        animal.Descriptor.Abilities.Enumerable.Count(ability => ReferenceEquals(ability.Blueprint, Of<BlueprintAbility>("divineMountSmiteAbility"))) + " " + animal.Descriptor.Resources.ContainsResource(Uses);
    private static object[] Held(params BlueprintFeature[] any) => table.Mount.Descriptor.Progression.Features.RawFacts.Where(fact => any.Contains(fact.Blueprint)).Cast<object>().ToArray();

    private static object Bonus(UnitEntityData animal)
    {
        foreach (var fact in animal.Descriptor.Progression.Features.RawFacts)
            foreach (var part in (System.Collections.IEnumerable)fact.Get("m_Components"))
                if (part.GetType().Name == "DivineMountSmiteBonus") return part;
        return null;
    }
    private static BlueprintBuff MarkOf(UnitEntityData animal) => (BlueprintBuff)Bonus(animal).Get("Mark");
    private static int Marks(UnitEntityData on) => on.Descriptor.Buffs.Enumerable.Count(buff => ReferenceEquals(buff.Blueprint, MarkOf(table.Mount)));
    // The player's own way, on another day: the animal has its use again and orders its ability on the enemy.
    private static void MarkAnotherDay(UnitEntityData on)
    {
        table.Seconds(7); // The swift action of the last one is long over by then.
        RestController.ApplyRest(table.Mount.Descriptor);
        var order = new UnitUseAbility(SmiteOf(table.Mount), on);
        table.Gives(table.Mount, order);
        table.Until(() => order.IsFinished && Left(table.Mount) == 0, 5, "the next Smite is delivered");
        table.Check(order.Result == UnitCommand.ResultType.Success && Marks(on) == 1, on.UniqueId + " is marked");
    }

    private static void Loaded(UnitEntityData unit, bool yes)
    {
        var units = Game.Instance.State.Units;
        var known = (Dictionary<string, UnitEntityData>)units.Get("m_EntitiesById");
        if (yes) { units.All.Add(unit); if (known != null) known[unit.UniqueId] = unit; }
        else { units.All.Remove(unit); known?.Remove(unit.UniqueId); }
    }

    // An area that is not loaded: the unit is not among the game's units, and a reference that is read from a save finds nobody.
    [Scenario("The animal marks somebody else while its first target is in an area that is not loaded: the old mark gives nothing when that target is back", "back", "back and marked again")]
    static void OldMarkElsewhere(string kind)
    {
        // The table of the Smite scenarios: real orders, real attacks, each attack's numbers read by themselves.
        Smite.Begin();
        table = Smite.table; service = table.World.Service("horseCompanion");
        var first = Smite.marked; var next = Smite.other;
        var plain = Smite.Plain(table.Mount);
        Smite.Mark(table.Mount, first);
        Smite.Has(Smite.Last(table.Mount, first), plain, true, "on the first mark");
        var saved = Newtonsoft.Json.JsonConvert.SerializeObject(((UnitReference)Bonus(table.Mount).Get("currentTarget")).UniqueId);
        Loaded(first, false);
        Bonus(table.Mount).Set("currentTarget", Activator.CreateInstance(typeof(UnitReference), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new object[] { Newtonsoft.Json.JsonConvert.DeserializeObject<string>(saved) }, null));
        table.Check(((UnitReference)Bonus(table.Mount).Get("currentTarget")).Value == null, "the first one is out of reach of the mod");
        MarkAnotherDay(next);
        table.Check(Marks(first) == 1, "the old mark could not be removed");
        Loaded(first, true);
        table.Frames(3);
        table.Check(Marks(first) == 1, "the old mark is still on the one who is back");
        Smite.Has(Smite.Last(table.Mount, first), plain, false, "an attack on the one who is back with the old mark");
        Smite.Has(Smite.Last(table.Mount, next), plain, true, "an attack on the new mark");
        table.Check(SmiteOf(table.Mount).CanTarget(first) && !SmiteOf(table.Mount).CanTarget(next), "the one who is back may be marked again, the one who is marked now may not");
        if (kind == "back") return;
        MarkAnotherDay(first);
        table.Check(Marks(first) == 1 && Marks(next) == 0, "marked again there is one mark, on the newest target");
        Smite.Has(Smite.Last(table.Mount, first), plain, true, "an attack on the one marked again");
        Smite.Has(Smite.Last(table.Mount, next), plain, false, "an attack on the one before");
    }

    // ---- From the saddle ----

    private static float Swift(UnitEntityData unit) => unit.CombatState.Cooldown.SwiftAction;
    private static string Costs() => string.Join(" ", new[] { table.Rider, table.Mount }.Select(unit => Swift(unit) + "/" + Table.Standard(unit) + "/" + Table.Walked(unit)).ToArray());
    private static AbilityData SmiteOf(UnitEntityData animal) => animal.Descriptor.Abilities.Enumerable.Single(ability => ReferenceEquals(ability.Blueprint, Of<BlueprintAbility>("divineMountSmiteAbility"))).Data;
    // The player's click with the ability chosen: whether the game accepts it.
    private static bool Click(AbilityData ability, UnitEntityData on)
    {
        var accepted = false;
        Table.Input(() => accepted = new Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler().Set("Ability", ability).OnClick(on.View.gameObject, on.Position, 0));
        table.Frames(2); // The input of a frame is handed out in the next one.
        return accepted;
    }

    [Scenario("In the pair's turn Celestial Smite costs the animal its swift action and its use, once, and nothing else; out of range it is refused, and nobody walks", "in range", "out of range", "a second time")]
    static void FromTheSaddle(string kind)
    {
        Begin(mounted: true);
        var enemy = table.World.Enemy("Enemy", kind == "out of range" ? 60 : 6, 0);
        enemy.Descriptor.Alignment.Set(Kingmaker.Enums.Alignment.ChaoticEvil);
        // Somebody the animal may mark as well, had it a use left.
        var another = table.World.Enemy("Another", 6, 3);
        another.Descriptor.Alignment.Set(Kingmaker.Enums.Alignment.ChaoticEvil);
        table.Fight(table.Rider, table.Mount, enemy, another);
        table.Frames(5);
        table.Check(SmiteOf(table.Mount).CanTarget(another), "the other enemy may be marked too");
        var from = table.Mount.Position; var before = Costs();
        table.Check(before == "0/0/0 0/0/0", "nothing is spent at first: " + before);
        var told = table.Warnings.Count;
        var accepted = Click(SmiteOf(table.Mount), enemy);
        table.Seconds(2);
        table.Check(table.Mount.Position == from && table.Rider.CombatState.IsInCombat, "nobody walks");
        if (kind == "out of range")
        {
            table.Check(!accepted && Left(table.Mount) == 1 && Marks(enemy) == 0 && Costs() == before, "refused, nothing spent: " + Costs());
            table.Check(table.Warnings.Skip(told).Count(line => line.Contains("move the pair into range")) == 1, "and the player is told why, once: " + string.Join(" | ", table.Warnings.Skip(told).ToArray()));
            table.Check(table.Idle, "nothing is left to do");
            return;
        }
        table.Check(accepted && Marks(enemy) == 1 && Left(table.Mount) == 0, "marked, one use spent: accepted " + accepted + ", marks " + Marks(enemy) + ", left " + Left(table.Mount) + ", casts " + table.Casts(SmiteOf(table.Mount)) + ", costs " + Costs());
        table.Check(Swift(table.Rider) == 0 && Table.Standard(table.Rider) == 0 && Table.Walked(table.Rider) == 0, "the rider pays nothing: " + Costs());
        table.Check(Costs() == "0/0/0 6/0/0", "the animal pays its swift action alone, once: " + Costs());
        if (kind != "a second time") return;
        var paid = Costs();
        // The game's own click does not ask for the uses, its order does.
        table.Check(SmiteOf(table.Mount).CanTarget(another), "the other enemy could still be marked; only the use is gone");
        Runner.Measured("a second click, at another evil enemy: accepted " + Click(SmiteOf(table.Mount), another));
        table.Seconds(2);
        table.Check(table.Idle, "no order is left waiting");
        table.Check(Marks(enemy) == 1 && Marks(another) == 0 && Left(table.Mount) == 0, "the first mark alone stands");
        table.Check(Costs() == paid, "the swift action stays spent, neither given back nor paid twice, and nobody pays anything else: " + Costs() + ", before " + paid);
        table.Check(table.Casts(SmiteOf(table.Mount)) == 1, "it was cast once: " + table.Casts(SmiteOf(table.Mount)));
    }

    [Scenario("Another ability of the animal is not admitted in the pair's turn through the exception for Celestial Smite", "Swift", "Standard")]
    static void OtherAbilities(string kind)
    {
        Begin(mounted: true);
        var enemy = table.World.Enemy("Enemy", 6, 0);
        var blueprint = table.World.Blueprint<BlueprintAbility>("a trick", made =>
        {
            made.Type = AbilityType.Extraordinary; made.ActionType = kind == "Swift" ? UnitCommand.CommandType.Swift : UnitCommand.CommandType.Standard;
            made.Range = AbilityRange.Long; made.CanTargetEnemies = true; made.Animation = Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
        });
        var trick = ((Kingmaker.UnitLogic.Abilities.Ability)table.Mount.Descriptor.Abilities.AddFact(blueprint, null)).Data;
        table.Fight(table.Rider, table.Mount, enemy);
        table.Frames(5);
        var order = new UnitUseAbility(trick, enemy);
        table.Gives(table.Mount, order);
        table.Seconds(2);
        table.Check(table.Casts(trick) == 0 && !order.IsActed, "it is not carried out");
        table.Check(Costs() == "0/0/0 0/0/0", "and nothing is paid: " + Costs());
    }
}
