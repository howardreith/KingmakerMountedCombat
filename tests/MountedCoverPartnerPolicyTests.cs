using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // Proper Flanking 2 compatibility (owner report 2026-12-11, Wolf Lair). The rule of which single cover contribution this mod
    // removes, and Proper Flanking's own readings of the mask that remains. Proper Flanking's real methods, with the rewrite bound
    // and unbound, are run by scripts/Test-ProperFlankingCoverCompatibility.ps1.
    internal static class MountedCoverPartnerPolicyTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Run("cover partner: only the mounted partner of the target or of the attacker loses its contribution", OnlyThePartnerIsRemoved);
            runner.Run("cover partner: Proper Flanking's flag values and its full, none and partial readings", ProperFlankingReadings);
            runner.Run("cover partner: Proper Flanking refuses a reaction on any non-zero mask, even one its armour-class check reads as none", RawMaskRefusesReactions);
            runner.Run("cover partner: a mask is described by its flags for the diagnostic trace", DescribesMasks);
        }

        private static void OnlyThePartnerIsRemoved()
        {
            const int partial = MountedCoverPartnerPolicy.High | MountedCoverPartnerPolicy.Center;
            TestRunner.True(MountedCoverPartnerPolicy.Contribution(MountedCoverPartnerPolicy.High, true, false) == MountedCoverPartnerPolicy.None,
                "The target's own mounted partner kept its contribution.");
            TestRunner.True(MountedCoverPartnerPolicy.Contribution(partial, false, true) == MountedCoverPartnerPolicy.None,
                "The attacker's own mounted partner kept its contribution.");
            TestRunner.True(MountedCoverPartnerPolicy.Contribution(partial, true, true) == MountedCoverPartnerPolicy.None,
                "A provider partnered with both lost nothing.");
            TestRunner.True(MountedCoverPartnerPolicy.Contribution(partial, false, false) == partial,
                "A creature outside the pair lost its cover.");
            TestRunner.True(MountedCoverPartnerPolicy.Contribution(MountedCoverPartnerPolicy.None, false, false) == MountedCoverPartnerPolicy.None,
                "No cover became cover.");
            TestRunner.True(!MountedCoverPartnerPolicy.ExcludesPartner(false, false) && MountedCoverPartnerPolicy.ExcludesPartner(true, false) &&
                MountedCoverPartnerPolicy.ExcludesPartner(false, true), "The exclusion does not follow the pair.");
        }

        private static void ProperFlankingReadings()
        {
            TestRunner.True(MountedCoverPartnerPolicy.Full == 14 && MountedCoverPartnerPolicy.NoCover == 17 && MountedCoverPartnerPolicy.High == 16 &&
                MountedCoverPartnerPolicy.Low == 1 && MountedCoverPartnerPolicy.Center == 8, "The flag values differ from Proper Flanking 1.2.3's.");
            TestRunner.True(MountedCoverPartnerPolicy.IsFull(MountedCoverPartnerPolicy.High | MountedCoverPartnerPolicy.Full) &&
                !MountedCoverPartnerPolicy.IsFull(MountedCoverPartnerPolicy.High | MountedCoverPartnerPolicy.Center), "Full is not Left, Right and Center together.");
            TestRunner.True(MountedCoverPartnerPolicy.IsNone(MountedCoverPartnerPolicy.None) && MountedCoverPartnerPolicy.IsNone(MountedCoverPartnerPolicy.High) &&
                MountedCoverPartnerPolicy.IsNone(MountedCoverPartnerPolicy.Low) && !MountedCoverPartnerPolicy.IsNone(MountedCoverPartnerPolicy.Center),
                "None is not \"no flag other than High and Low\".");
            TestRunner.True(MountedCoverPartnerPolicy.IsPartial(MountedCoverPartnerPolicy.High | MountedCoverPartnerPolicy.Left) &&
                !MountedCoverPartnerPolicy.IsPartial(MountedCoverPartnerPolicy.High) && !MountedCoverPartnerPolicy.IsPartial(MountedCoverPartnerPolicy.High | MountedCoverPartnerPolicy.Full),
                "Partial is not \"neither full nor none\".");
            TestRunner.True(MountedCoverPartnerPolicy.ArmourClassReading(30) == "full" && MountedCoverPartnerPolicy.ArmourClassReading(24) == "partial" &&
                MountedCoverPartnerPolicy.ArmourClassReading(16) == "none", "The armour-class reading is wrong.");
        }

        private static void RawMaskRefusesReactions()
        {
            TestRunner.True(MountedCoverPartnerPolicy.RefusesOpportunity(MountedCoverPartnerPolicy.High) && MountedCoverPartnerPolicy.IsNone(MountedCoverPartnerPolicy.High),
                "High alone must refuse a reaction while reading as no armour-class cover (Proper Flanking compares the raw mask with zero).");
            TestRunner.True(MountedCoverPartnerPolicy.RefusesOpportunity(MountedCoverPartnerPolicy.Low), "Low alone must refuse a reaction.");
            TestRunner.True(!MountedCoverPartnerPolicy.RefusesOpportunity(MountedCoverPartnerPolicy.None), "No cover refused a reaction.");
        }

        private static void DescribesMasks()
        {
            TestRunner.True(MountedCoverPartnerPolicy.Describe(0) == "None", "None is not described as None.");
            TestRunner.True(MountedCoverPartnerPolicy.Describe(16) == "High", "High is not described as High.");
            TestRunner.True(MountedCoverPartnerPolicy.Describe(30) == "High|Center|Left|Right", "Full high cover is not described by its flags.");
            TestRunner.True(MountedCoverPartnerPolicy.Describe(1 | 64) == "Low|0x40", "An unknown flag is not shown.");
        }
    }
}
