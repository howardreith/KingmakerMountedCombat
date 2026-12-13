using System;
using Kingmaker.PubSubSystem;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    internal enum MountedCombatHoldNoticeOutcome
    {
        None,
        // Owed but not attempted: a load is in progress.
        Waiting,
        // No log receiver is subscribed. A later evaluation tries again.
        NoReceiver,
        // At least one subscribed receiver took the notice without failing.
        Delivered,
        // Receivers were reached but none took it, or the dispatch failed: spent, never retried in this encounter.
        Failed
    }

    // C03: one battle-log entry per custody and encounter. The native log and the top-of-screen banner subscribe
    // to the same event. The addToLog flag does not suppress the banner, so only call the log receivers.
    // EventBus returns void and catches subscriber exceptions. Count a log as reached before calling it, and as
    // delivered only when it returns. During area loading the log may subscribe later than the banner.
    internal sealed class MountedCombatHoldNotifier
    {
        private readonly MountedRetainedIntentPolicy.CombatHoldNotice notice = new MountedRetainedIntentPolicy.CombatHoldNotice();
        private readonly IModLogger logger;
        private readonly Action<IWarningNotificationUIHandler, string, bool> send;

        internal MountedCombatHoldNotifier(IModLogger logger)
            : this(logger, (handler, text, addToLog) => handler.HandleWarning(text, addToLog))
        {
        }

        // The offline contract can record the final UI call while the native event bus still selects subscribers.
        internal MountedCombatHoldNotifier(IModLogger logger, Action<IWarningNotificationUIHandler, string, bool> send)
        {
            this.logger = logger;
            this.send = send ?? throw new ArgumentNullException(nameof(send));
        }

        // Notices taken by at least one receiver.
        internal long DeliveredCount { get; private set; }
        // Notices spent without any receiver taking them (every reached receiver failed, or the dispatch failed).
        internal long FailedCount { get; private set; }
        // Attempts that reached no receiver (nothing spent).
        internal long NoReceiverCount { get; private set; }
        internal string LastNotice { get; private set; }

        // Asked at every evaluation of the retained intent. pairs and diagnostic are read only when a receiver is reached.
        internal MountedCombatHoldNoticeOutcome Evaluate(object custody, bool heldThroughEncounter, bool loading, Func<string[]> pairs,
            Func<string> diagnostic)
        {
            bool attempt;
            try
            {
                attempt = notice.ShouldAttempt(custody, heldThroughEncounter, loading);
                if (!attempt) return loading && notice.IsOwed(custody, heldThroughEncounter) ? MountedCombatHoldNoticeOutcome.Waiting : MountedCombatHoldNoticeOutcome.None;
            }
            catch (Exception error) { Log(error); return MountedCombatHoldNoticeOutcome.None; }
            string text = null;
            var reached = 0;
            var accepted = 0;
            try
            {
                EventBus.RaiseEvent<IWarningNotificationUIHandler>(handler =>
                {
                    if (!IsLogReceiver(handler.GetType())) return;
                    reached++;
                    text = text ?? Compose(pairs?.Invoke());
                    send(handler, text, true);
                    accepted++;
                });
            }
            catch (Exception error)
            {
                notice.Spend(custody);
                FailedCount++;
                LastNotice = text;
                Log(error);
                return MountedCombatHoldNoticeOutcome.Failed;
            }
            if (reached == 0)
            {
                NoReceiverCount++;
                return MountedCombatHoldNoticeOutcome.NoReceiver;
            }
            notice.Spend(custody);
            LastNotice = text;
            try
            {
                logger?.Info("Combat-hold notice for retained scene staging: " + (diagnostic?.Invoke() ?? "") + "; receivers reached=" + reached +
                    ", took it=" + accepted + "; notice=\"" + text + "\".");
            }
            catch (Exception error) { Log(error); }
            if (accepted == 0)
            {
                FailedCount++;
                return MountedCombatHoldNoticeOutcome.Failed;
            }
            DeliveredCount++;
            return MountedCombatHoldNoticeOutcome.Delivered;
        }

        private static bool IsLogReceiver(Type type)
        {
            // Kingmaker has one CombatLogVM on this interface. A mod can use the same namespace and class name.
            var desktopLog = typeof(Kingmaker.UI.Log.BattleLogManager);
            return type == desktopLog || (type.Assembly == desktopLog.Assembly && type.Name == "CombatLogVM");
        }

        internal static string Compose(string[] pairs)
        {
            var names = pairs == null || pairs.Length == 0 ? "Your mounted pairs" : string.Join("; ", pairs);
            return names + " stay dismounted for this fight because it began before they could remount after a scene. " +
                "They remount automatically after combat if they can.";
        }

        private void Log(Exception error)
        {
            try { logger?.Exception("The combat-hold notice was not delivered", error); }
            catch { }
        }
    }
}
