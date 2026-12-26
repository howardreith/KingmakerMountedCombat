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

        private sealed class Mark
        {
            internal readonly string Target;
            internal readonly object Source;
            internal Mark(string target, object source) { Target = target; Source = source; }
        }

        private readonly Dictionary<string, Mark> marks = new Dictionary<string, Mark>(StringComparer.Ordinal);

        // Narrow hook for later orders' close reasons: raised once per closed mark with caster, target and reason, after the ledger has
        // already removed it (a handler sees the final state). A handler that throws never aborts the remaining closures.
        internal event Action<string, string, CloseReason> Closed;

        // Narrow kill-attribution hook: raised by ReportDeath before the target's marks close, with the killer and whether the killer
        // was a caster marking that target. Order modifiers are deferred to their own sprints; only these seams exist now.
        internal event Action<string, string, bool, object> MarkedTargetKilled;
        internal Action<string, Exception> ReportHookFault;

        internal int Count { get { return marks.Count; } }

        // Keep processing independent closures even if a future order subscriber faults.
        internal int HandlerFaults { get; private set; }

        // A new game session (a load, or the mod's teardown): the mirror empties silently. No hook is raised, because nothing ended
        // in play; the marks of the session that was left are gone with it.
        internal void Reset()
        {
            marks.Clear();
        }

        // C02A-1, before the cast (the ability's availability and target checks): whether a Challenge may start. A refusal means the
        // engine is never asked to spend the swift action or a use. Nothing is recorded here.
        internal CavalierChallengeRules.ChallengeRefusal Evaluate(string caster, string target, int usesLeft, bool swiftAvailable, bool targetHostile,
            bool targetVisible, bool targetConscious)
        {
            if (string.IsNullOrEmpty(caster) || string.IsNullOrEmpty(target)) return CavalierChallengeRules.ChallengeRefusal.InvalidIdentity;
            return CavalierChallengeRules.Evaluate(usesLeft, swiftAvailable, string.Equals(caster, target, StringComparison.Ordinal),
                targetHostile, targetVisible, targetConscious, marks.ContainsKey(caster));
        }

        // After the engine has spent the swift action and the use (the ability's delivery): records the mark. It rechecks only what
        // the spend cannot change (identity, not the caster, no active mark); a cancelled or interrupted cast never reaches it.
        internal CavalierChallengeRules.ChallengeRefusal Commit(string caster, string target, object source = null)
        {
            if (string.IsNullOrEmpty(caster) || string.IsNullOrEmpty(target)) return CavalierChallengeRules.ChallengeRefusal.InvalidIdentity;
            if (string.Equals(caster, target, StringComparison.Ordinal)) return CavalierChallengeRules.ChallengeRefusal.TargetIsCaster;
            if (marks.ContainsKey(caster)) return CavalierChallengeRules.ChallengeRefusal.MarkAlreadyActive;
            marks[caster] = new Mark(target, source);
            return CavalierChallengeRules.ChallengeRefusal.None;
        }

        // Rehydration from the persistent native mark (the live caster-keyed buff is the source of truth across save and load): no
        // spend is implied and no use is refreshed. Refuses an identity conflict instead of overwriting another mark.
        internal bool Restore(string caster, string target, object source)
        {
            if (source == null || string.IsNullOrEmpty(caster) || string.IsNullOrEmpty(target) || string.Equals(caster, target, StringComparison.Ordinal)) return false;
            Mark existing;
            if (marks.TryGetValue(caster, out existing))
                return ReferenceEquals(existing.Source, source) && string.Equals(existing.Target, target, StringComparison.Ordinal);
            if (marks.Values.Any(mark => ReferenceEquals(mark.Source, source))) return false;
            marks[caster] = new Mark(target, source);
            return true;
        }

        internal string MarkOf(string caster)
        {
            Mark mark;
            return caster != null && marks.TryGetValue(caster, out mark) ? mark.Target : null;
        }

        internal object SourceOf(string caster)
        {
            Mark mark;
            return caster != null && marks.TryGetValue(caster, out mark) ? mark.Source : null;
        }

        internal bool CloseOwned(string caster, object source, CloseReason reason)
        {
            return source != null && ReferenceEquals(SourceOf(caster), source) && Close(caster, reason);
        }

        internal bool IsMarkOf(string caster, string target)
        {
            return target != null && string.Equals(MarkOf(caster), target, StringComparison.Ordinal);
        }

        internal IList<string> SourcesOn(string target)
        {
            return marks.Where(pair => string.Equals(pair.Value.Target, target, StringComparison.Ordinal)).Select(pair => pair.Key).OrderBy(id => id, StringComparer.Ordinal).ToList();
        }

        // Closes only this caster's mark (another caster's mark on the same target stays).
        internal bool Close(string caster, CloseReason reason)
        {
            Mark mark;
            if (caster == null || !marks.TryGetValue(caster, out mark)) return false;
            marks.Remove(caster);
            Raise(new[] { new KeyValuePair<string, Mark>(caster, mark) }, reason);
            return true;
        }

        // The target fell unconscious, died or became invalid: every caster's mark on that target closes (all removed first, then each
        // reported separately), and marks on other targets stay. Returns the number actually closed.
        internal int CloseTarget(string target, CloseReason reason)
        {
            var closing = marks.Where(pair => string.Equals(pair.Value.Target, target, StringComparison.Ordinal)).OrderBy(pair => pair.Key, StringComparer.Ordinal).ToList();
            foreach (var pair in closing) marks.Remove(pair.Key);
            Raise(closing, reason);
            return closing.Count;
        }

        // Combat ended: every mark closes (all removed first; a mark a handler begins afterwards is the handler's own new state).
        internal int CloseAll(CloseReason reason)
        {
            var closing = marks.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToList();
            marks.Clear();
            Raise(closing, reason);
            return closing.Count;
        }

        // Capture attribution before removing the original marks. Detach that set before invoking subscribers
        // so repeated death callbacks see no marks and a subscriber cannot lose a successor to an old closure.
        internal int ReportDeath(string target, string killer, object attack = null)
        {
            var closing = marks.Where(pair => string.Equals(pair.Value.Target, target, StringComparison.Ordinal))
                .OrderBy(pair => pair.Key, StringComparer.Ordinal).ToList();
            if (closing.Count == 0) return 0;
            var attributed = killer != null && IsMarkOf(killer, target);
            foreach (var pair in closing) marks.Remove(pair.Key);
            var hook = MarkedTargetKilled;
            if (hook != null)
            {
                foreach (Action<string, string, bool, object> handler in hook.GetInvocationList())
                {
                    try { handler(target, killer, attributed, attack); }
                    catch (Exception error) { Fault("MarkedTargetKilled", error); }
                }
            }
            Raise(closing, CloseReason.TargetDead);
            return closing.Count;
        }

        private void Fault(string hook, Exception error)
        {
            HandlerFaults++;
            var report = ReportHookFault;
            if (report != null)
            {
                try { report(hook, error); } catch (Exception) { HandlerFaults++; }
            }
        }

        private void Raise(IList<KeyValuePair<string, Mark>> closed, CloseReason reason)
        {
            var hook = Closed;
            if (hook == null) return;
            foreach (var pair in closed)
            {
                foreach (Action<string, string, CloseReason> handler in hook.GetInvocationList())
                {
                    try { handler(pair.Key, pair.Value.Target, reason); } catch (Exception error) { Fault("Closed", error); }
                }
            }
        }

        // C02A-2: the attacker's own melee (incl. an eligible melee attack of opportunity) against its own mark. Convention for every
        // method below: the attacker is the unit that actually attacks (a pet or mount is itself, never mapped to its owner).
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
        // effect); capped at one penalty. The adapter supplies level and current threat from the game: threatens must be false for a
        // source that is incapacitated, has lost its reach or has left threat range.
        internal int DemandingPenalty(string target, string attacker, Func<string, int> cavalierLevelOf, Func<string, string, bool> threatens)
        {
            var qualifying = SourcesOn(target).Count(source => !string.Equals(source, attacker, StringComparison.Ordinal) &&
                CavalierChallengeRules.HasDemandingChallenge(cavalierLevelOf(source)) && threatens(source, target));
            return CavalierChallengeRules.DemandingPenaltyFor(qualifying);
        }
    }
}
