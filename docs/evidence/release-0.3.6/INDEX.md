# 0.3.6 release checks

The release source for `v0.3.6` is `b818dca5fabc4a7740f06a291200c8e069c2ad1a`: 0.3.5 (`ea05e77a`) and its record, [one service for everything a mounted rider does to the world](../../MOUNTED-INTERACTIONS.md) (#161), [the refusal once the mount's step is spent](../../SPENT-STEP.md) (#168),
and the version and documents. The assembly version stays at 0.1.0.0 and the save format at schema 4. Not part of it: resized riders (#164), the Cavalier's further companions (#169).

The owner ordered it on 28 December 2026: "Approved for merge and release of the next version", and for #168: "If convenient please includde the movement bug fix in your release".

Budget and logs: `release-0.3.6`.

## Reviews

- **#161:** fifteen read-only Codex reviews and two outside reviews; the last outside review approved the code at `eafc038b`. The merge into main (`47b9c7ff`) has exactly that tree. The outside review recommended a short game of the owner with a door, a chest and a trap first. The owner had that recommendation when ordering the release; no result of such a game is known here.
- **#168:** two read-only Codex reviews; the last correction was not reviewed again. The two changes meet in `PairedActivationLifecycle.cs`, `Test-MountedAlpha2AttackPathHarness.ps1` and its template; the combination was checked by the suites below and not reviewed by itself.

## Offline, on DATA, all on the DLL of the package

- **Candidate** on the release source: 13 of 13 steps in 7.2 minutes. Two attempts came before. The first stopped at the gate's own limit of 30 minutes, because several sessions' suites loaded the PC; the nine steps it reached had passed, among them the mounted attack path, which the final selection therefore left to the list below. The second refused to begin because a game was running.
- **Interaction suite:** 827 passed, 0 failed (548 mounted, 279 on foot as the measure; the 38 restart scenarios are among them).
- **Plan suite** in six parts: 1,125 cases, each run once; 5,807 different checks, none failed; name by name the same as in an unsplit run of #161. (An unsplit run prints 5,846 passes, 5,666 of plans and 180 of the engine probe; 39 repeat a name.) **Crowded attack plans:** 4,312 passed, 0 failed, in a run without a time limit; a first run was cut off by the limit of 30 minutes that the batch sets, with 3,550 passes and no failure until then.
- **116 further scripts:** the usual release selection and the scripts that read the changed code. 113 passed. `Test-CavalierDisplay.ps1` and `Test-CavalierProfileRecoveryEntry.ps1` ran while no Kingmaker was open. `Test-MountedArcheryPlan.ps1` passed all its 101 checks but came back with an error code from the way the batch called it; run by itself it ended cleanly.
- **Package:** `Package.ps1 -ArtifactQualifier release` on the clean release source, then `Validate-Package.ps1`: 13 of 13. Its DLL is, byte for byte, the DLL of Candidate and of the suites.

### Three scripts that fail, as in 0.3.5

They are not in the usual release selection. All three were run again on 0.3.5 (`a40cc0e5`, released DLL) and fail there in the same way; none of them shows a fault of the mod.

| Script | First failure | Meaning |
|---|---|---|
| `Test-Chunk6aEligibilityEvidence.ps1` | `phase3d-horse-scenario-evidence.json` of the run `c6a-envelope-a-obstruction` is missing | an archived game record is not on this PC; no assertion was reached |
| `Test-CityToolbarProneFocused.ps1` | one of its eight children, `Test-CityAreaAdapterBaseline.ps1`: 77 compile errors against 63 on its old base, 22 of them new | a test facade that never compiled falls further behind the mod; the child compiles only. The 22 are the same, line by line, on 0.3.5. The other seven children pass |
| `Test-WorldOwnershipContracts.ps1` | `MissingFieldException: pairSaveReady`, after seven passes | the probe looks for a member that has had another shape since the 0.2.15 work |

## Games on OLD LAPTOP

The laptop builds its own DLL of the release source (SHA-256 `b9a7c16964fe…`). The packaged file itself was not started in a game: the installed game on DATA holds the owner's own playthrough.

| Run | Plan | Result | What the run shows |
|---|---|---|---|
| 52452283170 | `turnwalk-controls` | PASS | Riding in turns. After the mount's last step a further order to ride is refused in its own words; in the next turn the pair rides again. This is the game that failed for 0.3.5 |
| 52452343777 | `world-use` | PASS | A real loot bag: on foot, then mounted from out of reach, in reach and during a ride, and called off by a ride, by Hold and by Stop |
| 52453850977 | `charge-use` | PASS | A bag clicked during a mounted charge waits; the charge ends in both strikes and is paid once; then the horse goes back and the rider uses the bag once |
| 52455978725 | `restart-tb` | PASS | A scene ends the fight and the next one starts at once; the rider strikes from the saddle in the shared turn |

After each game the laptop's mods, saves and settings were restored and checked.

## Not run in the game

- Doors, chests, traps, skill checks, people and corpses from the saddle, and any object with the six mounts of 0.3.4. In the game only a loot bag was used.
- A distant door with the mount sent elsewhere: neither PC has the save it needs.
- A Mounted Charge ordered while a use is waiting, and Stop or Hold after clicking an object during a charge.
- The corrected case of #168: it needs a rounding remnant, which a game cannot be made to show.
- The packaged file, and the mod together with the Tabletop Rules Expansion.

## KingmakerMountedCombat-0.3.6-release-diagnostic.zip

- ZIP SHA-256 `546a88d4240e603efe6bcd211eba2237fdd1983918d2bff4cda01b67470d5726`
- DLL SHA-256 `bbf72e7097b6da15efea35a93fadd01b9cc74eba443a4d94f297d8c9dc403148`
- DLL MVID `43003765-1454-41ad-b25b-5bcdef6d2ec3`
- Original manifest SHA-256 `903cb6d420f0c4e392e36e73d4cce8fd2d1d3febdad018b81f8c39c01ee47f9b`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
