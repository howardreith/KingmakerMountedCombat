using System;
using System.Collections.Generic;
using Kingmaker;
using KingmakerMountedCombat.Integration;

namespace KingmakerMountedCombat.Diagnostics
{
    // Sprint 08B: what allows a public run to go on. Custody is asked from the first stage on, whether or not the class is offered yet; the
    // offer has a question of its own. How such a run ends is in RuntimeAutomationHost.SaveDrain.cs.
    internal sealed partial class RuntimeAutomationHost
    {
        private bool publicIsolated, publicPublished, publicLoadPending;
        private int publicWithdrawals;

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
            if (failures.Count != 0 || runEnding) throw new InvalidOperationException("Not done after a failure: " + what + ".");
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
    }
}
