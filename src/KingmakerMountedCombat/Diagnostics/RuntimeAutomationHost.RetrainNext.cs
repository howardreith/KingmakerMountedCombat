using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UI;
using Kingmaker.UI.Common;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // A retraining whose second level is the first level of Cavalier with the companion the first level just brought (KI10A1), and the whole
    // action bar of everybody concerned around it (KI10A3). The plan bearboar-smilodon-saveretrain and the run that loads its save.
    internal sealed partial class RuntimeAutomationHost
    {
        internal static bool RetrainNextSave(string run) => run != null && run.Contains("-saveretrain-");

        private static void PlanNextChoices(Sprint8Build build, CavalierClassGraph graph, JObject next, List<JObject> previews)
        {
            var order = (CavalierOrder)Enum.Parse(typeof(CavalierOrder), (string)next["order"]);
            build.ClassFor = _ => graph.Class;
            build.Choices.Clear();
            build.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[order].AssetGuid;
            build.Choices[(order == CavalierOrder.Paw ? graph.BondPawSelection : graph.BondSelection).AssetGuid] = graph.BondContinue.AssetGuid;
            build.Filled = (controller, record) => previews.Add(PlanNextPreview(controller, graph));
        }

        // What the filled window shows: the copy of the character with every choice made, beside the character himself.
        private static JObject PlanNextPreview(LevelUpController controller, CavalierClassGraph graph) => new JObject {
            ["complete"] = controller.State.IsComplete(), ["class"] = controller.State.SelectedClass?.name, ["copy"] = PlanNextOwner(controller.Preview, graph), ["unit"] = PlanNextOwner(controller.Unit, graph) };

        private static JObject PlanNextOwner(UnitDescriptor unit, CavalierClassGraph graph) => new JObject {
            ["id"] = unit.Unit.UniqueId, ["level"] = unit.Progression.CharacterLevel, ["cavalier"] = unit.Progression.GetClassLevel(graph.Class), ["continues"] = unit.Progression.Features.GetRank(graph.BondContinue),
            ["orders"] = new JArray(graph.Orders.Where(order => unit.Progression.Features.HasFact(order.Value)).Select(order => (object)order.Key.ToString()).ToArray()),
            ["linked"] = unit.PetUniqueId, ["sources"] = unit.Progression.Features.Enumerable.Sum(value => value.SelectComponents<AddPet>().Count()),
            ["spawned"] = new JArray(unit.Progression.Features.Enumerable.SelectMany(value => value.SelectComponents<AddPet>()).Select(source => (object)CavalierExistingPetPrerequisite.SpawnedPetId(source)).ToArray()) };

        // Every living animal that names this character as its master.
        private static JArray PlanNextAnimals(UnitEntityData owner) => new JArray(Game.Instance.State.Units.All.Where(unit => unit != null && !unit.Destroyed && !unit.ShouldBeDestroyed && unit.Descriptor?.Master.UniqueId == owner.UniqueId)
            .Select(unit => (object)unit.UniqueId).ToArray());

        private static readonly System.Reflection.MethodInfo PlanCloseAnswer = typeof(CharacterBuildController).GetMethod("OnHideDialogAnswer",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(DialogMessageBoxBase.BoxButton) }, null);

        // The window the game opened by itself is filled, closed by the player's own answer to "close without finishing?", and opened again as the level-up
        // button opens it. take binds the new builder in the call that opened it.
        private IEnumerator PlanCloseAndReopen(CharacterBuildController ui, Sprint8Build build, UnitEntityData actor, CavalierClassGraph graph, JObject next, int place, JObject into, Action require, Action take)
        {
            into["tried"] = build.FillBuilderLevel(require);
            require();
            if (PlanCloseAnswer == null) throw new InvalidOperationException("The game's answer to closing the level window differs");
            HoldBuilder(null, null, null);
            PlanCloseAnswer.Invoke(ui, new object[] { DialogMessageBoxBase.BoxButton.Yes });
            if (ui.LevelUpController != null || ui.IsShow) throw new InvalidOperationException("The level window did not close");
            // The new animal comes while the window is closed: the deferred part of the retraining ends here.
            var since = elapsedSeconds;
            while (actor.Descriptor.Pet == null || !actor.Descriptor.Pet.IsInState)
            {
                if (elapsedSeconds - since > 20) throw new InvalidOperationException("The new companion did not come while the window was closed");
                yield return null;
            }
            for (var frame = 0; frame < 30; frame++) yield return null;
            PlanLive();
            into["closed"] = new JObject { ["unit"] = PlanNextOwner(actor.Descriptor, graph), ["animals"] = PlanNextAnimals(actor), ["due"] = LevelUpController.CanLevelUp(actor.Descriptor) };
            if ((bool?)next["fill"] == true) into["filled"] = PlanFillPlace(actor, place);
            if (ui.LevelUpController != null || CavalierDialogShown() || Game.Instance.Player.IsInCombat) throw new InvalidOperationException("The level window cannot be opened again");
            EventBus.RaiseEvent<ILevelUpInitiateUIHandler>(handler => handler.HandleLevelUpStart(actor.Descriptor));
            take();
        }

        // Another ability of his own, put by the player where Mount stood before the retraining. The place has to be free: nothing is covered.
        private static JObject PlanFillPlace(UnitEntityData unit, int place)
        {
            if (place < 0 || !(unit.UISettings.GetSlot(place, unit) is MechanicActionBarSlotEmpty)) throw new InvalidOperationException("The old place of the Mount button is not free");
            var ability = unit.Descriptor.Abilities.Enumerable.FirstOrDefault(fact => fact.Active && !fact.Hidden && !BearBoarControl(fact.Blueprint.AssetGuid));
            var toggle = ability == null ? unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(fact => fact.Active) : null;
            if (ability == null && toggle == null) throw new InvalidOperationException("The character has no other ability for the bar");
            unit.UISettings.SetSlot(ability != null ? (MechanicActionBarSlot)new MechanicActionBarSlotAbility { Unit = unit, Ability = ability.Data } : new MechanicActionBarSlotActivableAbility { Unit = unit, ActivatableAbility = toggle }, place);
            return new JObject { ["index"] = place, ["id"] = ability != null ? ability.Blueprint.AssetGuid : toggle.Blueprint.AssetGuid };
        }

        // The whole bar of every party character: what stands at which place, whose it is, and for an ability whether the slot casts the very one he has now. A control
        // that is there twice, belongs to somebody else or to an ability he no longer has is a row of its own, never the first one found.
        private static JObject PlanBars() => new JObject(Game.Instance.Player.PartyCharacters.Select(reference => reference.Value).Where(unit => unit?.UISettings != null).Select(unit => new JProperty(unit.UniqueId, PlanBar(unit))).ToArray());

        private static JArray PlanBar(UnitEntityData unit)
        {
            var rows = new JArray(); var slots = unit.UISettings.Slots ?? new MechanicActionBarSlot[0];
            for (var index = 0; index < slots.Length; index++)
            {
                var slot = slots[index];
                if (slot == null || slot is MechanicActionBarSlotEmpty) continue;
                var row = new JObject { ["index"] = index, ["kind"] = slot.GetType().Name, ["unit"] = slot.Unit?.UniqueId };
                var ability = (slot as MechanicActionBarSlotAbility)?.Ability; var toggle = (slot as MechanicActionBarSlotActivableAbility)?.ActivatableAbility;
                if (ability != null)
                {
                    var fact = unit.Descriptor.Abilities.GetAbility(ability.Blueprint);
                    row["id"] = ability.Blueprint.AssetGuid; row["caster"] = ability.Caster?.Unit?.UniqueId; row["live"] = fact != null && fact.Active && ReferenceEquals(fact.Data, ability);
                }
                else if (toggle != null) { row["id"] = toggle.Blueprint.AssetGuid; row["caster"] = toggle.Owner?.Unit?.UniqueId; row["live"] = unit.Descriptor.ActivatableAbilities.Enumerable.Any(fact => ReferenceEquals(fact, toggle)); }
                else row["id"] = slot.GetTitle();
                rows.Add(row);
            }
            return rows;
        }

        private static bool BearBoarControl(string id) => id == NativeMountedControlService.MountStateAbilityGuid || id == NativeMountedControlService.MountAbilityGuid || id == NativeMountedControlService.DismountAbilityGuid;

        // The player's own hand on the one public control of his bar: dragged to another free place, or taken off.
        private IEnumerator PlanMoveShortcut(UnitEntityData rider, int? to, JObject result)
        {
            result["injected"] = true;
            var from = PlanButton(rider);
            if (from < 0) throw new InvalidOperationException("The bar holds no Mount button");
            var slot = rider.UISettings.GetSlot(from, rider);
            if (to.HasValue)
            {
                if (to == from || !(rider.UISettings.GetSlot(to.Value, rider) is MechanicActionBarSlotEmpty)) throw new InvalidOperationException("The new place of the Mount button is not free");
                rider.UISettings.SetSlot(slot, to.Value);
            }
            rider.UISettings.SetSlot(new MechanicActionBarSlotEmpty { Unit = rider }, from);
            result["from"] = from; result["place"] = to;
            yield return PlanFrames(30);
            result["bars"] = PlanBars();
        }
    }
}
