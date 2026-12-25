using System;
using System.Collections.Generic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // First World fog repair (2026-12-25). The native callback orders of the installed Game.ReloadAreaMechanic (06000CD4)
    // and of the other raiser of OnAreaBeginUnloading (Game.HandleAreaBeginUnloading 06000CC7), driven through the real reload
    // scope and policy and the real relationship coordinator in the order the integration composes them. The Unity-side
    // wiring needs the game.
    internal static class FirstWorldReloadTests
    {
        public static void Register(TestRunner runner)
        {
            runner.Run("first world reload: the reported fog cutscene keeps the pair attached through the reload and the scenes that follow", ReportedFogPass);
            runner.Run("first world reload: an unload raised outside the reload call (full load, saved world, main menu) keeps its own handling", OtherUnloadsUnchanged);
            runner.Run("first world reload: a reload in an encounter or with the services off keeps the hard cleanup", EncounterCleansUp);
            runner.Run("first world reload: an unfinished area transfer keeps its own custody", TransferKeepsCustody);
            runner.Run("first world reload: with nothing mounted nothing is cleaned up, and custody a scene left waits for the loader", NothingMounted);
            runner.Run("first world reload: the turn-based setting native repeats around the reload is no change of mode", ModeReannouncement);
            runner.Run("first world reload: a scope whose native call threw is dead in the next frame", ScopeIsFrameBounded);
        }

        private sealed class RecordingRuntime : IMountedPairRuntime
        {
            internal int Attach;
            internal readonly List<CleanupTrigger> Released = new List<CleanupTrigger>();
            public void AcquireMovementAuthority(MountedPair pair) { }
            public void AttachPresentation(MountedPair pair) { Attach++; }
            public void RestorePresentation(MountedPair pair) { }
            public void RestoreMovementAuthority(MountedPair pair, CleanupTrigger trigger) { Released.Add(trigger); }
        }

        private sealed class World
        {
            internal readonly RecordingRuntime Runtime = new RecordingRuntime();
            internal readonly MountedRelationshipCoordinator Pair;
            internal readonly MountedMechanicsReloadScope Scope = new MountedMechanicsReloadScope();
            internal bool Combat, Disabled, UnfinishedTransfer;
            internal int Frame = 100, ModeCancellations;

            internal World()
            {
                Pair = new MountedRelationshipCoordinator(Runtime);
                TestRunner.True(Pair.Mount(new MountedPairCandidate("rider-a", "horse-a")
                {
                    RiderIsDirectlyControllable = true, MountIsDirectlyControllable = true, RiderIsAliveAndConscious = true, MountIsAliveAndConscious = true,
                    ExactReciprocalCompanionRelationship = true, RiderSizeOrdinal = 4, MountSizeOrdinal = 5, RiderViewAndStockAgentAvailable = true,
                    MountViewAndStockAgentAvailable = true, RiderStockAgentEnabled = true, MountStockAgentEnabled = true, RiderAgentOverrideAvailable = true,
                    MountAgentOverrideAvailable = true, RiderIsExactlyMedium = true, SafeMovementMode = true
                }).Succeeded, "The fixture pair did not mount.");
            }

            // MountedLifecycleSubscriber.OnAreaBeginUnloading.
            internal MountedMechanicsReloadDisposition BeginUnloading()
            {
                var disposition = MountedMechanicsReloadPolicy.Decide(Scope.IsLive(Frame), UnfinishedTransfer,
                    Pair.State == RelationshipState.Mounted ? 1 : 0, !Disabled, Combat);
                if (disposition == MountedMechanicsReloadDisposition.KeepAttached) Scope.ObserveKeptAttached();
                if (disposition == MountedMechanicsReloadDisposition.HardCleanup) Pair.Dismount(CleanupTrigger.AreaUnloading);
                return disposition;
            }

            // Native Game.ReloadAreaMechanic: the event inside the call; the loading process is queued behind it.
            internal MountedMechanicsReloadDisposition Reload()
            {
                Scope.Enter(Frame);
                var disposition = BeginUnloading();
                Scope.Exit();
                return disposition;
            }

            // Native CombatController.OnAreaDidLoad -> CompleteNativeModeObservation.
            internal void AnnounceMode() { if (!Scope.ReannouncesMode(Frame)) ModeCancellations++; }
        }

        // Log lines 82243-82260, 82306 and 82368: the reload and its OnAreaDidLoad in Cutscene, then Nyrissa_Trial and Nyrissa_Curse.
        private static void ReportedFogPass()
        {
            var world = new World();
            for (var pass = 1; pass <= 2; pass++)
            {
                TestRunner.Equal(MountedMechanicsReloadDisposition.KeepAttached, world.Reload(), "The fog's reload detached the pair (the reported dismount).");
                world.Frame += 40;
                world.Scope.ObserveAreaDidLoad(world.Frame);
                world.AnnounceMode();
                foreach (var mode in new[] { "Cutscene", "Default", "Cutscene", "Dialog", "Default" })
                    TestRunner.True(MountedGameModePolicy.CanRetainMountedRelationship(mode), "The pair is not kept through " + mode + ".");
                TestRunner.Equal(RelationshipState.Mounted, world.Pair.State, "The pair is not mounted after pass " + pass + ".");
                world.Frame += 40;
            }
            TestRunner.True(world.Runtime.Attach == 1 && world.Runtime.Released.Count == 0 && world.ModeCancellations == 0,
                "The pair was detached, attached again or cancelled during a pass.");
        }

        private static void OtherUnloadsUnchanged()
        {
            var world = new World();
            TestRunner.Equal(MountedMechanicsReloadDisposition.NotReload, world.BeginUnloading(), "A full unload was taken for a reload.");
            // The full unload of a world replacement in the frame of a reload, after the reload call returned.
            world.Reload();
            TestRunner.Equal(MountedMechanicsReloadDisposition.NotReload, world.BeginUnloading(), "The reload's scope outlived its native call.");
        }

        private static void EncounterCleansUp()
        {
            foreach (var combat in new[] { true, false })
            {
                var world = new World { Combat = combat, Disabled = !combat };
                TestRunner.Equal(MountedMechanicsReloadDisposition.HardCleanup, world.Reload(), "The reload kept a pair it must not keep.");
                TestRunner.True(world.Pair.State == RelationshipState.Unmounted && world.Runtime.Released.Contains(CleanupTrigger.AreaUnloading),
                    "The pair was left attached.");
                TestRunner.True(!world.Scope.ReannouncesMode(world.Frame), "A reload that kept nothing claims the mode notification.");
            }
        }

        private static void TransferKeepsCustody()
        {
            var world = new World { UnfinishedTransfer = true, Combat = true };
            TestRunner.Equal(MountedMechanicsReloadDisposition.LeaveToTransfer, world.Reload(), "The reload took the pairs of an unfinished transfer.");
            TestRunner.Equal(0, world.Runtime.Released.Count, "The reload touched a pair the transfer owns.");
        }

        private static void NothingMounted()
        {
            var world = new World();
            // A scene set the rider down before the reload: the pair is in the retained custody.
            world.Pair.Dismount(CleanupTrigger.EventSuspension);
            var released = world.Runtime.Released.Count;
            TestRunner.Equal(MountedMechanicsReloadDisposition.NothingMounted, world.Reload(), "A pass without a mounted pair reads like a failure.");
            TestRunner.Equal(released, world.Runtime.Released.Count, "Something was cleaned up with nothing mounted.");
            MountedRetainedIntentDecision Custody(bool loading, string mode) => MountedRetainedIntentPolicy.Decide(
                MountedRetainedIntentKind.ScriptedEvent, true, false, false, mode, mode != "Default", loading, false, false);
            TestRunner.True(Custody(true, "Default") != MountedRetainedIntentDecision.Restore, "The staged pair is restored inside the reload.");
            TestRunner.Equal(MountedRetainedIntentDecision.Restore, Custody(false, "Default"), "The staged pair is not restored after the reload.");
        }

        private static void ModeReannouncement()
        {
            var world = new World();
            world.AnnounceMode();
            TestRunner.Equal(1, world.ModeCancellations, "Control: an ordinary mode change was swallowed.");
            world.Reload(); world.Reload();
            foreach (var kmcFirst in new[] { true, false })
            {
                world.Frame += 10;
                if (kmcFirst) world.Scope.ObserveAreaDidLoad(world.Frame);
                world.AnnounceMode();
                if (!kmcFirst) world.Scope.ObserveAreaDidLoad(world.Frame);
            }
            TestRunner.Equal(1, world.ModeCancellations, "The setting native repeated at OnAreaDidLoad cancelled the pair's work.");
            world.Frame++;
            world.AnnounceMode();
            TestRunner.Equal(2, world.ModeCancellations, "A real mode change after the reload was swallowed.");
            // An abandoned loading process raises no OnAreaDidLoad.
            world.Reload(); world.Scope.ObserveLoaderIdle(); world.AnnounceMode();
            TestRunner.Equal(3, world.ModeCancellations, "An abandoned reload swallows every later mode change.");
            // The OnAreaDidLoad of an ordinary area load.
            world.Scope.ObserveAreaDidLoad(world.Frame); world.AnnounceMode();
            TestRunner.Equal(4, world.ModeCancellations, "An ordinary load claims the mode notification.");
        }

        private static void ScopeIsFrameBounded()
        {
            var scope = new MountedMechanicsReloadScope();
            TestRunner.True(!scope.IsLive(0) && !scope.IsLive(-1), "A scope that never opened is live.");
            scope.Enter(7);
            TestRunner.True(scope.IsLive(7) && !scope.IsLive(8), "The scope is not bound to its frame.");
            scope.Enter(9); scope.Exit();
            TestRunner.True(!scope.IsLive(9) && scope.Sequence == 2, "The scope stayed live after the native call returned.");
        }
    }
}
