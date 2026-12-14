using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Combat;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Attached only around one real fixture command. A cooldown tick or spend from another command
    // cannot supply a debit here. Both observed APIs retain their original arguments and results.
    internal sealed class CavalierChallengeDebitObservation : IDisposable
    {
        private const string HarmonyId = "KingmakerMountedCombat.Diagnostics.CavalierChallengeDebit";
        private static CavalierChallengeDebitObservation active;
        private readonly HarmonyInstance harmony = HarmonyInstance.Create(HarmonyId);
        private readonly UnitUseAbility observed;
        private readonly BlueprintAbilityResource resource;
        private int cooldownDepth, abilityDepth;
        internal readonly JArray Boundaries = new JArray();
        internal readonly JArray Errors = new JArray();

        internal CavalierChallengeDebitObservation(UnitUseAbility command, BlueprintAbilityResource resource)
        {
            this.observed = command;
            this.resource = resource;
            if (active != null || typeof(UnitEntityData).Module.ModuleVersionId != new Guid("07fa1e4d-8618-41b3-9b8d-faa17d3b26f7"))
                throw new InvalidOperationException("The native debit observer is already bound or the engine changed.");
            active = this;
            try
            {
                Bind(typeof(UnitActionController), 0x06009120, "UpdateCooldowns", nameof(EnterCooldown), nameof(LeaveCooldown), typeof(UnitCommand));
                Bind(typeof(UnitEntityData), 0x0600838F, "UpdateCooldowns", nameof(EnterCooldown), nameof(LeaveCooldown), typeof(UnitCommand));
                Bind(typeof(UnitCombatState.Cooldowns), 0x0600C3BB, "set_SwiftAction", nameof(BeforeSwift), null, typeof(float));
                Bind(typeof(AbilityResourceLogic), 0x06002C2C, "Spend", nameof(EnterAbility), nameof(LeaveAbility), typeof(AbilityData));
                Bind(typeof(UnitAbilityResourceCollection), 0x06001EB1, "Spend", nameof(BeforeSpend), null, typeof(BlueprintScriptableObject), typeof(int));
            }
            catch { Dispose(); throw; }
        }

        private void Bind(Type type, int token, string name, string before, string after, params Type[] args)
        {
            var method = Chunk7OwnerSeedLoadProbe.Exact(type, token, name, typeof(void), args);
            if (method == null) throw new MissingMethodException(type.FullName, name);
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            harmony.Patch(method, new HarmonyMethod(typeof(CavalierChallengeDebitObservation).GetMethod(before, flags)),
                after == null ? null : new HarmonyMethod(typeof(CavalierChallengeDebitObservation).GetMethod(after, flags)));
        }

        private static void EnterCooldown(UnitCommand command)
        {
            if (active != null && ReferenceEquals(command, active.observed)) active.cooldownDepth++;
        }

        private static void LeaveCooldown(UnitCommand command)
        {
            if (active != null && ReferenceEquals(command, active.observed)) active.cooldownDepth--;
        }

        private static void EnterAbility(AbilityData ability)
        {
            if (active != null && ReferenceEquals(ability, active.observed.Spell)) active.abilityDepth++;
        }

        private static void LeaveAbility(AbilityData ability)
        {
            if (active != null && ReferenceEquals(ability, active.observed.Spell)) active.abilityDepth--;
        }

        private JObject Boundary(string kind, int token)
        {
            return new JObject { ["kind"] = kind, ["token"] = token.ToString("x8"),
                ["command"] = RuntimeHelpers.GetHashCode(observed), ["actor"] = observed.Executor.UniqueId,
                ["target"] = observed.Target.Unit.UniqueId, ["frame"] = Time.frameCount };
        }

        private static void BeforeSwift(UnitCombatState.Cooldowns __instance, float value)
        {
            var p = active;
            if (p == null || p.cooldownDepth <= 0) return;
            try
            {
                if (!ReferenceEquals(__instance, p.observed.Executor.CombatState.Cooldown)) return;
                var row = p.Boundary("swift", 0x0600C3BB);
                row["before"] = __instance.SwiftAction;
                row["value"] = value;
                p.Boundaries.Add(row);
            }
            catch (Exception e) { p.Errors.Add(e.ToString()); }
        }

        private static void BeforeSpend(UnitAbilityResourceCollection __instance, BlueprintScriptableObject blueprint, int amount)
        {
            var p = active;
            if (p == null || p.abilityDepth <= 0) return;
            try
            {
                if (!ReferenceEquals(__instance, p.observed.Executor.Descriptor.Resources) || !ReferenceEquals(blueprint, p.resource)) return;
                var row = p.Boundary("resource", 0x06001EB1);
                row["before"] = __instance.GetResourceAmount(blueprint);
                row["amount"] = amount;
                row["resource"] = blueprint.AssetGuid;
                p.Boundaries.Add(row);
            }
            catch (Exception e) { p.Errors.Add(e.ToString()); }
        }

        public void Dispose()
        {
            if (!ReferenceEquals(active, this)) return;
            active = null;
            harmony.UnpatchAll(HarmonyId);
        }
    }
}
