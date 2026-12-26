using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using TurnBased.Controllers;

namespace Kingmaker.EntitySystem.Entities
{
    internal sealed class UnitEntityData { internal string UniqueId; internal string CharacterName => "actor " + UniqueId; internal SavedNativeActor Native; }
}
namespace Kingmaker.GameModes { internal enum GameModeType { Default, Cutscene } }
namespace TurnBased.Controllers
{
    internal static class CombatController { internal static bool IsInTurnBasedCombat() => false; }
}
namespace Kingmaker
{
    internal sealed class Player { internal string GameId = Guid.NewGuid().ToString("N"); internal bool IsInCombat; internal UnitEntityData[] AllCharacters; }
    internal sealed class State { internal UnitEntityData[] Units; }
    internal sealed class Area { internal string AssetGuidThreadSafe = new string('a', 32); }
    internal sealed class Clock { internal TimeSpan GameTime; internal float GameDeltaTime = 0.125f; }
    internal sealed class Game
    {
        internal static Game Instance; internal Player Player = new Player(); internal State State = new State();
        internal Area CurrentlyLoadedArea = new Area(); internal Clock TimeController = new Clock();
        internal GameModes.GameModeType CurrentMode; internal object TurnBasedCombatController; internal bool IsPaused;
    }
    internal sealed class LoadingProcess { internal static LoadingProcess Instance = new LoadingProcess(); internal bool IsLoadingInProcess; }
}
namespace Kingmaker.PubSubSystem
{
    internal interface IWarningNotificationUIHandler { void HandleWarning(string message, bool persistent); }
    internal static class EventBus { internal static void RaiseEvent<T>(Action<T> action) { } }
}
namespace KingmakerMountedCombat.Integration
{
    internal sealed class Owner { internal Guid Id; internal long Generation; internal UnitEntityData Rider, Mount; internal MountedPairOwnershipState State; }
    internal sealed class Runtime { internal string MountProfileId = "medium-humanoid-horse-v1"; }
    internal sealed class Result { internal bool Succeeded = true; internal string[] Errors = new string[0]; }
    internal sealed class Relationship : IDisposable
    {
        internal static int Imports, Restores, Completes, FailImportAt, FailRestoreAt;
        internal int Disposals; internal bool FailDispose; internal Owner PairOwner;
        internal RelationshipState State; internal Runtime Runtime = new Runtime();
        internal MountedPair MountingInstance;
        internal MountedWorldService World => PatchBridge.World;
        internal void BeginNativeMovementUpdate() { }
        internal void ObserveNativeTurnBasedModeChanged(bool enabled) { }
        internal void ImportSavedOwnership(UnitEntityData rider, UnitEntityData mount, string id, long generation, bool mounted)
        {
            if (++Imports == FailImportAt) throw new InvalidDataException("injected exact native import failure");
            PairOwner = new Owner { Id = Guid.Parse(id), Generation = generation, Rider = rider, Mount = mount, State = MountedPairOwnershipState.Reserved };
        }
        internal Result RestoreSavedPair(UnitEntityData rider, UnitEntityData mount, string profile)
        {
            if (++Restores == FailRestoreAt) throw new InvalidDataException("injected exact native attachment failure");
            if (!ReferenceEquals(PairOwner.Rider, rider) || !ReferenceEquals(PairOwner.Mount, mount)) throw new Exception("actor substitution");
            MountingInstance = new MountedPair(rider.UniqueId, mount.UniqueId);
            PairOwner.State = MountedPairOwnershipState.Active; State = RelationshipState.Mounted; return new Result();
        }
        internal void CompleteSavedParticipationImport() { Completes++; }
        internal bool IsCurrentPairOwner(Owner owner) => ReferenceEquals(PairOwner, owner) && owner?.State == MountedPairOwnershipState.Active;
        public void Dispose() { Disposals++; if (FailDispose) throw new Exception("retained native cleanup"); PairOwner = null; State = RelationshipState.Unmounted; }
    }
    internal sealed class Participant { internal bool TrySettleExplorationParticipation() => true; internal SavedPairedState CaptureParticipation() => null; }
    internal sealed class MountedPairServices
    {
        internal Relationship Relationship = new Relationship(); internal Participant Participant = new Participant();
        internal IDisposable PlayerActions, Combat, Scheduler;
    }
    internal sealed class Registry
    {
        internal bool AllTeardownReady() => true;
        internal bool Owns(Owner owner) => owner != null;
    }
    internal sealed class Turn
    {
        internal List<Participant> SnapshotParticipants = new List<Participant>();
        internal void EndPairedServiceParticipation() { } internal void Dispose() { }
        internal void ObserveModeChanged(bool enabled) { }
        internal bool HasUnsettledPreparation;
    }
    internal sealed class MountedWorldService
    {
        internal readonly List<MountedPairServices> Published = new List<MountedPairServices>();
        internal int PairCount => Published.Count;
        internal MountedPairServices PairAt(int index) => Published[index];
        internal MountedPairServices[] Pairs => Published.ToArray(); private MountedPairServices[] PairSnapshot => Pairs;
        internal Registry Registry = new Registry(); internal Turn UnifiedTurn = new Turn();
        private bool disposed, constructingPair; private readonly List<object> failedConstructions = new List<object>();
        internal bool AnyChargeFenced, SerializationBusy; internal int CleanupFailures;
        internal bool Disposed => disposed;
        internal MountedPairServices CreateRestoredBoundary()
        {
            var pair = new MountedPairServices(); Published.Add(pair); UnifiedTurn.SnapshotParticipants.Add(pair.Participant); return pair;
        }
        private void RetryFailedConstructionCleanup() { }
        private void HandlePairFailure(MountedPairServices pair, Exception error) { CleanupFailures++; }
        /*ACTUAL_WORLD_VISIT*/
        /*ACTUAL_WORLD_DISPOSE*/
    }
    internal static class Time { internal static int frameCount; }
    internal static class PatchBridge
    {
        internal static MountedPersistenceService Persistence;
        internal static MountedWorldService World => Persistence.mountedWorld;
        internal static Relationship Service => World.PairAt(0).Relationship;
        /*ACTUAL_MOVEMENT_PREFIX*/
    }
    internal sealed class MountedRangedMovementService
    {
        internal static readonly MountedRangedMovementService Current = new MountedRangedMovementService();
        private MountedWorldService world => PatchBridge.World;
        private bool Enabled = true, disposed;
        private int movementFrame = -1;
        private void ReportMovementFault(Exception error) { throw new Exception("Movement failed", error); }
        /*ACTUAL_FRAME*/
        /*ACTUAL_RESET*/
    }
    internal enum NativeLifecycleBoundary { CombatStarted, CombatEnded, TurnBasedEnabled, RealtimeEnabled }
    internal sealed class MountedLifecycleSubscriber
    {
        private MountedPersistenceService persistence => PatchBridge.Persistence;
        private Relationship service => PatchBridge.Service;
        private Turn unifiedTurn => PatchBridge.World.UnifiedTurn;
        private void Observe(NativeLifecycleBoundary boundary, string source) { }
        private sealed class Combat { internal void Cancel(string reason) { } }
        private void VisitCombatOwners(Action<Combat> action) { }
        internal void ModeChanged(bool enabled) => CompleteNativeModeObservation(enabled);
        /*ACTUAL_PARTY_COMBAT*/
        /*ACTUAL_MODE*/
    }
    internal sealed class Settings { internal bool EnablePairedActivation = true, EnableUnifiedMountedTurn, EnablePairedCommandScheduler; }
    internal sealed class Controls
    {
        internal int Restores, LoadedWorldRestores, AbsentIntentCaptures; internal SavedMountedSlot[] Slots;
        internal SavedMountedSlot[] CapturePersistentSlots(bool legacySchema = false, bool includeAbsentIntent = false)
        { if (includeAbsentIntent && !legacySchema) AbsentIntentCaptures++; return Slots; }
        internal void RestorePersistentSlots(SavedMountedSlot[] slots, bool loadedWorld) { Restores++; if (loadedWorld) LoadedWorldRestores++; Slots = slots; }
    }
    internal sealed class WorldScope
    {
        private readonly NativeLoadWorld<Player> selected = new NativeLoadWorld<Player>();
        internal WorldScope() { selected.Begin(null); }
        internal void Complete(Player world) => selected.Complete(world);
        internal int Closes;
        internal bool CanPresent(Player world) => selected.CanPresent(world);
        internal void Close() { selected.Close(); Closes++; }
    }
    internal sealed class LoadScope
    {
        internal WorldScope World = new WorldScope();
        internal Dictionary<string, double[]> RangedTravel;
        internal double RangedTravelElapsed;
        internal int RangedTravelFrame = -1;
    }
    internal sealed class FailureFence { internal bool Blocks(Player world) => false; }
    internal sealed class Logger { internal void Exception(string message, Exception error) { } internal void Info(string message) { } }
    // Which mounts are too small for their riders now, and which changed for another reason. Both leave no current profile.
    internal sealed class SupportedProfile { internal string Id; }
    internal static class SupportedMountedProfiles
    {
        internal static readonly HashSet<string> TooSmall = new HashSet<string>(), OtherwiseChanged = new HashSet<string>();
        internal static SupportedProfile Resolve(UnitEntityData rider, UnitEntityData mount) =>
            TooSmall.Contains(mount.UniqueId) || OtherwiseChanged.Contains(mount.UniqueId) ? null : new SupportedProfile { Id = "medium-humanoid-horse-v1" };
        internal static string OrdinarySizeExpiry(UnitEntityData rider, UnitEntityData mount, string profile) => TooSmall.Contains(mount.UniqueId) ? "too small now" : null;
    }
    internal static class RetainedNativeReentryPolicy { internal static string[] SpentPendingRiders(MountedArchiveData data) => new string[0]; }
    internal sealed class RetainedPendingReentry { internal Player World; internal object Controller; internal SavedCombatData Combat; internal long LoadSequence; internal RetainedPendingRider[] Riders; }
    internal sealed class RetainedPendingRider { internal UnitEntityData Rider, Mount; internal MountedPairServices Pair; internal Guid OwnerId; internal long Generation; }
    internal sealed class MountedPersistenceService
    {
        internal void ObservePartyCombat(bool fighting) { }
        internal MountedWorldService mountedWorld = new MountedWorldService();
        internal MountedArchiveData RestorableArchive; private SavedCombatData SelectedCombat => RestorableArchive?.Combat;
        private bool enabled = true;
        /*ACTUAL_ENABLED*/
        internal bool ArchiveNativeEnabled = true, presentationPending = true, SaveSuspended;
        internal LoadScope restoreLoad = new LoadScope(); internal string selectedCampaign, areaRestoreFailure, combatRestoreFailure;
        private readonly FailureFence abandonedCombat = new FailureFence(); private bool combatRestored, archiveGraphReady, archiveOwnersReady;
        private readonly Dictionary<string, UnitEntityData> archiveActors = new Dictionary<string, UnitEntityData>();
        private readonly Dictionary<string, UnitEntityData> restoredActors = new Dictionary<string, UnitEntityData>();
        private readonly Dictionary<string, MountedPairServices> archiveOwners = new Dictionary<string, MountedPairServices>();
        private readonly Settings settings = new Settings(); internal Controls controls = new Controls(); private Turn unifiedTurn => mountedWorld.UnifiedTurn;
        internal int PresentationRestoreCount; private long loadSequence; private RetainedPendingReentry retainedPendingReentry;
        internal string ArchiveRestorePhase; internal readonly List<string> Reports = new List<string>(); private Logger logger = new Logger();
        private MountedSaveReadResult loaded; private Relationship relationship;
        internal int Owners => archiveOwners.Count;
        internal void CreditPostLoad(UnitEntityData actor) { restoredActors.Add(actor.UniqueId, actor); }
        private bool PreflightArchivePresentation() => true; private void ClearArchivePresentationReadiness() { }
        private void RetrySaveRelease() { } private void DrainAbandonedSave() { } private void ReplayDeferredResetIfSettled() { }
        private void ContinueWorldRelease() { } private void CompleteAreaTransitionIfReady() { } private void TryRestoreCombat() { }
        private void Report(string message, bool routine = false) { Reports.Add(message); }
        // Later Update steps (scene placement attribution, retained remount) are outside this fixture's archive loop.
        private void ObserveScenePlacements() { } private void TryRestoreRetainedIntent() { }
        // First World fog repair: the reload scope lives in a part this fixture does not compile. A case sets the answer.
        internal bool MechanicsReloadReannouncesMode; private void ObserveMechanicsReloadLoader() { }
        private SavedNativeActor CaptureActor(UnitEntityData actor) => actor.Native;
        private SavedCombatData CaptureCombat(bool archive) => new SavedCombatData {
            Actors = Game.Instance.State.Units.Select(a => new SavedCombatActor { Native = a.Native, InCombat = true,
                DisengageTargets = Array.Empty<string>(), AiActions = Array.Empty<SavedAiAction>() }).ToArray(),
            Roster = Array.Empty<SavedRosterActor>(), Engagements = Array.Empty<SavedEngagement>(), Allocations = Array.Empty<SavedMovementAllocation>() };
        internal void NativeCombatRestored() { combatRestored = true; }
        internal bool PrepareOwners() => PrepareArchiveOwners();
        // All six profiles are Medium, so presentation can lag behind combat admission.
        private bool ArchiveSmallPresentationPending => false;
        private static string OwnerKey(string id) => Guid.Parse(id).ToString("N");
        /*ACTUAL_COMBAT_PENDING*/
        /*ACTUAL_PENDING*/
        /*ACTUAL_LOADING*/
        /*ACTUAL_CAPTURE*/
        /*ACTUAL_TRAVEL*/
        /*ACTUAL_HAS_TRAVEL*/
        /*ACTUAL_ADVANCE_TRAVEL*/
        /*ACTUAL_CLEAR_TRAVEL*/
        /*ACTUAL_RESOLVE*/
        /*ACTUAL_IDENTITY*/
        /*ACTUAL_PREPARE*/
        /*ACTUAL_PRESENTATION*/
        /*ACTUAL_RETIRE*/
        private string archiveSizeExpired; private object archivePresentationReadiness = null;
        internal readonly List<UnitEntityData> Unseated = new List<UnitEntityData>();
        private void PlaceUnseatedRider(UnitEntityData rider, UnitEntityData mount) { Unseated.Add(rider); }
        /*ACTUAL_BLOCK*/
        /*ACTUAL_UPDATE*/
        internal MountedArchiveData Capture() => CaptureArchive();
        internal string CaptureTravel(MountedArchiveData archive, string json) => CaptureRangedTravel(archive, json);
    }
}
internal static class Program
{
    private static int count;
    private static void Check(bool ok, string text) { if (!ok) throw new Exception(text); count++; Console.WriteLine("PASS " + text); }
    private static MountedPersistenceService Setup(MountedArchiveData loaded = null, bool nativeComplete = true, bool combatRestored = true)
    {
        Relationship.Imports = Relationship.Restores = Relationship.Completes = Relationship.FailImportAt = Relationship.FailRestoreAt = 0;
        var game = Game.Instance = new Game(); var service = new MountedPersistenceService();
        if (nativeComplete) service.restoreLoad.World.Complete(game.Player);
        var natives = loaded?.Pairs.SelectMany(p => new[] { p.Rider, p.Mount }) ??
            Enumerable.Range(0, 12).Select(_ => new SavedNativeActor { Id = Guid.NewGuid().ToString("N"), Standard = 6, Move = 3, Swift = 6 });
        var actors = natives.Select(a => new UnitEntityData { UniqueId = a.Id, Native = a }).ToArray();
        if (loaded != null)
        {
            game.Player.GameId = loaded.CampaignId;
            game.CurrentlyLoadedArea.AssetGuidThreadSafe = loaded.AreaId;
            game.Player.IsInCombat = loaded.Combat != null;
            if (combatRestored) service.NativeCombatRestored();
        }
        game.Player.AllCharacters = actors; game.State.Units = actors; service.selectedCampaign = game.Player.GameId;
        service.RestorableArchive = loaded ?? new MountedArchiveData { SchemaVersion = MountedArchiveData.Schema, CampaignId = game.Player.GameId, AreaId = game.CurrentlyLoadedArea.AssetGuidThreadSafe,
            Policy = MountedSaveData.PairedPolicy, RulesId = MountedSaveData.Rules, Participations = new SavedPairParticipation[0], StepTravel = Array.Empty<SavedStepTravel>(),
            Pairs = Enumerable.Range(0, 6).Select(i => new SavedMountedPair { PairId = Guid.NewGuid().ToString("N"), Generation = i + 7,
                ProfileId = "medium-humanoid-horse-v1", Rider = actors[i * 2].Native, Mount = actors[i * 2 + 1].Native }).ToArray(),
            Slots = actors.Select(a => new SavedMountedSlot { ActorId = a.UniqueId, Index = 5, Kind = 1 }).ToArray() };
        foreach (var a in actors) service.CreditPostLoad(a);
        return service;
    }
    private static bool DebtPreserved() => Game.Instance.State.Units.All(a => a.Native.Standard == 6 && a.Native.Move == 3 && a.Native.Swift == 6);
    private static void PendingRangedTravel(MountedArchiveData loaded, string json, string text)
    {
        void Tick(int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                Time.frameCount++;
                PatchBridge.NativeMovementUpdatePrefix();
                PatchBridge.NativeMovementUpdatePrefix(); // duplicate callback in one Unity frame
                PatchBridge.Persistence.Update();
            }
        }
        void ExitAndRejoin(Game game, MountedLifecycleSubscriber events)
        {
            game.Player.IsInCombat = false;
            events.HandlePartyCombatStateChanged(false);
            game.Player.IsInCombat = true;
            events.HandlePartyCombatStateChanged(true);
        }
        void Verify(string scenario, float first, float last, Action<Game, MountedLifecycleSubscriber> duringWait,
            bool nativeComplete = true, bool combatRestored = true, bool repeatFrame = false)
        {
            var service = PatchBridge.Persistence = Setup(loaded, nativeComplete, combatRestored);
            service.restoreLoad.RangedTravel = MountedRangedTravelRecord.Decode(loaded, json, text);
            if (combatRestored && !service.PrepareOwners()) throw new Exception("No loaded owners");
            var game = Game.Instance;
            var selected = game.Player;
            game.CurrentMode = GameModeType.Cutscene;
            duringWait(game, new MountedLifecycleSubscriber());
            if (service.PresentationRestoreCount != 0) throw new Exception("Presentation was not deferred");
            game.Player = selected;
            game.IsPaused = false;
            LoadingProcess.Instance.IsLoadingInProcess = false;
            if (!nativeComplete) service.restoreLoad.World.Complete(selected);
            if (!combatRestored) service.NativeCombatRestored();
            game.CurrentMode = GameModeType.Default;
            service.Update();
            if (repeatFrame) PatchBridge.NativeMovementUpdatePrefix();
            Check(service.PresentationRestoreCount == 6 && DebtPreserved() && service.mountedWorld.Pairs
                .Select(p => p.Relationship.MountingInstance.RealTimeTravel.NormalTravelSeconds)
                .SequenceEqual(new[] { first, 0f, 0f, 0f, 0f, last }), scenario);
            service.mountedWorld.Dispose();
        }

        Verify("one second before attachment ages only the oldest leg, once across the handoff", 3, 2,
            (game, events) => { events.HandlePartyCombatStateChanged(true); Tick(8); }, repeatFrame: true);
        Verify("six unpaused cutscene seconds expire all pending travel", 0, 0, (game, events) => Tick(48));
        Verify("paused cutscene time preserves pending travel", 4, 2, (game, events) => { game.IsPaused = true; Tick(48); });
        Verify("native loading time preserves pending travel", 4, 2,
            (game, events) => { LoadingProcess.Instance.IsLoadingInProcess = true; Tick(48); });
        Verify("movement and mode events before native completion leave the saved rows intact", 4, 2,
            (game, events) => { events.ModeChanged(false); Tick(48); }, nativeComplete: false);
        Verify("party and movement callbacks before combat restoration preserve pending travel", 4, 2,
            (game, events) => { ExitAndRejoin(game, events); Tick(48); }, combatRestored: false);
        Verify("another player in the same campaign cannot age or clear pending travel", 4, 2, (game, events) =>
        {
            game.Player = new Player { GameId = game.Player.GameId, IsInCombat = true };
            ExitAndRejoin(game, events);
            Tick(48);
        });
        Verify("leaving and rejoining combat before attachment clears both travel rows", 0, 0, ExitAndRejoin);
        Verify("switching to turn-based and back before attachment clears both travel rows", 0, 0,
            (game, events) => { events.ModeChanged(true); events.ModeChanged(false); });
        Verify("the turn-based setting native repeats around an area mechanics reload preserves both travel rows", 4, 2, (game, events) =>
        {
            PatchBridge.Persistence.MechanicsReloadReannouncesMode = true;
            events.ModeChanged(false); events.ModeChanged(true);
            PatchBridge.Persistence.MechanicsReloadReannouncesMode = false;
        });
        Verify("disabling before combat restoration prevents replay after re-enabling", 0, 0,
            (game, events) => { PatchBridge.Persistence.Enabled = false; PatchBridge.Persistence.Enabled = true; }, combatRestored: false);
    }
    private static void RangedTravelRoundTrip()
    {
        var service = Setup();
        service.Update();
        Game.Instance.Player.IsInCombat = true;
        var archive = service.Capture();
        var json = MountedArchiveCodec.Encode(archive);
        Check(service.CaptureTravel(archive, json) == null, "stationary mounts need no extra archive member");
        var first = service.mountedWorld.Pairs[0].Relationship.MountingInstance.RealTimeTravel;
        var last = service.mountedWorld.Pairs[5].Relationship.MountingInstance.RealTimeTravel;
        for (var i = 0; i < 48; i++)
        {
            first.BeginFrame(i, 0.125f);
            last.BeginFrame(i, 0.125f);
            if (i < 16 || i >= 24 && i < 40) first.RecordMovement(i, 1, 0);
            if (i >= 32) last.RecordMovement(i, 1, 0);
        }
        // Change the order of the live boundaries independently of the order in the snapshot.
        service.mountedWorld.Published.Reverse();
        var text = service.CaptureTravel(archive, json);
        Check(text != null && first.NormalTravelSeconds == 4 && last.NormalTravelSeconds == 2 &&
            MountedArchiveCodec.Encode(archive) == json, "capturing recent movement changes neither live travel nor the main archive");

        // A detached cleanup boundary from the previous world can outlive reloading this same pair.
        service.mountedWorld.Published.Reverse();
        var prior = new MountedPairServices();
        var saved = archive.Pairs[0];
        prior.Relationship.PairOwner = new Owner { Id = Guid.Parse(saved.PairId), Generation = saved.Generation,
            Rider = new UnitEntityData { UniqueId = saved.Rider.Id }, Mount = new UnitEntityData { UniqueId = saved.Mount.Id },
            State = MountedPairOwnershipState.Detached };
        service.mountedWorld.Published.Insert(0, prior);
        var recaptured = service.Capture();
        Check(MountedArchiveCodec.Encode(recaptured) == json && service.CaptureTravel(recaptured, json) == text,
            "earlier-world cleanup with the same pair ID and generation preserves both current travel rows");
        service.mountedWorld.Dispose();

        var loaded = MountedArchiveCodec.Decode(json).Data;
        PendingRangedTravel(loaded, json, text);
        service = Setup(loaded);
        service.restoreLoad.RangedTravel = MountedRangedTravelRecord.Decode(loaded, json, text);
        service.Update();
        var windows = service.mountedWorld.Pairs.Select(p => p.Relationship.MountingInstance.RealTimeTravel).ToArray();
        Check(windows.Select(t => t.NormalTravelSeconds).SequenceEqual(new[] { 4f, 0f, 0f, 0f, 0f, 2f }) &&
            service.restoreLoad.RangedTravel == null && DebtPreserved(), "a fresh load restores only the matching attachments and leaves action debt intact");
        for (var i = 0; i < 11; i++)
        {
            windows[0].BeginFrame(i, 0.125f);
            windows[5].BeginFrame(i, 0.125f);
            windows[5].RecordMovement(i, 1, 0);
        }
        service.Update();
        Check(windows[0].NormalTravelSeconds == 2.625f && windows[5].NormalTravelSeconds == 3.375f &&
            service.PresentationRestoreCount == 6, "loaded intervals expire and partial movement continues without replay");
        service.mountedWorld.Dispose();

        Check(MountedRangedTravelRecord.Decode(loaded, json, null) == null, "legacy saves require no movement history");
        foreach (var invalid in new[] { text.Substring(0, text.Length - 1), "v2" + text.Substring(2), new string('a', MountedRangedTravelRecord.MaximumBytes + 1) })
        {
            var refused = false;
            try { MountedRangedTravelRecord.Decode(loaded, json, invalid); } catch (InvalidDataException) { refused = true; }
            Check(refused, "incomplete, unknown or oversized movement history is refused");
        }
        loaded.Pairs[5].Generation++;
        var different = MountedArchiveCodec.Encode(loaded);
        var rejected = false;
        try { MountedRangedTravelRecord.Decode(loaded, different, text); } catch (InvalidDataException) { rejected = true; }
        Check(rejected, "history for a previous attachment cannot be rebound to another snapshot");
        loaded.Combat.TurnBased = true;
        Check(MountedRangedTravelRecord.Decode(loaded, json, text) == null && service.CaptureTravel(loaded, json) == null,
            "turn-based saves and loads ignore real-time history");
    }

    // A pair whose animal is too small when an exploration save is loaded: that rider alone stays on foot. A fight's save and any other
    // change keep the strict all-pair restoration.
    private static void SizeExpiredPairs()
    {
        var s = Setup(); var lost = s.RestorableArchive.Pairs[2]; SupportedMountedProfiles.TooSmall.Add(lost.Mount.Id);
        for (var i = 0; i < 10; i++) s.Update();
        Check(Relationship.Imports == 5 && Relationship.Restores == 5 && s.PresentationRestoreCount == 5 && s.mountedWorld.Pairs.All(p => p.Relationship.PairOwner.Rider.UniqueId != lost.Rider.Id),
            "a pair of an exploration save that lost its size leaves the set and the other five restore once");
        Check(s.Unseated.Count == 1 && s.Unseated[0].UniqueId == lost.Rider.Id && DebtPreserved() && s.controls.Restores == 1 && s.controls.Slots.Length == 12 && s.restoreLoad.World.Closes == 1,
            "exactly its rider is put on foot, once, with its saved debt and control rows");
        Check(s.Reports.Count(r => r.StartsWith("On foot after loading: ", StringComparison.Ordinal) && r.Contains(lost.Rider.Id) && r.Contains("too small now")) == 1, "the player is told once who is on foot and why");
        s = Setup(); foreach (var pair in s.RestorableArchive.Pairs) SupportedMountedProfiles.TooSmall.Add(pair.Mount.Id);
        for (var i = 0; i < 10; i++) s.Update();
        Check(Relationship.Imports == 0 && s.Unseated.Count == 6 && s.combatRestoreFailure == null && s.restoreLoad.World.Closes == 1 && DebtPreserved(), "a save whose every pair lost its size still completes its load");
        SupportedMountedProfiles.TooSmall.Clear();
        s = Setup(); SupportedMountedProfiles.OtherwiseChanged.Add(s.RestorableArchive.Pairs[2].Mount.Id); s.Update();
        Check(Relationship.Imports == 6 && s.Unseated.Count == 0, "a pair changed for another reason stays in the strict restoration");
        SupportedMountedProfiles.OtherwiseChanged.Clear();
        s = Setup(); s.Update(); Game.Instance.Player.IsInCombat = true; var fight = s.Capture(); Check(fight.Combat != null, "a fight's save carries its combat");
        SupportedMountedProfiles.TooSmall.Add(fight.Pairs[2].Mount.Id); s = Setup(fight); s.Update();
        Check(Relationship.Imports == 6 && s.Unseated.Count == 0, "a fight's save keeps its strict all-pair restoration");
        SupportedMountedProfiles.TooSmall.Clear();
    }
    public static void Main(string[] args)
    {
        var managed = Path.GetFullPath(Path.GetDirectoryName(args[0]));
        AppDomain.CurrentDomain.AssemblyResolve += (sender, request) =>
        {
            var name = new System.Reflection.AssemblyName(request.Name).Name;
            if (name != "UnityEngine" && !name.StartsWith("UnityEngine.", StringComparison.Ordinal)) return null;
            var path = Path.GetFullPath(Path.Combine(managed, name + ".dll"));
            if (!path.StartsWith(managed + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return null;
            return File.Exists(path) ? System.Reflection.Assembly.LoadFrom(path) : null;
        };
        var s = Setup(); var original = MountedArchiveCodec.Encode(s.RestorableArchive); s.Update();
        Check(s.Owners == 6 && s.mountedWorld.Pairs.Length == 6 && Relationship.Imports == 6 && Relationship.Restores == 6 && Relationship.Completes == 6,
            "actual archive loop imports and presents all six exact owners once");
        Check(s.PresentationRestoreCount == 6 && s.controls.Restores == 1 && s.controls.Slots.Length == 12 && s.restoreLoad.World.Closes == 1,
            "actual Update restores twelve actor slots once and closes the admitted load");
        Check(s.controls.LoadedWorldRestores == 1, "actual archive presentation restores its control rows as a freshly loaded world");
        var captured = s.Capture();
        Check(s.controls.AbsentIntentCaptures == 1, "actual archive capture asks for absent riders' arrangements");
        Check(MountedArchiveCodec.Encode(captured) == original && captured.Pairs.SelectMany(p => new[] { p.Rider, p.Mount }).Count() == 12,
            "actual capture preserves all six owner IDs/generations/profiles and twelve saved budgets without truncation");
        for (var i = 0; i < 10; i++) s.Update();
        Check(Relationship.Imports == 6 && Relationship.Restores == 6 && s.controls.Restores == 1 && DebtPreserved(), "later updates neither replay restoration nor change resources");
        s.mountedWorld.Pairs[5].Relationship.PairOwner.State = MountedPairOwnershipState.Reserved;
        var rejected = false; try { s.Capture(); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "capture refuses a sixth owner without exact active custody");
        s.mountedWorld.Dispose(); Check(s.mountedWorld.Disposed && s.mountedWorld.Pairs.All(p => p.Relationship.Disposals == 1), "actual world Dispose visits every restored boundary");
        foreach (var failure in new[] { 1, 4, 6 })
        {
            s = Setup(); Relationship.FailImportAt = failure; s.Update();
            Check(Relationship.Imports == failure && s.Owners == failure - 1 && s.mountedWorld.Pairs.Length == failure && s.combatRestoreFailure != null,
                "failed import retains all imported and constructed boundaries at position " + failure);
            for (var i = 0; i < 10; i++) s.Update();
            Check(Relationship.Imports == failure && Relationship.Restores == 0 && s.controls.Restores == 0 && s.restoreLoad.World.Closes == 0 && DebtPreserved(),
                "actual failure fence prevents retry, partial presentation and grants at position " + failure);
            s.mountedWorld.Pairs[0].Relationship.FailDispose = true; rejected = false;
            try { s.mountedWorld.Dispose(); } catch (AggregateException) { rejected = true; }
            Check(rejected && !s.mountedWorld.Disposed && s.mountedWorld.Pairs.All(p => p.Relationship.Disposals == 1),
                "actual failed teardown visits independent boundaries and retains world at position " + failure);
            s.mountedWorld.Pairs[0].Relationship.FailDispose = false; s.mountedWorld.Dispose();
            Check(s.mountedWorld.Disposed && s.mountedWorld.Pairs.All(p => p.Relationship.PairOwner == null) && DebtPreserved(),
                "settled retry releases every exact retained boundary without resources at position " + failure);
        }
        s = Setup(); Relationship.FailRestoreAt = 5; s.Update();
        for (var i = 0; i < 10; i++) s.Update();
        Check(Relationship.Imports == 6 && Relationship.Restores == 5 && s.PresentationRestoreCount == 4 && s.controls.Restores == 0 && s.combatRestoreFailure != null && DebtPreserved(),
            "attachment failure after six imports is latched without reimport or later grants");
        s.mountedWorld.Dispose();
        Check(s.mountedWorld.Pairs.All(p => p.Relationship.Disposals == 1) && s.mountedWorld.Disposed, "partial presentation teardown includes all six constructed owners");
        SizeExpiredPairs();
        RangedTravelRoundTrip();
        Console.WriteLine("SIX-PAIR ARCHIVE ADAPTER PASS=" + count + " FAIL=0; actual source methods with native/service boundaries substituted");
    }
}
