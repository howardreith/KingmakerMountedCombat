using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UI;
using Kingmaker.UnitLogic;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Observation only after one exact native cold load. This scenario never
    // issues a save, native action, choice, level, purchase, or resource write.
    internal sealed class Chunk7BootstrapInventoryScenario : IDisposable
    {
        internal const string EvidenceFileName = "chunk7-bootstrap-inventory-evidence.json";
        internal const string EvidenceKind = "chunk7-bootstrap-inventory-evidence";
        internal const string PendingFileName = "chunk7-bootstrap-inventory-cleanup-pending.json";
        internal const string PendingKind = "chunk7-bootstrap-inventory-cleanup-pending";
        private readonly RuntimeRequest request;
        private readonly Chunk7BootstrapInventorySelection selection;
        private readonly RuntimeSaveAuthorization authorization;
        private readonly PersistenceSaveAuthorization authority;
        private readonly MountedWorldService world;
        private readonly MountedPersistenceService persistence;
        private readonly NativeMountedControlService controls;
        private readonly Game game;
        private readonly SaveManager manager;
        private readonly Player menuPlayer;
        private readonly int generation;
        private readonly string root;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly JObject evidence = new JObject();
        private readonly List<string> errors = new List<string>();
        private readonly List<RuntimeSubscenarioResult> results = new List<RuntimeSubscenarioResult>();
        private NativeArchiveRestorationProbe restoration;
        private Chunk7BootstrapInventoryProbe probe;
        private string sourcePath, archivePath, expectedMainId;
        private long sourceLength, sourceTicks, archiveLength, archiveTicks;
        private JObject sourceWorld;
        private UnitEntityData[] actors;
        private object nativePlayer, state, areaState, mainState, area, mainActor;
        private object[] descriptors, views;
        private bool begun, admitted, cleanup, completed, settled, disposed, pending, sourcePinned;
        private double cleanupStart;
        internal bool IsCompleted => completed;
        internal IReadOnlyList<string> Errors => errors;
        internal IReadOnlyList<RuntimeSubscenarioResult> Results => results;
        internal static bool SupportsScenario(string value) => value == Chunk7BootstrapInventorySelection.Scenario;

        internal Chunk7BootstrapInventoryScenario(RuntimeRequest request, RuntimeSaveAuthorization authorization,
            PersistenceSaveAuthorization authority, GameMountedRelationshipService relationship,
            NativeMountedControlService controls, MountedPersistenceService persistence)
        {
            if (request?.BootstrapInventory == null || request.Validate().Count != 0)
                throw new ArgumentException("An exact closed bootstrap cold-inventory request is required.");
            this.request = request; selection = request.BootstrapInventory;
            this.authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
            this.authority = authority ?? throw new ArgumentNullException(nameof(authority));
            world = relationship?.World ?? throw new ArgumentNullException(nameof(relationship));
            this.controls = controls ?? throw new ArgumentNullException(nameof(controls));
            this.persistence = persistence ?? throw new ArgumentNullException(nameof(persistence));
            game = Game.Instance ?? throw new InvalidOperationException("Pre-load Game is unavailable.");
            manager = game.SaveManager; menuPlayer = game.Player; generation = authorization.AuthorityGeneration;
            root = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(request.EvidenceRoot)), "runtime-staging",
                "persistence-" + request.RunId, "Saved Games");
        }
        internal void BeginBeforeLoad()
        {
            Require(!begun && !cleanup && !disposed, "Cold inventory observation can begin only once.");
            begun = true; RequireAuthority(false);
            Require(authority.AdmittedNativeLoadRequests == 0 && authorization.AuthorizedLoadCount == 0,
                "Cold observation must precede its sole native load admission.");
            Require(game.CurrentlyLoadedArea == null && ReferenceEquals(game.Player, menuPlayer) &&
                menuPlayer?.MainCharacter.Value == null && Game.NewGameUnit == null && !Busy() &&
                (DialogMessageBox.Instance == null || !DialogMessageBox.Instance.IsShown),
                "Cold inventory must own the exact idle empty menu before load.");
            RequireNoOwners(); RequireNoEffects(); ReadSource();
            probe = new Chunk7BootstrapInventoryProbe(game); probe.Install();
            restoration = new NativeArchiveRestorationProbe(persistence); restoration.Install();
            evidence["processId"] = Process.GetCurrentProcess().Id;
            evidence["selection"] = Chunk7EvidenceDto.Request(selection);
            evidence["source"] = new JObject { ["runId"] = selection.SourceRunId, ["artifactSha256"] = selection.SourceArtifactSha256,
                ["archiveSha256"] = selection.SourceArchiveSha256, ["archiveLeaf"] = request.PersistenceLoad.FileName,
                ["sameCandidate"] = true, ["diagnosticArchiveContentRead"] = false };
            evidence["sourceNativeWorld"] = sourceWorld.DeepClone();
            evidence["beforeLoad"] = new JObject { ["frame"] = UnityEngine.Time.frameCount, ["game"] = probe.Identity(game),
                ["saveManager"] = probe.Identity(manager), ["menuPlayer"] = probe.Identity(menuPlayer),
                ["loadedAreaPresent"] = false, ["nativeLoading"] = false, ["authority"] = AuthoritySnapshot() };
            evidence["resourceWrites"] = 0; evidence["xpWrites"] = 0; evidence["moneyWrites"] = 0;
            evidence["profileAdmissionChanged"] = false; evidence["ordinaryAcquisitionProven"] = false;
            evidence["sixPairFixtureQualified"] = false; Pass("C7-bootstrap-inventory-source");
        }
        internal void Update()
        {
            if (completed || disposed) return;
            try
            {
                if (cleanup) { PollCleanup(); return; }
                Require(begun, "Cold inventory observation was not installed before native load.");
                RequireAuthority(false);
                Require(DialogMessageBox.Instance == null || !DialogMessageBox.Instance.IsShown,
                    "Unexpected native dialog; cold inventory issues no input.");
                Require(clock.Elapsed.TotalSeconds <= 180, "Cold inventory exceeded its bounded native load/readiness window.");
                if (Busy()) return;
                Require(authority.AdmittedNativeLoadRequests == 1 && authorization.AuthorizedLoadCount == 1 &&
                    probe != null && probe.Complete && ReferenceEquals(probe.ObservedPlayer, game.Player),
                    "Exact native cold load and Player.PostLoad did not complete.");
                var saved = request.PersistenceLoad;
                Require(game.Player != null && game.State?.LoadedAreaState?.MainState != null &&
                    game.CurrentlyLoadedArea?.AssetGuidThreadSafe == saved.Area && game.Player.GameId == saved.GameId &&
                    game.Player.MainCharacter.Value?.CharacterName == saved.GameName &&
                    game.Player.MainCharacter.Value.UniqueId == expectedMainId,
                    "Native cold world differs from its engine-minted source identity.");
                if (game.CurrentMode != GameModeType.Default || game.CutsceneLock || game.IsModeActive(GameModeType.Dialog)) return;
                Require(!game.Player.IsInCombat, "Read-only authored inventory does not admit combat.");
                var candidateActors = game.Player.Party.Where(actor => actor != null).ToArray();
                var expected = (JArray)sourceWorld["party"];
                Require(candidateActors.Length == expected.Count && candidateActors.Select(actor => actor.UniqueId).Distinct(StringComparer.Ordinal).Count() == candidateActors.Length,
                    "Cold native party differs from its exact source roster.");
                foreach (var actor in candidateActors)
                {
                    var matches = expected.Where(row => (string)row["id"] == actor.UniqueId).ToArray();
                    Require(matches.Length == 1 && actor.Blueprint?.AssetGuid == (string)matches[0]["blueprint"],
                        "Cold native actor or blueprint was substituted.");
                    if (!actor.IsInState || !actor.IsInGame || actor.View?.AgentASP == null) return;
                    Require(actor.Commands.Empty, "Read-only cold inventory found an unexpected native command.");
                }
                RequireNoOwners(); RequireNoEffects();
                var data = persistence.LoadedArchive;
                Require(data != null && data.SchemaVersion == MountedArchiveData.Schema && data.CampaignId == saved.GameId && data.AreaId == saved.Area &&
                    data.Pairs.Length == 0 && data.Participations.Length == 0 && data.Slots.Length == 0 && data.Combat == null,
                    "Cold source is not the qualified empty mounted archive.");
                var trace = restoration.Capture();
                Require(restoration.Complete && trace["events"] is JArray entries && entries.Count == 0,
                    "Cold inventory observed native Prepare/round or KMC actor/debt restoration entries.");
                nativePlayer = game.Player; state = game.State; areaState = game.State.LoadedAreaState;
                mainState = game.State.LoadedAreaState.MainState; area = game.CurrentlyLoadedArea; mainActor = game.Player.MainCharacter.Value;
                actors = candidateActors; descriptors = actors.Select(actor => (object)actor.Descriptor).ToArray(); views = actors.Select(actor => (object)actor.View).ToArray();
                admitted = true; RequireWorld(); VerifySourceBytes();
                evidence["loadedWorld"] = Snapshot();
                evidence["nativeProfileInventory"] = Chunk7NativeProfileInventory.Capture(actors);
                Require((string)evidence["nativeProfileInventory"]["captureStatus"] == "PASS", "Native read-only body/readiness inventory failed.");
                evidence["fixtureReadiness"] = CaptureFixtureReadiness();
                evidence["archive"] = new JObject { ["schemaVersion"] = data.SchemaVersion, ["campaignId"] = data.CampaignId, ["areaId"] = data.AreaId,
                    ["pairs"] = data.Pairs.Length, ["participations"] = data.Participations.Length, ["slots"] = data.Slots.Length,
                    ["combatPresent"] = data.Combat != null, ["nativeRestorationGrantedByDiagnostic"] = false };
                Pass("C7-bootstrap-inventory-native-load"); Pass("C7-bootstrap-inventory-readonly"); BeginCleanup();
            }
            catch (Exception error) { Fail("C7-bootstrap-inventory-runtime", error.ToString()); BeginCleanup(); }
        }
        private JObject CaptureFixtureReadiness() => Chunk7FixtureReadiness.Capture(evidence, game, manager, () => actors,
            Chunk7FixtureReadiness.Scope.None, RequireWorld, Require, saves => Chunk7FixtureReadiness.RequireSoleSource(saves, request,
                SaveInfo.SaveType.Auto, false, "Read-only isolated descriptor inventory differs from its sole qualified Auto_1 source.", Require));
        private void ReadSource()
        {
            sourcePath = Path.Combine(Path.GetDirectoryName(root), Chunk7BootstrapInventorySelection.SourceLeaf);
            archivePath = Path.Combine(root, request.PersistenceLoad.FileName);
            var source = new FileInfo(sourcePath); var archive = new FileInfo(archivePath);
            Require(source.Exists && source.Length > 0 && source.Length <= 16 * 1024 * 1024 && (source.Attributes & FileAttributes.ReparsePoint) == 0 &&
                archive.Exists && archive.Length == request.PersistenceLoad.Length && (archive.Attributes & FileAttributes.ReparsePoint) == 0 &&
                Hash(sourcePath) == selection.SourceArtifactSha256 && Hash(archivePath) == selection.SourceArchiveSha256,
                "Exact staged native bootstrap source/archive bytes differ.");
            sourceLength = source.Length; sourceTicks = source.LastWriteTimeUtc.Ticks; archiveLength = archive.Length; archiveTicks = archive.LastWriteTimeUtc.Ticks; sourcePinned = true;
            var sourceArtifact = JObject.Parse(File.ReadAllText(sourcePath)); var observations = sourceArtifact["observations"];
            Require((string)sourceArtifact["runId"] == selection.SourceRunId && (string)sourceArtifact["scenario"] == Chunk7NativeBootstrapSelection.Scenario &&
                (string)sourceArtifact["evidenceKind"] == Chunk7NativeBootstrapScenario.EvidenceKind && (string)sourceArtifact["status"] == "PASS" &&
                sourceArtifact["errors"] is JArray sourceErrors && sourceErrors.Count == 0 &&
                (string)sourceArtifact["commit"] == request.Commit && (string)sourceArtifact["dllSha256"] == request.DllSha256 &&
                (string)sourceArtifact["dllMvid"] == request.DllMvid && observations?["selection"]?["baseGameOnly"]?.Type == JTokenType.Boolean &&
                (bool)observations["selection"]["baseGameOnly"] && (string)observations["selection"]["case"] == Chunk7NativeBootstrapSelection.MainCase &&
                (string)observations["nativeWrite"]?["sha256"] == selection.SourceArchiveSha256 &&
                (string)observations["nativeWrite"]?["gameId"] == request.PersistenceLoad.GameId &&
                (string)observations["nativeWrite"]?["gameName"] == request.PersistenceLoad.GameName &&
                (string)observations["nativeWrite"]?["area"] == request.PersistenceLoad.Area &&
                (string)observations["nativeWrite"]?["fileName"] == Chunk7NativeBootstrapSelection.AutoLeaf,
                "Staged source lacks exact same-candidate successful native bootstrap provenance.");
            sourceWorld = observations["nativeWorld"] as JObject;
            Require(sourceWorld != null && sourceWorld["party"] is JArray party && party.Count > 0 && party.Count <= 32 &&
                (string)sourceWorld["gameId"] == request.PersistenceLoad.GameId && (string)sourceWorld["area"] == request.PersistenceLoad.Area,
                "Source native world/party is missing or unbounded.");
            expectedMainId = (string)sourceWorld["mainActorId"];
            Require(Guid.TryParseExact(expectedMainId, "D", out var mainId) && mainId != Guid.Empty &&
                ((JArray)sourceWorld["party"]).Count(row => (string)row["id"] == expectedMainId) == 1,
                "Source main actor lacks its exact native party identity.");
        }
        private void VerifySourceBytes()
        {
            if (!sourcePinned) return;
            var source = new FileInfo(sourcePath); var archive = new FileInfo(archivePath);
            Require(source.Exists && source.Length == sourceLength && source.LastWriteTimeUtc.Ticks == sourceTicks &&
                archive.Exists && archive.Length == archiveLength && archive.LastWriteTimeUtc.Ticks == archiveTicks &&
                Hash(sourcePath) == selection.SourceArtifactSha256 && Hash(archivePath) == selection.SourceArchiveSha256,
                "Read-only bootstrap source changed during native observation.");
        }
        private void RequireAuthority(bool cleanupOnly)
        {
            Require(ReferenceEquals(Game.Instance, game) && ReferenceEquals(game.SaveManager, manager) &&
                authorization.IsActive && authorization.AuthorityGeneration == generation && authorization.IsExactPersistenceScope(authority) &&
                NativePersistenceIsolation.IsExactAuthority(authority) && authority.Root == root && manager.SavePath == root &&
                NativePersistenceIsolation.ObservedStashFolder == Path.Combine(Path.GetDirectoryName(root), "Areas") &&
                authority.MatchesReadOnlyBootstrapInventoryPlan(request.PersistenceLoad) &&
                authority.AdmittedNativeLoadRequests <= 1 && authority.AdmittedNativeWriteRequests == 0 &&
                authorization.AuthorizedLoadCount <= 1 && authorization.AuthorizedWriteCount == 0 &&
                !authorization.IsOneShotWorkingWriteSuppressionArmed,
                "Cold inventory lost its exact one-load zero-write authority.");
            if (!cleanupOnly) Require(authorization.UnauthorizedLoadCount == 0 && authorization.UnauthorizedWriteCount == 0 &&
                authorization.FatalViolationCount == 0 && authorization.SuppressedWorkingWriteCount == 0 && authorization.BaselineLoadRequestCount == 0,
                "Cold inventory encountered a refused native boundary.");
            if (admitted) RequireWorld();
        }
        private void RequireWorld()
        {
            Require(ReferenceEquals(nativePlayer, game.Player) && ReferenceEquals(state, game.State) &&
                ReferenceEquals(areaState, game.State?.LoadedAreaState) && ReferenceEquals(mainState, game.State?.LoadedAreaState?.MainState) &&
                ReferenceEquals(area, game.CurrentlyLoadedArea) && ReferenceEquals(mainActor, game.Player?.MainCharacter.Value) &&
                game.Player.GameId == request.PersistenceLoad.GameId && game.Player.MainCharacter.Value.CharacterName == request.PersistenceLoad.GameName &&
                game.Player.MainCharacter.Value.UniqueId == expectedMainId, "Admitted cold native world or main actor was replaced.");
            var current = game.Player.Party.ToArray();
            Require(current.Length == actors.Length, "Admitted cold party count changed.");
            for (var i = 0; i < actors.Length; i++)
                Require(current.Count(actor => ReferenceEquals(actor, actors[i])) == 1 && ReferenceEquals(actors[i].Descriptor, descriptors[i]) &&
                    ReferenceEquals(actors[i].View, views[i]) && actors[i].IsInState && actors[i].IsInGame,
                    "Admitted cold actor, descriptor or view was replaced.");
        }
        private bool Busy() => LoadingProcess.Instance != null && (LoadingProcess.Instance.IsLoadingInProcess || LoadingProcess.Instance.QueuedNames.Any()) ||
            NativePersistenceIsolation.HasPendingWrites || persistence.AreaTransitionPending || persistence.HasActiveSaveScope ||
            persistence.HasSaveAdmissionFence || world.SerializationBusy;
        private void RequireNoOwners() => Require(world.Registry.Owners.Length == 0 && !controls.HasUnsettledRelationshipTransition &&
            !world.UnifiedTurn.HasUnsettledPreparation && world.Pairs.All(pair => pair.Relationship.State == RelationshipState.Unmounted &&
                pair.Relationship.PairOwner == null && pair.Relationship.Runtime.NoPreparedPairResidue && !pair.Combat.HasActiveCommand &&
                !pair.Combat.HasActiveGroundMovement && !pair.Combat.HasChargeOwnership), "Cold inventory found mounted custody.");
        private void RequireNoEffects() => Require(persistence.SnapshotCount == 0 && persistence.CompletedSaveCount == 0 &&
            persistence.SemanticRestoreCount == 0 && persistence.PresentationRestoreCount == 0 && controls.NativeCastRequestCount == 0 &&
            controls.CapturePersistentSlots().Length == 0, "Read-only cold inventory observed native writing, cast or actor/pair restoration.");
        private JObject AuthoritySnapshot() => Chunk7ScenarioEvidence.Authority(new JObject { ["root"] = root, ["generation"] = generation },
            authority, authorization);
        private JObject Snapshot() => Chunk7ScenarioEvidence.World(game, manager, probe, actors,
            Busy, AuthoritySnapshot, world, controls, persistence);
        private void BeginCleanup() { if (cleanup) return; cleanup = true; cleanupStart = clock.Elapsed.TotalSeconds; }
        private void PollCleanup()
        {
            try
            {
                if (completed) return;
                RequireAuthority(true);
                if (Busy() || probe?.InSynchronousCallback == true || persistence.DrainForTeardown(0) == OwnedWorkerTeardownVerdict.Refused)
                { Retain("Cold native load/callback or worker retains observer custody."); return; }
                RequireNoOwners();
                // Observation failures never authorize native cleanup mutations.
                // Once native custody is settled, release our own observers even
                // when a source/effect invariant failed; preserve the failure.
                try { RequireNoEffects(); } catch (Exception error) { Fail("C7-bootstrap-inventory-cleanup", error.ToString()); }
                var sourceUnchanged = sourcePinned;
                try { VerifySourceBytes(); } catch (Exception error) { sourceUnchanged = false; Fail("C7-bootstrap-inventory-cleanup", error.ToString()); }
                if (admitted && evidence["settledWorld"] == null) evidence["settledWorld"] = Snapshot();
                if (probe != null && evidence["nativeLoad"] == null) evidence["nativeLoad"] = probe.Capture();
                if (restoration != null && evidence["noPreparation"] == null) evidence["noPreparation"] = restoration.Capture();
                // Both exact observers are attempted independently. A failed
                // unpatch keeps its field and prevents completion/host release.
                Exception failure = null;
                try { restoration?.Dispose(); } catch (Exception error) { failure = error; Fail("C7-bootstrap-inventory-cleanup", error.ToString()); }
                try { probe?.Dispose(); } catch (Exception error) { failure = failure ?? error; Fail("C7-bootstrap-inventory-cleanup", error.ToString()); }
                if (failure != null) throw new InvalidOperationException("Cold observer cleanup remains retained.", failure);
                Require(probe == null || probe.IdentityReleased, "Cold observer native labels remain retained.");
                evidence["cleanup"] = new JObject { ["custodySettled"] = true, ["nativeWorkerSettled"] = !Busy(),
                    ["observersReleased"] = true, ["worldAdmitted"] = admitted, ["sourcePinned"] = sourcePinned, ["sourceUnchanged"] = sourceUnchanged,
                    ["authority"] = AuthoritySnapshot() };
                settled = true; Pass("C7-bootstrap-inventory-cleanup");
                RuntimeLoaderInventory.WriteArtifact(request, EvidenceFileName, EvidenceKind, errors.Count == 0 ? "PASS" : "FAIL", evidence, errors);
                completed = true;
            }
            catch (Exception error) { Fail("C7-bootstrap-inventory-cleanup", error.ToString()); Retain(error.Message); }
        }
        private void Retain(string reason)
        {
            if (pending || clock.Elapsed.TotalSeconds - cleanupStart <= 45) return;
            Fail("C7-bootstrap-inventory-cleanup", reason + " The deadline does not relinquish custody.");
            RuntimeLoaderInventory.WriteArtifact(request, PendingFileName, PendingKind, "FAIL", new JObject {
                ["cleanupPendingAtHostBoundary"] = true, ["cleanupCustodyRetained"] = true, ["reason"] = reason, ["authority"] = AuthoritySnapshot() }, errors);
            pending = true;
        }
        internal bool DrainForHost()
        {
            if (disposed) return true;
            if (!cleanup) { Fail("C7-bootstrap-inventory-interrupted", "Cold inventory ended before its selected terminal proof."); BeginCleanup(); }
            if (!completed) PollCleanup(); return completed && settled;
        }
        public void Dispose() { if (disposed) return; if (!DrainForHost()) throw new InvalidOperationException("Cold inventory custody remains retained."); disposed = true; }
        private void Pass(string row) { if (results.All(value => value.Name != row)) results.Add(new RuntimeSubscenarioResult { Name = row, Status = "PASS", AssertionPassCount = 1, Errors = Array.Empty<string>() }); }
        private void Fail(string row, string error)
        {
            if (errors.Contains(error)) return; errors.Add(error); var value = results.SingleOrDefault(result => result.Name == row);
            if (value == null) results.Add(new RuntimeSubscenarioResult { Name = row, Status = "FAIL", AssertionFailCount = 1, Errors = new[] { error } });
            else { value.Status = "FAIL"; value.AssertionFailCount++; value.Errors = value.Errors.Concat(new[] { error }).ToArray(); }
        }
        private static string Hash(string path) { using (var sha = SHA256.Create()) using (var stream = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant(); }
        private static void Require(bool value, string reason) { if (!value) throw new InvalidOperationException(reason); }
    }

    // The read-only fixture-readiness record of the six cold-inventory and derivation scenarios.
    internal static class Chunk7FixtureReadiness
    {
        // Where a scenario's evidence carries observationScope inside staticPartyFacts.
        internal enum Scope { None, First, BeforeCharacters, Last }

        // requireWorld and require are the scenario's own checks. actors is read after the settings check. source checks the
        // isolated descriptors.
        internal static JObject Capture(JObject evidence, Game game, SaveManager manager, Func<UnitEntityData[]> actors, Scope scope,
            Action requireWorld, Action<bool, string> require, Action<SaveInfo[]> source)
        {
            requireWorld();
            var settings = Kingmaker.UI.SettingsUI.SettingsRoot.Instance;
            require(settings != null && settings.OnlyOneSave != null && settings.AutosaveEnabled != null && settings.AutosaveSlots != null,
                "Native save settings are unavailable for read-only inventory.");
            var onlyOne = settings.OnlyOneSave; var enabled = settings.AutosaveEnabled; var slots = settings.AutosaveSlots;
            var members = actors();
            var result = new JObject { ["schemaVersion"] = 1, ["contract"] = "installed-native-fixture-readiness-v1",
                ["captureStatus"] = "IN PROGRESS", ["frame"] = UnityEngine.Time.frameCount,
                ["gameplayAssemblyMvid"] = typeof(Game).Module.ModuleVersionId.ToString("D"), ["observationOnly"] = true };
            evidence["fixtureReadiness"] = result;
            var projection = NativePersistenceIsolation.NativeSlotRotationEnabled;
            var saveSettings = new JObject { ["observationKind"] = "native-effective-getters", ["projectionEnabled"] = projection,
                ["autosaveSlotsNativeType"] = "System.Single", ["autosaveCapacityInferred"] = false,
                ["sliderFallbackCallbackPresent"] = slots.OverrideDefaultValue != null, ["settingsWritten"] = false };
            result["saveSettings"] = saveSettings;
            // This observation holds no slot projection. The native slider getter
            // may invoke a default-value callback; refuse that path rather than
            // executing an unknown action or reproducing its parsing semantics.
            require(!projection && slots.OverrideDefaultValue == null,
                "Read-only inventory refuses an active slot projection or native slider fallback callback.");
            saveSettings["onlyOneSave"] = onlyOne.CurrentValue;
            saveSettings["autosaveEnabled"] = enabled.CurrentValue;
            var slotValue = slots.CurrentValue;
            require(!float.IsNaN(slotValue) && !float.IsInfinity(slotValue), "Native autosave slot setting is non-finite.");
            saveSettings["autosaveSlots"] = slotValue; // Preserve Single; do not round or infer slot capacity.
            result["experienceRatePercent"] = game.Player.ExperienceRatePercent;

            var main = game.Player.MainCharacter.Value; var progression = main.Descriptor.Progression;
            var classes = progression.Classes.Take(21).ToArray();
            require(classes.Length > 0 && classes.Length <= 20 && classes.All(value => value != null && value.CharacterClass != null &&
                value.Level > 0 && value.Level <= 20) && classes.Select(value => value.CharacterClass.AssetGuid).Distinct(StringComparer.Ordinal).Count() == classes.Length &&
                classes.Sum(value => value.Level) == progression.CharacterLevel, "Native main class progression is missing, duplicate or unbounded.");
            var classRows = new JArray();
            foreach (var value in classes)
            {
                var archetypes = value.Archetypes == null ? new string[0] : value.Archetypes.Take(17).Select(item => item == null ? null : item.AssetGuid).ToArray();
                require(archetypes.Length <= 16 && archetypes.All(item => item != null) && archetypes.Distinct(StringComparer.Ordinal).Count() == archetypes.Length,
                    "Native main archetype inventory is missing, duplicate or unbounded.");
                classRows.Add(new JObject { ["classGuid"] = value.CharacterClass.AssetGuid, ["level"] = value.Level, ["archetypeGuids"] = new JArray(archetypes) });
            }
            result["mainProgression"] = new JObject { ["actorId"] = main.UniqueId, ["characterLevel"] = progression.CharacterLevel,
                ["experience"] = progression.Experience, ["classes"] = classRows };
            var characters = game.Player.PartyCharacters.Take(7).Select(value => value.Value).ToArray();
            require(characters.Length > 0 && characters.Length <= 6 && characters.All(value => value != null && members.Any(actor => ReferenceEquals(actor, value))) &&
                characters.Select(value => value.UniqueId).Distinct(StringComparer.Ordinal).Count() == characters.Length,
                "Native party-character inventory is foreign, duplicate or unbounded.");
            var facts = new JObject();
            if (scope == Scope.First) facts["observationScope"] = "static-getters-only";
            facts["selectorOpened"] = false; facts["liveSelectorRequiredAuthorityAvailable"] = false; facts["membershipOrRemovalQualified"] = false;
            if (scope == Scope.BeforeCharacters) facts["observationScope"] = "static-getters-only";
            facts["characters"] = new JArray(characters.Select(value => new JObject {
                ["actorId"] = value.UniqueId, ["blueprintGuid"] = value.Blueprint.AssetGuid, ["isMain"] = ReferenceEquals(value, main),
                ["lockedCompanionComponent"] = value.Blueprint.GetComponent<Kingmaker.Blueprints.LockedCompanionComponent>() != null }));
            result["staticPartyFacts"] = facts;
            if (scope == Scope.Last) facts["observationScope"] = "static-getters-only";

            var saves = manager.Take(33).ToArray();
            require(saves.Length <= 32 && saves.All(value => value != null), "Isolated native descriptor inventory is null or exceeds its bound.");
            var saveRows = new JArray(saves.OrderBy(value => value.FileName, StringComparer.Ordinal).Select(value => new JObject {
                ["fileName"] = value.FileName, ["internalName"] = value.Name, ["gameId"] = value.GameId, ["gameName"] = value.GameName,
                ["area"] = value.Area == null ? null : value.Area.AssetGuidThreadSafe, ["type"] = value.Type.ToString(),
                ["isAutoLevelupSave"] = value.IsAutoLevelupSave, ["isActuallySaved"] = value.IsActuallySaved,
                ["hasFileOnDisk"] = value.HasFileOnDisk, ["operationState"] = value.OperationState.ToString(),
                ["systemSaveTimeTicks"] = value.SystemSaveTime.Ticks, ["systemSaveTimeKind"] = value.SystemSaveTime.Kind.ToString() }));
            result["isolatedSaveDescriptors"] = new JObject { ["root"] = manager.SavePath, ["metadataOnly"] = true,
                ["maximumObservedDescriptors"] = 32, ["descriptors"] = saveRows };
            source(saves);
            require(ReferenceEquals(settings, Kingmaker.UI.SettingsUI.SettingsRoot.Instance) && ReferenceEquals(onlyOne, settings.OnlyOneSave) &&
                ReferenceEquals(enabled, settings.AutosaveEnabled) && ReferenceEquals(slots, settings.AutosaveSlots) &&
                !NativePersistenceIsolation.NativeSlotRotationEnabled && slots.OverrideDefaultValue == null,
                "Native settings identity or read-only getter admission changed during observation.");
            requireWorld(); result["captureStatus"] = "PASS"; return result;
        }

        // The isolated root holds exactly the requested save of the stated type.
        internal static void RequireSoleSource(SaveInfo[] saves, RuntimeRequest request, SaveInfo.SaveType type, bool autoLevelup, string error,
            Action<bool, string> require) =>
            require(saves.Length == 1 && saves[0].FileName == request.PersistenceLoad.FileName && saves[0].Name == request.PersistenceLoad.InternalName &&
                saves[0].GameId == request.PersistenceLoad.GameId && saves[0].GameName == request.PersistenceLoad.GameName &&
                saves[0].Area?.AssetGuidThreadSafe == request.PersistenceLoad.Area && saves[0].Type == type &&
                saves[0].IsAutoLevelupSave == autoLevelup && saves[0].HasFileOnDisk && saves[0].OperationState == SaveInfo.StateType.None, error);
    }

    // Evidence objects that several fixture scenarios write in the same member order.
    internal static class Chunk7ScenarioEvidence
    {
        // The cold world as the single-load scenarios record it before and after their work.
        internal static JObject World(Game game, SaveManager manager, Chunk7BootstrapInventoryProbe probe, IEnumerable<UnitEntityData> party,
            Func<bool> busy, Func<JObject> authority, MountedWorldService world, NativeMountedControlService controls, MountedPersistenceService persistence) =>
            new JObject { ["frame"] = UnityEngine.Time.frameCount, ["game"] = probe.Identity(game),
            ["saveManager"] = probe.Identity(manager), ["player"] = probe.Identity(game.Player), ["state"] = probe.Identity(game.State),
            ["areaState"] = probe.Identity(game.State.LoadedAreaState), ["mainState"] = probe.Identity(game.State.LoadedAreaState.MainState),
            ["gameId"] = game.Player.GameId, ["gameName"] = game.Player.MainCharacter.Value.CharacterName,
            ["mainActorId"] = game.Player.MainCharacter.Value.UniqueId, ["area"] = game.CurrentlyLoadedArea.AssetGuidThreadSafe,
            ["mode"] = game.CurrentMode.ToString(), ["cutscene"] = game.CutsceneLock, ["inCombat"] = game.Player.IsInCombat,
            ["nativeLoading"] = busy(), ["authority"] = authority(),
            ["party"] = new JArray(party.Select(actor => new JObject { ["id"] = actor.UniqueId, ["blueprint"] = actor.Blueprint.AssetGuid,
                ["object"] = probe.Identity(actor), ["descriptor"] = probe.Identity(actor.Descriptor), ["view"] = probe.Identity(actor.View),
                ["isInGame"] = actor.IsInGame, ["isInState"] = actor.IsInState, ["commandsEmpty"] = actor.Commands.Empty })),
            ["owners"] = world.Registry.Owners.Length, ["slots"] = controls.CapturePersistentSlots().Length,
            ["casts"] = controls.NativeCastRequestCount, ["snapshots"] = persistence.SnapshotCount, ["completedSaves"] = persistence.CompletedSaveCount,
            ["semanticRestores"] = persistence.SemanticRestoreCount, ["presentationRestores"] = persistence.PresentationRestoreCount };

        // What a new-game fixture reads before it dispatches anything.
        internal static JObject Preflight(HorseCompanionBlueprintService horses, Game game, Player player, RuntimeSaveAuthorization authorization, bool dispatched)
        {
            var library = ResourcesLibrary.LibraryObject; BlueprintScriptableObject value = null;
            library?.BlueprintsByAssetId.TryGetValue(HorseCompanionBlueprintService.RangerSelectionGuid, out value);
            var ranger = value as BlueprintFeatureSelection; var features = ranger?.AllFeatures;
            return new JObject { ["horseState"] = horses.State.ToString(), ["horseFailure"] = horses.Failure,
                ["libraryReady"] = library != null && library.BlueprintsByAssetId.Count > 0,
                ["rangerSelectionGuid"] = HorseCompanionBlueprintService.RangerSelectionGuid,
                ["rangerSelectionPresent"] = ranger != null, ["rangerAllFeaturesCount"] = features == null ? -1 : features.Length,
                ["rangerFirst32Guids"] = features == null ? new JArray() : new JArray(features.Take(32).Select(feature => feature?.AssetGuid)),
                ["horseFeatureGuid"] = horses.HorseFeature?.AssetGuid, ["horseUnitGuid"] = horses.HorseUnit?.AssetGuid,
                ["loadedAreaPresent"] = game.CurrentlyLoadedArea != null, ["mainActorPresent"] = player?.MainCharacter.Value != null,
                ["authorizedLoads"] = authorization.AuthorizedLoadCount, ["authorizedWrites"] = authorization.AuthorizedWriteCount,
                ["nativeNewGameDispatched"] = dispatched };
        }

        // A Small rider, his companion and the party lists.
        internal static JObject SmallPair(UnitEntityData actor, UnitEntityData pet, HorseCompanionBlueprintService horses) => new JObject { ["actorId"] = actor.UniqueId, ["actorObject"] = Id(actor), ["descriptorObject"] = Id(actor.Descriptor),
            ["petId"] = pet.UniqueId, ["petObject"] = Id(pet), ["petDescriptorObject"] = Id(pet.Descriptor), ["money"] = Game.Instance.Player.Money,
            ["xp"] = actor.Descriptor.Progression.Experience, ["level"] = actor.Descriptor.Progression.CharacterLevel,
            ["petLevel"] = pet.Descriptor.Progression.CharacterLevel, ["rank"] = actor.Descriptor.GetFact(horses.LevelRank).GetRank(),
            ["featureSourceGuid"] = ((Feature)actor.Descriptor.GetFact(horses.HorseFeature)).Source.AssetGuid,
            ["riderInGame"] = actor.IsInGame, ["petInGame"] = pet.IsInGame,
            ["riderInState"] = actor.IsInState, ["petInState"] = pet.IsInState,
            ["riderAgentReady"] = actor.View?.AgentASP != null, ["petAgentReady"] = pet.View?.AgentASP != null,
            ["reciprocal"] = ReferenceEquals(actor.Descriptor.Pet, pet) && ReferenceEquals(pet.Descriptor.Master.Value, actor),
            ["partyCharacters"] = new JArray(Game.Instance.Player.PartyCharacters.Select(value => value.Value.UniqueId)),
            ["remoteCompanions"] = new JArray(Game.Instance.Player.RemoteCompanions.Select(value => value.Value.UniqueId)) };

        private static int Id(object value) => value == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value);

        // Appends the native request and authorization counters to the scenario's own head members, then the tail.
        internal static JObject Authority(JObject result, PersistenceSaveAuthorization authority, RuntimeSaveAuthorization authorization, JObject tail = null)
        {
            result["maximumNativeLoads"] = authority.MaximumNativeLoadRequests;
            result["maximumNativeWrites"] = authority.MaximumNativeWriteRequests;
            result["admittedNativeLoads"] = authority.AdmittedNativeLoadRequests;
            result["admittedNativeWrites"] = authority.AdmittedNativeWriteRequests;
            result["authorizedLoads"] = authorization.AuthorizedLoadCount;
            result["authorizedWrites"] = authorization.AuthorizedWriteCount;
            result["unauthorizedLoads"] = authorization.UnauthorizedLoadCount;
            result["unauthorizedWrites"] = authorization.UnauthorizedWriteCount;
            result["fatalViolations"] = authorization.FatalViolationCount;
            result["suppressedWrites"] = authorization.SuppressedWorkingWriteCount;
            if (tail != null) foreach (var member in tail.Properties()) result[member.Name] = member.Value;
            return result;
        }
    }
}
