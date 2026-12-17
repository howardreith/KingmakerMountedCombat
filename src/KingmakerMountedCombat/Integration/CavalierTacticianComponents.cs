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

        internal static bool MayShare(UnitDescriptor unit, BlueprintFeature feat) =>
            CavalierTacticianRules.MayShare(Earned(unit, feat), unit != null && unit.Progression.Features.HasFact(feat));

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

        // Delivery of one paid cast. The recipients are decided first; then the caster's previous share ends (and only then); then each
        // recipient receives one new buff.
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
            var replaced = 0;
            foreach (var unit in units)
                foreach (var buff in SharesFrom(unit, caster).ToArray()) { buff.Remove(); replaced++; }
            var recipients = new List<string>();
            foreach (var unit in chosen)
            {
                var applied = unit.Descriptor.AddBuff(share, context, new Rounds(rounds).Seconds);
                recipients.Add(unit.UniqueId + (applied == null ? "(native refused)" : ""));
            }
            Report("cast " + feat.name + " by " + caster.UniqueId + " L" + level + " rounds=" + rounds + " replaced=" + replaced +
                " recipients=[" + string.Join(",", recipients) + "] refused=[" + string.Join(",", refused) + "]");
        }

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
            unit != null && suspended.TryGetValue(unit, out var depth) && depth.Value > 0 && depth.Frame == UnityEngine.Time.frameCount;

        internal static void Repair(UnitDescriptor unit)
        {
            if (unit == null || !suspended.TryGetValue(unit, out var depth) || depth.Value == 0 || depth.Frame == UnityEngine.Time.frameCount) return;
            depth.Value = 0;
            Report("repaired a stale level-up suspension on " + unit.Unit?.UniqueId);
            foreach (var holder in Holders(unit, null)) if (holder.IsSuspended) holder.ResumeHolder();
        }

        internal static void Suspend(UnitDescriptor unit)
        {
            if (unit == null) return;
            Repair(unit);
            var depth = suspended.GetOrCreateValue(unit);
            depth.Frame = UnityEngine.Time.frameCount;
            if (depth.Value++ > 0) return;
            foreach (var holder in Holders(unit, null)) holder.SuspendCarrier();
        }

        internal static void Resume(UnitDescriptor unit)
        {
            if (unit == null || !suspended.TryGetValue(unit, out var depth) || depth.Value == 0) return;
            if (--depth.Value > 0) return;
            foreach (var holder in Holders(unit, null)) holder.ResumeHolder();
        }

        // A preview copy is discarded after the level-up; its temporary facts are removed outright.
        internal static void StripPreview(UnitDescriptor preview)
        {
            if (preview == null) return;
            foreach (var holder in Holders(preview, null)) holder.Strip();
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

        bool ITacticianFacts<Fact>.HasFeat() => Owner.Progression.Features.HasFact(Feat);
        bool ITacticianFacts<Fact>.Holds(Fact fact) => fact != null && Owner.Progression.Features.HasFact(fact);
        Fact ITacticianFacts<Fact>.Add() { CavalierTacticianService.Mutating = true; try { return Owner.Progression.Features.AddFact(Feat, Context); } finally { CavalierTacticianService.Mutating = false; } }
        void ITacticianFacts<Fact>.Remove(Fact fact) { CavalierTacticianService.Mutating = true; try { Owner.Progression.Features.RemoveFact(fact); } finally { CavalierTacticianService.Mutating = false; } }

        private IEnumerable<ITacticianHolder<Fact>> Peers => CavalierTacticianService.Holders(Owner, Feat).Where(other => !ReferenceEquals(other, this));

        public override void OnFactActivate()
        {
            if (ReferenceEquals(Feat, null)) return;
            CavalierTacticianHolders.Acquire<Fact>(this, this, CavalierTacticianService.IsSuspended(Owner));
        }

        public override void OnFactDeactivate() => CavalierTacticianHolders.Release<Fact>(this, this, Peers);

        // Backstop: a level-up that threw before its resume (Harmony12 has no finalizer) leaves this holder suspended until the native
        // Commit turns the unit back on.
        public override void OnTurnOn()
        {
            if (m_Suspended && !ReferenceEquals(Feat, null) && !CavalierTacticianService.IsSuspended(Owner)) ResumeHolder();
        }

        public override void PostLoad()
        {
            base.PostLoad();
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

        public string GetReason() => "This teamwork feat was not earned through Tactician.";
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
