using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // Owner decision of 25 December 2026: the mount charges too, +2 to hit on its one strike and -2 to Armor Class while its rider's charge lasts.
    internal static class MountedChargeMountRulesTests
    {
        public static void Register(TestRunner runner)
        {
            runner.Run("only the mount's first blow at the charged enemy is its charge attack", () =>
            {
                TestRunner.Equal(true, MountedChargeMountRules.Charges(true, true, false), "the mount's strike of the charge");
                TestRunner.Equal(false, MountedChargeMountRules.Charges(false, true, false), "the rider's strike, which has its own");
                TestRunner.Equal(false, MountedChargeMountRules.Charges(true, false, false), "an ordinary attack, or one carried on to another enemy");
                TestRunner.Equal(false, MountedChargeMountRules.Charges(true, true, true), "a later blow");
            });
            runner.Run("the mount's charge strike gets +2 once, and nothing else of the mount does", () =>
            {
                TestRunner.Equal(2, MountedChargeMountRules.Attack(true, false, false, false), "the strike");
                TestRunner.Equal(0, MountedChargeMountRules.Attack(false, false, false, false), "an ordinary attack");
                TestRunner.Equal(0, MountedChargeMountRules.Attack(true, true, false, false), "an attack of opportunity");
                TestRunner.Equal(0, MountedChargeMountRules.Attack(true, false, true, false), "a mount that holds the game's own charge effect");
                TestRunner.Equal(0, MountedChargeMountRules.Attack(true, false, false, true), "a second time in one roll");
            });
            runner.Run("the mount's -2 to Armor Class lasts with its rider's charge effect and never doubles", () =>
            {
                TestRunner.Equal(-2, MountedChargeMountRules.Armor(true, true, false), "while the charge lasts");
                TestRunner.Equal(0, MountedChargeMountRules.Armor(true, false, false), "after it");
                TestRunner.Equal(0, MountedChargeMountRules.Armor(false, true, false), "a mount that did not charge");
                TestRunner.Equal(0, MountedChargeMountRules.Armor(true, true, true), "a mount with the penalty of the game's own effect");
            });
            runner.Run("a charge effect belongs to the mount of its own charge", () =>
            {
                TestRunner.Equal(true, MountedChargeMountRules.Carried(true, true, false, false), "its own mount, dismounted since or not");
                TestRunner.Equal(false, MountedChargeMountRules.Carried(true, false, true, true), "a charge on foot before mounting, or another mount taken since");
                TestRunner.Equal(true, MountedChargeMountRules.Carried(false, false, true, true), "from a save, made by a Mounted Charge");
                TestRunner.Equal(false, MountedChargeMountRules.Carried(false, false, false, true), "from a save, a charge on foot");
                TestRunner.Equal(false, MountedChargeMountRules.Carried(false, false, true, false), "from a save, nobody rides it");
            });
        }
    }
}
