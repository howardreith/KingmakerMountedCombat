# Animal Ally offers the Horse · draft, not released · 1 January 2027

Call of the Wild's feat Animal Ally now offers this mod's Horse beside the Riding Dog ([who can take it, rule and checks](docs/ANIMAL-ALLY.md)). Branch `codex/animal-ally-horse` on main `14d10728`. Checked offline; not played.

# Release 0.3.10 · December 2026

[Release notes](docs/RELEASE-NOTES-0.3.10.md): [mounted Pounce](docs/CHARGE-INTERACTIONS-SURPRISE.md#mounted-pounce) (#179) on top of 0.3.9, nothing else. Published on 31 December 2026: tag `v0.3.10`, [checks and package identity](docs/evidence/release-0.3.10/INDEX.md). Not installed for the owner. Not included: companion recovery (#174), barding (#176, #177, #181 to #191).

# Release 0.3.9 · December 2026

[Release notes](docs/RELEASE-NOTES-0.3.9.md): the entry below (#164) on top of 0.3.8, nothing else. Published on 31 December 2026: tag `v0.3.9`, [checks and package identity](docs/evidence/release-0.3.9/INDEX.md). Not installed for the owner. Not included: companion recovery (#174), Mounted Pounce (#179), barding (#176, #177, #181 to #191).

# Resized riders · #164, released in 0.3.9 · 29 December 2026

Updated from `321c312c` to include main at `17e0634d` (0.3.6), keeping the Mammoth height and final-frame checks from main.
An enlarged Medium character on a Huge Horse reproduced the player's
exact native-size refusal. The button, mount command, ongoing relationship and restoration now use both current sizes. The original body still
chooses the saved seat. Losing the size gap ends the ride normally. No new bodies, polymorph permissions, save format, action costs or saddle
appearance rules. [Examples and limits](docs/CURRENT-SUPPORT.md#riders-mounts-and-pairs).

## Final build (0.3.8), 30 December 2026

**Several commits, one gameplay.** Most games ran on `d13edc5f`: package `64e82c9e...`, manifest `8aecdcb2...`, DLL `8f5dc7ab...`, MVID `71094b6b...`. The two strike plans ran on `7ac0b6eb`: package `1ae97f6d...`, manifest `eecacc49...`, DLL `96b13957...`, MVID `6549d4cc...`. In `src` the two differ by one condition in the diagnostics: the measuring of `horse-rear` is written for `horse-rear-large` and `mammoth-rear-large` too. No other plan and no play reaches it, so the earlier games were not repeated. The last games ran on `ef99faa8`: package `200c4112...`, manifest `327b08be...`, DLL `37441889...`, MVID `ce040305-3272-40ba-b96f-6ab2e312de3e`; one save run on DATA and two laptop runs (`mount-refusals`, `bearboar-bear-reduced`) on `9722fc1d`: package `a8a8cee9...`, manifest `cd743384...`, DLL `e5bbde37...`, MVID `44a786c9...`. From `7ac0b6eb` to `ef99faa8` only `Diagnostics/`, tests, plans, readers and records differ, so earlier results about playing still hold. After `ef99faa8` one reader and its test (`a55259f7`) and records changed, nothing that is built into the mod. The laptop builds the commit itself: `d13edc5f` gave DLL `5d8af145...`, MVID `2ec5b7de...`.
Against `55b52ba2`, which Codex passed in direct round 21 (R20-F1 verified, no findings), it differs by the merge of 0.3.8: version number and documents.

**The owner's outside review of `15da605e`, 30 December 2026: ready for a playtest, one P3 and one remark, both corrected afterwards.** *P3:* on the Riding Dog three of the 36 size pairs the mod lets ride (Fine on Gargantuan, Fine and Diminutive on Colossal) have a proportion over 10. `SaddleSeat.OnLeather` refused it, and the rider lost the whole pose. No ordinary spells are known to make such a pair. The limit is now the span of the game's nine sizes, (1/0.66)^8; anything larger, negative or not finite is still refused.
A higher limit alone was not enough. For riders far too small the measured leather lifted the feet above the hips, up to straight up, and the leg was asked for more than its length: by up to 58 % in the poses compared below, by up to 112 % when the back dips as well (a Fine rider on a Huge Dog), and in a few poses already below 2.3. A foot asked for beyond the leg is now brought nearer along the same line. From a proportion of 2.31 the foot passes over, evenly until 5.27, to its usual place under the hip, whatever the leather does there. **Where this visual fallback applies:** a rider more than two sizes smaller, against its Dog, than usual. The leg then hangs as in the ordinary pose, reachable and at rest, but the leather hides more and more of it.
*What stays:* the 36 pairs, 2,160 poses each (all twelve bodies declared for the Dog, both sides, leaning, the back rolled up to 8 degrees, with the hips rolling along or upright as the adapter places them). In the 15 pairs up to one size from the usual nothing changes by a single bit; every size played in the game lies there. In the 6 pairs at two sizes (2.2957) at most 14 poses of 2,160 change, all of them asked for more than the leg before: the foot by 0.03 mm for a Fine rider up to 0.94 mm for a Large one, the knee by 0.4 up to 16 mm. In the 12 pairs beyond that which the old code could draw, every pose changes, the foot by up to 53 cm for a Small rider on a Colossal Dog.
*Movement:* 141,696 ways through every change by one size of one body or both, and through none, on a back that rolls to and fro, each also with the back dipped by 19 degrees forward, backward and to and fro. Level, the longest step in a thirtieth of a second fell from 0.134 to 0.063 of the rider's own metre for a foot, from 0.099 to 0.057 for a knee, and from 48 to 27 degrees for the bend of the knee; dipped, from 0.111, 0.107 and 52 to 0.073, 0.060 and 28. (The old code refused 13,248 of the ways; they are left out of its numbers.)
`OutgrownDogExtremes` and `OutgrownDogRolling` hold this for the 36 pairs and the 210 changes by one size. All of it is offline only; how far a Dog's back really dips in the game was not measured.
Codex reviewed five versions: round 30 (`8a0d89a1`) found four things, round 31 (`d60c83fe`) two, round 32 (`25eb83c9`) two, round 33 (`500bedf4`) one, round 34 (`ec5c8906`) nothing in the code any more, only two of the numbers here. All were right and are corrected: feet a little out of reach, a bound on the rise that began too early, one that threw a foot by 73 mm, one that snapped a knee straight, a fallback pose that turned a knee over on a dipping back, tests that let these pass, and the inexact statements here. *Remark:* the local function that made garbage twice in every such frame is a plain static one now, the same arithmetic.

**After the corrections the Riding Dog was played again: the game passed, the reader refused the left boot.** All on OLD LAPTOP, `small-enlarged`, 31 December 2026; the primary verdict of each is `unknown`, installation and settings verified as before each time.

| Run | Commit | DLL | Recovered | What it shows |
| --- | --- | --- | --- | --- |
| 52913095104 | `b00dcb08` | `54639e8c` | **test-failed** | The game passed. The reader allows a quarter of a boot covered at any moment and found a peak of 0.337 for the left one among 169 looks on the standing Dog, about 15 seconds before Enlarge Person ended; how many looks were over the limit is not recorded. The four separate observations on the Dog show no boot covered. |
| 52919409270 | `4549eca7` | - | infrastructure-failed | Diagnosis. My plan let a step wait 240 s where 150 are allowed: no game started. |
| 52922509122 | `9ac17621` | `39d19e7b` | test-failed | Diagnosis. 110 seconds of the game's time took longer than the 150 s a step may wait, probably because measuring slows the game. Nothing to read. |
| 52925027333 | `3ff1e17f` | `39d19e7b` | test-failed | Diagnosis, stopped by the 480 s limit after the part with the Dog. Never enlarged on the grown Dog: 539 looks, 92 of them in the Dog's clip `_alert`, no boot covered. Enlarged on the grown Dog: left boot to 0.494, 8.4 cm deep, in `_alert` only: covered at all from 0.2 to 0.8 s into it, over the limit in three looks. |
| 52930716826 | `640de06b` | `39d19e7b` | test-failed | Diagnosis, game passed; the reader refused the altered plan as it must. **An ordinary Halfling on an ordinary Riding Dog: left boot to 0.313, 4.9 cm deep, again in `_alert` only** (27 of 358 looks). Enlarged on the grown Dog in the same game: 0.446, 6.5 cm. |

*What it means:* while it stands, the Dog sometimes plays `_alert`, and for some tenths of a second the left boot dips into its coat and is partly covered. It was seen when rider and Dog have the usual proportion, be both ordinary or both one size larger. At that proportion the pose adapter never calls `SaddleSeat.OnLeather`, so the corrections above have no part in it. `_alert` is the likely cause of the refused game too, which did not record clips; the earlier pass 52690198734 recorded no covered boot. The ordinary pose is that of 0.3.8 by its source (`MountedRiderProfileCatalog.cs` differs by one comment), so 0.3.8 is expected to have the fault; it was not played for this. #164 hands it on to the enlarged rider. The reader's limit stays as it is, and the plan stays failed. The diagnosis branch `codex/diagnose-dog-idle-boot` adds the names of the clips and longer waits; it is not to be merged. Codex checked this account against the records (round 36): cause confirmed, four statements narrowed.

**The checks the refusal had skipped, and the owner's decision.** The reader stops a case at its first fault, so in 52913095104 it never came to the right boot, the number of looks during the change of size, dismounting, and the pair, sizes and scales in the case of the Dog. The owner's second outside review, of `5df3db7c`, noticed that and sent a read-only script for them. Run unchanged on 31 December 2026 on the original record (`runtime-game-result.json`, SHA-256 `205d1684...`), all of it passes: right boot 0.0 in 169 looks. This is a separate result; **the verdict of the run stays test-failed**. The owner then wrote: "I authorize merging #164 and publishing 0.3.9 provided the remaining checks identified in the attached review pass, along with the release checks and final game run. Accept the left-boot clipping as a documented cosmetic exception. Preserve the failed result and existing threshold. Correct the PR description accordingly. Stop and report any other failure. Defer the boot repair to a separate PR." The exception covers the left boot on the Riding Dog and nothing else.

**The walk, start 10 m from a Huge Horse, before and after the correction** (stopped at / allowed; both on OLD LAPTOP, runs 52548734331 and 52694709862):

| Walk | `31ba5ffe`, before | `d13edc5f`, after |
| --- | --- | --- |
| Medium throughout | 3.2242 / 3.3636 m, mounted | 3.2290 / 3.3636 m, mounted |
| Enlarge Person lasts | 3.5033 / 3.6212 m, mounted | 3.4575 / 3.6212 m, mounted |
| Animal Growth ends on the way | order ended for the size, unacted | order ended for the size, unacted |
| a fresh order after it | 3.5395 / 3.6212 m, mounted | 3.5440 / 3.6212 m, mounted |
| **Enlarge Person ends on the way** | **3.4912 / 3.3636 m, refused** | **3.2447 / 3.3636 m, mounted** |

Huge Mammoth: lasting 3.730 / 3.8646 m, ending on the way 3.491 / 3.607 m, both mounted. In turns, from 6.5 m: Medium 3.2452 / 3.3636 m and Large 3.4959 / 3.6212 m mounted; the made-up case (the test takes the spell away during the walk) is still refused at 3.4959 / 3.3636 m,
with the reason, and the walked move stays spent. The timer cannot bring that case about.

**DATA**, guarded launcher; Mods, saves, `Params.xml` and game profile identical before and after every run of this table. For the first DATA run of the mission see the reconciliation below:

| Run | Game | Reader | What it shows |
| --- | --- | --- | --- |
| `cav08-plan-bearboar-bear-saveturns-03` | PASS | PASS | Animal Growth ends as the save is asked for, in the rider's turn: one ordinary dismount, then the save. |
| `cav08-bearboar-cold-bear-saveturns-03` | PASS | PASS | The loaded fight goes on as saved and **ends 3 frames after its last enemy**; the groups count 5 for 5 and 1 for 1. On `1e810b46` it was still on after 40 s. |
| `cav08-plan-bearboar-bear-savepaused-03` | PASS | PASS | The same in real time; the pause lasts through the wait. |
| `cav08-bearboar-cold-bear-savepaused-03` | not started | not reached | **The launcher refused before the game started:** my wrapper asked for 780 s where this scenario has 600 s, and the time budget refused. Evidence kept. |
| `cav08-bearboar-cold-bear-savepaused-03b` | PASS | PASS | On foot, no stale pair, no action or clock changed by the load. |
| `cav07-plan-bearboar-bear-saveboth-01` | PASS | PASS | Beside the owner's other mods (growth adds up there): a dwarf made Large on a Bear made Huge, saved with both spells running. |
| `cav07-bearboar-cold-bear-saveboth-01` | PASS | PASS | A new process brings the same pair back, Large on Huge. Animal Growth ends first: one ordinary dismount, hit points 11 before and after, no action spent, and Mount is then refused with the size as the reason. |
| `cav08-plan-bearboar-bear-savepairs-01` (`9722fc1d`) | PASS | **FAIL** | Two mounted pairs in one exploration save. The reader found no Mount control on the first rider's bar. The mod had set it once while this rider owned the Horse, and gives the place up when that companion is lost, as in 0.3.8 (`MountedToolbarLifecycle`, "companion loss retires the arrangement"); my plan had replaced the Horse by a Bear and wrongly expected a control. Not judged again. |
| `cav08-plan-bearboar-bear-savepairs-02` (`ef99faa8`) | PASS | PASS | The same; the plan now puts the control into slot 13 as a player would drag it. Dwarf on the grown Bear, Cavalier on the Horse. |
| `cav08-bearboar-cold-bear-savepairs-02` (`ef99faa8`) | PASS | PASS | **Two pairs saved, one loses its size gap during the load.** Animal Growth is taken from the Bear after all four units are read and before any pair is shown. Its rider stands on foot 1.9 m beside it, hit points 12 as saved, and Mount is refused with the size as the reason. The other pair comes back whole: same pair, hips 0.0008 m from the saved seat. Both riders keep their control in its slot (13 and 0); nobody got an action, reaction or preparation. Pictures of both seen. |
| `cav08-plan-bearboar-bear-reduced-01` (`ef99faa8`) | PASS | **FAIL**, then accepted | Reduce Person takes hold as Animal Growth ends on the Bear, in one frame, and back again: same pair, the saddle off and on in the very frame of the change, every drawn frame recorded. Hips over the back go from 0.390 to 0.048 m in 7 steps between the seats and from 0.048 to 0.392 m in 20; the longest step is 0.056 m. The reader refused two frames of 0.231 s, 1.5 and 0.6 s after the changes, in which the hips moved 0.2 and 1.6 cm. It was too strict: `a55259f7` still refuses every frame over 0.1 s from the change to half a second after it, and elsewhere accepts one of up to 0.3 s only if nothing moved in it. The unchanged record (`16ea4cb9...`) is then accepted by the whole reader. Pictures seen. |
| `cav08-plan-horse-rear-large-01` (`7ac0b6eb`) | PASS | PASS | A **Large** rider on the Huge Horse strikes an enemy 3.937 m away at a reach of 3.892 m, straight behind and then straight ahead, in real time and in two turns of the rider: four orders, four attacks (one hit), the Horse unmoved, no move action, no five-foot step. The rule point lies 0.468 m ahead, so behind the rider is 4.405 m from the enemy. |
| `cav07-plan-mammoth-rear-large-01` (`7ac0b6eb`) | PASS | PASS | The same on the Huge Mammoth beside the owner's other mods: 4.181 m at a reach of 4.136 m, four orders, four attacks (three hits), no step and no move action; in turns each attack costs its ordinary standard action. The rule point lies 0.368 m behind, so ahead the rider is 4.549 m from the enemy. |

**OLD LAPTOP.** The primary verdict of every run is `unknown`, because GitHub kept no copy of the evidence; the verdict here is the one recovered from the laptop, by the game and the reader. Installation, mod loader and turn setting verified as before each time.

| Run | Plan | Recovered | What it shows |
| --- | --- | --- | --- |
| 52690198734 (`55b52ba2`) | `small-enlarged` | pass | An enlarged Halfling on the grown Riding Dog, the Horse and the grown Horse, beside one never enlarged. No point of a boot covered in all eight looks; both boots on the saddle in the five close pictures. |
| 52694709862 | `horse-fades` | pass | the table above |
| 52699136246 | `horse-fades-tb` | pass | the same in turns |
| 52703444996 | `mammoth-fades` | pass | the same with a Huge Mammoth |
| 52710169222 | `turnwalk-controls` | pass | on foot and mounted, in real time and in turns: ordinary walking is as before, and a ride is refused once the movement is spent |
| 52718083123 | `bearboar-dog-late` | pass | the control kept from before: the Dog shrinks to Medium while a Medium dwarf walks up to it (order given at 6.1 m); nobody is mounted, nothing is spent, and the order works once the Dog is Large again |
| 52725795912 | `horse-grows` | pass | grown and shrunk during the ride; a Large rider mounts the Huge Horse in the same seat, stays as Enlarge Person ends, and gets off at Medium |
| 52733373865 | `mammoth-grows` | pass | the same on the Mammoth |
| 52741502047 | `horse-rear` | pass | a Medium rider on the Huge Horse, an enemy straight behind, 2.718 m away at a reach of 2.673 m: struck in real time and in the rider's turn without a step |
| 52748558067 | `bearboar-bear-small` | pass | Halfling and Gnome on the Bear at both sizes: no knee, shin or foot in the coat, five mounts |
| 52757516949 | `bearboar-boar-small` | pass | the same on the Boar. The first try to read the result ran into the 120 s limit for copying from the laptop; the second read it. The game was played once. |
| 52766289378 | `small-saddles` | pass | a Halfling on the Riding Dog, the Horse and an already grown Horse: no knee, shin or foot in the animal, the boots clear of the coat. The first try to read the result ended on a GitHub request that timed out; played once. |
| 52775189793 | `bearboar-bear-reduced` | pass | Reduce Person takes hold of a human as Animal Growth ends on the Bear, twice, with a walk between: Small on Medium without a saddle, the same pair, no fall, legs never on one side, no knee, shin or foot in the Bear. Pictures of both sides seen. Both models are right after the dismount, and at Medium on Medium the button is off with the size as the reason. |
| 52820485652 (`9722fc1d`) | `mount-refusals` | pass | Three real clicks that must be refused, each with its warning on the screen and beside an accepted one: another character's animal, a companion too small for an enlarged rider, and a Medium body reduced to Small on a Riding Dog; a real Small body on the same Dog mounts. For the owner of a Giant Centipede, which is no mount, there was nothing to click: the mod offers no Mount control, so there was no click and no warning, only the reason it keeps. No action is spent in any of the four. |
| 52836907549 (`ef99faa8`) | `bearboar-bear-forms` | pass | An enlarged rider on an equally large Bear, a dwarf turned into a wolf, a Bear turned into a leopard: each ends the ride, the button is off with the reason, and afterwards the same pair rides again in the same seat. **Seen in the pictures, not judged by the reader:** after a change of body the dismounted rider stays in the air at seat height. The run of 25 December (`f5d5558e`, 52002115915) shows the same, so it is older; [known issue](docs/CURRENT-KNOWN-ISSUES.md), not repaired here. |
| 52828706903 (`9722fc1d`) | `bearboar-bear-reduced` | **test-failed** | Game passed, reader refused: frames of 0.14 s and 0.18 s, where it admits 0.1 s. Those two lie 19 and 10 frames before the size change; one more lies 13 frames before it and three lie 47 frames and more after it, none within the change itself (at most 0.083 s there), and nothing moved in any of them. The corrected rule of `a55259f7` accepts them too, but this run stays a recovered `test-failed`. The plan was played again on DATA, above. |
| 52783866633 | `bearboar-bear-party` | pass | Two pairs in one party, a dwarf on the Bear and a Cavalier on the Horse. Animal Growth ends on the Bear while both ride: only that pair is dismounted, the other keeps pair, mount and seat. Pictures of both seen. |

**The settings of the first DATA run, reconciled (R4-F1).** `cav08-plan-horse-fades-01` stays a FAIL: its launcher could not prove `Params.xml` restored (`profileBytesRestoredExactly: false`) and kept its lock. I asked the owner whether the repository's recovery script may clear my own leftover lock on this PC while `Params.xml` and the screen settings stay as they are; the owner answered on 29 December 2026, 17:36:30 UTC: "yes, keep the current settings and release the lock" (a reply the program had suggested and the owner sent). An earlier message of mine, 16:52:31 UTC, had named this run and explained both changes. The four original lines of the transcript, with their hashes, lie outside Git: `analysis-cache/resized-riders-20261229/owner-disposition-20261229` (`transcript-lines.jsonl`, SHA-256 `dc1ac870...`). The recovery then ran at 17:37:31 UTC and proves Mods and saves only. Surface by surface, before the run (16:12:24 UTC) against the first DATA run after it:

| Surface | Result |
| --- | --- |
| Mods | identical, digest `d3ba94b1...`, restored by the combined transaction |
| Saves | identical, digest `6a8a8ad1...`, restored by the combined transaction |
| Game profile files | identical, digest `ed82b992...`, no file differs |
| Mod loader `Params.xml` | **kept as it was after the run, not restored:** `777c6ac5...` became `b3492fee...`. The loader had added its entries for the installed mods again, all enabled |
| Game preferences | **kept, not restored:** `ScreenResolution` 0 to 8 and the window height 1200 to 1080, besides the game's own session counter and id |

Since then neither has changed, and every later DATA run is compared with that accepted state. So "as before" below means: identical for each of those runs, and for the first run only as far as this table goes.

**Index of the runs.** Seconds: the game's own elapsed time, without packaging and restoration. Plan: first figures of its SHA-256; the readers are those of the same commit. Save F: `cav02-foundation-horse-01` (`eb4e8342...`), M: `cav08-minimal-horse-02` (`4ba19ddc...`), otherwise the run that wrote it. Evidence on DATA: `runtime-evidence/<run>` for DATA, `%LOCALAPPDATA%/kmtest/results/<number>.laptop-*` for the laptop, pictures, where a plan takes any, under `movement-visuals` or `images`; the laptop hands over at most 17 a run, the rest stays there. Game 2.1.7b (`Assembly-CSharp` `3b6450ff...`), mod loader 0.33.0 on DATA and 0.33.3 on the laptop, Harmony12 `aa1cd483...`. On DATA the games on save F ran beside the owner's 16 other mods, those on save M and their loads with Mounted Combat alone; the records brought back from the laptop do not list its mods. The five of 31 December stand in their own table above. These are all 45 earlier runs of this branch, checked against the branch, commit and start time in each run's own record: 25 on the laptop (18 recovered `pass`, 7 `test-failed`) and 20 on DATA (12 PASS, 8 FAIL, one of them never started). Game: what the game itself reported. Reader: the plan's reader on that record; "not reached" where the game failed or never started, "later accepted" where a corrected reader accepts the unchanged record. Restored: Mods and saves by the launcher, on the laptop its own comparison. Verdict: the launcher's, which keeps every first FAIL; on the laptop the primary one and the one recovered. `savepaused-03` was refused by the time budget before the game started. `horse-fades-01` passed in the game and with the reader and is a FAIL for its settings alone.

| Run | Machine | Commit | DLL | Seconds | Plan | Save | Game | Reader | Restored | Verdict |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 52690198734 `cav08-plan-small-enlarged-04` | laptop | `55b52ba2` | `aa15c7c4` | 382.7 | `1bac91c3` | F | PASS | PASS | yes | unknown; recovered pass |
| 52694709862 `cav08-plan-horse-fades-04` | laptop | `d13edc5f` | `5d8af145` | 192.9 | `52ba62c7` | F | PASS | PASS | yes | unknown; recovered pass |
| 52699136246 `cav08-plan-horse-fades-tb-04` | laptop | `d13edc5f` | `5d8af145` | 185.5 | `e2231dc5` | F | PASS | PASS | yes | unknown; recovered pass |
| 52703444996 `cav07-plan-mammoth-fades-04` | laptop | `d13edc5f` | `5d8af145` | 161.2 | `f4b8583b` | F | PASS | PASS | yes | unknown; recovered pass |
| 52710169222 `cav08-plan-turnwalk-controls-04` | laptop | `d13edc5f` | `5d8af145` | 161.0 | `1bad9601` | M | PASS | PASS | yes | unknown; recovered pass |
| 52718083123 `cav08-plan-bearboar-dog-late-04` | laptop | `d13edc5f` | `5d8af145` | 94.6 | `6218d57f` | M | PASS | PASS | yes | unknown; recovered pass |
| 52725795912 `cav08-plan-horse-grows-04` | laptop | `d13edc5f` | `5d8af145` | 260.1 | `e2aa2653` | F | PASS | PASS | yes | unknown; recovered pass |
| 52733373865 `cav07-plan-mammoth-grows-04` | laptop | `d13edc5f` | `5d8af145` | 263.9 | `c5aac25d` | F | PASS | PASS | yes | unknown; recovered pass |
| 52741502047 `cav08-plan-horse-rear-04` | laptop | `d13edc5f` | `5d8af145` | 154.0 | `33fc8f83` | F | PASS | PASS | yes | unknown; recovered pass |
| 52748558067 `cav08-plan-bearboar-bear-small-04` | laptop | `d13edc5f` | `5d8af145` | 261.3 | `f291c585` | M | PASS | PASS | yes | unknown; recovered pass |
| 52757516949 `cav08-plan-bearboar-boar-small-04` | laptop | `d13edc5f` | `5d8af145` | 259.7 | `81382ef7` | M | PASS | PASS | yes | unknown; recovered pass |
| 52766289378 `cav08-plan-small-saddles-04` | laptop | `d13edc5f` | `5d8af145` | 196.1 | `384fd30c` | F | PASS | PASS | yes | unknown; recovered pass |
| 52775189793 `cav08-plan-bearboar-bear-reduced-04` | laptop | `d13edc5f` | `5d8af145` | 135.8 | `3371f30d` | M | PASS | PASS | yes | unknown; recovered pass |
| 52783866633 `cav08-plan-bearboar-bear-party-04` | laptop | `d13edc5f` | `5d8af145` | 93.4 | `df13ff7d` | M | PASS | PASS | yes | unknown; recovered pass |
| 52820485652 `cav08-plan-mount-refusals-04` | laptop | `9722fc1d` | `e08ccdb7` | 165.3 | `83b09552` | F | PASS | PASS | yes | unknown; recovered pass |
| 52828706903 `cav08-plan-bearboar-bear-reduced-04` | laptop | `9722fc1d` | `e08ccdb7` | 148.9 | `34403671` | M | PASS | FAIL | yes | unknown; recovered test-failed |
| 52836907549 `cav08-plan-bearboar-bear-forms-04` | laptop | `ef99faa8` | `56de4c82` | 160.2 | `66add667` | M | PASS | PASS | yes | unknown; recovered pass |
| 52548734331 `cav08-plan-horse-fades-04` | laptop | `31ba5ffe` | `0020029b` | 195.3 | `52ba62c7` | F | PASS | FAIL | yes | unknown; recovered test-failed |
| 52551929663 `cav08-plan-horse-fades-tb-04` | laptop | `31ba5ffe` | `0020029b` | 141.5 | `985f117f` | F | FAIL | not reached | yes | unknown; recovered test-failed |
| 52563603264 `cav08-plan-horse-fades-tb-04` | laptop | `6bf069ee` | `70bd5a88` | 179.1 | `6b6a9636` | F | PASS | FAIL | yes | unknown; recovered test-failed |
| 52575800955 `cav07-plan-mammoth-fades-04` | laptop | `5e6e29b5` | `8904af10` | 162.2 | `16e0100f` | F | PASS | FAIL, later accepted | yes | unknown; recovered test-failed |
| 52587019042 `cav08-plan-small-enlarged-04` | laptop | `3cb5f2ad` | `47080969` | 325.5 | `f47b901b` | F | PASS | FAIL | yes | unknown; recovered test-failed |
| 52676898056 `cav08-plan-small-enlarged-04` | laptop | `1e810b46` | `81bf292c` | 168.3 | `97e50ffa` | F | FAIL | not reached | yes | unknown; recovered test-failed |
| 52572424412 `cav08-plan-horse-fades-tb-04` | laptop | `5e6e29b5` | `8904af10` | 189.9 | `e2231dc5` | F | PASS | PASS | yes | unknown; recovered pass |
| 52581394866 `cav08-plan-bearboar-bear-reduced-04` | laptop | `3cb5f2ad` | `47080969` | 138.7 | `3371f30d` | M | PASS | PASS | yes | unknown; recovered pass |
| `cav07-bearboar-cold-bear-saveboth-01` | DATA | `d13edc5f` | `8f5dc7ab` | 141.0 | - | of `cav07-plan-bearboar-bear-saveboth-01`, `5e8adf37` | PASS | PASS | yes | PASS |
| `cav07-plan-bearboar-bear-saveboth-01` | DATA | `d13edc5f` | `8f5dc7ab` | 71.8 | `9870a394` | F | PASS | PASS | yes | PASS |
| `cav07-plan-mammoth-rear-large-01` | DATA | `7ac0b6eb` | `96b13957` | 100.0 | `7cf51054` | F | PASS | PASS | yes | PASS |
| `cav08-bearboar-cold-bear-savepairs-02` | DATA | `ef99faa8` | `37441889` | 71.8 | - | of `cav08-plan-bearboar-bear-savepairs-02`, `ce4cc971` | PASS | PASS | yes | PASS |
| `cav08-bearboar-cold-bear-savepaused-03` | DATA | `d13edc5f` | `8f5dc7ab` | - | - | of `cav08-plan-bearboar-bear-savepaused-03`, `57988a83` | not started | not reached | yes | FAIL |
| `cav08-bearboar-cold-bear-savepaused-03b` | DATA | `d13edc5f` | `8f5dc7ab` | 65.1 | - | of `cav08-plan-bearboar-bear-savepaused-03`, `57988a83` | PASS | PASS | yes | PASS |
| `cav08-bearboar-cold-bear-saveturns-01` | DATA | `2fdb43d5` | `ad9cab55` | 108.7 | - | of `cav08-plan-bearboar-bear-saveturns-01`, `c9f109c8` | FAIL | not reached | yes | FAIL |
| `cav08-bearboar-cold-bear-saveturns-02` | DATA | `1e810b46` | `253ccc1f` | 108.4 | - | of `cav08-plan-bearboar-bear-saveturns-02`, `68375297` | FAIL | not reached | yes | FAIL |
| `cav08-bearboar-cold-bear-saveturns-03` | DATA | `d13edc5f` | `8f5dc7ab` | 65.1 | - | of `cav08-plan-bearboar-bear-saveturns-03`, `8abec947` | PASS | PASS | yes | PASS |
| `cav08-plan-bearboar-bear-reduced-01` | DATA | `ef99faa8` | `37441889` | 127.6 | `34403671` | M | PASS | FAIL, later accepted | yes | FAIL |
| `cav08-plan-bearboar-bear-savepairs-01` | DATA | `9722fc1d` | `e5bbde37` | 78.1 | `ca67fedc` | M | PASS | FAIL | yes | FAIL |
| `cav08-plan-bearboar-bear-savepairs-02` | DATA | `ef99faa8` | `37441889` | 88.9 | `4bce2545` | M | PASS | PASS | yes | PASS |
| `cav08-plan-bearboar-bear-savepaused-01` | DATA | `2fdb43d5` | `ad9cab55` | 96.6 | `7ce53dcd` | M | PASS | FAIL, later accepted | yes | FAIL |
| `cav08-plan-bearboar-bear-savepaused-03` | DATA | `d13edc5f` | `8f5dc7ab` | 111.6 | `7ce53dcd` | M | PASS | PASS | yes | PASS |
| `cav08-plan-bearboar-bear-saveturns-01` | DATA | `2fdb43d5` | `ad9cab55` | 131.1 | `e1dabea8` | M | PASS | PASS | yes | PASS |
| `cav08-plan-bearboar-bear-saveturns-02` | DATA | `1e810b46` | `253ccc1f` | 116.0 | `e1dabea8` | M | PASS | PASS | yes | PASS |
| `cav08-plan-bearboar-bear-saveturns-03` | DATA | `d13edc5f` | `8f5dc7ab` | 104.1 | `e1dabea8` | M | PASS | PASS | yes | PASS |
| `cav08-plan-horse-fades-01` | DATA | `8630e04f` | `33e60fd9` | 163.1 | `52ba62c7` | F | PASS | PASS | Mods and saves by the recovery; settings kept | FAIL |
| `cav08-plan-horse-rear-large-01` | DATA | `7ac0b6eb` | `96b13957` | 94.4 | `fe5036fe` | F | PASS | PASS | yes | PASS |
| `cav08-plan-small-enlarged-01` | DATA | `2fdb43d5` | `ad9cab55` | 275.1 | `97e50ffa` | F | PASS | FAIL | yes | FAIL |

**Older releases, only for comparison.** Three DATA runs of the releases before this change. They say nothing about resized riders and count for nothing above; the same plans were played on this branch as `horse-rear` (52741502047) and `small-saddles` (52766289378).

| Run | Release and branch | Played | Commit | DLL | Seconds | Plan | Save | Game / reader | Verdict |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `cav08-plan-horse-held-01` | 0.3.4, `codex/mounted-combat-release-0.3.4` | 28 December | `ab990e1f` | `18442cd9` | 133.0 | `dd601367` | F | PASS / PASS | PASS |
| `cav08-plan-horse-rear-01` | 0.3.4, `codex/mounted-combat-release-0.3.4` | 28 December | `ab990e1f` | `18442cd9` | 99.9 | `33fc8f83` | F | PASS / PASS | PASS |
| `cav08-plan-small-saddles-04` | 0.3.2, `codex/mounted-combat-release-0.3.2` | 27 December | `97b2255e` | `0df73da1` | 115.9 | `384fd30c` | F | PASS / PASS | PASS |

*Seat of the Large rider.* Hips above the back, in the mount's own measure: Horse 0.368 (Medium on Large 0.392), Mammoth 0.369 (0.375); the knees bend by the same 101.5 and 92.2 degrees. On the Horse the boots lie up to 0.136 m in the coat, 0.110 m at the ordinary size, with a rider drawn 1.5 times as large.
*What looks odd and is older.* A **Medium** rider on a Huge mount has nearly straight legs (136.8 degrees and more) and looks as if standing. It is that of 0.3.4 (`ab990e1f`: the same 136.8) and noted for the Horse in [Growing mounts](docs/GROWING-MOUNTS.md); not changed here. The laptop kept 17 of the pictures of each growth run, and in several a rock hides the far side.

**Not played:** a Gargantuan rider on a Colossal mount, which no fixture makes (offline over all sizes, `SmallProfilePolicyTests`); a spell cast by hand, since the plans give the timed buff itself; more than two pairs in such a save (offline, `scripts/chunk7/Test-Chunk7SixPairArchiveAdapter.ps1`, 51 of 51).

**Checks on `ef99faa8`.** Whole plan suite 30,963 of 30,963 (six parts at below-normal priority, 2,466 s, each of the 1,125 keyed cases once); unit tests 1,838; compiled probe 180; package validation 13; dwarf reload 164, closing saves 385, roof 28, growing mounts 146, walk reader 148, party reader 280. On `a55259f7`: resized riders 444. The Candidate gate and the final review of the records commit are named in the pull request.

**Checks on `7ac0b6eb`.** Whole plan suite 30,543 of 30,543 (six parts at low priority, 3,053 s, every keyed case once); unit tests 1,838; interaction test 629; related readers and seats: saddles 136, seat attachment 42, growing mounts 146, walk reader 148, walk route 31, resized riders 253, closing saves 385, left-handed 160, dwarf reload 164, plan steps 6,323, deferred save wait and mode lease, all without a failure.

*Test time on DATA.* The owner raised the allowance of `resized-riders-20261229` from 90 to 300 minutes on 30 December 2026; the change is in the ledger (`allowanceAdjustments`), nothing already spent was taken off. Used when this was written: 123.0 minutes.

**Codex on the two strike plans.** Direct round 22 (`f029956a`) found R22-F1: my reader took the distance before the order waited for its action, so an enemy that walked inside the reach meanwhile would have passed. Reproduced; the verdict now rests on the click, the blow and the state after it, 83 offline cases on both animals. Round 23 (`7ac0b6eb`): fixed, no findings, both plans admitted to the game.

**Codex on the plans the final review asked for.** Six direct rounds on diagnostics, plans and readers, no gameplay finding: round 24 (`6b7fe492`) seven findings, 25 (`78d1e477`) three, 26 (`9722fc1d`) passed with one optional remark, 27 (`f6cd9009`) one, because my new plan step made 29 step kinds and the vocabulary check still asked for 28; 28 (`ef99faa8`) passed. 29 (`a55259f7`, the rule for long frames) passed; Codex got both verdicts on the unchanged record again and found the rejudgment justified without another game. Every finding was right and is corrected.

**The final review through the controller.** Round 4 (`0067d505`) asked for five things, R4-F1 to R4-F5. Round 5 (`25a180b2`) found no fault in the game's behaviour and closed R4-F2 (two pairs, one lost), R4-F3 (both sizes at once) and R4-F4 (refused mounts). It kept R4-F1, because the owner's decision about the settings stood here only in my words, and R4-F5, because my table called launcher failures reader failures, left out two laptop runs and spoke of a click on a Giant Centipede that never was. All three points were right; they are corrected above, from the same records and without another game. Round 6 (`397bdf26`) closed R4-F1 and found one more mistake in my table: three DATA runs of the releases 0.3.2 and 0.3.4 counted as runs of this branch. They stand apart now.

**What went wrong on the way,** besides the failed runs below: the plan suite on `d13edc5f` failed 12 checks at first, because my starter handed Windows PowerShell the module path of PowerShell 7 and `Get-FileHash` was missing; with a clean environment 30,309 of 30,309, 2,472 s. On `7ac0b6eb` the interaction test once gave 622 passed, 7 failed, each with "no end after 60 s": it ran at low priority beside the plan suite and took 430 s instead of about 232. The two groups alone, same binary, 14 of 14 in 6 s each; the whole test again in quiet 629 of 629 in 176 s.

## How it came about

**Movement question: answered by the game, a real fault.** A Mount order stores its stopping distance once, at the click, and the walking
agent keeps a copy; the final check uses the bodies as they are. OLD LAPTOP run 52548734331 (`horse-fades`, commit `31ba5ffe`, mounting still that of
`4967787e`, real time, out of combat, lane of 10 m, Huge Horse of radius 1.3636 m):

| Walk | Rider at the click, at the end | Distance kept | Stopped at | Allowed | Outcome |
| --- | --- | --- | --- | --- | --- |
| Medium throughout | Medium, Medium | 3.3136 m | 3.2242 m | 3.3636 m | mounted |
| Enlarge Person lasts | Large, Large | 3.5712 m | 3.5033 m | 3.6212 m | mounted |
| Animal Growth ends on the way (Horse Large) | Large, Large | 3.5712 m | 3.5449 m | none | the game ended the order for the size, unacted |
| a fresh order after it | Large, Large | 3.5712 m | 3.5395 m | 3.6212 m | mounted |
| **Enlarge Person ends on the way** | Large, Medium | **3.5712 m** | **3.4912 m** | **3.3636 m** | **refused: "Move next to your companion before mounting."** |

The path led to the Horse itself, which stood still in plain sight, and the rider kept the one order: only the kept distance was wrong. No action
was charged in any of them. Primary verdict of the run `unknown` (GitHub kept no copy), recovered from the laptop `test-failed`; installation, saves and settings verified as
before. The reader of that commit also refused four sound walks, because the rider faces away at first and turns about in a loop of 0.37 m. The present reader
bounds that turn apart, and of the same record refuses only the last walk.

**Correction.** When a buff on the rider or the companion begins or ends, a Mount order that has not begun gets the distance of the bodies as they now are, if that is
shorter (`NativeMountedControlService.MountApproach.cs`). His present way may then end short of the new distance, and the game calls that an interruption if it has given its
walker the new distance in the meantime, which it does as soon as it looks for a new path after a change of the navigation tiles. The order therefore remembers, by the game's
own number, the paths it had when it was shortened, each with its distance. The end of such a path within that distance is an arrival: the order stays, and its next tick asks
the game for the rest of the way (`NativeMountedApproachInterruption.cs`). Where the walker is, is asked of his model, as the game has just asked it: his recorded position is still that of
the step before. The end of any later path, a walker who is stuck and an end farther off are interruptions as before. Nothing is asked in ordinary frames; an order whose bodies do not shrink is untouched; the final check, costs and target stay as they
were. **Not in a turn:** there the game gives an order one path only, and would end the order and empty the queue at its end. The clock of effects stands still during a turn,
so no effect runs out on such a walk; one taken away in another way in that moment still leads to the refusal above.

**The corrected walk in the game: mounted. The run as a whole is a FAIL, because DATA's settings were not proven restored.** DATA run `cav08-plan-horse-fades-01` (commit
`8630e04f`, package `a2f3b9da...`, DLL `33e60fd9...`, same plan and lane), game verdict PASS, accepted by the plan's whole reader:

| Walk | Distance kept, then | Stopped at | Allowed | Outcome |
| --- | --- | --- | --- | --- |
| Medium throughout | 3.3136 m | 3.2140 m | 3.3636 m | mounted |
| Enlarge Person lasts | 3.5712 m | 3.5644 m | 3.6212 m | mounted |
| Animal Growth ends on the way (Horse Large) | 3.5712 m, 3.1076 m | 3.0339 m | none | the game ended the order for the size, unacted |
| a fresh order after it | 3.5712 m | 3.5068 m | 3.6212 m | mounted |
| **Enlarge Person ends on the way** | 3.5712 m, **3.3136 m** | **3.2575 m** | 3.3636 m | **mounted, with the one order** |

The launcher's verdict is FAIL ("UMM parameters include an unrelated change"), and it kept its lock until the recovery the owner allowed (see the reconciliation above). Mods and saves came back with identical digests. The mod loader's
`Params.xml` had been cut down to two entries by another project's tests that morning (its session confirms this and has the earlier file); this run's loader added
the other installed mods again, which the guard rightly does not know. Nothing was repaired by hand; the choice is the owner's. The walking code of this run is the version
before walk-fix round 3, so the final build has to walk again.

**In a turn a timed effect cannot run out on the way: the game's clock stands still.** OLD LAPTOP run 52572424412 (`horse-fades-tb`, `5e6e29b5`, DLL `8904af10...`): primary `unknown` (GitHub kept
no copy), recovered `pass`, by the game and the reader; installation, mod loader and turn setting verified as before. It is the third try of this plan; the two before it failed by mistakes of the plan, below.

| Order in the rider's turn, 6.5 m to the grown Horse | Game time from click to delivery | Stopped at, allowed | Result |
| --- | --- | --- | --- |
| Medium rider | 0 s | 3.2382 m, 3.3636 m | mounted; 3 s for the order and 1.607 s walked |
| Large, 1.0 s of Enlarge Person left | **0 s, the 1.0 s are still there** | 3.5060 m, 3.6212 m | mounted, still Large |
| Large, the effect taken away by the test on the way | 0 s | 3.5468 m, 3.3636 m | refused, "Move next to your companion before mounting."; the move action is spent |

The stops are those of the last look before the rider was seated; an earlier version of this table gave the 1.171 m of the seated rider (found by Codex, round 7). The third order is a made-up boundary, which the timer cannot reach. An order in a turn keeps the distance of its click, on purpose; no change is made for turns.

**The walk to a Huge Mammoth works; the plan had asked for too much.** OLD LAPTOP run 52575800955 (`mammoth-fades`, `5e6e29b5`, the laptop's own mods): primary `unknown`, recovered `test-failed`; the game's own
part passed. Enlarge Person held: kept 3.8146 m, mounted. Enlarge Person ended on the way at 8.0 m: the order went from 3.8146 m to 3.557 m (allowed 3.607 m), was delivered at 3.5414 m and mounted (1.298 m is the seated rider, not the stop). The reader refused both as "Not exercised", because
the plan wanted more than 3.9 m, the point from which the game searches its path in another way. I had assumed a body of 2.066 m; it is 1.607 m. No supported pair reaches that search, so nothing is claimed about it. The plan now asks for
more than the 3.57 m of the Huge Horse. The same evidence, unchanged: refused by the readers of `5e6e29b5`, accepted with the corrected assertion.

**The second turn-based run did not walk either: a mistake of the plan's setup.** OLD LAPTOP run 52563603264 (`horse-fades-tb`, `6bf069ee`, package `788c5bd0...`, DLL `70bd5a88...`): primary
`unknown` (GitHub kept no copy), recovered `test-failed`, the game's own part passed; installation, mod loader and turn setting verified as before. All three orders mounted, each with one order and one
move action, but the rider had been put at the start of the lane by changing only the recorded position. In its own turn a unit's model does not follow that, and the game starts every way at the model: 6.5 m took 0.04 s.
So nothing is decided about sizes. Two things were seen: no game time passed between click and delivery (Enlarge Person kept its 1.0 s), and the companion, mounted before its own turn of the round, began
that turn with the rider's, once, which ended the 2.4 s it still owed from the surprise round. That is the game's own start of a turn, and the reader had not allowed for it. The plan now places the model too, the recorder
notes where the model stands and the reader refuses a walk whose model stood elsewhere.

**The turn-based run failed by a mistake in its plan and says nothing about sizes.** OLD LAPTOP run 52551929663 (`horse-fades-tb`, `31ba5ffe`): primary `unknown` (GitHub kept
no copy), recovered from the laptop `test-failed`; installation, saves and settings verified as before. The plan gave its first order in the surprise round. The game allows
one move action there, counts it as used after the first step, and so ended the Medium rider's order after 0.04 s of walking with "The rider has no Move action available to
mount."; the later Dismount step then found no pair. The two walks with a changed size never ran. The plan now lets the surprise round pass, the recorder notes whose turn it is
and whether it is a surprise, and the declared limit in a turn is expected as a refusal. Seen on the way and left alone: Mount is offered from afar in a surprise round although
the walk uses up the only action.

**Codex reviews of the correction (`78f5d34a`, `fd1fe763`, `8630e04f`, `6bf069ee`): changes required, five findings, one of which came back once, all right.** Round 4 verified the repair of R3-F1.

| Finding | Correction |
| --- | --- |
| walk-fix R1-F1: the walker was given the shorter distance too, so the end of his path counted as an interruption and cancelled the order; in a turn the queue was lost as well | The walker is no longer given anything, and orders in a turn are left alone. `Test-MountApproachRoute.ps1` compiles the production files against the game's own branches, with a second order queued. |
| walk-fix R1-F1 again: the game itself gives the walker the new distance when it renews his path, and the former path may end before the renewed one arrives | Two repairs had relied on the walker's copy of the distance. The third does not: it judges the end of the way by the order's former distance, as above. The model now renews paths as the game does; the review's sequence fails without this part, and passes for every moment of the renewal with up to six frames to the next path. |
| walk-fix R3-F1: any end within the former distance was forgiven once, also that of a new path that is really blocked, and a walker who is stuck | The exception belongs to the paths the order had when it was shortened, known by number, and never to a stuck walker. The version reviewed fails three of the new cases: a blocked renewed path (whether or not the obstacle then goes, with the path object used again), a stuck walker, a queued order that had no path yet. |
| walk-fix R4-F1: the end of the former way was judged by the rider's recorded position, one step old at that moment, so a long last step (58 ms) across the former distance still cancelled the order | The model's place against the walk's own goal, as in the game's own comparison. The test now writes the position after the callback, as the game does, and walks with five lengths of step and eight starts; the version reviewed fails it. |
| walk-fix R4-F2: the case of an obstacle that goes away could not see one attempt too many | The obstacle now goes in the moment of the first real interruption, and the order has to end there and then. A version that forgives one end too many fails it. |
| walk-fix R1-F2: the check of a clear lane left out the corner between the first turn and the rest of the way | The whole way may cost half a metre, that corner included, and has to be straight after its first half metre. The review's detour (1.05 m) is refused; the five recorded walks (up to 0.37 m) are accepted. |

| Command | Result |
| --- | --- |
| `powershell -File scripts/Test-MountApproachReader.ps1` | 148 of 148: sound records accepted, unsound ones refused, among them the predicted failure; the validator of the new plan step; the recorder's wait and hooks; the outer result reader's own statements on whole records. Made-up evidence, no game. |
| `powershell -File scripts/Test-MountApproachRoute.ps1` | 31 of 31: eighteen cases, among them 76 moments of the change with five waits for the next path each and 76 moments of a renewal of the path, and thirteen parts of the correction taken away, each noticed. |
| `KingmakerMountedCombat.Tests.exe` | 1,828 of 1,828, among them a walk with a body shrinking at any moment (1,296 pairs of sizes, 26 moments each); without the correction the same walk repeats the recorded refusal. |
| `powershell -File scripts/Validate-Source.ps1` | 163 of 163. |
| `powershell -File scripts/Test-ResizedRiderPlans.ps1` | 51 of 51: the readers of the three seat and save plans below, each with one defect at a time. |
| `powershell -File scripts/Test-ClosingSaveReader.ps1` | 227 of 227: the readers of the two saves in a fight and of their loading runs, each with one defect at a time, many of them wrong in the same way in both processes; both orders of initiative; the made-up records have the very fields the recorder writes; the plans' own gates; the exact count of control orders. |
| `powershell -File scripts/Test-ClosingModeLease.ps1` | 46 of 46: the combat mode lent to a loading run outlives the game's reading of its settings, with either preference; without the correction 21 of them fail. |

**Fifth round (`5e6e29b5`): the correction of the walk is verified, no open finding.** Five new findings, all in the experiment with the save, none in the mod; all right.

| Finding | Correction |
| --- | --- |
| walk-fix R5-F1: the game refuses a pause in a fight in turns (`Game.DoStartMode`), so the plan could never have reached its save | Two plans: `bearboar-bear-savepaused` in real time with the game's own pause, `bearboar-bear-saveturns` in the rider's turn without one. The gates refuse either in the other mode, the reader a wait that is not paused. |
| walk-fix R5-F2: the growth ended after the product had already decided on the save | It ends in the frame of the request, before it. The record holds what that first decision waited for (new read-only `LastSaveWaitBlocker`), the one dismount with its trigger, and the release into the writing; any other blocker, order or moment is refused. |
| walk-fix R5-F3: the reader demanded that nothing be registered any more, but in turns the ended pair stays registered until its round is over | Exactly that pair is asked for, by name, generation and state, in the saved and in the loaded fight, and nobody once the round is over. In real time nobody at once. |
| walk-fix R5-F4: the outer reader counted a Dismount order that this plan never gives | One Mount and no Dismount for these two plans, exactly; other plans keep theirs. |
| walk-fix R5-F5: a round that is wrong in both processes would have passed, and the made-up sound record gave the Bear a second turn | Each round is held against its own saved fight: the rider goes on with what was left, everybody else has one turn, the Bear none in the round of the split and at most one in the next. |

**Sixth round (`3cb5f2ad`): R5-F1, F2 and F4 verified, the walk unchanged.** Four findings, all in the experiment with the save, none in the mod; all right.

| Finding | Correction |
| --- | --- |
| walk-fix R6-F1: a load makes the game read its settings again, which forgets the lent combat mode, and the saved fight would then be refused | The lent mode is put back in that very place, as for the older save scenarios, only for this loading run and only while it is lent; an error fails the run and does not reach the game; nothing is saved. A lost mode stops the run before the fight is restored. |
| walk-fix R5-F3 again: the last look of the loading run did not record the registered pairs its reader asks for, and a pair replaced after the first look would have passed | It records them. From the first look on the pair is held to its own id and generation. A test compares the fields of the made-up records with those the recorder writes. |
| walk-fix R5-F5 again: an extra native preparation without a turn, a turn for somebody outside the fight or one shifted by a round could pass | The turns must be exactly those the saved order owes, by the game's own rule. The game's own announcements are recorded from before the save and from before the load: one preparation and one start for each turn that begins, none for anybody else. What everybody owes is compared too, also at the end of the rider's turn. |
| walk-fix R6-F2: the seven seconds in real time accepted actions given back early or never running off, and looked only at the pair | Everybody in the fight, in every frame, against the values at the start and the game's own rules and clock (0.1 s for the whole time). A clock may rise only by an announced action or reaction and by its very cost; new rounds and the six seconds of each round are held as well. |

Walk-fix round 7 on `9d164cb2` verified R6-F1 and R5-F3, rejected the repairs of R5-F5 and R6-F2 and found R7-F1. The two rejected ones had been repaired twice, so the way of checking was changed instead of repaired a third time:

| Finding | Correction |
| --- | --- |
| walk-fix R6-F2 again: an attack that came before the last one was paid for passed with its own price, and a reaction back one look late was refused | No price is worked out any more. Nobody has an order, the party's AI is off and the enemy's brain asleep, and both are saved so: any action or reaction after the save makes the run "Not exercised". Every clock is then a function of the save and of the time since, with 0.1 s on both sides of a boundary, also across the load. |
| walk-fix R5-F5 again: an action or reaction lost between a turn's start and its input passed if both processes lost it, and the clocks of the fight were not read | One account of everybody's debts and reactions from the saved turn to the rider's next one: at each turn's start, at its input and at its end. The start of the fight, of the round and of the turn, the time gone and the rest of the round are read from the save, from the load and at each turn's start. The made-up rounds are played out step by step by a second piece of code. |
| walk-fix R7-F1: the tables of the walks in a turn and to the Mammoth gave the place of the seated rider as the stop | Corrected above from the same records: 3.2382 m, 3.5060 m and 3.5414 m. No verdict changes. |

A loaded fight that comes back paused is now let go on after its first look; the run would have waited for the ordinary mode for ever. `Test-ClosingSaveReader.ps1`: 262 cases, 22 s.

Walk-fix round 8 on `87a45168` verified R6-F2 and R7-F1, rejected the repair of R5-F5 once more and found R8-F1. Both concern the reader of the two save runs; the walking correction stays verified:

| Finding | What was done |
| --- | --- |
| walk-fix R5-F5, third time: nobody asked whether the next fighter's turn was due, and the made-up sound record itself let the Bear begin too early | The run now also looks at the fight between two turns, where a turn's cost is written and not yet run off. The next turn has to begin when the fighter's initiative and the longer of its standard and move action have run off (`GetTimeToNextTurn`), 0.05 s either way. The made-up rounds are worked out by the same rule of the game in separate code. Refused: the rider, the Bear or the enemy too early or too late, also when both processes agree. |
| walk-fix R8-F1: in real time a load could forget the rider's blow of this round | Prepared, hit and number of blows are compared for everybody through the wait, over the load and as it settles. Only a new round of the fighter's own, announced by the game and due by its clocks, may clear them. A save without a counted blow of the rider is "Not exercised". |

`Test-ClosingSaveReader.ps1`: 287 cases. `Test-ResizedRiderPlans.ps1`: 60 cases.

Walk-fix round 9 on `3fa7a6fa` verified R8-F1, rejected R5-F5 a fourth time and found three faults in the new test of the enlarged Halfling. No product code is concerned, and no game had been played with any of it:

| Finding | What was done |
| --- | --- |
| walk-fix R5-F5: what the Bear had to pay at the end of the rider's turn was read from what it had paid | It now follows from the saved record alone: whether the product holds the Bear's part of that turn (the current boundary and the partner's context). With it 6, 3 and 6 s are due, without it nothing; anything else is refused, also when both processes agree. A turn's wait is counted from the end of the turn before, so time that passes before the look between the turns counts as well. |
| walk-fix R9-F1: nobody would have looked at the control ride; its first observation only starts the looking | The control now has a first look of its own, and it comes before Enlarge Person, so that Halfling really was never enlarged. When a seat is looked at is a small class of its own (`PlanSeatSampling`); the offline test plays the plan's own steps through it and refuses the plan as it was. |
| walk-fix R9-F2: the new way of measuring reached the Riding Dog in every plan and left out the Horse in this one | It holds in `small-enlarged` only, for the Dog and both Horses, each from its live saddle. Every other plan measures as before. A saddle that is not found is a fault. |
| walk-fix R9-F3: the deeper limit was given by name | The run first looks at the Dog at its own size. The limit is 0.10 m times the growth it then measures, for the Dog alone, and only while knee, shin and ankle stay outside the skin in every frame. In run 52587019042 they did (0.0), and only the toe lay 0.1206 m deep. (Withdrawn after R14-F1, above.) |

`Test-ClosingSaveReader.ps1`: 297 cases. `Test-ResizedRiderPlans.ps1`: 81 cases.

Walk-fix round 10 on `d28083c3` verified R9-F1, R9-F2 and R9-F3 and rejected R5-F5 once more, in one point:

| Finding | What was done |
| --- | --- |
| walk-fix R5-F5: the dismount itself could lose the Bear's part of the turn, and both processes would then agree on too small a cost | Not another field but the whole: every value of the product's own record of the pair's turn has to be the same before the save was asked for, in the saved and in the loaded fight. The dismount may only mark the pair as split, hold the Bear back for this round and note what was spent by then. The run that saves and the run that loads both check it. Only the pointer's choices and the time a turn waited for its end are left out. |

`Test-ClosingSaveReader.ps1`: 316 cases. The mod's DLL is the same as that of `d28083c3`.

Walk-fix round 11 on `6b7ef0d5` verified R5-F5 at last and found its neighbour:

| Finding | What was done |
| --- | --- |
| walk-fix R11-F1: with one initiative for two, the dismount could exchange them, and somebody would lose a turn in both processes | The same comparison now covers the whole saved fight: the order, everybody's own state and movement, whose turn it is, the pair's part. It holds from before the save to the commit, from there to the load, and as the load settles; in real time through the paused wait. Left out are only the clocks (compared by themselves), what follows from places and sizes, the AI's own timing and the pointer's choices. |

`Test-ClosingSaveReader.ps1`: 333 cases.

Walk-fix round 12 on `4bb7d723` verified R11-F1. It and the whole plan suite each found a defect in the diagnostics, not in the mod's behaviour:

| Finding | What was done |
| --- | --- |
| walk-fix R12-F1: under the game's JSON defaults the recorder would have written every saved fight as `{"$id":"1"}` | `ClosingFightRecord` converts it with the archive's own serializer. The test now sends every made-up fight through the mod's own class and that very conversion, with such defaults installed, and shows that the bare one loses it. |
| Found beside it: after a load in real time the last look could fall into an enemy's blow, where a fight cannot be written down, and end the run | That look waits for the space between two actions, as the three others do. |
| The plan suite on `d28083c3` stopped in all six parts at `cav05-plan-sword-l20`: the offline worlds make the host without its constructor, so the seat sampler of round 9 was missing | `PlanTick` allows for that. The plan crashes without the change and plays with it. The game itself was never affected. |

`Test-ClosingSaveReader.ps1`: 339 cases; its fight in real time now has only what the mod saves there.

Walk-fix round 13 on `2fdb43d5` verified R12-F1 and passed the checkpoint: no findings, no gap that has to be closed before the save plans and `small-enlarged` are played. These thirteen are direct supplemental reviews; the enrolled `final` checkpoint is still to come.

The whole plan suite passed on `2fdb43d5` in six parts: 30,309 checks, none failed, every one of the 1,125 keyed parts run once, 2,988 s.

**First games on `2fdb43d5`, 29 December 2026, DATA** (package `99db35b9...`, DLL `ad9cab55...`). After each one Mods, saves, mod-loader settings and game profile were as before the run.

| Run | Game | Reader of `2fdb43d5` | Reader now | What it shows |
| --- | --- | --- | --- | --- |
| `cav08-plan-bearboar-bear-savepaused-01` | PASS | **FAIL** | accepted | In real time and paused, the save waited for one ordinary dismount. No action, reaction or clock changed. |
| `cav08-plan-bearboar-bear-saveturns-01` | PASS | PASS | accepted | The same in the rider's own turn, and the round after it. |
| `cav08-bearboar-cold-bear-saveturns-01` | **FAIL** | **FAIL** | the load agrees with the save; the run has no end | Loaded in a fresh process: the same round and turn, on foot, the spent attack still spent, no stale pair, the same turns up to the rider's next one. Then the test kills its enemy, and the fight did not end within 40 s. |
| `cav08-plan-small-enlarged-01` | PASS | **FAIL** | **refused** | A visible fault: with both Halflings the right boot was buried in the Dog's saddle (below). An enlarged Halfling on the grown Riding Dog, the Horse and the grown Horse, beside one never enlarged on the same Dog. |

The verdicts of the runs stay as they are; the present reader only read their untouched records again.

**A gap in this change, found on 29 December by the seat's composite check:** since the walking correction (`aea6282a`) the mounted controls also hear of buffs. That is a change of the reviewed list of permanent event listeners, which must get
a new revision in the producer and in the reader of the repeated-world evidence; it had none. It is `kmc-global-subscribers-r3` now, from 0.3.7 on, and r2 stays readable for the releases 0.2.11 to 0.3.7. Diagnostic evidence only; no gameplay or save depends on it.

- *The paused save.* The dismount sets the rider down with the game's own `Translocate`, which bars reactions by and against him until the fight's next tick. A pause has none, so the save holds that mark. The reader now asks for exactly
  that mark on the rider, for nobody else's, and that it is gone once a loaded fight has settled.
- *The Halfling's hips.* They were judged from the middle of the Dog's coat, which wanders by itself: 0.077 from a rider who sat 0.007 off his seat (52157344563). Where the legs are judged from the live saddle the hips now are too, by the recorded
  distance from what the seat hangs from, with the same limit of 0.06. In 47 recorded seats the seated were at most 0.040 off it; riders set aside on purpose were 0.070 to 0.090 off (52244646862).
- *The boot: a fault in the seat, first judged wrongly.* I had called the pictures sound and raised the limit for the still look, because the boot of the Halfling who was **never enlarged** lay 0.0889 m in the coat of the Dog drawn 1.515 times
  as large. Codex round 14 (R14-F1) refused that, and was right: in the control and after the spell the right boot is out of sight in the saddle. The rider whose boot lay only 0.0518 m in the coat shows why depth did not tell: a boot between the
  saddle's flaps is hardly in the coat, and the saddle was never asked.
  - *Cause.* On the Riding Dog the feet had fixed places beside the hips, made for a Dog and a Halfling of their usual proportion. A Dog larger than its rider is wider than those places reach.
  - *Correction.* While the Dog is drawn larger for its rider than usual, each foot stays on the Dog where it rests at the edge of the ordinary size, and only rises from there, a little outward, until it stands on the leather or coat measured there. So a boot that is to be seen cannot sink into anything the Dog does under it, its bite included.
    Only when the leg cannot be spread so wide any more (about 1.16 times) does the foot come nearer to the hip, standing on the leather. The knee is never straighter than at the ordinary size. Up to 1.005 times nothing is refitted; that is judged from the two drawn sizes as they are, not from a rounded one. Seat, hips, place for the rules,
    saves, the other mounts and the usual proportion stay as they were.
  - *Two earlier forms were rejected, rightly.* They laid the legs over the saddle with the solver of the stock companions' saddles. Codex round 15 (`46267110`): it took the boot's size from the distance of the hip joints, which the game's idle clips bring from 0.117 to 0.039 m, so the boot sank again. Round 16 (`c7318dd5`): on sizes in
    between it gave up at its widest shin angle and returned a buried boot (35 % and 46 % hidden with the toes straight ahead or the boot as large as a rider still growing back; my test had used neither), and the leg jumped, 12 mm at the ordinary size and 77 mm in the first frame of an expiry (R16-F1). After two failed repairs that solver is no longer used here.
  - *Two forms of a raised foot were rejected too.* Round 17 (`727f20e2`): only a share of the lift on the way, so a boot to be seen could be hidden for some frames; and the rider's size rounded by itself, so the lift came back when both spells ended nine frames apart. Round 18 (`c40908ab`): the foot still slid inward with the shrinking leg,
    under higher leather, so poses at the limit went over it, two in the idle clip and four in the bite far over; and the leg moved up to 56 mm in one step, for which I had loosened my own test from 36 to 60 mm. That was wrong; the limit is 36 mm again.
  - *Tested offline:* every step the game takes in the four directions (30 Hz; Codex's poses at 60 Hz too) and both spells ending 1 to 20 frames apart, the four bodies, hips close and wide, upright and leaning, level and rolled backs, the boot as large as the rider. A boot to be seen at the ordinary size is to be seen at every step, one that the released seat hides
    is never hidden more than 2 points in a hundred further and is out from 1.205 times on. Foot and knee move at most 36 mm in one step on a level back and 40 mm on a rolled one. A lift too fast, too slow, not held in place, a straight knee and a rounded size each make the test fail.
  - *On the installed Dog and saddle,* 60 moments of all its clips, three leans, three hip distances, the two Halflings in the four directions and the Gnomes with nearly the same values: no look hides a boot that the ordinary size shows. From 1.205 times on at most 6 % of a boot is covered, and a leg lies at most 0.015 m deep. In six looks of the bite a boot that is hidden anyway
    is hidden 2 to 7 points further.
  - *Seen on the way, not changed here:* at the usual proportion the closing hip joints hide more than a quarter of a Halfling's boot in 3 to 8 % of the looks, and the saddles of the stock companions take the boot's size from the hip joints too. Both are in the released mod.
  - *Check.* The plan now counts, for each boot, the points that lie 2 cm or more under coat or leather, in the still looks and through the whole change; on the Dog no more than a quarter may. Every look of the ride has to have had a saddle, a coat and both boots to measure (Codex round 15, R15-F1: a look without the saddle had counted as a clean one). The raised depth limits, that of the ride from round 9 too, are gone.
    While a body changes its size the plan looks in every drawn frame, not in every sixth, and at least ten such looks are wanted on the Dog. A record without these counts is refused, so the old run cannot earn a clean verdict.
  - *Review and first look in the game.* Codex round 19 on `1e810b46`: R14-F1 and R18-F1 verified, no findings, the plan and the save plans may be played. OLD LAPTOP run 52676898056 (`small-enlarged`, `1e810b46`): primary `unknown` (GitHub kept no copy), recovered **`test-failed`**. The Halfling who was never enlarged
    mounted the grown Dog; in the still look none of the 83 and 80 points of the boots was covered, and in the pictures both boots stand on the saddle. Then the test ended itself: it waits 25 seconds of the game, and gave them 40 of the clock. The measuring held the laptop at 17 frames a second, so they did not fit. The ride and the change of size were not seen in that run; they are since 52690198734, at the top.
    The boots are now asked only against the faces near them (a test compares that with all faces, exactly), and the ride and the three waits for the end of the spell have 120 seconds of the clock. No limit that judges anything has changed.
- *The fight that did not end: a fault of the mod, older than this change.* On `1e810b46` (package `abdec086...`, DLL `253ccc1f...`, DATA, all restored) `cav08-plan-bearboar-bear-saveturns-02` passed in the game and with the reader, and its loading run `cav08-bearboar-cold-bear-saveturns-02` ended like the first one: **`FAIL`**, the fight still on 40 s after its only enemy had died. This time it wrote down why:
  the enemy's group was in combat with nobody left in it, and the game ends a fight in turns only when no enemy group is.
  - *Cause.* A group counts its fighters. After a load the mod gives every fighter back its place in the fight (`NativeCombatActorPersistence.RestoreActor`, `JoinCombat`) before the game has put it into a group. `JoinCombat` marks the unit as fighting and only then asks for its group; the unit enters it there, is counted as a fighter, and is counted again. The game's own join always asks for the group first.
  - *Effect in play.* A fight in turns, saved with a mounted pair in it and loaded, is not over when the last enemy falls; turns go on until the party leaves combat by itself between them. The code is from 20 September 2026 (`9a669379c`), so released versions have it. It has nothing to do with sizes.
  - *Correction.* The unit is put into its group before it joins. Offline, with the game's own units, groups and turns (`Restart.LoadedFightEnds`): before, the party counted 4 for 2 fighters; now everybody once, and the fight ends with its last enemy, as one that was never loaded does. The loading run writes the count down and its reader refuses any other. Seen in the game since, on `d13edc5f`: the table at the top.
  - *Two offline tests did not compile.* `Test-ClosingSaveReader.ps1` and `Test-PersistenceData.ps1` compile the pose file without the one that holds the bound of the ordinary size, which it has used since `d6dd310d`; some 25 scripts do. It has its own constant again, held to the other by a test.
- *Codex round 20 on `7b9c7152` (merge with `main` `b7e70526`), one finding, R20-F1.* The fight's correction was accepted. The reader of the save in turns expected the next round in the saved order, but the game sorts every round anew, and between two with one initiative by the bonus, Dexterity, a random number and the hash of the object. The end of Animal Growth raises the Bear's bonus, so another party member with the same initiative may rightly change places with it. The run now writes bonus, Dexterity and hash down after the growth has ended, and the reader sorts by the game's rule: the saved order to the end of the saved round, the new one from the next. The old reader refused the rightful exchange and accepted the missing one; 26 new cases, 385 in all. The recorded runs hold no such tie and are judged as before.

**Rider and Bear shrunk together.** OLD LAPTOP run 52581394866 (`bearboar-bear-reduced`, `3cb5f2ad`): primary `unknown` (GitHub kept no copy), recovered `pass`, by the game and the reader. The Medium rider became Small as the Large Bear became
Medium: the same pair, the seat healthy, 8.98 m and 8.45 m ridden, grown back and shrunk again, one ordinary dismount, and refused at equal sizes. 17 of its 42 pictures are on DATA; the two looked at (side and front, Small on Medium) show seat, knees and boots in place.

**An enlarged Halfling: the pairs work, the test of the Dog's seat was wrong in two points.** OLD LAPTOP run 52587019042 (`small-enlarged`, `3cb5f2ad`): primary `unknown` (GitHub kept no copy), recovered `test-failed`; the game's own part passed.
On the grown Riding Dog, the Horse and the grown Horse the enlarged Halfling could choose Mount, kept the same pair as Enlarge Person ran out, and got off at its own size. The reader refused the Dog: "both legs were on one side in 5 frames".
The Dog's idle animation carries its back, saddle and rider up to 8 cm aside. The legs were measured from the place where the Dog stands; about the hips the knees are even (11 cm to each side), and the hips stay within 2.5 cm of what the seat hangs from. The other
mounts with a measured back are judged from it already (`9710690e`), the older fixed seats are not. In this plan the legs are now judged from the live saddle. The next check would have refused as well: a boot lay 0.1206 m under the skin, against 0.10 m. That limit was
made on a Dog of its own size (0.05 to 0.09 m in ten recorded rides); this one is drawn 1/0.66 times as large, so its limit was made to grow with it (round 9). That was wrong and is withdrawn: see R14-F1 above. A Halfling who was never enlarged now rides the same grown Dog in the same run, as the control. The old
record cannot be judged again, for the count of frames was made in the game: the plan has to run again. No product code is involved.

The lock that run `cav08-plan-horse-fades-01` had left on DATA was released on 2026-12-29 by the owner's order, with `Recover-KingmakerRuntimeTransaction.ps1` (PASS; Mods and saves as before the run). The present `Params.xml` and game settings were kept, as the owner chose.

Found besides (the review's open question): the end of Animal Growth takes Constitution and with it hit points, so the Bear's hit points may fall; a hurt is now told by the damage.

Main at `b543a9a6` (0.3.7) is merged in. **New plans, not yet run in the game:** `bearboar-bear-reduced` (a human reduced while the Bear shrinks: the pair rides on without the saddle, and gets off at both
sizes), `small-enlarged` (an enlarged Halfling on a grown Riding Dog, on the Horse and on a grown Horse), `bearboar-bear-saveboth` (a save with both
effects; loaded again, the Bear shrinks to the size of its rider), `bearboar-bear-savepaused` and `bearboar-bear-saveturns` (a fight in real time and paused, and one in
turns, after the rider's attack: Animal Growth ends in the frame in which the save is asked for; the save has to wait for one ordinary dismount, and the loaded fight has to go on as the saved one did). `bearboar-bear-saveboth` needs an installation that adds growth up.

**First Codex review of the experiment (`e358dd70`): changes required, five findings, all in the recorder and its readers.** All five were right.
Mounting itself is still that of `4967787e`.

| Finding | Correction |
| --- | --- |
| R1-F1: a run could pass without any walking under the effect | The last row with the effect must show the rider at least 0.3 m on the way, moving, the order pending; the next row shows it gone; the game's own removal event lies between the two frames. |
| R1-F2: rows were matched by rider and companion only | The recorder keeps the admitted order (command, control, rider, companion, generation) and who holds the Move slot. A delivery or refusal counts only from that order's own ability process. |
| R1-F3: the wait ended with the command, not its delivery | It now waits for that ability process to end, or for an end without one. A wait that gives up still writes its rows and takes the hooks back. |
| R1-F4: any cancelled order passed as a size refusal, and the outer reader rejected a real one | Accepted are only the game's own target check ending the begun order, or its delivery refused, each with the size rule's words. `Test-RuntimeGameResult.ps1` now takes the exact rejected count from the plan's own check, which is zero without a late order. |
| R1-F5: walking and the Mount action were not told apart | In a turn the walk must cost exactly the turn's own time moved and the order exactly one move action (3 s). Out of combat both cost nothing. Other actions and the companion pay nothing. |

**Second Codex review (`21217894`): the five corrections verified, three new findings, again only in the recorder and its readers.**

| Finding | Correction |
| --- | --- |
| R2-F1: the hooks went on before the walk that takes them back had begun, so a plan stopped in between kept them | The walk makes the recorder itself. The test drives it through the plan runner's own `PlanFlatten` and ends the custody before and after its first frame. |
| R2-F2: the thinning of ordinary frames could leave out the walking just before the plan takes the effect away | The recorder keeps a row `held` in the frame of the removal, and the reader asks for it. Checked with the recorder's own cadence at 0.1219 m a frame. |
| R2-F3: the rejected count was compared with a measurement's tolerance | `Test-RuntimeGameResult.ps1` asks for a whole number first, so only the exact count is left. |

The whole plan suite passed on `21217894` in six parts: 5,848 distinct checks, none failed, 2,267 s. It has not been repeated for this correction, which leaves `Test-CavalierPlan.ps1` and `CavalierPlan.ps1` as they were.

**Sixth review of `3a3e8b97`.** The Horse and Mammoth growth checks accepted a mesh measurement fault and a companion
that had already shrunk at the final dismount. The reader now checks the mesh at each mounted observation and rejects
faults recorded between observations. On the extended growth run the same Huge animal must keep its scale on all three
axes through dismount. The separate held run still ends at Large. This round changes checks only.

**Sixth review checks.** Linux, PowerShell and Roslyn C# 7.3 on .NET 10. The temporary runners used stand-ins for
the game. No game, Windows build, save file or installation.

| Command | Result |
| --- | --- |
| `pwsh -NoProfile -File scripts/Test-GrowingMountReader.ps1` | Reproduced an ignored interval fault (11.30 s) and a separate fault on the first mounted observation (13.52 s). All 142 passed after both fixes (26.94 s), including 32 new cases. |
| `pwsh -NoProfile -File ../plan-checks/validate.ps1` | Selection, request and case names matched all four Horse and Mammoth plans (22 cases, 13.07 s). |
| `python3 ../r6/restore.py r6-load .` | 8,384 two-pair restoration checks passed across 131 seats, both pair orders and combat and exploration saves (8.55 s). Only the affected pair retired when a gap closed in exploration. |
| `python3 ../validation/r6meet.py r6meet .` | 17,496 size combinations passed selection and delivery checks for a human or Halfling on a Horse, with adjacency supplied at delivery (14.45 s). |
| `cd ../r6scale && python3 probe.py && python3 ../r5scale/run.py actual` | 426 attachment checks passed (7.98 s), including 384 more cases covering 24 fixed seats, mirrored riders, growth, reduction and dismount retries. |

**Pending movement check.** Start Mount from a distance with Enlarge Person expiring en route to a Huge companion.
Compare the rider and companion corpulence before and after expiry and the actual stopping distance. With simulated
radii of 0.75 m dropping to 0.50 m and a 1.30 m mount, the initial 3.50 m stop fell outside the new 3.30 m limit.
Whether the spell changes those radii or the game keeps the initial stop is unverified. Native movement is unchanged.

**Fifth review of `12a5b6aa`.** A Medium rider on a Large Bear can become Small on a Medium Bear when Reduce Person
starts as Animal Growth ends. Both size changes can take effect before the models move. If the saddle came off on that
frame, the rider dropped 22.4 cm in the attachment test. The adapter now checks the rider's target scale when the
saddle comes off so the usual quarter-second transition can begin immediately. The largest step fell to 1.5 cm.
Ordinary tack failure still switches directly to bareback. Companion and Divine Mount descriptions now explain
the current size gap, including a Halfling or Gnome enlarged to Medium on a Large Riding Dog.

**Fifth review checks.** Linux, PowerShell and Roslyn C# 7.3 on .NET 10. The temporary runners below used
stand-ins for game objects. No game was launched or save written.

| Command | Result |
| --- | --- |
| `python3 ../validation/r3seat.py r5-seat .` for `scripts/Test-MountedAlpha2SeatAttachment.ps1` | The new simultaneous reduction case alone failed before the change (7.86 s). All 42 passed afterward (7.75 s), including the final seat and dismounted scale. |
| `cd ../r5 && python3 multi.py && python3 ../r5scale/run.py multi` | Across eight backs and seven sets of rider proportions, 10,080 changes at 60, 120 and 180 Hz (1,260,000 modeled frames, 8.76 s). No target clamps, crossed feet or knee or foot steps over 7 cm. |
| `pwsh -NoProfile -File` with `scripts/Test-FinalizeF1LocalizationKeys.ps1`, `scripts/Test-VisualCapture.ps1` and `scripts/Test-Sprint8PaladinReaders.ps1` | 23 key registrations (1.17 s), 23 visual checks (0.49 s) and 75 Paladin reader cases (6.03 s) passed. |
| `python3 ../validation/r5admit.py r5admit2 .` on the reviewed head | 42,444 checks passed (10.96 s). The resolver, refusal, expiry and combat save wait agreed across 131 seats, 81 current size combinations and four view setups. |
| `python3 ../r5save/check.py r5-wait1 .` on the reviewed head | 1,000 cases passed (2.77 s) with three simulated owners and varied pause, combat, dismount, preparation and projectile states. |

In the game, check the simultaneous shrink on a Bear as well as the pending runs below. Separate PR #169 at
`568e7268` has its own Cavalier text saying a Medium rider can never ride a Riding Dog. That wording would
exclude enlarged Halflings and Gnomes even when the dog is Large.

**Fourth review of `7d50f8ad`.** Saving a paused fight while waiting for a size dismount briefly resumed combat.
Pair validation runs while paused, so the save now preserves pause during that wait. Each tick checks the current
reason again. A projectile or another pair's native preparation still gets time to finish. Cancellation releases
the hold and the existing timeout still applies.

The Bear and Boar checks now compare both measurements of the mounted companion's scale against its enlarged
scale before the rider grew or mounted. Four faulty reports previously passed, including a pet that shrank only
while occupied. The visual check also expected an obsolete Horse seat calculation on main. Its replacement
checks both seat paths. Moving the observed bone 8 cm after placement produced an 8 cm gap for both human
fixtures and the dwarf, without moving the rider or the bone during measurement.

**Fourth review checks.** Offline on Linux with PowerShell and Roslyn C# 7.3 on .NET 10. Temporary runners
outside the project used the repository's sources, with Linux paths and compiler host for the Windows harnesses.

| Command | Result |
| --- | --- |
| `python3 ../r4pause/suite.py r4-current .` for `scripts/Test-DeferredSaveWait.ps1` | 37 wait and 40 command cases passed, 52/52 mutations detected and readiness order unchanged for 1,024 combinations plus a missing world (185.59 s). With `PROD=7d50f8add1ba08443f138d6d2fa7a72e6376a4de` only the new pause test failed (7.42 s). The three historical commits reproduced all previously expected failures plus this case (39.74–41.54 s each). |
| `KMC_FOCUS=1 python3 ../validation/run.py r4focus .` | 359/359 across ten suites in 48.50 s. |
| `python3 ../r3expiry/retry.py r4retry .` | Five save cases in 40.64 s. Both invalid combat pairs dismounted before capture and each save started once. Stand-in units and dismount, no save written. |
| `pwsh -NoProfile -File scripts/Test-SaddleChecks.ps1` | 136/136 in about 6 s, including the four faulty reports. |
| `pwsh -NoProfile -File scripts/Test-VisualCapture.ps1` and `python3 ../validation/r3seat.py r4seat .` | 23/23 in 5.61 s and 41/41 in about 8 s using stand-ins for Unity. |
| `cd ../r4 && python3 run.py reverse` | 5,600 saddle reversals across eight mounts and seven sets of rider proportions in 10.14 s. No target clamps or wrong-sided feet over 691,040 modeled frames. Largest knee step 4.0 cm at 60 Hz. |

**Third review of `277d7ddf`.** A combat save could capture a pair after its size gap closed and before the next pair update.
The combat loader requires all saved pairs to be valid. In this interval the existing save queue now waits for the ordinary
dismount. A detached rider with a pending turn no longer holds the save for this reason. Exploration keeps its load-time handling.
This ordering was reproduced with stand-in units. The frequency of that timing in the game is unknown.

A reduced human can stay on a Bear when Animal Growth ends and the saddle disappears. The rider now moves between the two
poses over a quarter second, with no change to the combat anchor. The Bear and Boar plans check the same animal, sampled frames,
and both bodies on foot immediately after dismount and after both spells expire.

**Third review checks.** Offline on Linux with Roslyn C# 7.3 on .NET 10 and PowerShell. Runners outside the project were temporary.

| Command | Result |
| --- | --- |
| `KMC_FOCUS=1 python3 ../validation/run.py r3-product .` | 359/359 across ten suites in 38.88 s, including the retained turn and another mounted pair, and both saddle transitions. |
| `python3 ../r3expiry/retry.py r3-retry1 .` | Five save cases in 22.02 s. The two invalid combat pairs previously passed the header check. Both now wait one simulated tick, dismount and start serialization once with zero stale pairs. The dismount was simulated. No save was written. |
| `python3 ../validation/seats.py r3seats-final .` | Attachment 41/41 in 24.19 s and slot restoration 17/17 in 7.51 s. The new case failed on the previous head. Maximum pelvis step at 60 Hz in the unrotated Bear fixture fell from 18.39 cm to 1.23 cm. |
| `cd ../r3 && python3 combined.py` and `python3 checklegs.py` | 49,896 simulated frames on eight backs with seven sets of rider proportions. Largest knee or ankle step 3.89 cm. No target clamps or modeled boot overlaps above 3 cm. The separate run with the adapter's leg method passed 41/41 in 8.56 s using stand-ins for Unity rotations. |
| `pwsh -NoProfile -File scripts/Test-SaddleChecks.ps1` and `pwsh -NoProfile -File ../plan-checks/r3-small.ps1` | 132/132 in 8.16 s, including eight faulty reports accepted previously. Seven plans passed selection, request and case checks in 53.17 s. |

**Second review of `526853f7`.** Growth advice for a native Small rider now checks the same body as admission. A shared
skeleton alone previously earned a promise even for the wrong race. The support guide distinguishes an exploration save
whose size gap has already closed from combat saves and changes during a wait for a Small model.

While a Large Boar grew to Huge, an enlarged Gnome's boot moved 7.47 cm in a single simulated frame. The saddle's
changing height made the solver switch leg poses. The rider's normal saddle now determines their proportions through
the change. Their hips and feet still follow the moving seat. The growth reader checks any recorded pose faults between
rides. The stock saddle reader also checks the bareback fit of a reduced rider on a companion too small for the saddle.

**Second review checks.** Linux with the same compiler and facades as below. The Python runners are temporary.

| Command | Result |
| --- | --- |
| `KMC_FOCUS=1 python3 ../validation/run.py r2-ease-green .` | 357/357 in 42.35 s. The expanded transition test first failed on a Gnome's boot entering the coat. |
| `python3 ../validation/seats.py r2-seats .` | Attachment 40/40 in 26.61 s and slots 17/17 in 15.53 s. The attachment facade substitutes the final leg application. |
| `pwsh -NoProfile -File scripts/Test-GrowingMountReader.ps1` and `pwsh -NoProfile -File scripts/Test-SaddleChecks.ps1` | 110/110 in 32.78 s and 122/122 in 4.15 s. The previous readers accepted a recorded fault and rejected a reduced human on a Medium Bear. |
| `python3 ../validation/rig.py r2-profile-final .` | 4,320/4,320 in 9.71 s with the project resolver and stand-in units. Compared advice to actual resolution after growth for 120 Small profiles, six sizes and six body variations. Previously 2,880 false promises. |
| `cd ../r2 && python3 combined.py` | 2,272 saddle transitions in both directions, 79,168 simulated frames across eight backs and seven measured rigs in 29.34 s. Maximum boot step 1.24 cm at 60 Hz, no sole inside the modeled coat. |

**First review fixes.** A failed dismount could restore the intermediate size from the first attempt after the spell animation had
finished. The same rider can now update the restore target under its original parent after a verified scale write. Replacement views
and foreign parents cannot supply that change. The original slot and rollback checks still apply.

On a Colossal Mammoth, a rider 0.903 m behind the mount could miss an attack at the front edge of the pair's reach. Some stock
companions put the rider even farther away. The horizontal offset used by combat now stays inside the existing 0.75 m allowance
including the 0.05 m range tolerance and rounding. The visible seat still follows the full back. The Horse and Riding Dog keep a
Small rider's pelvis above the saddle in proportion to the rider. The stock saddle uses the rider's original proportions to choose
the leg pose and current lengths to fit it. On a broad back a greatly reduced rider can rest the sole on top without locking the knee.

**First review checks on 0.3.6 (`526853f7`).** Offline on Linux, using the repository's real C# methods and test facades with Roslyn C# 7.3 on .NET 10.
The Python runners and plan-selection wrapper were temporary. The Windows game build and native evidence remain outstanding.

| Check | Result |
| --- | --- |
| `KMC_FOCUS=1 python3 ../validation/run.py review-final-focus .` | 356/356 in 27.01 s, ten suites including MountedRiderPoseTests. The new boot test failed before the fix. The first bareback adjustment lifted a reachable foot. Limiting the change to near-full extension kept the old test intact. |
| `python3 ../validation/seats.py review-final-seats .` | Test-MountedAlpha2SeatAttachment 40/40 in 19.42 s and Test-Chunk7AttachmentSlotRuntime 17/17 in 9.21 s. The five new cases failed before their fixes, covering one retry, two Colossal mounts and two Small seats. |
| `pwsh -NoProfile -File scripts/Test-GrowingMountReader.ps1` and `pwsh -NoProfile -File ../plan-checks/validate.ps1` | 92/92 in 24.31 s including eight corrupt observations the old reader accepted. Four Horse/Mammoth plans passed selection, request and case checks in 25.19 s. |
| `cd ../seat && python3 combined.py` | 66/66 in 15.08 s including the 40 seat checks and 24 declared fixed seats. The same run checked 1,584 saddled and 432 bareback observations across eight backs and seven sets of measured rider proportions. |

**Original checks on `321c312c` against #162 at `ab990e1f`.** Linux, Roslyn C# 7.3 on .NET 10. The temporary runners below were outside the project. No game files or saves touched.

| Check | Result |
| --- | --- |
| `KMC_FOCUS=1 python3 ../validation/run.py final-focus .` | 321 passed in 4.27 s across nine suites covering profiles, actions, relationships, ownership, presentation, saddles, combat, post-load readiness and attachment slots. |
| `python3 ../validation/profile.py final-profile .` and `gates.py final-gates .` | Actual profile resolver with stand-in game data, then extracted action and candidate paths. 131 seats across 12 companion blueprints × 81 current-size pairs. 10,644 profile checks including edge cases (0.92 s) and 21,222 admission checks (1.28 s) passed. On the base, 4,083 and 8,144 failed respectively under the new expectations. |
| `python3 ../validation/seats.py final-seats .` | Test-MountedAlpha2SeatAttachment 35/35 (2.28 s), Test-Chunk7AttachmentSlotRuntime 17/17 (1.34 s) with Linux compiler substitution. Both new seat tests failed before the relative fit correction. |
| `pwsh -File scripts/Test-GrowingMountReader.ps1` and `scripts/Test-SaddleChecks.ps1` | 78/78 (5.8 s) and 110/110 (2.1 s). Selection, request and ordered cases validated for four Horse/Mammoth plans (3.9 s) and seven Small plans (7.1 s). |
| `python3 ../validation/run.py final-core .` | 1,801 passed, 27 failed (5.96 s). Same 27 failing cases as unmodified #162 (1,794 passed), covering Windows paths and interop plus the tack symmetry check. |

**Pending.** Windows Fast build against Kingmaker and guarded game runs of `horse-grows`, `mammoth-grows`, `bearboar-bear-small` and
`bearboar-boar-small`. Inspect both models through spell transitions, dismount, and front and rear attacks at the edge of reach. Verify cold reload
with both effects active and dismount when the mount's growth ends first and closes the gap. Check boot clearance on the fixed Small Horse
and Riding Dog seats in the game. Save in paused combat as Animal Growth ends, verify the pause holds through the dismount
and check the turn on reload. Inspect a reduced human on a
Bear growing and shrinking through the saddle change. No package, deployment or release.

# Release 0.3.8 · December 2026

[Release notes](docs/RELEASE-NOTES-0.3.8.md): the entry below (#172) on top of 0.3.7, nothing else. Published on 30 December 2026: tag `v0.3.8`, [checks and package identity](docs/evidence/release-0.3.8/INDEX.md). Not installed for the owner. Not included: resized riders (#164), companion recovery (#174), barding (#176, #177).

# Less work while nothing changes, 29 December 2026

**Released in 0.3.8 (#172).** All measurements and game runs below were made on top of 0.3.6, before 0.3.7 was merged in. The action bar, the search for a unit's pair, Mounted
Shield and the exploration observer no longer rebuild lists in every update. In an offline test one update allocates 2,760 to 5,048 bytes instead of 40,838 to 52,911, without the Cavalier class. Six automated scenarios passed their checks in the game on OLD LAPTOP: a start beside eleven other mods, and five played with Mounted Combat alone (each `unknown` in `kmtest`, recovered and checked by hand; the game logged errors of its own, listed in the evidence).
Whether the reported stutter changes is unknown and was never measured. Proposed next: a matched timing comparison, and only then the feat lists that are compared in every update (M2).
[What changed, numbers, checks and limits](docs/LOWER-OVERHEAD.md) · [builds and runs](docs/evidence/lower-overhead/INDEX.md).

# Release 0.3.7 · December 2026

[Release notes](docs/RELEASE-NOTES-0.3.7.md): the entry below (#169) on top of 0.3.6, nothing else. Published on 29 December 2026: tag `v0.3.7`, [checks and package identity](docs/evidence/release-0.3.7/INDEX.md). Not installed for the owner. Not included: resized riders (#164), the draft for lower overhead (#172).

# The Cavalier chooses among eleven companions, 28 December 2026

**Released in 0.3.7 (#169).** At the first level a Cavalier of any order, Gendarme included, chooses a Horse, Riding Dog, Bear, Boar, Mammoth, Dog, Wolf, Elk, Smilodon, Leopard or Monitor Lizard,
or continues a companion that can advance. The size rule for riding is unchanged. 0.3.6 and earlier cannot load a save with one of the nine new choices.
[Each animal, the rules, the checks and the limits](docs/CAVALIER-MOUNT-INVENTORY.md).

# Release 0.3.6 · December 2026

[Release notes](docs/RELEASE-NOTES-0.3.6.md): the two entries below (#161, #168) on top of 0.3.5, nothing else. Published on 29 December 2026: tag `v0.3.6`, [checks and package identity](docs/evidence/release-0.3.6/INDEX.md). Not installed for the owner. Not included: resized riders (#164), the Cavalier's further companions (#169).

# One service for everything a mounted rider does to the world, 28 December 2026

**Released in 0.3.6 (#161). Checked offline; in the game only a loot bag, also clicked during a charge.** Doors, skill
checks, traps, chests, corpses, people, buttons and abilities no longer have a repair each: the game keeps its own order and one service
lets the mount do the walking. 827 scenarios play in the game's own code without the game, 548 of them mounted, one of them on each of the seven new animals, 38 about a fight that a scene restarts (#163, below). Of the 782 others, release 0.3.3
fails 87, all mounted (six only for new log lines), among them a trap order that a walk cannot call off, Hold without effect, and a gamepad order that waits until the current walk is over. The review of #161
found one fault of this branch, now repaired: in a turn, a walk ordered with only the mount selected did not call off a door. Its follow-up found an
older one, repaired too: a walk that the mod refused, because the mount was busy, stayed in the mount's queue and held up the pair for the rest of the turn.
[Design, tests and known limits](docs/MOUNTED-INTERACTIONS.md).

# The refusal once the mount's movement is spent, 28 December 2026

**Released in 0.3.6 (#168).** A rounding remnant of a few thousandths of a millimetre could (the likely cause of the failed game check of 0.3.5) admit one more order to ride after the mount's last step; it broke off at once with
an unclear message. A step with 0.1 mm or less left now counts as used up for a new order to ride and its preview. Nothing else changes. [Cause, rule and checks](docs/SPENT-STEP.md).

# Release 0.3.5 · December 2026

[Release notes](docs/RELEASE-NOTES-0.3.5.md): the repair below (#163) on top of 0.3.4, nothing else. Published on 28 December 2026: tag `v0.3.5`, [checks and package identity](docs/evidence/release-0.3.5/INDEX.md). One game check failed and is listed as a known issue by owner order:
an unclear message when the mount has no movement left, corrected in 0.3.6. Not installed for the owner. Not included: the draft of one service for all interactions (#161).

# Attacking from the saddle after a scene in a fight, 28 December 2026

**Released in 0.3.5 (#163) and shown in the game in a stand-in fight; the palace fight itself was not run.** When a scene ended a turn-based fight and the enemies attacked again at
once (Irovetti in Pitax), the rider could not attack without dismounting. The pair now shares its turn in the new fight.
[Cause, rule, checks and limits](docs/ENCOUNTER-RESTART.md).

# Release 0.3.4 · December 2026

[Release notes](docs/RELEASE-NOTES-0.3.4.md): six more companions to ride (#147, [each animal](docs/COMPANION-MOUNTS.md)), and four repairs: the dismount under a roof (#159, [rule](docs/ROOF-DISMOUNT.md)), one place for the
rules on the Horse and Riding Dog (#160, [measurements](docs/HORSE-RULES-POINT.md)), riders on a Horse or Mammoth that grows, and attacks to the rear on a Huge Horse ([cause, repair and runs](docs/GROWING-MOUNTS.md)). Test work only: #148, #149
([a dwarf on the Horse through a reload](docs/DWARF-HORSE-RELOAD.md)). Published on 28 December 2026: tag `v0.3.4`, [checks and package identity](docs/evidence/release-0.3.4/INDEX.md). Not installed for the owner. Not included: the draft of one service for all interactions (#161).

# Riding the stock Dog, Wolf, Elk, Smilodon, Leopard and Monitor Lizard, 26 December 2026

**Released in 0.3.4 (#147). Runs in the game are listed per animal, with what is still open.** Six more of the game's own companions, and Ekundayo's
own, get the ordinary Mount / Dismount control and the fitted saddle under the same size rule: larger than the rider now. Dog and Riding
Dog stay two animals; the Giant Centipede stays unrideable. Bear, Boar, Horse, Mammoth and Riding Dog keep every number.
[State of each animal, identities, plans and open points](docs/COMPANION-MOUNTS.md).

# The Cavalier beside Evocation Plus, 26 December 2026

**Corrected in 0.3.2 (#154) and checked offline; Evocation Plus itself was not run in the game with it.** A companion that another mod adds behind the Ranger's own list (Sir
Maximus) made Mounted Combat give up its Horse and Riding Dog, and so the Cavalier. Sound additions are now kept.
[Cause, rule, limits and checks](docs/RANGER-LIST-OTHER-MODS.md).

# Saddles for the Bear, the Boar and the Riding Dog, 25 December 2026

**Released in 0.2.30 (#144). The owner played alpha 2 and accepted the look of riders and saddles.** Run in the game on OLD LAPTOP (rest, riding, real-time fights, charge, growth, reload) with the same mod code. Area change, turn-based fights and
other mods with a saddle were not run. The owner had played alpha 1 and found the riders' split legs on the Bear and the Boar
too silly to release. A Bear or Boar larger than its owner's natural size now wears a saddle (which does not promise that the owner can mount), cut at run time from the Horse's own tack in the player's
installation, and the rider sits in it with bent knees. The Riding Dog's pad is replaced by the same saddle. Drawing only: no rule position,
stat or save changes. [Design, numbers, checks and limits](docs/MOUNT-SADDLES.md).

# Left-handed riders on the Horse and the Mammoth, 25 December 2026

**Released in 0.2.30 (#138). Reviewed, then measured in the game on OLD LAPTOP through the test fixture.** The mirrored seat held in every judged run; the
boots compare within the limits over five runs per animal, not in every single one. [Handoff of the whole stack and the owner's checklist](docs/SEATS-HANDOFF-2026-12-25.md). Up to 0.2.29 a left-handed rider with long legs hangs 0.36 m
beside the Horse with both legs on one side, and its legs cross on the Mammoth. By owner decision it now sits as the mirror image of the
same body right-handed. Drawing only; right-handed riders keep every number. [Cause, checks and limits](docs/LEFT-HANDED-RIDERS.md).

# A dwarf's seat on the Horse and the Mammoth, 25 December 2026

**Released in 0.2.30 (#137). Passed in the game on OLD LAPTOP and DATA through the test fixture.** Up to 0.2.29 a dwarf sinks up to
27 cm into the Horse and one leg disappears; on the Mammoth it stands in the back. By owner order a Medium rider with short legs now sits on the
animal's measured back with a leg on each side. Only the drawing changes; every rider with longer legs keeps the older seat.
Pro reviewed it: no behaviour defect. A dwarf on the Horse through a save, a fresh load and an area change was not seen. A left-handed human's
fault on both animals is corrected as described above. [Measurements, runs and open
points](docs/DWARF-SEAT.md).

# Riding the stock Bear and Boar, 25 December 2026

**Released in 0.2.30 (#130), with the saddles. Reviewed by Pro, corrections made. Before the saddles, fourteen test plans passed in the game for each animal, on DATA and OLD LAPTOP, through the
test fixture only, each plan on one machine (the two build different DLL bytes of one source).** Seen: the size refusal, mounting, growth and its loss, real-time and turn-based fights, the
carried animal's own attack, charge, bow and spell, collapse and death, a save loaded in a fresh game and carried to another area, all
declared rider bodies from both sides, and a Bear ride with the owner's mod list. A character whose own companion is the stock Bear or
Boar gets the ordinary Mount / Dismount control when the animal is at least one size category larger than the rider. The leg repair serves
every rider on every mount: a Medium woman's missing leg on the released Horse and Mammoth is corrected too. With Call of the Wild the Boar is
born Small and carries a Medium rider only while a growth spell lasts. Not seen: a companion raised by playing. The tested package, its hash, the picture paths and the open points are in
[the handoff](docs/BEAR-BOAR-MOUNTS.md).

# First World fog and mounted riders, 25 December 2026

**Half repaired in 0.2.28 (#136); the other half is in 0.2.29 (#141), proven offline and not run in the game.** The owner
played 0.2.28: the area reload keeps the pair, but the scene then places the whole party and KMC took the rider for moved alone, so the
rider came off and mounted again. The pair now stays together when the scene placed the mount too.
[Cause, rules, limits and checklist](docs/FIRST-WORLD-MECHANICS-RELOAD.md).

# Cavalier runs on the owner's second PC, 24 December 2026

**Merged as #131 (`cbe93ba5`).** By owner request the guarded launcher also starts Cavalier runs on a PC whose own saved screen settings already fit its
display (mode `own-display` in `scripts/runtime/CavalierDisplay.ps1`), not only on DATA's 1920x1200 and 1920x1080 screens. The new mode
has no allowance after the run: any changed display value stops the settlement. DATA's two modes are unchanged. Test scripts only.

# Native tests on any supported loader, 24 December 2026

**Merged as #128 (`f1644127`).** By owner direction the guarded launcher measures the installed Unity Mod Manager and admits any version from the
declared minimum (0.31.1) up, instead of only 0.33.0. The game must still report exactly the measured files, and the evidence names
them. [Rule and limits](docs/CHUNK7-NATIVE-LOADER-IDENTITY.md). Test scripts only; the mod is unchanged.

# Mounted rider's full attack, 23 December 2026

**Corrected in code and proven offline, not run in the game.** From #127, released in 0.2.27.
[Rule, cause, log lines and checklist](docs/MOUNTED-RIDER-FULL-ATTACK.md). Owner decision: in turn-based combat a mounted melee
rider makes a full attack unless the horse has moved farther than a five-foot step that turn. Beside the enemy or a step away the
cursor used to fall back to one attack. Since 24 December the horse's short approach is a five-foot step, so the horse keeps its own full
attack, and the horse may ride on after the rider's full attack if it did not step. Candidate failed on `35256619` (a test harness did not
compile), was repaired, and passed 15/15 on `2efdebf0`.

# The mount's attack and the rider's reaction after a charge, 23 December 2026

**Corrected in code after 0.2.26 and proven offline, not run in the game.** From #125, released in 0.2.27. When the rider made an attack
of opportunity while the charge strike was still ending, the mount skipped its attack because the reaction counted as the
player's newer order. A rider's reaction no longer does that. [Details and checks](docs/CHARGE-INTERACTIONS-SURPRISE.md).

# Opening a turn-based fight with Mounted Charge, 23 December 2026

**Changed in code after 0.2.26 and proven offline, not run in the game.** From #126, released in 0.2.27. In turn-based mode Mounted
Charge can now open a fight from exploration, as the ordinary Charge does: the game starts the battle and gives the rider the
opening turn, and the charge, the rider's strike and the mount's attack happen in it.
[Cause, rules, limits and checklist step 5](docs/CHARGE-INTERACTIONS-SURPRISE.md). Only the game can show the real transition.

# Mounted Charge, interactions and the surprise round, 23 December 2026

**Corrected in code and proven offline, not run in the game.** Merged in #123 and released in 0.2.26.
[Causes, decisions, log lines and the owner's checklist](docs/CHARGE-INTERACTIONS-SURPRISE.md). The mount attacks once after a
delivered Mounted Charge, Mounted Charge works in the turn-based surprise round, and no interaction ordered while mounted is left
waiting on the rider's own approach. No live run or installation.

# X05 save, door and combat lock, 23 December 2026

**X05 stays open: corrected in code and proven offline, not run in the game.** Merged in #121
and released in 0.2.25 by owner decision, before the game run. [Cause, evidence, limits and next step](docs/X05-HUNTING-GROUNDS-SAVE-REPAIR.md).
The most likely cause, inferred because the log did not record the attacker's life state: a unit killed for good between two
hits left an attack running for ever, and every save waited for it. Such an attack no longer holds a save. A battle that
overtakes an exploration save, the party's own opening attack included, ends its command hold at once and retires that save
for good. Three reviews are answered. A save that Mounted Combat refuses
no longer returns the player to the main menu, with the mod enabled or disabled. No live run or
installation. Next: the owner plays section 6 of the handoff on a copy of the save, or approves a guarded run.

# Release 0.3.3 · December 2026

[Release notes](docs/RELEASE-NOTES-0.3.3.md): two repairs on top of 0.3.2, the mount's attack in a Mounted Charge (#153, [cause, rule and limits](docs/CHARGE-INTERACTIONS-SURPRISE.md)) and the Medium rider's place
on the Mammoth (#156, [cause and checks](docs/MAMMOTH-SEAT-PLACE.md)). Tag `v0.3.3` identifies the release source once it is published. Not included: the companions (#147) and their test work (#148, #149).

# Release 0.3.2 · 27 December 2026

[Release notes](docs/RELEASE-NOTES-0.3.2.md): one repair, companions that other mods add to the Ranger's list (#154, [cause, rule and checks](docs/RANGER-LIST-OTHER-MODS.md)), on top of 0.3.1.
The owner ordered it on 27 December 2026. Tag `v0.3.2` identifies the release source. [Checks and hashes](docs/evidence/release-0.3.2/INDEX.md). Not included: the companions (#147) and the
Mounted Charge change (#153).

# Release 0.3.1 · 26 December 2026

[Release notes](docs/RELEASE-NOTES-0.3.1.md): one repair, riding in turn-based combat (#150, [cause, runs and check](docs/TURN-WALK-HOOK.md)), on top of 0.3.0. The owner ordered it on
26 December 2026. Tag `v0.3.1` identifies the release source. [Checks and hashes](docs/evidence/release-0.3.1/INDEX.md). Not included: the six companions (#147).

# Release 0.3.0 · 26 December 2026

[Release notes](docs/RELEASE-NOTES-0.3.0.md) cover the Cavalier class (#116) with the Mounted Charge changes (#132, #133, #134, #140, #143) and the ranged penalty with
Proper Flanking 2 (#145), all inside #116. The owner ordered the merge, the class switched on and the version. This supersedes every "the class stays hidden" below.
Tag `v0.3.0` identifies the release source. [Checks and hashes](docs/evidence/release-0.3.0/INDEX.md). Not included: the walking repair (#150) and the
six companions (#147).

# Release 0.2.30 · 25 December 2026

[Release notes](docs/RELEASE-NOTES-0.2.30.md) cover riding the Bear and the Boar (#130), saddles (#144), the seats of dwarves (#137) and left-handed riders
(#138), and the Steam log check of the test tools (#135). Tag `v0.2.30` identifies
`a1fa0c25`. [Checks and hashes](docs/evidence/release-0.2.30/INDEX.md) record Candidate 42/42, the plan suite 1175/1175, the identical packaged DLL, validation 12/12 and the startup
dry run at its second attempt. This exact file was not started in the game; the same mod code was, on OLD LAPTOP, and the owner accepted the look in alpha 2.

# Release 0.2.29 · 25 December 2026

[Release notes](docs/RELEASE-NOTES-0.2.29.md) cover riders staying mounted when a scene moves the whole party (#141). Tag `v0.2.29`
identifies `1bd43862`. [Checks and hashes](docs/evidence/release-0.2.29/INDEX.md) record Candidate 34/34, the identical packaged DLL,
validation 12/12 and the startup dry run. Nothing was run in the game; the owner tests it with
[this checklist](docs/FIRST-WORLD-MECHANICS-RELOAD.md).

# Release 0.2.28 · 25 December 2026

[Release notes](docs/RELEASE-NOTES-0.2.28.md) cover riders staying mounted through the First World's fog (#136). Tag `v0.2.28` identifies
`1c837811`. [Checks and hashes](docs/evidence/release-0.2.28/INDEX.md) record Candidate 34/34 after one failed gate, the identical
packaged DLL, validation 12/12 and the startup dry run. Nothing was run in the game; the owner tests it with
[this checklist](docs/FIRST-WORLD-MECHANICS-RELOAD.md).

# Release 0.2.27 · 24 December 2026

[Release notes](docs/RELEASE-NOTES-0.2.27.md) cover the mounted rider's full attack (#127), Mounted Charge as the opener of a
turn-based fight (#126) and the mount's attack beside the rider's reaction (#125). Tag `v0.2.27` identifies `c25e97cd`.
[Checks and hashes](docs/evidence/release-0.2.27/INDEX.md) record Candidate 30/30, the identical packaged DLL, validation 12/12
and the startup dry run. Nothing was run in the game; the owner tests it with the checklists for the
[full attack](docs/MOUNTED-RIDER-FULL-ATTACK.md) and the [charge](docs/CHARGE-INTERACTIONS-SURPRISE.md).

# Release 0.2.26 · 23 December 2026

[Release notes](docs/RELEASE-NOTES-0.2.26.md) cover the mount's attack after a charge, the surprise round and carried
interactions from #123. Tag `v0.2.26` identifies `baaa67a8`. [Checks and hashes](docs/evidence/release-0.2.26/INDEX.md)
record Candidate 25/25, the identical packaged DLL, validation 12/12 and the startup dry run. Nothing was run in the game;
the owner tests it with the [checklist](docs/CHARGE-INTERACTIONS-SURPRISE.md). Known limit of 0.2.26, corrected after it: a rider's attack of
opportunity queued while the charge ends makes the mount skip its attack.

# Release 0.2.25 · 23 December 2026

[Release notes](docs/RELEASE-NOTES-0.2.25.md) cover the save wait and new battle repair from #121. Tag `v0.2.25`
identifies `bcc22daf`. [Checks and hashes](docs/evidence/release-0.2.25/INDEX.md) record a first Candidate run that
failed one outdated source check, then Candidate 13/13, the identical packaged DLL, validation 12/12 and the startup
dry run. Nothing was run in the game.

# Release 0.2.24 · 22 December 2026

[Release notes](docs/RELEASE-NOTES-0.2.24.md) cover opening Charge, reach and turn-based
mounted melee from #119 and #118. Tag `v0.2.24` identifies `5cd93d2c`.
[Windows checks and hashes](docs/evidence/release-0.2.24/INDEX.md) record Candidate 12/12,
the identical packaged DLL, validation 12/12 and the startup dry run. No live release launch
or installation. The strict reach comparison below remains failed.

# Mounted reach decision, 22 December 2026 UTC

**#118 READY WITH DOCUMENTED LIMITATIONS.** Keep the PR in draft for owner approval. [Two-slope evidence and verified recovery](docs/CROWDED-ATTACKS.md). From the exact failing PF2 pose the horse held its heading and the rider spent Standard once on ordinary order 14. The swing missed normally. At the second pose the horse turned and order 33 hit for 18. Neither produced a reaction or Move debit.

The strict comparison remains FAIL. The remounted control missed its height tolerance and profile recovery was required. The game recorded both swings. The private Candidate passed 9/9 and package validation passed 12/12. Guarded recovery and independent readback restored the pre-run state, preserving all original evidence. The shared machine was released at 04:59 UTC. The ledger was idle with 7 min 46 s left of 320 minutes. No further run queued. #119 remains merged separately. No release or permanent installation.

# Stationary reach comparison, 22 December 2026 UTC

**Keep #118 in draft.** [Private qualification and launch receipts](docs/CROWDED-ATTACKS.md). The combined private Candidate passed 9/9 and both packages passed 12/12 with the same tested DLL. The first launcher refused the branch prefix. The second refused the remaining time immediately before game start. Both retained FAIL records show no launch. There is no new gameplay verdict for `31491d7c`.

Both transactions independently verified restored. Shared machine released at 04:22 UTC. Ledger `crowded-attacks-20261221` is idle at 295 min 33 s of 305. The stationary selection and earlier failed selections are closed. No automatic retry. #119 remains merged separately. No release or permanent installation.

# Mounted reach windup, 22 December 2026 UTC

**Hold #118 pending a focused native comparison.** [Evidence and proposed experiment](docs/CROWDED-ATTACKS.md). Source `31491d7c` skips only a real-time horse turn that would carry the rider inside the enabled PF2 minimum. At the recorded positions, the free reaction did not displace Standard in the offline replay. The shifted target failed native distance validation. The two baseline failures now pass with their PF2-absent controls. The Release build and all 1,533 existing attack-path checks passed.

No new launch, package or observer changes. The ledger is idle with 16 min 49 s remaining. Both failed reach selections remain closed. #119 merged independently on main at `8ac19fa9`. No release or permanent installation.

# Crowded mounted attacks, 22 December 2026 UTC

**#118 BLOCKED.** With Proper Flanking 2 enabled the rider made a free opportunity attack as the accepted ordinary longspear order was interrupted, twice in real time. The last case began at legal range without horse or target displacement. Hold this draft. [Gameplay, reproduction and restoration](docs/CROWDED-ATTACKS.md).

Source `0265c107` passed the straight retreat and side-route regressions. The combined Candidate passed 12/12 and package validation 12/12. The crowded sword order without PF2 hit the assigned enemy once and spent Standard. Physical targeting is unverified. Preserve the failed runs and exhausted selections. All nine launches restored, ledger 278 min 41 s of 300 and shared machine released. #119 qualified separately. No release or permanent installation.

# Crowded attacks review 6 - 21 December 2026

**Draft #118 remains open.** [Evidence and next comparison](docs/CROWDED-ATTACKS.md). Source `76655d15bf548c973386e32fa287f948a38ec7b1` separates accepted spent intents, targeting, costs, carrier recovery and reaction attribution. The observer is unarmed. The revised harness and readers are unrun. Both PF2 straight failures and the original no-PF2 report remain open.

Combined source tree `05a54e243a8b5d0b5d562cf6cf82468246397c99` includes the shared size change once. No new validation, product build, package, game or runtime-state writes. The original 146 entries are settled with four seconds left. Future qualification requires additional authorization and coordination. Earlier records below retain their original scope.

# Crowded attacks review 5 - 21 December 2026

**Draft #118 remains open.** [Evidence, commands and limits](docs/CROWDED-ATTACKS.md). Source `fa88614d69cea7ad4833dec1bb70b677e5a77bea`. Synthetic encounter, reaction and carrier reader checks passed. The C# observer is unbuilt and unarmed. The clear-sight straight slot still fails in both readiness states. The original click report remains open. Preserve the eight missing weapon gates and the 20.344 mm RT miss.

The shared size change stays separate. No fresh product build, Candidate, package or game. The original ledger closed this interval at 209 min 56 s of 210 min with four seconds remaining. No further shared writes or launches. Re-estimate and obtain authorization before qualification. The earlier records below are historical.

# Crowded attacks review 4 - 21 December 2026

**Draft #118 remains open.** [Evidence, commands and limits](docs/CROWDED-ATTACKS.md). Source `1e6bd144e140a2a286e0fdf14a1a54fe382b5907`. The mirrored lanes and depth controls pass in 190 attack checks. The trajectory reader separates TB and RT payment and checks standing, act and release. All eight older assigned attacks lack a final weapon gate. The 20.344 mm nominal RT miss remains.

The common [16 MiB change](https://github.com/howardreith/KingmakerMountedCombat/commit/56479efc6fbdb613680542226b1b06c0482bd3ce) is separate. The private combined package passed at 4,450,419 bytes with a 10,490,880-byte DLL. The original 10 MiB failure stands. Independent review completed. The existing ledger is idle at 209.45/210 minutes. No new Candidate, game or deployment. Leave both failed crowded comparisons closed and coordinate with Cavalier before any shared work.

The player report is open. The next separately authorized comparison starts with physical TB targeting without PF2, followed by a natural hostile reaction and stock versus mounted RT Charge. Retain guarded preflight, disposable inputs and verified restoration. Earlier checkpoints below remain historical.

# Crowded attacks review 3 - 21 December 2026

**Draft #118 remains open.** [Findings, evidence and next checks](docs/CROWDED-ATTACKS.md). The player report remains unresolved. The notes below this checkpoint are historical.

Code and tests at `5d79420b8a0be2a3113c3f950a67bee2ec6e97e0`. Unbound refusal routing and the two retreat cutoffs went from six failures to zero in the focused attack group (186 passes). The short bite succeeds with pathfinding on. Fast with the approach, lifecycle and trajectory checks passed 6/6 in 2.03 minutes. Release DLL `8bea6ffe45e79e32099da589e3a33d53fc01bb67ef78deea37134fd780cb9d10`. The historical TB PASS and RT FAIL stand. None of the eight older assigned rows contains the new strike gate. Physical targeting, native override and natural opportunity ownership remain open.

Separate offline size check **failed** at 10,490,368 bytes combined, 4,608 above the existing limit. No integration, release or deployment. Independent review complete for this offline scope. The original `crowded-attacks-20261221` ledger reached 204.47/210 minutes, 124 settled entries. No new native run or approval. Shared access returned to Cavalier at 21:48 UTC. Keep earlier failures and exhausted batches closed. The private 174-row worksheet is outside Git. Require fresh authorization, Candidate checks, reservation, guarded WhatIf, a disposable profile and independent restoration for any future live work.

# Crowded attacks continuation - 21 December 2026

[Draft #118](https://github.com/howardreith/KingmakerMountedCombat/pull/118) remains open. See
[reproductions and exact receipts](docs/CROWDED-ATTACKS.md) and the
[physical input experiment](docs/CROWDED-INPUT-EXPERIMENT.md). A legal attack
could be lost when native path rejection followed temporary command cleanup.
The repair at `cbb931e7` retains the selected Standard for that call only.
The new cleanup comparison went from 130/19 to 154/0 with extra negatives.
The PF2 steering issues are separate. The player had no PF2.

Frozen `694a05cd98b0a451aeda7bec97826e4fd76b3a65`, Candidate 11/11
in 13.06 minutes, 1,485 attack checks. One KMC-only private package.
`cav08-plan-ordinary-tb-02` passed. All four assigned attacks were
accepted natively. The recovered refusal still needs an in-game example.
`cav08-plan-ordinary-rt-01` failed the strict release check at 2.229944 m
against 2.2096 m, within KMC's 5 cm tolerance. Keep this unqualified.
Both transactions independently verified restored. Earlier failed TB
diagnostics and three D2 failures preserved. No equivalent retries.
Ledger `crowded-attacks-20261221` at 188.88/210 minutes, 102 settled
entries. Released to Cavalier at 19:09 UTC. Coordinate afresh before any
shared work. No release, merge or permanent installation.

Outstanding work includes physical crowd targeting, matched threatened
exits and attribution, the separate artificial short-bite timeout, and
optional qualified PF2 geometry. The spent rider trace can follow more
than one request sequence. Keep [Charge #119](https://github.com/howardreith/KingmakerMountedCombat/pull/119)
separate. Real-time opener policy is offline only. Turn-based precombat
and surprise are still unsupported.

# Crowded attacks review corrections · 21 December 2026

[Draft PR #118](https://github.com/howardreith/KingmakerMountedCombat/pull/118)
remains open for gameplay evidence. The [review corrections](docs/CROWDED-ATTACKS.md)
at `d26e8afa` cover short outward and side retreats, stale contact moves,
the first weapon gate and exact movement ownership. The identical movement
comparison improved from 52/16 to 68/0. Expanded coverage passed 83/0.
Fast passed 6/6. The final detached adapter test passed with PF2 both
enabled and disabled. No live rerun, package or new reservation.

The earlier D2 failures remain failed. The same ledger has 9.07 minutes
remaining, below the native admission reserve. Do not retry the exhausted
batch. The physical crowded click and reaction attribution are unresolved.

# Crowded mounted attacks · 21 December 2026

[Draft PR #118](https://github.com/howardreith/KingmakerMountedCombat/pull/118) on
`codex/kmc-crowded-attacks` corrects three PF2 reach failures in the attack harness
(22 passed and 15 failed on main, 37 passed after repair). Both focused Candidate
builds passed. The [investigation and evidence](docs/CROWDED-ATTACKS.md) identify
the tested repair at `20d4d8dd` and the matching baseline at `ed945ec0`.

**Gameplay verification remains open.** Both turn-based builds and the real-time
baseline delivered the assigned sword attacks. All three failed the required
longspear retreat check. The batch limit blocked the real-time repair run.
No physical selection, preview or reaction fix is claimed. All transactions
were restored and independently checked. No release or permanent install.

# Release 0.2.23 · 21 December 2026

PR #115 merged as `16292f6e`. The release tag `v0.2.23` identifies `dd0bdbdd`.
[Release notes](docs/RELEASE-NOTES-0.2.23.md) cover mounted merchants and management,
real-time mounted archery, the scene notice and rollback. Cavalier stays hidden.
The release DLL passed Candidate 17/17, package validation 12/12 and a full startup dry run.
The [release evidence](docs/evidence/release-0.2.23/INDEX.md) records the exact DLL,
ZIP and manifest hashes. No permanent installation or live release launch.

# Opening Charge, 22 December 2026 UTC

**#119 READY WITH DOCUMENTED LIMITATIONS.** [Opening Charge evidence and release scope](docs/OPENING-CHARGE.md). Use the approved shared 16 MiB DLL policy `56479efc` once and #119 source `4b5e37f0` independently of #118. Running and paused real-time orders survived combat entry, each delivering one charged rider strike. Paused input also passed with Charge alone. Manual targeting and subsequent player-queued execution remain unverified.

Standalone Candidate 11/11, package 12/12. All nine launches restored, ledger 278 min 41 s of 300 and shared machine released. Keep the PR in draft pending owner approval. Historical records below describe earlier checkpoints.

# Opening Charge review 4 - 21 December 2026

**Draft #119 remains open.** [Evidence and next comparison](docs/OPENING-CHARGE.md). Source `88a0e69b4b0676ca15f9894262cdb3e95ceddbf5` is unchanged. Independent callback logs confirm 213/213. A normal player-queued follower still needs observed execution, cost, target and cleanup under both opener lifetimes.

Combined source tree `05a54e243a8b5d0b5d562cf6cf82468246397c99` includes the shared size change once. No new validation, product build, package, game or runtime-state writes. The original 146 entries are settled with four seconds left. Future qualification requires additional authorization and coordination. Earlier records below retain their original scope.

# Opening Charge review 3 - 21 December 2026

**Draft #119 remains open.** [Evidence, commands and limits](docs/OPENING-CHARGE.md). Source `88a0e69b4b0676ca15f9894262cdb3e95ceddbf5`. The empty Standard path lost a queued follower in the paired regression. All 213 combined callback checks passed after the child insertion repair. A real paid follow-up, staggered initiative and post-Start movement still need native comparison.

The shared size change stays separate. No fresh product build, Candidate, package or game. The original ledger closed this interval at 209 min 56 s of 210 min with four seconds remaining. No further shared writes or launches. Re-estimate and obtain authorization before qualification. The earlier records below are historical.

# Opening Charge review 2 - 21 December 2026

**Draft #119 remains open.** [Evidence, commands and limits](docs/OPENING-CHARGE.md). Source `bcd95c39082f489dd2e4abde78ae79af157a1fbf`. The committed opener is protected before its first delivery poll, including the stock opportunity prefix. Callback checks 196 passed. Admission, ownership and world checks passed 11, 178 and 8. Reaction spending and post-Start travel are still native questions.

The common [16 MiB change](https://github.com/howardreith/KingmakerMountedCombat/commit/56479efc6fbdb613680542226b1b06c0482bd3ce) is separate. The private combined package passed at 4,450,419 bytes with a 10,490,880-byte DLL. The original 10 MiB failure stands. Independent review completed. The existing ledger is idle at 209.45/210 minutes. No new Candidate, game or deployment. Leave both failed crowded comparisons closed and coordinate with Cavalier before any shared work.

The player report is open. The next separately authorized comparison starts with physical TB targeting without PF2, followed by a natural hostile reaction and stock versus mounted RT Charge. Retain guarded preflight, disposable inputs and verified restoration. Earlier checkpoints below remain historical.

# Opening Charge review 1 - 21 December 2026

**Draft #119 remains open.** [Findings, evidence and next checks](docs/OPENING-CHARGE.md). The player report remains unresolved. The notes below this checkpoint are historical.

Code and tests at `c7d0c748a135c59e28b5f2cda0d632913072f8ce`. Refuse unsafe queue insertion before ownership and wait through temporary initiative on the exact paid opener or queued child. The intermediate Fast run passed 8/8 in 6.20 minutes. After additional timing corrections the focused Release build and 75 callback, 11 admission, 178 ownership and 8 world checks passed in 51 seconds. DLL `4c6aa327a4ac0fe67e487d160f8ea51d631d5fc945a10dcea4db5df86b956c88`. Native timing, payment, on-foot comparison and turn-based opener eligibility remain open.

Separate offline size check **failed** at 10,490,368 bytes combined, 4,608 above the existing limit. No integration, release or deployment. Independent review complete for this offline scope. The original `crowded-attacks-20261221` ledger reached 204.47/210 minutes, 124 settled entries. No new native run or approval. Shared access returned to Cavalier at 21:48 UTC. Keep earlier failures and exhausted batches closed. The private 174-row worksheet is outside Git. Require fresh authorization, Candidate checks, reservation, guarded WhatIf, a disposable profile and independent restoration for any future live work.

# Opening Charge draft - 21 December 2026

See [opening Charge](docs/OPENING-CHARGE.md) before resuming this branch.
Code and tests at `2e536da3` support a real-time precombat order under the
ordinary mounted checks. Fast and six focused suites passed 9/9 in 3.56 minutes.
Review identified combat-entry lifetime issues, now corrected offline. Native
initiative, movement and exact payment remain unverified. Keep the turn-based
opener and surprise limitations explicit. No release, installation or merge.

## Mounted vendors and kingdom management · 21 December 2026

[PR #115](https://github.com/howardreith/KingmakerMountedCombat/pull/115) on `codex/kmc-kingdom-vendor`.
Product and test checkpoint `095cca1c` passed the focused DATA playtests on disposable campaigns.
One click took the selected mounted rider to the merchant or throne table. Trade, management Exit,
saving and cold reload passed. Autofill preserved slot 9 on direct return and deliberate removal
through a settlement. All 26 launch transactions restored. Windows Fast passed 9/9 and the
attack harness passed 1,331 checks. See the [handoff and downgrade caveat](docs/MOUNTED-KINGDOM-VENDOR-HANDOFF.md).

# Cavalier current status · 20 December 2026

## Sprint 07 native milestone · 20 December 2026

**The Order of the Flame is written, and its five plans passed in the game on two builds.** Source `69670465`, Candidate 17/17, exact restoration of all 7 attempts, 109.45 of 180 validation minutes. Two earlier attempts failed; the record says why. What the plans do not show is listed in the record. The class stays hidden. [Sprint 07 record](docs/missions/cavalier/SPRINT-07-NATIVE.md)

## Sprint 06 native milestone · 20 December 2026

**The Orders of the Shroud and the Paw are written, and their four plans passed in the game.** Source `0901af26`, `0d242bac`, `4b9fb911`, `aefc019e` and `9b8744d7`, exact restoration of all 8 attempts, 154.62 of 180 validation minutes. Four earlier attempts failed; the record gives each cause. Three of the passes were made on an earlier product and stand under plans06-codex-r07 and review06_clock. What the plans do not show is listed in the record. The class stays hidden. [Sprint 06 record](docs/missions/cavalier/SPRINT-06-NATIVE.md)

Next is private Sprint 08 qualification. The class remains hidden on main.

**Sprint 05 is on main:** merged as `9285b382` (#105), `908896b5` (#108), `9e5c6f19` (#106) and `0aeed110` (#107), branches kept, after `exit05-codex-r02` accepted it.

## Sprint 05 natively validated · 19 December 2026

**The Orders of the Sword, the Lion and the Cockatrice are written, and their five plans passed in the game.** Sword and Lion passed on the first product build; the two Cockatrice plans were repeated and passed on the second, after a correction of Steal Glory, and by the ruling of `cockatrice-codex-r05` the other passes stand. Source `edacec72`, Candidate 30 of 30 in 15.83 minutes, exact restoration of all 9 attempts, 101.62 of 360 validation minutes. Two first attempts failed because of the lab (a reader and a distance), not the product; the record says why. What the plans do not show is listed there too. The class stays hidden. [Sprint 05 record](docs/missions/cavalier/SPRINT-05-NATIVE.md)

## Sprint 04 natively validated · 19 December 2026

**Mighty Charge, Supreme Charge and the Gendarme are written, and their three milestone plans passed in the game on one build.** Source `eec0e7ef`, Candidate 32/32, exact restoration, 123.03 of 360 validation minutes. What the plans do not show is listed in the record. Codex accepted every child and the new native plan engine: a reviewed JSON plan plays real commands in the isolated fixture, records a structured trace, and readers judge it. The class stays hidden. [Sprint 04 record](docs/missions/cavalier/SPRINT-04-NATIVE.md), [plan engine](docs/missions/cavalier/NATIVE-PLAN-ENGINE.md)

## Sprint 03 integrated; weekend assignment for Sprints 04 to 08 started · 18 December 2026

**Sprint 03 is on main.** Pro accepted it and the owner ordered the merge: #99 as `68d37f96`, #100 as `607afd67` (merge commits, branches kept). The integrated tree `df3421d0` equals the reviewed `0dd4a6a9` exactly. This supersedes "nothing is merged" below. The Sprint 03 ledger ends at 313.6 of 420 minutes.

**Sprint 04 is in progress** under the owner's weekend assignment (hard stop 20 December 20:00 UTC; Claude develops, Codex reviews directly, 1,440 validation minutes across Sprints 04 to 08). The review controller works, but the charter's sprint kit was never supplied, so the manual charter workflow applies. Hidden Sprints 04 to 07 may merge to main once accepted; Sprint 08 stays a private candidate. The class stays hidden. [Sprint 04A record](docs/missions/cavalier/SPRINT-04A-MIGHTY.md)

## Sprint 03 natively validated after Pro's third review · 18 December 2026

**Both drafts are ready for the owner's and Pro's integration decision.** R3.1 to R3.4 are corrected. Each Sprint 03 scenario has a passing native run with exact restoration, on three combined builds named in the packet. 03A draft #99: source `24d28dea`, Candidate 26/26. 03B draft #100, also the combined source: `d4e19e20`, Candidate 29/29, DLL 17,408 bytes below 10 MiB. 313.6 of 420 validation minutes spent. The class stays hidden; nothing is merged or released. This supersedes every older Sprint 03 section below. [Packet](docs/missions/cavalier/SPRINT-03-REPORT.md)

## Sprint 03A frozen after Pro's third review · 18 December 2026

R3.1 is corrected and independently accepted. Frozen source `24d28dea`, Candidate 26/26 (ledger row 66). Its Tactician scenarios passed natively inside the combined 03B packages. Draft #99 stays open for the owner's and Pro's decision. This supersedes the section below. [Record](docs/missions/cavalier/SPRINT-03A-TACTICIAN.md)

## Sprint 03 corrected after Pro's second review · 18 December 2026

**Both drafts are ready for the owner's and Pro's decision; integration is not recommended yet.** F1 to F6 are corrected offline and independently accepted. 03A draft #99: source `c9a78484`, Candidate 26/26. 03B draft #100, also the combined source: `68cd5e9b`, Candidate **29/29** (ledger row 39), DLL 10,463,232 bytes (22,528 below 10 MiB). 199.57 of 420 validation minutes spent. Native evidence is unchanged: share-04 and swift-01 passed on an earlier source; no corrected source has run in the game. Packages, WhatIf and launches stay paused until the owner resumes them. This supersedes the older Sprint 03 sections below. [Consolidated report](docs/missions/cavalier/SPRINT-03-REPORT.md)
## Sprint 03A re-frozen after Pro's second review · 18 December 2026

**Frozen 03A source H = `c9a78484a26585ffabcc59a6a8d497208aae2fff`** (this records commit follows it); it supersedes `c075b443` below. Windows Candidate on H: **26/26** in 8.5 minutes (ledger `cavalier-sprint03-20261217` row 38; adds the combat lease probe), log SHA-256 `d88f3870d8c5c698b17b7b20795fa89339b796161c48c51ba93e4fbac2fcf73d`, Release DLL `9a419fe9d6f2dcf620a5ebb6a018c9b4bd38dd262d81b1efac0373e2beff1a4f`, 10,415,104 bytes (70,656 below 10 MiB). Validation spent 187.12 of 420 minutes.

- **F1** a feat held only through a share never passes to a pet: the entitlement check, the native `ShareFeaturesWithCompanion.OnTurnOn` (load, area change) and the level-up preview copy.
- **F2** the combat scenario declares its own commands to the party lease, judges a refused command as the engine marks it, and keeps the main character outside both casters' range.
- **F3** a hire's level-1 Tactician pick is consumed once.
- Two audits asked whether genuine lifecycle and combat runs could pass; their findings are corrected (native final death, native base CMD total, layout record). A replay on the hub's shipped navigation graphs fits both layouts from 82 of 82 starts (`analysis-cache/cavalier-sprint03-20261217/navmesh/`).

Offline only: no package, WhatIf or game run; live work stays paused at the owner's direction. [Sprint 03A record](docs/missions/cavalier/SPRINT-03A-TACTICIAN.md)

## Sprint 03 ready for Pro's final review · 18 December 2026

03A draft #99 frozen at source H `c075b443` (records `1663bf4f` on the 03A branch); 03B draft #100 targets it (merge base == H) at source `a2a8b2ae`: Banner and Greater Banner, the Banner charge observation, Sprint 02 strike rows attributing the Banner term, the combined party and persistence pair (real-time and turn-based cold), two capacity reductions. Combined Candidate 28/28 (ledger row 37), DLL 10,464,256 bytes (21,504 below 10 MiB). Validation 178.62 of 420 minutes. Native: share-04 and swift-01 PASS (03A); everything corrected or added since is offline only because live runs remain paused at the owner's direction. Recommendation: do not integrate until the declared native runs qualify the corrected sources. [Consolidated report](docs/missions/cavalier/SPRINT-03-REPORT.md)

## Sprint 03A frozen for Pro's review · 18 December 2026

**Frozen 03A source H = `c075b4435273894c14dca6ff09792e89add80ab9`** (this records commit follows it). Windows Candidate on H: **25/25** in 8.45 minutes (ledger `cavalier-sprint03-20261217` row 35; focused selections incl. the Tactician, lifecycle and combat readers, Challenge and Display), log SHA-256 `cf55a9ba3aa9604efec3082e8932bd4fcc29c52bc9591e3d96b5b4efa03cce0`, Release DLL `0be4e52a67b4328318a466b9985655be83976b53b7bcf8fcda7b9c28c71eb743`, 10,404,864 bytes (80,896 below 10 MiB). Validation spent 157.85 of 420 minutes. After the freeze review (FREEZE WITH NOTES) the branch added offline share persistence (`319846a6`, load repays a dropped carried fact), the level-up copy strip that native copies need (`f5b1cb04`: preview and plan units carry no buffs) and a strip retry (`c075b443`); each reviewed. Earlier Candidates on `114e6ad0` (row 32) and `dff8c69a` (row 34) are superseded; the one on `4700f71f` was stopped (void). No package, WhatIf or game run since the owner's decline; nothing in this section is native evidence. 03B carries H by merge.

## Sprint 03 review corrections (03A) · 18 December 2026

Pro reviewed #99 at `662f0763` and the Banner branch at `8a37f976`: **changes requested**, continued development supported. The owner withdrew any minimum session wait and kept the declined Banner package, WhatIf and live step paused; since then no package, WhatIf or game run has been made. All corrections below are offline (source, readers, model and compiled-probe tests) and were independently reviewed.

- **R1** `3d6b8110`: no minimum session age; invalid, noninteractive and future session records still refused; a stale launch preflight is refused and refreshed at once. It also removed the wait for the Sprint 02 Strike stable IDs. No separate independent review was made; the freeze review below verified it.
- **R3** merged at `557cb1ee` (branch `codex/kmc-cav-03-tactician-r3`, `bf8fdbb4`): the recast is a transaction (stage and validate new shares, unwind only them on failure, retire the old ones on success); a clean native refusal skips that recipient as native `ContextActionApplyBuff` does; add-if-absent sources (`AddTemporaryFeat`, `AddFeatureToCompanion`, `ShareFeaturesWithCompanion`) are reconciled while their source stays valid.
- **R4** merged at `06e4f74c` (branch `-r4`, `82e83949`): the Tactician reader proves each claim (paid command, variant and native feat binding, continuity, named recipient through each expiry, native tick clock with a one-frame bracket); driver record version 2. Replay of the intact receipts (original verdicts kept: share-04 PASS, swift-01 PASS): share-04 31/37 and swift-01 45/51 under the stronger reader, every failure "not recorded by this driver version".
- **Lifecycle scenario** `cavalier-tactician-life` merged at `d09442a3` (branch `-life`; as written `3e037a71` REJECTED, corrected `f7a876e3`, `c4aefa2a`, `1196569a`): Coordinated Defense CMD effect through native `RuleCalculateCMD`, a recipient's death, a level-up and a retraining (native direct respec into Fighter) during a share.
- **Combat scenario** `cavalier-tactician-combat` merged at `114e6ad0` (branch `-combat`, `ec1c0c11`): native standard and swift debits in turn-based combat and swift contention with Challenge in both orders.
- Older hidden checkpoint: what was observed at load is recorded; its level 9/17 outcome is not observed.
- 03A source `114e6ad0222c57ecc98283d6584a0d30c38b24c5`: Windows Candidate 24/24 in 7.9 minutes (ledger `cavalier-sprint03-20261217` row 32; focused selections incl. the three Tactician readers and Challenge), Release DLL `057dd71f...`, 10,403,328 bytes (82,432 below 10 MiB). Validation spent 133.13 of 420 minutes. Superseded: `319846a6` changes the product, and the next Candidate runs on it.
- **Freeze review** of source `114e6ad0` and records `02face41`: freeze with notes, addressed in `319846a6` (source and tests) and the records commit after it. Tactician share persistence is now covered offline: 32 compiled-probe checks save and load the production share component with the game's save settings in the native `PreSave`, `PostLoad` and `TurnOn` order. One load defect is corrected: a carried reference dropped at load now recreates the fact at `TurnOn` while the share lasts, unless another holder or source has it. The contract map gives each item's status (native, offline, written not run, none). Direct runs on `319846a6`: components 1,681/0, `Test-CavalierTactician` 172/0 (probe 83/0), Chassis 241/0, the three Tactician readers 268, 112 and 99 PASS, `Test-PersistenceContracts` 228/0, `Test-CavalierChallengeFixture` 3,787 PASS, `Test-CavalierDisplay` 31/0. Release DLL 10,403,328 bytes. No package, WhatIf or game run.
- **Review of `319846a6`**: accept with findings, corrected in `f5b1cb04`. F1: natively the level-up preview and plan copies have no share buffs (`UnitStripConverter`), so the old strip left the temporary feat in them. The real unit's carriers now strip both copies, and independent owners stay. Tested on a native-shape copy; reverting the fix fails a named check. F3: the first `TurnOn` after any load repays a share's debt. F2 and F4 are recorded. The Candidate on `4700f71f` was stopped (void, superseded). Direct runs on `f5b1cb04`: components 1,681/0, `Test-CavalierTactician` 176/0 (probe 90/0), Chassis 241/0, readers 268, 112 and 99 PASS, `Test-PersistenceContracts` 228/0, `Test-CavalierChallengeFixture` 3,787 PASS, `Test-CavalierDisplay` 31/0. Release DLL 10,404,864 bytes.

Unobserved in game until the owner resumes live runs: every correction above, the lifecycle and combat scenarios, persistence (offline round-trip only; dispel has no coverage), and the whole of 03B. [Sprint 03A record](docs/missions/cavalier/SPRINT-03A-TACTICIAN.md)

## Sprint 02 integrated; Sprint 03 in progress · 17 December 2026

**Sprint 02 is on main.** Pro accepted it for integration. #96 merged as `3e97e24d608cc390d4b97338e7d8eaebfbf6bc57` and #98 as `7ae2de1ed2be9b9c4aaf2281677909ffc67f009e` (merge commits; both branches retained). The integrated tree `41baff13` equals the reviewed combined rehearsal plus #98's four records files. The clean integrated checkout passed Windows Candidate 23/23 and the diagnostic package 12/12; its Release DLL `fe2da726` is byte-identical to the tested combined DLL and matched all three serializer fingerprints. Ledger `cavalier-sprint02-20261214` closed at row 338 (573.59 of 690 minutes). No game run. [Integration record](docs/missions/cavalier/SPRINT-03A-TACTICIAN.md#sprint-02-integration-phase-1)

**Sprint 03 launched** at 17:25:25 UTC with a 36-hour deadline of 19 December 05:25 UTC and ledger `cavalier-sprint03-20261217` (420 minutes). Developer Claude, manual charter workflow, independent local review. 03A Tactician is in draft [#99](https://github.com/howardreith/KingmakerMountedCombat/pull/99); 03B Banner follows from 03A's reviewed source. The class stays hidden. No merge of Sprint 03, release, version change or installation. The sections below are history.

## Sprint 02 ready for Pro’s integration decision · 17 December 2026

This update supersedes the earlier hold below. **Save-05, Cold-05 and Ranger-07 all passed raw and final** on draft #98 source `c38e9a1e65ac23220e7953b9a010fac7fc9d9df1`. No conditional slot was used. #96 remains frozen at `92003b1a32bf9749ade3121b15ab751d2a6583f0`. Leave both drafts open for Pro. The class stays hidden. No merge, release, installation or Sprint 03 work.

- Cold-05 recognized the exact active L3 origin on the first callback. It excluded the stock −2, preserved descriptor 25 and the paid debt, reached natural expiry and paid once for Dismount. The fresh Manual was inspected read-only. The writer saw one Challenge mark around the write, the settled consumer saw none. Both recorded 0/1 uses.
- Ranger-07 delivered a stock mounted charge on its own Horse. The miss showed +2 attack, −2 AC and no borrowed modifiers. It supplies no damage-on-hit result.
- Standalone Candidate 20/20 and combined 23/23 against main `90aab3af` including #97. Both packages 12/12 with identical tested member bytes and all three reference fingerprints matched per build. Combined `ff4053ba` is offline evidence with 43,520 bytes left below the DLL cap.
- The three protected transactions restored exactly. Both windows were returned. The ledger through row 336 retains all 28 historical and new Charge results, 16 final passes and 12 failures. Charged 33,819.2 of 41,400 seconds, 7,580.8 seconds left, deadline 18 December at 19:00 UTC.

[Verification and contract map](docs/missions/cavalier/SPRINT-02B-STRIKE.md#contract-map-for-integration-review) · [Evidence and ledger](docs/missions/cavalier/SPRINT-02B-EVIDENCE.json)

## Charge closeout · 17 December 2026

**HOLD integration.** Pro has two outstanding gameplay checks. Ranger-06 failed at the mounted route check before the ordinary charge. Save-04 passed. Cold-04 found a real −2 AC regression on the first eligible frame after loading. The armor correction passed offline qualification. Both authorized Ranger attempts and both writer slots are spent. Cold-03 was withheld after the final Save-03 failure. A new ordinary Ranger experiment and a new matched writer and consumer require separate authorization. No previous Manual can establish behavior on the corrected candidate.

[Contract map and experiments](docs/missions/cavalier/SPRINT-02B-STRIKE.md#overnight-native-observations--17-december-2026) · [Evidence index](docs/missions/cavalier/SPRINT-02B-EVIDENCE.json) · [Save-02 recovery](docs/missions/cavalier/SPRINT-02B-SAVE-02.md)

- Draft #98 source `70b95ab3dab5a11d2be2357f87e3cd6201b4387e`. Latest native source `159319bda3abab73d4bfb82c416ce43e8503df00`. Source and final records belong to separate commits. Draft #96 remains at `92003b1a32bf9749ade3121b15ab751d2a6583f0`.
- Both recovery incidents were separately authorized, guarded and verified. The original Save-02 and Save-03 final failures stand. The three overnight sessions independently restored settings, installation, profile, caches and protected saves.
- Across the 25 Charge launches there were 13 final passes and 12 final failures. Ledger `cavalier-sprint02-20261214` through entry 321 charged 31,838.2 of 36,000 seconds. 4,161.8 seconds remain under the 600-minute ceiling. Deadline 17 December 2026 at 19:00 UTC. Remaining time does not authorize another attempt.
- Keep both PRs in draft for Pro. Cavalier stays hidden. No integration, release, version change, installation, or Sprint 03 start.

## Charge recovery and bounded continuation · 16 December 2026

**DATA restoration verified. Integration on hold.** [Save-02 recovery](docs/missions/cavalier/SPRINT-02B-SAVE-02.md) passed both guarded stages and independent verification. The original final FAIL and its ineligible checkpoint stand. No Cold-02. The recovery branch stays separate. Pro accepted qualification and closed the first mounted miss and saved-generation reader issues. The ordinary mounted comparison and post-load armor still need game evidence.

The owner extended the same ledger to 600 minutes through 17 December 2026 at 19:00 UTC. At row 277, 27,131.2 s were charged and 8,868.8 s remained after the recorded adjustment. Keep draft #96 frozen at `92003b1a` and #98 in draft. No Sprint 03. See the [new batch](docs/missions/cavalier/SPRINT-02B-STRIKE.md#ranger-and-cold-closeout-batch).

### Historical stop at row 277

**Hold protected DATA work and integration.** Save-02 has raw PASS and final FAIL. Kingmaker exited. The Mods, protected saves and profile inventories match the snapshots, but the saved-height change blocked PlayerPrefs and UMM restoration. Keep the lock intact pending authorization for exact guarded recovery. See the [incident and pins](docs/missions/cavalier/SPRINT-02B-SAVE-02.md). No Cold-02 launch or substitution of Save-01.

[Draft #98](https://github.com/howardreith/KingmakerMountedCombat/pull/98) qualified `e3fa19c8512e22ce9678c4642cb9fb7df6396758` and the disposable combined rehearsal `9236fcb8` with main `90aab3af`. Windows Candidate passed 20/20 and 23/23, both packages passed 12/12, and all three compiled fingerprints matched for each. [Draft #96](https://github.com/howardreith/KingmakerMountedCombat/pull/96) remains frozen at `92003b1a`. [Decision packet](docs/missions/cavalier/SPRINT-02B-STRIKE.md#qualification-and-native-decision-through-row-277) · [Evidence index](docs/missions/cavalier/SPRINT-02B-EVIDENCE.json).

Miss-01, Save-01 and Company-01 passed. Ranger-03/04, Cold-01 and Save-02 failed. The Ranger setup worked, but no charge corridor was found. The cold armor observation remains open. Keep 12 final passes and eight failures across Charge. Through row 277, `cavalier-sprint02-20261214` has 1,668.8 of 28,800 seconds left before 19:00 UTC on 16 December. No additional attempt or Sprint 03 start.

### Historical build hold through row 233

**Hold integration.** [Draft #98](https://github.com/howardreith/KingmakerMountedCombat/pull/98) now has independently reviewed source `2423e9b83e3950860592f88183244923ba914ab9` for qualification. See the [correction map](docs/missions/cavalier/SPRINT-02B-STRIKE.md#qualification-handoff-for-2423e9b8) and [evidence index](docs/missions/cavalier/SPRINT-02B-EVIDENCE.json). The 2,052 synthetic checks passed. Static combined review with main `90aab3af` found no material conflict. Release builds await approval. The combined size, Candidate, package checks and live experiments remain open. No launch or installation change in this pass.

The owner’s later assignment supersedes the row 217 stop below. The same ledger `cavalier-sprint02-20261214` through row 233 has charged 21,399 of 28,800 seconds. **7,401 seconds remain** through 19:00 UTC on 16 December 2026, including the 600-second launch reservation. The five selections are Ranger-03, Miss-01, Company-01 after successful Ranger setup, Save-01 and Cold-01 after a verified producer. No automatic retries. Reacquire both DATA windows before qualification. Keep the earlier nine final passes and four failures. [Draft #96](https://github.com/howardreith/KingmakerMountedCombat/pull/96) stays frozen at `92003b1a`. Both drafts must be accepted and integrated on origin/main before Sprint 03 can start. Its clock is unstarted.

### Earlier handoff through row 217

**Hold for Pro.** [Draft #98](https://github.com/howardreith/KingmakerMountedCombat/pull/98) implements Cavalier’s Charge at source `341d25622a83cb31b680b652d4427b1cf3b40e1f`. The [Charge record](docs/missions/cavalier/SPRINT-02B-STRIKE.md#engineering-closeout--16-december-2026) and [evidence index](docs/missions/cavalier/SPRINT-02B-EVIDENCE.json) preserve nine final passes and four failures. Real-time and both turn orders passed. The ordinary mounted Ranger comparison stopped before combat twice. Company shares that setup and was withheld. A first eligible mounted miss remains unobserved.

Both DATA windows were returned after verified restoration. Ledger `cavalier-sprint02-20261214` through 217 has 554 seconds left of 360 minutes, below the 600-second launch reservation. No further Ranger attempt is authorized. Keep both PRs in draft.

[Draft #96](https://github.com/howardreith/KingmakerMountedCombat/pull/96) is frozen at [records A](https://github.com/howardreith/KingmakerMountedCombat/blob/92003b1a32bf9749ade3121b15ab751d2a6583f0/docs/missions/cavalier/SPRINT-02A-ACCEPTANCE.md). Types-07 passed in full. The earlier Types failures stand. Charge branches from the accepted source `55998bac`, so use A for the final 02A status. The earlier handbacks below are historical.

## Sprint 02A engineering handoff, 16 December 2026

**Types-07 passed in game and at final validation.** [Draft #96](https://github.com/howardreith/KingmakerMountedCombat/pull/96) has source H `55998bac3fd65c82667825aef8a6e011fc60d6c7`. The new records-only A is its direct child. One stock throw hit the construct and dealt one unamplified point to the marked skeleton. The same run established the second paid mark, living combat-end expiry, full ordinary control identity, zero remaining uses through 19 and the same 15 HD Horse. The six earlier failures stand. Types-08 was never admitted. No displaced-miss exception was used.

All 30 original pairs remain intact, with eight final passes and 22 failures. Independent restoration passed on entry 164, including installation, settings, profile, caches and protected saves. One isolated load, zero writes and no lock or process remaining. Both DATA windows were released. Waking Rune retains priority.

Ledger `cavalier-sprint02-20261214` through entry 164 has 15,830 s charged, including 3,800 s in launches. All entries settled. The 300-minute limit left 2,170 s before handoff. The deadline remains 16 December 2026 at 19:00 UTC.

See the [contract map](docs/missions/cavalier/SPRINT-02A-ACCEPTANCE.md), [indexed receipts](docs/missions/cavalier/SPRINT-02A-EVIDENCE.json) and [delivery evidence](docs/missions/cavalier/SPRINT-02-CHALLENGE.md#types-delivery-and-control-identity). Pro closed PRO-02A-01 through -05. The new checks address -06 and -07. Active-mark cold load remains unobserved. The cold checkpoint was post-combat with one of two uses and no marks.

Independent local review accepted H, tests, the five working records, C02A-1 through C02A-3 and the complete original PASS pair for the engineering handoff. PRO-02A-06 and -07 are resolved. The reviewer checked all 36 ordinary control features, both payments and the native damage, closure, progression and restoration receipts. The review reconciled 90 core and 202 supporting hashes, 43 WhatIf logs, 28 correction logs, 13 launched package sets plus the offline package, 40 original reader blobs and the full ledger. This was read-only review of source and retained evidence. It did not repeat tests, inspect the live machine or verify the subsequent commit and remote refs.

At 00:15:41 UTC the authorized 300 → 360 minute adjustment preserved all 164 charges and prior adjustments. The cumulative balance at handoff is **5,770 s (96 min 10 s)**. Active-mark cold load, detached revival and direct incoming AC after death remain unobserved.

Keep #96 in draft. Freeze H and its records-only child A. Start `codex/kmc-cav-02-strike` at H with `codex/kmc-cav-02-challenge` at A as the target. Verify the merge base is H. The [event map](docs/missions/cavalier/SPRINT-02-CHALLENGE.md#02b-preparation-before-production-work) and [offline adapter](docs/missions/cavalier/SPRINT-02-CHALLENGE.md#executable-charge-test-adapter) cover 14 contracts and 172 planned cases. Carry them forward to the real charge implementation. Keep the single rider attack separate from the native armor duration. No Charge gameplay credit, integration or release is implied.

## Earlier Sprint 02A Types handback, 15 December 2026

**HOLD for Pro. Both authorized Types attempts failed.** [Draft #96](https://github.com/howardreith/KingmakerMountedCombat/pull/96) remains open at source H `9a0c46d6ff2be1a199444ea4a9339677fddd2880` plus the records-only packet A. Types-05 delivered the required secondary point and stopped during withdrawal. Types-06 spent the flask without secondary damage. It independently recorded both withdrawals, living construct mark expiry on `CombatEnded`, and the original Cavalier at L19 with **0 remaining of 7 maximum** and the same 15 HD Horse. The final control identity comparison is missing. No run completed the full route. Neither the earlier splash nor a reader replay fills that gap.

Both transactions restored the original installation, settings, profile, caches and protected saves. Each isolated copy admitted one foundation load and zero writes. Independent checks confirmed process exit, no authorization or lock, and both DATA windows were returned. All 29 original verdict pairs stand, with seven final passes and 22 final failures.

**Ledger `cavalier-sprint02-20261214` through entry 153** has 14,977 s charged against the authorized 16,200 s and 1,223 s (20 min 23 s) left. All entries are terminal. The deadline remains 16 December 2026 at 19:00 UTC. No Types slot remains. The conditional 360-minute ceiling and 02B production have not started.

See the [contract map and decision](docs/missions/cavalier/SPRINT-02A-ACCEPTANCE.md), [hashes and reader identities](docs/missions/cavalier/SPRINT-02A-EVIDENCE.json) and [qualification, receipts and diagnosis](docs/missions/cavalier/SPRINT-02-CHALLENGE.md#final-types-batch). Resolve A with `git log -1 --format=%H -- docs/missions/cavalier/SPRINT-02A-ACCEPTANCE.md` on the draft at handback. H is its direct parent. The PR body gives both full identities.

## Earlier Sprint 02A correction closeout, 15 December 2026

**Hold final acceptance.** Draft [#96](https://github.com/howardreith/KingmakerMountedCombat/pull/96) has combined source H `b82648b80c3f8519db8d679524fda7224f666101`. The following records-only commit is A. The active deadline is 16 December 2026 at 19:00 UTC. Ledger cavalier-sprint02-20261214 through entry 142 has 13,279 s charged out of 14,400 s and 1,121 s (18.68 min) left. All 27 launches have settled with seven original final passes and 20 failures. No game or protected build window remains reserved for Cavalier.

Overlap-04 passed through retraining and multiclass. Life-04 and mounted-04 have raw PASS, original final FAIL and corrected gameplay reader PASS. Types-04 proved normal secondary damage and a paid construct mark, then failed before combat exit and L19. H corrects the wrong withdrawal asset and passed offline Candidate 14/14 plus package 12/12. The fix has no game result. No applicable attempt remains. Preserve the older failures and recoveries. No recovery repeat, re-run, merge, release or public class offer.

[Pro acceptance packet](docs/missions/cavalier/SPRINT-02A-ACCEPTANCE.md) · [Evidence index](docs/missions/cavalier/SPRINT-02A-EVIDENCE.json) · [Development record](docs/missions/cavalier/SPRINT-02-CHALLENGE.md#final-correction-qualification)

Only after Pro accepts 02A, freeze #96 and start `codex/kmc-cav-02-strike` from the accepted H targeting #96 at A. Preserve the [Charge adapter and event map](docs/missions/cavalier/SPRINT-02-CHALLENGE.md#executable-charge-test-adapter), native shell, ChargeOwner and existing mounted controller. The eligible attack bonus ends at its roll, even on a miss. The armor exemption follows the native buff. No 02B product work has started.

## Earlier Sprint 02A correction declaration

The owner extended the deadline to **16 December 2026 at 19:00 UTC**. [One correction batch](docs/missions/cavalier/SPRINT-02-CHALLENGE.md#owner-correction-batch-declared-15-december-after-entry-112) has bounded attempts for four open routes. Pro closed PRO-02A-01 through -03. The ledger ceiling remains 240 minutes. Keep #96 draft and Cavalier hidden.

## Earlier Sprint 02A handback

Pro accepted recovery at `52fa93de`. Exact state was independently verified at 17:47 UTC. L11-01 stays gameplay PASS and final FAIL. L11-02 and L12-01 passed. Both overlap attempts, life-03, mounted-02 and types-02 failed. All authorized selections have settled. Both DATA windows went back to Gun Chemist after verified restoration. Combined source H `4006c114` passed Windows Candidate 13/13. [Independent review packet and contract map](docs/missions/cavalier/SPRINT-02A-ACCEPTANCE.md) and [evidence index](docs/missions/cavalier/SPRINT-02A-EVIDENCE.json) cover all 20 launches. At row 112, 73.78 of 240 validation minutes remain. No further attempts are authorized. Hold final 02A acceptance and 02B production. Deadline remains 19:00 UTC on 15 December.

## Cavalier development history

- Sprint 01 is closed and integrated: #90, #91 and #92 merged with merge commits into main
  `32c9b20fb45fea21b8b06b2ca190869d1bd55236` (version 0.2.22), verified in a clean checkout (combined Fast 13/0). Native receipts:
  `runtime-evidence/cavalier-create-ac9ecd65-live-1`, `cavalier-cold-ac9ecd65-live-1`, `cavalier-paw-328b0a64-live-1`,
  `cavalier-paladin-closeout-live-2` (all PASS) and the preserved FAIL runs; route and acceptance map:
  `docs/missions/cavalier/SPRINT-01-NATIVE-ROUTE.md`; control-identity audit: `docs/missions/cavalier/control-identity-audit-20261214.json`.
  Ledger `cavalier-sprint01-20261212` closed at 177.68 of 240 minutes.
- Sprint 02A is active on draft PR #96. Sprint 02 resumed at 19:00:55 UTC on 14 December 2026. The fixed deadline
  for both children is 19:00 UTC on 15 December. The adjusted ledger `cavalier-sprint02-20261214` carries 645 seconds
  (10.75 minutes) across the six existing entries, with 229.25 of 240 minutes available at adjustment.
- Pro accepted the frozen Horse diagnostic at `0dd0aeef`. Its first run, `cav02-foundation-horse-01`, passed all 12
  assertions with one Cavalier 1, one Horse and one Challenge use. Both readers verified the producer Manual. Mods,
  profile and protected saves settled, and the lane was returned. The earlier missing Horse remains unexplained.
- Pro requested a legal-command control at `e1f6c6ce`. The R1 and R2 follow-up at `8069da37` passed Fast 7/7,
  including 29 compiled-adapter checks. The first L5 fixture at `81db0f70` passed Fast 13/13 before a source
  inspection found a contradictory post-load guard. Pro closed R1/R2 and accepted the corrected fixture at
  `ed42327e` for bounded qualification. Its Windows qualification and full WhatIf are recorded below.
  The separate on-foot rules driver covers six refusal commands and eight attack cases. Its synthetic reader passed
  61 checks. The separate spent-use checkpoint and read-only reload take the same owner through a native save
  and a fresh process. The fifth L5 selection drives native life transitions and kill attribution on two disposable
  foes. The expanded reader passed 107 synthetic checks. The first fixture has one preserved live failure. The separate L11 and L12 drivers sample source eligibility at the incoming AC event
  of eight attack cases each. The third selection covers two native L12 hires, overlapping marks, paid
  respec and Cavalier 12/Fighter 1. The expanded reader passed 157 synthetic checks. These three selections await native observations. A fourth selection exercises the L5 rider and Horse
  through native mount, Challenge, hostile-click and dismount controls. The reader now passes 174 synthetic
  checks. The fifth selection now has drivers for native undead/construct admission, secondary area damage,
  living-target combat-end cleanup and progression through Cavalier 19. Its combined reader passed 195
  synthetic checks. The latest reader reconciles the two mounted control clicks with the native ledger,
  rejects weapon observation faults and verifies the 15-HD Horse at Cavalier 19. It passed 213 synthetic
  checks. Pro accepted driver `6791c546` and final reader `d9c38f86` for qualification and the declared batches.
  The first fixture covers spending and marking. The later driver adds the ordinary character's full feature
  identity check. After the confirmed lane handoff, `ed42327e` compiled. Its Candidate gate stopped on
  one stale Steam bootstrap test in the shared harness (286 passed, one failed). The three later stages
  passed separately, including 844 Kingmaker assembly checks. Pro accepted the test-only correction at `71e3e09f`. On the original frozen DLL the corrected Candidate passed 16/16, including the
  shared harness at 287/287. The validated diagnostic ZIP reproduced the tested DLL and its full WhatIf passed.
  The separate complete driver at `d9c38f86` failed Windows compilation on the native opportunity target type.
  The observer fix at `3f6cafd3` and L11 unavailable-swift control at `7c0bc37c` passed their combined
  Windows Candidate gate 17/17. The 229 fixture-reader checks passed. The validated package matched the
  tested DLL, and eight full WhatIfs passed. With the separate frozen fixture, nine of ten plans have passed.
  The spent-use Manual must exist before the cold-reload WhatIf. Pro accepted the checker, opportunity-target fix and L11 control.
  The first frozen L5 attempt stopped before casting when the effective save menu was open. Both readers verified FAIL and restoration.
  Correction `83b5653a` observes the paired save policy and checks zero writable entries in combat. Gun Chemist returned both windows after its retest.
  The corrected Candidate passed 18/18. Its package reproduced the tested DLL and its full WhatIf passed for attempt 2.
  Pro accepted `83b5653a` for the qualified second L5 attempt. Attempt 2 recorded the act, daily debit and mark but failed on a missing swift setter observation. Both narrow attempts are spent and restoration verified. The call-site observer at `e081b195` passed Candidate 10/10 and package validation. Eight package-matched WhatIfs passed. Pro accepted the observer for the spent-use producer and remaining declared selections. The spent-use producer and cold reload passed, including both command costs, one owned mark, 1/2 uses after reload and exact restoration. Rules, life, mounted and types each failed on the first attempt with restoration verified. Source `97c5440c` groups the diagnostic corrections. The 279 synthetic checks passed and all six prior result pairs retained their verdicts. The first gate stopped at an absent external host helper in an extra historical test. The scoped Candidate on the same DLL passed 11/11, the package 12/12 and all seven matched WhatIfs passed. The [qualification record](docs/missions/cavalier/SPRINT-02-CHALLENGE.md#windows-qualification-of-97c5440c) preserves the failed gate. Pro accepted `97c5440c` for execution. Rules-02 passed and life-02 failed at revival, exhausting the original allowance. Both restored exactly. L11-01 reported raw PASS and final FAIL.

# Mounted Archery in real-time combat (2026-12-15, development)

Branch `codex/mounted-archery-real-time` from `32c9b20f`. This extends the [Sprint 5 rule](docs/KNOWN-ISSUES-SPRINT5-HANDOFF.md#the-final-ranged-movement-rule-r02).
Release 0.2.22 still applies the penalty only in turn-based combat. The new tooltip and both battle-log descriptions
explain the -4 penalty and the feat's reduction to -2.

Both modes evaluate the rider's actual ranged weapon roll once, after more than 3.25 seconds of normal mount movement.
Turn-based combat keeps the paired allocation including its endpoint allowance. In real time the mount's round event
depends on Standard cooldowns, so a mount that keeps moving need not receive it. The mod instead counts travel over
the preceding six seconds of unpaused combat. `UnitMoveController.Tick` advances that window with GameDeltaTime even
while stationary. Observers around `UnitMovementAgent.TickMovement(float)` (060018AA) count a frame only when the
current mount's agent changes horizontal position. Forced movement and charges are excluded before the tick ends.
No action or movement budget changes. Party combat exit, mode changes, disable and remount start fresh.

## PR 97 scripted spell approaches after 8336117

The mount's move to bring a rider's spell into range is marked `CreatedByPlayer` even for a background scene.
The real-time movement reader now checks the rider's command when the exact live approach owns that move.
Player orders, including a replacement move on the same mount, still count. Command routing and flags are unchanged.

- Linux offline, C# 7.3. `pwsh -NoProfile -File scripts/Test-MountedRangedMovementBehavior.ps1` reproduced
  the incorrect -4 after four seconds of scripted travel on the previous reader (**78/79**, 2.6 s).
  The fix passed **79/79** (2.3 s). The new tests also caught a blanket exemption for all approaches and
  an exemption that leaked to a replacement move (8.9 s with both controls).
- A temporary simulation ran the actual approach tick, move creation and release with simulated native range
  and motion. **82/82** passed (2.0 s), including 0 after the interrupted script and -4 for the player control.
- The SDK 10 component runner below also covered carried approaches and door movement, **126/126** (12.7 s).
  The six-pair adapter passed **43/43** (10.1 s), the header and load simulation **66/66** (7.0 s) and the
  Linux path-filter copy of `Validate-Source.ps1` **159/159** (40.1 s). `git diff --check` passed.
  No native encounter with an out-of-range scripted rider spell has been verified.

## PR 97 follow-up on 3ac6c91

- In Default mode a background scene can steer one mount or fire a rider's weapon. The real-time rule now
  skips a native scripted command driving that mount and the rider's matching scripted attack. Other pairs,
  player and AI orders, reactions and independent rolls remain eligible. Queued commands do not grant immunity.
- If combat resumes while a scene delays reattachment, pending movement now ages once per eligible game frame.
  Loading, pause and the existing combat restoration hold do not count. Only the selected world can advance or
  clear that history. Party combat exit, mode changes and disabling the mod clear it before reattachment.
- The optional save entry selects the current mounted owner. A detached pair from an earlier world with the
  same ID and generation used to make the lookup ambiguous and discard the entire party's movement history.
  No archive format changes.
- Linux offline, C# 7.3. `pwsh -NoProfile -File scripts/Test-MountedRangedMovementBehavior.ps1` passed **76/76**
  (2.0 s) against simulated game objects. Three new cases failed on the previous implementation. The six-pair
  adapter below passed **43/43** (14.3 s), including two different saved movement intervals, a repeated frame
  across reattachment and the earlier-world collision. Temporary copies caught **21/21** deliberately introduced
  movement faults (57.3 s) and **9/9** load faults (14.9 s).
- With the SDK 10 runners described below, the focused components passed **93/93** (23.3 s) and the in-memory
  header and load simulation passed **66/66** (8.6 s). The portable path-filter copy of `Validate-Source.ps1`
  passed **159/159** (50.5 s). `git diff --check` passed. Native validation remains pending.

## PR 97 first review corrections

- Leaving and rejoining combat individually preserves recent travel for the same mounted pair. A repeated party
  entry notification also keeps it. Party exit clears it. Unpaused cutscenes age the window while scripted
  movement and rolls remain exempt. Pausing still freezes the window.
- A real-time combat save with recent movement writes one optional `kmc-ranged-travel` member at the native
  header. It holds ordered intervals relative to the snapshot, including trips below the threshold. The SHA-256
  digest covers the exact main archive and all rows. The selected load restores each matching owner only after
  its attachment succeeds. No native actions, commands or clocks are replayed. The main schema stays at 4.
  Missing, corrupt, foreign or unsupported history leaves the regular load intact. Encoding over 128 KiB omits
  history with a diagnostic. Native archive write failures keep the ordinary save failure path.
- Linux offline review checks, C# 7.3. `pwsh -NoProfile -File scripts/Test-MountedRangedMovementBehavior.ps1`
  reproduced six failures on `df5b245` (1.3 s) and passed **61/61** here (1.1 s). The new permanent simulation
  exercises the production callbacks and attack service against stand-ins. It caught **11/11** deliberate faults
  (12.3 s). The same three focused component groups below passed **92/92** (7.6 s, SDK 10).
- The extended `chunk7/Test-Chunk7SixPairArchiveAdapter.ps1` source selection and actual methods passed **32/32**
  (4.7 s). A temporary header, storage and load-selection simulation passed **66/66** (4.9 s), including
  repeated saves, missing and damaged history, legacy archives, interrupted writes and a throwing diagnostic
  sink. Both used `dotnet build -c Release -m:1`, the SDK's Newtonsoft.Json and game stand-ins. The storage
  simulation substituted an in-memory ZIP and omitted the installed-game identity check. No human save touched.
- The portable path-filter copy of the source validator described below passed **159/159** (24.6 s).
  `git diff --check` passed.

## Initial offline checks on df5b245

- Linux, .NET 10 SDK, C# 7.3. Temporary runners used `dotnet build -c Release -m:1` and `dotnet` with the component
  project's source list. Ranged movement, feat contracts and relationships passed **89/89** in 8.3 s. An initial case
  expected a travel leg to expire 0.125 s too early. The corrected case checks both sides. A second regression
  reproduced an early penalty at 60 fps (88/89). Rounding only the final sum to microseconds fixed the threshold.
- Full component sources gave 1,638 passed and 25 failed (9.8 s). Base gave 1,633 passed and the same 25 failed
  (7.8 s). Failures concern native Windows file operations, save paths, fixture admission and tack symmetry.
- A separate temporary runner compiled the service, domain, movement readers and extracted production callbacks
  against simulated game objects. **68/68** passed (4.3 s), including two moving pairs, delayed combat joins, force
  and charge flags cleared during a tick, pauses, stale agents, feat withdrawal, mode switches and duplicate
  delivery. Nine deliberate faults were all caught (41.4 s).
- PowerShell 7.5.4 parsed `Test-MountedRangedMovementContracts.ps1` and compiled its C# 5 probe (1.6 s).
  `Validate-Source.ps1` gave 158 passed and one failure here (22.1 s) and on base (26.1 s). Its Windows path filter
  includes diagnostics on Linux. A temporary copy recognizing both separators passed 159/159 (32.7 s).
  The repository validator is unchanged. `git diff --check` passed.

## Pending verification

Windows Fast with `Test-MountedRangedMovementBehavior.ps1`, `Test-MountedRangedMovementContracts.ps1`,
`Test-MountedArcheryFeatContract.ps1`, `Test-PersistenceContracts.ps1` and `chunk7/Test-Chunk7SixPairArchiveAdapter.ps1`
needs the installed game assemblies. No native build, live run, deployment, package or release here. In game, check the
tooltip and combat breakdown with and without the feat in both modes. In real time, move for four seconds, stop
and fire immediately, then fire after three idle seconds. Expect one -4 or -2 entry on the first shot and none
on the second. Repeat with a disposable mid-combat save made just after moving and a cold load before firing.
Check pause, Charge, an unmounted shooter and a second stationary pair as controls. For a background scene,
compare a scripted mount with a player-controlled one. For delayed reattachment, let six seconds of unpaused
combat pass after loading before the rider reattaches. The first ordinary shot should have no penalty.

# Scene remount notice in the battle log (2026-12-13, development)

Branch `codex/scene-combat-log-only` from `7bc6411a`. When combat starts before a scene's automatic remount,
`MountedCombatHoldNotifier` now sends the explanation only to the desktop and controller logs. Only a log receiver
counts toward delivery, even if the banner subscribes first. The message no longer assumes the scene still controls
the pair. The same notice can occur during the settling delay or regroup. The exact cause in the reported encounter
is unknown. The C03 rule, initiative, actions, saves and other warnings are unchanged.

## Review corrections to `4a77dd02`

- **P3.** The controller log must come from the same assembly as Kingmaker's desktop log. A mod with an identical
  type name can no longer consume the notice before the real log subscribes.
- **P2.** `Test-ScenePlacementAttributionContracts.ps1` now subscribes instances of the installed desktop, controller
  and banner types without constructing the UI. It checks that the bus sees each receiver, then records the final
  UI call by object identity. It checks the production sender separately. The synthetic controller lookalike is
  a negative control. The reviewed build fails that control and lacks the new recording hook.
- Linux, .NET 10 SDK, temporary runner with a simulated bus and UI, `dotnet csc.dll -langversion:7.3` and `dotnet`
  (20.3 s including mutations). **87 passed, 0 failed**, including the four C03 behaviour checks as one group.
  The checks caught all six deliberate faults (missing desktop entry, missing controller entry, banner shown,
  foreign receiver accepted, disabled sender and disabled log flag). Earlier temporary runner attempts had a local
  variable collision, conflicting test assembly names and an incorrect output path. The corrected runner passed.
  PowerShell parsing, the embedded probe's C# 5 compile check with compatibility stubs and `git diff --check` passed.
- The Windows Fast check below and in-game verification remain pending. No game assemblies were available here.

## Original checkpoint at `4a77dd02`

- Linux, .NET 10 SDK, C# 7.3, temporary test projects. `dotnet build -c Release -m:1` and `dotnet` on the focused
  runner gave **87 passed, 0 failed** (22.9 s), versus 76 passed, 11 failed with the original notifier (17.0 s).
  The runner covered 74 existing scene, notice and arrival cases, 12 delivery cases and one group running the
  three C03 behaviour checks from `Test-ScenePlacementAttributionContracts.ps1` with a simulated event bus and UI.
  The original banner consumed the notice before the log subscribed. PowerShell parse and `git diff --check` passed.
- The unmodified component sources under `dotnet run -c Release` on Linux gave 1,617 passed and 21 failed (22.5 s).
  The failures cover save paths, native file operations and one tack symmetry check. That suite excludes the notifier.
- Pending on Windows with the game assemblies is `scripts/Test-Tiers.ps1 -Tier Fast -Focused Test-ScenePlacementAttributionContracts.ps1`,
  including validation of the controller log type. No mod DLL, package or live run. A scene that delays a remount
  until after combat should produce one battle-log entry, no banner and a normal remount when eligible.

# RELEASE 0.2.22 (2026-12-13, OWNER AUTHORIZATION)

Start here. After the Mudleaf change (PR #93, below) was pushed with its diagnostic package, the owner ordered: "Please merge
this PR and cut a new release." PR #93 merged as `ac8c2413` (head `cbcf2689`). Branch `codex/kmc-release-0.2.22` from main
`ac8c2413`:

- `12621e79` Docs: `docs/RELEASE-NOTES-0.2.22.md`, current release links in README and CURRENT-SUPPORT, issue ledger (scripted
  skill checks unchanged; turn-based skill checks not exercised).
- `0ba201ed` release: version 0.2.22 (`Info.json`, `version.json`, `BuildIdentity.cs`). **The release's product commit;
  tagged `v0.2.22`.** `BuildIdentity.RangedProvocationTrace` stays `false`.
- Gates at `0ba201ed`, workflow budget `release-0.2.22`, lab wrapper `analysis-cache/mudleaf-approach-20261212/release-0222/Gate-Release.ps1`:
  - **First Candidate run: FAIL, environmental, preserved.** `Test-Harness.ps1` 226/61: every failure was a runtime-transaction
    case refusing "Runtime state is ambiguous: Kingmaker=1" while another lab's private game copy
    (`C:\Dev\KingmakerFlightLab\game-copy`) was running. Every earlier step passed. The guard was not changed. Log
    `release-candidate-0ba201ed-run1-FAIL-game-running.log` `ce0fbfa7...`.
  - **Rerun with no Kingmaker process on the machine** (Flight paused, then left this machine; Waking Rune and Cavalier held):
    `-Tier Candidate -AssemblyTarget Kingmaker -Focused` the 0.2.21 Candidate set plus `Test-SkillCheckApproachContracts.ps1`
    `TIER CANDIDATE PASS=13 FAIL=0` (8.57 min; Test-Harness PASS, components 1638/0), then `-Tier Fast -Focused` the 0.2.21
    rest set (TB approach, seat, Trip, Bite, Mounted Shield, package admission and reuse, qualification packaging, base-game
    isolation, startup-smoke rewrite) `TIER FAST PASS=12 FAIL=0` (28.79 min, its own process). Logs
    `release-candidate-0ba201ed.log` `b16c7dd6...`, `release-rest-0ba201ed.log` `e0570987...`.
- Package (`scripts/Package.ps1 -ArtifactQualifier release` under Windows PowerShell 5.1, clean worktree on local alias branch
  `codex/mounted-combat-release-0222-native` at `0ba201ed`, 1.17 min, log `release-package-0ba201ed.log` `d35ad75e...`): ZIP
  `6dd334e045c803670584bf00a793e51450bb9ba6a8fd1cb7b19793003ca7702b`, DLL
  `ed7b6b3f407c1b92736be8586dfd2726f2a33d6b91b25e49380bc0625357b074` (the DLL both gate blocks built and tested), MVID
  `9b0077eb-746e-4079-a63f-c25a2e83e425`. Validator 12/0; Python's namelist is exactly the two members. Redacted copies:
  `docs/evidence/release-0.2.22/`. Published as GitHub release `v0.2.22` (Latest) with the ZIP and its manifest; the
  downloaded assets hash to the recorded values.
- **Startup smoke: not run** (the installed game holds the owner's playthrough). The launcher's `-WhatIf` qualification of
  `mod-load-smoke` on the exact ZIP passed (`Runtime WhatIf purity PASS`).
- **Not verified in the game.** No KMC combat fixture exists on this machine, and the owner's check with the Mudleaf
  diagnostic package (cancellation first, then the same unspent bush) had not been reported when the owner ordered the
  release. The marker-ownership contract's baseline failure (17/1, expects 6 play sites, finds 8; identical on the 0.2.21
  DLL) is unchanged and outside these gates. Save format unchanged from 0.2.16 (schema 4).

# Mudleaf: a mounted rider's skill-check click brings the pair to the plant (2026-12-12, owner mission)

Start here. Owner task: a mounted rider clicking a reachable Mudleaf from a distance is not brought to it. Branch
`codex/mounted-mudleaf-approach` from main `19551933`. Read [the handoff](docs/MUDLEAF-SKILL-CHECK-APPROACH.md): scene facts,
the traced click, the repair, cases, validation and the owner check with one fresh plant.

- **Cause (installed scene data and assembly; not observed in a game).** The Mudleaf (`level342` `Herbs3_*`) is an exact
  approach `InteractionSkillCheck` (Lore (Nature) DC 25, 2 m). Native gives the chosen rider a player-created
  `UnitInteractWithObject`. The 0.2.21 classifier left every skill check native, so the order waited on the rider's disabled
  stock agent (the F4 chest defect for another component).
- **Repair `47d605f0`**, then **Codex corrections `3bd801ac`, `7ece4f08`, `a79be064` and `72e7f58d` (rounds 1 to 4)**, all pushed (draft PR #93):
  - `MountedCarriedInteractionClassifier` carries an ordinary skill check from observed facts. Ordinary means: Approach; no
    component teleport, dialog, trap or authored after-interaction callback; and only verified ordinary actions. The
    action check is an allowlist of 15 leaves and 3 walked wrappers, built from an inventory of all 854 authored skill
    checks.
  - Bridges, Candlemere's crossing, cutscenes and commands stay native, and the other classes are unchanged.
  - Every newer rider order the pair runs elsewhere ends the rider's pending map-object order (in its slot or queued), as
    native `Run` would (`DisplaceRiderObjectOrders`). Those orders are: the ground order rewritten to the mount, a
    rider-addressed attack on the mount, and the stick (queued orders only, once its command owns the mount). An abandoned plant is never checked later, and an order addressed to
    the mount itself never touches the rider.
  - `ReplacesOwnPlayerTravel` is shared by both travel sites. Diagnostics are bounded.
- **Gate** (budget `mudleaf-approach-20261212`): `-Tier Fast -Focused Test-SkillCheckApproachContracts.ps1,
  Test-Sprint3ApproachReaders.ps1, Test-ContinuousDriveContracts.ps1, Test-MmrAttackOrdersFocused.ps1` on `72e7f58d` gave
  `TIER FAST PASS=7 FAIL=0` in 4.35 min:
  - components 1637/0, contracts 16/0, continuous drive 59/0, MMR attack orders 16/16 children;
  - DLL `ba188435...`, MVID `7dd17f44-b33f-4247-b7fd-43204a3cb942`;
  - the contract runs the product's reader on the engine's own objects built from the scene;
  - the 0.2.21 DLL and two reader mutants fail it.
- **Baseline failure, not from this change:** `Test-MarkerOwnershipContracts.ps1` fails 17/1 (inventory expects 6 sites,
  finds 8) on this build and on the 0.2.21 release DLL alike. Recorded, not changed.
- **Not run in the game** (no fixture; the installed game holds the owner's playthrough). Nothing installed, merged, released
  or version-bumped (a diagnostic package is built; see below). Save format unchanged (schema 4). Review: direct Codex rounds 1 to 4 CHANGES
  REQUIRED (all corrected); round 5 on `39296608`: VERDICT ACCEPT. Owner review of PR #93 (Pro): P2 stick takeover and P3
  reader coverage, corrected in `d1afebe6` (Fast 7/0, contracts 18/0); Codex rounds 6 to 8 on it CHANGES REQUIRED (capture lifecycle, retention), corrected
  in `11c5f1d5`, `70ae2373` and `fb5db34f` (Fast 7/0 on `fb5db34f`, DLL `99b88ac7...`); **Codex round 9: VERDICT ACCEPT**. Candidate on `67263423`
  `TIER CANDIDATE PASS=11 FAIL=0`; diagnostic package `artifacts/KingmakerMountedCombat-0.2.21-mudleaf-approach-diagnostic.zip`
  (`3d1a1162...`, DLL `99b88ac7...`), not installed; the owner check follows the handoff.

# Cavalier Sprint 01B: bond (2026-12-12, owner launch)

Start here for the Cavalier bond. Stacked on the chassis (below): branch `codex/kmc-cav-01-bond` from the chassis's reviewed
source H `0db3c378`, draft PR targeting `codex/kmc-cav-01-chassis` (archive A `ac4b11f6`). Read
[the handoff](docs/missions/cavalier/SPRINT-01-BOND.md).

- `f636d391`: each order's level 1 entry resolves one companion (KMC Horse; KMC Riding Dog for Paw; or the existing companion
  continued), one native companion rank per Cavalier level, Paw refused for other companions, synchronization sources,
  Call of the Wild's mixed-class list, removal guards, gate `scripts/Test-CavalierBond.ps1`.
- Reviewed source H `75552a69` (14 Codex rounds, 192 min; round 14: 0 blocking, 5 should-fix and 2 notes left open, listed in
  the handoff). Clean-checkout gate on H: `TIER FAST PASS=8 FAIL=0` (bond 72/0, chassis 120/0, components 1639/0).
- Owner follow-up review (2026-12-13): corrections through `bb2cb7ca`; Codex round 15 on `de37ee60` (the reviewed source H):
  0 blocking, 6 should-fix (2 corrected after review, unreviewed; 4 open). Clean-checkout gate on `bb2cb7ca`: Fast 8/0
  (bond 77/0, chassis 120/0). Open items and pending native evidence are listed in the handoff's "Follow-up" sections.
- Independent review of `bb2cb7ca` (2026-12-13), then Codex rounds 16 to 29: **accepted at H `77cd7005`** (round 29). Shared claims for
  the Divine Mount and Cavalier pet benefits, failure-safe callbacks, Paw ownership, complete class paths, Call of the Wild through the
  service, a graph-driven rank ledger, and a guarded lab-only `cavalier-private-publication` runtime scenario (WhatIf PASS on H; the live
  run needs the owner's consent). Clean-checkout gate on H: Fast 11/0 (bond 120/0, chassis 120/0, publication scenario 68/0, components
  1640/0). Handoff "Second follow-up finalization".
- Owner review before the live run (2026-12-13): the lab-only run now takes the existing profile snapshot (UMM `Params.xml`,
  PlayerPrefs, game profile restored and verified; any failure fails the run), with late-exit recovery and a settled marker against
  replay; probe exceptions fail the probe. Codex rounds 30 to 32 each required changes, all corrected; **current source `07eb49ba`**
  (records `b73e2089`), focused Fast 11/0 (profile protection 27/0). Codex round 33 was stopped unfinished, and the owner then retired
  the Codex review route: the owner sends each completion to Pro. The one authorized live run waits for that review, then a fresh
  package and WhatIf on the reviewed commit. Handoff "Owner review before the live run".
- Authorized publication run (2026-12-13, run `cavalier-publication-07eb49ba-live-1`, package `a2c80984...`, DLL `65217e4d...`, MVID
  `7a78c274-...`): **FAIL**. Game: the publication was refused before any write because another installed mod gives the borrowed
  martial weapon proficiency conditional grant components (class list unchanged; 3 of 5 assertions). Restoration: Mods and saves
  exact, but UMM `LastUpdateCheck` and two Unity session PlayerPrefs were refused by the ordinary startup rule and remain changed; the
  run lock is held; machine reserved; escalated to Pro. Combined clean check refused by the held lock (gap). Handoff "The authorized
  publication run".
- Recovery, repair and corrected run (2026-12-13, owner assignment): the failed run was recovered exactly (the Pro-reviewed
  LastUpdateCheck patch, then guarded transaction and profile recovery; original verdict kept FAIL); the class now accepts verified
  TweakOrTreat and Call of the Wild proficiency extensions on the shared donors; the default recovery entry refuses a no-save Cavalier
  transaction. Independent Claude review ACCEPT at **reviewed source `85a8b6e6`**; clean combined Fast 12/0; package `e74c500b...`
  (DLL `00960903...`, MVID `aa019763-...`); WhatIf PASS. **Corrected run `cavalier-publication-85a8b6e6-live-1`: PASS** (all five
  observations, real withdrawal, both readers, exact restoration with settled marker). Handoff "Recovery, publication repair and the
  corrected run".
- Isolated level-up and cold reload (2026-12-13/14, owner assignment; route and records in
  [the native route](docs/missions/cavalier/SPRINT-01-NATIVE-ROUTE.md)): a run-owned disposable campaign with zero input saves
  (`cavalier-isolated-create`) and a fresh-process reload of its verified Manual (`cavalier-isolated-cold`). Three native create
  attempts, all **FAIL**, each restored exactly: 1 (`39a9283f`) a foreign alternate trait faulted the builder; 2 (`de0d7a7a`) the
  level stayed incomplete; 3 (`a7dcbad7`, the owner-authorized batch `cav01-create-filter-a7dcbad7`) the builder made a native human
  Cavalier 1 of the Sword with Lore (Religion) and one 2 HD KMC Horse at rank 1, but the control gained one unidentified feature, and
  settlement stopped on a display reset (the console is now 1280x720), recovered by a reviewed run-pinned guarded recovery. No Manual,
  so no cold reload ran. Later corrections (cold producer admission through the ledger and the shared create contract, builder
  evidence, benefit observations, the Paw hire to rank 4, control feature names) are reviewed and offline-tested, not run natively.
  After Pro's review of `30039137` (2026-12-14): the human case saves without the Paw stages, mounted controls are checked per owner,
  and the control's features are recorded by identity; reviewed source `ac9ecd65` (clean Fast 13/0, package `95c5f9f7...`). The
  display question resolved itself: the session's mode follows whether a remote-desktop connection is attached (1920x1200 now, as
  PlayerPrefs hold; no host change). **Create attempt 4 `cavalier-create-ac9ecd65-live-1`: PASS** and **cold reload
  `cavalier-cold-ac9ecd65-live-1`: PASS**: a human built through the native builder took Cavalier 1 and the Order of the Sword with
  Lore (Religion), received exactly one KMC Horse (rank 1, 2 HD), saved a native Manual (`e7f44ab7...`, 542025 bytes) and reloaded
  the same pair in a fresh process with the class hidden; the control unchanged at every point; exactly MountCompanion and
  MountState on the Cavalier owner; one claimed benefit equal before and after. Restoration exact for both. Attempt 3's single added
  control feature is most likely the separately installed KingmakerGunslinger mod's `KMG_ExpandedSummoning_AlignmentMode_Feature`
  arriving tens of seconds after load (observed directly in later runs; attempt 3 recorded only a count); attempt 3 stays FAIL. **Paw case
  `cavalier-paw-328b0a64-live-1` (its own scenario `cavalier-isolated-paw`): PASS**: a native halfling took Cavalier 1 of the Paw with
  one new KMC Riding Dog (rank 1, 2 HD), then three native level-ups took the same dog to rank 4 and 4 HD with no second increment.
  Closeout (owner extension to 08:38 UTC): **Paladin case `cavalier-paladin-closeout-live-2` (reviewed source `4511bd78`): PASS**: a
  halfling Paladin 5's Divine Mount Riding Dog continued by Paw at the first Cavalier level (same dog, rank 6, 6 HD, shared claim
  joined) and a halfling Paladin 5's Horse refused by Paw with a complete Sword preview cancelled and nothing changed. Its first
  attempt (`ac422b9b`) passed every case observation but FAILED the control, which gained the installed-mod feature directly
  within the run; that exact transition is now admitted, nothing broader. The display reset of the pinned runs is restored by
  reviewed run-bound admissions. The acceptance map per ID is in the native route. Ledger: 167.55 of 240 minutes. Integration
  follows the final independent review. Nothing installed, released or version-bumped (diagnostic packages were built for the guarded
  lab runs only).

# Cavalier Sprint 01A: chassis (2026-12-12, owner launch)

Start here for the Cavalier program. Owner launch of Cavalier Sprint 01 ("chassis" then "bond"); the charter is
`docs/missions/cavalier/Kingmaker-Cavalier-Charter.md` (draft PR #90). Branch `codex/kmc-cav-01-chassis` from main
`19551933`, draft PR #91. Read [the handoff](docs/missions/cavalier/SPRINT-01-CHASSIS.md).

- The sprint kit was not supplied; by the owner's decision the charter's Sprint 01 text is the contract. Review is the
  direct read-only Codex review after self-review (no controller).
- `1fc27e87`: unpublished level 1-20 class graph, six mutually exclusive orders, private test publication, removal guard,
  gate `scripts/Test-CavalierChassis.ps1`. `TIER FAST PASS=7 FAIL=0` (3.63 min, budget `cavalier-sprint01-20261212`).
- Hidden from ordinary play (the class is never in the native class list outside the private lease). Not run in the game:
  no KMC fixture on this machine. Nothing packaged, installed, merged, released or version-bumped.
- Review: 18 direct Codex rounds; **accepted in round 18** on `0db3c378` (reviewed source H). Last gate on `6ca32d05`:
  `TIER FAST PASS=6 FAIL=0` (chassis 120/0, components 1637/0). Registration now refuses only structural problems; what the
  borrowed native blueprints contain gates the offer instead (saved Cavaliers always load). Finalized: this branch is
  frozen; the bond child (`codex/kmc-cav-01-bond`) starts at H.

# RELEASE 0.2.21 (2026-12-12, OWNER AUTHORIZATION)

Start here. On the travel-encounter change (PR #88, below) the owner relayed Pro's review (diagnostic departure line,
playtest steps, the arrival autosave recorded as unresolved, a diagnostic ZIP) and ordered: "I'd like you to do what it
says, but then go ahead and merge and cut a new release." PR #88 merged as `0fdf8ee2` after `4c5b4f35` (Fast 8/0,
Candidate 11/0) and the diagnostic package `artifacts/KingmakerMountedCombat-0.2.20-travel-encounter-diagnostic.zip`
(`9489166c...`, DLL `d6f55fb3...`). Branch `codex/kmc-release-0.2.21` from main `0fdf8ee2`:

- `980428f0` Docs: `docs/RELEASE-NOTES-0.2.21.md`, current release links in README and CURRENT-SUPPORT, issue ledger (the
  arrival autosave unresolved; the world-map save's one kind per record accepted by the owner).
- `c790d875` release: version 0.2.21 (`Info.json`, `version.json`, `BuildIdentity.cs`). **The release's product commit;
  tagged `v0.2.21`.** `BuildIdentity.RangedProvocationTrace` stays `false`; the travel diagnostic lines are bounded
  `Info` lines that ship (at most 64 departure lines a session; the arrival lines once per transfer or pair).
- Gates at `c790d875`, workflow budget `release-0.2.21`: `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused
  Test-MmrAttackOrdersFocused.ps1, Test-PostLoadViewReadinessContracts.ps1, Test-ScenePlacementAttributionContracts.ps1,
  Test-ContinuousDriveContracts.ps1, Test-PersistenceContracts.ps1, Test-PairedActivationContracts.ps1`
  `TIER CANDIDATE PASS=12 FAIL=0` (12.37 min), then `-Tier Fast -Focused` TB approach, seat, Trip, Bite, Mounted Shield,
  package admission and reuse, qualification packaging, base-game isolation and startup-smoke rewrite
  `TIER FAST PASS=12 FAIL=0` (27.01 min, run in its own process). Lab logs in
  `analysis-cache/travel-encounter-mounted-20261211/release-0221/`: `release-candidate-c790d875.log` `46563da0...`,
  `release-rest-c790d875.log` `c7d3b7d4...`, `release-package-c790d875.log` `221f3103...`.
- Package (`scripts/Package.ps1 -ArtifactQualifier release` under Windows PowerShell 5.1, clean worktree on local alias
  branch `codex/mounted-combat-release-0221-native` at `c790d875`, 0.78 min): ZIP
  `41df7354536693f02b74cf9b654c54bed94ec350be058326c96b6258e3c3e4a6`, DLL
  `249b3e2bb1d72ab25b4c7da2676071a980e07f55875dccef4054e164e1be29a7` (the DLL both gate blocks built and tested), MVID
  `45fd62d7-d860-463a-be7b-2a734a44a7e8`. Validator 12/0; Python's namelist is exactly the two members. Redacted copies:
  `docs/evidence/release-0.2.21/`. Published as GitHub release `v0.2.21` (Latest) with the ZIP and its manifest.
- **Startup smoke: not run** (the installed game holds the owner's playthrough). The launcher's `-WhatIf` qualification of
  `mod-load-smoke` on the exact ZIP passed (`Runtime WhatIf purity PASS`).
- **Not verified in the game.** No KMC combat fixture exists on this machine, and the owner's playtest of the diagnostic
  package had not been reported when the owner ordered the release. Save format unchanged from 0.2.16 (schema 4).

# Travel encounters: riders who were riding start the fight mounted (2026-12-12, owner mission)

Start here. Owner task: a mounted party caught on the world map by a random encounter (a failed avoidance included) loses
its saddle. Branch `codex/travel-encounter-mounted` from main `088cb195`. Read
[the handoff](docs/TRAVEL-ENCOUNTER-MOUNTED.md): stages, installed order, repair, cases, open branches, playtest.

- **Owner review (2026-12-12, relayed from Pro).** The save-format behaviour for the cutscene-suspended pair is accepted; no
  save-format change. Approved for a diagnostic playtest package after: (1) a bounded departure diagnostic ("Mounted travel
  departure", at most 64 per session: qualified or the first refusing condition, selected and received entrance identities,
  reference equality, travel custody, camp status), added with `MountedTravelEncounterPolicy.FreshWorldMapTravelRefusal`
  (component-tested against the decision for every input); (2) to (4) the playtest now requires a failed avoidance with
  immediate combat and autosaves on, a voluntarily accepted encounter as a control, a reload of a world-map save, and a
  reload of the encounter's own arrival autosave, whose limitation is recorded as unresolved. No further general review
  loop unless these changes introduce a substantive defect. The owner then ordered: do that, "then go ahead and merge and
  cut a new release".
- **`4c5b4f35`** (departure diagnostic, playtest steps), pushed. Gates (lab wrapper `Gate-TravelEncounter.ps1`, budget
  `travel-encounter-mounted-20261211`): `-Tier Fast -Focused` (the five travel suites) `TIER FAST PASS=8 FAIL=0` (0.68 min;
  components 1630/0, post-load contracts 38/0), then `-Tier Candidate -AssemblyTarget Kingmaker -Focused` (same suites)
  `TIER CANDIDATE PASS=11 FAIL=0` (6.74 min; adds Test-Harness, paired activation, runtime manifest, Kingmaker assembly
  contracts). Logs `fast-4c5b4f35.log` `09e415a1...`, `candidate-4c5b4f35.log` `ccf3b4e3...`. Diagnostic playtest package
  (`Package.ps1 -ArtifactQualifier travel-encounter`, Windows PowerShell 5.1, local alias branch
  `codex/mounted-combat-travel-encounter-native` at `4c5b4f35`, 1.38 min, log `package-4c5b4f35.log` `b6f83b55...`):
  `artifacts/KingmakerMountedCombat-0.2.20-travel-encounter-diagnostic.zip`
  `9489166c6ec56c4afd79ffda1bdefd7664cb6dce54887263f0c088f6fab5a59d`, DLL
  `d6f55fb3082176d8ad8aeb708c5c312b9ab6a4784a85d1006e3585eda1b0a293` (the DLL both gates built), MVID
  `60c1d694-1ec6-48cc-af4e-056567475f4b`; validator 12/0; Python's namelist is exactly the two members. Not installed and
  not run in the game; no further Codex round (the change adds one read-only log line and its tested refusal text).
- **Cause (installed assembly, by IL; not observed in a game).** `OnAreaLoaded` of the encounter only seeds the enemies'
  memory and enrols nobody; the party arrives with sleeping views, so its pairs are deferred (S02). The first Default
  `GameMode.Tick` after the loader is idle wakes the party (`SleepingUnitsController` 060090B1) and then enrols it
  (`UnitCombatJoinController` 06009360, whose `TickUnit` 06009361 is the only caller of `UnitEntityData.JoinCombat`
  06008355). The retained restore's five-frame, 0.3 s settle loses that race and combat cancels world-map custody
  ("Automatic remount cancelled because combat began"). A pair restored later was also armed for paired initiative only by
  the next update.
- **Repair.** Per-transfer departure evidence (world map, carrying world-map custody, not camp or Rest) and a per-pair mark
  for pairs held back only by sleeping views (never saved or copied); a thin void prefix on `UnitCombatJoinController.Tick`
  evaluates the marked rows once through the shared restore core (every ordinary check but the settle wait; only a per-pair
  Restore acted on; marks spent whatever happens); `RestoreRetainedPair` arms the restored pair at once with the existing
  out-of-combat arming. Arming and encounter-ownership guards became domain predicates with the same conditions.
- **Commit `8d83210a`**, pushed. `Test-Tiers.ps1 -Tier Fast -Focused Test-PostLoadViewReadinessContracts.ps1,
  Test-ScenePlacementAttributionContracts.ps1, Test-ContinuousDriveContracts.ps1, Test-PersistenceContracts.ps1,
  Test-PairedActivationContracts.ps1` (budget `travel-encounter-mounted-20261211`, lab wrapper
  `analysis-cache/travel-encounter-mounted-20261211/Gate-TravelEncounter.ps1`): `TIER FAST PASS=8 FAIL=0` (0.63 min;
  components 1624/0 with the 10 new travel-encounter cases, source 154/0, post-load contracts 38/0, scene placement 24/0,
  continuous drive 59/0, persistence 228/0, paired activation all groups). Log `fast-8d83210a.log` `43c64000...`. DLL
  `69aced20689e2724cb3659a2acb3319930371e66a150988ace0a0f9274adce46`, MVID `c700dc61-247a-42fa-9bd2-0eb3d877abf6` (not
  packaged). The post-load contracts against the 0.2.20 DLL (`0aa7c27b...`): every native check passes, the seven new
  product checks fail, and so does the existing settle-order check, which now pins the core's one parameter
  (`postload-contracts-base-0220.log`).
- **Codex round 1** on `bd050771`: CHANGES REQUIRED (F1 to F12, all accepted). Corrections `6e8e768a` (encounter evidence,
  wait for the arrival's own save, scene/Rest/teleport spending, per-pair combat and view checks, row provenance, fault
  isolation, stricter contracts): `TIER FAST PASS=8 FAIL=0` (0.59 min; components 1627/0 with 13 travel cases, post-load
  contracts 38/0, the 0.2.20 DLL fails 8). Log `fast-6e8e768a.log` `7272e375...`; DLL
  `e3dc9260ced8b5652a4ed4940c5a2295632bb5832e7a56e1cbcc1d49a02796eb`, MVID `ef49a036-a20a-4161-8db3-68015395acd3`.
- **Codex round 2** on `7ae80b5b`: CHANGES REQUIRED (F1 to F8, notes F9 to F11). Corrections `7cba999d` (exact encounter
  entrance, per-row combat spend, terminal residue with slots, mode-start and scripted-placement spending, actual views at
  placement, stricter contracts with a mutation control): `TIER FAST PASS=8 FAIL=0` (0.6 min; components 1628/0 with 14
  travel cases, post-load contracts 38/0). Log `fast-7cba999d.log` `8949856b...`; DLL
  `bbe15e1c7a5b4fa68722a059fd19cba5f668603d58b040884c7fc5448c2cf5ca`, MVID `9a963c91-dfbf-4c35-a0fc-e6365e3adb4e`. Open:
  F3 (a save keeps one custody kind; needs an owner decision on the record format), F11 (stale T07 harness, 63 to 71).
- **Codex round 3** on `d546179c`: CHANGES REQUIRED. Corrections `5cb4cf3c` (walkers held at the encounter's entry,
  placement spends only moved rows, in-flight withdrawal, superseding entrance, latch order, per-row isolation):
  `TIER FAST PASS=8 FAIL=0` (0.63 min; components 1629/0 with 15 travel cases, post-load contracts 38/0). Log
  `fast-5cb4cf3c.log` `4e6501b8...`; DLL `36aa4370d232a7569027ba7a025aac267b23a8064fc16711f90149e0572de1ba`, MVID
  `3e90a0bf-79c3-4f7f-8d23-a44ed1bf3dd3`. Recorded, not changed: R3 F1 (save format, owner decision), F8, F9, F10.
- **Codex round 4** on `b5d27417`: CHANGES REQUIRED. Corrections `8a21cecb` (per-row in-flight withdrawal, facing, latch
  finally, tested entrance selection with a Harmony binding pin, snapshot stack, per-row snapshot isolation):
  `TIER FAST PASS=8 FAIL=0` (0.63 min; components 1629/0, post-load contracts 38/0). Log `fast-8a21cecb.log`
  `9cb8719b...`; DLL `4e05fdd0573c0fe41b6a5c4da025751e09b2b5bb2cfd923babaa3a82e1060cb4`, MVID
  `d6392af2-145f-4fd7-bcba-9bba37f20bc8`. Declined with reasons in the handoff: R4 F1, F3, F4.
- **Codex round 5** on `efc957e7`: CHANGES REQUIRED (one blocking). Corrections `4e872c02`: `TIER FAST PASS=8 FAIL=0`
  (0.58 min; components 1630/0 with 16 travel cases, post-load contracts 38/0). Log `fast-4e872c02.log` `ec7a24b7...`;
  DLL `d949c70c903ab1360209bbc34b18d9f47d27ac0183750449c1a79bb1c53a29af`, MVID `6a97e003-ac54-4bd1-afab-8da9c752c714`.
- **Codex round 6** on `3323d0a2`: **VERDICT: ACCEPT** (two notes: a compiled check for the moved-rider guard, added in
  `0d56b208` with a mutation control; the travel case count, corrected to 16 above). Final checkpoint `0d56b208`:
  `TIER FAST PASS=8 FAIL=0` (0.57 min; components 1630/0, post-load contracts 38/0). Log `fast-0d56b208.log`
  `0f20d12c...`; DLL `d949c70c...` (byte-identical to `4e872c02`), MVID `6a97e003-ac54-4bd1-afab-8da9c752c714`. Budget
  4.23 of 90 min. Open for the owner: the save-format decision (Codex round 2 F3 / round 3 F1) and the in-game first round.
- **Not run in the game** (no combat fixture on this machine; the installed game holds the owner's playthrough). No native
  ordering of a caught party has been observed; the open branches are in the handoff. Nothing packaged, installed, merged,
  released or version-bumped. Save format unchanged (schema 4).

# RELEASE 0.2.20 (2026-12-11, OWNER AUTHORIZATION)

Start here. The owner approved PR #86 (below) and ordered: "This is approved. Please merge and cut a new release." PR #86
merged as `a06a2c7e`. Branch `codex/kmc-release-0.2.20` from main `a06a2c7e`:

- `863c8a4d` Docs: `docs/RELEASE-NOTES-0.2.20.md`, current release links in README, CURRENT-SUPPORT and the issue ledger.
- `9cceecef` `BuildIdentity.RangedProvocationTrace` set to `false`: the release writes no trace line (only the one-line
  Proper Flanking binding status).
- `d8933f25` release: version 0.2.20 (`Info.json`, `version.json`, `BuildIdentity.cs`).
- `73499462` **the release's product commit; tagged `v0.2.20`.** With the flag a constant `false`, `if
  (BuildIdentity.RangedProvocationTrace)` in `MountedPatchController.StartOptionalIntegrations` made the trace's start
  unreachable code, which the build treats as an error (CS0162); the flag is now read through a method, as the 0.2.19 bridge
  already reads it through a lambda. Found by building the release commit; every gate on PR #86 built the trace-on branch
  only. Self-reviewed; not sent to Codex again (a one-line read of the same constant).
- Gates at `73499462`, workflow budget `release-0.2.20`: `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused
  Test-MmrAttackOrdersFocused.ps1` `TIER CANDIDATE PASS=8 FAIL=0` (7.39 min; the focused suite includes
  `Test-ProperFlankingCoverCompatibility.ps1`, 120/0 with the trace off), then `-Tier Fast -Focused` TB approach, seat, Trip,
  Bite, Mounted Shield, package admission and reuse, qualification packaging, base-game isolation and startup-smoke rewrite:
  `TIER FAST PASS=12 FAIL=0` (15.6 min). Its first start failed before any check (module import, run in the same shell as
  the first block; log kept as `release-rest-73499462-attempt1-import-failure.log`); the rerun in its own process passed.
  Lab logs in `analysis-cache/mounted-alpha2-melee-pose-20261124/decomposition/release-0220/`:
  `release-candidate-73499462.log` `889d8bba...`, `release-rest-73499462.log` `910ccfa6...`, `release-package-73499462.log`
  `a649d4b4...`. The Flight lab's private game copy was closed for the gates by agreement and the lane returned afterwards.
- Package (`scripts/Package.ps1 -ArtifactQualifier release` under Windows PowerShell 5.1, clean worktree on local alias
  branch `codex/mounted-combat-release-0220-native` at `73499462`, 0.72 min): ZIP
  `f6fde8fe81028cd4bd6d6686ef41a184fbe57273af4ae49f8c2ae8ca241bace2`, DLL
  `0aa7c27b670714c9d8c1351373fc7222f0db96aace07813f4b0b9997b5885e67` (the DLL both gate blocks built and tested), MVID
  `ad4ad4f1-c876-4e0b-8c94-cfa7ebb02f40`. Validator 12/0; Python's namelist is exactly the two `/` members. Redacted copies:
  `docs/evidence/release-0.2.20/`.
- **Startup smoke: not run** (the installed game holds the owner's playthrough; no live run without the owner's say-so). The
  launcher's `-WhatIf` qualification of `mod-load-smoke` on the exact ZIP passed (`Runtime WhatIf purity PASS`).
- **Not verified in the game by automation.** No KMC combat fixture exists on this machine. The diagnostic candidate
  (`artifacts\KingmakerMountedCombat-0.2.19-pf2-cover-wolf-lair-diagnostic.zip`) was handed over for the owner's playtest;
  no playtest result was reported before the owner approved.
- Save format unchanged from 0.2.16 (schema 4); the change stores nothing in a save.

# Proper Flanking 2 compatibility: a mounted pair is not its own cover (2026-12-11, owner mission)

Owner report on 0.2.19 (Wolf Lair, turn-based): mounted Royon shooting next to wolves still draws no attack of
opportunity. Branch `codex/mounted-ranged-aoo-wolf-lair` from main `5d3fea44`. Read
[the handoff](docs/PROPER-FLANKING-COVER-COMPATIBILITY.md): cause, repair, consequences, diagnostics, validation, playtest.

- **Cause (installed assemblies, by IL; not observed in a game).** Proper Flanking 2 1.2.3-2.1's prefix on
  `UnitCombatState.AttackOfOpportunity` refuses any request whose `Cover.hasCoverFrom` mask is not zero, and every provider
  starts at `High`. A seated rider stands inside its Horse's body, so each partner counted as cover for the other: every
  attack of opportunity against or by either member of a mounted pair was refused before native ran, whatever 0.2.19 added.
- **Repair (owner-approved optional Harmony12 hook).** `Integration/ProperFlankingCoverCompatibility.cs` inserts, after
  `hasCoverFrom`'s one `providesCoverToFrom` call, a filter that removes only the provider's contribution when it is the
  target's or the attacker's own mounted partner (`Domain/MountedCoverPartnerPolicy.cs`). Both load orders; absent,
  incompatible or ambiguous Proper Flanking is left untouched with one warning. Coordinated Shot and `providesCoverToFrom`
  untouched; nothing saved.
- **Consequences.** Reactions against the rider and the Horse now reach native; Royon and the Horse now make their own
  attacks of opportunity; the pair no longer gives itself (or Royon's targets) +2/+4 soft-cover armour class.
- **Diagnostic candidate.** `BuildIdentity.RangedProvocationTrace` is `true` here (a release sets it `false`):
  `Integration/MountedReactionTrace.cs` adds at most 400 `Mounted reaction trace:` lines a session.
- **Reviewed, frozen, packaged.** Product commit `223f755d`: Codex round 3 `VERDICT: ACCEPT` (rounds 1 and 2: 21 findings, mostly
  diagnostics, dispositions in the handoff); `TIER CANDIDATE PASS=8 FAIL=0` (6.74 min; `Test-ProperFlankingCoverCompatibility.ps1`
  120/0). Diagnostic ZIP `artifacts\KingmakerMountedCombat-0.2.19-pf2-cover-wolf-lair-diagnostic.zip` SHA-256 `5a629a87...e51fd1b4`,
  DLL `97257f45...ef6f1aca` (the DLL the Candidate tier tested), MVID `4c193a3f-8808-4492-acee-f0b86ab72296`. Draft PR #86.
  No game run (no combat fixture on this machine; the owner's playtest is the in-game evidence); nothing installed, merged,
  released or version-bumped. No game run (no combat fixture on this machine;
  the owner's playtest is the in-game evidence).

# RELEASE 0.2.19 (2026-12-11, OWNER AUTHORIZATION)

The owner accepted PR #84 (below) and ordered: "This is accepted. Please merge and release and increment the
version number." PR #84 merged as `1fb7d0a3`. Branch `codex/kmc-release-0.2.19` from main `1fb7d0a3`:

- `42865d48` Docs: `docs/RELEASE-NOTES-0.2.19.md`, current release links in README, CURRENT-SUPPORT and the issue ledger.
- `c473f277` `BuildIdentity.RangedProvocationTrace` set to `false` (owner review F4): the release writes no trace line.
- `d89f2e24` **release: version 0.2.19** (`Info.json`, `version.json`, `BuildIdentity.cs`). Tagged `v0.2.19`.
- Gates at `d89f2e24`, workflow budget `release-0.2.19` (31.57 of 90 min spent, the dry run included):
  `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MmrAttackOrdersFocused.ps1`
  `TIER CANDIDATE PASS=8 FAIL=0` (7.94 min; components 1610/0, source 154/0, attack orders 15/15 children with
  attack-path harness 1309/0 and the provocation native contract 93/0, harness 287/0, paired contracts, manifest
  contract, assembly 844/0), then `-Tier Fast -Focused` TB approach (31/31 children), seat, Trip, Bite, Mounted Shield,
  package admission and reuse, qualification packaging, base-game isolation 121/0 and startup-smoke rewrite:
  `TIER FAST PASS=12 FAIL=0` (22.31 min). Logs (lab
  `analysis-cache/mounted-alpha2-melee-pose-20261124/decomposition/release-0219/`): `release-candidate-d89f2e24.log`
  `037afca7...`, `release-rest-d89f2e24.log` `78d52a40...`, `release-package-d89f2e24.log` `29637821...`.
- Package (`scripts/Package.ps1 -ArtifactQualifier release` under Windows PowerShell 5.1, clean worktree on local alias
  branch `codex/mounted-combat-release-0219-native` at `d89f2e24`, 1.19 min): ZIP
  `5c76ee370516a896dc098c910b84da32895793881f9e21f5ff1fef7a9d1ddebf`, DLL
  `0d3c2de7640177e5e1d2089a63f7bdd98a4b38de1bdae4fb7cfbd33848f7fa38` (the DLL the Candidate tier built and tested, byte
  for byte), MVID `7465bc87-04b2-4d88-8725-f0bde08f5845`. Validator 12/0; Python's namelist is exactly the two `/`
  members and `extractall` yields the folder. Redacted copies: `docs/evidence/release-0.2.19/`.
- **Startup smoke: NOT RUN, by the owner's decision.** Asked on 2026-12-11 whether to run the guarded startup smoke on the
  installed game before publishing, the owner chose "Publish without it" (the installed game holds the owner's
  playthrough). The build machine has therefore never loaded this build, or either diagnostic candidate, in the game.
  The launcher's `-WhatIf` qualification of `mod-load-smoke` on the exact ZIP passed on its second start (`Runtime
  WhatIf purity PASS`; nothing launched, staged or written; lab log `release-smoke-dryrun-2.log` `9b6e5341...`). The
  first start refused with `Runtime state is ambiguous: Kingmaker=1` while the Flight lab's private game copy was
  running (`release-smoke-dryrun.log` `86bd5bd0...`); that session gave notice when its run had closed by itself.
- **Not verified in the game by automation.** No KMC combat fixture exists on this machine, so no combat scenario ran.
  The native rows this change needs are listed in [the handoff](docs/MOUNTED-RANGED-AOO-PROVOCATION.md) ("Native gameplay
  evidence") for the next fixture-backed run.
- **What the release differs in from the reviewed commit.** Codex rounds 23 and 24 accepted `691aad5d` and `5f5bca8b`;
  the diagnostic candidate the owner was given was built from `5f5bca8b` with the trace on. The release has the trace
  off and the version changed; no other product source differs. Not reviewed again by Codex (a constant and a label);
  the harness case "a build without the trace (a release)" covers the trace-off path.
- **Recorded, not corrected** (the notes' known observations and the handoff's scope limits): native-first reaction
  order, a rider's spells, the hidden-Horse case, and the five round-24 hardening items (D1 to D5), which need another
  mod's callback inside this mod's readings. The owner was told of them before ordering the release.
- The Fast gate on PR #84's final head `bdaa3514` (records only after `5f5bca8b`) passed before the merge:
  `TIER FAST PASS=4 FAIL=0`, 3.14 min, harness 1309/0, native contract 93/0 (lab
  `analysis-cache/mounted-ranged-aoo-20261209/fast-attack-orders-bdaa3514.log` `f891c960...`).
- Save format unchanged from 0.2.16 (schema 4); the repair stores nothing in a save.

# Mounted ranged attacks: attack-of-opportunity provocation (2026-12-09, owner mission)

Start here. Owner report: mounted Royon fires a bow next to a melee enemy and draws no attack of opportunity. Branch
`codex/mounted-ranged-aoo-provocation` from main `c7073746` (0.2.18). Read
[the handoff](docs/MOUNTED-RANGED-AOO-PROVOCATION.md) first: cause, repair, evidence, limits, playtest steps.

- **Cause (installed assembly, reproduced).** Native asks only the shooter's own `CombatState.EngagedBy` for the attacks of
  opportunity a ranged roll provokes (`UnitCombatEngagementController.Tick` 0600934C). Engagement is measured to a unit's own
  position and body; a seated rider's position is its saddle point inside the Horse's larger body, so an enemy at the Horse's
  edge threatens the Horse (2.01 m) and not the rider (1.61 m). An enemy pressed against the Horse already reacts on main.
- **Repair.** The mod keeps, privately and per engagement controller, who holds each mounted rider engaged at the pair's body:
  native's own engagement rule (`TickUnit` 0600934D admission and retention, `UnitCombatState.Clear` 060093A4) applied around
  native's own application of it, starting from native's own holders: a unit engages the rider at the body when native itself
  registers it as engaging the mount and the rider's own terms hold (seated, seen, not totally concealed). Three exact call-site bindings use it: the ranged
  roll handler's one `ProvokeAttackOfOpportunity` call (06009352) tells the mod what native queued; the tick's one `EngagedBy` read
  gets, for a recorded rider somebody holds at the body only, native's own collection (walked by native itself) followed by the
  units at the body's edge; the
  tick's one queue `Clear` ends the records. Native still decides the provocation and every exemption, eligibility, the reaction
  spend and the attack, on the rider, and no native collection is written. Binding is exact, joint and soft: a method that is not
  the installed one is left untouched with one warning, and nothing acts unless both methods bind.
- **Evidence.** Attack-path harness: main `c7073746` with the sites unbound 1,201/76 (the 76 are the mounted cases in the band);
  repaired 1,309/0; mutation (sites unbound on this branch) the same 76. Component tests 1,610/0. New native contract 90/0,
  including the rewrites and observers applied through the installed Harmony12 to the real methods, alone and beside the
  installed Call of the Wild's own engagement patches. Gate and review state: the
  handoff (Codex round 1: nine findings; round 2: twelve; round 3: ten, corrected by keeping the holders in step with native's
  refresh, with a ranged natural weapon kept for parity and accepted in round 4; round 4: thirteen, all corrected; round 5:
  thirteen, two of them named as needed before the owner playtest, corrected, with three narrow limits recorded; round 6, judged
  on the playtest decision: an ordering defect for a pair that mounts mid-fight and the playtest steps, both corrected; round 7:
  one more ordering history corrected, one declined with a matched case and the order rule recorded, playtest steps corrected;
  round 8: the order rule accepted, one same-tick ordering case and three playtest instructions corrected; round 9: every code
  item resolved and nothing further found in the code, four playtest instructions corrected; round 10: code unchanged, the
  owner playtest rewritten around rules for every graded shot; round 11: code unchanged, the playtest fought by the archer and
  the Horse alone and graded on the first volley; round 12: code unchanged, the negative controls' own conditions stated; round 13: ACCEPT; round 14, on the commit the package is built from: ACCEPT).
- **Owner-side review of `03f63bf7` (2026-12-10): request changes, corrected.** Four findings, each reproduced on the unchanged
  code first (harness 1,272/8): F1 a change to the mod's own holders could throw into native's tick and let an enemy with two
  reactions answer one arrow twice (the walk no longer enumerates the holders; only native's own collection can fail native's
  walk); F2 an ally that Call of the Wild registers and filters out of `EngagedBy` could be added back (a holder is held at the
  body only when admitted as an enemy, and a unit the game's own collections leave out is never added; verified against the
  installed 1.14.4c-2.1 assembly); F3 clearing and rebuilding the holders lost a place native had freed (they follow native by
  difference now); F4 the trace was unconditional (it is a property of the build: on in a diagnostic candidate, off in a
  release, and a release-named package is refused while it is on). Budget `mounted-ranged-aoo-owner-review-20261210`.
  Codex round 15 on that correction (`07561c75`): changes required, eight findings reproduced (harness 1,279/10) and corrected:
  native's enumerator is stepped exactly as native's own walk steps it; a unit native's admission was refused for holds nobody
  at the body; a holder that forgot the rider stays only while native registers it against the pair; the holders are an explicit
  order of places that is never rebuilt, and a unit native newly takes goes where native walks it; the pair is rechecked before
  each unit the body added.
  Codex round 16 (`35a824f2`): changes required again, most of it one cause (the mod's own admission logic missing what other
  mods do to native engagement). The rule was replaced: a unit is held at the pair's body when NATIVE ITSELF registers it as
  engaging the mount and it sees the rider; it is added only if the mount's own collection has it. Recorded cost: an enemy that
  sees the rider and not the Horse is not added. Also: native's enumerator is stepped right after each native unit is asked;
  placement after every native predecessor; per-rider containment; the packaging guard covers a `release` qualifier.
  Codex round 17 (`a5d29a50`): changes required; two ordinary pressed enemies could be asked in reverse order (the merged
  order reconstructed by the mod had failed again). The order model is gone: NATIVE'S OWN COLLECTION IS WALKED BY NATIVE'S OWN
  ENUMERATION, untouched, and the units at the body's edge are asked after it, in the order of the mount's own collection.
  Recorded cost: with pressed and edge enemies mixed, the pressed ones are asked first (not in arrival order). Also: a refused
  admission of the rider is honoured at the body; the mount's own `Clear` ends the holds at its body.
  Codex round 18 (`5455850c`): no skipped, reordered or duplicated native unit and no enumeration failure caused by the mod;
  changes required on when a hold at the body is kept: a refused admission stops a new hold and never ends an established one;
  the mount's `Clear` leaves as holders only the units native registers against the rider; a registration native already has
  against the rider counts as a hold.
  Codex round 19 (`c42bd974`): the order rule stated as acceptable for the playtest; one blocking finding, corrected in
  `501be277`: a refusal is remembered for the unit until native takes it again (it could be undone by one refresh at the
  body's edge).
  Codex round 20 (`81321e63`): two blocking findings on that refusal, corrected: it is noted for a holder too, only while
  native keeps an earlier registration against the mount, and ends when native drops that registration or takes the unit
  against the rider. The installed Call of the Wild gives its veto only to units that carry it for as long as they exist.
  Codex round 21 (`ecb3f5cb`): two blocking regressions from round 20's corrections, each needing another mod's callback,
  corrected: an admission native did not make is not made at the body in that refresh; a second roll inside a running tick
  keeps the shot's record.
  Codex round 22 (`d1850a81`): one blocking finding of the same kind as rounds 19 to 21 (another mod's code between this mod's
  reading and native's refresh), answered as a kind: the TickUnit prefix has Harmony's lowest priority and the postfix the
  highest (checked against the installed Harmony), and a new hold or a refusal needs the readings before and after to agree.
  Codex round 23 (`691aad5d`): ACCEPT, "the owner playtest can proceed"; five findings, none blocking. One fixed in
  production (nothing of a refresh is written when native cleared a unit while it was being read), one in the tests, the
  others recorded; that production change is reviewed in the next round.
  Codex round 24 (`5f5bca8b`): ACCEPT, "the owner playtest can proceed with the listed mods"; seven findings, none blocking
  and none arising from the installed mods: five recorded and not corrected (callbacks of another mod inside this mod's own
  readings; the handoff gives the reason), two corrected in the handoff.
- **Candidate (2026-12-10).** `5f5bca8b`: `TIER CANDIDATE PASS=8 FAIL=0` (6.63 min). Diagnostic package
  `artifacts/KingmakerMountedCombat-0.2.18-ranged-aoo-provocation-2-diagnostic.zip` `0b7d8637...`, DLL `7d654c5a...`
  (the DLL the Candidate tier tested), MVID `f641639c...`. It writes the trace line; the packaging refuses a release-named
  package while that is on. Version unchanged; nothing installed.
- **First candidate (superseded by that correction; kept).** `e532a8e6` (code as `750e76c5`): `TIER CANDIDATE PASS=8 FAIL=0`. Diagnostic package
  `artifacts/KingmakerMountedCombat-0.2.18-ranged-aoo-provocation-diagnostic.zip` `7d19d968...`, DLL `c8aa1893...`, MVID
  `bf353306...`. Version unchanged; nothing installed.
- **Native: NOT RUN.** No KMC combat fixture on this machine; the startup smoke was qualified with `-WhatIf` only and not
  started (another lab was publishing; the installed game is the owner's). Owner playtest steps are in the handoff.
- **Next:** the owner's playtest of the candidate above (steps in the handoff) and decision. Before a release: set
  `BuildIdentity.RangedProvocationTrace` to `false`; the five recorded hardening items of round 24 are the first candidates
  if a hardening pass is wanted.
  Draft PR #84; not merged, released, tagged or installed.

# RELEASE 0.2.18 (2026-12-09, OWNER AUTHORIZATION)

Start here. The owner accepted PR #82 (below) and ordered: "This is accepted. Please merge this and cut a new release and
increment the version number." PR #82 merged as `15e3e69d`. Branch `codex/kmc-release-0.2.18` from main `15e3e69d`:

- `2732dbfe` Docs: `docs/RELEASE-NOTES-0.2.18.md`, current release links in README, CURRENT-SUPPORT and the issue ledger.
- `a481a837` **release: version 0.2.18** (`Info.json`, `version.json`, `BuildIdentity.cs`). Tagged `v0.2.18`.
- Gates at `a481a837`, workflow budget `release-0.2.18` (28.67 of 90 min spent, including the smoke):
  `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MmrTbApproachFocused.ps1`
  `TIER CANDIDATE PASS=8 FAIL=0` (15.03 min; components 1603/0, source 154/0, TB approach 31/31 children, harness 287/0,
  paired contracts, manifest contract, assembly 844/0), then `-Tier Fast -Focused` attack orders (14/14 children,
  attack-path harness 1130/0), seat, Trip, Bite, Mounted Shield, package admission and reuse, qualification packaging,
  base-game isolation 121/0 and startup-smoke rewrite: `TIER FAST PASS=12 FAIL=0` (12.12 min). Logs (lab
  `analysis-cache/mounted-alpha2-melee-pose-20261124/decomposition/release-0218/`): `release-candidate-a481a837.log`
  `94700ec5…`, `release-rest-a481a837.log` `e9081f1b…`, `release-package-a481a837.log` `02243b70…`.
- Package (`scripts/Package.ps1 -ArtifactQualifier release` under Windows PowerShell 5.1, clean worktree on local alias
  branch `codex/mounted-combat-release-0218-native` at `a481a837`, 0.79 min): ZIP
  `aed74b45cda2580bb999c7ff6746ed8fce9bc02943f5b1b1b14be214669c44ed`, DLL
  `457c2d25abdc8b8c1fe52d266e26a3bc2a6a4a61d1c692ee04cb38aa97eb4edf`, MVID `3c1915b9-a9fc-4d75-af39-53278a043dfe`.
  Validator 12/0; Python's namelist is exactly the two `/` members and `extractall` yields the folder.
- Startup smoke `release0218-smoke-1` on the exact ZIP: WhatIf purity PASS, then game PASS (0.2.18, DLL `457c2d25…`,
  UMM 0.33.0, no errors) and launcher PASS (`modsRestored` true, Mods `d3ba94b1…` and saves `6a8a8ad1…` identical, the
  ZFavoredClass listing rewrite verified and accepted, phase `restored`, no lock). Redacted copies:
  `docs/evidence/release-0.2.18/`.
- Lane: taken after Gunslinger's session, returned at 19:16Z (Flight next).
- **Not verified in the game by automation.** No KMC combat fixture exists on this machine, so no combat scenario ran.
  Pro's review of PR #82 (2026-12-09, no blocking findings) approved it as a source checkpoint and playtest candidate and
  said the native scenario rows that still assert the old adjacent-bow rule "must be revised and exercised before a
  release". The owner ordered the release after that review; the rows are unchanged and are listed in
  [the handoff](docs/RANGED-MOUNT-FOLLOW-THROUGH.md) for the next fixture-backed run.
- Open owner decisions from the review, recorded as known observations in the notes: an interrupted rider ends the order
  before the Horse attacks (the melee rule), two real-time behaviors that predate the change, and the cursor reach cache.
- Save format unchanged from 0.2.16 (schema 4).

# Ranged rider mount follow-through (2026-12-09, reviewed candidate, PR #82)

Start here. Owner mission: an eligible Horse in melee reach joins a mounted ranged attacker's ordinary attack, in both
combat modes, with its own actions and without approaching. Branch `codex/ranged-rider-mount-follow-through` from main
`dcee5748`. Read [the handoff](docs/RANGED-MOUNT-FOLLOW-THROUGH.md) first: scope, evidence, limits, playtest steps.

- **Change.** `8eda5c73` (Pro) removes the paired turn-based melee-only term from the dispatch policy, the partner cursor
  and the rider attempt that ends for the rider's own capability. Real time already behaved this way. The Horse keeps its
  own action and strike admission and gets no approach authority; ranged orders still get no fallen-target handoff.
- **Verified on Windows (Claude).** Pro's diagnosis holds. Baseline with only the 22 new cases: 12 pass, 10 fail; the
  repair: attack-path harness 1,086/0. Pro's three Linux movement failures do not occur on Windows.
- **Added.** `08698f06`: 30 connected lifecycle checks (spent or disabled Horse, each actor's own routine, target killed by
  the rider's shot, a click on every frame, Stop, newer work, replacement order, dismount, unmounted control).
  `34279783`: the lifecycle contract's `MountJoinsIntent` pin follows the removed parameter (the first Fast run failed
  there), and the partner cursor keeps native's pointer for a rider under `CanNotAttack`, whose click native turns into
  an approach move.
- **Gate.** Budget `ranged-mount-follow-through`. `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` on
  `db3c7f8d`: `TIER FAST PASS=4 FAIL=0` in 6.83 min (components 1,603/0, Validate-Source 154/0, 14 of 14 focused
  children, attack-path harness 1,130/0); the same on `ecd75400` (harness 1,122/0) and `34279783` (1,117/0) before it. Logs: lab `analysis-cache/mounted-alpha2-melee-pose-20261124/decomposition/ranged-follow-through/`.
- **Review.** Developer self-review, then the direct read-only Codex review the owner asked for; rounds and dispositions
  are in the handoff. The agent-review controller is not used. Round 1 (`09d0d6bb`): changes required; `ecd75400` fixes
  F1, F4, F5, F8 and F10 (one range authority for cursor and paired dispatch, busy-rider cursor, separate-turns
  terminal, two assertions). F2 and F3 (which rider endings leave the order to the Horse) follow the existing melee rule
  and are owner decisions; F6 and F7 are real-time behaviors that exist on main; F9 is the native observer rows.
  Round 2 (`4ce8e804`): those fixes and claims confirmed; changes required for G1 (the F5 correction retired an
  interrupted separate-turns refusal silently), G2 (cursor cache and body size) and G3 (a test); fixed in `db3c7f8d`.
  Round 3 (`889e48d5`): **ACCEPT**; H1 (the accepted 15-frame cursor reach cache and a sight blocker) is recorded, H2 is
  a wording fix.
- **Candidate `fd1f7c5b`.** `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MmrAttackOrdersFocused.ps1`:
  `TIER CANDIDATE PASS=8 FAIL=0` in 11.85 min (`Test-Harness.ps1` 287/0, assembly Kingmaker 844/0). Package
  (`-ArtifactQualifier ranged-follow-through`, alias branch `codex/mounted-combat-ranged-follow-native`): ZIP
  `aa8dc7a77992989f167443cd247f0dc1bc835268708fc52a725ce0d0d4bf6c5b`, DLL
  `471f7c425d8cf2b0299af62c56ac9f5dc2c22bb5a5e722b32cd46884a89d64aa`, MVID `db17bfcc-3495-407a-aeee-67df671635dd`,
  validator 12/0. Startup smoke `rangedfollow-smoke-1`: WhatIf purity PASS; game PASS (0.2.17, exact DLL, UMM 0.33.0)
  and launcher PASS (stage `restored`, Mods `d3ba94b1…` and saves `6a8a8ad1…` identical, no lock). Budget
  `ranged-mount-follow-through`: 42.53 of 90 min spent.
- **Native: gameplay NOT RUN, blocked.** This machine has no KMC fixture qualification, baseline or Working save, so no
  save-backed combat scenario can run. Several existing native scenario rows still assert the old turn-based rule (no
  Horse attack after an adjacent bow shot); the handoff lists them for the next fixture-backed run.
- No merge, release, version change or installation. Current release remains 0.2.17.

# RELEASE 0.2.17 (2026-12-08, OWNER AUTHORIZATION)

Start here. After PR #79 (below) merged as `045cdb22`, the owner asked for another release ("cut another release").
Branch `codex/kmc-release-0.2.17` from main `045cdb22`:

- `37813ec4` Docs: `docs/RELEASE-NOTES-0.2.17.md`, current release links in README, CURRENT-SUPPORT and the issue ledger.
- `4ae39745` **release: version 0.2.17** (`Info.json`, `version.json`, `BuildIdentity.cs`). Tagged `v0.2.17`.
- Package (`scripts/Package.ps1 -ArtifactQualifier release`, clean worktree on local alias branch
  `codex/mounted-combat-release-0217-native` at `4ae39745`, 1.14 min): ZIP
  `a634c75d587c39891720362dd911da819c463be7054a4afab516a01f376720ca`, DLL
  `dcaa6cf017f531f64faf56c4667ce6f2bc358d0efb22f84ace1fa81762da222b`, MVID `ff7abaa7-766d-4329-9b66-f6ff35057bac`.
  Validator 12/0; Python's namelist is exactly the two `/` members and `extractall` yields the folder. Three earlier
  attempts built nothing: the new worktree lacked the ignored `LocalGamePaths.props` (copied from the 0.2.16 worktree),
  then the lab wrapper's own MSBuild guard refused twice because the Waking Rune project was building in its own temp
  folder; the wrapper now refuses only an MSBuild whose command line names KingmakerMountedCombat (and any Kingmaker).
- Gates at `4ae39745`, workflow budget `release-0.2.17` (36.32 of 90 min spent, including the smoke):
  `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MmrTbApproachFocused.ps1`
  `TIER CANDIDATE PASS=8 FAIL=0` (20.65 min; components 1601/0, source 154/0, TB approach 31/31 children, harness 287/0,
  paired contracts, manifest contract, assembly 844/0), then `-Tier Fast -Focused` attack orders (attack-path harness
  1064/0), seat, Trip, Bite, Mounted Shield, package admission and reuse, qualification packaging, base-game isolation
  121/0 and startup-smoke rewrite: `TIER FAST PASS=12 FAIL=0` (12.61 min). Logs (lab
  `analysis-cache/mounted-alpha2-melee-pose-20261124/decomposition/release-0217/`): `release-candidate-4ae39745.log`
  `9dc423e9…`, `release-rest-4ae39745.log` `b10dff76…`, `release-package-4ae39745.log` `71f87334…`.
- Startup smoke `release0217-smoke-1` on the exact ZIP: WhatIf purity PASS, then game PASS (0.2.17, DLL `dcaa6cf0…`,
  UMM 0.33.0, no errors) and launcher PASS (`modsRestored` true, Mods `d3ba94b1…` and saves `6a8a8ad1…` identical, the
  ZFavoredClass listing rewrite verified and accepted, phase `restored`, no lock). Redacted copies:
  `docs/evidence/release-0.2.17/`.
- Lane: taken from Flight after Gunslinger's handoff, returned to Flight after the smoke (Flight then Dual Pistols).
- Not played in the game. Save format unchanged from 0.2.16 (schema 4).

## The change released in 0.2.17 (PR #79)

A nauseated rider could trigger the “no Standard action left” banner and a duplicate combat-log entry with every bow
attack click. Ranged attacks now use the same warning rule as melee attacks. A refused order retires with its diagnostic
trace. Specific attack refusals can still display a warning.

The offline click test gives the rider no Standard and puts a ready horse within biting distance. Three clicks on the
target produced three warnings on `a704ba81` and zero with the change. Neither actor attacked or spent an action.
All 48 mounted attack policy tests and all 20 focused attack-presentation checks passed with Roslyn on Linux.
The full component suite had the same 21 failures on both revisions. The game build and in-game playtest remain pending.

# STABLE RELEASE 0.2.16 (2026-12-07, OWNER AUTHORIZATION)

Start here. The owner playtested 0.2.16-alpha.9 and accepted it ("This passes my playtest"), then forwarded Pro's review:
proceed with stable 0.2.16 after a ZIP layout fix, a documentation update and a fresh qualification of the stable bytes
with the merged #76 tooling. Asked how far to go, the owner chose "Release stable 0.2.16", meaning tag it and mark it
Latest only if every check passes. Branch `codex/stable-0.2.16-prep` from main `4353b376`:

- `b12fcd9e` **ZIP layout.** Windows PowerShell 5.1's `Compress-Archive` named members `KingmakerMountedCombat\Info.json`,
  so Python on Linux extracted the alpha.9 ZIP to one file of that name and no folder. The validators missed it because
  they converted `\` to `/` first. `New-KmcModFolderArchive` (`scripts/QualificationPackaging.ps1`) writes
  `<folder>/<file>` members; `Validate-Package.ps1` and `Validate-ObserverPackage.ps1` check raw names and refuse a
  backslash. Both refuse the published alpha.9 ZIPs. Test fixtures use the same writer. New harness cases cover
  separator-only and platform extraction plus the two refusals; the packaging test's validator stand-in also refuses
  backslash names.
- `ddfaf0a0` **Docs.**
  - README and CURRENT-SUPPORT now list Mounted Shield as a save-dependent feat (`MountedRemovalPreparation`).
  - Keep a pre-upgrade save: 0.2.16 writes `kmc-mounted-state` schema 4, and 0.2.15's reader reports "unsupported schema"
    and restores no pair from it.
  - The UMM entry offers the Ctrl+F10 Horse Trip repair section.
  - UMM floor 0.28.2 → 0.31.1; current release links; a new ledger bullet; `docs/RELEASE-NOTES-0.2.16.md`.
- `bfc33a1b` **Version 0.2.16** (`version.json`, `Info.json`, `BuildIdentity.cs`). Against `v0.2.16-alpha.9`, `src` differs
  only in `BuildIdentity.cs`.
- **Package** (`scripts/Package.ps1 -ArtifactQualifier release` at `bfc33a1b`, alias branch
  `codex/mounted-combat-stable-0216-native`): `KingmakerMountedCombat-0.2.16-release-diagnostic.zip`, SHA-256
  `61d477f12eb7f284d5d35c27127615339a46aa3617787cb14ccbd8e9b500f4ed`; DLL
  `f84fbff146ed8368a1f45e39e21aad2a310e77b576342346778b4e04db252ef9`, MVID `0b308d03-9d89-4ba1-bb2a-30e1b062d151`;
  validator 12/0. Python `zipfile` lists exactly the two forward-slash members and extracts the folder.
- **Gate (budget `release-0.2.16`; wrappers and logs in `analysis-cache/.../decomposition/stable-0216/`), all on `bfc33a1b`:**
  - Candidate `-AssemblyTarget Kingmaker -Focused Test-MmrTbApproachFocused.ps1`: build, components 1601/0, Validate-Source
    154/0, TB approach (801.6 s), CANDIDATE `Test-Harness.ps1` 287/0, paired-activation contracts, runtime-artifact
    manifest contract, assembly Kingmaker 844/0. `TIER CANDIDATE PASS=8 FAIL=0` in 21.21 min
    (`stable-candidate-bfc33a1b.log`, `8eb2f756…`).
  - Fast focused block: attack orders (attack-path harness 1058/0), Horse seat, Horse Trip, Horse Bite, Mounted Shield and
    package admission and reuse all PASS, as did qualification packaging (22 cases). Then `Test-BaseGameIsolation.ps1` FAIL
    in 9 s with "Runtime state is ambiguous: Kingmaker=1": the Gunslinger loader-compat game had started at 18:39
    (`stable-rest-bfc33a1b.log`, `c59e4dde…`).
  - Rerun after that session released the lane: base-game isolation 121/0 and `Test-StartupSmokeRewrite.ps1` PASS
    (`stable-rest2-bfc33a1b.log`, `6dd37c41…`).
- **Native: startup.**
  - WhatIf `stable0216-smoke-1` purity PASS.
  - Run `stable0216-smoke-1`: game side PASS (Kingmaker 2.1.7b, UMM 0.33.0, Harmony12 1.2.0.1, 0.2.16, the exact DLL), and
    launcher PASS with no errors. The #76 launcher verified and recorded the ZFavoredClass listing rewrite.
  - Mods `d3ba94b1…` and saves `6a8a8ad1…` were identical before and after. No lock was left.
  - Records: [docs/evidence/release-0.2.16/INDEX.md](docs/evidence/release-0.2.16/INDEX.md).
- **Gameplay acceptance:** the owner's playtest of alpha.9 (same game code). UMM log `Log.txt` in the lab root, SHA-256
  `4740ea17fefc6079f0ae9c56b4c956d8a095fff31f2f5fd303c1c2edc4a9a9a9`: `biteClip=Started` 5/5; handoff bindings Partner 3,
  KillerContinuation 1; one strike-facing line (arrival error -38.3°, windup 0.0°); no mod exception.
- **Open observations:** the real-time Horse post-move wait behind the rider's queued first attack; the unreproduced extra
  turn; X05.

# ALPHA PRERELEASE 0.2.16-alpha.9: ALPHA.8 PLAYTEST REPAIRS (PR #75, 2026-12-07, OWNER AUTHORIZATION)

Start here. After five review rounds the owner approved PR #75 and asked for it to be merged and released ("Alright this is
approved. Please merge all of this work and make a new release."). PR #75 merged into main as `168bd257`. Release commit
`94eddd80` (branch `codex/kmc-release-0.2.16-alpha.9`) changes only the version (`version.json`, `Info.json`,
`BuildIdentity.cs`). The alpha is a GitHub prerelease, never Latest; 0.2.15 stays stable. Notes and checklist R01-R07:
[docs/RELEASE-NOTES-0.2.16-alpha.9.md](docs/RELEASE-NOTES-0.2.16-alpha.9.md).

- **Owner's publishing conditions (in session, 2026-12-07, verbatim answers):**
  - Known Candidate environment failures, namely the two `Test-Harness.ps1` cases that read the archived 0.1.0 phase3e
    package plus `Test-RuntimeArtifactManifestContract.ps1`, which reads `runtime-evidence/final105-p08-mammoth-tb`:
    **"Yes, if only those three"**. Every other Candidate check, ZIP validation and the startup smoke must pass.
  - Startup smoke: **"Yes, if exactly that"**. The game side must pass, and the launcher's sole failure must be a
    quarantined foreign-mod write with matching Mods and save digests.
- **Gate (budget `mounted-alpha2-melee-pose-20261124`; wrappers and logs in `analysis-cache/.../decomposition/alpha9-release/`),
  all on `94eddd80`:**
  - Candidate (`-AssemblyTarget Kingmaker`, seven focused suites): build; components; Validate-Source; MMR attack orders
    (attack-path harness 1058/0); TB approach (1096 s); Horse seat; Horse Trip; Horse Bite; Mounted Shield: all PASS. The
    block ceiling then refused package admission (0.9 min of the 30-min block left). Log `alpha9-candidate-gate-94eddd80.log`
    (`1e3968c8…`).
  - Fast focused block: package admission and reuse PASS (407.5 s). Then `Test-Harness.ps1` 257/26: 24 cases refused
    "Runtime state is ambiguous: Kingmaker=1" because the Gunslinger lab's loader-compat game started mid-run, plus the 2
    archive cases (`alpha9-candidate-rest-94eddd80.log`, `9cde384d…`). Superseded by the rerun below.
  - Fast focused rerun after the lane was free: paired-activation contracts PASS; `Test-Harness.ps1` 281/2, the two archive
    cases only (`alpha9-candidate-rest2-94eddd80.log`, `37c1e365…`).
  - `Test-RuntimeArtifactManifestContract.ps1` FAIL: `Get-Content` of the missing `final105-p08-mammoth-tb/runtime-request.json`
    (`alpha9-candidate-rest3-94eddd80.log`, `90219f2b…`).
  - Assembly contracts: `Test-AssemblyContracts.ps1 -Target Kingmaker` run directly, 844/0 (`alpha9-assembly-kingmaker-94eddd80.log`,
    `ffa1df35…`). An earlier focused run selected both targets (Fast cannot pass `-AssemblyTarget`). Its Kingmaker child
    passed 844/0 and its Wrath child failed for lack of Wrath paths (`alpha9-candidate-rest2-assembly-both-94eddd80.log`,
    `3396a19f…`). That was a selection error, not a product result.
  - Verdict: the only failures are the three the owner allowed.
- **Package** (`scripts/Package.ps1 -ArtifactQualifier release` at `94eddd80` under Windows PowerShell 5.1, local alias branch
  `codex/mounted-combat-alpha9-native`): `KingmakerMountedCombat-0.2.16-alpha.9-release-diagnostic.zip`, SHA-256
  `cf226621153cfddaebf5a1225391e367451364aefe5b74690fd1c8e42cfcea88`; DLL
  `42623807d781b3938b428f8005dcb2e1773034439d8d483a34e68649fa132aea`, MVID `cf9acd0c-0b98-4485-815a-3977f87199cc`; validator
  12/0. The observer ZIP `2c0fe382…` is reused unchanged (validator 8/0).
- **Native: startup only.**
  - WhatIf `alpha9-smoke-1` PASS (purity).
  - Run `alpha9-smoke-1`: game side PASS (Kingmaker 2.1.7b, UMM 0.33.0, Harmony12 1.2.0.1, the exact DLL, no errors).
  - Launcher verdict FAIL, solely the Mods restoration: ZFavoredClass rewrote its own `loaded_blueprints.txt`, with the same
    three Gunslinger archetype lines missing as for alpha.8. The write was quarantined while the live Mods tree returned to
    its pre-run snapshot.
  - Mods `d3ba94b1…` and saves `6a8a8ad1…` were identical before and after. They were independently recomputed after the
    guarded recovery attempt, which left the lock by design.
  - The owner answered the separate lock question "Clear it (Recommended)", and only that run's lock was deleted
    (`decomposition/alpha9-release/alpha9-smoke-1-lock-review.md`). A Gunslinger session waiting on the lane was told.
  - Records: [docs/evidence/release-0.2.16-alpha.9/INDEX.md](docs/evidence/release-0.2.16-alpha.9/INDEX.md).
- **Not observed in the game:** every gameplay change (R01-R07). Combat scenarios still need an owner-supplied disposable
  save; none exists on this machine.

# ALPHA.8 PLAYTEST REPAIRS (2026-12-06, OWNER MISSION; MERGED AS PR #75, RELEASED AS 0.2.16-alpha.9)

Start here. Branch `codex/alpha8-playtest-repairs` from main `c023845d` repairs the owner's 0.2.16-alpha.8 playtest reports (one
row per report, causes, checks and open observations in
[docs/missions/mmr-split/alpha8-playtest-repairs.md](docs/missions/mmr-split/alpha8-playtest-repairs.md)):

- `68d510c8` turn-based exhaustion notice quiet; `a42f8276` Horse Bite clip start when native's avatar-mask gate added none;
  `5222162c` paired mount full attack (native default attack mode on the mount's private context); `ac177b49` + `5dc3dfb5` order
  handoff past a fallen target; `a5d92201` arrival facing; `4329572e` party AI toggle projects the leased horse onto its rider;
  `345512a1` partner attack cursor. Section 3b (post-move attack timing) is analysed, not changed.
- Gate: Fast focused (Horse Bite, attack orders, TB approach, paired-activation contracts) PASS=7 FAIL=0 in 13.9 min on `345512a1`;
  `5dc3dfb5` checked with its reproduction and neighbours only.
- **Native: NOT RUN** (no combat fixture on this machine). Every gameplay claim is code-only; in-game acceptance is open.
- No merge, release, tag, package or installation.

## Release infrastructure follow-up for alpha.9

Branch `codex/release-qualification-fixtures` uses disposable inputs in the two
installation/restore cases and the runtime-artifact manifest contract. The ordinary
startup smoke can record one verified ZFavoredClass listing rewrite in the transaction
state and in `startup-smoke-quarantined-write.json`. See the
[validation policy](docs/VALIDATION-POLICY.md#shared-transaction-surfaces-and-the-no-deployment-window).

The standalone `Test-StartupSmokeRewrite.ps1` passed on Linux PowerShell in 4.4 s.
With the Windows path check adapted to the host separator in a scratch diagnostic,
the two transaction cases passed in 6.5 s, `Test-RuntimeArtifactManifestContract.ps1`
passed 13/13 in 4.0 s, and the four smoke transaction/recovery cases passed in 6.5 s.
A different ZIP was refused by explicit historical replay. The original ZIP was
unavailable. The neighboring harness-selection suite returned 6/8 on both main and
this branch under Linux because two assertions require Windows-style product paths.
The formal Windows Candidate and a guarded game launch remain unverified on this branch.

# ALPHA PRERELEASE 0.2.16-alpha.8: ALPHA.7 PLAYTEST FIXES (PR #73, 2026-12-05, OWNER AUTHORIZATION)

Start here. The owner playtested 0.2.16-alpha.7 and sent the log (`Log(1).txt` in the lab root, SHA-256
`02d16c675f1671e3fd745ecad45ae7f12d935fba6bf3ccc9a743c8a9fe0fb9a0`) and a continuation; after code review passed on
`380194bd` the owner authorized merging PR #73 and publishing 0.2.16-alpha.8 once the Windows Candidate gate, ZIP
validation and guarded startup smoke pass. P01-P07 are post-release owner playtests.

- **PR #73 `codex/mounted-alpha7-playtest`** (from main `07fad022`):
  - Real-time rider attacks: the rider's first attack command is queued at once while the rider cools down (native
    readiness still decides the swing); a mounted archer with a legal shot holds position, out of range the pair closes
    to weapon range and stops (`de9fbea8`). The alpha.7 log recorded six completed automatic rider melee attacks but no
    timestamp for range entry or the first weapon event.
  - Group AI enabling the Horse's own AI no longer dismounts a healthy pair in real time; the active relationship update
    restores the owned lease (`68b7ef0a`; review fix: `Game.Instance` read inside the containment).
  - Seat on area entry: two agreeing evaluated resting frames correct the displayed seat while final calibration
    continues (`903eaa15`; review fix: only a change of more than 2 cm re-attaches the saddle).
  - Horse Bite: all seven alpha.7 Bites had no clip at impact (clip weight 0) while every hoof strike played at full
    weight. A windup trace and the action's clip inventory are logged per strike (`f56bfb8e`, `d205bed8`). A silent exact
    Bite gets one visual-only Hoof after its native act (`b0b2927d` through `380194bd`): the native Bite keeps its handle,
    act timing, attack rule, damage and spending; the Hoof starts at the command's next OnTick or OnEnded once native
    advanced past the strike, as a plain handle on the Horse's manager, only when it releases or cancels nothing native and
    both the Horse's Hoof and Bite actions interrupt; it is suppressed when any handle of the strike showed playback or was
    unreadable, for a clip at the act, after a finished command, and for a Horse that is down, cannot act, prone or
    stunned. Native facts behind it: a clip's act event sets only its own handle's `IsActed` (AnimationClipEventsCache);
    native acts a silent special attack 0.1 s after a start without playback. Four review rounds; the event-free-copy and
    final-strike-only intermediate designs were withdrawn (`2dc453d9`, `2dc456f1` superseded by `7e462fd0`).
  - Stale `Test-Harness.ps1` assertions repaired with the same meaning (`cf20464b`, `cf10af4d`): they still named forms
    the PR-1 work merged in alpha.7 had already removed from main (`principal.CombatState.ManualTarget = target;` now
    `OwnManualTarget`; `!ranged || action != MountPrimaryNatural` now the Domain plan's `AllowApproach`; the delegated
    point move now built by one factory). The alpha.7 Fast gate never ran this Candidate script.
- **Version:** 0.2.16-alpha.8 (`version.json`, `Info.json`, `BuildIdentity.cs`). Notes and checklist P01-P07:
  [docs/RELEASE-NOTES-0.2.16-alpha.8.md](docs/RELEASE-NOTES-0.2.16-alpha.8.md).
- **Gate (budget `mounted-alpha2-melee-pose-20261124`, wrappers and logs in `analysis-cache/.../decomposition/pr73/`):**
  - Candidate (`-AssemblyTarget Kingmaker`, seven focused suites) on `15351aef`: build PASS; components 1596/0;
    Validate-Source 154/0; MMR attack orders 14/14 children; MMR-02 31/31 (attack-path harness 1026/0); Horse seat 13/13;
    Horse Trip 12/12; Horse Bite 14/14; Mounted Shield 17/17; package admission and reuse PASS; then CANDIDATE
    `Test-Harness.ps1` 280/3. Log `alpha8-candidate-gate-15351aef.log` (`937659cb…`). The first attempt stopped at build
    because the fresh worktree lacked the pinned loader references (`…-attempt1-no-loader-pins.log`).
  - The remaining Candidate steps, admitted as Fast focused runs on `cf20464b`/`cf10af4d` (only `scripts/Test-Harness.ps1`
    differs from `15351aef`; the DLL is identical): paired-activation contracts PASS; Kingmaker assembly contracts 837/0
    (the focused run also tried the Wrath child, which this machine has no assemblies for); `Test-Harness.ps1` 281/2 on
    `cf10af4d` (`alpha8-candidate-harness-cf10af4d.log`, `919b54e3…`).
  - **Not passing, environment only:** the two `Test-Harness.ps1` cases that read the archived
    `KingmakerMountedCombat-0.1.0-phase3e-fallback.1-…-manual-review-diagnostic.zip`, and
    `Test-RuntimeArtifactManifestContract.ps1`, which reads the archived run record `runtime-evidence/final105-p08-mammoth-tb`.
    Neither file exists on this machine (the run archives were cleared before 2026-11-20). The two harness cases are the
    baseline failures recorded for the UMM 0.31.1 milestone (`docs/evidence/umm-0311/test-harness-summary.json`).
- **Package** (`scripts/Package.ps1 -ArtifactQualifier release` at `cf10af4d` under Windows PowerShell 5.1, local alias
  branch `codex/mounted-combat-alpha8-native` because the guarded launcher admits only that prefix):
  `KingmakerMountedCombat-0.2.16-alpha.8-release-diagnostic.zip`, SHA-256
  `d59535f88a4e674c168d83cfac7302528118318e40e0a3855a84783786eadbc4`; DLL
  `7dea9eeab7313d8e2fdad739ba864216a630d7ed97728866e265b787786cb442`, MVID `97bd8439-a1b9-4d7c-a025-cbc8749fd3c2` (the
  identity the gate logs record); validator 12/0. The observer ZIP `2c0fe382…` is reused unchanged (validator 8/0).
- **Native: startup only.** WhatIf `alpha8-smoke-whatif` PASS (purity). Run `alpha8-smoke-1`: game side PASS (Kingmaker
  2.1.7b, UMM 0.33.0, Harmony12 1.2.0.1, the exact DLL, no errors; the old UMM platform-pin failure is gone). Launcher
  verdict FAIL, solely `restoration-blocked`: ZFavoredClass rewrote its own `loaded_blueprints.txt` (three Gunslinger
  archetype lines fewer), which was quarantined while the live Mods tree returned to its pre-run snapshot. Mods
  `d3ba94b1…` and saves `6a8a8ad1…` identical before and after, independently recomputed after the guarded recovery
  attempt; the owner reviewed the write and authorized clearing the run's lab lock
  (`decomposition/pr73/alpha8-smoke-1-lock-review.md`). Records:
  [docs/evidence/release-0.2.16-alpha.8/INDEX.md](docs/evidence/release-0.2.16-alpha.8/INDEX.md).
- **Not observed in the game:** every gameplay change above (P01-P07). Combat scenarios still need an owner-supplied
  disposable save; none exists on this machine.
- **Publication record (correction, 2026-12-05).** The owner's conditions for publishing were a passing Windows Candidate
  gate, ZIP validation and guarded startup smoke. ZIP validation passed; the Candidate gate did not complete (the tier
  stopped at `Test-Harness.ps1`, two harness cases and `Test-RuntimeArtifactManifestContract.ps1` fail on archived files
  absent here) and the smoke's launcher verdict was FAIL. The owner did not authorize publication despite those results:
  the only in-session approval answered the lab-lock question and covered clearing the lock. **Publication occurred before
  the stated conditions were met.** On 2026-12-05 the owner kept the prerelease available for the playtest and asked for
  this records-only correction; tag `v0.2.16-alpha.8` and the ZIP are unchanged. Future releases: permission to clear a lab
  lock is not permission to publish with a failed or incomplete check; publish only when every stated condition passes,
  or with the owner's explicit permission to publish despite the named result.

# MOUNTED MELEE REPAIR INTEGRATION AND ALPHA PRERELEASE 0.2.16-alpha.7 (2026-12-04, OWNER AUTHORIZATION)

Start here. On 2026-12-04 the owner reported that PR-2 (#70) passed review and authorized merging every Mounted Melee
Repair PR and cutting a new release with an incremented version. This is the PR-6 integration (`codex/mounted-alpha2-integration`).

- **Merged into main `11e8e22b` (0.2.16-alpha.2), in this order:**

  | PR | Branch | Head merged | Reviewed source | Requirement |
  | --- | --- | --- | --- | --- |
  | #70 PR-2 (contains #65 PR-1) | `codex/mmr-tb-approach` | `cc2d6972` | `b970fdba` (PR-1 `aa15e1f2`, head `f7edd298`) | MMR-02 (MMR-03/04/05) |
  | #68 PR-3 | `codex/mmr-horse-seat` | `54311f1d` | `8bfe701d` | MMR-01 |
  | #66 PR-4 | `codex/mmr-horse-trip` | `78c9bae4` | `d615d1d5` | MMR-06 |
  | #67 PR-5 | `codex/mmr-horse-bite` | `dc5ef19d` | `1253836a` | MMR-07 |

- **Integration edits** (the only changes not in a reviewed child):
  - Additive conflicts (project files, test registrations, runtime-script parameters, `OnAction`) keep both sides.
    `Test-Harness.ps1` keeps PR-5's stricter exit (`-or $passed -eq 0`).
  - The disable path is composed as `docs/missions/mmr-split/PR-2-PR-4-lifecycle-composition.md` specifies:
    PR-4's `ServiceLifecycleSequence.Disable` starts with one boundary call, `BeginTeardown()`, which runs PR-2's
    `MountedServiceTeardownSequence.BeginDisable` over the root's `TeardownSteps` and maps its verdict to PR-4's refusal
    messages. `IServiceLifecycleBoundary` replaces `SaveOrTeardownBusy` and `HandleModDisable` with `BeginTeardown`
    (new enum `ServiceTeardownStart`); PR-4's test fake keeps the same order. `Validate-Source.ps1` and
    `Test-MountedAlpha2LifecycleContract.ps1` check the composed path (SetEnabled → ServiceLifecycleSequence.Disable →
    LifecycleBoundary.BeginTeardown → BeginDisable, before the Shield stop) instead of PR-2's direct call.
  - The Horse Trip repair text now says "0.2.16-alpha.2 and earlier" (alpha.2 also granted the fact).
  - Found by the integration gate and fixed in their own commits (each failed log kept under
    `analysis-cache/.../decomposition/pr6/`):
    - `d1cfac89`: PR-1 and PR-4 each added the same `LoadedUnit` test helper; one copy kept (CS0102).
    - `20debf70`: the five MMR focused suites still ran `Test-UmmBuildReference.ps1` and read
      `obj\references\umm-0.31.1`, both removed by main's UMM 0.31.1 baseline (#62); they now use the pinned
      `obj\loader-references` input, as main's Mounted Shield suite does. The attack-path harness command defines PR-5's
      read-only Horse Bite observation members (`ObserveHorseStrike`, `AttachHorseBite`) as inert; the Horse Bite suite
      covers them.
    - `40d9eb1c`: PR-5's terminal-delivery check recognised the minimal outcome by a null `ActorId`; PR-1 review R4-F6
      attributes the actor on both paths, so it now uses `TargetId` (set only by the detailed description) and also
      requires the minimal outcome's actor.
    - `eff4e495`: the continuous-drive contract (run by the Mounted Shield suite) reads PR-2's three-parameter
      `InternalRunPostfix` (native `fromQueue`, PR #70 review R5-F5); the observations it asserts are unchanged.
  - **Version 0.2.16-alpha.7, not alpha.3:** PR #64's unpublished private test builds already used 0.2.16-alpha.3 to
    alpha.6 (`artifacts/KingmakerMountedCombat-0.2.16-alpha.3-mounted-alpha3-bd63035e-diagnostic.zip` and later), so
    alpha.7 is the next unused version. The first release commit `fc5fb331` said alpha.3; the rename is its own commit.
- **Version:** 0.2.16-alpha.7 in `version.json`, `Info.json` and `BuildIdentity.cs`; assembly version stays 0.1.0.0. The
  removal observer keeps `0.1.0-observer.8` and is unchanged since 0.2.16-alpha.2: the release reuses its frozen ZIP
  (`KmcRemovalObserver-0.1.0-observer.8-release-diagnostic.zip`, SHA-256 `2c0fe382…`), which the packager will not rebuild. Notes and the owner playtest checklist (N01-N10):
  [docs/RELEASE-NOTES-0.2.16-alpha.7.md](docs/RELEASE-NOTES-0.2.16-alpha.7.md).
- **Budget:** `mounted-alpha2-melee-pose-20261124` (the program budget that covers PR-6 delivery).
- **Gate on the release commit `d175735e` (budget `mounted-alpha2-melee-pose-20261124`): PASS in 17.25 min.** Command:
  `scripts/Test-Tiers.ps1 -Tier Fast -Focused` with the five MMR focused suites, `Test-MountedShieldFocused.ps1` and
  `Test-PackageAdmissionAndReuse.ps1`, run by `decomposition/pr6/Gate-Alpha3-Direct.ps1` on the exact clean commit with the
  shared lane checked first. Build PASS; components 1593/0; Validate-Source 154/0; MMR-03/04/05 14/14 children; MMR-02
  31/31 (attack-path harness 1009/0); MMR-01 13/13; MMR-06 12/12; MMR-07 14/14; Mounted Shield 17/17; package admission
  and reuse 65/0. Log `alpha7-gate-d175735e.log`, SHA-256 `78deb619062de128eeb47c19b20911172a9376ca7eee6f7b50d5ca0b0f76972d`.
  - Earlier attempts, all kept: `fc5fb331` refused (lane held by another session), then build failure (CS0102);
    `d1cfac89` and `20debf70` and `40d9eb1c` failed one focused child each (fixed as listed above); `eff4e495` passed
    in 16.48 min but carried version alpha.3 and was not packaged.
- **Packages** (`scripts/Package.ps1 -ArtifactQualifier release` at `d175735e` under Windows PowerShell 5.1, clean rebuild):
  - `KingmakerMountedCombat-0.2.16-alpha.7-release-diagnostic.zip`, SHA-256
    `0c02e1c3029ff81f4d641df5a53dc5d427fd7f5467d6ff7f68c670e34c026040`; DLL
    `f6e457ea7809043bbb89bd20144940c286dc04f86a9f80e40dec32460a679e58`, MVID `94b4b8cd-71ad-4586-9b8e-c6c2c22ebce0` (the MVID
    the gate's contracts read; the build is deterministic); validator 12/0.
  - `KmcRemovalObserver-0.1.0-observer.8-release-diagnostic.zip`, SHA-256
    `2c0fe38225adbffccec2fe2e31dff82d6a93eeaac9a1d470b065110e5350b1d7`, reused from 0.2.16-alpha.2; validator 8/0.
  - Records: [docs/evidence/release-0.2.16-alpha.7/INDEX.md](docs/evidence/release-0.2.16-alpha.7/INDEX.md). A first
    packaging attempt under PowerShell 7 failed before packaging (the packager starts `$PSHOME\powershell.exe`); a second
    at the alpha.3 commit stopped on the immutable observer ZIP. Both logs are kept.
- **Publication plan:** the integration PR merges to main (merge commit), which also records #65, #66, #67, #68 and #70 as
  merged; the annotated tag `v0.2.16-alpha.7` points to `d175735e`, the release commit that built the mod package; a GitHub prerelease,
  not Latest, with the packages and their manifests.
- **Native:** NOT RUN, startup included; no installation, launch or save change.

# INTEGRATION AND ALPHA PRERELEASE 0.2.16-alpha.2 (2026-11-26, OWNER AUTHORIZATION)

Start here. The owner accepted PR #62 (UMM 0.31.1 baseline; reviewed source `060d21c1`, archive `20bf1351`, 10/10
correction rounds, no open findings) and authorized on 2026-11-26 its integration with current main and publication of
the integrated result as an alpha prerelease (not Latest; 0.2.15 stays the stable release).

- **Branch:** PR #62's own branch `codex/umm-0311-baseline-20261123`, fast-forwarded (owner, 2026-11-26, through PR #62's
  existing enrollment) to the integrated candidate first prepared on `codex/umm-0311-integration-20261126` (from
  `20bf1351`; that route, draft PR #69, is superseded). The accepted archive `20bf1351` is kept unchanged in the
  history. Merge commit `3e2c44a6` integrates main
  `783b2b3d` (Mounted Shield, PR #61). Main carried #63's earlier companion pin (`5be0f737`), which PR #62 had already
  reconciled (`0cbf0167`); the merge keeps PR #62's pins and tooling, main's Mounted Shield sources, tests and records,
  and removes #63's separate restore helper, its test and its pin file (no longer a compile input). The Mounted Shield
  focused gate checks the 0.31.1 loader bindings against the build's own pin (same genuine bytes `2e038ff2…`).
- **Version:** 0.2.16-alpha.2 in `version.json`, `Info.json` and `BuildIdentity.cs`; assembly version stays 0.1.0.0. The removal
  observer keeps `0.1.0-observer.8` (declared minimum 0.31.1 since PR #62). Notes:
  [docs/RELEASE-NOTES-0.2.16-alpha.2.md](docs/RELEASE-NOTES-0.2.16-alpha.2.md).
- **Budget:** `release-0.2.16-alpha.2`, 30-minute allowance (owner, 2026-11-26), separate from the completed correction
  budget `umm-0311-baseline` (47.64 of 48.62 min), which is unchanged.
- **Offline (release commit `7a9861a5`, budget `release-0.2.16-alpha.2`):**
  - Controller focused gate `-Tier Fast -Focused Test-MountedShieldFocused.ps1`: PASS in 140.6 s (4/4 steps; components
    1525/0, Validate-Source 153/0, 17 of 17 Mounted Shield children, including the loader bindings 25/0 against the
    0.31.1 compile pin and 25/0 against the installed 0.33.0 loader). An earlier attempt failed in its build step
    (4.7 s): the new worktree had not yet acquired the pins (`scripts/Get-PinnedLoaderReferences.ps1`).
  - Controller focused gate `-Tier Fast -Focused Test-PackageAdmissionAndReuse.ps1`: PASS in 265.2 s (4/4; components
    1525/0, Validate-Source 153/0, package admission and reuse 65/0).
  - Static loader API audit of both packaged DLLs: mod 14 types/42 members and observer 8 types/20 members resolve on UMM
    0.31.1, 0.32.4, the owner's 0.33.0 and 0.33.4 ([records](docs/evidence/release-0.2.16-alpha.2/INDEX.md)). Static only.
- **Packages** (`scripts/Package.ps1 -IncludeRemovalObserver -ArtifactQualifier release` at `7a9861a5`, one clean build):
  - `KingmakerMountedCombat-0.2.16-alpha.2-release-diagnostic.zip`, SHA-256
    `64a4317c5fcc6ce3a66e513788a120145120df5979d31d1243ccb26ae893a7ca`; DLL
    `2105f305856a65c85b82e0294341462bf6ffe0e89420ea011ef860864fe5ddc8`, MVID `34815fb3-3bd1-4d52-8571-46345f170bea`
    (the DLL both gates tested); validator 12/0.
  - `KmcRemovalObserver-0.1.0-observer.8-release-diagnostic.zip`, SHA-256
    `2c0fe38225adbffccec2fe2e31dff82d6a93eeaac9a1d470b065110e5350b1d7`; DLL `f9697f91…` (byte-identical to PR #62's
    reviewed observer); validator 8/0.
- **Publication plan:** after review, PR #62 merges to main; the annotated tag `v0.2.16-alpha.2` points to `7a9861a5`,
  the commit that built both packages (their manifests record it); a GitHub prerelease, not Latest, with both packages
  and their manifests.
- **Native:** NOT RUN, startup included; no installation, launch or save change.

# UMM 0.31.1 BASELINE (2026-11-24, UNRELEASED, DRAFT PR #62)

Start here. Owner direction: UMM 0.31.x consistently across the Kingmaker mods, newer loaders checked separately. Both
shipping products (the mod and the separately shipped removal observer) declare **0.31.1** and compile against the
pinned UnityModManager 0.31.1.0 and 0Harmony12 1.2.0.1 (`scripts/loader-reference-pins.json`, acquired by
`scripts/Get-PinnedLoaderReferences.ps1` into ignored `obj/loader-references`; never the installed loader, never packaged).
PR #63's parallel fixes are reconciled here ([record](docs/UMM-0311-BASELINE.md#reconciliation-with-pr-63-and-windows-validation-2026-11-24)).

**Entry points (current).**
- `scripts/Build-Local.ps1`: acquire the pins, build, and write the build receipt.
- `scripts/Package.ps1 -IncludeRemovalObserver -ArtifactQualifier <q>`: one build packages and validates both products.
  `scripts/Package-Observer.ps1` packages the observer alone.
- `scripts/Validate-Package.ps1` / `scripts/Validate-ObserverPackage.ps1`: validate any ZIP.
- `scripts/Test-Tiers.ps1 -Tier Fast|Candidate -Focused <Test-*.ps1>`: the controller gate.
  - `-SkipBuild` reuses outputs only while the build receipt (`bin/<cfg>/.loader-input-stamp`) is current. The receipt
    covers the loader pins and their parser and verifier, both MSBuild loader targets, the repository-root
    `Directory.Build.props` and `Directory.Build.targets` and the observer's inherited `tools/Directory.Build.props` and
    `tools/Directory.Build.targets` whether or not Git tracks them, project files, the build bootstrap
    `scripts/Build-Local.ps1`, the local `LocalGamePaths.props`, the manifests `Info.json` and `version.json`, every
    compiled source under `src/`, `tools/KmcRemovalObserver/` and `tests/`, the cached loader bytes, and the bytes of both
    DLLs and the component runner.
  - Fast and Candidate check the receipt in their first admitted step (nothing is hashed before budget admission); Full
    checks it once, through `scripts/Test.ps1 -SkipBuild` inside its admitted umbrella step, and a direct
    `scripts/Test.ps1 -SkipBuild` checks it the same way before any runner starts. Test.ps1 then exits with the dedicated
    receipt-refused code (51417): that Full attempt is charged to its budget entry and leaves the recorded Full-suite
    duration as it was (established, or unknown). A Full run whose work started records its measured duration whether
    it passes or fails. In the Full plan and estimate the receipt check is a visible prerequisite timed within the
    umbrella, so its standalone duration is not added; Fast and Candidate keep their separately timed receipt step. Before any
    Full duration is recorded, a Full -SkipBuild run uses a positive recorded receipt-check duration as an admission lower bound
    (selection and the Full step), while the plan's total stays unknown and no Full history is written. `-Plan` reports the receipt state, read-only, on
    both the reuse-check line and the artifact line.
- `scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1`: the guarded native launcher. It checks that the measured owner
  profile (`umm-0.33.0`) is the installed loader before any admission, compares the installed UnityModManager and
  Harmony 2 (`0Harmony.dll`) it measures with that profile at dependency admission before staging, and records the
  profile in the admission receipt. It offers
  no other loader profile: a native row on another loader needs its own reviewed disposable environment (follow-up).

**Candidate (source `11df053b`; later commits are harness, test, documentation and evidence changes).** Both DLLs are
byte-identical to the round-2 candidate (`f5a9f386`): no production input changed after `11df053b`.

| Product | DLL SHA-256 / MVID | Loader references | Package (qualifier `umm-0311-11df053b`) | Validator |
| --- | --- | --- | --- | --- |
| Mounted Combat | `d20474bf…756d` / `9db1be50-…` | UnityModManager 0.31.1.0, 0Harmony12 1.2.0.1 | `89352f07…f78c` | 12/12 |
| Removal observer | `f9697f91…1958` / `a5e1bb2f-…` | UnityModManager 0.31.1.0, 0Harmony12 1.2.0.1 | `43c5fc82…99ed` | 8/8 |

Records: [`docs/evidence/umm-0311/`](docs/evidence/umm-0311/INDEX.md). The index names the producer of every file.

**Static API audit (both packaged DLLs).** Every UnityModManager and 0Harmony12 member each DLL binds resolves, by name and
decoded signature, on UMM 0.31.1, 0.32.4, the owner's installed 0.33.0 and 0.33.4 (mod: 14 types/42 members; observer: 8
types/20 members). The audit was recorded for the same DLL bytes at `f5a9f386` and is reused. Tool: the LoaderApiAudit
sources committed as `loader-api-audit-Program.cs.txt` and `loader-api-audit-csproj.txt` (.NET 8;
`dotnet build -c Release`, then
`LoaderApiAudit.exe --mod <dll> --json <out> --assemblies UnityModManager,0Harmony12,0Harmony --profile "<id>=<UnityModManager.dll>;<0Harmony.dll>;<0Harmony12.dll>"`
per profile). Profiles 0.31.1/0.32.4/0.33.4 are component-assembled from the author's NuGet packages; 0.33.0 is the
owner's installed loader (`loader-profiles.md`). The full measured inventory of the four profiles, with the owner's
extra `0Harmony-1.2.dll`, is `loader-profile-inventory.json` (measured for `272238ce`). Static evidence only.

**Controller gate.** `Test-Tiers.ps1 -Tier Fast -Focused Test-PackageAdmissionAndReuse.ps1` under the mission budget
`umm-0311-baseline` passed on `293668a4` in 205.2 s: 4/4 steps, 1,488 component checks, 153 source checks and 45 focused
checks (`d8376646` passed the same gate in 222.6 s before that documentation-only correction). In round 4 the gate on
`0413ac8d` failed (203.5 s; 1,488 components and 153 source checks passed, 49 of 51 focused checks): the two new
budget-order cases started a nested tier against a disposable budget while the gate's own entry was active, which the
budget rules refuse; `dbe51d82` runs those two cases as top-level invocations. The gate on the final review commit is
recorded by the controller and on the draft PR. The budget record, with the owner's 15-minute
allowance adjustment and its authorizing assignment, is `docs/evidence/umm-0311/workflow-budget-umm-0311-baseline.json`.

**Budget reconciliation (round 5).** The round-4 direct focused runs (outside budget admission) were imported into
`umm-0311-baseline` with the append-only import (`Reconcile-WorkflowBudget.ps1 -ImportKind`) after the owner accepted them
as a one-time documented overrun (no exemption for later direct runs): `Test-FrozenProductSource` plus
`Test-Chunk7NativeLoaderContracts` 11.5 s, `Test-PackageAdmissionAndReuse` 166 s and 184 s (each run's own timer), and
two `Validate-Source` runs, 20.9 s and 13.9 s (estimates: upper bounds from the measured tool-call spans, which also
included a commit). The four gate entries, including the failed round-4 gate, are unchanged. The reconciled total was
20.62 min; the owner then authorized 10 more minutes from it, recorded as the second `allowanceAdjustments` entry
(15 -> 30.62 min) with the authorizing text. Round-5 direct runs are imported the same way. The record at the time of
the round-5 evidence is `docs/evidence/umm-0311/workflow-budget-umm-0311-baseline-r5.json`; the round-4 copy keeps its
original identity.

**Offline checks.** Round 10 (counted in the budget): `Test-TierSelection` 30/0 (the actual Full selector with a zero-second
receipt record persists no estimate; that entry, interrupted before any measurement, blocks admission until reconciled)
and a plan-only probe (0 s: no bound; 0.4 s: 1 s bound). Round 9 (counted in the budget): an R8-F1 reproduction (plans for the four estimate cases and one
admission-refused run against temporary budgets) and `Test-TierSelection` 29/0; the receipt lower-bound case runs in the
controller gate. Round 8 (counted in the budget): `Test-TierSelection` 29/0 and a plan-only `Test-Tiers` probe;
the Full outcome and estimate cases run in the controller gate. Round 7 (counted in the budget): `Test-FrozenProductSource` 41/0 (a committed mixed-case
`tools/directory.BUILD.Targets` rejects the archived observer and keeps main-only reuse; a mixed-case root
`directory.BUILD.Props` requires another candidate) and `Test-TierSelection` 29/0 (the real receipt helper with a
current Debug receipt). Round 6 (counted in the budget): `Test-FrozenProductSource` 37/0 (committing
`tools/Directory.Build.targets` or `.props` rejects the archived observer and keeps main-only reuse; removing it restores
the observer) and a step-history probe; `Test-PackageAdmissionAndReuse` runs in the controller gate. Round 5
(`d5268152`, counted in the budget): `Test-BaseGameIsolation` 121/0 (owner-profile
admission: matching fixture recorded, Harmony 2 alone changed refused), `Test-Chunk7NativeLoaderContracts` 118/0 (the
launcher admits dependencies against the owner profile before staging), `Validate-Source` 153/0;
`Test-PackageAdmissionAndReuse` runs in the controller gate. Round 4: `Test-PackageAdmissionAndReuse` 51/51 at `dbe51d82` (run with a simulated enclosing
workflow entry), `Test-FrozenProductSource` 32/32 and `Test-Chunk7NativeLoaderContracts` 117/117 at `d63d4cc0`. Round 3 (`11df053b`), unchanged since:

| Check | Result |
| --- | --- |
| `Test-PinnedLoaderMsBuild` | 12/12 |
| `Test-PackageAdmissionAndReuse` | 45/45 (round 3) |
| `Test-FrozenProductSource` | 28/28 (round 3) |
| `Test-Chunk7NativeLoaderContracts` | 116/116 (round 3) |
| `Test-UmmLoaderContractChecks` | 23 passed, 2 unassessed inputs |
| `Test-Harness` | 280 passed, 3 failed |

The three `Test-Harness` failures are the pre-existing ones, the same on `f5a9f386` and the pre-reconciliation commit
`a61c1a5c`: two need deleted Phase 3E artifacts, and one is a composition-boundary check. An earlier run while another
session's disposable game copy was running did not qualify (222/61), because Test-Harness refuses runtime cases while a
Kingmaker process exists.

**Native (not run on any row).** The guarded launcher stages into the live installation's Mods folder under a
transactional restore. This mission authorizes native runs only through approved disposable harnesses, and this
repository has none that copies the game.

| Loader | Prerequisite for a native row |
| --- | --- |
| 0.33.0 (installed, the default runtime profile) | A disposable game-copy harness for this repository, or the owner's explicit authorization for a guarded live-installation run. |
| 0.31.1 (baseline) | That, plus an environment whose installed loader is 0.31.1 with Harmony 2.3.1.1, and a reviewed way to admit that profile at the launcher (it admits only the owner profile; follow-up). The `runtime` profile record exists for the readers. |
| 0.32.4, 0.33.4 | A reviewed runtime profile with exact UMM and Harmony identities, then a guarded disposable environment. |

Combined mod stacks: not run for this candidate. Historical native records keep their original 0.28.2/0.33.2 identities.
No release, merge, installation, loader replacement or save mutation is part of this checkpoint.

## 2026-11-23 source checkpoint (history)


Owner direction: use UMM 0.31.x consistently across the Kingmaker mods, checking newer loaders separately.
The existing Tabletop Rules Expansion/Cutscene Skip baseline is exactly 0.31.1. Main and removal observer
manifests now declare it, and both projects use hash-verified 0.31.1/Harmony12 build references rather than the
installed loader. Direct MSBuild validates the same pins. The genuine 0.31.1 identity is recorded separately
from the historical 0.28.2 and newer 0.33.0/0.33.2 profiles.

Read [docs/UMM-0311-BASELINE.md](docs/UMM-0311-BASELINE.md) for exact scope and remaining checks. No baseline
production build, API binding sweep or native run has completed here. The Windows device is unavailable.
The historical native environment fingerprint is unchanged; it is evidence of its original environment, not
evidence of a 0.31.1 run. No release, merge, installation or game/save mutation is part of this checkpoint.

# MOUNTED SHIELD PRIVATE ALPHA (2026-11-24, OWNER AMENDMENT 2, PR #61)

The current milestone is a reviewable **private alpha** for the owner's own playtesting. Package
`artifacts/KingmakerMountedCombat-0.2.16-alpha.1-mounted-shield-cc17fe36-diagnostic.zip` (SHA-256
`d7143ba3d8b297f5eacc2a71e9c5f4fd0ae1df57a4cbbdb52ff515c656b91545`), version `0.2.16-alpha.1`, DLL `cab993f6…` (MVID
`103a44bc…`), source `cc17fe36`. Independent targeted recheck PASS on `bb903669`; controller round-1 to round-3 corrections in `6fb53633`, `fedb7008` and `cc17fe36`; offline gates pass. **No native testing
occurred** (zero guarded starts) and no test save was created; all gameplay, persistence, compatibility and UI acceptance is
deferred to the owner's alpha playtest. Install, rollback, checklist and limitations:
[docs/mounted-shield/PRIVATE-ALPHA.md](docs/mounted-shield/PRIVATE-ALPHA.md). Not a release; 0.2.15 remains the current
release.

# MOUNTED SHIELD CONTINUATION (2026-11-23, OWNER AMENDMENT 1, PR #61)

The UMM 0.31.1 baseline below (companion commit `5be0f737`) is incorporated in `codex/mounted-shield`. Production
`cb74ad58`, corrected through supplemental review round 14 (latest source `cb1a881a`; rounds 12–14 found no shipped-feature
defect; none of the fourteen rounds returned PASS), adds the complete selection rollback (PN3-F3 remainder), planned final check totals for forced rolls, and the
Mounted Shield gameplay driver (`sprint6-shield-rt`, `sprint6-shield-tb`, persistence case `mounted-shield-tb-manual`)
with its reader; PN3-F5 is recorded as an optional compatibility limitation. Offline gates pass (focused Fast on
`cb1a881a`). The developer report went to the controller as blocked. Native acceptance is still BLOCKED, now only by the fixture: the canonical qualified
`KMC_AUTOMATION_BASELINE`/`WORKING` pair and its qualification record are absent. Read section 0 of
[docs/mounted-shield/HANDOFF.md](docs/mounted-shield/HANDOFF.md) for identities, receipts, the review and the exact input needed.

# UMM COMPATIBILITY BASELINE (2026-11-23, OWNER DECISION)

The owner confirmed the older baseline used by the sibling mods: **UMM 0.31.1**. This development branch pins that
build reference and declares that minimum. The exact current Windows native target is separately **UMM 0.33.0**,
using its already reviewed installed-file identity; a working newer installation need not downgrade.

Read [the dated loader decision](docs/CHUNK7-NATIVE-LOADER-IDENTITY.md#2026-11-23-owner-selected-0311-build-baseline-and-exact-runtime-target).
The prior Mounted Shield record below is the frozen run at `f19c8333`; its missing native fixture, gameplay driver,
current independent review and native acceptance remain outstanding. Its earlier loader-pin owner decision is resolved
by this change. Historical FAIL/blocked evidence stays unchanged. This patch has no native or Linux/Proton acceptance.

The companion patch must enter the existing factory enrollment through its guarded import/development/push flow.
No merge, release, installation, controller state edit or new enrollment is part of this checkpoint.

# MOUNTED SHIELD FEAT (2026-11-23, BRANCH codex/mounted-shield, PR #61)

Start here. The sections below this one are dated history, newest first.

- **Mission:** [docs/missions/mounted-shield/MISSION.md](docs/missions/mounted-shield/MISSION.md), the owner's packet,
  byte-identical. Software factory, foreground: enrollment `kmc-codex-mounted-shield-20261123114646-4433`, plan `single`.
- **Feature:** a passive combat feat (prerequisites Mounted Combat and Shield Focus). The rider's shield base bonus plus
  Shield Focus and Greater Shield Focus, never enhancement, becomes a native shield bonus on the current mount's AC and an
  addition to the Mounted Combat hit-negation Mobility check. Three-feat coordinated publication with independent
  withdrawal. Supplied icon embedded byte-for-byte.
- **Offline:** controller focused Fast gate PASS on `9bbd6112` (components 1507/0, Validate-Source 153/0, focused 7 of 7:
  native contract 74/0, Mounted Archery donor 54/0, ranged movement 5/0, continuous drive 59/0, replay subscriber 21/0,
  Ranger selection 183/0, localization keys). DLL `3cc05893…`, MVID `9f36d10f…`.
- **Independent review:** three supplemental read-only Codex rounds, each CHANGES REQUIRED (5, 6 and 7 findings; all but
  PN3-F5 fixed, last in `9bbd6112`, which has not been reviewed again); see [docs/mounted-shield/PRE_NATIVE_REVIEW.md](docs/mounted-shield/PRE_NATIVE_REVIEW.md).
- **Native:** BLOCKED. UMM 0.33.0 installed against the 0.33.2 pin (owner decision) and no KMC Working fixture. No game
  launch, staging or install.
- **Read:** [docs/mounted-shield/HANDOFF.md](docs/mounted-shield/HANDOFF.md) and its
  [acceptance ledger](docs/mounted-shield/ACCEPTANCE_LEDGER.json).
- **Factory endpoint:** BLOCKED (developer report `blocked`; required native evidence), not AWAITING_OWNER_REVIEW.
- **Not authorized:** merge, release, install.

# RELEASE 0.2.15: SAVE-WAIT DIAGNOSTICS AND ACCURATE SAVE MESSAGES (2026-11-22)

- **Release:** 0.2.15, by owner order on 2026-11-22, from main after PR #59 (merged as `d409bffc`). Notes:
  [docs/RELEASE-NOTES-0.2.15.md](docs/RELEASE-NOTES-0.2.15.md). The package identity is recorded on the GitHub release.
- **Version:** 0.2.15 in `version.json`, `Info.json` and `BuildIdentity.cs`; the assembly version stays 0.1.0.0.
- **Content:** X05's diagnostics and accurate save messages, plus records. Save format unchanged from 0.2.14.
- **Open:**
  - X05 itself (cause not established; needs an owner log with 0.2.15 or a disposable save);
  - nothing in 0.2.15 was run in the game, startup included;
  - the UMM 0.33.0/0.33.2 platform pin (owner decision).
- **Offline (release commit `804b85ba`, budget `release-0.2.15`):** Fast tier PASS in 1.22 minutes.
  - Components 1488/0, Validate-Source 153/0.
  - Focused gate `Test-SaveDoorLockFocused.ps1`, 2 of 2 children: wait regression 16/0 with 8/8 mutations killed;
    readiness equivalence against 0.2.14 over 1,024 states, 0 failures; persistence contracts 228/0.

  Log `artifacts\release-0.2.15\gate-fast-804b85ba.log` (sha256 `2c579740…`).
- **Package:** `KingmakerMountedCombat-0.2.15-release-diagnostic.zip`, SHA-256
  `0b650bb3dea5003e36606a217d1f2269f1b42b69050d35b5f1785bc18d228af8`. DLL
  `dc52d015ad6b4a80075ab22d8a1ddde6d4de52f09158e66f3c870d625becb515`, MVID `efc09c78-4831-424e-9aad-2d898d1cc88c`.
  Package validator 11/0. Built from `804b85ba`, log `artifacts\release-0.2.15\package-804b85ba.log` (sha256 `91e3e1a0…`).
- **Native:** not run, startup included.
- **Previous release:** `v0.2.14`, merge `61519031`.
- **Not done:** no install, staging or loader replacement.

# POST-COMBAT SAVE AND DOOR LOCK: DIAGNOSTIC CHECKPOINT (2026-11-22, BRANCH codex/mounted-save-and-door-lock)

- **Mission:** [docs/MOUNTED-SAVE-AND-DOOR-LOCK-MISSION.md](docs/MOUNTED-SAVE-AND-DOOR-LOCK-MISSION.md). Manual review
  procedure by owner direction (Claude develops; Howie takes the handoff to Pro). No controller enrollment.
- **Status:** diagnostic checkpoint plus accurate failure reasons, revised after the first Pro review (`0b4b8fa4`, four P2
  findings, all addressed). **Not a repair**, because the blocking condition is not identified.
  - All four quicksave requests entered the deferred wait, so readiness was false at each activation. The log does not
    identify the blocking condition, establish that it was the same across requests, or measure any wait.
  - Three requests then failed the wait's world/mode/loading check. On the ordinary path that is a disallowed mode or a
    manual loading screen, not a world change; which one is unknown. The fourth was still waiting when the log ends.
  - The save wait refuses ordinary command starts, door commands included: a source-supported explanation for the door
    symptom. Recovery after the wait is not yet verified in the game.
- **Changed:**
  - `SaveEffectsReady` is now a single evaluation returning the first refusing term and its owner (same terms, order and
    short-circuit);
  - each wait, timed from activation, reports changes of its blocking owner or refusing condition (bounded), and ends with
    the latest snapshot and its outcome (`ReadyToSerialize` only once native serialization started; faults are `Faulted`);
  - refusals name a menu/dialog/cutscene, a loading screen or a replaced world, and the blocker.

  No readiness, hold, timeout, ordering or save-format change.
- **Offline (round 2):**
  - Fast PASS: components 1487/0, Validate-Source 153/0.
  - Focused `Test-SaveDoorLockFocused.ps1`: wait regression 15/0 with 8/8 mutations; readiness equivalence against base
    1,024 states, 0 failures; persistence contracts 228/0.
  - The menu assertion fails on base `61519031` with the incident's text.
  - Three existing harnesses already fail on base, identically on the candidate.
- **Package (for the owner reproduction):** `KingmakerMountedCombat-0.2.14-save-door-lock-diagnostic-diagnostic.zip`, sha256
  `8aebca4c…`, DLL `49b91e73…`, MVID `8ba02420…`, from clean `3cd7975d`. Pro approved this checkpoint at `079f4e9e`; its
  non-blocking notes are fixed in `3cd7975d` (Fast PASS: components 1488/0, wait regression 16/0, 8/8 mutations).
- **Native:** not run (no qualified fixture; incident save not here; no startup smoke of this DLL yet).
- **Needed:** an owner log with this build (the `Mounted save wait` lines name the blocker) or a disposable copy of the save.
- **Read:** [docs/SAVE-AND-DOOR-LOCK-HANDOFF.md](docs/SAVE-AND-DOOR-LOCK-HANDOFF.md).

# RELEASE 0.2.14: TOOLBAR PLACEMENT, CAPITAL COMPANION SCREENS, DOWNED-TARGET ATTACK (2026-11-22)

- **Release:** 0.2.14, by owner order on 2026-11-22, from main after PR #57 (merged as `4e5c9c0c`). Notes:
  [docs/RELEASE-NOTES-0.2.14.md](docs/RELEASE-NOTES-0.2.14.md). The package identity (zip and DLL SHA-256, MVID,
  release-source commit, tagged merge) is recorded on the GitHub release.
- **Version:** 0.2.14 in `version.json`, `Info.json` and `BuildIdentity.cs`; the assembly version stays 0.1.0.0.
- **Content:** X02 (toolbar placement), X03 (capital companion screens) and X04 (explicit attack on an already-unconscious
  enemy), plus records. Save format unchanged from 0.2.13.
- **Open:**
  - none of the three was played in the game;
  - X04's original prone-target report is unreproduced;
  - the owner playtest steps are in [the handoff](docs/CITY-AND-PRONE-HANDOFF.md), section 12;
  - the UMM 0.33.0/0.33.2 platform pin (owner decision).
- **Offline (release commit `55ea6603`, budget `release-0.2.14`):** Fast tier 4/0 in 1.75 minutes: components 1473/0,
  Validate-Source 153/0, focused gate 8 of 8 children (41/41 mutations killed). Log
  `artifacts\release-0.2.14\gate-fast-55ea6603.log` (sha256 `ca83b567…`).
- **Package:** `KingmakerMountedCombat-0.2.14-release-diagnostic.zip`, SHA-256
  `8dbcebc9112a4eac5f0135a9a5b9713593c0aa41fc5d49295ee359031f95ee07`. DLL
  `b077dbf7594602d14acc3592d252bc41c414687c8c526d2e9466a61288e6efb1`, MVID `6a4f8ce8-aec4-484b-b249-36b41763276d`.
  Package validator 11/0. Built from `55ea6603`.
- **Native (startup only):** run `release-0.2.14-smoke-140` with the release DLL, packaged deterministically at
  `55ea6603` on the local alias branch `codex/mounted-combat-release-0.2.14-native` (zip `025dffff…`). Results:
  - game side PASS, all 17 mods `active=true` (Tabletop Rules Expansion 0.0.140 included), every exact-token patch
    installed, `failure=none`, no Mounted Combat exception;
  - harness verdict FAIL only on the UMM 0.33.0/0.33.2 platform pin (not re-pinned);
  - restoration exact: Mods digest `51a2e474…` and save digest `6a8a8ad1…` unchanged;
  - log copy `analysis-cache\release-0.2.14-native\output_log.txt` (`b47df211…`).

  Budget `release-0.2.14`: 3.23 of 90 minutes.
- **Previous release:** `v0.2.13`, merge `dbf63702`.
- **Not done:** no install, staging or loader replacement.

# CITY TOOLBAR, CITY COMPANION ACCESS AND PRONE RANGED TARGET (2026-11-21, PR #57; MERGED AND RELEASED IN 0.2.14)

Dated history: the state before the merge.

- **Branch:** `codex/mounted-city-and-prone-fixes` from main `dbf63702` (0.2.13). Development candidate only: no merge,
  release or install; native startup smoke only.
- **Mode (2026-11-22):** ordinary interactive Claude development under
  [the manual continuation mission](docs/MOUNTED-COMBAT-CITY-AND-PRONE-MANUAL-CONTINUATION-MISSION.md). The second
  controller enrollment stopped after its review round 3 (`changes_required`, ten findings). Its records are archived
  (`6c1a61d7`, records 115–126) and it is cancelled (PR comment `status-9-cancelled`). Claude answered all ten findings
  (source `e429d290`). The owner's Pro review of `74fa9931` closed seven at source review and kept three open (R2-F2,
  R2-F3, R2-F5). Claude corrected those three (`397fb226`). The second Pro review closed R2-F2, accepted the R2-F5
  correction in source and asked for an executed hook check, and kept R2-F3 open. Claude answered both (`2d0bde62`). The
  third Pro review accepted those in source and raised one new P2 (R6-F1, the pin's authority). Claude corrected it in
  source candidate `36f95d53`, where the focused Fast gate passes (8 children). The fourth Pro review (of `fb8f7a34`)
  closed R6-F1 in source and accepted the checkpoint for guarded native verification.
- **Native (2026-11-22):**
  - Candidate checks on `fb8f7a34`: the focused gate passes; `Test-Harness` 278/3 is baseline-identical; the F2 reader
    stops at T09.
  - Package `KingmakerMountedCombat-0.2.13-pr57-city-prone-native-diagnostic.zip` (`5033e156…`), whose DLL is the gate's
    `8de5a104…`.
  - One guarded startup smoke, `pr57-city-prone-smoke-1`: game side PASS, all 17 mods active, every new patch installed;
    harness FAIL only on the UMM 0.33.0/0.33.2 pin; restoration exact.
  - No gameplay case ran. No qualified KMC Working fixture exists here, and no driver covers the three outcomes. They stay
    owner-playtest PENDING.
  - Budget `development` 79.63 of 90 minutes.
- **Fixes:** Mount / Dismount keeps the player's toolbar arrangement through temporary absence (area changes, the
  capital's reserve roster, saves there). One production component, `MountedToolbarLifecycle`, owns every toolbar
  boundary; `NativeMountedControlService` is its narrow adapter. The capital's Inventory/Character/Spellbook roster
  lists reserve owners' own animal companions (a UI projection of `UIUtility.GetGroup`). The identified rejection of an
  explicit mounted attack on a living target that was already unconscious is corrected in source. The original
  prone-target report remains unreproduced; whether the reported target was conscious and prone or already unconscious
  remains unknown. Save format unchanged.
- **Read:** [the handoff and acceptance record](docs/CITY-AND-PRONE-HANDOFF.md). Gameplay cases are deferred to owner
  verification there, with the playtest steps and the exact missing native prerequisites (section 11).

# RELEASE 0.2.13: TABLETOP RULES EXPANSION STARTUP CONFLICT (X01) FIXED (2026-11-20)

- **Release:** 0.2.13, by owner order on 2026-11-20, from main after PR #55 (merged as `a4d25e45`). Notes:
  [docs/RELEASE-NOTES-0.2.13.md](docs/RELEASE-NOTES-0.2.13.md). The package identity (zip and DLL SHA-256, MVID,
  release-source commit, tagged merge) is recorded on the GitHub release.
- **Version:** 0.2.13 in `version.json`, `Info.json` and `BuildIdentity.cs`; the assembly version stays 0.1.0.0.
- **Content:** only the X01 repair (below) and records. Save format unchanged from 0.2.12.
- **Previous release:** `v0.2.12`, merge `12527350`. It does not load beside Tabletop Rules Expansion.
- **Native (startup only, beside the installed Tabletop Rules Expansion 0.0.140):** the release DLL `197053e3…`
  (MVID `401084a4…`), packaged deterministically at the release commit on a local `codex/mounted-combat-*` alias
  branch, run `release-0.2.13-smoke-140`: game-side PASS, all 17 mods `Active`, `failure=none`, no structural
  exception; harness verdict FAIL only on the UMM 0.33.0/0.33.2 platform pin (owner decision; not re-pinned);
  restoration exact. The reviewed repair build gave the same result (`gunslinger-click-compat-smoke-140b`). Not
  verified: 0.0.191 natively, the owner's `Quicksave2`, mounted-click and firearm gameplay.
- **Not done:** no install, staging or loader replacement.

# 0.2.12 STARTUP CONFLICT WITH TABLETOP RULES EXPANSION: REPAIRED, MERGED AS PR #55 (2026-11-20)

- **Defect (release-blocking, in released 0.2.12):** with Tabletop Rules Expansion (mod id `KingmakerGunslinger`)
  installed, 0.2.12 is `Not loaded`: both mods transpile `ClickUnitHandler.OnClick`'s command submissions and
  whichever runs second throws. A save that references Mounted Combat content (toggle
  `3c81f5a02be74d96a4e07d1c92b6f385`) then fails to load in that session. Reproduced offline with the released 0.2.12
  DLL and Tabletop Rules Expansion 0.0.191 (and 0.0.140). 0.2.11 and earlier are not affected (prefix only).
- **Repair:** branch `codex/gunslinger-click-approach-compat` from `12527350` (`v0.2.12`), PR #55, merged into main
  as `a4d25e45` and released in 0.2.13.
  The transpiler guards the submission instead of replacing it; both submission shapes are recognised exactly; both
  Harmony orders compose to the same method. Read the
  [repair handoff](docs/GUNSLINGER-CLICK-COMPAT-REPAIR-HANDOFF.md).
- **Review:** accepted for verification, no blocking defect; the `Validate-Source.ps1` exception (exactly one
  constant line naming the other mod's type, asserted unique and confined) is accepted.
- **Evidence:** new `Test-GunslingerClickComposition.ps1` (real transpilers of both mods through the installed loader,
  all four orders, executed composed slice): released 0.2.12 fails with the incident's exception; the repair passes
  21/0 after one independent review (no blocking findings; corrections in `80dc8f78`). Fast 5/0; Candidate checks
  pass apart from baseline-identical or evidence-absent failures (Test-Harness 278/3 = baseline). Package
  `KingmakerMountedCombat-0.2.12-gunslinger-click-compat-diagnostic.zip` (SHA-256 `c4b9de66…2cec3`, DLL `5d79c78c…`).
- **Native startup (installed Tabletop Rules Expansion 0.0.140, not the incident's 0.0.191):** run
  `gunslinger-click-compat-smoke-140b` with the reviewed DLL `5d79c78c…`: game-side PASS, both mods `Active`,
  `failure=none`, no structural exception. Harness verdict FAIL only on the platform pin: this machine runs UMM 0.33.0,
  the fingerprint pins 0.33.2 (not changed; owner decision). Restoration exact. The empty `runtime-backups` and
  `runtime-staging` roots were created first (cleared lab, no interrupted transaction).
- **Not verified:** native startup with 0.0.191 (staging it needs an owner-approved pinned input in the launcher's
  retained-dependency guard), the owner's `Quicksave2` recovery (save not available), mounted click and firearm
  gameplay. The composition evidence substitutes ground admission and native command execution.
- **Not done:** no permanent installation.

- **Release:** 0.2.12, by owner order on 2026-11-19, from the merged Known Issues Remediation Epic (PRs #45–#53, merged
  into main as `446985b7`). Notes: [docs/RELEASE-NOTES-0.2.12.md](docs/RELEASE-NOTES-0.2.12.md). The package identity
  (zip and DLL SHA-256, MVID, release-source commit, tagged merge) is recorded on the GitHub release.
- **Version:** 0.2.12 in `version.json`, `Info.json` and `BuildIdentity.cs`; the assembly version stays 0.1.0.0. UMM's
  `ParseVersion` compares integer parts, so 0.2.12 reads newer than 0.2.11.
- **Previous release:** `v0.2.11`, historical release merge `7a5cd2c3`, built from `86ad9cc1`. (`22945394` is the
  earlier merge of the mounted-attack-stall repair, PR #43.)
- **Save change:** a save made while a pair waits to remount after a world-map arrival writes `kmc-retained-intent`
  version 2; 0.2.3–0.2.11 load that pair dismounted. Every other save is written as before.
- **Read:** the [epic closeout](docs/KNOWN-ISSUES-REMEDIATION-EPIC-CLOSEOUT.md), the
  [current issue ledger](docs/CURRENT-KNOWN-ISSUES.md) and [current support, removal and rollback](docs/CURRENT-SUPPORT.md).
- **Engineering complete offline, now released:** T01–T03, S02, M01–M03, M05, C02, C04, A01, A02, A04 (automatic
  churn), A05 and U01–U04; M04's investigation (all identified marker defects repaired); R01 (not reproducible), A03
  (explanation settled); D01–D03.
- **Documented intentional behaviour:** C03's safe bounds (its notice repaired), R02's ranged rule, A04's real-time wait.
- **Unresolved:** S01 (saving report after the Ratnook door, cause not established); M04's original incident (not
  attributable); C01 (in-combat scripted rider movement, unsupported with its blocker); T04–T08 (stale harnesses, open
  correction); T09 (needs retained native evidence, open investigation).
- **Excluded:** the epic's manual/native acceptance list and feature expansions (Cavalier, barding, enemy mounted AI,
  exotic mounts, full celestial template, Run, Mythic Mounted Archery, real-time ranged rule, general content removal,
  six-pair combat).
- **Not run in the game before release.** No known-issues fix, gamepad session or interface screen was checked
  natively. Owner/HUMAN PLAY acceptance remains pending.
- **Package limit (owner decision):** packaging first failed: the DLL (9,488,896 bytes) exceeded the validator's 9 MiB
  DLL entry bound, which the epic's growth had crossed (0.2.11 was 9,352,704). The owner raised the bound to 10 MiB in
  `scripts/Validate-Package.ps1` and its harness guard; the 5 MiB ZIP bound, allowlist and hashes are unchanged.
- **Not done:** no install, staging or loader replacement.

# KNOWN ISSUES REMEDIATION EPIC MERGED INTO MAIN, BEFORE RELEASE 0.2.12 (2026-11-19); RELEASE THEN v0.2.11; NATIVE NOT RUN

Dated history: the state after the integration and before release 0.2.12.

- **Release:** the latest release is still `v0.2.11`: historical release merge `7a5cd2c3` (2026-11-15), package built
  from release-source commit `86ad9cc1`. (`22945394` is the earlier merge of the mounted-attack-stall repair, PR #43.)
- **Main:** contains the merged Known Issues Remediation Epic after `v0.2.11`. PRs #45–#52 were merged in order on
  2026-11-19 with ordinary merge commits (#45 `faf1195d`, #46 `1fb225a1`, #47 `3d51199e`, #48 `c458042d`, #49 `4342596e`, #50 `1c88d070`, #51 `dd52f359`, #52 `4b2c0a52`); PR #53 delivers this documentation and closeout and lands after them.
  No new version or release was made: main still declares 0.2.11 and assembly version 0.1.0.0, and a build of main is
  a different binary from the `v0.2.11` package. Main's product source is the accepted Sprint 7 product build
  `e54009e9`.
- **Release status of main:** unreleased, not release-qualified, native acceptance absent.
- **Read:** the [epic closeout](docs/KNOWN-ISSUES-REMEDIATION-EPIC-CLOSEOUT.md) (identity, package accounting,
  integration, validation, unresolved and excluded work), the [current issue ledger](docs/CURRENT-KNOWN-ISSUES.md) (one
  disposition per ID) and [current support, removal and rollback](docs/CURRENT-SUPPORT.md).
- **Engineering complete offline:** T01–T03, S02, M01–M03, M05, C02, C04, A01, A02, A04 (automatic churn), A05 and
  U01–U04; M04's investigation (all identified marker defects repaired); R01 (not reproducible), A03 (explanation
  settled); D01–D03.
- **Documented intentional behaviour:** C03's safe bounds (its notice repaired), R02's ranged rule, A04's real-time wait.
- **Unresolved:** S01 (saving report after the Ratnook door, cause not established); M04's original incident (not
  attributable); C01 (in-combat scripted rider movement, unsupported with its blocker); T04–T08 (stale harnesses, open
  correction); T09 (needs retained native evidence, open investigation).
- **Excluded:** the epic's manual/native acceptance list and feature expansions (Cavalier, barding, enemy mounted AI,
  exotic mounts, full celestial template, Run, Mythic Mounted Archery, real-time ranged rule, general content removal,
  six-pair combat).
- **Native:** NOT RUN by any known-issues sprint or by the integration; no Sprint 7 screen viewed. Owner/HUMAN PLAY
  acceptance of the releases remains pending.
- **Not authorized:** release, tag, version bump, package, install, staging, loader replacement, reviewer request or a
  further sprint.

# KNOWN ISSUES REMEDIATION, SPRINT 7 (CORRECTED AFTER THE REVIEWS OF 292CD23C, E7720F39 AND 89ACE80F) — MOUNTED PRESENTATION: U01-U04 IMPLEMENTED AND VERIFIED OFFLINE; NATIVE NOT RUN, NO SCREEN VIEWED (2026-11-19)

Branch `codex/kmc-known-issues-sprint7` (draft PR stacked on `codex/kmc-known-issues-sprint6`, PR #51), from the
accepted Sprint 6 checkpoint `f835c503`. Read the [Sprint 7 handoff](docs/KNOWN-ISSUES-SPRINT7-HANDOFF.md) and the
[current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **Presentation only:** every change projects current authoritative state onto native UI. No action, cost, cooldown,
  `TimeMoved`, allocation, command, routing, initiative, scheduling, activation, saved identity, GUID, fact, grant,
  progression, save format, selection or combat participation changes.
- **U01:** after forced (charge) travel recorded on the mount's allocation for the exact live activation, the mount's
  Move and Standard prediction actions show 0 usable distance and no five-foot step is promised. Native's Unable state
  and every cost are unchanged; the next activation is native again.
- **U02:** the exact public slot whose click handed native target selection to a hidden delivery ability is drawn with
  native's own selected mark, through a weakly held value-identity mapping that ends with the selection operation and at
  every lifecycle boundary.
- **U03:** the Paladin class panel omits the weapon-bond upgrades for a Divine Mount character or a bond not yet chosen,
  from projected copies of the shown descriptor's progression data. Grants and data unchanged.
- **U04:** a mounted rider's party portrait carries the embedded saddle badge; a folded mount's tracker hover
  highlights its own rider's existing entry. No entry, order, scheduler or selection change.
- **Review of `292cd23c` (`92310c52`):**
  - R1: the hover is the world hover of the mount's view (a portrait hover never reaches the tracker, installed IL).
    KMC's redirect is one owned lease of weak references and identities, released exactly before every native hover
    pass and at a tracker rebuild, its own pair's cleanup (R5), generation change, load, area unload, world discard,
    disable and disposal. Native's own pass already clears an ordinary true-then-false; it ran detached under the real patches.
  - R2: the badge follows the native per-frame portrait refresh (`UpdateCrippled`) and bind (`Initialize`), not
    `HealthUpdate` (hit-point changes only, withdrawn), and is removed at load, area, world discard, disable and
    disposal; failed removals and a throwing logger never stop cleanup.
- **Review of `e7720f39` (`6ff46a2a`):**
  - R3: releasing the hover redirect is a bounded, weak cleanup obligation. Clearing `HoveredUnit` and the rider row's
    false run independently; the obligation is kept until each completes, its target is gone or replaced, or native's
    own completed pass recomputes that tracker, and is retried at every hover prefix, rebuild, pair cleanup, boundary,
    disable and disposal.
  - R4: a badge whose removal fails is hidden and stays owned as a residue under the same bound of 32, retried at every
    portrait refresh and boundary, never reused as a portrait's badge; a part-built badge is owned from birth.
- **Review of `89ace80f` (`e54009e9`):**
  - R5: a pair's cleanup ends the active hover redirect only when it is exactly the redirect's pair (owner, generation,
    rider, mount, read from the relationship); any other pair's cleanup, or one whose identity cannot be read, only
    retries owed cleanup. Load, area unload, world discard, disable and disposal still release it whatever its pair.
- **T09 (new):** `Test-Finalize2UpgradeReaders.ps1` needs retained r05 native evidence absent from this lab; identical
  at the base.
- **Checks:**
  - Fast PASS 21/0 (0.91 min) (budget `known-issues-sprint7`, 4.63 of 90 min).
  - Components 1411/0; presentation contracts 239/0. The reviewed `6ff46a2a` fails the 7 unrelated-pair R5 cases.
  - Kingmaker assembly contracts 815/0; Validate-Source 151/0; harness 277/4, identical to the Sprint 6 base.
  - Mutation campaign P1-P34: 34/34 caught (serial, isolated).
  - Product-build commit `e54009e9`, DLL SHA-256 `851c44d6473210afd82630f33871356681460f2337b95a63a843b8849a7df21d`, MVID `6551bd65-dc7e-4ba5-bbfb-3bf84ed277c2`.
- **Native:** NOT RUN, and no screen was viewed. Nothing was launched, staged or installed. Sprint 8 was not started.
- **Not authorized:** merge, release, tag, version bump, install, loader replacement, reviewer request or Sprint 8.

# KNOWN ISSUES REMEDIATION, SPRINT 6 (CORRECTED AFTER THE REVIEWS OF 2AE4CC8B, FA533E97, DFFD3E72 AND 95AE0B30) — ATTACK REQUESTS AND TERMINALS: A01/A02/A04/A05 CORRECTED, A03 SETTLED; NATIVE NOT RUN (2026-11-18)

Branch `codex/kmc-known-issues-sprint6` (draft PR stacked on `codex/kmc-known-issues-sprint5`, PR #50), from the
accepted Sprint 5 checkpoint `772543e1`. Read the [Sprint 6 handoff](docs/KNOWN-ISSUES-SPRINT6-HANDOFF.md) and the
[current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **A01:** a same-target click after the dispatched command ended is a fresh request (a new generation and its own
  answer). A click while it runs still continues.
- **A02:** a typed end cause, or an exact native capability branch, decides whether a condition explains a terminal:
  Stop, replacement, boundaries, faults and native non-capability ends are no longer "cannot act". Terminal logging
  and warning delivery are contained.
- **A03:** settled from decoded assets. Fascinate is `FascinateEffectCombatBuff` (Dazed) from the Lady of Shallows'
  aura, read by the current reader. Serenity adds no condition. No product change; live state not observed.
- **A04:** automatic churn for a `CanNotAttack` rider established and refused (stateless, automatic only). The
  player's real-time wait is unchanged.
- **A05 (new):** only a typed `ApproachFailed` end, recorded at the exact movement boundary with the approach's own
  evidence, marks an automatic target unreachable.
- **Review of `2ae4cc8b` (`ce9b1383`):**
  - every command end records a typed cause (audit table in the handoff);
  - start and tick faults record before any diagnostic, and the terminal is always delivered;
  - the capability boundary's exact block is the durable cause;
  - native `Run` replacement scopes are token-exact and exception-safe (a transpiler and a `finally`);
  - the A01 counter counts only the same request after its command ended.
- **Review of `fa533e97` (`1d0054f0`):**
  - R18: a native end is a capability end only on the exact native branch that took it (turn-based cannot-act,
    running cannot-act, attack ban), recorded by capture-and-wrap transpilers on `TickCommandTurnBased`,
    `TickCommand` and `UnitAttack.ShouldBeInterrupted`; the terminal snapshot is diagnostic only;
  - R19: only the innermost open native-Run token on the ending command's container decides a replacement;
  - R20: the retired scheduler records fault state, the typed cause and the interrupt before any diagnostic; the
    terminal handler and charge cleanup are no-throw.
- **Review of `dffd3e72` (`0e1125fa`):**
  - R21 (review-discovered lifecycle defect): the native terminal facts live in the native invocation's own locals;
    no static owns a command;
  - R22: the retired scheduler's lease release is deferred, as designed: the lease stays only while the finished
    command holds the mount's native slot, and the next update after slot removal, relationship cleanup or disposal
    releases it. The earlier "always releases" wording is withdrawn.
- **Review of `95ae0b30` (`7898b1a4`):**
  - R23: the CanNotAttack term of each wrapped `ShouldBeInterrupted` call has its own scalar frame (opened and closed in
    a `finally` around native's one getter call), so nested and exceptional observations cannot exchange terms;
  - R24: a failed terminal observation faults the scheduler lease and records the scheduler's interrupt bookkeeping; it does not re-end the already-finished command, interrupt it again, or replace its existing terminal cause.
- **Checks:**
  - Fast PASS 13/0 (budget `known-issues-sprint6`).
  - Components 1399/0; stall-repair probe 273/0. The Sprint 5 build fails 19 Sprint 6 sections; the reviewed
    `0e1125fa` build fails 4 (R23 behaviourally).
  - Kingmaker assembly contracts 815/0.
  - Mutation campaign Q1–Q26: 26/26 caught (serial, isolated).
  - Product-build commit `7898b1a4`, DLL SHA-256 `7da6d2c006ff3d71b9d51e29db729a514c6beda826f4611768c03347581dbc64`, MVID `19fba84e-efe2-4a0f-a82c-da26f79e60a4`.
- **Sprint 5 note:** the `MountedRangedMovementTests.Lifetime` wording now describes a temporary applicability gate,
  not a dismount and reattachment. Ranged-movement behaviour is unchanged.
- **Native:** NOT RUN. Nothing was launched, staged or installed. Sprint 7 was not started.
- **Not authorized:** merge, release, tag, version bump, install, loader replacement, reviewer request or Sprint 7.

# KNOWN ISSUES REMEDIATION, SPRINT 5 — MOUNTED RANGED MOVEMENT: R01 NOT REPRODUCIBLE, R02 DOCUMENTED; NATIVE NOT RUN (2026-11-17)

Branch `codex/kmc-known-issues-sprint5` (draft PR stacked on `codex/kmc-known-issues-sprint3-closeout`, PR #49), from
the accepted closeout head `af5b2bc7`. Read the [Sprint 5 handoff](docs/KNOWN-ISSUES-SPRINT5-HANDOFF.md) and the
[current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **R01:** closed as not reproducible.
  - Under the qualified paired authority a mounted pair's mount never moves on its own initiative slot while carrying
    its rider: the candidate is suppressed, the only split is the dismount's, a combat mount forms only on the rider's
    turn, and a retained partner is ended.
  - A mount's own `native:` record holds only riderless or pre-mount travel, and stays excluded.
  - No separate-initiative authority was built (it would reintroduce the riderless-travel defect). No product change.
- **R02:** intentional adaptation documented: the exact rule (3.25 s, −4 / −2, per roll, turn-based only, steps and
  Charge excluded, no Run, no midpoint, no Mythic, native floor, log labels). README clarified (steps and Charge).
- **Checks:**
  - Fast PASS 8/0 (0.82 min) (budget `known-issues-sprint5`).
  - Components 1387/0; ranged movement contract 5/0; Kingmaker assembly contracts 815/0.
  - Mutations S1–S11, each caught.
  - Product build unchanged at `cdfbe509`, DLL SHA-256 `f584c1c6e0678a9447a6082552dda57c5fcc4a95e475430c20fb5a93210f5035`, MVID `6cb7b950-e97c-4c14-9d83-764b074a3439`.
- **Native:** NOT RUN. Nothing was launched, staged or installed. Sprint 6 was not started.
- **Not authorized:** merge, release, tag, version bump, install, loader replacement, reviewer request or Sprint 6.

# KNOWN ISSUES REMEDIATION, SPRINT 3 CLOSEOUT — M04 DESTINATION-MARKER OWNERSHIP: ENGINEERING COMPLETE; NATIVE NOT RUN (2026-11-17)

Branch `codex/kmc-known-issues-sprint3-closeout` (draft PR stacked on `codex/kmc-known-issues-sprint4`, PR #48), from
the accepted Sprint 4 head `14f1b474`. Read the [closeout](docs/KNOWN-ISSUES-SPRINT3-CLOSEOUT.md) and the
[current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **M04:** engineering investigation complete; all identified product marker defects repaired. The original incident
  is not attributable; native and manual verification remain.
- **New repairs (`c64c695f`, corrected by `cdfbe509` after the review of `b1a88b4e`):**
  - The mount's door approach no longer asks for a marker (a native door click shows none).
  - The native cannot-attack click approach a mounted rider was given (`ClickUnitHandler.OnClick`'s one `UnitMoveTo`)
    goes to the mount through the ground-order lifecycle. Before, it stayed on the rider with its marker visible,
    under later orders too.
  - Its authority is the one native call site: a transpiler replaces only that `Run`. The first version's frame-scoped
    flag is withdrawn: it authorised unrelated, nested, post-throw and other-pair rider moves.
  - The mount runs the original native command, never `CreatedByPlayer`, recognised by identity in the ground order.
    The first version's six-field copy is withdrawn: its native equivalence was never established, and it forced
    `CreatedByPlayer` true.
  - Placements are recorded at `AddPointer` itself. The first version's inference from a visible pointer after
    `OnMovementStarted` is withdrawn.
- **Audit:**
  - The native pointer contract is pinned.
  - All nineteen native creators of marker-capable commands are classified.
  - The complete product inventory has six play sites, none of which asks for a marker. The click-approach routing
    builds no command.
- **Observation:** `MountedMarkerOwnershipPolicy` classifies each pair's pointers. One observer line is written per
  anomaly transition, contained, and cleared at boundaries.
- **Checks:**
  - Fast PASS 13/0 (0.59 min) (budget `known-issues-sprint3-closeout`).
  - Components 1385/0; marker ownership contract 18/0 (reviewed `b1a88b4e` build 10/8, accepted Sprint 4 build 10/8).
  - Kingmaker assembly contracts 815/0.
  - Six closure and eleven review mutations, each caught.
  - Product-build commit `cdfbe509`, DLL SHA-256 `f584c1c6e0678a9447a6082552dda57c5fcc4a95e475430c20fb5a93210f5035`, MVID `6cb7b950-e97c-4c14-9d83-764b074a3439`.
- **Sprint 3 engineering is closed.** S01 and T04–T08 keep their dispositions. Sprint 5 was not started.
- **Native:** NOT RUN. Nothing was launched, staged or installed.
- **Not authorized:** merge, release, tag, version bump, install, loader replacement, reviewer request or Sprint 5.

# KNOWN ISSUES REMEDIATION, SPRINT 4 — REVIEW OF 813d00a1: R10 SCENE OWNERSHIP CORRECTED OFFLINE; NATIVE NOT RUN (2026-11-17)

Branch `codex/kmc-known-issues-sprint4` (draft PR #48, stacked on `codex/kmc-known-issues-sprint3` at `e5b92474`),
continued from the reviewed head `813d00a1`. Read the [handoff](docs/KNOWN-ISSUES-SPRINT4-HANDOFF.md), its R10 section
first, and the [current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **Accepted at `813d00a1`:** R4, R7 (when scene-owned), R8, R9, C04's observations and C01.
- **R10, C02 (`03685720`):** scene ownership was the global mode read after the operation, so a live background
  cutscene's operations in Default play were swallowed.
  - The commands' prefixes now take the original `CutscenePlayerData player`.
  - `NativeSceneOperationOwnership` decides at entry whether a live player has this exact command current on an
    unfinished started track.
  - For `TranslocateUnit`, it decides whether the action runs inside a cutscene's parameter scope.
  - The typed capture stores the decision, and the core consumes it.
  - Background move, rider-only teleport and standalone turn are now each held and handed off once.
  - Null, finished, replaced and unrelated players are not owned.
- **Checks:**
  - Fast PASS 10/0: components 1370/0, Validate-Source 151/0, scene placement 24/0 (reviewed build 21/3), Candlemere
    11/0, and five neighbours.
  - Kingmaker assembly contracts 815/0.
  - Three targeted mutations, each caught.
  - Product-build commit `03685720`, DLL SHA-256 `7ce8f88a…01efd59c8`, MVID `efdc12b6-…`.
- **Remaining limit:** an action run by a non-cutscene handler inside a cutscene's open scope counts as the
  cutscene's.
- **Native:** NOT RUN. Nothing was launched, staged or installed.
- **Unchanged:** S01, M04 and T04–T08; accepted Sprint 3 behaviour; C01's guards.
- **Not authorized:** merge, release, tag, version bump, install, loader replacement, reviewer request or Sprint 5.

# KNOWN ISSUES REMEDIATION, SPRINT 4 — REVIEW OF e1c0c7ad: R7, R8, R9 CORRECTED OFFLINE; NATIVE NOT RUN (2026-11-17)

Branch `codex/kmc-known-issues-sprint4` (draft PR #48, stacked on `codex/kmc-known-issues-sprint3` at `e5b92474`),
continued from the reviewed head `e1c0c7ad`. Read the [handoff](docs/KNOWN-ISSUES-SPRINT4-HANDOFF.md), its R7–R9
section first, and the [current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **Accepted at `e1c0c7ad`:**
  - R4: owed versus spent, the no-receiver retry and the loading gate;
  - R5's supersession while a placement is pending;
  - R6;
  - C04's observations;
  - C01.
- **R7, C02 (`ed83339c`):** an exact rider-only turn with nothing pending was discarded. It is now held at the rider's
  position with the authored orientation and handed off once. In combat: one refusal and one return to the saddle.
- **R8, C02:** the installed `CommandTeleportParty.OnRun` writes `Position` and `Orientation` to every unit of
  `Player.GetCharactersList(m_UnitsList)`, unconditionally.
  - Its prefix now records whether the exact rider and mount are in that set.
  - A proven write of both is whole-pair even when one actor was already at its authored transform.
  - Single-unit operations are unchanged.
- **R9:** the C02 attribution and the C04 zone pass now run through Domain loops. Their success logging cannot
  truncate the remaining pairs or zones.
- **Records:** `DeliveredCount` counts notice deliveries with at least one successful receiver. R5 is complete only
  with R7 and R8.
- **Checks:**
  - Fast PASS 10/0: components 1367/0, Validate-Source 151/0, scene placement 19/0 (reviewed build 12/7), Candlemere
    11/0 (reviewed build 9/2), and five neighbours.
  - Kingmaker assembly contracts 815/0.
  - Four targeted mutations, each caught.
  - Product-build commit `ed83339c`, DLL SHA-256 `e3448787…a390c95bc5`, MVID `c94292d4-…`.
- **Native:** NOT RUN. Nothing was launched, staged or installed.
- **Unchanged:** S01, M04 and T04–T08; accepted Sprint 3 behaviour; C01's guards.
- **Not authorized:** merge, release, tag, version bump, install, loader replacement, reviewer request or Sprint 5.

# KNOWN ISSUES REMEDIATION, SPRINT 4 — REVIEW OF 263ac3ea: R4, R5, R6 CORRECTED OFFLINE; NATIVE NOT RUN (2026-11-17)

Branch `codex/kmc-known-issues-sprint4` (draft PR #48, stacked on `codex/kmc-known-issues-sprint3` at `e5b92474`),
continued from the reviewed head `263ac3ea`. Read the [handoff](docs/KNOWN-ISSUES-SPRINT4-HANDOFF.md), its R4–R6
section first, and the [current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **Accepted at `263ac3ea`:** C04's mounting-instance observations, C02's different-endpoint supersession and
  whole-pair clear, C03's deduplication and native warning interface, and C01's unsupported disposition.
- **R4, C03 (`e62cad39`):** the notice was spent before any receiver existed.
  - Native `EventBus.RaiseEvent` returns nothing and invokes the action once per subscribed receiver.
  - The warning UI subscribes only on `OnAreaDidLoad`, in the last loading step.
  - The notice is now never attempted during a load, and spent only once a receiver was reached.
  - `DeliveredCount` counts notice deliveries with at least one successful receiver.
- **R5, C02 (`e62cad39`):** the installed `TranslocateUnit` (copy rotation) and `CommandTeleportParty` write
  `Orientation` without any position comparison.
  - The capture and classification now see turns, and a same-endpoint placement's final orientation stands.
  - A rider-only turn alone started nothing (swallowed; corrected by R7 of the review of `e1c0c7ad`).
- **R6 (`e62cad39`):** C04 and C02 hooks have separate bounded fault reports.
- **Checks:**
  - Fast PASS 10/0 under budget `known-issues-sprint4`: components 1362/0, Validate-Source 151/0, scene placement
    contracts 14/0 (reviewed build 8/6), Candlemere 9/0, and five neighbours.
  - Kingmaker assembly contracts 815/0.
  - Three targeted mutations, each caught.
  - Product-build commit `e62cad39`, DLL SHA-256 `c1bec351…1dfa4728`, MVID `9b5abe93-…`.
- **Native:** NOT RUN. Nothing was launched, staged or installed.
- **Unchanged:** S01, M04 and T04–T08 keep their dispositions; accepted Sprint 3 behaviour and C01's guards are
  untouched.
- **Not authorized:** merge, release, tag, version bump, install, loader replacement, reviewer request or Sprint 5.

# KNOWN ISSUES REMEDIATION, SPRINT 4 — REVIEW REPAIR OF b30c24f8: R1, R2, R3 CORRECTED OFFLINE; C01 STILL UNSUPPORTED; NATIVE NOT RUN (2026-11-17)

Branch `codex/kmc-known-issues-sprint4` (draft PR #48, stacked on `codex/kmc-known-issues-sprint3` at `e5b92474`),
continued from the reviewed head `b30c24f8`. Read the [handoff](docs/KNOWN-ISSUES-SPRINT4-HANDOFF.md), its review
section first, and the [current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **R1, C04 (`60ba91ae`):** zone observations were keyed by the rider and outlived a normal dismount, whose cleanup
  clears the references the adapter read first. A remount at the place last checked kept the stale membership. They
  now belong to the mounting instance (`MountedScriptZoneObservations`, the coordinator's `MountedPair`).
- **R2, C02 (`3cbdf077`):** the first of two placements before the poll won. `MountedScenePlacementHold` now keeps the
  scene's latest placement (endpoint and orientation), clears a rider-only one on a whole-pair placement, and applies
  the unchanged 3 m rule to unattributed writes since the hold, at sample and poll.
- **R3, C03 (`fb7f048d`, `b80534f9`):** the notice went to a Report nothing displays. `MountedCombatHoldNotifier` now
  delivers it through the native warning notification. Executed through the installed native `EventBus` to a
  subscribed sink: once per custody and encounter, and contained on failure.
- **C01:** still explicitly unsupported. The wording is narrowed: the staging lifecycle cannot take an actively
  participating pair out of combat with its restoration intent under its present contract, and other designs are not
  excluded.
- **Checks:** Fast PASS 10/0 under budget `known-issues-sprint4` (components 1356/0, Validate-Source 151/0, both
  Sprint 4 contract scripts 9/0 and the five neighbours). Kingmaker assembly contracts 815/0. Six targeted mutations
  each caught. Product-build commit `b80534f9`, DLL SHA-256 `70bbe6f7…a15099`, MVID `fc4bb6b3-…`.
- **Native:** NOT RUN. Nothing was launched, staged or installed.
- **Unchanged:** S01, M04 and T04–T08 keep their dispositions; accepted Sprint 3 behaviour is untouched.
- **Not authorized:** merge, release, tag, version bump, install, loader replacement, reviewer request or Sprint 5.

# KNOWN ISSUES REMEDIATION, SPRINT 4 — SCENE CONTINUITY: C04, C02 IMPLEMENTED OFFLINE; C01 UNSUPPORTED WITH ITS BLOCKER; C03 LIMITS DOCUMENTED; NATIVE NOT RUN (2026-11-17)

Branch `codex/kmc-known-issues-sprint4` (draft PR stacked on `codex/kmc-known-issues-sprint3`, PR #47, open), created
from the accepted Sprint 3 head `e5b92474`. Read the [handoff](docs/KNOWN-ISSUES-SPRINT4-HANDOFF.md) and the
[current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **Sprint 3 accepted at `e5b92474`:** a review checkpoint of offline work. Native is not run. M04's original report,
  S01 and T04–T08 keep their dispositions.
- **C04 (`ef264ff3`), implemented and verified offline:** the crossing's Conditional reads the rider's script-zone
  membership, which native updates only for units with native motion. A seated rider's membership is now rechecked
  with native `ScriptZone.CheckUnit` (postfix of `ScriptZoneController.Tick`). The owner's `output_log(9).txt` is not
  on this machine and was not read.
- **C01, explicitly unsupported:** in combat the only lifecycle that keeps restoration intent refuses behind the
  settled-participation guard. The scene's command still waits for its own timeout; the rider then returns to the
  saddle once.
- **C02 (`eabbd8c8`), implemented and verified offline:** `TranslocateUnit`, a timed-out `CommandMoveUnit` and
  `CommandTeleportParty` attribute a rider-only write to the scene, so out of combat 0.5, 2 and 3 m placements keep
  their endpoint. The 3 m rule for unattributed writes is unchanged.
- **C03 (`9a371910`), intentional limit documented:** limits unchanged. Separate repair: the combat-hold notice is
  now once per custody and encounter, and reaches the player.
- **Checks:** Fast PASS 10/0 under budget `known-issues-sprint4` (components 1349/0, Validate-Source 151/0, seven
  focused scripts). Kingmaker assembly contracts 815/0. Product DLL SHA-256 `3ef14c3a…0558968`, MVID `495b82b0-…`.
- **Native:** NOT RUN. Nothing was launched, staged or installed.
- **Not authorized:** merge, release, tag, version bump, install, loader replacement, reviewer request or Sprint 5.

# KNOWN ISSUES REMEDIATION, SPRINT 3 — OWNER REVIEW OF 119088ed: ARRIVAL OVERRIDE OWNERSHIP CORRECTED OFFLINE; NATIVE NOT RUN (2026-11-16)

Branch `codex/kmc-known-issues-sprint3` (draft PR #47), continued from the reviewed head `119088ed`, still on the
Sprint 2 head `1dffc3e0` and still targeting `codex/kmc-known-issues-sprint2` (draft PR #46, open). Read the
[handoff](docs/KNOWN-ISSUES-SPRINT3-HANDOFF.md), its last section first, and the
[current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **Accepted at `119088ed` (source review):** the registry, admission-discard and load-session correction.
  Unchanged.
- **The finding, corrected (`7a657838`, `29f987b8`, `f6e86858`):** the arrival's override-only exception took any
  installed mount override for the pair's own retained agent. A foreign agent (on the captured view, or on a
  replacement view while the captured agent was still held) turned a departing Fail into Defer, so another eligible
  pair restored, and gave a carried pair the cleanup placement.
  - Now two distinct facts are required. First, the mount's current view and override must be the captured view and
    agent of a retirement still owed by the pair's exact earlier owner (identity, generation, rider, mount). That is
    asked of that owner's own stick-movement owner (`RetainsCapturedAgent`; the residue keeps its binding generation).
    Second, that override must be the only refusal.
  - `OwnsMountOverride` (the invariant's live-drive question) is unchanged and still owns no residue.
- **Owned and foreign cases:**
  - The owned agent on its captured view defers, keeps its cleanup custody, and imports with its identity and
    generation afterwards.
  - Foreign B on the captured view, or on V2, keeps the departing Fail. With an eligible neighbour, the all-pair
    failure stands and neither pair is attached.
  - A carried pair with B keeps its ordinary Retain without the cleanup placement.
- **Checks:** Fast PASS 11/0 (components 1338/0, Validate-Source 151/0, continuous drive 59, physical mover pace 27,
  post-load view readiness 26, persistence 223, world boundary 8, paired activation, world ownership 29, command
  slot 24). Kingmaker assembly contracts 815/0.
  - The reviewed head fails 2 of the 59 continuous-drive checks. With its own compiled parts, its classification
    defers both foreign cases and grants the carried placement on B.
  - 11 targeted mutations removing parts of the ownership distinction, run in a separate worktree, each fail.
- **Executed vs modelled:**
  - Executed: the real world service, a registered owner, and the production ownership question.
  - Scripted: the native interrupt and end, and the views and agents.
  - Modelled and pinned from IL: the arrival's all-pair preflight and attachment.
- **Wording corrected:** an installed override does not prove ownership, and an ownership import is not a full
  restoration.
- **Open:** native acceptance of M01–M03 and M05; M04; T04–T08 unchanged.
- **Native:** NOT RUN. Nothing was launched, staged or installed.
- **Next:** Sprint 4, ordered C04 (Candlemere's "wade through" failure), C01, C02, C03. Not started.
- **Not authorized:** merge, release, tag, install, loader replacement, reviewer request or Sprint 4.

# KNOWN ISSUES REMEDIATION, SPRINT 3 — OWNER REVIEW OF fe22563a: WORLD BOUNDARIES AFTER THE GUARD CORRECTED OFFLINE; NATIVE NOT RUN (2026-11-16)

Branch `codex/kmc-known-issues-sprint3` (draft PR #47), continued from the reviewed head `fe22563a`, still on the
Sprint 2 head `1dffc3e0` and still targeting `codex/kmc-known-issues-sprint2` (draft PR #46, open). Read the
[handoff](docs/KNOWN-ISSUES-SPRINT3-HANDOFF.md), its last section first, and the
[current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **Accepted by the owner at `fe22563a`:** the lifecycle correction (retained stick cleanup in `Dismount`'s result,
  strict disable/shutdown/guard removal, recovery before the update gate, the pending runtime-error stop, owner
  retention, bounded retries). R2 stays accepted. Stationary rider actions stay deliberately preserved.
- **The remaining P2, corrected (`7fa9f74e`, `ee8cca11`; tests `56cae55f`, `1ad306ce`):** the world-boundary guard passed, but the
  admission discard right after it refused the pair's retained owner. Area suspension latched a failed transfer and
  load housekeeping threw.
  - The registry tells detached stick cleanup apart from what holds a world. Owners declare a second predicate: their
    obligations without the stick cleanup the boundary keeps with its exact references.
  - The admission discard accepts an owner that owes only that cleanup. The owner stays registered, holding its
    actors and identity, and the pair stays dismounted.
  - The arrival defers a pair still held this way (departing or carried), with its owner identity and arrival
    placement. Only Restore, Defer, or a refusal by its own retained agent defer it (ownership fact added at the
    review of `119088ed`); any other refusal keeps the
    all-pair failure, and the capital rule still retires.
  - The in-area retry restores it once the owner retires, with the same identity, generation, session and campaign.
    Until then the true reason is given.
  - A load sets such owners aside from the old session. The new world imports its pairs (same characters, same
    identities) under its own session. The old cleanup touches only old objects and retires its owner when done.
- **Unchanged:** disable, shutdown and guard removal are strict on every boundary; retries are bounded; voluntary
  dismount results stay strict (their wording is a non-blocking refinement left as it is).
- **Checks:** Fast PASS 11/0 (components 1337/0, Validate-Source 151/0, continuous drive 58, physical mover pace 27,
  post-load view readiness 26, persistence 223, world boundary 8, paired activation, world ownership 29, command
  slot 24). Kingmaker assembly contracts 815/0.
  - The reviewed head `fe22563a` fails 5 of the 58 continuous-drive checks. On the real world service with a
    registered owner, the admission discard after the guard refuses for the area, the load and the persistent case.
  - 37 mutations of the correction, run in a separate worktree, each fail the suite (one only after the IL pin of `1ad306ce`).
- **What ran, what was modelled:**
  - Ran: the real `MountedWorldService` offline, with its real registry and boundaries, the production import seam
    and the actual retained-obligation predicate.
  - Modelled and pinned from IL: the persistence service's area, arrival, retry, event and load sequence.
- **Review:** one independent read. No blocker; the major point (a held pair overrode unrelated refusals) and the
  minor ones were corrected.
- **Open:** native acceptance of M01–M03 and M05; M04; T04–T08 unchanged.
- **Native:** NOT RUN. Nothing was launched, staged or installed. No gamepad session has ever been run in this
  project.
- **Not authorized:** merge, release, tag, install, loader replacement, reviewer request or Sprint 4.

# KNOWN ISSUES REMEDIATION, SPRINT 3 — OWNER REVIEW OF 25cbdbe2: R1 LIFECYCLE CORRECTED OFFLINE, R2 ACCEPTED; NATIVE NOT RUN (2026-11-16)

Branch `codex/kmc-known-issues-sprint3` (draft PR #47), continued from the reviewed head `25cbdbe2`, still on the
Sprint 2 head `1dffc3e0` and still targeting `codex/kmc-known-issues-sprint2` (draft PR #46, open). Read the
[handoff](docs/KNOWN-ISSUES-SPRINT3-HANDOFF.md), its last section first, and the
[current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **R2: accepted** by the owner at `25cbdbe2`. Unchanged.
- **R1, the remaining finding, corrected (`f4369506`, `899fe393`):** the stick-movement owner kept a failed
  cleanup, but the lifecycle around it could report the cleanup complete and stop the only path that retried it.
  - `Dismount` now reports retained stick-movement cleanup in its result. The disable, the runtime-error cleanup,
    shutdown, Harmony guard removal, owner settlement and boundary reuse all read it and wait.
  - The root retries retained cleanup before its enabled gate, so recovery does not depend on the ordinary pair
    update. A runtime-error stop held back by this cleanup alone is taken again once it is established.
  - A readiness refusal (the charge barrier) still retries retained cleanup. No pre-gate that runs before the
    cleanup reads the obligation.
  - A record past the automatic limit still leaves once the facts establish its retirement. Nothing latches.
- **Retry rule (wording corrected):** three automatic attempts per failing retirement, counting the first.
  Settlements, the root's retry, new bindings and every dismount that can repeat per frame stay within that limit.
  Explicit releases (disable, shutdown, guard removal, a boundary, a voluntary dismount) retry deliberately.
- **For the owner to confirm:** area suspension, load and event suspension are **not** failed by a stick-only
  obligation (`GuardWorldBoundary`). Failing them would latch a failed area transfer or throw after the old world
  is unloaded. The reviewed head passed them too. Making them strict is three call sites.
- **Deliberately preserved (owner decision):** a stationary rider order runs on while the stick moves the mount.
  The native Move/Standard pairing is not mirrored onto the rider. Not an open question.
- **Unchanged:** the earlier R1 and R2 corrections (`e98eac31`), the M05 routing repair, follower acceleration, M01,
  M03, the two marker corrections, the bounded fault report, and C04 (first in Sprint 4; order C04, C01, C02, C03).
  M04's original report stays unresolved.
- **Checks:** Fast PASS 11/0 (components 1332/0, Validate-Source 151/0, continuous drive 52, physical mover pace 27,
  post-load view readiness 26, persistence contracts 223, world boundary, paired activation, world ownership,
  command slot 24). Kingmaker assembly contracts 815/0.
  - The reviewed head `25cbdbe2` fails 8 of the 52 continuous-drive checks. Its real `Dismount` returns a complete
    result with one obligation retained, for the disable and for the runtime-error cleanup.
  - Two failed Fast runs are kept. One caught a real conflict with an existing post-load contract (fixed in
    `899fe393` without touching that contract). The other is the ledgered T04, unchanged.
  - 35 mutations of the correction, run in a separate worktree, each fail the suite.
- **What ran and what was read:** the real `GameMountedRelationshipService` ran offline, unmounted, with its
  stick-movement owner on a scripted host: `Dismount`, `ValidateActivePair`, both guards, `Shutdown`, boundary
  recycling. The real ownership registry ran in the component tests. The composition root and the lifecycle
  subscriber cannot be constructed offline: their sequence is modelled and their IL is pinned.
- **Review:** one independent read. No blocker; two major points corrected (a per-frame dismount that would have
  retried deliberately; world boundaries latching a session failure), two minor ones applied.
- **Open:** native acceptance of M01–M03 and M05; M04; T04–T08 unchanged.
- **Native:** NOT RUN. Nothing was launched, staged or installed. No gamepad session has ever been run in this
  project.
- **Not authorized:** merge, release, tag, install, loader replacement, reviewer request or Sprint 4.

# KNOWN ISSUES REMEDIATION, SPRINT 3 — OWNER REVIEW OF 5e27c9bd: R1 AND R2 CORRECTED OFFLINE; NATIVE NOT RUN (2026-11-16)

Branch `codex/kmc-known-issues-sprint3` (draft PR #47), continued from the reviewed head `5e27c9bd`, still on the
Sprint 2 head `1dffc3e0` and still targeting `codex/kmc-known-issues-sprint2` (draft PR #46, open). Read the
[handoff](docs/KNOWN-ISSUES-SPRINT3-HANDOFF.md), its review section first, and the
[current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **R1, corrected (`e98eac31`):** retiring the pair's owned stick movement no longer clears a foreign override.
  - Native ends a continuous command by clearing the override of its executor's *current* view. The reviewed
    release could clear an unrelated override on a replaced mount view, and a command abandoned after its agent
    was replaced later cleared the foreign override.
  - Now a guard inside that native method lets a pair-bound command clear only the agent it was bound with, on the
    view it was bound on. The command and its captured agent are retired separately.
  - The record is kept, with its exact command, view and agent, until the retirement is established, and
    retried. A terminal command alone is not taken as proof that its override is gone.
- **R2, corrected (`e98eac31`):** a rider order admitted through native queue promotion now ends the stick
  movement, exactly once. Admission is observed after the internal `Run` that the public `Run` and promotion both
  reach. Enqueueing alone, a refused promotion, a Free order and another unit's order change nothing.
- **Kept on purpose:** a stationary rider Standard order runs on while the stick drives the mount, as beside a
  routed ground order. The native slot rules were read and pinned first; the test model, not the product, had
  been wrong.
- **Unchanged:** the M05 routing repair, follower acceleration, M01, M03, the two marker corrections, the bounded
  fault report, and C04 (first in Sprint 4; order C04, C01, C02, C03). M04's original report stays unresolved.
- **Checks:** Fast PASS 9/0 (components 1326/0, Validate-Source 151/0, continuous drive 43, physical mover pace 27,
  post-load view readiness 26, persistence contracts 223, world boundary 8, paired activation). Kingmaker assembly
  contracts 815/0.
  - The reviewed head `5e27c9bd` fails 12 of the 43 continuous-drive checks. Its compiled owner fails both required
    reproductions: the release clears the unrelated override, and the abandoned command later clears the foreign
    one.
  - 27 mutations of the corrections, run in a separate worktree, each fail the suite.
- **What ran and what was read:** the compiled owner ran both reproductions and the retry cases on a scripted host;
  the compiled guard ran with its command table; native queue promotion ran on a genuine `UnitCommands` container;
  the native interrupt and slot rules were read from IL. The guarded native write and the adapter's answers that
  need a live pair were not executed.
- **Review:** one independent read of the corrections. No blocker; its hardening points (re-entrancy, a record
  superseded while bound, forgetting finished commands) were applied.
- **Open:** native acceptance of M01–M03 and M05; M04; T04–T08 unchanged.
- **Native:** NOT RUN. Nothing was launched, staged or installed. No gamepad session has ever been run in this
  project.
- **Not authorized:** merge, release, tag, install, loader replacement, reviewer request or Sprint 4.

# KNOWN ISSUES REMEDIATION, SPRINT 3 CONTINUATION — DIRECT GAMEPAD CONTROL OF A MOUNTED PAIR REPAIRED OFFLINE; NATIVE NOT RUN (2026-11-16)

Branch `codex/kmc-known-issues-sprint3` (draft PR #47), continued from the reviewed head `1223eb2f`, still on the
Sprint 2 head `1dffc3e0` and still targeting `codex/kmc-known-issues-sprint2` (draft PR #46, open). Read the
[handoff](docs/KNOWN-ISSUES-SPRINT3-HANDOFF.md), continuation section first, and the
[current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **Owner decision:** direct gamepad control of a mounted pair is in scope. M05 stays its own item.
- **M05: implemented and verified offline (`99b632f2`).**
  - The defect, by source: stick input for a mounted rider was refused by native `Run`, left the mount an
    override nothing owned, dismounted the pair and blocked remounting.
  - The correction: the stick drives the pair's mount, on which native initialises, runs, looks up, accelerates
    and ends its command. The mount's continuous agent is admitted by the mounted invariant only as the override
    of that exact command, for that pair generation, while it runs in the mount's Move slot.
  - Anything else is retired or still rejected: a command `Run` did not admit, combat, a new rider order,
    dismount and disposal each end the owned movement; a foreign or stale override is still a fault.
  - Also corrected, same root: gamepad ground orders now reach a mounted current unit that is not being driven.
- **M02: implemented and verified offline, in two parts** (a following pair, Sprint 3; a directly driven pair,
  through M05). M01, M03 and M04 are unchanged; M04's original report stays unresolved.
- **Fault report (`b65977d8`):** a logger that throws can no longer stop a hook from returning its native
  fallback.
- **C04 recorded (`8e4e3a69`):** the Candlemere crossing while mounted, open investigation, first in Sprint 4.
  Sprint 4's order is C04, C01, C02, C03. The owner's `output_log(9).txt` is not on this machine.
- **Checks:** Fast PASS 9/0 (components 1313/0, Validate-Source 151/0, continuous drive 32, physical mover
  pace 27, post-load view readiness 26, persistence contracts 223, world boundary 8, paired activation).
  Kingmaker assembly contracts 814/0.
  - At the reviewed head `1223eb2f`: components 1290/0; that build fails 20 of the new script's product
    checks, the throwing-logger one with the logger's own exception.
  - 30 mutations of the new production code, run in a separate worktree, each fail the suite.
- **What ran and what was read:** native `UnitCommands.Run`'s refusal was executed offline on genuine engine
  objects. The production transpilers, hooks, ownership code and fault report were executed. The rest of the native
  chain and the game adapter were read from IL. The component tests drive production code through a model of the
  native chain.
- **Review:** one independent read. It found a drive that would have lingered into turn-based combat and four
  smaller gaps; all were corrected, and the tests now execute the production ownership code instead of a copy.
- **Open:** native acceptance of M01–M03 and M05; M04; T04–T08 unchanged.
- **Native:** NOT RUN. Nothing was launched, staged or installed. No gamepad session has ever been run in this
  project.
- **Not authorized:** merge, release, tag, install, loader replacement, reviewer request or Sprint 4.

# KNOWN ISSUES REMEDIATION, SPRINT 3 — MOUNTED PACE REPAIRED OFFLINE; MARKER REPORT UNRESOLVED; NATIVE NOT RUN (2026-11-16)

Branch `codex/kmc-known-issues-sprint3` (draft PR #47), created from the reviewed Sprint 2 head `1dffc3e0` and targeting
`codex/kmc-known-issues-sprint2` (draft PR #46, still open). Read the
[handoff](docs/KNOWN-ISSUES-SPRINT3-HANDOFF.md) and the [current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **Scope:** M01–M04 of the owner's Known Issues Remediation Epic. Gameplay code changed: three native pace reads
  are answered with a mounted pair's mount, one native marker placement is skipped for a carried rider, and one
  internal move lost its marker request. A build of this branch is a new binary. No save format changed.
- **M01, entrance and exit orders: implemented and verified offline.** The mount's carried entrance command now
  gets the same native `Accelerate()` offer its selected rider's order gets. The carrier is issued as before.
- **M02, gamepad: implemented and verified offline for a following pair.** The native follower pass now reaches
  the mount that executes a following rider's order.
- **M05 (new at this head): the stick-driven mounted pair.** By source, stick input for a mounted rider moves
  nothing and dismounts the pair: native `Run` refuses the continuous command the mod redirected. Never observed;
  not repaired at this head. Repaired offline by the continuation above.
- **M03, group pace: implemented and verified offline.** The native group speed limit reads each pair's mount
  instead of its rider. The native minimum, the 30 ft floor and the selection are untouched, so a mover slower than
  30 ft is still bounded by its own speed while the party walks at the floor.
- **M04, the marker report: investigation complete, issue unresolved.**
  - The report's original log is not available and no cause is established.
  - Two adjacent defects were found in the installed marker contract and repaired: a second, rider-keyed marker
    during a carried entrance approach, and a marker under the rider for the scene regroup walk.
  - Neither is shown to be what the owner saw. Needed: when the marker appears, or a log of the native pointer
    table at that moment.
- **Checks:** Fast PASS 7/0 (components 1290/0, Validate-Source 151/0, physical mover pace 27, post-load view
  readiness 26, persistence contracts 223, world boundary 8). Kingmaker assembly contracts 814/0.
  - At the reviewed base `1dffc3e0`: components 1257/0; the base build fails 16 of the 27 pace contract checks.
  - Fourteen mutations of the new decisions and wiring, run in a separate worktree, each fail the suite.
- **Review:** one independent read of the diff. No production defect; its points on test strength, a missing
  generation check and a retained reference were corrected or recorded (the handoff lists each).
- **Open:** M04, M05; T04–T08 unchanged (none blocked a Sprint 3 check).
- **Native:** NOT RUN. Nothing was launched, staged or installed. No fixture exists on this machine.
- **Not authorized:** merge, release, tag, install, loader replacement, reviewer request or Sprint 4.

# KNOWN ISSUES REMEDIATION, SPRINT 2 — POST-LOAD DISMOUNT REPAIRED OFFLINE; SAVING REPORT UNRESOLVED; NATIVE NOT RUN (2026-11-16)

Branch `codex/kmc-known-issues-sprint2` (draft PR #46), created from the reviewed Sprint 1 head `b62c59a8` and
targeting `codex/kmc-known-issues-sprint1` (draft PR #45, still open). Read the
[handoff](docs/KNOWN-ISSUES-SPRINT2-HANDOFF.md) and the [current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **Owner review of head `f71fabe7` (2026-11-16), both findings corrected:**
  - **R1:** a pair deferred at its arrival placement lost that placement in the after-entry autosave, so a valid
    pair more than 6 m apart restored if the player continued and was dropped if the player loaded. The placement
    now travels with the row through the save and its load. Ordinary retained intent, a relocated pair and every
    existing record keep the 6 m rule.
  - **R1 format:** the `kmc-retained-intent` text has a version 2, written only for such a pair. Every other save
    writes the same bytes as before. A build from 0.2.3 to 0.2.11 refuses a version 2 text and loads its pairs
    dismounted.
  - **R2:** the S01 record no longer says that no save ran or that stranded save ownership was ruled out.
- **Scope:** S01 and S02 of the owner's Known Issues Remediation Epic. Gameplay code changed for S02 (area arrival
  restoration); S01 adds log lines only. A build of this branch is a new binary.
- **S02, premature dismount after a load: implemented and verified offline.**
  - Recorded once, on a world-map arrival: the pair was attached inside the native load while its views were
    still inactive, and the first invariant check after the loader went idle dismounted it.
  - World-map mode puts every unit to sleep, a sleeping unit's view is inactive, and no game mode ticks during a
    load (read from the installed assembly's IL). That sleeping was the reason in the recorded session is an
    inference.
  - Now restoration reads the exact current views first and attaches only if the mounted invariant would keep the
    pair. Otherwise the pair waits in the existing retained-intent custody and attaches once after ordinary play
    has settled, bounded by the existing ten-second patience.
  - A fight that starts before that remount cancels it (existing world-map rule); the pair fights dismounted.
  - The mounted invariant is unchanged. Inactive views in settled play still dismount a mounted pair.
  - An explicit player dismount now ends that pair's retained intent at once.
- **S01, saving report: investigation complete, issue unresolved.**
  - 0.2.3 session: saving was refused by the area-restore failure latch the door set. 0.2.4 already stopped that
    door from setting it.
  - 0.2.4 session: the log holds no save line, only refused loads. That does not show that no save was attempted
    or ran (requests, refusals, queued and waiting saves were silent at that version). No cause is established.
  - Not established and not ruled out: stranded save ownership, a queued save that never began, a save stuck
    before the native header. A later logged save attempt would distinguish them; none is on record.
  - Needed from the owner: which save action was used, and whether the campaign runs in the native one-save mode.
    The Last Azlanti preserver mod is active in both sessions; it matters only if the campaign is in that mode
    and the action was a manual save or a quicksave (native then refuses those, not an autosave).
  - Added, observation only: a line when the mod's restoration state starts or stops refusing saving, the native
    outcome of each save request, and a line when a save operation begins. Not a fix.
- **Checks:** Fast PASS 6/0 (components 1257/0, Validate-Source 151/0, persistence contracts 223, world boundary 8,
  post-load view readiness 26).
  - At the reviewed head `f71fabe7`: components 1250/0, post-load view readiness 20/0.
  - Before and after for R1: the `f71fabe7` build fails 6 of the 26 contract checks; with the reviewed row
    conversion put back, 4 of the 7 new tests fail.
  - Before and after for S02 itself: with the prior decision behaviour 11 of the 14 original S02 tests fail; the
    base build failed 9 of the then 20 contract checks.
- **Review:** two independent reads, one per iteration. Neither found a crash or latch defect. The first led to six
  corrections; the second to the placement naming its area and to one copy method for carried rows (the handoff
  lists every point).
- **Persistence effect:** the after-entry autosave of a world-map arrival now records the pair as retained intent,
  with its arrival placement (record version 2), and loading it restores the pair in ordinary play.
- **New open items:** T07 and T08, two more chunk7 harnesses that do not compile (failing before this sprint).
  T04–T06 unchanged.
- **Native:** NOT RUN. Nothing was launched, staged or installed. S02 is not native-verified.
- **Not authorized:** merge, release, tag, install, loader replacement, reviewer request or Sprint 3.

# KNOWN ISSUES REMEDIATION, SPRINT 1 — VALIDATION TOOLS REPAIRED OFFLINE; NATIVE NOT RUN (2026-11-15)

Branch `codex/kmc-known-issues-sprint1` (draft PR #45) from main `7a5cd2c3` (0.2.11). Read the
[handoff](docs/KNOWN-ISSUES-SPRINT1-HANDOFF.md) and the new [current issue ledger](docs/CURRENT-KNOWN-ISSUES.md).

- **Scope:** T01–T03 of the owner's Known Issues Remediation Epic, and the ledger. Validation tooling only. No
  gameplay code changed; T02 changes diagnostic evidence code, so a build of this branch is a new binary.
- **T01, charge capacity probe:** `Test-ChargeOwnershipContracts.ps1` now states the six-pair contract in an
  isolated exercise on the compiled product. 71 checks run where 29 did.
  - The script still exits 1. Behind the old assertion it calls charge members whose shape changed on 2026-11-03
    (ledger **T04**). That failure is preserved and not repaired here.
- **T02, repeated-world evidence:** the reader selects a reviewed subscriber contract by evidence contract and
  producer identity. Historical evidence keeps its 13-interface contract; current evidence is
  `chunk7-repeated-worlds-v3` declaring `kmc-global-subscribers-r2`. Anything else is refused as unsupported.
  - The producer's own check had the same stale literals and is corrected with it.
  - Reader repaired and verified offline. No native repeated-world qualification.
- **T03, UMM:** loader identity (one selected reviewed profile, exact) and API compatibility (the reference
  itself) are separate results. Profiles: `planning/UMM-LOADER-PROFILES.json`.
  - Kingmaker assembly contracts: 810 pass, 0 fail on this machine's genuine 0.33.0 (801 pass, 3 fail before).
  - The declared minimum stays 0.28.2 and is unassessed: no genuine 0.28.2 binary is available.
- **Checks:** Fast PASS 9/0 (components 1234/0, Validate-Source 151/0, six focused scripts). Three mutations caught.
- **Review:** one independent read. No defect in T01 or the T02 producer; five in the T02 reader and T03, all
  corrected with a check each (the handoff lists them).
- **Owner review of `fdd93249`:** two T03 findings, corrected in `e52a59f0`. The umbrella now hands its configuration
  to the assembly checker, and the loader matrix reports an inspection without a result as an error instead of
  blank cells. Fast PASS 11/0 on that head.
- **New open items:** T04, and two stale neighbour scripts that fail identically on main (T05, T06).
- **Native:** NOT RUN. Nothing was launched, staged or installed.
- **Not authorized:** merge, release, tag, install, reviewer request or Sprint 2.

# RELEASE 0.2.11 (OWNER ORDER, 2026-11-15)

The owner ordered PR #43, the mounted attack stall repair, merged and released. Merge `22945394`, tree identical to the
reviewed `3cf24379`. Notes: [docs/RELEASE-NOTES-0.2.11.md](docs/RELEASE-NOTES-0.2.11.md).

- **Version:** 0.2.11, changed in `version.json`, `Info.json` and `BuildIdentity.cs`. The assembly version stays 0.1.0.0.
  UMM's `ParseVersion` compares integer parts, so 0.2.11 reads newer than 0.2.10.
- **Package:** `KingmakerMountedCombat-0.2.11-release-diagnostic.zip`, built from the release branch. Its identity is
  recorded on the GitHub release.
- **Behaviour note:** a turn-based attack order that the game ends before it starts is now dropped once with a message.
  0.2.10 happened to retry it until it went through.
- **Not run in the game before release.** Rows S1–S9 of the stall repair handoff remain NOT RUN, and the Serenity or
  Fascinate trigger is unidentified. This machine has no KMC fixture or fixture qualification.
- **Not done:** no install.

# MOUNTED ATTACK STALL REPAIR — SOURCE FIX WITH OFFLINE CHECKS; NATIVE NOT RUN (2026-11-15)

Branch `codex/mounted-attack-stall-repair` from main `474b8667` (0.2.10). Read the
[handoff](docs/MOUNTED-ATTACK-STALL-REPAIR-HANDOFF.md).

- **Report:** in 0.2.10, turn-based, mounted Royon has Serenity and Fascinate and cannot act. Ordering him to attack
  hangs the combat. The reported log repeats `command accepted` / `command terminal: result=Success; reason=Success;
  childAttacks=0` 4,922 times. That log (`output_log(8).txt`) is not on this machine and no other log was substituted.
- **Cause (source plus the installed 2.1.7b assembly; not observed in game):**
  - Native `UnitActionController.TickCommandTurnBased` ends an unstarted command with `ForceFinishForTurnBased(Success)`
    when its executor cannot act, waits for initiative or has no action for it. Nothing is executed or spent.
  - The pair command's transaction is then cancelled with the reason `Success`, which is the logged signature.
  - The terminal handler kept the retained order for any native Success, and `Update()` dispatched it again.
  - Which Serenity or Fascinate condition stopped Royon is not verified.
- **Fix:**
  - **Terminal:** a command is classified by its own facts (transaction state, observed native attack rule, delivered
    attacks). Native Success without a delivered attack retires that order only, and is no longer reported as
    "Mounted pair attack completed."
  - **Admission:** in turn-based combat a new order is refused when the acting actor's own native conditions forbid it
    (`IsHelpless`, Dazed, Stunned, `CantAct`, `CanNotAttack`). Real time keeps the native pending behaviour. The
    partner is never judged.
  - **Execution boundary:** the same facts are re-read before the attack is released.
  - **Diagnostics:** one `Mounted attack intent retired without execution:` line per retired order, with identity,
    progress and the native capability readings.
  - Nothing is granted, spent, refunded or cleared, and no suppression is kept against a later click.
- **Checks:**
  - Fast PASS 4/0: components 1229/0, Validate-Source 151/0.
  - New focused `Test-MountedAttackStallRepair.ps1` 59/0, detached: native contract pins, the compiled controller's
    own terminal handler, and the capability reader on genuine `UnitState` objects.
  - The same probe fails at its central check on a build of `474b8667`. Two mutations of the new rules each fail
    2 component regressions and the probe.
  - One independent review: no blocking defect; its corrections are applied.
- **Native:** NOT RUN (no KMC install, fixture or fixture qualification). Rows S1–S9 in the handoff.
- **Not authorized:** merge, release, tag, version bump or install.

# RELEASE 0.2.10 (OWNER ORDER, 2026-11-13)

The owner approved PR #41, the Mounted Archery registration repair, and ordered it merged and released. Merge
`81b3a30a`, tree identical to the reviewed `821b8f2d`. Notes: [docs/RELEASE-NOTES-0.2.10.md](docs/RELEASE-NOTES-0.2.10.md).

- **Version:** 0.2.10, changed in `version.json`, `Info.json` and `BuildIdentity.cs`. The assembly version stays 0.1.0.0.
  UMM's `ParseVersion` splits on `.` and parses each part as an integer, so 0.2.10 reads newer than 0.2.9.
- **Package:** `KingmakerMountedCombat-0.2.10-release-diagnostic.zip`, built from the release branch. Its identity is
  recorded on the GitHub release.
- **Behaviour note:** the turn-based mounted ranged-movement penalty is gated on Mounted Archery's availability, so it
  first takes effect in 0.2.10.
- **Not run in the game before release.** Rows R1–R5 of the registration repair handoff and N1–N6, C and C2 of the
  Mounted Archery handoff remain NOT RUN. This machine has no KMC fixture or fixture qualification.
- **Not done:** no install.

# MOUNTED ARCHERY REGISTRATION REPAIR — SOURCE FIX WITH OFFLINE CHECKS; NATIVE NOT RUN (2026-11-13)

Branch `codex/mounted-archery-registration-repair` from main `fef7b71e` (0.2.9). Read the
[handoff](docs/MOUNTED-ARCHERY-REGISTRATION-REPAIR-HANDOFF.md).

- **Report:** in 0.2.9, Mounted Archery is absent from every feat list. The log reads "Mounted Archery did not retain
  the single-rank combat-feat contract".
- **Cause (installed game data plus product code on genuine blueprints; not read from the player's process):** the
  validator required `IsClassFeature == false`.
  - Mounted Archery copies the flag from stock Power Attack, which holds `true`, as every stock 2.1.7b feat does. The
    values were decoded from the pinned `sharedassets1.assets` with exact object framing.
  - The flag's only native readers are in `Player.RespecCompanion`, where `true` means "rebuilt, not carried over".
  - Every installation therefore threw, and the feat was removed. No other mod is needed.
- **Fix:** the validator now requires the donor's value, which Mounted Combat already holds.
  - The new Domain `MountedArcheryFeatContract` reports each failed invariant with observed values and both fact sets.
  - Registration logs one `Mounted Archery feat contract:` line.
  - Construction, identity, prerequisites, publication, withdrawal and the penalty are unchanged.
  - `CopyFeatureContract` is untouched.
- **Checks:**
  - Fast PASS 4/0: components 1217/0, Validate-Source 151/0.
  - New focused `Test-MountedArcheryFeatContract.ps1` 54/0: stock donors decoded from the install, then the product's
    construction, validation and publication on genuine `BlueprintFeature`/`BlueprintFeatureSelection` objects.
  - Mutation check: restoring the 0.2.9 rule fails 4 component regressions and the focused script.
- **Native:** NOT RUN (no KMC install, fixture or fixture qualification). Rows R1–R5 in the handoff cover registration,
  the summary line, ranger and fighter selection, and prerequisites. The feat screen is not shown repaired in the game.
- **Not authorized:** merge, release, tag, version bump or install.

# RELEASE 0.2.9 (OWNER ORDER, 2026-11-13)

The owner approved PR #39 and ordered it merged and released. PR #39 covers the Mounted Archery feat, the turn-based
mounted ranged-movement penalty and every review correction. It was merged as `e06337b0`, with a tree identical to the
reviewed `d1c35129`. Notes: [docs/RELEASE-NOTES-0.2.9.md](docs/RELEASE-NOTES-0.2.9.md).

- **Version:** 0.2.9, changed in `version.json`, `Info.json` and `BuildIdentity.cs`. The assembly version stays 0.1.0.0.
- **Package:** `KingmakerMountedCombat-0.2.9-release-diagnostic.zip`, built from the release branch. Its identity is
  recorded on the GitHub release.
- **Not run in the game before release.** Native rows N1–N6, C and C2 in the Mounted Archery handoff remain NOT RUN,
  and owner art acceptance is pending. This machine has no KMC fixture or fixture qualification.
- **Not done:** no install.

# MOUNTED ARCHERY — FEAT AND TB MOUNTED RANGED PENALTY; OFFLINE CHECKS PASS; NATIVE NOT RUN (2026-11-13)

Branch `codex/mounted-archery` from main `6b6a3e6a` (0.2.8). Read the [handoff](docs/MOUNTED-ARCHERY-HANDOFF.md).
Source: the owner's Mounted_Archery_Mission_Packet (checksums verified; icon and provenance in
`assets-source/mounted-archery/`).

- **Behaviour:** new base rule for every mounted rider, turn-based only: a ranged weapon attack takes -4 once the
  mount's normal travel in the rider's own paired activation exceeds one Move (3 s + 0.25 s native borrowed-tick
  tolerance); Mounted Archery reduces it to -2. Read at each roll; earlier shots are never revised. Real time unchanged;
  no Run. This is a balance change for mounted shooters without the feat.
- **Feat:** `MountedArcheryFeature` `b81926bca1d24a3997cdc8471a84014b`, Mobility 1 trained rank + KMC Mounted Combat,
  combat feat, original icon. Mounted Combat and Mounted Archery now share one coordinated lease per selection array.
- **Seam:** global about-to-trigger on the roll's own `RuleCalculateAttackBonus` (inside `RuleAttackRoll.OnTrigger`),
  one native `BonusSource`; `AttackBonusPenalty` untouched. 15 new native contract pins.
- **Review:** independent; one medium finding (riderless mount travel counted for a later rider) and three low ones,
  all corrected with a regression.
- **Checks:** Fast PASS 3/0 (components 1205/0, Validate-Source 151/0); contracts 799/3 (the 3 UMM identity failures
  are pre-existing); Sprint 6 readers 84/0; six mutations caught.
- **Owner review of `e6844536` (request changes), 3 P2 findings, all corrected:**
  - Currency now follows the pair's current paired activation, not the rider's record. A mid-encounter mount
    (`PreparePartnerThisRound`) is penalized; earlier riderless travel is not counted.
  - A qualifying weapon is a wielded ranged weapon in the same attacker's unresolved roll. Gunslinger Dead Shot's
    probes and its prefix confirmation are covered.
  - Mounted Archery's availability follows the required lists (ordinary and fighter). A drifted required list
    withdraws the feat from every KMC list.
  - **Checks:** Fast PASS 3/0 (components 1210/0, Validate-Source 151/0); contracts 801/3; 5 mutations caught.
- **Owner re-review of `d1379d8f` (request changes, one P2): corrected.**
  - Findings 1 and 2 were closed in source.
  - Mounted Archery's availability is now membership in the required lists, so another mod's unrelated appends or
    reorders change nothing.
  - Withdrawal removes only KMC's own entry from every list that holds it, foreign-changed lists included, and
    removes it again if it reappears.
  - **Checks:** Fast PASS 3/0 (components 1212/0, Validate-Source 151/0); 3 mutations caught.
- **Owner re-review of `713dd621` (one remaining finding): corrected.** While withdrawn, the per-frame refresh now
  scans every array's contents, so an in-place reintroduction of Mounted Archery is removed. Regression
  `InPlaceReintroductionWhileWithdrawn` fails against `713dd621`'s rule.
- **Native:** NOT RUN (no KMC install, fixture or fixture qualification). Owner art acceptance PENDING.
- **Not authorized:** merge, release, tag, version bump or install.

# RELEASE 0.2.8 (OWNER ORDER, 2026-11-12)

The owner approved PR #37 and ordered it merged and released. PR #37 covers the cutscene continuity repair, the Bald
Hilltop Mount lockout fix and every review correction. It was merged as `2dbf62c5`, with a tree identical to the
reviewed `e397167a`. Notes: [docs/RELEASE-NOTES-0.2.8.md](docs/RELEASE-NOTES-0.2.8.md).

- **Version:** 0.2.8, changed in `version.json`, `Info.json` and `BuildIdentity.cs`. The assembly version stays 0.1.0.0.
- **Package:** `KingmakerMountedCombat-0.2.8-release-diagnostic.zip`, built from the release branch. Its identity is
  recorded on the GitHub release.
- **Not run in the game before release.** Native acceptance rows in the handoff remain NOT RUN, Bald Hilltop included.
  This machine has no KMC fixture or fixture qualification.
- **Not done:** no install.

# CUTSCENE CONTINUITY REPAIR — SOURCE FIX WITH OFFLINE CHECKS; NATIVE BLOCKED (2026-11-12)

Branch `codex/kmc-cutscene-mounted-continuity` from main `0754c44a` (0.2.7). Read the [handoff](docs/CUTSCENE-CONTINUITY-REPAIR-HANDOFF.md).

- **Cause (source; the owner's occurrence is not reproduced):** three dismount paths.
  - Every Dialog/Cutscene mode start suspended (physically dismounted) each pair. A refused suspension, as in combat,
    fell back to a clean dismount.
  - Dialog/Cutscene were also `CleanDismount` in the mode policy, which formed a second path through invariant
    validation.
  - Combat cancelled retained intent.
- **Fix:**
  - Dialog/Cutscene keep the attachment. Mounted input stays refused.
  - Only a scripted operation on the rider (`UnitCommands.Run`), or a scene removing a pair member from the game, hands
    that one pair to native staging.
  - Restoration reads staging ownership from native state per pair. Scene-staging intent holds through combat.
  - A mount left behind regroups with a bounded native move.
- **Checks:**
  - Fast PASS 3/0 (components 1183/0, Validate-Source 151/0).
  - Kingmaker contracts 781/3: all 16 new pins pass; the 3 UMM identity failures are pre-existing.
  - Mutation check: the old decisions fail 5 regressions.
- **Self-review:** all 10 findings are corrected. The handoff's top section lists them.
  - Regroup uses game time, stops on arrival and keeps its second attempt.
  - Scripted commands on an attached pair run natively.
  - Staging patience is bounded at 60 s.
  - Staging never joins camp or world-map custody.
  - A scene teleport of the rider is now honoured (handoff at the scene's placement).
  - After the corrections: Fast PASS (components 1186/0, Validate-Source 151/0); contracts 781/3, failures pre-existing.
- **Bald Hilltop Mount lockout (added by owner request):**
  - **Cause (installed-assembly contracts plus elimination; not observed):** the refusal read the presence of native
    `UnitEntityData.CutceneControlledUnit`. That holder is lazily created by `MarkUnit` the first time any scene
    controls the unit, never cleared, and not saved. One earlier scene therefore disabled Mount for the rest of the
    session.
  - **Fix:** Mount and Dismount now refuse only for live scene control (active entry, live unfinished cutscene player),
    loading, the lock and the cutscene modes.
  - **Diagnostic:** a change-of-reason line with the native facts.
  - **Checks:** Fast PASS (components 1190/0, Validate-Source 151/0); the mutation fails 4 regressions; contracts 784/3.
- **Owner review of `00131270` (request changes):** all four findings are corrected.
  - **P1:** the scene placement is reapplied through the rider captured before suspension, and verified. A lost
    placement is reported.
  - **P2:** scene staging restores and counts regroup arrival only within 2 m, so a staged rider moves at most 2 m.
  - The diagnostic now logs the final native Mount/Dismount refusal, per action and caster, with per-evaluation facts.
  - **Checks:** Fast PASS (components 1192/0, Validate-Source 151/0); both mutations caught.
- **Native:** NOT RUN, Bald Hilltop included. This machine has no KMC install, fixture or fixture qualification.
- **Not authorized:** merge, release, tag, version bump or install.

# RELEASE 0.2.7 (OWNER ORDER, 2026-11-12)

The owner accepted PR #35, the horse group pace repair, and ordered it merged and released. Merge `2e97cbd4`, tree
identical to the reviewed `ed82ec27`. Notes: [docs/RELEASE-NOTES-0.2.7.md](docs/RELEASE-NOTES-0.2.7.md).

- **Version:** 0.2.7, changed in `version.json`, `Info.json` and `BuildIdentity.cs`. The assembly version stays 0.1.0.0.
- **Package:** `KingmakerMountedCombat-0.2.7-release-diagnostic.zip`, built from the release branch. Its identity is
  recorded on the GitHub release.
- **Not run in the game before release.** Native acceptance rows in the handoff remain NOT RUN: this machine has no
  KMC fixture or fixture qualification.
- **Not done:** no install.

# HORSE GROUP PACE REPAIR — SOURCE FIX WITH OFFLINE CHECKS; NATIVE BLOCKED (2026-11-12)

Branch `codex/kmc-horse-group-pace` from main `bd22a045` (0.2.6). Read the [handoff](docs/HORSE-GROUP-PACE-REPAIR-HANDOFF.md).

- **Cause (installed-assembly source; not shown in game):** native long group moves accelerate in a specific way.
  - `UnitCommand.AccelerateIfPathIsLong` sets the Charge gait and multiplies the limit by 1.8, which turns 3.048 into 5.49.
  - It then offers `Accelerate()` only to the commands of units in `SelectedUnits`.
  - KMC projects the mount onto its rider and runs the rider's order on the mount, so the offer skipped the horse.
  - The horse therefore kept the 3.05 group walk while the party ran. The log fits this: 103 legs at 3.05 and 2 own-path accelerated legs at 5.49, with `modifiedSpeed` 4.06 throughout.
- **Fix:** an exact-token postfix on `AccelerateIfPathIsLong` offers the same native `Accelerate()` to each pair's routed ground order. This applies only when the rider is selected, the mount is not, and play is real time.
  - Native `CanAccelerate` keeps every refusal: setting, combat, speed-affecting conditions, encumbrance and gait.
  - Owned approaches and charge are untouched.
  - Bounded diagnostics were added.
- **Checks:**
  - Fast PASS 3/0 (components 1175/0, Validate-Source 151/0).
  - Kingmaker assembly contracts: all 8 new pins pass. The 3 pre-existing UMM identity failures are unchanged.
  - A mutation check confirms the regression detects the defect.
- **Native:** NOT RUN. This machine has no KMC install, fixture or fixture qualification.
- **Not authorized:** merge, release, tag or install.

# RELEASE 0.2.6 (OWNER ORDER, 2026-11-12)

The owner approved PR #33, the attack completion warnings repair (merge `b8359e31`, tree identical to the reviewed
`f46946a5`), and ordered it merged and released. Notes: [docs/RELEASE-NOTES-0.2.6.md](docs/RELEASE-NOTES-0.2.6.md).

- **Version:** 0.2.6, changed in `version.json`, `Info.json` and `BuildIdentity.cs`. The assembly version stays 0.1.0.0.
- **Package:** `KingmakerMountedCombat-0.2.6-release-diagnostic.zip`, built from the release branch. Its identity is
  recorded on the GitHub release.
- **Not run in the game before release.** Native acceptance rows in the handoff remain NOT RUN: this machine has no
  KMC fixture or fixture qualification.
- **Not done:** no install.

# ATTACK COMPLETION WARNINGS — SOURCE FIX REFINED; FAST PASS ON GENUINE REFERENCES; NATIVE BLOCKED (2026-11-12)

Branch `codex/kmc-attack-completion-warnings` (draft PR #33) from main `680d02cb` (0.2.5). Read the
[handoff](docs/ATTACK-COMPLETION-WARNINGS-HANDOFF.md), top section.

- **Cause (source only):** successful attack cleanup clears the command reference but retains its intent. The next
  exhausted-action update treated that missing reference as a fresh refused click and displayed the no-Standard
  warning. No action-economy defect was found; the warning followed legitimate native spending.
- **Fix:** retain per-intent dispatch history. Completion is quiet; genuinely new unavailable player requests keep
  their feedback.
- **Review correction:** later dispatch refusals of accepted work are quiet only when their codes are routine
  reassessment. Admission faults, configuration and uncoded refusals still answer once. Every stock dispatch
  rejection is now logged, because three admission-fault paths had no other diagnostic.
- **Checks:** Fast PASS 3/0 against the installed Kingmaker/UMM references (net47 build; components 1168/0;
  Validate-Source 151/0). The unchanged PR head also passed (1167/0, 151/0). A mutation check confirms the new
  regression detects the blanket rule. Budget `attack-completion-warnings`: 1.25 of 90 min.
- **Native:** BLOCKED, NOT RUN. This machine has no KMC install, no KMC Baseline/Working fixture and no fixture
  qualification. Nothing was staged, launched or restored.
- **Delivery:** review branch only; no merge, release, tag, package or installation.

# RELEASE 0.2.5 (OWNER ORDER, 2026-11-12)

The owner ordered PR #31, the save/load and entrance repair (merge `af138c57`, tree identical to the reviewed
`d512db91`), merged and released. Notes: [docs/RELEASE-NOTES-0.2.5.md](docs/RELEASE-NOTES-0.2.5.md).

- **Version:** 0.2.5, changed in `version.json`, `Info.json` and `BuildIdentity.cs`. The assembly version stays 0.1.0.0.
- **Package:** `KingmakerMountedCombat-0.2.5-release-diagnostic.zip`, built from the release branch. Its identity is
  recorded on the GitHub release.
- **Not run in the game before release.** Native acceptance rows in the handoff remain NOT RUN. Saving after the
  Ratnook door remains unresolved (diagnostics only). `Test-ChargeOwnershipContracts.ps1` still fails its pre-existing
  two-pair reservation check.
- **Not done:** no install.

# SAVE/LOAD AND ENTRANCE REPAIR — LOAD AND ENTRANCE FIXED IN SOURCE; SAVING UNRESOLVED (DIAGNOSTICS ONLY); NATIVE BLOCKED (2026-11-12)

Branch `codex/kmc-save-load-entrance-repair` from main `bcc176ec` (v0.2.4). Read the
[handoff](docs/SAVE-LOAD-ENTRANCE-REPAIR-HANDOFF.md).

- **Running-game loading:** `Game.LoadGame` reaches the full `LoadArea` with the selected `SaveInfo`. KMC's prefix
  applied the exploration travel guard first, so loading during a paired combat turn was refused. That fits the
  owner's report and log 3's four "Area change refused" lines, though the message does not name its caller. A
  saved-world replacement now uses its own admission. It releases nothing itself: the established load path releases
  the outgoing world. Writers, queued saves, charge fences, retained charge cleanup on any pair (review of PR #31) and
  incompatible archives still refuse.
- **Entrance approach:** KMC's selection normalization left the mounted horse, a native group member, without its
  entrance command, so the native group never started. The horse now receives its native member command in the same
  group.
- **Saving:** open. The log shows no save execution after the door, which does not establish where an attempt stopped
  (never reaching `Game.SaveGame`, refused by `IsSaveAllowed`, queued and never started, or started and unfinished).
  The traced code admits a paired-combat save. Bounded request and completion diagnostics were added; the completion
  line is written after cleanup and cannot block saving if logging fails. Save behaviour is unchanged.
- **Native:** NOT RUN. This machine has no KMC install or fixture.
- **Not authorized:** merge, release, tag or install.

# RELEASE 0.2.4 (OWNER ORDER, 2026-11-12)

The owner accepted PR #29, the Ratnook door repair (merge `9d7f575e`, tree identical to the reviewed `da917b68`), and
ordered it merged and released. Notes: [docs/RELEASE-NOTES-0.2.4.md](docs/RELEASE-NOTES-0.2.4.md).

- **Version:** 0.2.4, changed in `version.json`, `Info.json` and `BuildIdentity.cs`. The assembly version stays 0.1.0.0.
- **Package:** `KingmakerMountedCombat-0.2.4-release-diagnostic.zip`, built from the release branch. Its identity is
  recorded on the GitHub release.
- **Not run in the game before release.** Native Ratnook acceptance remains NOT RUN; the owner is testing it in the
  campaign where the bug was found. The arrival view-activity dismount and issues 1–2 remain open.
- **Not done:** no install.

# RATNOOK HILL DOOR REPAIR — SOURCE FIX WITH OFFLINE AND CONTRACT CHECKS; NATIVE BLOCKED; OWNER ACCEPTANCE SEPARATE (2026-11-12)

Branch `codex/kmc-ratnook-door-repair` from main `44b6f606` (v0.2.3). Read the
[handoff](docs/RATNOOK-DOOR-REPAIR-HANDOFF.md).

- **Cause (installed-assembly contract plus log elimination):** a door whose enter point is in the loaded area goes
  `ExecuteTransition` → party-leave → `LoadArea 06000CC9` → `Game.Teleport`. That route never reaches
  `OnAreaLoaded`, which was KMC's only restore point. The idle watchdog therefore latched `areaRestoreFailure`, and the
  global command guard blocked the whole party.
- **Fix:** the transfer records its observed native route. A local teleport restores at
  `ITeleportHandler.HandlePartyTeleport` through the existing all-pair restore. A full load still restores at
  `OnAreaLoaded`. A transfer that was never dispatched restores in place. A dispatched route that never placed the party
  keeps the unchanged protective latch.
- **Not fixed here:** the separate arrival view-activity dismount (log 11213–11214).
- **Native:** NOT RUN. This machine has no KMC install, fixture or disposable Ratnook save.
- **Not authorized:** merge, release, tag or install.

# RELEASE 0.2.3 (OWNER ORDER, 2026-11-12)

The owner accepted PR #27, the exploration repairs (merge `ff183945`, tree identical to the reviewed `3a547ad8`), and
ordered a release. Notes: [docs/RELEASE-NOTES-0.2.3.md](docs/RELEASE-NOTES-0.2.3.md).

- **Version:** 0.2.3, changed in `version.json`, `Info.json` and `BuildIdentity.cs`. The assembly version stays 0.1.0.0.
- **Package:** `KingmakerMountedCombat-0.2.3-release-diagnostic.zip`, built from the release branch. Its identity is
  recorded on the GitHub release.
- **Not run in the game before release.** The owner is testing it in the campaign where the bugs were found.
  Issues 1–2 (extra marker, horse lag) remain parked.
- **Not done:** no install.

# EXPLORATION REPAIR SPRINT — OWNER REVIEW CORRECTIONS IN SOURCE; NATIVE BLOCKED; OWNER ACCEPTANCE SEPARATE (2026-11-12)

Branch `codex/kmc-exploration-markers-speed-events` from main `aade80e5`, draft PR #27. Read the
[handoff](docs/EXPLORATION-REPAIR-HANDOFF.md).

- **Issues 3–7 corrected in source:** the world map, scripted events and the lever cart, camping, corpse looting, and
  the cat (lowest priority). None is demonstrated in the game.
- **Owner review (request changes):** every finding is corrected.
  - Restore residue is never reported as a clean dismount.
  - Suspended intent is saved in a new `kmc-retained-intent` member.
  - A camp that follows a dialog adopts the camp rules.
  - The owner identity is imported on restore.
  - A transient arrival refusal is retried.
- **Second owner review (3 P2):** corrected.
  - An after-arrival save records only the still-deferred pairs.
  - A carried capital arrival retires through the native rule.
  - A world-map save keeps the Mount/Dismount slot rows.
  - A pending record is bound to the load that selected it.
- **Third owner review (1 P2):** corrected. The departure merge keeps a retained hotbar slot behind a live placement
  marker.
- **Issues 1–2:** parked by the owner until they can reproduce them. The log-only observations stay in the build.
- **Checks:** Fast PASS 3/0 (components 1135/0, Validate-Source 151/0).
- **Native:** NOT RUN. This machine has no KMC install, no KMC fixture and no runtime-state.
- **Not authorized:** merge, release, tag or install.

# RELEASE 0.2.2 (OWNER ORDER, 2026-11-07)

The owner accepted and merged the UI polish (PR #25, merge `617f2e63`, tree identical to the reviewed `9d63a0bf`), then
ordered a release with the version incremented. Notes: [docs/RELEASE-NOTES-0.2.2.md](docs/RELEASE-NOTES-0.2.2.md).

- **Version:** 0.2.2, changed in `version.json`, `Info.json` and `BuildIdentity.cs`. The assembly version stays 0.1.0.0.
- **Package:** `KingmakerMountedCombat-0.2.2-release-diagnostic.zip`, built from the release branch. Its identity is
  recorded on the GitHub release.
- **Recipe:**
  1. Open the version PR.
  2. The owner merges it.
  3. Tag the merge `v0.2.2`.
  4. Publish the prebuilt package and its manifest, marked Latest.
- **Not done:** no install.

# UI POLISH ENGINEERING COMPLETE — READY FOR OWNER REVIEW; OWNER ACCEPTANCE SEPARATE (2026-11-07)

Branch `codex/mounted-combat-ui-polish` from main `98bac4bc`. Read the [handoff](docs/UI-POLISH-REVIEW-HANDOFF.md).

**Changes (owner playtest follow-up):**
- **Rename control:** one Rename button sits at the right end of the companion name line, with the name keeping its
  slot clear. Default Name is removed.
- **UMM:** the options panel is gone. Mounted Charge is always on. Removal preparation now runs from Ctrl+Shift+F11 in
  game, documented in the new `README.md`.
- **Public name:** **Mr. Bard's Kingmaker Mounted Combat**. Every internal identity is unchanged.

**Native evidence** (frozen ui-polish-b at `1d98bf68`, DLL `b70709a2…`): producer r02 PASS, cold consumer r03 PASS and
charge row r04 PASS. Producer r01 is an ORIGINAL OUTER FAIL from a reader check; its game side passed and its corrected
re-evaluation passes.

**Spend:** budget `ui-polish` at 19.93 of 90 min.

**Not verified in game:** the Ctrl+Shift+F11 route, physical mouse states, other resolutions and an owner campaign.

**Not authorized:** merge, release, tag or install.

# F6 ENGINEERING ACCEPTED IN REVIEW AT 4b8a5f02; SELECTED REFINEMENT ENGINEERING COMPLETE WITH WORLD-02 DEFERRED; OWNER ACCEPTANCE SEPARATE (2026-11-07, closeout)

The owner merged PR #21 as `eb16d2f1` (tree identical to the reviewed `4b8a5f02`). Read the [handoff](docs/FINALIZE-F6-REVIEW-HANDOFF.md), section "Engineering acceptance and integration closeout".

**Status:**
- **Accepted candidate f6f:** DLL `87fed161…`, MVID `a7638ec4…`.
  - Package `74baa915…`, re-verified read-only. It is a lab file, not a download link.
  - Suite `finalize-f6f-5fe80073-20261107`.
- **Verdicts:**
  - r05: ORIGINAL OUTER FAIL, native PASS, corrected re-evaluation PASS.
  - r03: separately re-evaluated. r04: PASS. Both on `b18cc056…`.
  - r01 and r02: FAIL, kept.
- **Spend:** finalize-f6 at 42.75 of 90 minutes and 5 of 6 starts. Closeout spent nothing.

**Release 0.2.0 (owner order, 2026-11-07):** the first full version. Notes: [docs/RELEASE-NOTES-0.2.0.md](docs/RELEASE-NOTES-0.2.0.md).
- **Why 0.2.0:** UMM 0.33.2's own `ParseVersion` reads every alpha label as `0.1.x`, at most `0.1.7.103`, so `0.2.0` reads newer than all of them. The assembly version stays `0.1.0.0`.
- **Package:** `KingmakerMountedCombat-0.2.0-release-diagnostic.zip`, SHA-256 `ab2d51028303576802956e2b1e80dc0c4eb30b70c68abb7ad8a0bb87b25118fd`.
  - DLL `634f0da67853604f6c0cc090e4f1e578a38b321f83489e7057765f992c2200ab`, MVID `72cad97c-5b3d-4903-993c-50fbeb73833a`.
  - Built from `3971e487`.
- **Relation to the tested f6f DLL `87fed161…` (ildasm comparison):** the only differences are
  - the version string, in five places;
  - the MVID and image base;
  - static-data offsets shifted by the shorter string. Every content-hashed field and data blob is identical.
- **Not run in the game.** Gameplay source is identical to the accepted F6 landing.
- **Checks:** Fast passed 3/0 on budget `release-0.2.0` (0.5 min); Validate-Package passed 11/0.
- **Published:** release [v0.2.0](https://github.com/howardreith/KingmakerMountedCombat/releases/tag/v0.2.0), not draft and not prerelease, marked Latest.
  - The tag is on the owner's PR #22 merge `c5848306`, whose tree equals the PR head. It differs from the package's build commit `3971e487` only in this file.
  - Assets: the package and its manifest. The downloaded asset's hash matches `ab2d5102…`.
  - A release is not an install.

**After 0.2.0 (owner order): final-release wording.**
- Player-visible and log text no longer calls the mod a "private alpha" or an "experiment". That covers:
  - refusal messages;
  - the Horse description;
  - the load and enable log lines;
  - the assembly description.
- Test and audit pins move with the text, and the readers' keys ("… <version> loaded", "diagnostic overlay=False") are kept.
- The text changes alter the DLL, so this is not the 0.2.0 binary. It ships with the next version.
- **Checks** (budget `release-wording`):
  - Fast passed 3/0: components 1118/0, Validate-Source 149/0.
  - Candidate passed 7/0, including Test-Harness. A first Candidate attempt lost its shell host while starting Test-Harness and was rerun detached.

**Remaining:**
- WORLD-02 stays deferred and not passed.
- Owner style and full-stack play acceptance are separate.
- No install or further planned engineering.

# F6 ENGINEERING COMPLETE — READY FOR FINAL REVIEW; OWNER ACCEPTANCE SEPARATE (2026-11-07, completion mission)

Branch `codex/kmc-finalize-f6-falls-final-acceptance` from main `730f72d1`. Read the [handoff](docs/FINALIZE-F6-REVIEW-HANDOFF.md), top section.

**Status:**
- **r05 completion run** `20261107-finalize-f6f-completion-05`, on the `finalize6-falls-completion-tb` setup plus fall rows. It showed natively:
  - the TB death hard landing, then the native stand-up on the rider's own next turn: Move 0 → 3 s, Standard untouched, no travel, no replay, and "Stand up" shown in the Move slot;
  - the TB prone safe landing at the exact threshold (11 vs DC 11), with no damage and no prone;
  - prone then death with no second throw.
- **r05 verdict:** ORIGINAL OUTER FAIL from reader-only row registration and two reader expectations, now corrected. The corrected re-evaluation passes over the untouched evidence.
- **Retained:**
  - r03: the RT hard landing and the post-fall save, with a separate re-evaluation.
  - r04: the cold reload PASS. Its Manual holds a standing rider; no prone-save test happened.
  - r01: the TB death at its own build, FAIL kept.
  - r02: FAIL in an unrelated F3 row.
- **Candidate:** frozen head `5fe80073`, DLL `87fed161…`, MVID `a7638ec4…`, package f6f `74baa915…`. Gameplay code is unchanged since `c7ca5989`.

**Spend:** 42.75 of 90 minutes, 5 of 6 starts (ceiling 4 → 6 append-only). The contingency is unused.

**Next:** final review. WORLD-02 stays deferred. Owner art and full-stack acceptance are separate. No merge, release or install.

# F6 ENGINEERING PARTIAL — FALLS SHOWN NATIVELY (TB DEATH, RT PRONE), POST-FALL SAVE/RELOAD PASS; SAFE LANDING AND TB PRONE NOT SHOWN NATIVELY; OWNER ACCEPTANCE SEPARATE (2026-11-07)

Branch `codex/kmc-finalize-f6-falls-final-acceptance` from main `730f72d1` (the F5 landing). Read the [handoff](docs/FINALIZE-F6-REVIEW-HANDOFF.md).

**Status:**
- **Product (FALL-01/FALL-02):**
  - When the exact ridden mount dies, collapses or newly falls prone, its rider is unseated once and resolves D5 natively: Mobility vs DC 15 (native difficulty adjustment kept), native 1d6 and prone on a failure, and one log line.
  - Nothing is written to actions, Swift, reactions or feats.
  - Reviewed independently; the confirmed findings were fixed before any start.
- **Native:**
  - r01: the TB mount death fell hard as designed. The run is recorded FAIL because its stand-up row met the existing forced activation end.
  - r02: FAIL in an unchanged F3 row.
  - r03: the RT Riding Dog prone fell hard beside the identically named Mastodon pair, and the post-fall Manual `b33eda46…` was written. ORIGINAL OUTER FAIL from a reader-only row name; the corrected readers accept its evidence.
  - r04: the cold consumer PASS (no replay, damage, names and tack kept, ordinary remount), and the cross-run reader passes.
- **Not shown natively:** the safe-landing branch, the TB prone, prone-then-death and the TB stand-up cost.
- **Candidate:** f6e `fbef8638`, DLL `b18cc056…`, MVID `2a9d61d7…`, package `7109cdfd…`.

**Spend:** 32.77 of 90 minutes, 4 of 4 starts. A fifth start is not authorized.

**Next (owner):** either one TB start on f6e unchanged, or accept the shown scope. WORLD-02 stays deferred. No merge, release or install.

**F5 closeout:** accepted and merged by the owner as `730f72d1` (tree identical to the reviewed `badef7f0`). Package `b078d870…` verified. See the F5 handoff's integration closeout.

# F5 ENGINEERING COMPLETE — READY FOR FINAL REVIEW; OWNER ACCEPTANCE SEPARATE (2026-11-07, producer/consumer completion mission)

Branch codex/kmc-finalize-f5-names-dog-tack. Frozen and launched at d87b148e (compiled source fd8bb820; DLL `8459126c…`, MVID e90f71ee…, byte-identical to r06). Base main 3f19e9bd. Read the [handoff](docs/FINALIZE-F5-REVIEW-HANDOFF.md), top section.

**Status:**
- **Producer r07** `20261107-finalize-f5h-producer-07`: PASS.
  - Every naming row passes, including the duplicate Unicode `Ébène l'Ancien`.
  - The corrected saddle is coherent, with clearance −0.0036…0.0508 and 0 unsupported.
  - Native Manual `d39f8b46…`, 858008 bytes. Restored, digest `60e3d6cc…`.
- **Cold consumer r08** `20261107-finalize-f5h-consumer-08`: PASS, in a fresh process loading r07's exact Manual.
  - The saved IDs, masters, blueprints and both names are intact, with zero naming-service writes.
  - One saddle was re-fitted in the new process and survived the remount. Dog statistics are unchanged.
  - No save was written, and restoration is complete.
  - The cross-run reader `Test-Finalize5ColdAgainstSource.ps1` passes.
- **r06:** ORIGINAL OUTER FAIL / NATIVE GAME PASS, kept. It was not used as a source.

**Spend:** 74.9 of 90 minutes, 8 of 8 starts, on the same finalize-f5 record (ceiling 7 → 8 append-only). A ninth start is refused.

**Next:** final review. Owner art and full-stack acceptance are separate. WORLD-02 stays deferred; F6 is not started; no merge, release or install.

# Superseded F5 state after the saddle-diagnosis mission (2026-11-07)

Branch codex/kmc-finalize-f5-names-dog-tack. Product at fd8bb820 (r06); harness reader fix at d6c88978; records commit after it. Base main 3f19e9bd. Read the [handoff](docs/FINALIZE-F5-REVIEW-HANDOFF.md), top section.

**Status:**
- **Saddle (PET-02):** the cause is proven by an offline replay of a private real-dog specimen (r05). The first failing stage was sampling: the back reference fell on chest-underside vertices where the dog's back has no nearby vertex. Conversion and skinning are exact.
  - Corrected: the back is sampled on the surface, the girth sits behind the elbows, and the fit measures per-vertex clearance, which the reader requires.
  - r06 shows one coherent pad, seat and girth, unmounted, mounted and walking, with numbers identical to the replay.
- **Naming (PET-01):** every producer row passes game-side again in r06 (Manual `c673673c…`, 376897 bytes).
- **Cold consumer:** not run. r06's recorded verdict is FAIL because the harness read the game's UTF-8 evidence as ANSI and mis-compared `Ébène`. A UTF-8 re-read passes its whole reader chain. A FAIL is no source.

**Spend:** 63.97 of 90 minutes, 6 of 7 starts, on the same finalize-f5 record. An eighth start is refused.

**Next:** owner decision. Recommended: start ceiling 7 → 8 (no time increase), then a Candidate at d6c88978, one producer and its consumer. WORLD-02 stays deferred; F6 is not started; no merge, release or install.

# Superseded F5 state after the completion mission (2026-11-07)

Branch codex/kmc-finalize-f5-names-dog-tack (head after the records commit; product/harness at d32fdc28), from main 3f19e9bd. Read the [handoff](docs/FINALIZE-F5-REVIEW-HANDOFF.md), top section.

**Status:**
- **Naming (PET-01):** demonstrated on the producer side in four runs. r04 also covers the ordinary overtip label on both companions.
- **Saddle (PET-02):** single, adopted, mechanically neutral. The fit along the centre line is now on design, but r04's reader and frames both show the pad rendering as shards and a flank strip, not a drape. The cause is not diagnosed.
- **Cold consumer:** not run. A FAIL producer is no source.

**Start 4:** `20261106-finalize-f5d-producer-04` (f5d, DLL 119e7a98…, MVID 31f3c7c9…). Game side PASS and the Manual was written (3e70c359…). Reader FAIL: a pad/seat point 0.544 m above the back. Restoration complete.

**Spend:** finalize-f5 is at 42.52/60 min, 4 of 6 starts. This includes 430 s of F5 Fast tiers cross-referenced from the development record. Starts 5 and 6 are unused: with 17.48 min left, a corrected candidate plus two 10-minute admissions does not fit.

**Next (owner):** diagnose the saddle render, likely from per-vertex fit data of the real dog, then decide on time and starts for one producer and one consumer. No game, lock or waiter remains. No merge, release, install or F6.

**F4:** accepted for integration with WORLD-02 deferred, not passed ([deferred items](docs/FINALIZATION-DEFERRED-ITEMS.md)).

# Superseded F5 state at review (2026-11-07)

Branch codex/kmc-finalize-f5-names-dog-tack, worktree worktrees/finalize-f5, from main 3f19e9bd (the F4 landing). Requirements PET-01 and PET-02. Read the [handoff](docs/FINALIZE-F5-REVIEW-HANDOFF.md).

**Status:**
- **Naming (PET-01):** fully exercised in the game on the producer side through the real sheet button and native dialog, in all three runs.
- **Tack (PET-02):** attached, adopted, single and mechanically neutral in every run. Its fitted shape failed the reader in r03 and has been corrected offline only.
- **Cold consumer:** not run.

**Runs (all FAIL, verdicts kept, causes corrected; restoration complete each time):**
- r01 (f5a): a pre-F2 slot assertion.
- r02 (f5b): F2's control migration of a stale harness Dismount binding.
- r03 (f5c): game side PASS on every row and the Manual written; the reader refused the tack shape.

**Next:** two more starts on this record (producer + consumer) from the branch head, which needs owner authorization. Spend: finalize-f5 26.83/60 min, 3 of 3 starts. No game, lock or waiter remains. No merge, release, install or F6.

**F4 closeout:** F4 ACCEPTED FOR INTEGRATION WITH WORLD-02 NATIVE VALIDATION DEFERRED; OWNER ACCEPTANCE SEPARATE. The owner merged PR #19 at the reviewed head 46f76f7e as 3f19e9bd. WORLD-02 is deferred, not passed: see [docs/FINALIZATION-DEFERRED-ITEMS.md](docs/FINALIZATION-DEFERRED-ITEMS.md) and the F4 handoff's integration closeout.

# F4 record at review, kept: ENGINEERING PARTIAL — WORLD-02 INPUT BLOCKED ONLY; OWNER ACCEPTANCE SEPARATE (2026-11-06)

Branch codex/kmc-finalize-f4-orders-ai-transitions, from main a92b043a. Read the [handoff](docs/FINALIZE-F4-REVIEW-HANDOFF.md), current section first.

**Entrance → Auto → reload chain, complete on one binary:**
- **Binary:** DLL 3240963f…7f3d, MVID cc86d1d6-502e-4991-8805-618755a9ae47.
- **Producer:** r08 `20261106-finalize-f4f-dungeon-08` PASS (package f4f 4efc6665…). It wrote `Auto_1.zks` with SHA-256 b8e4109ea5bd9deae8e8e77b7b0318e1afa0d42895071d1f3a52a29c284540f5, 395809 bytes: native Auto, campaign "cvb", on the floor.
- **Reload:** r10 `20261106-finalize-f4g-dungeon-reload-10` PASS. Package f4g e1f195c1… was built from the records head, docs-only delta, with the identical DLL.
  - It cold-loaded that exact Auto on its floor and campaign, with the same rider and mount, unique bound views and exact restore counts.
  - No inherited transfer state.
  - Then an ordinary move and stock attack (a native miss).
  - 0 writes, and the source is unchanged.

**Earlier results, at their own binaries:** the Hold control (r04 rows), and the chest-during-travel and gait results (r05).

**Sole outstanding item: WORLD-02 trap, INPUT BLOCKED.** It needs an owner Manual save beside a revealed, reachable trap.

Verdicts:
- r01–r04, r06, r07 and start 9 (pre-staging refusal, my detached-HEAD error): FAIL, as recorded.
- r05, r08 and r10: PASS.

Spend: finalize-f4 68.17/80 min, 10 of 10 starts. All adjustments are append-only. No game, lock or waiter remains. No merge, release, install or F5.

F3 closeout: the F3 review was accepted at PR #18 head 5dd64825; the owner merged it as a92b043a.

