using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Loot;
using Kingmaker.Blueprints.Root;
using Kingmaker.DialogSystem;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Localization;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Interaction;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Barding, review R2, SHOP1: a saddler of the mod's own, tried in isolation. She is made by a step of a test plan and by nothing else: no ordinary game has her, her talk or her table,
    // and the plans that travel never save. She stands on a free spot near Irlene's place, beside the horses, in both squares; a talk and a table of her own follow her from the one to
    // the other. What is still to be proven before she may stand in a real campaign is in docs/missions/barding/SPRINT-04-COMMERCE.md.
    internal sealed partial class RuntimeAutomationHost
    {
        private const string SaddlerUnit = "687590347d14a9aa43ac6c64708cf46f", SaddlerTable = "c36fa72df29c0c7a33552d2be0cd03f4", SaddlerDialog = "ac28c9be28a239d0993aba4224b472e6", SaddlerCue = "9959f4ae67c8bc1b762e8feccfa47da3",
            SaddlerAnswers = "6fa154f81e1d9178e76f787fc9d96000", SaddlerGoods = "8da1915c582f0de927d7fd4e7431df9b", SaddlerBye = "75fe141a62a2e28efe99c25199d38095", SaddlerLast = "bffd7aeb1b889aa309d18701ca526b24";
        // A citizen of the game's own capital, whose figure she has.
        private const string SaddlerFigure = "d71ea2cd7707b68408cdf77169bcfe0f";

        // Copies of the smith's own person and talk, emptied and given new words: the game's own conversation, as native as his.
        private static T SaddlerCopy<T>(string from, string guid, string name) where T : BlueprintScriptableObject
        {
            var copy = UnityEngine.Object.Instantiate(PlanBlueprint<T>(from)); copy.name = name; copy.hideFlags = HideFlags.HideAndDontSave; copy.AssetGuid = guid; copy.ComponentsArray = new BlueprintComponent[0];
            var library = ResourcesLibrary.LibraryObject.BlueprintsByAssetId; if (library.ContainsKey(guid)) throw new InvalidOperationException("The identity " + guid + " is taken"); library.Add(guid, copy); saddlerMade.Add(copy);
            return copy;
        }

        // What she is made of, until the plan is over or something of it fails: then she, her talk, her table and her words are gone again.
        private static readonly List<BlueprintScriptableObject> saddlerMade = new List<BlueprintScriptableObject>();
        private static readonly Dictionary<string, string> saddlerWords = new Dictionary<string, string>(StringComparer.Ordinal);
        private static UnitEntityData[] SaddlerHere(Game game) => game?.State?.Units == null ? new UnitEntityData[0] : game.State.Units.Where(unit => unit.Blueprint != null && saddlerMade.Any(made => ReferenceEquals(made, unit.Blueprint))).ToArray();
        private static void SaddlerLeaves()
        {
            if (saddlerMade.Count == 0 && saddlerWords.Count == 0) return;
            var player = Game.Instance?.Player;
            try { foreach (var unit in SaddlerHere(Game.Instance)) unit.Destroy(); }
            finally
            {
                // What the campaign of the test keeps of her: her table among the merchants', and what was said.
                try { SaddlerForgotten(player); }
                finally { SaddlerBlueprintsGo(); }
            }
        }

        private static void SaddlerBlueprintsGo()
        {
            var library = ResourcesLibrary.LibraryObject.BlueprintsByAssetId; foreach (var made in saddlerMade) if (library.TryGetValue(made.AssetGuid, out var held) && ReferenceEquals(held, made)) library.Remove(made.AssetGuid);
            saddlerMade.Clear(); var words = LocalizationManager.CurrentPack?.Strings; if (words != null) foreach (var word in saddlerWords) if (words.TryGetValue(word.Key, out var held) && held == word.Value) words.Remove(word.Key);
            saddlerWords.Clear();
        }

        private static void SaddlerForgotten(Player player)
        {
            if (player == null) return;
            Func<object, bool> hers = blueprint => blueprint is BlueprintScriptableObject one && saddlerMade.Any(made => ReferenceEquals(made, one));
            const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            Func<object, string, object> of = (from, name) => from.GetType().GetField(name, fields)?.GetValue(from) ?? throw new MissingFieldException(from.GetType().FullName, name);
            if (player.SharedVendorTables != null)
            {
                var open = (System.Collections.IDictionary)of(player.SharedVendorTables, "m_Dictionary"); foreach (var key in open.Keys.Cast<object>().Where(hers).ToArray()) open.Remove(key);
                var kept = (System.Collections.IList)of(player.SharedVendorTables, "m_PersistentTables"); foreach (var row in kept.Cast<object>().Where(row => hers(of(row, "Table"))).ToArray()) kept.Remove(row);
            }
            var said = player.Dialog; if (said == null) return;
            said.SelectedAnswers.RemoveWhere(one => hers(one)); said.ShownAnswerLists.RemoveWhere(one => hers(one)); said.ShownCues.RemoveWhere(one => hers(one)); said.ShownDialogs.RemoveWhere(one => hers(one));
            foreach (var one in said.AnswerChecks.Keys.Where(one => hers(one)).ToArray()) said.AnswerChecks.Remove(one);
        }

        // Words of somebody else under one of her names stop the plan; they are never written over.
        private static LocalizedString SaddlerText(string key, string text)
        {
            var name = "KMC.Prototype.Saddler." + key; if (LocalizationManager.CurrentPack.Strings.ContainsKey(name)) throw new InvalidOperationException("The text " + name + " is taken");
            LocalizationManager.CurrentPack.Strings.Add(name, text); saddlerWords.Add(name, text); return CavalierClassService.NewText(name);
        }

        private static BlueprintUnit SaddlerPerson()
        {
            // Hers, made earlier in this plan, and nobody else's under that identity.
            if (ResourcesLibrary.LibraryObject.BlueprintsByAssetId.TryGetValue(SaddlerUnit, out var made) && saddlerMade.Any(one => ReferenceEquals(one, made))) return (BlueprintUnit)made;
            try { return SaddlerMake(); } catch { SaddlerLeaves(); throw; }
        }

        private static BlueprintUnit SaddlerMake()
        {
            var table = SaddlerCopy<BlueprintSharedVendorTable>(SquareTable, SaddlerTable, "KMC_PrototypeSaddlerTable");
            var graph = BardingBlueprints.Retained.Last();
            table.ComponentsArray = BardingStock.Rows.Where(row => row.Table == SquareTable).Select(row => BardingMerchants.Row(graph.Items[row.Suit], row.Count, name => { var pack = ScriptableObject.CreateInstance<LootItemsPackFixed>(); pack.name = name; return pack; })).ToArray();
            var dialog = SaddlerCopy<BlueprintDialog>(SquareDialog, SaddlerDialog, "KMC_PrototypeSaddlerDialog"); var cue = SaddlerCopy<BlueprintCue>("f02173ec2bffc7d4a870be007a819388", SaddlerCue, "KMC_PrototypeSaddlerCue");
            var answers = SaddlerCopy<BlueprintAnswersList>("3a3e86f1fcc05d942b9d70dd44acc364", SaddlerAnswers, "KMC_PrototypeSaddlerAnswers"); var goods = SaddlerCopy<BlueprintAnswer>(SquareGoods, SaddlerGoods, "KMC_PrototypeSaddlerGoods");
            var bye = SaddlerCopy<BlueprintAnswer>(SquareGoods, SaddlerBye, "KMC_PrototypeSaddlerBye"); var last = SaddlerCopy<BlueprintCue>("1ee0a3b7fbb8c434c8e7c98e43849db0", SaddlerLast, "KMC_PrototypeSaddlerLast");
            cue.Text = SaddlerText("Cue", "{n}A woman with a saddle over one arm looks up from the strap she is mending.{/n} \"Mara Venn, saddler. If it walks on four legs and goes to war with you, I can dress it for that.\"");
            goods.Text = SaddlerText("Goods", "\"Show me your barding.\""); bye.Text = SaddlerText("Bye", "\"Another time.\""); last.Text = SaddlerText("Last", "\"Mind the girth, and bring the animal if you are not sure.\"");
            // The smith's line before his trade begins it when it is over, with whoever the talk is with; hers is a copy of it.
            dialog.FirstCue.Cues.Clear(); dialog.FirstCue.Cues.Add(cue); cue.Answers.Clear(); cue.Answers.Add(answers); cue.Continue.Cues.Clear(); answers.Answers.Clear(); answers.Answers.Add(goods); answers.Answers.Add(bye);
            goods.NextCue.Cues.Clear(); goods.NextCue.Cues.Add(last); bye.NextCue.Cues.Clear();
            var person = SaddlerCopy<BlueprintUnit>(SquareSmith, SaddlerUnit, "KMC_PrototypeSaddler"); var figure = PlanBlueprint<BlueprintUnit>(SaddlerFigure); var smith = PlanBlueprint<BlueprintUnit>(SquareSmith);
            person.Prefab = figure.Prefab; person.Gender = figure.Gender; person.Race = figure.Race; person.Body = figure.Body; person.Visual = figure.Visual;
            person.LocalizedName = ScriptableObject.CreateInstance<SharedStringAsset>(); person.LocalizedName.String = SaddlerText("Name", "Mara Venn");
            var click = UnityEngine.Object.Instantiate(smith.GetComponent<DialogOnClick>()); click.name = "$KMC_PrototypeSaddlerTalk"; click.Dialog = dialog;
            var sells = ScriptableObject.CreateInstance<AddSharedVendor>(); sells.name = "$KMC_PrototypeSaddlerTable"; sells.m_Table = table;
            person.ComponentsArray = new BlueprintComponent[] { click, sells };
            return person;
        }

        // She comes to this square, once: to the free spot the last look at the square found nearest to a horse.
        private IEnumerator PlanSaddler(Game game, JObject result)
        {
            if (game.State.Units.Any(unit => SquareStands(unit) && unit.Blueprint.AssetGuid == SaddlerUnit)) throw new InvalidOperationException("The saddler is here already");
            var spot = ((JArray)planSquare?["spots"])?.Where(row => row["horse"].Type != JTokenType.Null).OrderBy(row => (double)row["horse"]).FirstOrDefault(); if (spot == null || (string)planSquare["area"] != game.CurrentlyLoadedArea.AssetGuid) throw new InvalidOperationException("No free spot near a horse is known here");
            var at = new Vector3((float)spot["at"][0], (float)spot["at"][1], (float)spot["at"][2]); var look = game.Player.MainCharacter.Value.Position - at; look.y = 0f;
            var saddler = game.EntityCreator.SpawnUnit(SaddlerPerson(), at, Quaternion.LookRotation(look), game.State.LoadedAreaState.MainState);
            yield return PlanFrames(60);
            result["spot"] = spot; result["saddler"] = SquareUnit(saddler, game.Player.MainCharacter.Value.Position);
            result["ownTable"] = ReferenceEquals(saddler.VendorInventory, game.Player.SharedVendorTables.GetTable(PlanBlueprint<BlueprintSharedVendorTable>(SaddlerTable)));
            result["count"] = game.State.Units.Count(unit => SquareStands(unit) && unit.Blueprint.AssetGuid == SaddlerUnit);
        }
    }
}
