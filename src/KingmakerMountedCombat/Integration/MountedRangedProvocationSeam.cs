using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;

namespace KingmakerMountedCombat.Integration
{
    // The two exact call sites of installed UnitCombatEngagementController the mounted ranged provocation bridge is bound at
    // (Kingmaker 2.1.7b; shapes pinned in scripts/Test-MountedRangedProvocationNativeContract.ps1):
    //
    //   OnEventDidTrigger(RuleAttackRoll) 06009352: ldarg.0; ldarg.1; ldfld RulebookEvent::Initiator; call ProvokeAttackOfOpportunity
    //     -> ldarg.0; ldarg.1; ldfld Initiator; ldarg.1; call helper(controller, unit, rule)     (the helper makes native's call first)
    //   Tick 0600934C: ...ldfld unit; callvirt get_CombatState; callvirt get_EngagedBy; ldloc; ldftn; newobj Action; call ForEach
    //     -> ...callvirt get_CombatState; ldarg.0; call helper(state, controller); ldloc; ldftn; newobj Action; call ForEach
    //
    // The repair is additive: with a site unbound the game behaves as it did before the repair. A site whose shape differs (another
    // mod's transpiler ran first) is therefore left exactly as it was found and reported, instead of failing the mod's whole patch set.
    internal static class MountedRangedProvocationSeam
    {
        internal const int RangedRollHandlerToken = 0x06009352;
        internal const int EngagementTickToken = 0x0600934C;
        internal const int OpportunityAttackToken = 0x060093A1;
        internal const string BoundStatus = "bound";

        internal static string RollSiteStatus { get; private set; } = "not attempted";

        internal static string CandidatesSiteStatus { get; private set; } = "not attempted";

        internal static bool Bound => RollSiteStatus == BoundStatus && CandidatesSiteStatus == BoundStatus;

        internal static List<CodeInstruction> BindRollSite(IEnumerable<CodeInstruction> instructions, MethodInfo helper)
        {
            var code = instructions.ToList();
            try
            {
                RollSiteStatus = TryBindRollSite(code, helper) ?? BoundStatus;
            }
            catch (Exception error)
            {
                RollSiteStatus = "unbound: " + error.GetType().Name + " " + error.Message;
            }
            return code;
        }

        internal static List<CodeInstruction> BindCandidatesSite(IEnumerable<CodeInstruction> instructions, MethodInfo helper)
        {
            var code = instructions.ToList();
            try
            {
                CandidatesSiteStatus = TryBindCandidatesSite(code, helper) ?? BoundStatus;
            }
            catch (Exception error)
            {
                CandidatesSiteStatus = "unbound: " + error.GetType().Name + " " + error.Message;
            }
            return code;
        }

        // Returns null when the site was rewritten, otherwise the reason it was left untouched. Every check precedes the first write.
        private static string TryBindRollSite(List<CodeInstruction> code, MethodInfo helper)
        {
            var provoke = typeof(UnitCombatEngagementController).GetMethod("ProvokeAttackOfOpportunity",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(UnitEntityData) }, null);
            var initiator = typeof(RulebookEvent).GetField("Initiator", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (provoke == null || initiator == null || helper == null)
            {
                return "unbound: ProvokeAttackOfOpportunity, RulebookEvent.Initiator or the helper is unresolved";
            }

            var sites = Enumerable.Range(0, code.Count).Where(index => IsCall(code[index], provoke)).ToList();
            if (sites.Count != 1)
            {
                return "unbound: expected exactly one ProvokeAttackOfOpportunity call, found " + sites.Count;
            }

            var site = sites[0];
            if (site < 3 || code[site].labels.Count != 0 ||
                code[site - 1].opcode != OpCodes.Ldfld || !Equals(code[site - 1].operand, initiator) ||
                code[site - 2].opcode != OpCodes.Ldarg_1 || code[site - 3].opcode != OpCodes.Ldarg_0)
            {
                return "unbound: the call site's argument shape differs (expected ldarg.0, ldarg.1, ldfld Initiator, call ProvokeAttackOfOpportunity)";
            }

            code[site].opcode = OpCodes.Call;
            code[site].operand = helper;
            code.Insert(site, new CodeInstruction(OpCodes.Ldarg_1));
            return null;
        }

        private static string TryBindCandidatesSite(List<CodeInstruction> code, MethodInfo helper)
        {
            var engagedBy = typeof(UnitCombatState).GetProperty("EngagedBy", BindingFlags.Instance | BindingFlags.Public)?.GetGetMethod();
            var combatState = typeof(UnitEntityData).GetProperty("CombatState", BindingFlags.Instance | BindingFlags.Public)?.GetGetMethod();
            if (engagedBy == null || combatState == null || helper == null)
            {
                return "unbound: UnitCombatState.EngagedBy, UnitEntityData.CombatState or the helper is unresolved";
            }

            var sites = Enumerable.Range(0, code.Count).Where(index => IsCall(code[index], engagedBy)).ToList();
            if (sites.Count != 1)
            {
                return "unbound: expected exactly one EngagedBy read, found " + sites.Count;
            }

            var site = sites[0];
            if (site < 2 || site + 4 >= code.Count || code[site].labels.Count != 0 ||
                !IsCall(code[site - 1], combatState) ||
                code[site - 2].opcode != OpCodes.Ldfld || (code[site - 2].operand as FieldInfo)?.FieldType != typeof(UnitEntityData) ||
                !IsLoadLocal(code[site + 1].opcode) || code[site + 2].opcode != OpCodes.Ldftn || !TakesOneUnit(code[site + 2].operand as MethodInfo) ||
                code[site + 3].opcode != OpCodes.Newobj || !IsUnitForEach(code[site + 4]))
            {
                return "unbound: the provocation loop's shape differs (expected ldfld unit, callvirt get_CombatState, callvirt get_EngagedBy, " +
                    "ldloc, ldftn, newobj Action, call ForEach)";
            }

            code[site].opcode = OpCodes.Call;
            code[site].operand = helper;
            code.Insert(site, new CodeInstruction(OpCodes.Ldarg_0));
            return null;
        }

        private static bool IsCall(CodeInstruction instruction, MethodInfo method) =>
            (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) && Equals(instruction.operand, method);

        private static bool IsLoadLocal(OpCode opcode) =>
            opcode == OpCodes.Ldloc || opcode == OpCodes.Ldloc_S || opcode == OpCodes.Ldloc_0 || opcode == OpCodes.Ldloc_1 ||
            opcode == OpCodes.Ldloc_2 || opcode == OpCodes.Ldloc_3;

        private static bool TakesOneUnit(MethodInfo method)
        {
            var parameters = method?.GetParameters();
            return parameters != null && parameters.Length == 1 && parameters[0].ParameterType == typeof(UnitEntityData);
        }

        // Kingmaker.Utility.LinqExtensions.ForEach<UnitEntityData>(IEnumerable<UnitEntityData>, Action<UnitEntityData>): the helper's
        // IEnumerable<UnitEntityData> result is exactly this call's first parameter type.
        private static bool IsUnitForEach(CodeInstruction instruction)
        {
            var method = instruction.operand as MethodInfo;
            if (instruction.opcode != OpCodes.Call || method == null || method.Name != "ForEach" || !method.IsStatic)
            {
                return false;
            }
            var parameters = method.GetParameters();
            return parameters.Length == 2 && parameters[0].ParameterType == typeof(IEnumerable<UnitEntityData>) &&
                parameters[1].ParameterType == typeof(Action<UnitEntityData>);
        }
    }
}
