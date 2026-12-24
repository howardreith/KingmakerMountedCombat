using System;
using Kingmaker.EntitySystem.Entities;
using KingmakerMountedCombat.Domain;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // How far the mount has moved in the pair's turn, in metres, for the rider's full attack (MountedRiderFullAttackPolicy).
    internal sealed partial class MountedMovementStateAdapter
    {
        // Ordinary movement as observed displacement and the seconds it took. A tick is charged its whole time even when the mount
        // arrives within it, so time alone would overstate a short move. Not saved: a restored turn falls back to its time.
        internal sealed class MoveTravelRecord
        {
            private bool pending;
            private Vector3 start;
            private float seconds, metres, settledSeconds;

            // The most the latest tick allowed: how far the mount can stop past the point it was sent to.
            internal float LastTickMetres { get; private set; }

            internal void Begin(Vector3 position, float tickSeconds, float speed)
            {
                if (!(tickSeconds > 0f)) return;
                pending = true;
                start = position;
                seconds = tickSeconds;
                LastTickMetres = tickSeconds * speed;
            }

            internal void Settle(Vector3 position)
            {
                metres = MetresAt(position);
                settledSeconds = Seconds;
                pending = false;
            }

            internal float Seconds => settledSeconds + (pending ? seconds : 0f);

            // Read only. Being moved by something else counts no more than the tick allowed.
            internal float MetresAt(Vector3 position)
            {
                if (!pending) return metres;
                var dx = position.x - start.x; var dz = position.z - start.z;
                return metres + Math.Min(LastTickMetres, (float)Math.Sqrt(dx * dx + dz * dz));
            }
        }

        // Ordinary movement and the step in the pair's current turn, without a charge. Read only.
        internal bool TryReadCurrentMountMetres(UnitEntityData mount, string pairedGrant, bool pairedLifecycle, out float metres, out float lastTickMetres)
        {
            metres = lastTickMetres = 0f;
            float normalSeconds;
            string identity;
            Allocation allocation;
            if (!TryReadCurrentMountTravel(mount, pairedGrant, pairedLifecycle, out normalSeconds, out identity) ||
                !allocations.TryGetValue(mount, out allocation)) return false;
            var travel = allocation.MoveTravel;
            var step = Math.Max(allocation.Movement.MetresStepped, allocation.Movement.MetresStepTravelled);
            metres = MountedRiderFullAttackPolicy.TravelledMetres(travel.MetresAt(mount.Position), normalSeconds - travel.Seconds,
                PhysicalSpeedOf(mount), Math.Min(TurnController.MetersOfFiveFootStep, step));
            lastTickMetres = travel.LastTickMetres;
            return true;
        }
    }
}
