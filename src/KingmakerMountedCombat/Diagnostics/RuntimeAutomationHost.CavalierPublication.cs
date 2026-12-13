using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier Sprint 01 (bond follow-up): the guarded lab-only invocation of the Cavalier's private test publication
    // (charter safety rule 4), as one schema-v1 no-save scenario, cavalier-private-publication, reachable only through a
    // guarded runtime request while the launcher's transaction lock is live. Ordinary play never publishes the class. The run
    // is automatic and stays at the main menu (no area, no save, no load, no person at the controls): it publishes, verifies
    // the native class list holds exactly the original classes followed by the Cavalier, withdraws, and verifies the list is
    // restored exactly. Every path (success, refusal, fault, deadline, abort) withdraws before the result is committed; a
    // withdrawal that fails is retried on later updates, within a bound.
    internal sealed partial class RuntimeAutomationHost
    {
        internal const string CavalierPublicationScenario = RuntimeRequest.CavalierPublicationScenario;

        internal static bool IsCavalierPublicationScenario(string scenario) => RuntimeRequest.IsCavalierPublicationScenario(scenario);

        // Bound by the composition root right after the host is created.
        internal CavalierClassService CavalierClass { get; set; }

        private const int CavalierWithdrawAttempts = 30;
        private int cavalierStage;
        private BlueprintCharacterClass[] cavalierBefore;
        private readonly List<string> cavalierFailures = new List<string>();
        private readonly JObject cavalierEvidence = new JObject();
        private int cavalierPasses;
        private int cavalierWithdrawTries;
        private string cavalierWithdrawError;
        private bool cavalierFinished;

        private void CavalierAssert(bool condition, string text)
        {
            if (condition) cavalierPasses++; else cavalierFailures.Add(text);
            logger.Info("Cavalier publication " + (condition ? "PASS " : "FAIL ") + text);
        }

        private static string[] ClassIds(IEnumerable<BlueprintCharacterClass> classes) =>
            (classes ?? new BlueprintCharacterClass[0]).Select(item => item == null ? "<null>" : item.AssetGuid).ToArray();

        // The launcher holds runtime-state/active-transaction.lock exclusively for the whole guarded transaction and deletes it
        // at the end: the lock exists and cannot be opened only while a guarded run is live. Read only; nothing is created.
        internal static bool GuardedTransactionLive(string evidenceRoot)
        {
            try
            {
                var runEvidence = Path.GetFullPath(evidenceRoot ?? "");
                var evidenceParent = Path.GetDirectoryName(runEvidence.TrimEnd(Path.DirectorySeparatorChar));
                if (evidenceParent == null || !string.Equals(Path.GetFileName(evidenceParent), "runtime-evidence", StringComparison.OrdinalIgnoreCase)) return false;
                var lab = Path.GetDirectoryName(evidenceParent);
                if (lab == null) return false;
                var lockPath = Path.Combine(Path.Combine(lab, "runtime-state"), "active-transaction.lock");
                if (!File.Exists(lockPath)) return false;
                try { using (File.Open(lockPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { } return false; }
                catch (IOException) { return true; }
            }
            catch (Exception) { return false; }
        }

        private void UpdateCavalierPublication()
        {
            var service = CavalierClass;
            try
            {
                if (cavalierStage == 1) { FinishCavalierPublication(service); return; }
                if (Game.Instance?.CurrentlyLoadedArea != null)
                {
                    cavalierFailures.Add("The Cavalier publication scenario must stay at the main menu; an area loaded.");
                    FinishCavalierPublication(service);
                    return;
                }
                if (service == null) { cavalierFailures.Add("No Cavalier class service is bound to the runtime host."); FinishCavalierPublication(null); return; }
                // Registration waits for the library, the localization pack and the Horse service (bounded by the host deadline).
                if (service.State == CavalierClassState.Pending) return;
                if (service.State != CavalierClassState.Registered || service.Graph == null)
                {
                    cavalierFailures.Add("The Cavalier class is not registered: " + service.State + " " + service.Failure);
                    FinishCavalierPublication(service);
                    return;
                }
                if (!GuardedTransactionLive(request.EvidenceRoot))
                {
                    cavalierFailures.Add("No live guarded runtime transaction holds the lab's transaction lock; the class is not published.");
                    FinishCavalierPublication(service);
                    return;
                }
                var root = BlueprintRoot.Instance?.Progression;
                var cavalier = service.Graph.Class;
                cavalierBefore = (root?.CharacterClasses ?? new BlueprintCharacterClass[0]).ToArray();
                cavalierEvidence["classGuid"] = cavalier.AssetGuid;
                cavalierEvidence["classListBefore"] = new JArray(ClassIds(cavalierBefore));
                CavalierAssert(root != null && !cavalierBefore.Any(item => ReferenceEquals(item, cavalier)) && !service.PrivatelyPublished,
                    "before publication the native class list does not hold the Cavalier (ordinary state)");
                cavalierStage = 1;
                var published = service.PublishPrivately(out var publishError);
                cavalierEvidence["publishError"] = publishError;
                var during = (root?.CharacterClasses ?? new BlueprintCharacterClass[0]).ToArray();
                cavalierEvidence["classListPublished"] = new JArray(ClassIds(during));
                CavalierAssert(published && service.PrivatelyPublished, "the private publication succeeds: " + publishError);
                CavalierAssert(during.SequenceEqual(cavalierBefore.Concat(new[] { cavalier })),
                    "while published the native class list is exactly the original classes followed by the Cavalier");
                FinishCavalierPublication(service);
            }
            catch (Exception exception)
            {
                cavalierFailures.Add("Cavalier publication scenario fault: " + exception.GetType().Name + ": " + exception.Message);
                FinishCavalierPublication(service);
            }
        }

        // Withdraws a held publication (retried on later updates if it fails, within a bound), verifies the exact restoration,
        // and completes. Called again by later updates, the deadline and an abort until it has completed.
        private void FinishCavalierPublication(CavalierClassService service)
        {
            if (cavalierFinished) return;
            if (service != null && service.PrivatelyPublished)
            {
                cavalierWithdrawTries++;
                try { if (!service.WithdrawPrivatePublication(out var error)) cavalierWithdrawError = error; }
                catch (Exception exception) { cavalierWithdrawError = exception.GetType().Name + ": " + exception.Message; }
                if (service.PrivatelyPublished && cavalierWithdrawTries < CavalierWithdrawAttempts)
                {
                    logger.Warning("Cavalier publication withdrawal failed (attempt " + cavalierWithdrawTries + "); retried on the next update: " + cavalierWithdrawError);
                    return;
                }
            }
            cavalierFinished = true;
            if (service != null && cavalierBefore != null)
            {
                var root = BlueprintRoot.Instance?.Progression;
                cavalierEvidence["withdrawError"] = cavalierWithdrawError;
                cavalierEvidence["withdrawAttempts"] = cavalierWithdrawTries;
                var after = (root?.CharacterClasses ?? new BlueprintCharacterClass[0]).ToArray();
                cavalierEvidence["classListAfter"] = new JArray(ClassIds(after));
                CavalierAssert(!service.PrivatelyPublished, "the private publication is withdrawn: " + cavalierWithdrawError);
                CavalierAssert(after.SequenceEqual(cavalierBefore), "after withdrawal the native class list is exactly the original (same elements, same order, no Cavalier)");
            }
            cavalierEvidence["assertionPassCount"] = cavalierPasses;
            cavalierEvidence["assertionFailCount"] = cavalierFailures.Count;
            cavalierEvidence["errors"] = new JArray(cavalierFailures.ToArray());
            var status = cavalierFailures.Count == 0 && cavalierPasses > 0 ? "PASS" : "FAIL";
            cavalierEvidence["status"] = status;
            // The ordinary smoke observation too: the scenario leaves no gameplay state behind.
            smokeObservation = ObserveModLoadSmoke();
            var errors = ModLoadSmokePolicy.Validate(smokeObservation).Concat(cavalierFailures).ToList();
            if (status != "PASS" && errors.Count == 0) errors.Add("The Cavalier publication scenario recorded no passing assertion.");
            Complete(errors.Count == 0 ? "PASS" : "FAIL", errors);
        }

        // An abort (a fault outside the scenario) withdraws a held publication before the failure is committed.
        private void WithdrawCavalierPublicationOnAbort(Exception exception)
        {
            if (!IsCavalierPublicationScenario(request.Scenario) || cavalierFinished) return;
            cavalierFailures.Add("Runtime automation aborted: " + exception.GetType().Name + ": " + exception.Message);
            try
            {
                var service = CavalierClass;
                for (var attempt = 0; service != null && service.PrivatelyPublished && attempt < CavalierWithdrawAttempts; attempt++)
                {
                    try { service.WithdrawPrivatePublication(out cavalierWithdrawError); } catch (Exception withdrawal) { cavalierWithdrawError = withdrawal.Message; }
                }
                cavalierWithdrawTries = CavalierWithdrawAttempts;
                FinishCavalierPublication(service);
            }
            catch (Exception finishing) { logger.Exception("Cavalier publication abort withdrawal", finishing); }
        }
    }
}
