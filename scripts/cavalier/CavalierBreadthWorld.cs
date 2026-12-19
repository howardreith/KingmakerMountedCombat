using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Controllers.Combat;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Newtonsoft.Json.Linq;

// What the Sprint 08 breadth plans need of CavalierOrderWorld beside the orders' own: a second mounted pair, a party member who falls and is healed by
// the native life decision, and the Gendarme's capstone. The second pair rides and stands as one body; its attacks stay single swings.
public static partial class CavalierChassisProbe
{
    // What a fall and a return show on the model.
    static void BreadthCalls(Action<string, Type, string> call) { call("UnitEntityData.set_IsDeathRevealed", typeof(CavalierChassisProbe), "Revealed"); }
    static void Revealed(UnitEntityData unit, bool shown) { }
    // Leaving the reach of a unit that stands still provokes it (native asks this for a hostile engaged with one unit, and always with the turn-based
    // preference on); the older plans stand without it.
    static bool leaving;
    public static bool Leaves(UnitCombatState __instance, ref bool __result) { __result = leaving && !FlameWorld.Walking.Contains(ReferenceEquals(__instance.Unit, ridingIt) ? ridden : __instance.Unit); return false; }
    static void BreadthEffects(Natives n)
    {
        var pounce = New<AddMechanicsFeature>("$AddMechanicsFeature"); CavalierChassisProbe.Field(pounce, "m_Feature", AddMechanicsFeature.MechanicsFeatureType.Pounce); Trait(n, "1a8149c09e0bdfc48a305ee6ac3729a8", "Pounce", pounce);
        var outflank = New<BlueprintFeature>("Outflank"); outflank.Ranks = 1; var provokes = New<OutflankProvokeAttack>("$OutflankProvokeAttack"); provokes.OutflankFact = outflank; outflank.ComponentsArray = new BlueprintComponent[] { provokes }; n.Add("422dab7309e1ad343935f33a4d6e9f11", outflank);
    }

    sealed partial class OrderPlay
    {
        bool coupled;
        string Capstone(string name) { return plan["actors"][name]["archetype"] == null ? "SupremeCharge.Feature" : "TransfixingCharge.Feature"; }
        // A hire may lie dying (native AllowDyingCondition of every player character); his pet falls with him or dies.
        void Enlist(UnitEntityData unit) { OrderStubs.Party.Add(unit); unit.Descriptor.State.AllowDyingCondition.Retain(); }
        UnitEntityData Mover(string name) { return Riding && name == "rider" || coupled && name == "second" ? units[name + "Mount"] : units[name]; }
        void Couple(bool on) { coupled = on; if (on) Place(units["second"], units["secondMount"].Position.x); }
        void Carry(string name, float x) { if (coupled && (name == "second" || name == "secondMount")) { Place(units["second"], x); Place(units["secondMount"], x); } }
        // The later swings of a charge with Pounce, on the one command.
        void Pounce(Order order) { while (order.Index < order.Count) { Pass(0.6); Strike(order); } if (order.Count > 1) Phase(order.Command, false, UnitCommand.ResultType.Success); }
        // A full-round action takes the standard and the move action of a turn.
        void Whole(string by) { if (OrderStubs.TurnBased) units[by].CombatState.Cooldown.MoveAction = 3f; }
        bool Feature(JObject step, string on)
        {
            var features = units[on].Descriptor.Progression.Features; var given = step["fact"] == null ? null : Print(step["fact"]) as BlueprintFeature; if (given != null) { features.AddFeature(given); return true; }
            if (step["remove"] == null) return false; features.RemoveFact((BlueprintFeature)Print(step["remove"])); return true;
        }
        // The one weapon of these plans that is not the longsword everybody holds.
        void Arm(UnitEntityData unit, string item)
        {
            if (!item.StartsWith("f28f6031")) { if (item.StartsWith("6fd0a849")) OrderStubs.Hands[unit] = Make("StandardLongsword", 19); return; }
            var spear = Make("StandardLongspear", 20); CavalierChassisProbe.Put(spear.Blueprint.Type, "Category", WeaponCategory.Longspear); CavalierChassisProbe.Put(spear.Blueprint.Type, "m_CriticalModifier", DamageCriticalModifierType.X3); OrderStubs.Hands[unit] = spear;
        }
        // Healed above nothing, he stands again and comes back into the fight with a place of his own in its order.
        void Rise(UnitEntityData unit)
        {
            var state = unit.Descriptor.State; if (state.IsConscious || state.IsDead || unit.HPLeft <= 0) return;
            FlameWorld.Decide(unit); if (!OrderStubs.Fighting || !state.IsConscious) return;
            typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(unit.CombatState, true); unit.CombatState.Prepared = false; EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitJoinCombat(unit)); FlameWorld.Initiative(new[] { unit });
        }
    }
}
