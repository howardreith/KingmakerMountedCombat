using System;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Enums;

namespace KingmakerMountedCombat.Integration
{
    // The Cavalier shares the native proficiency features with the fighter (as the Gunslinger does), so other mods' extensions of
    // those features reach a Cavalier exactly as they reach a fighter. Only these proficiency extensions are accepted, each
    // identified by its defining assembly, full type name and exact field types, and checked by content; any other foreign
    // component still refuses the donor (no blanket exemption, no dependency: nothing here loads or references another mod).
    //
    // Contracts read from the installed mods (owner's installation, 2026-12-13; summaries only):
    //   TweakOrTreat.AddProficienciesIfFeature  (feature, ArmorProficiencies, WeaponProficiencies): adds those proficiencies only
    //     while the unit has `feature` (TweakOrTreat moves the martial proficiency's race-restricted grants behind the racial
    //     weapon familiarity features).
    //   TweakOrTreat.AddFactIfFeature (feature, fact, added): adds `fact` while the unit has `feature` (TweakOrTreat grants a hidden
    //     feature carrying only Call of the Wild's FullProficiency marker to dwarves with weapon familiarity).
    //   Call of the Wild's CanHoldIn1Hand (category, except_types, require_full_proficiency): lets a weapon of
    //     that category be held in one hand; grants no fact.
    //   Call of the Wild's WeaponsFix+FullProficiency (category, race): marks a category as fully proficient; grants no fact.
    // The three private constants naming Call of the Wild are matched by Validate-Source.ps1 as this file's only foreign names.
    internal static class CavalierProficiencyExtensions
    {
        private const string TweakOrTreatAssembly = "TweakOrTreat";
        private const string WildAssembly = "CallOfTheWild";
        private const string ConditionalProficiencies = "TweakOrTreat.AddProficienciesIfFeature";
        private const string ConditionalFact = "TweakOrTreat.AddFactIfFeature";
        private const string OneHandedHold = "CallOfTheWild.HoldingItemsMechanics.CanHoldIn1Hand";
        private const string FullProficiency = "CallOfTheWild.WeaponsFix+FullProficiency";

        // armorRole null: a weapon donor (simple or martial weapons); otherwise the armor the donor may grant.
        internal static bool Admits(BlueprintComponent component, ArmorProficiencyGroup[] armorRole)
        {
            if (ReferenceEquals(component, null)) return false;
            try
            {
                var weaponRole = armorRole == null;
                if (Is(component, TweakOrTreatAssembly, ConditionalProficiencies))
                {
                    if (!Field(component, "feature", out BlueprintFeature condition) || ReferenceEquals(condition, null) ||
                        !Field(component, "ArmorProficiencies", out ArmorProficiencyGroup[] armor) || !Field(component, "WeaponProficiencies", out WeaponCategory[] weapons))
                        return false;
                    armor = armor ?? new ArmorProficiencyGroup[0]; weapons = weapons ?? new WeaponCategory[0];
                    if (armor.Contains(ArmorProficiencyGroup.TowerShield)) return false;
                    // A conditional grant stays inside the donor's role: weapons for a weapon donor, its own armor for an armor donor.
                    return weaponRole ? armor.Length == 0 : weapons.Length == 0 && armor.All(armorRole.Contains);
                }
                if (Is(component, TweakOrTreatAssembly, ConditionalFact))
                {
                    if (!weaponRole || !Field(component, "feature", out BlueprintFeature condition) || ReferenceEquals(condition, null) ||
                        !Field(component, "fact", out BlueprintUnitFact fact) || !Field(component, "added", out bool _))
                        return false;
                    // The conditional fact is a plain feature (never a progression, selection or other subtype, which carry more
                    // than components) and may carry only full-proficiency markers (and prerequisites, which grant nothing).
                    if (ReferenceEquals(fact, null) || fact.GetType() != typeof(BlueprintFeature)) return false;
                    var parts = fact.ComponentsArray;
                    return parts != null && parts.Length > 0 && parts.Any(IsFullProficiency) &&
                        parts.All(part => !ReferenceEquals(part, null) && (part is Prerequisite || IsFullProficiency(part)));
                }
                if (Is(component, WildAssembly, OneHandedHold))
                    return weaponRole && Field(component, "category", out WeaponCategory _) && Field(component, "except_types", out BlueprintWeaponType[] _) &&
                        Field(component, "require_full_proficiency", out bool _);
                if (Is(component, WildAssembly, FullProficiency)) return weaponRole && IsFullProficiency(component);
            }
            catch (Exception) { }
            return false;
        }

        // The registration log's record of an accepted extension: its type and field values, so a real run shows what each donor
        // carries. Bounded: a blueprint value prints only its identity, and only a conditional fact's own components are expanded,
        // one level deep (their blueprint values again print identity only), so a cycle or a large graph is never walked.
        internal static string Describe(BlueprintComponent component) => Describe(component, true);

        private static string Describe(BlueprintComponent component, bool expandFact)
        {
            try
            {
                var type = component.GetType();
                var values = type.GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(field => field.Name, StringComparer.Ordinal).Select(field =>
                {
                    var value = field.GetValue(component);
                    string text;
                    if (expandFact && field.Name == "fact" && value is BlueprintFeature fact)
                        text = Identity(fact) + "{" + string.Join(",", (fact.ComponentsArray ?? new BlueprintComponent[0]).Select(part => ReferenceEquals(part, null) ? "null" : Describe(part, false))) + "}";
                    else text = value is Array array ? "[" + string.Join(",", array.Cast<object>().Select(Identity)) + "]" : Identity(value);
                    return field.Name + "=" + text;
                });
                return type.FullName + "(" + string.Join(" ", values) + ")";
            }
            catch (Exception exception) { return component.GetType().FullName + "(unreadable: " + exception.Message + ")"; }
        }

        private static string Identity(object value) =>
            value == null ? "null" : value is BlueprintScriptableObject blueprint ? (blueprint.AssetGuid ?? "<no guid>") : value.ToString();

        private static bool IsFullProficiency(BlueprintComponent component) =>
            Is(component, WildAssembly, FullProficiency) && Field(component, "category", out WeaponCategory _) && Field(component, "race", out BlueprintRace _);

        private static bool Is(BlueprintComponent component, string assembly, string fullName)
        {
            var type = component.GetType();
            return string.Equals(type.FullName, fullName, StringComparison.Ordinal) && string.Equals(type.Assembly.GetName().Name, assembly, StringComparison.Ordinal);
        }

        // A public instance field of exactly this type (a renamed or retyped field is a different contract and is refused).
        private static bool Field<T>(object target, string name, out T value)
        {
            value = default(T);
            var field = target.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (field == null || field.FieldType != typeof(T)) return false;
            value = (T)field.GetValue(target);
            return true;
        }
    }
}
