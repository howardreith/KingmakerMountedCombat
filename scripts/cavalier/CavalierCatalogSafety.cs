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
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Root;
using Kingmaker.Dungeon;
using Kingmaker.Dungeon.Blueprints.Boons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UI._ConsoleUI.CharGen.Phases.Base;
using Kingmaker.UI._ConsoleUI.CharGen.Phases.Class;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;
using Newtonsoft.Json;

// The cases of CavalierCatalogProbe.cs from the first review of 08A: what happens to a level, a lent feat, the class list, a dungeon boon and
// an action bar when the offer ends, a patch is lost, the list is rewritten or the mod is being removed.
public static partial class CavalierChassisProbe
{
    // The registrations these cases need, with the arguments MountedPatchController gives PatchCavalier.
    sealed class CatalogPatch { public string Group, Prefix, Postfix, Transpiler; public Type Type; public string Name; public int Token; public Type[] Parameters; }
    static CatalogPatch[] CatalogRegistrations()
    {
        Type levelUp = typeof(LevelUpController); Type[] state = { typeof(LevelUpState), typeof(UnitDescriptor) };
        return new[]
        {
            new CatalogPatch { Group = "Tactician", Type = levelUp, Name = ".ctor", Token = 0x06002832, Prefix = "TacticianLevelUpStartPrefix", Postfix = "TacticianLevelUpStartPostfix" },
            new CatalogPatch { Group = "Tactician", Type = levelUp, Name = "RequestPreview", Token = 0x0600283C, Parameters = Type.EmptyTypes, Postfix = "TacticianPreviewPostfix" },
            new CatalogPatch { Group = "Tactician", Type = typeof(Kingmaker.UnitLogic.Parts.LevelUpPlanUnitHolder), Name = "RequestPlan", Token = 0x06001FFD, Parameters = Type.EmptyTypes, Postfix = "TacticianPlanPostfix" },
            new CatalogPatch { Group = "Tactician", Type = levelUp, Name = "ApplyLevelup", Token = 0x0600283A, Parameters = new[] { typeof(UnitDescriptor) }, Prefix = "TacticianApplyPrefix", Postfix = "TacticianApplyPostfix" },
            new CatalogPatch { Group = "bonus mounted feat", Type = typeof(SelectFeature), Name = "Check", Token = 0x060028E3, Parameters = state, Postfix = "CavalierBonusFeatCheck" },
            new CatalogPatch { Group = "bonus mounted feat", Type = typeof(FeatureSelectionState), Name = "CanSelectAnything", Token = 0x06002828, Parameters = state, Postfix = "CavalierBonusFeatUnfinished" },
            new CatalogPatch { Type = typeof(ApplyClassMechanics), Name = "ApplyHitPoints", Token = 0x060028AA, Parameters = new[] { typeof(LevelUpState), typeof(ClassData), typeof(UnitDescriptor) }, Transpiler = "CavalierClassLevelTranspiler" },
            new CatalogPatch { Type = typeof(SelectClass), Name = "Check", Token = 0x060028DB, Parameters = state, Postfix = "CavalierClassAdmission" },
            new CatalogPatch { Type = typeof(CharacterBuildController), Name = "SetClass", Token = 0x060039CA, Parameters = new[] { typeof(BlueprintCharacterClass) }, Prefix = "CavalierClassRowPrefix" },
            new CatalogPatch { Type = typeof(CharGenClassPhaseVM), Name = "OnSelectorClassChanged", Token = 0x0600698B, Parameters = new[] { typeof(BlueprintCharacterClass) }, Prefix = "CavalierClassPadRowPrefix" },
            new CatalogPatch { Type = typeof(BoonLogicPartyBuff), Name = "GetCharacterClass", Token = 0x060084EE, Parameters = new[] { typeof(int) }, Transpiler = "CavalierClassBoonTranspiler" },
            new CatalogPatch { Group = "bonus mounted feat", Type = typeof(FeatureSelectionViewState), Name = "RefreshCanSelectState", Token = 0x0600282D, Parameters = new[] { typeof(FeatureSelectionState), typeof(Kingmaker.Blueprints.Classes.Selection.IFeatureSelection), typeof(Kingmaker.Blueprints.Classes.Selection.IFeatureSelectionItem), levelUp }, Postfix = "CavalierBonusFeatRow" },
            new CatalogPatch { Type = typeof(Kingmaker.UI.Common.UIUtilityUnit), Name = "TryGetSelected", Token = 0x0600435B, Parameters = new[] { typeof(Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection), typeof(UnitDescriptor), typeof(int), typeof(BlueprintProgression), typeof(List<Kingmaker.UI.Common.UIUtilityUnit.FeatureSelectionInfo>) }, Postfix = "CavalierClassTab" }
        };
    }
    static void CatalogInstall(object controller, CatalogPatch patch, int token)
    {
        InvokeOn(controller, "PatchCavalier", patch.Group, patch.Type, patch.Name, token, patch.Parameters, patch.Prefix, patch.Postfix, patch.Transpiler);
    }
    static object CatalogController(out Harmony12.HarmonyInstance ours)
    {
        Type type = K("KingmakerMountedCombat.Integration.MountedPatchController"); object controller = FormatterServices.GetUninitializedObject(type);
        ours = Harmony12.HarmonyInstance.Create((string)type.GetField("HarmonyId", F).GetRawConstantValue()); Put(controller, "harmony", ours); return controller;
    }
    static Type Policy { get { return K("KingmakerMountedCombat.Integration.CavalierPatchPolicy"); } }
    static void CatalogPolicy(List<string> lines) { Invoke(Policy, "Start", lines == null ? null : (Action<string>)lines.Add, null); }
    static bool Patched(Harmony12.HarmonyInstance ours, CatalogPatch patch)
    {
        MethodBase method = patch.Name == ".ctor" ? patch.Type.GetConstructors(F).Single(c => c.MetadataToken == patch.Token) : (MethodBase)patch.Type.GetMethod(patch.Name, F, null, patch.Parameters, null);
        var info = HarmonyLib.Harmony.GetPatchInfo(method); return info != null && info.Owners.Contains(ours.Id);
    }

    // ---- 1. A level being built when the class leaves the list. The product's own patch stands on the native class mechanics.
    static int HitPoints(UnitDescriptor unit) { return unit.Stats.HitPoints.BaseValue; }
    // Observe the actual evaluation stack immediately after KMC's read. A
    // foreign hook can edit the public list and throw at this exact point.
    static Action<BlueprintCharacterClass[]> readingClasses;
    static void ReadClasses(BlueprintCharacterClass[] view) { if (readingClasses != null) readingClasses(view); }
    static IEnumerable<HarmonyLib.CodeInstruction> AfterClassRead(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            yield return instruction;
            var call = instruction.operand as MethodInfo;
            if (call == null || call.DeclaringType.Name != "CavalierClassList") continue;
            yield return new HarmonyLib.CodeInstruction(System.Reflection.Emit.OpCodes.Dup);
            yield return new HarmonyLib.CodeInstruction(System.Reflection.Emit.OpCodes.Call, typeof(CavalierChassisProbe).GetMethod("ReadClasses", F));
        }
    }
    static void CatalogReads(Natives n, BlueprintCharacterClass c, string ours, bool level, Func<Action> prepare)
    {
        var root = catalogRoot.Progression; var original = root.CharacterClasses;
        var patch = CatalogRegistrations()[level ? 6 : 10];
        var foreign = new HarmonyLib.Harmony("probe.view");
        var twin = New<BlueprintCharacterClass>("Twin"); twin.AssetGuid = c.AssetGuid;
        var list = K("KingmakerMountedCombat.Integration.CavalierClassList");
        var state = Blank<LevelUpState>(); Put(state, "SelectedClass", c);
        try
        {
            var hook = new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("AfterClassRead", F));
            hook.after = new[] { ours };
            foreign.Patch(patch.Type.GetMethod(patch.Name, F), null, null, hook);
            foreach (string mode in new[] { "unchanged", "edit", "copy", "withdraw" })
            {
                root.CharacterClasses = original;
                Action run = prepare();
                bool listed = mode == "unchanged" ? level : !level;
                var before = listed ? new[] { n.Fighter, twin, c } : new[] { n.Fighter, twin };
                root.CharacterClasses = before;
                var after = before;
                var fault = new InvalidOperationException("native read interrupted");
                bool seen = false, propagated = false;
                readingClasses = view =>
                {
                    var nested = level ? (BlueprintCharacterClass[])Invoke(list, "Without", (object)view)
                        : (BlueprintCharacterClass[])Invoke(list, "With", view, state);
                    seen = ReferenceEquals(root.CharacterClasses, before) && ReferenceEquals(view, before) == (mode == "unchanged") &&
                        view.Length == (level ? 3 : 2) && nested.Length == (level ? 2 : 3) &&
                        ReferenceEquals(view[0], n.Fighter) && ReferenceEquals(view[1], twin) &&
                        ReferenceEquals(nested[0], n.Fighter) && ReferenceEquals(nested[1], twin) &&
                        ReferenceEquals((level ? view : nested)[2], c);
                    if (mode == "edit") before[0] = n.Wizard;
                    if (mode == "copy") root.CharacterClasses = after = before.Concat(new[] { n.Wizard }).ToArray();
                    if (mode == "withdraw") root.CharacterClasses = after = new[] { twin, n.Wizard };
                    throw fault;
                };
                try { run(); } catch (Exception error) { propagated = ReferenceEquals(error.GetBaseException(), fault); }
                finally { readingClasses = null; }
                Check(seen && propagated && ReferenceEquals(root.CharacterClasses, after) && after.Contains(twin) &&
                    (mode != "edit" || ReferenceEquals(after[0], n.Wizard)) &&
                    (mode != "copy" || ReferenceEquals(after.Last(), n.Wizard)) &&
                    after.Any(item => ReferenceEquals(item, c)) == (listed && mode != "withdraw"),
                    "C08A-2 " + patch.Name + " keeps the local view nested, preserves the error and respects a foreign " + mode + " list");
            }
        }
        finally { readingClasses = null; root.CharacterClasses = original; foreign.UnpatchAll("probe.view"); }
    }
    static void CatalogSessions(Natives n, object service, object graph)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); ProgressionRoot root = catalogRoot.Progression; int units = 0; Harmony12.HarmonyInstance ours; object controller = CatalogController(out ours); var lines = new List<string>();
        var foreign = New<BlueprintCharacterClass>("SomebodyElsesClass"); foreign.ComponentsArray = new BlueprintComponent[0];
        Func<BlueprintCharacterClass, LevelUpController> completed = taken =>
        {
            var screen = CatalogScreen(() => CatalogUnit(n.Human, "session-" + units++), LevelUpState.CharBuildMode.CharGen);
            bool done = screen.SelectClass(taken) && (ReferenceEquals(taken, n.Fighter) ? Choose(screen, "FighterFeatSelection", null) : Choose(screen, "Order", "Order of the Lion") && Choose(screen, "Mount", null) && Choose(screen, "Tactician Teamwork Feat", null));
            if (!done || screen.State.RemainingSelections() != 0) throw new InvalidOperationException("the preview is not complete"); return screen;
        };
        Action<LevelUpController> commit = screen => typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(screen, new object[] { screen.Unit });
        try
        {
            CatalogPolicy(lines); var listed = completed(c); commit(listed); string whole = CatalogState(listed.Unit); int points = HitPoints(listed.Unit), before = HitPoints(CatalogUnit(n.Human, "fresh"));
            var cut = completed(c); var original = root.CharacterClasses; root.CharacterClasses = original.Where(x => !ReferenceEquals(x, c)).ToArray(); commit(cut); root.CharacterClasses = original;
            Check(points - before == 11 && HitPoints(cut.Unit) - before == 6, "control: the native rule gives a first Cavalier level 11 hit points while the class is listed, and 6 without it");
            CatalogInstall(controller, CatalogRegistrations()[6], CatalogRegistrations()[6].Token);
            CatalogReads(n, c, ours.Id, true, () => { var screen = completed(c); return () => commit(screen); });
            var ends = new[]
            {
                new { Name = "the mod is switched off", End = (Action)(() => Withdraw(service)), Back = (Action)(() => CatalogOffer(service)) },
                new { Name = "a patch the class needs is lost", End = (Action)(() => { Invoke(Policy, "Apply", "Steal Glory", "UnitCombatEngagementController.ForceAttackOfOpportunity", (Action)(() => { throw new InvalidOperationException("changed"); }), null); InvokeOn(service, "Update"); }),
                    Back = (Action)(() => { CatalogPolicy(lines); CatalogOffer(service); }) },
                new { Name = "another mod replaces the list", End = (Action)(() => root.CharacterClasses = new[] { n.Wizard, foreign, n.Fighter }), Back = (Action)(() => { Withdraw(service); root.CharacterClasses = original.Where(x => !ReferenceEquals(x, c)).ToArray(); CatalogOffer(service); }) }
            };
            foreach (var end in ends)
            {
                var screen = completed(c); var other = completed(n.Fighter); end.End(); var left = root.CharacterClasses; bool gone = !left.Contains(c);
                commit(screen); bool same = ReferenceEquals(root.CharacterClasses, left) && CatalogState(screen.Unit) == whole && HitPoints(screen.Unit) == points;
                commit(other); bool untouched = ReferenceEquals(root.CharacterClasses, left) && CatalogState(other.Unit).EndsWith("FighterClass1") && HitPoints(other.Unit) - before == 11;
                end.Back(); var again = completed(c); commit(again);
                Check(gone && same && CatalogState(again.Unit) == whole && HitPoints(again.Unit) == points && root.CharacterClasses.Contains(c), "C08A-2 a completed Cavalier level, then " + end.Name + ", then Complete: the whole level as chosen with its 11 hit points, the list left as it was, and a later one the same");
                Check(untouched, "C08A-2 the same while a fighter level is open: that level and the list are not disturbed");
            }
        }
        finally { ours.UnpatchAll(ours.Id); CatalogPolicy(null); }
    }

    // ---- The class rows the mouse window keeps from one level-up to the next, and a new choice from a row that is out of date.
    static CharBSelectorLayer CatalogRowsOf(object phase)
    {
        var selector = New<CharBFeatureSelector>("Selector"); var layer = New<CharBSelectorLayer>("Layer"); selector.SelectorLayerBody = layer; selector.SelectorLayerBodySecond = New<CharBSelectorLayer>("SecondLayer"); Put(phase, "m_Selector", selector); return layer;
    }
    static void CatalogRows(Natives n, object service, object graph)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); ProgressionRoot root = catalogRoot.Progression; int units = 0; Harmony12.HarmonyInstance ours; object controller = CatalogController(out ours);
        var window = New<CharacterBuildController>("Window"); window.Class = Blank<CharBPhaseClass>(); window.ClassInChargen = Blank<CharBPhaseClassInChargen>(); var ui = Blank<Kingmaker.UI.UIAccess>(); ui.CharacterBuildController = window; object held = Game.Instance.UI; Put(Game.Instance, "UI", ui);
        CharBSelectorLayer level = CatalogRowsOf(window.Class), creation = CatalogRowsOf(window.ClassInChargen); Action fill = () => { foreach (var layer in new[] { level, creation }) { layer.SelectorItems = new List<CharBuildSelectorItem> { New<CharBuildSelectorItem>("Row"), New<CharBuildSelectorItem>("Row") }; layer.isInit = true; } };
        Func<bool> kept = () => level.SelectorItems.Count == 2 && creation.SelectorItems.Count == 2 && level.isInit && creation.isInit, rebuilt = () => level.SelectorItems.Count == 0 && creation.SelectorItems.Count == 0 && !level.isInit && !creation.isInit;
        Func<LevelUpController> open = () => CatalogScreen(() => CatalogUnit(n.Human, "row-" + units++), LevelUpState.CharBuildMode.CharGen);
        Func<LevelUpController, bool> finish = s => Choose(s, "Order", "Order of the Lion") && Choose(s, "Mount", null) && Choose(s, "Tactician Teamwork Feat", null) && s.State.RemainingSelections() == 0;
        var list = root.CharacterClasses; var without = list.Where(x => !ReferenceEquals(x, c)).ToArray();
        try
        {
            fill(); InvokeOn(service, "Offer"); bool still = kept(); Withdraw(service); bool gone = rebuilt(); fill(); Withdraw(service); bool quiet = kept(); CatalogOffer(service); bool back = rebuilt();
            fill(); root.CharacterClasses = without.Concat(new[] { c, c }).ToArray(); InvokeOn(service, "Offer"); bool ended = rebuilt(); fill(); root.CharacterClasses = without.Concat(new[] { c }).ToArray(); InvokeOn(service, "Offer"); bool cleaned = rebuilt(); CatalogOffer(service);
            Check(still && gone && quiet && back && ended && cleaned, "C08A-2 both class selectors of the mouse window are emptied, to be built again from the list, whenever the offer begins or ends or a stray entry is taken out, and at no other time");

            // The native rule alone lets an old row in.
            Withdraw(service); Check(open().SelectClass(c), "control: without the offer the native rule still admits a new Cavalier from an old row"); CatalogOffer(service);
            CatalogPolicy(null); foreach (int i in new[] { 6, 7, 8, 9 }) CatalogInstall(controller, CatalogRegistrations()[i], CatalogRegistrations()[i].Token);
            var reference = open(); reference.SelectClass(c); finish(reference); typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(reference, new object[] { reference.Unit }); string whole = CatalogState(reference.Unit); int points = HitPoints(reference.Unit);
            var taken = open(); bool accepted = taken.SelectClass(c); var left = open(); left.SelectClass(c); finish(left); Withdraw(service);
            var late = open(); bool refused = !late.SelectClass(c) && late.State.SelectedClass == null, fighter = late.SelectClass(n.Fighter) && late.State.SelectedClass == n.Fighter;
            // The other mod puts its old array back while Mounted Combat is off and nobody takes the class out of it.
            root.CharacterClasses = list; var stale = open(); refused &= !stale.SelectClass(c); root.CharacterClasses = without;
            Check(accepted && refused && fighter, "C08A-2 once the offer has ended a new Cavalier level is refused on every screen, also from an old row or an old list, and the fighter is not");
            bool done = finish(taken); typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(taken, new object[] { taken.Unit });
            bool away = left.SelectClass(n.Fighter) && !left.SelectClass(c); CatalogOffer(service); bool again = left.SelectClass(c) && finish(left);
            Check(done && CatalogState(taken.Unit) == whole && HitPoints(taken.Unit) == points && away && again, "C08A-2 a Cavalier level accepted before can be finished and completed whole; left for another class it is not taken again until the class is offered");
            CatalogClicks(n, service, c, window, open);
        }
        finally { n.Fighter.Archetypes = new BlueprintArchetype[0]; ours.UnpatchAll(ours.Id); Put(Game.Instance, "UI", held); if (!(bool)Get(service, "PrivatelyPublished")) { root.CharacterClasses = without; CatalogOffer(service); } }
    }

    // What a subscriber of the gamepad's chosen row sees, as the native phase subscribes itself.
    sealed class RowObserver : IObserver<CharGenClassSelectorItemVM>
    {
        public Action<CharGenClassSelectorItemVM> Next;
        public void OnNext(CharGenClassSelectorItemVM value) { Next(value); }
        public void OnError(Exception error) { throw error; }
        public void OnCompleted() { }
    }
    // The native redraw of the class rows with nothing but the engine taken out: copies of the game's own phase, selector and layer methods,
    // in which calls into Unity, the doll, the scores and the labels are dropped and a row is a plain object that remembers its class. The
    // product's call goes to the copies, because a method that calls the engine cannot itself be patched here.
    static readonly string[] engineTypes = { "CharDollBase", "CharSScores", "CharBAttentionMark", "CharSLoadDefaultProgressionButton", "CharBClothColorSelector", "UISection", "LocalizedString" };
    static readonly string[] engineMethods = { "UpdateMark", "SetDescriptionData", "SetupAutolevelupButton", "SetupColors", "SetLabel", "ActivateDescription", "Init", "Clear", "UpdateLayout", "Show", "ReInit", "TryUpdateClassLevel" };
    static readonly Dictionary<MethodBase, MethodInfo> copies = new Dictionary<MethodBase, MethodInfo>();
    static bool rowFault;
    static IEnumerable<HarmonyLib.CodeInstruction> WithoutEngine(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            var called = instruction.operand as MethodInfo; MethodInfo copy; string space = called == null ? "" : called.DeclaringType.Namespace ?? "";
            if (called != null && copies.TryGetValue(called, out copy)) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = copy; yield return instruction; continue; }
            bool dropped = called != null && !(called.Name.StartsWith("op_") && called.DeclaringType == typeof(UnityEngine.Object)) && (space.StartsWith("UnityEngine") || space.StartsWith("TMPro") || engineTypes.Contains(called.DeclaringType.Name) || space.StartsWith("Kingmaker") && engineMethods.Contains(called.Name));
            if (!dropped) { yield return instruction; continue; }
            int arguments = called.GetParameters().Length + (called.IsStatic ? 0 : 1); yield return new HarmonyLib.CodeInstruction(System.Reflection.Emit.OpCodes.Nop) { labels = instruction.labels, blocks = instruction.blocks };
            for (int i = 0; i < arguments; i++) yield return new HarmonyLib.CodeInstruction(System.Reflection.Emit.OpCodes.Pop);
            if (called.ReturnType != typeof(void)) yield return new HarmonyLib.CodeInstruction(called.ReturnType.IsValueType ? System.Reflection.Emit.OpCodes.Ldc_I4_0 : System.Reflection.Emit.OpCodes.Ldnull);
        }
    }
    static bool SkipNative() { return false; }
    static void LevelPage(CharBPhaseClass page) { throw new NotImplementedException(); }
    static void CreationPage(CharBPhaseClassInChargen page) { throw new NotImplementedException(); }
    static void SelectorFill(CharBFeatureSelector selector, BlueprintCharacterClass[] classes, bool description) { throw new NotImplementedException(); }
    static void LayerFill(CharBSelectorLayer layer, BlueprintCharacterClass[] classes, CharBFeatureSelector selector) { throw new NotImplementedException(); }
    static void LayerLight(CharBSelectorLayer layer) { throw new NotImplementedException(); }
    static void LayerSwitch(CharBSelectorLayer layer, bool state, CharBuildSelectorItem item) { throw new NotImplementedException(); }
    static CharBuildSelectorItem NextRow(CharBSelectorLayer layer, int index) { if (rowFault) throw new InvalidOperationException("injected redraw fault"); var row = New<CharBuildSelectorItem>("Row"); layer.SelectorItems.Add(row); return row; }
    static void RowInit(CharBuildSelectorItem row, BlueprintCharacterClass taken, bool level, CharBSelectorLayer layer, UnityEngine.Events.UnityAction action) { Put(row, "CharacterClass", taken); }
    static void CatalogRedraw(HarmonyLib.Harmony engine)
    {
        Func<string, MethodInfo> mine = name => typeof(CavalierChassisProbe).GetMethod(name, F); Type layer = typeof(CharBSelectorLayer); copies.Clear();
        copies[layer.GetMethod("GetNextItem", F)] = mine("NextRow"); copies[typeof(CharBuildSelectorItem).GetMethods(F).Single(m => m.Name == "Init" && m.GetParameters()[0].ParameterType == typeof(BlueprintCharacterClass))] = mine("RowInit");
        copies[layer.GetMethod("SilentSwitch", F)] = mine("LayerSwitch"); copies[layer.GetMethod("FillDataLightClass", F)] = mine("LayerLight"); copies[layer.GetMethod("FillData", F, null, new[] { typeof(BlueprintCharacterClass[]), typeof(CharBFeatureSelector) }, null)] = mine("LayerFill");
        copies[typeof(CharBFeatureSelector).GetMethod("FillData", F, null, new[] { typeof(BlueprintCharacterClass[]), typeof(bool) }, null)] = mine("SelectorFill"); copies[typeof(CharBPhaseClass).GetMethod("SetupSelector", F)] = mine("LevelPage"); copies[typeof(CharBPhaseClassInChargen).GetMethod("SetupSelector", F)] = mine("CreationPage");
        foreach (var pair in copies.Where(p => p.Value.Name != "NextRow" && p.Value.Name != "RowInit").ToArray()) HarmonyLib.Harmony.ReversePatch(pair.Key, new HarmonyLib.HarmonyMethod(pair.Value), mine("WithoutEngine"));
        engine.Patch(K("KingmakerMountedCombat.Integration.CavalierLevelSessions").GetMethod("Takes", F, null, new[] { typeof(CharacterBuildController), typeof(BlueprintCharacterClass) }, null), null, null, new HarmonyLib.HarmonyMethod(mine("WithoutEngine")));
    }

    // A rejected click on an old row, on both interfaces: what was chosen before stays.
    static void CatalogClicks(Natives n, object service, BlueprintCharacterClass c, CharacterBuildController window, Func<LevelUpController> open)
    {
        var archetype = New<BlueprintArchetype>("FighterArchetype"); var trick = New<BlueprintFeature>("ArchetypeTrick"); trick.Ranks = 1; trick.ComponentsArray = new BlueprintComponent[0]; archetype.AddFeatures = new[] { new LevelEntry { Level = 1, Features = new List<BlueprintFeatureBase> { trick } } }; archetype.RemoveFeatures = new LevelEntry[0]; archetype.ComponentsArray = new BlueprintComponent[0]; n.Fighter.Archetypes = new[] { archetype };
        Func<Func<LevelUpController>, LevelUpController> armed = from => { var screen = from(); if (!screen.SelectClass(n.Fighter) || !screen.AddArchetype(archetype) || !Choose(screen, "FighterFeatSelection", null)) throw new InvalidOperationException("fighter"); return screen; }; Func<LevelUpController> fighter = () => armed(open);
        Func<LevelUpController, string> all = s => CatalogState(s.Preview) + " / " + string.Join("+", s.LevelUpActions.Select(a => a.GetType().Name).ToArray()) + " / " + s.State.RemainingSelections();
        CatalogOffer(service); var mouse = fighter(); var pad = fighter(); string before = all(mouse); Withdraw(service); var native = fighter(); bool cleared = !native.SelectClass(c) && native.State.SelectedClass == null;
        Check(cleared && before.Contains("FighterClass1*") && before.EndsWith(" / 0"), "control: the game gives the earlier class up before it asks about the new one");

        // Character creation has a class page of its own, level-up and retraining share the other; both are redrawn by the game's own code.
        object preview; FieldInfo log = K("KingmakerMountedCombat.Integration.MountedPatchController").GetNestedType("PatchBridge", F).GetField("Logger", F); object heldLog = log.GetValue(null), texts = catalogRoot.LocalizedTexts; var engine = new HarmonyLib.Harmony("probe.redraw"); int sessions = 0;
        try
        {
            log.SetValue(null, Recorder()); catalogRoot.LocalizedTexts = Blank<LocalizedTexts>(); catalogRoot.LocalizedTexts.UserInterfacesText = Blank<Kingmaker.Blueprints.Root.Strings.UIStrings>(); catalogRoot.LocalizedTexts.UserInterfacesText.CharGen = Blank<Kingmaker.Blueprints.Root.Strings.UICharGen>(); CatalogRedraw(engine);
            foreach (var page in new[] { new { Name = "creating a character", Mode = LevelUpState.CharBuildMode.CharGen, Phase = (object)window.ClassInChargen, Other = (object)window.Class }, new { Name = "retraining one", Mode = LevelUpState.CharBuildMode.Respec, Phase = (object)window.Class, Other = (object)window.ClassInChargen } })
            {
                var session = armed(() => CatalogScreen(() => CatalogUnit(n.Human, "click-" + sessions++), page.Mode)); string chose = all(session); preview = session.Preview; Put(window, "LevelUpController", session);
                Func<object, CharBSelectorLayer> rowsOf = of => ((CharBFeatureSelector)Get(of, "m_Selector")).SelectorLayerBody; var drawnRows = rowsOf(page.Phase); rowsOf(page.Other).SelectorItems.Clear();
                Action stale = () => { drawnRows.SelectorItems = new List<CharBuildSelectorItem>(); drawnRows.CurrentItem = null; }; Func<string> click = () => { string fault = ""; try { window.SetClass(c); } catch (Exception error) { fault = error.GetType().Name; } return fault; };
                stale(); int from = logged.Count; string thrown = click(); bool drawn = drawnRows.SelectorItems.Select(r => r.CharacterClass).SequenceEqual(catalogRoot.Progression.CharacterClasses) && drawnRows.SelectorItems.Count > 1 && !drawnRows.SelectorItems.Any(r => r.CharacterClass == c) && drawnRows.CurrentItem != null && drawnRows.CurrentItem.CharacterClass == n.Fighter && rowsOf(page.Other).SelectorItems.Count == 0;
                Check(thrown == "" && Logged(from, "Cavalier class rows") == 0 && drawn && all(session) == chose && ReferenceEquals(session.Preview, preview), "C08A-2 the mouse window " + page.Name + ": a click on a Cavalier row that outlived the offer changes nothing, the fighter, his archetype, feat and preview stay, and the game draws the rows again without the Cavalier and with the fighter chosen");
                stale(); rowFault = true; from = logged.Count; thrown = click(); rowFault = false; Check(thrown == "" && Logged(from, "Cavalier class rows") == 1 && Logged(from, "injected redraw fault") == 1 && all(session) == chose && ReferenceEquals(session.Preview, preview), "C08A-2 and a redraw that fails is reported, with the choice still untouched");
            }
        }
        finally { rowFault = false; engine.UnpatchAll("probe.redraw"); log.SetValue(null, heldLog); catalogRoot.LocalizedTexts = (LocalizedTexts)texts; Put(window, "LevelUpController", null); }

        var phase = (CharGenClassPhaseVM)FormatterServices.GetUninitializedObject(typeof(CharGenClassPhaseVM)); Func<BlueprintCharacterClass, CharGenClassSelectorItemVM> row = taken => { var made = (CharGenClassSelectorItemVM)FormatterServices.GetUninitializedObject(typeof(CharGenClassSelectorItemVM)); Put(made, "Class", taken); return made; };
        CharGenClassSelectorItemVM cavalierRow = row(c), fighterRow = row(n.Fighter); var rows = new List<CharGenClassSelectorItemVM> { fighterRow, cavalierRow }; Put(phase, "m_ClassesForListSelector", rows); Put(phase, "m_LevelUpController", pad);
        FieldInfo available = typeof(CharGenPhaseBaseVM).GetField("m_IsAvailable", F), chosenField = typeof(CharGenClassPhaseVM).GetField("ChosenClass", F); Put(phase, "m_IsAvailable", Activator.CreateInstance(available.FieldType, new object[] { true }));
        object chosen = Activator.CreateInstance(chosenField.FieldType); Put(phase, "ChosenClass", chosen); PropertyInfo value = chosenField.FieldType.GetProperty("Value"); value.SetValue(chosen, fighterRow, null); preview = pad.Preview; int calls = 0;
        ((IObservable<CharGenClassSelectorItemVM>)chosen).Subscribe(new RowObserver { Next = item => { if (calls++ > 0) phase.OnSelectorClassChanged(item == null ? null : item.Class); } });
        value.SetValue(chosen, cavalierRow, null); bool same = all(pad) == before && ReferenceEquals(pad.Preview, preview), back = ReferenceEquals(value.GetValue(chosen, null), fighterRow);
        engine.Patch(typeof(Kingmaker.UI.Common.UILog).GetMethod("VMCreated", F), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("SkipNative", F)));
        // The arrows of character creation and retraining, with the native selector and setters as GetClassSelectorVm makes them.
        Type arrowType = typeof(CharGenClassPhaseVM).GetField("ClassSequentionalSelectorVM", F).FieldType, entryType = arrowType.BaseType.GetGenericArguments()[0]; var entries = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(entryType));
        foreach (var one in rows) { var target = one; object entry = Activator.CreateInstance(entryType); Put(entry, "Title", names[one.Class]); Put(entry, "Setter", (Action)(() => value.SetValue(chosen, target, null))); entries.Add(entry); }
        object arrows = Activator.CreateInstance(arrowType, entries, entries[0], true); Put(phase, "m_ClassesForSequentionalSelector", rows.Select(r => r.Class).ToList()); Put(phase, "ClassSequentionalSelectorVM", arrows);
        Func<string> shows = () => { object title = Get(arrows, "Value"), index = Get(arrows, "CurrentIndex"); return title.GetType().GetProperty("Value").GetValue(title, null) + " " + index.GetType().GetProperty("Value").GetValue(index, null); };
        foreach (string way in new[] { "OnRight", "OnLeft" })
        {
            string at = shows(); InvokeOn(arrows, way); bool agrees = at == "FighterClass 0" && shows() == at && ReferenceEquals(value.GetValue(chosen, null), fighterRow) && all(pad) == before && ReferenceEquals(pad.Preview, preview);
            Check(agrees, "C08A-2 the gamepad's " + (way == "OnRight" ? "right" : "left") + " arrow onto the withdrawn Cavalier: title, index, chosen row, preview and choices all stay with the fighter (" + shows() + ")");
        }
        CatalogOffer(service); InvokeOn(arrows, "OnRight"); bool later = pad.State.SelectedClass == c && shows() == "CavalierClass 1"; Withdraw(service); InvokeOn(arrows, "OnRight"); bool away = pad.State.SelectedClass == n.Fighter && shows() == "FighterClass 0";
        Check(same && back && later && away, "C08A-2 the gamepad: the same click changes nothing and the fighter's row is the chosen one again; with the offer back the class is taken as usual, and another class can always be");
    }

    // A foreign class that has the Cavalier's identity, in a library where the Cavalier therefore did not register.
    static void CatalogForeign(Natives n, object service, object graph)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); ProgressionRoot root = catalogRoot.Progression; var list = root.CharacterClasses; int units = 0; Harmony12.HarmonyInstance ours; object controller = CatalogController(out ours); var lines = new HarmonyLib.Harmony("probe.foreign");
        var twin = New<BlueprintCharacterClass>("SameIdentity"); foreach (var field in typeof(BlueprintCharacterClass).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) field.SetValue(twin, field.GetValue(n.Fighter));
        twin.AssetGuid = c.AssetGuid; twin.ComponentsArray = new BlueprintComponent[0]; var boon = New<BoonLogicPartyBuff>("Boon"); var state = Blank<PlayerDungeonState>(); Put(state, "m_Seed", 4711); Put(Game.Instance.Player, "DungeonState", state); MethodInfo native = typeof(BoonLogicPartyBuff).GetMethod("GetCharacterClass", F);
        Func<BlueprintCharacterClass[]> draw = () => Enumerable.Range(1, 60).Select(stage => (BlueprintCharacterClass)native.Invoke(boon, new object[] { stage })).ToArray();
        try
        {
            Natives taken = CatalogNatives(); taken.Add(c.AssetGuid, twin); object rootAnimal = rootAnimalOverride; rootAnimalOverride = taken.Animal; bool registered = Refusal(taken.ById, taken.All) == null; rootAnimalOverride = rootAnimal;
            Withdraw(service); lines.Patch(native, null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("BoonNames", F)));
            root.CharacterClasses = new[] { n.Fighter, n.Wizard, twin }; var plain = draw(); CatalogPolicy(null); foreach (int i in new[] { 6, 7, 8, 9, 10 }) CatalogInstall(controller, CatalogRegistrations()[i], CatalogRegistrations()[i].Token);
            var screen = CatalogScreen(() => CatalogUnit(n.Human, "foreign-" + units++), LevelUpState.CharBuildMode.CharGen); bool done = screen.SelectClass(twin) && screen.State.SelectedClass == twin && screen.State.RemainingSelections() == 0;
            screen.SelectName("again"); typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(screen, new object[] { screen.Unit }); bool whole = screen.Unit.Progression.GetClassLevel(twin) == 1 && screen.Unit.Stats.BaseAttackBonus.BaseValue == 1;
            root.CharacterClasses = new[] { n.Fighter, n.Wizard, twin, c }; var both = draw(); root.CharacterClasses = new[] { n.Fighter, n.Wizard, twin }; var shown = draw(); bool mine = !CatalogScreen(() => CatalogUnit(n.Human, "foreign-" + units++), LevelUpState.CharBuildMode.CharGen).SelectClass(c);
            Check(!registered && plain.Contains(twin) && shown.SequenceEqual(plain) && both.SequenceEqual(plain) && done && whole && mine, "C08A-2 a foreign class with the Cavalier's identity, which keeps ours from registering, stays fully usable: chosen, replayed, completed and drawn for a dungeon boon as without us, while our own is refused and never drawn");
        }
        finally { lines.UnpatchAll("probe.foreign"); ours.UnpatchAll(ours.Id); root.CharacterClasses = list.Where(x => !ReferenceEquals(x, c)).ToArray(); CatalogOffer(service); }
    }

    // ---- The real switch-off with a level open: CompositionRoot.SetEnabled(false), its sequence, the class service and the companion service
    // with its lists. Only the world's own teardown, which needs a running game, is answered for.
    static int answer;
    static IEnumerable<HarmonyLib.CodeInstruction> Answered(IEnumerable<HarmonyLib.CodeInstruction> body) { yield return new HarmonyLib.CodeInstruction(System.Reflection.Emit.OpCodes.Ldc_I4, answer); yield return new HarmonyLib.CodeInstruction(System.Reflection.Emit.OpCodes.Ret); }
    static IEnumerable<HarmonyLib.CodeInstruction> Skipped(IEnumerable<HarmonyLib.CodeInstruction> body) { yield return new HarmonyLib.CodeInstruction(System.Reflection.Emit.OpCodes.Ret); }
    static object CatalogCompanions(Natives n, BlueprintFeature[] original)
    {
        Type type = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService"), lease = K("KingmakerMountedCombat.Domain.ExactAppendOnlyArrayLease`1").MakeGenericType(typeof(BlueprintFeature)), set = K("KingmakerMountedCombat.Domain.KmcCombatFeatPublicationSet`2").MakeGenericType(typeof(BlueprintFeatureSelection), typeof(BlueprintFeature));
        object companions = type.GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { Recorder() }); var ranger = New<BlueprintFeatureSelection>("RangerCompanions"); ranger.AllFeatures = new BlueprintFeature[] { original[0] }; n.CombatPick.AllFeatures = original;
        Put(companions, "state", Enum.Parse(K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintState"), "Registered")); Put(companions, "rangerSelection", ranger);
        Put(companions, "selectionLease", lease.GetConstructor(new[] { typeof(BlueprintFeature[]), typeof(BlueprintFeature[]) }).Invoke(new object[] { ranger.AllFeatures, new[] { New<BlueprintFeature>("RangerHorse") } }));
        Func<BlueprintFeatureSelection, BlueprintFeature[]> read = s => s.AllFeatures; Action<BlueprintFeatureSelection, BlueprintFeature[]> write = (s, value) => s.AllFeatures = value; var lists = new[] { n.CombatPick };
        Put(companions, "mountedCombatPublication", set.GetConstructors().Single(x => x.GetParameters().Length == 7).Invoke(new object[] { lists, lists, n.MountedFeats[0], n.MountedFeats[1], n.MountedFeats[2], read, write }));
        InvokeOn(companions, "SetSelectionEnabled", true); return companions;
    }
    static void CatalogDisable(Natives n, object service, object graph)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); var gendarme = (BlueprintArchetype)Get(graph, "Gendarme"); BlueprintFeature[] feats = n.CombatPick.AllFeatures, original = feats.Where(f => !n.MountedFeats.Contains(f)).ToArray(); BlueprintFeature combat = n.MountedFeats[0];
        Harmony12.HarmonyInstance ours; object controller = CatalogController(out ours); var world = new HarmonyLib.Harmony("probe.disable"); Type type = K("KingmakerMountedCombat.CompositionRoot"), boundary = type.GetNestedType("LifecycleBoundary", F), sequence = K("KingmakerMountedCombat.Integration.MountedServiceTeardownSequence"); int units = 0;
        Action<MethodInfo, string, int> stand = (method, name, value) => { answer = value; world.Patch(method, null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(name, F))); };
        object held = Game.Instance.UI, contexts = Get(Game.Instance, "RootUiContext"); var ui = Blank<Kingmaker.UI.UIAccess>(); var window = New<CharacterBuildController>("Window"); ui.CharacterBuildController = window;
        object composed = FormatterServices.GetUninitializedObject(type); object companions = CatalogCompanions(n, original); Put(composed, "logger", Recorder()); Put(composed, "cavalierClass", service); Put(composed, "horseCompanion", companions); Put(composed, "mountedChargeMount", FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.MountedChargeMountService")));
        Func<bool> off = () => (bool)InvokeOn(composed, "SetEnabled", false), on = () => (bool)Get(composed, "IsEnabled"), listed = () => catalogRoot.Progression.CharacterClasses.Contains(c) && n.CombatPick.AllFeatures.Contains(combat), pending = () => (bool)Invoke(K("KingmakerMountedCombat.Integration.CavalierLevelSessions"), "Pending");
        Action restart = () => { InvokeOn(companions, "SetSelectionEnabled", true); Put(composed, "IsEnabled", true); CatalogOffer(service); };
        Action<LevelUpController> commit = screen => typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(screen, new object[] { screen.Unit });
        try
        {
            Put(Game.Instance, "UI", ui); CatalogPolicy(null); foreach (int i in new[] { 4, 5, 6, 7 }) CatalogInstall(controller, CatalogRegistrations()[i], CatalogRegistrations()[i].Token);
            stand(sequence.GetMethod("BeginDisable", F), "Answered", 0); stand(boundary.GetMethod("get_ShieldEnabled", F), "Answered", 0); stand(boundary.GetMethod("DisableShield", F), "Answered", 1); stand(boundary.GetMethod("DisableServices", F), "Skipped", 0);
            foreach (var path in new[] { new { Order = "Sword", Archetype = (BlueprintArchetype)null, Level = 6, Slot = "Bonus Combat Feat" }, new { Order = "Sword", Archetype = (BlueprintArchetype)null, Level = 8, Slot = "Bonus Mounted Feat" },
                new { Order = "Lion", Archetype = gendarme, Level = 6, Slot = "Bonus Combat Feat" }, new { Order = "Sword", Archetype = gendarme, Level = 8, Slot = "Bonus Mounted Feat" } })
            {
                Func<UnitDescriptor> make = () => { var unit = CatalogUnit(n.Human, "disable-" + units++); for (int i = 1; i < path.Level; i++) CatalogAdvance(unit, c, "Order of the " + path.Order, path.Archetype); return unit; };
                Func<LevelUpController> complete = () =>
                {
                    var screen = CatalogScreen(make, LevelUpState.CharBuildMode.LevelUp); bool done = screen.SelectClass(c) && Choose(screen, path.Slot, Shown(combat));
                    foreach (string open in screen.State.Selections.Where(s => !s.Selected && s.CanSelectAnything(screen.State, screen.Preview)).Select(Title).ToArray()) done &= Choose(screen, open, null);
                    if (!done || screen.State.RemainingSelections() != 0) throw new InvalidOperationException("the preview is not complete"); return screen;
                };
                restart(); var slot = (BlueprintFeatureSelection)(path.Slot == "Bonus Combat Feat" ? Get(graph, "CombatSelection") : Get(graph, "BonusMountedFeat"));
                Func<UnitDescriptor, string> result = unit => CatalogState(unit) + " / " + HitPoints(unit) + " / " + unit.Progression.Features.GetRank(n.LevelRank) + " / " + string.Join("+", unit.Progression.GetSelections(slot, path.Level).Select(Shown).ToArray());
                var reference = complete(); commit(reference); string whole = result(reference.Unit); string who = (path.Archetype == null ? "a " : "a gendarme ") + path.Order + " taking level " + path.Level + " with Mounted Combat as its " + path.Slot;
                var session = complete(); Put(window, "LevelUpController", session); ui.LevelUpController = session; int from = logged.Count; bool refused = !off() && on() && listed() && Logged(from, "an open level-up holds a choice that needs it") == 1;
                commit(session); bool same = result(session.Unit) == whole && whole.EndsWith(" / " + path.Level + " / " + Shown(combat)) && session.Unit.Progression.Features.HasFact(combat);
                Put(window, "LevelUpController", null); bool then = off() && !on() && !listed();
                Check(refused && same && then, "C08A-2 " + who + ": the real switch-off is refused while that level is open, Complete gives the feat, its record, hit points and mount rank as chosen, and the switch-off then succeeds");
                restart(); var canceled = complete(); ui.LevelUpController = canceled; bool free = off(); commit(canceled);
                Check(free && !canceled.Unit.Progression.Features.HasFact(combat), "control: a canceled level, which the game still names as its last, does not hold the switch-off up; completed after one it would have lost the feat");
            }
            CatalogContinue(n, graph, companions, window, ui, off, on, restart, commit, pending);
            CatalogManager(n, composed, window, off, restart, fighterless => CatalogScreen(() => CatalogUnit(n.Human, "manager-" + units++), LevelUpState.CharBuildMode.CharGen), c);
            restart(); Func<string, LevelUpController> fighter = feat => { var screen = CatalogScreen(() => CatalogUnit(n.Human, "fighter-" + units++), LevelUpState.CharBuildMode.LevelUp); if (!screen.SelectClass(n.Fighter) || !Choose(screen, "FighterFeatSelection", feat)) throw new InvalidOperationException("fighter"); return screen; };
            Put(window, "LevelUpController", fighter(Shown(combat))); bool needs = pending(); Put(window, "LevelUpController", fighter(Shown(original[1]))); bool unrelated = !pending(); Put(window, "LevelUpController", null);
            Check(needs && unrelated, "C08A-2 the same rule for every class: a fighter's level with Mounted Combat holds the switch-off up, one with another feat does not");

            // The gamepad's screens keep their session in the interface context of the scene, and clear it on completion and on cancel.
            var cavalier = CatalogScreen(() => CatalogUnit(n.Human, "pad-" + units++), LevelUpState.CharBuildMode.CharGen); cavalier.SelectClass(c); ui.LevelUpController = cavalier; var seen = new List<bool>();
            foreach (string path in new[] { "InGameUiContext.m_StaticPartContext.CharcaterServiceContext", "m_KingdomUiContext.m_StaticPartContext.CharcaterServiceContext", "m_GlobalMapUiContext.m_StaticPartContext.CharacterServiceContext", "m_CityBuilderUiContext.m_StaticPartContext.CharacterServiceContext", "m_MainMenuUiContext.m_CanvasPartContext" })
            {
                object at = FormatterServices.GetUninitializedObject(typeof(Kingmaker.Assets.UI.Context.RootUiContext)); Put(Game.Instance, "m_RootUiContext", at);
                foreach (string step in path.Split('.')) { var field = at.GetType().GetField(step, F) ?? at.GetType().GetField("<" + step + ">k__BackingField", F); object next = FormatterServices.GetUninitializedObject(field.FieldType); field.SetValue(at, next); at = next; }
                string session = path.EndsWith("CanvasPartContext") ? "m_LevelUpController" : "LevelUpController"; var screen = FormatterServices.GetUninitializedObject(typeof(Kingmaker.UI._ConsoleUI.CharGen.CharGenVM)); Put(at, session, cavalier); Put(at, "m_CharGenVM", screen); bool shown = pending();
                Put(screen, "m_IsDisposed", true); bool closed = !pending(); Put(screen, "m_IsDisposed", false); Put(at, session, null); seen.Add(shown && closed && !pending());
            }
            Check(seen.Count == 5 && seen.All(x => x), "C08A-2 an open Cavalier level is seen on each of the five gamepad screens, and no longer once the screen has closed, although the game still names the session");
            Put(window, "LevelUpController", cavalier); string message = null; try { InvokeOn(composed, "Dispose"); } catch (InvalidOperationException error) { message = error.Message; }
            Check(message != null && message.Contains("open level-up") && !(bool)Get(composed, "disposed"), "C08A-2 an unload is refused by the same rule, before anything is disposed");
        }
        finally
        {
            ours.UnpatchAll(ours.Id); world.UnpatchAll("probe.disable"); Put(Game.Instance, "UI", held); Put(Game.Instance, "m_RootUiContext", contexts); n.CombatPick.AllFeatures = feats; if (!(bool)Get(service, "PrivatelyPublished")) CatalogOffer(service);
        }
    }

    // The native "Continue" choice of a companion class, whose mixed-class list (Call of the Wild's) admits the mod's companions only by the
    // entries the companion service leases there. The fighter stands for that class.
    static void CatalogContinue(Natives n, object graph, object companions, CharacterBuildController window, Kingmaker.UI.UIAccess ui, Func<bool> off, Func<bool> on, Action restart, Action<LevelUpController> commit, Func<bool> pending)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); int units = 0; var stock = New<BlueprintFeature>("StockWolf"); stock.Ranks = 1; stock.ComponentsArray = new BlueprintComponent[0];
        var filter = New<PrerequisiteFeaturesFromList>("$Companions"); filter.Features = new[] { stock }; filter.Amount = 1; var empty = New<BlueprintFeature>("AnimalCompanionEmptyCompanion"); empty.Ranks = 1; empty.Groups = new FeatureGroup[0]; empty.ComponentsArray = new BlueprintComponent[] { filter };
        var pick = New<BlueprintFeatureSelection>("CompanionSelection"); pick.AllFeatures = new[] { empty }; pick.Mode = SelectionMode.Default; pick.Ranks = 1; pick.Groups = new FeatureGroup[0]; pick.ComponentsArray = new BlueprintComponent[0];
        var items = new[] { (BlueprintFeature)Get(graph, "BondHorse"), (BlueprintFeature)Get(graph, "BondRidingDog") }; var lease = K("KingmakerMountedCombat.Domain.ExactAppendOnlyArrayLease`1").MakeGenericType(typeof(BlueprintFeature));
        Put(companions, "emptyCompanionList", filter); Put(companions, "emptyCompanionItems", items); Put(companions, "emptyCompanionLease", lease.GetConstructor(new[] { typeof(BlueprintFeature[]), typeof(BlueprintFeature[]) }).Invoke(new object[] { filter.Features, items })); Put(companions, "cavalierOwnsEmptyLease", true);
        var first = n.Fighter.Progression.LevelEntries.Single(e => e.Level == 1); first.Features.Add(pick);
        try
        {
            foreach (var path in new[] { new { Race = n.Human, Order = "Sword", Mount = "horse" }, new { Race = n.Halfling, Order = "Paw", Mount = "riding dog" }, new { Race = n.Human, Order = (string)null, Mount = "stock companion and nothing of the mod" } })
            {
                Func<UnitDescriptor> make = () => { var unit = CatalogUnit(path.Race, "continue-" + units++); if (path.Order != null) CatalogAdvance(unit, c, "Order of the " + path.Order); else unit.AddFact(stock); return unit; };
                Func<LevelUpController> complete = () => { var screen = CatalogScreen(make, LevelUpState.CharBuildMode.LevelUp); if (!screen.SelectClass(n.Fighter) || !Choose(screen, Shown(pick), Shown(empty)) || !Choose(screen, "FighterFeatSelection", Shown(n.CombatPick.AllFeatures[1])) || screen.State.RemainingSelections() != 0) throw new InvalidOperationException("continue"); return screen; };
                Func<UnitDescriptor, bool> keeps = unit => unit.Progression.Features.HasFact(empty) && unit.Progression.GetSelections(pick, 1).SequenceEqual(new[] { empty }) && unit.Progression.GetClassLevel(n.Fighter) == 1;
                restart(); var session = complete(); Put(window, "LevelUpController", session); ui.LevelUpController = session; bool held = pending(), answered = off(), still = on(); commit(session); bool kept = keeps(session.Unit); Put(window, "LevelUpController", null);
                if (path.Order == null) { Check(!held && answered && !still && kept, "control: a level of a character with a " + path.Mount + " does not hold the switch-off up, and his Continue choice survives it"); continue; }
                bool then = off() && !on(); restart(); var canceled = complete(); ui.LevelUpController = canceled; bool free = off(); commit(canceled);
                Check(held && !answered && still && kept && then, "C08A-2 a Cavalier with the mod's " + path.Mount + " takes a companion class and its native Continue: the switch-off is refused until the level is completed with the choice and its record, and then succeeds");
                Check(free && !keeps(canceled.Unit) && canceled.Unit.Progression.GetClassLevel(n.Fighter) == 1, "control: canceled, the same level frees the switch-off; completed after one it would have lost the choice and kept the level");
            }
        }
        finally { first.Features.Remove(pick); Put(companions, "cavalierOwnsEmptyLease", false); Put(companions, "emptyCompanionList", null); Put(companions, "emptyCompanionLease", null); }
    }

    // The mod manager's own switch, as its window works it: it writes its setting first, then asks the mod through the registered callback.
    // The setting goes through the manager's own saved form in memory; its Params.xml is never read or written.
    static void CatalogManager(Natives n, object composed, CharacterBuildController window, Func<bool> off, Action restart, Func<object, LevelUpController> open, BlueprintCharacterClass c)
    {
        Type main = K("KingmakerMountedCombat.Main"); FieldInfo registered = main.GetField("OnToggle", F), root = main.GetField("root", F); MethodInfo toggle = main.GetMethod("OnToggle", F); Type entryType = toggle.GetParameters()[0].ParameterType, manager = entryType.DeclaringType, param = manager.GetNestedType("Param", F), saved = param.GetNestedType("Mod", F);
        Version version = manager.Assembly.GetName().Version; FieldInfo enabled = entryType.GetField("Enabled", F); MethodInfo setActive = entryType.GetProperty("Active", F).GetSetMethod();
        var body = HarmonyLib.PatchProcessor.GetOriginalInstructions(manager.GetNestedType("UI", F).GetMethod("DrawTab", F)).ToList(); int writes = body.FindIndex(i => i.opcode == System.Reflection.Emit.OpCodes.Stfld && Equals(i.operand, enabled)), asks = body.FindIndex(i => Equals(i.operand, setActive));
        Check(writes >= 0 && asks > writes && body.Skip(writes).Take(asks - writes).Count() < 40 && body.Count(i => i.opcode == System.Reflection.Emit.OpCodes.Stfld && Equals(i.operand, enabled)) == 1, "control: the installed mod manager " + version + " writes its setting before it asks the mod, and once");
        Func<object> make = () => { object made = FormatterServices.GetUninitializedObject(entryType), info = Activator.CreateInstance(entryType.Assembly.GetType(manager.FullName + "+ModInfo", true)); SetMember(info, "Id", "KingmakerMountedCombat"); SetMember(info, "AssemblyName", "KingmakerMountedCombat.dll"); Put(made, "Info", info); Put(made, "Enabled", true); Put(made, "Logger", Activator.CreateInstance(entryType.GetNestedType("ModLogger", F), "KingmakerMountedCombat")); return made; };
        object entry = make(); Put(entry, "mStarted", true); Put(entry, "mActive", true); FieldInfo callback = entryType.GetField("OnToggle", F); callback.SetValue(entry, Delegate.CreateDelegate(callback.FieldType, toggle)); object heldRoot = root.GetValue(null);
        Action<bool> click = value => { Put(entry, "Enabled", value); setActive.Invoke(entry, new object[] { value }); }; Func<bool> active = () => (bool)Get(entry, "Active"), setting = () => (bool)enabled.GetValue(entry);
        // Param.Save's own copy of the setting, the manager's serializer, and ReadModParams of the next start.
        Type serializer = Type.GetType("System.Xml.Serialization.XmlSerializer, System.Xml, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089", true);
        Func<bool> nextStart = () =>
        {
            object settings = Activator.CreateInstance(param), mod = Activator.CreateInstance(saved); Put(mod, "Id", "KingmakerMountedCombat"); Put(mod, "Enabled", setting()); ((IList)Get(settings, "ModParams")).Add(mod); object xml = Activator.CreateInstance(serializer, param); var text = new StringWriter(); serializer.GetMethod("Serialize", new[] { typeof(TextWriter), typeof(object) }).Invoke(xml, new object[] { text, settings });
            object read = serializer.GetMethod("Deserialize", new[] { typeof(TextReader) }).Invoke(xml, new object[] { new StringReader(text.ToString()) }), next = make(); var all = (IList)manager.GetField("modEntries", F).GetValue(null); all.Add(next); try { InvokeOn(read, "ReadModParams"); } finally { all.Remove(next); } return (bool)enabled.GetValue(next);
        };
        try
        {
            root.SetValue(null, composed); restart(); var session = open(null); session.SelectClass(c); Put(window, "LevelUpController", session); click(false); bool refused = active() && setting() && nextStart();
            click(false); refused &= active() && setting(); Put(window, "LevelUpController", null); click(false); bool done = !active() && !setting() && !nextStart();
            Check(refused && done, "C08A-2 a refused switch-off leaves the mod manager's own setting on, also for the next start; once the level is gone the same switch turns the mod off, and that is kept");
        }
        finally { root.SetValue(null, heldRoot); }
    }

    // ---- 2. Patches that depend on each other: all or none, and the lent feat never reaches a permanent choice without them.
    static GameLogicComponent Lend(UnitDescriptor recipient, BlueprintBuff share, UnitEntityData caster)
    {
        var buff = Blank<Buff>(); Put(buff, "Blueprint", share); Put(buff, "Owner", recipient); var source = (GameLogicComponent)share.ComponentsArray.Single();
        var holder = (GameLogicComponent)typeof(object).GetMethod("MemberwiseClone", F).Invoke(source, null); names[holder] = names[source]; holder.Fact = buff; Put(holder, "Owner", recipient);
        Put(buff, "m_Components", new List<GameLogicComponent> { holder }); Put(buff, "m_Context", new Kingmaker.UnitLogic.Mechanics.MechanicsContext(caster, caster.Descriptor, share)); SourceState(buff, true, false, true); recipient.Buffs.RawFacts.Add(buff);
        holder.OnFactActivate(); return holder;
    }
    static void Expire(GameLogicComponent holder) { var buff = (Buff)holder.Fact; SourceState(buff, true, true, true); holder.OnFactDeactivate(); SourceState(buff, false, false, false); buff.Owner.Buffs.RawFacts.Remove(buff); }
    static int Copies(UnitDescriptor unit, BlueprintFeature feat) { return unit.Progression.Features.RawFacts.Count(f => ReferenceEquals(f.Blueprint, feat)); }
    static void CatalogGroups(Natives n, object graph)
    {
        Harmony12.HarmonyInstance ours; object controller = CatalogController(out ours); var lines = new List<string>(); var all = CatalogRegistrations(); int units = 0;
        Type challenge = K("KingmakerMountedCombat.Integration.CavalierChallengeService"), tactician = K("KingmakerMountedCombat.Integration.CavalierTacticianService"); object session = new object(); FieldInfo presence = tactician.GetField("StatePresence", F);
        Invoke(challenge, "Start", (Action<string>)(text => reported.Add(text)), typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(graph.GetType()).Invoke(null, new[] { graph }), (Func<object>)(() => session), (Func<IEnumerable<UnitEntityData>>)(() => new UnitEntityData[0]), (Action<Buff>)(buff => { }));
        presence.SetValue(null, (Func<UnitEntityData, bool>)(unit => true));
        BlueprintFeature feat = n.Teamwork[0]; var share = ((BlueprintBuff[])Get(graph, "TacticianShares"))[0]; BlueprintFeature[] feats = n.CombatPick.AllFeatures; n.CombatPick.AllFeatures = new[] { feat }.Concat(feats).ToArray();
        var caster = CatalogUnit(n.Human, "lender"); for (int i = 0; i < 1; i++) CatalogAdvance(caster, (BlueprintCharacterClass)Get(graph, "Class"), "Order of the Lion");
        // An ally opens a level-up with a free feat choice, learns the same feat for good, and the share ends.
        Func<UnitDescriptor, UnitDescriptor> learn = ally =>
        {
            var screen = CatalogScreen(() => CatalogUnit(n.Human, "copy-" + units++), LevelUpState.CharBuildMode.LevelUp); Put(screen, "Unit", ally);
            if (!screen.SelectClass(n.Fighter) || !Choose(screen, "FighterFeatSelection", Shown(feat))) throw new InvalidOperationException("the feat cannot be chosen on the copy");
            typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(screen, new object[] { ally }); return ally;
        };
        try
        {
            CatalogPolicy(lines); var victim = CatalogUnit(n.Human, "victim-of-the-gap"); var lent = Lend(victim, share, caster.Unit); int during = Copies(victim, feat); learn(victim); Expire(lent);
            Check(during == 1 && Copies(victim, feat) == 0, "control: a lent feat left on the real character at the commit swallows the permanent choice of the same feat");

            // The one registration that keeps it off the real character is lost; the others fit.
            for (int i = 0; i < 4; i++) CatalogInstall(controller, all[i], i == 3 ? all[i].Token + 1 : all[i].Token);
            bool some = Patched(ours, all[1]); Invoke(Policy, "Settle");
            Check(some && !all.Take(4).Any(p => Patched(ours, p)) && lines.Count == 1 && lines[0].Contains("LevelUpController.ApplyLevelup") && (bool)Invoke(Policy, "Lost", "Tactician"), "C08A-2 one Tactician patch lost: the others of the group are taken back, with one log line");
            var saved = CatalogUnit(n.Human, "saved-ally"); CatalogPolicy(lines); var old = Lend(saved, share, caster.Unit); int held = Copies(saved, feat); CatalogInstall(controller, all[3], all[3].Token + 1); Invoke(Policy, "Settle");
            Put(old, "loaded", true); old.OnTurnOn(); int after = Copies(saved, feat); learn(saved); Expire(old);
            Check(held == 1 && after == 0 && Copies(saved, feat) == 1 && Choice2(saved, n, feat), "C08A-3 then a share in a save lends nothing once loaded: the same feat learned for good stays, once, after the share ends");
            var fresh = CatalogUnit(n.Human, "new-ally"); var none = Lend(fresh, share, caster.Unit); int lentNow = Copies(fresh, feat); fresh.AddFact(feat); Expire(none);
            Check(lentNow == 0 && Copies(fresh, feat) == 1, "C08A-3 no new share lends either, and a feat another source gives meanwhile outlives it");
            Check(!(bool)Invoke(tactician, "MayShare", caster, caster.Progression.GetSelections((BlueprintFeatureSelection)Get(graph, "TacticianSelection"), 1).Single()), "C08A-2 and Tactician cannot be used");
            CatalogPolicy(lines); Check((bool)Invoke(tactician, "MayShare", caster, caster.Progression.GetSelections((BlueprintFeatureSelection)Get(graph, "TacticianSelection"), 1).Single()), "control: with every patch in place the same cavalier can share");

            lines.Clear(); CatalogInstall(controller, all[4], all[4].Token); bool first = Patched(ours, all[4]); CatalogInstall(controller, all[5], all[5].Token + 1); Invoke(Policy, "Settle");
            Check(first && !Patched(ours, all[4]) && !Patched(ours, all[5]) && lines.Count == 1, "C08A-2 the two patches of the bonus mounted feat stand or fall together");
        }
        finally { n.CombatPick.AllFeatures = feats; ours.UnpatchAll(ours.Id); CatalogPolicy(null); presence.SetValue(null, null); Invoke(challenge, "Stop", (BlueprintBuff)Get(graph, "ChallengeMark")); }
    }
    static bool Choice2(UnitDescriptor unit, Natives n, BlueprintFeature feat) { return unit.Progression.GetSelections(n.CombatPick, 1).Single() == feat && unit.Progression.Features.Enumerable.Single(f => ReferenceEquals(f.Blueprint, feat)).Source != null; }

    // ---- 3. The list rewritten with the class still, again or wrongly in it.
    static void CatalogRewrites(Natives n, object service, object graph)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); ProgressionRoot root = catalogRoot.Progression; var original = root.CharacterClasses.Where(x => !ReferenceEquals(x, c)).ToArray();
        var foreign = New<BlueprintCharacterClass>("SomebodyElsesClass"); foreign.ComponentsArray = new BlueprintComponent[0]; var twin = New<BlueprintCharacterClass>("SameIdentity"); twin.AssetGuid = c.AssetGuid; twin.ComponentsArray = new BlueprintComponent[0];
        Func<BlueprintCharacterClass[], BlueprintCharacterClass[], bool> is_ = (list, expected) => list.SequenceEqual(expected);
        Action<string, BlueprintCharacterClass[], BlueprintCharacterClass[], bool> rewrite = (name, written, rest, offeredAgain) =>
        {
            catalogRoot.Progression.CharacterClasses = written; InvokeOn(service, "Offer"); bool ended = is_(catalogRoot.Progression.CharacterClasses, rest); CatalogOffer(service);
            bool next = is_(catalogRoot.Progression.CharacterClasses, offeredAgain ? rest.Concat(new[] { c }).ToArray() : rest); Withdraw(service); bool off = is_(catalogRoot.Progression.CharacterClasses, rest);
            catalogRoot.Progression.CharacterClasses = original; CatalogOffer(service);
            Check(ended && next && off && is_(catalogRoot.Progression.CharacterClasses, original.Concat(new[] { c }).ToArray()), "C08A-2 " + name + ": the offer ends at once, " + (offeredAgain ? "is made again with one entry" : "is not made again") + ", and leaves every other entry in its place when switched off");
        };
        rewrite("the class listed twice", new[] { c, n.Wizard, foreign, c, n.Fighter }, new[] { n.Wizard, foreign, n.Fighter }, true);
        // The other mod keeps putting its old array back before the next offer is due.
        bool clean = true; for (int round = 0; round < 3; round++) { root.CharacterClasses = new[] { c, n.Wizard, foreign, c, n.Fighter }; InvokeOn(service, "Offer"); clean &= is_(root.CharacterClasses, new[] { n.Wizard, foreign, n.Fighter }) && !(bool)Get(service, "PrivatelyPublished"); }
        var rest3 = root.CharacterClasses; InvokeOn(service, "Offer"); clean &= ReferenceEquals(root.CharacterClasses, rest3); CatalogOffer(service);
        Check(clean && is_(root.CharacterClasses, new[] { n.Wizard, foreign, n.Fighter, c }), "C08A-2 the same old list put back three times inside the waiting time: every stray entry goes in the same frame, the others keep their places, and one offer follows when it is due"); root.CharacterClasses = original; CatalogOffer(service);
        rewrite("a foreign class with the same identity beside it", new[] { n.Fighter, c, twin, foreign }, new[] { n.Fighter, twin, foreign }, false);
        root.CharacterClasses = new[] { c, n.Fighter, foreign }; InvokeOn(service, "Offer"); bool stays = is_(root.CharacterClasses, new[] { c, n.Fighter, foreign }); Withdraw(service); bool rest2 = is_(root.CharacterClasses, new[] { n.Fighter, foreign }); root.CharacterClasses = original; CatalogOffer(service);
        Check(stays && rest2, "C08A-2 the list rewritten in another order with the one entry kept: nothing is written, and a switch-off takes out that entry alone");
        // A copied root that already holds the entry.
        var copy = Blank<ProgressionRoot>(); copy.CharacterClasses = new[] { foreign }.Concat(root.CharacterClasses).ToArray(); copy.AnimalCompanion = root.AnimalCompanion; copy.XPTable = root.XPTable; catalogRoot.Progression = copy;
        CatalogOffer(service); bool one = copy.CharacterClasses.SequenceEqual(new[] { foreign }.Concat(original).Concat(new[] { c })) && is_(root.CharacterClasses, original); Withdraw(service);
        Check(one && copy.CharacterClasses.SequenceEqual(new[] { foreign }.Concat(original)), "C08A-2 a copied root that already holds the class: one entry there, none in the old root, and none after a switch-off");
        catalogRoot.Progression = root; CatalogOffer(service); copy.CharacterClasses = root.CharacterClasses; catalogRoot.Progression = copy; ((IDisposable)service).Dispose();
        Check(is_(copy.CharacterClasses, original) && is_(root.CharacterClasses, original), "C08A-2 an unload right after such a copy clears both roots");
        catalogRoot.Progression = root; service = CatalogService(n); CatalogOffer(service);
        // A registered identity taken after the offer: found within one round of the graph.
        string lion = OrderOf(graph, "Lion").AssetGuid; var held = n.ById[lion]; n.ById[lion] = New<BlueprintFeature>("SomebodyElses"); int frames = 0, from = logged.Count; SetMember(service, "nextOfferUtc", default(DateTime));
        while (root.CharacterClasses.Contains(c) && frames < 1000) { InvokeOn(service, "Offer"); frames++; }
        Check(frames <= CatalogGraph(graph).Count() && is_(root.CharacterClasses, original) && Logged(from, lion) == 1, "C08A-2 an order's identity taken by another mod after the offer: the class leaves the list within " + frames + " frames, and the log names the identity");
        n.ById[lion] = held;
        // The same blueprint without any identity, and a companion filter that cannot be read: only the offer ends, no exception leaves the service.
        CatalogOffer(service); bool listedAgain = root.CharacterClasses.Contains(c); held.AssetGuid = null; frames = 0; string thrown = null; from = logged.Count;
        try { while (root.CharacterClasses.Contains(c) && frames < 1000) { InvokeOn(service, "Offer"); frames++; } InvokeOn(service, "Offer"); } catch (Exception error) { thrown = (error.InnerException ?? error).GetType().Name; } finally { held.AssetGuid = lion; }
        Check(listedAgain && thrown == null && frames <= CatalogGraph(graph).Count() && is_(root.CharacterClasses, original) && !(bool)Get(service, "PrivatelyPublished"), "R1-0300 an order that lost its identity after the offer: the class leaves the list within " + frames + " frames and nothing is thrown: " + thrown);
        CatalogOffer(service); listedAgain = root.CharacterClasses.Contains(c); object companions = Get(service, "companions"); FieldInfo lookup = companions.GetType().GetField("LiveEmptyCompanionListsLookup", F);
        object lookedUp = lookup.GetValue(companions), desired = Get(companions, "selectionDesired"), features = Get(companions, "cavalierCompanionFeatures"); from = logged.Count; thrown = null; bool ended2 = false, quiet = false;
        try
        {
            SetMember(companions, "selectionDesired", true); SetMember(companions, "cavalierCompanionFeatures", new[] { (BlueprintFeature)Get(graph, "BondHorse") }); lookup.SetValue(companions, (Func<PrerequisiteFeaturesFromList[]>)(() => { throw new NullReferenceException("malformed"); }));
            InvokeOn(service, "Update"); ended2 = is_(root.CharacterClasses, original); CatalogOffer(service); InvokeOn(service, "Update"); quiet = is_(root.CharacterClasses, original) && Logged(from, "offer withdrawn") == 1 && Logged(from, "not offered") == 1;
        }
        catch (Exception error) { thrown = (error.InnerException ?? error).GetType().Name; }
        finally { lookup.SetValue(companions, lookedUp); SetMember(companions, "selectionDesired", desired); SetMember(companions, "cavalierCompanionFeatures", features); }
        CatalogOffer(service); bool returned = root.CharacterClasses.Contains(c);
        Check(listedAgain && thrown == null && ended2 && quiet && returned, "R1-0300 a companion filter that cannot be read: the class is withdrawn and not offered, one log line each, nothing is thrown, and it returns with a readable filter: " + thrown + " " + ended2 + " " + quiet + " " + returned);
        // The class itself without its identity: first while the list cannot be written either, then alone. The same service, before and after.
        string own = c.AssetGuid; object write = Get(service, "writeClasses"); from = logged.Count; thrown = null; bool stuck = false, once = false, left = false, waits = false; c.AssetGuid = null;
        Type sessions = K("KingmakerMountedCombat.Integration.CavalierLevelSessions"); Func<bool> admits = () => (bool)Get(sessions, "Offered"); bool open = admits();
        Action<BlueprintCharacterClass[]> unwritable = _ => { throw new InvalidOperationException("unwritable"); };
        try
        {
            SetMember(service, "writeClasses", unwritable); InvokeOn(service, "Update"); InvokeOn(service, "Update"); InvokeOn(service, "Offer");
            stuck = (bool)Get(service, "PrivatelyPublished") && open && !admits(); once = Logged(from, "Cavalier update failed") == 1 && Logged(from, "offer withdrawn") == 0;
            SetMember(service, "writeClasses", write); InvokeOn(service, "Update"); left = is_(root.CharacterClasses, original) && !(bool)Get(service, "PrivatelyPublished") && Logged(from, "offer withdrawn") == 1;
            CatalogOffer(service); InvokeOn(service, "Update"); waits = is_(root.CharacterClasses, original) && !admits();
        }
        catch (Exception error) { thrown = (error.InnerException ?? error).GetType().Name; }
        finally { c.AssetGuid = own; }
        InvokeOn(service, "Update"); CatalogOffer(service); returned = root.CharacterClasses.Contains(c) && admits() && ReferenceEquals(Get(service, "Graph"), graph);
        Check(thrown == null && stuck && once && left && waits && returned, "R2-0300 the class without its own identity: a withdrawal that fails is logged once, admits no new choice and throws nothing, the next one takes the class out of the list, and with its identity the same service offers it again: " + thrown + " " + stuck + " " + once + " " + left + " " + waits + " " + returned);
        // The cause gone while the withdrawal is still owed: it is made up for and a new offer follows, so the class is never listed without being admitted.
        c.AssetGuid = null; write = Get(service, "writeClasses"); SetMember(service, "writeClasses", unwritable); InvokeOn(service, "Update"); c.AssetGuid = own; SetMember(service, "writeClasses", write); bool closed = !admits() && root.CharacterClasses.Contains(c);
        InvokeOn(service, "Update"); CatalogOffer(service); Check(closed && admits() && is_(root.CharacterClasses.Where(x => !ReferenceEquals(x, c)).ToArray(), original) && root.CharacterClasses.Count(x => ReferenceEquals(x, c)) == 1, "R3-0300 a withdrawal still owed when its cause is gone: the class is listed once and admitted again");
        // The game's library gone for a moment: the offer reads the root through it.
        FieldInfo books = typeof(ResourcesLibrary).GetField("s_LibraryObject", F); object shelf = books.GetValue(null); thrown = null; bool reads = false;
        try { books.SetValue(null, null); try { object seen = BlueprintRoot.Instance; } catch (Exception) { reads = true; } InvokeOn(service, "Update"); InvokeOn(service, "Offer"); InvokeOn(service, "Offer"); }
        catch (Exception error) { thrown = (error.InnerException ?? error).GetType().Name; }
        finally { books.SetValue(null, shelf); }
        InvokeOn(service, "Update"); CatalogOffer(service); Check(thrown == null && root.CharacterClasses.Count(x => ReferenceEquals(x, c)) == 1 && admits(), "R3-0300 no library for a moment (the native root " + (reads ? "throws" : "is empty") + "): nothing is thrown and the class is offered afterwards: " + thrown);
        catalogOffered = service;
    }
    static object catalogOffered;

    // ---- 4. The dungeon's random class boon.
    public static string BoonName(UnityEngine.Object value) { return "ArmorClassBoon"; }
    static IEnumerable<HarmonyLib.CodeInstruction> BoonNames(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            var called = instruction.operand as MethodInfo;
            if (called != null && called.Name == "get_name") { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod("BoonName", F); }
            yield return instruction;
        }
    }
    static void CatalogBoon(Natives n, object graph)
    {
        var c = (BlueprintCharacterClass)Get(graph, "Class"); ProgressionRoot root = catalogRoot.Progression; var list = root.CharacterClasses; Harmony12.HarmonyInstance ours; object controller = CatalogController(out ours); var names2 = new HarmonyLib.Harmony("probe.boon"); var lines = new List<string>();
        var boon = New<BoonLogicPartyBuff>("Boon"); var state = Blank<PlayerDungeonState>(); Put(state, "m_Seed", 4711); Put(Game.Instance.Player, "DungeonState", state); MethodInfo native = typeof(BoonLogicPartyBuff).GetMethod("GetCharacterClass", F);
        Func<BlueprintCharacterClass[]> draw = () => Enumerable.Range(1, 60).Select(stage => (BlueprintCharacterClass)native.Invoke(boon, new object[] { stage })).ToArray();
        try
        {
            names2.Patch(native, null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("BoonNames", F)));
            root.CharacterClasses = list.Where(x => !ReferenceEquals(x, c)).ToArray(); var without = draw(); root.CharacterClasses = list; var unprotected = draw();
            CatalogPolicy(lines); var patch = CatalogRegistrations()[10]; CatalogInstall(controller, patch, patch.Token); var drawn = draw(); state.BoonClass = drawn[59]; componentNames[state.BoonClass] = "DrawnClass";
            CatalogReads(n, c, ours.Id, false, () => () => draw());
            var text = new StringWriter(); JsonSerializer.Create(GameSaveSettings()).Serialize(text, new SavedBoon { BoonClass = state.BoonClass });
            Check(lines.Count == 0 && unprotected.Contains(c) && drawn.SequenceEqual(without) && ReferenceEquals(root.CharacterClasses, list) && !text.ToString().Contains(c.AssetGuid), "C08A-3 the dungeon's random class boon draws the same class at each of 60 stages as without the Cavalier, where it would have named him at " + unprotected.Count(x => ReferenceEquals(x, c)) + "; the list itself is as before");
        }
        finally { names2.UnpatchAll("probe.boon"); ours.UnpatchAll(ours.Id); CatalogPolicy(null); root.CharacterClasses = list; }
    }
    [JsonObject(MemberSerialization.OptIn)] public sealed class SavedBoon { [JsonProperty] public BlueprintCharacterClass BoonClass; }

    // ---- 5 and 6. The action bars of a campaign that is being prepared for removal.
    [JsonObject(MemberSerialization.OptIn)] public sealed class SavedBar { [JsonProperty] public List<BlueprintAbility> Abilities; [JsonProperty] public List<BlueprintActivatableAbility> Toggles; }
    // The offline managed host has no Unity LoadingProcess singleton.
    static IEnumerable<HarmonyLib.CodeInstruction> CatalogNoLoader(IEnumerable<HarmonyLib.CodeInstruction> body)
    {
        foreach (var instruction in body)
        {
            var method = instruction.operand as MethodInfo;
            if (method != null && method.IsStatic && method.Name == "get_Instance" &&
                method.ReturnType == typeof(Kingmaker.EntitySystem.Persistence.LoadingProcess))
            {
                instruction.opcode = System.Reflection.Emit.OpCodes.Ldnull;
                instruction.operand = null;
            }
            yield return instruction;
        }
    }
    static void ReachedTeardown() { throw new InvalidOperationException("test reached ordinary teardown"); }
    static void CatalogTeardown(object root, bool pending, string moment)
    {
        bool disable = false, unload = false;
        try { disable = !(bool)InvokeOn(root, "SetEnabled", false) && pending; }
        catch (InvalidOperationException e) { disable = !pending && e.Message == "test reached ordinary teardown"; }
        try { InvokeOn(root, "Dispose"); }
        catch (InvalidOperationException e)
        {
            unload = pending ? e.Message.Contains("cleanup save still owns") : e.Message == "test reached ordinary teardown";
        }
        Check(disable && unload && (bool)Get(root, "IsEnabled"), "C08A-3 disable and unload " +
            (pending ? "refused " : "reach ordinary teardown ") + moment);
    }
    static void CatalogBars(Natives n, object graph)
    {
        Type preparation = K("KingmakerMountedCombat.Integration.MountedRemovalPreparation"); object removal = FormatterServices.GetUninitializedObject(preparation);
        FieldInfo placed = typeof(UnitUISettings).GetField("m_AlreadyAutomaniclyAdded", F), toggled = typeof(UnitUISettings).GetField("m_ActivatableAbilityAlreadyAutomaniclyAdded", F), memories = preparation.GetField("memories", F), title = preparation.GetField("Title", F); object shown = title.GetValue(null);
        memories.SetValue(removal, Activator.CreateInstance(memories.FieldType)); Put(removal, "logger", Recorder());
        var mine = CatalogGraph(graph).OfType<BlueprintAbility>().ToArray(); var toggle = CatalogGraph(graph).OfType<BlueprintActivatableAbility>().Single(t => KeyOf(t) == "Order.Paw.Ward.Toggle"); var foreign = New<BlueprintActivatableAbility>("SomebodyElsesToggle"); foreign.AssetGuid = "0000000000000000000000000000d002"; n.ById[foreign.AssetGuid] = foreign;
        var mount = New<BlueprintAbility>("MountControl"); mount.AssetGuid = (string)K("KingmakerMountedCombat.Integration.NativeMountedControlService").GetField("MountAbilityGuid", F).GetRawConstantValue(); n.ById[mount.AssetGuid] = mount;
        var unit = CatalogUnit(n.Human, "retrained"); var kept = Blank<Ability>(); Put(kept, "Blueprint", mine[0]); unit.Abilities.RawFacts.Add(kept);
        var own = new List<BlueprintAbility>(mine) { n.Vanguard, mount }; var ownToggles = new List<BlueprintActivatableAbility> { toggle, foreign }; placed.SetValue(unit.UISettings, own); toggled.SetValue(unit.UISettings, ownToggles); int count = own.Count;
        var clean = CatalogUnit(n.Human, "clean"); object cleanList = placed.GetValue(clean.UISettings);
        Func<string> write = () => { var text = new StringWriter(); JsonSerializer.Create(GameSaveSettings()).Serialize(text, new SavedBar { Abilities = (List<BlueprintAbility>)placed.GetValue(unit.UISettings), Toggles = (List<BlueprintActivatableAbility>)toggled.GetValue(unit.UISettings) }); return text.ToString(); };
        string ordinary = write(); Type states = K("KingmakerMountedCombat.Integration.RemovalPreparationState"); Action<string> become = state => SetMember(removal, "State", Enum.Parse(states, state));
        var ways = new[]
        {
            new { Name = "a checked cleanup save", End = (Action)(() => become("Ready")) }, new { Name = "a failed, refused or timed-out save", End = (Action)(() => InvokeOn(removal, "Fail", "test")) },
            new { Name = "an archive that could not be confirmed", End = (Action)(() => InvokeOn(removal, "Unconfirmed", "test")) }
        };
        foreach (var way in ways)
        {
            become("Saving"); InvokeOn(removal, "WriteWithoutLostAbilities", unit); InvokeOn(removal, "WriteWithoutLostAbilities", clean); string cleanup = write();
            bool written = !mine.Skip(1).Any(a => cleanup.Contains(a.AssetGuid)) && !cleanup.Contains(toggle.AssetGuid) && cleanup.Contains(mine[0].AssetGuid) && cleanup.Contains(n.Vanguard.AssetGuid) && cleanup.Contains(foreign.AssetGuid) && own.Count == count && ReferenceEquals(placed.GetValue(clean.UISettings), cleanList);
            way.End();
            Check(written && ReferenceEquals(placed.GetValue(unit.UISettings), own) && ReferenceEquals(toggled.GetValue(unit.UISettings), ownToggles) && write() == ordinary, "C08A-3 the cleanup save names only what each bar's character has; after " + way.Name + " every bar has its own memory back, and the next ordinary save is as before");
        }
        become("Saving"); InvokeOn(removal, "WriteWithoutLostAbilities", unit); var late = New<BlueprintAbility>("PlacedMeanwhile"); ((List<BlueprintAbility>)placed.GetValue(unit.UISettings)).Add(late); become("Ready");
        Check(ReferenceEquals(placed.GetValue(unit.UISettings), own) && own.Count == count + 1 && own.Last() == late, "C08A-3 an ability placed while the save is written is remembered too");

        // Exercise the real removal poll with the persistence service owning the
        // requested descriptor. Control the native clock, scope, worker and
        // disk response. Stop at the unrelated world teardown boundary.
        Type service = K("KingmakerMountedCombat.Integration.MountedPersistenceService");
        Type scopeType = service.GetNestedType("SaveScope", F);
        Type descriptorType = preparation.GetField("pendingSave", F).FieldType;
        object root = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.CompositionRoot"));
        Put(root, "logger", Recorder()); Put(root, "removal", removal); Put(root, "IsEnabled", true);
        Type hostType = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost");
        object host = FormatterServices.GetUninitializedObject(hostType);
        var request = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Diagnostics.RuntimeRequest"));
        Put(request, "Scenario", "cavalier-plan"); Put(host, "request", request); Put(host, "removal", removal);
        Put(root, "runtimeAutomation", host); InvokeOn(Get(host, "GuardedCleanup"), "UpdateFailed");
        var queue = new HarmonyLib.Harmony("probe.cleanup.queue");
        try
        {
            queue.Patch(preparation.GetProperty("SaveBusy", F).GetGetMethod(true), null, null,
                new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("CatalogNoLoader", F)));
            var sequence = K("KingmakerMountedCombat.Integration.MountedServiceTeardownSequence");
            foreach (var method in new[] { sequence.GetMethod("BeginDisable", F), sequence.GetMethod("Unload", F) })
                queue.Patch(method, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ReachedTeardown", F)));
            foreach (var method in new[] { service.GetMethod("Update", F), hostType.GetMethod("ObserveStartupPreHostEnd", F),
                hostType.GetMethod("Update", F), hostType.GetMethod("Abort", F), root.GetType().GetMethod("StepGuardedCleanup", F) })
                queue.Patch(method, null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("Skipped", F)));
            answer = 1;
            queue.Patch(preparation.GetMethod("VerifyWrittenSave", F), null, null,
                new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("Answered", F)));
            foreach (string mode in new[] { "timeout", "guarded", "failed worker", "replacement", "refused" })
            {
                object owner = FormatterServices.GetUninitializedObject(service), scope = FormatterServices.GetUninitializedObject(scopeType);
                object descriptor = FormatterServices.GetUninitializedObject(descriptorType);
                var worker = new System.Threading.Tasks.TaskCompletionSource<bool>();
                Put(removal, "persistence", owner); Put(removal, "pendingSave", descriptor);
                Put(removal, "saveRequestedAtUtc", DateTime.UtcNow.AddMinutes(-3));
                Put(removal, "saveCallback", false); Put(removal, "failedSavesAtRequest", 0);
                become("Saving"); InvokeOn(removal, "WriteWithoutLostAbilities", unit);
                var filtered = (List<BlueprintAbility>)placed.GetValue(unit.UISettings);
                if (mode == "refused")
                {
                    InvokeOn(removal, "Fail", "pre-start refusal");
                    Check(ReferenceEquals(placed.GetValue(unit.UISettings), own) && Get(removal, "pendingSave") == null &&
                        Get(removal, "State").ToString() == "Failed", "C08A-3 a refused save with no scope restores immediately");
                    continue;
                }
                Put(scope, "Requested", descriptor); Put(scope, "Worker", worker.Task);
                Put(owner, "activeSave", scope);
                if (mode != "timeout") Put(owner, "drainingSave", scope);
                if (mode == "failed worker") Put(owner, "FailedSaveCount", 1);
                Action update = () => preparation.GetMethod("Update", F).Invoke(removal, null);
                Put(root, "persistence", owner);
                Action poll = () => { if (mode == "guarded") InvokeOn(root, "UpdateFailedGuardedRun", 0.05f); else update(); };
                var extra = New<BlueprintAbility>("DuringDrain" + mode);
                filtered.Add(extra);
                poll();
                var reason = (string)Get(removal, "Status");
                bool held = Get(removal, "State").ToString() == "Failed" && ReferenceEquals(Get(removal, "pendingSave"), descriptor) &&
                    (bool)Get(removal, "CleanupSaveInFlight") && ReferenceEquals(placed.GetValue(unit.UISettings), filtered) && !own.Contains(extra);
                Check(held, "C08A-3 " + mode + " preserves cleanup ownership while the worker can write");
                if (!held) { placed.SetValue(unit.UISettings, own); continue; }
                if (mode == "guarded") CatalogTeardown(root, true, "during the failed save");
                Check(!(bool)InvokeOn(removal, "Begin") && (string)Get(removal, "Status") == reason, "C08A-3 no second cleanup or lost failure during " + mode);
                Put(scope, "Requested", FormatterServices.GetUninitializedObject(descriptorType));
                Check(!(bool)Get(removal, "CleanupSaveInFlight"), "C08A-3 only the matching operation is suppressed during " + mode);
                Put(scope, "Requested", descriptor);
                if (mode == "failed worker") { worker.SetException(new IOException()); GC.KeepAlive(worker.Task.Exception); }
                else { worker.SetResult(true); InvokeOn(removal, "OnSaved", descriptor); }
                poll();
                Check(!(bool)Get(removal, "saveCallback") && ReferenceEquals(placed.GetValue(unit.UISettings), filtered) && (bool)Get(removal, "CleanupSaveInFlight"),
                    "C08A-3 " + mode + " holds through scope retirement after the worker ends");
                var replacement = new List<BlueprintAbility> { extra };
                if (mode == "replacement") placed.SetValue(unit.UISettings, replacement);
                Put(owner, "drainingSave", null); Put(owner, "activeSave", null);
                if (mode == "guarded") CatalogTeardown(root, true, "after release and before the next poll");
                if (mode == "timeout")
                {
                    Put(owner, "admittedSave", FormatterServices.GetUninitializedObject(service.GetField("admittedSave", F).FieldType));
                    poll();
                    Check(ReferenceEquals(placed.GetValue(unit.UISettings), filtered), "C08A-3 an admission fence still blocks restoration");
                    Put(owner, "admittedSave", null);
                }
                poll(); poll();
                if (mode == "guarded") CatalogTeardown(root, false, "after the failed operation restores the bars");
                bool restored = mode == "replacement" ? ReferenceEquals(placed.GetValue(unit.UISettings), replacement) && !own.Contains(extra) :
                    ReferenceEquals(placed.GetValue(unit.UISettings), own) && own.Count(a => ReferenceEquals(a, extra)) == 1;
                Check(restored && ReferenceEquals(toggled.GetValue(unit.UISettings), ownToggles) &&
                    ((IList)memories.GetValue(removal)).Count == 0 && Get(removal, "pendingSave") == null &&
                    Get(removal, "State").ToString() == "Failed" && (string)Get(removal, "Status") == reason &&
                    !(bool)Get(removal, "CleanupSaveInFlight"), "C08A-3 " + mode + " drains once without changing the failure");
                placed.SetValue(unit.UISettings, own);
            }
            object requested = FormatterServices.GetUninitializedObject(descriptorType);
            object success = Get(removal, "persistence");
            Put(removal, "pendingSave", requested); Put(removal, "saveCallback", false); become("Saving");
            Put(success, "activeSave", FormatterServices.GetUninitializedObject(scopeType));
            InvokeOn(removal, "WriteWithoutLostAbilities", unit);
            InvokeOn(removal, "OnSaved", FormatterServices.GetUninitializedObject(descriptorType));
            Check(!(bool)Get(removal, "saveCallback"), "C08A-3 a late callback cannot mark a subsequent cleanup as written");
            InvokeOn(removal, "OnSaved", requested);
            InvokeOn(removal, "Update");
            Check((bool)Get(removal, "saveCallback") && !ReferenceEquals(placed.GetValue(unit.UISettings), own),
                "C08A-3 the matching callback alone does not release a live save");
            Put(success, "activeSave", null); InvokeOn(removal, "Update"); InvokeOn(removal, "Update");
            Check(ReferenceEquals(placed.GetValue(unit.UISettings), own) && (int)Get(removal, "CleanupSaveCount") == 1 &&
                Get(removal, "State").ToString() == "Ready" && !(bool)Get(removal, "CleanupPending"),
                "C08A-3 normal completion restores the same action bar once after the archive verifies");
            CatalogTeardown(root, false, "after a successful save");
        }
        finally { queue.UnpatchAll("probe.cleanup.queue"); }

        // A slot that outlived its ability, on a benched ally whose bar was never opened again.
        title.SetValue(null, (Func<BlueprintUnitFact, string>)Shown);
        try
        {
            var ally = CatalogUnit(n.Human, "benched-ally"); Func<BlueprintActivatableAbility, ActivatableAbility> fact = blueprint => { var made = Blank<ActivatableAbility>(); Put(made, "Blueprint", blueprint); Put(made, "Owner", ally); return made; };
            ally.UISettings.Slots = new MechanicActionBarSlot[140]; ally.UISettings.Slots[0] = new MechanicActionBarSlotActivableAbility { ActivatableAbility = fact(foreign) }; ally.UISettings.Slots[3] = new MechanicActionBarSlotActivableAbility { ActivatableAbility = fact(toggle) };
            Put(Game.Instance.Player, "m_AllCharacters", new List<UnitEntityData> { ally.Unit }); object companions = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { Recorder() });
            Func<List<string>> find = () => (List<string>)preparation.GetMethods(F).Single(m => m.Name == "FindPermanentReferences" && m.IsStatic).Invoke(null, new object[] { Game.Instance, companions });
            var stale = find(); ally.ActivatableAbilities.RawFacts.Add(((MechanicActionBarSlotActivableAbility)ally.UISettings.Slots[3]).ActivatableAbility); var live = find(); ally.ActivatableAbilities.RawFacts.Clear(); ally.UISettings.Slots[3] = new MechanicActionBarSlotEmpty(); var cleared = find();
            Check(stale.Count == 1 && stale[0].Contains("[benched-ally]") && stale[0].Contains("\"Danger Ward Reaction\"") && stale[0].Contains("slot 4") && live.Count == 1 && live[0].Contains("Order.Paw.Ward.Toggle") && cleared.Count == 0,
                "C08A-3 a slot that still shows a toggle that is gone is named with its character and place before anything is written: " + string.Join("", stale.ToArray()));
        }
        finally { title.SetValue(null, shown); }
    }
}
