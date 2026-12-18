using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier Sprint 03A life observations (cavalier-tactician-life; lab-only, reached only from the guarded combat fixture for its
    // declared runs; observation only, no save). Two hires through the real level-up path: A an L1 Cavalier whose Tactician pick is
    // forced to Coordinated Defense (native, no prerequisite), B levelled to 8 with the native first legal pick (not Coordinated
    // Defense) and admitted to 9. A stands adjacent to the untrained foundation owner and shares the feat; the owner's native
    // RuleCalculateCMD is measured against the main character and the Large foundation Horse with no share, with the share and after it
    // ends, with every condition input of the native CoordinatedDefense component recorded. A's Horse, a recipient, dies through the
    // native kill flag while the share lasts. B, a recipient, levels 8 to 9 through the real level-up while the share lasts and takes
    // Coordinated Defense permanently at its second Tactician selection. Game time (with the native time scales) is sampled at the cast,
    // the death, the level-up and around the expiry wait, so the reader can tell removal by death from expiry. After the expiry, one
    // recorded native rest each, fresh shares by A and B, and B retrained into Fighter through the lab's direct native respec while it
    // holds A's share and its own Coordinated Defense. Nothing here grants, refunds or edits a resource, fact or buff: the death flag,
    // the level-up, the two rests and the respec are the recorded native actions.
    internal sealed partial class RuntimeAutomationHost
    {
        private const string TacticianLifeFeatKey = "CoordinatedDefense";
        private const string TacticianLifeRespecPath = "Sprint8Build.StartRespec: Player.RespecCompanion 0x06000DE7 and the native builder's commits (no RespecCompanion game action)";
        // Native handlers of RuleCalculateCMD, RuleCalculateBaseCMD and RuleCheckTargetFlatFooted (decompiled 2.1.7b) that only modify
        // the rule. Any other handler on an initiator or target skips every measurement (recorded): it could respond lastingly.
        private static readonly string[] TacticianLifePureHandlers = { "CoordinatedDefense", "CMDBonusAgainstSize", "DefensiveCombatTraining",
            "FlatFootedIgnore", "ImpromptuSneakAttack", "ManeuverDefenceBonus" };
        // Every unit within this many metres of a measured target is recorded (the native radius plus any footprint is far below it).
        private const float TacticianLifeNeighbourBound = 12f;

        private static JArray TacticianLifeFeatFacts(UnitEntityData unit, BlueprintFeature feat) =>
            new JArray(unit.Descriptor.Progression.Features.RawFacts.Where(f => ReferenceEquals(f?.Blueprint, feat)).Select(f => (object)RuntimeHelpers.GetHashCode(f)).ToArray());

        private static JObject TacticianLifeUnit(UnitEntityData unit, CavalierClassGraph graph, BlueprintFeature feat)
        {
            // Record version 2: TacticianFacts already writes every teamwork fact instance (guid/hash/rank) as featFacts.
            var row = TacticianFacts(unit, graph);
            row["dead"] = unit.Descriptor.State.IsDead;
            row["finallyDead"] = unit.Descriptor.State.IsFinallyDead;
            row["lifeState"] = unit.Descriptor.State.LifeState.ToString();
            return row;
        }

        private static JArray TacticianLifeWorld(CavalierClassGraph graph, BlueprintFeature feat, IEnumerable<UnitEntityData> units) =>
            new JArray(units.Where(u => u != null).Select(u => (object)TacticianLifeUnit(u, graph, feat)).ToArray());

        // Every item in every slot of the native body (UnitBody.AllSlots: both hand sets, armour, belt, head, feet, gloves, neck, both
        // rings, wrists, shoulders, quick slots and additional limbs), not only the current weapons and armour.
        private static ItemEntity[] TacticianLifeItems(UnitEntityData unit) =>
            unit.Body.AllSlots.Where(s => s != null && s.HasItem).Select(s => s.MaybeItem).Where(i => i != null).Distinct().ToArray();

        private static IEnumerable<Fact> TacticianLifeFactsOf(UnitEntityData unit)
        {
            var d = unit.Descriptor;
            var facts = d.Buffs.RawFacts.Concat(d.Progression.Features.RawFacts).Concat(d.Logic.RawFacts).Concat(d.ActivatableAbilities.RawFacts).Concat(d.Abilities.RawFacts);
            return facts.Concat(TacticianLifeItems(unit).SelectMany(i => i.Enchantments.Cast<Fact>()));
        }

        // The number of equipped items each scanned unit holds (0 records that none is equipped).
        private static JArray TacticianLifeEquipped(IEnumerable<UnitEntityData> units) =>
            new JArray(units.Distinct().Select(u => (object)new JObject { ["id"] = u.UniqueId, ["items"] = TacticianLifeItems(u).Length }).ToArray());

        // Native game-time granularity (decompiled 2.1.7b): TimeController.Tick adds DeltaTime = min(PlayerTimeScale * DebugTimeScale / 12,
        // Time.deltaTime) to Player.GameTime once per frame in the Default and Cutscene modes, and UnitBuffsController (registered for
        // Default, Dialog, Rest and GlobalMap, every frame, dead units included) calls BuffCollection.Tick, which removes a buff on the first
        // tick whose GameTime reaches its EndTime. A buff therefore ends at most one frame step (PlayerTimeScale * DebugTimeScale / 12 s)
        // after its end time, and this driver sees it at most one more frame later. The reader's tolerance is twice the largest per-frame
        // cap computed from the time scales sampled here (not a measured frame length); a speed change between samples goes unseen.
        private static JObject TacticianLifeClock(Game game, string at) => new JObject { ["at"] = at, ["gameSeconds"] = game.TimeController.GameTime.TotalSeconds,
            ["playerTimeScale"] = game.TimeController.PlayerTimeScale, ["debugTimeScale"] = game.TimeController.DebugTimeScale,
            ["turnBased"] = TurnBased.Controllers.CombatController.IsInTurnBasedCombat(), ["mode"] = game.CurrentMode.ToString() };

        private static JArray TacticianLifeBlockers(IEnumerable<UnitEntityData> units)
        {
            var hits = new JArray();
            foreach (var unit in units.Distinct())
                foreach (var fact in TacticianLifeFactsOf(unit))
                    foreach (var component in (fact?.Components ?? new List<GameLogicComponent>()).Where(c => c != null))
                    {
                        var type = component.GetType();
                        var handles = component is IRulebookHandler<RuleCalculateCMD> || component is IRulebookHandler<RuleCalculateBaseCMD> ||
                            component is IRulebookHandler<RuleCheckTargetFlatFooted>;
                        if (handles && !(type.Namespace == "Kingmaker.Designers.Mechanics.Facts" && TacticianLifePureHandlers.Contains(type.Name)))
                            hits.Add(unit.UniqueId + ":" + fact.Blueprint?.AssetGuid + ":" + type.FullName);
                    }
            return hits;
        }

        // One native combat manoeuvre defence of the target against the initiator (no manoeuvre is made: RuleCalculateCMD only computes),
        // with every input the native CoordinatedDefense component decides from: sizes, the target's Solo Tactics, and per unit within
        // the bound its native distance (UnitEntityData.DistanceTo), footprint, line of sight from the target, death, untargetability,
        // hostility to the target and whether it holds the partner fact.
        private static JObject TacticianLifeCmd(UnitEntityData initiator, UnitEntityData target, BlueprintFeature feat, BlueprintUnitFact partner)
        {
            var row = new JObject { ["initiator"] = initiator.UniqueId, ["target"] = target.UniqueId, ["initiatorSize"] = (int)initiator.Descriptor.State.Size,
                ["targetSize"] = (int)target.Descriptor.State.Size, ["targetHasFeat"] = target.Descriptor.HasFact(feat),
                ["targetFeatFacts"] = TacticianLifeFeatFacts(target, feat), ["soloTactics"] = (bool)target.Descriptor.State.Features.SoloTactics };
            var near = new JArray();
            foreach (var u in Game.Instance.State.Units.Where(u => u?.Descriptor != null && !ReferenceEquals(u, target)).ToArray())
            {
                var distance = u.DistanceTo(target.Position);
                if (distance > TacticianLifeNeighbourBound) continue;
                near.Add(new JObject { ["id"] = u.UniqueId, ["distance"] = distance, ["corpulence"] = u.View == null ? null : (JToken)u.View.Corpulence,
                    ["los"] = GameHelper.CheckLOS(target.Position, u.Position), ["dead"] = u.Descriptor.State.IsDead,
                    ["untargetable"] = (bool)u.Descriptor.State.IsUntargetable, ["enemy"] = u.IsEnemy(target), ["hasFact"] = u.Descriptor.HasFact(partner),
                    ["size"] = (int)u.Descriptor.State.Size });
            }
            row["near"] = near;
            var rule = new RuleCalculateCMD(initiator, target, CombatManeuver.None);
            Rulebook.Trigger(rule);
            row["triggered"] = rule.IsTriggererd;
            // The native total, which already includes the additional bonus. rule.Result is not used: the installed ProperFlanking2 mod
            // postfixes it with cover from any living unit between the two, which would change when a bystander dies.
            row["result"] = rule.Base.Result;
            row["additional"] = rule.Base.AdditionalBonus;
            row["flatFooted"] = rule.IsTargetFlatFooted;
            row["sources"] = new JArray(rule.Base.BonusSources.Select(s => (object)new JObject { ["bonus"] = s.Bonus, ["fact"] = s.Source?.Blueprint?.AssetGuid,
                ["identity"] = s.Source == null ? 0 : RuntimeHelpers.GetHashCode(s.Source) }).ToArray());
            return row;
        }

        private JObject TacticianLifePhase(Game game, string name, UnitEntityData[] targets, UnitEntityData[] initiators, BlueprintFeature feat, BlueprintUnitFact partner)
        {
            var blockers = TacticianLifeBlockers(targets.Concat(initiators));
            var phase = new JObject { ["name"] = name, ["frame"] = Time.frameCount, ["gameSeconds"] = game.TimeController.GameTime.TotalSeconds, ["guard"] = blockers,
                ["equipped"] = TacticianLifeEquipped(targets.Concat(initiators)) };
            var rows = new JArray();
            if (blockers.Count == 0)
                foreach (var target in targets)
                    foreach (var initiator in initiators) rows.Add(TacticianLifeCmd(initiator, target, feat, partner));
            else phase["skipped"] = "guard";
            phase["rows"] = rows;
            return phase;
        }

        // A walkable point in [min, max] horizontal metres from the origin with native line of sight from it, at least awayMin from
        // away, and TacticianClearance from every taken point; null when the area has none.
        private static Vector3? TacticianLifeBand(Vector3 origin, float min, float max, Vector3 away, float awayMin, int start, List<Vector3> taken)
        {
            foreach (var f in new[] { 0.5f, 0.25f, 0.75f, 0f, 1f })
                for (var k = 0; k < 48; k++)
                {
                    var i = (start + k) % 48;
                    var nearest = global::AstarPath.active.GetNearest(origin + Quaternion.Euler(0f, i * 7.5f, 0f) * Vector3.forward * (min + (max - min) * f));
                    var delta = nearest.clampedPosition - origin;
                    delta.y = 0f;
                    var off = nearest.clampedPosition - away;
                    off.y = 0f;
                    if (nearest.node != null && nearest.node.Walkable && delta.magnitude >= min && delta.magnitude <= max && off.magnitude >= awayMin &&
                        taken.All(t => Vector3.Distance(t, nearest.clampedPosition) >= TacticianClearance) && GameHelper.CheckLOS(origin, nearest.clampedPosition))
                        return nearest.clampedPosition;
                }
            return null;
        }

        // The first origin (the caster's own position, then walkable points 6, 12 and 18 m around it) where the owner fits 1.0-1.4 m
        // from the caster (adjacent under either reading of the native radius) and B and A's Horse fit inside the share range but clear
        // of the owner's native radius by 1.2 m (so no other unit is a partner of the owner); origins near a conscious ally outside the
        // observed units are skipped. Fails before any cast when none fits; the choice is recorded.
        private Vector3[] TacticianLifePlace(UnitEntityData a, UnitEntityData b, UnitEntityData aHorse, UnitEntityData[] observed, float nativeRadius, UnitEntityData[] far)
        {
            var limit = CavalierTacticianRules.ShareRangeFeet.Feet().Meters;
            var reach = limit + 8f;
            var bystanders = Game.Instance.State.Units.Where(u => u?.Descriptor != null && !observed.Contains(u) && u.IsAlly(a) &&
                u.Descriptor.State.IsConscious && !u.Descriptor.State.IsDead).Select(u => u.Position).ToArray();
            var crowded = 0;
            var origins = new List<Vector3> { a.Position };
            foreach (var ring in new[] { 6f, 12f, 18f })
                for (var i = 0; i < 16; i++)
                {
                    var nearest = global::AstarPath.active.GetNearest(a.Position + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * ring);
                    if (nearest.node != null && nearest.node.Walkable) origins.Add(nearest.clampedPosition);
                }
            for (var o = 0; o < origins.Count; o++)
            {
                if (bystanders.Any(p => Vector3.Distance(p, origins[o]) <= reach)) { crowded++; continue; }
                var origin = origins[o];
                var ownerAt = TacticianLifeBand(origin, 1.0f, 1.4f, origin, 0f, 0, new List<Vector3>());
                if (ownerAt == null) continue;
                var taken = new List<Vector3> { origin, ownerAt.Value };
                var bAt = TacticianLifeBand(origin, 6.8f, limit + b.View.Corpulence - 0.8f, ownerAt.Value, nativeRadius + b.View.Corpulence + 1.2f, 7, taken);
                if (bAt == null) continue;
                taken.Add(bAt.Value);
                var horseAt = TacticianLifeBand(origin, 7.0f, limit + aHorse.View.Corpulence - 0.8f, ownerAt.Value, nativeRadius + aHorse.View.Corpulence + 1.2f, 21, taken);
                if (horseAt == null) continue;
                // The units that must simply be out of A's range: the nearest walkable points 1 m beyond their footprint limit, part of the
                // same layout, so an origin without ground for them is skipped instead of ending the run.
                taken.Add(horseAt.Value);
                var outside = new List<Vector3>();
                foreach (var unit in far)
                {
                    var at = TacticianFindFarPoint(origin, limit + unit.View.Corpulence + 1f, taken.ToArray());
                    if (at == null) break;
                    outside.Add(at.Value);
                    taken.Add(at.Value);
                }
                if (outside.Count != far.Length) continue;
                var points = new[] { origin, ownerAt.Value, bAt.Value, horseAt.Value }.Concat(outside).ToArray();
                tactician["layout"] = new JObject { ["originsTried"] = o + 1, ["crowdedOrigins"] = crowded, ["bystanders"] = bystanders.Length, ["origin"] = new JArray(origin.x, origin.y, origin.z),
                    ["distances"] = new JArray(points.Skip(1).Select(pt => { var d = pt - origin; d.y = 0f; return (object)d.magnitude; }).ToArray()) };
                return points;
            }
            tactician["layout"] = new JObject { ["originsTried"] = origins.Count, ["crowdedOrigins"] = crowded, ["bystanders"] = bystanders.Length, ["fits"] = false };
            throw new InvalidOperationException("No Tactician life layout fits around the caster (" + origins.Count + " origins)");
        }

        // One recorded native rest (RestController.ApplyRest, as the swift run does) and the Tactician pool around it.
        private static JObject TacticianLifeRest(UnitEntityData unit, CavalierClassGraph graph)
        {
            var before = unit.Descriptor.Resources.GetResourceAmount(graph.TacticianResource);
            Kingmaker.Controllers.Rest.RestController.ApplyRest(unit.Descriptor);
            return new JObject { ["id"] = unit.UniqueId, ["poolBefore"] = before, ["poolAfter"] = unit.Descriptor.Resources.GetResourceAmount(graph.TacticianResource),
                ["poolMax"] = graph.TacticianResource.GetMaxAmount(unit.Descriptor) };
        }

        // A share cast's variant (with the feat and form its own native-visible component names) and the caster's recipient range.
        private static JObject TacticianLifeRecast(BlueprintAbility variant, UnitEntityData caster, UnitEntityData[] all)
        {
            var earned = variant.GetComponent<CavalierTacticianEarned>();
            var recast = new JObject { ["variant"] = variant.AssetGuid, ["variantFeat"] = earned?.Feat?.AssetGuid, ["variantSwift"] = earned?.Swift,
                ["variantAction"] = variant.ActionType.ToString(), ["range"] = new JArray(all.Select(u => (object)TacticianRange(caster, u)).ToArray()) };
            return recast;
        }

        // Each fact of the feat with the native Player.RespecCompanion copy rule's inputs: a feature without a source progression, class,
        // race or item that is not a class feature is copied into the rebuilt unit if the rebuild lacks it.
        private static JArray TacticianLifeFeatSources(UnitEntityData unit, BlueprintFeature feat) => new JArray(unit.Descriptor.Progression.Features.RawFacts
            .Where(f => ReferenceEquals(f?.Blueprint, feat)).OfType<Feature>().Select(f => (object)new JObject { ["identity"] = RuntimeHelpers.GetHashCode(f),
                ["source"] = f.Source == null ? null : f.Source.AssetGuid + "/" + f.Source.name,
                ["sourceKind"] = f.SourceProgression != null ? "Progression" : f.SourceClass != null ? "Class" : f.SourceRace != null ? "Race" : f.Source != null ? f.Source.GetType().Name : "None",
                ["classFeature"] = f.Blueprint.IsClassFeature, ["item"] = f.SourceItem != null,
                ["copyable"] = f.SourceProgression == null && f.SourceClass == null && f.SourceRace == null && !f.Blueprint.IsClassFeature && f.SourceItem == null }).ToArray());

        // Each share buff on the unit with whether its context has a parent (the native respec restores only buffs without one).
        private static JArray TacticianLifeShareContexts(UnitEntityData unit) => new JArray(unit.Descriptor.Buffs.RawFacts.OfType<Buff>()
            .Where(f => f.SelectComponents<CavalierTacticianShare>().Any()).Select(f => (object)new JObject { ["caster"] = f.Context?.MaybeCaster?.UniqueId,
                ["buff"] = f.Blueprint.AssetGuid, ["parentContext"] = f.Context?.ParentContext != null }).ToArray());

        // A fresh share for the retraining: one recorded native rest each (A's one use was spent by the first cast; levelling never fills
        // B's pool), A's standard share, then B's swift share of the same feat (Greater Tactician at 9), each a real native command.
        private IEnumerator TacticianLifeFreshShares(Game game, CavalierClassGraph graph, int index, UnitEntityData a, UnitEntityData b, UnitEntityData[] all, JObject into)
        {
            into["restA"] = TacticianLifeRest(a, graph);
            into["restB"] = TacticianLifeRest(b, graph);
            var settle = TacticianFrames(5); while (settle.MoveNext()) yield return null;
            var variantA = graph.TacticianVariants[index];
            var castA = TacticianLifeRecast(variantA, a, all);
            into["castA"] = castA;
            var step = TacticianCast(game, a, variantA, graph, castA);
            while (step.MoveNext()) yield return null;
            settle = TacticianFrames(5); while (settle.MoveNext()) yield return null;
            var variantB = graph.TacticianVariants[graph.TeamworkFeats.Length + index];
            var castB = TacticianLifeRecast(variantB, b, all);
            into["castB"] = castB;
            step = TacticianCast(game, b, variantB, graph, castB);
            while (step.MoveNext()) yield return null;
            settle = TacticianFrames(5); while (settle.MoveNext()) yield return null;
        }

        // Retraining B into Fighter (a native class needing no publication; teamwork feats avoided, so the rebuild picks none) through the
        // lab's direct native respec: Sprint8Build.StartRespec calls Player.RespecCompanion, whose rebuild runs at the native builder's
        // first commit (every buff of B removed and only those without a parent context restored, the level-0 copy populated into B,
        // AddPet.TryUpdatePet, a changed pet released and destroyed); the chain then commits each further level the retained experience
        // allows. The RespecCompanion game action (its day advance and party rest) is never called. Recorded: B's facts of the feat with
        // the native copy rule's inputs, its picks, shares and classes, every share in the area, the Horse's fate and the AI flag. A
        // respec that cannot start or commit is recorded with its native reason and fails the run.
        // B's equipped items (the native rebuild empties every equipment slot) with where each item now is.
        private static JArray TacticianLifeEquipment(Game game, IEnumerable<ItemEntity> items, UnitEntityData owner) => new JArray(items.Select(i => (object)new JObject {
            ["item"] = i.Blueprint.AssetGuid + "/" + RuntimeHelpers.GetHashCode(i), ["sharedInventory"] = ReferenceEquals(i.Collection, game.Player.Inventory),
            ["equipped"] = owner.Body.EquipmentSlots.Any(slot => slot.HasItem && ReferenceEquals(slot.MaybeItem, i)) }).ToArray());

        private IEnumerator TacticianLifeRespec(Game game, CavalierClassGraph graph, BlueprintFeature feat, UnitEntityData b, UnitEntityData bHorse, UnitEntityData[] all, JObject into)
        {
            var limit = b.Blueprint.GetComponent<ClassLevelLimit>()?.LevelLimit ?? 0;
            into["unit"] = b.UniqueId;
            into["path"] = TacticianLifeRespecPath;
            into["respecAllowed"] = game.Player.Difficulty.RespecAllowed;
            into["classLevelLimit"] = limit;
            into["nativeCanRespec"] = !b.Descriptor.State.IsFinallyDead && !b.Descriptor.IsPet && b.Descriptor.Progression.CharacterLevel > limit;
            into["moneyBefore"] = game.Player.Money;
            into["respecsBefore"] = game.Player.RespecsUsed;
            into["before"] = TacticianLifeUnit(b, graph, feat);
            into["featSources"] = TacticianLifeFeatSources(b, feat);
            into["shareContexts"] = TacticianLifeShareContexts(b);
            into["everyBefore"] = TacticianEveryShare();
            into["worldBefore"] = TacticianLifeWorld(graph, feat, all);
            into["petBefore"] = bHorse.UniqueId;
            into["bannerBefore"] = BannerState(new JObject(), graph, all);
            into["aiBefore"] = b.IsAIEnabled;
            into["spellbooks"] = b.Descriptor.Spellbooks.Count();
            var equipped = b.Body.EquipmentSlots.Where(slot => slot.HasItem).Select(slot => slot.MaybeItem).ToArray();
            into["equipmentBefore"] = TacticianLifeEquipment(game, equipped, b);
            // What this run observes: native respec behaviour on a hire that owns the feat permanently. Every native teamwork feat is
            // a class feature (IsClassFeature true in the 2.1.7b dump), which the native copy rule never copies, and B carries nothing
            // here, so the product's respec suspension is not exercised (it stays model-tested). Money, respec count, AI and inventory
            // changes are session-only (no save).
            into["observes"] = "native respec behaviour only; the product's respec isolation is not exercised (session-only, no save)";
            var build = new Sprint8Build(logger) { Race = b.Descriptor.Progression.Race, Name = b.CharacterName, ClassFor = _ => graph.Fighter,
                AvoidOption = f => CreateFaultingForeignOption(f) || graph.TeamworkFeats.Contains(f) };
            into["levels"] = build.Levels;
            string fault = null;
            // The admission guards every other native mutation of a hire uses: the live fixture and B with its own admitted Horse.
            try { fixtureAdmission.AssertLive(); fixtureAdmission.AssertTacticianHire(b, bHorse); }
            catch (Exception error) { fault = "admission: " + error.GetType().Name + ": " + error.Message; }
            into["admitted"] = fault == null;
            var ui = game.UI.CharacterBuildController;
            var auto = SettingsRoot.Instance.AutoLevelup.CurrentValue;
            var opened = false;
            var ended = false;
            SettingsRoot.Instance.AutoLevelup.CurrentValue = AutolevelupState.Off;
            try
            {
                if (fault == null && (ui == null || ui.LevelUpController != null || game.Player.IsInCombat || ReferenceEquals(graph.Fighter, null)))
                    fault = "start: the native builder is unavailable or busy, or Fighter is missing";
                if (fault == null)
                {
                    opened = true;
                    try { build.StartRespec(b.Descriptor); }
                    catch (Exception error) { fault = "start: " + error.GetType().Name + ": " + error.Message; }
                }
                into["started"] = fault == null;
                var guard = 0;
                while (fault == null)
                {
                    fixtureStepStarted = elapsedSeconds;
                    var more = false;
                    try { more = build.CommitBuilderLevel(); }
                    catch (Exception error) { fault = "commit " + (build.Levels.Count + 1) + ": " + error.GetType().Name + ": " + error.Message; }
                    if (fault != null) break;
                    if (!more) { ended = true; break; }
                    if (++guard > 24) { fault = "the native chain did not end"; break; }
                    yield return null;
                }
            }
            finally
            {
                SettingsRoot.Instance.AutoLevelup.CurrentValue = auto;
                // A builder this respec opened is cancelled whenever its chain has not ended (a fault, or an abandoned iterator).
                var open = game.UI.CharacterBuildController?.LevelUpController;
                if (opened && !ended && open != null) { open.Cancel(); into["cancelled"] = true; }
            }
            var waited = elapsedSeconds;
            while (fault == null && (b.Descriptor.Pet != null || !bHorse.Destroyed && bHorse.IsInGame && ReferenceEquals(bHorse.Descriptor.Master.Value, b)) && elapsedSeconds - waited < 10)
            {
                fixtureStepStarted = elapsedSeconds;
                yield return null;
            }
            var settle = TacticianFrames(10); while (settle.MoveNext()) yield return null;
            // B's Banner area ends on its next native tick: wait for it, bounded (the reader refuses one that stays).
            waited = elapsedSeconds;
            while (fault == null && BannerLiveAreas(graph).Any(area => ReferenceEquals(area.Context?.MaybeCaster, b)) && elapsedSeconds - waited < 10)
            {
                fixtureStepStarted = elapsedSeconds;
                yield return null;
            }
            into["after"] = TacticianLifeUnit(b, graph, feat);
            into["classesAfter"] = new JArray(b.Descriptor.Progression.Classes.Select(c => (object)(c.CharacterClass.name + ":" + c.Level)).ToArray());
            into["featSourcesAfter"] = TacticianLifeFeatSources(b, feat);
            into["everyAfter"] = TacticianEveryShare();
            var live = all.Where(u => !u.Destroyed).ToArray();
            into["worldAfter"] = TacticianLifeWorld(graph, feat, live);
            // B (Cavalier 9) carried a live Banner into the respec: its feature, aura, area, effects and listeners must be gone.
            into["bannerAfter"] = BannerState(new JObject(), graph, live);
            into["pet"] = new JObject { ["id"] = bHorse.UniqueId, ["destroyed"] = bHorse.Destroyed, ["inGame"] = bHorse.IsInGame,
                ["master"] = bHorse.Descriptor?.Master.Value?.UniqueId, ["ownerPet"] = b.Descriptor.Pet?.UniqueId };
            into["aiAfter"] = b.IsAIEnabled;
            into["equipmentAfter"] = TacticianLifeEquipment(game, b.Body.EquipmentSlots.Where(slot => slot.HasItem).Select(slot => slot.MaybeItem).ToArray(), b);
            into["equipmentMoved"] = TacticianLifeEquipment(game, equipped, b);
            into["moneyAfter"] = game.Player.Money;
            into["respecsAfter"] = game.Player.RespecsUsed;
            if (fault != null) { into["fault"] = fault; yield break; }
            // The fresh shares that remain end in game time.
            var expiries = new JArray();
            into["expiries"] = expiries;
            var wait = TacticianExpiries(game, graph, live, expiries, units => TacticianLifeWorld(graph, feat, units));
            while (wait.MoveNext()) yield return null;
            into["final"] = TacticianLifeWorld(graph, feat, live);
            into["everyFinal"] = TacticianEveryShare();
        }

        private IEnumerator TacticianLife(Game game, CavalierClassGraph graph)
        {
            fixtureEvidence["tactician"] = tactician;
            tactician["recordVersion"] = TacticianRecordVersion;
            tactician["teamwork"] = TacticianTeamwork(graph);
            var owner = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
            var main = game.Player.MainCharacter.Value;
            tactician["olderCheckpoint"] = TacticianFacts(owner, graph);
            var index = Array.IndexOf(CavalierTacticianFeats.Keys, TacticianLifeFeatKey);
            var feat = index < 0 ? null : graph.TeamworkFeats[index];
            var component = ReferenceEquals(feat, null) ? null : feat.GetComponent<CoordinatedDefense>();
            if (component == null || ReferenceEquals(component.CoordinatedDefenseFact, null)) throw new InvalidOperationException("Coordinated Defense or its native component is missing");
            var partner = component.CoordinatedDefenseFact;
            tactician["feat"] = feat.AssetGuid + "/" + feat.name;
            tactician["native"] = new JObject { ["component"] = component.GetType().FullName, ["radius"] = component.Radius, ["partnerFact"] = partner.AssetGuid,
                ["prerequisites"] = new JArray(feat.ComponentsArray.OfType<Prerequisite>().Select(p => (object)p.GetType().Name).ToArray()),
                ["shareStaysOnDeath"] = graph.TacticianShares[index].StayOnDeath, ["trueDeath"] = game.Player.Difficulty.TrueDeath };

            var hires = TacticianHires(game, graph, 2, 1, new[] { feat.AssetGuid, null }, new[] { 1, 8 }, new[] { 1, 9 });
            try { while (hires.MoveNext()) yield return null; }
            finally { (hires as IDisposable)?.Dispose(); }
            var a = tacticianHired[0];
            var b = tacticianHired[1];
            var aHorse = a.Descriptor.Pet;
            var bHorse = b.Descriptor.Pet;
            var bBuild = tacticianBuilds[tacticianBuilds.Count - 1];
            tactician["hires"] = new JObject { ["a"] = a.UniqueId, ["b"] = b.UniqueId, ["aHorse"] = aHorse.UniqueId, ["bHorse"] = bHorse.UniqueId };
            if (b.Descriptor.Progression.Features.HasFact(feat) || !ReferenceEquals(bBuild.Hired, b.Descriptor))
                throw new InvalidOperationException("The second hire is not an untrained recipient of its own builder");
            var all = new[] { owner, horse, a, aHorse, b, bHorse, main };
            var leased = all;
            var lease = TacticianLease(leased);
            var restored = new JArray();
            tactician["leaseRestores"] = restored;
            try
            {
                var limit = CavalierTacticianRules.ShareRangeFeet.Feet().Meters;
                var outsiders = new[] { horse, bHorse, main };
                var place = TacticianLifePlace(a, b, aHorse, all, component.Radius, outsiders);
                a.Position = place[0];
                owner.Position = place[1];
                b.Position = place[2];
                aHorse.Position = place[3];
                for (var i = 0; i < outsiders.Length; i++) outsiders[i].Position = place[4 + i];
                var settle = TacticianFrames(10); while (settle.MoveNext()) yield return null;
                var targets = new[] { owner, a };
                var initiators = new[] { main, horse };
                var phases = new JArray();
                tactician["phases"] = phases;
                tactician["beforeShare"] = TacticianLifeWorld(graph, feat, all);
                tactician["range"] = new JArray(all.Select(u => (object)TacticianRange(a, u)).ToArray());
                phases.Add(TacticianLifePhase(game, "none", targets, initiators, feat, partner));

                var clocks = new JArray();
                tactician["clocks"] = clocks;
                // The standard variant of the feat (the first TeamworkFeats.Length variants are the standard forms), with the feat and
                // form its own native-visible component names.
                var variant = graph.TacticianVariants[index];
                var earned = variant.GetComponent<CavalierTacticianEarned>();
                var cast = new JObject { ["variant"] = variant.AssetGuid, ["variantFeat"] = earned?.Feat?.AssetGuid, ["variantSwift"] = earned?.Swift,
                    ["variantAction"] = variant.ActionType.ToString() };
                tactician["cast"] = cast;
                clocks.Add(TacticianLifeClock(game, "cast"));
                var castStep = TacticianCast(game, a, variant, graph, cast);
                while (castStep.MoveNext()) yield return null;
                cast["world"] = TacticianLifeWorld(graph, feat, all);
                settle = TacticianFrames(5); while (settle.MoveNext()) yield return null;
                phases.Add(TacticianLifePhase(game, "share", targets, initiators, feat, partner));

                // Death of a recipient while the share lasts: the native final kill (UnitState.ForceKill, as GameHelper.KillUnit sets it).
                // MarkedForDeath alone is not final for a pet of the player's faction: under Death's Door the native
                // UnitReturnToConsciousController revives it in the same tick, out of combat, so no frame ever shows it dead. The native
                // UnitLifeController then applies lethal damage and the Dead life state, and BuffCollection.Tick removes every buff whose
                // blueprint is not StayOnDeath. The dying unit leaves the AI lease first (restored and verified), so its native life
                // change cannot fail the restoration of the others.
                var death = new JObject { ["unit"] = aHorse.UniqueId, ["path"] = "UnitState.ForceKill (GameHelper.KillUnit)" };
                tactician["death"] = death;
                death["before"] = TacticianLifeWorld(graph, feat, all);
                death["everyBefore"] = TacticianEveryShare();
                death["gameSecondsBefore"] = game.TimeController.GameTime.TotalSeconds;
                clocks.Add(TacticianLifeClock(game, "death"));
                lease.Restore(leased);
                restored.Add(lease.LastRestoreVerified);
                leased = all.Where(u => !ReferenceEquals(u, aHorse)).ToArray();
                lease = TacticianLease(leased);
                aHorse.Descriptor.State.ForceKill = true;
                var started = elapsedSeconds;
                var deadAt = -1;
                var goneAt = -1;
                double? goneSeconds = null;
                var frames = 0;
                while (elapsedSeconds - started < 10)
                {
                    fixtureStepStarted = elapsedSeconds;
                    yield return null;
                    frames++;
                    if (deadAt < 0 && aHorse.Descriptor.State.IsDead) deadAt = frames;
                    // The first frame the Horse holds no share: its game time shows the share ended before its own end time.
                    if (goneAt < 0 && TacticianShares(aHorse).Count == 0) { goneAt = frames; goneSeconds = game.TimeController.GameTime.TotalSeconds; }
                    if (deadAt >= 0 && (goneAt >= 0 || frames - deadAt >= 120) && frames - deadAt >= 10) break;
                }
                death["frames"] = frames;
                death["deadAtFrame"] = deadAt;
                death["finallyDead"] = aHorse.Descriptor.State.IsFinallyDead;
                death["shareGoneFrame"] = goneAt;
                death["gameSecondsGone"] = goneSeconds;
                death["after"] = TacticianLifeWorld(graph, feat, all);
                death["everyAfter"] = TacticianEveryShare();
                death["gameSecondsAfter"] = game.TimeController.GameTime.TotalSeconds;

                // B levels 8 to 9 through the real level-up while A's share lasts; its second Tactician selection is Coordinated Defense.
                var levelUp = new JObject();
                tactician["levelUp"] = levelUp;
                levelUp["before"] = TacticianLifeUnit(b, graph, feat);
                levelUp["everyBefore"] = TacticianEveryShare();
                levelUp["gameSecondsBefore"] = game.TimeController.GameTime.TotalSeconds;
                clocks.Add(TacticianLifeClock(game, "levelUp"));
                bBuild.Choices[graph.TacticianSelection.AssetGuid] = feat.AssetGuid;
                var rows = new JArray();
                levelUp["rows"] = rows;
                var petLevels = new JArray();
                levelUp["petLevels"] = petLevels;
                string fault = null;
                try { CommitChallengeFixtureLevel(game, graph, b, bBuild, rows); }
                catch (Exception error) { fault = error.GetType().Name + ": " + error.Message; }
                started = elapsedSeconds;
                while (fault == null)
                {
                    fixtureStepStarted = elapsedSeconds;
                    var settled = false;
                    try { settled = ChallengePetSettled(b, bHorse, petLevels); }
                    catch (Exception error) { fault = "pet " + error.GetType().Name + ": " + error.Message; }
                    if (settled) break;
                    if (elapsedSeconds - started > 30) fault = "pet level step stalled";
                    if (fault == null) yield return null;
                }
                if (fault != null) levelUp["fault"] = fault;
                levelUp["after"] = TacticianLifeUnit(b, graph, feat);
                levelUp["everyAfter"] = TacticianEveryShare();
                levelUp["gameSecondsAfter"] = game.TimeController.GameTime.TotalSeconds;
                levelUp["world"] = TacticianLifeWorld(graph, feat, all);

                var expiries = new JArray();
                tactician["expiries"] = expiries;
                clocks.Add(TacticianLifeClock(game, "expiries"));
                var wait = TacticianExpiries(game, graph, all, expiries, units => TacticianLifeWorld(graph, feat, units));
                while (wait.MoveNext()) yield return null;
                clocks.Add(TacticianLifeClock(game, "final"));
                settle = TacticianFrames(5); while (settle.MoveNext()) yield return null;
                phases.Add(TacticianLifePhase(game, "after", targets, initiators, feat, partner));
                tactician["final"] = TacticianLifeWorld(graph, feat, all);
                tactician["everyFinal"] = TacticianEveryShare();
                if (fault != null) throw new InvalidOperationException("Tactician life level-up faulted: " + fault);

                // Charter C03A retraining during a share, after the expiry observation so no earlier check is disturbed: one recorded
                // native rest each, a fresh standard share by A and a swift share of the same feat by B, then B (holding A's share and
                // its own permanent Coordinated Defense) is retrained into Fighter through the lab's direct native respec.
                var retrain = new JObject();
                tactician["respec"] = retrain;
                var fresh = TacticianLifeFreshShares(game, graph, index, a, b, all, retrain);
                while (fresh.MoveNext()) yield return null;
                // B and its Horse leave the AI lease first (restored and verified): the native rebuild repopulates B and releases or
                // destroys the Horse, so neither can be restored afterwards. The others stay leased.
                lease.Restore(leased);
                restored.Add(lease.LastRestoreVerified);
                leased = leased.Where(u => !ReferenceEquals(u, b) && !ReferenceEquals(u, bHorse)).ToArray();
                lease = TacticianLease(leased);
                var respec = TacticianLifeRespec(game, graph, feat, b, bHorse, all, retrain);
                while (respec.MoveNext()) yield return null;
                if (retrain["fault"] != null) throw new InvalidOperationException("Tactician life retraining failed: " + (string)retrain["fault"]);
            }
            finally
            {
                lease.Restore(leased);
                restored.Add(lease.LastRestoreVerified);
                tactician["aiRestored"] = restored.All(v => (bool)v);
            }
        }
    }
}
