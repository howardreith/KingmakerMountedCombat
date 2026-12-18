using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // Cavalier Sprint 03A (charter C03A-1 to C03A-3): the pure Tactician rules, free of game types. The engine owns the standard and
    // swift actions, the daily resource and buff durations; these rules only decide counts, durations, eligibility and which share
    // bookkeeping step applies. L is the Cavalier class level.
    internal static class CavalierTacticianRules
    {
        internal const int MaximumLevel = 20;
        internal const int GreaterTacticianLevel = 9;
        internal const int MasterTacticianLevel = 17;
        internal const int ShareRangeFeet = 30;

        // C03A-1: one earned teamwork pick at 1, a second at 9 and a third at 17 (1, 2 and 3 in total).
        internal static readonly int[] SelectionLevels = { 1, GreaterTacticianLevel, MasterTacticianLevel };

        internal static int Clamp(int level) { return level < 0 ? 0 : (level > MaximumLevel ? MaximumLevel : level); }
        internal static int EarnedChoices(int level)
        {
            level = Clamp(level);
            var count = 0;
            foreach (var at in SelectionLevels) if (level >= at) count++;
            return count;
        }

        // C03A-2: one common pool of 1 + floor(L / 5) uses per day; none below level 1.
        internal static int DailyUses(int level) { return level < 1 ? 0 : 1 + Clamp(level) / 5; }
        // C03A-2: the share lasts 3 + floor(L / 2) rounds (3, 7, 11 and 13 at levels 1, 9, 17 and 20).
        internal static int DurationRounds(int level) { return level < 1 ? 0 : 3 + Clamp(level) / 2; }
        // C03A-2: a standard action through level 8, a swift action from level 9.
        internal static bool IsSwift(int level) { return Clamp(level) >= GreaterTacticianLevel; }
        // The native resource formula (BlueprintAbilityResource.GetMaxAmount, IncreasedByLevelStartPlusDivStep over the Cavalier class
        // alone): BaseValue + max(StartingIncrease + PerStepIncrease * (L - StartingLevel) / LevelStep, 0) once L >= StartingLevel.
        internal const int ResourceBaseValue = 1, ResourceStartingLevel = 5, ResourceStartingIncrease = 1, ResourcePerStepIncrease = 1, ResourceLevelStep = 5;

        internal static int NativeResourceAmount(int level)
        {
            var amount = ResourceBaseValue;
            if (ResourceStartingLevel <= level)
                amount += System.Math.Max(ResourceStartingIncrease + ResourcePerStepIncrease * (level - ResourceStartingLevel) / ResourceLevelStep, 0);
            return amount;
        }

        internal enum RecipientRefusal { None, Caster, Hostile, Unconscious, OutOfRange, CannotSee }

        // C03A-2: who receives one cast's share, decided once at activation. Kingmaker has no deafness condition, so "see and hear" is
        // the recipient being conscious, not blinded, able to perceive an invisible source, and having native line of sight; range is
        // the native inclusive footprint distance. Pets and allied companions are ordinary allies here.
        internal static RecipientRefusal Recipient(bool isCaster, bool isEnemy, bool conscious, bool withinRange, bool blind,
            bool sourceInvisibleToRecipient, bool lineOfSight)
        {
            if (isCaster) return RecipientRefusal.Caster;
            if (isEnemy) return RecipientRefusal.Hostile;
            if (!conscious) return RecipientRefusal.Unconscious;
            if (!withinRange) return RecipientRefusal.OutOfRange;
            if (blind || sourceInvisibleToRecipient || !lineOfSight) return RecipientRefusal.CannotSee;
            return RecipientRefusal.None;
        }

        // C03A-1: a variant is offered only for a feat earned through this line, and only while the caster still holds it.
        internal static bool MayShare(bool earnedThroughTactician, bool casterStillHasFeat) { return earnedThroughTactician && casterStillHasFeat; }
    }

    // C03A-3: who owns the teamwork fact a share grants. Teamwork feats have one rank and the engine's feature collection does not add a
    // rank to a fact the unit already holds, so a share must never adopt a fact it did not create. Exactly one active share holder
    // on a unit carries a created fact at a time; the fact is removed only when its carrier ends and no other holder remains, and an
    // independent owner (a permanent pick, another mod's grant) is never touched.
    internal static class CavalierTacticianOwnership
    {
        internal enum Release { Nothing, Transfer, Remove }

        // On activation: create the fact only when the recipient lacks it from every source.
        internal static bool CreateOnAcquire(bool recipientHasFact) { return !recipientHasFact; }
        // On release of one holder.
        internal static Release OnRelease(bool carriesCreatedFact, bool createdFactStillHeld, bool anotherActiveHolder)
        {
            if (!carriesCreatedFact || !createdFactStillHeld) return Release.Nothing;
            return anotherActiveHolder ? Release.Transfer : Release.Remove;
        }

        // When a holder's created fact disappears while it is still active (a foreign grant that adopted it ended), or when a suspended
        // level-up finishes: recreate only when the recipient now lacks the fact from every source.
        internal static bool RecreateWhenMissing(bool holderActive, bool recipientHasFact, bool suspended) { return holderActive && !suspended && !recipientHasFact; }

        // F1: whether the unit holds the feat apart from any share: some fact of the feat that no share holder of this unit carries (a
        // permanent pick, a native temporary grant, a fact another grant adopted). A native source that passes the feat on because
        // "the unit has it" must ask this, or a temporary copy would become a permanent feat on another unit.
        internal static bool HeldIndependently<T>(IEnumerable<T> factsOfFeat, IEnumerable<ITacticianHolder<T>> holders) where T : class
        {
            var carried = new List<T>();
            foreach (var holder in holders) if (holder.Created != null) carried.Add(holder.Created);
            foreach (var fact in factsOfFeat)
            {
                var temporary = false;
                foreach (var created in carried) if (ReferenceEquals(created, fact)) { temporary = true; break; }
                if (!temporary) return true;
            }
            return false;
        }

        // R3.1: whether the unit holds the feat lastingly: an independent fact that lasting accepts (a level-up pick or class feature). A
        // grant this mod makes outside a native activation must ask this: nothing would retire it when a temporary source ends.
        internal static bool HeldLastingly<T>(IEnumerable<T> factsOfFeat, IEnumerable<ITacticianHolder<T>> holders, Func<T, bool> lasting) where T : class
        {
            var kept = new List<T>();
            foreach (var fact in factsOfFeat) if (lasting(fact)) kept.Add(fact);
            return HeldIndependently(kept, holders);
        }

        // F1: whether native ShareFeaturesWithCompanion, turned on for source, would copy to the pet a feat the pet's real master has only
        // through a share. source is usually that master; it is a level-up copy of it when the native preview turns its copy on (the
        // copy holds the share's fact, has no share of its own, and refers to the real pet), so the real master's facts and holders decide.
        internal static bool WithholdFromCompanion<T>(bool sourceHasFeat, bool petHasFeat, IEnumerable<T> masterFacts, ICollection<ITacticianHolder<T>> masterHolders) where T : class
        {
            return sourceHasFeat && !petHasFeat && masterHolders.Count > 0 && !HeldIndependently(masterFacts, masterHolders);
        }
    }

    // The recipient's teamwork fact as the share needs it: whether any source holds the feat (in any of the unit's fact collections),
    // whether a given fact is still held, the native add and remove, and the reconciliation of independent add-if-absent grants. The
    // game adapter wraps the unit's fact collections; tests wrap a model of them.
    internal interface ITacticianFacts<TFact> where TFact : class
    {
        bool HasFeat();
        bool Holds(TFact fact);
        TFact Add();
        void Remove(TFact fact);
        // Called only after the share removed the last fact of its feat from the recipient. A native source that adds the feat only
        // when the unit lacks it (CavalierTacticianEntitlement) skipped its own grant while the share's fact existed; each such source
        // whose own conditions still hold now makes its grant through its own native call, the first one while the recipient lacks the
        // feat, exactly as its activation would have done without the share. A source that is gone or no longer valid grants nothing.
        void Reconcile();
    }

    // One share holder's persistent state (the buff component serializes both fields).
    internal interface ITacticianHolder<TFact> where TFact : class
    {
        TFact Created { get; set; }
        bool Suspended { get; set; }
        bool Live { get; }
    }

    // The holder steps over a recipient and its other holders of the same feat. Exactly one live holder carries a created fact.
    internal static class CavalierTacticianHolders
    {
        internal static void Acquire<T>(ITacticianHolder<T> self, ITacticianFacts<T> facts, bool levelUpSuspended) where T : class
        {
            if (levelUpSuspended) { self.Suspended = true; return; }
            if (CavalierTacticianOwnership.CreateOnAcquire(facts.HasFeat())) self.Created = facts.Add();
        }

        internal static void Release<T>(ITacticianHolder<T> self, ITacticianFacts<T> facts, IEnumerable<ITacticianHolder<T>> peers) where T : class
        {
            self.Suspended = false;
            var created = self.Created;
            self.Created = null;
            ITacticianHolder<T> next = null;
            foreach (var peer in peers) if (!ReferenceEquals(peer, self) && peer.Live) { next = peer; break; }
            switch (CavalierTacticianOwnership.OnRelease(created != null, created != null && facts.Holds(created), next != null))
            {
                case CavalierTacticianOwnership.Release.Transfer: next.Created = created; break;
                // Removal first, then reconciliation: a native add-if-absent source can only grant once the feat is absent.
                case CavalierTacticianOwnership.Release.Remove: facts.Remove(created); facts.Reconcile(); break;
            }
        }

        internal static void Suspend<T>(ITacticianHolder<T> self, ITacticianFacts<T> facts) where T : class
        {
            self.Suspended = true;
            var created = self.Created;
            self.Created = null;
            if (created != null && facts.Holds(created)) facts.Remove(created);
        }

        // After a suspension (or a preview strip, which never resumes): recreate once if this share still lasts and no source holds it.
        internal static void Resume<T>(ITacticianHolder<T> self, ITacticianFacts<T> facts, IEnumerable<ITacticianHolder<T>> peers) where T : class
        {
            self.Suspended = false;
            if (!self.Live) return;
            foreach (var peer in peers) if (peer.Created != null) return;
            if (CavalierTacticianOwnership.RecreateWhenMissing(true, facts.HasFeat(), false)) self.Created = facts.Add();
        }

        // Another grant (a story action, an equipment or feature grant, another mod's share) asked the native collection for the feat
        // while this holder's fact existed and received that same fact. That grant now owns it: the holder stops carrying it, so its
        // own end never removes it, and recreates its own fact only if the adopting grant later removes it while the share lasts.
        internal static void Adopted<T>(ITacticianHolder<T> self, T fact) where T : class
        {
            if (fact != null && ReferenceEquals(self.Created, fact)) self.Created = null;
        }

        // A level-up copy of the real unit (the native preview and plan units deserialize a JSON copy written while UnitStripConverter
        // writes the buff collection as {}) holds every carried fact but no share, so no holder of its own. For each holder of the real
        // unit that carries a fact, the copy's own copy of that fact (copyOf; a carrier's fact is the only fact of its feat on the unit)
        // is removed. A fact no holder carries (an independent owner) stays. Returns the number removed.
        internal static int StripCopy<T>(IEnumerable<ITacticianHolder<T>> realHolders, Func<T, T> copyOf, Action<T> removeFromCopy) where T : class
        {
            var removed = 0;
            foreach (var holder in realHolders)
            {
                var carried = holder.Created;
                if (carried == null) continue;
                var copy = copyOf(carried);
                if (copy == null) continue;
                removeFromCopy(copy);
                removed++;
            }
            return removed;
        }

        // A fact of this feat left the recipient while the share lasts (an independent grant that had adopted it ended, or an
        // independent owner was removed). Recreate it unless a level-up is in progress or another holder carries one.
        internal static void Lost<T>(ITacticianHolder<T> self, ITacticianFacts<T> facts, IEnumerable<ITacticianHolder<T>> peers, T lost, bool levelUpSuspended) where T : class
        {
            if (!self.Live) return;
            if (ReferenceEquals(lost, self.Created)) self.Created = null;
            foreach (var peer in peers) if (peer.Created != null) return;
            if (CavalierTacticianOwnership.RecreateWhenMissing(true, facts.HasFeat(), levelUpSuspended)) self.Created = facts.Add();
        }
    }

    // Independent add-if-absent grants (R3). Three native 2.1.7b components add a feat only when the unit lacks it and keep no claim
    // when they skip: AddTemporaryFeat (a buff on the unit; OnFactActivate adds through Owner.Logic.AddFact only if Owner.GetFact is
    // null and records that fact in m_AppliedFeat, which OnFactDeactivate removes), AddFeatureToCompanion (a master's fact; OnFactActivate
    // and OnTurnOn add the feature to the pet's feature collection if the pet lacks it; OnFactDeactivate removes it by blueprint) and
    // ShareFeaturesWithCompanion (a master's fact; OnTurnOn adds each listed feature the master holds and the pet lacks; OnTurnOff
    // removes them by blueprint). While a share's fact exists such a source grants nothing, so when the share's fact is removed the
    // source's entitlement must be re-granted, and only while the source itself is still valid by its own native conditions.
    internal enum TacticianIndependentSource { TemporaryFeat, FeatureToCompanion, FeaturesSharedWithCompanion }

    internal static class CavalierTacticianEntitlement
    {
        // factActive / factDeactivating / factTurnedOn: the state of the native fact that carries the component. namesFeat: the
        // component names this feat. grantsToRecipient: the component's target is the recipient (the buff's own owner, or the master's
        // current pet). masterHoldsFeat: ShareFeaturesWithCompanion's own condition, counting only a feat the master holds lastingly
        // (CavalierTacticianOwnership.HeldLastingly): its grant is an ordinary pet feature that stays until the companion source turns off,
        // and natively a temporary grant to the master alone gives the pet nothing until that source is next turned on. holdsOwnGrant:
        // an AddTemporaryFeat whose recorded fact is still held already has its grant.
        internal static bool Entitles(TacticianIndependentSource source, bool factActive, bool factDeactivating, bool factTurnedOn, bool namesFeat,
            bool grantsToRecipient, bool masterHoldsFeat, bool holdsOwnGrant)
        {
            if (!factActive || factDeactivating || !namesFeat || !grantsToRecipient || holdsOwnGrant) return false;
            switch (source)
            {
                case TacticianIndependentSource.TemporaryFeat: return true;
                case TacticianIndependentSource.FeatureToCompanion: return true;
                case TacticianIndependentSource.FeaturesSharedWithCompanion: return factTurnedOn && masterHoldsFeat;
                default: return false;
            }
        }
    }

    // The game side of one reconciliation: whether the recipient may still receive a grant (alive, not being destroyed or disposed,
    // in the game state), the sources whose own native conditions hold (in order), whether the recipient holds the feat, and each
    // source's own native grant.
    internal interface ITacticianReconcilePort<TSource> where TSource : class
    {
        bool RecipientPresent();
        IList<TSource> Entitled();
        bool HasFeat();
        void Grant(TSource source);
        void Fault(TSource source, Exception error);
    }

    internal static class CavalierTacticianReconciliation
    {
        // Native add-if-absent: while the recipient lacks the feat the next valid source grants; once it holds the feat the rest skip,
        // as their own activation would. Returns the number of grants made.
        internal static int Reconcile<TSource>(ITacticianReconcilePort<TSource> port) where TSource : class
        {
            if (!port.RecipientPresent()) return 0;
            IList<TSource> sources;
            try { sources = port.Entitled(); }
            catch (Exception error) { Fault(port, null, error); return 0; }
            var granted = 0;
            if (sources == null) return 0;
            foreach (var source in sources)
            {
                if (port.HasFeat()) break;
                try { port.Grant(source); granted++; }
                catch (Exception error) { Fault(port, source, error); }
            }
            return granted;
        }

        private static void Fault<TSource>(ITacticianReconcilePort<TSource> port, TSource source, Exception error) where TSource : class
        {
            try { port.Fault(source, error); } catch { }
        }
    }

    // One paid cast's delivery as a transaction (R3). The engine has already spent the action and one use; nothing here refunds,
    // replays or grants either. The order is:
    //   1. Capture every share this caster has on any unit (prior), before anything changes.
    //   2. Stage: apply one new share per decided recipient. Each prior share stays in place, so a recipient that already carries the
    //      same feat from this caster's prior share (or from anyone) keeps that one fact: the new holder sees the feat and creates
    //      nothing, and no recipient loses the feat for an instant. A different feat is created by the new holder.
    //   3. Validate each new grant at once. A clean native refusal (null with nothing of this caster inserted) skips that recipient
    //      and the others still receive the share, as native ContextActionApplyBuff skips a null AddBuff (BuffCollection.AddBuff
    //      returns null only for a disabled collection, a dead owner or a RuleApplyBuff refusal, and then inserts nothing). A null
    //      that left a share of this caster inserted, an existing share returned again, a grant that is not live on its recipient,
    //      or any exception fails the transaction.
    //   4a. Failure: remove only this cast's new shares (the staged ones in reverse order, then any share of this caster that is in
    //      neither the prior nor the staged set: a native application that threw after inserting its buff). Prior shares were never
    //      touched, so their facts, carriers and remaining durations are exactly as before. Releasing a new holder that carries
    //      nothing removes nothing; one that created a different feat removes only that fact.
    //   4b. Success: only now retire every prior share. Releasing a prior carrier of the same feat hands its fact to the new live holder
    //      (CavalierTacticianHolders.Release: Transfer), so the fact is continuous and never duplicated; a recipient no longer chosen
    //      loses the prior share's fact unless another holder or an independent owner keeps it.
    // A valid cast that staged no share (no eligible recipient, or every one cleanly refused natively) still replaces (retires) the
    // caster's previous share: outcome NoRecipients, distinct from Failed.
    internal enum TacticianDeliveryOutcome { Delivered, NoRecipients, Failed }

    internal interface ITacticianDeliveryPort<TUnit, TGrant> where TGrant : class
    {
        // Every share of this caster present now, on any unit, in any state.
        IList<TGrant> Existing();
        // One native application to one recipient: null is a native refusal; it may throw.
        TGrant Grant(TUnit recipient);
        // The grant is live on that recipient and the recipient holds the feat (or the holder waits for a level-up to finish).
        bool Valid(TUnit recipient, TGrant grant);
        // Native removal of one share.
        void Retire(TGrant grant);
    }

    internal sealed class TacticianDeliveryResult
    {
        internal TacticianDeliveryOutcome Outcome;
        internal int Prior;
        internal int Staged;
        internal int Retired;
        internal int Unwound;
        internal int FailedAt = -1;
        internal readonly List<int> NativeRefused = new List<int>();
        internal string Failure;
        internal readonly List<string> Faults = new List<string>();

        internal string Describe()
        {
            return "outcome=" + Outcome + " prior=" + Prior + " staged=" + Staged + " replaced=" + Retired + " unwound=" + Unwound +
                (NativeRefused.Count > 0 ? " nativeRefused=" + NativeRefused.Count : "") +
                (FailedAt >= 0 ? " failedAt=" + FailedAt : "") + (Failure != null ? " failure=" + Failure : "") +
                (Faults.Count > 0 ? " faults=[" + string.Join(";", Faults.ToArray()) + "]" : "");
        }
    }

    internal static class CavalierTacticianDelivery
    {
        internal static TacticianDeliveryResult Deliver<TUnit, TGrant>(IList<TUnit> recipients, ITacticianDeliveryPort<TUnit, TGrant> port) where TGrant : class
        {
            var result = new TacticianDeliveryResult();
            List<TGrant> prior;
            try { prior = Copy(port.Existing()); }
            catch (Exception error)
            {
                // Nothing staged and nothing retired.
                result.Outcome = TacticianDeliveryOutcome.Failed;
                result.Failure = "prior shares unreadable (" + error.GetType().Name + ": " + error.Message + ")";
                return result;
            }
            result.Prior = prior.Count;
            var staged = new List<TGrant>();
            for (var i = 0; i < recipients.Count && result.Failure == null; i++)
            {
                try
                {
                    var grant = port.Grant(recipients[i]);
                    if (grant == null)
                    {
                        if (HasStray(port, prior, staged)) result.Failure = "native refused after inserting a share";
                        else result.NativeRefused.Add(i);
                    }
                    else if (Contains(prior, grant) || Contains(staged, grant)) result.Failure = "native returned an existing share";
                    else
                    {
                        staged.Add(grant);
                        if (!port.Valid(recipients[i], grant)) result.Failure = "grant not live on its recipient";
                    }
                }
                catch (Exception error) { result.Failure = "exception (" + error.GetType().Name + ": " + error.Message + ")"; }
                if (result.Failure != null) result.FailedAt = i;
            }
            result.Staged = staged.Count;
            if (result.Failure != null)
            {
                Unwind(port, prior, staged, result);
                result.Outcome = TacticianDeliveryOutcome.Failed;
                return result;
            }
            foreach (var old in prior)
            {
                try { port.Retire(old); result.Retired++; }
                catch (Exception error) { result.Faults.Add("retire (" + error.GetType().Name + ": " + error.Message + ")"); }
            }
            result.Outcome = staged.Count == 0 ? TacticianDeliveryOutcome.NoRecipients : TacticianDeliveryOutcome.Delivered;
            return result;
        }

        private static bool HasStray<TUnit, TGrant>(ITacticianDeliveryPort<TUnit, TGrant> port, List<TGrant> prior, List<TGrant> staged) where TGrant : class
        {
            foreach (var present in port.Existing())
                if (present != null && !Contains(prior, present) && !Contains(staged, present)) return true;
            return false;
        }

        private static void Unwind<TUnit, TGrant>(ITacticianDeliveryPort<TUnit, TGrant> port, List<TGrant> prior, List<TGrant> staged, TacticianDeliveryResult result) where TGrant : class
        {
            var undo = new List<TGrant>(staged);
            undo.Reverse();
            try
            {
                foreach (var present in port.Existing())
                    if (present != null && !Contains(prior, present) && !Contains(staged, present)) undo.Add(present);
            }
            catch (Exception error) { result.Faults.Add("stray scan (" + error.GetType().Name + ": " + error.Message + ")"); }
            foreach (var grant in undo)
            {
                try { port.Retire(grant); result.Unwound++; }
                catch (Exception error) { result.Faults.Add("unwind (" + error.GetType().Name + ": " + error.Message + ")"); }
            }
        }

        private static List<TGrant> Copy<TGrant>(IList<TGrant> items) where TGrant : class
        {
            var copy = new List<TGrant>();
            if (items != null) foreach (var item in items) if (item != null && !Contains(copy, item)) copy.Add(item);
            return copy;
        }

        private static bool Contains<TGrant>(List<TGrant> items, TGrant item) where TGrant : class
        {
            foreach (var other in items) if (ReferenceEquals(other, item)) return true;
            return false;
        }
    }

    // The eleven native Kingmaker teamwork feats, as the native Vanguard Tactician's variants name them, with the stable key suffix
    // of their Cavalier share blueprints. Order is the identity table's order. The native Vanguard also lists a Volley
    // Fire variant, but its feat (VolleyFireFeature c4b555225f565bb40a855c1bfeeff07e) has no feature group, carries an aura and is in
    // no feat selection; the native TeamworkFeat selections list exactly these eleven. Volley Fire is not part of the Tactician.
    internal static class CavalierTacticianFeats
    {
        internal static readonly string[] Keys =
        {
            "Outflank", "TandemTrip", "CoordinatedDefense", "ShieldedCaster", "CoordinatedManeuvers",
            "ShakeItOff", "SiezeTheMoment", "PreciseStrike", "ShieldWall", "BackToBack", "AlliedSpellcaster"
        };

        internal static string StandardKey(string feat) { return "Tactician." + feat + ".Standard"; }
        internal static string SwiftKey(string feat) { return "Tactician." + feat + ".Swift"; }
        internal static string BuffKey(string feat) { return "Tactician." + feat + ".Buff"; }
        internal static IEnumerable<string> AllShareKeys()
        {
            foreach (var feat in Keys) { yield return StandardKey(feat); yield return SwiftKey(feat); yield return BuffKey(feat); }
        }
    }
}
