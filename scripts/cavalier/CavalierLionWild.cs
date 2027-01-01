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

// KI09A, second and third round: the Lion beside the real classes of Call of the Wild (the one pinned build, loaded from the installed file; nothing of it is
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
    // The sheet's armor class and its list, and the icons the game shows for the unit.
    static string Sheet(UnitEntityData unit)
    {
        return unit.Stats.AC.ModifiedValue + "/" + unit.Stats.AC.Touch + "/" + unit.Stats.AC.FlatFooted + " [" + Entries(() => StatModifiersBreakdown.AddStatModifiers(unit.Stats.AC)) + "] icons [" + Icons(unit) + "]";
    }

    // The unit's icons by the game's own list: CharacterBuffPartVm, run here as it is. It takes the unit's effects that their blueprint does not hide and gives each its
    // picture. The portrait row and the sheet's page make the same list, but need the engine to draw it: Shown() reads that from their code.
    static readonly Type iconList = typeof(BuffCollection).Assembly.GetType("Kingmaker.UI._ConsoleUI.Common.Character.CharacterBuffPartVm", true);
    static string Icons(UnitEntityData unit)
    {
        var list = (IDisposable)Activator.CreateInstance(iconList, unit);
        try
        {
            return string.Join(", ", ((IEnumerable)iconList.GetProperty("Buffs").GetValue(list, null)).Cast<object>().Select(one =>
            {
                object icon = one.GetType().GetProperty("Icon").GetValue(one, null), picture = icon.GetType().GetProperty("Value").GetValue(icon, null);
                return ((Buff)one.GetType().GetProperty("Buff").GetValue(one, null)).Name + (picture == null ? " without a picture" : "");
            }).ToArray());
        }
        finally { list.Dispose(); }
    }
    // A picture the engine takes for a live one; nothing is drawn here.
    static UnityEngine.Sprite Picture() { var made = Blank<UnityEngine.Sprite>(); Set(made, "m_CachedPtr", new IntPtr(1)); return made; }
    static BlueprintBuff Effect(string name, bool picture, bool hidden)
    {
        BlueprintBuff made = New<BlueprintBuff>(name); made.ComponentsArray = new BlueprintComponent[0]; if (picture) Set(made, "m_Icon", Picture());
        FieldInfo flags = typeof(BlueprintBuff).GetField("m_Flags", F); flags.SetValue(made, Enum.Parse(flags.FieldType, hidden ? "HiddenInUi" : "0")); return made;
    }
    // With the context that the game's own effects have: it is asked for the picture.
    static Buff Bears(UnitEntityData unit, BlueprintBuff buff) { Buff worn = Wear(unit, buff); Set(worn, "m_Context", new MechanicsContext(unit, unit.Descriptor, buff)); return worn; }
    const string Usual = "Bless, Plain without a picture";
    // What every ally below has on: a visible effect with a picture, a hidden one with a picture, a visible one without, and a class feature with a picture.
    static void Dress(UnitEntityData unit)
    {
        Bears(unit, Effect("Bless", true, false)); Bears(unit, Effect("Hidden", true, true)); Bears(unit, Effect("Plain", false, false));
        var feature = New<BlueprintFeature>("Class feature"); feature.Ranks = 1; feature.ComponentsArray = new BlueprintComponent[0]; Set(feature, "m_Icon", Picture()); Learn(unit, feature);
    }
    static void Shown()
    {
        UnitEntityData unit = Person("icons", 0, 0, 9451f, false); string none = Icons(unit); Dress(unit); string usual = Icons(unit);
        Buff seen = Bears(unit, Effect("Shield of the Liege", true, false)); string wrong = Icons(unit); unit.Descriptor.Buffs.RawFacts.Remove(seen); string gone = Icons(unit);
        Row("icons: with no effect [" + none + "]; with Bless, a hidden effect, one without a picture and a class feature [" + usual + "]; were the Lion's bonus an effect of the ally [" + wrong + "]");
        Check(none == "" && usual == Usual && wrong == Usual + ", Shield of the Liege" && gone == usual && unit.Descriptor.Buffs.RawFacts.Count == 3 && unit.Descriptor.Progression.Features.RawFacts.Count == 1,
            "KI09A3 the game's own icon list tells a visible effect from a hidden one, from one without a picture and from a class feature, and would show an icon of the Lion's");
        Func<string, string, bool> same = (type, method) =>
        {
            Type list = typeof(BuffCollection).Assembly.GetType(type, true); // With what the compiler made of the method's own conditions.
            List<string> reads = new[] { list }.Concat(list.GetNestedTypes(F)).SelectMany(one => one.GetMethods(F | BindingFlags.DeclaredOnly)).Where(one => (one.Name == method || one.Name.StartsWith("<" + method + ">")) && one.GetMethodBody() != null).SelectMany(one => Reads(one)).ToList();
            return reads.Contains("get_IsHiddenInUI") && !reads.Contains("get_Progression") && !reads.Contains("get_Features");
        };
        Check(same("Kingmaker.UI.Group.GroupCharacterBuffs", "Initialize") && same("Kingmaker.UI.ServiceWindow.CharacterScreen.CharSBuffsAndConditions", "FillData"), "KI09A3 contract: the portrait's row and the sheet's page leave out what its blueprint hides, and read no class features");
    }
    // The icons and the numbers while the calculation is settled.
    sealed class Watch : IGlobalRulebookHandler<RuleCalculateAC>
    {
        public UnitEntityData Unit; public string Icons;
        public void OnEventAboutToTrigger(RuleCalculateAC evt) { }
        public void OnEventDidTrigger(RuleCalculateAC evt) { if (ReferenceEquals(evt.Target, Unit)) Icons = CavalierLionProbe.Icons(Unit); }
    }
    // What took from or added to the calculation beside the stat: each source with its amount, and the weapon's.
    static string Sources(RuleCalculateAC rule)
    {
        string all = string.Join(", ", rule.BonusSources.Select(one => (one.Bonus < 0 ? "" : "+") + one.Bonus + " " + (one.Source == null ? "unknown" : one.Source.Name)).ToArray());
        return all + (rule.BrilliantEnergy == null ? "" : (all == "" ? "" : ", ") + rule.BrilliantEnergyBonus + " by the weapon");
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

    sealed class Shielded { public int Worn, Late, With, Without; public bool Stacks, Danced, Skirnir, Energy, Other, Unknown; public string Log, Sheet, Before, During, Took; }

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
        // Not shields, and no business of his: an effect that takes 2 from the same attack, a natural armor of 3, and a shield taken by an effect with no name.
        var other = new Unrelated { Unit = ally, Source = Wear(lion, named("Cleave")) }; var unknown = new RawShieldLoss { Unit = ally }; var watch = new Watch { Unit = ally }; Dress(ally);
        Learn(lion, liege); EventBus.Subscribe(late); EventBus.Subscribe(energy); EventBus.Subscribe(other); EventBus.Subscribe(unknown); EventBus.Subscribe(watch);
        Buff danced = null, fought = null; RawShieldLoss stand = null;
        Func<Shielded, bool, string> attack = (one, near) =>
        {
            Move(lion, near ? 9400f : 9900f); late.Value = one.Late; late.Stacks = one.Stacks; energy.On = one.Energy; other.On = one.Other; unknown.On = one.Unknown; RuleCalculateAC rule;
            if (one.Danced) { if (real) danced = ally.Descriptor.AddBuff(dance, foe, null); else { stand = new RawShieldLoss { Unit = ally, On = true, Source = danced = Bears(ally, dance) }; EventBus.Subscribe(stand); } }
            if (one.Skirnir) fought = ally.Descriptor.AddBuff(combat, ally, null);
            try { one.Before = Sheet(ally); rule = Rulebook.Trigger(new RuleCalculateAC(foe, ally, AttackType.Melee)); one.Sheet = Sheet(ally); one.During = watch.Icons; one.Log = LogLines(rule); one.Took = Sources(rule); }
            finally
            {
                if (one.Danced) { if (real) danced.Remove(); else { EventBus.Unsubscribe(stand); ally.Descriptor.Buffs.RawFacts.Remove(danced); } } if (one.Skirnir) fought.Remove();
            }
            return rule.TargetAC.ToString();
        };
        Func<int, int, bool, string, Shielded> play = (worn, coming, stacks, loss) =>
        {
            var one = new Shielded { Worn = worn, Late = coming, Stacks = stacks, Danced = loss.Contains("D"), Skirnir = loss.Contains("S"), Energy = loss.Contains("E"), Other = loss.Contains("O"), Unknown = loss.Contains("U") };
            ModifiableValue.Modifier held = worn == 0 ? null : ally.Stats.AC.AddModifier(worn, Wear(lion, named("Shield")), "worn", ModifierDescriptor.Shield), hide = one.Other ? ally.Stats.AC.AddModifier(3, Wear(lion, named("Natural armor")), "hide", ModifierDescriptor.NaturalArmor) : null;
            one.Without = int.Parse(attack(one, false)); one.With = int.Parse(attack(one, true));
            if (held != null) held.Remove(); if (hide != null) hide.Remove(); lion.Descriptor.Buffs.RawFacts.Clear(); return one;
        };
        try
        {
            string[] losses = real ? new[] { "", "D", "S", "E", "DE", "SE", "DS", "DSE" } : new[] { "", "D", "E", "DE" };
            int cases = 0, wrong = 0, untold = 0, left = 0; string example = "";
            foreach (int worn in new[] { 0, 1, 2, 5 }) foreach (int coming in new[] { 0, 1, 2, 4 }) foreach (bool stacks in coming == 0 ? new[] { false } : new[] { false, true }) foreach (string loss in losses)
            {
                Shielded one = play(worn, coming, stacks, loss); cases++; int best = Math.Max(worn, stacks ? 0 : coming), adds = loss == "" ? Math.Max(0, 2 - best) : 0;
                // In whole numbers, from the rules: 10, and the shields as they stack. Each loss takes what the shields add up to; of a smaller one that did not count, that is too much,
                // and where one effect alone takes the shield the game keeps that. Where several do, the shield he covers is gone once, and no more than it: 10.
                int raised = best + (stacks ? coming : 0), idle = stacks ? 0 : Math.Min(worn, coming), without = 10 + raised - loss.Length * (worn + coming), expected = loss == "" ? without + adds : loss.Length == 1 ? 10 - idle : 10;
                string at = "shield " + worn + ", late " + coming + (stacks ? " stacking" : "") + ", " + (loss == "" ? "nothing takes it" : loss) + ": " + one.Without + " without him, " + one.With + " with him, expected " + without + " and " + expected + "; log " + one.Log + "; beside the stat " + one.Took;
                if (one.With != expected || one.Without != without) { wrong++; if (example == "") example = at; }
                // His entry: what the bonus added to the resolved armor class, once, or none. The late shield is never in the game's list: it is gone by then.
                string[] his = one.Log.Split(new[] { ", " }, StringSplitOptions.None).Where(entry => entry.EndsWith("Shield of the Liege")).ToArray();
                int gone = one.With - (stacks ? coming : Math.Max(0, coming - worn));
                bool told = (adds == 0 ? his.Length == 0 : his.Length == 1 && his[0] == "+" + adds + " Shield of the Liege") && 10 + Total(one.Log) == gone;
                if (!told) { untold++; example = at; } string marks = (loss.Contains("D") ? ", Irresistible Dance without a picture" : "") + (loss.Contains("S") ? ", Shielded Spell Combat without a picture" : "");
                if (one.Sheet != one.Before || !one.Sheet.EndsWith("icons [" + Usual + marks + "]") || one.During != Usual + marks) { left++; example = one.Before + " then " + one.Sheet + ", during " + one.During; }
            }
            string who = real ? "KI09A2 with Call of the Wild's own two effects" : "KI09A2 with a stand-in for its effect";
            Check(cases == 28 * losses.Length && wrong == 0, who + ": a shield taken by several effects costs what it gave, once; one effect alone is as the game has it, and without any the Lion gives what +2 adds (" + cases + " cases, " + wrong + " wrong) " + (wrong == 0 ? "" : example));
            Check(untold == 0, who.Replace("KI09A2", "KI09A3") + ": the log names the Shield of the Liege once with what it added, and not at all where it added nothing or the shield is gone (" + untold + " wrong) " + (untold == 0 ? "" : example));
            Check(left == 0, who.Replace("KI09A2", "KI09A3") + ": the ally's sheet and the icons the game shows are the same before, during and after, and none is the Lion's " + (left == 0 ? "" : example));

            // The reviewed example and its controls, in absolute numbers.
            foreach (var example2 in new[] { new { Worn = 0, Late = 0, Stacks = false, Loss = "", With = 12, Log = "+2 Shield of the Liege" }, new { Worn = 1, Late = 0, Stacks = false, Loss = "", With = 12, Log = "+1 Shield of the Liege, +1 Shield" },
                new { Worn = 1, Late = 4, Stacks = false, Loss = "", With = 14, Log = "+1 Shield" }, new { Worn = 1, Late = 2, Stacks = true, Loss = "", With = 14, Log = "+1 Shield of the Liege, +1 Shield" },
                new { Worn = 1, Late = 0, Stacks = false, Loss = "D", With = 10, Log = "-1 Irresistible Dance, +1 Shield" }, new { Worn = 1, Late = 0, Stacks = false, Loss = "E", With = 10, Log = "-1 Brilliant Energy, +1 Shield" },
                new { Worn = 1, Late = 0, Stacks = false, Loss = "DE", With = 10, Log = "-1 Brilliant Energy, +1 Shield" }, new { Worn = 5, Late = 0, Stacks = false, Loss = "DE", With = 10, Log = "-5 Brilliant Energy, +5 Shield" },
                new { Worn = 1, Late = 2, Stacks = true, Loss = "DE", With = 10, Log = "-3 Brilliant Energy, +1 Shield" }, new { Worn = 0, Late = 4, Stacks = false, Loss = "DE", With = 10, Log = "-4 Brilliant Energy" },
                // Two shields that do not stack (review 2): several effects take it once, one effect alone stays the game's.
                new { Worn = 1, Late = 4, Stacks = false, Loss = "DE", With = 10, Log = "-4 Brilliant Energy, +1 Shield" }, new { Worn = 5, Late = 4, Stacks = false, Loss = "DE", With = 10, Log = "-5 Brilliant Energy, +5 Shield" },
                new { Worn = 1, Late = 4, Stacks = false, Loss = "D", With = 9, Log = "-5 Irresistible Dance, +1 Shield" }, new { Worn = 5, Late = 4, Stacks = false, Loss = "D", With = 6, Log = "-9 Irresistible Dance, +5 Shield" },
                new { Worn = 1, Late = 4, Stacks = false, Loss = "E", With = 9, Log = "-5 Brilliant Energy, +1 Shield" }, new { Worn = 5, Late = 4, Stacks = false, Loss = "E", With = 6, Log = "-9 Brilliant Energy, +5 Shield" },
                new { Worn = 1, Late = 4, Stacks = true, Loss = "DE", With = 10, Log = "-5 Brilliant Energy, +1 Shield" }, new { Worn = 5, Late = 4, Stacks = true, Loss = "DE", With = 10, Log = "-9 Brilliant Energy, +5 Shield" },
                // What is not a shield stays: 3 of natural armor and 2 taken by another effect.
                new { Worn = 1, Late = 4, Stacks = false, Loss = "DEO", With = 11, Log = "-4 Brilliant Energy, -2 Cleave, +1 Shield, +3 Natural armor" }, new { Worn = 5, Late = 4, Stacks = false, Loss = "DEO", With = 11, Log = "-5 Brilliant Energy, -2 Cleave, +5 Shield, +3 Natural armor" },
                // An effect this mod does not know is not guessed at: beside the weapon nothing is put right, and beside both its own loss stays.
                new { Worn = 1, Late = 4, Stacks = false, Loss = "EU", With = 3, Log = "-5 Brilliant Energy, -6 Other, +1 Shield" }, new { Worn = 1, Late = 4, Stacks = false, Loss = "DEU", With = 4, Log = "-4 Brilliant Energy, -6 Other, +1 Shield" } })
            {
                Shielded one = play(example2.Worn, example2.Late, example2.Stacks, example2.Loss);
                string told = "shield +" + example2.Worn + (example2.Late == 0 ? "" : ", another mod's late +" + example2.Late + (example2.Stacks ? " that stacks" : "")) + (example2.Loss.Contains("D") ? ", Irresistible Dance" : "") + (example2.Loss.Contains("E") ? ", Brilliant Energy" : "") + (example2.Loss.Contains("O") ? ", natural armor +3 and a -2 that is no shield" : "") + (example2.Loss.Contains("U") ? ", an unknown effect that takes the shield" : "") +
                    ": armor class " + one.With + " (" + one.Without + " without the Lion); beside the stat: " + (one.Took == "" ? "nothing" : one.Took) + "; log: " + (one.Log == "" ? "nothing" : one.Log) + "; sheet before and after " + one.Before + (one.Before == one.Sheet ? "" : " / " + one.Sheet);
                Row(told); Check(one.With == example2.With && one.Log == example2.Log && one.Sheet == one.Before && one.Sheet.EndsWith("icons [" + one.During + "]"), (real ? "KI09A2 real classes, " : "KI09A2 ") + "expected armor class " + example2.With + " and log " + example2.Log);
            }
        }
        finally { EventBus.Unsubscribe(late); EventBus.Unsubscribe(energy); EventBus.Unsubscribe(other); EventBus.Unsubscribe(unknown); EventBus.Unsubscribe(watch); foe.Descriptor.Buffs.RawFacts.Remove(glow); Move(lion, 9900f); }
    }
    static readonly Dictionary<string, BlueprintBuff> nameds = new Dictionary<string, BlueprintBuff>();
    static BlueprintBuff named(string name) { BlueprintBuff made; if (!nameds.TryGetValue(name, out made)) { nameds[name] = made = New<BlueprintBuff>(name); made.ComponentsArray = new BlueprintComponent[0]; } return made; }
    static void OwnShields() { Shown(); Resolved(false); }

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
