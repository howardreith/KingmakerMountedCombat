using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    // An ability whose command is ended before the engine spends its action when it has become invalid (CavalierChallengeService).
    internal interface ICavalierGuardedCast { }

    // A buff on the cavalier that lasts through the end of his next turn in turn-based combat, or six seconds of game time in real
    // time. Game time stands still while paused. The native end time is the real-time deadline; in turn-based combat it is one round
    // later and only a fallback, because a native buff ends at the start of its owner's turn. Leaving turn-based mode restores the
    // six-second deadline, so a mode change never adds time. The public fields are saved by the engine with the fact.
    internal abstract class CavalierFlameWindow : BuffLogic, ITurnBasedModeHandler, ITurnBasedModeEnabledHandler
    {
        [JsonProperty] public bool TurnBased;
        [JsonProperty] public bool Entered;
        [NonSerialized] private TurnController turn;

        private static TurnController Current => Game.Instance.TurnBasedCombatController?.CurrentTurn;

        internal static T Open<T>(UnitDescriptor owner, BlueprintBuff blueprint) where T : CavalierFlameWindow
        {
            var turnBased = CombatController.IsInTurnBasedCombat();
            var buff = owner.AddBuff(blueprint, owner.Unit, (turnBased ? 2 : 1).Rounds().Seconds);
            var window = buff?.Get<T>();
            if (window == null) return null;
            buff.IsNotDispelable = true;
            window.TurnBased = turnBased;
            return window;
        }

        internal bool Live => Buff != null && Buff.Active && (!TurnBased ? Buff.TimeLeft > TimeSpan.Zero :
            !Entered || Current == null || ReferenceEquals(Current.Unit, Owner.Unit) || turn?.Status == TurnController.TurnStatus.Delayed);

        public void HandleTurnStarted(UnitEntityData unit)
        {
            var current = Current;
            if (!TurnBased || current == null) return;
            var own = ReferenceEquals(current.Unit, Owner.Unit);
            // A mount is prepared inside its rider's turn; that is not a turn of its own.
            if (own && !ReferenceEquals(unit, Owner.Unit)) return;
            switch (CavalierFlameRules.OnTurnStarted(Entered, own, ReferenceEquals(current, turn), turn?.Status == TurnController.TurnStatus.Delayed))
            {
                case FlameWindowStep.Enter: Entered = true; turn = current; OnEntered(); break;
                case FlameWindowStep.Rearm: Entered = false; turn = null; break;
                case FlameWindowStep.Close: Buff.Remove(); break;
            }
        }

        // The owner's next turn has begun.
        protected virtual void OnEntered() { }

        public void HandleTurnBasedModeStateChanged(bool enabled)
        {
            if (enabled || !TurnBased) return;
            TurnBased = false;
            Buff.EndTime -= 1.Rounds().Seconds;
            Owner.Buffs.UpdateNextEvent();
        }

        public void HandleSurpriseRoundStarted() { }
        public void HandleRoundStarted(int round) { }
        public void HandleUnitControlChanged(UnitEntityData unit) { }
        public void HandleUnitNotSurprised(UnitEntityData unit, RuleSkillCheck perceptionCheck) { }
    }

    // Pending: the one offer after a qualifying drop. It changes nothing by itself.
    internal sealed class CavalierGloriousOffer : CavalierFlameWindow
    {
        [JsonProperty] public int Count;
        [JsonProperty] public string Targets;

        // A saved offer without its targets names no one.
        public override void PostLoad()
        {
            base.PostLoad();
            if (string.IsNullOrEmpty(Targets) || Count < 0) Buff.RemoveAfterDelay();
        }
    }

    // Active with a count of one or more: the adjustments last exactly as long as the mark they were declared for, which is never
    // restored by a load (CavalierChallengeMark), so nothing here is saved.
    internal sealed class CavalierGloriousSpree : BuffLogic, IInitiatorRulebookHandler<RuleAttackWithWeapon>, ITargetRulebookHandler<RuleCalculateAC>
    {
        public BlueprintBuff Mark;
        [NonSerialized] private int count;
        [NonSerialized] private Buff mark;

        internal void Bind(int value, Buff source) { count = value; mark = source; }
        internal int CountFor(Buff source) => source != null && ReferenceEquals(mark, source) ? count : 0;

        private UnitEntityData Target => mark != null && ReferenceEquals(CavalierChallengeService.Current.SourceOf(Owner.Unit.UniqueId), mark) ?
            CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark) : null;

        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
        {
            if (evt.Weapon?.Blueprint.IsMelee != true || evt.Target == null || !ReferenceEquals(Target, evt.Target)) return;
            evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalDamage.AddModifier(CavalierFlameRules.DamageBonus(count), this, ModifierDescriptor.Morale));
        }

        public void OnEventDidTrigger(RuleAttackWithWeapon evt) { }

        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            if (!ReferenceEquals(evt.Initiator, Owner.Unit) && Target != null) evt.AddBonus(-CavalierFlameRules.ArmorPenalty(count), Fact);
        }

        public void OnEventDidTrigger(RuleCalculateAC evt) { }

        public override void PostLoad()
        {
            base.PostLoad();
            Buff.RemoveAfterDelay();
        }
    }

    // On the level 1 feature: recognizes the cavalier's own qualifying drop and owns the chain's two buffs. The alternatives are
    // captured with the damage; the offer follows when the foe's native life state changes, just after it, where the mark closes too.
    // Damage by anyone else in between, or healing above 0, voids the drop. A foe that fights on below 0 hit points has not fallen
    // and keeps its mark.
    internal sealed class CavalierGloriousChain : RuleInitiatorLogicComponent<RuleDealDamage>, IUnitLifeStateChanged, IUnitBuffHandler, IPartyCombatHandler, ISceneHandler
    {
        public BlueprintBuff Mark, Offer, Spree;

        [NonSerialized] private RuleDealDamage blow;
        [NonSerialized] private UnitEntityData dropped;
        [NonSerialized] private int before, count;
        [NonSerialized] private string[] targets;

        public override void OnEventAboutToTrigger(RuleDealDamage evt)
        {
            if (evt.Target == null || !evt.Target.Descriptor.State.IsConscious || !ReferenceEquals(CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark), evt.Target)) return;
            blow = evt;
            before = evt.Target.HPLeft;
        }

        public override void OnEventDidTrigger(RuleDealDamage evt)
        {
            if (!ReferenceEquals(blow, evt)) return;
            blow = null;
            if (before > 0) dropped = CavalierFlameRules.IsDrop(ReferenceEquals(evt.AttackRoll?.Initiator, Owner.Unit), evt.IsFake, evt.IsDot, evt.Damage, before, evt.Target.HPLeft) ? evt.Target : null;
            if (dropped == null) return;
            count = Owner.Buffs.GetBuff(Spree)?.Get<CavalierGloriousSpree>().CountFor(CavalierChallengeService.Current.SourceOf(Owner.Unit.UniqueId) as Buff) ?? 0;
            targets = Game.Instance.State.Units.Where(unit => CavalierGlorious.Legal(Owner.Unit, unit)).Select(unit => unit.UniqueId).ToArray();
        }

        public void HandleUnitLifeStateChanged(UnitEntityData unit, UnitLifeState prevLifeState)
        {
            if (dropped == null || !ReferenceEquals(unit, dropped) || unit.Descriptor.State.IsConscious) return;
            dropped = null;
            if (unit.HPLeft > 0 || !ReferenceEquals(unit.LastHandledDamage?.Initiator, Owner.Unit) || unit.Descriptor.State.ForceKill || unit.Descriptor.State.MarkedForDeath) return;
            Clear();
            if (targets.Length == 0 || !Owner.State.IsConscious || !Owner.Unit.IsInCombat) return;
            var offer = CavalierFlameWindow.Open<CavalierGloriousOffer>(Owner, Offer);
            if (offer == null) return;
            offer.Count = count;
            offer.Targets = CavalierFlameRules.Capture(targets);
        }

        // Any new mark of this cavalier ends the old chain: a paid opener starts again at zero, and a continuation has already read
        // the offer it consumes.
        public void HandleBuffDidAdded(Buff buff)
        {
            if (ReferenceEquals(buff.Blueprint, Mark) && ReferenceEquals(CavalierChallengeService.Current.SourceOf(Owner.Unit.UniqueId), buff)) Clear();
        }

        public void HandleBuffDidRemoved(Buff buff)
        {
            if (ReferenceEquals(buff.Blueprint, Mark) && Owner.Buffs.GetBuff(Spree)?.Get<CavalierGloriousSpree>().CountFor(buff) > 0) Owner.Buffs.GetBuff(Spree).Remove();
        }

        public void HandlePartyCombatStateChanged(bool inCombat) { if (!inCombat) End(); }
        public void OnAreaBeginUnloading() => End();
        public void OnAreaDidLoad() { }

        public override void OnFactDeactivate()
        {
            base.OnFactDeactivate();
            if (Owner.Unit?.HoldingState != null && !IsReapplying) End();
        }

        private void End() { dropped = null; Clear(); }

        private void Clear()
        {
            Owner.Buffs.GetBuff(Offer)?.Remove();
            Owner.Buffs.GetBuff(Spree)?.Remove();
        }
    }

    internal static class CavalierGlorious
    {
        // A foe the cavalier could be offered or may take now: conscious, hostile, visible, in this fight and within 15 feet.
        internal static bool Legal(UnitEntityData cavalier, UnitEntityData unit) =>
            unit != null && !ReferenceEquals(unit, cavalier) && unit.IsInGame && !unit.Destroyed && !unit.ShouldBeDestroyed &&
            cavalier.IsInCombat && unit.IsInCombat && unit.Descriptor.State.IsConscious && unit.HPLeft > 0 && cavalier.IsEnemy(unit) && unit.IsVisibleForPlayer &&
            CavalierFlameRules.Within(CavalierFlameRules.RangeFeet, cavalier.DistanceTo(unit), cavalier.Corpulence + unit.Corpulence);
    }

    // The continuation: an ordinary swift ability without a resource, offered only while an offer stands, against the foes captured at
    // the drop that are still legal. The engine spends the swift action.
    internal sealed class CavalierGloriousLogic : AbilityCustomLogic, IAbilityTargetChecker, IAbilityAvailabilityProvider, IAbilityVisibilityProvider, ICavalierGuardedCast
    {
        public BlueprintBuff Mark, Offer, Spree;

        private CavalierGloriousOffer Standing(UnitDescriptor caster)
        {
            var offer = caster?.Buffs.GetBuff(Offer)?.Get<CavalierGloriousOffer>();
            return offer != null && offer.Live ? offer : null;
        }

        public bool IsAvailableFor(AbilityData ability) => Standing(ability.Caster) != null;
        public bool IsAbilityVisible(AbilityData ability) => Standing(ability.Caster) != null;
        public string GetReason() => "No glorious challenge is offered.";

        public bool CanTarget(UnitEntityData caster, TargetWrapper target) =>
            target?.Unit != null && CavalierFlameRules.Captured(Standing(caster?.Descriptor)?.Targets, target.Unit.UniqueId) && CavalierGlorious.Legal(caster, target.Unit) &&
            CavalierChallengeService.MayChallenge(caster, target.Unit, Mark) == CavalierChallengeRules.ChallengeRefusal.None;

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context?.Caster;
            if (!CanTarget(caster, target)) yield break;
            var next = CavalierFlameRules.Next(Standing(caster.Descriptor).Count);
            // The new mark ends the offer (CavalierGloriousChain); a mark that could not start leaves the offer and its time as they were.
            if (!CavalierChallengeService.Begin(caster, target.Unit, Mark, context)) yield break;
            caster.Descriptor.AddBuff(Spree, context, null)?.Get<CavalierGloriousSpree>().Bind(next, CavalierChallengeService.Current.SourceOf(caster.UniqueId) as Buff);
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }
}
