using System;
using Kingmaker;
using Kingmaker.Blueprints.Root.Strings.GameLog;
using Kingmaker.Localization;
using Kingmaker.UI.Log;

namespace KingmakerMountedCombat.Integration
{
    // One line in the native combat log for a Cavalier result the game does not report itself.
    internal static class CavalierCombatLog
    {
        // Replaced only by the detached gates, which have no localization and no log view.
        internal static Action<string> Write = Native;
        internal static Func<LocalizedString, string> Read = text => text;

        private static void Native(string line) => Game.Instance.UI?.BattleLogManager?.LogView?.AddLogEntry(line, GameLogStrings.Instance.DefaultColor, LogChannel.Combat);

        internal static void Post(LocalizedString format, params object[] values)
        {
            try { Write(string.Format(Read(format), values)); }
            catch (Exception error) { CavalierChallengeService.Report("A combat log line was not written: " + error.Message); }
        }
    }
}
