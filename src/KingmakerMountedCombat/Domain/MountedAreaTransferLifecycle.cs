using System;

namespace KingmakerMountedCombat.Domain
{
    // Ratnook door repair (2026-11-12): the native route of one mounted area transfer.
    //
    // Exact installed contracts (Kingmaker SHA-256 3b6450ff..., MVID 07fa1e4d-...):
    // AreaTransitionGroupCommand.ExecuteTransition (0600263E) is the only raiser of IPartyLeaveAreaHandler and calls
    // Game.LoadArea(BlueprintAreaEnterPoint, AutoSaveMode) (06000CC9) synchronously right after it. That overload sends
    // an enter point of the currently loaded area to Game.Teleport (06000CCB) and every other enter point to the full
    // Game.LoadArea (06000CD5). The full load queues OnAreaLoaded (06000CD7); Teleport queues only the TeleportParty
    // loading process, which places the party (Player.MoveCharacters 06000DCC) and raises ITeleportHandler.
    // HandlePartyTeleport (06007512). A local door therefore never emits the full-load arrival callback.
    public enum MountedAreaTransferRoute
    {
        // The party left through a door; no native dispatch has been observed yet.
        Requested,
        // The full Game.LoadArea was admitted for this destination; its OnAreaLoaded is the placement.
        FullLoad,
        // Game.Teleport was dispatched to an enter point of the current area; HandlePartyTeleport is the placement.
        LocalTeleport
    }

    // What the transfer's guard does when the native loading queue is idle.
    public enum MountedAreaTransferIdleDecision
    {
        // Restoration was attempted (it latches its own failure); release the transfer.
        Finish,
        // The party left but no native dispatch happened (the synchronous dispatch was refused or never ran): the
        // party was not moved, so the suspended pairs restore in place through the all-pair restoration.
        RestoreInPlace,
        // A dispatched route (or an unsuspended transfer) reached idle without its own placement and restoration:
        // native state is unknown, so the protective failure latch keeps commands and saving blocked.
        Fail
    }

    // One transfer's phase record. Pure state; the integration owns every native call and delegates each decision here.
    public sealed class MountedAreaTransferLifecycle
    {
        public MountedAreaTransferLifecycle(MountedAreaTransferRoute initialRoute)
        {
            if (initialRoute == MountedAreaTransferRoute.LocalTeleport)
                throw new ArgumentException("A local teleport is observed at its native dispatch, never assumed.", nameof(initialRoute));
            Route = initialRoute;
        }

        public MountedAreaTransferRoute Route { get; private set; }
        public bool Suspended { get; private set; }
        public bool Placed { get; private set; }
        public bool ResumeAttempted { get; private set; }
        public bool RefusedBeforeDispatch { get; private set; }

        public void ObserveSuspended() => Suspended = true;

        // Harmony prefix of the full LoadArea admitted for this transfer's destination. A newer full load that replaces a
        // pending local teleport supersedes it: the queue is FIFO, so the full load's OnAreaLoaded is the final placement
        // and the teleport's earlier HandlePartyTeleport is no longer this transfer's completion.
        public bool ObserveFullLoadDispatch()
        {
            if (ResumeAttempted || Placed || RefusedBeforeDispatch) return false;
            Route = MountedAreaTransferRoute.FullLoad;
            return true;
        }

        // Harmony prefix of Game.Teleport for an enter point of the transfer's destination, which is the loaded area.
        // A second local dispatch for the same unfinished transfer (a second door before the first teleport ran) keeps
        // the route; the placement rule below waits for the last queued teleport.
        public bool ObserveLocalTeleportDispatch()
        {
            if (Route != MountedAreaTransferRoute.Requested || ResumeAttempted || Placed || RefusedBeforeDispatch) return false;
            Route = MountedAreaTransferRoute.LocalTeleport;
            return true;
        }

        // Native Game.OnAreaLoaded. True once: this transfer's full load placed the party after suspension.
        public bool ObserveFullLoadPlacement() => ObservePlacement(MountedAreaTransferRoute.FullLoad);

        // Native ITeleportHandler.HandlePartyTeleport, raised inside the current TeleportParty process. The loading queue
        // is FIFO and every TeleportParty dispatched before or with the door's own is either the current process (this
        // callback) or still queued; so while another TeleportParty is queued this callback is not the final placement
        // (a foreign teleport that was current when the door dispatched, or an earlier of two doors). True once.
        public bool ObserveLocalTeleportPlacement(bool anotherTeleportQueued)
        {
            if (Route != MountedAreaTransferRoute.LocalTeleport || Placed || ResumeAttempted || anotherTeleportQueued) return false;
            return ObservePlacement(MountedAreaTransferRoute.LocalTeleport);
        }

        private bool ObservePlacement(MountedAreaTransferRoute route)
        {
            // Placement before suspension is not this transfer's completion: nothing was suspended to restore.
            if (Route != route || !Suspended || Placed || ResumeAttempted) return false;
            Placed = true;
            return true;
        }

        // The single restoration attempt (successful or latched by the restorer itself).
        public bool BeginRestore()
        {
            if (!Suspended || ResumeAttempted) return false;
            ResumeAttempted = true;
            return true;
        }

        public MountedAreaTransferIdleDecision DecideAtIdleLoader()
        {
            if (ResumeAttempted) return MountedAreaTransferIdleDecision.Finish;
            if (Suspended && Route == MountedAreaTransferRoute.Requested && !Placed && !RefusedBeforeDispatch)
                return MountedAreaTransferIdleDecision.RestoreInPlace;
            return MountedAreaTransferIdleDecision.Fail;
        }

        // The integration confirmed the party is still in the departure area of the same world: restore in place once.
        public bool ObserveRefusedBeforeDispatch()
        {
            if (DecideAtIdleLoader() != MountedAreaTransferIdleDecision.RestoreInPlace) return false;
            RefusedBeforeDispatch = true;
            Placed = true;
            return true;
        }

        public string Describe() =>
            "route=" + Route + "; suspended=" + Suspended + "; placed=" + Placed + "; resumeAttempted=" + ResumeAttempted +
            (RefusedBeforeDispatch ? "; refusedBeforeDispatch=True" : "");
    }

    // First World fog repair (2026-12-25): an in-place reload of the loaded area's mechanics, which is no area change.
    //
    // Exact installed contracts (same assembly): Game.ReloadAreaMechanic (06000CD4), called only by the ReloadMechanic
    // action, raises ISceneHandler.OnAreaBeginUnloading synchronously and then queues SceneLoader.
    // ReloadAreaMechanicsCoroutine, whose callback raises OnAreaDidLoad. It never reaches LoadArea (06000CD5),
    // Game.Teleport (06000CCB) or OnAreaLoaded (06000CD7) and changes no game mode. It exchanges the area's dynamic scenes
    // and the UI scene; the party lives in the cross-scene state, is not moved and keeps its views, and both native roots
    // those views stand under survive. The only other raiser of OnAreaBeginUnloading is Game.HandleAreaBeginUnloading (a
    // full load, a loaded save, the main menu).
    //
    // Nothing a mounted pair is made of is exchanged, so the pair stays attached, as it does through Dialog and Cutscene.
    public enum MountedMechanicsReloadDisposition
    {
        // Not a reload: the unload keeps its established handling (an area transfer, or the hard cleanup).
        NotReload,
        // An unfinished area transfer owns the pairs; its own suspension and placement stand.
        LeaveToTransfer,
        // No pair is attached. Custody held for a pair that a scene, camp or travel set down is not touched.
        NothingMounted,
        // Every mounted pair stays attached; only what belongs to the exchanged UI scene is released.
        KeepAttached,
        // An encounter (native ends and rebuilds it around the reload) or disabled services: dismounted for good, as before.
        HardCleanup
    }

    public static class MountedMechanicsReloadPolicy
    {
        public static MountedMechanicsReloadDisposition Decide(bool raisedByReload, bool unfinishedTransfer, int mountedPairs,
            bool servicesEnabled, bool encounter)
        {
            if (!raisedByReload) return MountedMechanicsReloadDisposition.NotReload;
            if (unfinishedTransfer) return MountedMechanicsReloadDisposition.LeaveToTransfer;
            if (mountedPairs == 0) return MountedMechanicsReloadDisposition.NothingMounted;
            return !servicesEnabled || encounter ? MountedMechanicsReloadDisposition.HardCleanup : MountedMechanicsReloadDisposition.KeepAttached;
        }
    }

    // The extent of a native mechanics reload. The call (its prefix and postfix): Harmony runs no postfix after a throw, so
    // it is live only in the frame that opened it and a later unload is never mistaken for a reload. The reload of attached
    // pairs: from that call to the frame of its OnAreaDidLoad, in which native CombatController, which switched itself off
    // at the unload, switches turn-based mode on again. For the pairs that is no change of mode.
    public sealed class MountedMechanicsReloadScope
    {
        private int openedFrame = -1;
        private int completedFrame = -1;
        private int unfinished;

        public long Sequence { get; private set; }

        public void Enter(int frame)
        {
            openedFrame = frame;
            Sequence++;
        }

        public void Exit() => openedFrame = -1;

        public bool IsLive(int frame) => openedFrame >= 0 && openedFrame == frame;

        public void ObserveKeptAttached() => unfinished++;

        // Subscriber order is native's: the mode notification may come before or after this one, in the same frame.
        public void ObserveAreaDidLoad(int frame)
        {
            if (unfinished == 0) return;
            unfinished--;
            completedFrame = frame;
        }

        // A reload whose loading process was abandoned never completes.
        public void ObserveLoaderIdle() => unfinished = 0;

        public bool ReannouncesMode(int frame) => unfinished > 0 || completedFrame >= 0 && completedFrame == frame;
    }
}
