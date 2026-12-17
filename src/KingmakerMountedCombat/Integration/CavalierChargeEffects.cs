using System;
using System.Runtime.CompilerServices;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    internal sealed partial class MountedCombatController
    {
        // Bind after all admission/compensation sites. Only the controller can certify its live shell.
        private void ArmCavalierStrike(MountedPairAttackCommand command)
        {
            var owner = chargeOwner;
            var fact = CavalierChargeEffects.Source(owner.Rider);
            if (fact == null) return;
            command.Strike = new CavalierChargeEffects(command, owner.Rider, owner.Mount, owner.Target,
                owner.Generation, fact, () => !disposed && settings.EnableMountedCharge && !ChargeNativeWorldLoading &&
                    ReferenceEquals(chargeOwner, owner) && ReferenceEquals(command, owner.Command) &&
                    ReferenceEquals(activeCommand, command) && !owner.Ownership.CleanupRequested &&
                    !owner.AdmissionCompensation && !owner.NativeActionFailed && owner.Committed &&
                    ReferenceEquals(owner.Rider, relationship.Rider) && ReferenceEquals(owner.Mount, relationship.Mount) &&
                    ReferenceEquals(owner.Target, owner.Shell.Target?.Unit) && IsCurrentChargePair(owner) &&
                    owner.Generation == relationship.MountedPairGeneration &&
                    owner.AdmittedTurnBased == TurnBased.Controllers.CombatController.IsInTurnBasedCombat());
        }
    }

    internal sealed class CavalierChargeEffects
    {
        private readonly CavalierStrike strike;
        private readonly MountedPairAttackCommand command;
        private readonly UnitEntityData rider, mount;
        private readonly long generation;
        private readonly Func<bool> live;
        private readonly Fact source;
        private Buff root;
        // No reference from a handed-off buff back to a command, controller or old relationship.
        private static readonly ConditionalWeakTable<Buff, UnitEntityData> exempt = new ConditionalWeakTable<Buff, UnitEntityData>();
        // A live origin must go through Capture. A deserialized origin may bind only one root.
        private static readonly ConditionalWeakTable<MechanicsContext, object> issued = new ConditionalWeakTable<MechanicsContext, object>();
        [ThreadStatic] internal static CavalierChargeEffects Delivering;

        internal CavalierChargeEffects(MountedPairAttackCommand order, UnitEntityData rider, UnitEntityData mount,
            UnitEntityData target, long generation, Fact source, Func<bool> live)
        {
            command = order;
            this.rider = rider;
            this.mount = mount;
            this.generation = generation;
            this.source = source;
            this.live = live;
            strike = new CavalierStrike(rider, mount, target, order, generation);
        }

        internal static Fact Source(UnitEntityData unit)
        {
            var graph = CavalierChallengeService.ActiveGraph;
            if (graph == null || ReferenceEquals(graph.Charge, null) || unit?.Descriptor == null) return null;
            var feature = unit.Descriptor.GetFact(graph.Charge);
            return feature != null && CavalierStrike.Eligible(unit.Descriptor.Progression.GetClassLevel(graph.Class),
                feature.Active, true) ? feature : null;
        }

        private bool Current()
        {
            return strike.Pending && strike.CheckOwner(command.Executor, mount, command.Target, command, generation,
                !command.IsFinished && live() && rider.Descriptor.State.IsConscious && mount.Descriptor.State.IsConscious &&
                command.Target?.Descriptor.State.IsConscious == true && ReferenceEquals(source, Source(rider)));
        }

        // Native Buff.Context serializes its immediate parent, including the originating blueprint.
        // Only the admitted owner can issue this feature as the origin of the stock Charge fact.
        internal MechanicsContext CreateArmorOrigin(UnitEntityData actor)
        {
            if (!ReferenceEquals(actor, rider) || root != null || !Current()) return null;
            var origin = new MechanicsContext(rider, rider.Descriptor, source.Blueprint);
            issued.Add(origin, new object());
            return origin;
        }

        // The lease matched the buff collection and unique parent context before activation.
        internal void Capture(Buff buff)
        {
            if (!Current() || root != null) return;
            root = buff;
            exempt.Add(buff, rider);
        }

        // AddStatBonus.OnTurnOff already accepts a missing handle. The weak key follows this exact
        // native fact across deactivation/reactivation and handoff, independently of the strike.
        internal static bool ApplyStockArmor(AddStatBonus component)
        {
            if (!(component.Fact is Buff buff) || component.GetType() != typeof(AddStatBonus) ||
                component.Stat != StatType.AC || component.Value != -2 || (int)component.Descriptor != 0 ||
                component.ScaleByBasicAttackBonus) return true;
            if (!exempt.TryGetValue(buff, out var rider))
            {
                rider = RestoreArmorOwner(buff);
                if (rider == null) return true;
                exempt.Add(buff, rider);
            }
            return CavalierStrike.StockArmorApplies(ReferenceEquals(buff.Owner, rider.Descriptor), true);
        }

        // On a fresh load the original weak keys are gone. Recover only the armor lifetime.
        // A stock, on-foot or older unmarked buff cannot establish its mounted origin.
        private static UnitEntityData RestoreArmorOwner(Buff buff)
        {
            if (buff.Blueprint?.AssetGuid != MountedChargeBuffSurface.RootGuid) return null;
            var context = buff.Context;
            var origin = context?.ParentContext;
            if (origin == null || origin.ParentContext != null || issued.TryGetValue(origin, out _) ||
                !ReferenceEquals(context.AssociatedBlueprint, buff.Blueprint) ||
                ReferenceEquals(origin.AssociatedBlueprint, null) ||
                !ReferenceEquals(origin.AssociatedBlueprint, CavalierChallengeService.ActiveGraph?.Charge)) return null;
            var rider = buff.Owner?.Unit;
            if (rider == null || !ReferenceEquals(rider.Descriptor, buff.Owner) || buff.Owner.Progression == null ||
                !ReferenceEquals(origin.AssociatedBlueprint, Source(rider)?.Blueprint) ||
                !ReferenceEquals(context.MaybeOwner, rider) || !ReferenceEquals(origin.MaybeOwner, rider) ||
                !ReferenceEquals(context.MaybeCaster, rider) || !ReferenceEquals(origin.MaybeCaster, rider)) return null;
            issued.Add(origin, new object());
            return rider;
        }

        internal void Revoke() => strike.Revoke();

        internal void Contribute(RuleCalculateAttackBonus bonus, RuleAttackRoll roll)
        {
            var attack = roll.RuleAttackWithWeapon;
            if (attack == null || !ReferenceEquals(attack, command.LastAttackRule) || attack.IsAttackOfOpportunity ||
                !Current() || root == null || !root.Active || !ReferenceEquals(bonus.Initiator, roll.Initiator) ||
                !ReferenceEquals(bonus.Target, roll.Target) || !ReferenceEquals(bonus.Weapon, roll.Weapon) ||
                !ReferenceEquals(attack.Weapon, roll.Weapon) || !ReferenceEquals(attack.Initiator, roll.Initiator) ||
                !ReferenceEquals(attack.Target, roll.Target)) return;
            var delta = strike.Take(roll.Initiator, roll.Target, command, attack, command.LastAttackRule,
                roll.Weapon?.Blueprint?.IsMelee == true, attack.IsCharge, attack.IsAttackOfOpportunity);
            if (delta != 0) bonus.AddBonus(delta, source);
        }
    }
}
