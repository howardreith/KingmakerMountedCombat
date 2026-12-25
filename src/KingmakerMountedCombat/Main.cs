using System;
using KingmakerMountedCombat.Diagnostics;
using KingmakerMountedCombat.Logging;
using UnityModManagerNet;

namespace KingmakerMountedCombat
{
    public static class Main
    {
        private static CompositionRoot root;
        private static UnityModManager.ModEntry activeModEntry;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            if (modEntry == null)
            {
                return false;
            }

            try
            {
                var logger = new UmmLogger(modEntry.Logger);
                activeModEntry = modEntry;
                root = new CompositionRoot(logger, modEntry.Info.Id);
                modEntry.OnToggle = OnToggle;
                modEntry.OnUnload = OnUnload;
                modEntry.OnUpdate = OnUpdate;
                // PR-4 round 12 (OWNER AMENDMENT revision 1, owner instruction 2026-11-27b section 4): the only OnGUI content is the repair-only
                // Horse Trip maintenance section (no player options or settings framework).
                modEntry.OnGUI = OnMaintenanceGui;
                // Removal preparation is reached in game (RemovalPreparationShortcut); the README describes it.
                modEntry.OnSessionStop = OnSessionStop;
                logger.Info("Kingmaker Mounted Combat " + BuildIdentity.ProductVersion + " loaded with mounted combat services.");
                logger.Info("Kingmaker Mounted Combat build: source commit " + BuildIdentity.CommitOf(typeof(Main).Assembly) + "; module " +
                    typeof(Main).Module.ModuleVersionId.ToString("D") + ".");
                // Support fact, read-only: the exact root form the engine mints
                // every archive path from (SaveManager.PrepareSave joins it with
                // "Saved Games"). Unity writes it with forward slashes on Windows.
                logger.Info("Native persistent data path: " + (Kingmaker.Utility.ApplicationPaths.persistentDataPath ?? "<not initialized>"));
                return true;
            }
            catch (Exception exception)
            {
                modEntry.Logger.LogException("Load", exception);
                try
                {
                    RuntimeAutomationHost.TryReportBootstrapFailure(new UmmLogger(modEntry.Logger), modEntry.Info.Id, exception);
                }
                catch (Exception reportingException)
                {
                    modEntry.Logger.LogException("Runtime bootstrap failure reporting", reportingException);
                }
                root = null;
                activeModEntry = null;
                return false;
            }
        }

        internal static bool InvokeRegisteredToggleForAutomation(bool enabled)
        {
            var modEntry = activeModEntry;
            var callback = modEntry == null ? null : modEntry.OnToggle;
            if (modEntry == null || callback == null)
            {
                throw new InvalidOperationException("The exact registered UMM toggle callback is unavailable.");
            }

            return callback(modEntry, enabled);
        }

        // The exact registered UMM unload delegate, for a native probe of the
        // refusal path: while an owned archive worker can still commit, it must
        // return false and leave the root, its hooks and its drain intact.
        internal static bool InvokeRegisteredUnloadForAutomation()
        {
            var modEntry = activeModEntry;
            var callback = modEntry == null ? null : modEntry.OnUnload;
            if (modEntry == null || callback == null)
            {
                throw new InvalidOperationException("The exact registered UMM unload callback is unavailable.");
            }

            return callback(modEntry);
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool enabled)
        {
            try
            {
                if (root == null)
                {
                    return false;
                }

                if (root.SetEnabled(enabled)) return true;
            }
            catch (Exception exception)
            {
                modEntry.Logger.LogException("OnToggle", exception);
            }
            // The manager writes its own setting before it asks, and saves it at exit: after a refused switch-off the mod would stay away from the
            // next start, and from the save made meanwhile.
            if (!enabled) modEntry.Enabled = true;
            return false;
        }

        private static bool OnUnload(UnityModManager.ModEntry modEntry)
        {
            try
            {
                root?.Dispose();
                root = null;
                activeModEntry = null;
                return true;
            }
            catch (Exception exception)
            {
                modEntry.Logger.LogException("OnUnload", exception);
                return false;
            }
        }

        private static void OnMaintenanceGui(UnityModManager.ModEntry modEntry)
        {
            try { root?.DrawMaintenanceGui(); }
            catch (Exception exception) { modEntry.Logger.LogException("OnGUI", exception); }
        }

        private static void OnUpdate(UnityModManager.ModEntry modEntry, float deltaTime)
        {
            try
            {
                root?.ObserveStartupCallbackEntry();
                root?.Update(deltaTime);
            }
            catch (Exception exception)
            {
                modEntry.Logger.LogException("OnUpdate", exception);
                try
                {
                    root?.HandleUpdateFailure(exception);
                }
                catch (Exception cleanupException)
                {
                    modEntry.Logger.LogException("OnUpdate cleanup", cleanupException);
                }
            }
            finally
            {
                root?.ObserveStartupCallbackExit();
            }
        }

        private static void OnSessionStop(UnityModManager.ModEntry modEntry)
        {
            try
            {
                if (root != null && !root.SetEnabled(false))
                {
                    modEntry.Logger.Error("OnSessionStop cleanup retained mounted residue; safety hooks remain installed.");
                }
            }
            catch (Exception exception)
            {
                modEntry.Logger.LogException("OnSessionStop", exception);
            }
        }
    }
}
