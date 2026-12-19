using System;

namespace KingmakerMountedCombat.Domain
{
    internal enum GuardedCleanupState { NotNeeded, Outstanding, Succeeded, Failed }

    // What a guarded run that drains its saves still owes the mod after a failed update: the composition root's own cleanup, done once, before
    // the run gives its result and lets the game quit. The host makes it from the declared scenario, the root moves it, and nothing else does.
    // Every other run, and ordinary play, has none and keeps the root's older handling.
    //
    // state \ event  update failure  save settles     cleanup returns  cleanup throws   bound reached  quit requested
    // none           older handling  -                -                -                -              older handling
    // NotNeeded      Outstanding     NotNeeded        never asked       never asked      no clock       granted
    // Outstanding    Outstanding     clock, attempt   Succeeded         Outstanding, (a) Failed         refused (b)
    // Succeeded      Succeeded       Succeeded        never asked       never asked      no clock       granted
    // Failed         Failed          Failed           never asked       never asked      no clock       granted, named in the result
    //
    // (a) and tried again half a second later; a question before the attempt that says no, or cannot be asked, counts like one that throws.
    // (b) by the run itself. A quit from outside goes the ordinary way of the session's end and changes nothing here: it leaves no result.
    // The bound is asked before each attempt, so a late one is not made. While a save is outstanding nothing is tried and no time counts: the host waits for saves by its own rules.
    internal sealed class GuardedFailureCleanup
    {
        internal const double BoundSeconds = 150, RetrySeconds = 0.5;
        private double? since;
        private double next;

        internal GuardedCleanupState State { get; private set; }
        internal bool MayEnd { get { return State != GuardedCleanupState.Outstanding; } }
        internal int Attempts { get; private set; }
        // What kept it back or went wrong last.
        internal string Last { get; private set; }

        internal void UpdateFailed() { if (State == GuardedCleanupState.NotNeeded) State = GuardedCleanupState.Outstanding; }

        internal void Step(double now, bool saveOutstanding, string heldBy, Action cleanup)
        {
            if (State != GuardedCleanupState.Outstanding) return;
            if (saveOutstanding) { since = null; return; }
            if (!since.HasValue) since = now;
            if (heldBy != null) Last = heldBy;
            if (now - since.Value >= BoundSeconds) { State = GuardedCleanupState.Failed; return; }
            if (heldBy != null || now < next) return;
            Attempts++;
            next = now + RetrySeconds;
            try
            {
                cleanup();
                State = GuardedCleanupState.Succeeded;
            }
            catch (Exception exception) { Last = exception.GetType().Name + ": " + exception.Message; }
        }
    }
}
