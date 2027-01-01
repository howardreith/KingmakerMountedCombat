using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UI;
using Kingmaker.UI.LoadingScreen;
using Kingmaker.GameModes;
using UnityEngine.SceneManagement;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier Sprint 01 (bond follow-up): the guarded lab-only invocation of the Cavalier's private test publication
    // (charter safety rule 4), as one schema-v1 no-save scenario, cavalier-private-publication, reachable only through a
    // guarded runtime request while the launcher's transaction lock is live. Ordinary play never publishes the class. The run
    // is automatic and stays at the main menu (no area, no save, no load, no person at the controls). Publication, the check of
    // the native class list (exactly the original classes, with the Cavalier in its place among them), the withdrawal (retried within the same
    // call if it fails) and the check of the exact restoration all happen synchronously in one update call on the main thread,
    // right after the launcher's authorization is checked: no UMM toggle, unload or other update interleaves. Only a withdrawal
    // that kept failing outlives the call: the result is then a failure and the host keeps withdrawing on every update.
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
        // The launcher's authorization kept open while a publication could not be withdrawn (released once it is).
        private FileStream cavalierHeldAuthorization;
        // The authorization held during the publication window (released before the result is committed once nothing is published).
        private FileStream cavalierAuthorizationInUse;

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
            using (var held = OpenGuardedAuthorization(evidenceRoot, runId, transactionToken)) return held != null;
        }

        // The same check, returning the launcher's authorization file held open (others may read it but not delete or change
        // it) while the caller publishes and withdraws: the launcher cannot revoke the run in the middle of that window. Null
        // when the run is not live.
        internal static FileStream OpenGuardedAuthorization(string evidenceRoot, string runId, string transactionToken)
        {
            FileStream held = null;
            try
            {
                if (string.IsNullOrEmpty(runId) || string.IsNullOrEmpty(transactionToken) || runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
                var runEvidence = Path.GetFullPath(evidenceRoot ?? "");
                var evidenceParent = Path.GetDirectoryName(runEvidence.TrimEnd(Path.DirectorySeparatorChar));
                if (evidenceParent == null || !string.Equals(Path.GetFileName(evidenceParent), "runtime-evidence", StringComparison.OrdinalIgnoreCase)) return null;
                var lab = Path.GetDirectoryName(evidenceParent);
                if (lab == null) return null;
                var stateRoot = Path.Combine(lab, "runtime-state");
                var lockPath = Path.Combine(stateRoot, "active-transaction.lock");
                var runs = Path.Combine(stateRoot, "run-transactions");
                if (!File.Exists(lockPath)) return null;
                try { using (File.Open(lockPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { } return null; }
                catch (FileNotFoundException) { return null; }
                catch (DirectoryNotFoundException) { return null; }
                catch (IOException) { }
                var statePath = Path.Combine(runs, runId + ".json");
                if (!File.Exists(statePath)) return null;
                var state = JObject.Parse(File.ReadAllText(statePath));
                if (!string.Equals((string)state["runId"], runId, StringComparison.Ordinal) ||
                    !string.Equals((string)state["token"], transactionToken, StringComparison.Ordinal) ||
                    !string.Equals((string)state["mode"], "no-save-v1", StringComparison.Ordinal) ||
                    !string.Equals((string)state["phase"], "prepared", StringComparison.Ordinal)) return null;
                var authorizationPath = Path.Combine(stateRoot, "cavalier-publication-authorization.json");
                if (!File.Exists(authorizationPath)) return null;
                held = new FileStream(authorizationPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                string text;
                using (var reader = new StreamReader(held, new System.Text.UTF8Encoding(false), false, 4096, true)) text = reader.ReadToEnd();
                var authorization = JObject.Parse(text);
                if (string.Equals((string)authorization["runId"], runId, StringComparison.Ordinal) &&
                    string.Equals((string)authorization["token"], transactionToken, StringComparison.Ordinal))
                {
                    var launcher = System.Diagnostics.Process.GetProcessById((int)authorization["launcherProcessId"]);
                    var started = DateTime.Parse((string)authorization["launcherStartedAtUtc"], System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
                    if (!launcher.HasExited && Math.Abs((launcher.StartTime.ToUniversalTime() - started).TotalSeconds) < 2.0) return held;
                }
            }
            catch (Exception) { }
            held?.Dispose();
            return null;
        }

        private void UpdateCavalierPublication()
        {
            if (request.Scenario == RuntimeRequest.CavalierOutfitScenario) { UpdateCavalierOutfit(); return; }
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
                // An unexpected native dialog (loading, registering or not) stops the unattended run at once, before anything is
                // published (the launcher's window check cannot see an in-game message box, and nobody is there to answer it).
                if (CavalierDialogShown())
                {
                    cavalierFailures.Add("An unexpected native dialog is shown; the class is not published.");
                    FinishCavalierPublication(service);
                    return;
                }
                // Registration waits for the library, the localization pack and the Horse service (bounded by the host deadline).
                if (service.State == CavalierClassState.Pending) return;
                if (service.State != CavalierClassState.Registered || service.Graph == null)
                {
                    cavalierFailures.Add("The Cavalier class is not registered: " + service.State + " " + service.Failure);
                    FinishCavalierPublication(service);
                    return;
                }
                // The exact PC main menu, loaded and idle (as the Working fixture loader requires); waited for within the deadline.
                if (!SceneManager.GetSceneByName(SceneName.MainMenu).isLoaded || Game.Instance?.UI?.MainMenu == null || LoadingScreen.Instance == null ||
                    LoadingProcess.Instance == null || LoadingProcess.Instance.IsLoadingInProcess) return;
                var authorization = OpenGuardedAuthorization(request.EvidenceRoot, request.RunId, request.TransactionToken);
                cavalierAuthorizationInUse = authorization;
                if (authorization == null)
                {
                    cavalierFailures.Add("No live guarded runtime transaction holds the lab's transaction lock; the class is not published.");
                    FinishCavalierPublication(service);
                    return;
                }
                try { PublishVerifyAndWithdraw(service, authorization); }
                finally
                {
                    // Released only once nothing is published; otherwise kept, so the launcher cannot end the run meanwhile.
                    if (service.PrivatelyPublished) cavalierHeldAuthorization = authorization; else authorization.Dispose();
                    cavalierAuthorizationInUse = null;
                }
            }
            catch (Exception exception)
            {
                cavalierFailures.Add("Cavalier publication scenario fault: " + exception.GetType().Name + ": " + exception.Message);
                FinishCavalierPublication(service);
            }
        }

        // Runs while the launcher's authorization is held open: publication, its check, the withdrawal and the restoration check.
        private void PublishVerifyAndWithdraw(CavalierClassService service, FileStream authorization)
        {
            try
            {
                var root = BlueprintRoot.Instance?.Progression;
                var cavalier = service.Graph.Class;
                cavalierBefore = (root?.CharacterClasses ?? new BlueprintCharacterClass[0]).ToArray();
                cavalierEvidence["classGuid"] = cavalier.AssetGuid;
                cavalierEvidence["classListBefore"] = new JArray(ClassIds(cavalierBefore));
                CavalierAssert(root != null && !cavalierBefore.Any(item => ReferenceEquals(item, cavalier)) && !service.PrivatelyPublished,
                    "before publication the native class list does not hold the Cavalier (ordinary state)");
                // The launcher's lock re-checked at the very moment of publication: a launcher that abandoned the run is not followed.
                if (!LockStillHeld(request.EvidenceRoot))
                {
                    cavalierFailures.Add("The launcher's transaction lock was released before publication; the class is not published.");
                    FinishCavalierPublication(service);
                    return;
                }
                cavalierStage = 1;
                // The lock is checked once more at the actual write (after the service's own checks).
                var published = service.PublishPrivately(out var publishError, () => LockStillHeld(request.EvidenceRoot) && LaunchPhaseHeld(request.EvidenceRoot));
                cavalierEvidence["publishError"] = publishError;
                var during = (root?.CharacterClasses ?? new BlueprintCharacterClass[0]).ToArray();
                cavalierEvidence["classListPublished"] = new JArray(ClassIds(during));
                cavalierEvidence["classesListed"] = CavalierPublicSteps.Listed(during);
                CavalierAssert(published && service.PrivatelyPublished, "the private publication succeeds: " + publishError);
                CavalierAssert(CavalierPublicSteps.InPlace(during, cavalierBefore, cavalier),
                    "while published the native class list is exactly the original classes, with the Cavalier in its place among them");
                FinishCavalierPublication(service);
            }
            catch (Exception exception)
            {
                // Still inside the held authorization: the withdrawal happens before the launcher can revoke.
                cavalierFailures.Add("Cavalier publication scenario fault: " + exception.GetType().Name + ": " + exception.Message);
                FinishCavalierPublication(service);
            }
        }

        // Withdraws a held publication (retried within this same call if it fails, within a bound), verifies the exact
        // restoration, and completes.
        private void FinishCavalierPublication(CavalierClassService service)
        {
            if (cavalierFinished) return;
            EndCavalierOutfit();
            while (service != null && service.PrivatelyPublished && cavalierWithdrawTries < CavalierWithdrawAttempts)
            {
                cavalierWithdrawTries++;
                try { if (!service.WithdrawPrivatePublication(out var error)) cavalierWithdrawError = error; }
                catch (Exception exception) { cavalierWithdrawError = exception.GetType().Name + ": " + exception.Message; }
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
            // Nothing published: the authorization is released before the result is committed, so the launcher's settlement can
            // remove it at once.
            try { if (cavalierAuthorizationInUse != null && (service == null || !service.PrivatelyPublished)) cavalierAuthorizationInUse.Dispose(); } catch (Exception) { }
            Complete(errors.Count == 0 ? "PASS" : "FAIL", errors);
        }

        // After a failed completion: keep withdrawing until the process exits (one attempt per update); the held authorization is
        // released once the publication is withdrawn.
        private void RetryCavalierWithdrawalAfterCompletion()
        {
            try
            {
                var service = CavalierClass;
                if (service != null && service.PrivatelyPublished && service.WithdrawPrivatePublication(out _))
                    logger.Info("Cavalier publication withdrawn after the result was committed.");
                if (service == null || !service.PrivatelyPublished) { cavalierHeldAuthorization?.Dispose(); cavalierHeldAuthorization = null; }
            }
            catch (Exception) { }
        }

        // Only in a run that records frames: the same two questions, asked in every frame without an exception as the answer.
        internal static RecordedLocks RecordedLocks;

        // The launcher is still in its launch phase: it holds runtime-state/cavalier-publication-live.lock open with write access
        // from just before the game starts and closes it the moment it enters settlement (closing cannot fail, unlike an evidence
        // write). Opening the file without sharing write access therefore fails exactly while the launcher holds it. Read only.
        internal static bool LaunchPhaseHeld(string evidenceRoot)
        {
            if (RecordedLocks != null) return RecordedLocks.Launch(evidenceRoot);
            try
            {
                var evidenceParent = Path.GetDirectoryName(Path.GetFullPath(evidenceRoot ?? "").TrimEnd(Path.DirectorySeparatorChar));
                var lab = evidenceParent == null ? null : Path.GetDirectoryName(evidenceParent);
                if (lab == null) return false;
                var livePath = Path.Combine(Path.Combine(lab, "runtime-state"), "cavalier-publication-live.lock");
                if (!File.Exists(livePath)) return false;
                try { using (new FileStream(livePath, FileMode.Open, FileAccess.Read, FileShare.Read)) { } return false; }
                catch (FileNotFoundException) { return false; }
                catch (DirectoryNotFoundException) { return false; }
                catch (IOException) { return true; }
            }
            catch (Exception) { return false; }
        }

        // An unexpected native dialog (the dialog mode or a message box).
        internal static bool CavalierDialogShown()
        {
            try { return Game.Instance != null && Game.Instance.IsModeActive(GameModeType.Dialog) || DialogMessageBox.Instance != null && DialogMessageBox.Instance.IsShown; }
            // A dialog state that cannot be read is not a clear menu: the run stops as for a dialog.
            catch (Exception) { return true; }
        }

        // The launcher's transaction lock still exists and is still held exclusively (read only).
        internal static bool LockStillHeld(string evidenceRoot)
        {
            if (RecordedLocks != null) return RecordedLocks.Transaction(evidenceRoot);
            try
            {
                var evidenceParent = Path.GetDirectoryName(Path.GetFullPath(evidenceRoot ?? "").TrimEnd(Path.DirectorySeparatorChar));
                var lab = evidenceParent == null ? null : Path.GetDirectoryName(evidenceParent);
                if (lab == null) return false;
                var lockPath = Path.Combine(Path.Combine(lab, "runtime-state"), "active-transaction.lock");
                if (!File.Exists(lockPath)) return false;
                try { using (File.Open(lockPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { } return false; }
                catch (FileNotFoundException) { return false; }
                catch (DirectoryNotFoundException) { return false; }
                catch (IOException) { return true; }
            }
            catch (Exception) { return false; }
        }

        // An abort (a fault outside the scenario) goes through the same finisher (withdrawal, the restoration check, a result).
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
