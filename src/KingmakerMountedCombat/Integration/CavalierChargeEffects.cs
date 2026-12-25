using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;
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
                    owner.AdmittedTurnBased == TurnBased.Controllers.CombatController.IsInTurnBasedCombat(),
                push => AfterMountStrike(owner, push));
        }

        // A bull rush that lands between the rider's blow and the mount's would carry the target out of the mount's reach and so take its
        // attack away. While the mount's strike beside the rider's is under way, the push waits for its blow.
        private Action pendingChargePush;

        private bool AfterMountStrike(ChargeOwner owner, Action push)
        {
            var strike = chargeMountStrike;
            if (strike == null || !strike.IsStarted || strike.IsFinished || strike.StrikeReleased) return false;
            pendingChargePush = () => { if (!disposed && relationship.State == RelationshipState.Mounted && IsCurrentChargePair(owner)) push(); };
            return true;
        }

        private void SettleChargePush()
        {
            var push = pendingChargePush;
            var strike = chargeMountStrike;
            if (push == null || strike != null && !strike.IsFinished && !strike.StrikeReleased) return;
            pendingChargePush = null;
            TryContain("Charge bull rush", push);
        }
    }

    // What the capstones learn about the one qualifying strike while its damage is calculated.
    internal sealed class CavalierQualifyingStrike
    {
        internal Kingmaker.RuleSystem.Rules.Damage.RuleCalculateDamage Calculation;
        // The weapon's critical multiplier as the engine left it after the target's immunities; 1 when the hit was not a critical.
        internal int Critical = 1;
        // Transfixing Charge's one extra roll of the weapon's dice, when the hit was a confirmed critical.
        internal Kingmaker.RuleSystem.Rules.Damage.BaseDamage ExtraDice;
        // The multiplier applied to this strike, or 0 when none was.
        internal int Multiplier;
    }

    internal sealed class CavalierChargeEffects
    {
        private readonly CavalierStrike strike;
        private readonly MountedPairAttackCommand command;
        private readonly UnitEntityData rider, mount;
        private readonly long generation;
        private readonly Func<bool> live;
        private readonly Func<Action, bool> afterMountStrike;
        private readonly Fact source;
        private Buff root;
        // No reference from a handed-off buff back to a command, controller or old relationship.
        private static readonly ConditionalWeakTable<Buff, UnitEntityData> exempt = new ConditionalWeakTable<Buff, UnitEntityData>();
        // A live origin must go through Capture. A deserialized origin may bind only one root.
        private static readonly ConditionalWeakTable<MechanicsContext, object> issued = new ConditionalWeakTable<MechanicsContext, object>();
        [ThreadStatic] internal static CavalierChargeEffects Delivering;

        internal CavalierChargeEffects(MountedPairAttackCommand order, UnitEntityData rider, UnitEntityData mount,
            UnitEntityData target, long generation, Fact source, Func<bool> live, Func<Action, bool> afterMountStrike)
        {
            command = order;
            this.rider = rider;
            this.mount = mount;
            this.generation = generation;
            this.source = source;
            this.live = live;
            this.afterMountStrike = afterMountStrike;
            strike = new CavalierStrike(rider, mount, target, order, generation);
        }

        // Set only across the isolated verification load. Capture the original, short-circuited
        // reads once. In particular, never ask a caster reference to resolve for a probe.
        internal sealed class ArmorInspection
        {
            internal Buff Root;
            internal UnitEntityData Rider, ChildOwner, ParentOwner, ChildCaster, ParentCaster;
            internal object Child, Parent, Graph;
            internal Fact Learned;
            internal int? Level;
            internal bool? Active, Progression, Applies;
            internal string Guard;
            internal UnitEntityData Failed(string name) { Guard = name; Applies = true; return null; }
        }
        internal static ArmorInspection Inspecting;

        internal static Fact Source(UnitEntityData unit, ArmorInspection sample = null)
        {
            var graph = CavalierChallengeService.ActiveGraph;
            if (graph == null || ReferenceEquals(graph.Charge, null) || unit?.Descriptor == null) return null;
            var feature = unit.Descriptor.GetFact(graph.Charge);
            if (feature == null) return null;
            int level = unit.Descriptor.Progression.GetClassLevel(graph.Class);
            bool active = feature.Active;
            if (sample != null) { sample.Learned = feature; sample.Level = level; sample.Active = active; }
            return CavalierStrike.Eligible(level, active, true) ? feature : null;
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
            bool applies = CavalierStrike.StockArmorApplies(ReferenceEquals(buff.Owner, rider.Descriptor), true);
            var sample = Inspecting;
            if (ReferenceEquals(sample?.Root, buff) && sample.Applies == null)
            {
                sample.Guard = applies ? "owner" : "accepted";
                sample.Applies = applies;
            }
            return applies;
        }

        // On a fresh load the original weak keys are gone. Recover only the armor lifetime.
        // A stock, on-foot or older unmarked buff cannot establish its mounted origin.
        private static UnitEntityData RestoreArmorOwner(Buff buff)
        {
            if (buff.Blueprint?.AssetGuid != MountedChargeBuffSurface.RootGuid) return null;
            var sample = Inspecting;
            if (sample != null && System.Threading.Interlocked.CompareExchange(ref sample.Root, buff, null) != null)
                sample = null;
            var context = buff.Context;
            var origin = context?.ParentContext;
            if (origin == null) return sample?.Failed("parent");
            if (origin.ParentContext != null) return sample?.Failed("nested");
            if (issued.TryGetValue(origin, out _)) return sample?.Failed("issued");
            var child = context.AssociatedBlueprint;
            if (sample != null) sample.Child = child;
            if (!ReferenceEquals(child, buff.Blueprint)) return sample?.Failed("child");
            var parent = origin.AssociatedBlueprint;
            if (sample != null) sample.Parent = parent;
            if (ReferenceEquals(parent, null)) return sample?.Failed("issuer");
            var graph = CavalierChallengeService.ActiveGraph?.Charge;
            if (sample != null) sample.Graph = graph;
            if (!ReferenceEquals(parent, graph)) return sample?.Failed("graph");
            var rider = buff.Owner?.Unit;
            if (sample != null) sample.Rider = rider;
            if (rider == null) return sample?.Failed("rider");
            if (!ReferenceEquals(rider.Descriptor, buff.Owner)) return sample?.Failed("descriptor");
            bool ready = buff.Owner.Progression != null;
            if (sample != null) sample.Progression = ready;
            if (!ready) return sample?.Failed("progression");
            if (!ReferenceEquals(parent, Source(rider, sample)?.Blueprint)) return sample?.Failed("feature");
            var link = context.MaybeOwner;
            if (sample != null) sample.ChildOwner = link;
            if (!ReferenceEquals(link, rider)) return sample?.Failed("childOwner");
            link = origin.MaybeOwner;
            if (sample != null) sample.ParentOwner = link;
            if (!ReferenceEquals(link, rider)) return sample?.Failed("parentOwner");
            link = context.MaybeCaster;
            if (sample != null) sample.ChildCaster = link;
            if (!ReferenceEquals(link, rider)) return sample?.Failed("childCaster");
            link = origin.MaybeCaster;
            if (sample != null) sample.ParentCaster = link;
            if (!ReferenceEquals(link, rider)) return sample?.Failed("parentCaster");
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
            if (delta == 0) return;
            bonus.AddBonus(delta, source);
            Qualify(attack);
        }

        // Cavalier Sprint 04. The one attack rule that received the mounted rider's charge bonus is the strike Mighty Charge and the
        // capstones act on: never a follow-up, an attack of opportunity, the mount's attack or another command. The weak key keeps no
        // command or unit alive, and nothing is saved.
        private static readonly ConditionalWeakTable<RuleAttackWithWeapon, CavalierQualifyingStrike> qualifying = new ConditionalWeakTable<RuleAttackWithWeapon, CavalierQualifyingStrike>();
        private RuleAttackWithWeapon struck;

        internal static CavalierQualifyingStrike Qualifying(RuleAttackWithWeapon attack, UnitEntityData attacker) =>
            attack != null && attacker != null && qualifying.TryGetValue(attack, out var strike) && ReferenceEquals(attack.Initiator, attacker) ? strike : null;
        internal static bool IsQualifying(RuleAttackWithWeapon attack, UnitEntityData attacker) => Qualifying(attack, attacker) != null;

        private void Qualify(RuleAttackWithWeapon attack)
        {
            struck = attack;
            qualifying.Add(attack, new CavalierQualifyingStrike());
            // Native RuleAttackRoll reads CriticalEdge after its attack bonus rule, so this reaches the current roll only. The native flag
            // doubles the interval once however many sources (Keen, Improved Critical) also set it.
            if (CavalierMightyCharge.Source(rider) != null) attack.WeaponStats.DoubleCriticalEdge = true;
        }

        // After the native action returned: its attack, damage and every reaction to them are complete and no delivery scope is open,
        // so a maneuver or a critical effect here cannot recurse into the strike. Both re-read the pair and the target as they are now.
        internal void Resolve()
        {
            var attack = struck;
            struck = null;
            if (attack?.AttackRoll == null || !attack.AttackRoll.IsHit) return;
            try
            {
                if (Standing(attack.Target) && !(CavalierMightyCharge.Preference(rider) == CavalierManeuver.BullRush && afterMountStrike(() => Push(attack))))
                    CavalierMightyCharge.Attempt(rider, mount, attack.Target, attack.Weapon);
                if (Standing(attack.Target)) CavalierCapstoneCharge.ResolveCritical(rider, Qualifying(attack, rider), attack.Target);
            }
            catch (Exception error) { CavalierChallengeService.Report("The charge strike's follow-up failed for " + rider.UniqueId + ": " + error); }
        }

        // The charge's own command has ended by now, so only the pair and the target are asked again.
        private void Push(RuleAttackWithWeapon attack)
        {
            if (Able(attack.Target)) CavalierMightyCharge.Attempt(rider, mount, attack.Target, attack.Weapon);
        }

        private bool Standing(UnitEntityData target) => live() && Able(target);

        private bool Able(UnitEntityData target) => StaysConscious(rider) && StaysConscious(mount) && target != null && target.IsInGame && !target.Destroyed && !target.ShouldBeDestroyed &&
            StaysConscious(target) && rider.IsEnemy(target);

        // The components of every active fact of a unit, whatever gave it: a feature, a buff or an item's enchantment.
        internal static IEnumerable<T> Active<T>(UnitEntityData unit) where T : class =>
            unit.Descriptor.Progression.Features.RawFacts.Concat(unit.Descriptor.Buffs.RawFacts).Concat(unit.Descriptor.Logic.RawFacts)
                .Where(fact => fact.Active).SelectMany(fact => fact.SelectComponents<T>());

        // The inputs of the native UnitLifeController tick, read without starting Ferocity.
        internal static bool StaysConscious(UnitEntityData unit)
        {
            var descriptor = unit.Descriptor;
            var state = descriptor.State;
            var drained = unit.Get<UnitPartNegativeLevels>()?.Count ?? 0;
            return CavalierChargeRules.StaysConscious(state.IsConscious,
                state.MarkedForDeath || state.ForceKill || state.HasCondition(UnitCondition.Petrified) || drained > 0 && drained >= descriptor.Progression.CharacterLevel,
                state.IsRegenerate, (state.Features.Ferocity || state.Features.HalfOrcFerocity) && (unit.Get<UnitPartFerocity>()?.Active ?? true),
                unit.Damage, unit.DamageNonLethal, unit.Stats.HitPoints.ModifiedValue, unit.Stats.Constitution.ModifiedValue);
        }
    }
}
