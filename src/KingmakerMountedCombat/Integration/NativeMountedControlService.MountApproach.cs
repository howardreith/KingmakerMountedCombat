using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // The game stores how close a Mount order has to come once, when the order is given; its delivery then asks about the bodies as they are. Enlarge Person or Animal
    // Growth ending on the way made the rider stop where the delivery refuses (OLD LAPTOP run 52548734331: 3.49 m, legal 3.36 m). A size changes only with a buff, and
    // the game has already changed it when it reports the buff, so nothing is asked in ordinary frames.
    internal sealed partial class NativeMountedControlService : IUnitBuffHandler
    {
        private static readonly MethodInfo AgentApproachRadiusSetter = typeof(UnitMovementAgent).GetProperty("ApproachRadius")?.GetSetMethod(true)
            ?? throw new InvalidOperationException("The walking agent's stopping distance is unavailable.");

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
            if (rider.Commands == null) return;
            ShortenMountApproach(rider, rider.Commands.GetCommand(UnitCommand.CommandType.Move) as UnitUseAbility, true);
            if (rider.Commands.Queue.Count != 0) foreach (var queued in rider.Commands.Queue.OfType<UnitUseAbility>().ToArray()) ShortenMountApproach(rider, queued, false);
        }

        // Only this service's own order that has not begun. The distance is only ever shortened: permission, target, path, costs and the delivery's own check stay the game's.
        private void ShortenMountApproach(UnitEntityData rider, UnitUseAbility order, bool walking)
        {
            NativeRelationshipShell shell;
            if (order == null || order.IsStarted || order.IsFinished || !relationshipShells.TryGetValue(order, out shell) || shell?.Kind != NativeMountedControlKind.MountCompanion) return;
            var mount = order.Target?.Unit;
            if (rider.View == null || mount?.View == null) return;
            var kept = order.ApproachRadius;
            float radius;
            if (!CombatMountDismountPolicy.TryShortenMountApproach(kept, rider.View.Corpulence, mount.View.Corpulence, out radius)) return;
            MountApproachRadiusSetter.Invoke(order, new object[] { radius });
            // The agent walks by its own copy and takes no other while it heads for the same place; in a turn it is never given a second one.
            var agent = walking ? rider.View.AgentASP : null;
            if (agent != null && rider.View.IsMoving() && agent.ApproachRadius == kept) AgentApproachRadiusSetter.Invoke(agent, new object[] { radius });
            RecordShellLifecycle(NativeShellStage.ApproachClamped, shell.ControlIdentity, "approach-radius-shortened",
                "radius=" + radius.ToString(CultureInfo.InvariantCulture) + ";kept=" + kept.ToString(CultureInfo.InvariantCulture));
        }
    }
}
