using System;
using System.Reflection;
using Harmony12;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;

namespace KingmakerMountedCombat.Integration
{
    // For a single route search, including the mounted command's sight-goal search. Read the registered
    // rule, never load a mod or invoke a patch on a live command to ask about another pose.
    internal static class ProperFlankingReach
    {
        private const string Namespace = "ProperFlanking20.ReachWeapons.";
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        internal static float MinimumDistance(UnitAttack attack, UnitEntityData target) =>
            Resolve(attack, target, out _);

        internal static float Resolve(UnitAttack attack, UnitEntityData target, out string decision)
        {
            decision = "unbound";
            try
            {
                var harmony = ProperFlankingCoverCompatibility.BoundHarmony;
                if (harmony == null) return 0f;
                decision = "weapon";
                var weapon = attack.PlannedAttack?.Weapon;
                var blueprint = weapon?.Blueprint;
                if (blueprint == null || !blueprint.IsMelee || !(blueprint.Type.AttackRange > GameConsts.MinWeaponRange))
                    return 0f;

                decision = "unqualified";
                var assembly = ReachRule(harmony);
                if (assembly == null) return 0f;
                var settings = assembly.GetType("ProperFlanking20.Main", true).GetField("settings", Static).GetValue(null);
                decision = "disabled";
                if (!Enabled(settings)) return 0f;

                var rider = attack.Executor;
                var getPart = ExemptionGetter(assembly);
                var part = getPart.Invoke(rider, null);
                decision = "exempt";
                if (part != null && (bool)getPart.ReturnType.GetMethod("active").Invoke(part, null)) return 0f;

                // Use PF2's size rule, including any current size change. Its distance uses all
                // three coordinates, independently of the engine's mechanics distance to the body.
                var dead = (float)DeadRange(assembly).Invoke(null, new object[] { rider, weapon });
                var minimum = rider.View.Corpulence + dead + target.View.Corpulence;
                decision = "enabled";
                return minimum;
            }
            catch (Exception)
            {
                decision = "unreadable";
                // Missing or unreadable optional contract. Preserve the engine-supplied point.
                return 0f;
            }
        }

        internal static bool Enabled(object settings) => settings != null &&
            (bool)settings.GetType().GetProperty("reach_weapons_dead_zone",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(settings);

        internal static MethodInfo ExemptionGetter(Assembly assembly) => typeof(UnitEntityData)
            .GetMethod("Get", Type.EmptyTypes).MakeGenericMethod(assembly.GetType(Namespace + "UnitPartIgnoreReachDeadZone", true));

        internal static MethodInfo DeadRange(Assembly assembly) => assembly
            .GetType(Namespace + "Patch_UnitEngagementExtension__IsReach__Patch", true).GetMethod("getDeadRange", Static);

        internal static Assembly ReachRule(HarmonyInstance harmony)
        {
            var targetPoint = typeof(UnitCommand).GetMethod("GetTargetPoint", BindingFlags.Instance | BindingFlags.NonPublic);
            var patches = harmony.GetPatchInfo(targetPoint);
            if (patches == null || patches.Prefixes.Count != 0 || patches.Transpilers.Count != 0 || patches.Postfixes.Count != 1)
                return null;
            var method = patches.Postfixes[0].patch;
            return method?.Module.ModuleVersionId == ProperFlankingCoverCompatibility.QualifiedMvid &&
                method.DeclaringType?.FullName == Namespace + "Patch_UnitCommand__GetTargetPoint__Patch" &&
                method.Name == "Postfix" ? method.Module.Assembly : null;
        }
    }
}
