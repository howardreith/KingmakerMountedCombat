using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier Sprint 03B Banner charge (lab-only; scenario cavalier-banner-charge, runs cav03-banner-charge-01/02). The Sprint 02
    // strike path, unchanged: the foundation owner levelled to 6 through the real level-up path (its own Banner arrives at 5), mounted
    // on its Horse, casts Challenge and makes a real native mounted charge with Pounce (the paid mark removed first, as in
    // cavalier-strike-pounce), so the charge attack is followed by the full attack's follow-up attacks. The ordinary main character,
    // inside the owner's Banner, then makes a real native stock charge (one declared lease command). No cancelled charge is driven: the
    // stock ChargeAbility (AbilityCustomCharge) is an engage-unit ability, so UnitUseAbility.IsInterruptible is false while it runs and
    // UnitCommands.InterruptAll skips it (the reason MountedChargeAbilityLogic keeps IsEngageUnit false); a cancelled mod-owned paired
    // charge under the Banner is deferred (the Sprint 02 cavalier-strike-stop route needs its own run). Every attack roll by the observed units is
    // recorded at the native rule's DidTrigger (temporary modifiers still applied): the stock charge modifier (the native charge buff's
    // attack modifier), the Cavalier's Charge term (the native bonus source of the Charge feature), the Banner's morale modifiers
    // (source effect, caster, value), every morale modifier, the attacker's Banner effects and listeners, and its charge armour. The
    // reader attributes the three terms separately. Cleanup: no Banner-sourced stat modifier, no charge buff and exactly one Banner
    // listener per effect remain on any observed unit. After the fixture's own native dismount the same rider, Horse and main character
    // are observed once more as a Banner phase (membership, areas, census, listeners, saves and charge rolls) before completion.
    internal sealed partial class RuntimeAutomationHost
    {
        private readonly JObject bannerCharge = new JObject();

        private sealed class BannerChargeRolls : IGlobalRulebookHandler<RuleAttackRoll>, IDisposable
        {
            private readonly CavalierClassGraph graph;
            private readonly UnitEntityData[] actors;
            private readonly List<string> errors;
            private readonly IDisposable subscription;
            internal readonly JArray Rows = new JArray();
            internal string Part = "cavalier";

            internal BannerChargeRolls(CavalierClassGraph graph, UnitEntityData[] actors, List<string> errors)
            {
                this.graph = graph;
                this.actors = actors;
                this.errors = errors;
                subscription = EventBus.Subscribe(this);
            }

            public void Dispose() => subscription.Dispose();
            public void OnEventAboutToTrigger(RuleAttackRoll roll) { }

            public void OnEventDidTrigger(RuleAttackRoll roll)
            {
                if (!actors.Contains(roll.Initiator)) return;
                try
                {
                    if (Rows.Count >= 24) throw new InvalidOperationException("Banner charge roll bound");
                    Rows.Add(BannerChargeRow(graph, roll, Part));
                }
                catch (Exception e) { errors.Add(e.ToString()); }
            }
        }

        // One observed native attack roll, with its terms identified by their native sources (never by their values).
        private static JObject BannerChargeRow(CavalierClassGraph graph, RuleAttackRoll roll, string part)
        {
            var actor = roll.Initiator;
            var weapon = roll.RuleAttackWithWeapon;
            var extra = actor.Stats.AdditionalAttackBonus.Modifiers.ToArray();
            var stockBuff = StrikeBuff(actor); // the native stock charge buff instance (its owned read), compared by identity below
            var sources = roll.AttackBonusRule?.BonusSources;
            return new JObject {
                ["part"] = part, ["frame"] = Time.frameCount, ["actor"] = actor.UniqueId, ["target"] = roll.Target?.UniqueId,
                ["roll"] = StrikeId(roll), ["attack"] = StrikeId(weapon), ["charge"] = weapon != null && weapon.IsCharge,
                ["opportunity"] = weapon != null && weapon.IsAttackOfOpportunity, ["d20"] = (int)roll.Roll, ["hit"] = roll.IsHit,
                ["attackBonus"] = roll.AttackBonus, ["calculation"] = NativeAttackBonusEvidence.Capture(roll),
                ["stock"] = new JArray(extra.Where(m => stockBuff != null && ReferenceEquals(m.Source, stockBuff)).Select(m => (object)m.ModValue).ToArray()),
                ["cavalier"] = new JArray(sources == null ? new object[0] :
                    sources.Where(b => ReferenceEquals(b.Source?.Blueprint, graph.Charge)).Select(b => (object)b.Bonus).ToArray()),
                ["banner"] = new JArray(extra.Where(m => ReferenceEquals(m.Source?.Blueprint, graph.BannerEffect)).Select(m => new JObject {
                    ["value"] = m.ModValue, ["descriptor"] = m.ModDescriptor.ToString(), ["caster"] = (m.Source as Buff)?.Context?.MaybeCaster?.UniqueId,
                    ["component"] = m.SourceComponent })),
                ["morale"] = new JArray(extra.Where(m => m.ModDescriptor == ModifierDescriptor.Morale).Select(m => new JObject {
                    ["value"] = m.ModValue, ["source"] = m.Source?.Blueprint?.AssetGuid, ["banner"] = ReferenceEquals(m.Source?.Blueprint, graph.BannerEffect) })),
                ["effects"] = BannerEffectRows(actor, graph), ["listeners"] = BannerListeners(actor),
                ["blind"] = actor.Descriptor.State.HasCondition(UnitCondition.Blindness), ["ac"] = StrikeArmor(actor), ["chargeBuff"] = StrikeId(StrikeBuff(actor)),
                ["bannerStats"] = BannerResidual(actor, graph) };
        }

        // Every stat modifier sourced by a Banner effect on the unit (attack, armour and the three saves); none may outlive a rule.
        private static JArray BannerResidual(UnitEntityData unit, CavalierClassGraph graph) => new JArray(new[] { unit.Stats.AdditionalAttackBonus, unit.Stats.AC,
            unit.Stats.SaveWill, unit.Stats.SaveFortitude, unit.Stats.SaveReflex }.SelectMany(stat => stat.Modifiers
            .Where(m => ReferenceEquals(m.Source?.Blueprint, graph.BannerEffect)).Select(m => (object)(stat.Type + ":" + m.ModDescriptor + ":" + m.ModValue))).ToArray());

        // One observed unit's Banner state relative to the source.
        private static JObject BannerChargeActor(CavalierClassGraph graph, UnitEntityData unit, UnitEntityData source) => new JObject {
            ["id"] = unit.UniqueId, ["frame"] = Time.frameCount, ["range"] = BannerRange(graph, source, unit), ["effects"] = BannerEffectRows(unit, graph),
            ["listeners"] = BannerListeners(unit), ["ac"] = StrikeArmor(unit), ["chargeBuff"] = StrikeId(StrikeBuff(unit)),
            ["bannerStats"] = BannerResidual(unit, graph), ["moraleAttack"] = BannerMorale(unit.Stats.AdditionalAttackBonus),
            ["position"] = BannerVector(unit.Position) };

        private void BannerChargeTick(double started, double limit, string label)
        {
            fixtureStepStarted = elapsedSeconds;
            if (elapsedSeconds - started > limit) throw new InvalidOperationException("Banner charge stalled: " + label);
            if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease())
                throw new InvalidOperationException("The combat memory lease changed: " + fixtureTargets.LastCombatMemoryLeaseFailure);
        }

        // A clear native charge lane for the ordinary ally: a walkable point 7.5 to 9 m from the foe, inside the source's Banner with
        // 2 m to spare and in its line of sight, a straight navmesh trace to the foe and no other body within the lane; the ally is
        // placed there and the native charge must accept the foe from it.
        private JObject BannerChargeLane(UnitEntityData ally, UnitEntityData target, UnitEntityData source, AbilityData ability)
        {
            var limit = CavalierBannerRules.RangeFeet.Feet().Meters;
            var tried = 0;
            foreach (var radius in new[] { 8f, 7.5f, 8.5f, 9f })
                for (var angle = 0; angle < 360; angle += 15)
                {
                    var wanted = target.Position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                    var near = ObstacleAnalyzer.GetNearestNode(wanted);
                    var point = near.clampedPosition;
                    if (near.node == null || !near.node.Walkable || (point - wanted).sqrMagnitude > .09f) continue;
                    if (BannerDistance(point, source.Position) > limit - 2f || !GameHelper.CheckLOS(source.Position, point)) continue;
                    if (ObstacleAnalyzer.TraceAlongNavmesh(point, target.Position) != target.Position) continue;
                    var travel = target.Position - point;
                    travel.y = 0f;
                    var stop = travel.magnitude - target.View.Corpulence - ally.View.Corpulence;
                    if (stop < 4f) continue;
                    var lane = travel.normalized * stop;
                    if (Game.Instance.State.Units.Any(u =>
                    {
                        if (!u.IsInGame || u == ally || u == target || u.View == null) return false;
                        var along = Mathf.Clamp01(Vector3.Dot(u.Position - point, lane) / lane.sqrMagnitude);
                        return ChallengeHorizontalDistance(u.Position, point + lane * along) <= u.View.Corpulence + ally.View.Corpulence + .1f;
                    })) continue;
                    tried++;
                    ally.Position = point;
                    if (!ability.CanTarget(new TargetWrapper(target))) continue;
                    return new JObject { ["point"] = BannerVector(point), ["radius"] = radius, ["angle"] = angle, ["tried"] = tried,
                        ["sourceDistance"] = BannerDistance(point, source.Position), ["targetDistance"] = BannerDistance(point, target.Position) };
                }
            throw new InvalidOperationException("No clear ordinary charge lane inside the Banner");
        }

        // One native stock charge by the ordinary ally as one declared lease command.
        private IEnumerator BannerAllyCharge(CavalierClassGraph graph, UnitEntityData ally, UnitEntityData target, UnitEntityData source,
            BannerChargeRolls rolls, JObject into)
        {
            var started = elapsedSeconds;
            while (!ally.Commands.Empty || ally.AreHandsBusyWithAnimation || ally.CombatState.Cooldown.StandardAction > 0f ||
                ally.CombatState.Cooldown.MoveAction > 0f || StrikeBuff(ally) != null)
            {
                BannerChargeTick(started, 30, "ally ready");
                yield return null;
            }
            fixtureAdmission.AssertLive();
            var ability = ally.Descriptor.Abilities.Enumerable.SingleOrDefault(x => x.Blueprint.AssetGuid == MountedChargeSafetyPolicy.ChargeBlueprintId)?.Data;
            if (ability == null) throw new InvalidOperationException("The ordinary ally has no native charge");
            into["ability"] = ability.Blueprint.AssetGuid;
            into["lane"] = BannerChargeLane(ally, target, source, ability);
            var settle = TacticianFrames(10); while (settle.MoveNext()) yield return null;
            into["before"] = BannerChargeActor(graph, ally, source);
            if (!fixtureTargets.NonPairPartyAiLease.BeginDeclaredMemberCommand(ally))
                throw new InvalidOperationException("The ordinary charge lease could not open: " + fixtureTargets.NonPairPartyAiLease.LastError);
            var command = new UnitUseAbility(ability, new TargetWrapper(target));
            var first = rolls.Rows.Count;
            var start = ally.Position;
            into["click"] = Time.frameCount;
            into["shell"] = StrikeId(command);
            using (var act = new ChallengeActObservation(command))
            {
                into["acts"] = act.Acts;
                ally.Commands.Run(command);
                started = elapsedSeconds;
                do
                {
                    BannerChargeTick(started, 30, "ordinary charge");
                    yield return null;
                }
                while (!command.IsFinished || !ally.Commands.Empty);
                into["terminal"] = Time.frameCount;
                into["result"] = command.Result.ToString();
                into["acted"] = command.IsActed;
            }
            into["travel"] = BannerDistance(start, ally.Position);
            into["rolls"] = new JArray(rolls.Rows.Skip(first).Select(r => (object)(int)r["roll"]).ToArray());
            into["handed"] = StrikeId(StrikeBuff(ally));
            into["terminalAC"] = StrikeArmor(ally);
            if (!fixtureTargets.NonPairPartyAiLease.EndDeclaredMemberCommand(ally))
                throw new InvalidOperationException("The ordinary charge did not settle back into the lease: " + fixtureTargets.NonPairPartyAiLease.LastError);
            // The charge's own attack leaves the foe as the player's manual target, which the native brain keeps attacking even with the
            // member's AI off (charge-01, live): the same native stop as after every single attack of the rules run.
            EndChallengeOrder(ally, target, command, into);
            started = elapsedSeconds;
            while (StrikeBuff(ally) != null)
            {
                // Kept only if the next tick refuses a command: then the evidence names it.
                RecordChallengeWait("ally-expiry", ally);
                BannerChargeTick(started, 30, "ordinary charge expiry");
                yield return null;
            }
            fixtureEvidence.Remove("waiting");
            into["expiry"] = Time.frameCount;
            into["after"] = BannerChargeActor(graph, ally, source);
        }

        private IEnumerator BannerCharge(CavalierClassGraph graph)
        {
            fixtureEvidence["bannerCharge"] = bannerCharge;
            var rider = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
            var main = Game.Instance.Player.MainCharacter.Value;
            var target = fixtureTargets.Target;
            var observed = new[] { rider, horse, main };
            bannerCharge["source"] = BannerFacts(rider, graph);
            if (rider.Descriptor.Progression.GetClassLevel(graph.Class) != fixtureAdmission.LevelGoal || !rider.Descriptor.Progression.Features.HasFact(graph.Banner) ||
                !rider.Descriptor.Buffs.HasFact(graph.BannerAura) || main.Descriptor.Progression.GetClassLevel(graph.Class) != 0)
                throw new InvalidOperationException("The Banner charge source or ordinary ally is not as declared");
            bannerCharge["before"] = new JArray(observed.Select(u => (object)BannerChargeActor(graph, u, rider)).ToArray());
            bannerCharge["areasBefore"] = BannerAreas(graph);
            var errors = new List<string>();
            try
            {
                using (var rolls = new BannerChargeRolls(graph, observed, errors))
                {
                    bannerCharge["rolls"] = rolls.Rows;
                    var order = StrikeOrder(graph);
                    try { while (order.MoveNext()) yield return null; }
                    finally { (order as IDisposable)?.Dispose(); }
                    rolls.Part = "between";
                    bannerCharge["afterCavalier"] = new JArray(observed.Select(u => (object)BannerChargeActor(graph, u, rider)).ToArray());
                    var ally = new JObject();
                    bannerCharge["ally"] = ally;
                    rolls.Part = "ally";
                    var step = BannerAllyCharge(graph, main, target, rider, rolls, ally);
                    try { while (step.MoveNext()) yield return null; }
                    finally { (step as IDisposable)?.Dispose(); }
                    rolls.Part = "after";
                }
                var started = elapsedSeconds;
                while (observed.Any(u => StrikeBuff(u) != null))
                {
                    BannerChargeTick(started, 30, "cleanup");
                    yield return null;
                }
                bannerCharge["cleanup"] = new JArray(observed.Select(u => (object)BannerChargeActor(graph, u, rider)).ToArray());
                bannerCharge["census"] = BannerCensus(graph);
                bannerCharge["areasAfter"] = BannerAreas(graph);
            }
            finally { bannerCharge["errors"] = new JArray(errors.Cast<object>().ToArray()); }
            if (errors.Count != 0) throw new InvalidOperationException("Banner charge observation failed: " + errors[0]);
            fixtureStepStarted = elapsedSeconds;
        }

        // The fixture's native dismount, then one settled Banner phase of the same units with the source on foot.
        private IEnumerator BannerDismounted(Game game, CavalierClassGraph graph)
        {
            var dismount = DismountChallengePair();
            while (dismount.MoveNext()) yield return null;
            var rider = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
            var main = game.Player.MainCharacter.Value;
            var all = new[] { rider, horse, main };
            var rows = new JArray();
            bannerCharge["dismounted"] = rows;
            var probes = BannerSaveKinds.Select(k => BannerProbe(graph, k.Value)).ToArray();
            try
            {
                Func<bool> unpaired = () => relationship.World.Registry.FindOwner(rider) == null && relationship.World.Registry.FindOwner(horse) == null;
                var phase = BannerPhase(game, graph, "dismounted", all, new[] { rider }, main, rider, probes,
                    BannerBlockers(all, BannerSaveBlockers, false, true).Count == 0, BannerBlockers(all, BannerAttackBlockers, true, true).Count == 0, rows, unpaired);
                while (phase.MoveNext()) yield return null;
                var row = (JObject)rows[0];
                row["unpaired"] = unpaired();
            }
            finally { BannerDestroy(probes); }
        }
    }
}
