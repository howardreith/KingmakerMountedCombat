# Older test scripts that stopped before their checks (KI12A)

Offline, on DATA, 31 December 2026. No game was started and no recording was made up. Base: released main `c24da019` (0.3.9).
242 of the repository's 624 test scripts were run on it once, with 120 seconds each: those that compile code
or load the mod by a search of their text, without those that can reach a game or the installed mods and a few long ones. The scripts of T06, T07 and T09 and the others named in
the plan were run apart from these.

| Result on main | Scripts | What it means |
|---|---|---|
| Ends with 0 | 197 | Nothing to do, except the bootstrap reader below, which passed while asking for a list one option too short |
| Over 120 seconds | 6 | Five are only slow and pass with more time; `Test-PinnedLoaderMsBuild.ps1` failed at the end |
| Ends with 1 | 39 | 16 stale, 8 without their recording, 13 asked without arguments, 2 because of the machine at that moment |

## What was wrong

**Stale stand-ins.** Most of these scripts compile one piece of the mod against stand-ins for everything around it. The mod gained members, and the stand-ins did not. The scripts
stopped at a compile error, before any check. The stand-ins now follow the mod, and where it was possible the mod's own member is compiled in place of a copy.

**An undefined variable (T06).** The repeated-world script used a count that only the reader sets. It now takes the reader's own lines for it and stops if one is missing.

**A compile error taken for a result.** `Test-CityAreaAdapterBaseline.ps1` only compared the compile errors of two versions of the area-restore harness. It is removed. The harness
itself compiles and runs again, and the city, toolbar and prone script calls it.

**Thirteen or fourteen.** The reader of the base-only bootstrap runs asked for thirteen companion options. The mod registers the Horse and the Riding Dog beside the game's twelve.
The reader now asks for these fourteen by identity.

**A long path.** `Test-PinnedLoaderMsBuild.ps1` failed in a deep folder with "Filename too long". Its own temporary clone now allows long paths.

**One fault in the mod's test-run code.** Three checks of the assisted runs, once they ran, showed that a save-backed request with a Cavalier or Bear and Boar selection was not refused.
The guard that keeps a list of allowed fields did not know these three and passed over them. `ValidateSaveBackedRequest` refuses them now. Players never reach this code.

**Two lines the readers gained.** The request reader loads two more files, and the two counts of expected loads and writes read a new value. Sixteen scripts take these pieces out of
the readers and run them alone; they stopped or failed there. They now take the new lines along. Fifteen of them were not among the 242: a collection script runs them, and it stopped at the first.

**Another checkout.** `Test-Chunk7CurrentRemovalArchive.ps1` compiled the source of the lab's main checkout, not the one beside it. It now uses its own.

**Lists that ended too early.** `Test-ParentHandoffIdleParty.ps1` knew none of the test scenarios that came after it. Each of these captures the idle party itself, so each needs the
handoff; they are now named. Three more compared with words or limits that had been changed on purpose since.

## Before and after

`Test-RepairedHarnesses.ps1` now runs 51 scripts, the settlement and recovery test of K07 among them, whose checks it prints one by one. For each it asks for that script's own closing line with its full number of checks and no failure; an exit code alone is not enough.
It first tries its own rules on 26 made-up closing lines: an empty output, a shorter count, a failure behind exit code 0 and a missing recording behind exit code 0 are all refused.
The loader script may report more or fewer checks, because that depends on which loaders a machine has; its 17 checks that need none are the least it must make.
Scripts that use the built mod get the configuration that was chosen: with `-Configuration Debug` and no Debug build, those that read it fail and name `bin\Debug`; with the build they pass.

| | Pass | Fail | No recording |
|---|---|---|---|
| This branch | 49 | 0 | 2 |

On released main, the first version of the list (29 scripts) ended with 3 passes and 26 others. These 26 were not one kind: 23 stopped before their last check, most of them at a compile
error; `Test-Chunk7NativeBootstrapEvidence.ps1` ended well with 132 checks, asking for a list one option too short; it has 135 now, three more wrong lists among them; and the two that need a recording stopped with
an error in place of saying so. The three that passed are the scripts of T04, T05 and T08: `Test-ChargeOwnershipContracts.ps1`, `Test-Chunk7SixPairNativeOwnership.ps1`,
`Test-Chunk7SixPairArchiveAdapter.ps1`. They are kept in the list so that they stay repaired.

| Issue | Script | Checks that now run | Wrong case it refuses |
|---|---|---|---|
| T06 | `Test-Chunk7RepeatedWorldProtocol.ps1` | 12 | A reader without the line that sets the count |
| T07 | `Test-Chunk7AreaRestorePreflightAdapter.ps1` | 15 | Four wrong versions of the restore method |
| Owned-area autosave | `Test-Chunk7OwnedAreaAutosaveBoundary.ps1` | 46 | A foreign slot, a foreign seed, a slot that was never saved, a staged copy without an overwrite or at the wrong place |
| Save request parameters | `Test-Chunk7SaveBoundaryProtocol.ps1` | 2 | - |
| Observation lifetime | `Test-Chunk7ObservationLifetime.ps1` | 76 | - |
| Bootstrap list | `Test-Chunk7NativeBootstrapEvidence.ps1` | 135 | A second Horse in place of a native option; a foreign or reordered entry |
| Attack policies | `Test-OrdinaryAttackControls.ps1` | 42 | - |

## Recordings that are not here

These end with exit code 2 and the words `MISSING INPUT`. They never count as a pass.

- **T09**, `Test-Finalize2UpgradeReaders.ps1`: 92 checks pass, then the last section asks for the run `20261105-finalize-f2-r05`. It is not on this machine.
- `Test-Chunk6aEligibilityEvidence.ps1` asks for five recorded runs, `c6a-envelope-a-obstruction` among them. They are absent too. This is a separate gap from T09.

## The older count of 62 (the survey of 0.3.8)

This is another list than the 242 scripts above: [the survey of 0.3.8](../lower-overhead/INDEX.md) ran 339 scripts on the branch of that
release, chosen differently, and those that failed there once more on 0.3.6. Its names and logs were found again on this PC, in the folder of that work. 65 failed at first; three were only too slow for the limit and passed later (`CavalierPublic`, `CavalierVerdict`, `MmrTbApproachFocused`). The other 62 by name, `Test-` and `Chunk7`
left out. Each was run once on this branch, and again after a repair.

**Run to their end and pass now: 31.**
- Stand-ins behind the mod, repaired here: `RepeatedWorldProtocol`, `AreaRestorePreflightAdapter`, `OwnedAreaAutosaveBoundary`, `ObservationLifetime` (the one with one more error at that time),
  `PersistenceProtocol`, `SaveBoundaryProtocol`, `PersistenceCleanupAdapter`, `NativeMoveCallback`, `SmallProtocol`, `SixPairFailureExit`, `ArchivePostLoadIdentity`, `HostTerminalBoundary`, `MatchedPool`,
  `OwnerSeedCheckpointPreparation`, `RepeatedWorldAdapter`, `ProgressionObservers`, `WorldCleanupAdapter`, `AssistedColdAuthority`, `AssistedColdProtocol`, `AssistedFixtureAuthority`,
  `AssistedAcquisitionConnection`, `RuntimeStartupTrace`, `UmmLoaderContractChecks`, `WorkingLoadObservation`.
- Expectations behind the mod, repaired here: `ParentHandoffIdleParty`, `SixPairPersistenceWiring`, `OwnedPairsWiring`, `OwnedPairsEvidence` (1481 checks, six minutes, so not in the list above), `CurrentRemovalArchive`.
- Repaired in 0.3.9 already: `VisualCapture`.
- A caller: `CityToolbarProneFocused` failed because its child `CityAreaAdapterBaseline` did. Its eight children of today pass.

**Removed: 1.** `CityAreaAdapterBaseline` only compared compile errors.

**Ask for a recorded run that is not on this machine: 20.** `Chunk6aEligibilityEvidence`, `Chunk6aImmutableReplay`, `Chunk6aOwnershipEvidence`, `FullTbDismountTurn`, `NativeGroundEnvelope`, `NativeGroundResources`,
`Finalize2ConsumerEnumeration`, `Finalize2UpgradeReaders`, `Finalize4DungeonReloadDeclaration`, `FinalizeF1Finish`, `FinalizeF1RequestBranch`, `FinalizeF2RequestBranch`, `FinalizeF3RequestBranch`,
`StockMammothFixtureWiring`, `CapitalArrivalEvidence` (162 checks pass, 3 lack their run), `NormalPlayerControl`, `OwnedPairsDto`, `SixPairExitReader`, `SixPairFixture`,
`SixPairMountedPersistence`.

**Asks for a frozen build that is not on this machine: 1.** `RegisteredDisableContracts` needs no recording. It reads the package manifest of `0.1.0-chunk7b-preview.43`
(`…-c7b-world43-diagnostic.zip.manifest.json`) and accepts only the DLL of that package, by its SHA-256, in `bin/Release`. Neither the manifest nor that DLL is here, so what it would say cannot be seen.

**Ask for a helper script of an earlier lab that is not on this machine: 2.** `FinalizeF1EvidencePublication`, `Phase3fContracts`.

**Called without what they need: 6.** `AssemblyContracts` wants its target; with `-Target Kingmaker` it passes, as in Candidate. `WorkingActorGraphPartial`, `WorkingActorGraphStructure`, `OwnerSeedAreaConnection`,
`RegisteredDisableAdapter` and `SmallFixtureInstalledProbe` get their folder or file from other scripts.

**A caller of 189 others: 1.** `NativeDiagnostics` stops at its first child that fails. That was `AssistedColdAuthority`, and behind it
`AssistedColdWiring`. Both are repaired, and so are 14 more of its children; each was run by itself. The number is that of the
different scripts its source names; the whole collection is no check for an ordinary change, and it was not run to its end.

So the 62 were 60 scripts of their own and two callers that failed because of others. Of the 60, 31 had a fault of their own, all repaired or removed; the other 29 lack a recording, a frozen build, a helper or an argument.

## Failures that are not faults, in the newer list

- **Asked without their arguments** (13): `WorkingActorGraphPartial`, `WorkingActorGraphStructure`, `AssistedColdInventorySource`, `AssistedOutputComposition`,
  `LoadRefusalArtifact`, `LoadRefusalCopies`, `LoadRefusalFinalRoot`, `LoadRefusalRequestWire`, `OwnedSchema2Input`, `OwnerSeedAreaConnection`, `RegisteredDisableAdapter`,
  `SmallFixtureInstalledProbe`, `CurrentRemovalEvidence`. Other scripts call them with the arguments they need.
- **The machine at that moment** (2): `PatchOrder` needs a build made just before it; `PersistenceValidationFixtures` refuses to run beside an open Kingmaker.

## A remote desktop during the settlement of a run (K07)

Windows changes the game's screen settings when a remote desktop connects or leaves. The settlement of a guarded run then refuses to finish, as it should. It said only that settings
differed. It now names the changed settings, and it mentions the remote desktop only when nothing but screen settings changed, each in its own kind of value. It says that this check wrote nothing; whether a
lock is held it leaves to its caller, because the same check also runs before a recovery, when there is none.

`Test-CavalierDisplay.ps1` plays the whole way with throwaway files. The refused settlement leaves the changed values and the lock as they are. The run's transaction is then completed and
its lock released, as the recovery script does it. The recovery of the settings takes a lock of its own and accepts only a review bound to this run, its snapshot and exactly the values found:
another run, another snapshot, another token and values that changed after the review are refused. Its preview changes nothing. Then every value returns with its kind, *Use Native* among them, the
lock is gone, and a second recovery is refused. In a real case that review is a pin for the one run, written and read at that time and never pushed; the repository's own list of reviewed runs is unchanged.
No session was disconnected for this and no lock was passed over.
