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
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // What the cavalier has used in this fight. A hidden permanent buff saved with him (it also outlasts his death), so a load, a mode
    // change or a revival gives nothing back; the party's leaving combat removes it.
    internal sealed class CavalierFlameCombat : BuffLogic, IPartyCombatHandler
    {
        [JsonProperty] public bool Rolled;
        [JsonProperty] public bool Daunted;
        [JsonProperty] public bool Blazed;

        internal static CavalierFlameCombat Of(UnitDescriptor owner, BlueprintBuff blueprint, bool create)
        {
            var buff = owner.Buffs.GetBuff(blueprint);
            if (buff == null && create && (buff = owner.AddBuff(blueprint, owner.Unit)) != null) buff.IsNotDispelable = true;
            return buff?.Get<CavalierFlameCombat>();
        }

        public void HandlePartyCombatStateChanged(bool inCombat) { if (!inCombat) Buff.Remove(); }
    }

    // +10 feet of speed on the unit that really moves: the mount while the cavalier rides, otherwise the cavalier. The modifier is
    // never saved: the engine turns facts off before it writes a save, and the owning component closes this in OnTurnOff.
    internal sealed class CavalierMoverSpeed
    {
        private static readonly List<CavalierMoverSpeed> live = new List<CavalierMoverSpeed>();
        private readonly UnitDescriptor owner;
        private readonly GameLogicComponent source;
        private ModifiableValue.Modifier modifier;
        private Vector3 start;
        internal UnitEntityData Mover { get; private set; }
        internal bool HasMoved => (Mover.Position - start).magnitude > CavalierFlameRules.MovedMeters;

        internal CavalierMoverSpeed(UnitDescriptor owner, GameLogicComponent source)
        {
            this.owner = owner;
            this.source = source;
            live.Add(this);
            Follow();
        }

        // Every frame of ordinary play (CompositionRoot.Update): mounting and dismounting move the bonus, never double it.
        internal static void Reconcile()
        {
            for (var index = live.Count - 1; index >= 0; index--) live[index].Follow();
        }

        private void Follow()
        {
            var pair = MountedCombatDefenseService.Current?.Mounted(owner.Unit);
            var now = pair != null && ReferenceEquals(pair.Rider, owner.Unit) ? pair.Mount : owner.Unit;
            if (ReferenceEquals(now, Mover)) return;
            modifier?.Remove();
            Mover = now;
            start = now.Position;
            modifier = now.Stats.Speed.AddModifier(CavalierFlameRules.SpeedBonusFeet, source, ModifierDescriptor.None);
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
    // for a unit that is not yet prepared; a rejoining unit's repeated result is marked as overridden in turn-based play.
    internal sealed class CavalierFoolhardyRush : OwnedGameLogicComponent<UnitDescriptor>, IUnitInitiativeHandler
    {
        public BlueprintBuff Rush, Combat;

        public void HandleUnitRollsInitiative(RuleInitiativeRoll rule)
        {
            if (!ReferenceEquals(rule.Initiator, Owner.Unit) || rule.IsOverriden) return;
            var combat = CavalierFlameCombat.Of(Owner, Combat, true);
            if (combat == null || combat.Rolled) return;
            combat.Rolled = true;
            if (CavalierFlameRules.GrantsRush(rule.D20)) CavalierFlameWindow.Open<CavalierRush>(Owner, Rush);
        }
    }

    // The Rush itself: no flat-footedness from waiting to act until the first action, and +10 feet for the first move. The window is the
    // first turn in turn-based combat, or the first six seconds in real time.
    internal sealed class CavalierRush : CavalierFlameWindow, ITargetRulebookHandler<RuleCheckTargetFlatFooted>, IUnitCommandStartHandler, IUnitCommandEndHandler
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

        // A native command walks its unit into place first and starts afterwards, so a move shows at the next start or end.
        public void HandleUnitCommandDidStart(UnitCommand command)
        {
            if (ReferenceEquals(command.Executor, Owner.Unit) && !(command is UnitAttackOfOpportunity)) Acted = true;
            Observe(command);
        }

        public void HandleUnitCommandDidEnd(UnitCommand command) => Observe(command);

        private void Observe(UnitCommand command)
        {
            if (speed != null && ReferenceEquals(command.Executor, speed.Mover) && speed.HasMoved)
            {
                Moved = true;
                Acted |= ReferenceEquals(speed.Mover, Owner.Unit);
                speed.Close();
                speed = null;
            }
            if (Acted && Moved) Buff.Remove();
        }
    }

    // Level 8, on the feature: after his own confirmed melee critical hit is complete, one native demoralize per foe in range that sees
    // him, for one immediate action through the Mounted Combat accounting. Nothing is spent without an eligible foe.
    internal sealed class CavalierDauntingSuccess : RuleInitiatorLogicComponent<RuleAttackWithWeapon>
    {
        public BlueprintBuff Preference, Combat;
        public ActionList Demoralize;

        public override void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }

        public override void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
            var rider = Owner.Unit;
            if (evt.AttackRoll?.IsCriticalConfirmed != true || !evt.AttackRoll.IsHit || evt.Weapon?.Blueprint.IsMelee != true || !rider.IsInCombat ||
                !Owner.Buffs.HasFact(Preference) || CavalierFlameCombat.Of(Owner, Combat, false)?.Daunted == true) return;
            var foes = Game.Instance.State.Units.Where(unit => CavalierGlorious.Legal(rider, unit) && Sees(unit, rider)).ToArray();
            if (foes.Length == 0 || MountedCombatDefenseService.Current?.TrySpendImmediate(rider) != true) return;
            var combat = CavalierFlameCombat.Of(Owner, Combat, true);
            if (combat != null) combat.Daunted = true;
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

        // Difficult terrain is a native condition that halves a unit's speed; it has no path cost. A mounted charge takes its range and
        // pace from the mount's combat speed, so that one halving is undone for it there and nowhere else. The native floor of 5 feet
        // is not raised.
        internal static float ChargeSpeedMps(UnitEntityData mount)
        {
            var speed = mount.CombatSpeedMps;
            if (!mount.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain) || speed <= GameConsts.MinUnitSpeedMps || Game.Instance.CurrentlyLoadedArea.IsCapital) return speed;
            var pair = MountedCombatDefenseService.Current?.Mounted(mount);
            return pair != null && ReferenceEquals(pair.Mount, mount) && pair.Rider.Descriptor.Buffs.Enumerable.Any(buff => buff.Active && buff.Get<CavalierBlaze>() != null) ? speed * 2f : speed;
        }
    }

    // The standard action: once per fight, for as many rounds as the Charisma modifier (at least one).
    internal sealed class CavalierBlazeLogic : AbilityCustomLogic, IAbilityAvailabilityProvider
    {
        public BlueprintBuff Blaze, Combat;

        public bool IsAvailableFor(AbilityData ability) =>
            ability.Caster.Unit.IsInCombat && CavalierFlameCombat.Of(ability.Caster, Combat, false)?.Blazed != true;
        public string GetReason() => "Blaze of Glory can be used once in each combat.";

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context.Caster;
            var combat = CavalierFlameCombat.Of(caster.Descriptor, Combat, true);
            if (!caster.IsInCombat || combat == null || combat.Blazed) yield break;
            combat.Blazed = true;
            var buff = caster.Descriptor.AddBuff(Blaze, context, CavalierFlameRules.BlazeRounds(caster.Stats.Charisma.Bonus).Rounds().Seconds);
            if (buff != null) buff.IsNotDispelable = true;
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }
}
