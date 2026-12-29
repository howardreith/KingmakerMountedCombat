using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items.Slots;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // What the public runs do and read on native level-up and character objects, apart from the host, so the offline gate plays the same code.
    internal static class CavalierPublicSteps
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static JArray Names(IEnumerable<string> names) => new JArray(names.OrderBy(name => name, StringComparer.Ordinal).ToArray());

        private static JArray Orders(UnitDescriptor unit, CavalierClassGraph graph) =>
            Names(graph.Orders.Where(pair => unit.Progression.Features.HasFact(pair.Value)).Select(pair => pair.Key.ToString()));

        private static JArray Bonds(UnitDescriptor unit, CavalierClassGraph graph) => Names(new Dictionary<string, BlueprintFeature> {
            { "Horse", graph.BondHorse }, { "RidingDog", graph.BondRidingDog }, { "Continue", graph.BondContinue }, { "ContinueDog", graph.BondContinueDog } }
            .Concat(graph.BondStock.Select(grant => new KeyValuePair<string, BlueprintFeature>(grant.Mount.Key, grant.Feature)))
            .Where(bond => !ReferenceEquals(bond.Value, null) && unit.Progression.Features.HasFact(bond.Value)).Select(bond => bond.Key));

        private static JArray OfMod(UnitDescriptor unit) => Names(unit.Progression.Features.Enumerable.Where(fact => MountedRemovalPreparation.IsRegistered(fact.Blueprint))
            .Select(fact => fact.Blueprint.name + ":" + fact.GetRank()));

        private static JArray Features(UnitDescriptor unit) => Names(unit.Progression.Features.Enumerable.Select(fact => (fact.Blueprint?.name ?? "<null>") + ":" + fact.GetRank()));

        private static readonly FieldInfo Chosen = typeof(UnitProgressionData).GetField("m_Selections", Members);

        // The game keeps what was chosen where apart from the feature itself, and Tactician shares only a feat that has such an entry. Every
        // entry of the mod's own choices, with the ranks at which the feature is held.
        internal static JArray Selections(UnitDescriptor unit)
        {
            var rows = new List<JObject>();
            foreach (var pair in (Dictionary<BlueprintFeatureSelection, FeatureSelectionData>)Chosen.GetValue(unit.Progression))
                if (MountedRemovalPreparation.IsRegistered(pair.Key))
                    foreach (var level in pair.Value.SelectionsByLevel)
                        foreach (var feature in level.Value)
                            rows.Add(new JObject { ["selection"] = pair.Key.AssetGuid, ["level"] = level.Key, ["feature"] = feature?.AssetGuid, ["name"] = feature?.name,
                                ["held"] = new JArray(unit.Progression.Features.Enumerable.Where(fact => ReferenceEquals(fact.Blueprint, feature)).Select(fact => fact.GetRank()).ToArray()) });
            return new JArray(rows.OrderBy(row => (string)row["selection"] + "|" + row["level"] + "|" + (string)row["feature"], StringComparer.Ordinal).ToArray());
        }

        // What a choice offers this character now: the options he may take.
        internal static JArray Offered(LevelUpController controller, FeatureSelectionState state) => new JArray(state.Selection.Items.Where(item => state.Selection.CanSelect(controller.Preview, controller.State, state, item))
            .Select(item => (object)new JObject { ["feature"] = item.Feature.AssetGuid, ["name"] = item.Feature.name }).ToArray());

        private static IEnumerable<ModifiableValueSkill> SkillValues(UnitDescriptor unit) => StatTypeHelper.Skills.Select(stat => unit.Stats.GetStat(stat)).OfType<ModifiableValueSkill>();

        // The class skills he has, and how many grants each skill has: an order's skill is one grant more, whatever else gives it.
        private static JArray Skills(UnitDescriptor unit) => Names(SkillValues(unit).Where(skill => skill.ClassSkill).Select(skill => skill.Type.ToString()));

        private static JObject SkillGrants(UnitDescriptor unit)
        {
            var grants = new JObject();
            foreach (var skill in SkillValues(unit)) grants[skill.Type.ToString()] = skill.ClassSkill.Count;
            return grants;
        }

        private static JArray Classes(UnitDescriptor unit) => new JArray(unit.Progression.Classes.Select(data => data.CharacterClass.name + ":" + data.Level +
            string.Concat(data.Archetypes.Select(archetype => "/" + archetype.name).ToArray())).ToArray());

        // Which orders this character may take, as the selection itself answers, and why one is refused, in the words the player reads.
        internal static JArray Ladder(LevelUpController controller, FeatureSelectionState state, CavalierClassGraph graph) => new JArray(state.Selection.Items.Select(item => (object)new JObject {
            ["order"] = graph.Orders.Where(pair => ReferenceEquals(pair.Value, item.Feature)).Select(pair => pair.Key.ToString()).SingleOrDefault(),
            ["can"] = state.Selection.CanSelect(controller.Preview, controller.State, state, item),
            ["reason"] = string.Join("; ", item.Feature.ComponentsArray.OfType<Prerequisite>().Where(rule => !rule.Check(state, controller.Preview, controller.State)).Select(rule => rule.GetUIText()).ToArray())
        }).ToArray());

        // The player changes the order of a complete level: the old choice is taken back, the new one and its mount are made.
        internal static JObject TakeOrder(LevelUpController controller, CavalierClassGraph graph, CavalierOrder order, BlueprintFeature mount, Action<JArray> offered = null)
        {
            Choose(controller, graph.OrderSelection, graph.Orders[order]);
            // What this order's mount choice offers him while nothing is chosen in it.
            offered?.Invoke(Offered(controller, Open(controller, order == CavalierOrder.Paw ? graph.BondPawSelection : graph.BondSelection)));
            Choose(controller, order == CavalierOrder.Paw ? graph.BondPawSelection : graph.BondSelection, mount);
            return Preview(controller, graph);
        }

        // A taken back choice rebuilds the preview, so the open choice is looked up again each time.
        private static void Choose(LevelUpController controller, BlueprintFeature selection, BlueprintFeature feature)
        {
            if (Open(controller, selection).Selected) controller.UnselectFeature(Open(controller, selection));
            var item = Open(controller, selection).Selection.Items.Single(candidate => ReferenceEquals(candidate.Feature, feature));
            if (!controller.SelectFeature(Open(controller, selection), item)) throw new InvalidOperationException("The level refused " + feature.name + ".");
        }

        private static FeatureSelectionState Open(LevelUpController controller, BlueprintFeature selection)
        {
            var open = controller.State.Selections.Where(state => ReferenceEquals(state.Selection, selection)).ToArray();
            if (open.Length != 1) throw new InvalidOperationException("The level has " + open.Length + " choices " + selection.name + ", not one.");
            return open[0];
        }

        internal static JObject Preview(LevelUpController controller, CavalierClassGraph graph) => new JObject {
            ["features"] = Features(controller.Preview), ["skills"] = Skills(controller.Preview), ["skillGrants"] = SkillGrants(controller.Preview),
            ["classes"] = Classes(controller.Preview), ["orders"] = Orders(controller.Preview, graph), ["bonds"] = Bonds(controller.Preview, graph), ["selections"] = Selections(controller.Preview),
            ["ofMod"] = OfMod(controller.Preview), ["complete"] = controller.State.IsComplete() };

        // Everything of the mod on every unit of the loaded world, by identity: what a unit is, has, can do, carries or was given, its uses, the
        // game's entries of its choices, and the slots of its action bar. A unit without anything of the mod is named among the units only.
        internal static JObject World(IEnumerable<UnitEntityData> units)
        {
            var ids = new JArray();
            var held = new JArray();
            foreach (var unit in units.OrderBy(unit => unit.UniqueId, StringComparer.Ordinal))
            {
                ids.Add(unit.UniqueId);
                var has = new List<string>();
                try { Held(unit, has); }
                catch (Exception exception) { has.Add("unread:" + exception.GetType().Name); }
                if (has.Count != 0) held.Add(new JObject { ["id"] = unit.UniqueId, ["has"] = Names(has) });
            }
            return new JObject { ["units"] = ids, ["held"] = held };
        }

        private static void Held(UnitEntityData unit, List<string> has)
        {
            var of = unit.Descriptor;
            if (MountedRemovalPreparation.IsRegistered(unit.Blueprint)) has.Add("unit:" + unit.Blueprint.AssetGuid);
            // A bystander of the map may lack a part a character has.
            var progression = of.Progression;
            foreach (var data in progression?.Classes ?? new List<ClassData>())
                if (MountedRemovalPreparation.IsRegistered(data.CharacterClass)) has.Add("class:" + data.CharacterClass.AssetGuid + ":" + data.Level + string.Concat(data.Archetypes.Select(archetype => "/" + archetype.AssetGuid).ToArray()));
            foreach (var fact in progression?.Features?.Enumerable ?? new Feature[0])
            {
                if (MountedRemovalPreparation.IsRegistered(fact.Blueprint)) has.Add("fact:" + fact.Blueprint.AssetGuid + ":" + fact.GetRank());
                if (MountedRemovalPreparation.IsRegistered(fact.Source)) has.Add("granted:" + fact.Source.AssetGuid);
            }
            var abilities = (of.Abilities?.Enumerable ?? new Ability[0]).ToArray();
            var toggles = (of.ActivatableAbilities?.Enumerable ?? new ActivatableAbility[0]).ToArray();
            var buffs = (of.Buffs?.Enumerable ?? new Buff[0]).ToArray();
            foreach (var fact in abilities.Where(fact => MountedRemovalPreparation.IsRegistered(fact.Blueprint)))
                has.Add((MountedRemovalPreparation.IsCharacterContent(fact.Blueprint) ? "ability:" : "control:") + fact.Blueprint.AssetGuid);
            foreach (var fact in toggles.Where(fact => MountedRemovalPreparation.IsRegistered(fact.Blueprint))) has.Add("toggle:" + fact.Blueprint.AssetGuid);
            foreach (var fact in buffs.Where(fact => MountedRemovalPreparation.IsRegistered(fact.Blueprint))) has.Add("buff:" + fact.Blueprint.AssetGuid);
            foreach (var fact in abilities.Cast<Fact>().Concat(toggles).Concat(buffs).Where(fact => !MountedRemovalPreparation.IsRegistered(fact.Blueprint)))
                for (var context = fact.MaybeContext; context != null; context = context.ParentContext)
                    if (MountedRemovalPreparation.IsRegistered(context.AssociatedBlueprint)) { has.Add("caused:" + context.AssociatedBlueprint.AssetGuid); break; }
            if (of.Resources != null) foreach (var pool in Pools(of).Where(MountedRemovalPreparation.IsRegistered)) has.Add("pool:" + pool.AssetGuid + ":" + of.Resources.GetResourceAmount(pool) + "/" + pool.GetMaxAmount(of));
            if (progression != null) foreach (var row in Selections(of)) has.Add("choice:" + (string)row["selection"] + ":" + row["level"] + ":" + (string)row["feature"]);
            foreach (var slot in Slots(of)) has.Add("bar:" + slot.Key + ":" + slot.Value.AssetGuid);
        }

        // What a save has to bring back: choices, pools, abilities, toggles and the action bar, with the claims on the pet.
        internal static JObject Identity(UnitDescriptor unit, CavalierClassGraph graph) => new JObject {
            ["id"] = unit.Unit.UniqueId, ["level"] = unit.Progression.CharacterLevel, ["experience"] = unit.Progression.Experience, ["race"] = unit.Progression.Race?.RaceId.ToString(),
            ["classes"] = Classes(unit), ["classIds"] = new JArray(unit.Progression.Classes.Select(data => data.CharacterClass.AssetGuid + ":" + data.Level + string.Concat(data.Archetypes.Select(archetype => "/" + archetype.AssetGuid).ToArray())).ToArray()), ["orders"] = Orders(unit, graph), ["bonds"] = Bonds(unit, graph), ["ofMod"] = OfMod(unit),
            ["features"] = Features(unit), ["featureIds"] = Names(unit.Progression.Features.Enumerable.Select(fact => fact.Blueprint?.AssetGuid + ":" + fact.GetRank())), ["skills"] = Skills(unit), ["skillGrants"] = SkillGrants(unit), ["selections"] = Selections(unit),
            ["pools"] = Names(Pools(unit).Where(MountedRemovalPreparation.IsRegistered)
                .Select(pool => pool.name + ":" + unit.Resources.GetResourceAmount(pool) + "/" + pool.GetMaxAmount(unit))),
            ["abilities"] = Names(unit.Abilities.Enumerable.Where(fact => MountedRemovalPreparation.IsCharacterContent(fact.Blueprint)).Select(fact => fact.Blueprint.name)),
            ["toggles"] = Names(unit.ActivatableAbilities.Enumerable.Where(fact => MountedRemovalPreparation.IsCharacterContent(fact.Blueprint)).Select(fact => fact.Blueprint.name + ":" + fact.IsOn)),
            ["benefits"] = CavalierBenefitObservation.Observe(unit), ["bar"] = Bar(unit) };

        private static List<BlueprintAbilityResource> Pools(UnitDescriptor unit)
        {
            var pools = new List<BlueprintAbilityResource>();
            foreach (var pool in unit.Resources) if (pool is BlueprintAbilityResource resource) pools.Add(resource);
            return pools;
        }

        // The mod's abilities on the action bar, as "slot:name", slots counted from one as the removal check counts them.
        internal static JArray Bar(UnitDescriptor unit) => new JArray(Slots(unit).Select(row => row.Key + ":" + row.Value.name).ToArray());

        private static IEnumerable<KeyValuePair<int, BlueprintUnitFact>> Slots(UnitDescriptor unit) => (unit.UISettings?.Slots ?? new MechanicActionBarSlot[0])
            .Select((slot, index) => new KeyValuePair<int, BlueprintUnitFact>(index + 1, (slot as MechanicActionBarSlotAbility)?.Ability?.Blueprint ??
                (BlueprintUnitFact)(slot as MechanicActionBarSlotActivableAbility)?.ActivatableAbility?.Blueprint))
            .Where(row => MountedRemovalPreparation.IsCharacterContent(row.Value));

        // What a player sees of a character, before and after he is retrained: what the game does not give back is told to the player, it fails
        // no run.
        internal static JObject Belongings(UnitDescriptor unit) => new JObject {
            ["level"] = unit.Progression.CharacterLevel, ["classes"] = Classes(unit), ["features"] = Features(unit), ["autoUse"] = unit.Unit.AutoUseAbility?.Blueprint.name,
            ["bar"] = new JArray((unit.UISettings?.Slots ?? new MechanicActionBarSlot[0]).Select((slot, index) => new KeyValuePair<int, MechanicActionBarSlot>(index + 1, slot))
                .Where(row => row.Value != null && !(row.Value is MechanicActionBarSlotEmpty)).Select(row => row.Key + ":" + row.Value.GetTitle()).ToArray()),
            ["equipment"] = new JArray((unit.Body?.EquipmentSlots ?? new ItemSlot[0]).Where(slot => slot != null && slot.HasItem).Select(slot => slot.GetType().Name + ":" + slot.Item.Blueprint.name).ToArray()),
            ["buffs"] = Names(unit.Buffs.Enumerable.Select(buff => buff.Blueprint.name)) };

        // What the action bar remembers to have placed by itself.
        internal static JArray Memory(UnitDescriptor unit) => new JArray(MountedRemovalPreparation.AutoPlaced.Select(field => (object)new JArray(
            ((System.Collections.IEnumerable)field.GetValue(unit.UISettings) ?? new object[0]).OfType<BlueprintScriptableObject>().Select(ability => ability.AssetGuid).ToArray())).ToArray());

        private static CharBFeatureSelector Selector(CharBPhase phase) =>
            phase?.GetType().GetField("m_Selector", Members)?.GetValue(phase) as CharBFeatureSelector;

        // Only visible rows of the level-up class selector are candidates for a
        // click. The other layers are recorded to diagnose a missing class tab.
        internal static CharBuildSelectorItem[] Rows(CharacterBuildController window) => Visible(window?.Class);

        // The same rows on the class page of character creation.
        internal static CharBuildSelectorItem[] CreationRows(CharacterBuildController window) => Visible(window?.ClassInChargen);

        private static CharBuildSelectorItem[] Visible(CharBPhase page) =>
            (Selector(page)?.SelectorLayerBody?.SelectorItems ?? new List<CharBuildSelectorItem>())
                .Where(row => row != null && row.gameObject.activeInHierarchy && !ReferenceEquals(row.CharacterClass, null)).ToArray();

        private static JArray Candidates(CharBSelectorLayer layer) =>
            Ids((layer?.SelectorItems ?? new List<CharBuildSelectorItem>()).Where(row => row != null && !ReferenceEquals(row.CharacterClass, null)).Select(row => row.CharacterClass));

        private static bool Active(object control) => control is UnityEngine.Component component && component != null &&
            component.gameObject.activeInHierarchy && new[] { "IsActive", "IsInteractable" }
                .All(name => (bool)control.GetType().GetMethod(name, Type.EmptyTypes).Invoke(control, null));

        // CharBMenu.Init binds each native button to its phase index. Never
        // invoke SetPhase, change a lock flag or fill the selector ourselves.
        private static object ClassTab(CharacterBuildController window)
        {
            if (window.Class == null || !window.Class.IsUnlocked || !window.Class.IsAvailible ||
                window.Class.Phase != CharBPhase.Type.Class || window.CharacterBuildPhaseStates?.Contains(window.Class) != true) return null;
            var menu = (CharBMenu)typeof(CharacterBuildController).GetField("m_Menu", Members).GetValue(window);
            var tab = menu?.Buttons?.SingleOrDefault(row => row != null && row.Index == (int)CharBPhase.Type.Class && row.gameObject.activeInHierarchy);
            if (tab == null) return null;
            var canvas = typeof(UIBookmarkMenu).GetField("m_MenuContainerCanvas", Members).GetValue(menu);
            if (canvas == null || !((float)canvas.GetType().GetProperty("alpha").GetValue(canvas, null) > 0f)) return null;
            var button = typeof(CharBMenuButton).GetField("Button", Members).GetValue(tab);
            return Active(button) ? button : null;
        }

        // The window is inside its own setup. One that faulted there stays blank until the game is restarted.
        internal static bool Settling(CharacterBuildController window) => (bool)typeof(CharacterBuildController).GetField("m_InSetupProcess", Members).GetValue(window);

        internal static JObject WindowState(CharacterBuildController window)
        {
            var level = Selector(window.Class);
            var creation = Selector(window.ClassInChargen);
            return new JObject {
                ["frame"] = UnityEngine.Time.frameCount,
                ["controller"] = window.GetType().FullName, ["level"] = window.LevelUpController?.GetType().FullName,
                ["mode"] = window.LevelUpController?.State.Mode.ToString(), ["phase"] = window.CurrentPhase?.ToString(),
                ["next"] = window.NextPhase.ToString(), ["warmup"] = window.WarmUp, ["hidden"] = window.HideInterface,
                ["inSetup"] = Settling(window),
                ["unlocked"] = window.Class != null && window.Class.IsUnlocked, ["tab"] = ClassTab(window) != null,
                ["candidates"] = new JObject {
                    ["level"] = Candidates(level?.SelectorLayerBody), ["levelSecond"] = Candidates(level?.SelectorLayerBodySecond),
                    ["creation"] = Candidates(creation?.SelectorLayerBody), ["creationSecond"] = Candidates(creation?.SelectorLayerBodySecond)
                }
            };
        }

        // Use the installed Unity controls' left-click handler. Both the tab
        // and the toggle apply their own interactability checks again.
        internal static void PointerClick(object control)
        {
            if (!Active(control)) throw new InvalidOperationException("The native control is no longer clickable.");
            var handler = control.GetType().GetMethod("OnPointerClick", Members);
            var data = handler.GetParameters().Single().ParameterType;
            if (data.FullName != "UnityEngine.EventSystems.PointerEventData") throw new InvalidOperationException("Unknown click handler.");
            var events = data.Assembly.GetType("UnityEngine.EventSystems.EventSystem", true);
            var system = events.GetProperty("current").GetValue(null, null);
            if (system == null) throw new InvalidOperationException("No native event system.");
            var click = Activator.CreateInstance(data, system);
            var button = data.GetProperty("button");
            button.SetValue(click, Enum.Parse(button.PropertyType, "Left"), null);
            handler.Invoke(control, new[] { click });
        }

        private static object Toggle(CharBuildSelectorItem row) => typeof(CharBuildSelectorItem).GetField("Toggle").GetValue(row);
        internal static bool Clickable(CharBuildSelectorItem row) => Active(Toggle(row));
        internal static void Click(CharBuildSelectorItem row) => PointerClick(Toggle(row));

        // The list the game had, and the class in its place among the base classes (or last of them, when the game has no text for its name).
        internal static bool InPlace(BlueprintCharacterClass[] offered, BlueprintCharacterClass[] before, BlueprintCharacterClass own)
        {
            var at = Array.IndexOf(offered, own);
            if (at < 0 || !offered.Where(item => !ReferenceEquals(item, own)).SequenceEqual(before)) return false;
            Func<BlueprintCharacterClass, bool> follows = item => !string.IsNullOrEmpty(own.Name) && string.Compare(item.Name, own.Name, StringComparison.CurrentCulture) > 0;
            var next = offered.Skip(at + 1).FirstOrDefault();
            return offered.Take(at).All(item => item.PrestigeClass || !follows(item)) &&
                (next != null && !next.PrestigeClass && follows(next) || offered.Skip(at + 1).All(item => item.PrestigeClass));
        }

        // Each class as the game lists it, for a reader that checks the order itself.
        internal static JArray Listed(IEnumerable<BlueprintCharacterClass> classes) => new JArray(classes.Select(item =>
            new JObject { ["id"] = item.AssetGuid, ["name"] = item.Name, ["prestige"] = item.PrestigeClass }).ToArray());

        // The lists of another mod that offer the fighter or the Cavalier as a favored class now, each as the player reads it; nothing without
        // such a mod. A list that has only the fighter is there for the reader to refuse.
        internal static JToken Favored(CavalierClassGraph graph) => ReferenceEquals(graph.FavoredClass, null) ? JValue.CreateNull() : (JToken)new JArray(ListsWith(graph.FavoredClass, graph.FavoredClassDonor).Select(list =>
            (object)new JObject { ["id"] = list.AssetGuid, ["name"] = list.name, ["listed"] = new JArray(list.AllFeatures.Select(item => new JObject { ["id"] = item.AssetGuid, ["name"] = item.Name, ["prestige"] = false }).ToArray()) }).ToArray());

        internal static BlueprintFeatureSelection[] FavoredLists(CavalierClassGraph graph) => ListsWith(graph.FavoredClass);

        private static BlueprintFeatureSelection[] ListsWith(params BlueprintProgression[] entries) => entries.All(entry => ReferenceEquals(entry, null)) ? new BlueprintFeatureSelection[0] :
            ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintFeatureSelection>().Where(list => list.AllFeatures != null && entries.Any(entry => !ReferenceEquals(entry, null) && list.AllFeatures.Contains(entry))).ToArray();

        // The player makes the Cavalier his favored class in a complete level, takes the first general reward, and goes back to the class he had.
        internal static JToken TakeFavored(LevelUpController controller, CavalierClassGraph graph)
        {
            // An entry that is registered but not listed is for the reader of the lists to refuse, not a fault of this level.
            if (FavoredLists(graph).Length == 0) return JValue.CreateNull();
            // The first is everybody's own; a race or a trait can add another.
            var list = (BlueprintFeatureSelection)controller.State.Selections.First(state => state.Selection is BlueprintFeatureSelection from && from.AllFeatures.Contains(graph.FavoredClass)).Selection;
            var former = Open(controller, list).SelectedItem.Feature;
            var bonus = (BlueprintFeatureSelection)graph.FavoredClass.LevelEntries[0].Features[0];
            var row = new JObject { ["former"] = former.name, ["before"] = Preview(controller, graph) };
            Choose(controller, list, graph.FavoredClass);
            row["offered"] = Offered(controller, Open(controller, bonus));
            row["hitPoints"] = controller.Preview.Stats.HitPoints.ModifiedValue;
            Choose(controller, bonus, bonus.AllFeatures[0]);
            row["reward"] = bonus.AllFeatures[0].AssetGuid;
            row["rank"] = controller.Preview.Progression.Features.GetRank(bonus.AllFeatures[0]);
            row["hitPointsAfter"] = controller.Preview.Stats.HitPoints.ModifiedValue;
            row["during"] = Preview(controller, graph);
            Choose(controller, list, former);
            row["after"] = Preview(controller, graph);
            return row;
        }

        internal static JArray Ids(IEnumerable<BlueprintCharacterClass> classes) => new JArray(classes.Select(item => ReferenceEquals(item, null) ? null : item.AssetGuid).ToArray());
    }
}
