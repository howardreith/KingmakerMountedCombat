using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Shield of the Liege, the second half: a cavalier takes an attack on himself before it is rolled. A rule's target cannot be changed, so
    // the choice stands where the engine makes the attack: the ordinary attack command and the attack of opportunity make it with Make, and
    // everything that listens sees one attack on one target. Spells and rays roll without such a rule and keep their target apart from it,
    // and an attack made by an ability gives the ability's other effects to its own target: neither is redirected.
    internal static class CavalierLiegeRedirect
    {
        private static readonly ConditionalWeakTable<RuleAttackWithWeapon, UnitEntityData> taken = new ConditionalWeakTable<RuleAttackWithWeapon, UnitEntityData>();

        // Set by the first redirect: until then the cover question below, asked for every attack, answers at once.
        private static bool any;

        internal static bool Redirected(RuleAttackWithWeapon attack) => attack != null && taken.TryGetValue(attack, out _);

        // In place of the engine's own new RuleAttackWithWeapon.
        internal static RuleAttackWithWeapon Make(UnitEntityData attacker, UnitEntityData target, ItemEntityWeapon weapon, int penalty, UnitCommand command)
        {
            RuleAttackWithWeapon redirected = null;
            try { redirected = Redirect(attacker, target, weapon, penalty, command); }
            catch (Exception error) { CavalierChallengeService.Report("Shield of the Liege left the attack of " + attacker?.UniqueId + " as it was: " + error); }
            return redirected ?? new RuleAttackWithWeapon(attacker, target, weapon, penalty);
        }

        // The creature the command's last attack was made against: its hit and its animation are that creature's.
        internal static UnitEntityData Struck(UnitAttack command) => Redirected(command.LastAttackRule) ? command.LastAttackRule.Target : command.Target;

        // The first cavalier who can pay takes it, once. Everything that could fail is done before the payment.
        private static RuleAttackWithWeapon Redirect(UnitEntityData attacker, UnitEntityData target, ItemEntityWeapon weapon, int penalty, UnitCommand command)
        {
            // A mod that comes late can take away only one of the group's patches: then none of them redirects, and nobody pays.
            if (CavalierPatchPolicy.Lost(CavalierPatchPolicy.LiegeRedirect)) return null;
            // An ability or a scripted scene runs its attack command outside the attacker's own commands.
            if (command.Cutscene || !attacker.Commands.Contains(command) || target.Descriptor.State.IsDead) return null;
            foreach (var cavalier in CavalierChallengeService.Units.ToArray())
            {
                if (cavalier?.Descriptor == null || !cavalier.IsInGame || ReferenceEquals(cavalier, attacker) || ReferenceEquals(cavalier, target)) continue;
                // The cheap questions come before the search of his features.
                var fighting = cavalier.IsInCombat;
                var hostile = fighting && cavalier.IsEnemy(attacker);
                if (!hostile) continue;
                var shield = cavalier.Descriptor.Progression.Features.SelectFactComponents<CavalierLionLiege>().FirstOrDefault();
                if (ReferenceEquals(shield, null) || !shield.Chosen || !CavalierLionRules.Redirects(true, fighting, hostile, cavalier.IsEnemy(target),
                    CavalierLionLiege.Adjacent(cavalier, target), InReach(cavalier, attacker))) continue;
                // A mod that takes one of the patches off by name is noticed only here, before anything is spent.
                if (!CavalierPatchPolicy.Stands(CavalierPatchPolicy.LiegeRedirect)) return null;
                var attack = new RuleAttackWithWeapon(attacker, cavalier, weapon, penalty);
                var names = new object[] { cavalier.CharacterName, attacker.CharacterName, target.CharacterName };
                taken.Add(attack, target);
                any = true;
                if (MountedCombatDefenseService.Current?.TrySpendImmediate(cavalier) != true) continue;
                CavalierCombatLog.Post(shield.Taken, names);
                return attack;
            }
            return null;
        }

        // His reach with the melee weapon he threatens with, else his natural one, from his mount's footprint while he rides, with a clear line.
        private static bool InReach(UnitEntityData cavalier, UnitEntityData attacker)
        {
            var from = CavalierLionLiege.MountOf(cavalier) ?? cavalier;
            var to = CavalierLionLiege.MountOf(attacker) ?? attacker;
            var range = cavalier.GetThreatHand()?.Weapon.AttackRange ?? cavalier.Descriptor.GetWeaponRange();
            return from.DistanceTo(to) < from.Corpulence + to.Corpulence + range.Meters && from.HasLOS(to);
        }

        // A redirected attack in progress: the cavalier has no cover against it.
        internal static bool Exposes(UnitEntityData target, UnitEntityData attacker) =>
            any && Rulebook.CurrentContext.EventStack.OfType<RuleAttackWithWeapon>().Any(attack => ReferenceEquals(attack.Target, target) && ReferenceEquals(attack.Initiator, attacker) && Redirected(attack));
    }
}
