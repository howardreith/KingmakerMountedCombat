# The left boot on the Riding Dog (KI11A)

## What was wrong

While it stands, the Riding Dog sometimes looks round on the alert (its clip `_alert`). For that it twists its back up to 26 degrees to either side, and the saddle goes with the back. The rider's feet did not: they kept to the direction of the Dog's root. So the left foot came to lie in the Dog's shoulder. The first run that showed it is 52913095104 (OLD LAPTOP, test-failed): 0.337 of the left boot covered, where 0.25 is allowed. The diagnosis runs 52925027333 and 52930716826 named the clip and the time, 0.2 to 0.8 seconds in.

A second fault lay under it. Each foot hung from its own hip joint. In a rider's idle clips these joints come together (from 0.117 to 0.039 m) and sway up to 0.039 m to a side, and the feet went into the saddle's flaps with them. It was recorded in #164 as "seen on the way, not changed here".

## What changed

- The feet belong to the seat, which neither sways nor closes, and turn with the back under it. Knees and boots turn too. The turn is at most 40 degrees, and none on a back that stands on end.
- No leg is straighter than in the usual pose: where the hips lean away from a foot, that foot comes up.
- On a Dog that has outgrown its rider, the boots still rise onto the leather as before. They now move out by 0.10 instead of 0.15 of the growth, because the feet start further out. All limits on how far a foot or knee may move in one step are the old ones.
- Only the drawn legs on the Riding Dog change. Hips, the rider's place for the rules, hitboxes, targeting, who may ride, and every other mount are untouched.

- On a Dog four or more sizes too large the leg hangs still under the hip, as in 0.3.9. The first version of this change let it turn with the back there, too: on a back that dips by 19 degrees and rolls, a Small Gnome's foot moved by 3.8 mm in a step where 0.1 mm is the limit. An independent review found it (1 January 2027, after the two runs below); the old test passed no turn and could not see it. The turn now fades out between two and four sizes, and the test uses the turn that the game code uses. A second look found what that alone did on a back that is turned aside by 20 degrees as well: as a change of size from four to two sizes began, a knee moved by 65 mm (of the rider's own metre) in one step, where 61 mm is the limit. Foot and knee now come to rest under the hip gently instead of evenly; the same step is under 30 mm, and the longest knee step of all those changes fell from 60 to 48 mm. Four more looks each found another single movement over a limit: hips as close as an idle clip brings them, a Halfling between the phases that the test played, a back turned by 14 degrees, a back that dips to and fro. So a search now looked for the worst by itself, over every change of size up to five sizes apart, all twelve bodies, hips, leaning, rolling, dipping and turning at once (288,000 movements for each change, then from the worst of them on). Two causes were left. A leg at 99.9% of its length throws the knee with any small step: it is now drawn to 99% at most. And the foot of a leg that lies nearly level falls far as it comes a little nearer: that fall now begins with a slope, fading in from one size to two sizes too small. That search still held the turn of the back at one angle, and the next look (1 January 2027) found 74 and 78 mm where the back turns on while the sizes change, the second with the top of the back where the game has it. So the back now also turns to and fro in the search, by up to 25 degrees and four degrees in a step, over both places of its top: the shape that had just been chosen reached 89 mm. Three things were changed. The fall of a nearly level foot has its slope up to 0.8 of the leg's reach instead of half of it. The foot no longer spreads at full speed to its widest place and stops there at once, but comes to it gently. And from one size to two it comes to keep within 0.97 of the reach. The search finds at most 65 mm for a foot, 54 mm for a knee and 26 degrees of bend, where the limits are 73, 61 and 28.5 (41 changes of size, 48,000 movements for each, then 4,500 steps from the worst of each of 12 starts). The cases that were found are in the test one by one, beside a grid of 63 phases, three hip widths and seven turns, and another on backs that turn to and fro. Up to one size too small no rider at rest sits differently; only the way there, while a size changes, is gentler. At two sizes too small a foot at rest stands up to 48 mm from where the shape before had it, on a level back up to 45 mm higher; at three sizes up to 29 mm; from four on nothing changes. Two foot places that the test had recorded at exactly two sizes were renewed with that, the old one named beside the new; no limit was changed, and over every pair of sizes no foot comes higher over its hip than 0.187 of the leg (limit 0.20). Two more searches from other random starts found nothing worse than those numbers. So the runs below still show the seat of this page.

## Offline result

The installed Dog, its saddle and all its clips (`_alert` at 40 moments), the four Small bodies, hips as wide as they stand and closed, upright and leaning to either side. 1416 looks at a boot for each row. "Over" counts looks with more than a quarter of the boot 2 cm or deeper in coat or leather.

| Rider | Dog / rider, times usual size | Released: worst share | over | Corrected: worst share | over |
| --- | --- | --- | --- | --- | --- |
| Halfling | 1.000 / 1.000 | 1.00 | 164 | 0.11 | 0 |
| Halfling | 1.515 / 1.515 | 1.00 | 211 | 0.15 | 0 |
| Halfling | 1.015 / 1.000 | 1.00 | 137 | 0.07 | 0 |
| Halfling | 1.030 / 1.000 | 1.00 | 97 | 0.00 | 0 |
| Halfling | 1.060 / 1.000 | 0.96 | 55 | 0.00 | 0 |
| Halfling | 1.100 / 1.000 | 0.84 | 21 | 0.00 | 0 |
| Halfling | 1.150 / 1.000 | 0.67 | 3 | 0.04 | 0 |
| Halfling | 1.200 / 1.000 | 0.17 | 0 | 0.07 | 0 |
| Halfling | 1.350 / 1.000 | 0.00 | 0 | 0.00 | 0 |
| Halfling | 1.515 / 1.000 | 0.01 | 0 | 0.02 | 0 |
| Halfling woman | 1.000 / 1.000 | 1.00 | 240 | 0.07 | 0 |
| Halfling woman | 1.515 / 1.515 | 1.00 | 278 | 0.12 | 0 |
| Halfling woman | 1.015 / 1.000 | 1.00 | 221 | 0.07 | 0 |
| Halfling woman | 1.030 / 1.000 | 1.00 | 174 | 0.04 | 0 |
| Halfling woman | 1.060 / 1.000 | 0.95 | 77 | 0.07 | 0 |
| Halfling woman | 1.100 / 1.000 | 0.88 | 25 | 0.04 | 0 |
| Halfling woman | 1.150 / 1.000 | 0.69 | 4 | 0.04 | 0 |
| Halfling woman | 1.200 / 1.000 | 0.11 | 0 | 0.07 | 0 |
| Halfling woman | 1.350 / 1.000 | 0.00 | 0 | 0.01 | 0 |
| Halfling woman | 1.515 / 1.000 | 0.00 | 0 | 0.05 | 0 |
| Gnome | 1.000 / 1.000 | 1.00 | 26 | 0.00 | 0 |
| Gnome | 1.515 / 1.515 | 1.00 | 27 | 0.00 | 0 |
| Gnome | 1.015 / 1.000 | 0.99 | 23 | 0.00 | 0 |
| Gnome | 1.030 / 1.000 | 0.89 | 20 | 0.00 | 0 |
| Gnome | 1.060 / 1.000 | 0.68 | 9 | 0.00 | 0 |
| Gnome | 1.100 / 1.000 | 0.32 | 2 | 0.00 | 0 |
| Gnome | 1.150 / 1.000 | 0.11 | 0 | 0.00 | 0 |
| Gnome | 1.200 / 1.000 | 0.00 | 0 | 0.00 | 0 |
| Gnome | 1.350 / 1.000 | 0.00 | 0 | 0.00 | 0 |
| Gnome | 1.515 / 1.000 | 0.00 | 0 | 0.00 | 0 |
| Gnome woman | 1.000 / 1.000 | 1.00 | 22 | 0.00 | 0 |
| Gnome woman | 1.515 / 1.515 | 1.00 | 32 | 0.00 | 0 |
| Gnome woman | 1.015 / 1.000 | 0.91 | 22 | 0.00 | 0 |
| Gnome woman | 1.030 / 1.000 | 0.89 | 19 | 0.00 | 0 |
| Gnome woman | 1.060 / 1.000 | 0.68 | 12 | 0.00 | 0 |
| Gnome woman | 1.100 / 1.000 | 0.31 | 4 | 0.00 | 0 |
| Gnome woman | 1.150 / 1.000 | 0.11 | 0 | 0.00 | 0 |
| Gnome woman | 1.200 / 1.000 | 0.04 | 0 | 0.00 | 0 |
| Gnome woman | 1.350 / 1.000 | 0.00 | 0 | 0.00 | 0 |
| Gnome woman | 1.515 / 1.000 | 0.00 | 0 | 0.00 | 0 |

The model agrees with the game: with the hips as they stand, the released seat fails in `_alert` alone and with the left boot alone, at the usual proportion, and is clean for a rider of ordinary size on the grown Dog, as in run 52925027333.

The component test also keeps the released foot, worked out on its own, beside the new one. At the ordinary size on a level back or one rolled by 4 degrees the new seat hides no boot in any pose, the released one in 73 of 484. On a back rolled by 8 degrees with the hips stuck to it, which the game does not draw (there the hips stay upright), the new seat hides 70 of 768 and the released one 205; 25 of the 70 are hidden more than before.

Seven recorded moments of the clip are a component test ("a rider's boots stay out of the Riding Dog's coat while it looks about on the alert"). It also asks the released seat and must find it at fault.

## In the game

Both plans passed on 31 December 2026 on OLD LAPTOP (HOWARD-LAPTOP), at commit `bcb8cbd8`, DLL SHA-256 `cfa46b70fa8fb6decb2b89e5fe303692ca54f701af7c7db72075cd4464b516db`, which has the seat code of this page. GitHub calls both runs "unknown", because it refused the upload of the results. They were recovered from the laptop, where the game and the runner had passed and the installation was verified as restored, and judged once more with their readers on the development PC: every check passed.

| Run | Rider and Dog | Looks (of them in `_alert`) | Left boot, worst share | Right boot, worst share |
| --- | --- | --- | --- | --- |
| 53052296241, `dog-alert` | usual sizes, at rest | 475 (140) | 0.00 | 0.00 |
| 53052296241, `dog-alert` | usual sizes, riding | 23 (0) | 0.00 | 0.00 |
| 53052296241, `dog-alert` | both one size larger, at rest | 532 (210) | 0.12 | 0.00 |
| 53052296241, `dog-alert` | both one size larger, riding | 23 (0) | 0.00 | 0.00 |
| 53056489019, `small-enlarged` | a rider of usual size on the grown Dog | 129 (not counted) | 0.00 | 0.00 |
| 53056489019, `small-enlarged` | both one size larger | 171 (not counted) | 0.00 | 0.00 |

0.25 is allowed; the released seat had 0.337 in run 52913095104. `dog-alert` refuses a run in which the Dog never looked round, or in which that stretch was not seen whole. Since the review whole means: every drawn frame from 0.2 seconds or earlier to 0.9 seconds or later, while the Dog stands. The kept record passes that, too: each of its five alerts was seen in 70 frames without a gap, from 0.09 to 0.13 seconds on. `small-enlarged`, which had failed for this boot in 0.3.9, passes with all four of its cases, the Horse among them. Three pictures of `dog-alert` were looked at; the one from the front shows both legs outside the leather.

Not played: Gnomes, and Halfling women. They are in the table above only. Whether the slightly wider seat looks right is for the owner to say.
