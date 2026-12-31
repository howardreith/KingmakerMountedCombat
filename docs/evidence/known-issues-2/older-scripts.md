# Older test scripts that stopped before their checks (KI12A)

Offline, on DATA, 31 December 2026. No game was started and no recording was made up. Base: released main `c24da019` (0.3.8).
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

## Before and after

`Test-RepairedHarnesses.ps1` runs 29 scripts and holds each to its exact count of checks, so a script that stops early cannot pass.

| | Pass | Fail | No recording |
|---|---|---|---|
| Released main | 3 | 26 | 0 |
| This branch | 27 | 0 | 2 |

The three that pass on both are the scripts of T04, T05 and T08: `Test-ChargeOwnershipContracts.ps1`, `Test-Chunk7SixPairNativeOwnership.ps1`,
`Test-Chunk7SixPairArchiveAdapter.ps1`. They are kept in the list so that they stay repaired.

| Issue | Script | Checks that now run | Wrong case it refuses |
|---|---|---|---|
| T06 | `Test-Chunk7RepeatedWorldProtocol.ps1` | 12 | A reader without the line that sets the count |
| T07 | `Test-Chunk7AreaRestorePreflightAdapter.ps1` | 15 | Four wrong versions of the restore method |
| Owned-area autosave | `Test-Chunk7SaveBoundaryProtocol.ps1` | 2 | - |
| Observation lifetime | `Test-Chunk7ObservationLifetime.ps1` | 76 | - |
| Bootstrap list | `Test-Chunk7NativeBootstrapEvidence.ps1` | 135 | A second Horse in place of a native option; a foreign or reordered entry |
| Attack policies | `Test-OrdinaryAttackControls.ps1` | 42 | - |

## Recordings that are not here

These end with exit code 2 and the words `MISSING INPUT`. They never count as a pass.

- **T09**, `Test-Finalize2UpgradeReaders.ps1`: 92 checks pass, then the last section asks for the run `20261105-finalize-f2-r05`. It is not on this machine.
- `Test-Chunk6aEligibilityEvidence.ps1` asks for five recorded runs, `c6a-envelope-a-obstruction` among them. They are absent too. This is a separate gap from T09.

Eight more want recordings or paths that this machine no longer has. They are unchanged: `StockMammothFixtureWiring`, `Finalize2ConsumerEnumeration`,
`Finalize4DungeonReloadDeclaration`, `FinalizeF1Finish`, `OwnedPairsDto`, `CurrentRemovalArchive`, `SixPairFixture` and `CapitalArrivalEvidence` (162 checks pass, 3 lack their run).

## Failures that are not faults

- **Asked without their arguments** (13): `WorkingActorGraphPartial`, `WorkingActorGraphStructure`, `AssistedColdInventorySource`, `AssistedOutputComposition`,
  `LoadRefusalArtifact`, `LoadRefusalCopies`, `LoadRefusalFinalRoot`, `LoadRefusalRequestWire`, `OwnedSchema2Input`, `OwnerSeedAreaConnection`, `RegisteredDisableAdapter`,
  `SmallFixtureInstalledProbe`, `CurrentRemovalEvidence`. Other scripts call them with the arguments they need.
- **The machine at that moment** (2): `PatchOrder` needs a build made just before it; `PersistenceValidationFixtures` refuses to run beside an open Kingmaker.
- The older count of 62 (0.3.6) is no list of 62 faults: it also held scripts asked without their arguments and scripts whose recording is gone.

## A remote desktop during the settlement of a run (K07)

Windows changes the game's screen settings when a remote desktop connects or leaves. The settlement of a guarded run then refuses to finish, as it should. It said only that settings
differed. It now names the changed settings, and it mentions the remote desktop only when nothing but screen settings changed. `Test-CavalierDisplay.ps1` plays this with throwaway
files: the refusal writes nothing, keeps the lock, and the reviewed repair succeeds afterwards. No session was disconnected for this and no lock was passed over.
