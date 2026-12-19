using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UI;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Separate save-only derivative. The historical read-only bridge is unchanged.
    // One exact native cold load is followed by one new native Manual save.
    internal sealed partial class Chunk7ManualSeedScenario : IDisposable
    {
        internal const string EvidenceFileName = "chunk7-manual-seed-evidence.json";
        internal const string EvidenceKind = "chunk7-manual-seed-evidence";
        internal const string PendingFileName = "chunk7-manual-seed-cleanup-pending.json";
        internal const string PendingKind = "chunk7-manual-seed-cleanup-pending";
        private readonly RuntimeRequest request;
        private readonly Chunk7ManualSeedSelection selection;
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
        internal static bool SupportsScenario(string value) => value == Chunk7ManualSeedSelection.Scenario;

        internal Chunk7ManualSeedScenario(RuntimeRequest request, RuntimeSaveAuthorization authorization,
            PersistenceSaveAuthorization authority, GameMountedRelationshipService relationship,
            NativeMountedControlService controls, MountedPersistenceService persistence)
        {
            if (request?.ManualSeed == null || request.Validate().Count != 0)
                throw new ArgumentException("An exact closed Manual seed request is required.");
            this.request = request; selection = request.ManualSeed;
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
            RequireNoOwners(); RequireNoEffects();
            Require(authority.MatchesManualSeedPlan(request.PersistenceLoad, selection.OutputLeaf, true), "Manual output was not initially absent/unwritten."); ReadSource();
            probe = new Chunk7BootstrapInventoryProbe(game); probe.Install();
            restoration = new NativeArchiveRestorationProbe(persistence); restoration.Install();
            evidence["processId"] = Process.GetCurrentProcess().Id;
            evidence["selection"] = Chunk7EvidenceDto.Request(selection);
            evidence["source"] = new JObject { ["runId"] = selection.SourceRunId, ["artifactSha256"] = selection.SourceArtifactSha256,
                ["archiveSha256"] = selection.SourceArchiveSha256, ["archiveLeaf"] = request.PersistenceLoad.FileName,
                ["sameCandidate"] = true, ["diagnosticArchiveContentRead"] = false };
            evidence["sourceNativeWorld"] = sourceWorld.DeepClone();
            evidence["sourceColdInventory"] = coldObservations.DeepClone();
            evidence["beforeLoad"] = new JObject { ["frame"] = UnityEngine.Time.frameCount, ["game"] = probe.Identity(game),
                ["saveManager"] = probe.Identity(manager), ["menuPlayer"] = probe.Identity(menuPlayer),
                ["loadedAreaPresent"] = false, ["nativeLoading"] = false, ["authority"] = AuthoritySnapshot() };
            evidence["resourceWrites"] = 0; evidence["xpWrites"] = 0; evidence["moneyWrites"] = 0;
            evidence["profileAdmissionChanged"] = false; evidence["ordinaryAcquisitionProven"] = false;
            evidence["sixPairFixtureQualified"] = false; Pass("C7-manual-seed-source");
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
                Require(clock.Elapsed.TotalSeconds <= 240, "Cold inventory exceeded its bounded native load/readiness window.");
                if (Busy()) return;
                if (saveRequested) { PollManualSave(); return; }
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
                RequireColdReadiness();
                Pass("C7-manual-seed-native-load"); BeginManualSave();
            }
            catch (Exception error) { Fail("C7-manual-seed-runtime", error.ToString()); BeginCleanup(); }
        }
        private JObject CaptureFixtureReadiness() => Chunk7FixtureReadiness.Capture(evidence, game, manager, () => actors,
            Chunk7FixtureReadiness.Scope.None, RequireWorld, Require, saves => Chunk7FixtureReadiness.RequireSoleSource(saves, request,
                SaveInfo.SaveType.Auto, false, "Read-only isolated descriptor inventory differs from its sole qualified Auto_1 source.", Require));
        private void ReadSource()
        {
            sourcePath = Path.Combine(Path.GetDirectoryName(root), Chunk7ManualSeedSelection.SourceLeaf);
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
            ReadColdInventory();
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
                "Immutable bootstrap source changed during native observation.");
            VerifyColdInventoryBytes();
        }
        private void RequireAuthority(bool cleanupOnly)
        {
            Require(ReferenceEquals(Game.Instance, game) && ReferenceEquals(game.SaveManager, manager) &&
                authorization.IsActive && authorization.AuthorityGeneration == generation && authorization.IsExactPersistenceScope(authority) &&
                NativePersistenceIsolation.IsExactAuthority(authority) && authority.Root == root && manager.SavePath == root &&
                NativePersistenceIsolation.ObservedStashFolder == Path.Combine(Path.GetDirectoryName(root), "Areas") &&
                authority.MatchesManualSeedPlan(request.PersistenceLoad, selection.OutputLeaf, false) &&
                authority.AdmittedNativeLoadRequests <= 1 && authority.AdmittedNativeWriteRequests <= 1 &&
                authorization.AuthorizedLoadCount <= 1 && authorization.AuthorizedWriteCount <= 1 &&
                !authorization.IsOneShotWorkingWriteSuppressionArmed,
                "Manual seed lost its exact one-load one-write authority.");
            if (!cleanupOnly) Require(authorization.UnauthorizedLoadCount == 0 && authorization.UnauthorizedWriteCount == 0 &&
                authorization.FatalViolationCount == 0 && authorization.SuppressedWorkingWriteCount == 0 && authorization.BaselineLoadRequestCount == 0,
                "Cold inventory encountered a refused native boundary.");
            if (admitted)
            {
                if (saveRequested && Busy()) RequireSaveWorldReferences();
                else RequireWorld();
            }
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
        private void RequireNoEffects() => Require(persistence.SnapshotCount <= (saveRequested ? 1 : 0) && persistence.CompletedSaveCount <= (saveRequested ? 1 : 0) &&
            persistence.SemanticRestoreCount == 0 && persistence.PresentationRestoreCount == 0 && controls.NativeCastRequestCount == 0 &&
            controls.CapturePersistentSlots().Length == 0, "Save-only derivative observed excess snapshots, writing, cast or actor/pair restoration.");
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
                if (Busy() || probe?.InSynchronousCallback == true || saveProbe?.InCallback == true || persistence.DrainForTeardown(0) == OwnedWorkerTeardownVerdict.Refused)
                { Retain("Cold native load/callback or worker retains observer custody."); return; }
                RequireNoOwners();
                if (errors.Count == 0) Require(saveProven, "Manual seed cannot complete before its exact native output proof.");
                // Observation failures never authorize native cleanup mutations.
                // Once native custody is settled, release our own observers even
                // when a source/effect invariant failed; preserve the failure.
                try { RequireNoEffects(); } catch (Exception error) { Fail("C7-manual-seed-cleanup", error.ToString()); }
                var sourceUnchanged = sourcePinned;
                try { VerifySourceBytes(); } catch (Exception error) { sourceUnchanged = false; Fail("C7-manual-seed-cleanup", error.ToString()); }
                if (admitted && evidence["settledWorld"] == null) evidence["settledWorld"] = Snapshot();
                if (saveProbe != null && evidence["nativeSave"] == null) evidence["nativeSave"] = saveProbe.Capture();
                if (probe != null && evidence["nativeLoad"] == null) evidence["nativeLoad"] = probe.Capture();
                if (restoration != null && evidence["noPreparation"] == null) evidence["noPreparation"] = restoration.Capture();
                // Both exact observers are attempted independently. A failed
                // unpatch keeps its field and prevents completion/host release.
                Exception failure = null; var saveObserverReleased = saveProbe == null;
                try { saveProbe?.Dispose(); saveObserverReleased = true; } catch (Exception error) { failure = error; Fail("C7-manual-seed-cleanup", error.ToString()); }
                try { restoration?.Dispose(); } catch (Exception error) { failure = error; Fail("C7-manual-seed-cleanup", error.ToString()); }
                // The save observer borrows this identity registry. Its failed
                // unpatch must retain the registry owner through a settled retry.
                if (saveObserverReleased)
                    try { probe?.Dispose(); } catch (Exception error) { failure = failure ?? error; Fail("C7-manual-seed-cleanup", error.ToString()); }
                if (failure != null) throw new InvalidOperationException("Cold observer cleanup remains retained.", failure);
                Require(probe == null || probe.IdentityReleased, "Cold observer native labels remain retained.");
                evidence["cleanup"] = new JObject { ["custodySettled"] = true, ["nativeWorkerSettled"] = !Busy(),
                    ["observersReleased"] = true, ["worldAdmitted"] = admitted, ["sourcePinned"] = sourcePinned, ["sourceUnchanged"] = sourceUnchanged,
                    ["authority"] = AuthoritySnapshot() };
                settled = true; Pass("C7-manual-seed-cleanup");
                RuntimeLoaderInventory.WriteArtifact(request, EvidenceFileName, EvidenceKind, errors.Count == 0 ? "PASS" : "FAIL", evidence, errors);
                completed = true;
            }
            catch (Exception error) { Fail("C7-manual-seed-cleanup", error.ToString()); Retain(error.Message); }
        }
        private void Retain(string reason)
        {
            if (pending || clock.Elapsed.TotalSeconds - cleanupStart <= 45) return;
            Fail("C7-manual-seed-cleanup", reason + " The deadline does not relinquish custody.");
            RuntimeLoaderInventory.WriteArtifact(request, PendingFileName, PendingKind, "FAIL", new JObject {
                ["cleanupPendingAtHostBoundary"] = true, ["cleanupCustodyRetained"] = true, ["reason"] = reason, ["authority"] = AuthoritySnapshot() }, errors);
            pending = true;
        }
        internal bool DrainForHost()
        {
            if (disposed) return true;
            if (!cleanup) { Fail("C7-manual-seed-interrupted", "Cold inventory ended before its selected terminal proof."); BeginCleanup(); }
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
}
