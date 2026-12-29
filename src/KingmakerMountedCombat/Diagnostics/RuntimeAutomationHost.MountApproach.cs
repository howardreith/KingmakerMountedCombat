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
            using (var trace = new MountApproachTrace(nativeControls, rider, mount, facts, () => PlanMounted(rider)))
            {
                result["trace"] = trace.Rows;
                try
                {
                    trace.Row("click", null);
                    if (!Sprint5Fixture.Click(nativeControls, rider, nativeControls.MountAbility, mount)) throw new InvalidOperationException("The native mount click was refused");
                    yield return PlanWait(() => trace.Order != null, 5, "the mount order");
                    // In turns: the route of a player who points at the companion, not the one to wherever the mouse lies.
                    PlanOwnPath(trace.Order, result);
                    yield return PlanWait(() =>
                    {
                        trace.Frame();
                        if (loses != null && result["removed"] == null && !trace.Order.IsStarted && BannerDistance(rider.Position, from) >= .5f)
                        {
                            result["removed"] = new JObject { ["f"] = Time.frameCount, ["injected"] = true };
                            holder.Descriptor.RemoveFact(loses);
                            trace.Row("removed", trace.Order);
                        }
                        return trace.Order.IsFinished && rider.Commands.Empty && mount.Commands.Empty && !nativeControls.HasUnsettledRelationshipTransition;
                    }, 40, "the end of the mount order");
                    var until = Time.frameCount + 10;
                    yield return PlanWait(() => { trace.Frame(); return Time.frameCount >= until; }, 20, "the frames after the mount order");
                    trace.Row("settled", trace.Order);
                }
                finally
                {
                    var refusal = nativeControls.LastDispatchRefusal;
                    var after = ChallengeControlCounters();
                    result["orders"] = trace.Orders;
                    result["dropped"] = trace.Dropped;
                    result["order"] = trace.Order == null ? null : new JObject { ["id"] = CavalierPlanTrace.Id(trace.Order), ["result"] = trace.Order.Result.ToString(),
                        ["started"] = trace.Order.IsStarted, ["acted"] = trace.Order.IsActed, ["finished"] = trace.Order.IsFinished };
                    result["refusal"] = ReferenceEquals(refusal, earlier) ? null : new JObject { ["kind"] = refusal.Kind.ToString(), ["caster"] = refusal.CasterId, ["target"] = refusal.TargetId, ["reason"] = refusal.Reason };
                    result["counted"] = new JObject(after.Properties().Select(value => new JProperty(value.Name, (long)value.Value - (long)before[value.Name])));
                    result["mounted"] = PlanMounted(rider);
                }
            }
            result["orderActed"] = (bool)result["order"]["acted"];
            var owner = PlanMounted(rider) ? relationship.World.Registry.FindActive(rider) : null;
            if (owner == null) yield break;
            result["pair"] = new JObject { ["id"] = owner.Id.ToString("D"), ["generation"] = owner.Generation, ["rider"] = owner.Rider.UniqueId, ["mount"] = owner.Mount.UniqueId };
            planPair = owner.Id.ToString("D");
        }
    }
}
