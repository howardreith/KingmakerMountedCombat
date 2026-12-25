using System;
using System.Collections.Generic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // First World fog repair (2026-12-25). The native callback orders of the installed Game.ReloadAreaMechanic (06000CD4)
    // and of the other raiser of OnAreaBeginUnloading (Game.HandleAreaBeginUnloading 06000CC7), driven through the real reload
    // scope and policy, the real relationship coordinator and the real retained-intent decisions in the order the
    // integration composes them. The Unity-side wiring needs the game.
    internal static class FirstWorldReloadTests
    {
        public static void Register(TestRunner runner)
        {
            runner.Run("first world reload: the reported fog cutscene suspends the pair and re-seats it once ordinary play settles", ReportedFogPass);
            runner.Run("first world reload: scenes that follow before control returns hold the pair, never restoring inside Cutscene", FollowingScenesHold);
            runner.Run("first world reload: a second reload before the first settled keeps one custody and restores once", ConsecutiveReloads);
            runner.Run("first world reload: a saved-world replacement, the main menu and a full load keep their own unload handling", OtherUnloadsUnchanged);
            runner.Run("first world reload: a reload in combat or under an owned save keeps the hard cleanup", RefusedSuspensionCleansUp);
            runner.Run("first world reload: an unfinished area transfer keeps its own custody", TransferKeepsCustody);
            runner.Run("first world reload: the pair is judged from where the suspension left it until a scene moves one of them", SuspensionPlacement);
            runner.Run("first world reload: a scope whose native call threw is dead in the next frame", ScopeIsFrameBounded);
        }

        private const string Area = "3db9ff1b0e4bc574b9c0aff2b927214e";

        private sealed class CountingRuntime : IMountedPairRuntime
        {
            internal int Attach;
            internal readonly List<CleanupTrigger> Released = new List<CleanupTrigger>();
            public void AcquireMovementAuthority(MountedPair pair) { }
            public void AttachPresentation(MountedPair pair) { Attach++; }
            public void RestorePresentation(MountedPair pair) { }
            public void RestoreMovementAuthority(MountedPair pair, CleanupTrigger trigger) { Released.Add(trigger); }
        }

        // One world: what the integration reads (mode, loader, combat, owned boundaries) and the pieces it composes.
        private sealed class World
        {
            internal readonly CountingRuntime Runtime = new CountingRuntime();
            internal readonly MountedRelationshipCoordinator Pair;
            internal readonly MountedMechanicsReloadScope Scope = new MountedMechanicsReloadScope();
            internal string Mode = "Default";
            internal bool Loading, Combat, SaveOwned, UnfinishedTransfer, Retained;
            internal int Frame = 100, Settled, Suspensions, Restores;
            internal float Now;

            internal World()
            {
                Pair = new MountedRelationshipCoordinator(Runtime);
                TestRunner.True(Pair.Mount(Candidate()).Succeeded, "The fixture pair did not mount.");
                Runtime.Attach = 0;
            }

            internal MountedPairCandidate Candidate() => new MountedPairCandidate("rider-a", "horse-a")
            {
                RiderIsDirectlyControllable = true, MountIsDirectlyControllable = true, RiderIsAliveAndConscious = true, MountIsAliveAndConscious = true,
                ExactReciprocalCompanionRelationship = true, RiderSizeOrdinal = 4, MountSizeOrdinal = 5, RiderViewAndStockAgentAvailable = true,
                MountViewAndStockAgentAvailable = true, RiderStockAgentEnabled = true, MountStockAgentEnabled = true, RiderAgentOverrideAvailable = true,
                MountAgentOverrideAvailable = true, RiderIsExactlyMedium = true, PartyIsInCombat = Combat, RiderIsInCombat = Combat, MountIsInCombat = Combat,
                SafeMovementMode = MountedGameModePolicy.CanAdmitMountedAction(Mode)
            };

            // MountedLifecycleSubscriber.OnAreaBeginUnloading.
            internal MountedMechanicsReloadSuspension BeginUnloading()
            {
                var outcome = MountedMechanicsReloadPolicy.Decide(Scope.IsLive(Frame), UnfinishedTransfer, () =>
                {
                    if (Pair.State != RelationshipState.Mounted) return Retained;
                    if (Combat || SaveOwned) return false;
                    Suspensions++;
                    Retained = Pair.Dismount(CleanupTrigger.EventSuspension).Succeeded;
                    Settled = 0;
                    return Retained;
                });
                if (outcome == MountedMechanicsReloadSuspension.HardCleanup && Pair.State == RelationshipState.Mounted) Pair.Dismount(CleanupTrigger.AreaUnloading);
                return outcome;
            }

            // Native Game.ReloadAreaMechanic: the event inside the call, then the queued loading process.
            internal MountedMechanicsReloadSuspension Reload()
            {
                Scope.Enter(Frame);
                var outcome = BeginUnloading();
                Scope.Exit();
                Loading = true;
                return outcome;
            }

            // MountedPersistenceService.Update -> RestoreRetainedIntentCore, one frame.
            internal void Update()
            {
                Frame++; Now += 0.1f;
                if (!Retained) return;
                var decision = MountedRetainedIntentPolicy.Decide(MountedRetainedIntentKind.ScriptedEvent, true, Combat, false, Mode,
                    Mode == "Dialog" || Mode == "Cutscene" || Mode == "Rest", Loading, UnfinishedTransfer || SaveOwned, false);
                if (decision != MountedRetainedIntentDecision.Restore) { Settled = 0; return; }
                if (!MountedRetainedIntentPolicy.Settled(++Settled, Settled * 0.1f)) return;
                var candidate = Candidate();
                if (MountedRetainedIntentPolicy.DecidePair(true, true, false, false, candidate.ValidateSavedRelationship(), 2.6f,
                        MountedRetainedIntentPolicy.MaximumSeparationMetres(MountedRetainedIntentKind.ScriptedEvent), true, false,
                        arrivalPlacementHeld: true) != MountedRetainedPairDecision.Restore) return;
                TestRunner.True(Pair.RestoreSaved(candidate).Succeeded, "The settled pair was refused by the saved restoration.");
                Retained = false; Restores++;
            }

            internal void Run(int frames) { for (var i = 0; i < frames; i++) Update(); }
        }

        // Log lines 82243-82260: Cutscene starts, the reload raises the unload, OnAreaDidLoad arrives still in Cutscene.
        private static void ReportedFogPass()
        {
            var world = new World { Mode = "Cutscene" };
            TestRunner.Equal(RelationshipState.Mounted, world.Pair.State, "The cutscene itself dismounted the pair.");
            TestRunner.Equal(MountedMechanicsReloadSuspension.Retained, world.Reload(), "The fog's reload was not recognised (the reported permanent dismount).");
            TestRunner.True(world.Retained && world.Pair.State == RelationshipState.Unmounted, "No custody was kept through the reload.");
            TestRunner.True(world.Runtime.Released.TrueForAll(t => t == CleanupTrigger.EventSuspension), "The reload tore the pair down as an unloaded area.");
            world.Run(40);
            world.Loading = false;
            // OnAreaDidLoad: a restoration here would be refused outright, which the all-pair arrival latches.
            TestRunner.True(world.Candidate().ValidateSavedRelationship() != null, "Control: Cutscene mode admits an attachment; the wait is not needed.");
            world.Run(40);
            TestRunner.Equal(0, world.Restores, "The pair was re-attached inside the cutscene.");
            world.Mode = "Default";
            world.Run(MountedRetainedIntentPolicy.SettleFrames + 1);
            TestRunner.Equal(1, world.Restores, "The pair was not re-seated once ordinary play settled.");
            TestRunner.Equal(RelationshipState.Mounted, world.Pair.State, "The restored pair is not mounted.");
            world.Run(40);
            TestRunner.True(world.Restores == 1 && world.Runtime.Attach == 1, "The pair was attached more than once.");
            // The second pass of the same session.
            world.Mode = "Cutscene";
            TestRunner.Equal(MountedMechanicsReloadSuspension.Retained, world.Reload(), "The second fog pass was not suspended.");
            world.Loading = false; world.Mode = "Default";
            world.Run(MountedRetainedIntentPolicy.SettleFrames + 1);
            TestRunner.Equal(2, world.Restores, "The second fog pass did not re-seat the pair.");
        }

        // Nyrissa_Trial (82306) and Nyrissa_Curse (82368) follow the reload; Default shows for a moment in between.
        private static void FollowingScenesHold()
        {
            var world = new World { Mode = "Cutscene" };
            world.Reload(); world.Run(10); world.Loading = false;
            foreach (var mode in new[] { "Default", "Cutscene", "Dialog", "Default", "Cutscene" })
            {
                world.Mode = mode;
                world.Run(mode == "Default" ? MountedRetainedIntentPolicy.SettleFrames - 1 : 30);
                TestRunner.Equal(0, world.Restores, "The pair was restored during " + mode + " between two scenes.");
            }
            // A fight that a following scene starts: the custody is kept, never adopted into the encounter.
            world.Mode = "Default"; world.Combat = true; world.Run(30);
            TestRunner.True(world.Retained && world.Restores == 0, "The encounter cancelled the custody or adopted the pair.");
            world.Combat = false; world.Run(MountedRetainedIntentPolicy.SettleFrames + 1);
            TestRunner.Equal(1, world.Restores, "The pair stayed dismounted after the scenes and the fight.");
        }

        private static void ConsecutiveReloads()
        {
            var world = new World();
            TestRunner.Equal(MountedMechanicsReloadSuspension.Retained, world.Reload(), "The first reload was not suspended.");
            TestRunner.Equal(MountedMechanicsReloadSuspension.Retained, world.Reload(), "The second reload dropped the custody of the first.");
            world.Run(20);
            TestRunner.True(world.Suspensions == 1 && world.Restores == 0, "A queued reload was not waited for, or the pair was captured twice.");
            world.Loading = false; world.Run(20);
            TestRunner.Equal(1, world.Restores, "Two reloads did not restore exactly once.");
        }

        private static void OtherUnloadsUnchanged()
        {
            var world = new World();
            // HandleAreaBeginUnloading raises the same event outside any reload call.
            TestRunner.Equal(MountedMechanicsReloadSuspension.NotReload, world.BeginUnloading(), "A full unload was taken for a reload.");
            TestRunner.True(world.Pair.State == RelationshipState.Mounted && !world.Retained, "The policy acted on an unload it does not own.");
            // The full unload of a world replacement that follows a reload in the same frame, after the reload call returned.
            world.Reload();
            TestRunner.Equal(MountedMechanicsReloadSuspension.NotReload, world.BeginUnloading(), "The reload's scope outlived its native call.");
        }

        private static void RefusedSuspensionCleansUp()
        {
            foreach (var combat in new[] { true, false })
            {
                var world = new World { Combat = combat, SaveOwned = !combat };
                TestRunner.Equal(MountedMechanicsReloadSuspension.HardCleanup, world.Reload(), "A refused suspension did not fall back to the cleanup.");
                TestRunner.True(world.Pair.State == RelationshipState.Unmounted && world.Runtime.Released.Contains(CleanupTrigger.AreaUnloading),
                    "The refused pair was left attached through the reload.");
                world.Combat = world.SaveOwned = world.Loading = false;
                world.Run(60);
                TestRunner.Equal(0, world.Restores, "A pair that was cleaned up remounted by itself.");
            }
        }

        private static void TransferKeepsCustody()
        {
            var world = new World { UnfinishedTransfer = true };
            TestRunner.Equal(MountedMechanicsReloadSuspension.LeaveToTransfer, world.Reload(), "The reload took the pairs of an unfinished transfer.");
            TestRunner.True(world.Suspensions == 0 && !world.Retained, "The reload suspended a pair the transfer owns.");
        }

        private static void SuspensionPlacement()
        {
            // A big mount's rider is set down farther away than a scene-staged pair may stand: no walk, no wait.
            var placed = new MountedRetainedArrivalPlacement(Area, 10f, 0f, 5f, 12.6f, 0f, 5f);
            var scene = MountedRetainedIntentPolicy.MaximumSeparationMetres(MountedRetainedIntentKind.ScriptedEvent);
            MountedRetainedPairDecision Decide(string area, float riderX)
            {
                var held = MountedRetainedIntentPolicy.StandsAtArrivalPlacement(placed, area, true, riderX, 0f, 5f, 12.6f, 0f, 5f);
                return MountedRetainedIntentPolicy.DecidePair(true, true, false, false, null, Math.Abs(12.6f - riderX), scene, true, false, false,
                    MountedRegroupState.Available, arrivalPlacementHeld: held);
            }
            TestRunner.True(2.6f > scene, "Control: the placement is already inside the scene separation.");
            TestRunner.Equal(MountedRetainedPairDecision.Restore, Decide(Area, 10f), "A pair nobody moved had to walk together first.");
            // A following scene moved the rider: the staging rules decide, the rider is never pulled back across the scene.
            TestRunner.Equal(MountedRetainedPairDecision.Regroup, Decide(Area, 2f), "A rider a later scene moved was snapped back to the mount.");
            TestRunner.Equal(MountedRetainedPairDecision.Regroup, Decide("other", 10f), "The placement was honoured in another area.");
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
