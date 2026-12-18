using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Kingmaker.EntitySystem.Entities;
using Kingmaker;
using Kingmaker.EntitySystem;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Groups;
using TurnBased.Controllers;

// Drives the compiled product's DiagnosticNonPairPartyAiLease (with its ScopedDiagnosticAiLease) on genuine Kingmaker units, group
// and command slots created without the engine. Two native getters need a running game and are replaced by Harmony prefixes:
// IsDirectlyControllable (true here: ordinary party members) and IsAIEnabled (the raw field it reads for such a unit). Completion of a
// command is the native emptying of its slot (UnitCommands.RemoveFinishedAndUpdateQueue). Not native evidence.
public static class CavalierTacticianCombatLeaseProbe
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly FieldInfo RawAi = typeof(UnitEntityData).GetField("m_AiEnabled", F);
    static Type leaseType;
    static int passed, failed;

    static bool Controllable(ref bool __result) { __result = true; return false; }
    static bool AiEnabled(UnitEntityData __instance, ref bool __result) { __result = (bool)RawAi.GetValue(__instance); return false; }

    static void Check(bool condition, string name)
    {
        if (condition) passed++; else failed++;
        Console.WriteLine((condition ? "    PASS " : "    FAIL ") + name);
    }

    sealed class World
    {
        public readonly UnitGroup Group = new UnitGroup("<directly-controllable-unit>");
        public readonly UnitEntityData Rider, Horse, A, B, Main;
        public readonly object Lease = Activator.CreateInstance(leaseType, true);
        readonly Dictionary<UnitEntityData, bool> original = new Dictionary<UnitEntityData, bool>();

        public World()
        {
            Rider = Unit("rider", true); Horse = Unit("horse", true); A = Unit("hireA", true); B = Unit("hireB", false); Main = Unit("main", true);
            foreach (var unit in new[] { A, B, Main }) original[unit] = Ai(unit);
            leaseType.GetMethod("Acquire").Invoke(Lease, new object[] { Rider, Horse, null });
        }

        UnitEntityData Unit(string id, bool ai)
        {
            var unit = (UnitEntityData)FormatterServices.GetUninitializedObject(typeof(UnitEntityData));
            Set(unit, "UniqueId", id);
            unit.HoldingState = (SceneEntitiesState)FormatterServices.GetUninitializedObject(typeof(SceneEntitiesState));
            Set(unit, "Commands", new UnitCommands(unit));
            RawAi.SetValue(unit, ai);
            typeof(UnitEntityData).GetField("m_Group", F).SetValue(unit, Group);
            ((List<UnitReference>)typeof(UnitGroup).GetField("m_Units", F).GetValue(Group)).Add(unit);
            return unit;
        }

        static void Set(UnitEntityData unit, string name, object value)
        {
            for (var type = typeof(UnitEntityData); type != null; type = type.BaseType)
            {
                var field = type.GetField("<" + name + ">k__BackingField", F | BindingFlags.DeclaredOnly);
                if (field != null) { field.SetValue(unit, value); return; }
            }
            throw new MissingFieldException(name);
        }

        public static bool Ai(UnitEntityData unit) { return (bool)RawAi.GetValue(unit); }
        // What DiagnosticCombatTargetService.RefreshBidirectionalCombatMemoryLease asks of the lease on every frame.
        public bool Refresh() { return (bool)leaseType.GetMethod("ValidateActive").Invoke(Lease, null); }
        public string Error { get { return (string)leaseType.GetProperty("LastError").GetValue(Lease, null); } }
        public bool Restore() { return (bool)leaseType.GetMethod("RestoreAndVerify").Invoke(Lease, null); }
        public bool OriginalFlags { get { return original.All(pair => Ai(pair.Key) == pair.Value); } }
        public bool Call(string name, params object[] arguments)
        {
            var method = leaseType.GetMethod(name, F);
            if (method == null) throw new MissingMethodException("the lease has no " + name);
            return (bool)method.Invoke(Lease, arguments);
        }
        public void Abandon() { leaseType.GetMethod("AbandonPlannedMemberCommands", F).Invoke(Lease, null); }
        public bool Plan() { return Call("DeclareMemberCommandPlan", new[] { A, A, A, A, B }, Ids); }
    }

    static readonly string[] Ids = { "shareFirst.swift", "shareFirst.challenge", "challengeFirst.challenge", "challengeFirst.swift", "standardForm.standard" };
    static readonly UnitCommand.CommandType[] Types = { UnitCommand.CommandType.Swift, UnitCommand.CommandType.Swift, UnitCommand.CommandType.Swift, UnitCommand.CommandType.Swift, UnitCommand.CommandType.Standard };

    static UnitCommand Command() { return (UnitCommand)FormatterServices.GetUninitializedObject(typeof(UnitUseAbility)); }
    static UnitCommand Put(UnitEntityData unit, UnitCommand.CommandType type) { var command = Command(); unit.Commands.Raw[(int)type] = command; return command; }
    static void Clear(UnitEntityData unit, UnitCommand.CommandType type) { unit.Commands.Raw[(int)type] = null; }

    public static int Run(Assembly product)
    {
        passed = failed = 0;
        leaseType = product.GetType("KingmakerMountedCombat.Diagnostics.DiagnosticNonPairPartyAiLease", true);
        var harmony = Harmony12.HarmonyInstance.Create("probe.cavalier.tactician.lease");
        harmony.Patch(typeof(UnitEntityData).GetProperty("IsDirectlyControllable").GetGetMethod(), new Harmony12.HarmonyMethod(typeof(CavalierTacticianCombatLeaseProbe).GetMethod("Controllable", F)), null, null);
        harmony.Patch(typeof(UnitEntityData).GetProperty("IsAIEnabled").GetGetMethod(), new Harmony12.HarmonyMethod(typeof(CavalierTacticianCombatLeaseProbe).GetMethod("AiEnabled", F)), null, null);
        try { Cases(); }
        finally { harmony.UnpatchAll("probe.cavalier.tactician.lease"); }
        Console.WriteLine("  Tactician combat lease probe: PASS=" + passed + " FAIL=" + failed);
        return failed;
    }

    // What native 2.1.7b leaves on a refused command: the genuine UnitUseAbility.ForceFinishForTurnBased(Success), which
    // UnitActionController.TickCommandTurnBased calls for a blocked one, with a live act-event subscriber. Stand-ins for the running game:
    // turn-based combat on, the caster in combat, an unpaused Game instance, and no
    // weapon view to re-equip (NeedEquipWeapons).
    sealed class ActEvents : IUnitCommandActHandler { public int Count; public void HandleUnitCommandDidAct(UnitCommand command) { Count++; } }
    static readonly Game game = (Game)FormatterServices.GetUninitializedObject(typeof(Game));
    static bool True(ref bool __result) { __result = true; return false; }
    static bool False(ref bool __result) { __result = false; return false; }
    static bool GameInstance(ref Game __result) { __result = game; return false; }

    public static string NativeRefusal()
    {
        const string id = "probe.cavalier.tactician.refusal";
        var harmony = Harmony12.HarmonyInstance.Create(id);
        Action<MethodBase, string> stand = (method, name) => harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierTacticianCombatLeaseProbe).GetMethod(name, F)), null, null);
        stand(typeof(CombatController).GetMethod("IsInTurnBasedCombat", F), "True");
        stand(typeof(UnitEntityData).GetProperty("IsInCombat").GetGetMethod(), "True");
        stand(typeof(Game).GetProperty("Instance", F).GetGetMethod(), "GameInstance");
        stand(typeof(Game).GetProperty("IsPaused", F).GetGetMethod(), "False");
        stand(typeof(UnitUseAbility).GetProperty("NeedEquipWeapons", F).GetGetMethod(true), "False");
        var events = new ActEvents();
        var subscription = EventBus.Subscribe(events);
        try
        {
            var command = Command();
            typeof(UnitCommand).GetProperty("Executor", F).GetSetMethod(true).Invoke(command, new[] { FormatterServices.GetUninitializedObject(typeof(UnitEntityData)) });
            if (command.IsActed || command.IsFinished) throw new InvalidOperationException("The command did not start unfinished and unacted.");
            command.ForceFinishForTurnBased(UnitCommand.ResultType.Success);
            var count = events.Count;
            EventBus.RaiseEvent<IUnitCommandActHandler>(handler => handler.HandleUnitCommandDidAct(command));
            if (events.Count != count + 1) throw new InvalidOperationException("The act-event subscriber was not live.");
            return "acted=" + command.IsActed + ";finished=" + command.IsFinished + ";result=" + command.Result + ";started=" + command.IsStarted + ";events=" + count;
        }
        finally { subscription.Dispose(); harmony.UnpatchAll(id); }
    }

    static void Cases()
    {
        var world = new World();
        Check(world.Refresh() && !World.Ai(world.A) && !World.Ai(world.B) && !World.Ai(world.Main), "setup: the hires and the main character are leased with AI off and idle (" + world.Error + ")");

        // The prescribed sequence. A lease without a plan is driven as the unmodified driver drove it: no declaration at all.
        var planned = leaseType.GetMethod("DeclareMemberCommandPlan", F) != null;
        if (planned) Check(world.Plan(), "the five prescribed commands are declared once (" + world.Error + ")");
        for (var i = 0; i < Ids.Length; i++)
        {
            var actor = i < 4 ? world.A : world.B;
            var command = Command();
            var begun = !planned || world.Call("BeginPlannedMemberCommand", actor, Ids[i], command);
            actor.Commands.Raw[(int)Types[i]] = command;
            var one = world.Refresh(); var error = world.Error; var two = world.Refresh();
            Check(begun && one && two, "two pending frames of " + (i < 4 ? "A" : "B") + "'s " + Ids[i] + " keep the lease (" + error + ")");
            Clear(actor, Types[i]);
            Check((!planned || world.Call("EndPlannedMemberCommand", actor, Ids[i])) && world.Refresh(), Ids[i] + " settles back into the full invariant (" + world.Error + ")");
        }
        Check(world.Restore() && world.OriginalFlags, "original AI flags restored after the sequence (" + world.Error + ")");

        // Every guard that held before still holds for everyone else.
        world = new World(); Put(world.Main, UnitCommand.CommandType.Standard);
        Check(!world.Refresh(), "an undeclared command of the main character is refused");
        Clear(world.Main, UnitCommand.CommandType.Standard);
        Check(world.Restore() && world.OriginalFlags, "original AI flags restored after an undeclared command");
        world = new World();
        Check(world.Call("BeginDeclaredMemberCommand", world.A, 2) , "the existing single-member declaration opens");
        Put(world.A, UnitCommand.CommandType.Swift); var kept = world.Refresh(); Clear(world.A, UnitCommand.CommandType.Swift);
        Check(kept && world.Call("EndDeclaredMemberCommand", world.A) && world.Call("BeginDeclaredMemberCommand", world.A, 2) && world.Call("EndDeclaredMemberCommand", world.A) &&
            !world.Call("BeginDeclaredMemberCommand", world.A, 2) && !world.Call("BeginDeclaredMemberCommand", world.A, 4) && !world.Call("BeginDeclaredMemberCommand", world.B, 2),
            "the existing bound stays two sequential declarations of one member: a third, a wider bound and a second member are refused");
        if (!planned) { Check(false, "the lease has no planned member commands: A's third and fourth and B's command can never be declared"); return; }

        world = new World();
        var mine = Command(); world.Plan();
        Check(!world.Call("DeclareMemberCommandPlan", new[] { world.A }, new[] { "again" }) && !world.Call("BeginDeclaredMemberCommand", world.A, 1), "a plan is declared once and excludes the single-member declaration");
        Check(!world.Call("BeginPlannedMemberCommand", world.B, Ids[0], mine) && !world.Call("BeginPlannedMemberCommand", world.A, Ids[1], mine) &&
            !world.Call("BeginPlannedMemberCommand", world.Main, Ids[0], mine) && !world.Call("BeginPlannedMemberCommand", world.A, Ids[0], null), "another member, another command, an unrelated member or no command is refused");
        Check(world.Call("BeginPlannedMemberCommand", world.A, Ids[0], mine) && !world.Call("BeginPlannedMemberCommand", world.A, Ids[1], Command()), "an overlapping command is refused");
        world.A.Commands.Raw[(int)UnitCommand.CommandType.Swift] = mine;
        Check(world.Refresh() && !world.Call("EndPlannedMemberCommand", world.A, Ids[0]), "a pending command cannot be settled");
        Put(world.Main, UnitCommand.CommandType.Standard);
        Check(!world.Refresh(), "an unrelated member's command is refused while a planned one is pending");
        Clear(world.Main, UnitCommand.CommandType.Standard); Put(world.B, UnitCommand.CommandType.Standard);
        Check(!world.Refresh(), "the other hire's command is refused while it is not its step");
        Clear(world.B, UnitCommand.CommandType.Standard); Put(world.A, UnitCommand.CommandType.Standard);
        Check(!world.Refresh(), "an unrelated command of the declared hire is refused beside its planned one");
        Clear(world.A, UnitCommand.CommandType.Standard); world.A.Commands.Queue.AddLast(Command());
        Check(!world.Refresh(), "a queued unrelated command of the declared hire is refused");
        world.A.Commands.Queue.Clear(); RawAi.SetValue(world.A, true);
        Check(!world.Refresh(), "the declared hire's AI stays off");
        RawAi.SetValue(world.A, false);
        Check(world.Refresh(), "the planned command alone is accepted again (" + world.Error + ")");
        // An exception mid-command: the driver interrupts its own command and abandons the plan.
        world.Abandon();
        Check(!world.Refresh() && !world.Call("BeginPlannedMemberCommand", world.A, Ids[1], Command()), "after an abandoned plan a leftover command is refused and nothing more is admitted");
        Check(!world.Restore() && world.OriginalFlags, "restoring over a leftover command restores every AI flag and reports the residue");
        Clear(world.A, UnitCommand.CommandType.Swift);
        Check(world.Restore() && world.OriginalFlags, "once the command is gone the retried restoration verifies (" + world.Error + ")");

        // A natively refused command is finished without running and leaves its slot: it settles as any other. Then an over-count.
        world = new World(); world.Plan();
        for (var i = 0; i < Ids.Length; i++)
        {
            var actor = i < 4 ? world.A : world.B;
            if (!world.Call("BeginPlannedMemberCommand", actor, Ids[i], Command()) || !world.Call("EndPlannedMemberCommand", actor, Ids[i])) { Check(false, "a command that never entered a slot settles: " + Ids[i]); return; }
        }
        Check(!world.Call("BeginPlannedMemberCommand", world.A, Ids[0], Command()) && !world.Call("BeginPlannedMemberCommand", world.B, Ids[4], Command()) && world.Refresh(), "a sixth command of either hire is refused and the lease stays valid");
        Put(world.A, UnitCommand.CommandType.Swift);
        Check(!world.Refresh(), "an over-count command that runs anyway is refused");
        Clear(world.A, UnitCommand.CommandType.Swift);
        Check(world.Restore() && world.OriginalFlags, "original AI flags restored after an over-count (" + world.Error + ")");

        world = new World();
        Check(!world.Call("DeclareMemberCommandPlan", new[] { world.Rider }, new[] { "x" }) && !world.Call("DeclareMemberCommandPlan", new[] { world.A, world.Main, world.B }, new[] { "x", "y", "z" }) &&
            !world.Call("DeclareMemberCommandPlan", new[] { world.A, world.A, world.A, world.A, world.A }, Ids) && !world.Call("DeclareMemberCommandPlan", new[] { world.A, world.A }, new[] { "x", "x" }) &&
            !world.Call("DeclareMemberCommandPlan", new[] { world.A }, new string[0]) && world.Refresh(), "a plan with a pair actor, three members, five commands of one member, a repeated name or no command is refused");
    }
}
