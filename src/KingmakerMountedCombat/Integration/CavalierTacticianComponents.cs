using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Designers;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 03A: the Tactician runtime. The engine owns the standard or swift action, the daily pool (spent by the variant's
    // native resource logic before delivery) and the share buff's duration. This service decides recipients once per cast, replaces
    // only the caster's own previous share, and keeps a temporary teamwork fact strictly separate from any independent owner.
    internal static class CavalierTacticianService
    {
        private static Action<string> report;
        internal static void Start(Action<string> reporter) => report = reporter;
        internal static void Report(string text) { try { report?.Invoke("Cavalier Tactician: " + text); } catch { } }

        internal static CavalierClassGraph Graph => CavalierChallengeService.ActiveGraph;

        // C03A-1: the teamwork feats this unit earned through its own Tactician selection (levels 1, 9 and 17 of the class).
        internal static bool Earned(UnitDescriptor unit, BlueprintFeature feat)
        {
            var graph = Graph;
            if (graph?.TacticianSelection == null || unit?.Progression == null || ReferenceEquals(feat, null)) return false;
            for (var level = 1; level <= 40; level++)
            {
                var picked = unit.Progression.GetSelections(graph.TacticianSelection, level);
                if (picked != null && picked.Any(item => ReferenceEquals(item, feat))) return true;
            }
            return false;
        }

        // Without its patches a lent feat could reach a permanent choice: nothing is lent then, and what a save still lends stays away.
        internal static bool Inert => CavalierPatchPolicy.Lost(CavalierPatchPolicy.Tactician);

        internal static bool MayShare(UnitDescriptor unit, BlueprintFeature feat) =>
            !Inert && CavalierTacticianRules.MayShare(Earned(unit, feat), unit != null && unit.Progression.Features.HasFact(feat));

        internal static int Level(UnitDescriptor unit)
        {
            var graph = Graph;
            return graph == null || unit?.Progression == null ? 0 : unit.Progression.GetClassLevel(graph.Class);
        }

        // C03A-2 recipient rule over the actual units, decided at activation. Only the caster's allies; a unit without a view (not
        // presented) is out of range.
        internal static CavalierTacticianRules.RecipientRefusal Refusal(UnitEntityData caster, UnitEntityData unit)
        {
            var state = unit.Descriptor.State;
            var range = unit.View != null && unit.IsUnitInRange(caster.Position, CavalierTacticianRules.ShareRangeFeet.Feet().Meters, false);
            var sight = range && GameHelper.CheckLOS(caster.Position, unit.Position);
            var hidden = caster.Descriptor.State.HasCondition(UnitCondition.Invisible) && !state.HasCondition(UnitCondition.SeeInvisibility);
            return CavalierTacticianRules.Recipient(ReferenceEquals(unit, caster), !unit.IsAlly(caster), state.IsConscious && !state.IsDead, range,
                state.HasCondition(UnitCondition.Blindness), hidden, sight);
        }

        // Delivery of one paid cast. The recipients are decided first; then CavalierTacticianDelivery stages one new share per recipient
        // while the caster's prior shares stay in place, validates every new grant, and only then retires the prior shares; on any
        // refusal, invalid grant or exception it removes only this cast's new shares and leaves the prior ones exactly as they were.
        // The engine already spent the action and the use; a failed delivery refunds nothing and is reported as Failed, distinct from
        // a valid cast that found no eligible recipient (NoRecipients, which still replaces the previous share).
        internal static void Share(MechanicsContext context, UnitEntityData caster, BlueprintFeature feat, BlueprintBuff share)
        {
            if (caster == null || share == null || !MayShare(caster.Descriptor, feat))
            {
                Report("refused share of " + feat?.name + " by " + caster?.UniqueId + " (not earned)");
                return;
            }
            var level = Level(caster.Descriptor);
            var rounds = CavalierTacticianRules.DurationRounds(level);
            var units = Game.Instance.State.Units.ToArray();
            var chosen = new List<UnitEntityData>();
            var refused = new List<string>();
            foreach (var unit in units)
            {
                if (unit?.Descriptor == null || !unit.IsInGame) continue;
                CavalierTacticianRules.RecipientRefusal why;
                try { why = Refusal(caster, unit); }
                catch (Exception error) { refused.Add(unit.UniqueId + ":fault " + error.GetType().Name); continue; }
                if (why == CavalierTacticianRules.RecipientRefusal.None) chosen.Add(unit);
                else if (why != CavalierTacticianRules.RecipientRefusal.Hostile && why != CavalierTacticianRules.RecipientRefusal.Caster) refused.Add(unit.UniqueId + ":" + why);
            }
            var port = new CavalierTacticianDeliveryPort(context, caster, feat, share, new Rounds(rounds).Seconds);
            var result = CavalierTacticianDelivery.Deliver(chosen, port);
            Report("cast " + feat.name + " by " + caster.UniqueId + " L" + level + " rounds=" + rounds + " " + result.Describe() +
                " recipients=[" + string.Join(",", port.Recipients) + "] refused=[" + string.Join(",", refused) + "]");
        }

        // Every share this caster has on any unit in the game state, in any state (the transaction's prior set and stray scan).
        internal static List<Buff> AllSharesFrom(UnitEntityData caster) =>
            Game.Instance?.State?.Units == null ? new List<Buff>() : AllSharesFrom(caster, Game.Instance.State.Units.ToArray());

        internal static List<Buff> AllSharesFrom(UnitEntityData caster, IEnumerable<UnitEntityData> units)
        {
            var found = new List<Buff>();
            if (caster == null || units == null) return found;
            foreach (var unit in units)
                if (unit?.Descriptor?.Buffs != null)
                    foreach (var fact in unit.Descriptor.Buffs.RawFacts.ToArray())
                        if (fact is Buff buff && buff.SelectComponents<CavalierTacticianShare>().Any() && ReferenceEquals(buff.Context?.MaybeCaster, caster))
                            found.Add(buff);
            return found;
        }

        // A new share is valid when it is an active buff of this caster on that recipient, its holder names the feat, and the recipient
        // now holds the feat from some source (or the holder waits for a level-up in progress).
        internal static bool LiveShare(UnitDescriptor recipient, Buff grant, UnitEntityData caster, BlueprintFeature feat)
        {
            if (recipient?.Buffs == null || grant == null || !grant.Active || grant.Deactivating || !ReferenceEquals(grant.Owner, recipient) ||
                !recipient.Buffs.RawFacts.Contains(grant) || !ReferenceEquals(grant.Context?.MaybeCaster, caster)) return false;
            var holder = grant.SelectComponents<CavalierTacticianShare>().FirstOrDefault();
            return holder != null && ReferenceEquals(holder.Feat, feat) && (holder.IsSuspended || recipient.HasFact(feat));
        }

        // R3 independent add-if-absent grants (CavalierTacticianEntitlement). The native sources are read by their own fields and
        // facts: AddTemporaryFeat on the recipient's buffs, AddFeatureToCompanion and ShareFeaturesWithCompanion on any fact of the
        // recipient's master whose current pet is the recipient. Without the native m_AppliedFeat field an AddTemporaryFeat is not
        // reconciled (its later removal could not be tracked).
        internal static readonly System.Reflection.FieldInfo TemporaryFeatApplied =
            typeof(Kingmaker.UnitLogic.FactLogic.AddTemporaryFeat).GetField("m_AppliedFeat", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        internal sealed class IndependentGrant
        {
            internal TacticianIndependentSource Kind;
            internal GameLogicComponent Component;
            internal Fact Source;
        }

        internal static List<IndependentGrant> Entitlements(UnitDescriptor recipient, BlueprintFeature feat)
        {
            var found = new List<IndependentGrant>();
            if (recipient?.Buffs == null || ReferenceEquals(feat, null)) return found;
            if (TemporaryFeatApplied != null)
                foreach (var fact in recipient.Buffs.RawFacts.ToArray())
                    foreach (var temporary in fact.SelectComponents<Kingmaker.UnitLogic.FactLogic.AddTemporaryFeat>())
                    {
                        var applied = TemporaryFeatApplied.GetValue(temporary) as Fact;
                        if (CavalierTacticianEntitlement.Entitles(TacticianIndependentSource.TemporaryFeat, fact.Active, fact.Deactivating, fact.IsTurnedOn,
                            ReferenceEquals(temporary.Feat, feat), ReferenceEquals(temporary.Owner, recipient), true, applied != null && recipient.HasFact(applied)))
                            found.Add(new IndependentGrant { Kind = TacticianIndependentSource.TemporaryFeat, Component = temporary, Source = fact });
                    }
            var master = recipient.IsPet ? recipient.Master.Value?.Descriptor : null;
            if (master == null) return found;
            foreach (var fact in MasterFacts(master))
            {
                foreach (var single in fact.SelectComponents<Kingmaker.Designers.Mechanics.Facts.AddFeatureToCompanion>())
                    if (CavalierTacticianEntitlement.Entitles(TacticianIndependentSource.FeatureToCompanion, fact.Active, fact.Deactivating, fact.IsTurnedOn,
                        ReferenceEquals(single.Feature, feat), single.Owner != null && ReferenceEquals(single.Owner.Pet, recipient.Unit), true, false))
                        found.Add(new IndependentGrant { Kind = TacticianIndependentSource.FeatureToCompanion, Component = single, Source = fact });
                foreach (var shared in fact.SelectComponents<Kingmaker.Designers.Mechanics.Facts.ShareFeaturesWithCompanion>())
                    if (CavalierTacticianEntitlement.Entitles(TacticianIndependentSource.FeaturesSharedWithCompanion, fact.Active, fact.Deactivating, fact.IsTurnedOn,
                        shared.Features != null && shared.Features.Any(f => ReferenceEquals(f, feat)), shared.Owner != null && ReferenceEquals(shared.Owner.Pet, recipient.Unit),
                        shared.Owner != null && HeldLastingly(shared.Owner, feat), false))
                        found.Add(new IndependentGrant { Kind = TacticianIndependentSource.FeaturesSharedWithCompanion, Component = shared, Source = fact });
            }
            return found;
        }

        private static IEnumerable<Fact> MasterFacts(UnitDescriptor master)
        {
            var collections = new Kingmaker.Blueprints.FactCollection[] { master.Progression?.Features, master.Buffs, master.Logic, master.Abilities, master.ActivatableAbilities };
            return collections.Where(c => c != null).SelectMany(c => c.RawFacts.ToArray()).Where(f => f != null).ToArray();
        }

        // After a share removed the last fact of its feat: CavalierTacticianReconciliation lets each valid source grant through its own
        // native call while the recipient lacks the feat (native add-if-absent), so the first grants and the others skip exactly as
        // their activation would have. Nothing is granted to a recipient that is dead, being destroyed or disposed (UnitEntityData.
        // Dispose sets Destroyed before UnitDescriptor.Dispose disposes Logic and then Buffs) or no longer in the game state.
        internal static int Reconcile(UnitDescriptor recipient, BlueprintFeature feat) =>
            CavalierTacticianReconciliation.Reconcile(new ReconcilePort(recipient, feat));

        // R3.1: a feat from the unit's own progression. Native level-up records Feature.Source (saved) on every pick and class feature;
        // the temporary grants never do (AddFacts in the feature collection; AddTemporaryFeat and AddFactsFromCaster in Logic).
        internal static bool HeldLastingly(UnitDescriptor unit, BlueprintFeature feat) =>
            CavalierTacticianOwnership.HeldLastingly<Fact>(FactsOf(unit, feat), Holders(unit, feat), fact => fact is Feature feature && !ReferenceEquals(feature.Source, null));

        // Every fact of the feat native UnitHelper.HasFact sees (the feature collection and Logic).
        private static Fact[] FactsOf(UnitDescriptor unit, BlueprintFeature feat) =>
            new Kingmaker.Blueprints.FactCollection[] { unit.Progression?.Features, unit.Logic }
                .Where(c => c != null).SelectMany(c => c.RawFacts).Where(fact => fact != null && ReferenceEquals(fact.Blueprint, feat)).ToArray();

        // F1: native ShareFeaturesWithCompanion.OnTurnOn (a load, an area change, a level-up commit) copies to the pet each listed feature
        // its owner has, and an owner whose only copy is a share's would make that copy permanent. The owner may be a level-up preview
        // copy (LevelUpController.RequestPreview turns it on before its postfix strips it) whose pet is the real pet, so the pet's own
        // master decides. The feats it must not pass on are read before the native call; exactly the facts that call then added for them
        // are removed. Null when there are none.
        internal static List<BlueprintFeature> WithheldFromCompanion(Kingmaker.Designers.Mechanics.Facts.ShareFeaturesWithCompanion source)
        {
            var feats = Graph?.TeamworkFeats;
            var owner = source?.Owner;
            var companion = owner?.Pet?.Descriptor;
            var pet = companion?.Progression?.Features;
            if (feats == null || source.Features == null || pet == null) return null;
            var master = companion.Master.Value?.Descriptor ?? owner;
            var withheld = source.Features.Where(feat => Array.IndexOf(feats, feat) >= 0 && CavalierTacticianOwnership.WithholdFromCompanion<Fact>(
                owner.HasFact(feat), pet.HasFact(feat), FactsOf(master, feat), Holders(master, feat).ToArray<ITacticianHolder<Fact>>())).ToList();
            return withheld.Count == 0 ? null : withheld;
        }

        internal static void WithdrawFromCompanion(Kingmaker.Designers.Mechanics.Facts.ShareFeaturesWithCompanion source, List<BlueprintFeature> withheld)
        {
            var pet = source?.Owner?.Pet?.Descriptor?.Progression?.Features;
            if (withheld == null || pet == null) return;
            foreach (var feat in withheld)
            {
                var added = pet.RawFacts.FirstOrDefault(fact => ReferenceEquals(fact.Blueprint, feat));
                if (added == null) continue;
                Mutating = true;
                try { pet.RemoveFact(added); } finally { Mutating = false; }
                Report("withheld the temporary " + Name(feat) + " of " + source.Owner.Unit?.UniqueId + " from its companion");
            }
        }

        // Offline probe seam only: replaces the game-state membership test when set; private, so only the probe (by reflection) sets it.
        private static Func<UnitEntityData, bool> StatePresence = null;

        internal static bool Present(UnitDescriptor recipient)
        {
            var unit = recipient?.Unit;
            if (unit == null || unit.Destroyed || unit.ShouldBeDestroyed || recipient.State == null || recipient.State.IsDead) return false;
            if (StatePresence != null) return StatePresence(unit);
            var units = Game.Instance?.State?.Units;
            if (units == null) return false;
            foreach (var other in units) if (ReferenceEquals(other, unit)) return true;
            return false;
        }

        private sealed class ReconcilePort : ITacticianReconcilePort<IndependentGrant>
        {
            private readonly UnitDescriptor recipient;
            private readonly BlueprintFeature feat;
            internal ReconcilePort(UnitDescriptor recipient, BlueprintFeature feat) { this.recipient = recipient; this.feat = feat; }
            public bool RecipientPresent() => recipient != null && !ReferenceEquals(feat, null) && Present(recipient);
            public IList<IndependentGrant> Entitled() => Entitlements(recipient, feat);
            public bool HasFeat() => recipient.HasFact(feat);
            public void Grant(IndependentGrant source)
            {
                if (source.Component is Kingmaker.UnitLogic.FactLogic.AddTemporaryFeat temporary)
                    TemporaryFeatApplied.SetValue(temporary, temporary.Owner.Logic.AddFact(feat, temporary.Context));
                else recipient.Progression.Features.AddFact(feat, null);
                Report("reconciled " + Name(feat) + " on " + recipient.Unit?.UniqueId + " for its native " + source.Kind + " source " + Name(source.Source?.Blueprint));
            }
            public void Fault(IndependentGrant source, Exception error) =>
                Report("reconciliation of " + Name(feat) + " on " + recipient?.Unit?.UniqueId + (source == null ? " (sources unreadable)" : " for " + source.Kind) + " failed: " + error);
        }

        // A blueprint's name for a report line; never throws (the asset id, or ?, when the engine cannot read the name).
        private static string Name(BlueprintScriptableObject blueprint)
        {
            if (ReferenceEquals(blueprint, null)) return "null";
            try { return ReadName(blueprint); }
            catch { try { return blueprint.AssetGuid; } catch { return "?"; } }
        }

        // Kept out of line so that an engine read failing to bind (offline) is raised inside Name's try.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string ReadName(BlueprintScriptableObject blueprint) => blueprint.name;

        internal static IEnumerable<Buff> SharesFrom(UnitEntityData unit, UnitEntityData caster)
        {
            if (unit?.Descriptor == null) yield break;
            foreach (var fact in unit.Descriptor.Buffs.RawFacts)
                if (fact is Buff buff && buff.Active && buff.SelectComponents<CavalierTacticianShare>().Any() && (caster == null || ReferenceEquals(buff.Context?.MaybeCaster, caster)))
                    yield return buff;
        }

        // C03A-1 level loss: after any level change or respec, a share whose caster is gone or no longer earns the feat ends everywhere.
        internal static void RevokeUnearned()
        {
            if (Graph == null || Game.Instance?.State?.Units == null) return;
            foreach (var unit in Game.Instance.State.Units.ToArray())
                foreach (var buff in SharesFrom(unit, null).ToArray())
                {
                    var feat = buff.SelectComponents<CavalierTacticianShare>().First().Feat;
                    var caster = buff.Context?.MaybeCaster;
                    if (caster == null || caster.Destroyed || caster.Descriptor == null || !MayShare(caster.Descriptor, feat))
                    {
                        Report("revoked " + feat?.name + " from " + unit.UniqueId + " (caster " + caster?.UniqueId + " no longer earns it)");
                        buff.Remove();
                    }
                }
        }

        // Level-up isolation. A temporary fact must never be seen by a permanent choice: suspended on the real unit while the native
        // controller applies or checks its actions (or a respec copies loose features), and removed from each preview copy. Every
        // suspension is synchronous within one frame; one left over from a throw (Harmony12 has no finalizer) is stale and repaired.
        private sealed class Depth { internal int Value; internal int Frame; }
        private static readonly ConditionalWeakTable<UnitDescriptor, Depth> suspended = new ConditionalWeakTable<UnitDescriptor, Depth>();
        [ThreadStatic] internal static bool Mutating;

        internal static bool IsSuspended(UnitDescriptor unit) =>
            unit != null && (Inert || suspended.TryGetValue(unit, out var depth) && depth.Value > 0 && depth.Frame == Frame());

        // Kept out of line, like ReadName: the engine frame counter is bound only where a suspension is recorded, so the holder code
        // that asks about a unit with none never binds it (the offline persistence probe compiles that code on the desktop runtime).
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Frame() => UnityEngine.Time.frameCount;

        internal static void Repair(UnitDescriptor unit)
        {
            if (unit == null || !suspended.TryGetValue(unit, out var depth) || depth.Value == 0 || depth.Frame == Frame()) return;
            depth.Value = 0;
            Report("repaired a stale level-up suspension on " + unit.Unit?.UniqueId);
            foreach (var holder in Holders(unit, null)) if (holder.IsSuspended) holder.ResumeHolder();
        }

        internal static void Suspend(UnitDescriptor unit)
        {
            if (unit == null) return;
            Repair(unit);
            var depth = suspended.GetOrCreateValue(unit);
            depth.Frame = Frame();
            if (depth.Value++ > 0) return;
            foreach (var holder in Holders(unit, null)) holder.SuspendCarrier();
        }

        internal static void Resume(UnitDescriptor unit)
        {
            if (unit == null || !suspended.TryGetValue(unit, out var depth) || depth.Value == 0) return;
            if (--depth.Value > 0) return;
            foreach (var holder in Holders(unit, null)) holder.ResumeHolder();
        }

        // Level-up copies, discarded after the level-up: the preview (native LevelUpController.RequestPreview 0x0600283C) and the plan
        // unit (LevelUpPlanUnitHolder.RequestPlan 0x06001FFD) both deserialize UnitSerialization.Serialize of the real unit, during
        // which UnitStripConverter writes the buff collection as {}: the copy holds the share's fact but no share. The real unit's
        // carriers decide which facts leave the copy (CavalierTacticianHolders.StripCopy); a holder the copy itself has (a copy made
        // some other way) is stripped first. Each copy is stripped once (the plan unit is returned again by later requests).
        private static readonly ConditionalWeakTable<UnitDescriptor, object> strippedCopies = new ConditionalWeakTable<UnitDescriptor, object>();

        internal static void StripPreview(UnitDescriptor unit, UnitDescriptor copy)
        {
            if (unit == null || copy?.Progression?.Features == null || ReferenceEquals(unit, copy) || strippedCopies.TryGetValue(copy, out _)) return;
            // Marked first so a re-entrant request skips the copy; a strip that throws clears the mark so a later request of the same
            // (cached plan) copy retries it.
            strippedCopies.Add(copy, new object());
            int removed;
            try
            {
                foreach (var holder in Holders(copy, null)) holder.Strip();
                var features = copy.Progression.Features;
                removed = CavalierTacticianHolders.StripCopy<Fact>(Holders(unit, null),
                    carried => features.RawFacts.FirstOrDefault(fact => ReferenceEquals(fact.Blueprint, carried.Blueprint)),
                    fact => { Mutating = true; try { features.RemoveFact(fact); } finally { Mutating = false; } });
            }
            catch
            {
                strippedCopies.Remove(copy);
                throw;
            }
            if (removed > 0) Report("removed " + removed + " temporary fact(s) from a level-up copy of " + unit.Unit?.UniqueId);
        }

        // The native collection returned an existing teamwork fact to some other grant: that grant owns it from now on.
        internal static void Adopted(FeatureCollection collection, Fact result)
        {
            var feats = Graph?.TeamworkFeats;
            if (Mutating || result == null || feats == null || Array.IndexOf(feats, result.Blueprint as BlueprintFeature) < 0) return;
            foreach (var holder in Holders(collection.Owner, (BlueprintFeature)result.Blueprint)) holder.AdoptedBy(result);
        }

        internal static IEnumerable<CavalierTacticianShare> Holders(UnitDescriptor unit, BlueprintFeature feat)
        {
            if (unit?.Buffs == null) return Enumerable.Empty<CavalierTacticianShare>();
            return unit.Buffs.RawFacts.OfType<Buff>().SelectMany(buff => buff.SelectComponents<CavalierTacticianShare>())
                .Where(holder => feat == null || ReferenceEquals(holder.Feat, feat)).ToArray();
        }
    }

    // The game side of one cast's transaction (CavalierTacticianDelivery): native buff application and removal only. The share buff's
    // own activation runs the holder (CavalierTacticianHolders.Acquire) inside AddBuff, and its removal runs Release inside Remove.
    internal sealed class CavalierTacticianDeliveryPort : ITacticianDeliveryPort<UnitEntityData, Buff>
    {
        private readonly MechanicsContext context;
        private readonly UnitEntityData caster;
        private readonly BlueprintFeature feat;
        private readonly BlueprintBuff share;
        private readonly TimeSpan duration;
        internal readonly List<string> Recipients = new List<string>();

        internal CavalierTacticianDeliveryPort(MechanicsContext context, UnitEntityData caster, BlueprintFeature feat, BlueprintBuff share, TimeSpan duration)
        {
            this.context = context;
            this.caster = caster;
            this.feat = feat;
            this.share = share;
            this.duration = duration;
        }

        public IList<Buff> Existing() => CavalierTacticianService.AllSharesFrom(caster);

        public Buff Grant(UnitEntityData recipient)
        {
            Recipients.Add(recipient.UniqueId);
            var applied = recipient.Descriptor.AddBuff(share, context, duration);
            if (applied == null) Recipients[Recipients.Count - 1] += "(native refused)";
            return applied;
        }

        public bool Valid(UnitEntityData recipient, Buff grant) => CavalierTacticianService.LiveShare(recipient.Descriptor, grant, caster, feat);

        public void Retire(Buff grant)
        {
            if (grant?.Owner?.Buffs != null && grant.Owner.Buffs.RawFacts.Contains(grant)) grant.Remove();
        }
    }

    // One share on one recipient (C03A-3). The buff is one per source (Stacking.Stack). m_Created is the teamwork fact this holder
    // carries when no independent owner held the feat; only the carrier removes it, after handing it to another live holder if one
    // remains (CavalierTacticianHolders). An independent owner (a permanent pick, another mod's grant) is never touched.
    internal sealed class CavalierTacticianShare : BuffLogic, IUnitLostFactHandler, ITacticianHolder<Fact>, ITacticianFacts<Fact>
    {
        public BlueprintFeature Feat;

        [JsonProperty] private Fact m_Created;
        [JsonProperty] private bool m_Suspended;

        Fact ITacticianHolder<Fact>.Created { get => m_Created; set => m_Created = value; }
        bool ITacticianHolder<Fact>.Suspended { get => m_Suspended; set => m_Suspended = value; }
        public bool Live => Fact != null && Fact.Active && !Fact.Deactivating;
        internal bool Carries => m_Created != null;
        internal Fact Created => m_Created;

        // Any collection of the unit (native UnitHelper.HasFact: the feature collection or Logic, where native AddTemporaryFeat adds).
        bool ITacticianFacts<Fact>.HasFeat() => Owner.HasFact(Feat);
        bool ITacticianFacts<Fact>.Holds(Fact fact) => fact != null && Owner.HasFact(fact);
        void ITacticianFacts<Fact>.Reconcile() => CavalierTacticianService.Reconcile(Owner, Feat);
        Fact ITacticianFacts<Fact>.Add() { CavalierTacticianService.Mutating = true; try { return Owner.Progression.Features.AddFact(Feat, Context); } finally { CavalierTacticianService.Mutating = false; } }
        void ITacticianFacts<Fact>.Remove(Fact fact) { CavalierTacticianService.Mutating = true; try { Owner.Progression.Features.RemoveFact(fact); } finally { CavalierTacticianService.Mutating = false; } }

        private IEnumerable<ITacticianHolder<Fact>> Peers => CavalierTacticianService.Holders(Owner, Feat).Where(other => !ReferenceEquals(other, this));

        public override void OnFactActivate()
        {
            if (ReferenceEquals(Feat, null)) return;
            CavalierTacticianHolders.Acquire<Fact>(this, this, CavalierTacticianService.IsSuspended(Owner));
        }

        public override void OnFactDeactivate() => CavalierTacticianHolders.Release<Fact>(this, this, Peers);

        // Not saved: set by PostLoad, cleared by the first TurnOn after the load.
        private bool loaded;

        // Backstop: a level-up that threw before its resume (Harmony12 has no finalizer) leaves this holder suspended until the native
        // Commit turns the unit back on. The first TurnOn after a load applies the lost-fact rule (Resume): a live share that carries
        // nothing while no other holder carries one and no source holds the feat recreates it. That covers a carried fact dropped by
        // PostLoad and any save written with the debt already in it (before this rule, or between a load and its TurnOn); a share
        // that carries its fact, or whose feat another holder or source supplies, is unchanged.
        public override void OnTurnOn()
        {
            if (CavalierTacticianService.Inert) { if (Carries) SuspendCarrier(); return; }
            if ((m_Suspended || loaded) && !ReferenceEquals(Feat, null) && !CavalierTacticianService.IsSuspended(Owner))
            {
                loaded = false;
                ResumeHolder();
            }
        }

        public override void PostLoad()
        {
            base.PostLoad();
            loaded = true;
            // The unit's features turn on before its buffs, and one of them can copy a feat to the pet (the Sacred Huntsmaster's). Without the
            // group's patches the lent feat is therefore taken out here, before anything turns on; nothing of it has been active yet.
            if (CavalierTacticianService.Inert && m_Created != null)
            {
                Owner.Progression.Features.RawFacts.Remove(m_Created);
                m_Created = null;
                m_Suspended = true;
            }
            if (m_Created != null && !Owner.Progression.Features.HasFact(m_Created)) m_Created = null;
        }

        internal bool IsSuspended => m_Suspended;
        internal void AdoptedBy(Fact fact) => CavalierTacticianHolders.Adopted<Fact>(this, fact);
        internal void SuspendCarrier() => CavalierTacticianHolders.Suspend<Fact>(this, this);
        internal void ResumeHolder() => CavalierTacticianHolders.Resume<Fact>(this, this, Peers);
        internal void Strip() => CavalierTacticianHolders.Suspend<Fact>(this, this);

        public void HandleUnitLostFact(Fact fact)
        {
            if (CavalierTacticianService.Mutating || fact == null || ReferenceEquals(Feat, null) || !ReferenceEquals(fact.Blueprint, Feat)) return;
            CavalierTacticianHolders.Lost<Fact>(this, this, Peers, fact, CavalierTacticianService.IsSuspended(Owner));
        }
    }

    // The share variant: visible and castable only for a feat this caster earned through Tactician, in the form its level allows.
    internal sealed class CavalierTacticianEarned : BlueprintComponent, IAbilityVisibilityProvider, IAbilityCasterChecker
    {
        public BlueprintFeature Feat;
        public bool Swift;
        public BlueprintFeature Greater;

        public bool IsAbilityVisible(AbilityData ability) => ability?.Caster != null && CorrectCaster(ability.Caster.Unit);

        public bool CorrectCaster(UnitEntityData caster) =>
            caster?.Descriptor != null && CavalierTacticianForm.InForm(caster.Descriptor, Swift, Greater) && CavalierTacticianService.MayShare(caster.Descriptor, Feat);

        public string GetReason() => "The cavalier did not select this teamwork feat with Tactician.";
    }

    // The standard form until Greater Tactician, the swift form from it; never both.
    internal sealed class CavalierTacticianForm : BlueprintComponent, IAbilityVisibilityProvider
    {
        public bool Swift;
        public BlueprintFeature Greater;

        internal static bool InForm(UnitDescriptor unit, bool swift, BlueprintFeature greater) => unit.Progression.Features.HasFact(greater) == swift;

        public bool IsAbilityVisible(AbilityData ability) => ability?.Caster != null && InForm(ability.Caster, Swift, Greater);
    }

    // Delivery after the engine committed the cast and spent the action and one use.
    internal sealed class CavalierTacticianShareLogic : AbilityCustomLogic
    {
        public BlueprintFeature Feat;
        public BlueprintBuff Share;

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, Kingmaker.Utility.TargetWrapper target)
        {
            CavalierTacticianService.Share(context, context?.Caster, Feat, Share);
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }
}
