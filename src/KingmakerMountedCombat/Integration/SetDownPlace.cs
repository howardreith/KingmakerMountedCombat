using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using Pathfinding;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // A unit is set down on foot beside another: a rider beside the mount after a ride or a load, a called mount beside its owner. The place is the game's own
    // choice (FreePlaceSelector); under a roof its height is that of the floor (Domain/SetDownHeightPolicy).
    internal static class SetDownPlace
    {
        // What the last one was, for the runtime evidence.
        internal sealed class Choice
        {
            internal string Unit;
            internal Vector3 Found, Chosen, Beside;
            internal float? Floor;
            internal float[] Surfaces;
            internal bool Corrected;
        }

        internal static Choice Last { get; private set; }

        // As after getting off: beside the mount, facing as it does.
        internal static void PutBeside(UnitEntityData mount, UnitEntityData rider)
        {
            var radius = Math.Max(rider.Corpulence, mount.Corpulence) + 0.25f;
            rider.Translocate(global::AstarPath.active != null ? Beside(mount, rider, 2, radius)
                : mount.Position + Quaternion.Euler(0f, mount.Orientation, 0f) * Vector3.right * radius, mount.Orientation);
        }

        internal static Vector3 Beside(UnitEntityData other, UnitEntityData unit, int places, float radius)
        {
            FreePlaceSelector.PlaceSpawnPlaces(places, radius, other.Position);
            var found = FreePlaceSelector.GetRelaxedPosition(places - 1, true);
            var from = other.Position;
            var choice = new Choice { Unit = unit.UniqueId, Found = found, Chosen = found, Beside = from };
            try
            {
                var away = new Vector2(found.x - from.x, found.z - from.z).magnitude;
                choice.Floor = SetDownHeightPolicy.Follow(from.y, away, (part, height) => GroundAt(new Vector3(Mathf.Lerp(from.x, found.x, part), height, Mathf.Lerp(from.z, found.z, part))));
                if (SetDownHeightPolicy.IsRoof(found.y, choice.Floor))
                {
                    choice.Surfaces = SurfacesAt(found).ToArray();
                    if (SetDownHeightPolicy.IsWalkedOn(choice.Floor.Value, found.y, choice.Surfaces)) { choice.Chosen = new Vector3(found.x, choice.Floor.Value, found.z); choice.Corrected = true; }
                }
            }
            // The game's own place is better than none.
            catch (Exception) { choice.Chosen = found; choice.Corrected = false; }
            Last = choice;
            return choice.Chosen;
        }

        // The ground as the game's own walking step finds it, from 2 m above the given height downwards, or null where the step meets none. The step adds the
        // fly height it is given only where it met ground: a great one tells the two apart.
        private static float? GroundAt(Vector3 point)
        {
            const float mark = 1000f;
            var height = UnitMovementAgentBase.Move(point, Vector3.zero, mark).y;
            return height - point.y > mark / 2f ? height - mark : (float?)null;
        }

        // The heights of every walking surface over or under a place: where floors lie over each other, the game's own nearest one may be any of them.
        private static List<float> SurfacesAt(Vector3 point)
        {
            var heights = new List<float>();
            foreach (var graph in global::AstarPath.active.graphs.Where(graph => graph != null))
                graph.GetNodes(any =>
                {
                    var node = any as TriangleMeshNode;
                    if (node == null || !node.Walkable) return true;
                    Vector3 a = (Vector3)node.GetVertex(0), b = (Vector3)node.GetVertex(1), c = (Vector3)node.GetVertex(2);
                    var normal = Vector3.Cross(b - a, c - a);
                    if (Mathf.Abs(normal.y) < 1e-6f || !Holds(a, b, c, point)) return true;
                    heights.Add(a.y - (normal.x * (point.x - a.x) + normal.z * (point.z - a.z)) / normal.y);
                    return true;
                });
            return heights;
        }

        // Seen from above, the place lies in the triangle or at most 10 cm outside: the game's free places often lie on an edge.
        private static bool Holds(Vector3 a, Vector3 b, Vector3 c, Vector3 point)
        {
            float ab = Turn(a, b, point), bc = Turn(b, c, point), ca = Turn(c, a, point);
            return ab >= 0f && bc >= 0f && ca >= 0f || ab <= 0f && bc <= 0f && ca <= 0f || Mathf.Min(Away(a, b, point), Mathf.Min(Away(b, c, point), Away(c, a, point))) <= .1f;
        }

        // On which side of an edge the place lies.
        private static float Turn(Vector3 from, Vector3 to, Vector3 point) => (to.x - from.x) * (point.z - from.z) - (to.z - from.z) * (point.x - from.x);

        // How far it lies from the edge itself, its ends included.
        private static float Away(Vector3 from, Vector3 to, Vector3 point)
        {
            Vector2 start = new Vector2(from.x, from.z), edge = new Vector2(to.x, to.z) - start, at = new Vector2(point.x, point.z) - start;
            return (at - edge * Mathf.Clamp01(Vector2.Dot(at, edge) / Mathf.Max(1e-8f, edge.sqrMagnitude))).magnitude;
        }
    }
}
