using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Domain
{
    // Cavalier Sprint 02A: the Challenge service core (C# 5 syntax, free of game types, so the focused gate compiles this exact file).
    // Active marks are keyed to the individual caster (one active target per caster); several casters may mark the same target
    // independently. The native adapters (ability delivery, rule handlers, lifetime events) call into this ledger with identities they
    // resolve from the incoming event; the ledger never spends, refunds or synthesizes an action or a use (the engine owns them).
    internal sealed class CavalierChallengeLedger
    {
        internal enum CloseReason { TargetUnconscious, TargetDead, CombatEnded, Invalidated, CasterRemoved }

        private readonly Dictionary<string, string> marks = new Dictionary<string, string>(StringComparer.Ordinal);

        // Narrow hook for later orders (close reason, kill attribution): raised once per closed mark with caster, target and reason.
        internal event Action<string, string, CloseReason> Closed;

        internal int Count { get { return marks.Count; } }

        // C02A-1: a mark starts only if the rules accept it; a refusal leaves every mark unchanged (and the adapter does not spend).
        internal CavalierChallengeRules.ChallengeRefusal TryBegin(string caster, string target, int usesLeft, bool swiftAvailable, bool targetHostile,
            bool targetVisible, bool targetConscious)
        {
            if (string.IsNullOrEmpty(caster) || string.IsNullOrEmpty(target)) return CavalierChallengeRules.ChallengeRefusal.TargetNotHostile;
            var refusal = CavalierChallengeRules.Evaluate(usesLeft, swiftAvailable, string.Equals(caster, target, StringComparison.Ordinal),
                targetHostile, targetVisible, targetConscious, marks.ContainsKey(caster));
            if (refusal == CavalierChallengeRules.ChallengeRefusal.None) marks[caster] = target;
            return refusal;
        }

        internal string MarkOf(string caster)
        {
            string target;
            return caster != null && marks.TryGetValue(caster, out target) ? target : null;
        }

        internal bool IsMarkOf(string caster, string target)
        {
            return target != null && string.Equals(MarkOf(caster), target, StringComparison.Ordinal);
        }

        internal IList<string> SourcesOn(string target)
        {
            return marks.Where(pair => string.Equals(pair.Value, target, StringComparison.Ordinal)).Select(pair => pair.Key).OrderBy(id => id, StringComparer.Ordinal).ToList();
        }

        // Closes only this caster's mark (another caster's mark on the same target stays).
        internal bool Close(string caster, CloseReason reason)
        {
            string target;
            if (caster == null || !marks.TryGetValue(caster, out target)) return false;
            marks.Remove(caster);
            var closed = Closed;
            if (closed != null) closed(caster, target, reason);
            return true;
        }

        // The target fell unconscious, died or became invalid: every caster's mark on it closes, each reported separately.
        internal int CloseTarget(string target, CloseReason reason)
        {
            var sources = SourcesOn(target);
            foreach (var caster in sources) Close(caster, reason);
            return sources.Count;
        }

        // Combat ended: every mark closes.
        internal int CloseAll(CloseReason reason)
        {
            var casters = marks.Keys.OrderBy(id => id, StringComparer.Ordinal).ToList();
            foreach (var caster in casters) Close(caster, reason);
            return casters.Count;
        }

        // C02A-2: the attacker's own melee (incl. an eligible melee attack of opportunity) against its own mark.
        internal int DamageBonus(string attacker, string target, int attackerCavalierLevel, bool melee, bool area, bool petAttack)
        {
            return CavalierChallengeRules.DamageBonusFor(attackerCavalierLevel, MarkOf(attacker) != null, IsMarkOf(attacker, target), melee, area, petAttack);
        }

        // C02A-2: the caster's -2 AC against every attacker except its own mark, while its mark is active.
        internal int CasterArmorPenalty(string caster, string attacker)
        {
            var mark = MarkOf(caster);
            return CavalierChallengeRules.CasterArmorPenaltyAgainst(mark != null, mark != null && string.Equals(mark, attacker, StringComparison.Ordinal));
        }

        // C02A-3: the target's penalty against this attacker: the qualifying sources are the casters marking this target whose
        // Cavalier level is at least 12 and who actually threaten it now, excluding the attacker itself (exempt only from its own
        // effect); capped at one penalty. The adapter supplies level and current threat from the game.
        internal int DemandingPenalty(string target, string attacker, Func<string, int> cavalierLevelOf, Func<string, string, bool> threatens)
        {
            var qualifying = SourcesOn(target).Count(source => !string.Equals(source, attacker, StringComparison.Ordinal) &&
                CavalierChallengeRules.HasDemandingChallenge(cavalierLevelOf(source)) && threatens(source, target));
            return CavalierChallengeRules.DemandingPenaltyFor(qualifying);
        }
    }
}
