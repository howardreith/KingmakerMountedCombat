using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Persistence;
using KingmakerMountedCombat.Integration;

namespace KingmakerMountedCombat.Diagnostics
{
    // Save isolation for the cold reload of an isolated campaign (Cavalier native milestone, 2026-12-13). At the empty main menu it
    // builds the read-only one-load authority over the run's own root (holding only the ordinary copy of the created campaign's
    // verified Manual), activates the runtime save authorization with it bound, installs and binds the unchanged native redirection,
    // and requires the redirected native enumeration to be exactly that one save with the admitted identity and bytes. Held for the
    // life of the process.
    internal sealed class IsolatedCampaignColdIsolation
    {
        private const string HarmonyId = "KingmakerMountedCombat.PersistenceIsolation";
        private static readonly FieldInfo UpdateTask = typeof(SaveManager).GetField("m_UpdateTask", BindingFlags.Instance | BindingFlags.NonPublic);
        private readonly RuntimeRequest request;
        private readonly RuntimeSaveAuthorization runtime;
        private PersistenceSaveAuthorization authority;
        private IDisposable runtimeLease;
        private bool redirected;
        internal bool Ready { get; private set; }
        internal bool RuntimeAuthorityHeld => runtimeLease != null;
        internal PersistenceSaveAuthorization Authority => authority;
        internal SaveInfo Source { get; private set; }

        internal IsolatedCampaignColdIsolation(RuntimeRequest request, RuntimeSaveAuthorization runtime)
        {
            if (request?.CavalierCold?.Manual == null || runtime == null || string.IsNullOrEmpty(request.RunId) || string.IsNullOrEmpty(request.EvidenceRoot))
                throw new ArgumentException("An isolated cold reload needs its exact request, cold source and runtime authorization.");
            this.request = request; this.runtime = runtime;
        }

        // Only the save of an earlier build is the first autosave of its campaign.
        private static SaveInfo.SaveType ExpectedType(RuntimeRequest request) => request.Scenario == CavalierPublic.Older ? SaveInfo.SaveType.Auto : SaveInfo.SaveType.Manual;

        internal bool TryPrepare()
        {
            if (Ready) return true;
            var game = Game.Instance;
            var manual = request.CavalierCold.Manual;
            if (game?.SaveManager == null || game.CurrentlyLoadedArea != null || Game.NewGameUnit != null)
                throw new InvalidOperationException("Isolated cold-reload save isolation must be installed at the empty main menu.");
            if (!redirected)
            {
                if (UpdateTask == null || UpdateTask.MetadataToken != 0x04005410)
                    throw new InvalidOperationException("Native save enumeration task contract changed.");
                var priorTask = (Task)UpdateTask.GetValue(game.SaveManager);
                if (priorTask != null && !priorTask.IsCompleted) return false;
                if (runtime.IsActive || NativePersistenceIsolation.IsIsolated)
                    throw new InvalidOperationException("A save authority is already active in this process.");
                var lab = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(request.EvidenceRoot)));
                var runRoot = Path.Combine(lab, "runtime-staging", "persistence-" + request.RunId);
                var charge = request.Scenario == RuntimeRequest.StrikeSave || request.Scenario == RuntimeRequest.PartySave || request.OwnSave;
                var removal = request.Scenario == CavalierPublic.Removal;
                // Bear and Boar: a plan that ends in save has the same one-load one-write plan under its own leaf.
                var checkpoint = charge || removal || request.BearBoarSave || request.Scenario == RuntimeRequest.CavalierChallengeSpentScenario;
                authority = removal ? PersistenceSaveAuthorization.ForRemovalCleanup(runRoot, request.RunId, manual)
                    : request.BearBoarSave ? PersistenceSaveAuthorization.ForBearBoarCheckpoint(runRoot, request.RunId, manual)
                    : charge ? PersistenceSaveAuthorization.ForChargeCheckpoint(runRoot, request.RunId, manual)
                    : checkpoint ? PersistenceSaveAuthorization.ForCavalierSpentProducer(runRoot, request.RunId, manual)
                    : PersistenceSaveAuthorization.ForIsolatedCampaignCold(runRoot, request.RunId, manual.FileName, manual.InternalName, manual.Area,
                        manual.Sha256, manual.GameId, manual.GameName, ExpectedType(request).ToString());
                if (!(checkpoint ? authority.MatchesCavalierSpentInput(manual.FileName, manual.Sha256, manual.GameId, 0)
                    : authority.MatchesIsolatedCampaignColdPlan(manual.FileName, manual.Sha256, manual.GameId)))
                    throw new InvalidOperationException("The isolated cold reload's authority is not its exact one-load plan.");
                runtimeLease = runtime.ActivateIsolatedCampaign(authority);
                var harmony = HarmonyInstance.Create(HarmonyId);
                try
                {
                    NativePersistenceIsolation.Install(harmony);
                    NativePersistenceIsolation.Bind(authority);
                }
                catch { harmony.UnpatchAll(HarmonyId); throw; }
                redirected = true;
                game.SaveManager.UpdateSaveListAsync();
                return false;
            }
            if (!game.SaveManager.AreSavesUpToDate) return false;
            var saves = game.SaveManager.ToArray();
            if (game.SaveManager.SavePath != authority.Root || saves.Length != 1 || saves[0].FileName != manual.FileName || saves[0].GameId != manual.GameId ||
                saves[0].Name != manual.InternalName || saves[0].Type != ExpectedType(request) || !saves[0].HasFileOnDisk ||
                !runtime.IsExactPersistenceScope(authority) || !NativePersistenceIsolation.IsExactAuthority(authority))
                throw new InvalidOperationException("The redirected native save list is not exactly the run's one copied Manual.");
            Source = saves[0];
            Ready = true;
            return true;
        }
    }
}
