using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.Localization;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;

// A whole reviewed plan played offline on the compiled product, for the plan readers (scripts/Test-CavalierPlan.ps1). Real here: every
// attack rule from RuleAttackWithWeapon to RuleDealDamage with its weapon statistics, attack bonus, armor class, confirmation, preparation and
// calculation, the maneuver, its CMB and CMD, the save and the duration; the unit statistics and conditions; the product's charge strike, its
// transpiled call sites, Mighty Charge and both capstones; and the engine's own trace, dice, state rows and target fitting. Stubbed by name:
// the engine's random number, movement, views, the buff collection, the scheduling of commands and the level-ups. Not native evidence.
public static partial class CavalierChargeProbe
{
    static readonly Dictionary<object, string> assetNames = new Dictionary<object, string>();
    static readonly Dictionary<UnitEntityData, ItemEntityWeapon> hands = new Dictionary<UnitEntityData, ItemEntityWeapon>();
    static readonly Dictionary<string, MethodInfo> redirected = new Dictionary<string, MethodInfo>();
    static BlueprintFeature chargeBlueprint;
    static string planFault = "";
    static Buff stagger;

    // ---- stubs of the unloaded world
    public static string NameOf(BlueprintScriptableObject asset) { string name; return assetNames.TryGetValue(asset, out name) ? name : "unnamed"; }
    // The engine's random number: always the upper middle face. Same shape as the native method, its counted-down argument included.
    public static int PlanDie(int rolls, DiceType dice) { int sum = 0; while (rolls-- > 0) sum += dice.Sides() / 2 + 1; return sum; }
    public static int PlanFormula(DiceFormula formula) { return PlanDie(formula.Rolls, formula.Dice); }
    public static Kingmaker.UI.SettingsUI.StatsAdjustmentsType NormalStats(GameDifficulty difficulty) { return Kingmaker.UI.SettingsUI.StatsAdjustmentsType.None; }
    public static bool TrueDeath(GameDifficulty difficulty) { return true; }
    public static bool IsFalse(UnitEntityData unit) { return false; }
    public static bool Hostile(UnitEntityData unit, UnitEntityData other) { return true; }
    public static bool Engages(UnitEntityData unit, UnitEntityData enemy, ref bool __result) { __result = (unit.Position - enemy.Position).magnitude < 3f; return false; }
    public static bool InTheOpen(ref Concealment __result) { __result = Concealment.None; return false; }
    public static bool Never(ref bool __result) { __result = false; return false; }
    public static bool FirstWeapon(UnitEntityData __instance, ref ItemEntityWeapon __result) { __result = hands[__instance]; return false; }
    public static bool FlatFooted(RuleCheckTargetFlatFooted __instance) { Set(__instance, "IsFlatFooted", __instance.Target.Descriptor.State.HasCondition(UnitCondition.LoseDexterityToAC)); return false; }
    public static AttackResult PlainMiss(ModifiableValueArmorClass armor, bool flatFooted, bool touch) { return AttackResult.Miss; }
    // The native overload for a component reads the component's engine name; every caller here passes none.
    public static ModifiableValue.Modifier NoSource(ModifiableValue stat, int value, GameLogicComponent source, ModifierDescriptor descriptor) { return stat.AddModifier(value, (Fact)null, null, descriptor); }
    public static void NoHitEffect(RuleDealDamage damage) { }
    public static bool OneHand(ItemEntityWeapon __instance, ref bool __result) { __result = __instance.Blueprint.IsTwoHanded; return false; }
    // The native buff of a capstone: its condition through the target's own state, and the native notice.
    public static bool PlanBuff(UnitDescriptor _this, BlueprintBuff blueprint, MechanicsContext parentContext, TimeSpan? duration, ref Buff __result)
    {
        var condition = blueprint == stunned ? UnitCondition.Stunned : UnitCondition.Staggered; var held = ((FactCollection)_this.Buffs).RawFacts;
        var buff = Blank<Buff>(); Set(buff, "Blueprint", blueprint); Set(buff, "Owner", _this); Set(buff, "m_Context", parentContext.CloneFor(blueprint, _this)); Set(buff, "m_EndTime", (TimeSpan?)(Game.Instance.Player.GameTime + duration.Value));
        held.Add(buff);
        if (planFault != "no-condition") _this.State.AddCondition(condition);
        EventBus.RaiseEvent<IUnitBuffHandler>(h => h.HandleBuffDidAdded(buff));
        if (planFault == "brief-condition") { _this.State.RemoveCondition(condition); held.Remove(buff); EventBus.RaiseEvent<IUnitBuffHandler>(h => h.HandleBuffDidRemoved(buff)); }
        if (blueprint == staggered) stagger = buff;
        __result = buff; return false;
    }
    // The one round of Staggered running out while the charge step still lasts: as the engine ends it, and three ways it must not be read as that.
    static void RunOut(Action<double> pass)
    {
        if (stagger == null || Array.IndexOf(new[] { "natural-expiry", "late-expiry", "suppressed-condition", "late-suppression", "early-removal", "shortened-condition", "clipped-condition", "permanent-condition", "surviving-condition" }, planFault) < 0) return;
        var buff = stagger; stagger = null; var state = buff.Owner.State;
        if (planFault == "shortened-condition") { Set(buff, "m_EndTime", (TimeSpan?)(Game.Instance.Player.GameTime + TimeSpan.FromSeconds(3))); return; }
        if (planFault == "clipped-condition") { Set(buff, "m_EndTime", (TimeSpan?)(Game.Instance.Player.GameTime + TimeSpan.FromSeconds(5.53))); return; }
        if (planFault == "permanent-condition") { pass(5.75); Set(buff, "m_EndTime", null); return; }
        pass(planFault == "suppressed-condition" ? 1 : planFault == "late-suppression" || planFault == "early-removal" ? 5.53 : planFault == "late-expiry" ? 6.3 : 6);
        if (planFault != "surviving-condition") state.RemoveCondition(UnitCondition.Staggered);
        if (planFault == "suppressed-condition") pass(5);
        if (planFault == "late-suppression") pass(0.53);
        ((FactCollection)buff.Owner.Buffs).RawFacts.Remove(buff); EventBus.RaiseEvent<IUnitBuffHandler>(h => h.HandleBuffDidRemoved(buff));
    }
    // Every call of a listed getter or of the engine's die inside the patched native methods goes to its stub: small getters are compiled
    // into their callers, where a patch of the getter itself is never reached.
    public static IEnumerable<CodeInstruction> Redirect(IEnumerable<CodeInstruction> code)
    {
        foreach (var i in code)
        {
            var called = i.operand as MethodInfo; MethodInfo to;
            if (called != null && redirected.TryGetValue(called.DeclaringType.Name + "." + called.Name, out to) && to.GetParameters().Length == called.GetParameters().Length + (called.IsStatic ? 0 : 1)) { i.opcode = System.Reflection.Emit.OpCodes.Call; i.operand = to; }
            yield return i;
        }
    }
    static T Called<T>(string name, string guid) where T : BlueprintScriptableObject { var asset = Asset<T>(); assetNames[asset] = name; Set(asset, "m_AssetGuid", guid); return asset; }

    // ---- deliberate defects of other rules, each for one reader refusal
    sealed class Meddler : IGlobalRulebookHandler<RuleCombatManeuver>, IGlobalRulebookHandler<RulePrepareDamage>, IGlobalRulebookHandler<RuleCalculateAttackBonus>
    {
        public UnitEntityData Rider, Mount;
        public void OnEventAboutToTrigger(RuleCombatManeuver evt)
        {
            if (planFault == "refund") Rider.CombatState.Cooldown.StandardAction = 0f;
            if (planFault == "free-move") foreach (var unit in new[] { Rider, Mount }) Set(unit, "m_Position", unit.Position + new UnityEngine.Vector3(1.5f, 0f, 0f));
        }
        public void OnEventDidTrigger(RuleCombatManeuver evt) { }
        public void OnEventAboutToTrigger(RulePrepareDamage evt)
        {
            if (planFault == "target-bonus") evt.DamageBundle.Last().AddBonusTargetRelated(5);
            if (evt.Initiator == Rider && planFault == "mastery-rider" && delivered.IsCharge) evt.DamageBundle.WeaponDamage.AddBonus(Rider.Stats.Strength.Bonus - Mount.Stats.Strength.Bonus);
            if (evt.Initiator == Rider && planFault == "mastery-always" && !delivered.IsCharge) evt.DamageBundle.WeaponDamage.AddBonus(Mount.Stats.Strength.Bonus);
            if (planFault == "extra-damage") evt.DamageBundle.Add(new EnergyDamage(new DiceFormula(1, DiceType.D4), DamageEnergyType.Cold));
        }
        public void OnEventDidTrigger(RulePrepareDamage evt) { }
        public void OnEventAboutToTrigger(RuleCalculateAttackBonus evt) { }
        public void OnEventDidTrigger(RuleCalculateAttackBonus evt) { if (planFault == "any-doubled" && delivered != null) delivered.WeaponStats.DoubleCriticalEdge = true; }
    }
    static RuleAttackWithWeapon delivered;

    sealed class PlanWorld
    {
        readonly Dictionary<string, UnitEntityData> units = new Dictionary<string, UnitEntityData>();
        readonly HashSet<string> removed = new HashSet<string>();
        readonly Dictionary<ItemEntityWeapon, WeaponEnergyDamageDice> flames = new Dictionary<ItemEntityWeapon, WeaponEnergyDamageDice>();
        readonly JObject plan; readonly Type traceType; readonly Player player; readonly ItemEntityWeapon sword, spear, plain; readonly Meddler meddler;
        object trace; int frame = 500; UnitAttack delivering; GameLogicComponent extra; bool capstone, mastered;

        public PlanWorld(JObject plan, Game game)
        {
            this.plan = plan; player = game.Player; traceType = K("Diagnostics.CavalierPlanTrace");
            foreach (string name in new[] { "rider", "riderMount", "owner", "ownerMount", "main" }) Add(name, name.EndsWith("Mount") ? 0.9f : 0.5f, 0f);
            units["riderMount"].Stats.Strength.BaseValue = 22;   // not the rider's own, so that the one cannot stand for the other
            sword = Make("LongswordFlamingPlus1", 19, DamageCriticalModifierType.X2, WeaponCategory.Longsword, false, true); spear = Make("LongspearFlamingPlus1", 20, DamageCriticalModifierType.X3, WeaponCategory.Longspear, true, true);
            plain = Make("StandardLongsword", 19, DamageCriticalModifierType.X2, WeaponCategory.Longsword, false, false); Hold(plain);
            chargeFeature = Grant(units["rider"], chargeBlueprint, null); Grant(units["rider"], mightyBlueprint, null); Toggle("Off"); Level((int)plan["actors"]["rider"]["level"]);
            meddler = new Meddler { Rider = units["rider"], Mount = units["riderMount"] };
        }

        void Add(string name, float body, float x)
        {
            var unit = Unit("00000000-0000-4000-8000-" + (units.Count + 1).ToString("d12"), body, x); var d = unit.Descriptor;
            Set(d, "State", new UnitState(d)); Set(d, "m_Parts", new UnitPartsManager(d)); var stats = new CharacterStats(d); Set(d, "Stats", stats);
            stats.Strength.BaseValue = 18; stats.Dexterity.BaseValue = 14; stats.Constitution.BaseValue = 14; stats.Wisdom.BaseValue = 10; stats.HitPoints.BaseValue = 200; stats.Reach.BaseValue = 5;
            Set(unit, "CombatState", new UnitCombatState(unit)); unit.CombatState.AttackOfOpportunityCount = 1; Set(unit, "Commands", new UnitCommands(unit)); Set(unit, "HoldingState", Blank(typeof(EntityDataBase).GetProperty("HoldingState").PropertyType));
            object resources = Blank(typeof(UnitDescriptor).GetField("Resources", F).FieldType); Set(resources, "m_Resources", Activator.CreateInstance(resources.GetType().GetField("m_Resources", F).FieldType)); Set(d, "Resources", resources);
            Set(d, "ActivatableAbilities", Collection(typeof(ActivatableAbilityCollection))); units.Add(name, unit);
        }
        Feature Grant(UnitEntityData unit, BlueprintFeature blueprint, GameLogicComponent part)
        {
            var fact = Blank<Feature>(); Set(fact, "Blueprint", blueprint); Set(fact, "Active", true); Set(fact, "Owner", unit.Descriptor); var parts = new List<GameLogicComponent>(); Set(fact, "m_Components", parts);
            if (!ReferenceEquals(part, null)) { Set(part, "Owner", unit.Descriptor); part.Fact = fact; parts.Add(part); }
            Facts(unit).Add(fact); return fact;
        }
        ItemEntityWeapon Make(string name, int edge, DamageCriticalModifierType critical, WeaponCategory category, bool both, bool flaming)
        {
            var weapon = Weapon(edge, WeaponReachFeet); var type = weapon.Blueprint.Type; Set(type, "Category", category); Set(type, "m_CriticalModifier", critical); Set(type, "m_IsTwoHanded", both); Set(type, "m_BaseDamage", new DiceFormula(1, DiceType.D8));
            var damage = new DamageTypeDescription { Type = DamageType.Physical };
            if (category == WeaponCategory.Longsword) damage.Physical.Form = PhysicalDamageForm.Slashing;
            Set(type, "m_DamageType", damage); var visual = Blank<WeaponVisualParameters>(); Set(visual, "m_Projectiles", new BlueprintProjectile[0]); Set(type, "m_VisualParameters", visual); Set(weapon.Blueprint, "m_VisualParameters", visual);
            assetNames[weapon.Blueprint] = name; Set(weapon.Blueprint, "m_AssetGuid", name == "LongswordFlamingPlus1" ? "308494efb0fdf5c4a9043abb4ea49893" : "offline"); Set(weapon.Blueprint, "m_Size", Size.Medium); foreach (UnityEngine.Object asset in new UnityEngine.Object[] { weapon.Blueprint, type }) typeof(UnityEngine.Object).GetField("m_CachedPtr", F).SetValue(asset, new IntPtr(1));
            if (flaming) { var fire = Blank<WeaponEnergyDamageDice>(); fire.Element = DamageEnergyType.Fire; fire.EnergyDamageDice = new DiceFormula(planFault == "double-fire" ? 2 : 1, DiceType.D6); Set(fire, "Owner", weapon); flames[weapon] = fire; }
            return weapon;
        }
        void Hold(ItemEntityWeapon weapon)
        {
            var rider = units["rider"]; var mine = RulebookEventBus.InitiatorRulebookSubscribers.Sure(rider); ItemEntityWeapon old;
            if (hands.TryGetValue(rider, out old) && flames.ContainsKey(old)) mine.Unsubscribe(flames[old]);
            Set(weapon, "Wielder", rider.Descriptor); hands[rider] = weapon; if (flames.ContainsKey(weapon)) mine.Subscribe(flames[weapon]);
        }
        void Level(int to)
        {
            var rider = units["rider"]; cavalierLevel = to; rider.Stats.BaseAttackBonus.BaseValue = to; Set(rider.Descriptor.Progression, "CharacterLevel", to);
            if ((string)plan["actors"]["rider"]["order"] == "Sword" && to >= 8 && !mastered && planFault != "mastery-none") { mastered = true; for (int i = planFault == "mastery-twice" ? 2 : 1; i > 0; i--) Master(); }
            if (to < 20 || capstone) return;
            capstone = true; Grant(rider, capstoneBlueprint, null);
            foreach (var part in capstoneBlueprint.ComponentsArray.OfType<GameLogicComponent>()) { extra = (GameLogicComponent)Blank(part.GetType()); Set(extra, "Owner", rider.Descriptor); RulebookEventBus.GlobalRulebookSubscribers.Subscribe((IGlobalRulebookSubscriber)extra); }
        }
        // Mounted Mastery, the product's own component on a live feature of the rider: what the Order of the Sword adds to every qualifying charge from level 8.
        void Master()
        {
            var part = (GameLogicComponent)Blank(K("Integration.CavalierMountedMastery")); Grant(units["rider"], Called<BlueprintFeature>("CavalierMountedMasteryFeature", "736c725e71be0b2aa099faf413b5fc9c"), part);
            RulebookEventBus.InitiatorRulebookSubscribers.Sure(units["rider"]).Subscribe((IInitiatorRulebookSubscriber)part);
        }
        // The native pair as the product's own components ask for it.
        static void Pair(UnitEntityData rider, UnitEntityData mount)
        {
            typeof(CavalierChassisProbe).GetField("kmc", F).SetValue(null, kmc); typeof(CavalierChassisProbe).GetMethod("Ride", F, null, new[] { typeof(UnitEntityData), typeof(UnitEntityData), typeof(string) }, null).Invoke(null, new object[] { rider, mount, "Mounted" });
        }
        void Toggle(string to)
        {
            var all = ((FactCollection)units["rider"].Descriptor.ActivatableAbilities).RawFacts; all.Clear();
            foreach (var toggle in new[] { tripToggle, pushToggle })
            {
                bool on = to == (ReferenceEquals(toggle, tripToggle) ? "Trip" : "BullRush"); var ability = Blank<ActivatableAbility>();
                Set(ability, "Blueprint", toggle); Set(ability, "Owner", units["rider"].Descriptor); Set(ability, "m_IsOn", on); Set(ability, "IsRunning", on); all.Add(ability);
            }
        }
        static void Place(UnitEntityData unit, float x) { Set(unit, "m_Position", new UnityEngine.Vector3(x, 0f, 0f)); }
        UnitCommand OrderOf(RuleAttackWithWeapon attack) { return delivering != null && ReferenceEquals(delivering.LastAttackRule, attack) ? delivering : null; }
        string Who(UnitEntityData unit) { return units.Where(u => ReferenceEquals(u.Value, unit)).Select(u => u.Key).FirstOrDefault(); }
        JToken State(string name) { return (JToken)traceType.GetMethod("State", F).Invoke(trace, new object[] { units[name] }); }
        JArray Events { get { return (JArray)Read(trace, "Events"); } }
        static int Id(object value) { return (int)K("Diagnostics.CavalierPlanTrace").GetMethod("Id", F).Invoke(null, new[] { value }); }
        void Pass(double seconds)
        {
            frame += (int)(seconds * 60); player.GameTime += TimeSpan.FromSeconds(seconds);
            foreach (var unit in units.Values)
            {
                var c = unit.CombatState.Cooldown; c.StandardAction = Math.Max(0f, c.StandardAction - (float)seconds); c.MoveAction = Math.Max(0f, c.MoveAction - (float)seconds);
                unit.Descriptor.State.Prone.Active = unit.Descriptor.State.Prone.ShouldBeActive;
                var push = unit.Get<UnitPartForceMove>(); if (push == null) continue;
                foreach (var chunk in push.Chunks) Place(unit, unit.Position.x + chunk.Dir.x * (chunk.MaxDistance ?? 0f));
                unit.Descriptor.Remove<UnitPartForceMove>();
            }
        }

        void Spawn(JObject step, JObject result)
        {
            string name = (string)step["as"]; var spec = (JObject)plan["targets"][(string)step["target"]]; Add(name, 0.5f, 9f); var unit = units[name]; var theirs = RulebookEventBus.TargetRulebookSubscribers.Sure(unit);
            unit.Stats.HitPoints.BaseValue = (int)spec["hp"]; unit.Stats.BaseAttackBonus.BaseValue = 2; unit.Stats.Strength.BaseValue = 14; var features = new JArray(); result["injected"] = new JObject { { "fit", spec["fit"] } };
            foreach (string fact in (spec["facts"] as JArray ?? new JArray()).Select(f => (string)f))
            {
                features.Add("fact:" + fact); var blueprint = Called<BlueprintFeature>("fact", fact);
                if (fact.StartsWith("ced0f4e5")) { var part = Blank<AddImmunityToCriticalHits>(); Grant(unit, blueprint, part); theirs.Subscribe(part); }
                else if (fact.StartsWith("783c4048")) { var part = Blank<ManeuverImmunity>(); part.Type = CombatManeuver.BullRush; if (planFault != "no-immunity") { Grant(unit, blueprint, part); theirs.Subscribe(part); } }
                else if (fact.StartsWith("c1b26f97")) unit.Descriptor.State.AddConditionImmunity(UnitCondition.Prone);
                else if (fact == "fc7534e93c85c5344841bcfacb565e32")
                {
                    var dr = Reduction(unit, 5, false); var part = Resistance(dr);
                    part.BypassedByForm = true; part.Form = PhysicalDamageForm.Bludgeoning;
                    Grant(unit, blueprint, part);
                    if (planFault != "missing-dr") theirs.Subscribe((ITargetRulebookSubscriber)dr);
                    result["injected"]["facts"] = spec["facts"];
                }
                else throw new InvalidOperationException("Unknown native fact " + fact);
            }
            if (planFault == "reduction") theirs.Subscribe((ITargetRulebookSubscriber)Reduction(unit, 5, false));
            try { K("Diagnostics.RuntimeAutomationHost").GetMethod("PlanFit", F).Invoke(null, new object[] { units["rider"], unit, spec["fit"], result }); } catch (TargetInvocationException error) { throw error.InnerException; }
            result["target"] = new JObject { { "name", name }, { "id", unit.UniqueId }, { "hostile", true }, { "noLoot", true }, { "noXp", true }, { "canProne", !unit.Descriptor.State.HasConditionImmunity(UnitCondition.Prone) }, { "features", features } };
        }

        void Phase(UnitCommand command, bool start)
        {
            Set(command, "Type", UnitCommand.CommandType.Standard); if (!start) Set(command, "Result", UnitCommand.ResultType.Success);
            if (start) ((IUnitCommandStartHandler)trace).HandleUnitCommandDidStart(command); else ((IUnitCommandEndHandler)trace).HandleUnitCommandDidEnd(command);
        }
        // The product hands a finished mounted charge on to the mount: one ordinary attack by a command of its own, or none and why.
        // With a blow the mount strikes beside the rider: its command begins, the rider strikes, then it lands and a waiting bull rush follows.
        bool beside; Action heldPush; Buff effect;
        void FollowThrough(string declared, string target, JObject result, Action blow = null)
        {
            if (declared == null) return;
            var mount = units["riderMount"]; var victim = units[target]; UnitAttack command = null; int from = Events.Count;
            // Where native charges ended (cav04 to cav08): 2.1 m from the foe with a sword, 3.23 to 3.48 m with a longspear, and beyond where it was pushed.
            float reach = 0.9f + 0.7f + 6f.Feet().Meters, gap = Math.Abs(victim.Position.x - mount.Position.x) - Reach - 1.3f + (ReferenceEquals(hands[units["rider"]], spear) ? planFault == "spear-far" || planFault == "follow-reaches" || planFault == "follow-other" ? 3.46f : 3.33f : 2.1f);
            bool within = gap <= reach, strikes = within ? planFault != "follow-lost" : planFault == "follow-reaches"; if (planFault == "follow-misread") within = !within;
            traceType.GetMethod("ArmFollowThrough", F).Invoke(trace, new object[] { mount, (Func<UnitCommand>)(() => command) });
            if (!hands.ContainsKey(mount)) { var bite = Make("Bite1d4", 20, DamageCriticalModifierType.X2, WeaponCategory.Bite, false, false); Set(bite, "Wielder", mount.Descriptor); hands[mount] = bite; }
            for (int n = 0; strikes && n < (planFault == "follow-twice" ? 2 : 1); n++)
            {
                Type pair = K("Integration.MountedPairAttackCommand"); var wrapper = Blank<TargetWrapper>(); Set(wrapper, "Unit", victim); command = (UnitAttack)Blank(pair);
                Set(command, "Target", wrapper); Set(command, "Executor", mount); Set(command, "actionActor", mount); Set(command, "attackTarget", victim); Set(command, "mount", mount);
                Set(command, "deliveredStrikeTargets", new List<UnitEntityData>()); Set(command, "horseBiteHoof", Activator.CreateInstance(pair.GetField("horseBiteHoof", F).FieldType, true));
                FieldInfo attacks = typeof(UnitAttack).GetField("m_AllAttacks", F); var planned = (IList)Activator.CreateInstance(attacks.FieldType); planned.Add(Blank(attacks.FieldType.GetGenericArguments()[0])); attacks.SetValue(command, planned);
                if (planFault != "follow-uncharged") { MountedChargePlay.Order(command, victim); if (planFault != "follow-unplanned") MountedChargePlay.Begin(command, hands[mount]); } if (planFault == "mount-marked-command") command.IsCharge = true;
                Phase(command, true); if (blow != null) blow(); Pass(0.5); mount.CombatState.Cooldown.StandardAction = planFault == "follow-unpaid" ? 0f : 6f; delivering = command;
                command.OverrideAction = () =>
                {
                    delivered = new RuleAttackWithWeapon(mount, victim, hands[mount], 0) { IsFirstAttack = true, IsCharge = command.IsCharge, AttackNumber = 0, AttacksCount = 1 };
                    Set(command, "LastAttackRule", delivered); MountedChargePlay.Before(command, delivered); Rulebook.Trigger(delivered);
                };
                try { pair.GetMethod("OnAction", F).Invoke(command, null); } catch (TargetInvocationException error) { throw new InvalidOperationException("the mount's action", error.InnerException); }
                RunOut(Pass); Act(command); delivering = null;
                if (heldPush != null) { var push = heldPush; heldPush = null; push(); }
                Phase(command, false);
            }
            traceType.GetMethod("Flush", F).Invoke(trace, null); var roll = Events.Skip(from).LastOrDefault(e => (string)e["k"] == "roll" && (string)e["by"] == "riderMount");
            if (planFault == "follow-silent") return;
            result["follow"] = new JObject { { "strike", !strikes ? "skipped" : (bool)roll["hit"] ? "hit" : "miss" }, { "reason", strikes ? null : gap <= reach ? "a newer order" : planFault == "follow-other" ? "the rider's turn ended" : "the target is out of the mount's reach" }, { "command", strikes ? (int?)Id(command) : null }, { "together", blow != null }, { "distance", gap }, { "reach", reach }, { "within", within },
                { "defense", MountedChargePlay.Defense(kmc, victim, mount, true, 0) } };
        }

        void Act(UnitCommand command) { Set(command, "Type", UnitCommand.CommandType.Standard); ((IUnitCommandActHandler)trace).HandleUnitCommandDidAct(command); }
        // The native action of one order: the product's paired command around the native attack rule, at the end of its ride.
        void Deliver(string target, bool charge, JObject result, string follow = null)
        {
            if (effect != null) { Set(effect, "Active", false); effect = null; }   // the round of the charge before is over
            var rider = units["rider"]; var mount = units["riderMount"]; var victim = units[target]; Type pair = K("Integration.MountedPairAttackCommand"); var weapon = hands[rider];
            var wrapper = Blank<TargetWrapper>(); Set(wrapper, "Unit", victim); var command = (UnitAttack)Blank(pair);
            Set(command, "Target", wrapper); Set(command, "Executor", rider); Set(command, "actionActor", rider); Set(command, "attackTarget", victim); Set(command, "mount", mount);
            Set(command, "deliveredStrikeTargets", new List<UnitEntityData>()); Set(command, "horseBiteHoof", Activator.CreateInstance(pair.GetField("horseBiteHoof", F).FieldType, true));
            FieldInfo attacks = typeof(UnitAttack).GetField("m_AllAttacks", F); var planned = (IList)Activator.CreateInstance(attacks.FieldType); for (int i = 0; i < 2; i++) planned.Add(Blank(attacks.FieldType.GetGenericArguments()[0])); attacks.SetValue(command, planned);
            traceType.GetMethod("ArmAttack", F).Invoke(trace, new object[] { rider, victim, (Func<UnitCommand>)(() => command) });
            if (charge)
            {
                Place(rider, victim.Position.x - Reach - 1.3f); Place(mount, victim.Position.x - Reach - 1.3f);
                object scope = Activator.CreateInstance(effects, F, null, new object[] { command, rider, mount, victim, 7L, chargeFeature, (Func<bool>)(() => true), (Func<Action, bool>)(push => { if (!beside) return false; heldPush = push; return true; }) }, null);
                var root = Blank<Buff>(); Set(root, "Blueprint", Called<BlueprintBuff>("ChargeBuff", "f36da144a379d534cad8e21667079066")); Set(root, "Owner", rider.Descriptor); Set(root, "Active", true); MountedChargePlay.Carry(kmc, root, mount); effect = root; effects.GetMethod("Capture", F).Invoke(scope, new object[] { root }); Set(command, "Strike", scope);
                var spell = Blank<AbilityData>(); Set(spell, "Blueprint", Called<BlueprintAbility>("KMC_MountedChargeAbility", "d79eaec224a7a832e738eb81baef9d49")); Set(spell, "Caster", rider.Descriptor);
                var shell = Blank<UnitUseAbility>(); Set(shell, "Executor", rider); Set(shell, "Target", wrapper); Set(shell, "Spell", spell); Act(shell);
                // The ability is what a charge costs: native charges it in the same frame, before anything else happens.
                rider.CombatState.Cooldown.StandardAction = planFault == "charge-free" ? 0f : 6f; traceType.GetMethod("Flush", F).Invoke(trace, null);
                result["command"] = Id(shell); result["order"] = Id(command); result["mounted"] = true; result["mountPounce"] = false;
            }
            // A preference that is no longer what the player set when the strike lands.
            var toggles = ((FactCollection)rider.Descriptor.ActivatableAbilities).RawFacts.Cast<ActivatableAbility>().Where(a => a.IsOn).ToArray(); bool control = new[] { "t-tripimmune", "t-tripmiss", "t-rushimmune", "t-rushmiss", "t-tripfails" }.Contains(target) && (target != "t-tripfails" || !charge);
            if (control && (planFault == "stopped-preference" || planFault == "lost-preference")) foreach (var toggle in toggles) { Set(toggle, "IsRunning", false); if (planFault == "lost-preference") Set(toggle, "m_IsOn", false); }
            // The strike of a charge pays nothing itself (native IgnoreCooldown); any other pays its standard action.
            Pass(0.5); if (charge) command.IgnoreCooldown(); else rider.CombatState.Cooldown.StandardAction = 6f;
            rider.CombatState.Cooldown.MoveAction = charge ? 3f : 0f; delivering = command;
            Action<int> swing = number =>
            {
                command.OverrideAction = () =>
                {
                    delivered = new RuleAttackWithWeapon(rider, victim, weapon, 0) { IsFirstAttack = number == 0, IsCharge = charge, AttackNumber = number, AttacksCount = 1 };
                    if (planFault == "redirected" && charge) { delivered.ReplaceTarget = true; delivered.NewTarget = units["main"]; }
                    Set(command, "LastAttackRule", delivered); MountedChargePlay.Before(command, delivered); Rulebook.Trigger(delivered);
                };
                try { pair.GetMethod("OnAction", F).Invoke(command, null); } catch (TargetInvocationException error) { throw new InvalidOperationException("the paired action", error.InnerException); }
            };
            if (charge) Phase(command, true);
            // The faults of the attack after the charge keep that older order.
            beside = charge && follow == "attack" && !planFault.StartsWith("follow") && planFault != "second-swing";
            Action blow = () =>
            {
            delivering = command; swing(0); if (planFault == "second-swing" && charge) swing(1);
            if (planFault == "extra-delivery" && charge && delivered.AttackRoll.IsHit) Rulebook.Trigger(new RuleDealDamage(rider, victim, new DamageBundle(weapon, Size.Medium, new PhysicalDamage(new DiceFormula(1, DiceType.D8)))) { AttackRoll = delivered.AttackRoll });
            // A native damage rule of the rider's own that no attack roll belongs to, with its own natural die and real hit points.
            if (planFault == "unlinked-delivery") Rulebook.Trigger(new RuleDealDamage(rider, victim, new DamageBundle(new PhysicalDamage(new DiceFormula(1, DiceType.D8)))));
            RunOut(Pass);
            foreach (var toggle in toggles) { Set(toggle, "IsRunning", true); Set(toggle, "m_IsOn", true); }
            Act(command); delivering = null;
            };
            if (beside) FollowThrough(follow, target, result, blow); else blow();
            beside = false; if (charge) Phase(command, false); Pass(0.5); result["attacks"] = (int)traceType.GetProperty("PlanAttacks", F).GetValue(trace, null); result["acted"] = true;
        }

        public JObject Play()
        {
            var rows = new JArray(); string[] injected = { "arena", "equip", "inject", "spawn" };
            Set(player, "GameTime", TimeSpan.FromSeconds(1000));
            trace = Activator.CreateInstance(traceType, F, null, new object[] { typeof(CavalierChargeProbe).GetMethod("PlanDie", F), (Func<UnitEntityData, string>)Who, (Func<int>)(() => frame), (Func<bool>)(() => true), units.Values, (Func<RuleAttackWithWeapon, UnitCommand>)OrderOf }, null);
            if (planFault != "") RulebookEventBus.GlobalRulebookSubscribers.Subscribe(meddler);
            var charges = MountedChargePlay.Start(kmc, planFault != "mount-bonus-lost");
            try
            {
                foreach (JObject step in (JArray)plan["steps"])
                {
                    Pass(0.1); string kind = (string)step["do"]; var result = new JObject(); string on = (string)step["unit"], target = (string)step["target"];
                    traceType.GetMethod("BeginStep", F).Invoke(trace, new object[] { step, result });
                    string[] seen = new[] { "actor", "target", "unit" }.Select(k => (string)step[k]).Where(n => n != null && units.ContainsKey(n)).SelectMany(n => n == "rider" ? new[] { n, "riderMount" } : new[] { n }).Distinct().ToArray();
                    Func<double> now = () => Math.Round(player.GameTime.TotalSeconds, 3);
                    var row = new JObject { { "id", step["id"] }, { "do", kind }, { "f", frame }, { "t", now() }, { "events", Events.Count } }; rows.Add(row); row["before"] = new JArray(seen.Select(State).ToArray()); row["result"] = result;
                    foreach (var dice in step["dice"] as JArray ?? new JArray())
                        traceType.GetMethod("Declare", F).Invoke(trace, new object[] { units[(string)dice["unit"]], (string)dice["roll"], (string)dice["die"], dice["values"].Select(v => (int)v).ToArray() });
                    if (injected.Contains(kind)) result["injected"] = true;
                    switch (kind)
                    {
                        case "arena": case "mode": break;
                        case "mount":
                            Pair(units["rider"], units["riderMount"]);
                            result["pair"] = new JObject { { "id", "00000000-0000-4000-8000-000000000001" }, { "generation", 1 },
                                { "rider", units["rider"].UniqueId }, { "mount", units["riderMount"].UniqueId } };
                            break;
                        case "equip": string item = (string)step["item"]; Hold(item.StartsWith("b0bd0c59") ? spear : item.StartsWith("308494ef") ? sword : item.StartsWith("6fd0a849") ? plain : null); break;
                        case "levelUp": Level((int)step["to"]); break;
                        case "toggle": Toggle(!(bool)step["on"] ? "Off" : ((string)step["ability"]).Contains("Trip") ? "Trip" : "BullRush"); result["acted"] = true; break;
                        case "inject":
                            if (step["stat"] != null) units[on].Stats.GetStat((StatType)Enum.Parse(typeof(StatType), (string)step["stat"])).BaseValue = (int)step["set"];
                            else units[on].Descriptor.State.AddCondition((UnitCondition)Enum.Parse(typeof(UnitCondition), (string)step["condition"]));
                            break;
                        case "spawn": Spawn(step, result); break;
                        case "remove": RulebookEventBus.TargetRulebookSubscribers.Remove(units[on]); Set(units[on], "HoldingState", null); removed.Add(on); result["removed"] = true; break;
                        case "move": Pass(7); Place(units["rider"], 0f); Place(units["riderMount"], 0f); break;
                        case "dismount": Pair(null, null); Pass(7); result["dismounted"] = true; break;
                        case "charge": Deliver(target, true, result, (string)step["follow"]); if (result["follow"] == null) FollowThrough((string)step["follow"], target, result); break;
                        case "attack": Pass(7); Deliver(target, false, result); break;
                        case "wait": Pass(2); break;
                        case "observe": result["units"] = new JArray(step["units"].Select(n => State((string)n)).ToArray()); break;
                        default: throw new InvalidOperationException("The offline world plays no step " + kind);
                    }
                    traceType.GetMethod("Flush", F).Invoke(trace, null);
                    row["after"] = new JArray(seen.Where(n => !removed.Contains(n)).Select(State).ToArray()); row["done"] = new JObject { { "f", frame }, { "t", now() }, { "events", Events.Count } };
                }
            }
            finally
            {
                MountedChargePlay.Stop(charges); ((IDisposable)trace).Dispose(); RulebookEventBus.GlobalRulebookSubscribers.Unsubscribe(meddler); RulebookEventBus.InitiatorRulebookSubscribers.Remove(units["rider"]); Pair(null, null);
                if (!ReferenceEquals(extra, null)) RulebookEventBus.GlobalRulebookSubscribers.Unsubscribe((IGlobalRulebookSubscriber)extra);
            }
            return new JObject { { "steps", rows }, { "events", Events }, { "forced", (JArray)Read(trace, "Forced") }, { "errors", (JArray)Read(trace, "Errors") }, { "unused", (int)traceType.GetProperty("Unused", F).GetValue(trace, null) }, { "released", (bool)Read(trace, "DiceReleased") },
                { "units", new JObject(units.Select(u => new JProperty(u.Key, new JObject { { "id", u.Value.UniqueId }, { "blueprint", "offline" } })).ToArray()) }, { "reports", new JArray(reported.ToArray()) } };
        }
    }

    // One plan (its JSON text) played to its end. fault names one deliberate defect for the readers to refuse, or is empty.
    public static string PlayPlan(Assembly product, string text, string fault)
    {
        kmc = product; planFault = fault ?? ""; stagger = null; var plan = JObject.Parse(text); const string owner = "kmc.test.cavalier.planworld";
        effects = K("Integration.CavalierChargeEffects"); hooks = K("Integration.MountedPatchController+PatchMethods");
        Reset("Off"); hands.Clear(); assetNames.Clear(); reported.Clear(); delivered = null;
        var harmony = HarmonyInstance.Create(owner); Func<string, MethodInfo> own = name => typeof(CavalierChargeProbe).GetMethod(name, F);
        harmony.Patch(typeof(Game).GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), new HarmonyMethod(own("Skip")), null, null);
        var game = Blank<Game>(); Set(game, "Rulebook", new Rulebook()); Set(game, "TimeController", Blank<Kingmaker.Controllers.TimeController>());
        var state = Blank(typeof(Game).GetField("State", F).FieldType); var player = Blank<Player>(); Set(player, "Difficulty", Blank<GameDifficulty>()); Set(state, "PlayerState", player); Set(game, "State", state); Set(game, "m_GameModes", Activator.CreateInstance(typeof(Game).GetField("m_GameModes", F).FieldType));
        object held = typeof(Game).GetField("s_Instance", F).GetValue(null);
        Action<MethodBase, string> stub = (method, name) => { if (method == null) throw new MissingMethodException(name); try { harmony.Patch(method, new HarmonyMethod(own(name)), null, null); } catch (Exception error) { throw new InvalidOperationException("stub " + name + " of " + method, error); } };
        try
        {
            typeof(Game).GetField("s_Instance", F).SetValue(null, game);
            redirected.Clear(); redirected["GameDifficulty.get_CritsOnParty"] = own("NormalCrits"); redirected["GameDifficulty.get_StatsAdjustmentsType"] = own("NormalStats"); redirected["Dice.D"] = own("PlanFormula");
            redirected["UnitEntityData.get_IsPlayerFaction"] = own("IsFalse"); redirected["UnitEntityData.get_IsPlayersEnemy"] = own("IsFalse");
            redirected["ModifiableValueArmorClass.SelectMissReason"] = own("PlainMiss"); redirected["HitPlayer.PlayDamageHit"] = own("NoHitEffect");
            redirected["GameDifficulty.get_TrueDeath"] = own("TrueDeath"); redirected["UnitEntityData.IsEnemy"] = own("Hostile"); redirected["ModifiableValue.AddModifier"] = own("NoSource");
            foreach (MethodInfo caller in new MethodInfo[] { typeof(ModifiableValueArmorClass).GetMethod("UpdateInternalModifiers", F), typeof(ModifiableValueHitPoints).GetMethod("UpdateInternalModifiers", F), typeof(ModifiableValueInitiative).GetMethod("UpdateInternalModifiers", F), typeof(RuleAttackRoll).GetMethod("OnTrigger", F), typeof(RuleCalculateDamage).GetMethod("CountDamageValue", F), typeof(RuleCalculateDamage).GetMethod("Roll", F), typeof(RuleRollDice).GetMethod("Roll", F),
                typeof(RuleRollD20).GetMethod("Roll", F), typeof(RuleDealDamage).GetMethod("OnTrigger", F), typeof(RuleDealDamage).GetMethod("ApplyDifficulty", F), typeof(RuleDealDamage).GetMethod("ApplyDifficultyModifiers", F), typeof(RuleCalculateAttackBonus).GetMethod("OnTrigger", F),
                typeof(RuleCalculateWeaponStats).GetMethod("OnTrigger", F), K("Diagnostics.NativeAttackBonusEvidence").GetMethod("Capture", F) }) try { harmony.Patch(caller, null, null, new HarmonyMethod(own("Redirect"))); } catch (Exception error) { throw new InvalidOperationException("redirect in " + caller, error); }
            // The product's own patches of the native rules, registered through production's own route.
            Func<string, HarmonyMethod> production = name => (HarmonyMethod)K("Integration.MountedPatchController").GetMethod("Registration", F).Invoke(null, new object[] { hooks.GetMethod(name, F) });
            foreach (string hook in new[] { "MountedCombatDefenseTranspiler", "CavalierRollTranspiler" }) harmony.Patch(typeof(RuleAttackRoll).GetMethod("OnTrigger", F), null, null, production(hook));
            harmony.Patch(typeof(RuleCalculateDamage).GetMethod("OnTrigger", F), null, null, production("CavalierCalculationTranspiler"));
            stub(effects.GetMethod("Source", F), "ChargeFact"); stub(typeof(UnitProgressionData).GetMethod("GetClassLevel", F, null, new[] { typeof(BlueprintCharacterClass) }, null), "ClassLevel");
            stub(typeof(Kingmaker.View.UnitEntityView).GetMethod("get_Corpulence", F), "Corpulence"); stub(typeof(UnitEntityData).GetMethod("HasLOS", F, null, new[] { typeof(UnitEntityData) }, null), "Sight");
            stub(typeof(UnitDescriptor).GetMethod("get_IsPlayerFaction", F), "Never"); stub(typeof(EntityDataBase).GetMethod("get_IsInGame", F), "InGame"); stub(typeof(UnitEntityData).GetMethod("IsEnemy", F), "Enemy"); stub(typeof(UnitEntityData).GetMethod("get_CharacterName", F), "Named");
            MountedChargePlay.Stub(harmony); stub(typeof(UnitEntityData).GetMethod("GetFirstWeapon", F), "FirstWeapon"); stub(typeof(RuleCheckTargetFlatFooted).GetMethod("OnTrigger", F), "FlatFooted");
            stub(typeof(ItemEntityWeapon).GetMethod("get_HoldInTwoHands", F), "OneHand"); stub(typeof(TurnBased.Controllers.CombatController).GetMethod("IsInTurnBasedCombat", F), "Never"); stub(typeof(Kingmaker.View.UnitEntityView).GetMethod("get_IsGetUp", F), "Never");
            stub(typeof(Kingmaker.View.UnitEntityView).GetMethod("HandleDamage", F), "Skip"); stub(typeof(UnitState).GetMethod("UpdateStatusEffect", F), "Skip");
            stub(typeof(UnitPartConcealment).GetMethod("Calculate", F), "InTheOpen"); stub(typeof(Kingmaker.Controllers.Combat.UnitEngagementExtension).GetMethod("IsEngage", F), "Engages");
            stub(typeof(UnitHelper).GetMethods(F).Single(m => m.Name == "AddBuff" && m.GetParameters()[2].ParameterType == typeof(MechanicsContext)), "PlanBuff");
            foreach (MethodInfo log in typeof(UberDebug).GetMethods(F).Where(m => m.Name == "LogException" && m.GetParameters()[0].ParameterType == typeof(Exception) && m.GetParameters()[0].Name == "ex")) stub(log, "NativeFault");
            K("Diagnostics.CavalierPlanTrace").GetField("NameOf", F).SetValue(null, (Func<BlueprintScriptableObject, string>)NameOf);
            Type service = K("Integration.CavalierChallengeService"); service.GetField("report", F).SetValue(null, (Action<string>)(line => reported.Add(line)));
            graph = Blank(K("Integration.CavalierClassGraph")); mightyBlueprint = Called<BlueprintFeature>("CavalierMightyChargeFeature", "mighty"); chargeBlueprint = Called<BlueprintFeature>("CavalierChargeFeature", "charge");
            tripToggle = Called<BlueprintActivatableAbility>("CavalierMightyChargeTripToggle", "ec6d76d48e70963ed378f2716e4797ed"); pushToggle = Called<BlueprintActivatableAbility>("CavalierMightyChargeBullRushToggle", "89ef64ef7634f5488f1e265b08ee635f");
            Set(graph, "MightyCharge", mightyBlueprint); Set(graph, "MightyTrip", tripToggle); Set(graph, "MightyBullRush", pushToggle);
            string key = plan["actors"]["rider"]["archetype"] != null ? "TransfixingCharge" : "SupremeCharge";
            capstoneBlueprint = Called<BlueprintFeature>("Cavalier" + key + "Feature", "capstone"); stunned = Called<BlueprintBuff>("Stunned", "09d39b38bb7c6014394b6daced9bacd3"); staggered = Called<BlueprintBuff>("Staggered", "df3950af5a783bd4d91ab73eb8fa0fd3");
            Set(graph, "Stunned", stunned); Set(graph, "Staggered", staggered); InstallCapstone(key, (key == "TransfixingCharge") != (planFault == "other-capstone"));
            K("Integration.CavalierCombatLog").GetField("Write", F).SetValue(null, (Action<string>)(line => log.Add(line))); K("Integration.CavalierCombatLog").GetField("Read", F).SetValue(null, (Func<LocalizedString, string>)(words => (string)Read(words, "m_Key")));
            service.GetField("readGraph", F).SetValue(null, own("ReadGraph").MakeGenericMethod(graph.GetType()).Invoke(null, null)); service.GetProperty("Enabled", F).SetValue(null, true, null);
            return new PlanWorld(plan, game).Play().ToString(Newtonsoft.Json.Formatting.None);
        }
        finally { harmony.UnpatchAll(owner); typeof(Game).GetField("s_Instance", F).SetValue(null, held); planFault = ""; }
    }
}

// The product's own service for the mount's part in a charge, on the genuine event bus, for the offline worlds. They have no charge lease: they say
// themselves which mount carries which charge effect, as it does.
static class MountedChargePlay
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    sealed class Log : System.Runtime.Remoting.Proxies.RealProxy
    {
        internal Log(Type shape) : base(shape) { }
        public override System.Runtime.Remoting.Messaging.IMessage Invoke(System.Runtime.Remoting.Messaging.IMessage call)
        {
            var asked = (System.Runtime.Remoting.Messaging.IMethodCallMessage)call; var fault = asked.InArgs.OfType<Exception>().FirstOrDefault(); if (fault != null) Fault = fault;
            return new System.Runtime.Remoting.Messaging.ReturnMessage(null, null, 0, asked.LogicalCallContext, asked);
        }
    }
    static Exception Fault;
    static Type Service(Assembly kmc) { return kmc.GetType("KingmakerMountedCombat.Integration.MountedChargeMountService", true); }
    internal static IDisposable Start(Assembly kmc, bool enabled)
    {
        Fault = null; Type type = Service(kmc); object made = Activator.CreateInstance(type, F, null, new[] { new Log(kmc.GetType("KingmakerMountedCombat.Logging.IModLogger", true)).GetTransparentProxy() }, null);
        type.GetProperty("Enabled", F).SetValue(made, enabled, null); return (IDisposable)made;
    }
    // A fault the product would only report is one of this world.
    internal static void Stop(IDisposable service) { service.Dispose(); if (Fault != null) { var fault = Fault; Fault = null; throw new InvalidOperationException("the mount's part in the charge", fault); } }
    internal static void Carry(Assembly kmc, Buff buff, UnitEntityData mount) { Service(kmc).GetMethod("Observe", F).Invoke(null, new object[] { buff, mount }); }
    internal static void Adopt(Assembly kmc, UnitEntityData rider, UnitEntityData mount) { Service(kmc).GetMethod("Adopt", F).Invoke(null, new object[] { rider, mount }); }
    internal static void Order(UnitCommand strike, UnitEntityData charged) { strike.GetType().GetField("MountChargeTarget", F).SetValue(strike, charged); }
    // As StartNativeAttack leaves the strike of a mount without Pounce: one blow, on its own Standard slot. The trace's record of it is the product's own.
    static readonly Dictionary<AttackHandInfo, ItemEntityWeapon> bites = new Dictionary<AttackHandInfo, ItemEntityWeapon>();
    public static bool PlannedWeapon(AttackHandInfo __instance, ref ItemEntityWeapon __result) { bites.TryGetValue(__instance, out __result); return false; }
    internal static void Stub(HarmonyInstance harmony) { bites.Clear(); harmony.Patch(typeof(AttackHandInfo).GetProperty("Weapon", F).GetGetMethod(true), new HarmonyMethod(typeof(MountedChargePlay).GetMethod("PlannedWeapon", F)), null, null); }
    internal static void Begin(UnitAttack strike, ItemEntityWeapon weapon)
    {
        strike.IsSingleAttack = true; foreach (AttackHandInfo blow in strike.AllAttacks) bites[blow] = weapon;
        Action<string, object> set = (name, value) => { FieldInfo field = strike.GetType().GetField("<" + name + ">k__BackingField", F); if (field == null) throw new MissingFieldException(name); field.SetValue(strike, value); };
        set("MountPounceAtStart", (bool?)false); set("MountHadPounceAtStart", false); set("MountStaggeredAtStart", false); set("MountHeldSlotAtStart", true); set("MountPlanBeforeStart", strike.AllAttacks);
    }
    // Stands in for a mod that decides where the game triggers the rule whether a maneuver takes the place of a charge's attack: the mount's strike
    // is no charge attack yet, so it stays an attack.
    internal static void Before(UnitCommand strike, RuleAttackWithWeapon rule)
    {
        FieldInfo charged = strike.GetType().GetField("MountChargeTarget", F);
        if (charged != null && charged.GetValue(strike) != null && rule.IsCharge) throw new InvalidOperationException("a maneuver took the place of the mount's strike");
    }
    // The engine's record of the mount's defense (PlanChargeDefense), from the same two native rules.
    internal static JObject Defense(Assembly kmc, UnitEntityData foe, UnitEntityData mount, bool lasts, int own)
    {
        MethodInfo rows = kmc.GetType("KingmakerMountedCombat.Diagnostics.CavalierPlanTrace", true).GetMethod("Sources", F);
        var armor = Rulebook.Trigger(new RuleCalculateAC(foe, mount, AttackType.Melee)); var maneuver = Rulebook.Trigger(new RuleCalculateBaseCMD(mount));
        return new JObject { { "lasts", lasts }, { "own", own }, { "ac", armor.TargetAC }, { "armor", (JArray)rows.Invoke(null, new object[] { armor.BonusSources }) }, { "maneuver", (JArray)rows.Invoke(null, new object[] { maneuver.BonusSources }) } };
    }
}
