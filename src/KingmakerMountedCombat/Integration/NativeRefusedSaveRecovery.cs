using System.Collections.Generic;
using System.Reflection;
using Kingmaker.EntitySystem.Persistence;

namespace KingmakerMountedCombat.Integration
{
    // X05: before its header block, native SaveRoutine replaces the requested descriptor in the save list with the one it is
    // about to write, and shows "saving" until its worker ends. Its worker's own failure branch puts the requested descriptor
    // back. A save refused at the header never has a worker, so this does the same. No archive is touched: the refusal
    // precedes the first member of the new archive, and the requested one is only listed again.
    internal static class NativeRefusedSaveRecovery
    {
        private static readonly FieldInfo Saves = NativeCombatActorPersistence.Field(
            typeof(SaveManager), "m_SavedGames", 0x04005409, typeof(List<SaveInfo>));
        private static readonly FieldInfo Ironman = NativeCombatActorPersistence.Field(
            typeof(SaveManager), "m_IronmanSave", 0x0400540D, typeof(SaveInfo));
        private static readonly FieldInfo Gate = NativeCombatActorPersistence.Field(
            typeof(SaveManager), "m_Lock", 0x0400540F, typeof(object));

        internal static void Restore(SaveManager manager, SaveInfo requested, SaveInfo prepared)
        {
            if (manager == null || requested == null || prepared == null || ReferenceEquals(requested, prepared)) return;
            lock (Gate.GetValue(manager))
            {
                RestoreList((List<SaveInfo>)Saves.GetValue(manager), requested, prepared);
                if (ReferenceEquals(Ironman.GetValue(manager), prepared)) Ironman.SetValue(manager, requested);
            }
            LoadingProcess.Instance.ClearLockedNotification();
        }

        internal static void RestoreList(List<SaveInfo> saves, SaveInfo requested, SaveInfo prepared)
        {
            saves.Remove(prepared);
            prepared.FolderName = null;
            // As in native: a request that never had an archive is not listed.
            if (requested.IsActuallySaved && !saves.Contains(requested)) saves.Add(requested);
        }
    }
}
