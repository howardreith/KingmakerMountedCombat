using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Newtonsoft.Json.Linq;

// The compiled native plan engine on genuine Kingmaker rules: the product's own trace and dice patch observe and steer the installed
// assembly's rulebook, event bus and die method. Only what needs a loaded world is stubbed, each named below. Offline evidence only.
public static class CavalierPlanProbe
{
    const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static int passed, failed;
    static Assembly kmc;
    static readonly List<string> faults = new List<string>();
    static void Check(bool ok, string text) { if (ok) { passed++; Console.WriteLine("    PASS " + text); } else { failed++; Console.WriteLine("    FAIL " + text); } }
    static Type K(string name) { return kmc.GetType("KingmakerMountedCombat." + name, true); }
    static object Blank(Type t) { return FormatterServices.GetUninitializedObject(t); }
    static T Blank<T>() { return (T)Blank(typeof(T)); }
    static void Set(object obj, string name, object value)
    {
        for (Type type = obj.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, F) ?? type.GetField("<" + name + ">k__BackingField", F);
            if (field != null) { field.SetValue(obj, value); return; }
        }
        throw new MissingFieldException(obj.ToString(), name);
    }
    static object Get(object obj, string name)
    {
        for (Type type = obj.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, F); if (field != null) return field.GetValue(obj);
            PropertyInfo property = type.GetProperty(name, F); if (property != null) return property.GetValue(obj, null);
        }
        throw new MissingMemberException(obj.ToString(), name);
    }

    // ---- stubs: the unloaded world
    public static bool Skip() { return false; }
    public static bool NativeFault(Exception ex) { faults.Add(ex.GetType().Name); return false; }
    public static bool No(ref bool __result) { __result = false; return false; }
    // The native die method asks Unity's own random number and cannot even be compiled outside the engine. Its three callers keep their code
    // and ask this one instead, which has the same signature; the product patches whichever method it is given.
    static int nativeRolls;
    public static int Die(int rolls, DiceType dice) { nativeRolls++; int sum = 0; while (rolls-- > 0) sum += 2; return sum; }
    public static int Formula(DiceFormula formula) { return Die(formula.Rolls, formula.Dice); }
    public static IEnumerable<Harmony12.CodeInstruction> WithoutEngine(IEnumerable<Harmony12.CodeInstruction> code)
    {
        foreach (var i in code)
        {
            var called = i.operand as MethodInfo;
            if (called != null && called.DeclaringType == typeof(RulebookEvent.Dice) && called.Name == "D") i.operand = typeof(CavalierPlanProbe).GetMethod("Formula", F);
            yield return i;
        }
    }
    public static bool NormalCrits(ref Kingmaker.UI.SettingsUI.CriticalHitPower __result) { __result = Kingmaker.UI.SettingsUI.CriticalHitPower.Normal; return false; }

    static UnitEntityData Unit(string id)
    {
        var unit = Blank<UnitEntityData>(); var descriptor = Blank<UnitDescriptor>(); var stats = Blank<CharacterStats>();
        Set(stats, "Initiative", Blank(typeof(CharacterStats).GetField("Initiative", F).FieldType));
        Set(unit, "Descriptor", descriptor); Set(unit, "UniqueId", id); Set(descriptor, "Unit", unit); Set(descriptor, "Stats", stats); Set(descriptor, "State", Blank<UnitState>());
        return unit;
    }

    static string Refused(Action action) { try { action(); return null; } catch (TargetInvocationException error) { return error.InnerException.Message; } }

    static IEnumerator Inner(List<string> log) { try { log.Add("inner"); yield return null; log.Add("never"); } finally { log.Add("inner closed"); } }
    static IEnumerator Outer(List<string> log) { try { log.Add("outer"); yield return Inner(log); } finally { log.Add("outer closed"); } }

    static void Selection()
    {
        Type request = K("Diagnostics.RuntimeRequest"), selection = K("Diagnostics.CavalierPlanSelection"), host = K("Diagnostics.RuntimeAutomationHost");
        Func<string, string, bool> declared = (scenario, run) => (bool)request.GetMethod("IsDeclaredCavalierCombat", F).Invoke(null, new object[] { scenario, run });
        Check(declared("cavalier-plan", "cav04-plan-mighty-l11-01") && declared("cavalier-plan", "cav08-plan-a-04"), "a plan run of the declared shape is a combat run");
        foreach (string run in new[] { "cav04-plan-mighty-l11-05", "cav03-plan-a-01", "cav09-plan-a-01", "cav04-plan--01", "cav04-plan-A-01", "cav04-plan-a-01x", "cav04-mighty-l11-01", "" })
            Check(!declared("cavalier-plan", run), "the run '" + run + "' is refused");
        Check(!declared("cavalier-banner-aura", "cav04-plan-mighty-l11-01"), "a plan run belongs to no other scenario");
        Func<string, string> hash = text => (string)selection.GetMethod("Hash", F).Invoke(null, new object[] { text });
        Func<string, string, string, object> make = (name, text, manifest) =>
        {
            object s = Activator.CreateInstance(selection); Set(s, "Name", name); Set(s, "Text", text); Set(s, "Manifest", manifest); Set(s, "Sha256", hash(text)); Set(s, "ManifestSha256", hash(manifest)); return s;
        };
        Func<string, string> listed = text => "{\"schema\":1,\"plans\":[{\"name\":\"p\",\"sha256\":\"" + hash(text) + "\",\"runs\":[\"cav04-plan-p-01\"]}]}";
        const string plan = "{\"name\":\"p\",\"steps\":[]}";
        Func<object, string, string> read = (s, run) => Refused(() => host.GetMethod("PlanListed", F).Invoke(null, new[] { s, run }));
        Check(hash("a\n") == "87428fc522803d31065e7bce3cf03fe475096631e5e07bbd7a0fde60c4cf25c7", "the plan hash is the SHA-256 of its UTF-8 text");
        Check(read(make("p", plan, listed(plan)), "cav04-plan-p-01") == null, "a listed plan is read for its listed run");
        Check(read(make("p", plan, listed(plan)), "cav04-plan-p-02") != null, "a listed plan is refused for an unlisted run");
        Check(read(make("p", plan + " ", listed(plan)), "cav04-plan-p-01") != null, "an altered plan is refused even with its own correct hash");
        Check(read(make("q", plan, listed(plan)), "cav04-plan-p-01") != null, "another name is refused");
        object stale = make("p", plan, listed(plan)); Set(stale, "Text", plan + " ");
        Check(!(bool)Get(stale, "Exact") && read(stale, "cav04-plan-p-01") != null, "a text that is not its declared hash is refused");
        object carriage = make("p", plan + "\r\n", listed(plan + "\r\n"));
        Check(!(bool)Get(carriage, "Exact"), "a text with CRLF line endings is refused");
        Check(read(null, "cav04-plan-p-01") != null, "a missing plan is refused");
    }

    static void Vocabulary()
    {
        MethodInfo shape = K("Diagnostics.RuntimeAutomationHost").GetMethod("PlanCheckShape", F);
        Func<string, string> check = json => Refused(() => shape.Invoke(null, new object[] { JObject.Parse(json) }));
        Check(check("{\"id\":\"a\",\"do\":\"mount\",\"actor\":\"rider\",\"dice\":[]}") == null, "a known step is accepted");
        Check(check("{\"id\":\"a\",\"do\":\"grant\",\"actor\":\"rider\"}") != null && check("{\"id\":\"a\",\"do\":\"mount\",\"actor\":\"rider\",\"free\":true}") != null && check("{\"do\":\"mount\"}") != null,
            "an unknown step, an unknown property and a step without an ID are refused before anything native");
        var log = new List<string>();
        var flat = (IEnumerator)K("Diagnostics.RuntimeAutomationHost").GetMethod("PlanFlatten", F).Invoke(null, new object[] { Outer(log) });
        flat.MoveNext(); ((IDisposable)flat).Dispose();
        Check(string.Join(",", log) == "outer,inner,inner closed,outer closed", "an interrupted step tree closes innermost first");
    }

    static void Trace()
    {
        UnitEntityData rider = Unit("id-rider"), target = Unit("id-target"), stranger = Unit("id-stranger");
        Type type = K("Diagnostics.CavalierPlanTrace");
        Func<UnitEntityData, string> name = unit => unit == null ? null : unit == rider ? "rider" : unit == target ? "t1" : null;
        int frame = 5;
        var pinned = (MethodInfo)type.GetProperty("NativeDie", F).GetValue(null, null);
        Check(pinned != null && pinned.DeclaringType == typeof(RulebookEvent.Dice) && pinned.IsPrivate && pinned.Name == "D", "the native die method is the pinned private one of 2.1.7b");
        MethodInfo die = typeof(CavalierPlanProbe).GetMethod("Die", F);
        Func<int> patches = () => { try { var info = Harmony12.HarmonyInstance.Create("kmc.test.read").GetPatchInfo(die); return info == null ? 0 : info.Prefixes.Count + info.Postfixes.Count; } catch (NullReferenceException) { return 0; /* the installed Harmony 1 adapter answers so for a method never patched */ } };
        Check(patches() == 0, "no die patch exists outside a plan");
        object trace = Activator.CreateInstance(type, F, null, new object[] { die, name, (Func<int>)(() => frame) }, null);
        try
        {
            Check(patches() == 2, "the plan patches the one native die method");
            Check(Refused(() => Activator.CreateInstance(type, F, null, new object[] { die, name, (Func<int>)(() => frame) }, null)) != null, "a second trace is refused while one is active");
            Func<JArray> events = () => (JArray)Get(trace, "Events");
            Func<string, JObject[]> of = kind => events().Cast<JObject>().Where(e => (string)e["k"] == kind).ToArray();
            MethodInfo declare = type.GetMethod("Declare", F);
            Set(trace, "Step", "s1");
            declare.Invoke(trace, new object[] { rider, "initiative", 20, new[] { 17, 4 } });
            var first = Rulebook.Trigger(new RuleInitiativeRoll(rider));
            Check((int)first.D20 == 17 && first.Result == 17, "a declared d20 is the native rule's own die");
            JObject rolled = of("die").Single(), init = of("init").Single();
            Check((int)rolled["value"] == 17 && (int)rolled["forced"] == 1 && (string)rolled["by"] == "rider" && (string)rolled["roll"] == "initiative" && (int)rolled["rule"] == (int)init["id"] && (string)rolled["step"] == "s1",
                "the trace marks it as declared and ties it to its rule");
            int before = nativeRolls;
            Check((int)Rulebook.Trigger(new RuleInitiativeRoll(target)).D20 == 2 && nativeRolls == before + 1 && (int)Get(trace, "Unused") == 1 && of("die").Last()["forced"] == null, "another unit's roll is the native die, recorded and not marked");
            Check((int)Rulebook.Trigger(new RuleInitiativeRoll(rider)).D20 == 4 && (int)Get(trace, "Unused") == 0, "values are returned in order and once");
            before = nativeRolls;
            Check((int)Rulebook.Trigger(new RuleInitiativeRoll(rider)).D20 == 2 && nativeRolls == before + 1, "a used-up declaration leaves the next native die alone");

            Set(trace, "Step", "s2");
            declare.Invoke(trace, new object[] { rider, "dice", 4, new[] { 3 } });
            declare.Invoke(trace, new object[] { null, "damage", 8, new[] { 5, 6, 7 } });
            declare.Invoke(trace, new object[] { rider, "damage", 6, new[] { 2 } });
            Check((int)Rulebook.Trigger(new RuleRollDice(rider, new DiceFormula(1, DiceType.D4))).Result == 3, "a native dice rule of its own (a duration) is declared as dice");
            var weapon = new PhysicalDamage(new DiceFormula(1, DiceType.D8)); weapon.AddBonus(9); weapon.CriticalModifier = 3;
            var fire = new EnergyDamage(new DiceFormula(1, DiceType.D6), Kingmaker.Enums.Damage.DamageEnergyType.Fire);
            var bundle = new DamageBundle(weapon, fire); Set(bundle, "WeaponDamage", weapon);
            var deal = new RuleDealDamage(rider, target, bundle);
            var calc = Rulebook.Trigger(new RuleCalculateDamage(deal));
            Check(calc.CalculatedDamage.Sum(v => v.FinalValue) == 5 + 6 + 7 + 27 + 2, "a multiplied weapon chunk rolls its dice three times and the energy once");
            JObject row = of("calc").Single(); var chunks = (JArray)row["chunks"];
            Check((int)chunks[0]["critical"] == 3 && (bool)chunks[0]["weapon"] && (int)chunks[0]["before"] == 45 && (string)chunks[0]["dice"] == "1d8" && (string)chunks[1]["type"] == "Fire" && !(bool)chunks[1]["weapon"] &&
                chunks[1]["critical"].Type == JTokenType.Null && (int)chunks[1]["after"] == 2, "each chunk is recorded with its dice, bonus, multiplier and totals");
            Check(of("die").Count(e => (string)e["roll"] == "damage" && (int)e["rule"] == (int)row["id"] && e["forced"] != null) == 4, "every damage die is tied to its calculation");
            declare.Invoke(trace, new object[] { rider, "dice", 4, new[] { 9 } });
            Check((int)Rulebook.Trigger(new RuleRollDice(rider, new DiceFormula(1, DiceType.D4))).Result == 2 && ((JArray)Get(trace, "Errors")).Count == 1, "an impossible value is a recorded fault, never a result");
            int count = events().Count;
            Rulebook.Trigger(new RuleCalculateDamage(new RuleDealDamage(stranger, stranger, new DamageBundle(new PhysicalDamage(DiceFormula.Zero)))));
            Check(events().Count == count, "rules between unnamed units are not recorded");
            Check(((JArray)Get(trace, "Forced")).Count == 5 && events().Cast<JObject>().Select((e, i) => (int)e["n"] == i + 1).All(x => x), "declarations are listed and events numbered without gaps");
        }
        finally { ((IDisposable)trace).Dispose(); }
        Check((bool)Get(trace, "DiceReleased") && patches() == 0, "disposal removes the die patch");
        Check(faults.Count == 0, "no native handler fault was swallowed: " + string.Join(",", faults));
        int after = ((JArray)Get(trace, "Events")).Count; Rulebook.Trigger(new RuleInitiativeRoll(rider));
        Check(((JArray)Get(trace, "Events")).Count == after, "a disposed trace observes nothing");
    }

    public static int Run(Assembly product)
    {
        kmc = product; passed = 0; failed = 0; faults.Clear();
        var harmony = Harmony12.HarmonyInstance.Create("kmc.test.cavalier.plan");
        Type gameType = typeof(Game);
        harmony.Patch(gameType.GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Skip", F)), null, null);
        Action<MethodBase, string> stub = (method, with) => { if (method == null) throw new MissingMethodException(with); harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod(with, F)), null, null); };
        var game = Blank<Game>(); Set(game, "Rulebook", new Rulebook());
        var player = Blank<Player>(); Set(player, "Difficulty", Blank(typeof(Player).GetField("Difficulty", F).FieldType));
        var state = Blank(typeof(Game).GetField("State", F).FieldType); Set(state, "PlayerState", player); Set(game, "State", state);
        Set(game, "TimeController", Blank(typeof(Game).GetField("TimeController", F).FieldType));
        var held = gameType.GetField("s_Instance", F).GetValue(null);
        try
        {
            gameType.GetField("s_Instance", F).SetValue(null, game);
            foreach (MethodInfo caller in new[] { typeof(RuleRollDice).GetMethod("Roll", F), typeof(RuleRollD20).GetMethod("Roll", F), typeof(RuleCalculateDamage).GetMethod("Roll", F) })
                harmony.Patch(caller, null, null, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("WithoutEngine", F)));
            stub(typeof(TurnBased.Controllers.CombatController).GetMethod("IsInTurnBasedCombat", F), "No");
            stub(typeof(GameDifficulty).GetMethod("get_CritsOnParty", F), "NormalCrits"); stub(typeof(UnitEntityData).GetMethod("get_IsPlayerFaction", F), "No");
            foreach (MethodInfo log in typeof(UberDebug).GetMethods(F).Where(m => m.Name == "LogException" && m.GetParameters()[0].ParameterType == typeof(Exception) && m.GetParameters()[0].Name == "ex")) stub(log, "NativeFault");
            Selection(); Vocabulary(); try { Trace(); } catch (Exception error) { Check(false, "the trace part ended: " + error); }
        }
        finally { harmony.UnpatchAll("kmc.test.cavalier.plan"); gameType.GetField("s_Instance", F).SetValue(null, held); }
        Console.WriteLine("  Native plan engine probe: PASS=" + passed + " FAIL=" + failed);
        return failed == 0 && passed > 0 ? 0 : 1;
    }
}
