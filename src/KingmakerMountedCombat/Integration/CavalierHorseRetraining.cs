using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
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
    // The old or the new animal must be one the Cavalier's own bond grants, or
    // the new one any that can be ridden or that Cavalier levels advance: without
    // the link its owner can neither mount it nor take it along into the class.
    // Taking it along needs no seat on it. The other may be any single
    // companion, of another class too.
    internal static class CavalierHorseRetraining
    {
        // How many frames the repair waits for what is only not there yet: a save being written, or an animal or master the game does not find yet.
        private const int Looks = 600;
        // The retraining each rider's repair belongs to: a later one of the same rider ends the earlier wait.
        private static readonly ConditionalWeakTable<UnitEntityData, Turn> Latest = new ConditionalWeakTable<UnitEntityData, Turn>();

        // One retraining whose link could not be set at once.
        private sealed class Turn { internal Func<UnitEntityData> Ready; }

        // The animal this rider gets as soon as it may be written, null when that is not certain. The game opens his next level in the frame of the retraining, and
        // the list of classes is filled then and not again: while a save is being written the rule goes by this answer.
        internal static UnitEntityData Awaited(UnitDescriptor owner)
        {
            var rider = owner?.Unit;
            return rider != null && ReferenceEquals(rider.Descriptor, owner) && Latest.TryGetValue(rider, out var turn) ? turn.Ready?.Invoke() : null;
        }

        private static IEnumerable<UnitEntityData> Everyone(Game game) =>
            game.State.Units.All.Concat((game.EntityCreator?.CreationQueue ?? Enumerable.Empty<Kingmaker.Controllers.EntityCreationController.CreateEntry>()).Select(entry => entry.Entity).OfType<UnitEntityData>());
        private static readonly FieldInfo Link = typeof(UnitDescriptor).GetField("m_Pet", BindingFlags.NonPublic | BindingFlags.Instance);

        private static AddPet OnlySource(UnitDescriptor owner)
        {
            if (owner == null) return null;
            var sources = owner.Progression.Features.Enumerable.SelectMany(f => f.SelectComponents<AddPet>()).Take(2).ToArray();
            var source = sources.Length == 1 ? sources[0] : null;
            return source != null && ReferenceEquals(source.Owner, owner) && source.Fact.Active && !source.Fact.Deactivating ? source : null;
        }

        private static AddPet OnlySource(UnitDescriptor owner, BlueprintFeature granting)
        {
            var source = ReferenceEquals(granting, null) ? null : OnlySource(owner);
            return source != null && ReferenceEquals(source.Fact.Blueprint, granting) ? source : null;
        }

        private static BlueprintFeature[] Bonds()
        {
            var graph = CavalierTacticianService.Graph;
            return graph == null ? new BlueprintFeature[0] : graph.BondGrants();
        }

        // The same two conditions under which the bond continues an existing companion (CavalierExistingPetPrerequisite.Check).
        private static bool Continues(AddPet source)
        {
            var rank = CavalierTacticianService.Graph?.Bond?.LevelRank;
            return !ReferenceEquals(rank, null) && source != null && ReferenceEquals(source.LevelRank, rank) && CavalierStockCompanions.CanAdvance(source.Pet);
        }

        // 1 in the party, 2 waiting elsewhere (the game retrains those too), 0 neither.
        private static int Place(Game game, UnitEntityData rider)
        {
            var player = game?.Player;
            if (player?.PartyCharacters != null && player.PartyCharacters.Any(u => ReferenceEquals(u.Value, rider))) return 1;
            return player?.RemoteCompanions != null && player.RemoteCompanions.Any(u => ReferenceEquals(u.Value, rider)) ? 2 : 0;
        }

        internal static Action Wrap(UnitEntityData rider, Action original)
        {
            if (rider != null) Latest.Remove(rider);
            var owner = rider?.Descriptor;
            var prior = CavalierTacticianService.Graph == null ? null : OnlySource(owner);
            if (prior == null || !rider.IsInState || !ReferenceEquals(owner.Unit, rider)) return original;
            var old = owner.Pet;
            if (old == null || old.Destroyed || old.ShouldBeDestroyed || !old.IsInState ||
                !ReferenceEquals(old, prior.SpawnedPet) || !ReferenceEquals(old.Blueprint, prior.Pet) ||
                string.IsNullOrEmpty(old.UniqueId) || owner.PetUniqueId != old.UniqueId ||
                CavalierExistingPetPrerequisite.SpawnedPetId(prior) != old.UniqueId ||
                !ReferenceEquals(old.Descriptor.Master.Value, rider) || old.Descriptor.Master.UniqueId != rider.UniqueId) return original;

            var place = Place(Game.Instance, rider);
            var ours = Bonds().Contains(prior.Fact.Blueprint as BlueprintFeature);
            return () =>
            {
                try
                {
                    // The freshly spawned animal enters the scene and State.Units on the next frame.
                    var game = Game.Instance;
                    var current = OnlySource(owner);
                    var granting = current?.Fact.Blueprint as BlueprintFeature;
                    if (!ours && !Bonds().Contains(granting) && SupportedMountedProfiles.Resolve(current?.Pet?.AssetGuid) == null && !Continues(current)) current = null;
                    var id = CavalierExistingPetPrerequisite.SpawnedPetId(current);
                    bool Lost() => game != null && current != null && !ReferenceEquals(prior, current) &&
                        string.IsNullOrEmpty(owner.PetUniqueId) && !string.IsNullOrEmpty(id) && id != old.UniqueId &&
                        (old.Destroyed || old.ShouldBeDestroyed);
                    if (Lost())
                    {
                        // The game opens the next level in this very frame, on a copy of the character as he is now; Cavalier is refused there to one
                        // whose link is missing, until the window is closed. So the link is set at once, with the animal its source has just brought.
                        // What cannot be shown now is asked again below, from the next frame on.
                        var here = place == 1 ? (IEnumerable<UnitEntityData>)game.State.Units : game.State.Units.All;
                        if (place != 0 && Place(game, rider) == place) Restore(rider, owner, old, granting, current, id, here, Everyone(game), current.SpawnedPet, true, out _);
                    }
                    if (Lost())
                    {
                        var looks = 0;
                        // The wait belongs to this retraining, this loaded game and this area. A change of any of them ends it.
                        var turn = new Turn(); Latest.Remove(rider); Latest.Add(rider, turn);
                        var player = game.Player; var state = game.State; var area = state.LoadedAreaState;
                        bool Current() => ReferenceEquals(game, Game.Instance) && ReferenceEquals(player, game.Player) && ReferenceEquals(state, game.State) && ReferenceEquals(area, state.LoadedAreaState) &&
                            Latest.TryGetValue(rider, out var latest) && ReferenceEquals(latest, turn) && CavalierTacticianService.Graph != null && place != 0 && Place(game, rider) == place;
                        // The game's own walk over its units passes over those who are not in the game: a companion on the bench and his animal.
                        // While the next level's window is open the new animal is still waiting to be created.
                        bool Ask(bool write, out UnitEntityData ready)
                        {
                            ready = null;
                            return Current() && Restore(rider, owner, old, granting, current, id, place == 1 ? (IEnumerable<UnitEntityData>)game.State.Units : game.State.Units.All, Everyone(game),
                                CavalierExistingPetPrerequisite.WaitingUnit(id), write, out ready);
                        }
                        // The answer cannot turn while that window is open: the game then runs nothing that makes a unit, gives one a master or changes the party.
                        turn.Ready = () => { try { Ask(false, out var ready); return ready; } catch (Exception) { return null; } };
                        Action look = null;
                        look = () =>
                        {
                            try
                            {
                                // The time a save takes does not count: the next level may already go by this link.
                                if (Ask(true, out _) && (CavalierPetBenefit.WriteAllowed?.Invoke() != true || ++looks < Looks)) { DelayedInvoker.InvokeInFrames(look, 1); return; }
                            }
                            catch (Exception error) { CavalierTacticianService.Report("Horse retraining check failed: " + error); }
                            turn.Ready = null;
                        };
                        DelayedInvoker.InvokeInFrames(look, 1);
                    }
                }
                catch (Exception error) { CavalierTacticianService.Report("Horse retraining callback failed: " + error); }
                original?.Invoke();
            };
        }

        // True when nothing speaks against the repair but something is not there yet. Every other answer is final. ready: the animal that is linked, or would be if it could be written now.
        private static bool Restore(UnitEntityData rider, UnitDescriptor owner, UnitEntityData old, BlueprintFeature granting,
            AddPet current, string id, IEnumerable<UnitEntityData> units, IEnumerable<UnitEntityData> everyone, UnitEntityData fresh, bool write, out UnitEntityData ready)
        {
            ready = null;
            if (Link == null || Link.FieldType != typeof(UnitReference) || Link.MetadataToken != 0x04001575 ||
                rider.Destroyed || rider.ShouldBeDestroyed || !rider.IsInState ||
                string.IsNullOrEmpty(rider.UniqueId) || !ReferenceEquals(rider.Descriptor, owner) || !ReferenceEquals(owner.Unit, rider) ||
                !string.IsNullOrEmpty(owner.PetUniqueId) || owner.Pet != null || !(old.Destroyed || old.ShouldBeDestroyed) ||
                !string.IsNullOrEmpty(old.Descriptor?.Master.UniqueId) || string.IsNullOrEmpty(id) || id == old.UniqueId ||
                current == null || !ReferenceEquals(current, OnlySource(owner, granting)) ||
                CavalierExistingPetPrerequisite.SpawnedPetId(current) != id) return false;
            if (write && CavalierPetBenefit.WriteAllowed?.Invoke() != true) return true;
            // Somebody else who claims the animal ends it, whether he is in the game or waits on the bench. So does another living animal of this rider, and a
            // second unit under the animal's id, wherever they are, those among them that the game still has to create.
            UnitEntityData bearer = null;
            foreach (var unit in everyone)
            {
                if (unit.Destroyed || unit.ShouldBeDestroyed || ReferenceEquals(unit, rider)) continue;
                if (unit.UniqueId == rider.UniqueId || unit.Descriptor?.PetUniqueId == id) return false;
                if (unit.UniqueId != id) { if (unit.Descriptor?.Master.UniqueId == rider.UniqueId) return false; }
                else if (bearer != null && !ReferenceEquals(bearer, unit) || fresh != null && !ReferenceEquals(fresh, unit)) return false;
                else bearer = unit;
            }
            // Find it among live units first. Resolving a destroyed reference
            // through AddPet can ask the game to look it up again.
            UnitEntityData pet = null;
            int riders = 0;
            foreach (var unit in units)
            {
                if (unit.Destroyed || unit.ShouldBeDestroyed) continue;
                if (ReferenceEquals(unit, rider)) riders++;
                if (unit.UniqueId == id)
                {
                    if (pet != null) return false;
                    pet = unit;
                }
                else if (unit.Descriptor?.Master.UniqueId == rider.UniqueId) return false;
            }
            // In the frame it is made the new animal stands neither among the game's units nor in a scene yet. The game itself linked it so.
            if (pet == null && fresh != null && fresh.UniqueId == id && !fresh.Destroyed && !fresh.ShouldBeDestroyed) pet = fresh;
            if (riders > 1) return false;
            if (riders == 0 || pet == null) return true;
            var arriving = ReferenceEquals(pet, fresh) && pet.HoldingState == null;
            if (!arriving && (!pet.IsInState || !ReferenceEquals(pet.HoldingState, rider.HoldingState)) || !ReferenceEquals(pet.Blueprint, current.Pet) ||
                pet.Descriptor.Master.UniqueId != rider.UniqueId) return false;
            // The ids agree; the game may not find one of the two units by its id yet.
            var spawned = current.SpawnedPet;
            var master = pet.Descriptor.Master.Value;
            if (spawned == null || master == null) return true;
            if (!ReferenceEquals(spawned, pet) || !ReferenceEquals(master, rider)) return false;
            ready = pet;
            if (!write) return true;
            Link.SetValue(owner, (UnitReference)pet);
            CavalierPetBenefit.Mark(owner);
            return false;
        }
    }
}
