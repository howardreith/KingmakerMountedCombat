using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;

namespace KingmakerMountedCombat.Integration
{
    // A patch that only the Cavalier needs never stops Mounted Combat. Where it does not fit, the method stays as the game and the other
    // mods have it, one log line names the method and the other patch owners, and the class is not offered (Problem). A Cavalier in a save
    // still loads, with what remains. Patches whose effects depend on each other share a group: losing one takes the others back (Settle),
    // and the feature that relied on them asks Lost.
    internal static class CavalierPatchPolicy
    {
        // Sharing a teamwork feat for a while: every one of its eight patches keeps that feat out of a permanent choice.
        internal const string Tactician = "Tactician";
        // A bonus combat feat with a second choice (its weapon) is refused and kept open by two patches.
        internal const string BonusFeat = "bonus mounted feat";
        // Transfixing Charge's extra roll is taken back, where the target is immune, by the patch that multiplies the damage.
        internal const string ChargeDamage = "charge damage";
        // Steal Glory's own answer, and the native one it stands for.
        internal const string StealGlory = "Steal Glory";
        // An attack taken on himself: the ordinary attack, the attack of opportunity, and the rend after it.
        internal const string LiegeRedirect = "Shield of the Liege";

        private static readonly List<string> Missing = new List<string>();
        private static readonly Dictionary<string, string> Groups = new Dictionary<string, string>();
        private static readonly List<KeyValuePair<string, Action>> Undo = new List<KeyValuePair<string, Action>>();
        private static readonly List<KeyValuePair<string, Func<string>>> Gone = new List<KeyValuePair<string, Func<string>>>();
        private static readonly HashSet<string> Told = new HashSet<string>();
        private static Action<string> report;
        private static Func<MethodBase, string> patches;

        internal static string Problem => Missing.Count == 0 ? null : "another mod or game version changed what the class needs in " + string.Join(", ", Missing);

        internal static bool Lost(string group) => Missing.Count != 0 && Missing.Any(method => Groups.TryGetValue(method, out var own) && own == group);

        internal static void Start(Action<string> write, Func<MethodBase, string> describePatches)
        {
            Missing.Clear();
            Groups.Clear();
            Undo.Clear();
            Gone.Clear();
            Told.Clear();
            report = write;
            patches = describePatches;
        }

        // The whole patch. A null group: its effect stands alone.
        internal static void Apply(string group, string method, Action patch, Action undo)
        {
            if (group != null) Groups[method] = group;
            try
            {
                patch();
                if (group != null) Undo.Add(new KeyValuePair<string, Action>(group, undo));
            }
            catch (Exception error) { Leave(method, error.Message); }
        }

        // How to see that a patch of a group is still on its method.
        internal static void Watch(string group, string method, Func<bool> stands)
        {
            if (group != null) Gone.Add(new KeyValuePair<string, Func<string>>(group, () => stands() ? null : method));
        }

        // A mod can also take a finished patch off a method by name; nothing of this mod runs then that could notice (Change does not). So the feature
        // asks here, once, when it is about to act and cost something. True while every patch of the group stands on its method; a patch that is gone is
        // told once, and no other mod's patch is touched or replaced.
        internal static bool Stands(string group)
        {
            if (Lost(group)) return false;
            string gone = null;
            foreach (var entry in Gone) if (entry.Key == group && (gone = entry.Value()) != null) break;
            if (gone == null) { Told.Remove(group); return true; }
            if (Told.Add(group)) report?.Invoke("Another mod has removed the Cavalier's patch of " + gone + "; " + group + " does nothing and costs nothing while it is missing.");
            return false;
        }

        // After every registration: all of a group, or none.
        internal static void Settle()
        {
            foreach (var other in Undo.Where(entry => Lost(entry.Key)).ToArray())
            {
                try { other.Value(); }
                catch (Exception error) { report?.Invoke("A Cavalier patch of the group " + other.Key + " could not be taken back: " + error.Message); }
                Undo.Remove(other);
            }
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
                Leave(name, error.Message + " Patches already on the method: " + patches?.Invoke(method) + ".");
                return found;
            }
        }

        private static void Leave(string method, string cause)
        {
            if (Missing.Contains(method)) return;
            Missing.Add(method);
            report?.Invoke("The Cavalier's patch of " + method + " does not fit and is left out; Mounted Combat works without it, and the Cavalier is not offered to new characters. " + cause);
        }
    }
}
