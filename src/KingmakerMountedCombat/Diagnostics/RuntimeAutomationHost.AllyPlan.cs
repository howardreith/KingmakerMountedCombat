using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // The plans named ally-* (lab-only): a Wizard hired and levelled by the native builder, who has no companion until one declared level takes Call
    // of the Wild's feat Animal Ally. Nothing is given to him: the feat, its animal and his spells are choices of ordinary levels.
    internal sealed partial class RuntimeAutomationHost
    {
        private const string AllyWizardGuid = "ba34257984f4c41408ce1dc2004e342e", AllySharedSpellGuid = "ef768022b0785eb43a18969903c537c4";
        private static readonly StatType[] AllyStats = { StatType.Intelligence, StatType.Dexterity, StatType.Constitution, StatType.Strength, StatType.Wisdom, StatType.Charisma };

        private Sprint8Build AllyBuild(CavalierClassGraph graph, string race, string name)
        {
            if (!fixtureAdmission.AllyPlan) throw new InvalidOperationException("Only a plan named ally-* builds a Wizard");
            var own = PlanBlueprint<BlueprintCharacterClass>(AllyWizardGuid);
            return new Sprint8Build(logger) { ClassFor = _ => own, Name = name, Offers = true, AvoidOption = CreateFaultingForeignOption, StatOrder = AllyStats, Spells = AllyLearn,
                Race = race == "halfling" ? graph.HalflingRace : ResourcesLibrary.TryGetBlueprint<BlueprintRace>(CreateHumanRaceGuid),
                OnSelection = (controller, pending, record) => { if (((BlueprintScriptableObject)pending.Selection).AssetGuid == AllyAcquisition.FeatSlotGuid) AllyRules(controller, "feat", record, pending); },
                OwnFilled = (controller, record) => AllyRules(controller, "filled", record, null) };
        }

        // What the feat itself asks of the character on the builder's own copy, each prerequisite by its own answer, whether the level has a feat or not. Where
        // the level's ordinary feat is being chosen, that slot's own answer as well (slot): what the player's list shows as selectable.
        private static void AllyRules(LevelUpController controller, string when, JObject record, FeatureSelectionState pending)
        {
            if (controller.State.NextLevel < 3) return;
            var feat = PlanBlueprint<BlueprintFeatureSelection>(HorseCompanionBlueprintService.AnimalAllySelectionGuid);
            var rows = record["ally"] as JArray;
            if (rows == null) record["ally"] = rows = new JArray();
            rows.Add(new JObject { ["when"] = when, ["level"] = controller.Preview.Progression.CharacterLevel, ["meets"] = feat.MeetsPrerequisites(pending, controller.Preview, controller.State),
                ["slot"] = pending == null ? null : (bool?)pending.Selection.CanSelect(controller.Preview, controller.State, pending, feat),
                ["rules"] = new JArray(feat.ComponentsArray.OfType<Prerequisite>().Select(rule => (object)new JArray(rule.GetType().Name, rule.Check(pending, controller.Preview, controller.State), rule.Group.ToString())).ToArray()),
                ["options"] = new JArray(feat.AllFeatures.Select(option => (object)option?.AssetGuid).ToArray()), ["items"] = new JArray(feat.Items.Select(item => (object)item.Feature?.AssetGuid).ToArray()) });
        }

        // Every spell the level gives, by the builder's own choice: the shared one first, then the first by id that the spellbook lacks.
        private static void AllyLearn(LevelUpController controller, JObject record)
        {
            var learned = new JArray();
            record["spells"] = learned;
            for (var pass = 0; pass < 64; pass++)
            {
                var data = controller.State.SpellSelections.FirstOrDefault(value => value.CanSelectAnything(controller.Preview));
                if (data == null) return;
                var book = controller.Preview.Spellbooks.Single(value => value.Blueprint == data.Spellbook);
                int level = -1, slot = -1;
                BlueprintAbility spell = null;
                for (var at = 0; at < data.LevelCount.Length && spell == null; at++)
                {
                    slot = data.LevelCount[at]?.SpellSelections == null ? -1 : Array.IndexOf(data.LevelCount[at].SpellSelections, null);
                    if (slot >= 0) { level = at; spell = AllySpell(data, book, at, false); }
                }
                if (spell == null)
                {
                    slot = data.ExtraSelected == null ? -1 : Array.IndexOf(data.ExtraSelected, null);
                    for (var at = 1; slot >= 0 && at <= data.ExtraMaxLevel && spell == null; at++) { level = at; spell = AllySpell(data, book, at, true); }
                }
                if (spell == null || !controller.SelectSpell(data.Spellbook, data.SpellList, level, spell, slot)) throw new InvalidOperationException("The native builder takes no spell of level " + level + " at " + controller.State.NextLevel);
                learned.Add(new JArray(level, spell.AssetGuid, spell.name));
            }
            throw new InvalidOperationException("The spells of level " + controller.State.NextLevel + " did not end");
        }

        private static BlueprintAbility AllySpell(SpellSelectionData data, Spellbook book, int level, bool extra) => data.SpellList.SpellsByLevel[level].SpellsFiltered
            .Where(spell => !(extra && spell.IsCantrip) && book.GetKnownSpells(level).All(known => known.Blueprint != spell))
            .OrderBy(spell => spell.AssetGuid == AllySharedSpellGuid ? 0 : 1).ThenBy(spell => spell.AssetGuid, StringComparer.Ordinal).FirstOrDefault();

        private IEnumerator AllyHire(Game game, CavalierClassGraph graph, string key, JObject spec, JObject record)
        {
            var build = AllyBuild(graph, (string)spec["race"], "KMC Plan " + key);
            record["levels"] = build.Levels;
            var prior = game.Player.PartyCharacters.Select(u => u.Value).ToArray();
            PlanChoices(build, spec, 1);
            yield return CommitFixtureHire(game, build);
            var unit = build.Hired.Unit;
            Sprint8Build.BringToField(unit, game.Player.MainCharacter.Value.Position);
            yield return PlanWait(() => unit.IsInState && unit.View != null && unit.View.AgentASP != null, 20, "the hired Wizard");
            fixtureAdmission.AdmitPlanWizard(unit, prior, build.ClassFor(1), PlanCeiling(key));
            PlanChosen(unit, spec, 1);
            planBuilds.Add(key, build);
            PlanBind(key, unit);
            yield return AllyLevels(game, unit, build, spec, (int)spec["level"], null, record);
            // Before the feat: no level of a class with a companion, no animal, no feature that grants one, and no Mount of an earlier one.
            record["sheet"] = PlanSheet(unit, graph);
            record["granted"] = PlanGranted(unit);
            record["before"] = new JObject { ["classes"] = new JArray(unit.Descriptor.Progression.Classes.Select(data => (object)new JArray(data.CharacterClass.AssetGuid, data.Level)).ToArray()),
                ["pet"] = unit.Descriptor.Pet?.UniqueId, ["petId"] = unit.Descriptor.PetUniqueId, ["sources"] = AllySources(unit).Length, ["mountControl"] = unit.Descriptor.Abilities.GetAbility(nativeControls.MountAbility) != null };
        }

        private static AddPet[] AllySources(UnitEntityData unit) => unit.Descriptor.Progression.Features.Enumerable.SelectMany(fact => fact.SelectComponents<AddPet>()).ToArray();

        // Ordinary further levels of the Wizard. Only the last of a step that declares it may bring a companion; from then on it is always the same one.
        private IEnumerator AllyLevels(Game game, UnitEntityData unit, Sprint8Build build, JObject source, int to, string grants, JObject into)
        {
            var progression = unit.Descriptor.Progression;
            var own = build.ClassFor(1);
            JArray rows = new JArray(), petLevels = new JArray();
            into["companionLevels"] = rows;
            into["petLevels"] = petLevels;
            while (progression.CharacterLevel < to)
            {
                fixtureAdmission.AssertPlanAlly(unit);
                var pet = unit.Descriptor.Pet;
                var next = progression.CharacterLevel + 1;
                var taking = grants != null && next == to;
                var due = BlueprintRoot.Instance.Progression.XPTable.GetBonus(next);
                if (taking && pet != null || next > fixtureAdmission.TacticianCeiling(unit) || game.Player.ExperienceRatePercent != 100 || progression.Experience > due) throw new InvalidOperationException("The Wizard is not due for level " + next);
                if (due > progression.Experience) progression.GainExperience(due - progression.Experience, false);
                PlanChoices(build, source, next);
                build.CommitOwnLevel(unit.Descriptor);
                yield return PlanFrames(4);
                if (progression.CharacterLevel != next || progression.GetClassLevel(own) != next) throw new InvalidOperationException("The Wizard's level changed otherwise");
                PlanChosen(unit, source, next);
                if (taking)
                {
                    yield return PlanWait(() => unit.Descriptor.Pet != null && unit.Descriptor.Pet.IsInState, 20, "the chosen companion");
                    fixtureAdmission.AdmitPlanAlly(unit, own, next, grants);
                    yield return PlanAdopt(unit, into, () => fixtureAdmission.AssertPlanAlly(unit));
                }
                else if (!ReferenceEquals(unit.Descriptor.Pet, pet)) throw new InvalidOperationException("Level " + next + " changed the Wizard's companion");
                // After the adoption's waits: what the plan now knows as his companion is the admitted animal.
                fixtureAdmission.AssertPlanAlly(unit);
                if (unit.Descriptor.Pet == null) continue;
                if (!ReferenceEquals(unit.Descriptor.Pet, planUnits[PlanName(unit) + "Mount"])) throw new InvalidOperationException("The plan names another companion than the admitted one");
                // Before the companion's own levels: what the owner's level gave it.
                yield return AllyExperience(unit);
                rows.Add(AllyCompanion(unit, "granted"));
                yield return PlanOwnerPetLevels(unit, petLevels);
                fixtureAdmission.AssertPlanAlly(unit);
                rows.Add(AllyCompanion(unit, "advanced"));
            }
        }

        // The rank comes with the owner's level; the experience for it may come some frames later (this mod's animals try once more when the game could not yet).
        private IEnumerator AllyExperience(UnitEntityData owner)
        {
            var source = AllySources(owner).Single();
            var own = source as HorseCompanionAddPet;
            var pet = owner.Descriptor.Pet;
            return PlanWait(() =>
            {
                if (own != null && own.DeferredProgressionFailed) throw new InvalidOperationException("The companion's deferred experience failed");
                if (own != null && (own.DeferredProgressionPending || !own.NativeProgressionReady)) return false;
                var due = HorseCompanionProgressionPolicy.ExpectedCharacterLevel(owner.Descriptor.GetFact(source.LevelRank)?.GetRank() ?? 0);
                // All of it, not only enough for the next level.
                return pet.Descriptor.Progression.Experience >= BlueprintRoot.Instance.Progression.XPTable.GetBonus(due) && LevelUpController.CanLevelUp(pet.Descriptor) == (pet.Descriptor.Progression.CharacterLevel < due);
            }, 30, "the experience of the companion's rank");
        }

        // An ally plan's move is a ride: the same pair from its first frame to its last, and the rider carried along, watched in every frame.
        private IEnumerator AllyRide(UnitEntityData rider, IEnumerator walk, JObject result) => fixtureAdmission.AllyPlan ? AllyRidden(rider, walk, result) : walk;

        private IEnumerator AllyRidden(UnitEntityData rider, IEnumerator walk, JObject result)
        {
            var mount = PlanMountOf(rider);
            var pair = relationship.World.Registry.FindActive(rider);
            if (!PlanMounted(rider) || !ReferenceEquals(pair.Rider, rider) || !ReferenceEquals(mount, rider.Descriptor.Pet)) throw new InvalidOperationException("An ally plan moves a mounted pair alone");
            Func<Vector3, Vector3, float> ground = (from, to) => new Vector2(to.x - from.x, to.z - from.z).magnitude;
            Vector3 riderFrom = rider.Position, mountFrom = mount.Position;
            var held = true; int frames = 0, last = -1; var apart = 0f;
            yield return PlanFlatten(walk, () =>
            {
                held &= PlanMounted(rider) && ReferenceEquals(relationship.World.Registry.FindActive(rider), pair) && ReferenceEquals(PlanMountOf(rider), mount);
                apart = Math.Max(apart, ground(rider.Position, mount.Position));
                if (Time.frameCount != last) { frames++; last = Time.frameCount; }
            });
            result["ride"] = new JObject { ["pair"] = pair.Id.ToString("D"), ["rider"] = pair.Rider.UniqueId, ["mount"] = pair.Mount.UniqueId, ["held"] = held, ["frames"] = frames, ["apart"] = Math.Round(apart, 3),
                ["riderWay"] = Math.Round(ground(riderFrom, rider.Position), 3), ["mountWay"] = Math.Round(ground(mountFrom, mount.Position), 3) };
        }

        // The shared rank, the animal's own level, experience and growth, each read for itself.
        private static JObject AllyCompanion(UnitEntityData owner, string when)
        {
            var row = PlanCompanionRow(owner);
            var source = AllySources(owner).Single();
            var pet = owner.Descriptor.Pet;
            var grown = source.UpgradeFeature == null ? null : pet.Descriptor.Progression.Features.GetFact(source.UpgradeFeature);
            row["when"] = when;
            // The experience itself, and what its level and the one after it ask for.
            row["experience"] = pet.Descriptor.Progression.Experience;
            row["levelAt"] = BlueprintRoot.Instance.Progression.XPTable.GetBonus(pet.Descriptor.Progression.CharacterLevel);
            row["nextAt"] = BlueprintRoot.Instance.Progression.XPTable.GetBonus(pet.Descriptor.Progression.CharacterLevel + 1);
            row["canLevelUp"] = LevelUpController.CanLevelUp(pet.Descriptor);
            row["upgrade"] = source.UpgradeFeature?.AssetGuid;
            row["upgradeRank"] = grown?.GetRank() ?? 0;
            foreach (var stat in new[] { StatType.Strength, StatType.Constitution })
                row[stat.ToString()] = new JObject { ["value"] = pet.Stats.GetStat(stat).ModifiedValue, ["upgrade"] = new JArray(pet.Stats.GetStat(stat).Modifiers.Where(value => grown != null && ReferenceEquals(value.Source, grown)).Select(value => (object)value.ModValue).ToArray()) };
            return row;
        }

        // A spell of the caster's own spellbook, prepared the native way (a rest step makes it ready) or cast from its slot, with the targets the game allows.
        private IEnumerator AllyPrepare(UnitEntityData actor, BlueprintAbility blueprint, JObject result)
        {
            var book = actor.Descriptor.Spellbooks.Single();
            var level = book.GetSpellLevel(blueprint);
            var known = book.GetKnownSpells(level).Single(data => data.Blueprint == blueprint);
            foreach (var slot in book.GetMemorizedSpells(level).Where(value => value.Type == SpellSlotType.Common).ToArray()) book.ForgetMemorized(slot);
            result["prepared"] = book.Memorize(known);
            result["slots"] = book.GetMemorizedSpells(level).Count(slot => slot.Spell?.Blueprint == blueprint);
            return PlanFrames(1);
        }

        private IEnumerator AllyCast(UnitEntityData actor, BlueprintAbility blueprint, UnitEntityData target, UnitEntityData other, bool refuse, JObject result)
        {
            var book = actor.Descriptor.Spellbooks.Single();
            var slot = book.GetMemorizedSpells(book.GetSpellLevel(blueprint)).FirstOrDefault(value => value.Available && value.Spell?.Blueprint == blueprint);
            result["slot"] = slot != null;
            if (slot == null) throw new InvalidOperationException("The spell is not prepared");
            result["allowed"] = new JArray(new[] { actor, target, other }.Where(unit => unit != null).Distinct().Select(unit => (object)new JArray(PlanName(unit), slot.Spell.CanTarget(new TargetWrapper(unit)))).ToArray());
            return PlanCast(actor, blueprint, target, refuse, result, given: slot.Spell);
        }
    }

    // What one declared level of an ally-* plan may bring, free of game state so that every refusal is tested: exactly one animal of the declared kind, of this
    // owner, from the one feature the feat's own list was asked for at that level. An injected feature has no such choice behind it.
    internal static class AllyAcquisition
    {
        // The list of every character's ordinary feats.
        internal const string FeatSlotGuid = "247a4068296e8be42890143f451b4b45";
        // The granting feature and the animal, by the name a plan uses.
        internal static readonly Dictionary<string, string[]> Kinds = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "Horse", new[] { HorseCompanionBlueprintService.FeatureGuid, HorseCompanionBlueprintService.UnitGuid } },
            { "RidingDog", new[] { HorseCompanionBlueprintService.RidingDogFeatureGuid, HorseCompanionBlueprintService.RidingDogUnitGuid } },
            { "Dog", new[] { HorseCompanionBlueprintService.DogFeatureGuid, "918939943bf32ba4a95470ea696c2ba5" } }
        };

        internal static string Fault(string kind, int characterLevel, int classLevel, IList<string> granting, IList<string> feats, IList<string> chosen, string animal, string owner, string master, string ownersPet, string spawned, IList<string> ofOwner)
        {
            string[] wanted;
            if (kind == null || !Kinds.TryGetValue(kind, out wanted)) return "no known animal is declared";
            if (characterLevel < 1 || classLevel != characterLevel) return "the owner has levels of another class";
            if (granting == null || granting.Count != 1 || granting[0] != wanted[0]) return "the owner does not have exactly the declared granting feature";
            if (feats == null || feats.Count != 1 || feats[0] != HorseCompanionBlueprintService.AnimalAllySelectionGuid) return "the ordinary feat of this level is not Animal Ally";
            if (chosen == null || chosen.Count != 1 || chosen[0] != wanted[0]) return "the feat's own list did not take the declared animal at this level";
            if (animal != wanted[1]) return "the animal is of another kind";
            if (string.IsNullOrEmpty(owner) || master != owner) return "the animal names another owner";
            if (string.IsNullOrEmpty(ownersPet) || spawned != ownersPet || ofOwner == null || ofOwner.Count != 1 || ofOwner[0] != ownersPet) return "owner, feature and animal do not name one and the same animal";
            return null;
        }
    }
}
