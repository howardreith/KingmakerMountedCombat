using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // The Cavalier's choice of an animal in a plan (lab-only): each animal by its exact name, choices taken back before the level is committed,
    // and a companion of another class continued by a first level of Cavalier.
    internal sealed partial class RuntimeAutomationHost
    {
        // The granting feature of the animal a plan names. An unknown name is an error, never another animal.
        private static BlueprintFeature PlanMountGrant(CavalierClassGraph graph, string name)
        {
            var mount = CavalierMounts.ByKey(name) ?? throw new InvalidOperationException("Unknown plan mount " + name);
            var guid = CavalierBlueprintIds.Guid(mount.IdentityKey);
            return graph.BondGrants().SingleOrDefault(feature => feature.AssetGuid == guid) ?? throw new InvalidOperationException("The mount " + name + " is not registered");
        }

        // Orders and animals taken one after another on the filled level, each with what its mount choice offers and what the preview then holds,
        // and in the end the declared ones again. Nothing of them is committed but the last.
        private static void PlanTries(LevelUpController controller, CavalierClassGraph graph, JArray tries, CavalierOrder order, string mount, JObject record)
        {
            if (controller.State.NextLevel != 1) return;
            var rows = new JArray(); record["tries"] = rows;
            foreach (var row in tries.Cast<JObject>().Concat(new[] { new JObject { ["order"] = order.ToString(), ["mount"] = mount } }))
            {
                var taken = (CavalierOrder)Enum.Parse(typeof(CavalierOrder), (string)row["order"]);
                JArray offered = null;
                var preview = CavalierPublicSteps.TakeOrder(controller, graph, taken, PlanMountGrant(graph, (string)row["mount"]), now => offered = now);
                rows.Add(new JObject { ["order"] = row["order"], ["mount"] = row["mount"], ["offered"] = offered, ["preview"] = preview });
            }
        }

        // The one companion a character has and the one feature that grants it, or nothing where it is not exactly one.
        // Who has whom, as the game stores it on both sides, and which living animals name this owner or are of this kind with any master.
        private static JObject PlanOwnership(UnitEntityData owner, Kingmaker.UnitLogic.Feature fact, Kingmaker.UnitLogic.FactLogic.AddPet source, UnitEntityData pet)
        {
            var living = Game.Instance.State.Units.All.Where(unit => unit != null && !unit.Destroyed && !unit.ShouldBeDestroyed && unit.Descriptor != null).ToArray();
            Func<Func<UnitEntityData, bool>, JArray> ids = which => new JArray(living.Where(which).Select(unit => (object)unit.UniqueId).ToArray());
            return new JObject { ["owner"] = owner.UniqueId, ["petId"] = owner.Descriptor.PetUniqueId, ["spawnedId"] = CavalierExistingPetPrerequisite.SpawnedPetId(source),
                ["masterId"] = pet.Descriptor.Master.UniqueId, ["master"] = pet.Descriptor.Master.Value?.UniqueId,
                ["sources"] = owner.Descriptor.Progression.Features.Enumerable.Sum(value => value.SelectComponents<Kingmaker.UnitLogic.FactLogic.AddPet>().Count()), ["active"] = fact.Active && !fact.Deactivating,
                ["ofOwner"] = ids(unit => unit.Descriptor.Master.UniqueId == owner.UniqueId), ["ofKind"] = ids(unit => ReferenceEquals(unit.Blueprint, pet.Blueprint) && !string.IsNullOrEmpty(unit.Descriptor.Master.UniqueId)) };
        }

        private static JObject PlanGranted(UnitEntityData owner) => owner?.Descriptor.Pet == null ||
            owner.Descriptor.Progression.Features.Enumerable.Count(value => value.Get<Kingmaker.UnitLogic.FactLogic.AddPet>() != null) != 1 ||
            owner.Descriptor.Progression.Features.Enumerable.Sum(value => value.SelectComponents<Kingmaker.UnitLogic.FactLogic.AddPet>().Count()) != 1 ? null : PlanCompanionRow(owner);

        // An ordinary click of Mount on a companion too small to carry its owner. The game must refuse it at the click: no order, nothing spent, nobody mounted.
        private IEnumerator PlanRefusedMount(UnitEntityData rider, UnitEntityData mount, JObject result)
        {
            yield return PlanReady(rider, false);
            Func<UnitEntityData, JArray> left = unit => { var c = unit.CombatState.Cooldown; return new JArray(Math.Round(c.StandardAction, 3), Math.Round(c.MoveAction, 3), Math.Round(c.SwiftAction, 3)); };
            var before = ChallengeControlCounters();
            result["inCombat"] = Game.Instance.Player.IsInCombat;
            result["had"] = new JObject { ["rider"] = left(rider), ["mount"] = left(mount) };
            result["riderSize"] = rider.Descriptor.State.Size.ToString(); result["mountSize"] = mount.Descriptor.State.Size.ToString();
            result["target"] = PlanRefusedTarget(rider, mount);
            bool clicked;
            using (var shown = new PlanWarnings())
            {
                clicked = Sprint5Fixture.Click(nativeControls, rider, nativeControls.MountAbility, mount);
                result["warnings"] = new JArray(shown.Texts.Cast<object>().ToArray());
            }
            result["clicked"] = clicked;
            var ordered = !rider.Commands.Empty;
            Game.Instance.SelectedAbilityHandler.DropAbility();
            yield return PlanFrames(10);
            var after = ChallengeControlCounters();
            result["reason"] = nativeControls.Evaluate(NativeMountedControlKind.MountCompanion, rider).Reason;
            result["ordered"] = ordered || !rider.Commands.Empty;
            result["has"] = new JObject { ["rider"] = left(rider), ["mount"] = left(mount) };
            result["counted"] = new JObject(after.Properties().Select(value => new JProperty(value.Name, (long)value.Value - (long)before[value.Name])));
            result["mounted"] = PlanMounted(rider) || relationship.World.Registry.FindActive(rider) != null;
            if (clicked || (bool)result["ordered"] || (bool)result["mounted"]) throw new InvalidOperationException("The game took an order to mount a companion that is too small");
        }

        // The first level of Cavalier of a Druid or Ranger who has a companion by his own class: an ordinary level of the native builder, whose
        // mount choice continues that companion.
        private IEnumerator PlanContinue(Game game, CavalierClassGraph graph, JObject step, UnitEntityData actor, Sprint8Build build, JObject result)
        {
            var progression = actor.Descriptor.Progression; var pet = actor.Descriptor.Pet; var next = progression.CharacterLevel + 1;
            fixtureAdmission.AssertTacticianHire(actor, pet);
            var due = BlueprintRoot.Instance.Progression.XPTable.GetBonus(next);
            if ((string)step["mount"] != "Continue" || (int)step["to"] != next || progression.GetClassLevel(graph.Class) != 0 || next > fixtureAdmission.TacticianCeiling(actor) ||
                game.Player.ExperienceRatePercent != 100 || progression.Experience > due) throw new InvalidOperationException("The owner cannot take this first level of Cavalier");
            var petLevels = new JArray(); result["petLevels"] = petLevels;
            yield return PlanOwnerPetLevels(actor, petLevels);
            result["companionBefore"] = PlanCompanionRow(actor);
            if (due > progression.Experience) progression.GainExperience(due - progression.Experience, false);
            var order = (CavalierOrder)Enum.Parse(typeof(CavalierOrder), (string)step["order"]);
            build.Choices.Clear();
            build.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[order].AssetGuid;
            build.Choices[(order == CavalierOrder.Paw ? graph.BondPawSelection : graph.BondSelection).AssetGuid] = graph.BondContinue.AssetGuid;
            var own = build.ClassFor;
            try { build.ClassFor = _ => graph.Class; build.CommitOwnLevel(actor.Descriptor); }
            finally { build.ClassFor = own; build.Choices.Clear(); }
            yield return PlanFrames(4);
            if (progression.CharacterLevel != next || progression.GetClassLevel(graph.Class) != 1 || !ReferenceEquals(actor.Descriptor.Pet, pet)) throw new InvalidOperationException("The level or the companion changed otherwise");
            yield return PlanOwnerPetLevels(actor, petLevels);
            result["companionAfter"] = PlanCompanionRow(actor);
        }

        // The levels a companion's rank entitles it to. The game alone gives them at once; beside Call of the Wild it only gains the experience,
        // and the player takes each level in the companion's own level-up.
        private IEnumerator PlanOwnerPetLevels(UnitEntityData owner, JArray levels)
        {
            var pet = owner.Descriptor.Pet;
            var source = owner.Descriptor.Progression.Features.Enumerable.Select(value => value.Get<Kingmaker.UnitLogic.FactLogic.AddPet>()).Single(value => value != null);
            var due = HorseCompanionProgressionPolicy.ExpectedCharacterLevel(owner.Descriptor.GetFact(source.LevelRank)?.GetRank() ?? 0);
            while (pet.Descriptor.Progression.CharacterLevel < due)
            {
                fixtureAdmission.AssertLive(); fixtureAdmission.AssertTacticianHire(owner, pet);
                var before = pet.Descriptor.Progression.CharacterLevel;
                var record = NativeHorseFixtureAcquisition.CommitPetLevel(pet, pet.Blueprint.GetComponent<AddClassLevels>().CharacterClass, source.UpgradeFeature, logger);
                levels.Add(record);
                if (record.Value<bool>("committed") != true || pet.Descriptor.Progression.CharacterLevel != before + 1) throw new InvalidOperationException("The companion did not gain the level its rank gives");
                yield return PlanFrames(2);
            }
            if (pet.Descriptor.Progression.CharacterLevel != due || LevelUpController.CanLevelUp(pet.Descriptor)) throw new InvalidOperationException("The companion's level does not fit its rank");
        }
    }
}
