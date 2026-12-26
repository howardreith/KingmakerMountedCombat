using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // The one way a run ends that may have a save or a load outstanding: the public runs of Sprint 08B and the native plans. It is the first
    // thing a finish does, before any teardown. While it waits no stage runs, nothing lets the game go on or gives an order (PlayMayGoOn), and
    // there is no result and no quit; the finish is called again on the next frame.
    internal sealed partial class RuntimeAutomationHost
    {
        private const double SaveDrainSeconds = 150;
        // runEnding from the first finish on; savesWaiting while a save or the root's cleanup is outstanding; savesGivenUp once a
        // save's time is over; savesDrained once the finish has gone on.
        private bool runEnding, savesWaiting, savesGivenUp, savesDrained;
        private double runEndingSince;
        // Since when only records have been outstanding: from the first frame that finds them alone, and anew after every frame that still works.
        private double? savesLeftSince;

        // By the declared scenario: a public run has its offer only after its first stages.
        private bool DrainsSaves => CavalierPublic.Is(request.Scenario) || request.Scenario == RuntimeRequest.CavalierPlanScenario || PassageReload;

        // Only the finish is called any more. A plan has its own cleanup after the wait, which a later frame may still have to continue.
        private bool OnlyFinish => savesWaiting || runEnding && CavalierPublic.Is(request.Scenario);

        // The composition root's cleanup after a failed update, which the result waits for; null for a run that does not drain its saves.
        internal GuardedFailureCleanup GuardedCleanup => DrainsSaves ? guardedCleanup ?? (guardedCleanup = new GuardedFailureCleanup()) : null;
        private GuardedFailureCleanup guardedCleanup;
        // The root's question before that cleanup, asked anew every time.
        internal bool WaitsForSave => DrainsSaves && !savesGivenUp && SavesOutstanding(out _) != null;
        internal double Now => runtimeClock == null ? elapsedSeconds : runtimeClock.Elapsed.TotalSeconds;

        // What a save or a load still has to do, null when nothing is left; also a question for a step that has asked for a save itself. The
        // first six (working) can still change a file and are waited for without a limit; the launcher's own limit stands behind them. The
        // others are only records of work that has ended or never began.
        private string SavesOutstanding(out bool working)
        {
            working = true;
            if (IsLoadingProcessActive()) return "the game is loading or saving";
            if (PassageReload && PassageQueued()) return "the area load is queued";
            // A save that this mod lets wait for running actions: the game says that it does not load, and nothing is written yet.
            if (SaveWaits()) return "a save waits for the world to settle";
            if (persistence != null && persistence.HasSaveAdmissionFence) return "a save is admitted and not ended";
            if (SaveCommitting()) return "a save is being written to disk";
            if (persistence != null && (persistence.ActiveSaveWorkerRunning || persistence.SaveDraining)) return "a save worker is running";
            if (persistence != null && persistence.HasActiveSaveScope) return "the routine of a save has not ended";
            working = false;
            if (NativePersistenceIsolation.HasPendingWrites) return "a save is not closed";
            if (removal != null && removal.CleanupPending) return "the removal preparation checks its save";
            return createStage == 3 && !createCallbackReturned || publicLoadPending ? "the main menu has not called back" : null;
        }

        private static bool SaveWaits() => NativeDeferredSave.Waiting(LoadingProcess.Instance);

        private static bool SaveCommitting() => Game.Instance?.SaveManager?.CommitInProgress == true;

        // True while the run that ends has to wait. A public offer ends with the first call, whatever else is still going on.
        private bool SavesDraining(CavalierClassService service, List<string> failures, JObject evidence)
        {
            if (!DrainsSaves) return false;
            if (!runEnding)
            {
                runEnding = true;
                runEndingSince = elapsedSeconds;
                if (publicOffer != null)
                {
                    publicOffer.Close();
                    BindPublicEvidence(evidence);
                    if (!WithdrawCreatePublication(service)) failures.Add("The class could not be taken back at the end.");
                }
            }
            // Once over, the saves are asked again only for the root's cleanup, which may not touch a world that is being written.
            string waits = null;
            if (!savesGivenUp && (!savesDrained || !GuardedCleanup.MayEnd)) waits = SavesOutstanding(out var working) is string found ? SavesLeft(found, working, failures, evidence) : null;
            // The save first, then the root's cleanup, if an update has failed; its own state says when that is over.
            savesWaiting = waits != null || !GuardedCleanup.MayEnd;
            if (!savesWaiting) savesDrained = true;
            if (savesWaiting && planSaving && failures.Count == 0) failures.Add("The run ended while its one save was outstanding: " + (waits ?? "the cleanup after a failed update") + ".");
            if (failures.Count != 0 && (savesWaiting || publicOffer != null)) HoldWorld(evidence);
            if (GuardedCleanup.State != GuardedCleanupState.NotNeeded)
                evidence["cleanup"] = new JObject { ["state"] = GuardedCleanup.State.ToString(), ["attempts"] = GuardedCleanup.Attempts, ["last"] = GuardedCleanup.Last };
            if (GuardedCleanup.State == GuardedCleanupState.Failed)
                AbortedOnce(failures, "The mod's own cleanup after the failed update did not succeed in " + GuardedFailureCleanup.BoundSeconds + " seconds: " + GuardedCleanup.Last);
            return savesWaiting;
        }

        // What is still waited for, or null once its time is over: then it is a failure of the run.
        private string SavesLeft(string waits, bool working, List<string> failures, JObject evidence)
        {
            var seconds = Math.Round(elapsedSeconds - runEndingSince, 1);
            evidence["drain"] = new JObject { ["last"] = waits, ["seconds"] = seconds };
            savesLeftSince = working ? (double?)null : savesLeftSince ?? elapsedSeconds;
            if (working || elapsedSeconds - savesLeftSince.Value < SaveDrainSeconds) return waits;
            failures.Add("Not settled " + seconds + " seconds after the end: " + waits + ".");
            savesGivenUp = true;
            return null;
        }

        // A failed run leaves the world standing as it is: an open level-up window already holds it, an ordinary world is paused. Only a save
        // that still waits for running actions needs the time to go on, or it would never end.
        private void HoldWorld(JObject evidence)
        {
            try
            {
                var game = Game.Instance;
                if (!IsLoadingProcessActive() && !SaveWaits() && game.CurrentlyLoadedArea != null && game.CurrentMode == GameModeType.Default && !game.IsPaused) game.IsPaused = true;
                evidence["held"] = game.CurrentMode.ToString();
            }
            catch (Exception exception) { evidence["held"] = exception.GetType().Name; }
        }
    }
}
