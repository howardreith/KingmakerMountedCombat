using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Assets.UI.Utils;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI._ConsoleUI.CharGen;
using Kingmaker.UI._ConsoleUI.CharGen.Phases.Base;
using Kingmaker.UI._ConsoleUI.CharGen.Phases.Class;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;

namespace KingmakerMountedCombat.Integration
{
    // The game's level-up screens, for an offer that comes and goes. A choice the player has made stays valid until the level is completed
    // or canceled; a new one needs the offer of that moment.
    internal static class CavalierLevelSessions
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // Whether the class is offered now, set by the one service that writes the class list.
        internal static bool Offered;
        // The isolated plan observes the existing postfix. No additional
        // Check, action or prerequisite evaluation is run for the observer.
        [ThreadStatic] internal static Action<SelectClass, bool, bool> CheckObserved;

        private static readonly ConditionalWeakTable<SelectClass, object> Accepted = new ConditionalWeakTable<SelectClass, object>();

        // Postfix of the native SelectClass.Check, which asks only for prerequisites. A preview and the commit replay the very action the
        // player made, so an accepted one passes whatever became of the offer.
        internal static bool Admits(SelectClass choice)
        {
            if (!IsCavalier(choice)) return true;
            if (Offered) Accepted.GetOrCreateValue(choice);
            return Offered || Accepted.TryGetValue(choice, out _);
        }

        private static bool IsCavalier(SelectClass choice) => CavalierClassList.IsOwn(choice.CharacterClass);

        // Whether an open level may need this mod: the character owns or has chosen anything of it. A choice the game itself offers can depend on
        // the mod too ("Continue" for a companion that only the mod's entry in a list admits), so ownership decides, not the choice. Switching
        // the mod off takes its entries out of the game's lists, and the native commit then drops such a choice without a word.
        internal static bool Pending() => Open().Any(session => !session.AutoCommit && (session.LevelUpActions.Any(IsOfMod) ||
            session.Preview?.Progression?.Features != null && session.Preview.Progression.Features.RawFacts.Any(fact => MountedRemovalPreparation.IsRegistered(fact.Blueprint))));

        private static bool IsOfMod(ILevelUpAction action) => action is SelectClass taken && IsCavalier(taken) || action is SelectFeature chosen &&
            (MountedRemovalPreparation.IsRegistered(chosen.Item?.Feature) || MountedRemovalPreparation.IsRegistered(chosen.Selection as BlueprintScriptableObject));

        // A click on a row that outlived the offer. Both screens give up the class and archetype chosen before, and what hangs on them, before
        // the game asks whether the new one can be taken; so the click is stopped here, the choice stays and the screen shows it again.
        private static bool Outlived(BlueprintCharacterClass row) => !Offered && CavalierClassList.IsOwn(row);

        internal static bool Takes(CharacterBuildController window, BlueprintCharacterClass row)
        {
            if (!Outlived(row)) return true;
            if (window.CharBuildMode == LevelUpState.CharBuildMode.CharGen) window.ClassInChargen.SetupSelector();
            else window.Class.SetupSelector();
            return false;
        }

        private static bool restoring;

        internal static bool Takes(CharGenClassPhaseVM phase, BlueprintCharacterClass row)
        {
            if (restoring) return false;
            if (!Outlived(row)) return true;
            var session = (LevelUpController)typeof(CharGenPhaseBaseVM).GetField("m_LevelUpController", Members).GetValue(phase);
            var rows = (IEnumerable<CharGenClassSelectorItemVM>)typeof(CharGenClassPhaseVM).GetField("m_ClassesForListSelector", Members).GetValue(phase);
            var chosen = typeof(CharGenClassPhaseVM).GetField("ChosenClass", Members).GetValue(phase);
            // The arrows of character creation and retraining keep an index and a title of their own.
            var arrows = typeof(CharGenClassPhaseVM).GetField("ClassSequentionalSelectorVM", Members).GetValue(phase);
            var order = (List<BlueprintCharacterClass>)typeof(CharGenClassPhaseVM).GetField("m_ClassesForSequentionalSelector", Members).GetValue(phase);
            restoring = true;
            try
            {
                chosen.GetType().GetProperty("Value").SetValue(chosen, rows.FirstOrDefault(item => ReferenceEquals(item.Class, session.State.SelectedClass)), null);
                if (arrows != null && order != null) arrows.GetType().GetMethod("SetCurrentIndex").Invoke(arrows, new object[] { order.IndexOf(session.State.SelectedClass) });
            }
            finally { restoring = false; }
            return false;
        }

        // The sessions a screen still shows. UIAccess.LevelUpController keeps the last one after a cancel; the screens do not: the mouse window
        // clears its own when it closes, and each gamepad context when it closes its CharGenVM.
        private static IEnumerable<LevelUpController> Open()
        {
            var window = Game.Instance?.UI?.CharacterBuildController;
            if (window != null && window.LevelUpController != null) yield return window.LevelUpController;
            var contexts = new List<object> { Game.Instance?.RootUiContext };
            for (var index = 0; index < contexts.Count; index++)
            {
                if (contexts[index] == null) continue;
                LevelUpController session = null;
                var shown = false;
                foreach (var field in contexts[index].GetType().GetFields(Members))
                {
                    if (field.FieldType == typeof(LevelUpController)) session = (LevelUpController)field.GetValue(contexts[index]);
                    else if (field.FieldType == typeof(CharGenVM)) shown = field.GetValue(contexts[index]) is CharGenVM screen && !screen.IsDisposed;
                    else if (typeof(BaseDisposable).IsAssignableFrom(field.FieldType) && field.FieldType.Name.EndsWith("Context", StringComparison.Ordinal) &&
                        field.GetValue(contexts[index]) is object inner && !contexts.Contains(inner)) contexts.Add(inner);
                }
                if (shown && session != null) yield return session;
            }
        }

        // Set only by the lab's own runs, around a withdrawal under a window that is not theirs: its rows stay, and are owed.
        internal static bool RowsHeld;
        private static readonly List<CharacterBuildController> rowsOwed = new List<CharacterBuildController>();

        // The windows that are owed new rows get them, and so does the present one. False, and nothing is done, while one of them is open; one that no longer exists needs none.
        internal static bool RenewOwedRows()
        {
            if (rowsOwed.Count == 0) return true;
            rowsOwed.RemoveAll(window => window == null);
            if (rowsOwed.Any(window => window.LevelUpController != null || window.IsShow)) return false;
            foreach (var window in rowsOwed) EmptyRows(window);
            rowsOwed.Clear();
            RefreshRows();
            return true;
        }

        // The mouse window builds its class rows once and keeps them for the whole game. Emptied and marked as new, the native selector builds
        // them again from the class list when it is next filled. The gamepad's are built for each session.
        internal static void RefreshRows()
        {
            var window = Game.Instance?.UI?.CharacterBuildController;
            if (window == null) return;
            if (RowsHeld) { if (!rowsOwed.Contains(window)) rowsOwed.Add(window); return; }
            EmptyRows(window);
        }

        private static void EmptyRows(CharacterBuildController window)
        {
            foreach (var phase in new CharBPhase[] { window.Class, window.ClassInChargen })
            {
                if (phase != null) phase.IsDirty = true;
                var rows = (phase?.GetType().GetField("m_Selector", Members)?.GetValue(phase) as CharBFeatureSelector)?.SelectorLayerBody;
                if (rows?.SelectorItems == null) continue;
                rows.SelectorItems.Clear();
                rows.isInit = false;
            }
        }
    }
}
