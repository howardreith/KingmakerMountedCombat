using System.Collections.Generic;
using System.Reflection;
using Kingmaker.Utility;
using Kingmaker.View;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // PR #70 R6-F2 (round 8): the movement agent's LIVE steering state, the segment native actually executes on the next movement tick: the
    // agent's own path (UnitMovementAgent.Path, which may differ from the command's ForcedPath), its cursor m_NextPointIndex (0x04001193) and
    // the waypoint it steers to, m_NextWaypoint (0x04001196, x/z). The same fields NativeGroundMovementObservation reads; a missing or
    // changed field makes the state unreadable (the first-tick decision then refuses).
    // PR #70 R8-F6 (rounds 9-10): the installed shift of one turn-based movement tick (UnitMovementAgent.TickMovement after CanMoveInTurnBased
    // returns its delta; asserted in scripts/Test-MmrTbApproachNativeContract.ps1). Warm-up returns without moving while m_WarmupTime > 0. The
    // waypoint is skipped forward while (not forced, m_FollowPrecomputedPath, not on the last segment) its distance is below m_Speed x delta.
    // Speed is MaxSpeed (MaxSpeedOverride, else the unit's CurrentSpeedMps), raised to MaxSpeed x m_MinSpeed; SlowDown returns at once for a
    // unit in turn-based combat; m_SlowDownTime and m_WarmupTime are zeroed by TickDelegated. In combat (CombatMode = Unit.IsInCombat, no
    // first-tick snap) the direction is RotateTowards(MoveDirection, Lerp(MoveDirection, toWaypoint, 0.5), m_CombatAngularSpeed x delta x
    // Deg2Rad, 1), with the angular speed raised on the last segment when the turn would outlast the arrival; the shift is that new
    // MoveDirection x speed x delta. PairedAttackClickProbe.NativeCombatShift computes exactly that from the facts read here.
    internal static class MountedAgentSteering
    {
        private static readonly FieldInfo NextIndex = Field(typeof(UnitMovementAgent), "m_NextPointIndex", 0x04001193, typeof(int));
        private static readonly FieldInfo NextWaypoint = Field(typeof(UnitMovementAgent), "m_NextWaypoint", 0x04001196, typeof(Vector2));
        private static readonly FieldInfo FollowPrecomputed = Field(typeof(UnitMovementAgent), "m_FollowPrecomputedPath", 0x040011AF, typeof(bool));
        private static readonly FieldInfo ForceMode = Field(typeof(UnitMovementAgent), "m_IsInForceMode", 0x040011AE, typeof(bool));
        private static readonly FieldInfo CombatAngularSpeed = Field(typeof(UnitMovementAgent).BaseType, "m_CombatAngularSpeed", 0x040011CD, typeof(float));
        private static readonly FieldInfo CurrentSpeed = Field(typeof(UnitMovementAgent).BaseType, "m_Speed", 0x040011D3, typeof(float));
        // PR-2 round 24 (R22-F2, R23-F1): the installed direction-rule facts (TickMovement IL_00bd-00e1 and IL_0280-02a9).
        private static readonly FieldInfo FirstTickField = Field(typeof(UnitMovementAgent), "m_FirstTick", 0x040011AD, typeof(bool));
        private static readonly FieldInfo Velocity = Field(typeof(UnitMovementAgent).BaseType, "m_Velocity", 0x040011D1, typeof(Vector3));
        private static readonly MethodInfo SetWaypoint = Method("SetWaypoint", 0x060018BA);
        private static readonly MethodInfo SetMoveDirection = typeof(UnitMovementAgent).BaseType?.GetProperty("MoveDirection", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)?.GetSetMethod(true);
        private static readonly PropertyInfo MaxSpeed = typeof(UnitMovementAgent).GetProperty("MaxSpeed",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        private static void PassTo(UnitMovementAgent agent, int next) => SetWaypoint.Invoke(agent, new object[] { next });
        private static void TurnTo(UnitMovementAgent agent, Vector2 direction) => SetMoveDirection.Invoke(agent, new object[] { direction });

        private static MethodInfo Method(string name, int token)
        {
            var method = typeof(UnitMovementAgent).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, new[] { typeof(int) }, null);
            return method != null && method.MetadataToken == token && method.ReturnType == typeof(void) ? method : null;
        }

        // What a place may be off and still be the same one: native itself passes a point nearer than this.
        private const float SamePlaceMetres = 0.0001f;
        // A turn by less than a degree costs nothing worth a frame.
        private const float StraightOnCosine = 0.99985f;

        // The offer for an attack counts the metres of the way. The installed mover does not walk exactly these: it stands a whole frame on a point
        // named twice, runs past a corner to the end of its frame, and comes round by halves, each time as much as it goes in a frame. So the mount that
        // is carried to an ordered attack is kept to its way: points where it stands are passed at once (as TickMovement does in force mode), at a
        // point it turns to the next one (as TickMovement does at the start of a way in combat), and the tick before a corner ends there. Speed and
        // charge stay native's own, a metre for a metre. firstTick: the tick that a provisional request decides on. It stays native's, but for the
        // start of the way named again. Without the exact members, and for a forced line, nothing is touched.
        internal static float KeepToWay(UnitMovementAgent agent, Vector3 at, bool firstTick, float speed, float tick)
        {
            List<Vector3> path; int next; Vector2 waypoint;
            if (agent == null || SetWaypoint == null || SetMoveDirection == null || ForceMode == null || (bool)ForceMode.GetValue(agent) ||
                !TryRead(agent, out path, out next, out waypoint) || next < 1 || next >= path.Count) return tick;
            var here = at.To2D();
            while (next < path.Count - 1 && Vector2.Distance(path[next].To2D(), here) <= (firstTick ? 0f : SamePlaceMetres)) PassTo(agent, ++next);
            if (firstTick) return tick;
            var ahead = path[next].To2D() - here; var metres = ahead.magnitude;
            if (metres > SamePlaceMetres && Vector2.Distance(path[next - 1].To2D(), here) <= 2f * SamePlaceMetres) TurnTo(agent, ahead / metres);
            return EndAtCorner(path, next, here, speed, tick);
        }

        // The same tick asked for beforehand, in metres: how far it brings a mount that is kept to its way.
        internal static float MetresOfTick(UnitMovementAgent agent, Vector3 at, float speed, float tick)
        {
            List<Vector3> path; int next; Vector2 waypoint;
            if (agent == null || SetWaypoint == null || SetMoveDirection == null || ForceMode == null || (bool)ForceMode.GetValue(agent) ||
                !TryRead(agent, out path, out next, out waypoint) || next < 1 || next >= path.Count) return speed * tick;
            var here = at.To2D();
            while (next < path.Count - 1 && Vector2.Distance(path[next].To2D(), here) <= SamePlaceMetres) next++;
            return speed * EndAtCorner(path, next, here, speed, tick);
        }

        private static float EndAtCorner(List<Vector3> path, int next, Vector2 here, float speed, float tick)
        {
            var ahead = path[next].To2D() - here; var metres = ahead.magnitude;
            if (next == path.Count - 1 || !(speed > 0f) || !(speed * tick > metres)) return tick;
            var after = path[next + 1].To2D() - path[next].To2D();
            return metres > 0f && after.magnitude > 0f && Vector2.Dot(ahead / metres, after / after.magnitude) >= StraightOnCosine ? tick : metres / speed;
        }

        private static FieldInfo Field(System.Type owner, string name, int token, System.Type type)
        {
            var field = owner?.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            return field != null && field.MetadataToken == token && field.FieldType == type ? field : null;
        }

        internal static bool TryRead(UnitMovementAgent agent, out List<Vector3> path, out int nextIndex, out Vector2 nextWaypoint)
        {
            path = null; nextIndex = -1; nextWaypoint = default(Vector2);
            if (agent == null || NextIndex == null || NextWaypoint == null) return false;
            path = agent.Path?.vectorPath;
            if (path == null) return false;
            nextIndex = (int)NextIndex.GetValue(agent);
            nextWaypoint = (Vector2)NextWaypoint.GetValue(agent);
            return true;
        }

        // R9-F5 (round 10): NaN when the installed speed cannot be read, including a getter that throws (contained here).
        internal static float PhysicalSpeed(UnitMovementAgent agent)
        {
            try
            {
                if (agent == null || MaxSpeed == null || MaxSpeed.PropertyType != typeof(float)) return float.NaN;
                return (float)MaxSpeed.GetValue(agent, null);
            }
            catch (System.Exception) { return float.NaN; }
        }

        // R8-F6 (round 10): the remaining facts of the installed combat steering rule; false when any is unreadable.
        internal static bool TryReadSteering(UnitMovementAgent agent, out Vector2 moveDirection, out float combatAngularSpeed, out float currentSpeed,
            out bool followPrecomputedPath, out bool forceMode, out bool inCombat)
        {
            moveDirection = default(Vector2); combatAngularSpeed = currentSpeed = float.NaN; followPrecomputedPath = forceMode = inCombat = false;
            try
            {
                if (agent == null || FollowPrecomputed == null || ForceMode == null || CombatAngularSpeed == null || CurrentSpeed == null) return false;
                moveDirection = agent.MoveDirection;
                combatAngularSpeed = (float)CombatAngularSpeed.GetValue(agent);
                currentSpeed = (float)CurrentSpeed.GetValue(agent);
                followPrecomputedPath = (bool)FollowPrecomputed.GetValue(agent);
                forceMode = (bool)ForceMode.GetValue(agent);
                inCombat = agent.Unit?.EntityData != null && agent.Unit.EntityData.IsInCombat;
                return true;
            }
            catch (System.Exception) { return false; }
        }

        // PR-2 round 24 (R22-F2, R23-F1): installed TickMovement sets the direction straight to the waypoint (no steering) when
        // (m_FirstTick && ObstacleAnalyzer.HasNavmeshObstacles) || (m_FirstTick && m_Velocity.sqrMagnitude < 0.1 && CombatMode) || m_IsInForceMode ||
        // m_FollowPrecomputedPath. The live facts of that rule; false when any is unreadable.
        internal static bool TryReadDirectionFacts(UnitMovementAgent agent, out bool firstTick, out float velocitySqr, out bool navmeshObstacles)
        {
            firstTick = navmeshObstacles = false; velocitySqr = float.NaN;
            try
            {
                if (agent == null || FirstTickField == null || Velocity == null) return false;
                firstTick = (bool)FirstTickField.GetValue(agent);
                velocitySqr = ((Vector3)Velocity.GetValue(agent)).sqrMagnitude;
                navmeshObstacles = ObstacleAnalyzer.HasNavmeshObstacles;
                return true;
            }
            catch (System.Exception) { return false; }
        }

        internal static Vector2 MoveDirection(UnitMovementAgent agent) => agent == null ? default(Vector2) : agent.MoveDirection;
    }
}
