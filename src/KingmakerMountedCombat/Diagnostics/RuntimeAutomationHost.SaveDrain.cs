using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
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
        // runEnding from the first finish on; savesWaiting only while something is outstanding.
        private bool runEnding, savesWaiting, savesGivenUp, rootAwaited, savesDrained;
        private double runEndingSince;
        // Since when only records have been outstanding: from the first frame that finds them alone, and anew after every frame that still works.
        private double? savesLeftSince;

        private bool DrainsSaves => publicOffer != null || request.Scenario == RuntimeRequest.CavalierPlanScenario;

        // Only the finish is called any more. A plan has its own cleanup after the wait, which a later frame may still have to continue.
        private bool OnlyFinish => savesWaiting || publicOffer != null && runEnding;

        // After an update failure the composition root and the run end in this order: the save settles, the root's own cleanup runs once, the
        // run gives its result and the game may quit. WaitsForSave is asked anew every time, so the root cleans up in the first frame without a
        // save; RootCleanupPending is the root's answer, which the finish waits for. Null: no update has failed, and no cleanup will come.
        internal bool WaitsForSave => DrainsSaves && runEnding && !savesGivenUp && !savesDrained && SavesOutstanding(out _) != null;
        internal Func<bool> RootCleanupPending { get; set; }
        // From such a failure on no ordinary pair update follows, whatever is still waited for.
        internal bool EndsAfterFailure => DrainsSaves && RootCleanupPending != null;

        // The root has handled the failure. If its cleanup is done, the run ends here: a next frame may fail again before it reaches the run.
        internal void AfterRootCleanup()
        {
            if (disposed || completed || !EndsAfterFailure || !runEnding || RootCleanupPending()) return;
            try { if (CavalierPublic.IsCreate(request.Scenario)) FinishCavalierIsolatedCreate(CavalierClass); else FinishCavalierIsolatedCold(); }
            catch (Exception exception) { logger.Exception("The end of a failed run", exception); }
        }

        // What a save or a load still has to do, null when nothing is left; also a question for a step that has asked for a save itself. The
        // first six (working) can still change a file and are waited for without a limit; the launcher's own limit stands behind them. The
        // others are only records of work that has ended or never began.
        private string SavesOutstanding(out bool working)
        {
            working = true;
            if (IsLoadingProcessActive()) return "the game is loading or saving";
            // A save that this mod lets wait for running actions: the game says that it does not load, and nothing is written yet.
            if (SaveWaits()) return "a save waits for the world to settle";
            if (persistence != null && persistence.HasSaveAdmissionFence) return "a save is admitted and not ended";
            if (SaveCommitting()) return "a save is being written to disk";
            if (persistence != null && (persistence.ActiveSaveWorkerRunning || persistence.SaveDraining)) return "a save worker is running";
            if (persistence != null && persistence.HasActiveSaveScope) return "the routine of a save has not ended";
            working = false;
            if (NativePersistenceIsolation.HasPendingWrites) return "a save is not closed";
            if (removal != null && removal.State == RemovalPreparationState.Saving) return "the removal preparation checks its save";
            return createStage == 3 && !createCallbackReturned || publicLoadPending ? "the main menu has not called back" : null;
        }

        private static bool SaveWaits() => NativeDeferredSave.Waiting(LoadingProcess.Instance);

        private static bool SaveCommitting() => Game.Instance?.SaveManager?.CommitInProgress == true;

        // True while the run that ends has to wait. A public offer ends with the first call, whatever else is still going on.
        private bool SavesDraining(CavalierClassService service, List<string> failures, JObject evidence)
        {
            if (!DrainsSaves || savesDrained) return false;
            if (!runEnding)
            {
                runEnding = true;
                runEndingSince = elapsedSeconds;
                if (publicOffer != null)
                {
                    publicOffer.Close();
                    evidence["public"] = publicEvidence;
                    if (!WithdrawCreatePublication(service)) failures.Add("The class could not be taken back at the end.");
                }
            }
            var working = false;
            var waits = savesGivenUp ? null : SavesOutstanding(out working);
            if (waits == null && RootCleanupPending?.Invoke() == true)
            {
                waits = "the mod's own cleanup after the update failure";
                if (!rootAwaited) { rootAwaited = true; savesLeftSince = null; }
            }
            savesWaiting = waits != null;
            if (failures.Count != 0 && (publicOffer != null || savesWaiting)) HoldWorld(evidence);
            if (!savesWaiting) { savesDrained = true; return false; }
            var seconds = Math.Round(elapsedSeconds - runEndingSince, 1);
            evidence["drain"] = new JObject { ["last"] = waits, ["seconds"] = seconds };
            savesLeftSince = working ? (double?)null : savesLeftSince ?? elapsedSeconds;
            if (working || elapsedSeconds - savesLeftSince.Value < SaveDrainSeconds) return true;
            failures.Add("Not settled " + seconds + " seconds after the end: " + waits + ".");
            // The root's cleanup still comes before the result, and has the same time of its own.
            savesGivenUp = true;
            if (!rootAwaited && RootCleanupPending?.Invoke() == true) { rootAwaited = true; savesLeftSince = null; return true; }
            savesDrained = true;
            savesWaiting = false;
            return false;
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
