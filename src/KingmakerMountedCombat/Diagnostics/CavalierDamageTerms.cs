using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem.Rules;

namespace KingmakerMountedCombat.Diagnostics
{
    // The damage stat's modifiers as one weapon attack's own statistics counted them. The Challenge term exists only inside that native
    // calculation, so an observer of the later attack roll reads it from here.
    internal static class CavalierDamageTerms
    {
        private static readonly ConditionalWeakTable<RuleAttackWithWeapon, ModifiableValue.Modifier[]> counted = new ConditionalWeakTable<RuleAttackWithWeapon, ModifiableValue.Modifier[]>();

        // At the completion of the calculation: every handler has added its term and native removes them only afterwards.
        internal static void Observe(RuleCalculateWeaponStats evt)
        {
            if (evt.AttackWithWeapon == null) return;
            counted.Remove(evt.AttackWithWeapon);
            counted.Add(evt.AttackWithWeapon, evt.Initiator.Stats.AdditionalDamage.Modifiers.ToArray());
        }

        internal static IEnumerable<ModifiableValue.Modifier> Of(RuleAttackWithWeapon attack) =>
            attack != null && counted.TryGetValue(attack, out var terms) ? terms : new ModifiableValue.Modifier[0];
    }
}
