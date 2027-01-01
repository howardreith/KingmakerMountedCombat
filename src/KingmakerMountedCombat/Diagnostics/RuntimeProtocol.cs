using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace KingmakerMountedCombat.Diagnostics
{
    public sealed class RuntimeRequest
    {
        public const int CurrentSchemaVersion = 1;
        public const int SaveBackedSchemaVersion = 2;
        public const string WorkingSaveName = "KMC_AUTOMATION_WORKING";
        public const string BaselineSaveName = "KMC_AUTOMATION_BASELINE";
        public const string ManualReviewScenario = "manual-visual-review";
        // The Cavalier's lab-only private publication scenario (Cavalier Sprint 01 bond): a schema-v1 no-save main-menu run.
        public const string CavalierPublicationScenario = "cavalier-private-publication";

        // The same run with the class kept listed while the native creation screen is open, for the pictures of the three outfits.
        public const string CavalierOutfitScenario = "cavalier-outfit-photo";

        public static bool IsCavalierPublicationScenario(string scenario) =>
            string.Equals(scenario, CavalierPublicationScenario, StringComparison.Ordinal) || string.Equals(scenario, CavalierOutfitScenario, StringComparison.Ordinal);
        // Cavalier native milestone: the lab-only creation of one disposable native campaign with zero input saves, isolated in the
        // run's own root (a no-save request: it carries no fixture, archive or save access; its isolation is its own).
        public const string CavalierIsolatedCreateScenario = "cavalier-isolated-create";
        // The Paw case of the same isolated create route, explicitly selected by its own scenario name (its own request, reader and
        // expectation): the halfling Paw hire and its native advancement instead of the human pair.
        public const string CavalierIsolatedPawScenario = "cavalier-isolated-paw";
        // The Paladin case (two halfling Paladin 5 owners: a dog continued by Paw, a Horse refused by Paw and a cancelled Sword preview).
        public const string CavalierIsolatedPaladinScenario = "cavalier-isolated-paladin";
        public static bool IsCavalierIsolatedCreateScenario(string scenario) =>
            string.Equals(scenario, CavalierIsolatedCreateScenario, StringComparison.Ordinal) || IsCavalierIsolatedPawScenario(scenario) ||
            IsCavalierIsolatedPaladinScenario(scenario) || CavalierPublic.IsCreate(scenario);
        public static bool IsCavalierIsolatedPaladinScenario(string scenario) =>
            string.Equals(scenario, CavalierIsolatedPaladinScenario, StringComparison.Ordinal);
        public static bool IsCavalierIsolatedPawScenario(string scenario) =>
            string.Equals(scenario, CavalierIsolatedPawScenario, StringComparison.Ordinal);
        // Its cold reload: a fresh process loads an ordinary copy of that run's verified Manual from its own isolated root.
        public const string CavalierIsolatedColdScenario = "cavalier-isolated-cold";
        public const string CavalierChallengeFixtureScenario = "cavalier-challenge-fixture";
        public const string CavalierChallengeTypesScenario = "cavalier-challenge-types";
        public static bool IsCavalierStrike(string scenario) =>
            scenario == "cavalier-strike-low" ||
            scenario == "cavalier-strike-base" ||
            scenario == "cavalier-strike-high" ||
            scenario == "cavalier-strike-rider" ||
            scenario == "cavalier-strike-horse" || scenario == "cavalier-strike-stop" || scenario == "cavalier-strike-pounce" || scenario == "cavalier-strike-miss" || scenario == StrikeSave ||
            scenario == "cavalier-strike-dual" || scenario == "cavalier-strike-company" ||
            scenario == "cavalier-strike-ranger" || scenario == "cavalier-strike-foot" || scenario == CavalierBannerChargeScenario;
        public const string CavalierChallengeMountedScenario = "cavalier-challenge-mounted";
        public const string CavalierChallengeRulesScenario = "cavalier-challenge-rules";
        public const string CavalierDemandingOverlapScenario = "cavalier-demanding-overlap";
        public const string CavalierDemandingElevenScenario = "cavalier-demanding-eleven";
        public const string CavalierDemandingTwelveScenario = "cavalier-demanding-twelve";
        public const string CavalierChallengeLifeScenario = "cavalier-challenge-life";
        internal const string StrikeSave = "cavalier-strike-save";
        internal const string StrikeCold = "cavalier-strike-cold";
        internal const string StrikeSaveId = "cav02-strike-save-01";
        internal const string StrikeColdId = "cav02-strike-cold-01";
        internal const string StrikeSaveRetryId = "cav02-strike-save-02";
        internal const string StrikeColdRetryId = "cav02-strike-cold-02";
        internal const string StrikeSaveThirdId = "cav02-strike-save-03";
        internal const string StrikeColdThirdId = "cav02-strike-cold-03";
        internal const string StrikeSaveFourthId = "cav02-strike-save-04";
        internal const string StrikeColdFourthId = "cav02-strike-cold-04";
        internal const string StrikeSaveFifthId = "cav02-strike-save-05";
        internal const string StrikeSaveSixthId = "cav02-strike-save-06";
        internal const string GroundRangerId = "cav02-strike-ranger-06";
        private static string ChargeProducer(string run) =>
            run == StrikeColdId ? StrikeSaveId : run == StrikeColdRetryId ? StrikeSaveRetryId :
            run == StrikeColdThirdId ? StrikeSaveThirdId : run == StrikeColdFourthId ? StrikeSaveFourthId :
            run == "cav02-strike-cold-05" ? StrikeSaveFifthId : run == "cav02-strike-cold-06" ? StrikeSaveSixthId : null;
        internal static bool ObserveOrigin(string run) => ChargeProducer(run) == StrikeSaveFifthId || ChargeProducer(run) == StrikeSaveSixthId;
        internal static bool UnpausedChargeLoad(string run) => run != StrikeColdId && ChargeProducer(run) != null;
        internal static bool ChargeWriter(string run) => run == StrikeSaveId || run == StrikeSaveRetryId || run == StrikeSaveThirdId || run == StrikeSaveFourthId ||
            run == StrikeSaveFifthId || run == StrikeSaveSixthId;
        internal static bool RangerFlanks(string run) => run == "cav02-strike-ranger-07" || run == "cav02-strike-ranger-08" || run == "cav08-strike-ranger-01";
        internal static bool RangerGround(string run) => run == GroundRangerId || RangerFlanks(run);
        internal static bool RangerCorridor(string run) => run == "cav02-strike-ranger-05" || RangerGround(run);
        // Sprint 03A Tactician observations on the same read-only foundation (fresh hires through the real level-up path).
        public const string CavalierTacticianShareScenario = "cavalier-tactician-share";
        public const string CavalierTacticianSwiftScenario = "cavalier-tactician-swift";
        public const string CavalierTacticianLifeScenario = "cavalier-tactician-life";
        // Sprint 03A combat action economy (review R4.4, C03A-2): the native standard and swift debits of the Tactician share in turn-based combat.
        public const string CavalierTacticianCombatScenario = "cavalier-tactician-combat";
        internal static bool IsCavalierTactician(string scenario) => scenario == CavalierTacticianShareScenario || scenario == CavalierTacticianSwiftScenario || scenario == CavalierTacticianLifeScenario || scenario == CavalierTacticianCombatScenario;
        // Sprint 03B Banner observations on the same read-only foundation (two hires levelled to 5 and 20 through the real level-up path).
        public const string CavalierBannerAuraScenario = "cavalier-banner-aura";
        internal static bool IsCavalierBanner(string scenario) => scenario == CavalierBannerAuraScenario;
        // Sprint 03B Banner charge: the foundation owner levelled to 6 through the real level-up path (its own Banner at 5), mounted,
        // charges natively with Pounce (the Sprint 02 strike path); the ordinary main character then charges and cancels a charge.
        public const string CavalierBannerChargeScenario = "cavalier-banner-charge";
        // Sprint 03 combined party and persistence: the save run (two hires, Banner and Tactician sources, a hostile) writes one guarded
        // Manual over the read-only foundation; each cold run loads the Manual of its one declared save run.
        internal const string PartySave = "cavalier-party-save";
        // Sprints 04 to 08: one compiled engine executes a reviewed plan delivered in the request (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md).
        // The exact run IDs stand in the reviewed manifest beside the plan; this pattern only bounds their shape.
        public const string CavalierPlanScenario = "cavalier-plan";
        internal static bool IsPlanRun(string run) => OwnWriter(run) ||
            run == "cav08-plan-marks-l12-05" || run == "cav08-plan-marks-l12-06" || run == "cav08-plan-marks-l12-07" || run == "cav08-plan-marks-l12-08" || run == "cav08-plan-marks-l12-09" || run == "cav08-plan-marks-l12-10" || run == "cav08-plan-marks-l12-11" || run == "cav08-plan-charge-tb-05" ||
            run == "cav08-plan-lion-share-05" || run == "cav08-plan-lion-share-06" || run == "cav08-plan-lion-share-07" ||
            run != null && Regex.IsMatch(run, "^cav0[4-8]-plan-[a-z0-9]+(-[a-z0-9]+)*-0[1-4]\\z", RegexOptions.CultureInvariant) ||
            run != null && Regex.IsMatch(run, "^cav08-plan-(marks-l12-1[2-4]|charge-tb-(0[6-9]|1[01])|shroud-l15-0[5-9]|(step-tb|flame-l5)-0[5-8]|(orders-gendarme|cockatrice-l8|paw-l15|flame-pair|sword-l20|flame-kills|charge-joint)-0[56])\\z", RegexOptions.CultureInvariant);
        internal const string PartyCold = "cavalier-party-cold";
        internal static bool PartyWriter(string run) => run == "cav03-party-save-01" || run == "cav03-party-save-02";
        // Turn-based cold runs (a second pairing, the real-time pair unchanged): cold-03 reads save-01 and cold-04 reads save-02.
        internal static bool PartyTurns(string run) => run == "cav03-party-cold-03" || run == "cav03-party-cold-04";
        internal static string PartyProducer(string run) => run == "cav03-party-cold-01" || run == "cav03-party-cold-03" ? "cav03-party-save-01" :
            run == "cav03-party-cold-02" || run == "cav03-party-cold-04" ? "cav03-party-save-02" : null;
        // The OWN and retraining writers each own one guarded Manual. Each reload reads only its declared producer,
        // cold-01 and cold-02 in real time, cold-03 and cold-04 turn by turn.
        internal const string OwnCold = "cavalier-own-cold";
        private const string MinimalWriter = "cav08-plan-own-save-03";
        private const string NextWriter = "cav08-plan-own-save-04", NextMinimal = "cav08-plan-own-save-05";
        internal const string LionWriter = "cav08-plan-lion-keep-01", LionCold = "cav08-lion-cold-01";
        private const string PresentLion = "cav08-plan-lion-keep-03", PresentLionCold = "cav08-lion-cold-03";
        private const string ReviewMinimal = "cav08-plan-own-save-10", ReviewPresent = "cav08-plan-own-save-11";
        private const string ReviewLionMinimal = "cav08-plan-lion-keep-04", ReviewLionPresent = "cav08-plan-lion-keep-05";
        private const string SkillsMinimal = "cav08-plan-own-save-12", SkillsPresent = "cav08-plan-own-save-13";
        private const string DonorMinimal = "cav08-plan-lion-keep-06", DonorPresent = "cav08-plan-lion-keep-07";
        private const string R5Minimal = "cav08-plan-own-save-14", R5Present = "cav08-plan-own-save-15";
        private const string R5MinimalRetry = "cav08-plan-own-save-16", R5PresentRetry = "cav08-plan-own-save-17";
        private const string R5LionMinimal = "cav08-plan-lion-keep-08", R5LionPresent = "cav08-plan-lion-keep-09";
        private const string R5LionMinimalRetry = "cav08-plan-lion-keep-10", R5LionPresentRetry = "cav08-plan-lion-keep-11";
        internal static bool KeepsLion(string run) => run == LionWriter || run == PresentLion || run == ReviewLionMinimal || run == ReviewLionPresent ||
            run == DonorMinimal || run == DonorPresent || run == R5LionMinimal || run == R5LionPresent || run == R5LionMinimalRetry || run == R5LionPresentRetry;
        internal static bool LoadsLion(string run) => KeepsLion(OwnProducer(run));
        internal static bool MarkWriter(string run) => run == "cav08-plan-mark-save-01" || run == "cav08-plan-mark-save-02" || run == "cav08-plan-mark-save-03" || run == "cav08-plan-mark-save-04" || QuietMark(run);
        // The same two paid Challenges, but paid, saved and loaded at peace; the fight starts only after the load.
        internal static bool QuietMark(string run) => run == "cav08-plan-peace-mark-01" || run == "cav08-plan-peace-mark-02";
        internal static bool LoadsMark(string run) => MarkWriter(OwnProducer(run));
        internal static string Passage(string run)
        {
            switch (run)
            {
                case "cav08-transfer-cold-01": case "cav08-transfer-cold-02": return "transfer";
                default: return null;
            }
        }
        private static bool CleanWriter(string run) => run == MinimalWriter || run == NextMinimal || run == LionWriter || run == ReviewMinimal || run == ReviewLionMinimal ||
            run == SkillsMinimal || run == DonorMinimal || run == R5Minimal || run == R5MinimalRetry || run == R5LionMinimal || run == R5LionMinimalRetry;
        internal static bool OwnWriter(string run) => run == "cav08-plan-own-save-01" || run == "cav08-plan-own-save-02" || run == NextWriter || run == ReviewPresent ||
            run == SkillsPresent || run == R5Present || run == R5PresentRetry || KeepsLion(run) || CleanWriter(run) || MarkWriter(run);
        internal static bool OwnTurns(string run) => run == "cav08-own-cold-03" || run == "cav08-own-cold-04" || run == "cav08-own-cold-06" || run == "cav08-own-cold-08" || run == "cav08-own-cold-10" ||
            run == "cav08-own-cold-20" || run == "cav08-own-cold-22" || run == "cav08-own-cold-24" || run == "cav08-own-cold-26" ||
            run == "cav08-own-cold-28" || run == "cav08-own-cold-30" || run == "cav08-own-cold-32" || run == "cav08-own-cold-34";
        internal static string OwnProducer(string run) => run == "cav08-own-cold-01" || run == "cav08-own-cold-03" ? "cav08-plan-own-save-01" :
            run == "cav08-own-cold-02" || run == "cav08-own-cold-04" ? "cav08-plan-own-save-02" :
            run == "cav08-own-cold-05" || run == "cav08-own-cold-06" ? MinimalWriter :
            run == "cav08-own-cold-07" || run == "cav08-own-cold-08" ? NextWriter :
            run == "cav08-own-cold-09" || run == "cav08-own-cold-10" ? NextMinimal :
            run == "cav08-own-cold-19" || run == "cav08-own-cold-20" ? ReviewMinimal :
            run == "cav08-own-cold-21" || run == "cav08-own-cold-22" ? ReviewPresent :
            run == "cav08-lion-cold-04" ? ReviewLionMinimal : run == "cav08-lion-cold-05" ? ReviewLionPresent :
            run == "cav08-own-cold-23" || run == "cav08-own-cold-24" ? SkillsMinimal :
            run == "cav08-own-cold-25" || run == "cav08-own-cold-26" ? SkillsPresent :
            run == "cav08-lion-cold-06" ? DonorMinimal : run == "cav08-lion-cold-07" ? DonorPresent :
            run == "cav08-mark-cold-01" ? "cav08-plan-mark-save-01" :
            run == "cav08-mark-cold-02" ? "cav08-plan-mark-save-02" :
            run == "cav08-mark-cold-03" ? "cav08-plan-mark-save-03" :
            run == "cav08-mark-cold-04" ? "cav08-plan-mark-save-04" :
            run == "cav08-peace-cold-01" ? "cav08-plan-peace-mark-01" :
            run == "cav08-peace-cold-02" ? "cav08-plan-peace-mark-02" :
            run == "cav08-own-cold-27" || run == "cav08-own-cold-28" ? R5Minimal :
            run == "cav08-own-cold-29" || run == "cav08-own-cold-30" ? R5Present :
            run == "cav08-lion-cold-08" ? R5LionMinimal : run == "cav08-lion-cold-09" ? R5LionPresent :
            run == "cav08-own-cold-31" || run == "cav08-own-cold-32" ? R5MinimalRetry :
            run == "cav08-own-cold-33" || run == "cav08-own-cold-34" ? R5PresentRetry :
            run == "cav08-lion-cold-10" ? R5LionMinimalRetry : run == "cav08-lion-cold-11" ? R5LionPresentRetry :
            Passage(run) != null ? (run.EndsWith("-01", StringComparison.Ordinal) ? R5Present : R5PresentRetry) :
            run == PresentLionCold ? PresentLion : run == LionCold ? LionWriter : null;
        internal static string FoundationHash(string run) => CleanWriter(run) ? "4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a" :
            "eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba";
        // A writer of the Cavalier's own state with Mounted Combat alone names its foundation here; every other run has the one the launcher
        // binds too (AttackFoundation: the ordinary attack controls and the base-game Bear, Boar and dwarf attempts share the minimal profile).
        internal static bool Foundation(string run, CavalierColdSource cold) => RecoveryInput(run) != null ? cold?.ProducerRunId == RecoveryInput(run) && cold.Manual?.FileName == CavalierColdSource.RecoveryLeaf &&
                cold.Manual.InternalName == CavalierColdSource.RecoveryName && Regex.IsMatch(cold.Manual.Sha256 ?? "", "^[0-9a-f]{64}$") : !CleanWriter(run) ? AttackFoundation(run, cold) :
            cold?.ProducerRunId == "cav08-minimal-horse-02" && cold.Manual?.Sha256 == FoundationHash(run);
        internal bool OwnSave => Scenario == CavalierPlanScenario && OwnWriter(RunId);
        // Bear and Boar: a plan named bearboar-<animal>-save... ends in the one step save and writes one guarded Manual; each run of
        // bearboar-cold loads the Manual of exactly its one plan run (the same number, with an optional letter b to d for a further load).
        internal const string BearBoarColdScenario = "bearboar-cold";
        // A dwarf on the Horse takes the same route under its own names (0.2.30 follow-up): plan dwarf-horse-save, runs cav08-dwarfhorse-cold-*, its own Manual.
        internal static bool DwarfHorseSave(string run) => run != null && Regex.IsMatch(run, "^cav08-(plan-dwarf-horse-save-0[1-4]|dwarfhorse-cold-0[1-4][b-d]?)$", RegexOptions.CultureInvariant);
        // Companion recovery takes the route a third time: a plan that ends in the save of a Horse or a Riding Dog, lying dead or brought back by a rest, and the runs
        // that load it, rest, ride, and go through a second death and rest. Its Manual may come from an earlier build: that is what an existing save is.
        internal static bool RecoverySave(string run) => run != null && Regex.IsMatch(run, "^cav08-(plan-recovery-((horse|ridingdog)-(dead|well)|horse-(new|redead|rewell))save-0[1-4]|recovery-cold-((horse|ridingdog)-(dead|well)|horse-(new|redead|rewell))save-0[1-4][b-d]?)$", RegexOptions.CultureInvariant);
        // Two of its plans begin from such a save instead of the foundation: the rider and the Horse, alive or dead, of the plan run with the same number.
        internal static string RecoveryInput(string run)
        {
            var match = run == null ? null : Regex.Match(run, "^cav08-plan-recovery-horse-re((dead|well)save-0[1-4])$", RegexOptions.CultureInvariant);
            return match != null && match.Success ? "cav08-plan-recovery-horse-" + match.Groups[1].Value : null;
        }
        // What they write, and the runs that load it: a third Manual of the campaign, beside the one they began from.
        internal static bool RecoveryAgain(string run) => run != null && Regex.IsMatch(run, "^cav08-(plan-recovery|recovery-cold)-horse-re(dead|well)save-0[1-4][b-d]?$", RegexOptions.CultureInvariant) && RecoverySave(run);
        internal static bool BearBoarWriter(string run) => run != null && Regex.IsMatch(run, "^(cav0[78]-plan-bearboar-(bear|boar|dog|wolf|ekunwolf|elk|smilodon|leopard|monitorlizard)-save[a-z]*|cav08-plan-dwarf-horse-save|cav08-plan-recovery-((horse|ridingdog)-(dead|well)|horse-(new|redead|rewell))save)-0[1-4]$", RegexOptions.CultureInvariant);
        internal static string BearBoarProducer(string run)
        {
            var match = run == null ? null : Regex.Match(run, "^(cav0[78])-bearboar-cold-((bear|boar|dog|wolf|ekunwolf|elk|smilodon|leopard|monitorlizard)-save[a-z]*-0[1-4])[b-d]?$", RegexOptions.CultureInvariant);
            if (match != null && match.Success) return match.Groups[1].Value + "-plan-bearboar-" + match.Groups[2].Value;
            if (RecoverySave(run) && run.StartsWith("cav08-recovery-cold-", StringComparison.Ordinal)) return "cav08-plan-recovery-" + Regex.Replace(run.Substring("cav08-recovery-cold-".Length), "[b-d]$", "");
            return DwarfHorseSave(run) && run.StartsWith("cav08-dwarfhorse-cold-", StringComparison.Ordinal) ? "cav08-plan-dwarf-horse-save-" + run.Substring("cav08-dwarfhorse-cold-".Length, 2) : null;
        }
        internal bool BearBoarSave => Scenario == CavalierPlanScenario && BearBoarWriter(RunId);
        // The two of them that save a fight while the pair's size runs out, one in a pause and one in turns (RuntimeAutomationHost.ClosingSave.cs), and the runs that load them.
        internal static bool ClosingWriter(string run) => run != null && Regex.IsMatch(run, "^cav08-plan-bearboar-bear-save(paused|turns)-0[1-4]$", RegexOptions.CultureInvariant);
        internal static bool ClosingTurns(string run) => ClosingWriter(run) && run.Contains("-saveturns-");
        internal static bool ClosingCold(string run) => ClosingWriter(BearBoarProducer(run));
        public const string CavalierChallengeReloadScenario = "cavalier-challenge-reload";
        public const string CavalierChallengeSpentScenario = "cavalier-challenge-spent";
        public static bool IsCavalierCombatScenario(string scenario) => scenario == CavalierChallengeFixtureScenario ||
            scenario == CavalierChallengeRulesScenario || scenario == CavalierChallengeLifeScenario || scenario == CavalierChallengeSpentScenario ||
            scenario == CavalierDemandingElevenScenario || scenario == CavalierDemandingTwelveScenario || scenario == CavalierDemandingOverlapScenario || scenario == CavalierChallengeMountedScenario || scenario == CavalierChallengeTypesScenario || IsCavalierStrike(scenario) || IsCavalierTactician(scenario) || IsCavalierBanner(scenario) || scenario == PartySave || scenario == CavalierPlanScenario;
        // Companion recovery: a plan that brings a companion to its death and the party to a real rest, with Mounted Combat alone.
        internal static bool RecoveryRun(string run) => run != null && Regex.IsMatch(run, "^cav08-plan-recovery-[a-z]+(-[a-z]+)?-0[1-4]$", RegexOptions.CultureInvariant);
        internal static bool OrdinaryRun(string run) => run == "cav08-plan-ordinary-tb-01" || run == "cav08-plan-ordinary-tb-02" ||
            run == "cav08-plan-ordinary-rt-01" || run == "cav08-plan-ordinary-rt-02";
        internal static bool AttackFoundation(string run, CavalierColdSource source)
        {
            // The Bear and Boar plans' and the dwarf seat plans' base-game attempts share the minimal profile (scripts/runtime/OrdinaryAttackFoundation.ps1).
            if (OrdinaryRun(run) ||
                System.Text.RegularExpressions.Regex.IsMatch(run ?? "", "^cav08-plan-(bearboar-(bear|boar|dog|wolf|ekunwolf|elk|smilodon|leopard|monitorlizard)(-[a-z]+)?|dwarf-(horse(-save)?|mammoth)|taken-(druid|ranger)-smilodon|chosen-[a-z]+|turnwalk-(alone|tabletop|controls)|world-use|restart-tb|recovery-[a-z]+(-[a-z]+)?)-0[1-4]$"))
                return source?.ProducerRunId == "cav08-minimal-horse-02" &&
                    source.Manual?.Sha256 == "4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a";
            return source?.ProducerRunId == "cav02-foundation-horse-01" &&
                source.Manual?.Sha256 == "eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba";
        }

        internal static bool IsDeclaredCavalierCombat(string scenario, string run)
        {
            if (scenario == CavalierChallengeFixtureScenario) return run == "cav02-challenge-fixture-01" || run == "cav02-challenge-fixture-02";
            if (scenario == CavalierChallengeTypesScenario) return run == "cav02-challenge-types-01" || run == "cav02-challenge-types-02" || run == "cav02-challenge-types-03" || run == "cav02-challenge-types-04" || run == "cav02-challenge-types-05" || run == "cav02-challenge-types-06" || run == "cav02-challenge-types-07";
            if (scenario == CavalierTacticianShareScenario) return run == "cav03-tactician-share-01" || run == "cav03-tactician-share-02" || run == "cav03-tactician-share-03" || run == "cav03-tactician-share-04";
            if (scenario == CavalierTacticianSwiftScenario) return run == "cav03-tactician-swift-01" || run == "cav03-tactician-swift-02";
            if (scenario == CavalierTacticianLifeScenario) return run == "cav03-tactician-life-01" || run == "cav03-tactician-life-02" || run == "cav08-tactician-life-01" || run == "cav08-tactician-life-02" || run == "cav08-tactician-life-03" || run == "cav08-tactician-life-04";
            if (scenario == CavalierTacticianCombatScenario) return run == "cav03-tactician-combat-01" || run == "cav03-tactician-combat-02";
            if (scenario == CavalierBannerAuraScenario) return run == "cav03-banner-aura-01" || run == "cav03-banner-aura-02" || run == "cav08-banner-aura-01" || run == "cav08-banner-aura-02" || run == "cav08-banner-aura-03";
            if (scenario == CavalierBannerChargeScenario) return run == "cav03-banner-charge-01" || run == "cav03-banner-charge-02";
            if (scenario == "cavalier-strike-low") return run == "cav02-strike-low-01" || run == "cav08-strike-low-01" || run == "cav08-strike-low-02";
            if (scenario == "cavalier-strike-base") return run == "cav02-strike-base-01";
            if (scenario == "cavalier-strike-high") return run == "cav02-strike-high-01";
            if (scenario == "cavalier-strike-rider") return run == "cav02-strike-rider-01" || run == "cav02-strike-rider-02";
            if (scenario == "cavalier-strike-stop") return run == "cav02-strike-stop-01" || run == "cav08-strike-stop-01" || run == "cav08-strike-stop-02";
            if (scenario == "cavalier-strike-pounce") return run == "cav02-strike-pounce-01";
            if (scenario == StrikeSave) return ChargeWriter(run);
            if (scenario == PartySave) return PartyWriter(run);
            if (scenario == CavalierPlanScenario) return IsPlanRun(run);
            if (scenario == "cavalier-strike-miss") return run == "cav02-strike-miss-01";
            if (scenario == "cavalier-strike-dual") return run == "cav02-strike-dual-01";
            if (scenario == "cavalier-strike-company") return run == "cav02-strike-company-01";
            if (scenario == "cavalier-strike-ranger") return run == "cav02-strike-ranger-01" || run == "cav02-strike-ranger-02" || run == "cav02-strike-ranger-03" || run == "cav02-strike-ranger-04" || RangerCorridor(run);
            if (scenario == "cavalier-strike-foot") return run == "cav02-strike-foot-01" || run == "cav02-strike-foot-02";
            if (scenario == "cavalier-strike-horse") return run == "cav02-strike-horse-01";
            if (scenario == CavalierChallengeMountedScenario) return run == "cav02-challenge-mounted-01" || run == "cav02-challenge-mounted-02" || run == "cav02-challenge-mounted-03" || run == "cav02-challenge-mounted-04";
            if (scenario == CavalierDemandingOverlapScenario) return run == "cav02-demanding-overlap-01" || run == "cav02-demanding-overlap-02" || run == "cav02-demanding-overlap-03" || run == "cav02-demanding-overlap-04";
            if (scenario == CavalierDemandingElevenScenario) return run == "cav02-demanding-l11-01" || run == "cav02-demanding-l11-02";
            if (scenario == CavalierDemandingTwelveScenario) return run == "cav02-demanding-l12-01" || run == "cav02-demanding-l12-02";
            if (scenario == CavalierChallengeLifeScenario) return run == "cav02-challenge-life-01" || run == "cav02-challenge-life-02" || run == "cav02-challenge-life-03" || run == "cav02-challenge-life-04";
            if (scenario == CavalierChallengeSpentScenario) return run == "cav02-challenge-spent-01" || run == "cav02-challenge-spent-02";
            return scenario == CavalierChallengeRulesScenario && (run == "cav02-challenge-rules-01" || run == "cav02-challenge-rules-02");
        }
        public static bool IsCavalierIsolatedColdScenario(string scenario) =>
            string.Equals(scenario, CavalierIsolatedColdScenario, StringComparison.Ordinal) || scenario == CavalierChallengeReloadScenario || scenario == StrikeCold || scenario == PartyCold || scenario == OwnCold || scenario == BearBoarColdScenario || IsCavalierCombatScenario(scenario) ||
            CavalierPublic.IsCold(scenario);

        private static readonly HashSet<string> SaveBackedScenarios = new HashSet<string>(StringComparer.Ordinal)
        {
            "finalize-f1-creation-ui",
            "chunk7-small-fixture-preparation", "chunk7-stock-mammoth-fixture-preparation", "chunk7-owned-two-pair-campaign", "chunk7-cumulative-acquisition", "chunk7-acquired-manual-derivative", "chunk7-manual-derived-acquisition", "chunk7-native-progression", "chunk7-assisted-fixture-preparation", "chunk7-assisted-cold-inventory", "chunk7-native-main-bootstrap", "chunk7-bootstrap-cold-inventory", "chunk7-bootstrap-manual-seed", "chunk7-small-profile-calibration", "chunk7-ordinary-field-admission", "chunk7-ordinary-acquisition", "chunk7-two-pair-exploration", "chunk7-persistence-save", "chunk7-persistence-load",
            "chunk7-two-pair-combat-rider-first", "chunk7-two-pair-combat-mount-first",
            "chunk7-two-pair-realtime-core", "chunk7-two-pair-realtime-casting", "chunk7-two-pair-realtime-charge",
            "chunk7-two-pair-native-life-cleanup",
            "export-mounted-contracts",
            "export-candidate-mount-rigs",
            "observe-mount-diagnostic-availability",
            "horse-native-asset-audit",
            "horse-companion-blueprint-registration",
            "horse-companion-unmounted-suite",
            "horse-mounted-alpha-suite",
            "horse-native-controls-ux-suite",
            "chunk6a-mount-preamble",
            "chunk6c-casting-rt", "chunk6c-casting-tb", "chunk6c-casting-unmounted-rt", "chunk6c-casting-unmounted-tb", "sprint3-approach-rt", "sprint3-approach-rt-neighbor", "sprint3-approach-rt-spells", "sprint3-approach-rt-trap", "sprint3-approach-tb", "sprint4-natural-rt", "finalize4-ai-rt", "sprint4-natural-tb", "sprint4-intent-rt", "sprint5-small-rt", "sprint5-dog-rt", "sprint6-feat-rt", "sprint6-feat-tb", "sprint6-feat-forced-rt", "sprint6-shield-rt", "sprint6-shield-tb", "sprint7-charge-rt", "sprint7-charge-tb", "sprint7-charge-tb-mount-first", "sprint7-charge-pounce-rt", "sprint7-charge-queue-rt", "sprint7-charge-reforce-tb", "sprint8-paladin-choice-rt", "sprint8-paladin-mount-rt", "sprint8-paladin-dog-rt", "sprint8-paladin-mixed-rt", "sprint8-paladin-celestial-rt", "sprint8-paladin-tb", "finalize-f2-controls-rt", "finalize3-economy-tb", "finalize3-economy-rt", "finalize6-falls-tb", "finalize6-falls-completion-tb",
            "chunk6d-staged-rt", "chunk6d-staged-tb", "chunk6e-reaction-rt", "chunk6e-reaction-tb",
            "chunk6b-charge-rt","chunk6b-charge-core-rt","chunk6b-charge-interruption-rt","chunk6b-charge-lifecycle-rt", "chunk6b-charge-tb",
            "chunk6b-charge-path-rt", "chunk6b-charge-path-tb",
            "chunk6a-mammoth-mount-rt", "chunk6a-mammoth-mount-tb", "chunk6a-paused-queue", "chunk6a-refused-policy-disabled","chunk6a-refused-foreign-companion","chunk6a-refused-wrong-creature-target","chunk6a-refused-mount-selected","chunk6a-refused-multiple-selection","chunk6a-refused-foreign-selection", "chunk6a-mount-approach", "chunk6a-geometry-change", "chunk6a-obstruction", "chunk6a-stop-approach", "chunk6a-combat-end-approach", "chunk6a-disable-approach", "chunk6a-command-replacement", "chunk6a-repeated-mount-request", "chunk6a-ownership-change", "chunk6a-size-form-change", "chunk6a-lost-direct-control", "chunk6a-rider-incapacitated", "chunk6a-mount-incapacitated", "chunk6a-hotbar-approach", "chunk6a-allocation-rider-first-tb","chunk6a-allocation-mount-first-tb","chunk6a-dismount-feature-disabled-rt","chunk6a-dismount-policy-disabled-rt","chunk6a-auto-use-mount-rt","chunk6a-auto-use-dismount-rt",
            "chunk6a-adoption-compensation-rt", "chunk6a-adoption-compensation-tb",
            "chunk6a-left-area", "chunk6a-view-agent-lost", "chunk6a-loading-cutscene", "chunk6a-generation-change",
            "chunk6a-injected-exception", "chunk6a-rider-death-approach", "chunk6a-mount-death-approach",
            "chunk6a-turn-end-approach-tb", "chunk6a-mode-exit-tb",
            "chunk6a-mount-spent-move-tb", "chunk6a-mount-spent-standard-tb", "chunk6a-mount-spent-all-tb", "chunk6a-rider-without-move-tb", "chunk6a-rider-other-action-tb", "chunk6a-unrelated-candidate-between-tb", "chunk6a-dismount-after-rider-expenditure-tb", "chunk6a-dismount-after-mount-expenditure-tb", "chunk6a-dismount-immediately-after-mount-tb",
            "chunk6a-combat-mount-rt", "chunk6a-combat-mount-tb", "chunk4-rider-incapacitation-tb", "chunk4-rider-death-tb", "chunk4-mount-death-tb", "chunk4-targeting-rider-rt", "chunk4-targeting-mount-rt", "chunk4-ground-arrival-rt", "chunk4-horse-strike-comparison-rt", "chunk4-targeting-area-unmounted-rt", "chunk4-obstruction-ranged-rt", "chunk4-ranged-native-control-rt", "chunk4-interrupt-melee-rt", "chunk4-interrupt-ranged-rt", "chunk4-inspection-rt", "chunk4-session-rt", "chunk4-session-tb", "chunk4-sustained-melee-rt", "chunk4-sustained-ranged-rt", "chunk4-sustained-tb", "chunk4-charge-safety-rt", "chunk4-charge-safety-tb", "actor-allocation-rider-first-tb", "actor-allocation-mount-first-tb", "actor-allocation-rider-first-unmounted-tb", "actor-allocation-mount-first-unmounted-tb", "ordinary-attack-controls-tb", "unmounted-attack-controls-rt", "phase3h-combat-loop-rt", "phase3h-combat-loop-tb", "phase3g-native-controls-rt", "phase3g-native-controls-tb", "phase3d-unified-combat-rt-suite",
            "phase3d-unified-combat-tb-suite",
            "phase3d-horse-presentation-suite",
            "player-action-availability",
            "mount-dismount-user-flow",
            "mounted-pair-create-and-clear",
            "mounted-pair-double-mount-rejected",
            "mounted-pair-invalid-pair-rejected",
            "mounted-pair-cleanup-idempotent",
            "mounted-pair-death-cleanup",
            "mounted-pair-combat-start-cleanup",
            "mounted-pair-area-unload-cleanup",
            "mounted-pair-mod-disable-cleanup",
            "mounted-pair-combat-start-retained",
            "mounted-pair-combat-end-retained",
            "mounted-pair-rider-death-cleanup",
            "mounted-pair-mount-death-cleanup",
            "mounted-pair-rider-incapacitated-cleanup",
            "mounted-pair-mount-incapacitated-cleanup",
            "mounted-pair-rider-native-incapacitated-cleanup",
            "mounted-pair-mount-native-incapacitated-cleanup",
            "mounted-pair-companion-removal-cleanup",
            "mounted-pair-view-destroyed-cleanup",
            "mounted-pair-exception-cleanup",
            "mounted-pair-open-ground",
            "mounted-pair-stop-start",
            "mounted-pair-turns-and-corners",
            "mounted-pair-doorway",
            "mounted-distance-door-interaction",
            "mounted-pair-selection",
            "mounted-pair-party-formation",
            "mounted-pair-pause-unpause",
            "mounted-pair-destination-cancel",
            "mounted-pair-turn-based-entry-cleanup",
            "mounted-pair-realtime-entry-cleanup",
            "mounted-pair-save-safety",
            "mounted-pair-load-safety",
            "mounted-pair-area-transition-safety",
            "native-save-clean-dismount",
            "native-area-clean-dismount",
            "native-mode-transition-cleanup",
            "presentation-residue-and-uninstall-safety",
            "pose-idle",
            "pose-walk-run",
            "pose-turn-stop",
            "pose-doorway-formation",
            "pose-equipment-variants",
            "ui-selection-portrait-actionbar",
            "camera-follow-and-command-routing",
            "fixture-intake",
            "persistence-isolation", "persistence-p07-save", "persistence-p07-load", "persistence-p01-save", "persistence-p01-load", "persistence-p02-save", "persistence-p02-load", "persistence-p03-save", "persistence-p03-load", "persistence-p04-save", "persistence-p04-load", "persistence-p05-save", "persistence-p05-load", "persistence-p06-load",
            "lifecycle-suite",
            "combat-lifecycle-suite",
            "chunk4-traversal-core", "chunk4-traversal-slope", "chunk4-area-cleanup", "movement-suite",
            "boundary-suite",
            "presentation-suite",
            "mounted-rider-melee-hit-rt",
            "mounted-rider-melee-hit-tb",
            "mounted-rider-melee-miss-rt",
            "mounted-mammoth-primary-hit-rt",
            "mounted-mammoth-primary-hit-tb",
            "mounted-rider-melee-move-to-attack-rt",
            "mounted-rider-melee-move-to-attack-tb",
            "mounted-rider-melee-command-cancel-rt",
            "mounted-rider-melee-command-cancel-tb",
            "mounted-rider-melee-command-interrupt-rt",
            "mounted-rider-melee-command-interrupt-tb",
            "mounted-rider-melee-combat-end-rt",
            "mounted-rider-melee-combat-end-tb",
            "mounted-rider-melee-human-play-path-rt",
            "mounted-rider-melee-human-play-path-tb",
            "combat-core-control-suite",
            ManualReviewScenario
        };

        public int SchemaVersion { get; set; }

        public string RunId { get; set; }

        public string Scenario { get; set; }

        public string Branch { get; set; }

        public string Commit { get; set; }

        public string ProductVersion { get; set; }

        public string DllSha256 { get; set; }

        public string DllMvid { get; set; }

        public string TransactionToken { get; set; }

        public string EvidenceRoot { get; set; }

        // Schema v1 compatibility fields. Schema v2 deliberately omits both.
        public bool SaveAccessAllowed { get; set; }

        public string SaveName { get; set; }

        public RuntimeFixtureIdentity Fixture { get; set; }

        public bool? ObserveWorkingDeserialization { get; set; }
        public bool ShouldSerializeObserveWorkingDeserialization() => ObserveWorkingDeserialization.HasValue;

        // Opt-in for isolated persistence runs: the engine mints its archive paths from
        // the isolated root spelled exactly as a player's Unity persistent data path
        // (forward slashes joined with backslashes), so the run keeps the path condition
        // a player has while every write stays inside the same owned isolated root.
        public bool? EngineShapedSaveRoot { get; set; }
        public bool ShouldSerializeEngineShapedSaveRoot() => EngineShapedSaveRoot.HasValue;

        // Sprint 1 UPG-01: the genuine prior-version archive chain. The P05 Quick cold load of a
        // retained older archive resaves one native Manual after its cold verification (the producer);
        // the P05 Manual cold load of that output in a new process is the consumer. Explicit true only.
        public bool? UpgradeChain { get; set; }
        public bool ShouldSerializeUpgradeChain() => UpgradeChain.HasValue;
        internal bool IsUpgradeResave => UpgradeChain == true && Scenario == "persistence-p05-load" && PersistenceCase == "quick";
        internal bool IsUpgradeConsumer => UpgradeChain == true && Scenario == "persistence-p05-load" && PersistenceCase == "manual";

        // F2: the upgrade chain also carries the public control. The producer records the authentic old slot mapping,
        // the first placement and two native Manuals (the control kept at a chosen slot; the control removed); the
        // consumer loads both in one new process. Explicit true, only beside the upgrade chain.
        public bool? Finalize2Controls { get; set; }
        public bool ShouldSerializeFinalize2Controls() => Finalize2Controls.HasValue;
        internal bool IsFinalize2UpgradeProducer => Finalize2Controls == true && IsUpgradeResave;
        internal bool IsFinalize2UpgradeConsumer => Finalize2Controls == true && IsUpgradeConsumer;
        internal const string Finalize2RemovedSaveName = "KMC_F2_REMOVED";
        internal const string Finalize2RemovedSaveLeaf = "Manual_2_KMC_F2_REMOVED.zks";

        // Private, guarded F11 measurement only. The native observer is not a
        // package member and ordinary requests cannot name or load native code.
        public F11NativeAllocationSelection F11AllocationProbe { get; set; }
        public bool ShouldSerializeF11AllocationProbe() => F11AllocationProbe != null;

        public RuntimeSaveDescriptor PersistenceLoad { get; set; }

        // Only for cavalier-isolated-cold: the verified Manual of a passed cavalier-isolated-create run and the identities it recorded.
        public CavalierColdSource CavalierCold { get; set; }
        public CavalierPlanSelection CavalierPlan { get; set; }
        public bool ShouldSerializeCavalierPlan() => CavalierPlan != null;
        // Only for bearboar-cold: whom the save run recorded, the wait after the load and the outcome its reader expects.
        public BearBoarColdSelection BearBoarCold { get; set; }
        public bool ShouldSerializeBearBoarCold() => BearBoarCold != null;
        // Closed owner-seed stock Mammoth source for positive P07 removal. Its
        // producer is qualified independently; this flag cannot relabel Working.
        public bool? OwnerStockRemoval { get; set; }
        public bool ShouldSerializeOwnerStockRemoval() => OwnerStockRemoval.HasValue;
        internal static string P07OpeningLeaf(RuntimeRequest request) =>
            request?.OwnerStockRemoval == true && request.Scenario == "persistence-p07-save" &&
            request.PersistenceCase == "prepare-removal" ? "Manual_305_KMC_P01.zks" : "Manual_300_KMC_P01.zks";
        public RuntimeSaveDescriptor PersistenceAlternate { get; set; }
        public string Schema1DerivationSha256 { get; set; }
        public string Schema2DerivationSha256 { get; set; }
        public string LoadRefusalDerivationSha256 { get; set; }
        public bool ShouldSerializeLoadRefusalDerivationSha256() => LoadRefusalDerivationSha256 != null;
        public RuntimeAreaTransitionTarget PersistenceAreaTarget { get; set; }
        public RuntimeAreaTransitionTarget[] PersistenceReplayTargets { get; set; }
        public Chunk7OrdinaryAcquisitionSelection OrdinaryAcquisition { get; set; }
        public Chunk7OrdinaryFieldSelection OrdinaryField { get; set; }
        public Chunk7SmallCalibrationSelection SmallCalibration { get; set; }
        public Chunk7SmallFixtureSelection SmallFixture { get; set; }
        public bool ShouldSerializeSmallFixture() => SmallFixture != null;
        public Chunk7StockMammothFixtureSelection StockMammothFixture { get; set; }
        public bool ShouldSerializeStockMammothFixture() => StockMammothFixture != null;
        public Chunk7AssistedFixtureSelection AssistedFixture { get; set; }
        public bool ShouldSerializeAssistedFixture() => AssistedFixture != null;
        public Chunk7AssistedColdInventorySelection AssistedColdInventory { get; set; }
        public bool ShouldSerializeAssistedColdInventory() => AssistedColdInventory != null;
        public Chunk7NativeBootstrapSelection NativeBootstrap { get; set; }
        public Chunk7BootstrapInventorySelection BootstrapInventory { get; set; }
        public Chunk7ManualSeedSelection ManualSeed { get; set; }
        public Chunk7ManualDerivedSelection ManualDerived { get; set; }
        public Chunk7CumulativeAcquisitionSelection CumulativeAcquisition { get; set; }
        public Chunk7AcquiredManualSelection AcquiredManual { get; set; }
        public Chunk7OwnedPairsSelection OwnedPairs { get; set; }
        internal string SelectedChunk7Scenario => OwnedPairs == null ? Scenario : OwnedPairs.RuntimeScenario;
        internal RuntimeSaveDescriptor SelectedChunk7Fixture => OwnedPairs != null
            || Scenario == Chunk7AssistedColdInventorySelection.Scenario
            || Scenario == Chunk7SmallFixtureSelection.Scenario
            || Scenario == Chunk7StockMammothFixtureSelection.Scenario
            || Scenario == Chunk7SmallCalibrationSelection.Scenario && SmallCalibration?.UsesColdManualField == true
            || Scenario == Chunk7ProgressionSelection.Scenario && (Progression?.IsOwned == true || Progression?.IsColdOnly == true)
            ? PersistenceLoad : Fixture?.Working;
        public Chunk7ProgressionSelection Progression { get; set; }

        // Cross-area cases declare their destination up front so the isolated
        // save authority can pin post-transition writes to that exact area.
        internal static bool IsChargeLifecycleCase(string persistenceCase) => Array.IndexOf(new[] {
            "mounted-charge-area", "mounted-charge-session", "mounted-charge-disable", "mounted-charge-removal" }, persistenceCase) >= 0;

        // Chunk 6 closeout P04 checkpoints on the real-time combat Mount foundation flow (RuntimePersistenceClosureScenario).
        internal static bool IsClosurePersistenceCase(string persistenceCase) => Array.IndexOf(new[] {
            "combat-mount-routes", "combat-mount-unsettled-save", "combat-mount-area-reload", "pending-mount-area" }, persistenceCase) >= 0;

        internal static bool IsCrossAreaCase(string persistenceCase) =>
            persistenceCase == "area-cross-entry" || persistenceCase == "area-cross-exit";

        // Cold-only cases that load the transition autosave a cross-area source
        // actually produced, rather than its separate destination manual
        // archive. AfterEntry committed in the destination; BeforeExit committed
        // in the departure area before suspension, so each expects its own world.
        internal static bool IsTransitionAutoCase(string persistenceCase) =>
            persistenceCase == "area-cross-entry-auto" || persistenceCase == "area-cross-exit-auto" || IsDungeonEntryAutoCase(persistenceCase);

        // F4 (WORLD-01 reload): the cold native load of the dungeon entry's one after-entry Auto, committed on the floor.
        // Unlike the cross-area autosave consumers it is read-only: no subsequent Manual write is declared or made.
        internal const string DungeonEntryAutoCase = "area-dungeon-entry-auto";
        internal static bool IsDungeonEntryAutoCase(string persistenceCase) => persistenceCase == DungeonEntryAutoCase;

        // F4 (WORLD-01): the real Beneath the Stolen Lands entrance. A disclosed setup transfer (autoSaveMode None) takes the
        // Working fixture's pair from its floor to the roguelike hub; the native entrance action, the native party selection
        // Go and the native AfterEntry LoadArea return it to the floor with exactly one after-entry Auto write.
        internal const string DungeonEntryCase = "area-dungeon-entry";
        internal const string DungeonEntryHubEnterPoint = "d27d1d11f23ba9b46b6cdf00584ad08c", DungeonEntryHubArea = "c49315fe499f0e5468af6f19242499a2",
            DungeonEntryFloorArea = "9d1278a2f599b2a4daab53abdfe88d2e";
        internal static bool IsDungeonEntryCase(string persistenceCase) => persistenceCase == DungeonEntryCase;

        internal static bool IsCrossAreaFamilyCase(string persistenceCase) =>
            IsCrossAreaCase(persistenceCase) || IsTransitionAutoCase(persistenceCase) || IsDungeonEntryCase(persistenceCase);

        // The harmful-lifecycle boundary cases: the rider or the mount dies to
        // real native damage while mounted, and the no-pair archive that follows
        // is reloaded in-process and cold.
        internal static bool IsDeathCase(string persistenceCase) =>
            persistenceCase == "rider-death" || persistenceCase == "mount-death";

        // The live eligibility change: the engine's own size effect makes the
        // mounted rider Large, KMC's invariant ends the pair, and the no-pair
        // archive that follows is reloaded in-process and cold.
        internal static bool IsEligibilityCase(string persistenceCase) => persistenceCase == "rider-size-change";

        // The one P06 derivative that corrupts a native area member, so that the
        // load fails after Game.DisposeState rather than at admission.
        internal static bool IsFailedLoad(string persistenceCase) =>
            persistenceCase == "failed-area-load";

        internal string ExpectedTransitionAutoArea =>
            PersistenceCase == "area-cross-entry-auto" ? PersistenceAreaTarget?.Area : Fixture?.Working?.Area;

        // A transition autosave is a native Auto save, so the loader must expect
        // that exact type rather than the destination manual leaf.
        internal static bool IsChunk7CombatScenario(string scenario) => scenario == "chunk7-two-pair-combat-rider-first" || scenario == "chunk7-two-pair-combat-mount-first" || IsChunk7RealtimeScenario(scenario) || IsChunk7NativeLifeScenario(scenario);
        internal static bool IsChunk7RealtimeScenario(string scenario) => scenario == "chunk7-two-pair-realtime-core" || scenario == "chunk7-two-pair-realtime-casting" || scenario == "chunk7-two-pair-realtime-charge";
        internal static bool IsChunk7NativeLifeScenario(string scenario) => scenario == "chunk7-two-pair-native-life-cleanup";
        internal static bool IsChunk7PersistenceScenario(string scenario) => scenario == "chunk7-persistence-save" || scenario == "chunk7-persistence-load";
        internal static bool IsChunk7PersistenceCase(string value) => Array.IndexOf(new[] {
            "mounted-charge-tb-committed-manual", "integrated-tb-feat-charge-manual", "mounted-combat-feat-tb-debt-manual", "mounted-shield-tb-manual", "multi-exploration-manual", "riding-dog-exploration-manual", "companion-names-tack-manual", "rider-fall-integration-manual", "paladin-bond-exploration-manual", "multi-exploration-quick", "multi-exploration-auto", "multi-rt-debt-manual",
            "multi-tb-debt-manual", "zero-mounted-tb-retained-manual", "legacy-mounted-pending-tb-manual", "pending-schema3-control-manual", "multi-area-autosave", "legacy-schema1-resave-manual", "owned-schema1-manual", "owned-schema1-resave-manual", "owned-schema1-current-manual", "owned-schema2-pending-current-manual", "multi-exploration-three-loads-manual", "multi-exploration-three-area-transfers-manual",
            Chunk7OwnedPairsSelection.CapitalArrivalCheckpoint, Chunk7OwnedPairsSelection.CapitalArrivalColdCheckpoint,
            "multi-nonselected-mount-unsettled-manual", "multi-owned-worker-cancel-manual", "multi-malformed-refusal-manual", "multi-future-refusal-manual",
            Chunk7OwnedPairsSelection.ManticoreFixtureCheckpoint, Chunk7OwnedPairsSelection.TombFixtureCheckpoint,
            Chunk7OwnedPairsSelection.ThornRiverFixtureCheckpoint,
            Chunk7OwnedPairsSelection.ManticoreManualColdCheckpoint,
            Chunk7OwnedPairsSelection.RotationQuickCheckpoint, Chunk7OwnedPairsSelection.OverwriteManualCheckpoint }, value) >= 0;
        // The owner-seed checkpoint pair's Quick slot cases: the first-ever Quick and the rotated one.
        internal static bool IsChunk7QuickSlotCase(string value) => value == "multi-exploration-quick" || value == Chunk7OwnedPairsSelection.RotationQuickCheckpoint;

        internal string ExpectedChunk7ArchiveArea => PersistenceCase == Chunk7OwnedPairsSelection.TombFixtureCheckpoint ? Chunk7OwnedPairsSelection.TombFixtureArea :
            PersistenceCase == Chunk7OwnedPairsSelection.ThornRiverFixtureCheckpoint ? Chunk7OwnedPairsSelection.ThornRiverFixtureArea :
            PersistenceCase == "multi-area-autosave" ? PersistenceAreaTarget?.Area :
            // Row 58 writes in the capital it entered; row 59 cold-loads that Manual there.
            Chunk7OwnedPairsSelection.CapitalCheckpoint(PersistenceCase) ? Chunk7OwnedPairsSelection.CapitalArrivalArea :
            (PersistenceCase == Chunk7OwnedPairsSelection.ManticoreFixtureCheckpoint ||
                Chunk7OwnedPairsSelection.IsManticoreManualCold(PersistenceCase)) ? Chunk7OwnedPairsSelection.ManticoreFixtureArea : SelectedChunk7Fixture?.Area;
        internal string ExpectedNativeLoadType => (Scenario == Chunk7AcquiredManualSelection.Scenario && AcquiredManual?.Case == Chunk7AcquiredManualSelection.TwoOwnerCaseName && AcquiredManual.SourceMode == null || Scenario == Chunk7ManualSeedSelection.Scenario || Scenario == Chunk7BootstrapInventorySelection.Scenario || Scenario == Chunk7SmallCalibrationSelection.Scenario && SmallCalibration?.UsesColdManualField != true || Scenario == Chunk7OrdinaryFieldSelection.Scenario) ? "Auto" : SelectedChunk7Scenario == "chunk7-persistence-load" && PersistenceLoad != null && IsChunk7PersistenceCase(PersistenceCase) ?
            (IsChunk7QuickSlotCase(PersistenceCase) ? "Quick" : PersistenceCase == "multi-exploration-auto" || PersistenceCase == "multi-area-autosave" ? "Auto" : "Manual") :
            IsTransitionAutoCase(PersistenceCase) ? "Auto" :
            Scenario == "persistence-p05-load" && PersistenceLoad != null ?
            (PersistenceCase == "quick" ? "Quick" : PersistenceCase == "auto" ? "Auto" : "Manual") : "Manual";
        public string PersistenceCase { get; set; }

        public RuntimeQualificationSuiteIdentity QualificationSuite { get; set; }

        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (F11AllocationProbe != null)
            {
                if (SchemaVersion != SaveBackedSchemaVersion ||
                    Scenario != Chunk7OwnedPairsSelection.Scenario ||
                    SelectedChunk7Scenario != "chunk7-two-pair-exploration" ||
                    OwnedPairs == null || OwnedPairs.IsSixPairStress)
                    errors.Add("F11 native allocation observation is exclusive to the owned two-pair exploration request.");
                errors.AddRange(F11AllocationProbe.Validate(RunId, EvidenceRoot));
            }
            if (ObserveWorkingDeserialization.HasValue && (ObserveWorkingDeserialization != true ||
                SchemaVersion != SaveBackedSchemaVersion || Scenario != "export-mounted-contracts" ||
                Fixture?.Working?.InternalName != WorkingSaveName || PersistenceLoad != null || PersistenceAlternate != null ||
                PersistenceCase != null || PersistenceAreaTarget != null || PersistenceReplayTargets != null ||
                SmallFixture != null || StockMammothFixture != null || OwnedPairs != null || AcquiredManual != null || ManualDerived != null || CumulativeAcquisition != null ||
                ManualSeed != null || BootstrapInventory != null || NativeBootstrap != null || AssistedFixture != null || AssistedColdInventory != null || SmallCalibration != null ||
                OrdinaryField != null || OrdinaryAcquisition != null || Progression != null))
                errors.Add("Working deserialization observation requires exact true on the unchanged qualified Working export request only.");
            if (EngineShapedSaveRoot.HasValue && (EngineShapedSaveRoot != true || SchemaVersion != SaveBackedSchemaVersion ||
                !(Scenario != null && Scenario.StartsWith("persistence-", StringComparison.Ordinal) || IsChunk7PersistenceScenario(Scenario) ||
                    Scenario == "chunk7-owned-two-pair-campaign" || OwnedPairs != null)))
                errors.Add("The engine-shaped save root is an explicit true opt-in for isolated persistence scenarios only.");
            if (UpgradeChain.HasValue && (UpgradeChain != true || SchemaVersion != SaveBackedSchemaVersion ||
                Scenario != "persistence-p05-load" || PersistenceLoad == null ||
                (PersistenceCase != "quick" && PersistenceCase != "manual")))
                errors.Add("The upgrade chain is an explicit true opt-in for the P05 Quick cold load that resaves (producer) and the P05 Manual cold load of that resave (consumer).");
            if (Finalize2Controls.HasValue && (Finalize2Controls != true || UpgradeChain != true))
                errors.Add("The F2 public-control upgrade chain is an explicit true opt-in beside the upgrade chain only.");
            if (SchemaVersion != CurrentSchemaVersion && SchemaVersion != SaveBackedSchemaVersion)
            {
                errors.Add("Unsupported request schemaVersion.");
            }

            if (Scenario == Chunk7OwnedPairsSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || OwnedPairs == null) errors.Add("Owned pairs require their exact schema-2 inherited selection.");
                else
                {
                    if (!OwnedPairs.PaidFixtureLineage && !OwnedPairs.IsFourthHorse && OwnedPairs.ColdReceiptSha256 != null)
                        errors.Add("Only paid fixture persistence or the exact fourth-Horse source carries an accepted cold receipt.");
                    errors.AddRange(OwnedPairs.Validate(Scenario, RunId, PersistenceCase));
                }
            }
            else if (OwnedPairs != null) errors.Add("Inherited pair selection is forbidden under historical or foreign families.");
            if (Scenario == Chunk7CumulativeAcquisitionSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || CumulativeAcquisition == null) errors.Add("Cumulative acquisition requires its exact separate schema-2 selection.");
                else errors.AddRange(CumulativeAcquisition.Validate(Scenario, RunId));
            }
            else if (CumulativeAcquisition != null) errors.Add("Cumulative acquisition selection is forbidden under another scenario.");
            if (Scenario == Chunk7AcquiredManualSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || AcquiredManual == null) errors.Add("Acquired Manual requires its exact schema-2 field-preserving selection.");
                else errors.AddRange(AcquiredManual.Validate(Scenario, RunId));
            }
            else if (AcquiredManual != null) errors.Add("Acquired Manual selection is forbidden under another scenario.");
            if (Scenario == Chunk7ManualDerivedSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || ManualDerived == null) errors.Add("Manual-derived acquisition requires its exact schema-2 selection.");
                else errors.AddRange(ManualDerived.Validate(Scenario, RunId));
            }
            else if (ManualDerived != null) errors.Add("Manual-derived selection is forbidden under another scenario.");
            if (Scenario == Chunk7ManualSeedSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || ManualSeed == null) errors.Add("Manual seed requires its exact schema-2 selection.");
                else errors.AddRange(ManualSeed.Validate(Scenario, RunId));
            }
            else if (ManualSeed != null) errors.Add("Manual seed selection is forbidden under another scenario.");
            if (Scenario == Chunk7BootstrapInventorySelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || BootstrapInventory == null) errors.Add("Bootstrap cold inventory requires its exact schema-2 selection.");
                else errors.AddRange(BootstrapInventory.Validate(Scenario, RunId));
            }
            else if (BootstrapInventory != null) errors.Add("Bootstrap inventory selection is forbidden under another scenario.");
            if (Scenario == Chunk7AssistedColdInventorySelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || AssistedColdInventory == null) errors.Add("Assisted cold inventory requires its exact separate schema-2 selection.");
                else errors.AddRange(AssistedColdInventory.Validate(Scenario, RunId));
                if (PersistenceAlternate != null || PersistenceCase != null || PersistenceAreaTarget != null || PersistenceReplayTargets != null)
                    errors.Add("Assisted cold inventory permits only its one qualified immutable Manual source.");
            }
            else if (AssistedColdInventory != null) errors.Add("Assisted cold selection is forbidden under every historical or foreign family.");
            if (Scenario == Chunk7AssistedFixtureSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || AssistedFixture == null) errors.Add("Assisted fixture requires its exact separate schema-2 selection.");
                else errors.AddRange(AssistedFixture.Validate(Scenario));
                if (PersistenceLoad != null || PersistenceAlternate != null || PersistenceCase != null || PersistenceAreaTarget != null || PersistenceReplayTargets != null)
                    errors.Add("Assisted fixture cannot consume or relabel any existing native campaign.");
            }
            else if (AssistedFixture != null) errors.Add("Assisted setup is forbidden under every historical or foreign family.");
            if (Scenario == Chunk7NativeBootstrapSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || NativeBootstrap == null) errors.Add("Native main bootstrap requires its explicit schema-2 selection.");
                else errors.AddRange(NativeBootstrap.Validate(Scenario));
            }
            else if (NativeBootstrap != null) errors.Add("Native bootstrap selection is forbidden under another scenario.");
            if (Scenario == Chunk7SmallCalibrationSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || SmallCalibration == null) errors.Add("Compiled Small calibration requires its exact schema-2 selection.");
                else errors.AddRange(SmallCalibration.Validate(Scenario, RunId));
            }
            else if (SmallCalibration != null) errors.Add("Small calibration selection is forbidden under another scenario.");
            if (Scenario == Chunk7SmallFixtureSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || SmallFixture == null)
                    errors.Add("F09 unmounted fixture requires its exact closed schema-2 selection.");
                else errors.AddRange(SmallFixture.Validate(Scenario, RunId));
                if (PersistenceAlternate != null || PersistenceCase != null || PersistenceAreaTarget != null || PersistenceReplayTargets != null ||
                    Schema1DerivationSha256 != null || Schema2DerivationSha256 != null || LoadRefusalDerivationSha256 != null)
                    errors.Add("F09 unmounted fixture permits only its exact clean owner-seed Manual and one native output.");
            }
            else if (SmallFixture != null) errors.Add("F09 fixture selection is forbidden under historical and foreign scenarios.");
            if (Scenario == Chunk7StockMammothFixtureSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || StockMammothFixture == null)
                    errors.Add("Stock Mammoth fixture requires its exact closed schema-2 selection.");
                else errors.AddRange(StockMammothFixture.Validate(Scenario, RunId));
                if (PersistenceAlternate != null || PersistenceCase != null || PersistenceAreaTarget != null || PersistenceReplayTargets != null ||
                    Schema1DerivationSha256 != null || Schema2DerivationSha256 != null || LoadRefusalDerivationSha256 != null)
                    errors.Add("Stock Mammoth fixture permits only its exact clean owner-seed Manual and one native output.");
            }
            else if (StockMammothFixture != null) errors.Add("Stock Mammoth fixture selection is forbidden under another scenario.");
            if (Scenario == Chunk7OrdinaryFieldSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || OrdinaryField == null) errors.Add("Read-only field admission requires its schema-2 selection.");
                else errors.AddRange(OrdinaryField.Validate(Scenario, RunId));
            }
            else if (OrdinaryField != null) errors.Add("Field admission selection is forbidden under another scenario.");
            if (Scenario == Chunk7ProgressionSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || Progression == null) errors.Add("Native progression requires its schema-2 exact selection.");
                else errors.AddRange(Progression.Validate(Scenario, RunId));
            }
            else if (Progression != null) errors.Add("Native progression selection is forbidden under another scenario.");
            if (Scenario == Chunk7OrdinaryAcquisitionSelection.Scenario)
            {
                if (SchemaVersion != SaveBackedSchemaVersion || OrdinaryAcquisition == null)
                    errors.Add("Ordinary acquisition requires its explicit schema-2 selection.");
                else errors.AddRange(OrdinaryAcquisition.Validate(Scenario, RunId));
            }
            else if (OrdinaryAcquisition != null) errors.Add("Ordinary acquisition selection is forbidden under another scenario.");
            Require(errors, RunId, "runId");
            Require(errors, Scenario, "scenario");
            Require(errors, Branch, "branch");
            Require(errors, Commit, "commit");
            Require(errors, ProductVersion, "productVersion");
            RequireSha256(errors, DllSha256, "dllSha256");
            RequireGuid(errors, DllMvid, "dllMvid");
            Require(errors, EvidenceRoot, "evidenceRoot");
            RequireSha256(errors, TransactionToken, "transactionToken");

            if (string.IsNullOrEmpty(RunId) || !Regex.IsMatch(RunId, "^[A-Za-z0-9._-]{1,120}$"))
            {
                errors.Add("runId is outside the exact runtime allowlist.");
            }

            if (string.IsNullOrEmpty(Branch) || (!Branch.StartsWith("codex/mounted-combat-", StringComparison.Ordinal) &&
                !string.Equals(Branch, "codex/kmc-finalize-f1-creation-ui-icons", StringComparison.Ordinal) &&
                !string.Equals(Branch, "codex/kmc-finalize-f2-canonical-controls", StringComparison.Ordinal) &&
                !string.Equals(Branch, "codex/kmc-finalize-f3-movement-economy-hud", StringComparison.Ordinal) &&                !string.Equals(Branch, "codex/kmc-finalize-f4-orders-ai-transitions", StringComparison.Ordinal) &&
                !string.Equals(Branch, "codex/kmc-finalize-f5-names-dog-tack", StringComparison.Ordinal) &&
                !string.Equals(Branch, "codex/kmc-finalize-f6-falls-final-acceptance", StringComparison.Ordinal)))
            {
                errors.Add("branch must use the KMC prefix or an exact selected finalize branch.");
            }

            if (!IsLowerHex(Commit, 40))
            {
                errors.Add("commit must be a 40-character lowercase Git SHA.");
            }

            if (!string.Equals(ProductVersion, BuildIdentity.ProductVersion, StringComparison.Ordinal))
            {
                errors.Add("productVersion does not match this diagnostic build.");
            }

            if (SchemaVersion == CurrentSchemaVersion)
            {
                ValidateLegacyNoSaveRequest(errors);
            }
            else if (SchemaVersion == SaveBackedSchemaVersion)
            {
                ValidateSaveBackedRequest(errors);
            }

            return errors;
        }

        public static bool IsMissionScenario(string scenario)
        {
            return RuntimeSubscenarioResult.IsMissionScenario(scenario);
        }

        public static bool IsSaveBackedScenario(string scenario)
        {
            return !string.IsNullOrEmpty(scenario) && SaveBackedScenarios.Contains(scenario);
        }

        public static bool IsManualReviewScenario(string scenario)
        {
            return string.Equals(scenario, ManualReviewScenario, StringComparison.Ordinal);
        }

        internal static void Require(List<string> errors, string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                errors.Add(name + " is required.");
            }
        }

        internal static void RequireSha256(List<string> errors, string value, string name)
        {
            if (!IsLowerHex(value, 64))
            {
                errors.Add(name + " must be a 64-character lowercase hexadecimal SHA-256.");
            }
        }

        internal static void RequireGuid(List<string> errors, string value, string name)
        {
            Guid parsed;
            if (!Guid.TryParse(value, out parsed))
            {
                errors.Add(name + " must be a GUID.");
            }
        }

        internal static bool IsLowerHex(string value, int length)
        {
            if (string.IsNullOrEmpty(value) || value.Length != length)
            {
                return false;
            }

            for (var index = 0; index < value.Length; index++)
            {
                var character = value[index];
                if (!((character >= '0' && character <= '9') || (character >= 'a' && character <= 'f')))
                {
                    return false;
                }
            }

            return true;
        }

        private void ValidateLegacyNoSaveRequest(List<string> errors)
        {
            if (PersistenceLoad != null || PersistenceAlternate != null) errors.Add("No-save requests cannot select an archive.");
            if (PersistenceCase != null) errors.Add("No-save requests cannot select a persistence case.");
            if (PersistenceReplayTargets != null) errors.Add("No-save requests cannot declare repeated native area targets.");
            if (Schema1DerivationSha256 != null) errors.Add("No-save requests cannot select schema-1 derivative provenance.");
            if (Schema2DerivationSha256 != null) errors.Add("No-save requests cannot select schema-2 derivative provenance.");
            if (LoadRefusalDerivationSha256 != null) errors.Add("No-save requests cannot select load-refusal derivative provenance.");
            if (SaveAccessAllowed)
            {
                errors.Add("Schema v1 never authorizes save access.");
            }

            if (!string.IsNullOrEmpty(SaveName))
            {
                errors.Add("No-save requests must not include saveName.");
            }

            if (Fixture != null)
            {
                errors.Add("Schema v1 requests must not include fixture identity.");
            }

            if (QualificationSuite != null)
            {
                errors.Add("Schema v1 requests must not include qualification-suite identity.");
            }

            // The Cavalier's lab-only private publication scenarios are no-save main-menu runs too (Cavalier Sprint 01 bond).
            if (!string.Equals(Scenario, "mod-load-smoke", StringComparison.Ordinal) && !IsCavalierPublicationScenario(Scenario) &&
                !IsCavalierIsolatedCreateScenario(Scenario) && !IsCavalierIsolatedColdScenario(Scenario))
            {
                errors.Add("Only mod-load-smoke and the Cavalier publication, isolated-create and isolated-cold scenarios are implemented as schema-v1 no-save scenarios.");
            }
            if (IsCavalierCombatScenario(Scenario) &&
                (!IsDeclaredCavalierCombat(Scenario, RunId) ||
                !Foundation(RunId, CavalierCold)))
                errors.Add("The combat fixture requires the declared run and verified foundation Manual.");
            if ((Scenario == CavalierPlanScenario) != (CavalierPlan != null) || CavalierPlan != null && !CavalierPlan.Exact)
                errors.Add("The plan scenario, and only it, carries one reviewed plan and its manifest, each exactly its declared hash.");
            var spentReload = Scenario == CavalierChallengeReloadScenario;
            if (spentReload && ((RunId != "cav02-challenge-reload-01" && RunId != "cav02-challenge-reload-02") ||
                !IsDeclaredCavalierCombat(CavalierChallengeSpentScenario, CavalierCold?.ProducerRunId)))
                errors.Add("The spent-use reload requires the declared fresh run and its spent checkpoint producer.");
            var chargeReload = Scenario == StrikeCold;
            if (chargeReload && (ChargeProducer(RunId) == null || CavalierCold?.ProducerRunId != ChargeProducer(RunId)))
                errors.Add("Charge cold source");
            var partyReload = Scenario == PartyCold;
            if (partyReload && (PartyProducer(RunId) == null || CavalierCold?.ProducerRunId != PartyProducer(RunId)))
                errors.Add("Party cold source");
            var ownReload = Scenario == OwnCold;
            if (ownReload && (OwnProducer(RunId) == null || CavalierCold?.ProducerRunId != OwnProducer(RunId)))
                errors.Add("Own cold source");
            // Bear and Boar cold run: its own leaf, its one producer and its selection (RuntimeAutomationHost.BearBoarCold.cs).
            var bearBoarReload = Scenario == BearBoarColdScenario;
            if (bearBoarReload != (BearBoarCold != null)) errors.Add("Only the Bear and Boar cold run carries its selection.");
            if (CavalierPublic.Is(Scenario) && !CavalierPublic.Declared(Scenario, RunId)) errors.Add("A public Cavalier run needs its declared run id.");
            if (CavalierPublic.IsCold(Scenario))
            {
                errors.AddRange(CavalierPublic.SourceErrors(Scenario, RunId, CavalierCold));
                if (Scenario == CavalierPublic.CompareCold && (RunId == null || CavalierCold?.ProducerRunId != RunId.Replace("mammoth-cold", "mammoth-save")))
                    errors.Add("The comparison needs its own matching Mammoth writer.");
            }
            else if (bearBoarReload) errors.AddRange(BearBoarColdSelection.Errors(this));
            else if (IsCavalierIsolatedColdScenario(Scenario)) errors.AddRange(CavalierColdSource.Errors(CavalierCold, spentReload, chargeReload, partyReload, ownReload, Scenario == CavalierPlanScenario ? RunId : null));
            else if (CavalierCold != null) errors.Add("Only the Cavalier isolated-cold scenario carries a cold source.");
        }

        private void ValidateSaveBackedRequest(List<string> errors)
        {
            var chunk7 = IsChunk7PersistenceScenario(Scenario) || Scenario == Chunk7OwnedPairsSelection.Scenario && OwnedPairs?.Persistence == true;
            var replay = PersistenceCase == "multi-exploration-three-loads-manual" || PersistenceCase == "multi-exploration-three-area-transfers-manual";
            var replayAreas = PersistenceCase == "multi-exploration-three-area-transfers-manual";
            if (replay && Scenario != "chunk7-persistence-load" &&
                !(Scenario == Chunk7OwnedPairsSelection.Scenario && OwnedPairs?.Cold == true))
                errors.Add("Repeated worlds are cold-load only.");
            if (!replayAreas && PersistenceReplayTargets != null) errors.Add("Only repeated-area requests may carry route targets.");
            if (replayAreas)
            {
                if (PersistenceReplayTargets == null || PersistenceReplayTargets.Length != 3) errors.Add("Repeated areas require three exact targets.");
                else
                {
                    var prior = OwnedPairs != null ? PersistenceLoad?.Area : Fixture?.Working?.Area;
                    foreach (var target in PersistenceReplayTargets)
                    {
                        if (target == null || !IsLowerHex(target.EnterPoint, 32) || !IsLowerHex(target.Area, 32) || target.EnterPoint == new string('0', 32) ||
                            target.Area == new string('0', 32) || target.EnterPoint == target.Area || target.Area == prior || target.AutoSaveMode != "None")
                            errors.Add("Repeated area target must be exact, differ from the prior area, and forbid autosaving.");
                        prior = target?.Area;
                    }
                }
            }
            var ownedSchema1 = Scenario == Chunk7OwnedPairsSelection.Scenario && OwnedPairs?.Cold == true && Chunk7OwnedPairsSelection.OwnedSchema1Cold(PersistenceCase);
            if (PersistenceCase == Chunk7OwnedPairsSelection.ManticoreFixtureCheckpoint &&
                (Scenario != Chunk7OwnedPairsSelection.Scenario || OwnedPairs?.IsOwnerSeedCheckpointSave != true))
                errors.Add("Manticore fixture preparation requires its exact source-only owner-seed checkpoint selection.");
            if (PersistenceCase == Chunk7OwnedPairsSelection.TombFixtureCheckpoint &&
                (Scenario != Chunk7OwnedPairsSelection.Scenario || OwnedPairs?.IsOwnerSeedCheckpointSave != true))
                errors.Add("Tomb fixture preparation requires its exact source-only owner-seed checkpoint selection.");
            if (PersistenceCase == Chunk7OwnedPairsSelection.ThornRiverFixtureCheckpoint &&
                (Scenario != Chunk7OwnedPairsSelection.Scenario || OwnedPairs?.IsOwnerSeedCheckpointSave != true))
                errors.Add("Thorn River fixture preparation requires its exact source-only owner-seed checkpoint selection.");
            if (Chunk7OwnedPairsSelection.IsManticoreManualCold(PersistenceCase) &&
                (Scenario != Chunk7OwnedPairsSelection.Scenario || OwnedPairs?.IsOwnerSeedDerivedLoad != true))
                errors.Add("Manticore Manual cold load requires its exact one-load owner-seed-derived selection.");
            if (Chunk7OwnedPairsSelection.CapitalCheckpoint(PersistenceCase) && (Scenario != Chunk7OwnedPairsSelection.Scenario ||
                OwnedPairs == null || !OwnedPairs.IsCapitalArrivalProducer(PersistenceCase) && !OwnedPairs.IsCapitalArrivalCold(PersistenceCase)))
                errors.Add("Capital arrival belongs only to its exact owned cold persistence-load selection.");
            if ((Chunk7OwnedPairsSelection.OwnedSchema1Source(PersistenceCase) || Chunk7OwnedPairsSelection.OwnedSchema1Cold(PersistenceCase)) &&
                (Scenario != Chunk7OwnedPairsSelection.Scenario || OwnedPairs == null ||
                (Chunk7OwnedPairsSelection.OwnedSchema1Cold(PersistenceCase) ?
                    OwnedPairs.Case != "persistence-load" && !OwnedPairs.IsOwnerSeedCheckpointLoad :
                    OwnedPairs.Case != "persistence-save" && !OwnedPairs.IsOwnerSeedCheckpointSave)))
                errors.Add("Owned schema-1 fixture cases require their exact directional inherited source/cold family.");
            if (Chunk7OwnedPairsSelection.CurrentMigrationCheckpoint(PersistenceCase) &&
                (Scenario != Chunk7OwnedPairsSelection.Scenario || OwnedPairs?.IsOwnerSeedCheckpointLoad != true))
                errors.Add("Current-format migration continuation requires its exact owner-seed checkpoint cold consumer.");
            if (PersistenceCase == "pending-schema3-control-manual" &&
                (Scenario != Chunk7OwnedPairsSelection.Scenario || OwnedPairs?.IsOwnerSeedCheckpointLoad != true ||
                 OwnedPairs.ExpectedNativeLoadCount != 1 || OwnedPairs.ExpectedNativeWriteCount != 0))
                errors.Add("Pending schema-3 control requires its exact one-load, zero-write owner-seed checkpoint consumer.");
            var loadRefusal = Scenario == Chunk7OwnedPairsSelection.Scenario && OwnedPairs?.IsOwnerSeedLoadRefusal == true;
            if (Chunk7OwnedPairsSelection.LoadRefusalCheckpoint(PersistenceCase) && !loadRefusal)
                errors.Add("Load-refusal checkpoints require their exact owner-seed load-refusal selection.");
            if (loadRefusal ? LoadRefusalDerivationSha256 == null || !Regex.IsMatch(LoadRefusalDerivationSha256, "^[0-9a-f]{64}$", RegexOptions.CultureInvariant) : LoadRefusalDerivationSha256 != null)
                errors.Add("Load-refusal derivative provenance is exact and exclusive to its selected diagnostic.");
            var schema1 = Scenario == "chunk7-persistence-load" && PersistenceCase == "legacy-schema1-resave-manual" || ownedSchema1;
            if (PersistenceCase == "legacy-schema1-resave-manual" && !schema1)
                errors.Add("Schema-1 resave is a cold-load-only case.");
            if (schema1 ? Schema1DerivationSha256 == null || !Regex.IsMatch(Schema1DerivationSha256, "^[0-9a-f]{64}$", RegexOptions.CultureInvariant) : Schema1DerivationSha256 != null)
                errors.Add("Schema-1 derivative provenance must be exact and is exclusive to its cold-load case.");
            var ownedSchema2 = OwnedPairs?.IsOwnerSeedCheckpointLoad == true && PersistenceCase == "legacy-mounted-pending-tb-manual";
            if (ownedSchema2 ? Schema2DerivationSha256 == null || !Regex.IsMatch(Schema2DerivationSha256, "^[0-9a-f]{64}$", RegexOptions.CultureInvariant) : Schema2DerivationSha256 != null)
                errors.Add("Schema-2 derivative provenance must be exact and exclusive to its owner-seed cold load.");
            var p07 = Scenario == "persistence-p07-save" || Scenario == "persistence-p07-load";
            if (OwnerStockRemoval.HasValue)
            {
                var ownerProducer = Scenario == "persistence-p07-save" && PersistenceCase == "prepare-removal";
                var ownerCold = Scenario == "persistence-p07-load" && PersistenceCase == "removal-no-dll";
                if (OwnerStockRemoval != true || !(ownerProducer || ownerCold))
                    errors.Add("Owner stock Mammoth removal is exclusive to its P07 producer or no-DLL cold consumer.");
                if (PersistenceLoad == null) errors.Add("Owner stock Mammoth removal requires its qualified native Manual.");
                else
                {
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", ownerCold ? "KMC_CLEANUP" : "KMC_C7_STOCK_MAMMOTH",
                        ownerCold ? "^Manual_306_KMC_CLEANUP\\.zks$" : "^Manual_304_KMC_C7_STOCK_MAMMOTH\\.zks$"));
                    // The no-DLL consumer opens batch65's exact cleanup Manual or (7E run plan gate G7 (a)) the same
                    // candidate's settled final r31 cleanup, whose provenance the harness source gate proves.
                    var batch65Cleanup = ownerCold && PersistenceLoad.Sha256 == "2c46c2700f117b3f0d50f688d2c89bd879de79d4b0b40eaf3b2502c1015bdfc2";
                    if ((ownerCold ? PersistenceLoad.Sha256 == null || !Regex.IsMatch(PersistenceLoad.Sha256, "^[0-9a-f]{64}$", RegexOptions.CultureInvariant) ||
                            PersistenceLoad.Sha256 == "e475d49c3590927c7f216d301aa8535f6dbbdc7af2066f4c01f58fff335866fa" :
                            PersistenceLoad.Sha256 != "e475d49c3590927c7f216d301aa8535f6dbbdc7af2066f4c01f58fff335866fa") ||
                        (batch65Cleanup ? PersistenceLoad.Length != 1263594 : ownerCold ? PersistenceLoad.Length < 1 || PersistenceLoad.Length > 256L * 1024 * 1024 :
                            PersistenceLoad.Length != 1257468) ||
                        PersistenceLoad.GameId != "3f7381f7-aba6-43bf-bae6-39c6a66a7180" ||
                        PersistenceLoad.GameName != "Testy the Modless" || PersistenceLoad.Area != "b10e86516b6437d45a629931c30936fe" ||
                        PersistenceLoad.GameId == Fixture?.Working?.GameId || PersistenceLoad.Sha256 == Fixture?.Working?.Sha256)
                        errors.Add("Owner stock Mammoth Manual differs from its accepted native output.");
                }
            }
            var p06 = Scenario == "persistence-p06-load";
            var p03 = Scenario == "persistence-p03-save" || Scenario == "persistence-p03-load";
            var p05 = Scenario == "persistence-p05-save" || Scenario == "persistence-p05-load";
            var p04 = Scenario == "persistence-p04-save" || Scenario == "persistence-p04-load";
            if (chunk7 ? !IsChunk7PersistenceCase(PersistenceCase) : p07 ? Array.IndexOf(new[] { "timeout", "cancel-wait", "locked-replace", "serialization-cancel", "serialization-cancel-output", "disable-reenable", "campaign-b", "prepare-removal", "disable-during-load", "mounted-charge-area", "mounted-charge-session", "mounted-charge-disable", "mounted-charge-removal", "absent-kmc", "removal-no-dll", "mounted-charge-removal-no-dll", "rider-death", "mount-death", "rider-size-change", "area-reload", "area-cross-entry", "area-cross-exit", "area-cross-entry-auto", "area-cross-exit-auto", "area-dungeon-entry", "area-dungeon-entry-auto" }, PersistenceCase) < 0 :
                p06 ? Array.IndexOf(new[] { "legacy", "schema1", "future", "malformed", "profile", "campaign", "foreign-header-campaign", "missing-rider", "missing-mount", "mismatched-profile", "policy", "combat-missing", "combat-ai", "failed-area-load" }, PersistenceCase) < 0 :
                p05 ? Array.IndexOf(Scenario == "persistence-p05-load" ?
                new[] { "manual", "quick", "auto", "manual-renamed", "alternating", "queued" } : new[] { "manual", "quick", "auto", "alternating", "queued" }, PersistenceCase) < 0 :
                p04 ? Array.IndexOf(new[] { "unmounted-spent", "mounted-spent", "unmounted-attack", "mounted-attack", "unmounted-projectile", "mounted-projectile", "unmounted-approach", "mounted-approach", "unmounted-casting", "mounted-casting", "mounted-casting-items", "combat-mount-rt", "combat-dismount-rt", "mounted-charge-pending", "mounted-charge-settled", "mounted-charge-cancelled", "mounted-charge-failed", "mounted-charge-drained", "combat-mount-routes", "combat-mount-unsettled-save", "combat-mount-area-reload", "pending-mount-area" }, PersistenceCase) < 0 : p03 ? Array.IndexOf(new[] { "step", "conversion", "round-effect", "reaction", "condition", "condition-preparing", "suspended" }, PersistenceCase) < 0 :
                PersistenceCase != null && (Scenario != "persistence-p02-save" && Scenario != "persistence-p02-load" ||
                Array.IndexOf(new[] { "partial-movement", "rider-spent", "between-partner-orders", "exhausted", "explicit-end", "combat-mount-tb", "casting-items" }, PersistenceCase) < 0))
                errors.Add("Persistence case is outside its exact combat checkpoint contract.");
            // Removal preparation and disable-during-load write and probe a live
            // world; the integration-absent case only ever opens a cleanup archive.
            if (Scenario == "persistence-p07-load" && (PersistenceCase == "prepare-removal" || PersistenceCase == "disable-during-load" || IsChargeLifecycleCase(PersistenceCase)))
                errors.Add("A removal or disable-during-load case is save-only.");
            if (Scenario == "persistence-p07-save" && (PersistenceCase == "absent-kmc" || (PersistenceCase == "removal-no-dll" || PersistenceCase == "mounted-charge-removal-no-dll")))
                errors.Add("The integration-absent and no-DLL cases are cold-load only.");
            if (Scenario == Chunk7OwnedPairsSelection.Scenario)
            {
                if (PersistenceLoad == null || OwnedPairs == null) errors.Add("Inherited pairs require their exact qualified native input descriptor.");
                else if (OwnedPairs.OwnerSeedSetup || OwnedPairs.IsOwnerSurfaceSpeed)
                {
                    // Registry-supplied exact owner-seed names, admitted generically as in the
                    // cold owner-seed kind; never the producer fixture identity and never an
                    // owner-seed-derived Manual relabelled as an owner seed.
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", PersistenceLoad.InternalName, "^[A-Za-z0-9][A-Za-z0-9_.-]{0,95}\\.zks$"));
                    if (!Chunk7AssistedColdInventorySelection.IsOwnerSeedName(PersistenceLoad.InternalName) ||
                        !Chunk7AssistedColdInventorySelection.IsOwnerSeedLeaf(PersistenceLoad.FileName) ||
                        PersistenceLoad.InternalName == Chunk7OwnedPairsSelection.OwnerSeedManualName ||
                        PersistenceLoad.FileName.EndsWith("_" + Chunk7OwnedPairsSelection.OwnerSeedManualName + ".zks", StringComparison.Ordinal) ||
                        Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId || PersistenceLoad.GameId == Fixture.Baseline?.GameId ||
                        !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var ownerSeedGameId) || ownerSeedGameId == Guid.Empty ||
                        string.IsNullOrWhiteSpace(PersistenceLoad.GameName) || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != OwnedPairs.SeedSha256)
                        errors.Add("Owner seed lacks its exact registered non-aliasing identity.");
                }
                else if (OwnedPairs.IsSixPairStress || OwnedPairs.IsSixPairSave)
                {
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", "KMC_C7_SIX_HORSE_WORLD", "^Manual_308_KMC_C7_SIX_HORSE_WORLD\\.zks$"));
                    if (PersistenceLoad.Sha256 != Chunk7OwnedPairsSelection.SixPairSourceArchive ||
                        PersistenceLoad.Length != 1332308 || PersistenceLoad.LastWriteTimeUtcTicks != 639282712706531806L ||
                        PersistenceLoad.GameId != Chunk7SmallFixtureSelection.CampaignId ||
                        PersistenceLoad.GameName != Chunk7SmallFixtureSelection.CampaignName ||
                        PersistenceLoad.Area != Chunk7SmallFixtureSelection.AreaId ||
                        Fixture?.Working == null || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256)
                        errors.Add("Six-pair stress and its mounted Manual producer require the exact separately cold-qualified native Manual308.");
                }
                else if (OwnedPairs.IsSixPairLoad)
                {
                    // Exactly the producer's reserved mounted Manual in the same native campaign;
                    // its bytes are pinned by the runner to the producer's recorded write.
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", Chunk7OwnedPairsSelection.SixPairManualName,
                        "^Manual_309_" + Chunk7OwnedPairsSelection.SixPairManualName + "\\.zks$"));
                    if (PersistenceLoad.FileName != Chunk7OwnedPairsSelection.SixPairManualLeaf ||
                        PersistenceLoad.Sha256 == Chunk7OwnedPairsSelection.SixPairSourceArchive ||
                        PersistenceLoad.Sha256 == OwnedPairs.SourceArtifactSha256 ||
                        PersistenceLoad.Sha256 == OwnedPairs.CheckpointSourceArtifactSha256 ||
                        PersistenceLoad.GameId != Chunk7SmallFixtureSelection.CampaignId ||
                        PersistenceLoad.GameName != Chunk7SmallFixtureSelection.CampaignName ||
                        PersistenceLoad.Area != Chunk7SmallFixtureSelection.AreaId ||
                        Fixture?.Working == null || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256)
                        errors.Add("Six-pair cold input must be the producer's distinct mounted Manual309 in the same native campaign.");
                }
                else if (OwnedPairs.IsFourthHorse)
                {
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad",
                        Chunk7OwnedPairsSelection.SmallFixtureManualName,
                        "^Manual_305_KMC_C7_SMALL_WORLD\\.zks$"));
                    if (PersistenceLoad.FileName != "Manual_305_KMC_C7_SMALL_WORLD.zks" ||
                        PersistenceLoad.Sha256 != Chunk7OwnedPairsSelection.FourthHorseSourceArchive ||
                        PersistenceLoad.GameId != Chunk7SmallFixtureSelection.CampaignId ||
                        PersistenceLoad.GameName != Chunk7SmallFixtureSelection.CampaignName ||
                        PersistenceLoad.Area != Chunk7SmallFixtureSelection.AreaId ||
                        Fixture?.Working == null || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 ||
                        PersistenceLoad.Sha256 == OwnedPairs.SeedSha256)
                        errors.Add("Fourth-Horse setup requires the exact separately qualified eight-actor native Manual.");
                }
                else if (OwnedPairs.PaidFixtureLineage)
                {
                    var medium = OwnedPairs.MediumFixtureLineage;
                    var source = OwnedPairs.IsSmallFixtureSave || OwnedPairs.SmallThirdHorseSetup || OwnedPairs.IsMediumFixtureSave;
                    var sourceName = medium ? Chunk7SmallFixtureSelection.MediumOutputName : Chunk7SmallFixtureSelection.OutputName;
                    var mountedName = medium ? Chunk7OwnedPairsSelection.MediumFixtureManualName : Chunk7OwnedPairsSelection.SmallFixtureManualName;
                    var nativeName = source ? sourceName : mountedName;
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", nativeName,
                        "^Manual_[1-9][0-9]*_" + nativeName + "\\.zks$"));
                    if (!(source ? (medium ? Chunk7SmallFixtureSelection.IsMediumManualLeaf(PersistenceLoad.FileName) :
                                Chunk7SmallFixtureSelection.IsManualLeaf(PersistenceLoad.FileName)) :
                            (medium ? Chunk7OwnedPairsSelection.IsMediumFixtureManualLeaf(PersistenceLoad.FileName) :
                                Chunk7OwnedPairsSelection.IsSmallFixtureManualLeaf(PersistenceLoad.FileName))) ||
                        Fixture?.Working == null || PersistenceLoad.GameId != Chunk7SmallFixtureSelection.CampaignId ||
                        PersistenceLoad.GameName != Chunk7SmallFixtureSelection.CampaignName ||
                        PersistenceLoad.Area != Chunk7SmallFixtureSelection.AreaId ||
                        PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 ||
                        (source ? PersistenceLoad.Sha256 != OwnedPairs.SourceArchiveSha256 :
                            PersistenceLoad.Sha256 == OwnedPairs.SourceArchiveSha256) ||
                        PersistenceLoad.Sha256 == OwnedPairs.SeedSha256)
                        errors.Add("Paid fixture persistence input must be its exact qualified Manual or a distinct genuine mounted checkpoint in its native campaign.");
                }
                else if (OwnedPairs.OwnerSeedDerivedInput)
                {
                    // Exactly the producer's written owner-seed-derived Manual: its own native
                    // name, the pinned bytes, never the immutable seed or protected fixtures.
                    var manticoreManualInput = OwnedPairs.IsOwnerSeedDerivedLoad &&
                        Chunk7OwnedPairsSelection.IsManticoreManualCold(PersistenceCase) ||
                        OwnedPairs.IsOwnerSeedCheckpointSave && OwnedPairs.IsManticoreReturnArea;
                    var manualName = manticoreManualInput ? Chunk7OwnedPairsSelection.ManticoreFixtureManualName :
                        Chunk7OwnedPairsSelection.OwnerSeedManualName;
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", manualName,
                        "^Manual_[1-9][0-9]*_" + manualName + "\\.zks$"));
                    if (Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId || PersistenceLoad.GameId == Fixture.Baseline?.GameId ||
                        !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var derivedGameId) || derivedGameId == Guid.Empty ||
                        string.IsNullOrWhiteSpace(PersistenceLoad.GameName) || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != OwnedPairs.SourceArchiveSha256 ||
                        PersistenceLoad.Sha256 == OwnedPairs.SeedSha256 ||
                        (manticoreManualInput && PersistenceLoad.Area != Chunk7OwnedPairsSelection.ManticoreFixtureArea))
                        errors.Add("Owner-seed-derived cold input must be exactly the producer's written Manual, distinct from the immutable seed and protected Working/Baseline.");
                }
                else
                {
                    // A cold Manual is the generic acquired-ancestry KMC_C7_WORLD, or the owner-seed checkpoint producer's distinct Manual.
                    var coldManual = PersistenceCase == "owned-schema1-current-manual" ? "KMC_C7_SCHEMA1" :
                        PersistenceCase == "owned-schema2-pending-current-manual" ? "KMC_C7_SCHEMA2" :
                        OwnedPairs.IsCapitalArrivalCold(PersistenceCase) ? Chunk7OwnedPairsSelection.CapitalArrivalManualName :
                        OwnedPairs.IsOwnerSeedCheckpointLoad ? Chunk7OwnedPairsSelection.OwnerSeedCheckpointManualName : "KMC_C7_WORLD";
                    var inputName = OwnedPairs.Cold ? (IsChunk7QuickSlotCase(PersistenceCase) || (PersistenceCase == "multi-exploration-auto" || PersistenceCase == "multi-area-autosave") ? PersistenceLoad.InternalName : coldManual) : Chunk7AcquiredManualSelection.OutputName;
                    var inputPattern = OwnedPairs.Cold ? (IsChunk7QuickSlotCase(PersistenceCase) ? "^Quick_1\\.zks$" : (PersistenceCase == "multi-exploration-auto" || PersistenceCase == "multi-area-autosave") ? "^Auto_1\\.zks$" : "^Manual_[1-9][0-9]*_" + coldManual + "\\.zks$") : "^Manual_[1-9][0-9]*_KMC_C7_ACQUIRED_FIELD\\.zks$";
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", inputName, inputPattern));
                    if (PersistenceCase == "multi-area-autosave" && PersistenceLoad.Area !=
                        (OwnedPairs.Cold ? PersistenceAreaTarget?.Area : OwnedPairs.SourceArea))
                        errors.Add("Owned area input differs from the selected original Manual or completed destination Auto.");
                    // Row 58 loads its Manual outside the capital; row 59 loads row 58's Manual inside it.
                    if (OwnedPairs.IsCapitalArrivalProducer(PersistenceCase) && PersistenceLoad.Area == Chunk7OwnedPairsSelection.CapitalArrivalArea ||
                        OwnedPairs.IsCapitalArrivalCold(PersistenceCase) && PersistenceLoad.Area != Chunk7OwnedPairsSelection.CapitalArrivalArea)
                        errors.Add("Capital arrival input must start outside the capital; its cold consumer must load the Manual written there.");
                    if (Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId ||
                        !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var inheritedGameId) || inheritedGameId == Guid.Empty ||
                        PersistenceLoad.Sha256 == Fixture.Working.Sha256 || PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 ||
                        !OwnedPairs.Cold && PersistenceLoad.Sha256 != OwnedPairs.SourceArchiveSha256)
                        errors.Add("Inherited pairs cannot borrow Working, Baseline, a foreign native world or unqualified source bytes.");
                    // The owner-seed checkpoint consumer loads the producer's fresh slot, never the derived Manual or the seed.
                    if (OwnedPairs.IsOwnerSeedCheckpointLoad && (PersistenceLoad.Sha256 == OwnedPairs.SourceArchiveSha256 || PersistenceLoad.Sha256 == OwnedPairs.SeedSha256))
                        errors.Add("The owner-seed checkpoint consumer input aliases its derived Manual or the immutable seed.");
                }
            }
            else if (Scenario == Chunk7CumulativeAcquisitionSelection.Scenario)
            {
                if (PersistenceLoad == null) errors.Add("Cumulative acquisition requires its exact acquired-field Manual source.");
                else
                {
                    var cumulativeName = CumulativeAcquisition?.SelectedManualName ?? Chunk7AcquiredManualSelection.OutputName;
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", cumulativeName, "^Manual_[1-9][0-9]*_" + cumulativeName + "\\.zks$"));
                    if (CumulativeAcquisition == null || !CumulativeAcquisition.IsSelectedManualLeaf(PersistenceLoad.FileName) || Fixture?.Working == null ||
                        PersistenceLoad.GameId == Fixture.Working.GameId || !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var cumulativeGameId) || cumulativeGameId == Guid.Empty ||
                        string.IsNullOrWhiteSpace(PersistenceLoad.GameName) || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != CumulativeAcquisition?.SourceArchiveSha256)
                        errors.Add("Cumulative source lacks its exact separately minted first-owner Manual identity.");
                }
            }
            else if (Scenario == Chunk7ManualDerivedSelection.Scenario)
            {
                if (PersistenceLoad == null) errors.Add("Manual-derived acquisition requires its exact native Manual seed source.");
                else
                {
                    var ownerSeed = ManualDerived?.UsesOwnerSeedCold == true;
                    var sixth = ManualDerived?.UsesF09FiveHorseCold == true;
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad",
                        sixth ? Chunk7ManualDerivedSelection.ManualOutputName : ManualDerived?.UsesF09FourHorseCold == true ? "KMC_C7_FOUR_HORSE_WORLD" : ownerSeed ? Chunk7ManualDerivedSelection.OwnerSeedInputName : Chunk7ManualSeedSelection.OutputName,
                        sixth ? "^Manual_307_KMC_C7_MANUAL_DERIVED_FIELD\\.zks$" : ManualDerived?.UsesF09FourHorseCold == true ? "^Manual_306_KMC_C7_FOUR_HORSE_WORLD\\.zks$" : ownerSeed ? "^Manual_303_KMC_C7_NO_MODS_OWNER_SEED\\.zks$" : "^Manual_1_KMC_C7_NATIVE_SEED\\.zks$"));
                    if (Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId ||
                        !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var mintedDerivedId) || mintedDerivedId == Guid.Empty ||
                        string.IsNullOrWhiteSpace(PersistenceLoad.GameName) || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != ManualDerived?.SourceArchiveSha256)
                        errors.Add("Manual-derived source lacks its exact separately minted same-candidate identity.");
                }
            }
            else if (Scenario == Chunk7AcquiredManualSelection.Scenario)
            {
                if (PersistenceLoad == null) errors.Add("Acquired Manual requires its exact native acquisition source.");
                else
                {
                    if (string.IsNullOrWhiteSpace(PersistenceLoad.InternalName) || PersistenceLoad.InternalName.Length > 256 || PersistenceLoad.InternalName.Any(char.IsControl))
                        errors.Add("Native bootstrap autosave name is missing or invalid.");
                    var sourcePattern = AcquiredManual?.Case == Chunk7AcquiredManualSelection.TwoOwnerCaseName && AcquiredManual.SourceMode == null ?
                        "^Auto_1\\.zks$" : AcquiredManual?.UsesPostFieldManual == true ?
                        "^Manual_(301|303|306)_KMC_C7_MANUAL_DERIVED_FIELD\\.zks$" : "^Manual_(2|304)_KMC_C7_MANUAL_DERIVED_FIELD\\.zks$";
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", PersistenceLoad.InternalName, sourcePattern));
                    if ((AcquiredManual?.Case == Chunk7AcquiredManualSelection.CaseName || AcquiredManual?.UsesPostFieldManual == true) &&
                        PersistenceLoad.InternalName != Chunk7ManualDerivedSelection.ManualOutputName)
                        errors.Add("Field Manual acquired source requires its exact native name.");
                    if (Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId ||
                        !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var mintedAcquiredId) || mintedAcquiredId == Guid.Empty ||
                        string.IsNullOrWhiteSpace(PersistenceLoad.GameName) || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != AcquiredManual?.SourceArchiveSha256)
                        errors.Add("Acquired Manual source lacks its exact separately minted disposable identity.");
                }
            }
            else if (Scenario == Chunk7ManualSeedSelection.Scenario)
            {
                if (PersistenceLoad == null) errors.Add("Manual seed requires its exact native Auto_1 source.");
                else
                {
                    if (string.IsNullOrWhiteSpace(PersistenceLoad.InternalName) || PersistenceLoad.InternalName.Length > 256 || PersistenceLoad.InternalName.Any(char.IsControl))
                        errors.Add("Native bootstrap autosave name is missing or invalid.");
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", PersistenceLoad.InternalName, "^Auto_1\\.zks$"));
                    if (Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId ||
                        !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var mintedSeedId) || mintedSeedId == Guid.Empty ||
                        string.IsNullOrWhiteSpace(PersistenceLoad.GameName) || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != ManualSeed?.SourceArchiveSha256)
                        errors.Add("Manual seed source lacks its exact separately minted disposable identity.");
                }
            }
            else if (Scenario == Chunk7AssistedColdInventorySelection.Scenario)
            {
                if (PersistenceLoad == null) errors.Add("Assisted cold inventory requires its exact qualified final Manual.");
                else if (AssistedColdInventory?.IsOwnerSeed == true)
                {
                    // Registry-supplied exact names, admitted generically; never the producer fixture identity.
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", PersistenceLoad.InternalName, "^[A-Za-z0-9][A-Za-z0-9_.-]{0,95}\\.zks$"));
                    if (!Chunk7AssistedColdInventorySelection.IsOwnerSeedName(PersistenceLoad.InternalName) ||
                        !Chunk7AssistedColdInventorySelection.IsOwnerSeedLeaf(PersistenceLoad.FileName) ||
                        Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId || PersistenceLoad.GameId == Fixture.Baseline?.GameId ||
                        !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var ownerSeedId) || ownerSeedId == Guid.Empty ||
                        string.IsNullOrWhiteSpace(PersistenceLoad.GameName) || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != AssistedColdInventory.SeedSha256)
                        errors.Add("Owner seed lacks its exact registered non-aliasing identity.");
                }
                else if (AssistedColdInventory?.IsHorseWorld == true)
                {
                    var fourth = AssistedColdInventory.IsFourthHorseSource;
                    var fifth = AssistedColdInventory.IsFifthHorseSource;
                    var sixth = AssistedColdInventory.IsSixthHorse;
                    var name = sixth ? Chunk7ManualDerivedSelection.F09SixthOutputName : fifth ? Chunk7ManualDerivedSelection.ManualOutputName : fourth ? Chunk7OwnedPairsSelection.FourthHorseManualName : Chunk7OwnedPairsSelection.SmallFixtureManualName;
                    var leaf = sixth ? Chunk7ManualDerivedSelection.F09SixthOutputLeaf : fifth ? Chunk7ManualDerivedSelection.F09FifthOutputLeaf : fourth ? "Manual_306_KMC_C7_FOUR_HORSE_WORLD.zks" : "Manual_305_KMC_C7_SMALL_WORLD.zks";
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", name,
                        sixth ? "^Manual_308_KMC_C7_SIX_HORSE_WORLD\\.zks$" : fifth ? "^Manual_307_KMC_C7_MANUAL_DERIVED_FIELD\\.zks$" : fourth ? "^Manual_306_KMC_C7_FOUR_HORSE_WORLD\\.zks$" : "^Manual_305_KMC_C7_SMALL_WORLD\\.zks$"));
                    if (PersistenceLoad.FileName != leaf ||
                        Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId ||
                        PersistenceLoad.GameId == Fixture.Baseline?.GameId ||
                        PersistenceLoad.GameId != Chunk7SmallFixtureSelection.CampaignId ||
                        PersistenceLoad.GameName != Chunk7SmallFixtureSelection.CampaignName ||
                        PersistenceLoad.Area != Chunk7SmallFixtureSelection.AreaId ||
                        PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 ||
                        PersistenceLoad.Sha256 != AssistedColdInventory.SourceArchiveSha256)
                        errors.Add("Horse-world cold source lacks its exact distinct native Manual identity.");
                }
                else if (AssistedColdInventory?.IsPaidFixture == true)
                {
                    var mediumFixture = AssistedColdInventory.IsMediumFixture;
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", mediumFixture ? Chunk7SmallFixtureSelection.MediumOutputName : Chunk7SmallFixtureSelection.OutputName,
                        mediumFixture ? "^Manual_[1-9][0-9]*_KMC_C7_MEDIUM_FIXTURE\\.zks$" : "^Manual_[1-9][0-9]*_KMC_C7_SMALL_FIXTURE\\.zks$"));
                    if (!(mediumFixture ? Chunk7SmallFixtureSelection.IsMediumManualLeaf(PersistenceLoad.FileName) : Chunk7SmallFixtureSelection.IsManualLeaf(PersistenceLoad.FileName)) ||
                        Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId || PersistenceLoad.GameId == Fixture.Baseline?.GameId ||
                        !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var smallColdId) || smallColdId == Guid.Empty ||
                        PersistenceLoad.GameId != Chunk7SmallFixtureSelection.CampaignId || PersistenceLoad.GameName != Chunk7SmallFixtureSelection.CampaignName ||
                        PersistenceLoad.Area != Chunk7SmallFixtureSelection.AreaId || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != AssistedColdInventory.SourceArchiveSha256)
                        errors.Add("F09 cold source lacks its exact owner-seed-derived native Manual identity.");
                }
                else
                {
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", Chunk7AssistedColdInventorySelection.ManualName, "^Manual_[1-9][0-9]*_KMC_C7_ASSISTED_FIXTURE\\.zks$"));
                    if (Fixture?.Working == null || !Chunk7AssistedColdInventorySelection.IsManualLeaf(PersistenceLoad.FileName) || PersistenceLoad.GameId == Fixture.Working.GameId ||
                        !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var assistedColdId) || assistedColdId == Guid.Empty ||
                        string.IsNullOrWhiteSpace(PersistenceLoad.GameName) || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != AssistedColdInventory?.SourceArchiveSha256)
                        errors.Add("Assisted cold source lacks its exact separately minted disposable identity.");
                }
            }
            else if (Scenario == Chunk7BootstrapInventorySelection.Scenario)
            {
                if (PersistenceLoad == null) errors.Add("Bootstrap cold inventory requires its exact native Auto_1 source.");
                else
                {
                    if (string.IsNullOrWhiteSpace(PersistenceLoad.InternalName) || PersistenceLoad.InternalName.Length > 256 || PersistenceLoad.InternalName.Any(char.IsControl))
                        errors.Add("Native bootstrap autosave name is missing or invalid.");
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", PersistenceLoad.InternalName, "^Auto_1\\.zks$"));
                    if (Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId ||
                        !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var mintedBootstrapId) || mintedBootstrapId == Guid.Empty ||
                        string.IsNullOrWhiteSpace(PersistenceLoad.GameName) || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != BootstrapInventory?.SourceArchiveSha256)
                        errors.Add("Bootstrap inventory source lacks its exact separately minted disposable identity.");
                }
            }
            else if (Scenario == Chunk7SmallFixtureSelection.Scenario)
            {
                if (!Chunk7SmallFixtureSelection.IsSource(PersistenceLoad))
                    errors.Add("F09 input is not its exact qualified clean owner seed descriptor.");
                else
                {
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", Chunk7SmallFixtureSelection.SeedInternalName,
                        "^Manual_303_KMC_C7_NO_MODS_OWNER_SEED\\.zks$"));
                    foreach (var anchor in new[] { Fixture?.Working, Fixture?.Baseline })
                        if (anchor == null || anchor.GameId == PersistenceLoad.GameId || anchor.Sha256 == PersistenceLoad.Sha256 ||
                            anchor.FileName == PersistenceLoad.FileName || anchor.InternalName == PersistenceLoad.InternalName)
                            errors.Add("F09 owner seed must remain distinct from protected Working and Baseline.");
                }
            }
            else if (Scenario == Chunk7StockMammothFixtureSelection.Scenario)
            {
                if (!Chunk7StockMammothFixtureSelection.IsSource(PersistenceLoad))
                    errors.Add("Stock Mammoth fixture input is not its exact qualified clean owner seed descriptor.");
                else
                {
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", Chunk7SmallFixtureSelection.SeedInternalName,
                        "^Manual_303_KMC_C7_NO_MODS_OWNER_SEED\\.zks$"));
                    foreach (var anchor in new[] { Fixture?.Working, Fixture?.Baseline })
                        if (anchor == null || anchor.GameId == PersistenceLoad.GameId || anchor.Sha256 == PersistenceLoad.Sha256 ||
                            anchor.FileName == PersistenceLoad.FileName || anchor.InternalName == PersistenceLoad.InternalName)
                            errors.Add("Stock Mammoth owner seed must remain distinct from protected Working and Baseline.");
                }
            }
            else if (Scenario == Chunk7SmallCalibrationSelection.Scenario && SmallCalibration?.UsesFixtureManualField == true)
            {
                if (PersistenceLoad == null) errors.Add("F09 Small calibration requires its exact qualified fixture Manual.");
                else
                {
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", Chunk7SmallFixtureManualSourceSelection.NativeName,
                        "^Manual_[1-9][0-9]*_KMC_C7_SMALL_FIXTURE\\.zks$"));
                    if (Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId ||
                        !Chunk7SmallFixtureManualSourceSelection.IsNativeManualLeaf(PersistenceLoad.FileName) ||
                        !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var fixtureGameId) || fixtureGameId == Guid.Empty ||
                        PersistenceLoad.Sha256 == Fixture.Working.Sha256 || PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 ||
                        PersistenceLoad.Sha256 != SmallCalibration.FixtureSource?.SourceArchiveSha256)
                        errors.Add("F09 Small Manual lacks its exact separately minted disposable identity.");
                }
            }
            else if (Scenario == Chunk7SmallCalibrationSelection.Scenario && SmallCalibration?.UsesManualField == true)
            {
                if (PersistenceLoad == null) errors.Add("Small Manual calibration requires its exact qualified field Manual.");
                else
                {
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", Chunk7AcquiredManualSelection.OutputName, "^Manual_[1-9][0-9]*_KMC_C7_ACQUIRED_FIELD\\.zks$"));
                    if (Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId ||
                        !Chunk7SmallManualSourceSelection.IsNativeManualLeaf(PersistenceLoad.FileName) || !Guid.TryParseExact(PersistenceLoad.GameId, "D", out var smallManualGameId) || smallManualGameId == Guid.Empty ||
                        string.IsNullOrWhiteSpace(PersistenceLoad.GameName) || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != SmallCalibration.ManualSource?.SourceArchiveSha256)
                        errors.Add("Small Manual source lacks its exact separately minted disposable identity.");
                }
            }
            else if (Scenario == Chunk7OrdinaryFieldSelection.Scenario || Scenario == Chunk7SmallCalibrationSelection.Scenario)
            {
                if (PersistenceLoad == null) errors.Add("Read-only field admission requires its exact paid Auto_1 archive.");
                else
                {
                    if (string.IsNullOrWhiteSpace(PersistenceLoad.InternalName) || PersistenceLoad.InternalName.Length > 256 || PersistenceLoad.InternalName.Any(char.IsControl))
                        errors.Add("Native paid autosave name is missing or invalid.");
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", PersistenceLoad.InternalName, "^Auto_1\\.zks$"));
                    if (Fixture?.Working == null || PersistenceLoad.GameId != Fixture.Working.GameId || PersistenceLoad.GameName != Fixture.Working.GameName ||
                        PersistenceLoad.Area != Fixture.Working.Area || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != (Scenario == Chunk7SmallCalibrationSelection.Scenario ? SmallCalibration?.Source?.SourceArchiveSha256 : OrdinaryField?.SourceArchiveSha256))
                        errors.Add("Field admission archive differs from its exact disposable acquisition identity.");
                }
            }
            else if (Scenario == Chunk7ProgressionSelection.Scenario)
            {
                if (Progression?.IsOwned == true || Progression?.IsColdOnly == true)
                    errors.AddRange(Progression.ValidateOwnedDescriptor(PersistenceLoad, Fixture));
                else if (PersistenceLoad == null) errors.Add("Native progression requires its exact same-candidate Manual300 source.");
                else
                {
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", Chunk7ProgressionSelection.SourceName, "^Manual_300_KMC_C7_WORLD\\.zks$"));
                    if (Fixture?.Working == null || PersistenceLoad.GameId != Fixture.Working.GameId || PersistenceLoad.GameName != Fixture.Working.GameName ||
                        PersistenceLoad.Area != Fixture.Working.Area || PersistenceLoad.Sha256 == Fixture.Working.Sha256 ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256 || PersistenceLoad.Sha256 != Progression?.SourceArchiveSha256)
                        errors.Add("Native progression source differs from its declared disposable archive.");
                }
            }
            else if (Scenario == "chunk7-persistence-load")
            {
                if (PersistenceLoad == null) errors.Add("Chunk 7 cold loading requires its exact completed source archive.");
                else
                {
                    var type = ExpectedNativeLoadType;
                    var nativeSlot = type != "Manual";
                    var leaf = schema1 ? "^Manual_812_KMC_P06\\.zks$" : nativeSlot ? "^" + type + "_1\\.zks$" : "^Manual_300_KMC_C7_WORLD\\.zks$";
                    if (nativeSlot && (string.IsNullOrWhiteSpace(PersistenceLoad.InternalName) ||
                        PersistenceLoad.InternalName.Length > 256 || PersistenceLoad.InternalName.Any(char.IsControl)))
                        errors.Add("Chunk 7 native slot name is missing or oversized.");
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad", schema1 ? "KMC_P01" : nativeSlot ? PersistenceLoad.InternalName : "KMC_C7_WORLD", leaf));
                    if (Fixture?.Working == null || PersistenceLoad.GameId != Fixture.Working.GameId ||
                        PersistenceLoad.GameName != Fixture.Working.GameName || PersistenceLoad.Area != ExpectedChunk7ArchiveArea ||
                        PersistenceLoad.Sha256 == Fixture.Baseline?.Sha256)
                        errors.Add("Chunk 7 source must remain in its exact disposable campaign/area and must not alias Baseline.");
                }
            }
            else if (Scenario == "persistence-p07-load" || Scenario == "persistence-p01-load" || Scenario == "persistence-p02-load" || Scenario == "persistence-p03-load" || Scenario == "persistence-p04-load" || Scenario == "persistence-p05-load" || p06)
            {
                if (PersistenceLoad == null) errors.Add("Cold loading requires its actual owned archive identity.");
                else
                {
                    var nativeSlot = p05 && (PersistenceCase == "quick" || PersistenceCase == "auto") ||
                        IsTransitionAutoCase(PersistenceCase);
                    // The integration-absent cold load opens the cleanup archive a
                    // prepare-removal run wrote, under that archive's own name.
                    var cleanup = Scenario == "persistence-p07-load" && (PersistenceCase == "absent-kmc" || (PersistenceCase == "removal-no-dll" || PersistenceCase == "mounted-charge-removal-no-dll"));
                    // A death cold load opens the no-pair archive a death run wrote.
                    var death = Scenario == "persistence-p07-load" && IsDeathCase(PersistenceCase);
                    // An eligibility cold load opens the no-pair archive a size-change run wrote.
                    var eligibility = Scenario == "persistence-p07-load" && IsEligibilityCase(PersistenceCase);
                    // A campaign-B cold load opens B's own manual archive under B's
                    // engine-minted identity, which is exactly NOT the fixture's.
                    var campaignB = Scenario == "persistence-p07-load" && PersistenceCase == "campaign-b";
                    var slotPattern = nativeSlot ? (PersistenceCase == "quick" ? "^Quick_1\\.zks$" : "^Auto_1\\.zks$") :
                        cleanup ? (OwnerStockRemoval == true && PersistenceCase == "removal-no-dll" ?
                            "^Manual_306_KMC_CLEANUP\\.zks$" : "^Manual_301_KMC_CLEANUP\\.zks$") :
                        death ? "^Manual_301_KMC_DEATH\\.zks$" :
                        eligibility ? "^Manual_301_KMC_SIZE\\.zks$" :
                        campaignB ? "^Manual_302_KMC_B\\.zks$" :
                        p05 && PersistenceCase == "queued" ? "^Manual_302_KMC_P01\\.zks$" :
                        p05 && PersistenceCase == "manual-renamed" ? "^Manual_811_KMC_RENAMED\\.zks$" :
                        IsUpgradeConsumer ? "^Manual_1_KMC_P01\\.zks$" : "^Manual_300_KMC_P01\\.zks$";
                    if (nativeSlot && (string.IsNullOrWhiteSpace(PersistenceLoad.InternalName) ||
                        PersistenceLoad.InternalName.Length > 256 || PersistenceLoad.InternalName.Any(char.IsControl)))
                        errors.Add("Cold native slot name is missing or oversized.");
                    errors.AddRange(PersistenceLoad.Validate("persistenceLoad",
                        nativeSlot ? PersistenceLoad.InternalName : cleanup ? "KMC_CLEANUP" : death ? "KMC_DEATH" :
                        eligibility ? "KMC_SIZE" : campaignB ? "KMC_B" : "KMC_P01", slotPattern));
                    // A cross-area source archive is committed after the transition,
                    // so its native header carries the declared destination area.
                    // A transition autosave instead carries the area it actually
                    // committed in: the destination for AfterEntry, the departure
                    // area for BeforeExit.
                    var expectedArea = PersistenceAreaTarget == null ? Fixture?.Working?.Area :
                        IsTransitionAutoCase(PersistenceCase) ? ExpectedTransitionAutoArea :
                        IsCrossAreaCase(PersistenceCase) ? PersistenceAreaTarget.Area : Fixture?.Working?.Area;
                    if (campaignB)
                    {
                        if (Fixture?.Working == null || PersistenceLoad.GameId == Fixture.Working.GameId ||
                            !Guid.TryParse(PersistenceLoad.GameId, out var minted) || minted == Guid.Empty ||
                            string.IsNullOrWhiteSpace(PersistenceLoad.GameName) || PersistenceLoad.Area == Fixture.Working.Area)
                            errors.Add("A campaign-B cold archive must carry B's own minted identity and area, never the fixture's.");
                    }
                    else if (Fixture?.Working == null || (OwnerStockRemoval == true && PersistenceCase == "removal-no-dll" ?
                        PersistenceLoad.GameId != "3f7381f7-aba6-43bf-bae6-39c6a66a7180" ||
                        PersistenceLoad.GameName != "Testy the Modless" ||
                        PersistenceLoad.Area != "b10e86516b6437d45a629931c30936fe" :
                        PersistenceLoad.GameId != Fixture.Working.GameId ||
                        PersistenceLoad.GameName != Fixture.Working.GameName || PersistenceLoad.Area != expectedArea))
                        errors.Add("Cold archive campaign/area differs from the disposable fixture contract.");
                }
            }
            else if (PersistenceLoad != null && OwnerStockRemoval != true) errors.Add("This scenario cannot select a persistence archive.");
            if (chunk7 && PersistenceCase == "multi-area-autosave")
            {
                if (OwnedPairs?.IsOwnerSeedCheckpointSave == true && PersistenceLoad?.Area != OwnedPairs.SourceArea)
                    errors.Add("Owner-seed controlled area entry must load its exact original Manual before transfer.");
                if (PersistenceAreaTarget == null) errors.Add("Chunk 7 area autosave requires its exact native destination.");
                else
                {
                    errors.AddRange(PersistenceAreaTarget.Validate("persistenceAreaTarget", OwnedPairs != null ? OwnedPairs.SourceArea : Fixture?.Working?.Area));
                    if (PersistenceAreaTarget.AutoSaveMode != "AfterEntry") errors.Add("Chunk 7 area autosave requires AfterEntry.");
                    if ((OwnedPairs?.IsOwnerSeedCheckpointSave == true || OwnedPairs?.IsOwnerSeedCheckpointLoad == true) &&
                        (PersistenceAreaTarget.EnterPoint != (OwnedPairs.IsManticoreReturnArea ?
                             Chunk7OwnedPairsSelection.ManticoreReturnEntry : "fd225a93828d26449803a4847947f8c1") ||
                         PersistenceAreaTarget.Area != (OwnedPairs.IsManticoreReturnArea ?
                             Chunk7OwnedPairsSelection.ManticoreReturnArea : "ead426a6c23d39548a670ee515d77df4")))
                        errors.Add("Owner-seed area continuity selects only its disclosed visited stock destination.");
                }
            }
            else if (IsCrossAreaFamilyCase(PersistenceCase))
            {
                if (!p07) errors.Add("A cross-area transfer requires the exact P07 scenario.");
                if (PersistenceAreaTarget == null) errors.Add("A cross-area transfer requires its declared native destination.");
                else errors.AddRange(PersistenceAreaTarget.Validate("persistenceAreaTarget", Fixture?.Working?.Area));
                // The transition autosave already exists; it is only ever loaded.
                if (IsTransitionAutoCase(PersistenceCase) && Scenario != "persistence-p07-load")
                    errors.Add("A transition autosave case is cold-load only.");
                if (IsTransitionAutoCase(PersistenceCase) && PersistenceAreaTarget != null &&
                    PersistenceAreaTarget.AutoSaveMode !=
                    (PersistenceCase == "area-cross-entry-auto" || IsDungeonEntryAutoCase(PersistenceCase) ? "AfterEntry" : "BeforeExit"))
                    errors.Add("A transition autosave case must declare the mode that produced it.");
                // The dungeon entry pins its exact route: the hub entry it passes through and the floor it returns to.
                if (IsDungeonEntryCase(PersistenceCase) && (Scenario != "persistence-p07-save" || PersistenceAreaTarget == null ||
                    PersistenceAreaTarget.EnterPoint != DungeonEntryHubEnterPoint || PersistenceAreaTarget.Area != DungeonEntryHubArea ||
                    PersistenceAreaTarget.AutoSaveMode != "AfterEntry" || Fixture?.Working?.Area != DungeonEntryFloorArea))
                    errors.Add("The dungeon entry requires exactly the roguelike hub entry, AfterEntry, from the Working fixture floor, on the P07 save.");
                // Its reload declares the same route and opens exactly that Auto, committed on the floor of this campaign.
                if (IsDungeonEntryAutoCase(PersistenceCase) && (Scenario != "persistence-p07-load" || PersistenceAreaTarget == null ||
                    PersistenceAreaTarget.EnterPoint != DungeonEntryHubEnterPoint || PersistenceAreaTarget.Area != DungeonEntryHubArea ||
                    PersistenceAreaTarget.AutoSaveMode != "AfterEntry" || Fixture?.Working?.Area != DungeonEntryFloorArea ||
                    PersistenceLoad == null || PersistenceLoad.FileName != "Auto_1.zks" || PersistenceLoad.Area != DungeonEntryFloorArea))
                    errors.Add("The dungeon entry reload opens exactly the entry's Auto_1 on the Working fixture floor, on the P07 load.");
            }
            else if (chunk7 && PersistenceCase == Chunk7OwnedPairsSelection.CapitalArrivalCheckpoint)
            {
                // The one scoped capital admission: exactly the reviewed Oleg's pin, no native autosave.
                if (PersistenceAreaTarget == null || PersistenceAreaTarget.EnterPoint != Chunk7OwnedPairsSelection.CapitalArrivalEntry ||
                    PersistenceAreaTarget.Area != Chunk7OwnedPairsSelection.CapitalArrivalArea || PersistenceAreaTarget.AutoSaveMode != "None" ||
                    PersistenceLoad == null || PersistenceLoad.Area == PersistenceAreaTarget.Area)
                    errors.Add("Capital arrival requires exactly the reviewed capital entry and area with autoSaveMode None, from a non-capital input.");
            }
            else if (PersistenceAreaTarget != null)
                errors.Add("Only an exact cross-area transfer may declare a native destination.");
            if (loadRefusal)
            {
                if (PersistenceAlternate == null) errors.Add("Load-refusal requires its one immutable metadata-only alternate.");
                else
                {
                    errors.AddRange(PersistenceAlternate.Validate("persistenceAlternate", Chunk7OwnedPairsSelection.OwnerSeedManualName,
                        "^Manual_812_KMC_C7_SEED_REFUSAL\\.zks$"));
                    if (PersistenceLoad == null || PersistenceAlternate.Sha256 == PersistenceLoad.Sha256 ||
                        PersistenceAlternate.FileName == PersistenceLoad.FileName || PersistenceAlternate.GameId != PersistenceLoad.GameId ||
                        PersistenceAlternate.GameName != PersistenceLoad.GameName || PersistenceAlternate.Area != PersistenceLoad.Area ||
                        PersistenceAlternate.Sha256 == OwnedPairs.SeedSha256 || Schema1DerivationSha256 != null)
                        errors.Add("Load-refusal alternate must preserve the native campaign/header and differ only in pinned disposable bytes.");
                }
            }
            else if (p06 || Scenario == "persistence-p05-load" && PersistenceCase == "alternating")
            {
                if (PersistenceAlternate == null) errors.Add("Alternating native loads require the second exact archive.");
                else
                {
                    // The failed-load variant is the one P06 derivative that edits
                    // a native member, so it gets its own leaf and must differ in
                    // bytes; the metadata-only 'policy' case is deliberately equal.
                    var failedLoad = IsFailedLoad(PersistenceCase);
                    // The foreign-header derivative is campaign B's own archive
                    // whose KMC member claims A: its native header is B's.
                    var foreignHeader = p06 && PersistenceCase == "foreign-header-campaign";
                    errors.AddRange(PersistenceAlternate.Validate("persistenceAlternate", foreignHeader ? "KMC_B" : p06 ? "KMC_P01" : "KMC_P05_UNMOUNTED",
                        failedLoad ? "^Manual_813_KMC_P06_AREA\\.zks$" :
                        p06 ? "^Manual_812_KMC_P06\\.zks$" : "^Manual_301_KMC_P05_UNMOUNTED\\.zks$"));
                    if (foreignHeader)
                    {
                        if (PersistenceLoad == null || PersistenceAlternate.Sha256 == PersistenceLoad.Sha256 ||
                            PersistenceAlternate.GameId == PersistenceLoad.GameId || !Guid.TryParse(PersistenceAlternate.GameId, out var minted) ||
                            minted == Guid.Empty || PersistenceAlternate.Area == PersistenceLoad.Area)
                            errors.Add("A foreign-header derivative must carry B's own native identity and area, distinct from A's.");
                    }
                    else if (PersistenceLoad == null || ((!p06 || failedLoad) && PersistenceAlternate.Sha256 == PersistenceLoad.Sha256) ||
                        PersistenceAlternate.GameId != PersistenceLoad.GameId ||
                        PersistenceAlternate.GameName != PersistenceLoad.GameName ||
                        PersistenceAlternate.Area != PersistenceLoad.Area)
                        errors.Add("Alternating archive must be distinct and from the exact same native campaign/area.");
                }
            }
            else if (IsFinalize2UpgradeConsumer)
            {
                // F2: the producer's second output, the same actor with its public control deliberately removed.
                if (PersistenceAlternate == null) errors.Add("The F2 upgrade consumer requires the producer's removed-control archive.");
                else
                {
                    errors.AddRange(PersistenceAlternate.Validate("persistenceAlternate", Finalize2RemovedSaveName, "^" + Finalize2RemovedSaveLeaf.Replace(".", "\\.") + "$"));
                    if (PersistenceLoad == null || PersistenceAlternate.Sha256 == PersistenceLoad.Sha256 ||
                        PersistenceAlternate.GameId != PersistenceLoad.GameId || PersistenceAlternate.GameName != PersistenceLoad.GameName ||
                        PersistenceAlternate.Area != PersistenceLoad.Area)
                        errors.Add("The F2 removed-control archive must be distinct and from the exact same native campaign/area.");
                }
            }
            else if (PersistenceAlternate != null) errors.Add("Only exact P05 alternating, the F2 upgrade consumer or P06 validation loads may select a second archive.");
            if (SaveAccessAllowed || !string.IsNullOrEmpty(SaveName))
            {
                errors.Add("Schema v2 uses only its exact fixture write authorization.");
            }

            if (!IsSaveBackedScenario(Scenario))
            {
                errors.Add("scenario is outside the exact save-backed mission allowlist.");
            }

            if (Fixture == null)
            {
                errors.Add("fixture is required for schema-v2 requests.");
                return;
            }

            errors.AddRange(Fixture.Validate());
            if (QualificationSuite == null)
            {
                errors.Add("qualificationSuite is required for schema-v2 requests.");
            }
            else
            {
                errors.AddRange(QualificationSuite.Validate());
            }
            if (Fixture.WriteAuthorization != null)
            {
                var expectedMode = IsManualReviewScenario(Scenario) ? "read-only" : "working-only";
                if (!string.Equals(Fixture.WriteAuthorization.Mode, expectedMode, StringComparison.Ordinal))
                {
                    errors.Add("fixture.writeAuthorization.mode does not match the selected runtime scenario.");
                }
            }
        }
    }

    public sealed class F11NativeAllocationSelection
    {
        internal const string ContractId = "f11-native-allocation-v1";
        internal const string HelperSha256 = "fd7454205bc1b9be2e777f470b40559ed86c7c903dc9a338bd9cda41fab3c13d";
        internal const string MonoSha256 = "9dde653c0eda16e02441437e64faa058cda6c5c8c82a193b17895249b2099534";
        internal const string HelperLeaf = "KmcF11AllocationProbe.dll";

        public string Contract { get; set; }
        public bool BaseGameOnly { get; set; }
        public string Path { get; set; }
        public string Sha256 { get; set; }
        public string LoadedMonoPath { get; set; }
        public string LoadedMonoSha256 { get; set; }

        internal static string ExpectedPath(string runId, string evidenceRoot)
        {
            var evidence = System.IO.Path.GetFullPath(evidenceRoot);
            if (!string.Equals(System.IO.Path.GetFileName(evidence), runId, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(evidence)), "runtime-evidence", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("F11 evidence root is not the run-owned lab path.");
            var lab = System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(evidence));
            return System.IO.Path.Combine(lab, "runtime-staging", runId, "f11-native-probe", HelperLeaf);
        }

        internal static string ExpectedMonoPath()
        {
            var executable = Process.GetCurrentProcess().MainModule.FileName;
            return System.IO.Path.Combine(System.IO.Path.GetDirectoryName(executable), "MonoBleedingEdge", "EmbedRuntime", "mono-2.0-bdwgc.dll");
        }

        internal IEnumerable<string> Validate(string runId, string evidenceRoot)
        {
            if (Contract != ContractId || !BaseGameOnly ||
                Sha256 != HelperSha256 || LoadedMonoSha256 != MonoSha256 ||
                !string.Equals(LoadedMonoPath, ExpectedMonoPath(), StringComparison.OrdinalIgnoreCase))
                yield return "F11 native observer contract, staging mode or reviewed binary identity differs.";
            if (string.IsNullOrEmpty(runId) || !Regex.IsMatch(runId, "^[A-Za-z0-9._-]{1,120}$") || string.IsNullOrEmpty(evidenceRoot) ||
                string.IsNullOrEmpty(Path) || !System.IO.Path.IsPathRooted(Path) ||
                !string.Equals(System.IO.Path.GetFullPath(Path), ExpectedPath(runId, evidenceRoot), StringComparison.OrdinalIgnoreCase))
                yield return "F11 native observer must use the exact run-owned staging path.";
        }
    }

    public sealed class RuntimeQualificationSuiteIdentity
    {
        public string SuiteId { get; set; }

        public string SnapshotSha256 { get; set; }

        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrEmpty(SuiteId) || !Regex.IsMatch(SuiteId, "^[A-Za-z0-9._-]{1,120}$", RegexOptions.CultureInvariant))
            {
                errors.Add("qualificationSuite.suiteId is outside the exact runtime allowlist.");
            }

            RuntimeRequest.RequireSha256(errors, SnapshotSha256, "qualificationSuite.snapshotSha256");
            return errors;
        }
    }

    public sealed class RuntimeFixtureIdentity
    {
        public RuntimeSaveDescriptor Baseline { get; set; }

        public RuntimeSaveDescriptor Working { get; set; }

        public RuntimeSaveWriteAuthorization WriteAuthorization { get; set; }

        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (Baseline == null)
            {
                errors.Add("fixture.baseline is required.");
            }
            else
            {
                errors.AddRange(Baseline.Validate("fixture.baseline", RuntimeRequest.BaselineSaveName, "^Manual_[0-9]+_KMC_AUTOMATION_BASELINE\\.zks$"));
            }

            if (Working == null)
            {
                errors.Add("fixture.working is required.");
            }
            else
            {
                errors.AddRange(Working.Validate("fixture.working", RuntimeRequest.WorkingSaveName, "^Manual_[0-9]+_KMC_AUTOMATION_WORKING\\.zks$"));
            }

            if (Baseline != null && Working != null)
            {
                if (string.Equals(Baseline.FileName, Working.FileName, StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add("fixture save leaves must be distinct.");
                }

                if (!string.Equals(Baseline.GameId, Working.GameId, StringComparison.Ordinal) ||
                    !string.Equals(Baseline.GameName, Working.GameName, StringComparison.Ordinal) ||
                    !string.Equals(Baseline.Area, Working.Area, StringComparison.Ordinal))
                {
                    errors.Add("fixture GameId, GameName, and Area must match as raw ordinal strings.");
                }
            }

            if (WriteAuthorization == null)
            {
                errors.Add("fixture.writeAuthorization is required.");
            }
            else
            {
                errors.AddRange(WriteAuthorization.Validate(Working));
            }

            return errors;
        }
    }

    // What a run of bearboar-cold is told beside its cold source: whom the save run recorded, how many seconds of game time to let
    // pass after the load (a timed growth may run out in them), and the outcome its reader expects. The game judges neither outcome.
    public sealed class BearBoarColdSelection
    {
        public const int MaximumWaitSeconds = 120;
        public string RiderId { get; set; }
        public string MountId { get; set; }
        public string ProfileId { get; set; }
        public int WaitSeconds { get; set; }
        public string Expect { get; set; }
        // none; carry: one ordinary area change of the restored pair; expire: the same, with the mount's timed growth forced to run
        // out between the departure and the arrival (a declared clock step, not play); lapse: no area change, and of two saved pairs the
        // first mount loses its growth while the save is being loaded, before the product shows either pair (forced as well).
        public string Transfer { get; set; }
        // Only the loading run of a save plan named for it (bearboar-bear-saveroof): the run puts a slab over the pair before it gets off. Every other
        // run, an ordinary area change among them, gets off under the open hall.
        public bool Roof { get; set; }

        // The cold source of this scenario: the declared Manual of its one save run, the three foundation identities and no hostile.
        internal static List<string> Errors(RuntimeRequest request)
        {
            var errors = new List<string>();
            var source = request.CavalierCold;
            var selection = request.BearBoarCold;
            var manual = source?.Manual;
            var producer = RuntimeRequest.BearBoarProducer(request.RunId);
            if (producer == null || source?.ProducerRunId != producer) errors.Add("Bear and Boar cold source");
            Guid minted;
            if (manual == null || manual.FileName != CavalierColdSource.PlanSaveLeaf(request.RunId) || manual.InternalName != CavalierColdSource.PlanSaveName(request.RunId) || manual.Length <= 0 ||
                manual.Sha256 == null || !Regex.IsMatch(manual.Sha256, "^[0-9a-f]{64}$") ||
                !Guid.TryParse(manual.GameId ?? "", out minted) || minted == Guid.Empty || string.IsNullOrWhiteSpace(manual.GameName) ||
                manual.Area == null || !Regex.IsMatch(manual.Area, "^[0-9a-f]{32}$"))
                errors.Add("The Bear and Boar cold source is not the declared Manual of a save run.");
            var ids = new[] { source?.MainId, source?.OwnerId, source?.PetId, selection?.RiderId, selection?.MountId };
            var closing = RuntimeRequest.ClosingCold(request.RunId);
            if (closing ? !Guid.TryParse(source?.ChargeTargetId, out minted) || ids.Contains(source.ChargeTargetId) : source?.ChargeTargetId != null) errors.Add("Only the load of a saved fight names its hostile.");
            if (closing && (selection?.Expect != "on-foot" || selection.WaitSeconds != 0 || selection.Transfer != "none")) errors.Add("The load of the saved fight expects the rider on foot at once and changes no area.");
            if (ids.Any(string.IsNullOrWhiteSpace) || ids.Distinct(StringComparer.Ordinal).Count() != 5)
                errors.Add("The Bear and Boar cold run names five distinct identities.");
            if (selection == null || selection.WaitSeconds < 0 || selection.WaitSeconds > MaximumWaitSeconds ||
                selection.Expect != "restored" && selection.Expect != "on-foot" ||
                selection.ProfileId == null || !Regex.IsMatch(selection.ProfileId, "^[A-Za-z0-9._-]{1,80}$"))
                errors.Add("The Bear and Boar cold selection needs the saved profile, a wait of 0 to " + MaximumWaitSeconds + " seconds and a known outcome.");
            if (selection == null || selection.Transfer != "none" && selection.Transfer != "carry" && selection.Transfer != "expire" && selection.Transfer != "lapse" ||
                (selection.Transfer == "lapse") != (producer != null && producer.Contains("-savepairs-")) || selection.Transfer == "lapse" && selection.Expect != "on-foot" ||
                selection.Transfer == "carry" && selection.Expect != "restored" || selection.Transfer == "expire" && (selection.Expect != "on-foot" || selection.WaitSeconds != 0))
                errors.Add("The Bear and Boar cold run carries a restored pair, or lets its growth run out on the way, or changes no area.");
            // The dwarf's route exists for the restart followed by an area change: without the second it proves nothing it is named for.
            if (RuntimeRequest.DwarfHorseSave(request.RunId) && (selection?.Transfer != "carry" || selection.Expect != "restored"))
                errors.Add("The dwarf's load on the Horse carries its restored pair to another area.");
            // A recovery load has its own steps and record: nobody rides at the save, and no other outcome or area change is declared for it.
            if (RuntimeRequest.RecoverySave(request.RunId) && (selection?.Transfer != "none" || selection.Expect != "on-foot" || selection.WaitSeconds != 0 || selection.ProfileId != RecoveryProfile))
                errors.Add("The load of a recovery save begins on foot and declares nothing else.");
            if (selection != null && (selection.Roof != (producer != null && producer.Contains("-saveroof-")) || selection.Roof && selection.Transfer != "carry"))
                errors.Add("Only the loading run of the roof's own save plan, carried to another area, gets off under a roof.");
            return errors;
        }

        // The pair a plan's save is for, asked in the frame of the write: still mounted, on the rider's own companion, and the very pair that got on.
        internal const string RecoveryProfile = "recovery";
        internal static string SaveRefusal(bool mounted, string pairMount, string companion, string pair, string declaredPair) =>
            !mounted ? "the rider is not mounted" : string.IsNullOrEmpty(companion) || pairMount != companion ? "the rider is on another animal" :
            string.IsNullOrEmpty(declaredPair) || pair != declaredPair ? "it is another pair than the one that got on" : null;

        // Where several riders got on in one plan, each is held to the pair its own last order made (rider to pair), whoever got on after it.
        internal static string SaveRefusal(bool mounted, string pairMount, string companion, string pair, IDictionary<string, string> made, string rider)
        {
            string own = null;
            if (rider != null) made.TryGetValue(rider, out own);
            return SaveRefusal(mounted, pairMount, companion, pair, own);
        }
    }

    // The reviewed plan of one cavalier-plan run, delivered whole: the plan and the manifest of reviewed plans as LF text, each with its hash.
    public sealed class CavalierPlanSelection
    {
        public string Name { get; set; }
        public string Sha256 { get; set; }
        public string ManifestSha256 { get; set; }
        public string Text { get; set; }
        public string Manifest { get; set; }

        internal static string Hash(string text)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(new System.Text.UTF8Encoding(false).GetBytes(text))).Replace("-", "").ToLowerInvariant();
        }

        // Both texts are exactly their declared hashes. The listing itself is read by the engine (RuntimeAutomationHost.PlanListed).
        internal bool Exact => !string.IsNullOrEmpty(Name) && !string.IsNullOrEmpty(Text) && !string.IsNullOrEmpty(Manifest) && Text.IndexOf('\r') < 0 && Manifest.IndexOf('\r') < 0 &&
            Hash(Text) == Sha256 && Hash(Manifest) == ManifestSha256;
    }

    public sealed class CavalierColdSource
    {
        public const string ManualLeaf = "Manual_1_KMC_CAV.zks";
        public const string ManualName = "KMC_CAV";
        internal const string ChargeName = "KMC_CAV_CHARGE";
        internal const string ChargeLeaf = "Manual_2_KMC_CAV_CHARGE.zks";
        internal const string PartyName = "KMC_CAV_PARTY";
        internal const string PartyLeaf = "Manual_2_KMC_CAV_PARTY.zks";
        internal const string OwnName = "KMC_CAV_OWN";
        internal const string OwnLeaf = "Manual_2_KMC_CAV_OWN.zks";
        internal const string BearBoarName = "KMC_BEARBOAR";
        internal const string BearBoarLeaf = "Manual_2_KMC_BEARBOAR.zks";
        internal const string RecoveryName = "KMC_RECOVERY";
        internal const string RecoveryLeaf = "Manual_2_KMC_RECOVERY.zks";
        internal const string AgainName = "KMC_RECOVERY_NEW";
        internal const string AgainLeaf = "Manual_3_KMC_RECOVERY_NEW.zks";
        internal const string DwarfHorseName = "KMC_DWARFHORSE";
        internal const string DwarfHorseLeaf = "Manual_2_KMC_DWARFHORSE.zks";
        // The one Manual a plan's save step writes and its cold runs load: named by the run on either side, never by the other's.
        internal static string PlanSaveName(string run) => RuntimeRequest.DwarfHorseSave(run) ? DwarfHorseName : RuntimeRequest.RecoveryAgain(run) ? AgainName : RuntimeRequest.RecoverySave(run) ? RecoveryName : BearBoarName;
        internal static string PlanSaveLeaf(string run) => RuntimeRequest.DwarfHorseSave(run) ? DwarfHorseLeaf : RuntimeRequest.RecoveryAgain(run) ? AgainLeaf : RuntimeRequest.RecoverySave(run) ? RecoveryLeaf : BearBoarLeaf;
        // The Manual a plan begins from, and the game's own number for the next one beside it.
        internal static string PlanInputLeaf(string run) => RuntimeRequest.RecoveryInput(run) != null ? RecoveryLeaf : ManualLeaf;
        internal static string PlanInputName(string run) => RuntimeRequest.RecoveryInput(run) != null ? RecoveryName : ManualName;
        internal static int PlanSaveNumber(string run) => RuntimeRequest.RecoveryInput(run) != null ? 3 : 2;
        public string ChargeTargetId { get; set; }
        public const string SpentLeaf = "Manual_2_KMC_CAV_SPENT.zks";
        public const string SpentName = "KMC_CAV_SPENT";
        public string ProducerRunId { get; set; }
        public RuntimeSaveDescriptor Manual { get; set; }
        public string MainId { get; set; }
        public string OwnerId { get; set; }
        public string PetId { get; set; }
        // Only for the public cold runs: the second pair of the PUB campaign.
        public string PawOwnerId { get; set; }
        public string PawPetId { get; set; }

        internal static List<string> Errors(CavalierColdSource source, bool spentReload = false, bool chargeReload = false, bool partyReload = false, bool ownReload = false, string run = null)
        {
            var errors = new List<string>();
            if (source == null) { errors.Add("The Cavalier isolated-cold scenario requires its cold source."); return errors; }
            var manual = source.Manual;
            Guid minted;
            if (source.ProducerRunId == null || !System.Text.RegularExpressions.Regex.IsMatch(source.ProducerRunId, "^[A-Za-z0-9._-]{1,120}$"))
                errors.Add("The cold source names no exact producer run.");
            if (manual == null || manual.FileName != (chargeReload ? ChargeLeaf : partyReload ? PartyLeaf : ownReload ? OwnLeaf : spentReload ? SpentLeaf : PlanInputLeaf(run)) ||
                manual.InternalName != (chargeReload ? ChargeName : partyReload ? PartyName : ownReload ? OwnName : spentReload ? SpentName : PlanInputName(run)) || manual.Length <= 0 ||
                manual.Sha256 == null || !System.Text.RegularExpressions.Regex.IsMatch(manual.Sha256, "^[0-9a-f]{64}$") ||
                !Guid.TryParse(manual.GameId ?? "", out minted) || minted == Guid.Empty || string.IsNullOrWhiteSpace(manual.GameName) ||
                manual.Area == null || !System.Text.RegularExpressions.Regex.IsMatch(manual.Area, "^[0-9a-f]{32}$"))
                errors.Add("The cold source Manual is not the exact declared Manual of a real created campaign.");
            var ids = new[] { source.MainId, source.OwnerId, source.PetId };
            if (chargeReload || partyReload || ownReload ? !Guid.TryParse(source.ChargeTargetId, out var target) || target == Guid.Empty ||
                ids.Contains(source.ChargeTargetId) : source.ChargeTargetId != null) errors.Add("Charge target identity");
            if (ids.Any(string.IsNullOrWhiteSpace) || ids.Distinct(StringComparer.Ordinal).Count() != 3)
                errors.Add("The cold source does not name three distinct main, owner and pet identities.");
            return errors;
        }
    }

    public sealed class RuntimeSaveDescriptor
    {
        public string InternalName { get; set; }

        public string FileName { get; set; }

        public string Sha256 { get; set; }

        public long Length { get; set; }

        public long LastWriteTimeUtcTicks { get; set; }

        public string GameId { get; set; }

        public string GameName { get; set; }

        public string Area { get; set; }

        internal IReadOnlyList<string> Validate(string prefix, string expectedName, string fileNamePattern)
        {
            var errors = new List<string>();
            if (!string.Equals(InternalName, expectedName, StringComparison.Ordinal))
            {
                errors.Add(prefix + ".internalName is not exact.");
            }

            if (string.IsNullOrEmpty(FileName) || !Regex.IsMatch(FileName, fileNamePattern, RegexOptions.CultureInvariant))
            {
                errors.Add(prefix + ".fileName is not a canonical KMC fixture leaf.");
            }

            RuntimeRequest.RequireSha256(errors, Sha256, prefix + ".sha256");
            if (Length <= 0)
            {
                errors.Add(prefix + ".length must be positive.");
            }

            if (LastWriteTimeUtcTicks <= 0 || LastWriteTimeUtcTicks > DateTime.MaxValue.Ticks)
            {
                errors.Add(prefix + ".lastWriteTimeUtcTicks is outside the DateTime range.");
            }

            RuntimeRequest.RequireGuid(errors, GameId, prefix + ".gameId");
            RuntimeRequest.Require(errors, GameName, prefix + ".gameName");
            if (!RuntimeRequest.IsLowerHex(Area, 32))
            {
                errors.Add(prefix + ".area must be an exact lowercase 32-character blueprint GUID.");
            }

            return errors;
        }
    }

    // The exact native destination of an ordinary cross-area transfer. Both the
    // enter point and its area are declared so the scenario can verify the
    // resolved blueprint rather than trusting whatever the engine loads.
    public sealed class RuntimeAreaTransitionTarget
    {
        public string EnterPoint { get; set; }

        public string Area { get; set; }

        public string AutoSaveMode { get; set; }

        internal IReadOnlyList<string> Validate(string prefix, string workingArea)
        {
            var errors = new List<string>();
            if (!RuntimeRequest.IsLowerHex(EnterPoint, 32))
                errors.Add(prefix + ".enterPoint must be an exact lowercase 32-character blueprint GUID.");
            if (!RuntimeRequest.IsLowerHex(Area, 32))
                errors.Add(prefix + ".area must be an exact lowercase 32-character blueprint GUID.");
            if (Area != null && Area == workingArea)
                errors.Add(prefix + ".area must differ from the loaded fixture area for a real transfer.");
            if (AutoSaveMode != "BeforeExit" && AutoSaveMode != "AfterEntry")
                errors.Add(prefix + ".autoSaveMode must be an ordinary authored BeforeExit or AfterEntry transition.");
            return errors;
        }
    }

    public sealed class RuntimeSaveWriteAuthorization
    {
        public string Mode { get; set; }

        public string AllowedInternalName { get; set; }

        public string AllowedFileName { get; set; }

        public bool BaselineImmutable { get; set; }

        internal IReadOnlyList<string> Validate(RuntimeSaveDescriptor working)
        {
            var errors = new List<string>();
            var workingOnly = string.Equals(Mode, "working-only", StringComparison.Ordinal);
            var readOnly = string.Equals(Mode, "read-only", StringComparison.Ordinal);
            if (!workingOnly && !readOnly)
            {
                errors.Add("fixture.writeAuthorization.mode must be working-only or read-only.");
            }

            if (workingOnly && !string.Equals(AllowedInternalName, RuntimeRequest.WorkingSaveName, StringComparison.Ordinal))
            {
                errors.Add("fixture.writeAuthorization.allowedInternalName is not exact.");
            }

            if (workingOnly && (working == null || !string.Equals(AllowedFileName, working.FileName, StringComparison.Ordinal)))
            {
                errors.Add("fixture.writeAuthorization.allowedFileName does not match Working.");
            }

            if (readOnly && (!string.IsNullOrEmpty(AllowedInternalName) || !string.IsNullOrEmpty(AllowedFileName)))
            {
                errors.Add("fixture.writeAuthorization read-only mode must not name an allowed save target.");
            }

            if (!BaselineImmutable)
            {
                errors.Add("fixture.writeAuthorization must require baseline immutability.");
            }

            return errors;
        }
    }

    public sealed class RuntimeSubscenarioResult
    {
        private static readonly HashSet<string> MissionScenarios = new HashSet<string>(StringComparer.Ordinal)
        {
            "chunk7-two-pair-combat-rider-first", "chunk7-two-pair-combat-mount-first",
            "chunk7-two-pair-realtime-core", "chunk7-two-pair-realtime-casting", "chunk7-two-pair-realtime-charge",
            "chunk7-two-pair-native-life-cleanup",
            "C7-combat-fixture", "C7-combat-native-mounts", "C7-combat-restored-mounts", "C7-combat-native-orders", "C7-combat-pair-a-full-activation",
            "C7-combat-pair-b-full-activation", "C7-combat-tb-charge-refusal", "C7-combat-refresh", "C7-combat-r1-round-release",
            "C7-combat-native-pending-survivor", "C7-combat-local-cleanup-failure", "C7-combat-permanent-horse-removal-refusal", "C7-combat-registered-disable-local-failure", "C7-combat-attack-modes-mounted-off", "C7-combat-attack-modes-mounted-on", "C7-combat-attack-modes-unmounted-control", "C7-combat-reaction-disengage-opportunity", "C7-combat-reaction-defensive-cast", "C7-combat-staged-move-cast-move", "C7-combat-staged-double-move-ranged", "C7-combat-staged-ranged-approach", "C7-combat-cleanup", "C7-combat-runtime", "C7-combat-interrupted",
            "C7-life-safe-native-damage", "C7-life-native-callback", "C7-life-healthy-neighbour", "C7-life-independent-survivor", "C7-life-prone-native-heal", "C7-life-prone-stand-up-opportunity",
            "C7-rt-charge-default-off", "C7-rt-concurrent-primary", "C7-rt-companion-native-action", "C7-rt-player-click-integrity", "C7-combat-first-action-mount", "C7-rt-local-cancel", "C7-rt-unmounted-native-control",
            "C7-rt-native-casting", "C7-rt-casting-neighbour", "C7-rt-charge-native-success", "C7-rt-charge-neighbour-movement", "C7-rt-charge-native-cancel",
            "chunk7-owned-two-pair-campaign", "C7-owned-pairs-inherited-custody", "chunk7-acquired-manual-derivative", "C7-acquired-manual-source", "C7-acquired-manual-native-load", "C7-acquired-manual-restored-owner", "C7-acquired-manual-native-field", "C7-acquired-manual-numbering", "C7-acquired-manual-native-save", "C7-acquired-manual-no-arrangement", "C7-acquired-manual-cleanup", "C7-acquired-manual-runtime", "C7-acquired-manual-interrupted",
            "chunk7-manual-derived-acquisition", "C7-manual-derived-source", "C7-manual-derived-native-load", "C7-manual-derived-eligibility", "C7-manual-derived-native-choices", "C7-manual-derived-native-field", "C7-manual-derived-native-manual-save", "C7-manual-derived-cleanup", "C7-manual-derived-runtime", "C7-manual-derived-interrupted",
            "chunk7-cumulative-acquisition", "C7-cumulative-source", "C7-cumulative-native-load", "C7-cumulative-eligibility", "C7-cumulative-native-choices", "C7-cumulative-native-field", "C7-cumulative-native-manual-save", "C7-cumulative-cleanup", "C7-cumulative-runtime", "C7-cumulative-interrupted",
            "chunk7-bootstrap-manual-seed", "C7-manual-seed-source", "C7-manual-seed-native-load", "C7-manual-seed-native-save", "C7-manual-seed-no-arrangement", "C7-manual-seed-cleanup", "C7-manual-seed-runtime", "C7-manual-seed-interrupted",
            "chunk7-small-fixture-preparation", "C7-small-fixture-source", "C7-small-fixture-native-load", "C7-small-fixture-native-choices", "C7-small-fixture-unmounted-field", "C7-small-fixture-native-manual", "C7-small-fixture-cleanup", "C7-small-fixture-runtime", "C7-small-fixture-interrupted",
            "chunk7-stock-mammoth-fixture-preparation", "C7-stock-mammoth-source", "C7-stock-mammoth-native-load", "C7-stock-mammoth-native-choices", "C7-stock-mammoth-native-manual", "C7-stock-mammoth-cleanup", "C7-stock-mammoth-runtime", "C7-stock-mammoth-interrupted",
            "chunk7-assisted-cold-inventory", "C7-assisted-cold-source", "C7-assisted-cold-native-load", "C7-assisted-cold-readonly", "C7-assisted-cold-selector", "C7-assisted-cold-cleanup", "C7-assisted-cold-runtime", "C7-assisted-cold-interrupted",
            "chunk7-bootstrap-cold-inventory", "C7-bootstrap-inventory-source", "C7-bootstrap-inventory-native-load", "C7-bootstrap-inventory-readonly", "C7-bootstrap-inventory-cleanup", "C7-bootstrap-inventory-runtime", "C7-bootstrap-inventory-interrupted",
            "chunk7-assisted-fixture-preparation", "C7-assisted-preflight", "C7-assisted-native-start", "C7-assisted-story", "C7-assisted-setup", "C7-assisted-native-choices", "C7-assisted-manual", "C7-assisted-cleanup", "C7-assisted-runtime", "C7-assisted-interrupted",
            "chunk7-native-main-bootstrap", "C7-bootstrap-preflight", "C7-bootstrap-native-start", "C7-bootstrap-native-world", "C7-bootstrap-autosave", "C7-bootstrap-cleanup", "C7-bootstrap-runtime", "C7-bootstrap-interrupted",
            "chunk7-small-profile-calibration", "C7-small-readonly-source", "C7-small-native-party-placement", "C7-small-production-mount", "C7-small-native-ground", "C7-small-rider-primary", "C7-small-mount-primary", "C7-small-scroll-presentation", "C7-small-potion-presentation", "C7-small-native-dismount", "C7-small-native-pose-observation", "C7-small-cleanup", "C7-small-runtime", "C7-small-interrupted",
            "chunk7-native-progression", "C7-progression-cold-source", "C7-progression-native-operation", "C7-progression-cold-continuation", "C7-progression-mammoth-field", "C7-progression-cleanup", "C7-progression-runtime", "C7-progression-interrupted",
            "chunk7-ordinary-field-admission", "C7-field-readonly-source", "C7-field-native-party-placement", "C7-field-cleanup", "C7-field-runtime", "C7-field-interrupted",
            "chunk7-ordinary-acquisition", "C7-ordinary-fixture", "C7-ordinary-native-choices", "C7-ordinary-native-autosave",
            "C7-ordinary-native-field-inventory", "C7-ordinary-cleanup", "C7-ordinary-runtime", "C7-ordinary-interrupted",
            "chunk7-persistence-save", "chunk7-persistence-load", "C7-persistence-two-native-mounts", "C7-persistence-one-native-mount-legacy-source",
            "C7-persistence-native-category-all-pair-archive", "C7-persistence-cold-all-pair-identity-and-no-prepare",
            "C7-persistence-owned-schema1-source", "C7-persistence-owner-seed-restored-start", "C7-persistence-schema1-native-restoration", "C7-persistence-schema1-native-resave", "C7-persistence-schema2-native-resave", "C7-persistence-current-migration-native-load", "C7-persistence-current-migration-continuation",
            "C7-persistence-three-native-loads", "C7-persistence-three-native-area-transfers",
            "C7-persistence-capital-arrival-retirement", "C7-persistence-capital-arrival-native-manual", "C7-persistence-capital-arrival-cold",
            "C7-persistence-nonselected-mount-save-deferral", "C7-persistence-owned-worker-cancel-drain",
            "C7-persistence-native-continuation", "C7-persistence-all-pair-area-before-autosave", "C7-persistence-native-combat-continuation", "C7-persistence-cleanup", "C7-persistence-runtime", "C7-persistence-interrupted",
            "C7-persistence-six-native-mounts", "C7-persistence-six-mounted-archive", "C7-persistence-six-native-continuation",
            "chunk7-two-pair-exploration", "C7-world-fixture", "C7-world-native-acquisition", "C7-world-owner-seed-setup", "C7-world-two-native-mounts",
            "C7-world-selection-routing", "C7-world-independent-dismount", "C7-world-cycles", "C7-world-sampling", "C7-world-cleanup", "C7-world-runtime", "C7-world-visual", "C7-world-interrupted",
            "C7-world-owner-seed-manual", "C7-small-third-horse-native-setup", "C7-small-third-horse-native-manual", "C7-f09-fourth-horse-native-setup", "C7-f09-fourth-horse-native-manual",
            "C7-world-owner-surface-mount", "C7-world-owner-surface-legs", "C7-world-turn-based-door",
            "C7-six-native-mounts", "C7-six-selection-routing", "C7-six-cycles", "C7-six-sampling",
            "persistence-p07-save", "persistence-p07-load", "persistence-p01-save", "persistence-p01-load", "persistence-p02-save", "persistence-p02-load", "persistence-p03-save", "persistence-p03-load", "persistence-p04-save", "persistence-p04-load", "persistence-p05-save", "persistence-p05-load", "persistence-p06-load",
                    "C4-LIFE-rider-incapacitation",
        "C4-LIFE-rider-death-live-command",
        "C4-LIFE-mount-death-live-command",
        "C4-TARGETING-rider-heal",
        "C4-TARGETING-rider-hostile",
        "C4-TARGETING-mount-heal",
        "C4-TARGETING-mount-hostile",
        "C4-TARGETING-area-unmounted", "C4-TARGETING-area-both",
        "C4-GROUND-mounted-arrival",
        "C4-GROUND-unmounted-arrival",
        "C4-HORSE-mounted-three-primaries",
        "C4-HORSE-unmounted-strike-recovery",
        "C4-OBSTRUCTION-ranged-native-geometry", "C4-RANGED-native-mixed-range", "C4-INTERRUPT-melee-pause-resume", "C4-INTERRUPT-melee-pause-stop-recover", "C4-INTERRUPT-melee-moving-target", "C4-INTERRUPT-melee-retarget-windup", "C4-INTERRUPT-melee-target-death-windup", "C4-INTERRUPT-melee-target-death-midroutine", "C4-INTERRUPT-ranged-pause-resume", "C4-INTERRUPT-ranged-pause-stop-recover", "C4-INTERRUPT-ranged-moving-target", "C4-INTERRUPT-ranged-retarget-windup", "C4-INTERRUPT-ranged-retarget-inflight", "C4-INTERRUPT-ranged-target-death-windup", "C4-INTERRUPT-ranged-target-death-inflight", "C4-INSPECTION-rider", "C4-INSPECTION-mount", "C4-SESSION-RT-1", "C4-SESSION-RT-2", "C4-SESSION-RT-3", "C4-SESSION-TB-1", "C4-SESSION-TB-2", "C4-SESSION-TB-3",
        "C4-SUSTAINED-melee-adjacent-held",
            "C4-SUSTAINED-melee-adjacent-repeat",
            "C4-SUSTAINED-melee-approach-held",
            "C4-SUSTAINED-melee-approach-repeat",
            "C4-SUSTAINED-ranged-adjacent-held",
            "C4-SUSTAINED-ranged-adjacent-repeat",
            "C4-SUSTAINED-ranged-approach-held",
            "C4-SUSTAINED-ranged-approach-repeat",
            "C4-SUSTAINED-TB-rider-first",
            "C4-SUSTAINED-TB-mount-first",
            "C4-SUSTAINED-TB-rider-exhausted",
            "C4-SUSTAINED-TB-mount-exhausted",
            "C4-SUSTAINED-TB-early-end",
            "C4-SUSTAINED-TB-after-early-end",
            "C6D-move-cast-move", "C6D-cast-then-move", "C6D-double-move-ranged", "C6D-movement-exhausted", "C6D-auto-stop-boundary",
            "C6E-swift-on-own-turn", "C6E-swift-out-of-turn", "C6E-attack-on-mount-observed", "C6E-reaction-window",
            "F3-tb-setup", "F3-tb-a-round1", "F3-tb-b-round1", "F3-tb-a-step", "F3-tb-b-charge", "F3-tb-a-double", "F3-tb-b-dismount", "F3-rt-mounted-marker", "F3-rt-unmounted-marker", "F3-rt-attack", "F2-placement", "F2-strings", "F2-mount-cycle", "F2-alias-and-removal", "F2-charge-mounted", "F2-refusals", "F2-charge-unmounted", "S8-tb", "S8-inventory", "S8-weapon", "S8-existing", "S8-retrain", "S8-mount-horse", "S8-control", "S8-dog", "S8-mixed", "S8-mixed-reverse", "S8-archetype", "S8-tiers", "S8-smite", "S7-rt-charge", "S7-rt-cancel", "S7-tb-charge", "S7-pounce", "S7-queue", "S7-lane", "S7-reforce", "S6-selection", "S6-rt-defense", "S6-rt-isolation", "S6-rider-feat", "S6-tb-economy", "S6-forced-hit", "MS-selection", "MS-equipment", "MS-pairs", "MS-check-rt", "MS-rider-feat", "MS-check-tb", "S5-inventory", "S5-medium-control", "S5-acquire", "S5-medium-refused", "S5-boot", "S5-rigs", "S5-actions", "S5-body-actions", "S5-left-handed", "S5-size-change", "S5-growth", "S5-pet-level", "S5-stock-dog", "S5-replacement",
            "S4-ui-clean", "F4-melee-engage", "S4-ranged-retarget", "S4-controls", "S4-melee-retarget", "S4-hold-no-chase", "S4-tb-ordinary-actors", "S4-move-into-combat", "S4-queued-hold", "S4-intent-neighbors", "S3-trap-disarm", "S3-touch-friendly-distant", "S3-touch-held-charge", "S3-touch-hostile", "S3-ranged-distant", "S3-tb-touch-friendly", "S3-tb-insufficient-movement", "C6C-quickened-self", "C6C-standard-self", "C6C-standard-friendly", "C6C-standard-hostile", "C6C-prepared-interrupt-after", "C6C-scroll-interrupt-after", "C6C-invalid-target", "C6C-cancel-before", "C6C-interrupt-before", "C6C-potion-self", "C6C-scroll-friendly", "C6C-full-round", "C6C-movement-policy", "C6C-rider-incapacity", "C6C-mount-incapacity", "C6C-under-threat",
            "C6B-CHARGE-default-off", "C6B-CHARGE-positive", "C6B-CHARGE-below-minimum",
            "C6B-CHARGE-spent-standard", "C6B-CHARGE-stock-rejected",
            "C6B-CHARGE-interrupted", "C6B-CHARGE-combat-ended", "C6B-CHARGE-obstructed-line", "C6B-CHARGE-cancelled",
            "C6B-CHARGE-blocked-clearance", "C6B-CHARGE-exception-cleanup", "C6B-CHARGE-target-moved",
            "C6B-CHARGE-target-lost", "C6B-CHARGE-rider-incapacitated", "C6B-CHARGE-mount-incapacitated",
            "C6B-PATH-straight-arrival", "C6B-PATH-interrupt-stop",
            "C4-CHARGE-mounted-rider", "C4-CHARGE-unmounted-rider",
            "C4-CHARGE-mounted-mount", "C4-CHARGE-unrelated-actor", "C4-CHARGE-queued-state-change",
            "C01-B", "C01-C", "C01-D",
            "C03-rapid-off-B", "C03-rapid-off-C", "C03-bab-B", "C03-bab-C", "C03-haste-B", "C03-haste-C",
            "C02-restricted-B", "C02-restricted-C", "C03-single-B", "C03-single-C", "C03-spent-standard-B", "C03-spent-standard-C",
            "C03-rider-move-B", "C03-carried-move-C", "C03-mixed-range-B", "C03-mixed-range-C",
            "mod-load-smoke", "finalize-f1-creation-ui",
            "export-mounted-contracts",
            "export-candidate-mount-rigs",
            "observe-mount-diagnostic-availability",
            "horse-native-asset-audit",
            "horse-companion-blueprint-registration",
            "horse-companion-unmounted-suite",
            "horse-mounted-alpha-suite",
            "horse-native-controls-ux-suite",
            "chunk6a-mount-preamble",
            "chunk6c-casting-rt", "chunk6c-casting-tb", "chunk6c-casting-unmounted-rt", "chunk6c-casting-unmounted-tb", "sprint3-approach-rt", "sprint3-approach-rt-neighbor", "sprint3-approach-rt-spells", "sprint3-approach-rt-trap", "sprint3-approach-tb", "sprint4-natural-rt", "finalize4-ai-rt", "sprint4-natural-tb", "sprint4-intent-rt", "sprint5-small-rt", "sprint5-dog-rt", "sprint6-feat-rt", "sprint6-feat-tb", "sprint6-feat-forced-rt", "sprint6-shield-rt", "sprint6-shield-tb", "sprint7-charge-rt", "sprint7-charge-tb", "sprint7-charge-tb-mount-first", "sprint7-charge-pounce-rt", "sprint7-charge-queue-rt", "sprint7-charge-reforce-tb", "sprint8-paladin-choice-rt", "sprint8-paladin-mount-rt", "sprint8-paladin-dog-rt", "sprint8-paladin-mixed-rt", "sprint8-paladin-celestial-rt", "sprint8-paladin-tb", "finalize-f2-controls-rt", "finalize3-economy-tb", "finalize3-economy-rt", "finalize6-falls-tb", "finalize6-falls-completion-tb",
            "chunk6d-staged-rt", "chunk6d-staged-tb", "chunk6e-reaction-rt", "chunk6e-reaction-tb",
            "chunk6b-charge-rt","chunk6b-charge-core-rt","chunk6b-charge-interruption-rt","chunk6b-charge-lifecycle-rt", "chunk6b-charge-tb",
            "chunk6b-charge-path-rt", "chunk6b-charge-path-tb",
            "chunk6a-mammoth-mount-rt", "chunk6a-mammoth-mount-tb", "chunk6a-paused-queue", "chunk6a-refused-policy-disabled","chunk6a-refused-foreign-companion","chunk6a-refused-wrong-creature-target","chunk6a-refused-mount-selected","chunk6a-refused-multiple-selection","chunk6a-refused-foreign-selection", "chunk6a-mount-approach", "chunk6a-geometry-change", "chunk6a-obstruction", "chunk6a-stop-approach", "chunk6a-combat-end-approach", "chunk6a-disable-approach", "chunk6a-command-replacement", "chunk6a-repeated-mount-request", "chunk6a-ownership-change", "chunk6a-size-form-change", "chunk6a-lost-direct-control", "chunk6a-rider-incapacitated", "chunk6a-mount-incapacitated", "chunk6a-hotbar-approach", "chunk6a-allocation-rider-first-tb","chunk6a-allocation-mount-first-tb","chunk6a-dismount-feature-disabled-rt","chunk6a-dismount-policy-disabled-rt","chunk6a-auto-use-mount-rt","chunk6a-auto-use-dismount-rt",
            "chunk6a-adoption-compensation-rt", "chunk6a-adoption-compensation-tb",
            "chunk6a-left-area", "chunk6a-view-agent-lost", "chunk6a-loading-cutscene", "chunk6a-generation-change",
            "chunk6a-injected-exception", "chunk6a-rider-death-approach", "chunk6a-mount-death-approach",
            "chunk6a-turn-end-approach-tb", "chunk6a-mode-exit-tb",
            "chunk6a-mount-spent-move-tb", "chunk6a-mount-spent-standard-tb", "chunk6a-mount-spent-all-tb", "chunk6a-rider-without-move-tb", "chunk6a-rider-other-action-tb", "chunk6a-unrelated-candidate-between-tb", "chunk6a-dismount-after-rider-expenditure-tb", "chunk6a-dismount-after-mount-expenditure-tb", "chunk6a-dismount-immediately-after-mount-tb",
            "chunk6a-combat-mount-rt", "chunk6a-combat-mount-tb", "chunk4-rider-incapacitation-tb", "chunk4-rider-death-tb", "chunk4-mount-death-tb", "chunk4-targeting-rider-rt", "chunk4-targeting-mount-rt", "chunk4-ground-arrival-rt", "chunk4-horse-strike-comparison-rt", "chunk4-targeting-area-unmounted-rt", "chunk4-obstruction-ranged-rt", "chunk4-ranged-native-control-rt", "chunk4-interrupt-melee-rt", "chunk4-interrupt-ranged-rt", "chunk4-inspection-rt", "chunk4-session-rt", "chunk4-session-tb", "chunk4-sustained-melee-rt", "chunk4-sustained-ranged-rt", "chunk4-sustained-tb", "chunk4-charge-safety-rt", "chunk4-charge-safety-tb", "actor-allocation-rider-first-tb", "actor-allocation-mount-first-tb", "actor-allocation-rider-first-unmounted-tb", "actor-allocation-mount-first-unmounted-tb", "ordinary-attack-controls-tb", "unmounted-attack-controls-rt", "phase3h-combat-loop-rt", "phase3h-combat-loop-tb", "phase3g-native-controls-rt", "phase3g-native-controls-tb", "phase3d-unified-combat-rt-suite",
            "CM01-combat-mount-setup", "CM01-exploration-dismount-costs-nothing",
            "CM01-native-mammoth-fixture", "CM01-native-mammoth-continuity", "CM01-native-mammoth-child-cleanup",
            "CM01-native-mammoth-restoration", "CM01-native-mammoth-artifact", "CM01-native-mammoth-interrupted",
            "CM06-paused-queue", "CM06-combat-mount-requires-qualified-paired-policy","CM02-foreign-companion","CM02-wrong-creature-target","CM06-mount-selected","CM06-multiple-selection","CM06-foreign-selection", "CM01-exploration-free", "CM02-approach-arrival",
            "CM02-geometry-change", "CM02-obstruction", "CM04-stop-during-approach", "CM04-combat-end", "CM04-disable-unload", "CM04-command-replacement", "CM06-repeated-request", "CM02-ownership-change", "CM02-size-form-change", "CM02-lost-direct-control", "CM02-rider-incapacitated", "CM02-mount-incapacitated", "CM06-hotbar-path", "CM03-rider-before-mount-slot","CM03-mount-slot-before-rider","CM03-next-round-activation","CM05-dismount-survives-feature-policy-disable","CM06-ai-auto-use",
            "CM01-combat-mount-cancel-costs-nothing", "CM01-combat-mount-accepted",
            "CM03-combat-mount-conserves-debt", "CM03-combat-mount-adoption-preparations",
            "CM06-combat-mount-repeat-refused", "CM05-combat-dismount-accepted",
            "CM05-combat-dismount-conserves-debt", "CM05-no-duplicate-mount-turn", "CM05-forced-detach",
            "CM02-left-area", "CM02-view-agent-lost", "CM02-loading-cutscene", "CM02-generation-change",
            "CM04-injected-exception", "CM04-rider-death", "CM04-mount-death", "CM04-turn-end", "CM04-mode-exit",
            "CM03-mount-spent-move", "CM03-mount-spent-standard", "CM03-mount-spent-all", "CM03-rider-without-move", "CM03-rider-other-action", "CM03-unrelated-candidate-between", "CM05-after-rider-expenditure", "CM05-after-mount-expenditure", "CM05-immediately-after-mount",
            "T01-native-allocation-trace", "A05-native-preparation-callbacks", "T02-native-exhaustion-refresh-trace", "3g-rider-longbow-ordinary", "3g-rider-longbow-primary", "3g-rider-melee-ordinary", "3g-rider-melee-primary",
            "3g-horse-bite-ordinary", "3g-horse-bite-primary", "3g-paused-dismount", "3g-paused-mount-stop",
            "3g-paused-mount-execute", "3g-paused-control-failure",
            "phase3d-unified-combat-tb-suite",
            "phase3d-horse-presentation-suite",
            "Horse-small-portrait-close-up",
            "saddle-icon",
            "Horse-pose-final-idle-walk-run-turn-stop",
            "mounted-single-rider-turn-portrait",
            "rider-primary-target-cancel-does-not-dismount",
            "rider-primary-rejection-does-not-dismount",
            "rider-primary-does-not-dismount-rt",
            "rider-primary-does-not-dismount-tb",
            "rider-primary-after-movement-does-not-dismount",
            "rider-primary-after-shared-turn-transition-does-not-dismount",
            "mounted-stock-click-melee-adjacent-rt",
            "mounted-stock-click-melee-approach-rt",
            "mounted-stock-click-melee-auto-repeat-rt",
            "mounted-stock-click-melee-cancel-rt",
            "mounted-stock-click-melee-rider-only-explicit",
            "mounted-stock-click-melee-mount-only-explicit",
            "mounted-stock-click-invalid-target-feedback",
            "mounted-stock-click-melee-shared-turn-tb",
            "mounted-separate-action-ledgers",
            "mounted-bow-adjacent-rt",
            "mounted-bow-approach-to-range-rt",
            "mounted-bow-auto-fire-rt",
            "mounted-bow-cancel-rt",
            "mounted-bow-shared-turn-tb",
            "mounted-ranged-line-of-sight",
            "mounted-ranged-cover-concealment",
            "mounted-ranged-does-not-force-melee",
            "mounted-ranged-aao-native-control",
            "mounted-crossbow-or-reload-control",
            "mounted-sling-control",
            "unmounted-ranged-control",
            "unmounted-stock-attack-control",
            "RT-to-TB-shared-turn",
            "TB-to-RT-shared-turn",
            "mount-in-combat-before-either-acted",
            "mount-in-combat-rider-already-acted",
            "mount-in-combat-mount-already-acted",
            "mount-ability-in-combat",
            "mounted-combat-start-single-initiative-entry",
            "mounted-rider-initiative-bonus",
            "mounted-turn-rider-portrait",
            "mounted-shared-turn-action-order",
            "mounted-five-foot-step-no-aao",
            "mounted-five-foot-step-distance",
            "mounted-five-foot-step-resource",
            "mounted-five-foot-step-after-movement-rejected",
            "mounted-ordinary-move-aao-control",
            "unmounted-five-foot-step-control",
            "dismount-in-combat-no-extra-turn",
            "dismount-ability-in-combat",
            "phase3d-horse-tranche-cleanup",
            "phase3d-horse-scenario-deadline",
            "phase3d-horse-leaf-deadline",
            "phase3d-horse-runtime-exception",
            "phase3d-horse-host-interrupted",
            "player-action-availability",
            "mount-dismount-user-flow",
            "mounted-pair-create-and-clear",
            "mounted-pair-double-mount-rejected",
            "mounted-pair-invalid-pair-rejected",
            "mounted-pair-cleanup-idempotent",
            "mounted-pair-death-cleanup",
            "mounted-pair-combat-start-cleanup",
            "mounted-pair-area-unload-cleanup",
            "mounted-pair-mod-disable-cleanup",
            "mounted-pair-combat-start-retained",
            "mounted-pair-combat-end-retained",
            "mounted-pair-rider-death-cleanup",
            "mounted-pair-mount-death-cleanup",
            "mounted-pair-rider-incapacitated-cleanup",
            "mounted-pair-mount-incapacitated-cleanup",
            "mounted-pair-rider-native-incapacitated-cleanup",
            "mounted-pair-mount-native-incapacitated-cleanup",
            "mounted-pair-companion-removal-cleanup",
            "mounted-pair-view-destroyed-cleanup",
            "mounted-pair-exception-cleanup",
            "mounted-pair-slope", "mounted-pair-open-ground",
            "mounted-pair-stop-start",
            "mounted-pair-turns-and-corners",
            "mounted-pair-doorway",
            "mounted-distance-door-interaction",
            "mounted-pair-selection",
            "mounted-pair-party-formation",
            "mounted-pair-pause-unpause",
            "mounted-pair-destination-cancel",
            "mounted-pair-turn-based-entry-cleanup",
            "mounted-pair-realtime-entry-cleanup",
            "mounted-pair-save-safety",
            "mounted-pair-load-safety",
            "mounted-pair-area-transition-safety",
            "native-save-clean-dismount",
            "native-area-clean-dismount",
            "native-mode-transition-cleanup",
            "presentation-residue-and-uninstall-safety",
            "pose-idle",
            "pose-walk-run",
            "pose-turn-stop",
            "pose-doorway-formation",
            "pose-equipment-variants",
            "ui-selection-portrait-actionbar",
            "camera-follow-and-command-routing",
            "mounted-rider-melee-hit-rt",
            "mounted-rider-melee-hit-tb",
            "mounted-rider-melee-miss-rt",
            "mounted-mammoth-primary-hit-rt",
            "mounted-mammoth-primary-hit-tb",
            "mounted-rider-melee-move-to-attack-rt",
            "mounted-rider-melee-move-to-attack-tb",
            "mounted-rider-melee-command-cancel-rt",
            "mounted-rider-melee-command-cancel-tb",
            "mounted-rider-melee-command-interrupt-rt",
            "mounted-rider-melee-command-interrupt-tb",
            "mounted-rider-melee-combat-end-rt",
            "mounted-rider-melee-combat-end-tb",
            "mounted-rider-melee-human-play-path-rt",
            "mounted-rider-melee-human-play-path-tb"
        };

        public string Name { get; set; }

        public string Status { get; set; }

        public int AssertionPassCount { get; set; }

        public int AssertionFailCount { get; set; }

        public IReadOnlyList<string> Errors { get; set; }

        public static bool IsMissionScenario(string name)
        {
            return !string.IsNullOrEmpty(name) && MissionScenarios.Contains(name);
        }

        internal IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (!IsMissionScenario(Name))
            {
                errors.Add("subscenario name is outside the exact mission-row allowlist.");
            }

            if (!string.Equals(Status, "PASS", StringComparison.Ordinal) && !string.Equals(Status, "FAIL", StringComparison.Ordinal))
            {
                errors.Add("subscenario status must be PASS or FAIL.");
            }

            if (AssertionPassCount < 0 || AssertionFailCount < 0 || AssertionPassCount + AssertionFailCount == 0)
            {
                errors.Add("subscenario assertion totals must be nonnegative and nonempty.");
            }

            if (Errors == null)
            {
                errors.Add("subscenario errors is required.");
            }
            else if (string.Equals(Status, "PASS", StringComparison.Ordinal) && (AssertionFailCount != 0 || Errors.Count != 0))
            {
                errors.Add("PASS subscenario contains failures or errors.");
            }
            else if (string.Equals(Status, "FAIL", StringComparison.Ordinal) && AssertionFailCount == 0)
            {
                errors.Add("FAIL subscenario has no failed assertion.");
            }

            return errors;
        }
    }

    public sealed class RuntimeResult
    {
        public const int CurrentSchemaVersion = 1;
        public const int SaveBackedSchemaVersion = 2;

        public int SchemaVersion { get; set; }

        public string RunId { get; set; }

        public string Scenario { get; set; }

        public string Status { get; set; }

        public string Branch { get; set; }

        public string Commit { get; set; }

        public string ProductVersion { get; set; }

        public string DllSha256 { get; set; }

        public string DllMvid { get; set; }

        public string TransactionToken { get; set; }

        public string StartedAtUtc { get; set; }

        public string CompletedAtUtc { get; set; }

        public bool ModsRestored { get; set; }

        public bool SaveProtectionPassed { get; set; }

        public string GameResultSha256 { get; set; }

        public IReadOnlyList<string> Errors { get; set; }

        public RuntimeFixtureIdentity Fixture { get; set; }


        public bool BaselineImmutable { get; set; }

        public bool WorkingRestored { get; set; }

        public bool SaveWriteAllowlistPassed { get; set; }

        public string RestoredSaveInventoryDigest { get; set; }

        public int SubscenarioTotal { get; set; }

        public int SubscenarioPassCount { get; set; }

        public int SubscenarioFailCount { get; set; }

        public int AssertionPassCount { get; set; }

        public int AssertionFailCount { get; set; }

        public string EvidenceManifestSha256 { get; set; }

        public IReadOnlyList<RuntimeSubscenarioResult> SubscenarioResults { get; set; }

        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (SchemaVersion != CurrentSchemaVersion && SchemaVersion != SaveBackedSchemaVersion)
            {
                errors.Add("Unsupported result schemaVersion.");
            }

            RuntimeRequest.Require(errors, RunId, "runId");
            RuntimeRequest.Require(errors, Scenario, "scenario");
            RuntimeRequest.Require(errors, Status, "status");
            RuntimeRequest.Require(errors, Branch, "branch");
            RuntimeRequest.Require(errors, Commit, "commit");
            RuntimeRequest.Require(errors, ProductVersion, "productVersion");
            RuntimeRequest.RequireSha256(errors, DllSha256, "dllSha256");
            RuntimeRequest.RequireGuid(errors, DllMvid, "dllMvid");
            RuntimeRequest.RequireSha256(errors, TransactionToken, "transactionToken");

            DateTimeOffset started;
            DateTimeOffset completed;
            if (!DateTimeOffset.TryParse(StartedAtUtc, out started))
            {
                errors.Add("startedAtUtc must be an ISO-8601 timestamp.");
            }

            if (!DateTimeOffset.TryParse(CompletedAtUtc, out completed))
            {
                errors.Add("completedAtUtc must be an ISO-8601 timestamp.");
            }
            else if (DateTimeOffset.TryParse(StartedAtUtc, out started) && completed < started)
            {
                errors.Add("completedAtUtc precedes startedAtUtc.");
            }

            if (!string.Equals(Status, "PASS", StringComparison.Ordinal) && !string.Equals(Status, "FAIL", StringComparison.Ordinal))
            {
                errors.Add("status must be PASS or FAIL.");
            }

            if (Errors == null)
            {
                errors.Add("errors is required.");
            }

            if (SchemaVersion == SaveBackedSchemaVersion)
            {
                ValidateSaveBackedResult(errors);
            }
            else if (SchemaVersion == CurrentSchemaVersion && Fixture != null)
            {
                errors.Add("Schema-v1 result must not contain fixture identity.");
            }

            if (string.Equals(Status, "PASS", StringComparison.Ordinal))
            {
                RuntimeRequest.RequireSha256(errors, GameResultSha256, "gameResultSha256");
                if (!ModsRestored || !SaveProtectionPassed || (Errors != null && Errors.Count != 0))
                {
                    errors.Add("PASS requires restored Mods, protected saves, and no errors.");
                }
            }

            return errors;
        }

        private void ValidateSaveBackedResult(List<string> errors)
        {
            if (!RuntimeRequest.IsSaveBackedScenario(Scenario))
            {
                errors.Add("scenario is outside the exact save-backed mission allowlist.");
            }

            if (Fixture == null)
            {
                errors.Add("fixture is required for schema-v2 results.");
            }
            else
            {
                errors.AddRange(Fixture.Validate());
            }

            if (!RuntimeRequest.IsLowerHex(RestoredSaveInventoryDigest, 64))
            {
                errors.Add("restoredSaveInventoryDigest must be an exact SHA-256.");
            }

            RuntimeRequest.RequireSha256(errors, EvidenceManifestSha256, "evidenceManifestSha256");

            ValidateSubscenarioTotals(errors, Scenario, SubscenarioResults, SubscenarioTotal, SubscenarioPassCount,
                SubscenarioFailCount, AssertionPassCount, AssertionFailCount);

            if (string.Equals(Status, "PASS", StringComparison.Ordinal) &&
                (!BaselineImmutable || !WorkingRestored || !SaveWriteAllowlistPassed ||
                 SubscenarioFailCount != 0 || AssertionFailCount != 0))
            {
                errors.Add("Schema-v2 PASS requires immutable Baseline, restored Working, the write allowlist, and no subscenario failures.");
            }

            if (SaveProtectionPassed != (BaselineImmutable && WorkingRestored && SaveWriteAllowlistPassed))
            {
                errors.Add("saveProtectionPassed does not equal its three exact fixture safety proofs.");
            }
        }

        internal static void ValidateSubscenarioTotals(
            List<string> errors,
            string scenario,
            IReadOnlyList<RuntimeSubscenarioResult> results,
            int total,
            int passCount,
            int failCount,
            int assertionPassCount,
            int assertionFailCount)
        {
            if (results == null)
            {
                errors.Add("subscenarioResults is required.");
                return;
            }

            var names = new HashSet<string>(StringComparer.Ordinal);
            var observedPass = 0;
            var observedFail = 0;
            var observedAssertionPass = 0;
            var observedAssertionFail = 0;
            for (var index = 0; index < results.Count; index++)
            {
                var result = results[index];
                if (result == null)
                {
                    errors.Add("subscenarioResults contains null.");
                    continue;
                }

                errors.AddRange(result.Validate());
                if (!names.Add(result.Name ?? string.Empty))
                {
                    errors.Add("subscenarioResults contains a duplicate name.");
                }

                if (string.Equals(result.Status, "PASS", StringComparison.Ordinal))
                {
                    observedPass++;
                }
                else if (string.Equals(result.Status, "FAIL", StringComparison.Ordinal))
                {
                    observedFail++;
                }

                observedAssertionPass += result.AssertionPassCount;
                observedAssertionFail += result.AssertionFailCount;
            }

            if (results.Count == 0 || total != results.Count || passCount != observedPass || failCount != observedFail ||
                passCount + failCount != total || assertionPassCount != observedAssertionPass ||
                assertionFailCount != observedAssertionFail)
            {
                errors.Add("subscenario and assertion totals do not match the named results.");
            }

            if (scenario != "chunk7-stock-mammoth-fixture-preparation" && scenario != "chunk7-small-fixture-preparation" && scenario != "chunk7-owned-two-pair-campaign" && scenario != "chunk7-cumulative-acquisition" && scenario != "chunk7-acquired-manual-derivative" && scenario != "chunk7-manual-derived-acquisition" && scenario != "chunk7-bootstrap-manual-seed" && scenario != "chunk7-bootstrap-cold-inventory" && scenario != "chunk7-native-progression" && scenario != "chunk7-native-main-bootstrap" && scenario != "chunk7-assisted-fixture-preparation" && scenario != "chunk7-assisted-cold-inventory" && scenario != "chunk7-small-profile-calibration" && scenario != "chunk7-ordinary-field-admission" && scenario != "chunk7-ordinary-acquisition" && scenario != "chunk7-two-pair-exploration" && !RuntimeRequest.IsChunk7PersistenceScenario(scenario) && !RuntimeRequest.IsChunk7CombatScenario(scenario) && RuntimeSubscenarioResult.IsMissionScenario(scenario) && !names.Contains(scenario))
            {
                errors.Add("An individual mission scenario must report its own named subscenario result.");
            }
        }
    }

    // The diagnostic-target authorization for the two-pair combat family, derived from the
    // admitted fixture instead of a literal. The Working rule and the prior owned route are
    // unchanged; the owner-seed-derived basis is the owner's 2026-10-17 approval, scoped to a
    // disposable copy whose admitted input is exactly the pinned derived Manual (never the seed).
    internal static class Chunk7CombatTargetAuthorization
    {
        internal const string WorkingBasis = "exact-working-fixture";
        internal const string AcquiredOwnedBasis = "owned-acquired-field-copy";
        internal const string OwnerSeedDerivedBasis = "owner-seed-derived-disposable-copy";
        // Sprint 2 (DOOR-01 turn-based): the owner-seed exploration run copy itself, when its selection opts into the
        // turn-based door stage (the Sprint 2 completion mission selects one native turn-based door control).
        internal const string OwnerSeedTurnBasedDoorBasis = "owner-seed-disposable-copy-turn-based-door";
        internal const string OwnerApproval = "docs/CHUNK7-OWNER-DIRECTIVES-2026-10-16.md, Owner decisions on the combat slice (October 17, 2026): combat target approved";
        // Null forbids the target; any other value is the exact admitted basis.
        internal static string Basis(RuntimeRequest request, string workingSha256, bool fixtureAdmitted)
        {
            if (request == null || !fixtureAdmitted || request.Validate().Count != 0) return null;
            var selection = request.OwnedPairs;
            if (selection == null) return request.Fixture?.Working?.Sha256 != null && request.Fixture.Working.Sha256 == workingSha256 ? WorkingBasis : null;
            // Owner-seed-derived combat and the owner-seed checkpoint producer's combat checkpoints share one
            // contract: the admitted input is exactly the pinned derived Manual (never the seed).
            if (selection.IsOwnerSeedDerivedCombat ||
                selection.IsOwnerSeedCheckpointSave && Chunk7OwnedPairsSelection.IsOwnerSeedCombatCheckpoint(request.PersistenceCase))
                return request.PersistenceLoad != null && request.PersistenceLoad.Sha256 == selection.SourceArchiveSha256 &&
                    request.PersistenceLoad.Sha256 != selection.SeedSha256 && request.PersistenceLoad.InternalName == Chunk7OwnedPairsSelection.OwnerSeedManualName
                    ? OwnerSeedDerivedBasis : null;
            // Owner-seed exploration with the explicit turn-based door opt-in: the admitted input is exactly the seed's run copy.
            // (The owner-surface pre-owned pair's single-pair door stage admits the same basis on its own seed's run copy.)
            if (selection.TurnBasedDoorSelected || selection.OwnerSurfaceDoorSelected)
                return request.PersistenceLoad != null && request.PersistenceLoad.Sha256 == selection.SeedSha256 ? OwnerSeedTurnBasedDoorBasis : null;
            // The owner-seed setup and cold-consumer kinds never spawn a combat target; the checkpoint
            // consumer binds its producer's saved target read-only, and exploration checkpoints have none.
            if (selection.OwnerSeedSetup || selection.IsOwnerSeedDerivedLoad || selection.IsOwnerSeedCheckpointSave || selection.IsOwnerSeedCheckpointLoad || selection.IsOwnerSeedLoadRefusal || selection.IsOwnerSurfaceSpeed) return null;
            return AcquiredOwnedBasis;
        }
    }
}
