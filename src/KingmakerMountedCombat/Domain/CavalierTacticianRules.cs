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
    }

    // The recipient's teamwork fact as the share needs it: whether any source holds the feat, whether a given fact is still held,
    // and the native add and remove. The game adapter wraps the unit's feature collection; tests wrap a model of it.
    internal interface ITacticianFacts<TFact> where TFact : class
    {
        bool HasFeat();
        bool Holds(TFact fact);
        TFact Add();
        void Remove(TFact fact);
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
                case CavalierTacticianOwnership.Release.Remove: facts.Remove(created); break;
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
