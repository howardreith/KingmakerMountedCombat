using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.Common;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using Kingmaker.UnitLogic.Mechanics.Properties;
using Kingmaker.Utility;
using Kingmaker.View;
using TurnBased.Controllers;

// KI09A, second round: the Lion beside the real classes of Call of the Wild (the one pinned build, loaded from the installed file; nothing of it is
// in this repository), and what the player is shown. The stand-ins in CavalierLionProbe.cs stay for a PC without that mod.
public static partial class CavalierLionProbe
{
    // Set by Test-CavalierLion.ps1 after it has checked the file's hash; null without the mod.
    public static Assembly Wild;
    static Type W(string name) { return Wild.GetType("CallOfTheWild." + name, true); }
    static BlueprintComponent Real(string type, string name) { return (BlueprintComponent)Chassis("NewNative", W(type), name); }
    static void Row(string text) { Console.WriteLine("    = " + text); }

    // ---- what the player is shown, by the game's own code ----
    // StatModifiersBreakdown's list before it is made into coloured text: each entry with its value and its name.
    static readonly FieldInfo shownEntries = typeof(StatModifiersBreakdown).GetField("s_Data", F);
    static string Entries(Action fill)
    {
        var list = (List<StatBonusEntry>)shownEntries.GetValue(null); list.Clear();
        try { fill(); return string.Join(", ", list.Select(one => (one.Bonus < 0 ? "" : "+") + one.Bonus + " " + (one.Source ?? one.Descriptor.ToString())).ToArray()); }
        finally { list.Clear(); }
    }
    static int Total(string entries) { return entries.Length == 0 ? 0 : entries.Split(new[] { ", " }, StringSplitOptions.None).Sum(one => int.Parse(one.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture)); }
    // The attack log's own lines for the armor class (AttackLogMessage.AppendArmorClassBreakdown: Brilliant Energy, the bonus sources, the stat).
    static string LogLines(RuleCalculateAC rule)
    {
        return Entries(() =>
        {
            StatModifiersBreakdown.AddBonus(rule.BrilliantEnergyBonus, rule.BrilliantEnergy, ModifierDescriptor.Other);
            StatModifiersBreakdown.AddBonusSources(rule.BonusSources);
            StatModifiersBreakdown.AddArmorClassModifiers(rule.Target.Stats.AC, rule.IsTargetFlatFooted, AttackTypeExtension.IsTouch(rule.AttackType));
        });
    }
    // The sheet's armor class and its list, and what gives the portrait its icons: the unit's effects.
    static string Sheet(UnitEntityData unit)
    {
        return unit.Stats.AC.ModifiedValue + "/" + unit.Stats.AC.Touch + "/" + unit.Stats.AC.FlatFooted + " [" + Entries(() => StatModifiersBreakdown.AddStatModifiers(unit.Stats.AC)) + "] icons [" +
            string.Join(", ", unit.Descriptor.Buffs.RawFacts.Concat(unit.Descriptor.Progression.Features.RawFacts).Select(fact => fact.Name).ToArray()) + "]";
    }

    // An equipped shield as the two real effects look for it: an item in the second hand, with the armor part that one of them asks about.
    static void Equip(UnitEntityData unit)
    {
        var type = New<Kingmaker.Blueprints.Items.Armors.BlueprintArmorType>("LightShieldType"); Set(type, "m_ProficiencyGroup", Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.LightShield);
        var made = New<Kingmaker.Blueprints.Items.Armors.BlueprintItemArmor>("LightShield"); Set(made, "m_Type", type);
        var armor = Blank<ItemEntityArmor>(); Set(armor, "m_Blueprint", made); var shield = Blank<ItemEntityShield>(); Set(shield, "ArmorComponent", armor);
        var hand = Blank<HandSlot>(); Set(hand, "m_Item", shield); Set(hand, "m_Active", true); var set = Blank<HandsEquipmentSet>(); Set(set, "SecondaryHand", hand);
        var body = Blank<UnitBody>(); Set(body, "m_HandsEquipmentSets", new[] { set }); Set(unit.Descriptor, "Body", body);
    }

    sealed class Shielded { public int Worn, Late, With, Without, Alone; public bool Stacks, Danced, Skirnir, Energy; public string Log, Sheet, Before; }

    // KI09A2 and KI09A3: resolved armor class, log, sheet and icons, in whole numbers.
    static void Resolved(bool real)
    {
        BlueprintFeature liege = Granted(15); string tag = real ? "real" : "own";
        UnitEntityData ally = Person("ac-ally-" + tag, 0, 0, 9402f, false), foe = Person("ac-foe-" + tag, 0, 0, 9403f, true), lion = Person("ac-lion-" + tag, 15, 0, 9400f, false);
        Func<string, string, BlueprintBuff> buff = (name, type) =>
        {
            var made = New<BlueprintBuff>(name); made.Stacking = StackingType.Stack; BlueprintComponent part;
            if (real) { part = Real(type, "$" + name); if (type.EndsWith("IfHasShield")) Set(part, "proficiency_groups", new[] { Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.LightShield }); }
            else part = New<CallOfTheWild.NewMechanics.RemoveShieldACBonus>("$" + name);
            made.ComponentsArray = new[] { part }; return made;
        };
        BlueprintBuff dance = buff("Irresistible Dance", "NewMechanics.RemoveShieldACBonus"), combat = buff("Shielded Spell Combat", "Archetypes.Skirnir+RemoveShieldACIfHasShield"), blade = New<BlueprintBuff>("Brilliant Energy"); blade.ComponentsArray = new BlueprintComponent[0];
        if (real) Equip(ally); objectNames[liege] = "Shield of the Liege";
        var glow = Wear(foe, blade); var energy = new Energy { Unit = foe, Source = glow }; var late = new LateShield { Unit = ally };
        Learn(lion, liege); EventBus.Subscribe(late); EventBus.Subscribe(energy);
        Buff danced = null, fought = null; RawShieldLoss stand = null;
        Func<Shielded, bool, string> attack = (one, near) =>
        {
            Move(lion, near ? 9400f : 9900f); late.Value = one.Late; late.Stacks = one.Stacks; energy.On = one.Energy; RuleCalculateAC rule;
            if (one.Danced) { if (real) danced = ally.Descriptor.AddBuff(dance, foe, null); else { stand = new RawShieldLoss { Unit = ally, On = true, Source = danced = Wear(ally, dance) }; EventBus.Subscribe(stand); } }
            if (one.Skirnir) fought = ally.Descriptor.AddBuff(combat, ally, null);
            try { one.Before = Sheet(ally); rule = Rulebook.Trigger(new RuleCalculateAC(foe, ally, AttackType.Melee)); one.Sheet = Sheet(ally); one.Log = LogLines(rule); }
            finally
            {
                if (one.Danced) { if (real) danced.Remove(); else { EventBus.Unsubscribe(stand); ally.Descriptor.Buffs.RawFacts.Remove(danced); } } if (one.Skirnir) fought.Remove();
            }
            return rule.TargetAC.ToString();
        };
        Func<int, int, bool, string, Shielded> play = (worn, coming, stacks, loss) =>
        {
            var one = new Shielded { Worn = worn, Late = coming, Stacks = stacks, Danced = loss.Contains("D"), Skirnir = loss.Contains("S"), Energy = loss.Contains("E") };
            ModifiableValue.Modifier held = worn == 0 ? null : ally.Stats.AC.AddModifier(worn, Wear(lion, named("Shield")), "worn", ModifierDescriptor.Shield);
            // The same attack with one of these effects alone: the weapon's, or else the one that took most; they all take the same shield here.
            string all = loss; bool d = one.Danced, s = one.Skirnir; if (one.Energy) one.Danced = one.Skirnir = false; else if (d) one.Skirnir = false;
            one.Alone = int.Parse(attack(one, false)); one.Danced = d; one.Skirnir = s;
            one.Without = int.Parse(attack(one, false)); one.With = int.Parse(attack(one, true));
            if (held != null) { held.Remove(); lion.Descriptor.Buffs.RawFacts.Clear(); } return one;
        };
        try
        {
            string[] losses = real ? new[] { "", "D", "S", "E", "DE", "SE", "DS", "DSE" } : new[] { "", "D", "E", "DE" };
            int cases = 0, wrong = 0, untold = 0, left = 0; string example = "";
            foreach (int worn in new[] { 0, 1, 2, 5 }) foreach (int coming in new[] { 0, 1, 2, 4 }) foreach (bool stacks in coming == 0 ? new[] { false } : new[] { false, true }) foreach (string loss in losses)
            {
                Shielded one = play(worn, coming, stacks, loss); cases++; int best = Math.Max(worn, stacks ? 0 : coming), adds = loss == "" ? Math.Max(0, 2 - best) : 0;
                string at = "shield " + worn + ", late " + coming + (stacks ? " stacking" : "") + ", " + (loss == "" ? "nothing takes it" : loss) + ": " + one.Without + " without him, " + one.With + " with him, " + one.Alone + " with one loss; log " + one.Log;
                if (one.With != (loss == "" ? one.Without + adds : one.Alone)) { wrong++; example = at; }
                // His entry: what the bonus added to the resolved armor class, once, or none. The late shield is never in the game's list: it is gone by then.
                string[] his = one.Log.Split(new[] { ", " }, StringSplitOptions.None).Where(entry => entry.EndsWith("Shield of the Liege")).ToArray();
                int gone = one.With - (stacks ? coming : Math.Max(0, coming - worn));
                bool told = (adds == 0 ? his.Length == 0 : his.Length == 1 && his[0] == "+" + adds + " Shield of the Liege") && (loss != "" && coming != 0 || 10 + Total(one.Log) == gone);
                if (!told) { untold++; example = at; } if (one.Sheet != one.Before || one.Sheet.Contains("Liege")) { left++; example = one.Before + " then " + one.Sheet; }
            }
            string who = real ? "KI09A2 with Call of the Wild's own two effects" : "KI09A2 with a stand-in for its effect";
            Check(cases == 28 * losses.Length && wrong == 0, who + ": one shield is lost once; the attack resolves as with one of the effects alone, and without any the Lion gives what +2 adds (" + cases + " cases, " + wrong + " wrong) " + (wrong == 0 ? "" : example));
            Check(untold == 0, who.Replace("KI09A2", "KI09A3") + ": the log names the Shield of the Liege once with what it added, and not at all where it added nothing or the shield is gone (" + untold + " wrong) " + (untold == 0 ? "" : example));
            Check(left == 0, who.Replace("KI09A2", "KI09A3") + ": the ally's sheet and icons are the same before and after, and name no Shield of the Liege " + (left == 0 ? "" : example));

            // The reviewed example and its controls, in absolute numbers.
            foreach (var example2 in new[] { new { Worn = 0, Late = 0, Stacks = false, Loss = "", With = 12, Log = "+2 Shield of the Liege" }, new { Worn = 1, Late = 0, Stacks = false, Loss = "", With = 12, Log = "+1 Shield of the Liege, +1 Shield" },
                new { Worn = 1, Late = 4, Stacks = false, Loss = "", With = 14, Log = "+1 Shield" }, new { Worn = 1, Late = 2, Stacks = true, Loss = "", With = 14, Log = "+1 Shield of the Liege, +1 Shield" },
                new { Worn = 1, Late = 0, Stacks = false, Loss = "D", With = 10, Log = "-1 Irresistible Dance, +1 Shield" }, new { Worn = 1, Late = 0, Stacks = false, Loss = "E", With = 10, Log = "-1 Brilliant Energy, +1 Shield" },
                new { Worn = 1, Late = 0, Stacks = false, Loss = "DE", With = 10, Log = "-1 Brilliant Energy, +1 Shield" }, new { Worn = 5, Late = 0, Stacks = false, Loss = "DE", With = 10, Log = "-5 Brilliant Energy, +5 Shield" },
                new { Worn = 1, Late = 2, Stacks = true, Loss = "DE", With = 10, Log = "-3 Brilliant Energy, +1 Shield" }, new { Worn = 0, Late = 4, Stacks = false, Loss = "DE", With = 10, Log = "-4 Brilliant Energy" } })
            {
                Shielded one = play(example2.Worn, example2.Late, example2.Stacks, example2.Loss);
                string told = "shield +" + example2.Worn + (example2.Late == 0 ? "" : ", another mod's late +" + example2.Late + (example2.Stacks ? " that stacks" : "")) + (example2.Loss.Contains("D") ? ", Irresistible Dance" : "") + (example2.Loss.Contains("E") ? ", Brilliant Energy" : "") +
                    ": armor class " + one.With + " (" + one.Without + " without the Lion); log: " + (one.Log == "" ? "nothing" : one.Log) + "; sheet before and after " + one.Before + (one.Before == one.Sheet ? "" : " / " + one.Sheet);
                Row(told); Check(one.With == example2.With && one.Log == example2.Log && one.Sheet == one.Before, (real ? "KI09A2 real classes, " : "KI09A2 ") + "expected armor class " + example2.With + " and log " + example2.Log);
            }
        }
        finally { EventBus.Unsubscribe(late); EventBus.Unsubscribe(energy); foe.Descriptor.Buffs.RawFacts.Remove(glow); Move(lion, 9900f); }
    }
    static readonly Dictionary<string, BlueprintBuff> nameds = new Dictionary<string, BlueprintBuff>();
    static BlueprintBuff named(string name) { BlueprintBuff made; if (!nameds.TryGetValue(name, out made)) { nameds[name] = made = New<BlueprintBuff>(name); made.ComponentsArray = new BlueprintComponent[0]; } return made; }
    static void OwnShields() { Resolved(false); }

    // ---- Call of the Wild's own code ----
    // A method's calls, strings and fields in order, read and never run.
    static List<string> Reads(MethodBase method)
    {
        return HarmonyLib.PatchProcessor.GetOriginalInstructions(method).Where(one => one.operand is MemberInfo || one.operand is string)
            .Select(one => one.operand is string ? "\"" + one.operand + "\"" : ((MemberInfo)one.operand).Name).ToList();
    }

    // KI09A1: what that build does with Unbreakable Heart, and the three kinds of save with and without the mod, the Heart, and another effect's reroll.
    static void WildFrights()
    {
        List<string> heartFix = Reads(W("Rebalance").GetMethod("fixSpellUnbreakableHeartBuff", F)), everyFix = Reads(W("Rebalance").GetMethod("fixSuppressBuffs", F));
        bool cleared = heartFix.Contains("\"6603b27034f694e44a407a9cdf77c67e\"") && heartFix.Contains("createContextActionRemoveBuffsByDescriptor") && heartFix.Contains("CreateAddFactContextActions") && heartFix.Last() == "RemoveComponent";
        MethodBase loads = Wild.GetTypes().Where(type => type.FullName.StartsWith("CallOfTheWild.Main")).SelectMany(type => type.GetMethods(F | BindingFlags.DeclaredOnly)).Single(method => method.GetMethodBody() != null && Reads(method).Contains("fixSpellUnbreakableHeartBuff"));
        List<string> order = Reads(loads); bool first = order.IndexOf("fixSpellUnbreakableHeartBuff") < order.IndexOf("fixSuppressBuffs") && order.IndexOf("fixSuppressBuffs") > 0;
        Check(cleared && first && everyFix.Contains("ReplaceComponent"), "KI09A1 contract of Call of the Wild 1.14.4c-2.1: Unbreakable Heart loses its suppression for one clearing of fears when it is cast, before the other suppressing effects get that mod's own component");

        BlueprintAbility call = AbilityOf(Granted(2)); var fearful = SpellDescriptor.Fear | SpellDescriptor.Frightened;
        UnitEntityData foe = Person("wild-foe", 0, 0, 9601f, true), lion = Person("wild-lion", 5, 4, 9600f, false), ally = Person("wild-ally", 0, 0, 9601f, false); Cast(lion, call); Level(ally, 1);
        BlueprintAbility unclear = Effect("a fright under a condition of another mod", SpellDescriptor.None, SavingThrowType.Will, Saved(When(Asks<ForeignCondition>(null), Apply(frightened), null), null));
        var native = New<BlueprintBuff>("Unbreakable Heart"); native.Stacking = StackingType.Stack; var still = New<SuppressBuffs>("$native"); still.Descriptor = fearful; still.Schools = new SpellSchool[0]; still.Buffs = new BlueprintBuff[0]; native.ComponentsArray = new BlueprintComponent[] { still };
        // As the method read above leaves it: the game's own action, once, when the effect begins.
        var wild = New<BlueprintBuff>("Unbreakable Heart (Call of the Wild)"); wild.Stacking = StackingType.Stack; var clears = New<AddFactContextActions>("$wild"); var removal = New<ContextActionRemoveBuffsByDescriptor>("$clears"); removal.SpellDescriptor = fearful; removal.NotSelf = true;
        clears.Activated = Do(removal); clears.Deactivated = Do(); clears.NewRound = Do(); wild.ComponentsArray = new BlueprintComponent[] { clears };
        // An effect that does hold fears down in that build, with its real component: Intellect Fortress.
        var fortress = New<BlueprintBuff>("Intellect Fortress (Call of the Wild)"); fortress.Stacking = StackingType.Stack; BlueprintComponent holds = Real("BuffMechanics.SuppressBuffsCorrect", "$holds"); SpellDescriptorWrapper kinds = SpellDescriptor.Fear | SpellDescriptor.Emotion | SpellDescriptor.NegativeEmotion;
        Set(holds, "Descriptor", kinds); Set(holds, "Schools", new SpellSchool[0]); Set(holds, "Buffs", new BlueprintBuff[0]); fortress.ComponentsArray = new[] { holds };

        var effects = new[] { new { Effect = fear, Name = "a fear that frightens (Fear)", Bonus = 4, Frightens = true, Told = true }, new { Effect = doom, Name = "a fear that does not (Doom)", Bonus = 4, Frightens = false, Told = true },
            new { Effect = moan, Name = "a fright without the fear descriptor (Frightful Moan)", Bonus = 0, Frightens = true, Told = true }, new { Effect = hold, Name = "unrelated (Hold Person)", Bonus = 0, Frightens = false, Told = true },
            new { Effect = unclear, Name = "ambiguous (a fright under another mod's condition)", Bonus = 0, Frightens = true, Told = false } };
        var patch = new HarmonyLib.Harmony("kmc.test.cavalier.lion.wild"); MethodInfo asks = W("BuffMechanics.Buff_Activate_Patch").GetMethod("Prefix", F), activates = typeof(Buff).GetMethod("Activate", F);
        // The die that another effect already rolls twice.
        var rerolling = New<BlueprintFeature>("OtherReroll"); rerolling.Ranks = 1; var rival = New<OtherReroll>("$rival"); rival.Best = true; rerolling.ComponentsArray = new BlueprintComponent[] { rival };
        int cases = 0, wrong = 0; string example = "";
        try
        {
            foreach (bool mod in new[] { false, true })
            {
                if (mod) patch.Patch(activates, new HarmonyLib.HarmonyMethod(asks));
                foreach (BlueprintBuff worn in mod ? new[] { null, wild, fortress } : new[] { null, native })
                {
                    Buff heart = worn == null ? null : ally.Descriptor.AddBuff(worn, ally, null); bool held = ReferenceEquals(worn, native) || ReferenceEquals(worn, fortress);
                    foreach (bool again in new[] { false, true })
                    {
                        Feature other = again ? Learn(ally, rerolling) : null;
                        foreach (var one in effects)
                        {
                            Play(foe, ally, one.Effect, null, 1, 1, 1, 1, 1, 1); RuleSavingThrow save = saves.All.Single(); cases++; int rolls = save.D20.RollHistory.Count, bonus = save.StatValue;
                            bool suffers = one.Frightens && !held; int die = again || suffers && one.Told ? 2 : 1, charisma = one.Bonus != 0 || suffers && one.Told ? 4 : 0;
                            string at = (mod ? "with Call of the Wild" : "without it") + ", " + (worn == null ? "no Heart" : worn.name2()) + (again ? ", another effect rolls twice" : "") + ", " + one.Name + ": " + rolls + (rolls == 1 ? " die" : " dice") + ", Charisma +" + bonus + ", " + (frightenedAfter ? "frightened" : "not frightened");
                            Row(at); if (rolls != die || bonus != charisma || frightenedAfter != suffers || save.IsPassed) { wrong++; example = at + " (expected " + die + ", +" + charisma + ", " + suffers + ")"; }
                        }
                        if (again) ally.Descriptor.Progression.Features.RemoveFact(other);
                    }
                    if (heart != null) heart.Remove();
                }
            }
        }
        finally { patch.UnpatchAll("kmc.test.cavalier.lion.wild"); }
        Check(cases == 50 && wrong == 0, "KI09A1 three kinds of save and two of fear, with and without Call of the Wild's own classes, Unbreakable Heart and another effect's reroll: the Charisma by the fear descriptor or a fright that can happen, one die more only for a fright that can happen, never a third (" + cases + " cases, " + wrong + " wrong) " + example);
        var member = W("BuffMechanics.UnitPartBuffSuppressSaved"); string[] lists = { "m_SpellDescriptors", "m_SpellSchools", "m_Buffs" };
        Check(typeof(UnitPart).IsAssignableFrom(member) && lists.All(list => member.GetField(list, BindingFlags.Instance | BindingFlags.NonPublic) != null), "KI09A1 contract: that build's suppression part has the name and the three lists this mod reads");
    }
    static string name2(this BlueprintBuff buff) { return objectNames[buff]; }

    // All of it with the real classes. False without them: then nothing of this is claimed.
    static void Real()
    {
        if (Wild == null) { Console.WriteLine("    NOT RUN beside the real Call of the Wild: that build is not installed here; only the stand-ins were used"); return; }
        WildFrights(); Resolved(true);
    }
}
