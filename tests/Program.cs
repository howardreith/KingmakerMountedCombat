using System;
using KingmakerMountedCombat.Diagnostics;

namespace KingmakerMountedCombat.Tests
{
    internal static class Program
    {
        private const string Sha = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
        private const string Mvid = "07fa1e4d-8618-41b3-9b8d-faa17d3b26f7";
        private const string ProductVersion = BuildIdentity.ProductVersion;

        private static int Main()
        {
            var runner = new TestRunner();
            ObserverIdentityTests.Register(runner);
            CavalierProgressionTableTests.Register(runner);
            BardingPolicyTests.Register(runner);
            BuilderFallbackChoiceTests.Register(runner);
            CavalierControlContractTests.Register(runner);
            CastingFixtureSlotSnapshotTests.Register(runner);
            CastingSummonResidueTests.Register(runner);
            DeclaredMemberCommandPolicyTests.Register(runner);
            runner.Run("before the fix a last selected feat row stays on with nothing selected", FeatSelectorSelectionPolicyTests.BeforeTheFixALastSelectedRowStaysOnWithNothingSelected);
            runner.Run("removing a prerequisite clears the stale feat row without a callback", FeatSelectorSelectionPolicyTests.RemovingThePrerequisiteClearsTheStaleRowWithoutACallback);
            runner.Run("regaining a prerequisite allows reselection", FeatSelectorSelectionPolicyTests.RegainingThePrerequisiteAllowsReselection);
            runner.Run("a valid feat selection survives an equal preview rebind", FeatSelectorSelectionPolicyTests.AValidSelectionSurvivesAnEqualPreviewRebind);
            runner.Run("a native comparison row keeps its native exclusivity", FeatSelectorSelectionPolicyTests.ANativeComparisonRowKeepsItsNativeExclusivity);
            runner.Run("a native row losing its prerequisite clears too", FeatSelectorSelectionPolicyTests.ANativeRowLosingItsPrerequisiteClearsToo);
            runner.Run("a selection not offering the feat is left native", FeatSelectorSelectionPolicyTests.ASelectionNotOfferingTheFeatIsLeftNative);
            runner.Run("a hidden feat row is not the group's to clear", FeatSelectorSelectionPolicyTests.AHiddenRowIsNotTheGroupsToClear);
            runner.Run("a new preview inherits no feat row state", FeatSelectorSelectionPolicyTests.ANewPreviewInheritsNothing);
            runner.Run("A ridden mount smites from where it stands", DivineMountPolicyTests.MountedSmiteWorksFromWhereTheMountStands);
            runner.Run("Divine Mount call uses follow the rule", DivineMountPolicyTests.CallUsesFollowTheRule);
runner.Run("Divine Mount spell resistance starts at fifteen and follows the level", DivineMountPolicyTests.SpellResistanceStartsAtFifteenAndFollowsTheLevel);
runner.Run("Divine Mount rank is the paladin level", DivineMountPolicyTests.RankIsThePaladinLevel);
runner.Run("celestial tier follows actual Hit Dice", DivineMountPolicyTests.CelestialTierFollowsActualHitDice);
runner.Run("a smite belongs to the mount that placed it", DivineMountPolicyTests.SmiteBelongsToTheMountThatPlacedIt);
runner.Run("the mount path keeps no weapon upgrade", DivineMountPolicyTests.TheMountPathKeepsNoWeaponUpgrade);
runner.Run("only a character outside the party takes the stock bond", DivineMountPolicyTests.OnlyACharacterOutsideThePartyTakesTheStockBond);
runner.Run("diagnostic settings defaults are safe", DiagnosticSettingsDefaultsAreSafe);
            runner.Run("request accepts no-save smoke", RequestAcceptsNoSaveSmoke);
            runner.Run("request admits the Cavalier publication scenario only as a no-save request", RequestAdmitsCavalierPublicationOnlyNoSave);
            runner.Run("request admits the Cavalier isolated cold reload only with its exact cold source", RequestAdmitsCavalierColdOnlyWithSource);
            runner.Run("request rejects valued save", RequestRejectsValuedSave);
            runner.Run("request rejects save name in no-save mode", RequestRejectsSaveNameInNoSaveMode);
            runner.Run("request requires exact hash and MVID formats", RequestRequiresBuildIdentity);
            runner.Run("request accepts exact save-backed fixture", RequestAcceptsExactSaveBackedFixture);
            runner.Run("F11 native observer request pins exact run-owned code and refuses other scenarios", F11NativeObserverRequestIsClosed);
            runner.Run("request accepts combat core control suite", RequestAcceptsCombatCoreControlSuite);
            runner.Run("request accepts observation-only horse native asset audit", RequestAcceptsHorseNativeAssetAudit);
            runner.Run("request accepts horse companion blueprint registration audit", RequestAcceptsHorseCompanionBlueprintRegistration);
            runner.Run("request accepts horse companion unmounted suite", RequestAcceptsHorseCompanionUnmountedSuite);
            runner.Run("request accepts horse mounted alpha suite", RequestAcceptsHorseMountedAlphaSuite);
            runner.Run("request accepts horse native-controls UX suite", RequestAcceptsHorseNativeControlsUxSuite);
            runner.Run("request accepts Phase 3D Horse suites", RequestAcceptsPhase3dHorseSuites);
            runner.Run("registration audit accepts exact Horse parent scenarios", RegistrationAuditAcceptsExactHorseParentScenarios);
            foreach (var scenario in new[] { "chunk4-targeting-area-unmounted-rt", "chunk4-obstruction-ranged-rt" })
            {
                var exactScenario = scenario;
                runner.Run("Chunk 4 focused registration: " + exactScenario, () =>
                {
                    var request = ValidSaveBackedRequest(); request.Scenario = exactScenario;
                    TestRunner.Equal(0, request.Validate().Count, "Focused request rejected: " + exactScenario);
                    TestRunner.True(HorseCompanionRegistrationScenarioPolicy.SupportsScenario(exactScenario),
                        "Focused Horse registration missing: " + exactScenario);
                });
            }
            runner.Run("Chunk 7 two-pair completion retains cycle and sampling rows", () =>
            {
                var request = ValidSaveBackedRequest();
                request.Scenario = "chunk7-two-pair-exploration";
                TestRunner.Equal(0, request.Validate().Count, "Two-pair request rejected.");
                var rows = new System.Collections.Generic.List<RuntimeSubscenarioResult>();
                foreach (var name in new[] { "C7-world-fixture", "C7-world-native-acquisition",
                    "C7-world-two-native-mounts", "C7-world-selection-routing",
                    "C7-world-independent-dismount", "C7-world-cycles", "C7-world-sampling", "C7-world-cleanup" })
                    rows.Add(new RuntimeSubscenarioResult { Name = name, Status = "PASS",
                        AssertionPassCount = 1, Errors = new string[0] });
                var result = ValidSaveBackedResult();
                result.Scenario = request.Scenario;
                result.SubscenarioResults = rows;
                result.SubscenarioTotal = result.SubscenarioPassCount = result.AssertionPassCount = rows.Count;
                TestRunner.Equal(0, result.Validate().Count, "Complete two-pair result rejected at serialization.");
                rows[5].Name = "C7-world-unknown";
                TestRunner.True(result.Validate().Count > 0, "Unknown two-pair result bypassed the exact allowlist.");
            });
            runner.Run("Chunk 4 Charge envelopes retain every native row", () =>
            {
                foreach (var scenario in new[] { "chunk4-charge-safety-rt", "chunk4-charge-safety-tb" })
                {
                    var request = ValidSaveBackedRequest();
                    request.Scenario = scenario;
                    TestRunner.Equal(0, request.Validate().Count, "Charge request rejected.");
                    TestRunner.True(HorseCompanionRegistrationScenarioPolicy.SupportsScenario(scenario), "Charge registration rejected.");
                }
                foreach (var name in new[] { "C4-CHARGE-mounted-rider", "C4-CHARGE-unmounted-rider", "C4-CHARGE-mounted-mount", "C4-CHARGE-unrelated-actor", "C4-CHARGE-queued-state-change" })
                {
                    var result = new RuntimeSubscenarioResult { Name = name, Status = "PASS", AssertionPassCount = 1, Errors = new string[0] };
                    TestRunner.Equal(0, result.Validate().Count, "Native Charge result was lost at serialization: " + name);
                }
            });
            runner.Run("Chunk 4 sustained native envelopes retain each parameterized case", () =>
            {
                foreach (var scenario in new[] { "chunk4-sustained-melee-rt", "chunk4-sustained-ranged-rt", "chunk4-sustained-tb" })
                {
                    var request = ValidSaveBackedRequest(); request.Scenario = scenario;
                    TestRunner.Equal(0, request.Validate().Count, "Sustained request rejected.");
                    TestRunner.True(HorseCompanionRegistrationScenarioPolicy.SupportsScenario(scenario), "Sustained Horse registration rejected.");
                }
                foreach (var weapon in new[] { "melee", "ranged" })
                    foreach (var input in new[] { "adjacent-held", "adjacent-repeat", "approach-held", "approach-repeat" })
                    {
                        var result = new RuntimeSubscenarioResult { Name = "C4-SUSTAINED-" + weapon + "-" + input,
                            Status = "PASS", AssertionPassCount = 1, Errors = new string[0] };
                        TestRunner.Equal(0, result.Validate().Count, "Sustained RT native leaf was lost at serialization.");
                    }
                foreach (var input in new[] { "rider-first", "mount-first", "rider-exhausted", "mount-exhausted", "early-end", "after-early-end" })
                {
                    var result = new RuntimeSubscenarioResult { Name = "C4-SUSTAINED-TB-" + input,
                        Status = "PASS", AssertionPassCount = 1, Errors = new string[0] };
                    TestRunner.Equal(0, result.Validate().Count, "Sustained TB native leaf was lost at serialization.");
                }
            });
            runner.Run("request accepts human-play combat rows", RequestAcceptsHumanPlayCombatRows);
            runner.Run("request requires exact qualification-suite identity", RequestRequiresQualificationSuiteIdentity);
            runner.Run("request accepts read-only manual visual review", RequestAcceptsReadOnlyManualReview);
            runner.Run("request rejects writable manual visual review", RequestRejectsWritableManualReview);
            runner.Run("request rejects read-only automated scenario", RequestRejectsReadOnlyAutomatedScenario);
            runner.Run("request rejects mismatched fixture identity", RequestRejectsMismatchedFixtureIdentity);
            runner.Run("request rejects non-Working write authorization", RequestRejectsNonWorkingAuthorization);
            runner.Run("result accepts complete PASS", ResultAcceptsCompletePass);
            runner.Run("result rejects non-terminal status", ResultRejectsNonTerminalStatus);
            runner.Run("result accepts restored save-backed PASS", ResultAcceptsRestoredSaveBackedPass);
            runner.Run("result rejects incomplete fixture restoration", ResultRejectsIncompleteFixtureRestoration);
            runner.Run("result rejects inconsistent subscenario totals", ResultRejectsInconsistentSubscenarioTotals);
            runner.Run("result requires lowercase evidence manifest SHA-256", ResultRequiresEvidenceManifestSha256);
            MountedPairOwnershipTests.Register(runner);
            MountedRelationshipTests.Register(runner);
            TransformAttachmentSlotTests.Register(runner);
            MountedPlayerActionTests.Register(runner);
            SmallProfilePolicyTests.Register(runner);
            CompanionNamesAndTackTests.Register(runner);
            SaddleFitTests.Register(runner);
            BardingShapeTests.Register(runner);
            SetDownHeightTests.Register(runner);
            StockMammothFixtureSelectionTests.Register(runner);
            MountedPresentationReadinessTests.Register(runner);
            MountedCombatDomainTests.Register(runner);
            ActorAllocationLifetimeTests.Register(runner);
            PairedActivationTests.Register(runner);
            Chunk6aCombatMountTests.Register(runner);
            ManualReviewBoundaryGuardTests.Register(runner);
            runner.Run("persistence isolation accepts only the qualified disposable fixture", () =>
            {
                var request = ValidSaveBackedRequest();
                request.Scenario = "persistence-isolation";
                TestRunner.Equal(0, request.Validate().Count, "Isolated bootstrap request rejected.");
                request.Fixture.Working.InternalName = "KMC_arbitrary";
                TestRunner.True(request.Validate().Count > 0, "Display prefix authorized an arbitrary fixture.");
            });
            runner.Run("P02 accepts only bounded checkpoint parameters", () =>
            {
                foreach (var name in new[] { "partial-movement", "rider-spent", "between-partner-orders", "exhausted", "explicit-end" })
                {
                    var request = ValidSaveBackedRequest(); request.Scenario = "persistence-p02-save"; request.PersistenceCase = name;
                    TestRunner.Equal(0, request.Validate().Count, "P02 checkpoint rejected.");
                    request.Scenario = "mounted-pair-create-and-clear";
                    TestRunner.True(request.Validate().Count > 0, "Checkpoint leaked to an unrelated scenario.");
                }
                var invalid = ValidSaveBackedRequest(); invalid.Scenario = "persistence-p02-save"; invalid.PersistenceCase = "../human";
                TestRunner.True(invalid.Validate().Count > 0, "Unrecognized checkpoint accepted.");
                invalid.PersistenceCase = "";
                TestRunner.True(invalid.Validate().Count > 0, "Empty checkpoint accepted.");
                invalid.PersistenceCase = "rider-spent"; invalid.Fixture = null;
                TestRunner.True(invalid.Validate().Count > 0, "Checkpoint bypassed fixture authority.");
            });
            runner.Run("P03 preserves disjoint native commitment and save authority", () =>
            {
                foreach (var name in new[] { "step", "conversion", "round-effect", "reaction", "condition", "condition-preparing", "suspended" })
                {
                    var request = ValidSaveBackedRequest(); request.Scenario = "persistence-p03-save";
                    request.PersistenceCase = name;
                    TestRunner.Equal(0, request.Validate().Count, "P03 commitment rejected.");
                    request.Scenario = "persistence-p02-save";
                    TestRunner.True(request.Validate().Count > 0, "P03 case leaked into P02.");
                    request.Scenario = "persistence-p03-load";
                    TestRunner.True(request.Validate().Count > 0, "Cold P03 bypassed its archive identity.");
                }
                var invalid = ValidSaveBackedRequest(); invalid.Scenario = "persistence-p03-save";
                TestRunner.True(invalid.Validate().Count > 0, "P03 inferred an undeclared commitment.");
                invalid.PersistenceCase = "partial-movement";
                TestRunner.True(invalid.Validate().Count > 0, "P02 case leaked into P03.");
                invalid.PersistenceCase = "step"; invalid.Fixture = null;
                TestRunner.True(invalid.Validate().Count > 0, "P03 bypassed fixture authority.");
            });
            runner.Run("P04 requires a declared RT boundary and actual cold archive", () =>
            {
                foreach (var name in new[] { "unmounted-spent", "mounted-spent", "unmounted-attack", "mounted-attack", "unmounted-projectile", "mounted-projectile", "unmounted-approach", "mounted-approach", "unmounted-casting", "mounted-casting", "combat-mount-rt", "combat-dismount-rt" })
                {
                    var request = ValidSaveBackedRequest(); var fixture = request.Fixture.Working;
                    request.Scenario = "persistence-p04-save"; request.PersistenceCase = name;
                    TestRunner.Equal(0, request.Validate().Count, "Exact RT source rejected.");
                    request.Scenario = "persistence-p04-load";
                    TestRunner.True(request.Validate().Count > 0, "RT cold load accepted missing archive.");
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "KMC_P01", FileName = "Manual_300_KMC_P01.zks",
                        GameId = fixture.GameId, GameName = fixture.GameName, Area = fixture.Area,
                        Sha256 = new string('c', 64), Length = 1024, LastWriteTimeUtcTicks = fixture.LastWriteTimeUtcTicks };
                    TestRunner.Equal(0, request.Validate().Count, "Exact RT cold archive rejected.");
                    request.PersistenceLoad.GameId = "00000000-0000-0000-0000-000000000001";
                    TestRunner.True(request.Validate().Count > 0, "RT admitted a foreign campaign.");
                    request.PersistenceLoad.GameId = fixture.GameId;
                    request.Scenario = "persistence-p03-load";
                    TestRunner.True(request.Validate().Count > 0, "RT case escaped into TB qualification.");
                }
            });
            runner.Run("P05 requires exact native categories and isolated cold identity", () =>
            {
                foreach (var name in new[] { "manual", "quick", "auto" })
                {
                    var request = ValidSaveBackedRequest(); request.Scenario = "persistence-p05-save";
                    request.PersistenceCase = name;
                    TestRunner.Equal(0, request.Validate().Count, "P05 category rejected.");
                    request.Scenario = "persistence-p03-save";
                    TestRunner.True(request.Validate().Count > 0, "P05 category leaked into combat fixture.");
                    request.Scenario = "persistence-p05-load";
                    TestRunner.True(request.Validate().Count > 0, "P05 cold bypassed archive identity.");
                }
                var invalid = ValidSaveBackedRequest(); invalid.Scenario = "persistence-p05-save";
                TestRunner.True(invalid.Validate().Count > 0, "P05 inferred an undeclared category.");
                invalid.PersistenceCase = "reaction";
                TestRunner.True(invalid.Validate().Count > 0, "P03 checkpoint leaked into P05.");
            });
            runner.Run("cold category and renamed archive cannot broaden Working descriptor types", () =>
            {
                foreach (var name in new[] { "manual", "quick", "auto", "manual-renamed", "queued" })
                {
                    var request = ValidSaveBackedRequest(); var fixture = request.Fixture.Working;
                    request.Scenario = "persistence-p05-load"; request.PersistenceCase = name;
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = name == "quick" || name == "auto" ? "Native slot 1" : "KMC_P01",
                        FileName = name == "quick" ? "Quick_1.zks" : name == "auto" ? "Auto_1.zks" :
                            name == "manual-renamed" ? "Manual_811_KMC_RENAMED.zks" : name == "queued" ? "Manual_302_KMC_P01.zks" : "Manual_300_KMC_P01.zks",
                        GameId = fixture.GameId, GameName = fixture.GameName, Area = fixture.Area,
                        Sha256 = new string('c', 64), Length = 1024, LastWriteTimeUtcTicks = fixture.LastWriteTimeUtcTicks };
                    TestRunner.Equal(0, request.Validate().Count, "Exact native cold category rejected.");
                    TestRunner.Equal(name == "quick" ? "Quick" : name == "auto" ? "Auto" : "Manual",
                        request.ExpectedNativeLoadType, "Declared native category lost before loader admission.");
                    request.PersistenceLoad.FileName = "../Manual_811_KMC_RENAMED.zks";
                    TestRunner.True(request.Validate().Count > 0, "Renamed archive traversal accepted.");
                    request.Scenario = "persistence-p01-load";
                    TestRunner.Equal("Manual", request.ExpectedNativeLoadType, "Native category escaped P05.");
                    TestRunner.True(request.Validate().Count > 0, "P05 case escaped its scenario.");
                }
            });
            runner.Run("alternating cold loads require two distinct exact native archives", () =>
            {
                var request = ValidSaveBackedRequest(); var f = request.Fixture.Working;
                request.Scenario = "persistence-p05-save"; request.PersistenceCase = "alternating";
                TestRunner.Equal(0, request.Validate().Count, "Alternating source rejected.");
                request.Scenario = "persistence-p05-load";
                request.PersistenceLoad = new RuntimeSaveDescriptor {
                    InternalName = "KMC_P01", FileName = "Manual_300_KMC_P01.zks", Sha256 = new string('c', 64),
                    GameId = f.GameId, GameName = f.GameName, Area = f.Area, Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                TestRunner.True(request.Validate().Count > 0, "Missing alternate archive was accepted.");
                request.PersistenceAlternate = new RuntimeSaveDescriptor {
                    InternalName = "KMC_P05_UNMOUNTED", FileName = "Manual_301_KMC_P05_UNMOUNTED.zks", Sha256 = new string('d', 64),
                    GameId = f.GameId, GameName = f.GameName, Area = f.Area, Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                TestRunner.Equal(0, request.Validate().Count, "Exact distinct A/B archives rejected.");
                request.PersistenceAlternate.Sha256 = request.PersistenceLoad.Sha256;
                TestRunner.True(request.Validate().Count > 0, "A/B aliased identical archive bytes.");
                request.PersistenceAlternate.Sha256 = new string('d', 64);
                request.PersistenceAlternate.FileName = "../Manual_301_KMC_P05_UNMOUNTED.zks";
                TestRunner.True(request.Validate().Count > 0, "Alternate traversal accepted.");
                request.PersistenceAlternate.FileName = "Manual_301_KMC_P05_UNMOUNTED.zks";
                request.PersistenceCase = "manual";
                TestRunner.True(request.Validate().Count > 0, "Alternate archive leaked into single-load scenario.");
                request.PersistenceCase = "alternating"; request.Scenario = "persistence-p05-save";
                TestRunner.True(request.Validate().Count > 0, "Source creation accepted cold archive authority.");
            });
            runner.Run("P06 owns exactly two read-only archive identities and a bounded validation case", () =>
            {
                foreach (var name in new[] { "legacy", "schema1", "future", "malformed", "profile", "campaign",
                    "missing-rider", "missing-mount", "mismatched-profile", "policy", "combat-missing", "combat-ai",
                    "failed-area-load" })
                {
                    // The failed-load derivative edits a native member, so it owns
                    // its own leaf and can never be byte-identical to its source.
                    var failedLoad = RuntimeRequest.IsFailedLoad(name);
                    var leaf = failedLoad ? "Manual_813_KMC_P06_AREA.zks" : "Manual_812_KMC_P06.zks";
                    var request = ValidSaveBackedRequest(); var f = request.Fixture.Working;
                    request.Scenario = "persistence-p06-load"; request.PersistenceCase = name;
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "KMC_P01", FileName = "Manual_300_KMC_P01.zks", Sha256 = new string('c', 64),
                        GameId = f.GameId, GameName = f.GameName, Area = f.Area, Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                    TestRunner.True(request.Validate().Count > 0, "P06 accepted a missing validation copy.");
                    request.PersistenceAlternate = new RuntimeSaveDescriptor {
                        InternalName = "KMC_P01", FileName = leaf, Sha256 = new string('d', 64),
                        GameId = f.GameId, GameName = f.GameName, Area = f.Area, Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                    TestRunner.Equal(0, request.Validate().Count, "P06 exact archive pair rejected.");
                    request.PersistenceAlternate.FileName = failedLoad ? "Manual_812_KMC_P06.zks" : "Manual_813_KMC_P06_AREA.zks";
                    TestRunner.True(request.Validate().Count > 0, "P06 accepted the other variant's leaf.");
                    request.PersistenceAlternate.FileName = leaf;
                    if (failedLoad)
                    {
                        request.PersistenceAlternate.Sha256 = request.PersistenceLoad.Sha256;
                        TestRunner.True(request.Validate().Count > 0, "P06 failed-load accepted an unchanged derivative.");
                        request.PersistenceAlternate.Sha256 = new string('d', 64);
                    }
                    request.PersistenceAlternate.GameId = "00000000-0000-0000-0000-000000000001";
                    TestRunner.True(request.Validate().Count > 0, "P06 allowed a foreign native campaign.");
                    request.PersistenceAlternate.GameId = f.GameId;
                    request.PersistenceAlternate.FileName = "../" + leaf;
                    TestRunner.True(request.Validate().Count > 0, "P06 variant escaped its direct-child leaf.");
                    request.PersistenceAlternate.FileName = leaf;
                    request.Scenario = "persistence-p01-load";
                    TestRunner.True(request.Validate().Count > 0, "P06 variant leaked into an old scenario.");
                }
            });
            runner.Run("P06 foreign-header derivative carries B's own native identity on the alternate only", () =>
            {
                // Campaign B's own archive whose KMC member claims A: the alternate
                // is B's native header and bytes; the primary stays A's mounted save.
                const string minted = "bf673e4e-5e19-4ec3-b5a5-54d59ea73357";
                var request = ValidSaveBackedRequest(); var f = request.Fixture.Working;
                request.Scenario = "persistence-p06-load"; request.PersistenceCase = "foreign-header-campaign";
                request.PersistenceLoad = new RuntimeSaveDescriptor {
                    InternalName = "KMC_P01", FileName = "Manual_300_KMC_P01.zks", Sha256 = new string('c', 64),
                    GameId = f.GameId, GameName = f.GameName, Area = f.Area, Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                TestRunner.True(request.Validate().Count > 0, "Foreign-header load accepted a missing derivative.");
                request.PersistenceAlternate = new RuntimeSaveDescriptor {
                    InternalName = "KMC_B", FileName = "Manual_812_KMC_P06.zks", Sha256 = new string('d', 64),
                    GameId = minted, GameName = "Baron", Area = new string('e', 32),
                    Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                TestRunner.Equal(0, request.Validate().Count, "Exact foreign-header pair rejected.");
                request.PersistenceAlternate.GameId = f.GameId;
                TestRunner.True(request.Validate().Count > 0, "Foreign-header derivative accepted A's own campaign.");
                request.PersistenceAlternate.GameId = Guid.Empty.ToString();
                TestRunner.True(request.Validate().Count > 0, "Foreign-header derivative accepted an empty campaign identity.");
                request.PersistenceAlternate.GameId = minted; request.PersistenceAlternate.Area = f.Area;
                TestRunner.True(request.Validate().Count > 0, "Foreign-header derivative accepted A's own area.");
                request.PersistenceAlternate.Area = new string('e', 32); request.PersistenceAlternate.InternalName = "KMC_P01";
                TestRunner.True(request.Validate().Count > 0, "Foreign-header derivative accepted A's own save name.");
                request.PersistenceAlternate.InternalName = "KMC_B"; request.PersistenceAlternate.Sha256 = request.PersistenceLoad.Sha256;
                TestRunner.True(request.Validate().Count > 0, "Foreign-header derivative aliased A's bytes.");
                request.PersistenceAlternate.Sha256 = new string('d', 64); request.PersistenceAlternate.FileName = "Manual_813_KMC_P06_AREA.zks";
                TestRunner.True(request.Validate().Count > 0, "Foreign-header derivative accepted the failed-load leaf.");
                request.PersistenceAlternate.FileName = "Manual_812_KMC_P06.zks"; request.PersistenceCase = "campaign";
                TestRunner.True(request.Validate().Count > 0, "The metadata-only campaign variant accepted a foreign native header.");
                request.PersistenceCase = "foreign-header-campaign"; request.PersistenceLoad.GameId = minted;
                TestRunner.True(request.Validate().Count > 0, "Foreign-header primary accepted B's identity.");
                request.PersistenceLoad.GameId = f.GameId; request.Scenario = "persistence-p07-load";
                TestRunner.True(request.Validate().Count > 0, "Foreign-header derivative leaked into a recovery scenario.");
            });
            runner.Run("P07 recovery requests retain exact source and cold archive authority", () =>
            {
                // The transition autosave each cross-area source produced is a
                // distinct cold artifact from its destination manual archive:
                // AfterEntry committed in the destination, BeforeExit in the
                // departure area, and neither may be swapped for the other.
                foreach (var entry in new[] { true, false })
                {
                    var target = new string('e', 32);
                    var request = ValidSaveBackedRequest(); var f = request.Fixture.Working;
                    request.Scenario = "persistence-p07-load";
                    request.PersistenceCase = entry ? "area-cross-entry-auto" : "area-cross-exit-auto";
                    request.PersistenceAreaTarget = new RuntimeAreaTransitionTarget {
                        EnterPoint = new string('d', 32), Area = target,
                        AutoSaveMode = entry ? "AfterEntry" : "BeforeExit" };
                    var committed = entry ? target : f.Area;
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "Auto 1", FileName = "Auto_1.zks", Sha256 = new string('c', 64),
                        GameId = f.GameId, GameName = f.GameName, Area = committed,
                        Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                    TestRunner.Equal(0, request.Validate().Count, "Exact transition autosave cold request rejected.");
                    request.PersistenceLoad.Area = entry ? f.Area : target;
                    TestRunner.True(request.Validate().Count > 0, "Transition autosave accepted the other leg's area.");
                    request.PersistenceLoad.Area = committed;
                    request.PersistenceLoad.FileName = "Manual_300_KMC_P01.zks";
                    TestRunner.True(request.Validate().Count > 0, "Transition autosave accepted a manual leaf.");
                    request.PersistenceLoad.FileName = "Auto_1.zks";
                    request.PersistenceAreaTarget.AutoSaveMode = entry ? "BeforeExit" : "AfterEntry";
                    TestRunner.True(request.Validate().Count > 0, "Transition autosave accepted the other authored mode.");
                    request.PersistenceAreaTarget.AutoSaveMode = entry ? "AfterEntry" : "BeforeExit";
                    request.PersistenceLoad.GameId = "00000000-0000-0000-0000-000000000001";
                    TestRunner.True(request.Validate().Count > 0, "Transition autosave accepted a foreign campaign.");
                    request.PersistenceLoad.GameId = f.GameId;
                    request.Scenario = "persistence-p07-save";
                    TestRunner.True(request.Validate().Count > 0, "Transition autosave accepted a writing scenario.");
                }
                {
                    // F4 dungeon entry reload: cold-only, the same pinned route, exactly the entry's Auto_1 on the floor.
                    var request = ValidSaveBackedRequest(); var f = request.Fixture.Working;
                    f.Area = request.Fixture.Baseline.Area = RuntimeRequest.DungeonEntryFloorArea;
                    request.Scenario = "persistence-p07-load"; request.PersistenceCase = RuntimeRequest.DungeonEntryAutoCase;
                    request.PersistenceAreaTarget = new RuntimeAreaTransitionTarget { EnterPoint = RuntimeRequest.DungeonEntryHubEnterPoint,
                        Area = RuntimeRequest.DungeonEntryHubArea, AutoSaveMode = "AfterEntry" };
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "Autosave1", FileName = "Auto_1.zks", Sha256 = new string('c', 64),
                        GameId = f.GameId, GameName = f.GameName, Area = RuntimeRequest.DungeonEntryFloorArea,
                        Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                    TestRunner.Equal(0, request.Validate().Count, "Exact dungeon entry reload rejected: " + string.Join("; ", request.Validate()));
                    TestRunner.True(RuntimeRequest.IsTransitionAutoCase(request.PersistenceCase) && request.ExpectedNativeLoadType == "Auto",
                        "Dungeon entry reload is not the Auto transition consumer.");
                    request.PersistenceLoad.Area = RuntimeRequest.DungeonEntryHubArea;
                    TestRunner.True(request.Validate().Count > 0, "Dungeon entry reload accepted the hub area.");
                    request.PersistenceLoad.Area = RuntimeRequest.DungeonEntryFloorArea;
                    request.PersistenceLoad.FileName = "Manual_300_KMC_P01.zks";
                    TestRunner.True(request.Validate().Count > 0, "Dungeon entry reload accepted a manual leaf.");
                    request.PersistenceLoad.FileName = "Auto_1.zks";
                    request.PersistenceAreaTarget.AutoSaveMode = "BeforeExit";
                    TestRunner.True(request.Validate().Count > 0, "Dungeon entry reload accepted another authored mode.");
                    request.PersistenceAreaTarget.AutoSaveMode = "AfterEntry";
                    request.PersistenceAreaTarget.EnterPoint = new string('d', 32);
                    TestRunner.True(request.Validate().Count > 0, "Dungeon entry reload accepted another route.");
                    request.PersistenceAreaTarget.EnterPoint = RuntimeRequest.DungeonEntryHubEnterPoint;
                    request.PersistenceLoad.GameId = "00000000-0000-0000-0000-000000000001";
                    TestRunner.True(request.Validate().Count > 0, "Dungeon entry reload accepted a foreign campaign.");
                    request.PersistenceLoad.GameId = f.GameId;
                    request.Scenario = "persistence-p07-save";
                    TestRunner.True(request.Validate().Count > 0, "Dungeon entry reload accepted a writing scenario.");
                }
                {
                    // F4 dungeon entry: save-only, exactly the pinned hub entry with AfterEntry, from the Working fixture floor.
                    var request = ValidSaveBackedRequest();
                    request.Fixture.Working.Area = RuntimeRequest.DungeonEntryFloorArea; request.Fixture.Baseline.Area = RuntimeRequest.DungeonEntryFloorArea;
                    request.Scenario = "persistence-p07-save"; request.PersistenceCase = RuntimeRequest.DungeonEntryCase;
                    TestRunner.True(request.Validate().Count > 0, "Dungeon entry accepted no declared route.");
                    request.PersistenceAreaTarget = new RuntimeAreaTransitionTarget { EnterPoint = RuntimeRequest.DungeonEntryHubEnterPoint,
                        Area = RuntimeRequest.DungeonEntryHubArea, AutoSaveMode = "AfterEntry" };
                    TestRunner.Equal(0, request.Validate().Count, "Exact dungeon entry rejected: " + string.Join("; ", request.Validate()));
                    var declared = request.PersistenceAreaTarget;
                    foreach (var bad in new[] {
                        new RuntimeAreaTransitionTarget { EnterPoint = new string('d', 32), Area = declared.Area, AutoSaveMode = "AfterEntry" },
                        new RuntimeAreaTransitionTarget { EnterPoint = declared.EnterPoint, Area = new string('e', 32), AutoSaveMode = "AfterEntry" },
                        new RuntimeAreaTransitionTarget { EnterPoint = declared.EnterPoint, Area = declared.Area, AutoSaveMode = "BeforeExit" },
                        new RuntimeAreaTransitionTarget { EnterPoint = declared.EnterPoint, Area = declared.Area, AutoSaveMode = "None" } })
                    {
                        request.PersistenceAreaTarget = bad;
                        TestRunner.True(request.Validate().Count > 0, "Dungeon entry accepted another route or mode.");
                    }
                    request.PersistenceAreaTarget = declared;
                    var floor = request.Fixture.Working.Area; request.Fixture.Working.Area = request.Fixture.Baseline.Area = new string('a', 32);
                    TestRunner.True(request.Validate().Count > 0, "Dungeon entry accepted another fixture area.");
                    request.Fixture.Working.Area = request.Fixture.Baseline.Area = floor;
                    request.Scenario = "persistence-p07-load";
                    TestRunner.True(request.Validate().Count > 0, "Dungeon entry accepted a cold-load scenario.");
                }
                foreach (var name in new[] { "timeout", "cancel-wait", "locked-replace", "serialization-cancel", "serialization-cancel-output", "disable-reenable", "area-reload",
                    "area-cross-entry", "area-cross-exit" })
                {
                    var cross = name == "area-cross-entry" || name == "area-cross-exit";
                    var target = new string('e', 32);
                    var request = ValidSaveBackedRequest(); var f = request.Fixture.Working;
                    request.Scenario = "persistence-p07-save"; request.PersistenceCase = name;
                    if (cross)
                    {
                        TestRunner.True(request.Validate().Count > 0, "Cross-area case accepted no declared destination.");
                        request.PersistenceAreaTarget = new RuntimeAreaTransitionTarget {
                            EnterPoint = new string('d', 32), Area = target,
                            AutoSaveMode = name == "area-cross-entry" ? "AfterEntry" : "BeforeExit" };
                    }
                    TestRunner.Equal(0, request.Validate().Count, "Exact recovery save rejected.");
                    if (cross)
                    {
                        var declared = request.PersistenceAreaTarget;
                        request.PersistenceAreaTarget = new RuntimeAreaTransitionTarget {
                            EnterPoint = declared.EnterPoint, Area = f.Area, AutoSaveMode = declared.AutoSaveMode };
                        TestRunner.True(request.Validate().Count > 0, "Cross-area accepted its own loaded area as the destination.");
                        request.PersistenceAreaTarget = new RuntimeAreaTransitionTarget {
                            EnterPoint = declared.EnterPoint, Area = target, AutoSaveMode = "None" };
                        TestRunner.True(request.Validate().Count > 0, "Cross-area accepted an unauthored transition mode.");
                        request.PersistenceAreaTarget = declared;
                    }
                    request.Scenario = "persistence-p07-load";
                    TestRunner.True(request.Validate().Count > 0, "Recovery cold load accepted no archive.");
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "KMC_P01", FileName = "Manual_300_KMC_P01.zks", Sha256 = new string('c', 64),
                        GameId = f.GameId, GameName = f.GameName, Area = cross ? target : f.Area,
                        Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                    TestRunner.Equal(0, request.Validate().Count, "Exact recovery cold archive rejected.");
                    if (cross)
                    {
                        request.PersistenceLoad.Area = f.Area;
                        TestRunner.True(request.Validate().Count > 0, "Cross-area cold archive accepted the departure area.");
                        request.PersistenceLoad.Area = target;
                    }
                    request.PersistenceLoad.GameId = "00000000-0000-0000-0000-000000000001";
                    TestRunner.True(request.Validate().Count > 0, "Recovery cold request allowed a foreign campaign.");
                    request.PersistenceLoad = null; request.Scenario = "persistence-p01-save";
                    TestRunner.True(request.Validate().Count > 0, "Recovery fault leaked into an old scenario.");
                    request.Scenario = "persistence-p07-save"; request.PersistenceCase = "area-reload";
                    request.PersistenceAreaTarget = new RuntimeAreaTransitionTarget {
                        EnterPoint = new string('d', 32), Area = target, AutoSaveMode = "AfterEntry" };
                    TestRunner.True(request.Validate().Count > 0, "A same-area case accepted a cross-area destination.");
                }
                // Save-only removal cases, and the cold-only integration-absent
                // case that opens the cleanup archive under its own name.
                foreach (var name in new[] { "prepare-removal", "disable-during-load" })
                {
                    var request = ValidSaveBackedRequest(); var f = request.Fixture.Working;
                    request.Scenario = "persistence-p07-save"; request.PersistenceCase = name;
                    TestRunner.Equal(0, request.Validate().Count, "Exact removal save case rejected.");
                    request.Scenario = "persistence-p07-load";
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "KMC_P01", FileName = "Manual_300_KMC_P01.zks", Sha256 = new string('c', 64),
                        GameId = f.GameId, GameName = f.GameName, Area = f.Area, Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                    TestRunner.True(request.Validate().Count > 0, "A save-only removal case accepted a cold load.");
                }
                {
                    var request = ValidSaveBackedRequest();
                    request.Scenario = "persistence-p07-save"; request.PersistenceCase = "prepare-removal";
                    request.OwnerStockRemoval = true;
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "KMC_C7_STOCK_MAMMOTH", FileName = "Manual_304_KMC_C7_STOCK_MAMMOTH.zks",
                        Sha256 = "e475d49c3590927c7f216d301aa8535f6dbbdc7af2066f4c01f58fff335866fa",
                        Length = 1257468, LastWriteTimeUtcTicks = request.Fixture.Working.LastWriteTimeUtcTicks,
                        GameId = "3f7381f7-aba6-43bf-bae6-39c6a66a7180", GameName = "Testy the Modless",
                        Area = "b10e86516b6437d45a629931c30936fe" };
                    TestRunner.Equal(0, request.Validate().Count, "Exact batch64 stock Mammoth removal source rejected.");
                    TestRunner.Equal("Manual_305_KMC_P01.zks", RuntimeRequest.P07OpeningLeaf(request), "Owner removal opened the legacy Working leaf.");
                    request.PersistenceLoad.Sha256 = new string('c', 64);
                    TestRunner.True(request.Validate().Count > 0, "Owner removal accepted another source archive.");
                    request.PersistenceLoad.Sha256 = "e475d49c3590927c7f216d301aa8535f6dbbdc7af2066f4c01f58fff335866fa";
                    request.PersistenceCase = "disable-during-load";
                    TestRunner.True(request.Validate().Count > 0, "Owner removal escaped its one positive cleanup case.");
                    request.PersistenceCase = "prepare-removal"; request.OwnerStockRemoval = false;
                    TestRunner.True(request.Validate().Count > 0, "Owner removal accepted a false opt-in flag.");
                    TestRunner.Equal("Manual_300_KMC_P01.zks", RuntimeRequest.P07OpeningLeaf(request), "Legacy P07 opening leaf changed.");
                }
                {
                    var request = ValidSaveBackedRequest(); var f = request.Fixture.Working;
                    request.Scenario = "persistence-p07-save"; request.PersistenceCase = "absent-kmc";
                    TestRunner.True(request.Validate().Count > 0, "The integration-absent case accepted a writing scenario.");
                    request.Scenario = "persistence-p07-load";
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "KMC_CLEANUP", FileName = "Manual_301_KMC_CLEANUP.zks", Sha256 = new string('c', 64),
                        GameId = f.GameId, GameName = f.GameName, Area = f.Area, Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                    TestRunner.Equal(0, request.Validate().Count, "Exact integration-absent cold request rejected.");
                    request.PersistenceLoad.FileName = "Manual_300_KMC_P01.zks"; request.PersistenceLoad.InternalName = "KMC_P01";
                    TestRunner.True(request.Validate().Count > 0, "The integration-absent case accepted a mounted archive leaf.");
                    request.PersistenceLoad.FileName = "Manual_301_KMC_CLEANUP.zks"; request.PersistenceLoad.InternalName = "KMC_CLEANUP";
                    request.PersistenceLoad.GameId = "00000000-0000-0000-0000-000000000001";
                    TestRunner.True(request.Validate().Count > 0, "The integration-absent case accepted a foreign campaign.");
                }
                // The genuine no-DLL cleanup-save observation is cold-load only and
                // opens the prepared cleanup archive under its own name.
                {
                    var request = ValidSaveBackedRequest(); var f = request.Fixture.Working;
                    request.Scenario = "persistence-p07-save"; request.PersistenceCase = "removal-no-dll";
                    TestRunner.True(request.Validate().Count > 0, "The no-DLL case accepted a writing scenario.");
                    request.Scenario = "persistence-p07-load";
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "KMC_CLEANUP", FileName = "Manual_301_KMC_CLEANUP.zks", Sha256 = new string('c', 64),
                        GameId = f.GameId, GameName = f.GameName, Area = f.Area, Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                    TestRunner.Equal(0, request.Validate().Count, "Exact no-DLL cold request rejected.");
                    request.PersistenceLoad.FileName = "Manual_300_KMC_P01.zks"; request.PersistenceLoad.InternalName = "KMC_P01";
                    TestRunner.True(request.Validate().Count > 0, "The no-DLL case accepted a mounted archive leaf.");
                }
                {
                    var request = ValidSaveBackedRequest();
                    request.Scenario = "persistence-p07-load"; request.PersistenceCase = "removal-no-dll";
                    request.OwnerStockRemoval = true;
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "KMC_CLEANUP", FileName = "Manual_306_KMC_CLEANUP.zks",
                        Sha256 = "2c46c2700f117b3f0d50f688d2c89bd879de79d4b0b40eaf3b2502c1015bdfc2",
                        Length = 1263594, LastWriteTimeUtcTicks = request.Fixture.Working.LastWriteTimeUtcTicks,
                        GameId = "3f7381f7-aba6-43bf-bae6-39c6a66a7180", GameName = "Testy the Modless",
                        Area = "b10e86516b6437d45a629931c30936fe" };
                    TestRunner.Equal(0, request.Validate().Count, "Exact owner stock no-DLL cold source rejected.");
                    request.PersistenceLoad.Length = 1263595;
                    TestRunner.True(request.Validate().Count > 0, "Owner stock no-DLL request accepted batch65's hash with another length.");
                    // 7E run plan gate G7 (a): a same-candidate final r31 cleanup Manual (harness-proven provenance).
                    request.PersistenceLoad.Sha256 = new string('4', 64); request.PersistenceLoad.Length = 1270001;
                    TestRunner.Equal(0, request.Validate().Count, "Final r31 owner stock no-DLL cold source rejected.");
                    request.PersistenceLoad.Length = 0;
                    TestRunner.True(request.Validate().Count > 0, "Final r31 owner stock no-DLL request accepted an empty archive.");
                    request.PersistenceLoad.Length = 1270001;
                    request.PersistenceLoad.Sha256 = "e475d49c3590927c7f216d301aa8535f6dbbdc7af2066f4c01f58fff335866fa";
                    TestRunner.True(request.Validate().Count > 0, "Owner stock no-DLL request accepted the stock Mammoth input as its cleanup.");
                    request.PersistenceLoad.Sha256 = "NOT-A-HASH";
                    TestRunner.True(request.Validate().Count > 0, "Owner stock no-DLL request accepted a malformed cleanup hash.");
                    request.PersistenceLoad.Sha256 = "2c46c2700f117b3f0d50f688d2c89bd879de79d4b0b40eaf3b2502c1015bdfc2"; request.PersistenceLoad.Length = 1263594;
                    request.PersistenceLoad.FileName = "Manual_301_KMC_CLEANUP.zks";
                    TestRunner.True(request.Validate().Count > 0, "Owner stock no-DLL request accepted the legacy cleanup leaf.");
                    request.PersistenceLoad.FileName = "Manual_306_KMC_CLEANUP.zks";
                    request.PersistenceLoad.GameId = request.Fixture.Working.GameId;
                    TestRunner.True(request.Validate().Count > 0, "Owner stock no-DLL request accepted Working campaign ancestry.");
                    request.PersistenceLoad.GameId = "3f7381f7-aba6-43bf-bae6-39c6a66a7180";
                    request.PersistenceCase = "absent-kmc";
                    TestRunner.True(request.Validate().Count > 0, "Owner stock no-DLL source escaped the genuine observer case.");
                }
                // Death boundaries: a writing run and a cold load of the exact
                // no-pair archive that run wrote, under its own name.
                foreach (var name in new[] { "rider-death", "mount-death" })
                {
                    var request = ValidSaveBackedRequest(); var f = request.Fixture.Working;
                    request.Scenario = "persistence-p07-save"; request.PersistenceCase = name;
                    TestRunner.Equal(0, request.Validate().Count, "Exact death save case rejected.");
                    request.Scenario = "persistence-p07-load";
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "KMC_DEATH", FileName = "Manual_301_KMC_DEATH.zks", Sha256 = new string('c', 64),
                        GameId = f.GameId, GameName = f.GameName, Area = f.Area, Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                    TestRunner.Equal(0, request.Validate().Count, "Exact death cold request rejected.");
                    request.PersistenceLoad.FileName = "Manual_300_KMC_P01.zks"; request.PersistenceLoad.InternalName = "KMC_P01";
                    TestRunner.True(request.Validate().Count > 0, "A death cold load accepted the mounted archive leaf.");
                    request.PersistenceLoad.FileName = "Manual_301_KMC_DEATH.zks"; request.PersistenceLoad.InternalName = "KMC_DEATH";
                    request.PersistenceLoad.GameId = "00000000-0000-0000-0000-000000000001";
                    TestRunner.True(request.Validate().Count > 0, "A death cold load accepted a foreign campaign.");
                }
                // The live eligibility change: a writing run and a cold load of
                // the exact no-pair archive that run wrote, under its own name.
                {
                    var request = ValidSaveBackedRequest(); var f = request.Fixture.Working;
                    request.Scenario = "persistence-p07-save"; request.PersistenceCase = "rider-size-change";
                    TestRunner.Equal(0, request.Validate().Count, "Exact eligibility save case rejected.");
                    request.Scenario = "persistence-p07-load";
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "KMC_SIZE", FileName = "Manual_301_KMC_SIZE.zks", Sha256 = new string('c', 64),
                        GameId = f.GameId, GameName = f.GameName, Area = f.Area, Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                    TestRunner.Equal(0, request.Validate().Count, "Exact eligibility cold request rejected.");
                    request.PersistenceLoad.FileName = "Manual_300_KMC_P01.zks"; request.PersistenceLoad.InternalName = "KMC_P01";
                    TestRunner.True(request.Validate().Count > 0, "An eligibility cold load accepted the mounted archive leaf.");
                    request.PersistenceLoad.FileName = "Manual_301_KMC_DEATH.zks"; request.PersistenceLoad.InternalName = "KMC_DEATH";
                    TestRunner.True(request.Validate().Count > 0, "An eligibility cold load accepted a death archive leaf.");
                    request.PersistenceLoad.FileName = "Manual_301_KMC_SIZE.zks"; request.PersistenceLoad.InternalName = "KMC_SIZE";
                    request.PersistenceLoad.GameId = "00000000-0000-0000-0000-000000000001";
                    TestRunner.True(request.Validate().Count > 0, "An eligibility cold load accepted a foreign campaign.");
                }
                // Campaign B's own manual archive opened cold: B's minted identity
                // and area, which are exactly NOT the fixture's.
                {
                    var request = ValidSaveBackedRequest(); var f = request.Fixture.Working;
                    const string minted = "bf673e4e-5e19-4ec3-b5a5-54d59ea73357";
                    request.Scenario = "persistence-p07-save"; request.PersistenceCase = "campaign-b";
                    TestRunner.Equal(0, request.Validate().Count, "Exact campaign-B save case rejected.");
                    request.Scenario = "persistence-p07-load";
                    TestRunner.True(request.Validate().Count > 0, "A campaign-B cold load accepted no archive.");
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "KMC_P01", FileName = "Manual_300_KMC_P01.zks", Sha256 = new string('c', 64),
                        GameId = f.GameId, GameName = f.GameName, Area = f.Area, Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                    TestRunner.True(request.Validate().Count > 0, "A campaign-B cold load accepted the fixture's own mounted archive.");
                    request.PersistenceLoad = new RuntimeSaveDescriptor {
                        InternalName = "KMC_B", FileName = "Manual_302_KMC_B.zks", Sha256 = new string('c', 64),
                        GameId = minted, GameName = "Baron", Area = new string('c', 32),
                        Length = 1024, LastWriteTimeUtcTicks = f.LastWriteTimeUtcTicks };
                    TestRunner.Equal(0, request.Validate().Count, "Exact campaign-B cold request rejected.");
                    request.PersistenceLoad.GameId = f.GameId;
                    TestRunner.True(request.Validate().Count > 0, "A campaign-B cold load accepted the fixture campaign.");
                    request.PersistenceLoad.GameId = Guid.Empty.ToString();
                    TestRunner.True(request.Validate().Count > 0, "A campaign-B cold load accepted an empty campaign identity.");
                    request.PersistenceLoad.GameId = minted; request.PersistenceLoad.Area = f.Area;
                    TestRunner.True(request.Validate().Count > 0, "A campaign-B cold load accepted the fixture area.");
                    request.PersistenceLoad.Area = new string('c', 32); request.PersistenceLoad.GameName = "";
                    TestRunner.True(request.Validate().Count > 0, "A campaign-B cold load accepted an empty campaign name.");
                    request.PersistenceLoad.GameName = "Baron";
                    request.PersistenceLoad.FileName = "Manual_300_KMC_P01.zks"; request.PersistenceLoad.InternalName = "KMC_P01";
                    TestRunner.True(request.Validate().Count > 0, "A campaign-B cold load accepted the mounted archive leaf.");
                    request.PersistenceLoad.FileName = "Manual_302_KMC_B.zks"; request.PersistenceLoad.InternalName = "KMC_B";
                    request.Scenario = "persistence-p01-load";
                    TestRunner.True(request.Validate().Count > 0, "Campaign B's archive leaked into an old scenario.");
                }
            });
            RuntimeSaveAuthorizationTests.Register(runner);
            ScopedEnumeratorTests.Register(runner);
            DeferredSaveEnumeratorTests.Register(runner);
            SaveWaitObservationTests.Register(runner);
            OwnedWorkerTeardownPolicyTests.Register(runner);
            NativeSaveCommitOutcomeTests.Register(runner);
            NativeArchiveReplacementPathTests.Register(runner);
            RemovalReadinessPolicyTests.Register(runner);
            NativeLoadWorldTests.Register(runner);
            PersistenceSaveAuthorizationTests.Register(runner);
            WorkingFixtureLoadWatchdogTests.Register(runner);
            SustainedRoutineProgressTests.Register(runner);
            BoundaryFailureDrainTests.Register(runner);
            BoundaryScenarioEvidenceContractTests.Register(runner);
            MovementScreenshotCaptureTests.Register(runner);
            MovementOverlayCustodyTests.Register(runner);
            MovementNavigationBoundaryPolicyTests.Register(runner);
            MovementRadialDistanceOrderTests.Register(runner);
            NavigationEndpointDistanceTrackerTests.Register(runner);
            NativeGroundStepDestinationPolicyTests.Register(runner);
            DoorReturnGoalPolicyTests.Register(runner);
            GroundGoalFootprintPolicyTests.Register(runner);
            Chunk7SixPairGroundGoalPolicyTests.Register(runner);
            NativeLifecycleDeliveryLedgerTests.Register(runner);
            NativeMountedAbilityActivationLedgerTests.Register(runner);
            NativeAreaBoundaryProgressTests.Register(runner);
            MountedRiderPoseTests.Register(runner);
            MountedRiderGroundingPolicyTests.Register(runner);
            MountedStabilizationPolicyTests.Register(runner);
            ExplorationRepairTests.Register(runner);
            MountedGroupPacePolicyTests.Register(runner);
            MountedPhysicalMoverPaceTests.Register(runner);
            MountedDestinationMarkerTests.Register(runner);
            MountedClickApproachAuthorityTests.Register(runner);
            MountedBoundedFaultReportTests.Register(runner);
            MountedContinuousDriveTests.Register(runner);
            CutsceneContinuityTests.Register(runner);
            CandlemereCrossingTests.Register(runner);
            MountedLeavingTests.Register(runner);
            ScenePlacementAttributionTests.Register(runner);
            CombatHoldNoticeTests.Register(runner);
            BaldHilltopMountAdmissionTests.Register(runner);
            RatnookDoorRepairTests.Register(runner);
            FirstWorldReloadTests.Register(runner);
            PostLoadViewReadinessTests.Register(runner);
            SaveLoadEntranceRepairTests.Register(runner);
            SaveRequestObservationTests.Register(runner);
            MountedApproachPolicyTests.Register(runner);
            MountedDoorOccupancyPolicyTests.Register(runner);
            MountedApproachLifecycleTests.Register(runner);
            MountedCarriedApproachPolicyTests.Register(runner);
            MountedAutomaticAttackPolicyTests.Register(runner);
            MountedPlayerIntentBoundaryTests.Register(runner);
            SpeedLegSamplerTests.Register(runner);
            NativeMountedControlPolicyTests.Register(runner);
            MountedControlSlotPolicyTests.Register(runner);
            MountedControlPlacementIntentTests.Register(runner);
            CityCompanionRosterProjectionTests.Register(runner);
            MountedDownedTargetOrderTests.Register(runner);
            MountedRangedProvocationPolicyTests.Register(runner);
            MountedCoverPartnerPolicyTests.Register(runner);
            NativeShellBindingPolicyTests.Register(runner);
            RelationshipCommandEvidenceTests.Register(runner);
            ChargeCohortTests.Register(runner);
            InterruptedEvidenceFinalizerTests.Register(runner);
            ModLoadSmokePolicyTests.Register(runner);
            UnifiedMountedTurnPolicyTests.Register(runner);
            PairedCommandSchedulerTests.Register(runner);
            MountedStockAttackPolicyTests.Register(runner);
            MountedAlpha2LifecycleTests.Register(runner);
            HorseTripRepairPolicyTests.Register(runner);
            HorseStrikeHandleBindingTests.Register(runner);
            Finalize3MovementEconomyTests.Register(runner);
            MountedRiderFullAttackPolicyTests.Register(runner);
            MountedPresentationPolicyTests.Register(runner);
            Finalize4OrdersAiTransitionsTests.Register(runner);
            MountedGroundOrderAdmissionPolicyTests.Register(runner);
            runner.Run("Chunk 4 core native requests and leaves remain serializable", () =>
            {
                foreach (var scenario in new[] { "chunk4-rider-incapacitation-tb", "chunk4-rider-death-tb", "chunk4-mount-death-tb",
                    "chunk4-targeting-rider-rt", "chunk4-targeting-mount-rt", "chunk4-ground-arrival-rt", "chunk4-horse-strike-comparison-rt", "chunk4-ranged-native-control-rt", "chunk4-interrupt-melee-rt", "chunk4-interrupt-ranged-rt", "chunk4-inspection-rt", "chunk4-session-rt", "chunk4-session-tb" })
                {
                    var request = ValidSaveBackedRequest(); request.Scenario = scenario;
                    TestRunner.Equal(0, request.Validate().Count, "Core request rejected: " + scenario);
                    TestRunner.True(HorseCompanionRegistrationScenarioPolicy.SupportsScenario(scenario), "Core registration missing.");
                }
                foreach (var name in new[] { "C4-LIFE-rider-incapacitation", "C4-LIFE-rider-death-live-command", "C4-LIFE-mount-death-live-command",
                    "C4-TARGETING-rider-heal", "C4-TARGETING-rider-hostile", "C4-TARGETING-mount-heal", "C4-TARGETING-mount-hostile", "C4-TARGETING-area-both",
                    "C4-GROUND-mounted-arrival", "C4-GROUND-unmounted-arrival",
                    "C4-HORSE-mounted-three-primaries", "C4-HORSE-unmounted-strike-recovery", "C4-RANGED-native-mixed-range", "C4-INTERRUPT-melee-pause-resume", "C4-INTERRUPT-melee-pause-stop-recover", "C4-INTERRUPT-melee-moving-target", "C4-INTERRUPT-melee-retarget-windup", "C4-INTERRUPT-melee-target-death-windup", "C4-INTERRUPT-melee-target-death-midroutine", "C4-INTERRUPT-ranged-pause-resume", "C4-INTERRUPT-ranged-pause-stop-recover", "C4-INTERRUPT-ranged-moving-target", "C4-INTERRUPT-ranged-retarget-windup", "C4-INTERRUPT-ranged-retarget-inflight", "C4-INTERRUPT-ranged-target-death-windup", "C4-INTERRUPT-ranged-target-death-inflight", "C4-INSPECTION-rider", "C4-INSPECTION-mount", "C4-SESSION-RT-1", "C4-SESSION-RT-2", "C4-SESSION-RT-3", "C4-SESSION-TB-1", "C4-SESSION-TB-2", "C4-SESSION-TB-3" })
                {
                    var result = new RuntimeSubscenarioResult { Name = name, Status = "PASS", AssertionPassCount = 1, Errors = new string[0] };
                    TestRunner.Equal(0, result.Validate().Count, "Core native leaf missing: " + name);
                }
            });
            MountedChargeSafetyTests.Register(runner);
            MountedChargePolicyTests.Register(runner);
            MountedChargeFollowThroughTests.Register(runner);
            MountedChargeMountRulesTests.Register(runner);
            MountedChargeApplicationTransactionTests.Register(runner);
            MountedChargeCompensationTests.Register(runner);
            MountedChargeOwnershipTests.Register(runner);
            MountedChargeBoundaryTests.Register(runner);
            MountedChargeFactOwnershipTests.Register(runner);
            MountedChargeVisualOwnershipTests.Register(runner);
            MountedChargeConditionOwnershipTests.Register(runner);
            MountedChargeRevalidationTests.Register(runner);
            MountedChargeTransactionSequenceTests.Register(runner);
            MountedChargeCleanupLedgerTests.Register(runner);
            MountedRangedRoutineCompletionTests.Register(runner);
            MountedAttackExecutionTests.Register(runner);
            OptionalPublicPropertyReaderTests.Register(runner);
            ReactiveBooleanValueReaderTests.Register(runner);
            StopEarlyCaptureBoundaryTests.Register(runner);
            PresentationOverlayEvidenceTests.Register(runner);
            ScopedDiagnosticAiLeaseTests.Register(runner);
            ExpectedAttackDispatchLedgerTests.Register(runner);
            ExactAppendOnlyArrayLeaseTests.Register(runner);
            MountedCombatDefensePolicyTests.Register(runner);
            MountedRangedMovementTests.Register(runner);
            MountedArcheryFeatContractTests.Register(runner);
            MountedShieldTests.Register(runner);
            FixtureHandCustodyTests.Register(runner);
            AttackCalculationSamplesTests.Register(runner);
            PlannedAttemptTests.Register(runner);
            MountedRiderFallTests.Register(runner);
            HorseCompanionLifeTransitionPolicyTests.Register(runner);
            HorseCompanionProgressionPolicyTests.Register(runner);
            HorseCompanionScenarioDeadlinePolicyTests.Register(runner);
            DiagnosticTurnTraversalPolicyTests.Register(runner);
            MountedAreaControlRuleTests.Register(runner);
            WeakObjectSerialsTests.Register(runner);
            GuardedFailureCleanupTests.Register(runner);
            Chunk7ReplaySubscriberContractTests.Register(runner);
            return runner.Complete();
        }

        private static void DiagnosticSettingsDefaultsAreSafe()
        {
            var settings = new DiagnosticSettings();
            TestRunner.Equal(true, settings.EnableUnsafeMovementExperiment, "Native mounted controls must default on.");
            TestRunner.Equal(false, settings.EnableUnifiedMountedTurn, "The retired unified-turn experiment must default off.");
            TestRunner.Equal(false, settings.EnablePairedCommandScheduler, "The unqualified paired-command scheduler must default off.");
            TestRunner.Equal(true, settings.EnablePairedActivation, "The supported transport preset must use paired activation by default.");
            TestRunner.Equal(true, settings.EnableMountedCharge, "Mounted Charge is an ordinary default.");
            TestRunner.Equal(false, settings.EnableDiagnosticOverlay, "The legacy diagnostic overlay must default hidden.");
            TestRunner.Equal(0.10d, settings.MaximumAnchorResidualWorldUnits, "Residual threshold changed.");
            TestRunner.Equal(null, settings.Validate(), "Default settings must validate.");
        }

        private static void RequestAcceptsNoSaveSmoke()
        {
            var request = ValidRequest();
            TestRunner.Equal(0, request.Validate().Count, "Valid no-save request was rejected.");
        }

        // Cavalier Sprint 01 bond: the lab-only private publication scenario is a schema-v1 no-save request only (the withdrawn held variant is refused).
        private static void RequestAdmitsCavalierPublicationOnlyNoSave()
        {
            foreach (var scenario in new[] { "cavalier-private-publication", "cavalier-outfit-photo", "cavalier-isolated-create" })
            {
                var request = ValidRequest();
                request.Scenario = scenario;
                TestRunner.Equal(0, request.Validate().Count, "The no-save " + scenario + " request was rejected.");
                request.SaveName = "KMC_AUTOMATION_WORKING";
                TestRunner.True(request.Validate().Count > 0, "The " + scenario + " request accepted a save name.");
                var saveBacked = ValidSaveBackedRequest();
                saveBacked.Scenario = scenario;
                TestRunner.True(saveBacked.Validate().Count > 0, "A save-backed " + scenario + " request was accepted.");
            }
            var unknown = ValidRequest();
            unknown.Scenario = "cavalier-private-publication-hold";
            TestRunner.True(unknown.Validate().Count > 0, "An unknown no-save scenario was accepted.");
        }

        private static void RequestAdmitsCavalierColdOnlyWithSource()
        {
            Func<CavalierColdSource> source = () => new CavalierColdSource { ProducerRunId = "cav-create-1", MainId = "main", OwnerId = "owner", PetId = "pet",
                Manual = new RuntimeSaveDescriptor { FileName = CavalierColdSource.ManualLeaf, InternalName = CavalierColdSource.ManualName, Sha256 = new string('a', 64), Length = 10,
                    GameId = Guid.NewGuid().ToString(), GameName = "Native Hero", Area = "0123456789abcdef0123456789abcdef" } };
            var cold = ValidRequest(); cold.Scenario = "cavalier-isolated-cold"; cold.CavalierCold = source();
            TestRunner.Equal(0, cold.Validate().Count, "The exact cold request was rejected.");
            var missing = ValidRequest(); missing.Scenario = "cavalier-isolated-cold";
            TestRunner.True(missing.Validate().Count > 0, "A cold request without its source was accepted.");
            var create = ValidRequest(); create.Scenario = "cavalier-isolated-create"; create.CavalierCold = source();
            TestRunner.True(create.Validate().Count > 0, "Another scenario carried a cold source.");
            foreach (Action<CavalierColdSource> corrupt in new Action<CavalierColdSource>[] {
                value => value.Manual.FileName = "Manual_2_KMC_CAV.zks", value => value.Manual.Sha256 = "short", value => value.Manual.GameId = Guid.Empty.ToString(),
                value => value.Manual.GameId = "kmc-isolated-campaign:x", value => value.PetId = value.OwnerId, value => value.ProducerRunId = "../x", value => value.Manual.Area = "bad" })
            {
                var bad = ValidRequest(); bad.Scenario = "cavalier-isolated-cold"; bad.CavalierCold = source(); corrupt(bad.CavalierCold);
                TestRunner.True(bad.Validate().Count > 0, "A corrupted cold source was accepted.");
            }
        }

        private static void RequestRejectsValuedSave()
        {
            var request = ValidRequest();
            request.SaveAccessAllowed = true;
            request.SaveName = "VALUED_CAMPAIGN";
            TestRunner.True(request.Validate().Count > 0, "Valued save was accepted.");
        }

        private static void RequestRejectsSaveNameInNoSaveMode()
        {
            var request = ValidRequest();
            request.SaveName = "KMC_AUTOMATION_WORKING";
            TestRunner.True(request.Validate().Count > 0, "No-save request accepted a save name.");
        }

        private static void RequestRequiresBuildIdentity()
        {
            var request = ValidRequest();
            request.DllSha256 = "bad";
            request.DllMvid = "bad";
            TestRunner.True(request.Validate().Count >= 2, "Invalid build identity was accepted.");
        }

        private static void ResultAcceptsCompletePass()
        {
            var result = ValidResult();
            TestRunner.Equal(0, result.Validate().Count, "Valid runtime result was rejected.");
        }

        private static void ResultRejectsNonTerminalStatus()
        {
            var result = ValidResult();
            result.Status = "IN PROGRESS";
            TestRunner.True(result.Validate().Count > 0, "Non-terminal result status was accepted.");
        }

        private static void RequestAcceptsExactSaveBackedFixture()
        {
            var request = ValidSaveBackedRequest();
            TestRunner.Equal(0, request.Validate().Count, "Valid save-backed fixture request was rejected.");
        }

        private static void F11NativeObserverRequestIsClosed()
        {
            var request = ValidSaveBackedRequest();
            request.EvidenceRoot = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kmc-f11-protocol", "runtime-evidence", request.RunId);
            var selected = new F11NativeAllocationSelection {
                Contract = F11NativeAllocationSelection.ContractId, BaseGameOnly = true,
                Path = F11NativeAllocationSelection.ExpectedPath(request.RunId, request.EvidenceRoot),
                Sha256 = F11NativeAllocationSelection.HelperSha256,
                LoadedMonoPath = F11NativeAllocationSelection.ExpectedMonoPath(),
                LoadedMonoSha256 = F11NativeAllocationSelection.MonoSha256
            };
            TestRunner.Equal(0, new System.Collections.Generic.List<string>(selected.Validate(request.RunId, request.EvidenceRoot)).Count,
                "Exact native observer descriptor was rejected.");
            request.F11AllocationProbe = selected;
            TestRunner.True(request.Validate().Count > 0, "Another scenario admitted native helper loading.");
            selected.Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "arbitrary.dll");
            TestRunner.True(new System.Collections.Generic.List<string>(selected.Validate(request.RunId, request.EvidenceRoot)).Count > 0,
                "Arbitrary native library path was admitted.");
            selected.Path = F11NativeAllocationSelection.ExpectedPath(request.RunId, request.EvidenceRoot);
            selected.Sha256 = Sha;
            TestRunner.True(new System.Collections.Generic.List<string>(selected.Validate(request.RunId, request.EvidenceRoot)).Count > 0,
                "A caller-supplied matching hash could replace the reviewed helper pin.");
        }

        private static void RequestRejectsMismatchedFixtureIdentity()
        {
            var request = ValidSaveBackedRequest();
            request.Fixture.Working.Area = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
            TestRunner.True(request.Validate().Count > 0, "Mismatched fixture campaign identity was accepted.");
        }

        private static void RequestAcceptsCombatCoreControlSuite()
        {
            var request = ValidSaveBackedRequest();
            request.Scenario = "combat-core-control-suite";
            TestRunner.Equal(0, request.Validate().Count, "Combat core control suite request was rejected.");
        }

        private static void RequestAcceptsHorseNativeAssetAudit()
        {
            var request = ValidSaveBackedRequest();
            request.Scenario = "horse-native-asset-audit";
            TestRunner.Equal(0, request.Validate().Count, "Horse native-asset audit request was rejected.");
        }

        private static void RequestAcceptsHorseCompanionBlueprintRegistration()
        {
            var request = ValidSaveBackedRequest();
            request.Scenario = "horse-companion-blueprint-registration";
            TestRunner.Equal(0, request.Validate().Count, "Horse companion blueprint registration request was rejected.");
        }

        private static void RequestAcceptsHorseCompanionUnmountedSuite()
        {
            var request = ValidSaveBackedRequest();
            request.Scenario = "horse-companion-unmounted-suite";
            TestRunner.Equal(0, request.Validate().Count, "Horse companion unmounted suite request was rejected.");
        }

        private static void RequestAcceptsHorseMountedAlphaSuite()
        {
            var request = ValidSaveBackedRequest();
            request.Scenario = "horse-mounted-alpha-suite";
            TestRunner.Equal(0, request.Validate().Count, "Horse mounted alpha suite request was rejected.");
        }

        private static void RequestAcceptsHorseNativeControlsUxSuite()
        {
            var request = ValidSaveBackedRequest();
            request.Scenario = "horse-native-controls-ux-suite";
            TestRunner.Equal(0, request.Validate().Count, "Horse native-controls UX suite request was rejected.");
        }

        private static void RequestAcceptsPhase3dHorseSuites()
        {
            foreach (var scenario in new[]
            {
                "phase3d-unified-combat-rt-suite",
                "phase3d-unified-combat-tb-suite",
                "phase3d-horse-presentation-suite",
                "phase3h-combat-loop-rt", "phase3h-combat-loop-tb"
            })
            {
                var request = ValidSaveBackedRequest();
                request.Scenario = scenario;
                TestRunner.Equal(0, request.Validate().Count, scenario + " request was rejected.");
            }
        }

        private static void RegistrationAuditAcceptsExactHorseParentScenarios()
        {
            foreach (var scenario in new[]
            {
                "horse-companion-blueprint-registration",
                "horse-companion-unmounted-suite",
                "horse-mounted-alpha-suite",
                "horse-native-controls-ux-suite",
                "phase3d-unified-combat-rt-suite",
                "phase3d-unified-combat-tb-suite",
                "phase3d-horse-presentation-suite"
            })
            {
                TestRunner.Equal(
                    true,
                    HorseCompanionRegistrationScenarioPolicy.SupportsScenario(scenario),
                    scenario + " was rejected by the registration prerequisite.");
            }

            TestRunner.Equal(
                false,
                HorseCompanionRegistrationScenarioPolicy.SupportsScenario("foreign-horse-scenario"),
                "The registration prerequisite accepted an unknown scenario.");
        }

        private static void RequestAcceptsHumanPlayCombatRows()
        {
            foreach (var scenario in new[]
            {
                "mounted-rider-melee-human-play-path-rt",
                "mounted-rider-melee-human-play-path-tb"
            })
            {
                var request = ValidSaveBackedRequest();
                request.Scenario = scenario;
                TestRunner.Equal(0, request.Validate().Count, scenario + " request was rejected.");
            }
        }

        private static void RequestRequiresQualificationSuiteIdentity()
        {
            var request = ValidSaveBackedRequest();
            request.QualificationSuite = null;
            TestRunner.True(request.Validate().Count > 0, "Missing qualification-suite identity was accepted.");

            request = ValidSaveBackedRequest();
            request.QualificationSuite.SuiteId = "bad suite";
            request.QualificationSuite.SnapshotSha256 = Sha.ToUpperInvariant();
            TestRunner.True(request.Validate().Count >= 2, "Malformed qualification-suite identity was accepted.");
        }

        private static void RequestAcceptsReadOnlyManualReview()
        {
            var request = ValidReadOnlyManualReviewRequest();
            TestRunner.Equal(0, request.Validate().Count, "Valid read-only manual review request was rejected.");
        }

        private static void RequestRejectsWritableManualReview()
        {
            var request = ValidSaveBackedRequest();
            request.Scenario = RuntimeRequest.ManualReviewScenario;
            TestRunner.True(request.Validate().Count > 0, "Manual review accepted Working write authorization.");
        }

        private static void RequestRejectsReadOnlyAutomatedScenario()
        {
            var request = ValidReadOnlyManualReviewRequest();
            request.Scenario = "presentation-suite";
            TestRunner.True(request.Validate().Count > 0, "Automated presentation suite accepted read-only authorization identity.");
        }

        private static void RequestRejectsNonWorkingAuthorization()
        {
            var request = ValidSaveBackedRequest();
            request.Fixture.WriteAuthorization.AllowedInternalName = "KMC_AUTOMATION_BASELINE";
            TestRunner.True(request.Validate().Count > 0, "Baseline write authorization was accepted.");
        }

        private static void ResultAcceptsRestoredSaveBackedPass()
        {
            var result = ValidSaveBackedResult();
            TestRunner.Equal(0, result.Validate().Count, "Valid restored save-backed result was rejected.");
        }

        private static void ResultRejectsIncompleteFixtureRestoration()
        {
            var result = ValidSaveBackedResult();
            result.WorkingRestored = false;
            TestRunner.True(result.Validate().Count > 0, "Incomplete Working restoration was accepted.");
        }

        private static void ResultRejectsInconsistentSubscenarioTotals()
        {
            var result = ValidSaveBackedResult();
            result.AssertionPassCount++;
            TestRunner.True(result.Validate().Count > 0, "Inconsistent subscenario totals were accepted.");
        }

        private static void ResultRequiresEvidenceManifestSha256()
        {
            var result = ValidSaveBackedResult();
            result.EvidenceManifestSha256 = null;
            TestRunner.True(result.Validate().Count > 0, "Missing evidence manifest SHA-256 was accepted.");

            result.EvidenceManifestSha256 = Sha.ToUpperInvariant();
            TestRunner.True(result.Validate().Count > 0, "Uppercase evidence manifest SHA-256 was accepted.");
        }

        private static RuntimeRequest ValidRequest()
        {
            return new RuntimeRequest
            {
                SchemaVersion = RuntimeRequest.CurrentSchemaVersion,
                RunId = "kmc-smoke-001",
                Scenario = "mod-load-smoke",
                Branch = "codex/mounted-combat-feasibility",
                Commit = "3801345720241eeab75f2944d91948f182ca26aa",
                ProductVersion = ProductVersion,
                DllSha256 = Sha,
                DllMvid = Mvid,
                EvidenceRoot = "runtime-evidence/kmc-smoke-001",
                TransactionToken = Sha,
                SaveAccessAllowed = false,
                SaveName = null
            };
        }

        private static RuntimeResult ValidResult()
        {
            return new RuntimeResult
            {
                SchemaVersion = RuntimeResult.CurrentSchemaVersion,
                RunId = "kmc-smoke-001",
                Scenario = "mod-load-smoke",
                Status = "PASS",
                Branch = "codex/mounted-combat-feasibility",
                Commit = "3801345720241eeab75f2944d91948f182ca26aa",
                ProductVersion = ProductVersion,
                DllSha256 = Sha,
                DllMvid = Mvid,
                TransactionToken = Sha,
                StartedAtUtc = "2026-08-13T16:00:00Z",
                CompletedAtUtc = "2026-08-13T16:00:01Z",
                ModsRestored = true,
                SaveProtectionPassed = true,
                GameResultSha256 = Sha,
                Errors = new string[0]
            };
        }

        private static RuntimeRequest ValidSaveBackedRequest()
        {
            return new RuntimeRequest
            {
                SchemaVersion = RuntimeRequest.SaveBackedSchemaVersion,
                RunId = "kmc-fixture-001",
                Scenario = "fixture-intake",
                Branch = "codex/mounted-combat-feasibility",
                Commit = "3801345720241eeab75f2944d91948f182ca26aa",
                ProductVersion = ProductVersion,
                DllSha256 = Sha,
                DllMvid = Mvid,
                EvidenceRoot = "runtime-evidence/kmc-fixture-001",
                TransactionToken = Sha,
                QualificationSuite = new RuntimeQualificationSuiteIdentity
                {
                    SuiteId = "suite-001",
                    SnapshotSha256 = Sha
                },
                Fixture = ValidFixture()
            };
        }

        private static RuntimeResult ValidSaveBackedResult()
        {
            return new RuntimeResult
            {
                SchemaVersion = RuntimeResult.SaveBackedSchemaVersion,
                RunId = "kmc-fixture-001",
                Scenario = "fixture-intake",
                Status = "PASS",
                Branch = "codex/mounted-combat-feasibility",
                Commit = "3801345720241eeab75f2944d91948f182ca26aa",
                ProductVersion = ProductVersion,
                DllSha256 = Sha,
                DllMvid = Mvid,
                TransactionToken = Sha,
                StartedAtUtc = "2026-08-13T16:00:00Z",
                CompletedAtUtc = "2026-08-13T16:00:01Z",
                ModsRestored = true,
                SaveProtectionPassed = true,
                GameResultSha256 = Sha,
                Errors = new string[0],
                Fixture = ValidFixture(),
                BaselineImmutable = true,
                WorkingRestored = true,
                SaveWriteAllowlistPassed = true,
                RestoredSaveInventoryDigest = Sha,
                SubscenarioTotal = 1,
                SubscenarioPassCount = 1,
                SubscenarioFailCount = 0,
                AssertionPassCount = 3,
                AssertionFailCount = 0,
                EvidenceManifestSha256 = Sha,
                SubscenarioResults = new[]
                {
                    new RuntimeSubscenarioResult
                    {
                        Name = "observe-mount-diagnostic-availability",
                        Status = "PASS",
                        AssertionPassCount = 3,
                        AssertionFailCount = 0,
                        Errors = new string[0]
                    }
                }
            };
        }

        private static RuntimeRequest ValidReadOnlyManualReviewRequest()
        {
            var request = ValidSaveBackedRequest();
            request.Scenario = RuntimeRequest.ManualReviewScenario;
            request.Fixture.WriteAuthorization.Mode = "read-only";
            request.Fixture.WriteAuthorization.AllowedInternalName = null;
            request.Fixture.WriteAuthorization.AllowedFileName = null;
            return request;
        }

        private static RuntimeFixtureIdentity ValidFixture()
        {
            return new RuntimeFixtureIdentity
            {
                Baseline = new RuntimeSaveDescriptor
                {
                    InternalName = "KMC_AUTOMATION_BASELINE",
                    FileName = "Manual_298_KMC_AUTOMATION_BASELINE.zks",
                    Sha256 = Sha,
                    Length = 686605,
                    LastWriteTimeUtcTicks = 638907120000000000L,
                    GameId = Mvid,
                    GameName = "KMC Fixture",
                    Area = "0123456789abcdef0123456789abcdef"
                },
                Working = new RuntimeSaveDescriptor
                {
                    InternalName = "KMC_AUTOMATION_WORKING",
                    FileName = "Manual_299_KMC_AUTOMATION_WORKING.zks",
                    Sha256 = "abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789",
                    Length = 684085,
                    LastWriteTimeUtcTicks = 638907120010000000L,
                    GameId = Mvid,
                    GameName = "KMC Fixture",
                    Area = "0123456789abcdef0123456789abcdef"
                },
                WriteAuthorization = new RuntimeSaveWriteAuthorization
                {
                    Mode = "working-only",
                    AllowedInternalName = "KMC_AUTOMATION_WORKING",
                    AllowedFileName = "Manual_299_KMC_AUTOMATION_WORKING.zks",
                    BaselineImmutable = true
                }
            };
        }
    }
}
