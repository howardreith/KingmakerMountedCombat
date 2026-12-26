using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;

namespace KingmakerMountedCombat.Integration
{
    // What the player sees while aiming a Mounted Charge: the native range circle and the native charge line of the ordinary Charge,
    // with the mount's distance and from the mount's place. Presentation only; the policy decides which target is lawful.
    internal static class MountedChargeAim
    {
        private static bool IsMountedCharge(AbilityData ability) =>
            ability?.Blueprint?.AssetGuid == NativeMountedControlService.MountedChargeAbilityGuid;

        // The mount that carries this charge, or null: the mounted ability, or the ordinary Charge in the slot of a rider in the saddle.
        private static UnitEntityData Mount(AbilityData ability)
        {
            var rider = ability?.Caster?.Unit;
            if (rider == null || !IsMountedCharge(ability) && ability.Blueprint.GetComponent<AbilityCustomCharge>() == null) return null;
            var mount = MountedPatchController.MountOf(rider);
            return mount?.View == null ? null : mount;
        }

        internal static float VisualDistance(AbilityData ability, float native)
        {
            var mount = Mount(ability);
            return mount == null ? native : MountedChargeGeometry.MaximumRange(mount) + mount.View.Corpulence;
        }

        // The rider never walks up to a charge: the shell acts from where the pair stands, whatever its range says.
        internal static float ApproachDistance(AbilityData ability, float native) => IsMountedCharge(ability) ? float.PositiveInfinity : native;

        // PathVisualizer.UpdateChargePath draws a straight two-point line for an ability with the stock charge component. Three reads change:
        // whether the selected ability charges, whose body it draws the line for, and how far that body goes.
        internal static IEnumerable<CodeInstruction> DrawLineFromMount(IEnumerable<CodeInstruction> source)
        {
            var code = source.ToList();
            var component = Sites(code, i => i.operand is MethodInfo method && method.IsGenericMethod && method.GetGenericArguments()[0] == typeof(AbilityCustomCharge));
            var caster = Sites(code, i => i.opcode == OpCodes.Ldfld && i.operand is FieldInfo field && field.DeclaringType == typeof(AbilityData) && field.Name == nameof(AbilityData.Caster));
            var distance = Sites(code, i => i.operand is MethodInfo method && method.DeclaringType == typeof(AbilityData) && method.Name == nameof(AbilityData.GetApproachDistance));
            if (component.Length != 1 || caster.Length != 2 || distance.Length != 2 || !(code[component[0] + 1].operand is MethodInfo test) || test.Name != "op_Implicit")
                throw new InvalidOperationException("Native charge line differs: component=" + component.Length + "; caster=" + caster.Length + "; distance=" + distance.Length + ".");
            Call(code[component[0] + 1], nameof(Charges));
            foreach (var site in caster) Call(code[site], nameof(LineBody));
            foreach (var site in distance) Call(code[site], nameof(LineLength));
            return code;
        }

        private static int[] Sites(List<CodeInstruction> code, Func<CodeInstruction, bool> match) =>
            Enumerable.Range(0, code.Count).Where(index => match(code[index])).ToArray();

        private static void Call(CodeInstruction instruction, string hook)
        {
            instruction.opcode = OpCodes.Call;
            instruction.operand = typeof(MountedChargeAim).GetMethod(hook, BindingFlags.Static | BindingFlags.NonPublic);
        }

        private static bool Charges(UnityEngine.Object component) => component || IsMountedCharge(Game.Instance.SelectedAbilityHandler?.Ability);

        private static UnitDescriptor LineBody(AbilityData ability) => Mount(ability)?.Descriptor ?? ability.Caster;

        private static float LineLength(AbilityData ability, UnitEntityData target) =>
            Mount(ability) == null ? ability.GetApproachDistance(target) : VisualDistance(ability, 0f);
    }
}
