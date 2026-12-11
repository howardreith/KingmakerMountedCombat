// Compiled by scripts/Test-ProperFlankingCoverCompatibility.ps1 (Windows PowerShell's Add-Type, C# 5) against the INSTALLED
// Assembly-CSharp, UnityEngine.CoreModule, 0Harmony12, Call of the Wild and Proper Flanking 2. Not part of the product or of the
// offline test executable.
//
// A detached process has no game: no units, no area, no rules. To run Proper Flanking 2's own cover methods anyway, this check's
// own Harmony owner rewrites, in those methods only, the calls that would reach the game, so that they read the doubles below:
//   hasCoverFrom      : UnitEntityData.get_Position, UnitEntityData.get_View, GameHelper.GetTargetsAround,
//                       UnitEntityData.Get<UnitPartIgnoreCoverFromOneUnit>, UnitPartIgnoreCoverFromOneUnit.active and
//                       Cover.providesCoverToFrom (the per-provider contribution, scripted per provider).
//   the AoO prefix    : UnitEntityData.GetFirstWeapon, ItemEntity<BlueprintItemWeapon>.get_Blueprint,
//                       BlueprintItemWeapon.get_AttackType.
//   the AC prefix     : RulebookEvent.get_Reason, RuleCalculateAC.AddBonus (recorded) and its reads of Cover's static bonus
//                       values and facts (behind Cover's type initializer, which reads Proper Flanking's settings file; the
//                       values used are the installed defaults, 4 and 2); its target, initiator and attack type are the
//                       rule's own fields, set on the rule object.
// Everything else in those methods is Proper Flanking's own installed IL, run as compiled: hasCoverFrom's provider loop, its
// counting (isNone), combining (or), early return (isFull) and one-provider exemption; the AoO prefix's zero test; the AC prefix's
// isFull/isPartial branches and bonus values. The product's rewrite (ProperFlankingCoverCompatibility) is applied by the product's
// own binding code, through the installed Harmony12, beside this redirection.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.View;
using ProperFlanking20;
using UnityEngine;

public static class KmcPf2Double
{
    public static readonly List<UnitEntityData> Around = new List<UnitEntityData>();
    public static readonly Dictionary<UnitEntityData, int> Masks = new Dictionary<UnitEntityData, int>();
    public static readonly List<UnitEntityData[]> Pairs = new List<UnitEntityData[]>();
    public static readonly List<string> ProviderCalls = new List<string>();
    public static readonly Dictionary<UnitEntityData, string> Names = new Dictionary<UnitEntityData, string>();
    public static bool IgnoreOne;
    public static Cover.UnitPartIgnoreCoverFromOneUnit IgnorePartInstance;
    public static AttackType WeaponAttackType = AttackType.Melee;
    public static AttackType LastAttackType = AttackType.Melee;
    public static int AcBonus;
    public static int AcBonusCalls;
    public static int Redirected;
    public static readonly List<string> RedirectedNames = new List<string>();
    // Proper Flanking's armour-class values and facts, read by its armour-class prefix from Cover's static fields. Those fields
    // live behind Cover's type initializer, which reads Main.settings and with it Proper Flanking's settings file; a detached
    // process must not run it, so the prefix reads these instead (its installed defaults are 4 and 2).
    public static int CoverAcBonus = 4;
    public static int PartialCoverAcBonus = 2;
    public static Fact SoftCoverFact, PartialSoftCoverFact, VeeringFact;
    public static Kingmaker.Blueprints.Items.Ecnchantments.BlueprintWeaponEnchantment Veering;

    public static void Reset()
    {
        Around.Clear();
        Masks.Clear();
        ProviderCalls.Clear();
        IgnoreOne = false;
        WeaponAttackType = AttackType.Melee;
        AcBonus = 0;
        AcBonusCalls = 0;
    }

    public static string NameOf(UnitEntityData unit)
    {
        string name;
        return unit == null ? "null" : Names.TryGetValue(unit, out name) ? name : "?";
    }

    // The product's pair reading, as the test scripts it: two distinct units listed together as one pair.
    public static bool SamePair(UnitEntityData first, UnitEntityData second)
    {
        if (first == null || second == null || ReferenceEquals(first, second)) return false;
        foreach (var pair in Pairs)
        {
            if ((ReferenceEquals(pair[0], first) && ReferenceEquals(pair[1], second)) || (ReferenceEquals(pair[0], second) && ReferenceEquals(pair[1], first))) return true;
        }
        return false;
    }

    // The trace's readings of a unit, from the same table.
    public static string Role(UnitEntityData unit)
    {
        foreach (var pair in Pairs)
        {
            if (ReferenceEquals(pair[0], unit)) return "rider";
            if (ReferenceEquals(pair[1], unit)) return "mount";
        }
        return null;
    }

    public static UnitEntityData Partner(UnitEntityData unit)
    {
        foreach (var pair in Pairs)
        {
            if (ReferenceEquals(pair[0], unit)) return pair[1];
            if (ReferenceEquals(pair[1], unit)) return pair[0];
        }
        return null;
    }

    public static Vector3 Position(UnitEntityData unit) { return Vector3.zero; }
    public static UnitEntityView View(UnitEntityData unit) { return null; }
    public static IEnumerable<UnitEntityData> TargetsAround(Vector3 point, float radius, bool checkLos, bool includeDead) { return Around.ToArray(); }
    public static Cover.UnitPartIgnoreCoverFromOneUnit IgnorePart(UnitEntityData unit) { return IgnoreOne ? IgnorePartInstance : null; }
    public static bool IgnoreActive(Cover.UnitPartIgnoreCoverFromOneUnit part, ItemEntityWeapon weapon) { return IgnoreOne; }

    public static Cover.CoverType Provides(UnitEntityData cover, UnitEntityData unit, UnitEntityData attacker, AttackType attackType)
    {
        ProviderCalls.Add(NameOf(cover));
        LastAttackType = attackType;
        int mask;
        return Masks.TryGetValue(cover, out mask) ? (Cover.CoverType)mask : Cover.CoverType.None;
    }

    public static ItemEntityWeapon FirstWeapon(UnitEntityData unit) { return null; }
    public static BlueprintItemWeapon WeaponBlueprint(ItemEntity<BlueprintItemWeapon> item) { return null; }
    public static AttackType BlueprintAttackType(BlueprintItemWeapon blueprint) { return WeaponAttackType; }

    public static RuleReason Reason(RulebookEvent evt) { return null; }
    public static void AddBonus(RuleCalculateAC evt, int bonus, Fact source) { AcBonus += bonus; AcBonusCalls++; }

    private static MethodInfo Own(string name) { return typeof(KmcPf2Double).GetMethod(name, BindingFlags.Static | BindingFlags.Public); }

    // The game-facing call this check replaces, or null.
    private static MethodInfo ReplacementFor(MethodBase called)
    {
        if (called == null) return null;
        var type = called.DeclaringType;
        var name = called.Name;
        if (type == typeof(UnitEntityData) && name == "get_Position") return Own("Position");
        if (type == typeof(UnitEntityData) && name == "get_View") return Own("View");
        if (type == typeof(GameHelper) && name == "GetTargetsAround") return Own("TargetsAround");
        if (type == typeof(UnitEntityData) && name == "Get" && called.IsGenericMethod &&
            called.GetGenericArguments()[0] == typeof(Cover.UnitPartIgnoreCoverFromOneUnit)) return Own("IgnorePart");
        if (type == typeof(Cover.UnitPartIgnoreCoverFromOneUnit) && name == "active") return Own("IgnoreActive");
        if (type == typeof(Cover) && name == "providesCoverToFrom") return Own("Provides");
        if (type == typeof(UnitEntityData) && name == "GetFirstWeapon") return Own("FirstWeapon");
        if (type == typeof(ItemEntity<BlueprintItemWeapon>) && name == "get_Blueprint") return Own("WeaponBlueprint");
        if (type == typeof(BlueprintItemWeapon) && name == "get_AttackType") return Own("BlueprintAttackType");
        if (type == typeof(RulebookEvent) && name == "get_Reason") return Own("Reason");
        if (type == typeof(RuleCalculateAC) && name == "AddBonus") return Own("AddBonus");
        return null;
    }

    private static string FieldFor(string name)
    {
        switch (name)
        {
            case "cover_ac_bonus": return "CoverAcBonus";
            case "partial_cover_ac_bonus": return "PartialCoverAcBonus";
            case "soft_cover_fact": return "SoftCoverFact";
            case "partial_soft_cover_fact": return "PartialSoftCoverFact";
            case "veering_fact": return "VeeringFact";
            case "veering": return "Veering";
            default: return null;
        }
    }

    // Another owner's transpiler that runs before the product's and hides its call site: Proper Flanking's providesCoverToFrom call
    // becomes this check's Provides (the same arguments and answer).
    public static IEnumerable<CodeInstruction> HideSite(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            var called = instruction.operand as MethodBase;
            if (instruction.opcode == OpCodes.Call && called != null && called.DeclaringType == typeof(Cover) && called.Name == "providesCoverToFrom")
                yield return new CodeInstruction(OpCodes.Call, Own("Provides")) { labels = instruction.labels, blocks = instruction.blocks };
            else
                yield return instruction;
        }
    }

    public static IEnumerable<CodeInstruction> Redirect(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            var field = instruction.operand as FieldInfo;
            if (instruction.opcode == OpCodes.Ldsfld && field != null && field.DeclaringType == typeof(Cover))
            {
                var mapped = FieldFor(field.Name);
                var own = mapped == null ? null : typeof(KmcPf2Double).GetField(mapped, BindingFlags.Static | BindingFlags.Public);
                if (own == null) throw new InvalidOperationException("No double for Cover." + field.Name);
                RedirectedNames.Add("Cover." + field.Name);
                instruction.operand = own;
                Redirected++;
            }
            if (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt)
            {
                var replacement = ReplacementFor(instruction.operand as MethodBase);
                if (replacement != null)
                {
                    RedirectedNames.Add(((MethodBase)instruction.operand).DeclaringType.Name + "." + ((MethodBase)instruction.operand).Name);
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    Redirected++;
                }
            }
            yield return instruction;
        }
    }
}
