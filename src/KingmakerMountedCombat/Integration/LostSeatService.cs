using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.Blueprints.Area;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // Sets a rider down whose ride ended with a change of model (Domain/LostSeatPolicy). It moves the rider only, as getting off does: no action, no turn, no
    // remount, and nothing about the change of model itself.
    internal sealed class LostSeatService : IDisposable
    {
        private sealed class Seat
        {
            internal GameMountedRelationshipService Pair;
            internal UnitEntityData Rider, Mount;
            internal Vector3 Saddle, MountStood;
            internal float MountFaced;
            internal WeakReference World;
            internal BlueprintArea Area;
            internal CleanupTrigger Trigger;
        }

        private readonly MountedWorldService world;
        private readonly Func<bool> held;
        private readonly IModLogger logger;
        private readonly List<Seat> seats = new List<Seat>();

        internal LostSeatService(MountedWorldService world, Func<bool> held, IModLogger logger)
        {
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.held = held ?? throw new ArgumentNullException(nameof(held));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            world.PairDismounting += Remember;
        }

        public void Dispose()
        {
            world.PairDismounting -= Remember;
            seats.Clear();
        }

        // Before the cleanup, while the pair still names its rider and mount. The retry of a cleanup keeps what the first attempt saw.
        private void Remember(GameMountedRelationshipService pair, CleanupTrigger trigger)
        {
            if (!LostSeatPolicy.LeavesRiderInTheAir(trigger) || pair.Rider == null || pair.Mount == null) return;
            var rider = pair.Rider;
            if (seats.Exists(seat => seat.Rider == rider)) return;
            seats.Add(new Seat { Pair = pair, Rider = rider, Mount = pair.Mount, Saddle = rider.Position, MountStood = pair.Mount.Position,
                MountFaced = pair.Mount.Orientation, World = new WeakReference(Game.Instance.Player), Area = Game.Instance.CurrentlyLoadedArea, Trigger = trigger });
        }

        internal void Update()
        {
            for (var index = seats.Count - 1; index >= 0; index--)
            {
                var seat = seats[index];
                try { if (!Settle(seat)) continue; }
                catch (Exception exception) { logger.Exception("Setting down a rider after a change of model", exception); }
                seats.RemoveAt(index);
            }
        }

        private bool Settle(Seat seat)
        {
            var game = Game.Instance;
            var rider = seat.Rider;
            var riding = world.ForActor(rider)?.Relationship;
            var decision = LostSeatPolicy.Decide(game?.Player != null && ReferenceEquals(seat.World.Target, game.Player) && game.CurrentlyLoadedArea == seat.Area,
                rider.IsInGame && rider.View != null, seat.Pair.State == RelationshipState.Unmounted || seat.Pair.State == RelationshipState.Disposed,
                riding != null && riding.State == RelationshipState.Mounted, new Vector2(rider.Position.x - seat.Saddle.x, rider.Position.z - seat.Saddle.z).magnitude,
                !held() && game?.CurrentMode == GameModeType.Default && !game.CutsceneLock && !NativeSceneControl.IsUnderLiveSceneControl(rider),
                seat.Mount.IsInGame && seat.Mount.View != null);
            if (decision == LostSeatDecision.Wait) return false;
            var from = rider.Position;
            if (decision == LostSeatDecision.SetDownBesideMount) SetDownPlace.PutBeside(seat.Mount, rider);
            else if (decision == LostSeatDecision.SetDownWhereMountStood) rider.Translocate(seat.MountStood, seat.MountFaced);
            logger.Info("Rider after a change of model: rider=" + rider.UniqueId + ";mount=" + seat.Mount.UniqueId + ";trigger=" + seat.Trigger + ";" + decision +
                ";saddle=" + seat.Saddle.y.ToString("0.00") + ";mountStood=" + seat.MountStood.y.ToString("0.00") + ";from=" + from + ";to=" + rider.Position + ".");
            return true;
        }
    }
}
