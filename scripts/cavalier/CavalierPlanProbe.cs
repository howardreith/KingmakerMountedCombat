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
    public static void Select(Kingmaker.UI.Selection.SelectionManager manager, IEnumerable<Kingmaker.View.UnitEntityView> views, bool additive) { if (returned != null) { manager.SelectedUnits.Clear(); manager.SelectedUnits.AddRange(returned); } }
    public static IEnumerable<Harmony12.CodeInstruction> SelectHere(IEnumerable<Harmony12.CodeInstruction> code)
    {
        foreach (var i in code) { var called = i.operand as MethodInfo; if (called != null && called.Name == "MultiSelect") { i.opcode = System.Reflection.Emit.OpCodes.Call; i.operand = typeof(CavalierPlanProbe).GetMethod("Select", F); } yield return i; }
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
        }
        finally { shown.GetSetMethod(true).Invoke(null, new object[] { held }); }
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
        harmony.Patch(type.GetMethod("PlanHeld", F), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Held", F)), null, null);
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
        var made = Blank<LevelUpController>(); var state = Blank<LevelUpState>(); Set(state, "NextLevel", next); Set(made, "State", state); Set(made, "Unit", unit); Set(builder, "LevelUpController", made); builder.Unit = unit; builder.IsShow = true; return made;
    }
    public static bool OpenRespec(object __instance) { Opened(Unit(retrained.UniqueId).Descriptor, 1); return false; }
    public static bool CommitLevel(object __instance, Action assertBuilder, ref bool __result)
    {
        assertBuilder(); var levels = (JArray)Get(__instance, "Levels"); if (levels.Count + 1 == failsAt) throw new InvalidOperationException("the choice of level " + failsAt + " was refused"); commits++; levels.Add(new JObject()); __result = levels.Count < retrainedLevels;
        if (__result) Opened(retrained.Descriptor, levels.Count + 1 + wrongLevel); else { Set(builder, "LevelUpController", null); builder.Unit = null; builder.IsShow = false; }
        return false;
    }
    // Cancelling a level leaves the window and its controller as they are; only the window's own hiding clears them (CharacterBuildController.OnHide).
    public static bool CancelLevel(object __instance) { cancelled.Add(__instance); return false; }
    // The window's own Show and the engine's loading screen cannot be compiled here: the product's one release method calls these in their place.
    public static void ShowWindow(Kingmaker.UI.ServiceWindow.UIWindow window, bool state) { if (state || !ReferenceEquals(window, builder)) throw new InvalidOperationException("another window"); closings++; if (sticks) return; Set(builder, "LevelUpController", null); builder.IsShow = false; }
    public static bool Busy() { return dialogNow; }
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
        stub(type.GetMethod("PlanLive", F), "Skip"); stub(type.GetMethod("CavalierDialogShown", F), "Dialogs"); stub(build.GetMethod("StartRespec", F), "OpenRespec"); stub(build.GetMethods(F).Single(m => m.Name == "CommitBuilderLevel" && m.GetParameters().Length == 1), "CommitLevel"); stub(typeof(LevelUpController).GetMethod("Cancel", F), "CancelLevel"); harmony.Patch(type.GetMethod("ReleaseBuilder", F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Releasing", F)));
        object running = null; Func<bool> released = () => (bool)type.GetMethod("ReleaseBuilder", F).Invoke(running, null); Func<bool> open = () => builder.LevelUpController != null || builder.IsShow;
        Func<int, IEnumerator> start = wrong =>
        {
            retrained = Unit("id-retrained"); retrainedLevels = 3; commits = closings = 0; failsAt = 0; sticks = false; wrongLevel = wrong; cancelled.Clear(); Set(builder, "LevelUpController", null); builder.IsShow = false; running = Blank(type);
            return (IEnumerator)type.GetMethod("PlanRebuild", F).Invoke(running, new object[] { game, JObject.Parse("{}"), retrained, Activator.CreateInstance(build, F, null, new object[] { null }, null), 3 });
        };
        Func<IEnumerator, string> finish = steps => { try { while (steps.MoveNext()) { } return null; } catch (InvalidOperationException error) { return error.Message; } };
        Check(finish(start(0)) == null && commits == 3 && cancelled.Count == 0 && closings == 0 && !open() && released(), "a retraining commits each successor its own commit opened, and cancels nothing");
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
    }

    // ---- the same retraining inside the product's own private publication: whatever ends it, the class leaves the native list again. The
    // publication service's two operations on that list and its authorization file are stand-ins.
    static Kingmaker.Blueprints.Root.ProgressionRoot classList; static Kingmaker.Blueprints.Classes.BlueprintCharacterClass published; static int withdrawals;
    public static bool Publish(ref bool __result, ref string error) { classList.CharacterClasses = classList.CharacterClasses.Concat(new[] { published }).ToArray(); error = null; __result = true; return false; }
    public static bool Withdraw(ref bool __result) { withdrawals++; classList.CharacterClasses = classList.CharacterClasses.Where(c => !ReferenceEquals(c, published)).ToArray(); __result = true; return false; }
    static AutolevelupState prefers; public static bool Preferred(ref AutolevelupState __result) { __result = prefers; return false; } public static bool Prefer(AutolevelupState value) { prefers = value; return false; }
    static System.IO.FileStream authority; public static bool Authorize(ref System.IO.FileStream __result) { __result = authority; return false; }
    static void Publication(Harmony12.HarmonyInstance harmony, Game game)
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"), service = K("Integration.CavalierClassService"), build = K("Diagnostics.Sprint8Build"); Action<MethodInfo, string> stub = (method, with) => harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod(with, F)), null, null);
        stub(service.GetMethods(F).Single(m => m.Name == "PublishPrivately" && m.GetParameters().Length == 2), "Publish"); stub(type.GetMethod("WithdrawCreatePublication", F), "Withdraw"); stub(type.GetMethod("OpenGuardedAuthorization", F), "Authorize");
        classList = Blank<Kingmaker.Blueprints.Root.ProgressionRoot>(); published = Blank<Kingmaker.Blueprints.Classes.BlueprintCharacterClass>(); var native = Blank<Kingmaker.Blueprints.Classes.BlueprintCharacterClass>(); classList.CharacterClasses = new[] { native }; Set(blueprintRoot, "Progression", classList);
        FieldInfo level = typeof(Kingmaker.UI.SettingsUI.SettingsRoot.SettingsListScreen).GetField("AutoLevelup", F); object auto = Blank(level.FieldType); level.SetValue(Kingmaker.UI.SettingsUI.SettingsRoot.Instance, auto); PropertyInfo value = level.FieldType.GetProperty("CurrentValue", F); stub(value.GetGetMethod(), "Preferred"); stub(value.GetSetMethod(), "Prefer"); prefers = (AutolevelupState)2;
        Func<bool> open = () => builder.LevelUpController != null || builder.IsShow; object graph = Blank(K("Integration.CavalierClassGraph")); Set(graph, "Class", published); string file = System.IO.Path.GetTempFileName();
        foreach (string end in new[] { "", "replaced", "custody" })
        {
            object host = Blank(type), request = Blank(K("Diagnostics.RuntimeRequest")); Set(host, "CavalierClass", Blank(service)); Set(host, "request", request); authority = new System.IO.FileStream(file, System.IO.FileMode.Open); withdrawals = 0; var into = new JObject(); object before = value.GetValue(auto, null);
            retrained = Unit("id-retrained"); retrainedLevels = 3; commits = closings = failsAt = 0; sticks = false; wrongLevel = 0; cancelled.Clear(); Set(builder, "LevelUpController", null); builder.IsShow = false;
            object sequence = type.GetMethod("PlanRebuild", F).Invoke(host, new object[] { game, JObject.Parse("{}"), retrained, Activator.CreateInstance(build, F, null, new object[] { null }, null), 3 });
            var whole = (IEnumerator)type.GetMethod("PlanPublished", F).Invoke(host, new[] { game, graph, into, sequence }); whole.MoveNext(); bool shown = classList.CharacterClasses.Contains(published) && prefers == AutolevelupState.Off; object successor = builder.LevelUpController, other = null; string why = null;
            if (end == "custody") ((IDisposable)whole).Dispose(); else { if (end == "replaced") other = Opened(retrained.Descriptor, 2); try { while (whole.MoveNext()) { } } catch (InvalidOperationException error) { why = error.Message; } }
            bool own = end == "" ? why == null && commits == 3 && cancelled.Count == 0 : end == "custody" ? commits == 1 && cancelled.Count == 1 && ReferenceEquals(cancelled[0], successor) && !open() : why != null && commits == 1 && cancelled.Count == 0 && ReferenceEquals(builder.LevelUpController, other);
            Check(shown && own && withdrawals == 1 && classList.CharacterClasses.Length == 1 && ReferenceEquals(classList.CharacterClasses[0], native) && (bool)into["withdrawnExact"] && (bool)into["autoLevelRestored"] && Equals(value.GetValue(auto, null), before) && !authority.CanRead,
                "a retraining that " + (end == "" ? "ends" : end == "replaced" ? "finds its builder replaced (" + why + ")" : "loses its custody") + " withdraws the private publication, its authorization and the auto-level setting");
        }
        System.IO.File.Delete(file);
    }

    // ---- the ground order back to the arena's start, on the product's own iterator; the order itself moves the unit as told here
    static Queue<float> reached; static int groundOrders; static UnitEntityData walker;
    public static bool Origin(ref UnityEngine.Vector3 __result) { __result = new UnityEngine.Vector3(0f, 0f, 0f); return false; }
    public static bool Nobody(ref UnitEntityData __result) { __result = null; return false; }
    public static bool AtOnce(ref IEnumerator __result) { __result = new object[0].GetEnumerator(); return false; }
    public static bool Walk() { groundOrders++; Set(walker, "m_Position", new UnityEngine.Vector3(reached.Dequeue(), 0f, 0f)); return false; }
    static void Returning(Harmony12.HarmonyInstance harmony)
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"); Action<MethodInfo, string> stub = (method, with) => harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod(with, F)), null, null);
        stub(type.GetMethod("PlanLanePoint", F), "Origin"); stub(type.GetMethod("PlanMountOf", F), "Nobody"); stub(type.GetMethod("PlanReady", F), "AtOnce"); stub(typeof(Kingmaker.UI.Selection.SelectionManager).GetMethod("SelectUnit", F), "Skip");
        stub(typeof(Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler).GetMethod("MoveSelectedUnitsToPoint", new[] { typeof(UnityEngine.Vector3), typeof(bool) }), "Walk");
        var shown = typeof(Kingmaker.UI.Selection.SelectionManager).GetProperty("Instance"); object held = shown.GetValue(null, null); shown.GetSetMethod(true).Invoke(null, new object[] { Blank<Kingmaker.UI.Selection.SelectionManager>() });
        try
        {
            Func<float[], string[]> move = places =>
            {
                walker = Unit("id-walker"); Set(walker, "Commands", new Kingmaker.UnitLogic.Commands.UnitCommands(walker)); Set(walker, "m_Position", new UnityEngine.Vector3(9f, 0f, 0f)); reached = new Queue<float>(places); groundOrders = 0; object host = Blank(type); var result = new JObject(); string why = "";
                var flat = (IEnumerator)type.GetMethod("PlanFlatten", F).Invoke(null, new[] { type.GetMethod("PlanMove", F).Invoke(host, new object[] { walker, 0f, result }), (Action)(() => { }) });
                try { while (flat.MoveNext()) Set(host, "elapsedSeconds", (double)Get(host, "elapsedSeconds") + 0.6); } catch (InvalidOperationException error) { why = error.Message; }
                return new[] { groundOrders + "/" + result["orders"] + "/" + (result["gap"] == null ? "none" : result["gap"].ToString()), why };
            };
            Check(move(new[] { 0f })[0] == "1/1/0", "a ground order that arrives is given once");
            Check(string.Join(" ", move(new[] { 4f, 0f })) == "2/2/0 ", "one that ends short is given again, and the number is recorded");
            // A walk of nine steps of one metre, a tenth of a second of game time each, after two idle frames; the speed changes on the way.
            walker = Unit("id-walker"); Set(walker.Descriptor, "Stats", new CharacterStats(walker.Descriptor)); walker.Stats.Speed.BaseValue = 40; Set(walker, "Commands", new Kingmaker.UnitLogic.Commands.UnitCommands(walker)); reached = new Queue<float>(new[] { 9f }); object walking = Blank(type); var seen = new JObject();
            var steps = (IEnumerator)type.GetMethod("PlanFlatten", F).Invoke(null, new[] { type.GetMethod("PlanMove", F).Invoke(walking, new object[] { walker, 0f, seen }), (Action)(() => { }) });
            for (int i = 0; steps.MoveNext(); i++) { Set(walking, "elapsedSeconds", (double)Get(walking, "elapsedSeconds") + 0.1); Game.Instance.Player.GameTime += TimeSpan.FromSeconds(0.1); if (i >= 2 && i < 11) { Set(walker, "m_Position", new UnityEngine.Vector3(10f - i, 0f, 0f)); if (i == 5) walker.Stats.Speed.BaseValue = 30; } }
            var walks = (JArray)seen["walks"]; Check(walks.Count == 1 && walks[0].Count() == 2 && Math.Abs((double)walks[0][0][0] + (double)walks[0][1][0] - 9) < 0.01 && Math.Abs((double)walks[0][0][1] + (double)walks[0][1][1] - 0.9) < 0.01 && (int)walks[0][0][2] == 40 && (int)walks[0][1][2] == 30, "a walk is measured from its first step to its last, in parts of one speed: " + walks.ToString(Newtonsoft.Json.Formatting.None));
            string[] blocked = move(new[] { 4f, 3f, 2f, 0f }); Check(blocked[0] == "3/3/none" && blocked[1].Contains("2 m from its point of the lane"), "after three short orders the step fails: " + blocked[1]);
        }
        finally { shown.GetSetMethod(true).Invoke(null, new object[] { held }); }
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
            stopped["commands"].Count() == 1 && (string)stopped["commands"][0][0] == "rider" && (string)stopped["commands"][0][1] == "UnitAttack" && (string)stopped["commands"][0][2] == "t1" && (bool)left["diceReleased"], "an unfinished step records its frame, turn, lane, units and native commands: " + left["steps"][1].ToString(Newtonsoft.Json.Formatting.None));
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

    // ---- a run stopped by a native dialog or by lost custody in the middle of a held pause, in turn-based mode: on the product's own iterator,
    // release and settlement nothing lets the game go on, gives an order or changes its mode; with the way clear again all of it is returned
    static bool heldNow = true, dialogNow, pausedNow; static readonly List<bool> pauseWrites = new List<bool>();
    public static bool Held(ref bool __result) { __result = heldNow; return false; }
    public static bool Dialogs(ref bool __result) { __result = dialogNow; return false; }
    public static bool Paused(ref bool __result) { __result = pausedNow; return false; }
    public static bool SetPaused(bool value) { pausedNow = value; pauseWrites.Add(value); return false; }
    static void Interrupted(Harmony12.HarmonyInstance harmony, Game game)
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"), probe = K("Diagnostics.NativeModeTransitionProbe"); var paused = typeof(Game).GetProperty("IsPaused", F);
        harmony.Patch(paused.GetGetMethod(), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("Paused", F)), null, null); harmony.Patch(paused.GetSetMethod(), new Harmony12.HarmonyMethod(typeof(CavalierPlanProbe).GetMethod("SetPaused", F)), null, null);
        var shown = typeof(Kingmaker.UI.Selection.SelectionManager).GetProperty("Instance"); object window = shown.GetValue(null, null); var manager = Blank<Kingmaker.UI.Selection.SelectionManager>(); var rider = Unit("id-rider"); Set(manager, "SelectedUnits", new List<UnitEntityData> { rider }); shown.GetSetMethod(true).Invoke(null, new object[] { manager });
        try
        {
            foreach (string end in new[] { "", "a native dialog", "lost custody" })
            {
                var setting = Blank<Kingmaker.UI.SettingsUI.SettingsEntityBool>(); typeof(UnityEngine.Object).GetField("m_CachedPtr", F).SetValue(setting, new IntPtr(1)); setting.DefaultValue = false; setting.OnOptionUpdatedCallback = () => { }; blueprintRoot.SettingsRoot.Settings.EnableTurnBasedMode = setting;
                object host = Blank(type), request = Blank(K("Diagnostics.RuntimeRequest")), admission = Blank(K("Diagnostics.CavalierCombatFixtureAdmission")); Set(request, "Scenario", "cavalier-plan"); Set(admission, "request", request); Set(host, "fixtureAdmission", admission);
                Set(host, "plan", JObject.Parse("{\"steps\":[{\"id\":\"a\",\"done\":{}}],\"finish\":{}}")); Set(host, "planUnits", new Dictionary<string, UnitEntityData>()); Set(host, "planSelection", new[] { rider }); Set(host, "fixtureEvidence", new JObject());
                object mode = Activator.CreateInstance(probe, F, null, new object[] { true }, null); probe.GetMethod("DispatchTemporaryValueIfRequired", F).Invoke(mode, null); Set(host, "planMode", mode);
                int at = 10; object trace = Tracing(u => null, () => at); Set(host, "planTrace", trace); heldNow = true; dialogNow = pausedNow = false; pauseWrites.Clear(); var result = new JObject(); returned = new[] { rider };
                var flat = (IEnumerator)type.GetMethod("PlanFlatten", F).Invoke(null, new object[] { type.GetMethod("PlanPause", F).Invoke(host, new object[] { game, 5, result }), (Action)(() => { }) });
                for (int i = 0; i < 3; i++) flat.MoveNext(); bool inside = pausedNow && (bool)Get(host, "tacticianHoldPause");
                if (end == "") { while (flat.MoveNext()) at++; } else if (end == "lost custody") heldNow = false; else dialogNow = true;
                ((IDisposable)flat).Dispose(); type.GetMethod("PlanRelease", F).Invoke(host, null); bool first = (bool)type.GetMethod("SettlePlan", F).Invoke(host, null); bool turns = setting.CurrentValue;
                if (end == "") { Check(inside && !pausedNow && first && !turns && result["paused"] != null && !(bool)Get(host, "tacticianHoldPause"), "a pause that ends as planned lets the game go on, and the plan settles with its mode returned"); continue; }
                Check(inside && pausedNow && !pauseWrites.Contains(false) && !first && turns && !(bool)Get(host, "tacticianHoldPause") && (bool)((JObject)Get(host, "plan"))["modeHeld"] && (bool)((JObject)Get(host, "plan"))["stopHeld"] && (bool)((JObject)Get(host, "plan"))["diceReleased"],
                    end + " during a held pause: the game stays paused in its mode, the observers are gone and nothing is called settled");
                type.GetMethod("SettleChallengeFixture", F).Invoke(host, null); Check(pausedNow && !pauseWrites.Contains(false) && !(bool)((JObject)Get(host, "fixtureEvidence"))["cleanup"]["pauseRestored"], "nor does the last release of the fixture resume it after " + end + ": the pause is recorded as not returned");
                heldNow = true; dialogNow = false; type.GetMethod("ResumePlay", F).Invoke(host, null); Check((bool)type.GetMethod("SettlePlan", F).Invoke(host, null) && !setting.CurrentValue && !pausedNow, "with the way clear again, before the cleanup's time is over, play and mode are returned");
            }
        }
        finally { heldNow = true; dialogNow = false; shown.GetSetMethod(true).Invoke(null, new object[] { window }); }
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
            Numbers(); Selection(); Vocabulary(); try { Modes(harmony); } catch (Exception error) { Check(false, "the mode part ended: " + error); } try { Retraining(harmony, game); } catch (Exception error) { Check(false, "the retraining part ended: " + error); } try { Publication(harmony, game); } catch (Exception error) { Check(false, "the publication part ended: " + error); } try { Returning(harmony); } catch (Exception error) { Check(false, "the return part ended: " + error); } try { Stopping(harmony, game); } catch (Exception error) { Check(false, "the stopped part ended: " + error); } try { Casting(); } catch (Exception error) { Check(false, "the cast part ended: " + error); } try { Settlement(harmony); } catch (Exception error) { Check(false, "the settlement part ended: " + error); } try { Draining(harmony, game); } catch (Exception error) { Check(false, "the draining part ended: " + error); } try { Interrupted(harmony, game); } catch (Exception error) { Check(false, "the interrupted part ended: " + error); } try { Trace(); } catch (Exception error) { Check(false, "the trace part ended: " + error); }
        }
        finally { harmony.UnpatchAll("kmc.test.cavalier.plan"); gameType.GetField("s_Instance", F).SetValue(null, held); }
        Console.WriteLine("  Native plan engine probe: PASS=" + passed + " FAIL=" + failed);
        return failed == 0 && passed > 0 ? 0 : 1;
    }
}
