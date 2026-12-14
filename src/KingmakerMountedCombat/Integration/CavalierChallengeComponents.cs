using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 02A: the native Challenge service. The live mark buff (one per caster, on the target, carrying the caster's
    // context) is the source of truth; the ledger mirrors it for the hooks and the Demanding source set, is reconciled from the buffs
    // before any answer that matters, and empties with each game session. No mark survives a load: saving is refused in combat and
    // a loaded mark ends (CavalierChallengeMark.PostLoad), so a load never restores a mark and never refreshes a use. The engine owns the swift action and the use: nothing here spends,
    // refunds or prepares anything.
    internal static class CavalierChallengeService
    {
        internal static readonly CavalierChallengeLedger Ledger = new CavalierChallengeLedger();

        // Set by the composition root: anomalies (a committed Challenge whose mark could not start, a stale ledger entry) are reported.
        internal static Action<string> Report;

        private static object session;

        internal static string Id(UnitEntityData unit) => unit?.UniqueId;

        // The game's Player state is replaced by each load: a new one starts a new session and the mirror of the old one is dropped.
        internal static CavalierChallengeLedger Current
        {
            get
            {
                var player = Game.Instance?.Player;
                if (!ReferenceEquals(player, session)) { Ledger.Reset(); session = player; }
                return Ledger;
            }
        }

        // The mod's teardown: nothing of this session's mirror is kept.
        internal static void Reset()
        {
            Ledger.Reset();
            session = null;
        }

        internal static bool IsMarkBuff(Buff buff, BlueprintBuff mark, UnitEntityData caster) =>
            buff != null && ReferenceEquals(buff.Blueprint, mark) && ReferenceEquals(buff.MaybeContext?.MaybeCaster, caster);

        internal static bool HasLiveMark(UnitEntityData caster, UnitEntityData target, BlueprintBuff mark) =>
            caster != null && target != null && mark != null && target.Descriptor.Buffs.Enumerable.Any(buff => IsMarkBuff(buff, mark, caster));

        private static UnitEntityData Find(string id) =>
            id == null ? null : Game.Instance?.State?.Units?.FirstOrDefault(unit => string.Equals(unit.UniqueId, id, StringComparison.Ordinal));

        // The caster's live mark: the ledger's answer if the target still holds this caster's buff; a stale entry closes.
        internal static UnitEntityData LiveMarkOf(UnitEntityData caster, BlueprintBuff mark)
        {
            var targetId = Current.MarkOf(Id(caster));
            if (targetId == null) return null;
            var target = Find(targetId);
            if (HasLiveMark(caster, target, mark)) return target;
            Current.Close(Id(caster), CavalierChallengeLedger.CloseReason.Invalidated);
            Report?.Invoke("Challenge: a stale mark of " + Id(caster) + " on " + targetId + " was closed (no live mark buff).");
            return null;
        }

        // C02A-1 before the cast. The swift action and the use are the engine's own availability checks (AbilityResourceLogic and
        // the swift command), so they are passed as available here and never re-decided.
        internal static CavalierChallengeRules.ChallengeRefusal MayChallenge(UnitEntityData caster, UnitEntityData target, BlueprintBuff mark)
        {
            if (caster == null || target == null) return CavalierChallengeRules.ChallengeRefusal.InvalidIdentity;
            LiveMarkOf(caster, mark);
            return Current.Evaluate(Id(caster), Id(target), 1, true, caster.IsEnemy(target), true, target.Descriptor.State.IsConscious);
        }

        // At delivery, after the engine's spend: the mark starts or nothing does. A refusal here is an anomaly, reported and never refunded.
        internal static bool Begin(UnitEntityData caster, UnitEntityData target, BlueprintBuff mark, MechanicsContext context)
        {
            LiveMarkOf(caster, mark);
            var refusal = !target.Descriptor.State.IsConscious ? CavalierChallengeRules.ChallengeRefusal.TargetNotConscious : Current.Commit(Id(caster), Id(target));
            if (refusal != CavalierChallengeRules.ChallengeRefusal.None)
            {
                Report?.Invoke("Challenge: the committed Challenge of " + Id(caster) + " on " + Id(target) + " started no mark (" + refusal + "); its cost stands.");
                return false;
            }
            if (target.Descriptor.AddBuff(mark, context, TimeSpan.FromDays(1)) != null) return true;
            Current.Close(Id(caster), CavalierChallengeLedger.CloseReason.Invalidated);
            Report?.Invoke("Challenge: the mark of " + Id(caster) + " on " + Id(target) + " was refused by the target; its cost stands.");
            return false;
        }

        // The mark buff became active (a new mark: a loaded buff is turned on, not activated, and ends at once): the ledger mirrors it.
        internal static void Applied(UnitEntityData caster, UnitEntityData target)
        {
            if (caster == null || target == null) return;
            if (Current.Restore(Id(caster), Id(target))) return;
            Current.Close(Id(caster), CavalierChallengeLedger.CloseReason.Invalidated);
            Current.Restore(Id(caster), Id(target));
        }

        // The mark buff ended: only this caster's mirrored mark on this target closes, with the reason its buff recorded.
        internal static void Removed(UnitEntityData caster, UnitEntityData target, CavalierChallengeLedger.CloseReason reason)
        {
            if (caster != null && Current.IsMarkOf(Id(caster), Id(target))) Current.Close(Id(caster), reason);
        }

        // The caster lost its Challenge (respec, removal): only its own mark ends.
        internal static void EndOwn(UnitEntityData caster, BlueprintBuff mark, CavalierChallengeLedger.CloseReason reason)
        {
            var target = LiveMarkOf(caster, mark);
            if (target == null) return;
            foreach (var buff in target.Descriptor.Buffs.Enumerable.Where(value => IsMarkBuff(value, mark, caster)).ToArray())
            {
                foreach (var logic in buff.SelectComponents<CavalierChallengeMark>()) logic.Close(reason);
                buff.Remove();
            }
            Current.Close(Id(caster), reason);
        }
    }

    // On the mark buff (the target holds one per caster): keeps the ledger in step with the buff and ends the mark on the target's
    // unconsciousness or death and at combat end, as native RemoveBuffIfPartyNotInCombat ends its buff (deferred removal).
    internal sealed class CavalierChallengeMark : BuffLogic, IUnitLifeStateChanged, IPartyCombatHandler
    {
        private CavalierChallengeLedger.CloseReason closing = CavalierChallengeLedger.CloseReason.Invalidated;

        private UnitEntityData Caster => Buff?.MaybeContext?.MaybeCaster;

        internal void Close(CavalierChallengeLedger.CloseReason reason) => closing = reason;

        public override void OnFactActivate()
        {
            base.OnFactActivate();
            CavalierChallengeService.Applied(Caster, Owner.Unit);
        }

        public override void OnFactDeactivate()
        {
            base.OnFactDeactivate();
            CavalierChallengeService.Removed(Caster, Owner.Unit, closing);
        }

        // A save cannot hold a fight in progress: a loaded mark ends, as native RemoveBuffIfPartyNotInCombat ends its buff on load.
        public override void PostLoad()
        {
            base.PostLoad();
            End(CavalierChallengeLedger.CloseReason.Invalidated);
        }

        public void HandleUnitLifeStateChanged(UnitEntityData unit, UnitLifeState prevLifeState)
        {
            if (unit != Owner.Unit) return;
            if (unit.Descriptor.State.IsDead) End(CavalierChallengeLedger.CloseReason.TargetDead);
            else if (!unit.Descriptor.State.IsConscious) End(CavalierChallengeLedger.CloseReason.TargetUnconscious);
        }

        public void HandlePartyCombatStateChanged(bool inCombat)
        {
            if (!inCombat) End(CavalierChallengeLedger.CloseReason.CombatEnded);
        }

        // The mark's state ends now (no bonus, no AC penalty, a new Challenge allowed); the buff itself leaves by the native deferred
        // removal, whose later deactivation finds nothing left to close.
        private void End(CavalierChallengeLedger.CloseReason reason)
        {
            closing = reason;
            CavalierChallengeService.Removed(Caster, Owner.Unit, reason);
            Buff.RemoveAfterDelay();
        }
    }

    // On the caster's Challenge feature: +Cavalier level damage on the caster's own melee attacks (attacks of opportunity included)
    // against its live mark, and -2 AC against every attacker except that mark. A pet or mount is its own initiator and never
    // reaches this handler; area effects are not weapon attacks.
    internal sealed class CavalierChallengeBonus : RuleInitiatorLogicComponent<RuleAttackWithWeapon>, ITargetRulebookHandler<RuleCalculateAC>
    {
        public BlueprintBuff Mark;
        public BlueprintCharacterClass CavalierClass;

        public override void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
        {
            var target = evt?.Target;
            var weapon = evt?.Weapon;
            if (target == null || weapon == null || !ReferenceEquals(CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark), target)) return;
            var bonus = CavalierChallengeService.Current.DamageBonus(CavalierChallengeService.Id(Owner.Unit), CavalierChallengeService.Id(target),
                Owner.Progression.GetClassLevel(CavalierClass), weapon.Blueprint.IsMelee, false, false);
            if (bonus > 0) evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalDamage.AddModifier(bonus, this, ModifierDescriptor.UntypedStackable));
        }

        public override void OnEventDidTrigger(RuleAttackWithWeapon evt) { }

        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            var attacker = evt?.Initiator;
            if (attacker == null || attacker == Owner.Unit || evt.Target != Owner.Unit) return;
            var mark = CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark);
            if (mark == null) return;
            var penalty = CavalierChallengeService.Current.CasterArmorPenalty(CavalierChallengeService.Id(Owner.Unit), CavalierChallengeService.Id(attacker));
            if (penalty > 0) evt.AddBonus(-penalty, Fact);
        }

        public void OnEventDidTrigger(RuleCalculateAC evt) { }

        public override void OnFactDeactivate()
        {
            base.OnFactDeactivate();
            if (Owner.Unit?.HoldingState == null || IsReapplying) return;
            CavalierChallengeService.EndOwn(Owner.Unit, Mark, CavalierChallengeLedger.CloseReason.CasterRemoved);
        }
    }

    // The Challenge ability: a swift, enemies-only ability whose cost (the swift action and one use) the engine spends. A target the
    // rules refuse (not hostile, not conscious, the caster itself, or while the caster's own mark is active) is never castable, so
    // a refused Challenge spends nothing.
    internal sealed class CavalierChallengeLogic : AbilityCustomLogic, IAbilityTargetChecker
    {
        public BlueprintBuff Mark;

        public bool CanTarget(UnitEntityData caster, TargetWrapper target) =>
            target?.Unit != null && CavalierChallengeService.MayChallenge(caster, target.Unit, Mark) == CavalierChallengeRules.ChallengeRefusal.None;

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context?.Caster;
            var unit = target?.Unit;
            if (caster == null || unit == null) yield break;
            if (!CavalierChallengeService.Begin(caster, unit, Mark, context)) yield break;
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }
}
