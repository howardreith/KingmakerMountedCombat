using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using KingmakerMountedCombat.Diagnostics;

namespace KingmakerMountedCombat.Tests
{
    internal static class PersistenceSaveAuthorizationTests
    {
        private const string BaselineHash = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string Area = "0123456789abcdef0123456789abcdef";

        public static void Register(TestRunner runner)
        {
            runner.Run("queued native requests use unique declared slots before actual allocation", QueuedRequests);
            runner.Run("queued request projection cannot launder foreign paths campaign type or area", ProjectionBoundaries);
            runner.Run("queued request projection rejects active read-only and unowned existing destinations", ProjectionOwnership);
            runner.Run("ambiguous queued destinations retain native prediction and strict validation", AmbiguousProjection);
            runner.Run("staging failure cleanup preserves completed saves and rejects substituted bytes", StagingCleanup);
            runner.Run("isolated native slot replacement retains exact committed bytes across rotation", ReplacementCommit);
            runner.Run("failed or canceled owned replacement preserves both complete archives", ReplacementFailure);
            runner.Run("replacement rejects read-only native types aliases and outside-root paths", ReplacementBoundaries);
            runner.Run("isolated saves authorize exact native types and immutable input contract", NativeTypes);
            runner.Run("isolated saves reject traversal root substitution and foreign identity", ForeignTargets);
            runner.Run("isolated saves reject baseline aliases and protected bytes", Baseline);
            runner.Run("isolated saves reject ambiguous existing and unowned leaves", Existing);
            runner.Run("isolated saves require actual bytes before cold-load admission", ActualBytes);
            runner.Run("isolated saves retain read-only fixture and detect outside mutation", ReadOnly);
            runner.Run("isolated saves reject multiply linked files", HardLinks);
            runner.Run("isolated native archive scope revalidates exact source bytes", ReadArchiveScope);
            runner.Run("declared area transfer admits only its two exact endpoints", TransitionEndpoints);
            runner.Run("a reversed transfer leaf is admitted in the hub and commits only on the floor", ReversedTransitionEndpoints);
            runner.Run("a declared foreign-campaign leaf admits only its own read-only identity", ForeignIdentity);
            runner.Run("engine-shaped spellings of the owned root are admitted and other roots or relative paths are not", EngineShapedSpelling);
            runner.Run("an isolated campaign admits only its exact zero-load plan from an empty owned root", IsolatedCampaignPlan);
            runner.Run("an isolated campaign writes only the one engine-minted campaign and never loads", IsolatedCampaignWrites);
            runner.Run("a spent Challenge checkpoint loads once and admits one fresh reserved Manual only after native authorization", CavalierSpentCheckpoint);
            runner.Run("a dwarf on the Horse is saved and loaded under its own names alone", DwarfHorseRoute);
            runner.Run("a retraining over a recovery save loads that save alone and writes a third Manual once", RecoveryAgainRoute);
            runner.Run("an isolated cold reload loads only its one pinned copy of a real campaign, once, and writes nothing", IsolatedCampaignCold);
        }

        private static PersistenceSaveEntry IsolatedAuto() => new PersistenceSaveEntry { FileName = "Auto_1.zks", InternalName = "Autosave",
            SaveType = "Auto", Area = Area, Writable = true, Campaign = "B", AdmitsBeforeArea = true };
        private static PersistenceSaveEntry IsolatedManual() => new PersistenceSaveEntry { FileName = "Manual_1_KMC_CAV.zks", InternalName = "KMC_CAV",
            SaveType = "Manual", Area = Area, Writable = true, Campaign = "B" };
        private const string IsolatedPrefix = PersistenceSaveAuthorization.IsolatedCampaignSentinelPrefix;
        private const string NoBaseline = PersistenceSaveAuthorization.IsolatedCampaignNoBaseline;

        // A run-shaped isolated root: <test lab>/runtime-staging/persistence-<runId>/{Saved Games, Areas}.
        internal sealed class IsolatedRun : IDisposable
        {
            internal readonly string Lab, RunRoot, Root, Areas, RunId;
            internal IsolatedRun(string runId)
            {
                RunId = runId;
                var lab = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", ".."));
                Lab = Path.Combine(lab, "analysis-cache", "isolated-campaign-tests", Guid.NewGuid().ToString("N"));
                RunRoot = Path.Combine(Lab, "runtime-staging", "persistence-" + runId);
                Root = Path.Combine(RunRoot, "Saved Games"); Areas = Path.Combine(RunRoot, "Areas");
                Directory.CreateDirectory(Root); Directory.CreateDirectory(Areas);
            }
            public void Dispose()
            {
                foreach (var directory in new[] { Root, Areas }) { foreach (var file in Directory.GetFiles(directory)) File.Delete(file); Directory.Delete(directory); }
                Directory.Delete(RunRoot); Directory.Delete(Path.GetDirectoryName(RunRoot)); Directory.Delete(Lab);
            }
        }

        // Cavalier native milestone: the zero-input-save mode is reached only through its factory, from the run's own empty root and
        // area stash, with only empty writable leaves of its own new campaign; the general rule (bootstrap needs the fixture
        // campaign) is unchanged, and the constructor flag enforces the mode's bounds itself.
        private static void IsolatedCampaignPlan()
        {
            using (var run = new IsolatedRun("cav-create-1"))
            {
                var guard = PersistenceSaveAuthorization.ForIsolatedCampaign(run.RunRoot, run.RunId, new[] { IsolatedAuto(), IsolatedManual() }, 2);
                TestRunner.True(guard.IsIsolatedCampaign && guard.MatchesIsolatedCampaignCreatePlan(Area, "Autosave", "Manual_1_KMC_CAV.zks", "KMC_CAV") &&
                    guard.MaximumNativeLoadRequests == 0 && guard.MaximumNativeWriteRequests == 2, "The exact isolated create plan was not admitted.");
                TestRunner.True(!guard.MatchesIsolatedCampaignCreatePlan("fedcba9876543210fedcba9876543210", "Autosave", "Manual_1_KMC_CAV.zks", "KMC_CAV") &&
                    !guard.MatchesIsolatedCampaignCreatePlan(Area, "Autosave", "Manual_2_KMC_CAV.zks", "KMC_CAV") &&
                    !guard.MatchesIsolatedCampaignCreatePlan(Area, "Quicksave", "Manual_1_KMC_CAV.zks", "KMC_CAV"), "A different area, Manual leaf or autosave name matched the plan.");
                var leaves = new[] { IsolatedAuto(), IsolatedManual() };
                // The general rule and the constructor flag's own bounds.
                MustThrow(() => new PersistenceSaveAuthorization(run.RunRoot, "campaign", "fixture campaign", BaselineHash, leaves, null, null, 2, 0));
                MustThrow(() => new PersistenceSaveAuthorization(run.RunRoot, Guid.NewGuid().ToString(), "real campaign", NoBaseline, leaves, null, null, 2, 0, isolatedCampaignOnly: true));
                MustThrow(() => new PersistenceSaveAuthorization(run.RunRoot, IsolatedPrefix + "x", "x", BaselineHash, leaves, null, null, 2, 0, isolatedCampaignOnly: true));
                MustThrow(() => new PersistenceSaveAuthorization(run.RunRoot, IsolatedPrefix + "x", "x", NoBaseline, leaves, null, null, 2, 1, isolatedCampaignOnly: true));
                MustThrow(() => new PersistenceSaveAuthorization(run.RunRoot, IsolatedPrefix + "x", "x", NoBaseline, leaves, null, null, null, 0, isolatedCampaignOnly: true));
                MustThrow(() => new PersistenceSaveAuthorization(run.RunRoot, IsolatedPrefix + "x", "x", NoBaseline, leaves, null, null, 3, 0, isolatedCampaignOnly: true));
                MustThrow(() => new PersistenceSaveAuthorization(run.RunRoot, IsolatedPrefix + "x", "x", NoBaseline, leaves, Area, "fedcba9876543210fedcba9876543210", 2, 0, isolatedCampaignOnly: true));
                MustThrow(() => new PersistenceSaveAuthorization(run.RunRoot, IsolatedPrefix + "../x", "x", NoBaseline, leaves, null, null, 2, 0, isolatedCampaignOnly: true));
                var fixtureLeaf = IsolatedManual(); fixtureLeaf.Campaign = null; fixtureLeaf.Writable = false; fixtureLeaf.InitialSha256 = new string('c', 64);
                MustThrow(() => new PersistenceSaveAuthorization(run.RunRoot, IsolatedPrefix + "x", "x", NoBaseline, new[] { IsolatedAuto(), fixtureLeaf }, null, null, 1, 0, isolatedCampaignOnly: true));
                // The factory's own filters.
                var readOnly = IsolatedManual(); readOnly.Writable = false;
                var hashed = IsolatedManual(); hashed.InitialSha256 = new string('c', 64);
                var fixture = IsolatedManual(); fixture.Campaign = null;
                var foreign = IsolatedManual(); foreign.ForeignGameId = Guid.NewGuid().ToString(); foreign.ForeignGameName = "Foreign";
                foreach (var bad in new[] { readOnly, hashed, fixture, foreign })
                    MustThrow(() => PersistenceSaveAuthorization.ForIsolatedCampaign(run.RunRoot, run.RunId, new[] { IsolatedAuto(), bad }, 2));
                MustThrow(() => PersistenceSaveAuthorization.ForIsolatedCampaign(run.RunRoot, run.RunId, new PersistenceSaveEntry[0], 1));
                MustThrow(() => PersistenceSaveAuthorization.ForIsolatedCampaign(run.RunRoot, run.RunId, leaves, 3));
                MustThrow(() => PersistenceSaveAuthorization.ForIsolatedCampaign(run.RunRoot, "../escape", leaves, 2));
                MustThrow(() => PersistenceSaveAuthorization.ForIsolatedCampaign(run.RunRoot, "another-run", leaves, 2));
                MustThrow(() => PersistenceSaveAuthorization.ForIsolatedCampaign(Path.Combine(run.Lab, "persistence-" + run.RunId), run.RunId, leaves, 2));
                File.WriteAllText(Path.Combine(run.Areas, "stale.dat"), "an area stash left by something else");
                MustThrow(() => PersistenceSaveAuthorization.ForIsolatedCampaign(run.RunRoot, run.RunId, leaves, 2));
                File.Delete(Path.Combine(run.Areas, "stale.dat"));
                File.WriteAllText(Path.Combine(run.Root, "Manual_7_human.zks"), "a save that is not the run's");
                MustThrow(() => PersistenceSaveAuthorization.ForIsolatedCampaign(run.RunRoot, run.RunId, leaves, 2));
            }
        }

        private static void CavalierSpentCheckpoint()
        {
            using (var run = new IsolatedRun("cav02-challenge-spent-01"))
            {
                var input = new RuntimeSaveDescriptor { GameName = "Native Hero", GameId = Guid.NewGuid().ToString(), Area = Area,
                    FileName = CavalierColdSource.ManualLeaf, InternalName = CavalierColdSource.ManualName };
                var inputPath = Path.Combine(run.Root, input.FileName);
                File.WriteAllText(inputPath, "immutable input");
                input.Sha256 = Hash(inputPath);
                var guard = PersistenceSaveAuthorization.ForCavalierSpentProducer(run.RunRoot, run.RunId, input);
                MustThrow(() => PersistenceSaveAuthorization.ForCavalierSpentProducer(run.RunRoot, "cav02-challenge-fixture-01", input));
                var load = new RuntimeSaveTarget { GameId = input.GameId, GameName = input.GameName, Area = Area, SaveType = "Manual",
                    InternalName = input.InternalName, FileName = input.FileName, FullPath = inputPath };
                var output = new RuntimeSaveTarget { GameId = input.GameId, GameName = input.GameName, Area = Area, SaveType = "Manual",
                    InternalName = CavalierColdSource.SpentName, FileName = CavalierColdSource.SpentLeaf,
                    FullPath = Path.Combine(run.Root, CavalierColdSource.SpentLeaf) };
                TestRunner.True(!guard.MatchesIsolatedCampaignColdPlan(input.FileName, input.Sha256, input.GameId) &&
                    guard.MatchesCavalierSpentInput(input.FileName, input.Sha256, input.GameId, 0), "Spent authority conflated two distinct cold scopes.");
                MustThrow(() => guard.ReserveCavalierSpentManual(input, 2));
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, output, run.Root) != null &&
                    guard.AuthorizeNativeRequest(RuntimeSaveOperation.Load, load, run.Root) == null &&
                    guard.AuthorizeNativeRequest(RuntimeSaveOperation.Load, load, run.Root) != null &&
                    guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, output, run.Root) != null, "Checkpoint load-before-reservation contract changed.");
                MustThrow(() => guard.ReserveCavalierSpentManual(input, 1));
                guard.ReserveCavalierSpentManual(input, 2);
                MustThrow(() => guard.ReserveCavalierSpentManual(input, 2));
                MustThrow(() => guard.BeginWrite(output, run.Root));
                var reserved = guard.ProjectNewRequest(output, run.Root);
                TestRunner.True(reserved.FileName == output.FileName && reserved.FullPath == output.FullPath, "Native slot changed in projection.");
                var wrongSlot = new RuntimeSaveTarget { InternalName = output.InternalName, FileName = "Manual_3_KMC_CAV_SPENT.zks",
                    FullPath = Path.Combine(run.Root, "Manual_3_KMC_CAV_SPENT.zks"), GameId = input.GameId,
                    GameName = input.GameName, SaveType = "Manual", Area = Area };
                MustThrow(() => guard.ProjectNewRequest(wrongSlot, run.Root));
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, load, run.Root) != null &&
                    guard.AuthorizeNativeRequest(RuntimeSaveOperation.Delete, load, run.Root) != null &&
                    guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, output, run.Root) == null &&
                    guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, output, run.Root) != null, "Checkpoint admitted a source mutation or duplicate write.");
                using (var write = guard.BeginWrite(output, run.Root))
                {
                    File.WriteAllText(output.FullPath, "spent output");
                    write.Complete();
                }
                MustThrow(() => guard.BeginWrite(output, run.Root));
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Delete, output, run.Root) != null &&
                    guard.AuthorizeNativeRequest(RuntimeSaveOperation.Load, output, run.Root) != null && Hash(inputPath) == input.Sha256 &&
                    guard.AdmittedNativeLoadRequests == 1 && guard.AdmittedNativeWriteRequests == 1, "Checkpoint changed its source, output, or count.");
            }
        }

        // The two recovery plans that begin from another plan's save: the save of their own number and no foundation, and one new Manual with the game's next number.
        private static void RecoveryAgainRoute()
        {
            const string first = "cav08-plan-recovery-horse-deadsave-02", again = "cav08-plan-recovery-horse-redeadsave-02", cold = "cav08-recovery-cold-horse-redeadsave-02b";
            TestRunner.True(RuntimeRequest.RecoveryInput(again) == first && RuntimeRequest.RecoveryInput("cav08-plan-recovery-horse-rewellsave-04") == "cav08-plan-recovery-horse-wellsave-04" &&
                new[] { null, "", first, cold, "cav08-plan-recovery-ridingdog-redeadsave-02", "cav08-plan-recovery-horse-redeadsave-05", "cav08-plan-recovery-horse-renewsave-02", "cav07-plan-recovery-horse-redeadsave-02" }.All(run => RuntimeRequest.RecoveryInput(run) == null),
                "Another run begins from a recovery save.");
            TestRunner.True(RuntimeRequest.BearBoarWriter(again) && RuntimeRequest.RecoveryAgain(again) && RuntimeRequest.RecoveryAgain(cold) && !RuntimeRequest.RecoveryAgain(first) && !RuntimeRequest.RecoveryAgain(again + "b") && RuntimeRequest.BearBoarProducer(cold) == again &&
                CavalierColdSource.PlanInputLeaf(again) == "Manual_2_KMC_RECOVERY.zks" && CavalierColdSource.PlanInputLeaf(first) == CavalierColdSource.ManualLeaf && CavalierColdSource.PlanInputLeaf(null) == CavalierColdSource.ManualLeaf &&
                CavalierColdSource.PlanSaveLeaf(again) == "Manual_3_KMC_RECOVERY_NEW.zks" && CavalierColdSource.PlanSaveLeaf(cold) == "Manual_3_KMC_RECOVERY_NEW.zks" && CavalierColdSource.PlanSaveLeaf(first) == "Manual_2_KMC_RECOVERY.zks" &&
                CavalierColdSource.PlanSaveNumber(again) == 3 && CavalierColdSource.PlanSaveNumber(first) == 2 && CavalierColdSource.PlanSaveNumber(null) == 2, "A recovery save has another name or number.");
            Func<string, string, string, string, bool> begins = (run, producer, leaf, name) => RuntimeRequest.Foundation(run, new CavalierColdSource { ProducerRunId = producer, Manual = new RuntimeSaveDescriptor { FileName = leaf, InternalName = name, Sha256 = new string('a', 64) } });
            TestRunner.True(begins(again, first, "Manual_2_KMC_RECOVERY.zks", "KMC_RECOVERY") && !begins(again, "cav08-plan-recovery-horse-deadsave-03", "Manual_2_KMC_RECOVERY.zks", "KMC_RECOVERY") && !begins(again, first, "Manual_1_KMC_CAV.zks", "KMC_CAV") &&
                !begins(again, "cav08-minimal-horse-02", "Manual_1_KMC_CAV.zks", "KMC_CAV") && !begins(first, first, "Manual_2_KMC_RECOVERY.zks", "KMC_RECOVERY") && !RuntimeRequest.Foundation(again, null), "A plan over a save begins from something else.");
            using (var run = new IsolatedRun(again))
            {
                var input = new RuntimeSaveDescriptor { GameName = "Native Hero", GameId = Guid.NewGuid().ToString(), Area = Area, FileName = "Manual_2_KMC_RECOVERY.zks", InternalName = "KMC_RECOVERY" };
                var inputPath = Path.Combine(run.Root, input.FileName); File.WriteAllText(inputPath, "a dead Horse"); input.Sha256 = Hash(inputPath);
                MustThrow(() => PersistenceSaveAuthorization.ForBearBoarCheckpoint(run.RunRoot, first, input));
                MustThrow(() => PersistenceSaveAuthorization.ForBearBoarCheckpoint(run.RunRoot, again, new RuntimeSaveDescriptor { GameName = input.GameName, GameId = input.GameId, Area = Area, FileName = CavalierColdSource.ManualLeaf, InternalName = CavalierColdSource.ManualName, Sha256 = input.Sha256 }));
                var guard = PersistenceSaveAuthorization.ForBearBoarCheckpoint(run.RunRoot, again, input);
                Func<string, string, RuntimeSaveTarget> at = (name, leaf) => new RuntimeSaveTarget { GameId = input.GameId, GameName = input.GameName, Area = Area, SaveType = "Manual", InternalName = name, FileName = leaf, FullPath = Path.Combine(run.Root, leaf) };
                var load = at(input.InternalName, input.FileName); var output = at("KMC_RECOVERY_NEW", "Manual_3_KMC_RECOVERY_NEW.zks");
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, output, run.Root) != null && guard.AuthorizeNativeRequest(RuntimeSaveOperation.Load, output, run.Root) != null &&
                    guard.AuthorizeNativeRequest(RuntimeSaveOperation.Load, load, run.Root) == null && guard.AuthorizeNativeRequest(RuntimeSaveOperation.Load, load, run.Root) != null, "The save came before its load, or the load came twice.");
                MustThrow(() => guard.ReserveCavalierSpentManual(input, 2));
                guard.ReserveCavalierSpentManual(input, 3);
                foreach (var wrong in new[] { load, at("KMC_RECOVERY", "Manual_3_KMC_RECOVERY.zks"), at("KMC_RECOVERY_NEW", "Manual_2_KMC_RECOVERY_NEW.zks"), at("KMC_AUTOMATION_BASELINE", "Manual_3_KMC_AUTOMATION_BASELINE.zks") })
                    TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, wrong, run.Root) != null, "The retraining may write " + wrong.FileName + ".");
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, output, run.Root) == null && guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, output, run.Root) != null, "The retraining does not write exactly once.");
                using (var write = guard.BeginWrite(output, run.Root)) { File.WriteAllText(output.FullPath, "a new Horse"); write.Complete(); }
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Delete, output, run.Root) != null && Hash(inputPath) == input.Sha256 && guard.MatchesCompletedCharge(input.GameId, input.Sha256, Hash(output.FullPath)) && guard.AdmittedNativeWriteRequests == 1,
                    "The retraining changed more than its one save.");
            }
        }

        private static void DwarfHorseRoute()
        {
            Func<string, string, string, string, int> errors = (run, producer, leaf, name) => BearBoarColdSelection.Errors(new RuntimeRequest { RunId = run,
                BearBoarCold = new BearBoarColdSelection { RiderId = "r", MountId = "h", ProfileId = "medium-humanoid-horse-v1", Expect = "restored", Transfer = "carry" },
                CavalierCold = new CavalierColdSource { ProducerRunId = producer, MainId = "m", OwnerId = "o", PetId = "p", Manual = new RuntimeSaveDescriptor { FileName = leaf, InternalName = name,
                    Length = 1, Sha256 = new string('a', 64), GameId = Guid.NewGuid().ToString(), GameName = "Native Hero", Area = Area } } }).Count;
            const string load = "cav08-dwarfhorse-cold-02b", save = "cav08-plan-dwarf-horse-save-02", leafOwn = "Manual_2_KMC_DWARFHORSE.zks", nameOwn = "KMC_DWARFHORSE";
            const string bear = "cav08-bearboar-cold-bear-save-02", bearSave = "cav08-plan-bearboar-bear-save-02", bearLeaf = "Manual_2_KMC_BEARBOAR.zks", bearName = "KMC_BEARBOAR";
            TestRunner.True(errors(load, save, leafOwn, nameOwn) == 0 && errors(bear, bearSave, bearLeaf, bearName) == 0, "A declared save was refused.");
            TestRunner.True(errors(load, save, bearLeaf, bearName) != 0 && errors(bear, bearSave, leafOwn, nameOwn) != 0 && errors(load, bearSave, leafOwn, nameOwn) != 0 &&
                errors(load, "cav08-plan-dwarf-horse-save-03", leafOwn, nameOwn) != 0 && errors(load, save, leafOwn, bearName) != 0, "One route's save was taken by the other, or by another run.");
            TestRunner.True(RuntimeRequest.BearBoarWriter(save) && !RuntimeRequest.BearBoarWriter("cav07-plan-dwarf-horse-save-02") && !RuntimeRequest.BearBoarWriter("cav08-plan-dwarf-horse-02") &&
                !RuntimeRequest.BearBoarWriter("cav08-plan-dwarf-mammoth-save-02") && !RuntimeRequest.BearBoarWriter(load), "Another run may write.");
            Func<string, string, string, bool> goes = (run, transfer, expect) => BearBoarColdSelection.Errors(new RuntimeRequest { RunId = run,
                BearBoarCold = new BearBoarColdSelection { RiderId = "r", MountId = "h", ProfileId = "p", Expect = expect, Transfer = transfer } }).Any(error => error.StartsWith("The dwarf's load", StringComparison.Ordinal));
            TestRunner.True(goes(load, "none", "restored") && goes(load, "expire", "on-foot") && !goes(load, "carry", "restored") && !goes(bear, "none", "restored"), "The dwarf's load may leave out its area change.");
            // The growth taken during a load belongs to the save of two pairs and to nothing else, and that save is loaded in no other way.
            const string two = "cav08-bearboar-cold-bear-savepairs-02";
            Func<string, string, string, bool> selected = (run, transfer, expect) => !BearBoarColdSelection.Errors(new RuntimeRequest { RunId = run,
                BearBoarCold = new BearBoarColdSelection { RiderId = "r", MountId = "h", ProfileId = "p", Expect = expect, Transfer = transfer, WaitSeconds = 10 } }).Any(error => error.IndexOf("carries a restored pair", StringComparison.Ordinal) >= 0);
            TestRunner.True(selected(two, "lapse", "on-foot") && !selected(two, "lapse", "restored") && !selected(two, "none", "on-foot") && !selected(two, "none", "restored") && !selected(two, "carry", "restored") &&
                selected(bear, "none", "restored") && selected(bear, "none", "on-foot") && !selected(bear, "lapse", "on-foot") && !selected(load, "lapse", "on-foot"), "The growth is taken in another load than that of two pairs.");
            TestRunner.True(BearBoarColdSelection.SaveRefusal(true, "h", "h", "1", "1") == null && BearBoarColdSelection.SaveRefusal(false, null, "h", null, "1") != null &&
                BearBoarColdSelection.SaveRefusal(true, "x", "h", "1", "1") != null && BearBoarColdSelection.SaveRefusal(true, "h", "h", "2", "1") != null &&
                BearBoarColdSelection.SaveRefusal(true, "h", "h", "1", null) != null, "A save was let through without the pair it is for.");
            // Two pairs, the second one mounted last: each rider is held to his own.
            var made = new Dictionary<string, string>(StringComparer.Ordinal); made["first"] = "1"; made["second"] = "2";
            TestRunner.True(BearBoarColdSelection.SaveRefusal(true, "bear", "bear", "1", made, "first") == null && BearBoarColdSelection.SaveRefusal(true, "horse", "horse", "2", made, "second") == null, "The pair that got on first cannot be saved after another got on.");
            TestRunner.True(BearBoarColdSelection.SaveRefusal(true, "bear", "bear", "2", made, "first") != null && BearBoarColdSelection.SaveRefusal(true, "horse", "horse", "3", made, "second") != null &&
                BearBoarColdSelection.SaveRefusal(true, "horse", "bear", "1", made, "first") != null && BearBoarColdSelection.SaveRefusal(false, null, "bear", null, made, "first") != null &&
                BearBoarColdSelection.SaveRefusal(true, "bear", "bear", "1", made, "third") != null && BearBoarColdSelection.SaveRefusal(true, "bear", "bear", "1", made, null) != null, "A missing, replaced or mixed-up pair is saved.");
            ColdCustody(load, save, leafOwn);
            DwarfHorseWriter(save);
            // The write's authority takes no other foundation than the pinned one, and no other run.
            using (var run = new IsolatedRun(save))
            {
                var input = new RuntimeSaveDescriptor { GameName = "Native Hero", GameId = Guid.NewGuid().ToString(), Area = Area, FileName = CavalierColdSource.ManualLeaf, InternalName = CavalierColdSource.ManualName };
                File.WriteAllText(Path.Combine(run.Root, input.FileName), "another foundation"); input.Sha256 = Hash(Path.Combine(run.Root, input.FileName));
                MustThrow(() => PersistenceSaveAuthorization.ForBearBoarCheckpoint(run.RunRoot, run.RunId, input));
                input.Sha256 = "4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a";
                MustThrow(() => PersistenceSaveAuthorization.ForBearBoarCheckpoint(run.RunRoot, "cav08-plan-dwarf-horse-02", input));
            }
        }

        // The dwarf's writer with its authority in hand: one load of the foundation, one write under its own name in its own root, and nothing else. The
        // foundation's pinned bytes are not in the repository, so the authority is made the way ForBearBoarCheckpoint makes it, around a stand-in.
        private static void DwarfHorseWriter(string save)
        {
            using (var run = new IsolatedRun(save))
            using (var other = new IsolatedRun("cav08-plan-dwarf-horse-save-03"))
            {
                var input = new RuntimeSaveDescriptor { GameName = "Native Hero", GameId = Guid.NewGuid().ToString(), Area = Area, FileName = CavalierColdSource.ManualLeaf, InternalName = CavalierColdSource.ManualName };
                var inputPath = Path.Combine(run.Root, input.FileName); File.WriteAllText(inputPath, "foundation"); input.Sha256 = Hash(inputPath);
                const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
                var type = typeof(PersistenceSaveAuthorization);
                var guard = (PersistenceSaveAuthorization)type.GetMethod("CreateColdAuthority", hidden).Invoke(null, new object[] { run.RunRoot, run.RunId, input.FileName, input.InternalName, input.Area, input.Sha256, input.GameId, input.GameName, true, "Manual" });
                type.GetProperty("BearBoarCheckpoint", hidden).SetValue(guard, true); type.GetField("planSaveRun", hidden).SetValue(guard, save);
                Func<string, string, string, RuntimeSaveTarget> at = (root, name, leaf) => new RuntimeSaveTarget { GameId = input.GameId, GameName = input.GameName, Area = Area, SaveType = "Manual", InternalName = name, FileName = leaf, FullPath = Path.Combine(root, leaf) };
                var load = at(run.Root, input.InternalName, input.FileName); var output = at(run.Root, "KMC_DWARFHORSE", "Manual_2_KMC_DWARFHORSE.zks");
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, output, run.Root) != null && guard.AuthorizeNativeRequest(RuntimeSaveOperation.Load, load, run.Root) == null, "The save came before its load.");
                guard.ReserveCavalierSpentManual(input, 2);
                foreach (var wrong in new[] { load, at(run.Root, "KMC_BEARBOAR", "Manual_2_KMC_BEARBOAR.zks"), at(run.Root, "KMC_DWARFHORSE", "Manual_3_KMC_DWARFHORSE.zks"), at(run.Root, "KMC_AUTOMATION_BASELINE", "Manual_2_KMC_AUTOMATION_BASELINE.zks"), at(other.Root, "KMC_DWARFHORSE", "Manual_2_KMC_DWARFHORSE.zks") })
                    TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, wrong, run.Root) != null, "The dwarf's writer may write " + wrong.FullPath + ".");
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, output, other.Root) != null, "The dwarf's writer may write in another run's root.");
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, output, run.Root) == null && guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, output, run.Root) != null, "The dwarf's writer does not write exactly once.");
                using (var write = guard.BeginWrite(output, run.Root)) { File.WriteAllText(output.FullPath, "a dwarf on a horse"); write.Complete(); }
                MustThrow(() => guard.BeginWrite(output, run.Root));
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Delete, output, run.Root) != null && Hash(inputPath) == input.Sha256 && guard.AdmittedNativeWriteRequests == 1, "The dwarf's writer changed more than its one save.");

                // The loading run: one load, no write at all, and no other root.
                File.Copy(output.FullPath, Path.Combine(other.Root, output.FileName));
                var cold = PersistenceSaveAuthorization.ForIsolatedCampaignCold(other.RunRoot, other.RunId, output.FileName, output.InternalName, Area, Hash(output.FullPath), input.GameId, input.GameName);
                var again = at(other.Root, output.InternalName, output.FileName);
                TestRunner.True(cold.AuthorizeNativeRequest(RuntimeSaveOperation.Load, output, other.Root) != null && cold.AuthorizeNativeRequest(RuntimeSaveOperation.Load, again, other.Root) == null &&
                    cold.AuthorizeNativeRequest(RuntimeSaveOperation.Load, again, other.Root) != null && cold.AuthorizeNativeRequest(RuntimeSaveOperation.Write, again, other.Root) != null &&
                    cold.AuthorizeNativeRequest(RuntimeSaveOperation.Write, at(other.Root, "KMC_DWARFHORSE", "Manual_3_KMC_DWARFHORSE.zks"), other.Root) != null && cold.AdmittedNativeWriteRequests == 0, "The loading run may do more than load once.");
            }
        }

        // What the launcher left on disk has to be this run's own, field by field, before the game loads anything.
        private static void ColdCustody(string load, string save, string leaf)
        {
            const string root = @"C:\lab\runtime-staging\persistence-x\Saved Games"; string token = new string('7', 64), sha = new string('a', 64), dll = new string('f', 64), commit = new string('e', 40);
            var request = new RuntimeRequest { RunId = load, Scenario = RuntimeRequest.BearBoarColdScenario, TransactionToken = token, Commit = commit, DllSha256 = dll,
                BearBoarCold = new BearBoarColdSelection { RiderId = "r", MountId = "h", ProfileId = "p", Expect = "restored", Transfer = "carry" },
                CavalierCold = new CavalierColdSource { ProducerRunId = save, Manual = new RuntimeSaveDescriptor { FileName = leaf, Sha256 = sha } } };
            var owner = new Dictionary<string, string> { ["runId"] = load, ["transactionToken"] = token, ["scenario"] = request.Scenario, ["saveRoot"] = root, ["producerRunId"] = save, ["sourceSha256"] = sha, ["commit"] = commit, ["dllSha256"] = dll,
                ["declaredOperations"] = "[\"native-menu-load\"]", ["pair.riderId"] = "r", ["pair.mountId"] = "h", ["pair.profileId"] = "p" };
            var state = new Dictionary<string, string> { ["runId"] = load, ["token"] = token, ["phase"] = "prepared", ["mode"] = "no-save-v1", ["startupSmokeScenario"] = request.Scenario };
            var pinned = new Dictionary<string, string> { ["runId"] = load, ["transactionToken"] = token, ["scenario"] = request.Scenario, ["commit"] = commit, ["dllSha256"] = dll };
            var launch = new Dictionary<string, string> { ["runId"] = load, ["scenario"] = request.Scenario, ["stage"] = "waiting-for-game-result", ["kingmakerProcessId"] = "4242" };
            Func<Dictionary<string, string>, Func<string, string>> read = record => record == null ? (Func<string, string>)null : name => record.TryGetValue(name, out var value) ? value : null;
            Func<Dictionary<string, string>, Dictionary<string, string>, Dictionary<string, string>, bool> taken = (a, b, c) => BearBoarColdCustody.Refusal(request, root, read(a), read(b), read(c), read(launch), 4242) == null;
            TestRunner.True(taken(owner, state, pinned), "The run's own root was refused.");
            TestRunner.True(!taken(null, state, pinned) && !taken(owner, null, pinned) && !taken(owner, state, null), "A root without its records was taken.");
            TestRunner.True(BearBoarColdCustody.Refusal(request, root, read(owner), read(state), read(pinned), null, 4242) != null, "A load nobody waits for was taken.");
            launch["stage"] = "launcher-error-waiting-for-process-exit"; TestRunner.True(!taken(owner, state, pinned), "A load after a launcher's error was taken."); launch["stage"] = "waiting-for-game-result";
            foreach (var record in new[] { owner, state, pinned, launch })
                foreach (var name in record.Keys.ToArray())
                    foreach (var other in new[] { "other", null })
                    {
                        var kept = record[name]; record[name] = other;
                        TestRunner.True(!taken(owner, state, pinned), "Another " + name + " was taken.");
                        record[name] = kept;
                    }
        }

        private static void IsolatedCampaignCold()
        {
            using (var run = new IsolatedRun("cav-cold-1"))
            {
                var campaign = Guid.NewGuid().ToString();
                var path = Path.Combine(run.Root, "Manual_1_KMC_CAV.zks");
                File.WriteAllText(path, "the created campaign's verified Manual");
                var sha = Hash(path);
                Func<string, string, PersistenceSaveAuthorization> cold = (id, hash) => PersistenceSaveAuthorization.ForIsolatedCampaignCold(run.RunRoot, run.RunId,
                    "Manual_1_KMC_CAV.zks", "KMC_CAV", Area, hash, id, "Native Hero");
                var guard = cold(campaign, sha);
                TestRunner.True(guard.IsIsolatedCampaignCold && !guard.IsIsolatedCampaign && guard.MatchesIsolatedCampaignColdPlan("Manual_1_KMC_CAV.zks", sha, campaign),
                    "The exact cold plan was not admitted.");
                TestRunner.True(!guard.MatchesIsolatedCampaignColdPlan("Manual_1_KMC_CAV.zks", new string('9', 64), campaign) &&
                    !guard.MatchesIsolatedCampaignColdPlan("Manual_1_KMC_CAV.zks", sha, Guid.NewGuid().ToString()), "Another hash or campaign matched the cold plan.");
                TestRunner.True(!guard.MatchesLoadedIsolatedCampaignColdPlan("Manual_1_KMC_CAV.zks", sha, campaign),
                    "The combat fixture was admitted before its native load.");
                var load = new RuntimeSaveTarget { FileName = "Manual_1_KMC_CAV.zks", FullPath = path, InternalName = "KMC_CAV", SaveType = "Manual", GameId = campaign, GameName = "Native Hero", Area = Area };
                var foreign = new RuntimeSaveTarget { FileName = "Manual_1_KMC_CAV.zks", FullPath = path, InternalName = "KMC_CAV", SaveType = "Manual", GameId = Guid.NewGuid().ToString(), GameName = "Native Hero", Area = Area };
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Load, foreign, run.Root) != null, "A load of another campaign's identity was admitted.");
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, load, run.Root) != null, "A cold reload admitted a write.");
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Load, load, run.Root) == null, "The pinned copy's one load was refused.");
                TestRunner.True(!guard.MatchesIsolatedCampaignColdPlan("Manual_1_KMC_CAV.zks", sha, campaign) &&
                    guard.MatchesLoadedIsolatedCampaignColdPlan("Manual_1_KMC_CAV.zks", sha, campaign) &&
                    !guard.MatchesLoadedIsolatedCampaignColdPlan("another.zks", sha, campaign) &&
                    !guard.MatchesLoadedIsolatedCampaignColdPlan("Manual_1_KMC_CAV.zks", new string('9', 64), campaign) &&
                    !guard.MatchesLoadedIsolatedCampaignColdPlan("Manual_1_KMC_CAV.zks", sha, Guid.NewGuid().ToString()),
                    "Post-load fixture admission must require one exact read and zero writes to the same campaign.");
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Load, load, run.Root) != null, "A second load was admitted.");
                // Misuse: a sentinel or empty campaign, another run's root, a stale stash, an extra file, other bytes.
                MustThrow(() => cold(PersistenceSaveAuthorization.IsolatedCampaignSentinelPrefix + run.RunId, sha));
                MustThrow(() => cold(Guid.Empty.ToString(), sha));
                MustThrow(() => cold("not-a-guid", sha));
                MustThrow(() => cold(campaign, new string('9', 64)));
                MustThrow(() => PersistenceSaveAuthorization.ForIsolatedCampaignCold(run.RunRoot, "another-run", "Manual_1_KMC_CAV.zks", "KMC_CAV", Area, sha, campaign, "Native Hero"));
                File.WriteAllText(Path.Combine(run.Areas, "stale.dat"), "stale");
                MustThrow(() => cold(campaign, sha));
                File.Delete(Path.Combine(run.Areas, "stale.dat"));
                File.WriteAllText(Path.Combine(run.Root, "Manual_7_human.zks"), "not the run's");
                MustThrow(() => cold(campaign, sha));
                File.Delete(Path.Combine(run.Root, "Manual_7_human.zks"));
            }
        }

        private static void IsolatedCampaignWrites()
        {
            using (var run = new IsolatedRun("cav-create-2"))
            {
                var guard = PersistenceSaveAuthorization.ForIsolatedCampaign(run.RunRoot, run.RunId, new[] { IsolatedAuto(), IsolatedManual() }, 2);
                var minted = Guid.NewGuid().ToString();
                Func<string, string, string, RuntimeSaveTarget> target = (leaf, type, id) => new RuntimeSaveTarget { FileName = leaf,
                    FullPath = Path.Combine(run.Root, leaf), InternalName = type == "Auto" ? "Autosave" : "KMC_CAV", SaveType = type,
                    GameId = id, GameName = "Native Hero", Area = type == "Auto" ? null : Area };
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, target("Auto_1.zks", "Auto", minted), run.Root) != null,
                    "A write was admitted before the native new game opened its window.");
                guard.OpenBootstrapWindow();
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, target("Auto_1.zks", "Auto", IsolatedPrefix + run.RunId), run.Root) != null,
                    "The sentinel identity was admitted as a campaign.");
                var auto = target("Auto_1.zks", "Auto", minted);
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, auto, run.Root) == null, "The engine-minted first autosave was refused.");
                TestRunner.Equal(minted, guard.BootstrapGameId, "The frozen identity differs from the native one.");
                using (var lease = guard.BeginWrite(auto, run.Root))
                {
                    File.WriteAllText(auto.FullPath, "the native first autosave");
                    lease.Complete();
                }
                // A completed archive of the campaign itself is still never loadable: the mode admits no load.
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Load, auto, run.Root) != null && guard.Validate(RuntimeSaveOperation.Load, auto, run.Root) != null,
                    "A completed isolated archive was admitted for loading.");
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, target("Manual_1_KMC_CAV.zks", "Manual", Guid.NewGuid().ToString()), run.Root) != null,
                    "A second campaign's Manual was admitted after the freeze.");
                var outside = target("Manual_1_KMC_CAV.zks", "Manual", minted); outside.FullPath = Path.Combine(run.RunRoot, outside.FileName);
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, outside, run.Root) != null, "A write outside the owned root was admitted.");
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, target("Manual_9_other.zks", "Manual", minted), run.Root) != null, "An undeclared leaf was admitted.");
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, target("Manual_1_KMC_CAV.zks", "Manual", minted), run.Root) == null,
                    "The campaign's own Manual was refused.");
                TestRunner.True(guard.AuthorizeNativeRequest(RuntimeSaveOperation.Write, target("Manual_1_KMC_CAV.zks", "Manual", minted), run.Root) != null,
                    "A write beyond the declared count was admitted.");
                TestRunner.Equal(2, guard.AdmittedNativeWriteRequests, "Write count changed.");
            }
        }

        // The engine mints every archive path from Unity's forward-slash persistent data
        // path joined with backslashes. An isolated run that hands the engine its root in
        // that spelling must still be admitted for the same owned files, and nothing else.
        private static void EngineShapedSpelling()
        {
            using (var files = new Files())
            {
                var guard = files.Guard(Entry("Manual"), Entry("Quick"));
                var parent = KingmakerMountedCombat.Integration.NativeArchiveReplacementPath.EngineShapedParent(files.Root);
                var observedRoot = Path.Combine(parent, "Saved Games");
                TestRunner.True(parent.IndexOf('/') >= 0 && observedRoot.IndexOf('\\') >= 0 && observedRoot != files.Root &&
                    Path.GetFullPath(observedRoot) == files.Root, "Fixture does not reproduce the engine's mixed-separator root.");
                foreach (var type in new[] { "Manual", "Quick" })
                {
                    var target = files.Target(type);
                    target.FullPath = Path.Combine(observedRoot, target.FileName);
                    TestRunner.Equal<string>(null, guard.Validate(RuntimeSaveOperation.Write, target, observedRoot), "engine-shaped " + type);
                }
                var elsewhere = files.Target("Manual");
                elsewhere.FullPath = Path.Combine(Path.Combine(parent, "Elsewhere"), elsewhere.FileName);
                Reject(guard, elsewhere, observedRoot);
                var rootRelative = files.Target("Manual");
                rootRelative.FullPath = files.Root.Substring(2) + "\\" + rootRelative.FileName;
                Reject(guard, rootRelative, observedRoot);
                var driveRelative = files.Target("Manual");
                driveRelative.FullPath = files.Root.Substring(0, 2) + driveRelative.FileName;
                Reject(guard, driveRelative, observedRoot);
                TestRunner.True(guard.Validate(RuntimeSaveOperation.Write, files.Target("Manual"), observedRoot.Replace("Saved Games", "Other Games")) != null,
                    "An engine-shaped spelling of another root was accepted.");
            }
        }

        // SaveRoutine sets Player.SavedInArea before PrepareSave copies it into
        // SaveInfo.Area, so the one save admitted across an authored transfer
        // still carries the departure area while it commits in the destination.
        // Both endpoints must be declared, and nothing else may widen.
        private static void TransitionEndpoints()
        {
            using (var files = new Files())
            {
                const string destination = "fedcba9876543210fedcba9876543210";
                const string foreign = "99999999999999999999999999999999";
                var spanning = Entry("Manual");
                spanning.Area = destination; spanning.AdmissionArea = Area;
                var guard = files.Guard2(spanning, Area, destination);
                var admitted = files.Target("Manual"); admitted.Area = Area;
                TestRunner.True(guard.Validate(RuntimeSaveOperation.Write, admitted, files.Root) == null,
                    "Declared departure endpoint rejected at the admission boundary.");
                var committed = files.Target("Manual"); committed.Area = destination;
                TestRunner.True(guard.Validate(RuntimeSaveOperation.Write, committed, files.Root) == null,
                    "Declared destination endpoint rejected at the commit boundary.");
                var other = files.Target("Manual"); other.Area = foreign;
                Reject(guard, other, files.Root);

                // A single-area leaf keeps the unchanged exact contract.
                var pinned = Entry("Manual"); pinned.Area = destination;
                var pinnedGuard = files.Guard2(pinned, Area, destination);
                Reject(pinnedGuard, admitted, files.Root);

                // No transfer declared, a third area, a read-only leaf, or an
                // aliased pair may not produce a two-area entry.
                var undeclared = Entry("Manual"); undeclared.Area = destination; undeclared.AdmissionArea = Area;
                MustThrow(() => files.Guard(undeclared));
                var outside = Entry("Manual"); outside.Area = destination; outside.AdmissionArea = foreign;
                MustThrow(() => files.Guard2(outside, Area, destination));
                var readOnly = Entry("Manual"); readOnly.Area = destination; readOnly.AdmissionArea = Area;
                readOnly.Writable = false;
                MustThrow(() => files.Guard2(readOnly, Area, destination));
                var aliased = Entry("Manual"); aliased.Area = destination; aliased.AdmissionArea = Area;
                MustThrow(() => files.Guard2(aliased, destination, destination));
            }
        }

        // F4 dungeon entry: the native entrance's after-entry Auto is admitted while the party is still in the hub (the
        // declared transfer's target) and commits on the floor the transfer left from. The one leaf spans exactly those two
        // areas in that order; its write lease opens only in the committed area, and no other leaf or area is admitted.
        private static void ReversedTransitionEndpoints()
        {
            using (var files = new Files())
            {
                const string hub = "fedcba9876543210fedcba9876543210";
                const string foreign = "99999999999999999999999999999999";
                var auto = Entry("Auto"); auto.Area = Area; auto.AdmissionArea = hub;
                var guard = files.Guard2(auto, Area, hub);
                var admitted = files.Target("Auto"); admitted.Area = hub;
                TestRunner.True(guard.Validate(RuntimeSaveOperation.Write, admitted, files.Root) == null,
                    "Hub admission of the declared after-entry leaf rejected.");
                var committed = files.Target("Auto"); committed.Area = Area;
                TestRunner.True(guard.Validate(RuntimeSaveOperation.Write, committed, files.Root) == null,
                    "Floor commit of the declared after-entry leaf rejected.");
                var other = files.Target("Auto"); other.Area = foreign;
                Reject(guard, other, files.Root);
                // The write lease commits on the floor only, never in the hub it was admitted in.
                MustThrow(() => guard.BeginWrite(admitted, files.Root).Dispose());
                using (guard.BeginWrite(committed, files.Root)) { }
                // No undeclared leaf: a second Auto or a Manual is refused in either area.
                var manual = files.Target("Manual"); manual.Area = Area;
                Reject(guard, manual, files.Root);
                var hubManual = files.Target("Manual"); hubManual.Area = hub;
                Reject(guard, hubManual, files.Root);
                var second = files.Target("Auto"); second.Area = Area; second.FileName = "Auto_2.zks"; second.FullPath = Path.Combine(files.Root, "Auto_2.zks");
                Reject(guard, second, files.Root);
            }
        }

        // The foreign-header derivative: campaign B's own archive is declared as
        // a completed read-only leaf carrying B's exact identity. It admits a
        // load of exactly that identity, never the fixture's, never a write,
        // and no other shape may carry a foreign identity.
        private static void ForeignIdentity()
        {
            using (var files = new Files())
            {
                const string foreignId = "5d0d6b8e-1b7a-4d0f-9d0b-3f4c2a1e9c77";
                var foreign = Entry("Manual");
                foreign.FileName = "Manual_812_KMC_P06.zks"; foreign.InternalName = "KMC_B"; foreign.Writable = false;
                var path = Path.Combine(files.Root, foreign.FileName);
                File.WriteAllText(path, "campaign B archive bytes");
                foreign.InitialSha256 = Hash(path);
                foreign.ForeignGameId = foreignId; foreign.ForeignGameName = "Newcomer";
                var guard = files.Guard(Entry("Manual"), foreign);
                var target = new RuntimeSaveTarget { FileName = foreign.FileName, FullPath = path, InternalName = "KMC_B",
                    SaveType = "Manual", GameId = foreignId, GameName = "Newcomer", Area = Area };
                TestRunner.Equal<string>(null, guard.Validate(RuntimeSaveOperation.Load, target, files.Root), "Declared foreign identity load refused.");
                Reject(guard, target, files.Root);
                TestRunner.True(guard.Validate(RuntimeSaveOperation.Delete, target, files.Root) != null, "Foreign leaf rotation allowed.");
                var asFixture = new RuntimeSaveTarget { FileName = foreign.FileName, FullPath = path, InternalName = "KMC_B",
                    SaveType = "Manual", GameId = "campaign", GameName = "fixture campaign", Area = Area };
                TestRunner.True(guard.Validate(RuntimeSaveOperation.Load, asFixture, files.Root) != null, "Foreign leaf admitted the fixture identity.");
                var otherName = new RuntimeSaveTarget { FileName = foreign.FileName, FullPath = path, InternalName = "KMC_B",
                    SaveType = "Manual", GameId = foreignId, GameName = "Other", Area = Area };
                TestRunner.True(guard.Validate(RuntimeSaveOperation.Load, otherName, files.Root) != null, "Foreign leaf admitted another campaign name.");
                var fixtureTarget = files.Target("Manual");
                fixtureTarget.GameId = foreignId; fixtureTarget.GameName = "Newcomer";
                Reject(guard, fixtureTarget, files.Root);
                // A writable, empty, bootstrap or fixture-identity foreign leaf is refused outright.
                var writable = Entry("Manual"); writable.ForeignGameId = foreignId; writable.ForeignGameName = "Newcomer";
                MustThrow(() => files.Guard(writable));
                var sameAsFixture = Entry("Manual"); sameAsFixture.Writable = false; sameAsFixture.InitialSha256 = Hash(path);
                sameAsFixture.FileName = foreign.FileName; sameAsFixture.ForeignGameId = "campaign"; sameAsFixture.ForeignGameName = "fixture campaign";
                MustThrow(() => files.Guard(sameAsFixture));
                var nameless = Entry("Manual"); nameless.Writable = false; nameless.InitialSha256 = Hash(path);
                nameless.FileName = foreign.FileName; nameless.ForeignGameId = foreignId;
                MustThrow(() => files.Guard(nameless));
                var notGuid = Entry("Manual"); notGuid.Writable = false; notGuid.InitialSha256 = Hash(path);
                notGuid.FileName = foreign.FileName; notGuid.ForeignGameId = "minted"; notGuid.ForeignGameName = "Newcomer";
                MustThrow(() => files.Guard(notGuid));
            }
        }
        private static void QueuedRequests()
        {
            using (var files = new Files())
            {
                var entries = Enumerable.Range(0, 3).Select(i => new PersistenceSaveEntry {
                    FileName = "Manual_" + (300 + i) + "_queued_" + i + ".zks", InternalName = "queued " + i,
                    SaveType = "Manual", Area = Area, Writable = true }).ToArray();
                var guard = files.Guard(entries);
                for (var i = 0; i < entries.Length; i++)
                {
                    var predicted = files.Target("Manual");
                    predicted.InternalName = entries[i].InternalName;
                    predicted.FileName = "Manual_300_queued_" + i + ".zks";
                    predicted.FullPath = Path.Combine(files.Root, predicted.FileName);
                    var request = guard.ProjectNewRequest(predicted, files.Root);
                    TestRunner.Equal(entries[i].FileName, request.FileName, "Queue creation guessed another native slot.");
                    TestRunner.True(guard.Validate(RuntimeSaveOperation.Write, request, files.Root) == null, "Exact unallocated request rejected.");
                    TestRunner.True(guard.Validate(RuntimeSaveOperation.Load, request, files.Root) != null, "Projection invented completed bytes.");
                    if (i > 0) MustThrow(() => guard.BeginWrite(predicted, files.Root));
                    using (var lease = guard.BeginWrite(request, files.Root))
                    {
                        File.WriteAllText(request.FullPath, "owned queued complete " + i);
                        lease.Complete();
                    }
                    guard.AssertReadableArchive(request.FullPath);
                }
                TestRunner.Equal(3, Directory.GetFiles(files.Root).Length, "Unexpected queue alias created.");
            }
        }

        private static void ProjectionBoundaries()
        {
            using (var files = new Files())
            {
                var entry = Entry("Manual"); entry.FileName = "Manual_302_owned.zks";
                var guard = files.Guard(entry);
                var target = files.Target("Manual");
                target.FullPath = Path.Combine(files.RunRoot, target.FileName);
                MustThrow(() => guard.ProjectNewRequest(target, files.Root));
                target = files.Target("Manual");
                MustThrow(() => guard.ProjectNewRequest(target, files.RunRoot));
                target.GameId = "another campaign";
                MustThrow(() => guard.ProjectNewRequest(target, files.Root));
                target = files.Target("Manual"); target.InternalName = "KMC_unlisted";
                Reject(guard, guard.ProjectNewRequest(target, files.Root), files.Root);
                target = files.Target("Manual"); target.SaveType = "Quick";
                Reject(guard, guard.ProjectNewRequest(target, files.Root), files.Root);
                target = files.Target("Manual"); target.Area = new string('f', 32);
                Reject(guard, guard.ProjectNewRequest(target, files.Root), files.Root);
            }
        }

        private static void ProjectionOwnership()
        {
            using (var files = new Files())
            {
                var entry = Entry("Manual"); entry.FileName = "Manual_302_owned.zks";
                var guard = files.Guard(entry);
                var predicted = files.Target("Manual");
                var actual = guard.ProjectNewRequest(predicted, files.Root);
                using (guard.BeginWrite(actual, files.Root))
                    Reject(guard, guard.ProjectNewRequest(predicted, files.Root), files.Root);
                File.WriteAllText(actual.FullPath, "unowned outside creation");
                MustThrow(() => guard.ProjectNewRequest(predicted, files.Root));
            }
            using (var files = new Files())
            {
                var entry = Entry("Manual"); entry.FileName = "Manual_302_owned.zks"; entry.Writable = false;
                var guard = files.Guard(entry);
                Reject(guard, guard.ProjectNewRequest(files.Target("Manual"), files.Root), files.Root);
            }
        }

        private static void AmbiguousProjection()
        {
            using (var files = new Files())
            {
                var first = Entry("Manual"); first.FileName = "Manual_301_owned.zks";
                var second = Entry("Manual"); second.FileName = "Manual_302_owned.zks";
                var guard = files.Guard(first, second);
                var native = files.Target("Manual");
                TestRunner.True(ReferenceEquals(native, guard.ProjectNewRequest(native, files.Root)), "Ambiguous request guessed a destination.");
                Reject(guard, native, files.Root);
            }
        }

        private static void StagingCleanup()
        {
            using (var files = new Files())
            {
                var target = files.Target("Manual");
                var guard = files.Guard(Entry("Manual"));
                using (var write = guard.BeginWrite(target, files.Root))
                {
                    write.ClearStaging();
                    File.WriteAllText(target.FullPath, "partial owned archive");
                    write.ClearStaging();
                    TestRunner.True(!File.Exists(target.FullPath), "partial staging remained");
                    File.WriteAllText(target.FullPath, "complete owned archive");
                    write.Complete();
                    MustThrow(() => write.ClearStaging());
                }
                var complete = Hash(target.FullPath);
                using (var write = guard.BeginWrite(target, files.Root))
                    MustThrow(() => write.ClearStaging());
                TestRunner.Equal(complete, Hash(target.FullPath), "completed input lost through initial cleanup");
                File.WriteAllText(target.FullPath, "outside replacement");
                MustThrow(() => guard.DeleteCompletedStaging(target.FullPath));
                File.WriteAllText(target.FullPath, "complete owned archive");
                guard.DeleteCompletedStaging(target.FullPath);
                TestRunner.True(!File.Exists(target.FullPath), "completed staging cleanup failed");
                MustThrow(() => guard.AssertReadableArchive(target.FullPath));
                using (guard.BeginWrite(target, files.Root)) { }
            }
        }

        private static void ReplacementCommit()
        {
            foreach (var type in new[] { "Manual", "Quick", "Auto" })
            using (var files = new Files())
            {
                var original = Entry(type);
                var staged = Entry(type); staged.FileName = type + "_2_owned.zks";
                File.WriteAllText(Path.Combine(files.Root, original.FileName), "previous complete guard surrogate");
                File.WriteAllText(Path.Combine(files.Root, staged.FileName), "next complete guard surrogate");
                original.InitialSha256 = Hash(Path.Combine(files.Root, original.FileName));
                staged.InitialSha256 = Hash(Path.Combine(files.Root, staged.FileName));
                var expected = staged.InitialSha256;
                var guard = files.Guard(original, staged);
                var source = Path.Combine(files.Root, staged.FileName);
                var destination = Path.Combine(files.Root, original.FileName);
                using (var replacement = guard.BeginReplacement(source, destination))
                {
                    MustThrow(() => guard.AssertReadableArchive(destination));
                    MustThrow(() => guard.BeginReplacement(source, destination));
                    File.Replace(source, destination, null);
                    replacement.Complete();
                    MustThrow(() => replacement.Complete());
                }
                TestRunner.Equal(expected, Hash(destination), "exact completed archive became the native slot");
                guard.AssertReadableArchive(destination);
                MustThrow(() => guard.AssertReadableArchive(source));
                var next = files.Target(type); next.FileName = staged.FileName; next.FullPath = source;
                using (var write = guard.BeginWrite(next, files.Root))
                {
                    File.WriteAllText(source, "later completed guard surrogate"); write.Complete();
                }
                using (var replacement = guard.BeginReplacement(source, destination))
                { File.Replace(source, destination, null); replacement.Complete(); }
                guard.AssertReadableArchive(destination);
            }
        }

        private static void ReplacementFailure()
        {
            using (var files = new Files())
            {
                var original = Entry("Manual");
                var staged = Entry("Manual"); staged.FileName = "Manual_2_owned.zks";
                var source = Path.Combine(files.Root, staged.FileName);
                var destination = Path.Combine(files.Root, original.FileName);
                File.WriteAllText(destination, "last good");
                File.WriteAllText(source, "next complete");
                original.InitialSha256 = Hash(destination); staged.InitialSha256 = Hash(source);
                var guard = files.Guard(original, staged);
                using (var replacement = guard.BeginReplacement(source, destination))
                using (var held = new FileStream(destination, FileMode.Open, FileAccess.Read, FileShare.Read))
                    MustThrow(() => File.Replace(source, destination, null));
                TestRunner.Equal(original.InitialSha256, Hash(destination), "failed native replacement preserves last-good bytes");
                TestRunner.Equal(staged.InitialSha256, Hash(source), "failed replacement retains its complete staging bytes");
                guard.AssertReadableArchive(destination); guard.AssertReadableArchive(source);
                // A canceled lease also leaves both prior identities readable.
                using (guard.BeginReplacement(source, destination)) { }
                guard.AssertReadableArchive(destination); guard.AssertReadableArchive(source);
            }
        }

        private static void ReplacementBoundaries()
        {
            using (var files = new Files())
            {
                var original = Entry("Manual"); original.Writable = false;
                var staged = Entry("Manual"); staged.FileName = "Manual_2_owned.zks";
                var foreign = Entry("Quick");
                foreach (var entry in new[] { original, staged, foreign })
                {
                    var path = Path.Combine(files.Root, entry.FileName);
                    File.WriteAllText(path, entry.FileName);
                    entry.InitialSha256 = Hash(path);
                }
                var guard = files.Guard(original, staged, foreign);
                var source = Path.Combine(files.Root, staged.FileName);
                var destination = Path.Combine(files.Root, original.FileName);
                MustThrow(() => guard.BeginReplacement(source, destination));
                MustThrow(() => guard.BeginReplacement(source, Path.Combine(files.Root, foreign.FileName)));
                MustThrow(() => guard.BeginReplacement(source, source));
                MustThrow(() => guard.BeginReplacement(source, Path.Combine(files.RunRoot, original.FileName)));
                MustThrow(() => guard.BeginReplacement(source, Path.Combine(files.Root, "..", "Saved Games", original.FileName)));
                MustThrow(() => guard.BeginReplacement(source, Path.Combine(files.Root, "KMC_unowned.zks")));
                guard.AssertReadableArchive(destination);
            }
        }

        private static void NativeTypes()
        {
            using (var files = new Files())
            {
                var entries = new[] { Entry("Manual"), Entry("Quick"), Entry("Auto") };
                var guard = files.Guard(entries);
                entries[0].InternalName = "mutated input";
                foreach (var type in new[] { "Manual", "Quick", "Auto" })
                    TestRunner.Equal<string>(null, guard.Validate(RuntimeSaveOperation.Write, files.Target(type), files.Root), type);
                var target = files.Target("Manual");
                target.SaveType = "IronMan";
                Reject(guard, target, files.Root);
            }
        }

        private static void ForeignTargets()
        {
            using (var files = new Files())
            {
                var guard = files.Guard(Entry("Manual"));
                Action<Action<RuntimeSaveTarget>> check = change =>
                {
                    var target = files.Target("Manual"); change(target); Reject(guard, target, files.Root);
                };
                check(t => t.GameId = "foreign");
                check(t => t.Area = "foreign");
                check(t => t.GameName = "foreign");
                check(t => t.FileName = "KMC_unowned.zks");
                check(t => t.InternalName = "KMC_arbitrary");
                check(t => t.FullPath = Path.Combine(files.Root, "..", "Saved Games", t.FileName));
                check(t => t.FullPath += ":stream");
                check(t => t.FullPath = Path.Combine(files.RunRoot, t.FileName));
                Reject(guard, files.Target("Manual"), files.RunRoot);
            }
        }

        private static void Baseline()
        {
            using (var files = new Files())
            {
                var entry = Entry("Manual"); entry.InternalName = "kmc_automation_baseline";
                MustThrow(() => files.Guard(entry));
                entry = Entry("Manual"); entry.FileName = "copy_KMC_AUTOMATION_BASELINE.zks";
                MustThrow(() => files.Guard(entry));
                entry = Entry("Manual"); entry.InitialSha256 = BaselineHash;
                MustThrow(() => files.Guard(entry));
            }
        }

        private static void Existing()
        {
            using (var files = new Files())
            {
                var entry = Entry("Manual");
                File.WriteAllText(Path.Combine(files.Root, entry.FileName), "ambiguous");
                MustThrow(() => files.Guard(entry));
                entry.InitialSha256 = Hash(Path.Combine(files.Root, entry.FileName));
                File.WriteAllText(Path.Combine(files.Root, "unowned.zks"), "foreign");
                MustThrow(() => files.Guard(entry));
                File.Delete(Path.Combine(files.Root, "unowned.zks"));
                MustThrow(() => files.Guard(entry, entry));
            }
        }

        private static void ActualBytes()
        {
            using (var files = new Files())
            {
                var guard = files.Guard(Entry("Manual"));
                var target = files.Target("Manual");
                TestRunner.True(guard.Validate(RuntimeSaveOperation.Load, target, files.Root) != null, "Missing archive loaded.");
                using (var write = guard.BeginWrite(target, files.Root))
                {
                    MustThrow(() => write.Complete());
                    MustThrow(() => guard.BeginWrite(target, files.Root));
                    File.WriteAllText(target.FullPath, "completed native archive surrogate for guard only");
                    TestRunner.True(guard.Validate(RuntimeSaveOperation.Load, target, files.Root) != null,
                        "Partial archive became loadable before commit.");
                    // COMPONENT evidence only; native adapter must observe actual commit.
                    write.Complete();
                    MustThrow(() => write.Complete());
                }
                TestRunner.Equal<string>(null, guard.Validate(RuntimeSaveOperation.Load, target, files.Root), "Completed bytes rejected.");
            }
        }

        private static void ReadOnly()
        {
            using (var files = new Files())
            {
                var target = files.Target("Manual");
                File.WriteAllText(target.FullPath, "fixture");
                var entry = Entry("Manual"); entry.InitialSha256 = Hash(target.FullPath); entry.Writable = false;
                var guard = files.Guard(entry);
                TestRunner.Equal<string>(null, guard.Validate(RuntimeSaveOperation.Load, target, files.Root), "Read-only fixture load failed.");
                Reject(guard, target, files.Root);
                TestRunner.True(guard.Validate(RuntimeSaveOperation.Delete, target, files.Root) != null, "Fixture rotation allowed.");
                File.WriteAllText(target.FullPath, "new external bytes");
                TestRunner.True(guard.Validate(RuntimeSaveOperation.Load, target, files.Root) != null, "External mutation silently admitted.");
            }
        }

        private static void ReadArchiveScope()
        {
            using (var files = new Files())
            {
                var target = files.Target("Manual");
                File.WriteAllText(target.FullPath, "owned archive");
                var entry = Entry("Manual"); entry.InitialSha256 = Hash(target.FullPath);
                entry.Writable = false;
                var guard = files.Guard(entry);
                guard.AssertReadableArchive(target.FullPath);
                MustThrow(() => guard.AssertReadableArchive(Path.Combine(files.RunRoot, entry.FileName)));
                File.WriteAllText(target.FullPath, "outside mutation");
                MustThrow(() => guard.AssertReadableArchive(target.FullPath));
            }
        }

        private static void HardLinks()
        {
            using (var files = new Files())
            {
                var target = files.Target("Manual");
                var other = Path.Combine(files.RunRoot, "owned-link-source");
                File.WriteAllText(other, "owned hardlink test");
                if (!CreateHardLink(target.FullPath, other, IntPtr.Zero))
                    throw new InvalidOperationException("Hardlink regression setup failed: " + Marshal.GetLastWin32Error());
                var entry = Entry("Manual"); entry.InitialSha256 = Hash(target.FullPath);
                MustThrow(() => files.Guard(entry));
            }
        }

        private static PersistenceSaveEntry Entry(string type) => new PersistenceSaveEntry
        { FileName = type + "_1_owned.zks", InternalName = "owned " + type, SaveType = type, Area = Area, Writable = true };
        private static void Reject(PersistenceSaveAuthorization guard, RuntimeSaveTarget target, string root)
        { TestRunner.True(guard.Validate(RuntimeSaveOperation.Write, target, root) != null, "Unsafe target accepted."); }
        private static void MustThrow(Action action)
        {
            var thrown = false;
            try { action(); } catch (ArgumentException) { thrown = true; }
            catch (IOException) { thrown = true; } catch (InvalidOperationException) { thrown = true; }
            TestRunner.True(thrown, "Unsafe operation did not fail closed.");
        }
        private static string Hash(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        private sealed class Files : IDisposable
        {
            internal readonly string RunRoot;
            internal readonly string Root;
            internal Files()
            {
                var lab = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", ".."));
                RunRoot = Path.Combine(lab, "analysis-cache", "chunk5-guard-tests", Guid.NewGuid().ToString("N"));
                Root = Path.Combine(RunRoot, "Saved Games");
                Directory.CreateDirectory(Root);
            }
            internal PersistenceSaveAuthorization Guard(params PersistenceSaveEntry[] entries) =>
                new PersistenceSaveAuthorization(RunRoot, "campaign", "fixture campaign", BaselineHash, entries);
            internal PersistenceSaveAuthorization Guard2(PersistenceSaveEntry entry, string source, string target) =>
                new PersistenceSaveAuthorization(RunRoot, "campaign", "fixture campaign", BaselineHash,
                    new[] { entry }, source, target);
            internal RuntimeSaveTarget Target(string type) => new RuntimeSaveTarget
            {
                FileName = Entry(type).FileName, FullPath = Path.Combine(Root, Entry(type).FileName),
                InternalName = Entry(type).InternalName, SaveType = type, GameId = "campaign",
                GameName = "fixture campaign", Area = Area
            };
            public void Dispose()
            {
                // Delete only explicit files in this unique owned test directory.
                foreach (var file in Directory.GetFiles(Root)) File.Delete(file);
                Directory.Delete(Root);
                foreach (var file in Directory.GetFiles(RunRoot)) File.Delete(file);
                Directory.Delete(RunRoot);
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateHardLink(string path, string existing, IntPtr attributes);
    }
}