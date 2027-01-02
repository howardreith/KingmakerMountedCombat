using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Runtime.Serialization;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic.FactLogic;

// The entry names no game type, so it can load before the resolver stands.
internal static class RangerAdmissionEntry
{
    private static string managed;

    private static int Main(string[] arguments)
    {
        managed = arguments[0];
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        return Play(arguments[1]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Play(string product) { return RangerAdmissionProbe.Play(product); }

    private static Assembly Resolve(object sender, ResolveEventArgs wanted)
    {
        foreach (var folder in new[] { managed, Path.Combine(managed, "UnityModManager") })
        {
            var path = Path.Combine(folder, new AssemblyName(wanted.Name).Name + ".dll");
            if (File.Exists(path)) return Assembly.LoadFrom(path);
        }
        return null;
    }
}

// The compiled product's own HorseCompanionBlueprintService on genuine Kingmaker blueprints made without the engine: it takes the Ranger
// list as registration does, then offers, withdraws and rolls back its two companions. No game is started and nothing is saved.
internal static class RangerAdmissionProbe
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static int passed, failed, nextPointer = 1000;

    internal static int Play(string product)
    {
        Run(Assembly.LoadFrom(product));
        Console.WriteLine("TOTAL PASS=" + passed + " FAIL=" + failed);
        return failed == 0 ? 0 : 1;
    }

    private sealed class Recorder : RealProxy
    {
        internal readonly List<string> Lines = new List<string>();
        internal Recorder(Type contract) : base(contract) { }
        public override IMessage Invoke(IMessage message)
        {
            var call = (IMethodCallMessage)message;
            Lines.Add(call.MethodName + ": " + string.Join(" ", call.Args.Select(value => value is Exception ? ((Exception)value).Message : value as string)));
            return new ReturnMessage(null, null, 0, call.LogicalCallContext, call);
        }
    }

    private static void Check(bool condition, string name) { Console.WriteLine((condition ? "PASS " : "FAIL ") + name); if (condition) passed++; else failed++; }

    // A blueprint made without the engine has no native object, which Unity's equality reads as destroyed; a distinct pointer that nothing
    // follows makes it a live one.
    private static T New<T>(string id) where T : BlueprintScriptableObject
    {
        var value = Live<T>(); value.AssetGuid = id; value.ComponentsArray = new BlueprintComponent[0]; return value;
    }
    private static T Live<T>() where T : UnityEngine.Object
    {
        var value = (T)FormatterServices.GetUninitializedObject(typeof(T));
        typeof(UnityEngine.Object).GetField("m_CachedPtr", Any).SetValue(value, new IntPtr(++nextPointer));
        return value;
    }
    private static BlueprintFeature Companion(string id, string unit)
    {
        var feature = New<BlueprintFeature>(id); var add = Live<AddPet>(); add.Pet = New<BlueprintUnit>(unit);
        feature.ComponentsArray = new BlueprintComponent[] { add };
        return feature;
    }

    private static readonly string[] CallOfTheWild = { "472091361cf118049a2b4339c4ea836a", "f894e003d31461f48a02f5caec4e3359", "e992949eba096644784592dc7f51a5c7",
        "aa92fea676be33d4dafd176d699d7996", "2ee2ba60850dd064e8b98bf5c2c946ba", "ece6bde3dfc76ba4791376428e70621a", "67a9dc42b15d0954ca4689b13e8dedea" };
    private static readonly string[] Native = { "472091361cf118049a2b4339c4ea836a", "f6f1cdcc404f10c4493dc1e51208fd6f", "afb817d80b843cc4fa7b12289e6ebe3d",
        "f9ef7717531f5914a9b6ecacfad63f46", "f894e003d31461f48a02f5caec4e3359", "e992949eba096644784592dc7f51a5c7", "aa92fea676be33d4dafd176d699d7996",
        "2ee2ba60850dd064e8b98bf5c2c946ba", "6adc3aab7cde56b40aa189a797254271", "ece6bde3dfc76ba4791376428e70621a", "126712ef923ab204983d6f107629c895",
        "67a9dc42b15d0954ca4689b13e8dedea" };

    // One installation at the moment of registration.
    private sealed class World
    {
        internal readonly LibraryScriptableObject Library = Live<LibraryScriptableObject>();
        internal readonly List<BlueprintScriptableObject> All = new List<BlueprintScriptableObject>();
        internal readonly BlueprintFeatureSelection Selection = New<BlueprintFeatureSelection>("ee63330662126374e8785cc901941ac7");
        internal readonly BlueprintFeature[] Original, Features;
        internal readonly BlueprintFeature Horse = New<BlueprintFeature>("7db7c50677e39f09feef56f3831fc723"), Dog = New<BlueprintFeature>("5c8e2b9a417f4d63a1d07e3bf26c9184");
        internal readonly Recorder Log; internal readonly object Service; private readonly Type type;

        internal World(Assembly product, string[] ids, bool maximus, bool ridingDog)
        {
            Original = ids.Select(id => New<BlueprintFeature>(id)).Concat(maximus ? new[] { Companion("85e2ff1ed2c64084863a39eadc9baf2c", "2a17d1595ec24e878c5c58c3cb62a29f") } : new BlueprintFeature[0]).ToArray();
            All.AddRange(Original); All.AddRange(Original.SelectMany(item => item.ComponentsArray.OfType<AddPet>()).Select(add => add.Pet)); All.Add(Horse); All.Add(Dog);
            typeof(LibraryScriptableObject).GetField("m_AllBlueprints", Any).SetValue(Library, All);
            typeof(LibraryScriptableObject).GetProperty("BlueprintsByAssetId", Any).SetValue(Library, All.ToDictionary(item => item.AssetGuid));
            Selection.AllFeatures = Original; Selection.Features = Features = new[] { Original[0], Original[Original.Length - 1] };
            type = product.GetType("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService", true);
            Log = new Recorder(product.GetType("KingmakerMountedCombat.Logging.IModLogger", true));
            Service = type.GetConstructors()[0].Invoke(new[] { Log.GetTransparentProxy() });
            Set("blueprintList", All); Set("rangerSelection", Selection); Set("horseFeature", Horse); if (ridingDog) Set("ridingDogFeature", Dog);
        }
        internal void Add(BlueprintScriptableObject item) { All.Add(item); Library.BlueprintsByAssetId.Add(item.AssetGuid, item); }
        internal void Remove(BlueprintScriptableObject item) { All.Remove(item); Library.BlueprintsByAssetId.Remove(item.AssetGuid); }
        internal object Get(string field) { return type.GetField(field, Any).GetValue(Service); }
        internal void Set(string field, object value) { type.GetField(field, Any).SetValue(Service, value); }
        internal object Call(string method, params object[] values) { return type.GetMethod(method, Any).Invoke(Service, values); }
        // Registration's own step; the state that Update sets when all of it succeeded follows.
        internal string Register()
        {
            try { Call("LeaseRangerSelection", Library); }
            catch (TargetInvocationException exception) { return exception.InnerException.GetType().Name + ": " + exception.InnerException.Message; }
            Set("state", Enum.Parse(type.Assembly.GetType("KingmakerMountedCombat.Integration.HorseCompanionBlueprintState", true), "Registered"));
            return null;
        }
        // Its last step destroys the mod's own Unity objects. That is an engine call, refused outside the game; the lists and the library are done by then.
        internal void RollBack()
        {
            try { Call("RollBackPartialRegistration", Library); }
            catch (TargetInvocationException exception) when (exception.InnerException is System.Security.SecurityException && exception.InnerException.StackTrace.Contains("DestroyOwnedObjects")) { }
        }
        internal bool Enable(bool on) { return (bool)Call("SetSelectionEnabled", on); }
        internal object Snapshot(string name) { var snapshot = Call("CaptureSnapshot"); return snapshot.GetType().GetProperty(name).GetValue(snapshot); }
        internal bool Lists(params BlueprintFeature[] added) { return Same(Selection.AllFeatures, Original.Concat(added).ToArray()) && FeaturesUntouched; }
        internal bool FeaturesUntouched { get { return ReferenceEquals(Selection.Features, Features) && ReferenceEquals(Features[0], Original[0]) && ReferenceEquals(Features[1], Original[Original.Length - 1]); } }
    }
    private static bool Same(BlueprintFeature[] values, BlueprintFeature[] expected)
    {
        return values.Length == expected.Length && !values.Where((value, index) => !ReferenceEquals(value, expected[index])).Any();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run(Assembly product)
    {
        foreach (var row in new[] { new { name = "Call of the Wild + Sir Maximus", ids = CallOfTheWild, maximus = true, before = 8 }, new { name = "native + Sir Maximus", ids = Native, maximus = true, before = 13 },
            new { name = "Call of the Wild alone", ids = CallOfTheWild, maximus = false, before = 7 }, new { name = "native alone", ids = Native, maximus = false, before = 12 } })
        {
            var world = new World(product, row.ids, row.maximus, true); var name = row.name + ": ";
            Check(world.Selection.AllFeatures.Length == row.before && world.Register() == null, name + "registration takes the list of " + row.before);
            Check(world.Lists() && (int)world.Snapshot("RangerBaseOptionCount") == row.ids.Length && (int)world.Snapshot("RangerOriginalOptionCount") == row.before &&
                ((string[])world.Snapshot("RangerAddedOptionGuids")).SequenceEqual(row.maximus ? new[] { "85e2ff1ed2c64084863a39eadc9baf2c" } : new string[0]) && (bool)world.Snapshot("RangerOriginalInPlace"), name + "nothing is written yet, and the snapshot names the base and the additions");
            Check(world.Enable(true) && world.Lists(world.Horse, world.Dog) && world.Selection.AllFeatures.Length == row.before + 2 && (bool)world.Snapshot("RangerAppendOwned") && !(bool)world.Snapshot("RangerOriginalInPlace"), name + "enabled offers " + (row.before + 2) + " in the original order, Horse then Riding Dog");
            Check(world.Enable(true) && world.Lists(world.Horse, world.Dog), name + "a repeated enable adds nothing");
            Check(NativeOnly(product, world) == (row.before == 12), name + "the base-only check " + (row.before == 12 ? "accepts" : "refuses"));
            Check(world.Enable(false) && world.Lists() && (bool)world.Snapshot("RangerOriginalInPlace"), name + "disabled leaves the " + row.before + " original objects");
            Check(world.Enable(false) && world.Lists() && world.Enable(true) && world.Lists(world.Horse, world.Dog), name + "enabled again offers one pair");

            // Another mod appends after registration: neither a disable nor a rollback overwrites it.
            var later = world.Selection.AllFeatures.Concat(new[] { Companion("91a863d6310d4215a9bccfc8a0029f01", "91a863d6310d4215a9bccfc8a0029f02") }).ToArray();
            var kept = world.Selection.AllFeatures; world.Selection.AllFeatures = later;
            Check(!world.Enable(false) && ReferenceEquals(world.Selection.AllFeatures, later) && (bool)world.Get("selectionDesired") && world.Log.Lines.Any(line => line.Contains("compare-before-restore")), name + "a later append by another mod blocks the disable and stays");
            var swapped = (BlueprintFeature[])kept.Clone(); swapped[row.before - 1] = New<BlueprintFeature>(world.Original[row.before - 1].AssetGuid); world.Selection.AllFeatures = swapped;
            Check(!world.Enable(false) && ReferenceEquals(world.Selection.AllFeatures, swapped), name + "a later equal-GUID replacement of the last option blocks the disable and stays");
            world.Selection.AllFeatures = kept;
            Check(world.Enable(false) && world.Lists(), name + "with the edit gone the disable succeeds");

            var rolled = new World(product, row.ids, row.maximus, true); rolled.Register(); rolled.Enable(true); rolled.RollBack();
            Check(rolled.Lists() && !rolled.All.Contains(rolled.Horse) && !rolled.Library.BlueprintsByAssetId.ContainsKey(rolled.Dog.AssetGuid) &&
                rolled.Original.All(item => rolled.All.Contains(item)), name + "a rollback returns the original objects and removes only the pair");
            var edited = new World(product, row.ids, row.maximus, true); edited.Register(); edited.Enable(true);
            // Not possible in the game: registration and its rollback are one uninterrupted call. The list is still never overwritten.
            var own = edited.Selection.AllFeatures.Concat(new[] { later.Last() }).ToArray(); edited.Selection.AllFeatures = own; edited.RollBack();
            Check(ReferenceEquals(edited.Selection.AllFeatures, own) && Same(own, edited.Original.Concat(new[] { edited.Horse, edited.Dog, later.Last() }).ToArray()), name + "a rollback never overwrites a list that another mod has extended");

            var horseOnly = new World(product, row.ids, row.maximus, false);
            Check(horseOnly.Register() == null && horseOnly.Enable(true) && horseOnly.Lists(horseOnly.Horse) && horseOnly.Enable(false) && horseOnly.Lists(), name + "without a Riding Dog the Horse alone is offered and withdrawn");
        }

        Withheld(product);
        foreach (var ids in new[] { CallOfTheWild, Native })
        {
            Kept(product, ids, "is not registered", world => world.Library.BlueprintsByAssetId.Remove("85e2ff1ed2c64084863a39eadc9baf2c"));
            Kept(product, ids, "is not the blueprint that the library holds", world => world.Library.BlueprintsByAssetId["85e2ff1ed2c64084863a39eadc9baf2c"] = New<BlueprintFeature>("85e2ff1ed2c64084863a39eadc9baf2c"));
            Kept(product, ids, "0 AddPet", world => world.Original.Last().ComponentsArray = new BlueprintComponent[0]);
            Kept(product, ids, "names no animal", world => world.Original.Last().ComponentsArray.OfType<AddPet>().Single().Pet = null);
            Kept(product, ids, "names an animal that is not registered", world => world.Library.BlueprintsByAssetId.Remove("2a17d1595ec24e878c5c58c3cb62a29f"));
            // A destroyed Unity object is still a reference, but the game treats it as null.
            Kept(product, ids, "is missing", world => typeof(UnityEngine.Object).GetField("m_CachedPtr", Any).SetValue(world.Original.Last(), IntPtr.Zero));
            Kept(product, ids, "AddPet that no longer exists", world => typeof(UnityEngine.Object).GetField("m_CachedPtr", Any).SetValue(world.Original.Last().ComponentsArray.OfType<AddPet>().Single(), IntPtr.Zero));
            Kept(product, ids, "is a list of its own", world => Rename(world, New<BlueprintFeatureSelection>("85e2ff1ed2c64084863a39eadc9baf2c")));
            Kept(product, ids, "is a list of its own", world => Rename(world, New<BlueprintParametrizedFeature>("85e2ff1ed2c64084863a39eadc9baf2c")), ", parametrized");
            // Two long ids that begin alike, and one with a comma: strange, but sound. The evidence still tells them apart.
            var odd = new World(product, ids, false, true); var names = new[] { new string('e', 90) + "1", new string('e', 90) + "2", "one,two" };
            var strange = names.Select((id, index) => Companion(id, "91a863d6310d4215a9bccfc8a0029c0" + index)).ToArray();
            foreach (var item in strange) { odd.Add(item); odd.Add(item.ComponentsArray.OfType<AddPet>().Single().Pet); }
            odd.Selection.AllFeatures = odd.Original.Concat(strange).ToArray(); var taken = odd.Register(); var told = (string[])odd.Snapshot("RangerAddedOptionGuids");
            Check(taken == null && told.Length == 3 && told.Distinct().Count() == 3 && told.All(id => id.Length < 80) && told[2] == "one,two", ids.Length + " + three companions with strange ids: admitted, and named briefly and apart");
            foreach (var pair in Owned(product)) LeftAlone(product, ids, "has an id that belongs to Mounted Combat", world => Rename(world, New<BlueprintFeature>(pair), false), " " + pair);
            Kept(product, ids, "whose id belongs to Mounted Combat", world => { var pet = New<BlueprintUnit>("e31d6f08a95c47b2b8c4f27a6d10e5c7"); world.Original.Last().ComponentsArray.OfType<AddPet>().Single().Pet = pet; });
            Kept(product, ids, "does not begin with", world => { var first = world.Original[1]; world.Original[1] = world.Original[2]; world.Original[2] = first; });
            Kept(product, ids, "does not begin with", world => world.Selection.AllFeatures = world.Original.Where((item, index) => index != 1).ToArray(), ", one option gone");
            Kept(product, ids, "does not begin with", world => { var extra = Companion("91a863d6310d4215a9bccfc8a0029f01", "91a863d6310d4215a9bccfc8a0029f02"); world.Add(extra); world.Add(extra.ComponentsArray.OfType<AddPet>().Single().Pet);
                world.Selection.AllFeatures = new[] { extra }.Concat(world.Original).ToArray(); }, ", a sound companion before the others");
            Kept(product, ids, "does not begin with", world => world.Selection.AllFeatures = new BlueprintFeature[0], ", an empty list");
            LeftAlone(product, ids, "is missing", world => world.Original[3] = null, ", an empty place");
            LeftAlone(product, ids, "there is no list", world => world.Selection.AllFeatures = null);
        }
    }

    // The class stays withheld without its mounts: the reasons of the player's log, asked of the service that decides the offer.
    private static void Withheld(Assembly product)
    {
        const string noDog = "the KMC Riding Dog is not registered", noHorse = "the KMC Horse is not registered", faulted = "companion service is faulted";
        foreach (var row in new[] { new { name = "both mounts", horse = true, dog = true, state = "Registered" }, new { name = "no Riding Dog", horse = true, dog = false, state = "Registered" },
            new { name = "no mounts after a faulted registration", horse = false, dog = false, state = "Faulted" } })
        {
            var world = new World(product, CallOfTheWild, true, true);
            world.Set("state", Enum.Parse(product.GetType("KingmakerMountedCombat.Integration.HorseCompanionBlueprintState", true), row.state));
            var graphType = product.GetType("KingmakerMountedCombat.Integration.CavalierClassGraph", true); var graph = Activator.CreateInstance(graphType, true);
            Action<string, object> set = (name, value) =>
            {
                var field = graphType.GetField(name, Any);
                if (field != null) field.SetValue(graph, value); else graphType.GetProperty(name, Any).SetValue(graph, value);
            };
            set("Bond", Activator.CreateInstance(product.GetType("KingmakerMountedCombat.Integration.CavalierBondInputs", true), true));
            if (row.horse) set("BondHorse", New<BlueprintFeature>("11111111111111111111111111111111")); if (row.dog) set("BondRidingDog", New<BlueprintFeature>("22222222222222222222222222222222"));
            var type = product.GetType("KingmakerMountedCombat.Integration.CavalierClassService", true);
            var service = type.GetConstructors(Any).Single(item => item.GetParameters().Length == 2 && !item.IsStatic).Invoke(new[] { world.Log.GetTransparentProxy(), world.Service });
            type.GetProperty("Graph", Any).SetValue(service, graph);
            var drift = (string)type.GetMethod("DonorDrift", Any).Invoke(service, null) ?? "";
            var bond = ((IEnumerable<string>)product.GetType("KingmakerMountedCombat.Integration.CavalierBondBlueprints", true).GetMethod("Problems", Any).Invoke(null, new[] { graph })).ToArray();
            Check(bond.Any(text => text.Contains(noDog)) == !row.dog && bond.Any(text => text.Contains(noHorse)) == !row.horse && drift.Contains(faulted) == (row.state == "Faulted"),
                "Cavalier offer with " + row.name + ": " + (bond.Length == 0 ? "no mount is missing" : string.Join("; ", bond)) + (row.state == "Faulted" ? "; the faulted service withholds it too" : ""));
        }
    }

    private static bool NativeOnly(Assembly product, World world)
    {
        try { world.Call("RequireNativeRangerOptions", world.Selection.AllFeatures, world.Horse, world.Dog); return true; }
        catch (TargetInvocationException exception) when (exception.InnerException is InvalidOperationException) { return false; }
    }

    // Sir Maximus's place taken by another object with the same components. One with an id of Mounted Combat's stands in the list alone: registered in the
    // library, it would stop that part of the registration before the list is looked at (tests/MountedInteractions/RangerList.cs, Taken).
    private static void Rename(World world, BlueprintFeature item, bool registered = true)
    {
        var last = world.Original.Length - 1; item.ComponentsArray = world.Original[last].ComponentsArray;
        world.Remove(world.Original[last]); if (registered) world.Add(item); world.Original[last] = item; world.Features[1] = item;
    }

    // One id of every part: the Riding Dog's upgrade, the feats, the Divine Mount, a control and the Cavalier. Native ids are not owned.
    private static string[] Owned(Assembly product)
    {
        var service = product.GetType("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService", true); var owns = service.GetMethod("OwnsIdentity", Any);
        var cavalier = (string)product.GetType("KingmakerMountedCombat.Domain.CavalierBlueprintIds", true).GetMethod("Guid", Any).Invoke(null, new object[] { "Order.Flame.Ability8" });
        if (CallOfTheWild.Concat(Native).Any(id => (bool)owns.Invoke(null, new object[] { id }))) throw new InvalidOperationException("A native companion is called Mounted Combat's own.");
        return new[] { "RidingDogUpgradeGuid", "MountedCombatFeatureGuid", "MountedArcheryFeatureGuid", "MountedShieldFeatureGuid", "DivineMountHorseGuid" }.Select(name => (string)service.GetField(name, Any).GetRawConstantValue())
            .Concat(new[] { "26151090ad4744ea96dbb7e0537a4a7f", cavalier }).ToArray();
    }

    // Another mod's fault in the Ranger's list: reported, kept as it was found, and the pair is offered behind it and withdrawn again.
    private static void Kept(Assembly product, string[] ids, string reason, Action<World> spoil, string detail = "")
    {
        var world = new World(product, ids, true, true); spoil(world);
        var found = world.Selection.AllFeatures; var before = (BlueprintFeature[])found.Clone(); var refusal = world.Register();
        var told = world.Log.Lines.Count(line => line.StartsWith("Warning") && line.Contains(reason));
        var untouched = refusal == null && ReferenceEquals(world.Selection.AllFeatures, found) && Same(found, before);
        var offered = untouched && world.Enable(true) && Same(world.Selection.AllFeatures, before.Concat(new[] { world.Horse, world.Dog }).ToArray()) && world.FeaturesUntouched;
        var withdrawn = offered && world.Enable(false) && Same(world.Selection.AllFeatures, before) && world.FeaturesUntouched && world.Enable(true);
        world.RollBack();
        Check(withdrawn && world.FeaturesUntouched && told == 1 && Same(world.Selection.AllFeatures, before) && Same(found, before) && !world.All.Contains(world.Horse),
            ids.Length + " + Sir Maximus kept as found with the pair behind it (" + reason + detail + ")" + (refusal == null ? "" : ": " + refusal));
    }

    // A list to which nothing can be added safely. The Ranger goes without the pair; registration, enable, disable and rollback go on.
    private static void LeftAlone(Assembly product, string[] ids, string reason, Action<World> spoil, string detail = "")
    {
        var world = new World(product, ids, true, true); spoil(world);
        var found = world.Selection.AllFeatures; var before = found == null ? null : (BlueprintFeature[])found.Clone(); var refusal = world.Register();
        var told = world.Log.Lines.Count(line => line.StartsWith("Error") && line.Contains(reason) && line.Contains("Rangers are not offered"));
        var works = refusal == null && world.Enable(true) && ReferenceEquals(world.Selection.AllFeatures, found) && !(bool)world.Snapshot("RangerAppendOwned") &&
            world.FeaturesUntouched && world.Enable(false) && world.Enable(true);
        world.RollBack();
        Check(works && world.FeaturesUntouched && told == 1 && ReferenceEquals(world.Selection.AllFeatures, found) && (found == null || Same(found, before)) && !world.All.Contains(world.Horse),
            ids.Length + " + Sir Maximus left alone, and nothing else stops (" + reason + detail + ")" + (refusal == null ? "" : ": " + refusal));
    }
}
