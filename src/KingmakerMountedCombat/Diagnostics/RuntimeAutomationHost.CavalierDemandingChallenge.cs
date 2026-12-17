using System;
using System.Collections;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        private IEnumerator ChallengeWithoutReadySwift(UnitEntityData rider, UnitEntityData target, CavalierClassGraph graph, JObject threshold)
        {
            fixtureAdmission.AssertLive();
            var mark = CavalierChallengeService.Current.SourceOf(rider.UniqueId) as Buff;
            if (mark == null || !ReferenceEquals(mark.Owner.Unit, target) || !ReferenceEquals(mark.MaybeContext?.MaybeCaster, rider))
                throw new InvalidOperationException("L11 paid mark missing");
            mark.Remove();
            while (target.Descriptor.Buffs.Enumerable.Contains(mark) || !rider.Commands.Empty) yield return null;

            var ability = rider.Descriptor.Abilities.GetAbility(graph.ChallengeAbility).Data;
            var wrapper = new TargetWrapper(target);
            var command = new UnitUseAbility(ability, wrapper);
            var before = ObserveChallenge(rider.Descriptor, graph);
            var row = new JObject { ["actor"] = rider.UniqueId, ["target"] = target.UniqueId, ["command"] = RuntimeHelpers.GetHashCode(command),
                ["before"] = before, ["swiftBefore"] = rider.CombatState.Cooldown.SwiftAction, ["available"] = ability.IsAvailable,
                ["canTarget"] = ability.CanTarget(wrapper), ["visible"] = target.IsVisibleForPlayer, ["issuedFrame"] = Time.frameCount };
            threshold["spentSwift"] = row;
            if (!rider.IsInCombat || (float)row["swiftBefore"] <= 0 || !(bool)row["available"] || !(bool)row["canTarget"] ||
                !(bool)row["visible"] || (int)before["marks"] != 0 || (int)before["resourceLeft"] != 3)
                throw new InvalidOperationException("Need spent swift, legal foe and 3 uses");
            using (var act = new ChallengeActObservation(command))
            using (var debit = new CavalierChallengeDebitObservation(command, graph.ChallengeResource))
            {
                row["events"] = act.Acts; row["debits"] = debit.Boundaries; row["observerErrors"] = debit.Errors;
                rider.Commands.Run(command);
                row["bound"] = ReferenceEquals(command.Executor, rider) && ReferenceEquals(command.Target?.Unit, target) &&
                    ReferenceEquals(command.Spell, ability);
                row["nativeCooldown"] = rider.CombatState.HasCooldownForCommand(command);
                row["interruptAtIssue"] = command.ShouldBeInterrupted;
                if (!(bool)row["bound"] || !(bool)row["nativeCooldown"] || !(bool)row["interruptAtIssue"])
                    throw new InvalidOperationException("L11 command binding mismatch");
                while (!command.IsFinished || rider.Commands.Raw.Contains(command)) yield return null;
                row["acted"] = command.IsActed;
                row["finished"] = command.IsFinished;
                row["finishedFrame"] = Time.frameCount;
                row["swiftAfter"] = rider.CombatState.Cooldown.SwiftAction;
                row["after"] = ObserveChallenge(rider.Descriptor, graph);
                if (command.IsActed || act.Acts.Count != 0 || debit.Boundaries.Count != 0 || debit.Errors.Count != 0 ||
                    !JToken.DeepEquals(before, row["after"]) || (float)row["swiftAfter"] <= 0 || (float)row["swiftAfter"] > (float)row["swiftBefore"])
                    throw new InvalidOperationException("Swift refusal or budget mismatch");
            }
            // The normal cast waits for native readiness and restores a paid mark for all eight threshold rolls.
            var ready = ChallengeSecondCast(rider, target, graph, row, 3, 0);
            try { while (ready.MoveNext()) yield return null; }
            finally { (ready as IDisposable)?.Dispose(); }
        }

        private IEnumerator ChallengeThreshold(CavalierClassGraph graph)
        {
            var source = fixtureAdmission.Rider;
            var target = fixtureTargets.Target;
            var pet = fixtureAdmission.Horse;
            var main = Game.Instance.Player.MainCharacter.Value;
            var level = fixtureAdmission.LevelGoal;
            var demanding = source.Descriptor.Progression.Features.HasFact(graph.DemandingChallenge);
            if (demanding != (level == 12)) throw new InvalidOperationException("Demanding threshold mismatch");
            var evidence = new JObject { ["level"] = level, ["demanding"] = demanding, ["markBlueprint"] = graph.ChallengeMark.AssetGuid,
                ["source"] = source.UniqueId, ["target"] = target.UniqueId, ["attacks"] = challengeAttacks };
            fixtureEvidence["threshold"] = evidence;
            if (level == 11)
            {
                var control = ChallengeWithoutReadySwift(source, target, graph, evidence);
                try { while (control.MoveNext()) yield return null; }
                finally { (control as IDisposable)?.Dispose(); }
            }
            var sources = new[] { source };
            var penalty = demanding ? -2 : 0;
            IEnumerator Run(string label, UnitEntityData actor, int damage, int armor)
            {
                var action = ChallengeWeaponCase(label, actor, target, graph, damage, armor, false, sources);
                try { while (action.MoveNext()) yield return null; }
                finally { (action as IDisposable)?.Dispose(); }
                var roll = challengeAttacks.Last["rolls"][0];
                var states = roll["sourceThreat"] as JArray;
                if (states?.Count != 1 || (string)states[0]["markedTarget"] != target.UniqueId ||
                    (string)states[0]["id"] != source.UniqueId || (int)states[0]["level"] != level ||
                    !(bool)states[0]["enemy"] || !(bool)states[0]["capabilityKnown"] || (bool)states[0]["demanding"] != demanding)
                    throw new InvalidOperationException("AC lost marked source for " + label);
                var state=states[0];
                if (label == "incapacitated-pet" ? (bool)state["conscious"] :
                    !(bool)state["conscious"] || !(bool)state["canAttack"] || (bool)state["engaged"] != (label != "distant-pet"))
                    throw new InvalidOperationException("AC eligibility mismatch for " + label);
                if (armor != 0 && ((string)roll["acBonuses"][0]["source"] != graph.ChallengeMark.AssetGuid ||
                    (string)roll["acBonuses"][0]["caster"] != source.UniqueId))
                    throw new InvalidOperationException("Wrong Demanding source");
            }

            // Native melee approaches first. Each later roll measures that same source's current
            // engagement, level and consciousness inside the actual AC event owned by the weapon roll.
            foreach (var action in new[] { Run("own-mark", source, level, 0), Run("near-ordinary", main, 0, penalty), Run("near-pet", pet, 0, penalty) })
            {
                try { while (action.MoveNext()) yield return null; }
                finally { (action as IDisposable)?.Dispose(); }
            }
            var destination = ChallengeTargetPoint(target, source);
            fixtureAdmission.AssertLive();
            var departure = source.Position;
            var move = new UnitMoveTo(destination, .25f) { CreatedByPlayer = true };
            source.Commands.Run(move);
            while (!move.IsFinished || !source.Commands.Empty || source.CombatState.IsEngage(target)) yield return null;
            evidence["move"] = new JObject { ["command"] = RuntimeHelpers.GetHashCode(move), ["actor"] = source.UniqueId,
                ["displacement"] = Vector3.Distance(source.Position, departure), ["distance"] = Vector3.Distance(source.Position,target.Position),
                ["finished"] = move.IsFinished, ["engaged"] = source.CombatState.IsEngage(target) };
            if (Vector3.Distance(source.Position, departure) < 3f) throw new InvalidOperationException("Move still within reach");
            foreach (var action in new[] { Run("distant-pet", pet, 0, 0), Run("reengage-own", source, level, 0), Run("reengaged-pet", pet, 0, penalty) })
            {
                try { while (action.MoveNext()) yield return null; }
                finally { (action as IDisposable)?.Dispose(); }
            }
            // Only the run-owned, native-built rider may receive this labelled native damage rule.
            // Preserve the current difficulty. Refuse before damage if no nonfatal interval exists.
            fixtureAdmission.AssertLive();
            var difficulty = Game.Instance.Player.Difficulty.DamageToParty;
            var death = source.Stats.HitPoints.ModifiedValue + source.Stats.Constitution.ModifiedValue;
            var temp = source.Stats.TemporaryHitPoints.ModifiedValue;
            if (!source.Descriptor.State.IsConscious || source.Descriptor.State.Immortality || !source.Descriptor.State.AllowDyingCondition ||
                !source.IsInCombat || !target.IsEnemy(source) || difficulty <= 0 || float.IsNaN(difficulty) || float.IsInfinity(difficulty))
                throw new InvalidOperationException("No safe incapacity window");
            var amount = checked((int)Math.Ceiling((source.HPLeft + temp + 1d) / difficulty));
            if (amount <= 0 || source.Damage + amount * difficulty - temp >= death)
                throw new InvalidOperationException("Unsafe lethal damage");
            evidence["beforeDamage"] = ChallengeLifeState(source);
            evidence["difficulty"] = difficulty;
            evidence["deathThreshold"] = death;
            var injury = Rulebook.Trigger(new RuleDealDamage(target, source,
                new DamageBundle(new DirectDamage(new DiceFormula(0, DiceType.Zero), amount))));
            evidence["damage"] = injury.Damage;
            if (injury.IsFake || injury.DamageBeforeDifficulty != amount || source.Damage >= death)
                throw new InvalidOperationException("Nonfatal interval missed");
            while (source.Descriptor.State.IsConscious) yield return null;
            evidence["incapacitated"] = ChallengeLifeState(source);
            if (source.Descriptor.State.IsDead) throw new InvalidOperationException("Incapacity killed source");
            var disabled = Run("incapacitated-pet", pet, 0, 0);
            try { while (disabled.MoveNext()) yield return null; }
            finally { (disabled as IDisposable)?.Dispose(); }
            Rulebook.Trigger(new RuleHealDamage(main, source, source.Damage + 5));
            while (!source.Descriptor.State.IsConscious || !source.CombatState.IsEngage(target)) yield return null;
            evidence["recovered"] = ChallengeLifeState(source);
            var recovered = Run("recovered-pet", pet, 0, penalty);
            try { while (recovered.MoveNext()) yield return null; }
            finally { (recovered as IDisposable)?.Dispose(); }
        }
    }
}
