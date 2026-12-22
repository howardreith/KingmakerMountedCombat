using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Six dedicated OWN consumers. The ordinary RT samples run to completion first.
    // The story hub is a controlled noncapital transfer target, not the campaign's
    // dungeon entrance. The latter asks for an AfterEntry save and is never used.
    internal sealed partial class RuntimeAutomationHost
    {
        private const string PassageEntry = "104849f5f7ea36748aeeb036551047a9";
        private const string PassageArea = "fd1b6fa9f788ca24e86bd922a10da080";
        private bool PassageReload => OwnReload && RuntimeRequest.Passage(request.RunId) != null;
        private static bool PassageQueued() => LoadingProcess.Instance != null && LoadingProcess.Instance.QueuedNames.Any();
        private CancellationToken passageStop;

        private bool PassageCancelled(OperationCanceledException error) =>
            PassageReload && RuntimeRequest.Passage(request.RunId) == "interruption" &&
            passageStop.IsCancellationRequested && error.CancellationToken == passageStop;

        private void RecordPassageExit(Game game, CavalierClassGraph graph)
        {
            var row = party["interruption"];
            if ((bool?)row["unwound"] != true || (bool?)row["completed"] != false || (int?)row["frames"] != 1)
                throw new InvalidOperationException("The disposable mounted observation did not unwind on cancellation.");
            row["cancelled"] = true;
            row["after"] = PassageState(game, game.Player, graph, request.CavalierCold.Manual.Area);
        }

        // No command, save or cleanup while loading. The queue matters even before
        // IsLoadingInProcess becomes true. The launch handle is revocable every frame.
        private void PassageCustody(Game game, Player player)
        {
            var a = coldIsolation.Authority;
            var manual = request.CavalierCold.Manual;
            if (!PassageReload || !PlanHeld() || !partyPeaceHeld || !ReferenceEquals(game.Player, player) ||
                RuntimeRequest.OwnProducer(request.RunId) != request.CavalierCold.ProducerRunId ||
                manual.Area != RuntimeRequest.DungeonEntryHubArea || manual.GameId != player.GameId ||
                !coldIsolation.Ready || !coldIsolation.RuntimeAuthorityHeld || !saveAuthorization.IsExactPersistenceScope(a) ||
                !NativePersistenceIsolation.IsExactAuthority(a) || game.SaveManager.SavePath != a.Root ||
                NativePersistenceIsolation.ObservedStashFolder != Path.Combine(Path.GetDirectoryName(a.Root), "Areas") ||
                !a.MatchesLoadedIsolatedCampaignColdPlan(manual.FileName, manual.Sha256, manual.GameId) ||
                a.AdmittedNativeLoadRequests != 1 || a.AdmittedNativeWriteRequests != 0 || NativePersistenceIsolation.HasPendingWrites ||
                persistence.HasActiveSaveScope || persistence.HasSaveAdmissionFence || LoadingProcess.Instance == null || CavalierDialogShown())
                throw new InvalidOperationException("Lost read-only launch, world or isolation during the mounted observation.");
        }

        private JObject PassageState(Game game, Player player, CavalierClassGraph graph, string area)
        {
            PassageCustody(game, player);
            PartyCustody(game);
            var registry = relationship.World.Registry;
            var pair = registry.Owners.Single();
            var rider = pair.Rider;
            var mount = pair.Mount;
            var actors = PartyUnits(game, null);
            var agent = pair.Boundary.Runtime?.MovementAgent;
            if (SavesOutstanding(out _) != null || PassageQueued() || game.CurrentMode != GameModeType.Default ||
                player.IsInCombat || player.MainCharacter.Value.UniqueId != request.CavalierCold.MainId ||
                game.CurrentlyLoadedArea?.AssetGuidThreadSafe != area || persistence.AreaTransitionPending ||
                !PlanControlsSettled() || !registry.IsActiveOwner(pair, rider, mount) ||
                pair.Boundary.State != RelationshipState.Mounted || rider.Descriptor.Progression.GetClassLevel(graph.Class) != 15 ||
                !ReferenceEquals(rider.Descriptor.Pet, mount) || !ReferenceEquals(mount.Descriptor.Master.Value, rider) ||
                new[] { rider, mount }.Any(u => !u.IsInGame || u.IsInCombat || !PlanQuiet(u) || u.View == null ||
                    !u.View.gameObject.activeInHierarchy || actors.Count(other => ReferenceEquals(u, other)) != 1) ||
                agent == null || rider.View.GetComponents<RiderMovementAgent>().Length != 1 ||
                !ReferenceEquals(agent, rider.View.AgentOverride) || !agent.RiderOnSaddle() ||
                pair.Boundary.Runtime.ValidateMountedInvariants() != null)
                throw new InvalidOperationException("The sealed mounted pair did not settle in " + area);
            return new JObject {
                ["frame"] = Time.frameCount, ["gameSeconds"] = game.TimeController.GameTime.TotalSeconds,
                ["game"] = player.GameId, ["main"] = player.MainCharacter.Value.UniqueId, ["area"] = game.CurrentlyLoadedArea.AssetGuidThreadSafe,
                ["units"] = new JArray(OwnUnit(rider, true), OwnUnit(mount, true)), ["pairs"] = OwnPairs(),
                ["roster"] = new JArray(actors.Select(OwnId).ToArray()),
                ["riderView"] = rider.View.GetInstanceID(), ["mountView"] = mount.View.GetInstanceID(), ["agent"] = agent.GetInstanceID(),
                ["suspensions"] = persistence.AreaSuspensionCount, ["resumes"] = persistence.AreaResumeCount,
                ["failedPairs"] = persistence.FailedAreaPairCount, ["snapshots"] = persistence.SnapshotCount,
                ["loads"] = coldIsolation.Authority.AdmittedNativeLoadRequests, ["writes"] = coldIsolation.Authority.AdmittedNativeWriteRequests
            };
        }

        private IEnumerator ObservePassage(Game game, CavalierClassGraph graph)
        {
            var player = game.Player;
            var kind = RuntimeRequest.Passage(request.RunId);
            var source = request.CavalierCold;
            int pid;
            using (var process = Process.GetCurrentProcess()) pid = process.Id;
            var row = new JObject { ["producer"] = source.ProducerRunId, ["manual"] = source.Manual.Sha256, ["pid"] = pid, ["frames"] = 0 };
            party.Add(kind, row);
            row["before"] = PassageState(game, player, graph, source.Manual.Area);
            if (kind == "transfer")
            {
                var enter = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(PassageEntry);
                if (enter == null || enter.AssetGuidThreadSafe != PassageEntry || enter.Area == null ||
                    enter.Area.AssetGuidThreadSafe != PassageArea || enter.Area.IsCapital || enter.Area == game.CurrentlyLoadedArea ||
                    persistence.AreaSuspensionCount != 0 || persistence.AreaResumeCount != 0 || persistence.FailedAreaPairCount != 0)
                    throw new InvalidOperationException("The one declared hub transition is not available.");
                const AutoSaveMode mode = AutoSaveMode.None;
                row["entry"] = enter.AssetGuidThreadSafe;
                row["autoSave"] = mode.ToString();
                row["dispatches"] = 1;
                row["loadingFrames"] = row["stableFrames"] = 0;
                PassageCustody(game, player);
                game.LoadArea(enter, mode);
                do
                {
                    yield return null;
                    PassageCustody(game, player);
                    row["frames"] = (int)row["frames"] + 1;
                    if (IsLoadingProcessActive()) row["loadingFrames"] = (int)row["loadingFrames"] + 1;
                    var ready = !IsLoadingProcessActive() && !PassageQueued() && game.CurrentlyLoadedArea == enter.Area &&
                        game.CurrentMode == GameModeType.Default && !game.CutsceneLock && !game.IsPaused &&
                        !persistence.AreaTransitionPending && persistence.AreaResumeCount == 1 && PlanControlsSettled();
                    row["stableFrames"] = ready ? (int)row["stableFrames"] + 1 : 0;
                } while ((int)row["stableFrames"] < 30);
                row["after"] = PassageState(game, player, graph, PassageArea);
                yield break;
            }

            // Cancel the disposable session's running observation, never the game,
            // its native loading process, or a save. Only the exact cancellation of
            // this session is expected. All other exceptions go to the usual FAIL.
            var stop = kind == "interruption";
            if (!stop && kind != "recovery") throw new InvalidOperationException("No mounted session selected.");
            if (!stop) row["interruptedRun"] = request.RunId.Replace("-recover-", "-interrupt-");
            using (var cancellation = new CancellationTokenSource())
            {
                var pair = relationship.World.Registry.Owners.Single();
                var watch = WatchPassage(row, cancellation.Token, () =>
                    relationship.World.Registry.IsActiveOwner(pair, pair.Rider, pair.Mount) &&
                    pair.Boundary.State == RelationshipState.Mounted &&
                    pair.Boundary.Runtime?.MovementAgent?.RiderOnSaddle() == true && PlanControlsSettled());
                try
                {
                    while (watch.MoveNext())
                    {
                        yield return null;
                        PassageCustody(game, player);
                        PartyCustody(game);
                        if (stop)
                        {
                            passageStop = cancellation.Token;
                            cancellation.Cancel();
                        }
                    }
                }
                finally { (watch as IDisposable)?.Dispose(); }
            }
            if (stop) throw new InvalidOperationException("The selected interruption ran to completion.");
            row["after"] = PassageState(game, player, graph, source.Manual.Area);
        }

        private static IEnumerator WatchPassage(JObject evidence, CancellationToken token, Func<bool> mounted)
        {
            evidence["completed"] = false;
            evidence["cancelled"] = false;
            try
            {
                for (var i = 1; i <= 30; i++)
                {
                    if (!mounted()) throw new InvalidOperationException("The observed pair lost its saddle or ownership.");
                    evidence["frames"] = i;
                    yield return null;
                    token.ThrowIfCancellationRequested();
                }
                evidence["completed"] = true;
            }
            finally { evidence["unwound"] = true; }
        }
    }
}
