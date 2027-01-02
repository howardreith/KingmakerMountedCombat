using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Serialization;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;

// A patch only the Cavalier needs never stops Mounted Combat (exit review of Sprint 04, finding F1). The whole start is the product's own:
// the constructor of MountedPatchController registers every patch on the installed game's methods, with and without another mod on them.
public static partial class CavalierChassisProbe
{
    // Another mod's equivalent of the one native call that computes the damage.
    public static void SomebodyElsesInsert(List<DamageValue> values, int index, IEnumerable<DamageValue> computed) { values.InsertRange(index, computed); }
    public static IEnumerable<Harmony12.CodeInstruction> SomebodyElsesDamage(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        var native = typeof(List<DamageValue>).GetMethod("InsertRange");
        foreach (var instruction in instructions)
        {
            if (Equals(instruction.operand, native)) { instruction.opcode = OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod("SomebodyElsesInsert", F); }
            yield return instruction;
        }
    }
    // Keeps the attack roll's behavior, but not the one place the Cavalier's charge bonus is added at.
    public static IEnumerable<Harmony12.CodeInstruction> SomebodyElsesAttackRoll(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if (instruction.operand is MethodInfo && ((MethodInfo)instruction.operand).Name == "set_AttackBonusRule") yield return new Harmony12.CodeInstruction(OpCodes.Nop);
            yield return instruction;
        }
    }
    // As strict about the attack bonus as the product itself: the rule must be triggered right after it is made. It observes there.
    public static void SomebodyWatches() { }
    public static IEnumerable<Harmony12.CodeInstruction> SomebodyElsesStrictRoll(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        var code = instructions.ToList(); int at = Enumerable.Range(1, code.Count - 1).Single(i => code[i - 1].opcode == OpCodes.Newobj && ((ConstructorInfo)code[i - 1].operand).DeclaringType == typeof(RuleCalculateAttackBonus) && code[i].opcode == OpCodes.Call && ((MethodInfo)code[i].operand).Name == "Trigger");
        code.Insert(at + 1, new Harmony12.CodeInstruction(OpCodes.Call, typeof(CavalierChassisProbe).GetMethod("SomebodyWatches", F))); return code;
    }
    // Takes away the place the Mounted Combat defense needs.
    public static IEnumerable<Harmony12.CodeInstruction> SomebodyElsesSneakAttack(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if (instruction.operand is MethodInfo && ((MethodInfo)instruction.operand).Name == "set_IsSneakAttack") yield return new Harmony12.CodeInstruction(OpCodes.Nop);
            yield return instruction;
        }
    }
    // As strict about the game's loop over its forced requests: its call must follow the last argument native loads.
    public static IEnumerable<Harmony12.CodeInstruction> SomebodyElsesStrictLoop(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        var code = instructions.ToList(); int at = Enumerable.Range(1, code.Count - 1).Single(i => code[i].operand is MethodInfo && ((MethodInfo)code[i].operand).Name == "AttackOfOpportunity" && code[i - 1].opcode == OpCodes.Ldc_I4_0);
        code.Insert(at + 1, new Harmony12.CodeInstruction(OpCodes.Call, typeof(CavalierChassisProbe).GetMethod("SomebodyWatches", F))); return code;
    }
    // Asks for each of them in a way of its own.
    public static bool SomebodyElsesAsks(Kingmaker.Controllers.Combat.UnitCombatState state, UnitEntityData target, bool simulate) { return state.AttackOfOpportunity(target, simulate); }
    public static IEnumerable<Harmony12.CodeInstruction> SomebodyElsesLoop(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (var each in instructions) { if (each.operand is MethodInfo && ((MethodInfo)each.operand).Name == "AttackOfOpportunity") { each.opcode = OpCodes.Call; each.operand = typeof(CavalierChassisProbe).GetMethod("SomebodyElsesAsks", F); } yield return each; }
    }
    static string[] hooksInRoll = new string[0];
    public static IEnumerable<Harmony12.CodeInstruction> ReadRoll(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        var list = instructions.ToList(); hooksInRoll = list.Select(i => i.operand as MethodInfo).Where(m => m != null && (m.Name == "CavalierRoll" || m.Name == "MountedCombatDefense" || m.Name == "SomebodyWatches")).Select(m => m.Name).ToArray(); return list;
    }
    // The same save, made through a method of its own.
    public static RuleSavingThrow SomebodyElsesSavingThrow(Kingmaker.EntitySystem.Entities.UnitEntityData unit, Kingmaker.EntitySystem.Stats.SavingThrowType type, int difficulty) { return new RuleSavingThrow(unit, type, difficulty); }
    public static IEnumerable<Harmony12.CodeInstruction> SomebodyElsesSaves(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Newobj && Equals(instruction.operand, typeof(RuleSavingThrow).GetConstructors().Single())) { instruction.opcode = OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod("SomebodyElsesSavingThrow", F); }
            yield return instruction;
        }
    }
    // The same attack, made through a method of its own.
    public static RuleAttackWithWeapon SomebodyElsesAttack(Kingmaker.EntitySystem.Entities.UnitEntityData attacker, Kingmaker.EntitySystem.Entities.UnitEntityData target, Kingmaker.Items.ItemEntityWeapon weapon, int penalty) { return new RuleAttackWithWeapon(attacker, target, weapon, penalty); }
    public static IEnumerable<Harmony12.CodeInstruction> SomebodyElsesAttacks(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Newobj && Equals(instruction.operand, typeof(RuleAttackWithWeapon).GetConstructors().Single())) { instruction.opcode = OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod("SomebodyElsesAttack", F); }
            yield return instruction;
        }
    }
    // The same die, rolled through a method of its own.
    public static Kingmaker.RuleSystem.RulebookEvent.RollEntry SomebodyElsesDie() { return Kingmaker.RuleSystem.RulebookEvent.Dice.D20; }
    public static IEnumerable<Harmony12.CodeInstruction> SomebodyElsesSave(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if (Equals(instruction.operand, typeof(Kingmaker.RuleSystem.RulebookEvent.Dice).GetProperty("D20").GetGetMethod())) instruction.operand = typeof(CavalierChassisProbe).GetMethod("SomebodyElsesDie", F);
            yield return instruction;
        }
    }
    static string[] callsIn = new string[0];
    public static IEnumerable<Harmony12.CodeInstruction> ReadCalls(IEnumerable<Harmony12.CodeInstruction> instructions)
    { var list = instructions.ToList(); callsIn = list.Select(i => i.operand as MethodInfo).Where(m => m != null && (ReferenceEquals(m.DeclaringType.Assembly, kmc) || m.Name.StartsWith("SomebodyElses"))).Select(m => m.Name).ToArray(); return list; }
    // A transpiler that works once: whoever patches the method next gets its failure.
    static int onceRuns;
    public static IEnumerable<Harmony12.CodeInstruction> SomebodyElsesOnce(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        if (++onceRuns > 1) throw new InvalidOperationException("somebody else's patch works only once");
        return instructions;
    }

    // A few methods call the engine's own code, and the desktop runtime refuses to compile them, patched or not. Their registration, which
    // found its exact method, is noted and answered for; every other failure is the product's.
    static readonly Dictionary<MethodBase, MethodInfo[][]> engineOnly = new Dictionary<MethodBase, MethodInfo[][]>();
    public static Exception PolicyEngineOnly(Exception __exception, Type type, int expectedToken, string prefixName, string postfixName, string transpilerName)
    {
        for (var cause = __exception; cause != null; cause = cause.InnerException)
            if (cause.Message.Contains("ECall"))
            {
                Type hooks = K("KingmakerMountedCombat.Integration.MountedPatchController").GetNestedType("PatchMethods", F);
                engineOnly[type.Module.ResolveMethod(expectedToken)] = new[] { prefixName, postfixName, transpilerName }.Select(hook => hook == null ? new MethodInfo[0] : new[] { hooks.GetMethod(hook, F) }).ToArray();
                return null;
            }
        return __exception;
    }
    static string policyOwner;
    public static bool PolicyNoted(MethodBase method, ref Harmony12.Patches __result)
    {
        MethodInfo[][] noted; if (!engineOnly.TryGetValue(method, out noted)) return true;
        var made = noted.Select(hooks => hooks.Select(hook => new Harmony12.Patch(hook, 0, policyOwner, 400, new string[0], new string[0])).ToArray()).ToArray();
        __result = new Harmony12.Patches(made[0], made[1], made[2]); return false;
    }
    static string[] HooksOf(Harmony12.HarmonyInstance harmony, string owner)
    {
        return harmony.GetPatchedMethods().Concat(engineOnly.Keys).Distinct().ToArray().SelectMany(method => { var info = harmony.GetPatchInfo(method); return info == null ? new string[0] :
            info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Where(patch => patch.owner == owner).Select(patch => method.DeclaringType.Name + "." + method.Name + "|" + patch.patch.Name).ToArray(); })
            .OrderBy(hook => hook, StringComparer.Ordinal).ToArray();
    }
    static readonly List<string> policyLines = new List<string>();
    sealed class PolicyLog : System.Runtime.Remoting.Proxies.RealProxy
    {
        public PolicyLog(Type type) : base(type) { }
        public override System.Runtime.Remoting.Messaging.IMessage Invoke(System.Runtime.Remoting.Messaging.IMessage message)
        {
            var call = (System.Runtime.Remoting.Messaging.IMethodCallMessage)message; policyLines.Add(string.Join(" ", call.InArgs.Select(x => x == null ? "" : x.ToString()).ToArray()));
            return new System.Runtime.Remoting.Messaging.ReturnMessage(null, null, 0, call.LogicalCallContext, call);
        }
    }
    static string[] hooksInDamage = new string[0];
    public static IEnumerable<Harmony12.CodeInstruction> ReadDamage(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        var list = instructions.ToList(); hooksInDamage = list.Select(i => i.operand as MethodInfo).Where(m => m != null && (m.Name.EndsWith("Calculate") || m.Name == "InsertRange" || m.Name == "SomebodyElsesInsert")).Select(m => m.Name).ToArray(); return list;
    }

    public static int RunPolicy(Assembly product)
    {
        kmc = product; passed = 0; failures.Clear();
        Type unity = typeof(BlueprintFeature);
        while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
        Type type = K("KingmakerMountedCombat.Integration.MountedPatchController"), policy = kmc.GetType("KingmakerMountedCombat.Integration.CavalierPatchPolicy", false);
        string owner = (string)type.GetField("HarmonyId", F).GetRawConstantValue();
        var theirs = Harmony12.HarmonyInstance.Create("somebody.else"); var lab = new HarmonyLib.Harmony("probe.policy");
        lab.Patch(type.GetMethod("PatchExact", F), null, null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PolicyEngineOnly", F)));
        policyOwner = owner; lab.Patch(typeof(Harmony12.HarmonyInstance).GetMethod("GetPatchInfo", F), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PolicyNoted", F)));
        // The integrations with other mods have gates of their own.
        lab.Patch(type.GetMethod("StartOptionalIntegrations", F), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PolicySkip", F)));
        var lines = new List<string>(); object logger = new PolicyLog(K("KingmakerMountedCombat.Logging.IModLogger")).GetTransparentProxy(); string failure = null; object controller = null;
        Func<string[]> start = () =>
        {
            engineOnly.Clear(); policyLines.Clear(); failure = null; controller = null;
            var constructor = type.GetConstructors(F).Single(c => !c.IsStatic);
            var arguments = constructor.GetParameters().Select(p => p.ParameterType.IsInstanceOfType(logger) ? logger : FormatterServices.GetUninitializedObject(p.ParameterType)).ToArray();
            try { controller = constructor.Invoke(arguments); } catch (TargetInvocationException error) { failure = error.InnerException.Message; }
            lines = policyLines.Where(line => line.Contains("Cavalier's patch")).ToList();
            return HooksOf(theirs, owner);
        };
        Action stop = () => { Harmony12.HarmonyInstance.Create(owner).UnpatchAll(owner); theirs.UnpatchAll("somebody.else"); };
        Func<string> problem = () => policy == null ? null : (string)Get(policy, "Problem");
        Func<string, Harmony12.HarmonyMethod> foreign = name => new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(name, F));
        MethodInfo damage = typeof(RuleCalculateDamage).GetMethod("OnTrigger", F), roll = typeof(RuleAttackRoll).GetMethod("OnTrigger", F), add = typeof(FeatureCollection).GetMethods(F).Single(m => m.MetadataToken == 0x06001E3B);
        Natives n = NativeLibrary(); object service = NewService(false); var list = new[] { n.Fighter }; Func<BlueprintCharacterClass[]> read = () => list; Action<BlueprintCharacterClass[]> write = value => list = value;
        InvokeOn(service, "TryRegister", n.ById, n.All, Host(), n.Animal, BondInputs(n));
        try
        {
            string[] whole = start();
            Check(failure == null && problem() == null && lines.Count == 0 && whole.Length > 200, "control: the product starts with all " + whole.Length + " hooks of its own and no Cavalier warning (" + engineOnly.Count + " on methods only the engine can compile)" + (failure == null ? "" : ": " + failure));
            Check(Publish(service, read, write) == null && list.Length == 2 && Withdraw(service) == null, "control: with every patch in place the private publication is accepted");
            var tactician = whole.Where(hook => hook.Contains("|Tactician")).ToArray();

            // Another mod was there first and forwards the one native call through its own method.
            stop(); theirs.Patch(damage, null, null, foreign("SomebodyElsesDamage")); string[] first = start();
            theirs.Patch(damage, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ReadDamage", F)) { prioritiy = 0 });
            Check(failure == null && whole.Except(first).All(hook => hook == "RuleCalculateDamage.OnTrigger|CavalierCalculationTranspiler") && first.Except(whole).Count() == 0, "F1 another mod forwards the damage calculation first: the product starts and keeps every hook of its own" + (failure == null ? "" : ": " + failure));
            Check(hooksInDamage.SequenceEqual(new[] { "SomebodyElsesInsert" }), "F1 the method computes the damage once, through the other mod's call: " + string.Join("+", hooksInDamage));
            Check(lines.Count == 1 && lines[0].Contains("RuleCalculateDamage.OnTrigger") && lines[0].Contains("owners somebody.else") && lines[0].Contains("SomebodyElsesDamage"), "F1 one log line names the method, the other mod and its patch: " + string.Join(" / ", lines));
            string refused = Publish(service, read, write);
            Check(refused != null && refused.Contains("RuleCalculateDamage.OnTrigger") && list.Length == 1, "F1 the private publication is refused with that reason: " + refused);
            Check(Get(service, "State").ToString() == "Registered" && ((IEnumerable)Get(Get(service, "Graph"), "Registered")).Cast<BlueprintScriptableObject>().All(b => ReferenceEquals(n.ById[b.AssetGuid], b)), "F1 every identity a saved Cavalier names stays registered");

            // The other mod comes later, with a higher priority, so Harmony asks ours again after it.
            stop(); start(); theirs.Patch(damage, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("SomebodyElsesDamage", F)) { prioritiy = 800 });
            theirs.Patch(damage, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ReadDamage", F)) { prioritiy = 0 });
            lines = policyLines.Where(line => line.Contains("Cavalier's patch")).ToList();
            Check(hooksInDamage.SequenceEqual(new[] { "SomebodyElsesInsert" }) && lines.Count == 1 && lines[0].Contains(owner) && problem() != null, "F1 the other mod after us gets its patch too, the damage is computed once, and one log line says so");
            theirs.UnpatchAll("somebody.else"); Check(problem() == null && Publish(service, read, write) == null && Withdraw(service) == null, "F1 without it the patch fits again and the publication is accepted");

            // The attack roll carries two hooks: the charge bonus is the Cavalier's, the defense Mounted Combat's own.
            stop(); theirs.Patch(roll, null, null, foreign("SomebodyElsesAttackRoll")); string[] half = start();
            Check(failure == null && half.SequenceEqual(whole) && problem() != null && problem().Contains("RuleAttackRoll.OnTrigger") && lines.Count == 1, "F1 an attack roll changed where only the charge bonus goes: the mounted defense stays, the Cavalier is unavailable" + (failure == null ? "" : ": " + failure));

            // Another mod's observer there runs last and is as strict as ours: it fits the game's method, not one the Cavalier has changed.
            stop(); theirs.Patch(roll, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("SomebodyElsesStrictRoll", F)) { prioritiy = 0 }); string[] watched = start();
            theirs.Patch(roll, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ReadRoll", F)) { prioritiy = -5 });
            Check(failure == null && whole.Except(watched).SequenceEqual(new[] { "RuleAttackRoll.OnTrigger|CavalierRollTranspiler" }) && watched.Except(whole).Count() == 0, "F1 a strict observer of the attack bonus was there first: the product starts and leaves out only the charge bonus" + (failure == null ? "" : ": " + failure));
            Check(hooksInRoll.SequenceEqual(new[] { "SomebodyWatches", "MountedCombatDefense" }) && lines.Count == 1 && lines[0].Contains("RuleAttackRoll.OnTrigger") && lines[0].Contains("somebody.else") && problem() != null && Publish(service, read, write) != null,
                "F1 the observer and the one mounted defense stand in the method, one log line says what is missing, the Cavalier is unavailable: " + string.Join("+", hooksInRoll));
            stop(); start(); theirs.Patch(roll, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ReadRoll", F)) { prioritiy = -5 });
            Check(hooksInRoll.SequenceEqual(new[] { "CavalierRoll", "MountedCombatDefense" }), "control: alone, the attack roll holds the charge bonus and the mounted defense once each");
            stop(); theirs.Patch(roll, null, null, foreign("SomebodyElsesSneakAttack")); start();
            var left = theirs.GetPatchedMethods().Where(method => !engineOnly.ContainsKey(method) && theirs.GetPatchInfo(method).Owners.Contains(owner)).Select(method => method.DeclaringType.Name + "." + method.Name).ToArray();
            Check(failure != null && failure.Contains("RuleAttackRoll.OnTrigger") && left.Length == 0, "control: without a place for the mounted defense, which Mounted Combat itself needs, the start is still refused as a whole: " + failure + " left " + string.Join(", ", left));

            // Another mod makes one patch impossible: its whole group is taken back, every other hook and the other mod's patch stay.
            Action<string, MethodBase, string[]> impossible = (what, method, group) =>
            {
                stop(); onceRuns = 0; theirs.Patch(method, null, null, foreign("SomebodyElsesOnce")); string[] without = start(); string name = method.DeclaringType.Name + "." + method.Name;
                Check(failure == null && group.Length > 0 && whole.Except(without).OrderBy(x => x).SequenceEqual(group.OrderBy(x => x)) && without.Except(whole).Count() == 0 && theirs.GetPatchInfo(method).Owners.SequenceEqual(new[] { "somebody.else" }) &&
                    lines.Count == 1 && lines[0].Contains(name) && lines[0].Contains("owners somebody.else") && problem().Contains(name), "F1 " + what + " made impossible by another mod: exactly " + string.Join(", ", group) + " left out, the other mod's patch stays, one log line" + (failure == null ? "" : ": " + failure));
            };
            // Another mod keeps the method's behavior but not the place ours stands at: ours stays registered and changes nothing there.
            Action<string, MethodBase, string, string> stepsBack = (what, method, change, ours) =>
            {
                Action readCalls = () => theirs.Patch(method, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ReadCalls", F)) { prioritiy = 0 });
                stop(); start(); readCalls(); string alone = string.Join("+", callsIn); string name = method.DeclaringType.Name + "." + method.Name;
                stop(); theirs.Patch(method, null, null, foreign(change)); string[] beside = start(); readCalls(); string both = string.Join("+", callsIn.Distinct().ToArray());
                Check(failure == null && alone == ours && both.StartsWith("SomebodyElses") && !both.Contains("+") && beside.SequenceEqual(whole) && lines.Count == 1 && lines[0].Contains(name) && lines[0].Contains("owners somebody.else") && problem().Contains(name),
                    "F1 " + what + " rewritten by another mod: its own call stays (" + both + "), ours (" + alone + ") is left out, every hook of the product is in place, one log line" + (failure == null ? "" : ": " + failure));
            };
            Func<string, string[]> hooks = part => whole.Where(hook => hook.Contains(part)).ToArray(); string[] glory = hooks("|CavalierForcedOpportunityPrefix").Concat(hooks("|ForcedOpportunityTranspiler")).OrderBy(x => x).ToArray();
            impossible("the bonus feat's second choice", typeof(Kingmaker.UnitLogic.Class.LevelUp.Actions.SelectFeature).GetMethod("Check", F), hooks("|CavalierBonusFeat"));
            impossible("the bonus feat's open step", typeof(Kingmaker.UnitLogic.Class.LevelUp.FeatureSelectionState).GetMethod("CanSelectAnything", F), hooks("|CavalierBonusFeat"));
            Check(hooks("|CavalierBonusFeat").Length == 2 && tactician.Length >= 8, "F1 the bonus feat's two hooks are one group, the Tactician's " + tactician.Length + " another");
            // Order of the Lion: two places that make a save for a list of actions, each on its own.
            MethodInfo action = typeof(Kingmaker.UnitLogic.Mechanics.Actions.ContextActionSavingThrow).GetMethod("RunAction", F), effect = typeof(Kingmaker.UnitLogic.Abilities.Components.AbilityEffectRunAction).GetMethod("Apply", F);
            stepsBack("the save an action makes", action, "SomebodyElsesSaves", "From"); stepsBack("the save an ability makes", effect, "SomebodyElsesSaves", "From");
            impossible("the Lion's patch of the action", action, new[] { "ContextActionSavingThrow.RunAction|SaveActionsTranspiler" }); impossible("the Lion's patch of the ability", effect, new[] { "AbilityEffectRunAction.Apply|SaveActionsTranspiler" });
            // Shield of the Liege: the ordinary attack, the attack of opportunity and the rend after it, all or none.
            MethodInfo strike = typeof(Kingmaker.UnitLogic.Commands.UnitAttack).GetMethod("TriggerAttackRule", F), answer = typeof(Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity).GetMethod("OnAction", F);
            stop(); theirs.Patch(answer, null, null, foreign("SomebodyElsesAttacks")); string[] apart = start();
            Check(failure == null && whole.Except(apart).OrderBy(x => x).SequenceEqual(hooks("|Liege").OrderBy(x => x)) && apart.Except(whole).Count() == 0 && theirs.GetPatchInfo(answer).Owners.SequenceEqual(new[] { "somebody.else" }) && lines.Count == 1 && problem().Contains("UnitAttackOfOpportunity.OnAction"),
                "F1 the attack of opportunity made by another mod's own method: that mod's call stays and no attack is redirected, one log line");
            impossible("the ordinary attack", strike, hooks("|Liege")); impossible("the attack of opportunity", answer, hooks("|Liege")); impossible("the rend after a redirected claw", typeof(Kingmaker.UnitLogic.Commands.UnitAttack).GetMethod("IsRend", F), hooks("|Liege"));
            Check(hooks("|LiegeAttackTranspiler").Length == 2 && hooks("|Liege").Length == 3, "F1 Shield of the Liege's three hooks are one group");
            // Order of the Cockatrice: the record of a demoralization, and the one answer of Steal Glory.
            impossible("the demoralization record", typeof(Kingmaker.UnitLogic.Mechanics.Actions.Demoralize).GetMethod("RunAction", F), new[] { "Demoralize.RunAction|CavalierDemoralizePostfix" });
            impossible("Steal Glory's one answer", typeof(Kingmaker.Controllers.Combat.UnitCombatEngagementController).GetMethod("ForceAttackOfOpportunity", F), glory);
            Check((bool)Invoke(policy, "Lost", "Steal Glory"), "F1 Steal Glory then knows that its patch is lost");
            // KI09B3: its reads in the engagement tick, where Mounted Combat has hooks of its own. Another mod was there first.
            MethodInfo engagement = typeof(Kingmaker.Controllers.Combat.UnitCombatEngagementController).GetMethod("Tick", F);
            foreach (string there in new[] { "SomebodyElsesStrictLoop", "SomebodyElsesLoop" })
            {
                stop(); theirs.Patch(engagement, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(there, F)) { prioritiy = there.Contains("Strict") ? 0 : 800 }); string[] without = start();
                Check(failure == null && glory.Length == 2 && whole.Except(without).OrderBy(x => x).SequenceEqual(glory) && without.Except(whole).Count() == 0 && lines.Count == 1 && lines[0].Contains("UnitCombatEngagementController.Tick") && lines[0].Contains("somebody.else") && (bool)Invoke(policy, "Lost", "Steal Glory"),
                    "KI09B3 " + (there.Contains("Strict") ? "a strict observer of" : "another mod's own way through") + " the game's loop over its forced requests was there first: Mounted Combat starts with every hook of its own, only Steal Glory's two are left out, one log line" + (failure == null ? "" : ": " + failure));
            }
            // Order of the Paw: Danger Ward's two places in the saving throw, both or neither.
            MethodInfo saving = typeof(RuleSavingThrow).GetMethod("OnTrigger", F);
            stepsBack("the saving throw's die", saving, "SomebodyElsesSave", "Roll+Settled"); impossible("Danger Ward's patch", saving, new[] { "RuleSavingThrow.OnTrigger|CavalierSaveTranspiler" });
            // Publication: the class list while a level is applied and for the dungeon's boon, a new choice of the class, its rows with mouse and gamepad.
            foreach (var method in new[] { typeof(Kingmaker.UnitLogic.Class.LevelUp.Actions.ApplyClassMechanics).GetMethod("ApplyHitPoints", F), typeof(Kingmaker.Dungeon.Blueprints.Boons.BoonLogicPartyBuff).GetMethod("GetCharacterClass", F),
                typeof(Kingmaker.UnitLogic.Class.LevelUp.Actions.SelectClass).GetMethod("Check", F), typeof(Kingmaker.UI.LevelUp.CharacterBuildController).GetMethod("SetClass", F),
                typeof(Kingmaker.UI._ConsoleUI.CharGen.Phases.Class.CharGenClassPhaseVM).GetMethod("OnSelectorClassChanged", F) })
                impossible("the class's patch", method, hooks(method.DeclaringType.Name + "." + method.Name + "|CavalierClass"));
            Check(hooks("|CavalierClass").Length == 5 && hooks("ApplyClassMechanics.ApplyHitPoints|CavalierClassLevelTranspiler").Length == 1 &&
                hooks("BoonLogicPartyBuff.GetCharacterClass|CavalierClassBoonTranspiler").Length == 1, "F1 the publication has one hook on each of five methods including both class-list transpilers");
            // The private members of the native list, which no patch would miss: the same group, whichever of them is gone.
            lab.Patch(K("KingmakerMountedCombat.Integration.CavalierOpportunity").GetMethod("Require", F), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PolicyOtherController", F)));
            foreach (Type shape in new[] { typeof(NoForcedList), typeof(OtherForcedList), typeof(NoForcedPair), typeof(OtherForcedPair) })
            {
                stop(); policyController = shape; string[] without = start();
                Check(failure == null && whole.Except(without).OrderBy(x => x).SequenceEqual(glory) && without.Except(whole).Count() == 0 && lines.Count == 1 && lines[0].Contains("m_ForceAttackOfOpportunity") &&
                    (bool)Invoke(policy, "Lost", "Steal Glory") && Publish(service, read, write) != null, "F1 the native list of forced opportunities, " + shape.Name + ": Mounted Combat starts, Steal Glory's patch is taken back, the class is not offered" + (failure == null ? "" : ": " + failure));
            }
            stop(); policyController = typeof(WholeForcedList); string[] fits = start(); Check(failure == null && fits.SequenceEqual(whole) && problem() == null, "control: a controller with the list, the pair and its constructor fits"); policyController = null;
            // Last: the Tactician group stays lost for the check after it.
            impossible("a Tactician patch", add, tactician);
            Check(policy != null && (bool)Get(K("KingmakerMountedCombat.Integration.CavalierTacticianService"), "Inert"), "F1 without that group nobody is lent a feat");
        }
        finally { stop(); lab.UnpatchAll("probe.policy"); if (policy != null) Invoke(policy, "Start", null, null); }
        Console.WriteLine("  Cavalier patch policy probe: PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }
    public static bool PolicySkip() { return false; }
    // Controllers of another game version, in the members the product reads by name.
    static Type policyController;
    public static void PolicyOtherController(ref Type controller) { if (policyController != null) controller = policyController; }
    struct OtherPair { public OtherPair(int one) { } }
    class WholeForcedList { struct AoOPair { public AoOPair(UnitEntityData a, UnitEntityData t) { } } readonly List<AoOPair> m_ForceAttackOfOpportunity = new List<AoOPair>(); public override string ToString() { return m_ForceAttackOfOpportunity.ToString(); } }
    class NoForcedList { struct AoOPair { public AoOPair(UnitEntityData a, UnitEntityData t) { } } }
    class OtherForcedList { struct AoOPair { public AoOPair(UnitEntityData a, UnitEntityData t) { } } readonly HashSet<AoOPair> m_ForceAttackOfOpportunity = new HashSet<AoOPair>(); public override string ToString() { return m_ForceAttackOfOpportunity.ToString(); } }
    class NoForcedPair { readonly List<OtherPair> m_ForceAttackOfOpportunity = new List<OtherPair>(); public override string ToString() { return m_ForceAttackOfOpportunity.ToString(); } }
    class OtherForcedPair { struct AoOPair { public AoOPair(UnitEntityData a) { } } readonly List<AoOPair> m_ForceAttackOfOpportunity = new List<AoOPair>(); public override string ToString() { return m_ForceAttackOfOpportunity.ToString(); } }
}
