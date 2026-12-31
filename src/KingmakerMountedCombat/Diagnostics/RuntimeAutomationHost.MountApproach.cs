using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // The traced mount step of the native plan engine: one ordinary Mount order whose rider or mount may change its size on the way. What happened is recorded
    // and judged by the plan's reader; the step itself accepts a mounted pair and a refusal alike, so a failed order keeps its whole trace.
    //   fades + of + left: the unit's timed effect runs out by itself; the click waits until no more than so many seconds are left of it.
    //   loses + of: the plan itself takes the effect away once the rider has walked half a metre (no evidence of an effect that ends by itself).
    internal sealed partial class RuntimeAutomationHost
    {
        private IEnumerator PlanTracedMount(UnitEntityData rider, JObject step, JObject result)
        {
            var mount = rider.Descriptor.Pet;
            var holder = step["of"] == null ? null : PlanUnit(step["of"]);
            var fades = step["fades"] == null ? null : PlanBlueprint<BlueprintBuff>(step["fades"]);
            var loses = step["loses"] == null ? null : PlanBlueprint<BlueprintUnitFact>(step["loses"]);
            yield return PlanReady(rider, false);
            yield return PlanWait(() => mount.Commands.Empty, 20, "an idle companion");
            Buff timer = null;
            if (fades != null)
            {
                timer = holder.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(buff => ReferenceEquals(buff.Blueprint, fades));
                if (timer == null || timer.IsPermanent) throw new InvalidOperationException("Nothing of " + fades.name + " runs out");
                if (step["left"] != null) yield return PlanWait(() => timer.TimeLeft.TotalSeconds <= (double)step["left"], 120, "the last seconds of " + fades.name);
                if (!holder.Descriptor.HasFact(fades)) throw new InvalidOperationException(fades.name + " was over before the click");
            }
            if (loses != null && !holder.Descriptor.HasFact(loses)) throw new InvalidOperationException("Nobody holds " + loses.name);
            var earlier = nativeControls.LastDispatchRefusal;
            var before = ChallengeControlCounters();
            var from = rider.Position;
            var facts = planDocument["steps"].Where(row => row["fact"] != null).Select(row => PlanBlueprint<BlueprintUnitFact>(row["fact"]).AssetGuid);
            MountApproachTrace trace = null;
            var until = 0;
            yield return MountApproachTrace.Watch(() => trace = new MountApproachTrace(nativeControls, rider, mount, facts, () => PlanMounted(rider)), () =>
            {
                result["trace"] = trace.Rows;
                trace.Row("click", null);
                if (!Sprint5Fixture.Click(nativeControls, rider, nativeControls.MountAbility, mount)) throw new InvalidOperationException("The native mount click was refused");
            }, () => trace.Order != null,
            // In turns: the route of a player who points at the companion, not the one to wherever the mouse lies.
            () => PlanOwnPath(trace.Order, result), () =>
            {
                trace.Frame();
                if (loses != null && result["removed"] == null && !trace.Order.IsStarted && !trace.Order.IsFinished && BannerDistance(rider.Position, from) >= .5f)
                {
                    // The last moment with the effect, whatever the thinning of ordinary frames left out before it.
                    trace.Row("held", trace.Order);
                    result["removed"] = new JObject { ["f"] = Time.frameCount, ["injected"] = true };
                    holder.Descriptor.RemoveFact(loses);
                    trace.Row("removed", trace.Order);
                }
                if (!trace.Settled || !rider.Commands.Empty || !mount.Commands.Empty || nativeControls.HasUnsettledRelationshipTransition) return false;
                until = Time.frameCount + 10;
                return true;
            }, () => { trace.Frame(); return Time.frameCount >= until; }, () => trace.Row("settled", trace.Order), () =>
            {
                var refusal = nativeControls.LastDispatchRefusal;
                var after = ChallengeControlCounters();
                result["orders"] = trace.Orders;
                result["dropped"] = trace.Dropped;
                result["order"] = trace.Order == null ? null : new JObject { ["id"] = CavalierPlanTrace.Id(trace.Order), ["result"] = trace.Order.Result.ToString(), ["started"] = trace.Order.IsStarted,
                    ["acted"] = trace.Order.IsActed, ["finished"] = trace.Order.IsFinished, ["over"] = trace.Settled, ["admitted"] = trace.Admitted };
                result["refusal"] = ReferenceEquals(refusal, earlier) ? null : MountApproachTrace.Describe(refusal);
                if (result["refusal"].Type != JTokenType.Null) result["refusal"]["own"] = ReferenceEquals(refusal, trace.Refusal);
                result["counted"] = new JObject(after.Properties().Select(value => new JProperty(value.Name, (long)value.Value - (long)before[value.Name])));
                result["mounted"] = PlanMounted(rider);
            }, PlanWait);
            result["orderActed"] = (bool)result["order"]["acted"];
            var owner = PlanMounted(rider) ? relationship.World.Registry.FindActive(rider) : null;
            if (owner == null) yield break;
            result["pair"] = new JObject { ["id"] = owner.Id.ToString("D"), ["generation"] = owner.Generation, ["rider"] = owner.Rider.UniqueId, ["mount"] = owner.Mount.UniqueId };
            planPairs[rider.UniqueId] = owner.Id.ToString("D");
        }
    }
}
