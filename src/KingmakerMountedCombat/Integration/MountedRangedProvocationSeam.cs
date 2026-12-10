using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;

namespace KingmakerMountedCombat.Integration
{
    // The three exact call sites of installed UnitCombatEngagementController the mounted ranged provocation bridge is reached from
    // (Kingmaker 2.1.7b; pinned against the installed IL in scripts/Test-MountedRangedProvocationNativeContract.ps1):
    //
    //   OnEventDidTrigger(RuleAttackRoll) 06009352, the whole method (16 instructions):
    //     ldarg.1; callvirt get_AttackType; ldc.i4.2; beq A; ldarg.1; callvirt get_AttackType; ldc.i4.3; bne.un R;
    //     A: ldarg.1; callvirt get_DoNotProvokeAttacksOfOpportunity; brtrue R; ldarg.0; ldarg.1; ldfld Initiator;
    //     call ProvokeAttackOfOpportunity; R: ret
    //   becomes ...; ldfld Initiator; ldarg.1; call rollHelper(controller, unit, rule); R: ret      (the helper makes native's call first)
    //
    //   Tick 0600934C, the provocation loop over native's queue (E is the queue's own enumerator: ldarg.0; ldfld
    //   m_UnitsProvokeAttackOfOpportunity; callvirt GetEnumerator; stloc E, advanced by ldloca E; call MoveNext; brtrue to the body):
    //     newobj closure; stloc C; ldloc C; ldloca E; call Enumerator.get_Current; stfld closure.unit;
    //     ldloc C; ldfld closure.unit; callvirt get_CombatState; callvirt get_EngagedBy;
    //     ldloc C; ldftn closure.<Tick>b__0; newobj Action<UnitEntityData>; call LinqExtensions.ForEach<UnitEntityData>
    //   becomes ...; callvirt get_CombatState; ldarg.0; call candidatesHelper(state, controller); ldloc C; ...   (native's read first)
    //
    //   Tick, after the loop: ldarg.0; ldfld m_UnitsProvokeAttackOfOpportunity; callvirt HashSet<UnitEntityData>.Clear
    //   becomes ...; ldfld m_UnitsProvokeAttackOfOpportunity; ldarg.0; call clearedHelper(queue, controller)   (native's clear first)
    //
    // The repair is additive: unbound, the game behaves as it did before it. A method that is not exactly what is written above
    // (another mod's transpiler ran first) is therefore left exactly as found and reported, instead of failing the mod's whole patch
    // set; and the helpers do nothing unless both methods are bound (Bound), so no half of the seam ever acts alone.
    internal static class MountedRangedProvocationSeam
    {
        internal const int RangedRollHandlerToken = 0x06009352;
        internal const int EngagementTickToken = 0x0600934C;
        internal const int OpportunityAttackToken = 0x060093A1;
        internal const string BoundStatus = "bound";

        internal static string RollSiteStatus { get; private set; } = "not attempted";

        internal static string TickSitesStatus { get; private set; } = "not attempted";

        internal static bool Bound => RollSiteStatus == BoundStatus && TickSitesStatus == BoundStatus;

        // Every time Harmony builds either method (at installation, and again whenever any mod patches it later) is a new binding.
        // Zero unless both methods are bound; otherwise the number of the current binding. A record made under one binding is not
        // used under another: between the two, a method may have run without its helpers.
        internal static int BoundEpoch => Bound ? epoch : 0;

        private static int epoch;

        internal static List<CodeInstruction> BindRollSite(IEnumerable<CodeInstruction> instructions, MethodInfo helper)
        {
            epoch = epoch == int.MaxValue ? 1 : epoch + 1;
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

        internal static List<CodeInstruction> BindTickSites(IEnumerable<CodeInstruction> instructions, MethodInfo candidatesHelper, MethodInfo clearedHelper)
        {
            epoch = epoch == int.MaxValue ? 1 : epoch + 1;
            var code = instructions.ToList();
            try
            {
                TickSitesStatus = TryBindTickSites(code, candidatesHelper, clearedHelper) ?? BoundStatus;
            }
            catch (Exception error)
            {
                TickSitesStatus = "unbound: " + error.GetType().Name + " " + error.Message;
            }
            return code;
        }

        // Each method returns null when it rewrote its sites, otherwise the reason everything was left untouched. Every check precedes
        // the first write.
        private static string TryBindRollSite(List<CodeInstruction> code, MethodInfo helper)
        {
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var provoke = typeof(UnitCombatEngagementController).GetMethod("ProvokeAttackOfOpportunity", Any, null, new[] { typeof(UnitEntityData) }, null);
            var initiator = typeof(RulebookEvent).GetField("Initiator", Any);
            var attackType = typeof(RuleAttackRoll).GetProperty("AttackType", Any)?.GetGetMethod(true);
            var exempt = typeof(RuleAttackRoll).GetProperty("DoNotProvokeAttacksOfOpportunity", Any)?.GetGetMethod(true);
            if (provoke == null || initiator == null || attackType == null || exempt == null || helper == null)
            {
                return "unbound: a native member of the ranged roll handler or the helper is unresolved";
            }

            // The whole handler: the ranged guard, the exemption and the one queueing call, with every branch landing where native's does.
            const int First = 8, Return = 15, Site = 14;
            if (code.Count != 16)
            {
                return "unbound: the ranged roll handler has " + code.Count + " instructions, not the installed 16";
            }
            var shape =
                code[0].opcode == OpCodes.Ldarg_1 && IsCall(code[1], attackType) && code[2].opcode == OpCodes.Ldc_I4_2 &&
                Branches(code[3], OpCodes.Beq, OpCodes.Beq_S, code[First]) &&
                code[4].opcode == OpCodes.Ldarg_1 && IsCall(code[5], attackType) && code[6].opcode == OpCodes.Ldc_I4_3 &&
                Branches(code[7], OpCodes.Bne_Un, OpCodes.Bne_Un_S, code[Return]) &&
                code[8].opcode == OpCodes.Ldarg_1 && IsCall(code[9], exempt) &&
                Branches(code[10], OpCodes.Brtrue, OpCodes.Brtrue_S, code[Return]) &&
                code[11].opcode == OpCodes.Ldarg_0 && code[12].opcode == OpCodes.Ldarg_1 &&
                code[13].opcode == OpCodes.Ldfld && Equals(code[13].operand, initiator) &&
                code[Site].opcode == OpCodes.Call && Equals(code[Site].operand, provoke) && code[Return].opcode == OpCodes.Ret;
            if (!shape)
            {
                return "unbound: the ranged roll handler is not the installed method (ranged or ranged-touch, not exempt, then one ProvokeAttackOfOpportunity(Initiator))";
            }
            for (var index = 0; index < code.Count; index++)
            {
                if (code[index].blocks.Count != 0 || index != First && index != Return && code[index].labels.Count != 0)
                {
                    return "unbound: the ranged roll handler carries a label or an exception boundary the installed method does not";
                }
            }

            code[Site].operand = helper;
            code.Insert(Site, new CodeInstruction(OpCodes.Ldarg_1));
            return null;
        }

        private static string TryBindTickSites(List<CodeInstruction> code, MethodInfo candidatesHelper, MethodInfo clearedHelper)
        {
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var closure = typeof(UnitCombatEngagementController).GetNestedType("<>c__DisplayClass4_0", BindingFlags.NonPublic);
            var closureUnit = closure?.GetField("unit", Any);
            var closureAsk = closure?.GetMethod("<Tick>b__0", Any);
            var closureConstructor = closure?.GetConstructor(Any, null, Type.EmptyTypes, null);
            var queue = typeof(UnitCombatEngagementController).GetField("m_UnitsProvokeAttackOfOpportunity", Any);
            var engagedBy = typeof(UnitCombatState).GetProperty("EngagedBy", BindingFlags.Instance | BindingFlags.Public)?.GetGetMethod();
            var combatState = typeof(UnitEntityData).GetProperty("CombatState", BindingFlags.Instance | BindingFlags.Public)?.GetGetMethod();
            var current = typeof(HashSet<UnitEntityData>.Enumerator).GetProperty("Current")?.GetGetMethod();
            var clear = typeof(HashSet<UnitEntityData>).GetMethod("Clear", Type.EmptyTypes);
            var getEnumerator = typeof(HashSet<UnitEntityData>).GetMethod("GetEnumerator", Type.EmptyTypes);
            var moveNext = typeof(HashSet<UnitEntityData>.Enumerator).GetMethod("MoveNext", Type.EmptyTypes);
            var action = typeof(Action<UnitEntityData>).GetConstructor(new[] { typeof(object), typeof(IntPtr) });
            if (closureUnit == null || closureAsk == null || closureConstructor == null || queue == null || queue.FieldType != typeof(HashSet<UnitEntityData>) ||
                engagedBy == null || combatState == null || current == null || clear == null || getEnumerator == null || moveNext == null || action == null ||
                candidatesHelper == null || clearedHelper == null)
            {
                return "unbound: a native member of the engagement tick or a helper is unresolved";
            }

            var reads = Enumerable.Range(0, code.Count).Where(index => IsCall(code[index], engagedBy)).ToList();
            var clears = Enumerable.Range(0, code.Count).Where(index => IsCall(code[index], clear)).ToList();
            if (reads.Count != 1 || clears.Count != 1)
            {
                return "unbound: expected exactly one EngagedBy read and one provocation queue Clear, found " + reads.Count + " and " + clears.Count;
            }

            // The loop body, from the closure that holds the queued unit to native's own ForEach over that unit's EngagedBy: the same
            // closure local throughout, filled from the queue's enumerator, and native's own delegate asking each unit.
            var site = reads[0];
            if (site < 9 || site + 4 >= code.Count)
            {
                return "unbound: the provocation loop is not the installed one (too short)";
            }
            var loop =
                code[site - 9].opcode == OpCodes.Newobj && Equals(code[site - 9].operand, closureConstructor) &&
                IsStoreLocal(code[site - 8]) &&
                SameLocal(code[site - 8], code[site - 7]) &&
                (code[site - 6].opcode == OpCodes.Ldloca || code[site - 6].opcode == OpCodes.Ldloca_S) &&
                IsCall(code[site - 5], current) &&
                code[site - 4].opcode == OpCodes.Stfld && Equals(code[site - 4].operand, closureUnit) &&
                SameLocal(code[site - 8], code[site - 3]) &&
                code[site - 2].opcode == OpCodes.Ldfld && Equals(code[site - 2].operand, closureUnit) &&
                IsCall(code[site - 1], combatState) &&
                SameLocal(code[site - 8], code[site + 1]) &&
                code[site + 2].opcode == OpCodes.Ldftn && Equals(code[site + 2].operand, closureAsk) &&
                code[site + 3].opcode == OpCodes.Newobj && Equals(code[site + 3].operand, action) &&
                IsUnitForEach(code[site + 4]);
            if (!loop)
            {
                return "unbound: the provocation loop is not the installed one (closure of the queued unit, its CombatState.EngagedBy, native's delegate and ForEach)";
            }
            // The unit in that closure is the current element of native's provocation queue itself: the one enumerator in the method
            // is taken from that queue's field, the loop reads its Current, and its MoveNext returns to the loop body.
            var starts = Enumerable.Range(0, code.Count).Where(index => IsCall(code[index], getEnumerator)).ToList();
            var advances = Enumerable.Range(0, code.Count).Where(index => IsCall(code[index], moveNext)).ToList();
            if (starts.Count != 1 || advances.Count != 1)
            {
                return "unbound: expected exactly one enumerator of a unit set and one MoveNext, found " + starts.Count + " and " + advances.Count;
            }
            var start = starts[0];
            var advance = advances[0];
            if (start < 2 || start + 1 >= site - 9 || advance <= site + 4 || advance < 1 || advance + 1 >= code.Count ||
                code[start - 1].opcode != OpCodes.Ldfld || !Equals(code[start - 1].operand, queue) || code[start - 2].opcode != OpCodes.Ldarg_0 ||
                LocalOf(code[start + 1], false) == null || !LocalOf(code[start + 1], false).Equals(AddressedLocal(code[site - 6])) ||
                !LocalOf(code[start + 1], false).Equals(AddressedLocal(code[advance - 1])) ||
                !Branches(code[advance + 1], OpCodes.Brtrue, OpCodes.Brtrue_S, code[site - 9]))
            {
                return "unbound: the provocation loop does not enumerate native's provocation queue as the installed method does";
            }

            // Nothing branches into, or begins or ends an exception region inside, the rewritten stretch (the loop's own label is on
            // its first instruction, before it).
            for (var index = site - 8; index <= site + 4; index++)
            {
                if (code[index].labels.Count != 0 || code[index].blocks.Count != 0)
                {
                    return "unbound: the provocation loop carries a label or an exception boundary the installed method does not";
                }
            }

            // Native's clear of that same queue, after the loop.
            var cleared = clears[0];
            if (cleared <= site + 4 || cleared < 2 ||
                code[cleared - 1].opcode != OpCodes.Ldfld || !Equals(code[cleared - 1].operand, queue) || code[cleared - 2].opcode != OpCodes.Ldarg_0 ||
                code[cleared].labels.Count != 0 || code[cleared].blocks.Count != 0 || code[cleared - 1].labels.Count != 0 || code[cleared - 1].blocks.Count != 0)
            {
                return "unbound: the provocation queue's Clear is not the installed one (after the loop: ldarg.0, ldfld m_UnitsProvokeAttackOfOpportunity, callvirt Clear)";
            }

            // The later site first, so the earlier index stays valid.
            code[cleared].opcode = OpCodes.Call;
            code[cleared].operand = clearedHelper;
            code.Insert(cleared, new CodeInstruction(OpCodes.Ldarg_0));
            code[site].opcode = OpCodes.Call;
            code[site].operand = candidatesHelper;
            code.Insert(site, new CodeInstruction(OpCodes.Ldarg_0));
            return null;
        }

        private static bool IsCall(CodeInstruction instruction, MethodInfo method) =>
            (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) && Equals(instruction.operand, method);

        // A branch of this kind (either length) whose one target label is on the given instruction.
        private static bool Branches(CodeInstruction instruction, OpCode longForm, OpCode shortForm, CodeInstruction target) =>
            (instruction.opcode == longForm || instruction.opcode == shortForm) && instruction.operand is Label && target.labels.Contains((Label)instruction.operand);

        private static bool IsStoreLocal(CodeInstruction instruction) => LocalOf(instruction, false) != null;

        // Both instructions address the same local: the first stores or loads it, the second loads it.
        private static bool SameLocal(CodeInstruction first, CodeInstruction second)
        {
            var a = LocalOf(first, false) ?? LocalOf(first, true);
            var b = LocalOf(second, true);
            return a != null && b != null && a.Equals(b);
        }

        // The local an instruction stores (load false) or loads (load true), as a comparable key; null for anything else.
        private static object LocalOf(CodeInstruction instruction, bool load)
        {
            var opcode = instruction.opcode;
            if (opcode == (load ? OpCodes.Ldloc_0 : OpCodes.Stloc_0)) return 0;
            if (opcode == (load ? OpCodes.Ldloc_1 : OpCodes.Stloc_1)) return 1;
            if (opcode == (load ? OpCodes.Ldloc_2 : OpCodes.Stloc_2)) return 2;
            if (opcode == (load ? OpCodes.Ldloc_3 : OpCodes.Stloc_3)) return 3;
            if (opcode != (load ? OpCodes.Ldloc : OpCodes.Stloc) && opcode != (load ? OpCodes.Ldloc_S : OpCodes.Stloc_S)) return null;
            var local = instruction.operand as LocalVariableInfo;
            if (local != null) return local.LocalIndex;
            return instruction.operand == null ? null : (object)Convert.ToInt32(instruction.operand);
        }

        // The local an instruction takes the address of (ldloca), as the same comparable key; null for anything else.
        private static object AddressedLocal(CodeInstruction instruction)
        {
            if (instruction.opcode != OpCodes.Ldloca && instruction.opcode != OpCodes.Ldloca_S) return null;
            var local = instruction.operand as LocalVariableInfo;
            if (local != null) return local.LocalIndex;
            return instruction.operand == null ? null : (object)Convert.ToInt32(instruction.operand);
        }

        // Kingmaker.Utility.LinqExtensions.ForEach<UnitEntityData>(IEnumerable<UnitEntityData>, Action<UnitEntityData>): the helper's
        // IEnumerable<UnitEntityData> result is exactly this call's first parameter type.
        private static bool IsUnitForEach(CodeInstruction instruction)
        {
            var method = instruction.operand as MethodInfo;
            if (instruction.opcode != OpCodes.Call || method == null || method.Name != "ForEach" || !method.IsStatic || !method.IsGenericMethod ||
                method.DeclaringType == null || method.DeclaringType.FullName != "Kingmaker.Utility.LinqExtensions")
            {
                return false;
            }
            var parameters = method.GetParameters();
            return parameters.Length == 2 && parameters[0].ParameterType == typeof(IEnumerable<UnitEntityData>) &&
                parameters[1].ParameterType == typeof(Action<UnitEntityData>);
        }
    }
}
