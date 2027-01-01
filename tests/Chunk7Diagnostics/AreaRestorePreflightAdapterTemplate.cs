using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;

namespace UnityEngine
{
    internal struct Vector3 { internal float x, y, z; }
    internal static class Time { internal static int frameCount = 1; }
}
namespace Kingmaker.UnitLogic.Commands { internal sealed class UnitMoveTo { } }
namespace Kingmaker.EntitySystem.Entities
{
    internal sealed class Reference { internal UnitEntityData Value; }
    internal sealed class Descriptor { internal readonly Reference Master = new Reference(); }
    internal sealed class UnitEntityData
    {
        internal string UniqueId, ProfileId, SizeExpiry;
        internal string CharacterName => UniqueId;
        internal bool IsInGame = true, IsDirectlyControllable = true, ViewAwake = true;
        internal double NativeDebt = 2.5;
        internal UnityEngine.Vector3 Position;
        internal readonly Descriptor Descriptor = new Descriptor();
    }
}
namespace Kingmaker
{
    internal sealed class Player
    {
        internal string GameId = "campaign";
        internal bool IsInCombat;
        internal readonly Kingmaker.EntitySystem.Entities.Reference MainCharacter = new Kingmaker.EntitySystem.Entities.Reference();
        internal List<Kingmaker.EntitySystem.Entities.UnitEntityData> AllCharacters = new List<Kingmaker.EntitySystem.Entities.UnitEntityData>();
    }
    internal sealed class State
    {
        internal List<Kingmaker.EntitySystem.Entities.UnitEntityData> Units = new List<Kingmaker.EntitySystem.Entities.UnitEntityData>();
    }
    internal sealed class BlueprintArea { internal string AssetGuidThreadSafe = "destination"; internal bool IsCapital; }
    internal sealed class Game
    {
        internal static Game Instance;
        internal Player Player = new Player();
        internal State State = new State();
        internal BlueprintArea CurrentlyLoadedArea = new BlueprintArea();
        internal string CurrentMode = "Default";
    }
}
namespace KingmakerMountedCombat.Integration
{
    using Kingmaker;
    using Kingmaker.EntitySystem.Entities;
    internal sealed class Profile { internal string Id; }
    internal static class SupportedMountedProfiles
    {
        internal static Profile Resolve(UnitEntityData rider, UnitEntityData mount) =>
            rider == null || mount == null || mount.SizeExpiry != null ? null : new Profile { Id = mount.ProfileId };
        internal static string OrdinarySizeExpiry(UnitEntityData rider, UnitEntityData mount, string profile) => mount?.SizeExpiry;
    }
    internal static class KingmakerMountedPairRuntime
    {
        internal static bool BothViewsActive(UnitEntityData rider, UnitEntityData mount) => rider.ViewAwake && mount.ViewAwake;
        internal static string RestoreViewReadinessRefusal(UnitEntityData rider, UnitEntityData mount, out string observed)
        {
            observed = "riderAwake=" + rider.ViewAwake + ";mountAwake=" + mount.ViewAwake;
            return BothViewsActive(rider, mount) ? null : MountedRestoreViewReadinessPolicy.NotReady;
        }
        internal static MountedPairCandidate CreateCandidate(UnitEntityData rider, UnitEntityData mount) =>
            new MountedPairCandidate(rider.UniqueId, mount.UniqueId) {
                RiderIsDirectlyControllable = rider.IsInGame && rider.IsDirectlyControllable,
                MountIsDirectlyControllable = mount.IsInGame && mount.IsDirectlyControllable,
                RiderIsAliveAndConscious = true, MountIsAliveAndConscious = true,
                ExactReciprocalCompanionRelationship = true,
                RiderSizeOrdinal = 4, MountSizeOrdinal = 5,
                RiderViewAndStockAgentAvailable = true, MountViewAndStockAgentAvailable = true,
                RiderStockAgentEnabled = true, MountStockAgentEnabled = true,
                RiderAgentOverrideAvailable = true, MountAgentOverrideAvailable = true,
                RiderIsExactlyMedium = true, SafeMovementMode = true
            };
    }
    internal sealed class TransitionResult
    {
        internal bool Succeeded = true;
        internal string[] Errors = new string[0];
    }
    internal sealed class Relationship
    {
        internal static int Imports, Restores, Completes;
        internal void ImportSavedOwnership(UnitEntityData rider, UnitEntityData mount, string owner, long generation, bool fromArea) { Imports++; }
        internal TransitionResult RestoreSavedPair(UnitEntityData rider, UnitEntityData mount, string profile) { Restores++; return new TransitionResult(); }
        internal void CompleteSavedParticipationImport() { Completes++; }
        internal bool PairHeldByDetachedCleanup(UnitEntityData rider, UnitEntityData mount, string owner) => false;
        internal bool ArrivalRefusedOnlyForRetainedAgent(UnitEntityData rider, UnitEntityData mount, string owner, long generation, MountedPairCandidate candidate) => false;
    }
    internal sealed class Boundary { internal Relationship Relationship = new Relationship(); }
    internal sealed class MountedWorld
    {
        internal int Creates;
        internal UnifiedTurn Turn;
        internal Boundary CreateRestoredBoundary()
        {
            Creates++;
            var boundary = new Boundary();
            Turn.SnapshotParticipants.Add(new Participant { Relationship = boundary.Relationship });
            return boundary;
        }
    }
    internal sealed class Participant
    {
        internal Relationship Relationship;
        internal static int Restores;
        internal void RestoreParticipation(object state, Dictionary<string, UnitEntityData> resolved, bool turnBased) { Restores++; }
    }
    internal sealed class UnifiedTurn
    {
        internal List<Participant> SnapshotParticipants = new List<Participant>();
    }
    internal sealed class Controls
    {
        internal int ResumeCalls, SlotRestores, LoadedWorldSlotRestores;
        internal string[] SlotActors = new string[0];
        internal void ResumeAreaControls() { ResumeCalls++; }
        internal void RestorePersistentSlots(SavedMountedSlot[] slots, bool loadedWorld) { SlotRestores++; SlotActors = slots.Select(s => s.ActorId).ToArray(); if (loadedWorld) LoadedWorldSlotRestores++; }
    }
    internal sealed class SavedPairedState { }
    internal sealed class SavedMountedSlot { internal string ActorId; }
    internal sealed class Logger { internal readonly List<string> Lines = new List<string>(); internal void Info(string line) { Lines.Add(line); } }
    internal sealed partial class MountedPersistenceService
    {
        internal AreaTransfer areaTransfer, failedAreaTransfer;
        internal string areaRestoreFailure;
        internal int AreaResumeCount;
        internal bool Enabled = true, ArchiveNativeEnabled = true;
        internal MountedWorld mountedWorld = new MountedWorld();
        internal Relationship relationship = new Relationship();
        internal UnifiedTurn unifiedTurn = new UnifiedTurn();
        internal Controls controls = new Controls();
        internal readonly List<string> Reports = new List<string>();
        internal MountedPersistenceService() { mountedWorld.Turn = unifiedTurn; }
        internal void Report(string value, bool routine = false) { Reports.Add(value); }
        internal readonly Logger logger = new Logger();
        internal AreaTransfer retainedIntent;
        internal MountedRetainedIntentKind retainedIntentKind;
        internal int AreaRetiredPairCount, RetainedDropCount, RetainedRestoreCount, RetainedSuspensionCount, ArrivalViewDeferralCount,
            ArrivalCleanupDeferralCount, FreshTravelArrivalMarkCount, SettleResets;
        private int freshTravelWaits;
        // What the separation check of a pair that arrives on foot finds, and what restoring a carried pair leaves behind: the game's part.
        internal string Residue;
        internal MountedRetainedRestoreOutcome CarriedOutcome = MountedRetainedRestoreOutcome.Restored;
        private void ResetRetainedSettle() { SettleResets++; freshTravelWaits = 0; }
        private string RetiredAreaPairResidue(AreaPair pair, UnitEntityData rider, UnitEntityData mount) => Residue;
        private MountedRetainedRestoreOutcome RestoreRetainedPair(AreaPair pair, UnitEntityData rider, UnitEntityData mount,
            Dictionary<string, UnitEntityData> resolved, bool turnBased, out string detail) { detail = "test"; return CarriedOutcome; }
        // Everything below is cut from the product: the restoring method, the methods it hands a pair to, and the rows it works on.
        __METHOD__
    }
}
internal static class Program
{
    private static int passed;
    private static void Check(bool value, string name)
    {
        if (!value) throw new Exception("FAIL " + name);
        passed++; Console.WriteLine("PASS " + name);
    }
    private static KingmakerMountedCombat.Integration.MountedPersistenceService Setup(out Kingmaker.EntitySystem.Entities.UnitEntityData[] actors)
    {
        usingDummyReset();
        var game = Kingmaker.Game.Instance = new Kingmaker.Game();
        actors = Enumerable.Range(0, 4).Select(i => new Kingmaker.EntitySystem.Entities.UnitEntityData {
            UniqueId = "actor" + i, ProfileId = "medium-humanoid-horse-v1" }).ToArray();
        game.State.Units.AddRange(actors);
        game.Player.AllCharacters.AddRange(actors);
        var service = new KingmakerMountedCombat.Integration.MountedPersistenceService();
        service.areaTransfer = new KingmakerMountedCombat.Integration.MountedPersistenceService.AreaTransfer {
            World = new WeakReference(game.Player), CampaignId = game.Player.GameId,
            AreaId = game.CurrentlyLoadedArea.AssetGuidThreadSafe,
            Pairs = new[] {
                new KingmakerMountedCombat.Integration.MountedPersistenceService.AreaPair { RiderId = actors[0].UniqueId, MountId = actors[1].UniqueId, ProfileId = actors[1].ProfileId, OwnerId = "ownerA", Generation = 1 },
                new KingmakerMountedCombat.Integration.MountedPersistenceService.AreaPair { RiderId = actors[2].UniqueId, MountId = actors[3].UniqueId, ProfileId = actors[3].ProfileId, OwnerId = "ownerB", Generation = 4 }
            },
            Slots = new[] { new KingmakerMountedCombat.Integration.SavedMountedSlot { ActorId = actors[0].UniqueId },
                new KingmakerMountedCombat.Integration.SavedMountedSlot { ActorId = actors[2].UniqueId } }
        };
        service.areaTransfer.Lifecycle.ObserveSuspended();
        return service;
    }
    private static void usingDummyReset()
    {
        KingmakerMountedCombat.Integration.Relationship.Imports = 0;
        KingmakerMountedCombat.Integration.Relationship.Restores = 0;
        KingmakerMountedCombat.Integration.Relationship.Completes = 0;
        KingmakerMountedCombat.Integration.Participant.Restores = 0;
    }
    private static void Run()
    {
        Kingmaker.EntitySystem.Entities.UnitEntityData[] actors;
        var denied = Setup(out actors);
        actors[3].IsDirectlyControllable = false;
        denied.RestoreAreaPair();
        Check(denied.areaTransfer.Lifecycle.ResumeAttempted && ReferenceEquals(denied.failedAreaTransfer, denied.areaTransfer) &&
            denied.areaRestoreFailure.Contains("directly controllable"), "second-pair native control refusal retains exact transfer custody");
        Check(denied.AreaResumeCount == 0 && denied.mountedWorld.Creates == 0 &&
            KingmakerMountedCombat.Integration.Relationship.Imports == 0 && KingmakerMountedCombat.Integration.Relationship.Restores == 0 &&
            KingmakerMountedCombat.Integration.Relationship.Completes == 0 && KingmakerMountedCombat.Integration.Participant.Restores == 0 &&
            denied.controls.SlotRestores == 0, "all-pair preflight refuses before first ownership or attachment mutation");
        Check(denied.controls.ResumeCalls == 1 && actors.All(a => a.NativeDebt == 2.5),
            "failure releases control suspension without editing native debt");
        denied.RestoreAreaPair();
        Check(denied.controls.ResumeCalls == 1 && denied.mountedWorld.Creates == 0, "failed restore is idempotent");
        var accepted = Setup(out actors);
        accepted.RestoreAreaPair();
        Check(accepted.failedAreaTransfer == null && accepted.AreaResumeCount == 2 && accepted.mountedWorld.Creates == 2 &&
            KingmakerMountedCombat.Integration.Relationship.Imports == 2 && KingmakerMountedCombat.Integration.Relationship.Restores == 2 &&
            KingmakerMountedCombat.Integration.Relationship.Completes == 2 && KingmakerMountedCombat.Integration.Participant.Restores == 2 &&
            accepted.controls.SlotRestores == 1 && accepted.controls.LoadedWorldSlotRestores == 0 &&
            accepted.controls.ResumeCalls == 2 && actors.All(a => a.NativeDebt == 2.5),
            "two eligible pairs restore exactly once without native budget mutation");
        accepted.RestoreAreaPair();
        Check(accepted.AreaResumeCount == 2 && accepted.mountedWorld.Creates == 2, "successful restore is idempotent");

        // What an arrival can also find. Each case names what happens to the second pair; the first one always rides on.
        var early = Setup(out actors);
        early.areaTransfer.Lifecycle = new KingmakerMountedCombat.Domain.MountedAreaTransferLifecycle(KingmakerMountedCombat.Domain.MountedAreaTransferRoute.Requested);
        early.RestoreAreaPair();
        Check(early.AreaResumeCount == 0 && early.controls.ResumeCalls == 0 && !early.areaTransfer.Lifecycle.ResumeAttempted,
            "a transfer that suspended nothing restores nothing");

        var asleep = Setup(out actors);
        actors[3].ViewAwake = false; actors[2].Position.x = 3f;
        asleep.RestoreAreaPair();
        var waiting = asleep.retainedIntent;
        Check(asleep.failedAreaTransfer == null && asleep.AreaResumeCount == 1 && waiting != null && waiting.Pairs.Length == 1 &&
            waiting.Pairs[0].Carried && waiting.Pairs[0].RiderId == "actor2" && waiting.Pairs[0].MountId == "actor3" &&
            waiting.Pairs[0].OwnerId == "ownerB" && waiting.Pairs[0].Generation == 4 && waiting.Pairs[0].ProfileId == actors[3].ProfileId,
            "a pair whose model still sleeps waits with its own identity while the other rides");
        Check(waiting.Pairs[0].Arrival != null && waiting.Pairs[0].Arrival.RiderX == 3f && waiting.Pairs[0].Arrival.ObservedIn("destination") &&
            waiting.Slots.Select(slot => slot.ActorId).SequenceEqual(new[] { "actor2" }) && asleep.controls.SlotActors.SequenceEqual(new[] { "actor0" }),
            "it keeps where it arrived and its own toolbar rows");

        var resized = Setup(out actors);
        actors[3].SizeExpiry = "the mount is too small";
        resized.RestoreAreaPair();
        Check(resized.failedAreaTransfer == null && resized.AreaResumeCount == 1 && resized.AreaRetiredPairCount == 1 && resized.retainedIntent == null &&
            resized.Reports.Single().StartsWith("On foot on arrival: actor2 and actor3"), "a pair whose size alone changed arrives on foot");

        var changed = Setup(out actors);
        actors[3].ProfileId = "another-animal";
        changed.RestoreAreaPair();
        Check(changed.failedAreaTransfer != null && changed.AreaResumeCount == 0, "a mount that became another animal fails the whole arrival");

        var capital = Setup(out actors);
        Kingmaker.Game.Instance.CurrentlyLoadedArea.IsCapital = true;
        Kingmaker.Game.Instance.Player.MainCharacter.Value = actors[0]; actors[1].Descriptor.Master.Value = actors[0];
        actors[2].IsDirectlyControllable = actors[3].IsDirectlyControllable = false;
        capital.RestoreAreaPair();
        Check(capital.failedAreaTransfer == null && capital.AreaResumeCount == 1 && capital.AreaRetiredPairCount == 1,
            "in the capital a companion's pair arrives on foot and the main character's rides");

        var stuck = Setup(out actors);
        actors[3].SizeExpiry = "the mount is too small"; stuck.Residue = "rider and mount views are not separate";
        stuck.RestoreAreaPair();
        Check(stuck.failedAreaTransfer != null && stuck.AreaResumeCount == 0, "a pair that does not come apart fails the whole arrival");

        var gone = Setup(out actors);
        gone.areaTransfer.Pairs[1] = gone.areaTransfer.Pairs[1].CarriedCopy();
        Kingmaker.Game.Instance.State.Units.Remove(actors[3]); Kingmaker.Game.Instance.Player.AllCharacters.Remove(actors[3]);
        gone.RestoreAreaPair();
        Check(gone.failedAreaTransfer == null && gone.AreaResumeCount == 1 && gone.RetainedDropCount == 1 && gone.retainedIntent == null &&
            gone.controls.SlotActors.SequenceEqual(new[] { "actor0" }), "a carried pair whose animal is gone stays on foot and stops nobody");

        var map = Setup(out actors);
        map.areaTransfer.NonPhysicalDestination = KingmakerMountedCombat.Domain.MountedRetainedIntentKind.WorldMapTravel;
        map.RestoreAreaPair();
        Check(map.AreaResumeCount == 0 && map.mountedWorld.Creates == 0 && map.areaTransfer == null && map.retainedIntent.Pairs.Length == 2 &&
            map.retainedIntent.Pairs.All(pair => pair.Carried) && map.retainedIntent.Pairs[1].OwnerId == "ownerB" &&
            map.retainedIntentKind == KingmakerMountedCombat.Domain.MountedRetainedIntentKind.WorldMapTravel,
            "on the world map every pair is carried and none is attached");
    }
    private static int Main()
    {
        try { Run(); Console.WriteLine("AREA RESTORE PREFLIGHT ADAPTER PASS=" + passed + " FAIL=0"); return 0; }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
