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
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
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

    static IEnumerator Waiting(List<string> log) { try { log.Add("waiting"); yield return null; yield return null; } finally { log.Add("waiting closed"); } }
    static IEnumerator Setup(List<string> log) { try { log.Add("setup"); yield return Waiting(log); log.Add("mutation"); } finally { log.Add("setup closed"); } }

    // The cleanup after an early end, on the product's own method: the selection an order changed returns before the fixture settles.
    public static bool Yes(ref bool __result) { __result = true; return false; }
    static UnitEntityData[] returned;
    public static void Select(Kingmaker.UI.Selection.SelectionManager manager, IEnumerable<Kingmaker.View.UnitEntityView> views, bool additive) { selections++; if (returned != null) { manager.SelectedUnits.Clear(); manager.SelectedUnits.AddRange(returned); } }
    public static IEnumerable<Harmony12.CodeInstruction> SelectHere(IEnumerable<Harmony12.CodeInstruction> code)
    {
        foreach (var i in code) { var called = i.operand as MethodInfo; if (called != null && called.Name == "MultiSelect") { i.opcode = System.Reflection.Emit.OpCodes.Call; i.operand = typeof(CavalierPlanProbe).GetMethod("Select", F); } yield return i; }
    }
    // The launcher handles are exercised separately in CavalierLionCustodyCases.
    // Here a lost cold scope or a dialog must stop the real iterator's finally.
    static bool lionScope;
    public static bool LionLiveProbe()
    {
        if (!heldNow || !lionScope) throw new InvalidOperationException("lost cold scope");
        return false;
    }
    static void Settlement(Harmony12.HarmonyInstance harmony)
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"); object host = Blank(type), admission = Blank(K("Diagnostics.CavalierCombatFixtureAdmission")), request = Blank(K("Diagnostics.RuntimeRequest"));
        Set(request, "Scenario", "cavalier-plan"); Set(admission, "request", request); Set(host, "fixtureAdmission", admission); Set(host, "plan", new JObject()); Set(host, "planUnits", new Dictionary<string, UnitEntityData>());
        UnitEntityData rider = Unit("id-rider"), other = Unit("id-other"); var manager = Blank<Kingmaker.UI.Selection.SelectionManager>(); Set(manager, "SelectedUnits", new List<UnitEntityData> { rider });
        var shown = typeof(Kingmaker.UI.Selection.SelectionManager).GetProperty("Instance"); object held = shown.GetValue(null, null);
        foreach (var pair in new[] { new { on = type, name = "CavalierDialogShown", with = "Dialogs" }, new { on = type, name = "PlanControlsSettled", with = "Yes" } })
            harmony.Patch(pair.on.GetMethod(pair.name, F), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod(pair.with, F)), null, null);
        harmony.Patch(type.GetMethod("PlanReselect", F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("SelectHere", F)));
        try
        {
            shown.GetSetMethod(true).Invoke(null, new object[] { manager }); Func<bool> settle = () => (bool)type.GetMethod("SettlePlan", F).Invoke(host, null);
            Check(settle(), "a plan that never took the selection has nothing to settle");
            Set(host, "planSelection", new[] { rider, other }); returned = null;
            Check(!settle(), "an early end is not settled while the selection stays as an order left it");
            returned = new[] { rider, other };
            Check(settle() && manager.SelectedUnits.SequenceEqual(returned) && (bool)((JObject)Get(host, "plan"))["reselected"], "an early end returns the selection the plan found, and records it");
            harmony.Patch(type.GetMethod("LionRideLive", F), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("LionLiveProbe", F)), null, null);
            foreach (string stop in new[] { "phase", "isolation", "dialog", "clear" })
            {
                host = Blank(type);
                var ride = new JObject();
                var failures = new List<string>();
                Set(host, "coldFailures", failures);
                Set(host, "heldReturns", new Queue<KeyValuePair<string, Action>>());
                var cold = new JObject(); cold["ride"] = ride;
                Set(host, "party", cold);
                Set(request, "RunId", "cav08-lion-cold-05");
                Set(request, "Scenario", "cavalier-own-cold");
                Set(host, "request", request);
                var orders = Inner(new List<string>());
                var scope = (IEnumerator)type.GetMethod("LionSelection", F).Invoke(host, new object[] { orders, ride });
                Check(scope.MoveNext() && ReferenceEquals(scope.Current, orders), "Lion cold captures the selection before any orders: " + stop);
                manager.SelectedUnits.Remove(other);
                int before = selections;
                heldNow = stop != "phase"; lionScope = stop != "isolation"; dialogNow = stop == "dialog";
                ((IDisposable)scope).Dispose();
                Func<bool> release = () => (bool)type.GetMethod("ReturnHeld", F).Invoke(host, null);
                if (stop != "clear")
                    Check(!release() && selections == before && manager.SelectedUnits.SequenceEqual(new[] { rider }) &&
                        !(bool)ride["reselected"] && failures.Count == 1, "no Lion reselection on disposal or retry during " + stop);
                else
                    Check(selections == before + 1 && (bool)ride["reselected"] && failures.Count == 0, "Lion reselection immediately on clear disposal");
                heldNow = lionScope = true; dialogNow = false;
                Check(release() && release() && selections == before + 1 && manager.SelectedUnits.SequenceEqual(returned) &&
                    (bool)ride["reselected"] && failures.Count == (stop == "clear" ? 0 : 1), "exactly one Lion restoration when clear, no failed verdict upgrade: " + stop);
            }
        }
        finally
        {
            heldNow = lionScope = true; dialogNow = false;
            harmony.Unpatch(type.GetMethod("LionRideLive", F), Harmony12.HarmonyPatchType.All, "kmc.test.cavalier.plan");
            shown.GetSetMethod(true).Invoke(null, new object[] { held });
        }
    }

    // ---- the combat mode: the genuine setting and the product's own probe, with a preference the native cache has not read yet
    static Kingmaker.Blueprints.Root.BlueprintRoot blueprintRoot;
    public static bool GiveRoot(ref Kingmaker.Blueprints.Root.BlueprintRoot __result) { __result = blueprintRoot; return false; }
    static string saved; public static bool Saved(ref string __result) { __result = saved; return false; }
    static void Modes(Harmony12.HarmonyInstance harmony)
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"), probe = K("Diagnostics.NativeModeTransitionProbe");
        var settings = Blank<Kingmaker.UI.SettingsUI.SettingsRoot.SettingsListScreen>(); var root = Blank<Kingmaker.UI.SettingsUI.SettingsRoot>(); Set(root, "Settings", settings);
        blueprintRoot = Blank<Kingmaker.Blueprints.Root.BlueprintRoot>(); Set(blueprintRoot, "SettingsRoot", root);
        harmony.Patch(typeof(Game).GetProperty("BlueprintRoot", F).GetGetMethod(), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("GiveRoot", F)), null, null);
        harmony.Patch(type.GetMethod("PlanHeld", F), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Held", F)), null, null);
        harmony.Patch(typeof(Kingmaker.UI.SettingsUI.SettingsEntityBase).GetMethod("GetSavedValueString", F), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Saved", F)), null, null);
        harmony.Patch(K("Diagnostics.CavalierCombatFixtureAdmission").GetMethod("AssertLive", F), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Skip", F)), null, null);
        foreach (bool prefers in new[] { false, true }) foreach (bool turns in new[] { false, true })
        {
            var setting = Blank<Kingmaker.UI.SettingsUI.SettingsEntityBool>(); typeof(UnityEngine.Object).GetField("m_CachedPtr", F).SetValue(setting, new IntPtr(1)); setting.DefaultValue = prefers; setting.OnOptionUpdatedCallback = () => { }; settings.EnableTurnBasedMode = setting;
            object host = Blank(type), mode = Activator.CreateInstance(probe, F, null, new object[] { turns }, null); probe.GetMethod("DispatchTemporaryValueIfRequired", F).Invoke(mode, null); Set(host, "planMode", mode);
            bool during = setting.CurrentValue; var row = (JObject)type.GetMethod("PlanEndMode", F).Invoke(host, null);
            Check(during == turns && setting.CurrentValue == prefers && (bool)row["modeRestored"], "a plan in " + (turns ? "turn-based" : "real") + " time returns a preference for " + (prefers ? "turn-based" : "real") + " time");
            // While the plan runs, every resumption checks that its mode still stands.
            object running = Blank(type), kept = Activator.CreateInstance(probe, F, null, new object[] { turns }, null); probe.GetMethod("DispatchTemporaryValueIfRequired", F).Invoke(kept, null); Set(running, "planMode", kept); Set(running, "fixtureAdmission", Blank(K("Diagnostics.CavalierCombatFixtureAdmission")));
            Func<string> live = () => Refused(() => type.GetMethod("PlanLive", F).Invoke(running, null)); string stands = live(); Set(setting, "m_Cached", (bool?)!turns); string changed = live(); probe.GetMethod("Dispose", F).Invoke(kept, null);
            Check(stands == null && changed != null && changed.Contains("combat mode"), "a plan in " + (turns ? "turn-based" : "real") + " time goes on while its mode stands and stops when something else changes it: " + changed); setting.DropCache();
            if (prefers != turns) continue;
            mode = Activator.CreateInstance(probe, F, null, new object[] { turns }, null); Set(host, "planMode", mode); saved = "changed";
            Check(!(bool)((JObject)type.GetMethod("PlanEndMode", F).Invoke(host, null))["modeRestored"], "a saved preference that something else changed is not called returned"); saved = null;
        }
    }

    // ---- retraining: the product's own iterator over a builder whose commits close it and open its successor in the same call, as the native
    // one does. The commits themselves, their level-up and the two cancelled windows are stand-ins.
    static CharacterBuildController builder; static UnitEntityData retrained; static int retrainedLevels, commits, wrongLevel, failsAt, closings; static bool sticks; static readonly List<object> cancelled = new List<object>();
    static LevelUpController Opened(UnitDescriptor unit, int next)
    {
        var made = Blank<LevelUpController>(); var state = Blank<LevelUpState>(); Set(state, "NextLevel", next); Set(made, "State", state); Set(made, "Unit", unit); Set(made, "Preview", unit); Set(builder, "LevelUpController", made); builder.Unit = unit; builder.IsShow = true;
        // What the product's own observer writes down where the window makes its level.
        K("Diagnostics.RetrainOpenings").GetMethod("Record", F).Invoke(null, new object[] { builder, made, true }); return made;
    }
    static bool twice;
    // Whether the class can be taken: the step asks it of the character and of the copy, and only writes the answers down.
    static readonly List<UnitDescriptor> asked = new List<UnitDescriptor>();
    public static bool Takes(UnitDescriptor unit, ref bool __result) { asked.Add(unit); __result = true; return false; }
    static object Judged(Harmony12.HarmonyInstance harmony)
    {
        harmony.Patch(typeof(Kingmaker.Blueprints.Classes.BlueprintCharacterClass).GetMethod("MeetsPrerequisites", F), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Takes", F)), null, null);
        object graph = Blank(K("Integration.CavalierClassGraph")); Set(graph, "Class", Blank<Kingmaker.Blueprints.Classes.BlueprintCharacterClass>()); return graph;
    }
    static bool twiceAtFirst;
    public static bool OpenRespec(object __instance) { Opened(Unit(retrained.UniqueId).Descriptor, 1); if (twiceAtFirst) Opened(Unit(retrained.UniqueId).Descriptor, 1); return false; }
    // The window's real handler around a level that is made for it; what its showing then needs of the engine is not there, and it fails.
    static LevelUpController handed;
    static Action meanwhile; public static bool Make(ref LevelUpController __result) { var during = meanwhile; meanwhile = null; if (during != null) during(); __result = handed; return false; }
    static void Observing()
    {
        var harmony = Harmony12.HarmonyInstance.Create("probe.openings"); Type seen = K("Diagnostics.RetrainOpenings"); harmony.Patch(typeof(LevelUpController).GetMethod("CanLevelUp", F), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Due", F)), null, null); harmony.Patch(typeof(LevelUpController).GetMethod("Start", F), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Make", F)), null, null);
        var window = Blank<CharacterBuildController>(); var another = Blank<CharacterBuildController>(); var unit = Unit("id-observed").Descriptor; handed = Blank<LevelUpController>(); var openings = (IDisposable)Activator.CreateInstance(seen, F, null, new object[] { window }, null);
        Func<CharacterBuildController, bool, string> opens = (at, hides) => { at.HideInterface = hides; try { at.HandleLevelUpStart(unit); return null; } catch (Exception error) { return error.GetType().Name; } }; Func<int> count = () => (int)seen.GetProperty("Count", F).GetValue(openings, null);
        string refused = opens(window, true); int afterRefusal = count(); LevelUpController.Start(unit); int elsewhere = count(); opens(another, false); int other = count(); string shown = opens(window, false); int opened = count();
        Check(refused == null && afterRefusal == 0 && elsewhere == 0 && other == 0 && opened == 1 && ReferenceEquals(seen.GetMethod("At", F).Invoke(openings, new object[] { 0 }), handed) && ReferenceEquals(window.LevelUpController, handed), "of the window's own handler only the level it makes is observed, before it shows itself (" + shown + "): not a refused opening, a level made elsewhere or another window's");
        // Somebody opens the same window while its level is being made, and the making then fails or ends: the inner level is never the run's.
        Func<object> taken = () => seen.GetMethod("Taken", F).Invoke(openings, null); Func<int, object> at2 = index => seen.GetMethod("At", F).Invoke(openings, new object[] { index }); var inner = Blank<LevelUpController>(); var own = Blank<LevelUpController>();
        meanwhile = () => { handed = inner; opens(window, false); throw new InvalidOperationException("the making failed"); }; opens(window, false); bool failed = count() == 2 && at2(1) == null; var first = at2(0); taken(); meanwhile = () => { handed = inner; opens(window, false); throw new InvalidOperationException("the making failed"); }; opens(window, false); failed &= count() == 1 && taken() == null; handed = (LevelUpController)first; opens(window, false);
        meanwhile = () => { handed = inner; opens(window, false); handed = own; }; opens(window, false); Check(failed && count() == 3 && ReferenceEquals(at2(1), own), "a level opened while the window's own is still being made counts, and is not taken for it");
        var spot = K("Diagnostics.RuntimeAutomationHost").GetMethod("PlanOnlyPlace", F); Func<bool[], int> only = places => (int)spot.Invoke(null, new object[] { places }); Check(only(new bool[0]) == -1 && only(new[] { false, false }) == -1 && only(new[] { false, true }) == 1 && only(new[] { false, true, false, true }) == -2, "one button has a place, none has none, and two are told as two");
        openings.Dispose(); opens(window, false); Check(count() == 3, "after the retraining nothing is observed any more"); harmony.UnpatchAll("probe.openings");
    }
    public static bool OpenHire(object __instance) { var unit = Unit("id-hired").Descriptor; Opened(unit, 1); Set(__instance, "Hired", unit); return false; }
    public static bool CommitLevel(object __instance, Action assertBuilder, ref bool __result)
    {
        assertBuilder(); var levels = (JArray)Get(__instance, "Levels"); if (levels.Count + 1 == failsAt) throw new InvalidOperationException("the choice of level " + failsAt + " was refused"); commits++; levels.Add(new JObject()); __result = levels.Count < retrainedLevels;
        if (__result) { Opened(retrained.Descriptor, levels.Count + 1 + wrongLevel); if (twice) Opened(retrained.Descriptor, levels.Count + 1); } else { Set(builder, "LevelUpController", null); builder.Unit = null; builder.IsShow = false; }
        return false;
    }
    // Cancelling a level leaves the window and its controller as they are; only the window's own hiding clears them (CharacterBuildController.OnHide).
    public static bool CancelLevel(object __instance) { cancelled.Add(__instance); return false; }
    // The window's own Show and the engine's loading screen cannot be compiled here: the product's one release method calls these in their place.
    public static void ShowWindow(Kingmaker.UI.ServiceWindow.UIWindow window, bool state) { if (state || !ReferenceEquals(window, builder)) throw new InvalidOperationException("another window"); closings++; if (sticks) return; Set(builder, "LevelUpController", null); builder.IsShow = false; }
    public static bool Busy() { return dialogNow; }
    static bool heldNow = true, dialogNow;
    public static bool Held(ref bool __result) { __result = heldNow; return false; }
    public static bool Live() { if (!heldNow) throw new InvalidOperationException("custody"); return false; }
    public static bool Dialogs(ref bool __result) { __result = dialogNow; return false; }
    static IEnumerable<Harmony12.CodeInstruction> Releasing(IEnumerable<Harmony12.CodeInstruction> code)
    {
        foreach (var each in code)
        {
            var called = each.operand as MethodInfo; string to = called == null ? null : called.Name == "Show" ? "ShowWindow" : called.Name == "BuilderBusy" ? "Busy" : null;
            if (to != null) { each.opcode = System.Reflection.Emit.OpCodes.Call; each.operand = typeof(CavalierPlanProbe).GetMethod(to, F); }
            yield return each;
        }
    }
    static void Retraining(Harmony12.HarmonyInstance harmony, Game game)
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"), build = K("Diagnostics.Sprint8Build");
        Set(game, "UI", Blank(typeof(Game).GetField("UI", F).FieldType)); builder = Blank<CharacterBuildController>(); game.UI.CharacterBuildController = builder;
        Action<MethodInfo, string> stub = (method, with) => harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod(with, F)), null, null);
        stub(type.GetMethod("PlanLive", F), "Live"); stub(type.GetMethod("CavalierDialogShown", F), "Dialogs"); stub(build.GetMethod("StartRespec", F), "OpenRespec"); stub(build.GetMethods(F).Single(m => m.Name == "CommitBuilderLevel" && m.GetParameters().Length == 1), "CommitLevel"); stub(typeof(LevelUpController).GetMethod("Cancel", F), "CancelLevel"); harmony.Patch(type.GetMethod("ReleaseBuilder", F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Releasing", F)));
        object judged = Judged(harmony); JArray next = null; object running = null; Func<bool> released = () => (bool)type.GetMethod("ReleaseBuilder", F).Invoke(running, null); Func<bool> open = () => builder.LevelUpController != null || builder.IsShow;
        Func<int, IEnumerator> start = wrong =>
        {
            retrained = Unit("id-retrained"); retrainedLevels = 3; commits = closings = 0; failsAt = 0; sticks = false; wrongLevel = wrong; cancelled.Clear(); Set(builder, "LevelUpController", null); builder.IsShow = false; running = Blank(type);
            return (IEnumerator)type.GetMethod("PlanRebuild", F).Invoke(running, new object[] { game, JObject.Parse("{}"), retrained, Activator.CreateInstance(build, F, null, new object[] { null }, null), 3, judged, next = new JArray(), -1 });
        };
        Func<IEnumerator, string> finish = steps => { try { while (steps.MoveNext()) { } return null; } catch (InvalidOperationException error) { return error.Message; } };
        Check(finish(start(0)) == null && commits == 3 && cancelled.Count == 0 && closings == 0 && !open() && released(), "a retraining commits each successor its own commit opened, and cancels nothing");
        Check(next.Count == 2 && next.All(row => (bool)row["row"] && (bool)row["click"] && (string)row["by"] == "level") && (int)next[0]["level"] == 2 && (int)next[1]["level"] == 3 && asked.Count == 4, "a retraining writes down for each further level whether the class can be taken, on the character and a frame later on the copy: " + next.ToString(Newtonsoft.Json.Formatting.None));
        var lost = start(0); lost.MoveNext(); object successor = builder.LevelUpController; ((IDisposable)lost).Dispose();
        Check(commits == 1 && cancelled.Count == 1 && ReferenceEquals(cancelled[0], successor) && closings == 1 && !open() && released() && closings == 1, "a retraining that ends between two levels cancels the successor the last commit opened and closes its window, once");
        foreach (int level in new[] { 1, 2 })
        {
            var refused = start(0); failsAt = level; string said = finish(refused); Check(said != null && said.Contains("level " + level) && commits == level - 1 && cancelled.Count == 1 && closings == 1 && !open() && released(), "a choice refused at level " + level + " cancels that level and closes the window: " + said);
        }
        foreach (string stop in new[] { "a native dialog", "lost custody" })
        {
            var halted = start(0); halted.MoveNext(); successor = builder.LevelUpController; object admission = Blank(K("Diagnostics.CavalierCombatFixtureAdmission")), request = Blank(K("Diagnostics.RuntimeRequest")); Set(request, "Scenario", "cavalier-plan"); Set(admission, "request", request);
            Set(running, "fixtureAdmission", admission); Set(running, "plan", new JObject()); Set(running, "planSelection", new UnitEntityData[0]); Func<bool> settled = () => (bool)type.GetMethod("SettlePlan", F).Invoke(running, null);
            if (stop == "lost custody") heldNow = false; else dialogNow = true;
            ((IDisposable)halted).Dispose(); bool untouched = cancelled.Count == 0 && closings == 0 && ReferenceEquals(builder.LevelUpController, successor), refusedThen = !settled() && !settled();
            heldNow = true; dialogNow = false; sticks = true; bool still = !settled() && cancelled.Count == 1 && closings == 1; sticks = false; bool closed = released() && !open() && cancelled.Count == 1 && ReferenceEquals(cancelled[0], successor);
            Check(untouched && refusedThen && still && closed, "after " + stop + " the open builder stays as it is and nothing is settled; with the way clear its level is cancelled once, and it is settled only when the window is gone");
        }
        var replaced = start(0); replaced.MoveNext(); object other = Opened(retrained.Descriptor, 2); string why = finish(replaced);
        Check(why != null && commits == 1 && cancelled.Count == 0 && ReferenceEquals(builder.LevelUpController, other) && closings == 0 && !released() && cancelled.Count == 0 && closings == 0, "a builder that replaced it during the wait is neither filled, committed, cancelled nor closed, and while it is open nothing is settled: " + why);
        Set(builder, "LevelUpController", null); builder.IsShow = false; Check(released() && cancelled.Count == 0 && closings == 0, "once the replacement is gone by itself the claim ends");
        why = finish(start(1)); Check(why != null && commits == 1 && cancelled.Count == 0 && closings == 0 && !released(), "a successor for another level ends the retraining at once: " + why);
        twice = true; why = finish(start(0)); twice = false; other = builder.LevelUpController;
        Check(why != null && why.Contains("successor") && commits == 1 && cancelled.Count == 0 && closings == 0 && ReferenceEquals(builder.LevelUpController, other) && !released(), "a level replaced for the same character within the commit that opened it is not taken, and while it is open nothing is settled: " + why);
        // The held window stays open while another, idle one stands in its place.
        Set(builder, "m_CachedPtr", new IntPtr(1)); var hidden = start(0); hidden.MoveNext(); successor = builder.LevelUpController; var spare = Blank<CharacterBuildController>(); game.UI.CharacterBuildController = spare; ((IDisposable)hidden).Dispose(); bool kept = !released() && !released() && cancelled.Count == 0 && closings == 0 && ReferenceEquals(Get(running, "heldUi"), builder);
        game.UI.CharacterBuildController = builder; Check(kept && ReferenceEquals(builder.LevelUpController, successor) && released() && !open() && cancelled.Count == 1 && closings == 1, "a held window that is still open behind an idle one is not let go; back in its place it is closed as its own"); Set(builder, "m_CachedPtr", IntPtr.Zero);
        // The first opening, too: the run holds the window before there is a level in it.
        twiceAtFirst = true; why = finish(start(0)); twiceAtFirst = false; other = builder.LevelUpController;
        Check(why != null && why.Contains("successor") && commits == 0 && cancelled.Count == 0 && closings == 0 && ReferenceEquals(builder.LevelUpController, other) && !released() && cancelled.Count == 0, "a first level replaced within the call that opened it is not taken, and while it is open nothing is settled: " + why);
        // And the last frame: the retraining does not end under a level that somebody opened behind its last commit.
        var late = start(0); while (commits < 3 && late.MoveNext()) { } other = Opened(retrained.Descriptor, 4); bool waits = late.MoveNext() && late.MoveNext() && late.MoveNext(); ((IDisposable)late).Dispose(); bool barred = !released() && ReferenceEquals(builder.LevelUpController, other) && cancelled.Count == 0 && closings == 0;
        Set(builder, "LevelUpController", null); builder.IsShow = false; Check(waits && barred && commits == 3 && released() && Get(running, "heldUi") == null, "a level opened in the frame after the last commit is left alone, and the retraining is settled only when it is closed");
        late = start(0); while (commits < 3 && late.MoveNext()) { } other = Opened(retrained.Descriptor, 4); late.MoveNext(); Set(builder, "LevelUpController", null); builder.IsShow = false; Check(finish(late) == null && Get(running, "heldUi") == null && cancelled.Count == 0, "once that one is closed the retraining ends by itself");
        Sight(game, type);
        Closing(harmony, type, build, judged, released, () => running, value => running = value);
    }
    // What the run writes down about a new animal: first it waits to be made and the copy, which has its id alone, finds nothing; then the game made it.
    static void Sight(Game game, Type type)
    {
        object heldState = Get(game, "State"), heldCreator = Get(game, "EntityCreator"), heldModes = Get(game, "m_GameModes"); Set(game, "m_GameModes", Activator.CreateInstance(typeof(Game).GetField("m_GameModes", F).FieldType));
        var creator = new Kingmaker.Controllers.EntityCreationController(); var waiting = (List<Kingmaker.Controllers.EntityCreationController.CreateEntry>)Get(creator, "m_ToCreate"); var units = new Kingmaker.EntitySystem.EntityPool<UnitEntityData>(true);
        var state = Blank(typeof(Game).GetField("State", F).FieldType); Set(state, "Units", units); Set(game, "State", state); Set(game, "EntityCreator", creator);
        try
        {
            var animal = Unit("id-new-animal"); var copy = Unit("id-copy").Descriptor; var progression = Blank<UnitProgressionData>(); Set(progression, "Features", new FeatureCollection(copy)); Set(copy, "Progression", progression);
            object link = Activator.CreateInstance(typeof(UnitReference)); typeof(UnitReference).GetField("m_UniqueId", F).SetValue(link, animal.UniqueId); Set(copy, "m_Pet", link); var level = Blank<LevelUpController>(); Set(level, "Preview", copy);
            Func<JObject> look = () => (JObject)type.GetMethod("PlanNextSight", F).Invoke(null, new object[] { level, animal.UniqueId });
            waiting.Add(new Kingmaker.Controllers.EntityCreationController.CreateEntry { Entity = animal }); var before = look(); waiting.Clear(); units.GetType().GetMethod("HandleAdded", F).Invoke(units, new object[] { null, animal }); var after = look();
            Check((int)before["waiting"] == 1 && (int)before["unit"] == 0 && (string)before["found"] == null && (int)after["waiting"] == 0 && (int)after["unit"] == 1 && (string)after["found"] == animal.UniqueId && ((JArray)after["spawned"]).Count == 0,
                "the run writes down where the new animal stands: waiting and not found by the copy, then made and found: " + before.ToString(Newtonsoft.Json.Formatting.None) + after.ToString(Newtonsoft.Json.Formatting.None));
        }
        finally { Set(game, "State", heldState); Set(game, "EntityCreator", heldCreator); Set(game, "m_GameModes", heldModes); }
    }

    // ---- the next level's window filled, closed by the player's own answer and opened again (KI10A1): whose the window is at every moment, also where the
    // game's own code fails halfway. The answer, the filling and the looks at the character are stand-ins; the claim and its release are the product's.
    static string answer, listener; static int filledOnce;
    public static bool FillLevel(Action assertBuilder, ref JObject __result) { assertBuilder(); filledOnce++; __result = new JObject(); return false; }
    public static bool Answer() { if (answer == "stays") return false; if (answer == "throws") throw new InvalidOperationException("the window's own closing failed"); Set(builder, "LevelUpController", null); builder.IsShow = false; return false; }
    public static IEnumerator NoFrames(object host, int frames) { return new object[1].GetEnumerator(); }
    public static bool NoOwner(ref JObject __result) { __result = new JObject(); return false; }
    public static bool NoAnimals(ref JArray __result) { __result = new JArray(); return false; }
    public static bool Due(ref bool __result) { __result = true; return false; }
    // The call that opens the window goes to every listener, and the window is one of them: one before it may have opened the window for somebody else, one after it may replace
    // what it opened, and it may open and then fail. What a listener throws the game writes down and goes on.
    public static bool Start(UnitDescriptor unit) { if (listener != "silent") { ours = Opened(unit, 2); if (listener == "within") Opened(unit, 2); if (listener == "throws") throw new InvalidOperationException("the window's own opening failed"); } return false; }
    static object ours;
    public static void OpenAgain(Action<Kingmaker.PubSubSystem.ILevelUpInitiateUIHandler> action) { if (listener == "foreign" || listener == "passing") Opened(Unit("id-foreign").Descriptor, 2); if (listener == "passing") { Set(builder, "LevelUpController", null); builder.IsShow = false; } try { action(builder); } catch (InvalidOperationException) { } if (listener == "replaced") Opened(retrained.Descriptor, 2); }
    static IEnumerable<Harmony12.CodeInstruction> Reopening(IEnumerable<Harmony12.CodeInstruction> code)
    {
        foreach (var each in code)
        {
            var called = each.operand as MethodInfo; string to = called == null ? null : called.Name == "RaiseEvent" ? "OpenAgain" : called.Name == "PlanFrames" ? "NoFrames" : called.Name == "BuilderBusy" ? "Busy" : null;
            if (to != null) { each.opcode = System.Reflection.Emit.OpCodes.Call; each.operand = typeof(CavalierPlanProbe).GetMethod(to, F); }
            yield return each;
        }
    }
    static void Closing(Harmony12.HarmonyInstance harmony, Type type, Type build, object graph, Func<bool> released, Func<object> host, Action<object> take)
    {
        Action<MethodInfo, string> stub = (method, with) => harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod(with, F)), null, null); var changed = new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Reopening", F));
        stub(build.GetMethod("FillBuilderLevel", F), "FillLevel"); stub(typeof(CharacterBuildController).GetMethod("OnHideDialogAnswer", F), "Answer"); stub(type.GetMethod("PlanNextOwner", F), "NoOwner"); stub(type.GetMethod("PlanNextAnimals", F), "NoAnimals"); stub(typeof(LevelUpController).GetMethod("CanLevelUp", F), "Due"); stub(typeof(CharacterBuildController).GetMethod("HandleLevelUpStart", F), "Start");
        Type iterator = type.GetNestedTypes(F).Single(t => t.Name.StartsWith("<PlanCloseAndReopen>d__")); harmony.Patch(iterator.GetMethod("MoveNext", F), null, null, changed);
        foreach (MethodInfo free in type.GetNestedTypes(F).Concat(new[] { type }).SelectMany(t => t.GetMethods(F)).Where(m => m.Name.StartsWith("<PlanCloseAndReopen>g__Free"))) harmony.Patch(free, null, null, changed);
        Func<bool> open = () => builder.LevelUpController != null || builder.IsShow;
        foreach (var row in new[] { new[] { "", "" }, new[] { "stays", "" }, new[] { "throws", "" }, new[] { "", "throws" }, new[] { "", "foreign" }, new[] { "", "replaced" }, new[] { "", "within" }, new[] { "", "silent" }, new[] { "", "gap" }, new[] { "", "elsewhere" }, new[] { "", "passing" } })
        {
            answer = row[0]; listener = row[1]; filledOnce = commits = closings = 0; sticks = false; ours = null; cancelled.Clear(); retrained = Unit("id-retrained"); var animal = Unit("id-animal");
            typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("HoldingState", F).GetSetMethod(true).Invoke(animal, new object[] { Blank<Kingmaker.EntitySystem.SceneEntitiesState>() }); object link = Activator.CreateInstance(typeof(UnitReference)); typeof(UnitReference).GetField("m_Unit", F).SetValue(link, animal); typeof(UnitReference).GetField("m_UniqueId", F).SetValue(link, animal.UniqueId); Set(retrained.Descriptor, "m_Pet", link);
            take(Blank(type)); var first = Opened(retrained.Descriptor, 2); type.GetMethod("HoldBuilder", F).Invoke(host(), new object[] { builder, first, retrained.Descriptor }); int taken = 0; var into = new JObject();
            var openings = (IDisposable)Activator.CreateInstance(K("Diagnostics.RetrainOpenings"), F, null, new object[] { builder }, null);
            var steps = (IEnumerator)type.GetMethod("PlanCloseAndReopen", F).Invoke(host(), new object[] { builder, openings, Activator.CreateInstance(build, F, null, new object[] { null }, null), retrained, graph, JObject.Parse("{}"), 12, into, new Action(() => { }), new Action(() => taken++) });
            // In the frames between the two windows: whose claim stands, and what a window that somebody opens then does to it.
            bool barrier = false, between = false; Action pause = () =>
            {
                barrier = ReferenceEquals(Get(host(), "heldUi"), builder) && Get(host(), "heldLevel") == null && !open();
                if (listener == "gap") { Opened(retrained.Descriptor, 2); between = !released() && cancelled.Count == 0 && closings == 0 && open(); }
                if (listener == "elsewhere") Game.Instance.UI.CharacterBuildController = Blank<CharacterBuildController>();
            };
            string why = null; try { while (steps.MoveNext()) pause(); } catch (InvalidOperationException error) { why = error.Message; } catch (TargetInvocationException error) { why = error.InnerException.Message; } finally { openings.Dispose(); }
            if (listener == "elsewhere") between = released();
            Game.Instance.UI.CharacterBuildController = builder; object left = builder.LevelUpController; object claimed = Get(host(), "heldLevel"); string name = "the next level's window " + (row[0] + row[1] == "" ? "closes and opens again" : row[0] != "" ? "that " + (row[0] == "stays" ? "does not close" : "fails while it closes") : row[1] == "throws" ? "opens again and its own opening fails" : row[1] == "foreign" ? "is opened for somebody else before the game's own turn" : row[1] == "replaced" ? "opens again and is replaced for the same character" : row[1] == "within" ? "opens again and is replaced before its own opening returns" : row[1] == "silent" ? "does not open again" : row[1] == "passing" ? "is opened and closed for somebody else before the game's own turn" : row[1] == "gap" ? "is opened by somebody else while the companion comes" : "belongs to another screen when it is to open again");
            if (row[0] == "") Check(barrier, name + ": in the frames between, the run still holds the closed window");
            if (row[0] + row[1] == "") Check(why == null && taken == 1 && filledOnce == 1 && !ReferenceEquals(left, first) && ReferenceEquals(claimed, left) && into["closed"] != null, name + ": it was filled once and the run holds the new one: " + why);
            else if (row[1] == "silent" || row[1] == "elsewhere" || row[1] == "passing") Check((between || row[1] != "elsewhere") && why != null && taken == 0 && ours == null && claimed == null && released() && Get(host(), "heldUi") == null && cancelled.Count == 0 && closings == 0, name + ": nothing was taken, and the claim ends: " + why);
            else if (row[1] == "gap") { bool held = !released(); Set(builder, "LevelUpController", null); builder.IsShow = false; Check(why != null && taken == 0 && ours == null && between && held && cancelled.Count == 0 && closings == 0 && released(), name + ": it is left alone, and nothing is settled before it is closed: " + why); }
            else if (row[1] == "replaced" || row[1] == "within") Check(why != null && taken == 0 && ReferenceEquals(claimed, ours) && !ReferenceEquals(left, ours) && !released() && cancelled.Count == 0 && closings == 0 && ReferenceEquals(builder.LevelUpController, left), name + ": the newer one is neither cancelled nor closed, and nothing is settled while it is open: " + why);
            else if (row[1] == "foreign") Check(why != null && taken == 0 && ours == null && claimed == null && !released() && !released() && cancelled.Count == 0 && closings == 0 && ReferenceEquals(builder.LevelUpController, left), name + ": it is neither cancelled nor closed, and nothing is settled while it is open");
            else Check(why != null && taken == 0 && ReferenceEquals(claimed, left) && released() && !open() && cancelled.Count == 1 && ReferenceEquals(cancelled[0], left) && closings == 1, name + ": the run still holds it, and its early end cancels that one level and closes it: " + why);
            Set(builder, "LevelUpController", null); builder.IsShow = false;
        }
    }

    // ---- the same retraining inside the product's own private publication: whatever ends it, the class leaves the native list again. The
    // publication service's two operations on that list and its authorization file are stand-ins.
    static Kingmaker.Blueprints.Root.ProgressionRoot classList; static Kingmaker.Blueprints.Classes.BlueprintCharacterClass published; static int withdrawals;
    public static bool Publish(object __instance, ref bool __result, ref string error) { FieldInfo lease = __instance.GetType().GetField("publication", F); lease.SetValue(__instance, Blank(lease.FieldType)); classList.CharacterClasses = classList.CharacterClasses.Concat(new[] { published }).ToArray(); error = null; __result = true; return false; }
    public static bool Withdraw(object __instance, ref bool __result) { withdrawals++; __instance.GetType().GetField("publication", F).SetValue(__instance, null); K("Integration.CavalierLevelSessions").GetMethod("RefreshRows", F).Invoke(null, null); classList.CharacterClasses = classList.CharacterClasses.Where(c => !ReferenceEquals(c, published)).ToArray(); __result = true; return false; }
    static AutolevelupState prefers; public static bool Preferred(ref AutolevelupState __result) { __result = prefers; return false; } public static bool Prefer(AutolevelupState value) { prefers = value; return false; }
    static System.IO.FileStream authority; public static bool Authorize(ref System.IO.FileStream __result) { __result = authority; return false; }
    // The two classes of this part, by name: the one offered here stands after the native one.
    public static bool ClassName(Kingmaker.Blueprints.Classes.BlueprintCharacterClass __instance, ref string __result) { __result = ReferenceEquals(__instance, published) ? "Cavalier" : "Barbarian"; return false; }
    static void Publication(Harmony12.HarmonyInstance harmony, Game game)
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"), service = K("Integration.CavalierClassService"), build = K("Diagnostics.Sprint8Build"); Action<MethodInfo, string> stub = (method, with) => harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod(with, F)), null, null);
        stub(typeof(Kingmaker.Blueprints.Classes.BlueprintCharacterClass).GetMethod("get_Name", F), "ClassName");
        stub(service.GetMethods(F).Single(m => m.Name == "PublishPrivately" && m.GetParameters().Length == 2), "Publish"); stub(service.GetMethod("WithdrawPrivatePublication", F), "Withdraw"); stub(type.GetMethod("OpenGuardedAuthorization", F), "Authorize");
        classList = Blank<Kingmaker.Blueprints.Root.ProgressionRoot>(); published = Blank<Kingmaker.Blueprints.Classes.BlueprintCharacterClass>(); var native = Blank<Kingmaker.Blueprints.Classes.BlueprintCharacterClass>(); classList.CharacterClasses = new[] { native }; Set(blueprintRoot, "Progression", classList);
        FieldInfo level = typeof(Kingmaker.UI.SettingsUI.SettingsRoot.SettingsListScreen).GetField("AutoLevelup", F); object auto = Blank(level.FieldType); level.SetValue(Kingmaker.UI.SettingsUI.SettingsRoot.Instance, auto); PropertyInfo value = level.FieldType.GetProperty("CurrentValue", F); stub(value.GetGetMethod(), "Preferred"); stub(value.GetSetMethod(), "Prefer"); prefers = (AutolevelupState)2;
        Func<bool> open = () => builder.LevelUpController != null || builder.IsShow; object graph = Blank(K("Integration.CavalierClassGraph")); Set(graph, "Class", published); string file = System.IO.Path.GetTempFileName();
        // The class rows of the one window there is: whoever has it open keeps them, and they are made anew once it is closed.
        var rows = Blank<Kingmaker.Assets.UI.LevelUp.CharBSelectorLayer>(); var selector = Blank<Kingmaker.Assets.UI.LevelUp.CharBFeatureSelector>(); selector.SelectorLayerBody = rows; var phase = Blank(typeof(CharacterBuildController).GetMember("Class", F).Select(m => m is FieldInfo ? ((FieldInfo)m).FieldType : ((PropertyInfo)m).PropertyType).Single()); Set(phase, "m_Selector", selector); Set(builder, "Class", phase);
        Set(builder, "m_CachedPtr", new IntPtr(1));   // to the engine's own comparison the window exists, until this part ends
        foreach (string end in new[] { "", "replaced", "custody" })
        {
            rows.SelectorItems = new List<Kingmaker.Assets.UI.LevelUp.CharBuildSelectorItem> { null }; rows.isInit = true;
            object host = Blank(type), request = Blank(K("Diagnostics.RuntimeRequest")); Set(host, "CavalierClass", Blank(service)); Set(host, "request", request); authority = new System.IO.FileStream(file, System.IO.FileMode.Open); withdrawals = 0; var into = new JObject(); object before = value.GetValue(auto, null);
            retrained = Unit("id-retrained"); retrainedLevels = 3; commits = closings = failsAt = 0; sticks = false; wrongLevel = 0; cancelled.Clear(); Set(builder, "LevelUpController", null); builder.IsShow = false;
            object sequence = type.GetMethod("PlanRebuild", F).Invoke(host, new object[] { game, JObject.Parse("{}"), retrained, Activator.CreateInstance(build, F, null, new object[] { null }, null), 3, graph, new JArray(), -1 });
            var whole = (IEnumerator)type.GetMethod("PlanPublished", F).Invoke(host, new[] { game, graph, into, sequence }); whole.MoveNext(); bool shown = classList.CharacterClasses.Contains(published) && prefers == AutolevelupState.Off; object successor = builder.LevelUpController, other = null; string why = null;
            if (end == "custody") ((IDisposable)whole).Dispose(); else { if (end == "replaced") other = Opened(retrained.Descriptor, 2); try { while (whole.MoveNext()) { } } catch (InvalidOperationException error) { why = error.Message; } }
            bool own = end == "" ? why == null && commits == 3 && cancelled.Count == 0 : end == "custody" ? commits == 1 && cancelled.Count == 1 && ReferenceEquals(cancelled[0], successor) && !open() : why != null && commits == 1 && cancelled.Count == 0 && ReferenceEquals(builder.LevelUpController, other);
            Check(shown && own && withdrawals == 1 && classList.CharacterClasses.Length == 1 && ReferenceEquals(classList.CharacterClasses[0], native) && (bool)into["withdrawnExact"] && (bool)into["autoLevelRestored"] && Equals(value.GetValue(auto, null), before) && !authority.CanRead,
                "a retraining that " + (end == "" ? "ends" : end == "replaced" ? "finds its builder replaced (" + why + ")" : "loses its custody") + " withdraws the private publication, its authorization and the auto-level setting");
            bool emptied = rows.SelectorItems.Count == 0 && !rows.isInit, early = (bool)type.GetMethod("ReleaseBuilder", F).Invoke(host, null), still = rows.SelectorItems.Count == 1 && rows.isInit; Set(builder, "LevelUpController", null); builder.IsShow = false;
            bool settled = (bool)type.GetMethod("ReleaseBuilder", F).Invoke(host, null) && rows.SelectorItems.Count == 0 && !rows.isInit;
            Check(settled && (end == "replaced" ? !emptied && !early && still : emptied && early), end == "replaced" ? "the rows of somebody else's open window stay until it is closed, and are made anew then" : "after " + (end == "" ? "its end" : "lost custody") + " the window's rows are made anew at once");
        }
        // Withdrawn under another window that is open, and that window then replaced by the idle one the run holds: the other one's rows are still owed, and are made anew once it is closed.
        {
            rows.SelectorItems = new List<Kingmaker.Assets.UI.LevelUp.CharBuildSelectorItem> { null }; rows.isInit = true; object owner = Blank(type); var idle = Blank<CharacterBuildController>(); Set(idle, "m_CachedPtr", new IntPtr(1));
            type.GetMethod("HoldBuilder", F).Invoke(owner, new object[] { idle, null, null }); object opened = Opened(retrained.Descriptor, 2); FieldInfo held = K("Integration.CavalierLevelSessions").GetField("RowsHeld", F); held.SetValue(null, type.GetMethod("ForeignBuilder", F).Invoke(owner, null));
            bool barred = (bool)held.GetValue(null); K("Integration.CavalierLevelSessions").GetMethod("RefreshRows", F).Invoke(null, null); held.SetValue(null, false); game.UI.CharacterBuildController = idle; Func<bool> release = () => (bool)type.GetMethod("ReleaseBuilder", F).Invoke(owner, null);
            bool waits = !release() && !release() && rows.SelectorItems.Count == 1 && rows.isInit && ReferenceEquals(builder.LevelUpController, opened); Set(builder, "LevelUpController", null); builder.IsShow = false;
            Check(barred && waits && release() && rows.SelectorItems.Count == 0 && !rows.isInit, "a window under which the class was withdrawn keeps its rows while it is open, also behind another one, and they are made anew once it is closed");
            // The same, and the other window is gone with its screen: the present one's rows may still show the class.
            var later = Blank<CharacterBuildController>(); Set(later, "m_CachedPtr", new IntPtr(1)); Set(later, "Class", phase); Set(builder, "Class", null); rows.SelectorItems = new List<Kingmaker.Assets.UI.LevelUp.CharBuildSelectorItem> { null }; rows.isInit = true; game.UI.CharacterBuildController = builder;
            type.GetMethod("HoldBuilder", F).Invoke(owner, new object[] { later, null, null }); held.SetValue(null, true); K("Integration.CavalierLevelSessions").GetMethod("RefreshRows", F).Invoke(null, null); held.SetValue(null, false); Set(builder, "m_CachedPtr", IntPtr.Zero); game.UI.CharacterBuildController = later;
            Check(release() && rows.SelectorItems.Count == 0 && !rows.isInit, "once that window no longer exists the present one's rows are made anew"); Set(builder, "m_CachedPtr", new IntPtr(1)); Set(builder, "Class", phase); game.UI.CharacterBuildController = builder;
            // And the window that the run held is gone itself, with its level still written in it.
            var gone = Blank<CharacterBuildController>(); Set(gone, "m_CachedPtr", new IntPtr(1)); gone.IsShow = true; type.GetMethod("HoldBuilder", F).Invoke(owner, new object[] { gone, null, null }); bool shown = release(); Set(gone, "m_CachedPtr", IntPtr.Zero);
            Check(!shown && release(), "a held window that no longer exists is not waited for, one that is shown is");
        }
        System.IO.File.Delete(file); Set(builder, "m_CachedPtr", IntPtr.Zero); Set(builder, "Class", null);
    }

    // ---- the ground order back to the arena's start, on the product's own iterator; the order itself moves the unit as told here
    static Queue<float> reached; static int groundOrders; static UnitEntityData walker;
    public static bool Origin(ref UnityEngine.Vector3 __result) { __result = new UnityEngine.Vector3(0f, 0f, 0f); return false; }
    public static bool Level(UnityEngine.Vector3 point, ref UnityEngine.Vector3 __result) { __result = point; return false; }
    public static bool Nobody(ref UnitEntityData __result) { __result = null; return false; }
    public static bool AtOnce(ref IEnumerator __result) { __result = new object[0].GetEnumerator(); return false; }
    public static bool Walk() { groundOrders++; Set(walker, "m_Position", new UnityEngine.Vector3(reached.Dequeue(), 0f, 0f)); return false; }
    static void Returning(Harmony12.HarmonyInstance harmony)
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"); Action<MethodInfo, string> stub = (method, with) => harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod(with, F)), null, null);
        stub(type.GetMethod("PlanLanePoint", F), "Origin"); stub(type.GetMethod("PlanOnSurface", F), "Level"); stub(type.GetMethod("PlanMountOf", F), "Nobody"); stub(type.GetMethod("PlanReady", F), "AtOnce"); stub(typeof(Kingmaker.UI.Selection.SelectionManager).GetMethod("SelectUnit", F), "Skip");
        stub(typeof(Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler).GetMethod("MoveSelectedUnitsToPoint", new[] { typeof(UnityEngine.Vector3), typeof(bool) }), "Walk");
        var shown = typeof(Kingmaker.UI.Selection.SelectionManager).GetProperty("Instance"); object held = shown.GetValue(null, null); shown.GetSetMethod(true).Invoke(null, new object[] { Blank<Kingmaker.UI.Selection.SelectionManager>() });
        try
        {
            Func<float[], string[]> move = places =>
            {
                walker = Unit("id-walker"); Set(walker, "Commands", new Kingmaker.UnitLogic.Commands.UnitCommands(walker)); Set(walker, "m_Position", new UnityEngine.Vector3(9f, 0f, 0f)); reached = new Queue<float>(places); groundOrders = 0; object host = Blank(type); var result = new JObject(); string why = "";
                var flat = (IEnumerator)type.GetMethod("PlanFlatten", F).Invoke(null, new[] { type.GetMethod("PlanMove", F).Invoke(host, new object[] { walker, 0f, false, result }), (Action)(() => { }) });
                try { while (flat.MoveNext()) Set(host, "elapsedSeconds", (double)Get(host, "elapsedSeconds") + 0.6); } catch (InvalidOperationException error) { why = error.Message; }
                return new[] { groundOrders + "/" + result["orders"] + "/" + (result["gap"] == null ? "none" : result["gap"].ToString()), why };
            };
            Func<float, float, float, UnityEngine.Vector3> at = (x, y, z) => new UnityEngine.Vector3(x, y, z); Func<UnityEngine.Vector3[], float> height = p => (float)type.GetMethod("PlanHeight", F).Invoke(null, new object[] { p[0], p[1], p[2], p[3] });
            float slope = height(new[] { at(-2f, 9f, 18f), at(-2f, 12f, 24f), at(4f, 9.6f, 18f), at(1f, -50f, 21f) }), turned = height(new[] { at(-2f, 9f, 18f), at(4f, 9.6f, 18f), at(-2f, 12f, 24f), at(1f, 70f, 21f) }), flat7 = height(new[] { at(0f, 7f, 0f), at(0f, 7f, 5f), at(5f, 7f, 0f), at(1f, 0f, 1f) });
            Check(Math.Abs(slope - 10.8f) < 0.001f && Math.Abs(turned - 10.8f) < 0.001f && Math.Abs(flat7 - 7f) < 0.001f, "the goal of a ground order takes the height of the walking triangle under it, whatever height it is asked with");
            FieldInfo braking = typeof(Kingmaker.View.UnitMovementAgentBase).GetField("m_Acceleration", BindingFlags.Instance | BindingFlags.NonPublic); Check(braking != null && braking.FieldType == typeof(float), "the native mover has the braking rate that the engine reads");
            Check(move(new[] { 0f })[0] == "1/1/0", "a ground order that arrives is given once");
            Check(string.Join(" ", move(new[] { 4f, 0f })) == "2/2/0 ", "one that ends short is given again, and the number is recorded");
            // A walk of nine steps of one metre, a tenth of a second of game time each, after two idle frames; the speed changes on the way.
            walker = Unit("id-walker"); Set(walker.Descriptor, "Stats", new CharacterStats(walker.Descriptor)); walker.Stats.Speed.BaseValue = 40; Set(walker, "Commands", new Kingmaker.UnitLogic.Commands.UnitCommands(walker)); reached = new Queue<float>(new[] { 9f }); object walking = Blank(type); var seen = new JObject();
            var steps = (IEnumerator)type.GetMethod("PlanFlatten", F).Invoke(null, new[] { type.GetMethod("PlanMove", F).Invoke(walking, new object[] { walker, 0f, false, seen }), (Action)(() => { }) });
            for (int i = 0; steps.MoveNext(); i++) { Set(walking, "elapsedSeconds", (double)Get(walking, "elapsedSeconds") + 0.1); Game.Instance.Player.GameTime += TimeSpan.FromSeconds(0.1); if (i >= 2 && i < 11) { Set(walker, "m_Position", new UnityEngine.Vector3(10f - i, 0f, 0f)); if (i == 5) walker.Stats.Speed.BaseValue = 30; } }
            var walks = (JArray)seen["walks"]; Check(walks.Count == 1 && walks[0].Count() == 2 && Math.Abs((double)walks[0][0][0] + (double)walks[0][1][0] - 9) < 0.01 && Math.Abs((double)walks[0][0][1] + (double)walks[0][1][1] - 0.9) < 0.01 && (int)walks[0][0][2] == 40 && (int)walks[0][1][2] == 30 && (int)walks[0][0][3] + (int)walks[0][1][3] == 9 && (int)walks[0][1][4] == 0, "a walk is measured from its first step to its last, in parts of one speed with their frames: " + walks.ToString(Newtonsoft.Json.Formatting.None));
            string[] blocked = move(new[] { 4f, 3f, 2f, 0f }); Check(blocked[0] == "3/3/none" && blocked[1].Contains("2 m from its point of the lane"), "after three short orders the step fails: " + blocked[1]);
        }
        finally { shown.GetSetMethod(true).Invoke(null, new object[] { held }); }
    }

    // ---- the mount step: the product's own step, delivery refusal and its record; the native click and the pair itself are stubs
    sealed class Quiet : System.Runtime.Remoting.Proxies.RealProxy
    {
        internal Quiet(Type shape) : base(shape) { }
        public override System.Runtime.Remoting.Messaging.IMessage Invoke(System.Runtime.Remoting.Messaging.IMessage call) { return new System.Runtime.Remoting.Messaging.ReturnMessage(null, null, 0, null, (System.Runtime.Remoting.Messaging.IMethodCallMessage)call); }
    }
    static Action clicked;
    public static bool Clicked(object controls, UnitEntityData caster, BlueprintScriptableObject ability, UnitEntityData target) { clicked(); return true; }
    // The click asks the engine for its objects, so it cannot even be compiled here: the step that gives it calls this instead.
    public static IEnumerable<Harmony12.CodeInstruction> WithoutScene(IEnumerable<Harmony12.CodeInstruction> code)
    {
        foreach (var line in code) { var called = line.operand as MethodInfo; if (called != null && called.Name == "Click" && called.DeclaringType.Name == "Sprint5Fixture") line.operand = typeof(CavalierPlanProbe).GetMethod("Clicked", F); yield return line; }
    }
    static void Mounting(Harmony12.HarmonyInstance harmony, Game game)
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"), controls = K("Integration.NativeMountedControlService"), service = K("Integration.GameMountedRelationshipService"), action = K("Integration.MountedPlayerActionController"), kinds = K("Domain.NativeMountedControlKind");
        Action<MethodInfo, string> stub = (method, with) => harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod(with, F)), null, null);
        stub(type.GetMethod("PlanReady", F), "AtOnce");
        harmony.Patch(type.GetNestedTypes(F).Single(n => n.Name.StartsWith("<PlanMount>")).GetMethod("MoveNext", F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("WithoutScene", F)));
        FieldInfo modes = typeof(Game).GetField("m_GameModes", F); modes.SetValue(game, Activator.CreateInstance(modes.FieldType)); object quiet = new Quiet(K("Logging.IModLogger")).GetTransparentProxy();
        Func<Action<object, UnitEntityData, UnitEntityData, Action>, string[]> mount = order =>
        {
            UnitEntityData rider = Unit("id-rider"), dog = Unit("id-dog"), other = Unit("id-other"); foreach (var unit in new[] { rider, dog, other }) Set(unit, "Commands", new Kingmaker.UnitLogic.Commands.UnitCommands(unit)); Set(rider.Descriptor, "m_Pet", (UnitReference)dog);
            object host = Blank(type), native = Blank(controls), boundary = Blank(service), player = Blank(action), world = Blank(K("Integration.MountedWorldService")), coordinator = Blank(K("Domain.MountedRelationshipCoordinator"));
            Set(native, "logger", quiet); Set(player, "logger", quiet); Set(player, "feedbackState", Activator.CreateInstance(K("Domain.MountedPlayerActionFeedbackState"), new object[] { "" })); Set(boundary, "PlayerActions", player); Set(boundary, "LastResult", "PASS: state=Mounted"); Set(boundary, "coordinator", coordinator); Set(boundary, "World", world);
            FieldInfo roster = world.GetType().GetField("Registry", F);
            object registry = Activator.CreateInstance(roster.FieldType, F, null, new object[] { (Func<UnitEntityData, string>)(unit => unit.UniqueId) }, null); roster.SetValue(world, registry); Set(host, "nativeControls", native); Set(host, "relationship", boundary);
            // As the real host has it: the pair of each rider's last order, here with an earlier one of somebody else.
            var made = new Dictionary<string, string>(StringComparer.Ordinal); made["id-other"] = "earlier"; Set(host, "planPairs", made);
            // As TryDispatch does it: the player action refuses or not, and the service rejects the dispatch.
            Func<string, UnitEntityData, UnitEntityData, bool> dispatch = (kind, by, to) =>
            {
                if ((bool)action.GetMethods(F).Single(m => m.Name == "TryExecuteNativeMount" && m.GetParameters().Length == 3).Invoke(player, new object[] { by, to, "shell" })) return true;
                controls.GetMethod("RejectDispatch", F).Invoke(native, new object[] { Enum.Parse(kinds, kind), by, to, null, player, null }); return false;
            };
            Action pair = () =>
            {
                Type owners = roster.FieldType.Assembly.GetType("KingmakerMountedCombat.Domain.MountedPairOwner`2").MakeGenericType(typeof(UnitEntityData), service); object owner = Blank(owners); Set(owner, "Rider", rider); Set(owner, "Mount", dog); Set(owner, "Boundary", boundary); Set(owner, "Generation", 1L); Set(owner, "RiderId", "id-rider"); Set(owner, "MountId", "id-dog"); owners.GetMethod("Activate", F).Invoke(owner, null);
                var actors = (IDictionary)Get(registry, "actors"); actors.Add("id-rider", owner); actors.Add("id-dog", owner); ((IList)Get(registry, "owners")).Add(owner); Set(coordinator, "State", Enum.Parse(K("Domain.RelationshipState"), "Mounted"));
            };
            string why = ""; var result = new JObject(); int waits = 0;
            order(dispatch, rider, other, null); clicked = () => order(dispatch, rider, dog, pair);
            var step = (IEnumerator)type.GetMethod("PlanFlatten", F).Invoke(null, new[] { type.GetMethod("PlanMount", F).Invoke(host, new object[] { rider, result }), (Action)(() => { }) });
            try { while (step.MoveNext()) { waits++; Set(host, "elapsedSeconds", (double)Get(host, "elapsedSeconds") + 10); } } catch (InvalidOperationException error) { why = error.Message; }
            return new[] { why, result["pair"] == null ? "" : (string)result["pair"]["rider"], waits.ToString(), (string)Get(boundary, "LastResult"), Get(native, "DispatchRejectedCount").ToString(),
                made.Count + (made["id-other"] == "earlier" && result["pair"] != null && made.ContainsKey("id-rider") && made["id-rider"] == (string)result["pair"]["id"] ? ":kept" : ":") };
        };
        Func<object, string, UnitEntityData, UnitEntityData, bool> give = (dispatch, kind, by, to) => ((Func<string, UnitEntityData, UnitEntityData, bool>)dispatch)(kind, by, to);
        string[] refused = mount((dispatch, rider, to, pair) => { if (pair != null) give(dispatch, "MountCompanion", rider, to); });
        Check(refused[0] == "The mount was refused: Mount can execute only in the active world view." && refused[2] == "0" && refused[3] == "PASS: state=Mounted" && refused[4] == "1" && refused[5] == "1:", "a click that is accepted and refused at delivery ends the step with that dispatch's own reason, not the relationship's stale result: " + refused[0]);
        string[] mounted = mount((dispatch, rider, to, pair) => { if (pair == null) give(dispatch, "MountCompanion", rider, to); else pair(); });
        Check(mounted[0] == "" && mounted[1] == "id-rider" && mounted[4] == "1" && mounted[5] == "2:kept", "a mount succeeds although an earlier dispatch had been refused, and its pair is kept beside another rider's");
        string[] beside = mount((dispatch, rider, to, pair) => { if (pair != null) { give(dispatch, "Dismount", rider, rider); give(dispatch, "MountCompanion", to, rider); pair(); } });
        Check(beside[0] == "" && beside[1] == "id-rider" && beside[4] == "2" && beside[5] == "2:kept", "another dispatch refused meanwhile is not taken for this one");
        string[] silent = mount((dispatch, rider, to, pair) => { }); Check(silent[0].Contains("waited 30 s for the mounted pair") && silent[1] == "" && silent[5] == "1:", "a mount that is neither refused nor made still runs out of time");
    }

    // ---- what the first failure leaves behind, written by the product's own release
    public static bool Places(IEnumerable<UnitEntityData> units, ref JArray __result) { __result = new JArray(units.Select(u => u.UniqueId).ToArray()); return false; }
    static void Stopping(Harmony12.HarmonyInstance harmony, Game game)
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"), traced = K("Diagnostics.CavalierPlanTrace"); UnitEntityData rider = Unit("id-rider"), target = Unit("id-target");
        harmony.Patch(type.GetMethod("PlanStates", F), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Places", F)), null, null); harmony.Patch(type.GetMethod("PlanMountedRider", F), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Nobody", F)), null, null);
        harmony.Patch(typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("IsInState", F).GetGetMethod(true), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Yes", F)), null, null);
        FieldInfo modes = typeof(Game).GetField("m_GameModes", F); modes.SetValue(game, Activator.CreateInstance(modes.FieldType)); Set(game, "m_ModesCount", new int[32]); var turns = Blank<TurnBased.Controllers.CombatController>(); var turn = Blank<TurnBased.Controllers.TurnController>(); Set(turn, "Unit", rider); Set(turns, "m_CurrentTurn", turn); Set(game, "TurnBasedCombatController", turns);
        foreach (var unit in new[] { rider, target }) Set(unit, "Commands", new Kingmaker.UnitLogic.Commands.UnitCommands(unit)); var attack = Blank<Kingmaker.UnitLogic.Commands.UnitAttack>(); Set(attack, "Target", new Kingmaker.Utility.TargetWrapper(target)); ((Kingmaker.UnitLogic.Commands.Base.UnitCommand[])Get(rider.Commands, "Raw"))[0] = attack;
        Func<string, bool, JObject> release = (steps, whole) =>
        {
            object host = Blank(type); var names = new Dictionary<UnitEntityData, string> { { rider, "rider" }, { target, "t1" } }; Set(host, "plan", JObject.Parse(steps)); Set(host, "planNames", names); if (whole) Set(host, "planUnits", new Dictionary<string, UnitEntityData> { { "rider", rider }, { "t1", target } });
            Set(host, "planHome", (UnityEngine.Vector3?)new UnityEngine.Vector3(1f, 0f, 2f)); Set(host, "planLaneEnd", new UnityEngine.Vector3(1f, 0f, 13f)); Set(host, "elapsedSeconds", 12.5);
            Set(host, "planTrace", Activator.CreateInstance(traced, F, null, new object[] { typeof(CavalierPlanProbe).GetMethod("Die", F), (Func<UnitEntityData, string>)(u => null), (Func<int>)(() => 77), (Func<bool>)(() => true), new UnitEntityData[0], (Func<RuleAttackWithWeapon, Kingmaker.UnitLogic.Commands.Base.UnitCommand>)(a => null) }, null));
            type.GetMethod("PlanRelease", F).Invoke(host, null); return (JObject)Get(host, "plan");
        };
        JObject left = release("{\"steps\":[{\"id\":\"a\",\"done\":{}},{\"id\":\"b\"}]}", true); var stopped = left["steps"][1]["stopped"] as JObject;
        Check(left["steps"][0]["stopped"] == null && stopped != null && (int)stopped["f"] == 77 && (double)stopped["seconds"] == 12.5 && (string)stopped["turn"][0] == "rider" && stopped["turn"][1].Type == JTokenType.String && stopped["lane"].Count() == 2 && (string)stopped["units"][0] == "id-rider" && stopped["units"].Count() == 2 &&
            stopped["commands"].Count() == 1 && (string)stopped["commands"][0][0] == "rider" && (string)stopped["commands"][0][1] == "UnitAttack" && (string)stopped["commands"][0][2] == "t1" &&
            stopped["walks"].Count() == 1 && (string)stopped["walks"][0]["command"] == "UnitAttack" && (bool)left["diceReleased"], "an unfinished step records its frame, turn, lane, units and native commands: " + left["steps"][1].ToString(Newtonsoft.Json.Formatting.None));
        left = release("{\"steps\":[{\"id\":\"a\",\"done\":{}}]}", true); Check(left["steps"][0]["stopped"] != null, "a run that ends after a step, before its finish, records it there");
        left = release("{\"steps\":[{\"id\":\"a\",\"done\":{}}],\"finish\":{}}", true); Check(left["steps"][0]["stopped"] == null && (bool)left["diceReleased"], "a finished run records none");
        left = release("{\"steps\":[{\"id\":\"b\"}]}", false); Check(left["steps"][0]["stopped"].Type == JTokenType.String && (bool)left["diceReleased"], "evidence that cannot be read never keeps the dice patch: " + left["steps"][0]["stopped"]);
    }

    // ---- when a cast counts as done: one genuine act and the command's own success, whatever the act itself already said
    static object Tracing(Func<UnitEntityData, string> name, Func<int> frame) { return Activator.CreateInstance(K("Diagnostics.CavalierPlanTrace"), F, null, new object[] { typeof(CavalierPlanProbe).GetMethod("Die", F), name, frame, (Func<bool>)(() => true), new UnitEntityData[0], (Func<RuleAttackWithWeapon, Kingmaker.UnitLogic.Commands.Base.UnitCommand>)(a => null) }, null); }
    static void Casting()
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"); var rider = Unit("id-rider"); object host = Blank(type), trace = Tracing(u => u == rider ? "rider" : null, () => 1); Set(host, "planTrace", trace);
        try
        {
            Func<string[], string, bool> done = (acts, end) =>
            {
                var command = Blank<Kingmaker.UnitLogic.Commands.UnitUseAbility>(); Set(command, "Executor", rider); Func<string, object> result = text => Enum.Parse(typeof(Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType), text);
                foreach (string act in acts) { Set(command, "Result", result(act)); ((Kingmaker.PubSubSystem.IUnitCommandActHandler)trace).HandleUnitCommandDidAct(command); }
                Set(command, "Result", result(end)); return (bool)type.GetMethod("PlanCastDone", F).Invoke(host, new object[] { command });
            };
            Check(done(new[] { "Success" }, "Success") && done(new[] { "None" }, "Success"), "a cast is done that acts with its success, and one that engages first and succeeds later, as the stock charge");
            Check(!done(new[] { "Fail" }, "Fail") && !done(new[] { "Fail" }, "Success") && !done(new[] { "None" }, "Interrupt") && !done(new string[0], "Success") && !done(new[] { "None", "None" }, "Success") && !(bool)type.GetMethod("PlanCastDone", F).Invoke(host, new object[] { null }),
                "a failed, an interrupted, a twice acting and a merely forced cast are not, nor one that was never given");
        }
        finally { ((IDisposable)trace).Dispose(); }
    }

    // ---- an early end in the middle of real orders, on the product's own attack step and settlement: nothing is settled while a command, a
    // queue, a maintained order or a waiting reaction is left
    static readonly List<Kingmaker.UnitLogic.Commands.Base.UnitCommand> dispatched = new List<Kingmaker.UnitLogic.Commands.Base.UnitCommand>(); static object services;
    public static bool Dispatch(Kingmaker.UnitLogic.Commands.UnitCommands __instance, Kingmaker.UnitLogic.Commands.Base.UnitCommand cmd) { dispatched.Add(cmd); var slots = (Kingmaker.UnitLogic.Commands.Base.UnitCommand[])Get(__instance, "Raw"); slots[0] = cmd; return false; }
    public static bool Services(ref object __result) { __result = services; return false; }
    static void Draining(Harmony12.HarmonyInstance harmony, Game game)
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"), world = K("Integration.MountedWorldService"), opportunity = K("Integration.CavalierOpportunity"); Action<MethodInfo, string> stub = (method, with) => harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod(with, F)), null, null);
        MethodInfo run = typeof(Kingmaker.UnitLogic.Commands.UnitCommands).GetMethods(F).Single(m => m.Name == "Run" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(Kingmaker.UnitLogic.Commands.Base.UnitCommand));
        stub(run, "Dispatch"); stub(typeof(UnitEntityData).GetProperty("IsInCombat", F).GetGetMethod(true), "No"); MethodInfo of = world.GetMethod("ForActor", F);
        harmony.Patch(of, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Services", F)), null, null);
        object relationship = Blank(K("Integration.GameMountedRelationshipService")), pairs = Blank(world); Set(relationship, "World", pairs); object controller = Blank(K("Integration.MountedCombatController")); services = null;
        UnitEntityData main = Unit("id-main"), owner = Unit("id-owner"), foe = Unit("id-foe"); foreach (var unit in new[] { main, owner, foe }) Set(unit, "Commands", new Kingmaker.UnitLogic.Commands.UnitCommands(unit));
        object request = Blank(K("Diagnostics.RuntimeRequest")), admission = Blank(K("Diagnostics.CavalierCombatFixtureAdmission")), host = Blank(type); Set(request, "Scenario", "cavalier-plan"); Set(admission, "request", request); Set(host, "fixtureAdmission", admission); Set(host, "plan", new JObject()); Set(host, "relationship", relationship);
        Set(host, "planUnits", new Dictionary<string, UnitEntityData> { { "main", main }, { "owner", owner }, { "t1", foe } }); Set(host, "planNames", new Dictionary<UnitEntityData, string> { { main, "main" }, { owner, "owner" }, { foe, "t1" } }); Set(host, "planSelection", new[] { main });
        object trace = Tracing(u => u == main ? "main" : u == owner ? "owner" : u == foe ? "t1" : null, () => 1); Set(host, "planTrace", trace); Func<bool> settle = () => (bool)type.GetMethod("SettlePlan", F).Invoke(host, null); Func<JToken> receipt = () => ((JObject)Get(host, "plan"))["drained"];
        var shown = typeof(Kingmaker.UI.Selection.SelectionManager).GetProperty("Instance"); object held = shown.GetValue(null, null); var manager = Blank<Kingmaker.UI.Selection.SelectionManager>(); Set(manager, "SelectedUnits", new List<UnitEntityData> { main }); shown.GetSetMethod(true).Invoke(null, new object[] { manager });
        try
        {
            dispatched.Clear(); var result = new JObject(); string ended = null; int checks = 0;
            trace.GetType().GetMethod("BeginStep", F).Invoke(trace, new object[] {
                new JObject { { "id", "draining" }, { "do", "attack" }, { "actor", "main" }, { "target", "t1" }, { "also", "owner" } }, result });
            var step = (IEnumerator)type.GetMethod("PlanAttack", F).Invoke(host, new object[] { main, foe, false, false, owner, false, false, result });
            var flat = (IEnumerator)type.GetMethod("PlanFlatten", F).Invoke(null, new object[] { step, (Action)(() => { if (dispatched.Count == 2 && ++checks > 2) throw new InvalidOperationException("custody"); }) });
            try { while (flat.MoveNext()) { } } catch (InvalidOperationException error) { ended = error.Message; } ((IDisposable)flat).Dispose();
            Check(ended == "custody" && dispatched.Count == 2 && !main.Commands.Empty && !owner.Commands.Empty && !settle() && receipt() == null, "custody lost while two attacks are under way (" + dispatched.Count + " given, ended by: " + ended + "): both commands are still there and nothing is settled");
            ((Kingmaker.UnitLogic.Commands.Base.UnitCommand[])Get(main.Commands, "Raw"))[0] = null; bool one = settle(); ((Kingmaker.UnitLogic.Commands.Base.UnitCommand[])Get(owner.Commands, "Raw"))[0] = null; owner.Commands.Queue.AddLast(dispatched[1]);
            Check(!one && owner.Commands.Empty && !settle() && receipt() == null, "nor while one of them goes on, or only waits in the native queue");
            owner.Commands.Queue.Clear(); services = Blank(K("Integration.MountedPairServices")); Set(services, "Combat", controller); object intent = Blank(controller.GetType().GetField("stockIntent", F).FieldType); Set(controller, "stockIntent", intent); Set(intent, "Target", foe); bool maintained = settle(); Set(intent, "Target", null);
            Check(!maintained && receipt() == null, "nor while a pair's maintained order is left");
            opportunity.GetMethod("Offer", F).Invoke(null, new object[] { null, main, foe, null, null }); bool waits = settle(); opportunity.GetMethod("Clear", F).Invoke(null, null);
            Check(!waits && receipt() == null, "nor while a reaction still waits for its moment"); returned = new[] { main };
            Check(settle() && receipt().ToString(Newtonsoft.Json.Formatting.None) == "[0,0,0,0]", "with all of it gone the early end settles, and records the four empty counts");

            // The same quiet, waited for by frames: no game time passes inside a turn.
            int at = 100; ((IDisposable)trace).Dispose(); trace = Tracing(u => null, () => at); Set(host, "planTrace", trace); TimeSpan clock = game.Player.GameTime; main.Commands.Queue.AddLast(dispatched[0]);
            var idle = (IEnumerator)type.GetMethod("PlanAwait", F).Invoke(host, new object[] { game, JObject.Parse("{\"for\":\"idle\",\"count\":30}"), main, new JObject() }); while (at < 140 && idle.MoveNext()) at++; bool busy = at == 140; main.Commands.Queue.Clear(); while (at < 400 && idle.MoveNext()) at++;
            Check(busy && at >= 169 && at <= 171 && game.Player.GameTime == clock, "the idle wait ends thirty quiet frames after the last order, with the game clock standing still");
        }
        finally { ((IDisposable)trace).Dispose(); shown.GetSetMethod(true).Invoke(null, new object[] { held }); harmony.Unpatch(run, Harmony12.HarmonyPatchType.All, "kmc.test.cavalier.plan"); }
    }

    // ---- a run that has to stop: a native message box, or a plan whose admission no longer stands although both of the launcher's locks are
    // still held. Real here: the box and its reading, the two lock files, the transaction's own files and the whole admission (AssertLive), the
    // mode setting with its callback, the sequence runner, every finally block (of the compiled iterators) and the finish of the isolated run
    // with its eight seconds. Stubbed by name: the pause, combat over, the mounted pair and its dismount click, the native selection, the result.
    static bool pausedNow, mounted; static int modeCalls, selections, clicks; static readonly List<bool> pauseWrites = new List<bool>(); static string ended; static UnitEntityData ridden; static object available;
    public static bool Paused(ref bool __result) { __result = pausedNow; return false; }
    public static bool SetPaused(bool value) { pausedNow = value; pauseWrites.Add(value); return false; }
    public static bool Ended(object __instance, string status, IReadOnlyList<string> errors) { Set(__instance, "completed", true); ended = status + ": " + string.Join(" | ", errors.ToArray()); return false; }
    // Two calls of the finish read the engine's frame counter and cannot be compiled outside it. None of these runs has the Challenge's own pair or
    // the armor observation: the one answers true, the other does nothing.
    public static bool NoPair(object host) { return true; }
    public static void NoArmor(object host) { }
    public static IEnumerable<Harmony12.CodeInstruction> WithoutPair(IEnumerable<Harmony12.CodeInstruction> code)
    {
        foreach (var i in code) { var called = i.operand as MethodInfo; if (called != null && (called.Name == "SettleMountedChallenge" || called.Name == "CloseArmorProbe")) i.operand = typeof(CavalierPlanProbe).GetMethod(called.Name == "CloseArmorProbe" ? "NoArmor" : "NoPair", F); yield return i; }
    }
    static string savedAt; public static bool SavedAt(ref string __result) { __result = savedAt; return false; }
    public static bool Owners(ref JArray __result) { __result = new JArray(); return false; }
    // Two faults in a row: the services behind the composition root, of which one fails as long as it is told to, and the host's own update.
    static bool faulting, targetStays;
    sealed class QuietLog : System.Runtime.Remoting.Proxies.RealProxy
    {
        public QuietLog(Type type) : base(type) { }
        public override System.Runtime.Remoting.Messaging.IMessage Invoke(System.Runtime.Remoting.Messaging.IMessage message) { return new System.Runtime.Remoting.Messaging.ReturnMessage(null, null, 0, null, (System.Runtime.Remoting.Messaging.IMethodCallMessage)message); }
    }
    public static bool Faults() { if (faulting) throw new InvalidOperationException("the second fault"); return false; }
    public static bool TargetGoes(ref bool __result) { __result = !targetStays; return false; }
    public static bool HostTurn(object __instance) { if (ended == null) K("Diagnostics.RuntimeAutomationHost").GetMethod("FinishCavalierIsolatedCold", F).Invoke(__instance, null); return false; }
    public static bool Ridden(ref UnitEntityData __result) { __result = mounted ? ridden : null; return false; }
    public static bool Available(ref object __result) { __result = available; return false; }
    public static bool Click(object controls, UnitEntityData caster, object ability, UnitEntityData target) { clicks++; mounted = false; return true; }
    public static IEnumerable<Harmony12.CodeInstruction> ClickHere(IEnumerable<Harmony12.CodeInstruction> code)
    {
        foreach (var i in code) { var called = i.operand as MethodInfo; if (called != null && called.Name == "Click") i.operand = typeof(CavalierPlanProbe).GetMethod("Click", F); yield return i; }
    }

    // A compiled iterator of the product, stopped inside the block whose finally ran() recognizes: the same Dispose the fixture calls. lend()
    // gives its local variables, anew for every try.
    static IEnumerator Stopped(Type type, object host, string method, Func<Dictionary<string, object>> lend, Func<bool> ran)
    {
        Type made = type.GetNestedTypes(F).Single(t => t.Name.StartsWith("<" + method + ">d__"));
        Func<int, IEnumerator> fill = state =>
        {
            object machine = Blank(made); var scopes = new List<object> { machine }; var locals = lend();
            foreach (FieldInfo field in made.GetFields(F).Where(f => f.FieldType.Name.Contains("DisplayClass"))) { object scope = Blank(field.FieldType); field.SetValue(machine, scope); scopes.Add(scope); }
            foreach (object scope in scopes) foreach (FieldInfo field in scope.GetType().GetFields(F))
            {
                object outer = scopes.Skip(1).FirstOrDefault(s => s.GetType() == field.FieldType), value; string name = field.Name.Contains(">5__") ? field.Name.Substring(1, field.Name.IndexOf('>') - 1) : field.Name;
                if (outer != null) field.SetValue(scope, outer); else if (field.Name == "<>4__this") field.SetValue(scope, host); else if (locals.TryGetValue(name, out value)) field.SetValue(scope, value);
            }
            made.GetField("<>1__state", F).SetValue(machine, state); return (IEnumerator)machine;
        };
        for (int state = 1; state < 60; state++) { try { ((IDisposable)fill(state)).Dispose(); } catch (Exception) { } if (ran()) return fill(state); }
        throw new InvalidOperationException("no state of " + method + " runs the expected finally");
    }

    // The loaded world the admission reads, and its authority: the one load of this run's one copied save.
    static void Admit(object host, Game game, UnitEntityData rider, string root)
    {
        object admission = Get(host, "fixtureAdmission"), authority = Blank(K("Diagnostics.PersistenceSaveAuthorization")), isolation = Blank(K("Diagnostics.IsolatedCampaignColdIsolation"));
        Set(authority, "Root", root); Set(authority, "sync", new object()); Set(authority, "admittedNativeLoadRequests", 1); Set(isolation, "authority", authority); Set(isolation, "runtimeLease", new System.IO.MemoryStream()); Set(isolation, "Ready", true);
        K("Integration.NativePersistenceIsolation").GetField("authority", F).SetValue(null, authority); Set(admission, "isolation", isolation); Set(admission, "saves", Blank(K("Diagnostics.RuntimeSaveAuthorization"))); Set(admission, "graph", Blank(K("Integration.CavalierClassGraph")));
        UnitEntityData pet = Unit("id-pet"), main = Unit("id-main"); var horse = Blank<BlueprintUnit>(); horse.AssetGuid = (string)K("Integration.HorseCompanionBlueprintService").GetField("UnitGuid", F).GetValue(null); Set(pet.Descriptor, "Blueprint", horse);
        foreach (var unit in new[] { rider, pet }) Set(unit, "m_IsInGame", true); Set(rider.Descriptor, "m_Pet", (UnitReference)pet); pet.Descriptor.Master = rider;
        var progression = Blank<UnitProgressionData>(); var level = Blank<ClassData>(); level.Level = 1; Set(progression, "Classes", new List<ClassData> { level }); var features = Blank<FeatureCollection>(); Set(features, "m_Facts", new List<Kingmaker.Blueprints.Facts.Fact> { Blank<Feature>() }); Set(progression, "Features", features); Set(rider.Descriptor, "Progression", progression);
        savedAt = root; Set(game, "SaveManager", Blank<Kingmaker.EntitySystem.Persistence.SaveManager>()); game.Player.GameId = "game"; Set(game.Player, "m_MainCharacter", (UnitReference)main); Set(game.Player, "PartyCharacters", new List<UnitReference> { rider });
        var area = Blank<Kingmaker.Blueprints.Area.BlueprintArea>(); area.AssetGuid = "area"; typeof(UnityEngine.Object).GetField("m_CachedPtr", F).SetValue(area, new IntPtr(1)); object loader = Blank(typeof(Game).GetField("m_SceneLoader", F).FieldType); Set(loader, "CurrentlyLoadedArea", area); Set(game, "m_SceneLoader", loader); Set(admission, "Rider", rider); Set(admission, "Horse", pet);
    }

    // The plan's one save, as the game runs it frame by frame: queued in the loading process, then its routine with the worker that writes, and
    // afterwards the routine alone or the worker alone. persistence is the product's own service with its own record of the operation.
    static bool loadingNow, leasedNow, writtenNow, declines; static int writesAsked, targetsGone; static readonly List<string> acts = new List<string>(); static Kingmaker.EntitySystem.Persistence.LoadingProcess loader; static object saving;
    // The native answer, and what the product makes of it while its own wait holds the save back.
    public static bool SaveLoads(ref bool __result) { var args = new object[] { loader, loadingNow }; K("Integration.MountedPatchController").GetNestedType("PatchMethods", F).GetMethod("DeferredSaveLoadingPostfix", F).Invoke(null, args); __result = (bool)args[1]; return false; }
    public static bool SaveHeld(ref bool __result) { __result = (bool)K("Integration.NativeDeferredSave").GetMethod("Waiting", F).Invoke(null, new object[] { loader }); return false; }
    public static bool RootCleans() { rootCleans++; return false; }
    sealed class Silent : System.Runtime.Remoting.Proxies.RealProxy
    {
        public Silent(Type type) : base(type) { }
        public override System.Runtime.Remoting.Messaging.IMessage Invoke(System.Runtime.Remoting.Messaging.IMessage message) { var call = (System.Runtime.Remoting.Messaging.IMethodCallMessage)message; return new System.Runtime.Remoting.Messaging.ReturnMessage(null, null, 0, call.LogicalCallContext, call); }
    }
    // The save that the product itself holds back: its own wrapper, admitted and waiting, with nothing written and the game saying that it does not
    // load. Once it may go on, its routine starts a worker, waits for it and ends.
    static System.Collections.Generic.IEnumerator<object> heldSave; static object heldBy; static int rootCleans;
    static System.Collections.Generic.IEnumerator<object> Writing(object scope, System.Threading.Tasks.Task worker)
    {
        Set(scope, "Began", true); Set(scope, "Worker", worker); Set(saving, "activeSave", scope); leasedNow = true; yield return null; while (!worker.IsCompleted) yield return null;
        Set(saving, "activeSave", null); Set(saving, "admittedSave", null); leasedNow = false; writtenNow = true;
    }
    static void HoldBack(System.Threading.Tasks.TaskCompletionSource<bool> worker)
    {
        Type service = saving.GetType(), queued = typeof(Kingmaker.EntitySystem.Persistence.LoadingProcess).GetNestedType("QueuedProcess", F); object scope = Activator.CreateInstance(service.GetNestedType("SaveScope", F), true);
        heldBy = Activator.CreateInstance(service.GetNestedType("SaveWaitFault", F), F, null, new object[] { saving, null }, null);
        heldSave = (System.Collections.Generic.IEnumerator<object>)service.GetMethod("DeferNativeSave", F).Invoke(saving, new object[] { Writing(scope, worker.Task), heldBy, scope });
        object record = Blank(queued); Set(record, "Process", heldSave); Set(loader, "m_CurrentProcess", record); loadingNow = true; heldSave.GetType().GetMethod("Activate", F).Invoke(heldSave, new object[] { (Action)(() => { }) });
    }
    static void LetGo() { Set(heldBy, "Active", false); }
    // The native loading process after the mod's update.
    static void LoaderTicks() { if (heldSave != null && !heldSave.MoveNext()) { heldSave = null; Set(loader, "m_CurrentProcess", null); loadingNow = false; } }
    public static bool SaveLeased(ref bool __result) { __result = leasedNow; return false; }
    public static bool SaveUnwritten(ref bool __result) { __result = writesAsked == 0; return false; }
    public static bool SaveOrdinary(ref Kingmaker.GameModes.GameModeType __result) { __result = Kingmaker.GameModes.GameModeType.Default; return false; }
    public static bool SaveTargetGone(ref bool __result) { targetsGone++; __result = true; return false; }
    public static bool SaveNoMarks(ref int __result) { __result = 0; return false; }
    public static bool SaveSeen(ref JObject __result) { __result = new JObject(); return false; }
    public static bool SaveNobody(ref UnitEntityData[] __result) { __result = new UnitEntityData[0]; return false; }
    public static Kingmaker.EntitySystem.Persistence.LoadingProcess Loader() { return loader; }
    public static JObject StateHere(object host, Game game, object graph, UnitEntityData[] all, bool whole) { if (!whole) throw new InvalidOperationException("Partial checkpoint"); acts.Add("state"); return new JObject(); }
    public static void WriteHere(object host, Game game, JObject observed) { if (declines) throw new InvalidOperationException("Checkpoint state changed"); writesAsked++; acts.Add("write"); loadingNow = true; Set(Get(Get(host, "coldIsolation"), "authority"), "admittedNativeWriteRequests", 1); }
    public static bool PollHere(object host, Game game, object graph) { acts.Add("poll"); if (!writtenNow) return false; Set(Get(host, "fixtureAdmission"), "committedCharge", new string('e', 64)); return true; }
    public static IEnumerable<Harmony12.CodeInstruction> SaveHere(IEnumerable<Harmony12.CodeInstruction> code)
    {
        foreach (var i in code)
        {
            var called = i.operand as MethodInfo; string to = called == null ? null : called.Name == "OwnLook" ? "StateHere" : called.Name == "WriteCavalierCheckpoint" ? "WriteHere" : called.Name == "PollChallengeCheckpoint" ? "PollHere" : called.Name == "get_Instance" && called.ReturnType == typeof(Kingmaker.EntitySystem.Persistence.LoadingProcess) ? "Loader" : null;
            if (to != null) { i.opcode = System.Reflection.Emit.OpCodes.Call; i.operand = typeof(CavalierPlanProbe).GetMethod(to, F); } yield return i;
        }
    }
    // The fixture's own update reads the engine's frame counter in other stages and cannot be compiled outside it. This is its stage of a running
    // plan: its limit, the play it lets go on, and the sequence, which an exception leaves as it is.
    public static void StageHere(object host, Game game, object graph)
    {
        Type type = host.GetType(); if ((double)Get(host, "elapsedSeconds") - (double)Get(host, "fixtureStepStarted") > 40) throw new InvalidOperationException("Timed out at Challenge fixture stage 13.");
        if (!(bool)Get(host, "fixtureSettled") && !(bool)Get(host, "tacticianHoldPause")) type.GetMethod("ResumePlay", F).Invoke(host, null);
        if (((IEnumerator)Get(host, "challengeRulesSequence")).MoveNext()) return;
        ((IDisposable)Get(host, "challengeRulesSequence")).Dispose(); Set(host, "challengeRulesSequence", null); type.GetMethod("FinishCavalierIsolatedCold", F).Invoke(host, null);
    }
    public static IEnumerable<Harmony12.CodeInstruction> FixtureHere(IEnumerable<Harmony12.CodeInstruction> code)
    {
        foreach (var i in code) { var called = i.operand as MethodInfo; if (called != null && called.Name == "UpdateChallengeFixture") i.operand = typeof(CavalierPlanProbe).GetMethod("StageHere", F); yield return i; }
    }
    static IEnumerator SavingPlan(Type type, object host, Game game)
    {
        try { yield return type.GetMethod("PlanSave", F).Invoke(host, new object[] { game, null, new JObject() }); } finally { type.GetMethod("PlanRelease", F).Invoke(host, null); }
    }
    // held back: the mod's own wait for running actions. queued: no routine yet. writing: the routine and its worker. left: the loading process was emptied and the worker goes on. routine: only the
    // routine has not ended. lease: only the write's lease is open.
    static void SaveIs(string phase, System.Threading.Tasks.TaskCompletionSource<bool> worker)
    {
        if (phase == "held back") { HoldBack(worker); return; }
        loadingNow = phase == "queued" || phase == "writing"; leasedNow = phase != "queued" && phase != "over"; writtenNow = phase == "over"; if (phase == "routine" || phase == "lease" || phase == "over") worker.TrySetResult(true);
        Type scopes = saving.GetType().GetNestedType("SaveScope", F); object scope = null; if (phase == "writing" || phase == "left" || phase == "routine") { scope = Blank(scopes); Set(scope, "Worker", worker.Task); }
        Set(saving, "activeSave", scope); Set(saving, "drainingSave", phase == "left" ? scope : null);
    }

    // The plan's own pause step, inside the release that every end of a plan runs.
    static IEnumerator PausedPlan(Type type, object host, Game game, JObject result)
    {
        try { yield return type.GetMethod("PlanPause", F).Invoke(host, new object[] { game, 20, result }); } finally { type.GetMethod("PlanRelease", F).Invoke(host, null); }
    }

    static void Interrupted(Harmony12.HarmonyInstance harmony, Game game)
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"), probe = K("Diagnostics.NativeModeTransitionProbe"), endProbe = K("Diagnostics.Phase3dHorseScenarioTranche").GetNestedTypes(F).Single(t => t.Name == "NativeAutomaticEndProbe");
        foreach (string real in new[] { "PlanHeld", "PlanLive", "CavalierDialogShown" }) harmony.Unpatch(type.GetMethod(real, F), Harmony12.HarmonyPatchType.All, "kmc.test.cavalier.plan");
        harmony.Unpatch(K("Diagnostics.CavalierCombatFixtureAdmission").GetMethod("AssertLive", F), Harmony12.HarmonyPatchType.All, "kmc.test.cavalier.plan");
        Action<MethodBase, string> stub = (method, with) => { if (method == null) throw new MissingMethodException(with); harmony.Unpatch(method, Harmony12.HarmonyPatchType.All, "kmc.test.cavalier.plan"); harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod(with, F)), null, null); };
        var paused = typeof(Game).GetProperty("IsPaused", F); stub(paused.GetGetMethod(), "Paused"); stub(paused.GetSetMethod(), "SetPaused"); foreach (string idle in new[] { "PlanPeace", "PlanIdle" }) stub(type.GetMethod(idle, F), "Yes"); foreach (string working in new[] { "IsLoadingProcessActive", "SaveWaits", "SaveCommitting" }) stub(type.GetMethod(working, F), "No");
        foreach (string finishes in new[] { "WaitForChallengeTargetCleanup", "FinishCavalierIsolatedCold" }) harmony.Patch(type.GetMethod(finishes, F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("WithoutPair", F))); stub(type.GetMethod("Complete", F), "Ended"); stub(type.GetMethod("CaptureControlOwners", F), "Owners"); stub(type.GetMethod("PlanMountedRider", F), "Ridden"); stub(type.GetMethod("ReleaseCavalierAreaItem", F), "Skip");
        stub(K("Integration.NativeMountedControlService").GetMethods(F).Single(m => m.Name == "Evaluate" && m.GetParameters().Length == 2), "Available"); available = Activator.CreateInstance(K("Domain.NativeMountedControlAvailability"), new object[] { true, true, "" }); harmony.Patch(type.GetMethod("SettlePlan", F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("ClickHere", F)));
        foreach (MethodInfo lambda in type.GetNestedTypes(F).Where(t => t.Name.Contains("DisplayClass")).SelectMany(t => t.GetMethods(F | BindingFlags.DeclaredOnly)).Where(m => m.Name.StartsWith("<ChallengeTargetTypes>b__") && m.ReturnType == typeof(void) && m.GetParameters().Length == 0))
            harmony.Patch(lambda, null, null, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("SelectHere", F)));
        stub(K("Diagnostics.PersistenceSaveAuthorization").GetMethod("MatchesLoadedIsolatedCampaignColdPlan", F), "Yes"); stub(K("Diagnostics.RuntimeSaveAuthorization").GetMethod("IsExactPersistenceScope", F), "Yes"); stub(typeof(Kingmaker.EntitySystem.Persistence.SaveManager).GetProperty("SavePath", F).GetGetMethod(true), "SavedAt");
        Set(game, "m_ModesCount", new int[64]);
        var box = Blank<Kingmaker.UI.DialogMessageBox>(); object shownBox = Kingmaker.UI.DialogMessageBox.Instance; typeof(UnityEngine.Object).GetField("m_CachedPtr", F).SetValue(box, new IntPtr(1)); Kingmaker.UI.DialogMessageBox.Instance = box; Action<bool> open = value => Set(box, "IsShown", value);
        var shown = typeof(Kingmaker.UI.Selection.SelectionManager).GetProperty("Instance"); object window = shown.GetValue(null, null); var manager = Blank<Kingmaker.UI.Selection.SelectionManager>(); shown.GetSetMethod(true).Invoke(null, new object[] { manager });
        UnitEntityData rider = Unit("id-rider"), other = Unit("id-other"); ridden = rider; Action alone = () => Set(manager, "SelectedUnits", new List<UnitEntityData> { rider }); returned = new[] { rider, other };
        string lab = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kmc-plan-" + Guid.NewGuid().ToString("N")), run = "cav04-plan-mighty-l11-01", token = new string('a', 32); var locks = new List<System.IDisposable>();
        try
        {
            // The launcher's files, its transaction lock and its launch phase, as Invoke-KingmakerRuntimeScenario.ps1 leaves them while it waits.
            string evidence = System.IO.Path.Combine(lab, "runtime-evidence", run), state = System.IO.Path.Combine(lab, "runtime-state"), staging = System.IO.Path.Combine(lab, "runtime-staging", "persistence-" + run), root = System.IO.Path.Combine(staging, "Saved Games");
            foreach (string folder in new[] { evidence, System.IO.Path.Combine(state, "run-transactions"), root }) System.IO.Directory.CreateDirectory(folder);
            locks.Add(new System.IO.FileStream(System.IO.Path.Combine(state, "active-transaction.lock"), System.IO.FileMode.Create, System.IO.FileAccess.ReadWrite, System.IO.FileShare.None));
            locks.Add(new System.IO.FileStream(System.IO.Path.Combine(state, "cavalier-publication-live.lock"), System.IO.FileMode.Create, System.IO.FileAccess.ReadWrite, System.IO.FileShare.ReadWrite));
            Action<string, JObject> write = (path, value) => System.IO.File.WriteAllText(path, value.ToString()); const string scenario = "cavalier-plan", source = "eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba", producer = "cav02-foundation-horse-01";
            write(System.IO.Path.Combine(state, "run-transactions", run + ".json"), new JObject { { "runId", run }, { "token", token }, { "phase", "prepared" }, { "mode", "no-save-v1" }, { "startupSmokeScenario", scenario } });
            write(System.IO.Path.Combine(evidence, "orchestration.json"), new JObject { { "runId", run }, { "scenario", scenario }, { "stage", "waiting-for-game-result" }, { "kingmakerProcessId", System.Diagnostics.Process.GetCurrentProcess().Id } });
            write(System.IO.Path.Combine(evidence, "runtime-request.json"), new JObject { { "runId", run }, { "transactionToken", token }, { "commit", "c" }, { "dllSha256", "d" }, { "scenario", scenario } });
            Action<string> owner = held => write(System.IO.Path.Combine(staging, "owner.json"), new JObject { { "runId", run }, { "transactionToken", held }, { "scenario", scenario }, { "saveRoot", root }, { "producerRunId", producer }, { "sourceSha256", source }, { "dllSha256", "d" }, { "declaredOperations", new JArray("native-menu-load") } });
            owner(token);

            Func<string, object> start = scene =>
            {
                object host = Blank(type), request = Blank(K("Diagnostics.RuntimeRequest")), admission = Blank(K("Diagnostics.CavalierCombatFixtureAdmission")), cold = Blank(K("Diagnostics.CavalierColdSource")), manual = Blank(K("Diagnostics.RuntimeSaveDescriptor"));
                Set(manual, "Sha256", source); Set(manual, "GameId", "game"); Set(manual, "Area", "area"); Set(manual, "FileName", "Manual_1.zks"); Set(cold, "Manual", manual); Set(cold, "ProducerRunId", producer); Set(cold, "MainId", "id-main"); Set(cold, "OwnerId", "id-rider"); Set(cold, "PetId", "id-pet"); Set(cold, "ChargeTargetId", "id-foe");
                Set(request, "CavalierCold", cold); Set(request, "RunId", run); Set(request, "Scenario", scene); Set(request, "EvidenceRoot", evidence); Set(request, "TransactionToken", token); Set(request, "Commit", "c"); Set(request, "DllSha256", "d"); Set(host, "request", request); if (scene != "cavalier-party-cold") { Set(admission, "request", request); Set(host, "fixtureAdmission", admission); }
                foreach (string record in new[] { "plan", "fixtureEvidence", "coldEvidence", "strike", "tactician", "party", "challengeTypes" }) Set(host, record, new JObject()); Set(host, "coldFailures", new List<string>()); Set(host, "rangerHands", -1); Set(host, "nativeControls", Blank(K("Integration.NativeMountedControlService")));
                FieldInfo queue = type.GetField("heldReturns", F); if (queue != null) queue.SetValue(host, Activator.CreateInstance(queue.FieldType));
                modeCalls = selections = clicks = 0; mounted = pausedNow = false; pauseWrites.Clear(); ended = null; open(false); alone(); return host;
            };
            Func<Kingmaker.UI.SettingsUI.SettingsEntityBool> mode = () =>
            {
                Func<Kingmaker.UI.SettingsUI.SettingsEntityBool> fresh = () => { var made = Blank<Kingmaker.UI.SettingsUI.SettingsEntityBool>(); typeof(UnityEngine.Object).GetField("m_CachedPtr", F).SetValue(made, new IntPtr(1)); return made; };
                var setting = fresh(); setting.OnOptionUpdatedCallback = () => modeCalls++; blueprintRoot.SettingsRoot.Settings.EnableTurnBasedMode = setting; blueprintRoot.SettingsRoot.Settings.AutoEndTurn = fresh();
                return setting;
            };
            Func<object> turns = () => { object made = Activator.CreateInstance(probe, F, null, new object[] { true }, null); probe.GetMethod("DispatchTemporaryValueIfRequired", F).Invoke(made, null); modeCalls = 0; return made; };
            Func<object> ends = () => Activator.CreateInstance(endProbe, F, null, new object[] { false }, null);
            Func<object, double, bool> finish = (host, at) => { Set(host, "elapsedSeconds", at); type.GetMethod("FinishCavalierIsolatedCold", F).Invoke(host, null); return (bool)Get(host, "coldFinished"); };

            // The plan: a held pause, a mounted pair and a selection that an order changed.
            foreach (string end in new[] { "as planned", "a native message box", "a transaction token that changed" }) foreach (bool clears in new[] { true, false })
            {
                if (end == "as planned" && !clears) continue;
                object host = start(scenario); Admit(host, game, rider, root); Set(host, "plan", JObject.Parse("{\"steps\":[{\"id\":\"a\",\"done\":{}}],\"finish\":{}}")); Set(host, "planUnits", new Dictionary<string, UnitEntityData>()); Set(host, "planSelection", new[] { rider, other });
                var setting = mode(); Set(host, "planMode", turns()); Set(host, "planAutoEnd", ends()); int frame = 1;
                object trace = Activator.CreateInstance(K("Diagnostics.CavalierPlanTrace"), F, null, new object[] { typeof(CavalierPlanProbe).GetMethod("Die", F), (Func<UnitEntityData, string>)(u => null), (Func<int>)(() => frame++), (Func<bool>)(() => true), new UnitEntityData[0], (Func<RuleAttackWithWeapon, Kingmaker.UnitLogic.Commands.Base.UnitCommand>)(a => null) }, null); Set(host, "planTrace", trace); mounted = true; var result = new JObject();
                var flat = (IEnumerator)type.GetMethod("PlanFlatten", F).Invoke(null, new object[] { PausedPlan(type, host, game, result), Delegate.CreateDelegate(typeof(Action), host, type.GetMethod("PlanLive", F)) }); Set(host, "challengeRulesSequence", flat);
                for (int i = 0; i < 3; i++) flat.MoveNext(); bool inside = pausedNow && (bool)Get(host, "tacticianHoldPause"); var plan = (JObject)Get(host, "plan"); pauseWrites.Clear();
                if (end == "as planned")
                {
                    Set(host, "coldPasses", Get(host, "ColdExpectedAssertions")); while (flat.MoveNext()) { } bool first = finish(host, 1), second = finish(host, 2);
                    Check(inside && result["paused"] != null && (bool)result["paused"][2] && !pausedNow && !first && second && clicks == 1 && selections == 1 && modeCalls == 1 && !setting.CurrentValue && manager.SelectedUnits.SequenceEqual(returned) && ((List<string>)Get(host, "coldFailures")).Count == 0 && plan["custodyLost"] == null && ended.StartsWith("PASS"), "a plan that ends as planned settles on its whole admission with play, mode, one dismount and the selection returned, and passes: " + ended);
                    continue;
                }
                bool asks = end == "a native message box"; if (asks) open(true); else owner(new string('b', 32));
                string lost = null; if (!asks) try { flat.MoveNext(); } catch (Exception error) { lost = error.Message; }
                bool[] early = new[] { finish(host, 1), finish(host, 5) }; bool still = pausedNow && setting.CurrentValue && mounted && manager.SelectedUnits.SequenceEqual(new[] { rider }) && pauseWrites.Count + modeCalls + clicks + selections == 0;
                Check(inside && result["paused"] == null && !(bool)Get(host, "tacticianHoldPause") && !early[0] && !early[1] && still && (asks || lost == "Process or transaction mismatch" && (bool)type.GetMethod("PlanHeld", F).Invoke(host, null)) && (bool)plan["modeHeld"] && (bool)plan["stopHeld"] && (bool)plan["diceReleased"] && (asks ? plan["custodyLost"] == null : (string)plan["custodyLost"] == lost),
                    end + (asks ? "" : ", both locks held") + ": five seconds of cleanup lift no pause, return no mode, dismount nobody and select nobody; the observers are gone");
                if (clears)
                {
                    open(false); owner(token); bool one = finish(host, 6), two = finish(host, 7);
                    Check(!one && two && !pausedNow && !setting.CurrentValue && modeCalls == 1 && clicks == 1 && !mounted && selections == 1 && manager.SelectedUnits.SequenceEqual(returned), "with the way clear again within the eight seconds, play, mode, the one dismount and the selection are returned after " + end);
                }
                else
                {
                    bool done = finish(host, 10); var row = (JObject)((JObject)Get(host, "fixtureEvidence"))["cleanup"];
                    Check(done && pausedNow && setting.CurrentValue && mounted && pauseWrites.Count + modeCalls + clicks + selections == 0 && !(bool)row["pauseRestored"] && ended.StartsWith("FAIL") && ended.Contains("did not return its original relationship and selection"), "after eight seconds it is called not returned and fails, still untouched, after " + end);
                    open(false); owner(token);
                }
            }

            // An update fails, the root cleans up, and the next one fails as well while the plan's fixture is still being settled: the real root, the
            // host's real failure dispatcher and the plan's real finish. Only the finish may end the run, with the fixture back or named as not returned.
            Type roots = K("CompositionRoot"), targets2 = K("Diagnostics.DiagnosticCombatTargetService"), saves2 = K("Integration.MountedPersistenceService"), pairs2 = K("Integration.MountedWorldService");
            stub(K("Domain.ServiceLifecycleSequence").GetMethod("FailureCleanup", F), "Skip"); stub(saves2.GetMethod("Update", F), "Faults"); stub(K("Integration.MountedRemovalPreparation").GetMethod("Update", F), "Skip"); stub(pairs2.GetProperty("AnyContinuousDriveCleanupPending", F).GetGetMethod(true), "No"); stub(pairs2.GetMethod("Visit", F), "Skip");
            stub(type.GetMethod("Update", F, null, new[] { typeof(float) }, null), "HostTurn"); foreach (string seen in new[] { "ObserveStartupPreHostStart", "ObserveStartupPreHostEnd" }) stub(type.GetMethod(seen, F), "Skip"); stub(targets2.GetMethod("DestroyAndVerify", F), "TargetGoes"); stub(targets2.GetMethod("Dispose", F), "Skip");
            foreach (string way in new[] { "a message box that is closed", "a message box that stays", "a hostile that still leaves combat" })
            {
                bool box2 = way.StartsWith("a message box"), stays = way.EndsWith("stays"); object host = start(scenario); Admit(host, game, rider, root); Set(host, "plan", JObject.Parse("{\"steps\":[{\"id\":\"a\"}]}")); Set(host, "planUnits", new Dictionary<string, UnitEntityData>()); Set(host, "planSelection", new[] { rider, other });
                var setting = mode(); Set(host, "planMode", turns()); Set(host, "planAutoEnd", ends()); object trace = Activator.CreateInstance(K("Diagnostics.CavalierPlanTrace"), F, null, new object[] { typeof(CavalierPlanProbe).GetMethod("Die", F), (Func<UnitEntityData, string>)(u => null), (Func<int>)(() => 1), (Func<bool>)(() => true), new UnitEntityData[0], (Func<RuleAttackWithWeapon, Kingmaker.UnitLogic.Commands.Base.UnitCommand>)(a => null) }, null); Set(host, "planTrace", trace);
                Set(host, "tactician", new JObject()); type.GetMethod("PartyPeace", F).Invoke(host, new object[] { true }); Set(host, "fixtureTargets", Blank(targets2)); Set(host, "persistence", Blank(saves2)); mounted = true; targetStays = !box2; faulting = false;
                object made = Blank(roots); foreach (var field in new Dictionary<string, object> { { "runtimeAutomation", host }, { "persistence", Get(host, "persistence") }, { "world", Blank(pairs2) }, { "removal", Blank(K("Integration.MountedRemovalPreparation")) }, { "logger", new QuietLog(K("Logging.IModLogger")).GetTransparentProxy() } }) Set(made, field.Key, field.Value);
                Action<double, bool> frame = (at, fault) => { faulting = fault; Set(host, "elapsedSeconds", at); roots.GetMethod("UpdateCore", F).Invoke(made, new object[] { 0.05f }); };
                Set(host, "elapsedSeconds", 1.0); roots.GetMethod("HandleUpdateFailure", F).Invoke(made, new object[] { new InvalidOperationException("the first fault") }); bool cleaned = Get(Get(host, "GuardedCleanup"), "State").ToString() == "Succeeded" && ended == null;
                if (box2) open(true); frame(1.05, true); bool waits = ended == null; for (double at = 1.1; at < 8.9; at += 0.5) { frame(at, at < 4); waits &= ended == null; }
                bool untouched = modeCalls + clicks + selections == 0 && setting.CurrentValue && mounted; if (!box2) untouched = ended == null; if (!stays) { open(false); targetStays = false; }
                string settled = null; foreach (double at in stays ? new[] { 9.1 } : new[] { 8.95, 8.97, 8.99 }) { frame(at, true); settled = settled ?? ended; } string result = ended; frame(9.5, true); frame(20, true); var row = (JObject)((JObject)Get(host, "fixtureEvidence"))["cleanup"]; bool back = !setting.CurrentValue && modeCalls == 1 && clicks == 1 && !mounted && selections == 1 && manager.SelectedUnits.SequenceEqual(returned);
                Check(cleaned && waits && untouched && result != null && ReferenceEquals(result, ended) && result.StartsWith("FAIL") && result.Contains("the first fault") && result.Contains("the second fault") && row != null && !(bool)Get(host, "partyPeaceHeld") && (stays ? !back && setting.CurrentValue && result.Contains("did not settle within eight seconds") : back && !result.Contains("did not")),
                    "two faults in a row, " + way + ": the second does not end the plan before its fixture is settled; one result, " + (stays ? "after eight seconds, with the fixture named" : "with mode, dismount, selection and the party's peace returned") + ": " + result);
                open(false); ((IDisposable)trace).Dispose();
            }

            // The older scenarios, each with its own finally block, under a message box.
            foreach (string route in new[] { "a turn-based strike", "the Tactician's turn-based combat", "the party's turn-based reload", "the flask's selection" }) foreach (bool clears in new[] { true, false })
            {
                bool strike = route == "a turn-based strike", flask = route == "the flask's selection", party = route == "the party's turn-based reload";
                object host = start(strike ? "cavalier-strike-rider" : flask ? "cavalier-challenge-types" : party ? "cavalier-party-cold" : "cavalier-tactician-combat"); var setting = mode(); Func<bool> back; Func<JToken> record; string name;
                if (strike)
                {
                    Set(Get(host, "fixtureAdmission"), "Rider", rider); Set(Get(host, "fixtureAdmission"), "Horse", other); Set(host, "strikeMode", turns()); Set(host, "strikeEnd", ends()); Set(host, "riderInit", 0); Set(host, "horseInit", 0); name = "Charge mode cleanup"; record = () => ((JObject)Get(host, "strike"))["restored"];
                }
                else
                {
                    string field = flask ? "challengeTypes" : party ? "party" : "tactician"; JObject splash = new JObject(); name = flask ? "Flask selection" : "Turn-based mode";
                    if (flask) { Set(host, "areaTrace", Blank(K("Diagnostics.NativeCastingItemTrace"))); Set(Get(host, "areaTrace"), "events", Activator.CreateInstance(K("Diagnostics.NativeCastingItemTrace").GetField("events", F).FieldType)); }
                    record = () => flask ? (splash["selectionAfter"] == null ? null : (JToken)(splash["selectionAfter"].Count() == 2)) : party ? (((JObject)Get(host, "party"))["mode"] == null ? null : ((JObject)Get(host, "party"))["mode"][2]) : ((JObject)Get(host, "tactician"))["modeRestored"];
                    Func<Dictionary<string, object>> lend = () =>
                    {
                        setting = mode(); Set(host, field, new JObject()); splash.RemoveAll(); alone();
                        var locals = new Dictionary<string, object> { { "mode", turns() }, { "autoEnd", ends() }, { "game", game }, { "splash", splash }, { "selection", manager }, { "prior", returned }, { "ledger", Blank(K("Domain.CavalierChallengeLedger")) } }; selections = 0; return locals;
                    };
                    var iterator = Stopped(type, host, flask ? "ChallengeTargetTypes" : party ? "PartyTurns" : "TacticianCombat", lend, () => record() != null && (bool)record());
                    Set(host, party ? "partyCold" : "challengeRulesSequence", iterator);
                }
                back = () => flask ? selections == 1 && manager.SelectedUnits.SequenceEqual(returned) : modeCalls == 1 && !setting.CurrentValue; Func<bool> untouched = () => modeCalls + selections + clicks + pauseWrites.Count == 0 && (flask ? manager.SelectedUnits.SequenceEqual(new[] { rider }) : setting.CurrentValue);
                open(true); ((List<string>)Get(host, "coldFailures")).Add("An unexpected native dialog is shown"); bool early = finish(host, 1) || finish(host, 5); JToken before = record();
                Check(!early && untouched() && (before == null || !(bool)before), route + " interrupted by a message box: zero callbacks and zero selections while it is open");
                if (clears) { open(false); bool done = finish(host, 6); Check(done && back() && (bool)record() && !ended.Contains("not returned"), "it is returned once the box is closed within the eight seconds: " + route); }
                else { bool done = finish(host, 10); before = record(); Check(done && untouched() && (before == null || !(bool)before) && ended.Contains(name + " was not returned"), "a box that stays open for eight seconds leaves it, named as not returned: " + route); open(false); }
            }
            object hands = start("cavalier-strike-ranger"); Set(hands, "rangerHands", 0); open(true); bool kept = false; string touched = Refused(() => kept = !(bool)type.GetMethod("RestoreRangerHands", F).Invoke(hands, null)); Check(kept && touched == null, "the Ranger's hands are not changed back under a message box"); open(false);

            // A hire of an older scenario: its own iterator, stopped while it waits with the native builder open, and the common cleanup.
            Type buildType = K("Diagnostics.Sprint8Build"); MethodInfo custody = K("Diagnostics.CavalierCombatFixtureAdmission").GetMethod("AssertLive", F); stub(custody, "Skip"); stub(buildType.GetMethod("StartHire", F), "OpenHire"); typeof(UnityEngine.Object).GetField("m_CachedPtr", F).SetValue(builder, new IntPtr(1));
            foreach (string obstacle in new[] { "", "loading that ends", "a message box that is closed", "a message box that stays", "a window that closes late", "a window that stays", "another builder that stays", "another builder that goes" })
            {
                object host = start("cavalier-strike-rider"); game.UI.CharacterBuildController = builder; Set(builder, "LevelUpController", null); builder.IsShow = false; cancelled.Clear(); closings = 0; sticks = dialogNow = false;
                var hire = (IEnumerator)type.GetMethod("CommitFixtureHire", F).Invoke(host, new object[] { game, Activator.CreateInstance(buildType, F, null, new object[] { null }, null) }); hire.MoveNext(); object own = builder.LevelUpController, at = own; Set(host, "challengeRulesSequence", hire);
                bool asks = obstacle.StartsWith("a message box"), slow = obstacle.StartsWith("a window"), replaced = obstacle.StartsWith("another"), stays = obstacle.EndsWith("stays"); if (asks) open(true); dialogNow = obstacle.StartsWith("loading"); sticks = slow; if (replaced) at = Opened(Unit("id-hired").Descriptor, 1);
                bool first = finish(host, 1), waited = first || finish(host, 5), kept2 = ReferenceEquals(builder.LevelUpController, at) && builder.IsShow;
                if (obstacle == "") { Check(own != null && first && cancelled.Count == 1 && ReferenceEquals(cancelled[0], own) && closings == 1 && builder.LevelUpController == null && !builder.IsShow && !ended.Contains("native builder"), "an interrupted hire outside a plan cancels its level, closes its window and settles at once"); continue; }
                bool held = !waited && kept2 && (slow ? cancelled.Count == 1 && ReferenceEquals(cancelled[0], own) && closings > 0 : cancelled.Count == 0 && closings == 0);
                if (!stays) { if (asks) open(false); dialogNow = sticks = false; if (replaced) { Set(builder, "LevelUpController", null); builder.IsShow = false; } }
                bool done = finish(host, stays ? 10 : 6), gone = builder.LevelUpController == null && !builder.IsShow, named = ended != null && ended.Contains("The native builder of an interrupted hire or retraining was not closed"); int once = cancelled.Count;
                Check(held && done && named == stays && gone != stays && once == (replaced || asks && stays ? 0 : 1) && (once == 0 || ReferenceEquals(cancelled[0], own)) && (!replaced || closings == 0),
                    "an interrupted hire outside a plan, " + obstacle + ": nothing is settled while a builder is open, and " + (stays ? "after eight seconds it is named as not closed" : replaced ? "the other one is never touched" : "its own level is cancelled once and its window closed"));
                open(false); sticks = dialogNow = false; Set(builder, "LevelUpController", null); builder.IsShow = false;
            }
            harmony.Unpatch(custody, Harmony12.HarmonyPatchType.All, "kmc.test.cavalier.plan");
            locks[1].Dispose(); object late = start(scenario); Admit(late, game, rider, root); pausedNow = true; type.GetMethod("ResumePlay", F).Invoke(late, null); Check(pausedNow, "nor does a pause end once the launcher has left its launch phase");

            // The save step of the plan own-save, ended by something else while its one save is still under way. The product's own update drives the
            // step, its unwinding and the finish; the world, the write and the two sides of its authority that need a real file are stand-ins.
            run = "cav08-plan-own-save-01"; evidence = System.IO.Path.Combine(lab, "runtime-evidence", run); staging = System.IO.Path.Combine(lab, "runtime-staging", "persistence-" + run); root = System.IO.Path.Combine(staging, "Saved Games"); foreach (string folder in new[] { evidence, root }) System.IO.Directory.CreateDirectory(folder);
            write(System.IO.Path.Combine(state, "run-transactions", run + ".json"), new JObject { { "runId", run }, { "token", token }, { "phase", "prepared" }, { "mode", "no-save-v1" }, { "startupSmokeScenario", scenario } });
            write(System.IO.Path.Combine(evidence, "orchestration.json"), new JObject { { "runId", run }, { "scenario", scenario }, { "stage", "waiting-for-game-result" }, { "kingmakerProcessId", System.Diagnostics.Process.GetCurrentProcess().Id } });
            write(System.IO.Path.Combine(evidence, "runtime-request.json"), new JObject { { "runId", run }, { "transactionToken", token }, { "commit", "c" }, { "dllSha256", "d" }, { "scenario", scenario } });
            write(System.IO.Path.Combine(staging, "owner.json"), new JObject { { "runId", run }, { "transactionToken", token }, { "scenario", scenario }, { "saveRoot", root }, { "producerRunId", producer }, { "sourceSha256", source }, { "dllSha256", "d" }, { "declaredOperations", new JArray("native-menu-load", "own-manual-save") } });
            Type scopes = K("Diagnostics.PersistenceSaveAuthorization"), targets = K("Diagnostics.DiagnosticCombatTargetService"); loader = Blank<Kingmaker.EntitySystem.Persistence.LoadingProcess>();
            stub(type.GetMethod("IsLoadingProcessActive", F), "SaveLoads"); stub(typeof(Kingmaker.EntitySystem.Persistence.LoadingProcess).GetProperty("IsLoadingInProcess", F).GetGetMethod(), "SaveLoads"); stub(K("Integration.NativePersistenceIsolation").GetProperty("HasPendingWrites", F).GetGetMethod(true), "SaveLeased");
            stub(scopes.GetMethod("MatchesCavalierSpentInput", F), "SaveUnwritten"); stub(scopes.GetMethod("MatchesCompletedCharge", F), "Yes"); stub(typeof(Kingmaker.EntitySystem.Persistence.SaveManager).GetMethod("IsSaveAllowed", F), "Yes"); stub(typeof(Game).GetProperty("CutsceneLock", F).GetGetMethod(), "No"); stub(typeof(Game).GetProperty("CurrentMode", F).GetGetMethod(), "SaveOrdinary");
            stub(type.GetMethod("PlanControlsSettled", F), "Yes"); stub(type.GetMethod("PlanStopped", F), "SaveSeen"); stub(type.GetMethod("PartyUnits", F), "SaveNobody"); stub(type.GetMethod("ObserveChallenge", F), "SaveSeen"); stub(type.GetMethod("VerifyChallengeControl", F), "Skip"); stub(type.GetMethod("PartyPeace", F), "Skip"); stub(type.GetMethod("PublicStands", F), "Yes");
            stub(targets.GetMethod("DestroyAndVerify", F), "SaveTargetGone"); stub(type.GetMethod("SaveWaits", F), "SaveHeld");
            Type persisting = K("Integration.MountedPersistenceService"); stub(persisting.GetMethod("EvaluateSaveEffects", F), "Skip"); stub(persisting.GetMethod("NotifySaveStatus", F), "Skip"); stub(typeof(Kingmaker.EntitySystem.Persistence.LoadingProcess).GetProperty("IsManualLoadingScreenActive", F).GetGetMethod(), "No"); stub(K("Domain.ServiceLifecycleSequence").GetMethod("FailureCleanup", F), "RootCleans");
            foreach (var method in persisting.GetNestedTypes(F).SelectMany(t => t.GetMethods(F | BindingFlags.DeclaredOnly)).Where(m => m.Name.StartsWith("<DeferNativeSave>"))) harmony.Patch(method, null, null, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("SaveHere", F))); stub(K("Integration.CavalierChallengeService").GetProperty("Current", F).PropertyType.GetProperty("Count", F).GetGetMethod(true), "SaveNoMarks");
            foreach (var method in type.GetNestedTypes(F).SelectMany(t => t.GetMethods(F | BindingFlags.DeclaredOnly).Where(m => t.Name.StartsWith("<PlanSave>") && m.Name == "MoveNext" || m.Name.StartsWith("<PlanSave>")))) harmony.Patch(method, null, null, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("SaveHere", F)));
            harmony.Patch(type.GetMethod("UpdateCavalierIsolatedCold", F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("FixtureHere", F))); stub(targets.GetMethod("Dispose", F), "Skip");
            string phaseLock = System.IO.Path.Combine(state, "cavalier-publication-live.lock"); Action hold = () => locks.Add(new System.IO.FileStream(phaseLock, System.IO.FileMode.Create, System.IO.FileAccess.ReadWrite, System.IO.FileShare.ReadWrite)); hold();
            MethodInfo update = type.GetMethod("UpdateCavalierIsolatedCold", F); object host8 = null, root8 = null; double clock = 0; System.Threading.Tasks.TaskCompletionSource<bool> worker = null;
            // After a failed update the root's own step comes before the run in each frame (CompositionRoot.UpdateFailedGuardedRun).
            Func<string> owes = () => Get(Get(host8, "GuardedCleanup"), "State").ToString(); Action rootFrame = () => { if (root8 != null && owes() == "Outstanding") K("CompositionRoot").GetMethod("StepGuardedCleanup", F).Invoke(root8, null); };
            Func<int, bool> frames = count => { for (int i = 0; i < count && ended == null; i++) { Set(host8, "elapsedSeconds", ++clock); rootFrame(); update.Invoke(host8, null); LoaderTicks(); } return ended == null; };
            Func<string, bool> begin = phase =>
            {
                host8 = start(scenario); Admit(host8, game, rider, root); clock = 0; writesAsked = targetsGone = 0; acts.Clear(); rootCleans = 0; heldSave = null; Set(loader, "m_CurrentProcess", null); loadingNow = leasedNow = writtenNow = false; worker = new System.Threading.Tasks.TaskCompletionSource<bool>(); saving = Blank(K("Integration.MountedPersistenceService"));
                object admission = Get(host8, "fixtureAdmission"), isolation = Get(admission, "isolation"), target = Blank(targets), service = Blank(K("Integration.CavalierClassService")); Set(Get(isolation, "authority"), "OwnCheckpoint", true); var foe8 = Unit("id-foe"); var print = Blank<BlueprintUnit>(); print.AssetGuid = "print"; Set(foe8.Descriptor, "Blueprint", print); Set(target, "target", foe8);
                foreach (var pair in new Dictionary<string, object> { { "coldIsolation", isolation }, { "saveAuthorization", Get(admission, "saves") }, { "persistence", saving }, { "fixtureTargets", target }, { "planKept", foe8 }, { "partyPeaceHeld", true }, { "coldStage", 4 }, { "fixtureStep", 13 }, { "challengeRollErrors", new JArray() }, { "planUnits", new Dictionary<string, UnitEntityData>() }, { "planSelection", returned }, { "fixturePair", new[] { rider } } }) Set(host8, pair.Key, pair.Value);
                Set(host8, "horseCompanion", Blank(K("Integration.HorseCompanionBlueprintService"))); Set(host8, "coldPasses", Get(host8, "ColdExpectedAssertions")); Set(host8, "plan", JObject.Parse("{\"steps\":[{\"id\":\"save\"}]}")); Set(host8, "planTrace", Tracing(u => null, () => 1)); var setting = mode();
                object chosen = Activator.CreateInstance(probe, F, null, new object[] { false }, null); probe.GetMethod("DispatchTemporaryValueIfRequired", F).Invoke(chosen, null); modeCalls = 0; Set(host8, "planMode", chosen); Set(host8, "planAutoEnd", ends()); mounted = true; Set(host8, "CavalierClass", service); ((FieldInfo)type.GetField("PartyAi", F).GetValue(null)).SetValue(rider, true);
                Set(host8, "challengeRulesSequence", type.GetMethod("PlanFlatten", F).Invoke(null, new object[] { SavingPlan(type, host8, game), Delegate.CreateDelegate(typeof(Action), host8, type.GetMethod("PlanLive", F)) })); bool on = frames(2) && writesAsked == 1; SaveIs(phase, worker); pausedNow = phase != "held back"; root8 = Blank(K("CompositionRoot")); Set(root8, "runtimeAutomation", host8); Set(root8, "persistence", saving); object world8 = Blank(K("Integration.MountedWorldService")); FieldInfo pairs8 = world8.GetType().GetField("pairs", F); pairs8.SetValue(world8, Activator.CreateInstance(pairs8.FieldType)); Set(root8, "world", world8); Set(root8, "logger", new Silent(K("Logging.IModLogger")).GetTransparentProxy()); return on && frames(2);
            };
            Func<bool> untouched8 = () => ended == null && (int)Get(host8, "planAiReasserted") == 0 && targetsGone + modeCalls + clicks + selections == 0 && !pauseWrites.Contains(false) && writesAsked == 1 && mounted && !(bool)Get(host8, "coldFinished"); Func<string> seen8 = () => ended + " / gone " + targetsGone + ", mode " + modeCalls + ", clicks " + clicks + ", chosen " + selections + ", pause " + string.Join("", pauseWrites.Select(v => v ? "1" : "0").ToArray()) + ", writes " + writesAsked + ", held " + ((JObject)Get(host8, "coldEvidence"))["held"] + " / " + string.Join(",", acts.ToArray());

            bool asked = begin("queued"); mounted = false; foreach (string phase in new[] { "queued", "writing", "left", "routine", "lease" }) { SaveIs(phase, worker); asked &= frames(3) && pausedNow; } bool polled = acts.Contains("poll"); SaveIs("over", worker); frames(3);
            Check(asked && !polled && writesAsked == 1 && acts.Count(a => a == "state") == 2 && string.Join(",", acts.ToArray()) == "state,write,poll,state" && (int)Get(host8, "planAiReasserted") == 0 && !pausedNow && ended != null && ended.StartsWith("PASS"), "the save step waits for the loading process, the worker, the routine and the lease before it reads what was written, and then ends as planned: " + seen8());

            foreach (string phase in new[] { "held back", "queued", "writing", "left", "routine" }) foreach (string fault in new[] { "a message box", "the launcher's lost launch phase", "a lost runtime authority", "its own time limit", "the abort from outside" })
            {
                bool on = begin(phase); object lease = Get(Get(host8, "coldIsolation"), "runtimeLease"); var failures = (List<string>)Get(host8, "coldFailures"); bool none = failures.Count == 0;
                if (fault == "a message box") open(true); else if (fault.Contains("launch phase")) { locks[locks.Count - 1].Dispose(); } else if (fault == "a lost runtime authority") Set(Get(host8, "coldIsolation"), "runtimeLease", null); else if (fault == "its own time limit") on &= frames(70);
                else K("CompositionRoot").GetMethod("HandleUpdateFailure", F).Invoke(root8, new object[] { new InvalidOperationException("from outside") });
                bool apart = fault != "the abort from outside" || owes() == "Outstanding", held8 = phase == "held back";
                bool waits = frames(200); int reasons = failures.Count; string first = failures.FirstOrDefault(); bool whole = waits && apart && (!held8 || pauseWrites.Count == 0 && (bool)Get(saving, "HasSaveAdmissionFence") && Get(saving, "activeSave") == null && !leasedNow) && untouched8() && ((JObject)Get(host8, "plan"))["abortedMode"] == null && reasons == 1 && acts.Count(a => a == "poll") == 0;
                // The reason itself goes away: the run stays ended, and nothing is taken up again.
                open(false); if (fault.Contains("launch phase")) hold(); Set(Get(host8, "coldIsolation"), "runtimeLease", lease); bool still = frames(20) && untouched8() && failures.Count == 1;
                if (held8) { LetGo(); still &= frames(5) && untouched8() && Get(saving, "activeSave") != null && leasedNow; string before8 = seen8(); worker.SetResult(true); }
                else
                {
                    foreach (string later in new[] { "queued", "writing", "routine" }) if (phase == "queued" || later == "routine") { SaveIs(later, worker); still &= frames(5) && untouched8(); }
                    SaveIs("lease", worker); still &= frames(5) && untouched8(); SaveIs("over", worker);
                }
                string before = seen8(); still &= rootCleans == 0; bool goes = !frames(12) && rootCleans == (fault == "the abort from outside" ? 1 : 0);
                Check(on && none && whole && still && goes && targetsGone > 0 && (pausedNow || held8) && !(bool)Get(host8, "WaitsForSave") && writesAsked == 1 && acts.Count(a => a == "poll" || a == "state") == 1 && ended.StartsWith("FAIL") && ended.Contains(first) && (string)((JObject)Get(host8, "coldEvidence"))["drain"]["last"] == (held8 ? "the game is loading or saving" : "a save is not closed"),
                    fault + " while the save is " + phase + ": no order, no resumed time, no target removed and no result until it has ended, then one failed result and no second request: " + first + " | " + before + " | " + seen8());
            }
            // Refused before anything was asked of the game: nothing is outstanding, and the whole admission still stands.
            declines = true; begin("queued"); declines = loadingNow = leasedNow = false; Set(saving, "activeSave", null); bool returned8 = !frames(5) && writesAsked == 0 && !mounted && clicks == 1 && selections == 1 && manager.SelectedUnits.SequenceEqual(returned);
            Check(returned8 && ended.StartsWith("FAIL") && ended.Contains("Checkpoint state changed") && !ended.Contains("did not settle") && ((JObject)Get(host8, "coldEvidence"))["drain"] == null, "a save that the step itself refuses leaves nothing to wait for: the rider dismounts, the selection is returned and the run fails: " + seen8());
            bool bounded = begin("lease"); open(true); bool early8 = frames(150) && untouched8(); bool over = !frames(15); open(false); Check(bounded && early8 && over && ended.StartsWith("FAIL") && ended.Contains("a save is not closed"), "a lease that nothing closes any more holds the end for 150 seconds and is then named: " + ended);
        }
        finally
        {
            foreach (var held in locks) held.Dispose(); if (System.IO.Directory.Exists(lab)) System.IO.Directory.Delete(lab, true);
            Kingmaker.UI.DialogMessageBox.Instance = (Kingmaker.UI.DialogMessageBox)shownBox; shown.GetSetMethod(true).Invoke(null, new object[] { window });
        }
    }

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
        var flat = (IEnumerator)K("Diagnostics.RuntimeAutomationHost").GetMethod("PlanFlatten", F).Invoke(null, new object[] { Outer(log), (Action)(() => { }) });
        flat.MoveNext(); ((IDisposable)flat).Dispose();
        Check(string.Join(",", log) == "outer,inner,inner closed,outer closed", "an interrupted step tree closes innermost first");
        // The custody ends while a step waits: what follows the wait never runs, and the tree still closes.
        foreach (int lost in new[] { 1, 2, 4 })
        {
            int checks = 0; log.Clear(); string fault = null;
            flat = (IEnumerator)K("Diagnostics.RuntimeAutomationHost").GetMethod("PlanFlatten", F).Invoke(null, new object[] { Setup(log), (Action)(() => { if (++checks >= lost) throw new InvalidOperationException("custody"); }) });
            try { while (flat.MoveNext()) { } } catch (InvalidOperationException error) { fault = error.Message; }
            string seen = string.Join(",", log); Check(fault == "custody" && seen == (lost == 1 ? "" : lost == 2 ? "setup,setup closed" : "setup,waiting,waiting closed,setup closed"), "custody lost at resumption " + lost + " stops the step before its next action: " + seen);
        }
    }

    static void Trace()
    {
        UnitEntityData rider = Unit("id-rider"), target = Unit("id-target"), stranger = Unit("id-stranger");
        Type type = K("Diagnostics.CavalierPlanTrace");
        bool held = true;
        Func<UnitEntityData, string> name = unit => unit == null ? null : unit == rider ? "rider" : unit == target ? "t1" : null;
        int frame = 5;
        var pinned = (MethodInfo)type.GetProperty("NativeDie", F).GetValue(null, null);
        Check(pinned != null && pinned.DeclaringType == typeof(RulebookEvent.Dice) && pinned.IsPrivate && pinned.Name == "D", "the native die method is the pinned private one of 2.1.7b");
        MethodInfo die = typeof(CavalierPlanProbe).GetMethod("Die", F);
        Func<int> patches = () => { try { var info = Harmony12.HarmonyInstance.Create("kmc.test.read").GetPatchInfo(die); return info == null ? 0 : info.Prefixes.Count + info.Postfixes.Count; } catch (NullReferenceException) { return 0; /* the installed Harmony 1 adapter answers so for a method never patched */ } };
        Check(patches() == 0, "no die patch exists outside a plan");
        object trace = Activator.CreateInstance(type, F, null, new object[] { die, name, (Func<int>)(() => frame), (Func<bool>)(() => held), new UnitEntityData[0], (Func<RuleAttackWithWeapon, Kingmaker.UnitLogic.Commands.Base.UnitCommand>)(a => null) }, null);
        try
        {
            Check(patches() == 2, "the plan patches the one native die method");
            Check(Refused(() => Activator.CreateInstance(type, F, null, new object[] { die, name, (Func<int>)(() => frame), (Func<bool>)(() => held), new UnitEntityData[0], (Func<RuleAttackWithWeapon, Kingmaker.UnitLogic.Commands.Base.UnitCommand>)(a => null) }, null)) != null, "a second trace is refused while one is active");
            Func<JArray> events = () => (JArray)Get(trace, "Events");
            Func<string, JObject[]> of = kind => events().Cast<JObject>().Where(e => (string)e["k"] == kind).ToArray();
            MethodInfo declare = type.GetMethod("Declare", F);
            Set(trace, "Step", "s1");
            declare.Invoke(trace, new object[] { rider, "initiative", "1d20", new[] { 17, 4 } });
            var first = Rulebook.Trigger(new RuleInitiativeRoll(rider));
            Check((int)first.D20 == 17 && first.Result == 17, "a declared d20 is the native rule's own die");
            JObject rolled = of("die").Single(), init = of("init").Single();
            Check((int)rolled["value"] == 17 && (int)rolled["forced"] == 1 && (string)rolled["by"] == "rider" && (string)rolled["roll"] == "initiative" && (int)rolled["rule"] == (int)init["id"] && (string)rolled["step"] == "s1",
                "the trace marks it as declared and ties it to its rule");
            int before = nativeRolls;
            Check((int)Rulebook.Trigger(new RuleInitiativeRoll(target)).D20 == 2 && nativeRolls == before + 1 && (int)Get(trace, "Unused") == 1 && of("die").Last()["forced"] == null && (int)of("die").Last()["rolls"] == 1, "another unit's roll is the native die, recorded and not marked");
            Check((int)Rulebook.Trigger(new RuleInitiativeRoll(rider)).D20 == 4 && (int)Get(trace, "Unused") == 0, "values are returned in order and once");
            before = nativeRolls;
            Check((int)Rulebook.Trigger(new RuleInitiativeRoll(rider)).D20 == 2 && nativeRolls == before + 1, "a used-up declaration leaves the next native die alone");

            Set(trace, "Step", "s2");
            declare.Invoke(trace, new object[] { rider, "dice", "1d4", new[] { 3 } });
            declare.Invoke(trace, new object[] { null, "damage", "1d8", new[] { 5, 6, 7 } });
            declare.Invoke(trace, new object[] { rider, "damage", "1d6", new[] { 2 } });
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
            // The native method counts its own argument down; the trace keeps the count that was asked for, forced or not.
            Set(trace, "Step", "s3");
            Func<int, int, int> roll = (rolls, sides) => (int)Rulebook.Trigger(new RuleRollDice(rider, new DiceFormula(rolls, (DiceType)sides))).Result;
            foreach (int rolls in new[] { 1, 3 }) { roll(rolls, 8); JObject natural = of("die").Last(); Check((int)natural["rolls"] == rolls && (int)natural["die"] == 8 && (int)natural["value"] == 2 * rolls && natural["forced"] == null, "a natural " + rolls + "d8 is recorded as " + natural["rolls"] + "d8"); }
            declare.Invoke(trace, new object[] { rider, "dice", "2d8", new[] { 8 } });
            Check(roll(1, 8) == 2 && roll(2, 6) == 4 && (int)Get(trace, "Unused") == 1, "a declared 2d8 decides neither a 1d8 nor a 2d6");
            Check(roll(2, 8) == 8 && (int)of("die").Last()["rolls"] == 2 && (int)of("die").Last()["forced"] == 5 && (int)Get(trace, "Unused") == 0, "it decides the 2d8 it names");
            declare.Invoke(trace, new object[] { rider, "dice", "1d4", new[] { 9 } });
            Check((int)Rulebook.Trigger(new RuleRollDice(rider, new DiceFormula(1, DiceType.D4))).Result == 2 && ((JArray)Get(trace, "Errors")).Count == 1, "an impossible value is a recorded fault, never a result");
            // Without the run's custody no declared value is returned any more, and the run is faulted.
            declare.Invoke(trace, new object[] { rider, "dice", "1d6", new[] { 6, 6 } }); held = false;
            Check(roll(1, 6) == 2 && (int)Get(trace, "Unused") == 0 && ((JArray)Get(trace, "Errors")).Count == 2 && roll(1, 6) == 2, "custody lost disarms every declared die at once");
            held = true; int count = events().Count;
            Rulebook.Trigger(new RuleCalculateDamage(new RuleDealDamage(stranger, stranger, new DamageBundle(new PhysicalDamage(DiceFormula.Zero)))));
            Check(events().Count == count, "rules between unnamed units are not recorded");
            Check(((JArray)Get(trace, "Forced")).Count == 7 && events().Cast<JObject>().Select((e, i) => (int)e["n"] == i + 1).All(x => x), "declarations are listed and events numbered without gaps");
        }
        finally { ((IDisposable)trace).Dispose(); }
        Check((bool)Get(trace, "DiceReleased") && patches() == 0, "disposal removes the die patch");
        Check(faults.Count == 0, "no native handler fault was swallowed: " + string.Join(",", faults));
        int after = ((JArray)Get(trace, "Events")).Count; Rulebook.Trigger(new RuleInitiativeRoll(rider));
        Check(((JArray)Get(trace, "Events")).Count == after, "a disposed trace observes nothing");
    }

    // Identities: the runtime's own hash repeats among short-lived objects (a native run had two commands with one); the trace's numbers never do.
    static void Numbers()
    {
        var id = (Func<object, int>)Delegate.CreateDelegate(typeof(Func<object, int>), K("Diagnostics.CavalierPlanTrace").GetMethod("Id", F));
        var seen = new HashSet<int>(); var held = new object(); int first = id(held), made = 200000;
        for (int i = 0; i < made; i++) { seen.Add(id(new object())); if (i % 50000 == 0) GC.Collect(); }
        Check(seen.Count == made && !seen.Contains(first) && id(held) == first && id(null) == 0, "the trace gives " + made + " short-lived objects as many numbers, and a living one keeps its own");
        // The compiled host finds a command's own act by the number the trace gave it.
        Type type = K("Diagnostics.RuntimeAutomationHost"); object host = Blank(type), trace = Blank(K("Diagnostics.CavalierPlanTrace"));
        var acted = Blank<Kingmaker.UnitLogic.Commands.UnitMoveTo>(); var other = Blank<Kingmaker.UnitLogic.Commands.UnitMoveTo>();
        Set(trace, "Events", new JArray(new JObject { { "k", "command" }, { "phase", "act" }, { "command", id(acted) } }, new JObject { { "k", "command" }, { "phase", "end" }, { "command", id(other) } })); Set(host, "planTrace", trace);
        Func<object, int> acts = which => (int)type.GetMethod("PlanActs", F).Invoke(host, new[] { which });
        Check(acts(acted) == 1 && acts(other) == 0, "the compiled host counts a command's act by the trace's own number");
    }

    static void OpeningTurnControls()
    {
        var method = K("Diagnostics.RuntimeAutomationHost").GetMethod("PlanRequestedTurn", F);
        var rider = Blank<UnitEntityData>();
        var mount = Blank<UnitEntityData>();
        Func<UnitEntityData, bool, string, string, string, bool> waits =
            (active, current, plan, step, unit) => (bool)method.Invoke(null, new object[] {
                rider, active, current, plan, new JObject { { "id", step }, { "unit", unit } }
            });
        Check(waits(rider, true, "flame-turns", "turn-one", "rider"), "Flame waits for the opening rider even if allocated before the wait");
        Check(waits(rider, false, "flame-turns", "turn-one", "rider"), "Flame waits for the opening rider allocated after the wait");
        Check(!waits(mount, true, "flame-turns", "turn-one", "rider") && !waits(mount, false, "flame-turns", "turn-one", "rider"), "the mount cannot stand for the opening rider");
        Check(!waits(rider, true, "flame-turns", "turn-two", "rider") && waits(rider, false, "flame-turns", "turn-two", "rider"), "the second Flame turn still requires a different turn");
        Check(!waits(rider, true, "charge-tb", "turn-one", "rider") && !waits(rider, true, "flame-turns", "turn-one", "main"), "the opening rule belongs only to this plan and actor");
    }

    public static int Run(Assembly product)
    {
        kmc = product; passed = 0; failed = 0; faults.Clear();
        OpeningTurnControls();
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
            Numbers(); Selection(); Vocabulary(); try { Modes(harmony); } catch (Exception error) { Check(false, "the mode part ended: " + error); } try { Observing(); Retraining(harmony, game); } catch (Exception error) { Check(false, "the retraining part ended: " + error); } try { Publication(harmony, game); } catch (Exception error) { Check(false, "the publication part ended: " + error); } try { Returning(harmony); } catch (Exception error) { Check(false, "the return part ended: " + error); } try { Mounting(harmony, game); } catch (Exception error) { Check(false, "the mount part ended: " + error); } try { Stopping(harmony, game); } catch (Exception error) { Check(false, "the stopped part ended: " + error); } try { Casting(); } catch (Exception error) { Check(false, "the cast part ended: " + error); } try { Settlement(harmony); } catch (Exception error) { Check(false, "the settlement part ended: " + error); } try { Draining(harmony, game); } catch (Exception error) { Check(false, "the draining part ended: " + error); } try { Trace(); } catch (Exception error) { Check(false, "the trace part ended: " + error); } try { Interrupted(harmony, game); } catch (Exception error) { Check(false, "the interrupted pause part ended: " + error); }
        }
        finally { harmony.UnpatchAll("kmc.test.cavalier.plan"); gameType.GetField("s_Instance", F).SetValue(null, held); }
        Console.WriteLine("  Native plan engine probe: PASS=" + passed + " FAIL=" + failed);
        return failed == 0 && passed > 0 ? 0 : 1;
    }
}
