using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Whom a plan step is about: the units whose places the run records before and after it. Read from the plan's own document, so that every plan can be
    // tried without the game (Run 51930865509 ended on a picture's label read as a yes or no).
    internal static class PlanStepUnits
    {
        internal static IEnumerable<JToken> Named(JObject step)
        {
            var named = new[] { "actor", "target", "unit", "taker" }.Select(key => step[key]);
            // A seat observation names its riders as a list: where they and their mounts stand belongs to it as well.
            if ((string)step["do"] == "observe" && step["seat"] != null) named = named.Concat(step["units"] ?? new JArray());
            // A mount order that ends with nobody mounted, or whose way is traced: the animal is part of the step, though no pair may ever name it.
            if ((string)step["do"] == "mount" && (step["loses"] != null || step["traced"] != null)) named = named.Concat(new JToken[] { (string)step["actor"] + "Mount" });
            return named.Where(name => name != null);
        }
    }
}
