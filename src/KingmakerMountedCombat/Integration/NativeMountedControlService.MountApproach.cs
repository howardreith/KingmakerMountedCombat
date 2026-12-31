using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Domain;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    // The game stores how close a Mount order has to come once, when the order is given; its delivery then asks about the bodies as they are. Enlarge Person or Animal
    // Growth ending on the way made the rider stop where the delivery refuses (OLD LAPTOP run 52548734331: 3.49 m, legal 3.36 m). A size changes only with a buff, and
    // the game has already changed it when it reports the buff, so nothing is asked in ordinary frames.
    internal sealed partial class NativeMountedControlService : IUnitBuffHandler
    {
        public void HandleBuffDidAdded(Buff buff) => RefreshMountApproach(buff?.Owner?.Unit);
        public void HandleBuffDidRemoved(Buff buff) => RefreshMountApproach(buff?.Owner?.Unit);

        // The changed unit is the rider of a pending Mount order, or the companion of one.
        private void RefreshMountApproach(UnitEntityData changed)
        {
            if (changed == null || disposed || !enabled || !registered || serializationSuspended) return;
            RefreshMountOrders(changed);
            var master = changed.Descriptor?.Master.Value;
            if (master != null && master != changed) RefreshMountOrders(master);
        }

        // A queued order was given its distance when it was queued.
        private void RefreshMountOrders(UnitEntityData rider)
        {
            // In a turn the game gives an order one path, up to the distance it had then, and ends the order there and empties the queue if that is not close enough. The clock
            // of effects stands still during a turn, so no size runs out on such a walk; an order given in a turn stays as the game made it.
            if (rider.Commands == null || CombatController.IsInTurnBasedCombat() && rider.IsInCombat) return;
            ShortenMountApproach(rider, rider.Commands.GetCommand(UnitCommand.CommandType.Move) as UnitUseAbility);
            if (rider.Commands.Queue.Count != 0) foreach (var queued in rider.Commands.Queue.OfType<UnitUseAbility>().ToArray()) ShortenMountApproach(rider, queued);
        }

        // Only this service's own order that has not begun. The distance is only ever shortened: permission, target, costs and the delivery's own check stay the game's.
        private void ShortenMountApproach(UnitEntityData rider, UnitUseAbility order)
        {
            NativeRelationshipShell shell;
            if (order == null || order.IsStarted || order.IsFinished || !relationshipShells.TryGetValue(order, out shell) || shell?.Kind != NativeMountedControlKind.MountCompanion) return;
            var mount = order.Target?.Unit;
            if (rider.View == null || mount?.View == null) return;
            var kept = order.ApproachRadius;
            float radius;
            if (!CombatMountDismountPolicy.TryShortenMountApproach(kept, rider.View.Corpulence, mount.View.Corpulence, out radius)) return;
            KeepFormerWays(rider, order, shell, kept);
            MountApproachRadiusSetter.Invoke(order, new object[] { radius });
            RecordShellLifecycle(NativeShellStage.ApproachClamped, shell.ControlIdentity, "approach-radius-shortened",
                "radius=" + radius.ToString(CultureInfo.InvariantCulture) + ";kept=" + kept.ToString(CultureInfo.InvariantCulture));
        }

        // The way he walks and the one the game is still looking for were asked for with the distance the order has had until now, unless an earlier change has noted them.
        // Such a way may end short of the new distance, and that is no interruption (NativeMountedApproachInterruption.cs). A queued order has no way yet.
        private static void KeepFormerWays(UnitEntityData rider, UnitUseAbility order, NativeRelationshipShell shell, float kept)
        {
            var agent = rider.View.AgentASP;
            if (agent == null || agent.ApproachRadius != kept || !ReferenceEquals(rider.Commands.GetCommand(UnitCommand.CommandType.Move), order)) return;
            var ways = shell.FormerWays ?? (shell.FormerWays = new Dictionary<ushort, float>());
            foreach (var way in new[] { agent.Path, RequestedPathField.GetValue(agent) as Pathfinding.Path })
                if (way != null && !ways.ContainsKey(way.pathID)) ways.Add(way.pathID, kept);
        }
    }
}
