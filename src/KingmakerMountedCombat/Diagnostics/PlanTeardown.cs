using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Diagnostics
{
    // The end of a plan's step, however it came about. An observer only listens, so it goes at once, also when the test may not touch the game any more.
    // What changes the game waits for that permission. Nothing that fails keeps the rest from being done, and each failure is written down.
    internal static class PlanTeardown
    {
        internal static void Release(Action detach, Action<string, Action> whenClear, Action<string> failed, params KeyValuePair<string, Action>[] world)
        {
            try { detach(); }
            catch (Exception error) { failed("Observer: " + error); }
            foreach (var step in world)
                try { whenClear(step.Key, step.Value); }
                catch (Exception error) { failed(step.Key + ": " + error); }
        }
    }
}
