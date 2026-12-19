using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.Controllers.Combat;
using Newtonsoft.Json.Linq;

// What the Sprint 08 breadth plans need of CavalierOrderWorld beside the orders' own: a second mounted pair, a party member who falls and is healed by
// the native life decision, and the Gendarme's capstone. The second pair rides and stands as one body; its attacks stay single swings.
public static partial class CavalierChassisProbe
{
    // What a fall and a return show on the model.
    static void BreadthCalls(Action<string, Type, string> call) { call("UnitEntityData.set_IsDeathRevealed", typeof(CavalierChassisProbe), "Revealed"); }
    static void Revealed(UnitEntityData unit, bool shown) { }

    sealed partial class OrderPlay
    {
        bool coupled;
        string Capstone(string name) { return plan["actors"][name]["archetype"] == null ? "SupremeCharge.Feature" : "TransfixingCharge.Feature"; }
        // A hire may lie dying (native AllowDyingCondition of every player character); his pet falls with him or dies.
        void Enlist(UnitEntityData unit) { OrderStubs.Party.Add(unit); unit.Descriptor.State.AllowDyingCondition.Retain(); }
        UnitEntityData Mover(string name) { return Riding && name == "rider" || coupled && name == "second" ? units[name + "Mount"] : units[name]; }
        void Couple(bool on) { coupled = on; if (on) Place(units["second"], units["secondMount"].Position.x); }
        void Carry(string name, float x) { if (coupled && (name == "second" || name == "secondMount")) { Place(units["second"], x); Place(units["secondMount"], x); } }
        // Healed above nothing, he stands again and comes back into the fight with a place of his own in its order.
        void Rise(UnitEntityData unit)
        {
            var state = unit.Descriptor.State; if (state.IsConscious || state.IsDead || unit.HPLeft <= 0) return;
            FlameWorld.Decide(unit); if (!OrderStubs.Fighting || !state.IsConscious) return;
            typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(unit.CombatState, true); unit.CombatState.Prepared = false; EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitJoinCombat(unit)); FlameWorld.Initiative(new[] { unit });
        }
    }
}
