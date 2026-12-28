using System;

namespace KingmakerMountedCombat.Diagnostics
{
    internal static class BearBoarColdCustody
    {
        // Whose staging root this is, asked before the native load and from files the launcher wrote: this run, its lock's transaction, its
        // producer with the Manual, the pair and the build, and one declared load. The launcher must still be waiting for this very process: after an
        // error it keeps the lock and the prepared transaction until the game is gone. Null when all of it is so, else what is not.
        internal static string Refusal(RuntimeRequest request, string saveRoot, Func<string, string> owner, Func<string, string> transaction, Func<string, string> pinned,
            Func<string, string> launch, int processId)
        {
            var pick = request?.BearBoarCold; var source = request?.CavalierCold;
            if (pick == null || source?.Manual == null || owner == null || transaction == null || pinned == null || launch == null) return "a record is missing";
            if (owner("runId") != request.RunId || owner("transactionToken") != request.TransactionToken || owner("scenario") != request.Scenario || owner("saveRoot") != saveRoot) return "the root belongs to another run";
            if (owner("declaredOperations") != "[\"native-menu-load\"]") return "the root declares more than one load";
            if (owner("producerRunId") != source.ProducerRunId || owner("sourceSha256") != source.Manual.Sha256) return "the root holds another save";
            if (owner("pair.riderId") != pick.RiderId || owner("pair.mountId") != pick.MountId || owner("pair.profileId") != pick.ProfileId) return "the root was made for another pair";
            if (owner("commit") != request.Commit || owner("dllSha256") != request.DllSha256) return "the root was made for another build";
            if (transaction("runId") != request.RunId || transaction("token") != request.TransactionToken || transaction("phase") != "prepared" ||
                transaction("mode") != "no-save-v1" || transaction("startupSmokeScenario") != request.Scenario) return "no transaction of this run is prepared";
            if (pinned("runId") != request.RunId || pinned("transactionToken") != request.TransactionToken || pinned("scenario") != request.Scenario ||
                pinned("commit") != request.Commit || pinned("dllSha256") != request.DllSha256) return "the request on disk is another one";
            if (launch("runId") != request.RunId || launch("scenario") != request.Scenario || launch("stage") != "waiting-for-game-result" ||
                launch("kingmakerProcessId") != processId.ToString(System.Globalization.CultureInfo.InvariantCulture)) return "the launcher is not waiting for this game";
            return null;
        }
    }
}
