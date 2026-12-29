# The Cavalier's eleven companions: checks of the review candidate

Draft #169. In no release. Two rounds, kept apart: the **second** has main at 0.3.6 merged in (`82c164fd`) and is the current state; the **first** stood on 0.3.5 and its package stays as it was.
What the choice is and each animal's limits: [CAVALIER-MOUNT-INVENTORY.md](../../CAVALIER-MOUNT-INVENTORY.md). Budget and logs: `cavalier-companions-20261228`.

## Second round, on 0.3.6

### What changed in the mod

- Main at 0.3.6 with #161 and #168. Both sides' test plans are there: 211 plans with 1,371 run names, and two new plans with 12 more.
- After a retraining into the same species, the repair of the rider's link waits for up to 600 frames while a save is being written or the new animal is not found yet. A load, another area, another retraining or anybody else's claim on the animal ends it. Before, it looked once.
- A lasting size that another mod changes inside its own component is seen again, and an animal of which the library's list and index hold two different objects is not offered.
- Canine Ferocity says that the mount gets +4 on the trip checks it makes and that the ability gives no new trip attempt. The bonus feat is unchanged.
- The [text table](../../CAVALIER-TEXT-TABLE.md) is now made from the built mod: all names and every description, alone and beside Call of the Wild.

The first two of these faults were reproduced offline on the unchanged code before they were corrected. None was seen in a game.

### Offline, on DATA

- **Independent review** (Codex, read-only), four more rounds: two refused the change (seven and four findings), two accepted it with findings. All were corrected but one, which is under "Known and left". What was corrected after the last round touches test readers only and was not reviewed again.
- **Candidate** on `0d6aa0ad`: 14 of 14 steps, Kingmaker assembly checks 853 of 853.
- **All other suites of the usual selection** on `f8f0b215`: 110 jobs, 1,125 plan cases each run once, none failed. One suite, `Test-CavalierProfileRecoveryEntry.ps1`, refuses to start while a Kingmaker is open; it passed on `0d6aa0ad` once none was.
  Between the two commits only five test files and one diagnostic step changed.
- **Repeated on `0d6aa0ad` for what changed:** the full build (163 checks), the reader of a chosen companion (144), the plan cases of the five chosen-companion plans, the display suite (57), the text table against the built mod (213 texts) and the reader of rides in turns (23).
- **Package:** `Package.ps1`, then `Validate-Package.ps1`: 13 of 13 (identities at the end of this section).
- **Failed on the way:** nothing offline. Three earlier passes over the suites were stopped by hand, without a failure so far, because a review had changed the code.

### Games

All on OLD LAPTOP, each with the DLL the laptop built from the commit named; the packaged file itself was not started in a game, because the laptop's runner always builds its own. GitHub's storage was still full: **the official status of every job here is `unknown`**.
The verdicts below are the laptop's own records. For the last three jobs `kmtest` fetched that record itself ("recovered from the laptop: pass"). Every file was also copied by hand and has the same checksum on both computers. After every game mods, saves and settings were put back and checked.

| Job | Run | Commit | Mods | What it showed | Laptop's verdict |
|---|---|---|---|---|---|
| 52511403098 | `cav08-plan-chosen-turns-01` | `f8f0b215` | alone | Bear in turn-based combat, chosen by a human of the **Order of the Lion** | **test-failed**: the game passed, the reader refused a picture (below) |
| 52524143134 | `cav08-plan-chosen-turns-02` | `568e7268` | alone | Bear in turn-based combat, Order of the Lion, the same case on the later commit | pass |
| 52513984104 | `cav08-plan-chosen-window-01` | `f8f0b215` | alone | level-up window: list, scrolling, Dog's text | **test-failed**: a fault in the test step (below) |
| 52516584177 | `cav08-plan-chosen-window-02` | `568e7268` | alone | level-up window, complete | pass |
| 52519247358 | `cav07-plan-chosen-continue-02` | `568e7268` | all | *Continue* of a Ranger's Wolf | pass |
| 52521499643 | `cav08-plan-chosen-continue-04` | `568e7268` | alone | *Continue* of a Ranger's Wolf | pass |

- **Bear, in turns:** a human of level 7, Order of the Lion, with a sword in his hand. He mounted before the enemy appeared, rode 4 m in one turn, attacked in the next, and dismounted beside the same Bear after the enemy had been removed.
  The ride cost the Bear a part of its move action (1.06 of 3 seconds) and the rider nothing. The attack was one ordinary attack with one swing, not a full attack. The rider had spent nothing before it and one standard action (6 seconds) after it,
  with no move action and no swift action; the Bear spent nothing.
- **The window:** a human Fighter opens his second level, takes Cavalier, goes on by the window's own button and clicks the Order of the Sword. The list shows the eleven animals, Horse first; two notches of the wheel bring Wolf, the last, fully into view.
  The pointer rests on *Mount: Dog* and *Mount: Riding Dog*, and the game shows two different names and texts. In all four pictures, looked at by eye, names and texts are complete and readable. The level was then given up and nothing was taken.
  Pointer, wheel and clicks were given to the game's own controls by the test, not by a hand on a mouse. The class was offered by the test for the length of the step. A human is offered five orders. The Paw's own list and the creation of a new character were not shown.
- ***Continue*:** the Wolf is the same animal before and after the first Cavalier level, belongs to the same character, asked from both sides, and its rank goes from 1 to 2.

Two games failed on the way, neither because of the mod:

- **52511403098:** the first look at the saddle fell into the moment in which the game still drew the Bear growing to Large (scale 1.38 of 1.52), and the reader measured it against the full size. The saddle had grown in step. The corrected reader holds such a look to the later one:
  the same animal and saddle, everything smaller by one common factor; seat and saddle are still judged in full during the fight. Read again with it, the unchanged files pass, and five spoiled copies are refused. That is a second verdict; the first stays. 52524143134 met the same moment (scale 1.38) and passed with the corrected reader.
- **52513984104:** the test step looked up a field of the game's description window on a derived class, where it cannot be found. Its reader also expected six orders, but the Paw takes halflings only. Both were corrected; the mod's own behaviour was not touched.

### The four passes, read again before the merge

The four passing games ran on `568e7268`; after them four test files were made stricter (`0d6aa0ad`). On 29 December, before the merge, the unchanged files were read again with those final readers, as they stand at `1f08b240`. These are readings of kept evidence, not new games, and the laptop's
verdicts above stay as they are, as does the official `unknown`. The copies still have the checksums taken on the laptop; the three that the runner's public log names are the same there.

| Job | Final readers | `runtime-game-result.json`, SHA-256 |
|---|---|---|
| 52524143134, Bear | pass, 21 checks; five spoiled copies refused | `b1b3f5183b7d38c8ed53300be7a247fead575d5aaac1609958f2a2fb61d1ebe7` |
| 52516584177, window | pass, 20 checks | `47610ae157f94243471259d769dc658624d60233ccb25ed8aa412d913672f2b6` (from the local record; the runner's log does not name it) |
| 52519247358, *Continue*, all mods | pass, 19 checks | `b87bee2963b39fcff230a217604955b47b5fa5febb04aa73eadbd3e7b732df6f` |
| 52521499643, *Continue*, alone | pass, 19 checks | `80c138bd05dbf596fcf44c0ad9b887cba412436d7ef773c4c7262d44b1f224b9` |

- **Bear:** at the first look it was drawn at scale 1.3815, later at 1.5152. Saddle size (0.8206 and 0.9), length (0.6617 and 0.7262 m), width (0.7717 and 0.8463 m), height of the seat (0.2456 and 0.2694 m) and place of the blanket (-0.0656 and -0.072 m) all grew by that one factor within 1 %; the coat was measured both times.
- **Window:** the whole text of each dog's description is what the game showed, not only its first 40 characters.
- ***Continue*:** checked at every look are the owner, the master the Wolf names, saved and found again, the pet the character is linked to, the pet its feature made, the active Ranger feature, and the rank before and after.

Local copies: `analysis-cache/cavalier-companions-20261228/round2/games/incoming/<job>`; readings: `round2/recheck/final-readers.txt`.

### KingmakerMountedCombat-0.3.6-cavalier-companions-0d6aa0ad-diagnostic.zip

| | |
|---|---|
| Source | `0d6aa0ad5d2a8a9370376c2ad6898952ec29e39b`, clean tree. Later commits change documents only |
| ZIP | SHA-256 `57fdb9a1d068b128069bf36bd087eed13c2cade22ff5e8da0f7842d331358cd6`, 4,727,537 bytes |
| DLL | SHA-256 `b68d3049e99de545861d2ff0069be72c4b09c105c2e9eaf3a914b440623483aa`, MVID `8233225f-02d2-423f-b253-31a0bc589a73` |
| Original manifest | SHA-256 `91e44ca822b207085f63607ac425b3e64bcbe1425933c292965ace94c7fa658c` |
| Built against | game 2.1.7b, `Assembly-CSharp` MVID `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`; Unity Mod Manager reference 0.33.0.0 |
| DLL of the games | `f8f0b215`: SHA-256 `d15a591c889883ffdd82ce9035b39034f52a7ca87fb84a737cd14fd902c778e2`, MVID `ac5b13d8-3584-42fe-9b5e-900dccc1523c`; `568e7268`: `8ae5fdbd6dd5bae4e33ca168d80bd8494cf2f7d14509db9a7b01f97bb1951999`, MVID `18ca68c7-ce7f-4742-b3d2-b05c5a141e0c` |

The mod's code in the package is that of `568e7268`: DATA builds the same DLL from both commits, byte for byte. The laptop's DLL is another build of that same code. **The version still reads 0.3.6, like the published one:** tell them apart by file name or hash.
Released versions up to 0.3.6 cannot read a save that holds one of the nine new choices.

### Known and left

- If another mod put a second Wolf into the library's list in the place of something unrelated, without changing the list's length, after the class was offered, it would go unnoticed. Only repeated searches of the whole library would find it. No mod is known to do so.

# First round, on 0.3.5

The mod's code and the package are those of `e0869929fdf4997ae5c0c37627eae3bf3c0907fc`; later commits of this round changed test readers and documents only, and rebuilt the same DLL byte for byte.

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

The two *Continue* games cannot be read again that way: their records do not say whose pet the Wolf is. The new reader refuses them, and the games had to be run again with an observer that records it. That is done: 52519247358 (all mods) and 52521499643 (alone), see [Games](#games).

Earlier builds of the branch passed too: Smilodon alone (52409738401, 52426813981) and with all mods (52424531623), Paw (52410585688, 52422587079), dogs (52413058681), Elk (52420764611).

### Failed on the way

| Run | What failed | Cause and correction |
|---|---|---|
| 52407954265, 52408007919 | the build, before any game | a parameter was named after another mod, which the source check forbids; renamed |
| 52416805343 (Continue, all mods) | reader: the Wolf stayed at level 1 | beside Call of the Wild the player takes a companion's levels; the plan never did. It does now, and the reader asks for exact levels |
| 52435885845 (Continue, all mods) | reader: a unit that should not have the Mount control | it was the right rider: the check did not know a Ranger who continues his companion as a Cavalier. It judges exactly that case now |

No failure was traced to the mod itself. Offline, two suites without an engine failed on a new question to the game's windows and answer it themselves now; two Candidate runs on DATA were refused or spoiled by another session's game and repeated in an agreed window.

## Not shown in the game

- In the first round the list and its texts on the screen; the second round shows them for a level-up. The window for a first-level *hire* stays blank in the lab, and the Paw's list was only read.
- Boar, Mammoth, Leopard and Monitor Lizard as a Cavalier's own choice (Boar and Mammoth were taken in a preview only). Riding them is shown for other owners in [COMPANION-MOUNTS.md](../../COMPANION-MOUNTS.md).
- A companion retrained while waiting outside the party. (Riding in turn-based combat on a newly chosen animal is shown in the second round, for the Bear.)
- A save by an earlier version: the plans that run alone start from a Cavalier with a Horse saved by a build of 20 December 2026; it loads and its Horse is checked. That pair was not ridden, and no older save of the Order of the Paw was available.
- The packaged file, and the mod beside a newer Tabletop Rules Expansion than the laptop's 0.0.117.

## KingmakerMountedCombat-0.3.5-cavalier-companions-e0869929-diagnostic.zip

- ZIP SHA-256 `9695f0f74a0876928797dd1e06e5fc945ae35daffcfc28c830c1f3e9424d5d68`
- DLL SHA-256 `4dff68ead2d3c5242198365887e6c3f25518beb3ecb66105906533861082b3e6`
- Original manifest SHA-256 `1d15e421dbad6b183cdf028c59d23c666ea7e6f558f861d881552551a1057c54`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
