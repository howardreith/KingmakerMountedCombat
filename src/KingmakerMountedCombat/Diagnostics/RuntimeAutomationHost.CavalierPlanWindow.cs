using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // The step "window" of a native plan: the game's own level-up window as a player sees it when he takes his first level of Cavalier. It opens for
    // a hire of another class, the rows and the window's own buttons are clicked, the list of animals is scrolled to its last row and the pointer
    // rests on the two dogs. Pictures of the whole screen are kept. The level is given up again: nothing is chosen for good.
    internal sealed partial class RuntimeAutomationHost
    {
        private const BindingFlags WindowMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private IEnumerator PlanWindow(Game game, CavalierClassGraph graph, JObject step, UnitEntityData actor, JObject result)
        {
            result["injected"] = true;   // the experience for the level
            if (!PlanPeace(game) || PlanMounted(actor)) throw new InvalidOperationException("The window needs an unmounted owner out of combat");
            var publication = new JObject(); result["publication"] = publication;
            yield return PlanPublished(game, graph, publication, PlanFlatten(PlanWindowPages(game, graph, step, actor, result), PlanLive));
            RequireRestoredPublication(publication);
        }

        private IEnumerator PlanWindowPages(Game game, CavalierClassGraph graph, JObject step, UnitEntityData actor, JObject result)
        {
            var window = game.UI.CharacterBuildController; var progression = actor.Descriptor.Progression; var next = progression.CharacterLevel + 1;
            var order = graph.Orders[(CavalierOrder)Enum.Parse(typeof(CavalierOrder), (string)step["order"])];
            fixtureAdmission.AssertPlanSingle(actor);
            var due = BlueprintRoot.Instance.Progression.XPTable.GetBonus(next);
            if (progression.GetClassLevel(graph.Class) != 0 || actor.Descriptor.Pet != null || window.LevelUpController != null || window.HideInterface || CavalierPublicSteps.Settling(window) || PublicWindowShown(window))
                throw new InvalidOperationException("The level-up window is busy or hidden, or its owner has a companion");
            if (due > progression.Experience) progression.GainExperience(due - progression.Experience, false);
            result["class"] = progression.Classes.Single().CharacterClass.AssetGuid; result["level"] = progression.CharacterLevel;
            var shots = new JArray(); result["shots"] = shots;
            var overlay = MovementScreenshotCaptureCoordinator.AcquireClosedUmmLease();
            try
            {
                PlanLive();
                EventBus.RaiseEvent<ILevelUpInitiateUIHandler>(handler => handler.HandleLevelUpStart(actor.Descriptor, null, null, LevelUpState.CharBuildMode.LevelUp));
                var session = window.LevelUpController;
                if (session == null || !ReferenceEquals(window.Unit, actor.Descriptor) || !ReferenceEquals(session.Unit, actor.Descriptor)) throw new InvalidOperationException("The game opened no level-up window for this hire");
                // From here the window is this step's own until it is closed: an early end closes it, and never one that took its place (ReleaseBuilder).
                HoldBuilder(window, session, actor.Descriptor);
                if (session.State.NextLevel != next) throw new InvalidOperationException("The game opened level " + session.State.NextLevel + ", not " + next);
                Func<bool> ours = () => HoldsBuilder() && PublicWindowShown(window) && !CavalierPublicSteps.Settling(window);
                // Asked right before every click and every turn of the wheel.
                Action require = () => { PlanLive(); if (!ours() || BuilderBusy() || game.Player.IsInCombat) throw new InvalidOperationException("The level-up window is no longer this step's own"); };
                result["window"] = CavalierPublicSteps.WindowState(window);
                yield return PlanWait(() => { result["window"] = CavalierPublicSteps.WindowState(window); return ours() && CavalierPublicSteps.Rows(window).Length != 0; }, 20, "the class page of the level-up window");
                yield return PlanFrames(10);
                require(); CavalierPublicSteps.Click(CavalierPublicSteps.Rows(window).Single(row => ReferenceEquals(row.CharacterClass, graph.Class)));
                yield return PlanWait(() => ours() && ReferenceEquals(session.State.SelectedClass, graph.Class), 10, "the chosen class");

                yield return PlanWindowPage(window, ours, require, graph.OrderSelection, result, "orderPages");
                result["orders"] = new JArray(WindowRows(window, graph.OrderSelection).Select(row => (object)row.Feature.Feature.name).ToArray());
                require(); CavalierPublicSteps.Click(WindowRows(window, graph.OrderSelection).Single(row => ReferenceEquals(row.Feature.Feature, order)));
                yield return PlanWait(() => ours() && session.State.Selections.Any(state => ReferenceEquals(state.Selection, graph.BondSelection)), 10, "the choice of a mount");

                yield return PlanWindowPage(window, ours, require, graph.BondSelection, result, "mountPages");
                yield return PlanFrames(30);
                var layer = WindowLayer(window, graph.BondSelection); var scroll = WindowScroll(layer);
                result["title"] = WindowText(typeof(CharBFeatureSelector).GetField("Label").GetValue(layer.m_Selector));
                result["top"] = WindowList(window, graph, scroll);
                yield return PlanWindowShot(overlay, shots, "top");
                // The wheel over the list, one notch after the other, until the last row stands whole in the list.
                var notches = 0;
                while (notches < 60 && !(bool)((JObject)WindowList(window, graph, scroll).Last)["inside"])
                {
                    require(); WindowPointer(scroll, "OnScroll", data => data.GetType().GetProperty("scrollDelta").SetValue(data, new Vector2(0f, -1f), null)); notches++;
                    yield return PlanFrames(3);
                }
                yield return PlanFrames(30);
                result["notches"] = notches; result["end"] = WindowList(window, graph, scroll);
                yield return PlanWindowShot(overlay, shots, "end");

                // The pointer rests on a row until the game shows what it says about it.
                var described = new JObject(); result["described"] = described;
                foreach (var key in new[] { "Dog", "RidingDog" })
                {
                    var row = WindowRows(window, graph.BondSelection).Single(item => ReferenceEquals(item.Feature.Feature, PlanMountGrant(graph, key)));
                    var tip = row.GetComponents<Component>().Single(item => item.GetType().Name == "TooltipTrigger");
                    require(); WindowPointer(tip, "OnPointerEnter", null);
                    // The live controller is the game's DescriptionController: an inherited private field is found on the class that declares it only.
                    var controller = game.UI.TooltipsController; var declared = typeof(Kingmaker.UI.Tooltip.TooltipsController); var shown = declared.GetField("m_IsShowed", WindowMembers); var last = declared.GetField("LastTooltipData");
                    if (shown == null || last == null) throw new MissingFieldException("The game's description controller has other fields");
                    var data = tip.GetType().GetProperty("Data").GetValue(tip, null);
                    var seen = new JObject { ["name"] = WindowText(typeof(CharBuildSelectorItem).GetField("m_ItemName", WindowMembers).GetValue(row)), ["feature"] = row.Feature.Feature.AssetGuid, ["text"] = row.Feature.Feature.Description, ["asked"] = data != null };
                    described[key] = seen;
                    var from = elapsedSeconds;
                    while (elapsedSeconds - from < 6 && !(data != null && (bool)shown.GetValue(controller) && ReferenceEquals(last.GetValue(controller), data))) yield return PlanFrames(5);
                    yield return PlanFrames(40);
                    seen["shown"] = data != null && (bool)shown.GetValue(controller) && ReferenceEquals(last.GetValue(controller), data);
                    seen["words"] = WindowWords(controller.TooltipConstructor);
                    yield return PlanWindowShot(overlay, shots, key == "Dog" ? "dog" : "riding-dog");
                    require(); WindowPointer(tip, "OnPointerExit", null);
                    yield return PlanFrames(20);
                }
                if (!ours()) throw new InvalidOperationException("The window changed while it was read");
            }
            finally
            {
                // If it cannot be closed now, the plan's end asks again and settles nothing before it is closed (SettlePlan).
                try { ReleaseBuilder(); }
                finally { overlay.Dispose(); }
            }
            yield return PlanWait(() => ReleaseBuilder() && window.LevelUpController == null && !PublicWindowShown(window), 10, "the closed window");
            yield return PlanFrames(10);
            result["after"] = new JObject { ["level"] = progression.CharacterLevel, ["cavalier"] = progression.GetClassLevel(graph.Class), ["companion"] = actor.Descriptor.Pet != null, ["pending"] = CavalierLevelSessions.Pending() };
        }

        // Goes on by the window's own button until the page with this choice is open, spending the skill points on the way, and opens the choice there.
        private IEnumerator PlanWindowPage(CharacterBuildController window, Func<bool> ours, Action require, BlueprintFeature selection, JObject result, string into)
        {
            var pages = new JArray(); result[into] = pages;
            for (var turn = 0; turn < 8; turn++)
            {
                var page = WindowPage(window, selection); pages.Add(window.CurrentPhase + (page != null && window.CurrentPhase == page.Phase ? ": here" : ""));
                if (page != null && window.CurrentPhase == page.Phase) break;
                // On the last page the same button completes the level: never there.
                require();
                if (window.CurrentPhase == CharBPhase.Type.Total || window.CurrentPhase == CharBPhase.Type.TotalInChargen) throw new InvalidOperationException("The window came to its last page before " + selection.name);
                if (window.CurrentPhase == CharBPhase.Type.Skills)
                    foreach (var skill in StatTypeHelper.Skills) for (var i = 0; i < 40 && window.LevelUpController.State.SkillPointsRemaining > 0; i++)
                    {
                        var before = window.LevelUpController.State.SkillPointsRemaining; window.SpendSkillPoint(skill, true);
                        if (window.LevelUpController.State.SkillPointsRemaining == before) break;
                    }
                require();
                CavalierPublicSteps.PointerClick(typeof(CharacterBuildController).GetField("m_CompleteButton", WindowMembers).GetValue(window));
                yield return PlanFrames(20);
                if (!ours()) throw new InvalidOperationException("The window closed on the way to " + selection.name);
            }
            var open = WindowPage(window, selection);
            if (open == null || window.CurrentPhase != open.Phase) throw new InvalidOperationException("The window's button did not lead to " + selection.name);
            if (!ReferenceEquals(WindowLayer(window, selection)?.CurrentSelectionState?.Selection, selection))
            {
                var index = open.FeatureCollections.FindIndex(state => ReferenceEquals(state.Selection, selection));
                var switcher = (CharBSelectionSwitchFeatures)typeof(CharBPhaseFeatures).GetField("m_CollectionSwitcher", WindowMembers).GetValue(open);
                var item = switcher.Items.Single(value => value.gameObject.activeInHierarchy && ReferenceEquals(value.FeatureSelection, selection));
                require(); pages.Add("choice " + index); CavalierPublicSteps.PointerClick(typeof(CharBSelectionSwitchItem).GetField("Toggle").GetValue(item));
            }
            yield return PlanWait(() => ours() && WindowRows(window, selection).Length != 0, 10, "the rows of " + selection.name);
            yield return PlanFrames(30);
        }

        private static CharBPhaseFeatures WindowPage(CharacterBuildController window, BlueprintFeature selection) =>
            new[] { window.Determinators, window.Abilities }.SingleOrDefault(page => page.FeatureCollections != null && page.FeatureCollections.Any(state => ReferenceEquals(state.Selection, selection)));

        private static CharBSelectorLayer WindowLayer(CharacterBuildController window, BlueprintFeature selection)
        {
            var page = WindowPage(window, selection);
            return page == null ? null : ((CharBFeatureSelector)typeof(CharBPhaseFeatures).GetField("m_Selector", WindowMembers).GetValue(page)).SelectorLayerBody;
        }

        private static CharBuildSelectorItem[] WindowRows(CharacterBuildController window, BlueprintFeature selection) =>
            (WindowLayer(window, selection)?.SelectorItems ?? new List<CharBuildSelectorItem>())
                .Where(row => row != null && row.gameObject.activeInHierarchy && row.Feature != null && ReferenceEquals(row.FeatureSelection?.Selection, selection)).ToArray();

        private static Component WindowScroll(CharBSelectorLayer layer) => layer.ItemsContainer.GetComponentsInParent<Component>(true).First(item => item != null && item.GetType().Name.StartsWith("ScrollRect", StringComparison.Ordinal));

        // Every shown row from top to bottom, its name on the screen, whether it can be clicked and whether it stands whole within the list.
        private static JArray WindowList(CharacterBuildController window, CavalierClassGraph graph, Component scroll)
        {
            var type = scroll.GetType(); var view = (type.GetProperty("viewport", WindowMembers)?.GetValue(scroll, null) ?? type.GetField("viewport", WindowMembers)?.GetValue(scroll)) as RectTransform;
            var frame = new Vector3[4]; (view != null ? view : (RectTransform)scroll.transform).GetWorldCorners(frame); var box = new Vector3[4];
            return new JArray(WindowRows(window, graph.BondSelection).Select(row => { ((RectTransform)row.transform).GetWorldCorners(box); return new { row, low = box[0].y, high = box[1].y }; }).OrderByDescending(item => item.high).Select(item =>
                (object)new JObject { ["name"] = WindowText(typeof(CharBuildSelectorItem).GetField("m_ItemName", WindowMembers).GetValue(item.row)), ["feature"] = item.row.Feature.Feature.AssetGuid, ["clickable"] = CavalierPublicSteps.Clickable(item.row),
                    ["inside"] = item.low >= frame[0].y - (item.high - item.low) * .1f && item.high <= frame[1].y + (item.high - item.low) * .1f }).ToArray());
        }

        private static string WindowText(object label) => (string)label?.GetType().GetProperty("text").GetValue(label, null);

        // What the shown description has written on it.
        private static JArray WindowWords(Component of) => new JArray((of == null ? new Component[0] : of.GetComponentsInChildren<Component>(false)).Where(item => item != null && item.GetType().Name == "TextMeshProUGUI")
            .Select(WindowText).Where(text => !string.IsNullOrWhiteSpace(text)).Select(text => (object)text).ToArray());

        private static void WindowPointer(Component control, string handler, Action<object> fill)
        {
            var method = control.GetType().GetMethod(handler, WindowMembers); var type = method.GetParameters().Single().ParameterType;
            var system = type.Assembly.GetType("UnityEngine.EventSystems.EventSystem", true).GetProperty("current").GetValue(null, null);
            if (system == null) throw new InvalidOperationException("No native event system");
            var data = Activator.CreateInstance(type, system); fill?.Invoke(data);
            method.Invoke(control, new[] { data });
        }

        private IEnumerator PlanWindowShot(MovementCaptureOverlayLease overlay, JArray shots, string name, string kind = "level-window")
        {
            var row = new JObject { ["name"] = name }; shots.Add(row); var done = false;
            UnityModManagerNet.UnityModManager.UI.Instance.StartCoroutine(PlanWindowCapture(overlay, row, kind + "-" + name, () => done = true));
            yield return PlanWait(() => done, 10, "the picture " + name);
            if (row["error"] != null) throw new InvalidOperationException((string)row["error"]);
        }

        private IEnumerator PlanWindowCapture(MovementCaptureOverlayLease overlay, JObject row, string name, Action done)
        {
            yield return new WaitForEndOfFrame();
            try
            {
                overlay.VerifyCaptureReady();
                byte[] bytes; var texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                try { texture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); texture.Apply(false); bytes = texture.EncodeToPNG(); row["width"] = texture.width; row["height"] = texture.height; }
                finally { UnityEngine.Object.Destroy(texture); }
                var folder = Path.Combine(request.EvidenceRoot, "movement-visuals"); Directory.CreateDirectory(folder);
                var path = Path.Combine(folder, name + ".png"); File.WriteAllBytes(path, bytes);
                row["file"] = "movement-visuals/" + name + ".png"; row["bytes"] = bytes.Length; row["sha256"] = CreateHash(path);
            }
            catch (Exception exception) { row["error"] = "The picture was not taken: " + exception.GetType().Name + ": " + exception.Message; }
            done();
        }
    }
}
