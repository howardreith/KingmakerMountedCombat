using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Assets.UI.Utils;
using Kingmaker.Blueprints;
using Kingmaker.UI._ConsoleUI.CharGen;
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

        private static readonly ConditionalWeakTable<SelectClass, object> Accepted = new ConditionalWeakTable<SelectClass, object>();

        // Postfix of the native SelectClass.Check, which asks only for prerequisites. A preview and the commit replay the very action the
        // player made, so an accepted one passes whatever became of the offer.
        internal static bool Admits(SelectClass choice)
        {
            if (!IsCavalier(choice)) return true;
            if (Offered) Accepted.GetOrCreateValue(choice);
            return Offered || Accepted.TryGetValue(choice, out _);
        }

        private static bool IsCavalier(SelectClass choice) =>
            !ReferenceEquals(choice.CharacterClass, null) && choice.CharacterClass.AssetGuid == KingmakerMountedCombat.Domain.CavalierBlueprintIds.Guid("Class");

        // Whether an open level holds a choice that needs this mod: the class, or a feat, companion or bond of the mod taken with any class.
        // Switching the mod off takes those out of the game's lists, and the native commit then drops the choice without a word.
        internal static bool Pending() => Open().Any(session => !session.AutoCommit && session.LevelUpActions.Any(action =>
            action is SelectClass taken && IsCavalier(taken) || action is SelectFeature chosen && MountedRemovalPreparation.IsRegistered(chosen.Item?.Feature)));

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

        // The mouse window builds its class rows once and keeps them for the whole game. Emptied and marked as new, the native selector builds
        // them again from the class list when it is next filled. The gamepad's are built for each session.
        internal static void RefreshRows()
        {
            var window = Game.Instance?.UI?.CharacterBuildController;
            if (window == null) return;
            foreach (var phase in new object[] { window.Class, window.ClassInChargen })
            {
                var rows = (phase?.GetType().GetField("m_Selector", Members)?.GetValue(phase) as CharBFeatureSelector)?.SelectorLayerBody;
                if (rows?.SelectorItems == null) continue;
                rows.SelectorItems.Clear();
                rows.isInit = false;
            }
        }
    }
}
