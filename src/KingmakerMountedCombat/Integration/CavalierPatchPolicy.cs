using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;

namespace KingmakerMountedCombat.Integration
{
    // A patch that only the Cavalier needs never stops Mounted Combat. Where it does not fit, the method stays as the game and the other
    // mods have it, one log line names the method and the other patch owners, and the class is not offered (Problem). A Cavalier in a save
    // still loads, with what remains.
    internal static class CavalierPatchPolicy
    {
        private static readonly List<string> Missing = new List<string>();
        private static Action<string> report;
        private static Func<MethodBase, string> patches;

        internal static string Problem => Missing.Count == 0 ? null : "another mod or game version changed what the class needs in " + string.Join(", ", Missing);

        internal static void Start(Action<string> write, Func<MethodBase, string> describePatches)
        {
            Missing.Clear();
            report = write;
            patches = describePatches;
        }

        // The whole patch.
        internal static void Apply(string method, Action patch)
        {
            try { patch(); }
            catch (Exception error) { Lost(method, error.Message); }
        }

        // Its transpiler. Harmony runs it again whenever another mod patches the method later, so a misfit must not fail that mod's patch either.
        internal static IEnumerable<CodeInstruction> Change(IEnumerable<CodeInstruction> instructions, MethodBase method, Func<IEnumerable<CodeInstruction>, IEnumerable<CodeInstruction>> change)
        {
            var found = instructions.ToList();
            var name = method.DeclaringType.Name + "." + method.Name;
            try
            {
                var changed = change(found).ToList();
                Missing.Remove(name);
                return changed;
            }
            catch (Exception error)
            {
                Lost(name, error.Message + " Patches already on the method: " + patches?.Invoke(method) + ".");
                return found;
            }
        }

        private static void Lost(string method, string cause)
        {
            if (Missing.Contains(method)) return;
            Missing.Add(method);
            report?.Invoke("The Cavalier's patch of " + method + " does not fit and is left out; Mounted Combat works without it, and the Cavalier is not offered to new characters. " + cause);
        }
    }
}
