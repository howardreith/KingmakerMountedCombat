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
    // The three exact call sites of installed UnitCombatEngagementController the mounted ranged provocation bridge rewrites
    // (Kingmaker 2.1.7b; pinned against the installed IL in scripts/Test-MountedRangedProvocationNativeContract.ps1):
    //
    //   OnEventDidTrigger(RuleAttackRoll) 06009352, the whole method (16 instructions):
    //     ldarg.1; callvirt get_AttackType; ldc.i4.2; beq A; ldarg.1; callvirt get_AttackType; ldc.i4.3; bne.un R;
    //     A: ldarg.1; callvirt get_DoNotProvokeAttacksOfOpportunity; brtrue R; ldarg.0; ldarg.1; ldfld Initiator;
    //     call ProvokeAttackOfOpportunity; R: ret
    //   becomes ...; ldfld Initiator; ldarg.1; call rollHelper(controller, unit, rule); R: ret      (the helper makes native's call first)
    //
    //   Tick 0600934C, the whole provocation loop over native's queue, contiguous (E is the queue's own enumerator):
    //     ldarg.0; ldfld m_UnitsProvokeAttackOfOpportunity; callvirt GetEnumerator; stloc E; [try] br COND;
    //     BODY: newobj closure; stloc C; ldloc C; ldloca E; call Enumerator.get_Current; stfld closure.unit;
    //     ldloc C; ldfld closure.unit; callvirt get_CombatState; callvirt get_EngagedBy;
    //     ldloc C; ldftn closure.<Tick>b__0; newobj Action<UnitEntityData>; call LinqExtensions.ForEach<UnitEntityData>;
    //     COND: ldloca E; call Enumerator.MoveNext; brtrue BODY; leave OUT; [finally] ldloca E; constrained Enumerator;
    //     callvirt IDisposable.Dispose; endfinally; OUT: ldarg.0; ldfld m_ForceAttackOfOpportunity; callvirt Clear;
    //     ldarg.0; ldfld m_UnitsProvokeAttackOfOpportunity; callvirt Clear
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
        // Observed, not rewritten: TickUnit (native's per-unit engagement refresh) and UnitCombatState.Clear (native's end of a unit's
        // engagements; called by LeaveCombat and the constructor only).
        internal const int EngagementRefreshToken = 0x0600934D;
        // Harmony priorities of TickUnit's two observers. The prefix has the lowest (Priority.Last): it reads after every other
        // mod's prefix, so what it reads is what native's refresh is about to see. The postfix has the highest (Priority.First):
        // it reads before any other mod's postfix, so what it reads is what native's refresh left.
        internal const int EngagementRefreshPrefixPriority = 0;
        internal const int EngagementRefreshPostfixPriority = 800;
        internal const int EngagementClearToken = 0x060093A4;
        internal const string BoundStatus = "bound";

        // Native's provocation queue, read (never written) to learn whether it still holds a recorded rider.
        private static readonly FieldInfo QueueField = typeof(UnitCombatEngagementController).GetField(
            "m_UnitsProvokeAttackOfOpportunity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        internal static bool QueueResolved => QueueField != null && QueueField.FieldType == typeof(HashSet<UnitEntityData>);

        internal static bool QueueHolds(UnitCombatEngagementController controller, UnitEntityData unit)
        {
            var queue = controller == null || unit == null || !QueueResolved ? null : QueueField.GetValue(controller) as HashSet<UnitEntityData>;
            return queue != null && queue.Contains(unit);
        }

        internal static string RollSiteStatus { get; private set; } = "not attempted";

        internal static string TickSitesStatus { get; private set; } = "not attempted";

        // The status is that of the latest build of each method. It says what the helpers may do, not what was ever recorded: a
        // record is kept only while native's own queue still holds its rider (MountedRangedProvocationBridge), so a tick that ran
        // without its helpers cannot leave one behind, and reading the methods' instructions changes nothing.
        internal static bool Bound => QueueResolved && RollSiteStatus == BoundStatus && TickSitesStatus == BoundStatus;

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

        internal static List<CodeInstruction> BindTickSites(IEnumerable<CodeInstruction> instructions, MethodInfo candidatesHelper, MethodInfo clearedHelper)
        {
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
                code[0].opcode == OpCodes.Ldarg_1 && Is(code[1], OpCodes.Callvirt, attackType) && code[2].opcode == OpCodes.Ldc_I4_2 &&
                Branches(code[3], OpCodes.Beq, OpCodes.Beq_S, code[First]) &&
                code[4].opcode == OpCodes.Ldarg_1 && Is(code[5], OpCodes.Callvirt, attackType) && code[6].opcode == OpCodes.Ldc_I4_3 &&
                Branches(code[7], OpCodes.Bne_Un, OpCodes.Bne_Un_S, code[Return]) &&
                code[8].opcode == OpCodes.Ldarg_1 && Is(code[9], OpCodes.Callvirt, exempt) &&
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
            // The game's own ForEach over a sequence (one walk, disposed), by identity.
            var forEach = typeof(Kingmaker.Utility.LinqExtensions).GetMethods(BindingFlags.Static | BindingFlags.Public)
                .FirstOrDefault(method => method.Name == "ForEach" && method.IsGenericMethodDefinition && method.GetGenericArguments().Length == 1 &&
                    method.GetParameters().Length == 2 && method.GetParameters()[0].ParameterType.IsGenericType &&
                    method.GetParameters()[0].ParameterType.GetGenericTypeDefinition() == typeof(IEnumerable<>))?.MakeGenericMethod(typeof(UnitEntityData));
            var forced = typeof(UnitCombatEngagementController).GetField("m_ForceAttackOfOpportunity", Any);
            var forcedClear = forced?.FieldType.GetMethod("Clear", Type.EmptyTypes);
            var dispose = typeof(IDisposable).GetMethod("Dispose", Type.EmptyTypes);
            if (closureUnit == null || closureAsk == null || closureConstructor == null || queue == null || queue.FieldType != typeof(HashSet<UnitEntityData>) ||
                engagedBy == null || combatState == null || current == null || clear == null || getEnumerator == null || moveNext == null || action == null ||
                forEach == null || forEach.GetParameters()[1].ParameterType != typeof(Action<UnitEntityData>) || forced == null || forcedClear == null || dispose == null ||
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
            if (site < 14 || site + 19 >= code.Count)
            {
                return "unbound: the provocation loop is not the installed one (too short)";
            }
            var loop =
                code[site - 9].opcode == OpCodes.Newobj && Equals(code[site - 9].operand, closureConstructor) &&
                IsStoreLocal(code[site - 8]) &&
                SameLocal(code[site - 8], code[site - 7]) &&
                (code[site - 6].opcode == OpCodes.Ldloca || code[site - 6].opcode == OpCodes.Ldloca_S) &&
                Is(code[site - 5], OpCodes.Call, current) &&
                code[site - 4].opcode == OpCodes.Stfld && Equals(code[site - 4].operand, closureUnit) &&
                SameLocal(code[site - 8], code[site - 3]) &&
                code[site - 2].opcode == OpCodes.Ldfld && Equals(code[site - 2].operand, closureUnit) &&
                Is(code[site - 1], OpCodes.Callvirt, combatState) && code[site].opcode == OpCodes.Callvirt &&
                SameLocal(code[site - 8], code[site + 1]) &&
                code[site + 2].opcode == OpCodes.Ldftn && Equals(code[site + 2].operand, closureAsk) &&
                code[site + 3].opcode == OpCodes.Newobj && Equals(code[site + 3].operand, action) &&
                code[site + 4].opcode == OpCodes.Call && Equals(code[site + 4].operand, forEach);
            if (!loop)
            {
                return "unbound: the provocation loop is not the installed one (closure of the queued unit, its CombatState.EngagedBy, native's delegate and ForEach)";
            }
            // The unit in that closure is the current element of native's provocation queue itself. The whole loop is contiguous
            // and nothing else touches its enumerator: taken from that queue's field, stored, branched to the condition; the body;
            // the condition advancing the same enumerator and returning to the body; the exit.
            var starts = Enumerable.Range(0, code.Count).Where(index => IsCall(code[index], getEnumerator)).ToList();
            var advances = Enumerable.Range(0, code.Count).Where(index => IsCall(code[index], moveNext)).ToList();
            if (starts.Count != 1 || advances.Count != 1)
            {
                return "unbound: expected exactly one enumerator of a unit set and one MoveNext, found " + starts.Count + " and " + advances.Count;
            }
            var enumerator = LocalOf(code[site - 11], false);
            if (starts[0] != site - 12 || advances[0] != site + 6 || code[site - 12].opcode != OpCodes.Callvirt || code[site + 6].opcode != OpCodes.Call ||
                code[site - 14].opcode != OpCodes.Ldarg_0 || code[site - 13].opcode != OpCodes.Ldfld || !Equals(code[site - 13].operand, queue) ||
                enumerator == null || !enumerator.Equals(AddressedLocal(code[site - 6])) || !enumerator.Equals(AddressedLocal(code[site + 5])) ||
                !Branches(code[site - 10], OpCodes.Br, OpCodes.Br_S, code[site + 5]) ||
                !Branches(code[site + 7], OpCodes.Brtrue, OpCodes.Brtrue_S, code[site - 9]) ||
                !Branches(code[site + 8], OpCodes.Leave, OpCodes.Leave_S, code[site + 13]))
            {
                return "unbound: the provocation loop does not enumerate native's provocation queue as the installed method does";
            }
            // The loop's one way out: native's finally disposes that enumerator, and the exit lands on native's two clears (the
            // forced list, then the provocation queue), so every completed loop is followed by the queue's clear.
            var tail =
                AddressedLocal(code[site + 9]) != null && enumerator.Equals(AddressedLocal(code[site + 9])) &&
                code[site + 10].opcode == OpCodes.Constrained && Equals(code[site + 10].operand, typeof(HashSet<UnitEntityData>.Enumerator)) &&
                code[site + 11].opcode == OpCodes.Callvirt && Equals(code[site + 11].operand, dispose) &&
                code[site + 12].opcode == OpCodes.Endfinally &&
                code[site + 13].opcode == OpCodes.Ldarg_0 &&
                code[site + 14].opcode == OpCodes.Ldfld && Equals(code[site + 14].operand, forced) &&
                Is(code[site + 15], OpCodes.Callvirt, forcedClear) &&
                code[site + 16].opcode == OpCodes.Ldarg_0 &&
                code[site + 17].opcode == OpCodes.Ldfld && Equals(code[site + 17].operand, queue) &&
                clears[0] == site + 18 && code[site + 18].opcode == OpCodes.Callvirt;
            if (!tail)
            {
                return "unbound: the provocation loop's exit is not the installed one (dispose the enumerator, clear the forced list, clear the provocation queue)";
            }

            // Nothing else branches into the loop, and it lies in native's one protected region, which begins at its first branch
            // (the two loop labels are the body's and the condition's own).
            for (var index = site - 14; index <= site + 18; index++)
            {
                var labels = index == site - 9 || index == site + 5 || index == site + 13 ? 1 : 0;
                var marker = index == site - 10 ? Harmony12.ILCopying.ExceptionBlockType.BeginExceptionBlock :
                    index == site + 9 ? Harmony12.ILCopying.ExceptionBlockType.BeginFinallyBlock :
                    index == site + 12 ? Harmony12.ILCopying.ExceptionBlockType.EndExceptionBlock : (Harmony12.ILCopying.ExceptionBlockType?)null;
                if (code[index].labels.Count != labels || code[index].blocks.Count != (marker.HasValue ? 1 : 0) ||
                    marker.HasValue && code[index].blocks[0].blockType != marker.Value)
                {
                    return "unbound: the provocation loop carries a label or an exception boundary the installed method does not";
                }
            }
            // Native's clear of that same queue, verified above as the end of the loop's exit.
            var cleared = clears[0];

            // The later site first, so the earlier index stays valid.
            code[cleared].opcode = OpCodes.Call;
            code[cleared].operand = clearedHelper;
            code.Insert(cleared, new CodeInstruction(OpCodes.Ldarg_0));
            code[site].opcode = OpCodes.Call;
            code[site].operand = candidatesHelper;
            code.Insert(site, new CodeInstruction(OpCodes.Ldarg_0));
            return null;
        }

        // The installed call, by its exact opcode.
        private static bool Is(CodeInstruction instruction, OpCode opcode, MethodInfo method) => instruction.opcode == opcode && Equals(instruction.operand, method);

        // Any call of the method (for counting how often the method appears at all).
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
    }
}
