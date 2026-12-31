using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // KI08B: a rider whose ride ended with a change of model is set down once, and only where the ride left them.
    internal static class LostSeatTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Run("lost seat: only the end of a ride by a change of model leaves the rider in the air", () =>
            {
                foreach (CleanupTrigger trigger in System.Enum.GetValues(typeof(CleanupTrigger)))
                    TestRunner.True(LostSeatPolicy.LeavesRiderInTheAir(trigger) == (trigger == CleanupTrigger.ViewReplaced || trigger == CleanupTrigger.ViewDetached), trigger.ToString());
            });
            runner.Run("lost seat: in ordinary play the rider is set down beside the mount, or where it stood", () =>
            {
                Is(LostSeatDecision.SetDownBesideMount);
                Is(LostSeatDecision.SetDownWhereMountStood, mountInGame: false);
                Is(LostSeatDecision.SetDownBesideMount, metres: LostSeatPolicy.SamePlaceMetres);
            });
            runner.Run("lost seat: a load, a scene or an unfinished cleanup is waited for", () =>
            {
                Is(LostSeatDecision.Wait, ordinary: false);
                Is(LostSeatDecision.Wait, released: false);
                // Where the rider is counts only once somebody may act on it.
                Is(LostSeatDecision.Wait, ordinary: false, metres: 9f);
            });
            runner.Run("lost seat: another world, a rider who is gone, moved or riding again is left alone, whatever else holds", () =>
            {
                foreach (var ordinary in new[] { true, false })
                {
                    Is(LostSeatDecision.Leave, world: false, ordinary: ordinary);
                    Is(LostSeatDecision.Leave, rider: false, ordinary: ordinary);
                    Is(LostSeatDecision.Leave, rides: true, ordinary: ordinary);
                    Is(LostSeatDecision.Leave, rides: true, released: false, ordinary: ordinary);
                }
                Is(LostSeatDecision.Leave, metres: 0.51f);
                Is(LostSeatDecision.Leave, metres: float.NaN);
                Is(LostSeatDecision.Leave, metres: float.PositiveInfinity, mountInGame: false);
            });
        }

        private static void Is(LostSeatDecision expected, bool world = true, bool rider = true, bool released = true, bool rides = false, float metres = 0f, bool ordinary = true,
            bool mountInGame = true)
        {
            var decision = LostSeatPolicy.Decide(world, rider, released, rides, metres, ordinary, mountInGame);
            TestRunner.True(decision == expected, "Decided " + decision + ", not " + expected + ".");
        }
    }
}
