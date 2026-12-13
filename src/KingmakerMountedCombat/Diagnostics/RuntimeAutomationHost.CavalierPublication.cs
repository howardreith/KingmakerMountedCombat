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

        // This run's guarded transaction is live: the launcher holds runtime-state/active-transaction.lock exclusively (it exists
        // and cannot be opened; a lock that vanishes meanwhile is not live); the run's own transaction state
        // (runtime-state/run-transactions/<runId>.json) names this run id and this request's token, in no-save mode, still
        // prepared; and the launcher's own publication authorization (runtime-state/cavalier-publication-authorization.json,
        // written by the launcher just before it starts the game and deleted as soon as it enters settlement) names this run id
        // and token and a launcher process that is still running (its id and start time). Read only.
        internal static bool GuardedTransactionLive(string evidenceRoot, string runId, string transactionToken)
        {
            try
            {
                if (string.IsNullOrEmpty(runId) || string.IsNullOrEmpty(transactionToken) || runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;
                var runEvidence = Path.GetFullPath(evidenceRoot ?? "");
                var evidenceParent = Path.GetDirectoryName(runEvidence.TrimEnd(Path.DirectorySeparatorChar));
                if (evidenceParent == null || !string.Equals(Path.GetFileName(evidenceParent), "runtime-evidence", StringComparison.OrdinalIgnoreCase)) return false;
                var lab = Path.GetDirectoryName(evidenceParent);
                if (lab == null) return false;
                var stateRoot = Path.Combine(lab, "runtime-state");
                var lockPath = Path.Combine(stateRoot, "active-transaction.lock");
                var runs = Path.Combine(stateRoot, "run-transactions");
                if (!File.Exists(lockPath)) return false;
                try { using (File.Open(lockPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { } return false; }
                catch (FileNotFoundException) { return false; }
                catch (DirectoryNotFoundException) { return false; }
                catch (IOException) { }
                var statePath = Path.Combine(runs, runId + ".json");
                if (!File.Exists(statePath)) return false;
                var state = JObject.Parse(File.ReadAllText(statePath));
                if (!string.Equals((string)state["runId"], runId, StringComparison.Ordinal) ||
                    !string.Equals((string)state["token"], transactionToken, StringComparison.Ordinal) ||
                    !string.Equals((string)state["mode"], "no-save-v1", StringComparison.Ordinal) ||
                    !string.Equals((string)state["phase"], "prepared", StringComparison.Ordinal)) return false;
                var authorizationPath = Path.Combine(stateRoot, "cavalier-publication-authorization.json");
                if (!File.Exists(authorizationPath)) return false;
                var authorization = JObject.Parse(File.ReadAllText(authorizationPath));
                if (!string.Equals((string)authorization["runId"], runId, StringComparison.Ordinal) ||
                    !string.Equals((string)authorization["token"], transactionToken, StringComparison.Ordinal)) return false;
                var launcher = System.Diagnostics.Process.GetProcessById((int)authorization["launcherProcessId"]);
                if (launcher.HasExited) return false;
                var started = DateTime.Parse((string)authorization["launcherStartedAtUtc"], System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
                return Math.Abs((launcher.StartTime.ToUniversalTime() - started).TotalSeconds) < 2.0;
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
                if (!GuardedTransactionLive(request.EvidenceRoot, request.RunId, request.TransactionToken))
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
            // From here a result is always committed (a reporting fault is recorded, never left to stop the completion).
            var errors = new List<string>();
            try
            {
                if (service != null && cavalierBefore != null)
                {
                    var root = BlueprintRoot.Instance?.Progression;
                    cavalierEvidence["withdrawError"] = cavalierWithdrawError;
                    cavalierEvidence["withdrawAttempts"] = service.WithdrawCalls;
                    var after = (root?.CharacterClasses ?? new BlueprintCharacterClass[0]).ToArray();
                    cavalierEvidence["classListAfter"] = new JArray(ClassIds(after));
                    CavalierAssert(!service.PrivatelyPublished, "the private publication is withdrawn: " + cavalierWithdrawError);
                    CavalierAssert(after.SequenceEqual(cavalierBefore), "after withdrawal the native class list is exactly the original (same elements, same order, no Cavalier)");
                }
            }
            catch (Exception exception) { cavalierFailures.Add("Cavalier publication restoration check fault: " + exception.GetType().Name + ": " + exception.Message); }
            try
            {
                // The ordinary smoke observation too: the scenario leaves no gameplay state behind.
                smokeObservation = ObserveModLoadSmoke();
                errors.AddRange(ModLoadSmokePolicy.Validate(smokeObservation));
            }
            catch (Exception exception)
            {
                cavalierFailures.Add("Cavalier publication smoke observation fault: " + exception.GetType().Name + ": " + exception.Message);
                // Not observed: the result writers then publish the identity and nulls instead of observing again.
                smokeObservation = new ModLoadSmokeObservation
                {
                    LoadedModId = loadedModId, ExpectedModId = "KingmakerMountedCombat", ProductVersion = BuildIdentity.ProductVersion,
                    ExpectedProductVersion = request.ProductVersion, GamePresent = Game.Instance != null, SettingsMutatedByScenario = false
                };
            }
            var status = cavalierFailures.Count == 0 && cavalierPasses > 0 ? "PASS" : "FAIL";
            try
            {
                cavalierEvidence["assertionPassCount"] = cavalierPasses;
                cavalierEvidence["assertionFailCount"] = cavalierFailures.Count;
                cavalierEvidence["errors"] = new JArray(cavalierFailures.ToArray());
                cavalierEvidence["status"] = status;
            }
            catch (Exception) { }
            errors.AddRange(cavalierFailures);
            if (status != "PASS" && errors.Count == 0) errors.Add("The Cavalier publication scenario recorded no passing assertion.");
            Complete(errors.Count == 0 ? "PASS" : "FAIL", errors);
        }

        // After a failed completion: keep withdrawing until the process exits (one attempt per update).
        private void RetryCavalierWithdrawalAfterCompletion()
        {
            try
            {
                var service = CavalierClass;
                if (service != null && service.PrivatelyPublished && service.WithdrawPrivatePublication(out _))
                    logger.Info("Cavalier publication withdrawn after the result was committed.");
            }
            catch (Exception) { }
        }

        // An abort (a fault outside the scenario) goes through the same finisher: one withdrawal attempt now, the rest on later
        // updates (the host keeps updating until a result is committed), so a fault that clears on the next frame is retried.
        private void WithdrawCavalierPublicationOnAbort(Exception exception)
        {
            if (!IsCavalierPublicationScenario(request.Scenario) || cavalierFinished) return;
            var text = "Runtime automation aborted: " + exception.GetType().Name + ": " + exception.Message;
            if (!cavalierFailures.Contains(text)) cavalierFailures.Add(text);
            try { FinishCavalierPublication(CavalierClass); }
            catch (Exception finishing) { logger.Exception("Cavalier publication abort withdrawal", finishing); }
        }
    }
}
