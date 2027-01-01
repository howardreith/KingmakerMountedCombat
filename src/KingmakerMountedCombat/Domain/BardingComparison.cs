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

        // "put on: AC +4, speed -15", or "put on: no AC gain, loses cold resistance 10". A number that stays is not named; if nothing changes, that is said.
        internal static string Text(int armorClass, int speed, int attack, string gifts = null, string checks = null)
        {
            var parts = new[] { Part("AC", armorClass), Part("speed", speed), Part("attack", attack), string.IsNullOrEmpty(checks) ? null : checks, string.IsNullOrEmpty(gifts) ? null : gifts }.Where(part => part != null).ToArray();
            return parts.Length == 0 ? "no change" : armorClass == 0 ? "no AC gain, " + string.Join(", ", parts) : string.Join(", ", parts);
        }

        // What magic beside the plain enhancement comes with the new suit and goes with the old one: "gains Stealth +5, loses cold resistance 10", or nothing. What both have is not named.
        internal static string Gifts(IEnumerable<string> worn, IEnumerable<string> offered)
        {
            List<string> had = worn.ToList(), gains = new List<string>();
            foreach (var gift in offered) if (!had.Remove(gift)) gains.Add(gift);
            return string.Join(", ", new[] { gains.Count == 0 ? null : "gains " + string.Join(" and ", gains), had.Count == 0 ? null : "loses " + string.Join(" and ", had) }.Where(side => side != null));
        }

        // The three skills an armor's check penalty falls on. In a row they are one short word as long as they change alike; "whole" names them, for the question. Nothing changes: null.
        internal static string Checks(int mobility, int athletics, int stealth, bool whole)
        {
            if (mobility == athletics && athletics == stealth) return Part(whole ? "Mobility, Athletics and Stealth" : "armor checks", mobility);
            return string.Join(", ", new[] { Part("Mobility", mobility), Part("Athletics", athletics), Part("Stealth", stealth) }.Where(part => part != null));
        }

        private static string Part(string name, int change) => change == 0 ? null : name + " " + (change > 0 ? "+" : "-") + Math.Abs(change);
    }
}
