using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.EntitySystem.Entities;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        // Q12 uses the ordinary Ranger hire and starter equipment of the strike fixture.
        // The foundation owner remains present under AssertLive throughout the comparison.
        private IEnumerator PlanRanger(Game game, CavalierClassGraph graph, JObject actors)
        {
            var spec = planDocument["actors"]?["second"] as JObject;
            if (!fixtureAdmission.CotwComparison || spec == null || spec.Count != 3 ||
                (string)spec["class"] != "Ranger" || (int?)spec["level"] != 4 || (string)spec["mount"] != "Horse" ||
                planDocument["steps"].Any(s => (string)s["do"] == "levelUp" || (string)s["do"] == "retrain" || (string)s["do"] == "equip"))
                throw new InvalidOperationException("Expected the fixed Ranger and starter equipment");
            actors["second"] = strike;
            yield return PrepareStrikeRanger(game);
            fixtureAdmission.AssertRanger();
            var ranger = fixtureAdmission.SecondRider;
            PlanBind("second", ranger);
            PlanBind("secondMount", fixtureAdmission.SecondHorse);
            strike["sheet"] = PlanSheet(ranger, graph);
            strike["companions"] = ObserveCotwPets(game);
        }

        // Ask the loaded mixed-companion prerequisite directly on both native builds and
        // the foundation fighter. Capture the actual owner, rank and AddPet in each case.
        private JObject ObserveCotwPets(Game game)
        {
            fixtureAdmission.AssertRanger();
            var empty = PlanBlueprint<BlueprintFeature>(HorseCompanionBlueprintService.EmptyCompanionGuid);
            var filter = empty.ComponentsArray.OfType<PrerequisiteFeaturesFromList>().Single();
            JObject Pair(string key)
            {
                var unit = planUnits[key].Descriptor;
                var source = unit.Progression.Features.Enumerable.Single(f => f.Get<HorseCompanionAddPet>() != null);
                var row = Sprint8Facts.Owner(horseCompanion, unit);
                row["source"] = source.Blueprint.AssetGuid;
                row["spawned"] = source.Get<HorseCompanionAddPet>().SpawnedPet?.UniqueId;
                row["listings"] = filter.Features.Count(f => ReferenceEquals(f, source.Blueprint));
                row["admitted"] = filter.Check(null, unit, null);
                return row;
            }
            return new JObject {
                ["choice"] = empty.AssetGuid, ["amount"] = filter.Amount,
                ["fighter"] = filter.Check(null, game.Player.MainCharacter.Value.Descriptor, null),
                ["rider"] = Pair("rider"), ["second"] = Pair("second")
            };
        }

        // Reuse the bounded charge surface contract on the live roll's own buff.
        // A loaded assembly alone cannot tell us which graph actually delivered this attack.
        private static JObject ObserveCotwCharge(UnitEntityData actor)
        {
            var buff = StrikeBuff(actor);
            var path = MountedChargeBuffSurface.Read(buff?.Blueprint);
            return new JObject {
                ["surface"] = path.Id, ["root"] = path.Root.AssetGuid, ["instance"] = CavalierPlanTrace.Id(buff),
                ["active"] = buff.Active, ["owner"] = buff.Owner?.Unit?.UniqueId,
                ["armor"] = StrikeArmor(actor), ["children"] = new JArray(path.Children.Select(c => c.AssetGuid)),
                ["stockSources"] = new JArray(actor.Stats.AdditionalAttackBonus.Modifiers
                    .Where(m => ReferenceEquals(m.Source, buff)).Select(m => m.ModValue))
            };
        }
    }
}
