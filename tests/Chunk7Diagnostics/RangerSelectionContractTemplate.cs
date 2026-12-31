using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;

// Stand-ins for the engine types that the actual source file names. scripts/Test-RangerCompanionAdmission.ps1 runs the compiled product on
// the genuine ones.
namespace Kingmaker.Blueprints
{
    public class BlueprintComponent { }
    public class BlueprintScriptableObject { public string AssetGuid; public BlueprintComponent[] ComponentsArray = new BlueprintComponent[0]; }
    public sealed class BlueprintUnit : BlueprintScriptableObject { }
    public sealed class LibraryScriptableObject
    {
        public Dictionary<string, BlueprintScriptableObject> BlueprintsByAssetId = new Dictionary<string, BlueprintScriptableObject>();
        public List<BlueprintScriptableObject> All = new List<BlueprintScriptableObject>();
        public List<BlueprintScriptableObject> GetAllBlueprints() { return All; }
    }
}
namespace Kingmaker.Blueprints.Classes { public class BlueprintFeature : Kingmaker.Blueprints.BlueprintScriptableObject { } }
namespace Kingmaker.Blueprints.Classes.Selection { public interface IFeatureSelection { } public sealed class BlueprintFeatureSelection : Kingmaker.Blueprints.Classes.BlueprintFeature, IFeatureSelection { } }
namespace Kingmaker.UnitLogic.FactLogic { public class AddPet : Kingmaker.Blueprints.BlueprintComponent { public Kingmaker.Blueprints.BlueprintUnit Pet; } }
namespace KingmakerMountedCombat.Integration
{
    internal static class HorseCompanionBlueprintService
    {
        internal const string DogFeatureGuid = "f894e003d31461f48a02f5caec4e3359";
        internal const string MammothFeatureGuid = "6adc3aab7cde56b40aa189a797254271";
        internal const string FeatureGuid = "7db7c50677e39f09feef56f3831fc723";
        internal const string UnitGuid = "4016c7db400ab721ff125aef9e65e202";
        internal const string RidingDogFeatureGuid = "5c8e2b9a417f4d63a1d07e3bf26c9184";
        internal const string RidingDogUnitGuid = "11111111111111111111111111111111";
        // The compiled product's own complete set is played in Test-RangerCompanionAdmission.ps1.
        internal static bool OwnsIdentity(string guid) { return new[] { FeatureGuid, UnitGuid, RidingDogFeatureGuid, RidingDogUnitGuid }.Contains(guid, StringComparer.OrdinalIgnoreCase); }
        /*NATIVE*/
    }
}
public static class RangerSelectionContractAdapter
{
    private const string DogFeatureGuid = "f894e003d31461f48a02f5caec4e3359";
    private const string HorseGuid = "7db7c50677e39f09feef56f3831fc723";
    // Evocation Plus's Sir Maximus and his animal; and a second companion of a mod nobody has seen.
    private const string Maximus = "85e2ff1ed2c64084863a39eadc9baf2c", MaximusUnit = "2a17d1595ec24e878c5c58c3cb62a29f";
    private const string Other = "91a863d6310d4215a9bccfc8a0029f01", OtherUnit = "91a863d6310d4215a9bccfc8a0029f02";
    private static readonly BlueprintFeature RidingDog = new BlueprintFeature { AssetGuid = HorseCompanionBlueprintService.RidingDogFeatureGuid };
    /*APPEND*/
    /*RESTORE*/
    /*REFERENCES*/
    /*FEATURES*/
    private static readonly string[] Historical = { "472091361cf118049a2b4339c4ea836a", DogFeatureGuid,
        "e992949eba096644784592dc7f51a5c7", "aa92fea676be33d4dafd176d699d7996", "2ee2ba60850dd064e8b98bf5c2c946ba",
        "ece6bde3dfc76ba4791376428e70621a", "67a9dc42b15d0954ca4689b13e8dedea" };
    // The exact ordered native preflight facts are retained independently of the registrar.
    private static readonly string[] Native = { "472091361cf118049a2b4339c4ea836a", "f6f1cdcc404f10c4493dc1e51208fd6f",
        "afb817d80b843cc4fa7b12289e6ebe3d", "f9ef7717531f5914a9b6ecacfad63f46", DogFeatureGuid,
        "e992949eba096644784592dc7f51a5c7", "aa92fea676be33d4dafd176d699d7996", "2ee2ba60850dd064e8b98bf5c2c946ba",
        "6adc3aab7cde56b40aa189a797254271", "ece6bde3dfc76ba4791376428e70621a", "126712ef923ab204983d6f107629c895",
        "67a9dc42b15d0954ca4689b13e8dedea" };
    private static int passed, failed;
    private static BlueprintFeature Companion(string id, string unit) {
        return new BlueprintFeature { AssetGuid = id, ComponentsArray = new BlueprintComponent[] { new BlueprintComponent(), new AddPet { Pet = new BlueprintUnit { AssetGuid = unit } } } };
    }
    // The base entries carry an id only: some of them are not ordinary companions, and the check leaves all of them alone.
    private static BlueprintFeature[] Values(string[] guids) {
        return guids.Select(id => id == Maximus ? Companion(Maximus, MaximusUnit) : id == Other ? Companion(Other, OtherUnit) : new BlueprintFeature { AssetGuid = id }).ToArray();
    }
    // A library that holds every object of the list and every animal it names.
    private static LibraryScriptableObject LibraryOf(BlueprintFeature[] values) {
        var library = new LibraryScriptableObject();
        foreach (var item in (values ?? new BlueprintFeature[0]).Where(value => value != null)
            .SelectMany(value => new BlueprintScriptableObject[] { value }.Concat((value.ComponentsArray ?? new BlueprintComponent[0]).OfType<AddPet>().Select(add => (BlueprintScriptableObject)add.Pet))))
            if (item != null && !string.IsNullOrEmpty(item.AssetGuid) && !library.BlueprintsByAssetId.ContainsKey(item.AssetGuid)) { library.BlueprintsByAssetId.Add(item.AssetGuid, item); library.All.Add(item); }
        return library;
    }
    private static void Check(bool condition, string name) { Console.WriteLine((condition ? "PASS " : "FAIL ") + name); if(condition) passed++; else failed++; }
    private static BlueprintFeature[] Admit(BlueprintFeature[] values, LibraryScriptableObject library, out string refusal) {
        refusal = RangerCompanionOptions.Refusal(values, library, library == null ? null : library.All);
        if (refusal == null) return values;
        refusal = RangerCompanionOptions.Described(values, refusal); return null;
    }
    private static string Refusal(BlueprintFeature[] values, LibraryScriptableObject library) { string error; Admit(values, library, out error); return error; }
    private static string Refusal(BlueprintFeature[] values) { return Refusal(values, LibraryOf(values)); }
    private static bool NativeAccepted(BlueprintFeature[] values, BlueprintFeature horse, BlueprintFeature dog = null) {
        try { HorseCompanionBlueprintService.RequireNativeRangerOptions(values, horse, dog ?? RidingDog); return true; }
        catch (InvalidOperationException) { return false; }
    }
    private static void VerifyShape(string name, string[] ids, int baseCount) {
        var values = Values(ids); string refusal; var library = LibraryOf(values);
        var admitted = Admit(values, library, out refusal);
        Check(ReferenceEquals(values, admitted), name + " exact original array is admitted by reference");
        Check(RangerCompanionOptions.BaseCount(values) == baseCount, name + " base list is recognized");
        var horse = new BlueprintFeature { AssetGuid = HorseGuid };
        var lease = admitted == null ? null : new ExactAppendOnlyArrayLease<BlueprintFeature>(admitted, horse);
        var appended = lease == null ? null : lease.CreateAppendedValue();
        Check(lease != null && lease.OriginalCount == ids.Length && lease.AppendedCount == ids.Length+1 &&
            appended.Take(ids.Length).SequenceEqual(values) && ReferenceEquals(appended[ids.Length], horse), name + " exact one-item append preserves every original reference");
        BlueprintFeature[] restored = null; string error = null;
        var restoreSucceeded = lease != null && lease.TryRestore(appended, out restored, out error);
        Check(restoreSucceeded && restored.SequenceEqual(values) && lease.MatchesOriginal(restored), name + " disable restores exact original references");
        var foreign = Values(ids).Concat(new[]{horse}).ToArray();
        Check(lease != null && !lease.TryRestore(foreign, out restored, out error) && restored == null && error != null, name + " equal-GUID replacement refuses destructive restoration");
        var reordered = values.Reverse().Concat(new[]{horse}).ToArray();
        Check(lease != null && !lease.TryRestore(reordered, out restored, out error) && restored == null, name + " reordered current references refuse restoration");
        var expectedAppend = values.Concat(new[]{horse, RidingDog}).ToArray();
        Check(HasExactHorseAppend(expectedAppend, values, horse, RidingDog, library), name + " audit accepts the captured original and the exact appended pair");
        Check(HasExactOriginalRestore((BlueprintFeature[])values.Clone(), values, library), name + " audit accepts exact original restore");
        Check(!HasExactOriginalRestore(expectedAppend, values, library), name + " audit refuses a restore that keeps the pair");
        Check(!HasExactHorseAppend(expectedAppend, values, new BlueprintFeature { AssetGuid = HorseGuid }, RidingDog, library), name + " audit refuses equal-GUID foreign Horse object");
        Check(!HasExactHorseAppend(expectedAppend, values, horse, new BlueprintFeature { AssetGuid = RidingDog.AssetGuid }, library), name + " audit refuses equal-GUID foreign Riding Dog object");
        Check(!HasExactHorseAppend(values.Concat(new[]{RidingDog, horse}).ToArray(), values, horse, RidingDog, library), name + " audit refuses the pair in the other order");
        Check(!HasExactHorseAppend(values.Concat(new[]{horse}).ToArray(), values, horse, RidingDog, library), name + " audit refuses a missing Riding Dog");
        Check(FeaturesStayedUntouched(values, values, (BlueprintFeature[])values.Clone(), horse), name + " Features reference and contents remain untouched");
        Check(!FeaturesStayedUntouched((BlueprintFeature[])values.Clone(), values, values, horse), name + " Features replacement refuses");
        Check(Refusal(expectedAppend) != null, name + " already appended surface is not readmitted as original");
        var unknown = Refusal(values.Concat(new[]{new BlueprintFeature { AssetGuid = new string('a',32) }}).ToArray());
        Check(unknown != null && unknown.Contains("0 AddPet"), name + " additional entry that is no companion refuses");
        for(var index=0;index<ids.Length;index++) {
            // The library is the one of the sound list, so a changed addition differs from what the library holds.
            var mutation=Values(ids); var held=LibraryOf(mutation); mutation[index]=null; Check(Refusal(mutation,held)!=null, name+" null entry "+index+" refuses");
            mutation=Values(ids); held=LibraryOf(mutation); mutation[index]=mutation[(index+1)%ids.Length]; Check(Refusal(mutation,held)!=null, name+" duplicate entry "+index+" refuses");
            mutation=Values(ids); held=LibraryOf(mutation); mutation[index].AssetGuid=new string('a',32); Check(Refusal(mutation,held)!=null, name+" foreign entry "+index+" refuses");
            Check(!HasExactHorseAppend(mutation.Concat(new[]{horse, RidingDog}).ToArray(),mutation,horse,RidingDog,held), name+" audit refuses a captured original with a changed entry "+index);
            Check(!HasExactOriginalRestore(mutation,mutation,held), name+" audit refuses changed restore "+index);
            var replaced=(BlueprintFeature[])values.Clone(); replaced[index]=new BlueprintFeature{AssetGuid=ids[index],ComponentsArray=values[index].ComponentsArray};
            Check(!HasExactHorseAppend(replaced.Concat(new[]{horse, RidingDog}).ToArray(),values,horse,RidingDog,library)&&!HasExactOriginalRestore(replaced,values,library), name+" audit refuses an equal-GUID replacement "+index);
            mutation=Values(ids); held=LibraryOf(mutation); mutation[index].AssetGuid=mutation[index].AssetGuid.ToUpperInvariant(); Check(Refusal(mutation,held)!=null, name+" changed casing "+index+" refuses");
            mutation=Values(ids); held=LibraryOf(mutation); var next=(index+1)%ids.Length; var swap=mutation[index]; mutation[index]=mutation[next]; mutation[next]=swap; Check(Refusal(mutation,held)!=null, name+" changed order "+index+" refuses");
        }
    }
    // What registration does with an admitted list: both mounts, off, on again, and another mod's later edit.
    private static void VerifyBothMounts(string name, string[] ids) {
        var original = Values(ids); string refusal;
        var admitted = Admit(original, LibraryOf(original), out refusal);
        Check(ReferenceEquals(original, admitted), name + " original list retained for both mounts");
        if (admitted == null) return;
        var horse = new BlueprintFeature { AssetGuid = HorseGuid };
        var lease = new ExactAppendOnlyArrayLease<BlueprintFeature>(admitted, new[] { horse, RidingDog });
        var expected = original.Concat(new[] { horse, RidingDog }).ToArray();
        var active = lease.CreateAppendedValue();
        Check(active.SequenceEqual(expected) && active.Length == ids.Length + 2 && lease.MatchesAppended(active), name + " both mounts follow every original reference");
        BlueprintFeature[] restored; string error;
        Check(lease.TryRestore(active, out restored, out error) && restored.SequenceEqual(original) &&
            lease.MatchesOriginal(restored), name + " both mounts removed without disturbing companions");
        var reenabled = lease.CreateAppendedValue();
        Check(reenabled.SequenceEqual(expected), name + " re-enable preserves original references and a single pair");
        var changed = (BlueprintFeature[])reenabled.Clone();
        changed[ids.Length - 1] = new BlueprintFeature { AssetGuid = ids.Last() };
        Check(!lease.TryRestore(changed, out restored, out error) && restored == null, name + " equal-ID last option replacement blocks restore");
        var extended = reenabled.Concat(new[] { new BlueprintFeature { AssetGuid = new string('c', 32) } }).ToArray();
        Check(!lease.TryRestore(extended, out restored, out error) && restored == null, name + " later external append blocks restore");
    }
    // One unsound addition behind an exact base: the refusal names the addition and its fault, never the base.
    private static void RefusesAddition(string name, string[] ids, string expected, Action<List<BlueprintFeature>, LibraryScriptableObject> spoil) {
        var values = Values(ids.Concat(new[] { Maximus }).ToArray()); var library = LibraryOf(values); var list = values.ToList();
        spoil(list, library);
        var before = list.ToArray(); var given = (BlueprintFeature[])before.Clone();
        var refusal = Refusal(given, library);
        Check(refusal != null && refusal.Contains("the addition at index ") && refusal.Contains(expected) && given.SequenceEqual(before), name + " is refused by name: " + (refusal ?? "admitted"));
    }
    private static void VerifyAdditions(string shape, string[] ids) {
        var last = ids.Length; Func<List<BlueprintFeature>, AddPet> pet = list => list[last].ComponentsArray.OfType<AddPet>().Single();
        Action<LibraryScriptableObject, BlueprintScriptableObject> register = (library, item) => { library.BlueprintsByAssetId.Add(item.AssetGuid, item); library.All.Add(item); };
        RefusesAddition(shape + " null addition", ids, "is missing", (list, library) => list[last] = null);
        RefusesAddition(shape + " addition with a null id", ids, "has no id", (list, library) => list[last].AssetGuid = null);
        RefusesAddition(shape + " addition with an empty id", ids, "has no id", (list, library) => list[last].AssetGuid = "");
        RefusesAddition(shape + " addition with a blank id", ids, "has no id", (list, library) => { list[last].AssetGuid = "  "; register(library, list[last]); });
        RefusesAddition(shape + " addition whose animal has a blank id", ids, "names an animal without an id", (list, library) => { pet(list).Pet.AssetGuid = "  "; register(library, pet(list).Pet); });
        RefusesAddition(shape + " list of its own with one AddPet", ids, "is a list of its own", (list, library) => { var nested = new BlueprintFeatureSelection { AssetGuid = Other, ComponentsArray = list[last].ComponentsArray }; register(library, nested); list[last] = nested; });
        var endless = Values(ids.Concat(Enumerable.Repeat(Maximus, 40)).ToArray()); foreach (var item in endless.Skip(last)) item.AssetGuid = new string('d', 100000);
        var bounded = Refusal(endless); Check(bounded != null && bounded.Length < 3000, shape + " endless ids of another mod keep the message short");
        RefusesAddition(shape + " unregistered addition", ids, "is not registered", (list, library) => library.BlueprintsByAssetId.Remove(Maximus));
        RefusesAddition(shape + " equal-GUID stand-in", ids, "is not the blueprint that the library holds", (list, library) => list[last] = Companion(Maximus, MaximusUnit));
        RefusesAddition(shape + " addition absent from the list of all blueprints", ids, "is not listed exactly once", (list, library) => library.All.Remove(list[last]));
        RefusesAddition(shape + " addition listed twice", ids, "is not listed exactly once", (list, library) => library.All.Add(list[last]));
        RefusesAddition(shape + " second blueprint with the addition's id", ids, "is not listed exactly once", (list, library) => library.All.Add(new BlueprintFeature { AssetGuid = Maximus.ToUpperInvariant() }));
        RefusesAddition(shape + " addition without components", ids, "0 AddPet", (list, library) => list[last].ComponentsArray = null);
        RefusesAddition(shape + " addition with two AddPet", ids, "2 AddPet", (list, library) => list[last].ComponentsArray = new BlueprintComponent[] { pet(list), pet(list) });
        RefusesAddition(shape + " addition without an animal", ids, "names no animal", (list, library) => pet(list).Pet = null);
        RefusesAddition(shape + " addition whose animal has no id", ids, "names an animal without an id", (list, library) => pet(list).Pet.AssetGuid = "");
        RefusesAddition(shape + " addition whose animal is not registered", ids, "names an animal that is not registered", (list, library) => library.BlueprintsByAssetId.Remove(MaximusUnit));
        RefusesAddition(shape + " addition whose animal is a stand-in", ids, "names an animal that is not the blueprint", (list, library) => pet(list).Pet = new BlueprintUnit { AssetGuid = MaximusUnit });
        RefusesAddition(shape + " addition whose id belongs to a unit", ids, "is not the blueprint that the library holds", (list, library) => library.BlueprintsByAssetId[Maximus] = new BlueprintUnit { AssetGuid = Maximus });
        RefusesAddition(shape + " same addition twice", ids, "repeats the option at index " + last, (list, library) => list.Add(list[last]));
        RefusesAddition(shape + " second object with the addition's id", ids, "repeats the option at index " + last, (list, library) => list.Add(Companion(Maximus, OtherUnit)));
        RefusesAddition(shape + " base option again", ids, "repeats the option at index 1", (list, library) => list.Add(list[1]));
        RefusesAddition(shape + " base option's id again", ids, "repeats the option at index 1", (list, library) => list.Add(Companion(ids[1].ToUpperInvariant(), OtherUnit)));
        foreach (var own in new[] { HorseGuid, RidingDog.AssetGuid })
            RefusesAddition(shape + " addition with Mounted Combat's id " + own, ids, "has an id that belongs to Mounted Combat", (list, library) => { var item = Companion(own, OtherUnit); register(library, item); register(library, pet(new List<BlueprintFeature>(list) { [last] = item }).Pet); list.Add(item); });
        foreach (var own in new[] { HorseCompanionBlueprintService.UnitGuid, HorseCompanionBlueprintService.RidingDogUnitGuid })
            RefusesAddition(shape + " addition with Mounted Combat's animal " + own, ids, "names an animal whose id belongs to Mounted Combat", (list, library) => { var item = Companion(Other, own); register(library, item); register(library, item.ComponentsArray.OfType<AddPet>().Single().Pet); list.Add(item); });
        RefusesAddition(shape + " sound addition behind an unsound one", ids, "the addition at index " + last + " is not registered", (list, library) => { library.BlueprintsByAssetId.Remove(Maximus); var item = Companion(Other, OtherUnit); register(library, item); register(library, item.ComponentsArray.OfType<AddPet>().Single().Pet); list.Add(item); });
        var sound = Values(ids.Concat(new[] { Maximus }).ToArray());
        Check(Refusal(sound, null) != null && Refusal(sound, new LibraryScriptableObject { BlueprintsByAssetId = null }) != null && Refusal(sound, new LibraryScriptableObject { All = null }) != null, shape + " addition without a readable library refuses");
        Check(Refusal(Values(ids), null) == null, shape + " base list alone needs no library");
        // The base list keeps its order; two sound additions may stand in either order.
        var both = Values(ids.Concat(new[] { Maximus, Other }).ToArray()); var turned = Values(ids.Concat(new[] { Other, Maximus }).ToArray());
        Check(Refusal(both) == null && Refusal(turned) == null, shape + " a second companion of another mod is admitted in either order");
        var between = Values(ids.Take(2).Concat(new[] { Maximus }).Concat(ids.Skip(2)).ToArray()); var displaced = Refusal(between);
        Check(displaced != null && displaced.Contains("does not begin with") && displaced.Contains("at index 2") && !displaced.Contains("the addition at"), shape + " addition inside the base list refuses and names the base");
        var lost = Refusal(Values(ids.Take(last - 1).Concat(new[] { Maximus }).ToArray()));
        Check(lost != null && lost.Contains("does not begin with") && lost.Contains("at index " + (last - 1)), shape + " addition in place of the last base option refuses");
    }
    public static int Main() {
        var reported = Historical.Concat(new[] { Maximus }).ToArray(); var nativeExtra = Native.Concat(new[] { Maximus }).ToArray();
        VerifyShape("historical7", Historical, 7); VerifyShape("native12", Native, 12);
        VerifyShape("reporter8", reported, 7); VerifyShape("native13", nativeExtra, 12);
        VerifyBothMounts("historical7", Historical); VerifyBothMounts("native12", Native);
        VerifyBothMounts("reporter8", reported); VerifyBothMounts("native13", nativeExtra);
        VerifyBothMounts("two additions", reported.Concat(new[] { Other }).ToArray());
        VerifyAdditions("historical7", Historical); VerifyAdditions("native12", Native);
        var nativeHorse = new BlueprintFeature { AssetGuid = HorseGuid };
        var nativeAppend = Values(Native).Concat(new[]{nativeHorse, RidingDog}).ToArray();
        Check(NativeAccepted(nativeAppend,nativeHorse),"base-only gate accepts exact native twelve plus owned Horse and Riding Dog");
        Check(!NativeAccepted(Values(Native).Concat(new[]{nativeHorse}).ToArray(),nativeHorse),"base-only gate refuses a missing Riding Dog");
        Check(!NativeAccepted(Values(Historical).Concat(new[]{nativeHorse, RidingDog}).ToArray(),nativeHorse),"base-only gate refuses historical seven plus additions before dispatch");
        // Five sound companions behind the seven make twelve: ordinary play takes them, the base-only gate does not.
        var twelve = Values(Historical).Concat(Enumerable.Range(1, 5).Select(i => Companion("91a863d6310d4215a9bccfc8a0029e0" + i, "91a863d6310d4215a9bccfc8a0029d0" + i))).ToArray();
        Check(twelve.Length == Native.Length && Refusal(twelve) == null && RangerCompanionOptions.BaseCount(twelve) == 7, "seven and five sound companions are admitted as seven and five");
        Check(!NativeAccepted(twelve.Concat(new[]{nativeHorse, RidingDog}).ToArray(), nativeHorse), "base-only gate refuses a modded list of the right length");
        Check(!NativeAccepted(Values(reported).Concat(new[]{nativeHorse, RidingDog}).ToArray(), nativeHorse), "base-only gate refuses the reported eight");
        Check(!NativeAccepted(Values(nativeExtra).Concat(new[]{nativeHorse, RidingDog}).ToArray(), nativeHorse), "base-only gate refuses native plus Maximus");
        Check(!NativeAccepted(nativeAppend,new BlueprintFeature{AssetGuid=HorseGuid}),"base-only gate refuses a foreign Horse object");
        Check(!NativeAccepted(nativeAppend,nativeHorse,new BlueprintFeature{AssetGuid=RidingDog.AssetGuid}),"base-only gate refuses a foreign Riding Dog object");
        var renamed=new BlueprintFeature{AssetGuid=new string('b',32)};
        Check(!NativeAccepted(Values(Native).Concat(new[]{nativeHorse, renamed}).ToArray(),nativeHorse,renamed),"base-only gate refuses the owned Riding Dog under another id");
        var auditOriginal=Values(Native);
        Check(!HasExactHorseAppend(auditOriginal.Concat(new[]{nativeHorse, renamed}).ToArray(),auditOriginal,nativeHorse,renamed,LibraryOf(auditOriginal)),"audit refuses the owned Riding Dog under another id");
        Check(!HasExactHorseAppend(auditOriginal.Concat(new[]{renamed, RidingDog}).ToArray(),auditOriginal,renamed,RidingDog,LibraryOf(auditOriginal)),"audit refuses the owned Horse under another id");
        Check(!NativeAccepted(Values(Native),nativeHorse),"base-only gate refuses missing append");
        Check(!NativeAccepted(nativeAppend.Concat(new[]{nativeHorse}).ToArray(),nativeHorse),"base-only gate refuses extra appended entry");
        Check(!NativeAccepted(null,nativeHorse)&&!NativeAccepted(nativeAppend,null),"base-only gate refuses absent selection or Horse");
        for(var index=0;index<Native.Length;index++){
            var changed=Values(Native).Concat(new[]{nativeHorse, RidingDog}).ToArray();changed[index].AssetGuid=new string('a',32);
            Check(!NativeAccepted(changed,nativeHorse),"base-only gate refuses changed native prefix "+index);
        }
        var nullMessage=Refusal(null); Check(nullMessage!=null && nullMessage.Contains("observedCount=null") && nullMessage.Contains("observedFirst32=<null>"),"null surface diagnostic is explicit");
        Check(Refusal(new BlueprintFeature[0])!=null,"empty original surface refuses");
        Check(RangerCompanionOptions.BaseCount(null)==0&&RangerCompanionOptions.BaseCount(new BlueprintFeature[0])==0&&RangerCompanionOptions.BaseCount(Values(Historical.Take(6).ToArray()))==0,"an absent, empty or shortened list has no base");
        var many=Enumerable.Range(0,1000).Select(index=>new BlueprintFeature{AssetGuid="observed-"+index.ToString("D4")}).ToArray();
        var message=Refusal(many); Check(message!=null&&message.Contains("observedCount=1000")&&message.Contains("observed-0031")&&!message.Contains("observed-0032"),"failure retains count and bounds emitted identities at32");
        // What the list costs Mounted Combat: nothing, unless nothing can be added to it.
        var damaged=Values(reported); damaged[7].ComponentsArray=null;
        Check(new[]{Values(Historical),Values(Native),Values(Historical).Reverse().ToArray(),Values(Native.Skip(1).ToArray()),damaged,new BlueprintFeature[0],many}.All(list=>RangerCompanionOptions.Unusable(list)==null),"known, reordered, shortened, damaged, empty and foreign lists can all be added to");
        var hole=Values(Native); hole[4]=null; var ours=Values(Native); ours[4].AssetGuid=HorseGuid;
        Check(RangerCompanionOptions.Unusable(null)=="there is no list"&&RangerCompanionOptions.Unusable(hole)=="the option at index 4 is missing"&&RangerCompanionOptions.Unusable(ours).Contains("index 4 has an id that belongs to Mounted Combat"),"no list, an empty place and Mounted Combat's own id leave the list alone, by name");
        Check(message!=null&&message.Length<800,"large foreign surface produces bounded diagnostic text");
        var shortNative=Refusal(Values(Native.Take(11).ToArray()));
        Check(shortNative!=null&&shortNative.Contains("native twelve is at index 11"),"a shortened native list names the native base and the missing place");
        Check(!HasExactHorseAppend(null,null,null,null,null),"null appended surface refuses");
        Check(!HasExactOriginalRestore(null,null,null),"null restored surface refuses");
        Console.WriteLine("TOTAL PASS="+passed+" FAIL="+failed); return failed==0?0:1;
    }
}
