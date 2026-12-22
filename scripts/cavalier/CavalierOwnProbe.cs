using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// The compiled guard of the one save step (Sprint 08, plan own-save): which request, plan and authority may hold it, and, on the product's own
// iterator, that nothing is written when any one of its conditions has gone between the wait and the write. The conditions' own sources (the
// party, the orders, the native rule), the custody and the write itself are stand-ins here; what a run does that ends during the write is in
// CavalierPlanProbe.cs, on the product's own custody; no file of a save is read beyond the copy of the foundation
// Manual that the caller gives. Offline evidence only.
public static class CavalierOwnProbe
{
    const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static int passed, failed; static Assembly kmc;
    static void Check(bool ok, string text) { if (ok) { passed++; Console.WriteLine("    PASS " + text); } else { failed++; Console.WriteLine("    FAIL " + text); } }
    static Type K(string name) { return kmc.GetType("KingmakerMountedCombat." + name, true); }
    static object Blank(Type t) { return FormatterServices.GetUninitializedObject(t); }
    static void Set(object obj, string name, object value)
    {
        for (Type type = obj.GetType(); type != null; type = type.BaseType) { FieldInfo field = type.GetField(name, F) ?? type.GetField("<" + name + ">k__BackingField", F); if (field != null) { field.SetValue(obj, value); return; } }
        throw new MissingFieldException(obj.ToString(), name);
    }
    static object Call(object on, string name, params object[] with) { return (on as Type ?? on.GetType()).GetMethod(name, F).Invoke(on is Type ? null : on, with); }
    static string Refused(Action action) { try { action(); return null; } catch (TargetInvocationException error) { return error.InnerException.Message; } catch (InvalidOperationException error) { return error.Message; } }

    const string Foundation = "eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba", First = "cav08-plan-own-save-01";

    // Exercise the shipped watch, including a missing pair and the expected
    // cancellation while it is suspended between two native frames.
    static void Passage(Type host)
    {
        using (var source = new CancellationTokenSource())
        {
            var controller = Blank(host);
            var input = Blank(K("Diagnostics.RuntimeRequest"));
            Set(controller, "request", input);
            Set(input, "Scenario", "cavalier-own-cold");
            Set(input, "RunId", "cav08-interrupt-cold-01");
            Set(controller, "passageStop", source.Token);
            var error = new OperationCanceledException(source.Token);
            Check(!(bool)Call(controller, "PassageCancelled", error), "an unsolicited interruption remains a failure");
            source.Cancel();
            Check((bool)Call(controller, "PassageCancelled", error) &&
                !(bool)Call(controller, "PassageCancelled", new OperationCanceledException(new CancellationToken(true))),
                "only the disposable session's exact cancellation may finish it early");
            Set(input, "RunId", "cav08-recover-cold-01");
            Check(!(bool)Call(controller, "PassageCancelled", error), "an interrupted recovery cannot pass");
        }
        foreach (var test in new[] { "complete", "stop", "lost" })
        using (var cancel = new CancellationTokenSource())
        {
            int observations = 0;
            var evidence = new JObject();
            var watch = (IEnumerator)Call(host, "WatchPassage", evidence, cancel.Token,
                (Func<bool>)(() => ++observations == 1 || test != "lost"));
            bool stopped = false, lost = false;
            try { while (watch.MoveNext()) { if (test == "stop") cancel.Cancel(); } }
            catch (OperationCanceledException e) { stopped = cancel.IsCancellationRequested && e.CancellationToken == cancel.Token; }
            catch (InvalidOperationException) { lost = true; }
            finally { ((IDisposable)watch).Dispose(); }
            Check((bool)evidence["unwound"] && stopped == (test == "stop") && lost == (test == "lost") &&
                (bool)evidence["completed"] == (test == "complete") && observations == (test == "complete" ? 30 : test == "lost" ? 2 : 1),
                "mounted observation " + test + " has its own outcome and unwinds");
        }
    }

    // ---- requests and plans
    static void Requests()
    {
        Type request = K("Diagnostics.RuntimeRequest"), selection = K("Diagnostics.CavalierPlanSelection"), host = K("Diagnostics.RuntimeAutomationHost"); MethodInfo admission = request.GetMethod("ValidateLegacyNoSaveRequest", F);
        Func<object, string> errors = input => { var found = new List<string>(); admission.Invoke(JsonConvert.DeserializeObject(JsonConvert.SerializeObject(input), request), new object[] { found }); return string.Join(" | ", found.ToArray()); };
        Func<string, string, string, string, string, string, object> cold = (scenario, run, producer, slot, leaf, mark) => new { Scenario = scenario, RunId = run, CavalierCold = new { ProducerRunId = producer, MainId = "main", OwnerId = "owner", PetId = "horse", ChargeTargetId = mark,
            Manual = new { FileName = leaf, InternalName = slot, Length = 13, GameName = "private", GameId = "c720d987-8286-4ab2-9d18-346802bf7522", Area = new string('f', 32), Sha256 = new string('d', 64) } } };
        const string foe = "c720d987-8286-4ab2-9d18-346802bf7521", own = "Manual_2_KMC_CAV_OWN.zks"; string[] runs = { "cav08-own-cold-01", "cav08-own-cold-02", "cav08-own-cold-03", "cav08-own-cold-04", "cav08-own-cold-05", "cav08-own-cold-06", "cav08-lion-cold-01", "cav08-own-cold-07", "cav08-own-cold-08", "cav08-own-cold-09", "cav08-own-cold-10", "cav08-lion-cold-03" }, writers = { First, "cav08-plan-own-save-02", First, "cav08-plan-own-save-02", "cav08-plan-own-save-03", "cav08-plan-own-save-03", "cav08-plan-lion-keep-01", "cav08-plan-own-save-04", "cav08-plan-own-save-04", "cav08-plan-own-save-05", "cav08-plan-own-save-05", "cav08-plan-lion-keep-03" };
        var attached = new JObject();
        var guardRecord = new JObject();
        guardRecord["peace"] = new JArray(0, 1);
        var holder = Blank(host);
        Set(holder, "publicEvidence", guardRecord);
        Call(holder, "BindPublicEvidence", attached);
        Call(holder, "BindPublicEvidence", attached);
        ((JArray)guardRecord["peace"]).Add(1);
        ((JArray)guardRecord["peace"]).Add(0);
        Check(ReferenceEquals(guardRecord, attached["public"]) && JToken.DeepEquals(JObject.Parse(attached.ToString())["public"]["peace"], new JArray(0, 1, 1, 0)),
            "the result still observes the guard release after the final save drain");
        Func<string, string, string, string, object> observe = (scenario, run, producer, mark) => new {
            Scenario = scenario, RunId = run, CavalierCold = new { ProducerRunId = producer, MainId = "main",
                OwnerId = "owner", PetId = "horse", PawOwnerId = "second", PawPetId = "dog", ChargeTargetId = mark,
                Manual = new { FileName = "Manual_1_KMC_CAV.zks", InternalName = "KMC_CAV", Length = 13,
                    GameName = "private", GameId = "c720d987-8286-4ab2-9d18-346802bf7522", Area = new string('f', 32), Sha256 = new string('d', 64) } } };
        const string comparisonRead = "cavalier-mammoth-cold", comparisonName = "cav08-mammoth-cold-01", saved = "cav08-mammoth-save-01";
        Check(errors(new { Scenario = "cavalier-mammoth-save", RunId = saved }) == "" &&
            errors(observe(comparisonRead, comparisonName, saved, foe)) == "" &&
            errors(observe("cavalier-public-cold","cav08-public-cold-01","cav08-public-create-01",null)) == "",
            "the private offer accepts both matched routes");
        Check(errors(observe(comparisonRead, comparisonName, saved, null)) != "" && errors(observe(comparisonRead, comparisonName, "cav08-mammoth-save-02", foe)) != "" &&
            errors(observe(comparisonRead, comparisonName, "cav08-public-create-01", foe)) != "" &&
            errors(observe("cavalier-public-cold","cav08-public-cold-01",saved,foe)) != "", "comparison is separate from PUB");
        foreach (var suffix in new[] { "03", "04" })
        {
            var mammoth = "cav08-mammoth-save-" + suffix;
            Check(errors(new { Scenario = "cavalier-mammoth-save", RunId = mammoth }) == "" &&
                errors(observe(comparisonRead, "cav08-mammoth-cold-" + suffix, mammoth, foe)) == "" &&
                errors(observe(comparisonRead, "cav08-mammoth-cold-" + suffix, saved, foe)) != "",
                "fresh comparison needs its own writer " + suffix);
            foreach (var name in new[] { "public-cold", "removal" })
            {
                var scenario = "cavalier-" + name;
                var id = "cav08-" + name + "-";
                Check(errors(observe(scenario, id + suffix, "cav08-public-create-05", null)) == "" &&
                    errors(observe(scenario, id + suffix, "cav08-public-create-06", null)) == "" &&
                    errors(observe(scenario, id + suffix, "cav08-public-create-04", null)) != "" &&
                    errors(observe(scenario, id + "01", "cav08-public-create-05", null)) != "",
                    "creation and load belong to the same batch " + id + suffix);
            }
        }
        var more = new[] { "cav08-own-cold-19", "cav08-own-cold-20", "cav08-own-cold-21", "cav08-own-cold-22", "cav08-lion-cold-04", "cav08-lion-cold-05",
            "cav08-own-cold-23", "cav08-own-cold-24", "cav08-own-cold-25", "cav08-own-cold-26", "cav08-lion-cold-06", "cav08-lion-cold-07",
            "cav08-own-cold-27", "cav08-own-cold-28", "cav08-own-cold-29", "cav08-own-cold-30", "cav08-lion-cold-08", "cav08-lion-cold-09",
            "cav08-own-cold-31", "cav08-own-cold-32", "cav08-own-cold-33", "cav08-own-cold-34", "cav08-lion-cold-10", "cav08-lion-cold-11" };
        var producers = new[] { "cav08-plan-own-save-10", "cav08-plan-own-save-10", "cav08-plan-own-save-11", "cav08-plan-own-save-11", "cav08-plan-lion-keep-04", "cav08-plan-lion-keep-05",
            "cav08-plan-own-save-12", "cav08-plan-own-save-12", "cav08-plan-own-save-13", "cav08-plan-own-save-13", "cav08-plan-lion-keep-06", "cav08-plan-lion-keep-07",
            "cav08-plan-own-save-14", "cav08-plan-own-save-14", "cav08-plan-own-save-15", "cav08-plan-own-save-15", "cav08-plan-lion-keep-08", "cav08-plan-lion-keep-09",
            "cav08-plan-own-save-16", "cav08-plan-own-save-16", "cav08-plan-own-save-17", "cav08-plan-own-save-17", "cav08-plan-lion-keep-10", "cav08-plan-lion-keep-11" };
        for (int i = 0; i < more.Length; i++)
        {
            string run = more[i], producer = producers[i];
            var route = i % 6;
            Check(errors(cold("cavalier-own-cold", run, producer, "KMC_CAV_OWN", own, foe)) == "" &&
                errors(cold("cavalier-own-cold", run, producers[(i+2)%more.Length], "KMC_CAV_OWN", own, foe)) != "" &&
                (bool)Call(request, "OwnTurns", run) == (route == 1 || route == 3) &&
                (bool)Call(request, "IsPlanRun", producer) && (bool)Call(request, "OwnWriter", producer) &&
                (bool)Call(request, "LoadsLion", run) == (route >= 4) &&
                ((string)Call(request, "FoundationHash", producer) == Foundation) == (route == 2 || route == 3 || route == 5),
                run + " loads only " + producer + " with the declared mode and foundation");
        }
        Passage(host);
        foreach (var kind in new[] { "transfer", "interrupt", "recover" })
            foreach (var suffix in new[] { "01", "02" })
            {
                var id = "cav08-" + kind + "-cold-" + suffix;
                var writer = "cav08-plan-own-save-" + (suffix == "01" ? "15" : "17");
                var other = "cav08-plan-own-save-" + (suffix == "01" ? "17" : "15");
                Check(errors(cold("cavalier-own-cold", id, writer, "KMC_CAV_OWN", own, foe)) == "" &&
                    errors(cold("cavalier-own-cold", id, other, "KMC_CAV_OWN", own, foe)) != "" &&
                    !(bool)Call(request, "OwnWriter", id) && !(bool)Call(request, "OwnTurns", id) &&
                    !(bool)Call(request, "LoadsLion", id) && !(bool)Call(request, "LoadsMark", id),
                    id + " permits only its declared read-only RT checkpoint");
            }
        for (int i = 0; i < runs.Length; i++)
            Check(errors(cold("cavalier-own-cold", runs[i], writers[i], "KMC_CAV_OWN", own, foe)) == "" && errors(cold("cavalier-own-cold", runs[i], writers[(i + 1) % 2], "KMC_CAV_OWN", own, foe)) != "" && (bool)Call(request, "OwnTurns", runs[i]) == (i == 2 || i == 3 || i == 5 || i == 8 || i == 10),
                runs[i] + " loads the Manual of " + writers[i] + " and of no other run");
        foreach (var wrong in new[] {
            cold("cavalier-own-cold", "cav08-lion-cold-02", "cav08-plan-lion-keep-02", "KMC_CAV_OWN", own, foe),
            cold("cavalier-own-cold", "cav08-lion-cold-03", "cav08-plan-lion-keep-01", "KMC_CAV_OWN", own, foe),
            cold("cavalier-own-cold", "cav08-own-cold-05", First, "KMC_CAV_OWN", own, foe), cold("cavalier-own-cold", "cav08-own-cold-07", writers[4], "KMC_CAV_OWN", own, foe), cold("cavalier-own-cold", runs[0], writers[4], "KMC_CAV_OWN", own, foe), cold("cavalier-party-cold", runs[0], First, "KMC_CAV_OWN", own, foe), cold("cavalier-own-cold", runs[0], "cav03-party-save-01", "KMC_CAV_OWN", own, foe),
            cold("cavalier-own-cold", runs[0], First, "KMC_CAV_PARTY", "Manual_2_KMC_CAV_PARTY.zks", foe), cold("cavalier-own-cold", runs[0], First, "KMC_CAV", "Manual_1_KMC_CAV.zks", foe), cold("cavalier-own-cold", runs[0], First, "KMC_CAV_OWN", own, null), cold("cavalier-own-cold", runs[0], First, "KMC_CAV_OWN", own, "horse"),
            cold("cavalier-party-cold", "cav03-party-cold-01", "cav03-party-save-01", "KMC_CAV_OWN", own, foe) })
            Check(errors(wrong) != "", "a cold request with another run, scenario, producer, Manual or hostile is refused: " + errors(wrong));

        Func<string, string> hash = text => (string)Call(selection, "Hash", text);
        Func<string, string, string, string> read = (name, plan, manifest) =>
        {
            object s = Activator.CreateInstance(selection); Set(s, "Name", (string)JObject.Parse(plan)["name"]); Set(s, "Text", plan); Set(s, "Manifest", manifest.Replace("HASH", hash(plan))); Set(s, "Sha256", hash(plan)); Set(s, "ManifestSha256", hash(manifest.Replace("HASH", hash(plan))));
            return Refused(() => Call(host, "PlanListed", s, name));
        };
        const string save = "{\"name\":\"own-save\",\"steps\":[{\"do\":\"mode\"},{\"do\":\"save\"}]}", none = "{\"name\":\"own-save\",\"steps\":[{\"do\":\"mode\"}]}", twice = "{\"name\":\"own-save\",\"steps\":[{\"do\":\"save\"},{\"do\":\"save\"}]}";
        Func<string, string, string> row = (run, leaf) => "{\"schema\":1,\"plans\":[{\"name\":\"own-save\",\"sha256\":\"HASH\",\"runs\":[\"" + run + "\"]" + (leaf == null ? "" : ",\"save\":\"" + leaf + "\"") + "}]}";
        Check(read(First, save, row(First, own)) == null, "the declared writer with its declared leaf and one save step is read");
        const string lion = "cav08-plan-lion-keep-01";
        const string ordinary = "cav08-plan-lion-keep-03", diagnostic = "cav08-plan-lion-keep-02";
        Check(read(ordinary, save.Replace("own-save", "lion-keep"), row(ordinary, own).Replace("\"own-save\"", "\"lion-keep\"")) == null, "ordinary Lion writer");
        Check(read(diagnostic, save.Replace("own-save", "lion-keep"), row(diagnostic, own).Replace("\"own-save\"", "\"lion-keep\"")) != null, "no diagnostic writer");
        Check(read(lion, save.Replace("own-save", "lion-keep"), row(lion, own).Replace("\"own-save\"", "\"lion-keep\"")) == null, "one declared Lion save");
        Check(read(lion, save, row(lion, own)) != null, "the Lion run cannot select own-save");
        const string named = "{\"name\":\"own-saved\",\"steps\":[{\"do\":\"save\"}]}"; Check(read(First, named, row(First, own).Replace("own-save", "own-saved")) != null, "a writer's plan of another name is refused, whatever its row says");
        foreach (var wrong in new[] { new[] { First, save, null, "without its declared leaf" }, new[] { First, save, "Manual_2_KMC_CAV_PARTY.zks", "with another run's leaf" }, new[] { First, none, own, "without the step" }, new[] { First, twice, own, "with two save steps" },
            new[] { "cav08-plan-own-save-06", save, own, "as an undeclared run" }, new[] { "cav05-plan-lion-call-01", save, null, "in another plan's run" }, new[] { "cav05-plan-lion-call-01", none, own, "as a leaf declared for another run" } })
            Check(read(wrong[0], wrong[1], row(wrong[0], wrong[2])) != null, "the save step is refused " + wrong[3]);
    }

    // ---- the authority: the same one-load one-write plan, under its own leaf only, on real files in the caller's folder
    static void Authority(string manual, string folder)
    {
        Type scopes = K("Diagnostics.PersistenceSaveAuthorization"), descriptor = K("Diagnostics.RuntimeSaveDescriptor"), target = K("Diagnostics.RuntimeSaveTarget"), operations = K("Diagnostics.RuntimeSaveOperation");
        const string game = "c720d987-8286-4ab2-9d18-346802bf7522"; string area = new string('f', 32);
        object input = Activator.CreateInstance(descriptor); foreach (var pair in new Dictionary<string, object> { { "FileName", "Manual_1_KMC_CAV.zks" }, { "InternalName", "KMC_CAV" }, { "Sha256", Foundation }, { "Area", area }, { "GameId", game }, { "GameName", "private" } }) Set(input, pair.Key, pair.Value);
        Func<string, object> open = run =>
        {
            string root = Path.Combine(folder, "runtime-staging", "persistence-" + run); Directory.CreateDirectory(Path.Combine(root, "Saved Games")); Directory.CreateDirectory(Path.Combine(root, "Areas")); File.Copy(manual, Path.Combine(root, "Saved Games", "Manual_1_KMC_CAV.zks"), true);
            return Call(scopes, "ForChargeCheckpoint", root, run, input);
        };
        foreach (string run in new[] { "cav08-plan-own-save-03", "cav08-plan-own-save-05", "cav08-plan-own-save-06", "cav08-own-cold-01", "cav05-plan-lion-call-01" }) Check(Refused(() => open(run)) == null ? false : true, "ordinary foundation grants no write authority for " + run);
        object scope = open(First); Func<string, object> read = name => { var p = scopes.GetProperty(name, F); return p.GetValue(scope, null); };
        Check((bool)read("OwnCheckpoint") && !(bool)read("PartyCheckpoint") && !(bool)read("ChargeCheckpoint") && (string)read("CheckpointLeaf") == "Manual_2_KMC_CAV_OWN.zks" && (string)read("CheckpointName") == "KMC_CAV_OWN", "the writer's authority is of its own kind, with its own name and leaf");
        string saves = (string)read("Root");
        Func<string, string, object> at = (leaf, name) => { object t = Activator.CreateInstance(target); foreach (var pair in new Dictionary<string, object> { { "FileName", leaf }, { "InternalName", name }, { "FullPath", Path.Combine(saves, leaf) }, { "SaveType", "Manual" }, { "GameId", game }, { "GameName", "private" }, { "Area", area } }) Set(t, pair.Key, pair.Value); return t; };
        Func<string, object, string> ask = (operation, t) => (string)Call(scope, "AuthorizeNativeRequest", Enum.Parse(operations, operation), t, saves);
        object old = at("Manual_1_KMC_CAV.zks", "KMC_CAV"), fresh = at("Manual_2_KMC_CAV_OWN.zks", "KMC_CAV_OWN");
        Check(ask("Write", fresh) != null && Refused(() => Call(scope, "ReserveCavalierSpentManual", input, 2)) != null, "nothing can be reserved or written before the foundation was loaded");
        Check(ask("Load", old) == null && ask("Load", old) != null, "the foundation is loaded once");
        Check(ask("Write", fresh) != null && ask("Write", old) != null, "nothing can be written before the slot was reserved, and never the foundation");
        Check(Refused(() => Call(scope, "ReserveCavalierSpentManual", input, 3)) != null && Refused(() => Call(scope, "ReserveCavalierSpentManual", input, 2)) == null && Refused(() => Call(scope, "ReserveCavalierSpentManual", input, 2)) != null, "only the native slot two is reserved, and once");
        Check(ask("Write", at("Manual_2_KMC_CAV_PARTY.zks", "KMC_CAV_PARTY")) != null && ask("Write", at("Manual_3_KMC_CAV_OWN.zks", "KMC_CAV_OWN")) != null && ask("Write", old) != null, "another leaf is refused after the reservation");
        Check(ask("Write", fresh) == null && ask("Write", fresh) != null, "the one declared leaf is admitted for one write");
        using ((IDisposable)Call(scope, "BeginWrite", fresh, saves)) { Check(Refused(() => Call(scope, "BeginWrite", fresh, saves)) != null, "a second native write cannot begin"); }
    }

    // ---- the step itself, on the product's own iterator
    static readonly HashSet<string> gone = new HashSet<string>(); static string taking; static readonly List<string> log = new List<string>();
    static bool Holds(string name) { return !gone.Contains(name); }
    public static bool Peace(ref bool __result) { __result = Holds("peace"); return false; }
    public static bool Idle(ref bool __result) { __result = Holds("orders"); return false; }
    public static bool Settled(ref bool __result) { __result = Holds("controls"); return false; }
    public static bool Dialog(ref bool __result) { __result = !Holds("dialog"); return false; }
    public static bool Paused(ref bool __result) { __result = !Holds("pause"); return false; }
    public static bool Scene(ref bool __result) { __result = !Holds("cutscene"); return false; }
    public static bool Screen(ref Kingmaker.GameModes.GameModeType __result) { __result = Holds("mode") ? Kingmaker.GameModes.GameModeType.Default : Kingmaker.GameModes.GameModeType.Dialog; return false; }
    static Kingmaker.EntitySystem.Persistence.LoadingProcess process; public static Kingmaker.EntitySystem.Persistence.LoadingProcess Process() { return process; }
    public static bool Loading(ref bool __result) { __result = !Holds("loading"); return false; }
    public static bool Pending(ref bool __result) { __result = !Holds("pending"); return false; }
    public static bool Waiting(ref bool __result) { __result = !Holds("wait"); return false; }
    public static bool Effects(ref bool __result) { __result = Holds("effects"); return false; }
    public static bool Allowed(ref bool __result) { __result = Holds("native"); return false; }
    public static bool Marks(ref int __result) { __result = Holds("mark") ? 0 : 1; return false; }
    public static bool Skip() { return false; }
    // The custody is asked between the wait and the write: whatever goes, goes there.
    public static bool Live() { log.Add("live"); if (taking != null) { gone.Add(taking); taking = null; } if (gone.Contains("custody")) throw new InvalidOperationException("custody"); return false; }
    // These four ask the engine for its frame or its objects and cannot be patched outside it: the step's own calls of them come here instead.
    public static JObject State(object host, Game game, object graph, UnitEntityData[] all, bool whole) { if (!whole) throw new InvalidOperationException("Partial checkpoint"); log.Add("state"); return new JObject(); }
    public static void Write(object host, Game game, JObject observed) { log.Add("write"); }
    static int polls; public static bool Poll(object host, Game game, object graph) { log.Add("poll"); return ++polls >= 3; }
    public static IEnumerable<Harmony12.CodeInstruction> Here(IEnumerable<Harmony12.CodeInstruction> code)
    {
        foreach (var i in code)
        {
            var called = i.operand as MethodInfo; string to = called == null ? null : called.Name == "OwnLook" ? "State" : called.Name == "WriteCavalierCheckpoint" ? "Write" : called.Name == "PollChallengeCheckpoint" ? "Poll" : called.Name == "get_Instance" && called.ReturnType == typeof(Kingmaker.EntitySystem.Persistence.LoadingProcess) ? "Process" : null;
            if (to != null) { if (to != "Process") rewritten++; i.opcode = System.Reflection.Emit.OpCodes.Call; i.operand = typeof(CavalierOwnProbe).GetMethod(to, F); }
            yield return i;
        }
    }
    static int rewritten;
    public static bool Units(ref UnitEntityData[] __result) { __result = new UnitEntityData[0]; return false; }
    public static bool Challenge(ref JObject __result) { __result = new JObject(); return false; }
    public static int Die(int rolls, Kingmaker.RuleSystem.DiceType dice) { return rolls; }

    static void Step()
    {
        Type type = K("Diagnostics.RuntimeAutomationHost"), service = K("Diagnostics.DiagnosticCombatTargetService"), probe = K("Diagnostics.NativeModeTransitionProbe"), ledger = K("Integration.CavalierChallengeService").GetProperty("Current", F).PropertyType;
        var harmony = Harmony12.HarmonyInstance.Create("kmc.test.cavalier.own"); Action<MethodBase, string> stub = (method, with) => { if (method == null) throw new MissingMethodException(with); try { harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierOwnProbe).GetMethod(with, F)), null, null); } catch (Exception error) { throw new InvalidOperationException("stub " + with + " of " + method.DeclaringType.Name + "." + method.Name, error); } };
        FieldInfo instance = typeof(Game).GetField("s_Instance", F); object held = null; process = (Kingmaker.EntitySystem.Persistence.LoadingProcess)Blank(typeof(Kingmaker.EntitySystem.Persistence.LoadingProcess));
        try
        {
            stub(typeof(Game).GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), "Skip"); held = instance.GetValue(null);
            foreach (var pair in new Dictionary<string, string> { { "PlanPeace", "Peace" }, { "PlanIdle", "Idle" }, { "PlanControlsSettled", "Settled" }, { "CavalierDialogShown", "Dialog" }, { "PlanLive", "Live" }, { "PlanTick", "Skip" }, { "IsLoadingProcessActive", "Loading" }, { "SaveCommitting", "Pending" }, { "SaveWaits", "Waiting" }, { "PartyUnits", "Units" }, { "ObserveChallenge", "Challenge" } }) stub(type.GetMethod(pair.Key, F), pair.Value);
            rewritten = 0; foreach (var method in type.GetNestedTypes(F).SelectMany(t => t.GetMethods(F | BindingFlags.DeclaredOnly).Where(m => t.Name.StartsWith("<PlanSave>") && m.Name == "MoveNext" || m.Name.StartsWith("<PlanSave>")))) harmony.Patch(method, null, null, new Harmony12.HarmonyMethod(typeof(CavalierOwnProbe).GetMethod("Here", F)));
            Check(rewritten == 4, "the step records twice, writes in one place and waits for its one write (" + rewritten + " calls)");
            stub(typeof(Game).GetProperty("IsPaused", F).GetGetMethod(), "Paused"); stub(typeof(Game).GetProperty("CutsceneLock", F).GetGetMethod(), "Scene"); stub(typeof(Game).GetProperty("CurrentMode", F).GetGetMethod(), "Screen");
            stub(typeof(Kingmaker.EntitySystem.Persistence.LoadingProcess).GetProperty("IsLoadingInProcess", F).GetGetMethod(), "Loading");
            stub(K("Integration.NativePersistenceIsolation").GetProperty("HasPendingWrites", F).GetGetMethod(true), "Pending"); stub(typeof(Kingmaker.EntitySystem.Persistence.SaveManager).GetMethod("IsSaveAllowed", F), "Allowed"); stub(K("Integration.MountedPersistenceService").GetMethod("SaveEffectsReady", F), "Effects"); stub(ledger.GetProperty("Count", F).GetGetMethod(true), "Marks");
            var game = (Game)Blank(typeof(Game)); Set(game, "SaveManager", Blank(typeof(Game).GetProperty("SaveManager", F) != null ? typeof(Game).GetProperty("SaveManager", F).PropertyType : typeof(Game).GetField("SaveManager", F).FieldType)); instance.SetValue(null, game);
            Func<string, string, string> run = (taken, scenario) =>
            {
                gone.Clear(); taking = taken; log.Clear(); polls = 0; object host = Blank(type), admission = Blank(K("Diagnostics.CavalierCombatFixtureAdmission")), request = Blank(K("Diagnostics.RuntimeRequest")); Set(request, "Scenario", scenario); Set(request, "RunId", First); Set(admission, "request", request);
                Set(host, "request", request);
                var kept = (UnitEntityData)Blank(typeof(UnitEntityData)); Set(kept, "UniqueId", "kept"); Set(kept, "Descriptor", Blank(typeof(Kingmaker.UnitLogic.UnitDescriptor))); Set(kept.Descriptor, "Unit", kept); var print = (Kingmaker.Blueprints.BlueprintUnit)Blank(typeof(Kingmaker.Blueprints.BlueprintUnit)); print.AssetGuid = "kept"; Set(kept.Descriptor, "Blueprint", print);
                Set(host, "persistence", Blank(K("Integration.MountedPersistenceService"))); object first = Blank(service), second = Blank(service), mode = Blank(probe); Set(mode, "TemporaryValue", false); Set(admission, "Rider", kept); Set(first, "target", kept); Set(host, "fixtureAdmission", admission); Set(host, "fixtureEvidence", new JObject()); Set(host, "fixtureTargets", first); Set(host, "planKept", kept); Set(host, "partyPeaceHeld", true); Set(host, "planMode", mode);
                object trace = Activator.CreateInstance(K("Diagnostics.CavalierPlanTrace"), F, null, new object[] { typeof(CavalierOwnProbe).GetMethod("Die", F), (Func<UnitEntityData, string>)(u => null), (Func<int>)(() => 1), (Func<bool>)(() => true), new UnitEntityData[0], (Func<Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon, Kingmaker.UnitLogic.Commands.Base.UnitCommand>)(a => null) }, null); Set(host, "planTrace", trace);
                if (taken == "die") Call(trace, "Declare", null, "*", "1d20", new[] { 5 }); if (taken == "turns") Set(mode, "TemporaryValue", true); if (taken == "no-mode") Set(host, "planMode", null); if (taken == "no-hostile") Set(host, "planKept", null); if (taken == "replaced") Set(first, "target", Blank(typeof(UnitEntityData)));
                if (taken == "second") { Set(second, "target", Blank(typeof(UnitEntityData))); Set(host, "challengeBystander", second); } if (taken == "guard") Set(host, "partyPeaceHeld", false); if (taken == "earlier") Set(host, "checkpointDescriptor", Blank(typeof(Kingmaker.EntitySystem.Persistence.SaveInfo)));
                var result = new JObject(); object live = Delegate.CreateDelegate(typeof(Action), host, type.GetMethod("PlanLive", F)); string why = null;
                try { var flat = (IEnumerator)type.GetMethod("PlanFlatten", F).Invoke(null, new[] { type.GetMethod("PlanSave", F).Invoke(host, new object[] { game, null, result }), (Action)(() => { }) }); for (int i = 0; flat.MoveNext(); i++) if (i > 20) throw new InvalidOperationException("never ended"); }
                catch (InvalidOperationException error) { why = error.Message; } finally { ((IDisposable)trace).Dispose(); }
                return (why ?? "saved " + (result["atSave"] != null && result["committed"] != null)) + " / " + string.Join(",", log.ToArray());
            };
            string good = run(null, "cavalier-plan"); Check(good == "saved True / live,state,write,poll,poll,poll,live,state", "a quiet world is written once, from the record of the same moment, and asked again after it: " + good);
            foreach (string taken in new[] { "peace", "orders", "controls", "die", "turns", "no-mode", "pause", "dialog", "cutscene", "mode", "no-hostile", "replaced", "second", "guard", "mark", "loading", "pending", "earlier", "native", "effects", "wait", "custody" })
            { string got = run(taken, "cavalier-plan"); Check(!got.Contains("write") && !got.StartsWith("saved"), "nothing is written when this goes before the write, " + taken + ": " + got); }
            string foreign = run(null, "cavalier-party-save"); Check(foreign.Contains("declares no save") && !foreign.Contains("write"), "a run that declares no save writes none");
        }
        finally { harmony.UnpatchAll("kmc.test.cavalier.own"); instance.SetValue(null, held); }
    }

    public static int Run(Assembly product, string manual, string folder)
    {
        kmc = product; passed = failed = 0; Requests(); if (manual != null) Authority(manual, folder); Step();
        var host = K("Diagnostics.RuntimeAutomationHost");
        const string active = "cav08-mark-cold-01", source = "cav08-plan-mark-save-01", cold = "cavalier-own-cold";
        int claimed = 0;
        Action custody = () => claimed++;
        Call(host, "RequireMarkCustody", cold, active, source, true, null, custody);
        Check(claimed == 1, "Paid reload requires the exact live read-only scope during combat");
        Check(Refused(() => Call(host, "RequireMarkCustody", cold, active, source, true, null,
            (Action)(() => { throw new InvalidOperationException("lost"); }))) == "lost", "Paid reload cannot continue on lost party custody");
        Check(Refused(() => Call(host, "RequireMarkCustody", cold, active, source, false, null, custody)) != null &&
            Refused(() => Call(host, "RequireMarkCustody", cold, active, source, true, "saving", custody)) != null &&
            Refused(() => Call(host, "RequireMarkCustody", cold, active, "cav08-plan-mark-save-02", true, null, custody)) != null &&
            Refused(() => Call(host, "RequireMarkCustody", "cavalier-plan", active, source, true, null, custody)) != null &&
            Refused(() => Call(host, "RequireMarkCustody", cold, "cav08-lion-cold-01", "cav08-plan-lion-keep-01", true, null, custody)) != null &&
            claimed == 1, "No combat exception for a Lion, wrong writer, phase loss, pending write or other route");
        // Mask 6 is a recorded participant with settled controls, no effects and no pair.
        // A rider already scrolling as the last effect ends still needs a native End.
        for (int mask = 0; mask < 16; mask++)
        {
            var finish = (bool)Call(host, "OwnTurnComplete", (mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, (mask & 8) != 0);
            Check(finish == (mask == 6), "OWN cold turn finish with effects, settled, participant, paired mask " + mask);
            var ended = (bool)Call(host, "OwnActorsEnded", (mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, (mask & 8) != 0);
            Check(ended == (mask == 13), "OWN finalized, split, rider ended, mount ended mask " + mask);
        }
        Console.WriteLine("  Cavalier own-state guard: PASS=" + passed + " FAIL=" + failed); return failed;
    }
}
