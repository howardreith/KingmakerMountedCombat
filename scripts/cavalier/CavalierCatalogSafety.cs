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
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Root;
using Kingmaker.Dungeon;
using Kingmaker.Dungeon.Blueprints.Boons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI.UnitSettings;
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
    sealed class CatalogPatch { public string Group, Prefix, Postfix; public Type Type; public string Name; public int Token; public Type[] Parameters; }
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
            new CatalogPatch { Type = typeof(ApplyClassMechanics), Name = "Apply", Token = 0x060028A8, Parameters = state, Prefix = "CavalierClassListedPrefix", Postfix = "CavalierClassListPostfix" },
            new CatalogPatch { Type = typeof(SelectClass), Name = "Check", Token = 0x060028DB, Parameters = state, Postfix = "CavalierClassAdmission" },
            new CatalogPatch { Type = typeof(BoonLogicPartyBuff), Name = "GetCharacterClass", Token = 0x060084EE, Parameters = new[] { typeof(int) }, Prefix = "CavalierClassUnlistedPrefix", Postfix = "CavalierClassListPostfix" }
        };
    }
    static void CatalogInstall(object controller, CatalogPatch patch, int token)
    {
        InvokeOn(controller, "PatchCavalier", patch.Group, patch.Type, patch.Name, token, patch.Parameters, patch.Prefix, patch.Postfix, null);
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
        var selector = New<CharBFeatureSelector>("Selector"); var layer = New<CharBSelectorLayer>("Layer"); selector.SelectorLayerBody = layer; Put(phase, "m_Selector", selector); return layer;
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
            CatalogPolicy(null); foreach (int i in new[] { 6, 7 }) CatalogInstall(controller, CatalogRegistrations()[i], CatalogRegistrations()[i].Token);
            var reference = open(); reference.SelectClass(c); finish(reference); typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(reference, new object[] { reference.Unit }); string whole = CatalogState(reference.Unit); int points = HitPoints(reference.Unit);
            var taken = open(); bool accepted = taken.SelectClass(c); var left = open(); left.SelectClass(c); finish(left); Withdraw(service);
            var late = open(); bool refused = !late.SelectClass(c) && late.State.SelectedClass == null, fighter = late.SelectClass(n.Fighter) && !late.SelectClass(c) && late.State.SelectedClass == null && late.SelectClass(n.Fighter) && late.State.SelectedClass == n.Fighter;
            // The other mod puts its old array back while Mounted Combat is off and nobody takes the class out of it.
            root.CharacterClasses = list; var stale = open(); refused &= !stale.SelectClass(c); root.CharacterClasses = without;
            Check(accepted && refused && fighter, "C08A-2 once the offer has ended a new Cavalier level is refused on every screen, also from an old row or an old list, and the fighter is not");
            bool done = finish(taken); typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(taken, new object[] { taken.Unit });
            bool away = left.SelectClass(n.Fighter) && !left.SelectClass(c); CatalogOffer(service); bool again = left.SelectClass(c) && finish(left);
            Check(done && CatalogState(taken.Unit) == whole && HitPoints(taken.Unit) == points && away && again, "C08A-2 a Cavalier level accepted before can be finished and completed whole; left for another class it is not taken again until the class is offered");
        }
        finally { ours.UnpatchAll(ours.Id); Put(Game.Instance, "UI", held); if (!(bool)Get(service, "PrivatelyPublished")) { root.CharacterClasses = without; CatalogOffer(service); } }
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
        object composed = FormatterServices.GetUninitializedObject(type); object companions = CatalogCompanions(n, original); Put(composed, "logger", Recorder()); Put(composed, "cavalierClass", service); Put(composed, "horseCompanion", companions);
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
        n.ById[lion] = held; catalogOffered = service;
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
            CatalogPolicy(lines); var patch = CatalogRegistrations()[8]; CatalogInstall(controller, patch, patch.Token); var drawn = draw(); state.BoonClass = drawn[59]; componentNames[state.BoonClass] = "DrawnClass";
            var text = new StringWriter(); JsonSerializer.Create(GameSaveSettings()).Serialize(text, new SavedBoon { BoonClass = state.BoonClass });
            Check(lines.Count == 0 && unprotected.Contains(c) && drawn.SequenceEqual(without) && ReferenceEquals(root.CharacterClasses, list) && !text.ToString().Contains(c.AssetGuid), "C08A-3 the dungeon's random class boon draws the same class at each of 60 stages as without the Cavalier, where it would have named him at " + unprotected.Count(x => ReferenceEquals(x, c)) + "; the list itself is as before");
        }
        finally { names2.UnpatchAll("probe.boon"); ours.UnpatchAll(ours.Id); CatalogPolicy(null); root.CharacterClasses = list; }
    }
    [JsonObject(MemberSerialization.OptIn)] public sealed class SavedBoon { [JsonProperty] public BlueprintCharacterClass BoonClass; }

    // ---- 5 and 6. The action bars of a campaign that is being prepared for removal.
    [JsonObject(MemberSerialization.OptIn)] public sealed class SavedBar { [JsonProperty] public List<BlueprintAbility> Abilities; [JsonProperty] public List<BlueprintActivatableAbility> Toggles; }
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
