using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.Kingdom;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View;
using Kingmaker.View.Spawners;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Barding, Sprints 04 and 05: a plan that goes to an area of the campaign. The step "travel" takes the game's own test start of that area (an area preset: its
    // flags, quests and, for the capital, a founded kingdom), loads the area by the game's own call without an autosave, and later goes home the same way. It says what
    // stands in an area and how a player gets at it; it is no played campaign and proves no transition of one. Nothing of it is saved.
    internal sealed partial class RuntimeAutomationHost
    {
        // The seller the suits go to, the two beside him in question, the woman with the shady deals and the capital's horses.
        private const string SquareSmith = "478862ab88b8ef24385cb386c1644dc2", SquareTrader = "e0449cfcf8ad6084ebfc161fb73e9a27", SquareIrlene = "adab3d4364a77e449a7762b0f11d2016";
        private static readonly string[] SquareHorses = { "73686f802c2cc6e4eb2c86803c050f21", "8b1f20f2fcaa0b0438b77fddba037c99", "9e9e75c484e68734487e609714565202" };

        private IEnumerator PlanTravel(Game game, JObject step, JObject result)
        {
            var preset = step["preset"] == null ? null : PlanBlueprint<BlueprintAreaPreset>(step["preset"]);
            var enter = preset != null ? preset.EnterPoint : PlanBlueprint<BlueprintAreaEnterPoint>(step["enter"]);
            if (enter?.Area == null || !PlanPeace(game) || !PlanIdle() || PlanMountedRider() != null || game.CurrentMode != GameModeType.Default || game.CutsceneLock)
                throw new InvalidOperationException("The party cannot travel now");
            result["injected"] = true;
            result["from"] = game.CurrentlyLoadedArea.AssetGuid; result["to"] = enter.Area.AssetGuid; result["autoSave"] = AutoSaveMode.None.ToString();
            fixtureAdmission.Depart(enter.Area.AssetGuid);
            preset?.SetupState();
            game.LoadArea(enter, AutoSaveMode.None);
            var quiet = 0; var since = elapsedSeconds;
            yield return PlanWait(() =>
            {
                quiet = !IsLoadingProcessActive() && ReferenceEquals(game.CurrentlyLoadedArea, enter.Area) && game.CurrentMode == GameModeType.Default && !game.CutsceneLock ? quiet + 1 : 0;
                return quiet >= 60;
            }, 150, "the settled arrival");
            fixtureAdmission.Arrive();
            planHome = null;
            result["seconds"] = Math.Round(elapsedSeconds - since, 1); result["area"] = game.CurrentlyLoadedArea.AssetGuid;
            result["loads"] = coldIsolation.Authority.AdmittedNativeLoadRequests; result["writes"] = coldIsolation.Authority.AdmittedNativeWriteRequests;
        }

        private static JObject SquareUnit(UnitEntityData unit, Vector3 from) => new JObject
        {
            ["id"] = unit.UniqueId, ["name"] = unit.CharacterName, ["blueprint"] = unit.Blueprint.AssetGuid, ["at"] = StrikeXYZ(unit.Position), ["conscious"] = unit.Descriptor.State.IsConscious,
            ["hostile"] = unit.IsPlayersEnemy, ["dialog"] = unit.View != null && unit.SelectClickInteraction(Game.Instance.Player.MainCharacter.Value) != null, ["joined"] = PlanJoined(from, unit.Position),
            ["distance"] = Math.Round(BannerDistance(from, unit.Position), 2)
        };

        private static bool SquareStands(UnitEntityData unit) => unit != null && unit.IsInState && unit.IsInGame && !unit.Destroyed;

        // Who of the sellers and horses stands here, what a seller sells from, and where near Irlene's place somebody else could stand.
        private JObject planSquare;
        private IEnumerator PlanSquare(Game game, JObject step, JObject result)
        {
            if (!PlanPeace(game) || !fixtureAdmission.Away) throw new InvalidOperationException("There is no square to look at");
            result["injected"] = true;
            if (step["at"] != null) { yield return PlanSquareWalk(game, (string)step["at"], planSquare, result); yield break; }
            var player = game.Player.MainCharacter.Value; var place = UnityEngine.Object.FindObjectsOfType<UnitSpawner>().Where(spawner => spawner.Blueprint?.AssetGuid == SquareIrlene).ToArray();
            // Her own spawner, as the game calls it once her shop is built. She is not made otherwise.
            if ((bool?)step["irlene"] == true) { if (place.Length != 1 || place[0].ForceSpawn() == null) throw new InvalidOperationException("Irlene has no place of her own here"); yield return PlanFrames(30); }
            var units = game.State.Units.Where(SquareStands).ToArray(); var from = player.Position;
            Func<string, JArray> of = guid => new JArray(units.Where(unit => unit.Blueprint.AssetGuid == guid).Select(unit => (object)SquareUnit(unit, from)).ToArray());
            var square = new JObject
            {
                ["area"] = game.CurrentlyLoadedArea.AssetGuid, ["capital"] = game.CurrentlyLoadedArea.IsCapital, ["kingdom"] = KingdomState.Instance != null, ["player"] = StrikeXYZ(from),
                ["group"] = new JArray(Kingmaker.UI.Common.UIUtility.GetGroup(game.CurrentlyLoadedArea.IsCapital, true).Select(unit => (object)unit.UniqueId).ToArray()),
                ["smith"] = of(SquareSmith), ["trader"] = of(SquareTrader), ["irlene"] = of(SquareIrlene), ["place"] = new JArray(place.Select(spawner => (object)StrikeXYZ(spawner.transform.position)).ToArray())
            };
            result["square"] = square; planSquare = square;
            var horses = units.Where(unit => SquareHorses.Contains(unit.Blueprint.AssetGuid)).ToArray();
            square["horses"] = new JArray(horses.Select(unit => (object)StrikeXYZ(unit.Position)).ToArray());
            var smith = units.FirstOrDefault(unit => unit.Blueprint.AssetGuid == SquareSmith);
            square["smithTable"] = smith?.VendorInventory != null && ReferenceEquals(smith.VendorInventory, game.Player.SharedVendorTables.GetTable(PlanBlueprint<BlueprintSharedVendorTable>("7de959347266092448d8a72089ef9778")));
            if (place.Length != 1) yield break;
            var centre = place[0].transform.position; var spots = new JArray(); square["spots"] = spots; var tried = 0;
            // On the walking surface and joined to the player's, a metre of free ground all round, and nobody within a metre and a half, Irlene's place included.
            foreach (var point in from ring in Enumerable.Range(4, 13) from turn in Enumerable.Range(0, 24) select centre + Quaternion.Euler(0f, turn * 15f, 0f) * Vector3.forward * (ring * .5f))
            {
                tried++;
                var ground = PlanOnSurface(point);
                if (Math.Abs(ground.y - centre.y) > 1f || !PlanJoined(from, ground)) continue;
                var near = units.Select(unit => BannerDistance(unit.Position, ground)).Concat(new[] { BannerDistance(centre, ground) }).Min();
                if (near < 1.5f || Enumerable.Range(0, 8).Any(turn => Blocked(ground, ground + Quaternion.Euler(0f, turn * 45f, 0f) * Vector3.forward))) continue;
                var row = new JObject { ["at"] = StrikeXYZ(ground), ["irlene"] = Math.Round(BannerDistance(centre, ground), 2), ["nearest"] = Math.Round(near, 2), ["horse"] = horses.Length == 0 ? (double?)null : Math.Round(horses.Min(unit => BannerDistance(unit.Position, ground)), 2) };
                spots.Add(row); if (spots.Count == 8) break;
            }
            square["tried"] = tried;
        }

        private static bool Blocked(Vector3 from, Vector3 to) => BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(from, to), to) > .05f;

        // The player's character walks there by one ordinary ground order: to the first free spot near Irlene, or to an arm's length from the smith.
        private IEnumerator PlanSquareWalk(Game game, string to, JObject square, JObject result)
        {
            var player = game.Player.MainCharacter.Value; Vector3 goal;
            if (to == "spot")
            {
                var at = square?["spots"]?.FirstOrDefault()?["at"]; if (at == null) throw new InvalidOperationException("No free spot was found to walk to");
                goal = new Vector3((float)at[0], (float)at[1], (float)at[2]);
            }
            else
            {
                var smith = game.State.Units.First(unit => SquareStands(unit) && unit.Blueprint.AssetGuid == SquareSmith);
                goal = Enumerable.Range(0, 24).Select(turn => PlanOnSurface(smith.Position + Quaternion.Euler(0f, turn * 15f, 0f) * Vector3.forward * 1.8f))
                    .Where(point => PlanJoined(player.Position, point) && !Blocked(point, smith.Position + (point - smith.Position) * .6f)).OrderBy(point => BannerDistance(point, player.Position)).First();
            }
            var begun = elapsedSeconds; result["start"] = StrikeXYZ(player.Position); result["goal"] = StrikeXYZ(goal);
            var walk = new UnitMoveTo(goal, .3f) { CreatedByPlayer = true };
            player.Commands.Run(walk);
            yield return PlanWait(() => walk.IsFinished && player.Commands.Empty, 90, "the walk across the square");
            yield return PlanFrames(10);
            result["result"] = walk.Result.ToString(); result["end"] = StrikeXYZ(player.Position); result["left"] = Math.Round(BannerDistance(player.Position, goal), 2); result["seconds"] = Math.Round(elapsedSeconds - begun, 1);
            var shots = new JArray(); result["shots"] = shots;
            using (var overlay = MovementScreenshotCaptureCoordinator.AcquireClosedUmmLease()) { yield return PlanFrames(60); yield return PlanWindowShot(overlay, shots, to + "-" + Time.frameCount, "barding"); }
        }
    }
}
