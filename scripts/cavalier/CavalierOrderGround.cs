using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using UnityEngine;

// The ground of the offline world: places in a plane, bodies, native reach, the way an attacker walks to it, what that takes of a turn, and the threats it
// leaves. The numbers are those of the first native plan records (cav04-, cav05- and cav06-plan-*) and of the 2.1.7b rules named below. Everything is
// walkable and in sight; a walker goes round whoever stands in his way. Not native evidence.
public static partial class CavalierChassisProbe
{
    static class Ground
    {
        // BlueprintWeaponType.AttackRange gives every ordinary melee weapon two feet beyond both bodies, and a long reach adds what it has over five feet
        // (UnitDescriptor.GetWeaponRange, UnitEngagementExtension.IsReach, UnitAttack.GetApproachRadius). A Large creature's reach is nine feet
        // (WeaponSizeExtension), so a horse threatens 1.83 m beyond them: at 3.441 and 3.459 m from the mammoth it no longer did (lion-shield-01).
        public const float Range = 0.6096f;
        // Metres per second: 5.65 m in 3.07 s and 5.23 m in 2.74 s on foot in heavy armor; a horse's 50 feet and a dog's or the stock mammoth's 40 feet a move.
        public const float OnFoot = 1.84f, Horse = 5.08f, Beast = 4.06f;
        // The engine's clearance for a placed unit (TacticianBand, in space), a close spell's 30 feet, and a rider's seat above his mount's ground.
        public const float Clearance = 2f, Close = 9.144f, Seat = 1.43f, DogSeat = 0.38f;
        public static readonly HashSet<UnitEntityData> Moving = new HashSet<UnitEntityData>(); public static readonly Dictionary<UnitEntityData, TimeSpan> Moved = new Dictionary<UnitEntityData, TimeSpan>();

        // GeometryUtils.MechanicsDistance: heights up to 1.5 m do not count.
        public static float Apart(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return (float)Math.Sqrt(x * x + z * z); }
        public static float Apart(UnitEntityData a, UnitEntityData b) { return Apart(a.Position, b.Position); }
        // What the weapon in hand adds, by its own native range: 0.61 m, and 1.83 m for a longspear.
        public static float Arm(UnitEntityData unit) { Kingmaker.Items.ItemEntityWeapon held; return OrderStubs.Hands.TryGetValue(unit, out held) ? held.Blueprint.AttackRange.Meters : Range; }
        public static float Touch(UnitEntityData rider, UnitEntityData mount, UnitEntityData target) { return OrderStubs.Bodies[mount.View] + OrderStubs.Bodies[target.View] + Arm(rider); }
        public static bool Large(UnitEntityData unit) { return OrderStubs.Bodies[unit.View] > 0.8f || unit.Descriptor.State.Size >= Kingmaker.Enums.Size.Large; }
        public static float Reach(UnitEntityData a, UnitEntityData b) { return Reach(OrderStubs.Bodies[a.View], OrderStubs.Bodies[b.View], Large(a)) - Range + Arm(a); }
        public static float Reach(float body, float other, bool large) { return body + other + Range + (large ? 4 * 0.3048f : 0f); }
        public static bool Motion(UnitEntityData __instance, ref bool __result) { __result = Moving.Contains(__instance); return false; }
        // UnitCombatState.ShouldAttackOnDisengage: leaving a threat provokes whoever stands still and is engaged with nobody else, struck last at the one
        // who leaves, or was engaged with him for less than a round without having moved since; with the turn-based mode, always.
        public static bool Leaves(UnitCombatState __instance, UnitEntityData target, bool simulate, ref bool __result)
        {
            var unit = __instance.Unit; var engaged = (IDictionary)typeof(UnitCombatState).GetField("m_EngagedUnits", F).GetValue(__instance); TimeSpan now = Kingmaker.Game.Instance.Player.GameTime, moved;
            if (!simulate && (Moving.Contains(unit) || __instance.DisengageAttackTargets.Contains(target))) { __result = false; return false; }
            __result = engaged.Count <= 1 || ReferenceEquals(__instance.LastTarget, target) || OrderStubs.TurnBased;
            if (!__result && engaged.Contains(target)) { var since = now - (TimeSpan)engaged[target]; __result = since.TotalSeconds < 6 && (!Moved.TryGetValue(unit, out moved) || now - moved > since); }
            return false;
        }
        public static void Clear() { Moving.Clear(); Moved.Clear(); Walls.Clear(); }
        // Everything is in sight but across a wall: the two ends of each stand here, and only a deliberate one is ever built.
        public static readonly List<Vector3[]> Walls = new List<Vector3[]>();
        static float Side(Vector3 a, Vector3 b, Vector3 p) { return (b.x - a.x) * (p.z - a.z) - (b.z - a.z) * (p.x - a.x); }
        public static bool Sees(Vector3 a, Vector3 b) { return !Walls.Any(w => Side(a, b, w[0]) * Side(a, b, w[1]) < 0f && Side(w[0], w[1], a) * Side(w[0], w[1], b) < 0f); }
        public static bool Line(Vector3 __0, Vector3 __1, ref bool __result) { __result = Sees(__0, __1); return false; }
    }

    public static float GroundReach(float body, float other, bool large) { return Ground.Reach(body, other, large); }

    sealed partial class OrderPlay
    {
        readonly Dictionary<string, Vector3> faces = new Dictionary<string, Vector3>();
        // Harmless variants: a lane in another direction, a rider who sits nearer to his mount's middle (both were recorded), a dog with the
        // smallest body there is (0.7 m was recorded at level 8, nothing at level 15).
        float Heading { get { return orderFault.StartsWith("lane-") ? (float)(int.Parse(orderFault.Substring(5)) * Math.PI / 180) : 0f; } }
        bool OnDog(string mount) { return OrderStubs.Bodies[units[mount].View] < 0.8f; }
        float Saddle(string mount) { return OnDog(mount) ? 0.07f : orderFault == "saddle-short" ? 0.2f : 0.47f; }
        static Vector3 Toward(double bearing) { return new Vector3((float)Math.Sin(bearing), 0f, (float)Math.Cos(bearing)); }
        Vector3 Lane(float metres) { var along = Toward(Heading); return new Vector3(along.x * metres, 0f, along.z * metres); }
        // Who moves when this unit is given an order: a mounted rider's mount. And who sits on a mount, or nobody.
        string Mover(string name) { return Riding && name == "rider" || coupled && name == "second" ? name + "Mount" : name; }
        string Seated(string mover) { return Riding && mover == "riderMount" ? "rider" : coupled && mover == "secondMount" ? "second" : null; }
        float Pace(string mover) { return !OrderStubs.Party.Contains(units[mover]) ? Ground.Beast : !mover.EndsWith("Mount") ? Ground.OnFoot : OrderStubs.Bodies[units[mover].View] > 0.8f ? Ground.Horse : Ground.Beast; }
        // A unit's place; a mounted pair moves as one, the rider in his saddle ahead of the mount's middle.
        void Put(string name, Vector3 at)
        {
            string mover = Mover(name); var unit = units[mover]; Field(unit, "m_Position", new Vector3(at.x, 0f, at.z)); Ground.Moved[unit] = game.Player.GameTime;
            string seated = Seated(mover); if (seated == null) return;
            Vector3 face; if (!faces.TryGetValue(mover, out face)) face = Lane(1f); Field(units[seated], "m_Position", new Vector3(at.x + face.x * Saddle(mover), OnDog(mover) ? Ground.DogSeat : Ground.Seat, at.z + face.z * Saddle(mover))); Ground.Moved[units[seated]] = game.Player.GameTime;
        }
        void Face(string mover, Vector3 goal) { var at = units[mover].Position; float far = Ground.Apart(at, goal); if (far > 0.01f) faces[mover] = new Vector3((goal.x - at.x) / far, 0f, (goal.z - at.z) / far); }
        // The engine's own lane: the pair at its start, the rider on foot 2.2 m behind, everybody else beside it (RuntimeAutomationHost.PlanArena).
        void Arena(string rider)
        {
            string mount = rider + "Mount"; var along = Lane(1f); var side = new Vector3(along.z, 0f, -along.x); faces.Clear(); Put(mount, Lane(0f)); Put(rider, Lane(-2.2f)); var taken = new List<Vector3>();
            foreach (string other in units.Keys.Where(n => n != rider && n != mount && !gone.Contains(n)).ToArray())
                foreach (var point in new[] { 4f, -4f, 5.5f, -5.5f, 7f, -7f, 9f, -9f, 11f, -11f }.SelectMany(w => new[] { 0f, 3f, -3f, 6f, 9f }.Select(a => new Vector3(side.x * w + along.x * a, 0f, side.z * w + along.z * a))))
                    if (taken.All(t => Ground.Apart(t, point) >= 2.2f)) { taken.Add(point); Put(other, point); break; }
        }
        // A free point of a step's band, tried as the engine tries it (TacticianBand, PlanPoint): the middle first, then a quarter, three quarters and both ends,
        // every 7.5 degrees, two metres in space from every other unit but the one it is measured from, and inside the second band.
        Vector3 Band(JObject step, string moving)
        {
            var of = units[(string)step["of"]]; float min = (float)step["min"], max = (float)step["max"]; var beside = step["beside"] == null ? null : units[(string)step["beside"]];
            var eyes = step["seen"] == null ? new[] { of } : new[] { of, units[(string)step["seen"]] };
            var taken = units.Where(u => !gone.Contains(u.Key) && u.Key != moving && u.Value != of).Select(u => u.Value.Position).ToArray();
            foreach (float part in new[] { 0.5f, 0.25f, 0.75f, 0f, 1f }) for (int k = 0; k < 48; k++)
            {
                float radius = min + (max - min) * part; var way = Toward(k * 7.5 * Math.PI / 180); var point = new Vector3(of.Position.x + way.x * radius, 0f, of.Position.z + way.z * radius);
                if (eyes.All(e => Ground.Sees(e.Position, point)) && taken.All(t => Math.Sqrt(Math.Pow(Ground.Apart(t, point), 2) + t.y * t.y) >= Ground.Clearance) && (beside == null || Ground.Apart(point, beside.Position) >= (float)step["least"] && Ground.Apart(point, beside.Position) <= (float)step["most"])) return point;
            }
            throw new InvalidOperationException("Step " + step["id"] + ": No free point near " + step["of"]);
        }
        Vector3 Point(JObject step, string moving) { return step["lane"] != null ? Lane((float)step["lane"]) : Band(step, moving); }
        // A wall between the place an ally would have been given and the second hire, who casts from where he stands; the first one sees that place.
        void Wall(JObject step, string name)
        {
            if (orderFault != "wall-paw" || name != "main") return; var plain = (JObject)step.DeepClone(); plain.Remove("seen"); Vector3 to = Band(plain, name), from = units["second"].Position, middle = new Vector3((to.x * 3 + from.x) / 4, 0f, (to.z * 3 + from.z) / 4);
            float far = Ground.Apart(from, to), x = (to.x - from.x) / far * 0.3f, z = (to.z - from.z) / far * 0.3f; Ground.Walls.Add(new[] { new Vector3(middle.x - z, 0f, middle.z + x), new Vector3(middle.x + z, 0f, middle.z - x) });
            if (!Ground.Sees(units["rider"].Position, to)) throw new InvalidOperationException("The wall hides the place from both");
        }
        void Move(JObject step, string name) { Wall(step, name); var who = units[name]; Ground.Moving.Add(who); Put(name, Point(step, name)); if (OrderStubs.Fighting) Frame(); Ground.Moving.Remove(who); }

        // Round a body that stands on the straight way, close by it: a rider on foot behind his own horse walked 5.7 m where the line was 5.4 (cockatrice-l15-01).
        Vector3 Round(UnitEntityData walker, Vector3 at, Vector3 to)
        {
            float far = Ground.Apart(at, to), x = (to.x - at.x) / Math.Max(far, 0.001f), z = (to.z - at.z) / Math.Max(far, 0.001f), first = far; var way = to;
            foreach (var unit in units.Where(u => !gone.Contains(u.Key) && u.Value != walker && !(Mover(u.Key) != u.Key && units[Mover(u.Key)] == walker)).Select(u => u.Value))
            {
                var by = unit.Position; float along = (by.x - at.x) * x + (by.z - at.z) * z, aside = (by.x - at.x) * z - (by.z - at.z) * x, room = OrderStubs.Bodies[unit.View] + 0.1f;
                if (along < 0.05f || along > far - 0.05f || along >= first || Math.Abs(aside) >= room - 0.02f) continue;
                first = along; float side = aside > 0f ? -room : room; way = new Vector3(by.x + z * side, 0f, by.z - x * side);
            }
            return way;
        }
        // One walk, tick by tick, so that whoever is passed or left can answer. False when the turn's one move action was used up on the way: native then
        // counts two, and the order has no standard action left.
        bool Walk(string name, Func<Vector3> goal, Func<bool> near)
        {
            string mover = Mover(name); var unit = units[mover]; string seated = Seated(mover); float pace = Pace(mover); const float tick = 1f / 30f; var c = unit.CombatState.Cooldown; bool whole = true;
            Ground.Moving.Add(unit); if (seated != null) Ground.Moving.Add(units[seated]);
            try
            {
                // Turning on the spot carries the rider a little: he moves himself, so nobody has left him.
                if (near()) { Face(mover, goal()); Put(mover, unit.Position); if (OrderStubs.Fighting) Frame(); return true; }
                for (int i = 0; !near(); i++)
                {
                    if (i > 1200) throw new InvalidOperationException(name + " never arrives"); if (OrderStubs.TurnBased && OrderStubs.Fighting && (c.MoveAction += tick) > 3f) { whole = false; break; }
                    var at = unit.Position; var to = Round(unit, at, goal()); float left = Ground.Apart(at, to), step = Math.Min(pace * tick, left); if (left < 0.001f) break; Face(mover, to); var face = faces[mover]; Put(mover, new Vector3(at.x + face.x * step, 0f, at.z + face.z * step)); Pass(tick);
                }
            }
            finally { Ground.Moving.Remove(unit); if (seated != null) Ground.Moving.Remove(units[seated]); }
            return whole;
        }
        // An attacker walks until the target is in his reach; a mounted pair when the mount's body is as near as the rider's own weapon reaches,
        // with the product's tolerance of 0.05 m (MountedPairSingleAttack): 2.26 m from the mammoth in cockatrice-l8-01, where that sum is 2.21.
        bool Approach(string by, string at)
        {
            UnitEntityData actor = units[by], target = units[at], mount = Mover(by) == by ? null : units[Mover(by)]; if (Archery.Shoots(actor) && Archery.InRange(actor, target)) return true;
            return Walk(by, () => target.Position, () => Arrived(actor, mount ?? actor, target));
        }
        static bool Arrived(UnitEntityData actor, UnitEntityData mover, UnitEntityData target) { return mover == actor ? Ground.Apart(actor, target) <= Ground.Reach(actor, target) - 0.02f : Ground.Apart(mover, target) <= Ground.Touch(actor, mover, target) + 0.05f; }
        // A caster too far for a close spell walks until he is near enough (AbilityData.GetApproachDistance).
        void Near(string by, string at, Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility blueprint)
        {
            if (at == null || at == by || blueprint.Range != Kingmaker.UnitLogic.Abilities.Blueprints.AbilityRange.Close) return; UnitEntityData caster = units[by], target = units[at];
            if (!Walk(by, () => target.Position, () => Ground.Apart(caster, target) <= Ground.Close + OrderStubs.Bodies[caster.View] + OrderStubs.Bodies[target.View])) throw new InvalidOperationException(by + " walks more than one move action (three seconds) toward " + at + " in his turn: the game ends the order before it begins");
        }
        // What native does with an order whose walk took the standard action: it ends, as a success, without a start and without a blow.
        void Unstarted(string by, string at, UnitCommand command) { Phase(command, false, UnitCommand.ResultType.Success); throw new InvalidOperationException(by + " walks more than one move action (three seconds) toward " + at + " in his turn: the game ends the order before it begins"); }
        // The rider steps down 2.3 m beside his mount, on the first side that is free.
        void StepDown(string name)
        {
            var mount = units[name + "Mount"].Position; if (name == "second") Couple(false); else Ride(false);
            foreach (int bearing in new[] { 0, -30, 30, -60, 60, -90, 90, 180 }) { var way = Toward(bearing * Math.PI / 180); var point = new Vector3(mount.x + way.x * 2.3f, 0f, mount.z + way.z * 2.3f); if (units.Any(u => u.Key != name && !gone.Contains(u.Key) && Ground.Apart(u.Value.Position, point) < OrderStubs.Bodies[u.Value.View] + 0.5f)) continue; Put(name, point); break; }
            if (!OrderStubs.Fighting) return; units[name].CombatState.Cooldown.MoveAction = 3f; Ground.Moving.Add(units[name]); Frame(); Ground.Moving.Remove(units[name]);
        }
    }
}
