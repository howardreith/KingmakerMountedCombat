using System;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using Pathfinding;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // A unit is set down on foot beside another: a rider beside the mount after a ride or a load, a called mount beside its owner. The place is the game's own
    // choice (FreePlaceSelector); its height is that of the floor the other one stands on (Domain/SetDownHeightPolicy).
    internal static class SetDownPlace
    {
        // What the last one was, for the runtime evidence.
        internal sealed class Choice
        {
            internal Vector3 Found, Chosen, Beside;
            internal float? Surface;
            internal bool Corrected;
        }

        internal static Choice Last { get; private set; }

        internal static Vector3 Beside(UnitEntityData other, UnitEntityData unit, int places, float radius)
        {
            FreePlaceSelector.PlaceSpawnPlaces(places, radius, other.Position);
            var found = FreePlaceSelector.GetRelaxedPosition(places - 1, true);
            var choice = new Choice { Found = found, Chosen = found, Beside = other.Position };
            try
            {
                choice.Surface = SurfaceAt(new Vector3(found.x, other.Position.y, found.z));
                var away = new Vector2(found.x - other.Position.x, found.z - other.Position.z).magnitude;
                var height = SetDownHeightPolicy.Correction(found.y, choice.Surface, other.Position.y, away);
                // The ground as the game's own walking step finds it: from 2 m above the given height downwards.
                if (height.HasValue) { choice.Chosen = UnitMovementAgentBase.Move(new Vector3(found.x, height.Value, found.z), Vector3.zero, unit.Corpulence); choice.Corrected = true; }
            }
            // The game's own place is better than none.
            catch (Exception) { choice.Chosen = found; choice.Corrected = false; }
            Last = choice;
            return choice.Chosen;
        }

        // The walking surface right above or below a point, or null where there is none.
        internal static float? SurfaceAt(Vector3 point)
        {
            var near = ObstacleAnalyzer.GetNearestNode(point); var node = near.node as TriangleMeshNode;
            if (node == null || !node.Walkable || new Vector2(near.clampedPosition.x - point.x, near.clampedPosition.z - point.z).sqrMagnitude > 0.09f) return null;
            Vector3 a = (Vector3)node.GetVertex(0), b = (Vector3)node.GetVertex(1), c = (Vector3)node.GetVertex(2); var normal = Vector3.Cross(b - a, c - a);
            return Mathf.Abs(normal.y) < 1e-6f ? (float?)null : a.y - (normal.x * (point.x - a.x) + normal.z * (point.z - a.z)) / normal.y;
        }
    }
}
