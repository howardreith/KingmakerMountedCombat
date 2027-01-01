using System;
using System.Collections;
using System.Collections.Generic;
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
            // The saddler of a test stays in no place that is written away.
            if (SaddlerHere(game).Length != 0) { foreach (var unit in SaddlerHere(game)) unit.Destroy(); yield return PlanWait(() => SaddlerHere(game).Length == 0, 5, "the saddler to be gone"); }
            fixtureAdmission.Depart(enter.Area.AssetGuid);
            if (preset != null) PlanPreset(game, preset, result);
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

        // The game's own start of the area, without the one thing in it that is done by the game's own call for good: to complete or fail a task pays out, starts events of the kingdom and can unlock an
        // achievement. Of those tasks only the state is written, as PlanSquareWon does.
        private static readonly System.Reflection.FieldInfo TaskState = typeof(Kingmaker.AreaLogic.QuestSystem.QuestObjective).GetField("m_State", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        // A task of a quest nobody has begun: the quest comes into the book as the game puts it there, not begun and without a word to anybody.
        private static readonly System.Reflection.MethodInfo TaskPlace = typeof(Kingmaker.AreaLogic.QuestSystem.QuestBook).GetMethod("EnsureObjective", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private static void PlanPreset(Game game, BlueprintAreaPreset preset, JObject result)
        {
            if (TaskState?.FieldType != typeof(Kingmaker.AreaLogic.QuestSystem.QuestObjectiveState) || TaskPlace?.MetadataToken != 0x06009D04) throw new InvalidOperationException("The game's quests changed");
            var done = preset.FinishedQuests; var failed = preset.FailedQuests; var none = new List<Kingmaker.Blueprints.Quests.BlueprintQuestObjective>();
            try { preset.FinishedQuests = none; preset.FailedQuests = none; preset.SetupState(); } finally { preset.FinishedQuests = done; preset.FailedQuests = failed; }
            var written = new JArray(); result["tasks"] = written;
            foreach (var row in (done ?? none).Select(task => new { Task = task, State = Kingmaker.AreaLogic.QuestSystem.QuestObjectiveState.Completed }).Concat((failed ?? none).Select(task => new { Task = task, State = Kingmaker.AreaLogic.QuestSystem.QuestObjectiveState.Failed })).Where(row => row.Task != null))
            {
                var kept = (Kingmaker.AreaLogic.QuestSystem.QuestObjective)TaskPlace.Invoke(game.Player.QuestBook, new object[] { row.Task }); if (kept == null) throw new InvalidOperationException("The task " + row.Task.name + " cannot be marked");
                TaskState.SetValue(kept, row.State); written.Add(row.Task.AssetGuid + " " + row.State);
            }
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
            if (step["chapter"] != null) { yield return PlanSquareChapter(game, (int)step["chapter"], result); yield break; }
            if (step["won"] != null) { yield return PlanSquareWon(game, result); yield break; }
            if (step["saddler"] != null) { yield return PlanSaddler(game, result); yield break; }
            if (step["trade"] != null) { yield return PlanSquareTrade(game, step, result); yield break; }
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

        // ---- the smith's own shop

        private const string SquareTable = "7de959347266092448d8a72089ef9778", SquareDialog = "4a5fb1e37cf69544f8cdd6ae50a2972a", SquareGoods = "1c760babdd28243458c77828e70b1f2d";
        // Whose talk a visit has: the smith's, or that of the saddler who exists in a test plan alone.
        private bool squareTalk; private string squareDialog = SquareDialog, squareGoods = SquareGoods;
        // The seller's own talk, while a step of the plan has it, and no message box over it.
        private bool SquareTalks() => squareTalk && Game.Instance.IsModeActive(GameModeType.Dialog) && Game.Instance.DialogController.Dialog?.AssetGuid == squareDialog && !Kingmaker.UI.DialogMessageBox.Instance.IsShown;

        // A chapter begins, as far as the merchants ask: the first task of its quest is given by the game's own quest book. Nothing else of the chapter happens.
        private IEnumerator PlanSquareChapter(Game game, int chapter, JObject result)
        {
            var quest = PlanBlueprint<Kingmaker.Blueprints.Quests.BlueprintQuest>(chapter == 3 ? "d17bf30b5c2e33544be4524d3b43c4ff" : chapter == 4 ? "d0b158c96db81964f91208edc540cd6b" : SquareWar); var book = game.Player.QuestBook;
            result["was"] = book.GetQuestState(quest).ToString();
            book.GiveObjective(PlanBlueprint<Kingmaker.Blueprints.Quests.BlueprintQuestObjective>(chapter == 3 ? "c605889e22787cf4da67c4837f10d420" : chapter == 4 ? "cbd73e7f08af4fa4fa507a6f2172a299" : "7a4d340cf8b60b047afb963d0634fec0"));
            result["is"] = book.GetQuestState(quest).ToString();
            var since = elapsedSeconds; yield return PlanWait(() => elapsedSeconds - since > 3f, 10, "the merchants' next look");
        }

        // Irovetti has fallen, as far as the merchants ask: the task "Fight Irovetti in the palace" stands in the quest book as done. Only its state is written, and nobody is told: done by the
        // game's own call it would end the kingdom's events and unlock an achievement on the account of whoever owns this computer. So this proves the merchants' condition and not the way to the victory.
        private const string SquareWar = "a78ca15e92890294081d042743e8b34a";
        private IEnumerator PlanSquareWon(Game game, JObject result)
        {
            var task = PlanBlueprint<Kingmaker.Blueprints.Quests.BlueprintQuestObjective>("d9f498d3d6a34c446ae5676f4bb4afa9"); var book = game.Player.QuestBook; var kept = book.GetObjective(task);
            var state = typeof(Kingmaker.AreaLogic.QuestSystem.QuestObjective).GetField("m_State", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (kept == null || state == null || kept.State != Kingmaker.AreaLogic.QuestSystem.QuestObjectiveState.None) throw new InvalidOperationException("The palace task cannot be marked");
            result["was"] = kept.State.ToString(); state.SetValue(kept, Kingmaker.AreaLogic.QuestSystem.QuestObjectiveState.Completed); result["is"] = book.GetObjectiveState(task).ToString();
            result["quest"] = book.GetQuestState(PlanBlueprint<Kingmaker.Blueprints.Quests.BlueprintQuest>(SquareWar)).ToString();
            var since = elapsedSeconds; yield return PlanWait(() => elapsedSeconds - since > 3f, 10, "the merchants' next look");
        }

        // The player walks up to the smith, or to the saddler, by a click, asks for the goods in the seller's own talk, and buys, sells or looks there.
        private IEnumerator PlanSquareTrade(Game game, JObject step, JObject result)
        {
            var act = (string)step["trade"]; var suit = step["item"] == null ? null : PlanBlueprint<Kingmaker.Blueprints.Items.Armors.BlueprintItemArmor>(step["item"]); var player = game.Player.MainCharacter.Value;
            var hers = (string)step["seller"] == "saddler"; var smith = game.State.Units.Single(unit => SquareStands(unit) && unit.Blueprint.AssetGuid == (hers ? SaddlerUnit : SquareSmith));
            planTable = hers ? SaddlerTable : SquareTable; squareDialog = hers ? SaddlerDialog : SquareDialog; squareGoods = hers ? SaddlerGoods : SquareGoods;
            try
            {
                if (act == "buy" && game.Player.Money < suit.Cost) game.Player.GainMoney(suit.Cost - game.Player.Money);
                result["act"] = act; result["before"] = BardingLook(game, player, suit);
                yield return PlanBardingTrade(game, act != "sell", act == "shelf" ? null : suit, (string)step["id"], result, smith);
                result["after"] = BardingLook(game, player, suit);
                // What this campaign's save says that he, and anybody else, has had of the mod.
                result["received"] = new JArray(Integration.BardingMerchantMemory.Record(game.Player.SharedVendorTables).OrderBy(line => line, StringComparer.Ordinal).ToArray());
            }
            finally { planTable = BardingTable; squareDialog = SquareDialog; squareGoods = SquareGoods; squareTalk = false; }
        }

        private static Kingmaker.UI.Dialog.TempOptionUI SquareAnswer(string guid) => UnityEngine.Object.FindObjectsOfType<Kingmaker.UI.Dialog.TempOptionUI>()
            .SingleOrDefault(row => row.isActiveAndEnabled && (BardingMember(row, "m_Answer") as Kingmaker.DialogSystem.Blueprints.BlueprintAnswer)?.AssetGuid == guid);

        private IEnumerator PlanSquareTalk(Game game, UnitEntityData smith, JObject result)
        {
            var player = game.Player.MainCharacter.Value; var talk = new JObject(); result["talk"] = talk; Kingmaker.UI.Dialog.TempOptionUI goods = null;
            Kingmaker.UI.Selection.SelectionManager.Instance.SelectUnit(player.View, true, true, false); yield return PlanFrames(5);
            talk["from"] = Math.Round(BannerDistance(player.Position, smith.Position), 2);
            squareTalk = true;
            talk["clicked"] = new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(smith.View.gameObject, smith.Position, 0);
            var orders = new HashSet<UnitCommand>();
            yield return PlanWait(() =>
            {
                foreach (var order in player.Commands.Raw.OfType<UnitInteractWithUnit>()) orders.Add(order);
                return SquareTalks() && (goods = SquareAnswer(squareGoods)) != null;
            }, 90, "the smith's talk");
            yield return PlanFrames(60);
            talk["orders"] = orders.Count; talk["near"] = Math.Round(BannerDistance(player.Position, smith.Position), 2); talk["dialog"] = game.DialogController.Dialog.AssetGuid; talk["speaker"] = game.DialogController.FirstSpeaker?.UniqueId; talk["smith"] = smith.UniqueId;
            goods = SquareAnswer(squareGoods); talk["goods"] = BardingTop(goods);
            if ((bool?)talk["goods"]["reached"] != true) throw new InvalidOperationException("The smith's answer is covered");
            goods.OnClick();
            // He agrees, and only when that line is clicked away, by the talk's own one button, does the talk end and his trade begin.
            Kingmaker.UI.Dialog.DialogueSystemButton end = null;
            yield return PlanFrames(30);
            yield return PlanWait(() => SquareTalks() && (end = UnityEngine.Object.FindObjectsOfType<Kingmaker.UI.Dialog.DialogueSystemButton>().SingleOrDefault(item => item.isActiveAndEnabled)) != null, 15, "the smith's last line");
            yield return PlanFrames(30);
            talk["cue"] = game.DialogController.CurrentCue?.AssetGuid; talk["end"] = BardingTop(end);
            if ((bool?)talk["end"]["reached"] != true) throw new InvalidOperationException("The way out of the talk is covered");
            end.OnClick();
        }

        // The talk ended before the trade began, so that nothing of it is left when the window is closed.
        private IEnumerator PlanSquareLeave(Game game)
        {
            yield return PlanWait(() => game.CurrentMode == GameModeType.Default && !CavalierDialogShown(), 15, "the end of the visit");
            squareTalk = false;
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
