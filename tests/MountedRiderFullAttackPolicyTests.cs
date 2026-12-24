using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // The tabletop rule for a mounted melee rider: a full attack only when the mount has moved no farther than a five-foot step.
    internal static class MountedRiderFullAttackPolicyTests
    {
        private const float Step = 2.286f;

        public static void Register(TestRunner runner)
        {
            runner.Run("Rider full attack: the mount's travel in the turn decides, up to the game's five-foot step", Travel);
            runner.Run("Rider full attack: the pair's travel to strike is measured from the mount's size", PairTravel);
            runner.Run("Rider full attack: the cursor counts travel made and travel needed", Cursor);
            runner.Run("Rider full attack: the player's right-click choice stands", Manual);
        }

        private static void Travel()
        {
            TestRunner.True(MountedRiderFullAttackPolicy.TravelAllowsFullAttack(0f, Step), "A standing pair lost its full attack.");
            TestRunner.True(MountedRiderFullAttackPolicy.TravelAllowsFullAttack(Step, Step), "A whole step refused the full attack.");
            TestRunner.True(MountedRiderFullAttackPolicy.TravelAllowsFullAttack(Step + 0.24f, Step), "An arrival within the path's tolerance refused it.");
            TestRunner.True(!MountedRiderFullAttackPolicy.TravelAllowsFullAttack(Step + 0.3f, Step), "Travel beyond a step kept the full attack.");
            TestRunner.True(!MountedRiderFullAttackPolicy.TravelAllowsFullAttack(float.NaN, Step), "Unknown travel granted a full attack.");
            TestRunner.True(MountedRiderFullAttackPolicy.TravelledMetres(1f, 0.5f, 0.5f, 8f, 0f) == 1f, "Observed movement was counted by its time.");
            TestRunner.True(MountedRiderFullAttackPolicy.TravelledMetres(1f, 1f, 0.5f, 8f, 0f) == 5f, "Unobserved time was not counted.");
            TestRunner.True(MountedRiderFullAttackPolicy.TravelledMetres(0f, 0f, 0f, 8f, 2f) == 2f, "A step was not counted.");
            TestRunner.True(MountedRiderFullAttackPolicy.TravelledMetres(1f, 0.2f, 0.5f, 8f, 0f) == 1f, "Observed time beyond the record reduced the travel.");
        }

        private static void PairTravel()
        {
            // The report: rider radius 2.5096 m, pair radius 2.9096 m.
            TestRunner.True(MountedRiderFullAttackPolicy.PairTravelMetres(0.2f, 2.7f, 2.5096f, 0.5f, 0.9f) == 0f, "An enemy in the pair's reach needed travel.");
            Near(MountedRiderFullAttackPolicy.PairTravelMetres(1.4904f, 4f, 2.5096f, 0.5f, 0.9f), 1.0904f, "The pair's straight approach");
            Near(MountedRiderFullAttackPolicy.PairTravelMetres(5f, 4f, 2.5096f, 0.5f, 0.9f), 4.6f, "A detour stays a detour");
            Near(MountedRiderFullAttackPolicy.PairTravelMetres(1f, 2f, 2.5096f, 0.5f, 0.9f), 1f, "A path around an obstacle to sight");
            Near(MountedRiderFullAttackPolicy.PairTravelMetres(0f, 2.4f, 2.5f, 0.5f, 0.3f), 0.1f, "A smaller mount's shorter reach");
        }

        private static void Cursor()
        {
            TestRunner.True(MountedRiderFullAttackPolicy.CursorPathMetres(0f, 0f, Step) == 0f, "A standing pair.");
            TestRunner.True(MountedRiderFullAttackPolicy.CursorPathMetres(Step + 0.05f, 0f, Step) == 0f, "A finished step beside the enemy.");
            TestRunner.True(MountedRiderFullAttackPolicy.CursorPathMetres(6f, 0f, Step) == 6f, "A separate move before the attack was forgotten.");
            TestRunner.True(MountedRiderFullAttackPolicy.CursorPathMetres(0f, 2f, Step) == 2f, "A step to the enemy.");
            TestRunner.True(MountedRiderFullAttackPolicy.CursorPathMetres(1.5f, 1.5f, Step) == 3f, "Two short moves add up.");
            TestRunner.True(MountedRiderFullAttackPolicy.CursorPathMetres(0f, 9f, Step) == 9f, "A long approach.");
        }

        private static void Manual()
        {
            Mode(false, true, false, 9f, MountedRiderFullAttackPolicy.ManualMode.Keep, "Native owns an unchanged cursor.");
            Mode(true, true, false, 9f, MountedRiderFullAttackPolicy.ManualMode.SuspendFull, "A chosen full attack beyond a step.");
            Mode(true, true, false, 1f, MountedRiderFullAttackPolicy.ManualMode.Keep, "A chosen full attack within a step.");
            Mode(true, false, true, 1f, MountedRiderFullAttackPolicy.ManualMode.ResumeFull, "The choice returns with a nearer enemy.");
            Mode(true, false, true, 9f, MountedRiderFullAttackPolicy.ManualMode.Keep, "The choice waits.");
            Mode(true, false, false, 0f, MountedRiderFullAttackPolicy.ManualMode.Keep, "A chosen single attack was replaced.");
        }

        private static void Mode(bool manual, bool full, bool suspended, float path, MountedRiderFullAttackPolicy.ManualMode expected, string label) =>
            TestRunner.True(MountedRiderFullAttackPolicy.ResolveManual(manual, full, suspended, path, Step) == expected, label);
        private static void Near(float actual, float expected, string label) =>
            TestRunner.True(System.Math.Abs(actual - expected) < 0.001f, label + ": " + actual);
    }
}
