# The native members the charge, surprise-round and interaction repairs rely on, read from the installed game (offline).
#   REGISTRATION  the three by-name patches go through the product's own PatchExact and the installed Harmony12, so Harmony builds each
#                 replacement and binds every parameter and field name. Only the jump into the live original is left out, as in
#                 Test-GunslingerClickComposition.ps1. A patch with a wrong name must fail there.
#   GATES         every check a full-round ability passes on a surprise turn, from the slot click to OnAction, and a scan of the whole
#                 assembly for any other reader of the charge component or the full-round budget.
#   ORDERS        every native site that issues an interaction order, and how a command ends when it is interrupted.
# No game method runs. Not native gameplay evidence.
[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration='Release')
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$lab=[IO.Path]::GetFullPath((Join-Path $repo '../..'))
$layout=(Get-Content -Raw (Join-Path $lab 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed=Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data/Managed'
$dll=Join-Path $repo "bin/$Configuration/KingmakerMountedCombat.dll"
if(-not(Test-Path -LiteralPath $dll -PathType Leaf)){throw "The product build is missing: $dll"}
$pin='3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb'
$actual=(Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $managed 'Assembly-CSharp.dll')).Hash.ToLowerInvariant()
if($actual -cne $pin){throw "Assembly-CSharp identity mismatch: $actual"}
Add-Type -TypeDefinition @'
using System; using System.IO; using System.Reflection;
public static class KmcBindingResolve
{
    public static void Init(string[] directories)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
        {
            var name = new AssemblyName(args.Name).Name;
            foreach (var directory in directories) { var path = Path.Combine(directory, name + ".dll"); if (File.Exists(path)) return Assembly.LoadFrom(path); }
            return null;
        };
    }
}
'@
[KmcBindingResolve]::Init(@($managed,(Join-Path $managed 'UnityModManager'),(Split-Path $dll)))
$refs=@((Join-Path $managed 'UnityModManager/0Harmony12.dll'),(Join-Path $managed 'UnityModManager/0Harmony.dll'),'System.Core')
Add-Type -ReferencedAssemblies $refs -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Serialization;

public static class KmcBindingProbe
{
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    static int passes, failures;
    static Assembly native, product;
    static readonly HashSet<MethodBase> boundary = new HashSet<MethodBase>();
    static int skipped;
    public static bool SkipDetour(MethodBase method) { if (!boundary.Contains(method)) return true; skipped++; return false; }
    public static void WrongName(bool requiredFullRoundX) { }

    static void Check(string label, bool ok, string detail)
    { if (ok) passes++; else failures++; Console.WriteLine((ok ? "PASS " : "FAIL ") + label + (detail == null ? "" : ": " + detail)); }
    static Exception Root(Exception error) { while (error.InnerException != null) error = error.InnerException; return error; }
    static MethodBase At(int token) { return native.ManifestModule.ResolveMethod(token); }
    static Type Type(string name) { return native.GetType(name, true); }

    // ---- IL ------------------------------------------------------------------------------------------------------------
    static readonly OpCode[] one = new OpCode[256], two = new OpCode[256];
    sealed class Ins { public OpCode Code; public int Token; }
    static List<Ins> Read(MethodBase method)
    {
        var list = new List<Ins>(); var body = method.GetMethodBody(); if (body == null) return list;
        var il = body.GetILAsByteArray(); var at = 0;
        while (at < il.Length)
        {
            var code = il[at] == 0xFE ? two[il[++at]] : one[il[at]]; at++;
            var ins = new Ins { Code = code };
            switch (code.OperandType)
            {
                case OperandType.InlineNone: break;
                case OperandType.ShortInlineBrTarget: case OperandType.ShortInlineI: case OperandType.ShortInlineVar: at += 1; break;
                case OperandType.InlineVar: at += 2; break;
                case OperandType.InlineI8: case OperandType.InlineR: at += 8; break;
                case OperandType.InlineSwitch: at += 4 + 4 * BitConverter.ToInt32(il, at); break;
                default: ins.Token = BitConverter.ToInt32(il, at); at += 4; break;
            }
            list.Add(ins);
        }
        return list;
    }
    static bool IsCall(Ins i) { return i.Code == OpCodes.Call || i.Code == OpCodes.Callvirt || i.Code == OpCodes.Newobj; }
    static string Name(MethodBase m)
    { return m.DeclaringType.Name + "." + m.Name + (m.IsGenericMethod ? "<" + string.Join(",", m.GetGenericArguments().Select(a => a.Name).ToArray()) + ">" : ""); }
    static MethodBase Resolve(MethodBase owner, int token)
    { return owner.Module.ResolveMethod(token, owner.DeclaringType.IsGenericType ? owner.DeclaringType.GetGenericArguments() : null, owner.IsGenericMethod ? owner.GetGenericArguments() : null); }
    static List<string> Calls(MethodBase method) { return Read(method).Where(IsCall).Select(i => Name(Resolve(method, i.Token))).ToList(); }

    // ---- registration ----------------------------------------------------------------------------------------------------
    static string Register(Harmony12.HarmonyInstance harmony, MethodBase original, string prefix, string postfix, string transpiler = null)
    {
        var controller = product.GetType("KingmakerMountedCombat.Integration.MountedPatchController", true);
        var instance = FormatterServices.GetUninitializedObject(controller);
        controller.GetField("harmony", All).SetValue(instance, harmony);
        try
        {
            controller.GetMethod("PatchExact", All).Invoke(instance, new object[] { original.DeclaringType, original.Name, original.MetadataToken,
                original.GetParameters().Select(p => p.ParameterType).ToArray(), prefix, postfix, transpiler });
            return null;
        }
        catch (Exception error) { var root = Root(error); return root.GetType().Name + ": " + root.Message; }
    }

    public static int Run(string managed, string dll)
    {
        foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            var code = (OpCode)field.GetValue(null); var value = (ushort)code.Value;
            if (value < 0x100) one[value] = code; else if ((value & 0xFF00) == 0xFE00) two[value & 0xFF] = code;
        }
        native = Assembly.LoadFrom(System.IO.Path.Combine(managed, "Assembly-CSharp.dll"));
        product = Assembly.LoadFrom(dll);
        Console.WriteLine("INFO product MVID " + product.ManifestModule.ModuleVersionId + "; Harmony12 " + typeof(Harmony12.HarmonyInstance).Assembly.GetName().Version);

        var slot = At(0x06002F3C); var interact = At(0x060093E5); var icon = At(0x06003795); var padLabel = At(0x0600551A); var pad = At(0x06005D11);
        foreach (var method in new[] { slot, interact, icon, padLabel, pad }) boundary.Add(method);
        var probe = Harmony12.HarmonyInstance.Create("probe.boundary");
        probe.Patch(typeof(HarmonyLib.CodeInstruction).Assembly.GetType("HarmonyLib.PatchTools", true).GetMethod("DetourMethod", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic),
            new Harmony12.HarmonyMethod(typeof(KmcBindingProbe).GetMethod("SkipDetour")), null, null);
        var mounted = Harmony12.HarmonyInstance.Create("KingmakerMountedCombat.Feasibility");
        try
        {
            var before = skipped;
            var error = Register(mounted, slot, null, "SurpriseChargeSlotPostfix");
            Check("REGISTRATION CanUseByActionType builds its replacement with SurpriseChargeSlotPostfix", error == null && skipped == before + 1, error);
            before = skipped; error = Register(mounted, interact, "TrapClickScopePrefix", "TrapClickScopePostfix");
            Check("REGISTRATION TryInteract builds its replacement with TrapClickScopePrefix and TrapClickScopePostfix", error == null && skipped == before + 1, error);
            before = skipped; error = Register(mounted, icon, "InteractionIconPrefix", "PlayerInputPostfix");
            Check("REGISTRATION the interaction icon's OnClick builds its replacement with InteractionIconPrefix and PlayerInputPostfix", error == null && skipped == before + 1, error);
            before = skipped; error = Register(mounted, padLabel, "PlayerInputPrefix", "PlayerInputPostfix") ?? Register(mounted, pad, "PlayerInputPrefix", "PlayerInputPostfix");
            Check("REGISTRATION the gamepad's label and its interact button build their replacements with PlayerInputPrefix and PlayerInputPostfix", error == null && skipped == before + 2, error);
            before = skipped; string refusal = null;
            try { mounted.Patch(slot, null, new Harmony12.HarmonyMethod(typeof(KmcBindingProbe).GetMethod("WrongName")), null); }
            catch (Exception fault) { refusal = Root(fault).Message; }
            Check("REGISTRATION a parameter name the native method does not have fails while the replacement is built", refusal != null && refusal.Contains("requiredFullRoundX") && skipped == before, refusal);
        }
        finally { mounted.UnpatchAll("KingmakerMountedCombat.Feasibility"); probe.UnpatchAll("probe.boundary"); }

        // ---- gates, in the order the click meets them
        const string Charge = ".GetComponent<AbilityCustomCharge>";   // the blueprint extension or Unity's own
        Func<List<string>, string, bool> has = (calls, name) => calls.Contains(name);
        Func<List<string>, bool> blind = calls => !calls.Any(c => c.Contains("AbilityCustomCharge") || c.Contains("AbilityCustomOverrun") || c.EndsWith(".HasFullRoundAction") || c.EndsWith(".IsSurprising") || c.EndsWith(".IsActingSurpriseCommands"));
        var slotType = Type("Kingmaker.UI.UnitSettings.MechanicActionBarSlot");
        var baseTurn = Calls(slotType.GetMethod("CanUseIfTurnBased", All));
        Check("GATE 1 slot turn check: the turn's Unit is the slot's, not prone, able to end the turn; no component, budget or surprise test",
            Read(slotType.GetMethod("CanUseIfTurnBased", All)).Count(i => i.Code == OpCodes.Ldfld && native.ManifestModule.ResolveField(i.Token).Name == "Unit") >= 2 &&
            has(baseTurn, "ProneState.get_Active") && has(baseTurn, "TurnController.CanEndTurnAndNoActing") && blind(baseTurn), string.Join(", ", baseTurn.ToArray()));
        var abilityTurn = Calls(Type("Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility").GetMethod("CanUseIfTurnBased", All));
        Check("GATE 2 the ability slot asks gate 1 before CanUseByActionType", abilityTurn.IndexOf("MechanicActionBarSlot.CanUseIfTurnBased") == 0 && abilityTurn.Last() == "MechanicActionBarSlot.CanUseByActionType", string.Join(", ", abilityTurn.ToArray()));
        var slotCalls = Calls(slot);
        Check("GATE 3 CanUseByActionType 06002F3C tests the charge COMPONENT on a surprise turn, then the current turn's Standard",
            slotCalls.Count(c => c == "UnitEntityData.IsSurprising") == 2 && slotCalls.Any(c => c.EndsWith(Charge)) && has(slotCalls, "ActionsState.get_Standard") && has(slotCalls, "CombatAction.get_CanUseAbility") && !slotCalls.Any(c => c.EndsWith(".HasFullRoundAction")), null);
        var turn = Calls(slotType.GetMethod("get_TurnController", All)); var state = Calls(slotType.GetMethod("get_TurnState", All));
        Check("GATE 3 that Standard is CurrentTurn's, the one the postfix reads", turn.Last() == "CombatController.get_CurrentTurn" && state.Contains("MechanicActionBarSlot.get_TurnController") && state.Last() == "TurnController.get_ActionsStates", string.Join(", ", turn.Concat(state).ToArray()));
        var postfixCalls = Calls(product.GetType("KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods", true).GetMethod("SurpriseChargeSlotPostfix", All));
        Check("GATE 3 the product's postfix reads CurrentTurn's Standard by the same getters", new[] { "CombatController.get_CurrentTurn", "TurnController.get_ActionsStates", "ActionsState.get_Standard", "CombatAction.get_CanUseAbility" }.All(postfixCalls.Contains), null);
        var available = Calls(At(0x06002B49));
        Check("GATE 4 IsAvailableForCast 06002B49 tests a staggered caster for a full-round ability; no component, budget or surprise test",
            has(available, "AbilityData.get_RequireFullRoundAction") && has(available, "UnitState.HasCondition") && blind(available), null);
        var click = Calls(At(0x060093F6));
        Check("GATE 5 the target click tests CanTarget only", has(click, "AbilityData.CanTarget") && blind(click), null);
        var restrict = Calls(At(0x06009396));
        Check("GATE 6 command restriction 06009396 exempts a surprising unit for EVERY full-round ability, by the budget and not the component",
            At(0x06009396).Name == "ShouldRestrictCommand" && restrict.SequenceEqual(new[] { "UnitEntityData.IsSurprising", restrict[1], "UnitEntityData.HasFullRoundAction" }) && restrict[1].EndsWith(".IsFullRoundAbility"), string.Join(", ", restrict.ToArray()));
        var combat = Type("Kingmaker.Controllers.Combat.UnitCombatState");
        var cooldown = Calls(combat.GetMethods(All).Single(m => m.Name == "HasCooldownForCommand" && m.GetParameters()[0].ParameterType.Name == "CommandType"));
        Check("GATE 6 behind it the Standard slot asks HasStandardAction", has(cooldown, "UnitEntityData.HasStandardAction") && blind(cooldown), null);
        var tick = Calls(At(0x0600911D));
        Check("GATE 7 TickCommandTurnBased 0600911D ends an unstarted command by gates 4 and 6 only", has(tick, "AbilityData.get_IsAvailableForCast") && has(tick, "UnitCombatState.HasCooldownForCommand") && blind(tick), null);
        var start = Calls(Type("Kingmaker.Controllers.Units.UnitActionController").GetMethod("ShouldStartCommand", All));
        Check("GATE 8 ShouldStartCommand asks gate 6; busy hands only delay it", has(start, "UnitCombatState.HasCooldownForCommand") && has(start, "UnitCommand.get_DontWaitForHands") && blind(start), null);
        var act = Calls(At(0x06002737));
        Check("GATE 9 UnitUseAbility.OnAction asks IsAvailable and CanTarget again; no component, budget or surprise test", has(act, "AbilityData.get_IsAvailable") && has(act, "AbilityData.CanTarget") && blind(act), null);

        // ---- the whole assembly
        var engageReaders = new SortedSet<string>(StringComparer.Ordinal); var joiners = new SortedSet<string>(StringComparer.Ordinal);
        var readers = new Dictionary<string, SortedSet<string>>();
        foreach (var key in new[] { "component", "fullRound", "UnitInteractWithObject", "UnitInteractWithUnit", "UnitLootUnit" }) readers[key] = new SortedSet<string>(StringComparer.Ordinal);
        var unread = 0; var bodies = 0; var cache = new Dictionary<int, string>();
        foreach (var type in native.GetTypes())
        foreach (var method in type.GetMethods(All).Cast<MethodBase>().Concat(type.GetConstructors(All)))
        {
            List<Ins> body;
            try { body = Read(method); } catch (Exception) { unread++; continue; }
            if (body.Count > 0) bodies++;
            foreach (var ins in body)
            {
                if (!IsCall(ins)) continue;
                string name;
                if (!cache.TryGetValue(ins.Token, out name))
                {
                    try { name = Name(Resolve(method, ins.Token)); } catch (Exception) { name = ""; unread++; }
                    cache[ins.Token] = name;
                }
                if (name.EndsWith(".get_IsEngageUnit")) engageReaders.Add(Name(method));
                else if (name.EndsWith(".JoinCombat")) joiners.Add(Name(method));
                if (name.EndsWith(Charge)) readers["component"].Add(Name(method));
                else if (name == "UnitEntityData.HasFullRoundAction") readers["fullRound"].Add(Name(method));
                else if (ins.Code == OpCodes.Newobj && name.EndsWith("..ctor") && readers.ContainsKey(name.Substring(0, name.Length - 6))) readers[name.Substring(0, name.Length - 6)].Add(type.FullName + "." + method.Name);
            }
        }
        Action<string, string, string[]> exact = (label, key, expected) => Check(label, readers[key].SetEquals(expected), string.Join(", ", readers[key].ToArray()));
        Check("SCAN every method body and call of the assembly was read", unread == 0 && bodies > 30000, bodies + " bodies, " + unread + " unread");
        exact("SCAN the charge component is read by the slot, the hands wait, the path drawing and the kineticist only", "component", new[] { "KineticistController.TryRunKineticBladeActivationAction", "MechanicActionBarSlot.CanUseByActionType", "PathVisualizer.UpdateChargePath", "UnitUseAbility.get_DontWaitForHands" });
        exact("SCAN the full-round budget is read by the command restriction, the AI, the attack cursor and the prediction only", "fullRound",
            new[] { "AiAction.ScoreActor", "AiAction.ScorePath", "TurnController.UpdateSmartCursorVariants", "TurnController.CheckMagusPrediction", "UnitCombatState.ShouldRestrictCommand" });
        exact("ORDERS an object order is issued by the scenery click, the object's icon and the gamepad's label only", "UnitInteractWithObject", new[] {
            "Kingmaker.Controllers.Clicks.Handlers.ClickMapObjectHandler.TryInteract", "Kingmaker.UI.MapObjectOvertip.InteractiveObjectOvertipController.OnClick", "Kingmaker.UI._ConsoleUI.Overtips.EntityOvertipVM.Interact" });
        exact("ORDERS a conversation order is issued by the unit click and the gamepad only", "UnitInteractWithUnit", new[] {
            "Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler.OnClick", "Kingmaker.UI._ConsoleUI.InputLayers.InGameLayer.InGameInputLayer.OnInteract" });
        exact("ORDERS a corpse order is issued by the unit click and the gamepad only", "UnitLootUnit", new[] {
            "Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler.OnClick", "Kingmaker.UI._ConsoleUI.InputLayers.InGameLayer.InGameInputLayer.OnInteract" });

        // ---- a charge that opens a turn-based battle: how native finds the opener, gives it its turn and keeps its paid ability
        Func<MethodBase, string, int> read = (method, field) => Read(method).FindIndex(i => (i.Code == OpCodes.Ldfld || i.Code == OpCodes.Stfld) && native.ManifestModule.ResolveField(i.Token).Name == field);
        Func<MethodBase, string, int> called = (method, name) => Read(method).FindIndex(i => IsCall(i) && Name(Resolve(method, i.Token)) == name);
        Func<System.Type, string, MethodBase> one1 = (type, name) => type.GetMethods(All).Single(m => m.Name == name);
        var battle = Type("TurnBased.Controllers.CombatController"); var turns = Type("TurnBased.Controllers.TurnController");
        var useAbility = Type("Kingmaker.UnitLogic.Commands.UnitUseAbility"); var process = Type("Kingmaker.Controllers.AbilityExecutionProcess");
        var begin = one1(battle, "HandleCombatStart"); var beginCalls = Calls(begin);
        Check("OPENING the battle start asks for an unfinished surprise command and one selected unit, then marks the opener",
            has(beginCalls, "UnitEntityData.HasSurpriseCommand") && beginCalls.Any(c => c.EndsWith(".get_SelectedUnits")) && called(begin, "UnitEntityData.HasSurpriseCommand") < read(begin, "ActingInSurpriseRound"), null);
        Check("OPENING the next-unit choice passes over an opener without an unfinished offensive command", has(Calls(one1(battle, "ChooseNextUnit")), "UnitEntityData.HasOffensiveCommand"), null);
        var kinds = Type("TurnBased.Utility.UnitCommandExtensions"); var offensive = one1(kinds, "IsOffensiveCommand");
        Check("OPENING an unfinished ability aimed at an attackable unit is that command", has(Calls(offensive), "UnitCommand.get_IsFinished") && has(Calls(offensive), "UnitEntityData.CanAttack") &&
            Read(offensive).Any(i => i.Code == OpCodes.Isinst && native.ManifestModule.ResolveType(i.Token) == useAbility), null);
        var stopCommands = one1(turns, "InterruptCommands"); var prepare = one1(turns, "Prepare");
        Check("OPENING the opening turn keeps its unit's commands", read(stopCommands, "m_ActingInSurpriseRound") >= 0 && read(stopCommands, "m_ActingInSurpriseRound") < called(stopCommands, "UnitCommands.InterruptAll"), null);
        Check("OPENING preparation clears the cooldowns once, then charges the running ability", called(prepare, "TurnController.InterruptCommands") >= 0 &&
            called(prepare, "TurnController.InterruptCommands") < called(prepare, "Cooldowns.Clear") && called(prepare, "Cooldowns.Clear") < called(prepare, "UnitEntityData.UpdateCooldowns") &&
            Calls(prepare).Count(c => c == "UnitEntityData.UpdateCooldowns") == 1, null);
        var engage = "AbilityExecutionProcess.get_IsEngageUnit";
        Check("OPENING an engaging ability outlives OnAction, cannot be displaced and ends with its process", has(act, engage) && has(Calls(one1(useAbility, "get_IsInterruptible")), engage) &&
            has(Calls(one1(useAbility, "OnTick")), engage) && has(Calls(one1(useAbility, "OnTick")), "AbilityExecutionProcess.get_IsEnded"), null);
        Check("OPENING the process asks the ability's own component each time", has(Calls(one1(process, "get_IsEngageUnit")), "AbilityDeliverEffect.get_IsEngageUnit"), null);
        var logic = product.GetType("KingmakerMountedCombat.Integration.MountedChargeAbilityLogic", true).GetMethod("get_IsEngageUnit", All);
        Check("OPENING the mounted ability overrides that answer", logic != null && logic.GetBaseDefinition().DeclaringType.Name == "AbilityDeliverEffect", null);
        var notices = Type("Kingmaker.Controllers.OffensiveActionsController"); var memory = one1(Type("Kingmaker.Controllers.Units.UnitMemoryController"), "HandleUnitMakeOffensiveAction");
        Check("OPENING a hostile ability at its target raises the same two notices", has(Calls(one1(notices, "OnTryToApplyAbilityEffect")), "OffensiveActionsController.RaiseEvents") &&
            Calls(one1(notices, "RaiseEvents")).Count(c => c.StartsWith("EventBus.RaiseEvent<")) == 2, string.Join(", ", Calls(one1(notices, "RaiseEvents")).ToArray()));
        var announce = Calls(product.GetType("KingmakerMountedCombat.Integration.MountedCombatController", true).GetMethod("AnnounceOpeningCharge", All)).Where(c => c.StartsWith("EventBus.")).ToArray();
        Check("OPENING the product raises exactly those", announce.SequenceEqual(Calls(one1(notices, "RaiseEvents")).Where(c => c.StartsWith("EventBus."))), string.Join(", ", announce));
        Check("OPENING the notice puts each side in the other's memory", Calls(memory).Count(c => c == "UnitMemoryController.AddToMemory") == 2, null);
        Check("OPENING the engaging answer is read by the process and by the ability command's three members only, no other rule",
            engageReaders.SetEquals(new[] { "AbilityExecutionProcess.get_IsEngageUnit", "UnitUseAbility.OnAction", "UnitUseAbility.OnTick", "UnitUseAbility.get_IsInterruptible" }), string.Join(", ", engageReaders.ToArray()));
        Func<string, string[]> listeners = name => native.GetTypes().Where(t => !t.IsInterface && Type("Kingmaker.PubSubSystem." + name).IsAssignableFrom(t)).Select(t => t.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        var everyone = listeners("IUnitMakeOffensiveActionGlobalHandler"); var ownNotice = listeners("IUnitMakeOffensiveActionHandler");
        Check("OPENING the first notice reaches auto-pause, the command cancel, memory and stealth only", everyone.SequenceEqual(new[] { "AutoPauseController", "TurnBasedCommandCancelController", "UnitMemoryController", "UnitStealthController" }), string.Join(", ", everyone));
        Check("OPENING the second reaches the rider's own invisibility and offensive-action triggers only", ownNotice.SequenceEqual(new[] { "AddOffensiveActionTrigger", "BuffInvisibility" }), string.Join(", ", ownNotice));
        var cancelOthers = one1(Type("TurnBased.Controllers.TurnBasedCommandCancelController"), "HandleUnitMakeOffensiveAction"); var cancelCalls = Calls(cancelOthers);
        Check("OPENING only the unit that opened the battle cancels, and only the other controllable members' attack and ability",
            called(cancelOthers, "CombatController.IsActingSurpriseCommands") >= 0 && called(cancelOthers, "CombatController.IsActingSurpriseCommands") < called(cancelOthers, "UnitCommand.Interrupt") &&
            cancelCalls.Count(c => c == "UnitCommand.Interrupt") == 2 && cancelCalls.Count(c => c == "UnitCommands.GetCommand<UnitAttack>") == 1 && cancelCalls.Count(c => c == "UnitCommands.GetCommand<UnitUseAbility>") == 1 &&
            cancelCalls.Count(c => c == "UnitEntityData.get_IsDirectlyControllable") == 2 && Read(cancelOthers).FindLastIndex(i => i.Code == OpCodes.Ldfld && native.ManifestModule.ResolveField(i.Token).Name == "executor") > called(cancelOthers, "Enumerator.get_Current"), string.Join(", ", cancelCalls.ToArray()) + " | " + string.Join(" ", Read(cancelOthers).Select(i => i.Code.Name).ToArray()));
        Check("OPENING that interruption does not ask whether the command can be interrupted", !Calls(Type("Kingmaker.UnitLogic.Commands.Base.UnitCommand").GetMethod("Interrupt", All)).Contains("UnitCommand.get_IsInterruptible"), null);
        Check("OPENING the first place compares only the seconds since the last surprise action", beginCalls.Count(c => c == "UnitCombatState.get_LastSurpriseActionTime") == 1 && beginCalls.Count(c => c == "TimeSpan.get_Seconds") == 1 && !beginCalls.Contains("TimeSpan.get_TotalSeconds"), null);
        Check("OPENING the selection it counts is SelectionManager.Instance's, the one the product counts", has(beginCalls, "SelectionManager.get_Instance"), null);
        var join = Type("Kingmaker.Controllers.Combat.UnitCombatJoinController"); var joinTick = one1(join, "Tick"); var joinUnit = one1(join, "TickUnit");
        Check("OPENING units join only there, and always their whole group in one step", joiners.SetEquals(new[] { "UnitCombatJoinController.TickUnit", "UnitEntityData.JoinCombat" }) &&
            called(joinUnit, "UnitGroup.get_Count") >= 0 && Calls(joinUnit).Count(c => c == "UnitEntityData.JoinCombat") == 1, string.Join(", ", joiners.ToArray()));
        Check("OPENING every unit has joined before the party's combat is announced", called(joinTick, "UnitCombatJoinController.TickUnit") >= 0 &&
            called(joinTick, "UnitCombatJoinController.TickUnit") < Read(joinTick).FindLastIndex(i => IsCall(i) && Name(Resolve(joinTick, i.Token)).StartsWith("EventBus.RaiseEvent<IPartyCombatHandler>")), string.Join(", ", Calls(joinTick).ToArray()));
        var surprising = one1(battle, "IsSurprising");
        Check("OPENING a unit outside native's list is not surprising, and asking is safe", Calls(one1(battle, "FindUnitInfo")).Any(c => c.Contains(".FirstOrDefault<")) && has(Calls(surprising), "CombatController.FindUnitInfo") &&
            string.Join(" ", Read(surprising).Select(i => i.Code.Name).ToArray()).Contains("call dup brtrue.s pop ldc.i4.0 ret ldfld ret"), string.Join(", ", Calls(one1(battle, "FindUnitInfo")).ToArray()) + " | " + string.Join(" ", Read(surprising).Select(i => i.Code.Name).ToArray()));
        Check("OPENING native joins a battle by that memory", has(Calls(one1(Type("Kingmaker.Controllers.Combat.UnitCombatJoinController"), "ShouldEngageEnemy")), "UnitGroupMemory.Contains"), null);

        // ---- how a command ends
        var command = Type("Kingmaker.UnitLogic.Commands.Base.UnitCommand");
        var constructor = Calls(command.GetConstructors(All).Single());
        Check("ORDERS native marks a command constructed inside a cutscene", constructor.Any(c => c.StartsWith("ElementsContext.GetData<")) && Read(command.GetConstructors(All).Single()).Any(i => i.Code == OpCodes.Stfld && native.ManifestModule.ResolveField(i.Token).Name == "<Cutscene>k__BackingField"), null);
        var ended = command.GetMethod("OnEnded", All); var first = Read(ended).Take(3).ToList();
        Check("ENDING OnEnded marks the command finished before anything that can throw", first[0].Code == OpCodes.Ldarg_0 && first[1].Code == OpCodes.Ldc_I4_1 && first[2].Code == OpCodes.Call && Calls(ended)[0] == "UnitCommand.set_IsFinished", string.Join(", ", Calls(ended).Take(2).ToArray()));
        var interrupt = Calls(command.GetMethod("Interrupt", All));
        Check("ENDING Interrupt records its result, does nothing twice and reaches OnEnded", interrupt.SequenceEqual(new[] { "UnitCommand.get_Result", "UnitCommand.get_IsFinished", "UnitCommand.set_Result", "UnitCommand.OnEnded" }), string.Join(", ", interrupt.ToArray()));
        foreach (var name in new[] { "UnitInteractWithObject", "UnitInteractWithUnit", "UnitLootUnit" })
        {
            var own = Type("Kingmaker.UnitLogic.Commands." + name).GetMethod("OnEnded", All);
            var calls = own == null ? null : Calls(own);
            Check("ENDING " + name + (own == null ? " uses the base OnEnded" : " calls the base OnEnded first"), own == null || calls[0] == "UnitCommand.OnEnded", null);
        }
        Console.WriteLine("CHARGE AND INTERACTION NATIVE BINDINGS PASS=" + passes + " FAIL=" + failures + "; no game method executed");
        return failures == 0 ? 0 : 1;
    }
}
'@
if([KmcBindingProbe]::Run($managed,$dll)){throw 'Charge and interaction native binding contract failed'}
