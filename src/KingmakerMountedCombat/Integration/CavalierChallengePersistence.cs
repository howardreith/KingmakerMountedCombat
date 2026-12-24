using System;
using System.Globalization;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Buffs;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json;

namespace KingmakerMountedCombat.Integration
{
    // Native Fact.PreSave copies [JsonProperty] fields on both facts. A mark from
    // another target, checkpoint or session cannot be adopted by caster ID alone.
    internal sealed partial class CavalierChallengeBonus
    {
        [JsonProperty] private string savedMark;
        [JsonProperty] internal int SavedDepth;
        [JsonProperty] private string savedOffer;
        internal bool HasCheckpoint => !string.IsNullOrEmpty(savedMark);
        internal bool Owns(string receipt) => HasCheckpoint && savedMark == receipt;
        internal bool HasOffer(string receipt) => !HasCheckpoint && !string.IsNullOrEmpty(receipt) && savedOffer == receipt;
        public override void PreSave()
        {
            savedMark = null;
            SavedDepth = 0;
            savedOffer = null;
            base.PreSave();
            if (!CavalierChallengeService.Enabled) return;
            var source = CavalierChallengeService.Current.SourceOf(Owner.Unit.UniqueId) as Buff;
            if (source != null && ReferenceEquals(source.Blueprint, Mark) &&
                ReferenceEquals(source.MaybeContext?.MaybeCaster, Owner.Unit))
            {
                savedMark = source.Get<CavalierChallengeMark>()?.Checkpoint();
                var chain = CavalierChallengeService.FlameChainOf(Owner.Unit, saving: true);
                if (chain != null)
                    SavedDepth = Owner.Buffs.GetBuff(chain.Spree)?.Get<CavalierGloriousSpree>()?.CountFor(source) ?? 0;
            }
            else if (source == null)
            {
                var chain = CavalierChallengeService.FlameChainOf(Owner.Unit, saving: true);
                var offer = chain == null ? null : Owner.Buffs.GetBuff(chain.Offer)?.Get<CavalierGloriousOffer>();
                if (offer?.Available == true && ReferenceEquals(offer.Buff.Blueprint, chain.Offer))
                    savedOffer = offer.Receipt(CavalierChallengeService.MarkClock);
            }
        }
    }

    internal sealed partial class CavalierChallengeMark
    {
        [JsonProperty] internal string CastId;
        // Fact.PostLoad sets this before looking for component rows, even on
        // suppressed facts. Their first activation can happen after rebinding.
        private static readonly System.Reflection.FieldInfo DidPostLoad =
            typeof(Kingmaker.Blueprints.Facts.Fact).GetField("m_DidPostLoad",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        // Kingmaker 2.1.7b Fact.PostLoad narrows integer extension values to Int32.
        // Keep clock ticks as invariant decimal strings so a long campaign cannot wrap.
        [JsonProperty] private string began;
        [JsonProperty] private string written;
        [NonSerialized] private long startedTicks;
        [NonSerialized] private long savedTicks;
        [JsonProperty] private string checkpoint;
        // Who stood in the party's fight when this was written: caster, then target. Only the
        // archive of that fight can vouch for those two. A Challenge paid before the fight, or on
        // a foe who has not joined it, has no such archive: the caster's own record in the same
        // save is its witness, and nobody may have been fighting then who is not in the archive now.
        [JsonProperty] private string fought;
        [NonSerialized] internal bool WaitingForWorld;
        [NonSerialized] internal TimeSpan? RestoredStart;

        private void StartMark()
        {
            CastId = Guid.NewGuid().ToString("N");
            startedTicks = CavalierChallengeService.MarkClock;
        }

        private static string Fighting(UnitEntityData caster, UnitEntityData target)
        {
            var fight = Game.Instance?.Player?.IsInCombat == true;
            return (fight && caster?.IsInCombat == true ? "1" : "0") + (fight && target?.IsInCombat == true ? "1" : "0");
        }

        private string Receipt(long when, string who)
        {
            var caster = Caster;
            var target = Owner?.Unit;
            var game = Game.Instance;
            var ability = Buff.Context?.SourceAbility;
            var area = game?.CurrentlyLoadedArea?.AssetGuidThreadSafe;
            if (caster == null || target == null || ReferenceEquals(caster, target) || ability == null ||
                !Guid.TryParseExact(CastId, "N", out var key) || key == Guid.Empty ||
                string.IsNullOrEmpty(game?.Player?.GameId) || string.IsNullOrEmpty(area) ||
                string.IsNullOrEmpty(caster.UniqueId) || string.IsNullOrEmpty(target.UniqueId) ||
                startedTicks < 0 || when < startedTicks || when > game.Player.GameTime.Ticks ||
                (who != "00" && who != "01" && who != "10" && who != "11") ||
                who[0] == '1' && !caster.IsInCombat || who[1] == '1' && !target.IsInCombat ||
                caster.Descriptor.State.IsDead || !target.Descriptor.State.IsConscious ||
                !caster.IsEnemy(target) || !Buff.Active || !Buff.IsPermanent || Buff.IsSuppressed || removalQueued) return null;
            var code = ability.AssetGuid;
            if (code != CavalierBlueprintIds.Guid("Challenge.Ability") &&
                code != CavalierBlueprintIds.Guid("Order.Sword.KnightsAbility") &&
                (code != CavalierBlueprintIds.Guid("Order.Flame.ContinueAbility") || who != "11")) return null;
            return string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}|{10}",
                game.Player.GameId, area, caster.UniqueId, target.UniqueId, target.GroupId, target.Blueprint.AssetGuid,
                code, CastId, startedTicks, when, who);
        }

        internal string Checkpoint()
        {
            if (!CavalierChallengeService.Enabled || WaitingForWorld || removalQueued ||
                !ReferenceEquals(CavalierChallengeService.Current.SourceOf(casterId), Buff)) return null;
            return Receipt(Game.Instance.Player.GameTime.Ticks, Fighting(Caster, Owner?.Unit));
        }

        public override void PreSave()
        {
            checkpoint = null;
            fought = null;
            base.PreSave();
            savedTicks = Game.Instance.Player.GameTime.Ticks;
            began = startedTicks.ToString(CultureInfo.InvariantCulture);
            written = savedTicks.ToString(CultureInfo.InvariantCulture);
            fought = Fighting(Caster, Owner?.Unit);
            checkpoint = Checkpoint();
        }

        public override void PostLoad()
        {
            base.PostLoad();
            // A legacy mark has no matching holder record. Preserve invalidation
            // without refunding a use or inventing a start time.
            if (!CavalierChallengeService.Enabled || string.IsNullOrEmpty(checkpoint) ||
                !long.TryParse(began, NumberStyles.None, CultureInfo.InvariantCulture, out startedTicks) ||
                !long.TryParse(written, NumberStyles.None, CultureInfo.InvariantCulture, out savedTicks))
            {
                // A mark that ended in play can be written before its icon is removed: the area is left, or its turn has not come.
                // It then already has a native end time, and nothing was lost by this load.
                var running = Buff.IsPermanent;
                End(CavalierChallengeLedger.CloseReason.Invalidated);
                if (running && CavalierChallengeService.Enabled) CavalierChallengeService.Dropped(this);
                return;
            }
            WaitingForWorld = CavalierChallengeService.PendingLoad = true;
        }

        internal void Resolve(long ticks, UnitEntityData[] actors, UnitEntityData[] world, CavalierChallengeMark[] marks, CavalierGloriousSpree[] chains)
        {
            WaitingForWorld = false;
            var valid = false;
            try
            {
                var caster = Caster;
                var target = Owner?.Unit;
                if ((ticks != CavalierChallengeService.NoSavedCombat && savedTicks != ticks) || checkpoint == null || checkpoint != Receipt(savedTicks, fought) || !Buff.IsTurnedOn ||
                    fought[0] == '1' && !CavalierChallengeService.Unique(actors, caster) ||
                    fought[1] == '1' && !CavalierChallengeService.Unique(actors, target) ||
                    !CavalierChallengeService.Unique(world, caster) || !CavalierChallengeService.Unique(world, target) ||
                    !ReferenceEquals(Buff.Blueprint, CavalierChallengeService.ActiveGraph?.ChallengeMark) ||
                    !target.Descriptor.Buffs.Enumerable.Any(b => ReferenceEquals(b, Buff)) ||
                    marks.Count(m => ReferenceEquals(m.Caster, caster)) != 1) return;

                var holder = CavalierChallengeService.SaveOwner(caster);
                if (holder?.Owns(checkpoint) != true) return;
                var paired = chains.Where(c => ReferenceEquals(c.Owner.Unit, caster)).ToArray();
                if (Buff.Context.SourceAbility.AssetGuid == CavalierBlueprintIds.Guid("Order.Flame.ContinueAbility"))
                {
                    if (paired.Length != 1 || !paired[0].Matches(this, holder.SavedDepth) ||
                        !ReferenceEquals(CavalierChallengeService.FlameChainOf(caster)?.Spree, paired[0].Buff.Blueprint)) return;
                }
                else if (paired.Length != 0 || holder.SavedDepth != 0) return;
                casterId = caster.UniqueId;
                if (!CavalierChallengeService.Current.Restore(casterId, target.UniqueId, Buff)) return;
                RestoredStart = TimeSpan.FromTicks(startedTicks);
                if (paired.Length == 1) paired[0].Resolve(Buff);
                valid = true;
            }
            finally
            {
                if (!valid)
                {
                    End(CavalierChallengeLedger.CloseReason.Invalidated);
                    CavalierChallengeService.Dropped(this);
                }
            }
        }

        internal void Discard()
        {
            if (!WaitingForWorld) return;
            WaitingForWorld = false;
            End(CavalierChallengeLedger.CloseReason.Invalidated);
        }
    }

    internal static partial class CavalierChallengeService
    {
        // Fact.PostLoad precedes the restoration of combat actors. Wait until
        // native combat and the mounted archive have both finished rebinding.
        internal static bool PendingLoad;
        internal static long MarkClock => (readSession?.Invoke() as Player)?.GameTime.Ticks ?? -1;
        internal static bool Unique(UnitEntityData[] units, UnitEntityData actor) =>
            actor != null && actor.IsInGame && !actor.Destroyed && !actor.ShouldBeDestroyed &&
            units.Count(unit => unit.UniqueId == actor.UniqueId) == 1 && units.Any(unit => ReferenceEquals(unit, actor));

        internal static CavalierChallengeBonus SaveOwner(UnitEntityData caster)
        {
            var feature = ActiveGraph?.Challenge;
            if (feature == null) return null;
            var owners = caster.Descriptor.Progression.Features.Enumerable
                .Where(f => f.Active && f.IsTurnedOn && ReferenceEquals(f.Blueprint, feature)).ToArray();
            return owners.Length == 1 ? owners[0].Get<CavalierChallengeBonus>() : null;
        }

        // The native save suspends features before invoking any PreSave. Only
        // the write sees that state. A loaded order must actually be on again.
        internal static CavalierGloriousChain FlameChainOf(UnitEntityData caster, bool saving = false)
        {
            var features = caster.Descriptor.Progression.Features.Enumerable.Where(f => f.Active && (saving || f.IsTurnedOn) &&
                f.Blueprint.AssetGuid == CavalierBlueprintIds.Guid("Order.Flame.Challenge")).ToArray();
            return features.Length == 1 ? features[0].Get<CavalierGloriousChain>() : null;
        }

        // The use stays spent, so the player should find the reason for the missing mark in the log.
        internal static void Dropped(CavalierChallengeMark mark) =>
            Report("A loaded Challenge has ended; its use stays spent. The save does not vouch for it, or its caster or target is not here. Caster " +
                (Name(mark.Caster) ?? "unknown") + ", target " + (Name(mark.Owner?.Unit) ?? "unknown") + ".");

        private static string Name(UnitEntityData unit)
        {
            try { return unit == null ? null : unit.CharacterName + " (" + unit.UniqueId + ")"; }
            catch (Exception) { return unit.UniqueId; }
        }

        // A completed load without selected combat vouches for nobody who was in a fight when it was
        // written. A mark whose caster and target both stood outside it needs no such witness.
        internal const long NoSavedCombat = -1;
        internal static void ResolveLoadedMarks() => ResolveSavedCombat(NoSavedCombat, Array.Empty<UnitEntityData>());

        // Called inside the restoration of the whole mounted world. A fault here costs the loaded
        // marks, never that restoration.
        internal static void ResolveSavedCombat(long ticks, UnitEntityData[] actors)
        {
            if (!PendingLoad || !Enabled) return;
            PendingLoad = false;
            try { ResolveWaiting(ticks, actors); }
            catch (Exception error)
            {
                Report("Discarding every loaded Challenge that is still unresolved: " + error);
                DiscardWaiting();
            }
        }

        // A waiting mark, chain or offer gives nothing: it is in no ledger and is not available. Only its icon is left to remove.
        private static void DiscardWaiting()
        {
            try
            {
                foreach (var unit in Units.ToArray())
                {
                    try
                    {
                        if (unit?.Descriptor?.Buffs == null) continue;
                        foreach (var buff in unit.Descriptor.Buffs.Enumerable.ToArray())
                        {
                            buff.Get<CavalierChallengeMark>()?.Discard();
                            var chain = buff.Get<CavalierGloriousSpree>();
                            if (chain?.WaitingForWorld == true) chain.Resolve(null);
                            var offer = buff.Get<CavalierGloriousOffer>();
                            if (offer?.WaitingForWorld == true) offer.Resolve(NoSavedCombat, false);
                        }
                    }
                    catch (Exception error) { Report("A loaded Challenge could not be discarded: " + error); }
                }
            }
            catch (Exception error) { Report("The loaded Challenges could not be read: " + error); }
        }

        private static void ResolveWaiting(long ticks, UnitEntityData[] actors)
        {
            var world = Units.Where(u => u?.Descriptor?.Buffs != null).ToArray();
            var buffs = world.SelectMany(u => u.Descriptor.Buffs.Enumerable).ToArray();
            var marks = buffs.Select(b => b.Get<CavalierChallengeMark>()).Where(m => m != null).ToArray();
            var chains = buffs.Select(b => b.Get<CavalierGloriousSpree>()).Where(c => c != null).ToArray();
            var offers = buffs.Select(b => b.Get<CavalierGloriousOffer>()).Where(o => o != null).ToArray();
            foreach (var component in marks.Where(m => m.WaitingForWorld))
            {
                try { component.Resolve(ticks, actors, world, marks, chains); }
                catch (Exception e) { Report("Discarding a loaded Challenge with invalid source: " + e); }
            }
            foreach (var offer in offers.Where(o => o.WaitingForWorld))
            {
                var holder = offer.Owner.Unit;
                var alone = !marks.Any(m => ReferenceEquals(m.Buff.MaybeContext?.MaybeCaster, holder)) &&
                    !chains.Any(c => ReferenceEquals(c.Owner.Unit, holder)) &&
                    offers.Count(o => ReferenceEquals(o.Owner.Unit, holder)) == 1;
                try { offer.Resolve(ticks, alone && Unique(actors, holder) && Unique(world, holder)); }
                catch (Exception e) { Report("Discarding an invalid loaded Flame offer: " + e); }
            }
            foreach (var chain in chains.Where(c => c.WaitingForWorld))
            {
                try { chain.Resolve(null); }
                catch (Exception e) { Report("Discarding an invalid loaded Flame chain: " + e); }
            }
        }
    }
}
