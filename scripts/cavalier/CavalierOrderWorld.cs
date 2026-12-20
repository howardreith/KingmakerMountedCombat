using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Alignments;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;

// A whole reviewed plan of an order's milestone (Sprints 05 to 08) played offline on the compiled product, for the plan readers. Real here: the
// registered class and order blueprints with every component alive on live facts, the abilities with their costs, conditions and
// deliveries, the buffs and their clocks in both modes, the rulebook with every attack, armor class, damage, save and skill rule, the native
// opportunity attack with its command, allowance and controllers, the product's patches at the native call sites, and the engine's own trace, dice,
// states and target fitting. Stubbed by name: the engine's random number, places and reach on a line, views, animations, the scheduling of
// ordinary commands, hand changes and the level-ups; native spells are built here in the shape of their 2.1.7b blueprints. Not native evidence.
public static partial class CavalierChassisProbe
{
    static class OrderStubs
    {
        public static bool TurnBased, Fighting; public static UnitEntityData Current; public static TimeSpan TurnStart;
        public static readonly Dictionary<UnitEntityData, ItemEntityWeapon> Hands = new Dictionary<UnitEntityData, ItemEntityWeapon>();
        public static readonly HashSet<UnitEntityData> Party = new HashSet<UnitEntityData>(), Kits = new HashSet<UnitEntityData>();
        public static readonly Dictionary<object, float> Bodies = new Dictionary<object, float>();

        // The engine's random number: always the middle face. Same shape as the native method, its counted-down argument included.
        public static int Die(int rolls, DiceType dice) { int sum = 0; while (rolls-- > 0) sum += dice.Sides() / 2; return sum; }
        public static int Formula(DiceFormula formula) { return Die(formula.Rolls, formula.Dice); }
        // The game shows a marker buff of its own on whoever falls under one of these conditions, before the condition is announced, unless the buff that
        // gave it is that marker itself, and takes it back with the condition (UnitState.UpdateStatusEffect, StatusEffectFactory).
        public static readonly Dictionary<UnitCondition, BlueprintBuff> Markers = new Dictionary<UnitCondition, BlueprintBuff>();
        public static bool Marked(UnitState __instance, UnitCondition condition, Buff sourceBuff)
        {
            BlueprintBuff marker; if (!Markers.TryGetValue(condition, out marker)) return false;
            bool on = __instance.HasCondition(condition); var owner = __instance.Owner; var shown = owner.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(buff => ReferenceEquals(buff.Blueprint, marker) && ReferenceEquals(buff.Context.MaybeCaster, owner.Unit));
            if (on && shown == null && (sourceBuff == null || !ReferenceEquals(sourceBuff.Blueprint, marker))) owner.Buffs.AddBuff(marker, owner.Unit, null); else if (!on && shown != null) shown.Remove();
            return false;
        }
        public static bool Mode(ref bool __result) { __result = TurnBased; return false; }
        public static bool Turn(ref UnitEntityData __result) { __result = Current; return false; }
        public static bool Start(ref TimeSpan __result) { __result = TurnStart; return false; }
        public static bool Hostile(UnitEntityData __instance, UnitEntityData unit, ref bool __result) { __result = Party.Contains(__instance) != Party.Contains(unit); return false; }
        public static bool Friendly(UnitEntityData __instance, UnitEntityData unit, ref bool __result) { __result = Party.Contains(__instance) == Party.Contains(unit); return false; }
        public static bool Ours(UnitDescriptor __instance, ref bool __result) { __result = false; return false; }
        public static bool Body(UnitEntityView __instance, ref float __result) { __result = Bodies[__instance]; return false; }
        public static bool Weapon(UnitEntityData __instance, ref ItemEntityWeapon __result) { __result = Hands[__instance]; return false; }
        public static bool Engages(UnitEntityData unit, UnitEntityData enemy, ref bool __result)
        {
            __result = Hands.ContainsKey(unit) && unit.Descriptor.State.IsConscious && Ground.Apart(unit, enemy) < Ground.Reach(unit, enemy); return false;
        }
        public static bool Near(UnitEntityData unit, UnityEngine.Vector3 point, float radius, ref bool __result) { __result = Ground.Apart(unit.Position, point) <= radius + Bodies[unit.View]; return false; }
        // The native modifier carries its component's engine name, which the product's shield recognizes as its own.
        public static ModifiableValue.Modifier Named(ModifiableValue stat, int value, GameLogicComponent source, ModifierDescriptor desc) { string name = null; if (!ReferenceEquals(source, null)) { FieldInfo own = source.GetType().GetField("ComponentName", F); if (own != null) name = (string)own.GetValue(null); else names.TryGetValue(source, out name); } return stat.AddModifier(value, ReferenceEquals(source, null) ? null : source.Fact, name, desc); }
        // The native grip: a one-handed melee weapon is held in both hands while the other hand holds nothing. Only who came with a class kit has a second hand here.
        public static bool Two(ItemEntityWeapon __instance, ref bool __result)
        {
            var unit = Hands.FirstOrDefault(h => ReferenceEquals(h.Value, __instance)).Key; var type = __instance.Blueprint.Type;
            __result = type.IsTwoHanded || unit != null && Kits.Contains(unit) && type.IsOneHandedWhichCanBeUsedWithTwoHands && !unit.Stats.AC.Modifiers.Any(a => a.SourceComponent == "shield"); return false;
        }
        // What Proper Flanking 2 of the installed mod set does with the bonus of a maneuver inside a weapon attack, seen in paw-l15-01: the native parts stay
        // empty, the same attack is rolled once more as a certain miss, and its bonus is the base. Outside such an attack, and in the variant "maneuver-native", the native rule runs.
        public static bool AsAttack(RuleCalculateBaseCMB __instance)
        {
            var attack = Rulebook.CurrentContext.AllEvents.OfType<RuleAttackWithWeapon>().LastOrDefault(); var maneuver = Rulebook.CurrentContext.AllEvents.OfType<RuleCombatManeuver>().LastOrDefault();
            if (orderFault == "maneuver-native" || attack == null || maneuver == null || __instance.ReplaceBAB.HasValue) return true;
            var again = new RuleAttackRoll(maneuver.Initiator, maneuver.Target, attack.Weapon, attack.AttackBonusPenalty) { IgnoreConcealment = true, AutoMiss = true, SuspendCombatLog = true }; Rulebook.Trigger(again);
            SetMember(__instance, "Result", again.AttackBonus + __instance.Initiator.Stats.AdditionalCMB.ModifiedValue + __instance.AdditionalBonus + (orderFault == "maneuver-odd" ? 1 : 0)); return false;
        }
        // The same mod also works out the attack bonus of a certain miss, which native leaves at zero.
        public static bool Bonus(RuleAttackRoll __instance)
        {
            if (!__instance.AutoMiss) return true;
            var rule = Rulebook.Trigger(new RuleCalculateAttackBonus(__instance.Initiator, __instance.Target, __instance.Weapon, __instance.AttackBonusPenalty)); SetMember(__instance, "AttackBonusRule", rule); SetMember(__instance, "AttackBonus", rule.Result); return true;
        }
        public static bool NameOfFact(ref string __result) { __result = "fact"; return false; }
        // The cast itself (its rule, animation and delivery process) is not run: its native availability, target check, cost and effects are.
        public static bool Cast(UnitUseAbility __instance, ref UnitCommand.ResultType __result)
        {
            if (!__instance.Spell.IsAvailable || !__instance.Spell.CanTarget(__instance.Target)) { __result = UnitCommand.ResultType.Fail; return false; }
            __instance.Spell.Spend(); Deliver(__instance.Spell, __instance.Target); __result = UnitCommand.ResultType.Success; return false;
        }
    }

    // ---- the effects of an ability, run as the native execution process runs them
    static void Deliver(AbilityData spell, TargetWrapper target)
    {
        var caster = spell.Caster.Unit; var context = new AbilityExecutionContext(spell, new AbilityParams { DC = 15 + (OrderStubs.Party.Contains(caster) ? 0 : caster.Stats.Charisma.Bonus), CasterLevel = 5 }, target, null);
        var custom = spell.Blueprint.GetComponent<AbilityCustomLogic>(); var run = spell.Blueprint.GetComponent<AbilityEffectRunAction>(); var around = spell.Blueprint.GetComponent<AbilityTargetsAround>();
        if (!ReferenceEquals(custom, null)) { var steps = custom.Deliver(context, target); while (steps.MoveNext()) { } }
        if (ReferenceEquals(run, null)) return;
        var hit = ReferenceEquals(around, null) ? new[] { target.Unit } : field.Where(u => OrderStubs.Party.Contains(u) != OrderStubs.Party.Contains(caster) && Ground.Apart(u, caster) <= 9.2f).ToArray();
        foreach (var unit in hit) run.Apply(context, new TargetWrapper(unit));
    }
    // Native ActionList.Run and ConditionsChecker.Check name a failing element with an engine call in their fault handlers: their callers call these.
    public static void RunActions(ActionList list)
    {
        var scope = ElementsContext.GetData<MechanicsContext.Data>();
        foreach (var action in list.Actions)
        {
            var apply = action as ContextActionApplyBuff;
            if (apply == null) { action.RunAction(); continue; }
            (apply.ToCaster ? scope.Context.MaybeCaster : scope.CurrentTarget.Unit).Descriptor.AddBuff(apply.Buff, scope.Context, apply.DurationValue.Calculate(scope.Context).Seconds);
        }
    }
    public static bool HoldsAll(ConditionsChecker checker, BlueprintScriptableObject ignored) { return !checker.HasConditions || checker.Conditions.All(c => c.Check(null)); }
    sealed class OrderCheck : RuleSkillCheck
    {
        public OrderCheck(UnitEntityData unit, StatType stat, int dc) : base(unit, stat, dc) { }
        public override void OnTrigger(RulebookEventContext context)
        {
            ModifiableValue stat = Initiator.Stats.GetStat(StatType); var attribute = stat as ModifiableValueAttributeStat;
            typeof(RuleSkillCheck).GetProperty("StatValue").GetSetMethod(true).Invoke(this, new object[] { attribute != null ? attribute.Bonus : stat.ModifiedValue });
            typeof(RuleSkillCheck).GetProperty("D20").GetSetMethod(true).Invoke(this, new object[] { (RulebookEvent.RollEntry)OrderStubs.Die(1, DiceType.D20) });
        }
    }
    static RuleSkillCheck Checked(UnitEntityData unit, StatType stat, int dc) { return new OrderCheck(unit, stat, dc); }
    static readonly Dictionary<string, MethodInfo> orderCalls = new Dictionary<string, MethodInfo>();
    static IEnumerable<CodeInstruction> OrderCalls(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            var called = instruction.operand as MethodBase; MethodInfo to;
            if (called != null && orderCalls.TryGetValue(called.DeclaringType.Name + "." + called.Name, out to) && to.GetParameters().Length == called.GetParameters().Length + (called.IsStatic || called.IsConstructor ? 0 : 1))
            { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = to; }
            yield return instruction;
        }
    }

    // ---- deliberate defects of the world, each for one reader refusal
    static string orderFault = "";
    sealed class OrderMeddler : IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleCalculateWeaponStats>, IGlobalRulebookHandler<RulePrepareDamage>, IGlobalRulebookHandler<RuleCalculateAC>, IGlobalRulebookHandler<RuleSavingThrow>, IGlobalRulebookHandler<RuleRollD20>, IGlobalRulebookHandler<RuleApplyBuff>
    {
        public UnitEntityData Rider;
        static void Extra(RulebookEvent evt, ModifiableValue stat, int value, ModifierDescriptor descriptor) { evt.AddTemporaryModifier(stat.AddModifier(value, (Fact)null, "defect", descriptor)); }
        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (orderFault == "knights-attack-none" && evt.Initiator == Rider && evt.Target.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(b => b.Context != null && b.Context.SourceAbility != null && names[b.Context.SourceAbility].StartsWith("CavalierKnights"))) Extra(evt, evt.Initiator.Stats.AdditionalAttackBonus, -4, ModifierDescriptor.Penalty);
            if (orderFault == "mark-leaks" && evt.Initiator == Rider && !Marked(evt.Target, "Cavalier") && field.Any(u => Marked(u, "CavalierChallenge"))) Extra(evt, evt.Initiator.Stats.AdditionalAttackBonus, 3, ModifierDescriptor.Morale);
            if (orderFault == "braggart-any" && evt.Initiator == Rider && evt.Target.Descriptor.State.HasCondition(UnitCondition.Shaken)) Extra(evt, evt.Initiator.Stats.AdditionalAttackBonus, 2, ModifierDescriptor.Morale);
            if (orderFault == "braggart-none" && evt.Initiator == Rider && evt.Target.Descriptor.State.HasCondition(UnitCondition.Shaken)) Extra(evt, evt.Initiator.Stats.AdditionalAttackBonus, -2, ModifierDescriptor.Penalty);
            if (orderFault == "confirm-all" && evt.Initiator != Rider) evt.AutoCriticalConfirmation = true;
        }
        public void OnEventDidTrigger(RuleAttackRoll evt) { }
        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt) { if (orderFault == "always-alone" && evt.Initiator == Rider && evt.AttackWithWeapon != null) Extra(evt, evt.Initiator.Stats.AdditionalDamage, 3, ModifierDescriptor.Morale); }
        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
        public void OnEventAboutToTrigger(RulePrepareDamage evt) { if (orderFault == "mastery-twice" && evt.Initiator == Rider) evt.DamageBundle.WeaponDamage.AddBonus(4); }
        public void OnEventDidTrigger(RulePrepareDamage evt) { }
        public void OnEventAboutToTrigger(RuleCalculateAC evt) { if (orderFault == "shield-everywhere" && evt.Target != Rider && OrderStubs.Party.Contains(evt.Target)) Extra(evt, evt.Target.Stats.AC, 3, ModifierDescriptor.Dodge); if (orderFault == "dodge-all" && evt.Target == Rider) Extra(evt, evt.Target.Stats.AC, 4, ModifierDescriptor.Dodge); }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }
        public void OnEventAboutToTrigger(RuleSavingThrow evt) { if (orderFault == "second-inert" && evt.Initiator.Descriptor.Buffs.RawFacts.OfType<Buff>().Count(b => names[b.Blueprint] == "CavalierLionCallBuff") == 1 && evt.Initiator.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(b => names[b.Blueprint] == "CavalierLionCallBuff" && b.Context.MaybeCaster != Rider)) Extra(evt, evt.Initiator.Stats.SaveWill, -2, ModifierDescriptor.Penalty);
            if (orderFault == "honor-all") Extra(evt, evt.Initiator.Stats.SaveWill, 2, ModifierDescriptor.Morale); }
        public void OnEventDidTrigger(RuleSavingThrow evt) { }
        public void OnEventAboutToTrigger(RuleRollD20 evt) { if (orderFault == "second-die-always" && Rulebook.CurrentContext.PreviousEvent is RuleSavingThrow && evt.RerollsAmount == 0) evt.SetReroll(1, true, "defect"); }
        public void OnEventDidTrigger(RuleRollD20 evt) { }
        static bool Marked(UnitEntityData unit, string ability) { return unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(b => b.Context != null && b.Context.SourceAbility != null && names[b.Context.SourceAbility].StartsWith(ability)); }
        static bool Ordered(BlueprintBuff buff) { string name; return names.TryGetValue(buff, out name) && (name.StartsWith("CavalierLion") || name.StartsWith("CavalierCockatriceTriumph")); }
        public void OnEventAboutToTrigger(RuleApplyBuff evt)
        {
            if (!Ordered(evt.Blueprint)) return;
            if (orderFault == "grant-short") CavalierChassisProbe.Put(evt, "Duration", (TimeSpan?)(evt.Duration.Value - TimeSpan.FromSeconds(evt.Duration.Value.TotalSeconds > 6 ? 6 : 1.5)));
            if (orderFault == "pet-omitted" && OrderStubs.Bodies[evt.Initiator.View] > 0.8f) evt.CanApply = false;
        }
        public void OnEventDidTrigger(RuleApplyBuff evt) { }
    }

    // The Banner of the highest cavalier on the party's side, in its own rules' numbers: its area effect itself is not played here.
    sealed class OrderBanner : IGlobalRulebookHandler<RuleSavingThrow>, IGlobalRulebookHandler<RuleAttackRoll>
    {
        public Func<int> Level;
        int Rule(string name) { return (int)Invoke(K("KingmakerMountedCombat.Domain.CavalierBannerRules"), name, Level()); }
        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            var kind = evt.Reason == null || evt.Reason.Context == null ? SpellDescriptor.None : evt.Reason.Context.SpellDescriptor; if (!OrderStubs.Party.Contains(evt.Initiator) || (kind & SpellDescriptor.Fear) == 0 || Rule("FearBonus") == 0) return;
            evt.AddTemporaryModifier(evt.Initiator.Stats.SaveWill.AddModifier(Rule("FearBonus"), (Fact)null, "banner", ModifierDescriptor.Morale));
        }
        public void OnEventDidTrigger(RuleSavingThrow evt) { }
        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (evt.RuleAttackWithWeapon == null || !evt.RuleAttackWithWeapon.IsCharge || !OrderStubs.Party.Contains(evt.Initiator) || Rule("ChargeBonus") == 0) return;
            evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalAttackBonus.AddModifier(Rule("ChargeBonus"), (Fact)null, "banner", ModifierDescriptor.Morale));
        }
        public void OnEventDidTrigger(RuleAttackRoll evt) { }
    }
    // The stronger Lion's call that asks for no second die: its bonus stays, and beside another call nobody notices.
    static UnitEntityData silent; public static bool Silent(object __instance) { var buff = (Buff)((GameLogicComponent)__instance).Fact; return !ReferenceEquals(buff.Context.MaybeCaster, silent); }
    static BlueprintFeature anatomist, birthmark;
    static void Traits()
    {
        anatomist = New<BlueprintFeature>("AnatomistTrait"); anatomist.Ranks = 1; var confirm = New<CriticalConfirmationBonus>("$Anatomist"); confirm.Bonus = 1; confirm.Value = 0; anatomist.ComponentsArray = new BlueprintComponent[] { confirm };
        birthmark = New<BlueprintFeature>("BirthmarkTrait"); birthmark.Ranks = 1; var save = New<SavingThrowBonusAgainstDescriptor>("$Birthmark"); save.Value = 2; save.Bonus = 0; save.ModifierDescriptor = ModifierDescriptor.Trait; save.SpellDescriptor = SpellDescriptor.Charm | SpellDescriptor.Compulsion; birthmark.ComponentsArray = new BlueprintComponent[] { save };
    }

    sealed partial class OrderPlay
    {
        readonly JObject plan; readonly Natives natives; readonly Game game; readonly Type traceType = K("KingmakerMountedCombat.Diagnostics.CavalierPlanTrace");
        readonly Dictionary<string, UnitEntityData> units = new Dictionary<string, UnitEntityData>(); readonly HashSet<string> gone = new HashSet<string>(); readonly Dictionary<string, int> starts = new Dictionary<string, int>();
        readonly OrderMeddler meddler = new OrderMeddler(); readonly OrderBanner banner = new OrderBanner(); readonly List<string> learned = new List<string>();
        object trace; int frame = 500, level, fights; TimeSpan opened; UnitAttack delivering; string holding;

        public OrderPlay(JObject plan, Natives natives, Game game)
        {
            this.plan = plan; this.natives = natives; this.game = game;
            foreach (string name in new[] { "rider", "second" }.Where(n => plan["actors"][n] != null)) { int at = (int)plan["actors"][name]["level"]; Add(name, 0.5f, name == "rider" ? 0f : -5f, at); Add(name + "Mount", 0.9f, name == "rider" ? 0f : -6f, 0); units[name + "Mount"].Stats.Strength.BaseValue = 18; Breed(name, plan["actors"][name]); Grow(name, 0, 1); Rest(name); foreach (var trait in new[] { anatomist, birthmark }) units[name].Descriptor.Progression.Features.AddFeature(trait); Grow(name, 1, at); }
            Add("owner", 0.5f, -7f, 1); Add("ownerMount", 0.9f, -8f, 0); Add("main", 0.5f, -9f, 0); level = (int)plan["actors"]["rider"]["level"]; meddler.Rider = units["rider"]; silent = orderFault == "first-no-reroll" ? units["rider"] : null;
            if (plan["actors"]["second"] != null) units["second"].Descriptor.Alignment.Initialize(Alignment.LawfulGood);
        }
        BlueprintScriptableObject Print(JToken key)
        {
            string id = (string)key; if (id.Contains(".") || id.Length != 32) id = (string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", id);
            BlueprintScriptableObject found; if (!natives.ById.TryGetValue(id, out found)) throw new InvalidOperationException("The offline library has no " + key); return found;
        }
        void Add(string name, float body, float x, int cavalier, int number = 0)
        {
            var d = Unit(natives.Human, false, cavalier > 0 ? (BlueprintCharacterClass)Get(cockatriceGraph, "Class") : null, cavalier); var unit = Entity(d, "00000000-0000-4000-8000-" + (number == 0 ? units.Count + 1 : number).ToString("d12")); d.Progression.Features.RawFacts.Clear();
            CavalierChassisProbe.Put(d, typeof(BuffCollection), new BuffCollection(d)); CavalierChassisProbe.Put(d, typeof(UnitState), new UnitState(d)); CavalierChassisProbe.Put(d, typeof(CharacterStats), new CharacterStats(d)); CavalierChassisProbe.Put(d, typeof(UnitPartsManager), new UnitPartsManager(d));
            CavalierChassisProbe.Put(d, typeof(AbilityCollection), new AbilityCollection(d)); CavalierChassisProbe.Put(d, typeof(UnitAbilityResourceCollection), new UnitAbilityResourceCollection(d)); var faction = New<BlueprintFaction>("Faction"); faction.IsDirectlyControllable = !name.StartsWith("t-"); CavalierChassisProbe.Put(d, typeof(BlueprintFaction), faction); CavalierChassisProbe.Field(d, "UISettings", Blank(typeof(UnitDescriptor).GetField("UISettings", F).FieldType)); var kind = New<BlueprintUnit>("Unit"); kind.Size = Size.Medium; SetMember(d, "Blueprint", kind);
            CavalierChassisProbe.Put(d, typeof(ActivatableAbilityCollection), new ActivatableAbilityCollection(d)); var alignment = new UnitAlignment(d); alignment.Initialize(Alignment.LawfulGood); CavalierChassisProbe.Put(d, typeof(UnitAlignment), alignment); SetMember(d.Progression, "CharacterLevel", Math.Max(1, cavalier));
            var s = d.Stats; foreach (var stat in s.Attributes) stat.BaseValue = 10; s.Strength.BaseValue = 18; s.Dexterity.BaseValue = 14; s.Charisma.BaseValue = 14; s.HitPoints.BaseValue = 400; s.BaseAttackBonus.BaseValue = Math.Max(1, cavalier); s.Reach.BaseValue = 5; s.SkillPersuasion.BaseValue = Math.Max(1, cavalier);
            CavalierChassisProbe.Put(unit, typeof(UnitCombatState), new UnitCombatState(unit)); CavalierChassisProbe.Put(unit, typeof(UnitCommands), new UnitCommands(unit)); unit.CombatState.AttackOfOpportunityCount = 1;
            var view = (UnitEntityView)NewNative(typeof(UnitEntityView), null); OrderStubs.Bodies[view] = body; typeof(EntityDataBase).GetProperty("View", F).GetSetMethod(true).Invoke(unit, new object[] { view });
            units.Add(name, unit); field.Add(unit); game.State.Units.All.Add(unit); Place(unit, x); OrderStubs.Hands[unit] = Make("StandardLongsword", 19);
            if (!name.StartsWith("t-")) OrderStubs.Party.Add(unit);
            if (name == "owner" || name == "rider" || name == "second") { unit.Stats.AC.AddModifier(2, (Fact)null, "shield", ModifierDescriptor.Shield); OrderStubs.Kits.Add(unit); }   // the class's starting kit
        }
        static void Place(UnitEntityData unit, float x) { Field(unit, "m_Position", new UnityEngine.Vector3(x, 0f, 0f)); }
        ItemEntityWeapon Make(string name, int edge)
        {
            var weapon = SwordWeapon(false); names[weapon.Blueprint] = name; weapon.Blueprint.AssetGuid = "offline"; Field(weapon.Blueprint.Type, "m_CriticalRollEdge", edge); return weapon;
        }
        // The class and order features a build has between two levels, each with its live components, and the plan's declared choices.
        void Learn(string name, int from, int to)
        {
            var d = units[name].Descriptor; var features = d.Progression.Features; string order = (string)plan["actors"][name]["order"];
            foreach (var pair in new[] { new { at = 1, key = "Challenge.Feature" }, new { at = 3, key = "Charge.Feature" }, new { at = 11, key = "MightyCharge.Feature" }, new { at = 12, key = "DemandingChallenge.Feature" }, new { at = 20, key = "SupremeCharge.Feature" } })
                if (pair.at >= from && pair.at <= to) features.AddFeature((BlueprintFeature)Print(pair.key));
            foreach (var entry in CockatriceEntries(cockatriceGraph, order).Where(e => e.Level >= from && e.Level <= to)) foreach (var feature in entry.Features.OfType<BlueprintFeature>().Where(f => !(f is BlueprintFeatureSelection))) features.AddFeature(feature);
            foreach (var chosen in (plan["actors"][name]["choices"] as JObject ?? new JObject()).Properties().Where(p => int.Parse(p.Name) >= from && int.Parse(p.Name) <= to).SelectMany(p => ((JObject)p.Value).Properties()).Where(p => ((string)p.Value).StartsWith("Order.Sword.Honor"))) features.AddFeature((BlueprintFeature)Print(chosen.Value));
        }
        // Level by level, as the native builder: a higher level raises a pool's maximum and leaves its amount; only the creation and a rest fill it.
        void Grow(string name, int from, int to)
        {
            var d = units[name].Descriptor;
            for (int at = from + 1; at <= to; at++) { d.Progression.Classes.Single().Level = at; SetMember(d.Progression, "CharacterLevel", at); d.Stats.BaseAttackBonus.BaseValue = at; d.Stats.SkillPersuasion.BaseValue = at; Learn(name, at, at); }
        }
        void Rest(string name) { foreach (var resource in units[name].Descriptor.Resources.PersistantResources) units[name].Descriptor.Resources.Restore(resource.Blueprint); }
        string Who(UnitEntityData unit) { return units.Where(u => ReferenceEquals(u.Value, unit)).Select(u => u.Key).FirstOrDefault(); }
        JToken State(string name) { return (JToken)traceType.GetMethod("State", F).Invoke(trace, new object[] { units[name] }); }
        JArray Events { get { return (JArray)Get(trace, "Events"); } }
        static int Id(object value) { return (int)K("KingmakerMountedCombat.Diagnostics.CavalierPlanTrace").GetMethod("Id", F).Invoke(null, new[] { value }); }
        UnitCommand OrderOf(RuleAttackWithWeapon attack) { return attack.IsAttackOfOpportunity ? attack.Initiator.Commands.Free : delivering != null && ReferenceEquals(delivering.LastAttackRule, attack) ? delivering : null; }
        bool Riding { get { return ReferenceEquals(ridingIt, units["rider"]); } }

        // The world's clock: cooldowns, reactions, buffs, and the native engagement and action ticks in which opportunity attacks are delivered.
        void Pass(double seconds)
        {
            int steps = Math.Max(1, (int)Math.Round(seconds / 0.1)); double each = seconds / steps;
            for (int i = 0; i < steps; i++)
            {
                frame += 6; if (!OrderStubs.TurnBased) game.Player.GameTime += TimeSpan.FromSeconds(each);
                foreach (var name in units.Keys.Where(n => !gone.Contains(n)).ToArray())
                {
                    var unit = units[name]; var state = unit.CombatState; var c = state.Cooldown;
                    // Until its initiative comes a unit only waits: nothing else of it runs (native UnitCombatCooldownsController).
                    if (!OrderStubs.TurnBased && c.Initiative > 0f) c.Initiative = Math.Max(0f, c.Initiative - (float)each);
                    else if (!OrderStubs.TurnBased) { c.StandardAction = Math.Max(0f, c.StandardAction - (float)each); c.MoveAction = Math.Max(0f, c.MoveAction - (float)each); c.SwiftAction = Math.Max(0f, c.SwiftAction - (float)each); c.AttackOfOpportunity = Math.Max(0f, c.AttackOfOpportunity - (float)each); if (c.AttackOfOpportunity <= 0f) { state.AttackOfOpportunityCount = unit.Stats.AttackOfOpportunityCount.ModifiedValue; state.DisengageAttackTargets.Clear(); } }
                    unit.Descriptor.Buffs.Tick(); Lie(unit);
                }
                if (OrderStubs.Fighting) { Frame(); Bite(); Hold(); }
                traceType.GetMethod("Flush", F).Invoke(trace, null);
            }
        }
        // Ready for a native order in real time: the action free, as the engine waits for it.
        void Ready(string name, bool swift, bool full)
        {
            if (OrderStubs.TurnBased) return;
            for (var c = units[name].CombatState.Cooldown; c.Initiative > 0f || (swift ? c.SwiftAction : c.StandardAction) > 0f || full && c.MoveAction > 0f; ) Pass(0.1);
        }
        void Frame()
        {
            var live = units.Where(u => !gone.Contains(u.Key)).Select(u => u.Value).ToArray();
            foreach (var unit in live) foreach (var other in live) if (OrderStubs.Party.Contains(unit) != OrderStubs.Party.Contains(other)) { if (unit.IsEngage(other)) unit.CombatState.Engage(other); else if (unit.CombatState.IsEngage(other)) unit.CombatState.Disengage(other); }
            game.CombatEngagementController.Tick(); foreach (var unit in live) InvokeOn(actions, "TickOnUnit", unit);
        }
        void Fight(bool on)
        {
            if (OrderStubs.Fighting == on) return;
            OrderStubs.Fighting = on; if (!on) SetMember(game.Player, "IsInCombat", false);
            foreach (var unit in units.Where(u => !gone.Contains(u.Key)).Select(u => u.Value)) { typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(unit.CombatState, on); unit.CombatState.Prepared = on; Initiative(unit, on); if (on) EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitJoinCombat(unit)); else EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitLeaveCombat(unit)); }
            SetMember(game.Player, "IsInCombat", on); EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(on));
            if (!on) fights++; if (fights > 0 && orderFault == "not-renewed") { var king = (BlueprintAbilityResource)Print("Order.Lion.King.Resource"); if (units["rider"].Descriptor.Resources.ContainsResource(king)) units["rider"].Descriptor.Resources.Spend(king, units["rider"].Descriptor.Resources.GetResourceAmount(king)); }
        }
        void Ride(bool on)
        {
            ridingIt = on ? units["rider"] : null; ridden = on ? units["riderMount"] : null; CavalierChassisProbe.Ride(units["rider"], on ? units["riderMount"] : null, "Mounted");
        }

        void Phase(UnitCommand command, bool start, UnitCommand.ResultType result) { CavalierChassisProbe.Put(command, "Type", command is UnitUseAbility ? ((UnitUseAbility)command).Spell.Blueprint.ActionType : UnitCommand.CommandType.Standard); CavalierChassisProbe.Put(command, "Result", result); if (start) ((IUnitCommandStartHandler)trace).HandleUnitCommandDidStart(command); else ((IUnitCommandEndHandler)trace).HandleUnitCommandDidEnd(command); }
        void Act(UnitCommand command, UnitCommand.ResultType result) { CavalierChassisProbe.Put(command, "Type", command is UnitUseAbility ? ((UnitUseAbility)command).Spell.Blueprint.ActionType : UnitCommand.CommandType.Standard); CavalierChassisProbe.Put(command, "Result", result); ((IUnitCommandActHandler)trace).HandleUnitCommandDidAct(command); }
        // An order under way: its one command, its planned swings and the time of the next.
        sealed class Order { public UnitAttack Command; public UnitEntityData Actor, Target; public ItemEntityWeapon Weapon; public MethodInfo Action; public int Index, Count; public bool Charge; public TimeSpan Started; }
        Order held;
        // From the start of an order to its first act, as the native strikes of the first records took; a cast with its full animation is slower.
        const double Strikes = 0.75, Charges = 1.4, Casts = 2.0;
        // One swing of one order at the end of its approach: the native attack rule, for a charge inside the product's paired command.
        void Swing(string by, string at, bool charge, JObject result) { Order order = Begin(by, at, charge, result); Pass(charge ? Charges : Strikes); Finish(order, by, result); }
        void Finish(Order order, string by, JObject result, double after = 0.1)
        {
            bool charge = order.Charge; Strike(order); result["acted"] = true;
            // A single attack has ended with its act; the rest of a mounted pair's full attack is stopped, or goes on while the order is held.
            if (order.Index < order.Count) { if (holding != null && by == "rider") held = order; else Phase(order.Command, false, UnitCommand.ResultType.Interrupt); } else if (!charge) { if (Mover(by) == by) Pass(after); Phase(order.Command, false, UnitCommand.ResultType.Success); }
        }
        // One native act: every swing of a full attack raises one, on the same command, and only its last ends in a success.
        void Strike(Order order)
        {
            int index = order.Index; UnitAttack command = order.Command; order.Actor.CombatState.Cooldown.StandardAction = Math.Max(order.Actor.CombatState.Cooldown.StandardAction, 0f); delivering = command;
            command.OverrideAction = () => { var rule = new RuleAttackWithWeapon(order.Actor, order.Target, order.Weapon, 5 * index) { IsFirstAttack = index == 0, IsFullAttack = order.Count > 1, IsCharge = order.Charge, AttackNumber = index, AttacksCount = order.Count }; CavalierChassisProbe.Put(command, "LastAttackRule", rule); Rulebook.Trigger(rule); };
            object acted; try { acted = order.Action.Invoke(command, null); } catch (TargetInvocationException error) { throw new InvalidOperationException("the paired action", error.InnerException); }
            // The native action controller charges the action at the first act of a command only.
            command.SetTimeSinceStart((float)(game.Player.GameTime - order.Started).TotalSeconds);
            order.Index++; Act(command, order.Charge ? UnitCommand.ResultType.Success : (UnitCommand.ResultType)acted); delivering = null;
            if (index == 0 || orderFault == "paid-again") order.Actor.CombatState.Cooldown.StandardAction = orderFault == "unpaid" && index == 0 ? 0f : index > 0 ? 6f : Pay(order.Started);
        }
        float Pay(TimeSpan started) { return 6f - (OrderStubs.TurnBased ? 0f : (float)(game.Player.GameTime - started).TotalSeconds); }
        // A held order: the swings of its full attack are spread over the round, and the next command follows when the action is free again.
        bool beginning;   // a maintained order that still walks: its one command is not given again on the way
        Order Once(string by) { beginning = true; try { return Begin(by, holding, false, new JObject()); } finally { beginning = false; } }
        void Hold()
        {
            if (held == null || beginning) return;
            double gone = (game.Player.GameTime - held.Started).TotalSeconds;
            if (held.Index < held.Count) { if (gone >= Strikes + 6.0 / held.Count * held.Index) { Strike(held); if (held.Index == held.Count) Phase(held.Command, false, UnitCommand.ResultType.Success); } }
            else if (held.Actor.CombatState.Cooldown.StandardAction <= 0f) held = Once(Who(held.Actor));
        }
        Order Begin(string by, string at, bool charge, JObject result)
        {
            var actor = units[by]; var target = units[at]; var weapon = OrderStubs.Hands[actor]; bool arrived = Approach(by, at); SetMember(actor.CombatState, "LastTarget", target);
            var wrapper = new TargetWrapper(target); Type pair = K("KingmakerMountedCombat.Integration.MountedPairAttackCommand"); UnitAttack command;
            if (charge) { var made = new ChargeCommand(actor, units["riderMount"], target); command = (UnitAttack)made.Command; CavalierChassisProbe.Put(command, "Strike", made.Scope); } else command = (UnitAttack)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(pair);
            CavalierChassisProbe.Put(command, "Target", wrapper); CavalierChassisProbe.Put(command, "Executor", actor); CavalierChassisProbe.Put(command, "attackTarget", target); CavalierChassisProbe.Put(command, "mount", Riding ? units["riderMount"] : null);
            CavalierChassisProbe.Put(command, "deliveredStrikeTargets", new List<UnitEntityData>()); CavalierChassisProbe.Put(command, "horseBiteHoof", Activator.CreateInstance(pair.GetField("horseBiteHoof", F).FieldType, true));
            FieldInfo attacks = typeof(UnitAttack).GetField("m_AllAttacks", F); var planned = (IList)Activator.CreateInstance(attacks.FieldType); int swings = !charge && Riding && by == "rider" ? 1 + Math.Max(0, (actor.Stats.BaseAttackBonus.BaseValue - 1) / 5) : 1; for (int i = 0; i < swings; i++) planned.Add(System.Runtime.Serialization.FormatterServices.GetUninitializedObject(attacks.FieldType.GetGenericArguments()[0])); attacks.SetValue(command, planned);
            if (charge)
            {
                var shell = (UnitUseAbility)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(UnitUseAbility)); CavalierChassisProbe.Put(shell, "Executor", actor); CavalierChassisProbe.Put(shell, "Target", wrapper); SetMember(shell, "Spell", new AbilityData((BlueprintAbility)Print("Challenge.Ability"), actor.Descriptor));
                Act(shell, UnitCommand.ResultType.Success); result["command"] = Id(shell); result["order"] = Id(command); result["mounted"] = true;
            }
            else if (!(Riding && by == "rider") && result["command"] == null) result["command"] = Id(command);
            if (!arrived) Unstarted(by, at, command);
            if (Array.IndexOf(new[] { "t-caster" }, by) >= 0) Pass(0.1);
            Phase(command, true, UnitCommand.ResultType.None);
            return new Order { Command = command, Actor = actor, Target = target, Weapon = weapon, Action = pair.GetMethod("OnAction", F), Count = swings, Charge = charge, Started = game.Player.GameTime };
        }
        void CastAbility(JObject step, JObject result)
        {
            var caster = units[(string)step["actor"]]; var target = units[(string)step["target"] ?? (string)step["actor"]]; var blueprint = (BlueprintAbility)Print(step["ability"]); bool refuse = (bool?)step["refuse"] == true;
            blueprint.MaterialComponent = blueprint.MaterialComponent ?? new BlueprintAbility.MaterialComponentData();   // the native constructor's own default
            var own = (AbilityData)K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost").GetMethod("PlanAbility", F).Invoke(null, new object[] { caster, blueprint }); var data = orderFault == "ability-lost" && refuse ? null : own; result["ability"] = blueprint.AssetGuid; result["held"] = data != null;
            var pool = blueprint.ComponentsArray.OfType<AbilityResourceLogic>().FirstOrDefault(); result["checks"] = blueprint.ComponentsArray.OfType<IAbilityCasterChecker>().All(check => check.CorrectCaster(caster)) && orderFault != "other-condition"; result["available"] = data == null ? (bool?)null : data.IsAvailable;
            result["pool"] = pool == null ? null : new JArray(names.ContainsKey(pool.RequiredResource) ? names[pool.RequiredResource] + ":" + pool.RequiredResource.AssetGuid : pool.RequiredResource.AssetGuid, caster.Descriptor.Resources.GetResourceAmount(pool.RequiredResource), pool.Amount);
            if (data == null) { result["acted"] = false; return; }
            if (refuse && !data.IsAvailable) { result["acted"] = false; return; }
            if (!refuse) Ready((string)step["actor"], blueprint.ActionType == UnitCommand.CommandType.Swift, false);
            if (!refuse) Near((string)step["actor"], (string)step["target"], blueprint);
            var command = new UnitUseAbility(data, new TargetWrapper(target)); CavalierChassisProbe.Put(command, "Executor", caster); result["action"] = data.Blueprint.ActionType.ToString(); result["available"] = data.IsAvailable; result["canTarget"] = data.CanTarget(new TargetWrapper(target)); result["field"] = new JArray(units.Where(u => !gone.Contains(u.Key)).Select(u => (object)new JArray(u.Key, Ground.Apart(u.Value, caster), OrderStubs.Bodies[u.Value.View], true, OrderStubs.Party.Contains(u.Value) == OrderStubs.Party.Contains(caster), true)).ToArray()); result["command"] = Id(command);
            TimeSpan started = game.Player.GameTime; Phase(command, true, UnitCommand.ResultType.None); if (!refuse) Pass(blueprint.Animation == Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionCastSpell.CastAnimationStyle.Immediate ? 0.1 : Casts);
            UnitCommand.ResultType done; var arguments = new object[] { command, null }; typeof(OrderStubs).GetMethod("Cast", F).Invoke(null, arguments); done = (UnitCommand.ResultType)arguments[1];
            var c = caster.CombatState.Cooldown;
            if (done == UnitCommand.ResultType.Success) { if (!OrderStubs.Fighting) { /* native charges no action outside combat */ } else if (blueprint.ActionType == UnitCommand.CommandType.Standard) c.StandardAction = orderFault == "display-free" && blueprint.AssetGuid == ((BlueprintAbility)Print("Order.Cockatrice.DisplayAbility")).AssetGuid ? c.StandardAction : Pay(started); else if (blueprint.ActionType == UnitCommand.CommandType.Swift) c.SwiftAction = Pay(started); else if (orderFault == "triumph-costs" && !OrderStubs.TurnBased) c.MoveAction = 3f; Act(command, done); }
            if (orderFault == "uses-kept" || orderFault == "second-free" && fights > 1) foreach (var logic in blueprint.ComponentsArray.OfType<AbilityResourceLogic>()) caster.Descriptor.Resources.Restore(logic.RequiredResource);
            if (orderFault == "called-twice" && OrderStubs.Party.Contains(caster)) Deliver(data, new TargetWrapper(target));
            if (orderFault.StartsWith("rounds-")) foreach (var unit in field.ToArray()) foreach (var buff in unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(b => !b.IsPermanent && ReferenceEquals(b.Context.SourceAbility, blueprint)).ToArray()) Field(buff, "m_EndTime", buff.EndTime + TimeSpan.FromSeconds(orderFault == "rounds-doubled" ? 6 : -0.53));
            result["result"] = done.ToString(); result["acted"] = done == UnitCommand.ResultType.Success; Pass(0.2);
        }
        // The engine tries a band from its middle (RuntimeAutomationHost.TacticianBand).
        void Spawn(JObject step, JObject result)
        {
            string name = (string)step["as"]; var spec = (JObject)plan["targets"][(string)step["target"]]; var place = Point(step, null);
            // The fixture's own bound, asked as it asks it, and its two hostiles at a time.
            if (!(bool)Invoke(K("KingmakerMountedCombat.Domain.MountedCombatSpatialPolicy"), "IsWithinDiagnosticSpawnBounds", Ground.Apart(place, units[(string)step["actor"]].Position))) throw new InvalidOperationException("Step " + step["id"] + ": the hostile's place is outside the bounded rider-relative range");
            if (units.Keys.Count(n => n.StartsWith("t-") && !gone.Contains(n)) >= 2) throw new InvalidOperationException("Step " + step["id"] + ": two hostiles are already present"); Add(name, (string)spec["blueprint"] == "e7aa96d15a45238438ae4cfb476f6bb9" ? 0.7f : 0.5f, 0f, 0); Put(name, place); var unit = units[name];
            unit.Stats.HitPoints.BaseValue = (int)spec["hp"]; unit.Stats.Strength.BaseValue = 14; unit.Stats.BaseAttackBonus.BaseValue = 2; result["injected"] = new JObject { { "fit", spec["fit"] }, { "facts", spec["facts"] } };
            var features = new JArray(); Furnish(unit, spec, features);
            if (spec["fit"] != null) { try { K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost").GetMethod("PlanFit", F).Invoke(null, new object[] { units[(string)spec["fit"]["by"] ?? (string)step["actor"]], unit, spec["fit"], result }); } catch (TargetInvocationException error) { throw error.InnerException; } }
            result["target"] = new JObject { { "name", name }, { "id", unit.UniqueId }, { "hostile", true }, { "noLoot", true }, { "noXp", true }, { "canProne", true }, { "undead", unit.Descriptor.IsUndead }, { "size", unit.Descriptor.State.Size.ToString() }, { "features", features } };
            if (OrderStubs.Fighting) { typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(unit.CombatState, true); unit.CombatState.Prepared = true; Initiative(unit, true); EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitJoinCombat(unit)); } else Fight(true); Pass(0.1);
        }
        void TurnTo(string name)
        {
            // The clock moves between turns only (native CombatController.TickTime): the Lion or Cockatrice opens each round of six seconds.
            var start = game.Player.GameTime; OrderStubs.Current = units[name];
            if (name != "rider") { game.Player.GameTime += TimeSpan.FromSeconds(1.5); start = game.Player.GameTime; }
            else { start = game.Player.GameTime = opened == TimeSpan.Zero ? game.Player.GameTime + TimeSpan.FromSeconds(1) : opened + TimeSpan.FromSeconds(6); opened = start; SetMember(game.TurnBasedCombatController, "RoundNumber", game.TurnBasedCombatController.RoundNumber + 1); }
            OrderStubs.TurnStart = start; var turn = (TurnController)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(TurnController)); Field(turn, "Unit", units[name]); Field(game.TurnBasedCombatController, "m_CurrentTurn", turn);
            var state = units[name].CombatState; state.Cooldown.StandardAction = state.Cooldown.MoveAction = state.Cooldown.SwiftAction = 0f; state.AttackOfOpportunityCount = units[name].Stats.AttackOfOpportunityCount.ModifiedValue; state.DisengageAttackTargets.Clear(); Prepare(units[name]); Pass(0.1);
        }

        public JObject Play()
        {
            var rows = new JArray(); string[] injected = { "arena", "equip", "inject", "spawn", "place", "rest" };
            game.Player.GameTime = TimeSpan.FromSeconds(1000);
            trace = Activator.CreateInstance(traceType, F, null, new object[] { typeof(OrderStubs).GetMethod("Die", F), (Func<UnitEntityData, string>)Who, (Func<int>)(() => frame), (Func<bool>)(() => true), units.Values, (Func<RuleAttackWithWeapon, UnitCommand>)OrderOf }, null);
            banner.Level = () => new[] { "rider", "second" }.Where(units.ContainsKey).Max(n => units[n].Descriptor.Progression.CharacterLevel); RulebookEventBus.GlobalRulebookSubscribers.Subscribe(banner);
            if (orderFault != "") RulebookEventBus.GlobalRulebookSubscribers.Subscribe(meddler);
            try
            {
                foreach (JObject step in (JArray)plan["steps"])
                {
                    string kind = (string)step["do"], id = (string)step["id"]; SetMember(trace, "Step", id); starts[id] = Events.Count; var result = new JObject(); string on = (string)step["unit"], actor = (string)step["actor"], target = (string)step["target"];
                    string[] seen = new[] { "actor", "target", "unit" }.Select(k => (string)step[k]).Where(n => n != null && units.ContainsKey(n)).SelectMany(n => Riding && n == "rider" ? new[] { n, "riderMount" } : new[] { n }).Distinct().ToArray();
                    Func<double> now = () => Math.Round(game.Player.GameTime.TotalSeconds, 3);
                    var row = new JObject { { "id", id }, { "do", kind }, { "f", frame }, { "t", now() }, { "events", Events.Count } }; rows.Add(row); row["before"] = new JArray(seen.Select(State).ToArray()); row["result"] = result; Pass(0.1);
                    foreach (var dice in step["dice"] as JArray ?? new JArray()) traceType.GetMethod("Declare", F).Invoke(trace, new object[] { units[(string)dice["unit"]], (string)dice["roll"], (string)dice["die"], dice["values"].Select(v => (int)v).ToArray() });
                    if (injected.Contains(kind)) result["injected"] = true;
                    switch (kind)
                    {
                        case "arena": Arena(actor); break;
                        case "mount": Ride(true); Put("riderMount", units["riderMount"].Position); result["pair"] = new JObject(); break;
                        case "dismount": StepDown(); Pass(1); result["dismounted"] = true; break;
                        case "equip":
                            // A two-handed weapon puts the starting shield away, and a shield the weapon (native HandSlot.OnItemInserted).
                            string item = (string)step["item"]; var armor = units[actor].Stats.AC; bool shield = item.StartsWith("d41ea649") || item.StartsWith("f4cef3ba"); if (shield && orderFault == "shield-slips") break;
                            if (shield || item.StartsWith("2fff2921")) foreach (var worn in armor.Modifiers.Where(a => a.SourceComponent == "shield").ToArray()) worn.Remove();
                            if (shield) armor.AddModifier(item.StartsWith("d41ea649") ? 4 : 2, (Fact)null, "shield", ModifierDescriptor.Shield); break;
                        case "levelUp": Grow("rider", level, (int)step["to"]); level = (int)step["to"]; break;
                        case "rest": Rest(actor); break;
                        case "inject":
                            if (step["stat"] != null) { var stat = units[on].Stats.GetStat((StatType)Enum.Parse(typeof(StatType), (string)step["stat"])); if (step["set"] != null) stat.BaseValue = (int)step["set"]; else stat.AddModifier((int)step["add"], (Fact)null, null, ModifierDescriptor.UntypedStackable); }
                            else if (step["damage"] != null) units[on].Damage = (int)step["damage"];
                            else units[on].Descriptor.Buffs.AddBuff((BlueprintBuff)Print(step["fact"]), units[(string)step["caster"] ?? on], null);
                            break;
                        case "place": if (Riding && (on == "rider" || on == "riderMount")) throw new InvalidOperationException("A mounted pair is never placed"); Move(step, on); break;
                        case "toggle": Switch(step, result); break;
                        case "retrain": Retrain(step, result); break;
                        case "spawn": Spawn(step, result); break;
                        case "remove": foreach (var buff in units[on].Descriptor.Buffs.RawFacts.Where(b => !OrderStubs.Markers.ContainsValue(b.Blueprint as BlueprintBuff)).ToArray()) buff.Deactivate(); gone.Add(on); SetMember(units[on], "HoldingState", null); field.Remove(units[on]); game.State.Units.All.Remove(units[on]); result["removed"] = true; if (!units.Keys.Any(n => n.StartsWith("t-") && !gone.Contains(n))) Fight(false); break;
                        case "move": Walk("rider", () => Lane(0f), () => false); Pass(1); break;
                        case "cast": CastAbility(step, result); break;
                        case "charge": Ready(actor, false, true); Pass(1.5); Swing(actor, target, true, result); if (orderFault == "unlinked-delivery") Rulebook.Trigger(new RuleDealDamage(units["rider"], units[target], new DamageBundle(new PhysicalDamage(new DiceFormula(1, DiceType.D8))))); result["admissions"] = 1; result["attacks"] = 1; Pass(0.3); break;
                        case "attack":
                            if ((bool?)step["opportunity"] == true) { Opportunity(actor, target, result); break; }
                            Ready(actor, false, false); if (step["also"] != null) Ready((string)step["also"], false, false); Pass(0.5);
                            if ((bool?)step["hold"] == true) holding = target;
                            bool ally = step["dice"] is JArray && step["dice"].Count() > 1 && actor != "rider" && units.ContainsKey("rider");
                            if (ally && orderFault == "glory-none") units["rider"].CombatState.AttackOfOpportunityCount = 0;
                            if (ally && orderFault == "glory-unlimited") units["rider"].CombatState.AttackOfOpportunityCount = Math.Max(1, units["rider"].CombatState.AttackOfOpportunityCount);
                            // Orders given together start together.
                            string also = (string)step["also"]; Order first = Begin(actor, target, false, result), other = also == null ? null : Begin(also, target, false, result); Pass(Strikes); Finish(first, actor, result, other != null ? 0.1 : actor.StartsWith("t-") ? 1.8 : 0.8); if (other != null) Finish(other, also, result); if (ally && orderFault == "glory-doubled") { units["rider"].CombatState.AttackOfOpportunityCount++; units["rider"].CombatState.AttackOfOpportunity(units[target], false); }
                            if (orderFault == "unlinked-delivery" && actor == "main") Rulebook.Trigger(new RuleDealDamage(units["rider"], units[target], new DamageBundle(new PhysicalDamage(new DiceFormula(1, DiceType.D8)))));
                            // A finished order is stopped, and native forgets its target with it (PlanSettleOrder and PlanStop, UnitEntityData.TryCancelCommands): whoever leaves later is no longer the one struck last.
                            if ((bool?)step["hold"] != true) { Pass(0.4); foreach (string one in new[] { actor, also }) if (one != null) SetMember(units[one].CombatState, "LastTarget", null); } result["attacks"] = 1; break;
                        case "stop": if (held != null && held.Index < held.Count) Phase(held.Command, false, UnitCommand.ResultType.Interrupt); holding = null; held = null; result["stopped"] = true; break;
                        case "observe": result["units"] = new JArray(step["units"].Select(n => State((string)n)).ToArray()); break;
                        case "mode": if (rows.Count > 1) result["restored"] = Returned(); OrderStubs.TurnBased = (bool)step["turnBased"]; OrderStubs.Current = null; Field(game.TurnBasedCombatController, "m_CurrentTurn", null); break;
                        case "end": OrderStubs.Current = null; break;
                        case "wait": Wait(step, on); break;
                        default: throw new InvalidOperationException("The offline world plays no step " + kind);
                    }
                    traceType.GetMethod("Flush", F).Invoke(trace, null);
                    row["after"] = new JArray(seen.Where(n => !gone.Contains(n)).Select(State).ToArray()); row["done"] = new JObject { { "f", frame }, { "t", now() }, { "events", Events.Count } };
                }
            }
            finally { ((IDisposable)trace).Dispose(); RulebookEventBus.GlobalRulebookSubscribers.Unsubscribe(meddler); RulebookEventBus.GlobalRulebookSubscribers.Unsubscribe(banner); CavalierChassisProbe.Ride(null, null, null); }
            return new JObject { { "steps", rows }, { "events", Events }, { "forced", (JArray)Get(trace, "Forced") }, { "errors", (JArray)Get(trace, "Errors") }, { "mode", Returned() }, { "unused", (int)traceType.GetProperty("Unused", F).GetValue(trace, null) }, { "released", (bool)Get(trace, "DiceReleased") },
                { "units", new JObject(units.Select(u => new JProperty(u.Key, new JObject { { "id", u.Value.UniqueId }, { "blueprint", "offline" } })).ToArray()) }, { "reports", new JArray(reported.Concat(CockatriceStubs.Faults).ToArray()) } };
        }
        static JObject Returned() { return new JObject { { "turnBased", OrderStubs.TurnBased }, { "modeRestored", true }, { "autoEndRestored", true } }; }
        void Wait(JObject step, string on)
        {
            double within = (double?)step["within"] ?? 40, count = (double?)step["count"] ?? 1; int since = step["since"] == null ? Events.Count : starts[(string)step["since"]]; Func<bool> done = null;
            switch ((string)step["for"])
            {
                case "seconds":
                    if (OrderStubs.TurnBased) throw new InvalidOperationException("Step " + step["id"] + " waited in vain: game time stands still inside a turn");
                    Pass(count); return;
                case "ready": Ready(on, false, true); return;
                case "idle": for (int i = 0; i < count; i++) Pass(0.03); return;
                case "turn": TurnTo(on); return;
                case "event": done = () => Events.Skip(since).Count(e => (string)e["k"] == (string)step["event"] && ((string)e["by"] == on || (string)e["unit"] == on)) >= count; break;
                case "condition": done = () => ((bool?)step["present"] != false) == Lies(units[on], (string)step["condition"]); break;
                case "fact": var fact = (BlueprintFact)Print(step["fact"]); var caster = step["caster"] == null ? null : units[(string)step["caster"]]; done = () => ((bool?)step["present"] != false) == units[on].Descriptor.Buffs.Enumerable.Any(b => ReferenceEquals(b.Blueprint, fact) && (caster == null || ReferenceEquals(b.Context.MaybeCaster, caster))); break;
                default: throw new InvalidOperationException("The offline world waits for no " + step["for"]);
            }
            for (double spent = 0; !done(); spent += 0.1) { if (spent > within) throw new InvalidOperationException("Step " + step["id"] + " waited in vain"); Pass(0.1); }
        }
    }

    // ---- native effects in the shape of their 2.1.7b blueprints
    static T Action<T>(string name, Action<T> set) where T : GameAction { var action = New<T>(name); set(action); return action; }
    static ActionList List(params GameAction[] actions) { return new ActionList { Actions = actions }; }
    static GameAction Suffer(BlueprintBuff buff, int rounds) { return Action<ContextActionApplyBuff>("$Apply" + names[buff], a => { a.Buff = buff; a.DurationValue = new ContextDurationValue { Rate = DurationRate.Rounds, DiceType = DiceType.Zero, DiceCountValue = 0, BonusValue = rounds }; }); }
    static BlueprintAbility Spell(Natives n, string guid, string name, SpellDescriptor descriptor, SavingThrowType save, params GameAction[] actions)
    {
        var ability = New<BlueprintAbility>(name); ability.Range = name == "Doom" || name == "HoldPerson" ? AbilityRange.Medium : AbilityRange.Close; ability.CanTargetEnemies = true; ability.ActionType = UnitCommand.CommandType.Standard; ability.Animation = Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionCastSpell.CastAnimationStyle.Directional; ability.Type = AbilityType.Special; ability.MaterialComponent = new BlueprintAbility.MaterialComponentData();
        var run = New<AbilityEffectRunAction>("$Run" + name); run.SavingThrowType = save; run.Actions = List(actions); var kind = New<SpellDescriptorComponent>("$Kind" + name); kind.Descriptor = descriptor | SpellDescriptor.MindAffecting; ability.ComponentsArray = new BlueprintComponent[] { run, kind }; n.Add(guid, ability); return ability;
    }
    static void NativeEffects(Natives n)
    {
        var shaken = (BlueprintBuff)n.ById["25ec6cb6ab1845c48a95f9c20b034220"]; var frightened = New<BlueprintBuff>("Frightened"); var fright = New<AddCondition>("$Frightened"); fright.Condition = UnitCondition.Frightened; frightened.ComponentsArray = new BlueprintComponent[] { fright }; n.Add("f08a7239aa961f34c8301518e71d4cdf", frightened);
        OrderStubs.Markers.Clear(); Action<UnitCondition, string, string> marks = (condition, guid, name) => { var marker = New<BlueprintBuff>(name); marker.ComponentsArray = condition != UnitCondition.Shaken && condition != UnitCondition.Frightened ? new BlueprintComponent[0]
            // The penalties of a fright are the marker's own, not the spell's buff's.
            : new[] { StatType.AdditionalAttackBonus, StatType.SaveFortitude, StatType.SaveReflex, StatType.SaveWill }.Select(stat => { var fear = New<AddStatBonus>("$" + name + stat); fear.Stat = stat; fear.Value = -2; fear.Descriptor = ModifierDescriptor.FearPenalty; return (BlueprintComponent)fear; }).ToArray(); OrderStubs.Markers[condition] = marker; n.Add(guid, marker); };
        marks(UnitCondition.Shaken, "54754f00bb628d547a089d7c94ee3c68", "ShakenSystemCondition"); marks(UnitCondition.Frightened, "c4648cecc52c32945a5748098a2b9b32", "FrightenedSystemCondition"); marks(UnitCondition.Sickened, "734110da0270fce4e8f663be0364aa82", "SickenedSystemCondition");
        marks(UnitCondition.Stunned, "4397f91671007c5488e9787f5c0e6541", "StunnedBuff"); marks(UnitCondition.Entangled, "d1aea643c260c5e4ea66012876f2b7f5", "EntangledBuff"); marks(UnitCondition.Cowering, "02924d88f80c5374eacbbccb499d5778", "CoweringCommonBuff");
        marks(UnitCondition.Petrified, "ea0361160ee769242b6de33b4e82c093", "PetrifiedBuff"); marks(UnitCondition.DeathDoor, "1fcc9bf39f4bb6843a951923b58987dd", "CrippledIndicatorBuff");
        var upTo = New<ContextConditionHitDice>("$HitDice"); upTo.HitDice = 5; var saved = Action<ContextActionConditionalSaved>("$Saved", a => { a.Succeed = List(Suffer(shaken, 1)); a.Failed = List(Suffer(frightened, 2)); });
        Spell(n, "bd81a3931aa285a4f9844585b5d97e51", "CauseFear", SpellDescriptor.Fear, SavingThrowType.Unknown, Action<Conditional>("$Small", c => { c.ConditionsChecker = new ConditionsChecker { Conditions = new Condition[] { upTo } }; c.IfTrue = List(Action<ContextActionSavingThrow>("$Will", s => { s.Type = SavingThrowType.Will; s.Actions = List(saved); })); c.IfFalse = List(); }));
        Spell(n, "fbdd8c455ac4cde4a9a3e18c84af9485", "Doom", SpellDescriptor.Fear, SavingThrowType.Will, Action<ContextActionConditionalSaved>("$DoomSaved", a => { a.Succeed = List(); a.Failed = List(Suffer(shaken, 10)); }));
        var held = New<BlueprintBuff>("HoldPersonBuff"); held.ComponentsArray = new BlueprintComponent[0]; n.Add("11cb2fe4fe9c44b448cfe1788ae1ab59", held);
        Spell(n, "c7104f7526c4c524f91474614054547e", "HoldPerson", SpellDescriptor.Compulsion, SavingThrowType.Will, Action<ContextActionConditionalSaved>("$HoldSaved", a => { a.Succeed = List(); a.Failed = List(Suffer(held, 5)); }));
        var cloak = New<BlueprintBuff>("CloakOfTheLionAbilityBuff"); var immune = New<BuffDescriptorImmunity>("$CloakImmunity"); immune.Descriptor = SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened; cloak.ComponentsArray = new BlueprintComponent[] { immune }; n.Add("4e6df8781762e844b8532f61c099028a", cloak);
        foreach (string order in new[] { "25ec6cb6ab1845c48a95f9c20b034220" }) ((BlueprintBuff)n.ById[order]).Stacking = StackingType.Summ;
    }

    // One plan (its JSON text) played to its end. fault names one deliberate defect for the readers to refuse, or is empty.
    public static string PlayOrderPlan(Assembly product, string text, string fault)
    {
        CockatriceStart(product); orderFault = fault ?? ""; reported.Clear(); CockatriceStubs.Faults.Clear(); swordLog.Clear(); field.Clear(); const string owner = "kmc.test.cavalier.orderworld"; var plan = JObject.Parse(text);
        OrderStubs.TurnBased = OrderStubs.Fighting = false; OrderStubs.Current = null; OrderStubs.Hands.Clear(); OrderStubs.Party.Clear(); OrderStubs.Kits.Clear(); OrderStubs.Bodies.Clear(); Ground.Clear(); ridden = ridingIt = null;
        Type service = K("KingmakerMountedCombat.Integration.CavalierChallengeService"), patches = K("KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods"), liege = K("KingmakerMountedCombat.Integration.CavalierLionLiege"), cockatrice = K("KingmakerMountedCombat.Integration.CavalierCockatrice");
        var harmony = HarmonyInstance.Create(owner); FieldInfo instance = typeof(Game).GetField("s_Instance", F); BlueprintBuff mark = null;
        Action<MethodBase, Type, string> stub = (method, from, name) => { if (method == null) throw new MissingMethodException(name); try { harmony.Patch(method, new HarmonyMethod(from.GetMethod(name, F)), null, null); } catch (Exception error) { throw new InvalidOperationException("stub " + name + " of " + method.DeclaringType.Name + "." + method.Name, error); } };
        Action<MethodBase, string> old = (method, name) => stub(method, typeof(CockatriceStubs), name), own = (method, name) => stub(method, typeof(OrderStubs), name);
        Action<MethodBase> calls = caller => { if (caller == null) throw new MissingMethodException("caller"); try { harmony.Patch(caller, null, null, new HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("OrderCalls", F))); } catch (Exception error) { throw new InvalidOperationException("calls in " + caller.DeclaringType.Name + "." + caller.Name, error); } };
        old(typeof(Game).GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), "Skip");
        object held = instance.GetValue(null), liegeSeam = liege.GetField("MountOf", F).GetValue(null), cockatriceSeam = cockatrice.GetField("MountOf", F).GetValue(null);
        try
        {
            var game = cockatriceGame = (Game)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Game)); SetMember(game, "Rulebook", new Rulebook()); var player = (Player)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Player));
            CavalierChassisProbe.Put(player, typeof(GameDifficulty), System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(GameDifficulty))); object state = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Game).GetField("State", F).FieldType);
            SetMember(state, "PlayerState", player); SetMember(state, "Units", new EntityPool<UnitEntityData>()); SetMember(game, "State", state); SetMember(game, "TimeController", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(TimeController)));
            instance.SetValue(null, game); SetMember(game, "CombatEngagementController", new UnitCombatEngagementController()); SetMember(game, "ProjectileController", new Kingmaker.Controllers.Projectiles.ProjectileController());
            SetMember(game, "HandsEquipmentController", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.Controllers.Units.UnitHandEquipmentController))); SetMember(game, "TurnBasedCombatController", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(CombatController)));
            SetMember(game.TurnBasedCombatController, "WaitingForUI", new CountingGuard()); CockatriceStubs.Root = New<BlueprintRoot>("BlueprintRoot");

            Type entity = typeof(UnitEntityData), difficulty = typeof(GameDifficulty), facts = typeof(Fact), hands = typeof(Kingmaker.Controllers.Units.UnitHandEquipmentController);
            foreach (MethodInfo log in Type.GetType("UberDebug, Assembly-CSharp-firstpass", true).GetMethods(BindingFlags.Static | BindingFlags.Public).Where(m => m.ReturnType == typeof(void))) old(log, log.GetParameters().Any(p => p.Name == "ex") ? "Fault" : "Skip");
            old(Native(typeof(Game), "get_BlueprintRoot"), "RootOf"); old(Native(typeof(RuleCheckTargetFlatFooted), "OnTrigger"), "Skip"); old(typeof(UnitPartConcealment).GetMethods(F).Single(m => m.Name == "Calculate"), "Concealed"); old(Native(typeof(UnitCombatState), "get_IsFlanked"), "False");
            old(Native(difficulty, "get_CritsOnParty"), "Crits"); old(Native(difficulty, "get_StatsAdjustmentsType"), "Adjust"); old(Native(difficulty, "get_TrueDeath"), "True"); old(Native(typeof(UnitEntityView), "get_IsGetUp"), "False"); old(Native(typeof(UnitEntityView), "HandleDamage"), "Skip");
            old(Native(entity, "get_IsPlayerFaction"), "False"); old(Native(typeof(UnitDescriptor), "get_IsPlayerFaction"), "False"); old(Native(entity, "get_IsPlayersEnemy"), "False"); old(typeof(UnitDescriptor).GetMethod("ToString"), "Words"); old(typeof(UnitCommand).GetMethod("ToString"), "Words"); old(typeof(TargetWrapper).GetMethod("ToString"), "Words");
            own(Native(entity, "IsEnemy"), "Hostile"); own(Native(entity, "IsAlly"), "Friendly"); stub(Native(entity, "get_HasMotionThisTick"), typeof(Ground), "Motion"); old(Native(typeof(EntityDataBase), "get_IsInGame"), "True"); old(typeof(EntityDataBase).GetProperty("IsVisibleForPlayer", F).DeclaringType.GetProperty("IsVisibleForPlayer").GetGetMethod(true), "True"); own(Native(entity, "GetFirstWeapon"), "Weapon"); own(Native(typeof(UnitEntityView), "get_Corpulence"), "Body"); own(Native(typeof(UnitEngagementExtension), "IsEngage"), "Engages"); own(Native(typeof(Kingmaker.Designers.GameHelper), "IsUnitInRange"), "Near");
            old(entity.GetMethod("HasLOS", F, null, new[] { entity }, null), "True"); old(Native(typeof(UnitState), "get_CanAct"), "Acts"); own(Native(typeof(UnitState), "UpdateStatusEffect"), "Marked"); old(Native(typeof(UnitState), "get_IsHelpless"), "False"); old(typeof(UnitGroupMemory).GetMethod("Contains", new[] { entity }), "True"); old(Native(entity, "get_Memory"), "MemoryOf");
            old(Native(typeof(UnitCombatEngagementController), "TickUnit"), "Skip"); old(Native(entity, "get_AreHandsBusyWithAnimation"), "False"); old(Native(typeof(Game), "get_IsPaused"), "False"); old(Native(typeof(UnitCommand), "get_IsUnitEnoughClose"), "True"); old(Native(typeof(UnitCommand), "TurnToTarget"), "Skip"); old(Native(typeof(UnitAttackOfOpportunity), "OnRun"), "Skip");
            old(Native(typeof(Kingmaker.Controllers.Units.UnitStealthExtension), "InStealthFor"), "False"); old(Native(entity, "CanAttack"), "True"); old(Native(entity, "UpdateGroup"), "Skip"); old(Native(typeof(UnitEntityView), "HideOffWeapon"), "Skip"); old(Native(hands, "IsUpdateScheduledFor"), "False"); own(Native(typeof(ItemEntityWeapon), "get_HoldInTwoHands"), "Two"); own(Native(typeof(RuleCalculateBaseCMB), "OnTrigger"), "AsAttack"); own(Native(typeof(RuleAttackRoll), "OnTrigger"), "Bonus");
            own(Native(typeof(CombatController), "IsInTurnBasedCombat"), "Mode"); own(Native(typeof(CombatController), "get_CurrentUnit"), "Turn"); own(Native(typeof(CombatController), "get_TurnStartTime"), "Start"); stub(typeof(Fact).GetMethod("get_Name", F), typeof(CavalierChassisProbe), "SixthFactName");
            old(Native(typeof(UnitEngagementExtension), "GetThreatHand"), "Threat"); old(Native(typeof(BlueprintAbility), "get_IsFullRoundAction"), "False"); stub(Native(typeof(UnitCombatState), "ShouldAttackOnDisengage"), typeof(Ground), "Leaves");

            orderCalls.Clear(); Action<string, Type, string> call = (from, type, to) => orderCalls[from] = type.GetMethod(to, F);
            call("Fact.InitializeLogicInternal", typeof(CockatriceStubs), "Components"); call("Fact.Dispose", typeof(CockatriceStubs), "Disposed"); call("ModifiableValueArmorClass.SelectMissReason", typeof(CockatriceStubs), "Missed"); call("UnitCommand.TickApproaching", typeof(CockatriceStubs), "NoApproach"); call("Buff.SpawnParticleEffect", typeof(CockatriceStubs), "NoParticles");
            call("ModifiableValue.AddModifier", typeof(OrderStubs), "Named"); call("Dice.D", typeof(OrderStubs), "Formula"); call("ActionList.Run", typeof(CavalierChassisProbe), "RunActions"); call("ConditionsChecker.Check", typeof(CavalierChassisProbe), "HoldsAll"); call("RuleSkillCheck..ctor", typeof(CavalierChassisProbe), "Checked"); call("HitPlayer.PlayDamageHit", typeof(CavalierChassisProbe), "NoHit");
            foreach (MethodBase caller in new MethodBase[] { facts.GetConstructor(F & ~BindingFlags.Static, null, new[] { typeof(BlueprintFact), facts }, null), typeof(FactCollection).GetMethod("RemoveFact", F, null, new[] { facts }, null), typeof(FactCollection).GetMethod("RemoveFact", F, null, new[] { typeof(BlueprintFact) }, null), Native(typeof(RuleAttackRoll), "OnTrigger"),
                Native(typeof(Kingmaker.Controllers.Units.UnitActionController), "TickCommand"), Native(typeof(Buff), "Activate"), Native(typeof(ModifiableValueArmorClass), "UpdateInternalModifiers"), Native(typeof(ModifiableValueInitiative), "UpdateInternalModifiers"), Native(typeof(ModifiableValueHitPoints), "UpdateInternalModifiers"), Native(typeof(AddStatBonus), "OnTurnOn"), Native(typeof(AddContextStatBonus), "OnTurnOn"),
                Native(typeof(RuleRollDice), "Roll"), Native(typeof(RuleRollD20), "Roll"), typeof(RuleCalculateDamage).GetMethod("Roll", F), Native(typeof(RuleDealDamage), "OnTrigger"), typeof(ContextActionSavingThrow).GetMethod("RunAction", F), typeof(AbilityEffectRunAction).GetMethod("Apply", F), typeof(ContextActionConditionalSaved).GetMethod("RunAction", F), typeof(Conditional).GetMethod("RunAction", F), typeof(SavingThrowBonusAgainstDescriptor).GetMethod("OnEventAboutToTrigger", F) }) calls(caller);
            foreach (MethodBase caller in K("KingmakerMountedCombat.Integration.CavalierClassService").Assembly.GetTypes().Where(t => t.FullName.StartsWith("KingmakerMountedCombat.Integration.Cavalier") && typeof(BlueprintComponent).IsAssignableFrom(t)).SelectMany(t => t.GetMethods(F | BindingFlags.DeclaredOnly)).Where(m => m.GetMethodBody() != null && !m.IsGenericMethodDefinition)
                .Where(m => Adds(m)).Concat(new[] { (MethodBase)Native(typeof(AddStatBonus), "OnTurnOn") })) calls(caller);
            // The product's own patches, registered as production installs them.
            Func<string, HarmonyMethod> hook = name => (HarmonyMethod)K("KingmakerMountedCombat.Integration.MountedPatchController").GetMethod("Registration", F).Invoke(null, new object[] { patches.GetMethod(name, F) });
            harmony.Patch(Native(typeof(RuleAttackRoll), "OnTrigger"), null, null, hook("MountedCombatDefenseTranspiler")); harmony.Patch(Native(typeof(RuleAttackRoll), "OnTrigger"), null, null, hook("CavalierRollTranspiler")); harmony.Patch(Native(typeof(RuleCalculateDamage), "OnTrigger"), null, null, hook("CavalierCalculationTranspiler"));
            foreach (var method in new[] { typeof(ContextActionSavingThrow).GetMethod("RunAction", F), typeof(AbilityEffectRunAction).GetMethod("Apply", F) }) harmony.Patch(method, null, null, hook("SaveActionsTranspiler"));
            harmony.Patch(typeof(Demoralize).GetMethod("RunAction", F), null, new HarmonyMethod(patches.GetMethod("CavalierDemoralizePostfix", F)), new HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("OrderCalls", F)));
            harmony.Patch(typeof(UnitCombatEngagementController).GetMethod("ForceAttackOfOpportunity", F), new HarmonyMethod(patches.GetMethod("CavalierForcedOpportunityPrefix", F)), null, null);
            harmony.Patch(typeof(UnitCombatEngagementController).GetMethod("Tick", F), new HarmonyMethod(patches.GetMethod("EngagementTickPrefix", F)), new HarmonyMethod(patches.GetMethod("EngagementTickPostfix", F)), null);
            harmony.Patch(typeof(UnitCommand).GetMethod("Start", F), new HarmonyMethod(patches.GetMethod("CommandStartPrefix", F)), null, null);
            harmony.Patch(K("KingmakerMountedCombat.Integration.CavalierLionCourage").GetMethod("OnEventAboutToTrigger", new[] { typeof(RuleRollD20) }), new HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("Silent", F)), null, null); silent = null;
            SixthStart(game, harmony, calls, hook);
            var blade = SwordWeapon(false); Field(CockatriceStubs.Hand, "m_Item", blade); Field(CockatriceStubs.Hand, "m_Active", true);

            cockatriceNatives = NativeLibrary(); cockatriceGraph = Register(cockatriceNatives.ById, cockatriceNatives.All); NativeEffects(cockatriceNatives); Traits(); SixthEffects(cockatriceNatives); SixthService(cockatriceNatives); mark = (BlueprintBuff)Get(cockatriceGraph, "ChallengeMark");
            K("KingmakerMountedCombat.Diagnostics.CavalierPlanTrace").GetField("NameOf", F).SetValue(null, (Func<BlueprintScriptableObject, string>)(asset => { string name; return names.TryGetValue(asset, out name) ? name : "unnamed"; }));
            K("KingmakerMountedCombat.Integration.CavalierCombatLog").GetField("Write", F).SetValue(null, (Action<string>)(line => swordLog.Add(line))); K("KingmakerMountedCombat.Integration.CavalierCombatLog").GetField("Read", F).SetValue(null, (Func<Kingmaker.Localization.LocalizedString, string>)(words => "{0}"));
            var session = new object(); var reader = typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(cockatriceGraph.GetType()).Invoke(null, new[] { cockatriceGraph });
            Invoke(service, "Start", new object[] { new Action<string>(reported.Add), reader, new Func<object>(() => session), new Func<IEnumerable<UnitEntityData>>(() => field), new Action<Buff>(b => b.Remove()) });
            Func<UnitEntityData, UnitEntityData> mountOf = unit => ReferenceEquals(unit, ridingIt) ? ridden : null; liege.GetField("MountOf", F).SetValue(null, mountOf); cockatrice.GetField("MountOf", F).SetValue(null, mountOf);
            return new OrderPlay(plan, cockatriceNatives, game).Play().ToString(Newtonsoft.Json.Formatting.None);
        }
        finally
        {
            foreach (var unit in field.ToArray()) foreach (var fact in unit.Descriptor.Progression.Features.RawFacts.Concat(unit.Descriptor.Buffs.RawFacts).ToArray()) if (fact.Active) fact.Deactivate();
            field.Clear(); SixthStop(); liege.GetField("MountOf", F).SetValue(null, liegeSeam); cockatrice.GetField("MountOf", F).SetValue(null, cockatriceSeam); Invoke(K("KingmakerMountedCombat.Integration.CavalierOpportunity"), "Clear"); if (mark != null) Invoke(service, "Stop", mark);
            harmony.UnpatchAll(owner); instance.SetValue(null, held); orderFault = "";
        }
    }
    public static void NoHit(RuleDealDamage damage) { }
    static readonly MethodInfo addsByComponent = typeof(ModifiableValue).GetMethod("AddModifier", new[] { typeof(int), typeof(GameLogicComponent), typeof(ModifierDescriptor) });
    // Whether a product method calls the native AddModifier overload that reads the component's engine name.
    static bool Adds(MethodInfo method)
    {
        byte[] body = method.GetMethodBody().GetILAsByteArray();
        for (int i = 0; i + 4 < body.Length; i++) if (body[i] == 0x28 || body[i] == 0x6F) { try { if (Equals(method.Module.ResolveMethod(BitConverter.ToInt32(body, i + 1)), addsByComponent)) return true; } catch (Exception) { } }
        return false;
    }
}
