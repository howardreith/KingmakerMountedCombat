using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // Mounted ranged provocation (owner report 2026-12-09). Native asks only the shooter's own EngagedBy set for the attacks of
    // opportunity a ranged roll provokes; an enemy that closed on a mounted pair threatens the mount's body and is missing from the
    // rider's set. The policy holds the rules of who holds a rider at the pair's body (native's own engagement rule, one term widened)
    // and of what native is given to ask. The connected behavior (native's queue, refresh, tick, eligibility, reaction spend and
    // attack) is in the attack-path harness.
    internal static class MountedRangedProvocationPolicyTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Run("ranged provocation: only native's own ranged weapon queueing of the exact rider of a mounted pair is recorded, and only by a wholly bound seam", AppliesOnlyToTheMountedRider);
            runner.Run("ranged provocation: a record or a body is used only for the mount, pair owner and generation it was made for", BelongsToItsPair);
            runner.Run("ranged provocation: seated means configured, no scene placement held, and still where the synchronizer last wrote the rider", SeatedIsTheSynchronizersReading);
            runner.Run("ranged provocation: a unit is admitted as native admits (remembered conscious enemy that engages) and kept as native keeps (while it engages)", RefreshIsNativesRule);
            runner.Run("ranged provocation: a unit engages at the body only when the rider's own terms held and native registers it against the mount", EngagesAtBodyIsNativesRegistrationOfTheMount);
            runner.Run("ranged provocation: the body adds only a unit native registers against the mount, that the mount's collection has, and that native does not register against the rider", AddedOnlyOnTheGamesEvidence);
            runner.Run("ranged provocation: a unit native refused to take against the rider does not engage it at the body", RefusedRiderAdmissionHoldsNobody);
        }

        private static void AppliesOnlyToTheMountedRider()
        {
            TestRunner.True(MountedRangedProvocationPolicy.Applies(true, true, true, true, true), "The mounted rider's native ranged weapon roll was not recorded.");
            TestRunner.True(!MountedRangedProvocationPolicy.Applies(false, true, true, true, true), "A seam that is not wholly bound recorded a roll.");
            TestRunner.True(!MountedRangedProvocationPolicy.Applies(true, false, true, true, true), "A provocation native did not queue from a ranged weapon roll was recorded.");
            TestRunner.True(!MountedRangedProvocationPolicy.Applies(true, true, false, true, true), "An unmounted unit was recorded.");
            TestRunner.True(!MountedRangedProvocationPolicy.Applies(true, true, true, false, true), "A unit that is not the pair's exact rider was recorded.");
            TestRunner.True(!MountedRangedProvocationPolicy.Applies(true, true, true, true, false), "A rider whose mount has no combat state was recorded.");
        }

        private static void BelongsToItsPair()
        {
            TestRunner.True(MountedRangedProvocationPolicy.SamePair(true, true, 7, 7), "The pair it was made for was refused.");
            TestRunner.True(!MountedRangedProvocationPolicy.SamePair(false, true, 7, 7), "It followed the rider onto another mount.");
            TestRunner.True(!MountedRangedProvocationPolicy.SamePair(true, false, 7, 7), "It followed the rider to another pair owner with the same generation.");
            TestRunner.True(!MountedRangedProvocationPolicy.SamePair(true, true, 7, 8), "It followed the rider into a later pair generation (a remount).");
        }

        private static void SeatedIsTheSynchronizersReading()
        {
            TestRunner.True(MountedRangedProvocationPolicy.RiderSeated(true, false, true, 0f), "A rider where the synchronizer wrote it was not seated.");
            TestRunner.True(MountedRangedProvocationPolicy.RiderSeated(true, false, true, MountedRangedProvocationPolicy.SeatedResidualMetres),
                "A rider within the synchronizer's residual of its last write was not seated.");
            TestRunner.True(!MountedRangedProvocationPolicy.RiderSeated(true, false, true, MountedRangedProvocationPolicy.SeatedResidualMetres + 0.01f),
                "A rider something else moved was seated.");
            TestRunner.True(!MountedRangedProvocationPolicy.RiderSeated(true, true, true, 0f), "A rider whose scene placement is held was seated.");
            TestRunner.True(!MountedRangedProvocationPolicy.RiderSeated(true, false, false, 0f), "A rider the synchronizer never wrote was seated.");
            TestRunner.True(!MountedRangedProvocationPolicy.RiderSeated(false, false, true, 0f), "A rider whose synchronizer is not configured was seated.");
            TestRunner.True(!MountedRangedProvocationPolicy.RiderSeated(true, false, true, float.NaN), "An unreadable distance was seated.");
        }

        private static void RefreshIsNativesRule()
        {
            // Not held: native's own hold admits; otherwise a remembered conscious enemy that engages at the body, and nothing less.
            TestRunner.Equal(MountedBodyHolderChange.Admit, MountedRangedProvocationPolicy.Refresh(false, true, false, false), "A unit native holds engaged was not admitted.");
            TestRunner.Equal(MountedBodyHolderChange.Admit, MountedRangedProvocationPolicy.Refresh(false, false, true, true), "A remembered enemy engaging at the body was not admitted.");
            TestRunner.Equal(MountedBodyHolderChange.None, MountedRangedProvocationPolicy.Refresh(false, false, false, true),
                "A unit that does not remember the conscious rider as an enemy was admitted because it stands at the body.");
            TestRunner.Equal(MountedBodyHolderChange.None, MountedRangedProvocationPolicy.Refresh(false, false, true, false), "A remembered enemy out of the body's reach was admitted.");
            // Held: kept while it engages (natively or at the body), whatever it remembers; released when it engages by neither.
            TestRunner.Equal(MountedBodyHolderChange.Keep, MountedRangedProvocationPolicy.Refresh(true, false, false, true),
                "A holder that forgot the rider and still engages at the body was released (native keeps a holder while it engages).");
            TestRunner.Equal(MountedBodyHolderChange.Keep, MountedRangedProvocationPolicy.Refresh(true, true, false, false), "A holder native still holds was released.");
            TestRunner.Equal(MountedBodyHolderChange.Release, MountedRangedProvocationPolicy.Refresh(true, false, true, false), "A holder that engages by neither reading was kept.");
        }

        private static void EngagesAtBodyIsNativesRegistrationOfTheMount()
        {
            TestRunner.True(MountedRangedProvocationPolicy.EngagesAtBody(true, true), "A unit that sees the seated rider and that native registers against the mount does not engage at the body.");
            TestRunner.True(!MountedRangedProvocationPolicy.EngagesAtBody(true, false),
                "A unit native does not register against the mount engages at the body (native's admission was refused, or the Horse is out of its reach or sight).");
            TestRunner.True(!MountedRangedProvocationPolicy.EngagesAtBody(false, true), "A unit that cannot see the rider, or a rider off its saddle, was threatened at the body.");
        }

        private static void AddedOnlyOnTheGamesEvidence()
        {
            TestRunner.True(MountedRangedProvocationPolicy.AddedByBody(true, true, true, false), "An enemy at the body's edge that the mount's collection has was not added.");
            TestRunner.True(!MountedRangedProvocationPolicy.AddedByBody(false, true, true, false), "A unit that does not hold the rider at the body was added.");
            TestRunner.True(!MountedRangedProvocationPolicy.AddedByBody(true, false, true, false), "A unit native no longer registers against the mount was added.");
            TestRunner.True(!MountedRangedProvocationPolicy.AddedByBody(true, true, false, false), "A unit the mount's own collection leaves out (another mod's ally filter) was added.");
            TestRunner.True(!MountedRangedProvocationPolicy.AddedByBody(true, true, true, true),
                "A unit native registers against the rider and that the rider's own collection leaves out was added back.");
        }

        private static void RefusedRiderAdmissionHoldsNobody()
        {
            TestRunner.True(MountedRangedProvocationPolicy.RiderAdmissionRefused(true, false),
                "Native's admission of the rider was due and native does not register the unit against the rider: not seen as refused.");
            TestRunner.True(!MountedRangedProvocationPolicy.RiderAdmissionRefused(true, true), "A unit native took against the rider was seen as refused.");
            TestRunner.True(!MountedRangedProvocationPolicy.RiderAdmissionRefused(false, false),
                "A unit at the body's edge, for which no native admission of the rider is due, was seen as refused.");
            TestRunner.True(MountedRangedProvocationPolicy.RefusalStands(false, true),
                "A refusal did not stand while native kept the unit against the mount and not against the rider.");
            TestRunner.True(!MountedRangedProvocationPolicy.RefusalStands(true, true), "A refusal stood for a unit native took against the rider.");
            TestRunner.True(!MountedRangedProvocationPolicy.RefusalStands(false, false),
                "A refusal stood after native had ended the unit's registration against the mount.");
            TestRunner.True(!MountedRangedProvocationPolicy.RefusalStands(true, false), "A refusal stood for a unit native holds against the rider alone.");
        }
    }
}
