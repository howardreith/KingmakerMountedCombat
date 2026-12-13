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
    // Save isolation for a run that starts with ZERO input saves (Cavalier native milestone, 2026-12-13). Before any world exists it
    // builds the isolated-campaign authority over the run's own empty root (runtime-staging/persistence-<runId>), activates the
    // runtime save authorization with that authority bound (an inactive authorization would let the native save routine pass
    // ungated), installs and binds the unchanged native redirection (save path, area stash, slot settings, write leases, Steam cloud
    // blocked), and then requires the redirected native enumeration to be empty and the native save path to be the owned root. The
    // runtime lease and the binding are held for the life of the process: isolation is never released before exit, on any path.
    internal sealed class IsolatedCampaignIsolation
    {
        internal const string ManualLeaf = "Manual_1_KMC_CAV.zks";
        internal const string ManualName = "KMC_CAV";
        private const string HarmonyId = "KingmakerMountedCombat.PersistenceIsolation";
        private static readonly FieldInfo UpdateTask = typeof(SaveManager).GetField("m_UpdateTask", BindingFlags.Instance | BindingFlags.NonPublic);
        private readonly RuntimeRequest request;
        private readonly RuntimeSaveAuthorization runtime;
        private readonly string presetArea;
        private PersistenceSaveAuthorization authority;
        private IDisposable runtimeLease;
        private bool redirected;
        internal bool Ready { get; private set; }
        // Held, never disposed: the activation lasts until the process exits.
        internal bool RuntimeAuthorityHeld => runtimeLease != null;
        internal PersistenceSaveAuthorization Authority => authority;
        internal string RunRoot { get; private set; }

        internal IsolatedCampaignIsolation(RuntimeRequest request, RuntimeSaveAuthorization runtime, string presetArea)
        {
            if (request == null || runtime == null || string.IsNullOrEmpty(request.RunId) || string.IsNullOrEmpty(request.EvidenceRoot) ||
                string.IsNullOrEmpty(presetArea))
                throw new ArgumentException("An isolated campaign needs its exact request, runtime authorization and preset area.");
            this.request = request; this.runtime = runtime; this.presetArea = presetArea;
        }

        // False while waiting (the menu's own enumeration, then the redirected one); true once isolation is verified; throws on any
        // unsafe state, after which nothing may start a world (the caller fails the run).
        internal bool TryPrepare()
        {
            if (Ready) return true;
            var game = Game.Instance;
            if (game?.SaveManager == null || game.CurrentlyLoadedArea != null || Game.NewGameUnit != null)
                throw new InvalidOperationException("Isolated-campaign save isolation must be installed at the empty main menu.");
            if (!redirected)
            {
                if (UpdateTask == null || UpdateTask.MetadataToken != 0x04005410)
                    throw new InvalidOperationException("Native save enumeration task contract changed.");
                var priorTask = (Task)UpdateTask.GetValue(game.SaveManager);
                if (priorTask != null && !priorTask.IsCompleted) return false;
                if (runtime.IsActive || NativePersistenceIsolation.IsIsolated)
                    throw new InvalidOperationException("A save authority is already active in this process.");
                var lab = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(request.EvidenceRoot)));
                RunRoot = Path.Combine(lab, "runtime-staging", "persistence-" + request.RunId);
                var areas = Path.Combine(RunRoot, "Areas");
                if (!Directory.Exists(areas) || Directory.EnumerateFileSystemEntries(areas).Any() ||
                    (File.GetAttributes(areas) & FileAttributes.ReparsePoint) != 0 ||
                    (File.GetAttributes(RunRoot) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("The isolated campaign's area stash must be an empty owned directory.");
                authority = PersistenceSaveAuthorization.ForIsolatedCampaign(RunRoot, request.RunId, new[]
                {
                    new PersistenceSaveEntry { FileName = Chunk7NativeBootstrapSelection.AutoLeaf, InternalName = RuntimePersistenceScenario.SlotName(SaveInfo.SaveType.Auto),
                        SaveType = "Auto", Area = presetArea, Writable = true, Campaign = "B", AdmitsBeforeArea = true },
                    new PersistenceSaveEntry { FileName = ManualLeaf, InternalName = ManualName, SaveType = "Manual", Area = presetArea, Writable = true, Campaign = "B" }
                }, 2);
                if (!authority.MatchesIsolatedCampaignCreatePlan(presetArea, RuntimePersistenceScenario.SlotName(SaveInfo.SaveType.Auto), ManualLeaf, ManualName))
                    throw new InvalidOperationException("The isolated campaign's authority is not its exact create plan.");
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
            if (game.SaveManager.SavePath != authority.Root || game.SaveManager.Any() || Directory.EnumerateFileSystemEntries(authority.Root).Any() ||
                !runtime.IsExactPersistenceScope(authority) || !NativePersistenceIsolation.IsExactAuthority(authority))
                throw new InvalidOperationException("The redirected native save list is not the run's own empty root.");
            Ready = true;
            return true;
        }
    }
}
