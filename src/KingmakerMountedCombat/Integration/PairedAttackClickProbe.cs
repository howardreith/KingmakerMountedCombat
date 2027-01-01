using System;
using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // MMR-02. The facts KMC needs to prove a dropped turn-based rider melee click legal by its own rule, without changing
    // anything (reviews R1-F3, R3-F2, R4-F1 of PR #64; PR #70 round 1):
    //  - the strike's PRODUCTION admission, evaluated on an unrun MountedPairSingleAttack for the exact rider, mount and target, in
    //    the ORDINARY planning mode the dispatched order uses (PR #70 R1-F9: not a forced single attack), so the first planned
    //    weapon and its reach are the order's; the plan identity (executor, mode, first planned weapon, reach) travels with the
    //    proof and is compared at revalidation and dispatch;
    //  - a native route of the MOUNT's own agent (UnitMovementAgent.FindPath, the call native's path preview makes) whose native
    //    outcome is Complete (PR #70 R1-F5: a Partial or Error result never authorizes movement, whatever its last point admits);
    //  - the bounded walk along that route (MountedRouteWalker: 1 cm arc-length grid, the grant point and the established
    //    position; reviews R5-F2, R6-F2, R7-F1) to an opening where the strike's production admission passes, evaluated with the
    //    rider and eye offsets rotated to the mount's heading on that segment. PR #70 R1-F3: when an opening cannot hold an
    //    executable arrival, discovery continues past it (at most MaxOpenings openings), and the arrival centre is chosen among the
    //    opening's earliest position, the established position, the grant point, its middle and its positions at half-radius
    //    spacing;
    //  - PR #70 R1-F4: when the mount-centred route supplies no usable approach (for example it ends where the HORSE sees the
    //    target but the rider does not), a bounded set of native path queries (MaxLateralQueries) to rider-admissible positions
    //    around the target, each validated under the same outcome, cost, walk and arrival rules;
    //  - the carrier's destination and arrival radius (review R6-F1). Native completes a point command when the executor is within
    //    ApproachRadius of ApproachPoint (UnitCommand.IsUnitEnoughClose). The destination is a point inside the opening, and the
    //    radius is the largest candidate for which the strike's production admission passes at the centre and at 32 sampled points
    //    on rings at the radius and half of it (the heading of the final segment) AND, PR #70 R1-F2, at every route position inside
    //    that radius before the destination, sampled every millimetre with the heading of its own segment: native proximity can
    //    complete the carrier on an earlier segment of a bend that enters the disc, so that segment must already admit the strike.
    //    These are finite samples of the disc, not a proof for every point in it; the strike's own native admission still gates
    //    the attack at the actual position.
    internal static class PairedAttackClickProbe
    {
        // Arrival radii tried, largest first (review R6-F1).
        internal static readonly float[] ArrivalRadii = { 0.05f, 0.025f, 0.0125f, 0.00625f, 0.003125f };
        // A position established at planning is re-examined on a later route when it lies within this of a segment.
        internal const float EstablishedToleranceMetres = 0.01f;
        // Bounded discovery (PR #70 R1-F3, R1-F4).
        internal const int MaxOpenings = 16;
        internal const int MaxLateralQueries = 6;
        internal const int LateralDirections = 16;
        internal const float LateralInsetMetres = 0.1f;
        internal const float LateralArrivalMetres = 0.05f;
        // Route positions inside the arrival disc are sampled at this arc-length spacing (PR #70 R1-F2).
        internal const float InDiscSampleMetres = 0.001f;
        // Kept clear of an opening's measured boundary when placing a disc in it.
        internal const float BoundaryMarginMetres = 0.0002f;
        internal const int MaxCentreSamples = 400;

        internal enum PathOutcome { None, Complete, Partial, Error }

        // PR #70 R1-F9: the identity of the order's planned strike.
        internal struct PlanIdentity
        {
            public bool Valid;
            public UnitEntityData Executor;
            public bool SingleAttack;
            public object Weapon;
            public float Reach;

            internal static PlanIdentity Of(UnitAttack attack)
            {
                var planned = attack == null || attack.AllAttacks.Count == 0 ? null : attack.PlannedAttack;
                return planned == null ? default(PlanIdentity) : new PlanIdentity
                {
                    Valid = true, Executor = attack.Executor, SingleAttack = attack.IsSingleAttack, Weapon = planned.Weapon, Reach = planned.WeaponRange
                };
            }

            internal bool Matches(PlanIdentity other) => Valid && other.Valid && ReferenceEquals(Executor, other.Executor) &&
                SingleAttack == other.SingleAttack && ReferenceEquals(Weapon, other.Weapon) && Math.Abs(Reach - other.Reach) <= 1e-4f;

            public override string ToString() => !Valid ? "<no plan>" : "executor=" + (Executor?.UniqueId ?? "<none>") + ",mode=" +
                (SingleAttack ? "single" : "ordinary") + ",weapon=" + (Weapon == null ? "<none>" : Weapon.GetHashCode().ToString("x")) + ",reach=" + Reach.ToString("R");
        }

        // A carrier proof: the route to the verified destination, the native arrival radius proven around it and the plan it was
        // proven for.
        internal sealed class Approach
        {
            public List<Vector3> Route;
            public float ArrivalRadius;
            public PlanIdentity Plan;
            // PR #70 R6-F4 (round 7): proven under the route-SEARCH ceiling of the restricted single move's one tick; a carrier made from it is
            // executable only through its first-tick decision.
            public bool FirstTick;
            // The source samples use the live connection and the later navigation vertices.
            // The carrier's vertex zero is the predecessor used by the native crossing plane.
            public List<Vector3> NativeRoute;
            public Vector3 CarrierStart;
            public float RouteMetres;
            public bool Provisional;
            public QualifiedTerminal? Terminal;
            public bool Lateral;
            public Vector3 QueryDestination;
            public Vector3 QueryOrigin;
            public Vector3 QueryTarget;
            public List<Approach> Alternatives;
            public int RemainingRedeliveries = MaxLateralQueries;
            public float DestinationMetres = float.NaN;
            public int SourceSegment;
            public List<ArrivalSample> RequiredArrivalSamples;
            public List<(Approach Carrier, Vector3 Target)> RefusedCarriers;
            public bool ReissueAtSelectedEndpoint;
            public bool InPlace;
            public bool ReplacedArrivedProjection;

            internal bool FreshQueryOnly;
            internal Vector3? ReplacementOriginTarget;
            internal bool ExploreLiveGoals;
            internal HashSet<(bool Specific, Vector3 Goal, Vector3 Origin, Vector3 Target, float Grant, bool Restricted)> RefreshedQueries;

            internal Approach ForFreshQuery()
            {
                var query = (Approach)MemberwiseClone();
                query.FreshQueryOnly = true;
                return query;
            }
        }

        internal enum ArrivalSampleRole { CurrentPose, Route, Disc, Settlement }

        internal readonly struct ArrivalSample
        {
            internal readonly Vector3 Point;
            internal readonly ArrivalSampleRole Role;
            internal readonly Vector3 Anchor;
            internal readonly IList<Vector3> Source;
            internal readonly int Segment;

            internal ArrivalSample(Vector3 point, ArrivalSampleRole role, Vector3 anchor, IList<Vector3> source, int segment)
            {
                Point = point;
                Role = role;
                Anchor = anchor;
                Source = source;
                Segment = segment;
            }
        }

        internal sealed class Result
        {
            public bool AdmissibleNow;
            public float PairRadius = float.NaN;
            public PathOutcome Path = PathOutcome.None;
            // The cost along the proven route to its destination; NaN unless a route is proven.
            public float RouteMetres = float.NaN;
            // Round 17 (R16-F4): the approved duration of a first-tick result (the candidate itself, never reconstructed from metres).
            public float Duration = float.NaN;
            // Reporting only (PR #70 R1-F1): the unbounded walk's first admissible point; never authorizes anything.
            public float DiagnosticReachMetres = float.NaN;
            public List<Vector3> Route;
            public float ArrivalRadius = float.NaN;
            public PlanIdentity Plan;
            public bool Lateral;
            public Vector3 QueryDestination;
            public Vector3 QueryOrigin;
            public Vector3 QueryTarget;
            public QualifiedTerminal? Terminal;
            public int Openings;
            public int LateralQueries;
            // Source sample geometry and the destination arc parameter used to build the carrier.
            public List<Vector3> NativeRoute;
            public Vector3 CarrierStart;
            public bool ExactStopOnly;
            public bool DeliveryMatches;
            // Every required arrival sample passed, but at least one needed a
            // different height on the live connection. Only an actual strike
            // stop can use this carrier; it has no ordinary route proof.
            public bool ArrivalNeedsExactStop;
            public float DestinationMetres = float.NaN;
            public int SourceSegment;
            public ArrivalSample? FailedArrivalSample;
            public string Detail = "<none>";
            public List<Approach> Alternatives;

            internal Approach ToApproach(bool firstTick) => new Approach
            {
                Route = Route, ArrivalRadius = ArrivalRadius, Plan = Plan, FirstTick = firstTick,
                NativeRoute = NativeRoute, CarrierStart = CarrierStart, RouteMetres = RouteMetres,
                DestinationMetres = DestinationMetres, SourceSegment = SourceSegment, Alternatives = Alternatives, Provisional = ExactStopOnly,
                Terminal = Terminal, Lateral = Lateral, QueryDestination = QueryDestination, QueryOrigin = QueryOrigin,
                QueryTarget = QueryTarget
            };

            public bool RouteComplete => Path == PathOutcome.Complete;
            // A usable executable route: native Complete, a destination within the grant and a proven arrival radius.
            public bool RouteProven => Path == PathOutcome.Complete && Route != null && Route.Count >= 2 && ArrivalRadius > 0f && !float.IsNaN(RouteMetres);
        }

        // budgetMetres: the mount's remaining grant (no destination beyond it). established: the destination verified when the click
        // was planned, re-examined on this route (review R7-F1). singleAttack: the planning mode of the order (ordinary: false).
        internal static Result Evaluate(UnitEntityData rider, UnitEntityData mount, UnitEntityData target, float budgetMetres, Vector3? established = null,
            bool singleAttack = false, bool firstTickOnly = false, Approach establishedChoice = null)
        {
            var result = new Result();
            if (rider?.View == null || mount?.View == null || target?.View == null) { result.Detail = "unavailable"; return result; }
            var probe = new MountedPairSingleAttack(target, rider, mount, true, singleAttack);
            probe.Init(rider);
            result.Plan = PlanIdentity.Of(probe);
            result.AdmissibleNow = probe.EvaluateCurrentNativeAdmission() == MountedPairNativeAdmissionState.Admitted;
            result.PairRadius = probe.PairApproachRadius;
            if (result.AdmissibleNow) { result.Detail = "in-range"; return result; }
            if (float.IsNaN(result.PairRadius) || result.PairRadius <= 0f) { result.Detail = "no-radius"; return result; }
            var agent = mount.View.AgentASP;
            if (agent == null) { result.Detail = "no-agent"; return result; }
            var budget = Math.Max(0f, budgetMetres);
            var origin = mount.Position;
            var admits = GroundedRouteAdmission(mount, probe);
            var liveAdmits = GroundedRouteAdmission(mount, probe, origin);
            Func<Vector3, Vector3, bool> settles = (end, travel) => SettlementAdmits(probe, end, travel, mount.FlyHeight);
            List<Vector3> points;
            var queryOrigin = agent.transform.position;
            var outcome = Query(agent, target.Position, result.PairRadius, true, probe.GetTargetLOSObjectId(), out points);
            result.Path = outcome;
            if (outcome == PathOutcome.None) { result.Detail = "agent-busy"; return result; }
            var why = "route-" + outcome.ToString().ToLowerInvariant();
            var attempted = establishedChoice == null ? null : new List<(bool Lateral, Vector3 Goal)> { (false, target.Position) };
            var provisional = new List<Result>();
            var choices = new List<Result>();
            if (outcome == PathOutcome.Complete)
            {
                var selected = QualifyRoute(points, false, target.Position, queryOrigin, out why);
                if (selected != null) return WithAlternatives(selected);
            }
            // A proven ordinary route retains preference. Pending candidates
            // from any complete query remain available for a deciding tick.
            foreach (var candidate in CurrentLateralGoals())
            {
                if (result.LateralQueries >= MaxLateralQueries) break;
                result.LateralQueries++;
                attempted?.Add((true, candidate));
                queryOrigin = agent.transform.position;
                if (Query(agent, candidate, LateralArrivalMetres, false, 0, out var lateral) != PathOutcome.Complete) continue;
                var selected = QualifyRoute(lateral, true, candidate, queryOrigin, out _);
                if (selected != null) return WithAlternatives(selected);
            }
            if (choices.Count > 0 || provisional.Count > 0)
            {
                var selected = choices.Count > 0 ? choices[0] : provisional[0];
                return WithAlternatives(selected);
            }

            IEnumerable<Vector3> CurrentLateralGoals()
            {
                Approach saved = null;
                if (establishedChoice != null)
                {
                    // Reserve one slot for the established flank. The other
                    // slots follow the current visibility tiers, even if the
                    // earlier click retained a full set of provisional goals.
                    saved = CanOffer(establishedChoice) ? establishedChoice : null;
                    if (saved == null && establishedChoice.Alternatives != null)
                        foreach (var option in establishedChoice.Alternatives)
                        {
                            if (!CanOffer(option)) continue;
                            if (saved == null || saved.Provisional && !option.Provisional) saved = option;
                            if (!saved.Provisional) break;
                        }
                }

                foreach (var candidate in LateralCandidates(origin, target.Position, result.PairRadius, admits, saved?.QueryDestination))
                    yield return candidate;

                bool CanOffer(Approach option) => option.Lateral && option.Plan.Matches(result.Plan);
            }

            Result WithAlternatives(Result selected)
            {
                var unused = new List<Approach>();
                var acceptedChoice = selected.ToApproach(true);
                AddChoices(choices);
                AddChoices(provisional);
                if (establishedChoice != null)
                {
                    KeepUnqueried(establishedChoice);
                    if (establishedChoice.Alternatives != null)
                        foreach (var saved in establishedChoice.Alternatives) KeepUnqueried(saved);
                }
                if (unused.Count != 0) selected.Alternatives = unused;

                void AddChoices(List<Result> candidates)
                {
                    foreach (var choice in candidates)
                    {
                        if (ReferenceEquals(choice, selected)) continue;
                        var next = choice.ToApproach(true);
                        if (SameRequery(next, acceptedChoice, target.Position) &&
                            SameStoppingChoice(next, acceptedChoice)) continue;
                        unused.Add(next);
                    }
                }
                void KeepUnqueried(Approach saved)
                {
                    // A fresh result supersedes the previous geometry of its
                    // own query. A query outside this pass's ordering remains
                    // a retained goal and still needs its own fresh response.
                    if (!saved.Plan.Matches(result.Plan)) return;
                    foreach (var seen in attempted)
                        if (SameQuery(saved, seen.Lateral, seen.Goal, target.Position)) return;
                    unused.Add(saved);
                }

                selected.LateralQueries = result.LateralQueries;
                if (selected.Lateral || selected.ExactStopOnly || firstTickOnly)
                    selected.Detail = (selected.Lateral ? "lateral-" : "") + selected.Detail + ";lateralQueries=" + result.LateralQueries;
                return selected;
            }

            Result QualifyRoute(List<Vector3> queried, bool lateral, Vector3 queryDestination, Vector3 currentQueryOrigin, out string failure)
            {
                var listedStart = queried[0];
                var geometry = FromLiveConnection(queried, origin);
                if (!QueryCanIssue(geometry, origin, budget))
                {
                    failure = "route-inside-arrival-proximity";
                    return null;
                }
                var discovery = RouteAdmission(geometry, admits, firstTickOnly ? liveAdmits : admits);
                var route = new Result { Path = PathOutcome.Complete, Plan = result.Plan, PairRadius = result.PairRadius,
                    Lateral = lateral, QueryDestination = queryDestination, QueryOrigin = currentQueryOrigin, QueryTarget = target.Position };
                var anchor = established;
                var occurrence = 0;
                if (establishedChoice != null)
                {
                    if (established.HasValue && SameQuery(establishedChoice, lateral, queryDestination, target.Position))
                        occurrence = EstablishedSourceLeg(establishedChoice, geometry, established.Value);
                    if (occurrence == 0) anchor = null;
                }
                var smaller = new List<Result>();
                var proven = TryApproach(geometry, listedStart, budget, discovery, firstTickOnly ? null : settles,
                    anchor, route, out failure, smaller, occurrence);
                var primary = proven && !EndpointWouldArrive(route.Route, route.ArrivalRadius, origin) ? route : null;
                smaller.RemoveAll(candidate => EndpointWouldArrive(candidate.Route, candidate.ArrivalRadius, origin));
                if (primary == null && smaller.Count > 0)
                {
                    primary = smaller[0];
                    smaller.RemoveAt(0);
                }
                if (primary != null)
                {
                    if (firstTickOnly) choices.Add(primary);
                    choices.AddRange(smaller);
                    if (!firstTickOnly && lateral && provisional.Count > 0)
                        primary.Detail += ";bypassed=" + (provisional[0].Lateral ? "lateral-" : "direct-") + provisional[0].Detail;
                }
                else
                {
                    route.DiagnosticReachMetres = DiagnosticReach(geometry, discovery);
                    if (!lateral) result.DiagnosticReachMetres = route.DiagnosticReachMetres;
                }
                foreach (var exact in ExactStopCandidates(geometry, listedStart, origin, mount.FlyHeight, budget, anchor,
                    probe, route, firstTickOnly, agent.MoveDirection, target.Position, occurrence, smaller))
                {
                    if (!EndpointWouldArrive(exact.Route, exact.ArrivalRadius, origin) &&
                        (primary == null || primary.ArrivalRadius != exact.ArrivalRadius || !SameCarrierGeometry(primary.Route, exact.Route)))
                        provisional.Add(exact);
                }
                if (establishedChoice != null)
                {
                    var ceiling = MeasuredSearchCeiling(geometry, budget);
                    RestoreChoice(establishedChoice);
                    if (establishedChoice.Alternatives != null)
                        foreach (var saved in establishedChoice.Alternatives) RestoreChoice(saved);

                    void RestoreChoice(Approach saved)
                    {
                        if (!saved.Plan.Matches(result.Plan) || !SameQuery(saved, lateral, queryDestination, target.Position)) return;
                        var projected = ProjectStop(saved, geometry, listedStart, origin, budget, ceiling, route, true, out _);
                        if (projected == null) return;
                        foreach (var existing in provisional)
                            if (existing.ArrivalRadius == projected.ArrivalRadius && existing.SourceSegment == projected.SourceSegment &&
                                existing.DestinationMetres == projected.DestinationMetres && existing.Lateral == lateral &&
                                SameWaypoint(existing.QueryDestination, queryDestination) && SameRepresentedRoute(existing.NativeRoute, geometry) &&
                                SameRepresentedRoute(existing.Route, projected.Route)) return;
                        provisional.Add(projected);
                    }
                }
                return firstTickOnly ? null : primary;
            }

            result.Path = outcome;
            result.Detail = why + (float.IsNaN(result.DiagnosticReachMetres) ? "" : "(diagnosticReach=" + result.DiagnosticReachMetres.ToString("R") + ")") +
                ";lateralQueries=" + result.LateralQueries;
            return result;
        }

        internal static bool SameCarrierGeometry(IList<Vector3> first, IList<Vector3> second)
        {
            if (first.Count != second.Count) return false;
            for (var i = 0; i < first.Count; i++)
                if (!(GeometryUtils.MechanicsDistance(first[i], second[i]) <= 1e-6f &&
                    Math.Abs(first[i].y - second[i].y) <= 1e-6f)) return false;
            return true;
        }

        internal static bool ApproachWouldArrive(Approach approach, Vector3 origin) =>
            approach?.InPlace != true && EndpointWouldArrive(approach?.Route, approach?.ArrivalRadius ?? 0f, origin);

        private static bool EndpointWouldArrive(IList<Vector3> route, float radius, Vector3 origin) =>
            route != null && route.Count >= 2 && radius > 0f && GeometryUtils.SqrMechanicsDistance(route[route.Count - 1], origin) <= radius * radius;

        private static bool QueryCanIssue(IList<Vector3> geometry, Vector3 origin, float grant)
        {
            if (geometry.Count < 2 || !(grant > 0f)) return false;
            var smallestRadius = ArrivalRadii[ArrivalRadii.Length - 1];
            var bound = MeasuredSearchCeiling(geometry, grant);
            if (!(bound > 0f)) return false;
            PointAt(geometry, bound, out _, out _, out var affordablePrefix);
            if (affordablePrefix == null) return false;
            // A planar disc is convex. If its vertices all lie within the
            // minimum native radius, every point on this prefix is arrived.
            for (var i = 1; i < affordablePrefix.Count; i++)
                if (GeometryUtils.SqrMechanicsDistance(affordablePrefix[i], origin) > smallestRadius * smallestRadius) return true;
            return false;
        }

        internal static bool SameRequery(Approach left, Approach right, Vector3 target) =>
            SameQuery(left, right.Lateral || right.ReissueAtSelectedEndpoint, RequeryPoint(right, target), target);

        private static bool SameQuery(Approach saved, bool specificGoal, Vector3 destination, Vector3 target) =>
            (saved.Lateral || saved.ReissueAtSelectedEndpoint) == specificGoal &&
            SameWaypoint(RequeryPoint(saved, target), destination);

        private static Vector3 RequeryPoint(Approach choice, Vector3 target) =>
            choice.ReissueAtSelectedEndpoint ? choice.Route[choice.Route.Count - 1] : choice.Lateral ? choice.QueryDestination : target;

        internal static bool WasRefused(Approach candidate, IList<(Approach Carrier, Vector3 Target)> refused, Vector3 target)
        {
            if (refused == null) return false;
            foreach (var old in refused)
                if (CorrespondenceStep() && old.Target.Equals(target) && SameRequery(old.Carrier, candidate, target) &&
                    SameStoppingChoice(old.Carrier, candidate))
                    return true;
            return false;
        }

        private static bool SameStoppingChoice(Approach left, Approach right) =>
            left.ArrivalRadius == right.ArrivalRadius && left.DestinationMetres == right.DestinationMetres &&
            SameRepresentedRoute(left.Route, right.Route) && SameTravelledSource(left, right.NativeRoute);

        private static bool SameTravelledSource(Approach saved, IList<Vector3> source)
        {
            var old = saved.NativeRoute;
            var oldSegment = saved.SourceSegment;
            if (oldSegment < 1 || oldSegment >= old.Count) return false;
            if (SameRepresentedRoute(old, source)) return true;
            var endpoint = saved.Route[saved.Route.Count - 1];
            var occurrence = new List<int>();
            ChargeRouteWork(source);
            var representedStop = PointAt(source, saved.DestinationMetres, out _, out _, out var route, occurrence);
            if (route == null || !SameWaypoint(representedStop, endpoint)) return false;
            var segment = occurrence[occurrence.Count - 1];
            // Native terminals retain their complete waypoint-passage
            // provenance. Only generated carriers can ignore an identical
            // repeated source vertex that PointAt omitted.
            if (oldSegment == old.Count - 1 && SameWaypoint(old[oldSegment], endpoint) ||
                segment == source.Count - 1 && SameWaypoint(source[segment], endpoint)) return false;
            var i = 0;
            var j = 0;
            while (i < oldSegment && j < segment && CorrespondenceStep())
            {
                if (!SameWaypoint(old[i], source[j])) return false;
                do { i++; } while (i < oldSegment && CorrespondenceStep() && SameWaypoint(old[i], old[i - 1]));
                do { j++; } while (j < segment && CorrespondenceStep() && SameWaypoint(source[j], source[j - 1]));
            }
            return i == oldSegment && j == segment;
        }

        private static bool SameRepresentedRoute(IList<Vector3> left, IList<Vector3> right)
        {
            if (left.Count != right.Count) return false;
            for (var i = 0; i < left.Count && CorrespondenceStep(); i++)
                if (!SameWaypoint(left[i], right[i])) return false;
            return true;
        }

        internal static (bool Specific, Vector3 Goal, Vector3 Origin, Vector3 Target, float Grant, bool Restricted) QueryContext(
            Approach approach, Vector3 target, Vector3 origin, float grant, bool restricted) =>
            (approach.Lateral || approach.ReissueAtSelectedEndpoint, RequeryPoint(approach, target), origin, target, grant, restricted);

        internal enum RequeryFailure { Choice, Query, Request }

        // Re-establish the saved query and project the selected endpoint on
        // the current complete source before issuing a replacement.
        internal static Approach Requalify(Approach previous, UnitEntityData rider, UnitEntityData mount, UnitEntityData target,
            float grant, bool restricted, out RequeryFailure failure)
        {
            failure = RequeryFailure.Request;
            var agent = mount.View?.AgentASP;
            if (agent == null) return null;
            var probe = new MountedPairSingleAttack(target, rider, mount, true, false);
            probe.Init(rider);
            var plan = PlanIdentity.Of(probe);
            if (!plan.Matches(previous.Plan)) return null;
            failure = RequeryFailure.Choice;
            var selected = previous.Route == null ? (Vector3?)null : previous.Route[previous.Route.Count - 1];
            var specificGoal = previous.Lateral || previous.ReissueAtSelectedEndpoint;
            var destination = RequeryPoint(previous, target.Position);
            var queryOrigin = agent.transform.position;
            if (previous.FreshQueryOnly)
            {
                if (previous.RefreshedQueries == null)
                    previous.RefreshedQueries = new HashSet<(bool, Vector3, Vector3, Vector3, float, bool)>();
                if (!previous.RefreshedQueries.Add(QueryContext(previous, target.Position, queryOrigin, grant, restricted)))
                    return null;
            }
            if (Query(agent, destination, specificGoal ? LateralArrivalMetres : probe.PairApproachRadius, !specificGoal,
                specificGoal ? 0 : probe.GetTargetLOSObjectId(), out var points) != PathOutcome.Complete)
            {
                failure = RequeryFailure.Query;
                return null;
            }
            var geometry = FromLiveConnection(points, mount.Position);
            if (!QueryCanIssue(geometry, mount.Position, grant))
            {
                // No endpoint on this Complete response can issue a moving point command.
                failure = RequeryFailure.Query;
                return null;
            }
            var ceiling = MeasuredSearchCeiling(geometry, grant);
            var refused = previous.RefusedCarriers;
            var primary = new Result { Path = PathOutcome.Complete, Plan = plan, PairRadius = probe.PairApproachRadius,
                Lateral = specificGoal, QueryDestination = destination, QueryOrigin = queryOrigin, QueryTarget = target.Position };
            var projectedArrived = false;
            var qualified = previous.FreshQueryOnly ? null : Project(previous, out projectedArrived);
            // A projected choice and stopping choices on the new geometry
            // are independent. Keep the qualified occurrence in preference,
            // while sampling the fresh response within the existing bounds.
            var settles = new Func<Vector3, Vector3, bool>((end, travel) => SettlementAdmits(probe, end, travel, mount.FlyHeight));
            var nav = GroundedRouteAdmission(mount, probe);
            var live = GroundedRouteAdmission(mount, probe, mount.Position);
            var discovery = RouteAdmission(geometry, nav, restricted ? live : nav);
            var fresh = new List<Result>();
            var occurrence = selected.HasValue ? EstablishedSourceLeg(previous, geometry, selected.Value) : 0;
            var established = occurrence > 0 ? selected : null;
            if (TryApproach(geometry, points[0], grant, discovery, restricted ? null : settles,
                established, primary, out _, fresh, occurrence))
                fresh.Insert(0, primary);
            fresh.AddRange(ExactStopCandidates(geometry, points[0], mount.Position, mount.FlyHeight, grant,
                established, probe, primary, restricted, agent.MoveDirection, target.Position, occurrence, fresh.ToArray()));
            var alternatives = new List<Approach>();
            foreach (var option in fresh)
            {
                if (!EndpointWouldArrive(option.Route, option.ArrivalRadius, mount.Position))
                    Retain(option.ToApproach(true));
            }
            if (previous.Alternatives != null)
            {
                foreach (var choice in previous.Alternatives)
                {
                    // Establish each relevant sibling on this same Complete
                    // response. A different query has its own qualification.
                    if (SameRequery(choice, previous, target.Position))
                        Retain(Project(choice, out _));
                    else
                        alternatives.Add(choice);
                }
            }
            if (qualified == null) return null;
            qualified.ReplacedArrivedProjection = projectedArrived;
            qualified.RequiredArrivalSamples = previous.RequiredArrivalSamples;
            qualified.RefusedCarriers = refused;
            qualified.RefreshedQueries = previous.RefreshedQueries;
            qualified.ExploreLiveGoals = previous.ExploreLiveGoals;
            qualified.Alternatives = alternatives;
            qualified.RemainingRedeliveries = previous.RemainingRedeliveries;
            return qualified;

            Approach Project(Approach saved, out bool arrived)
            {
                arrived = false;
                if (saved.Route == null) return null; // A query-only goal has no established stop to project.
                var projected = ProjectStop(saved, geometry, points[0], mount.Position, grant, ceiling, primary,
                    ReferenceEquals(saved, previous), out arrived);
                if (projected != null) projected.ExactStopOnly = saved.Provisional;
                var candidate = projected?.ToApproach(true);
                return candidate == null || WasRefused(candidate, refused, target.Position) ? null : candidate;
            }

            void Retain(Approach choice)
            {
                if (choice == null || WasRefused(choice, refused, target.Position)) return;
                if (qualified == null)
                {
                    qualified = choice;
                    return;
                }
                if (SameStoppingChoice(qualified, choice)) return;
                foreach (var old in alternatives)
                    if (SameRequery(old, choice, target.Position) && SameStoppingChoice(old, choice)) return;
                alternatives.Add(choice);
            }
        }

        // PR-2 round 65: route correspondence, from here to SameSourcePrefix, runs only inside an admission or redelivery decision
        // that owns one MountedCorrespondenceWork allowance. Every loop iteration and every bisection step below is one charged
        // step; exhaustion ends the owning decision, while an undecided search still returns its ordinary ambiguous result.
        // Round 66: the saved-choice comparisons above (WasRefused, SameTravelledSource, SameRepresentedRoute) are charged the
        // same way, and each route-sized scan or copy that matches the saved stop pays its vertex count first. Every charge
        // precedes the work it pays for.
        private static bool CorrespondenceStep()
        {
            MountedCorrespondenceWork.Charge();
            return true;
        }

        // Round 66 (Pro): a route-sized scan or copy pays its vertex count before it runs.
        private static void ChargeRouteWork(IList<Vector3> route) => MountedCorrespondenceWork.Charge(route?.Count ?? 0);

        private static Result ProjectStop(Approach saved, IList<Vector3> geometry, Vector3 listedStart, Vector3 origin,
            float grant, float ceiling, Result query, bool selected, out bool arrived)
        {
            arrived = false;
            var point = saved.Route[saved.Route.Count - 1];
            var reissueAtEndpoint = saved.ReissueAtSelectedEndpoint && SameWaypoint(geometry[geometry.Count - 1], point);
            if (reissueAtEndpoint) ChargeRouteWork(geometry);
            var arc = reissueAtEndpoint ? RouteLength(geometry) : ReissueArc(saved, geometry, point);
            var projectedSelected = selected && !(arc > 0f);
            var occurrence = 0;
            if (!(arc > 0f))
            {
                occurrence = selected ? SelectedStopOccurrence(saved, geometry, point) : EstablishedSourceLeg(saved, geometry, point);
                if (occurrence > 0)
                {
                    ChargeRouteWork(geometry);
                    arc = ArcLengthOf(geometry, point, occurrence);
                }
            }
            var segments = selected ? new List<int>() : null;
            List<Vector3> route = null;
            var inCeiling = arc > 0f && arc <= ceiling;
            if (inCeiling) ChargeRouteWork(geometry);
            var endpoint = inCeiling ? PointAt(geometry, arc, out _, out _, out route, segments) : default;
            if (selected && (route == null || endpoint.x != point.x || endpoint.z != point.z ||
                projectedSelected && (segments.Count == 0 || segments[segments.Count - 1] != occurrence)))
            {
                if (occurrence == 0) occurrence = SelectedStopOccurrence(saved, geometry, point);
                var exactArc = ExactPlanarStopArc(geometry, occurrence, point, ceiling);
                if (exactArc > 0f)
                {
                    arc = exactArc;
                    segments.Clear();
                    ChargeRouteWork(geometry);
                    endpoint = PointAt(geometry, arc, out _, out _, out route, segments);
                    if (route == null || segments[segments.Count - 1] != occurrence ||
                        endpoint.x != point.x || endpoint.z != point.z) return null;
                }
            }
            if (route != null) ChargeRouteWork(route);
            if (route == null || route.Count < 2 || RouteLength(route) > grant ||
                projectedSelected && (segments[segments.Count - 1] != occurrence ||
                    endpoint.x != point.x || endpoint.z != point.z)) return null;
            arrived = EndpointWouldArrive(route, saved.ArrivalRadius, origin);
            if (arrived) return null;
            var projected = new Result { Path = PathOutcome.Complete, Plan = query.Plan, PairRadius = query.PairRadius,
                Lateral = query.Lateral, QueryDestination = query.QueryDestination, QueryOrigin = query.QueryOrigin, QueryTarget = query.QueryTarget,
                ExactStopOnly = true };
            ChargeRouteWork(route);
            ChargeRouteWork(geometry);
            SetApproachGeometry(projected, geometry, listedStart, route, arc, saved.ArrivalRadius);
            projected.Detail = "reprojected-established-stop(destination=" + arc.ToString("R") + ")";
            return projected;
        }

        // Search only the confirmed occurrence's representable arcs. This
        // is the same interpolation used by PointAt, including its explicit
        // source vertex at the segment boundary.
        private static float ExactPlanarStopArc(IList<Vector3> route, int occurrence, Vector3 point, float ceiling)
        {
            if (occurrence < 1 || occurrence >= route.Count) return float.NaN;
            var travelled = 0f;
            for (var i = 1; i < occurrence && CorrespondenceStep(); i++)
                travelled += GeometryUtils.MechanicsDistance(route[i - 1], route[i]);
            var from = route[occurrence - 1];
            var to = route[occurrence];
            var length = GeometryUtils.MechanicsDistance(from, to);
            var end = travelled + length;
            var lastArc = Math.Min(end, ceiling);
            if (!(lastArc > travelled)) return float.NaN;
            if (lastArc == end && to.x == point.x && to.z == point.z) return end;
            var low = BitConverter.ToInt32(BitConverter.GetBytes(travelled), 0) + 1;
            var high = BitConverter.ToInt32(BitConverter.GetBytes(lastArc), 0) + (lastArc < end ? 1 : 0);
            if (low >= high) return float.NaN;
            Vector3 At(float arc) => Vector3.Lerp(from, to, (arc - travelled) / length);
            if (!MatchRepresentableAxis(ref low, ref high, point.x, from.x, to.x, arc => At(arc).x) ||
                !MatchRepresentableAxis(ref low, ref high, point.z, from.z, to.z, arc => At(arc).z)) return float.NaN;
            return BitConverter.ToSingle(BitConverter.GetBytes(low), 0);
        }

        // Preserve an unchanged arc or the occurrence on a corresponding
        // ordered route. Vertex zero can legitimately track the new origin.
        // When correspondence cannot be established, discovery runs again.
        private static float ReissueArc(Approach previous, IList<Vector3> source, Vector3 point)
        {
            var old = previous.NativeRoute;
            if (SameTravelledSource(previous, source)) return previous.DestinationMetres;
            var segment = previous.SourceSegment;
            if (source.Count != old.Count || segment < 1 || segment >= source.Count) return float.NaN;
            var travelled = 0f;
            for (var i = 1; i < source.Count && CorrespondenceStep(); i++)
            {
                if (GeometryUtils.MechanicsDistance(old[i], source[i]) > EstablishedToleranceMetres ||
                    Math.Abs(old[i].y - source[i].y) > EstablishedToleranceMetres) return float.NaN;
                if (i < segment) travelled += GeometryUtils.MechanicsDistance(source[i - 1], source[i]);
            }
            var from = source[segment - 1];
            var to = source[segment];
            var chord = to - from;
            var oldChord = old[segment] - old[segment - 1];
            if (chord.x * oldChord.x + chord.z * oldChord.z <= 0f) return float.NaN;
            foreach (var t in OnSegment(point, from, to))
                return travelled + GeometryUtils.MechanicsDistance(from, to) * t;
            return float.NaN;
        }

        // The selected stop may keep its world endpoint when a new live
        // connection changes the arc. First identify its ordered arrival run
        // independently of unused vertices and of native terminal authority.
        private static int SelectedStopOccurrence(Approach saved, IList<Vector3> source, Vector3 point)
        {
            var old = saved.NativeRoute;
            var segment = saved.SourceSegment;
            if (segment < 1 || segment >= old.Count) return 0;
            var first = DirectedRunFirst(old, segment, preserveElevation: true);
            var ordered = EstablishedSourceLeg(old, segment, source, point, index =>
                SameArrivalPrefix(old, first - 1, source, DirectedRunFirst(source, index, preserveElevation: true) - 1,
                    allowLiveOrigin: true));
            if (ordered != 0) return ordered;

            // A fresh route can omit already travelled geometry before
            // the selected stop. Match its remaining ordered suffix and
            // identify a directed visit on each source at the saved stop.
            var original = ArrivalChordWitnesses(old, segment, preserveElevation: true);
            var oldVisit = UniqueDirectedStopLeg(old, point, old, original);
            if (oldVisit == 0 || !SameStopPassage(old, oldVisit, segment, point)) return 0;
            var reached = source[0];
            var reachedSuffixes = new Dictionary<int, bool>();
            var fresh = UniqueDirectedStopLeg(source, point, old, original, HasReachedSuffix);
            return fresh != 0 && HasReachedSuffix(fresh) ? fresh : 0;

            bool HasReachedSuffix(int occurrence)
            {
                if (reachedSuffixes.TryGetValue(occurrence, out var matched)) return matched;
                var freshRuns = ArrivalChordWitnesses(source, occurrence, preserveElevation: true);
                for (var i = 0; i < segment && !matched && CorrespondenceStep(); i++)
                {
                    var atWaypoint = SameWaypoint(old[i], reached);
                    foreach (var anchor in QualifiedArrivalAnchors(old, i, reached, atWaypoint))
                        if (MatchesReachedSuffix(occurrence, freshRuns, i, anchor, atWaypoint))
                        {
                            matched = true;
                            break;
                        }
                }
                reachedSuffixes.Add(occurrence, matched);
                return matched;
            }

            bool MatchesReachedSuffix(int occurrence, List<(int First, int Witness)> freshRuns, int i, int anchor,
                bool atWaypoint)
            {
                var remaining = new List<Vector3>();
                for (var j = anchor; j < old.Count && CorrespondenceStep(); j++) remaining.Add(old[j]);
                var last = segment - anchor;
                var remainingRuns = ArrivalChordWitnesses(remaining, last, preserveElevation: true);
                IList<Vector3> comparison = source;
                var end = occurrence;
                var comparisonRuns = freshRuns;
                var reachedIndex = 0;
                if (anchor < i || !atWaypoint)
                {
                    // Keep the originally qualified chord through the live
                    // origin. The prepended vertices are correspondence
                    // evidence only and are outside the travelled intervals.
                    var withAnchor = new List<Vector3>();
                    var preceding = atWaypoint ? i : i + 1;
                    for (var j = anchor; j < preceding && CorrespondenceStep(); j++) withAnchor.Add(old[j]);
                    reachedIndex = withAnchor.Count;
                    ChargeRouteWork(source);
                    withAnchor.AddRange(source);
                    comparison = withAnchor;
                    end = occurrence + reachedIndex;
                    comparisonRuns = ArrivalChordWitnesses(comparison, end, preserveElevation: true);
                }
                var leftAnchors = new ArrivalAnchorIndex(remaining, last, preserveElevation: true);
                var rightAnchors = new ArrivalAnchorIndex(comparison, end, preserveElevation: true);
                var leftWitnesses = PrepareArrivalWitnesses(remaining, remainingRuns);
                var rightWitnesses = PrepareArrivalWitnesses(comparison, comparisonRuns);
                foreach (var left in leftWitnesses)
                foreach (var right in rightWitnesses)
                {
                    CorrespondenceStep();
                    if (!MatchArrivalRun(leftAnchors, left, rightAnchors, right,
                        out var leftFirst, out var rightFirst, out var leftChord, out var rightChord)) continue;
                    var leftStart = leftFirst - 1 <= i - anchor ? reached : leftChord.Start;
                    var rightStart = rightFirst - 1 <= reachedIndex ? reached : rightChord.Start;
                    if (OverlapsForward(leftStart, point, rightStart, point, leftChord.End - leftChord.Start) &&
                        SameArrivalPrefix(remaining, leftFirst - 1, comparison, rightFirst - 1)) return true;
                }
                return false;
            }
        }

        private static IEnumerable<int> QualifiedArrivalAnchors(IList<Vector3> source, int before, Vector3 reached,
            bool atWaypoint)
        {
            if (!atWaypoint)
            {
                var from = source[before];
                var to = source[before + 1];
                double x = (double)to.x - from.x, z = (double)to.z - from.z;
                var along = ((double)reached.x - from.x) * x + ((double)reached.z - from.z) * z;
                if (!(along > 0d && along < x * x + z * z))
                {
                    // A represented reached point can round to a waypoint's
                    // X/Z while advancing in height along the original 3D
                    // chord. Its directed 3D progress may identify the edge.
                    // The 3D subdivision test below still decides membership,
                    // so a separate floor at the same X/Z is not an anchor.
                    double y = (double)to.y - from.y;
                    var along3 = along + ((double)reached.y - from.y) * y;
                    if (!(along3 > 0d && along3 < x * x + y * y + z * z)) yield break;
                }
            }
            var seen = new HashSet<int>();
            foreach (var run in ArrivalChordWitnesses(source, before + 1, preserveElevation: true))
            {
                CorrespondenceStep();
                var anchor = run.First - 1;
                if ((atWaypoint || SubdivisionOfChord(reached, source[anchor], source[run.Witness])) &&
                    seen.Add(anchor)) yield return anchor;
            }
        }

        private static int UniqueDirectedStopLeg(IList<Vector3> source, Vector3 point, IList<Vector3> original,
            List<(int First, int Witness)> originalRuns, Func<int, bool> reachedSuffix = null)
        {
            var selected = 0;
            var atSavedHeight = 0;
            var last = 0;
            var lastHeight = float.NaN;
            var ambiguous = false;
            var ambiguousAtSavedHeight = false;
            var currentVisitMatchesHeight = false;
            for (var i = 1; i < source.Count && CorrespondenceStep(); i++)
            {
                var start = source[i - 1];
                var end = source[i];
                // A nearby projection or a point-only crossing does not
                // identify another passage on the selected directed chord.
                if (point.x < Math.Min(start.x, end.x) || point.x > Math.Max(start.x, end.x) ||
                    point.z < Math.Min(start.z, end.z) || point.z > Math.Max(start.z, end.z)) continue;
                var arc = ExactPlanarStopArc(source, i, point, float.PositiveInfinity);
                if (!(arc > 0f)) continue;
                bool SharesOriginalChord(Vector3 from, Vector3 to) => originalRuns.Exists(run => CorrespondenceStep() &&
                    SharesRepresentedLine(original[run.First - 1], original[run.Witness], from, to));

                // A local edge may be rounded against a fresh longer chord,
                // or it may need to recover the original reached anchor.
                // Keep every supported passage in the ambiguity check. The
                // caller still requires the selected passage's ordered suffix.
                if (!SharesOriginalChord(start, end) &&
                    (reachedSuffix == null ||
                        !ArrivalChordWitnesses(source, i, preserveElevation: true).Exists(run => CorrespondenceStep() &&
                            SharesOriginalChord(source[run.First - 1], source[run.Witness])) &&
                        !reachedSuffix(i))) continue;
                ChargeRouteWork(source);
                var height = PointAt(source, arc, out _, out _, out _).y;
                if (last == 0 || !SameStopPassage(source, last, i, point) ||
                    Math.Abs(lastHeight - height) > EstablishedToleranceMetres)
                {
                    ambiguous |= selected != 0;
                    if (selected == 0) selected = i;
                    currentVisitMatchesHeight = false;
                }
                if (!currentVisitMatchesHeight && Math.Abs(point.y - height) <= EstablishedToleranceMetres)
                {
                    ambiguousAtSavedHeight |= atSavedHeight != 0;
                    if (atSavedHeight == 0) atSavedHeight = i;
                    currentVisitMatchesHeight = true;
                }
                last = i;
                lastHeight = height;
            }
            return ambiguous ? (ambiguousAtSavedHeight ? 0 : atSavedHeight) : selected;
        }

        private static bool SameStopPassage(IList<Vector3> source, int firstLeg, int secondLeg, Vector3 point)
        {
            // Rounding may reproduce a shared waypoint on both sides of
            // the boundary. A visit separated by actual travel is distinct.
            for (var i = Math.Min(firstLeg, secondLeg); i < Math.Max(firstLeg, secondLeg) && CorrespondenceStep(); i++)
                if (source[i].x != point.x || source[i].z != point.z) return false;
            return true;
        }

        private static int EstablishedSourceLeg(Approach previous, IList<Vector3> source, Vector3 point) =>
            EstablishedSourceLeg(previous.NativeRoute, previous.SourceSegment, source, point);

        private static int EstablishedSourceLeg(IList<Vector3> old, int index, IList<Vector3> source, Vector3 point,
            Func<int, bool> candidateOccurrence = null)
        {
            if (index < 1 || index >= old.Count) return 0;
            var original = old[index] - old[index - 1];
            var matched = 0;
            var matchedAtPriorHeight = 0;
            var ambiguous = false;
            var ambiguousAtPriorHeight = false;
            for (var i = 1; i < source.Count && CorrespondenceStep(); i++)
            {
                var start = source[i - 1];
                var end = source[i];
                var chord = end - start;
                if (!(chord.x * original.x + chord.z * original.z > 0f)) continue;
                foreach (var t in OnSegment(point, start, end))
                {
                    if (candidateOccurrence != null && !candidateOccurrence(i)) continue;
                    if (candidateOccurrence == null && i == index && SameSourcePrefix(old, source, i)) return i;
                    ambiguous |= matched != 0;
                    matched = i;
                    if (Math.Abs(point.y - (start.y + chord.y * t)) <= EstablishedToleranceMetres)
                    {
                        ambiguousAtPriorHeight |= matchedAtPriorHeight != 0;
                        matchedAtPriorHeight = i;
                    }
                }
            }
            // Old height disambiguates overlapping occurrences only. An
            // identifiable leg supplies its own fresh projection and height.
            return ambiguous ? (ambiguousAtPriorHeight ? 0 : matchedAtPriorHeight) : matched;
        }

        // Centre contact alone cannot associate a side sample with a
        // crossing arrival leg. Verify directed common length independently
        // before applying the ordered occurrence test.
        private static bool SharesDirectedOccurrence(ArrivalSample sample, IList<Vector3> current, int currentEnd, Vector3 centre)
        {
            var old = sample.Source;
            var oldEnd = sample.Segment;
            if (oldEnd < 1 || oldEnd >= old.Count || currentEnd < 1 || currentEnd >= current.Count) return false;
            if (SharesSingleForwardVisit(old, oldEnd, sample.Anchor, current, currentEnd, centre)) return true;

            // Decide what holds for every witness pair before constructing
            // any. Each witness chord contains its route's selected edge and
            // stays within single-precision interpolation rounding of the
            // vertices it travels. Runs that stay farther apart than that
            // envelope, or whose selected edges diverge beyond it, share no
            // represented line under any witness or anchor substitution.
            var oldPoints = ReadRoute(old);
            var currentPoints = ReadRoute(current);
            var oldEnvelope = new ArrivalRunEnvelope(oldPoints, oldEnd);
            var currentEnvelope = new ArrivalRunEnvelope(currentPoints, currentEnd);
            if (ArrivalRunEnvelope.Disjoint(oldEnvelope, currentEnvelope)) return false;

            // An earlier edge can revisit an arrival interval only where the
            // same route's later travel projects positively into that edge,
            // and it can share a qualified chord only if its own run is not
            // disjoint from an arrival run. These facts belong to the routes,
            // not to a witness. With no such edge on either route no pair can
            // find an earlier overlap, so the first shared pair decides.
            var oldRevisits = new EarlierRevisits(oldPoints, oldEnd, sample.Anchor, oldEnvelope, currentEnvelope);
            var currentRevisits = new EarlierRevisits(currentPoints, currentEnd, centre, oldEnvelope, currentEnvelope);
            var revisitPossible = oldRevisits.Any || currentRevisits.Any;

            // A common prefix and an anchor substitution both start from a
            // waypoint that both routes list exactly. Without one, an earlier
            // overlap decides; with some, only pairs through them can still
            // establish a prefix once an overlap is known.
            var sharedWaypoints = new HashSet<(float X, float Y, float Z)>();
            if (revisitPossible)
            {
                var oldWaypoints = new HashSet<(float X, float Y, float Z)>();
                for (var i = 0; i <= oldEnd && CorrespondenceStep(); i++) oldWaypoints.Add(WaypointKey(oldPoints[i]));
                for (var i = 0; i <= currentEnd && CorrespondenceStep(); i++)
                    if (oldWaypoints.Contains(WaypointKey(currentPoints[i]))) sharedWaypoints.Add(WaypointKey(currentPoints[i]));
            }
            var oldEarlierRuns = new Dictionary<(int Edge, int First), List<(int First, int Witness)>>();
            var currentEarlierRuns = new Dictionary<(int Edge, int First), List<(int First, int Witness)>>();

            // Only the prefixes through the selected arrival centres can
            // identify the observed occurrence. An unused return cannot
            // make a travelled visit ambiguous.
            var oldWitnesses = new ArrivalWitnessSequence(old, oldEnd);
            var currentWitnesses = new ArrivalWitnessSequence(current, currentEnd);
            var oldAnchors = new ArrivalAnchorIndex(old, oldEnd, preserveElevation: false);
            var currentAnchors = new ArrivalAnchorIndex(current, currentEnd, preserveElevation: false);
            var prefixChecks = new HashSet<(int Old, int Current)>();
            var oldEarlier = new Dictionary<(int First, int OtherFirst), List<int>>();
            var currentEarlier = new Dictionary<(int First, int OtherFirst), List<int>>();
            var oldEnclosing = new Dictionary<(Vector3 Start, Vector3 End), List<(Vector3 Start, Vector3 End)>>();
            var currentEnclosing = new Dictionary<(Vector3 Start, Vector3 End), List<(Vector3 Start, Vector3 End)>>();
            var shared = false;
            var earlierOverlap = false;
            for (var a = 0; CorrespondenceStep() && oldWitnesses.TryGet(a, out var oldRun); a++)
            for (var b = 0; CorrespondenceStep() && currentWitnesses.TryGet(b, out var currentRun); b++)
            {
                if (earlierOverlap && !sharedWaypoints.Contains(WaypointKey(oldRun.Start)) &&
                    !sharedWaypoints.Contains(WaypointKey(currentRun.Start))) continue;
                if (!MatchArrivalRun(oldAnchors, oldRun, currentAnchors, currentRun,
                    out var oldFirst, out var currentFirst, out var oldChord, out var currentChord) ||
                    !OverlapsForward(oldChord.Start, sample.Anchor, currentChord.Start, centre, oldChord.End - oldChord.Start))
                    continue;
                if (!revisitPossible) return true;
                // A common ordered prefix identifies the shared visit.
                // Unused forward witnesses cannot displace that evidence.
                if (prefixChecks.Add((oldFirst, currentFirst)) &&
                    SameArrivalPrefix(old, oldFirst - 1, current, currentFirst - 1)) return true;
                shared = true;
                if (earlierOverlap) continue;

                // Actual edges and height filter the candidate visits before
                // either source constructs enclosing chord evidence. These
                // intervals depend on the selected occurrences, not the witness.
                if (!oldEarlier.TryGetValue((oldFirst, currentFirst), out var oldEdges))
                {
                    oldEdges = EarlierArrivalEdges(old, oldFirst, oldEnd, sample.Anchor,
                        current, currentFirst, currentEnd, centre, oldRevisits);
                    oldEarlier.Add((oldFirst, currentFirst), oldEdges);
                }
                if (!currentEarlier.TryGetValue((currentFirst, oldFirst), out var currentEdges))
                {
                    currentEdges = EarlierArrivalEdges(current, currentFirst, currentEnd, centre,
                        old, oldFirst, oldEnd, sample.Anchor, currentRevisits);
                    currentEarlier.Add((currentFirst, oldFirst), currentEdges);
                }
                if (oldEdges.Count == 0 && currentEdges.Count == 0) continue;

                earlierOverlap = HasEarlierArrivalOverlap(old, oldFirst, oldEdges, SharesQualifiedChord, oldEarlierRuns) ||
                    HasEarlierArrivalOverlap(current, currentFirst, currentEdges, SharesQualifiedChord, currentEarlierRuns);
                if (earlierOverlap && sharedWaypoints.Count == 0) return false;

                bool SharesQualifiedChord(Vector3 from, Vector3 to) =>
                    SharesRepresentedLine(from, to, oldChord.Start, oldChord.End) ||
                    SharesRepresentedLine(from, to, currentChord.Start, currentChord.End) ||
                    EnclosingChords(old, oldWitnesses.All, oldChord, oldEnclosing).Exists(chord => CorrespondenceStep() &&
                        SharesRepresentedLine(from, to, chord.Start, chord.End)) ||
                    EnclosingChords(current, currentWitnesses.All, currentChord, currentEnclosing).Exists(chord => CorrespondenceStep() &&
                        SharesRepresentedLine(from, to, chord.Start, chord.End));
            }
            return shared && !earlierOverlap;
        }

        // Witnesses of one arrival run, built in their usual order only as
        // far as a comparison reads them.
        private sealed class ArrivalWitnessSequence
        {
            private readonly IList<Vector3> route;
            private readonly IEnumerator<(int First, int Witness)> source;
            private readonly List<(int First, int Witness)> runs = new List<(int First, int Witness)>();
            private readonly List<(int First, Vector3 Start, Vector3 End)> prepared = new List<(int First, Vector3 Start, Vector3 End)>();
            private bool complete;

            internal ArrivalWitnessSequence(IList<Vector3> route, int segment)
            {
                this.route = route;
                source = EnumerateArrivalChordWitnesses(route, segment, false, int.MaxValue).GetEnumerator();
            }

            internal bool TryGet(int index, out (int First, Vector3 Start, Vector3 End) witness)
            {
                while (index >= prepared.Count && !complete && CorrespondenceStep())
                {
                    if (!source.MoveNext())
                    {
                        complete = true;
                        break;
                    }
                    var run = source.Current;
                    runs.Add(run);
                    prepared.Add((run.First, route[run.First - 1], route[run.Witness]));
                }
                witness = index < prepared.Count ? prepared[index] : default((int, Vector3, Vector3));
                return index < prepared.Count;
            }

            internal List<(int First, int Witness)> All
            {
                get
                {
                    TryGet(int.MaxValue, out _);
                    return runs;
                }
            }
        }

        // Per earlier edge, the last own arrival leg whose projection into
        // that edge is positive. An edge without one cannot satisfy the
        // interval test in EarlierVisitCouldMatch for any witness or for
        // either route's intervals, so EarlierArrivalEdges need not visit it.
        // An edge whose run cannot share a qualified chord is recorded as
        // having none: it could enter EarlierArrivalEdges but never make
        // HasEarlierArrivalOverlap true.
        private sealed class EarlierRevisits
        {
            private readonly int[] lastLeg;
            internal readonly bool Any;

            internal EarlierRevisits(Vector3[] points, int last, Vector3 stop, ArrivalRunEnvelope old, ArrivalRunEnvelope current)
            {
                lastLeg = new int[Math.Max(last, 1)];
                for (var i = 1; i < last && CorrespondenceStep(); i++)
                    for (var k = last; k > i && CorrespondenceStep(); k--)
                        if (OwnLegProjectsInto(points[i - 1], points[i], points[k - 1], k == last ? stop : points[k]))
                        {
                            // The edge and its earlier witnesses form its own
                            // arrival run. Disjoint from both arrival runs, it
                            // shares no represented line with a qualified chord.
                            var earlier = new ArrivalRunEnvelope(points, i);
                            if (ArrivalRunEnvelope.Disjoint(earlier, old) && ArrivalRunEnvelope.Disjoint(earlier, current)) break;
                            lastLeg[i] = k;
                            Any = true;
                            break;
                        }
            }

            internal bool MayRevisit(int edge, int first) => lastLeg[edge] >= first;
        }

        // The selected-leg factor of EarlierVisitCouldMatch, computed with
        // the same projection. Its positive overlap with [0, 1] is necessary
        // for that test to pass.
        private static bool OwnLegProjectsInto(Vector3 from, Vector3 to, Vector3 selectedStart, Vector3 selectedStop)
        {
            double x = (double)to.x - from.x, z = (double)to.z - from.z;
            var lengthSquared = x * x + z * z;
            if (!(lengthSquared > 0d)) return false;
            var c = ProjectOnEdge(selectedStart, from, x, z, lengthSquared);
            var d = ProjectOnEdge(selectedStop, from, x, z, lengthSquared);
            return Math.Min(1d, d) > Math.Max(0d, c);
        }

        private static double ProjectOnEdge(Vector3 point, Vector3 from, double x, double z, double lengthSquared) =>
            (((double)point.x - from.x) * x + ((double)point.z - from.z) * z) / lengthSquared;

        // The planar region that every witness chord of one arrival run can
        // occupy. Every witness starts no earlier than the backward run of
        // edges that are not opposed to the selected edge, and ends no later
        // than the forward run that ArrivalChordWitnesses follows.
        private sealed class ArrivalRunEnvelope
        {
            private readonly Vector3[] points;
            private readonly double selectedX, selectedZ, selectedLength, shortestEdge, largestCoordinate;

            internal ArrivalRunEnvelope(Vector3[] route, int segment)
            {
                var from = route[segment - 1];
                var to = route[segment];
                selectedX = (double)to.x - from.x;
                selectedZ = (double)to.z - from.z;
                selectedLength = Math.Sqrt(selectedX * selectedX + selectedZ * selectedZ);
                var direction = to - from;
                var last = segment;
                for (var i = segment + 1; i < route.Length && CorrespondenceStep(); i++)
                {
                    if (SameWaypoint(route[i], route[i - 1]))
                    {
                        last = i;
                        continue;
                    }
                    if (!CoDirected(route[i] - route[i - 1], direction, false)) break;
                    last = i;
                }
                // A witness edge advances along its chord, and that chord
                // contains the selected edge within rounding. Disjoint uses
                // this envelope only when that angle is below 12 degrees, so
                // such an edge is opposed to the selected edge by less than
                // 30 degrees past perpendicular, which this walk admits.
                var first = segment - 1;
                var previous = from;
                while (first > 0 && CorrespondenceStep())
                {
                    var earlier = route[first - 1];
                    double x = (double)previous.x - earlier.x, z = (double)previous.z - earlier.z;
                    if ((x != 0d || z != 0d) && x * selectedX + z * selectedZ <= -0.5d * Math.Sqrt(x * x + z * z) * selectedLength) break;
                    first--;
                    previous = earlier;
                }
                points = new Vector3[last - first + 1];
                shortestEdge = double.PositiveInfinity;
                // Any witness endpoint bounds its own rounding by this route's
                // largest planar coordinate.
                for (var i = 0; i < route.Length && CorrespondenceStep(); i++)
                {
                    var point = i >= first && i <= last ? (points[i - first] = route[i]) : route[i];
                    largestCoordinate = Math.Max(largestCoordinate, Math.Max(Math.Abs((double)point.x), Math.Abs((double)point.z)));
                }
                for (var i = first; i <= last && CorrespondenceStep(); i++)
                {
                    var point = points[i - first];
                    if (i == first) continue;
                    var before = points[i - first - 1];
                    double ex = (double)point.x - before.x, ez = (double)point.z - before.z;
                    if (ex != 0d || ez != 0d) shortestEdge = Math.Min(shortestEdge, Math.Sqrt(ex * ex + ez * ez));
                }
            }

            internal static bool Disjoint(ArrivalRunEnvelope left, ArrivalRunEnvelope right)
            {
                // Unity's Lerp rounds each axis within 2^-20 of the larger
                // endpoint coordinate, so a represented point lies within
                // 2^-19 of its chord in the plane. Short edges would let the
                // double-precision collinearity test drift by comparison.
                var envelope = Math.Max(left.largestCoordinate, right.largestCoordinate) / 524288d;
                if (!(envelope > 0d) || !(left.shortestEdge >= 16d * envelope) || !(right.shortestEdge >= 16d * envelope) ||
                    !(left.selectedLength >= 16d * envelope) || !(right.selectedLength >= 16d * envelope)) return false;

                // A witness chord and a selected edge differ by at most
                // asin(2e/|edge|). Two chords that share a represented line
                // differ by at most asin(2e/|chord|). Each angle is at most
                // pi/2 times its sine bound.
                var shorter = Math.Min(left.selectedLength, right.selectedLength);
                var angle = 4d * envelope * (1d / left.selectedLength + 1d / right.selectedLength + 2d / shorter) + 1d / 262144d;
                var scale = left.selectedLength * right.selectedLength;
                var cosine = (left.selectedX * right.selectedX + left.selectedZ * right.selectedZ) / scale;
                var sine = Math.Abs(left.selectedX * right.selectedZ - left.selectedZ * right.selectedX) / scale;
                if (angle < 1d && (cosine <= 0d || sine > angle)) return true;

                // A shared pair puts a point of one chord within e of the
                // other. Each chord lies within e of its own travelled run.
                var separation = 4d * envelope;
                for (var i = 0; i < left.points.Length && CorrespondenceStep(); i++)
                for (var j = 0; j < right.points.Length && CorrespondenceStep(); j++)
                {
                    var p = left.points[i];
                    var p2 = left.points[i + 1 < left.points.Length ? i + 1 : i];
                    var q = right.points[j];
                    var q2 = right.points[j + 1 < right.points.Length ? j + 1 : j];
                    if (PlanarSegmentDistance(p, p2, q, q2) <= separation) return false;
                }
                return true;
            }
        }

        // SameWaypoint equality as a hash key: negative zero hashes as zero.
        private static (float X, float Y, float Z) WaypointKey(Vector3 point) => (point.x + 0f, point.y + 0f, point.z + 0f);

        private static Vector3[] ReadRoute(IList<Vector3> route)
        {
            var points = new Vector3[route.Count];
            for (var i = 0; i < points.Length && CorrespondenceStep(); i++) points[i] = route[i];
            return points;
        }

        private static double PlanarSegmentDistance(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            double Orientation(Vector3 o, Vector3 p, Vector3 q) =>
                ((double)p.x - o.x) * ((double)q.z - o.z) - ((double)p.z - o.z) * ((double)q.x - o.x);
            var abC = Orientation(a, b, c);
            var abD = Orientation(a, b, d);
            var cdA = Orientation(c, d, a);
            var cdB = Orientation(c, d, b);
            if ((abC > 0d && abD < 0d || abC < 0d && abD > 0d) && (cdA > 0d && cdB < 0d || cdA < 0d && cdB > 0d)) return 0d;
            return Math.Min(Math.Min(PointSegmentDistance(a, c, d), PointSegmentDistance(b, c, d)),
                Math.Min(PointSegmentDistance(c, a, b), PointSegmentDistance(d, a, b)));
        }

        private static double PointSegmentDistance(Vector3 point, Vector3 from, Vector3 to)
        {
            double x = (double)to.x - from.x, z = (double)to.z - from.z;
            double px = (double)point.x - from.x, pz = (double)point.z - from.z;
            var lengthSquared = x * x + z * z;
            var t = lengthSquared > 0d ? Math.Max(0d, Math.Min(1d, (px * x + pz * z) / lengthSquared)) : 0d;
            double dx = px - x * t, dz = pz - z * t;
            return Math.Sqrt(dx * dx + dz * dz);
        }

        // In a single forward traversal on the common chord's major axis,
        // earlier edges cannot revisit their own selected arrival interval.
        // Check the represented vertices and the actual centre, not the
        // forward continuation of the Complete route beyond that centre.
        private static bool SharesSingleForwardVisit(IList<Vector3> old, int oldEnd, Vector3 oldStop,
            IList<Vector3> current, int currentEnd, Vector3 centre)
        {
            var heading = old[oldEnd] - old[oldEnd - 1];
            var alongX = Math.Abs(heading.x) >= Math.Abs(heading.z);
            var direction = alongX ? heading.x : heading.z;
            if (!(direction > 0f || direction < 0f)) return false;

            var oldFirst = DirectedRunFirst(old, oldEnd);
            var currentFirst = DirectedRunFirst(current, currentEnd);
            var oldStart = old[oldFirst - 1];
            var currentStart = current[currentFirst - 1];
            if (!SharesRepresentedLine(oldStart, old[oldEnd], currentStart, current[currentEnd]) ||
                !OverlapsForward(oldStart, oldStop, currentStart, centre, old[oldEnd] - oldStart)) return false;
            if (Advances(old, oldEnd, oldStop) && Advances(current, currentEnd, centre)) return true;

            // A bend can enter an exact forward chord without revisiting it.
            // Prove the two straight travelled suffixes and use their actual
            // projected intervals against each earlier edge. A possible
            // overlap goes to the general height and occurrence checks.
            return ExactSuffix(old, oldFirst, oldEnd, oldStop) &&
                ExactSuffix(current, currentFirst, currentEnd, centre) &&
                !EarlierProjectsIntoVisit(old, oldFirst, oldStart, oldStop, currentStart, centre) &&
                !EarlierProjectsIntoVisit(current, currentFirst, currentStart, centre, oldStart, oldStop);

            float Progress(Vector3 p) => (alongX ? p.x : p.z) * (direction > 0f ? 1f : -1f);
            bool Advances(IList<Vector3> route, int end, Vector3 stop)
            {
                var previous = route[0];
                for (var i = 1; i < end && CorrespondenceStep(); i++)
                {
                    var next = route[i];
                    // Equal projected coordinates can hide travel and a
                    // return on the other axis. Only planar duplicates
                    // are harmless in the single-forward proof.
                    if ((next.x != previous.x || next.z != previous.z) && Progress(next) <= Progress(previous))
                        return false;
                    previous = next;
                }
                return Progress(stop) > Progress(previous);
            }
        }

        private static bool ExactSuffix(IList<Vector3> route, int first, int last, Vector3 stop)
        {
            var start = route[first - 1];
            var end = route[last];
            double x = (double)end.x - start.x, z = (double)end.z - start.z;
            if (first > 1)
            {
                var previous = route[first - 2];
                // A co-directed incoming edge may be part of a longer
                // rounded source witness. Resolve that in the general path.
                if (((double)start.x - previous.x) * x + ((double)start.z - previous.z) * z > 0d) return false;
            }
            var previousProgress = 0d;
            for (var i = first; i <= last && CorrespondenceStep(); i++)
            {
                var point = i == last ? stop : route[i];
                double dx = (double)point.x - start.x, dz = (double)point.z - start.z;
                if (dx * z != dz * x) return false;
                var progress = dx * x + dz * z;
                if (progress < previousProgress) return false;
                if (i == last) return progress > previousProgress;
                previousProgress = progress;
            }
            return false;
        }

        private static bool EarlierProjectsIntoVisit(IList<Vector3> route, int first, Vector3 selectedStart,
            Vector3 selectedStop, Vector3 otherStart, Vector3 otherStop)
        {
            for (var i = 1; i < first && CorrespondenceStep(); i++)
                if (EarlierVisitCouldMatch(route[i - 1], route[i], otherStart, otherStop, selectedStart, selectedStop,
                    checkElevation: false)) return true;
            return false;
        }

        private static List<(Vector3 Start, Vector3 End)> EnclosingChords(IList<Vector3> route,
            List<(int First, int Witness)> runs, (Vector3 Start, Vector3 End) selected,
            Dictionary<(Vector3 Start, Vector3 End), List<(Vector3 Start, Vector3 End)>> cache)
        {
            if (cache.TryGetValue(selected, out var matches)) return matches;
            matches = new List<(Vector3 Start, Vector3 End)>();
            cache.Add(selected, matches);
            var seen = new HashSet<(Vector3 Start, Vector3 End)> { selected };
            foreach (var run in runs)
            {
                CorrespondenceStep();
                var chord = (Start: route[run.First - 1], End: route[run.Witness]);
                if (!seen.Add(chord) ||
                    !OverlapsForward(chord.Start, chord.End, selected.Start, selected.End, chord.End - chord.Start) ||
                    !OnRepresentedLine(selected.Start, chord.Start, chord.End) ||
                    !OnRepresentedLine(selected.End, chord.Start, chord.End)) continue;
                // A longer witnessed chord may supply the interpolation
                // through a rounded subdivision, without extending the travel.
                matches.Add(chord);
            }
            return matches;
        }

        private static List<(int First, Vector3 Start, Vector3 End)> PrepareArrivalWitnesses(IList<Vector3> route,
            List<(int First, int Witness)> runs)
        {
            var witnesses = new List<(int First, Vector3 Start, Vector3 End)>(runs.Count);
            foreach (var run in runs)
            {
                CorrespondenceStep();
                witnesses.Add((run.First, route[run.First - 1], route[run.Witness]));
            }
            return witnesses;
        }

        // Each complete source may witness the other one's subdivisions.
        // The caller still chooses the occurrence and clips its own interval.
        private static bool MatchArrivalRun(ArrivalAnchorIndex left, (int First, Vector3 Start, Vector3 End) leftRun,
            ArrivalAnchorIndex right, (int First, Vector3 Start, Vector3 End) rightRun, out int leftFirst, out int rightFirst,
            out (Vector3 Start, Vector3 End) leftChord, out (Vector3 Start, Vector3 End) rightChord)
        {
            leftFirst = left.Match(leftRun.First, rightRun.Start, rightRun.End);
            rightFirst = right.Match(rightRun.First, leftRun.Start, leftRun.End);
            leftChord = leftFirst < leftRun.First ? (left.Route[leftFirst - 1], rightRun.End) : (leftRun.Start, leftRun.End);
            rightChord = rightFirst < rightRun.First ? (right.Route[rightFirst - 1], leftRun.End) : (rightRun.Start, rightRun.End);
            return SharesRepresentedLine(leftChord.Start, leftChord.End, rightChord.Start, rightChord.End);
        }

        private sealed class ArrivalAnchorIndex
        {
            internal readonly IList<Vector3> Route;
            private readonly int activeEnd;
            private readonly Vector3 activeVertex;
            private readonly bool preserveElevation;
            private readonly Dictionary<Vector3, List<int>> positions = new Dictionary<Vector3, List<int>>();
            private readonly Dictionary<(int First, Vector3 Start, Vector3 End), int> matches =
                new Dictionary<(int First, Vector3 Start, Vector3 End), int>();

            internal ArrivalAnchorIndex(IList<Vector3> route, int activeEnd, bool preserveElevation)
            {
                Route = route;
                this.activeEnd = activeEnd;
                this.preserveElevation = preserveElevation;
                activeVertex = route[activeEnd];
                for (var i = 0; i < activeEnd - 1 && CorrespondenceStep(); i++)
                {
                    var vertex = route[i];
                    if (!positions.TryGetValue(vertex, out var indices))
                    {
                        indices = new List<int>();
                        positions.Add(vertex, indices);
                    }
                    indices.Add(i);
                }
            }

            internal int Match(int first, Vector3 start, Vector3 chordEnd)
            {
                if (!positions.TryGetValue(start, out var indices)) return first;
                var key = (first, start, chordEnd);
                if (matches.TryGetValue(key, out var matched)) return matched;
                var endsAtWitness = activeVertex.x == chordEnd.x && activeVertex.z == chordEnd.z &&
                    (!preserveElevation || activeVertex.y == chordEnd.y);
                var end = endsAtWitness ? activeEnd : activeEnd + 1;
                matched = first;
                for (var i = indices.Count - 1; i >= 0 && CorrespondenceStep(); i--)
                {
                    var anchor = indices[i];
                    if (anchor >= first - 1 || !FollowsChord(Route, anchor, end, start, chordEnd, preserveElevation)) continue;
                    matched = anchor + 1;
                    break;
                }
                matches.Add(key, matched);
                return matched;
            }
        }

        private static bool SameArrivalPrefix(IList<Vector3> left, int i, IList<Vector3> right, int j,
            bool allowLiveOrigin = false)
        {
            while (true)
            {
                CorrespondenceStep();
                while (i > 0 && CorrespondenceStep() && SameWaypoint(left[i], left[i - 1])) i--;
                while (j > 0 && CorrespondenceStep() && SameWaypoint(right[j], right[j - 1])) j--;
                if (i == 0 && j == 0) return allowLiveOrigin || SameWaypoint(left[i], right[j]);
                if (i == 0 || j == 0 || !SameWaypoint(left[i], right[j])) return false;
                if (!TryEarlierSharedChord(left, i, right, j, allowLiveOrigin, out var a, out var b)) return false;
                if (a == 0 && b == 0) return true;
                i = a;
                j = b;
            }
        }

        // Identify the common chord before testing its subdivisions. Testing
        // each rounded vertex against the preceding rounded vertex would
        // introduce a new interpolation that neither source travelled.
        private static bool TryEarlierSharedChord(IList<Vector3> left, int i, IList<Vector3> right, int j,
            bool allowLiveOrigin, out int leftStart, out int rightStart)
        {
            leftStart = rightStart = -1;
            var end = left[i];
            var heading = end - left[i - 1];
            var marks = new List<(int Left, int Right)>();
            var a = i - 1;
            var b = j - 1;
            while (true)
            {
                CorrespondenceStep();
                if (SameWaypoint(left[a], right[b])) marks.Add((a, b));
                if (a == 0 && b == 0)
                {
                    if (!SameWaypoint(left[0], right[0]) &&
                        (allowLiveOrigin || SubdivisionOfChord(left[0], right[0], end) ||
                            SubdivisionOfChord(right[0], left[0], end))) marks.Add((0, 0));
                    break;
                }
                var leftDistance = Behind(left[a]);
                var rightDistance = Behind(right[b]);
                var advanceLeft = a > 0 && (b == 0 || leftDistance <= rightDistance);
                var advanceRight = b > 0 && (a == 0 || rightDistance <= leftDistance);
                if (!advanceLeft && !advanceRight) break;
                if (advanceLeft && !Advance(left, ref a, leftDistance)) break;
                if (advanceRight && !Advance(right, ref b, rightDistance)) break;
            }
            for (var k = marks.Count - 1; k >= 0 && CorrespondenceStep(); k--)
            {
                var mark = marks[k];
                var leftPoint = left[mark.Left];
                var rightPoint = right[mark.Right];
                if (!SameWaypoint(leftPoint, rightPoint))
                {
                    // With a shortened first chord, even an intermediate
                    // vertex can have been rounded against the old origin.
                    if (SubdivisionOfChord(leftPoint, rightPoint, end)) leftPoint = rightPoint;
                    else if (SubdivisionOfChord(rightPoint, leftPoint, end)) rightPoint = leftPoint;
                }
                if (!FollowsChord(left, mark.Left, i, leftPoint, end, true) ||
                    !FollowsChord(right, mark.Right, j, rightPoint, end, true)) continue;
                leftStart = mark.Left;
                rightStart = mark.Right;
                return true;
            }
            return false;

            double Behind(Vector3 p) => ((double)end.x - p.x) * heading.x +
                ((double)end.y - p.y) * heading.y + ((double)end.z - p.z) * heading.z;
            bool Advance(IList<Vector3> route, ref int index, double distance)
            {
                do { index--; } while (index > 0 && CorrespondenceStep() && SameWaypoint(route[index], route[index + 1]));
                return Behind(route[index]) >= distance;
            }
        }

        private static bool FollowsChord(IList<Vector3> route, int start, int end, Vector3 from, Vector3 to,
            bool preserveElevation)
        {
            double x = (double)to.x - from.x, y = preserveElevation ? (double)to.y - from.y : 0d, z = (double)to.z - from.z;
            var lengthSquared = x * x + y * y + z * z;
            double progress = 0d;
            for (var i = start; i < end && CorrespondenceStep(); i++)
            {
                var point = route[i];
                if (i == start ? SameWaypoint(point, from) : SameWaypoint(point, route[i - 1])) continue;
                var along = ((double)point.x - from.x) * x + ((double)point.y - from.y) * y + ((double)point.z - from.z) * z;
                if (!(along > progress && along < lengthSquared) ||
                    !SubdivisionOfChord(point, from, to, preserveElevation)) return false;
                progress = along;
            }
            return true;
        }

        private static bool SubdivisionOfChord(Vector3 point, Vector3 from, Vector3 to, bool preserveElevation = true)
        {
            double x = (double)to.x - from.x, y = preserveElevation ? (double)to.y - from.y : 0d, z = (double)to.z - from.z;
            double dx = (double)point.x - from.x, dy = preserveElevation ? (double)point.y - from.y : 0d, dz = (double)point.z - from.z;
            var along = dx * x + dy * y + dz * z;
            return along > 0d && along < x * x + y * y + z * z &&
                (dx * y == dy * x && dx * z == dz * x && dy * z == dz * y ||
                    IsRepresentedInterpolation(point, from, to, preserveElevation));
        }

        private static List<int> EarlierArrivalEdges(IList<Vector3> travelled, int first, int last, Vector3 selectedStop,
            IList<Vector3> other, int otherFirst, int otherLast, Vector3 otherStop, EarlierRevisits revisits)
        {
            var edges = new List<int>();
            for (var i = 1; i < first && CorrespondenceStep(); i++)
                if (revisits.MayRevisit(i, first) && CouldMatch(i)) edges.Add(i);
            return edges;

            bool CouldMatch(int i)
            {
                var from = travelled[i - 1];
                var to = travelled[i];
                for (var j = otherFirst; j <= otherLast && CorrespondenceStep(); j++)
                {
                    var start = other[j - 1];
                    var end = j == otherLast ? otherStop : other[j];
                    for (var k = first; k <= last && CorrespondenceStep(); k++)
                    {
                        var selectedStart = travelled[k - 1];
                        var selectedEnd = k == last ? selectedStop : travelled[k];
                        if (EarlierVisitCouldMatch(from, to, start, end, selectedStart, selectedEnd)) return true;
                    }
                }
                return false;
            }
        }

        private static bool HasEarlierArrivalOverlap(IList<Vector3> travelled, int first, List<int> edges,
            Func<Vector3, Vector3, bool> sharesQualifiedChord, Dictionary<(int Edge, int First), List<(int First, int Witness)>> earlierRuns)
        {
            foreach (var edge in edges)
            {
                CorrespondenceStep();
                if (sharesQualifiedChord(travelled[edge - 1], travelled[edge])) return true;
                if (!earlierRuns.TryGetValue((edge, first), out var runs))
                {
                    runs = ArrivalChordWitnesses(travelled, edge, lastWitness: first - 1);
                    earlierRuns.Add((edge, first), runs);
                }
                if (runs.Exists(run => CorrespondenceStep() && sharesQualifiedChord(travelled[run.First - 1], travelled[run.Witness]))) return true;
            }
            return false;
        }

        private static int Bound(int first, int past, Func<int, int> compare, bool strict)
        {
            while (first < past && CorrespondenceStep())
            {
                var middle = first + (past - first) / 2;
                var order = compare(middle);
                if (order < 0 || strict && order == 0) first = middle + 1;
                else past = middle;
            }
            return first;
        }

        private static bool EarlierVisitCouldMatch(Vector3 from, Vector3 to, Vector3 start, Vector3 stop,
            Vector3 selectedStart, Vector3 selectedStop, bool checkElevation = true)
        {
            double x = (double)to.x - from.x, z = (double)to.z - from.z;
            var lengthSquared = x * x + z * z;
            if (!(lengthSquared > 0d)) return false;
            double Project(Vector3 point) => ProjectOnEdge(point, from, x, z, lengthSquared);
            var a = Project(start);
            var b = Project(stop);
            var c = Project(selectedStart);
            var d = Project(selectedStop);
            var low = Math.Max(Math.Max(a, 0d), c);
            var high = Math.Min(Math.Min(b, 1d), d);
            if (!(high > low)) return false;
            if (!checkElevation) return true;
            double Difference(double t, double fromY, double toY, double legStart, double legEnd) =>
                fromY + (toY - fromY) * ((t - legStart) / (legEnd - legStart)) -
                (start.y + ((double)stop.y - start.y) * ((t - a) / (b - a)));
            var earlierLow = Difference(low, from.y, to.y, 0d, 1d);
            var earlierHigh = Difference(high, from.y, to.y, 0d, 1d);
            // Height can distinguish two visits only if it establishes the
            // selected visit over the common interval and excludes the
            // earlier one. A height shift shared by both remains ambiguous.
            return (Math.Min(earlierLow, earlierHigh) <= EstablishedToleranceMetres &&
                    Math.Max(earlierLow, earlierHigh) >= -EstablishedToleranceMetres) ||
                Math.Abs(Difference(low, selectedStart.y, selectedStop.y, c, d)) > EstablishedToleranceMetres ||
                Math.Abs(Difference(high, selectedStart.y, selectedStop.y, c, d)) > EstablishedToleranceMetres;
        }

        // The next listed vertex may itself be a rounded subdivision.
        // A connected forward chord can witness its representation without
        // moving the selected stop or adding an untravelled arrival visit.
        private static List<(int First, int Witness)> ArrivalChordWitnesses(IList<Vector3> route, int segment,
            bool preserveElevation = false, int lastWitness = int.MaxValue) =>
            new List<(int First, int Witness)>(EnumerateArrivalChordWitnesses(route, segment, preserveElevation, lastWitness));

        // The same witnesses in the same order, produced on demand. A
        // comparison that is decided by its first witnesses does not build
        // the rest.
        private static IEnumerable<(int First, int Witness)> EnumerateArrivalChordWitnesses(IList<Vector3> route, int segment,
            bool preserveElevation, int lastWitness)
        {
            foreach (var witness in WitnessesEndingAt(route, segment, segment, preserveElevation)) yield return witness;
            var direction = route[segment] - route[segment - 1];
            for (var i = segment + 1; i < route.Count && i <= lastWitness && CorrespondenceStep(); i++)
            {
                if (SameWaypoint(route[i], route[i - 1])) continue;
                if (!CoDirected(route[i] - route[i - 1], direction, preserveElevation)) break;
                foreach (var witness in WitnessesEndingAt(route, segment, i, preserveElevation)) yield return witness;
            }
        }

        private static IEnumerable<(int First, int Witness)> WitnessesEndingAt(IList<Vector3> route, int segment, int end,
            bool preserveElevation)
        {
            var first = DirectedRunFirst(route, end, preserveElevation);
            for (var i = first; i <= segment && CorrespondenceStep(); i++)
            {
                // A shorter listed chord may have its own representable
                // parameters even when a longer chord also follows the run.
                if (i == first || FollowsChord(route, i - 1, end, route[i - 1], route[end], preserveElevation))
                    yield return (i, end);
            }
        }

        // Planar progress decides direction. In a 3D run an edge that keeps
        // its X/Z and changes only height still advances along a rising or
        // falling chord. FollowsChord verifies every such vertex in 3D.
        private static bool CoDirected(Vector3 edge, Vector3 direction, bool preserveElevation)
        {
            var planar = (double)edge.x * direction.x + (double)edge.z * direction.z;
            if (planar > 0d) return true;
            return preserveElevation && edge.x == 0f && edge.z == 0f && planar + (double)edge.y * direction.y > 0d;
        }

        // Compare the ordered run against one chord. Adjacent rounded
        // waypoints may fail to interpolate against each other while both
        // are representable on the travelled chord.
        private static int DirectedRunFirst(IList<Vector3> route, int last, bool preserveElevation = false)
        {
            var end = route[last];
            var direction = end - route[last - 1];
            if (direction.x == 0f && direction.z == 0f) return last;
            var earliest = last - 1;
            while (earliest > 0 && CorrespondenceStep())
            {
                var edge = route[earliest] - route[earliest - 1];
                if (!SameWaypoint(route[earliest], route[earliest - 1]) &&
                    !CoDirected(edge, direction, preserveElevation)) break;
                earliest--;
            }
            for (var i = earliest; i < last - 1 && CorrespondenceStep(); i++)
                if (FollowsChord(route, i, last, route[i], end, preserveElevation)) return i + 1;
            return last;
        }

        private static bool SharesRepresentedLine(Vector3 start, Vector3 end, Vector3 from, Vector3 to) =>
            Witnesses(start, end, from, to) || Witnesses(from, to, start, end);

        private static bool Witnesses(Vector3 start, Vector3 end, Vector3 from, Vector3 to) =>
            OverlapsForward(start, end, from, to, end - start) &&
            OnRepresentedLine(from, start, end) && OnRepresentedLine(to, start, end);

        private static bool OnRepresentedLine(Vector3 point, Vector3 start, Vector3 end)
        {
            double x = (double)end.x - start.x, z = (double)end.z - start.z;
            return ((double)point.x - start.x) * z == ((double)point.z - start.z) * x ||
                WithinInterpolationEnvelope(point, start, end) && IsRepresentedInterpolation(point, start, end);
        }

        // Unity's Lerp computes each axis as start + (end - start) * t in
        // single precision, with t at most one unit past 1. Each rounding is
        // within 2^-24 of its operand, so every represented point lies within
        // 2^-19 of the larger endpoint coordinate of the chord in the plane.
        // A farther point cannot pass the parameter search.
        private static bool WithinInterpolationEnvelope(Vector3 point, Vector3 start, Vector3 end)
        {
            var largest = Math.Max(Math.Max(Math.Abs((double)start.x), Math.Abs((double)start.z)),
                Math.Max(Math.Abs((double)end.x), Math.Abs((double)end.z)));
            return PointSegmentDistance(point, start, end) <= largest / 524288d + 1e-30d;
        }

        private static bool OverlapsForward(Vector3 start, Vector3 end, Vector3 from, Vector3 to, Vector3 direction)
        {
            double Along(Vector3 p) => ((double)p.x - start.x) * direction.x + ((double)p.z - start.z) * direction.z;
            var u = Along(from);
            var v = Along(to);
            return v > u && Math.Min(Along(end), v) > Math.Max(0d, u);
        }

        // Unity evaluates each axis of Lerp with single-precision subtraction,
        // multiplication and addition. The matching parameter bits form a
        // monotone interval on each axis. Intersect those discrete intervals
        // so rounding ties and intermediate rounding use the actual operation.
        private static bool IsRepresentedInterpolation(Vector3 point, Vector3 start, Vector3 end, bool includeElevation = false)
        {
            if (SameCoordinates(point, start) || SameCoordinates(point, end)) return true;
            if ((start.x == end.x && point.x != start.x) || (start.z == end.z && point.z != start.z)) return false;
            var dx = end.x - start.x;
            var dz = end.z - start.z;
            var t = Math.Abs(dx) >= Math.Abs(dz) ? (point.x - start.x) / dx : (point.z - start.z) / dz;
            if (t >= 0f && t <= 1f && SameCoordinates(point, Vector3.Lerp(start, end, t))) return true;

            const int onePastOne = 0x3f800001;
            var low = 0;
            var high = onePastOne;
            return MatchRepresentableAxis(ref low, ref high, point.x, start.x, end.x, f => start.x + dx * f) &&
                MatchRepresentableAxis(ref low, ref high, point.z, start.z, end.z, f => start.z + dz * f) &&
                (!includeElevation || MatchRepresentableAxis(ref low, ref high, point.y, start.y, end.y,
                    f => start.y + (end.y - start.y) * f));

            bool SameCoordinates(Vector3 left, Vector3 right) => left.x == right.x && left.z == right.z &&
                (!includeElevation || left.y == right.y);
        }

        private static bool MatchRepresentableAxis(ref int low, ref int high, float value, float from, float to,
            Func<float, float> evaluate)
        {
            if (from == to) return value == from;
            var ascending = to > from;
            low = Bound(low, high, Compare, false);
            high = Bound(low, high, Compare, true);
            return low < high;

            int Compare(int bits)
            {
                var argument = BitConverter.ToSingle(BitConverter.GetBytes(bits), 0);
                var position = evaluate(argument);
                return ascending ? position.CompareTo(value) : value.CompareTo(position);
            }
        }

        private static bool SameSourcePrefix(IList<Vector3> old, IList<Vector3> source, int end)
        {
            for (var i = 0; i < end && CorrespondenceStep(); i++)
                if (GeometryUtils.MechanicsDistance(old[i], source[i]) > EstablishedToleranceMetres ||
                    Math.Abs(old[i].y - source[i].y) > EstablishedToleranceMetres) return false;
            return true;
        }

        // Native starts at vertex 1. Use the live planar origin for the first connection.
        // Keep the queried vertex zero separately until carrier construction chooses its plane predecessor.
        private static IList<Vector3> FromLiveConnection(IList<Vector3> points, Vector3 origin)
        {
            var first = points[0];
            if (origin.x == first.x && origin.z == first.z) return points;
            var copy = new List<Vector3>(points);
            copy[0] = new Vector3(origin.x, first.y, origin.z);
            return copy;
        }

        // One native query of the mount's agent, waited for, classified by its native completion state.
        internal static PathOutcome Query(Kingmaker.View.UnitMovementAgent agent, Vector3 destination, float radius, bool needLos, int losId, out List<Vector3> points)
        {
            points = null;
            var path = agent.FindPath(destination, ignored => { }, radius, needLos, losId);
            if (path == null) return PathOutcome.None;
            AstarPath.WaitForPath(path);
            if (path.error || !path.IsDone() || path.CompleteState == global::PathCompleteState.Error) return PathOutcome.Error;
            points = path.vectorPath;
            if (path.CompleteState == global::PathCompleteState.Partial) return PathOutcome.Partial;
            if (path.CompleteState != global::PathCompleteState.Complete || points == null || points.Count == 0) return PathOutcome.Error;
            return PathOutcome.Complete;
        }

        // Candidate positions on a ring just inside pair reach around the target. PR #70 R2-F3/R4-F3 (round 5): the rider's admission depends
        // on the heading the pair arrives with, which only the returned path establishes, so no guessed heading EXCLUDES a candidate. A
        // candidate where the strike is already admitted under some sampled heading (in particular a flank whose sight does not depend on the
        // heading) forms one tier; candidates no sampled heading admits (whose legal heading only a returned route can establish) the other;
        // each tier is ordered by distance from the mount. PR #70 R5-F1 (round 6): neither tier may crowd the other out of the bounded query
        // set. The tiers are merged by distance, but each tier is guaranteed half of MaxLateralQueries while the other still has candidates
        // (LateralTierShare): sampled-visible but unpathable endpoints cannot spend every query before a nearby unknown-heading candidate,
        // and nearby blind endpoints cannot spend every query before a heading-independent flank (R4-F3). The MaxLateralQueries cap applies
        // across both tiers, and the walk of each returned path decides with its actual headings (TryApproach).
        internal const int LateralTierShare = MaxLateralQueries / 2;

        // PR #70 R1-F6 (rounds 6-8): the restricted single-action move grants ONE tick, judged from LIVE state (R6-F2): the mount's current
        // position and the movement agent's executable segment, toward the waypoint at the agent's own cursor on the agent's own path (points
        // within a millimetre of the mount are passed, as the mover passes them). The tick carries the mount min(allowance, distance to that
        // waypoint) and never crosses it: the caller grants only that travel (the adapter shortens the tick to it). The strike is then judged with the production admission:
        // already admissible where the pair stands (in range: nothing moves); the route's end reached (the proven arrival disc, DiscAdmits); or
        // an interior stop, admitted under the heading of the segment travelled. carrierPath null: the in-place judgement only. On success the
        // result's Route is [current position, stop] and RouteMetres the travel.
        internal static Result EvaluateFirstTick(UnitEntityData rider, UnitEntityData mount, UnitEntityData target, IList<Vector3> carrierPath, int cursor,
            float arrivalRadius, float allowedMetres)
        {
            var result = new Result();
            if (rider?.View == null || mount?.View == null || target?.View == null) { result.Detail = "unavailable"; return result; }
            var probe = new MountedPairSingleAttack(target, rider, mount, true, false);
            probe.Init(rider);
            result.Plan = PlanIdentity.Of(probe);
            result.PairRadius = probe.PairApproachRadius;
            result.AdmissibleNow = probe.EvaluateCurrentNativeAdmission() == MountedPairNativeAdmissionState.Admitted;
            if (result.AdmissibleNow) { result.Detail = "in-range"; return result; }
            if (carrierPath == null || carrierPath.Count < 1) { result.Detail = "no-carrier-path"; return result; }
            var origin = mount.Position;
            // Round 8 (R6-F2): from the movement agent's own cursor (the waypoint it steers to), never from the path's start.
            var next = Math.Max(0, cursor);
            while (next < carrierPath.Count && GeometryUtils.MechanicsDistance(carrierPath[next], origin) <= WaypointPassedMetres) next++;
            if (next >= carrierPath.Count) { result.Detail = "carrier-path-exhausted(origin=" + origin + ")"; return result; }
            var waypoint = carrierPath[next];
            var finalWaypoint = next == carrierPath.Count - 1;
            var segment = GeometryUtils.MechanicsDistance(origin, waypoint);
            var travel = Math.Min(Math.Max(0f, allowedMetres), segment);
            if (!(travel > 0f)) { result.Detail = "no-movement(allowed=" + allowedMetres.ToString("R") + ")"; return result; }
            var stop = travel >= segment ? waypoint : Vector3.Lerp(origin, waypoint, travel / segment);
            var reachesEnd = finalWaypoint && travel >= segment - 1e-4f;
            var admits = GroundedRouteAdmission(mount, probe);
            var admitted = reachesEnd ? arrivalRadius > 0f && DiscAdmits(stop, arrivalRadius, origin, waypoint, admits) : admits(stop, origin, waypoint);
            result.Detail = "first-tick(origin=" + origin + ";waypoint#" + next + "=" + waypoint + (finalWaypoint ? "(end)" : "(interior)") + ";segment=" +
                segment.ToString("R") + ";travel=" + travel.ToString("R") + ";stop=" + stop + ";" + (reachesEnd ? "route-end-disc=" + arrivalRadius.ToString("R") :
                travel >= segment ? "stops-at-waypoint" : "interior") + ";admitted=" + admitted + ")";
            if (!admitted) return result;
            result.Path = PathOutcome.Complete;
            result.Route = new List<Vector3> { origin, stop };
            result.RouteMetres = travel;
            result.ArrivalRadius = reachesEnd ? arrivalRadius : ArrivalRadii[ArrivalRadii.Length - 1];
            return result;
        }

        // PR #70 R8-F6 (round 10): the installed combat steering of one movement tick at the delta returned to native movement (see
        // MountedAgentSteering): direction RotateTowards(m, Lerp(m, d, 0.5), angular x delta x Deg2Rad, 1) with Unity's RotateTowards (rotate the
        // direction by at most the angle, move the magnitude by at most 1, MoveTowards when either vector is near zero or they are parallel),
        // the angular speed raised on the last segment when the turn would outlast the arrival; shift = new direction x speed x delta.
        internal static Vector2 NativeCombatShift(Vector2 moveDirection, Vector2 toWaypoint, float distance, bool onLastSegment, float speed,
            float combatAngularDegrees, float delta, out Vector2 newDirection)
        {
            float ignored;
            return NativeCombatShift(moveDirection, toWaypoint, distance, onLastSegment, speed, combatAngularDegrees, delta, out newDirection, out ignored);
        }

        // effectiveAngularDegrees: the angular speed this tick turns with (the last-segment raise included; PR #70 R10-F5, round 11).
        internal static Vector2 NativeCombatShift(Vector2 moveDirection, Vector2 toWaypoint, float distance, bool onLastSegment, float speed,
            float combatAngularDegrees, float delta, out Vector2 newDirection, out float effectiveAngularDegrees)
        {
            // Round 24 (R23-F1): Unity Vector2.Lerp exactly as installed (a + (b - a) * Clamp01(t), per component).
            var target = NativeSteeringTarget(moveDirection, toWaypoint);
            var angular = combatAngularDegrees;
            if (onLastSegment)
            {
                var turnTime = Angle(moveDirection, target) / angular;
                var arrivalTime = distance / Math.Max(speed, 0.01f);
                if (turnTime * 2f > arrivalTime) angular *= 2f * turnTime / arrivalTime;
            }
            effectiveAngularDegrees = angular;
            newDirection = RotateTowards(moveDirection, target, angular * delta * (float)(Math.PI / 180d), 1f);
            return new Vector2(newDirection.x * speed * delta, newDirection.y * speed * delta);
        }

        private static float Length(Vector2 v) => (float)Math.Sqrt(v.x * v.x + v.y * v.y);

        // Round 24 (R23-F1): installed TickMovement's steering target Lerp(MoveDirection, toWaypoint, 0.5) with Unity's Vector2.Lerp formula
        // (IL: t = Clamp01(t); a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t).
        internal static Vector2 NativeSteeringTarget(Vector2 moveDirection, Vector2 toWaypoint) =>
            new Vector2(moveDirection.x + (toWaypoint.x - moveDirection.x) * 0.5f, moveDirection.y + (toWaypoint.y - moveDirection.y) * 0.5f);

        // PR-2 round 24 (R22-F2, R23-F1): the installed direction rule of one tick (UnitMovementAgent.TickMovement, pinned by the native contract).
        // Waypoints are skipped only while (m_IsInForceMode || m_FollowPrecomputedPath) (IL_013c-015e). The direction is set straight to the
        // waypoint, (m_NextWaypoint - position) / max(distance, 0.0001) (IL_01a4-01c2), with no Lerp and no RotateTowards, when
        // (m_FirstTick && HasNavmeshObstacles) || (m_FirstTick && m_Velocity.sqrMagnitude < 0.1 && CombatMode) || m_IsInForceMode ||
        // m_FollowPrecomputedPath (IL_00bd-00e1, IL_0280-02a9); otherwise native steers (IL_02ae-0339). The installed game only ever stores false
        // into m_FollowPrecomputedPath (FollowPrecomputedPath IL_003b, OnPathComplete IL_00a3), so a non-forced agent never skips and steers on every
        // tick but the first-tick snap.
        internal struct NativeTickRule
        {
            public bool SkipsWaypoints, DirectDirection;
            public override string ToString() => (DirectDirection ? "direct" : "steering") + (SkipsWaypoints ? "+skip" : "");
        }

        internal static NativeTickRule RuleOf(MountedSteeringFacts steering) => new NativeTickRule
        {
            SkipsWaypoints = steering.ForceMode || steering.FollowPrecomputedPath,
            DirectDirection = steering.FirstTick && steering.NavmeshObstacles || steering.FirstTick && steering.VelocitySqr < 0.1f && steering.InCombat ||
                steering.ForceMode || steering.FollowPrecomputedPath
        };

        // Round 24: one tick's shift under the installed rule: the direct direction x speed x delta, or the combat steering (NativeCombatShift).
        internal static Vector2 NativeTickShift(NativeTickRule rule, Vector2 moveDirection, Vector2 waypointOffset, float distance, bool onLastSegment, float speed,
            float combatAngularDegrees, float delta, out Vector2 newDirection, out float effectiveAngularDegrees)
        {
            // Round 25 (R24-F1): installed toWaypoint (IL_01a4-01c2) is (m_NextWaypoint - position) / max(distance, 0.0001) for BOTH branches: the
            // direct direction itself, and the steering target's toWaypoint (a waypoint nearer than 0.1 mm gives a direction shorter than 1).
            var divisor = Math.Max(distance, 0.0001f);
            var toWaypoint = new Vector2(waypointOffset.x / divisor, waypointOffset.y / divisor);
            if (rule.DirectDirection)
            {
                newDirection = toWaypoint;
                effectiveAngularDegrees = float.NaN;
                return new Vector2(newDirection.x * speed * delta, newDirection.y * speed * delta);
            }
            return NativeCombatShift(moveDirection, toWaypoint, distance, onLastSegment, speed, combatAngularDegrees, delta, out newDirection, out effectiveAngularDegrees);
        }

        // Installed TickMovement: on the last segment a position this close to the path's end completes the movement (0.05 m).
        internal const float NativeLastSegmentArrivalMetres = 0.05f;

        // Unity Vector3.Angle (degrees; 0 when either vector is near zero).
        internal static float Angle(Vector2 a, Vector2 b)
        {
            var denominator = Math.Sqrt((a.x * a.x + a.y * a.y) * (double)(b.x * b.x + b.y * b.y));
            if (denominator < 1e-15) return 0f;
            var dot = Math.Max(-1d, Math.Min(1d, (a.x * b.x + a.y * b.y) / denominator));
            return (float)(Math.Acos(dot) * 180d / Math.PI);
        }

        private static Vector2 MoveTowards(Vector2 current, Vector2 target, float maxDelta)
        {
            var dx = target.x - current.x; var dy = target.y - current.y; var d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d <= maxDelta || d < 1e-12f) return target;
            return new Vector2(current.x + dx / d * maxDelta, current.y + dy / d * maxDelta);
        }

        // Unity Vector3.RotateTowards restricted to the horizontal plane.
        internal static Vector2 RotateTowards(Vector2 current, Vector2 target, float maxRadians, float maxMagnitude)
        {
            var currentLength = Length(current); var targetLength = Length(target);
            if (currentLength > 1e-5f && targetLength > 1e-5f)
            {
                var dot = (current.x * target.x + current.y * target.y) / (currentLength * targetLength);
                if (dot > 1f - 1e-6f) return MoveTowards(current, target, maxMagnitude);
                var angle = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, dot)));
                var step = Math.Min(maxRadians, angle);
                var sign = current.x * target.y - current.y * target.x >= 0f ? 1f : -1f;
                var cos = (float)Math.Cos(step * sign); var sin = (float)Math.Sin(step * sign);
                var ux = current.x / currentLength; var uy = current.y / currentLength;
                var magnitude = currentLength + Math.Max(-maxMagnitude, Math.Min(maxMagnitude, targetLength - currentLength));
                return new Vector2((ux * cos - uy * sin) * magnitude, (ux * sin + uy * cos) * magnitude);
            }
            return MoveTowards(current, target, maxMagnitude);
        }

        // PR #70 round 16 (R13-F5, R15-F1, R15-F2): ONE installed TickMovement tick of the agent's own path at a given duration, the single
        // production simulation shared by the first-tick decision's candidates, its interior-stop search and the step-executable duration. From
        // the agent's cursor native skips a (follow-precomputed, not last) waypoint while its distance from the mount is below m_Speed
        // (agentSpeed) x THIS duration, then shifts by the installed combat steering at MaxSpeed (speed) x the duration (NativeCombatShift: the
        // agent speed decides skipping, MaxSpeed the shift). Only when the selected waypoint is the path's last does the endpoint completion
        // apply (its plane passed against the previous point, or within NativeLastSegmentArrivalMetres), which moves the mount ONTO the path's
        // end. Stop is where the tick leaves the mount.
        internal struct NativeTick
        {
            public bool Moving;
            public int Selected;
            public bool OnLast;
            public float Distance;
            public Vector2 Unit, Shift, Direction;
            public float EffectiveAngular;
            public bool Passed, Snapped;
            // Round 24: the tick's installed direction rule (Direct: no steering) and, for a steering tick, its target Lerp(MoveDirection, unit, 0.5).
            public bool Direct;
            public Vector2 Target;
            public Vector3 Stop, SteeringPoint;
            // The shift passes the selected waypoint (a candidate of the waypoint resolution, not an interior stop).
            public bool PassesWaypoint => Length(Shift) > Distance;
            public override string ToString() => "waypoint#" + Selected + (OnLast ? "(end)" : "(interior)") + ",moving=" + Moving + ",shift=" + Length(Shift).ToString("R") +
                ",snapped=" + Snapped + ",stop=(" + Stop.x.ToString("R") + "," + Stop.z.ToString("R") + ")";
        }

        internal static NativeTick SimulateTick(IList<Vector3> path, int cursor, Vector3 origin, Vector2 moveDirection, float speed, float agentSpeed,
            float combatAngular, float delta, NativeTickRule rule, Vector2? cachedWaypoint = null)
        {
            var tick = new NativeTick { Selected = cursor, Stop = origin, OnLast = path != null && cursor >= path.Count - 1 };
            if (path == null || cursor < 0 || cursor >= path.Count || !(delta > 0f)) return tick;
            var index = cursor;
            var waypoint = SteeringPoint(path, index, cursor, cachedWaypoint);
            var distance = PlanarDistance(waypoint, origin);
            while (rule.SkipsWaypoints && index < path.Count - 1 && distance < agentSpeed * delta)
            {
                waypoint = path[++index];
                distance = PlanarDistance(waypoint, origin);
            }
            tick.SteeringPoint = waypoint;
            tick.Selected = index;
            tick.OnLast = index >= path.Count - 1;
            tick.Distance = distance;
            // Round 25 (R24-F1): installed TickMovement has no early return for a near or coincident waypoint: it divides by max(distance, 0.0001)
            // (a coincident waypoint gives toWaypoint 0: no direct movement, a steering target of half MoveDirection), moves, and counts the
            // waypoint as passed (distance <= 0.0001). Unit is that installed toWaypoint (also the target TurnEstablished/ForwardCollinear judge).
            tick.Unit = new Vector2((waypoint.x - origin.x) / Math.Max(distance, 0.0001f), (waypoint.z - origin.z) / Math.Max(distance, 0.0001f));
            tick.Direct = rule.DirectDirection;
            tick.Target = rule.DirectDirection ? tick.Unit : NativeSteeringTarget(moveDirection, tick.Unit);
            tick.Shift = NativeTickShift(rule, moveDirection, new Vector2(waypoint.x - origin.x, waypoint.z - origin.z), distance, tick.OnLast, speed, combatAngular, delta,
                out tick.Direction, out tick.EffectiveAngular);
            tick.Moving = true;
            var stop = new Vector3(origin.x + tick.Shift.x, origin.y, origin.z + tick.Shift.y);
            var previous = index > 0 ? path[index - 1] : origin;
            tick.Passed = distance <= 0.0001f || (waypoint.x - previous.x) * (waypoint.x - stop.x) + (waypoint.z - previous.z) * (waypoint.z - stop.z) < 0f;
            tick.Snapped = tick.OnLast && (tick.Passed || GeometryUtils.MechanicsDistance(stop, waypoint) < NativeLastSegmentArrivalMetres);
            tick.Stop = tick.Snapped ? path[path.Count - 1] : stop;
            return tick;
        }

        // The navigation route determines horizontal travel and sample spacing. Sight uses the
        // installed physical placement of each hypothetical sample, with the live current pose kept exact.
        private static Func<Vector3, Vector3, Vector3, bool> GroundedRouteAdmission(UnitEntityData mount, MountedPairSingleAttack probe,
            Vector3? liveOrigin = null) => GroundedRouteAdmission(mount.FlyHeight, probe, liveOrigin);

        private static Func<Vector3, Vector3, Vector3, bool> GroundedRouteAdmission(float flyHeight, MountedPairSingleAttack probe,
            Vector3? liveOrigin)
        {
            return (point, from, to) =>
            {
                // Walk and the disc's start check signal zero progress with a zero-length segment.
                // A later visit to the same coordinates still has a travel heading and grounds normally.
                if (from.x == to.x && from.z == to.z)
                    return probe.EvaluateCurrentNativeAdmission() == MountedPairNativeAdmissionState.Admitted;
                // A steering shift is horizontal. Only the current connection has an observed incoming height.
                var origin = liveOrigin ?? point;
                var shift = liveOrigin.HasValue ? new Vector3(point.x - origin.x, 0f, point.z - origin.z) : Vector3.zero;
                var settled = Kingmaker.View.UnitMovementAgentBase.Move(origin, shift, flyHeight);
                return probe.EvaluateNativeAdmissionAtMountPosition(settled, to - from) == MountedPairNativeAdmissionState.Admitted;
            };
        }

        // Native starts with the agent's cached waypoint. SetWaypoint refreshes it from the path
        // only if the tick advances the cursor. On completion native separately uses the full path end.
        private static Vector3 SteeringPoint(IList<Vector3> path, int index, int cursor, Vector2? cachedWaypoint)
        {
            var point = path[index];
            return index == cursor && cachedWaypoint.HasValue
                ? new Vector3(cachedWaypoint.Value.x, point.y, cachedWaypoint.Value.y)
                : point;
        }

        private static float PlanarDistance(Vector3 point, Vector3 origin) => Length(new Vector2(point.x - origin.x, point.z - origin.z));

        // Installed TickMovement first moves by its horizontal shift, then passes the path end minus the
        // resulting transform position to Move when it completes the last segment. The static movement helper
        // performs the same ground placement without writing the transform.
        private static Vector3 PredictStrikeStop(UnitEntityData mount, Vector3 origin, NativeTick tick)
        {
            var flyHeight = mount.FlyHeight;
            var shifted = Kingmaker.View.UnitMovementAgentBase.Move(origin, new Vector3(tick.Shift.x, 0f, tick.Shift.y), flyHeight);
            return tick.Snapped ? Kingmaker.View.UnitMovementAgentBase.Move(shifted, tick.Stop - shifted, flyHeight) : shifted;
        }

        // Round 16: a step tick's settled physical travel is the straight displacement SettleStepTravel measures from the tick's start to where
        // installed TickMovement leaves the mount (endpoint completion included); it must stay within the physical step remainder. A completion
        // (snap) is executable only when the path's end lies within the remainder; an unsnapped stop on the selected last segment keeps
        // StepMarginMetres from both completion triggers (the 0.05 m disc and the final plane), so a rounding difference cannot turn it into an
        // unaffordable completion. An unsnapped shift is bounded by the allocation's physical reservation (speed x duration). physicalLeft
        // +Infinity (not a step): always executable.
        internal const float StepMarginMetres = 0.0001f;
        internal static bool StepSettlementAdmits(NativeTick tick, IList<Vector3> path, Vector3 origin, float physicalLeft)
        {
            if (float.IsPositiveInfinity(physicalLeft) || !tick.Moving) return true;
            if (tick.Snapped) return GeometryUtils.MechanicsDistance(origin, tick.Stop) <= physicalLeft;
            if (!tick.OnLast || GeometryUtils.MechanicsDistance(origin, path[path.Count - 1]) <= physicalLeft) return true;
            var waypoint = tick.SteeringPoint;
            var previous = tick.Selected > 0 ? path[tick.Selected - 1] : origin;
            double sx = waypoint.x - previous.x, sz = waypoint.z - previous.z, length = Math.Sqrt(sx * sx + sz * sz);
            var plane = length > 1e-6d ? ((waypoint.x - tick.Stop.x) * sx + (waypoint.z - tick.Stop.z) * sz) / length : double.MaxValue;
            return GeometryUtils.MechanicsDistance(tick.Stop, waypoint) >= NativeLastSegmentArrivalMetres + StepMarginMetres && plane >= StepMarginMetres;
        }

        // A tick straight toward a point the unit already stands on: no movement, and the game goes on to the next point. Not the path's last
        // point, where the walk is over; and not a steering tick, which moves ahead at half speed there.
        internal static bool OnlyPassesItsPoint(NativeTick tick, Vector3 origin) => tick.Moving && tick.Direct && !tick.OnLast && tick.Passed &&
            GeometryUtils.MechanicsDistance(origin, tick.Stop) < StepMinimumDisplacementMetres;

        // Round 16 (R13-F5, R15-F1, R15-F2): the longest duration within the permitted one whose installed tick (SimulateTick: the waypoint
        // native selects at THAT duration, its steering and its completion) settles within the physical step remainder. The permitted duration
        // itself when it settles within it; otherwise a downward scan at the established resolution (InDiscSampleMetres of shift, at least
        // InteriorStopCandidatesPerTick candidates), the boundary refined by bisection and backed off by StepMarginMetres of shift (re-checked);
        // 0 when no positive duration settles within the remainder. Selected is the tick at the returned duration.
        // Round 20 (R19-F1): EVERY positive return (the permitted duration, the scan back-off, the verified scan sample and the final bisection's
        // result) is Executable: its settled stop, the float-representable position SimulateTick computes (origin + shift, rounded as the world
        // position will be), displaces the mount by at least StepMinimumDisplacementMetres and by no more than the physical remainder, and keeps
        // the completion margin. Far from the origin a remainder smaller than the spacing of adjacent positions along the heading can round the
        // stop back onto the origin (no movement while the native counter advances) or forward beyond the remainder; such a duration is not
        // returned. A scan sample that settles but is not executable falls through to the classified bisection below; zero when no representable
        // legal move is verified (native's denial ends the step promptly). Not a step (physicalLeft +Infinity): the permitted duration, unchanged.
        internal static float StepExecutableDuration(IList<Vector3> path, int cursor, Vector3 origin, Vector2 moveDirection, float speed, float agentSpeed,
            float combatAngular, NativeTickRule rule, float physicalLeft, float permitted, out NativeTick selected, out int evaluated,
            Vector2? cachedWaypoint = null)
        {
            evaluated = 1;
            selected = SimulateTick(path, cursor, origin, moveDirection, speed, agentSpeed, combatAngular, permitted, rule, cachedWaypoint);
            if (!(permitted > 0f) || !(speed > 0f)) return Math.Max(0f, permitted);
            if (float.IsPositiveInfinity(physicalLeft) || Executable(selected, path, origin, physicalLeft, moveDirection, combatAngular)) return permitted;
            var step = Math.Max(InDiscSampleMetres / speed, permitted / InteriorStopCandidatesPerTick);
            var bad = permitted;
            var t = permitted;
            while (true)
            {
                t -= step;
                if (!(t > 0f)) break;
                evaluated++;
                if (!StepSettlementAdmits(SimulateTick(path, cursor, origin, moveDirection, speed, agentSpeed, combatAngular, t, rule, cachedWaypoint), path, origin, physicalLeft))
                { bad = t; continue; }
                float low = t, high = bad;
                for (var i = 0; i < 40; i++)
                {
                    var mid = (low + high) * 0.5f;
                    evaluated++;
                    if (StepSettlementAdmits(SimulateTick(path, cursor, origin, moveDirection, speed, agentSpeed, combatAngular, mid, rule, cachedWaypoint), path, origin, physicalLeft))
                        low = mid;
                    else high = mid;
                }
                // Round 18 (R16-F3): the margin back-off stays inside the verified interval [t, low]; when it would leave it, the interval's
                // midpoint is taken instead, and the verified sample t itself when that re-check fails (never zero while a verified positive
                // duration exists). Round 20 (R19-F1): both are returned only when Executable (settled representable displacement within
                // [floor, remainder], completion margin kept); otherwise the interval below the smallest unsettled sample is resolved by the
                // classified bisection.
                var backed = InsideVerified(low - StepMarginMetres / speed, t, low);
                evaluated++;
                var candidate = SimulateTick(path, cursor, origin, moveDirection, speed, agentSpeed, combatAngular, backed, rule, cachedWaypoint);
                if (Executable(candidate, path, origin, physicalLeft, moveDirection, combatAngular)) { selected = candidate; return backed; }
                evaluated++;
                candidate = SimulateTick(path, cursor, origin, moveDirection, speed, agentSpeed, combatAngular, t, rule, cachedWaypoint);
                if (Executable(candidate, path, origin, physicalLeft, moveDirection, combatAngular)) { selected = candidate; return t; }
                bad = high;
                break;
            }
            // Round 17 (R16-F3): the interval between zero and the last bad sample (below one scan step) is resolved before returning zero.
            // Round 19 (R18-F1): each bisection sample is classified by the existing evaluator (ClassifyStep) instead of one executable/not
            // result: a sample that does not settle within the remainder (overspends, or ends within StepMarginMetres of a completion trigger)
            // is too LONG and lowers the upper bound; a sample that settles but displaces the mount less than StepMinimumDisplacementMetres (or
            // does not move) is too SHORT and raises the lower bound; an executable sample is recorded as verified and raises the lower bound
            // toward the settlement limit. The installed tick is path dependent (waypoint selection, steering, completion), so the predicate is
            // not assumed monotonic: a too-short sample ABOVE a verified executable one contradicts the bracket and is treated conservatively as
            // an upper bound (the search never extends beyond it). Same 40 samples, same 0.01 mm floor and 0.1 mm margin, no new tolerance.
            float lowest = 0f, highest = bad, firstVerified = 0f, lastVerified = 0f;
            for (var i = 0; i < 40; i++)
            {
                var mid = (lowest + highest) * 0.5f;
                evaluated++;
                var sample = mid > 0f
                    ? ClassifyStep(SimulateTick(path, cursor, origin, moveDirection, speed, agentSpeed, combatAngular, mid, rule, cachedWaypoint), path, origin, physicalLeft, moveDirection, combatAngular)
                    : StepSample.TooLong;
                if (sample == StepSample.Executable)
                {
                    lowest = mid; lastVerified = mid;
                    if (!(firstVerified > 0f)) firstVerified = mid;
                }
                else if (sample == StepSample.TooShort && !(lastVerified > 0f)) lowest = mid;
                else highest = mid;
            }
            // Round 18 (R16-F3), round 19 (R18-F1): the back-off stays inside the verified interval [firstVerified, lastVerified] (both
            // endpoints executable samples; with no assumed monotonicity, zero is no longer a verified lower end): its midpoint when the margin
            // would leave it. The selected duration is re-checked through the current-tick simulation and settlement validation (Executable)
            // before it is returned: the back-off, else the verified lastVerified itself. Zero only when no positive, displacing duration was
            // verified: native's denial branch then ends the step promptly.
            if (lastVerified > 0f)
            {
                var lowBacked = InsideVerified(lastVerified - StepMarginMetres / speed, firstVerified, lastVerified);
                evaluated++;
                var candidate = SimulateTick(path, cursor, origin, moveDirection, speed, agentSpeed, combatAngular, lowBacked, rule, cachedWaypoint);
                if (Executable(candidate, path, origin, physicalLeft, moveDirection, combatAngular)) { selected = candidate; return lowBacked; }
                evaluated++;
                candidate = SimulateTick(path, cursor, origin, moveDirection, speed, agentSpeed, combatAngular, lastVerified, rule, cachedWaypoint);
                if (Executable(candidate, path, origin, physicalLeft, moveDirection, combatAngular)) { selected = candidate; return lastVerified; }
            }
            selected = SimulateTick(path, cursor, origin, moveDirection, speed, agentSpeed, combatAngular, 0f, rule, cachedWaypoint);
            return 0f;
        }

        // Round 18 (R16-F3): a backed-off duration kept strictly inside the verified interval (lower, upper]: the back-off itself when it stays
        // above lower, otherwise the interval's midpoint (positive whenever upper is).
        private static float InsideVerified(float backed, float lower, float upper) => backed > lower && backed > 0f ? backed : (lower + upper) * 0.5f;

        // Round 18: a duration of the interval above zero is executable when it settles within the step remainder AND displaces the mount by at
        // least StepMinimumDisplacementMetres (0.01 mm: a hundredth of the established 1 mm sampling resolution, below every lawful interval the
        // search must keep, e.g. the 0.025 mm of a 50.15 mm start). A shorter move is no movement: the search returns zero and native's denial
        // branch ends the step promptly instead of a series of ever-smaller moves toward the completion margin.
        // Round 19 (R18-F1): the same two guards, reported separately (ClassifyStep) so the search moves the bound the failing guard implies:
        // TooLong when the tick does not settle within the remainder (StepSettlementAdmits, which keeps the 0.1 mm completion margin), TooShort
        // when it settles but does not move or moves less than the floor. Executable is exactly ClassifyStep == Executable.
        // Round 20 (R19-F1): the settled stop is the float-representable position (SimulateTick: origin + shift); an unsnapped stop whose
        // settled displacement exceeds the physical remainder (a rounding forward) is TooLong as well, and one rounded back below the floor
        // (or onto the origin) TooShort.
        internal const float StepMinimumDisplacementMetres = 0.00001f;
        internal enum StepSample { Executable, TooShort, TooLong }
        // Round 23 (R22-F2): at a readable ZERO combat angular speed a moving candidate is established only when its own required turn is exactly
        // zero (TurnEstablished); any other candidate is TooLong: a longer duration can only skip further waypoints, so the search lowers the
        // upper bound and keeps a shorter aligned executable duration when one exists (zero when none does).
        internal static StepSample ClassifyStep(NativeTick tick, IList<Vector3> path, Vector3 origin, float physicalLeft, Vector2 moveDirection, float combatAngular)
        {
            if (!StepSettlementAdmits(tick, path, origin, physicalLeft)) return StepSample.TooLong;
            if (tick.Moving && !TurnEstablished(tick, moveDirection, combatAngular)) return StepSample.TooLong;
            var settled = GeometryUtils.MechanicsDistance(origin, tick.Stop);
            if (tick.Moving && settled > physicalLeft) return StepSample.TooLong;
            return tick.Moving && settled >= StepMinimumDisplacementMetres ? StepSample.Executable : StepSample.TooShort;
        }
        private static bool Executable(NativeTick tick, IList<Vector3> path, Vector3 origin, float physicalLeft, Vector2 moveDirection, float combatAngular) =>
            ClassifyStep(tick, path, origin, physicalLeft, moveDirection, combatAngular) == StepSample.Executable;

        // Round 23 (R22-F2), round 24 (R22-F2, R23-F1): whether a candidate tick's direction is established under the installed rule. A direct
        // tick (no steering): always. A steering tick with a positive, finite combat angular speed: the modelled steering (NativeCombatShift). A
        // steering tick with a readable ZERO: only an exactly forward-collinear target. Installed TickMovement rotates MoveDirection toward
        // Lerp(MoveDirection, toWaypoint, 0.5) by RotateTowards(angular x delta); for a target exactly collinear with and pointing the same way as
        // MoveDirection the rotation needs no angle (RotateTowards moves the vector toward the target, as SimulateTick computes), whatever the
        // normalisation rounding of the two vectors. Exactness: each float x float product is exact in double, so the cross products are equal
        // only for exactly collinear vectors, and the dot product must be positive (opposite directions are a turn). Any other target is a turn
        // at zero angular speed: not established. A negative or non-finite angular speed is never established (callers refuse it first).
        internal static bool TurnEstablished(NativeTick tick, Vector2 moveDirection, float combatAngular) =>
            tick.Moving && tick.Direct ||
            combatAngular > 0f && !float.IsInfinity(combatAngular) ||
            combatAngular == 0f && tick.Moving && ForwardCollinear(moveDirection, tick.Target);

        internal static bool ForwardCollinear(Vector2 a, Vector2 b) =>
            (double)a.x * b.y == (double)a.y * b.x && (double)a.x * b.x + (double)a.y * b.y > 0d;

        // PR #70 R8-F6 (round 10): the restricted single tick predicted with the installed steering rule from the agent's live state: its own
        // path and cursor, MoveDirection, speed (MaxSpeed), combat angular speed and waypoint-skip facts. The allowance is a time
        // (allowedMetres / speed); a shift that would pass the waypoint the agent steers to is shortened (the delta returned is smaller), and
        // a waypoint native would skip at that delta is not predicted (refused, conservative). The stop is where this tick leaves the mount
        // (it moves no further under the single-action limit), judged with the production admission under the new direction. On success
        // Route is [origin, stop], RouteMetres the granted time x speed (the adapter returns that delta to native movement).
        // Round 16 (R13-F5, R15-F1, R15-F2): every candidate's stop is the installed tick at that candidate's own duration (SimulateTick: native
        // selection with skipping, steering, completion only on a selected last segment), and physicalStepLeft (a step's physical remainder,
        // +Infinity otherwise) admits only a candidate whose settled travel stays within it (StepSettlementAdmits).
        // Round 17 (R16-F4): allowedTick is the permitted DURATION exactly as the adapter will return it (never allowedMetres / speed, whose
        // rounding can move native's strict skip threshold); every candidate is a duration and Duration is the selected one, returned as it is.
        internal static Result EvaluateFirstTickNative(UnitEntityData rider, UnitEntityData mount, UnitEntityData target, IList<Vector3> agentPath, int cursor,
            float allowedTick, float speed, Vector2 moveDirection, float combatAngular, float currentAgentSpeed, NativeTickRule rule, float physicalStepLeft,
            Vector2? cachedWaypoint = null, Approach qualified = null)
        {
            var result = new Result();
            if (rider?.View == null || mount?.View == null || target?.View == null || agentPath == null) { result.Detail = "unavailable"; return result; }
            var probe = new MountedPairSingleAttack(target, rider, mount, true, false);
            probe.Init(rider);
            result.Plan = PlanIdentity.Of(probe);
            result.PairRadius = probe.PairApproachRadius;
            var origin = mount.Position;
            if (cursor < 0 || cursor >= agentPath.Count) { result.Detail = "agent-cursor-outside-path"; return result; }
            var fullDelta = speed > 0f && allowedTick > 0f ? allowedTick : 0f;
            if (!(fullDelta > 0f)) { result.Detail = "no-movement(allowedTick=" + allowedTick.ToString("R") + ")"; return result; }
            // Round 11 (R10-F1): the waypoint native steers to and the delta returned to native are resolved together. For a candidate waypoint
            // the delta is the full allowance, shortened when the shift would pass that waypoint; native skips a (follow-precomputed, not last)
            // waypoint while its distance from the mount is below m_Speed x THAT delta, and then steers to the next one, whose own delta is
            // resolved the same way. The result is accepted only when it is consistent: native's own selection at the final delta (SimulateTick)
            // is the resolved waypoint (every skipped waypoint skipped at that delta, the selected one not). Round 12 (R11-F4): when that stop does
            // not admit the strike (or is inconsistent), the longer executable alternative is evaluated before refusing: the resolution starts at
            // the next waypoint, so every waypoint before it must be skipped by native at the delta that alternative returns (checked), until the
            // route's last point was tried.
            string firstDetail = null;
            var alternatives = 0;
            for (var start = cursor; start < agentPath.Count; alternatives++)
            {
                var index = start;
                Vector3 waypoint;
                Vector2 unit = default(Vector2), shift = default(Vector2), ignored;
                float distance = 0f, delta = fullDelta;
                bool onLast = false, stopsAtWaypoint = false, moving = true;
                for (;;)
                {
                    waypoint = SteeringPoint(agentPath, index, cursor, cachedWaypoint);
                    onLast = index >= agentPath.Count - 1;
                    var toWaypoint = new Vector2(waypoint.x - origin.x, waypoint.z - origin.z);
                    distance = Length(toWaypoint);
                    // Round 25 (R24-F1): a near or coincident waypoint is skipped only under the installed skip rule; otherwise native steers to it
                    // with the installed toWaypoint (divided by max(distance, 0.0001)); no candidate is withheld as non-moving here.
                    if (!(distance > 1e-6f) && rule.SkipsWaypoints && !onLast && currentAgentSpeed > 0f) { index++; continue; }
                    unit = new Vector2(toWaypoint.x / Math.Max(distance, 0.0001f), toWaypoint.y / Math.Max(distance, 0.0001f));
                    delta = fullDelta;
                    stopsAtWaypoint = false;
                    float ignoredAngular;
                    shift = NativeTickShift(rule, moveDirection, toWaypoint, distance, onLast, speed, combatAngular, delta, out ignored, out ignoredAngular);
                    if (Length(shift) > distance)
                    {
                        stopsAtWaypoint = true;
                        float low = 0f, high = fullDelta;
                        for (var i = 0; i < 40; i++)
                        {
                            var mid = (low + high) * 0.5f;
                            if (Length(NativeTickShift(rule, moveDirection, toWaypoint, distance, onLast, speed, combatAngular, mid, out ignored, out ignoredAngular)) > distance) high = mid; else low = mid;
                        }
                        delta = low;
                    }
                    if (rule.SkipsWaypoints && !onLast && distance < currentAgentSpeed * delta) { index++; continue; }
                    break;
                }
                string detail = null;
                var tick = default(NativeTick);
                if (!moving) detail = "no-movement(allowedTick=" + allowedTick.ToString("R") + ";start=" + start + ")";
                else
                {
                    tick = SimulateTick(agentPath, cursor, origin, moveDirection, speed, currentAgentSpeed, combatAngular, delta, rule, cachedWaypoint);
                    if (tick.Selected != index || !tick.Moving)
                        detail = "native-waypoint-unresolved(cursor=" + cursor + ";selected=" + index + ";nativeSelects=" + tick.Selected +
                            ";agentSpeed=" + currentAgentSpeed.ToString("R") + ";delta=" + delta.ToString("R") + ")";
                }
                var admitted = false;
                var stop = tick.Stop;
                if (detail == null)
                {
                    stop = PredictStrikeStop(mount, origin, tick);
                    var newDirection = tick.Direction;
                    var settles = float.IsPositiveInfinity(physicalStepLeft) ||
                        Executable(tick, agentPath, origin, physicalStepLeft, moveDirection, combatAngular);
                    // Round 23 (R22-F2): the candidate's steering must be established (TurnEstablished: an exactly aligned tick at zero angular speed).
                    admitted = settles &&
                        QualifiedTerminalAdmits(qualified?.Terminal, agentPath, cursor, origin, tick) && Length(newDirection) > 1e-6f && TurnEstablished(tick, moveDirection, combatAngular) &&
                        probe.EvaluateNativeAdmissionAtMountPosition(stop, new Vector3(newDirection.x, 0f, newDirection.y)) == MountedPairNativeAdmissionState.Admitted;
                    var turn = Angle(moveDirection, new Vector2((moveDirection.x + unit.x) * 0.5f, (moveDirection.y + unit.y) * 0.5f));
                    detail = "first-tick(origin=" + origin + ";cursor=" + cursor + ";waypoint#" + index + "=" + waypoint + (onLast ? "(end)" : "(interior)") + ";segment=" +
                        distance.ToString("R") + ";delta=" + delta.ToString("R") + ";shift=" + Length(tick.Shift).ToString("R") + ";travel=" + GeometryUtils.MechanicsDistance(origin, stop).ToString("R") +
                        ";snapped=" + tick.Snapped + ";stop=" + stop + ";stopX=" + stop.x.ToString("R") +
                        ";stopY=" + stop.y.ToString("R") + ";stopZ=" + stop.z.ToString("R") + ";turnToTarget=" + turn.ToString("R") + ";turnCapacity=" + (tick.EffectiveAngular * delta).ToString("R") +
                        ";baseTurnCapacity=" + (combatAngular * delta).ToString("R") +
                        ";direction=(" + newDirection.x.ToString("R") + "," + newDirection.y.ToString("R") + ");" + (stopsAtWaypoint ? (onLast ? "reaches-route-end" : "stops-at-waypoint") : "interior") +
                        (float.IsPositiveInfinity(physicalStepLeft) ? "" : ";stepTravelLeft=" + physicalStepLeft.ToString("R") + ";settlesWithinStep=" + settles) +
                        ";admitted=" + admitted + (alternatives > 0 ? ";alternative=" + alternatives + ";shorterRefused={" + firstDetail + "}" : "") + ")";
                }
                if (admitted)
                {
                    result.Detail = detail;
                    result.Path = PathOutcome.Complete;
                    result.Route = new List<Vector3> { origin, stop };
                    result.Duration = delta;
                    result.RouteMetres = delta * speed;
                    result.ArrivalRadius = ArrivalRadii[ArrivalRadii.Length - 1];
                    return result;
                }
                if (firstDetail == null) firstDetail = detail;
                if (onLast || index >= agentPath.Count - 1) break;
                start = index + 1;
            }
            // PR #70 R12-F2 (round 15): the viable INTERIOR stops of the current steered tick at the established resolution (InDiscSampleMetres of
            // shift, i.e. durations k x InDiscSampleMetres / speed below the full allowance), each the installed tick at that duration (round 16:
            // SimulateTick, the waypoint selection with skipping, its steering and its last-segment completion) that settles within a step's
            // physical remainder. The first (shortest) stop admitting the strike is returned with exactly that duration: a visible part of the
            // tick that ends before the full-duration or waypoint-distance candidate is not hidden by a larger grant. Round 18 (R17-F2): a
            // duration whose shift passes its selected waypoint is evaluated at its native settled stop as well (SimulateTick: on an interior
            // segment native does not snap back, the mount ends beyond the waypoint and the cursor advances; on the last segment the completion
            // puts it on the end), and the full permitted duration is the last candidate (its native stop, whatever the waypoint resolution above
            // shortened), so every candidate is judged at the stop native leaves the mount at.
            var interiorStep = Math.Max(InDiscSampleMetres / speed, fullDelta / InteriorStopCandidatesPerTick);
            var interiorTried = 0;
            for (var k = 1; ; k++)
            {
                var dt = k * interiorStep;
                if (!(dt < fullDelta))
                {
                    if ((k - 1) * interiorStep >= fullDelta) break;
                    dt = fullDelta;
                }
                var tick = SimulateTick(agentPath, cursor, origin, moveDirection, speed, currentAgentSpeed, combatAngular, dt, rule, cachedWaypoint);
                if (!tick.Moving || !QualifiedTerminalAdmits(qualified?.Terminal, agentPath, cursor, origin, tick) || !TurnEstablished(tick, moveDirection, combatAngular) ||
                    !float.IsPositiveInfinity(physicalStepLeft) && !Executable(tick, agentPath, origin, physicalStepLeft, moveDirection, combatAngular)) continue;
                interiorTried++;
                var stop = PredictStrikeStop(mount, origin, tick);
                var newDirection = tick.Direction;
                if (!(Length(newDirection) > 1e-6f) ||
                    probe.EvaluateNativeAdmissionAtMountPosition(stop, new Vector3(newDirection.x, 0f, newDirection.y)) != MountedPairNativeAdmissionState.Admitted) continue;
                result.Detail = "first-tick-interior(origin=" + origin + ";cursor=" + cursor + ";waypoint#" + tick.Selected + "=" + tick.SteeringPoint + (tick.OnLast ? "(end)" : "(interior)") +
                    ";delta=" + dt.ToString("R") + ";fullDelta=" + fullDelta.ToString("R") + ";shift=" + Length(tick.Shift).ToString("R") + ";travel=" +
                    GeometryUtils.MechanicsDistance(origin, stop).ToString("R") + ";snapped=" + tick.Snapped + ";stop=" + stop + ";stopX=" + stop.x.ToString("R") + ";stopY=" + stop.y.ToString("R") + ";stopZ=" +
                    stop.z.ToString("R") + ";direction=(" + newDirection.x.ToString("R") + "," + newDirection.y.ToString("R") + ");passesWaypoint=" + tick.PassesWaypoint +
                    ";interiorCandidate=" + k +
                    ";admitted=True;fullAndWaypointRefused={" + firstDetail + "})";
                result.Path = PathOutcome.Complete;
                result.Route = new List<Vector3> { origin, stop };
                result.Duration = dt;
                result.RouteMetres = dt * speed;
                result.ArrivalRadius = ArrivalRadii[ArrivalRadii.Length - 1];
                return result;
            }
            result.Detail = firstDetail + (alternatives > 1 ? ";alternativesTried=" + (alternatives - 1) : "") + ";interiorStopsTried=" + interiorTried;
            return result;
        }

        // R12-F2 (round 15): the interior-stop search never coarsens below this many candidates per tick (1 mm of shift is finer for any real tick).
        internal const int InteriorStopCandidatesPerTick = 4096;

        // Keep the carrier's full endpoint and source samples. The imminent live leg comes
        // from the current mount position and the waypoint cached by the agent at its cursor.
        internal static Result EvaluateRemainingRoute(UnitEntityData rider, UnitEntityData mount, UnitEntityData target, IList<Vector3> agentPath, int cursor,
            float arrivalRadius, IList<Vector3> nativeRoute, float destinationMetres, Vector2 cachedWaypoint, Vector3 carrierStart,
            IList<ArrivalSample> requiredSamples = null)
        {
            var result = new Result();
            if (rider?.View == null || mount?.View == null || target?.View == null || agentPath == null) { result.Detail = "unavailable"; return result; }
            var probe = new MountedPairSingleAttack(target, rider, mount, true, false);
            probe.Init(rider);
            result.Plan = PlanIdentity.Of(probe);
            result.PairRadius = probe.PairApproachRadius;
            if (!QualifiedDeliveryMatches(agentPath, cursor, arrivalRadius, nativeRoute, destinationMetres,
                carrierStart, out var centre, out var truncated, out var sourceEnds, out result.Detail)) return result;
            var position = mount.Position;
            var liveEnd = SteeringPoint(agentPath, cursor, cursor, cachedWaypoint);
            result.DeliveryMatches = true;
            var liveMetres = GeometryUtils.MechanicsDistance(position, liveEnd);
            var remaining = new List<Vector3> { position, liveEnd };
            for (var i = cursor + 1; i < agentPath.Count; i++) remaining.Add(agentPath[i]);
            var last = agentPath[agentPath.Count - 1];
            var onFinalLeg = cursor == agentPath.Count - 1;
            var finalSettlement = onFinalLeg && GeometryUtils.MechanicsDistance(liveEnd, last) > 0f;
            var length = finalSettlement ? FinalLegRouteLength(position, liveEnd, last) : RouteLength(remaining);
            if (!(length > 0f)) { result.Detail = "no-remaining-route"; return result; }

            var sourceCursor = sourceEnds[cursor];
            var tailMatchesPlan = SameWaypoint(liveEnd, agentPath[cursor]);
            for (var i = cursor; i < agentPath.Count; i++)
                tailMatchesPlan &= SameWaypoint(agentPath[i], truncated[i]);
            var onPlanned = tailMatchesPlan && SameWaypoint(position, truncated[cursor - 1]);
            var liveHeading = onFinalLeg && liveMetres > 0f;
            var discCentre = new Vector3(centre.x, last.y, centre.z);
            var discTo = liveHeading ? liveEnd : last;
            var discFrom = liveHeading ? position : PreviousHeadingPoint(remaining, remaining.Count - 1, discTo) ?? agentPath[cursor - 1];
            var navAdmits = GroundedRouteAdmission(mount, probe);
            var liveAdmits = GroundedRouteAdmission(mount, probe, position);
            var elevationUncertain = false;
            var poseAdmitted = GeometryUtils.SqrMechanicsDistance(position, centre) > arrivalRadius * arrivalRadius ||
                probe.EvaluateCurrentNativeAdmission() == MountedPairNativeAdmissionState.Admitted;
            var liveDetail = "planned-identity";
            var admitted = RecordSample(poseAdmitted, position, ArrivalSampleRole.CurrentPose, 0);
            var surfaceOrigin = OnNavigationSurface(position, truncated[cursor - 1], truncated[cursor]);
            if (admitted && onPlanned)
                admitted = RouteInsideDiscAdmits(nativeRoute, destinationMetres, centre, arrivalRadius, navAdmits, firstSegment: sourceCursor,
                    finalSourceSegment: sourceEnds[sourceEnds.Count - 1], finalFrom: discFrom, finalTo: discTo,
                    segmentAdmission: RouteAdmits);
            else if (admitted)
            {
                // Later legs use the navigation-surface estimate. Only samples
                // on the actual live connection can request a deciding-tick stop.
                admitted = LiveLegAdmits(nativeRoute, destinationMetres, sourceCursor, surfaceOrigin, liveEnd, centre, arrivalRadius,
                    RouteAdmits(sourceCursor), out liveDetail);
                if (admitted && !onFinalLeg && tailMatchesPlan)
                    admitted = RouteInsideDiscAdmits(nativeRoute, destinationMetres, centre, arrivalRadius, navAdmits, firstSegment: sourceCursor + 1,
                        finalSourceSegment: sourceEnds[sourceEnds.Count - 1], finalFrom: discFrom, finalTo: discTo, segmentAdmission: RouteAdmits);
                else if (admitted && !onFinalLeg)
                {
                    for (var index = 2; index < remaining.Count && admitted; index++)
                    {
                        var from = remaining[index - 1];
                        var to = remaining[index];
                        var leg = sourceEnds[cursor + index - 1];
                        if (GeometryUtils.MechanicsDistance(from, to) > 0f)
                            admitted = LiveLegAdmits(nativeRoute, destinationMetres, leg, from, to, centre,
                                arrivalRadius, RouteAdmits(leg), out liveDetail);
                        else
                            admitted = CoincidentFutureLegAdmits(remaining, index, centre, arrivalRadius, RouteAdmits(leg), out liveDetail);
                    }
                }
            }
            var finalSource = sourceEnds[sourceEnds.Count - 1];
            admitted = admitted &&
                DiscAdmits(discCentre, arrivalRadius, discFrom, discTo,
                    (point, from, to) => SampleAdmits(point, from, to, ArrivalSampleRole.Disc, finalSource, onFinalLeg)) &&
                (onFinalLeg ? SampleAdmits(last, discFrom, discTo, ArrivalSampleRole.Settlement, finalSource, true) :
                    RecordSample(SettlementAdmits(probe, last, discTo - discFrom, mount.FlyHeight), last, ArrivalSampleRole.Settlement, finalSource));
            if (admitted && requiredSamples != null)
                foreach (var sample in requiredSamples)
                {
                    if (!RequiredSampleAdmits(sample)) { admitted = false; break; }
                }
            result.ArrivalNeedsExactStop = admitted && elevationUncertain;
            result.Detail = "remaining-route(cursor=" + cursor + ";sourceCursor=" + sourceCursor + ";routeMetres=" + length.ToString("R") +
                ";end=" + centre + ";arrivalDisc=" + arrivalRadius.ToString("R") + ";onPlannedSegment=" + onPlanned +
                ";liveLegMetres=" + liveMetres.ToString("R") + ";liveLeg={" + liveDetail + "};destinationMetres=" + destinationMetres.ToString("R") +
                ";liveHeading=" + liveHeading + ";admitted=" + (admitted && !elevationUncertain) +
                ";arrivalNeedsExactStop=" + result.ArrivalNeedsExactStop + ")";
            if (!admitted || elevationUncertain) return result;
            if (finalSettlement) remaining.Add(last);
            result.Path = PathOutcome.Complete;
            result.Route = remaining;
            result.RouteMetres = length;
            result.ArrivalRadius = arrivalRadius;
            return result;

            Func<Vector3, Vector3, Vector3, bool> RouteAdmits(int segment) =>
                (point, from, to) => SampleAdmits(point, from, to, ArrivalSampleRole.Route, segment, segment == sourceCursor);

            bool SampleAdmits(Vector3 point, Vector3 from, Vector3 to, ArrivalSampleRole role, int segment, bool onLiveLeg)
            {
                if (navAdmits(point, from, to)) return true;
                // A witness at this same sample and heading can earn exact-stop
                // evaluation. It cannot authorize ordinary movement.
                if (onLiveLeg && GeometryUtils.MechanicsDistance(from, to) > 0f &&
                    DistinctPlacement(position, point, mount.FlyHeight) && liveAdmits(point, from, to))
                {
                    elevationUncertain = true;
                    return true;
                }
                return RecordSample(false, point, role, segment);
            }

            bool RequiredSampleAdmits(ArrivalSample sample)
            {
                if (sample.Role == ArrivalSampleRole.CurrentPose && GeometryUtils.SqrMechanicsDistance(sample.Point, position) == 0f)
                    return true; // The actual current pose was already checked at this point.
                if (sample.Role == ArrivalSampleRole.Disc)
                {
                    // A disc sample belongs to its arrival occurrence. A
                    // failed side sample on an incoming-leg endpoint does
                    // not become a final-heading sample after a turn.
                    // Either centre can identify the shared part of an
                    // ordered leg when the other carrier stops earlier.
                    var point = new Vector3(sample.Point.x, discCentre.y, sample.Point.z);
                    return GeometryUtils.SqrMechanicsDistance(point, discCentre) > arrivalRadius * arrivalRadius ||
                        !SharesDirectedOccurrence(sample, nativeRoute, finalSource, centre) ||
                        SampleAdmits(point, discFrom, discTo, sample.Role, finalSource, onFinalLeg);
                }
                // The current settlement point was already checked. A former
                // route or settlement sample keeps its meaning only on a
                // corresponding remaining leg that still reaches that point.
                var segment = EstablishedSourceLeg(sample.Source, sample.Segment, nativeRoute, sample.Point);
                for (var i = cursor; i < agentPath.Count; i++)
                {
                    if (segment > 0 && sourceEnds[i] != segment) continue;
                    var from = i == cursor ? surfaceOrigin : agentPath[i - 1];
                    var to = i == cursor ? liveEnd : agentPath[i];
                    if (segment > 0)
                    {
                        if (ProjectSourceSample(sample.Point, sample.Source[sample.Segment - 1], sample.Source[sample.Segment],
                            from, to, out var projected) && !AdmitsOnLeg(projected)) return false;
                    }
                    else
                        foreach (var t in OnSegment(sample.Point, from, to))
                            if (!AdmitsOnLeg(Vector3.Lerp(from, to, t))) return false;

                    bool AdmitsOnLeg(Vector3 point)
                    {
                        if (GeometryUtils.SqrMechanicsDistance(point, discCentre) > arrivalRadius * arrivalRadius ||
                            SampleAdmits(point, from, to, ArrivalSampleRole.Route, sourceEnds[i], i == cursor)) return true;
                        result.FailedArrivalSample = sample;
                        return false;
                    }
                }
                return true;
            }

            bool RecordSample(bool accepted, Vector3 sample, ArrivalSampleRole role, int segment)
            {
                if (!accepted && !result.FailedArrivalSample.HasValue)
                    result.FailedArrivalSample = new ArrivalSample(sample, role,
                        role == ArrivalSampleRole.Disc ? centre : sample, nativeRoute, segment);
                return accepted;
            }
        }

        internal static bool QualifiedDeliveryMatches(IList<Vector3> delivered, int cursor, float radius,
            IList<Vector3> source, float destination, Vector3 carrierStart, out Vector3 centre, out List<Vector3> truncated,
            out List<int> sourceEnds, out string detail)
        {
            centre = default(Vector3);
            truncated = null;
            sourceEnds = null;
            detail = "no-revalidated-route";
            if (source == null || source.Count < 2 || float.IsNaN(destination) || !(radius > 0f) ||
                delivered == null || cursor < 1 || cursor >= delivered.Count) return false;
            sourceEnds = new List<int>();
            centre = PointAt(source, destination, out _, out _, out truncated, sourceEnds);
            detail = "agent-path-not-revalidated-route";
            if (truncated == null || truncated.Count != delivered.Count) return false;
            if (!SameWaypoint(delivered[0], carrierStart)) { detail = "agent-path-not-revalidated-start"; return false; }
            for (var i = 1; i < truncated.Count; i++)
                if (!(GeometryUtils.MechanicsDistance(truncated[i], delivered[i]) <= WaypointPassedMetres &&
                    Math.Abs(truncated[i].y - delivered[i].y) <= WaypointPassedMetres)) return false;
            return true;
        }

        private static Vector3? PreviousHeadingPoint(IList<Vector3> route, int index, Vector3 point)
        {
            for (var i = index - 1; i >= 0; i--)
                if (GeometryUtils.MechanicsDistance(route[i], point) > 0f) return route[i];
            return null;
        }

        private static bool CoincidentFutureLegAdmits(IList<Vector3> remaining, int index, Vector3 centre, float radius,
            Func<Vector3, Vector3, Vector3, bool> admits, out string detail)
        {
            var from = remaining[index - 1];
            var to = remaining[index];
            detail = "coincident-future-leg(index=" + index + ";fromY=" + from.y.ToString("R") + ";toY=" + to.y.ToString("R") + ")";
            if (GeometryUtils.SqrMechanicsDistance(to, centre) > radius * radius) return true;
            // The established projection onto this connected leg collapses to
            // the same location. Check both delivered heights under the headings
            // of the adjacent nonzero legs, even if several vertices coincide.
            var previous = PreviousHeadingPoint(remaining, index, from);
            if (previous.HasValue && (!admits(from, previous.Value, from) || !admits(to, previous.Value, from))) return false;
            for (var next = index + 1; next < remaining.Count; next++)
            {
                if (GeometryUtils.MechanicsDistance(to, remaining[next]) <= 0f) continue;
                return admits(from, to, remaining[next]) && admits(to, to, remaining[next]);
            }
            return previous.HasValue;
        }

        // The radial capture is tested from the shifted pose. The measured route
        // follows the live chord to that capture boundary and settles to the listed end.
        // A later tick can enter deeper; its actual debit and settlement remain native-owned.
        private static float FinalLegRouteLength(Vector3 position, Vector3 cached, Vector3 endpoint)
        {
            double dx = (double)cached.x - position.x, dz = (double)cached.z - position.z;
            var distance = Math.Sqrt(dx * dx + dz * dz);
            var travelToCapture = Math.Max(0d, distance - NativeLastSegmentArrivalMetres);
            var fraction = travelToCapture > 0d ? travelToCapture / distance : 0d;
            double sx = (double)endpoint.x - position.x - dx * fraction;
            double sz = (double)endpoint.z - position.z - dz * fraction;
            return (float)(travelToCapture + Math.Sqrt(sx * sx + sz * sz));
        }

        private static bool SettlementAdmits(MountedPairSingleAttack probe, Vector3 endpoint, Vector3 travel, float flyHeight) =>
            SettlementAdmission(probe, endpoint, travel, flyHeight) == MountedPairNativeAdmissionState.Admitted;

        private static MountedPairNativeAdmissionState SettlementAdmission(MountedPairSingleAttack probe, Vector3 endpoint, Vector3 travel, float flyHeight)
        {
            // The second Move receives endpoint - postShift. Its ground cast starts from
            // their sum, including the full listed height, not the horizontal steering height.
            var settled = Kingmaker.View.UnitMovementAgentBase.Move(endpoint, Vector3.zero, flyHeight);
            return probe.EvaluateNativeAdmissionAtMountPosition(settled, travel);
        }

        private static Vector3 OnNavigationSurface(Vector3 position, Vector3 from, Vector3 to)
        {
            double dx = (double)to.x - from.x, dz = (double)to.z - from.z;
            var lengthSquared = dx * dx + dz * dz;
            var t = lengthSquared > 0d ? (((double)position.x - from.x) * dx + ((double)position.z - from.z) * dz) / lengthSquared : 0d;
            var height = from.y + ((double)to.y - from.y) * Math.Max(0d, Math.Min(1d, t));
            return new Vector3(position.x, (float)height, position.z);
        }

        private static bool SameWaypoint(Vector3 first, Vector3 second) =>
            first.x == second.x && first.y == second.y && first.z == second.z;

        // R11-F3 (round 14), R14-F1 (round 15): the live leg [position -> liveEnd] wherever it lies inside the FULL arrival radius. Its in-disc chord
        // [u0, u1] (u the live leg's own parameter) is computed in double precision and sampled BY DISTANCE ALONG THE LIVE CHORD itself: every
        // InDiscSampleMetres from its entry, both ends included, whatever its direction relative to the planned segment (a live chord almost
        // perpendicular to the planned segment projects onto a tiny part of it, so samples spaced on the planned segment could leave most of the
        // live chord unchecked). Where the live leg projects onto the planned segment's established in-disc samples (nativeRoute[cursor - 1] ->
        // nativeRoute[cursor], as RouteInsideDiscAdmits samples it), the live points projecting onto those samples are checked as well (retained
        // established samples). Every point is computed explicitly (position + u x leg), never with Vector3.Lerp (Unity clamps its parameter to
        // [0, 1]); every sample uses the live heading.
        // Keep the old source parameter on the live chord, as the planned
        // sample grid does. Nearest-point projection onto the live chord
        // does not preserve that parameter on an offset or rotated leg.
        private static bool ProjectSourceSample(Vector3 point, Vector3 sourceStart, Vector3 sourceEnd, Vector3 from, Vector3 to,
            out Vector3 projected)
        {
            projected = default(Vector3);
            double dx = (double)sourceEnd.x - sourceStart.x, dz = (double)sourceEnd.z - sourceStart.z;
            double x = (double)to.x - from.x, z = (double)to.z - from.z;
            var span = x * dx + z * dz;
            if (Math.Abs(span) <= 1e-7d * Math.Sqrt(dx * dx + dz * dz)) return false;
            var u = (((double)point.x - from.x) * dx + ((double)point.z - from.z) * dz) / span;
            if (!(u >= 0d && u <= 1d)) return false;
            projected = new Vector3((float)(from.x + x * u), (float)(from.y + ((double)to.y - from.y) * u), (float)(from.z + z * u));
            return true;
        }

        internal static bool LiveLegAdmits(IList<Vector3> nativeRoute, float destinationMetres, int sourceCursor, Vector3 position, Vector3 liveEnd, Vector3 centre,
            float radius, Func<Vector3, Vector3, Vector3, bool> admits, out string detail)
        {
            double ex = liveEnd.x - position.x, ey = liveEnd.y - position.y, ez = liveEnd.z - position.z;
            var liveLength = Math.Sqrt(ex * ex + ez * ez);
            var r2 = (double)radius * radius;
            if (liveLength <= 0d)
            {
                detail = "zero-planar-length";
                return GeometryUtils.SqrMechanicsDistance(position, centre) > r2 ||
                    admits(position, position, position);
            }
            double cx = centre.x - position.x, cz = centre.z - position.z;
            var closestU = (cx * ex + cz * ez) / (liveLength * liveLength);
            double qx = ex * closestU - cx, qz = ez * closestU - cz;
            var perpendicular = Math.Sqrt(qx * qx + qz * qz);
            if (perpendicular * perpendicular > r2) { detail = "outside(perpendicular=" + perpendicular.ToString("R") + ")"; return true; }
            var halfU = Math.Sqrt(r2 - perpendicular * perpendicular) / liveLength;
            var u0 = Math.Max(0d, closestU - halfU); var u1 = Math.Min(1d, closestU + halfU);
            if (u1 < u0) { detail = "outside(perpendicular=" + perpendicular.ToString("R") + ")"; return true; }
            var chord = (u1 - u0) * liveLength;
            Func<double, Vector3> at = u => new Vector3((float)(position.x + ex * u), (float)(position.y + ey * u), (float)(position.z + ez * u));
            var head = "perpendicular=" + perpendicular.ToString("R") + ";liveChordMetres=" + chord.ToString("R");
            // (1) The live chord by its own distance, both ends included.
            var liveSamples = 0;
            var liveStep = InDiscSampleMetres / liveLength;
            for (var k = 0; ; k++)
            {
                var u = u0 + k * liveStep;
                if (u >= u1) u = u1;
                liveSamples++;
                if (!admits(at(u), position, liveEnd))
                {
                    var p = at(u);
                    detail = head + ";refusedOnLiveChordAt=" + u.ToString("R") + ";refusedPoint=(" + p.x.ToString("R") + "," + p.z.ToString("R") + ");liveSamples=" + liveSamples;
                    return false;
                }
                if (u >= u1) break;
            }
            // (2) The retained established samples of the planned chord, at the live points projecting onto them.
            var plannedSamples = 0;
            var plannedChord = "none";
            if (sourceCursor > 0 && sourceCursor < nativeRoute.Count)
            {
                var a = nativeRoute[sourceCursor - 1]; var b = nativeRoute[sourceCursor];
                double dx = b.x - a.x, dz = b.z - a.z;
                var length = Math.Sqrt(dx * dx + dz * dz);
                if (length > 0d)
                {
                    var tp = ((position.x - a.x) * dx + (position.z - a.z) * dz) / (length * length);
                    var te = ((liveEnd.x - a.x) * dx + (liveEnd.z - a.z) * dz) / (length * length);
                    var span = te - tp;
                    if (Math.Abs(span) * length > 1e-7d)
                    {
                        var travelled = 0d;
                        for (var i = 1; i < sourceCursor; i++) travelled += GeometryUtils.MechanicsDistance(nativeRoute[i - 1], nativeRoute[i]);
                        var limit = Math.Min(1d, (destinationMetres - travelled) / length);
                        double fx = centre.x - a.x, fz = centre.z - a.z;
                        var closest = (fx * dx + fz * dz) / (length * length);
                        double px = a.x + dx * closest - centre.x, pz = a.z + dz * closest - centre.z;
                        var plannedPerpendicularSqr = px * px + pz * pz;
                        if (plannedPerpendicularSqr <= r2)
                        {
                            var half = Math.Sqrt(r2 - plannedPerpendicularSqr) / length;
                            var t0 = Math.Max(0d, closest - half);
                            var t1 = Math.Min(limit, closest + half);
                            if (t1 >= t0)
                            {
                                plannedChord = t0.ToString("R") + ".." + t1.ToString("R");
                                var step = InDiscSampleMetres / length;
                                for (var t = t0; ; t += step)
                                {
                                    if (t >= t1) t = t1;
                                    var u = (t - tp) / span;
                                    if (u >= u0 && u <= u1)
                                    {
                                        plannedSamples++;
                                        if (!admits(at(u), position, liveEnd)) { detail = head + ";refusedAtPlannedParameter=" + t.ToString("R") + ";liveSamples=" + liveSamples; return false; }
                                    }
                                    if (t >= t1) break;
                                }
                            }
                        }
                    }
                }
            }
            detail = head + ";liveChord=" + u0.ToString("R") + ".." + u1.ToString("R") + ";liveSamples=" + liveSamples + ";plannedChord=" + plannedChord +
                ";atPlannedParameters=" + plannedSamples;
            return true;
        }

        // The native mover passes a path point once it is this close to it (the harness mover's rule as well).
        internal const float WaypointPassedMetres = 0.001f;

        internal static IEnumerable<Approach> CurrentReplacementGoals(UnitEntityData rider, UnitEntityData mount,
            UnitEntityData target, PlanIdentity plan)
        {
            var probe = new MountedPairSingleAttack(target, rider, mount, true, false);
            probe.Init(rider);
            if (!plan.Matches(PlanIdentity.Of(probe))) yield break;
            var targetPosition = target.Position;
            yield return new Approach { Plan = plan, FreshQueryOnly = true, QueryTarget = targetPosition };
            var admits = GroundedRouteAdmission(mount, probe);
            foreach (var goal in LateralCandidates(mount.Position, targetPosition, probe.PairApproachRadius, admits, null))
                yield return new Approach { Plan = plan, Lateral = true, QueryDestination = goal,
                    FreshQueryOnly = true, QueryTarget = targetPosition };
        }

        private static IEnumerable<Vector3> LateralCandidates(Vector3 mount, Vector3 target, float pairRadius,
            Func<Vector3, Vector3, Vector3, bool> admits, Vector3? reserved)
        {
            if (reserved.HasValue) yield return reserved.Value;
            var ring = pairRadius - LateralInsetMetres;
            if (!(ring > 0f)) yield break;
            var sampled = new List<KeyValuePair<float, Vector3>>();
            var unsampled = new List<KeyValuePair<float, Vector3>>();
            for (var k = 0; k < LateralDirections; k++)
            {
                var angle = k * 2d * Math.PI / LateralDirections;
                var point = new Vector3(target.x + ring * (float)Math.Cos(angle), target.y, target.z + ring * (float)Math.Sin(angle));
                if (reserved.HasValue && SameWaypoint(reserved.Value, point)) continue;
                (HasSight(point) ? sampled : unsampled).Add(new KeyValuePair<float, Vector3>(GeometryUtils.MechanicsDistance(mount, point), point));
            }
            sampled.Sort((a, b) => a.Key.CompareTo(b.Key));
            unsampled.Sort((a, b) => a.Key.CompareTo(b.Key));
            bool reservedSampled = reserved.HasValue && HasSight(reserved.Value);
            int sampledCredit = reservedSampled ? 1 : 0;
            int unsampledCredit = reserved.HasValue && !reservedSampled ? 1 : 0;
            int s = 0, u = 0;
            while (s < sampled.Count || u < unsampled.Count)
            {
                bool takeSampled;
                if (s >= sampled.Count) takeSampled = false;
                else if (u >= unsampled.Count) takeSampled = true;
                else if (s + sampledCredit >= LateralTierShare && u + unsampledCredit < LateralTierShare) takeSampled = false;
                else if (u + unsampledCredit >= LateralTierShare && s + sampledCredit < LateralTierShare) takeSampled = true;
                else takeSampled = sampled[s].Key <= unsampled[u].Key;
                yield return takeSampled ? sampled[s++].Value : unsampled[u++].Value;
            }

            bool HasSight(Vector3 point)
            {
                for (var h = 0; h < LateralDirections; h++)
                {
                    var heading = h * 2d * Math.PI / LateralDirections;
                    if (admits(point, point, new Vector3(point.x + (float)Math.Sin(heading), point.y, point.z + (float)Math.Cos(heading))))
                        return true;
                }
                return false;
            }
        }

        // The bounded walk over openings on one complete route (PR #70 R1-F3); fills the result on success.
        private static bool TryApproach(IList<Vector3> points, Vector3 listedStart, float budget,
            Func<int, Func<Vector3, Vector3, Vector3, bool>> admits, Func<Vector3, Vector3, bool> settles, Vector3? established,
            Result result, out string why, List<Result> smaller, int establishedSegment = 0)
        {
            var searchCeiling = MeasuredSearchCeiling(points, budget);
            why = "route-never-admits";
            Func<Vector3, Vector3, float> distance = (from, to) => GeometryUtils.MechanicsDistance(from, to);
            Func<Vector3, Vector3, IEnumerable<float>> extra = established.HasValue ? (from, to) =>
                establishedSegment == 0 || SameWaypoint(from, points[establishedSegment - 1]) && SameWaypoint(to, points[establishedSegment])
                    ? OnSegment(established.Value, from, to) : Array.Empty<float>() : (Func<Vector3, Vector3, IEnumerable<float>>)null;
            var start = 0f;
            for (var opening = 0; opening < MaxOpenings; opening++)
            {
                List<Vector3> walked;
                float openingStart;
                if (!MountedRouteWalker.WalkSegments(points, distance, Vector3.Lerp,
                    (point, from, to, index) => admits(index)(point, from, to), searchCeiling, extra, start, out walked, out openingStart, budget))
                {
                    if (opening > 0) why = "no-executable-arrival(openings=" + opening + "): " + why;
                    return false;
                }
                result.Openings = opening + 1;
                bool measured;
                var openingEnd = OpeningEnd(points, openingStart, admits, out measured);
                List<Vector3> route;
                float destination, radius;
                if (TryChooseArrival(points, openingStart, Math.Min(openingEnd, searchCeiling), budget, admits, settles, established, out route, out destination, out radius, establishedSegment: establishedSegment))
                {
                    SetApproachGeometry(result, points, listedStart, route, destination, radius);
                    result.Detail = "route(opening=" + openingStart.ToString("R") + ".." + openingEnd.ToString("R") + (measured ? "" : "(route end)") + ";openings=" + result.Openings +
                        ";destination=" + destination.ToString("R") + ";radius=" + radius.ToString("R") + ")" +
                        CarrierStartDetail(listedStart, result.CarrierStart);
                    foreach (var otherRadius in ArrivalRadii)
                    {
                        if (!(otherRadius < radius) || !TryChooseArrival(points, openingStart, Math.Min(openingEnd, searchCeiling),
                            budget, admits, settles, established, out var other, out var otherMetres, out _, otherRadius, establishedSegment)) continue;
                        var choice = new Result { Path = PathOutcome.Complete, Plan = result.Plan, Lateral = result.Lateral,
                            QueryDestination = result.QueryDestination, QueryOrigin = result.QueryOrigin, QueryTarget = result.QueryTarget };
                        SetApproachGeometry(choice, points, listedStart, other, otherMetres, otherRadius);
                        smaller.Add(choice);
                    }
                    return true;
                }
                why = "arrival-unverifiable(opening=" + openingStart.ToString("R") + ".." + openingEnd.ToString("R") + ")";
                start = openingEnd + BoundaryMarginMetres;
            }
            return false;
        }

        private static void SetApproachGeometry(Result result, IList<Vector3> points, Vector3 listedStart, List<Vector3> route, float destination, float radius)
        {
            result.RouteMetres = RouteLength(route);
            var liveStart = route[0];
            var waypoint = route[1];
            // A generated final plane must be perpendicular to its live
            // connection. A lateral offset in the queried predecessor can let
            // steering cross an oblique plane far short of the new endpoint.
            // Keep an unchanged native endpoint's own plane.
            var endpoint = route[route.Count - 1];
            var sourceEnds = new List<int>();
            PointAt(points, destination, out _, out _, out _, sourceEnds);
            result.SourceSegment = sourceEnds[sourceEnds.Count - 1];
            var sourceTerminal = result.SourceSegment == points.Count - 1 &&
                SameWaypoint(endpoint, points[points.Count - 1]);
            var shortenedFirstLeg = route.Count == 2 && !sourceTerminal;
            var normalise = route.Count == 2 &&
                (ReversesInitialPlane(liveStart, waypoint, listedStart, waypoint) ||
                    shortenedFirstLeg && ObliquePlane(liveStart, waypoint, listedStart));
            route[0] = normalise ? liveStart : listedStart;
            var sourcePredecessor = result.SourceSegment == 1 ? listedStart : points[result.SourceSegment - 1];
            var nativeOccurrence = sourceTerminal && !normalise;
            SourceWaypointProgress progression = null;
            if (nativeOccurrence && route.Count != points.Count)
            {
                var nativePath = new List<Vector3>(points);
                nativePath[0] = listedStart;
                progression = new SourceWaypointProgress(nativePath);
            }
            result.Terminal = new QualifiedTerminal(route, sourcePredecessor, nativeOccurrence, progression);
            result.Route = route;
            result.ArrivalRadius = radius;
            result.NativeRoute = new List<Vector3>(points);
            result.CarrierStart = route[0];
            result.DestinationMetres = destination;
        }

        internal static bool InitialCarrierPlaneAdmits(IList<Vector3> source, IList<Vector3> delivered, int cursor, Vector2 cache)
        {
            // Use the original connection for orientation. A displacement after
            // delivery may put the live mount past a legitimate completion plane.
            return delivered.Count != 2 || cursor != 1 || source != null && source.Count >= 2 &&
                !ReversesInitialPlane(source[0], delivered[1], delivered[0], new Vector3(cache.x, delivered[1].y, cache.y));
        }

        internal readonly struct QualifiedTerminal
        {
            private readonly IList<Vector3> qualifiedRoute;
            internal readonly Vector3 Endpoint;
            private readonly Vector3 sourcePredecessor;
            private readonly bool nativeOccurrence;
            private readonly SourceWaypointProgress progression;
            private int DeliveredIndex => qualifiedRoute.Count - 1;

            internal QualifiedTerminal(IList<Vector3> route, Vector3 sourcePredecessor, bool nativeOccurrence,
                SourceWaypointProgress progression)
            {
                // Carrier issuance copies this independent geometry into its
                // ForcedPath; the installed vectorPath can subsequently change.
                qualifiedRoute = route;
                Endpoint = route[route.Count - 1];
                this.sourcePredecessor = sourcePredecessor;
                this.nativeOccurrence = nativeOccurrence;
                this.progression = progression;
            }

            internal bool MatchesDelivery(IList<Vector3> delivered, int cursor, Vector2 cache, bool skipsWaypoints)
            {
                if (qualifiedRoute == null || delivered.Count != qualifiedRoute.Count || cursor < 1 || cursor >= delivered.Count) return false;
                var current = delivered[cursor];
                if (!(PlanarDistance(new Vector3(cache.x, current.y, cache.y), current) <= WaypointPassedMetres)) return false;
                if (!MatchesVertex(delivered, DeliveredIndex)) return false;
                var first = cursor - 1;
                var last = skipsWaypoints ? DeliveredIndex - 1 : cursor;
                for (var i = first; i <= last; i++)
                    if (!MatchesVertex(delivered, i)) return false;
                return true;
            }

            private bool MatchesVertex(IList<Vector3> delivered, int index) => index == 0
                ? SameWaypoint(delivered[0], qualifiedRoute[0])
                : PlanarDistance(delivered[index], qualifiedRoute[index]) <= WaypointPassedMetres &&
                    Math.Abs(delivered[index].y - qualifiedRoute[index].y) <= WaypointPassedMetres;

            internal bool PreservesNativePlane(IList<Vector3> delivered, int cursor, int index, Vector3 steeringPoint)
            {
                if (!nativeOccurrence || index != DeliveredIndex || index < 1 || index != delivered.Count - 1 ||
                    progression != null && !progression.IsTerminalAt(cursor)) return false;
                var previous = delivered[index - 1];
                return SameWaypoint(delivered[index], Endpoint) && steeringPoint.x == Endpoint.x && steeringPoint.z == Endpoint.z &&
                    previous.x == sourcePredecessor.x && previous.z == sourcePredecessor.z;
            }

            internal void RecordSourceWindow(Kingmaker.View.UnitMovementAgent agent, Vector3 origin, float duration, float speed,
                MountedSteeringFacts steering)
            {
                if (progression == null) return;
                try
                {
                    var rule = RuleOf(steering);
                    if (!steering.Readable || steering.ForceMode || !rule.DirectDirection &&
                        (!steering.InCombat || !(steering.CombatAngularSpeed >= 0f) || float.IsInfinity(steering.CombatAngularSpeed)) ||
                        !MountedAgentSteering.TryRead(agent, out var path, out var cursor, out var cache) ||
                        !MatchesDelivery(path, cursor, cache, rule.SkipsWaypoints))
                    {
                        progression.Invalidate();
                        return;
                    }
                    progression.Record(path, cursor, cache, origin, duration, speed, steering, rule);
                }
                catch (System.Exception)
                {
                    // Optional source proof must fail closed without unwinding
                    // the movement window already granted to the native mover.
                    progression.Invalidate();
                }
            }
        }

        // Only collapsed native terminals need this proof. Apply the existing
        // installed-tick calculation to the movement windows actually granted to
        // this held path. A rejected or future window cannot advance a source point.
        internal sealed class SourceWaypointProgress
        {
            private readonly IList<Vector3> source;
            private int sourceCursor = 1, deliveredCursor = 1;
            private Vector3 sourcePose, deliveredPose;
            private Vector2 sourceHeading, deliveredHeading;
            private bool active = true, started;

            internal SourceWaypointProgress(IList<Vector3> source) { this.source = source; }

            internal void Invalidate() { active = false; }

            internal bool IsTerminalAt(int cursor) => active && started && cursor == deliveredCursor && sourceCursor == source.Count - 1;

            internal void Record(IList<Vector3> delivered, int cursor, Vector2 cache, Vector3 origin, float duration, float speed,
                MountedSteeringFacts steering, NativeTickRule rule)
            {
                if (!active) return;
                if (cursor != deliveredCursor)
                {
                    Invalidate();
                    return;
                }
                var heading = new Vector2(steering.HeadingX, steering.HeadingZ);
                // A shared absolute placement and a shared translation
                // agree only at a common preceding pose. Resolve no
                // unobserved source placement once the trajectories differ.
                if (!started || origin.x != deliveredPose.x || origin.z != deliveredPose.z)
                {
                    if (started && (sourcePose.x != deliveredPose.x || sourcePose.z != deliveredPose.z))
                    {
                        Invalidate();
                        return;
                    }
                    sourcePose = origin;
                }
                if (!started || heading.x != deliveredHeading.x || heading.y != deliveredHeading.y)
                {
                    if (started && (sourceHeading.x != deliveredHeading.x || sourceHeading.y != deliveredHeading.y))
                    {
                        Invalidate();
                        return;
                    }
                    sourceHeading = heading;
                }
                // Terminal selection and terminal completion are separate. A
                // source that finishes in this granted window expires before
                // another window can use its active terminal plane.
                var reference = SimulateTick(source, sourceCursor, sourcePose, sourceHeading, speed, steering.AgentSpeed,
                    steering.CombatAngularSpeed, duration, rule);
                if (!reference.Moving || reference.Snapped)
                {
                    Invalidate();
                    return;
                }
                sourceCursor = reference.Selected + (reference.Passed && !reference.OnLast ? 1 : 0);
                sourcePose = reference.Stop;
                sourceHeading = reference.Direction;

                var actual = SimulateTick(delivered, cursor, origin, heading, speed, steering.AgentSpeed,
                    steering.CombatAngularSpeed, duration, rule, cache);
                if (!actual.Moving)
                {
                    Invalidate();
                    return;
                }
                deliveredCursor = actual.Selected + (actual.Passed && !actual.OnLast ? 1 : 0);
                deliveredPose = actual.Stop;
                deliveredHeading = actual.Direction;
                started = true;
            }
        }

        internal static bool QualifiedTerminalAdmits(QualifiedTerminal? qualified, IList<Vector3> path, int cursor, Vector3 origin, NativeTick tick)
        {
            if (!qualified.HasValue || !tick.Snapped) return true;
            var terminal = qualified.Value;
            if (terminal.PreservesNativePlane(path, cursor, tick.Selected, tick.SteeringPoint)) return true;
            var raw = origin + new Vector3(tick.Shift.x, 0f, tick.Shift.y);
            return PlanarDistance(tick.SteeringPoint, raw) < NativeLastSegmentArrivalMetres ||
                PassedPlane(origin, terminal.Endpoint, raw);
        }

        private static bool PassedPlane(Vector3 from, Vector3 end, Vector3 raw)
        {
            var chord = end - from;
            var remaining = end - raw;
            return chord.x * remaining.x + chord.z * remaining.z < 0f;
        }

        // An ordinary first debit may take a shorter, unsnapped part of the
        // actual permitted tick. Reuse the installed movement calculation and
        // the exact-stop spacing. The returned duration passes both balances.
        internal static float SafeOrdinaryDuration(QualifiedTerminal qualified, IList<Vector3> path, int cursor, Vector2 cache,
            Vector3 origin, float duration, float speed, MountedSteeringFacts steering, float physicalStepLeft)
        {
            var rule = RuleOf(steering);
            var heading = new Vector2(steering.HeadingX, steering.HeadingZ);
            if (Safe(duration)) return duration;
            var spacing = Math.Max(InDiscSampleMetres / speed, duration / InteriorStopCandidatesPerTick);
            for (var k = 1; k <= InteriorStopCandidatesPerTick; k++)
            {
                var candidate = duration - k * spacing;
                if (!(candidate > 0f)) break;
                if (Safe(candidate)) return candidate;
            }
            return 0f;

            bool Safe(float candidate)
            {
                var tick = SimulateTick(path, cursor, origin, heading, speed, steering.AgentSpeed, steering.CombatAngularSpeed, candidate, rule, cache);
                return QualifiedTerminalAdmits(qualified, path, cursor, origin, tick) &&
                    (float.IsPositiveInfinity(physicalStepLeft)
                        ? TurnEstablished(tick, heading, steering.CombatAngularSpeed) && GeometryUtils.MechanicsDistance(origin, tick.Stop) > 0f
                        : Executable(tick, path, origin, physicalStepLeft, heading, steering.CombatAngularSpeed));
            }
        }

        internal static bool DeliveredTerminalAdmits(QualifiedTerminal qualified, Kingmaker.View.UnitMovementAgent agent,
            Vector3 origin, float duration, float speed, MountedSteeringFacts steering)
        {
            if (!MountedAgentSteering.TryRead(agent, out var path, out var cursor, out var cache)) return false;
            var rule = RuleOf(steering);
            if (!qualified.MatchesDelivery(path, cursor, cache, rule.SkipsWaypoints)) return false;
            if (cursor < path.Count - 1 && !rule.SkipsWaypoints ||
                qualified.PreservesNativePlane(path, cursor, cursor, new Vector3(cache.x, path[cursor].y, cache.y))) return true;
            if (!steering.Readable || steering.ForceMode || !rule.DirectDirection &&
                (!steering.InCombat || !(steering.CombatAngularSpeed >= 0f) || float.IsInfinity(steering.CombatAngularSpeed))) return false;
            var heading = new Vector2(steering.HeadingX, steering.HeadingZ);
            var tick = SimulateTick(path, cursor, origin, heading, speed, steering.AgentSpeed, steering.CombatAngularSpeed, duration, rule, cache);
            return !tick.Snapped || TurnEstablished(tick, heading, steering.CombatAngularSpeed) &&
                QualifiedTerminalAdmits(qualified, path, cursor, origin, tick);
        }

        private static bool ObliquePlane(Vector3 origin, Vector3 endpoint, Vector3 predecessor)
        {
            double dx = (double)endpoint.x - origin.x, dz = (double)endpoint.z - origin.z;
            double px = (double)predecessor.x - origin.x, pz = (double)predecessor.z - origin.z;
            return dx * pz != dz * px;
        }

        private static bool ReversesInitialPlane(Vector3 liveStart, Vector3 planned, Vector3 predecessor, Vector3 cached)
        {
            var liveX = planned.x - liveStart.x;
            var liveZ = planned.z - liveStart.z;
            var planeX = cached.x - predecessor.x;
            var planeZ = cached.z - predecessor.z;
            return liveX * planeX + liveZ * planeZ < 0f;
        }

        private static string CarrierStartDetail(Vector3 queriedStart, Vector3 carrierStart) => SameWaypoint(queriedStart, carrierStart) ? "" :
            ";queriedStart=" + queriedStart + ";carrierStart=" + carrierStart;

        // An ordinary proof takes precedence over a carrier that can only be
        // accepted after an actual strike stop. Within the complete affordable
        // prefix, an interior centre may become a lawful snap only as its endpoint.
        private static IEnumerable<Result> ExactStopCandidates(IList<Vector3> points, Vector3 listedStart, Vector3 origin, float flyHeight,
            float budget, Vector3? established, MountedPairSingleAttack probe, Result search, bool restricted, Vector2 incoming,
            Vector3 target, int establishedSegment = 0, IList<Result> ordinaryChoices = null)
        {
            if (points.Count < 2 || !(budget > 0f)) yield break;
            var s = MeasuredSearchCeiling(points, budget);
            var end = PointAt(points, s, out _, out _, out var route);
            if (route == null || route.Count < 2) yield break;
            var cost = RouteLength(route);
            if (!(cost > 0f) || cost > budget) yield break;
            var establishedMetres = established.HasValue ? ArcLengthOf(points, established.Value, establishedSegment) : float.NaN;
            var distinctAtEstablished = establishedMetres > 0f && establishedMetres <= s &&
                DistinctPlacement(origin, PointAt(points, establishedMetres, out _, out _, out _), flyHeight);
            var hasTerrainWitness = distinctAtEstablished || DistinctPlacement(origin, end, flyHeight) ||
                MountedRouteWalker.Walk(new[] { route[0], route[1] }, GeometryUtils.MechanicsDistance, Vector3.Lerp,
                    (point, from, to) => (from.x != to.x || from.z != to.z) && DistinctPlacement(origin, point, flyHeight),
                    cost, out _, out _);
            // Terrain evidence only supports the fallback prefix and its local
            // openings. A witnessed turning eye can establish its own candidate.
            var radius = ArrivalRadii[ArrivalRadii.Length - 1];
            var source = 1;
            while (source < points.Count - 1 && GeometryUtils.MechanicsDistance(points[source - 1], points[source]) <= 0f) source++;
            var firstLeg = GeometryUtils.MechanicsDistance(points[source - 1], points[source]);
            var snapRoutes = new SortedDictionary<float, List<Vector3>>();
            var turningRoutes = new SortedDictionary<float, List<Vector3>>();
            var unresolved = new SortedDictionary<float, List<Vector3>>();
            var mayReachFromOrigin = (double)PlanarDistance(origin, target) <=
                (double)budget + probe.PairApproachRadius + MountedCombatSpatialPolicy.RangeTolerance;
            foreach (var candidate in Centres(0f, Math.Min(s, firstLeg), radius, budget, establishedMetres))
            {
                if (!(candidate > 0f) || snapRoutes.ContainsKey(candidate) ||
                    turningRoutes.ContainsKey(candidate) || unresolved.ContainsKey(candidate)) continue;
                var centre = PointAt(points, candidate, out _, out _, out var shortened);
                if (shortened == null || shortened.Count != 2) continue;
                var heading = centre - shortened[0];
                var measured = RouteLength(shortened);
                if (!(measured > radius) || measured > budget) continue;
                var shift = new Vector3(centre.x - origin.x, 0f, centre.z - origin.z);
                var unsnapped = Kingmaker.View.UnitMovementAgentBase.Move(origin, shift, flyHeight);
                var forward = SettlementAdmission(probe, centre, heading, flyHeight);
                if (hasTerrainWitness && DistinctPlacement(origin, centre, flyHeight) &&
                    forward == MountedPairNativeAdmissionState.Admitted &&
                    probe.EvaluateNativeAdmissionAtMountPosition(unsnapped, heading) != MountedPairNativeAdmissionState.Admitted)
                    snapRoutes.Add(candidate, shortened);
                else if (forward != MountedPairNativeAdmissionState.Admitted && TurningSettlementAdmits(centre, heading))
                    turningRoutes.Add(candidate, shortened);
                else if (forward != MountedPairNativeAdmissionState.Unavailable && mayReachFromOrigin)
                    unresolved.Add(candidate, shortened);
            }
            // Different lengths affect the installed last-segment turn.
            // Each centre passing the existing bounded samples is a distinct
            // choice; another opening must not erase a nearer witness.
            var liveRoutes = new SortedDictionary<float, List<Vector3>>();
            {
                // A live placement witness can qualify a bounded endpoint
                // inside a lower-floor window. Only the actual steered tick
                // can establish radial capture or the raw lower-floor stop.
                var here = GroundedRouteAdmission(flyHeight, probe, origin);
                var first = new[] { route[0], route[1] };
                if (hasTerrainWitness && MountedRouteWalker.Walk(first, GeometryUtils.MechanicsDistance, Vector3.Lerp,
                    (point, from, to) => here(point, from, to), cost, out _, out var firstVisible))
                {
                    foreach (var candidate in Centres(firstVisible, Math.Min(s, firstLeg), radius, budget, establishedMetres))
                    {
                        if (!(candidate > firstVisible) || liveRoutes.ContainsKey(candidate)) continue;
                        var centre = PointAt(points, candidate, out _, out _, out var shortened);
                        if (shortened == null || shortened.Count != 2) continue;
                        var measured = RouteLength(shortened);
                        var start = shortened[0];
                        if (!(measured > radius) || measured > budget || !DistinctPlacement(origin, centre, flyHeight) ||
                            !DiscAdmits(centre, radius, start, centre, here) ||
                            !LiveLegAdmits(points, candidate, source, start, centre, centre, radius, here, out _)) continue;
                        liveRoutes.Add(candidate, shortened);
                    }
                }
            }
            if (restricted)
                foreach (var snap in snapRoutes) yield return Make(snap.Value, snap.Key, true, false);
            foreach (var live in System.Linq.Enumerable.Reverse(liveRoutes))
                yield return Make(live.Value, live.Key, false, true);
            if (!restricted)
                foreach (var snap in snapRoutes) yield return Make(snap.Value, snap.Key, true, false);
            // The affordable prefix can acquire an ordinary arrival proof
            // while another carrier is being delivered.
            var retainTerrainPrefix = hasTerrainWitness && (!restricted || snapRoutes.Count == 0 && liveRoutes.Count == 0);
            if (retainTerrainPrefix && !EndpointWouldArrive(route, radius, origin)) yield return Make(route, s, false, false);
            foreach (var turning in turningRoutes) yield return Make(turning.Value, turning.Key, true, false);
            // Ending at an interior point changes native completion even
            // when that point can issue. Keep the affordable complete prefix
            // so the deciding tick can pass the interior waypoint.
            if (route.Count > 2 && mayReachFromOrigin)
            {
                if (EndpointWouldArrive(route, radius, origin))
                {
                    // The full route can return to the starting disc. Search
                    // its own native vertices for the last useful prefix,
                    // without adding a centre grid or changing proximity.
                    var prefixArc = 0f;
                    var outside = 0;
                    var arc = 0f;
                    for (var i = 1; i < points.Count; i++)
                    {
                        arc += GeometryUtils.MechanicsDistance(points[i - 1], points[i]);
                        if (!(arc < s)) break;
                        if (GeometryUtils.SqrMechanicsDistance(points[i], origin) > radius * radius)
                        {
                            outside = i;
                            prefixArc = arc;
                        }
                    }
                    if (prefixArc > 0f)
                    {
                        PointAt(points, prefixArc, out _, out _, out var prefix);
                        if (prefix != null && prefix.Count == 2 && outside + 1 < points.Count)
                        {
                            // Leave the first waypoint interior by extending
                            // onto its outgoing leg. Half the starting-disc
                            // clearance is safely outside for any heading.
                            var clearance = GeometryUtils.MechanicsDistance(points[outside], origin) - radius;
                            var available = Math.Min(s - prefixArc, GeometryUtils.MechanicsDistance(points[outside], points[outside + 1]));
                            prefixArc += 0.5f * Math.Min(clearance, available);
                            PointAt(points, prefixArc, out _, out _, out prefix);
                        }
                        if (prefix != null && prefix.Count > 2 && RouteLength(prefix) <= budget &&
                            !EndpointWouldArrive(prefix, radius, origin) && !HasFullChoice(prefix, prefixArc))
                            yield return Make(prefix, prefixArc, false, false);
                    }
                }
                else if (!retainTerrainPrefix && !HasFullChoice(route, s))
                    yield return Make(route, s, false, false);
            }
            // At the observed origin the granted travel plus pair reach
            // bounds the possible attack region by the triangle inequality.
            // Forward sight, range and support at a particular centre cannot
            // decide a different steered stop. The delivered tick checks all
            // three with the native attack admission rule.
            foreach (var turning in System.Linq.Enumerable.Reverse(unresolved))
                yield return Make(turning.Value, turning.Key, false, false);

            bool HasFullChoice(List<Vector3> geometry, float arc)
            {
                if (CoversFullPrefix(search)) return true;
                if (ordinaryChoices != null)
                    foreach (var choice in ordinaryChoices)
                        if (CoversFullPrefix(choice)) return true;
                return false;

                bool CoversFullPrefix(Result choice) => choice.Route != null &&
                    !EndpointWouldArrive(choice.Route, choice.ArrivalRadius, origin) &&
                    (choice.DestinationMetres == arc || SameRepresentedRoute(choice.Route, geometry));
            }

            // A steering heading is discovery evidence. The actual duration
            // and heading are read again on the delivered deciding tick.
            bool TurningSettlementAdmits(Vector3 centre, Vector3 heading)
            {
                var planar = new Vector2(heading.x, heading.z);
                var length = Length(planar);
                if (!(length > 0f) || !(Length(incoming) > 1e-6f)) return false;
                var forward = new Vector2(planar.x / length, planar.y / length);
                var turning = NativeSteeringTarget(incoming, forward);
                if (Math.Abs(turning.x * forward.y - turning.y * forward.x) <= 1e-6f) return false;
                return SettlementAdmits(probe, centre, new Vector3(turning.x, 0f, turning.y), flyHeight) ||
                    SettlementAdmits(probe, centre, new Vector3(incoming.x, 0f, incoming.y), flyHeight);
            }

            Result Make(List<Vector3> candidate, float metres, bool snap, bool live)
            {
                var result = new Result { Path = PathOutcome.Complete, Plan = search.Plan, PairRadius = search.PairRadius,
                    Lateral = search.Lateral, QueryDestination = search.QueryDestination, QueryOrigin = search.QueryOrigin,
                    QueryTarget = search.QueryTarget, DiagnosticReachMetres = search.DiagnosticReachMetres, Openings = search.Openings, ExactStopOnly = true };
                SetApproachGeometry(result, points, listedStart, candidate, metres, radius);
                result.Detail = "provisional-terrain-stop(destination=" + metres.ToString("R") + ";snapCentre=" + snap + ";liveCentre=" + live + ")" +
                    CarrierStartDetail(listedStart, result.CarrierStart);
                return result;
            }
        }

        private static bool DistinctPlacement(Vector3 origin, Vector3 sample, float flyHeight)
        {
            var shift = new Vector3(sample.x - origin.x, 0f, sample.z - origin.z);
            return Kingmaker.View.UnitMovementAgentBase.Move(origin, shift, flyHeight).y !=
                Kingmaker.View.UnitMovementAgentBase.Move(sample, Vector3.zero, flyHeight).y;
        }

        // The unbounded walk's first admissible arc length, for the log only.
        private static float DiagnosticReach(IList<Vector3> points, Func<int, Func<Vector3, Vector3, Vector3, bool>> admits)
        {
            List<Vector3> ignored;
            float reach;
            return MountedRouteWalker.WalkSegments(points, GeometryUtils.MechanicsDistance, Vector3.Lerp,
                (point, from, to, index) => admits(index)(point, from, to), float.PositiveInfinity, null, 0f, out ignored, out reach)
                ? reach : float.NaN;
        }

        private static Func<int, Func<Vector3, Vector3, Vector3, bool>> RouteAdmission(IList<Vector3> points,
            Func<Vector3, Vector3, Vector3, bool> grounded, Func<Vector3, Vector3, Vector3, bool> live)
        {
            var first = 1;
            while (first < points.Count && GeometryUtils.MechanicsDistance(points[first - 1], points[first]) <= 0f) first++;
            return index => index == first ? live : grounded;
        }

        // The last admissible arc length of the opening that begins at openingStart (1 cm march, then bisection). PR #70 R2-F2: measured
        // is false when the route ENDS while the strike is still admitted: the route end is then not the far edge of the legal area, and
        // the arrival disc around a destination near it is judged by its own samples (which reach beyond the route end).
        private static float OpeningEnd(IList<Vector3> points, float openingStart, Func<int, Func<Vector3, Vector3, Vector3, bool>> admits, out bool measured)
        {
            measured = true;
            var length = RouteLength(points);
            var last = openingStart;
            for (var s = openingStart + MountedRouteWalker.SampleStepMetres; ; s += MountedRouteWalker.SampleStepMetres)
            {
                if (s >= length) s = length;
                if (!AdmitsAt(points, s, admits))
                {
                    float low = last, high = s;
                    for (var iteration = 0; iteration < MountedRouteWalker.RefineIterations; iteration++)
                    {
                        var middle = (low + high) * 0.5f;
                        if (AdmitsAt(points, middle, admits)) low = middle; else high = middle;
                    }
                    return low;
                }
                last = s;
                if (s >= length) { measured = false; return length; }
            }
        }

        private static bool AdmitsAt(IList<Vector3> points, float s, Func<int, Func<Vector3, Vector3, Vector3, bool>> admits)
        {
            var sourceEnds = new List<int>();
            var point = PointAt(points, s, out var from, out var to, out _, sourceEnds);
            return admits(sourceEnds[sourceEnds.Count - 1])(point, from, to);
        }

        internal static float RouteLength(IList<Vector3> points)
        {
            var length = 0f;
            for (var index = 1; index < points.Count; index++) length += GeometryUtils.MechanicsDistance(points[index - 1], points[index]);
            return length;
        }

        // Full prefix lengths are the same in the source arc and measured route.
        // On the first unaffordable segment, each rounded planar coordinate moves
        // monotonically away from the segment start. Find the last representable
        // source parameter whose own measured endpoint fits the strict grant.
        private static float MeasuredSearchCeiling(IList<Vector3> points, float budget)
        {
            var travelled = 0f;
            for (var index = 1; index < points.Count; index++)
            {
                var from = points[index - 1]; var to = points[index];
                var distance = GeometryUtils.MechanicsDistance(from, to);
                if (!(distance > 0f)) continue;
                var segmentEnd = travelled + distance;
                if (segmentEnd > budget)
                {
                    if (float.IsInfinity(segmentEnd)) return travelled;
                    var low = BitConverter.ToInt32(BitConverter.GetBytes(travelled), 0);
                    var high = BitConverter.ToInt32(BitConverter.GetBytes(segmentEnd), 0);
                    while (low < high)
                    {
                        var middle = low + (high - low + 1) / 2;
                        var arc = BitConverter.ToSingle(BitConverter.GetBytes(middle), 0);
                        var end = Vector3.Lerp(from, to, (arc - travelled) / distance);
                        if (travelled + GeometryUtils.MechanicsDistance(from, end) <= budget) low = middle;
                        else high = middle - 1;
                    }
                    return BitConverter.ToSingle(BitConverter.GetBytes(low), 0);
                }
                travelled = segmentEnd;
            }
            return travelled;
        }

        // The parameter t of a point lying on the segment (within EstablishedToleranceMetres of it), horizontally.
        private static IEnumerable<float> OnSegment(Vector3 point, Vector3 from, Vector3 to)
        {
            var dx = to.x - from.x; var dz = to.z - from.z;
            var lengthSqr = dx * dx + dz * dz;
            if (lengthSqr <= 0f) yield break;
            var t = ((point.x - from.x) * dx + (point.z - from.z) * dz) / lengthSqr;
            if (t <= 0f || t > 1f) yield break;
            var px = from.x + dx * t - point.x; var pz = from.z + dz * t - point.z;
            if (px * px + pz * pz <= EstablishedToleranceMetres * EstablishedToleranceMetres) yield return t;
        }

        // Review R6-F1, PR #70 R1-F2/R1-F3: the destination (inside the opening [openingStart, openingEnd], within the grant) and the
        // largest proven arrival radius.
        private static bool TryChooseArrival(IList<Vector3> points, float openingStart, float high, float budget,
            Func<int, Func<Vector3, Vector3, Vector3, bool>> admits, Func<Vector3, Vector3, bool> settles,
            Vector3? established, out List<Vector3> route, out float destinationMetres, out float radius, float onlyRadius = 0f, int establishedSegment = 0)
        {
            route = null; destinationMetres = float.NaN; radius = float.NaN;
            var establishedMetres = established.HasValue ? ArcLengthOf(points, established.Value, establishedSegment) : float.NaN;
            // PR #70 R1-F3: every candidate centre inside the opening and within the grant is judged by the disc and route checks
            // themselves; no inward margin pre-excludes a centre (for example a grid point that holds the smallest supported disc).
            if (high < openingStart) return false;
            foreach (var candidate in ArrivalRadii)
            {
                if (onlyRadius > 0f && candidate != onlyRadius) continue;
                foreach (var s in Centres(openingStart, high, candidate, budget, establishedMetres))
                {
                    if (!(s > 0f)) continue;
                    var sourceEnds = new List<int>();
                    var destination = PointAt(points, s, out _, out _, out var truncated, sourceEnds);
                    if (truncated == null) continue;
                    var cost = RouteLength(truncated);
                    if (!(cost > 0f) || cost > budget) continue;
                    var from = truncated[truncated.Count - 2];
                    var finalSegment = sourceEnds[sourceEnds.Count - 1];
                    if (settles?.Invoke(destination, destination - from) == false ||
                        !DiscAdmits(destination, candidate, from, destination, admits(finalSegment)) ||
                        !RouteInsideDiscAdmits(points, s, destination, candidate, admits(0),
                            finalSourceSegment: finalSegment, finalFrom: from, finalTo: destination, segmentAdmission: admits)) continue;
                    route = truncated; destinationMetres = s; radius = candidate;
                    return true;
                }
            }
            return false;
        }

        // Arrival centres tried for one radius, within [start, high]: the opening's start plus the radius, the established position, the
        // grant point, the 1 cm grid points of the walk, the middle, positions at half-radius spacing (bounded), and the latest.
        private static IEnumerable<float> Centres(float start, float high, float radius, float budget, float established)
        {
            if (start + radius <= high) yield return start + radius;
            if (!float.IsNaN(established) && established >= start && established <= high) yield return established;
            if (budget >= start && budget <= high) yield return budget;
            var count = 0;
            for (var k = (int)Math.Ceiling(start / MountedRouteWalker.SampleStepMetres); k * MountedRouteWalker.SampleStepMetres <= high && count < MaxCentreSamples; k++, count++)
                yield return k * MountedRouteWalker.SampleStepMetres;
            yield return (start + high) * 0.5f;
            var step = Math.Max(radius * 0.5f, InDiscSampleMetres);
            count = 0;
            for (var s = start + step; s < high && count < MaxCentreSamples; s += step, count++) yield return s;
            yield return high;
        }

        private static float ArcLengthOf(IList<Vector3> points, Vector3 point, int sourceSegment)
        {
            var travelled = 0f;
            for (var index = 1; index < points.Count; index++)
            {
                var segment = GeometryUtils.MechanicsDistance(points[index - 1], points[index]);
                if (sourceSegment == 0 || sourceSegment == index)
                    foreach (var t in OnSegment(point, points[index - 1], points[index])) return travelled + segment * t;
                travelled += segment;
            }
            return float.NaN;
        }

        // Native arrival disc samples: the centre and 16 directions on rings at the radius and half of it, at the segment's heading.
        internal static bool DiscAdmits(Vector3 centre, float radius, Vector3 from, Vector3 to, Func<Vector3, Vector3, Vector3, bool> admits)
        {
            if (!admits(centre, from, to)) return false;
            foreach (var ring in new[] { radius, radius * 0.5f })
                for (var k = 0; k < 16; k++)
                {
                    var angle = k * Math.PI / 8d;
                    var point = new Vector3(centre.x + ring * (float)Math.Cos(angle), centre.y, centre.z + ring * (float)Math.Sin(angle));
                    if (!admits(point, from, to)) return false;
                }
            return true;
        }

        // PR #70 R1-F2: every position of the route before the destination that lies inside the arrival radius (where native
        // proximity could complete the carrier) admits the strike. The mount's ACTUAL starting pose (current orientation, no travel) is
        // checked when the start already lies inside the disc, since native completes the carrier there at once. Each segment's part
        // inside the disc is computed stably in double precision (closest point, then the half chord from the perpendicular distance)
        // and sampled every InDiscSampleMetres plus both ends, each with its own segment heading.
        // Use source segment limits for established samples. Truncation keeps the source segment
        // index even if zero-length vertices were removed. Sample the final delivered chord
        // itself and the established source parameters projected onto that chord.
        internal static bool RouteInsideDiscAdmits(IList<Vector3> points, float destinationMetres, Vector3 centre, float radius,
            Func<Vector3, Vector3, Vector3, bool> admits, double fromMetres = 0d, int firstSegment = 1,
            int finalSourceSegment = -1, Vector3 finalFrom = default(Vector3), Vector3 finalTo = default(Vector3),
            Func<int, Func<Vector3, Vector3, Vector3, bool>> segmentAdmission = null)
        {
            if (points.Count == 0) return true;
            if (firstSegment == 1 && fromMetres <= 0d && GeometryUtils.SqrMechanicsDistance(points[0], centre) <= radius * radius &&
                !admits(points[0], points[0], points[0])) return false;
            var travelled = 0d;
            for (var index = 1; index < points.Count && travelled < destinationMetres && index != finalSourceSegment; index++)
            {
                var from = points[index - 1]; var to = points[index];
                double dx = to.x - from.x, dz = to.z - from.z;
                var length = Math.Sqrt(dx * dx + dz * dz);
                if (length <= 0d) continue;
                var admitsSegment = segmentAdmission?.Invoke(index) ?? admits;
                var limit = Math.Min(1d, (destinationMetres - travelled) / length);
                double fx = centre.x - from.x, fz = centre.z - from.z;
                var closest = (fx * dx + fz * dz) / (length * length);
                double px = from.x + dx * closest - centre.x, pz = from.z + dz * closest - centre.z;
                var perpendicularSqr = px * px + pz * pz;
                var r2 = (double)radius * radius;
                if (index >= firstSegment && perpendicularSqr <= r2)
                {
                    var half = Math.Sqrt(r2 - perpendicularSqr) / length;
                    var t0 = Math.Max(0d, closest - half);
                    if (fromMetres > travelled) t0 = Math.Max(t0, (fromMetres - travelled) / length);
                    var t1 = Math.Min(limit, closest + half);
                    if (t1 >= t0)
                    {
                        var step = InDiscSampleMetres / length;
                        for (var t = t0; t < t1; t += step)
                            if (!admitsSegment(Vector3.Lerp(from, to, (float)t), from, to)) return false;
                        if (!admitsSegment(Vector3.Lerp(from, to, (float)t1), from, to)) return false;
                    }
                }
                travelled += length;
            }
            return finalSourceSegment < firstSegment ||
                LiveLegAdmits(points, destinationMetres, finalSourceSegment, finalFrom, finalTo, centre, radius,
                    segmentAdmission?.Invoke(finalSourceSegment) ?? admits, out _);
        }

        // The point at arc length s along the route (horizontal mechanics distance), its segment and the route truncated there.
        internal static Vector3 PointAt(IList<Vector3> points, float s, out Vector3 from, out Vector3 to, out List<Vector3> truncated,
            List<int> sourceEnds = null)
        {
            truncated = null; from = to = points[0];
            var walked = new List<Vector3> { points[0] };
            sourceEnds?.Add(0);
            var travelled = 0f;
            for (var index = 1; index < points.Count; index++)
            {
                from = points[index - 1]; to = points[index];
                var segment = GeometryUtils.MechanicsDistance(from, to);
                if (segment <= 0f) continue;
                sourceEnds?.Add(index);
                if (travelled + segment >= s)
                {
                    var point = s == travelled + segment ? to : Vector3.Lerp(from, to, Math.Max(0f, (s - travelled) / segment));
                    walked.Add(point);
                    truncated = walked;
                    return point;
                }
                walked.Add(to);
                travelled += segment;
            }
            return points[points.Count - 1];
        }
    }
}
