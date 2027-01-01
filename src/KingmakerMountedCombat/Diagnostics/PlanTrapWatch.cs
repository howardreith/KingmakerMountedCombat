using System;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // What the game itself reports of one trap: who tried it and how that ended, why nobody was allowed to, and that the mouse came and went.
    // It is let go before the trap is destroyed. The game swallows what a listener throws, so the watch keeps its own failures for the run to report.
    internal sealed class PlanTrapWatch : IDisarmTrapHandler, IInteractionRestrictionHandler, IMouseHoverHandler, IGlobalSubscriber
    {
        private readonly TrapObjectView trap;
        private readonly Action<UnitEntityData, string> seen;
        private readonly Action<string> failed;
        private bool watching;
        internal readonly JArray Hovers = new JArray();

        internal PlanTrapWatch(TrapObjectView trap, Action<UnitEntityData, string> seen, Action<string> failed)
        {
            this.trap = trap;
            this.seen = seen;
            this.failed = failed;
        }

        internal void Begin()
        {
            if (watching) return;
            watching = true;
            EventBus.Subscribe(this);
        }

        // As often as anybody likes, and nothing is heard any more from the first time on.
        internal void End()
        {
            if (!watching) return;
            watching = false;
            EventBus.Unsubscribe(this);
        }

        private void Hear(Action row)
        {
            if (!watching) return;
            try { row(); }
            catch (Exception error) { failed("The trap's watch: " + error); }
        }

        private void Saw(UnitEntityData unit, MapObjectView view, string what) => Hear(() => { if (ReferenceEquals(view, trap)) seen(unit, what); });

        // The game's own word that the mouse came onto this trap or left it. It is sent before the trap hears it, so the highlight is still the earlier one.
        public void OnHoverObjectChanged(GameObject oldHover, GameObject newHover) => Hear(() =>
        {
            if (ReferenceEquals(oldHover, trap.gameObject)) Hovers.Add(new JObject { ["what"] = "off", ["frame"] = Time.frameCount, ["highlighted"] = trap.Highlighted });
            if (ReferenceEquals(newHover, trap.gameObject)) Hovers.Add(new JObject { ["what"] = "on", ["frame"] = Time.frameCount, ["highlighted"] = trap.Highlighted });
        });
        public void HandleDisarmTrapSuccess(UnitEntityData unit, TrapObjectView view) => Saw(unit, view, "disarmed");
        public void HandleDisarmTrapFail(UnitEntityData unit, TrapObjectView view) => Saw(unit, view, "failed");
        public void HandleDisarmTrapCriticalFail(UnitEntityData unit, TrapObjectView view) => Saw(unit, view, "set off");
        public void HandleCantDisarmTrap(UnitEntityData unit, TrapObjectView view) => Saw(unit, view, "not allowed");
        public void HandleMissingTheiverySkill(UnitEntityData unit, MapObjectView view) => Saw(unit, view, "no skill");
        public void HandleAlreadyTriedToUnlock(UnitEntityData unit, MapObjectView view) { }
    }
}
