using System;
using System.Collections;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Utility;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        private bool overlapPrepared;
        private Chunk7NativeProgressionUi overlapRetrain;
        private bool overlapCancellationStarted;
        private Kingmaker.UI.LevelUp.CharacterBuildController overlapBuilder;
        private Kingmaker.UnitLogic.Class.LevelUp.LevelUpController overlapController;
        private UnitDescriptor overlapDescriptor;

        private bool OwnsOverlapBuilder()
        {
            return overlapBuilder != null && overlapController != null && overlapDescriptor != null &&
                ReferenceEquals(Game.Instance.UI.CharacterBuildController, overlapBuilder) &&
                ReferenceEquals(overlapBuilder.LevelUpController, overlapController) &&
                ReferenceEquals(overlapBuilder.Unit, overlapDescriptor) &&
                ReferenceEquals(overlapController.Unit, overlapDescriptor);
        }

        private void AssertOverlapBuilder()
        {
            fixtureAdmission.AssertLive();
            if (!OwnsOverlapBuilder() || overlapRetrain.RespecProbe.InSynchronousCallback ||
                CavalierDialogShown() || LoadingProcess.Instance.IsLoadingInProcess || NativePersistenceIsolation.HasPendingWrites)
                throw new InvalidOperationException("Retrain builder custody lost");
        }
        private readonly JObject overlap = new JObject();

        private static bool BuilderBusy() => CavalierDialogShown() || LoadingProcess.Instance.IsLoadingInProcess || NativePersistenceIsolation.HasPendingWrites;

        // The native builder a hire or a plan's retraining has open, until its own commit closed it. Cancelling a level stops its preview
        // only; the window that owns it clears it in OnHide. So an early end cancels the level once, closes the window, and keeps its claim
        // until both are gone. A builder that replaced it is never cancelled or closed, and nothing is settled while one is open. A window held
        // without a level is one that the run is about to open, or that its last commit closed.
        private Kingmaker.UI.LevelUp.CharacterBuildController heldUi;
        private Kingmaker.UnitLogic.Class.LevelUp.LevelUpController heldLevel;
        private UnitDescriptor heldUnit;
        private bool heldCancelled;

        private void HoldBuilder(Kingmaker.UI.LevelUp.CharacterBuildController ui, Kingmaker.UnitLogic.Class.LevelUp.LevelUpController level, UnitDescriptor unit)
        {
            heldUi = ui;
            heldLevel = level;
            heldUnit = unit;
            heldCancelled = false;
        }

        private bool HoldsBuilder() => heldLevel != null && ReferenceEquals(Game.Instance.UI.CharacterBuildController, heldUi) && ReferenceEquals(heldUi.LevelUpController, heldLevel) &&
            ReferenceEquals(heldUi.Unit, heldUnit) && ReferenceEquals(heldLevel.Unit, heldUnit);

        private bool ReleaseBuilder()
        {
            if (heldLevel == null && (object)heldUi == null) return true;
            if (!PlayMayGoOn() || BuilderBusy()) return false;
            if (HoldsBuilder())
            {
                if (!heldCancelled)
                {
                    heldCancelled = true;
                    heldLevel.Cancel();
                }
                if (HoldsBuilder()) heldUi.Show(false);
            }
            var ui = Game.Instance.UI.CharacterBuildController;
            if (ui.LevelUpController != null || ui.IsShow) return false;
            // Another window in its place says nothing of the one that is held. One that went with its screen is not open, whatever its fields still say.
            if (heldUi != null && (heldUi.LevelUpController != null || heldUi.IsShow)) return false;
            // Nor of the one under which the class was withdrawn.
            if (!CavalierLevelSessions.RenewOwedRows()) return false;
            HoldBuilder(null, null, null);
            return true;
        }

        // A level window is open that is not the one the run holds: whoever opened it keeps it as it is, its list of classes too.
        private bool ForeignBuilder()
        {
            var ui = Game.Instance?.UI?.CharacterBuildController;
            return (object)heldUi != null && (object)ui != null && (ui.LevelUpController != null || ui.IsShow) && !HoldsBuilder();
        }

        // Both kinds of companion use the same native one-level hire. Commit can
        // dispatch callbacks. Never mutate a replacement, even for the same unit.
        private IEnumerator CommitFixtureHire(Game game, Sprint8Build build)
        {
            fixtureAdmission.AssertLive();
            var ui = game.UI.CharacterBuildController;
            if (ui == null || ui.LevelUpController != null || CavalierDialogShown() || game.Player.IsInCombat)
                throw new InvalidOperationException("Hire busy");
            build.StartHire();
            var controller = ui.LevelUpController;
            var descriptor = build.Hired;
            HoldBuilder(ui, controller, descriptor);
            var committed = false;
            bool OwnsHire() => controller != null && descriptor != null &&
                ReferenceEquals(ui, game.UI.CharacterBuildController) && ReferenceEquals(controller, ui.LevelUpController) &&
                ReferenceEquals(descriptor, build.Hired) && ReferenceEquals(ui.Unit, descriptor) &&
                ReferenceEquals(controller.Unit, descriptor);
            void RequireHire()
            {
                fixtureAdmission.AssertLive();
                if (!OwnsHire() || CavalierDialogShown() || game.Player.IsInCombat)
                    throw new InvalidOperationException("Companion builder replaced");
            }
            try
            {
                RequireHire();
                yield return null;
                RequireHire();
                if (build.CommitBuilderLevel(RequireHire) || build.Levels.Count != 1 ||
                    !ReferenceEquals(build.Hired,descriptor) || descriptor.Progression.CharacterLevel != 1)
                    throw new InvalidOperationException("Expected one L1 commitment");
                committed = true;
            }
            finally { if (committed) HoldBuilder(null, null, null); else ReleaseBuilder(); }
        }

        private IEnumerator PrepareDemandingSecondPair(Game game, CavalierClassGraph graph)
        {
            fixtureAdmission.AssertLive();
            var service = CavalierClass;
            var a = fixtureAdmission.Rider;
            var roster = game.Player.PartyCharacters.Select(u => u.Value).ToArray();
            var human = ResourcesLibrary.TryGetBlueprint<BlueprintRace>(CreateHumanRaceGuid);
            if (service.PrivatelyPublished || human == null || human.RaceId != Kingmaker.Blueprints.Race.Human ||
                game.Player.IsInCombat || a.IsInCombat || game.UI.CharacterBuildController.LevelUpController != null)
                throw new InvalidOperationException("Second hire needs idle private field");
            var build = new Sprint8Build(logger) { Race = human, ClassFor = level => graph.Class,
                Name = "KMC Challenge Ally", AvoidOption = CreateFaultingForeignOption };
            build.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[CavalierOrder.Sword].AssetGuid;
            build.Choices[graph.BondSelection.AssetGuid] = graph.BondHorse.AssetGuid;
            var classes = BlueprintRoot.Instance.Progression;
            var original = classes.CharacterClasses.ToArray();
            if (original.Contains(graph.Class)) throw new InvalidOperationException("Class visible before hire");
            var auto = SettingsRoot.Instance.AutoLevelup.CurrentValue;
            var authorization = OpenGuardedAuthorization(request.EvidenceRoot, request.RunId, request.TransactionToken);
            if (authorization == null) throw new InvalidOperationException("Missing private hire authority");
            fixtureEvidence["overlap"] = overlap;
            overlap["hireLevels"] = build.Levels;
            try
            {
                if (!service.PublishPrivately(out var error, () => LockStillHeld(request.EvidenceRoot) && LaunchPhaseHeld(request.EvidenceRoot)) ||
                    !CavalierPublicSteps.InPlace(classes.CharacterClasses, original, graph.Class))
                    throw new InvalidOperationException("Guarded second-hire publication failed: " + error);
                overlap["publishedExact"] = true;
                SettingsRoot.Instance.AutoLevelup.CurrentValue = AutolevelupState.Off;
                var hire = CommitFixtureHire(game, build);
                try { while (hire.MoveNext()) yield return null; }
                finally { (hire as IDisposable)?.Dispose(); }
            }
            finally
            {
                try { SettingsRoot.Instance.AutoLevelup.CurrentValue = auto; }
                finally
                {
                    var withdrawn = WithdrawCreatePublication(service);
                    if (withdrawn) authorization.Dispose(); else cavalierHeldAuthorization = authorization;
                    overlap["withdrawnExact"] = withdrawn && classes.CharacterClasses.SequenceEqual(original);
                    overlap["autoLevelRestored"] = SettingsRoot.Instance.AutoLevelup.CurrentValue == auto;
                    if (!(bool)overlap["withdrawnExact"] || !(bool)overlap["autoLevelRestored"])
                        throw new InvalidOperationException("Hire visibility or auto-level leak");
                }
            }
            // CommitOwnLevel also appends to the builder history. Freeze the CharGen receipt
            // before the subsequent eleven LevelUp entries are added to the same builder.
            overlap["hireLevels"] = build.Levels.DeepClone();
            var b = build.Hired.Unit;
            Sprint8Build.BringToField(b, game.Player.MainCharacter.Value.Position);
            while (b.Descriptor.Pet == null || !b.Descriptor.Pet.IsInState) yield return null;
            fixtureAdmission.BindSecondPair(build, roster);
            var pet = fixtureAdmission.SecondHorse;
            var levels = new JArray();
            var petLevels = new JArray();
            overlap["b"] = b.UniqueId; overlap["bHorse"] = pet.UniqueId;
            overlap["bLevels"] = levels; overlap["bHorseLevels"] = petLevels;
            overlap["bAtHire"] = Sprint8Facts.Owner(horseCompanion, b.Descriptor);
            while (true)
            {
                if (!ChallengePetSettled(b, pet, petLevels)) { yield return null; continue; }
                if (b.Descriptor.Progression.CharacterLevel == 12) break;
                CommitChallengeFixtureLevel(game, graph, b, build, levels);
                fixtureStepStarted = elapsedSeconds;
                yield return null;
            }
            if (!b.Descriptor.Progression.Features.HasFact(graph.DemandingChallenge) ||
                !b.Descriptor.Progression.Features.HasFact(graph.Orders[CavalierOrder.Sword]))
                throw new InvalidOperationException("Missing L12 hire grants");
            if (b.Descriptor.Resources.GetResourceAmount(graph.ChallengeResource) < 4)
                Kingmaker.Controllers.Rest.RestController.ApplyRest(b.Descriptor);
            overlap["bBeforeCombat"] = ObserveChallenge(b.Descriptor, graph);
            if ((int)overlap["bBeforeCombat"]["resourceLeft"] != 4) throw new InvalidOperationException("Second native daily pool did not settle.");
            overlapPrepared = true;
        }

        private IEnumerator ChallengeOverlap(CavalierClassGraph graph)
        {
            fixtureAdmission.AssertSecondPair();
            var a = fixtureAdmission.Rider; var b = fixtureAdmission.SecondRider;
            var pet = fixtureAdmission.Horse; var main = Game.Instance.Player.MainCharacter.Value;
            var target = fixtureTargets.Target;
            var sources = new[] { a, b };
            overlap["attacks"] = challengeAttacks;

            IEnumerator Run(string name, UnitEntityData actor, int damage, int armor, bool bothThreaten, bool removedA, bool ranged = false)
            {
                fixtureAdmission.AssertSecondPair();
                var action = ChallengeWeaponCase(name, actor, target, graph, damage, armor, false, sources, ranged);
                try { while (action.MoveNext()) yield return null; }
                finally { (action as IDisposable)?.Dispose(); }
                var roll = challengeAttacks.Last["rolls"][0];
                var states = roll["sourceThreat"] as JArray;
                if (states?.Count != 2) throw new InvalidOperationException("Missing one or both AC sources");
                for (var j = 0; j < 2; j++)
                {
                    var state = states[j];
                    if ((string)state["id"] != sources[j].UniqueId || (int)state["level"] != 12 || !(bool)state["demanding"] ||
                        !(bool)state["capabilityKnown"] || !(bool)state["canAttack"] || !(bool)state["conscious"] || !(bool)state["enemy"] ||
                        (bool)state["engaged"] != (j == 0 || bothThreaten) ||
                        (string)state["markedTarget"] != (j == 0 && removedA ? (string)overlap["other"]["id"] : target.UniqueId))
                        throw new InvalidOperationException("Threat or mark mismatch for " + name);
                }
                if (armor == 0) yield break;
                var mod = roll["acBonuses"][0];
                var caster = (string)mod["caster"];
                if ((string)mod["source"] != graph.ChallengeMark.AssetGuid || caster == actor.UniqueId ||
                    !(caster == a.UniqueId && !removedA || caster == b.UniqueId && bothThreaten))
                    throw new InvalidOperationException("Ineligible penalty source for " + name);
            }

            var secondCast = ChallengeSecondCast(b, target, graph, overlap, 4, 1);
            try { while (secondCast.MoveNext()) yield return null; }
            finally { (secondCast as IDisposable)?.Dispose(); }
            var ledger = CavalierChallengeService.Current;
            var markA = ledger.SourceOf(a.UniqueId) as Buff;
            var markB = ledger.SourceOf(b.UniqueId) as Buff;
            if (markA == null || markB == null || ReferenceEquals(markA, markB) ||
                !ReferenceEquals(markA.Owner.Unit, target) || !ReferenceEquals(markB.Owner.Unit, target) ||
                !ReferenceEquals(markA.MaybeContext?.MaybeCaster, a) || !ReferenceEquals(markB.MaybeContext?.MaybeCaster, b))
                throw new InvalidOperationException("Need distinct casters on one foe");
            overlap["marks"] = new JObject { ["aBuff"] = RuntimeHelpers.GetHashCode(markA), ["bBuff"] = RuntimeHelpers.GetHashCode(markB),
                ["a"] = a.UniqueId, ["b"] = b.UniqueId, ["target"] = target.UniqueId, ["count"] = ledger.Count };
            var originalSet = b.Body.CurrentHandEquipmentSetIndex;
            var originalWeapon = b.GetFirstWeapon();
            using (var equipment = new Phase3dRangedWeaponLease(b))
            {
                equipment.AcquireCompatibleRanged();
                while (!equipment.IsReady || GameHandsPending(b) || b.CombatState.IsEngage(target)) yield return null;
                foreach (var action in new[] { Run("a-alone-own", a, 12, 0, false, false),
                    Run("a-alone-b-ranged", b, 0, -2, false, false, true), Run("a-alone-pet", pet, 0, -2, false, false),
                    Run("a-alone-ordinary", main, 0, -2, false, false) })
                {
                    try { while (action.MoveNext()) yield return null; }
                    finally { (action as IDisposable)?.Dispose(); }
                }
            }
            while (GameHandsPending(b)) yield return null;
            overlap["bEquipmentRestored"] = originalSet == b.Body.CurrentHandEquipmentSetIndex && ReferenceEquals(originalWeapon, b.GetFirstWeapon());
            if (!(bool)overlap["bEquipmentRestored"]) throw new InvalidOperationException("Second source weapon did not restore.");
            foreach (var action in new[] { Run("both-b", b, 12, -2, true, false), Run("both-a", a, 12, -2, true, false),
                Run("both-ordinary", main, 0, -2, true, false) })
            {
                try { while (action.MoveNext()) yield return null; }
                finally { (action as IDisposable)?.Dispose(); }
            }

            // Exercise the native buff's removal callback on A's exact instance. B must keep the same
            // buff, penalty and spent pool, and A must be able to pay for a separate target.
            markA.Remove();
            while (target.Descriptor.Buffs.Enumerable.Contains(markA) || ledger.SourceOf(a.UniqueId) != null) yield return null;
            overlap["remainingBuff"] = ReferenceEquals(ledger.SourceOf(b.UniqueId), markB) ? RuntimeHelpers.GetHashCode(markB) : (int?)null;
            if (ledger.Count != 1 || !ReferenceEquals(ledger.SourceOf(b.UniqueId), markB)) throw new InvalidOperationException("Removing A's mark changed B's.");
            challengeBystander = new DiagnosticCombatTargetService(logger, true);
            var other = challengeBystander.SpawnForCavalier(fixtureAdmission, ChallengeTargetPoint(a, target), true);
            overlap["other"] = new JObject { ["id"] = other.UniqueId, ["group"] = challengeBystander.CreatedRuntimeGroupId,
                ["noLoot"] = challengeBystander.TargetHasNoLoot, ["noXp"] = challengeBystander.NoExperienceReward,
                ["durability"] = challengeBystander.TargetDurabilityLeaseAmount };
            while (!challengeBystander.PrepareForPlayerClick(other)) yield return null;
            if (!challengeBystander.QueueBidirectionalCombatMemory(a, other)) throw new InvalidOperationException("New foe memory failed");
            var separate = new JObject();
            overlap["separate"] = separate;
            var newCast = ChallengeSecondCast(a, other, graph, separate, 3, 1);
            try { while (newCast.MoveNext()) yield return null; }
            finally { (newCast as IDisposable)?.Dispose(); }
            separate["aTarget"] = CavalierChallengeService.LiveMarkOf(a, graph.ChallengeMark)?.UniqueId;
            separate["bTarget"] = CavalierChallengeService.LiveMarkOf(b, graph.ChallengeMark)?.UniqueId;
            if ((string)separate["aTarget"] != other.UniqueId || (string)separate["bTarget"] != target.UniqueId || !ReferenceEquals(ledger.SourceOf(b.UniqueId), markB))
                throw new InvalidOperationException("Marks lost independence");
            foreach (var action in new[] { Run("b-remains-own", b, 12, 0, true, true),
                Run("b-remains-a", a, 0, -2, true, true), Run("b-remains-pet", pet, 0, -2, true, true) })
            {
                try { while (action.MoveNext()) yield return null; }
                finally { (action as IDisposable)?.Dispose(); }
            }
            while (!challengeBystander.DestroyAndVerify()) yield return null;
            overlap["otherRemoved"] = true;
        }

        private static bool GameHandsPending(UnitEntityData actor) => Game.Instance.HandsEquipmentController.IsUpdateScheduledFor(actor);

        // The selector and builder are separate native UI lifetimes. Drain only the original
        // actor or the vacuum preview that the paid native callback actually handed to the builder.
        private bool ReleaseOverlapRetrain(bool abort = false)
        {
            if (overlapRetrain == null) return true;
            if (BuilderBusy()) return false;
            var probe = overlapRetrain.RespecProbe;
            var builder = Game.Instance.UI.CharacterBuildController;
            if (!ReferenceEquals(builder, overlapBuilder)) return false;
            if (builder.LevelUpController != null)
            {
                var controller = builder.LevelUpController;
                var unit = builder.Unit;
                if (!abort || overlapCancellationStarted || !OwnsOverlapBuilder() || probe == null || probe.InSynchronousCallback ||
                    !ReferenceEquals(unit.Unit, probe.Original) && !ReferenceEquals(unit.Unit, probe.Preview)) return false;
                AssertOverlapBuilder();
                overlapCancellationStarted = true;
                controller.Cancel();
                // Cancel stops the level controller. The owning native window clears it in OnHide.
                if (OwnsOverlapBuilder())
                {
                    AssertOverlapBuilder();
                    builder.Show(false);
                }
                return false;
            }
            if (!overlapRetrain.DrainUi()) return false;
            overlapRetrain.Dispose();
            overlapRetrain = null;
            overlapBuilder = null;
            overlapController = null;
            overlapDescriptor = null;
            return true;
        }

        private IEnumerator RespecDemandingSecond(Game game, CavalierClassGraph graph)
        {
            var a = fixtureAdmission.Rider; var b = fixtureAdmission.SecondRider; var oldPet = fixtureAdmission.SecondHorse;
            fixtureAdmission.AssertSecondPair();
            if (!fixtureSettled || !game.Player.Difficulty.RespecAllowed || game.Player.GetRespecCost() < 0 ||
                game.Player.Money < game.Player.GetRespecCost() || game.Player.IsInCombat || b.IsInCombat || a.IsInCombat ||
                game.UI.CharacterBuildController.LevelUpController != null || CavalierChallengeService.Current.Count != 0)
                throw new InvalidOperationException("Trainer entry invalid");
            var priorA = ObserveChallenge(a.Descriptor, graph);
            var priorB = ObserveChallenge(b.Descriptor, graph);
            if ((int)priorA["resourceLeft"] != 2 || (int)priorB["resourceLeft"] != 3) throw new InvalidOperationException("The two spent pools changed at combat exit.");
            var build = new Sprint8Build(logger) { Race = b.Descriptor.Progression.Race, Name = b.CharacterName,
                ClassFor = level => graph.Fighter, AvoidOption = CreateFaultingForeignOption };
            var record = new JObject { ["b"] = b.UniqueId, ["previousPet"] = oldPet.UniqueId, ["beforeA"] = priorA,
                ["beforeB"] = priorB, ["respecsBefore"] = game.Player.RespecsUsed, ["cost"] = game.Player.GetRespecCost(), ["moneyBefore"] = game.Player.Money, ["levels"] = build.Levels };
            overlap["respec"] = record;
            var auto = SettingsRoot.Instance.AutoLevelup.CurrentValue;
            try
            {
                SettingsRoot.Instance.AutoLevelup.CurrentValue = AutolevelupState.Off;
                overlapBuilder = game.UI.CharacterBuildController;
                overlapRetrain = new Chunk7NativeProgressionUi(b, fixtureAdmission.AssertLive,
                    () => LoadingProcess.Instance.IsLoadingInProcess || NativePersistenceIsolation.HasPendingWrites);
                overlapRetrain.Start(true, request.RunId == "cav02-demanding-overlap-04");
                while (!overlapRetrain.Tick()) yield return null;
                var builder = game.UI.CharacterBuildController;
                var probe = overlapRetrain.RespecProbe;
                probe.RequireExactPreview(builder);
                if (!ReferenceEquals(overlapBuilder, builder)) throw new InvalidOperationException("Selector replaced the native builder.");
                overlapController = builder.LevelUpController;
                overlapDescriptor = builder.Unit;
                record["previewFrame"] = UnityEngine.Time.frameCount;
                // Cross the selector's callback boundary before filling the first native level.
                yield return null;
                probe.RequireExactPreview(game.UI.CharacterBuildController);
                AssertOverlapBuilder();
                if (!Kingmaker.PubSubSystem.EventBus.IsGloballySubscribed(builder))
                    throw new InvalidOperationException("Preview or subscription changed");
                record["commitFrame"] = UnityEngine.Time.frameCount;
                build.Hired = b.Descriptor;
                while (true)
                {
                    if (overlapController.State.NextLevel != build.Levels.Count + 1 || build.Levels.Count >= 12)
                        throw new InvalidOperationException("Unexpected next native Fighter level.");
                    var more = build.CommitBuilderLevel(AssertOverlapBuilder);
                    if (build.Levels.Count == 1)
                    {
                        record["firstCommit"] = new JObject {
                            ["frame"] = UnityEngine.Time.frameCount, ["more"] = more,
                            ["subscribed"] = Kingmaker.PubSubSystem.EventBus.IsGloballySubscribed(builder),
                            ["original"] = ReferenceEquals(builder.Unit?.Unit, b),
                            ["preview"] = ReferenceEquals(builder.Unit?.Unit, probe.Preview),
                            ["level"] = b.Descriptor.Progression.CharacterLevel,
                            ["uses"] = game.Player.RespecsUsed, ["money"] = game.Player.Money,
                            ["native"] = probe.Capture()
                        };
                    }
                    if (build.Levels.Count > 12 || !probe.TryRequireNativeRebind(game.UI.CharacterBuildController))
                        throw new InvalidOperationException("Rebind unverified at commit " + build.Levels.Count + ".");
                    if (!more) break;
                    // Only the synchronous successor of the verified commit may own the next level.
                    if (!ReferenceEquals(game.UI.CharacterBuildController, overlapBuilder) ||
                        !ReferenceEquals(builder.Unit, b.Descriptor) || builder.LevelUpController == null ||
                        ReferenceEquals(builder.LevelUpController, overlapController) ||
                        !ReferenceEquals(builder.LevelUpController.Unit, b.Descriptor) ||
                        builder.LevelUpController.State.NextLevel != build.Levels.Count + 1)
                        throw new InvalidOperationException("Wrong retrain successor");
                    overlapDescriptor = b.Descriptor;
                    overlapController = builder.LevelUpController;
                    fixtureStepStarted = elapsedSeconds;
                    yield return null;
                }
                record["native"] = overlapRetrain.Capture();
                while (!ReleaseOverlapRetrain()) yield return null;
            }
            finally
            {
                SettingsRoot.Instance.AutoLevelup.CurrentValue = auto;
                // A failed observer cannot prove a successful retrain. Retain its own boundaries and errors.
                if (overlapRetrain != null && record["native"] == null)
                    record["incompleteNative"] = overlapRetrain.Capture();
            }
            while (b.Descriptor.Pet != null || ReferenceEquals(oldPet.Descriptor.Master.Value, b) && oldPet.IsInGame && !oldPet.Destroyed) yield return null;
            record["afterA"] = ObserveChallenge(a.Descriptor, graph);
            record["afterB"] = ObserveChallenge(b.Descriptor, graph);
            record["respecsAfter"] = game.Player.RespecsUsed;
            record["fighterLevel"] = b.Descriptor.Progression.GetClassLevel(graph.Fighter);
            record["cavalierLevel"] = b.Descriptor.Progression.GetClassLevel(graph.Class);
            record["resourceOwned"] = b.Descriptor.Resources.ContainsResource(graph.ChallengeResource);
            record["demanding"] = b.Descriptor.Progression.Features.HasFact(graph.DemandingChallenge);
            record["hasPet"] = b.Descriptor.Pet != null; record["moneyAfter"] = game.Player.Money;
            if ((int)record["fighterLevel"] != 12 || (int)record["cavalierLevel"] != 0 || (bool)record["resourceOwned"] ||
                (bool)record["demanding"] || (bool)record["afterB"]["feature"] || (int)record["afterB"]["abilities"] != 0 ||
                (int)record["afterA"]["resourceLeft"] != 4 || (int)record["afterA"]["resourceMax"] != 4 ||
                (int)record["afterA"]["marks"] != 0 || !a.Descriptor.Progression.Features.HasFact(graph.DemandingChallenge)) throw new InvalidOperationException("B grant removal mismatch");
            // Fighter 1 at total level 13 must not grant the use for Cavalier 13.
            fixtureAdmission.AssertLive();
            var unit = a.Descriptor;
            var beforeXp = unit.Progression.Experience;
            var th = BlueprintRoot.Instance.Progression.XPTable.GetBonus(13);
            if (game.Player.ExperienceRatePercent != 100 || beforeXp >= th) throw new InvalidOperationException("The multiclass XP threshold differs.");
            unit.Progression.GainExperience(th - beforeXp, false);
            if (unit.Progression.Experience != th) throw new InvalidOperationException("Multiclass XP mismatch");
            var multiclass = new Sprint8Build(logger) { Race = unit.Progression.Race, Name = a.CharacterName,
                ClassFor = level => graph.Fighter, AvoidOption = CreateFaultingForeignOption };
            var step = multiclass.CommitOwnLevel(unit);
            record["multiclass"] = new JObject { ["rider"] = a.UniqueId, ["xpBefore"] = beforeXp, ["threshold"] = th, ["xpAfter"] = unit.Progression.Experience,
                ["builder"] = step, ["level"] = unit.Progression.CharacterLevel, ["cavalierLevel"] = unit.Progression.GetClassLevel(graph.Class),
                ["fighterLevel"] = unit.Progression.GetClassLevel(graph.Fighter), ["challenge"] = ObserveChallenge(unit, graph) };
            if (unit.Progression.CharacterLevel != 13 || unit.Progression.GetClassLevel(graph.Class) != 12 ||
                unit.Progression.GetClassLevel(graph.Fighter) != 1 || graph.ChallengeResource.GetMaxAmount(unit) != 4 || !ReferenceEquals(unit.Pet, fixtureAdmission.Horse))
                throw new InvalidOperationException("Multiclass changed bond or uses");
        }
    }
}
