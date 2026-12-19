using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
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
        }

        // Native's own list of forced opportunities, which the next engagement tick works off.
        private static readonly FieldInfo ForcedList = typeof(UnitCombatEngagementController).GetField("m_ForceAttackOfOpportunity", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly ConstructorInfo ForcedPair = typeof(UnitCombatEngagementController).GetNestedType("AoOPair", BindingFlags.NonPublic)?.GetConstructor(new[] { typeof(UnitEntityData), typeof(UnitEntityData) });

        private sealed class Marker
        {
            internal System.Collections.IList List;
            internal object Pair;
            internal UnitEntityData Actor, Target;
        }

        private static readonly List<Marker> standing = new List<Marker>();

        // A forced opportunity this service delivers instead of native still shows in native's list, as it would have, until the tick that
        // would work it off starts. Other mods read that list to see who already has one: a teamwork feat that passes an opportunity on to
        // a neighbour with the same feat asks again for ever between two units whose requests it never finds there.
        internal static void Stand(UnitEntityData actor, UnitEntityData target)
        {
            if (standing.Any(shown => ReferenceEquals(shown.Actor, actor) && ReferenceEquals(shown.Target, target))) return;
            var marker = new Marker { List = (System.Collections.IList)ForcedList.GetValue(Game.Instance.CombatEngagementController), Pair = ForcedPair.Invoke(new object[] { actor, target }), Actor = actor, Target = target };
            marker.List.Add(marker.Pair);
            standing.Add(marker);
        }

        // Before native reads the list, whatever any other mod did in between. One native queued for the same pair itself stays.
        private static void TakeOut()
        {
            if (standing.Count == 0) return;
            var markers = standing.ToArray();
            standing.Clear();
            foreach (var marker in markers) marker.List.Remove(marker.Pair);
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
            if (waiting.Count == 0) return;
            foreach (var request in waiting.ToArray())
            {
                if (!request.Aged || !Settled(request.Cause) || !Ready(request.Actor)) continue;
                waiting.Remove(request);
                if (!request.Prevented) Ask(request);
            }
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
