# The Cavalier's eleven companions: checks of the review candidate

Draft #169, on main at 0.3.5 (`a40cc0e5`). In no release. The mod's code and the package are those of `e0869929fdf4997ae5c0c37627eae3bf3c0907fc`; later commits change test readers and documents only, and rebuild the same DLL byte for byte.
What the choice is and each animal's limits: [CAVALIER-MOUNT-INVENTORY.md](../../CAVALIER-MOUNT-INVENTORY.md). Budget and logs: `cavalier-companions-20261228`.

## Offline, on DATA

- **Unmodified main (`5b284589`, 0.3.4) first:** 94 of 94 jobs passed. No failure below existed before.
- **Independent review** (Codex, read-only): four rounds. Two refused the change, two accepted it with findings. All findings were corrected but three: two that no player can reach, and the limit after retraining (see [known issues](../../CURRENT-KNOWN-ISSUES.md)).
  The corrections after the last round touch test readers and texts only and were not reviewed again.
- **The two findings without a way for a player to reach them:**
  - *Round 1, finding 3:* retraining a character whose saved companion source points to **another** character's pet. The game's own retraining removes that pet, before this mod is asked. No way into that already broken state is known; the code is the
    game's and older than this change.
  - *Round 1, finding 5:* a library of game data rebuilt inside a running game would keep the old rank, the Ranger's old list and Call of the Wild's filter. The game never replaces its library while it runs. 0.3.4 has the same limit.
  - The reviewer in round 2: "I found no concrete player route contradicting the decisions on findings 3 and 5."
- **Candidate** on `e0869929`: 14 of 14 steps.
- **All other suites of the usual selection** on `e0869929`: 105 jobs. 103 passed together; `Test-CavalierDisplay.ps1` and `Test-CavalierProfileRecoveryEntry.ps1` refuse to start while a Kingmaker is open, and passed on the same commit while none was.
- **The plan suite again** after the last reader correction (`4993baca`): 1115 cases, each run once, none failed.
- **Package:** `Package.ps1`, then `Validate-Package.ps1`: 13 of 13.

## Games on OLD LAPTOP

**Six recorded passes, and one official `unknown` whose local record is a pass.** The laptop builds its own DLL of the commit named: `65fa9faae367…`, the same file for both commits. The packaged file itself was not started in a game. After every game
the laptop's mods, saves and settings were restored and checked.

| Job | Run | Commit | Mods | What it showed | Verdict |
|---|---|---|---|---|---|
| 52437460617 | `cav07-plan-chosen-dogs-03` | `e0869929` | all | Dog: refused as a mount at rank 3, ridden by a Small rider at 4. Riding Dog: ridden from level 1 | pass |
| 52441266592 | `cav08-plan-bearboar-elk-savechosen-03` saves, `cav08-bearboar-cold-elk-savechosen-03` loads | `e0869929` | alone | Elk: saved while ridden, loaded in a fresh process, taken to another area, mounted again; same animal, rank 7, Large | pass, both runs |
| 52441745953 | `cav07-plan-chosen-continue-03` | `4bf99e09` | all | *Continue*: a Ranger's Wolf stays the same animal and grows on with the first Cavalier level | pass |
| 52443262734 | `cav08-plan-chosen-continue-03` | `4bf99e09` | alone | *Continue*, the same case | pass |
| 52445580339 | `cav08-plan-chosen-smilodon-03` | `4bf99e09` | alone | Smilodon, Medium rider: refused at rank 6 with the reason and no action spent; Large at 7, mounted, two rides, one ordinary attack from the saddle, dismounted | pass |
| 52447424442 | `cav08-plan-chosen-paw-03` | `4bf99e09` | alone | Order of the Paw, halfling Gendarme: Wolf with the order's Challenge and Trip bonuses; Riding Dog mounted, left and mounted again | pass |
| 52459975299 | `cav07-plan-chosen-smilodon-03` | `4bf99e09` | all | Smilodon, the same case | **`unknown`**; local record: pass |

**Correction of 29 December.** An earlier version of this page, and of the pull request, said that the Smilodon games showed a *charge*. They did not: the plan has the animal's own attack beforehand, then two rides and an ordinary attack from the saddle.
No charge was run on a newly chosen animal.

**The mods, as each game listed them itself** (`runtime-loader-inventory.json` of the run):

- *alone*: `KingmakerMountedCombat` and nothing else.
- *all*: `KingmakerMountedCombat` with BagOfTricks 1.16.4, CallOfTheWild 1.14.4c-2.1, CheatMenu 1.2.3, CraftMagicItems 2.1.0, KingmakerBuffPlanner 0.0.16, KingmakerDiceRoller 0.1.2, KingmakerGunslinger 0.0.117 (the Tabletop Rules Expansion),
  KingmakerLastAzlantiPreserver 0.1.0, RacesUnleashed 1.0.11, TweakOrTreat 1.1.0 and ZFavoredClass 1.3.1, all active. The list is the game's; the versions were read from the laptop's mod folders on 29 December.

### Job 52459975299

GitHub's storage for test files was full, so nothing could be uploaded and `kmtest` has no verdict. That stays the official status, and the run was not repeated. The files were copied from the laptop by hand; they are counted here as local evidence only.

| | |
|---|---|
| Runner | HOWARD-LAPTOP; `summary.json`: `pass`, "all 1 steps passed" |
| Source | `4bf99e096d880aff0d7fa294a7451074ee809917`, 0.3.5; DLL `65fa9faae367f808b5814a69b0a74b6efe8adb27f2926cf4cc946b461c0fc6bb`, MVID `ebbb9985-40b1-40f6-82ad-3bbc20924c10` |
| Game | 2.1.7b, `Assembly-CSharp` MVID `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`, Unity Mod Manager 0.33.3.0 |
| Game result | SHA-256 `503315689f5d5c0048ee03eaa30351f39e36be7ee8bb63c96fa3d9c457cbf6f2`; the runner recorded the same |
| Runner's result | SHA-256 `b41dc07b38f14fdf2fced7895178e244e5c5ecf4dd3daaf7ae6f8f7e9d12014f` |
| Restoration | verified: mods put back, saves untouched; the installed mods have the same checksum before and after |
| Read again from the copy | passes with the reader of its own commit, and with the stricter one below |

### Read again on 29 December, afterwards

These are readings of old evidence, not new games. Each was read in a tree of the commit that made it, with that commit's reader, and then with the new rule for the price of an attack: one standard action, paid once, by the rider, for the attack
that was ordered. On copies, a free attack, a missing or zero payment, a second charge and a payment given back were each refused.

| Job | Mods | Commit | Reader of its time | New rule | Paid by the rider |
|---|---|---|---|---|---|
| 52424531623 | all | `2e34562c` | pass | pass | one standard action |
| 52426813981 | alone | `2e34562c` | pass | pass | one standard action |
| 52445580339 | alone | `4bf99e09` | pass | pass | one standard action |
| 52459975299 | all | `4bf99e09` | pass | pass | one standard action |

The two *Continue* games cannot be read again that way: their records do not say whose pet the Wolf is. The new reader refuses them, and the games have to be run again with an observer that records it.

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
- The packaged file, and the mod beside a newer Tabletop Rules Expansion than the laptop's 0.0.117.

## KingmakerMountedCombat-0.3.5-cavalier-companions-e0869929-diagnostic.zip

- ZIP SHA-256 `9695f0f74a0876928797dd1e06e5fc945ae35daffcfc28c830c1f3e9424d5d68`
- DLL SHA-256 `4dff68ead2d3c5242198365887e6c3f25518beb3ecb66105906533861082b3e6`
- Original manifest SHA-256 `1d15e421dbad6b183cdf028c59d23c666ea7e6f558f861d881552551a1057c54`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
