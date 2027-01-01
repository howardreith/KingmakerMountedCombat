using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // The ways on which a mount carries its rider to a thing. The game's own start and end events cannot show them: a walk raises its start only when it
    // has arrived, and Mounted Combat lets such a way go without an end event (MountedCarriedApproach.Release). So the live move itself is followed, look by
    // look: one row for each move, with the order it carries, from the first look that finds it to the first that finds it over or replaced.
    internal sealed class PlanWayWatch
    {
        private readonly Func<UnitMoveTo> current;
        private readonly Func<UnitMoveTo, UnitCommand> carries;
        private readonly Func<UnitEntityData, string> name;
        private readonly List<KeyValuePair<UnitMoveTo, JObject>> open = new List<KeyValuePair<UnitMoveTo, JObject>>();
        private readonly HashSet<int> known = new HashSet<int>();

        internal PlanWayWatch(Func<UnitMoveTo> current, Func<UnitMoveTo, UnitCommand> carries, Func<UnitEntityData, string> name)
        {
            this.current = current;
            this.carries = carries;
            this.name = name;
        }

        // The number of a way that is under way now, 0 for none. A way that was let go but still moves somebody counts.
        internal int Live
        {
            get
            {
                var move = current();
                if (move == null || move.IsFinished) move = open.Select(way => way.Key).FirstOrDefault(way => !way.IsFinished);
                return CavalierPlanTrace.Id(move);
            }
        }

        internal void Look(JArray rows, int frame)
        {
            var move = current();
            for (var i = open.Count - 1; i >= 0; i--)
            {
                var way = open[i].Key;
                if (!way.IsFinished && ReferenceEquals(way, move)) continue;
                open[i].Value["released"] = frame;
                open[i].Value["finished"] = way.IsFinished;
                open[i].Value["result"] = way.Result.ToString();
                open.RemoveAt(i);
            }
            var order = move == null || move.IsFinished ? null : carries(move);
            if (order == null || !known.Add(CavalierPlanTrace.Id(move))) return;
            var row = new JObject { ["move"] = CavalierPlanTrace.Id(move), ["order"] = CavalierPlanTrace.Id(order), ["rider"] = name(order.Executor), ["mount"] = name(move.Executor), ["frame"] = frame };
            rows.Add(row);
            open.Add(new KeyValuePair<UnitMoveTo, JObject>(move, row));
        }
    }
}
