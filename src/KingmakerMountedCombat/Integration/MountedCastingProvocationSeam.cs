using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;

namespace KingmakerMountedCombat.Integration
{
    // The one place where installed Kingmaker 2.1.7b asks whether somebody who casts is threatened: UnitUseAbility.OnTick 06002734,
    // a second into the cast, for a standard-action spell that provokes and is no potion, in combat:
    //
    //     ldarg.0; call get_Executor; callvirt get_CombatState; callvirt get_IsEngaged; brfalse X; ldarg.0; call TryCastingDefensively;
    //     brtrue X; call Game.get_Instance; callvirt get_CombatEngagementController; ldarg.0; call get_Executor;
    //     callvirt ProvokeAttackOfOpportunity; X: ldarg.0
    //   becomes ...; call engagedHelper(state); brfalse X; ...; call get_Executor; ldarg.0; call provokedHelper(controller, unit, command); X:
    //
    // Both helpers make native's own call first. The first answers yes also for a mounted rider whom somebody holds at the pair's body
    // only (MountedRangedProvocationBridge); the roll, its difficulty, the exemptions, the reaction and its cost stay native's. Both sites
    // are bound or neither. A method that is not what is written above is left as found and reported; casting is then as without it.
    internal static class MountedCastingProvocationSeam
    {
        internal const int CastTickToken = 0x06002734;

        internal static string Status { get; private set; } = "not attempted";

        internal static bool Bound => Status == MountedRangedProvocationSeam.BoundStatus;

        internal static List<CodeInstruction> Bind(IEnumerable<CodeInstruction> instructions, MethodInfo engagedHelper, MethodInfo provokedHelper)
        {
            var code = instructions.ToList();
            try
            {
                Status = TryBind(code, engagedHelper, provokedHelper) ?? MountedRangedProvocationSeam.BoundStatus;
            }
            catch (Exception error)
            {
                Status = "unbound: " + error.GetType().Name + " " + error.Message;
            }
            return code;
        }

        // Null when it rewrote both sites, otherwise the reason everything was left untouched. Every check precedes the first write.
        private static string TryBind(List<CodeInstruction> code, MethodInfo engagedHelper, MethodInfo provokedHelper)
        {
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var executor = typeof(UnitCommand).GetProperty("Executor", Any)?.GetGetMethod(true);
            var combatState = typeof(UnitEntityData).GetProperty("CombatState", Any)?.GetGetMethod(true);
            var engaged = typeof(UnitCombatState).GetProperty("IsEngaged", Any)?.GetGetMethod(true);
            var defensively = typeof(UnitUseAbility).GetMethod("TryCastingDefensively", Any, null, Type.EmptyTypes, null);
            var game = typeof(Kingmaker.Game).GetProperty("Instance", Any)?.GetGetMethod(true);
            var controller = typeof(Kingmaker.Game).GetProperty("CombatEngagementController", Any)?.GetGetMethod(true);
            var provoke = typeof(UnitCombatEngagementController).GetMethod("ProvokeAttackOfOpportunity", Any, null, new[] { typeof(UnitEntityData) }, null);
            if (executor == null || combatState == null || engaged == null || defensively == null || game == null || controller == null || provoke == null ||
                engagedHelper == null || provokedHelper == null)
            {
                return "unbound: a native member of the cast tick or a helper is unresolved";
            }
            var reads = Enumerable.Range(0, code.Count).Where(index => Calls(code[index], engaged)).ToList();
            var requests = Enumerable.Range(0, code.Count).Where(index => Calls(code[index], provoke)).ToList();
            if (reads.Count != 1 || requests.Count != 1)
            {
                return "unbound: expected exactly one IsEngaged read and one ProvokeAttackOfOpportunity call, found " + reads.Count + " and " + requests.Count;
            }
            var site = reads[0];
            if (site < 3 || site + 10 >= code.Count || requests[0] != site + 9)
            {
                return "unbound: the cast's provocation does not follow its engagement check as in the installed method";
            }
            var shape =
                code[site - 3].opcode == OpCodes.Ldarg_0 && Is(code[site - 2], OpCodes.Call, executor) && Is(code[site - 1], OpCodes.Callvirt, combatState) &&
                code[site].opcode == OpCodes.Callvirt && Branches(code[site + 1], OpCodes.Brfalse, OpCodes.Brfalse_S, code[site + 10]) &&
                code[site + 2].opcode == OpCodes.Ldarg_0 && Is(code[site + 3], OpCodes.Call, defensively) &&
                Branches(code[site + 4], OpCodes.Brtrue, OpCodes.Brtrue_S, code[site + 10]) &&
                Is(code[site + 5], OpCodes.Call, game) && Is(code[site + 6], OpCodes.Callvirt, controller) &&
                code[site + 7].opcode == OpCodes.Ldarg_0 && Is(code[site + 8], OpCodes.Call, executor) &&
                code[site + 9].opcode == OpCodes.Callvirt;
            if (!shape)
            {
                return "unbound: the cast's check is not the installed one (engaged, not defensively, then one ProvokeAttackOfOpportunity(Executor))";
            }
            for (var index = site - 2; index <= site + 9; index++)
            {
                if (code[index].labels.Count != 0 || code[index].blocks.Count != 0)
                {
                    return "unbound: the cast's check carries a label or an exception boundary the installed method does not";
                }
            }

            // The later site first, so the earlier index stays valid.
            code[site + 9].opcode = OpCodes.Call;
            code[site + 9].operand = provokedHelper;
            code.Insert(site + 9, new CodeInstruction(OpCodes.Ldarg_0));
            code[site].opcode = OpCodes.Call;
            code[site].operand = engagedHelper;
            return null;
        }

        private static bool Is(CodeInstruction instruction, OpCode opcode, MethodInfo method) => instruction.opcode == opcode && Equals(instruction.operand, method);

        private static bool Calls(CodeInstruction instruction, MethodInfo method) =>
            (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) && Equals(instruction.operand, method);

        private static bool Branches(CodeInstruction instruction, OpCode longForm, OpCode shortForm, CodeInstruction target) =>
            (instruction.opcode == longForm || instruction.opcode == shortForm) && instruction.operand is Label && target.labels.Contains((Label)instruction.operand);
    }
}
