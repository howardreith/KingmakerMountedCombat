using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Controllers.Combat;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 02A: the native Challenge service. The live mark buff (one per caster, on the target, carrying the caster's
    // context) is the source of truth; the ledger mirrors it for the hooks and the Demanding source set, is reconciled from the buffs
    // before each ruling and discarded when the session changes. Paired persistence may allow combat saves.
    // After loading, the caster and target must agree on the same native source. Native commands own both costs.
    internal static partial class CavalierChallengeService
    {
        internal static readonly CavalierChallengeLedger Ledger = new CavalierChallengeLedger();

        // Set by the composition root: anomalies (a committed Challenge whose mark could not start, a stale ledger entry) are reported.
        private static Action<string> report;
        internal static bool Enabled { get; private set; }

        private static Func<CavalierClassGraph> readGraph;
        internal static CavalierClassGraph ActiveGraph => Enabled ? readGraph?.Invoke() : null;
        private static Func<object> readSession;
        private static Func<IEnumerable<UnitEntityData>> readUnits;
        internal static IEnumerable<UnitEntityData> Units => readUnits?.Invoke() ?? Enumerable.Empty<UnitEntityData>();
        internal static Action<Buff> ScheduleRemoval { get; private set; } = DeferRemoval;
        private static void DeferRemoval(Buff buff) => buff.RemoveAfterDelay();

        internal static void Start(Action<string> reporter, Func<CavalierClassGraph> graph) => Start(reporter, graph, () => Game.Instance?.Player,
            () => Game.Instance?.State?.Units, DeferRemoval);

        internal static void Start(Action<string> reporter, Func<CavalierClassGraph> graph, Func<object> player, Func<IEnumerable<UnitEntityData>> units, Action<Buff> defer)
        {
            readGraph = graph;
            readSession = player;
            readUnits = units;
            ScheduleRemoval = defer;
            report = reporter;
            Ledger.ReportHookFault = (hook, error) => reporter?.Invoke("Cavalier Challenge " + hook + " subscriber failed: " + error);
            Enabled = true;
        }

        private static object session;

        internal static string Id(UnitEntityData unit) => unit?.UniqueId;
        internal static void Report(string text) => report?.Invoke(text);

        // The game's Player state is replaced by each load: a new one starts a new session and the mirror of the old one is dropped.
        internal static CavalierChallengeLedger Current
        {
            get
            {
                var player = readSession?.Invoke();
                if (!ReferenceEquals(player, session)) { Ledger.Reset(); session = player; }
                return Ledger;
            }
        }

        internal static void Stop(BlueprintBuff mark)
        {
            Enabled = false;
            PendingLoad = false;
            var units = readUnits?.Invoke();
            if (mark != null && units != null)
            {
                foreach (var unit in units.ToArray())
                {
                    var buffs = unit.Descriptor?.Buffs;
                    if (buffs == null) continue;
                    foreach (var buff in buffs.Enumerable.Where(value => ReferenceEquals(value.Blueprint, mark)).ToArray())
                        buff.Remove();
                }
            }
            Ledger.Reset();
            CavalierOpportunity.Clear();
            session = null;
            readGraph = null;
            readSession = null;
            readUnits = null;
            ScheduleRemoval = DeferRemoval;
            Ledger.ReportHookFault = null;
            report = null;
        }

        internal static UnitEntityData LiveMarkOf(UnitEntityData caster, BlueprintBuff mark)
        {
            if (!Enabled || caster == null || mark == null) return null;
            var buff = Current.SourceOf(Id(caster)) as Buff;
            if (buff == null) return null;
            var target = buff.Owner?.Unit;
            if (target != null && !target.Destroyed && !target.ShouldBeDestroyed && target.IsInGame &&
                ReferenceEquals(buff.Blueprint, mark) && ReferenceEquals(buff.MaybeContext?.MaybeCaster, caster) &&
                target.Descriptor.Buffs.Enumerable.Any(value => ReferenceEquals(value, buff))) return target;
            Current.CloseOwned(Id(caster), buff, CavalierChallengeLedger.CloseReason.Invalidated);
            return null;
        }

        internal static CavalierChallengeRules.ChallengeRefusal MayChallenge(UnitEntityData caster, UnitEntityData target, BlueprintBuff mark)
        {
            if (!Enabled || mark == null || caster == null || target == null || !target.IsInGame || target.Destroyed || target.ShouldBeDestroyed)
                return CavalierChallengeRules.ChallengeRefusal.InvalidIdentity;
            LiveMarkOf(caster, mark);
            if (PendingLoad && SaveOwner(caster)?.HasCheckpoint == true)
                return CavalierChallengeRules.ChallengeRefusal.MarkAlreadyActive;
            return Current.Evaluate(Id(caster), Id(target), 1, true, caster.IsEnemy(target), target.IsVisibleForPlayer, target.Descriptor.State.IsConscious);
        }

        // UnitHelper.AddBuff(..., MechanicsContext, TimeSpan?) uses null for the native permanent duration.
        // Activation binds the exact new buff. A rejected/partial delivery never owns a later caster's mark.
        internal static bool Begin(UnitEntityData caster, UnitEntityData target, BlueprintBuff mark, MechanicsContext context)
        {
            var refusal = MayChallenge(caster, target, mark);
            if (refusal == CavalierChallengeRules.ChallengeRefusal.None)
            {
                try
                {
                    var buff = target.Descriptor.AddBuff(mark, context, null);
                    if (buff != null && ReferenceEquals(Current.SourceOf(Id(caster)), buff)) return true;
                    buff?.Remove();
                }
                catch (Exception error)
                {
                    report?.Invoke("Native Challenge delivery fault for " + Id(caster) + " on " + Id(target) + ": " + error);
                    throw;
                }
            }
            report?.Invoke("Challenge delivery produced no mark for " + Id(caster) + " on " + Id(target) +
                " during native execution (" + (refusal == CavalierChallengeRules.ChallengeRefusal.None ? "native buff missing or inactive" : refusal.ToString()) + ").");
            return false;
        }

        // UnitCommand.Tick sets IsActed even when UnitUseAbility.OnAction returns Fail. At the controller's
        // earlier native interruption check, a now-invalid Challenge can still end without that debit.
        internal static bool ShouldInterrupt(UnitUseAbility command)
        {
            if (!Enabled || command == null || command.IsActed || command.Spell == null) return false;
            // Any ability that makes a Challenge mark: the Challenge itself, Knight's Challenge and a Glorious continuation.
            if (!command.Spell.Blueprint.ComponentsArray.Any(part => part is CavalierChallengeLogic || part is ICavalierGuardedCast)) return false;
            var caster = command.Executor;
            return caster == null || !ReferenceEquals(command.Spell.Caster?.Unit, caster) ||
                command.Target?.Unit == null || !command.Spell.CanTarget(command.Target) ||
                !command.Spell.IsAvailable || caster.CombatState.HasCooldownForCommand(command);
        }

        internal static void EndOwn(UnitEntityData caster, BlueprintBuff mark, CavalierChallengeLedger.CloseReason reason)
        {
            var buff = Current.SourceOf(Id(caster)) as Buff;
            if (buff == null || !ReferenceEquals(buff.Blueprint, mark) || !ReferenceEquals(buff.MaybeContext?.MaybeCaster, caster)) return;
            Current.CloseOwned(Id(caster), buff, reason);
            buff.Remove();
        }
    }

    // On the mark buff (the target holds one per caster): keeps the ledger in step with the buff and ends the mark on the target's
    // unconsciousness or death and at combat end, as native RemoveBuffIfPartyNotInCombat ends its buff (deferred removal).
    internal sealed partial class CavalierChallengeMark : BuffLogic, IUnitLifeStateChanged, IPartyCombatHandler, ISceneHandler, IInGameHandler, ITargetRulebookHandler<RuleCalculateAC>, ITargetRulebookHandler<RuleDealDamage>
    {
        public BlueprintFeature DemandingFeature;
        public BlueprintCharacterClass CavalierClass;

        [NonSerialized] private string casterId;
        [NonSerialized] private bool removalQueued;
        [NonSerialized] private RuleDealDamage fallingDamage;
        [NonSerialized] private int hitPointsAfterDamage;
        internal UnitEntityData Caster => Buff?.MaybeContext?.MaybeCaster;

        public void OnEventAboutToTrigger(RuleDealDamage evt) { }

        public void OnEventDidTrigger(RuleDealDamage evt)
        {
            var target = Owner.Unit;
            if (!ReferenceEquals(evt?.Target, target) || !ReferenceEquals(evt, target.LastHandledDamage)) return;
            hitPointsAfterDamage = target.HPLeft;
            fallingDamage = !evt.IsFake && evt.Damage > 0 && hitPointsAfterDamage <= 0 ? evt : null;
        }

        private void CloseDeath(UnitEntityData target)
        {
            var ledger = CavalierChallengeService.Current;
            if (!ReferenceEquals(ledger.SourceOf(casterId), Buff)) return;
            // The native life tick follows damage. A scripted kill, a changed damage record or intervening healing
            // has no attributable attack here. Unconsciousness already ended the mark if it occurred first.
            var damage = fallingDamage;
            if (damage != null && (target.Descriptor.State.ForceKill || target.Descriptor.State.MarkedForDeath ||
                !ReferenceEquals(target.LastHandledDamage, damage) || target.HPLeft != hitPointsAfterDamage)) damage = null;
            ledger.ReportDeath(target.UniqueId, CavalierChallengeService.Id(damage?.Initiator), damage?.AttackRoll);
        }

        // Every source's mark receives the same AC event. Visit the target's native buffs in collection order
        // and let only the first eligible instance modify this attack. A deferred removal loses ownership immediately.
        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            var target = Owner?.Unit;
            var attacker = evt?.Initiator;
            if (!CavalierChallengeService.Enabled || target == null || attacker == null || ReferenceEquals(attacker, target) ||
                !ReferenceEquals(evt.Target, target) || !target.IsInGame || target.Destroyed || target.ShouldBeDestroyed ||
                target.View == null || !Owner.State.IsConscious) return;
            foreach (var candidate in Owner.Buffs.Enumerable)
            {
                if (!ReferenceEquals(candidate.Blueprint, Buff.Blueprint) || !candidate.Active || !candidate.IsTurnedOn) continue;
                var source = candidate.MaybeContext?.MaybeCaster;
                if (source == null || ReferenceEquals(source, attacker) || !source.IsInGame || source.Destroyed ||
                    source.ShouldBeDestroyed || source.View == null || !ReferenceEquals(CavalierChallengeService.Current.SourceOf(source.UniqueId), candidate)) continue;
                var descriptor = source.Descriptor;
                if (!descriptor.State.IsConscious || !descriptor.Progression.Features.HasFact(DemandingFeature) ||
                    !CavalierChallengeRules.HasDemandingChallenge(descriptor.Progression.GetClassLevel(CavalierClass)) ||
                    !source.IsEnemy(target) || NativeActorCapability.Read(source).CanNotAttack || !source.IsEngage(target)) continue;
                if (ReferenceEquals(candidate, Buff)) evt.AddBonus(-CavalierChallengeRules.DemandingPenaltyFor(1), Fact);
                return;
            }
        }

        public void OnEventDidTrigger(RuleCalculateAC evt) { }

        public override void OnFactActivate()
        {
            base.OnFactActivate();
            if (removalQueued || WaitingForWorld) return;
            // Fact.Activate sets Active only after the initial OnFactActivate.
            // ActivateNewComponents can also call us on a loaded, already-active
            // fact whose component record was absent. That is not a delivery.
            // An already delivered fact can be deactivated and reactivated by
            // suppression even without a load. Never restart that cast's clock.
            if (Buff.Active || CastId != null || DidPostLoad == null || (bool)DidPostLoad.GetValue(Buff))
            {
                QueueRemoval();
                return;
            }
            casterId = CavalierChallengeService.Id(Caster);
            if (!CavalierChallengeService.Enabled || CavalierChallengeService.Current.Commit(
                casterId, CavalierChallengeService.Id(Owner.Unit), Buff) != CavalierChallengeRules.ChallengeRefusal.None)
                QueueRemoval();
            else StartMark();
        }

        public override void OnFactDeactivate()
        {
            base.OnFactDeactivate();
            if (CavalierChallengeService.Enabled && Owner?.State?.IsDead == true) CloseDeath(Owner.Unit);
            else CavalierChallengeService.Current.CloseOwned(casterId, Buff, CavalierChallengeLedger.CloseReason.Invalidated);
            fallingDamage = null;
        }

        public void OnAreaBeginUnloading() => End(CavalierChallengeLedger.CloseReason.Invalidated);
        public void OnAreaDidLoad() { }

        public void HandleObjectInGameChaged(EntityDataBase entityData)
        {
            var unit = entityData as UnitEntityData;
            if (unit != null && !unit.IsInGame && (ReferenceEquals(unit, Owner.Unit) || string.Equals(unit.UniqueId, casterId, StringComparison.Ordinal)))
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
            if (!inCombat) End(Owner.Unit.Descriptor.State.IsDead ? CavalierChallengeLedger.CloseReason.TargetDead : CavalierChallengeLedger.CloseReason.CombatEnded);
        }

        // The mark's state ends now (no bonus, no AC penalty, a new Challenge allowed); the buff itself leaves by the native deferred
        // removal, whose later deactivation finds nothing left to close.
        private void End(CavalierChallengeLedger.CloseReason reason)
        {
            if (reason == CavalierChallengeLedger.CloseReason.TargetDead) CloseDeath(Owner.Unit);
            else CavalierChallengeService.Current.CloseOwned(casterId, Buff, reason);
            fallingDamage = null;
            QueueRemoval();
        }

        private void QueueRemoval()
        {
            if (removalQueued) return;
            removalQueued = true;
            CavalierChallengeService.ScheduleRemoval(Buff);
        }
    }

    // On the caster's Challenge feature: +Cavalier level damage on the caster's own melee attacks (attacks of opportunity included)
    // against its live mark, inside that attack's own weapon statistics (an attack nested in it has its own), and -2 AC against every attacker except that mark. A pet or mount is its own initiator and never
    // reaches this handler; area effects are not weapon attacks.
    internal sealed partial class CavalierChallengeBonus : RuleInitiatorLogicComponent<RuleCalculateWeaponStats>, ITargetRulebookHandler<RuleCalculateAC>
    {
        public BlueprintBuff Mark;
        public BlueprintCharacterClass CavalierClass;

        public override void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            var target = evt?.AttackWithWeapon?.Target;
            var weapon = evt?.Weapon;
            if (target == null || weapon == null || !ReferenceEquals(CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark), target)) return;
            var bonus = CavalierChallengeService.Current.DamageBonus(CavalierChallengeService.Id(Owner.Unit), CavalierChallengeService.Id(target),
                Owner.Progression.GetClassLevel(CavalierClass), weapon.Blueprint.IsMelee, false, false);
            if (bonus > 0) evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalDamage.AddModifier(bonus, this, ModifierDescriptor.UntypedStackable));
        }

        public override void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }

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
            if (!CavalierChallengeService.Begin(caster, unit, Mark, context)) yield break;
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }
}
