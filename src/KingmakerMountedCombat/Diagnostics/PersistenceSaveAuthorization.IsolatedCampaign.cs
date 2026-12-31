using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace KingmakerMountedCombat.Diagnostics
{
    // The isolated-campaign mode (Cavalier native milestone, 2026-12-13): a run that starts with ZERO input saves. It exists only
    // for a lab scenario that creates one disposable native campaign in a freshly owned root; it is selected solely through
    // ForIsolatedCampaign, never by the ordinary constructor rules, which still require the validated fixture campaign beside any
    // bootstrap leaf. Every declared leaf is a campaign-B (bootstrap) writable leaf that is empty at binding; the root must be empty;
    // no load is admitted; the fixture identity is a run-derived sentinel that is not a GUID, so no real campaign (whose GameId is a
    // native GUID) can ever be admitted as the fixture campaign, and the baseline hash is a value no file can have. The native
    // bootstrap window then freezes the one engine-minted identity exactly as for campaign B. Nothing here selects a save root:
    // the root is the run's own, and NativePersistenceIsolation's redirection is what any write must pass through.
    internal sealed partial class PersistenceSaveAuthorization
    {
        internal const string IsolatedCampaignSentinelPrefix = "kmc-isolated-campaign:";
        // All zero: never the SHA-256 of any byte sequence one can construct, so no file is ever admitted as a "baseline copy".
        internal const string IsolatedCampaignNoBaseline = "0000000000000000000000000000000000000000000000000000000000000000";
        private bool isolatedCampaignOnly;
        internal bool IsIsolatedCampaign => isolatedCampaignOnly;
        private bool isolatedColdOnly;
        internal bool IsIsolatedCampaignCold => isolatedColdOnly;
        internal bool IsCavalierSpentProducer { get; private set; }
        private bool spentReserved, spentWriteStarted;
        internal bool ChargeCheckpoint { get; private set; }
        // Sprint 03: the party save run's checkpoint, the same one-load one-write plan under its own name and leaf.
        internal bool PartyCheckpoint { get; private set; }
        // Sprint 08: the checkpoint of the plan own-save, the same plan again under its own name and leaf.
        internal bool OwnCheckpoint { get; private set; }
        // Sprint 08B: the cleanup save of the removal preparation, which names its own save.
        internal bool RemovalCheckpoint { get; private set; }
        // Bear and Boar: the checkpoint of a plan that ends in save, the same plan again under its own name and leaf
        // (ForBearBoarCheckpoint, RuntimeAutomationHost.BearBoarSave.cs).
        internal bool BearBoarCheckpoint { get; private set; }
        private string planSaveRun;
        // The one Manual the checkpoint's run was given: the foundation, or for two recovery plans the save of another (RuntimeRequest.RecoveryInput).
        private string InputLeaf => CavalierColdSource.PlanInputLeaf(planSaveRun);
        internal string CheckpointName => RemovalCheckpoint ? CavalierPublic.CleanupName : BearBoarCheckpoint ? CavalierColdSource.PlanSaveName(planSaveRun) : ChargeCheckpoint ? CavalierColdSource.ChargeName : PartyCheckpoint ? CavalierColdSource.PartyName : OwnCheckpoint ? CavalierColdSource.OwnName : CavalierColdSource.SpentName;
        internal string CheckpointLeaf => RemovalCheckpoint ? CavalierPublic.CleanupLeaf : BearBoarCheckpoint ? CavalierColdSource.PlanSaveLeaf(planSaveRun) : ChargeCheckpoint ? CavalierColdSource.ChargeLeaf : PartyCheckpoint ? CavalierColdSource.PartyLeaf : OwnCheckpoint ? CavalierColdSource.OwnLeaf : CavalierColdSource.SpentLeaf;

        internal static PersistenceSaveAuthorization ForRemovalCleanup(string runRoot, string runId, RuntimeSaveDescriptor input)
        {
            if (!CavalierPublic.Declared(CavalierPublic.Removal, runId) || input?.FileName != CavalierColdSource.ManualLeaf || input.InternalName != CavalierColdSource.ManualName)
                throw new ArgumentException("A removal cleanup needs its declared run and the Manual of a public campaign.");
            var scope = CreateColdAuthority(runRoot, runId, input.FileName, input.InternalName, input.Area, input.Sha256, input.GameId, input.GameName, true);
            scope.RemovalCheckpoint = true;
            return scope;
        }

        // The foundation is the one the run's admission pins (RuntimeRequest.AttackFoundation): the minimal Horse campaign for a cav08
        // attempt, the Cavalier foundation for a cav07 attempt.
        internal static PersistenceSaveAuthorization ForBearBoarCheckpoint(string runRoot, string runId, RuntimeSaveDescriptor input)
        {
            if (!RuntimeRequest.BearBoarWriter(runId) || input?.FileName != CavalierColdSource.PlanInputLeaf(runId) ||
                input.InternalName != CavalierColdSource.PlanInputName(runId) ||
                RuntimeRequest.RecoveryInput(runId) == null && input.Sha256 != (runId.StartsWith("cav08-", StringComparison.Ordinal) ? "4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a"
                    : "eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba"))
                throw new ArgumentException("Bear and Boar foundation");
            var scope = CreateColdAuthority(runRoot, runId, input.FileName, input.InternalName, input.Area, input.Sha256,
                input.GameId, input.GameName, true);
            scope.BearBoarCheckpoint = true;
            scope.planSaveRun = runId;
            return scope;
        }

        internal static PersistenceSaveAuthorization ForChargeCheckpoint(string runRoot, string runId, RuntimeSaveDescriptor input)
        {
            var party = RuntimeRequest.PartyWriter(runId);
            var own = RuntimeRequest.OwnWriter(runId);
            if (!RuntimeRequest.ChargeWriter(runId) && !party && !own || input?.FileName != CavalierColdSource.ManualLeaf ||
                input.InternalName != CavalierColdSource.ManualName ||
                input.Sha256 != RuntimeRequest.FoundationHash(runId))
                throw new ArgumentException("Charge foundation");
            var scope = CreateColdAuthority(runRoot, runId, input.FileName, input.InternalName, input.Area, input.Sha256,
                input.GameId, input.GameName, true);
            scope.ChargeCheckpoint = !party && !own;
            scope.PartyCheckpoint = party;
            scope.OwnCheckpoint = own;
            return scope;
        }

        internal bool MatchesCompletedCharge(string campaign, string inputHash, string outputHash)
        {
            lock (sync)
            {
                if (!ChargeCheckpoint && !PartyCheckpoint && !OwnCheckpoint && !BearBoarCheckpoint || !IsCavalierSpentProducer || !spentReserved || !spentWriteStarted ||
                    admittedNativeLoadRequests != 1 || admittedNativeWriteRequests != 1 || entries.Count != 2 ||
                    campaign != gameId || string.IsNullOrEmpty(outputHash)) return false;
                var source = entries[InputLeaf];
                var output = entries[CheckpointLeaf];
                if (source.Writable || source.Hash != inputHash || output.Hash != outputHash || output.Writing ||
                    output.Name != CheckpointName || output.Type != "Manual") return false;
                VerifyFile(InputLeaf, source);
                VerifyFile(CheckpointLeaf, output);
                return true;
            }
        }

        // The cold reload of an isolated campaign's own Manual, in a fresh process and a fresh owned root: one read-only leaf pinned by
        // its hash and carrying the created campaign's real (engine-minted GUID) identity, exactly one load, no writable leaf; the root
        // holds nothing but that ordinary copy and the area stash is empty. No fixture or baseline exists; the baseline hash is the
        // impossible value, so the ordinary rules (identity, hash, read-only, one load) decide everything.
        internal static PersistenceSaveAuthorization ForIsolatedCampaignCold(string authorizedRunRoot, string runId, string fileName, string internalName,
            string area, string sha256, string campaignId, string campaignName, string saveType = "Manual")
        {
            return CreateColdAuthority(authorizedRunRoot, runId, fileName, internalName, area, sha256, campaignId, campaignName, false, saveType);
        }

        internal static PersistenceSaveAuthorization ForCavalierSpentProducer(string runRoot, string runId, RuntimeSaveDescriptor manual)
        {
            if (!RuntimeRequest.IsDeclaredCavalierCombat(RuntimeRequest.CavalierChallengeSpentScenario, runId) ||
                manual?.FileName != CavalierColdSource.ManualLeaf || manual.InternalName != CavalierColdSource.ManualName)
                throw new ArgumentException("A Challenge checkpoint needs its declared run and genuine foundation Manual.");
            return CreateColdAuthority(runRoot, runId, manual.FileName, manual.InternalName, manual.Area, manual.Sha256,
                manual.GameId, manual.GameName, true);
        }

        private static PersistenceSaveAuthorization CreateColdAuthority(string authorizedRunRoot, string runId, string fileName,
            string internalName, string area, string sha256, string campaignId, string campaignName, bool spentProducer, string saveType = "Manual")
        {
            if (runId == null || !Regex.IsMatch(runId, "^[A-Za-z0-9._-]{1,120}$")) throw new ArgumentException("An isolated cold reload needs its exact run id.");
            Guid minted;
            if (!Guid.TryParse(campaignId ?? "", out minted) || minted == Guid.Empty || campaignId.StartsWith(IsolatedCampaignSentinelPrefix, StringComparison.Ordinal))
                throw new ArgumentException("An isolated cold reload loads only a real engine-minted campaign.");
            var runRoot = Canonical(authorizedRunRoot);
            if (!string.Equals(Path.GetFileName(runRoot), "persistence-" + runId, StringComparison.Ordinal) ||
                !string.Equals(Path.GetFileName(Path.GetDirectoryName(runRoot)), "runtime-staging", StringComparison.Ordinal))
                throw new ArgumentException("An isolated cold reload's root must be its own runtime-staging/persistence-<runId>.");
            var root = Path.Combine(runRoot, "Saved Games");
            var areas = Path.Combine(runRoot, "Areas");
            RequireDirectory(root); RequireDirectory(areas);
            if ((File.GetAttributes(runRoot) & FileAttributes.ReparsePoint) != 0 || (File.GetAttributes(areas) & FileAttributes.ReparsePoint) != 0)
                throw new ArgumentException("An isolated cold reload's root and area stash must be owned directories, not links.");
            var held = Directory.EnumerateFileSystemEntries(root).Select(Path.GetFileName).ToArray();
            if (held.Length != 1 || held[0] != fileName || Directory.EnumerateFileSystemEntries(areas).Any())
                throw new ArgumentException("An isolated cold reload's root holds exactly its one copied Manual and an empty area stash.");
            var input = new PersistenceSaveEntry { FileName = fileName, InternalName = internalName, SaveType = saveType,
                Area = area, InitialSha256 = sha256, Writable = false };
            var scope = new PersistenceSaveAuthorization(authorizedRunRoot, campaignId, campaignName, IsolatedCampaignNoBaseline,
                new[] { input }, null, null, spentProducer ? (int?)1 : null, 1);
            scope.isolatedColdOnly = !spentProducer;
            scope.IsCavalierSpentProducer = spentProducer;
            return scope;
        }

        internal bool MatchesIsolatedCampaignColdPlan(string fileName, string sha256, string campaignId) =>
            MatchesIsolatedCampaignColdState(fileName, sha256, campaignId, 0);

        internal bool MatchesLoadedIsolatedCampaignColdPlan(string fileName, string sha256, string campaignId) =>
            MatchesIsolatedCampaignColdState(fileName, sha256, campaignId, 1);

        private bool MatchesIsolatedCampaignColdState(string fileName, string sha256, string campaignId, int expectedLoads)
        {
            lock (sync)
            {
                Entry entry;
                return isolatedColdOnly && !isolatedCampaignOnly && !declaresBootstrap && maximumNativeLoadRequests == 1 && !maximumNativeWriteRequests.HasValue &&
                    entries.Count == 1 && entries.TryGetValue(fileName, out entry) && !entry.Writable && entry.Hash == sha256 && !entry.Bootstrap &&
                    entry.ForeignGameId == null && gameId == campaignId && admittedNativeLoadRequests == expectedLoads && admittedNativeWriteRequests == 0;
            }
        }

        internal bool MatchesCavalierSpentInput(string fileName, string sha256, string campaign, int admittedLoads)
        {
            lock (sync)
            {
                return IsCavalierSpentProducer && !isolatedColdOnly && !isolatedCampaignOnly && !declaresBootstrap &&
                    maximumNativeLoadRequests == 1 && maximumNativeWriteRequests == 1 && admittedNativeLoadRequests == admittedLoads &&
                    admittedNativeWriteRequests == 0 && !spentReserved && entries.Count == 1 && gameId == campaign &&
                    fileName == InputLeaf && entries.TryGetValue(fileName, out var input) &&
                    input.Name == CavalierColdSource.PlanInputName(planSaveRun) && input.Type == "Manual" && !input.Writable && !input.Writing && input.Hash == sha256;
            }
        }

        internal void ReserveCavalierSpentManual(RuntimeSaveDescriptor manual, int nativeNumber)
        {
            lock (sync)
            {
                if (nativeNumber != CavalierColdSource.PlanSaveNumber(planSaveRun) || manual == null || !MatchesCavalierSpentInput(manual.FileName, manual.Sha256, manual.GameId, 1))
                    throw new InvalidOperationException("The Challenge checkpoint requires the single loaded input and the next native Manual slot.");
                var input = entries[manual.FileName];
                if (input.Area != manual.Area || manual.GameName != gameName || manual.InternalName != input.Name)
                    throw new InvalidOperationException("The Challenge checkpoint source descriptor changed.");
                VerifyFile(manual.FileName, input);
                var output = new Entry { Name = CheckpointName, Type = "Manual", Area = input.Area, Writable = true };
                VerifyFile(CheckpointLeaf, output);
                entries.Add(CheckpointLeaf, output);
                spentReserved = true;
            }
        }

        internal static PersistenceSaveAuthorization ForIsolatedCampaign(string authorizedRunRoot, string runId, IEnumerable<PersistenceSaveEntry> leaves,
            int maximumWriteRequests)
        {
            if (runId == null || !Regex.IsMatch(runId, "^[A-Za-z0-9._-]{1,120}$")) throw new ArgumentException("An isolated campaign needs its exact run id.");
            if (leaves == null) throw new ArgumentNullException(nameof(leaves));
            var declared = leaves.ToList();
            if (declared.Count == 0 || declared.Count > 8 || declared.Any(item => item == null || item.Campaign != "B" || !item.Writable ||
                !string.IsNullOrEmpty(item.InitialSha256) || item.ForeignGameId != null || item.ForeignGameName != null))
                throw new ArgumentException("An isolated campaign declares only empty writable leaves of its own new campaign.");
            if (maximumWriteRequests < 1 || maximumWriteRequests > declared.Count)
                throw new ArgumentException("An isolated campaign's write count is bounded by its declared leaves.");
            // The root is the run's own (runtime-staging/persistence-<runId>), with an empty save folder and an empty area stash.
            var runRoot = Canonical(authorizedRunRoot);
            if (!string.Equals(Path.GetFileName(runRoot), "persistence-" + runId, StringComparison.Ordinal) ||
                !string.Equals(Path.GetFileName(Path.GetDirectoryName(runRoot)), "runtime-staging", StringComparison.Ordinal))
                throw new ArgumentException("An isolated campaign's root must be its own runtime-staging/persistence-<runId>.");
            var root = Path.Combine(runRoot, "Saved Games");
            var areas = Path.Combine(runRoot, "Areas");
            RequireDirectory(root); RequireDirectory(areas);
            if ((File.GetAttributes(runRoot) & FileAttributes.ReparsePoint) != 0 || (File.GetAttributes(areas) & FileAttributes.ReparsePoint) != 0)
                throw new ArgumentException("An isolated campaign's root and area stash must be owned directories, not links.");
            if (Directory.EnumerateFileSystemEntries(root).Any() || Directory.EnumerateFileSystemEntries(areas).Any())
                throw new ArgumentException("An isolated campaign starts from an empty owned root and area stash.");
            return new PersistenceSaveAuthorization(authorizedRunRoot, IsolatedCampaignSentinelPrefix + runId, "KMC isolated campaign " + runId,
                IsolatedCampaignNoBaseline, declared, null, null, maximumWriteRequests, 0, isolatedCampaignOnly: true);
        }

        // The create plan: the preset's first autosave admitted before any area, one Manual output, no load, nothing frozen yet.
        internal bool MatchesIsolatedCampaignCreatePlan(string presetArea, string autoName, string manualLeaf, string manualName)
        {
            lock (sync)
            {
                Entry auto, manual;
                return isolatedCampaignOnly && declaresBootstrap && maximumNativeLoadRequests == 0 && maximumNativeWriteRequests == 2 &&
                    entries.Count == 2 && admittedNativeLoadRequests == 0 && admittedNativeWriteRequests == 0 &&
                    bootstrapGameId == null && !bootstrapWindowOpen &&
                    entries.TryGetValue(Chunk7NativeBootstrapSelection.AutoLeaf, out auto) && auto.Type == "Auto" && auto.Area == presetArea &&
                    autoName != null && auto.Name == autoName &&
                    auto.Bootstrap && auto.Writable && auto.AdmitsBeforeArea && auto.Hash == null && !auto.Writing &&
                    manualLeaf != null && entries.TryGetValue(manualLeaf, out manual) && manual.Type == "Manual" && manual.Name == manualName && manual.Area == presetArea &&
                    manual.Bootstrap && manual.Writable && !manual.AdmitsBeforeArea && manual.Hash == null && !manual.Writing;
            }
        }
    }
}
