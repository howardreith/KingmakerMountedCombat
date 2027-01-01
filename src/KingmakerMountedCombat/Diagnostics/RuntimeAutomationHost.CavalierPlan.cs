using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using TurnBased.Controllers;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // The native plan engine (lab-only; scenario cavalier-plan, reached only from the guarded combat fixture; see
    // docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). It executes the steps of one reviewed plan in order and records the native trace. It
    // fails when a step is not completed as a real native action, and claims nothing else: the readers judge. Here: the run, the hires, the
    // custody of every actor and the cleanup. The steps are in RuntimeAutomationHost.CavalierPlanSteps.cs.
    internal sealed partial class RuntimeAutomationHost
    {
        private const int PlanVersion = 1;
        private readonly JObject plan = new JObject();
        private readonly Dictionary<string, UnitEntityData> planUnits = new Dictionary<string, UnitEntityData>(StringComparer.Ordinal);
        private readonly Dictionary<UnitEntityData, string> planNames = new Dictionary<UnitEntityData, string>();
        private readonly Dictionary<string, Sprint8Build> planBuilds = new Dictionary<string, Sprint8Build>(StringComparer.Ordinal);
        private CavalierPlanTrace planTrace;
        private JObject planDocument;
        private NativeModeTransitionProbe planMode;
        private Phase3dHorseScenarioTranche.NativeAutomaticEndProbe planAutoEnd;
        private UnitEntityData[] planSelection;
        private HashSet<string> planReplaced;   // the companions that a retraining of this run took out of the game
        private string[] planLost;
        private int planAiReasserted;
        private bool planDismounting;

        // A step may yield another sequence; the whole tree is disposed innermost first when the fixture ends early. The custody is checked
        // before every resumption, so nothing a step does after a wait, its setup and orders included, runs without it.
        private static IEnumerator PlanFlatten(IEnumerator root, Action live)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(root);
            try
            {
                while (stack.Count != 0)
                {
                    var top = stack.Peek();
                    live();
                    if (!top.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                    var nested = top.Current as IEnumerator;
                    if (nested != null) stack.Push(nested); else yield return null;
                }
            }
            finally
            {
                Exception first = null;
                while (stack.Count != 0) { try { (stack.Pop() as IDisposable)?.Dispose(); } catch (Exception error) { first = first ?? error; } }
                if (first != null) throw first;
            }
        }

        // The launcher's launch phase (revoked first when it stops) and then the whole admission.
        private void PlanLive()
        {
            if (!PlanHeld()) throw new InvalidOperationException("The launcher ended this run's launch phase");
            if (!PlanWriting()) fixtureAdmission.AssertLive();
            planPolicy?.VerifyEffective();
            if (planMode != null && !planMode.TemporaryValueIsCurrent) throw new InvalidOperationException("The plan's combat mode was changed by something else");
        }

        private bool PlanHeld() => LaunchPhaseHeld(request.EvidenceRoot) && LockStillHeld(request.EvidenceRoot);

        private UnitCommand PlanOrderOf(Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon attack)
        {
            var pair = relationship.World.ForActor(attack.Initiator)?.Combat;
            return new UnitAttack[] { pair?.OwnedChargeCommand, pair?.CurrentPairCommand }.Concat(attack.Initiator.Commands.Raw.OfType<UnitAttack>())
                .FirstOrDefault(command => command != null && ReferenceEquals(command.LastAttackRule, attack));
        }

        private string PlanName(UnitEntityData unit) => unit != null && planNames.TryGetValue(unit, out var name) ? name : null;

        private void PlanBind(string name, UnitEntityData unit)
        {
            if (unit == null || planUnits.ContainsKey(name) || planNames.ContainsKey(unit)) throw new InvalidOperationException("Plan unit " + name + " is missing or already bound");
            planUnits.Add(name, unit);
            planNames.Add(unit, name);
            ((JObject)plan["units"])[name] = new JObject { ["id"] = unit.UniqueId, ["blueprint"] = CavalierPlanTrace.Of(unit.Blueprint), ["size"] = unit.Descriptor.State.Size.ToString(), ["body"] = unit.View.Corpulence };
        }

        private UnitEntityData PlanUnit(JToken name)
        {
            UnitEntityData unit;
            if (name == null || !planUnits.TryGetValue((string)name, out unit)) throw new InvalidOperationException("Unknown plan unit " + name);
            return unit;
        }

        // A KMC identity key or a native GUID, resolved in the loaded library as the declared kind.
        private static T PlanBlueprint<T>(JToken key) where T : BlueprintScriptableObject
        {
            var guid = RuntimeRequest.IsLowerHex((string)key, 32) ? (string)key : CavalierBlueprintIds.Guid((string)key);
            var blueprint = ResourcesLibrary.TryGetBlueprint(guid) as T;
            if (blueprint == null || blueprint.AssetGuid != guid) throw new InvalidOperationException("No " + typeof(T).Name + " " + key + " in the library");
            return blueprint;
        }

        // Every waiting frame: the run's custody, the leased AI, the combat memory of each living hostile, the observers and the deadline.
        private void PlanTick(double started, double limit, string what)
        {
            fixtureStepStarted = elapsedSeconds;
            if (elapsedSeconds - started > limit) throw new InvalidOperationException("Plan step " + planTrace?.Step + " waited " + limit + " s for " + what);
            // The save's worker reads the living world: it is only watched.
            if (planSaving) return;
            // The player's options pause the game as a fight begins. A plan run goes on by itself; a loading run has to say so for its one fight.
            if (recoveryFights) ResumePlay();
            // Armed only once a plan has been given a bareback companion. The offline plan worlds make this host without its constructor and never arm it.
            if (planSeats?.Armed == true) PlanSeatTick();
            foreach (var unit in fixturePair ?? new UnitEntityData[0])
                // The native end of turn-based combat turns every controllable character's AI on again (CombatController.HandleCombatEnd).
                if ((bool)PartyAi.GetValue(unit)) { unit.IsAIEnabled = false; planAiReasserted++; }
            if (planFallen != null) foreach (var unit in planFallen.Keys)
                if (unit.IsInState && (bool)PartyAi.GetValue(unit)) { unit.IsAIEnabled = false; planAiReasserted++; }
            foreach (var service in new[] { fixtureTargets, challengeBystander })
                if (service?.Target != null && service.CombatMemoryQueued && !service.CombatMemoryRemoved && service.Target.Descriptor.State.IsConscious &&
                    !service.RefreshBidirectionalCombatMemoryLease())
                    throw new InvalidOperationException("The combat memory lease changed: " + service.LastCombatMemoryLeaseFailure);
            if (planTrace == null) return;
            planTrace.Flush();
            if (planTrace.Errors.Count != 0) throw new InvalidOperationException("Plan trace fault: " + planTrace.Errors[0]);
        }

        private IEnumerator PlanWait(Func<bool> done, double limit, string what)
        {
            var started = elapsedSeconds;
            while (!done()) { PlanTick(started, limit, what); yield return null; }
        }

        private IEnumerator PlanFrames(int frames)
        {
            var until = PlanFrame() + frames;
            return PlanWait(() => PlanFrame() >= until, 20, "frames");
        }

        // The plan of this run, only if the delivered manifest of reviewed plans lists its exact name, hash and run.
        internal static JObject PlanListed(CavalierPlanSelection selected, string run)
        {
            var document = selected != null && selected.Exact ? JObject.Parse(selected.Text) : null;
            var rows = document == null ? null : JObject.Parse(selected.Manifest)["plans"].Where(row => (string)row["name"] == selected.Name).ToArray();
            if (rows == null || rows.Length != 1 || (string)rows[0]["sha256"] != selected.Sha256 || (string)document["name"] != selected.Name || rows[0]["runs"].Count(id => (string)id == run) != 1)
                throw new InvalidOperationException("The reviewed manifest does not list this exact plan for run " + run);
            // The declared writer, its declared leaf and one save step belong together; each alone is refused. A Bear and Boar writer has its
            // leaf by its name (RuntimeRequest.BearBoarWriter) and no declared one, and the save is its plan's last step.
            var writes = RuntimeRequest.OwnWriter(run);
            var bearBoar = RuntimeRequest.BearBoarWriter(run);
            if (writes && selected.Name != (RuntimeRequest.QuietMark(run) ? "peace-mark" : RuntimeRequest.MarkWriter(run) ? "mark-save" : RuntimeRequest.KeepsLion(run) ? "lion-keep" : "own-save") || (string)rows[0]["save"] != (writes ? CavalierColdSource.OwnLeaf : null) || document["steps"].Count(step => (string)step["do"] == "save") != (writes || bearBoar ? 1 : 0) ||
                bearBoar && ((string)document["steps"].Last["do"] != "save" || run.IndexOf("-plan-" + selected.Name + "-0", StringComparison.Ordinal) < 0))
                throw new InvalidOperationException("The plan's save step, its declared leaf and the run do not belong together");
            return document;
        }

        private IEnumerator PlanRun(Game game, CavalierClassGraph graph)
        {
            fixtureEvidence["plan"] = plan;
            var selected = request.CavalierPlan;
            planDocument = PlanListed(selected, request.RunId);
            var steps = (JArray)planDocument["steps"];
            plan["identity"] = new JObject { ["version"] = PlanVersion, ["name"] = selected.Name, ["sha256"] = selected.Sha256, ["manifestSha256"] = selected.ManifestSha256, ["steps"] = steps.Count };
            plan["units"] = new JObject();
            foreach (JObject step in steps) PlanCheckShape(step);
            if (PartyAi?.FieldType != typeof(bool)) throw new InvalidOperationException("The native AI field changed.");
            planSelection = SelectionManager.Instance.SelectedUnits.ToArray();

            var actors = new JObject();
            plan["actors"] = actors;
            var publication = new JObject();
            plan["publication"] = publication;
            yield return PlanPublished(game, graph, publication, PlanFlatten(PlanHires(game, graph, actors), PlanLive));
            if (fixtureAdmission.CotwComparison) yield return PlanRanger(game, graph, actors);
            PlanBind("owner", fixtureAdmission.Rider);
            PlanBind("ownerMount", fixtureAdmission.Horse);
            PlanBind("main", game.Player.MainCharacter.Value);
            yield return PlanWait(() => planUnits.Values.All(unit => unit.Commands.Empty), 20, "an idle party");
            // A companion that lies finally dead in the save this plan begins from is held as one that dies in a plan (PlanFatal): outside the common lease.
            var lying = RuntimeRequest.RecoveryInput(request.RunId) == null ? new UnitEntityData[0] : planUnits.Values.Where(unit => unit.Descriptor.State.IsFinallyDead).ToArray();
            foreach (var unit in lying) { (planFallen = planFallen ?? new Dictionary<UnitEntityData, bool>()).Add(unit, (bool)PartyAi.GetValue(unit)); unit.IsAIEnabled = false; }
            PlanLease(planUnits.Values.Except(lying).ToArray());

            planTrace = new CavalierPlanTrace(CavalierPlanTrace.NativeDie, PlanName, () => Time.frameCount, PlanHeld, planUnits.Values, PlanOrderOf);
            if (fixtureAdmission.CotwComparison) planTrace.ChargeObservation = ObserveCotwCharge;
            plan["events"] = planTrace.Events;
            plan["forced"] = planTrace.Forced;
            plan["errors"] = planTrace.Errors;
            var rows = new JArray();
            plan["steps"] = rows;
            try
            {
                foreach (JObject step in steps)
                {
                    var row = new JObject { ["id"] = step["id"], ["do"] = step["do"], ["f"] = Time.frameCount, ["t"] = CavalierPlanTrace.Now, ["events"] = planTrace.Events.Count };
                    rows.Add(row);
                    PlanRejoin((string)step["id"]);
                    var result = new JObject();
                    planTrace.BeginStep(step, result);
                    var observed = PlanStepUnits.Named(step).Where(name => planUnits.ContainsKey((string)name)).Select(PlanUnit)
                        .SelectMany(unit => new[] { unit, PlanMountOf(unit) }).Where(unit => unit != null).Distinct().ToArray();
                    row["before"] = PlanStates(observed);
                    row["result"] = result;
                    var foot = selected.Name == "marks-l12" && (string)step["actor"] == "main" && (string)step["do"] == "attack";
                    if (foot) result["footBefore"] = PlanFootControl(graph, PlanUnit(step["actor"]));
                    // Any step may declare its own dice: the roller ("*" for any), the roll, its exact formula and the values in order.
                    foreach (var dice in step["dice"] ?? new JArray())
                        planTrace.Declare((string)dice["unit"] == "*" ? null : PlanUnit(dice["unit"]), (string)dice["roll"], (string)dice["die"], dice["values"].Select(value => (int)value).ToArray());
                    yield return PlanStep(game, graph, step, result);
                    PlanTick(elapsedSeconds, 1, "the end of the step");
                    // A value the step did not use would steer a later case.
                    if (planTrace.Unused != 0) throw new InvalidOperationException("Plan step " + step["id"] + " left " + planTrace.Unused + " declared dice unused");
                    row["after"] = PlanStates(observed);
                    if (foot) result["footAfter"] = PlanFootControl(graph, PlanUnit(step["actor"]));
                    if (selected.Name == "partner-cover") PlanPartnerCover(graph, (string)step["id"], result);
                    // Ask only for the native permission at this frame. No write or save override.
                    if (selected.Name == "own-save" && (string)step["id"] == "challenge")
                        result["markPermission"] = new JObject {
                            ["frame"] = Time.frameCount, ["inCombat"] = game.Player.IsInCombat,
                            ["allowed"] = game.SaveManager.IsSaveAllowed()
                        };
                    row["done"] = new JObject { ["f"] = Time.frameCount, ["t"] = CavalierPlanTrace.Now, ["events"] = planTrace.Events.Count };
                }
                planTrace.Step = "finish";
                yield return PlanFinish(game);
            }
            finally { PlanRelease(); }
        }

        private JArray PlanStates(IEnumerable<UnitEntityData> units) => new JArray(units.Where(unit => unit.IsInState).Select(unit => (object)planTrace.State(unit)).ToArray());

        // ---- hires

        // The highest level this hire reaches in the plan: its own, or a later levelUp step's.
        private int PlanCeiling(string key) => ((JArray)planDocument["steps"]).Where(step => (string)step["actor"] == key && (string)step["do"] == "levelUp").Select(step => (int)step["to"])
            .Concat(new[] { (int)planDocument["actors"][key]["level"] }).Max();

        private IEnumerator PlanHires(Game game, CavalierClassGraph graph, JObject into)
        {
            foreach (var actor in ((JObject)planDocument["actors"]).Properties())
            {
                // The ordinary Ranger is built after the private class offer has closed.
                if (fixtureAdmission.CotwComparison && actor.Name == "second") continue;
                var spec = (JObject)actor.Value;
                var record = new JObject();
                into[actor.Name] = record;
                if ((bool?)spec["saved"] ?? false)
                {
                    // Nobody is hired and nobody is levelled: he and his companion are what the loaded save holds.
                    var kept = fixtureAdmission.AdmitSavedHire((int)spec["level"], PlanCeiling(actor.Name), (string)spec["mount"]);
                    yield return PlanWait(() => kept.IsInState && kept.Descriptor.Pet.IsInState && kept.View != null && kept.Descriptor.Pet.View != null, 20, "the saved rider and his companion");
                    PlanBind(actor.Name, kept);
                    PlanBind(actor.Name + "Mount", kept.Descriptor.Pet);
                    record["saved"] = true; record["levels"] = new JArray(); record["sheet"] = PlanSheet(kept, graph); record["granted"] = PlanGranted(kept); record["ranks"] = new JArray(PlanRank(kept));
                    continue;
                }
                var build = PlanBuild(graph, spec, "KMC Plan " + actor.Name);
                record["levels"] = build.Levels;
                var prior = game.Player.PartyCharacters.Select(u => u.Value).ToArray();
                PlanChoices(build, spec, 1);
                yield return CommitFixtureHire(game, build);
                var unit = build.Hired.Unit;
                Sprint8Build.BringToField(unit, game.Player.MainCharacter.Value.Position);
                yield return PlanWait(() => unit.Descriptor.Pet != null && unit.Descriptor.Pet.IsInState, 20, "the hire's companion");
                fixtureAdmission.AdmitPlanHire(unit, prior, PlanCeiling(actor.Name), (string)spec["mount"]);
                PlanChosen(unit, spec, 1);
                planBuilds.Add(actor.Name, build);
                PlanBind(actor.Name, unit);
                PlanBind(actor.Name + "Mount", unit.Descriptor.Pet);
                yield return PlanLevel(game, graph, unit, build, spec, (int)spec["level"], record);
                record["sheet"] = PlanSheet(unit, graph);
                record["granted"] = PlanGranted(unit);
            }
        }

        // The hires' own guarded private publication (CavalierHires), around a plan's hiring or retraining.
        private IEnumerator PlanPublished(Game game, CavalierClassGraph graph, JObject into, IEnumerator sequence) =>
            CavalierHires(game, graph, new int[0], into, null, false, null, null, null, () => sequence);

        private Sprint8Build PlanBuild(CavalierClassGraph graph, JObject spec, string name)
        {
            var order = (CavalierOrder)Enum.Parse(typeof(CavalierOrder), (string)spec["order"]);
            var build = new Sprint8Build(logger) { ClassFor = _ => graph.Class, Name = name, Offers = true, AvoidOption = CreateFaultingForeignOption,
                Race = (string)spec["race"] == "halfling" ? graph.HalflingRace : ResourcesLibrary.TryGetBlueprint<BlueprintRace>(CreateHumanRaceGuid),
                Archetype = spec["archetype"] == null ? null : PlanBlueprint<BlueprintArchetype>(spec["archetype"]).AssetGuid };
            build.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[order].AssetGuid;
            build.Choices[(order == CavalierOrder.Paw ? graph.BondPawSelection : graph.BondSelection).AssetGuid] = PlanMountGrant(graph, (string)spec["mount"]).AssetGuid;
            if (spec["tries"] is JArray tries) build.Filled = (controller, record) => PlanTries(controller, graph, tries, order, (string)spec["mount"], record);
            return build;
        }

        // Only this level's declared choices are pinned; every other selection takes the native first legal option, recorded in the level.
        private static void PlanChoices(Sprint8Build build, JObject spec, int level)
        {
            if (level > 1) build.Choices.Clear();
            foreach (var choice in (spec["choices"]?[level.ToString()] as JObject)?.Properties() ?? Enumerable.Empty<JProperty>())
                build.Choices[PlanBlueprint<BlueprintScriptableObject>(choice.Name).AssetGuid] = PlanBlueprint<BlueprintScriptableObject>(choice.Value).AssetGuid;
        }

        private IEnumerator PlanLevel(Game game, CavalierClassGraph graph, UnitEntityData unit, Sprint8Build build, JObject spec, int to, JObject into)
        {
            var pet = unit.Descriptor.Pet;
            var petLevels = new JArray();
            into["petLevels"] = petLevels;
            // For the recovery plans: the companion rank and its experience after each settled level, the measure of a retraining's own (PlanRebuild).
            var ranks = RuntimeRequest.RecoveryRun(request.RunId) ? new JArray() : null;
            if (ranks != null) into["ranks"] = ranks;
            while (true)
            {
                yield return PlanWait(() => ChallengePetSettled(unit, pet, petLevels), 30, "the companion's native level");
                ranks?.Add(PlanRank(unit));
                if (unit.Descriptor.Progression.CharacterLevel >= to) yield break;
                PlanChoices(build, spec, unit.Descriptor.Progression.CharacterLevel + 1);
                if (request.CavalierPlan.Name == "marks-l12")
                    PlanObservedLevel(game, graph, unit, build, into);
                else CommitChallengeFixtureLevel(game, graph, unit, build, new JArray());
                PlanChosen(unit, spec, unit.Descriptor.Progression.CharacterLevel);
                yield return null;
            }
        }

        // A declared choice whose selection this level does not have would otherwise be passed over in silence.
        private static void PlanChosen(UnitEntityData unit, JObject spec, int level)
        {
            foreach (var choice in (spec["choices"]?[level.ToString()] as JObject)?.Properties() ?? Enumerable.Empty<JProperty>())
                if (!unit.Descriptor.Progression.Features.HasFact(PlanBlueprint<BlueprintFeature>(choice.Value)))
                    throw new InvalidOperationException("Level " + level + " did not take the declared " + choice.Value + " in " + choice.Name);
        }

        // The same native builder both under the hire offer and for the later
        // level 13 choice. Keep each entry when a subsequent call fails.
        private void PlanObservedLevel(Game game, CavalierClassGraph graph, UnitEntityData unit, Sprint8Build build, JObject into)
        {
            if (CavalierLevelSessions.CheckObserved != null) throw new InvalidOperationException("Another class observer is active");
            var levels = into["admission"] as JArray;
            if (levels == null) into["admission"] = levels = new JArray();
            var calls = new JArray();
            var initial = unit.Descriptor.Progression.CharacterLevel;
            var row = new JObject { ["actor"] = unit.UniqueId, ["from"] = initial, ["checks"] = calls };
            levels.Add(row);
            var choices = new List<object>();
            bool observed = false, fault = false;
            try
            {
                CavalierLevelSessions.CheckObserved = (action, prior, result) =>
                {
                    try
                    {
                        if (!ReferenceEquals(action.CharacterClass, graph.Class)) return;
                        if (calls.Count >= 128) { fault = true; return; }
                        var index = choices.FindIndex(item => ReferenceEquals(item, action));
                        if (index < 0) { index = choices.Count; choices.Add(action); }
                        var offered = CavalierLevelSessions.Offered;
                        calls.Add(new JObject { ["action"] = index, ["class"] = graph.Class.AssetGuid,
                            ["beforeAdmission"] = prior, ["offered"] = offered, ["admitted"] = result,
                            ["autoLevel"] = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.AutoLevelup.CurrentValue.ToString() });
                        observed |= prior && offered && result;
                    }
                    catch (Exception) { fault = true; }
                };
                CommitChallengeFixtureLevel(game, graph, unit, build, new JArray());
            }
            finally
            {
                CavalierLevelSessions.CheckObserved = null;
                row["committed"] = unit.Descriptor.Progression.GetClassLevel(graph.Class);
                row["fault"] = fault;
            }
            if (fault || !observed) throw new InvalidOperationException("No intact native class admission trace");
        }

        private static JObject PlanSheet(UnitEntityData unit, CavalierClassGraph graph)
        {
            var d = unit.Descriptor;
            return new JObject { ["level"] = d.Progression.CharacterLevel, ["cavalier"] = d.Progression.GetClassLevel(graph.Class), ["race"] = d.Progression.Race?.RaceId.ToString(), ["alignment"] = d.Alignment.Value.ToString(),
                ["archetypes"] = new JArray(d.Progression.Classes.SelectMany(c => c.Archetypes).Select(a => (object)CavalierPlanTrace.Of(a)).ToArray()),
                ["orders"] = new JArray(graph.Orders.Where(o => d.Progression.Features.HasFact(o.Value)).Select(o => (object)o.Key.ToString()).ToArray()),
                ["resources"] = new JArray(d.Resources.PersistantResources.Select(r => (object)(CavalierPlanTrace.Of(r.Blueprint) + ":" + r.Amount)).ToArray()),
                ["stats"] = PlanStats(unit, StatType.BaseAttackBonus, StatType.Strength, StatType.Dexterity, StatType.Charisma, StatType.Initiative, StatType.AC, StatType.HitPoints),
                ["features"] = new JArray(d.Progression.Features.Enumerable.Select(f => (object)(CavalierPlanTrace.Of(f.Blueprint) + ":" + f.GetRank() + (f.Param?.WeaponCategory == null ? "" : ":" + f.Param.WeaponCategory))).ToArray()),
                ["abilities"] = new JArray(d.Abilities.Enumerable.Select(a => (object)CavalierPlanTrace.Of(a.Blueprint)).Concat(
                    d.ActivatableAbilities.Enumerable.Select(a => (object)CavalierPlanTrace.Of(a.Blueprint))).ToArray()) };
        }

        internal static JObject PlanStats(UnitEntityData unit, params StatType[] types)
        {
            var stats = new JObject();
            foreach (var type in types) stats[type.ToString()] = unit.Stats.GetStat(type).ModifiedValue;
            return stats;
        }

        // ---- custody

        // One AI lease over every party member; a unit that leaves (killed, or replaced by a retraining) is dropped after an exact restore.
        private void PlanLease(UnitEntityData[] units)
        {
            fixturePairAi?.Restore(fixturePair);
            FixtureLease(units);
        }

        private UnitEntityData PlanMountOf(UnitEntityData unit)
        {
            var owner = relationship.World.Registry.FindActive(unit);
            return owner == null ? null : ReferenceEquals(owner.Rider, unit) ? owner.Mount : owner.Rider;
        }

        private JObject PlanFootControl(CavalierClassGraph graph, UnitEntityData actor) => new JObject {
            ["id"] = actor.UniqueId, ["blueprint"] = actor.Blueprint.AssetGuid, ["frame"] = Time.frameCount,
            ["cavalier"] = actor.Descriptor.Progression.GetClassLevel(graph.Class),
            ["paired"] = relationship.World.Registry.FindActive(actor) != null
        };

        private bool PlanMounted(UnitEntityData unit) => relationship.World.Registry.FindActive(unit)?.Boundary.State == RelationshipState.Mounted;

        private UnitEntityData PlanMountedRider() => planUnits.Values.FirstOrDefault(unit => PlanMounted(unit) && ReferenceEquals(relationship.World.Registry.FindActive(unit).Rider, unit));

        private bool PlanControlsSettled() => !nativeControls.HasUnsettledRelationshipTransition && nativeControls.PoisonedExecutionContextCount == 0 &&
            !pairedActivationPresentProvider() && !pairedPartnerContextPresentProvider();

        private bool PlanPeace(Game game) => !game.Player.IsInCombat && planUnits.Values.All(unit => !unit.IsInState || !unit.IsInCombat);

        // Nothing of an order is left: no command in a slot or in the native queue, no maintained order of a pair, no reaction still to come.
        private bool PlanIdle() => planUnits.Values.All(unit => !unit.IsInState || PlanQuiet(unit));

        private bool PlanQuiet(UnitEntityData unit) => unit.Commands.Empty && unit.Commands.Queue.Count == 0 && !CavalierOpportunity.Waiting(unit) && !PlanHolds(unit);

        private bool PlanHolds(UnitEntityData unit) => relationship.World.ForActor(unit)?.Combat?.HasStockAttackIntent == true;

        // The receipt of it at the settlement: commands, queued commands, maintained orders and waiting reactions.
        private JArray PlanDrained()
        {
            var live = planUnits.Values.Where(unit => unit.IsInState).ToArray();
            return new JArray(live.Sum(unit => unit.Commands.Raw.Count(command => command != null)), live.Sum(unit => unit.Commands.Queue.Count), live.Count(PlanHolds), live.Count(CavalierOpportunity.Waiting));
        }

        // After the last step: every hostile removed and verified, combat over, every pair dismounted by its own native order, the turn-based
        // preference and the selection as they were.
        private IEnumerator PlanFinish(Game game)
        {
            var finish = new JObject { ["unusedDice"] = planTrace.Unused };
            plan["finish"] = finish;
            foreach (var service in new[] { challengeBystander, fixtureTargets }) if (service?.Target != null) yield return PlanRemove(service, new JObject());
            yield return PlanWait(() => PlanPeace(game) && PlanIdle(), 40, "the end of combat");
            finish["drained"] = PlanDrained();
            for (var rider = PlanMountedRider(); rider != null; rider = PlanMountedRider()) yield return PlanDismount(rider, new JObject());
            yield return PlanWait(PlanControlsSettled, 20, "the settled mounted controls");
            if (fixtureAdmission.CotwComparison)
            {
                yield return PlanWait(RestoreRangerHands, 20, "the Ranger's initial weapon set");
                finish["companions"] = ObserveCotwPets(game);
            }
            if (planMode != null) finish["mode"] = PlanEndMode();
            yield return PlanFrames(10);
            finish["selection"] = PlanReselect();
            finish["peace"] = PlanPeace(game);
            finish["mounted"] = planUnits.Values.Count(PlanMounted);
            finish["marks"] = CavalierChallengeService.Current.Count;
            finish["aiReasserted"] = planAiReasserted;
            finish["controls"] = ChallengeControlCounters();
            finish["f"] = Time.frameCount;
        }

        // The selection the plan found; its own ground, cast and attack orders select the rider alone.
        private bool PlanReselect()
        {
            var manager = SelectionManager.Instance;
            // The native retraining takes the old companion out of the game: nobody can select it again, and the record names it. Anybody else who is
            // gone leaves the selection unrestored: the others are selected again, and planLost keeps who is missing.
            var gone = planSelection.Where(unit => !unit.IsInState).ToArray();
            planLost = gone.Where(unit => planReplaced?.Contains(unit.UniqueId) != true).Select(unit => unit.UniqueId).ToArray();
            if (gone.Length != 0 && plan != null) plan["selectionGone"] = new JArray(gone.Select(unit => unit.UniqueId));
            var back = planSelection.Except(gone).ToArray();
            if (!manager.SelectedUnits.SequenceEqual(back)) manager.MultiSelect(back.Select(unit => unit.View), false);
            return planLost.Length == 0 && manager.SelectedUnits.SequenceEqual(back);
        }

        // The game's texture quality is one engine value: High 0, Medium 1, Low 2 (its own graphics settings set the same). It is never written
        // to the player's settings, and every path out of the plan returns it (PlanRelease).
        private int? planTextures;

        private IEnumerator PlanTextures(int limit, JObject result)
        {
            if (limit < 0 || limit > 2) throw new InvalidOperationException("Texture quality");
            if (planTextures == null) planTextures = QualitySettings.masterTextureLimit;
            result["injected"] = true;
            result["before"] = QualitySettings.masterTextureLimit;
            // Whether any saddle was made yet: its copy of the tack's texture is drawn once, at the quality of that moment.
            result["saddleMade"] = (MountSaddleService.Current?.Brightness ?? 0f) > 0f;
            QualitySettings.masterTextureLimit = limit;
            result["limit"] = QualitySettings.masterTextureLimit;
            return PlanFrames(5);
        }

        private JObject PlanEndMode()
        {
            var row = new JObject();
            try { planAutoEnd?.Dispose(); }
            finally
            {
                row["turnBased"] = planMode.TemporaryValue;
                // Only a turn-based segment holds the native automatic end of a turn.
                row["autoEndRestored"] = planAutoEnd == null ? !planMode.TemporaryValue : planAutoEnd.Restored && planAutoEnd.MatchesOriginal;
                planAutoEnd = null;
                var mode = planMode;
                planMode = null;
                row["modeRestored"] = TurnModeRestored(mode);
            }
            return row;
        }

        private JObject PlanStopped()
        {
            var game = Game.Instance;
            var turn = game.TurnBasedCombatController.CurrentTurn;
            var live = planUnits.Values.Where(unit => unit.IsInState).ToArray();
            var rider = PlanMountedRider();
            return new JObject { ["f"] = planTrace.Frame, ["seconds"] = elapsedSeconds, ["paused"] = game.IsPaused, ["mode"] = game.CurrentMode.ToString(), ["combat"] = game.Player.IsInCombat,
                ["turnBased"] = CombatController.IsInTurnBasedCombat(), ["turn"] = turn == null ? null : new JArray(PlanName(turn.Unit), turn.Status.ToString()),
                ["lane"] = planHome == null ? null : new JArray(StrikeXYZ(planHome.Value), StrikeXYZ(planLaneEnd)), ["units"] = PlanStates(live),
                ["commands"] = new JArray(live.SelectMany(unit => unit.Commands.Raw.Concat(unit.Commands.Queue).Where(command => command != null).Select(command => (object)new JArray(PlanName(unit), command.GetType().Name,
                    PlanName(command.TargetUnit), command.IsStarted, command.IsActed, command.IsFinished, command.Result.ToString()))).ToArray()),
                ["walks"] = new JArray(live.SelectMany(unit => unit.Commands.Raw.Where(command => command != null && !command.IsFinished).Select(command => (object)PlanOpenOrder(unit, command))).ToArray()),
                ["pair"] = rider == null ? null : relationship.World.ForActor(rider).Combat.LastStockAttackObservation };
        }

        // On its own: only a plan that changed the setting touches the engine's call, which exists in the game alone.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private void PlanTexturesBack()
        {
            var original = planTextures.Value;
            planTextures = null;
            QualitySettings.masterTextureLimit = original;
            plan["textures"] = new JObject { ["original"] = original, ["restored"] = QualitySettings.masterTextureLimit == original };
        }

        // A fault in one order's row costs that row, never the rest of the record.
        private JObject PlanOpenOrder(UnitEntityData unit, UnitCommand command)
        {
            try { return PlanWalk(unit, command); }
            catch (Exception error) { return new JObject { ["command"] = command.GetType().Name, ["fault"] = error.GetType().Name + ": " + error.Message }; }
        }

        // Why an open order has not reached its target: how near it has to come, what the unit's feet follow, and who stands around it.
        private JObject PlanWalk(UnitEntityData unit, UnitCommand command)
        {
            var feet = PlanFeet(unit);
            var agent = feet.View?.AgentASP;
            if (agent == null) return new JObject { ["unit"] = PlanName(unit), ["command"] = command.GetType().Name, ["feet"] = false };
            var goal = command.ApproachPoint;
            return new JObject { ["unit"] = PlanName(unit), ["command"] = command.GetType().Name, ["to"] = StrikeXYZ(goal), ["distance"] = Kingmaker.Utility.GeometryUtils.MechanicsDistance(goal, unit.Position),
                ["feetAt"] = StrikeXYZ(feet.Position), ["radius"] = command.ApproachRadius, ["maxRadius"] = command.MaxApproachRadius, ["needLoS"] = command.NeedLoS, ["sight"] = Kingmaker.Designers.GameHelper.CheckLOS(unit.Position, goal),
                ["near"] = command.IsUnitEnoughClose, ["joined"] = PlanJoined(feet.Position, goal), ["moving"] = agent.IsReallyMoving, ["wants"] = agent.WantsToMove,
                ["path"] = new JArray((agent.Path?.vectorPath ?? new List<Vector3>()).Select(point => (object)StrikeXYZ(point)).ToArray()),
                ["around"] = new JArray(Game.Instance.State.Units.Where(other => other != unit && other.IsInGame && other.View != null && BannerDistance(other.Position, unit.Position) <= 6f)
                    .Select(other => (object)new JArray(PlanName(other), other.Blueprint.name, StrikeXYZ(other.Position), other.View.Corpulence, other.Descriptor.State.LifeState.ToString())).ToArray()) };
        }

        // On every path out of the steps: the dice patch and the observers go, the turn-based preference returns.
        private void PlanRelease()
        {
            // The first failure has to say enough to change the experiment: what every unit was doing when its step stopped.
            var last = (plan["steps"] as JArray)?.LastOrDefault();
            if (last != null && last["done"] == null || plan["finish"] == null) { try { (last ?? plan)["stopped"] = PlanStopped(); } catch (Exception error) { (last ?? plan)["stopped"] = error.GetType().Name + ": " + error.Message; } }
            // Leaving turn-based combat lets the time run: a stopped run keeps its mode until SettlePlan may return it.
            // Each of the three is put back whatever became of the ones before it.
            try { if (planMode != null) { if (PlayMayGoOn()) plan["abortedMode"] = PlanEndMode(); else plan["modeHeld"] = true; } }
            finally
            {
                try { if (planTextures != null) PlanTexturesBack(); }
                finally
                {
                    try { PlanRecoveryBack(); }
                    finally
                    {
                        planTrace.Dispose();
                        plan["diceReleased"] = planTrace.DiceReleased;
                    }
                }
            }
        }

        // The fixture's cleanup after an early end: combat over, each pair dismounted, the selection returned. True when nothing of the plan
        // remains.
        private bool SettlePlan()
        {
            if (fixtureAdmission?.Plan != true || planSelection == null) return true;
            plan["stopHeld"] = !PlayMayGoOn();
            if ((bool)plan["stopHeld"] || !ReleaseBuilder()) return false;
            if (planMode != null) plan["abortedMode"] = PlanEndMode();
            if (!PlanPeace(Game.Instance) || !PlanIdle()) return false;
            var rider = PlanMountedRider();
            if (rider == null && PlanControlsSettled()) plan["drained"] = PlanDrained();
            if (rider == null) return PlanControlsSettled() && (bool)(plan["reselected"] = PlanReselect());
            if (planDismounting || !nativeControls.Evaluate(NativeMountedControlKind.Dismount, rider).IsEnabled) return false;
            planDismounting = true;
            Sprint5Fixture.Click(nativeControls, rider, nativeControls.DismountAbility, rider);
            return false;
        }
    }
}
