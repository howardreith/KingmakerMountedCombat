using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 04A: the level 11 feature and its two preference toggles. The toggles cost nothing, start off and are ordinary
    // saved native activatable abilities granted by the feature, so retraining takes them with it.
    internal static class CavalierMightyBlueprints
    {
        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.MightyCharge.Name", "Mighty Charge" },
            { "KMC.Cavalier.MightyCharge.Description", "At 11th level, when charging while mounted, the cavalier doubles the threat range of the first melee attack roll against the charge target. Effects that double a threat range do not stack. If that attack hits, he can also attempt a free trip or bull rush that does not provoke attacks of opportunity. Choose one with the Mighty Charge toggles, or leave both off to attempt neither." },
            { "KMC.Cavalier.MightyCharge.Trip.Name", "Mighty Charge: Trip" },
            { "KMC.Cavalier.MightyCharge.Trip.Description", "When the cavalier's mounted charge attack hits, he attempts a free trip against that target. Turning this on turns off Mighty Charge: Bull Rush." },
            { "KMC.Cavalier.MightyCharge.BullRush.Name", "Mighty Charge: Bull Rush" },
            { "KMC.Cavalier.MightyCharge.BullRush.Description", "When the cavalier's mounted charge attack hits, he attempts a free bull rush against that target. The cavalier and his mount do not move with it. Turning this on turns off Mighty Charge: Trip." },
        };

        // Native abilities whose icons are borrowed: Charge, Trip and Bull Rush (no native class or class feature slot supplies one).
        internal const string ChargeIconGuid = "c78506dd0e14f7c45a599990e4e65038";
        internal const string TripIconGuid = "6fd05c4ecfebd6f4d873325de442fc17";
        internal const string BullRushIconGuid = "7ab6f70c996fe9b4597b8332f0a3af5f";

        internal static void Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            var trip = Toggle(graph, "Trip", CavalierClassBlueprints.BorrowedIcon(graph, byId, TripIconGuid, "Mighty Charge: Trip"), host);
            var bullRush = Toggle(graph, "BullRush", CavalierClassBlueprints.BorrowedIcon(graph, byId, BullRushIconGuid, "Mighty Charge: Bull Rush"), host);
            Exclude(trip, bullRush, host);
            Exclude(bullRush, trip, host);

            var feature = host.Create<BlueprintFeature>("CavalierMightyChargeFeature");
            CavalierClassBlueprints.InitializeFeature(feature, "MightyCharge.Feature", "KMC.Cavalier.MightyCharge", CavalierClassBlueprints.BorrowedIcon(graph, byId, ChargeIconGuid, "Mighty Charge"), host);
            var facts = host.Create<AddFacts>("$KMC_Cavalier_MightyCharge_Toggles");
            facts.Facts = new BlueprintUnitFact[] { trip, bullRush };
            feature.ComponentsArray = new BlueprintComponent[] { facts };

            graph.MightyCharge = feature; graph.MightyTrip = trip; graph.MightyBullRush = bullRush;
            graph.Registered.Add(feature);
            foreach (var toggle in new[] { trip, bullRush }) { graph.Registered.Add(toggle); graph.Registered.Add(toggle.Buff); }
        }

        private static BlueprintActivatableAbility Toggle(CavalierClassGraph graph, string kind, UnityEngine.Sprite icon, CavalierBlueprintHost host)
        {
            var buff = host.Create<BlueprintBuff>("CavalierMightyCharge" + kind + "Buff");
            buff.AssetGuid = CavalierBlueprintIds.Guid("MightyCharge." + kind + "Buff");
            buff.Stacking = StackingType.Replace;
            buff.IsClassFeature = true;
            buff.FxOnStart = new PrefabLink();
            buff.FxOnRemove = new PrefabLink();
            buff.ResourceAssetIds = new string[0];
            CavalierClassBlueprints.Present(buff, "KMC.Cavalier.MightyCharge." + kind, icon, host);
            if (!CavalierClassBlueprints.Hide(buff)) graph.Warnings.Add("the Mighty Charge preference buff could not be hidden; it shows beside its toggle");

            var toggle = host.Create<BlueprintActivatableAbility>("CavalierMightyCharge" + kind + "Toggle");
            toggle.AssetGuid = CavalierBlueprintIds.Guid("MightyCharge." + kind + "Toggle");
            toggle.Buff = buff;
            // No native exclusive group: its size table has no room for a new group, and borrowing one would switch off foreign stances.
            toggle.Group = ActivatableAbilityGroup.None;
            toggle.IsOnByDefault = false;
            toggle.DeactivateImmediately = true;
            toggle.ActivationType = AbilityActivationType.Immediately;
            toggle.ResourceAssetIds = new string[0];
            toggle.ComponentsArray = new BlueprintComponent[0];
            CavalierClassBlueprints.Present(toggle, "KMC.Cavalier.MightyCharge." + kind, icon, host);
            return toggle;
        }

        private static void Exclude(BlueprintActivatableAbility toggle, BlueprintActivatableAbility other, CavalierBlueprintHost host)
        {
            var exclusive = host.Create<CavalierExclusiveToggle>("$KMC_Cavalier_MightyCharge_Exclusive");
            exclusive.Other = other;
            toggle.Buff.ComponentsArray = new BlueprintComponent[] { exclusive };
        }

        // The feature at 11 grants exactly the two toggles; each is free, immediate, off by default, in no native group, and turns off the other.
        internal static bool Shape(CavalierClassGraph graph)
        {
            var feature = graph.MightyCharge; var trip = graph.MightyTrip; var bullRush = graph.MightyBullRush;
            if (feature == null || trip == null || bullRush == null) return false;
            var facts = feature.ComponentsArray.OfType<AddFacts>().ToArray();
            bool Preference(BlueprintActivatableAbility toggle, BlueprintActivatableAbility other) =>
                toggle.Buff != null && toggle.Group == ActivatableAbilityGroup.None && !toggle.IsOnByDefault && toggle.DeactivateImmediately && !toggle.OnlyInCombat &&
                !toggle.DeactivateIfCombatEnded && toggle.ActivationType == AbilityActivationType.Immediately && toggle.ComponentsArray.Length == 0 &&
                toggle.Buff.ComponentsArray.Length == 1 && toggle.Buff.ComponentsArray[0] is CavalierExclusiveToggle exclusive && ReferenceEquals(exclusive.Other, other);
            return feature.ComponentsArray.Length == 1 && facts.Length == 1 && facts[0].Facts.Length == 2 && ReferenceEquals(facts[0].Facts[0], trip) &&
                ReferenceEquals(facts[0].Facts[1], bullRush) && Preference(trip, bullRush) && Preference(bullRush, trip) &&
                graph.Progression.LevelEntries.All(entry => entry.Features.Count(item => ReferenceEquals(item, feature)) == (entry.Level == CavalierChargeRules.MightyLevel ? 1 : 0));
        }
    }

    // On a preference toggle's own buff: turning it on turns its counterpart off, through the native ability.
    internal sealed class CavalierExclusiveToggle : BuffLogic
    {
        public BlueprintActivatableAbility Other;

        public override void OnFactActivate()
        {
            base.OnFactActivate();
            foreach (var ability in Owner.ActivatableAbilities.Enumerable.Where(value => ReferenceEquals(value.Blueprint, Other) && value.IsOn).ToArray()) ability.IsOn = false;
        }
    }

    internal static class CavalierMightyCharge
    {
        // The rider's own active level 11 feature, or null.
        internal static Fact Source(UnitEntityData unit)
        {
            var graph = CavalierChallengeService.ActiveGraph;
            if (graph == null || ReferenceEquals(graph.MightyCharge, null) || unit?.Descriptor == null) return null;
            var feature = unit.Descriptor.GetFact(graph.MightyCharge);
            return feature != null && CavalierChargeRules.HasMightyCharge(unit.Descriptor.Progression.GetClassLevel(graph.Class), feature.Active) ? feature : null;
        }

        internal static CavalierManeuver Preference(UnitEntityData unit)
        {
            var graph = CavalierChallengeService.ActiveGraph;
            if (graph == null || unit?.Descriptor == null) return CavalierManeuver.Off;
            bool On(BlueprintActivatableAbility toggle) => unit.Descriptor.ActivatableAbilities.Enumerable.Any(value => ReferenceEquals(value.Blueprint, toggle) && value.IsOn && value.IsRunning);
            return CavalierChargeRules.Preference(On(graph.MightyTrip), On(graph.MightyBullRush));
        }

        // One native maneuver check by the rider, as the native ManeuverOnAttack rolls it: no command, no action, nothing that provokes
        // and no movement of the rider or mount. The native rule owns concealment, immunity, CMB, CMD, prone and the push along the
        // navmesh. A target now outside the strike's own mounted reach (either moved away) is left alone.
        internal static RuleCombatManeuver Attempt(UnitEntityData rider, UnitEntityData mount, UnitEntityData target, ItemEntityWeapon weapon)
        {
            var source = Source(rider);
            var choice = source == null ? CavalierManeuver.Off : Preference(rider);
            if (choice == CavalierManeuver.Off || !MountedChargeGeometry.WithinStrikeReach(mount, target, weapon)) return null;
            var kind = choice == CavalierManeuver.Trip ? CombatManeuver.Trip : CombatManeuver.BullRush;
            if (Immune(target, kind) || kind == CombatManeuver.Trip && !target.CanBeKnockedOff()) return null;
            return Rulebook.Trigger(new RuleCombatManeuver(rider, target, kind) { Reason = source });
        }

        // An immune target makes the native rule stop before its roll, where its unset numbers read as a success and feats such as Greater
        // Trip answer it with attacks of opportunity. So an immune target is never attempted.
        private static bool Immune(UnitEntityData target, CombatManeuver kind) =>
            target.Descriptor.State.HasCondition(UnitCondition.ImmuneToCombatManeuvers) ||
            target.Descriptor.Progression.Features.RawFacts.Concat(target.Descriptor.Buffs.RawFacts).Concat(target.Descriptor.Logic.RawFacts).Any(fact =>
                fact.Active && fact.SelectComponents<ManeuverImmunity>().Any(immunity => immunity.Type == kind || immunity.Type == CombatManeuver.None));
    }
}
