# Less work while nothing changes: checks of the review candidate

#172, released in 0.3.8. Everything below was done on 0.3.6 (`17e0634d`) or on the change on top of it, up to `68df1ebd7dbca8398d0901195df5bae3a5ba8dc9`. After that, main with 0.3.7 (`b543a9a6`) was merged into the branch:
only the start of `CURRENT.md` conflicted, and in `src`, `scripts` and `tests` the difference to main is line for line the difference reviewed before to 0.3.6. The results below belong to the builds they name, not to the merged one. What changed and the numbers: [LOWER-OVERHEAD.md](../../LOWER-OVERHEAD.md).

## Builds

| Build | Commit | DLL SHA-256 |
|---|---|---|
| Before | 0.3.6, `17e0634d` | `bbf72e7097b6da15efea35a93fadd01b9cc74eba443a4d94f297d8c9dc403148` |
| First candidate, built on DATA | `fa7d5c1b` | `33ba8026b4f82ad96dc3307b592e31c702a80bef6b8d890983da58df1b8f535b` |
| The same commit, built on OLD LAPTOP and **tested in the game** | `fa7d5c1b` | `b650854f19da07a3cbf8136a39d2699d21da17304b285b67611aa574358e63c1` |
| **Judged now**, built on DATA | `8fe0dc83` | `b38cc9a648bc2680edce34521c1302cbec8bc387d41a5eb0fbd41f00f542d13f` |

- The two builds of `fa7d5c1b` hold the same instructions. The laptop's compiler writes one descriptive mark (`ParamArray`) more on three small functions inside others
  (`CavalierPawBlueprints`, `CavalierShroudBlueprints`, and one named `Feature` in a third class); all other differences are addresses that moved. Compared as disassembled text of 2.1 million lines.
- The judged build differs from the first candidate in one property, `ToolbarRoster.Holds`, which only tests read: it asks about the reserve list too. Compared the same way.
  The judged file itself was not started in a game.

## Games on OLD LAPTOP

The first run is only a start of the game, beside eleven other mods (Call of the Wild, Buff Planner, Gunslinger and others), without a world. The other five ran with Mounted Combat alone in isolated test worlds. No save of the owner was used. For all of them `kmtest` says **`unknown`** and keeps saying so: GitHub had no room left and refused the evidence. Another
session, the laptop's only operator, copied the files from the laptop. For each run: every copy equals the laptop's file; `runtime-game-result.json` has the full SHA-256 that the runner wrote down;
run, scenario, commit and DLL agree; the commit's own reader and assertions accept a working copy in which only the laptop's lab path was replaced by the one on DATA (in all six requests and in five of the six game results; that of the start names no such path. The table gives the hashes of the originals); the mods and the protected saves have the digests they had before.
One limit: that recorded SHA-256 is in the runner's own file on the laptop. GitHub's log of the job says passed and restored, but names no hash.

| Run | Test | Recovered result | What it showed |
|---|---|---|---|
| 52464051556 | `mod-load-smoke` | **Pass** (`d9553b757f99`) | The mod loads beside eleven other mods; no world was loaded |
| 52464070743 | plan `world-use` | **Pass** (`fdf510d4f27d`) | A bag on foot, from the saddle, in reach, during a ride; called off by a ride, Hold and Stop |
| 52501647079 | plan `bearboar-bear-charges` | **Pass** (`252a311dfc00`) | Eight charges on the Bear in real time: each brings one strike of the rider and one of the Bear |
| 52504519086 | plan `bearboar-elk-walks` | **Pass** (`e9066c190112`) | Rides on the Elk in the pair's own turns, and a step after both have attacked |
| 52506971283 | plan `bearboar-dog-save` | **Pass** (`29f4c509ce55`) | A rider on the Dog is saved by the game |
| 52506971283 | then `bearboar-cold` | **Pass** (`6c184aa7330e`) | A fresh game loads that save: the same rider and Dog, restored once, no control twice. In every frame watched after the restoration: no cooldown on either, at least one reaction left for each. Not shown: what happens before that or between two frames, and that nothing was gained (nothing had been spent when it was saved, and the check looks for losses only). Taken to another area as well |
| 52506765961 | none | *Not a test* | A wrong request: the test's name was missing from the line I had written. The runner refused it before any game |

### Errors in the game's own log

"Pass" means that the scenario's own checks passed. The evidence keeps the last 64 warnings and errors of the game, and the reader accepts them. All six results hold one `NullReferenceException` in
`Kingmaker.UI.BugReportCanvas.OnEnable`; all but `mod-load-smoke` (the start without a world) also say that the bundles `equipment_bundle` and `common_assets` cannot be loaded because they are loaded already. No line of Mounted Combat is among the errors.
The same errors stand in a run of a build **without** this change on the same laptop (52459975299, `4bf99e09`, beside eleven other mods). Their cause was not looked into.

## Offline, on DATA

- **Independent review** (Codex, read-only) of everything after `fa7d5c1b`: three rounds. The first had ten findings about tests that could pass without what they name, the second left five points, the third accepts.
  No finding was about the mod. The review of the mod's change itself (five rounds, up to `c58922c6`) had accepted it before.
- **Independent review of the whole change** against 0.3.6 (Codex, read-only): nine rounds with nine, ten, seven, ten, eight, seven, six, five and six findings: tests that could pass without what they name, sentences here that said
  too much, and in the fourth round two test scripts that this branch had broken. None was about the mod. Those of the first eight rounds are answered in `981ec69f`, `ac06e349`, `7451e768`, `d8a1efe3`, `d1e4f5ef`, `eb79af6e`, `4f60cb71` and `1154bab6`. **The review never accepted: the ninth round, on `1154bab6`, asked for changes too.** Its two corrections of sentences are made in the commit after it. Its four ideas for further tests were **put off** by the owner's decision; the first two are useful when companions or the action bar change next. For each of them it read both versions and found the same behaviour; no test would notice if that changed:
  a character and pet replaced by new objects with the same ids while nothing else changes; a pet link that breaks while a control is being repaired; the observer's marker line during a fight; a move without a marker under way while one with a marker waits.
- **Played in the game's own code without the game:** 627 cases, none failed.
- **Scripts outside the Candidate check.** Many of the repository's test scripts copy pieces of the mod's source into a test program, or put a pair into the mod's records by hand. Candidate does not run them. **Three of them had stopped working on this branch, all because of test material:**
  `Test-MountedAlpha2AttackPathHarness` did not copy the new lookup by command list; `Test-CavalierSword` and `Test-MountedPresentationContracts` wrote a pair into only one of the two records that the mod keeps.
  With them failed three scripts that call them: `Test-MmrAttackOrdersFocused` and `Test-MmrTbApproachFocused` (the first and the third) and `Test-MmrHorseBiteFocused` (the third).
  All six pass again, without a changed expectation, and so do the eleven other scripts that use those helpers, among them `Test-CavalierPlan` (5,666 checks, 70 minutes).
- **How that was looked for:** 339 of the repository's 637 test scripts were run on this branch, and those that failed also on 0.3.6. Left out were scripts that call the live runner, build packages, need a file or value given by hand, or neither compile code nor load the mod, as far as a search of their text shows. After the repair no other script fails on this branch that does not fail on 0.3.6 too.
  62 fail on **both** as they were called, mostly older ones whose recorded runs are gone, whose arguments are missing or whose copied source is out of date (one, `Test-AssemblyContracts`, only wants its target named, and passes in Candidate). They were not repaired here. One of them, `Test-Chunk7ObservationLifetime`, had one error more on this branch; that one is gone, but the script still does not compile, as on 0.3.6.
- **Faults put in on purpose:** 59 of 59 found in the action bar's rules and roster (`Test-ToolbarLifecycleMutations`). By hand, in all of the changed code: 119 of 126 found by the tests as they are now. Of [the other seven](#the-seven-faults-that-were-not-found), two change no result, and five need a pass or a release inside another one that nothing in the mod starts.
- **Ownership checks:** 29 and 42, passed on 0.3.6 and on this branch alike, after both tests were brought up to date. Before that both failed on both builds; that was the tests' age, and stays recorded as such.
- **Candidate:** **11 of 11 steps passed** on commit `0e138b00` (documents only after `8fe0dc83`), 9.77 minutes, with DATA reserved for it. It built the judged DLL again, byte for byte.
  Command: `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MmrHorseSeatFocused.ps1,Test-WorldOwnershipContracts.ps1,Test-ToolbarLifecycleMutations.ps1`; budget `lower-overhead-20261228`, 42.77 of 90 minutes used.
  The steps: build, components, source, patch order, the three named, harness (293 checks), activation contracts, artifact contract, assembly contracts (853 checks).
- **The interrupted run before it**, the same command on `12d044ab`: failed in the harness step, because another session started a game in the middle of it. 44 checks refused for that reason, 17 more failed after them (a running game, or the test lock
  a refused check had left). The steps after it did not run. Nothing of this came back in the run without a game.

## The seven faults that were not found

The author's own assessment, put on record so that it can be checked. Each was one edit on `1154bab6`.

| Fault | Place | Edit | Why no test sees it |
|---|---|---|---|
| `old-settle-state` | `MountedShieldService`, the pass before an attack | A relationship that is not `Mounted` is no longer skipped | The next step asks the same question again |
| `life-retired` | `MountedToolbarLifecycle`, the quick way for a bar that matches | `!retiredUnread` removed | The retirement has been dealt with when the line is reached |
| `reg-indexed` | `MountedPairRegistry`, the lookup | `ReferenceEquals(indexed, owner)` removed | Index and owner list differ only inside a reservation or release |
| `reg-noindex` | the same line | The index is not asked at all | The same |
| `desires-nested` | `MountedShieldService` | `desireScratch = null` removed | Only a shield pass inside another one would share the list |
| `amount-nested` | `MountedShieldService` | `amountFacts = null` removed | The same, for the facts of one amount |
| `life-ids-nested` | `MountedToolbarLifecycle` | `actorIdScratch = null` removed | Only a pass of the action bar inside another one would share the set |

## Not shown in the game

- Memory, frame times, the stutter. [What a run would need](../../LOWER-OVERHEAD.md#the-stutter-what-a-run-in-the-game-would-need).
- An action bar that a player arranges by hand, two pairs, a rider with Mounted Shield, and play with other mods: beside them the build was only started.
- The owner's own campaign.
