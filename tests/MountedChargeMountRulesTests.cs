using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    internal static class MountedChargeMountRulesTests
    {
        public static void Register(TestRunner runner)
        {
            runner.Run("only a mount with its own Pounce can make a full attack against the charged enemy", () =>
            {
                TestRunner.Equal(true, MountedChargeMountRules.CanPounce(true, true, true, false), "Pounce on the mount");
                TestRunner.Equal(false, MountedChargeMountRules.CanPounce(true, true, false, false), "no Pounce on the mount");
                TestRunner.Equal(false, MountedChargeMountRules.CanPounce(false, true, true, false), "the rider uses its own rules");
                TestRunner.Equal(false, MountedChargeMountRules.CanPounce(true, false, true, false), "the rider felled the original enemy");
                TestRunner.Equal(false, MountedChargeMountRules.CanPounce(true, true, true, true), "the mount is staggered");
            });
            runner.Run("a Pounce ignores its own travel on a turn only, and never a lost move action", () =>
            {
                TestRunner.Equal(true, MountedChargeMountRules.IgnoresTravel(true, false), "on a turn");
                TestRunner.Equal(false, MountedChargeMountRules.IgnoresTravel(true, true), "on a turn without a move action");
                TestRunner.Equal(false, MountedChargeMountRules.IgnoresTravel(false, false), "in real time native decides");
                TestRunner.Equal(false, MountedChargeMountRules.IgnoresTravel(false, true), "in real time native decides");
            });
            runner.Run("the mount charges on the first blow and on the rest of its Pounce against that enemy", () =>
            {
                TestRunner.Equal(true, MountedChargeMountRules.Charges(true, true, false, false), "ordinary charge");
                TestRunner.Equal(false, MountedChargeMountRules.Charges(false, true, false, false), "rider");
                TestRunner.Equal(false, MountedChargeMountRules.Charges(true, false, false, false), "carried attack");
                TestRunner.Equal(false, MountedChargeMountRules.Charges(true, true, true, false), "later blow without Pounce");
                TestRunner.Equal(true, MountedChargeMountRules.Charges(true, true, false, true), "first blow of Pounce");
                TestRunner.Equal(true, MountedChargeMountRules.Charges(true, true, true, true), "later blow of Pounce");
                TestRunner.Equal(false, MountedChargeMountRules.Charges(true, false, true, true), "another enemy");
                TestRunner.Equal(false, MountedChargeMountRules.Charges(false, true, true, true), "another actor");
            });
            runner.Run("each charge roll gets +2 once and reactions get nothing", () =>
            {
                TestRunner.Equal(2, MountedChargeMountRules.Attack(true, false, false, false), "the strike");
                TestRunner.Equal(0, MountedChargeMountRules.Attack(false, false, false, false), "an ordinary attack");
                TestRunner.Equal(0, MountedChargeMountRules.Attack(true, true, false, false), "an attack of opportunity");
                TestRunner.Equal(0, MountedChargeMountRules.Attack(true, false, true, false), "a mount that holds the game's own charge effect");
                TestRunner.Equal(0, MountedChargeMountRules.Attack(true, false, false, true), "a second time in one roll");
            });
            runner.Run("the mount's own Powerful Charge counts at the first blow of its charge", () =>
            {
                TestRunner.Equal(true, MountedChargeMountRules.UsesPowerfulCharge(true, true, false, false), "the first blow");
                TestRunner.Equal(false, MountedChargeMountRules.UsesPowerfulCharge(true, false, false, false), "a later blow of Pounce");
                TestRunner.Equal(false, MountedChargeMountRules.UsesPowerfulCharge(false, true, false, false), "an ordinary attack");
                TestRunner.Equal(false, MountedChargeMountRules.UsesPowerfulCharge(true, true, true, false), "an attack of opportunity");
                TestRunner.Equal(false, MountedChargeMountRules.UsesPowerfulCharge(true, true, false, true), "a mount that has it from the game's own effect");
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
