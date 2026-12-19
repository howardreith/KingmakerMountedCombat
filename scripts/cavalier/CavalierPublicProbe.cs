using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;

// Cavalier Sprint 08B: the public runs of the compiled product, played stage by stage on the genuine class list, the genuine level-up and the
// product's own offer. What only the running game has is stood in for by name below: the hire itself, the map, the window's rows, the pets, the
// passing of time, casting, mounting, saving and the cleanup scan. Nothing here shows that the game does its part.
public static partial class CavalierChassisProbe
{
    static readonly Dictionary<string, object> publicNow = new Dictionary<string, object>();
    static readonly List<UnitDescriptor> publicUnits = new List<UnitDescriptor>();
    static readonly Dictionary<UnitDescriptor, UnitEntityData> publicPets = new Dictionary<UnitDescriptor, UnitEntityData>();
    static Func<string, object[], object> publicAct;
    static bool PublicHas(string name) { object value; return publicNow.TryGetValue(name, out value) && value is bool && (bool)value; }

    static Type HostType { get { return K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost"); } }
    static Type Offer { get { return K("KingmakerMountedCombat.Diagnostics.CavalierPublicOffer"); } }
    // The runtime keeps the value of a read-only switch in the code it compiles, so each state is checked in a process of its own.
    static void PublicSwitch(bool on) { K("KingmakerMountedCombat.Integration.CavalierClassService").GetField("OfferedInOrdinaryPlay", F).SetValue(null, on); }

    static object PublicCall(object target, string method, params object[] args)
    {
        try { return target.GetType().GetMethods(F).Single(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(target, args); }
        catch (TargetInvocationException error) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw(); throw; }
    }

    // ---- Stand-ins. Each answers one product or game method by its name through publicAct.
    public static bool PublicStand(MethodBase __originalMethod, object __instance, object[] __args, ref object __result) { __result = publicAct(__originalMethod.Name, new[] { __instance }.Concat(__args).ToArray()); return false; }
    public static bool PublicStandVoid(MethodBase __originalMethod, object __instance, object[] __args) { publicAct(__originalMethod.Name, new[] { __instance }.Concat(__args).ToArray()); return false; }
    static void PublicStandIn(HarmonyLib.Harmony world, MethodInfo method)
    {
        if (method == null) throw new MissingMethodException("a stood in method");
        method = (MethodInfo)method.Module.ResolveMethod(method.MetadataToken);
        try { world.Patch(method, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(method.ReturnType == typeof(void) ? "PublicStandVoid" : "PublicStand", F))); }
        catch (Exception error) { Console.WriteLine("STAND " + method.DeclaringType.Name + "." + method.Name + ": " + error.Message); }
    }

    // The object name every record uses is the engine's; here it is the one the library was filled with.
    public static string PublicNameOf(UnityEngine.Object item) { string name; return names.TryGetValue(item, out name) ? name : item.GetType().Name; }
    static IEnumerable<HarmonyLib.CodeInstruction> PublicNames(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            var called = instruction.operand as MethodInfo;
            if (called != null && called.Name == "get_name" && called.DeclaringType == typeof(UnityEngine.Object)) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod("PublicNameOf", F); }
            yield return instruction;
        }
    }
    static void PublicNamed(HarmonyLib.Harmony world, Type type, Func<MethodInfo, bool> which)
    {
        var naming = typeof(UnityEngine.Object).GetMethod("get_name", F); var token = new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PublicNames", F));
        foreach (var part in new[] { type }.Concat(type.GetNestedTypes(F).Where(t => t.Name.Contains("<>c")))) foreach (var method in part.GetMethods(F | BindingFlags.DeclaredOnly).Where(m => !m.IsAbstract && !m.IsGenericMethodDefinition && which(m)))
            if (HarmonyLib.PatchProcessor.ReadMethodBody(method).Any(code => Equals(code.Value, naming))) world.Patch(method, null, null, token);
    }

    sealed class PublicLab : IDisposable
    {
        public readonly string Root = Path.Combine(Path.GetTempPath(), "kmc-public-" + Guid.NewGuid().ToString("N")), Run, Token = new string('a', 64); public FileStream Lock, Phase;
        public string Evidence { get { return Path.Combine(Root, "runtime-evidence", Run); } }
        string State { get { return Path.Combine(Root, "runtime-state"); } }
        public PublicLab(string run)
        {
            Run = run; foreach (string folder in new[] { Evidence, Path.Combine(State, "run-transactions"), Saves, Path.Combine(Root, "runtime-staging", "persistence-" + run, "Areas") }) Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(State, "run-transactions", run + ".json"), new JObject { { "runId", run }, { "token", Token }, { "mode", "no-save-v1" }, { "phase", "prepared" } }.ToString());
            var self = System.Diagnostics.Process.GetCurrentProcess();
            File.WriteAllText(Path.Combine(State, "cavalier-publication-authorization.json"), "{\"runId\":\"" + run + "\",\"token\":\"" + Token + "\",\"launcherProcessId\":" + self.Id + ",\"launcherStartedAtUtc\":\"" + self.StartTime.ToUniversalTime().ToString("o") + "\"}");
            HoldLock(); HoldPhase();
        }
        public string Saves { get { return Path.Combine(Root, "runtime-staging", "persistence-" + Run, "Saved Games"); } }
        public void HoldLock() { Lock = new FileStream(Path.Combine(State, "active-transaction.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        public void HoldPhase() { Phase = new FileStream(Path.Combine(State, "cavalier-publication-live.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read); }
        public void Dispose() { Lock.Dispose(); Phase.Dispose(); try { Directory.Delete(Root, true); } catch (IOException) { } }
    }

    // The host with the fields its constructor would make, a genuine request and a genuine save authority over the run's own root.
    static object PublicHost(PublicLab lab, string scenario, object service, object companions, JObject source)
    {
        object host = FormatterServices.GetUninitializedObject(HostType);
        foreach (var field in HostType.GetFields(BindingFlags.Instance | BindingFlags.NonPublic).Where(f => f.GetValue(host) == null && f.FieldType.GetConstructor(Type.EmptyTypes) != null &&
            (f.FieldType.Namespace == "Newtonsoft.Json.Linq" || f.FieldType.IsGenericType) && !f.Name.StartsWith("<") && f.IsInitOnly)) field.SetValue(host, Activator.CreateInstance(field.FieldType));
        Type requestType = K("KingmakerMountedCombat.Diagnostics.RuntimeRequest"); object request = Activator.CreateInstance(requestType);
        foreach (var pair in new Dictionary<string, object> { { "Scenario", scenario }, { "RunId", lab.Run }, { "EvidenceRoot", lab.Evidence }, { "TransactionToken", lab.Token } }) requestType.GetProperty(pair.Key).SetValue(request, pair.Value, null);
        if (source != null) requestType.GetProperty("CavalierCold").SetValue(request, source.ToObject(K("KingmakerMountedCombat.Diagnostics.CavalierColdSource")), null);
        Put(host, "request", request); Put(host, "logger", Recorder()); Put(host, "publicStepSince", -1.0); Put(host, "CavalierClass", service); Put(host, "horseCompanion", companions);
        Type runtime = K("KingmakerMountedCombat.Diagnostics.RuntimeSaveAuthorization"); object authorization = runtime.GetConstructors(F).First(c => !c.IsStatic && c.GetParameters().Length == 0).Invoke(null);
        Put(host, "saveAuthorization", authorization);
        Type scopes = K("KingmakerMountedCombat.Diagnostics.PersistenceSaveAuthorization"), entry = K("KingmakerMountedCombat.Diagnostics.PersistenceSaveEntry"); object scope; object isolation; string run = Path.GetDirectoryName(lab.Saves);
        if (source == null)
        {
            var leaves = Array.CreateInstance(entry, 1); object leaf = Activator.CreateInstance(entry); foreach (var pair in new Dictionary<string, object> { { "FileName", "Manual_1_KMC_CAV.zks" }, { "InternalName", "KMC_CAV" }, { "SaveType", "Manual" }, { "Area", new string('b', 32) }, { "Writable", true }, { "Campaign", "B" } }) SetMember(leaf, pair.Key, pair.Value);
            leaves.SetValue(leaf, 0); scope = Invoke(scopes, "ForIsolatedCampaign", run, lab.Run, leaves, 1); isolation = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Diagnostics.IsolatedCampaignIsolation")); Put(host, "createIsolation", isolation);
        }
        else
        {
            object manual = Get(Get(request, "CavalierCold"), "Manual");
            scope = scenario == "cavalier-removal" ? Invoke(scopes, "ForRemovalCleanup", run, lab.Run, manual) : Invoke(scopes, "ForIsolatedCampaignCold", run, lab.Run, Get(manual, "FileName"), Get(manual, "InternalName"), Get(manual, "Area"), Get(manual, "Sha256"), Get(manual, "GameId"), Get(manual, "GameName"), scenario == "cavalier-public-pre" ? "Auto" : "Manual");
            isolation = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Diagnostics.IsolatedCampaignColdIsolation")); Put(host, "coldIsolation", isolation);
            var saved = (SaveInfo)FormatterServices.GetUninitializedObject(typeof(SaveInfo)); SetMember(saved, "FolderName", Path.Combine(lab.Saves, (string)Get(manual, "FileName"))); Put(isolation, "Source", saved);
        }
        Put(isolation, "authority", scope); Put(isolation, "Ready", true);
        publicNow["lease"] = InvokeOn(authorization, "ActivateIsolatedCampaign", scope); publicNow["scope"] = scope;
        return host;
    }

    static object PublicCompanions(Natives n)
    {
        object companions = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService"));
        Put(companions, "horseUnit", n.HorseUnit); Put(companions, "ridingDogUnit", n.DogUnit); Put(companions, "levelRank", n.LevelRank); return companions;
    }

    // ---- The admission, whole and condition by condition.
    static void PublicAdmission(Natives n, object service)
    {
        Func<string, string, bool[], object> offer = (scenario, run, held) => Offer.GetConstructors(F).Single(c => !c.IsStatic).Invoke(new object[] { scenario, run, (Func<bool>)(() => held[0]), (Func<bool>)(() => held[1]), (Func<bool>)(() => { if (held.Length > 3) throw new IOException(); return held[2]; }) });
        Func<object, bool> admits = o => (bool)InvokeOn(o, "Admits"); Func<object, string> refusal = o => (string)InvokeOn(o, "Refusal");
        object whole = offer("cavalier-public-create", "cav08-public-create-01", new[] { true, true, true }); bool before = admits(whole); InvokeOn(whole, "Open"); bool during = admits(whole); InvokeOn(whole, "Close");
        Check(!before && during && !admits(whole), "08B the offer is admitted only between the stage that opens it and the one that closes it");
        var words = new[] { "not the private candidate", "isolated save root", "launcher" }; bool each = true;
        for (int i = 0; i < 3; i++) { var held = new[] { true, true, true }; object one = offer("cavalier-public-create", "cav08-public-create-01", held); InvokeOn(one, "Open"); held[i] = false; each &= !admits(one) && refusal(one).Contains(words[i]); held[i] = true; each &= admits(one); }
        Check(each, "08B losing the switch, the isolated saves or the launcher ends it at the next question, and names which");
        object unreadable = offer("cavalier-public-create", "cav08-public-create-01", new[] { true, true, true, true }); InvokeOn(unreadable, "Open"); Check(!admits(unreadable) && refusal(unreadable).Contains("could not be read"), "08B a condition that cannot be read is a missing one");
        var strangers = new[] { new[] { "cavalier-public-create", "cav08-public-create-03" }, new[] { "cavalier-public-create", "cav08-public-cold-01" }, new[] { "cavalier-public-create", "" }, new[] { "cavalier-isolated-create", "cav08-public-create-01" }, new[] { "mod-load-smoke", "cav08-public-create-01" }, new[] { null, (string)null }, new[] { "Cavalier-Public-Create", "cav08-public-create-01" } };
        Check(strangers.All(s => { object one = offer(s[0], s[1], new[] { true, true, true }); InvokeOn(one, "Open"); return !admits(one) && refusal(one).Contains("not declared"); }), "08B no other scenario, run id or spelling gets it");

        // The one write of the removal run belongs to that run, the Manual of a public campaign, and the preparation's own name.
        using (var lab = new PublicLab("cav08-removal-01")) using (var cold = new PublicLab("cav08-public-cold-01"))
        {
            Type scopes = K("KingmakerMountedCombat.Diagnostics.PersistenceSaveAuthorization"), kind = K("KingmakerMountedCombat.Diagnostics.RuntimeSaveDescriptor"); Func<PublicLab, string, object> manual = (at, leaf) => { string path = Path.Combine(at.Saves, leaf); foreach (string old in Directory.GetFiles(at.Saves)) File.Delete(old); File.WriteAllText(path, "x");
                return new JObject { { "FileName", leaf }, { "InternalName", "KMC_CAV" }, { "Sha256", PublicHash(path) }, { "Length", 1 }, { "GameId", "9f8b9852-3134-4548-b4f4-0b1626d539d4" }, { "GameName", "Baron" }, { "Area", "c49315fe499f0e5468af6f19242499a2" } }.ToObject(kind); };
            Func<PublicLab, string, string> make = (at, leaf) => { try { object scope = Invoke(scopes, "ForRemovalCleanup", Path.GetDirectoryName(at.Saves), at.Run, manual(at, leaf)); return (string)Get(scope, "CheckpointLeaf") + "|" + Get(scope, "CheckpointName"); } catch (ArgumentException) { return "refused"; } };
            Check(make(lab, "Manual_1_KMC_CAV.zks") == "Manual_2_KMC_CLEANUP.zks|KMC_CLEANUP" && make(cold, "Manual_1_KMC_CAV.zks") == "refused" && make(lab, "Manual_9_OTHER.zks") == "refused", "08B only the removal run may write, only beside the Manual of a public campaign, and only the cleanup save");
        }

        // The host's own gate over real files, a real save authority and the real switch.
        using (var lab = new PublicLab("cav08-public-create-01"))
        {
            object host = PublicHost(lab, "cavalier-public-create", service, PublicCompanions(n), null); Put(host, "createStage", 0); var failures = new List<string>();
            Func<bool> admitted = () => (bool)Get(host, "AdmitsPublicOffer"); 
            if (!publicOn)
            {
                bool off = !(bool)InvokeOn(host, "PublicBegin", failures) && failures.Count == 1 && failures[0].Contains("not the private candidate"); InvokeOn(Get(host, "publicOffer"), "Open");
                Check(off && !admitted() && !(bool)((JObject)Get(host, "publicEvidence"))["switchOn"], "08B without the switch commit the run ends in its first stage with that reason, and nothing is admitted even then: " + failures.FirstOrDefault()); return;
            }
            lab.Lock.Dispose(); bool idle = !(bool)InvokeOn(host, "PublicBegin", failures) && failures.Single().Contains("guarded runtime transaction"); lab.HoldLock();
            Put(host, "publicOffer", null); failures.Clear(); bool begun = (bool)InvokeOn(host, "PublicBegin", failures); begun &= failures.Count == 0 && !admitted(); InvokeOn(Get(host, "publicOffer"), "Open");
            Check(idle && begun && admitted(), "08B with the switch it begins only under the launcher's live transaction, and admits nothing before its stage opens the offer");
            Put(host, "publicClassesBefore", new BlueprintCharacterClass[0]); Func<string> lost = () => { failures.Clear(); bool stands = (bool)InvokeOn(host, "PublicStands", service, failures); return stands ? null : failures.Single(); };
            bool stood = lost() == null; lab.Lock.Dispose(); string noLock = lost(); bool a = !admitted(); lab.HoldLock(); lab.Phase.Dispose(); string noPhase = lost(); bool b = !admitted(); lab.HoldPhase();
            publicNow["savePath"] = @"C:\Users\owner\Saved Games"; string elsewhere = lost(); bool c = !admitted(); publicNow["savePath"] = null; publicNow["unbound"] = true; string unbound = lost(); bool d = !admitted(); publicNow["unbound"] = false;
            object isolation = Get(host, "createIsolation"); Put(isolation, "Ready", false); string unready = lost(); bool e = !admitted(); Put(isolation, "Ready", true);
            Check(stood && a && b && c && d && e && admitted() && new[] { noLock, noPhase }.All(x => x.Contains("launcher")) && new[] { elsewhere, unbound, unready }.All(x => x.Contains("isolated")),
                "08B the host asks the real lock, launch phase, save path and save authority before every step: each, lost, ends the offer and the run");
            Put(host, "publicClassesBefore", null); Put(host, "publicOffer", null);
        }
        var other = new PublicLab("cav08-public-create-01"); using (other) { object host = PublicHost(other, "cavalier-isolated-create", service, PublicCompanions(n), null); Check((bool)InvokeOn(host, "PublicBegin", new List<string>()) && Get(host, "publicOffer") == null && !(bool)Get(host, "AdmitsPublicOffer"), "08B an older scenario passes the gate untouched and has no offer, switch on or off"); }
    }

    // ---- The stages. One call is one frame: the host first, then the offer, as the composition root does.
    static object PublicStartRun(PublicLab lab, string scenario, Natives n, object service, JObject source)
    {
        foreach (string key in new[] { "completed", "unbound", "savePath", "lateClick", "windowShut", "seconds" }) publicNow.Remove(key);
        publicUnits.Clear(); publicPets.Clear(); Withdraw(service); object host = PublicHost(lab, scenario, service, PublicCompanions(n), source); publicNow["host"] = host; publicNow["lab"] = lab;
        if (!(bool)InvokeOn(host, "PublicBegin", new List<string>())) throw new InvalidOperationException("not begun"); return host;
    }
    static UnitEntityData PublicPet(Natives n, UnitDescriptor owner)
    {
        var graph = publicNow["graph"]; var bonds = new[] { "BondHorse", "BondRidingDog" }.Where(b => owner.Progression.Features.HasFact((BlueprintFeature)Get(graph, b))).ToArray(); if (bonds.Length != 1) { publicPets.Remove(owner); return null; }
        UnitEntityData pet; if (publicPets.TryGetValue(owner, out pet)) { SetMember(pet.Descriptor.Progression, "CharacterLevel", owner.Progression.CharacterLevel + 1); return pet; }
        var beast = CatalogUnit(n.Human, owner.Unit.UniqueId + "-pet"); Put(beast, "Blueprint", bonds[0] == "BondHorse" ? n.HorseUnit : n.DogUnit); Put(beast, "Master", Ref(owner.Unit, owner.Unit.UniqueId)); publicPets[owner] = beast.Unit; return PublicPet(n, owner);
    }

    static JObject PublicCreated(Natives n, object service, string scenario, string[] mods, Action<object> between, Action<object, JObject> judge)
    {
        using (var lab = new PublicLab(scenario == "cavalier-public-base" ? "cav08-public-base-01" : "cav08-public-create-01"))
        {
            object host = PublicStartRun(lab, scenario, n, service, null); PublicMods(mods); Put(host, "createControlBefore", PublicActs(n, "CreateControlFacts", null)); publicNow["main"] = PublicMain(n);
            Put(host, "createStage", 40); int guard = 0;
            while (!PublicHas("completed") && guard++ < 1200)
            {
                int stage = (int)Get(host, "createStage");
                if (stage == 7) { InvokeOn(host, "PublicBeforeSave", publicNow["graph"]); InvokeOn(host, "CreateStage", 60); }
                // The product's own update over the stages the run shares with the older ones is not entered here.
                var failures = (List<string>)Get(host, "createFailures"); if (between != null) between(host);
                if (failures.Count != 0 || !(bool)InvokeOn(host, "PublicStands", service, failures)) { InvokeOn(host, "PublicFinish", service, failures, Get(host, "createEvidence")); break; }
                Put(host, "elapsedSeconds", (double)Get(host, "elapsedSeconds") + 0.05);
                PublicStepSeen(host);
                try { PublicCall(host, "UpdateCavalierPublicCreate", service, Game.Instance); } catch (Exception error) { if (Environment.GetEnvironmentVariable("KMC_PROBE_TRACE") != null) Console.WriteLine(error); failures.Add(error.GetType().Name + ": " + error.Message); }
                if ((bool)Get(host, "AdmitsPublicOffer")) CatalogOffer(service);
            }
            var evidence = (JObject)((JObject)Get(host, "publicEvidence")).DeepClone(); evidence["failures"] = new JArray(((List<string>)Get(host, "createFailures")).ToArray()); evidence["passes"] = (int)Get(host, "createPasses"); evidence["stage"] = (int)Get(host, "createStage");
            if (judge != null) judge(host, evidence); return evidence;
        }
    }

    static void PublicMods(string[] ids)
    {
        Type manager = Assembly.Load(kmc.GetReferencedAssemblies().Single(a => a.Name == "UnityModManager")).GetType("UnityModManagerNet.UnityModManager", true), kind = manager.GetNestedType("ModEntry"), about = manager.GetNestedType("ModInfo");
        var entries = (IList)manager.GetField("modEntries", F).GetValue(null); entries.Clear();
        foreach (string id in ids) { object entry = FormatterServices.GetUninitializedObject(kind), info = FormatterServices.GetUninitializedObject(about); about.GetField("Id").SetValue(info, id); kind.GetField("Info").SetValue(entry, info); kind.GetField("mActive", F).SetValue(entry, true); kind.GetField("Enabled").SetValue(entry, true); entries.Add(entry); }
    }
    static UnitEntityData PublicMain(Natives n) { var main = CatalogUnit(n.Human, "main").Unit; Put(Game.Instance.Player, "m_MainCharacter", Ref(main, "main")); Put(Game.Instance.Player, "PartyCharacters", new List<UnitReference> { (UnitReference)Ref(main, "main") }); return main; }

    public static JObject PublicSample, PublicBase, PublicColdSample, PublicRemovalSample, PublicOlderSample;
    static bool publicOn;
    public static int RunPublic(Assembly product, string[] prior, bool on)
    {
        publicOn = on; kmc = product; PublicSwitch(on);
        publicCases = PublicCases; try { return RunCatalog(product, null, prior); } finally { publicCases = null; }
    }

    static void PublicCases(Natives n, object service, object graph)
    {
        CatalogFighter(n); current = n; publicNow.Clear(); publicNow["graph"] = graph; n.Add("0a5d473ead98b0646b94495af250fdc4", n.Human); n.Human.RaceId = Race.Human; n.Halfling.RaceId = Race.Halfling;
        foreach (var known in new Dictionary<string, BlueprintScriptableObject> { { "4016c7db400ab721ff125aef9e65e202", n.HorseUnit }, { "b7a14f25d3c94e0d8e6f1a2c5d90e431", n.DogUnit }, { "ba34257984f4c41408ce1dc2004e342e", n.Wizard } }) Put(known.Value, "m_AssetGuid", known.Key);
        var world = new HarmonyLib.Harmony("probe.public"); Type host = HostType, steps = K("KingmakerMountedCombat.Diagnostics.CavalierPublicSteps"), build = K("KingmakerMountedCombat.Diagnostics.Sprint8Build"), facts = K("KingmakerMountedCombat.Diagnostics.Sprint8Facts"), isolation = K("KingmakerMountedCombat.Integration.NativePersistenceIsolation");
        var ui = Blank<Kingmaker.UI.UIAccess>(); var window = New<CharacterBuildController>("Window"); ui.CharacterBuildController = window; object heldUi = Game.Instance.UI; Put(Game.Instance, "UI", ui); publicNow["window"] = window;
        var opened = new PublicWindow(); Kingmaker.PubSubSystem.EventBus.Subscribe(opened); Put(Game.Instance.Player, "ExperienceRatePercent", 100); Put(Game.Instance, "SaveManager", Blank<SaveManager>()); var listed = catalogRoot.Progression.CharacterClasses;
        try
        {
            publicAct = (name, args) => PublicActs(n, name, args);
            foreach (string method in new[] { "PublicCloseBuilder", "PublicQuietLevels", "RestoreCreateAutoLevel", "CreateControlFacts", "PublicSettled", "FinishCavalierIsolatedCreate", "FinishCavalierIsolatedCold", "PublicUnits", "PublicSelect", "PublicClick", "PublicCast", "PublicLent", "PublicWards", "PublicMounted" }) PublicStandIn(world, host.GetMethod(method, F));
            foreach (string method in new[] { "StartHire", "StartRespec", "CommitOwnLevel", "BringToField" }) PublicStandIn(world, build.GetMethod(method, F));
            PublicStandIn(world, facts.GetMethod("Owner", F)); PublicStandIn(world, steps.GetMethod("Rows", F)); PublicStandIn(world, steps.GetMethod("Click", F)); PublicStandIn(world, isolation.GetMethod("IsExactAuthority", F)); PublicStandIn(world, isolation.GetMethod("get_HasPendingWrites", F));
            PublicStandIn(world, typeof(CharacterBuildController).GetMethod("Commit", F)); PublicStandIn(world, typeof(CharacterBuildController).GetMethod("SetClass", F));
            PublicStandIn(world, typeof(LevelUpController).GetMethod("Cancel", F)); PublicStandIn(world, typeof(SaveManager).GetMethod("get_SavePath", F)); PublicStandIn(world, typeof(UnitDescriptor).GetMethod("get_Pet", F)); PublicStandIn(world, K("KingmakerMountedCombat.Diagnostics.CavalierBenefitObservation").GetMethod("Observe", F));
            world.Patch(typeof(LevelUpState).GetConstructors(F).Single(x => !x.IsStatic), null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PublicFace", F)));
            PublicNamed(world, build, m => true); PublicNamed(world, steps, m => true); PublicNamed(world, host, m => m.Name.Contains("Public"));
            PublicStandIn(world, typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact).GetMethod("get_Name", F));
            PublicAdmission(n, service);
            if (!publicOn) return;
            PublicCreation(n, service, graph);
            PublicLoads(n, service, graph, world);
        }
        finally { Kingmaker.PubSubSystem.EventBus.Unsubscribe(opened); world.UnpatchAll("probe.public"); Put(Game.Instance, "UI", heldUi); catalogRoot.Progression.CharacterClasses = listed; }
        Check(reported.Count == 0, "no native or product fault was logged" + (reported.Count == 0 ? "" : ": " + reported[0]));
    }

    // Portrait, race, statistics, name and voice are chosen before the class and concern no run.
    public static void PublicFace(LevelUpState __instance)
    {
        foreach (string part in new[] { "Portrait", "Race", "RaceStat", "Gender", "Alignment", "Name", "Voice" }) SetMember(__instance, "CanSelect" + part, false); Put(__instance.StatsDistribution, "Available", false);
    }

    static object PublicActs(Natives n, string name, object[] args)
    {
        var window = (CharacterBuildController)publicNow["window"];
        switch (name)
        {
            case "CreateControlFacts": return new JObject { { "id", "main" }, { "cavalierLevel", 0 }, { "hasPet", false } };
            case "PublicSettled": return PublicPet(n, (UnitDescriptor)args[1]) != null;
            case "FinishCavalierIsolatedCreate": case "FinishCavalierIsolatedCold": publicNow["completed"] = true; return null;
            case "StartHire":
                var race = (BlueprintRace)Get(args[0], "Race"); var unit = PublicNew(race, "hire-" + publicUnits.Count); publicUnits.Add(unit); SetMember(args[0], "Hired", unit); PublicOpenSession(window, unit); return null;
            case "CommitOwnLevel": PublicLevel(args[0], (UnitDescriptor)args[1]); return null;
            case "Commit": typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(window.LevelUpController, new object[] { window.LevelUpController.Unit }); var built = window.LevelUpController.Unit; Put(window, "LevelUpController", null);
                if (built.Progression.Experience >= catalogRoot.Progression.XPTable.GetBonus(built.Progression.CharacterLevel + 1)) PublicOpenSession(window, built); return null;
            case "PublicQuietLevels": case "RestoreCreateAutoLevel": case "BringToField": return null;
            case "PublicCloseBuilder": Put(window, "LevelUpController", null); return null;
            case "Owner":
                var owner = (UnitDescriptor)args[2]; var pet = PublicPet(n, owner); int rank = owner.Progression.Features.GetRank(n.LevelRank);
                return new JObject { { "id", owner.Unit.UniqueId }, { "ownedPets", pet == null ? 0 : 1 }, { "rank", rank }, { "pet", pet == null ? null : new JObject { { "id", pet.UniqueId }, { "blueprint", pet.Blueprint.AssetGuid }, { "master", owner.Unit.UniqueId }, { "characterLevel", pet.Descriptor.Progression.CharacterLevel } } } };
            case "get_Pet": return PublicPet(n, (UnitDescriptor)args[0]);
            case "Observe": return new JArray();
            case "get_Name": return PublicNameOf((UnityEngine.Object)args[0]);
            case "IsExactAuthority": return !PublicHas("unbound") && ReferenceEquals(args[1], publicNow["scope"]);
            case "get_HasPendingWrites": return false;
            case "get_SavePath": object elsewhere; return publicNow.TryGetValue("savePath", out elsewhere) && elsewhere != null ? elsewhere : Get(publicNow["scope"], "Root");
            case "Rows":
                // Offered rows once the window is open; a row that outlived the offer stays in the hand that holds it.
                if (window.LevelUpController == null) return new CharBuildSelectorItem[0];
                return catalogRoot.Progression.CharacterClasses.Select(c => { var row = New<CharBuildSelectorItem>("row"); Put(row, "CharacterClass", c); return row; }).ToArray();
            case "Click": var clicked = ((CharBuildSelectorItem)args[1]).CharacterClass; if (PublicHas("lateClick") || (bool)Invoke(K("KingmakerMountedCombat.Integration.CavalierLevelSessions"), "Admits", new Kingmaker.UnitLogic.Class.LevelUp.Actions.SelectClass(clicked))) window.LevelUpController.SelectClass(clicked); return null;
            case "SetClass": window.LevelUpController.SelectClass((BlueprintCharacterClass)args[1]); return null;
            case "PublicUnits": return publicUnits.Select(u => u.Unit).Concat(publicPets.Values.Where(p => p != null)).Concat(publicNow.ContainsKey("main") ? new[] { (UnitEntityData)publicNow["main"] } : new UnitEntityData[0]).ToArray();
            default: return PublicRemovalActs(n, name, args);
        }
    }
    static UnitDescriptor PublicNew(BlueprintRace race, string id) { var unit = CatalogUnit(race, id); Put(unit.Progression, "m_Race", race); Put(unit.Progression, "Experience", 1000); Put(unit.Unit, "Commands", Blank<UnitCommands>()); return unit; }
    // The genuine level-up of this very character; its preview is a copy that took the same levels.
    static LevelUpController PublicSession(UnitDescriptor unit)
    {
        var graph = publicNow["graph"]; var had = unit.Progression; var orders = (IDictionary)Get(graph, "Orders"); object order = orders.Keys.Cast<object>().SingleOrDefault(o => had.Features.HasFact((BlueprintFeature)orders[o])); var taken = had.Classes.SingleOrDefault(); int level = had.CharacterLevel;
        var screen = CatalogScreen(() => { var copy = PublicNew(had.Race, unit.Unit.UniqueId); for (int i = 0; i < level; i++) CatalogAdvance(copy, taken.CharacterClass, "Order of the " + order, taken.Archetypes.SingleOrDefault()); return copy; }, LevelUpState.CharBuildMode.LevelUp);
        Put(screen, "Unit", unit); return screen;
    }
    static void PublicOpenSession(CharacterBuildController window, UnitDescriptor unit) { Put(window, "LevelUpController", PublicSession(unit)); Put(window, "Unit", unit); }
    public sealed class PublicWindow : Kingmaker.PubSubSystem.ILevelUpInitiateUIHandler
    {
        public void HandleLevelUpStart(UnitDescriptor unit, JToken unitJson, Action onSuccess, LevelUpState.CharBuildMode mode) { if (!PublicHas("windowShut")) PublicOpenSession((CharacterBuildController)publicNow["window"], unit); }
    }
    // One level by the product's own choices (Sprint8Build.Fill).
    static void PublicLevel(object build, UnitDescriptor unit)
    {
        var record = new JObject { { "mode", "LevelUp" }, { "nextLevel", unit.Progression.CharacterLevel + 1 } }; var screen = PublicSession(unit); InvokeOn(build, "Fill", screen, record); if (!screen.State.IsComplete()) throw new InvalidOperationException("the level is not complete");
        typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(screen, new object[] { unit }); ((JArray)Get(build, "Levels")).Add(record);
    }

    static readonly List<string> publicSteps = new List<string>();
    static string PublicStepNow(object host) { var steps = (IEnumerable)Get(host, "publicSteps"); foreach (object step in steps) return (string)Get(step, "Name"); return ""; }
    static void PublicStepSeen(object host) { string step = PublicStepNow(host); if (step.Length > 0 && (publicSteps.Count == 0 || publicSteps[publicSteps.Count - 1] != step)) publicSteps.Add(step); }

    // The launcher gives the run up at any one of its steps: the run ends there, with that reason, and the class is gone at once.
    static void PublicGivenUp(object graph, string title, Func<Action<object>, JObject> play)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); publicSteps.Clear(); play(null); var steps = publicSteps.ToArray(); var wrong = new List<string>(); int lost = 0;
        for (int at = 0; at < steps.Length; at++)
        {
            int seen = 0; bool done = false; string last = null; publicSteps.Clear();
            var evidence = play(host => { string now = PublicStepNow(host); if (now.Length > 0 && now != last) { last = now; seen++; } if (!done && seen == at + 1) { done = true; ((PublicLab)publicNow["lab"]).Phase.Dispose(); } });
            string failure = evidence["failures"].Count() == 1 ? (string)evidence["failures"][0] : evidence["failures"].ToString(Newtonsoft.Json.Formatting.None);
            if (done && failure.Contains("The public offer is lost: the launcher") && !catalogRoot.Progression.CharacterClasses.Contains(c) && publicSteps.Count <= at + 2) lost++; else wrong.Add(steps[at] + ": " + failure);
        }
        Check(steps.Length > 3 && lost == steps.Length && wrong.Count == 0, title + " given up by the launcher at any of its " + steps.Length + " steps ends there with that reason, and the class is gone" + (wrong.Count == 0 ? "" : ": " + string.Join(" / ", wrong.Take(3).ToArray())));
    }

    static void PublicCreation(Natives n, object service, object graph)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); string[] full = { "CallOfTheWild", "KingmakerGunslinger", "KingmakerMountedCombat", "ProperFlanking2" }; var list = catalogRoot.Progression.CharacterClasses.Where(x => !ReferenceEquals(x, c)).ToArray();
        PublicSample = PublicCreated(n, service, "cavalier-public-create", full, null, null);
        Check(PublicSample["failures"].Count() == 0 && (int)PublicSample["passes"] == 6 && catalogRoot.Progression.CharacterClasses.SequenceEqual(list), "08B PUB plays through: both hires, level 2, the class rows and the offer taken back: " + PublicSample["failures"].ToString(Newtonsoft.Json.Formatting.None) + " at " + PublicSample["step"]);
        PublicBase = PublicCreated(n, service, "cavalier-public-base", new[] { "KingmakerMountedCombat" }, null, null); Check(PublicBase["failures"].Count() == 0, "08B BASE plays through the same stages");
        var shut = PublicCreated(n, service, "cavalier-public-create", full, host => publicNow["windowShut"] = true, null); var late = PublicCreated(n, service, "cavalier-public-create", full, host => publicNow["lateClick"] = true, null);
        Check(shut["failures"].Count() == 0 && ((string)shut["classRows"]["problem"]).Contains("window rows") && late["failures"].Count() == 0 && (string)late["classRows"]["afterLateClick"] == c.AssetGuid, "08B a window that never opens, or a late row that still takes the class, costs no campaign and is on record: " + shut["classRows"]["problem"]);
        PublicGivenUp(graph, "08B PUB", between => PublicCreated(n, service, "cavalier-public-create", full, between, null));
    }
    // ---- A loaded campaign: the two characters as PUB left them, the copied save as a file, and the product's own steps after the load.
    static UnitDescriptor PublicGrown(Natives n, object graph, bool paw)
    {
        var unit = PublicNew(paw ? n.Halfling : n.Human, paw ? "hire-1" : "hire-0"); for (int i = 0; i < (paw ? 2 : 1); i++) CatalogAdvance(unit, (BlueprintCharacterClass)Get(graph, "Class"), "Order of the " + (paw ? "Paw" : "Sword"), paw ? (BlueprintArchetype)Get(graph, "Gendarme") : null);
        Put(unit.Progression, "Experience", paw ? 2000 : 1000); return unit;
    }
    static JObject PublicLoaded(Natives n, object service, object graph, string scenario, Action<object> between)
    {
        string run = scenario == "cavalier-removal" ? "cav08-removal-01" : scenario == "cavalier-public-pre" ? "cav08-public-pre-01" : "cav08-public-cold-01"; bool older = scenario == "cavalier-public-pre";
        using (var lab = new PublicLab(run))
        {
            string leaf = older ? "Auto_1.zks" : "Manual_1_KMC_CAV.zks"; File.WriteAllText(Path.Combine(lab.Saves, leaf), "saved by " + scenario); string sha = PublicHash(Path.Combine(lab.Saves, leaf));
            var source = new JObject { { "ProducerRunId", older ? "cavalier-create-ac9ecd65-live-1" : "cav08-public-create-01" }, { "MainId", "main" }, { "Manual", new JObject { { "FileName", leaf }, { "InternalName", older ? "Auto" : "KMC_CAV" }, { "Sha256", sha }, { "Length", 1 }, { "GameId", "9f8b9852-3134-4548-b4f4-0b1626d539d4" }, { "GameName", "Baron" }, { "Area", "c49315fe499f0e5468af6f19242499a2" } } } };
            if (!older) foreach (var id in new Dictionary<string, string> { { "OwnerId", "hire-0" }, { "PetId", "hire-0-pet" }, { "PawOwnerId", "hire-1" }, { "PawPetId", "hire-1-pet" } }) source[id.Key] = id.Value;
            object host = PublicStartRun(lab, scenario, n, service, source); PublicMods(new[] { "KingmakerMountedCombat" }); publicNow["main"] = PublicMain(n); Put(publicNow["scope"], "admittedNativeLoadRequests", 1); publicNow["saves"] = lab.Saves;
            if (!older) { publicUnits.Add(PublicGrown(n, graph, false)); publicUnits.Add(PublicGrown(n, graph, true)); }
            foreach (string key in new[] { "lent", "mounted", "switchedOff", "refuses", "accepts", "wardStays", "dirty" }) publicNow.Remove(key);
            object removal = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.MountedRemovalPreparation")); Put(host, "removal", removal); Put(host, "nativeControls", FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.NativeMountedControlService"))); publicNow["removal"] = removal; Put(removal, "memories", Activator.CreateInstance(removal.GetType().GetField("memories", F).FieldType)); Put(removal, "Status", "");
            var saves = new List<SaveInfo>(); publicNow["saveList"] = saves; var failures = (List<string>)Get(host, "coldFailures"); Put(host, "coldStageStarted", 0.0);
            while (!(bool)PublicCall(host, "PublicOffered", service, Get(host, "coldEvidence"))) { if (!(bool)Get(host, "AdmitsPublicOffer")) throw new InvalidOperationException("not admitted"); CatalogOffer(service); }
            try
            {
                PublicCall(host, "PublicColdSteps", Game.Instance, service);
                for (int frame = 0; frame < 5000; frame++)
                {
                    if (between != null) between(host);
                    if (failures.Count != 0 || !(bool)InvokeOn(host, "PublicStands", service, failures)) break;
                    Put(host, "elapsedSeconds", (double)Get(host, "elapsedSeconds") + 0.05); publicNow["seconds"] = Get(host, "elapsedSeconds");
                    PublicStepSeen(host); if ((bool)PublicCall(host, "PublicStepped")) break;
                    if ((bool)Get(host, "AdmitsPublicOffer") && !PublicHas("switchedOff")) CatalogOffer(service);
                }
            }
            catch (Exception error) { if (Environment.GetEnvironmentVariable("KMC_PROBE_TRACE") != null) Console.WriteLine(error); failures.Add(error.GetType().Name + ": " + error.Message); }
            InvokeOn(host, "PublicFinish", service, failures, Get(host, "coldEvidence"));
            var evidence = (JObject)((JObject)Get(host, "publicEvidence")).DeepClone(); evidence["failures"] = new JArray(failures.ToArray()); evidence["passes"] = (int)Get(host, "coldPasses"); evidence["inputSha256"] = sha; return evidence;
        }
    }
    static string PublicHash(string path) { using (var sha = System.Security.Cryptography.SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }

    static void PublicLoads(Natives n, object service, object graph, HarmonyLib.Harmony world)
    {
        Type removal = K("KingmakerMountedCombat.Integration.MountedRemovalPreparation");
        foreach (var method in new[] { removal.GetMethod("Begin", F), removal.GetMethod("Assess", F), removal.GetMethod("LoadedUnits", F), typeof(UnitEntityData).GetMethod("get_CharacterName", F), typeof(Game).GetMethod("set_IsPaused", F), typeof(UnitCommands).GetMethod("get_Empty", F), typeof(SaveManager).GetMethod("FindUnusedSaveNumber", F), typeof(SaveManager).GetMethod("GetEnumerator", F), K("KingmakerMountedCombat.Main").GetMethod("InvokeRegisteredToggleForAutomation", F) }) PublicStandIn(world, method);
        PublicNamed(world, removal, m => true);
        PublicColdSample = PublicLoaded(n, service, graph, "cavalier-public-cold", null);
        Check(PublicColdSample["failures"].Count() == 0 && (int)PublicColdSample["passes"] == 6, "08B PUB-COLD plays through: both characters back, level 2 from the public list, no file: " + PublicColdSample["failures"].ToString(Newtonsoft.Json.Formatting.None) + " at " + PublicColdSample["step"]);
        PublicOlderSample = PublicLoaded(n, service, graph, "cavalier-public-pre", null);
        Check(PublicOlderSample["failures"].Count() == 0 && (int)PublicOlderSample["passes"] == 4, "08B PRE plays through: an older campaign holds nothing of the mod: " + PublicOlderSample["failures"].ToString(Newtonsoft.Json.Formatting.None) + " at " + PublicOlderSample["step"]);
        PublicRemovalSample = PublicLoaded(n, service, graph, "cavalier-removal", null);
        Check(PublicRemovalSample["failures"].Count() == 0 && (int)PublicRemovalSample["passes"] == 9, "08B REM plays through: refused, open level, retrained, one cleanup save, switched off: " + PublicRemovalSample["failures"].ToString(Newtonsoft.Json.Formatting.None) + " at " + PublicRemovalSample["step"]);
        Check(new[] { "retrainedHuman", "retrainedHalfling" }.All(who => PublicRemovalSample["removal"][who].All(level => level["FighterFeatSelectionAvoidedOptions"] != null && level["FighterFeatSelectionAvoidedOptions"].Any(feat => (string)feat == "MountedCombatFeature"))), "08B the retraining never takes a feat of the mod, which would hold the removal up");
        foreach (string scenario in new[] { "cavalier-public-cold", "cavalier-removal" }) PublicGivenUp(graph, "08B " + scenario, between => PublicLoaded(n, service, graph, scenario, between));
        Action<string, string, string, bool> wrong = (what, key, at, files) => { var run = PublicLoaded(n, service, graph, "cavalier-removal", host => { if (key != null) publicNow[key] = true; }); var said = string.Join(" | ", run["failures"].Select(x => (string)x).ToArray());
            Check(run["failures"].Count() != 0 && (string)run["step"] == at && (run["removal"]["cleanup"] == null), "08B REM stops at \"" + at + "\" when " + what + ": " + said); };
        wrong("a ward never ends", "wardStays", "ward ends", false); wrong("the removal is accepted with Cavaliers in the party", "accepts", "refusal", true);
    }

    static object PublicRemovalActs(Natives n, string name, object[] args)
    {
        var graph = publicNow["graph"]; var main = ((UnitEntityData)publicNow["main"]).Descriptor; var toggle = (BlueprintActivatableAbility)n.ById[(string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", "Order.Paw.Ward.Toggle")]; object removal = publicNow.ContainsKey("removal") ? publicNow["removal"] : null; double now = publicNow.ContainsKey("seconds") ? (double)publicNow["seconds"] : 0;
        Func<bool> lent = () => { object since; return publicNow.TryGetValue("lent", out since) && since is double && (PublicHas("wardStays") || now - (double)since < 60); };
        switch (name)
        {
            case "get_CharacterName": return ((UnitEntityData)args[0]).UniqueId;
            case "set_IsPaused": return null;
            case "get_Empty": return true;
            case "LoadedUnits": return PublicActs(n, "PublicUnits", null);
            case "PublicCast": publicNow["lent"] = now; var cast = Blank<UnitUseAbility>(); Put(cast, "IsFinished", true); Put(cast, "IsActed", true); return cast;
            case "PublicLent": return lent();
            case "PublicWards": return lent() ? new JArray("main:CavalierPawWardWillBuff", "hire-0:CavalierPawWardWillBuff") : new JArray();
            case "PublicSelect":
                // The bar is drawn for the selected character only: the lent toggle comes, and what is gone leaves.
                var shown = ((UnitEntityData)args[args.Length - 1]).Descriptor; var slots = new MechanicActionBarSlot[14]; if (ReferenceEquals(shown, main) && lent()) { var ability = Blank<ActivatableAbility>(); Put(ability, "Blueprint", toggle); slots[6] = new MechanicActionBarSlotActivableAbility { ActivatableAbility = ability };
                    var placed = typeof(UnitUISettings).GetField("m_ActivatableAbilityAlreadyAutomaniclyAdded", F); var list = (IList)(placed.GetValue(shown.UISettings) ?? Activator.CreateInstance(placed.FieldType)); list.Add(toggle); placed.SetValue(shown.UISettings, list); }
                shown.UISettings.Slots = slots; return null;
            case "PublicClick": publicNow["mounted"] = !PublicHas("mounted"); return null;
            case "PublicMounted": return PublicHas("mounted");
            case "StartRespec":
                // The game's rebuild: the same character at level 0 with its experience, then the builder.
                var unit = (UnitDescriptor)args[1]; var fresh = PublicNew(unit.Progression.Race, unit.Unit.UniqueId); int experience = unit.Progression.Experience; foreach (var field in typeof(UnitDescriptor).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(f => f.Name != "UISettings" && f.Name != "<UISettings>k__BackingField")) field.SetValue(unit, field.GetValue(fresh));
                Put(unit.Progression, "Experience", experience); SetMember(args[0], "Hired", unit); PublicOpenSession((CharacterBuildController)publicNow["window"], unit); return null;
            case "InvokeRegisteredToggleForAutomation": if (!PublicHas("accepts") && (bool)Invoke(K("KingmakerMountedCombat.Integration.CavalierLevelSessions"), "Pending")) return false; Withdraw(Get(publicNow["host"], "CavalierClass")); publicNow["switchedOff"] = true; return true;
            case "FindUnusedSaveNumber": return 2;
            case "GetEnumerator": return ((IEnumerable<SaveInfo>)publicNow["saveList"]).GetEnumerator();
            case "Assess": case "Begin":
                Type assessment = K("KingmakerMountedCombat.Integration.RemovalAssessment"); object found = Activator.CreateInstance(assessment, true); var references = (List<string>)Get(found, "PermanentReferences"); references.AddRange((IEnumerable<string>)Invoke(removal.GetType(), "FindPermanentReferences", Game.Instance, Get(publicNow["host"], "horseCompanion")));
                if (references.Count != 0) ((List<string>)Get(found, "Reasons")).Add("This campaign still uses KMC content"); SetMember(removal, "LastAssessment", found); if (name == "Assess") return found;
                bool safe = references.Count == 0 || PublicHas("accepts"); Put(removal, "state", Enum.Parse(K("KingmakerMountedCombat.Integration.RemovalPreparationState"), safe ? "Ready" : "Refused")); SetMember(removal, "Status", safe ? "Prepared" : "Not prepared"); if (!safe) return false;
                string path = Path.Combine((string)publicNow["saves"], "Manual_2_KMC_CLEANUP.zks"); File.WriteAllText(path, "cleanup"); Put(publicNow["scope"], "admittedNativeWriteRequests", 1); SetMember(removal, "CleanupReferenceHits", new string[0]); SetMember(removal, "CleanupScannedMembers", 9); SetMember(removal, "CleanupSaveSha256", PublicHash(path));
                var saved = (SaveInfo)FormatterServices.GetUninitializedObject(typeof(SaveInfo)); SetMember(saved, "FolderName", path); saved.Name = "KMC_CLEANUP"; saved.GameId = "9f8b9852-3134-4548-b4f4-0b1626d539d4"; saved.GameName = "Baron"; ((List<SaveInfo>)publicNow["saveList"]).Add(saved); return true;
            default: throw new NotSupportedException(name);
        }
    }
}
