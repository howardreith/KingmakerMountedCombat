using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.ElementsSystem;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics.ContextData;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // +10 feet of speed on the unit that really moves: the mount while the cavalier rides, otherwise the cavalier. The modifier is
    // never saved: the engine turns facts off before it writes a save, and the owning component closes this in OnTurnOff.
    internal sealed class CavalierMoverSpeed
    {
        private static readonly List<CavalierMoverSpeed> live = new List<CavalierMoverSpeed>();
        private readonly UnitDescriptor owner;
        private readonly GameLogicComponent source;
        private ModifiableValue.Modifier modifier;
        private Vector3 last;
        private float walked;
        private bool walking;
        private bool voluntary;
        internal UnitEntityData Mover { get; private set; }

        // Whether a unit follows a path of its own: an order, an approach or a charge, whoever gave it and however it ends. A push moves
        // the unit without one. Replaced only by the detached gate, which has no views.
        internal static Func<UnitEntityData, bool> Walks = unit => unit.View != null && unit.View.AgentASP != null && unit.View.AgentASP.IsReallyMoving;

        // What the engine marks as not the player's to command: flight from fear, and the control it withholds for confusion, for attacking
        // the nearest and for a changed side. It moves such a unit by ordinary commands along ordinary paths.
        internal static bool Forced(UnitEntityData unit) => unit.Descriptor.State.IsPanicked || unit.PreventDirectControl;

        // The mover has walked and stopped again.
        internal bool FirstMoveDone => !walking && Walked;
        internal bool Walked => walked > CavalierFlameRules.MovedMeters;

        internal CavalierMoverSpeed(UnitDescriptor owner, GameLogicComponent source)
        {
            this.owner = owner;
            this.source = source;
            live.Add(this);
            Follow();
        }

        // Every frame of ordinary play (CompositionRoot.Update): mounting and dismounting move the bonus, never double it. Forced movement
        // neither has the Rush's bonus nor counts as its first move.
        internal static void Reconcile()
        {
            for (var index = live.Count - 1; index >= 0; index--)
            {
                var speed = live[index];
                speed.Follow();
                var walks = speed.voluntary && Walks(speed.Mover);
                var place = speed.Mover.Position;
                // The step that ends a path is still the path's.
                if (walks || speed.walking) speed.walked += (place - speed.last).magnitude;
                speed.walking = walks;
                speed.last = place;
                (speed.source as CavalierRush)?.ObserveMove();
            }
        }

        private void Follow()
        {
            var now = MountedPatchController.MountOf(owner.Unit) ?? owner.Unit;
            voluntary = !(source is CavalierRush) || !Forced(owner.Unit) && !Forced(now);
            if (!voluntary) walking = false;
            if (voluntary == (modifier != null) && ReferenceEquals(now, Mover)) return;
            modifier?.Remove();
            modifier = null;
            if (!ReferenceEquals(now, Mover))
            {
                Mover = now;
                // What was walked stays counted: the bonus is for one first move, not for one on each mover.
                last = now.Position;
                walking = false;
            }
            if (voluntary) modifier = now.Stats.Speed.AddModifier(CavalierFlameRules.SpeedBonusFeet, source, ModifierDescriptor.None);
        }

        internal void Close()
        {
            live.Remove(this);
            modifier?.Remove();
            modifier = null;
            Mover = null;
        }
    }

    // Level 2, on the feature: the natural die of the fight's first initiative roll decides, whatever the total. The engine rolls only
    // for a unit that is not yet prepared; a rejoining unit's repeated result is marked as overridden in turn-based play. The first
    // roll is a saved native resource renewed by CavalierCombatUse.
    internal sealed class CavalierFoolhardyRush : OwnedGameLogicComponent<UnitDescriptor>, IUnitInitiativeHandler
    {
        public BlueprintBuff Rush;
        public BlueprintAbilityResource Use;

        public void HandleUnitRollsInitiative(RuleInitiativeRoll rule)
        {
            if (!ReferenceEquals(rule.Initiator, Owner.Unit) || rule.IsOverriden || !Owner.Resources.HasEnoughResource(Use, 1)) return;
            Owner.Resources.Spend(Use, 1);
            // A Rush this unit did not see end belongs to an earlier fight.
            Owner.Buffs.GetBuff(Rush)?.Remove();
            if (CavalierFlameRules.GrantsRush(rule.D20)) CavalierFlameWindow.Open<CavalierRush>(Owner, Rush);
        }
    }

    // The Rush itself: no flat-footedness from waiting to act until the first action, and +10 feet for the first move. The window is the
    // first turn in turn-based combat, or the first six seconds in real time.
    internal sealed class CavalierRush : CavalierFlameWindow, ITargetRulebookHandler<RuleCheckTargetFlatFooted>, IUnitCommandStartHandler, IPartyCombatHandler
    {
        [JsonProperty] public bool Acted;
        [JsonProperty] public bool Moved;
        [NonSerialized] private CavalierMoverSpeed speed;

        public override void OnTurnOn()
        {
            base.OnTurnOn();
            if (!Moved) speed = new CavalierMoverSpeed(Owner, this);
        }

        public override void OnTurnOff()
        {
            base.OnTurnOff();
            // The engine turns facts off before it saves them: a first move under way is a used one.
            Moved |= speed?.Walked == true;
            speed?.Close();
            speed = null;
        }

        protected override void OnEntered() => Acted = true;

        // The native rule joins every cause with "or" and lets a handler waive two together: waiting to act and not having noticed the
        // attacker. Both are waived only when the attacker is noticed, so exactly the waiting goes. Being surprised is its own cause.
        public void OnEventAboutToTrigger(RuleCheckTargetFlatFooted evt)
        {
            var unit = Owner.Unit;
            if (!Acted && ReferenceEquals(evt.Target, unit) && unit.IsInCombat && unit.CombatState.IsWaitingInitiative && unit.Memory.Contains(evt.Initiator) &&
                Game.Instance.TurnBasedCombatController?.IsSurprised(unit) != true) evt.IgnoreVisibility = true;
        }

        public void OnEventDidTrigger(RuleCheckTargetFlatFooted evt) { }

        public void HandleUnitCommandDidStart(UnitCommand command)
        {
            if (!ReferenceEquals(command.Executor, Owner.Unit) || command is UnitAttackOfOpportunity || CavalierMoverSpeed.Forced(Owner.Unit)) return;
            Acted = true;
            End();
        }

        // The first voluntary move is over once the mover has followed a path and stopped. No command event says so in every case: a
        // mounted approach is stopped silently at striking distance, and a push is no path.
        internal void ObserveMove()
        {
            if (speed == null || !speed.FirstMoveDone) return;
            CloseMove();
            End();
        }

        private void CloseMove()
        {
            Moved = true;
            Acted |= ReferenceEquals(speed.Mover, Owner.Unit);
            speed.Close();
            speed = null;
        }

        private void End() { if (Acted && Moved) Buff.Remove(); }

        public void HandlePartyCombatStateChanged(bool inCombat) { if (!inCombat) Buff.Remove(); }
    }

    // Level 8, on the feature: after his own confirmed melee critical hit is complete, one native demoralize per foe in range that sees
    // him, for one immediate action through the Mounted Combat accounting. Nothing is spent without an eligible foe. A touch spell makes
    // its melee attack roll without a weapon attack; that one is complete when the engine has applied the ability's effect.
    internal sealed class CavalierDauntingSuccess : RuleInitiatorLogicComponent<RuleAttackWithWeapon>, IApplyAbilityEffectHandler
    {
        public BlueprintBuff Preference;
        public BlueprintAbilityResource Use;
        public ActionList Demoralize;

        public override void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }

        public override void OnEventDidTrigger(RuleAttackWithWeapon evt) => React(evt.AttackRoll, evt.Weapon);

        // Raised inside the delivery's own attack data. A touch carried by a weapon attack shares that attack's roll and belongs to it; a
        // projectile is no melee attack.
        public void OnAbilityEffectApplied(AbilityExecutionContext context)
        {
            var attack = ElementsContext.GetData<ContextAttackData>();
            var roll = attack?.AttackRoll;
            if (roll != null && roll.RuleAttackWithWeapon == null && attack.Projectile == null && ReferenceEquals(roll.Initiator, Owner.Unit)) React(roll, roll.Weapon);
        }

        public void OnTryToApplyAbilityEffect(AbilityExecutionContext context, TargetWrapper target) { }
        public void OnAbilityEffectAppliedToTarget(AbilityExecutionContext context, TargetWrapper target) { }

        private void React(RuleAttackRoll roll, Kingmaker.Items.ItemEntityWeapon weapon)
        {
            var rider = Owner.Unit;
            if (roll?.IsCriticalConfirmed != true || !roll.IsHit || weapon?.Blueprint.IsMelee != true || !rider.IsInCombat ||
                !Owner.Buffs.HasFact(Preference) || !Owner.Resources.HasEnoughResource(Use, 1)) return;
            var foes = Game.Instance.State.Units.Where(unit => CavalierGlorious.Legal(rider, unit) && Sees(unit, rider)).ToArray();
            if (foes.Length == 0 || MountedCombatDefenseService.Current?.TrySpendImmediate(rider) != true) return;
            Owner.Resources.Spend(Use, 1);
            foreach (var foe in foes) TryRunActionInContext(Demoralize, foe);
        }

        private static bool Sees(UnitEntityData viewer, UnitEntityData unit) =>
            !viewer.Descriptor.State.HasCondition(UnitCondition.Blindness) &&
            (!unit.Descriptor.State.HasCondition(UnitCondition.Invisible) || viewer.Descriptor.IsSeeInvisibility) && viewer.HasLOS(unit);
    }

    // Level 15, the buff: +10 feet on the mover, and the stock +2 of a charge attack completed to +4 unless Cavalier's Charge already
    // did so on that same roll.
    internal sealed class CavalierBlaze : BuffLogic, IInitiatorRulebookHandler<RuleAttackRoll>, IInitiatorRulebookHandler<RuleCalculateAttackBonus>
    {
        [NonSerialized] private CavalierMoverSpeed speed;
        [NonSerialized] private RuleAttackRoll roll;

        public override void OnTurnOn()
        {
            base.OnTurnOn();
            speed = new CavalierMoverSpeed(Owner, this);
        }

        public override void OnTurnOff()
        {
            base.OnTurnOff();
            speed?.Close();
            speed = null;
        }

        public void OnEventAboutToTrigger(RuleAttackRoll evt) => roll = evt;
        public void OnEventDidTrigger(RuleAttackRoll evt) => roll = null;

        // Inside the attack roll. Cavalier's Charge has decided before this rule is triggered (PairedActivationTranspilers.CavalierRoll).
        public void OnEventAboutToTrigger(RuleCalculateAttackBonus evt)
        {
            var attack = roll?.RuleAttackWithWeapon;
            if (attack == null || !ReferenceEquals(evt.Target, roll.Target) || !ReferenceEquals(evt.Weapon, roll.Weapon)) return;
            var bonus = CavalierFlameRules.ChargeTopUp(attack.IsCharge, attack.IsFirstAttack, attack.IsAttackOfOpportunity, evt.Weapon?.Blueprint.IsMelee == true,
                CavalierChargeEffects.IsQualifying(attack, Owner.Unit));
            if (bonus > 0) evt.AddBonus(bonus, Fact);
        }

        public void OnEventDidTrigger(RuleCalculateAttackBonus evt) { }

        private static readonly Func<UnitEntityData, float> SpeedModifier = (Func<UnitEntityData, float>)Delegate.CreateDelegate(typeof(Func<UnitEntityData, float>),
            typeof(UnitEntityData).GetMethod("CalculateSpeedModifier", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic));

        internal static bool IgnoresDifficultGround(UnitEntityData rider) =>
            rider != null && rider.Descriptor.Buffs.Enumerable.Any(buff => buff.Active && buff.Get<CavalierBlaze>() != null);

        // Difficult terrain is a native condition that halves a unit's speed; it has no path cost. A mounted charge takes its range and
        // pace from the mount's combat speed, so that one halving is left out for it there and nowhere else: every other penalty and then
        // the native floor of 5 feet apply as they do in UnitEntityData.CombatSpeedMps.
        internal static float ChargeSpeedMps(UnitEntityData mount)
        {
            if (!mount.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain) || Game.Instance.CurrentlyLoadedArea.IsCapital) return mount.CombatSpeedMps;
            var rider = MountedPatchController.RiderOf(mount);
            return IgnoresDifficultGround(rider) ?
                Math.Max(GameConsts.MinUnitSpeedMps, mount.Stats.Speed.Mps * SpeedModifier(mount) * 2f) : mount.CombatSpeedMps;
        }
    }

    // The standard action, for as many rounds as the Charisma modifier (at least one). Its one use in a fight is a native resource.
    internal sealed class CavalierBlazeLogic : AbilityCustomLogic
    {
        public BlueprintBuff Blaze;

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context.Caster;
            var buff = caster.Descriptor.AddBuff(Blaze, context, CavalierFlameRules.BlazeRounds(caster.Stats.Charisma.Bonus).Rounds().Seconds);
            if (buff != null) buff.IsNotDispelable = true;
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }
}
