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
using Kingmaker.UnitLogic.Commands.Base;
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
        [JsonProperty] public bool Delayed;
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
            !Entered || Current == null || ReferenceEquals(Current.Unit, Owner.Unit) || IsDelayed);

        protected bool IsDelayed => Delayed || turn?.Status == TurnController.TurnStatus.Delayed;

        // A save between a delay and the next turn keeps the delay; one during his turn finds the rebuilt turn again (Resume).
        public override void PreSave()
        {
            base.PreSave();
            Delayed = IsDelayed;
        }

        // NativeCombatTurnPersistence rebuilt the running turn without starting it: a window entered in it follows the new object.
        internal static void Resume(TurnController restored)
        {
            if (restored?.Unit?.Descriptor == null) return;
            foreach (var window in restored.Unit.Descriptor.Buffs.Enumerable.Select(buff => buff.Get<CavalierFlameWindow>()).Where(window => window?.Entered == true)) window.turn = restored;
        }

        public void HandleTurnStarted(UnitEntityData unit)
        {
            var current = Current;
            if (!TurnBased || current == null) return;
            var own = ReferenceEquals(current.Unit, Owner.Unit);
            // A mount is prepared inside its rider's turn; that is not a turn of its own.
            if (own && !ReferenceEquals(unit, Owner.Unit)) return;
            switch (CavalierFlameRules.OnTurnStarted(Entered, own, ReferenceEquals(current, turn), IsDelayed))
            {
                case FlameWindowStep.Enter: Entered = true; Delayed = false; turn = current; OnEntered(); break;
                case FlameWindowStep.Rearm: Entered = Delayed = false; turn = null; break;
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

        [NonSerialized] internal bool WaitingForWorld;
        [NonSerialized] internal bool Available;

        // The native expiry and original list of eligible targets travel with
        // this fact. Its holder separately witnesses the saved offer. A fact
        // with no matching record is never an entitlement on its own.
        internal string Receipt(long ticks)
        {
            var game = Game.Instance;
            var unit = Owner.Unit;
            var end = Buff.EndTime.Ticks;
            if (string.IsNullOrEmpty(Targets) || Count < 0 || Count >= int.MaxValue / CavalierFlameRules.BonusPerContinuation ||
                ticks < 0 || ticks > game.Player.GameTime.Ticks || end <= ticks ||
                end - ticks > TimeSpan.FromSeconds(TurnBased ? 12 : 6).Ticks ||
                string.IsNullOrEmpty(game.Player.GameId) || string.IsNullOrEmpty(game.CurrentlyLoadedArea?.AssetGuidThreadSafe) ||
                string.IsNullOrEmpty(unit.UniqueId) || !unit.IsInCombat || unit.Descriptor.State.IsDead ||
                !ReferenceEquals(Buff.MaybeContext?.MaybeCaster, unit) || Buff.IsPermanent || Buff.IsSuppressed ||
                !Buff.Active) return null;
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}", game.Player.GameId, game.CurrentlyLoadedArea.AssetGuidThreadSafe,
                unit.UniqueId, ticks, end, Count, TurnBased, Entered, IsDelayed, Targets);
        }

        public override void PostLoad()
        {
            base.PostLoad();
            Available = false;
            if (!CavalierChallengeService.Enabled) Buff.RemoveAfterDelay();
            else WaitingForWorld = CavalierChallengeService.PendingLoad = true;
        }

        internal void Resolve(long ticks, bool alone)
        {
            WaitingForWorld = false;
            try
            {
                Available = alone && Buff.IsTurnedOn && Live &&
                    ReferenceEquals(CavalierChallengeService.FlameChainOf(Owner.Unit)?.Offer, Buff.Blueprint) &&
                    CavalierChallengeService.SaveOwner(Owner.Unit)?.HasOffer(Receipt(ticks)) == true;
            }
            finally { if (!Available) Buff.RemoveAfterDelay(); }
        }
    }

    // A running chain is a different state from an unused timed offer. Its mark and the caster must attest the same continuation.
    internal sealed class CavalierGloriousSpree : BuffLogic, IInitiatorRulebookHandler<RuleCalculateWeaponStats>, ITargetRulebookHandler<RuleCalculateAC>
    {
        public BlueprintBuff Mark;
        [JsonProperty] private int count;
        [JsonProperty] private string sourceId;
        [NonSerialized] private Buff mark;
        [NonSerialized] internal bool WaitingForWorld;

        internal void Bind(int value, Buff source)
        {
            var component = source?.Get<CavalierChallengeMark>();
            if (component == null) { Buff.RemoveAfterDelay(); return; }
            count = value;
            sourceId = component.CastId;
            mark = source;
        }

        internal bool Matches(CavalierChallengeMark owner, int depth) => WaitingForWorld && Buff.Active && Buff.IsTurnedOn && Buff.IsPermanent && !Buff.IsSuppressed &&
            ReferenceEquals(Buff.MaybeContext?.MaybeCaster, Owner.Unit) &&
            ReferenceEquals(Buff.Context.SourceAbility, owner.Buff.Context.SourceAbility) &&
            count > 0 && count <= int.MaxValue / CavalierFlameRules.BonusPerContinuation && count == depth && sourceId == owner.CastId;

        internal void Resolve(Buff source)
        {
            WaitingForWorld = false;
            mark = source;
            if (source == null) Buff.RemoveAfterDelay();
        }
        internal int CountFor(Buff source) => source != null && ReferenceEquals(mark, source) ? count : 0;

        private UnitEntityData Target => mark != null && ReferenceEquals(CavalierChallengeService.Current.SourceOf(Owner.Unit.UniqueId), mark) ?
            CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark) : null;

        // Inside the weapon statistics of the one attack on the mark, so an attack nested in it (a cleave) never has the bonus.
        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            var target = evt.AttackWithWeapon?.Target;
            if (evt.Weapon?.Blueprint.IsMelee != true || target == null || !ReferenceEquals(Target, target)) return;
            evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalDamage.AddModifier(CavalierFlameRules.DamageBonus(count), this, ModifierDescriptor.Morale));
        }

        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }

        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            if (!ReferenceEquals(evt.Initiator, Owner.Unit) && Target != null) evt.AddBonus(-CavalierFlameRules.ArmorPenalty(count), Fact);
        }

        public void OnEventDidTrigger(RuleCalculateAC evt) { }

        public override void PostLoad()
        {
            base.PostLoad();
            mark = null;
            if (string.IsNullOrEmpty(sourceId) || count <= 0 || !CavalierChallengeService.Enabled) Buff.RemoveAfterDelay();
            else WaitingForWorld = CavalierChallengeService.PendingLoad = true;
        }
    }

    // On the level 1 feature: recognizes the cavalier's own qualifying blow and owns the chain's two buffs. Native announces each damage
    // rule right after applying it, so the hit points seen at the last announcement (or at the start of a damage rule) are the ones
    // this rule took away, whatever damage was nested in it. The blow that takes the mark from positive to 0 or below decides once,
    // there and then: the mark and its adjustments end and the alternatives are captured. Nothing dealt afterwards is the mark's.
    internal sealed class CavalierGloriousChain : OwnedGameLogicComponent<UnitDescriptor>, IGlobalRulebookHandler<RuleDealDamage>, IDamageHandler, IUnitBuffHandler, IPartyCombatHandler, ISceneHandler
    {
        public BlueprintBuff Mark, Offer, Spree;

        [NonSerialized] private int hitPoints;

        private bool IsMark(UnitEntityData unit) => unit != null && ReferenceEquals(CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark), unit);

        public void OnEventAboutToTrigger(RuleDealDamage evt) { if (IsMark(evt.Target)) hitPoints = evt.Target.HPLeft; }
        public void OnEventDidTrigger(RuleDealDamage evt) { }

        public void HandleDamageDealt(RuleDealDamage evt)
        {
            var foe = evt.Target;
            if (!IsMark(foe)) return;
            var before = hitPoints;
            hitPoints = foe.HPLeft;
            if (!CavalierFlameRules.IsDrop(ReferenceEquals(evt.AttackRoll?.Initiator, Owner.Unit), evt.IsFake, evt.IsDot, evt.Damage, before, hitPoints)) return;
            var count = Owner.Buffs.GetBuff(Spree)?.Get<CavalierGloriousSpree>().CountFor(CavalierChallengeService.Current.SourceOf(Owner.Unit.UniqueId) as Buff) ?? 0;
            var targets = Game.Instance.State.Units.Where(unit => !ReferenceEquals(unit, foe) && CavalierGlorious.Legal(Owner.Unit, unit)).Select(unit => unit.UniqueId).ToArray();
            CavalierChallengeService.EndOwn(Owner.Unit, Mark, CavalierChallengeLedger.CloseReason.TargetUnconscious);
            Clear();
            if (targets.Length == 0 || !Owner.State.IsConscious || !Owner.Unit.IsInCombat) return;
            var offer = CavalierFlameWindow.Open<CavalierGloriousOffer>(Owner, Offer);
            if (offer == null) return;
            offer.Count = count;
            offer.Targets = CavalierFlameRules.Capture(targets);
            offer.Available = true;
        }

        // Any new mark of this cavalier ends the old chain: a paid opener starts again at zero, and a continuation has already read
        // the offer it consumes.
        public void HandleBuffDidAdded(Buff buff)
        {
            if (ReferenceEquals(buff.Blueprint, Mark) && ReferenceEquals(CavalierChallengeService.Current.SourceOf(Owner.Unit.UniqueId), buff)) Clear();
        }

        public void HandleBuffDidRemoved(Buff buff)
        {
            if (ReferenceEquals(buff.Blueprint, Mark) && Owner.Buffs.GetBuff(Spree)?.Get<CavalierGloriousSpree>()?.CountFor(buff) > 0) Owner.Buffs.GetBuff(Spree).Remove();
        }

        public void HandlePartyCombatStateChanged(bool inCombat) { if (!inCombat) Clear(); }
        public void OnAreaBeginUnloading() => Clear();
        public void OnAreaDidLoad() { }

        public override void OnFactDeactivate()
        {
            base.OnFactDeactivate();
            if (Owner.Unit?.HoldingState != null && !IsReapplying) Clear();
        }

        private void Clear()
        {
            Owner.Buffs.GetBuff(Offer)?.Remove();
            Owner.Buffs.GetBuff(Spree)?.Remove();
        }
    }

    internal static class CavalierGlorious
    {
        // A foe the cavalier could be offered or may take now: hostile, visible, natively targetable, in this fight, staying conscious (as
        // the next native life tick will decide, so Ferocity below 0 hit points counts) and within 15 feet of the space he occupies.
        internal static bool Legal(UnitEntityData cavalier, UnitEntityData unit) =>
            unit != null && !ReferenceEquals(unit, cavalier) && unit.IsInGame && !unit.Destroyed && !unit.ShouldBeDestroyed &&
            cavalier.IsInCombat && unit.IsInCombat && CavalierChargeEffects.StaysConscious(unit) && cavalier.IsEnemy(unit) && unit.IsVisibleForPlayer && !UnitCommand.CommandTargetUntargetable(cavalier, unit) &&
            CavalierShroud.FromSpaceOf(cavalier, body => CavalierFlameRules.Within(CavalierFlameRules.RangeFeet, body.DistanceTo(unit), body.Corpulence + unit.Corpulence));
    }

    // The continuation: an ordinary swift ability without a resource, offered only while an offer stands, against the foes captured at
    // the drop that are still legal. The engine spends the swift action.
    internal sealed class CavalierGloriousLogic : AbilityCustomLogic, IAbilityTargetChecker, IAbilityAvailabilityProvider, IAbilityVisibilityProvider, ICavalierGuardedCast
    {
        public BlueprintBuff Mark, Offer, Spree;

        private CavalierGloriousOffer Standing(UnitDescriptor caster)
        {
            var offer = caster?.Buffs.GetBuff(Offer)?.Get<CavalierGloriousOffer>();
            return offer != null && offer.Available && offer.Live ? offer : null;
        }

        public bool IsAvailableFor(AbilityData ability) => Standing(ability.Caster) != null;
        public bool IsAbilityVisible(AbilityData ability) => Standing(ability.Caster) != null;
        public string GetReason() => "The cavalier has not just brought down the target of his challenge.";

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
