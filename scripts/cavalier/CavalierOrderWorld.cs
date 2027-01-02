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
using Vector3 = UnityEngine.Vector3;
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

        // The engine's random number: the middle face, or a seeded one. Same shape as the native method, its counted-down argument included.
        public static int Die(int rolls, DiceType dice) { int sum = 0; while (rolls-- > 0) sum += Chance == null ? dice.Sides() / 2 : Chance.Next(1, dice.Sides() + 1); return sum; }
        // With a seed every die nobody declared falls as it may, so that no plan rests on the middle face.
        public static Random Chance;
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
        public static bool Mode(ref bool __result) { __result = TurnBased && Fighting; return false; }
        public static bool Turn(ref UnitEntityData __result) { __result = Current; return false; }
        // OWN exercises a healthy, seated pair throughout the encounter. The fixture has no live coordinator.
        public static bool OwnTimer(UnitEntityData current, UnitEntityData actor, ref bool __result)
        {
            __result = ReferenceEquals(current, actor) || (current != null && actor != null &&
                ReferenceEquals(current, ridingIt) && ReferenceEquals(actor, ridden));
            return false;
        }
        public static bool Start(ref TimeSpan __result) { __result = TurnStart; return false; }
        public static bool Hostile(UnitEntityData __instance, UnitEntityData unit, ref bool __result) { __result = Party.Contains(__instance) != Party.Contains(unit); return false; }
        // Who sees nobody now; everybody else sees everybody.
        public static readonly HashSet<UnitEntityData> Unseeing = new HashSet<UnitEntityData>();
        public static bool Looks(UnitEntityData __instance, ref bool __result) { __result = !Unseeing.Contains(__instance); return false; }
        // What the engine's own walk step asks of the game: the lane, the mount, a ready actor, the ground order, and whether an order still runs.
        public static UnitEntityData Mount; public static UnityEngine.Vector3? Goal; public static UnityEngine.Vector3 Along = new UnityEngine.Vector3(0f, 0f, 1f); public static int GroundOrders; public static readonly HashSet<object> Busy = new HashSet<object>(); public static readonly List<UnitEntityData> Walkers = new List<UnitEntityData>();
        public static bool LanePoint(float distance, ref UnityEngine.Vector3 __result) { __result = new UnityEngine.Vector3(Along.x * distance, 0f, Along.z * distance); return false; }
        // The walking surface. On the slope it rises by half a metre for each along the lane; an order to a point above or below it goes to the surface's
        // nearest point in space, as the game's path search takes it.
        public static float Slope;
        static float Way(UnityEngine.Vector3 p) { return p.x * Along.x + p.z * Along.z; }
        public static bool Height(UnityEngine.Vector3 point, ref UnityEngine.Vector3 __result) { __result = new UnityEngine.Vector3(point.x, Way(point) * Slope, point.z); return false; }
        static UnityEngine.Vector3 OnGround(UnityEngine.Vector3 p) { float shift = (p.y - Way(p) * Slope) * Slope / (1f + Slope * Slope); return new UnityEngine.Vector3(p.x + Along.x * shift, 0f, p.z + Along.z * shift); }
        public static bool MountFor(ref UnitEntityData __result) { __result = Mount; return false; }
        public static bool AtOnce(ref IEnumerator __result) { __result = new object[0].GetEnumerator(); return false; }
        public static bool Ordered(UnityEngine.Vector3 __0) { Goal = OnGround(__0); GroundOrders++; foreach (var unit in Walkers) Busy.Add(unit.Commands); return false; }
        // An order of this world is the unit's own, though none ever stands in its native slot.
        public static bool OwnOrder(UnitCommand command, ref bool __result) { if (!(command is UnitAttack)) return true; __result = true; return false; }
        // A defect: an attack of opportunity in a third unit's turn never comes to the redirect.
        public static bool Unheard(UnitEntityData attacker, UnitCommand command, ref RuleAttackWithWeapon __result) { if (!TurnBased || !(command is UnitAttackOfOpportunity) || ReferenceEquals(Current, attacker)) return true; __result = null; return false; }
        // Two defects of the product's payment for a redirect: it is free, or a debt that stands is forgotten.
        public static bool Unasked(ref bool __result) { if (orderFault != "liege-free") return true; __result = true; return false; }
        public static void Forgotten(UnitEntityData unit) { if (orderFault == "liege-forgets") foreach (var debt in unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(b => names[b.Blueprint] == "MountedCombatOwedBuff").ToArray()) unit.Descriptor.Buffs.RemoveFact(debt); }
        public static bool NoneLeft(UnitCommands __instance, ref bool __result) { if (!Busy.Contains(__instance)) return true; __result = false; return false; }
        public static bool Friendly(UnitEntityData __instance, UnitEntityData unit, ref bool __result) { __result = Party.Contains(__instance) == Party.Contains(unit); return false; }
        public static bool Ours(UnitDescriptor __instance, ref bool __result) { __result = false; return false; }
        public static bool Body(UnitEntityView __instance, ref float __result) { __result = Bodies[__instance]; return false; }
        public static bool Weapon(UnitEntityData __instance, ref ItemEntityWeapon __result) { __result = Hands[__instance]; return false; }
        public static bool Engages(UnitEntityData unit, UnitEntityData enemy, ref bool __result)
        {
            __result = Hands.ContainsKey(unit) && unit.Descriptor.State.IsConscious && !Archery.Shoots(unit) && Ground.Apart(unit, enemy) < Ground.Reach(unit, enemy); return false;
        }
        public static bool Near(UnitEntityData unit, UnityEngine.Vector3 point, float radius, ref bool __result) { __result = orderFault == "share-far" || Ground.Sees(point, unit.Position) && Ground.Apart(unit.Position, point) <= radius + Bodies[unit.View]; return false; }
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
        // The same mod works out the armor class and the attack bonus of every roll before the roll's own body, and leaves both in it: a certain miss, which
        // native leaves at zero, keeps them, and for any other roll the body works them out once more. The variant "bonus-once" has the first alone.
        public static bool Bonus(RuleAttackRoll __instance)
        {
            if (orderFault == "bonus-once" && !__instance.AutoMiss) return true;
            var armor = Rulebook.Trigger(new RuleCalculateAC(__instance.Initiator, __instance.Target, __instance.AttackType)); SetMember(__instance, "ACRule", armor); SetMember(__instance, "TargetAC", armor.TargetAC);
            SetMember(__instance, "IsTargetFlatFooted", armor.IsTargetFlatFooted); var rule = Rulebook.Trigger(new RuleCalculateAttackBonus(__instance.Initiator, __instance.Target, __instance.Weapon, __instance.AttackBonusPenalty)); SetMember(__instance, "AttackBonusRule", rule); SetMember(__instance, "AttackBonus", rule.Result);
            if (Archery.On && !__instance.AutoMiss) EarlyRules.Add(new KeyValuePair<RuleAttackRoll, RuleCalculateAttackBonus>(__instance, rule)); return true;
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
    static string orderFault = "", unseenAt = "";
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
        public Func<int> Level; readonly Fact Effect = Effective();
        static Fact Effective() { var print = New<BlueprintBuff>("CavalierBannerEffectBuff"); var effect = (Buff)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Buff)); CavalierChassisProbe.Put(effect, "Blueprint", print); return effect; }
        int Rule(string name) { return (int)Invoke(K("KingmakerMountedCombat.Domain.CavalierBannerRules"), name, Level()); }
        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            var kind = evt.Reason == null || evt.Reason.Context == null ? SpellDescriptor.None : evt.Reason.Context.SpellDescriptor; if (!OrderStubs.Party.Contains(evt.Initiator) || (kind & SpellDescriptor.Fear) == 0 || Rule("FearBonus") == 0) return;
            evt.AddTemporaryModifier(evt.Initiator.Stats.SaveWill.AddModifier(Rule("FearBonus"), Effect, "banner", ModifierDescriptor.Morale));
        }
        public void OnEventDidTrigger(RuleSavingThrow evt) { }
        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (evt.RuleAttackWithWeapon == null || !evt.RuleAttackWithWeapon.IsCharge || !OrderStubs.Party.Contains(evt.Initiator) || Rule("ChargeBonus") == 0 || orderFault == "banner-lost") return;
            evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalAttackBonus.AddModifier(Rule("ChargeBonus"), Effect, "banner", ModifierDescriptor.Morale));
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
        object trace; int frame = 500, level, fights; UnitAttack delivering; string holding;

        readonly bool minimalOwner;
        public OrderPlay(JObject plan, Natives natives, Game game, bool minimalOwner)
        {
            this.minimalOwner = minimalOwner;
            this.plan = plan; this.natives = natives; this.game = game;
            foreach (string name in new[] { "rider", "second" }.Where(n => plan["actors"][n] != null)) { int at = (int)plan["actors"][name]["level"]; if (Stranger(name)) { Enrol(name, at); continue; } Add(name, 0.5f, name == "rider" ? 0f : -5f, at); Add(name + "Mount", 0.9f, name == "rider" ? 0f : -6f, 0); units[name + "Mount"].Stats.Strength.BaseValue = 18; Breed(name, plan["actors"][name]); Grow(name, 0, 1); Rest(name); foreach (var trait in new[] { anatomist, birthmark }) units[name].Descriptor.Progression.Features.AddFeature(trait); Grow(name, 1, at); }
            Add("owner", 0.5f, -7f, 1); Add("ownerMount", 0.9f, -8f, 0); Add("main", 0.5f, -9f, 0);
            // The units as the first native records name them: the hires and the foundation's owner, his horse, and the pregenerated fighter.
            foreach (string name in new[] { "rider", "second", "owner" }.Where(units.ContainsKey)) units[name].Descriptor.Blueprint.AssetGuid = "baaff53a675a84f4983f1e2113b24552"; units["ownerMount"].Descriptor.Blueprint.AssetGuid = "4016c7db400ab721ff125aef9e65e202"; units["main"].Descriptor.Blueprint.AssetGuid = "b5625271e8820de42ae05f1e5d05ec9b"; level = (int)plan["actors"]["rider"]["level"]; meddler.Rider = units["rider"]; silent = orderFault == "first-no-reroll" ? units["rider"] : null;
            if (plan["actors"]["second"] != null) units["second"].Descriptor.Alignment.Initialize(Alignment.LawfulGood);
        }
        // The Call of the Wild comparison's second actor is an ordinary Ranger: a pair of its own and nothing of the Cavalier.
        bool Stranger(string name) { var spec = plan["actors"][name]; return spec != null && (string)spec["class"] == "Ranger"; }
        void Enrol(string name, int at)
        {
            Add(name, 0.5f, -5f, 0); Add(name + "Mount", 0.9f, -6f, 0); units[name + "Mount"].Stats.Strength.BaseValue = 18; Breed(name, plan["actors"][name]);
            var d = units[name].Descriptor; SetMember(d.Progression, "CharacterLevel", at); d.Stats.BaseAttackBonus.BaseValue = at; OrderStubs.Hands[units[name]].Blueprint.AssetGuid = "offline-ranger";
        }
        BlueprintScriptableObject Print(JToken key)
        {
            string id = (string)key; if (id.Contains(".") || id.Length != 32) id = (string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", id);
            BlueprintScriptableObject found; if (!natives.ById.TryGetValue(id, out found)) throw new InvalidOperationException("The offline library has no " + key); return found;
        }
        void Add(string name, float body, float x, int cavalier, int number = 0)
        {
            string id = minimalOwner && name == "owner" ? "377f3bb9-e8c9-4631-906e-0623822b06a7" :
                minimalOwner && name == "ownerMount" ? "4d5ec21a-2c23-40ea-86cf-ab0509a26582" :
                "00000000-0000-4000-8000-" + (number == 0 ? units.Count + 1 : number).ToString("d12");
            var d = Unit(natives.Human, false, cavalier > 0 ? (BlueprintCharacterClass)Get(cockatriceGraph, "Class") : null, cavalier); var unit = Entity(d, id); d.Progression.Features.RawFacts.Clear();
            CavalierChassisProbe.Put(d, typeof(BuffCollection), new BuffCollection(d)); CavalierChassisProbe.Put(d, typeof(UnitState), new UnitState(d)); CavalierChassisProbe.Put(d, typeof(CharacterStats), new CharacterStats(d)); CavalierChassisProbe.Put(d, typeof(UnitPartsManager), new UnitPartsManager(d));
            CavalierChassisProbe.Put(d, typeof(AbilityCollection), new AbilityCollection(d)); CavalierChassisProbe.Put(d, typeof(UnitAbilityResourceCollection), new UnitAbilityResourceCollection(d)); var faction = New<BlueprintFaction>("Faction"); faction.IsDirectlyControllable = !name.StartsWith("t-"); CavalierChassisProbe.Put(d, typeof(BlueprintFaction), faction); CavalierChassisProbe.Field(d, "UISettings", Blank(typeof(UnitDescriptor).GetField("UISettings", F).FieldType)); var kind = New<BlueprintUnit>("Unit"); kind.AssetGuid = new string('0', 32); kind.Size = Size.Medium; SetMember(d, "Blueprint", kind);
            CavalierChassisProbe.Put(d, typeof(ActivatableAbilityCollection), new ActivatableAbilityCollection(d)); var alignment = new UnitAlignment(d); alignment.Initialize(Alignment.LawfulGood); CavalierChassisProbe.Put(d, typeof(UnitAlignment), alignment); SetMember(d.Progression, "CharacterLevel", Math.Max(1, cavalier));
            var s = d.Stats; foreach (var stat in s.Attributes) stat.BaseValue = 10; s.Strength.BaseValue = 18; s.Dexterity.BaseValue = 14; s.Charisma.BaseValue = 14; s.HitPoints.BaseValue = 400; s.BaseAttackBonus.BaseValue = Math.Max(1, cavalier); s.Reach.BaseValue = 5; s.Speed.BaseValue = body > 0.8f ? 50 : 30; s.SkillPersuasion.BaseValue = Math.Max(1, cavalier);
            CavalierChassisProbe.Put(unit, typeof(UnitCombatState), new UnitCombatState(unit)); CavalierChassisProbe.Put(unit, typeof(UnitCommands), new UnitCommands(unit)); unit.CombatState.AttackOfOpportunityCount = 1;
            var view = (UnitEntityView)NewNative(typeof(UnitEntityView), null); OrderStubs.Bodies[view] = body; typeof(EntityDataBase).GetProperty("View", F).GetSetMethod(true).Invoke(unit, new object[] { view });
            units.Add(name, unit); field.Add(unit); game.State.Units.All.Add(unit); Place(unit, x); OrderStubs.Hands[unit] = name == "main" ? Rapier() : Make("StandardLongsword", 19);
            if (!name.StartsWith("t-")) Recruit(unit);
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
            foreach (var pair in new[] { new { at = 1, key = "Challenge.Feature" }, new { at = 3, key = "Charge.Feature" }, new { at = 11, key = "MightyCharge.Feature" }, new { at = 12, key = "DemandingChallenge.Feature" }, new { at = 20, key = Capstone(name) } })
                if (pair.at >= from && pair.at <= to) features.AddFeature((BlueprintFeature)Print(pair.key));
            foreach (var entry in CockatriceEntries(cockatriceGraph, order).Where(e => e.Level >= from && e.Level <= to)) foreach (var feature in entry.Features.OfType<BlueprintFeature>().Where(f => !(f is BlueprintFeatureSelection))) features.AddFeature(feature);
            if (Chose(name, from, to, "a7d2e94c")) features.AddFeature(cockatriceNatives.MountedFeats[0]);
            foreach (var chosen in (plan["actors"][name]["choices"] as JObject ?? new JObject()).Properties().Where(p => int.Parse(p.Name) >= from && int.Parse(p.Name) <= to).SelectMany(p => ((JObject)p.Value).Properties()).Where(p => ((string)p.Value).StartsWith("Order.Sword.Honor"))) features.AddFeature((BlueprintFeature)Print(chosen.Value));
            Teach(name, from, to);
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
        UnitCommand OrderOf(RuleAttackWithWeapon attack) { return delivering != null && ReferenceEquals(delivering.LastAttackRule, attack) ? delivering : null; }
        void ArmOrder(string by, string at, Func<UnitCommand> current) { traceType.GetMethod("ArmAttack", F).Invoke(trace, new object[] { units[by], units[at], current }); }
        int PlanAttacks { get { return (int)traceType.GetProperty("PlanAttacks", F).GetValue(trace, null); } }

        // Exercise the native reaction path while a real-time action waits, and again while the
        // pair's command is running. The attack must execute naturally without ending that wait.
        void InterveningReaction(string step, string timing)
        {
            if (step != "strike-e" || !orderFault.StartsWith("reaction-" + timing + "-")) return;
            var rider = units["rider"]; string target = orderFault.EndsWith("-same") ? "t-e" : "t-d";
            var foe = units[target]; int from = Events.Count;
            if (!rider.IsEngage(foe))
            {
                var near = rider.Position; near.z += Ground.Reach(rider, foe) - 0.3f;
                Put(target, near); Frame();
            }
            if (!rider.CombatState.AttackOfOpportunity(foe, false)) throw new InvalidOperationException("intervening opportunity was refused");
            Pass(0.4);
            if (PlanAttacks != 0 || Events.Skip(from).Count(e => (string)e["k"] == "attack" && (bool)e["opportunity"] && (string)e["by"] == "rider" && (string)e["to"] == target) != 1)
                throw new InvalidOperationException("an incidental reaction failed to act independently");
        }
        bool Riding { get { return ReferenceEquals(ridingIt, units["rider"]); } }

        // BaseUnitCombatController.ShouldTickOnUnit skips exploration. Reproduce this
        // in charge-tb alone so the other plans keep their existing test worlds.
        bool Ticks(UnitCombatState state) { return !OrderStubs.TurnBased && (state.IsInCombat || (string)plan["name"] != "charge-tb"); }

        // The world's clock: cooldowns, reactions, buffs, and the native engagement and action ticks in which opportunity attacks are delivered.
        void Pass(double seconds, Func<bool> automation = null)
        {
            int steps = Math.Max(1, (int)Math.Round(seconds / 0.1)); double each = seconds / steps;
            for (int i = 0; i < steps; i++)
            {
                frame += 6; if (!OrderStubs.TurnBased || !OrderStubs.Fighting) game.Player.GameTime += TimeSpan.FromSeconds(each); Archery.Tick(frame, each);
                if (flame != null) flame.Spoil();
                foreach (var name in units.Keys.Where(n => !gone.Contains(n)).ToArray())
                {
                    var unit = units[name]; var state = unit.CombatState; var c = state.Cooldown;
                    // Until its initiative comes a unit only waits: nothing else of it runs (native UnitCombatCooldownsController).
                    bool ticking = Ticks(state);
                    if (ticking && c.Initiative > 0f) c.Initiative = Math.Max(0f, c.Initiative - (float)each);
                    else if (ticking) { c.StandardAction = Math.Max(0f, c.StandardAction - (float)each); c.MoveAction = Math.Max(0f, c.MoveAction - (float)each); c.SwiftAction = Math.Max(0f, c.SwiftAction - (float)each); c.AttackOfOpportunity = Math.Max(0f, c.AttackOfOpportunity - (float)each); if (c.AttackOfOpportunity <= 0f) { state.AttackOfOpportunityCount = unit.Stats.AttackOfOpportunityCount.ModifiedValue; state.DisengageAttackTargets.Clear(); } }
                    unit.Descriptor.Buffs.Tick(); FlameWorld.Fall(unit); Rise(unit); Lie(unit);
                }
                // One update of the host (CompositionRoot.Update): the game has moved and acted, the plan engine goes on, then the product looks at who
                // walks. What the engine records at the end of a step it records before that look ("product-first" is the other order).
                bool late = automation != null && orderFault != "product-first"; if (!late) FlameWorld.Follow();
                if (OrderStubs.Fighting) { Frame(); Bite(); Hold(); }
                bool more = automation == null || automation(); traceType.GetMethod("Flush", F).Invoke(trace, null);
                if (late) { if (more) FlameWorld.Follow(); else owed = true; }
            }
        }
        // Ready for a native order in real time: the action free, as the engine waits for it.
        void Ready(string name, bool swift, bool full)
        {
            if (OrderStubs.TurnBased) return;
            var state = units[name].CombatState;
            for (var c = state.Cooldown; c.Initiative > 0f || (swift ? c.SwiftAction : c.StandardAction) > 0f || full && c.MoveAction > 0f; )
            {
                if (!Ticks(state)) throw new InvalidOperationException("No cooldown ticks outside combat for " + name);
                Pass(0.1);
            }
        }
        bool substituted;
        void Frame()
        {
            var live = units.Where(u => !gone.Contains(u.Key) && u.Value.Descriptor.State.IsConscious).Select(u => u.Value).ToArray();
            foreach (var unit in live) foreach (var other in live) if (OrderStubs.Party.Contains(unit) != OrderStubs.Party.Contains(other)) { if (unit.IsEngage(other)) unit.CombatState.Engage(other); else if (unit.CombatState.IsEngage(other)) unit.CombatState.Disengage(other); }
            game.CombatEngagementController.Tick();
            if (!substituted && (orderFault == "request-suppressed" || orderFault == "request-replaced"))
            {
                // The request at crit-ally is for the same ally and foe as this incidental
                // reaction. Only the exact command native issued on that request may be forced.
                var ask = Events.FirstOrDefault(e => (string)e["step"] == "crit-ally" && (string)e["k"] == "request" && (string)e["unit"] == "owner");
                if (ask != null)
                {
                    var owner = units["owner"]; var foe = units["t-foe"];
                    if (orderFault == "request-suppressed")
                    {
                        if ((bool)ask["accepted"] || !owner.CombatState.AttackOfOpportunity(foe, false)) throw new InvalidOperationException("missing incidental answer after suppression");
                    }
                    else
                    {
                        if ((int?)ask["command"] != Id(owner.Commands.Free)) throw new InvalidOperationException("missing accepted request to replace");
                        owner.Commands.Run(new UnitAttackOfOpportunity(foe));
                    }
                    substituted = true;
                }
            }
            foreach (var unit in live) InvokeOn(actions, "TickOnUnit", unit);
        }
        void Fight(bool on)
        {
            if (OrderStubs.Fighting == on) return; if (!on) Archery.Ended();
            OrderStubs.Fighting = on; if (on) OrderStubs.TurnStart = game.Player.GameTime; else SetMember(game.Player, "IsInCombat", false);
            foreach (var unit in units.Where(u => !gone.Contains(u.Key)).Select(u => u.Value)) { typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(unit.CombatState, on); unit.CombatState.Prepared = false; if (on) EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitJoinCombat(unit)); else EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitLeaveCombat(unit)); }
            SetMember(game.Player, "IsInCombat", on); EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(on));
            if (on) { FlameWorld.Initiative(units.Where(u => !gone.Contains(u.Key)).Select(u => u.Value)); Late(); }
            else foreach (var unit in units.Values)
            {
                unit.CombatState.Prepared = false;
                // Offline reproduction of the native turn end in charge-tb-01: keep the
                // rider's paid Standard and carry spent Move and Swift into exploration.
                var c = unit.CombatState.Cooldown;
                if ((string)plan["name"] == "charge-tb" && OrderStubs.TurnBased && unit == units["rider"] && gone.Contains("t-first") && !gone.Contains("t-last"))
                {
                    c.MoveAction = 3f;
                    c.SwiftAction = 6f;
                }
                else FlameWorld.Clear(c);
            }
            if (!on) { order.Clear(); slot = -1; } if (!on) fights++; if (fights > 0 && orderFault == "not-renewed") { var king = (BlueprintAbilityResource)Print("Order.Lion.King.Resource"); if (units["rider"].Descriptor.Resources.ContainsResource(king)) units["rider"].Descriptor.Resources.Spend(king, units["rider"].Descriptor.Resources.GetResourceAmount(king)); }
        }
        void Ride(bool on)
        {
            ridingIt = on ? units["rider"] : null; ridden = on ? units["riderMount"] : null; CavalierChassisProbe.Ride(units["rider"], on ? units["riderMount"] : null, "Mounted"); if (on) Archery.Mounted(units["riderMount"]);
        }
        // A plan's walk on the engine's own step (PlanMove): its orders, its measuring and its end. The mover goes at its speed as it stands in each
        // frame; the path ends and the order disappears in the same native tick, as the first records showed.
        void Move(string name, float lane, JObject result)
        {
            string mover = Mover(name); var actor = units[name]; var unit = units[mover]; Type engine = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost"); object host = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(engine);
            OrderStubs.Mount = unit != actor ? unit : null; OrderStubs.Goal = null; OrderStubs.GroundOrders = 0; OrderStubs.Busy.Clear(); OrderStubs.Walkers.Clear(); OrderStubs.Walkers.AddRange(new[] { actor, unit }); double haste = FlameWorld.Haste(orderFault, ++moves), elapsed = 0; int shifts = 0; bool more = true;
            var step = (IEnumerator)engine.GetMethod("PlanFlatten", F).Invoke(null, new object[] { engine.GetMethod("PlanMove", F).Invoke(host, new object[] { actor, lane, false, result }), (Action)(() => { }) });
            Vector3 to = unit.Position; bool under = false, late = false; Action<float> pushed = metres => { var at = unit.Position; var along = Lane(metres); Put(mover, new Vector3(at.x + along.x, 0f, at.z + along.z)); };
            while (more)
            {
                if (OrderStubs.Goal != null)
                {
                    var from = unit.Position; if (!under) { under = true; FlameWorld.Walking.Add(unit); Ground.Moving.Add(unit); Ground.Moving.Add(actor); to = OrderStubs.Goal.Value; if (orderFault == "stops-short" && OrderStubs.GroundOrders == 1) to = new Vector3((from.x + to.x) / 2f, 0f, (from.z + to.z) / 2f); }
                    Face(mover, to); bool there = Step(mover, to, (float)(unit.Stats.Speed.ModifiedValue * 0.3048 / 3 * haste * 0.05));
                    Archery.Spend(unit, 0.05f); Archery.Went(unit, game.Player.GameTime.TotalSeconds, 0.05); if (there) { OrderStubs.Goal = null; under = false; FlameWorld.Walking.Remove(unit); if (orderFault == "shifts-after") shifts = 3; else OrderStubs.Busy.Clear(); late = orderFault == "shifts-late"; }
                }
                // The order is gone with the path, and the unit is pushed in the very next update.
                else if (late) { late = false; pushed(0.2f); }
                // The path is over, the order not yet, and the unit is pushed aside a little.
                else if (shifts > 0) { if (--shifts == 0) OrderStubs.Busy.Clear(); else pushed(0.1f); }
                Pass(0.05, () => { SetMember(host, "elapsedSeconds", elapsed += 0.05); return more = step.MoveNext(); }); if (!under) { Ground.Moving.Remove(unit); Ground.Moving.Remove(actor); }
                float left = Ground.Apart(to, unit.Position); if (under && (orderFault == "rush-short" && left < 3f || orderFault == "rush-brakes" && left < 0.45f)) units["rider"].Descriptor.Buffs.RemoveFact((BlueprintBuff)Print("Order.Flame.RushBuff"));
                if (orderFault == "rush-kept" && moves == 1 && !under && !more) unit.Stats.Speed.AddModifier(10, (Fact)null, null, ModifierDescriptor.UntypedStackable);
            }
            OrderStubs.Busy.Clear();
        }
        // Some way toward a point, or to it: true when it is reached.
        bool Step(string mover, Vector3 to, float way)
        {
            var at = units[mover].Position; float left = Ground.Apart(at, to); if (left <= way) { Put(mover, to); return true; }
            Put(mover, new Vector3(at.x + (to.x - at.x) / left * way, 0f, at.z + (to.z - at.z) / left * way)); return false;
        }
        // The product's look at who walks that the last recorded state did not wait for: the engine begins the next step in the same update.
        bool owed;

        int moves, his; FlameWorld.Meddler flame;

        void Phase(UnitCommand command, bool start, UnitCommand.ResultType result) { CavalierChassisProbe.Put(command, "Type", command is UnitUseAbility ? ((UnitUseAbility)command).Spell.Blueprint.ActionType : UnitCommand.CommandType.Standard); CavalierChassisProbe.Put(command, "Result", result); if (start) ((IUnitCommandStartHandler)trace).HandleUnitCommandDidStart(command); else ((IUnitCommandEndHandler)trace).HandleUnitCommandDidEnd(command); }
        void Act(UnitCommand command, UnitCommand.ResultType result) { CavalierChassisProbe.Put(command, "Type", command is UnitUseAbility ? ((UnitUseAbility)command).Spell.Blueprint.ActionType : UnitCommand.CommandType.Standard); CavalierChassisProbe.Put(command, "Result", result); ((IUnitCommandActHandler)trace).HandleUnitCommandDidAct(command); }
        // An order under way: its one command, its planned swings and the time of the next.
        sealed class Order { public UnitAttack Command; public UnitEntityData Actor, Target; public ItemEntityWeapon Weapon; public MethodInfo Action; public int Index, Count; public bool Charge; public TimeSpan Started; }
        Order held;
        // From the start of an order to its first act, as the native strikes of the first records took; a cast with its full animation is slower.
        const double Strikes = 0.75, ChargeStrike = 0.65, Casts = 2.0;
        // The product hands a finished mounted charge on to the mount: one ordinary attack by a command of its own from where it stands, or none and why.
        bool following;
        static int Charging(UnitEntityData unit) { return unit.Descriptor.Buffs.RawFacts.Count(f => f.Blueprint.AssetGuid == "f36da144a379d534cad8e21667079066"); }
        void FollowThrough(string declared, string by, string at, JObject result)
        {
            if (declared == null) return;
            string mount = Mover(by); UnitAttack own = null; float reach = Ground.Reach(units[mount], units[at]);
            // The charge of a longspear ends at either side of the mount's own reach.
            if (declared != "attack" && (orderFault == "spear-near" || orderFault == "spear-far")) Place(units[mount], units[at].Position.x - Math.Sign(units[at].Position.x - units[mount].Position.x) * (reach + (orderFault == "spear-near" ? -0.1f : 0.04f)));
            float gap = Ground.Apart(units[mount], units[at]); bool within = gap <= reach, strikes = within ? orderFault != "follow-lost" : orderFault == "follow-reaches"; if (orderFault == "follow-misread") within = !within;
            InvokeOn(trace, "ArmFollowThrough", units[mount], (Func<UnitCommand>)(() => own)); int from = Events.Count;
            for (int n = 0; strikes && n < (orderFault == "follow-twice" ? 2 : 1); n++)
            {
                Ready(mount, false, false); Order order; following = true; try { order = Begin(mount, at, false, new JObject()); } finally { following = false; }
                if (orderFault != "follow-uncharged") { MountedChargePlay.Order(order.Command, units[at]); MountedChargePlay.Begin(order.Command, order.Weapon); } if (orderFault == "mount-marked-command") order.Command.IsCharge = true; own = order.Command; Pass(Strikes); following = orderFault == "mount-rerouted"; try { Strike(order); } finally { following = false; }
                if (orderFault == "follow-unpaid") order.Actor.CombatState.Cooldown.StandardAction = 0f;
                Phase(order.Command, false, UnitCommand.ResultType.Success);
            }
            InvokeOn(trace, "Flush"); var roll = Events.Skip(from).LastOrDefault(e => (string)e["k"] == "roll" && (string)e["by"] == mount);
            if (orderFault == "follow-silent") return;
            result["follow"] = new JObject { { "strike", !strikes ? "skipped" : (bool)roll["hit"] ? "hit" : "miss" },
                { "reason", strikes ? null : gap <= reach ? "a newer order" : orderFault == "follow-other" ? "the rider's turn ended" : "the target is out of the mount's reach" }, { "command", strikes ? (int?)Id(own) : null }, { "distance", gap }, { "reach", reach }, { "within", within },
                { "defense", MountedChargePlay.Defense(kmc, units[at], units[mount], Charging(units[by]) > 0, Charging(units[mount])) } };
        }
        // One swing of one order at the end of its approach: the native attack rule, for a charge inside the product's paired command.
        void Swing(string by, string at, bool charge, JObject result) { Order order = Begin(by, at, charge, result); if (charge) Dash(by, at, result); Pass(charge ? ChargeStrike : Strikes); Finish(order, by, result); if (charge) Land(); }
        void Finish(Order order, string by, JObject result, double after = 0.1)
        {
            bool charge = order.Charge; Strike(order); result["acted"] = true;
            // A single attack has ended with its act; the rest of a mounted pair's full attack is stopped, or goes on while the order is held.
            if (charge) Pounce(order); else if (order.Index < order.Count) { if (holding != null && by == "rider") held = order; else Phase(order.Command, false, UnitCommand.ResultType.Interrupt); } else { if (Mover(by) == by) Pass(after); Phase(order.Command, false, UnitCommand.ResultType.Success); }
        }
        // A charge runs twice as fast as the mover's combat speed. For a mounted pair the engine's own observer looks at a native movement agent, which
        // carries the charge, its speed and its path until the order is over; native holds the mover to the speed from which it can still brake before
        // the end of that path, the target's middle.
        object watch; UnitMovementAgent agent; string lancer = "rider";   // whose mounted charge is under way
        void Carry(bool on, float? speed) { typeof(UnitMovementAgent).GetField("m_ChargingCounter", F).SetValue(agent, on ? 1 : 0); agent.MaxSpeedOverride = speed; }
        // The other controllers of this world have no native agents: it is on the mount only while the observer looks.
        void Look(Action look) { MethodInfo put = typeof(UnitEntityView).GetProperty("AgentASP", F).GetSetMethod(true); object view = units[lancer + "Mount"].View; put.Invoke(view, new object[] { agent }); try { look(); } finally { put.Invoke(view, new object[] { null }); } }
        void Land() { if (watch == null) return; Carry(false, null); Look(() => InvokeOn(watch, "Sample", false)); watch = null; agent = null; }
        void Run(UnitEntityData mover, UnitEntityData target, Func<float> left, double speed, double given, JObject result)
        {
            const double brake = 8; agent = (UnitMovementAgent)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(UnitMovementAgent)); typeof(UnityEngine.Object).GetField("m_CachedPtr", F).SetValue(agent, new IntPtr(1));
            Action<string, object> put = (name, value) => { FieldInfo field = typeof(UnitMovementAgent).GetField(name, F) ?? typeof(UnitMovementAgentBase).GetField(name, F); field.SetValue(agent, value); };
            put("m_Acceleration", (float)brake); Carry(true, (float)given);
            put("m_Path", new Pathfinding.ForcedPath(new List<UnityEngine.Vector3> { mover.Position, target.Position })); put("m_NextPointIndex", 1); put("m_NextWaypoint", new UnityEngine.Vector2(target.Position.x, target.Position.z));
            Look(() => watch = Activator.CreateInstance(K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost+PlanChargeWatch"), F, null, new object[] { mover, result, (Func<int>)(() => frame) }, null));
            FlameWorld.Follow(); FlameWorld.Walking.Add(mover); Ground.Moving.Add(mover); Ground.Moving.Add(units[lancer]);
            for (int n = 1; agent.Path != null; n++)
            {
                bool lost = orderFault == "charge-lost" && n >= 10, bare = orderFault == "speed-dropped" && n == 10;
                bool slow = n > 3 && n < 9 && (orderFault == "pace-lost" || orderFault == "pace-changed");
                Carry(!lost, lost || bare || (slow && orderFault == "pace-lost") ? (float?)null : (float)(slow ? given / 2 : given));
                double pace = Math.Min(bare ? mover.CombatSpeedMps : slow ? speed / 2 : speed, Math.Sqrt(2 * brake * Ground.Apart(mover, target)));
                Stride(lancer, target, Math.Min((float)(pace * 0.05), left() + 0.01f)); if (left() <= 0f) { put("m_Path", null); put("m_NextPointIndex", 0); FlameWorld.Walking.Remove(mover); } Pass(0.05, () => { Look(() => InvokeOn(watch, "Sample", true)); return true; });
                if (during != null) RideOrders(mover);
            }
            Ground.Moving.Remove(mover); Ground.Moving.Remove(units[lancer]); FlameWorld.Follow();
        }
        // The orders during a ride ("during"). This world has none of the product's waiting: that the ride goes on under Stop and that the order waits are SYNTHETIC,
        // in the engine's own shape; the frames, the ride, the strikes before the walk and the walk back are the world's.
        JObject during; Vector3 rideFrom; Vector3? rideBag;
        static JArray Spot(Vector3 at) { return new JArray(at.x, at.y, at.z); }
        void RideOrders(UnitEntityData mover)
        {
            float away = Ground.Apart(rideFrom, mover.Position);
            if (rideBag != null)
            {
                if (during["click"] != null || away < 1f) return;
                during["click"] = new JObject { { "frame", frame }, { "ridden", away }, { "charging", true }, { "moving", true }, { "clicked", true }, { "waits", true }, { "feedback", "The pair does this after the charge." }, { "underWay", true }, { "struck", false }, { "uses", 0 } }; during["waited"] = 1; during["early"] = 0;
                return;
            }
            if (during["stop"] == null) { if (away >= 1f) { during["ride"] = new JArray(); during["stop"] = new JObject { { "frame", frame }, { "ridden", away }, { "charging", true }, { "moving", true }, { "underWay", true } }; } return; }
            var ride = (JArray)during["ride"]; if (ride.Count == 2) return; ride.Add(new JArray(frame, away, true)); if (ride.Count < 2) return;
            during["click"] = new JObject { { "frame", frame }, { "goal", Spot(rideFrom) }, { "ridden", away }, { "waits", true }, { "feedback", "The pair does this after the charge." }, { "underWay", true }, { "struck", false }, { "moves", 0 } }; during["waited"] = 1; during["early"] = 0;
        }
        void RideBack(string by, JObject result)
        {
            var mover = units[Mover(by)]; foreach (string part in new[] { "stop", "click" }) if (during[part] != null) during[part]["order"] = result["order"];
            Pass(0.05); during["given"] = new JObject { { "frame", frame }, { "underWay", false }, { "finished", true }, { "struck", true }, { "mountStriking", false }, { "gap", Ground.Apart(rideFrom, mover.Position) } };
            if (rideBag != null)
            {
                // The ride back to the bag and the use of it, its order at once started, done and ended, as the records show it.
                Move(by, 3.5f, new JObject());
                var use = (UnitInteractWithObject)Blank(typeof(UnitInteractWithObject)); CavalierChassisProbe.Put(use, "Executor", units[by]); CavalierChassisProbe.Put(use, "Type", UnitCommand.CommandType.Standard);
                CavalierChassisProbe.Put(use, "Result", UnitCommand.ResultType.None); ((IUnitCommandStartHandler)trace).HandleUnitCommandDidStart(use);
                CavalierChassisProbe.Put(use, "Result", UnitCommand.ResultType.Success); ((IUnitCommandActHandler)trace).HandleUnitCommandDidAct(use); ((IUnitCommandEndHandler)trace).HandleUnitCommandDidEnd(use);
                during["uses"] = new JArray(new JObject { { "by", by }, { "what", "used" }, { "order", Id(use) }, { "frame", frame }, { "mounted", true }, { "mover", Spot(mover.Position) }, { "inReach", true }, { "radius", 2.0 }, { "riderDistance", 1.5 }, { "seat", 0.1 }, { "riderWalks", false } });
                Pass(0.05);
                during["settled"] = new JObject { { "frame", frame }, { "owned", false }, { "waits", false }, { "uses", 1 }, { "shown", 1 }, { "idle", true } };
                result["bag"] = new JObject { { "at", Spot(rideBag.Value) }, { "peaceOnly", false }, { "removed", true }, { "mounted", true } };
                during = null; rideBag = null;
                return;
            }
            Move(by, 0f, new JObject());
            // As the records show it, the game reports a walk when it arrives: start, act and end at once.
            var walk = (UnitMoveTo)Blank(typeof(UnitMoveTo)); CavalierChassisProbe.Put(walk, "Executor", mover); CavalierChassisProbe.Put(walk, "Type", UnitCommand.CommandType.Move);
            CavalierChassisProbe.Put(walk, "Result", UnitCommand.ResultType.None); ((IUnitCommandStartHandler)trace).HandleUnitCommandDidStart(walk);
            CavalierChassisProbe.Put(walk, "Result", UnitCommand.ResultType.Success); ((IUnitCommandActHandler)trace).HandleUnitCommandDidAct(walk); ((IUnitCommandEndHandler)trace).HandleUnitCommandDidEnd(walk);
            Pass(0.05);
            during["settled"] = new JObject { { "frame", frame }, { "gap", Ground.Apart(rideFrom, mover.Position) }, { "owned", false }, { "waits", false }, { "moves", new JArray(new JObject { { "command", Id(walk) }, { "unit", mover.UniqueId }, { "off", Ground.Apart(rideFrom, Lane(0f)) }, { "result", "Success" } }) } };
            during = null;
        }
        void Stride(string by, UnitEntityData target, float step) { string mover = Mover(by); var from = units[mover].Position; Face(mover, target.Position); var face = faces[mover]; Put(by, new UnityEngine.Vector3(from.x + face.x * step, 0f, from.z + face.z * step)); }
        void Dash(string by, string at, JObject result)
        {
            UnitEntityData actor = units[by], target = units[at], mover = units[Mover(by)]; bool saddled = !ReferenceEquals(mover, actor); lancer = by; result["distance"] = Ground.Apart(mover, target); double speed;
            if (saddled) { var range = (float)Invoke(K("KingmakerMountedCombat.Integration.MountedChargeGeometry"), "MaximumRange", mover); result["range"] = range; speed = FlameWorld.Pace(orderFault, mover, range / 3.0); } else speed = actor.CombatSpeedMps * 2.0;
            Func<float> left = () => saddled ? Ground.Apart(mover, target) - Ground.Touch(actor, mover, target) - 0.05f : Ground.Apart(actor, target) - Ground.Reach(actor, target) + 0.02f;
            if (saddled)
            {
                // The turn-based test varies the override itself. The real-time test varies displacement
                // independently of the requested speed so the braking calculation must catch the slowdown.
                double given = OrderStubs.TurnBased ? speed : (double)result["range"] / 3;
                Run(mover, target, left, speed, given, result);
                return;
            }
            FlameWorld.Follow(); FlameWorld.Walking.Add(mover); Ground.Moving.Add(mover); Ground.Moving.Add(actor);
            while (left() > 0f)
            {
                Stride(by, target, Math.Min((float)(speed * 0.05), left() + 0.01f)); if (left() <= 0f) FlameWorld.Walking.Remove(mover);
                Pass(0.05);
            }
            FlameWorld.Walking.Remove(mover); Ground.Moving.Remove(mover); Ground.Moving.Remove(actor); FlameWorld.Follow();
        }
        // One native act: every swing of a full attack raises one, on the same command, and only its last ends in a success. Its attack rule is made as
        // the product's patch of UnitAttack.TriggerAttackRule has it made.
        void Strike(Order order)
        {
            int index = order.Index; UnitAttack command = order.Command; order.Actor.CombatState.Cooldown.StandardAction = Math.Max(order.Actor.CombatState.Cooldown.StandardAction, 0f); delivering = command;
            command.OverrideAction = () => { var rule = (RuleAttackWithWeapon)Invoke(K("KingmakerMountedCombat.Integration.CavalierLiegeRedirect"), "Make", order.Actor, following && orderFault == "mount-rerouted" ? units["t-other"] : order.Target, order.Weapon, 5 * index, command); rule.IsFirstAttack = index == 0; rule.IsFullAttack = order.Count > 1; rule.IsCharge = order.Charge || command.IsCharge; rule.AttackNumber = index; rule.AttacksCount = order.Count; CavalierChassisProbe.Put(command, "LastAttackRule", rule); MountedChargePlay.Before(command, rule); Rulebook.Trigger(rule); };
            object acted; try { acted = order.Action.Invoke(command, null); } catch (TargetInvocationException error) { throw new InvalidOperationException("the paired action", error.InnerException); }
            // The native action controller charges the action at the first act of a command only.
            command.SetTimeSinceStart((float)(game.Player.GameTime - order.Started).TotalSeconds);
            order.Index++; Act(command, order.Charge && order.Count == 1 ? UnitCommand.ResultType.Success : order.Charge ? order.Index == order.Count ? UnitCommand.ResultType.Success : UnitCommand.ResultType.None : (UnitCommand.ResultType)acted); delivering = null;
            if (command.IsIgnoreCooldown) return;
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
        // Supply the iterator and command the two stock delivery routines would hand to the
        // enqueue observer. Exercise the real identity checks without moving a Unity view.
        void StockChild(UnitEntityData actor, UnitEntityData target, UnitUseAbility shell, UnitAttack command)
        {
            InvokeOn(trace, "ArmStockCharge", actor, target, shell);
            var process = Blank(typeof(AbilityExecutionProcess)); var context = Blank(typeof(AbilityExecutionContext));
            CavalierChassisProbe.Put(process, "Context", context); CavalierChassisProbe.Put(shell, "ExecutionProcess", process);
            Act(shell, UnitCommand.ResultType.None);
            actor.CombatState.Cooldown.StandardAction = 6f; InvokeOn(trace, "Flush");   // the ability is what a charge costs, in its own frame
            var delivery = Blank(typeof(AbilityCustomCharge).GetNestedType("<Deliver>d__2", F));
            SetMember(delivery, "context", orderFault == "stock-context" ? Blank(typeof(AbilityExecutionContext)) : context);
            command.IsCharge = true; command.IgnoreCooldown();   // the game's own charge gives its strike for nothing
            SetMember(delivery, "<attack>5__6", orderFault == "stock-replaced" ? Blank(typeof(UnitAttack)) : command);
            Invoke(traceType, "Delivering", delivery, null);
            try { Invoke(traceType, "Enqueued", actor.Commands, command); }
            finally { Invoke(traceType, "DeliveredCharge", new object[] { null }); }
        }
        Order Begin(string by, string at, bool charge, JObject result)
        {
            var actor = units[by]; var target = units[at]; var weapon = OrderStubs.Hands[actor]; bool arrived = charge || following || Approach(by, at); SetMember(actor.CombatState, "LastTarget", target);
            var wrapper = new TargetWrapper(target); Type pair = K("KingmakerMountedCombat.Integration.MountedPairAttackCommand"); UnitAttack command;
            bool mounted = Mover(by) != by || beginning && by == "riderMount" && Riding || following;
            if (charge && mounted && !Stranger(by)) { var made = new ChargeCommand(actor, units[Mover(by)], target); command = (UnitAttack)made.Command; CavalierChassisProbe.Put(command, "Strike", made.Scope); } else command = (UnitAttack)Blank(mounted ? pair : typeof(UnitAttack));
            CavalierChassisProbe.Put(command, "Target", wrapper); CavalierChassisProbe.Put(command, "Executor", actor);
            if (mounted)
            {
                CavalierChassisProbe.Put(command, "attackTarget", target); CavalierChassisProbe.Put(command, "actionActor", command.Executor); CavalierChassisProbe.Put(command, "mount", units[Mover(by)]);
                CavalierChassisProbe.Put(command, "deliveredStrikeTargets", new List<UnitEntityData>()); CavalierChassisProbe.Put(command, "horseBiteHoof", Activator.CreateInstance(pair.GetField("horseBiteHoof", F).FieldType, true));
            }
            FieldInfo attacks = typeof(UnitAttack).GetField("m_AllAttacks", F); var planned = (IList)Activator.CreateInstance(attacks.FieldType); int swings = (charge ? actor.Descriptor.State.Features.Pounce : Riding && by == "rider") ? 1 + Math.Max(0, (actor.Stats.BaseAttackBonus.BaseValue - 1) / 5) : 1; for (int i = 0; i < swings; i++) planned.Add(System.Runtime.Serialization.FormatterServices.GetUninitializedObject(attacks.FieldType.GetGenericArguments()[0])); attacks.SetValue(command, planned);
            if (!beginning && !following && (!charge || mounted)) ArmOrder(by, at, () => holding != null && by == "rider" && biting != null ? biting.Command : command);
            if (charge)
            {
                var shell = (UnitUseAbility)Blank(typeof(UnitUseAbility)); CavalierChassisProbe.Put(shell, "Executor", actor); CavalierChassisProbe.Put(shell, "Target", wrapper); SetMember(shell, "Spell", new AbilityData((BlueprintAbility)Print(mounted ? "d79eaec224a7a832e738eb81baef9d49" : "c78506dd0e14f7c45a599990e4e65038"), actor.Descriptor));
                // The stock charge of a unit on foot acts without a result yet (AbilityCustomCharge.IsEngageUnit).
                if (mounted) Ordered(shell, command); else StockChild(actor, target, shell, command);
                result["command"] = Id(shell); result["mounted"] = mounted;
                var effect = actor.Descriptor.Buffs.AddBuff((BlueprintBuff)Print("f36da144a379d534cad8e21667079066"), actor, TimeSpan.FromSeconds(6)); MountedChargePlay.Carry(kmc, effect, mounted ? units[Mover(by)] : null);
                if (mounted && orderFault == "mount-own-effect") units[Mover(by)].Descriptor.Buffs.AddBuff((BlueprintBuff)Print("f36da144a379d534cad8e21667079066"), actor, TimeSpan.FromSeconds(6));
            }
            else if (!mounted && result["command"] == null) result["command"] = Id(command);
            if (!arrived) Unstarted(by, at, command);
            if (Array.IndexOf(new[] { "t-caster" }, by) >= 0) Pass(0.1);
            Phase(command, true, UnitCommand.ResultType.None);
            return new Order { Command = command, Actor = actor, Target = target, Weapon = weapon, Action = command.GetType().GetMethod("OnAction", F), Count = swings, Charge = charge, Started = game.Player.GameTime };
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
            var command = new UnitUseAbility(data, new TargetWrapper(target)); CavalierChassisProbe.Put(command, "Executor", caster); result["action"] = data.Blueprint.ActionType.ToString(); result["available"] = data.IsAvailable; result["canTarget"] = data.CanTarget(new TargetWrapper(target)); result["field"] = new JArray(units.Where(u => !gone.Contains(u.Key)).Select(u => (object)new JArray(u.Key, Ground.Apart(u.Value, caster), OrderStubs.Bodies[u.Value.View], Ground.Sees(caster.Position, u.Value.Position), OrderStubs.Party.Contains(u.Value) == OrderStubs.Party.Contains(caster), true)).ToArray()); result["command"] = Id(command);
            TimeSpan started = game.Player.GameTime; Phase(command, true, UnitCommand.ResultType.None); if (!refuse) Pass(blueprint.ActionType != UnitCommand.CommandType.Standard ? 0.1 : Casts);
            UnitCommand.ResultType done; var arguments = new object[] { command, null }; typeof(OrderStubs).GetMethod("Cast", F).Invoke(null, arguments); done = (UnitCommand.ResultType)arguments[1];
            var c = caster.CombatState.Cooldown;
            if (done == UnitCommand.ResultType.Success) { if (!OrderStubs.Fighting) { /* native charges no action outside combat */ } else if (blueprint.ActionType == UnitCommand.CommandType.Standard) c.StandardAction = orderFault == "display-free" && blueprint.AssetGuid == ((BlueprintAbility)Print("Order.Cockatrice.DisplayAbility")).AssetGuid ? c.StandardAction : Pay(started); else if (blueprint.ActionType == UnitCommand.CommandType.Swift) c.SwiftAction = Pay(started); else if (orderFault == "triumph-costs" && !OrderStubs.TurnBased) c.MoveAction = 3f; Act(command, done); }
            if (orderFault == "uses-kept" || orderFault == "second-free" && fights > 1) foreach (var logic in blueprint.ComponentsArray.OfType<AbilityResourceLogic>()) caster.Descriptor.Resources.Restore(logic.RequiredResource);
            if (orderFault == "called-twice" && OrderStubs.Party.Contains(caster)) Deliver(data, new TargetWrapper(target));
            if (orderFault.StartsWith("rounds-")) foreach (var unit in field.ToArray()) foreach (var buff in unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(b => !b.IsPermanent && ReferenceEquals(b.Context.SourceAbility, blueprint)).ToArray()) Field(buff, "m_EndTime", buff.EndTime + TimeSpan.FromSeconds(orderFault == "rounds-doubled" ? 6 : -0.53));
            if ((string)step["id"] == unseenAt && orderFault.StartsWith("spend-"))
            {
                // One cast that pays nothing, another action, a second one, or with the mount's action beside his own.
                if (orderFault == "spend-none" || orderFault == "spend-other") { if (blueprint.ActionType == UnitCommand.CommandType.Swift) c.SwiftAction = 0f; else c.StandardAction = 0f; }
                if (orderFault == "spend-other" || orderFault == "spend-two") c.MoveAction = 3f;
                if (orderFault == "spend-mount") units["riderMount"].CombatState.Cooldown.StandardAction = 6f;
            }
            FlameWorld.Undo(caster); result["result"] = done.ToString(); result["acted"] = done == UnitCommand.ResultType.Success; Pass(0.2);
        }
        // The engine tries a band from its middle (RuntimeAutomationHost.TacticianBand).
        void Spawn(JObject step, JObject result)
        {
            string name = (string)step["as"]; var spec = (JObject)plan["targets"][(string)step["target"]]; var place = Point(step, null);
            // The fixture's own bound, asked as it asks it, and its two hostiles at a time.
            if (!(bool)Invoke(K("KingmakerMountedCombat.Domain.MountedCombatSpatialPolicy"), "IsWithinDiagnosticSpawnBounds", Ground.Apart(place, units[(string)step["actor"]].Position))) throw new InvalidOperationException("Step " + step["id"] + ": the hostile's place is outside the bounded rider-relative range");
            if (units.Keys.Count(n => n.StartsWith("t-") && !gone.Contains(n)) >= 2) throw new InvalidOperationException("Step " + step["id"] + ": two hostiles are already present"); Add(name, (string)spec["blueprint"] == "e7aa96d15a45238438ae4cfb476f6bb9" ? 0.7f : 0.5f, 0f, 0); Put(name, place); var unit = units[name];
            unit.Stats.HitPoints.BaseValue = (int?)spec["hp"] ?? 256; unit.Stats.Strength.BaseValue = 14; unit.Stats.BaseAttackBonus.BaseValue = 2; result["injected"] = new JObject { { "fit", spec["fit"] }, { "facts", spec["facts"] } };
            var features = new JArray(); Furnish(unit, spec, features);
            if (spec["fit"] != null) { try { K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost").GetMethod("PlanFit", F).Invoke(null, new object[] { units[(string)spec["fit"]["by"] ?? (string)step["actor"]], unit, spec["fit"], result }); } catch (TargetInvocationException error) { throw error.InnerException; } }
            result["target"] = new JObject { { "name", name }, { "id", unit.UniqueId }, { "hostile", true }, { "noLoot", true }, { "noXp", true }, { "canProne", true }, { "undead", unit.Descriptor.IsUndead }, { "size", unit.Descriptor.State.Size.ToString() }, { "features", features } };
            if ((bool?)step["peace"] == true) { Pass(0.1); return; }
            if (OrderStubs.Fighting) { typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(unit.CombatState, true); EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitJoinCombat(unit)); FlameWorld.Initiative(new[] { unit }); Late(); } else Fight(true); Pass(0.1);
        }
        // The running turn has ended; the next one begins with the next unit's.
        void Over() { var turn = Get(game.TurnBasedCombatController, "m_CurrentTurn"); if (turn != null) SetMember(turn, "Status", TurnController.TurnStatus.Ended); OrderStubs.Current = null; }
        // Everybody's turn comes by the initiative of the fight, round after round of six seconds; a ridden mount has none of its own, and the clock
        // moves between turns only (native CombatController.TickTime).
        readonly List<UnitEntityData> order = new List<UnitEntityData>(); int slot = -1; TimeSpan opened;
        void TurnTo(string name)
        {
            Enlist();
            do { Next(); } while (!ReferenceEquals(OrderStubs.Current, units[name]));
        }
        void Enlist()
        {
            foreach (var unit in units.Values.Where(u => !gone.Contains(Who(u)) && u.CombatState.IsInCombat && !order.Contains(u)).OrderByDescending(u => u.CombatState.Initiative).ToArray()) order.Add(unit);
            if (slot < 0) opened = game.Player.GameTime + TimeSpan.FromSeconds(-5);
        }
        void Next()
        {
            // A turn takes its frames, played or not, though the clock stands still in it.
            if (OrderStubs.Current != null) Pass(0.1);
            UnitEntityData unit;
            do { slot++; if (slot % order.Count == 0) { slot = 0; opened += TimeSpan.FromSeconds(6); SetMember(game.TurnBasedCombatController, "RoundNumber", game.TurnBasedCombatController.RoundNumber + 1); } unit = order[slot]; }
            while (gone.Contains(Who(unit)) || !unit.Descriptor.State.IsConscious || Riding && ReferenceEquals(unit, units["riderMount"]));
            if (flame.Late) flame.Drop(); Over(); traceType.GetMethod("Flush", F).Invoke(trace, null); var start = opened + TimeSpan.FromSeconds(6.0 * slot / order.Count); if (start < game.Player.GameTime) start = game.Player.GameTime; game.Player.GameTime = start; OrderStubs.TurnStart = start; OrderStubs.Current = unit;
            var turn = (TurnController)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(TurnController)); Field(turn, "Unit", unit); SetMember(turn, "Status", TurnController.TurnStatus.Acting); Field(game.TurnBasedCombatController, "m_CurrentTurn", turn);
            var state = unit.CombatState; state.Cooldown.Initiative = state.Cooldown.StandardAction = state.Cooldown.MoveAction = state.Cooldown.SwiftAction = 0f; state.AttackOfOpportunityCount = unit.Stats.AttackOfOpportunityCount.ModifiedValue; state.DisengageAttackTargets.Clear(); if (Riding && ReferenceEquals(unit, units["rider"])) Archery.Prepare(unit); Prepare(unit); Pass(0.1); flame.Overlook(unit, true); FlameWorld.Begins(unit, Riding && ReferenceEquals(unit, units["rider"]) ? units["riderMount"] : null); flame.Overlook(unit, false);
            // The pair's turn prepares the ridden mount too, which waits for no initiative of its own after it (native paw-reaction).
            if (Riding && ReferenceEquals(unit, units["rider"])) units["riderMount"].CombatState.Cooldown.Initiative = 0f;
            if (Riding && ReferenceEquals(unit, units["rider"]) && ++his == 3) { if (orderFault == "mount-twice") EventBus.RaiseEvent<ITurnBasedModeHandler>(h => h.HandleTurnStarted(units["riderMount"])); if (orderFault == "turn-over") SetMember(turn, "Status", TurnController.TurnStatus.Ended); }
        }

        public JObject Play()
        {
            var rows = new JArray(); string[] injected = { "arena", "equip", "inject", "spawn", "place", "rest" };
            game.Player.GameTime = TimeSpan.FromSeconds(1000); var control = Control();
            if (plan["steps"].Any(s => (string)s["do"] == "save")) Bond();
            trace = Activator.CreateInstance(traceType, F, null, new object[] { typeof(OrderStubs).GetMethod("Die", F), (Func<UnitEntityData, string>)Who, (Func<int>)(() => frame), (Func<bool>)(() => true), units.Values, (Func<RuleAttackWithWeapon, UnitCommand>)OrderOf }, null);
            banner.Level = () => new[] { "rider", "second" }.Where(n => units.ContainsKey(n) && !Stranger(n)).Max(n => units[n].Descriptor.Progression.CharacterLevel); RulebookEventBus.GlobalRulebookSubscribers.Subscribe(banner);
            if (orderFault != "") RulebookEventBus.GlobalRulebookSubscribers.Subscribe(meddler);
            flame = new FlameWorld.Meddler { Fault = orderFault, Rider = units["rider"], Print = key => (BlueprintBuff)Print(key) }; var breadth = new BreadthMeddler { Units = units, Riding = who => Mover(who) != who }; if (orderFault != "") { EventBus.Subscribe(flame); EventBus.Subscribe(breadth); }
            var charges = MountedChargePlay.Start(kmc, orderFault != "mount-bonus-lost");
            try
            {
                foreach (JObject step in (JArray)plan["steps"])
                {
                    string kind = (string)step["do"], id = (string)step["id"]; starts[id] = Events.Count; var result = new JObject(); string on = (string)step["unit"], actor = (string)step["actor"], target = (string)step["target"];
                    traceType.GetMethod("BeginStep", F).Invoke(trace, new object[] { step, result });
                    string[] seen = new[] { "actor", "target", "unit", "taker" }.Select(k => (string)step[k]).Where(n => n != null && units.ContainsKey(n)).SelectMany(n => Mover(n) != n ? new[] { n, n + "Mount" } : Riding && n == "riderMount" ? new[] { n, "rider" } : new[] { n }).Distinct().ToArray();
                    Func<double> now = () => Math.Round(game.Player.GameTime.TotalSeconds, 3);
                    var row = new JObject { { "id", id }, { "do", kind }, { "f", frame }, { "t", now() }, { "events", Events.Count } }; rows.Add(row); row["before"] = new JArray(seen.Select(State).ToArray()); row["result"] = result; if (owed) { owed = false; FlameWorld.Follow(); } Pass(0.1);
                    foreach (var dice in step["dice"] as JArray ?? new JArray()) traceType.GetMethod("Declare", F).Invoke(trace, new object[] { (string)dice["unit"] == "*" ? null : units[(string)dice["unit"]], (string)dice["roll"], (string)dice["die"], dice["values"].Select(v => (int)v).ToArray() });
                    if (injected.Contains(kind)) result["injected"] = true;
                    // A step named after the "@" of a fault: the foes beside its target do not see the rider then.
                    breadth.Silence(id); OrderStubs.Unseeing.Clear(); if (id == unseenAt && !orderFault.StartsWith("spend-")) foreach (var foe in units.Where(u => u.Key.StartsWith("t-") && u.Key != target)) OrderStubs.Unseeing.Add(foe.Value);
                    if (kind == "mount" && (string)plan["name"] == "charge-tb" && units[actor].CombatState.Cooldown.StandardAction > 0f)
                        throw new InvalidOperationException("Step " + id + " waited in vain for the spent Standard outside combat");
                    if ((kind == "mount" || kind == "dismount") && ((string)plan["name"] == "bond-after" || (string)plan["name"] == "retrain-l1"))
                    {
                        // The detached world has no mounted UI. Report its two orders through the real trace.
                        var ability = New<BlueprintAbility>(kind);
                        ability.AssetGuid = (string)Integration("NativeMountedControlService").GetField(kind == "mount" ? "MountAbilityGuid" : "DismountAbilityGuid", F).GetRawConstantValue();
                        var shell = (UnitUseAbility)Blank(typeof(UnitUseAbility));
                        CavalierChassisProbe.Put(shell, "Executor", units[actor]);
                        CavalierChassisProbe.Put(shell, "Target", new TargetWrapper(units[kind == "mount" ? actor + "Mount" : actor]));
                        SetMember(shell, "Spell", new AbilityData(ability, units[actor].Descriptor));
                        Phase(shell, true, UnitCommand.ResultType.None);
                        Act(shell, UnitCommand.ResultType.Success);
                        Phase(shell, false, UnitCommand.ResultType.Success);
                    }
                    switch (kind)
                    {
                        case "arena": Arena(actor); break;
                        case "mount":
                            // The game links a companion and its owner both ways, and the Paw asks for both.
                            Field(units[actor].Descriptor, "m_Pet", Ref(units[actor + "Mount"], units[actor + "Mount"].UniqueId)); Field(units[actor + "Mount"].Descriptor, "Master", Ref(units[actor], units[actor].UniqueId));
                            result["pair"] = new JObject { { "id", "00000000-0000-4000-8000-000000000001" }, { "generation", 1 }, { "rider", units[actor].UniqueId }, { "mount", units[actor + "Mount"].UniqueId } }; if (actor == "second") Couple(true); else Ride(true); Put(actor + "Mount", units[actor + "Mount"].Position); if (actor == "rider") Guarded(); break;
                        case "dismount": StepDown(actor); Pass(1); result["dismounted"] = true; break;
                        case "equip":
                            // A two-handed weapon puts the starting shield away, and a shield the weapon (native HandSlot.OnItemInserted).
                            string item = (string)step["item"]; if (item == Archery.Bow) { Archery.Draw(units[actor]); break; } Arm(units[actor], item); var armor = units[actor].Stats.AC; bool shield = item.StartsWith("d41ea649") || item.StartsWith("f4cef3ba"); if (shield && orderFault == "shield-slips") break;
                            // The cover reader compares the queried weapon to the reaction's native weapon.
                            if ((string)plan["name"] == "partner-cover" && item == "6fd0a849531617844b195f452661b2cd")
                            {
                                OrderStubs.Hands[units[actor]].Blueprint.AssetGuid = item;
                                Field(CockatriceStubs.Hand, "m_Item", OrderStubs.Hands[units[actor]]);
                            }
                            if (shield || item.StartsWith("2fff2921") || item.StartsWith("f28f6031")) foreach (var worn in armor.Modifiers.Where(a => a.SourceComponent == "shield").ToArray()) worn.Remove();
                            if (shield) armor.AddModifier(item.StartsWith("d41ea649") ? 4 : 2, (Fact)null, "shield", ModifierDescriptor.Shield); break;
                        case "levelUp":
                            if ((string)step["class"] == "Paladin")
                            {
                                // Build details are synthetic in New-CavalierPlanSample. Never grant the extra Cavalier levels.
                                SetMember(units[actor].Descriptor.Progression, "CharacterLevel", (int)step["to"]);
                                Pass(1);
                            }
                            else { Grow("rider", level, (int)step["to"]); level = (int)step["to"]; }
                            break;
                        case "bench":
                            var pair = new[] { units[actor], units[actor + "Mount"] };
                            foreach (var companion in pair) OrderStubs.Party.Remove(companion);
                            if (orderFault == "horse-stays") OrderStubs.Party.Add(pair[1]);
                            Pass(0.1);
                            result["horseAway"] = !OrderStubs.Party.Contains(pair[1]);
                            foreach (var companion in pair) OrderStubs.Party.Add(companion);
                            Pass(0.1);
                            break;
                        case "rest": Rest(actor); break;
                        case "inject":
                            if (Feature(step, on)) break;
                            if (step["damage"] != null) units[on].Damage = (int)step["damage"];
                            else if (step["condition"] != null) { var sign = (sbyte[])Get(units[on].Descriptor.State, "m_Conditions"); sign[(int)(UnitCondition)Enum.Parse(typeof(UnitCondition), (string)step["condition"])] = (sbyte)((bool)step["on"] ? 1 : 0); }
                            else if (step["add"] != null) units[on].Stats.GetStat((StatType)Enum.Parse(typeof(StatType), (string)step["stat"])).AddModifier((int)step["add"], (Fact)null, null, ModifierDescriptor.UntypedStackable);
                            else if (step["stat"] != null) units[on].Stats.GetStat((StatType)Enum.Parse(typeof(StatType), (string)step["stat"])).BaseValue = (int)step["set"];
                            else units[on].Descriptor.Buffs.AddBuff((BlueprintBuff)Print(step["fact"]), units[(string)step["caster"] ?? on], null);
                            break;
                        case "place":
                            if (Riding && (on == "rider" || on == "riderMount")) throw new InvalidOperationException("A mounted pair is never placed");
                            if ((string)plan["name"] == "flame-barrier" && id == "behind-wall")
                            {
                                // Synthetic ground only. The native control must find its own obstacle.
                                Ground.Walls.Add(new[] { new Vector3(-4.5f, 0f, -1f), new Vector3(-4.5f, 0f, 1f) });
                                Put(on, new Vector3(-9f, 0f, 0f));
                            }
                            else Move(step, on);
                            break;
                        case "toggle": Switch(step, result); break;
                        case "retrain": Retrain(step, result); break;
                        case "spawn": Spawn(step, result); break;
                        case "remove": foreach (var buff in units[on].Descriptor.Buffs.RawFacts.Where(b => !OrderStubs.Markers.ContainsValue(b.Blueprint as BlueprintBuff)).ToArray()) buff.Deactivate(); gone.Add(on); SetMember(units[on], "HoldingState", null); field.Remove(units[on]); game.State.Units.All.Remove(units[on]); result["removed"] = true; if (!units.Keys.Any(n => n.StartsWith("t-") && !gone.Contains(n))) Fight(false); break;
                        case "move": if (orderFault == "combat-renewed" && (string)step["id"] == "ride-last") { Fight(false); Fight(true); } Ready(actor, false, false); Move(actor, (float?)step["lane"] ?? 0f, result); break;
                        case "cast": CastAbility(step, result); breadth.Hollow(); break;
                        case "charge":
                            if ((string)plan["name"] == "flame-barrier")
                            {
                                Vector3 origin = units["riderMount"].Position, end = units[target].Position;
                                bool clear = Ground.Sees(origin, end);
                                Func<Vector3, JArray> pointOf = v => new JArray(v.x, v.y, v.z);
                                var wall = new Vector3(-4.5f, 0f, 0f);
                                result["line"] = new JObject {
                                    { "frame", frame }, { "freeOfOthers", true },
                                    { "from", pointOf(origin) }, { "to", pointOf(end) },
                                    { "forward", pointOf(clear ? end : wall) }, { "reverse", pointOf(clear ? origin : wall) },
                                    { "walkable", true }, { "landingBlocked", false }, { "visible", true }, { "attackable", true } };
                                result["clicked"] = clear;
                                if (clear) result["policy"] = "Mounted Charge is available.";
                            }
                            if (Refused(step, result)) break;
                            Ready(actor, false, true); if (step["during"] != null) { rideFrom = units[Mover(actor)].Position; rideBag = (string)step["during"] == "use" ? Lane((float)step["lane"]) : (Vector3?)null; result["during"] = during = new JObject { { "from", Spot(rideFrom) } }; }
                            Swing(actor, target, true, result);
                            if (orderFault == "unlinked-delivery") Rulebook.Trigger(new RuleDealDamage(units["rider"], units[target], new DamageBundle(new PhysicalDamage(new DiceFormula(1, DiceType.D8)))));
                            result["admissions"] = 1; if (Mover(actor) != actor) result["mountPounce"] = false; result["attacks"] = PlanAttacks; FollowThrough((string)step["follow"], actor, target, result); if (during != null) RideBack(actor, result); Pass(0.3); break;
                        case "attack":
                            if ((bool?)step["opportunity"] == true) { Opportunity(actor, target, result); break; }
                            InterveningReaction(id, "before");
                            Ready(actor, false, false); if (step["also"] != null) Ready((string)step["also"], false, false); Pass(0.5);
                            if ((bool?)step["hold"] == true) holding = target;
                            bool ally = step["dice"] is JArray && step["dice"].Count() > 1 && actor != "rider" && units.ContainsKey("rider");
                            if (ally && orderFault == "glory-none") units["rider"].CombatState.AttackOfOpportunityCount = 0;
                            if (ally && orderFault == "glory-unlimited") units["rider"].CombatState.AttackOfOpportunityCount = Math.Max(1, units["rider"].CombatState.AttackOfOpportunityCount);
                            // Orders given together start together.
                            string also = (string)step["also"]; Order first = Begin(actor, target, false, result), other = also == null ? null : Begin(also, target, false, result);
                            InterveningReaction(id, "after");
                            Pass(Strikes); Finish(first, actor, result, other != null ? 0.1 : actor.StartsWith("t-") ? 1.8 : 0.8); if (other != null) Finish(other, also, result); if (ally && orderFault == "glory-doubled") { units["rider"].CombatState.AttackOfOpportunityCount++; units["rider"].CombatState.AttackOfOpportunity(units[target], false); }
                            if (orderFault == "unlinked-delivery" && actor == "main") Rulebook.Trigger(new RuleDealDamage(units["rider"], units[target], new DamageBundle(new PhysicalDamage(new DiceFormula(1, DiceType.D8)))));
                            // A finished order is stopped, and native forgets its target with it (PlanSettleOrder and PlanStop, UnitEntityData.TryCancelCommands): whoever leaves later is no longer the one struck last.
                            if ((bool?)step["hold"] != true) { Pass(0.4); foreach (string one in new[] { actor, also }) if (one != null) SetMember(units[one].CombatState, "LastTarget", null); } result["attacks"] = PlanAttacks; break;
                        case "stop": if (held != null && held.Index < held.Count) Phase(held.Command, false, UnitCommand.ResultType.Interrupt); holding = null; held = null; result["stopped"] = true; break;
                        case "observe": result["units"] = new JArray(step["units"].Select(n => State((string)n)).ToArray());
                            if (step["ability"] != null) { var asked = units[actor].Descriptor.Abilities.GetAbility((BlueprintAbility)Print(step["ability"])); result["targets"] = (JArray)K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost").GetMethod("PlanTargets", F).Invoke(null, new object[] { asked == null ? null : asked.Data, step["units"].Select(n => units[(string)n]).ToArray(), (Func<UnitEntityData, string>)Who }); }
                            break;
                        case "mode": if (rows.Count > 1) result["restored"] = Returned(); OrderStubs.TurnBased = (bool)step["turnBased"]; OrderStubs.Current = null; Field(game.TurnBasedCombatController, "m_CurrentTurn", null); break;
                        case "save": Save(result); break;
                        case "end": if (orderFault == "offer-early" && flame.Entered) { flame.Drop(); Pass(0.1); } Over(); break;
                        case "wait": if ((string)step["for"] == "pause") { frame += (int)step["count"]; result["paused"] = new JArray(now(), now(), true); if (orderFault == "offer-forgets") flame.Retarget(""); } else { Wait(step, on); Instance(step, on, result); if (id == unseenAt && orderFault == "action-stuck") units[on].CombatState.Cooldown.SwiftAction = 6f; if (id == unseenAt && orderFault == "action-early") units[on].CombatState.Cooldown.StandardAction = 0f; } break;
                        default: throw new InvalidOperationException("The offline world plays no step " + kind);
                    }
                    traceType.GetMethod("Flush", F).Invoke(trace, null);
                    row["after"] = new JArray(seen.Where(n => !gone.Contains(n)).Select(State).ToArray()); row["done"] = new JObject { { "f", frame }, { "t", now() }, { "events", Events.Count } };
                    if (Loaded != "" && kind == "save") { Load((double)result["committed"]["gameSeconds"]); break; }
                }
            }
            finally { MountedChargePlay.Stop(charges); EventBus.Unsubscribe(flame); EventBus.Unsubscribe(breadth); ((IDisposable)trace).Dispose(); RulebookEventBus.GlobalRulebookSubscribers.Unsubscribe(meddler); RulebookEventBus.GlobalRulebookSubscribers.Unsubscribe(banner); CavalierChassisProbe.Ride(null, null, null); }
            if (orderFault == "charge-saved") return Saved();
            return new JObject { { "control", new JArray(control, Control()) }, { "steps", rows }, { "events", Events }, { "forced", (JArray)Get(trace, "Forced") }, { "errors", (JArray)Get(trace, "Errors") }, { "mode", Returned() }, { "unused", (int)traceType.GetProperty("Unused", F).GetValue(trace, null) }, { "released", (bool)Get(trace, "DiceReleased") },
                { "units", new JObject(units.Select(u => new JProperty(u.Key, new JObject { { "id", u.Value.UniqueId }, { "blueprint", "Unit:" + u.Value.Blueprint.AssetGuid }, { "body", OrderStubs.Bodies[u.Value.View] } })).ToArray()) }, { "own", own }, { "reports", new JArray(reported.Concat(CockatriceStubs.Faults).ToArray()) } };
        }
        // The mount's armor from a charge effect that came from a save: nobody told the service its mount, the effect's saved origin tells the charge.
        JObject Saved()
        {
            UnitEntityData rider = units["rider"], mount = units["riderMount"], foe = units.First(u => u.Key.StartsWith("t-")).Value; var print = (BlueprintBuff)Print("f36da144a379d534cad8e21667079066"); var rows = new JObject();
            var service = MountedChargePlay.Start(kmc, true);
            try
            {
                // The armor class and the maneuver defense: one value where both hold the same.
                Action<string> read = when =>
                {
                    var defense = MountedChargePlay.Defense(kmc, foe, mount, true, 0); Func<string, string> held = of => string.Join(",", defense[of].Where(row => ((string)row["s"]).Contains(print.AssetGuid)).Select(row => (string)row["v"]));
                    rows[when] = held("armor") == held("maneuver") ? held("armor") : held("armor") + " and " + held("maneuver");
                };
                Func<string, Buff> charged = origin => rider.Descriptor.AddBuff(print, new MechanicsContext(rider, rider.Descriptor, origin == "mounted" ? (BlueprintScriptableObject)print : (BlueprintAbility)Print("c78506dd0e14f7c45a599990e4e65038")), TimeSpan.FromSeconds(6));
                Action over = () => { foreach (var old in rider.Descriptor.Buffs.RawFacts.Where(f => ReferenceEquals(f.Blueprint, print)).ToArray()) CavalierChassisProbe.Put(old, "Active", false); };
                // The product adopts a saved pair where it mounts again; the last two read no defense before the dismount.
                foreach (string row in new[] { "mounted", "foot", "mounted adopted", "foot adopted" })
                {
                    string origin = row.Split(' ')[0], when = row.EndsWith(" adopted") ? "adopted" : "";
                    over(); var effect = charged(origin);
                    if (when == "adopted") { MountedChargePlay.Adopt(kmc, rider, mount); Ride(false); read(origin + " adopted"); continue; }
                    Ride(true); read(origin + " ridden"); Ride(false); read(origin + " dismounted"); CavalierChassisProbe.Put(effect, "Active", false); read(origin + " over");
                }
                // An effect of a charge on foot beside it, in both orders.
                foreach (string first in new[] { "foot", "mounted" })
                    foreach (bool adopted in new[] { true, false })
                    {
                        over(); Buff own = charged("mounted"), other = charged("foot"); var facts = rider.Descriptor.Buffs.RawFacts; facts.Remove(own); facts.Remove(other);
                        foreach (var effect in first == "foot" ? new[] { other, own } : new[] { own, other }) { facts.Add(effect); CavalierChassisProbe.Put(effect, "Active", true); }
                        if (adopted) { MountedChargePlay.Adopt(kmc, rider, mount); Ride(false); } else Ride(true);
                        read(first + " first " + (adopted ? "adopted" : "ridden"));
                    }
            }
            finally { MountedChargePlay.Stop(service); CavalierChassisProbe.Ride(null, null, null); }
            return new JObject { { "saved", rows } };
        }
        static JObject Returned() { return new JObject { { "turnBased", OrderStubs.TurnBased }, { "modeRestored", true }, { "autoEndRestored", true } }; }
        void Wait(JObject step, string on)
        {
            double within = (double?)step["within"] ?? 40, count = (double?)step["count"] ?? 1; int since = step["since"] == null ? Events.Count : starts[(string)step["since"]]; Func<bool> done = null;
            switch ((string)step["for"])
            {
                case "seconds":
                    if (OrderStubs.TurnBased && OrderStubs.Fighting) throw new InvalidOperationException("Step " + step["id"] + " waited in vain: game time stands still inside a turn");
                    if (orderFault != "casts-together") Pass(count); return;
                case "ready": if (orderFault != "main-unwaited" || on != "main") Ready(on, false, true); return;
                case "idle": for (int i = 0; i < count; i++) Pass(0.03); return;
                case "turn": TurnTo(on); return;
                case "event": done = () => Events.Skip(since).Count(e => (string)e["k"] == (string)step["event"] && ((string)e["by"] == on || (string)e["unit"] == on)) >= count; break;
                case "condition": done = () => ((bool?)step["present"] != false) == Lies(units[on], (string)step["condition"]); break;
                case "fact": var fact = (BlueprintFact)Print(step["fact"]); var caster = step["caster"] == null ? null : units[(string)step["caster"]]; done = () => ((bool?)step["present"] != false) == (fact is BlueprintFeature ? units[on].Descriptor.Progression.Features.HasFact(fact) : units[on].Descriptor.Buffs.Enumerable.Any(b => ReferenceEquals(b.Blueprint, fact) && (caster == null || ReferenceEquals(b.Context.MaybeCaster, caster)))); break;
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
        Trait(n, "ced0f4e5d02d5914a9f9ff74acacf26d", "ImmunityToCritical", New<AddImmunityToCriticalHits>("$AddImmunityToCriticalHits"));
        var shaken = (BlueprintBuff)n.ById["25ec6cb6ab1845c48a95f9c20b034220"]; var frightened = New<BlueprintBuff>("Frightened"); var fright = New<AddCondition>("$Frightened"); fright.Condition = UnitCondition.Frightened; frightened.ComponentsArray = new BlueprintComponent[] { fright }; n.Add("f08a7239aa961f34c8301518e71d4cdf", frightened);
        // The native Persuasion ability, whose action Daunting Success borrows, gives these two (PersuasionUseAbility).
        foreach (var run in ((BlueprintAbility)n.ById[(string)Get(K("KingmakerMountedCombat.Integration.CavalierFlameBlueprints"), "DemoralizeGuid")]).ComponentsArray.OfType<AbilityEffectRunAction>()) foreach (var act in run.Actions.Actions.OfType<Demoralize>()) { act.Buff = shaken; act.GreaterBuff = frightened; }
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
    public static string PlayOrderPlan(Assembly product, string text, string fault) { return PlayOrderPlan(product, text, fault, ""); }
    public static string PlayOrderPlan(Assembly product, string text, string fault, string loaded)
    { return PlayOrderPlan(product, text, fault, loaded, false); }
    public static string PlayOrderPlan(Assembly product, string text, string fault, string loaded, bool minimalOwner)
    {
        CockatriceStart(product); orderFault = fault ?? ""; unseenAt = ""; OrderStubs.Unseeing.Clear(); OrderStubs.Slope = orderFault == "slope" ? 0.5f : 0f; OrderStubs.Chance = null; if (orderFault.Contains("@")) { unseenAt = orderFault.Split('@')[1]; orderFault = orderFault.Split('@')[0]; } if (orderFault.StartsWith("seed-")) { OrderStubs.Chance = new Random(int.Parse(orderFault.Substring(5))); orderFault = ""; } reported.Clear(); CockatriceStubs.Faults.Clear(); swordLog.Clear(); field.Clear(); const string owner = "kmc.test.cavalier.orderworld"; var plan = JObject.Parse(text);
        OrderStubs.TurnBased = OrderStubs.Fighting = false; OrderStubs.Current = null; OrderStubs.Hands.Clear(); OrderStubs.Party.Clear(); OrderStubs.Kits.Clear(); OrderStubs.Bodies.Clear(); Ground.Clear(); double heading = orderFault.StartsWith("lane-") ? int.Parse(orderFault.Substring(5)) * Math.PI / 180 : 0; OrderStubs.Along = new UnityEngine.Vector3((float)Math.Sin(heading), 0f, (float)Math.Cos(heading)); ridden = ridingIt = null;
        Type service = K("KingmakerMountedCombat.Integration.CavalierChallengeService"), patches = K("KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods"), liege = K("KingmakerMountedCombat.Integration.CavalierLionLiege"), cockatrice = K("KingmakerMountedCombat.Integration.CavalierCockatrice");
        var harmony = HarmonyInstance.Create(owner); FieldInfo instance = typeof(Game).GetField("s_Instance", F); BlueprintBuff mark = null; PropertyInfo chosen = typeof(Kingmaker.UI.Selection.SelectionManager).GetProperty("Instance"); object manager = chosen.GetValue(null, null);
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
            old(Native(typeof(Game), "get_BlueprintRoot"), "RootOf"); old(typeof(UnitPartConcealment).GetMethods(F).Single(m => m.Name == "Calculate"), "Concealed"); old(Native(typeof(UnitCombatState), "get_IsFlanked"), "False");
            old(Native(difficulty, "get_CritsOnParty"), "Crits"); old(Native(difficulty, "get_StatsAdjustmentsType"), "Adjust"); old(Native(difficulty, "get_TrueDeath"), "True"); old(Native(typeof(UnitEntityView), "get_IsGetUp"), "False"); old(Native(typeof(UnitEntityView), "HandleDamage"), "Skip");
            old(Native(entity, "get_IsPlayerFaction"), "False"); old(Native(typeof(UnitDescriptor), "get_IsPlayerFaction"), "False"); old(Native(entity, "get_IsPlayersEnemy"), "False"); old(typeof(UnitDescriptor).GetMethod("ToString"), "Words"); old(typeof(UnitCommand).GetMethod("ToString"), "Words"); old(typeof(TargetWrapper).GetMethod("ToString"), "Words");
            MountedChargePlay.Stub(harmony); own(Native(entity, "IsEnemy"), "Hostile"); own(Native(entity, "IsAlly"), "Friendly"); stub(Native(entity, "get_HasMotionThisTick"), typeof(Ground), "Motion"); old(Native(typeof(EntityDataBase), "get_IsInGame"), "True"); old(typeof(EntityDataBase).GetProperty("IsVisibleForPlayer", F).DeclaringType.GetProperty("IsVisibleForPlayer").GetGetMethod(true), "True"); own(Native(entity, "GetFirstWeapon"), "Weapon"); own(Native(typeof(UnitEntityView), "get_Corpulence"), "Body"); own(Native(typeof(UnitEngagementExtension), "IsEngage"), "Engages"); own(Native(typeof(Kingmaker.Designers.GameHelper), "IsUnitInRange"), "Near");
            own(entity.GetMethod("HasLOS", F, null, new[] { entity }, null), "Looks"); old(Native(typeof(UnitState), "get_CanAct"), "Acts"); own(Native(typeof(UnitState), "UpdateStatusEffect"), "Marked"); old(Native(typeof(UnitState), "get_IsHelpless"), "False"); old(typeof(UnitGroupMemory).GetMethod("Contains", new[] { entity }), "True"); old(Native(entity, "get_Memory"), "MemoryOf");
            old(Native(typeof(UnitCombatEngagementController), "TickUnit"), "Skip"); old(Native(entity, "get_AreHandsBusyWithAnimation"), "False"); old(Native(typeof(Game), "get_IsPaused"), "False"); old(Native(typeof(UnitCommand), "get_IsUnitEnoughClose"), "True"); old(Native(typeof(UnitCommand), "TurnToTarget"), "Skip"); old(Native(typeof(UnitAttackOfOpportunity), "OnRun"), "Skip");
            old(Native(typeof(Kingmaker.Controllers.Units.UnitStealthExtension), "InStealthFor"), "False"); old(Native(entity, "CanAttack"), "True"); old(Native(entity, "UpdateGroup"), "Skip"); old(Native(typeof(UnitEntityView), "HideOffWeapon"), "Skip"); old(Native(hands, "IsUpdateScheduledFor"), "False"); own(Native(typeof(ItemEntityWeapon), "get_HoldInTwoHands"), "Two"); own(Native(typeof(RuleCalculateBaseCMB), "OnTrigger"), "AsAttack"); own(Native(typeof(RuleAttackRoll), "OnTrigger"), "Bonus");
            own(Native(typeof(CombatController), "IsInTurnBasedCombat"), "Mode"); own(Native(typeof(CombatController), "get_CurrentUnit"), "Turn"); own(Native(typeof(CombatController), "get_TurnStartTime"), "Start"); stub(typeof(Fact).GetMethod("get_Name", F), typeof(CavalierChassisProbe), "SixthFactName");
            old(Native(typeof(UnitEngagementExtension), "GetThreatHand"), "Threat"); old(Native(typeof(BlueprintAbility), "get_IsFullRoundAction"), "False"); stub(Native(typeof(UnitCombatState), "ShouldAttackOnDisengage"), typeof(CavalierChassisProbe), "Leaves");

            Type engine = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost"); own(engine.GetMethod("PlanLanePoint", F), "LanePoint"); own(engine.GetMethod("PlanMountOf", F), "MountFor"); own(engine.GetMethod("PlanOnSurface", F), "Height"); own(engine.GetMethod("PlanReady", F), "AtOnce"); own(Native(typeof(UnitCommands), "get_Empty"), "NoneLeft"); own(typeof(UnitCommands).GetMethod("Contains", new[] { typeof(UnitCommand) }), "OwnOrder");
            old(typeof(Kingmaker.UI.Selection.SelectionManager).GetMethod("SelectUnit", F), "Skip"); own(typeof(Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler).GetMethod("MoveSelectedUnitsToPoint", new[] { typeof(UnityEngine.Vector3), typeof(bool) }), "Ordered");
            chosen.GetSetMethod(true).Invoke(null, new[] { System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.UI.Selection.SelectionManager)) });

            orderCalls.Clear(); Action<string, Type, string> call = (from, type, to) => orderCalls[from] = type.GetMethod(to, F);
            call("Fact.InitializeLogicInternal", typeof(CockatriceStubs), "Components"); call("Fact.Dispose", typeof(CockatriceStubs), "Disposed"); call("ModifiableValueArmorClass.SelectMissReason", typeof(CockatriceStubs), "Missed"); call("UnitCommand.TickApproaching", typeof(CockatriceStubs), "NoApproach"); call("Buff.SpawnParticleEffect", typeof(CockatriceStubs), "NoParticles");
            call("ModifiableValue.AddModifier", typeof(OrderStubs), "Named"); call("Dice.D", typeof(OrderStubs), "Formula"); call("ActionList.Run", typeof(CavalierChassisProbe), "RunActions"); call("ConditionsChecker.Check", typeof(CavalierChassisProbe), "HoldsAll"); call("RuleSkillCheck..ctor", typeof(CavalierChassisProbe), "Checked"); call("HitPlayer.PlayDamageHit", typeof(CavalierChassisProbe), "NoHit");
            BreadthCalls(stub, call, calls); FlameWorld.Install(stub, calls, call, game);
            foreach (MethodBase caller in new MethodBase[] { facts.GetConstructor(F & ~BindingFlags.Static, null, new[] { typeof(BlueprintFact), facts }, null), typeof(FactCollection).GetMethod("RemoveFact", F, null, new[] { facts }, null), typeof(FactCollection).GetMethod("RemoveFact", F, null, new[] { typeof(BlueprintFact) }, null), Native(typeof(RuleAttackRoll), "OnTrigger"),
                Native(typeof(Kingmaker.Controllers.Units.UnitActionController), "TickCommand"), Native(typeof(Buff), "Activate"), Native(typeof(ModifiableValueArmorClass), "UpdateInternalModifiers"), Native(typeof(ModifiableValueInitiative), "UpdateInternalModifiers"), Native(typeof(ModifiableValueHitPoints), "UpdateInternalModifiers"), Native(typeof(AddStatBonus), "OnTurnOn"), Native(typeof(AddContextStatBonus), "OnTurnOn"),
                Native(typeof(RuleRollDice), "Roll"), Native(typeof(RuleRollD20), "Roll"), typeof(RuleCalculateDamage).GetMethod("Roll", F), Native(typeof(RuleDealDamage), "OnTrigger"), typeof(ContextActionSavingThrow).GetMethod("RunAction", F), typeof(AbilityEffectRunAction).GetMethod("Apply", F), typeof(ContextActionConditionalSaved).GetMethod("RunAction", F), typeof(Conditional).GetMethod("RunAction", F), typeof(SavingThrowBonusAgainstDescriptor).GetMethod("OnEventAboutToTrigger", F) }) calls(caller);
            foreach (MethodBase caller in K("KingmakerMountedCombat.Integration.CavalierClassService").Assembly.GetTypes().Where(t => t.FullName.StartsWith("KingmakerMountedCombat.Integration.Cavalier") && typeof(BlueprintComponent).IsAssignableFrom(t)).SelectMany(t => t.GetMethods(F | BindingFlags.DeclaredOnly)).Where(m => m.GetMethodBody() != null && !m.IsGenericMethodDefinition)
                .Where(m => Adds(m)).Concat(new[] { (MethodBase)Native(typeof(AddStatBonus), "OnTurnOn") })) calls(caller);
            // The product's own patches, registered as production installs them.
            Func<string, HarmonyMethod> hook = name => (HarmonyMethod)K("KingmakerMountedCombat.Integration.MountedPatchController").GetMethod("Registration", F).Invoke(null, new object[] { patches.GetMethod(name, F) });
            if ((string)plan["name"] == "own-save")
            {
                own(patches.GetMethod("PairedBuffTimerActor", F), "OwnTimer");
                harmony.Patch(Native(typeof(BuffCollection), "Tick"), null, null, hook("PairedBuffTimerTranspiler"));
            }
            harmony.Patch(Native(typeof(RuleAttackRoll), "OnTrigger"), null, null, hook("MountedCombatDefenseTranspiler")); harmony.Patch(Native(typeof(RuleAttackRoll), "OnTrigger"), null, null, hook("CavalierRollTranspiler")); harmony.Patch(Native(typeof(RuleCalculateDamage), "OnTrigger"), null, null, hook("CavalierCalculationTranspiler"));
            foreach (var method in new[] { typeof(ContextActionSavingThrow).GetMethod("RunAction", F), typeof(AbilityEffectRunAction).GetMethod("Apply", F) }) harmony.Patch(method, null, null, hook("SaveActionsTranspiler"));
            harmony.Patch(typeof(Demoralize).GetMethod("RunAction", F), null, new HarmonyMethod(patches.GetMethod("CavalierDemoralizePostfix", F)), new HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("OrderCalls", F)));
            harmony.Patch(typeof(UnitCombatEngagementController).GetMethod("ForceAttackOfOpportunity", F), new HarmonyMethod(patches.GetMethod("CavalierForcedOpportunityPrefix", F)), null, null);
            harmony.Patch(Native(typeof(UnitAttackOfOpportunity), "OnAction"), null, null, hook("LiegeAttackTranspiler"));
            if (orderFault == "liege-deaf") own(K("KingmakerMountedCombat.Integration.CavalierLiegeRedirect").GetMethod("Redirect", F), "Unheard");
            if (orderFault.StartsWith("liege-f")) foreach (string defect in new[] { "Forgotten", "Unasked" }) own(K("KingmakerMountedCombat.Integration.MountedCombatDefenseService").GetMethod("TrySpendImmediate", F), defect);
            if (orderFault == "request-suppressed") old(typeof(UnitCombatEngagementController).GetMethod("ForceAttackOfOpportunity", F), "Skip");
            harmony.Patch(Native(typeof(UnitCombatEngagementController), "TickUnit"), new HarmonyMethod(patches.GetMethod("EngagementRefreshingPrefix", F)), new HarmonyMethod(patches.GetMethod("EngagementRefreshedPostfix", F)), null); harmony.Patch(typeof(UnitCombatState).GetMethod("AttackOfOpportunity", F), null, new HarmonyMethod(patches.GetMethod("OpportunityRequestPostfix", F)), null);
            harmony.Patch(typeof(UnitCombatEngagementController).GetMethod("Tick", F), new HarmonyMethod(patches.GetMethod("EngagementTickPrefix", F)), new HarmonyMethod(patches.GetMethod("EngagementTickPostfix", F)), hook("ForcedOpportunityTranspiler"));
            harmony.Patch(typeof(UnitCommand).GetMethod("Start", F), new HarmonyMethod(patches.GetMethod("CommandStartPrefix", F)), null, null);
            harmony.Patch(typeof(UnitCommands).GetMethods(F).Single(m => m.Name == "Run" && m.GetParameters().Length == 3), new HarmonyMethod(patches.GetMethod("InternalRunPrefix", F)), null, null);
            harmony.Patch(K("KingmakerMountedCombat.Integration.CavalierLionCourage").GetMethod("OnEventAboutToTrigger", new[] { typeof(RuleRollD20) }), new HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("Silent", F)), null, null); silent = null;
            SixthStart(game, harmony, calls, hook); OwnStart(calls); Archery.Start(text, harmony, game);
            var blade = SwordWeapon(false); Field(CockatriceStubs.Hand, "m_Item", blade); Field(CockatriceStubs.Hand, "m_Active", true);

            cockatriceNatives = NativeLibrary(); cockatriceGraph = Register(cockatriceNatives.ById, cockatriceNatives.All); NativeEffects(cockatriceNatives); Traits(); FlameWorld.Furnish(cockatriceNatives); BreadthEffects(cockatriceNatives); SixthEffects(cockatriceNatives); SixthService(cockatriceNatives); mark = (BlueprintBuff)Get(cockatriceGraph, "ChallengeMark");
            K("KingmakerMountedCombat.Diagnostics.CavalierPlanTrace").GetField("NameOf", F).SetValue(null, (Func<BlueprintScriptableObject, string>)(asset => { string name; return names.TryGetValue(asset, out name) ? name : "unnamed"; }));
            K("KingmakerMountedCombat.Integration.CavalierCombatLog").GetField("Write", F).SetValue(null, (Action<string>)(line => swordLog.Add(line))); K("KingmakerMountedCombat.Integration.CavalierCombatLog").GetField("Read", F).SetValue(null, (Func<Kingmaker.Localization.LocalizedString, string>)(words => "{0}"));
            var session = new object(); var reader = typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(cockatriceGraph.GetType()).Invoke(null, new[] { cockatriceGraph });
            Invoke(service, "Start", new object[] { new Action<string>(reported.Add), reader, new Func<object>(() => session), new Func<IEnumerable<UnitEntityData>>(() => field), new Action<Buff>(b => b.Remove()) });
            Func<UnitEntityData, UnitEntityData> mountOf = unit => ReferenceEquals(unit, ridingIt) ? ridden : null; liege.GetField("MountOf", F).SetValue(null, orderFault == "liege-by-rider" ? unit => null : mountOf); cockatrice.GetField("MountOf", F).SetValue(null, mountOf);
            return new OrderPlay(plan, cockatriceNatives, game, minimalOwner) { Loaded = loaded }.Play().ToString(Newtonsoft.Json.Formatting.None);
        }
        finally
        {
            foreach (var unit in field.ToArray()) foreach (var fact in unit.Descriptor.Progression.Features.RawFacts.Concat(unit.Descriptor.Buffs.RawFacts).ToArray()) if (fact.Active) fact.Deactivate();
            field.Clear(); Archery.Stop(); BreadthStop(); SixthStop(); liege.GetField("MountOf", F).SetValue(null, liegeSeam); cockatrice.GetField("MountOf", F).SetValue(null, cockatriceSeam); Invoke(K("KingmakerMountedCombat.Integration.CavalierOpportunity"), "Clear"); if (mark != null) Invoke(service, "Stop", mark);
            FlameWorld.Remove(); harmony.UnpatchAll(owner); instance.SetValue(null, held); chosen.GetSetMethod(true).Invoke(null, new[] { manager }); orderFault = "";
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
