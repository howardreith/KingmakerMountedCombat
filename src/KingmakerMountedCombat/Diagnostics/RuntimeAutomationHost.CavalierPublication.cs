using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier Sprint 01 (bond follow-up): the guarded lab-only invocation of the Cavalier's private test publication
    // (charter safety rule 4). Two schema-v1 no-save scenarios, reachable only through a guarded runtime request; ordinary
    // play never publishes the class. Both stay at the main menu (no area, no save, no load) and always withdraw:
    // - cavalier-private-publication: publish, verify the native class list holds exactly the original classes plus the
    //   Cavalier, withdraw, verify the list is restored exactly (same elements, same order, no Cavalier).
    // - cavalier-private-publication-hold: the same, but the publication is held while a person inspects the native
    //   character creator at the main menu; it is withdrawn after the creator has been opened and cancelled twice (or at the
    //   host deadline). Finishing a creation would start a campaign: the scenario fails (and withdraws) if an area loads.
    internal sealed partial class RuntimeAutomationHost
    {
        internal const string CavalierPublicationScenario = "cavalier-private-publication";
        internal const string CavalierPublicationHoldScenario = "cavalier-private-publication-hold";

        internal static bool IsCavalierPublicationScenario(string scenario) =>
            string.Equals(scenario, CavalierPublicationScenario, StringComparison.Ordinal) ||
            string.Equals(scenario, CavalierPublicationHoldScenario, StringComparison.Ordinal);

        // Bound by the composition root right after the host is created.
        internal CavalierClassService CavalierClass { get; set; }

        private int cavalierStage;
        private BlueprintCharacterClass[] cavalierBefore;
        private readonly List<string> cavalierFailures = new List<string>();
        private readonly JObject cavalierEvidence = new JObject();
        private int cavalierPasses;
        private bool cavalierInCreator;
        private int cavalierCreatorCancels;
        private bool cavalierFinished;

        private void CavalierAssert(bool condition, string text)
        {
            if (condition) cavalierPasses++; else cavalierFailures.Add(text);
            logger.Info("Cavalier publication " + (condition ? "PASS " : "FAIL ") + text);
        }

        private static string[] ClassIds(IEnumerable<BlueprintCharacterClass> classes) =>
            (classes ?? new BlueprintCharacterClass[0]).Select(item => item == null ? "<null>" : item.AssetGuid).ToArray();

        private void UpdateCavalierPublication()
        {
            var hold = string.Equals(request.Scenario, CavalierPublicationHoldScenario, StringComparison.Ordinal);
            var service = CavalierClass;
            try
            {
                if (Game.Instance?.CurrentlyLoadedArea != null)
                {
                    cavalierFailures.Add("The Cavalier publication scenario must stay at the main menu; an area loaded.");
                    FinishCavalierPublication(service);
                    return;
                }
                if (service == null) { cavalierFailures.Add("No Cavalier class service is bound to the runtime host."); FinishCavalierPublication(null); return; }
                if (cavalierStage == 0)
                {
                    // Registration waits for the library, the localization pack and the Horse service (bounded by the host deadline).
                    if (service.State == CavalierClassState.Pending) return;
                    if (service.State != CavalierClassState.Registered || service.Graph == null)
                    {
                        cavalierFailures.Add("The Cavalier class is not registered: " + service.State + " " + service.Failure);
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
                    var published = service.PublishPrivately(out var publishError);
                    cavalierEvidence["publishError"] = publishError;
                    var during = (root?.CharacterClasses ?? new BlueprintCharacterClass[0]).ToArray();
                    cavalierEvidence["classListPublished"] = new JArray(ClassIds(during));
                    CavalierAssert(published && service.PrivatelyPublished, "the private publication succeeds: " + publishError);
                    CavalierAssert(during.SequenceEqual(cavalierBefore.Concat(new[] { cavalier })),
                        "while published the native class list is exactly the original classes followed by the Cavalier");
                    cavalierStage = 1;
                    if (hold) { logger.Info("Cavalier publication held for the character creator; open and cancel the creator twice to finish."); return; }
                }
                if (cavalierStage == 1 && hold)
                {
                    var builder = Game.Instance?.UI?.CharacterBuildController;
                    var open = builder != null && builder.LevelUpController != null;
                    if (open && !cavalierInCreator) logger.Info("Cavalier publication: character creator opened; session=" + (cavalierCreatorCancels + 1));
                    if (!open && cavalierInCreator) { cavalierCreatorCancels++; logger.Info("Cavalier publication: character creator cancelled; session=" + cavalierCreatorCancels); }
                    cavalierInCreator = open;
                    if (cavalierCreatorCancels < 2) return;
                    cavalierEvidence["creatorSessions"] = cavalierCreatorCancels;
                }
                FinishCavalierPublication(service);
            }
            catch (Exception exception)
            {
                cavalierFailures.Add("Cavalier publication scenario fault: " + exception.GetType().Name + ": " + exception.Message);
                FinishCavalierPublication(service);
            }
        }

        // Always withdraws a held publication, verifies the exact restoration, and completes.
        private void FinishCavalierPublication(CavalierClassService service)
        {
            if (cavalierFinished) return;
            cavalierFinished = true;
            if (service != null && cavalierBefore != null)
            {
                var root = BlueprintRoot.Instance?.Progression;
                string error = null;
                var withdrawn = true;
                if (service.PrivatelyPublished) withdrawn = service.WithdrawPrivatePublication(out error);
                cavalierEvidence["withdrawError"] = error;
                var after = (root?.CharacterClasses ?? new BlueprintCharacterClass[0]).ToArray();
                cavalierEvidence["classListAfter"] = new JArray(ClassIds(after));
                CavalierAssert(withdrawn && !service.PrivatelyPublished, "the private publication is withdrawn: " + error);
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
    }
}
