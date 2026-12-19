using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Sprint 08B: what allows a public run to go on, and how one ends. Custody is asked from the first stage on, whether or not the class is
    // offered yet; the offer has a question of its own. A run that has to stop takes the class back at once, holds the world, and gives its
    // result only when no save is being written or loaded any more.
    internal sealed partial class RuntimeAutomationHost
    {
        private const double PublicDrainSeconds = 150;
        private bool publicIsolated, publicPublished, publicEnding, publicLoadPending;
        private int publicWithdrawals;
        private double publicEndingSince;

        // What is missing for this run to go on, null when nothing is. On every frame the launcher's two locks, the isolated saves and a clear
        // screen; before every change (whole) also its transaction, token and running process.
        private string PublicLost(bool whole)
        {
            if (publicOffer == null) return null;
            try
            {
                if (CavalierDialogShown()) return "an unexpected native dialog is shown";
                publicIsolated |= PublicSaves != null;
                var missing = publicIsolated ? publicOffer.Refusal() : LockStillHeld(request.EvidenceRoot) && LaunchPhaseHeld(request.EvidenceRoot) ? null : CavalierPublicOffer.NoLauncher;
                if (missing != null) return missing;
                return whole && !GuardedTransactionLive(request.EvidenceRoot, request.RunId, request.TransactionToken) ? "the launcher's guarded transaction is not live" : null;
            }
            catch (Exception exception) { return "custody could not be read (" + exception.GetType().Name + ")"; }
        }

        private List<string> PublicFailures => CavalierPublic.IsCreate(request.Scenario) ? createFailures : coldFailures;

        // Right before anything is changed, also inside a step and inside a callback the game calls later. Not a question for other scenarios.
        private void PublicMay(string what)
        {
            if (publicOffer == null) return;
            var failures = PublicFailures;
            if (failures.Count != 0 || publicEnding) throw new InvalidOperationException("Not done after a failure: " + what + ".");
            if (PublicLost(true) is string lost) throw new InvalidOperationException("Custody is lost before " + what + ": " + lost + ".");
        }

        // The class stays offered, by the one publication the run saw, until the run closes the offer itself.
        private bool PublicKept(CavalierClassService service) => service.PrivatelyPublished && service.WithdrawCalls == publicWithdrawals && CavalierLevelSessions.Offered &&
            Array.IndexOf(Kingmaker.Blueprints.Root.BlueprintRoot.Instance.Progression.CharacterClasses, service.Graph.Class) >= 0;

        // Asked on every frame of a run from its first stage on, so also after every wait.
        private bool PublicStands(CavalierClassService service, List<string> failures)
        {
            if (publicOffer == null) return true;
            if (PublicLost(false) is string lost) failures.Add("Custody is lost: " + lost + ".");
            else if (service.PrivatelyPublished && !publicOffer.IsOpen) failures.Add("The class is offered after the run closed the offer.");
            else if (publicPublished && publicOffer.IsOpen && !PublicKept(service)) failures.Add("The class was taken back while the run offers it (" + (service.WithdrawCalls - publicWithdrawals) + " withdrawals, " + (service.OfferRefusal ?? "no refusal") + ").");
            return failures.Count == 0;
        }

        // What a save or a load still has to do, null when nothing is left. The first three can still change a file and are waited for without
        // a limit; the launcher's own limit stands behind them. The others are only records of work that has ended or never began.
        private string PublicOutstanding(out bool working)
        {
            working = true;
            if (IsLoadingProcessActive()) return "the game is loading or saving";
            if (PublicCommitting()) return "a save is being written to disk";
            if (persistence != null && (persistence.ActiveSaveWorkerRunning || persistence.SaveDraining)) return "a save worker is running";
            working = false;
            if (NativePersistenceIsolation.HasPendingWrites) return "a save is not closed";
            if (removal != null && removal.State == RemovalPreparationState.Saving) return "the removal preparation checks its save";
            return createStage == 3 && !createCallbackReturned || publicLoadPending ? "the main menu has not called back" : null;
        }

        private static bool PublicCommitting() => Game.Instance?.SaveManager?.CommitInProgress == true;

        // True while a public run that ends has to wait. The offer ends with the first call, whatever else is still going on.
        private bool PublicDraining(CavalierClassService service, List<string> failures, JObject evidence)
        {
            if (publicOffer == null) return false;
            if (!publicEnding)
            {
                publicEnding = true;
                publicEndingSince = elapsedSeconds;
                publicOffer.Close();
                evidence["public"] = publicEvidence;
                if (!WithdrawCreatePublication(service)) failures.Add("The class could not be taken back at the end.");
            }
            var waits = PublicOutstanding(out var working);
            if (failures.Count != 0) PublicHold();
            if (waits == null) return false;
            var seconds = Math.Round(elapsedSeconds - publicEndingSince, 1);
            publicEvidence["drain"] = new JObject { ["last"] = waits, ["seconds"] = seconds };
            if (working || seconds < PublicDrainSeconds) return true;
            failures.Add("Not settled " + seconds + " seconds after the end: " + waits + ".");
            return false;
        }

        // A failed run leaves the world standing as it is: an open level-up window already holds it, an ordinary world is paused.
        private void PublicHold()
        {
            try
            {
                var game = Game.Instance;
                if (!IsLoadingProcessActive() && game.CurrentlyLoadedArea != null && game.CurrentMode == GameModeType.Default && !game.IsPaused) game.IsPaused = true;
                publicEvidence["held"] = game.CurrentMode.ToString();
            }
            catch (Exception exception) { publicEvidence["held"] = exception.GetType().Name; }
        }
    }
}
