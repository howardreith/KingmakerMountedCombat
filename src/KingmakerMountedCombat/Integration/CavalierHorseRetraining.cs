using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;

namespace KingmakerMountedCombat.Integration
{
    // In 2.1.7b the successful Player.RespecCompanion callback updates the new
    // AddPet, then detaches the old animal. SetMaster(null) clears the former
    // master's m_Pet even when it already pointed to the replacement. At L1
    // there is no later level to refresh it. Repair only that lost forward
    // reference. SetMaster would replay faction, group and master side effects.
    // The old animal may be any single companion, of another class too. The new
    // one must be the Horse or the Riding Dog of the Cavalier's bond.
    internal static class CavalierHorseRetraining
    {
        private static readonly FieldInfo Link = typeof(UnitDescriptor).GetField("m_Pet", BindingFlags.NonPublic | BindingFlags.Instance);

        private static AddPet OnlySource(UnitDescriptor owner)
        {
            if (owner == null) return null;
            var sources = owner.Progression.Features.Enumerable.SelectMany(f => f.SelectComponents<AddPet>()).Take(2).ToArray();
            var source = sources.Length == 1 ? sources[0] : null;
            return source != null && ReferenceEquals(source.Owner, owner) && source.Fact.Active && !source.Fact.Deactivating ? source : null;
        }

        private static HorseCompanionAddPet OnlyMount(UnitDescriptor owner, BlueprintFeature bond)
        {
            var mount = ReferenceEquals(bond, null) ? null : OnlySource(owner) as HorseCompanionAddPet;
            return mount != null && ReferenceEquals(mount.Fact.Blueprint, bond) ? mount : null;
        }

        private static BlueprintFeature[] Bonds()
        {
            var graph = CavalierTacticianService.Graph;
            return graph == null ? new BlueprintFeature[0] : new[] { graph.BondHorse, graph.BondRidingDog };
        }

        internal static Action Wrap(UnitEntityData rider, Action original)
        {
            var owner = rider?.Descriptor;
            var prior = CavalierTacticianService.Graph == null ? null : OnlySource(owner);
            if (prior == null || !rider.IsInState || !ReferenceEquals(owner.Unit, rider)) return original;
            var old = owner.Pet;
            if (old == null || old.Destroyed || old.ShouldBeDestroyed || !old.IsInState ||
                !ReferenceEquals(old, prior.SpawnedPet) || !ReferenceEquals(old.Blueprint, prior.Pet) ||
                string.IsNullOrEmpty(old.UniqueId) || owner.PetUniqueId != old.UniqueId ||
                CavalierExistingPetPrerequisite.SpawnedPetId(prior) != old.UniqueId ||
                !ReferenceEquals(old.Descriptor.Master.Value, rider) || old.Descriptor.Master.UniqueId != rider.UniqueId) return original;

            return () =>
            {
                try
                {
                    // The freshly spawned animal enters State.Units on the next frame.
                    var game = Game.Instance;
                    var bond = Bonds().FirstOrDefault(b => OnlyMount(owner, b) != null);
                    var current = OnlyMount(owner, bond);
                    var id = CavalierExistingPetPrerequisite.SpawnedPetId(current);
                    if (game != null && current != null && !ReferenceEquals(prior, current) &&
                        string.IsNullOrEmpty(owner.PetUniqueId) && !string.IsNullOrEmpty(id) && id != old.UniqueId &&
                        (old.Destroyed || old.ShouldBeDestroyed))
                    {
                        DelayedInvoker.InvokeInFrames(() =>
                        {
                            try
                            {
                                if (ReferenceEquals(game, Game.Instance) && Bonds().Any(b => ReferenceEquals(b, bond)) &&
                                    game.Player.PartyCharacters.Any(u => ReferenceEquals(u.Value, rider)))
                                    Restore(rider, owner, old, bond, current, id, game.State.Units);
                            }
                            catch (Exception error) { CavalierTacticianService.Report("Horse retraining check failed: " + error); }
                        }, 1);
                    }
                }
                catch (Exception error) { CavalierTacticianService.Report("Horse retraining callback failed: " + error); }
                original?.Invoke();
            };
        }

        private static void Restore(UnitEntityData rider, UnitDescriptor owner, UnitEntityData old, BlueprintFeature bond,
            HorseCompanionAddPet current, string id, IEnumerable<UnitEntityData> units)
        {
            if (Link == null || Link.FieldType != typeof(UnitReference) || Link.MetadataToken != 0x04001575 ||
                CavalierPetBenefit.WriteAllowed?.Invoke() != true || rider.Destroyed || rider.ShouldBeDestroyed || !rider.IsInState ||
                string.IsNullOrEmpty(rider.UniqueId) || !ReferenceEquals(rider.Descriptor, owner) || !ReferenceEquals(owner.Unit, rider) ||
                !string.IsNullOrEmpty(owner.PetUniqueId) || owner.Pet != null || !(old.Destroyed || old.ShouldBeDestroyed) ||
                !string.IsNullOrEmpty(old.Descriptor?.Master.UniqueId) || string.IsNullOrEmpty(id) || id == old.UniqueId ||
                current == null || !ReferenceEquals(current, OnlyMount(owner, bond)) ||
                CavalierExistingPetPrerequisite.SpawnedPetId(current) != id) return;
            // Find it among live units first. Resolving a destroyed reference
            // through AddPet can ask the game to look it up again.
            UnitEntityData pet = null;
            int riders = 0;
            foreach (var unit in units)
            {
                if (unit.Destroyed || unit.ShouldBeDestroyed) continue;
                if (ReferenceEquals(unit, rider)) riders++;
                else if (unit.UniqueId == rider.UniqueId || unit.Descriptor?.PetUniqueId == id) return;
                if (unit.UniqueId == id)
                {
                    if (pet != null) return;
                    pet = unit;
                }
                else if (unit.Descriptor?.Master.UniqueId == rider.UniqueId) return;
            }
            if (riders != 1 || pet == null || !pet.IsInState || !ReferenceEquals(current.SpawnedPet, pet) ||
                !ReferenceEquals(pet.HoldingState, rider.HoldingState) || !ReferenceEquals(pet.Blueprint, current.Pet) ||
                pet.Descriptor.Master.UniqueId != rider.UniqueId || !ReferenceEquals(pet.Descriptor.Master.Value, rider)) return;
            Link.SetValue(owner, (UnitReference)pet);
            CavalierPetBenefit.Mark(owner);
        }
    }
}
