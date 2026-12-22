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
        [NonSerialized] internal bool WaitingForWorld;
        [NonSerialized] internal TimeSpan? RestoredStart;

        private void StartMark()
        {
            CastId = Guid.NewGuid().ToString("N");
            startedTicks = CavalierChallengeService.MarkClock;
        }

        private string Receipt(long when)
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
                !caster.IsInCombat || caster.Descriptor.State.IsDead || !target.IsInCombat || !target.Descriptor.State.IsConscious ||
                !caster.IsEnemy(target) || !Buff.Active || !Buff.IsPermanent || Buff.IsSuppressed || removalQueued) return null;
            var code = ability.AssetGuid;
            if (code != CavalierBlueprintIds.Guid("Challenge.Ability") &&
                code != CavalierBlueprintIds.Guid("Order.Sword.KnightsAbility") &&
                code != CavalierBlueprintIds.Guid("Order.Flame.ContinueAbility")) return null;
            return string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}",
                game.Player.GameId, area, caster.UniqueId, target.UniqueId, target.GroupId, target.Blueprint.AssetGuid,
                code, CastId, startedTicks, when);
        }

        internal string Checkpoint()
        {
            if (!CavalierChallengeService.Enabled || WaitingForWorld || removalQueued ||
                !ReferenceEquals(CavalierChallengeService.Current.SourceOf(casterId), Buff)) return null;
            return Receipt(Game.Instance.Player.GameTime.Ticks);
        }

        public override void PreSave()
        {
            checkpoint = null;
            base.PreSave();
            savedTicks = Game.Instance.Player.GameTime.Ticks;
            began = startedTicks.ToString(CultureInfo.InvariantCulture);
            written = savedTicks.ToString(CultureInfo.InvariantCulture);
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
                End(CavalierChallengeLedger.CloseReason.Invalidated);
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
                if (savedTicks != ticks || checkpoint == null || checkpoint != Receipt(savedTicks) || !Buff.IsTurnedOn ||
                    !CavalierChallengeService.Unique(actors, caster) || !CavalierChallengeService.Unique(actors, target) ||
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
                if (!valid) End(CavalierChallengeLedger.CloseReason.Invalidated);
            }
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

        // A completed load without selected combat cannot authenticate any source.
        internal static void ResolveLoadedMarks() => ResolveSavedCombat(-1, Array.Empty<UnitEntityData>());

        internal static void ResolveSavedCombat(long ticks, UnitEntityData[] actors)
        {
            if (!PendingLoad || !Enabled) return;
            var world = Units.Where(u => u?.Descriptor?.Buffs != null).ToArray();
            var buffs = world.SelectMany(u => u.Descriptor.Buffs.Enumerable).ToArray();
            var marks = buffs.Select(b => b.Get<CavalierChallengeMark>()).Where(m => m != null).ToArray();
            var chains = buffs.Select(b => b.Get<CavalierGloriousSpree>()).Where(c => c != null).ToArray();
            var offers = buffs.Select(b => b.Get<CavalierGloriousOffer>()).Where(o => o != null).ToArray();
            PendingLoad = false;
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
            foreach (var chain in chains.Where(c => c.WaitingForWorld)) chain.Resolve(null);
        }
    }
}
