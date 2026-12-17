using System;
using System.Linq;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // Drive the actual turn-based movement state and real-time window with native-shaped ticks.
    internal static class MountedRangedMovementTests
    {
        private const float HorseSpeedMps = 50f * 0.3048f / 3f;
        private const float StepRange = 1.524f;
        private const float TbTick = 3f / 12f;

        public static void Register(TestRunner runner)
        {
            runner.Run("mounted ranged movement: stationary and one move contribute nothing; a double move gives -4, or -2 with the feat", Contributions);
            runner.Run("mounted ranged movement: the baseline needs neither feat and leaves other modifiers to the native sum", BaselineAndIsolation);
            runner.Run("mounted ranged movement: native endpoint borrowed time at the first-move boundary is still one move", BorrowedTimeBoundary);
            runner.Run("mounted ranged movement: short legs accumulate; speed changes never manufacture a second move", LegsAndSpeed);
            runner.Run("mounted ranged movement: stand-up, a spent Standard, steps, charges and cancellations are not double moves", NonQualifyingTravel);
            runner.Run("mounted ranged movement: auto-stop and a second click are classified by actual travel", AutoStopAndSecondClick);
            runner.Run("mounted ranged movement: each roll reads travel already made; earlier shots are not revised", PerRollTiming);
            runner.Run("mounted ranged movement: rider ownership, active pair and attack kind gate the contribution", Gates);
            runner.Run("real-time archery: the same movement threshold and both penalties apply at each roll", RealTimeContributions);
            runner.Run("real-time archery: short legs add up and expire gradually after stopping", RealTimeLegs);
            runner.Run("real-time archery: stationary ticks, pauses, duplicate and stale observations do not add time", RealTimeTicks);
            runner.Run("real-time archery: long rides count at different frame rates and the window never exceeds one round", RealTimeContinuous);
            runner.Run("real-time archery: other pairs, remounts and new encounters have independent travel", RealTimeLifetime);
            runner.Run("real-time archery: saving and reloading split movement preserves the exact expiry tick", RealTimeReload);
            runner.Run("real-time archery: delayed attachment ages split movement like a live pair across another save", RealTimeDelayedAttachment);
            runner.Run("real-time archery: reloading preserves partial moves and clips long rides to the last round", RealTimeReloadBounds);
            runner.Run("real-time archery: malformed or overlapping saved intervals are refused", RealTimeInvalidIntervals);
            runner.Run("mounted ranged movement: only a wielded ranged weapon qualifies; firearms' touch AC is not an exclusion", WeaponAttacks);
            runner.Run("mounted ranged movement: Dead Shot probes and its prefix confirmation are committed weapon rolls", DeadShotShapes);
            runner.Run("mounted ranged movement: the allocation must be current for the pair's activation", AllocationCurrency);
            runner.Run("mounted ranged movement: a mid-encounter mount (PreparePartnerThisRound) charges the mounted travel, not earlier riderless travel", MidEncounterAdoption);
            runner.Run("mounted ranged movement: retained travel survives a saved-activation rebound; a temporary applicability gate reads without consuming it; a fresh grant resets it", Lifetime);
            runner.Run("sprint 5 R01 (production authority, adoption policy, activation): under the qualified paired authority a mounted pair's mount never travels with its rider on its own initiative slot", SeparateSlotCarriedTravelNotReachable);
            runner.Run("sprint 5 R01 (production policy): a mount's own-slot record is riderless or before mounting and stays excluded; one authority per record; pair, generation and round identity hold; reading never consumes", OwnSlotRecordsStayExcluded);
            runner.Run("mounted archery publication: both KMC combat feats share one exact lease per selection array", CoordinatedLease);
            runner.Run("mounted archery publication: independent leases of one array would conflict", IndependentLeasesConflict);
            runner.Run("mounted archery publication: a drifted extra list stops offering it while the rule stays on", ExtraListDrift);
            runner.Run("mounted archery publication: a drifted required list withdraws the feat everywhere and turns the rule off", RequiredListDrift);
            runner.Run("mounted archery publication: disable, re-enable and a missing feat keep the lists and the rule coherent", PublicationLifecycle);
            runner.Run("mounted archery publication: a foreign append or reorder that keeps the feat keeps the rule on", ForeignChangeKeepsFeat);
            runner.Run("mounted archery publication: withdrawal removes the feat from a foreign-changed list and keeps it removed", WithdrawalReachesForeignLists);
            runner.Run("mounted archery publication: while withdrawn, the per-frame refresh removes an in-place reintroduction", InPlaceReintroductionWhileWithdrawn);
        }

        // One native-shaped path: full ticks of `tick` (the first may differ), the last tick near the endpoint.
        private sealed class Mount
        {
            internal readonly MountedMovementState State = new MountedMovementState();
            internal float MoveAction;
            internal bool StandardUsed;
            internal float Speed = HorseSpeedMps;

            internal float Travel(float pathSeconds, float tick = TbTick, float firstTick = 0f, bool step = false, bool forced = false,
                bool singleMove = false, bool autoStop = false)
            {
                var left = pathSeconds;
                var moved = 0f;
                var request = firstTick > 0f ? firstTick : tick;
                while (left > 1e-6f)
                {
                    float debit;
                    var allowed = State.Advance(request, Speed, StepRange, MoveAction, StandardUsed, false, step, singleMove, forced,
                        left <= request, autoStop, out debit);
                    if (forced) debit = allowed;
                    MoveAction += debit;
                    if (allowed <= 0f) break;
                    left -= allowed;
                    moved += allowed;
                    request = tick;
                }
                return moved;
            }

            internal float Normal => MountedRangedMovementPolicy.NormalTravelSeconds(State.TimeMoved, State.TimeForced, State.TimeStepped);
        }

        private static MountedRangedMovementFacts Rider(float travel, bool owns = false) => new MountedRangedMovementFacts
        {
            Available = true, ActiveRider = true, QualifyingAttack = true, CurrentAllocation = true,
            NormalTravelSeconds = travel, OwnsMountedArchery = owns
        };

        private static int Contribution(MountedRangedMovementFacts facts)
        {
            int value;
            MountedRangedMovementPolicy.Evaluate(facts, out value);
            return value;
        }

        private static void Contributions()
        {
            var stationary = new Mount();
            TestRunner.Equal(0, Contribution(Rider(stationary.Normal)), "A stationary mount contributes nothing.");
            var single = new Mount();
            single.Travel(3f);
            TestRunner.Equal(0, Contribution(Rider(single.Normal)), "One full move contributes nothing.");
            TestRunner.Equal(0, Contribution(Rider(single.Normal, true)), "One full move contributes nothing with the feat.");
            var twice = new Mount();
            twice.Travel(6f);
            TestRunner.True(twice.MoveAction > 3f && twice.Normal > 5.9f, "The double move reached the second allowance natively.");
            TestRunner.Equal(-4, Contribution(Rider(twice.Normal)), "A double move gives -4.");
            TestRunner.Equal(-2, Contribution(Rider(twice.Normal, true)), "Mounted Archery reduces it to -2.");
            int value;
            TestRunner.Equal(MountedRangedMovementOutcome.Applied, MountedRangedMovementPolicy.Evaluate(Rider(twice.Normal), out value), "Applied outcome.");
            TestRunner.Equal(MountedRangedMovementOutcome.WithinFirstMove, MountedRangedMovementPolicy.Evaluate(Rider(single.Normal), out value), "One-move outcome.");
        }

        private static void BaselineAndIsolation()
        {
            // The facts carry no Mounted Combat ownership at all: a rider owning neither feat receives the baseline.
            TestRunner.Equal(-4, Contribution(Rider(4f, false)), "A rider with neither feat takes the baseline.");
            // The rule is a fixed contribution of its own; it takes no other modifier as input, so it cannot scale or
            // replace one. (The native additive sum is the seam's contract, pinned in Test-AssemblyContracts.ps1.)
            foreach (var travel in new[] { 0f, 1f, 3f, 3.25f, 3.26f, 6f, 12f })
                foreach (var owns in new[] { false, true })
                {
                    var value = Contribution(Rider(travel, owns));
                    TestRunner.True(value == 0 || value == -4 || value == -2, "Only 0, -4 or -2 is ever produced.");
                    TestRunner.True(value <= 0, "The rule is never a bonus.");
                }
        }

        private static void BorrowedTimeBoundary()
        {
            // A single move whose last tick (inside UnitMovementAgent.NearTheEnd) crosses the 3 s boundary is not clamped.
            var oneMove = new Mount();
            oneMove.Travel(3f, TbTick, 0.15f);
            TestRunner.True(oneMove.State.TimeMoved > 3f && oneMove.MoveAction > 3f, "Native borrowed time overshoots the first allowance.");
            TestRunner.Equal(0, Contribution(Rider(oneMove.Normal)), "Borrowed endpoint time is still one move.");
            // The worst case: the largest native turn-based tick, with almost nothing left of the first allowance.
            var worst = new Mount();
            worst.Travel(3f, TbTick, TbTick - 1e-4f);
            TestRunner.True(worst.State.TimeMoved > 3.24f && worst.State.TimeMoved <= MountedRangedMovementPolicy.SecondMoveThresholdSeconds, "Worst borrowed tick stays at the threshold.");
            TestRunner.Equal(0, Contribution(Rider(worst.Normal)), "The worst native borrowed tick is still one move.");
            TestRunner.True(!MountedRangedMovementPolicy.EnteredSecondMove(MountedRangedMovementPolicy.SecondMoveThresholdSeconds), "The threshold itself is one move.");
            TestRunner.True(MountedRangedMovementPolicy.EnteredSecondMove(MountedRangedMovementPolicy.SecondMoveThresholdSeconds + 0.001f), "Beyond the threshold is a double move.");
            TestRunner.True(Math.Abs(MountedRangedMovementPolicy.NativeMaximumTurnBasedTickSeconds - 0.25f) < 1e-6f, "TimeController caps a TB tick at 3/12 s.");
            // Genuine travel past the tolerance counts, at a normal frame rate.
            var genuine = new Mount();
            genuine.Travel(3.5f, 1f / 60f);
            TestRunner.Equal(-4, Contribution(Rider(genuine.Normal)), "Half a second into the second move is a double move.");
        }

        private static void LegsAndSpeed()
        {
            var legs = new Mount();
            for (var index = 0; index < 4; index++) legs.Travel(0.7f, 1f / 30f);
            TestRunner.Equal(0, Contribution(Rider(legs.Normal)), "Four short legs inside one move contribute nothing.");
            legs.Travel(0.7f, 1f / 30f);
            TestRunner.Equal(-4, Contribution(Rider(legs.Normal)), "A fifth leg past the first allowance is a double move.");
            // Haste or a speed change covers more ground in the same movement time; it never adds an allowance.
            var hasted = new Mount();
            hasted.Travel(2f);
            var metresBefore = 2f * hasted.Speed;
            hasted.Speed *= 2f;
            hasted.Travel(0.9f);
            TestRunner.True(metresBefore + 0.9f * hasted.Speed > 3f * HorseSpeedMps && hasted.MoveAction <= 3f,
                "Doubled speed covers more than one base move's distance inside the first allowance.");
            TestRunner.Equal(0, Contribution(Rider(hasted.Normal)), "One move's worth of time at any speed is one move.");
        }

        private static void NonQualifyingTravel()
        {
            var stoodUp = new Mount { MoveAction = 3f };
            stoodUp.Travel(6f);
            TestRunner.True(stoodUp.MoveAction >= 6f - 1e-4f, "Standing up spent the first Move without locomotion.");
            TestRunner.Equal(0, Contribution(Rider(stoodUp.Normal)), "Stand-up plus one move is one move of travel.");
            var attacked = new Mount { StandardUsed = true };
            attacked.Travel(6f);
            TestRunner.Equal(0, Contribution(Rider(attacked.Normal)), "With its Standard spent the mount can only make one move.");
            var stepped = new Mount();
            stepped.Travel(0.3f, TbTick, 0f, step: true);
            stepped.Travel(5f);
            TestRunner.True(stepped.State.TimeStepped > 0f && stepped.Normal <= 0f, "A five-foot step is step time and forbids normal travel.");
            TestRunner.Equal(0, Contribution(Rider(stepped.Normal)), "A five-foot step is not a double move.");
            var charged = new Mount();
            charged.Travel(5f, TbTick, 0f, forced: true);
            charged.Travel(2f);
            TestRunner.True(charged.State.TimeForced >= 5f - 1e-4f && charged.Normal <= 0f, "Charge travel is forced time and ends normal travel.");
            TestRunner.Equal(0, Contribution(Rider(charged.Normal)), "A charge is not a double move.");
            var cancelled = new Mount();
            cancelled.Travel(0f);
            TestRunner.Equal(0, Contribution(Rider(cancelled.Normal)), "A cancelled command with no travel contributes nothing.");
            TestRunner.Equal(0f, MountedRangedMovementPolicy.NormalTravelSeconds(float.NaN, 0f, 0f), "Invalid native state reads as no travel.");
        }

        private static void AutoStopAndSecondClick()
        {
            var stopped = new Mount();
            stopped.Travel(5f, TbTick, 0f, autoStop: true);
            TestRunner.True(stopped.State.TimeMoved <= 3f + TbTick && stopped.State.AutoStopPending == false, "Native auto-stop ended the move at the first allowance.");
            TestRunner.Equal(0, Contribution(Rider(stopped.Normal)), "An auto-stopped move is one move.");
            stopped.Travel(1f, TbTick, 0f, autoStop: true);
            TestRunner.Equal(-4, Contribution(Rider(stopped.Normal)), "Travel ordered after the auto-stop is the second move.");
            var clicks = new Mount();
            clicks.Travel(1f);
            clicks.Travel(1f);
            TestRunner.Equal(0, Contribution(Rider(clicks.Normal)), "A second movement click is not inherently a double move.");
        }

        private static void PerRollTiming()
        {
            // move -> shoot -> move -> shoot: each roll reads the travel already committed when it is made.
            var mount = new Mount();
            mount.Travel(2.5f);
            var early = Contribution(Rider(mount.Normal, false));
            mount.Travel(2.5f);
            var late = Contribution(Rider(mount.Normal, false));
            TestRunner.Equal(0, early, "The shot before the threshold is unpenalized.");
            TestRunner.Equal(-4, late, "The shot after the threshold is penalized.");
            // shoot -> double move: the shot resolved at zero travel.
            var before = new Mount();
            var shot = Contribution(Rider(before.Normal));
            before.Travel(6f);
            TestRunner.Equal(0, shot, "A shot before a double move stays at zero.");
        }

        private static void Gates()
        {
            int value;
            var facts = Rider(5f, true);
            facts.Available = false;
            TestRunner.Equal(MountedRangedMovementOutcome.Unavailable, MountedRangedMovementPolicy.Evaluate(facts, out value), "No penalty while the feat is unavailable.");
            TestRunner.Equal(0, value, "Unavailable contributes nothing.");
            facts = Rider(5f, true);
            facts.ActiveRider = false;
            TestRunner.Equal(MountedRangedMovementOutcome.NotActiveRider, MountedRangedMovementPolicy.Evaluate(facts, out value),
                "The mount, an unmounted actor or another pair's actor is not this rider.");
            TestRunner.Equal(0, value, "A non-rider contributes nothing.");
            facts = Rider(5f);
            facts.QualifyingAttack = false;
            TestRunner.Equal(MountedRangedMovementOutcome.NotQualifyingAttack, MountedRangedMovementPolicy.Evaluate(facts, out value), "Melee is unaffected.");
            facts = Rider(5f);
            facts.CurrentAllocation = false;
            TestRunner.Equal(MountedRangedMovementOutcome.NoCurrentAllocation, MountedRangedMovementPolicy.Evaluate(facts, out value), "A stale allocation is unaffected.");
            TestRunner.Equal(0, value, "No current allocation contributes nothing.");
        }

        private static void Ride(MountedRealTimeTravel travel, ref int frame, int ticks, float delta = 0.125f, bool moving = true)
        {
            for (var i = 0; i < ticks; i++)
            {
                travel.BeginFrame(++frame, delta);
                if (moving) travel.RecordMovement(frame, 0f, HorseSpeedMps * delta);
            }
        }

        private static void RealTimeContributions()
        {
            var travel = new MountedRealTimeTravel();
            var frame = 0;
            Ride(travel, ref frame, 24);
            TestRunner.Equal(0, Contribution(Rider(travel.NormalTravelSeconds)), "A single Move is free.");
            Ride(travel, ref frame, 2);
            var early = Contribution(Rider(travel.NormalTravelSeconds, true));
            Ride(travel, ref frame, 1);
            TestRunner.Equal(-4, Contribution(Rider(travel.NormalTravelSeconds)), "Beyond one Move plus its allowance.");
            TestRunner.Equal(-2, Contribution(Rider(travel.NormalTravelSeconds, true)), "The feat halves the same penalty.");
            TestRunner.Equal(0, early, "Exactly 3.25 seconds was still free.");
            var unavailable = Rider(travel.NormalTravelSeconds);
            unavailable.Available = false;
            TestRunner.Equal(0, Contribution(unavailable), "No penalty when the feat is unavailable.");
        }

        private static void RealTimeLegs()
        {
            var travel = new MountedRealTimeTravel();
            var frame = 0;
            Ride(travel, ref frame, 16);
            Ride(travel, ref frame, 8, moving: false);
            Ride(travel, ref frame, 16);
            Ride(travel, ref frame, 13, moving: false);
            TestRunner.Equal(3.375f, travel.NormalTravelSeconds, "Only the last 1.375 seconds of the first leg remain.");
            TestRunner.Equal(-4, Contribution(Rider(travel.NormalTravelSeconds)), "Stopping to shoot still counts recent travel.");
            Ride(travel, ref frame, 1, moving: false);
            TestRunner.Equal(0, Contribution(Rider(travel.NormalTravelSeconds)), "Another eighth of a second drops the penalty.");
            Ride(travel, ref frame, 9, moving: false);
            TestRunner.Equal(2.125f, travel.NormalTravelSeconds, "The last tick of the first leg still counts.");
            Ride(travel, ref frame, 2, moving: false);
            TestRunner.Equal(2f, travel.NormalTravelSeconds, "The idle gap between legs adds nothing.");
            Ride(travel, ref frame, 25, moving: false);
            TestRunner.Equal(0f, travel.NormalTravelSeconds, "No new move is required to expire the last leg.");
        }

        private static void RealTimeTicks()
        {
            var travel = new MountedRealTimeTravel();
            var frame = 0;
            Ride(travel, ref frame, 24);
            for (var i = 0; i < 4; i++)
            {
                travel.BeginFrame(++frame, 0.125f);
                travel.RecordMovement(frame, 0f, 0f);
                travel.RecordMovement(frame - 1, 1f, 0f);
            }
            foreach (var delta in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
            {
                travel.BeginFrame(++frame, delta);
                travel.RecordMovement(frame, 1f, 0f);
            }
            TestRunner.Equal(3f, travel.NormalTravelSeconds, "A stuck mount, stale tick or invalid delta counted.");
            for (var i = 0; i < 2; i++)
            {
                travel.BeginFrame(++frame, 0.125f);
                travel.RecordMovement(frame, 0.1f, 0f);
                travel.BeginFrame(frame, 0.125f);
                travel.RecordMovement(frame, 1f, 0f);
            }
            TestRunner.Equal(3.25f, travel.NormalTravelSeconds, "A repeated tick cannot double count travel.");
        }

        private static void RealTimeContinuous()
        {
            foreach (var rate in new[] { 60, 120, 144 })
            {
                var travel = new MountedRealTimeTravel();
                var frame = 0;
                Ride(travel, ref frame, rate * 13 / 4, 1f / rate);
                TestRunner.Equal(0, Contribution(Rider(travel.NormalTravelSeconds)), "Exactly 3.25 seconds at " + rate + " fps.");
                Ride(travel, ref frame, 1, 1f / rate);
                TestRunner.Equal(-4, Contribution(Rider(travel.NormalTravelSeconds)), "First tick over the threshold at " + rate + " fps.");
            }
            foreach (var rate in new[] { 30, 60, 144 })
            {
                var travel = new MountedRealTimeTravel();
                var frame = 0;
                Ride(travel, ref frame, 10 * rate, 1f / rate);
                TestRunner.Equal(6f, travel.NormalTravelSeconds, "Only one round counts, at " + rate + " fps.");
                Ride(travel, ref frame, 2 * rate, 1f / rate, false);
                TestRunner.Equal(-2, Contribution(Rider(travel.NormalTravelSeconds, true)), "Four seconds of travel remain.");
                Ride(travel, ref frame, rate, 1f / rate, false);
                TestRunner.Equal(0, Contribution(Rider(travel.NormalTravelSeconds)), "Three seconds of travel remain.");
            }
        }

        private static void RealTimeLifetime()
        {
            var first = new MountedPair("rider", "horse");
            var other = new MountedPair("ally", "dog");
            var frame = 0;
            Ride(first.RealTimeTravel, ref frame, 32);
            TestRunner.Equal(0f, other.RealTimeTravel.NormalTravelSeconds, "One pair's ride must not penalize another.");
            var remounted = new MountedPair(first.RiderId, first.MountId);
            TestRunner.Equal(0f, remounted.RealTimeTravel.NormalTravelSeconds, "A new attachment starts fresh.");
            TestRunner.Equal(-4, Contribution(Rider(first.RealTimeTravel.NormalTravelSeconds)), "Original pair is still affected.");
            first.RealTimeTravel.Reset();
            first.RealTimeTravel.RecordMovement(frame, 1f, 1f);
            TestRunner.Equal(0f, first.RealTimeTravel.NormalTravelSeconds, "An old tick cannot cross a combat or mode change.");
        }

        private static void RealTimeReload()
        {
            var live = new MountedRealTimeTravel();
            var frame = 0;
            Ride(live, ref frame, 16);
            Ride(live, ref frame, 8, moving: false);
            Ride(live, ref frame, 16);
            Ride(live, ref frame, 8, moving: false);
            var saved = live.Capture();
            var loaded = new MountedRealTimeTravel();
            loaded.Restore(saved);
            var next = 0;
            for (var i = 0; i <= 48; i++)
            {
                TestRunner.Equal(live.NormalTravelSeconds, loaded.NormalTravelSeconds, "Different travel after " + i + " idle ticks.");
                TestRunner.Equal(i < 6 ? -2 : 0, Contribution(Rider(loaded.NormalTravelSeconds, true)), "Exact expiry after loading.");
                Ride(live, ref frame, 1, moving: false);
                Ride(loaded, ref next, 1, moving: false);
            }
            loaded.Restore(saved);
            loaded.RecordMovement(next, 1f, 1f);
            TestRunner.Equal(4f, loaded.NormalTravelSeconds, "A snapshot is independent of the live clock and old frames.");
        }

        private static void RealTimeDelayedAttachment()
        {
            var live = new MountedRealTimeTravel();
            var frame = 0;
            Ride(live, ref frame, 16);
            Ride(live, ref frame, 8, moving: false);
            Ride(live, ref frame, 24);
            var saved = live.Capture();
            var loaded = new MountedRealTimeTravel();
            var reloaded = new MountedRealTimeTravel();
            for (var delay = 1; delay <= 56; delay++)
            {
                Ride(live, ref frame, 1, moving: false);
                loaded.Restore(saved, delay * 0.125d, frame);
                loaded.BeginFrame(frame, 0.125f);
                loaded.RecordMovement(frame, 1f, 0f);
                TestRunner.Equal(live.NormalTravelSeconds, loaded.NormalTravelSeconds, "Replayed the attachment frame at tick " + delay);
                reloaded.Restore(loaded.Capture());
                TestRunner.Equal(live.NormalTravelSeconds, reloaded.NormalTravelSeconds, "Resaved expired travel at tick " + delay);
            }
            Ride(loaded, ref frame, 1);
            TestRunner.Equal(0.125f, loaded.NormalTravelSeconds, "New movement starts on the next frame.");
        }

        private static void RealTimeReloadBounds()
        {
            var travel = new MountedRealTimeTravel();
            var frame = 0;
            Ride(travel, ref frame, 120, 1f / 60);
            travel.Restore(travel.Capture());
            Ride(travel, ref frame, 75, 1f / 60);
            TestRunner.Equal(0, Contribution(Rider(travel.NormalTravelSeconds)), "The exact threshold is free across a reload.");
            Ride(travel, ref frame, 1, 1f / 60);
            TestRunner.Equal(-4, Contribution(Rider(travel.NormalTravelSeconds)), "A partly used move continues after a reload.");
            Ride(travel, ref frame, 80);
            travel.Restore(travel.Capture());
            TestRunner.Equal(6f, travel.NormalTravelSeconds, "Only the last round survives.");
            Ride(travel, ref frame, 22, moving: false);
            TestRunner.Equal(3.25f, travel.NormalTravelSeconds, "Clipping a long ride must not extend it.");
        }

        private static void RealTimeInvalidIntervals()
        {
            foreach (var invalid in new[]
            {
                new[] { -1d }, new[] { -7d, -3d }, new[] { -2d, 0.1d }, new[] { -1d, -1d }, new[] { -1d, -2d },
                new[] { -5d, -1d, -3d, 0d }, new[] { -2d, -1d, -4d, -3d }, new[] { double.NaN, 0d },
                new[] { -3d, double.PositiveInfinity }
            })
            {
                var travel = new MountedRealTimeTravel();
                var rejected = false;
                try { travel.Restore(invalid); } catch (ArgumentException) { rejected = true; }
                TestRunner.True(rejected && travel.NormalTravelSeconds == 0f, "Invalid movement history was admitted.");
            }
        }

        private static void WeaponAttacks()
        {
            TestRunner.True(MountedRangedMovementPolicy.QualifyingRangedWeaponAttack(true, true, false, false), "A wielded bow, crossbow, thrown weapon or firearm qualifies.");
            TestRunner.True(!MountedRangedMovementPolicy.QualifyingRangedWeaponAttack(true, false, false, false), "A melee weapon does not.");
            TestRunner.True(!MountedRangedMovementPolicy.QualifyingRangedWeaponAttack(true, true, true, false), "A natural weapon does not.");
            TestRunner.True(!MountedRangedMovementPolicy.QualifyingRangedWeaponAttack(false, true, false, false), "A spell's proxy weapon, never equipped, does not.");
            TestRunner.True(!MountedRangedMovementPolicy.QualifyingRangedWeaponAttack(true, true, false, true), "A ray or kinetic proxy category does not.");
        }

        private static void DeadShotShapes()
        {
            // Review finding 2. Dead Shot triggers its own RuleAttackRolls on the equipped firearm (no RuleAttackWithWeapon
            // parent): the weapon qualifies because it is wielded, not because of the delivering rule.
            TestRunner.True(MountedRangedMovementPolicy.QualifyingRangedWeaponAttack(true, true, false, false), "A Dead Shot probe on the equipped firearm qualifies.");
            // After qualifying travel a Dead Shot probe receives the ordinary firearm attack's contribution.
            var mount = new Mount();
            mount.Travel(4f);
            TestRunner.Equal(-4, Contribution(Rider(mount.Normal)), "Dead Shot without the feat.");
            TestRunner.Equal(-2, Contribution(Rider(mount.Normal, true)), "Dead Shot with the feat.");
            // The probe's own calculation runs inside RuleAttackRoll.OnTrigger; the delivery's one confirmation runs in an
            // OnTrigger prefix of the auto-hit delivery roll, before its body (no AC rule yet). Both are committed.
            TestRunner.True(MountedRangedMovementPolicy.CommittedRollCalculation(true, true, false),
                "The roll's own calculation, or a confirmation made for the still-unresolved roll, is committed.");
            TestRunner.True(!MountedRangedMovementPolicy.CommittedRollCalculation(false, false, false), "A character-sheet or tooltip preview has no enclosing roll.");
            TestRunner.True(!MountedRangedMovementPolicy.CommittedRollCalculation(true, false, false), "A parry or another actor's calculation is not this roll's.");
            TestRunner.True(!MountedRangedMovementPolicy.CommittedRollCalculation(true, true, true), "Nothing after the roll stored its result.");
        }

        private static void AllocationCurrency()
        {
            var rider = new object();
            var horse = new object();
            var activation = new PairedActivation<object, object>(rider, horse);
            TestRunner.True(MountedRangedMovementPolicy.CurrentPairedGrant(activation, rider, horse) == null, "No grant before the activation has a boundary.");
            var boundary = new object();
            TestRunner.True(activation.Begin(boundary) && activation.BeginActorPreparation(rider, boundary) && activation.BeginActorPreparation(horse, boundary), "Ordinary paired preparation.");
            var grant = MountedRangedMovementPolicy.CurrentPairedGrant(activation, rider, horse);
            TestRunner.Equal(activation.Identity, grant, "The pair's activation identity is the authority.");
            TestRunner.True(MountedRangedMovementPolicy.IsAllocationCurrent(true, grant, grant, true, true), "The mount's record of this activation is current.");
            TestRunner.True(MountedRangedMovementPolicy.IsAllocationCurrent(true, grant, grant, true, false), "One paired activation spans a Delay into a later round.");
            TestRunner.True(!MountedRangedMovementPolicy.IsAllocationCurrent(false, grant, grant, true, true), "Another combat controller is never current.");
            TestRunner.True(!MountedRangedMovementPolicy.IsAllocationCurrent(true, activation.EncounterId.ToString("N") + ":0", grant, true, true), "An earlier activation is stale.");
            TestRunner.True(!MountedRangedMovementPolicy.IsAllocationCurrent(true, "native:" + new string('a', 32), grant, true, true),
                "The mount's own turn this round (riderless, or under another rider) is not the pair's.");
            TestRunner.True(!MountedRangedMovementPolicy.IsAllocationCurrent(true, grant, null, true, true), "No current activation, nothing is current.");
            TestRunner.True(MountedRangedMovementPolicy.CurrentPairedGrant(activation, new object(), horse) == null, "Another rider does not own this pair's grant.");
            TestRunner.True(MountedRangedMovementPolicy.CurrentPairedGrant(activation, rider, new object()) == null, "Another mount does not own this pair's grant.");
            TestRunner.True(MountedRangedMovementPolicy.IsAllocationCurrent(true, null, null, false, true), "Legacy turn modes: an ungranted record of this round is current.");
            TestRunner.True(!MountedRangedMovementPolicy.IsAllocationCurrent(true, null, null, false, false), "Legacy turn modes: an earlier round is stale.");
            TestRunner.True(!MountedRangedMovementPolicy.IsAllocationCurrent(true, "native:" + new string('a', 32), null, false, true), "Legacy turn modes never read a granted record.");
        }

        private static void MidEncounterAdoption()
        {
            // Review finding 1. The horse moved riderless on its own turn earlier this round (its own native grant).
            var horseRecord = new Mount();
            horseRecord.Travel(6f);
            var riderlessGrant = "native:" + new string('c', 32);
            var rider = new object();
            var horse = new object();
            var riderTurn = new object();
            // The rider mounts with its Move on its running turn. AdoptRunningEncounter adopts that boundary without
            // preparing the rider again, then prepares the horse alone: Prepare -> BeginActorPreparation(horse) ->
            // BeginGrantedPreparation(partner, activation.Identity), which replaces the horse's record with a fresh one.
            var activation = new PairedActivation<object, object>(rider, horse);
            TestRunner.True(activation.AdoptRunningBoundary(riderTurn, Domain.MidEncounterAdoption.PreparePartnerThisRound), "The running turn is adopted.");
            TestRunner.True(MountedRangedMovementPolicy.CurrentPairedGrant(activation, rider, horse) == null, "Before the horse's preparation nothing is granted to it.");
            TestRunner.True(activation.BeginActorPreparation(horse, riderTurn), "The horse's one native preparation.");
            var paired = MountedRangedMovementPolicy.CurrentPairedGrant(activation, rider, horse);
            TestRunner.True(paired != null, "The adopted pair has a current activation.");
            TestRunner.True(!MountedRangedMovementPolicy.IsAllocationCurrent(true, riderlessGrant, paired, true, true), "The riderless record is not the pair's.");
            var mounted = new Mount();   // the record BeginGrantedPreparation created, stamped with the activation identity
            var mountedGrant = activation.Identity;
            mounted.Travel(3.5f);
            // The rider's own record is absent or still carries its earlier native grant; neither is an input any more.
            foreach (var owns in new[] { false, true })
            {
                var facts = Rider(mounted.Normal, owns);
                facts.CurrentAllocation = MountedRangedMovementPolicy.IsAllocationCurrent(true, mountedGrant, paired, true, true);
                TestRunner.Equal(owns ? -2 : -4, Contribution(facts), "Qualifying mounted travel after a mid-encounter mount is penalized.");
            }
            var shortMount = new Mount();
            shortMount.Travel(2f);
            var shortFacts = Rider(shortMount.Normal);
            shortFacts.CurrentAllocation = MountedRangedMovementPolicy.IsAllocationCurrent(true, mountedGrant, paired, true, true);
            TestRunner.Equal(0, Contribution(shortFacts), "Earlier riderless travel is never added to the mounted travel.");

            // RetainPartnerParticipation: the horse's slot is already behind the rider, so it is not prepared and keeps its
            // own record; its riderless travel stays its own.
            var retained = new PairedActivation<object, object>(rider, horse);
            TestRunner.True(retained.AdoptRunningBoundary(new object(), Domain.MidEncounterAdoption.RetainPartnerParticipation), "Retained adoption.");
            var retainedGrant = MountedRangedMovementPolicy.CurrentPairedGrant(retained, rider, horse);
            TestRunner.True(!MountedRangedMovementPolicy.IsAllocationCurrent(true, riderlessGrant, retainedGrant, true, true), "A retained horse's own turn is not the pair's.");
        }

        // Known issues Sprint 5, R01. The epic expected carried travel under the mount's separate initiative allocation to
        // contribute nothing. Reconciled against the accepted base, that travel has no reachable instance: the shared
        // paired grant is the only allocation a mounted pair's mount ever moves under while carrying its rider. The links
        // below are production code; the Integration links (candidate suppression, the dismount-only split) are pinned by
        // Test-MountedRangedMovementContracts.ps1.
        private static void SeparateSlotCarriedTravelNotReachable()
        {
            // 1. The qualified authority is the only production one: paired activation on, both retired turn modes off,
            //    and nothing but explicit diagnostics changes it (no player switch, no settings file).
            var settings = new KingmakerMountedCombat.Diagnostics.DiagnosticSettings();
            TestRunner.True(MountedAuthorityPolicy.IsQualifiedForCombatMount(settings.EnablePairedActivation, settings.EnableUnifiedMountedTurn,
                settings.EnablePairedCommandScheduler), "The production defaults are not the qualified paired authority.");
            TestRunner.True(!MountedAuthorityPolicy.IsQualifiedForCombatMount(false, false, false) && !MountedAuthorityPolicy.IsQualifiedForCombatMount(true, true, false),
                "An unqualified turn authority was accepted.");

            // 2. A pair forms during combat only on the exact rider's running turn, never on the mount's own slot.
            foreach (var order in new[] { new[] { 2, 5 }, new[] { 5, 2 } })
                TestRunner.Equal(Domain.MidEncounterAdoption.Unavailable, MidEncounterAdoptionPolicy.Resolve(true, false, order[0], order[1], false, false, true),
                    "Combat mounting outside the exact rider's turn was admitted.");

            // 3. The mount's slot later in the round: it is prepared as the partner, so its record carries the shared grant.
            var rider = new object();
            var horse = new object();
            var riderTurn = new object();
            TestRunner.Equal(Domain.MidEncounterAdoption.PreparePartnerThisRound, MidEncounterAdoptionPolicy.Resolve(true, true, 2, 5, false, false, true), "Later mount slot.");
            var prepared = new PairedActivation<object, object>(rider, horse);
            TestRunner.True(prepared.AdoptRunningBoundary(riderTurn, Domain.MidEncounterAdoption.PreparePartnerThisRound) && prepared.BeginActorPreparation(horse, riderTurn),
                "The partner's one native preparation.");
            var shared = MountedRangedMovementPolicy.CurrentPairedGrant(prepared, rider, horse);
            TestRunner.True(shared != null && MountedRangedMovementPolicy.IsAllocationCurrent(true, prepared.Identity, shared, true, true),
                "The prepared partner's carried travel is not the pair's.");

            // 4. The mount's slot earlier in the round: it already acted (riderless) and is ended, so it cannot be moved again
            //    under the rider's boundary; its own record stays its own.
            TestRunner.Equal(Domain.MidEncounterAdoption.RetainPartnerParticipation, MidEncounterAdoptionPolicy.Resolve(true, true, 5, 2, false, false, true), "Earlier mount slot.");
            var retained = new PairedActivation<object, object>(rider, horse);
            var retainedTurn = new object();
            TestRunner.True(retained.AdoptRunningBoundary(retainedTurn, Domain.MidEncounterAdoption.RetainPartnerParticipation), "Retained adoption.");
            TestRunner.True(retained.Mount.Ended && !retained.CanAddress(horse, retainedTurn),
                "A retained partner can still be moved, carrying the rider, in the round it already acted.");
            TestRunner.True(!MountedRangedMovementPolicy.IsAllocationCurrent(true, "native:" + new string('d', 32),
                MountedRangedMovementPolicy.CurrentPairedGrant(retained, rider, horse), true, true), "The retained mount's own riderless record counted.");

            // 5. The only split is the dismount's; once split, nothing is the pair's grant, and a later remount is a new activation.
            var split = new PairedActivation<object, object>(rider, horse);
            var boundary = new object();
            TestRunner.True(split.Begin(boundary) && split.BeginActorPreparation(rider, boundary) && split.BeginActorPreparation(horse, boundary), "Paired round.");
            var before = MountedRangedMovementPolicy.CurrentPairedGrant(split, rider, horse);
            split.Detach();
            TestRunner.True(MountedRangedMovementPolicy.CurrentPairedGrant(split, rider, horse) == null, "A split activation still owned a grant.");
            var remounted = new PairedActivation<object, object>(rider, horse);
            var next = new object();
            TestRunner.True(remounted.AdoptRunningBoundary(next, Domain.MidEncounterAdoption.PreparePartnerThisRound) && remounted.BeginActorPreparation(horse, next), "Remount.");
            var after = MountedRangedMovementPolicy.CurrentPairedGrant(remounted, rider, horse);
            TestRunner.True(after != null && after != before && !MountedRangedMovementPolicy.IsAllocationCurrent(true, before, after, true, true),
                "The same rider and horse regained the earlier generation's travel after dismount and remount.");
        }

        private static void OwnSlotRecordsStayExcluded()
        {
            var rider = new object();
            var horse = new object();
            var activation = new PairedActivation<object, object>(rider, horse);
            var boundary = new object();
            TestRunner.True(activation.Begin(boundary) && activation.BeginActorPreparation(rider, boundary) && activation.BeginActorPreparation(horse, boundary), "Paired round.");
            var grant = MountedRangedMovementPolicy.CurrentPairedGrant(activation, rider, horse);
            var travelled = new Mount();
            travelled.Travel(4.5f);
            foreach (var owns in new[] { false, true })
            {
                // Shared paired activation: unchanged.
                var facts = Rider(travelled.Normal, owns);
                facts.CurrentAllocation = MountedRangedMovementPolicy.IsAllocationCurrent(true, grant, grant, true, true);
                TestRunner.Equal(owns ? -2 : -4, Contribution(facts), "Shared second-Move travel.");
                // The same travel recorded under the mount's own native grant (riderless, or before mounting): excluded.
                var own = Rider(travelled.Normal, owns);
                own.CurrentAllocation = MountedRangedMovementPolicy.IsAllocationCurrent(true, "native:" + new string('e', 32), grant, true, true);
                TestRunner.Equal(0, Contribution(own), "A mount-own record contributed.");
            }
            // One record, one authority: the reading is a pure function of the record, so repeated rolls agree and nothing
            // is consumed; the contribution is a single value per roll.
            var moved = travelled.State.TimeMoved;
            var first = Contribution(Rider(travelled.Normal));
            var second = Contribution(Rider(travelled.Normal));
            TestRunner.True(first == -4 && second == -4 && travelled.State.TimeMoved == moved,
                "Reading the record changed it, or two rolls after the same travel disagreed.");
            // Stale round: the next round's Begin is a new grant; the previous round's record is no longer current.
            activation.EndActor(rider);
            activation.EndActor(horse);
            activation.FinalizeActivation();
            var nextRound = new object();
            TestRunner.True(activation.Begin(nextRound) && activation.BeginActorPreparation(rider, nextRound) && activation.BeginActorPreparation(horse, nextRound), "Next round.");
            var nextGrant = MountedRangedMovementPolicy.CurrentPairedGrant(activation, rider, horse);
            TestRunner.True(nextGrant != grant && !MountedRangedMovementPolicy.IsAllocationCurrent(true, grant, nextGrant, true, true), "The previous round's travel counted.");
            // Another pair, the same rider on another mount, another rider on the same mount: none owns this grant.
            var otherRider = new object();
            var otherHorse = new object();
            var other = new PairedActivation<object, object>(otherRider, otherHorse);
            var otherBoundary = new object();
            TestRunner.True(other.Begin(otherBoundary) && other.BeginActorPreparation(otherRider, otherBoundary) && other.BeginActorPreparation(otherHorse, otherBoundary), "Second pair.");
            var otherGrant = MountedRangedMovementPolicy.CurrentPairedGrant(other, otherRider, otherHorse);
            TestRunner.True(!MountedRangedMovementPolicy.IsAllocationCurrent(true, nextGrant, otherGrant, true, true) &&
                !MountedRangedMovementPolicy.IsAllocationCurrent(true, otherGrant, nextGrant, true, true), "Travel crossed between two pairs.");
            TestRunner.True(MountedRangedMovementPolicy.CurrentPairedGrant(activation, rider, otherHorse) == null &&
                MountedRangedMovementPolicy.CurrentPairedGrant(activation, otherRider, horse) == null, "A different rider or mount owned the pair's grant.");
            // Another combat controller (a new encounter, a load or a world replacement): never current.
            TestRunner.True(!MountedRangedMovementPolicy.IsAllocationCurrent(false, nextGrant, nextGrant, true, true), "Another controller's record counted.");
        }

        private static void Lifetime()
        {
            var traveled = new Mount();
            traveled.Travel(4.5f);
            // SavedMovementValues persists exactly TimeMoved, TimeForced and TimeStepped with the grant and round, and
            // MountedMovementPersistence restores them into the same record: the classification is derived, not saved.
            var restored = new MountedMovementState { TimeMoved = traveled.State.TimeMoved, TimeForced = traveled.State.TimeForced,
                TimeStepped = traveled.State.TimeStepped, MetresStepped = traveled.State.MetresStepped };
            TestRunner.Equal(Contribution(Rider(traveled.Normal)), Contribution(Rider(MountedRangedMovementPolicy.NormalTravelSeconds(
                restored.TimeMoved, restored.TimeForced, restored.TimeStepped))), "A restored allocation keeps its classification.");
            // A temporary applicability gate (the attacker is not an active rider for this roll) contributes nothing, and the
            // read neither consumes nor changes the travel: the next applicable roll on the same, still-current record reads
            // it unchanged. This is a pure-policy gate. A real dismount splits the activation and a remount creates a new
            // activation identity, so the earlier record is no longer current (Sprint 5 R01, SeparateSlotCarriedTravelNotReachable).
            var moved = traveled.State.TimeMoved;
            var gated = Rider(traveled.Normal);
            gated.ActiveRider = false;
            TestRunner.Equal(0, Contribution(gated), "With the applicability gate closed, nothing applies.");
            TestRunner.Equal(-4, Contribution(Rider(traveled.Normal)), "The next applicable roll on the same current record reads its travel unchanged.");
            TestRunner.True(traveled.State.TimeMoved == moved, "An applicability read consumed or changed the movement record.");
            // BeginGrantedPreparation replaces the allocation with a new record, whose default state is no travel.
            TestRunner.Equal(0, Contribution(Rider(new MountedMovementState().TimeMoved)), "A fresh record starts at no travel.");
        }

        private static void CoordinatedLease()
        {
            var power = new object();
            var dodge = new object();
            var foreign = new object();
            var mountedCombat = new object();
            var mountedArchery = new object();
            var items = KmcCombatFeatPublication.Items(mountedCombat, mountedArchery);
            TestRunner.True(items.Length == 2 && ReferenceEquals(items[0], mountedCombat) && ReferenceEquals(items[1], mountedArchery), "Mounted Combat then Mounted Archery.");
            var onlyMountedCombat = KmcCombatFeatPublication.Items<object>(mountedCombat, null);
            TestRunner.True(onlyMountedCombat.Length == 1 && ReferenceEquals(onlyMountedCombat[0], mountedCombat), "A Mounted Archery fault leaves Mounted Combat offered alone.");
            var threw = false;
            try { KmcCombatFeatPublication.Items<object>(null, mountedArchery); } catch (ArgumentNullException) { threw = true; }
            TestRunner.True(threw, "Mounted Archery is never offered without Mounted Combat.");
            threw = false;
            try { KmcCombatFeatPublication.Items(mountedCombat, mountedCombat); } catch (ArgumentException) { threw = true; }
            TestRunner.True(threw, "A feature is not appended twice.");

            var source = new[] { power, foreign, dodge };
            var lease = new ExactAppendOnlyArrayLease<object>(source, items);
            var applied = lease.CreateAppendedValue();
            TestRunner.True(applied.Length == 5 && ReferenceEquals(applied[0], power) && ReferenceEquals(applied[1], foreign) &&
                ReferenceEquals(applied[2], dodge) && ReferenceEquals(applied[3], mountedCombat) && ReferenceEquals(applied[4], mountedArchery),
                "Foreign entries and original order are kept; both feats appear once at the end.");
            object[] restored;
            string error;
            TestRunner.True(lease.TryRestore(applied, out restored, out error) && lease.MatchesOriginal(restored), "Disable restores the exact original.");
            TestRunner.True(lease.MatchesAppended(lease.CreateAppendedValue()), "Re-enable reapplies the same exact value.");
            var drifted = new[] { power, foreign, dodge, mountedCombat, mountedArchery, new object() };
            TestRunner.True(!lease.TryRestore(drifted, out restored, out error) && !lease.MatchesOriginal(drifted) && !lease.MatchesAppended(drifted),
                "Foreign drift after publication is refused, never overwritten.");
            threw = false;
            try { new ExactAppendOnlyArrayLease<object>(applied, items); } catch (ArgumentException) { threw = true; }
            TestRunner.True(threw, "Duplicate initialization over an already-published array is refused.");
        }

        private static void IndependentLeasesConflict()
        {
            var original = new[] { new object(), new object() };
            var mountedCombat = new object();
            var mountedArchery = new object();
            var first = new ExactAppendOnlyArrayLease<object>(original, mountedCombat);
            var second = new ExactAppendOnlyArrayLease<object>(original, mountedArchery);
            var afterFirst = first.CreateAppendedValue();
            TestRunner.True(!second.MatchesOriginal(afterFirst), "A second lease captured from the same array refuses the first's append.");
            object[] restored;
            string error;
            TestRunner.True(!second.TryRestore(afterFirst, out restored, out error), "And it could not restore over it either.");
        }

        private sealed class Lists
        {
            internal readonly object Power = new object(), Dodge = new object(), MountedCombat = new object(), MountedArchery = new object();
            internal readonly System.Collections.Generic.Dictionary<string, object[]> Arrays = new System.Collections.Generic.Dictionary<string, object[]>();
            internal KmcCombatFeatPublicationSet<string, object> Set;

            internal Lists(bool archery = true)
            {
                Arrays["ordinary"] = new[] { Power, Dodge };
                Arrays["fighter"] = new[] { Power, Dodge, new object() };
                Arrays["extra"] = new[] { Power, Dodge };
                Set = new KmcCombatFeatPublicationSet<string, object>(new[] { "ordinary", "fighter", "extra" }, new[] { "ordinary", "fighter" },
                    MountedCombat, archery ? MountedArchery : null, key => Arrays[key], (key, value) => Arrays[key] = value);
            }

            internal bool Has(string key, object item) => Array.IndexOf(Arrays[key], item) >= 0;

            // The invariant the review asked for: the rule is on exactly when no list offers a feat whose mechanic is off.
            internal void AssertCoherent(string when)
            {
                var available = Set.MountedArcheryAvailable();
                foreach (var key in Arrays.Keys)
                    if (Has(key, MountedArchery)) TestRunner.True(available, when + ": " + key + " offers Mounted Archery only while its rule is on.");
                if (available) TestRunner.True(Has("ordinary", MountedArchery) && Has("fighter", MountedArchery), when + ": an active rule is obtainable from both required lists.");
            }
        }

        private static void ExtraListDrift()
        {
            var lists = new Lists();
            TestRunner.True(lists.Set.Apply(true, key => key) == null, "Publication succeeds.");
            TestRunner.True(lists.Set.MountedArcheryAvailable(), "Published and available.");
            lists.AssertCoherent("published");
            // Another mod replaces the extra list after publication and omits Mounted Archery.
            var foreign = new[] { lists.Power, lists.Dodge, lists.MountedCombat, new object() };
            lists.Arrays["extra"] = foreign;
            TestRunner.True(lists.Set.MountedArcheryAvailable(), "Both required lists still offer it: the rule stays on.");
            TestRunner.True(ReferenceEquals(lists.Arrays["extra"], foreign), "The foreign list is never rewritten.");
            TestRunner.True(lists.Has("ordinary", lists.MountedArchery) && lists.Has("fighter", lists.MountedArchery), "The required lists keep offering it.");
            lists.AssertCoherent("extra drift");
        }

        private static void RequiredListDrift()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            // Another mod replaces the fighter list after publication and omits Mounted Archery.
            var foreign = new[] { lists.Power, lists.Dodge, lists.MountedCombat, new object() };
            lists.Arrays["fighter"] = foreign;
            // The per-frame refresh sees the replaced required array by reference and withdraws at once.
            TestRunner.True(lists.Set.Refresh(false), "The per-frame refresh withdraws on a replaced required list.");
            TestRunner.True(lists.Set.MountedArcheryWithdrawn && lists.Set.WithdrawalReason == "fighter", "Withdrawn, naming the list.");
            TestRunner.True(!lists.Set.MountedArcheryAvailable(), "The rule is off.");
            TestRunner.True(!lists.Has("ordinary", lists.MountedArchery) && !lists.Has("extra", lists.MountedArchery), "No list still offers Mounted Archery.");
            TestRunner.True(lists.Has("ordinary", lists.MountedCombat) && lists.Has("extra", lists.MountedCombat), "Mounted Combat stays offered.");
            TestRunner.True(ReferenceEquals(lists.Arrays["fighter"], foreign), "The foreign list is never rewritten.");
            lists.AssertCoherent("required drift");
            TestRunner.True(!lists.Set.Refresh(true), "Withdrawal happens once.");

            // An in-place edit keeps the array reference; the per-frame check misses it, the attack-time check does not.
            var inPlace = new Lists();
            inPlace.Set.Apply(true, key => key);
            var ordinary = inPlace.Arrays["ordinary"];
            ordinary[Array.IndexOf(ordinary, inPlace.MountedArchery)] = new object();
            TestRunner.True(!inPlace.Set.Refresh(false), "The cheap check sees the same reference.");
            TestRunner.True(!inPlace.Set.MountedArcheryAvailable(), "The full comparison at attack time withdraws.");
            inPlace.AssertCoherent("in-place drift");
        }

        // Re-review: another mod appends to or reorders a required list without removing Mounted Archery. Membership, not
        // exact array identity, decides availability, so nothing is withdrawn and nothing is written.
        private static void ForeignChangeKeepsFeat()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            var unrelated = new object();
            var appended = lists.Arrays["ordinary"].Concat(new[] { unrelated }).ToArray();
            lists.Arrays["ordinary"] = appended;
            TestRunner.True(!lists.Set.Refresh(false), "The per-frame refresh sees the replaced ordinary list and does not withdraw.");
            TestRunner.True(lists.Set.MountedArcheryAvailable() && !lists.Set.MountedArcheryWithdrawn, "A foreign append that keeps the feat keeps the rule on.");
            TestRunner.True(ReferenceEquals(lists.Arrays["ordinary"], appended) && lists.Has("ordinary", unrelated), "The foreign list is not rewritten.");
            TestRunner.True(lists.Has("fighter", lists.MountedArchery) && lists.Has("extra", lists.MountedArchery), "The untouched lists keep offering it.");
            lists.AssertCoherent("foreign append");
            Array.Reverse(lists.Arrays["fighter"]);
            TestRunner.True(lists.Set.MountedArcheryAvailable() && !lists.Set.MountedArcheryWithdrawn, "An in-place reorder that keeps the feat keeps the rule on.");
            lists.AssertCoherent("foreign reorder");
        }

        // Re-review: another mod changes the extra list while keeping Mounted Archery, then the fighter list loses it. The
        // withdrawal must reach the changed extra list too, removing only KMC's own entry.
        private static void WithdrawalReachesForeignLists()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            var unrelated = new object();
            var extra = new[] { unrelated }.Concat(lists.Arrays["extra"]).ToArray();
            lists.Arrays["extra"] = extra;
            TestRunner.True(lists.Set.MountedArcheryAvailable(), "An extra-list change alone keeps the rule on.");
            lists.Arrays["fighter"] = new[] { lists.Power, lists.Dodge, lists.MountedCombat, new object() };
            TestRunner.True(lists.Set.Refresh(false) && lists.Set.MountedArcheryWithdrawn && lists.Set.WithdrawalReason == "fighter", "The required loss withdraws.");
            TestRunner.True(!lists.Has("extra", lists.MountedArchery), "The foreign-changed extra list no longer offers Mounted Archery.");
            var expected = extra.Where(item => !ReferenceEquals(item, lists.MountedArchery)).ToArray();
            TestRunner.True(lists.Arrays["extra"].SequenceEqual(expected) && lists.Has("extra", unrelated) && lists.Has("extra", lists.MountedCombat),
                "Only KMC's own entry was removed: the foreign entry, Mounted Combat and the order stay.");
            TestRunner.True(!lists.Has("ordinary", lists.MountedArchery) && lists.Has("ordinary", lists.MountedCombat), "The exact ordinary list keeps Mounted Combat only.");
            lists.AssertCoherent("withdrawal across a foreign list");

            // Another mod later puts back a copy that still holds Mounted Archery: the per-frame refresh removes it again.
            var stale = new[] { lists.Power, lists.Dodge, lists.MountedCombat, lists.MountedArchery, unrelated };
            lists.Arrays["ordinary"] = stale;
            TestRunner.True(!lists.Set.Refresh(false), "Withdrawal is reported once.");
            TestRunner.True(!lists.Has("ordinary", lists.MountedArchery) && lists.Has("ordinary", unrelated) && lists.Has("ordinary", lists.MountedCombat),
                "A reappearing entry is removed while withdrawn; the foreign entry stays.");
            lists.AssertCoherent("reappearing entry");

            // Every list was changed by another mod, so disable reports them and restores none. Since the Mounted Shield
            // pre-native review (finding 4) KMC's own entries still leave them: with the services off, none may stay
            // selectable. Every foreign entry stays, in order.
            var changedExtra = lists.Arrays["extra"];
            TestRunner.True(lists.Set.Apply(false, key => key) != null, "Disable reports the changed lists.");
            TestRunner.True(lists.Arrays["extra"].SequenceEqual(changedExtra.Where(item => !ReferenceEquals(item, lists.MountedCombat))) &&
                lists.Has("extra", unrelated) && !lists.Arrays.Keys.Any(key => lists.Has(key, lists.MountedArchery) || lists.Has(key, lists.MountedCombat)),
                "Changed lists keep their foreign entries in order, and none offers a KMC feat.");
        }

        // Owner re-review of 713dd621: once withdrawn, another mod writes Mounted Archery into an existing slot of an array
        // without replacing the array. Only the per-frame Refresh(false) runs before the assertion: MountedArcheryAvailable
        // and AssertCoherent do a full cleanup themselves and would hide the defect.
        private static void InPlaceReintroductionWhileWithdrawn()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            lists.Arrays["fighter"] = lists.Arrays["fighter"].Where(item => !ReferenceEquals(item, lists.MountedArchery)).ToArray();
            TestRunner.True(lists.Set.Refresh(false) && lists.Set.MountedArcheryWithdrawn, "The fighter loss withdraws.");
            var extra = lists.Arrays["extra"];
            var expected = extra.Skip(1).ToArray();
            extra[0] = lists.MountedArchery;
            TestRunner.True(ReferenceEquals(lists.Arrays["extra"], extra), "The array reference is unchanged: the edit is in place.");
            TestRunner.True(!lists.Set.Refresh(false), "Withdrawal is reported once.");
            TestRunner.True(!lists.Has("extra", lists.MountedArchery), "The per-frame refresh removes the in-place reintroduction.");
            TestRunner.True(lists.Arrays["extra"].SequenceEqual(expected), "The other entries keep their order.");
            lists.AssertCoherent("in-place reintroduction");
        }

        private static void PublicationLifecycle()
        {
            var lists = new Lists();
            var originals = new System.Collections.Generic.Dictionary<string, object[]>();
            foreach (var key in lists.Arrays.Keys) originals[key] = (object[])lists.Arrays[key].Clone();
            TestRunner.True(!lists.Set.MountedArcheryAvailable(), "Nothing is available before publication.");
            lists.Set.Apply(true, key => key);
            TestRunner.True(lists.Set.Apply(false, key => key) == null, "Disable restores every list.");
            foreach (var key in originals.Keys)
                TestRunner.True(lists.Arrays[key].Length == originals[key].Length && !lists.Has(key, lists.MountedCombat) && !lists.Has(key, lists.MountedArchery), "Restored " + key + ".");
            TestRunner.True(!lists.Set.MountedArcheryAvailable() && !lists.Set.MountedArcheryWithdrawn, "Disabled is not a withdrawal.");
            lists.Set.Apply(true, key => key);
            lists.AssertCoherent("re-enabled");
            lists.Arrays["ordinary"] = new[] { lists.Power, lists.Dodge, lists.MountedCombat, new object() };
            TestRunner.True(!lists.Set.MountedArcheryAvailable(), "Withdrawn after required drift.");
            TestRunner.True(lists.Set.Apply(false, key => key) != null, "Disable reports the foreign ordinary list.");
            // Since the Mounted Shield pre-native review (PN1-F4, PN2-F5) disable removes only KMC's entries from the foreign
            // list and keeps its foreign contents as the list's original, so re-enabling publishes there again.
            TestRunner.True(lists.Set.Apply(true, key => key) == null && !lists.Has("fighter", lists.MountedArchery) && lists.Has("fighter", lists.MountedCombat) &&
                lists.Has("ordinary", lists.MountedCombat) && !lists.Has("ordinary", lists.MountedArchery),
                "Re-enabling after a withdrawal publishes Mounted Combat only, the foreign ordinary list included.");
            lists.AssertCoherent("re-enabled after withdrawal");

            var noArchery = new Lists(false);
            TestRunner.True(noArchery.Set.Apply(true, key => key) == null && noArchery.Has("ordinary", noArchery.MountedCombat), "Mounted Combat alone is published.");
            TestRunner.True(!noArchery.Set.MountedArcheryAvailable(), "Without the feat there is no rule.");
            noArchery.AssertCoherent("no Mounted Archery");
        }
    }
}
