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
using Kingmaker.UnitLogic.FactLogic;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        // Only the new hire of this read-only plan. The original fixture pair stays in the party.
        // The level at which a plan's one Paladin ends: bond-after has the mount (Paladin 5), smite-nested its Celestial Smite (Paladin 11).
        private int PaladinCeiling => request.CavalierPlan.Name == "bond-after" ? 8 : request.CavalierPlan.Name == "smite-nested" ? 12 : 0;

        private UnitEntityData BondAfterHire(Game game, CavalierClassGraph graph, UnitEntityData rider, int level)
        {
            if (PaladinCeiling == 0 || !fixtureAdmission.Plan || fixtureAdmission.Checkpoint ||
                !PlanPeace(game) || PlanName(rider) != "rider" || fixtureAdmission.TacticianCeiling(rider) != PaladinCeiling ||
                rider.Descriptor.Progression.CharacterLevel != level || rider.Descriptor.Progression.GetClassLevel(graph.Class) != 1 ||
                horseCompanion.PaladinClass == null || rider.Descriptor.Progression.GetClassLevel(horseCompanion.PaladinClass) != level - 1 ||
                !rider.Descriptor.Progression.Features.HasFact(graph.BondHorse) || PlanMounted(rider))
                throw new InvalidOperationException("Unexpected mixed-class subject");
            var horse = planUnits["riderMount"];
            fixtureAdmission.AssertTacticianHire(rider, horse);
            if (!horse.IsInGame || horse.Destroyed || horse.ShouldBeDestroyed || rider.ShouldBeDestroyed ||
                horse.Blueprint != horseCompanion.HorseUnit) throw new InvalidOperationException("The original Horse left the hire");
            return horse;
        }

        // Record the actual rank fact and both levels independently. An inactive pet may be absent
        // from the field, so include the linked animal as well as all field and cross-scene entities.
        private JObject BondAfterState(Game game, CavalierClassGraph graph, UnitEntityData rider, UnitEntityData horse)
        {
            var owner = rider.Descriptor;
            var progression = owner.Progression;
            var pet = horse.Descriptor;
            var sources = progression.Features.RawFacts.SelectMany(fact => fact.Components.OfType<AddPet>()
                .Select(part => new JObject { ["fact"] = fact.Blueprint.AssetGuid, ["pet"] = CavalierExistingPetPrerequisite.SpawnedPetId(part),
                    ["rank"] = part.LevelRank?.AssetGuid })).ToArray();
            var world = game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>())
                .Concat(new[] { owner.Pet }).Where(u => u != null).Distinct().ToArray();
            var owned = world.Where(u => u.Descriptor.Master.UniqueId == rider.UniqueId).ToArray();
            return new JObject {
                ["frame"] = Time.frameCount, ["rider"] = rider.UniqueId, ["horse"] = horse.UniqueId,
                ["linked"] = owner.PetUniqueId, ["master"] = pet.Master.UniqueId, ["type"] = horse.Blueprint.AssetGuid,
                ["same"] = ReferenceEquals(owner.Pet, horse) && ReferenceEquals(pet.Master.Value, rider),
                // A Horse that a grant spawned without a master would not be among his own.
                ["horses"] = new JArray(world.Where(u => u.Blueprint == horseCompanion.HorseUnit && !u.Destroyed)
                    .Select(u => u.UniqueId).Distinct().OrderBy(id => id, StringComparer.Ordinal)),
                ["owned"] = new JArray(owned.Select(u => u.UniqueId)), ["sources"] = new JArray(sources),
                ["level"] = progression.CharacterLevel, ["cavalier"] = progression.GetClassLevel(graph.Class),
                ["paladin"] = progression.GetClassLevel(horseCompanion.PaladinClass), ["experience"] = progression.Experience,
                ["sword"] = progression.Features.HasFact(graph.Orders[CavalierOrder.Sword]),
                ["divine"] = progression.Features.HasFact(horseCompanion.DivineMountSelection),
                ["weapon"] = progression.Features.HasFact(horseCompanion.WeaponBondFeature),
                ["rank"] = owner.GetFact(horseCompanion.LevelRank)?.GetRank() ?? 0,
                ["hd"] = pet.Progression.CharacterLevel, ["classHd"] = pet.Progression.GetClassLevel(horse.Blueprint.GetComponent<AddClassLevels>().CharacterClass),
                ["petExperience"] = pet.Progression.Experience, ["pending"] = LevelUpController.CanLevelUp(pet),
                ["party"] = new JArray(game.Player.PartyCharacters.Select(u => u.UniqueId)),
                ["remote"] = new JArray(game.Player.RemoteCompanions.Select(u => u.UniqueId)),
                ["riderActive"] = rider.IsInGame, ["horseActive"] = horse.IsInGame,
                ["destroyed"] = rider.Destroyed || rider.ShouldBeDestroyed || horse.Destroyed || horse.ShouldBeDestroyed,
                ["mounted"] = PlanMounted(rider) || PlanMounted(horse)
            };
        }

        // The native level controller, the same exact XP threshold as the single-class route,
        // and only the animal's ordinary settlement. No pet XP, rank or bond is granted here.
        private IEnumerator PlanPaladinLevels(Game game, CavalierClassGraph graph, JObject step, UnitEntityData rider, Sprint8Build build, JObject result)
        {
            var horse = BondAfterHire(game, graph, rider, 1);
            if ((string)step["id"] != "divine" || (string)step["class"] != "Paladin" || (int)step["to"] != PaladinCeiling)
                throw new InvalidOperationException("Unexpected mixed-class step");
            var advancement = new JArray();
            result["advancement"] = advancement;
            result["baseline"] = BondAfterState(game, graph, rider, horse);
            // PlanHires attaches the builder's live array. Freeze the one hire level before
            // CommitOwnLevel appends the Paladin rows reported by PlanLevelUp.
            plan["actors"]["rider"]["levels"] = build.Levels.DeepClone();
            var original = build.ClassFor;
            try
            {
                build.ClassFor = _ => horseCompanion.PaladinClass;
                for (var level = 2; level <= PaladinCeiling; level++)
                {
                    BondAfterHire(game, graph, rider, level - 1);
                    PlanChoices(build, step, level);
                    var progress = rider.Descriptor.Progression;
                    var threshold = BlueprintRoot.Instance.Progression.XPTable.GetBonus(level);
                    var before = progress.Experience;
                    var commits = new JArray();
                    var row = new JObject { ["from"] = before, ["threshold"] = threshold,
                        ["rate"] = game.Player.ExperienceRatePercent, ["petLevels"] = commits };
                    advancement.Add(row);
                    if (game.Player.ExperienceRatePercent != 100 || before >= threshold)
                        throw new InvalidOperationException("Unexpected starting XP or rate");
                    progress.GainExperience(threshold - before, false);
                    if (progress.Experience != threshold) throw new InvalidOperationException("Paladin XP threshold missed");
                    BondAfterHire(game, graph, rider, level - 1);
                    try { build.CommitOwnLevel(rider.Descriptor); }
                    catch
                    {
                        row["incomplete"] = build.InProgressLevel;
                        throw;
                    }
                    yield return null;
                    yield return PlanWait(() =>
                    {
                        // Native may advance HD synchronously before handing off to the manual
                        // controller. Record the handoff before the first manual commit, or
                        // when the pet settles without one. A missing commit is then detectable.
                        var hd = horse.Descriptor.Progression.CharacterLevel;
                        var settled = ChallengePetSettled(rider, horse, commits);
                        if (row["readyHd"] == null && (settled || commits.Count != 0)) row["readyHd"] = hd;
                        return settled;
                    }, 30, "the mixed-class companion");
                    BondAfterHire(game, graph, rider, level);
                    row["settled"] = BondAfterState(game, graph, rider, horse);
                }
                yield return PlanFrames(30);
                var again = new JArray();
                result["secondCommits"] = again;
                yield return PlanWait(() => ChallengePetSettled(rider, horse, again), 30, "a second settlement");
                result["second"] = BondAfterState(game, graph, rider, horse);
            }
            finally { build.ClassFor = original; }
        }

        // As for Banner, return the AI lease on the hire before changing the roster. Keep the
        // other members leased. PlanFlatten checks live custody on both sides of every wait.
        private IEnumerator PlanBench(Game game, CavalierClassGraph graph, JObject step, UnitEntityData rider, JObject result)
        {
            var horse = BondAfterHire(game, graph, rider, 8);
            if ((string)step["id"] != "roster" || !PlanIdle() || !PlanControlsSettled() || !rider.Descriptor.State.CanRemoveFromParty ||
                game.Player.RemoteCompanions.Any(u => u.UniqueId == rider.UniqueId))
                throw new InvalidOperationException("The hire cannot leave the party");
            var player = game.Player;
            var party = player.PartyCharacters.Select(c => c.Value).ToArray();
            var remote = player.RemoteCompanions.Select(c => c.Value).ToArray();
            result["before"] = BondAfterState(game, graph, rider, horse);
            PlanLease(planUnits.Values.Where(u => u != rider && u != horse).ToArray());
            PlanLive();
            var returned = false;
            try {
                player.RemoveCompanion(rider);
                yield return PlanFrames(5);
                result["away"] = BondAfterState(game, graph, rider, horse);
                if (!player.PartyCharacters.Select(c => c.Value).SequenceEqual(party.Where(u => u != rider)) ||
                    !player.RemoteCompanions.Select(c => c.Value).SequenceEqual(remote.Concat(new[] { rider })) ||
                    rider.IsInGame || horse.IsInGame || rider.Destroyed || horse.Destroyed || rider.ShouldBeDestroyed || horse.ShouldBeDestroyed ||
                    !ReferenceEquals(rider.Descriptor.Pet, horse) || !ReferenceEquals(horse.Descriptor.Master.Value, rider) || !PlanPeace(game))
                    throw new InvalidOperationException("The benched pair or the rest of the roster changed");
                PlanLive();
                player.AddCompanion(rider);
                PlanLive();
                if (!player.PartyCharacters.Select(c => c.Value).SequenceEqual(party) || !ReferenceEquals(rider.Descriptor.Pet, horse))
                    throw new InvalidOperationException("The hire did not rejoin with the original Horse");
                rider.IsInGame = true;
                returned = true;
            }
            finally {
                // A fault while he is away. He is put back only while the run may still change the game, else the return is
                // held, recorded and fails. The run has failed either way, and the record says where he was left.
                if (!returned) {
                    result["leftBenched"] = true;
                    ReturnWhenClear("Benched hire", () => {
                        if (rider.Destroyed || rider.ShouldBeDestroyed) return;
                        // Its own fault is recorded beside the first one and never replaces it.
                        try {
                            if (player.RemoteCompanions.Any(u => u.UniqueId == rider.UniqueId)) player.AddCompanion(rider);
                            if (player.PartyCharacters.Any(u => u.UniqueId == rider.UniqueId)) rider.IsInGame = true;
                            result["leftBenched"] = !rider.IsInGame || player.RemoteCompanions.Any(u => u.UniqueId == rider.UniqueId);
                        }
                        catch (Exception error) { coldFailures.Add("Benched hire: " + error); }
                    });
                }
            }
            yield return PlanFrames(5);
            // The lease refuses a unit with an order, so nothing may pass between the quiet moment and it.
            yield return PlanWait(() => rider.IsInGame && horse.IsInGame && rider.View != null && horse.View != null && PlanIdle(), 20, "the returning hire and Horse");
            BondAfterHire(game, graph, rider, 8);
            if (!player.PartyCharacters.Select(c => c.Value).SequenceEqual(party) || !player.RemoteCompanions.Select(c => c.Value).SequenceEqual(remote))
                throw new InvalidOperationException("The party did not return intact");
            PlanLease(planUnits.Values.ToArray());
            result["returned"] = BondAfterState(game, graph, rider, horse);
        }
    }
}
