using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.Common;
using Kingmaker.UI.Group;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // The step "measure" of a native plan: how long each frame takes and how much memory the whole game asks for while a player would only watch, or opens one unit's inventory page again and again
    // ("page"). It judges nothing: two windows of one run are compared, so that the game, the save, the place and the plan's own work are the same in both. The memory is by how much the game's
    // managed heap grew over each frame, no count of single objects; a frame in which the collector ran gives no number for it. "from" and "to" are the game's own frame numbers, as the plan's events have them.
    internal sealed partial class RuntimeAutomationHost
    {
        private const int PlanMeasureWarmup = 60;

        private IEnumerator PlanMeasure(Game game, int frames, UnitEntityData page, int crowd, JObject result)
        {
            var times = new List<double>(frames); long asked = 0; var counted = 0; var visits = 0; var pages = new JArray(); var tabs = game.UI.ServiceWindow.WindowTabs;
            result["injected"] = true; result["cap"] = Application.targetFrameRate; result["sync"] = QualitySettings.vSyncCount;
            int cap = Application.targetFrameRate, sync = QualitySettings.vSyncCount;
            var others = crowd == 0 ? null : PlanCrowd(game, crowd); var struck = new HashSet<string>();
            // Without the limit a frame takes as long as its work.
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            try
            {
                if (page != null && tabs.IsShow) throw new InvalidOperationException("A window of the game is already open");
                yield return PlanFrames(PlanMeasureWarmup); result["from"] = Time.frameCount;
                var started = elapsedSeconds; var collected = GC.CollectionCount(0); var first = collected; var memory = GC.GetTotalMemory(false); var last = Stopwatch.GetTimestamp(); var turn = 0;
                while (times.Count < frames)
                {
                    PlanTick(started, 90, "measured frames"); yield return null;
                    var now = Stopwatch.GetTimestamp(); times.Add((now - last) * 1000.0 / Stopwatch.Frequency); last = now;
                    var used = GC.GetTotalMemory(false); var runs = GC.CollectionCount(0);
                    if (runs == collected && used >= memory) { asked += used - memory; counted++; }
                    memory = used; collected = runs; if (others != null) PlanCrowdLook(others, struck);
                    if (page == null) continue;
                    // Opened as the player's own key does it, turned to the unit, closed, and again.
                    var at = turn++ % 90;
                    if (at == 0) EventBus.RaiseEvent<IServiceWindowUIHandler>(handler => handler.HandleOpenInventory());
                    else if (at == 30 && tabs.IsShow) { GroupController.Instance.SelectUnit(page); visits++; }
                    // Whose page it is that stands there, once it had time to.
                    else if (at == 59) pages.Add(tabs.IsShow ? GroupController.Instance.GetCurrentCharacter()?.UniqueId : null);
                    else if (at == 60 && tabs.IsShow) tabs.ToggleShow();
                }
                if (others != null) result["crowd"] = PlanCrowdTold(others, struck);
                result["to"] = Time.frameCount; result["collections"] = GC.CollectionCount(0) - first;
            }
            finally
            {
                Application.targetFrameRate = cap; QualitySettings.vSyncCount = sync;
                if (others != null) result["gone"] = PlanCrowdLeaves(game, others);
                if (page != null && tabs.IsShow) tabs.ToggleShow();
            }
            if (page != null) yield return PlanWait(() => !tabs.IsShow && !tabs.gameObject.activeSelf, 10, "the closed inventory");
            result["warmup"] = PlanMeasureWarmup; result["visits"] = visits; result["pages"] = pages; result["counted"] = counted; result["bytes"] = asked;
            result["ms"] = new JArray(times.Select(time => (object)Math.Round(time, 3)).ToArray());
        }
    }
}
