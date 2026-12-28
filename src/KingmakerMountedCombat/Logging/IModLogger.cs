using System;

namespace KingmakerMountedCombat.Logging
{
    internal interface IModLogger
    {
        void Info(string message);

        void Warning(string message);

        void Error(string message);

        void Exception(string context, Exception exception);
    }

    internal static class ModLoggerExtensions
    {
        // A line that cannot be written, or not even be put together, never stops the game's own work.
        internal static void TryInfo(this IModLogger logger, Func<string> line)
        {
            try { logger.Info(line()); }
            catch (Exception) { }
        }

        internal static void TryException(this IModLogger logger, string context, Exception exception)
        {
            try { logger.Exception(context, exception); }
            catch (Exception) { }
        }
    }
}
