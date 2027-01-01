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
using Kingmaker.UnitLogic.Commands.Base;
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
    public static bool PublicStand(MethodBase __originalMethod, object __instance, object[] __args, ref object __result) { PublicDid(__originalMethod.Name); __result = publicAct(__originalMethod.Name, new[] { __instance }.Concat(__args).ToArray()); return false; }
    public static bool PublicStandVoid(MethodBase __originalMethod, object __instance, object[] __args) { PublicDid(__originalMethod.Name); publicAct(__originalMethod.Name, new[] { __instance }.Concat(__args).ToArray()); return false; }
    static void PublicStandIn(HarmonyLib.Harmony world, MethodInfo method)
    {
        if (method == null) throw new MissingMethodException("a stood in method");
        method = (MethodInfo)method.Module.ResolveMethod(method.MetadataToken);
        try { world.Patch(method, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(method.ReturnType == typeof(void) ? "PublicStandVoid" : "PublicStand", F))); }
        catch (Exception error) { Console.WriteLine("STAND " + method.DeclaringType.Name + "." + method.Name + ": " + error.Message); }
    }

    // The object name every record uses is the engine's; here it is the one the library was filled with.
    public static string PublicNameOf(UnityEngine.Object item) { string name; return names.TryGetValue(item, out name) ? name : item.GetType().Name; }
    // The engine frame clock is an internal call. Substitute at the caller so
    // that the desktop CLR never compiles the live window sampler.
    public static JObject PublicWindowState(CharacterBuildController window)
    {
        return (JObject)publicAct("WindowState", new object[] { null, window });
    }
    static IEnumerable<HarmonyLib.CodeInstruction> PublicNames(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            var called = instruction.operand as MethodInfo;
            if (called != null && called.Name == "get_name" && called.DeclaringType == typeof(UnityEngine.Object)) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod("PublicNameOf", F); }
            if (called != null && called.Name == "WindowState" && called.DeclaringType.Name == "CavalierPublicSteps")
                instruction.operand = typeof(CavalierChassisProbe).GetMethod("PublicWindowState", F);
            yield return instruction;
        }
    }
    static void PublicNamed(HarmonyLib.Harmony world, Type type, Func<MethodInfo, bool> which)
    {
        var naming = typeof(UnityEngine.Object).GetMethod("get_name", F); var token = new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PublicNames", F));
        foreach (var part in new[] { type }.Concat(type.GetNestedTypes(F).Where(t => t.Name.Contains("<>c")))) foreach (var method in part.GetMethods(F | BindingFlags.DeclaredOnly).Where(m => !m.IsAbstract && !m.IsGenericMethodDefinition && which(m)))
            if (HarmonyLib.PatchProcessor.ReadMethodBody(method).Any(code => Equals(code.Value, naming) || code.Value is MethodInfo && ((MethodInfo)code.Value).Name == "WindowState")) world.Patch(method, null, null, token);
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
        Put(host, "request", request); Put(host, "logger", Recorder()); Put(host, "publicStepSince", -1.0); Put(host, "CavalierClass", service); Put(host, "horseCompanion", companions); Put(host, "rangerHands", -1);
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
        Put(companions, "horseUnit", n.HorseUnit); Put(companions, "ridingDogUnit", n.DogUnit); Put(companions, "levelRank", n.LevelRank); Put(companions, "state", Enum.Parse(K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintState"), "Registered")); return companions;
    }

    // ---- The admission, whole and condition by condition.
    static void PublicAdmission(Natives n, object service)
    {
        Func<string, string, bool[], object> offer = (scenario, run, held) => Offer.GetConstructors(F).Single(c => !c.IsStatic).Invoke(new object[] { scenario, run, (Func<bool>)(() => held[0]), (Func<bool>)(() => held[1]), (Func<bool>)(() => { if (held.Length > 3) throw new IOException(); return held[2]; }) });
        Func<object, bool> admits = o => (bool)InvokeOn(o, "Admits"); Func<object, string> refusal = o => (string)InvokeOn(o, "Refusal");
        object whole = offer("cavalier-public-create", "cav08-public-create-01", new[] { true, true, true }); bool before = admits(whole); InvokeOn(whole, "Open"); bool during = admits(whole); InvokeOn(whole, "Close");
        Check(!before && during && !admits(whole), "08B the offer is admitted only between the stage that opens it and the one that closes it");
        object skills = offer("cavalier-public-create", "cav08-public-create-04", new[] { true, true, true }); InvokeOn(skills, "Open");
        Check(admits(skills), "08B the declared skill profile is a creation"); InvokeOn(skills, "Close");
        var words = new[] { "not the private candidate", "isolated save root", "launcher" }; bool each = true;
        for (int i = 0; i < 3; i++) { var held = new[] { true, true, true }; object one = offer("cavalier-public-create", "cav08-public-create-01", held); InvokeOn(one, "Open"); held[i] = false; each &= !admits(one) && refusal(one).Contains(words[i]); held[i] = true; each &= admits(one); }
        Check(each, "08B losing the switch, the isolated saves or the launcher ends it at the next question, and names which");
        object unreadable = offer("cavalier-public-create", "cav08-public-create-01", new[] { true, true, true, true }); InvokeOn(unreadable, "Open"); Check(!admits(unreadable) && refusal(unreadable).Contains("could not be read"), "08B a condition that cannot be read is a missing one");
        var strangers = new[] { new[] { "cavalier-public-base", "cav08-public-create-04" }, new[] { "cavalier-public-create", "CAV08-PUBLIC-CREATE-04" }, new[] { "cavalier-public-create", "cav08-public-create-03" }, new[] { "cavalier-public-create", "cav08-public-cold-01" }, new[] { "cavalier-public-create", "" }, new[] { "cavalier-isolated-create", "cav08-public-create-01" }, new[] { "mod-load-smoke", "cav08-public-create-01" }, new[] { null, (string)null }, new[] { "Cavalier-Public-Create", "cav08-public-create-01" } };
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
            Func<string> lost = () => { failures.Clear(); bool stands = (bool)InvokeOn(host, "PublicStands", service, failures); return stands ? null : failures.Single(); };
            bool stood = lost() == null; lab.Lock.Dispose(); string noLock = lost(); bool a = !admitted(); lab.HoldLock(); lab.Phase.Dispose(); string noPhase = lost(); bool b = !admitted(); lab.HoldPhase();
            publicNow["savePath"] = @"C:\Users\owner\Saved Games"; string elsewhere = lost(); bool c = !admitted(); publicNow["savePath"] = null; publicNow["unbound"] = true; string unbound = lost(); bool d = !admitted(); publicNow["unbound"] = false;
            object isolation = Get(host, "createIsolation"); Put(isolation, "Ready", false); string unready = lost(); bool e = !admitted(); Put(isolation, "Ready", true);
            Check(stood && a && b && c && d && e && admitted() && new[] { noLock, noPhase }.All(x => x.Contains("launcher")) && new[] { elsewhere, unbound, unready }.All(x => x.Contains("isolated")),
                "08B the host asks the real lock, launch phase, save path and save authority on every frame, also before anything is offered: each, lost, ends the run");
            Put(host, "publicClassesBefore", null); Put(host, "publicOffer", null);
        }
        var other = new PublicLab("cav08-public-create-01"); using (other) { object host = PublicHost(other, "cavalier-isolated-create", service, PublicCompanions(n), null); Check((bool)InvokeOn(host, "PublicBegin", new List<string>()) && Get(host, "publicOffer") == null && !(bool)Get(host, "AdmitsPublicOffer"), "08B an older scenario passes the gate untouched and has no offer, switch on or off"); }
    }

    // ---- The stages. One call is one frame: the host first, then the offer, as the composition root does.
    static object PublicStartRun(PublicLab lab, string scenario, Natives n, object service, JObject source)
    {
        foreach (string key in new[] { "noPhase", "noTab", "frozenFrame", "stillSettingUp", "disableRetained" }) publicNow.Remove(key);
        foreach (string key in new[] { "completed", "early", "unbound", "savePath", "lateClick", "windowShut", "seconds", "world", "paused", "dialog", "source", "lent", "mounted", "switchedOff", "refuses", "accepts", "wardStays", "dirty", "badRespec", "levelStuck", "loseAtCallback", "slowWriter", "heldSave", "stuckWindow", "otherWindow", "rowDisabled", "noFilling", "root", "mammoth", "stranger", "switchedOn", "removal" }) publicNow.Remove(key); publicNow["enumerating"] = true; publicJob = null; publicEnter = null; publicNow["saveList"] = new List<SaveInfo>(); Put(publicNow["window"], "LevelUpController", null);
        publicUnits.Clear(); publicPets.Clear(); Withdraw(service); object host = PublicHost(lab, scenario, service, PublicCompanions(n), source); publicNow["host"] = host; publicNow["lab"] = lab; publicNow["main"] = PublicMain(n); Put(host, "nativeControls", FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.NativeMountedControlService")));
        if (source == null) { Put(host, "createStageStarted", -1.0); Put(host, "createIsolation", null); } else { publicNow["source"] = Get(Get(host, "coldIsolation"), "Source"); Put(host, "coldIsolation", null); } return host;
    }
    static UnitEntityData PublicPet(Natives n, UnitDescriptor owner)
    {
        object strange; if (PublicHas("mammoth") && ReferenceEquals(((UnitEntityData)(publicNow.TryGetValue("stranger", out strange) ? strange : publicNow["main"])).Descriptor, owner)) { var wild = New<BlueprintUnit>("AnimalCompanionUnitMammoth"); Put(wild, "m_AssetGuid", "e7aa96d15a45238438ae4cfb476f6bb9"); var large = CatalogUnit(n.Human, "main-pet"); Put(large, "Blueprint", wild); Put(large, "Master", Ref(owner.Unit, owner.Unit.UniqueId)); return large.Unit; }
        var graph = publicNow["graph"]; var bonds = new[] { "BondHorse", "BondRidingDog" }.Where(b => owner.Progression.Features.HasFact((BlueprintFeature)Get(graph, b))).ToArray(); if (bonds.Length != 1) { publicPets.Remove(owner); return null; }
        UnitEntityData pet; if (publicPets.TryGetValue(owner, out pet)) { SetMember(pet.Descriptor.Progression, "CharacterLevel", owner.Progression.CharacterLevel + 1); return pet; }
        var beast = CatalogUnit(n.Human, owner.Unit.UniqueId + "-pet"); Put(beast, "Blueprint", bonds[0] == "BondHorse" ? n.HorseUnit : n.DogUnit); Put(beast, "Master", Ref(owner.Unit, owner.Unit.UniqueId)); publicPets[owner] = beast.Unit; return PublicPet(n, owner);
    }

    static JObject PublicEnded(object host, bool create)
    {
        var evidence = (JObject)((JObject)Get(host, "publicEvidence")).DeepClone(); evidence["failures"] = new JArray(((List<string>)Get(host, create ? "createFailures" : "coldFailures")).ToArray()); evidence["passes"] = (int)Get(host, create ? "createPasses" : "coldPasses"); evidence["stage"] = (int)Get(host, create ? "createStage" : "coldStage");
        // The record as the product itself wrote it around this, for the readers; only the place of the temporary lab is taken out.
        var holder = (JObject)((JObject)Get(host, create ? "createEvidence" : "coldEvidence")).DeepClone(); holder.Remove("public"); evidence["holder"] = JObject.Parse(holder.ToString().Replace(((PublicLab)publicNow["lab"]).Root.Replace("\\", "\\\\"), "LAB")); return evidence;
    }
    static JObject PublicCreated(Natives n, object service, string scenario, string[] mods, Action<object> between, Action<object, JObject> judge)
    {
        using (var lab = new PublicLab(scenario == "cavalier-public-base" ? "cav08-public-base-01" : "cav08-public-create-01"))
        {
            object host = PublicStartRun(lab, scenario, n, service, null); PublicMods(mods); PublicPlay(host, service, scenario, between); var evidence = PublicEnded(host, true);
            if (judge != null) judge(host, evidence); return evidence;
        }
    }

    static void PublicMods(string[] ids)
    {
        Type manager = Assembly.Load(kmc.GetReferencedAssemblies().Single(a => a.Name == "UnityModManager")).GetType("UnityModManagerNet.UnityModManager", true), kind = manager.GetNestedType("ModEntry"), about = manager.GetNestedType("ModInfo");
        var entries = (IList)manager.GetField("modEntries", F).GetValue(null); entries.Clear();
        foreach (string id in ids) { object entry = FormatterServices.GetUninitializedObject(kind), info = FormatterServices.GetUninitializedObject(about); about.GetField("Id").SetValue(info, id); about.GetField("AssemblyName").SetValue(info, id + ".dll"); kind.GetField("Info").SetValue(entry, info); kind.GetField("mActive", F).SetValue(entry, true); kind.GetField("Enabled").SetValue(entry, true); kind.GetField("mStarted", F).SetValue(entry, true); kind.GetField("mAssembly", F).SetValue(entry, kmc); entries.Add(entry); if (id == "KingmakerMountedCombat") PublicManaged(kind, entry, id); }
    }
    // The manager's own state machine over the product's registered answer; only the services behind that answer are stood in for.
    static void PublicManaged(Type kind, object entry, string id)
    {
        Type main = K("KingmakerMountedCombat.Main"); kind.GetField("Logger").SetValue(entry, Activator.CreateInstance(kind.GetNestedType("ModLogger"), id));
        var answer = kind.GetField("OnToggle"); answer.SetValue(entry, Delegate.CreateDelegate(answer.FieldType, main.GetMethod("OnToggle", F)));
        main.GetField("root", F).SetValue(null, FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.CompositionRoot")));
    }
    // The ward itself is stood in for, so the product's own reading of the world gets its buff and the lent toggle here, on the three who have them.
    // What the stand-ins have no facts for: the mounted controls, as the product's own policy leases them, and the ward with the toggle it lends.
    public static void PublicStanding(JObject __result)
    {
        Type policy = K("KingmakerMountedCombat.Domain.NativeMountedControlPolicy"), kinds = K("KingmakerMountedCombat.Domain.NativeMountedControlKind"), service = K("KingmakerMountedCombat.Integration.NativeMountedControlService"); var lease = policy.GetMethods(F).Single(m => m.Name == "ShouldLease" && m.GetParameters().Length == 10);
        bool helpers = (bool)Invoke(K("KingmakerMountedCombat.CompositionRoot"), "SelectsRetiredHelpers", publicNow["host"]);
        foreach (string rider in new[] { "hire-0", "hire-1" }) foreach (string id in new[] { rider, rider + "-pet" })
        {
            if (!__result["units"].Any(x => (string)x == rider + "-pet")) continue; bool mounted = rider == "hire-0" && PublicHas("mounted"), mount = id != rider;
            PublicHolds(__result, id, Enum.GetValues(kinds).Cast<object>().Where(kind => kind.ToString() != "None" && (bool)lease.Invoke(null, new object[] { kind, true, true, !mount, mounted, false, mounted && !mount, mounted && mount, true, helpers }))
                .Select(kind => "control:" + (string)service.GetField((kind.ToString() == "MountCompanion" ? "Mount" : kind.ToString()) + "AbilityGuid", F).GetValue(null)).ToArray());
        }
        PublicUnderWard(__result);
    }
    static void PublicHolds(JObject world, string id, string[] more)
    {
        if (more.Length == 0) return; var held = (JArray)world["held"]; var row = held.FirstOrDefault(x => (string)x["id"] == id); if (row == null) held.Add(row = new JObject { { "id", id }, { "has", new JArray() } });
        row["has"] = new JArray(row["has"].Select(x => (string)x).Concat(more).OrderBy(x => x, StringComparer.Ordinal).ToArray());
    }
    static void PublicUnderWard(JObject __result)
    {
        if (!publicNow.ContainsKey("lent") || !(bool)PublicRemovalActs(current, "PublicLent", null)) return; var ids = K("KingmakerMountedCombat.Domain.CavalierBlueprintIds");
        foreach (string id in new[] { "main", "hire-0", "hire-1" }) PublicHolds(__result, id, new[] { "buff:" + Invoke(ids, "Guid", "Order.Paw.Ward.Will.Buff"), "toggle:" + Invoke(ids, "Guid", "Order.Paw.Ward.Toggle") });
    }
    // The native requirements of the teamwork feats (2.1.7b), which a character of level 1 meets or not.
    static void PublicTeamwork(Natives n)
    {
        Func<StatType, int, BlueprintComponent> stat = (type, value) => { var rule = New<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteStatValue>("$" + type); rule.Stat = type; rule.Value = value; return rule; };
        Func<string, BlueprintComponent> feat = name => { var rule = New<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteFeature>("$" + name); rule.Feature = New<BlueprintFeature>(name); return rule; };
        var needs = new Dictionary<string, BlueprintComponent[]> { { "Outflank", new[] { stat(StatType.BaseAttackBonus, 4) } }, { "PreciseStrike", new[] { stat(StatType.Dexterity, 13), stat(StatType.BaseAttackBonus, 1) } }, { "BackToBack", new[] { stat(StatType.SkillPerception, 3) } },
            { "SiezeTheMoment", new[] { feat("CombatReflexes") } }, { "TandemTrip", new[] { feat("ImprovedTrip") } } };
        foreach (var known in n.Teamwork) { BlueprintComponent[] rules; if (needs.TryGetValue(names[known], out rules)) known.ComponentsArray = rules; }
    }
    static UnitEntityData PublicMain(Natives n) { var main = CatalogUnit(n.Human, "main").Unit; var view = Blank<Kingmaker.View.UnitEntityView>(); Put(view, "AgentASP", Blank<Kingmaker.View.UnitMovementAgent>()); Put(main, "View", view); Put(Game.Instance.Player, "GameId", "9f8b9852-3134-4548-b4f4-0b1626d539d4"); Put(Game.Instance.Player, "m_MainCharacter", Ref(main, "main")); Put(Game.Instance.Player, "PartyCharacters", new List<UnitReference> { (UnitReference)Ref(main, "main") }); return main; }

    public static string PublicNoFilling = "not played";
    public static JObject PublicStuck, PublicSample, PublicBase, PublicColdSample, PublicRemovalSample, PublicOlderSample;
    static bool publicOn;
    public static int RunPublic(Assembly product, string[] prior, bool on)
    {
        return RunPublicCases(product, prior, on, false);
    }

    public static int RunPublicWindows(Assembly product, string[] prior)
    {
        Console.WriteLine("Focused PUB and BASE window checks only. The complete Public gate is separate.");
        return RunPublicCases(product, prior, true, true);
    }

    static int RunPublicCases(Assembly product, string[] prior, bool on, bool windowsOnly)
    {
        publicOn = on; kmc = product; PublicSwitch(on);
        publicCases = (n, service, graph) => PublicCases(n, service, graph, windowsOnly);
        try { return RunCatalog(product, null, prior); } finally { publicCases = null; }
    }

    static void PublicCases(Natives n, object service, object graph, bool windowsOnly)
    {
        CatalogFighter(n); current = n; publicNow.Clear(); publicNow["graph"] = graph; n.Add("0a5d473ead98b0646b94495af250fdc4", n.Human); n.Human.RaceId = Race.Human; n.Halfling.RaceId = Race.Halfling;
        foreach (var known in new Dictionary<string, BlueprintScriptableObject> { { "4016c7db400ab721ff125aef9e65e202", n.HorseUnit }, { "b7a14f25d3c94e0d8e6f1a2c5d90e431", n.DogUnit }, { "ba34257984f4c41408ce1dc2004e342e", n.Wizard } }) Put(known.Value, "m_AssetGuid", known.Key);
        PublicTeamwork(n); var world = new HarmonyLib.Harmony("probe.public"); Type host = HostType, steps = K("KingmakerMountedCombat.Diagnostics.CavalierPublicSteps"), build = K("KingmakerMountedCombat.Diagnostics.Sprint8Build"), facts = K("KingmakerMountedCombat.Diagnostics.Sprint8Facts"), isolation = K("KingmakerMountedCombat.Integration.NativePersistenceIsolation");
        var ui = Blank<Kingmaker.UI.UIAccess>(); var window = New<CharacterBuildController>("Window"); ui.CharacterBuildController = window; ui.MainMenu = Blank<Kingmaker.MainMenu>(); object heldUi = Game.Instance.UI; Put(Game.Instance, "UI", ui); publicNow["window"] = window;
        var opened = new PublicWindow(); Kingmaker.PubSubSystem.EventBus.Subscribe(opened); Put(Game.Instance.Player, "ExperienceRatePercent", 100); Put(Game.Instance, "SaveManager", Blank<SaveManager>()); var listed = catalogRoot.Progression.CharacterClasses;
        // A list in the game's own order, with names, a class before the Cavalier's place and a prestige class.
        var first = New<BlueprintCharacterClass>("BardClass"); var prestige = New<BlueprintCharacterClass>("DuelistClass"); prestige.PrestigeClass = true;
        Put(first, "m_AssetGuid", new string('b', 32)); Put(prestige, "m_AssetGuid", new string('d', 32)); foreach (var extra in new[] { first, prestige }) extra.ComponentsArray = new BlueprintComponent[0];
        try
        {
            catalogRoot.Progression.CharacterClasses = new[] { first }.Concat(listed).Concat(new[] { prestige }).ToArray();
            classNames = item => PublicNameOf(item).Replace("Class", "");
            publicAct = (name, args) => PublicActs(n, name, args);
            foreach (string method in new[] { "PublicCloseBuilder", "PublicQuietLevels", "CreateControlFacts", "PublicSettled", "PublicUnits", "PublicSelect", "PublicClick", "PublicCast", "PublicLent", "PublicWards", "PublicWardedNoAlly", "PublicMounted", "PublicWindowShown", "PublicBelongings", "PublicBarFilling", "ChallengeControlCounters", "CaptureControlOwners" }) PublicStandIn(world, host.GetMethod(method, F)); PublicStandIn(world, K("KingmakerMountedCombat.Integration.NativeMountedControlService").GetMethod("CandidateUnits", F));
            foreach (string method in new[] { "StartHire", "StartRespec", "CommitOwnLevel", "BringToField" }) PublicStandIn(world, build.GetMethod(method, F));
            PublicStandIn(world, facts.GetMethod("Owner", F)); PublicStandIn(world, steps.GetMethod("Rows", F)); PublicStandIn(world, steps.GetMethod("Click", F)); PublicStandIn(world, steps.GetMethod("Clickable", F)); PublicStandIn(world, isolation.GetMethod("IsExactAuthority", F)); PublicStandIn(world, isolation.GetMethod("get_HasPendingWrites", F));
            PublicStandIn(world, typeof(CharacterBuildController).GetMethod("Commit", F)); PublicStandIn(world, typeof(CharacterBuildController).GetMethod("SetClass", F));
            PublicStandIn(world, typeof(LevelUpController).GetMethod("Cancel", F)); PublicStandIn(world, typeof(SaveManager).GetMethod("get_SavePath", F)); PublicStandIn(world, typeof(UnitDescriptor).GetMethod("get_Pet", F)); PublicStandIn(world, K("KingmakerMountedCombat.Diagnostics.CavalierBenefitObservation").GetMethod("Observe", F));
            world.Patch(typeof(LevelUpState).GetConstructors(F).Single(x => !x.IsStatic), null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PublicFace", F)));
            PublicStandIn(world, typeof(SaveManager).Assembly.GetType("Kingmaker.EntitySystem.Persistence.AreaDataStash", true).GetMethod("get_Folder", F));
            PublicStandIn(world, typeof(Player).GetMethod("get_AllCharacters", F)); world.Patch(host.GetMethod("PublicWorld", F), null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PublicStanding", F))); PublicWorldStands(world); PublicNamed(world, build, m => true); PublicNamed(world, steps, m => true); PublicNamed(world, host, m => m.Name.Contains("Public"));
            PublicStandIn(world, typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact).GetMethod("get_Name", F));
            PublicAdmission(n, service);
            if (!publicOn) return;
            PublicWindowContracts();
            PublicCreation(n, service, graph, windowsOnly);
            if (!windowsOnly)
            {
                PublicLoads(n, service, graph, world);
                PublicRooted(n, service, graph);
                PublicSafety(n, service, graph);
            }
        }
        finally { classNames = null; Kingmaker.PubSubSystem.EventBus.Unsubscribe(opened); world.UnpatchAll("probe.public"); Put(Game.Instance, "UI", heldUi); catalogRoot.Progression.CharacterClasses = listed; }
        Check(reported.Count == 0, "no native or product fault was logged" + (reported.Count == 0 ? "" : ": " + reported[0]));
    }

    // Validate the installed UI members that the offline window cannot run.
    static void PublicWindowContracts()
    {
        var controller = typeof(CharacterBuildController);
        var menu = controller.GetField("m_Menu", F);
        var canvas = typeof(UIBookmarkMenu).GetField("m_MenuContainerCanvas", F);
        Check(menu.FieldType == typeof(CharBMenu) && canvas.FieldType.GetProperty("alpha").PropertyType == typeof(float) &&
            controller.GetField("m_InSetupProcess", F).FieldType == typeof(bool), "08B native level-up menu, setup state and visibility");
        foreach (var control in new[] { typeof(CharBMenuButton).GetField("Button", F), typeof(CharBuildSelectorItem).GetField("Toggle") })
        {
            var type = control.FieldType;
            var data = type.GetMethod("OnPointerClick", F).GetParameters().Single().ParameterType;
            var events = data.Assembly.GetType("UnityEngine.EventSystems.EventSystem", true);
            Check(type.GetMethod("IsActive", Type.EmptyTypes).ReturnType == typeof(bool) &&
                type.GetMethod("IsInteractable", Type.EmptyTypes).ReturnType == typeof(bool) &&
                data.FullName == "UnityEngine.EventSystems.PointerEventData" && data.GetConstructor(new[] { events }) != null &&
                events.GetProperty("current").PropertyType == events && data.GetProperty("button").CanWrite &&
                Enum.IsDefined(data.GetProperty("button").PropertyType, "Left"), "08B native click contract of " + type.FullName);
        }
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
            case "CaptureControlOwners": return PublicControls(graphNow: publicNow["graph"]);
            case "CreateControlFacts": return new JObject { { "id", "main" }, { "blueprint", "b5625271e8820de42ae05f1e5d05ec9b" }, { "characterLevel", 1 }, { "classes", new JArray("48ac8db94d5de7645906c7d0ad3bcfbd:1") }, { "featureCount", 3 }, { "features", new JArray("Dodge", "FighterProgression", "WeaponFinesse") }, { "cavalierLevel", 0 }, { "hasPet", false } };
            case "PublicSettled": return PublicPet(n, (UnitDescriptor)args[1]) != null;
            case "Complete": RootWrote("result"); publicNow["completed"] = args[1]; publicNow["early"] = PublicBusy; return null;
            case "StartHire":
                var race = (BlueprintRace)Get(args[0], "Race"); var unit = PublicNew(race, "hire-" + publicUnits.Count); publicUnits.Add(unit); SetMember(args[0], "Hired", unit); PublicOpenSession(window, unit); return null;
            case "CommitOwnLevel": PublicLevel(args[0], (UnitDescriptor)args[1]); return null;
            case "Commit": typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(window.LevelUpController, new object[] { window.LevelUpController.Unit }); var built = window.LevelUpController.Unit; Put(window, "LevelUpController", null);
                if (built.Progression.Experience >= catalogRoot.Progression.XPTable.GetBonus(built.Progression.CharacterLevel + 1)) PublicOpenSession(window, built); return null;
            case "PublicQuietLevels": if (PublicHas("levelStuck")) Put(args[0], "createAutoLevelOriginal", Kingmaker.UI.SettingsUI.AutolevelupState.Companions); return null;
            case "BringToField": return null;
            case "get_AllCharacters": return new List<UnitEntityData>();
            case "PublicWindowShown": return window.LevelUpController != null;
            case "PublicCloseBuilder": if (PublicHas("stuckWindow")) return null; Put(window, "LevelUpController", null); return null;
            case "Owner":
                var owner = (UnitDescriptor)args[2]; var pet = PublicPet(n, owner); int rank = owner.Progression.Features.GetRank(n.LevelRank);
                return new JObject { { "id", owner.Unit.UniqueId }, { "ownedPets", pet == null ? 0 : 1 }, { "rank", rank }, { "pet", pet == null ? null : new JObject { { "id", pet.UniqueId }, { "blueprint", pet.Blueprint.AssetGuid }, { "master", owner.Unit.UniqueId }, { "characterLevel", pet.Descriptor.Progression.CharacterLevel }, { "classLevel", pet.Descriptor.Progression.CharacterLevel }, { "canLevelUp", false } } } };
            case "get_Pet": return PublicPet(n, (UnitDescriptor)args[0]);
            case "Observe": return new JArray();
            case "get_Folder": return Path.Combine((string)Get(publicNow["scope"], "Root") ?? Path.GetTempPath(), "no-areas"); // The party has left no place.
            case "get_Name": return PublicNameOf((UnityEngine.Object)args[0]);
            case "IsExactAuthority": return !PublicHas("unbound") && ReferenceEquals(args[1], publicNow["scope"]);
            case "get_SavePath": object elsewhere; return publicNow.TryGetValue("savePath", out elsewhere) && elsewhere != null ? elsewhere : Get(publicNow["scope"], "Root");
            case "WindowState":
                bool active = window.LevelUpController != null && !PublicHas("noPhase");
                return new JObject {
                    { "controller", typeof(CharacterBuildController).FullName }, { "level", typeof(LevelUpController).FullName },
                    { "frame", PublicHas("frozenFrame") ? 1 : publicFrame }, { "mode", "LevelUp" }, { "phase", active ? "Class" : null },
                    { "next", "Class" }, { "warmup", false }, { "hidden", false }, { "inSetup", PublicHas("stillSettingUp") },
                    { "unlocked", !PublicHas("noTab") }, { "tab", !PublicHas("noTab") },
                    { "candidates", new JObject { { "level", new JArray(catalogRoot.Progression.CharacterClasses.Select(u => u.AssetGuid)) },
                        { "levelSecond", new JArray() }, { "creation", new JArray() }, { "creationSecond", new JArray() } } }
                };
            case "Rows":
                // Offered rows once the window is open; a row that outlived the offer stays in the hand that holds it.
                if (window.LevelUpController == null || PublicHas("noPhase")) return new CharBuildSelectorItem[0];
                return catalogRoot.Progression.CharacterClasses.Select(c => { var row = New<CharBuildSelectorItem>("row"); Put(row, "CharacterClass", c); return row; }).ToArray();
            case "Clickable": return !PublicHas("rowDisabled") && !(PublicHas("disableRetained") &&
                !catalogRoot.Progression.CharacterClasses.Contains(((CharBuildSelectorItem)args[1]).CharacterClass));
            case "Click": var clicked = ((CharBuildSelectorItem)args[1]).CharacterClass; if (PublicHas("lateClick") || (bool)Invoke(K("KingmakerMountedCombat.Integration.CavalierLevelSessions"), "Admits", new Kingmaker.UnitLogic.Class.LevelUp.Actions.SelectClass(clicked))) window.LevelUpController.SelectClass(clicked); return null;
            case "SetClass": window.LevelUpController.SelectClass((BlueprintCharacterClass)args[1]); return null;
            case "PublicUnits": return publicUnits.Select(u => u.Unit).Concat(publicPets.Values.Where(p => p != null)).Concat(publicNow.ContainsKey("main") ? new[] { (UnitEntityData)publicNow["main"] } : new UnitEntityData[0]).Concat(publicNow.ContainsKey("stranger") ? new[] { (UnitEntityData)publicNow["stranger"] } : new UnitEntityData[0]).ToArray();
            case "CandidateUnits": return ((UnitEntityData[])PublicActs(n, "PublicUnits", null)).Where(u => !publicNow.ContainsKey("stranger") || !ReferenceEquals(u, publicNow["stranger"])).ToList();
            case "CavalierDialogShown": case "CreateMenuIdle": case "IsLoadingProcessActive": case "get_IsLoadingInProcess": case "SaveWaits": case "SaveCommitting": case "get_HasPendingWrites": case "get_Instance": case "get_CurrentlyLoadedArea": case "get_CurrentMode": case "get_CutsceneLock": case "IsModeActive": case "get_IsPaused": case "set_IsPaused":
            case "Resolve": case "TryPrepare": case "EnterGame": case "LoadNewGame": case "LoadGameFromMainMenu": case "IsSaveAllowed": case "CreateNewSave": case "SaveGame": case "EnableNativeSlotRotation": case "DisableNativeSlotRotation": return PublicWorldActs(n, name, args);
            default: return PublicRemovalActs(n, name, args);
        }
    }
    // The mounted controls: a Cavalier with his mount has the two, nobody else any.
    static JArray PublicControls(object graphNow)
    {
        Func<string, string, JObject> fact = (guid, kind) => new JObject { { "guid", guid }, { "ability", "KMC_" + kind }, { "kind", kind }, { "desired", true }, { "count", 1 } }; var rows = new JArray(); var c = (BlueprintCharacterClass)Get(graphNow, "Class");
        foreach (UnitEntityData unit in (IEnumerable)PublicActs(current, "PublicUnits", null)) { bool has = unit.Descriptor.Progression.GetClassLevel(c) > 0 && publicUnits.Contains(unit.Descriptor); rows.Add(new JObject { { "unit", unit.UniqueId }, { "hotbarSlots", has ? 1 : 0 }, { "facts", has ? new JArray(fact("f053faad986631688defa003cd7bda0e", "MountCompanion"), fact("26151090ad4744ea96dbb7e0537a4a7f", "MountState")) : new JArray() } }); }
        return rows;
    }
    static UnitDescriptor PublicNew(BlueprintRace race, string id) { var unit = CatalogUnit(race, id); Put(unit.Progression, "m_Race", race); Put(unit.Progression, "Experience", 1000); Put(unit.Unit, "Commands", Blank<UnitCommands>()); return unit; }
    // The genuine level-up of this very character; its preview is a copy that took the same levels.
    static LevelUpController PublicSession(UnitDescriptor unit)
    {
        var graph = publicNow["graph"]; var had = unit.Progression; var orders = (IDictionary)Get(graph, "Orders"); object order = orders.Keys.Cast<object>().SingleOrDefault(o => had.Features.HasFact((BlueprintFeature)orders[o])); var taken = had.Classes.SingleOrDefault(); int level = had.CharacterLevel;
        var screen = CatalogScreen(() => { var copy = PublicNew(had.Race, unit.Unit.UniqueId); for (int i = 0; i < level; i++) CatalogAdvance(copy, taken.CharacterClass, "Order of the " + order, taken.Archetypes.SingleOrDefault(), true); return copy; }, LevelUpState.CharBuildMode.LevelUp);
        Put(screen, "Unit", unit); return screen;
    }
    static void PublicOpenSession(CharacterBuildController window, UnitDescriptor unit) { Put(window, "LevelUpController", PublicSession(unit)); Put(window, "Unit", unit); }
    public sealed class PublicWindow : Kingmaker.PubSubSystem.ILevelUpInitiateUIHandler
    {
        public void HandleLevelUpStart(UnitDescriptor unit, JToken unitJson, Action onSuccess, LevelUpState.CharBuildMode mode) { PublicDid("window"); if (!PublicHas("windowShut")) PublicOpenSession((CharacterBuildController)publicNow["window"], unit); }
    }
    // One level by the product's own choices (Sprint8Build.Fill).
    static void PublicLevel(object build, UnitDescriptor unit)
    {
        var record = new JObject { { "mode", "LevelUp" }, { "nextLevel", unit.Progression.CharacterLevel + 1 } }; var screen = PublicSession(unit); InvokeOn(build, "Fill", screen, record); if (!screen.State.IsComplete()) throw new InvalidOperationException("the level is not complete");
        typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(screen, new object[] { unit }); ((JArray)Get(build, "Levels")).Add(record);
    }

    static readonly List<string> publicSteps = new List<string>();
    static string PublicStepNow(object host) { var steps = (IEnumerable)Get(host, "publicSteps"); foreach (object step in steps) return (string)Get(step, "Name"); return ""; }

    static void PublicCreation(Natives n, object service, object graph, bool windowsOnly)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); string[] full = { "CallOfTheWild", "KingmakerGunslinger", "KingmakerMountedCombat", "ProperFlanking2" }; var list = catalogRoot.Progression.CharacterClasses.Where(x => !ReferenceEquals(x, c)).ToArray();
        PublicSample = PublicCreated(n, service, "cavalier-public-create", full, null, null);
        Check(PublicSample["failures"].Count() == 0 && (int)PublicSample["passes"] == 10 && catalogRoot.Progression.CharacterClasses.SequenceEqual(list), "08B PUB plays through: both hires, level 2, the class rows and the offer taken back: " + PublicSample["failures"].ToString(Newtonsoft.Json.Formatting.None) + " at " + PublicSample["stage"] + " " + PublicSample["step"]);
        if (PublicSample["failures"].Count() != 0) return;
        var normal = PublicSample["classRows"];
        Check(normal["problem"] == null && !(bool)normal["before"]["inSetup"] && (string)normal["afterStock"] == (string)normal["fighter"] &&
            (string)normal["afterCavalier"] == c.AssetGuid && (string)normal["afterFighter"] == (string)normal["fighter"] &&
            (string)normal["afterLateClick"] == (string)normal["fighter"], "08B stock, Cavalier, replacement and stale clicks on one level: " + normal["problem"]);
        // A window that needs help is not a window that works: the run records it and touches nothing.
        var blank = PublicCreated(n, service, "cavalier-public-create", full, host => publicNow["noPhase"] = true, null);
        Check(blank["failures"].Count() == 0 && blank["classRows"]["problem"] != null && blank["classRows"]["stock"] == null && (bool)blank["classRows"]["last"]["tab"],
            "08B a window that never reaches its Class page is not proved, though its tab could be pressed: " + blank["classRows"]["problem"]);
        var stale = PublicCreated(n, service, "cavalier-public-create", full, host => publicNow["stillSettingUp"] = true, null);
        Check(stale["failures"].Count() == 0 && ((string)stale["classRows"]["problem"]).Contains("before this run opened it") && stale["classRows"]["opened"] == null,
            "08B a window left in its own setup is named as the cause, and is not opened: " + stale["classRows"]["problem"]);
        var disabled = PublicCreated(n, service, "cavalier-public-create", full, host => publicNow["disableRetained"] = true, null);
        Check(disabled["failures"].Count() == 0 && disabled["classRows"]["problem"] != null &&
            !(bool)disabled["classRows"]["late"]["clickable"] && disabled["classRows"]["afterLateClick"] == null,
            "08B disabling the old row at withdrawal cannot demonstrate a stale click");
        var frozen = PublicCreated(n, service, "cavalier-public-create", full, host => publicNow["frozenFrame"] = true, null);
        Check(frozen["failures"].Count() == 0 && frozen["classRows"]["problem"] != null && frozen["classRows"]["stock"] == null,
            "08B repeated updates in one Unity frame do not prove visible rows");
        PublicBase = PublicCreated(n, service, "cavalier-public-base", new[] { "KingmakerMountedCombat" }, null, null); Check(PublicBase["failures"].Count() == 0, "08B BASE plays through the same stages");
        var gray = PublicCreated(n, service, "cavalier-public-create", full, host => publicNow["rowDisabled"] = true, null); Check(gray["failures"].Count() == 0 && ((string)gray["classRows"]["problem"]).Contains("cannot be clicked"), "08B a class row that is shown gray is reported as not shown, and costs no campaign: " + gray["classRows"]["problem"]);
        var stuck = PublicCreated(n, service, "cavalier-public-create", full, host => publicNow["stuckWindow"] = true, null); Check(stuck["failures"].Count() == 0 && (string)stuck["classRows"]["stillOpen"]["mode"] == "FullScreenUi" && (bool)stuck["classRows"]["stillOpen"]["shown"] && (bool)stuck["classRows"]["stillOpen"]["ownLevel"] && (string)stuck["classRows"]["stillOpen"]["unit"] == "hire-0" && ((string)stuck["classRows"]["problem"]).Contains("did not close"), "08B a level-up window that stays open is on record in its own mode, and its rows are not proved: " + stuck["classRows"]["problem"]);
        PublicStuck = stuck;
        var screen = PublicCreated(n, service, "cavalier-public-create", full, host => publicNow["otherWindow"] = true, null); Check(screen["failures"].Count() == 1 && ((string)screen["failures"][0]).Contains("not in its own level-up window") && !(bool)screen["classRows"]["stillOpen"]["shown"] && !(bool)screen["classRows"]["stillOpen"]["ownLevel"], "08B another full-screen window of the game at the end, with the level-up window closed, is no excuse: " + screen["failures"].ToString(Newtonsoft.Json.Formatting.None));
        var alien = New<BlueprintCharacterClass>("AlienClass"); Put(alien, "m_AssetGuid", new string('7', 32)); bool added = false; var foreign = PublicCreated(n, service, "cavalier-public-create", full, host => { if (!added && PublicStageNow(host, "cavalier-public-create").Contains("halfling field")) { added = true; catalogRoot.Progression.CharacterClasses = catalogRoot.Progression.CharacterClasses.Concat(new[] { alien }).ToArray(); } }, null);
        Check(added && catalogRoot.Progression.CharacterClasses.Contains(alien) && !catalogRoot.Progression.CharacterClasses.Contains(c) && foreign["failures"].Any(x => ((string)x).Contains("INCONCLUSIVE")) && !foreign["failures"].Any(x => ((string)x).Contains("not restored")), "08B a class another mod adds during the run stays, and the run says that it is inconclusive, not that the class is at fault: " + foreign["failures"].ToString(Newtonsoft.Json.Formatting.None)); catalogRoot.Progression.CharacterClasses = list;
        var shut = PublicCreated(n, service, "cavalier-public-create", full, host => publicNow["windowShut"] = true, null); var late = PublicCreated(n, service, "cavalier-public-create", full, host => publicNow["lateClick"] = true, null);
        Check(shut["failures"].Count() == 0 && ((string)shut["classRows"]["problem"]).Contains("window rows") && late["failures"].Count() == 0 && (string)late["classRows"]["afterLateClick"] == c.AssetGuid, "08B a window that never opens, or a late row that still takes the class, costs no campaign and is on record: " + shut["classRows"]["problem"]);
        if (!windowsOnly) PublicLeaves(graph, "08B PUB", "cavalier-public-create", between => PublicCreated(n, service, "cavalier-public-create", full, between, null));
    }
    // ---- A loaded campaign: the two characters as PUB left them, the copied save as a file, and the product's own steps after the load.
    static UnitDescriptor PublicGrown(Natives n, object graph, bool paw)
    {
        var unit = PublicNew(paw ? n.Halfling : n.Human, paw ? "hire-1" : "hire-0"); for (int i = 0; i < (paw ? 2 : 1); i++) CatalogAdvance(unit, (BlueprintCharacterClass)Get(graph, "Class"), "Order of the " + (paw ? "Paw" : "Sword"), paw ? (BlueprintArchetype)Get(graph, "Gendarme") : null, true);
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
            object host = PublicStartRun(lab, scenario, n, service, source); PublicMods(new[] { "KingmakerMountedCombat" }); publicNow["saves"] = lab.Saves;
            if (!older) { publicUnits.Add(PublicGrown(n, graph, false)); publicUnits.Add(PublicGrown(n, graph, true)); foreach (var owner in publicUnits) PublicPet(n, owner); }
            object removal = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.MountedRemovalPreparation")); Put(host, "removal", removal); Put(host, "nativeControls", FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.NativeMountedControlService"))); publicNow["removal"] = removal; Put(removal, "memories", Activator.CreateInstance(removal.GetType().GetField("memories", F).FieldType)); Put(removal, "Status", "");
            PublicPlay(host, service, scenario, between); var evidence = PublicEnded(host, false); evidence["inputSha256"] = sha; return evidence;
        }
    }
    static string PublicHash(string path) { using (var sha = System.Security.Cryptography.SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }

    static void PublicLoads(Natives n, object service, object graph, HarmonyLib.Harmony world)
    {
        Type removal = K("KingmakerMountedCombat.Integration.MountedRemovalPreparation");
        foreach (var method in new[] { removal.GetMethod("Begin", F), removal.GetMethod("Assess", F), removal.GetMethod("LoadedUnits", F), typeof(UnitEntityData).GetMethod("get_CharacterName", F), typeof(UnitCommands).GetMethod("get_Empty", F), typeof(SaveManager).GetMethod("FindUnusedSaveNumber", F), K("KingmakerMountedCombat.CompositionRoot").GetMethod("SetEnabled", F) }) PublicStandIn(world, method);
        PublicNamed(world, removal, m => true);
        PublicColdSample = PublicLoaded(n, service, graph, "cavalier-public-cold", null);
        Check(PublicColdSample["failures"].Count() == 0 && (int)PublicColdSample["passes"] == 8, "08B PUB-COLD plays through: both characters back, level 2 from the public list, no file: " + PublicColdSample["failures"].ToString(Newtonsoft.Json.Formatting.None) + " at " + PublicColdSample["step"]);
        var rows = PublicColdSample["classRows"]; var cavalier = (BlueprintCharacterClass)Get(graph, "Class");
        Check(rows != null && rows["problem"] == null && (string)rows["opened"]["actor"] == "hire-0" && (int)rows["experience"]["level"] == 3 && (string)rows["afterCavalier"] == cavalier.AssetGuid &&
            (string)rows["afterLateClick"] == (string)rows["fighter"], "08B PUB-COLD shows the class rows of the loaded human's next level: " + (rows == null ? "none" : (string)rows["problem"]));
        var blind = PublicLoaded(n, service, graph, "cavalier-public-cold", host => publicNow["noPhase"] = true);
        Check(blind["failures"].Count() == 0 && (int)blind["passes"] == 8 && blind["classRows"]["problem"] != null, "08B PUB-COLD with a blank window keeps its load and does not prove the rows: " + blind["failures"].ToString(Newtonsoft.Json.Formatting.None) + " " + blind["classRows"]["problem"]);
        PublicOlderSample = PublicLoaded(n, service, graph, "cavalier-public-pre", null);
        Check(PublicOlderSample["failures"].Count() == 0 && (int)PublicOlderSample["passes"] == 6, "08B PRE plays through: an older campaign holds nothing of the mod: " + PublicOlderSample["failures"].ToString(Newtonsoft.Json.Formatting.None) + " at " + PublicOlderSample["step"]);
        PublicRemovalSample = PublicLoaded(n, service, graph, "cavalier-removal", null);
        Check(PublicRemovalSample["failures"].Count() == 0 && (int)PublicRemovalSample["passes"] == 11, "08B REM plays through: refused, open level, retrained, one cleanup save, switched off: " + PublicRemovalSample["failures"].ToString(Newtonsoft.Json.Formatting.None) + " at " + PublicRemovalSample["step"]);
        Check(new[] { "retrainedHuman", "retrainedHalfling" }.All(who => PublicRemovalSample["removal"][who].All(level => level["FighterFeatSelectionAvoidedOptions"] != null && level["FighterFeatSelectionAvoidedOptions"].Any(feat => (string)feat == "MountedCombatFeature"))), "08B the retraining never takes a feat of the mod, which would hold the removal up");
        foreach (string scenario in new[] { "cavalier-public-cold", "cavalier-public-pre", "cavalier-removal" }) PublicLeaves(graph, "08B " + scenario, scenario, between => PublicLoaded(n, service, graph, scenario, between));
        // A druid with a mammoth in the party, for one: he has the mounted controls by right, and no run of these can judge them.
        foreach (string scenario in new[] { "cavalier-public-create", "cavalier-public-base", "cavalier-public-cold", "cavalier-public-pre", "cavalier-removal" })
        {
            bool create = scenario.EndsWith("-create") || scenario.EndsWith("-base"); Action<object> druid = host => publicNow["mammoth"] = true; var full = scenario.EndsWith("-base") ? new[] { "KingmakerMountedCombat" } : new[] { "CallOfTheWild", "KingmakerGunslinger", "KingmakerMountedCombat", "ProperFlanking2" };
            var run = create ? PublicCreated(n, service, scenario, full, druid, null) : PublicLoaded(n, service, graph, scenario, druid); string said = string.Join(" | ", run["failures"].Select(x => (string)x).ToArray());
            Check(run["failures"].Count() == 1 && said.Contains("INCONCLUSIVE, not a fault of the class: this party does not fit the run: main [main] has a mount of his own, AnimalCompanionUnitMammoth") && run["step"] == null, "08B " + scenario + " says that a party with another mount does not fit, before its first step: " + said);
        }
        // The same beast with somebody who only stands on the map: he gets no control of the mod, and no run stops for him.
        foreach (string scenario in new[] { "cavalier-public-create", "cavalier-public-cold", "cavalier-public-pre", "cavalier-removal" })
        {
            Action<object> hermit = host => { if (PublicHas("mammoth")) return; publicNow["mammoth"] = true; publicNow["stranger"] = CatalogUnit(n.Human, "hermit").Unit; }; var run = scenario.EndsWith("-create") ? PublicCreated(n, service, scenario, new[] { "CallOfTheWild", "KingmakerGunslinger", "KingmakerMountedCombat", "ProperFlanking2" }, hermit, null) : PublicLoaded(n, service, graph, scenario, hermit);
            var seen = (scenario.EndsWith("-create") ? run["saved"] : run)["world"]; Check(run["failures"].Count() == 0 && seen != null && seen["units"].Any(x => (string)x == "hermit"), "08B " + scenario + " goes on when a stranger on the map has a mammoth: " + run["failures"].ToString(Newtonsoft.Json.Formatting.None) + " at " + run["step"]);
        }
        // The one line that gives the retired helpers to a run, in the constructor of the composition root, asks the question the records above are made with.
        Type root = K("KingmakerMountedCombat.CompositionRoot"); var made = HarmonyLib.PatchProcessor.ReadMethodBody(root.GetConstructors(F).Single(x => !x.IsStatic)).ToArray(); var given = Enumerable.Range(0, made.Length).Where(i => made[i].Value is MethodInfo && ((MethodInfo)made[i].Value).Name == "set_RetiredPrimaryHelpersSelected").ToArray(); var question = root.GetMethod("SelectsRetiredHelpers", F);
        Func<string, bool, bool> selects = (scenario, alone) => { if (alone) return (bool)Invoke(root, "SelectsRetiredHelpers", new object[] { null }); object host = FormatterServices.GetUninitializedObject(HostType), request = Activator.CreateInstance(K("KingmakerMountedCombat.Diagnostics.RuntimeRequest")); SetMember(request, "Scenario", scenario); Put(host, "request", request); return (bool)Invoke(root, "SelectsRetiredHelpers", host); };
        Check(given.Length == 1 && Equals(made[given[0] - 1].Value, question) && !selects(null, true) && new[] { "cavalier-public-create", "cavalier-public-base", "cavalier-public-cold", "cavalier-public-pre", "cavalier-removal", "cavalier-mammoth-save", "cavalier-mammoth-cold" }.All(s => !selects(s, false)) && selects("cavalier-isolated-create", false), "08B the composition root selects the retired helpers for an older diagnostic run, but neither for ordinary play nor for any public run");
        Action<string, string, string, bool> wrong = (what, key, at, files) => { var run = PublicLoaded(n, service, graph, "cavalier-removal", host => { if (key != null) publicNow[key] = true; }); var said = string.Join(" | ", run["failures"].Select(x => (string)x).ToArray());
            Check(run["failures"].Count() != 0 && (string)run["step"] == at && (run["removal"]["cleanup"] == null), "08B REM stops at \"" + at + "\" when " + what + ": " + said); };
        var bare = PublicLoaded(n, service, graph, "cavalier-removal", host => publicNow["noFilling"] = true); PublicNoFilling = bare["failures"].Count() == 0 && !bare["removal"]["barWithWard"].Any() && (bool?)bare["removal"]["barFilling"] == false ? "plays through, with the reason on record" : bare["failures"].ToString(Newtonsoft.Json.Formatting.None);
        wrong("a ward never ends", "wardStays", "ward ends", false); wrong("the removal is accepted with Cavaliers in the party", "accepts", "refusal", true);
    }

    static object PublicRemovalActs(Natives n, string name, object[] args)
    {
        var graph = publicNow["graph"]; var main = ((UnitEntityData)publicNow["main"]).Descriptor; var toggle = (BlueprintActivatableAbility)n.ById[(string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", "Order.Paw.Ward.Toggle")]; object removal = publicNow.ContainsKey("removal") ? publicNow["removal"] : null; double now = publicNow.ContainsKey("seconds") ? (double)publicNow["seconds"] : 0;
        Func<bool> lent = () => { object since; return publicNow.TryGetValue("lent", out since) && since is double && (PublicHas("wardStays") || now - (double)since < 60); };
        switch (name)
        {
            case "get_CharacterName": return ((UnitEntityData)args[0]).UniqueId;
            case "get_Empty": return true;
            case "LoadedUnits": return PublicActs(n, "PublicUnits", null);
            case "PublicCast": publicNow["lent"] = now; var cast = Blank<UnitUseAbility>(); Put(cast, "IsFinished", true); Put(cast, "IsActed", true); Put(cast, "Result", UnitCommand.ResultType.Success); var caster = (UnitDescriptor)args[args.Length - 1]; Put(cast, "Executor", caster.Unit); var spell = Blank<Kingmaker.UnitLogic.Abilities.AbilityData>(); Put(spell, "Blueprint", n.ById[(string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", "Order.Paw.Ward.Will.Ability")]); Put(cast, "Spell", spell);
                caster.Resources.Spend(n.ById[(string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", "Order.Paw.Ward.Will.Resource")], 1); return cast;
            case "PublicBelongings": return new JObject { { "sword", new JObject { { "level", 2 } } }, { "pets", new JArray() } };
            case "ChallengeControlCounters": return new JObject { { "shells", 2 }, { "bindings", 2 }, { "requests", 2 }, { "accepted", 2 }, { "rejected", 0 }, { "refused", 0 } };
            case "PublicWardedNoAlly": return new JArray();
            case "PublicBarFilling": return false;
            case "PublicLent": return lent();
            case "PublicWards": return lent() ? new JArray("main:CavalierPawWardWillBuff", "hire-0:CavalierPawWardWillBuff", "hire-1:CavalierPawWardWillBuff") : new JArray();
            case "PublicSelect":
                // The bar is drawn for the selected character only: the lent toggle comes, and what is gone leaves.
                var shown = ((UnitEntityData)args[args.Length - 1]).Descriptor; var slots = new MechanicActionBarSlot[14]; if (ReferenceEquals(shown, main) && lent() && !PublicHas("noFilling")) { var ability = Blank<ActivatableAbility>(); Put(ability, "Blueprint", toggle); slots[6] = new MechanicActionBarSlotActivableAbility { ActivatableAbility = ability };
                    var placed = typeof(UnitUISettings).GetField("m_ActivatableAbilityAlreadyAutomaniclyAdded", F); var list = (IList)(placed.GetValue(shown.UISettings) ?? Activator.CreateInstance(placed.FieldType)); list.Add(toggle); placed.SetValue(shown.UISettings, list); }
                shown.UISettings.Slots = slots; return null;
            case "PublicClick": publicNow["mounted"] = !PublicHas("mounted"); return null;
            case "PublicMounted": return PublicHas("mounted");
            case "StartRespec":
                // The game's rebuild: the same character at level 0 with its experience, then the builder.
                var unit = (UnitDescriptor)args[1]; var fresh = PublicNew(unit.Progression.Race, unit.Unit.UniqueId); int experience = unit.Progression.Experience; foreach (var field in typeof(UnitDescriptor).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(f => f.Name != "UISettings" && f.Name != "<UISettings>k__BackingField")) field.SetValue(unit, field.GetValue(fresh));
                Put(unit.Progression, "Experience", PublicHas("badRespec") ? 1000 : experience); SetMember(args[0], "Hired", unit); PublicOpenSession((CharacterBuildController)publicNow["window"], unit); return null;
            case "SetEnabled": if ((bool)args[1]) { publicNow["switchedOn"] = true; return true; } if (!PublicHas("accepts") && (bool)Invoke(K("KingmakerMountedCombat.Integration.CavalierLevelSessions"), "Pending")) return false; Withdraw(Get(publicNow["host"], "CavalierClass")); publicNow["switchedOff"] = true; return true;
            case "FindUnusedSaveNumber": return 2;
            case "GetEnumerator": return ((IEnumerable<SaveInfo>)publicNow["saveList"]).GetEnumerator();
            case "Assess": case "Begin":
                Type assessment = K("KingmakerMountedCombat.Integration.RemovalAssessment"); object found = Activator.CreateInstance(assessment, true); var references = (List<string>)Get(found, "PermanentReferences"); references.AddRange((IEnumerable<string>)Invoke(removal.GetType(), "FindPermanentReferences", Game.Instance, Get(publicNow["host"], "horseCompanion")));
                if (references.Count != 0) ((List<string>)Get(found, "Reasons")).Add("This campaign still uses KMC content"); var facts = Activator.CreateInstance(K("KingmakerMountedCombat.Domain.RemovalWorldFacts"), true); foreach (string fact in new[] { "WorldLoaded", "DefaultMode", "SaveAllowed" }) SetMember(facts, fact, true); Put(found, "World", facts); SetMember(removal, "LastAssessment", found); if (name == "Assess") return found;
                bool safe = references.Count == 0 || PublicHas("accepts"); Put(removal, "state", Enum.Parse(K("KingmakerMountedCombat.Integration.RemovalPreparationState"), safe ? "Saving" : "Refused")); SetMember(removal, "Status", safe ? "Prepared" : "Not prepared"); if (!safe) return false;
                PublicWrite(PublicSaveInfo(null, "KMC_CLEANUP"), "Manual_2_KMC_CLEANUP.zks", null, () => { Put(removal, "state", Enum.Parse(K("KingmakerMountedCombat.Integration.RemovalPreparationState"), "Ready")); SetMember(removal, "CleanupReferenceHits", new string[0]); SetMember(removal, "CleanupScannedMembers", 9); SetMember(removal, "CleanupSaveSha256", PublicHash(Path.Combine((string)publicNow["saves"], "Manual_2_KMC_CLEANUP.zks"))); }); return true;
            default: throw new NotSupportedException(name);
        }
    }
}
