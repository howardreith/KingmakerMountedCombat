using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;

// The compiled companion recovery engine without a loaded world: the product's own log, death and autosave leases, landing die, area change, rest
// and custody. Only what needs the engine or a loaded area is replaced, each by name below. Offline evidence only: it shows how the harness judges
// and closes a run, and nothing about what the game does at a rest.
public static class CompanionRecoveryProbe
{
    const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    const string Id = "kmc.test.recovery";
    static int passed, failed;
    static Assembly kmc;
    static Harmony12.HarmonyInstance harmony;
    static Type hostType;
    static void Check(bool ok, string text) { if (ok) { passed++; Console.WriteLine("    PASS " + text); } else { failed++; Console.WriteLine("    FAIL " + text); } }
    static Type K(string name) { return kmc.GetType("KingmakerMountedCombat." + name, true); }
    static object Blank(Type t) { return FormatterServices.GetUninitializedObject(t); }
    static T Blank<T>() { return (T)Blank(typeof(T)); }
    static T Unity<T>(int id) where T : UnityEngine.Object
    {
        var made = Blank<T>(); typeof(UnityEngine.Object).GetField("m_CachedPtr", F).SetValue(made, new IntPtr(id)); return made;
    }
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
    static object Call(object obj, string name, params object[] args) { return obj.GetType().GetMethod(name, F).Invoke(obj, args); }
    static string Reason(Action action)
    {
        try { action(); return null; }
        catch (Exception error) { while (error is TargetInvocationException && error.InnerException != null) error = error.InnerException; return error.Message; }
    }
    static void Stub(MethodBase method, string with)
    {
        if (method == null) throw new MissingMethodException(with);
        harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CompanionRecoveryProbe).GetMethod(with, F)), null, null);
    }

    // ---- stubs: the clock, the loaded world and its settings
    static int frame; static string saved; static bool peace = true, settled = true, dialog, admissionFails; static BlueprintArea area; static string root;
    static readonly Dictionary<string, BlueprintScriptableObject> library = new Dictionary<string, BlueprintScriptableObject>();
    static Kingmaker.Blueprints.Root.BlueprintRoot blueprintRoot; static Action<BlueprintAreaEnterPoint> load; static Func<IEnumerator> camp;
    public static bool Yes(ref bool __result) { __result = true; return false; }
    public static bool No(ref bool __result) { __result = false; return false; }
    public static bool Quiet() { return false; }
    public static bool Nothing(ref string __result) { __result = null; return false; }
    // A whole look at a unit reads its progression, body and buffs, which these units have not; who and when is all that is asked here.
    public static bool Life(UnitEntityData unit, ref JObject __result) { __result = new JObject { { "id", unit.UniqueId }, { "frame", frame } }; return false; }
    public static bool Peace(ref bool __result) { __result = peace; return false; }
    public static bool Settled(ref bool __result) { __result = settled; return false; }
    public static bool Dialog(ref bool __result) { __result = dialog; return false; }
    public static bool Saved(ref string __result) { __result = saved; return false; }
    public static bool SavedAt(ref string __result) { __result = root; return false; }
    public static bool Root(ref Kingmaker.Blueprints.Root.BlueprintRoot __result) { __result = blueprintRoot; return false; }
    public static bool Area(ref BlueprintArea __result) { __result = area; return false; }
    public static bool Mode(ref GameModeType __result) { __result = GameModeType.Default; return false; }
    public static bool Book(string assetId, ref BlueprintScriptableObject __result) { BlueprintScriptableObject found; library.TryGetValue(assetId, out found); __result = found; return false; }
    public static bool Load(BlueprintAreaEnterPoint areaEnterPoint) { load(areaEnterPoint); return false; }
    public static bool Camp(ref IEnumerator __result) { __result = camp(); return false; }
    // The files and the world of a whole admission are CavalierPlanProbe's; here it stands or not, and one that was led astray is the product's own.
    public static bool Admission(object __instance) { if ((bool)Get(__instance, "astray")) return true; if (admissionFails) throw new InvalidOperationException("Load identity mismatch"); return false; }

    static UnitEntityData Unit(string id)
    {
        var unit = Blank<UnitEntityData>(); var descriptor = Blank<UnitDescriptor>(); var state = Blank<UnitState>(); Set(state, "ResurrectOnRest", Activator.CreateInstance(typeof(UnitState).GetField("ResurrectOnRest", F).FieldType));
        Set(unit, "Descriptor", descriptor); Set(unit, "UniqueId", id); Set(descriptor, "Unit", unit); Set(descriptor, "State", state);
        return unit;
    }

    public static int Run(Assembly product)
    {
        kmc = product; passed = failed = 0; hostType = K("Diagnostics.RuntimeAutomationHost"); harmony = Harmony12.HarmonyInstance.Create(Id);
        Stub(typeof(Game).GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), "Quiet");
        var game = Blank<Game>(); var player = Blank<Player>(); var state = Blank(typeof(Game).GetField("State", F).FieldType);
        Set(player, "Difficulty", Blank(typeof(Player).GetField("Difficulty", F).FieldType)); Set(state, "PlayerState", player); Set(game, "State", state);
        Set(game, "Rulebook", new Rulebook()); foreach (string part in new[] { "TimeController", "RestController", "UI" }) Set(game, part, Blank(typeof(Game).GetField(part, F).FieldType));
        Set(game, "m_CutsceneLock", Activator.CreateInstance(typeof(Game).GetField("m_CutsceneLock", F).FieldType)); Set(game, "SaveManager", Blank<Kingmaker.EntitySystem.Persistence.SaveManager>());
        var instance = typeof(Game).GetField("s_Instance", F); object held = instance.GetValue(null);
        try
        {
            instance.SetValue(null, game);
            foreach (var part in new Dictionary<string, Action> { { "log", () => Log(game) }, { "landing die", () => Landing(game) }, { "leases", () => Leases() }, { "death", () => Death(game) }, { "minds", () => Minds() }, { "pause", () => Pauses(game) }, { "travel", () => Travel(game) }, { "camp", () => Camps(game) }, { "early end", () => Early(game) }, { "letting go", () => LettingGo() }, { "follow", () => Follow(game) }, { "native recovery", () => Native(game) }, { "rest mark", () => Mark(game) } })
                try { part.Value(); } catch (Exception error) { Check(false, "the part '" + part.Key + "' ended: " + error); }
        }
        finally { harmony.UnpatchAll(Id); instance.SetValue(null, held); }
        Console.WriteLine("  Companion recovery engine probe: PASS=" + passed + " FAIL=" + failed);
        return failed == 0 && passed > 0 ? 0 : 1;
    }

    // ---- the log: what stands inside the native calls of a rest and what does not
    static void Log(Game game)
    {
        Type type = K("Diagnostics.CompanionRecoveryLog"); UnitEntityData horse = Unit("id-horse"), dog = Unit("id-dog"), stranger = Unit("id-stranger"); var rest = game.RestController; bool faulty = false;
        horse.Descriptor.State.IsFinallyDead = dog.Descriptor.State.IsFinallyDead = true; dog.Descriptor.State.ResurrectOnRest.Retain();
        UnitEntityData rider = Unit("id-rider"); Set(rider.Descriptor, "m_Pet", (UnitReference)horse); horse.Descriptor.Master = rider;
        Func<UnitEntityData, string> name = u => u == horse ? "horse" : u == dog ? "dog" : null;
        Func<UnitEntityData, JObject> vital = u => { if (faulty) throw new InvalidOperationException("unreadable"); return new JObject { { "id", u.UniqueId }, { "finallyDead", u.Descriptor.State.IsFinallyDead }, { "master", u.Descriptor.Master.Value == null ? null : u.Descriptor.Master.Value.UniqueId }, { "pet", u.Descriptor.Pet == null ? null : u.Descriptor.Pet.UniqueId } }; };
        Func<object> open = () => Activator.CreateInstance(type, F, null, new object[] { name, (Func<int>)(() => frame), (Func<double>)(() => 1.23456), vital, (Func<IEnumerable<UnitEntityData>>)(() => new[] { horse, dog, stranger }) }, null);
        object log = open(); var rows = (JArray)Get(log, "Rows"); var record = (JObject)Get(log, "Record"); MethodInfo recover = typeof(RestController).GetMethod("UseSpells", F), allowed = typeof(Kingmaker.View.UnitMovementAgent).GetMethod("CanMoveInTurnBased", F);
        Func<JObject> last = () => (JObject)rows.Last;
        Action<string, object[]> hook = (hooked, args) => type.GetMethod(hooked, F).Invoke(null, args);
        Action<UnitEntityData, bool> back = (unit, comes) =>
        {
            var args = new object[] { unit.Descriptor, null }; hook("BeforeResurrect", args);
            if (comes) { unit.Descriptor.State.IsFinallyDead = false; ((IUnitResurrectedHandler)log).HandleUnitResurrected(unit); }
            hook("AfterResurrect", new[] { args[0], args[1] });
        };
        try
        {
            Check(harmony.GetPatchInfo(recover).Owners.Count == 1 && !(bool)record["released"], "the native recovery is watched while the log is kept");
            Check(Reason(() => open()) == "A recovery log is already kept", "and by one log only");
            Set(log, "Step", "camp"); frame = 10; hook("BeforeRecover", new object[] { rest }); int call = (int)last()["n"]; var roster = (JArray)last()["roster"];
            Check((int)last()["others"] == 1 && roster.Count == 2 && (string)roster[0]["unit"] == "horse" && (bool)roster[0]["finallyDead"] && (int)roster[0]["resurrectOnRest"] == 0 && (int)roster[1]["resurrectOnRest"] == 1, "the recovery call names both dead companions of the roster and the mark each carries");
            Check((string)roster[0]["is"]["id"] == "id-horse" && (bool)roster[0]["is"]["finallyDead"] && (string)roster[0]["is"]["master"] == "id-rider" && (string)roster[0]["other"]["id"] == "id-rider" && (string)roster[0]["other"]["pet"] == "id-horse" && roster[1]["is"] != null && roster[1]["other"].Type == JTokenType.Null, "and shows each beside its owner in the moment of the choice, also one that will be passed over");
            Set(rider.Descriptor, "m_Pet", new UnitReference()); hook("BeforeRecover", new object[] { rest }); var parted = last()["roster"][0]; Set(rider.Descriptor, "m_Pet", (UnitReference)horse);
            Check((string)parted["is"]["master"] == "id-rider" && (string)parted["other"]["id"] == "id-rider" && (string)parted["other"]["pet"] == null, "an owner who has lost the companion in that moment is seen without it"); rows.Last.Remove(); hook("AfterRecover", new object[] { false });
            hook("BeforeRecover", new object[] { rest }); rows.First.Remove(); rows[0]["n"] = call;
            back(dog, true); var tried = (JObject)rows[1]; var came = (JObject)rows[2];
            Check((string)tried["k"] == "try" && (int)tried["recovery"] == call && (bool)tried["is"]["finallyDead"] && !(bool)tried["left"]["finallyDead"] && (int)tried["done"] == 3 && (string)came["k"] == "resurrected" && (string)came["unit"] == "dog" && (int)came["recovery"] == call, "a revival inside the call carries its number, and the unit before and after");
            hook("AfterRecover", new object[] { false }); Check((int)rows[0]["done"] == 3 && (int)rows[0]["f"] == 10 && (string)rows[0]["step"] == "camp", "the call says where it ended");
            back(horse, true); Check((string)last()["unit"] == "horse" && last()["recovery"] == null, "a revival in the same frame after the call is not the rest's");
            hook("BeforeInterval", new object[] { rest }); int night = (int)last()["n"]; hook("BeforeRecover", new object[] { rest }); Check((int)last()["interval"] == night, "a recovery inside the night names the night");
            // The call throws: its end never comes. What follows in a later frame is not its own.
            frame = 11; back(horse, true); Check(last()["recovery"] == null && last()["interval"] == null, "nothing is laid to a native call that threw in an earlier frame");
            int count = rows.Count; back(stranger, true); ((IUnitFinallyDeadHandler)log).HandleUnitBecameFinallyDead(stranger); Check(rows.Count == count, "nobody the plan does not name gets a row");
            Check((int)Call(log, "Since", 0, "resurrected") == 3 && (int)Call(log, "Since", 3, "resurrected") == 2, "rows are counted from the row asked for");
            faulty = true; ((IUnitFinallyDeadHandler)log).HandleUnitBecameFinallyDead(horse); Check(((string)last()["is"]["fault"]).Contains("unreadable") && record["fault"] == null, "a unit that cannot be read is recorded as that, and the game goes on");
            hook("BeforeRecover", new object[] { null }); Check(((string)record["fault"]).StartsWith("recover: "), "a fault of the record is written into it and never reaches the game");
            // What the game lets a unit walk: seconds, what they are worth at the speed of that moment, and frames; from one moment on, and nobody the plan does not name.
            var walked = type.GetMethod("Walked", F, null, new[] { typeof(UnitEntityData), typeof(float), typeof(float) }, null); var sum = type.GetMethod("Walked", F, null, new[] { typeof(string) }, null); var since = type.GetMethod("Walked", F, null, new[] { typeof(string), typeof(double[]) }, null);
            walked.Invoke(log, new object[] { horse, .5f, 4f }); var held = (double[])sum.Invoke(log, new object[] { "horse" }); walked.Invoke(log, new object[] { horse, .25f, 4f }); walked.Invoke(log, new object[] { horse, .25f, 2f }); walked.Invoke(log, new object[] { stranger, 9f, 9f });
            Check(held[0] == .5 && ((JArray)since.Invoke(log, new object[] { "horse", held })).ToString(Newtonsoft.Json.Formatting.None) == "[0.5,1.5,2]" && ((JArray)since.Invoke(log, new object[] { "dog", new double[3] })).ToString(Newtonsoft.Json.Formatting.None) == "[0.0,0.0,0]", "the time that the game lets a unit walk is counted from the moment asked for, each unit's own");
            Check(harmony.GetPatchInfo(allowed).Owners.Count == 1 && harmony.GetPatchInfo(allowed).Prefixes.Count == 0 && harmony.GetPatchInfo(allowed).Postfixes.Count == 1, "the game's answer to a walking unit is read after it, and never before it");
            int limit = (int)type.GetField("Limit", F).GetValue(null); while (rows.Count < limit) rows.Add(new JObject()); ((IUnitFinallyDeadHandler)log).HandleUnitBecameFinallyDead(horse); Check(rows.Count == limit && (bool)record["overflow"], "a full record takes no more and says so");
        }
        finally { ((IDisposable)log).Dispose(); }
        Func<MethodInfo, bool> free = method => { var patches = harmony.GetPatchInfo(method); return patches == null || patches.Owners.Count == 0; }; Check((bool)record["released"] && free(recover) && free(allowed), "a closed log leaves no patch behind");
        int kept = rows.Count; hook("BeforeRecover", new object[] { rest }); Check(rows.Count == kept, "and writes nothing more"); ((IDisposable)open()).Dispose();
        // A watch that cannot be taken back: the end of the log fails, and does not only note it.
        object stays = open(); Stub(type.GetMethod("Patched", F), "Yes"); string kepts = Reason(() => ((IDisposable)stays).Dispose()); harmony.Unpatch(type.GetMethod("Patched", F), Harmony12.HarmonyPatchType.All, Id);
        Check(kepts != null && kepts.Contains("was not taken back") && !(bool)((JObject)Get(stays, "Record"))["released"], "a watch that stays in the game fails the end of its log: " + kepts);
    }

    // ---- the game's own recovery of the dead (RestController.UseSpells with UnitDescriptor.Resurrect), run as it is on two dead companions of which one is
    // marked: when final death, hit points and life state change, and that the unmarked one is passed over. Replaced: the roster it goes through. The two
    // have no view, blueprint, buffs or place in a world, and nobody casts. No evidence of a rest in the game.
    static List<UnitEntityData> everybody; public static bool Everybody(ref List<UnitEntityData> __result) { __result = everybody; return false; }
    static UnitEntityData Lying(string id, int level, int hitPoints)
    {
        var unit = Unit(id); var d = unit.Descriptor; Set(d, "m_Parts", new UnitPartsManager(d)); Set(d, "Buffs", new Kingmaker.UnitLogic.Buffs.BuffCollection(d)); Set(d, "State", new UnitState(d));
        var progression = Blank<UnitProgressionData>(); Set(progression, "CharacterLevel", level); Set(progression, "Owner", d); Set(d, "Progression", progression);
        var stats = new CharacterStats(d); Set(d, "Stats", stats); foreach (var type in StatTypeHelper.Attributes) foreach (string value in new[] { "m_BaseValue", "PermanentValue", "ModifiedValueRaw", "ModifiedValue" }) Set(stats.GetStat(type), value, 10);
        stats.HitPoints.BaseValue = hitPoints;
        d.State.LifeState = UnitLifeState.Dead; d.State.IsFinallyDead = true; d.Damage = 90; return unit;
    }
    static void Native(Game game)
    {
        Type type = K("Diagnostics.CompanionRecoveryLog"); Set(game.Player, "m_Camping", Blank<Kingmaker.Controllers.Rest.State.CampingState>()); Stub(typeof(Player).GetProperty("AllCharacters", F).GetGetMethod(), "Everybody");
        UnitEntityData rider = Unit("id-rider"), dog = Lying("id-dog", 3, 25), horse = Lying("id-horse", 3, 25), owner = Unit("id-owner"); dog.Descriptor.State.ResurrectOnRest.Retain();
        Set(rider.Descriptor, "m_Pet", (UnitReference)dog); dog.Descriptor.Master = rider; Set(owner.Descriptor, "m_Pet", (UnitReference)horse); horse.Descriptor.Master = owner; everybody = new List<UnitEntityData> { dog, horse };
        Func<UnitEntityData, JObject> vital = u => new JObject { { "id", u.UniqueId }, { "life", u.Descriptor.State.LifeState.ToString() }, { "dead", u.Descriptor.State.IsDead }, { "conscious", u.Descriptor.State.IsConscious }, { "finallyDead", u.Descriptor.State.IsFinallyDead }, { "hp", u.Descriptor.Stats == null ? 0 : u.Descriptor.Stats.HitPoints.ModifiedValue - u.Descriptor.Damage } };
        object log = Activator.CreateInstance(type, F, null, new object[] { (Func<UnitEntityData, string>)(u => u == dog ? "dog" : u == horse ? "horse" : null), (Func<int>)(() => frame), (Func<double>)(() => 1.0), vital, (Func<IEnumerable<UnitEntityData>>)(() => everybody) }, null);
        string why; try { why = Reason(() => typeof(RestController).GetMethod("UseSpells", F).Invoke(game.RestController, null)); } finally { ((IDisposable)log).Dispose(); }
        var rows = ((JArray)Get(log, "Rows")).Cast<JObject>().ToArray(); string kinds = string.Join(",", rows.Select(r => (string)r["k"] + ":" + (string)r["unit"]).ToArray()); Check(why == null && kinds == "recover:,try:dog,resurrected:dog", "the game's own recovery tries the marked companion alone, once: " + kinds + " " + why); if (rows.Length != 3) return;
        var left = rows[1]["left"]; var word = rows[2]["is"]; Check(!(bool)left["finallyDead"] && (bool)left["dead"] && !(bool)left["conscious"] && (int)left["hp"] >= 1 && !(bool)word["finallyDead"] && (bool)word["dead"], "its revival returns with the final death ended and hit points, the life state still Dead: " + left.ToString(Newtonsoft.Json.Formatting.None));
        var ended = (JArray)rows[0]["ended"]; Check((string)ended[0]["unit"] == "dog" && (bool)ended[0]["is"]["conscious"] && !(bool)ended[0]["is"]["dead"] && (int)ended[0]["is"]["hp"] == 1, "and the same call ends with it awake and with one hit point: " + ended[0]["is"].ToString(Newtonsoft.Json.Formatting.None));
        Check((string)ended[1]["unit"] == "horse" && (bool)ended[1]["is"]["finallyDead"] && (int)rows[0]["roster"][1]["resurrectOnRest"] == 0 && (int)rows[0]["roster"][0]["resurrectOnRest"] == 1, "while the one without the mark is passed over and lies as before");
    }

    // ---- the switch of each unit's own mind, which the game writes into a save: its own value for the write, still again after it
    static void Minds()
    {
        UnitEntityData dead = Unit("id-dead"), back = Unit("id-back"), off = Unit("id-off"); FieldInfo mind = typeof(UnitEntityData).GetField("m_AiEnabled", F); MethodInfo minds = hostType.GetMethod("RecoveryMindsOf", F);
        dead.Descriptor.State.LifeState = UnitLifeState.Dead; dead.Descriptor.State.IsFinallyDead = true; foreach (var unit in new[] { dead, back, off }) mind.SetValue(unit, false);
        var own = new Dictionary<UnitEntityData, bool> { { dead, true }, { back, true }, { off, false } }; Func<UnitEntityData, string> name = u => u.UniqueId;
        Func<string> now = () => string.Join(",", new[] { dead, back, off }.Select(u => mind.GetValue(u).ToString()).ToArray());
        var said = (JObject)minds.Invoke(null, new object[] { own, true, name });
        Check(now() == "True,True,False" && said.Count == 3 && (bool)said["id-dead"]["now"] && !(bool)said["id-dead"]["found"] && !(bool)said["id-off"]["now"], "for the write the dead companion and the recovered one have their own minds, and one that was off stays off: " + now());
        said = (JObject)minds.Invoke(null, new object[] { own, false, name });
        Check(now() == "False,False,False" && (bool)said["id-back"]["own"] && (bool)said["id-back"]["found"] && !(bool)said["id-back"]["now"] && dead.Descriptor.State.IsFinallyDead, "after it the plan holds all three again, and nobody's life changed");
    }

    // ---- a companion saved without the mark, dead, under the product's own fixer and then the game's own recovery
    static void Mark(Game game)
    {
        Type type = K("Integration.CompanionRestMark"); Check(type.BaseType == typeof(Kingmaker.UnitLogic.Mechanics.Components.Fixers.FixUnitOnPostLoad) && type.GetMethods(F | BindingFlags.DeclaredOnly).Length == 1, "the fixer is the game's own kind and does one thing");
        Set(game.Player, "m_Camping", Blank<Kingmaker.Controllers.Rest.State.CampingState>()); Stub(typeof(Player).GetProperty("AllCharacters", F).GetGetMethod(), "Everybody");
        UnitEntityData owner = Unit("id-owner"), saved = Lying("id-saved", 3, 25), fine = Lying("id-fine", 3, 25); Set(owner.Descriptor, "m_Pet", (UnitReference)saved); saved.Descriptor.Master = owner;
        var fixer = (Kingmaker.UnitLogic.Mechanics.Components.Fixers.FixUnitOnPostLoad)ScriptableLess(type); Func<UnitEntityData, int> marks = u => (int)Get(u.Descriptor.State.ResurrectOnRest, "m_Count"); fine.Descriptor.State.ResurrectOnRest.Retain();
        everybody = new List<UnitEntityData> { saved }; Action night = () => typeof(RestController).GetMethod("UseSpells", F).Invoke(game.RestController, null);
        night(); Check(saved.Descriptor.State.IsFinallyDead && marks(saved) == 0, "without the mark the game's recovery passes a dead companion over");
        fixer.OnPostLoad(saved.Descriptor); fixer.OnPostLoad(fine.Descriptor);
        Check(marks(saved) == 1 && saved.Descriptor.State.IsFinallyDead && saved.Descriptor.State.IsDead && saved.Descriptor.Damage == 90, "loading gives it the mark and leaves it as dead as it was saved");
        fixer.OnPostLoad(saved.Descriptor); Check(marks(saved) == 1 && marks(fine) == 1, "a second load and a companion that has the mark change nothing");
        night(); Check(!saved.Descriptor.State.IsFinallyDead && saved.Descriptor.State.IsConscious && saved.Descriptor.Pet == null && saved.Descriptor.Master.Value == owner && owner.Descriptor.Pet == saved, "the next rest brings the same companion back to the same owner");
        saved.Descriptor.State.LifeState = UnitLifeState.Dead; saved.Descriptor.State.IsFinallyDead = true; saved.Descriptor.Damage = 90; night(); Check(marks(saved) == 1 && !saved.Descriptor.State.IsFinallyDead && saved.Descriptor.State.IsConscious, "and after a second death the rest after that");
    }
    static object ScriptableLess(Type type) { return System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type); }

    // ---- the die of a landing: a declared blow, its act, the death, and then the one Mobility check of the rider
    static int native;
    public static int Die(int rolls, DiceType dice) { native++; return 2; }
    static void Landing(Game game)
    {
        UnitEntityData foe = Unit("id-foe"), rider = Unit("id-rider"), mount = Unit("id-mount"), other = Unit("id-other"); Type traced = K("Diagnostics.CavalierPlanTrace");
        var names = new Dictionary<UnitEntityData, string> { { foe, "t1" }, { rider, "rider" }, { mount, "riderMount" }, { other, "owner" } };
        var context = game.Rulebook.Context; Func<int> die = () => { for (int i = 0; i < 1; i++) { } return Die(1, DiceType.D20); };
        Func<UnitEntityData, StatType, RuleSkillCheck> check = (unit, stat) => new RuleSkillCheck(unit, stat, 15);
        Func<RulebookEvent[], int> ask = stack => { foreach (var rule in stack) context.PushEvent(rule); try { return die(); } finally { foreach (var rule in stack.Reverse()) context.PopEvent(rule); } };
        Func<string, int, Action<object, Action, Action>, KeyValuePair<int, string>> fall = (step, value, play) =>
        {
            foreach (var unit in names.Keys) unit.Descriptor.State.LifeState = UnitLifeState.Conscious;
            var command = Blank<UnitAttack>(); Set(command, "Target", new Kingmaker.Utility.TargetWrapper(mount)); Set(command, "Executor", foe);
            object trace = Activator.CreateInstance(traced, F, null, new object[] { typeof(CompanionRecoveryProbe).GetMethod("Die", F), (Func<UnitEntityData, string>)(u => { string n; return u != null && names.TryGetValue(u, out n) ? n : null; }), (Func<int>)(() => 1), (Func<bool>)(() => true), names.Keys.ToArray(), (Func<RuleAttackWithWeapon, Kingmaker.UnitLogic.Commands.Base.UnitCommand>)(a => command) }, null);
            try
            {
                Call(trace, "BeginStep", JObject.Parse(step), new JObject()); Call(trace, "ArmAttack", foe, mount, (Func<Kingmaker.UnitLogic.Commands.Base.UnitCommand>)(() => command));
                Call(trace, "Declare", foe, "attack", "1d20", new[] { 20 }); Call(trace, "Declare", rider, "skill", "1d20", new[] { value });
                var attack = Blank<RuleAttackWithWeapon>(); Set(attack, "Initiator", foe); Set(attack, "Target", mount); var roll = Blank<RuleAttackRoll>(); Set(roll, "Initiator", foe); Set(roll, "Target", mount); Set(roll, "RuleAttackWithWeapon", attack);
                Action blow = () => { if (ask(new RulebookEvent[] { attack, roll }) != 20) throw new InvalidOperationException("the declared blow took no die"); Set(command, "Result", Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success); };
                Action act = () => ((IUnitCommandActHandler)trace).HandleUnitCommandDidAct(command);
                play(trace, blow, act);
                return new KeyValuePair<int, string>((int)Get(trace, "Unused"), string.Join(";", ((IEnumerable)Get(trace, "Errors")).Cast<object>().Select(e => e.ToString()).ToArray()));
            }
            finally { ((IDisposable)trace).Dispose(); }
        };
        const string killing = "{'id':'blow','do':'attack','actor':'t1','target':'riderMount','kills':true,'unseats':true}"; Action dies = () => mount.Descriptor.State.LifeState = UnitLifeState.Dead;
        foreach (int value in new[] { 20, 1 })
        {
            int got = 0, second = 0; var left = fall(killing, value, (trace, blow, act) => { blow(); act(); dies(); got = ask(new RulebookEvent[] { check(rider, StatType.SkillMobility) }); second = ask(new RulebookEvent[] { check(rider, StatType.SkillMobility) }); });
            Check(got == value && second == 2 && left.Key == 0 && left.Value == "", "a " + (value == 20 ? "safe" : "failed") + " landing takes its declared die after the blow, the act and the death, once, and leaves none: " + got + "/" + second + "/" + left);
        }
        foreach (var wrong in new Dictionary<string, Func<Action, Action, int>>
        {
            { "before the blow has acted", (blow, act) => { blow(); dies(); return ask(new RulebookEvent[] { check(rider, StatType.SkillMobility) }); } },
            { "while the mount lives", (blow, act) => { blow(); act(); return ask(new RulebookEvent[] { check(rider, StatType.SkillMobility) }); } },
            { "for another skill", (blow, act) => { blow(); act(); dies(); return ask(new RulebookEvent[] { check(rider, StatType.SkillAthletics) }); } },
            { "for another rider", (blow, act) => { blow(); act(); dies(); return ask(new RulebookEvent[] { check(other, StatType.SkillMobility) }); } },
            { "without a blow", (blow, act) => { dies(); return ask(new RulebookEvent[] { check(rider, StatType.SkillMobility) }); } }
        })
        { int got = 0; var left = fall(killing, 20, (trace, blow, act) => got = wrong.Value(blow, act)); Check(got == 2 && left.Key >= 1, "no landing die " + wrong.Key + ": " + got + "/" + left); }
        foreach (string plain in new[] { killing.Replace(",'unseats':true", ""), killing.Replace("'kills':true,", "") })
        { int got = 0; var left = fall(plain, 20, (trace, blow, act) => { blow(); act(); dies(); got = ask(new RulebookEvent[] { check(rider, StatType.SkillMobility) }); }); Check(got == 2 && left.Key == 1, "a step that does not declare both the death and the fall has none: " + got + "/" + left); }
    }

    // ---- the two leases of the game's settings, on the real settings objects
    static SettingsRoot.SettingsListScreen settings;
    static SettingsEntityBool Setting(bool value, bool? cached) { var made = Unity<SettingsEntityBool>(7); made.DefaultValue = value; Set(made, "m_Cached", cached); return made; }
    static void World(bool? cached, bool value)
    {
        if (blueprintRoot == null)
        {
            settings = Blank<SettingsRoot.SettingsListScreen>(); var shell = Blank<SettingsRoot>(); Set(shell, "Settings", settings); blueprintRoot = Blank<Kingmaker.Blueprints.Root.BlueprintRoot>(); Set(blueprintRoot, "SettingsRoot", shell);
            Stub(typeof(Game).GetProperty("BlueprintRoot", F).GetGetMethod(), "Root"); Stub(typeof(SettingsEntityBase).GetMethod("GetSavedValueString", F), "Saved");
            Stub(typeof(GameDifficulty).GetProperty("DamageToParty", F).GetGetMethod(), "Harm");
        }
        saved = null; harm = 1f; settings.DeadCompanionsRiseAfterCombat = Setting(value, cached); settings.DeathDoor = Setting(value, cached); settings.AutosaveEnabled = Setting(value, cached); settings.RemoveNegativeEffectsOnRest = Setting(value, cached);
    }
    static float harm; public static bool Harm(ref float __result) { __result = harm; return false; }
    static bool? Raw(SettingsEntityBool setting) { return (bool?)Get(setting, "m_Cached"); }
    static void Leases()
    {
        Type death = K("Diagnostics.NativeDeathPolicyLease"), auto = K("Diagnostics.NativeAutosaveLease"); World(null, true); var difficulty = Game.Instance.Player.Difficulty;
        Func<bool, bool, object> hold = (rise, door) => Activator.CreateInstance(death, F, null, new object[] { rise, door }, null); Func<object> off = () => Activator.CreateInstance(auto, F, null, new object[0], null);
        foreach (bool value in new[] { false, true }) foreach (bool? cached in new bool?[] { null, value })
        {
            string of = (value ? "on" : "off") + (cached == null ? ", not yet read" : ", read");
            foreach (var policy in new[] { new { name = "permanent", rise = false, door = false }, new { name = "door", rise = false, door = true }, new { name = "rise", rise = true, door = false } })
            {
                World(cached, value); object lease = hold(policy.rise, policy.door); bool during = difficulty.TrueDeath == !policy.rise && difficulty.DeathDoorCondition == policy.door && Reason(() => Call(lease, "VerifyEffective")) == null;
                ((IDisposable)lease).Dispose(); ((IDisposable)lease).Dispose();
                Check(during && Raw(settings.DeadCompanionsRiseAfterCombat) == cached && Raw(settings.DeathDoor) == cached && (bool)((JObject)Call(lease, "Capture"))["restoration"]["restored"], "death settings '" + policy.name + "' hold and go back exactly, from " + of);
            }
            World(cached, value); object quiet = off(); bool held = !settings.AutosaveEnabled.CurrentValue; ((IDisposable)quiet).Dispose(); var said = (JObject)Call(quiet, "Capture");
            Check(held && Raw(settings.AutosaveEnabled) == cached && (bool)said["restored"] && (bool)said["before"] == value && !(bool)said["during"], "autosave is held off and goes back exactly, from " + of);
        }
        // Something else changes a setting while it is held: the run fails, and the settings still go back.
        World(true, true); object drift = hold(false, false); Set(settings.DeathDoor, "m_Cached", (bool?)true); string verdict = Reason(() => Call(drift, "VerifyEffective")); ((IDisposable)drift).Dispose();
        Check(verdict != null && Raw(settings.DeathDoor) == true && Raw(settings.DeadCompanionsRiseAfterCombat) == true, "a death setting that drifts while held is refused, and both go back");
        World(null, false); drift = hold(false, false); saved = "True"; verdict = Reason(() => ((IDisposable)drift).Dispose());
        Check(verdict != null && Raw(settings.DeathDoor) == null && !(bool)((JObject)Call(drift, "Capture"))["restoration"]["restored"], "a stored death setting that changed under the lease is not called returned, and the cache still goes back");
        World(true, true); drift = off(); Set(settings.AutosaveEnabled, "m_Cached", (bool?)true); verdict = Reason(() => ((IDisposable)drift).Dispose());
        Check(verdict != null && Raw(settings.AutosaveEnabled) == true && !(bool)((JObject)Call(drift, "Capture"))["restored"], "an autosave that came on during the rest is not called held");
        // A lease that cannot be taken leaves nothing behind.
        World(null, true); harm = float.NaN; Check(Reason(() => hold(false, true)) != null && Raw(settings.DeathDoor) == null && Raw(settings.DeadCompanionsRiseAfterCombat) == null, "death settings that do not take effect go back at once"); World(null, true);
        savedReads = 0; oddRead = 3; oddFails = false; harmony.Unpatch(typeof(SettingsEntityBase).GetMethod("GetSavedValueString", F), Harmony12.HarmonyPatchType.All, Id); Stub(typeof(SettingsEntityBase).GetMethod("GetSavedValueString", F), "Shifting");
        Check(Reason(() => off()) != null && Raw(settings.AutosaveEnabled) == null, "and so does an autosave setting that is written to while it is taken");
        // One read of the stored value that differs or fails, at each place (a cache that is not yet read asks for it twice more), while the setting is taken and while it is returned: the cache is as it was.
        foreach (bool? cached in new bool?[] { null, true, false }) foreach (string how in new[] { "differs", "fails" }) foreach (int at in Enumerable.Range(1, cached == null ? 5 : 3))
        {
            World(null, true); Set(settings.AutosaveEnabled, "m_Cached", cached); savedReads = 0; oddRead = at; oddFails = how == "fails"; object taken = null;
            string first = Reason(() => taken = off()), then = taken == null ? null : Reason(() => ((IDisposable)taken).Dispose()); oddRead = 0;
            Check((first ?? then) != null && (taken == null) == (at <= (cached == null ? 3 : 2) && !(cached == null && at == 2 && how == "differs")) && (taken == null || !(bool)((JObject)Call(taken, "Capture"))["restored"]) && Raw(settings.AutosaveEnabled) == cached && saved == null, "a stored value whose read " + at + " " + how + " leaves the autosave cache at " + (cached == null ? "nothing" : cached.ToString()) + ": " + (first ?? then));
        }
        foreach (string how in new[] { "differs", "fails" }) foreach (int at in new[] { 1, 3, 7 })
        {
            World(null, true); savedReads = 0; oddRead = at; oddFails = how == "fails"; object taken = null; string first = Reason(() => taken = hold(false, false)), then = taken == null ? null : Reason(() => ((IDisposable)taken).Dispose()); oddRead = 0;
            Check((first ?? then) != null && Raw(settings.DeathDoor) == null && Raw(settings.DeadCompanionsRiseAfterCombat) == null, "a stored value whose read " + at + " " + how + " leaves both death settings as they were: " + (first ?? then));
        }
        World(null, true); savedReads = 0; object right = off(); ((IDisposable)right).Dispose(); Check((bool)((JObject)Call(right, "Capture"))["restored"] && Raw(settings.AutosaveEnabled) == null, "and the same reads without a fault hold it off and return it");
        harmony.Unpatch(typeof(SettingsEntityBase).GetMethod("GetSavedValueString", F), Harmony12.HarmonyPatchType.All, Id); Stub(typeof(SettingsEntityBase).GetMethod("GetSavedValueString", F), "Saved"); World(null, true);
    }
    static int oddRead; static bool oddFails; static int savedReads; public static bool Shifting(ref string __result) { savedReads++; if (oddRead == 0) { __result = null; return false; } if (savedReads == oddRead && oddFails) throw new InvalidOperationException("unreadable"); __result = savedReads == oddRead ? "False" : null; return false; }

    // ---- the host in its two kinds: a plan with its admission, and a loading run with its own identities under the launcher's phase
    static bool staged; static string lab; static FileStream phaseLock, transaction; static UnitEntityData[] cast;
    static void Stage()
    {
        if (staged) return; staged = true;
        hostType.GetField("planFrames", F).SetValue(null, (Func<int>)(() => frame)); Stub(hostType.GetMethod("PlanPeace", F), "Peace"); Stub(hostType.GetMethod("PlanIdle", F), "Yes"); Stub(hostType.GetMethod("BearBoarSettled", F), "Settled"); Stub(hostType.GetMethod("PlanMounted", F), "No");
        Stub(hostType.GetMethod("CavalierDialogShown", F), "Dialog"); Stub(hostType.GetMethod("PublicLost", F), "Nothing"); Stub(hostType.GetMethod("PlanCampField", F), "Camp"); Stub(hostType.GetMethod("PlanLife", F), "Life"); Stub(K("Diagnostics.CavalierCombatFixtureAdmission").GetMethod("AssertLive", F), "Admission");
        Stub(typeof(Game).GetProperty("CurrentlyLoadedArea", F).GetGetMethod(), "Area"); Stub(typeof(Game).GetProperty("CurrentMode", F).GetGetMethod(), "Mode"); Stub(typeof(Game).GetMethod("LoadArea", F, null, new[] { typeof(BlueprintAreaEnterPoint), typeof(Kingmaker.EntitySystem.Persistence.AutoSaveMode) }, null), "Load");
        Stub(typeof(ResourcesLibrary).GetMethods(F).Single(m => m.Name == "TryGetBlueprint" && !m.IsGenericMethod), "Book");
        Stub(K("Diagnostics.PersistenceSaveAuthorization").GetMethod("MatchesLoadedIsolatedCampaignColdPlan", F), "Yes"); Stub(K("Diagnostics.RuntimeSaveAuthorization").GetMethod("IsExactPersistenceScope", F), "Yes"); Stub(typeof(Kingmaker.EntitySystem.Persistence.SaveManager).GetProperty("SavePath", F).GetGetMethod(true), "SavedAt");
        Stub(typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("IsInState", F).GetGetMethod(true), "No");
    }
    static BlueprintArea Place(string guid, int id) { var made = Unity<BlueprintArea>(id); made.AssetGuid = guid; made.CampingSettings = Blank<CampingSettings>(); made.CampingSettings.CampingAllowed = true; return made; }
    static object Host(Game game, bool loading)
    {
        Stage(); object host = Blank(hostType), request = Blank(K("Diagnostics.RuntimeRequest")); string run = loading ? "cav08-recovery-cold-horse-deadsave-01" : "cav08-plan-recovery-horse-01"; frame = 100; peace = settled = true; dialog = admissionFails = false; World(null, true);
        Set(request, "RunId", run); Set(request, "Scenario", loading ? "bearboar-cold" : "cavalier-plan"); Set(host, "request", request);
        var areas = (IDictionary)hostType.GetField("RecoveryAreas", F).GetValue(null); library.Clear(); int id = 20;
        foreach (DictionaryEntry one in areas) { var pair = (string[])one.Value; var enter = Unity<BlueprintAreaEnterPoint>(id++); enter.AssetGuid = pair[0]; enter.Area = Place(pair[1], id++); library[pair[0]] = enter; }
        area = ((BlueprintAreaEnterPoint)library[((string[])areas["home"])[0]]).Area;
        cast = new[] { Unit("id-rider"), Unit("id-riderMount"), Unit("id-owner"), Unit("id-ownerMount"), Unit("id-main") }; var units = new Dictionary<string, UnitEntityData>(); var names = new Dictionary<UnitEntityData, string>();
        foreach (var unit in cast) { string name = unit.UniqueId.Substring(3); units[name] = unit; names[unit] = name; }
        for (int i = 0; i < 4; i += 2) { Set(cast[i].Descriptor, "m_Pet", (UnitReference)cast[i + 1]); cast[i + 1].Descriptor.Master = cast[i]; }
        game.Player.GameId = "game"; Set(game.Player, "m_MainCharacter", (UnitReference)cast[4]); game.Player.GameTime = TimeSpan.FromHours(30); Set(host, "planUnits", units); Set(host, "planNames", names); Set(host, "persistence", Blank(hostType.GetField("persistence", F).FieldType));
        foreach (string record in new[] { "plan", "bearBoarCold" }) Set(host, record, new JObject()); Set(host, "coldFailures", new List<string>());
        object cold = Blank(K("Diagnostics.CavalierColdSource")), manual = Blank(K("Diagnostics.RuntimeSaveDescriptor")); Set(manual, "Area", area.AssetGuid); Set(cold, "Manual", manual); Set(cold, "MainId", "id-main"); Set(cold, "OwnerId", "id-owner"); Set(cold, "PetId", "id-ownerMount"); Set(request, "CavalierCold", cold);
        if (!loading) { object admission = Blank(K("Diagnostics.CavalierCombatFixtureAdmission")); Set(admission, "request", request); Set(host, "fixtureAdmission", admission); Stand(request, run); return host; }
        object pick = Blank(K("Diagnostics.BearBoarColdSelection")); Set(pick, "RiderId", "id-rider"); Set(pick, "MountId", "id-riderMount"); Set(request, "BearBoarCold", pick);
        object authority = Blank(K("Diagnostics.PersistenceSaveAuthorization")), isolation = Blank(K("Diagnostics.IsolatedCampaignColdIsolation")); root = "root"; Set(authority, "Root", root); Set(authority, "sync", new object());
        Set(isolation, "authority", authority); Set(isolation, "runtimeLease", new MemoryStream()); Set(isolation, "Ready", true); K("Integration.NativePersistenceIsolation").GetField("authority", F).SetValue(null, authority); Set(host, "coldIsolation", isolation); Set(host, "saveAuthorization", Blank(K("Diagnostics.RuntimeSaveAuthorization")));
        Stand(request, run); Call(host, "RecoveryColdArrived", game, null); return host;
    }
    // The launcher's transaction lock and launch phase, as it holds them while it waits.
    static void Stand(object request, string run)
    {
        Down(); lab = Path.Combine(Path.GetTempPath(), "kmc-recovery-" + Guid.NewGuid().ToString("N")); string state = Path.Combine(lab, "runtime-state"), evidence = Path.Combine(lab, "runtime-evidence", run); Directory.CreateDirectory(state); Directory.CreateDirectory(evidence); Set(request, "EvidenceRoot", evidence);
        transaction = new FileStream(Path.Combine(state, "active-transaction.lock"), FileMode.Create, FileAccess.ReadWrite, FileShare.None); phaseLock = new FileStream(Path.Combine(state, "cavalier-publication-live.lock"), FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite);
    }
    static void Down() { if (transaction != null) transaction.Dispose(); if (phaseLock != null) phaseLock.Dispose(); transaction = phaseLock = null; if (lab != null && Directory.Exists(lab)) Directory.Delete(lab, true); lab = null; }
    static bool Goes(object host) { return (bool)Call(host, "PlayMayGoOn"); }
    // The product's own sequence runner with the custody each kind of run asks at every resumption. Every step is a frame and a second.
    static IEnumerator Flat(Game game, object host, bool loading, IEnumerator steps)
    {
        Action live = () => { try { Call(host, loading ? "BearBoarCustody" : "PlanLive", loading ? new object[] { game } : new object[0]); } catch (TargetInvocationException error) { throw error.InnerException; } };
        return (IEnumerator)hostType.GetMethod("PlanFlatten", F).Invoke(null, new object[] { steps, live });
    }
    static string Drive(object host, IEnumerator flat, Func<int, bool> each)
    {
        try { for (int i = 1; i < 1000; i++) { if (!flat.MoveNext()) return null; frame++; Set(host, "elapsedSeconds", (double)Get(host, "elapsedSeconds") + 1); Game.Instance.Player.GameTime += TimeSpan.FromSeconds(1); if (each != null && !each(i)) return "stopped"; } return "endless"; }
        catch (Exception error) { while (error is TargetInvocationException && error.InnerException != null) error = error.InnerException; return error.Message; }
        finally { ((IDisposable)flat).Dispose(); }
    }

    // ---- a declared death that comes, and one that never does
    static void Death(Game game)
    {
        try
        {
            foreach (bool comes in new[] { true, false })
            {
                object host = Host(game, true); var horse = cast[1]; var result = new JObject(); Set(host, "planPolicy", Activator.CreateInstance(K("Diagnostics.NativeDeathPolicyLease"), F, null, new object[] { false, false }, null));
                string why = Drive(host, Flat(game, host, true, (IEnumerator)Call(host, "PlanFatal", JObject.Parse("{'kills':true}"), horse, result, (Func<IEnumerator>)Hurt)), i => { if (comes && i == 6) { horse.Descriptor.State.LifeState = UnitLifeState.Dead; horse.Descriptor.State.IsFinallyDead = true; } return true; });
                Check(comes ? why == null && result["killed"] != null && result["left"] != null && result["last"] == null : why != null && why.Contains("the native death") && result["hurt"] != null && result["killed"] == null && result["last"]["riderMount"] != null && result["last"]["rider"] != null,
                    comes ? "a declared death is the game's own, looked at with its owner before and after: " + why : "a death that never comes ends the step and leaves the last look at both: " + why);
            }
        }
        finally { Down(); }
    }
    static IEnumerator Hurt() { yield return null; }

    // ---- a loading run that ends before its steps: what the load showed, whom it was for and what the cleanup did stand in the result
    static string ended; public static bool Ended(string status) { ended = status; return false; } public static bool Owners(ref JArray __result) { __result = new JArray(); return false; } public static void NoArmor(object host) { }
    public static IEnumerable<Harmony12.CodeInstruction> WithoutArmor(IEnumerable<Harmony12.CodeInstruction> code) { foreach (var i in code) { var called = i.operand as MethodInfo; if (called != null && called.Name == "CloseArmorProbe") i.operand = typeof(CompanionRecoveryProbe).GetMethod("NoArmor", F); yield return i; } }
    static void Early(Game game)
    {
        Stage(); Stub(hostType.GetMethod("SavesDraining", F), "No"); Stub(hostType.GetMethod("WaitForChallengeTargetCleanup", F), "No"); Stub(hostType.GetMethod("Complete", F), "Ended"); Stub(hostType.GetMethod("CaptureControlOwners", F), "Owners");
        harmony.Patch(hostType.GetMethod("FinishCavalierIsolatedCold", F), null, null, new Harmony12.HarmonyMethod(typeof(CompanionRecoveryProbe).GetMethod("WithoutArmor", F))); Type log = K("Diagnostics.CompanionRecoveryLog");
        try
        {
            foreach (string end in new[] { "timeout", "launch phase", "pair check" }) foreach (bool stays in new[] { false, true })
            {
                object host = Host(game, true); var cold = new JObject(); Set(host, "coldEvidence", cold); Set(host, "heldReturns", Activator.CreateInstance(hostType.GetField("heldReturns", F).FieldType)); Set(host, "partyCold", null); ended = null;
                Call(host, "RecoveryColdOpen"); var horse = cast[1]; ((IUnitResurrectedHandler)Get(host, "planLog")).HandleUnitResurrected(horse);
                string why = end == "timeout" ? "the load never settled" : null;
                if (end == "launch phase") { phaseLock.Dispose(); why = Reason(() => Call(host, "BearBoarCustody", game)); }
                if (end == "pair check") { Set(cast[0].Descriptor, "m_Pet", (UnitReference)cast[3]); why = Reason(() => Call(host, "BearBoarCustody", game)); }
                if (stays) Stub(log.GetMethod("Patched", F), "Yes");
                string fell = Reason(() => Call(host, "TryCompleteFailure", new InvalidOperationException(why)));
                if (stays) harmony.Unpatch(log.GetMethod("Patched", F), Harmony12.HarmonyPatchType.All, Id);
                var written = JObject.Parse(cold.ToString()); var run = written["bearBoarCold"] as JObject; var rows = run == null ? null : run["life"]["rows"] as JArray; var errors = string.Join(" | ", (written["errors"] ?? new JArray()).Select(one => (string)one).ToArray());
                Check(why != null && fell == null && ended == "FAIL" && errors.Contains(why) && rows != null && rows.Count == 1 && (string)rows[0]["k"] == "resurrected" && (string)rows[0]["step"] == "load" && (string)rows[0]["unit"] == "riderMount" && (string)run["mountId"] == "id-riderMount" && (string)run["riderId"] == "id-rider" &&
                    run["steps"] == null && run["recovery"] != null && (bool)run["recovery"]["released"] == !stays && (bool)run["life"]["released"] == !stays && errors.Contains("Recovery cleanup: The watch") == stays && Get(host, "planLog") == null,
                    "a load that ends by its " + end + (stays ? ", with a watch that stays," : "") + " keeps the revival it saw, its companion and its cleanup: " + fell + " / " + errors);
            }
        }
        finally { Down(); }
    }

    // ---- the pause that the player's options put at the start of a fight: a loading run goes on in its one fight, and nowhere else or against the launcher
    static bool paused; public static bool Paused(ref bool __result) { __result = paused; return false; } public static bool Unpause(bool value) { paused = value; return false; }
    static void Pauses(Game game)
    {
        var state = typeof(Game).GetProperty("IsPaused"); Stage(); Stub(state.GetGetMethod(), "Paused"); Stub(state.GetSetMethod(), "Unpause");
        try
        {
            foreach (bool fight in new[] { true, false }) foreach (string stop in new[] { "nothing", "dialog", "phase" })
            {
                object host = Host(game, true); Set(host, "recoveryFights", fight); paused = true; if (stop == "dialog") dialog = true; if (stop == "phase") phaseLock.Dispose();
                string why = Reason(() => Call(host, "PlanTick", 0d, 20d, "a fight")); bool goes = fight && stop == "nothing";
                Check(why == null && paused == !goes, "a pause " + (fight ? "in the fight" : "outside the fight") + " of a loading run with " + stop + " in its way " + (goes ? "ends" : "stays") + ": " + paused + " " + why); dialog = false;
            }
        }
        finally { Down(); dialog = false; foreach (var one in new[] { state.GetGetMethod(), state.GetSetMethod() }) harmony.Unpatch(one, Harmony12.HarmonyPatchType.All, Id); }
    }

    // ---- the owner's walk in a loading run: the product's own steps and its own guarded return of the selection, stopped in each of its two waits
    static int reselected; static List<UnitEntityData> chosen;
    public static bool Origins(UnityEngine.Vector3 start, ref List<UnityEngine.Vector3> __result) { __result = new List<UnityEngine.Vector3> { start, start + new UnityEngine.Vector3(9f, 0f, 0f), start - new UnityEngine.Vector3(9f, 0f, 0f) }; return false; }
    public static bool Region(ref uint __result) { __result = 1; return false; }
    public static bool Straight(UnityEngine.Vector3 end, ref UnityEngine.Vector3 __result) { __result = end; return false; }
    public static bool Surface(UnityEngine.Vector3 point, ref UnityEngine.Vector3 __result) { __result = point; return false; }
    public static bool SelectOne(bool single) { if (single) chosen.Clear(); chosen.Add(cast[single ? 0 : 1]); return false; }
    public static bool Reselect(ref bool __result) { reselected++; chosen.Clear(); chosen.AddRange(new[] { cast[0], cast[2] }); __result = true; return false; }
    // ---- the moment the mod lets a pair go: counted from the first frame in which nobody rides, also while the controls still settle
    static void LettingGo()
    {
        // The frame in which nobody rides any more, the frame in which the registry is empty, what the receipt must say.
        foreach (var one in new[] { new[] { 3, 3, 0, 0 }, new[] { 3, 4, 1, 1 }, new[] { 3, 9, 1, 6 }, new[] { 3, 99, 1, -1 } })
        {
            int now = 0; var row = new JObject(); var watch = (Action)hostType.GetMethod("RecoveryLetGo", F).Invoke(null, new object[] { (Func<bool>)(() => now >= one[0]), (Func<int>)(() => now >= one[1] ? 0 : 1), (Func<int>)(() => 100 + now), (Func<double>)(() => now * .25), row, (Func<JObject>)(() => new JObject(new JProperty("state", "s" + now))) });
            bool early = false; for (; now < 12; now++) { watch(); early |= now < one[0] && row["letGo"] != null; }
            var gone = (JObject)row["letGo"]; bool free = one[3] >= 0;
            Check(!early && (int)gone["off"] == 103 && (string)gone["state"] == "s3" && (int)gone["owned"] == one[2] && (free ? (int)gone["free"] == 100 + one[1] && (int)gone["frames"] == one[3] && (double)gone["seconds"] == one[3] * .25 : gone["free"] == null && gone["seconds"] == null),
                "a pair let go " + (free ? one[3] + " frame(s) after nobody rides" : "never") + " is written down so: " + gone.ToString(Newtonsoft.Json.Formatting.None));
        }
    }
    public static void Stands(Kingmaker.EntitySystem.EntityDataBase __instance, ref bool __result) { __result = __instance.HoldingState != null; }   // the game's own rule, over Stage's answer
    public static bool SelectMany() { chosen.Clear(); chosen.Add(cast[0]); if (cast[2].HoldingState != null) chosen.Add(cast[2]); return false; }
    static void Follow(Game game)
    {
        Type manager = typeof(Kingmaker.UI.Selection.SelectionManager), obstacles = typeof(Kingmaker.View.ObstacleAnalyzer); var shown = manager.GetProperty("Instance"); object held = shown.GetValue(null, null);
        Stage(); Stub(hostType.GetMethod("PlacementOrigins", F), "Origins"); Stub(obstacles.GetMethod("GetArea", F, null, new[] { typeof(UnityEngine.Vector3) }, null), "Region"); Stub(obstacles.GetMethod("TraceAlongNavmesh", F, null, new[] { typeof(UnityEngine.Vector3), typeof(UnityEngine.Vector3) }, null), "Straight"); Stub(hostType.GetMethod("PlanOnSurface", F), "Surface");
        Stub(manager.GetMethod("SelectUnit", F), "SelectOne"); Stub(hostType.GetMethod("PlanReselect", F), "Reselect"); Stub(typeof(Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler).GetMethod("MoveSelectedUnitsToPoint", F, null, new[] { typeof(UnityEngine.Vector3), typeof(bool) }, null), "Quiet");
        try
        {
            var box = Blank<Kingmaker.UI.Selection.SelectionManager>(); chosen = new List<UnitEntityData>(); Set(box, "SelectedUnits", chosen); shown.GetSetMethod(true).Invoke(null, new object[] { box });
            foreach (string wait in new[] { "walk", "settling", "together" }) foreach (string stop in new[] { "nothing", "dialog", "phase", "pair" })
            {
                object host = Host(game, true); Set(host, "heldReturns", Activator.CreateInstance(hostType.GetField("heldReturns", F).FieldType)); var result = new JObject(); var failures = (List<string>)Get(host, "coldFailures"); chosen.Clear(); chosen.AddRange(new[] { cast[0], cast[2] }); reselected = 0; bool alone = false, stopped = false;
                foreach (int i in new[] { 0, 1 }) Set(cast[i], "Commands", new UnitCommands(cast[i])); var walk = ((Kingmaker.UnitLogic.Commands.Base.UnitCommand[])Get(Get(cast[0], "Commands"), "m_Commands")); walk[0] = Blank<UnitMoveTo>();
                string why = Drive(host, Flat(game, host, true, (IEnumerator)Call(host, "RecoveryColdFollow", cast[0], cast[1], result)), i =>
                {
                    if (i == 1) alone = chosen.Count == 1 && chosen[0] == cast[0];
                    if (i == 5) { walk[0] = null; Set(cast[0], "m_Position", new UnityEngine.Vector3(9f, 0f, 0f)); Set(cast[1], "m_Position", new UnityEngine.Vector3(7f, 0f, 0f)); }
                    if (stop == "nothing" || stopped || (wait == "together" ? result["together"] == null || result["together"]["selected"] == null : i != (wait == "walk" ? 3 : 7))) return true;
                    stopped = true;
                    if (stop == "dialog") { dialog = true; return false; }
                    if (stop == "phase") phaseLock.Dispose(); else Set(cast[0].Descriptor, "m_Pet", (UnitReference)cast[3]);
                    return true;
                });
                bool back = (bool)result["reselected"]; int asked = reselected; bool passed = stop == "nothing", both = result["together"] != null && result["together"]["selected"] != null && string.Join(",", result["together"]["selected"].Select(unit => (string)unit).ToArray()) == "rider,riderMount", over = result["together"] != null && result["together"]["after"] != null; string said = wait + ", " + stop + ": " + why + "; returned " + back + ", " + asked + " time(s); " + string.Join(" | ", failures.ToArray());
                if (passed) { Check(why == null && alone && both && over && back && asked == 1 && failures.Count == 0 && chosen.Count == 2, "the owner's walk ends with the selection it found: " + said); continue; }
                Check(why != null && alone && !over && !back && asked == 0 && both == (wait == "together") && chosen.Count == (both ? 2 : 1) && failures.Count == 1 && failures[0].Contains("Recovery cold selection") && !(bool)Call(host, "ReturnHeld") && reselected == 0, "a walk that is stopped selects nothing while the run may not go on, and fails: " + said);
                if (stop != "dialog") continue;
                dialog = false; Check((bool)Call(host, "ReturnHeld") && (bool)Call(host, "ReturnHeld") && reselected == 1 && chosen.Count == 2 && (bool)result["reselected"] && failures.Count == 1, "once the dialog is gone the selection goes back once, and the failure stays: " + said);
            }
            // The product's own return of the selection, with everybody there and with somebody gone from the game while the two walked.
            harmony.Unpatch(hostType.GetMethod("PlanReselect", F), Harmony12.HarmonyPatchType.All, Id); var many = manager.GetMethod("MultiSelect", F, null, new[] { typeof(IEnumerable<Kingmaker.View.UnitEntityView>), typeof(bool) }, null); Stub(many, "SelectMany");
            var scene = Blank<Kingmaker.EntitySystem.SceneEntitiesState>(); MethodInfo here = typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("IsInState", F).GetGetMethod(true), stands = typeof(CompanionRecoveryProbe).GetMethod("Stands", F); harmony.Patch(here, null, new Harmony12.HarmonyMethod(stands), null);
            foreach (bool leaves in new[] { false, true })
            {
                object host = Host(game, true); Set(host, "heldReturns", Activator.CreateInstance(hostType.GetField("heldReturns", F).FieldType)); var result = new JObject(); foreach (var unit in cast) unit.HoldingState = scene; chosen.Clear(); chosen.AddRange(new[] { cast[0], cast[2] });
                foreach (var unit in cast) Set(unit, "Commands", new UnitCommands(unit));
                string why = Drive(host, Flat(game, host, true, (IEnumerator)Call(host, "RecoveryColdFollow", cast[0], cast[1], result)), i => { if (i == 4 && leaves) cast[2].HoldingState = null; return true; });
                Check((bool)result["reselected"] == !leaves && chosen.Count == (leaves ? 1 : 2) && (leaves ? why != null && why.Contains("out of the game: id-owner") && (string)result["lost"][0] == "id-owner" : why == null && result["lost"] == null), "a walk " + (leaves ? "during which a selected bystander leaves the game fails, and names him" : "returns the whole selection by the product's own way") + ": " + why);
            }
            harmony.Unpatch(many, Harmony12.HarmonyPatchType.All, Id); harmony.Unpatch(here, stands);
        }
        finally { Down(); dialog = false; shown.GetSetMethod(true).Invoke(null, new object[] { held }); harmony.Unpatch(hostType.GetMethod("PlanReselect", F), Harmony12.HarmonyPatchType.All, Id); }
    }

    // ---- the change of the area
    static void Travel(Game game)
    {
        try
        {
            foreach (bool loading in new[] { false, true })
            {
                string kind = loading ? "loading run" : "plan"; object host = null; JObject result = null; Func<IEnumerator> go = () => Flat(game, host, loading, (IEnumerator)Call(host, "PlanTravel", game, "field", result));
                Func<string> closed = () => { bool plays = Goes(host); string again = Reason(() => { load = to => area = to.Area; string why = Drive(host, go(), null); if (why != null) throw new InvalidOperationException(why); }); return plays ? "play goes on" : again == null ? "a second change was let through" : (string)((JObject)Get(host, loading ? "bearBoarCold" : "plan"))["custodyLost"] == null ? "nothing recorded" : null; };
                Action fresh = () => { host = Host(game, loading); result = new JObject(); };
                fresh(); bool before = Goes(host), during = false; load = to => { }; string left = Drive(host, go(), i => { if (i == 3) { during = Goes(host); area = ((BlueprintAreaEnterPoint)library["929dc89f0dcb5124aafb0b6dd933034f"]).Area; } return true; });
                Check(left == null && before && !during && Goes(host) && (string)result["area"] == area.AssetGuid && result["after"] != null && !(bool)Get(host, "bearBoarTravelling"), "a " + kind + " arrives, holds the play while it is between two areas, and goes on there: " + left);
                fresh(); load = to => { throw new InvalidOperationException("no such scene"); }; left = Drive(host, go(), null); string then = closed(); Check(left == "no such scene" && then == null, "a " + kind + " whose area does not load is closed for good: " + left + "; " + then);
                fresh(); load = to => area = Place("another", 77); left = Drive(host, go(), null); then = closed(); Check(left != null && left.Contains("the settled arrival") && then == null, "a " + kind + " that lands in another area is closed: " + left + "; " + then);
                fresh(); load = to => { area = to.Area; admissionFails = true; Set(game.Player, "m_MainCharacter", (UnitReference)cast[0]); }; left = Drive(host, go(), null); admissionFails = false; Set(game.Player, "m_MainCharacter", (UnitReference)cast[4]); then = closed();
                Check(left != null && then == null, "a " + kind + " that arrives with another actor is closed, also when the actor is right again: " + left + "; " + then);
                fresh(); load = to => { }; left = Drive(host, go(), i => i < 5); then = closed(); Check(left == "stopped" && then == null, "a " + kind + " that is ended on the way is closed: " + left + "; " + then);
                fresh(); load = to => { }; left = Drive(host, go(), i => { if (i == 4) phaseLock.Dispose(); return true; }); then = closed(); Check(left != null && left.Contains("launch phase") && then == null, "a " + kind + " whose launch phase ends on the way stops there and is closed: " + left + "; " + then);
            }
            // The custody of a loading run outside its journeys, before and between its rests.
            foreach (string lost in new[] { "phase", "lock", "dialog", "pet", "area" })
            {
                object host = Host(game, true); bool stood = Goes(host) && Reason(() => Call(host, "BearBoarCustody", game)) == null;
                if (lost == "phase") phaseLock.Dispose(); else if (lost == "lock") transaction.Dispose(); else if (lost == "dialog") dialog = true; else if (lost == "area") area = Place("another", 78); else Set(cast[0].Descriptor, "m_Pet", (UnitReference)cast[3]);
                Check(stood && !Goes(host) && (lost == "dialog" || Reason(() => Call(host, "BearBoarCustody", game)) != null), "a loading run stands with everything it declared, and stops without its " + lost);
            }
        }
        finally { Down(); }
    }

    // ---- the rest: its first look, and the autosave setting on every way out
    static bool fails; static IEnumerator Evening() { yield return null; yield return null; if (fails) throw new InvalidOperationException("the evening broke"); }
    static void Camps(Game game)
    {
        try
        {
            string field = "15204920895b4c54a9ac88c58cff10bf"; Type type = K("Diagnostics.CompanionRecoveryLog");
            Func<object> ready = () =>
            {
                object host = Host(game, true); area = library.Values.OfType<BlueprintAreaEnterPoint>().Single(e => e.Area.AssetGuid == field).Area; Call(host, "RecoveryColdArrived", game, field); object log = Blank(type); Set(log, "Rows", new JArray()); Set(host, "planLog", log); fails = false; camp = Evening; return host;
            };
            foreach (int wait in new[] { 0, 1, 7 })
            {
                object host = ready(); var result = new JObject(); peace = wait == 0; Call(host, "PlanLives", new object[] { cast }); int looked = (int)Get(host, "planLooked"), at = -1; camp = () => { at = frame; return Evening(); };
                string why = Drive(host, Flat(game, host, true, (IEnumerator)Call(host, "PlanCamp", game, "field", result, false)), i => { if (i == wait) peace = true; return true; });
                Check(why == null && looked == 100 && at > looked && (int)result["before"]["riderMount"]["frame"] > looked && Raw(settings.AutosaveEnabled) == null && (bool)result["autosave"]["restored"], "a rest begins in a later frame than the last look (" + looked + "), with the party quiet after " + wait + " frames: " + at + "; " + why);
            }
            foreach (string end in new[] { "throws", "ends", "loses its phase" })
            {
                object host = ready(); var result = new JObject(); fails = end == "throws"; string why = Drive(host, Flat(game, host, true, (IEnumerator)Call(host, "PlanCamp", game, "field", result, false)), i => { if (end == "loses its phase" && i == 2) phaseLock.Dispose(); return end != "ends" || i < 10; });
                Check(why != null && Raw(settings.AutosaveEnabled) == null && (bool)result["autosave"]["restored"] && result["to"] != null && result["last"]["riderMount"] != null && result["after"] == null, "a rest that " + end + " on its way returns the autosave setting and says who lay where: " + why);
            }
        }
        finally { Down(); }
    }
}
