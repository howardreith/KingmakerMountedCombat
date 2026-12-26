using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier Sprint 08B: the guarded runs that use the class as the public offer gives it, never the private publication. Each runs on its
    // own isolated saves, under a declared run id, and only on the private candidate (the build with the public switch on).
    internal static class CavalierPublic
    {
        // PUB and BASE: one isolated campaign, a human Sword and a halfling Gendarme Paw; BASE with no other mod.
        internal const string Create = "cavalier-public-create", Base = "cavalier-public-base";
        internal const string Comparison = "cavalier-mammoth-save", CompareCold = "cavalier-mammoth-cold";
        // PUB-COLD and REM load the Manual of a PUB run; PRE loads the first autosave of an earlier build's campaign.
        internal const string Cold = "cavalier-public-cold", Removal = "cavalier-removal", Older = "cavalier-public-pre";
        internal const string CleanupName = "KMC_CLEANUP", CleanupLeaf = "Manual_2_KMC_CLEANUP.zks", OlderLeaf = "Auto_1.zks";
        internal const string OlderProducer = "cavalier-create-ac9ecd65-live-1",
            OlderSha256 = "983f1f1d7da52614f1e1430dcbedb17b77d4a703f7abcad359bd28b7ff229738";

        internal static bool IsCreate(string scenario) => scenario == Create || scenario == Base || scenario == Comparison;
        internal static bool IsCold(string scenario) => scenario == Cold || scenario == Removal || scenario == Older || scenario == CompareCold;
        internal static bool Is(string scenario) => IsCreate(scenario) || IsCold(scenario);

        // Preserve the unused -03 refusal and the old -04 skill experiment.
        internal static bool Declared(string scenario, string run)
        {
            if (scenario == Create)
                return run == "cav08-public-create-01" || run == "cav08-public-create-02" ||
                    run == "cav08-public-create-04" || run == "cav08-public-create-05" || run == "cav08-public-create-06" ||
                    run == "cav08-public-create-07" || run == "cav08-public-create-08" ||
                    run == "cav08-public-create-09" || run == "cav08-public-create-10";
            var name = scenario == Comparison ? "mammoth-save" : scenario == CompareCold ? "mammoth-cold" :
                scenario == Base ? "public-base" : scenario == Cold ? "public-cold" :
                scenario == Removal ? "removal" : scenario == Older ? "public-pre" : null;
            return name != null && (run == "cav08-" + name + "-01" || run == "cav08-" + name + "-02" ||
                run == "cav08-" + name + "-03" || run == "cav08-" + name + "-04") ||
                scenario == Cold && run == "cav08-public-cold-05";
        }

        internal static List<string> SourceErrors(string scenario, string run, CavalierColdSource source)
        {
            var manual = source?.Manual;
            var older = scenario == Older;
            var comparison = scenario == CompareCold;
            if (scenario == Cold || scenario == Removal)
            {
                var current = run == "cav08-public-cold-03" || run == "cav08-public-cold-04" || run == "cav08-public-cold-05" ||
                    run == "cav08-removal-03" || run == "cav08-removal-04";
                if (current != (source?.ProducerRunId == "cav08-public-create-05" || source?.ProducerRunId == "cav08-public-create-06" ||
                        source?.ProducerRunId == "cav08-public-create-07" || source?.ProducerRunId == "cav08-public-create-08" ||
                        source?.ProducerRunId == "cav08-public-create-09" || source?.ProducerRunId == "cav08-public-create-10"))
                    return new List<string> { "The public run and its producer belong to different batches." };
            }
            Guid minted;
            string[] ids;
            if (manual == null || (older ? source.ProducerRunId != OlderProducer || manual.Sha256 != OlderSha256 : !Declared(comparison ? Comparison : Create, source.ProducerRunId)) ||
                manual.FileName != (older ? OlderLeaf : CavalierColdSource.ManualLeaf) || string.IsNullOrWhiteSpace(manual.InternalName) ||
                !older && manual.InternalName != CavalierColdSource.ManualName || manual.Length <= 0 || string.IsNullOrWhiteSpace(manual.GameName) ||
                !Regex.IsMatch(manual.Sha256 ?? "", "^[0-9a-f]{64}$") || !Regex.IsMatch(manual.Area ?? "", "^[0-9a-f]{32}$") ||
                !Guid.TryParse(manual.GameId ?? "", out minted) || minted == Guid.Empty ||
                (ids = older ? new[] { source.MainId } : new[] { source.MainId, source.OwnerId, source.PetId, source.PawOwnerId, source.PawPetId }).Any(string.IsNullOrWhiteSpace) || ids.Distinct(StringComparer.Ordinal).Count() != ids.Length ||
                (comparison ? !Guid.TryParse(source.ChargeTargetId, out var target) || target == Guid.Empty || ids.Contains(source.ChargeTargetId) : source.ChargeTargetId != null) ||
                older && (source.OwnerId ?? source.PetId ?? source.PawOwnerId ?? source.PawPetId) != null)
                return new List<string> { "The cold source is not the declared save, producer and identities of a public run." };
            return new List<string>();
        }
    }

    // The one way a guarded run reaches the public offer. Every condition is asked again at each call, so the offer ends with the first one
    // that is lost; the host then takes the class back and fails. The host opens it at the stage that needs it and closes it at its end.
    internal sealed class CavalierPublicOffer
    {
        internal const string NoLauncher = "the launcher's lock, launch phase or authorization is not held";
        private readonly string scenario, run;
        private readonly Func<bool> switchedOn, isolated, launcherLive;
        private bool open;

        internal CavalierPublicOffer(string scenario, string run, Func<bool> switchedOn, Func<bool> isolated, Func<bool> launcherLive)
        {
            this.scenario = scenario; this.run = run;
            this.switchedOn = switchedOn; this.isolated = isolated; this.launcherLive = launcherLive;
        }

        internal bool IsOpen => open;
        internal void Open() => open = true;
        internal void Close() => open = false;
        internal bool Admits() => open && Refusal() == null;

        // What is missing for the offer, null when nothing is. An unreadable condition is a missing one.
        internal string Refusal()
        {
            try
            {
                return !CavalierPublic.Is(scenario) || !CavalierPublic.Declared(scenario, run) ? "the run is not declared for the public offer" :
                    !switchedOn() ? "this build is not the private candidate: its public switch is off" :
                    !isolated() ? "the run's own isolated save root is not in force" :
                    !launcherLive() ? NoLauncher : null;
            }
            catch (Exception exception) { return "a condition could not be read (" + exception.GetType().Name + ")"; }
        }
    }
}
