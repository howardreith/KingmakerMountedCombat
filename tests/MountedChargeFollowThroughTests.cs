using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    internal static class MountedChargeFollowThroughTests
    {
        private delegate void Change(ref MountedChargeFollowThroughFacts facts);

        private static string Skip(Change change = null)
        {
            var facts = new MountedChargeFollowThroughFacts
            {
                RiderStrikeDelivered = true, SamePair = true, SameCombatMode = true, RiderTurnLive = true, MountSharesTurn = true
            };
            change?.Invoke(ref facts);
            return MountedChargeFollowThroughPolicy.SkipReason(facts);
        }

        public static void Register(TestRunner runner)
        {
            runner.Run("a delivered Mounted Charge hands its order to the mount; every refusal names its reason", () =>
            {
                TestRunner.Equal<string>(null, Skip(), "A delivered charge gave the mount no attack.");
                TestRunner.Equal("the rider's strike was not delivered", Skip((ref MountedChargeFollowThroughFacts f) => f.RiderStrikeDelivered = false), "undelivered");
                TestRunner.Equal("the charge was cancelled", Skip((ref MountedChargeFollowThroughFacts f) => f.ChargeCancelled = true), "cancelled");
                TestRunner.Equal("a newer order", Skip((ref MountedChargeFollowThroughFacts f) => f.NewerOrder = true), "newer order");
                TestRunner.Equal("the mount's own attack of opportunity waits", Skip((ref MountedChargeFollowThroughFacts f) => f.MountReactionWaits = true), "mount's reaction");
                TestRunner.Equal("a newer order", Skip((ref MountedChargeFollowThroughFacts f) => f.NewerOrder = f.MountReactionWaits = true), "an order beside the mount's reaction");
                TestRunner.Equal("ended by save-before-enumeration", Skip((ref MountedChargeFollowThroughFacts f) => f.EndedBy = "save-before-enumeration"), "save");
                TestRunner.Equal("the pair is no longer mounted", Skip((ref MountedChargeFollowThroughFacts f) => f.SamePair = false), "pair");
                TestRunner.Equal("the combat mode changed", Skip((ref MountedChargeFollowThroughFacts f) => f.SameCombatMode = false), "mode");
                TestRunner.Equal("the rider's turn ended", Skip((ref MountedChargeFollowThroughFacts f) => f.RiderTurnLive = false), "turn");
                TestRunner.Equal("the mount takes its own separate turn", Skip((ref MountedChargeFollowThroughFacts f) => f.MountSharesTurn = false), "separate turns");
            });

            runner.Run("a charge that still runs carries the mount over the last centimetres into its own reach, never farther and never for long", () =>
            {
                bool RunsOn(float distance, bool running = true, int ticks = 0) => MountedChargeFollowThroughPolicy.RunsOnIntoMountReach(running, distance, 2.37020588f, ticks);
                TestRunner.True(RunsOn(2.4176228f), "the Dog that stopped 4.7 cm short (laptop run 51998280014)");
                TestRunner.True(!RunsOn(2.36656427f), "a mount already in reach");
                TestRunner.True(!RunsOn(2.43f), "a pair stopped farther out by a reach weapon");
                TestRunner.True(!RunsOn(2.4176228f, running: false), "a run that is over");
                TestRunner.True(!RunsOn(2.4176228f, ticks: MountedChargeFollowThroughPolicy.MaximumReachTicks), "a run without headway");
            });

            runner.Run("only a charge's own completion hands its order on; a save, Stop or area change does not", () =>
            {
                foreach (var ordinary in new[] { MountedChargeFollowThroughPolicy.OrdinaryUpdate, MountedChargeFollowThroughPolicy.TerminalSweep,
                    MountedChargeFollowThroughPolicy.OverAutomaticRequest, MountedChargeFollowThroughPolicy.OverReaction })
                    TestRunner.True(MountedChargeFollowThroughPolicy.EndedBy(ordinary) == null && !MountedChargeFollowThroughPolicy.IsNewerOrder(ordinary), ordinary);
                foreach (var newer in new[] { MountedChargeFollowThroughPolicy.OverNewRequest, MountedChargeFollowThroughPolicy.OverSuccessor })
                    TestRunner.True(MountedChargeFollowThroughPolicy.IsNewerOrder(newer), newer);
                foreach (var boundary in new[] { "save-before-enumeration", "stop or hold", "", null })
                    TestRunner.True(MountedChargeFollowThroughPolicy.EndedBy(boundary) != null, "A boundary kept the charge's order: " + boundary);
            });

            runner.Run("in real time the mount waits at most one round for its attack after the charge", () =>
            {
                TestRunner.True(!MountedChargeFollowThroughPolicy.WaitExpired(0d) && !MountedChargeFollowThroughPolicy.WaitExpired(6d), "A recovering mount lost its attack.");
                TestRunner.True(MountedChargeFollowThroughPolicy.WaitExpired(6.6d) && MountedChargeFollowThroughPolicy.WaitExpired(-1d) &&
                    MountedChargeFollowThroughPolicy.WaitExpired(double.NaN), "The order waited forever.");
            });

            runner.Run("forced charge travel never spends the Standard the mount strikes with", () =>
            {
                var used = 0f;
                for (var frame = 0; frame < 400; frame++) used += MountedChargeTravelPolicy.MoveDebit(0.02f, used, false, false);
                TestRunner.True(used > 2.99f && used <= MountedChargeTravelPolicy.OneMoveSeconds, "An ordinary charge recorded " + used + " s; native reads more than 3 s as a spent Standard.");
                TestRunner.Equal(0f, MountedChargeTravelPolicy.MoveDebit(1f, 3.5f, false, false), "A debit was refunded.");
                TestRunner.Equal(0f, MountedChargeTravelPolicy.MoveDebit(0.02f, 0f, true, false), "On a surprise-round turn any Move spends the one action.");
                TestRunner.Equal(0.02f, MountedChargeTravelPolicy.MoveDebit(0.02f, 0f, true, true), "A staggered mount kept a second action.");
                TestRunner.Equal(0.02f, MountedChargeTravelPolicy.MoveDebit(0.02f, 0f, false, true), "A staggered mount kept a second action.");
            });

            runner.Run("a restricted turn names why native restricts it", () =>
            {
                TestRunner.Equal<string>(null, MountedTurnRestriction.Describe(false, true, true), "unrestricted");
                TestRunner.Equal("surprise round", MountedTurnRestriction.Describe(true, true, false), "surprise");
                TestRunner.Equal("staggered", MountedTurnRestriction.Describe(true, false, true), "staggered");
                TestRunner.Equal("surprise round and staggered", MountedTurnRestriction.Describe(true, true, true), "both");
            });

            runner.Run("a turn description that cannot be read costs its text, never the turn", () =>
            {
                TestRunner.Equal(";riderRestricted=False", MountedTurnRestriction.Guarded(() => "riderRestricted=False"), "read");
                TestRunner.Equal("", MountedTurnRestriction.Guarded(() => throw new System.InvalidOperationException("native read")), "faulted read");
            });

            runner.Run("each accepted command names its origin", () =>
            {
                string Origin(bool automatic = false, bool carried = false, bool charge = false, bool dispatched = false) =>
                    MountedOrderOriginPolicy.Text(MountedOrderOriginPolicy.Resolve(automatic, carried, charge, dispatched));
                TestRunner.Equal("player-click", Origin(), "first command");
                TestRunner.Equal("pair-follow-through", Origin(dispatched: true), "partner");
                TestRunner.Equal("charge-follow-through", Origin(charge: true), "charge");
                TestRunner.Equal("carried-past-fallen-target", Origin(carried: true, dispatched: true), "carry");
                TestRunner.Equal("carried-past-fallen-target", Origin(carried: true, charge: true), "a charge whose target fell");
                TestRunner.Equal("party-brain", Origin(automatic: true, dispatched: true), "automatic");
            });
        }
    }
}
