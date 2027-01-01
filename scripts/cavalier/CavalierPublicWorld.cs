using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic;
using Newtonsoft.Json.Linq;

// The game around a public run, frame by frame: the menu that calls back later, a load that takes a while, and a save whose file is written
// by a worker long after the request. The product's own update runs every stage; what it asks of the game is written down with its frame.
public static partial class CavalierChassisProbe
{
    // One load or save. The mod may hold a save back until running actions end (Held), and only while time goes on; then the loading process ends first, the worker writes from CommitFrom to CommitTo, the record is closed last.
    sealed class PublicJob { public int Held, At, Loading, CommitFrom, CommitTo, Closed; public Action Loaded, Written, Callback; }
    static PublicJob publicJob; static Action publicEnter; static int publicEnterIn, publicFrame;
    static readonly List<string> publicDone = new List<string>();
    static bool PublicWorldLoaded { get { return PublicHas("world"); } }
    // What a run does to the game or to a save. After the run has lost its right to go on, none of these may follow.
    static readonly HashSet<string> publicChanges = new HashSet<string> { "TryPrepare", "EnterGame", "LoadNewGame", "LoadGameFromMainMenu", "SaveGame", "Begin", "StartHire", "StartRespec", "CommitOwnLevel", "Commit", "SetClass", "Click", "BringToField", "PublicCast",
        "PublicClick", "PublicSelect", "PublicRaise", "PublicCloseBuilder", "PublicQuietLevels", "SetEnabled", "Cancel", "window", "ClickClassTab", "resume" };
    static void PublicDid(string what) { if (publicChanges.Contains(what)) publicDone.Add(publicFrame + ":" + what); }

    static readonly string PublicArea = "c49315fe499f0e5468af6f19242499a2";
    static BlueprintArea publicAreaNow;
    static object PublicWorldActs(Natives n, string name, object[] args)
    {
        switch (name)
        {
            case "EnableNativeSlotRotation": case "DisableNativeSlotRotation": return null;
            case "CavalierDialogShown": return PublicHas("dialog");
            case "CreateMenuIdle": return !PublicWorldLoaded && publicEnter == null && publicJob == null;
            case "IsLoadingProcessActive": case "get_IsLoadingInProcess": return publicJob != null && publicJob.Held == 0 && publicJob.At < publicJob.Loading;
            case "SaveWaits": return publicJob != null && publicJob.Held > 0;
            case "SaveCommitting": return publicJob != null && publicJob.At >= publicJob.CommitFrom && publicJob.At < publicJob.CommitTo;
            case "get_HasPendingWrites": return publicJob != null && publicJob.Written != null && publicJob.At < publicJob.Closed;
            case "get_CurrentlyLoadedArea": return PublicWorldLoaded ? publicAreaNow : null;
            case "get_CurrentMode": return ((Kingmaker.UI.LevelUp.CharacterBuildController)publicNow["window"]).LevelUpController != null || PublicHas("otherWindow") && publicNow.ContainsKey("host") && (int)Get(publicNow["host"], "createStage") == 60 && PublicStepNow(publicNow["host"]) == "" ? GameModeType.FullScreenUi : PublicHas("paused") ? GameModeType.Pause : GameModeType.Default;
            case "get_CutsceneLock": case "IsModeActive": return false;
            case "get_IsPaused": return PublicHas("paused");
            case "set_IsPaused": bool pause = (bool)args[1]; if (!pause && PublicHas("paused")) PublicDid("resume"); publicNow["paused"] = pause; return null;
            case "Resolve": object preset = Activator.CreateInstance(K("KingmakerMountedCombat.Diagnostics.NativeCampaignBootstrapPreset"), true); var authored = New<BlueprintAreaPreset>("Preset"); Put(authored, "m_AssetGuid", new string('e', 32)); SetMember(preset, "Preset", authored); SetMember(preset, "Area", PublicArea); SetMember(preset, "MakeAutosave", true); return preset;
            case "TryPrepare":
                if (PublicHas("enumerating")) { publicNow["enumerating"] = false; return false; }
                Put(args[0], "authority", publicNow["scope"]); Put(args[0], "Ready", true); if (publicNow.ContainsKey("source")) Put(args[0], "Source", publicNow["source"]); return true;
            case "EnterGame": publicEnter = (Action)args[1]; publicEnterIn = 3; return null;
            case "LoadNewGame":
                publicJob = new PublicJob { Loading = 12, CommitFrom = 12, CommitTo = 30, Closed = 32, Loaded = () => publicNow["world"] = true, Written = () => {
                    File.WriteAllText(Path.Combine(((PublicLab)publicNow["lab"]).Saves, "Auto_1.zks"), "first autosave"); Put(publicNow["scope"], "bootstrapGameId", "9f8b9852-3134-4548-b4f4-0b1626d539d4"); Put(publicNow["scope"], "admittedNativeWriteRequests", 1); } }; return null;
            case "LoadGameFromMainMenu": publicJob = new PublicJob { Loading = 12, Loaded = () => { publicNow["world"] = true; Put(publicNow["scope"], "admittedNativeLoadRequests", 1); } }; return null;
            case "IsSaveAllowed": return PublicWorldLoaded && publicJob == null;
            case "CreateNewSave": var made = PublicSaveInfo(null, (string)args[1]); return made;
            case "SaveGame": PublicWrite((SaveInfo)args[1], "Manual_1_KMC_CAV.zks", (Action)args[2], null); return null;
            default: throw new NotSupportedException(name);
        }
    }
    static SaveInfo PublicSaveInfo(string path, string name)
    {
        var saved = (SaveInfo)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(SaveInfo)); SetMember(saved, "FolderName", path); saved.Name = name; saved.GameId = "9f8b9852-3134-4548-b4f4-0b1626d539d4"; saved.GameName = "Baron"; saved.Area = publicAreaNow; return saved;
    }
    // The request returns at once; the worker's file is there only when its commit ends.
    static void PublicWrite(SaveInfo saved, string leaf, Action callback, Action settled)
    {
        int busy = PublicHas("slowWriter") ? 3400 : 60; publicJob = new PublicJob { Held = PublicHas("heldSave") ? 3400 : 0, Loading = 6, CommitFrom = 4, CommitTo = busy, Closed = busy + 3, Callback = callback, Written = () => {
            string path = Path.Combine(((PublicLab)publicNow["lab"]).Saves, leaf); File.WriteAllText(path, "saved " + leaf); SetMember(saved, "FolderName", path); ((List<SaveInfo>)publicNow["saveList"]).Add(saved);
            Put(publicNow["scope"], "admittedNativeWriteRequests", (int)Get(publicNow["scope"], "admittedNativeWriteRequests") + 1); if (settled != null) settled(); } };
    }
    // What the game does between two updates of the mod.
    static void PublicTick()
    {
        if (publicEnter != null && --publicEnterIn <= 0) { var enter = publicEnter; publicEnter = null; if (PublicHas("loseAtCallback")) ((PublicLab)publicNow["lab"]).Phase.Dispose(); enter(); }
        var job = publicJob; if (job == null) return;
        if (job.Held > 0) { if (!PublicHas("paused")) job.Held--; return; }
        job.At++;
        if (job.At == job.Loading) { if (job.Loaded != null) job.Loaded(); if (job.Callback != null) job.Callback(); }
        if (job.At == job.CommitTo && job.Written != null) job.Written();
        if (job.At >= Math.Max(job.Loading, job.Closed) && ReferenceEquals(job, publicJob)) publicJob = null;
    }
    static bool PublicBusy { get { return publicEnter != null || publicJob != null; } }

    // The game's one loading process is an engine object: the updates of the run ask these instead.
    public static LoadingProcess PublicLoading() { return (LoadingProcess)publicNow["loading"]; }
    // Parts of other scenarios in the same methods, which only an engine can run.
    public static void PublicNoProbe(object host) { }
    public static bool PublicNoTarget(object host) { return false; }
    public static bool PublicNoCharge(object host, Game game) { throw new NotSupportedException("a Charge load"); }
    public static void PublicNoFixture(object host, Game game, object graph) { throw new NotSupportedException("a fixture"); }
    public static bool PublicSameObject(UnityEngine.Object left, UnityEngine.Object right) { return ReferenceEquals(left, right); }
    static IEnumerable<HarmonyLib.CodeInstruction> PublicEngine(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            var called = instruction.operand as MethodInfo; string to = called == null ? null : called.Name == "get_Instance" && called.DeclaringType == typeof(LoadingProcess) ? "PublicLoading" : called.Name == "op_Equality" && called.DeclaringType == typeof(UnityEngine.Object) ? "PublicSameObject" : called.DeclaringType != HostType ? null : called.Name == "CloseArmorProbe" ? "PublicNoProbe" : called.Name == "ObserveChargeLoad" ? "PublicNoCharge" : called.Name == "WaitForChallengeTargetCleanup" ? "PublicNoTarget" : called.Name == "UpdateChallengeFixture" ? "PublicNoFixture" : null;
            if (to != null) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod(to, F); }
            yield return instruction;
        }
    }

    static void PublicWorldStands(HarmonyLib.Harmony world)
    {
        Type host = HostType;
        foreach (string method in new[] { "CavalierDialogShown", "CreateMenuIdle", "IsLoadingProcessActive", "SaveWaits", "SaveCommitting" }) PublicStandIn(world, host.GetMethod(method, F));
        PublicStandIn(world, host.GetMethods(F).Single(m => m.Name == "Complete")); PublicStandIn(world, typeof(LoadingProcess).GetMethod("get_IsLoadingInProcess", F));
        foreach (string method in new[] { "get_CurrentlyLoadedArea", "get_CurrentMode", "get_CutsceneLock", "IsModeActive", "get_IsPaused", "set_IsPaused", "LoadGameFromMainMenu", "SaveGame" }) PublicStandIn(world, typeof(Game).GetMethod(method, F));
        PublicStandIn(world, typeof(Game).GetMethods(F).Single(m => m.Name == "LoadNewGame" && m.GetParameters().Length == 2)); PublicStandIn(world, typeof(Kingmaker.MainMenu).GetMethod("EnterGame", F));
        foreach (string method in new[] { "EnableNativeSlotRotation", "DisableNativeSlotRotation" }) PublicStandIn(world, K("KingmakerMountedCombat.Integration.NativePersistenceIsolation").GetMethod(method, F));
        PublicStandIn(world, typeof(SaveManager).GetMethod("IsSaveAllowed", F)); PublicStandIn(world, typeof(SaveManager).GetMethod("CreateNewSave", F)); PublicStandIn(world, typeof(SaveManager).GetMethod("GetEnumerator", F));
        PublicStandIn(world, K("KingmakerMountedCombat.Diagnostics.NativeCampaignBootstrap").GetMethod("Resolve", F));
        foreach (string isolation in new[] { "IsolatedCampaignIsolation", "IsolatedCampaignColdIsolation" }) PublicStandIn(world, K("KingmakerMountedCombat.Diagnostics." + isolation).GetMethod("TryPrepare", F));
        foreach (string method in new[] { "UpdateCavalierIsolatedCreate", "UpdateCavalierIsolatedCold", "FinishCavalierIsolatedCold" }) world.Patch(host.GetMethod(method, F), null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PublicEngine", F)));
        publicAreaNow = New<BlueprintArea>("Area"); Put(publicAreaNow, "m_AssetGuid", PublicArea); publicNow["loading"] = Blank<LoadingProcess>();
    }

    static bool PublicIsCreate(string scenario) { return scenario == "cavalier-public-create" || scenario == "cavalier-public-base"; }
    static string PublicStageNow(object host, string scenario)
    {
        string step = PublicStepNow(host); int stage = (int)Get(host, PublicIsCreate(scenario) ? "createStage" : "coldStage");
        return "stage " + stage + (step.Length > 0 ? " " + step : "") + (publicEnter != null ? " (menu)" : "") + (publicJob == null ? "" : publicJob.At < publicJob.Loading ? " (loading)" : publicJob.At < publicJob.CommitTo ? " (writing)" : " (closing)");
    }
    // The whole run: the product's update, then its offer, then the game.
    static void PublicPlay(object host, object service, string scenario, Action<object> between)
    {
        string update = PublicIsCreate(scenario) ? "UpdateCavalierIsolatedCreate" : "UpdateCavalierIsolatedCold"; publicFrame = 0; publicDone.Clear();
        while (!publicNow.ContainsKey("completed") && publicFrame < 9000)
        {
            publicFrame++; string at = PublicStageNow(host, scenario); if (publicSteps.Count == 0 || publicSteps[publicSteps.Count - 1] != at) publicSteps.Add(at);
            if (between != null) between(host);
            double now = (double)Get(host, "elapsedSeconds") + 0.05; Put(host, "elapsedSeconds", now); publicNow["seconds"] = now;
            if (publicNow.ContainsKey("root")) { PublicRootFrame(); PublicTick(); continue; }
            PublicCall(host, update);
            if ((bool)Get(host, "AdmitsPublicOffer") && !PublicHas("switchedOff")) CatalogOffer(service);
            PublicTick();
        }
    }

    // ---- The whole frame: the manager's update of the mod, the product's Main, its composition root with its own order, and only then the host.
    // Every service the root calls is stood in for and written down; the root, its failure path, the lifecycle sequence and the host are real.
    static readonly List<string> rootDid = new List<string>(); static string rootBreaks, rootHolds; static bool rootBreaksAlways, rootSuspends, rootCleaning, rootFile; static int rootHeld, rootBreakAt, rootSettled;
    static void RootWrote(string what) { rootDid.Add(publicFrame + ":" + what); }
    static bool RootKeeps() { if (rootHeld <= 0) return false; rootHeld--; return true; }
    static object RootActs(MethodBase method)
    {
        string name = method.DeclaringType.Name + "." + method.Name; Type gives = ((MethodInfo)method).ReturnType;
        if (rootBreakAt > 0 && publicFrame > rootBreakAt || name == "MountedWorldService.UpdatePairs") RootWrote(name);
        if (name == rootBreaks && (rootBreaksAlways || rootBreakAt == publicFrame)) throw new InvalidOperationException("an update failed");
        if (name == "MountedPersistenceService.get_SaveSuspended") return rootSuspends || publicJob != null && publicJob.Written != null && publicJob.Held == 0 && publicJob.At < publicJob.CommitTo;
        // Three ways to keep the cleanup from its end: a pair that could not be released, the shield's stop, a pair held by its stick movement.
        if (method.Name == "Visit") { bool pairs = rootCleaning; rootCleaning = false; return pairs && rootHolds == "a pair" && RootKeeps() ? new Exception[] { new InvalidOperationException("the rider could not be released") } : new Exception[0]; }
        if (name == "MountedShieldService.Disable") return !(rootHolds == "the shield" && RootKeeps());
        if (name == "MountedWorldService.get_AnyContinuousDriveCleanupPending") return rootHolds == "the stick" && publicJob == null && RootKeeps();
        return gives == typeof(void) || !gives.IsValueType ? null : Activator.CreateInstance(gives);
    }
    public static bool RootStand(MethodBase __originalMethod, ref object __result) { __result = RootActs(__originalMethod); return false; }
    // A service switched on is not the same as one switched off.
    public static bool RootEnables(MethodBase __originalMethod, bool value) { if (value) RootWrote(__originalMethod.DeclaringType.Name + ".switched on"); RootActs(__originalMethod); return false; }
    public static bool RootStandVoid(MethodBase __originalMethod) { RootActs(__originalMethod); return false; }
    // Four services read the engine's keyboard and clock in their own bodies, which nothing outside the engine can even compile: their calls are left out.
    static readonly string[] rootInput = { "RemovalPreparationShortcut", "MountedCombatDefenseService", "MountSaddleService", "BardingAppearanceService" };
    static IEnumerable<HarmonyLib.CodeInstruction> RootWithoutInput(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions) { var called = instruction.operand as MethodInfo; if (called != null && rootInput.Contains(called.DeclaringType.Name)) { instruction.opcode = System.Reflection.Emit.OpCodes.Pop; instruction.operand = null; } yield return instruction; }
    }
    public static bool RootHost(object __instance) { if (!(bool)Get(__instance, "completed")) PublicCall(__instance, PublicIsCreate((string)Get(Get(__instance, "request"), "Scenario")) ? "UpdateCavalierIsolatedCreate" : "UpdateCavalierIsolatedCold"); return false; }
    public static bool RootNothing() { return false; }
    public static void RootCleans() { rootCleaning = true; RootWrote("cleanup"); }
    static bool rootQuits;
    static void RootQuit(Type main) { rootQuits = true; try { main.GetMethod("OnSessionStop", F).Invoke(null, new[] { publicNow["entry"] }); } finally { rootQuits = false; } }
    public static bool RootStops(ref bool __result) { if (!rootQuits) return true; RootWrote("session stop"); __result = false; return false; }
    static void PublicRootFrame() { var entry = publicNow["entry"]; try { K("KingmakerMountedCombat.Main").GetMethod("OnUpdate", F).Invoke(null, new[] { entry, (object)0.05f }); } catch (TargetInvocationException error) { throw new InvalidOperationException("the manager saw a failure", error.InnerException); } }
    static IEnumerable<MethodInfo> RootCalls(Type root, MethodInfo of)
    {
        foreach (var code in HarmonyLib.PatchProcessor.ReadMethodBody(of))
        {
            var called = code.Value as MethodInfo; if (called == null || called.DeclaringType.Assembly != kmc || called.DeclaringType.IsInterface || called.DeclaringType == root || called.DeclaringType.DeclaringType == root || called.DeclaringType == HostType || called.DeclaringType.Name == "MountedRuntimeMeasurement" || called.DeclaringType.Name == "ServiceLifecycleSequence" || called.DeclaringType.Name == "GuardedFailureCleanup") continue;
            if (called.DeclaringType.Name == "CavalierClassService" && called.Name != "Update") continue;
            yield return (MethodInfo)called.Module.ResolveMethod(called.MetadataToken);
        }
    }
    static void PublicRooted(Natives n, object service, object graph)
    {
        Type root = K("KingmakerMountedCombat.CompositionRoot"), boundary = root.GetNestedType("LifecycleBoundary", F), sequence = K("KingmakerMountedCombat.Domain.ServiceLifecycleSequence"), main = K("KingmakerMountedCombat.Main");
        var harmony = new HarmonyLib.Harmony("probe.root"); Func<string, HarmonyLib.HarmonyMethod> with = name => new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(name, F));
        try
        {
            var calls = new[] { "UpdateCore", "HandleUpdateFailure", "HandleGuardedFailure", "UpdateFailedGuardedRun", "StepGuardedCleanup" }.Select(name => root.GetMethod(name, F)).Concat(new[] { "VisitPairsForFailureCleanup", "get_LoadInFlight", "DisableShield", "SuspendShieldOffers", "ReleaseRetainedPendingReentry", "DropRetainedIntent", "StopRepair" }.Select(name => boundary.GetMethod(name, F))).SelectMany(method => RootCalls(root, method)).Distinct().ToArray();
            harmony.Patch(root.GetMethod("UpdateCore", F), null, null, with("RootWithoutInput")); foreach (var method in calls.Where(m => !rootInput.Contains(m.DeclaringType.Name))) harmony.Patch(method, with(method.Name == "set_Enabled" ? "RootEnables" : method.ReturnType == typeof(void) ? "RootStandVoid" : "RootStand"));
            harmony.Patch(HostType.GetMethod("Update", F, null, new[] { typeof(float) }, null), with("RootHost")); foreach (string seen in new[] { "ObserveStartupCallbackEntry", "ObserveStartupCallbackExit", "ObserveStartupPreHostStart", "ObserveStartupPreHostEnd" }) harmony.Patch(HostType.GetMethod(seen, F), with("RootNothing"));
            // The manager writes every failure to its log; thousands of the same one are no help here.
            harmony.Patch(Assembly.Load(kmc.GetReferencedAssemblies().Single(a => a.Name == "UnityModManager")).GetType("UnityModManagerNet.UnityModManager", true).GetNestedType("ModEntry").GetNestedType("ModLogger").GetMethod("LogException", new[] { typeof(string), typeof(Exception) }), with("RootNothing"));
            harmony.Patch(sequence.GetMethod("FailureCleanup", F), with("RootCleans")); var stops = with("RootStops"); stops.priority = 800; harmony.Patch(root.GetMethod("SetEnabled", F), stops); string[] mods = { "CallOfTheWild", "KingmakerGunslinger", "KingmakerMountedCombat", "ProperFlanking2" };
            Func<object, object> build = host =>
            {
                // As the manager loaded it: every service of the root there, and the mod on.
                object made = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(root); foreach (var field in root.GetFields(F).Where(f => !f.IsStatic && f.FieldType.IsClass && f.FieldType.Assembly == kmc)) field.SetValue(made, System.Runtime.Serialization.FormatterServices.GetUninitializedObject(field.FieldType));
                Put(made, "runtimeAutomation", host); Put(made, "logger", Get(publicNow["host"], "logger")); Put(made, "cavalierClass", service); Put(made, "movementTelemetry", null); foreach (string own in new[] { "lifecycleBoundaryInstance", "teardownStepsInstance" }) Put(made, own, null); SetMember(made, "IsEnabled", true); main.GetField("root", F).SetValue(null, made); publicNow["root"] = made;
                publicNow["entry"] = ((IList)Assembly.Load(kmc.GetReferencedAssemblies().Single(a => a.Name == "UnityModManager")).GetType("UnityModManagerNet.UnityModManager", true).GetField("modEntries", F).GetValue(null)).Cast<object>().Single(entry => (string)Get(Get(entry, "Info"), "Id") == "KingmakerMountedCombat");
                return made;
            };
            // One run whose update fails at a moment, in a service, once or in every frame; the cleanup is kept back that often.
            Func<string, string, string, bool, string, int, JObject> play = (scenario, moment, breaks, always, holds, kept) =>
            {
                rootDid.Clear(); rootBreaks = null; rootBreakAt = rootSettled = rootHeld = 0; rootFile = rootSuspends = rootCleaning = false; rootBreaksAlways = always; rootHolds = holds; object made = null; bool stopped = false;
                Action<object> between = host =>
                {
                    if (made == null) { made = build(host); if (moment == "held" || moment == "a quit") publicNow["heldSave"] = true; }
                    bool create = PublicIsCreate(scenario), writes = publicJob != null && publicJob.Written != null && PublicStageNow(host, scenario).Contains(create ? "stage 8" : "cleanup save");
                    bool now = moment == "first frame" || (moment == "held" || moment == "a quit" ? writes && publicJob.Held > 0 && publicJob.Held < 3390 : moment == "written" ? writes && publicJob.Held == 0 && publicJob.At > publicJob.CommitFrom + 5 && publicJob.At < publicJob.CommitTo : moment == "closed" ? writes && publicJob.At >= publicJob.CommitTo : PublicStageNow(host, scenario).Contains(create ? "human field" : "mounted"));
                    if (rootBreaks != null && publicJob == null && rootSettled == 0) { rootSettled = publicFrame; rootFile = File.Exists(Path.Combine(((PublicLab)publicNow["lab"]).Saves, create ? "Manual_1_KMC_CAV.zks" : "Manual_2_KMC_CLEANUP.zks")); }
                    if (moment == "a quit" && rootBreaks != null && !stopped && publicFrame > rootBreakAt + 3) { stopped = true; RootQuit(main); }
                    if (now && rootBreaks == null) { rootBreaks = breaks; rootBreakAt = publicFrame; rootHeld = kept; if (moment == "first frame" && Get(host, "publicOffer") != null) throw new InvalidOperationException("not the first frame"); }
                };
                return PublicIsCreate(scenario) ? PublicCreated(n, service, scenario, mods, between, null) : PublicLoaded(n, service, graph, scenario, between);
            };
            Func<string, int> first = what => rootDid.FindIndex(d => d.EndsWith(":" + what)), times = what => rootDid.Count(d => d.EndsWith(":" + what)); Func<int, int> frame = index => index < 0 ? -1 : int.Parse(rootDid[index].Split(':')[0]);
            Func<JObject, string> said = run => string.Join(" | ", run["failures"].Select(x => (string)x).ToArray()); Func<JObject, string> state = run => { var end = (JObject)(run["holder"] ?? run)["cleanup"]; return end == null ? "none" : end["state"] + " after " + end["attempts"]; };
            // From the failure on only what ends the save and the cleanup: the save's own service, the removal's, the retries of pair cleanup, and the cleanup itself.
            string[] goOn = { "MountedPersistenceService.", "MountedRemovalPreparation.Update", "MountedWorldService.Visit", "MountedWorldService.get_AnyContinuousDriveCleanupPending", "MountedServiceTeardownSequence.RetryWhileDisabled", "MountedShieldService.Disable", "HorseCompanionBlueprintService.SuspendMountedShieldOffers", "HorseCompanionBlueprintService.OnServicesStopped", "MountedChargeMountService.set_Enabled", "CavalierChallengeService.", "cleanup", "result", "session stop" };
            // In the frame of the failure itself its cleanup may switch a service off, never on.
            Func<string> taken = () => rootDid.FirstOrDefault(d => { int at = int.Parse(d.Split(':')[0]); return at > rootBreakAt && !goOn.Any(g => d.Split(':')[1].StartsWith(g)) || at == rootBreakAt && d.EndsWith(".switched on"); });
            foreach (string scenario in new[] { "cavalier-public-create", "cavalier-removal" }) foreach (string moment in new[] { "first frame", "no save", "held", "written", "closed", "a quit" }) foreach (string breaks in new[] { "MountedPersistenceService.Update", "NativeMountedControlService.Update", "MountedWorldService.UpdatePairs" })
            {
                // The pairs, which are no more updated while a save is written, fail once; the others, before and behind the place of the old put-off cleanup, in every frame.
                bool once = breaks == "MountedWorldService.UpdatePairs"; if (once && (moment == "written" || moment == "first frame")) continue;
                var run = play(scenario, moment, breaks, !once, null, 0); int cleaned = first("cleanup"), ended = first("result"); bool saves = moment != "first frame" && moment != "no save"; string failures = said(run);
                Check(rootBreakAt > 0 && times("cleanup") == 1 && times("result") == 1 && cleaned < ended && (saves ? rootSettled > 0 && frame(cleaned) >= rootSettled && frame(ended) <= rootSettled + 1 && rootFile : frame(cleaned) == rootBreakAt && frame(ended) == rootBreakAt + 1) && taken() == null && !PublicHas("early") && (string)publicNow["completed"] == "FAIL" && failures.Contains("an update failed") && !failures.Contains("Not settled") &&
                    state(run) == "Succeeded after 1" && !(bool)Get(publicNow["root"], "IsEnabled") && times("session stop") == (moment == "a quit" ? 1 : 0),
                    "08B " + scenario + ", " + moment + ", " + breaks + " fails " + (once ? "once" : "in every frame") + ": the save is finished, the mod cleans up once, only then comes the one result, and no service is taken up again: failed " + rootBreakAt + ", saved " + rootSettled + ", cleanup " + frame(cleaned) + " (" + times("cleanup") + "), result " + frame(ended) + ", " + state(run) + (taken() == null ? "" : ", taken up " + taken()) + "; " + failures);
            }
            // A cleanup that does not get through is not over: it is tried again every half second, the result waits, and after 150 seconds it is named as failed.
            foreach (string scenario in new[] { "cavalier-public-create", "cavalier-removal" }) foreach (string moment in new[] { "no save", "held" }) foreach (string holds in new[] { "a pair", "the shield", "the stick" }) foreach (bool never in new[] { false, true })
            {
                if (never && moment == "held" && holds != "a pair") continue;
                var run = play(scenario, moment, "MountedWorldService.UpdatePairs", false, holds, never ? int.MaxValue : 4); int since = moment == "held" ? rootSettled : rootBreakAt, waited = frame(first("result")) - since, tries = times("cleanup"); string failures = said(run), named = holds == "a pair" ? "World update cleanup retained owners" : holds == "the shield" ? "waiting for the Mounted Shield stop" : "held by its stick movement";
                Check(times("result") == 1 && first("cleanup") < rootDid.FindIndex(d => d.EndsWith(":result")) && taken() == null && (string)publicNow["completed"] == "FAIL" && (never ?
                    waited >= 2990 && waited < 3020 && failures.Contains("did not succeed in 150 seconds") && failures.Contains(named) && state(run) == "Failed after " + tries && (holds == "the stick" ? tries == 0 : tries > 270 && tries < 310) && (bool)Get(publicNow["root"], "IsEnabled") :
                    tries == (holds == "the stick" ? 1 : 5) && waited > 0 && waited < 60 && !failures.Contains("did not succeed") && state(run) == "Succeeded after " + tries && !(bool)Get(publicNow["root"], "IsEnabled")),
                    "08B " + scenario + ", " + moment + ", the cleanup is kept back by " + holds + (never ? " for good: named as failed after 150 seconds" : " at first: the result waits until it is through") + ": " + tries + " tries, " + waited + " frames, " + state(run) + "; " + failures);
            }
            // No declared scenario: without a run, and in a run that drains no saves, the root handles a failure as it always did.
            foreach (string scenario in new[] { null, "cavalier-isolated-create" })
            {
                object other = null; if (scenario != null) { object request = Activator.CreateInstance(K("KingmakerMountedCombat.Diagnostics.RuntimeRequest")); SetMember(request, "Scenario", scenario); other = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(HostType); Put(other, "request", request); Put(other, "logger", Get(publicNow["host"], "logger")); Put(other, "completed", true); }
                Func<string, int, bool, object> begin = (holds, kept, always) => { rootDid.Clear(); publicFrame = 0; publicJob = null; rootBreaks = "NativeMountedControlService.Update"; rootBreakAt = 2; rootBreaksAlways = always; rootHolds = holds; rootHeld = kept; rootSuspends = rootCleaning = false; var made = build(other); if (always) rootBreaks = null; return made; };
                Action<int> frames = count => { for (int i = 0; i < count; i++) { publicFrame++; if (rootBreaksAlways && publicFrame == 2) rootBreaks = "NativeMountedControlService.Update"; PublicRootFrame(); } };
                Func<object, bool> on = made => (bool)Get(made, "IsEnabled"); Func<object, bool> waits = made => (bool)Get(made, "failureCleanupPending"); var seen = new List<string>(); Action<string, bool> cell = (what, holds) => { if (!holds) seen.Add(what + " (" + string.Join(",", rootDid.Where(d => d.EndsWith("cleanup")).ToArray()) + ")"); };
                var one = begin(null, 0, false); frames(1); bool none = (other == null || Get(other, "GuardedCleanup") == null) && times("cleanup") == 0 && on(one); frames(20); cell("cleanup at once, once", none && times("cleanup") == 1 && frame(first("cleanup")) == 2 && !on(one) && !waits(one));
                one = begin(null, 0, false); frames(1); rootSuspends = true; frames(10); bool put = times("cleanup") == 0 && waits(one) && on(one); rootSuspends = false; frames(5); cell("put off while a save is written, then once", put && times("cleanup") == 1 && frame(first("cleanup")) == 12 && !on(one) && !waits(one));
                one = begin(null, 0, true); frames(6); cell("again with every new failure", times("cleanup") == 5);
                one = begin("a pair", 1, false); frames(20); cell("a failed pair cleanup ends there, and the pairs go on", times("cleanup") == 1 && on(one) && !waits(one) && rootDid.Contains("20:MountedWorldService.UpdatePairs"));
                one = begin("the shield", 2, false); frames(20); cell("one that the shield holds back is put off and taken again, and once more after it is through", times("cleanup") == 4 && !on(one) && !waits(one));
                RootQuit(main); cell("a quit goes the ordinary way", times("session stop") == 1);
                Check(seen.Count == 0, "08B " + (scenario ?? "ordinary play") + " has no guarded cleanup and keeps the root's older handling: " + string.Join("; ", seen.ToArray()));
            }
        }
        finally { harmony.UnpatchAll("probe.root"); publicNow.Remove("root"); }
    }

    // Single faults, each at the place where it can do harm.
    static void PublicSafety(Natives n, object service, object graph)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); string[] mods = { "CallOfTheWild", "KingmakerGunslinger", "KingmakerMountedCombat", "ProperFlanking2" };
        Func<JObject, string> said = run => string.Join(" | ", run["failures"].Select(x => (string)x).ToArray()); Func<string, bool> did = what => publicDone.Any(d => d.EndsWith(":" + what)); Func<bool> failed = () => (string)publicNow["completed"] == "FAIL" && !PublicHas("early") && !catalogRoot.Progression.CharacterClasses.Contains(c);
        Func<string, Action<object>, JObject> play = (scenario, between) => PublicIsCreate(scenario) ? PublicCreated(n, service, scenario, mods, between, null) : PublicLoaded(n, service, graph, scenario, between);
        Func<string, string, Action, Action<object>> at = (scenario, place, act) => { bool done = false; return host => { if (!done && PublicStageNow(host, scenario).Contains(place)) { done = true; act(); } }; };

        var late = play("cavalier-public-create", host => publicNow["loseAtCallback"] = true); bool born = did("LoadNewGame"); bool a = failed(); var lateLoad = play("cavalier-public-cold", host => publicNow["loseAtCallback"] = true);
        Check(a && !born && said(late).Contains("Custody is lost before the new world") && failed() && !did("LoadGameFromMainMenu") && said(lateLoad).Contains("Custody is lost before the loaded world"), "08B the launcher gone in the very frame the menu calls back: no world is made and no save is loaded: " + said(late));
        foreach (string place in new[] { "(menu)", "(loading)" })
        {
            var taken = play("cavalier-public-pre", at("cavalier-public-pre", place, () => Withdraw(service))); Check(failed() && said(taken).Contains("The class was taken back while the run offers it"), "08B PRE: the class taken back and offered again during the wait " + place + " is seen, although the list at the end is clean: " + said(taken));
        }
        foreach (string scenario in new[] { "cavalier-public-create", "cavalier-removal" })
        {
            string place = PublicIsCreate(scenario) ? "stage 8 (writing)" : "cleanup save (writing)", leaf = PublicIsCreate(scenario) ? "Manual_1_KMC_CAV.zks" : "Manual_2_KMC_CLEANUP.zks"; int asked = 0; bool before = false, there = false;
            var run = play(scenario, host => { at(scenario, "", () => { })(host); if (asked == 0 && PublicStageNow(host, scenario).Contains(place)) { asked = publicFrame; before = File.Exists(Path.Combine(((PublicLab)publicNow["lab"]).Saves, leaf)); PublicCall(host, "Abort", new InvalidOperationException("an update failed")); } if (asked != 0) there = File.Exists(Path.Combine(((PublicLab)publicNow["lab"]).Saves, leaf)); });
            Check(asked != 0 && !before && there && failed() && publicFrame > asked + 20 && said(run).Contains("an update failed"), "08B " + scenario + " aborted while its save is being written: the file is finished first, then comes the failed result, " + (publicFrame - asked) + " frames later: " + said(run));
        }
        // The same while the mod still holds the save back: nothing is loading or written then, a paused world would never let it go, and the 170
        // seconds here are longer than the limit for what only has to be cleared away.
        foreach (string scenario in new[] { "cavalier-public-create", "cavalier-removal" })
        {
            string leaf = PublicIsCreate(scenario) ? "Manual_1_KMC_CAV.zks" : "Manual_2_KMC_CLEANUP.zks"; int asked = 0; bool paused = false, before = false, there = false;
            var run = play(scenario, host => { publicNow["heldSave"] = true; string path = Path.Combine(((PublicLab)publicNow["lab"]).Saves, leaf); if (asked == 0 && publicJob != null && publicJob.Written != null && publicJob.Held > 0 && publicJob.Held < 3390 && PublicStageNow(host, scenario).Contains(PublicIsCreate(scenario) ? "stage 8" : "cleanup save")) { asked = publicFrame; paused = PublicHas("paused"); before = File.Exists(path); PublicCall(host, "Abort", new InvalidOperationException("an update failed")); } if (asked != 0) there = File.Exists(path); });
            Check(asked != 0 && !paused && !before && there && failed() && publicFrame > asked + 3390 && said(run).Contains("an update failed") && !said(run).Contains("Not settled"), "08B " + scenario + " aborted while the mod still holds its save back: the world goes on, the save is written and settled, then comes the failed result, " + (publicFrame - asked) + " frames later: " + said(run));
        }
        // 3400 frames are 170 seconds: the worker alone outlasts the 150 the rest may take, and the write is closed after that.
        bool slowLost = false; var slow = play("cavalier-public-create", host => { publicNow["slowWriter"] = true; if (!slowLost && PublicStageNow(host, "cavalier-public-create").Contains("stage 8 (writing)")) { slowLost = true; ((PublicLab)publicNow["lab"]).Phase.Dispose(); } });
        Check(slowLost && failed() && !said(slow).Contains("Not settled"), "08B a writer that takes longer than the limit for the rest is waited for, and the rest still gets its own time: " + said(slow));
        foreach (string scenario in new[] { "cavalier-public-create", "cavalier-plan" }) PublicDrainTime(n, service, scenario);
        var human = play("cavalier-removal", host => publicNow["badRespec"] = true); Check(failed() && !Directory.Exists(((PublicLab)publicNow["lab"]).Saves) && publicDone.Count(d => d.EndsWith(":Begin")) == 1 && (string)human["step"] == "acceptance" && said(human).Contains("both are retrained") && human["removal"]["acceptance"] == null,
            "08B REM with a retraining that ended at the wrong level asks for no cleanup save: " + said(human));
        var stuck = play("cavalier-public-cold", host => publicNow["levelStuck"] = true); Check(failed() && said(stuck).Contains("Automatic level-up could not be restored"), "08B PUB-COLD fails when the automatic level-up setting cannot be given back: " + said(stuck));
    }

    public static bool PublicQuick;
    // The second limit of the shared wait, on the product's own method and a clock that can jump: for a public run and for a native plan.
    static void PublicDrainTime(Natives n, object service, string scenario)
    {
        using (var lab = new PublicLab("cav08-public-create-01"))
        {
            Func<object> start = () => { object host = PublicStartRun(lab, "cavalier-public-create", n, service, null); if (scenario == "cavalier-plan") SetMember(Get(host, "request"), "Scenario", scenario); else InvokeOn(host, "PublicBegin", new List<string>()); return host; };
            Func<object, double, int, string> ask = (host, seconds, at) => { Put(host, "elapsedSeconds", seconds); publicJob = at < 0 ? null : new PublicJob { At = at, Loading = 0, CommitFrom = 0, CommitTo = 10, Closed = 100, Written = () => { } }; var failures = new List<string>();
                bool waits = (bool)InvokeOn(host, "SavesDraining", service, failures, new JObject()); return (waits ? "waits" : "ends") + (failures.Count == 0 ? "" : " " + failures[0]) + ((bool)Get(host, "OnlyFinish") || !waits ? "" : " open"); };
            const int busy = 5, left = 50, none = -1; string title = "08B the shared wait of " + scenario;
            object one = start(); var jump = new[] { ask(one, 0, busy), ask(one, 400, left), ask(one, 549.9, left), ask(one, 550, left) };
            Check(jump[0] == "waits" && jump[1] == "waits" && jump[2] == "waits" && jump[3].StartsWith("ends Not settled 550 seconds"), title + ": after a gap of 400 seconds the rest still has its 150 seconds, and not a frame more: " + string.Join(" / ", jump));
            object two = start(); var again = new[] { ask(two, 0, left), ask(two, 149, left), ask(two, 149.5, busy), ask(two, 5000, busy), ask(two, 5001, left), ask(two, 5150.9, left), ask(two, 5151, left) };
            Check(again.Take(6).All(x => x == "waits") && again[6].StartsWith("ends Not settled"), title + ": work that starts again is waited for without a limit, and the rest gets its time anew: " + string.Join(" / ", again));
            object three = start(); var never = new[] { ask(three, 10, left), ask(three, 159.9, left), ask(three, 160, left), ask(three, 161, left) };
            Check(never[0] == "waits" && never[1] == "waits" && never[2].StartsWith("ends Not settled 150 seconds") && never[2].Contains("a save is not closed") && never[3] == "ends", title + ": a record that never clears ends after 150 seconds with a failure that names it, once: " + string.Join(" / ", never));
            object four = start(); var clears = new[] { ask(four, 0, busy), ask(four, 1, left), ask(four, 2, none), ask(four, 3, busy) };
            Check(clears[0] == "waits" && clears[1] == "waits" && clears[2] == "ends" && clears[3] == "ends", title + ": ends without a failure as soon as nothing is left: " + string.Join(" / ", clears)); publicJob = null;
            // An update that fails before the host, 160 seconds after the host's last frame, while only a record is left: it still has its whole time. A worker has no limit.
            Func<double, System.Diagnostics.Stopwatch> clock = seconds => { var watch = new System.Diagnostics.Stopwatch(); typeof(System.Diagnostics.Stopwatch).GetField("elapsed", F).SetValue(watch, (long)(seconds * System.Diagnostics.Stopwatch.Frequency)); return watch; };
            foreach (bool works in new[] { false, true })
            {
                object five = start(); if (scenario == "cavalier-plan") { Put(five, "coldEvidence", new JObject()); Put(five, "coldFailures", new List<string>()); } int at = works ? busy : left; publicJob = new PublicJob { At = at, Loading = 0, CommitFrom = 0, CommitTo = 10, Closed = 100, Written = () => { } };
                Put(five, "elapsedSeconds", 10.0); Put(five, "runtimeClock", clock(170)); publicNow.Remove("completed"); PublicCall(five, "Abort", new InvalidOperationException("before the host")); var said = new[] { ask(five, 170.1, at), ask(five, 319.9, at), ask(five, 320, at) };
                Check(!publicNow.ContainsKey("completed") && said[0] == "waits" && said[1] == "waits" && (works ? said[2] == "waits" : said[2].StartsWith("ends Not settled 150 seconds")), title + ": a failure before the host, long after its last frame, " + (works ? "waits for a worker without a limit" : "gives a record its whole 150 seconds") + ": " + string.Join(" / ", said));
            }
            publicJob = null;
        }
    }

    static void PublicLeaves(object graph, string title, string scenario, Func<Action<object>, JObject> play)
    {
        if (PublicQuick) { Check(false, title + " was not given up anywhere: this is not the whole test"); return; }
        PublicLosses(graph, title, scenario, "given up by the launcher", () => ((PublicLab)publicNow["lab"]).Phase.Dispose(), "the launcher's lock, launch phase", play);
        PublicLosses(graph, title, scenario, "stopped by a message box", () => publicNow["dialog"] = true, "dialog is shown", play);
    }

    // ---- A run that loses its right to go on, at every place it can be in.
    sealed class PublicLoss { public int Frame = -1; public bool Busy; }
    static void PublicLosses(object graph, string title, string scenario, string how, Action lose, string word, Func<Action<object>, JObject> play)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); publicSteps.Clear(); play(null); var places = publicSteps.Distinct().ToArray(); var wrong = new List<string>(); int waited = 0;
        foreach (string place in places)
        {
            var loss = new PublicLoss(); publicSteps.Clear();
            var evidence = play(host => { if (loss.Frame < 0 && PublicStageNow(host, scenario) == place && Get(host, "publicOffer") != null) { loss.Frame = publicFrame; loss.Busy = PublicBusy; lose(); } });
            if (loss.Frame < 0) continue;
            string failures = evidence["failures"].ToString(Newtonsoft.Json.Formatting.None); var after = publicDone.Where(d => int.Parse(d.Split(':')[0]) >= loss.Frame).ToArray();
            string bad = (string)publicNow["completed"] != "FAIL" ? "no failed result" : !failures.Contains(word) ? "another reason" : after.Length != 0 ? "went on with " + after[0] : catalogRoot.Progression.CharacterClasses.Contains(c) ? "the class is still offered" :
                PublicHas("early") ? "a result before the save or load had ended" : !PublicHas("held") && PublicWorldLoaded && !PublicHas("paused") && ((Kingmaker.UI.LevelUp.CharacterBuildController)publicNow["window"]).LevelUpController == null ? "the world goes on" : null;
            if (bad != null) wrong.Add(place + ": " + bad + " " + failures); if (loss.Busy) waited++;
        }
        Check(places.Length > 5 && waited > 0 && wrong.Count == 0, title + ", " + how + " at any of its " + places.Length + " places: nothing more is done, the class is gone, the world stands, and the result waits for the " + waited + " that were loading or saving" + (wrong.Count == 0 ? "" : ": " + wrong.Count + " wrong: " + string.Join(" / ", wrong.Take(4).ToArray())));
    }
}
