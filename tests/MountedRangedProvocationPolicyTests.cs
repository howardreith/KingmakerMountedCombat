using System;
using System.Collections.Generic;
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
            runner.Run("ranged provocation: native is given the holders in the order they are kept, each once", AskedInHoldingOrder);
            runner.Run("ranged provocation: a holder native's collection lacks is asked only while it holds the rider at the body", OnlyBodyHoldersAreAdded);
            runner.Run("ranged provocation: every unit of native's own collection is always asked, and the pair's own actors are never added", NativeUnitsAlwaysAskedPairNeverAdded);
            runner.Run("ranged provocation: nothing held adds nothing", NothingHeldAddsNothing);
            runner.Run("ranged provocation: a holder is admitted as an enemy by native's collection or by remembering the rider as an enemy while it holds it, never by native's registration alone", AdmittedAsAnEnemyByNativesEvidence);
            runner.Run("ranged provocation: the body's terms are read only for a unit that remembers the rider as an enemy, or was admitted as one and is still registered by native", BodyTermsNeedAnEnemy);
            runner.Run("ranged provocation: a unit whose native admission was refused holds nobody at the body", VetoedAdmissionHoldsNobody);
            runner.Run("ranged provocation holder order: places are taken and freed as a dictionary takes and frees them", OrderIsADictionarys);
            runner.Run("ranged provocation holder order: a holder native newly took goes where native walks it, and no freed place is discarded", OrderFollowsNativeWithoutDiscardingPlaces);
            runner.Run("ranged provocation: a unit the game's own collections leave out is never added", LeftOutByTheGamesCollections);
        }

        private sealed class Unit
        {
            internal Unit(string id) { Id = id; }

            internal string Id { get; }

            // Value-equal units must still be told apart: native collections are keyed by the unit object.
            public override bool Equals(object other) => other is Unit;

            public override int GetHashCode() => 1;
        }

        private static string Ids(IEnumerable<Unit> units)
        {
            var ids = new List<string>();
            foreach (var unit in units) ids.Add(unit.Id);
            return string.Join(",", ids.ToArray());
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

        private static void AdmittedAsAnEnemyByNativesEvidence()
        {
            TestRunner.True(MountedRangedProvocationPolicy.AdmittedAsEnemy(false, true, false, false, false), "A unit of native's own collection was not admitted as an enemy.");
            TestRunner.True(MountedRangedProvocationPolicy.AdmittedAsEnemy(false, false, true, true, false), "A unit that remembers the rider as an enemy and that native holds was not admitted.");
            TestRunner.True(MountedRangedProvocationPolicy.AdmittedAsEnemy(false, false, true, false, true), "A unit that remembers the rider as an enemy and engages at the body was not admitted.");
            TestRunner.True(MountedRangedProvocationPolicy.AdmittedAsEnemy(true, false, false, false, false), "An admitted holder lost its admission by forgetting the rider (native keeps a holder while it engages).");
            TestRunner.True(!MountedRangedProvocationPolicy.AdmittedAsEnemy(false, false, false, true, true),
                "A unit native merely registers (another mod's ally, absent from native's collection, not remembering the rider as an enemy) was admitted as an enemy.");
            TestRunner.True(!MountedRangedProvocationPolicy.AdmittedAsEnemy(false, false, true, false, false), "A remembered enemy that holds the rider by neither reading was admitted.");
        }

        private static void BodyTermsNeedAnEnemy()
        {
            TestRunner.True(MountedRangedProvocationPolicy.ReadsBodyTerms(true, false, false), "A unit that remembers the conscious rider as an enemy was not read at the body.");
            TestRunner.True(MountedRangedProvocationPolicy.ReadsBodyTerms(false, true, true),
                "An admitted holder that forgot the rider and that native still registers against the pair was not read at the body.");
            TestRunner.True(!MountedRangedProvocationPolicy.ReadsBodyTerms(false, true, false),
                "An admitted holder that forgot the rider and that native registers against neither actor was read at the body (nothing native holds it).");
            TestRunner.True(!MountedRangedProvocationPolicy.ReadsBodyTerms(false, false, true), "A unit native merely registers was read at the body.");
        }

        private static void VetoedAdmissionHoldsNobody()
        {
            TestRunner.True(MountedRangedProvocationPolicy.EngagementVetoed(true, false, false, false), "Native's admission of the rider was due and native does not register the unit: not seen as refused.");
            TestRunner.True(MountedRangedProvocationPolicy.EngagementVetoed(false, false, true, false), "Native's admission of the mount was due and native does not register the unit: not seen as refused.");
            TestRunner.True(!MountedRangedProvocationPolicy.EngagementVetoed(true, true, true, true), "An ordinary enemy native registers against both actors was seen as refused.");
            TestRunner.True(!MountedRangedProvocationPolicy.EngagementVetoed(false, false, true, true), "An enemy at the body's edge that native registers against the mount was seen as refused.");
            TestRunner.True(!MountedRangedProvocationPolicy.EngagementVetoed(false, false, false, false),
                "A unit for which no native admission was due (the Horse out of its sight under a visible rider) was seen as refused.");
        }

        private static string Order(MountedHolderOrder<Unit> order) => Ids(order.InOrder());

        private static void OrderIsADictionarys()
        {
            Unit a = new Unit("a"), b = new Unit("b"), c = new Unit("c"), d = new Unit("d"), e = new Unit("e");
            var order = new MountedHolderOrder<Unit>();
            var native = new Dictionary<Unit, int>(new ByReference());
            Action<Unit> take = unit => { order.Take(unit); native.Add(unit, 0); };
            Action<Unit> leave = unit => { order.Leave(unit); native.Remove(unit); };
            take(a); take(b); take(c);
            TestRunner.Equal("a,b,c", Order(order), "Holders were not walked in the order they came.");
            leave(a); leave(b);
            take(d);
            take(e);
            TestRunner.Equal(Ids(native.Keys), Order(order), "Freed places were not given out as a dictionary gives them (the most recently freed first).");
            TestRunner.Equal("e,d,c", Order(order), "The dictionary's own order for that history is not e,d,c.");
            order.Take(d);
            TestRunner.Equal(3, order.Count, "A holder was taken twice.");
            order.Clear(); native.Clear();
            take(b); take(a);
            TestRunner.Equal(Ids(native.Keys), Order(order), "After a clear the places did not start again.");
        }

        private static void OrderFollowsNativeWithoutDiscardingPlaces()
        {
            Unit a = new Unit("a"), b = new Unit("b"), c = new Unit("c"), e = new Unit("e"), body = new Unit("body");
            // Native had [free, b, c] when the holders were first read: they are read as b, c.
            var order = new MountedHolderOrder<Unit>();
            order.Follow(new List<Unit> { b, c }, null);
            TestRunner.Equal("b,c", Order(order), "The holders did not start from native's collection in native's order.");
            // Native takes a into the place it had freed before: native walks a, b, c, and so do the holders (a place is made).
            order.Place(a, new List<Unit> { a, b, c });
            TestRunner.Equal("a,b,c", Order(order), "A holder native newly took was not put where native walks it.");
            // b leaves: its place is freed, witnessed. A unit held at the body only then takes it, as native's next holder would.
            order.Leave(b);
            order.Take(e);
            TestRunner.Equal("a,e,c", Order(order), "A place freed while the holders were watched was discarded.");
            // Following native's collection again changes nothing that agrees with it, keeps a holder that stays for another
            // reason, and lets a holder go that native no longer has.
            order.Follow(new List<Unit> { a, c }, unit => ReferenceEquals(unit, e));
            TestRunner.Equal("a,e,c", Order(order), "Following native's collection moved or dropped a holder that stays.");
            order.Follow(new List<Unit> { a, c }, null);
            TestRunner.Equal("a,c", Order(order), "A holder native no longer has, and that does not stay, was kept.");
            order.Take(body);
            TestRunner.Equal("a,body,c", Order(order), "The place freed by following native was not the next one given out.");
            // The holders native has, found in another order than native's, are exchanged among the places they hold; the holder
            // native does not have keeps its place.
            order.Follow(new List<Unit> { c, a }, unit => ReferenceEquals(unit, body));
            TestRunner.Equal("c,body,a", Order(order), "Holders in another order than native's were not put in native's order in their own places.");
            // A holder native took last, with no place freed: a new place at the end.
            var last = new MountedHolderOrder<Unit>();
            last.Take(a);
            last.Place(b, new List<Unit> { a, b });
            TestRunner.Equal("a,b", Order(last), "A holder native walks last was not given a new place at the end.");
            // A unit native's collection does not have takes the next place.
            last.Place(c, new List<Unit> { a, b });
            TestRunner.Equal("a,b,c", Order(last), "A unit native registers and leaves out of its collection was not given the next place.");
        }

        private sealed class ByReference : IEqualityComparer<Unit>
        {
            public bool Equals(Unit left, Unit right) => ReferenceEquals(left, right);

            public int GetHashCode(Unit unit) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(unit);
        }

        private static void LeftOutByTheGamesCollections()
        {
            TestRunner.True(MountedRangedProvocationPolicy.LeftOutByNative(true, false, false),
                "A unit native registers for the rider and that the rider's collection lacks was not treated as left out.");
            TestRunner.True(MountedRangedProvocationPolicy.LeftOutByNative(false, true, false),
                "A unit native registers for the mount and that the mount's collection lacks was not treated as left out.");
            TestRunner.True(!MountedRangedProvocationPolicy.LeftOutByNative(false, true, true), "An enemy at the body's edge that the mount's collection has was treated as left out.");
            TestRunner.True(!MountedRangedProvocationPolicy.LeftOutByNative(false, false, false), "A unit native registers for neither actor was treated as left out.");
        }

        private static void AskedInHoldingOrder()
        {
            var rider = new Unit("rider"); var mount = new Unit("mount");
            var a = new Unit("a"); var b = new Unit("b"); var c = new Unit("c");
            var added = new List<Unit>();
            // a and b are native's own (native's narrower collection lists them b, a); c holds at the body. The holders are kept
            // a, b, c: that is the order asked, each unit as itself.
            var asked = MountedRangedProvocationPolicy.Asked(new[] { a, b, c }, unit => ReferenceEquals(unit, c), new[] { b, a }, rider, mount, added);
            TestRunner.Equal("a,b,c", Ids(asked), "The holders were not asked in the order they are kept.");
            TestRunner.Equal("c", Ids(added), "The unit native's collection lacks was not reported as added.");
            // c is kept between native's two units: it is asked between them.
            added.Clear();
            asked = MountedRangedProvocationPolicy.Asked(new[] { a, c, b }, unit => ReferenceEquals(unit, c), new[] { b, a }, rider, mount, added);
            TestRunner.Equal("a,c,b", Ids(asked), "The body's holder was not asked at its own place among the holders.");
            // The same unit offered twice is asked once.
            added.Clear();
            asked = MountedRangedProvocationPolicy.Asked(new[] { c, a, c, a }, unit => true, new[] { a }, rider, mount, added);
            TestRunner.Equal("c,a", Ids(asked), "A unit was asked twice.");
            TestRunner.Equal("c", Ids(added), "A unit was added twice.");
        }

        private static void OnlyBodyHoldersAreAdded()
        {
            var rider = new Unit("rider"); var mount = new Unit("mount");
            var nativeOnly = new Unit("native-only"); var body = new Unit("body"); var lapsed = new Unit("lapsed");
            var added = new List<Unit>();
            // lapsed was native's own holder and native no longer lists it; it does not hold at the body: it is not asked.
            var asked = MountedRangedProvocationPolicy.Asked(new[] { lapsed, nativeOnly, body }, unit => ReferenceEquals(unit, body), new[] { nativeOnly }, rider, mount, added);
            TestRunner.Equal("native-only,body", Ids(asked), "A holder that neither native lists nor holds at the body was asked, or a body holder was not.");
            TestRunner.Equal("body", Ids(added), "The added units are not exactly the body's.");
            added.Clear();
            asked = MountedRangedProvocationPolicy.Asked(new[] { body }, null, new[] { nativeOnly }, rider, mount, added);
            TestRunner.Equal("native-only", Ids(asked), "Without a reading of the body, a unit native's collection lacks was asked.");
        }

        private static void NativeUnitsAlwaysAskedPairNeverAdded()
        {
            var rider = new Unit("rider"); var mount = new Unit("mount");
            var known = new Unit("known"); var unknown = new Unit("unknown"); var body = new Unit("body");
            var added = new List<Unit>();
            // unknown is in native's collection and not among the holders: it is still asked, after them.
            var asked = MountedRangedProvocationPolicy.Asked(new[] { body, rider, mount, null, known }, unit => true, new[] { unknown, known }, rider, mount, added);
            TestRunner.Equal("body,known,unknown", Ids(asked), "A unit of native's collection was dropped, or one of the pair's own actors was added.");
            TestRunner.Equal("body", Ids(added), "The pair's own actors or a null were added.");
            TestRunner.True(asked.Count == 3 && ReferenceEquals(asked[0], body) && ReferenceEquals(asked[1], known) && ReferenceEquals(asked[2], unknown),
                "Units that compare equal were not told apart by identity.");
        }

        private static void NothingHeldAddsNothing()
        {
            var rider = new Unit("rider"); var mount = new Unit("mount"); var own = new Unit("own");
            var added = new List<Unit>();
            var asked = MountedRangedProvocationPolicy.Asked(null, unit => true, new[] { own }, rider, mount, added);
            TestRunner.Equal("own", Ids(asked), "Native's own collection was not returned when nothing is held.");
            TestRunner.True(added.Count == 0, "Something was added with no holders.");
            asked = MountedRangedProvocationPolicy.Asked(new Unit[0], unit => true, null, rider, mount, null);
            TestRunner.True(asked.Count == 0, "Something was asked with no holders and no native collection.");
        }
    }
}
