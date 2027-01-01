using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using Kingmaker.View;
using TurnBased.Controllers;
using Kingmaker.Visual;
using KingmakerHarmony = Harmony12.HarmonyInstance;

// Shield of the Liege, the redirected attack, on the compiled product in the Order of the Paw probe's world: the native methods that make a
// unit's own attacks, rewritten by the product's transpiler, the genuine attack, armor class, damage and swift action rules, and the product's
// reaction service. Stubbed beside that world: which weapon a unit threatens with, line of sight, and the animation of a hit. Offline evidence only.
public static partial class CavalierPawProbe
{
    static readonly Dictionary<object, WeaponSlot> threatens = new Dictionary<object, WeaponSlot>();
    static readonly Dictionary<object, ItemEntityWeapon> held = new Dictionary<object, ItemEntityWeapon>();
    static readonly List<object> shaken = new List<object>();
    public static bool ThreatHand(UnitEntityData unit, ref WeaponSlot __result) { threatens.TryGetValue(unit, out __result); return false; }
    public static bool HeldWeapon(WeaponSlot __instance, ref ItemEntityWeapon __result) { held.TryGetValue(__instance, out __result); return false; }
    public static bool Sight(UnitEntityData __instance, UnitEntityData other, ref bool __result) { __result = !walled.Contains(__instance) && !walled.Contains(other); return false; }
    public static bool Shaken(object __instance) { shaken.Add(__instance); return false; }

    // Every attack the rulebook ran, whether its target was open to it, and what the optional cover mod's own answer became.
    sealed class Watcher : IGlobalRulebookHandler<RuleAttackWithWeapon>, IGlobalRulebookHandler<RuleCalculateAC>
    {
        public readonly List<RuleAttackWithWeapon> Seen = new List<RuleAttackWithWeapon>(); public readonly List<bool> Open = new List<bool>(); public readonly List<int> Cover = new List<int>();
        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { evt.Maximized = true; Seen.Add(evt); }
        public void OnEventDidTrigger(RuleAttackWithWeapon evt) { }
        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            Open.Add((bool)K("Integration.CavalierLiegeRedirect").GetMethod("Exposes", F).Invoke(null, new object[] { evt.Target, evt.Initiator }));
            Cover.Add((int)K("Integration.ProperFlankingCoverCompatibility").GetMethod("Contribution", F).Invoke(null, new object[] { 2, evt.Target, evt.Target, evt.Initiator }));
        }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }
    }
    static Watcher watcher;
    static UnitAttack ordinary;

    static WeaponSlot Slot(ItemEntityWeapon weapon) { var slot = Blank<WeaponSlot>(); held[slot] = weapon; return slot; }
    // One attack as the engine delivers it: the unit's own running command, and the native method that makes its attack rule.
    static RuleAttackWithWeapon Strike(UnitEntityData attacker, UnitEntityData target, ItemEntityWeapon weapon, bool opportunity, bool own, params int[] faces)
    {
        dice.Clear(); foreach (int face in faces) dice.Enqueue(face);
        watcher.Seen.Clear(); watcher.Open.Clear(); watcher.Cover.Clear(); shaken.Clear(); lines.Clear();
        UnitCommand command = opportunity ? (UnitCommand)new UnitAttackOfOpportunity(target) : new UnitAttack(target);
        Set(command, "Executor", attacker); Set(attacker, "Commands", new UnitCommands(attacker));
        if (own) attacker.Commands.Raw[(int)command.Type] = command;
        try
        {
            if (opportunity) { Set(command, "Hand", Slot(weapon)); typeof(UnitAttackOfOpportunity).GetMethod("OnAction", F).Invoke(command, null); }
            else
            {
                ordinary = (UnitAttack)command; var hand = Blank<AttackHandInfo>(); Set(hand, "Hand", Slot(weapon));
                Set(command, "m_AllAttacks", new List<AttackHandInfo> { hand }); typeof(UnitAttack).GetMethod("TriggerAttackRule", F).Invoke(command, new object[] { hand });
            }
        }
        catch (TargetInvocationException error) { throw new InvalidOperationException("the attack stopped", error.InnerException); }
        if (watcher.Seen.Count != 1) throw new InvalidOperationException("attacks " + watcher.Seen.Count);
        return watcher.Seen[0];
    }
    static RuleAttackWithWeapon Strike(UnitEntityData attacker, UnitEntityData target, ItemEntityWeapon weapon) { return Strike(attacker, target, weapon, false, true, 15); }

    static BlueprintFeature liegeFeature;
    static ActivatableAbility Redirecting(UnitEntityData unit) { return unit.Descriptor.ActivatableAbilities.Enumerable.Single(a => ReferenceEquals(a.Blueprint, liegeFeature.ComponentsArray.OfType<AddFacts>().Single().Facts.Single())); }
    static UnitEntityData Lion(string id, float x, bool on) { var lion = Person(id, 15, x, false); Learn(lion, liegeFeature); Redirecting(lion).IsOn = on; return lion; }
    static void Bearing(UnitEntityData unit) { Set(unit.View, "HitFxManager", New<UnitHitFxManager>(unit.UniqueId + "-hits")); }

    public static int RunLiege(Assembly product)
    {
        instead = new Action[] { Redirected, Refusals, TwoLions, Riding, LateConflict, FaultsLeaveIt };
        try { return Run(product); }
        finally
        {
            instead = null; string id = (string)K("Integration.MountedPatchController").GetField("HarmonyId", F).GetRawConstantValue();
            KingmakerHarmony.Create(id).UnpatchAll(id); K("Integration.CavalierPatchPolicy").GetMethod("Start", F).Invoke(null, new object[] { null, null });
        }
    }

    static UnitEntityData lion, ally, foe;
    static ItemEntityWeapon blade, bow, claw, brush;
    // Those of the check before are gone; a Lion of theirs would still shield somebody.
    static void Meet(string id, bool on = true) { foreach (var gone in game.State.Units.All) Set(gone, "m_IsInGame", false); lion = Lion(id + "-lion", 0f, on); ally = Person(id + "-ally", 0, 1.5f, false); foe = Person(id + "-foe", 0, -1.5f, true); foreach (var unit in new[] { lion, ally, foe }) Bearing(unit); }
    static bool Untouched(RuleAttackWithWeapon rule) { return ReferenceEquals(rule.Target, ally) && Swift(lion) == 0f && Debt(lion) == "" && lines.Count == 0 && !watcher.Open.Any(open => open) && rule.AttackRoll.IsHit && !rule.AttackRoll.IgnoreConcealment; }

    static void Redirected()
    {
        Type type = K("Integration.CavalierLiegeRedirect"), patches = K("Integration.MountedPatchController").GetNestedType("PatchMethods", F), cover = K("Integration.ProperFlankingCoverCompatibility"), log = K("Integration.CavalierCombatLog");
        var english = (IReadOnlyDictionary<string, string>)K("Integration.CavalierLionBlueprints").GetField("EnglishText", F).GetValue(null); FieldInfo key = typeof(Kingmaker.Localization.LocalizedString).GetField("m_Key", F);
        log.GetField("Read", F).SetValue(null, (Func<Kingmaker.Localization.LocalizedString, string>)(value => english[(string)key.GetValue(value)]));
        object owner = ((IDictionary)Get(graph, "OrderContents"))[Enum.Parse(K("Domain.CavalierOrder"), "Lion")];
        liegeFeature = ((IEnumerable)owner.GetType().GetMethod("At", F).Invoke(owner, new object[] { 15 })).Cast<BlueprintFeature>().Single();
        var stubs = new HarmonyLib.Harmony("kmc.test.cavalier.paw"); Action<MethodBase, string> stub = (method, name) => stubs.Patch(method, new HarmonyLib.HarmonyMethod(typeof(CavalierPawProbe).GetMethod(name, F)));
        stub(typeof(UnitEngagementExtension).GetMethod("GetThreatHand", F), "ThreatHand"); stub(typeof(WeaponSlot).GetMethod("get_MaybeWeapon", F), "HeldWeapon"); stub(typeof(HandSlot).GetMethod("get_MaybeWeapon", F), "HeldWeapon"); stub(typeof(UnitEntityData).GetMethod("HasLOS", new[] { typeof(UnitEntityData) }), "Sight"); stub(typeof(UnitHitFxManager).GetMethod("HandleAttackHit", F), "Shaken");
        stubs.Patch(K("Integration.CavalierLionLiege").GetMethod("Give", F), null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierPawProbe).GetMethod("Calls", F)));
        // As MountedPatchController installs it, on both native methods; Harmony 12 tells how often the hooks stand in each.
        var product = KingmakerHarmony.Create("kmc.test.cavalier.paw.attack"); var hooks = new Harmony12.HarmonyMethod(patches.GetMethod("LiegeAttackTranspiler", F)); var read = new Harmony12.HarmonyMethod(typeof(CavalierPawProbe).GetMethod("Hooks", F)) { prioritiy = 0 };
        var found = new List<string>();
        foreach (MethodInfo method in new[] { typeof(UnitAttack).GetMethod("TriggerAttackRule", F), typeof(UnitAttackOfOpportunity).GetMethod("OnAction", F) }) { product.Patch(method, null, null, hooks); product.Patch(method, null, null, read); found.Add(hookNames); }
        product.Patch(typeof(UnitAttack).GetMethod("IsRend", F), null, new Harmony12.HarmonyMethod(patches.GetMethod("LiegeRendPostfix", F)), null);
        Check(found[0].StartsWith("Make+Struck+Struck") && found[1] == "Make" && K("Integration.CavalierPatchPolicy").GetProperty("Problem", F).GetValue(null, null) == null, "the product's transpiler fits both native methods: " + string.Join(", ", found.ToArray()));
        Check(new[] { "Make", "Struck" }.All(name => !type.GetMethod(name, F).ToString().Contains("Trigger")), "neither hook can be taken for the engine's own trigger by a mod that looks for that word");
        // An active cover bridge whose mod answers partial cover from everybody.
        object bridge = Blank(cover); Set(bridge, "samePair", (Func<UnitEntityData, UnitEntityData, bool>)((a, b) => false)); cover.GetField("active", F).SetValue(null, bridge);
        watcher = new Watcher(); EventBus.Subscribe(watcher);
        blade = Weapon("Blade", WeaponCategory.Longsword, AttackType.Melee, 8); bow = Weapon("Bow", WeaponCategory.Longbow, AttackType.Ranged, 8); claw = Weapon("Claw", WeaponCategory.Claw, AttackType.Melee, 6); brush = Weapon("Brush", WeaponCategory.Touch, AttackType.Touch, 6);

        foreach (var kind in new[] { new { Name = "melee", Weapon = blade, Reaction = false }, new { Name = "ranged", Weapon = bow, Reaction = false }, new { Name = "natural", Weapon = claw, Reaction = false }, new { Name = "touch weapon", Weapon = brush, Reaction = false }, new { Name = "opportunity", Weapon = blade, Reaction = true } })
        {
            Meet("taken-" + kind.Name); lion.Stats.AC.AddModifier(4, (Kingmaker.Blueprints.Facts.Fact)null, null, ModifierDescriptor.Dodge);
            var rule = Strike(foe, ally, kind.Weapon, kind.Reaction, true, 15); bool hit = rule.AttackRoll.IsHit && rule.MeleeDamage != null && ReferenceEquals(rule.MeleeDamage.Target, lion);
            Check(ReferenceEquals(rule.Target, lion) && ReferenceEquals(rule.AttackRoll.Target, lion) && rule.AttackRoll.TargetAC == 14 && hit && rule.IsAttackOfOpportunity == kind.Reaction && rule.AttackRoll.IgnoreConcealment,
                "C05B-3 a " + kind.Name + " attack on the adjacent ally is rolled against the cavalier's own armor class (" + rule.AttackRoll.TargetAC + "), without his concealment, and its damage is his");
            Check(watcher.Open.SequenceEqual(new[] { true }) && watcher.Cover.SequenceEqual(new[] { 0 }), "C05B-3 and without cover");
            Check(Swift(lion) == 6f && Debt(lion) == "Window" && Redirecting(lion).IsOn && lines.SequenceEqual(new[] { lion.UniqueId + " uses Shield of the Liege and redirects the attack of " + foe.UniqueId + " on " + ally.UniqueId + " to himself." }),
                "C05B-3 it costs his one immediate action, is told once in the combat log, and the toggle stays on");
            if (!kind.Reaction) Check(ReferenceEquals(ordinary.LastAttackRule, rule) && ReferenceEquals(ordinary.AllAttacks[0].Target, lion) && ordinary.AllAttacks[0].IsHit && ReferenceEquals(ordinary.Target, ally) && shaken.SequenceEqual(new object[] { lion.View.HitFxManager }),
                "C05B-3 the hit and its animation are the cavalier's; the attacker's order stays on the ally");
            float spent = Swift(lion); rule = Strike(foe, ally, kind.Weapon, kind.Reaction, true, 15);
            Check(ReferenceEquals(rule.Target, ally) && Swift(lion) == spent && lines.Count == 0 && !rule.AttackRoll.IgnoreConcealment && watcher.Cover.SequenceEqual(new[] { 2 }) && (kind.Reaction || ReferenceEquals(ordinary.AllAttacks[0].Target, ally) && shaken.SequenceEqual(new object[] { ally.View.HitFxManager })),
                "C05B-3 with no immediate action left the next attack stays the ally's, with its own cover and concealment");
        }
        Meet("miss"); lion.Stats.AC.AddModifier(4, (Kingmaker.Blueprints.Facts.Fact)null, null, ModifierDescriptor.Dodge); var missed = Strike(foe, ally, blade, false, true, 12);
        Check(ReferenceEquals(missed.Target, lion) && !missed.AttackRoll.IsHit && Swift(lion) == 6f, "C05B-3 a roll that would have hit the ally's armor class of 12 misses the cavalier's 14, and the action is spent");
        // Rend: the redirected claw did not strike the creature the first one did.
        object component = lion.Descriptor.Progression.Features.Enumerable.Single(f => ReferenceEquals(f.Blueprint, liegeFeature)).Components.Single(c => c.GetType().Name == "CavalierLionLiege"); MethodInfo handler = component.GetType().GetMethod("OnEventAboutToTrigger", new[] { typeof(RuleAttackWithWeapon) });
        var plain = new RuleAttackWithWeapon(foe, lion, claw, 0) { IsRend = true }; missed.IsRend = true; handler.Invoke(component, new object[] { missed }); handler.Invoke(component, new object[] { plain });
        Check(!missed.IsRend && plain.IsRend && !((bool)type.GetMethod("Redirected", F).Invoke(null, new object[] { plain })), "C05B-3 a redirected claw does not rend; an attack made at him does");
        foreach (bool on in new[] { true, false })
        {
            Meet("claws-" + on, on); var claws = Claws(foe, ally); bool struck = claws.All(c => c.AttackRoll.IsHit) && ReferenceEquals(claws[1].Target, ally);
            if (on) Check(struck && ReferenceEquals(claws[0].Target, lion) && !claws[1].IsRend, "C05B-3 after a redirected claw that hit, the second claw on the ally does not rend");
            else Check(struck && ReferenceEquals(claws[0].Target, ally) && claws[1].IsRend, "C05B-3 with both claws on the ally the second one rends");
        }
    }
    // Both claws of one native attack command, by a creature that rends.
    static RuleAttackWithWeapon[] Claws(UnitEntityData attacker, UnitEntityData target)
    {
        Func<HandSlot> paw = () => { var slot = Blank<HandSlot>(); held[slot] = claw; return slot; }; Func<HandSlot, int, AttackHandInfo> swing = (slot, number) => { var hand = Blank<AttackHandInfo>(); Set(hand, "Hand", slot); Set(hand, "AttackNumber", number); return hand; };
        var hands = Blank<HandsEquipmentSet>(); Set(hands, "PrimaryHand", paw()); Set(hands, "SecondaryHand", paw()); var body = Blank<UnitBody>(); Set(body, "m_HandsEquipmentSets", new[] { hands }); Set(attacker.Descriptor, "Body", body); attacker.Descriptor.State.HasRend.Retain();
        dice.Clear(); dice.Enqueue(15); dice.Enqueue(15); watcher.Seen.Clear(); watcher.Open.Clear(); watcher.Cover.Clear(); lines.Clear();
        var command = new UnitAttack(target); Set(command, "Executor", attacker); Set(attacker, "Commands", new UnitCommands(attacker)); attacker.Commands.Raw[(int)command.Type] = command;
        Set(command, "m_AllAttacks", new List<AttackHandInfo> { swing(hands.PrimaryHand, 0), swing(hands.SecondaryHand, 1) }); var act = typeof(UnitAttack).GetMethod("OnAction", F); act.Invoke(command, null); act.Invoke(command, null);
        if (watcher.Seen.Count != 2) throw new InvalidOperationException("claws " + watcher.Seen.Count); return watcher.Seen.ToArray();
    }
    static string hookNames;
    public static IEnumerable<Harmony12.CodeInstruction> Hooks(IEnumerable<Harmony12.CodeInstruction> instructions)
    { var list = instructions.ToList(); hookNames = string.Join("+", list.Select(i => i.operand as MethodInfo).Where(m => m != null && m.DeclaringType.Name == "CavalierLiegeRedirect").Select(m => m.Name).ToArray()); return list; }

    static void Refusals()
    {
        Meet("off", false); Check(Untouched(Strike(foe, ally, blade)), "C05B-3 the toggle is off at first, and nothing is redirected");
        Action<string, Action, Action> refuses = (what, before, after) =>
        {
            before(); bool stays = Untouched(Strike(foe, ally, blade)); after(); var back = Strike(foe, ally, blade); bool taken = ReferenceEquals(back.Target, lion); Rested(lion);
            Check(stays && taken, "C05B-3 not " + what + ", at no cost; afterwards it is redirected" + (stays ? "" : " (it was)") + (taken ? "" : " (it is not)"));
        };
        Meet("no");
        refuses("from an enemy out of his reach", () => Move(foe, -1.7f), () => Move(foe, -1.5f));
        refuses("for an ally who is not adjacent", () => Move(ally, 2.6f), () => Move(ally, 1.5f));
        refuses("for an ally behind a wall", () => walled.Add(ally), () => walled.Clear());
        refuses("from an enemy behind a wall", () => walled.Add(foe), () => walled.Clear());
        refuses("while he is unconscious", () => lion.Descriptor.State.LifeState = UnitLifeState.Unconscious, () => lion.Descriptor.State.LifeState = UnitLifeState.Conscious);
        refuses("while he is helpless", () => helpless.Add(lion.Descriptor.State), () => helpless.Clear());
        refuses("before he is in the fight", () => Set(lion.CombatState, "m_InCombat", false), () => Set(lion.CombatState, "m_InCombat", true));
        refuses("before his initiative", () => lion.CombatState.Cooldown.Initiative = 1f, () => lion.CombatState.Cooldown.Initiative = 0f);
        refuses("with the toggle off", () => Redirecting(lion).IsOn = false, () => Redirecting(lion).IsOn = true);
        refuses("when he is gone", () => Set(lion, "m_IsInGame", false), () => Set(lion, "m_IsInGame", true));
        refuses("between enemies of his", () => enemies.Add(ally), () => enemies.Remove(ally));
        refuses("from an ally", () => enemies.Remove(foe), () => enemies.Add(foe));
        ally.Descriptor.State.LifeState = UnitLifeState.Dead; bool dead = ReferenceEquals(Strike(foe, ally, blade).Target, ally) && Swift(lion) == 0f; ally.Descriptor.State.LifeState = UnitLifeState.Conscious;
        Check(dead, "C05B-3 not for a dead ally");
        lion.CombatState.Cooldown.SwiftAction = 3f; bool spent = ReferenceEquals(Strike(foe, ally, blade).Target, ally) && Swift(lion) == 3f && Debt(lion) == ""; Rested(lion);
        Check(spent, "C05B-3 not when his swift action is already spent");
        enemies.Remove(foe); enemies.Add(ally); var own = Strike(lion, ally, blade); bool mine = ReferenceEquals(own.Target, ally) && Swift(lion) == 0f; enemies.Remove(ally); enemies.Add(foe);
        Check(mine, "C05B-3 not his own attack");
        var direct = Strike(foe, lion, blade); Check(ReferenceEquals(direct.Target, lion) && Swift(lion) == 0f && !direct.AttackRoll.IgnoreConcealment && !watcher.Open.Any(open => open), "C05B-3 an attack made at him costs nothing and keeps his cover and concealment");
        Check(Untouched(Strike(foe, ally, blade, false, false, 15)), "C05B-3 not an attack an ability or a scene makes through a command that is not the attacker's own");
        // A ray or a touch spell rolls its attack with no weapon attack behind it.
        dice.Clear(); dice.Enqueue(15); lines.Clear(); var stats = Rulebook.Trigger(new RuleCalculateWeaponStats(foe, brush, null)); var ray = Rulebook.Trigger(new RuleAttackRoll(foe, ally, stats, 0));
        Check(ReferenceEquals(ray.Target, ally) && ray.IsHit && Swift(lion) == 0f && lines.Count == 0, "C05B-3 not the attack roll of a spell");
        turnBased = true; var turns1 = Strike(foe, ally, blade); var turns2 = Strike(foe, ally, blade); turnBased = false;
        Check(ReferenceEquals(turns1.Target, lion) && ReferenceEquals(turns2.Target, ally) && Debt(lion) == "Owed", "C05B-3 in turn-based combat, off his turn, once: the action is owed from his next turn (" + Debt(lion) + ")");
        // KI09A4: in his own turn, where the immediate action is that turn's swift action, for an ally on foot.
        turnBased = true;
        foreach (var status in new[] { TurnController.TurnStatus.Preparing, TurnController.TurnStatus.Acting })
        {
            Rested(lion); turn = Blank<TurnController>(); Set(turn, "Unit", lion); Set(turn, "Status", status);
            var mine1 = Strike(foe, ally, blade, true, true, 15); bool paid = ReferenceEquals(mine1.Target, lion) && Swift(lion) == 6f && Debt(lion) == "";
            var mine2 = Strike(foe, ally, blade); Check(paid && ReferenceEquals(mine2.Target, ally) && Swift(lion) == 6f && Debt(lion) == "" && lines.Count == 0, "KI09A4 in his own turn (" + status + ") he redirects once for that turn's swift action, owes nothing, and the next attack stays on the ally at no cost");
        }
        // The turn ends; the enemy's begins. The swift action spent is history, and one more attack can be taken on credit.
        Set(turn, "Unit", foe); var after1 = Strike(foe, ally, blade); var after2 = Strike(foe, ally, blade); bool credit = ReferenceEquals(after1.Target, lion) && ReferenceEquals(after2.Target, ally) && Debt(lion) == "Owed";
        turn = null; turnBased = false; Rested(lion);
        Check(credit, "KI09A4 in the enemy's turn after it he takes one more, and owes the swift action of his next turn");
    }

    static void TwoLions()
    {
        Meet("two"); UnitEntityData second = Lion("two-second", 0f, true); Bearing(second);
        var first = Strike(foe, ally, blade); bool one = !ReferenceEquals(first.Target, ally) && Swift(lion) + Swift(second) == 6f && lines.Count == 1;
        var next = Strike(foe, ally, blade); bool other = !ReferenceEquals(next.Target, ally) && !ReferenceEquals(next.Target, first.Target) && Swift(lion) == 6f && Swift(second) == 6f; var last = Strike(foe, ally, blade);
        Check(one && other && ReferenceEquals(last.Target, ally), "C05B-3 two Lions: one redirects an attack, once; the other the next one; then nobody");
        Rested(lion); Rested(second); var at = Strike(foe, lion, blade);
        Check(ReferenceEquals(at.Target, second) && Swift(second) == 6f && Swift(lion) == 0f && lines.Count == 1, "C05B-3 an attack on one Lion goes to the other and is not taken back");
    }

    static void Riding()
    {
        Meet("ride"); UnitEntityData horse = Person("ride-horse", 0, 0f, false); bodies[horse.View] = 1.2f; Bearing(horse); Move(foe, -2.2f);
        bool foot = ReferenceEquals(Strike(foe, horse, blade).Target, horse) && Swift(lion) == 0f; Ride(lion, horse);
        var own = Strike(foe, horse, blade); Check(foot && ReferenceEquals(own.Target, lion) && Swift(lion) == 6f && ReferenceEquals(own.MeleeDamage.Target, lion), "C05B-3 riding, his reach starts at his mount's footprint and an attack on the mount is redirected to him");
        Rested(lion); Move(ally, 3.1f); bool far = ReferenceEquals(Strike(foe, ally, blade).Target, lion); Rested(lion); Move(ally, 3.3f); bool beyond = ReferenceEquals(Strike(foe, ally, blade).Target, ally) && Swift(lion) == 0f;
        Check(far && beyond, "C05B-3 and so does adjacency"); Move(ally, 1.5f); Ride(null, null);
        // The weapon he threatens with gives the reach.
        Move(foe, -2.5f); bool shorter = ReferenceEquals(Strike(foe, ally, bow).Target, ally); var spear = Weapon("Longspear", WeaponCategory.Longspear, AttackType.Melee, 8); Set(spear.Blueprint.Type, "m_AttackRange", new Feet(10)); threatens[lion] = Slot(spear); bool longer = ReferenceEquals(Strike(foe, ally, bow).Target, lion); threatens.Clear();
        Check(shorter && longer, "C05B-3 a reach weapon reaches farther");
    }

    // The three hooks as the product registers them, through its own patch policy. Then another mod comes, after the whole registration: Harmony
    // asks the product's transpiler of that one method again, and it no longer finds its place. The hook of the other attack still stands.
    static void LateConflict()
    {
        const string Mine = "kmc.test.cavalier.paw.attack"; var mine = KingmakerHarmony.Create(Mine);
        foreach (var method in new[] { typeof(UnitAttack).GetMethod("TriggerAttackRule", F), typeof(UnitAttackOfOpportunity).GetMethod("OnAction", F), typeof(UnitAttack).GetMethod("IsRend", F) }) mine.Unpatch(method, Harmony12.HarmonyPatchType.All, Mine);
        Type controller = K("Integration.MountedPatchController"), policy = K("Integration.CavalierPatchPolicy"); object product = Blank(controller); var told = new List<string>();
        Set(product, "harmony", KingmakerHarmony.Create((string)controller.GetField("HarmonyId", F).GetRawConstantValue())); string group = (string)policy.GetField("LiegeRedirect", F).GetRawConstantValue();
        policy.GetMethod("Start", F).Invoke(null, new object[] { (Action<string>)told.Add, (Func<MethodBase, string>)(method => "a later mod") });
        Action<Type, string, int, Type[], string, string> register = (type, name, token, parameters, postfix, transpiler) => controller.GetMethod("PatchCavalier", F).Invoke(product, new object[] { group, type, name, token, parameters, null, postfix, transpiler });
        register(typeof(UnitAttack), "TriggerAttackRule", 0x06002686, new[] { typeof(AttackHandInfo) }, null, "LiegeAttackTranspiler"); register(typeof(UnitAttackOfOpportunity), "OnAction", 0x06002699, Type.EmptyTypes, null, "LiegeAttackTranspiler");
        register(typeof(UnitAttack), "IsRend", 0x0600267A, new[] { typeof(AttackHandInfo) }, "LiegeRendPostfix", null); policy.GetMethod("Settle", F).Invoke(null, null);
        Func<bool> lost = () => (bool)policy.GetMethod("Lost", F).Invoke(null, new object[] { group });
        // Taken by the Lion, for one immediate action.
        Func<bool, bool> redirects = reaction => { Rested(lion); var rule = Strike(foe, ally, blade, reaction, true, 15); bool paid = ReferenceEquals(rule.Target, lion) && Swift(lion) == 6f && Debt(lion) == "Window" && lines.Count == 1; Rested(lion); return paid; };
        // The ally's own, against the armor class the Lion's shield gives him, and the Lion neither pays nor owes anything.
        Func<bool, string> stays = reaction => { Rested(lion); var rule = Strike(foe, ally, blade, reaction, true, 15); return Untouched(rule) && rule.AttackRoll.TargetAC == 12 ? "" : (reaction ? "opportunity" : "ordinary") + " on " + rule.Target.UniqueId + ", armor class " + rule.AttackRoll.TargetAC + ", swift " + Swift(lion) + ", owes '" + Debt(lion) + "'"; };
        var theirs = KingmakerHarmony.Create("somebody.else"); Action<MethodInfo> comes = method => theirs.Patch(method, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("SomebodyElsesAttacks", F)) { prioritiy = 800 });
        Meet("late"); Check(told.Count == 0 && !lost() && redirects(false) && redirects(true), "control: registered by the product's own policy, both kinds of attack are redirected, each for one immediate action" + (told.Count == 0 ? "" : ": " + told[0]));
        foreach (var broken in new[] { new { Name = "the ordinary attack", Method = typeof(UnitAttack).GetMethod("TriggerAttackRule", F) }, new { Name = "the attack of opportunity", Method = typeof(UnitAttackOfOpportunity).GetMethod("OnAction", F) } })
        {
            told.Clear(); comes(broken.Method); bool other = broken.Method.DeclaringType == typeof(UnitAttack), missing = lost() && told.Count == 1; string first = stays(other), second = stays(!other);
            Check(missing && first == "" && second == "", "C05B-3 a later mod takes the hook of " + broken.Name + ": neither kind of attack is redirected, the ally keeps the attack and the +2, the Lion spends and owes nothing" + (missing ? "" : " (the policy missed it)") + (first == "" ? "" : "; " + first) + (second == "" ? "" : "; " + second));
            theirs.UnpatchAll("somebody.else"); Check(!lost() && redirects(false) && redirects(true), "C05B-3 without that mod both kinds are redirected again, each for one immediate action");
        }
        // K05: a mod that takes a patch of this mod off by name. No code of this mod runs at that moment, so the redirect asks before it is paid.
        string owned = (string)controller.GetField("HarmonyId", F).GetRawConstantValue();
        foreach (var taken in new[] { new { Method = typeof(UnitAttack).GetMethod("TriggerAttackRule", F), Only = "ordinary" }, new { Method = typeof(UnitAttackOfOpportunity).GetMethod("OnAction", F), Only = "opportunity" }, new { Method = typeof(UnitAttack).GetMethod("IsRend", F), Only = "" } })
        {
            told.Clear(); theirs.Unpatch(taken.Method, Harmony12.HarmonyPatchType.All, owned); string first = stays(false), second = stays(true), third = stays(false);
            Check(!lost() && first == "" && second == "" && third == "" && told.Count == 1 && told[0].Contains("; Redirect Attack does nothing and costs nothing") && !told[0].Contains("Shield of the Liege") && told[0].Contains(taken.Method.DeclaringType.Name + "." + taken.Method.Name), "K05 another mod takes this mod's patch off " + taken.Method.Name + ": no kind of attack is redirected, nothing is paid or owed, the ally keeps the +2, and it is told once, as Redirect Attack (" + first + second + third + "; told " + told.Count + ")");
            bool rend = taken.Method.Name == "IsRend"; register(taken.Method.DeclaringType, taken.Method.Name, taken.Method.MetadataToken, taken.Method.GetParameters().Select(p => p.ParameterType).ToArray(), rend ? "LiegeRendPostfix" : null, rend ? null : "LiegeAttackTranspiler");
            Check(redirects(false) && redirects(true), "K05 with the patch back both kinds are redirected again");
        }
    }

    static void FaultsLeaveIt()
    {
        Meet("fault"); FieldInfo mounts = K("Integration.CavalierLionLiege").GetField("MountOf", F); object native = mounts.GetValue(null); int before = reports.Count;
        // The armor class bonus asks the same question later; only the redirect's own question fails.
        bool failing = true; mounts.SetValue(null, (Func<UnitEntityData, UnitEntityData>)(unit => { if (failing) { failing = false; throw new InvalidOperationException("injected"); } return null; }));
        RuleAttackWithWeapon rule; try { rule = Strike(foe, ally, blade); } finally { mounts.SetValue(null, native); }
        Check(Untouched(rule) && reports.Count == before + 1 && reports.Last().Contains("Shield of the Liege left the attack of fault-foe as it was"), "C05B-3 a fault leaves the engine's own attack on its own target, costs nothing and is reported once"); reports.RemoveAt(reports.Count - 1);
        PropertyInfo current = K("Integration.MountedCombatDefenseService").GetProperty("Current", F); object service = current.GetValue(null, null); current.GetSetMethod(true).Invoke(null, new object[] { null });
        try { Check(Untouched(Strike(foe, ally, blade)), "C05B-3 with no reaction service there is no redirect"); } finally { current.GetSetMethod(true).Invoke(null, new[] { service }); }
        EventBus.Unsubscribe(watcher); K("Integration.ProperFlankingCoverCompatibility").GetField("active", F).SetValue(null, null);
    }
}
