using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Domain
{
    // One modifier of a number on the sheet, as the game keeps it.
    internal struct BardingModifier
    {
        // "Load" is the game's encumbrance. It and the armor's own penalty never add up: the larger one counts.
        internal enum Kinds { Other, Armor, Load }

        internal string Descriptor;
        internal Kinds Kind;
        internal int Value;
        internal bool Stacks;
    }

    // What a suit makes of the wearer's numbers, worked out without putting it on. The adding up is the game's own (ModifiableValue.ApplyModifiersFiltered).
    internal static class BardingComparison
    {
        // The speed of a medium or heavy suit by the tabletop table: 20 to 15, 30 to 20, 40 to 30, 50 to 35, 60 to 40.
        internal static int SpeedPenalty(int unarmored) => unarmored <= 0 ? 0 : Math.Min(0, 5 * ((2 * unarmored + 14) / 15) - unarmored);

        internal static int Sum(int start, IEnumerable<BardingModifier> modifiers)
        {
            int total = start, armor = 0, load = 0;
            foreach (var group in modifiers.GroupBy(modifier => modifier.Descriptor))
            {
                int stacked = 0, best = 0, worst = 0;
                foreach (var modifier in group)
                {
                    if (modifier.Value < 0 && modifier.Kind == BardingModifier.Kinds.Armor) armor = Math.Min(armor, modifier.Value);
                    else if (modifier.Value < 0 && modifier.Kind == BardingModifier.Kinds.Load) load = Math.Min(load, modifier.Value);
                    else if (modifier.Stacks) stacked += modifier.Value;
                    else { best = Math.Max(best, modifier.Value); worst = Math.Min(worst, modifier.Value); }
                }
                total += stacked + best + worst;
            }
            return total + Math.Min(armor, load);
        }

        // "put on: AC +4, speed -15". A number that stays is not named; if none changes, that is said.
        internal static string Text(int armorClass, int speed, int attack)
        {
            var parts = new[] { Part("AC", armorClass), Part("speed", speed), Part("attack", attack) }.Where(part => part != null).ToArray();
            return parts.Length == 0 ? "no change" : armorClass == 0 ? "no AC gain, " + string.Join(", ", parts) : string.Join(", ", parts);
        }

        private static string Part(string name, int change) => change == 0 ? null : name + " " + (change > 0 ? "+" : "-") + Math.Abs(change);
    }
}
