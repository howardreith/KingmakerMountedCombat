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
            runner.Run("Rider full attack: the mount steps up when native's whole path fits in its step", StepUp);
            runner.Run("Rider full attack: a way longer than the rest of the step is not stepped", Way);
            runner.Run("Rider full attack: a click without a native choice gets the default attack", Default);
        }

        private static void Travel()
        {
            TestRunner.True(Allows(0f, 0f), "A standing pair lost its full attack.");
            TestRunner.True(Allows(Step, 0f), "A whole step refused the full attack.");
            TestRunner.True(Allows(Step + 0.24f, 0.1f), "An arrival slightly inside reach refused it.");
            TestRunner.True(!Allows(Step + 0.3f, 0.1f), "Travel beyond a step kept the full attack.");
            TestRunner.True(Allows(Step + 0.39f, 0.4f) && !Allows(Step + 0.45f, 0.4f), "A longer last tick is allowed for, and no more.");
            TestRunner.True(!Allows(Step + 0.6f, 2f), "The allowance has no limit.");
            TestRunner.True(!Allows(float.NaN, 0f) && Allows(0f, float.NaN), "Unknown travel granted, or an unknown tick refused, a full attack.");
            TestRunner.True(MountedRiderFullAttackPolicy.TravelledMetres(1f, 0f, float.NaN, 0f) == 1f, "Observed movement needed the speed.");
            TestRunner.True(MountedRiderFullAttackPolicy.TravelledMetres(1f, 0.5f, 8f, 0f) == 5f, "Unobserved time was not counted.");
            TestRunner.True(MountedRiderFullAttackPolicy.TravelledMetres(1f, -0.3f, 8f, 2f) == 3f, "The step was not counted, or time was given back.");
        }

        private static bool Allows(float travelled, float lastTick) => MountedRiderFullAttackPolicy.TravelAllowsFullAttack(travelled, lastTick, Step);

        private static void PairTravel()
        {
            // The report: rider radius 2.5096 m, pair radius 2.9096 m.
            TestRunner.True(MountedRiderFullAttackPolicy.PairTravelMetres(0.2f, 2.7f, 2.5096f, 0.5f, 0.9f) == 0f, "An enemy in the pair's reach needed travel.");
            Near(MountedRiderFullAttackPolicy.PairTravelMetres(1.4904f, 4f, 2.5096f, 0.5f, 0.9f), 1.0904f, "The pair's straight approach");
            Near(MountedRiderFullAttackPolicy.PairTravelMetres(5f, 4f, 2.5096f, 0.5f, 0.9f), 4.6f, "A detour stays a detour");
            Near(MountedRiderFullAttackPolicy.PairTravelMetres(1f, 2f, 2.5096f, 0.5f, 0.9f), 1f, "A path around an obstacle to sight");
            Near(MountedRiderFullAttackPolicy.PairTravelMetres(0f, 2.4f, 2.5f, 0.5f, 0.3f), 0.1f, "A smaller mount's shorter reach");
        }

        private static void Way()
        {
            bool arrives;
            Near(MountedRiderFullAttackPolicy.MetresToDisc(4f, 0f, 4f, 0f, 2.9f, 4f, out arrives), 1.1f, "Straight ahead"); TestRunner.True(arrives, "It arrives.");
            Near(MountedRiderFullAttackPolicy.MetresToDisc(0f, 4f, 2f, 3f, 2.5f, 4f, out arrives), 1.5f, "Past the enemy at 2 m"); TestRunner.True(arrives, "It arrives there.");
            Near(MountedRiderFullAttackPolicy.MetresToDisc(0f, 1f, 2f, 3f, 2.5f, 1f, out arrives), 1f, "A leg that ends before"); TestRunner.True(!arrives, "It arrives too early.");
            Near(MountedRiderFullAttackPolicy.MetresToDisc(-4f, 0f, 4f, 0f, 2.9f, 4f, out arrives), 4f, "Away from the enemy"); TestRunner.True(!arrives, "It arrives walking away.");
            Near(MountedRiderFullAttackPolicy.MetresToDisc(1f, 0f, 2f, 0f, 2.9f, 1f, out arrives), 0f, "Already in reach"); TestRunner.True(arrives, "It is there.");
            Near(MountedRiderFullAttackPolicy.MetresToDisc(0f, 0f, 4f, 0f, 2.9f, 0f, out arrives), 0f, "A leg without length"); TestRunner.True(!arrives, "It arrives without moving.");
            TestRunner.True(!MountedRiderFullAttackPolicy.WayOutrunsStep(Step, Step) && MountedRiderFullAttackPolicy.WayOutrunsStep(Step + 0.001f, Step), "The end of the step is not the limit.");
            TestRunner.True(!MountedRiderFullAttackPolicy.WayOutrunsStep(float.NaN, Step), "An unknown way took the step away.");
            TestRunner.True(MountedRiderFullAttackPolicy.WayOutrunsStep(float.PositiveInfinity, Step), "A way that leads nowhere kept the step.");
        }

        private static void Cursor()
        {
            TestRunner.True(MountedRiderFullAttackPolicy.CursorPathMetres(0f, 0f, 0f, Step) == 0f, "A standing pair.");
            TestRunner.True(MountedRiderFullAttackPolicy.CursorPathMetres(Step + 0.05f, 0.1f, 0f, Step) == 0f, "A finished step beside the enemy.");
            TestRunner.True(MountedRiderFullAttackPolicy.CursorPathMetres(6f, 0.1f, 0f, Step) == 6f, "A separate move before the attack was forgotten.");
            TestRunner.True(MountedRiderFullAttackPolicy.CursorPathMetres(0f, 0f, 2f, Step) == 2f, "A step to the enemy.");
            TestRunner.True(MountedRiderFullAttackPolicy.CursorPathMetres(1.5f, 0.1f, 1.5f, Step) == 3f, "Two short moves add up.");
            TestRunner.True(MountedRiderFullAttackPolicy.CursorPathMetres(0f, 0f, 9f, Step) == 9f, "A long approach.");
        }

        private static void Manual()
        {
            TestRunner.True(!MountedRiderFullAttackPolicy.ChoseFull(false, 3, true, true), "Native owns an unchanged cursor.");
            TestRunner.True(MountedRiderFullAttackPolicy.ChoseFull(true, 3, true, false), "A chosen full attack was not remembered.");
            TestRunner.True(MountedRiderFullAttackPolicy.ChoseFull(true, -1, false, true), "The choice was lost with the pointer.");
            TestRunner.True(!MountedRiderFullAttackPolicy.ChoseFull(true, 4, false, true), "A later choice of a single attack was replaced.");
            TestRunner.True(!MountedRiderFullAttackPolicy.ChoseFull(true, -1, false, false), "A full attack nobody chose.");
        }

        private static void StepUp()
        {
            TestRunner.True(MountedRiderFullAttackPolicy.StepsUpToAttack(true, true, true, 0f, Step) && MountedRiderFullAttackPolicy.StepsUpToAttack(true, true, true, 2.2f, Step), "A short approach was no step.");
            TestRunner.True(!MountedRiderFullAttackPolicy.StepsUpToAttack(true, true, true, Step, Step), "A path cut off at the end of the step was one.");
            TestRunner.True(!MountedRiderFullAttackPolicy.StepsUpToAttack(true, true, false, 0.1f, Step), "A path that leads elsewhere was one.");
            TestRunner.True(!MountedRiderFullAttackPolicy.StepsUpToAttack(true, true, true, 1f, 0.9f), "More than what is left of the step was one.");
            TestRunner.True(!MountedRiderFullAttackPolicy.StepsUpToAttack(false, true, true, 1f, Step) && !MountedRiderFullAttackPolicy.StepsUpToAttack(true, false, true, 1f, Step), "A step nobody offers, or the mount does not have.");
            TestRunner.True(!MountedRiderFullAttackPolicy.StepsUpToAttack(true, true, true, float.NaN, Step) && !MountedRiderFullAttackPolicy.StepsUpToAttack(true, true, true, float.PositiveInfinity, Step), "An unknown path was a step.");
        }

        private static void Default()
        {
            TestRunner.True(MountedRiderFullAttackPolicy.DefaultIsFull(false, false, true, 2, Step, Step), "A click without a native choice lost the full attack.");
            TestRunner.True(!MountedRiderFullAttackPolicy.DefaultIsFull(true, false, true, 2, 0f, Step), "It replaced the player's choice.");
            TestRunner.True(!MountedRiderFullAttackPolicy.DefaultIsFull(false, true, true, 2, 0f, Step), "It replaced native's choice.");
            TestRunner.True(!MountedRiderFullAttackPolicy.DefaultIsFull(false, false, false, 2, 0f, Step) && !MountedRiderFullAttackPolicy.DefaultIsFull(false, false, true, 1, 0f, Step), "Without a full round, or with one attack by right.");
            TestRunner.True(!MountedRiderFullAttackPolicy.DefaultIsFull(false, false, true, 2, Step + 0.1f, Step) && !MountedRiderFullAttackPolicy.DefaultIsFull(false, false, true, 2, float.NaN, Step), "Beyond a step, or an unknown distance.");
        }

        private static void Near(float actual, float expected, string label) =>
            TestRunner.True(System.Math.Abs(actual - expected) < 0.001f, label + ": " + actual);
    }
}
