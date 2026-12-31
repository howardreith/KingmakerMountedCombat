using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    // Attacks of opportunity an order ability gives, each tied to the ability that gave it.
    //
    // UnitCombatState.AttackOfOpportunity spends the allowance at once but only puts a command in the unit's Free slot. A second request
    // before that command acts replaces it, the native Run clears the unit's queued orders, and a Run this mod refuses (a charge that is
    // starting) leaves the allowance spent. So a request waits here, and nothing is spent, until all of this holds:
    //   - the attack it answers is over: its projectile has landed, and its damage, effects, saves and the native life tick have run,
    //     which they have by the end of the engagement tick of a later frame;
    //   - the actor has no Free command, no queued order and free hands, so the command it gets replaces and erases nothing and acts in
    //     the action tick that follows in the same frame. While a command of its own cannot be interrupted (a full attack, whose swings
    //     native spreads over six seconds) native queues the command instead and starts it at the end of that same action tick;
    //   - this mod's own command admission would not refuse it, nor hold it back in that queue.
    // Then hostility (a charmed foe stays registered as engaged), threat and the source's own conditions are read once more and native
    // decides eligibility, spends and runs the attack, which leaves the actor's Hold as the player set it. One request per actor is
    // therefore in flight at a time. A request native refuses is dropped; one that finds no such moment within
    // ExpirySeconds of game time, or whose fight, turn mode, actor or target ends, is dropped unspent. Nothing is saved.
    internal static class CavalierOpportunity
    {
        internal const double ExpirySeconds = 3;

        private sealed class Request
        {
            internal object Source, Session;
            internal UnitEntityData Actor, Target;
            internal RuleAttackRoll Cause;
            internal Func<bool> Still;
            internal TimeSpan Asked;
            internal bool TurnBased, Aged, Prevented;
        }

        private static readonly List<Request> waiting = new List<Request>();
        // Weak, unsaved: the exact native command each accepted request received. A command that never acts takes its source with it.
        private static readonly ConditionalWeakTable<UnitAttackOfOpportunity, Request> given = new ConditionalWeakTable<UnitAttackOfOpportunity, Request>();
        // The request native is being asked for, only during that call.
        private static Request asking;

        // source: what gives the attack, returned by SourceOf. cause: the attack roll it answers. still: the source's own conditions (its
        // live mark, its feature), read immediately before native is asked; null when it has none.
        internal static void Offer(object source, UnitEntityData actor, UnitEntityData target, RuleAttackRoll cause, Func<bool> still) =>
            waiting.Add(new Request { Source = source, Session = Game.Instance.Player, Actor = actor, Target = target, Cause = cause, Still = still,
                Asked = Game.Instance.TimeController.GameTime, TurnBased = CombatController.IsInTurnBasedCombat() });

        // What gave this attack, while its own command is acting; otherwise null. An attack nested in it is not the outermost native event.
        internal static object SourceOf(RuleAttackWithWeapon attack)
        {
            var command = attack?.IsAttackOfOpportunity == true ? attack.Initiator.Commands.Free as UnitAttackOfOpportunity : null;
            return command != null && command.IsRunning && !command.IsActed && ReferenceEquals(command.Target, attack.Target) &&
                ReferenceEquals(Rulebook.CurrentContext.EventStack.FirstOrDefault(), attack) && given.TryGetValue(command, out var request) ? request.Source : null;
        }

        // Whether native is running a command this service asked for: during that request itself, or when native promotes it from the
        // queue. Read at the native Run's one write of Hold: a reaction the player did not order does not end his Hold order.
        internal static bool Delivers(UnitCommand command) => command is UnitAttackOfOpportunity reaction && (given.TryGetValue(reaction, out _) ||
            asking != null && ReferenceEquals(reaction.Executor, asking.Actor) && ReferenceEquals(reaction.Target, asking.Target));

        // Prefix of the native command start. A command native had to queue behind one that cannot be interrupted starts a frame after it was
        // paid for; the target may have changed sides or left reach by then, and native looks at neither again. Such a command is ended as
        // native ends one that cannot go on; what native spent stays spent. Every other command starts as native decides.
        internal static bool MayStart(UnitCommand command)
        {
            if (!(command is UnitAttackOfOpportunity reaction) || !given.TryGetValue(reaction, out _) || Threatens(reaction.Executor, reaction.Target)) return true;
            reaction.Interrupt();
            return false;
        }

        internal static void Clear()
        {
            waiting.Clear();
            TakeOut();
            following.Clear();
            working = refreshing = false;
        }

        // ---- native's own list of forced opportunities, which the next engagement tick works off in order ----
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly FieldInfo ForcedList = ListOf(typeof(UnitCombatEngagementController));
        private static readonly ConstructorInfo ForcedPair = PairOf(typeof(UnitCombatEngagementController));
        private static IList Forced => (IList)ForcedList.GetValue(Game.Instance.CombatEngagementController);

        private static FieldInfo ListOf(Type controller) => controller.GetField("m_ForceAttackOfOpportunity", Members);

        private static ConstructorInfo PairOf(Type controller) =>
            controller.GetNestedType("AoOPair", BindingFlags.Public | BindingFlags.NonPublic)?.GetConstructor(Members, null, new[] { typeof(UnitEntityData), typeof(UnitEntityData) }, null);

        // Part of Steal Glory's optional registration: without these private members nothing can be shown in that list.
        internal static void Require(Type controller)
        {
            var pair = PairOf(controller);
            if (pair == null) throw new MissingMemberException(controller.Name, "AoOPair(attacker, target)");
            if (ListOf(controller)?.FieldType != typeof(List<>).MakeGenericType(pair.DeclaringType)) throw new MissingFieldException(controller.Name, "m_ForceAttackOfOpportunity");
        }

        private static object Pair(UnitEntityData actor, UnitEntityData target) => ForcedPair.Invoke(new object[] { actor, target });

        private static readonly List<KeyValuePair<IList, object>> standing = new List<KeyValuePair<IList, object>>();

        // A forced opportunity this service settles instead of native still shows in native's list, as it would have, until the tick that
        // would work it off starts. Other mods read that list to see who already has one: a teamwork feat that passes an opportunity on to
        // a neighbour with the same feat asks again for ever between two units whose requests it never finds there. One that native holds for
        // the same two already shows it, and stays native's: the pairs are values, and which of two equal ones goes decides native's order.
        internal static void Stand(UnitEntityData actor, UnitEntityData target)
        {
            var list = Forced;
            var pair = Pair(actor, target);
            if (list.Contains(pair)) return;
            list.Add(pair);
            standing.Add(new KeyValuePair<IList, object>(list, pair));
        }

        // Before native reads the list, whatever any other mod did in between. The first pair of its value is this service's: none was there
        // when it came, and native adds behind it.
        private static void TakeOut()
        {
            if (standing.Count == 0) return;
            var pairs = standing.ToArray();
            standing.Clear();
            foreach (var pair in pairs) pair.Key.Remove(pair.Value);
        }

        // ---- what an attack goes back to ----
        // Native gives a unit its own opportunity because of an attack given here, on the same target (an ally, through a Cavalier's Outflank).
        // It stays native's in every respect; only where it came from is kept, for the one question whether a critical hit of it would start
        // the same reaction again. Nth: how many native holds for the same two before it, which is also how many it will have asked for.
        // Seen: how many it has asked for in this tick.
        private sealed class Following
        {
            internal object Origin;
            internal UnitEntityData Actor, Target;
            internal int Nth, Seen;
        }

        private static readonly List<Following> following = new List<Following>();
        private static bool working, refreshing;
        // Weak, unsaved: a native command, and an attack roll, that go back to a source.
        private static readonly ConditionalWeakTable<UnitAttackOfOpportunity, object> followed = new ConditionalWeakTable<UnitAttackOfOpportunity, object>();
        private static readonly ConditionalWeakTable<RuleAttackRoll, object> origins = new ConditionalWeakTable<RuleAttackRoll, object>();

        // More links than any native chain of attacks on one foe has.
        private const int MostLinks = 8;

        // What an attack roll goes back to; otherwise null. One rule: the source of its own attack's delivery, or else that of the attack
        // its reason names on the same foe (Bashing Finish's shield bash names the critical hit it follows), and so on up the chain. Read
        // while the roll is made and kept with it, because what it causes (its projectile, its damage) can come after the command is over.
        internal static object OriginOf(RuleAttackRoll roll)
        {
            if (origins.TryGetValue(roll, out var origin)) return origin;
            var attack = roll.RuleAttackWithWeapon;
            for (var link = 0; attack != null && link <= MostLinks; link++, attack = CauseOf(attack))
            {
                if (attack.AttackRoll == null || !origins.TryGetValue(attack.AttackRoll, out origin)) origin = DeliveryOf(attack);
                if (origin == null) continue;
                origins.Add(roll, origin);
                return origin;
            }
            return null;
        }

        // The source of the command that is delivering this attack: given here, or native's own opportunity that followed such an attack.
        private static object DeliveryOf(RuleAttackWithWeapon attack)
        {
            var origin = SourceOf(attack);
            if (origin == null && attack.IsAttackOfOpportunity && attack.Initiator.Commands.Free is UnitAttackOfOpportunity command && command.IsRunning && !command.IsActed &&
                ReferenceEquals(command.Target, attack.Target) && ReferenceEquals(Rulebook.CurrentContext.EventStack.FirstOrDefault(), attack)) followed.TryGetValue(command, out origin);
            return origin;
        }

        // The attack on the same foe that this one's reason names. Native gives an attack without a reason itself as the reason.
        private static RuleAttackWithWeapon CauseOf(RuleAttackWithWeapon attack)
        {
            var rule = attack.Reason?.Rule;
            var cause = rule as RuleAttackWithWeapon ?? (IsStrike(rule, out var strike) ? strike?.RuleAttackWithWeapon : null);
            return cause != null && !ReferenceEquals(cause, attack) && ReferenceEquals(cause.Target, attack.Target) ? cause : null;
        }

        // Whether an event is part of a strike, and its attack roll: none for damage without one or an attack that has not rolled yet.
        internal static bool IsStrike(RulebookEvent evt, out RuleAttackRoll roll)
        {
            roll = evt as RuleAttackRoll ?? (evt as RuleDealDamage)?.AttackRoll ?? (evt as RuleAttackWithWeaponResolve)?.AttackRoll ?? (evt as RuleAttackWithWeapon)?.AttackRoll;
            return evt is RuleAttackRoll || evt is RuleDealDamage || evt is RuleAttackWithWeaponResolve || evt is RuleAttackWithWeapon;
        }

        // Before native adds this pair to its list, which it does for an engaged unit only.
        internal static void Follow(object origin, UnitEntityData actor, UnitEntityData target)
        {
            if (!actor.CombatState.IsEngage(target)) return;
            var pair = Pair(actor, target);
            following.Add(new Following { Origin = origin, Actor = actor, Target = target,
                Nth = Forced.Cast<object>().Count(held => held.Equals(pair)) - standing.Count(own => own.Value.Equals(pair)) });
        }

        // The native tick asks for a departing foe's opportunities while it refreshes a unit's engagement, before it works off its list.
        internal static void Refreshing(bool starts) => refreshing = starts;

        // Every native request, as it returns. The command of the one that follows an attack given here keeps that attack's source.
        internal static void Requested(UnitEntityData actor, UnitEntityData target, bool given)
        {
            if (!working || refreshing || following.Count == 0) return;
            Following from = null;
            foreach (var each in following)
                if (ReferenceEquals(each.Actor, actor) && ReferenceEquals(each.Target, target) && each.Seen++ == each.Nth) from = from ?? each;
            if (from != null && given && (actor.Commands.Queue.LastOrDefault() ?? actor.Commands.Free) is UnitAttackOfOpportunity command && ReferenceEquals(command.Target, target) &&
                !followed.TryGetValue(command, out _)) followed.Add(command, from.Origin);
        }

        // For the diagnostics: what one native command answers (nulls for native's own opportunities), and whether a unit still has a request here.
        internal static void Answered(UnitAttackOfOpportunity command, out object source, out RuleAttackRoll cause)
        {
            given.TryGetValue(command, out var request);
            source = request?.Source;
            cause = request?.Cause;
        }

        internal static bool Waiting(UnitEntityData actor) => waiting.Any(request => ReferenceEquals(request.Actor, actor));

        // The start of the native engagement tick. Native clears its one-tick refusals (a teleport) at the end of that tick.
        internal static void TickStarting()
        {
            TakeOut();
            foreach (var each in following) each.Seen = 0;
            working = true;
            refreshing = false;
            if (waiting.Count == 0) return;
            var now = Game.Instance.TimeController.GameTime;
            waiting.RemoveAll(request => !ReferenceEquals(request.Session, Game.Instance.Player) || now < request.Asked || (now - request.Asked).TotalSeconds > ExpirySeconds ||
                request.TurnBased != CombatController.IsInTurnBasedCombat() || !Fighting(request.Actor) || !Fighting(request.Target));
            foreach (var request in waiting)
            {
                request.Aged = true;
                request.Prevented = request.Actor.CombatState.PreventAttacksOfOpporunityNextFrame || request.Target.CombatState.PreventAttacksOfOpporunityNextFrame;
            }
        }

        // Its end: engagement is fresh and every native opportunity of this tick has been asked for.
        internal static void TickCompleted()
        {
            working = false;
            var unseen = following.Find(each => each.Seen <= each.Nth);
            following.Clear();
            if (unseen != null) Doubt(unseen);
            if (waiting.Count == 0) return;
            foreach (var request in waiting.ToArray())
            {
                if (!request.Aged || !Settled(request.Cause) || !Ready(request.Actor)) continue;
                waiting.Remove(request);
                if (!request.Prevented) Ask(request);
            }
        }

        // Native asks for every pair on its list. One this service noted and never saw asked for was taken off by another mod, or the native tick did
        // not run, so which attack goes back to which can no longer be told. Nothing is guessed, paid or given back; the log names the two, once a session.
        private static WeakReference doubted;

        private static void Doubt(Following unseen)
        {
            var session = Game.Instance.Player;
            if (ReferenceEquals(doubted?.Target, session)) return;
            doubted = new WeakReference(session);
            CavalierChallengeService.Report("Another mod changed the game's list of attacks of opportunity: the one of " + unseen.Actor.UniqueId + " on " + unseen.Target.UniqueId +
                " that follows a Cavalier's answer was not asked for. A critical hit of that unit may be answered once too often or not at all.");
        }

        private static bool Fighting(UnitEntityData unit) => unit.IsInState && unit.IsInGame && unit.IsInCombat && unit.Descriptor.State.IsConscious;

        private static bool Settled(RuleAttackRoll cause) =>
            !Game.Instance.ProjectileController.Projectiles.Any(projectile => ReferenceEquals(projectile.AttackRoll, cause) && !projectile.IsHit && !projectile.Cleared);

        private static bool Ready(UnitEntityData actor) =>
            actor.Commands.Free?.IsFinished != false && actor.Commands.Queue.Count == 0 && actor.Commands.GroupCommand == null &&
            !actor.AreHandsBusyWithAnimation && Game.Instance.HandsEquipmentController?.IsUpdateScheduledFor(actor) != true && MountedPatchController.AdmitsReaction(actor);

        // Now: hostile, and physically in reach. The native registration of an engagement can outlive both.
        private static bool Threatens(UnitEntityData actor, UnitEntityData target) => actor.IsEnemy(target) && actor.IsEngage(target);

        private static void Ask(Request request)
        {
            var actor = request.Actor;
            if (!Threatens(actor, request.Target) || !actor.CombatState.IsEngage(request.Target) || request.Still?.Invoke() == false) return;
            var before = actor.Commands.Free;
            asking = request;
            try { if (!actor.CombatState.AttackOfOpportunity(request.Target)) return; }
            finally { asking = null; }
            var command = (actor.Commands.Queue.LastOrDefault() ?? actor.Commands.Free) as UnitAttackOfOpportunity;
            if (command != null && !ReferenceEquals(command, before) && ReferenceEquals(command.Target, request.Target)) given.Add(command, request);
        }
    }
}
