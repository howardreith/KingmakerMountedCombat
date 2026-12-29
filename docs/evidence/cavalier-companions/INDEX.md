# The Cavalier's eleven companions: checks of the review candidate

Draft #169, on main at 0.3.5 (`a40cc0e5`). In no release. The mod's code and the package are those of `e0869929fdf4997ae5c0c37627eae3bf3c0907fc`; later commits change test readers and documents only, and rebuild the same DLL byte for byte.
What the choice is and each animal's limits: [CAVALIER-MOUNT-INVENTORY.md](../../CAVALIER-MOUNT-INVENTORY.md). Budget and logs: `cavalier-companions-20261228`.

## Offline, on DATA

- **Unmodified main (`5b284589`, 0.3.4) first:** 94 of 94 jobs passed. No failure below existed before.
- **Independent review** (Codex, read-only): four rounds. Two refused the change, two accepted it with findings. All findings were corrected but three: two that no player can reach, and the limit after retraining (see [known issues](../../CURRENT-KNOWN-ISSUES.md)).
  The corrections after the last round touch test readers and texts only and were not reviewed again.
- **Candidate** on `e0869929`: 14 of 14 steps.
- **All other suites of the usual selection** on `e0869929`: 105 jobs. 103 passed together; `Test-CavalierDisplay.ps1` and `Test-CavalierProfileRecoveryEntry.ps1` refuse to start while a Kingmaker is open, and passed on the same commit while none was.
- **The plan suite again** after the last reader correction (`4993baca`): 1115 cases, each run once, none failed.
- **Package:** `Package.ps1`, then `Validate-Package.ps1`: 13 of 13.

## Games on OLD LAPTOP

The laptop builds its own DLL of the commit named. The packaged file itself was not started in a game. "Alone" is Mounted Combat by itself; "all mods" is the laptop's installation, with Call of the Wild. After every game the laptop's mods, saves and settings were restored and checked.

| Run | Commit | Mods | What it showed |
|---|---|---|---|
| 52437460617 | `e0869929` | all mods | Dog: refused as a mount at rank 3, ridden by a Small rider at 4. Riding Dog: ridden from level 1. Pass |
| 52441266592 | `e0869929` | alone | Elk: saved while ridden, loaded in a fresh process, taken to another area, mounted again; same animal, rank 7, Large. Pass |
| 52441745953 | `4bf99e09` | all mods | *Continue*: a Ranger's Wolf stays the same animal and grows on with the first Cavalier level. Pass |
| 52443262734 | `4bf99e09` | alone | *Continue*, the same case. Pass |
| 52445580339 | `4bf99e09` | alone | Smilodon, Medium rider: refused at rank 6 with the reason and no action spent; Large at 7, ridden, charge and attack. Pass |
| 52447424442 | `4bf99e09` | alone | Order of the Paw, halfling Gendarme: Wolf with the order's Challenge and Trip bonuses; Riding Dog mounted, left and mounted again. Pass |
| 52459975299 | `4bf99e09` | all mods | Smilodon, the same case. Pass on the laptop; `kmtest` says `unknown` (see below) |

For the last run `kmtest` has no verdict: GitHub's storage for test files was full, so the evidence was not uploaded. The laptop's own result is `pass`, with the restoration verified. Its files were copied from the laptop by hand; the game result has the SHA-256 that the runner recorded (`503315689f5d…`). The run was not repeated.

Earlier builds of the branch passed too: Smilodon alone (52409738401, 52426813981) and with all mods (52424531623), Paw (52410585688, 52422587079), dogs (52413058681), Elk (52420764611).

### Failed on the way

| Run | What failed | Cause and correction |
|---|---|---|
| 52407954265, 52408007919 | the build, before any game | a parameter was named after another mod, which the source check forbids; renamed |
| 52416805343 (Continue, all mods) | reader: the Wolf stayed at level 1 | beside Call of the Wild the player takes a companion's levels; the plan never did. It does now, and the reader asks for exact levels |
| 52435885845 (Continue, all mods) | reader: a unit that should not have the Mount control | it was the right rider: the check did not know a Ranger who continues his companion as a Cavalier. It judges exactly that case now |

No failure was traced to the mod itself. Offline, two suites without an engine failed on a new question to the game's windows and answer it themselves now; two Candidate runs on DATA were refused or spoiled by another session's game and repeated in an agreed window.

## Not shown in the game

- The list and its texts on the screen: the lab's window for a first-level hire stays blank. The offered lists were read from the game's own level-up.
- Bear, Boar, Mammoth, Leopard and Monitor Lizard as a Cavalier's own choice (Bear, Boar and Mammoth were taken in a preview only). Riding them is shown for other owners in [COMPANION-MOUNTS.md](../../COMPANION-MOUNTS.md).
- Riding in turn-based combat on a newly chosen animal, and a companion retrained while waiting outside the party.
- A save by an earlier version: the plans that run alone start from a Cavalier with a Horse saved by a build of 20 December 2026; it loads and its Horse is checked. That pair was not ridden, and no older save of the Order of the Paw was available.
- The packaged file, and the mod together with the Tabletop Rules Expansion.

## KingmakerMountedCombat-0.3.5-cavalier-companions-e0869929-diagnostic.zip

- ZIP SHA-256 `9695f0f74a0876928797dd1e06e5fc945ae35daffcfc28c830c1f3e9424d5d68`
- DLL SHA-256 `4dff68ead2d3c5242198365887e6c3f25518beb3ecb66105906533861082b3e6`
- Original manifest SHA-256 `1d15e421dbad6b183cdf028c59d23c666ea7e6f558f861d881552551a1057c54`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
