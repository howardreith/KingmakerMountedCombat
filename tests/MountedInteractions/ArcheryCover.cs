using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using UnityEngine;

// The same attacks with the installed Proper Flanking 2 and without it. Its assembly and its settings are only read. Its own hooks run as
// Harmony finds them in it; its blueprints are not made, since there is no library here to make them in, so what it writes into the roll has
// stand-ins for names. Call of the Wild, which it needs, is loaded and not started: its own hooks on the game are only listed.
static partial class Archery
{
    private const string FlankingOwner = "ProperFlanking2", FirstOwner = "KingmakerMountedCombat";
    private static Assembly flanking, wild;

    private static string InstalledMods => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(typeof(Game).Assembly.Location), "..", "..", "Mods"));

    private static Assembly Installed(string mod, string file)
    {
        var path = Path.Combine(InstalledMods, mod, file);
        if (!File.Exists(path)) throw new InvalidOperationException("This comparison needs the installed " + mod + ", which is not there: nothing is shown.");
        return Assembly.LoadFrom(path);
    }

    private static void TakeWild()
    {
        AppDomain.CurrentDomain.AssemblyResolve += (sender, wanted) => new AssemblyName(wanted.Name).Name == "CallOfTheWild" ? wild : null;
        wild = Installed("CallOfTheWild", "CallOfTheWild.dll");
    }

    // As the mod manager starts it, without the library.
    private static void TakeFlanking()
    {
        TakeWild();
        typeof(UnityModManagerNet.UnityModManager).GetProperty("modsPath", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).SetValue(null, InstalledMods, null);
        flanking = Installed("ProperFlanking2", "ProperFlanking20.dll");
        HarmonyInstance.Create(FlankingOwner).PatchAll(flanking);
        const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var cover = flanking.GetType("ProperFlanking20.Cover", true); var settings = flanking.GetType("ProperFlanking20.Main", true).GetField("settings", any).GetValue(null);
        Action<string, object> put = (name, value) => cover.GetField(name, any).SetValue(null, value);
        put("cover_ac_bonus", settings.Get("soft_cover_ac_bonus")); put("partial_cover_ac_bonus", settings.Get("partial_soft_cover_ac_bonus"));
        foreach (var name in new[] { "soft_cover_fact", "partial_soft_cover_fact", "veering_fact" }) { var named = ScriptableObject.CreateInstance<BlueprintUnitFact>(); named.name = name; put(name, new Fact(named)); }
        put("veering", ScriptableObject.CreateInstance<BlueprintWeaponEnchantment>());
    }

    // Who covers whom, asked of the other mod itself.
    private static int Covers(UnitEntityData cover, UnitEntityData target, UnitEntityData attacker, Kingmaker.RuleSystem.AttackType type) =>
        Convert.ToInt32(flanking.GetType("ProperFlanking20.Cover", true).GetMethod("providesCoverToFrom", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { cover, target, attacker, type }));

    private static long Excluded => (long)AppDomain.CurrentDomain.GetAssemblies().Single(one => one.GetName().Name == "KingmakerMountedCombat").GetType("KingmakerMountedCombat.Integration.ProperFlankingCoverCompatibility", true)
        .GetProperty("ActiveExcludedContributions", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null, null);

    private static UnitEntityData friend;
    private static void Stands(float x, float z)
    {
        table.Moves(friend, x, z);
        table.Frames(2);
    }

    private static int Soft(RuleAttackRoll roll) => roll.ACRule.BonusSources.Sum(source => source.Bonus);

    [Scenario("The same shot with and without Proper Flanking 2: the archer's own animal is no cover for the enemy, somebody else in the way is, mounted as on foot",
        "mounted, nobody between, without", "mounted, nobody between, with", "on foot, nobody between, without", "on foot, nobody between, with",
        "mounted, friend between, without", "mounted, friend between, with", "on foot, friend between, without", "on foot, friend between, with",
        "mounted, friend partly between, without", "mounted, friend partly between, with", "on foot, friend partly between, without", "on foot, friend partly between, with",
        "on foot, the animal between, without", "on foot, the animal between, with")]
    static void Cover(string kind)
    {
        var part = kind.Split(new[] { ", " }, StringSplitOptions.None); var with = part[2] == "with";
        Meet(part[0], 12, "bow", with ? "after" : null, part[1].StartsWith("friend"));
        // The animal without its rider is somebody in the way like any other.
        if (!mounted) { if (part[1] == "the animal between") table.Moves(table.Mount, 6, 0); else table.Moves(table.Mount, 0, 9); table.Frames(2); }
        if (part[1].StartsWith("friend")) Stands(table.Rider.Position.x + 6, part[1].StartsWith("friend partly") ? 0.6f : 0);
        var least = with ? Excluded : 0;
        Aim();
        table.Seconds(7);
        Tell(kind);
        var expected = !with || part[1] == "nobody between" ? 0 : part[1].StartsWith("friend partly") ? 2 : 4;
        foreach (var shot in shots.Told) Runner.Measured("armour class " + shot.Roll.TargetAC + ", of it cover " + Soft(shot.Roll) + ", attack bonus " + shot.Roll.AttackBonus);
        table.Check(shots.Told.Count == Shooting && shots.Told.All(shot => shot.Roll.Initiator == table.Rider && shot.Roll.Target == enemy), "three shots at the enemy");
        table.Check(shots.Told.All(shot => Soft(shot.Roll) == expected && shot.Roll.TargetAC == enemy.Stats.AC.ModifiedValue + expected), "the cover of the one who stands there, and no other: " + expected);
        // What the animal would have been without the mod's own correction.
        if (with) Runner.Measured("Proper Flanking's own count for the animal " + Covers(table.Mount, enemy, table.Rider, Kingmaker.RuleSystem.AttackType.Ranged) + ", left out " + (Excluded - least) + " time(s)");
        if (with && mounted) table.Check(Covers(table.Mount, enemy, table.Rider, Kingmaker.RuleSystem.AttackType.Ranged) != 0 && Excluded > least, "the animal is in the way by Proper Flanking's own count, and is left out");
        if (with && !mounted) table.Check(Excluded == least, "on foot nothing is left out");
        Lawful(table.Rider, 1, Shooting, "the rider");
        Lawful(table.Mount, 0, 0, "the animal");
        Over();
    }

    // Each time the enemy was asked for an attack of opportunity in earnest: how many it had before and after, and what came of it.
    private static readonly List<string> asks = new List<string>();
    private static void Asked(Kingmaker.Controllers.Combat.UnitCombatState __instance, UnitEntityData target, bool simulate, out int __state) => __state = __instance.AttackOfOpportunityCount;
    private static void Answered(Kingmaker.Controllers.Combat.UnitCombatState __instance, UnitEntityData target, bool simulate, bool __result, int __state)
    {
        if (__instance.Unit != enemy) return;
        // A question only, which costs nothing.
        if (simulate) { if (__state != __instance.AttackOfOpportunityCount) asks.Add("a mere question cost one"); return; }
        asks.Add(target.UniqueId + " " + (__result ? "struck at" : "refused") + " " + __state + " to " + __instance.AttackOfOpportunityCount);
    }

    [Scenario("An enemy beside the archer strikes at the shot with and without Proper Flanking 2, and somebody standing between the two stops it, mounted as on foot",
        "mounted, nobody near, without", "mounted, nobody near, with", "on foot, nobody near, without", "on foot, nobody near, with",
        "mounted, friend near, without", "mounted, friend near, with", "on foot, friend near, without", "on foot, friend near, with",
        "mounted, nobody near, with, started first", "mounted, friend near, with, started first")]
    static void CoverReaction(string kind)
    {
        var part = kind.Split(new[] { ", " }, StringSplitOptions.None); var with = part[2] == "with";
        Meet(part[0], 1.4f, "bow", part.Length > 3 ? "before" : with ? "after" : null, part[1] == "friend near");
        var least = with ? Excluded : 0;
        enemy.Body.PrimaryHand.InsertItem(new Kingmaker.Items.ItemEntityWeapon(Copy(plain, "the enemy's club")));
        if (!mounted) table.Moves(table.Mount, 0, 9);
        if (part[1] == "friend near") Stands((table.Rider.Position.x + enemy.Position.x) / 2, 0.7f);
        // Ready to strike back, as after its own turn.
        enemy.Stats.AttackOfOpportunityCount.BaseValue = 1; enemy.CombatState.AttackOfOpportunityCount = 1; enemy.CombatState.Cooldown.Initiative = 0;
        // Before every other hook and after all of them.
        Func<string, int, HarmonyMethod> hook = (name, priority) => new HarmonyMethod(typeof(Archery).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)) { prioritiy = priority };
        HarmonyInstance.Create("kmc.tests.reactions").Patch(typeof(Kingmaker.Controllers.Combat.UnitCombatState).GetMethod("AttackOfOpportunity"), hook("Asked", 1000), hook("Answered", -1000));
        asks.Clear();
        table.Frames(3);
        Aim();
        table.Seconds(7);
        Tell(kind);
        Runner.Measured("struck at the shooter: " + string.Join(", ", shots.Reactions.Select(roll => roll.Initiator.UniqueId + ">" + roll.Target.UniqueId + " cover " + Soft(roll)).ToArray()) + "; engaged by " + string.Join(", ", table.Rider.CombatState.EngagedBy.Select(unit => unit.UniqueId).ToArray()));
        var refused = with && part[1] == "friend near";
        table.Check(shots.Reactions.Count == (refused ? 0 : 1) && shots.Reactions.All(roll => roll.Initiator == enemy && roll.Target == table.Rider && Soft(roll) == 0), "one attack of opportunity at the shooter, none through somebody else");
        Runner.Measured("the enemy was asked: " + string.Join(", ", asks.ToArray()));
        table.Check(asks.Count(ask => ask == "Rider struck at 1 to 0") == (refused ? 0 : 1) && asks.All(ask => ask == "Rider struck at 1 to 0" || ask == (refused ? "Rider refused 1 to 1" : "Rider refused 0 to 0")) && (!refused || asks.Count > 0),
            "the one it strikes with is spent for it, and none when the other mod refuses");
        table.Check(enemy.CombatState.AttackOfOpportunityCount == (refused ? 1 : 0), "and that is what it has left: " + enemy.CombatState.AttackOfOpportunityCount);
        table.Check(By(table.Rider) == Shooting, "the shots are made");
        Lawful(table.Rider, 1, Shooting, "the rider");
        Lawful(table.Mount, mounted ? 1 : 0, Biting, "the animal");
        Over();
        if (with) table.Check(Excluded > least == mounted, "the animal alone would have stopped it, and is left out; on foot nothing is");
    }

    // The feat's own part, from Call of the Wild, which also decides without Proper Flanking.
    private static BlueprintFeature Coordinated()
    {
        var part = (BlueprintComponent)ScriptableObject.CreateInstance(wild.GetType("CallOfTheWild.TeamworkMechanics.CoordinatedShotAttackBonus", true));
        var feat = table.World.Blueprint<BlueprintFeature>("Coordinated Shot", made => { made.Groups = new FeatureGroup[0]; made.ComponentsArray = new[] { part }; });
        part.Set("AttackBonus", 1).Set("AdditionalFlankBonus", 1).Set("CoordinatedShotFact", feat);
        return feat;
    }

    [Scenario("Coordinated Shot with somebody who has it too and fights the enemy, with and without Proper Flanking 2: a friend beyond the enemy, a friend in the way, and the archer's own animal",
        "mounted, friend beyond, without", "mounted, friend beyond, with", "on foot, friend beyond, without", "on foot, friend beyond, with",
        "mounted, friend between, without", "mounted, friend between, with", "on foot, friend between, without", "on foot, friend between, with",
        "mounted, the animal, without", "mounted, the animal, with", "mounted, the animal and an enemy behind it, without", "mounted, the animal and an enemy behind it, with")]
    static void CoverCoordinated(string kind)
    {
        var part = kind.Split(new[] { ", " }, StringSplitOptions.None); var with = part[2] == "with"; var animal = part[1].StartsWith("the animal"); var behind = part[1].EndsWith("behind it");
        Meet(part[0], behind ? -1.4f : animal ? 1.4f : 8, "bow", with ? "after" : "alone", !animal);
        var feat = Coordinated();
        table.Rider.Descriptor.AddFact(feat);
        if (animal) table.Mount.Descriptor.AddFact(feat);
        else { Stands(enemy.Position.x + (part[1] == "friend beyond" ? 1.2f : -1.2f), 0); friend.Descriptor.AddFact(feat); }
        table.Frames(5);
        Aim();
        table.Seconds(7);
        Tell(kind);
        Runner.Measured("the enemy is fought by " + string.Join(", ", enemy.CombatState.EngagedBy.Select(unit => unit.UniqueId).ToArray()));
        Func<Shot, int> bonus = shot => shot.Roll.AttackBonusRule.BonusSources.Where(source => source.Source != null && source.Source.Blueprint == feat).Sum(source => source.Bonus);
        Runner.Measured("Coordinated Shot gives " + string.Join(", ", shots.Told.Where(shot => shot.Roll.Initiator == table.Rider).Select(shot => bonus(shot) + "").ToArray()));
        if (animal && with) Runner.Measured("the animal is in the way by Proper Flanking's own count: " + Covers(table.Mount, enemy, table.Rider, Kingmaker.RuleSystem.AttackType.Ranged));
        var expected = with && part[1] == "friend between" ? 0 : 1;
        table.Check(enemy.CombatState.EngagedBy.SequenceEqual(new[] { animal ? table.Mount : friend }), "only the one who has the feat too fights the enemy");
        table.Check(By(table.Rider) == Shooting && shots.Told.Where(shot => shot.Roll.Initiator == table.Rider).All(shot => bonus(shot) == expected), "every shot has the feat's bonus, unless its other owner is in the way and Proper Flanking is there: " + expected);
        Lawful(table.Rider, 1, Shooting, "the rider");
        Lawful(table.Mount, animal ? 1 : 0, Biting, "the animal");
        Over();
    }

    private static string Hooks(MethodBase method)
    {
        HarmonyLibrary(); // the manager's Harmony, which the older interface only passes on to
        var all = patchInfo.Invoke(null, new object[] { method });
        if (all == null) return "nobody";
        var told = new List<string>();
        foreach (var kind in new[] { "Prefixes", "Transpilers", "Postfixes" })
        {
            var patches = ((System.Collections.IEnumerable)all.Get(kind)).Cast<object>().ToArray();
            if (patches.Length == 0) continue;
            var array = Array.CreateInstance(patches[0].GetType(), patches.Length);
            patches.CopyTo(array, 0);
            var sorted = (System.Collections.IEnumerable)sort.Invoke(null, new object[] { method, array });
            told.Add(kind.ToLowerInvariant() + " " + string.Join(", ", sorted.Cast<MethodInfo>().Select(one => patches.Where(patch => (MethodInfo)patch.Get("PatchMethod") == one).Select(patch => patch.Get("owner") + " (" + patch.Get("priority") + ")").First()).ToArray()));
        }
        return string.Join("; ", told.ToArray());
    }

    private static MethodInfo patchInfo, sort;
    private static void HarmonyLibrary()
    {
        if (sort != null) return;
        var library = AppDomain.CurrentDomain.GetAssemblies().First(one => one.GetName().Name == "0Harmony");
        patchInfo = library.GetType("HarmonyLib.Harmony", true).GetMethod("GetPatchInfo", BindingFlags.Static | BindingFlags.Public);
        sort = library.GetType("HarmonyLib.PatchProcessor", true).GetMethod("GetSortedPatchMethods", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
    }

    [Scenario("Who hooks what when both mods are there, in the order Harmony runs it, whichever of them starts first", "after", "before")]
    static void CoverOrder(string when)
    {
        Meet("mounted", 12, "bow", when);
        const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var methods = new Dictionary<string, MethodBase>
        {
            { "Cover.hasCoverFrom", flanking.GetType("ProperFlanking20.Cover", true).GetMethod("hasCoverFrom", any) },
            { "Cover.providesCoverToFrom", flanking.GetType("ProperFlanking20.Cover", true).GetMethod("providesCoverToFrom", any) },
            { "RuleCalculateAC.OnTrigger", typeof(RuleCalculateAC).GetMethod("OnTrigger", any) },
            { "RuleCalculateAttackBonus.OnTrigger", typeof(RuleCalculateAttackBonus).GetMethod("OnTrigger", any) },
            { "RuleAttackRoll.OnTrigger", typeof(RuleAttackRoll).GetMethod("OnTrigger", any) },
            { "UnitCombatState.AttackOfOpportunity", typeof(Kingmaker.Controllers.Combat.UnitCombatState).GetMethod("AttackOfOpportunity", any) },
            { "CoordinatedShotAttackBonus.OnEventAboutToTrigger", wild.GetType("CallOfTheWild.TeamworkMechanics.CoordinatedShotAttackBonus", true).GetMethod("OnEventAboutToTrigger", any) }
        };
        var told = methods.ToDictionary(method => method.Key, method => Hooks(method.Value));
        foreach (var method in told) Runner.Measured(method.Key + ": " + method.Value);
        // Call of the Wild is not started here. What it would add to the game's own four, by its own marks.
        foreach (var method in methods.Where(method => method.Value.DeclaringType.Assembly == typeof(Game).Assembly))
            Runner.Measured("Call of the Wild, not started, marks " + method.Key + " " + wild.GetTypes().Count(type =>
            {
                var marks = type.GetCustomAttributes(typeof(HarmonyPatch), false).Cast<HarmonyPatch>().Select(mark => mark.info).ToArray();
                return marks.Any(mark => mark.declaringType == method.Value.DeclaringType) && marks.Any(mark => mark.methodName == method.Value.Name);
            }) + " time(s)");
        string mine = FirstOwner + ".Feasibility (400)", theirs = FlankingOwner + " (400)";
        Func<string, string, string> both = (first, second) => when == "after" ? first + ", " + second : second + ", " + first;
        table.Check(told["Cover.hasCoverFrom"] == "transpilers " + FirstOwner + ".ProperFlankingCover (400)" && told["Cover.providesCoverToFrom"] == "nobody", "the mod corrects one method of Proper Flanking and no other");
        table.Check(told["UnitCombatState.AttackOfOpportunity"] == "prefixes " + both(mine, theirs) + "; postfixes " + mine, "both decide about a reaction, in the order they started");
        table.Check(told["RuleCalculateAC.OnTrigger"] == "prefixes " + theirs && told["RuleCalculateAttackBonus.OnTrigger"] == "transpilers " + theirs && told["CoordinatedShotAttackBonus.OnEventAboutToTrigger"] == "prefixes " + theirs, "the armour class, the attack bonus and Coordinated Shot are Proper Flanking's alone");
    }
}
