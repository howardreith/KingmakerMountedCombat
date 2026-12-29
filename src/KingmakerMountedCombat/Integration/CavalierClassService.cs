using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Localization;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    internal enum CavalierClassState { Pending, Registered, Faulted, Disposed }

    // Registers the Cavalier graph once the native library and localization exist, and owns the only route that can put the class into the
    // native class list, which character creation, mercenaries, level-up and respec all read: an exact lease, taken by the isolated test
    // registration or, behind the one switch below, by Offer. The registered blueprints stay in the library while the process lives, so a
    // save that names them still loads whether or not the class is offered (charter safety rule 4).
    // A switch-off or unload waits for an open level that needs the mod (CavalierLevelSessions.Pending). A withdrawal for another reason (a
    // lost patch, a rewritten list) does not: a level already being built is applied whole, as that of a listed class (CavalierClassList), and the
    // favored class entry, which the game looks for in its list again and again, stays there until such a level is closed (ReleaseFavored).
    internal sealed class CavalierClassService : IDisposable
    {
        // THE PUBLIC SWITCH (charter 08A): true offers the class in ordinary play once the whole graph validates.
        internal static readonly bool OfferedInOrdinaryPlay = true;

        private const int LocalizedStringKeyFieldToken = 0x04004C56;
        private static readonly FieldInfo LocalizedStringKeyField = ResolveKeyField();

        private readonly IModLogger logger;
        // Sprint 01 bond: the Mounted Combat companions the Cavalier's mount bond binds to.
        private readonly HorseCompanionBlueprintService companions;
        private readonly List<UnityEngine.Object> ownedObjects = new List<UnityEngine.Object>();
        private LocalizationPack localizedPack;
        private ExactAppendOnlyArrayLease<BlueprintCharacterClass> publication;
        private Func<BlueprintCharacterClass[]> readClasses;
        private IDictionary<string, BlueprintScriptableObject> libraryById;
        private IList<BlueprintScriptableObject> libraryAll;
        private object publishedTarget;
        // The progression root the game reads now; only an offer into the game's own root sets it.
        private Func<Kingmaker.Blueprints.Root.ProgressionRoot> activeRoot;
        private static readonly Func<Kingmaker.Blueprints.Root.ProgressionRoot> GameRoot = () => Kingmaker.Blueprints.Root.BlueprintRoot.Instance?.Progression;
        private int nextIdentity;
        private Action<BlueprintCharacterClass[]> writeClasses;

        internal CavalierClassService(IModLogger logger, HorseCompanionBlueprintService companions)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.companions = companions ?? throw new ArgumentNullException(nameof(companions));
            State = CavalierClassState.Pending;
        }

        internal CavalierClassState State { get; private set; }
        internal string Failure { get; private set; }
        internal CavalierClassGraph Graph { get; private set; }
        // A held lease, whatever another mod did to the list since: withdrawal is still owed.
        internal bool PrivatelyPublished => publication != null;
        private object failedLibrary, failedRoot;
        private int failedCount;
        private DateTime failedAtUtc;
        private const double RetrySeconds = 30;
        private bool waitingReported;
        private string reportedFailure, reportedRefusal, reportedCompanions = "";
        private int nextCompanion;
        // Why the last offer was refused, for the record of a guarded run.
        internal string OfferRefusal => reportedRefusal;
        private DateTime nextOfferUtc;
        // Set round a withdrawal in ordinary play; and what such a withdrawal still owes: the favored class entry, out of its lists.
        private bool keepsOpenLevel, favoredOwed;

        // The boundary between the class and the update all of Mounted Combat shares: whatever another mod did to the class, a failure here ends
        // the offer, is logged once and goes no further. The class is not offered again until an update succeeds.
        private bool updateFailed;
        // A withdrawal that failed: the lease is kept and tried again, no new choice of the class is admitted, and nothing is offered before it succeeds.
        private bool withdrawalOwed;

        internal void Update()
        {
            try { UpdateState(); updateFailed = false; }
            catch (Exception exception)
            {
                updateFailed = true;
                var message = "Cavalier update failed; Mounted Combat continues and the class is not offered. " + exception.GetType().Name + ": " + exception.Message;
                keepsOpenLevel = true;
                try { if (PrivatelyPublished) WithdrawPrivatePublication(out _); }
                catch (Exception withdrawal) { message += " Its withdrawal failed too: " + withdrawal.Message; CloseAdmission(); }
                finally { keepsOpenLevel = false; }
                if (!string.Equals(message, reportedFailure, StringComparison.Ordinal)) try { logger.Error(message); reportedFailure = message; } catch { }
            }
        }

        private void CloseAdmission()
        {
            if (publication == null) return;
            withdrawalOwed = true;
            CavalierLevelSessions.Offered = false;
        }

        private void UpdateState()
        {
            if (State == CavalierClassState.Registered)
            {
                if (favoredOwed) ReleaseFavored();
                // A replaced blueprint library needs the graph too (saves name it): register or adopt again there. A held
                // private publication belongs to the old library and is withdrawn first.
                var active = ResourcesLibrary.LibraryObject?.BlueprintsByAssetId;
                // The same library rebuilt in place no longer holds the class either (a constant-time check of one identity).
                var rebuilt = active != null && ReferenceEquals(active, libraryById) && Graph != null &&
                    Graph.Class.AssetGuid is string own && (!active.TryGetValue(own, out var heldClass) || !ReferenceEquals(heldClass, Graph.Class));
                if (active != null && active.Count > 0 && (!ReferenceEquals(active, libraryById) || rebuilt))
                {
                    WithdrawPrivatePublication(out _);
                    State = CavalierClassState.Pending;
                    Graph = null;
                }
                else
                {
                    if (!ReferenceEquals(LocalizationManager.CurrentPack, localizedPack)) EnsureLocalization();
                    // One of the game's animals each frame: a companion feature another mod changed later is read again.
                    if (Graph.BondStock.Count > 0 && ReferenceEquals(active, libraryById))
                    {
                        nextCompanion = (nextCompanion + 1) % Graph.BondStock.Count;
                        if (!CavalierStockCompanions.Unchanged(Graph.BondStock[nextCompanion].Companion, libraryById, libraryAll)) ReadCompanions();
                    }
                    // A held offer is withdrawn when a patch the class needs is lost, or the mixed-class companion filter stops admitting the companions.
                    if (PrivatelyPublished && (Graph.Class.AssetGuid == null ? "the class has lost its identity" : CavalierPatchPolicy.Problem ?? ListProblem()) is string listProblem)
                    {
                        keepsOpenLevel = true;
                        try { WithdrawPrivatePublication(out _); }
                        finally { keepsOpenLevel = false; }
                        logger.Warning("Cavalier offer withdrawn: " + listProblem);
                    }
                    return;
                }
            }
            if (State == CavalierClassState.Faulted)
            {
                // A failure belongs to the library and root it was made with: a replaced library or companion class is tried again.
                var replacement = ResourcesLibrary.LibraryObject?.BlueprintsByAssetId;
                var companionClass = Kingmaker.Blueprints.Root.BlueprintRoot.Instance?.Progression?.AnimalCompanion;
                // The same library repaired in place is tried again too: at once when it visibly changed, otherwise at most every
                // RetrySeconds (a failure seen again is not reported again).
                var unchanged = ReferenceEquals(replacement, failedLibrary) && ReferenceEquals(companionClass, failedRoot) && replacement != null && replacement.Count == failedCount;
                if (replacement == null || replacement.Count == 0 || unchanged && (DateTime.UtcNow - failedAtUtc).TotalSeconds < RetrySeconds) return;
                State = CavalierClassState.Pending;
            }
            if (State != CavalierClassState.Pending) return;
            // The bond binds to Mounted Combat's own Horse and Riding Dog: wait for them, and never register a class without them.
            if (companions.State == HorseCompanionBlueprintState.Pending) return;
            var library = ResourcesLibrary.LibraryObject;
            if (library == null || library.BlueprintsByAssetId == null || library.BlueprintsByAssetId.Count == 0) return;
            // The text is added to the pack only once the graph is registered; registration waits for a pack.
            if (LocalizationManager.CurrentPack?.Strings == null) return;
            // The progression root names the animal companion class the pet rule excludes: wait for it too.
            if (Kingmaker.Blueprints.Root.BlueprintRoot.Instance?.Progression?.AnimalCompanion == null)
            {
                if (!waitingReported) { waitingReported = true; try { logger.Info("Cavalier registration is waiting for the native animal companion class."); } catch { } }
                return;
            }
            TryRegister(library.BlueprintsByAssetId, library.GetAllBlueprints(), ProductionHost(),
                Kingmaker.Blueprints.Root.BlueprintRoot.Instance?.Progression?.AnimalCompanion, BondInputs(library.BlueprintsByAssetId));
        }

        // The Horse service's companions, or (when it faulted) the native rank and stock selection read from the library, so the
        // class still registers and a Cavalier who continued a stock companion still loads; the missing mounts refuse the offer.
        private CavalierBondInputs BondInputs(IDictionary<string, BlueprintScriptableObject> byId)
        {
            var inputs = companions.CavalierBondInputs() ?? new CavalierBondInputs();
            if (ReferenceEquals(inputs.LevelRank, null) && byId.TryGetValue(HorseCompanionBlueprintService.LevelRankGuid, out var rank)) inputs.LevelRank = rank as BlueprintFeature;
            if (ReferenceEquals(inputs.StockSelection, null) && byId.TryGetValue(HorseCompanionBlueprintService.RangerSelectionGuid, out var selection))
                inputs.StockSelection = selection as Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection;
            return inputs;
        }

        // One registration attempt and its report. A failure leaves the library as found; after a commit nothing (a failing
        // report included) takes the graph back.
        internal void TryRegister(IDictionary<string, BlueprintScriptableObject> byId, IList<BlueprintScriptableObject> all, CavalierBlueprintHost host,
            BlueprintCharacterClass rootAnimalCompanion, CavalierBondInputs bond)
        {
            if (State != CavalierClassState.Pending) return;
            // Only the objects this attempt creates are destroyed if it fails; an earlier committed graph keeps its own.
            var attemptStart = ownedObjects.Count;
            // Every object the attempt creates is owned by this service, whichever host creates it.
            host = host?.Tracking(value => ownedObjects.Add(value));
            try
            {
                if (all == null) throw new InvalidOperationException("The initialized blueprint library has no canonical all-blueprints list.");
                Graph = CavalierClassBlueprints.Register(byId, all, host, rootAnimalCompanion, bond);
                libraryById = byId; libraryAll = all;
            }
            catch (Exception exception)
            {
                // The builder has already removed whatever it added; the owned objects of the attempt go too.
                Failure = exception.Message;
                Graph = null;
                DestroyOwnedObjects(attemptStart);
                failedLibrary = byId; failedRoot = rootAnimalCompanion; failedCount = byId?.Count ?? 0; failedAtUtc = DateTime.UtcNow;
                State = CavalierClassState.Faulted;
                var message = exception.GetType().Name + ": " + exception.Message;
                if (!string.Equals(message, reportedFailure, StringComparison.Ordinal))
                {
                    // Recorded only once the report succeeds, so a transient logging failure does not silence later reports.
                    try { logger.Error("Cavalier class registration failed; Mounted Combat continues without it. " + message); reportedFailure = message; } catch { }
                }
                return;
            }
            State = CavalierClassState.Registered;
            failedLibrary = null; failedRoot = null; Failure = null;
            try { AttachBond(byId); }
            catch (Exception exception) { try { logger.Exception("Cavalier bond synchronization", exception); } catch { } }
            try
            {
                EnsureLocalization();
                logger.Info("Registered the Cavalier class graph (" + Graph.Registered.Count + " blueprints); native inputs: " + string.Join("; ", Graph.NativeInputs) +
                    string.Concat(CavalierBondBlueprints.StockProblems(Graph).Select(problem => "; " + problem)) +
                    (Graph.Warnings.Count == 0 ? "" : "; warnings: " + string.Join("; ", Graph.Warnings)) +
                    (Graph.DonorWarnings.Count == 0 ? "" : "; cannot be offered: " + string.Join("; ", Graph.DonorWarnings)) + "." + (OfferedInOrdinaryPlay ? "" : " Not offered in ordinary play."));
            }
            catch (Exception exception)
            {
                try { logger.Exception("Cavalier registration report", exception); } catch { }
            }
        }

        // The bond's attachment to the Horse service (every granting feature, the two bond choices, the bond
        // progression and the bond's own rank): the one call the registration makes.
        internal void AttachBond(IDictionary<string, BlueprintScriptableObject> byId = null) =>
            companions.AttachCavalierBond(Graph.BondGrants(), new[] { Graph.BondSelection, Graph.BondPawSelection }, byId, Graph.BondProgression, Graph.Bond?.LevelRank);

        // The isolated test registration (charter safety rule 4): puts the class into the native class list by an exact lease.
        // The list's accessors are bound here; withdrawal uses only those, so it always acts on the list that was published into.
        // beforeWrite (optional): asked after every check, immediately before the lease is taken and the list is written; false
        // refuses the publication (the lab-only scenario re-checks the launcher's transaction there).
        internal bool PublishPrivately(out string error, Func<bool> beforeWrite = null)
        {
            // The progression root of this publication is captured, so withdrawal acts on it even if the root is replaced.
            var root = Kingmaker.Blueprints.Root.BlueprintRoot.Instance?.Progression;
            if (root == null) { error = "The native class list is unavailable."; return false; }
            // Only into the library the graph was registered in.
            if (!ReferenceEquals(ResourcesLibrary.LibraryObject?.BlueprintsByAssetId, libraryById)) { error = "The blueprint library changed since the Cavalier registered; it is not offered."; return false; }
            activeRoot = GameRoot;
            return PublishPrivately(() => root.CharacterClasses, value => CavalierClassList.Write(root, value), root, out error, beforeWrite);
        }

        internal bool PublishPrivately(Func<BlueprintCharacterClass[]> read, Action<BlueprintCharacterClass[]> write, object target, out string error, Func<bool> beforeWrite = null)
        {
            error = null;
            if (State != CavalierClassState.Registered || Graph == null) { error = "The Cavalier class is not registered."; return false; }
            // The library and graph are checked again now: an identity claimed by another mod, a changed graph or a reserved
            // identity held by another blueprint refuses publication, and an existing publication is withdrawn.
            ReadCompanions();
            var drift = CavalierClassBlueprints.LibraryDrift(Graph, libraryById, libraryAll) ?? CavalierClassBlueprints.ReservedHolders(libraryById, libraryAll) ?? CavalierPatchPolicy.Problem ?? DonorDrift();
            if (drift != null)
            {
                error = "The Cavalier class is not offered: " + drift + ".";
                if (publication != null && !WithdrawPrivatePublication(out var withdrawal)) error += " " + withdrawal;
                return false;
            }
            if (read == null || write == null || target == null) { error = "The native class list is unavailable."; return false; }
            if (publication != null)
            {
                var held = readClasses();
                // Another class carrying the Cavalier identity in the published list: withdraw rather than leave both offered.
                if (held != null && held.Any(item => !ReferenceEquals(item, null) && !ReferenceEquals(item, Graph.Class) && string.Equals(item.AssetGuid, Graph.Class.AssetGuid, StringComparison.Ordinal)))
                {
                    error = "Another class carries the Cavalier identity in the published list; the Cavalier was withdrawn.";
                    if (!WithdrawPrivatePublication(out var withdrawal)) error += " " + withdrawal;
                    return false;
                }
                if (ReferenceEquals(target, publishedTarget) && publication.MatchesAppended(held)) return true;
                error = "A private publication is already held in another list."; return false;
            }
            var current = read();
            if (current == null || current.Any(item => ReferenceEquals(item, Graph.Class) || item != null && string.Equals(item.AssetGuid, Graph.Class.AssetGuid, StringComparison.Ordinal)))
            { error = "The native class list already holds the Cavalier, or a class with its identity, outside the private lease."; return false; }
            if (beforeWrite != null && !beforeWrite()) { error = "The publication's write guard refused the write."; return false; }
            publication = new ExactAppendOnlyArrayLease<BlueprintCharacterClass>(current, new[] { Graph.Class }, CavalierClassList.Place(current, Graph.Class));
            readClasses = read; writeClasses = write; publishedTarget = target;
            // The lease is held before the write, so even a write that fails after assigning can be withdrawn.
            try { write(publication.CreateAppendedValue()); }
            catch (Exception exception)
            {
                // A write that failed after assigning is taken back at once: a failed publication never leaves the class offered.
                error = "The private publication write failed: " + exception.Message;
                try { WithdrawPrivatePublication(out var withdrawal); if (withdrawal != null) error += " " + withdrawal; }
                catch (Exception withdrawalException) { error += " Its withdrawal failed too: " + withdrawalException.Message; }
                return false;
            }
            Changed(true);
            return true;
        }

        private void Changed(bool offered)
        {
            CavalierLevelSessions.Offered = offered;
            // The favored class follows the class into the game's own lists and out of them, the latter in ordinary play with the next Update.
            favoredOwed = !offered && keepsOpenLevel && activeRoot != null;
            if (activeRoot != null && !favoredOwed) ListFavored(offered);
            // Only the game's own list fills its screens.
            if (activeRoot != null) CavalierLevelSessions.RefreshRows();
        }

        // An open level may hold the choice, and the game drops a choice that is no longer in its list: the entry waits for the level's end.
        private void ReleaseFavored()
        {
            favoredOwed = false;
            try { favoredOwed = CavalierLevelSessions.Pending(); }
            catch (Exception exception) { try { logger.Exception("Cavalier favored class entry", exception); } catch { } }
            if (!favoredOwed) ListFavored(false);
        }

        // It is not worth an offer or a withdrawal.
        private void ListFavored(bool offered)
        {
            try { CavalierFavoredClass.Offer(Graph, libraryAll, offered); }
            catch (Exception exception) { try { logger.Exception("Cavalier favored class entry", exception); } catch { } }
        }

        // The check reads lists other mods write. One it cannot read ends the offer; the failure must not reach the update all of Mounted Combat shares.
        private string ListProblem()
        {
            try { return companions.CavalierListProblem(); }
            catch (Exception exception) { return "the mixed-class companion filter cannot be read (" + exception.GetType().Name + ": " + exception.Message + ")"; }
        }

        // The game's own animals, read again: what another mod did to one of them changes that one choice and nothing else.
        // While a level with a choice of this mod is open nothing changes: the native commit drops, without a word, a choice its list no longer has.
        // The frame that finds the level closed reads them.
        internal Func<bool> LevelIsOpen = CavalierLevelSessions.Pending;

        private void ReadCompanions()
        {
            if (LevelIsOpen()) return;
            if (!CavalierBondBlueprints.ReadStock(Graph, libraryById, libraryAll)) return;
            EnsureLocalization();
            var problems = string.Join("; ", CavalierBondBlueprints.StockProblems(Graph));
            if (string.Equals(problems, reportedCompanions, StringComparison.Ordinal)) return;
            reportedCompanions = problems;
            try { logger.Warning(problems.Length == 0 ? "All of the Cavalier's animals are offered again." : "Cavalier: " + problems + "."); } catch { }
        }

        private string DonorDrift()
        {
            var problems = CavalierClassBlueprints.DonorProblems(Graph, libraryById);
            // A refused or drifted Call of the Wild list keeps a Cavalier's companion from being advanced by a later class.
            if (!string.IsNullOrEmpty(companions.CavalierBondFailure)) problems.Add(companions.CavalierBondFailure);
            // A faulted companion service cannot advance a new companion (a pending one is the detached cases' own state).
            if (companions.State == HorseCompanionBlueprintState.Faulted) problems.Add("Mounted Combat's companion service is faulted, so a new Cavalier companion could not advance");
            var listProblem = ListProblem();
            if (listProblem != null) problems.Add(listProblem);
            return problems.Count == 0 ? null : "the borrowed blueprints do not fit: " + string.Join("; ", problems);
        }

        // Withdraws the private publication from the list it was made in. Another mod's later change stays; only the Cavalier
        // entry is taken out, so the unfinished class never remains selectable (disable and teardown included).
        // Every withdrawal call, whichever caller makes it (the lab-only scenario's evidence records the real count).
        internal int WithdrawCalls { get; private set; }

        internal bool WithdrawPrivatePublication(out string error)
        {
            WithdrawCalls++;
            nextOfferUtc = default(DateTime);
            error = null;
            var changed = publication != null;
            if (publication != null)
            {
                var current = readClasses();
                if (publication.TryRestore(current, out var restored, out var leaseError)) writeClasses(restored);
                else
                {
                    error = "The native class list changed after the private publication (" + leaseError + "); the other changes were kept and only the Cavalier entry was withdrawn.";
                    if (current != null && current.Any(item => ReferenceEquals(item, Graph.Class))) writeClasses(current.Where(item => !ReferenceEquals(item, Graph.Class)).ToArray());
                }
                publication = null; readClasses = null; writeClasses = null; publishedTarget = null; withdrawalOwed = false;
            }
            // A root that was replaced by a copy holds the entry too.
            var root = activeRoot?.Invoke();
            if (root?.CharacterClasses != null && Graph != null && Array.IndexOf(root.CharacterClasses, Graph.Class) >= 0)
            {
                CavalierClassList.Write(root, root.CharacterClasses.Where(item => !ReferenceEquals(item, Graph.Class)).ToArray());
                changed = true;
            }
            if (changed || favoredOwed) Changed(false);
            return error == null;
        }

        // Ordinary play, every frame while the services run: offered once everything about the class validates, and held in exactly one entry of
        // the list the game reads now (a reload can replace it, another mod can rewrite it). An offer that is no longer sound ends at once, and an
        // entry another mod puts back without an offer is taken out in the same frame; only the next offer waits, at most RetrySeconds after
        // the last. A refusal leaves the list as it was and is logged once per reason.
        internal void Offer()
        {
            if (State != CavalierClassState.Registered || updateFailed) return;
            string problem;
            keepsOpenLevel = true;
            try
            {
                var root = Kingmaker.Blueprints.Root.BlueprintRoot.Instance?.Progression;
                if (root?.CharacterClasses == null) return;
                if (publication != null && !withdrawalOwed && ReferenceEquals(root, publishedTarget) && Sound(root.CharacterClasses)) return;
                var next = nextOfferUtc;
                activeRoot = GameRoot;
                if (publication != null || Array.IndexOf(root.CharacterClasses, Graph.Class) >= 0) WithdrawPrivatePublication(out _);
                nextOfferUtc = next;
                if (DateTime.UtcNow < next) return;
                problem = CavalierOrderBlueprints.Unfinished() is string unfinished ? "The Cavalier class is not offered: " + unfinished + "." : PublishPrivately(out var refusal) ? null : refusal;
            }
            catch (Exception exception) { problem = "The Cavalier class is not offered: " + exception.GetType().Name + ": " + exception.Message; CloseAdmission(); }
            finally { keepsOpenLevel = false; }
            nextOfferUtc = DateTime.UtcNow.AddSeconds(RetrySeconds);
            try
            {
                if (problem == null) logger.Info("The Cavalier class is offered in character creation, mercenary hiring, level-up and retraining.");
                else if (!string.Equals(problem, reportedRefusal, StringComparison.Ordinal)) logger.Warning(problem);
                reportedRefusal = problem;
            }
            catch { }
        }

        // One entry of the class and no other class with its identity; and one registered identity each frame, the whole graph in seconds.
        // A blueprint another mod left without its identity is not sound either.
        private bool Sound(BlueprintCharacterClass[] classes)
        {
            var own = 0;
            foreach (var item in classes)
                if (ReferenceEquals(item, Graph.Class)) own++;
                else if (!ReferenceEquals(item, null) && item.AssetGuid == Graph.Class.AssetGuid) return false;
            nextIdentity = (nextIdentity + 1) % Graph.Registered.Count;
            var blueprint = Graph.Registered[nextIdentity];
            return own == 1 && blueprint != null && blueprint.AssetGuid != null && libraryById.TryGetValue(blueprint.AssetGuid, out var held) && ReferenceEquals(held, blueprint);
        }

        public void Dispose()
        {
            if (State == CavalierClassState.Disposed) return;
            string error;
            try { WithdrawPrivatePublication(out error); }
            catch (Exception exception)
            {
                // The publication is still held: the service stays undisposed, so a later Dispose (or stop) retries the withdrawal.
                try { logger.Exception("Cavalier private publication withdrawal at teardown", exception); } catch { }
                return;
            }
            State = CavalierClassState.Disposed;
            if (error != null) try { logger.Info(error); } catch { }
        }

        internal static IEnumerable<KeyValuePair<string, string>> EnglishText => CavalierClassBlueprints.EnglishText.Concat(CavalierBondBlueprints.EnglishText).Concat(CavalierChallengeBlueprints.EnglishText)
            .Concat(CavalierTacticianBlueprints.EnglishText).Concat(CavalierBannerBlueprints.EnglishText).Concat(CavalierMightyBlueprints.EnglishText).Concat(CavalierCapstoneBlueprints.EnglishText)
            .Concat(CavalierGendarmeBlueprints.EnglishText).Concat(CavalierFavoredClass.EnglishText).Concat(CavalierOrderBlueprints.EnglishText);

        private bool EnsureLocalization()
        {
            var pack = LocalizationManager.CurrentPack;
            if (pack == null || pack.Strings == null) return false;
            foreach (var entry in Graph == null ? EnglishText : EnglishText.Concat(Graph.BondTexts))
            {
                if (pack.Strings.TryGetValue(entry.Key, out var current))
                {
                    // A translation of a Cavalier key keeps its own text.
                    continue;
                }
                pack.Strings.Add(entry.Key, entry.Value);
            }
            localizedPack = pack;
            return true;
        }

        // The engine's destruction, kept out of line (and replaceable by the detached gate, which has no engine).
        internal Action<UnityEngine.Object> DestroyObject = DestroyNative;

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void DestroyNative(UnityEngine.Object value) => UnityEngine.Object.Destroy(value);

        private void DestroyOwnedObjects(int from)
        {
            for (var index = ownedObjects.Count - 1; index >= from; index--)
            {
                if (!ReferenceEquals(ownedObjects[index], null)) DestroyObject(ownedObjects[index]);
                ownedObjects.RemoveAt(index);
            }
        }

        internal static LocalizedString NewText(string key)
        {
            var value = new LocalizedString();
            LocalizedStringKeyField.SetValue(value, key);
            return value;
        }

        private static FieldInfo ResolveKeyField()
        {
            var field = typeof(LocalizedString).GetField("m_Key", BindingFlags.NonPublic | BindingFlags.Instance);
            if (field == null || field.MetadataToken != LocalizedStringKeyFieldToken || field.FieldType != typeof(string))
                throw new MissingFieldException(typeof(LocalizedString).FullName, "m_Key exact token " + LocalizedStringKeyFieldToken.ToString("X8"));
            return field;
        }

        private CavalierBlueprintHost ProductionHost() => new CavalierBlueprintHost((type, objectName) =>
        {
            var value = ScriptableObject.CreateInstance(type);
            value.name = objectName;
            value.hideFlags = HideFlags.HideAndDontSave;
            return value;
        }, value => value == null ? "<destroyed>" : value.name, NewText)
        {
            OwnPicture = resource => HorseCompanionBlueprintService.CreateEmbeddedSprite(resource, "KMC_" + resource, ownedObjects)
        };
    }

    // Only publication and withdrawal change the global list. HP and dungeon
    // boons consume a local view, even if another hook re-enters or throws.
    internal static class CavalierClassList
    {

        // The one place that writes the native list.
        internal static void Write(Kingmaker.Blueprints.Root.ProgressionRoot root, BlueprintCharacterClass[] classes) => root.CharacterClasses = classes;

        // The game shows the list as it stands: base classes by name, then the prestige classes. Mods that add classes sort it the same way, so
        // the class goes before the first base class whose name follows its own, and after the last base class when none does (or when the
        // game has no text for its name yet).
        internal static int Place(BlueprintCharacterClass[] classes, BlueprintCharacterClass own) =>
            PlaceByName(classes, own.Name, item => ReferenceEquals(item, null) || item.PrestigeClass ? null : item.Name);

        // Items without a name of their own (null) are passed over.
        internal static int PlaceByName<T>(T[] items, string name, Func<T, string> nameOf)
        {
            var place = 0;
            for (var index = 0; index < items.Length; index++)
            {
                var other = nameOf(items[index]);
                if (other == null) continue;
                if (!string.IsNullOrEmpty(name) && string.Compare(other, name, StringComparison.CurrentCulture) > 0) return index;
                place = index + 1;
            }
            return place;
        }

        // The class object this mod registered (or adopted from its own earlier service), never a foreign class that has its identity.
        internal static bool IsOwn(BlueprintCharacterClass item)
        {
            if (ReferenceEquals(item, null)) return false;
            foreach (var graph in CavalierClassBlueprints.RetainedGraphs) if (ReferenceEquals(graph.Class, item)) return true;
            return false;
        }

        internal static BlueprintCharacterClass[] With(BlueprintCharacterClass[] classes, Kingmaker.UnitLogic.Class.LevelUp.LevelUpState state)
        {
            var taken = state?.SelectedClass;
            if (classes == null || !IsOwn(taken) || classes.Any(item => ReferenceEquals(item, taken))) return classes;
            return classes.Concat(new[] { taken }).ToArray();
        }

        internal static BlueprintCharacterClass[] Without(BlueprintCharacterClass[] classes)
        {
            if (classes == null || !classes.Any(IsOwn)) return classes;
            return classes.Where(item => !IsOwn(item)).ToArray();
        }
    }
}
