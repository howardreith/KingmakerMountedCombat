using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // Travel-encounter repair (2026-12-12): a pair that rode across the world map and was caught by a random encounter
    // (including a failed avoidance) lost its saddle. Installed order, read from IL (scripts/Test-PostLoadViewReadinessContracts.ps1,
    // TRAVEL group): GlobalMapRules.EnterEncounter loads the encounter area; Game.OnAreaLoaded runs
    // CombatEncounterInitializer.StartCombatIfNeeded, which only puts the party into the enemies' memory; the party's
    // views stay asleep until the first Default tick after the loader is idle, where GameMode.Tick runs
    // SleepingUnitsController (wake) and then UnitCombatJoinController (the only caller of UnitEntityData.JoinCombat).
    // The ordinary retained-intent restore needs five settled frames and 0.3 s, and combat cancels world-map custody, so
    // the pair was dropped with "Automatic remount cancelled because combat began".
    //
    // What runs here is production code: MountedTravelEncounterPolicy, the same arrival, restore and pair decisions as
    // the other S02 tests (MountedRetainedIntentPolicy), the real coordinator and registry, the save conversion and
    // adoption of a world-map record, the out-of-combat arming and native-encounter ownership predicates
    // (UnifiedMountedTurnPolicy) and the real PairedActivation. The harness stands where the integration stands and calls
    // them in the order MountedPersistenceService.RestoreFreshTravelBeforeCombatJoin and RestoreRetainedIntentCore(true)
    // call them; the native tick order is the one the IL contracts check. Nothing here is native evidence: the first
    // round still has to be verified in the game.
    internal static partial class PostLoadViewReadinessTests
    {
        private static void RegisterTravelEncounter(TestRunner runner)
        {
            RegisterLoadedArrival(runner);
            runner.Run("Travel encounter: departure evidence, arrival marking and the before-join gate are exact", TravelPolicyIsExact);
            runner.Run("Travel encounter: without the combat-join restore the caught pair is cancelled by combat, as reported on 0.2.20", TravelPriorFlowLosesThePair);
            runner.Run("Travel encounter: uninterrupted travel, turn-based: one restoration before the join, same owner, no Mount, no pending row, one paired first turn", TravelUninterruptedTurnBased);
            runner.Run("Travel encounter: the pairing is taken at combat start, before the roster, so a modelled enemies-first surprise order keeps one paired turn", TravelSurpriseRoundEnemiesFirst);
            runner.Run("Travel encounter: real-time: the pair is mounted before the join and stays mounted in the fight", TravelRealTime);
            runner.Run("Travel encounter: a reloaded world-map save restores before the join and is armed in the same callback", TravelReloadedWorldMapSave);
            runner.Run("Travel encounter: several riders with one invalid pair: the valid pairs restore, the invalid pair keeps its ordinary outcome", TravelSeveralRidersOneInvalid);
            runner.Run("Travel encounter: ordinary arrivals, an on-foot traveler and a manual dismount are unchanged", TravelOrdinaryCasesUnchanged);
            runner.Run("Travel encounter: a camp ambush, a staged scene, a replaced world and a save loaded in the encounter area keep their established rules", TravelEstablishedRulesKept);
            runner.Run("Travel encounter: the evidence is spent once, bound to its area, and never attaches to sleeping views", TravelEvidenceIsBounded);
            runner.Run("Travel encounter (review F1): the evidence waits, bounded, for the arrival's own transfer and deferred save, then restores", TravelWaitsForOwnTransferAndSave);
            runner.Run("Travel encounter (review F2, F6, F7): a peaceful exit, another destination, staged rows and a held owner are never marked", TravelEvidenceNeedsTheEncounterRider);
            runner.Run("Travel encounter (review F3, F5, F8): a scene spends the evidence, a fighting actor or a selector-covered sleeper is left alone", TravelSceneCombatAndSelector);
            runner.Run("Travel encounter (review R5 F1): a rider a scripted placement moved before arrival keeps the ordinary selector restore beside a marked rider", TravelScenePlacedRiderUnderSelector);
            runner.Run("Travel encounter (review R3 F2): a walker in custody beside a rider is never attached at the encounter's entry, even with the selector open", TravelWalkerHeldAtEntry);
            runner.Run("Travel encounter (review R2 F1, F5, F6): an actor already fighting loses its evidence during a wait, a scene between two updates spends it, a selector open at placement attaches nothing", TravelRoundTwo);
        }

        private static void RegisterLoadedArrival(TestRunner runner)
        {
            runner.Run("Travel encounter (KI08A): the arrival autosave, loaded, starts the fight mounted, once, paired, as the arrival itself; a second load of it does the same", TravelLoadedArrivalAutosave);
            runner.Run("Travel encounter (KI08A): without proof in the save the riders stay on foot in that fight", TravelLoadedWithoutProof);
            runner.Run("Travel encounter (KI08A): the mark needs every part of the proof, and only a rider's placement is saved in an encounter", TravelLoadedPolicyIsExact);
        }

        // The save the game writes on arrival, before the party's first step: the pairs are still in custody.
        private static string ArrivalAutosave(out Pair[] pairs, out Row[] rows, string profile = MountedRiderProfileCatalog.MediumHorseId)
        {
            var arrival = CaughtOnTheRoad(2, out pairs, out rows);
            arrival.ProfileId = profile;
            arrival.EncounterArea = true;
            return arrival.Save(SaveCampaign, EncounterArea, SaveTicks);
        }

        private static Harness LoadArrival(string text, Pair[] saved, out Pair[] again, Action<Harness> before = null, Action<Pair[]> placed = null)
        {
            var loaded = new Harness { EncounterArea = true };
            again = saved.Select(pair => loaded.AddLoaded(pair)).ToArray();
            for (var i = 0; i < again.Length; i++) { again[i].Rider.X = 3f * i; again[i].Mount.X = 3f * i + 1.5f; }
            placed?.Invoke(again);
            before?.Invoke(loaded);
            loaded.Loading = true;
            TestRunner.True(loaded.Adopt(text, SaveCampaign, EncounterArea, SaveTicks), "The arrival autosave was not adopted.");
            return loaded;
        }

        private static void TravelLoadedArrivalAutosave()
        {
            foreach (var turnBased in new[] { true, false })
            {
                string text = null; Pair[] saved = null; Row[] rows = null;
                // The same save twice, then one with a newer mount: what the save proves has nothing to do with the animal.
                for (var load = 0; load < 3; load++)
                {
                    if (load != 1) text = ArrivalAutosave(out saved, out rows, load == 0 ? MountedRiderProfileCatalog.MediumHorseId : MountedRiderProfileCatalog.MediumBearId);
                    var loaded = LoadArrival(text, saved, out var again);
                    TestRunner.True(loaded.Retained.Count == 2 && loaded.Retained.All(row => row.FreshTravelArea == EncounterArea), "A loaded arrival was not marked.");
                    var custody = loaded.Retained.ToArray();
                    FirstDefaultTick(loaded, 0.05f, turnBased, again);
                    for (var i = 0; i < 2; i++)
                    {
                        TestRunner.True(custody[i].OwnerId == rows[i].OwnerId, "The load changed the owner.");
                        AssertRestoredBeforeJoin(loaded, again[i], custody[i], "Loaded arrival " + i, 0);
                        if (turnBased) AssertPairedFirstTurn(again[i], "Loaded arrival " + i);
                    }
                    loaded.BeforeCombatJoin(0.1f);
                    loaded.Play(0.1f, 20);
                    TestRunner.True(again.All(pair => pair.Mounted && pair.SavedRestores == 1) && loaded.PrefixEvaluations == 1, "A loaded arrival was restored again.");
                }
            }
        }

        private static void TravelLoadedWithoutProof()
        {
            var text = ArrivalAutosave(out var saved, out _);
            Action<string, Harness, Pair[]> onFoot = (why, loaded, again) =>
            {
                TestRunner.True(loaded.Retained.All(row => row.FreshTravelArea == null), why + ": the load was marked.");
                FirstDefaultTick(loaded, 0.05f, true, again);
                loaded.Play(0.1f, 20);
                TestRunner.True(again.All(pair => !pair.Mounted && pair.SavedRestores == 0 && pair.Activation == null) && loaded.Retained.Count == 0, why + ": somebody was put on a mount.");
            };
            onFoot("No encounter here", LoadArrival(text, saved, out var a, world => world.EncounterArea = false), a);
            onFoot("A camp was attacked", LoadArrival(text, saved, out var b, world => world.CampEncounter = true), b);
            onFoot("The fight was already on", LoadArrival(text, saved, out var c, world => { world.Combat = true; foreach (var pair in world.Pairs) pair.Rider.InCombat = pair.Mount.InCombat = true; }), c);
            onFoot("They stand elsewhere", LoadArrival(text, saved, out var d, null, pairs => { foreach (var pair in pairs) pair.Rider.X += 0.5f; }), d);

            // One of two moved: the other one rides.
            var mixed = LoadArrival(text, saved, out var two, null, pairs => pairs[1].Mount.X += 0.5f);
            FirstDefaultTick(mixed, 0.05f, true, two);
            TestRunner.True(two[0].Mounted && two[0].Activation != null && !two[1].Mounted, "One moved pair decided for the other.");

            // A scene that begins before the first step spends the proof.
            var scene = LoadArrival(text, saved, out var staged);
            scene.ModeStart("Cutscene"); scene.ModeStart("Default");
            onFoot("A scene came first", scene, staged);

            // A rider who was on foot when the party left: saved without the place, loaded on foot.
            var walkers = CaughtOnTheRoad(1, out var walker, out _);
            walkers.EncounterArea = true;
            walkers.Retained.Single().RodeMounted = false;
            var afoot = walkers.Save(SaveCampaign, EncounterArea, SaveTicks);
            TestRunner.True(MountedRetainedIntentRecord.Decode(afoot).Pairs.Single().Arrival == null, "A walker's save claims that they rode in.");
            onFoot("A walker", LoadArrival(afoot, walker, out var e), e);
        }

        private static void TravelLoadedPolicyIsExact()
        {
            foreach (MountedRetainedIntentKind kind in Enum.GetValues(typeof(MountedRetainedIntentKind)))
                for (var bits = 0; bits < 64; bits++)
                {
                    bool stands = (bits & 1) != 0, encounter = (bits & 2) != 0, camp = (bits & 4) != 0, party = (bits & 8) != 0, rider = (bits & 16) != 0, mount = (bits & 32) != 0;
                    TestRunner.Equal(kind == MountedRetainedIntentKind.WorldMapTravel && bits == 3,
                        MountedTravelEncounterPolicy.MarksLoadedArrival(kind, stands, encounter, camp, party, rider, mount), "The load was misjudged: " + kind + "/" + bits + ".");
                }
            TestRunner.True(MountedTravelEncounterPolicy.SavesArrivalPlacement(true, true) && MountedTravelEncounterPolicy.SavesArrivalPlacement(true, false) &&
                MountedTravelEncounterPolicy.SavesArrivalPlacement(false, false) && !MountedTravelEncounterPolicy.SavesArrivalPlacement(false, true), "The saved placement was misjudged.");
        }

        private const string WorldMapArea = "9abcdef0123456789abcdef012345678", EncounterArea = "456789abcdef0123456789abcdef0123";

        private sealed partial class Harness
        {
            // AreaTransfer.FreshWorldMapTravel of the arrival transfer (MountedTravelEncounterPolicy.DepartsFreshWorldMapTravel).
            internal bool FreshWorldMapTravel;
            // False: RestoreRetainedPair as it was before this repair (arming only at the next mod update).
            internal bool ArmOnRestore = true;
            // False: the build without the native combat-join prefix.
            internal bool CombatJoinPrefix = true;
            // areaTransfer == null once CompleteAreaTransitionIfReady has run at the prefix.
            internal bool TransferRetired = true;
            // Game.State.LoadedAreaState.Encounter.RestStatus != null (an attack while resting).
            internal bool CampEncounter;
            // Game.State.LoadedAreaState.Encounter != null (the area belongs to a random encounter; the game saves it).
            internal bool EncounterArea;
            // A save owns the boundary (HasActiveSaveScope, SaveDraining, SaveSuspended, HasSaveAdmissionFence).
            internal bool SaveOwned;
            // A native scene (Dialog, Cutscene, the cutscene lock) or Rest is active.
            internal bool SceneOrRest;

            // MountedLifecycleSubscriber.OnGameModeStart: a scene or Rest spends the travel evidence at its start.
            internal void ModeStart(string mode)
            {
                if (MountedTravelEncounterPolicy.SpentByNativeScene(MountedSceneContinuityPolicy.IsSceneMode(mode), mode == "Rest"))
                    foreach (var row in Retained) row.FreshTravelArea = null;
            }
            // PairHeldByDetachedCleanup at placement.
            internal bool HeldByCleanup;
            internal int FreshTravelWaits;
            internal MountedTravelArrivalDecision LastTravelDecision = MountedTravelArrivalDecision.NotApplicable;
            internal int PrefixEvaluations;

            // MountedPairTurnParticipant.ArmPairedEncounter as ArmRestoredPairOutsideCombat and MountedPairActivated call it.
            internal void Arm(Pair pair)
            {
                if (pair.Activation != null || !pair.Mounted) return;
                if (UnifiedMountedTurnPolicy.ShouldArmPairedEncounter(true, true, true, pair.Rider.InCombat, pair.Mount.InCombat, Combat))
                { pair.Armed = true; pair.ArmedSession = World; }
            }

            // MountedPersistenceService.RestoreFreshTravelBeforeCombatJoin at the native UnitCombatJoinController.Tick prefix.
            internal void BeforeCombatJoin(float now)
            {
                if (!CombatJoinPrefix || !Retained.Any(row => row.FreshTravelArea != null)) return;
                PrefixEvaluations++;
                try { Evaluate(now, true); }
                finally { if (LastTravelDecision != MountedTravelArrivalDecision.Wait) foreach (var row in Retained) row.FreshTravelArea = null; }
            }

            // The rest of that native tick: UnitCombatJoinController enrols every awake party unit (rider and mount share
            // the party group), then, turn-based, the CombatController.HandleCombatStart prefix lets an armed pair own
            // the encounter (BeginNativeEncounter) before the roster is built.
            internal void JoinCombat(bool turnBased)
            {
                foreach (var pair in Pairs) { pair.Rider.InCombat = true; pair.Mount.InCombat = true; }
                Combat = true;
                if (!turnBased) return;
                foreach (var pair in Pairs)
                    if (UnifiedMountedTurnPolicy.ShouldOwnNativeEncounterStart(true, pair.Activation != null, pair.Armed,
                            ReferenceEquals(pair.ArmedSession, World), pair.Mounted, true))
                        pair.Activation = new PairedActivation<Actor, object>(pair.Rider, pair.Mount);
            }

            // The first native round: enemy turns, then one turn per paired activation (SuppressPairedCandidate excludes its
            // partner), or rider and mount separately when nothing paired them.
            internal string[] FirstRound(int enemies, bool enemiesFirst)
            {
                var party = new List<string>();
                foreach (var pair in Pairs)
                {
                    if (!pair.Rider.InCombat) continue;
                    if (pair.Activation != null) party.Add("pair:" + pair.Rider.Id);
                    else { party.Add("rider:" + pair.Rider.Id); party.Add("mount:" + pair.Mount.Id); }
                }
                var foes = Enumerable.Range(0, enemies).Select(i => "enemy:" + i);
                return (enemiesFirst ? foes.Concat(party) : party.Concat(foes)).ToArray();
            }
        }

        // Mounted in a local area, suspended for world-map travel (its exact owner and settled participation captured),
        // asleep on the world map, then caught: the arrival transfer departs the world map with that custody, and native
        // places the party in the encounter area inside the loading process with sleeping views.
        private static Harness CaughtOnTheRoad(int riders, out Pair[] pairs, out Row[] rows, bool prefix = true)
        {
            var harness = new Harness { CombatJoinPrefix = prefix, Area = WorldMapArea };
            pairs = new Pair[riders]; rows = new Row[riders];
            for (var i = 0; i < riders; i++)
            {
                pairs[i] = harness.Add();
                harness.MountByPlayer(pairs[i]);
                rows[i] = harness.Suspend(pairs[i]);
                pairs[i].Rider.Sleep(); pairs[i].Mount.Sleep();
            }
            Travel(harness, pairs);
            return harness;
        }

        // GlobalMapRules.EnterEncounter: Game.LoadArea from the world map (departure evidence), then OnAreaLoaded's placement.
        private static void Travel(Harness harness, Pair[] pairs, bool camp = false, bool rest = false, bool encounter = true, bool leadsHere = true)
        {
            harness.FreshWorldMapTravel = MountedTravelEncounterPolicy.DepartsFreshWorldMapTravel(harness.Area == WorldMapArea,
                harness.Retained.Count != 0, harness.Kind, encounter, leadsHere, camp, rest);
            harness.Area = EncounterArea;
            for (var i = 0; i < pairs.Length; i++) { pairs[i].Rider.X = 3f * i; pairs[i].Mount.X = 3f * i + 1.5f; }
            harness.Loading = true;
            harness.Arrive(FullLoadTransfer());
            harness.Mode = "Default";
        }

        // The first native Default tick after the loader is idle, in installed order. The mod update of a frame in which
        // the loader was already idle may run first (one ordinary evaluation, which cannot settle).
        private static void FirstDefaultTick(Harness harness, float now, bool turnBased, params Pair[] awake)
        {
            harness.Loading = false;
            harness.Frame(now);
            foreach (var pair in awake) { pair.Rider.Wake(); pair.Mount.Wake(); }
            harness.BeforeCombatJoin(now);
            harness.JoinCombat(turnBased);
        }

        private static void AssertRestoredBeforeJoin(Harness harness, Pair pair, Row row, string label, int voluntaryMounts = 1)
        {
            TestRunner.True(pair.Mounted, label + ": the pair did not enter the encounter mounted.");
            TestRunner.Equal(1, pair.SavedRestores, label + ": the pair was not restored exactly once.");
            TestRunner.Equal(voluntaryMounts, pair.VoluntaryMounts, label + ": a voluntary Mount was used.");
            TestRunner.True(pair.Owner != null && pair.Owner.Id == row.OwnerId && pair.Owner.Generation == row.Generation &&
                pair.Owner.State == MountedPairOwnershipState.Active, label + ": the pair did not keep its exact owner and generation.");
            TestRunner.True(harness.Retained.All(other => !ReferenceEquals(other.Pair, pair)), label + ": a pending row remained for the pair.");
            TestRunner.True(ReferenceEquals(pair.CapturedRider, pair.Rider.View) && ReferenceEquals(pair.CapturedMount, pair.Mount.View),
                label + ": the attachment did not capture the woken views.");
        }

        private static void AssertPairedFirstTurn(Pair pair, string label)
        {
            TestRunner.True(pair.Activation != null && ReferenceEquals(pair.Activation.Principal, pair.Rider) &&
                ReferenceEquals(pair.Activation.Partner, pair.Mount), label + ": the native combat start did not pair rider and mount.");
        }

        private static void TravelPolicyIsExact()
        {
            var kinds = (MountedRetainedIntentKind[])Enum.GetValues(typeof(MountedRetainedIntentKind));
            for (var bits = 0; bits < 64; bits++)
                foreach (var kind in kinds)
                {
                    bool worldMap = (bits & 1) != 0, carried = (bits & 2) != 0, camp = (bits & 4) != 0, rest = (bits & 8) != 0,
                        encounter = (bits & 16) != 0, leads = (bits & 32) != 0;
                    TestRunner.Equal(worldMap && carried && kind == MountedRetainedIntentKind.WorldMapTravel && encounter && leads && !camp && !rest,
                        MountedTravelEncounterPolicy.DepartsFreshWorldMapTravel(worldMap, carried, kind, encounter, leads, camp, rest),
                        "Departure evidence misjudged for " + bits + "/" + kind + ".");
                    // Diagnostic playtest: the logged refusal is null exactly when the departure qualifies, and names the first
                    // refusing condition otherwise.
                    var refusal = MountedTravelEncounterPolicy.FreshWorldMapTravelRefusal(worldMap, carried, kind, encounter, leads, camp, rest);
                    TestRunner.Equal(MountedTravelEncounterPolicy.DepartsFreshWorldMapTravel(worldMap, carried, kind, encounter, leads, camp, rest),
                        refusal == null, "The departure refusal disagrees with the decision for " + bits + "/" + kind + ".");
                    var expected = !worldMap ? "not the world map" : !carried ? "no world-map travel custody" :
                        kind != MountedRetainedIntentKind.WorldMapTravel ? "carried custody is" : !encounter ? "no world-map encounter" :
                        !leads ? "selected entrance" : camp ? "camp encounter" : rest ? "Rest is active" : null;
                    TestRunner.True(expected == null ? refusal == null : refusal != null && refusal.Contains(expected),
                        "The departure refusal for " + bits + "/" + kind + " named the wrong condition: " + (refusal ?? "none") + ".");
                }
            // A transfer that carries nothing has the WorldMapTravel kind only as a default, and a peaceful exit has no
            // encounter: neither is evidence.
            TestRunner.True(!MountedTravelEncounterPolicy.DepartsFreshWorldMapTravel(true, false, MountedRetainedIntentKind.WorldMapTravel, true, true, false, false) &&
                !MountedTravelEncounterPolicy.DepartsFreshWorldMapTravel(true, true, MountedRetainedIntentKind.WorldMapTravel, false, false, false, false),
                "An empty transfer or a peaceful exit was taken as evidence.");

            foreach (MountedCarriedArrivalDecision arrival in Enum.GetValues(typeof(MountedCarriedArrivalDecision)))
                for (var bits = 0; bits < 32; bits++)
                {
                    bool fresh = (bits & 1) != 0, held = (bits & 2) != 0, rode = (bits & 16) != 0;
                    var refusal = (bits & 4) != 0 ? "refused" : null;
                    var views = (bits & 8) != 0 ? MountedRestoreViewReadinessPolicy.NotReady : null;
                    TestRunner.Equal(fresh && rode && arrival == MountedCarriedArrivalDecision.Retain && !held && refusal == null && views != null,
                        MountedTravelEncounterPolicy.MarksFreshArrival(fresh, rode, arrival, held, refusal, views),
                        "Arrival marking misjudged for " + arrival + "/" + bits + ".");
                }
            // Review R4 F7: the entrance EnterEncounter selects; another entrance object of the same area is not it.
            const string good = "good", fallback = "default", entrance = "custom";
            TestRunner.Equal(fallback, MountedTravelEncounterPolicy.SelectEncounterEntrance(true, false, false, good, fallback, entrance), "A failed avoidance did not select the default entrance.");
            TestRunner.Equal(good, MountedTravelEncounterPolicy.SelectEncounterEntrance(true, false, true, good, fallback, entrance), "A passed avoidance did not select the good entrance.");
            TestRunner.Equal(fallback, MountedTravelEncounterPolicy.SelectEncounterEntrance(true, false, true, null, fallback, entrance), "A passed avoidance without a good entrance did not fall back.");
            TestRunner.Equal(entrance, MountedTravelEncounterPolicy.SelectEncounterEntrance(false, true, false, good, fallback, entrance), "A custom encounter did not select its entrance.");
            TestRunner.True(MountedTravelEncounterPolicy.SelectEncounterEntrance<string>(false, false, true, good, fallback, entrance) == null, "A book event selected an entrance.");
            TestRunner.True(!ReferenceEquals(MountedTravelEncounterPolicy.SelectEncounterEntrance(true, false, false, good, fallback, entrance), new string('d', 1) + "efault"),
                "Another entrance object with the same name was taken for the selected one.");
            for (var bits = 0; bits < 4; bits++)
                TestRunner.Equal(bits != 0, MountedTravelEncounterPolicy.SpentByNativeScene((bits & 1) != 0, (bits & 2) != 0), "Scene spending misjudged for " + bits + ".");

            var modes = new[] { "Default", "Pause", "Dialog", "Cutscene", "Rest", "GlobalMap", "None" };
            foreach (MountedRetainedIntentDecision ordinary in Enum.GetValues(typeof(MountedRetainedIntentDecision)))
                foreach (var mode in modes)
                    foreach (var waited in new[] { 0, MountedTravelEncounterPolicy.MaximumWaitEvaluations - 1, MountedTravelEncounterPolicy.MaximumWaitEvaluations })
                        for (var bits = 0; bits < 256; bits++)
                        {
                            bool present = (bits & 1) != 0, sameArea = (bits & 2) != 0, scene = (bits & 4) != 0, camp = (bits & 8) != 0,
                                party = (bits & 16) != 0, other = (bits & 32) != 0, retired = (bits & 64) != 0, save = (bits & 128) != 0;
                            MountedTravelArrivalDecision expected;
                            if (!present) expected = MountedTravelArrivalDecision.NotApplicable;
                            else if (!sameArea || mode != "Default" || scene || camp || party || other || ordinary == MountedRetainedIntentDecision.Cancel)
                                expected = MountedTravelArrivalDecision.Expire;
                            else if (!retired || save)
                                expected = waited < MountedTravelEncounterPolicy.MaximumWaitEvaluations ? MountedTravelArrivalDecision.Wait : MountedTravelArrivalDecision.Expire;
                            else expected = ordinary == MountedRetainedIntentDecision.Restore ? MountedTravelArrivalDecision.Restore : MountedTravelArrivalDecision.Expire;
                            TestRunner.Equal(expected, MountedTravelEncounterPolicy.DecideBeforeCombatJoin(present, sameArea, mode, scene, camp, party, other,
                                retired, save, waited, ordinary), "The before-join gate misjudged " + ordinary + "/" + mode + "/" + waited + "/" + bits + ".");
                        }
            foreach (MountedRetainedPairDecision decision in Enum.GetValues(typeof(MountedRetainedPairDecision)))
                for (var bits = 0; bits < 8; bits++)
                {
                    bool riderFight = (bits & 1) != 0, mountFight = (bits & 2) != 0, awake = (bits & 4) != 0;
                    TestRunner.Equal(decision == MountedRetainedPairDecision.Restore && !riderFight && !mountFight && awake,
                        MountedTravelEncounterPolicy.RestoresPairBeforeCombatJoin(decision, riderFight, mountFight, awake),
                        "The per-pair filter misjudged " + decision + "/" + bits + ".");
                }

            // The extracted arming and encounter-ownership predicates keep the integration's prior conditions exactly.
            for (var bits = 0; bits < 64; bits++)
            {
                bool enabled = (bits & 1) != 0, rider = (bits & 2) != 0, mount = (bits & 4) != 0, riderFight = (bits & 8) != 0,
                    mountFight = (bits & 16) != 0, party = (bits & 32) != 0;
                TestRunner.Equal(!(!enabled || !rider || !mount || riderFight || mountFight || party),
                    UnifiedMountedTurnPolicy.ShouldArmPairedEncounter(enabled, rider, mount, riderFight, mountFight, party), "Arming changed for " + bits + ".");
                bool activation = (bits & 2) != 0, armed = (bits & 4) != 0, session = (bits & 8) != 0, mounted = (bits & 16) != 0, same = (bits & 32) != 0;
                TestRunner.Equal(!(!enabled || activation || !armed || !session || !mounted || !same),
                    UnifiedMountedTurnPolicy.ShouldOwnNativeEncounterStart(enabled, activation, armed, session, mounted, same), "Encounter ownership changed for " + bits + ".");
            }
        }

        private static void TravelPriorFlowLosesThePair()
        {
            var prior = CaughtOnTheRoad(1, out var pairs, out _, prefix: false);
            var pair = pairs[0];
            TestRunner.True(!pair.Mounted && prior.Retained.Count == 1 && prior.Retained[0].FreshTravelArea == EncounterArea,
                "The caught pair was not deferred for its sleeping views at placement.");
            FirstDefaultTick(prior, 2f, true, pair);
            prior.Frame(2.1f);
            TestRunner.True(!pair.Mounted && pair.SavedRestores == 0 && prior.Retained.Count == 0 && prior.Dropped.SequenceEqual(new[] { "cancelled" }),
                "Without the combat-join restore the pair was not cancelled by combat.");
            TestRunner.True(pair.Activation == null && prior.FirstRound(2, true).SequenceEqual(new[] { "enemy:0", "enemy:1", "rider:" + pair.Rider.Id, "mount:" + pair.Mount.Id }),
                "The prior first round was not two separate turns.");
        }

        private static void TravelUninterruptedTurnBased()
        {
            var harness = CaughtOnTheRoad(1, out var pairs, out var rows);
            var pair = pairs[0];
            TestRunner.True(rows[0].Participation, "The departure did not capture the armed pair's participation.");
            FirstDefaultTick(harness, 2f, true, pair);
            TestRunner.Equal(MountedTravelArrivalDecision.Restore, harness.LastTravelDecision, "The before-join gate did not admit the caught pair.");
            AssertRestoredBeforeJoin(harness, pair, rows[0], "Uninterrupted travel");
            AssertPairedFirstTurn(pair, "Uninterrupted travel");
            TestRunner.True(harness.FirstRound(1, false).SequenceEqual(new[] { "pair:" + pair.Rider.Id, "enemy:0" }), "The mount was scheduled a turn of its own.");
            // The rest of the fight and the ordinary evaluations change nothing.
            harness.Play(2f, 100);
            TestRunner.True(pair.Mounted && pair.SavedRestores == 1 && harness.Retained.Count == 0 && harness.Dropped.Count == 0 && harness.Latch == null,
                "The restored pair did not stay mounted through the fight.");
            TestRunner.Equal(1, harness.Registry.Owners.Length, "A second owner was created.");
        }

        private static void TravelSurpriseRoundEnemiesFirst()
        {
            var harness = CaughtOnTheRoad(1, out var pairs, out var rows);
            var pair = pairs[0];
            FirstDefaultTick(harness, 2f, true, pair);
            AssertRestoredBeforeJoin(harness, pair, rows[0], "Surprise round");
            AssertPairedFirstTurn(pair, "Surprise round");
            // The pairing is taken at the combat start, before the roster and before any turn; the enemies acting first
            // changes neither who is paired nor that the mount has no turn of its own.
            TestRunner.True(harness.FirstRound(3, true).SequenceEqual(new[] { "enemy:0", "enemy:1", "enemy:2", "pair:" + pair.Rider.Id }),
                "A surprise round with the enemies first did not keep one paired turn.");
        }

        private static void TravelRealTime()
        {
            var harness = CaughtOnTheRoad(1, out var pairs, out var rows);
            var pair = pairs[0];
            FirstDefaultTick(harness, 2f, false, pair);
            AssertRestoredBeforeJoin(harness, pair, rows[0], "Real-time");
            TestRunner.True(pair.Activation == null && pair.Armed && pair.Rider.InCombat && pair.Mount.InCombat,
                "Real-time: the pair did not join mounted and armed (no turn-based start exists in real time).");
            harness.Play(2f, 100);
            TestRunner.True(pair.Mounted && pair.SavedRestores == 1 && harness.Dropped.Count == 0, "Real-time: the pair did not stay mounted in the fight.");
        }

        private static void TravelReloadedWorldMapSave()
        {
            foreach (var arm in new[] { true, false })
            {
                // Saved on the world map: the custody record carries identity and owner, never participation.
                var session = new Harness { Area = WorldMapArea };
                var pair = session.Add();
                session.MountByPlayer(pair);
                var row = session.Suspend(pair);
                pair.Rider.Sleep(); pair.Mount.Sleep();
                var text = session.Save(SaveCampaign, WorldMapArea, SaveTicks);
                var loaded = new Harness { ArmOnRestore = arm };
                var again = loaded.AddLoaded(pair);
                TestRunner.True(loaded.Adopt(text, SaveCampaign, WorldMapArea, SaveTicks), "The world-map save was not adopted.");
                var adopted = loaded.Retained.Single();
                TestRunner.True(!adopted.Participation && adopted.FreshTravelArea == null && adopted.OwnerId == row.OwnerId,
                    "The adopted world-map row carried participation, evidence or another owner.");
                // The traveller is caught after the load.
                Travel(loaded, new[] { again });
                TestRunner.True(loaded.Retained.Single().FreshTravelArea == EncounterArea, "The arrival after the load was not marked.");
                FirstDefaultTick(loaded, 2f, true, again);
                // The loaded units were never mounted by the player in this world.
                AssertRestoredBeforeJoin(loaded, again, adopted, "Reloaded world-map save", 0);
                if (arm) AssertPairedFirstTurn(again, "Reloaded world-map save");
                else TestRunner.True(again.Activation == null && loaded.FirstRound(0, false).Length == 2,
                    "Control: without arming in the same callback the reloaded pair should start with two independent turns.");
            }
        }

        private static void TravelSeveralRidersOneInvalid()
        {
            var harness = CaughtOnTheRoad(3, out var pairs, out var rows);
            // The third pair's mount died on the road (permanently ineligible).
            pairs[2].Mount.Alive = false;
            FirstDefaultTick(harness, 2f, true, pairs);
            AssertRestoredBeforeJoin(harness, pairs[0], rows[0], "First rider");
            AssertRestoredBeforeJoin(harness, pairs[1], rows[1], "Second rider");
            AssertPairedFirstTurn(pairs[0], "First rider"); AssertPairedFirstTurn(pairs[1], "Second rider");
            TestRunner.True(!pairs[2].Mounted && pairs[2].SavedRestores == 0 && harness.Retained.Count == 1 &&
                ReferenceEquals(harness.Retained[0].Pair, pairs[2]) && harness.Retained[0].FreshTravelArea == null,
                "The invalid pair was attached, or was not left to the ordinary restore without its evidence.");
            harness.Frame(2.1f);
            TestRunner.True(!pairs[2].Mounted && harness.Retained.Count == 0 && harness.Dropped.Count == 1 && harness.Latch == null &&
                pairs[0].Mounted && pairs[1].Mounted, "The invalid pair did not end dismounted beside the two restored pairs.");
        }

        private static void TravelOrdinaryCasesUnchanged()
        {
            // An ordinary arrival (a door, not the world map): no evidence, so the settle wait applies exactly as before.
            var door = ArriveFromWorldMap(out var walker, out var walkerRow);
            TestRunner.True(walkerRow.FreshTravelArea == null, "An arrival without world-map evidence was marked.");
            door.Loading = false;
            walker.Rider.Wake(); walker.Mount.Wake();
            door.BeforeCombatJoin(0.1f);
            TestRunner.True(!walker.Mounted && door.PrefixEvaluations == 0, "An ordinary arrival was restored before settled play.");
            door.Play(0.1f, 10);
            TestRunner.True(walker.Mounted && walker.SavedRestores == 1, "An ordinary arrival no longer restores in settled play.");

            // An on-foot traveller: nothing to carry, nothing marked, nothing mounted, beside a caught rider.
            var road = new Harness { Area = WorldMapArea };
            var rider = road.Add(); road.MountByPlayer(rider); var riderRow = road.Suspend(rider); rider.Rider.Sleep(); rider.Mount.Sleep();
            var walking = road.Add(); walking.Rider.Sleep(); walking.Mount.Sleep();
            Travel(road, new[] { rider, walking });
            FirstDefaultTick(road, 2f, true, rider, walking);
            AssertRestoredBeforeJoin(road, rider, riderRow, "Caught rider beside a walker");
            TestRunner.True(!walking.Mounted && walking.SavedRestores == 0 && walking.VoluntaryMounts == 0 && walking.Activation == null,
                "The on-foot traveller was mounted or paired.");

            // A manual dismount before the join: the row is released, nothing re-attaches it.
            var manual = CaughtOnTheRoad(1, out var pairs, out _);
            var pair = pairs[0];
            manual.Loading = false;
            pair.Rider.Wake(); pair.Mount.Wake();
            manual.MountByPlayer(pair, 2);
            manual.DismountByPlayer(pair);
            TestRunner.Equal(0, manual.Retained.Count, "A manual dismount left the caught pair pending.");
            manual.BeforeCombatJoin(2f); manual.JoinCombat(true);
            manual.Play(2f, 50);
            TestRunner.True(!pair.Mounted && pair.SavedRestores == 0 && manual.PrefixEvaluations == 0, "A pair the player dismounted was re-attached.");
        }

        private static void TravelEstablishedRulesKept()
        {
            // A camp ambush on the world map (RestStatus on the encounter, Rest active): the established rule stands, the
            // sleeping party is not remounted and the custody is cancelled by the fight.
            foreach (var marker in new[] { "camp", "rest" })
            {
                var camp = new Harness { Area = WorldMapArea };
                var sleeper = camp.Add(); camp.MountByPlayer(sleeper); camp.Suspend(sleeper); sleeper.Rider.Sleep(); sleeper.Mount.Sleep();
                Travel(camp, new[] { sleeper }, camp: marker == "camp", rest: marker == "rest");
                TestRunner.True(!camp.FreshWorldMapTravel && camp.Retained.Single().FreshTravelArea == null, "A camp ambush was marked (" + marker + ").");
                FirstDefaultTick(camp, 2f, true, sleeper);
                camp.Frame(2.1f);
                TestRunner.True(!sleeper.Mounted && sleeper.SavedRestores == 0 && camp.Retained.Count == 0, "A camp ambush remounted the party (" + marker + ").");
            }
            // And the encounter's own RestStatus refuses at the gate even for a marked row.
            var rested = CaughtOnTheRoad(1, out var restedPairs, out _);
            rested.CampEncounter = true;
            FirstDefaultTick(rested, 2f, true, restedPairs);
            TestRunner.True(rested.LastTravelDecision == MountedTravelArrivalDecision.Expire && !restedPairs[0].Mounted, "The camp encounter gate did not refuse.");

            // A staged scene: scene-staging custody is never world-map evidence and is held through the encounter as before.
            var staged = new Harness { Area = WorldMapArea, Kind = MountedRetainedIntentKind.ScriptedEvent };
            var actor = staged.Add(); staged.MountByPlayer(actor); staged.Suspend(actor); actor.Rider.Sleep(); actor.Mount.Sleep();
            Travel(staged, new[] { actor });
            TestRunner.True(staged.Retained.Single().FreshTravelArea == null, "Scene-staging custody was marked.");
            FirstDefaultTick(staged, 2f, true, actor);
            staged.Frame(2.1f);
            TestRunner.True(!actor.Mounted && staged.Retained.Count == 1, "Scene-staging custody was not held through the encounter.");

            // A replaced world before the join: nothing restores into it and the ordinary path cancels.
            var replaced = CaughtOnTheRoad(1, out var oldPairs, out _);
            replaced.World = new object();
            // Straight to the prefix (an ordinary update in between would already cancel the custody of the old world).
            replaced.Loading = false;
            oldPairs[0].Rider.Wake(); oldPairs[0].Mount.Wake();
            replaced.BeforeCombatJoin(2f);
            TestRunner.True(replaced.LastTravelDecision == MountedTravelArrivalDecision.Expire && !oldPairs[0].Mounted,
                "The gate admitted a replaced world.");
            replaced.JoinCombat(true);
            replaced.Frame(2.1f);
            TestRunner.True(!oldPairs[0].Mounted && oldPairs[0].SavedRestores == 0 && replaced.Retained.Count == 0,
                "A caught pair was restored into a replaced world.");

            // A save loaded from an ongoing fight: no transfer, so no evidence; the loaded custody keeps its rules.
            var fight = new Harness { Area = EncounterArea };
            var fighter = fight.Add(); fight.MountByPlayer(fighter); fight.Suspend(fighter);
            var text = fight.Save(SaveCampaign, EncounterArea, SaveTicks);
            var loaded = new Harness();
            var reloaded = loaded.AddLoaded(fighter);
            TestRunner.True(loaded.Adopt(text, SaveCampaign, EncounterArea, SaveTicks), "The fight's save was not adopted.");
            loaded.Combat = true; reloaded.Rider.InCombat = true; reloaded.Mount.InCombat = true;
            loaded.Loading = false;
            reloaded.Rider.Wake(); reloaded.Mount.Wake();
            loaded.BeforeCombatJoin(0.1f);
            loaded.Play(0.1f, 20);
            TestRunner.True(loaded.PrefixEvaluations == 0 && !reloaded.Mounted && reloaded.SavedRestores == 0,
                "A save loaded from a fight was restored by the travel-encounter path.");
            TestRunner.Equal(MountedTravelArrivalDecision.Expire, MountedTravelEncounterPolicy.DecideBeforeCombatJoin(true, true, "Default", false,
                false, true, false, true, false, 0, MountedRetainedIntentDecision.Cancel), "A running fight was admitted at the gate.");
        }

        private static void TravelEvidenceIsBounded()
        {
            // Repeated callbacks: the evidence is spent by the first evaluation; one restoration, one owner.
            var repeated = CaughtOnTheRoad(1, out var pairs, out var rows);
            var pair = pairs[0];
            repeated.Loading = false;
            pair.Rider.Wake(); pair.Mount.Wake();
            for (var i = 0; i < 5; i++) repeated.BeforeCombatJoin(2f + i * 0.01f);
            TestRunner.True(repeated.PrefixEvaluations == 1, "The evidence was evaluated more than once.");
            repeated.JoinCombat(true);
            repeated.BeforeCombatJoin(2.1f);
            AssertRestoredBeforeJoin(repeated, pair, rows[0], "Repeated callback");
            TestRunner.Equal(1, repeated.Registry.Owners.Length, "A repeated callback left a second owner.");

            // Combat before readiness stays the safety control: views still asleep at the prefix attach nothing, the
            // evidence is spent, and the pair is never restored late into the fight.
            var asleep = CaughtOnTheRoad(1, out var sleepers, out _);
            FirstDefaultTick(asleep, 2f, true);
            TestRunner.True(!sleepers[0].Mounted && sleepers[0].SavedRestores == 0 && asleep.Retained.Single().FreshTravelArea == null,
                "Sleeping views were attached, or kept their evidence, at the prefix.");
            sleepers[0].Rider.Wake(); sleepers[0].Mount.Wake();
            asleep.Play(2f, 100);
            TestRunner.True(!sleepers[0].Mounted && sleepers[0].SavedRestores == 0 && asleep.Retained.Count == 0, "A late restore adopted the encounter.");

            // Another area spends the evidence without restoring.
            var elsewhere = CaughtOnTheRoad(1, out var moved, out _);
            elsewhere.Area = OtherArea;
            FirstDefaultTick(elsewhere, 2f, true, moved);
            TestRunner.True(elsewhere.LastTravelDecision == MountedTravelArrivalDecision.Expire && !moved[0].Mounted, "Evidence from another area was used.");
        }

        private static void TravelWaitsForOwnTransferAndSave()
        {
            // The deferred after-entry autosave (the loader reports idle, Default ticks, the transfer cannot retire yet):
            // the marks wait while nobody fights, and the first tick after the save restores.
            foreach (var saveOnly in new[] { false, true })
            {
                var harness = CaughtOnTheRoad(1, out var pairs, out var rows);
                var pair = pairs[0];
                harness.Loading = false;
                pair.Rider.Wake(); pair.Mount.Wake();
                if (saveOnly) harness.SaveOwned = true; else { harness.TransferRetired = false; harness.SaveOwned = true; }
                for (var i = 0; i < 30; i++) { harness.BeforeCombatJoin(2f + i * 0.01f); harness.Frame(2f + i * 0.01f); }
                TestRunner.True(harness.LastTravelDecision == MountedTravelArrivalDecision.Wait && !pair.Mounted &&
                    harness.Retained.Single().FreshTravelArea == EncounterArea, "The evidence did not wait for the arrival's own save (" + saveOnly + ").");
                harness.TransferRetired = true; harness.SaveOwned = false;
                harness.BeforeCombatJoin(2.5f);
                harness.JoinCombat(true);
                AssertRestoredBeforeJoin(harness, pair, rows[0], "After the deferred save");
                AssertPairedFirstTurn(pair, "After the deferred save");
            }
            // A fight that native begins while the save still owns the boundary: nothing restores into it.
            var fight = CaughtOnTheRoad(1, out var fighters, out _);
            fight.Loading = false; fighters[0].Rider.Wake(); fighters[0].Mount.Wake(); fight.SaveOwned = true;
            fight.BeforeCombatJoin(2f); fight.JoinCombat(true);
            fight.BeforeCombatJoin(2.1f);
            TestRunner.True(fight.LastTravelDecision != MountedTravelArrivalDecision.Restore && fight.LastTravelDecision != MountedTravelArrivalDecision.Wait &&
                !fighters[0].Mounted &&
                fight.Retained.Single().FreshTravelArea == null, "A fight during the save was entered mounted or kept the evidence.");
            // The wait is bounded.
            var stuck = CaughtOnTheRoad(1, out var stuckPairs, out _);
            stuck.Loading = false; stuckPairs[0].Rider.Wake(); stuckPairs[0].Mount.Wake(); stuck.TransferRetired = false;
            for (var i = 0; i <= MountedTravelEncounterPolicy.MaximumWaitEvaluations; i++) stuck.BeforeCombatJoin(2f);
            TestRunner.True(stuck.LastTravelDecision == MountedTravelArrivalDecision.Expire && stuck.Retained.Single().FreshTravelArea == null &&
                stuck.PrefixEvaluations == MountedTravelEncounterPolicy.MaximumWaitEvaluations + 1, "The wait was not bounded.");
        }

        private static void TravelEvidenceNeedsTheEncounterRider()
        {
            // A peaceful world-map exit (no current encounter) and an encounter whose entry leads elsewhere: no evidence;
            // the ordinary settle wait applies exactly as before.
            foreach (var peaceful in new[] { true, false })
            {
                var harness = new Harness { Area = WorldMapArea };
                var pair = harness.Add(); harness.MountByPlayer(pair); harness.Suspend(pair); pair.Rider.Sleep(); pair.Mount.Sleep();
                Travel(harness, new[] { pair }, encounter: !peaceful, leadsHere: !peaceful ? false : true);
                TestRunner.True(!harness.FreshWorldMapTravel && harness.Retained.Single().FreshTravelArea == null,
                    "A " + (peaceful ? "peaceful exit" : "transfer to another destination") + " was marked.");
                harness.Loading = false; pair.Rider.Wake(); pair.Mount.Wake();
                harness.BeforeCombatJoin(2f);
                TestRunner.True(!pair.Mounted && harness.PrefixEvaluations == 0, "An unmarked arrival was restored before settled play.");
                harness.Play(2f, 10);
                TestRunner.True(pair.Mounted && pair.SavedRestores == 1, "The ordinary arrival no longer restores in settled play.");
            }
            // Mixed custody: a rider who left mounted beside a pair already held by scene staging. Only the rider is marked.
            var mixed = new Harness { Area = WorldMapArea };
            var rode = mixed.Add(); mixed.MountByPlayer(rode); var rodeRow = mixed.Suspend(rode);
            var staged = mixed.Add(); mixed.MountByPlayer(staged); mixed.Suspend(staged, rodeMounted: false);
            foreach (var pair in new[] { rode, staged }) { pair.Rider.Sleep(); pair.Mount.Sleep(); }
            Travel(mixed, new[] { rode, staged });
            TestRunner.True(mixed.Retained.Single(row => row.Pair == rode).FreshTravelArea == EncounterArea &&
                mixed.Retained.Single(row => row.Pair == staged).FreshTravelArea == null, "Mixed custody marked the staged pair or missed the rider.");
            FirstDefaultTick(mixed, 2f, true, rode, staged);
            AssertRestoredBeforeJoin(mixed, rode, rodeRow, "Mixed custody rider");
            TestRunner.True(!staged.Mounted && staged.SavedRestores == 0, "The staged pair took the travel path.");
            // An earlier owner still holding its cleanup at placement: never marked.
            var held = new Harness { Area = WorldMapArea, HeldByCleanup = true };
            var holder = held.Add(); held.MountByPlayer(holder); held.Suspend(holder); holder.Rider.Sleep(); holder.Mount.Sleep();
            Travel(held, new[] { holder });
            TestRunner.True(held.Retained.Single().FreshTravelArea == null, "A pair held by detached cleanup was marked.");
        }

        private static void TravelScenePlacedRiderUnderSelector()
        {
            var harness = new Harness { Area = WorldMapArea, PartySelector = true };
            var moved = harness.Add(); harness.MountByPlayer(moved); var movedRow = harness.Suspend(moved);
            var still = harness.Add(); harness.MountByPlayer(still); var stillRow = harness.Suspend(still);
            foreach (var pair in new[] { moved, still }) { pair.Rider.Sleep(); pair.Mount.Sleep(); }
            // A scripted placement moved the first pair during the load, before the placement (CompleteFreshTravelPlacement).
            movedRow.ScenePlacedInFlight = true;
            Travel(harness, new[] { moved, still });
            TestRunner.True(moved.Mounted && moved.SavedRestores == 1 && movedRow.FreshTravelArea == null,
                "The moved rider lost the ordinary selector restore at placement.");
            TestRunner.True(!still.Mounted && stillRow.FreshTravelArea == EncounterArea, "The untouched rider was not held for the travel restore.");
            FirstDefaultTick(harness, 2f, true, moved, still);
            AssertRestoredBeforeJoin(harness, still, stillRow, "Untouched rider beside a moved one");
            TestRunner.True(moved.Mounted && moved.SavedRestores == 1, "The moved rider was restored twice or lost.");
        }

        private static void TravelWalkerHeldAtEntry()
        {
            for (var bits = 0; bits < 8; bits++)
                foreach (MountedCarriedArrivalDecision arrival in Enum.GetValues(typeof(MountedCarriedArrivalDecision)))
                {
                    bool fresh = (bits & 1) != 0, rodeOnto = (bits & 2) != 0;
                    TestRunner.Equal(fresh && !rodeOnto && arrival == MountedCarriedArrivalDecision.Restore,
                        MountedTravelEncounterPolicy.HoldsWalkerAtEncounterEntry(fresh, rodeOnto, arrival), "Walker hold misjudged for " + bits + "/" + arrival + ".");
                }
            var mixed = new Harness { Area = WorldMapArea, PartySelector = true };
            var rode = mixed.Add(); mixed.MountByPlayer(rode); var rodeRow = mixed.Suspend(rode);
            var staged = mixed.Add(); mixed.MountByPlayer(staged); mixed.Suspend(staged, rodeMounted: false);
            foreach (var pair in new[] { rode, staged }) { pair.Rider.Sleep(); pair.Mount.Sleep(); }
            Travel(mixed, new[] { rode, staged });
            TestRunner.True(!staged.Mounted && staged.SavedRestores == 0 && !rode.Mounted, "The selector attached a pair at the encounter's entry.");
            FirstDefaultTick(mixed, 2f, true, rode, staged);
            mixed.Frame(2.1f);
            AssertRestoredBeforeJoin(mixed, rode, rodeRow, "Rider beside a walker under the selector");
            TestRunner.True(!staged.Mounted && staged.SavedRestores == 0, "The walker entered the encounter mounted.");
            // Without an encounter (a peaceful arrival) the same walker keeps the established immediate restore.
            var peaceful = new Harness { Area = WorldMapArea, PartySelector = true };
            var walker = peaceful.Add(); peaceful.MountByPlayer(walker); peaceful.Suspend(walker, rodeMounted: false);
            walker.Rider.Sleep(); walker.Mount.Sleep();
            Travel(peaceful, new[] { walker }, encounter: false);
            TestRunner.True(walker.Mounted && walker.SavedRestores == 1, "A peaceful arrival's established restore changed.");
        }

        private static void TravelRoundTwo()
        {
            // R2 F1: during the save wait one pair's mount is enrolled while the party flag is still clear: only that row
            // loses its evidence, and it never restores through the travel path afterwards.
            var harness = CaughtOnTheRoad(2, out var pairs, out var rows);
            harness.Loading = false; harness.SaveOwned = true;
            foreach (var pair in pairs) { pair.Rider.Wake(); pair.Mount.Wake(); }
            pairs[1].Mount.InCombat = true;
            harness.BeforeCombatJoin(2f);
            TestRunner.True(harness.LastTravelDecision == MountedTravelArrivalDecision.Wait &&
                harness.Retained.Single(row => row.Pair == pairs[0]).FreshTravelArea == EncounterArea &&
                harness.Retained.Single(row => row.Pair == pairs[1]).FreshTravelArea == null, "The fighting pair kept its evidence, or the other lost it.");
            pairs[1].Mount.InCombat = false; harness.SaveOwned = false;
            harness.BeforeCombatJoin(2.1f);
            AssertRestoredBeforeJoin(harness, pairs[0], rows[0], "The pair beside a briefly fighting mount");
            TestRunner.True(!pairs[1].Mounted && pairs[1].SavedRestores == 0, "A pair whose mount had fought restored through the travel path.");

            // R2 F5: a Dialog that starts and stops between two mod updates spends the evidence at its start.
            var brief = CaughtOnTheRoad(1, out var briefPairs, out _);
            brief.ModeStart("Dialog");
            TestRunner.True(brief.Retained.Single().FreshTravelArea == null, "A brief scene left the evidence intact.");
            var calm = CaughtOnTheRoad(1, out _, out _);
            calm.ModeStart("Pause"); calm.ModeStart("Default");
            TestRunner.True(calm.Retained.Single().FreshTravelArea == EncounterArea, "A pause spent the evidence.");

            // R2 F6: the party selector already open at placement over sleeping views: nothing attaches at placement; the
            // pair is marked and restores once native wakes it, before the join.
            var open = new Harness { Area = WorldMapArea, PartySelector = true };
            var rider = open.Add(); open.MountByPlayer(rider); var riderRow = open.Suspend(rider); rider.Rider.Sleep(); rider.Mount.Sleep();
            Travel(open, new[] { rider });
            TestRunner.True(!rider.Mounted && rider.SavedRestores == 0 && open.Retained.Single().FreshTravelArea == EncounterArea,
                "The selector attached sleeping views at placement or the rider was not marked.");
            FirstDefaultTick(open, 2f, true, rider);
            AssertRestoredBeforeJoin(open, rider, riderRow, "Selector open at placement");
            // And an ordinary arrival under the selector keeps its S02 behaviour (attached at placement, as the invariant allows).
            var ordinary = ArriveFromWorldMap(out var under, out _, partySelector: true);
            TestRunner.True(under.Mounted && under.SavedRestores == 1, "The S02 selector allowance changed for an ordinary arrival.");
        }

        private static void TravelSceneCombatAndSelector()
        {
            // A scene (or Rest) between the arrival and the first Default tick spends the evidence; a pause keeps it.
            foreach (var mode in new[] { "Dialog", "Cutscene", "Rest" })
            {
                var harness = CaughtOnTheRoad(1, out var pairs, out _);
                harness.Loading = false;
                harness.Mode = mode; harness.SceneOrRest = true;
                harness.Frame(2f);
                TestRunner.True(harness.Retained.Single().FreshTravelArea == null, mode + " did not spend the evidence.");
                harness.Mode = "Default"; harness.SceneOrRest = false;
                pairs[0].Rider.Wake(); pairs[0].Mount.Wake();
                harness.BeforeCombatJoin(2.1f); harness.JoinCombat(true);
                TestRunner.True(!pairs[0].Mounted && harness.PrefixEvaluations == 0, "A pair restored after " + mode + " through the travel path.");
            }
            var paused = CaughtOnTheRoad(1, out var still, out var stillRows);
            paused.Loading = false; paused.Mode = "Pause";
            paused.Play(2f, 20);
            TestRunner.True(paused.Retained.Single().FreshTravelArea == EncounterArea, "A pause spent the evidence.");
            paused.Mode = "Default";
            FirstDefaultTick(paused, 4.1f, true, still);
            AssertRestoredBeforeJoin(paused, still[0], stillRows[0], "After a pause");

            // One pair's mount is already in combat while the party flag is clear: only that pair is left alone.
            var mixed = CaughtOnTheRoad(2, out var pairs2, out var rows2);
            mixed.Loading = false;
            foreach (var pair in pairs2) { pair.Rider.Wake(); pair.Mount.Wake(); }
            pairs2[1].Mount.InCombat = true;
            mixed.BeforeCombatJoin(2f);
            AssertRestoredBeforeJoin(mixed, pairs2[0], rows2[0], "The healthy pair beside a fighting mount");
            TestRunner.True(!pairs2[1].Mounted && pairs2[1].SavedRestores == 0, "A pair whose mount was in combat was restored before the join.");

            // The native party selector over sleeping views: the ordinary readiness admits them, the travel path does not.
            var covered = CaughtOnTheRoad(1, out var sleepers, out _);
            covered.Loading = false; covered.PartySelector = true;
            covered.BeforeCombatJoin(2f);
            TestRunner.True(!sleepers[0].Mounted && sleepers[0].SavedRestores == 0, "Selector-covered sleeping views were attached before the join.");
        }
    }
}
