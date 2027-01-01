using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using Pathfinding;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // The "crowd" of a measured window: so many of the game's own bandits beside the plan's one or two hostiles, swords and bows in turn, with their own minds, on that hostile's side. They come before the first
    // measured frame and are gone after the last one, whatever happened in between. They give no experience and can hardly die. What they do is told apart from the plan's own events.
    internal sealed partial class RuntimeAutomationHost
    {
        private static readonly string[] CrowdPeople = { "b191e1a8f45ab2e438865988f48ab399", "b22d7ef2f4e98324582f632edc1e0aec" };
        private const string CrowdGroup = "KMC_MeasuredCrowd";

        private List<UnitEntityData> PlanCrowd(Game game, int count)
        {
            var foe = fixtureTargets?.Target; if (foe == null || !foe.IsInCombat) throw new InvalidOperationException("A crowd joins a fight, and there is none");
            var around = fixturePair[0].Position; var crowd = new List<UnitEntityData>();
            try
            {
                for (var i = 0; i < count; i++)
                {
                    var angle = 2f * Mathf.PI * i / count; var far = i % 2 == 0 ? 5f : 8f;
                    var node = ObstacleAnalyzer.GetNearestNode(around + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * far); if (node.node == null) throw new InvalidOperationException("No ground for the crowd");
                    var unit = game.EntityCreator.SpawnUnit(PlanBlueprint<BlueprintUnit>(CrowdPeople[i % 2]), node.clampedPosition, Quaternion.identity, game.State.LoadedAreaState.MainState); crowd.Add(unit); game.EntityCreator.Tick();
                    if (!unit.IsInState || unit.View == null) throw new InvalidOperationException("One of the crowd did not come");
                    unit.GiveExperienceOnDeath = false; unit.Stats.HitPoints.BaseValue = 3000; unit.GroupId = CrowdGroup; unit.Descriptor.SwitchFactions(foe.Faction, true); unit.JoinCombat();
                }
                return crowd;
            }
            catch { PlanCrowdLeaves(game, crowd); throw; }
        }

        private static bool PlanCrowdLeaves(Game game, List<UnitEntityData> crowd)
        {
            // One that cannot be stopped, or not destroyed at the first try, keeps none of the others here.
            foreach (var unit in crowd) { try { unit.Commands.InterruptAll(); } catch (Exception) { } try { unit.Destroy(); } catch (Exception) { } }
            game.EntityDestroyer.Tick(); return crowd.All(unit => !unit.IsInState && !game.State.Units.Contains(unit));
        }

        private static JObject PlanCrowdTold(List<UnitEntityData> crowd, HashSet<string> struck) => new JObject
        {
            ["count"] = crowd.Count, ["fighting"] = crowd.Count(unit => unit.IsInState && unit.IsInCombat && unit.Descriptor.State.IsConscious), ["struck"] = struck.Count
        };

        // Who of them has a blow or a shot of theirs under way in this frame.
        private static void PlanCrowdLook(List<UnitEntityData> crowd, HashSet<string> struck)
        {
            foreach (var unit in crowd) if (unit.Commands.Raw.Any(order => order is Kingmaker.UnitLogic.Commands.UnitAttack && order.IsStarted)) struck.Add(unit.UniqueId);
        }
    }
}
