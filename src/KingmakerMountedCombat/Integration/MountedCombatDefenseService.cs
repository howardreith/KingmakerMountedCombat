using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.Log;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // One attempt's distinguishing values, captured at the native boundary before any later rule can change them.
    internal sealed class MountedCombatDefenseRecord
    {
        internal string Rider, Mount, Attacker, Weapon, ResultBefore, ResultAfter, Mode, AbilityGuid;
        internal MountedCombatDefenseRefusal Refusal;
        internal MountedCombatDefenseCommitment Commitment;
        internal int AttackD20, AttackBonus, AttackResult, TargetAc, CheckD20, CheckStat, CheckBonus, CheckResult, CheckDc, Round, Frame;
        // Mounted Shield's addition to this check's native Bonus (already inside CheckBonus and CheckResult); 0 when none.
        internal int ShieldBonus;
        internal bool Attempted, Negated, CriticalBefore, CriticalAfter, AttackOfOpportunity, RiderTurn, Forced, ForcedHitContext;
        // A diagnostic planned total that no die from 1 to 20 could reach at the native roll: the die rolled naturally instead.
        internal bool PlannedUnattainable;
        // The native D20 + StatValue + Bonus before RollResult's SuccessBonus; CheckResult is the native final result.
        internal int CheckBaseResult;
        internal float SwiftBefore, SwiftAfter, MountSwiftBefore, MountSwiftAfter;
        internal MountedCombatDefenseState StateBefore, StateAfter;
        internal RuleAttackRoll Rule;
    }

    // The native charge for a borrowed or current Swift action. It is never run: an immediate action has no native
    // out-of-turn command (6E), so this only carries the Swift type through the unit's own UpdateCooldowns.
    internal sealed class MountedCombatReactionCommand : UnitCommand
    {
        internal MountedCombatReactionCommand() : base(CommandType.Swift) { }
        protected override ResultType OnAction() => ResultType.Success;
    }

    // Policy lives in MountedCombatDefensePolicy; this reads native facts and carries out what it decides. The transpiled
    // hook runs inside RuleAttackRoll.OnTrigger after the result and any native parry, before the sneak-attack mask and
    // the IAttackHandler event, so no damage, on-hit effect or log entry has seen the hit.
    internal sealed class MountedCombatDefenseService : IUnitNewCombatRoundHandler, IUnitCombatHandler, IDisposable
    {
        private static readonly System.Reflection.MethodInfo CriticalConfirmed = NativeSetter("IsCriticalConfirmed", 0x0600713C);
        private static readonly System.Reflection.MethodInfo CriticalRoll = NativeSetter("IsCriticalRoll", 0x0600713A);
        private const int SwiftRoundSeconds = 6;
        private const int RealTimeObservationFrames = 30;

        private readonly HorseCompanionBlueprintService blueprints;
        private readonly MountedWorldService world;
        private readonly MountedShieldService mountedShield;
        private readonly Func<bool> restorationPending;
        private readonly IModLogger logger;
        private bool resolving, disposed;
        private int nextObservationFrame;

        internal static MountedCombatDefenseService Current { get; private set; }
        internal bool Enabled { get; set; }
        internal int AttemptCount { get; private set; }
        internal int NegatedCount { get; private set; }
        internal int SwiftChargeCount { get; private set; }
        internal MountedCombatDefenseRecord LastRecord { get; private set; }
        // Test environment only: the final native check total one exact success, equality or failure row needs. The die is
        // chosen inside the native roll, after the stat value and every bonus (Mounted Shield's included) are fixed, so the
        // planned total is the check's actual RollResult. Null in ordinary play.
        internal Func<MountedCombatDefenseRecord, int?> ScenarioCheckTotal { get; set; }
        // The diagnostic caller asks that a planned total be injected only through a legal d20 (the Mounted Shield rows,
        // supplemental reviews PN12-F1, PN13-F5). Off, the historical Sprint 6 rows keep their recorded behavior unchanged.
        internal bool ScenarioLegalDieOnly { get; set; }
        internal event Action<MountedCombatDefenseRecord> Observed;

        internal MountedCombatDefenseService(HorseCompanionBlueprintService blueprints, MountedWorldService world, MountedShieldService mountedShield,
            Func<bool> restorationPending, IModLogger logger)
        {
            this.blueprints = blueprints ?? throw new ArgumentNullException(nameof(blueprints));
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.mountedShield = mountedShield ?? throw new ArgumentNullException(nameof(mountedShield));
            this.restorationPending = restorationPending ?? throw new ArgumentNullException(nameof(restorationPending));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            EventBus.Subscribe(this);
            Current = this;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (ReferenceEquals(Current, this)) Current = null;
            EventBus.Unsubscribe(this);
        }

        private static System.Reflection.MethodInfo NativeSetter(string property, int token)
        {
            var setter = typeof(RuleAttackRoll).GetProperty(property)?.GetSetMethod(true);
            if (setter == null || setter.MetadataToken != token)
                throw new MissingMethodException(typeof(RuleAttackRoll).FullName, property);
            return setter;
        }

        private bool Ready => Enabled && !disposed && blueprints.MountedCombatFeature != null;

        internal void ResolveAttack(RuleAttackRoll rule)
        {
            if (resolving || !Ready || !rule.IsHit) return;
            var pair = world.Pairs.FirstOrDefault(value => value.Relationship.State == RelationshipState.Mounted && ReferenceEquals(value.Relationship.Mount, rule.Target));
            var rider = pair?.Relationship.Rider;
            if (rider == null) return;
            // Exactly one attempt: this site runs once per attack rule, and a rule cannot be re-entered from its own check.
            resolving = true;
            try { Resolve(rule, rider, pair.Relationship.Mount); }
            catch (Exception exception) { logger.Exception("Mounted Combat reaction", exception); }
            finally { resolving = false; }
        }

        // The native current unit, or the mount during its own prepared share of the pair's turn.
        private bool OwnTurn(UnitEntityData unit, bool turnBased)
        {
            var turn = Game.Instance.TurnBasedCombatController?.CurrentTurn;
            return turnBased && turn != null && (turn.Status == TurnController.TurnStatus.Preparing || turn.IsActing || turn.IsEnding) &&
                (ReferenceEquals(turn.Unit, unit) || world.UnifiedTurn.IsPartnerTurn(unit, turn));
        }

        private static bool CanAct(UnitEntityData unit)
        {
            var state = unit.Descriptor.State;
            return state.IsConscious && state.CanAct && !state.IsHelpless;
        }

        // A class reaction's immediate action, on the same native Swift budget and debt as the check below. False spends nothing. In combat a
        // unit reacts only after its initiative. Outside combat (a trap) it can react too: the engine runs no Swift cooldown there, so the
        // six-second window alone is the budget.
        internal bool TrySpendImmediate(UnitEntityData unit)
        {
            if (!Ready || unit?.Descriptor == null || restorationPending()) return false;
            ObserveRealTime(unit);
            var fighting = unit.IsInCombat;
            var turnBased = fighting && CombatController.IsInTurnBasedCombat();
            var before = ReadState(unit);
            MountedCombatDefenseCommitment commitment;
            return MountedCombatDefensePolicy.EvaluateImmediate(CanAct(unit) && (!fighting || unit.CombatState.CanActInCombat), turnBased, OwnTurn(unit, turnBased),
                !fighting || unit.HasSwiftAction(), before, out commitment) == MountedCombatDefenseRefusal.None &&
                Apply(unit, before, MountedCombatDefensePolicy.CommitImmediate(before, commitment));
        }

        private void Resolve(RuleAttackRoll rule, UnitEntityData rider, UnitEntityData mount)
        {
            ObserveRealTime(rider);
            var turnBased = CombatController.IsInTurnBasedCombat();
            var riderTurn = OwnTurn(rider, turnBased);
            var attackResult = (int)rule.Roll + rule.AttackBonus;
            // AbilityExecutionContext.TriggerRule sets the rule's Reason to the casting context before the roll. Its one producer is
            // the cutscene command CommandUnitCastSpell; AbilityDeliverProjectile then overwrites the result with Hit after this rule.
            var ability = rule.Reason?.Context as AbilityExecutionContext;
            var before = ReadState(rider);
            var record = new MountedCombatDefenseRecord {
                Rider = rider.UniqueId, Mount = mount.UniqueId, Attacker = rule.Initiator.UniqueId, Weapon = rule.Weapon?.Blueprint?.name,
                Rule = rule, AbilityGuid = ability?.AbilityBlueprint?.AssetGuid, ForcedHitContext = ability?.ForceAlwaysHit == true, ResultBefore = rule.Result.ToString(), Mode = turnBased ? "TB" : "RT", AttackD20 = rule.Roll, AttackBonus = rule.AttackBonus,
                AttackResult = attackResult, TargetAc = rule.TargetAC, CriticalBefore = rule.IsCriticalConfirmed, RiderTurn = riderTurn,
                AttackOfOpportunity = rule.RuleAttackWithWeapon?.IsAttackOfOpportunity == true, SwiftBefore = rider.CombatState.Cooldown.SwiftAction, MountSwiftBefore = mount.CombatState.Cooldown.SwiftAction,
                Round = Game.Instance.TurnBasedCombatController?.RoundNumber ?? 0, Frame = Time.frameCount, StateBefore = before };
            var facts = new MountedCombatDefenseFacts {
                WouldHit = true, HasNumericAttackResult = !rule.AutoHit && (int)rule.Roll > 0, AttackForcedToHit = record.ForcedHitContext, OwnsFeat = rider.Descriptor.Progression.Features.HasFact(blueprints.MountedCombatFeature),
                PreferenceOn = PreferenceOn(rider),
                RiderCanAct = CanAct(rider) && rider.CombatState.CanActInCombat,
                RiderFlatFooted = Rulebook.Trigger(new RuleCheckTargetFlatFooted(rule.Initiator, rider)).IsFlatFooted,
                TurnBased = turnBased, RiderTurn = riderTurn, SwiftAvailable = rider.HasSwiftAction(), State = before };
            MountedCombatDefenseCommitment commitment;
            record.Refusal = MountedCombatDefensePolicy.Evaluate(facts, out commitment);
            record.Commitment = commitment;
            if (record.Refusal == MountedCombatDefenseRefusal.None)
            {
                // Committed before the roll: a failed check still spends the use and the action.
                if (Apply(rider, before, MountedCombatDefensePolicy.Commit(before, commitment))) RollCheck(rule, rider, mount, record);
                else record.Refusal = MountedCombatDefenseRefusal.RiderCannotAct;
            }
            record.ResultAfter = rule.Result.ToString();
            record.CriticalAfter = rule.IsCriticalConfirmed;
            record.SwiftAfter = rider.CombatState.Cooldown.SwiftAction;
            record.MountSwiftAfter = mount.CombatState.Cooldown.SwiftAction;
            record.StateAfter = ReadState(rider);
            LastRecord = record;
            Observed?.Invoke(record);
        }

        private void RollCheck(RuleAttackRoll rule, UnitEntityData rider, UnitEntityData mount, MountedCombatDefenseRecord record)
        {
            record.Attempted = true;
            AttemptCount++;
            var planned = ScenarioCheckTotal?.Invoke(record);
            record.Forced = planned.HasValue;
            // The DC is the first passing result, so the native pass/fail and its log line agree with the strict rule.
            // The game's difficulty setting adjusts other DCs, not an attack result.
            var dc = record.AttackResult + 1;
            var check = planned.HasValue ? new ControlledSkillCheck(rider, dc, planned.Value, ScenarioLegalDieOnly) : new RuleSkillCheck(rider, StatType.SkillMobility, dc);
            check.IgnoreDifficultyBonusToDC = true;
            // Mounted Shield: the rider's eligible shield amount joins this one rule's native Bonus before it is triggered, so
            // the native roll, its log entry and the strict comparison below all include it. The use is already committed, so
            // a fault here costs only the addition, never the check.
            try { record.ShieldBonus = mountedShield.ContributeToCheck(check, rider, mount); }
            catch (Exception exception) { logger.Exception("Mounted Shield check contribution", exception); }
            Rulebook.Trigger<RuleSkillCheck>(check);
            // A planned total no legal die could reach is never injected (supplemental review PN12-F1): the die rolled naturally,
            // the use stays committed as native spending requires, and the record says the measurement was unattainable.
            if (check is ControlledSkillCheck controlled && controlled.Unattainable) { record.Forced = false; record.PlannedUnattainable = true; }
            // Forced only when the override actually supplied the die (native OnTrigger can take 10 without rolling; review PN14-F3).
            if (check is ControlledSkillCheck supplied && !supplied.Supplied) record.Forced = false;
            record.CheckBaseResult = check.D20 + check.StatValue + (int)check.Bonus;
            record.CheckD20 = check.D20; record.CheckStat = check.StatValue; record.CheckBonus = (int)check.Bonus; record.CheckResult = check.RollResult; record.CheckDc = check.DC;
            record.Negated = MountedCombatDefensePolicy.Negates(check.RollResult, record.AttackResult);
            if (record.Negated)
            {
                // AttackResult.Parried is the engine's own negated hit: IsHit is false, so a melee resolve deals no damage. A
                // projectile has no Parried path, and a triggered Duelist parry that failed must not read as its own success
                // (its riposte and log entry key on Parried), so those take the ordinary miss. A negated critical also stops
                // threatening its critical-only triggers.
                rule.SetFake(rule.Weapon.Blueprint.IsMelee && rule.Parry?.IsTriggered != true ? AttackResult.Parried : AttackResult.Miss);
                var no = new object[] { false };
                CriticalConfirmed.Invoke(rule, no);
                CriticalRoll.Invoke(rule, no);
                NegatedCount++;
            }
            ReportToLog(rider, record);
        }

        // Native RuleSkillCheck.OnTrigger sets StatValue and then rolls; every handler's Bonus was added before OnTrigger. The
        // die is the planned total less exactly those two, so RollResult (D20 + StatValue + Bonus) is the planned total, when a
        // legal die (1..20) reaches it; otherwise the native die rolls and the check reports it was unattainable (PN12-F1).
        private sealed class ControlledSkillCheck : RuleSkillCheck
        {
            private readonly int plannedTotal;
            private readonly bool legalDieOnly;
            internal bool Unattainable { get; private set; }
            internal bool Supplied { get; private set; }
            internal ControlledSkillCheck(UnitEntityData unit, int dc, int plannedTotal, bool legalDieOnly) : base(unit, StatType.SkillMobility, dc)
            { this.plannedTotal = plannedTotal; this.legalDieOnly = legalDieOnly; }
            protected override RollEntry RollD20()
            {
                int die;
                if (PlannedDie(plannedTotal, StatValue, (int)Bonus, out die) || !legalDieOnly) { Supplied = true; return die; }
                Unattainable = true;
                return base.RollD20();
            }
        }

        // The die that makes D20 + StatValue + Bonus equal the planned total, when it is a legal d20 result.
        internal static bool PlannedDie(int plannedTotal, int statValue, int bonus, out int die)
        {
            die = plannedTotal - statValue - bonus;
            return die >= 1 && die <= 20;
        }

        private void ReportToLog(UnitEntityData rider, MountedCombatDefenseRecord record)
        {
            var text = "Mounted Combat: " + rider.CharacterName + " rolls Mobility " + record.CheckResult +
                (record.ShieldBonus > 0 ? " (Mounted Shield +" + record.ShieldBonus + ")" : "") + " against attack " + record.AttackResult +
                (record.Negated ? " and negates the hit on the mount." : "; the hit stands.");
            logger.Info(text);
            try { Game.Instance.UI?.BattleLogManager?.LogView?.AddLogEntry(text, new Color32(52, 40, 28, 255), LogChannel.Combat); }
            catch (Exception exception) { logger.Exception("Mounted Combat log entry", exception); }
        }

        private bool PreferenceOn(UnitEntityData rider)
        {
            var toggle = rider.Descriptor.ActivatableAbilities.GetFact(blueprints.MountedCombatToggle) as ActivatableAbility;
            return toggle == null || toggle.IsOn;
        }

        // A timed one counts until its native end. The engine takes it off later: at its next buff tick, in turn-based combat only on the
        // owner's turn, and in both cases after the hooks here. The clock is the one native buffs end by.
        internal MountedCombatDefenseState ReadState(UnitEntityData rider)
        {
            var now = CombatController.IsInTurnBasedCombat() ? Game.Instance.TurnBasedCombatController.TurnStartTime : Game.Instance.TimeController.GameTime;
            bool Holds(BlueprintBuff blueprint)
            {
                foreach (var fact in rider.Descriptor.Buffs.RawFacts)
                    if (ReferenceEquals(fact.Blueprint, blueprint) && fact is Buff buff && (buff.IsPermanent || buff.EndTime > now)) return true;
                return false;
            }
            return new MountedCombatDefenseState { Spent = Holds(blueprints.MountedCombatSpentBuff), Owed = Holds(blueprints.MountedCombatOwedBuff), Window = Holds(blueprints.MountedCombatWindowBuff) };
        }

        private bool Apply(UnitEntityData rider, MountedCombatDefenseState before, MountedCombatDefenseTransition transition)
        {
            // A debt that stays owed beside its window has the same end.
            var due = transition.ChargeSwift;
            transition = MountedCombatDefensePolicy.Settle(transition, Fighting(rider));
            var held = due && !transition.ChargeSwift;
            var after = transition.State;
            if (held && before.Owed) { rider.Descriptor.Buffs.RemoveFact(blueprints.MountedCombatOwedBuff); before.Owed = false; }
            if (!SetBuff(rider, blueprints.MountedCombatSpentBuff, before.Spent, after.Spent, null) ||
                !SetBuff(rider, blueprints.MountedCombatOwedBuff, before.Owed, after.Owed, held ? TimeSpan.FromSeconds(SwiftRoundSeconds) : (TimeSpan?)null) ||
                !SetBuff(rider, blueprints.MountedCombatWindowBuff, before.Window, after.Window, TimeSpan.FromSeconds(SwiftRoundSeconds)))
                return false;
            if (transition.ChargeSwift)
            {
                // The unit's own native writer, as a Swift command's start would call it.
                rider.UpdateCooldowns(new MountedCombatReactionCommand());
                SwiftChargeCount++;
            }
            return true;
        }

        private bool SetBuff(UnitEntityData rider, BlueprintBuff blueprint, bool present, bool wanted, TimeSpan? duration)
        {
            if (present == wanted) return true;
            if (!wanted) { rider.Descriptor.Buffs.RemoveFact(blueprint); return true; }
            var applied = rider.Descriptor.Buffs.AddBuff(blueprint, rider, duration);
            if (applied != null)
            {
                // A dispel is not one of the rule's renewals.
                applied.IsNotDispelable = true;
                return true;
            }
            logger.Warning("The native rule refused Mounted Combat state " + blueprint.name + " on " + rider.UniqueId + ".");
            return false;
        }

        // IsInTurnBasedCombat also reads false during a cutscene, which is not the mode changing.
        private bool RealTimeObservable => !CombatController.IsInTurnBasedCombat() && Game.Instance.CurrentMode != GameModeType.Cutscene && !restorationPending();

        private void ObserveRealTime(UnitEntityData rider)
        {
            if (!RealTimeObservable) return;
            var state = ReadState(rider);
            if (state.Spent || state.Owed) Apply(rider, state, MountedCombatDefensePolicy.RealTimeObserved(state, Fighting(rider)));
        }

        // A combatant whose fight the engine has prepared (cooldowns cleared, initiative rolled).
        private static bool Fighting(UnitEntityData unit) => unit.IsInCombat && unit.CombatState.Prepared;

        // The exact moments such state meets a real-time fight, before any command of it: the fight was just prepared for this unit, or the
        // mode changed for everyone. Both come from native methods this mod already observes; Update covers what is left (a loaded world).
        internal void ObserveFight(UnitEntityData unit) => Observe(() => { if (unit?.Descriptor != null) ObserveRealTime(unit); });
        internal void ObserveMode() => Observe(() => { if (Game.Instance.Player != null && RealTimeObservable) ObserveUnits(); });

        private void Observe(Action settle)
        {
            if (!Ready) return;
            try { settle(); }
            catch (Exception exception) { logger.Exception("Mounted Combat fight state", exception); }
        }

        // Turn-based state carried into real time needs its window started; nothing else depends on this cadence.
        internal void Update()
        {
            if (!Ready) return;
            // A restored world is looked at as soon as it is whole.
            if (restorationPending()) nextObservationFrame = 0;
            if (Time.frameCount < nextObservationFrame) return;
            nextObservationFrame = Time.frameCount + RealTimeObservationFrames;
            if (Game.Instance?.Player != null && RealTimeObservable) ObserveUnits();
        }

        // Every unit that holds such state: a class reaction can belong to a pet, an ally or a summoned creature as well.
        private void ObserveUnits()
        {
            List<UnitEntityData> unsettled = null;
            foreach (var unit in Game.Instance.State.Units)
            {
                if (unit?.Descriptor?.Buffs == null || !unit.IsInGame) continue;
                foreach (var fact in unit.Descriptor.Buffs.RawFacts)
                {
                    if (!ReferenceEquals(fact.Blueprint, blueprints.MountedCombatSpentBuff) && !ReferenceEquals(fact.Blueprint, blueprints.MountedCombatOwedBuff)) continue;
                    (unsettled ?? (unsettled = new List<UnitEntityData>())).Add(unit);
                    break;
                }
            }
            if (unsettled != null) foreach (var unit in unsettled) ObserveRealTime(unit);
        }

        public void HandleNewCombatRound(UnitEntityData unit)
        {
            // In real time this event only follows a Standard cooldown. The turn-based event is the unit's native
            // preparation, after its cooldowns were cleared.
            if (!Ready || !CombatController.IsInTurnBasedCombat() || unit?.Descriptor == null) return;
            var state = ReadState(unit);
            if (state.Any) Apply(unit, state, MountedCombatDefensePolicy.RiderTurnPrepared(state));
        }

        public void HandleUnitJoinCombat(UnitEntityData unit) { }

        // Leaving combat is no renewal: a rejoin or the next encounter can start within the same six seconds. What is owed stays
        // owed beside a native window. A world being replaced is the archive's, not this rider's.
        public void HandleUnitLeaveCombat(UnitEntityData unit)
        {
            if (!Ready || unit?.Descriptor == null || restorationPending() || LoadingProcess.Instance?.IsLoadingInProcess == true) return;
            try
            {
                var state = ReadState(unit);
                if (state.Spent || state.Owed) Apply(unit, state, MountedCombatDefensePolicy.RealTimeObserved(state, false));
            }
            catch (Exception exception) { logger.Exception("Mounted Combat combat-end state", exception); }
        }
    }
}
