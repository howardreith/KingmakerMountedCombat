using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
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
        private IEnumerator PlanCloseAndReopen(CharacterBuildController ui, RetrainOpenings openings, Sprint8Build build, UnitEntityData actor, CavalierClassGraph graph, JObject next, int place, JObject into, Action require, Action take)
        {
            into["tried"] = build.FillBuilderLevel(require);
            require();
            if (PlanCloseAnswer == null) throw new InvalidOperationException("The game's answer to closing the level window differs");
            // The claim on the window ends when it is seen closed, not before: until then an early end closes it, or settles nothing while it is open (ReleaseBuilder).
            PlanCloseAnswer.Invoke(ui, new object[] { DialogMessageBoxBase.BoxButton.Yes });
            if (ui.LevelUpController != null || ui.IsShow) throw new InvalidOperationException("The level window did not close");
            // From here to the new window the run holds the closed one: whoever opens it meanwhile keeps it, and nothing is settled while it is open.
            HoldBuilder(ui, null, null);
            // The new animal comes while the window is closed: the deferred part of the retraining ends here.
            var arrival = PlanWait(() => actor.Descriptor.Pet != null && actor.Descriptor.Pet.IsInState, 20, "the new companion while the level window is closed");
            while (arrival.MoveNext()) yield return null;
            var still = PlanFrames(30);
            while (still.MoveNext()) yield return null;
            PlanLive();
            into["closed"] = new JObject { ["unit"] = PlanNextOwner(actor.Descriptor, graph), ["animals"] = PlanNextAnimals(actor), ["due"] = LevelUpController.CanLevelUp(actor.Descriptor) };
            void Free() { if (!ReferenceEquals(ui, Game.Instance.UI.CharacterBuildController) || ui.LevelUpController != null || ui.IsShow || BuilderBusy() || Game.Instance.Player.IsInCombat) throw new InvalidOperationException("The level window cannot be opened again"); }
            Free();
            if ((bool?)next["fill"] == true) { into["filled"] = PlanFillPlace(actor, place); Free(); }
            // The run claims what the window's own handler opened in this very call, also where it then failed. What a listener before or after it opened is somebody
            // else's. The game's event bus writes down whatever a listener throws and goes on, so the outcome is judged behind it. What
            // the window made first is the run's: its own showing calls listeners, too, and one of them may replace it before the handler returns.
            LevelUpController made = null; var whole = false; var before = openings.Count;
            EventBus.RaiseEvent<ILevelUpInitiateUIHandler>(handler =>
            {
                if (!ReferenceEquals(handler, ui)) { handler.HandleLevelUpStart(actor.Descriptor); return; }
                // Somebody else's, also one that was closed again before the window's own turn.
                if (ui.LevelUpController != null || ui.IsShow || openings.Count != before) return;
                try { handler.HandleLevelUpStart(actor.Descriptor); whole = true; }
                finally { made = openings.At(before); if (made != null) HoldBuilder(ui, made, actor.Descriptor); }
            });
            if (!whole || made == null || openings.Count != before + 1 || !ReferenceEquals(made, ui.LevelUpController)) throw new InvalidOperationException("The level window did not open again whole, or was opened by somebody else");
            take();
        }

        // The window of the next level as the player has it: what comes later is waited for and then read, never demanded. The look at the frame that opened it is
        // written down before (Take) and stays as it is.
        private IEnumerator PlanNextWindow(CharacterBuildController ui, Func<bool> owns, LevelUpController level, CavalierClassGraph graph, JObject into)
        {
            var animal = (string)into["linked"]; var from = Time.frameCount; var since = elapsedSeconds;
            CharBuildSelectorItem Row() => CavalierPublicSteps.Rows(ui).FirstOrDefault(row => ReferenceEquals(row.CharacterClass, graph.Class));
            // The copy names the animal by its id. It finds no unit by it while the window is open (PlanNextSight), so that is written down and not waited for.
            bool Ready() => PublicWindowShown(ui) && !CavalierPublicSteps.Settling(ui) && Row() != null && !string.IsNullOrEmpty(animal) && level.Preview.PetUniqueId == animal;
            while (owns() && !Ready() && elapsedSeconds - since < 20) { PlanTick(since, 30, "the window of the next level"); yield return null; }
            yield return null;
            if (!owns()) throw new InvalidOperationException("The window of the next level was replaced");
            var shown = Row();
            into["settled"] = Ready(); into["waited"] = Time.frameCount - from;
            // The list asks the character himself, the click asks the copy: a class can stand there as free and still not be taken.
            into["shown"] = shown != null && CavalierPublicSteps.Clickable(shown);
            into["click"] = graph.Class.MeetsPrerequisites(level.Preview, level.State);
            into["judged"] = PlanNextSight(level, animal);
        }

        // Where the new animal stands for the game at this moment, and what the copy in the window finds of it. No unit comes among the game's units while the level window is open:
        // until it is closed the animal waits in the creation queue and no id leads to it.
        private static JObject PlanNextSight(LevelUpController level, string animal)
        {
            var game = Game.Instance;
            return new JObject {
                ["mode"] = game.CurrentMode.ToString(), ["found"] = level.Preview.Pet?.UniqueId,
                ["waiting"] = game.EntityCreator.CreationQueue.Count(entry => entry.Entity is UnitEntityData && entry.Entity.UniqueId == animal), ["unit"] = game.State.Units.All.Count(unit => unit.UniqueId == animal),
                ["spawned"] = new JArray(level.Preview.Progression.Features.Enumerable.SelectMany(value => value.SelectComponents<AddPet>()).Select(source => (object)CavalierExistingPetPrerequisite.SpawnedPetId(source)).ToArray()) };
        }

        // Another ability of his own, put by the player where Mount stood before the retraining. The place has to be free: nothing is covered.
        private static JObject PlanFillPlace(UnitEntityData unit, int place)
        {
            if (!PlanPlaceFree(unit, place)) throw new InvalidOperationException("The old place of the Mount button is not free");
            var ability = unit.Descriptor.Abilities.Enumerable.FirstOrDefault(fact => fact.Active && !fact.Hidden && !BearBoarControl(fact.Blueprint.AssetGuid));
            var toggle = ability == null ? unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(fact => fact.Active) : null;
            if (ability == null && toggle == null) throw new InvalidOperationException("The character has no other ability for the bar");
            var button = PlanButton(unit);   // where the new button stood already, -1 if it was still to come
            unit.UISettings.SetSlot(ability != null ? (MechanicActionBarSlot)new MechanicActionBarSlotAbility { Unit = unit, Ability = ability.Data } : new MechanicActionBarSlotActivableAbility { Unit = unit, ActivatableAbility = toggle }, place);
            return new JObject { ["index"] = place, ["id"] = ability != null ? ability.Blueprint.AssetGuid : toggle.Blueprint.AssetGuid, ["button"] = button };
        }

        // Read from the bar itself: the game's own GetSlot empties a place it finds bad, and with it what this run is here to see.
        private static bool PlanPlaceFree(UnitEntityData unit, int place)
        {
            var slots = unit.UISettings?.Slots;
            return slots != null && place >= 0 && place < slots.Length && (slots[place] == null || slots[place] is MechanicActionBarSlotEmpty);
        }

        // Every first placement of the Mount button the product made for this character since the count: where, and how his main bar stood when it chose.
        private JArray PlanPlacements(UnitEntityData unit, int since) => new JArray(nativeControls.InitialPlacements.Skip(since).Where(placement => placement.UnitId == unit.UniqueId)
            .Select(placement => (object)new JObject { ["index"] = placement.Index, ["frame"] = placement.Frame, ["bar"] = new JArray(placement.MainBarBefore) }).ToArray());

        // For every party character the one companion and the one feature that granted it, both ways, or null where it is not exactly one.
        private static JObject PlanOwned() => new JObject(Game.Instance.Player.PartyCharacters.Select(reference => reference.Value).Where(unit => unit != null).Select(unit => new JProperty(unit.UniqueId, PlanGranted(unit))).ToArray());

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
                rows.Add(row);
                // A place the game itself calls bad is emptied at its next look: it is named, so that it is neither taken for a button nor for a free place. What it
                // holds is read first: a place that cannot be read to its end still says which ability it is.
                try
                {
                    if (slot is MechanicActionBarSlotAbility first) row["id"] = first.Ability?.Blueprint?.AssetGuid;
                    else if (slot is MechanicActionBarSlotActivableAbility second) row["id"] = second.ActivatableAbility?.Blueprint?.AssetGuid;
                    row["bad"] = slot.IsBad();
                    var spell = (slot as MechanicActionBarSlotMemorizedSpell)?.Spell ?? (slot as MechanicActionBarSlotSpontaneusSpell)?.Spell ?? (slot as MechanicActionBarSlotSpontaneusConvertedSpell)?.Spell;
                    if (slot is MechanicActionBarSlotAbility held)
                    {
                        var ability = held.Ability; var blueprint = ability?.Blueprint; var fact = blueprint == null ? null : unit.Descriptor.Abilities.GetAbility(blueprint);
                        row["caster"] = ability?.Caster?.Unit?.UniqueId;
                        row["live"] = fact != null && fact.Active && ReferenceEquals(fact.Data, ability) && ReferenceEquals(ability.Caster?.Unit, unit) && ReferenceEquals(slot.Unit, unit);
                    }
                    else if (slot is MechanicActionBarSlotActivableAbility turned)
                    {
                        var toggle = turned.ActivatableAbility;
                        row["caster"] = toggle?.Owner?.Unit?.UniqueId;
                        row["live"] = toggle != null && toggle.Active && ReferenceEquals(toggle.Owner?.Unit, unit) && ReferenceEquals(slot.Unit, unit) && unit.Descriptor.ActivatableAbilities.Enumerable.Any(fact => ReferenceEquals(fact, toggle));
                    }
                    else if (slot is MechanicActionBarSlotItem carried) row["id"] = carried.Item?.Blueprint?.AssetGuid;
                    else if (spell != null) { row["id"] = spell.Blueprint?.AssetGuid; row["caster"] = spell.Caster?.Unit?.UniqueId; }
                    else row["id"] = slot.GetTitle();
                }
                catch (Exception fault) { row["bad"] = true; row["fault"] = fault.GetType().Name; }
            }
            return rows;
        }

        private static bool BearBoarControl(string id) => id == NativeMountedControlService.MountStateAbilityGuid || id == NativeMountedControlService.MountAbilityGuid || id == NativeMountedControlService.DismountAbilityGuid;

        // The player's own hand on the one public control of his bar: dragged to another free place, or taken off.
        private IEnumerator PlanMoveShortcut(UnitEntityData rider, int? to, JObject result)
        {
            result["injected"] = true;
            // The product puts its button on a bar only where the game's own option fills bars; the option is the machine's, and is not changed here.
            if (!PublicBarFilling()) throw new InvalidOperationException("The game's option to fill the action bar is off: this plan needs the Mount button that is placed under it");
            // Two of them at any moment end the plan: a second that the next moment takes away again was there.
            yield return PlanWait(() => PlanButton(rider) == -2 || PlanControlsSettled() && PlanButton(rider) >= 0, 20, "the Mount button on the bar");
            result["before"] = PlanBars();
            var from = PlanButton(rider); var slots = rider.UISettings.Slots; int? place = null;
            if (from < 0) throw new InvalidOperationException(from == -2 ? "The bar shows the Mount button in more than one place" : "The Mount button left the bar");
            if (to.HasValue)
            {
                // The declared place, or the last free one of the main bar. Always to the right of where the button stands: then a new button, which takes the first
                // free place, never finds the left one taken and comes to stand on the other by chance.
                place = new[] { to.Value }.Concat(Enumerable.Range(0, MountedControlSlotPolicy.MainBarSlotCount).Reverse()).Cast<int?>().FirstOrDefault(at => at > from && PlanPlaceFree(rider, at.Value));
                if (place == null) throw new InvalidOperationException("The main bar has no free place to the right of the Mount button");
                rider.UISettings.SetSlot(slots[from], place.Value);
            }
            rider.UISettings.SetSlot(new MechanicActionBarSlotEmpty { Unit = rider }, from);
            result["from"] = from; result["place"] = place;
            yield return PlanFrames(30);
            result["bars"] = PlanBars();
        }
    }
}
