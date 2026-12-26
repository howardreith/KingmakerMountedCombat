using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Combat;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;

// What the orders' offline world (CavalierOrderWorld.cs) needs for fights in which somebody falls, rolls initiative or walks, as the Order of
// the Flame's plans have them. Real here: the native initiative rule with the native waiting times, the native life decision, the native
// flat-footed rule, the product's follower of the first move and its one budget of swift and immediate actions. Stubbed by name: whether a
// unit walks, the speed penalties (difficult terrain alone), what follows a death, and the engine names a refusal would print.
public static partial class CavalierChassisProbe
{
    static class FlameWorld
    {
        public static readonly HashSet<object> Walking = new HashSet<object>();
        public static object Defense; static readonly UnitLifeController life = (UnitLifeController)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(UnitLifeController));
        public static bool Penalty(UnitEntityData __instance, ref float __result) { __result = __instance.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain) ? 0.5f : 1f; return false; }
        static void Left(UnitEntityData unit) { typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(unit.CombatState, false); EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitLeaveCombat(unit)); }
        static void Died(UnitEntityData unit, bool already) { }
        static bool Keep(object service, UnitEntityData unit, BlueprintBuff blueprint, bool present, bool wanted, TimeSpan? duration)
        {
            if (present == wanted) return true;
            if (!wanted) { unit.Descriptor.Buffs.GetBuff(blueprint).Remove(); return true; }
            return unit.Descriptor.Buffs.AddBuff(blueprint, unit, duration) != null;
        }
        static Type Product(string name) { return K("KingmakerMountedCombat.Integration." + name); }
        static object Empty(Type type) { return System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type); }

        // Before the registered graph is built: the call sites and the seams.
        public static void Install(Action<MethodBase, Type, string> stub, Action<MethodBase> calls, Action<string, Type, string> call, Game game)
        {
            Walking.Clear(); free = slowed = false; Type here = typeof(FlameWorld), speed = Product("CavalierMoverSpeed"), service = Product("MountedCombatDefenseService"), turns = Product("UnifiedMountedTurnCoordinator");
            call("UnitEntityData.LeaveCombat", here, "Left"); call("UnitLifeController.OnUnitDeath", here, "Died"); call("MountedCombatDefenseService.SetBuff", here, "Keep");
            foreach (MethodBase caller in new MethodBase[] { Native(typeof(UnitLifeController), "SetLifeState"), speed.GetMethod("Follow", F), service.GetMethod("Apply", F), typeof(Kingmaker.Designers.Mechanics.Facts.AttackOfOpportunityAttackBonus).GetMethod("OnEventAboutToTrigger", F) }) calls(caller);
            stub(Native(typeof(UnitEntityData), "CalculateSpeedModifier"), here, "Penalty");
            speed.GetField("Walks", F).SetValue(null, new Func<UnitEntityData, bool>(unit => Walking.Contains(unit)));
            object loader = Empty(typeof(Game).GetField("m_SceneLoader", F).FieldType); SetMember(loader, "CurrentlyLoadedArea", New<Kingmaker.Blueprints.Area.BlueprintArea>("Field")); typeof(Game).GetField("m_SceneLoader", F).SetValue(game, loader); typeof(Game).GetField("m_GameModes", F).SetValue(game, new Stack<Kingmaker.GameModes.GameMode>());
        }
        // With the graph: the product's one budget of swift and immediate actions with its own state buffs (nobody here has the Mounted Combat feat),
        // and the stock charge's buff in the shape of its 2.1.7b blueprint.
        public static void Furnish(Natives n)
        {
            Type service = Product("MountedCombatDefenseService"), library = Product("HorseCompanionBlueprintService"), turns = Product("UnifiedMountedTurnCoordinator");
            object prints = Empty(library), world = Empty(Product("MountedWorldService")), coordinator = Empty(turns); Defense = Empty(service);
            SetMember(prints, "mountedCombatFeature", New<BlueprintFeature>("MountedCombat"));
            foreach (string kind in new[] { "Spent", "Owed", "Window" }) { var buff = New<BlueprintBuff>("MountedCombat" + kind + "Buff"); buff.ComponentsArray = new BlueprintComponent[0]; buff.Stacking = StackingType.Replace; SetMember(prints, "mountedCombat" + kind + "Buff", buff); }
            SetMember(coordinator, "participants", Activator.CreateInstance(turns.GetField("participants", F).FieldType)); SetMember(world, "UnifiedTurn", coordinator);
            SetMember(Defense, "blueprints", prints); SetMember(Defense, "world", world); SetMember(Defense, "restorationPending", new Func<bool>(() => false)); SetMember(Defense, "logger", Recorder()); SetMember(Defense, "Enabled", true); Current(Defense);
            var charge = New<BlueprintBuff>("ChargeBuff"); charge.Stacking = StackingType.Replace; var bonus = New<Kingmaker.Designers.Mechanics.Facts.AttackOfOpportunityAttackBonus>("$ChargeBonus"); bonus.NotAttackOfOpportunity = true; bonus.AttackBonus = 1; bonus.Value = 2;
            var armor = New<Kingmaker.UnitLogic.FactLogic.AddStatBonus>("$ChargeArmor"); armor.Stat = StatType.AC; armor.Value = -2; charge.ComponentsArray = new BlueprintComponent[] { armor, bonus }; n.Add("f36da144a379d534cad8e21667079066", charge);
        }
        static void Current(object service) { Product("MountedCombatDefenseService").GetProperty("Current", F).GetSetMethod(true).Invoke(null, new[] { service }); }
        public static void Clear(UnitCombatState.Cooldowns c) { c.Initiative = c.StandardAction = c.MoveAction = c.SwiftAction = c.AttackOfOpportunity = 0f; }
        public static void Remove() { Current(null); Walking.Clear(); }

        // The engine's own decision whether somebody whose hit points are gone has fallen.
        public static void Fall(UnitEntityData unit) { if (unit.Descriptor.State.IsConscious && unit.HPLeft <= 0) InvokeOn(life, "TickOnUnit", unit); }
        public static void Decide(UnitEntityData unit) { InvokeOn(life, "TickOnUnit", unit); }
        public static void Follow() { Invoke(Product("CavalierMoverSpeed"), "Reconcile"); }

        // Native UnitCombatPrepareController.Tick: everybody not yet prepared rolls, then waits by his place in the order, up to six seconds.
        public static void Initiative(IEnumerable<UnitEntityData> fighters)
        {
            var rolls = fighters.Where(u => u.CombatState.IsInCombat && !u.CombatState.Prepared).Select(u => Rulebook.Trigger(new RuleInitiativeRoll(u))).ToArray();
            foreach (var roll in rolls) { var unit = ((RulebookEvent)roll).Initiator; unit.CombatState.Initiative = roll.Result; unit.CombatState.Prepared = true; }
            float first = OrderStubs.TurnBased ? 0f : 1f, each = (6f - first) / Math.Max(1, rolls.Length - 1);
            foreach (var roll in rolls.OrderByDescending(r => r.Result)) { var cooldown = ((RulebookEvent)roll).Initiator.CombatState.Cooldown; Clear(cooldown); cooldown.Initiative = first; first += each; }
            foreach (var roll in rolls) EventBus.RaiseEvent<IUnitInitiativeHandler>(h => h.HandleUnitRollsInitiative(roll));
        }
        // Deliberate defects of this order, each for one reader refusal (OrderPlay subscribes it with its own).
        public sealed class Meddler : IGlobalRulebookHandler<RuleCalculateWeaponStats>, IGlobalRulebookHandler<RuleCalculateAC>, IGlobalRulebookHandler<RuleCheckTargetFlatFooted>, IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleDealDamage>, IUnitInitiativeHandler, IUnitBuffHandler
        {
            public string Fault; public UnitEntityData Rider; public Func<string, BlueprintBuff> Print;
            bool chained, hidden;
            Buff Offer { get { return Rider == null ? null : Rider.Descriptor.Buffs.GetBuff(Print("Order.Flame.OfferBuff")); } }
            object Window { get { return Offer == null ? null : Offer.Components.First(c => c.GetType().GetField("Targets", F) != null); } }
            // The offer stands in its owner's next turn or later.
            public bool Entered { get { return Window != null && (bool)Get(Window, "Entered"); } }
            public bool Late { get; private set; }
            public void Drop() { Late = false; if (Offer != null) Offer.Remove(); }
            public void Retarget(string ids) { if (Window != null) SetMember(Window, "Targets", ids); }
            // An offer that names nobody, or the one who fell.
            public void Spoil() { if (Window == null) return; if (Fault == "offer-nobody") Retarget(""); if (Fault == "offer-fallen") Retarget(field.First(u => u != Rider && u.HPLeft <= 0).UniqueId); }
            // The start of a foreign turn passes the offer by; it goes when that turn is over.
            public void Overlook(UnitEntityData unit, bool before)
            {
                if (before && Fault == "offer-late" && unit != Rider && Entered) { hidden = true; SetMember(Window, "TurnBased", false); }
                else if (!before && hidden) { hidden = false; Late = true; SetMember(Window, "TurnBased", true); }
            }
            bool Has(UnitEntityData unit, string key) { return unit.Descriptor.Buffs.GetBuff(Print(key)) != null; }
            static void Extra(RulebookEvent evt, ModifiableValue stat, int value) { evt.AddTemporaryModifier(stat.AddModifier(value, (Kingmaker.Blueprints.Facts.Fact)null, "defect", Kingmaker.Enums.ModifierDescriptor.UntypedStackable)); }
            public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
            {
                if (evt.Initiator != Rider || evt.AttackWithWeapon == null) return; if (Fault == "pending-damage" && Has(Rider, "Order.Flame.OfferBuff")) Extra(evt, Rider.Stats.AdditionalDamage, 2); if (Fault == "opener-inert" && Has(evt.AttackWithWeapon.Target, "Challenge.Buff") && !Has(Rider, "Order.Flame.GloriousBuff")) Extra(evt, Rider.Stats.AdditionalDamage, -2); if (!Has(Rider, "Order.Flame.GloriousBuff")) return; bool marked = Has(evt.AttackWithWeapon.Target, "Challenge.Buff");
                int count = Rider.Descriptor.Buffs.GetBuff(Print("Order.Flame.GloriousBuff")).Components.Select(c => c.GetType().GetField("count", F)).Where(f => f != null).Select(f => (int)f.GetValue(Rider.Descriptor.Buffs.GetBuff(Print("Order.Flame.GloriousBuff")).Components.First(c => c.GetType().GetField("count", F) != null))).First();
                if ((Fault == "chain-inert" || Fault == "count-" + count) && marked) Extra(evt, Rider.Stats.AdditionalDamage, -2); if (Fault == "chain-leaks" && !marked) Extra(evt, Rider.Stats.AdditionalDamage, 2);
            }
            public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
            public void OnEventAboutToTrigger(RuleCalculateAC evt) { if (Fault == "chain-armor" && evt.Target == Rider && Has(Rider, "Order.Flame.GloriousBuff")) Extra(evt, Rider.Stats.AC, 2); if (Fault == "pending-armor" && evt.Target == Rider && Has(Rider, "Order.Flame.OfferBuff")) Extra(evt, Rider.Stats.AC, -6); if (Fault == "restart-armor" && evt.Target == Rider && chained && !Has(Rider, "Order.Flame.GloriousBuff") && !Has(Rider, "Order.Flame.OfferBuff") && Has(evt.Initiator, "Challenge.Buff")) Extra(evt, Rider.Stats.AC, -6); }
            public void OnEventDidTrigger(RuleCalculateAC evt) { }
            public void OnEventAboutToTrigger(RuleCheckTargetFlatFooted evt) { if (Fault == "rush-caught" && evt.Target == Rider) evt.ForceFlatFooted = !Rider.CombatState.CanActInCombat; }
            public void OnEventDidTrigger(RuleCheckTargetFlatFooted evt) { }
            public void OnEventAboutToTrigger(RuleAttackRoll evt) { if (Fault == "attack-common" && evt.Initiator == Rider && evt.RuleAttackWithWeapon != null && evt.RuleAttackWithWeapon.IsCharge) Extra(evt, Rider.Stats.AdditionalAttackBonus, 2); if (Fault == "blaze-stacks" && evt.Initiator == Rider && Has(Rider, "Order.Flame.BlazeBuff") && ReferenceEquals(ridingIt, Rider)) Extra(evt, Rider.Stats.AdditionalAttackBonus, 2); if (Fault == "blaze-inert" && evt.Initiator == Rider && Has(Rider, "Order.Flame.BlazeBuff") && ridingIt == null) Extra(evt, Rider.Stats.AdditionalAttackBonus, -2); }
            public void OnEventDidTrigger(RuleAttackRoll evt) { }
            public void OnEventAboutToTrigger(RuleDealDamage evt) { }
            public void OnEventDidTrigger(RuleDealDamage evt) { if (Fault == "owners-all" && evt.Initiator == Rider && evt.Target.HPLeft <= 0) foreach (var other in field.Where(u => u != Rider && OrderStubs.Party.Contains(u) && u.Descriptor.Progression.Features.HasFact((BlueprintFeature)Rider.Descriptor.Progression.Features.RawFacts.First(f => names[f.Blueprint] == "CavalierFlameGloriousFeature").Blueprint)).ToArray()) other.Descriptor.Buffs.AddBuff(Print("Order.Flame.OfferBuff"), other, TimeSpan.FromSeconds(6)); if (Fault == "offer-any" && evt.Initiator != Rider && evt.Target.HPLeft <= 0 && !OrderStubs.Party.Contains(evt.Target)) Rider.Descriptor.Buffs.AddBuff(Print("Order.Flame.OfferBuff"), Rider, TimeSpan.FromSeconds(6)); }
            public void HandleUnitRollsInitiative(RuleInitiativeRoll roll) { if (Fault == "rush-total" && ((RulebookEvent)roll).Initiator == Rider && roll.Result >= 11 && !Has(Rider, "Order.Flame.RushBuff")) Rider.Descriptor.Buffs.AddBuff(Print("Order.Flame.RushBuff"), Rider, TimeSpan.FromSeconds(6)); }
            public void HandleBuffDidAdded(Buff buff)
            {
                if (Fault == "offer-lasts" && ReferenceEquals(buff.Blueprint, Print("Order.Flame.OfferBuff"))) CavalierChassisProbe.Field(buff, "m_EndTime", buff.EndTime + TimeSpan.FromSeconds(6));
                if (Fault == "daunting-free" && names[buff.Blueprint] == "Shaken" && buff.Context.MaybeCaster == Rider) Rider.CombatState.Cooldown.SwiftAction = 0f;
                if (ReferenceEquals(buff.Blueprint, Print("Order.Flame.GloriousBuff"))) { chained = true; if (Fault == "offer-kept") Rider.Descriptor.Buffs.AddBuff(Print("Order.Flame.OfferBuff"), Rider, TimeSpan.FromSeconds(12)); }
                if (Fault == "chain-swift" && ReferenceEquals(buff.Blueprint, Print("Order.Flame.GloriousBuff"))) free = true;
            }
            public void HandleBuffDidRemoved(Buff buff) { }
        }
        static bool free, slowed;
        // Defects of the pace alone, with every statistic and range right: a second move faster than its speed, the terrain still felt under Blaze of
        // Glory, and the slowness kept on normal ground.
        public static double Haste(string fault, int move) { return fault == "walk-again" && move % 2 == 0 ? 1.3 : 1.0; }
        public static double Pace(string fault, UnitEntityData mount, double pace)
        {
            bool rough = mount.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain); slowed |= rough;
            return fault == "pace-terrain" && rough ? mount.CombatSpeedMps * 2.0 : fault == "pace-kept" && slowed && !rough ? pace / 2 : pace;
        }
        // A continuation that cost no swift action, undone after the cast.
        public static void Undo(UnitEntityData unit) { if (free) unit.CombatState.Cooldown.SwiftAction = 0f; free = false; }

        // The events of a turn's start, after its cooldowns were cleared: the unit's new round, then the turn, and inside a rider's turn his mount's preparation.
        public static void Begins(UnitEntityData unit, UnitEntityData mount)
        {
            InvokeOn(Defense, "HandleNewCombatRound", unit); EventBus.RaiseEvent<ITurnBasedModeHandler>(h => h.HandleTurnStarted(unit));
            if (mount != null) EventBus.RaiseEvent<ITurnBasedModeHandler>(h => h.HandleTurnStarted(mount));
        }
    }
}
