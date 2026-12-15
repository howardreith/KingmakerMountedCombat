using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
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
        private readonly Func<int> readFrame;
        private int abilityDepth;
        internal readonly JArray Boundaries = new JArray();
        internal readonly JArray Errors = new JArray();

        internal CavalierChallengeDebitObservation(UnitUseAbility command, BlueprintAbilityResource resource)
            : this(command, resource, () => Time.frameCount) { }

        private CavalierChallengeDebitObservation(UnitUseAbility command, BlueprintAbilityResource resource, Func<int> readFrame)
        {
            this.readFrame = readFrame;
            this.observed = command;
            this.resource = resource;
            if (active != null || typeof(UnitEntityData).Module.ModuleVersionId != new Guid("07fa1e4d-8618-41b3-9b8d-faa17d3b26f7"))
                throw new InvalidOperationException("The native debit observer is already bound or the engine changed.");
            active = this;
            try
            {
                BindCooldownWriter(typeof(UnitActionController), 0x06009120);
                BindCooldownWriter(typeof(UnitEntityData), 0x0600838F);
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

        private void BindCooldownWriter(Type type, int token)
        {
            var writer = Chunk7OwnerSeedLoadProbe.Exact(type, token, "UpdateCooldowns", typeof(void), typeof(UnitCommand));
            if (writer == null || writer.IsStatic) throw new MissingMethodException(type.FullName, "UpdateCooldowns");
            harmony.Patch(writer, null, null, new HarmonyMethod(typeof(CavalierChallengeDebitObservation)
                .GetMethod(nameof(ObserveSwiftCallsite), BindingFlags.Static | BindingFlags.NonPublic)));
        }

        private static IEnumerable<CodeInstruction> ObserveSwiftCallsite(IEnumerable<CodeInstruction> instructions,
            ILGenerator generator, MethodBase __originalMethod)
        {
            var property = typeof(UnitCombatState.Cooldowns).GetProperty(nameof(UnitCombatState.Cooldowns.SwiftAction));
            var setter = property.GetSetMethod();
            var code = instructions.ToList();
            var site = code.Single(i => i.opcode == OpCodes.Callvirt && Equals(i.operand, setter));
            if (setter.MetadataToken != 0x0600C3BB || site.blocks.Count != 0)
                throw new InvalidOperationException("Unexpected native swift write site.");
            int index = code.IndexOf(site);
            var value = generator.DeclareLocal(typeof(float));
            var before = generator.DeclareLocal(typeof(float));
            var saveValue = new CodeInstruction(OpCodes.Stloc, value);
            saveValue.labels.AddRange(site.labels);
            site.labels.Clear();

            // Keep the original receiver and argument for the original callvirt. The extra
            // receiver stays on the stack across the call so the callback reads its actual result.
            code.InsertRange(index, new[] {
                saveValue, new CodeInstruction(OpCodes.Dup), new CodeInstruction(OpCodes.Callvirt, property.GetGetMethod()),
                new CodeInstruction(OpCodes.Stloc, before), new CodeInstruction(OpCodes.Dup), new CodeInstruction(OpCodes.Ldloc, value)
            });
            code.InsertRange(code.IndexOf(site) + 1, new[] {
                new CodeInstruction(OpCodes.Ldloc, before), new CodeInstruction(OpCodes.Ldloc, value),
                new CodeInstruction(OpCodes.Ldarg_1), new CodeInstruction(OpCodes.Ldc_I4, __originalMethod.MetadataToken),
                new CodeInstruction(OpCodes.Call, typeof(CavalierChallengeDebitObservation)
                    .GetMethod(nameof(AfterSwiftWrite), BindingFlags.Static | BindingFlags.NonPublic))
            });
            return code;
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
                ["target"] = observed.Target.Unit.UniqueId, ["frame"] = readFrame() };
        }

        private static void AfterSwiftWrite(UnitCombatState.Cooldowns receiver, float before, float value, UnitCommand command, int writer)
        {
            var p = active;
            if (p == null || !ReferenceEquals(command, p.observed)) return;
            try
            {
                if (!ReferenceEquals(receiver, command.Executor.CombatState.Cooldown))
                    throw new InvalidOperationException("Observed Challenge wrote a foreign swift cooldown.");
                var row = p.Boundary("swift", 0x0600C3BB);
                row["writer"] = writer.ToString("x8");
                row["before"] = before;
                row["after"] = receiver.SwiftAction;
                row["value"] = value;
                p.Boundaries.Add(row);
                if (receiver.SwiftAction != value) p.Errors.Add("Swift setter returned a different value from the native argument.");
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
